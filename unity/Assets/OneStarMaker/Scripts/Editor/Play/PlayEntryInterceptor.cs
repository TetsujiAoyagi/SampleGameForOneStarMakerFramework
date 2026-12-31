#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Editor.PlaySnapshot;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.SceneSystem;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build.DataBuilders;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneStarMaker.Editor.Play
{
    /// <summary>
    /// Unity の Play ボタンの配線。Editor の事実の取得と副作用をここだけに置き、順序は <see cref="PlayEntryTransaction"/>、規則は
    /// <see cref="PlayEntryDecision"/> に任せる。
    /// <para>
    /// log の購読と mode 変化の購読は static constructor で毎回張る。Domain Reload が有効な Play では ExitingEditMode と BeforeSceneLoad の
    /// 間で static が消えるので、購読の開始を「計画を書いた時」にすると起動の失敗を取り逃がす。観測するかは SessionState の record が決める。
    /// </para>
    /// <para>
    /// 新しい押下だけが登録（<see cref="PlayHostAccess"/>）を読む。batch と Test Runner の Scene の除外は登録の読取より先に当て、明示の未採用は
    /// 何もせず、未準備・不正は Play を止めて理由を record に残す。購読・再入・log・reload・待ちの閉じ・ledger の戻しは登録に依らない。
    /// </para>
    /// </summary>
    [InitializeOnLoad]
    internal static class PlayEntryInterceptor
    {
        /// <summary>入口が読む登録（製品の読取器）。</summary>
        private static PlayHostAccess Access => PlayHostAccess.Default;

        private static readonly PlayEntryTransaction Transaction = new(new PlayEntryPorts
        {
            CollectFacts = validate => CollectFacts(Access, validate, null),
            CollectPinnedFacts = (validate, pinned) => CollectFacts(Access, validate, pinned),
            CancelPlay = () => EditorApplication.isPlaying = false,
            ShowPendingHost = refusal => Debug.LogWarning(PlayEntryRecord.LogPrefix + refusal.Reason),
            IsIdle = () => !EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode,
            ApplyForOnePlay = ContentDeliveryPlayBridge.ApplyForOnePlay,
            AlignFastMode = AlignFastMode,
            EnterPlaymode = EditorApplication.EnterPlaymode,
            PublishPlanned = PublishPlanned,
            PublishBlocked = PublishBlocked,
            ConfirmSaveScenes = EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo,
            ReplaceWithEmptyScene = () => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single),
            // 起動時に lifecycle へ要求する Scene の規則: 開いている Scene のうち SceneResourceMap にある物は全て要求する（今までの動きと同じで、
            // 利用者の新しい入力は無い）。map は押下の facts の登録の値（製品の登録を読み直さない）。
            PrepareSnapshotFor = facts => PrepareSnapshot(facts, PlaySnapshotSession.Prepare),
            ReleaseSnapshot = PlaySnapshotSession.Release,
            // 観測を閉じる 2 つの口（ここと EnteredEditMode）は同じ判断を通す: 閉じた観測が EnteredPlay のまま終わった Play なら起動の根を書く。
            CloseObservation = () => ContentRetentionHost.MarkLaunched(PlayEntryRecord.StopObserving()),
            OnePlayLedgerGeneration = () => ContentDeliveryPlayBridge.OnePlayLedgerGeneration,
            ReleaseOnePlayLedger = ContentDeliveryPlayBridge.ReleaseOnePlayLedger,
            EnumerateUnsavedAssets = EnumerateUnsavedAssets,
            ConfirmSaveAssets = ConfirmSaveAssets,
            DiscardSaveAssetsResponse = () => SessionState.EraseString(SaveAssetsResponseKey),
            SaveAssets = AssetDatabase.SaveAssets,
            ApplyImports = AssetDatabase.Refresh,
            IsCompilingOrUpdating = () => EditorApplication.isCompiling || EditorApplication.isUpdating,
            RunOverlay = RunOverlay,
            StartAcquisition = () => StartPlayAcquisition(ContentAcquireLauncher.DefaultPorts()),
            // 押下で固定した宣言で取得を始め、合流の key も同じ宣言で作る（保存値を読み直さない）。
            StartAcquisitionFor = pinned => StartPlayAcquisition(ContentAcquireLauncher.DefaultPorts(pinned.Host, pinned.Declaration, pinned.Supply)),
            SameAcquisitionInputsFor = (id, pinned) =>
                (ContentAcquireLauncher.SameInputsAsNow(ContentAcquireLauncher.DefaultPorts(pinned.Host, pinned.Declaration, pinned.Supply), id, out var reason), reason),
            ChooseSupplyAgain = pinned => SharedBuildChoice.Choose(pinned.Host, pinned.Declaration, pinned.Route, ContentPinFile.DefaultPath).Supply,
            RunningAcquisitionId = () => ContentAcquireLauncher.RunningOperationId,
            FindAcquisitionOutcome = id => ContentAcquireLauncher.TryGetOutcome(id, out var outcome) ? outcome : null,
            SameAcquisitionInputs = id => (ContentAcquireLauncher.SameInputsAsNow(id, out var reason), reason),
            PublishAcquiring = PlayEntryRecord.BeginAcquiring,
        });

        internal static ContentAcquireStart StartPlayAcquisition(ContentAcquirePorts ports) =>
            ContentAcquireLauncher.Start(ports, ContentAcquireTriggers.PlayEntry);

        /// <summary>
        /// 未保存の asset の確認への、1 回だけの先置きの応答（<see cref="SaveAssetsResponseSave"/> か <see cref="SaveAssetsResponseCancel"/>）。
        /// 実 Editor の判定は eval で modal の dialog に答えられないので、この口だけを足す。確認の段に着いた時に 1 回読んで消し、
        /// 検出が 0 件で確認を出さない時も消す（残った応答が後の Play の確認に勝手に答えない）。無ければ dialog を出す。
        /// </summary>
        internal const string SaveAssetsResponseKey = "OSM.PlayEntry.SaveAssetsResponse.v1";
        internal const string SaveAssetsResponseSave = "save";
        internal const string SaveAssetsResponseCancel = "cancel";

        static PlayEntryInterceptor()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.update += Transaction.OnTick;
            Application.logMessageReceived += OnLogMessage;
            // snapshot の Scene が起動の後に別の供給元から読み直されたら record と Warning に出す（domain reload の後もここで張り直す）。
            PlaySnapshotSession.SourceChanged += PlayEntryRecord.MarkSourceChanged;
            // 窓の復元時に Editor API を呼ばないよう、Toolbar の購読は domain の初期化で行う。
            if (!Application.isBatchMode)
            {
                PlayEntryRecord.Changed += PlayEntryWindow.RefreshToolbar;
                EditorApplication.playModeStateChanged += _ => PlayEntryWindow.RefreshToolbar();
            }
            // script の reload の直前: transaction を閉じ、判定を待っていた押下を理由つきの Blocked で record に残す。
            AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
            CloseInterruptedWait();
            ResumeAwaitingPlay();
        }

        /// <summary>
        /// script の reload の直前。transaction を閉じ（以後の tick と ExitingEditMode は何もしない）、取り消した押下の判定を待っていた
        /// 時だけ、返った計画を record に保存する（record は保存だけ。窓は reload の直前なので開かず、reload の後に record から出る）。
        /// 本体の全体を囲み、例外（保存、Changed の購読者の Toolbar の更新など）を外へ出さない: 同じ時点の launcher の取消を止めない。
        /// </summary>
        private static void OnBeforeAssemblyReload() => PublishBeforeAssemblyReload(Transaction);

        internal static void PublishBeforeAssemblyReload(PlayEntryTransaction transaction)
        {
            try
            {
                var (plan, facts) = transaction.OnBeforeAssemblyReload();
                if (plan != null) PlayEntryRecord.MarkBlocked(facts, plan, plan.Refusal ?? throw new InvalidOperationException("A blocked Play requires a refusal."));
            }
            catch (Exception ex)
            {
                try { Debug.LogException(ex); }
                catch (Exception) { }
            }
        }

        /// <summary>
        /// Editor の起動と domain reload の後: 取得の待ちはメモリにあり reload で消えるので、record が取得の待ちのまま残っていれば閉じる。
        /// 待っていた id の結果が残っていれば record に写す（閉じるかと計画は <see cref="PlayEntryDecision.CloseInterruptedWait"/> が決める）。
        /// </summary>
        internal static void CloseInterruptedWait()
        {
            try
            {
                var document = PlayEntryRecord.Load();
                if (document == null) return;
                var acquisition = document.record.acquisition;
                var outcome = acquisition != null && ContentAcquireLauncher.TryGetOutcome(acquisition.operationId, out var found) ? found : null;
                var plan = PlayEntryDecision.CloseInterruptedWait(document.record.state, acquisition, outcome);
                if (plan != null) PlayEntryRecord.CloseInterrupted(plan);
            }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        /// <summary>
        /// Editor の起動と domain reload の後: 前の domain が Play に入る計画を書いたまま EnteredPlayMode を見ずに reload した（入口の EnterPlaymode の
        /// 後に Play の前の reload が先に起きた、Domain Reload が有効な Play の移行の途中）なら、その Play の待ちを引き取る。Play に入らなければ
        /// 最初の idle の tick で観測を閉じ、入れば EnteredPlayMode が待ちを消す。
        /// </summary>
        private static void ResumeAwaitingPlay()
        {
            try
            {
                if (PlayEntryRecord.IsAwaitingPlay(PlayEntryRecord.Load())) Transaction.ResumeAwaitingPlay();
            }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        /// <summary>入口が何もしていない（再 Play も取得の待ちも無い）。取得の依頼の処理はこの時だけ取得を始める。</summary>
        internal static bool IsEntryIdle => Transaction.IsEntryIdle;

        /// <summary>入口が Play を待たせて取得の終わりを待っている。</summary>
        internal static bool IsWaitingForAcquisition => Transaction.CurrentPhase == PlayEntryTransaction.Phase.Acquiring;

        /// <summary>窓の「Stop waiting for Play」。この Play の待ちだけを捨てる（取得は続く）。待っていなければ何もしない。</summary>
        internal static bool AbandonWait() => Transaction.AbandonWait();

        /// <summary>
        /// 複製の準備。起動時に要求する Scene を押下の facts の登録（<see cref="PlayEntryFacts.Host"/>）の map で決めて <paramref name="prepare"/> に渡す
        /// （製品は <see cref="PlaySnapshotSession.Prepare"/>）。facts に登録が無い時だけ製品の登録を読む。
        /// </summary>
        internal static void PrepareSnapshot(PlayEntryFacts? facts, Action<Func<string, bool>> prepare) =>
            prepare(ReadSceneResourceMapNames(facts?.Host ??
                throw new InvalidOperationException("Snapshot preparation requires the captured Play host.")).Contains);

        /// <summary>SceneResourceMap の Scene 名（Prepare の時点の登録の map の asset から読む。map が無ければ例外で、入口は準備の失敗として扱う）。</summary>
        private static HashSet<string> ReadSceneResourceMapNames(PlayEntryHost host)
        {
            var map = AssetDatabase.LoadAssetAtPath<SceneResourceMap>(host.SceneResourceMapPath);
            if (map == null) throw PlayRefusal.MissingMap(host.SceneResourceMapPath).ToException();
            return new HashSet<string>(map.SceneResources.Where(x => x != null).Select(x => x.Identity), StringComparer.Ordinal);
        }

        /// <summary>
        /// load 済みで Dirty の asset（<c>Assets/</c> の下、Scene 以外）の path。<c>Assets/</c> の外は built-in と package の object が
        /// 数百件 Dirty と出るので数えない。load されていない asset、Undo の履歴だけの変更、import の設定の未適用の変更は検出に掛からない
        /// （既知の限界。掛からない Dirty は確認なしで複製の保存に書かれうる）。
        /// </summary>
        internal static IReadOnlyList<string> EnumerateUnsavedAssets()
        {
            var paths = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var item in Resources.FindObjectsOfTypeAll<UnityEngine.Object>())
            {
                // 破棄されうる UnityEngine.Object なので == で判定する（偽 null）。
                if (item == null || !EditorUtility.IsPersistent(item) || !EditorUtility.IsDirty(item)) continue;
                var path = AssetDatabase.GetAssetPath(item);
                if (path.StartsWith("Assets/", StringComparison.Ordinal) && !path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                    paths.Add(path);
            }
            return paths.ToArray();
        }

        private static bool ConfirmSaveAssets(IReadOnlyList<string> unsaved, string message)
        {
            var response = SessionState.GetString(SaveAssetsResponseKey, string.Empty);
            SessionState.EraseString(SaveAssetsResponseKey);
            if (response.Length != 0) return string.Equals(response, SaveAssetsResponseSave, StringComparison.Ordinal);
            return EditorUtility.DisplayDialog("Play with local edits", message, "Save and continue", "Cancel");
        }

        /// <summary>
        /// 上書きの段の実物。base は候補の検証した install（目的 build）か、単位の候補の revision（索引の digest で同一性を決める）。
        /// 他の供給元は今準備した複製のうち map にある Scene。
        /// </summary>
        internal static PlayEntryOverlayResult RunOverlay(PlayEntryFacts facts)
        {
            var candidate = facts.Candidate ?? throw new InvalidOperationException("The overlay plan needs a verified candidate.");
            // 押下の facts の登録と宣言で計画する（保存値を読み直さない）。
            var host = facts.Host ?? throw new InvalidOperationException("Overlay preparation requires the captured Play host.");
            var declaration = host.Find(facts.RunPurpose);
            var supplied = PlayEntryOverlay.SuppliedSceneKeys(PlaySnapshotSession.Declaration.Select(x => x.Identity), ReadSceneResourceMapNames(host));
            var overlayContentSet = host.OverlayContentSetOf(declaration);
            PlayEntryOverlayPorts ports;
            if (candidate.Form == ContentRevisionForm.Units)
            {
                // 単位の候補を選んだのと同じ設定の関数で cache root を読む（入口と launcher で 2 つに読まない）。
                var unitBase = new ContentUnitOverlayBase(ContentAcquireLauncher.LoadSettings(host, declaration.Name).CacheRoot, facts.SupplyName,
                    VerifyPlayLauncher.Target, candidate.Revision, candidate.IndexSha256);
                ports = host.UnitOverlayPorts(declaration, unitBase, supplied, overlayContentSet, () => EditorApplication.timeSinceStartup);
            }
            else
            {
                var install = candidate.Install
                              ?? throw new InvalidOperationException("The verified installed revision has no install result for the overlay plan.");
                ports = host.OverlayPorts(declaration, install, supplied, overlayContentSet, () => EditorApplication.timeSinceStartup);
            }
            // 供給は押下が選んだ値を渡す（同名なら null のまま、今までの経路を通す）。
            if (facts.IsAliasedSupply) ports.AliasedSupply = (facts.RunPurpose, facts.Supply);
            return PlayEntryOverlay.Run(ports);
        }

        /// <summary>回復操作「空 Scene で Play」。保存を拒まれたら偽。</summary>
        internal static bool RecoverInEmptyScene()
        {
            var read = Access.ReadForOperation();
            if (read.IsReady) return Transaction.RecoverInEmptyScene();
            Debug.LogWarning(PlayEntryRecord.LogPrefix + read.Reason);
            return false;
        }

        /// <summary>Play mode の通知の分配（製品の購読と test が同じ経路を通る）。</summary>
        internal static void OnPlayModeStateChanged(PlayModeStateChange change) => OnPlayModeStateChanged(change, Transaction);

        internal static void OnPlayModeStateChanged(PlayModeStateChange change, PlayEntryTransaction transaction,
            Func<PlayHostRead>? readHost = null, Action? openWindow = null)
        {
            switch (change)
            {
                case PlayModeStateChange.ExitingEditMode:
                    transaction.OnExitingEditMode();
                    break;
                case PlayModeStateChange.EnteredPlayMode:
                {
                    var owned = transaction.OnEnteredPlayMode();
                    if (!owned) break;
                    PlayEntryRecord.ClearActiveAdmission();
                    PlayEntryRecord.MarkEnteredPlay(EditorApplication.timeSinceStartup, true);
                    // 窓は登録が Ready で、この Play が入口の計画を書いた押下の Play の時だけ（古い record の存在を押下とみなさない）。
                    if ((readHost ?? Access.Read)().IsReady && (openWindow != null || !Application.isBatchMode)
                        && PlayEntryRecord.Load()?.policy.rule != nameof(PlayEntryRule.TestRunnerScene))
                        (openWindow ?? PlayEntryWindow.OpenOncePerSession)();
                    break;
                }
                case PlayModeStateChange.ExitingPlayMode:
                {
                    // 退出中は現 Play の表示を閉じる。観測と複製の終了は EnteredEditMode が引き取る。
                    var admission = PlayEntryRecord.ActiveAdmissionId;
                    if (admission.Length != 0 &&
                        PlayEntryRecord.Load() is { record: { observing: true } record } && record.admissionId == admission)
                        PlayEntryRecord.ClearActiveAdmission();
                    break;
                }
                case PlayModeStateChange.EnteredEditMode:
                {
                    // record の後始末は、入口が今観測している Play（受理済みの押下の所有）だけに行う。登録の状態は見ない（非 Ready でも
                    // 受理済みの観測は閉じる）。観測を閉じた古い record は、未採用の通常の Play の終わりでも書き換えない。
                    if (PlayEntryRecord.Load() is not { record: { observing: true } }) break;
                    if (PlayEntryRecord.ActiveAdmissionId.Length != 0) PlayEntryRecord.ClearActiveAdmission();
                    // 旧押下の観測が持つ複製を、現在の登録状態から独立して閉じる。
                    PlaySnapshotSession.Release();
                    PlayEntryRecord.MarkCopiesRemoved(PlaySnapshotSession.HasNoCopiesOnDisk);
                    // 起動の根は観測が EnteredPlay のまま閉じた時だけ書く（MarkEnteredPlay の時点では観測の窓の中の失敗がまだ分からない）。
                    ContentRetentionHost.MarkLaunched(PlayEntryRecord.StopObserving());
                    // 取り込みと由来、複製の残りは Play の後でないと揃わないので、snapshot の Play は終わった時にもう 1 行出す。
                    if (PlayEntryRecord.Load() is { policy: { snapshot: { Length: > 0 } } } finished)
                        Debug.Log(PlayEntryRecord.FormatConsoleLine(finished));
                    break;
                }
            }
        }

        private static void OnLogMessage(string condition, string stackTrace, LogType type) =>
            PlayEntryRecord.ObserveLog(condition, type, EditorApplication.timeSinceStartup);

        private static void PublishPlanned(PlayEntryFacts? facts, PlayEntryPlan plan)
        {
            var snapshot = PlayEntryDecision.IsSnapshotRule(plan.Rule)
                ? PlaySnapshotSession.Declaration.Select(x => new PlayEntryRecord.SnapshotScene
                    { identity = x.Identity, sourcePath = x.SourcePath, dirty = x.WasDirty, sha256 = x.Sha256, active = x.IsActive }).ToArray()
                : null;
            PlayEntryRecord.BeginPlanned(facts, plan, snapshot);
            foreach (var warning in plan.Warnings) Debug.LogWarning(PlayEntryRecord.LogPrefix + warning);
        }

        private static void PublishBlocked(PlayEntryFacts? facts, PlayEntryPlan plan)
        {
            PlayEntryRecord.MarkBlocked(facts, plan, plan.Refusal ?? throw new InvalidOperationException("A blocked Play requires a refusal."));
            if (!Application.isBatchMode && Access.Read().IsReady) PlayEntryWindow.ShowBlocked();
        }

        private static void AlignFastMode()
        {
            // Settings は UnityEngine.Object なので、破棄されうる値を ?? で判定しない（偽 null）。
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null) throw PlayRefusal.MissingAddressablesSettings().ToException();
            var index = settings.DataBuilders.FindIndex(x => x is BuildScriptFastMode);
            // ActivePlayerDataBuilderIndex と違い、こちらの保存先は Library/ で追跡 file を dirty にしない。
            settings.ActivePlayModeDataBuilderIndex = RequireFastModeBuilder(index);
            Debug.Log(PlayEntryRecord.LogPrefix + "Addressables Play Mode Script set to 'Use Asset Database' for source Play.");
        }

        internal static int RequireFastModeBuilder(int index) =>
            index >= 0 ? index : throw PlayRefusal.MissingFastModeBuilder().ToException();

        /// <summary>取得の操作が走っている間の、候補の段の拒否の理由（固定の句 <c>Content acquisition is running</c> を含む）。</summary>
        internal const string AcquisitionRunningReason =
            "Content acquisition is running; cancel it or wait until it finishes, then press Play again.";

        /// <summary>
        /// 取得の操作が走っている間は候補を選ばず（検証もしない）、理由を返す。走っていなければ選択の結果をそのまま返す。
        /// 取得は対象を決める間と manifest の先の読みの間は cache の lock を持たないので、lock の拒否には頼れない: その間に検証した revision を、
        /// 後で取得の容量の確保が消しうる。走っていることで拒否すれば、同じ Editor の中で検証から登録までの間に取得の install が入らない
        /// （取得は Play の間と移行の間に始まらない）。判定の規則と回復の値は変えない（候補なしとして扱われる）。
        /// </summary>
        internal static PlayEntryCandidateSelection SelectUnlessAcquiring(bool acquisitionRunning, Func<PlayEntryCandidateSelection> select) =>
            acquisitionRunning ? new PlayEntryCandidateSelection(null, AcquisitionRunningReason, Array.Empty<string>()) : select();

        /// <summary>
        /// 押下の事実を集める。宣言と経路は <paramref name="pinned"/>（押下で固定した値）、無ければ「1 回の Play で戻す」ledger の対
        /// （検証 Play・From published directory が受理した宣言）、無ければ保存値の順で決める。batch と Test Runner の Scene は登録より先に返す。
        /// 未採用は <see cref="PlayEntryFacts.HostUnadopted"/>、未準備・不正と、ledger の対の片欠け・未登録の宣言は例外（入口が理由つきで止める）。
        /// </summary>
        internal static PlayEntryFacts CollectFacts(PlayHostAccess access, bool validateCandidate, PlayEntrySelection? pinned)
        {
            if (Application.isBatchMode) return new PlayEntryFacts { IsBatchMode = true };
            var openScenes = new List<string>();
            var loadedScenes = new List<(string Name, string Path)>();
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                openScenes.Add(scene.name);
                if (scene.isLoaded) loadedScenes.Add((scene.name, scene.path));
            }
            return CollectFacts(access, validateCandidate, pinned, openScenes, loadedScenes, PlayTestRunner.IsActive());
        }

        /// <summary>
        /// batch の除外の後の押下の事実（開いている Scene の名前と、load 済みの Scene を受ける）。製品の <see cref="CollectFacts(PlayHostAccess, bool, PlayEntrySelection?)"/>
        /// は Editor の Scene を読んでここへ渡すだけで、test は batch の test runner からも別の登録で同じ本体を通す。
        /// </summary>
        internal static PlayEntryFacts CollectFacts(PlayHostAccess access, bool validateCandidate, PlayEntrySelection? pinned,
            IReadOnlyList<string> openScenes, IReadOnlyList<(string Name, string Path)> loadedScenes, bool isTestRunner = false)
        {
            var facts = new PlayEntryFacts { IsTestRunnerScene = isTestRunner };
            if (facts.IsTestRunnerScene) return facts;

            var registration = pinned == null ? access.ReadForOperation() : access.ReadPinned(pinned.Host);
            if (registration.IsUnadopted)
            {
                facts.HostUnadopted = true;
                return facts;
            }
            if (registration.State == PlayHostState.NotReady)
            {
                facts.PendingHost = registration.Refusal;
                return facts;
            }
            var host = registration.Require();
            facts.Host = host;
            var selection = SelectionOf(host, pinned);
            facts.Selection = selection;
            var commandLine = Environment.GetCommandLineArgs();
            var appConfig = File.Exists(host.AppConfigPath) ? File.ReadAllText(host.AppConfigPath) : null;
            var declaration = host.Find(selection.Declaration);
            facts.RunPurpose = declaration.Name;
            facts.Route = selection.Route;
            facts.JsonLayer = ReadJsonLayer(appConfig);
            facts.EnvironmentLayer = ReadEnvironmentLayer(host);
            facts.CommandLineLayer = ReadCommandLineLayer(commandLine);
            facts.HasOnePlayLedger = ContentDeliveryPlayBridge.HasOnePlayLedger;
            facts.HasManualLedger = ContentDeliveryPlayBridge.HasManualLedger;
            facts.ReusableScenes = VerifyPlayLauncher.FindReusableLoadedScenes(host);
            facts.HasVariantProfile = SceneVariantRuntimeBridge.EditorSceneVariantResolver?.Invoke() != null;
            facts.OpenScenes = loadedScenes;
            facts.IsSceneReloadDisabled = EditorSettings.enterPlayModeOptionsEnabled
                                          && (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableSceneReload) != 0;
            // SceneAsset は UnityEngine.Object なので、偽 null を == で判定する。
            facts.HasPlayModeStartScene = EditorSceneManager.playModeStartScene != null;
            facts.SnapshotMatchesOpenScenes = PlaySnapshotSession.Matches(loadedScenes)
                && string.Equals(Environment.GetEnvironmentVariable(PurposeLaunchSettings.EnvironmentName(PurposeLaunchSettings.SnapshotExpectedKey, host)),
                    "true", StringComparison.Ordinal);

            var addressables = AddressableAssetSettingsDefaultObject.Settings;
            facts.IsFastMode = addressables != null && addressables.ActivePlayModeDataBuilder is BuildScriptFastMode;

            if (facts.Route == PlayEntryRoute.Source)
            {
                var settings = PurposeLaunchSettings.PlayAs(declaration, host);
                facts.SourceEnvironment = settings.PlacedEnvironment;
                facts.ConflictReason = (addressables == null ? PlayRefusal.MissingAddressablesSettings() : null)
                                       ?? PlayAsLauncher.CheckLaunchConflicts(settings.Controlled, commandLine, host)
                                       ?? PlayAsLauncher.CheckEmptyLowerLayer(settings.RequiresEmptyLowerLayer, appConfig, host.AppConfigPath);
                return facts;
            }

            facts.ConflictReason = facts.Route == PlayEntryRoute.BuiltWithOpenScenes
                ? PlayAsLauncher.CheckLaunchConflicts(PurposeLaunchSettings.SnapshotPlayConfigKeys(declaration.RuntimeDefaults), commandLine, host)
                  ?? SnapshotFirstSceneConflict(appConfig, host.AppConfigPath)
                : facts.Route == PlayEntryRoute.BuiltWithLocalEdits
                ? PlayAsLauncher.CheckLaunchConflicts(PurposeLaunchSettings.LocalEditsPlayConfigKeys(declaration.RuntimeDefaults), commandLine, host)
                  ?? SnapshotFirstSceneConflict(appConfig, host.AppConfigPath)
                : PlayAsLauncher.CheckLaunchConflicts(PurposeLaunchSettings.DirectoryPlayConfigKeys(declaration.RuntimeDefaults), commandLine, host);
            var supply = host.Find(selection.Supply);
            facts.Supply = supply.Name;
            if (validateCandidate)
            {
                // launcher と同じ設定の関数で読む（cache root・予算・取得元を入口と launcher で 2 つに読まない）。宣言は押下の選択。
                var acquireSettings = ContentAcquireLauncher.LoadSettings(host, declaration.Name);
                var cacheRoot = acquireSettings.CacheRoot;
                // 取得で選んだ base の記録（無ければ今の並び。読めなくても例外を漏らさず Warning になる）と、checkout の pin（あれば pin の組
                // だけが候補。読めない pin は例外を漏らさず候補なしの理由になる）。
                var baseSelection = ContentBaseSelection.Read(ContentBaseSelection.DefaultPath, cacheRoot, supply.Name, VerifyPlayLauncher.Target);
                var pin = ContentPinFile.Read(ContentPinFile.DefaultPath, supply.Name, VerifyPlayLauncher.Target);
                var running = ContentAcquireLauncher.IsRunning;
                // 選択の評価のたびに、この checkout の選択の根を宣言する（選択そのものは根を読まない）。取得の間は取得が終わりに宣言する。
                var retention = running ? null : ContentRetentionHost.DeclareSelection(
                    new ContentRetentionHost.Inputs(cacheRoot, supply.Name, pin, baseSelection, acquireSettings.DiskBudgetBytes));
                var candidates = SelectUnlessAcquiring(running, () => PlayEntryCandidates.Select(cacheRoot, supply,
                    VerifyPlayLauncher.Target, host.FirstSceneOf, baseSelection, pin, acquireSettings, declaration));
                facts.Candidate = candidates.Candidate;
                // 飛ばした共有ビルドの理由は、候補があれば Warning に、無ければ候補なしの理由に残す。
                facts.CandidateFailure = candidates.Candidate != null ? candidates.Failure
                    : string.Join(" ", new[] { candidates.Failure }.Concat(selection.SupplyNotes).Where(x => x.Length != 0));
                facts.CandidateAcquisitionRunning = running;
                facts.RetentionStatus = retention?.Status.ToString() ?? "";
                facts.CandidateWarnings = selection.SupplyNotes.Concat(candidates.Warnings).Concat(retention?.Warnings ?? Array.Empty<string>()).ToArray();
            }
            return facts;
        }

        /// <summary>
        /// この収集の宣言と経路。固定の値 → ledger の対 → 保存値の順。ledger の対の片欠け・未知の経路・未登録の宣言は既定へ落とさず例外。
        /// 押下の固定の値は、今の登録で宣言を解決し直す（消えていれば例外、内容の違いは呼び手が照合する）。供給は新しい押下でだけ選び、
        /// 固定の値があれば選び直さない（取得を待った後の選び直しは <see cref="PlayEntryPorts.ChooseSupplyAgain"/>）。
        /// </summary>
        internal static PlayEntrySelection SelectionOf(PlayEntryHost host, PlayEntrySelection? pinned)
        {
            var savedRunPurpose = PlayEntrySettings.RunPurposeOf(host);
            var savedRoute = PlayEntrySettings.Route;
            var ledgerGeneration = ContentDeliveryPlayBridge.OnePlayLedgerGeneration;
            if (pinned != null)
            {
                if (!host.TryFind(pinned.Declaration, out _))
                    throw PlayRefusal.MissingPinnedDeclaration(pinned.Declaration).ToException();
                return PlayEntrySelection.Resolve(host, pinned.Declaration, pinned.Route, savedRunPurpose, savedRoute, pinned.Origin, ledgerGeneration,
                    pinned.Supply, pinned.SupplyNotes);
            }
            var ledger = ContentDeliveryPlayBridge.OnePlaySelection;
            if (ledger is { } pair && (pair.Declaration.Length != 0 || pair.Route.Length != 0))
            {
                if (pair.Declaration.Length == 0 || pair.Route.Length == 0)
                    throw PlayRefusal.IncompleteLedger().ToException();
                if (!Enum.TryParse<PlayEntryRoute>(pair.Route, ignoreCase: false, out var route) || !Enum.IsDefined(typeof(PlayEntryRoute), route))
                    throw PlayRefusal.LedgerRoute(pair.Route).ToException();
                if (!host.TryFind(pair.Declaration, out _))
                    throw PlayRefusal.LedgerDeclaration(pair.Declaration).ToException();
                return Press(pair.Declaration, route, PlayEntrySelection.FromOnePlayLedger, pair.Generation);
            }
            return Press(savedRunPurpose, savedRoute, PlayEntrySelection.FromSaved, ledgerGeneration);

            PlayEntrySelection Press(string declaration, PlayEntryRoute pressed, string origin, string generation)
            {
                var choice = SharedBuildChoice.Choose(host, declaration, pressed, ContentPinFile.DefaultPath);
                return PlayEntrySelection.Resolve(host, declaration, pressed, savedRunPurpose, savedRoute, origin, generation, choice.Supply, choice.Notes);
            }
        }

        /// <summary>
        /// 混成の経路は初回 Scene を置かない。環境変数は空文字で上書きできないので、app-config（JSON の層）に空でない
        /// <c>content:firstScene</c> があれば、開いている Scene の複製と初回 Scene が重なりうるとして拒否の理由を返す。
        /// 明示設定と数える key（<see cref="PlayEntryDecision.ExplicitSettingKeys"/>）だけを残す <see cref="PlayEntryConfigLayer"/> には載らないので、本文から直接読む。環境変数とコマンドラインの層は
        /// <see cref="PlayAsLauncher.CheckLaunchConflicts"/> が拒否する。
        /// </summary>
        internal static PlayRefusal? SnapshotFirstSceneConflict(string? appConfigJson) =>
            SnapshotFirstSceneConflict(appConfigJson, PurposeLaunchSettings.AppConfigPath);

        internal static PlayRefusal? SnapshotFirstSceneConflict(string? appConfigJson, string appConfigPath)
        {
            var reason = PlayAsLauncher.CheckEmptyLowerLayer(new[] { PurposeLaunchSettings.FirstSceneKey }, appConfigJson, appConfigPath);
            return reason?.WithReason(reason.Reason + " (the first scene could overlap the open scenes).");
        }

        // 3 層とも Runtime と同じ読み手で読む。JSON は disk の file で、起動が読む bytes との一致までは保証しない（明示 addressables の Warning の理由）。

        internal static PlayEntryConfigLayer ReadJsonLayer(string? appConfigJson)
        {
            var store = NewStore();
            if (appConfigJson != null) JsonConfigFlattener.Flatten(appConfigJson, store);
            return PlayEntryConfigLayer.From(store);
        }

        internal static PlayEntryConfigLayer ReadEnvironmentLayer() => ReadEnvironmentLayer(PlayHostAccess.Default.Read().Require());

        internal static PlayEntryConfigLayer ReadEnvironmentLayer(PlayEntryHost host)
        {
            var store = NewStore();
            new EnvironmentVariableConfigProvider(host.EnvironmentPrefix).Load(store);
            return PlayEntryConfigLayer.From(store);
        }

        internal static PlayEntryConfigLayer ReadCommandLineLayer(IReadOnlyList<string> commandLine)
        {
            var store = NewStore();
            new CommandLineConfigProvider(commandLine.ToArray()).Load(store);
            return PlayEntryConfigLayer.From(store);
        }

        private static Dictionary<string, string> NewStore() => new(StringComparer.OrdinalIgnoreCase);
    }
}
