#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.ContentResolution;
using OneStarMaker.Runtime.SceneSystem;
using R3;
using SampleGame.DependOnAll.Editor.Build;
using SampleGame.OutGame.Title;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace SampleGame.DependOnAll.Editor.Verification
{
    /// <summary>
    /// 窓のある Editor の実機の case（単位に分けた revision を Play ボタンで起動し季節に入る）の、game に固有の操作と観測。
    /// driver は Editor の eval から method を型で 1 行で呼び（eval の code は動的な assembly として compile され、Editor の assembly の
    /// internal の型を参照できないので public）、返る JSON を証拠に退避するだけにする。製品の動きは変えない。
    /// <para>
    /// どの method も例外を外へ投げず、JSON の <c>error</c> 欄に例外の型と message を入れて返す（eval の失敗と probe の内部の失敗を区別する）。
    /// 型の依存は compile-time に置き、名前の文字列で型や member を引かない。
    /// </para>
    /// <para>
    /// cache を変えるのは故障の注入の <see cref="DeleteFirstUnitFile"/>（壊れた cache からの取り直しを確かめる S4-3c-2 の case E が Play の外で
    /// 1 回呼ぶ）と、保持の case（S4-3c-3 の case F）の <see cref="InstallFiller"/>・<see cref="SetBudget"/> だけである。file の削除を driver ではなくここで行うのは、driver に削除の code を書かない検証の基盤の規則のため。
    /// </para>
    /// </summary>
    public static class SampleGameUnitPlayProbe
    {
        private const string TitleScene = "Title";
        private const string StartButtonName = "start-button";

        // ─── log の記録器 ───
        // Editor.log の行は種類を持たず、正常な行にも "errors=0" が出るので、種類（LogType）つきで集める。Domain Reload 無効なので
        // Play をまたいで残る。script の reload で消えた時は Read が active=false を返す（判定は「分からない」と読む）。

        private static readonly object Gate = new();
        private static readonly List<LogEntry> Entries = new();
        private static bool s_recording;

        /// <summary>記録器を空にして登録する（既に登録していれば空にするだけ）。Scene の要求の記録も空にする。</summary>
        public static string StartLogRecorder() => Guard(() =>
        {
            ClearRequests();
            lock (Gate)
            {
                Entries.Clear();
                if (!s_recording)
                {
                    Application.logMessageReceived += OnLog;
                    s_recording = true;
                }
            }
            return Json(new RecorderState { active = true, count = 0, time = Now() });
        });

        /// <summary>記録器の今の件数と、<paramref name="fromIndex"/> 以降の記録と種類ごとの件数（区間の境は driver が件数で持つ）。</summary>
        public static string ReadLogRecorder(int fromIndex) => Guard(() => Json(Snapshot(fromIndex)));

        /// <summary>記録器を外し、全ての記録を返す。Scene の要求の購読も外す（要求の記録は残し、ReadRequest で読める）。</summary>
        public static string StopLogRecorder() => Guard(() =>
        {
            UnsubscribeRequests();
            RecorderState state;
            lock (Gate)
            {
                state = Snapshot(0);
                if (s_recording) Application.logMessageReceived -= OnLog;
                s_recording = false;
            }
            return Json(state);
        });

        private static void OnLog(string condition, string stackTrace, LogType type)
        {
            var first = condition ?? string.Empty;
            var newline = first.IndexOf('\n');
            if (newline >= 0) first = first.Substring(0, newline);
            lock (Gate) Entries.Add(new LogEntry { index = Entries.Count, time = Now(), type = type.ToString(), firstLine = first });
        }

        private static RecorderState Snapshot(int fromIndex)
        {
            lock (Gate)
            {
                var slice = Entries.Skip(Math.Max(0, fromIndex)).ToArray();
                return new RecorderState
                {
                    active = s_recording, count = Entries.Count, fromIndex = fromIndex, time = Now(),
                    errors = slice.Count(x => x.type == nameof(LogType.Error)),
                    exceptions = slice.Count(x => x.type == nameof(LogType.Exception)),
                    asserts = slice.Count(x => x.type == nameof(LogType.Assert)),
                    entries = slice,
                };
            }
        }

        // ─── 観測 ───

        /// <summary>疎通の確かめ（eval から型を参照できるか）と Editor の Play の状態。</summary>
        public static string ReadPlayState() => Guard(() => Json(new PlayState
        {
            time = Now(), isPlaying = EditorApplication.isPlaying, isPaused = EditorApplication.isPaused,
            isPlayingOrWillChangePlaymode = EditorApplication.isPlayingOrWillChangePlaymode,
            hasSceneDirector = AppInitializer.CurrentSceneDirector != null,
        }));

        /// <summary>Play の入口の record（SessionState の Document をそのまま）。無ければ空の object。</summary>
        public static string ReadEntryRecord() => Guard(() =>
        {
            var snapshot = PlayEntry.ReadLastRecord();
            return snapshot.Json.Length == 0 ? Json(new Empty { time = Now() }) : snapshot.Json;
        });

        /// <summary>Scene 1 つの Stable と、要求時解決の load の記録の候補（無ければ hasRecord=false）。</summary>
        public static string ReadScene(string identity) => Guard(() =>
        {
            var director = AppInitializer.CurrentSceneDirector;
            var scene = new SceneObservation { identity = identity, time = Now(), hasSceneDirector = director != null };
            if (director == null) return Json(scene);
            scene.stable = director.IsSceneStable(identity);
            var record = director.GetContentLoadRecord(identity);
            if (record == null) return Json(scene);
            var candidate = record.Candidate;
            scene.hasRecord = true;
            scene.providerId = candidate.ProviderId;
            scene.sourceKind = candidate.SourceKind.ToString();
            scene.logicalKey = candidate.LogicalKey;
            scene.representation = candidate.Representation;
            scene.contentSet = candidate.Identity.ContentSet;
            scene.revision = candidate.Identity.Revision;
            scene.digest = candidate.Identity.Digest;
            scene.unitRevisionIndexSha256 = candidate.Facts.TryGetValue(ContentCompatibilityFactKeys.UnitRevisionIndexSha256, out var index) ? index : "";
            return Json(scene);
        });

        /// <summary>
        /// 単位ごとの installed の真偽。取得が cache に置いた索引の写しを、入口の record の取得の digest で照合して読み（写しは digest の根拠に
        /// しない）、公開の <see cref="ContentUnitAcquisition.Inspect"/> で receipt を索引と照合する。取得の前（写しが無い）は error を返し、
        /// cache に何も書かない。
        /// </summary>
        public static string ReadInstalledUnits() => Guard(() =>
        {
            var snapshot = PlayEntry.ReadLastRecord();
            if (snapshot.Json.Length == 0) throw new InvalidOperationException("The Play entry record is missing.");
            var acquisition = JsonUtility.FromJson<EntryRecord>(snapshot.Json).record.acquisition;
            if (acquisition.revision.Length == 0 || acquisition.manifestSha256.Length == 0)
                throw new InvalidOperationException("The Play entry record has no acquired revision.");
            var settings = PlayEntry.ReadState();
            var contentSet = settings.Declaration;
            var cacheRoot = settings.CacheRoot ?? throw new InvalidOperationException("The saved cache root is unavailable.");
            // 索引の写しの置き場は入口の候補の判定（PlayEntryCandidates）と同じ規則。
            var indexPath = Path.Combine(cacheRoot, "indexes", contentSet, acquisition.revision + ".json");
            if (!File.Exists(indexPath)) throw new FileNotFoundException("The revision index copy is not in the cache.", indexPath);
            var index = ContentRevisionIndex.Read(File.ReadAllBytes(indexPath), acquisition.manifestSha256);
            if (!index.IsValid) throw new InvalidOperationException("The revision index copy does not match the acquired digest: " + indexPath);
            var state = ContentUnitAcquisition.Inspect(new ContentCacheStore(cacheRoot), index);
            return Json(new InstalledUnits
            {
                time = Now(), cacheRoot = cacheRoot, contentSet = contentSet, revision = acquisition.revision,
                indexSha256 = acquisition.manifestSha256, presence = state.Presence.ToString(),
                units = state.Units.Select(x => new UnitState { name = x.Key, installed = x.Value }).ToArray(),
            });
        });

        [Serializable]
        private sealed class EntryRecord { public EntryObservation record = new(); }
        [Serializable]
        private sealed class EntryObservation { public EntryAcquisition acquisition = new(); }
        [Serializable]
        private sealed class EntryAcquisition
        {
            public string revision = "";
            public string manifestSha256 = "";
        }

        private static string RequireCacheRoot() =>
            PlayEntry.ReadState().CacheRoot ?? throw new InvalidOperationException("The saved cache root is unavailable.");

        // ─── 故障の注入（S4-3c-2 の case E） ───

        /// <summary>
        /// cache の installed の単位（<c>&lt;revision&gt;.u.&lt;unit&gt;</c>）の content の下の file のうち、相対 path の序数の順で最初の 1 つを消し、
        /// 消す前の path・大きさ・SHA-256 を返す。cache root と contentSet は Play の入口の設定（取得元と cache の設定、RunPurpose）から読む。
        /// </summary>
        public static string DeleteFirstUnitFile(string revision, string unit) => Guard(() =>
        {
            var settings = PlayEntry.ReadState();
            var cacheRoot = settings.CacheRoot ?? throw new InvalidOperationException("The saved cache root is unavailable.");
            var content = Path.Combine(cacheRoot, "installed", settings.Declaration, revision + ContentRevisionIndex.UnitSeparator + unit, "content");
            var path = Directory.GetFiles(content, "*", SearchOption.AllDirectories)
                .OrderBy(x => Path.GetRelativePath(content, x).Replace(Path.DirectorySeparatorChar, '/'), StringComparer.Ordinal)
                .FirstOrDefault() ?? throw new FileNotFoundException("The unit has no content file in the cache.", content);
            var file = ReadFile(path);
            File.Delete(path);
            file.deleted = !File.Exists(path);
            return Json(file);
        });

        /// <summary>file の在否・大きさ・SHA-256（無ければ exists=false）。</summary>
        public static string ReadFileSha256(string path) => Guard(() => Json(ReadFile(path)));

        private static UnitFile ReadFile(string path)
        {
            var file = new UnitFile { time = Now(), path = path, exists = File.Exists(path) };
            if (!file.exists) return file;
            file.bytes = new FileInfo(path).Length;
            using var stream = File.OpenRead(path);
            using var sha = System.Security.Cryptography.SHA256.Create();
            file.sha256 = string.Concat(sha.ComputeHash(stream).Select(x => x.ToString("x2")));
            return file;
        }

        [Serializable]
        private sealed class UnitFile
        {
            public string time = "";
            public string path = "";
            public bool exists;
            public long bytes;
            public string sha256 = "";
            public bool deleted;
        }

        /// <summary>Title の開始の操作を送れる状態か（Title が Stable で、start-button が在るか）。送らない。</summary>
        public static string ReadTitleStart() => Guard(() =>
        {
            var director = AppInitializer.CurrentSceneDirector;
            return Json(new TitleStart
            {
                time = Now(), titleStable = director != null && director.IsSceneStable(TitleScene), startButtonFound = FindStartButton() != null,
            });
        });

        /// <summary>
        /// Title の開始の操作を 1 回だけ送る（start-button へ NavigationSubmitEvent）。Title が Stable で button が在る時だけ送り、送った事実と
        /// 時刻を返す。送り直しはしない（呼ぶのは driver の 1 回だけ）。Home から先は game の流れに任せる。
        /// </summary>
        public static string SendTitleStart() => Guard(() =>
        {
            var director = AppInitializer.CurrentSceneDirector;
            var start = new TitleStart { time = Now(), titleStable = director != null && director.IsSceneStable(TitleScene) };
            var button = FindStartButton();
            start.startButtonFound = button != null;
            if (!start.titleStable || button == null) return Json(start);
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
            start.sent = true;
            start.sentTime = Now();
            return Json(start);
        });

        // ─── 保持の観測と詰め物（S4-3c-3 の case F） ───

        /// <summary>詰め物の revision の contentSet（Play の contentSet と別。根が contentSet をまたいで効くかを見る）。</summary>
        public const string FillerSet = "probe-filler";

        /// <summary>
        /// cache root（Play の入口の設定）の <see cref="ContentCacheStore.Inspect"/> の写し（entry の名前・bytes・分類・利用の順・根の持ち主、根、
        /// 予算の記録、最後の片付けの削除の結果）と、<c>control/</c> の <c>roots.json</c>・<c>usage.json</c>・<c>budget.json</c> の原文。cache は書かない。
        /// </summary>
        public static string ReadRetention() => Guard(() =>
        {
            var cacheRoot = RequireCacheRoot();
            var snapshot = new ContentCacheStore(cacheRoot).Inspect();
            var control = Path.Combine(cacheRoot, "control");
            return Json(new RetentionObservation
            {
                time = Now(), cacheRoot = cacheRoot, usedBytes = snapshot.UsedBytes, hasBudget = snapshot.BudgetBytes != null,
                budgetBytes = snapshot.BudgetBytes ?? 0, reclaimableBytes = snapshot.ReclaimableBytes, usageComplete = snapshot.UsageComplete,
                entries = snapshot.Entries.Select(x => new RetentionEntry
                {
                    contentSet = x.ContentSet, name = x.Revision, bytes = x.Bytes, retentionClass = x.Class.ToString(), useOrder = x.UseOrder,
                    installedUtc = x.InstalledUtc.ToString("o"), lastUsedUtc = x.LastUsedUtc?.ToString("o") ?? "", rootOwners = x.RootOwners.ToArray(),
                }).ToArray(),
                roots = snapshot.Roots.Select(x => new RetentionRootRow
                {
                    owner = x.Owner, kind = x.Kind.ToString(), contentSet = x.ContentSet, revision = x.Revision, digest = x.Digest,
                    launchedUnits = x.LaunchedUnits.ToArray(), lastActivityUtc = x.LastActivityUtc.ToString("o"), isActive = x.IsActive,
                }).ToArray(),
                lastSweepUtc = snapshot.LastSweep?.Utc.ToString("o") ?? "",
                lastSweep = (snapshot.LastSweep?.Results ?? Array.Empty<ContentDeleteResult>()).Select(x => new RetentionDeleteRow
                {
                    status = x.Status.ToString(), area = x.Area.ToString(), contentSet = x.ContentSet, key = x.Key, reason = x.Reason,
                }).ToArray(),
                rootsJson = ReadText(Path.Combine(control, "roots.json")), usageJson = ReadText(Path.Combine(control, "usage.json")),
                budgetJson = ReadText(Path.Combine(control, "budget.json")),
            });
        });

        /// <summary>
        /// 詰め物の revision（contentSet <see cref="FillerSet"/>、content は <paramref name="contentBytes"/> bytes の file 1 つ）を、自分で組み立てた
        /// <c>transport.json</c> で Framework の installer（<see cref="ContentInstaller"/>）に渡し、同じ cache root に入れる。installer には
        /// <paramref name="budgetBytes"/> を渡す（予算の記録が在れば installer は記録を使う）。組み立てた取得元は temp に置き、終わったら消す。
        /// 結果（入ったか、失敗の code）と前後の使用量を返す。
        /// </summary>
        public static string InstallFiller(string revision, long contentBytes, long budgetBytes) => Guard(() =>
        {
            var cacheRoot = RequireCacheRoot();
            var store = new ContentCacheStore(cacheRoot);
            var published = Path.Combine(Path.GetTempPath(), "osm-s43c3-filler", revision);
            if (Directory.Exists(published)) Directory.Delete(published, true);
            Directory.CreateDirectory(Path.Combine(published, "content"));
            var observation = new FillerInstall { time = Now(), revision = revision, contentBytes = contentBytes, budgetBytes = budgetBytes };
            try
            {
                var payload = Path.Combine(published, "content", "filler.bin");
                using (var stream = new FileStream(payload, FileMode.CreateNew, FileAccess.Write)) stream.SetLength(contentBytes);
                var manifest = new ContentTransportManifest
                {
                    version = 1, product = "OneStarMaker", contentSet = FillerSet, revision = revision, target = "StandaloneWindows64-Player",
                    unityVersion = Application.unityVersion, rootSchemaVersion = 2, playerConfigSchemaVersion = 1,
                    files = new[] { new ContentTransportFile { path = "filler.bin", size = contentBytes, sha256 = ReadFile(payload).sha256 } },
                };
                var bytes = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(manifest));
                File.WriteAllBytes(Path.Combine(published, "transport.json"), bytes);
                observation.manifestSha256 = ReadFile(Path.Combine(published, "transport.json")).sha256;
                observation.usedBefore = store.Inspect().UsedBytes;
                var request = new ContentInstallRequest(observation.manifestSha256, FillerSet, revision, "StandaloneWindows64-Player", 2,
                    budgetBytes);
                using var source = new LocalContentArtifactSource(published);
                try
                {
                    // installer の継続を main thread へ戻さない（eval は main thread で同期に待つ）。
                    var result = System.Threading.Tasks.Task.Run(() => new ContentInstaller(store).InstallAsync(request, source, CancellationToken.None))
                        .GetAwaiter().GetResult();
                    observation.state = result.AlreadyInstalled ? "AlreadyInstalled" : "Acquired";
                    observation.revisionRoot = result.RevisionRoot;
                    observation.directoryBytes = Directory.GetFiles(result.RevisionRoot, "*", SearchOption.AllDirectories).Sum(x => new FileInfo(x).Length);
                }
                catch (ContentDeliveryException ex)
                {
                    observation.state = ex.Code.ToString();
                    observation.error = ex.Message;
                }
                observation.usedAfter = store.Inspect().UsedBytes;
                return Json(observation);
            }
            finally
            {
                if (Directory.Exists(published)) Directory.Delete(published, true);
            }
        });

        /// <summary>cache root の予算の記録を書く（<see cref="ContentCacheStore.SetBudget(long)"/>）。書いた状態を返す。</summary>
        public static string SetBudget(long bytes) => Guard(() => Json(new BudgetWrite
        {
            time = Now(), bytes = bytes, status = new ContentCacheStore(RequireCacheRoot()).SetBudget(bytes).ToString(),
        }));

        /// <summary>directory を別の名前へ移す（取得元を止める・戻す）。移した後の両方の在否を返す。</summary>
        public static string MoveDirectory(string from, string to) => Guard(() =>
        {
            Directory.Move(from, to);
            return Json(new DirectoryMove { time = Now(), from = from, to = to, fromExists = Directory.Exists(from), toExists = Directory.Exists(to) });
        });

        private static string ReadText(string path) => File.Exists(path) ? File.ReadAllText(path) : "";

        [Serializable]
        private sealed class RetentionObservation
        {
            public string time = "";
            public string cacheRoot = "";
            public long usedBytes;
            public bool hasBudget;
            public long budgetBytes;
            public long reclaimableBytes;
            public bool usageComplete;
            public RetentionEntry[] entries = Array.Empty<RetentionEntry>();
            public RetentionRootRow[] roots = Array.Empty<RetentionRootRow>();
            public string lastSweepUtc = "";
            public RetentionDeleteRow[] lastSweep = Array.Empty<RetentionDeleteRow>();
            public string rootsJson = "";
            public string usageJson = "";
            public string budgetJson = "";
        }

        [Serializable]
        private sealed class RetentionEntry
        {
            public string contentSet = "";
            public string name = "";
            public long bytes;
            public string retentionClass = "";
            public long useOrder;
            public string installedUtc = "";
            public string lastUsedUtc = "";
            public string[] rootOwners = Array.Empty<string>();
        }

        [Serializable]
        private sealed class RetentionRootRow
        {
            public string owner = "";
            public string kind = "";
            public string contentSet = "";
            public string revision = "";
            public string digest = "";
            public string[] launchedUnits = Array.Empty<string>();
            public string lastActivityUtc = "";
            public bool isActive;
        }

        [Serializable]
        private sealed class RetentionDeleteRow
        {
            public string status = "";
            public string area = "";
            public string contentSet = "";
            public string key = "";
            public string reason = "";
        }

        [Serializable]
        private sealed class FillerInstall
        {
            public string time = "";
            public string revision = "";
            public long contentBytes;
            public long budgetBytes;
            public string manifestSha256 = "";
            public string state = "";
            public string error = "";
            public string revisionRoot = "";
            public long directoryBytes;
            public long usedBefore;
            public long usedAfter;
        }

        [Serializable]
        private sealed class BudgetWrite
        {
            public string time = "";
            public long bytes;
            public string status = "";
        }

        [Serializable]
        private sealed class DirectoryMove
        {
            public string time = "";
            public string from = "";
            public string to = "";
            public bool fromExists;
            public bool toExists;
        }

        // ─── Scene の要求 ───
        // 季節の中で載らない Scene（OnDemand の Title、Session の終わりの Result）を Play の途中で載せ、その Scene がどの供給元から
        // 読まれ、置いた GameObject の script が解決されたかを、要求ごとの記録に残す。Result は Stable で Session を出て unload され、
        // unload の後は GetContentLoadRecord が null を返すので、候補と component は Loaded の通知の時点で取り、区間の後に読む。

        private static readonly Dictionary<string, SceneRequest> Requests = new(StringComparer.Ordinal);

        /// <summary>
        /// SceneDirector の public の Add で Scene を 1 回要求し、待たずに送った事実と時刻を返す。要求の終わり・状態の遷移・
        /// Loaded の時点の候補と <paramref name="observedObject"/>（空でなければ）の名前の GameObject の component は
        /// <see cref="ReadRequest"/> で読む。同じ identity を 2 回要求しない（driver が送るのは 1 回だけ。2 回目は error を返す）。
        /// </summary>
        public static string RequestScene(string identity, string observedObject) => Guard(() =>
        {
            var director = AppInitializer.CurrentSceneDirector;
            var sent = new RequestSent { identity = identity, observedObject = observedObject ?? "", time = Now(), hasSceneDirector = director != null };
            if (director == null) return Json(sent);
            var request = new SceneRequest(identity, observedObject ?? "");
            lock (Gate)
            {
                if (Requests.ContainsKey(identity)) throw new InvalidOperationException("The scene was already requested in this recording: " + identity);
                Requests[identity] = request;
            }
            // 購読は Add を呼ぶ前に付ける（要求の中で同期に進む遷移と Loaded の通知を落とさない）。外すのは Stable か unload に
            // 達した時、要求が Faulted・Canceled で終わった時、記録器の開始・停止の時（どの道でも購読を残さない）。
            request.Attach(director.OnSceneEvent.Subscribe(e => OnSceneEvent(request, director, e)));
            request.Record.sentTime = Now();
            RunRequest(director, request).Forget();
            sent.sent = true;
            sent.sentTime = request.Record.sentTime;
            return Json(sent);
        });

        /// <summary>その identity の要求の記録。要求していなければ requested=false。</summary>
        public static string ReadRequest(string identity) => Guard(() =>
        {
            SceneRequest? request;
            lock (Gate) Requests.TryGetValue(identity, out request);
            if (request == null) return Json(new RequestRecord { identity = identity, time = Now() });
            return Json(request.Snapshot());
        });

        private static async UniTaskVoid RunRequest(SceneDirector director, SceneRequest request)
        {
            // 取消の token は渡さない（driver の要求は Play の終わりまで生きる）。
            string error;
            try
            {
                var outcome = await director.Add(request.Identity).Outcome;
                if (outcome.Status == SceneRequestStatus.Ready)
                {
                    request.Finish("Succeeded", "");
                    return;
                }

                // Outcome は例外を投げない。Scene の hook やロードの元の例外が在れば、その型を記録に残す。
                var failure = outcome.End?.Failure ?? outcome.CleanupFailure;
                if (failure is OperationCanceledException)
                {
                    request.Finish("Canceled", Describe(failure));
                    return;
                }

                error = failure != null
                    ? Describe(failure)
                    : "status=" + outcome.Status + " end=" + outcome.End?.Reason + " rejection=" + outcome.Rejection;
            }
            catch (Exception ex)
            {
                // 定義に無い名前など、受理の前の誤り。
                error = Describe(ex);
            }

            // 要求の失敗は記録の Faulted と Error の log の両方に残す（記録器と Editor.log のどちらからも読めるように）。
            request.Finish("Faulted", error);
            Debug.LogError("[SampleGameUnitPlayProbe] RequestScene failed: scene=" + request.Identity + " " + error);
        }

        private static string Describe(Exception failure) => failure.GetType().FullName + ": " + failure.Message;

        private static void OnSceneEvent(SceneRequest request, SceneDirector director, SceneEvent sceneEvent)
        {
            if (!string.Equals(sceneEvent.SceneIdentify, request.Identity, StringComparison.Ordinal)) return;
            request.AddTransition(sceneEvent.Type + ":" + sceneEvent.State + "@" + Now());
            if (sceneEvent.Type == SceneEventType.StateChanged && sceneEvent.State == SceneState.Loaded)
            {
                // load の記録は Loaded の遷移より前に付く（SceneDirector が Unity の Scene の load の直後に付ける）。
                var record = director.GetContentLoadRecord(request.Identity);
                request.CaptureLoaded(record?.Candidate, ObserveObject(request.ObservedObject));
            }
            if (sceneEvent.State == SceneState.Stable || sceneEvent.Type == SceneEventType.Removed || sceneEvent.Type == SceneEventType.CancelCleanedUp)
                request.Detach();
        }

        private static ComponentObservation ObserveObject(string name)
        {
            // component の型は名前の文字列で比べる（検証の patch が足す型を compile-time に参照しない。patch の無い checkout でも compile させる）。
            var observation = new ComponentObservation { name = name };
            if (name.Length == 0) return observation;
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                    {
                        if (transform == null || transform.gameObject.name != name) continue;
                        var components = transform.gameObject.GetComponents<Component>();
                        observation.found = true;
                        observation.sceneName = scene.name;
                        observation.missingScripts = components.Count(x => x == null);
                        observation.componentTypes = components.Where(x => x != null).Select(x => x.GetType().FullName ?? "").ToArray();
                        return observation;
                    }
                }
            }
            return observation;
        }

        private static void ClearRequests()
        {
            UnsubscribeRequests();
            lock (Gate) Requests.Clear();
        }

        private static void UnsubscribeRequests()
        {
            SceneRequest[] requests;
            lock (Gate) requests = Requests.Values.ToArray();
            foreach (var request in requests) request.Detach();
        }

        /// <summary>要求 1 つの記録と購読。購読の解除は何度呼んでもよい。</summary>
        private sealed class SceneRequest
        {
            private readonly List<string> _transitions = new();
            private IDisposable? _subscription;

            public SceneRequest(string identity, string observedObject)
            {
                Identity = identity;
                ObservedObject = observedObject;
                Record = new RequestRecord { identity = identity, observedObject = observedObject, requested = true };
            }

            public string Identity { get; }
            public string ObservedObject { get; }
            public RequestRecord Record { get; }

            public void Attach(IDisposable subscription)
            {
                lock (Gate) { _subscription = subscription; Record.subscribed = true; }
            }

            public void Detach()
            {
                IDisposable? subscription;
                lock (Gate) { subscription = _subscription; _subscription = null; Record.subscribed = false; }
                subscription?.Dispose();
            }

            public void AddTransition(string value)
            {
                lock (Gate) _transitions.Add(value);
            }

            public void CaptureLoaded(ContentCandidate? candidate, ComponentObservation component)
            {
                lock (Gate)
                {
                    Record.loadedObserved = true;
                    Record.loadedTime = Now();
                    Record.component = component;
                    if (candidate == null) return;
                    Record.hasRecord = true;
                    Record.providerId = candidate.ProviderId;
                    Record.sourceKind = candidate.SourceKind.ToString();
                    Record.logicalKey = candidate.LogicalKey;
                    Record.representation = candidate.Representation;
                    Record.contentSet = candidate.Identity.ContentSet;
                    Record.revision = candidate.Identity.Revision;
                    Record.digest = candidate.Identity.Digest;
                }
            }

            public void Finish(string outcome, string error)
            {
                lock (Gate)
                {
                    Record.outcome = outcome;
                    Record.error = error;
                    Record.endTime = Now();
                }
                if (outcome != "Succeeded") Detach();
            }

            public RequestRecord Snapshot()
            {
                lock (Gate)
                {
                    var copy = JsonUtility.FromJson<RequestRecord>(JsonUtility.ToJson(Record));
                    copy.time = Now();
                    copy.transitions = _transitions.ToArray();
                    return copy;
                }
            }
        }

        private static Button? FindStartButton()
        {
            foreach (var view in UnityEngine.Object.FindObjectsByType<TitleView>(FindObjectsInactive.Exclude))
            {
                if (view == null) continue;
                var button = view.Root.Q<Button>(StartButtonName);
                if (button != null) return button;
            }
            return null;
        }

        private static string Guard(Func<string> body)
        {
            try { return body(); }
            catch (Exception ex) { return Json(new Failure { time = Now(), error = ex.GetType().FullName + ": " + ex.Message }); }
        }

        private static string Json(object value) => JsonUtility.ToJson(value);
        private static string Now() => DateTime.UtcNow.ToString("o");

        [Serializable] private sealed class Empty { public string time = ""; }
        [Serializable] private sealed class Failure { public string time = ""; public string error = ""; }

        [Serializable]
        private sealed class LogEntry
        {
            public int index;
            public string time = "";
            public string type = "";
            public string firstLine = "";
        }

        [Serializable]
        private sealed class RecorderState
        {
            public bool active;
            public int count;
            public int fromIndex;
            public string time = "";
            public int errors;
            public int exceptions;
            public int asserts;
            public LogEntry[] entries = Array.Empty<LogEntry>();
        }

        [Serializable]
        private sealed class PlayState
        {
            public string time = "";
            public bool isPlaying;
            public bool isPaused;
            public bool isPlayingOrWillChangePlaymode;
            public bool hasSceneDirector;
        }

        [Serializable]
        private sealed class SceneObservation
        {
            public string identity = "";
            public string time = "";
            public bool hasSceneDirector;
            public bool stable;
            public bool hasRecord;
            public string providerId = "";
            public string sourceKind = "";
            public string logicalKey = "";
            public string representation = "";
            public string contentSet = "";
            public string revision = "";
            public string digest = "";
            public string unitRevisionIndexSha256 = "";
        }

        [Serializable]
        private sealed class InstalledUnits
        {
            public string time = "";
            public string cacheRoot = "";
            public string contentSet = "";
            public string revision = "";
            public string indexSha256 = "";
            public string presence = "";
            public UnitState[] units = Array.Empty<UnitState>();
        }

        [Serializable]
        private sealed class UnitState
        {
            public string name = "";
            public bool installed;
        }

        [Serializable]
        private sealed class RequestSent
        {
            public string identity = "";
            public string observedObject = "";
            public string time = "";
            public bool hasSceneDirector;
            public bool sent;
            public string sentTime = "";
        }

        [Serializable]
        private sealed class RequestRecord
        {
            public string identity = "";
            public string observedObject = "";
            public bool requested;
            public string time = "";
            public string sentTime = "";
            // Pending（終わっていない）・Succeeded・Faulted・Canceled。
            public string outcome = "Pending";
            public string error = "";
            public string endTime = "";
            public bool subscribed;
            public string[] transitions = Array.Empty<string>();
            public bool loadedObserved;
            public string loadedTime = "";
            public bool hasRecord;
            public string providerId = "";
            public string sourceKind = "";
            public string logicalKey = "";
            public string representation = "";
            public string contentSet = "";
            public string revision = "";
            public string digest = "";
            public ComponentObservation component = new();
        }

        [Serializable]
        private sealed class ComponentObservation
        {
            public string name = "";
            public bool found;
            public string sceneName = "";
            public int missingScripts;
            public string[] componentTypes = Array.Empty<string>();
        }

        [Serializable]
        private sealed class TitleStart
        {
            public string time = "";
            public bool titleStable;
            public bool startButtonFound;
            public bool sent;
            public string sentTime = "";
        }
    }
}
