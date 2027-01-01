#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace OneStarMaker.Editor.Play
{
    /// <summary>host が cache root に対して使う store の口（test は差し替える）。</summary>
    internal interface IContentRetentionStore
    {
        /// <summary>cache root に <c>installed/</c> が在るか。無ければ宣言も回収もしない（cache root を探索のためだけに作らない）。</summary>
        bool HasInstalled { get; }
        ContentRootWriteStatus DeclareSelection(string owner, string contentSet, ContentRetentionRoot? root);
        ContentRootWriteStatus MarkLaunched(string owner, ContentRetentionRoot root, IReadOnlyList<string> units);
        ContentRootWriteStatus SetBudget(long bytes);
        long? SeedBudgetIfAbsent(long bytes);
        long? RecordedBudget();
        IReadOnlyList<ContentDeleteResult> Evict(long budgetBytes);
    }

    internal sealed class ContentRetentionPorts
    {
        internal Func<string, IContentRetentionStore> OpenStore { get; set; } = root => new CacheStorePort(root);
        internal Func<bool> IsBatchMode { get; set; } = () => Application.isBatchMode;
        /// <summary>合間の回収をこの Editor の session で試したか（SessionState。domain reload を跨ぐ）。</summary>
        internal Func<bool> IdleReclaimTried { get; set; } = () => SessionState.GetBool(IdleReclaimKey, false);
        internal Action MarkIdleReclaimTried { get; set; } = () => SessionState.SetBool(IdleReclaimKey, true);
        internal Action<string> Log { get; set; } = Debug.Log;

        internal const string IdleReclaimKey = "OSM.ContentRetention.IdleReclaimTried.v1";

        /// <summary>製品の port（test は実の store の上でこれを呼ぶ）。</summary>
        internal sealed class CacheStorePort : IContentRetentionStore
        {
            private readonly string _root;
            private ContentCacheStore? _store;
            internal CacheStorePort(string root) => _root = root;
            private ContentCacheStore Store => _store ??= new ContentCacheStore(_root);
            public bool HasInstalled => Directory.Exists(Path.Combine(_root, "installed"));
            public ContentRootWriteStatus DeclareSelection(string owner, string contentSet, ContentRetentionRoot? root) => Store.DeclareSelection(owner, contentSet, root);
            public ContentRootWriteStatus MarkLaunched(string owner, ContentRetentionRoot root, IReadOnlyList<string> units) => Store.MarkLaunched(owner, root, units);
            public ContentRootWriteStatus SetBudget(long bytes) => Store.SetBudget(bytes);
            public long? SeedBudgetIfAbsent(long bytes) => Store.SeedBudgetIfAbsent(bytes);
            // 予算の記録だけを読む（installed を歩かない。Play の押下ごとに走るので Inspect を使わない）。
            public long? RecordedBudget() => Store.ReadBudget();
            public IReadOnlyList<ContentDeleteResult> Evict(long budgetBytes) => Store.Evict(budgetBytes);
        }
    }

    /// <summary>選択の根の宣言の結果。<see cref="Warnings"/> は呼び手が今の警告の列に足す（予算の記録と設定の違い）。</summary>
    internal sealed class ContentRetentionDeclaration
    {
        internal ContentRetentionDeclaration(string status, IReadOnlyList<string> warnings) { Status = status; Warnings = warnings; }
        /// <summary><see cref="ContentRootWriteStatus"/> の名前か、<c>Skipped</c>（宣言しなかった）・<c>Failed</c>（store が投げた）。</summary>
        internal string Status { get; }
        internal IReadOnlyList<string> Warnings { get; }
        internal bool Written => Status == nameof(ContentRootWriteStatus.Written);
    }

    /// <summary>
    /// この checkout が cache root に何を宣言するか（HANDOFF S4-3c-3 の A1-16〜A1-18・A1-20）: 持ち主の名前、選択の根（pin か、取得で選んだ base）と
    /// 起動の根、予算の記録の種と照合、Editor の起動の後の合間の回収。
    /// <para>
    /// 根は選択を変えない: 候補の選択（<see cref="PlayEntryCandidates"/>）は根を読まず、ここは選択の入力（pin・選んだ base）を写すだけ。
    /// 根の書き込みの失敗（lock・読めない記録・store の例外）は Play の入口と取得の結果を変えない（log に 1 行出す）。失われるのは保持の保証だけ。
    /// </para>
    /// </summary>
    [InitializeOnLoad]
    internal static class ContentRetentionHost
    {
        internal const string LogPrefix = "[ContentRetention] ";

        static ContentRetentionHost()
        {
            // 窓のある Editor の起動の後に 1 回（domain reload の後は SessionState の印が止める）。batch の判定は RunIdleReclaim が port で行う。
            if (Application.isBatchMode) return;
            EditorApplication.update += TryIdleReclaim;
            EditorApplication.quitting += StopIdleReclaim;
            AssemblyReloadEvents.beforeAssemblyReload += StopIdleReclaim;
        }

        private static void StopIdleReclaim()
        {
            EditorApplication.update -= TryIdleReclaim;
            EditorApplication.quitting -= StopIdleReclaim;
            AssemblyReloadEvents.beforeAssemblyReload -= StopIdleReclaim;
        }

        private static void TryIdleReclaim()
        {
            var ports = new ContentRetentionPorts();
            if (ports.IdleReclaimTried()) { StopIdleReclaim(); return; }
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var registration = PlayHostAccess.Default.ReadForOperation();
            if (registration.State == PlayHostState.NotReady) return;
            StopIdleReclaim();
            if (registration.Host is { } host) RunIdleReclaim(ports, Owner(), () => ProductInputs(host));
        }

        /// <summary>
        /// 持ち主の名前: project の root の絶対 path を、区切りを <c>/</c> に揃え、末尾の区切りを除き、小文字（invariant）にした文字列。
        /// 同じ checkout は大小文字・区切り・末尾の区切りが違っても同じ名前になる。
        /// </summary>
        internal static string OwnerName(string projectRoot)
            => Path.GetFullPath(projectRoot).Replace('\\', '/').TrimEnd('/').ToLowerInvariant();

        internal static string Owner() => OwnerName(Path.GetFullPath(Path.Combine(Application.dataPath, "..")));

        /// <summary>選択の評価の入力（cache root、contentSet、pin、選んだ base の記録、設定の予算）。</summary>
        internal sealed class Inputs
        {
            internal Inputs(string cacheRoot, string contentSet, ContentPinRead pin, ContentBaseSelectionRead selection, long settingsBudget)
            { CacheRoot = cacheRoot; ContentSet = contentSet; Pin = pin; Selection = selection; SettingsBudget = settingsBudget; }
            internal string CacheRoot { get; }
            internal string ContentSet { get; }
            internal ContentPinRead Pin { get; }
            internal ContentBaseSelectionRead Selection { get; }
            internal long SettingsBudget { get; }
        }

        /// <summary>
        /// 製品の入力。登録を新しい操作の入口の判定で読む（未採用・未準備・不正は理由つきの例外で、合間の回収は宣言も回収もしない）。
        /// </summary>
        internal static Inputs ProductInputs(PlayEntryHost host)
        {
            var settings = ContentAcquireLauncher.ChooseSupply(ContentAcquireLauncher.LoadSettings(host, null));
            var declaration = host.Find(settings.Supply);
            return new Inputs(settings.CacheRoot, declaration.Name, ContentPinFile.Read(settings.PinPath, declaration.Name, VerifyPlayLauncher.Target),
                ContentBaseSelection.Read(settings.SelectionPath, settings.CacheRoot, declaration.Name, VerifyPlayLauncher.Target), settings.DiskBudgetBytes);
        }

        /// <summary>製品の口: 選択の評価（Play の押下の候補の選択、取得の開始と組を取れた後）のたびに呼ぶ。</summary>
        internal static ContentRetentionDeclaration DeclareSelection(Inputs inputs) => DeclareSelection(new ContentRetentionPorts(), Owner(), inputs);

        /// <summary>
        /// 選択の根を宣言する: pin が在れば pin、無ければ選んだ base の記録、どちらも無ければ外す（null の宣言も期限を延ばす）。
        /// 読めない pin の時は宣言しない（利用者の意図が読めないので、前の根を変えない）。cache root に <c>installed/</c> が無ければ何もしない。
        /// 同じ呼び出しで予算の記録の種（記録が無ければ設定の値を書く）と照合（違えば警告の 1 行。記録は変えない）を行う。投げない。
        /// </summary>
        internal static ContentRetentionDeclaration DeclareSelection(ContentRetentionPorts ports, string owner, Inputs inputs)
        {
            var warnings = new List<string>();
            try
            {
                var store = ports.OpenStore(inputs.CacheRoot);
                if (!store.HasInstalled) return new ContentRetentionDeclaration("Skipped", warnings);
                if (inputs.Pin.Problem.Length != 0) return new ContentRetentionDeclaration("Skipped", warnings);
                var root = SelectionRoot(inputs);
                var status = store.DeclareSelection(owner, inputs.ContentSet, root);
                if (status != ContentRootWriteStatus.Written)
                {
                    // lock が取れない・記録が読めない時は予算の照合もしない（同じ lock で失敗する。次の評価で試す）。
                    ports.Log(LogPrefix + "selection root not written (" + status + "); the cache keeps its previous roots for " + owner + ".");
                    return new ContentRetentionDeclaration(status.ToString(), warnings);
                }
                var recorded = store.SeedBudgetIfAbsent(inputs.SettingsBudget);
                if (recorded.HasValue && recorded.Value != inputs.SettingsBudget)
                    warnings.Add("The shared content cache " + inputs.CacheRoot + " uses its recorded budget of " + recorded.Value
                                 + " bytes. This checkout's " + inputs.SettingsBudget + " byte setting applies when no shared budget is recorded.");
                return new ContentRetentionDeclaration(status.ToString(), warnings);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                ports.Log(LogPrefix + "selection root not written (store failed: " + ex.Message + ").");
                return new ContentRetentionDeclaration("Failed", warnings);
            }
        }

        private static ContentRetentionRoot? SelectionRoot(Inputs inputs)
        {
            if (inputs.Pin.Pin != null) return new ContentRetentionRoot(inputs.ContentSet, inputs.Pin.Pin.Revision, inputs.Pin.Pin.ManifestSha256);
            var entry = inputs.Selection.Entry;
            return entry == null ? null : new ContentRetentionRoot(inputs.ContentSet, entry.revision, entry.manifestSha256);
        }

        /// <summary>製品の口: content の候補で入った Play の観測が <c>EnteredPlay</c> のまま終わった時に呼ぶ（それ以外は null が渡る）。</summary>
        internal static void MarkLaunched(PlayEntryRecord.Launch? launch)
        {
            if (launch == null) return;
            // 起動済みの保持の記録は受理済みの操作の後始末なので、登録の状態に依らず書く（cache root は Delivery 窓の設定だけで決まる）。
            MarkLaunched(new ContentRetentionPorts(), Owner(), VerifyPlayLauncher.ResolveCacheRoot(ContentDeliveryWindow.LoadSettings().cacheRoot), launch);
        }

        /// <summary>起動の根を書く（起動に使った単位を名指しする）。投げない。書いた状態を返す（store が投げた・書かなかった時は null）。</summary>
        internal static ContentRootWriteStatus? MarkLaunched(ContentRetentionPorts ports, string owner, string cacheRoot, PlayEntryRecord.Launch? launch)
        {
            if (launch == null) return null;
            try
            {
                var store = ports.OpenStore(cacheRoot);
                if (!store.HasInstalled) return null;
                var status = store.MarkLaunched(owner, new ContentRetentionRoot(launch.ContentSet, launch.Revision, launch.Digest), launch.BootstrapUnits);
                if (status != ContentRootWriteStatus.Written)
                    ports.Log(LogPrefix + "launch root not written (" + status + ") for " + launch.ContentSet + " " + launch.Revision + ".");
                return status;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                ports.Log(LogPrefix + "launch root not written (store failed: " + ex.Message + ").");
                return null;
            }
        }

        /// <summary>
        /// Content Delivery の窓の保存。予算の欄を変えた時だけ cache root の予算の記録を書く（他の欄だけの保存では、別の checkout が書いた値を
        /// 黙って上書きしない）。書いたかを返す。投げない。
        /// </summary>
        internal static bool SaveBudget(ContentRetentionPorts ports, string cacheRoot, long previousBudget, long newBudget)
        {
            if (previousBudget == newBudget || newBudget <= 0) return false;
            try
            {
                var status = ports.OpenStore(cacheRoot).SetBudget(newBudget);
                if (status != ContentRootWriteStatus.Written) ports.Log(LogPrefix + "budget not recorded (" + status + ").");
                return status == ContentRootWriteStatus.Written;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                ports.Log(LogPrefix + "budget not recorded (store failed: " + ex.Message + ").");
                return false;
            }
        }

        /// <summary>
        /// 合間の回収（窓のある Editor の起動の後に main thread で 1 回、同期で）: この checkout の選択の根を宣言し、書けた時だけ片付けと
        /// 予算の記録までの <c>Evict</c> を呼ぶ（記録が無ければ片付けだけ）。宣言の前に回収すると、しばらく開かなかった checkout の期限の切れた
        /// 根が戻る前に、本人の pin の revision を消す。batch mode では何もしない（cache root の既定は user ごとに 1 つで、batch の Unity の起動が
        /// 開発者の cache に回収を掛けない）。印は試行で立てる（見送った session はもう試さず、次の Editor の起動で試す）。投げない。
        /// 撤去の条件: cache の lock を狭める行が、回収を止められる・待たせない形にした時に background へ移す。
        /// </summary>
        internal static void RunIdleReclaim(ContentRetentionPorts ports, string owner, Func<Inputs> inputs, PlayHostAccess? access = null)
        {
            try
            {
                if (ports.IsBatchMode() || ports.IdleReclaimTried()) return;
                // 新しい回収の開始の判定は印を立てる前（未採用・未準備・不正で印を消費しない。未採用は何もしない）。
                if (access != null)
                {
                    var host = access.Read();
                    if (host.IsUnadopted) return;
                    if (!host.IsReady)
                    {
                        ports.Log(LogPrefix + "idle reclaim skipped: " + host.Reason);
                        return;
                    }
                }
                ports.MarkIdleReclaimTried();
                var watch = Stopwatch.StartNew();
                var read = inputs();
                var store = ports.OpenStore(read.CacheRoot);
                if (!store.HasInstalled)
                {
                    ports.Log(LogPrefix + "idle reclaim skipped: the cache root has no installed content.");
                    return;
                }
                var declared = DeclareSelection(ports, owner, read);
                if (!declared.Written)
                {
                    ports.Log(LogPrefix + "idle reclaim skipped: the selection root of this checkout was not declared (" + declared.Status + ").");
                    return;
                }
                var budget = store.RecordedBudget();
                IReadOnlyList<ContentDeleteResult> results;
                string outcome;
                try
                {
                    results = store.Evict(budget ?? long.MaxValue);
                    outcome = "ok";
                }
                catch (ContentDeliveryException ex)
                {
                    results = ex.Data["DeletionResults"] as ContentDeleteResult[] ?? Array.Empty<ContentDeleteResult>();
                    outcome = ex.Code.ToString();
                }
                var evicted = results.Count(x => x.Status == ContentDeleteStatus.Deleted && x.Area == ContentCacheArea.Installed);
                ports.Log(LogPrefix + "idle reclaim ran: outcome=" + outcome + " budget=" + (budget?.ToString() ?? "-") + " evicted=" + evicted
                          + " results=" + results.Count + " ms=" + watch.ElapsedMilliseconds);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                try { ports.Log(LogPrefix + "idle reclaim skipped: " + ex.Message); }
                catch (Exception) { /* log の受け手の例外で Editor の起動を止めない */ }
            }
        }
    }
}
