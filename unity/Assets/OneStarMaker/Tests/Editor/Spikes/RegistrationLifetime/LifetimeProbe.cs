#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using Unity.Loading;
using UnityEditor;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.Spikes.RegistrationLifetime
{
    /// <summary>
    /// 登録の寿命のスパイクの round の操作と観測（HANDOFF §2.1、§2.2、§3）。窓のある Editor の 1 つの process で 1 つの round を行い、
    /// driver（tools/s44c-registration-lifetime.ps1）が送る eval から reflection で呼ばれる。判定は持たず、値を record の JSONL に書くだけ。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 寿命: 登録した層の列・load の token・texture は static に持つ（実際の session が持つ物の代わり）。domain reload で消えるのは
    /// 測りたい事象そのものなので、reload をまたいで要る値（record の path、round の値、D の値、trigger の元の bytes）は
    /// <see cref="SessionState"/> に置く。SessionState は Editor の process の寿命で消えるので、spike の外の Editor には残らない。
    /// </para>
    /// <para>
    /// <see cref="OnDomainLoaded"/> は test の asmdef の全ての Editor の process（全 EditMode 回帰を含む）で読まれる。印（record の path）が
    /// 無ければ何もせずに戻り、本体は try/catch で包む（ここで例外を出すと全ての Editor と回帰の log に Error が出る）。後片付け（登録の解除や
    /// handle の close）は一切しない。測りたいのは reload が残す素の状態だから（HANDOFF §2.11）。
    /// </para>
    /// <para>
    /// record の書き込み（操作・heartbeat・log の購読の thread）は <see cref="LifetimeRecord"/> の 1 つの lock で順に行い、行ごとに閉じて flush する。
    /// log の購読の callback は main thread 以外からも来るので、そこでは Unity の API を呼ばない。
    /// </para>
    /// </remarks>
    internal static class LifetimeProbe
    {
        private const string Prefix = "OSM.Spike.S44c.";
        // record の path。印を兼ねる（空なら spike の round ではない）。
        private const string MarkKey = Prefix + "Record";
        private const string RoundKey = Prefix + "Round", ProcessKey = Prefix + "Process";
        private const string DirectoryKey = Prefix + "Directory", IdentityKey = Prefix + "Identity", TargetKey = Prefix + "Target";
        private const string LockAKey = Prefix + "LockA", LockBKey = Prefix + "LockB", TriggerKey = Prefix + "TriggerOriginal";

        // Script Changes While Playing の user の EditorPrefs の key（0 = Recompile And Continue Playing）。観測に書くだけで、値は driver が変える。
        internal const string ScriptChangesKey = "ScriptCompilationDuringPlay";
        // driver が Play の入口へ明示する content の設定（環境変数の層）。観測の行に値を書くだけで、probe は Game を知らない。
        internal const string EntryEnvironmentName = "SAMPLEGAME_CONTENT__RUNTIMEMODE";

        internal const string TriggerAssetPath = "Assets/OneStarMaker/Tests/Editor/Spikes/RegistrationLifetime/LifetimeTrigger.cs";
        private const string TriggerLine = "Stamp = \"base\";";

        /// <summary>domain を読んだ時に作る値。変われば domain reload が起きた（HANDOFF §2.1 の domain id）。</summary>
        internal static readonly string DomainId = Guid.NewGuid().ToString("N");

        private static LifetimeRecord? _record;
        private static bool _hooked;
        private static double _lastBeat = -10;
        private static string _last = "";

        // round の状態（domain reload で消える）。_layers は今の登録、_kept は「残す」で解除せずに持ち続ける前の登録。
        private static ContentDirectoryLayers? _layers;
        private static ContentDirectoryLayers? _kept;
        private static IBackendAsset? _token;
        private static UnityEngine.Object? _texture;
        private static string _loadState = "none";

        // ─── driver が読む状態 ───

        /// <summary>domain id、isPlaying、最後の操作、load の状態。driver の待ちが読む。</summary>
        internal static string State() =>
            DomainId + "|" + EditorApplication.isPlaying + "|" + _last + "|" + _loadState + "|" + (_record != null);

        // ─── round の開始と終わり ───

        /// <summary>round の開始。SessionState に値を置き、record の先頭行を書き、reload の行・heartbeat・log の購読を張る。</summary>
        internal static string Arm(string recordPath, string round, string process, string directory, string identity, string target,
            string lockA, string lockB, string runId, string head, string firstDigest)
        {
            if (SessionState.GetString(MarkKey, "").Length != 0) return "error: already armed";
            if (File.Exists(recordPath)) return "error: record exists " + recordPath;
            Directory.CreateDirectory(Path.GetDirectoryName(recordPath)!);
            var triggerPath = TriggerDiskPath();
            var trigger = File.ReadAllBytes(triggerPath);
            SessionState.SetString(RoundKey, round);
            SessionState.SetString(ProcessKey, process);
            SessionState.SetString(DirectoryKey, directory);
            SessionState.SetString(IdentityKey, identity);
            SessionState.SetString(TargetKey, target);
            SessionState.SetString(LockAKey, lockA);
            SessionState.SetString(LockBKey, lockB);
            SessionState.SetString(TriggerKey, Convert.ToBase64String(trigger));
            SessionState.SetString(MarkKey, recordPath);
            _record = new LifetimeRecord(recordPath, DomainId);
            string digest;
            try { digest = LifetimeBuilds.Digest(LifetimeBuilds.Inventory(directory)); }
            catch (Exception ex) { digest = "unreadable: " + ex.GetType().Name + ": " + ex.Message; }
            _record.Write("start",
                ("scope", LifetimeBuilds.Scope), ("unity", Application.unityVersion), ("os", SystemInfo.operatingSystem),
                ("buildTarget", EditorUserBuildSettings.activeBuildTarget.ToString()), ("subtarget", EditorUserBuildSettings.standaloneBuildSubtarget.ToString()),
                ("round", round), ("process", process), ("runId", runId), ("head", head),
                ("directory", directory), ("identity", identity), ("target", target),
                ("firstDigest", firstDigest), ("digest", digest),
                ("locks", new object?[] { LockFact(lockA), LockFact(lockB) }),
                ("triggerSha256", LifetimeBuilds.Sha256(trigger)),
                ("entryEnvironment", Environment.GetEnvironmentVariable(EntryEnvironmentName)),
                ("playing", EditorApplication.isPlaying));
            Hook();
            _last = "arm::ok";
            Debug.Log("[s44c] arm " + round + " " + process);
            return "armed|" + DomainId;
        }

        /// <summary>round の終わり。終了行を書き、購読を外し、SessionState の値を消す。</summary>
        internal static string Finish(bool completed, string stoppedAt)
        {
            var record = Record();
            record.Write("end", ("completed", completed), ("stoppedAt", stoppedAt), ("playing", EditorApplication.isPlaying));
            Unhook();
            foreach (var key in new[] { MarkKey, RoundKey, ProcessKey, DirectoryKey, IdentityKey, TargetKey, LockAKey, LockBKey, TriggerKey })
                SessionState.EraseString(key);
            _record = null;
            _last = "finish::ok";
            Debug.Log("[s44c] finish");
            return _last;
        }

        /// <summary>record に印の行だけを書く（事象の送りの直前など。区間の境界にする）。</summary>
        internal static string Mark(string name, string point)
        {
            Record().Write(name, ("point", point), ("playing", EditorApplication.isPlaying));
            Debug.Log("[s44c] " + name + " " + point);
            return name + ":" + point;
        }

        // ─── 観測点 ───

        /// <summary>観測点（HANDOFF §2.1 の Ox）。開始と結果の行の間に、設定・native の一覧・gate の予約・保留・lock・texture を書く。</summary>
        internal static string Observe(string point) => Op("observe", point, () =>
        {
            var record = Record();
            var fields = new List<(string, object?)>
            {
                ("playing", EditorApplication.isPlaying), ("compiling", EditorApplication.isCompiling),
                ("enterPlayModeOptionsEnabled", EditorSettings.enterPlayModeOptionsEnabled),
                ("enterPlayModeOptions", EditorSettings.enterPlayModeOptions.ToString()),
                ("scriptChangesHasKey", EditorPrefs.HasKey(ScriptChangesKey)), ("scriptChanges", EditorPrefs.GetInt(ScriptChangesKey, -1)),
                ("entryEnvironment", Environment.GetEnvironmentVariable(EntryEnvironmentName)),
                ("native", Listing(record, point)),
                ("gate", GateReservation()),
                ("pendingRollback", ContentDirectoryLayers.HasPendingRollback),
                ("locks", new object?[] { LockFact(S(LockAKey)), LockFact(S(LockBKey)) }),
                ("heldLayers", _layers != null), ("keptLayers", _kept != null), ("heldToken", _token != null),
            };
            // reload の後は managed の参照が消えるので、保持している時だけ書く。UnityEngine.Object は == null で判定する（偽 null）。
            if (_token != null) fields.Add(("textureAlive", _texture != null));
            return fields;
        });

        // ─── 操作 ───

        /// <summary>登録（HANDOFF §2.1）。製品の層の口に、新しい native の backend を持つ base 層 1 つを渡す。</summary>
        internal static string Register() => Op("register", "", () => RegisterCore(false));

        /// <summary>次の登録（N）。手順は登録と同じで、成功の後に native の一覧の件数を書く。</summary>
        internal static string NextRegister() => Op("next-register", "", () => RegisterCore(true));

        /// <summary>load を始める（非同期）。結果は load-result の行と <see cref="State"/> の load の状態に出る。</summary>
        internal static string Load() => Op("load", "", () =>
        {
            var layers = _layers ?? throw new InvalidOperationException("no registration to load from");
            var entry = layers.Base.Root!.Entries[0];
            _loadState = "pending";
            RunLoad(layers.Base.Native, entry).Forget();
            return new List<(string, object?)> { ("logicalKey", entry.LogicalKey), ("started", true) };
        });

        /// <summary>離す: load の token を native の Release で 1 回返し、texture の参照を捨てる。</summary>
        internal static string ReleaseAsset() => Op("release-asset", "", ReleaseAssetCore);

        /// <summary>
        /// 残す（HANDOFF §2.1）。withPending が真なら「保留つきで残す」: 先に token を離し、層の列を解除せずに DeferRollback を呼ぶ
        /// （製品の Play 停止で解除に失敗した後と同じ組）。偽なら「token ごと残す」: 何も離さず保留も作らない（session が失われる時の組）。
        /// どちらも製品の経路の再現ではなく、残る物の組を同じにしただけ。
        /// </summary>
        internal static string Keep(bool withPending) => Op("keep", withPending ? "pending" : "all", () =>
        {
            var layers = _layers ?? throw new InvalidOperationException("no registration to keep");
            var fields = new List<(string, object?)>();
            if (withPending) fields.Add(("releaseAsset", LifetimeJson.Object(ReleaseAssetCore())));
            _kept = layers;
            _layers = null;
            if (withPending) layers.DeferRollback();
            fields.Add(("pendingRollback", ContentDirectoryLayers.HasPendingRollback));
            fields.Add(("heldToken", _token != null));
            return fields;
        });

        /// <summary>解除: 今の登録の層の列の TryUnregisterAll（製品の解除）。成功すれば今の登録を手放す。</summary>
        internal static string Release() => Op("release", "", () =>
        {
            var layers = _layers;
            if (layers == null) return new List<(string, object?)> { ("result", "no-registration") };
            var ok = layers.TryUnregisterAll(out var failure);
            if (ok) _layers = null;
            return new List<(string, object?)> { ("result", ok ? "unregistered" : "failed"), ("failure", failure?.ToString()) };
        });

        /// <summary>削除の lease（Lpre・L・Lg）。製品の TryAcquireDelete を 1 回呼び、取れたら直ちに Dispose する。物理の削除はしない。</summary>
        internal static string DeleteLease(string point) => Op("delete-lease", point, () =>
        {
            var record = Record();
            var before = Listing(record, point + "-before");
            var acquired = ContentRevisionGate.TryAcquireDelete(S(IdentityKey), S(TargetKey), S(DirectoryKey), out var lease, out var rejection);
            string? dispose = null;
            if (acquired)
            {
                try { lease!.Dispose(); dispose = "ok"; }
                catch (Exception ex) { dispose = "exception: " + ex; }
            }
            var after = Listing(record, point + "-after");
            return new List<(string, object?)>
            {
                ("result", acquired ? "acquired" : "rejected"), ("rejection", acquired ? null : rejection.ToString()), ("dispose", dispose),
                ("nativeBefore", before), ("nativeAfter", after),
            };
        });

        /// <summary>強制の GC（Og・Lg の前だけ。主の判定の後の記録の補助）。</summary>
        internal static string ForceGc() => Op("force-gc", "", () =>
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            return new List<(string, object?)>();
        });

        /// <summary>
        /// trigger の書き換え: LifetimeTrigger.cs の Stamp を新しい値にして AssetDatabase.Refresh() を呼ぶ。compile と reload は
        /// この呼び出しの後に Unity が起こすので、その記録は reload の行と heartbeat に出る。
        /// </summary>
        internal static string TriggerCompile() => Op("trigger", "", () =>
        {
            var original = Encoding.UTF8.GetString(Convert.FromBase64String(S(TriggerKey)));
            var index = original.IndexOf(TriggerLine, StringComparison.Ordinal);
            if (index < 0 || original.IndexOf(TriggerLine, index + 1, StringComparison.Ordinal) >= 0)
                throw new InvalidOperationException("the trigger line is not found exactly once");
            var stamp = Guid.NewGuid().ToString("N");
            var changed = original.Substring(0, index) + "Stamp = \"" + stamp + "\";" + original.Substring(index + TriggerLine.Length);
            var bytes = Encoding.UTF8.GetBytes(changed);
            File.WriteAllBytes(TriggerDiskPath(), bytes);
            Record().Write("trigger-written", ("stamp", stamp), ("sha256", LifetimeBuilds.Sha256(bytes)), ("playing", EditorApplication.isPlaying));
            AssetDatabase.Refresh();
            return new List<(string, object?)> { ("stamp", stamp), ("compiling", EditorApplication.isCompiling) };
        });

        /// <summary>trigger を round の開始時の bytes に戻して AssetDatabase.Refresh() を呼ぶ。</summary>
        internal static string RestoreTrigger() => Op("restore-trigger", "", () =>
        {
            var original = Convert.FromBase64String(S(TriggerKey));
            var path = TriggerDiskPath();
            var same = File.ReadAllBytes(path).SequenceEqual(original);
            File.WriteAllBytes(path, original);
            AssetDatabase.Refresh();
            return new List<(string, object?)> { ("alreadyOriginal", same), ("sha256", LifetimeBuilds.Sha256(original)) };
        });

        /// <summary>掃除: native の一覧に残った handle を全て UnregisterContentDirectory で外す（記録だけ。答えには使わない）。</summary>
        internal static string Sweep() => Op("sweep", "", () =>
        {
            var results = new List<object?>();
            foreach (var handle in ContentLoadManager.GetContentDirectories())
            {
                var item = new LifetimeJson.J { ("buildName", Safe(() => handle.BuildName)), ("valid", Safe(() => handle.IsValid.ToString())) };
                try { ContentLoadManager.UnregisterContentDirectory(handle); item.Add(("result", "unregistered")); }
                catch (Exception ex) { item.Add(("result", "exception: " + ex.GetType().Name + ": " + ex.Message)); }
                results.Add(item);
            }
            return new List<(string, object?)> { ("count", results.Count), ("handles", results) };
        });

        // ─── 中身 ───

        private static List<(string, object?)> RegisterCore(bool next)
        {
            if (_layers != null) throw new InvalidOperationException("a registration is already held");
            var identity = S(IdentityKey);
            var target = S(TargetKey);
            if (!ContentRevisionGate.TryNormalize(identity, target, S(DirectoryKey), out var normalized))
                throw new InvalidOperationException("directory cannot be normalized");
            var fields = new List<(string, object?)>();
            try
            {
                var layer = new ContentDirectoryLayers.Layer(false, normalized, identity, new UnityContentDirectoryBackend());
                _layers = ContentDirectoryLayers.Register(target, layer, null, () => null, out _);
                fields.Add(("result", "success"));
                if (next) fields.Add(("native", Listing(Record(), "after-next")));
            }
            catch (Exception ex)
            {
                fields.Add(("result", "failure"));
                fields.Add(("exceptionType", ex.GetType().FullName));
                fields.Add(("code", (ex as ContentDirectoryException)?.Code.ToString()));
                fields.Add(("message", ex.Message));
                fields.Add(("exception", ex.ToString()));
            }
            fields.Add(("pendingRollback", ContentDirectoryLayers.HasPendingRollback));
            return fields;
        }

        private static List<(string, object?)> ReleaseAssetCore()
        {
            var token = _token;
            if (token == null) return new List<(string, object?)> { ("result", "no-token") };
            var native = (_layers ?? _kept)?.Base.Native ?? throw new InvalidOperationException("no native directory holds the token");
            native.Release(token);
            _token = null;
            _texture = null;
            return new List<(string, object?)> { ("result", "released") };
        }

        private static async UniTaskVoid RunLoad(IContentNativeDirectory native, BuildContentEntry entry)
        {
            try
            {
                var asset = await native.LoadObjectAsync<Texture2D>(entry);
                _token = asset;
                _texture = asset.Asset;
                _loadState = "ok";
                // UnityEngine.Object は == null で判定する（偽 null）。
                Record().Write("load-result", ("result", "ok"), ("textureAlive", _texture != null));
            }
            catch (Exception ex)
            {
                _loadState = "failed";
                Record().Write("load-result", ("result", "failed"), ("exception", ex.ToString()));
            }
            Debug.Log("[s44c] load-result " + _loadState);
        }

        // 操作と観測点の枠: 開始の行と結果の行で区間を作り、同じ印を Editor の log にも書く（HANDOFF §2.1 の数える区間）。
        // outcome の exception は probe 自身の失敗で、製品の失敗（登録の failure 等）は body の中で値として書く。
        private static string Op(string name, string point, Func<List<(string, object?)>> body)
        {
            var record = Record();
            record.Write(name + "-begin", ("point", point));
            Debug.Log("[s44c] " + name + "-begin " + point);
            List<(string, object?)> fields;
            string outcome;
            try { fields = body(); outcome = "ok"; }
            catch (Exception ex) { fields = new List<(string, object?)> { ("exception", ex.ToString()) }; outcome = "exception"; }
            fields.Insert(0, ("outcome", outcome));
            fields.Insert(0, ("point", point));
            record.Write(name, fields.ToArray());
            Debug.Log("[s44c] " + name + " " + point + " " + outcome);
            _last = name + ":" + point + ":" + outcome;
            return _last;
        }

        // native の一覧（HANDOFF §2.1 の観測点）。handle ごとに root の BuildIdentity で D・非 D・同定不能に分ける。
        // root の lookup の前後に native-begin・native-end の行を書く（lookup の中で止まった時に、どこで止まったかが分かるように）。
        private static LifetimeJson.J Listing(LifetimeRecord record, string point)
        {
            var identity = S(IdentityKey);
            var result = new LifetimeJson.J();
            record.Write("native-begin", ("point", point));
            ContentDirectoryHandle[] handles;
            try { handles = ContentLoadManager.GetContentDirectories(); }
            catch (Exception ex)
            {
                record.Write("native-end", ("point", point), ("listed", false));
                result.Add(("listed", false));
                result.Add(("error", ex.GetType().Name + ": " + ex.Message));
                return result;
            }
            int d = 0, other = 0, unknown = 0;
            var items = new List<object?>();
            foreach (var handle in handles)
            {
                var item = new LifetimeJson.J { ("buildName", Safe(() => handle.BuildName)), ("valid", Safe(() => handle.IsValid.ToString())) };
                try
                {
                    var roots = ContentLoadManager.GetRootAssets<BuildContentRoot>(handle);
                    // BuildContentRoot は UnityEngine.Object なので == null で判定する。
                    if (roots == null || roots.Length != 1 || roots[0] == null)
                    { unknown++; item.Add(("class", "unknown")); item.Add(("roots", roots == null ? -1 : roots.Length)); }
                    else
                    {
                        var rootIdentity = roots[0].BuildIdentity;
                        var isD = string.Equals(rootIdentity, identity, StringComparison.Ordinal);
                        if (isD) d++; else other++;
                        item.Add(("class", isD ? "D" : "other"));
                        item.Add(("rootIdentity", rootIdentity));
                    }
                }
                catch (Exception ex) { unknown++; item.Add(("class", "unknown")); item.Add(("error", ex.GetType().Name + ": " + ex.Message)); }
                items.Add(item);
            }
            record.Write("native-end", ("point", point), ("listed", true));
            result.Add(("listed", true));
            result.Add(("total", handles.Length));
            result.Add(("d", d));
            result.Add(("other", other));
            result.Add(("unknown", unknown));
            result.Add(("handles", items));
            return result;
        }

        // gate の予約（private static の _registration）を reflection で読む。読めなければ「予約あり・中身不明」。
        private static LifetimeJson.J GateReservation()
        {
            var registration = typeof(ContentRevisionGate).GetField("_registration", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null);
            if (registration == null) return new LifetimeJson.J { ("reserved", false) };
            try
            {
                var layers = registration.GetType().GetField("_layers", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(registration) as Array
                    ?? throw new InvalidOperationException("no _layers");
                var items = new List<object?>();
                var normalizedD = ContentRevisionGate.TryNormalize(S(IdentityKey), S(TargetKey), S(DirectoryKey), out var n) ? n : "";
                foreach (var layer in layers)
                {
                    string Read(string name) => layer.GetType().GetProperty(name, BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(layer) as string
                        ?? throw new InvalidOperationException("no " + name);
                    var identity = Read("Identity");
                    var path = Read("Path");
                    items.Add(new LifetimeJson.J
                    {
                        ("identity", identity), ("target", Read("Target")), ("path", path),
                        ("isD", identity == S(IdentityKey) && Read("Target") == S(TargetKey) && path == normalizedD),
                    });
                }
                return new LifetimeJson.J { ("reserved", true), ("layers", items) };
            }
            catch (Exception ex)
            {
                return new LifetimeJson.J { ("reserved", true), ("layers", null), ("unreadable", ex.GetType().Name + ": " + ex.Message) };
            }
        }

        // lock の file の生の排他の open（HANDOFF §2.1）。FileShare.None で開いてすぐ閉じる。共有違反の判定は製品の関数を呼ぶ。
        private static LifetimeJson.J LockFact(string name)
        {
            var path = Path.Combine(LifetimeBuilds.LockRoot, name);
            string result;
            try
            {
                using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
                result = "opened";
            }
            catch (IOException ex) when (RevisionProcessLease.IsSharingViolation(ex)) { result = "sharing-violation"; }
            catch (Exception ex) { result = "error: " + ex.GetType().Name + " 0x" + ex.HResult.ToString("x8", CultureInfo.InvariantCulture); }
            return new LifetimeJson.J { ("name", name), ("exists", File.Exists(path)), ("open", result) };
        }

        // ─── reload の行・heartbeat・log の購読 ───

        [InitializeOnLoadMethod]
        private static void OnDomainLoaded()
        {
            try
            {
                var path = SessionState.GetString(MarkKey, "");
                if (path.Length == 0) return;
                _record = new LifetimeRecord(path, DomainId);
                _record.Write("reload", ("playing", EditorApplication.isPlaying), ("willChangePlaymode", EditorApplication.isPlayingOrWillChangePlaymode),
                    ("compiling", EditorApplication.isCompiling));
                Hook();
                Debug.Log("[s44c] reload " + DomainId);
            }
            catch
            {
                // 回帰や他の Editor の log に Error を出さない（印のある round でも、書けなければ reload の行が欠けることで分かる）。
            }
        }

        private static void Hook()
        {
            if (_hooked) return;
            _hooked = true;
            EditorApplication.update += Heartbeat;
            Application.logMessageReceivedThreaded += OnLog;
        }

        private static void Unhook()
        {
            if (!_hooked) return;
            _hooked = false;
            EditorApplication.update -= Heartbeat;
            Application.logMessageReceivedThreaded -= OnLog;
        }

        private static void Heartbeat()
        {
            try
            {
                var now = EditorApplication.timeSinceStartup;
                if (now - _lastBeat < 2) return;
                _lastBeat = now;
                _record?.Write("heartbeat", ("playing", EditorApplication.isPlaying), ("compiling", EditorApplication.isCompiling));
            }
            catch { }
        }

        [ThreadStatic] private static bool _inLog;

        private static void OnLog(string message, string stackTrace, LogType type)
        {
            if (_inLog) return;
            _inLog = true;
            try
            {
                _record?.Write("log", ("logType", type.ToString()), ("message", message.Length > 2048 ? message.Substring(0, 2048) : message),
                    ("thread", System.Threading.Thread.CurrentThread.ManagedThreadId));
            }
            catch { }
            finally { _inLog = false; }
        }

        // ─── 小物 ───

        private static LifetimeRecord Record() => _record ?? throw new InvalidOperationException("the probe is not armed");

        private static string S(string key) => SessionState.GetString(key, "");

        private static string TriggerDiskPath() => Path.Combine(Path.GetDirectoryName(Application.dataPath)!, TriggerAssetPath);

        private static string Safe(Func<string> read)
        {
            try { return read(); }
            catch (Exception ex) { return "unreadable: " + ex.GetType().Name; }
        }
    }

    /// <summary>
    /// 1 つの JSONL の file への追記。行ごとに開いて閉じ（flush）、全ての書き手を 1 つの lock で順にする。各行は type・時刻・domain id・thread を持つ。
    /// reload をまたいで同じ file に追記する（新しい domain では新しい instance が同じ path を開く）。
    /// </summary>
    internal sealed class LifetimeRecord
    {
        private static readonly object Sync = new();
        private static readonly UTF8Encoding Utf8 = new(false);
        private readonly string _path;
        private readonly string _domain;

        internal LifetimeRecord(string path, string domain) { _path = path; _domain = domain; }

        internal string Path => _path;

        internal void Write(string type, params (string key, object? value)[] fields)
        {
            var line = new LifetimeJson.J
            {
                ("type", type), ("at", DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)), ("domain", _domain),
                ("thread", System.Threading.Thread.CurrentThread.ManagedThreadId),
            };
            line.AddRange(fields);
            var text = LifetimeJson.Write(line) + "\n";
            lock (Sync) File.AppendAllText(_path, text, Utf8);
        }
    }

    /// <summary>record の行のための最小の JSON の書き手（読み手は持たない）。</summary>
    internal static class LifetimeJson
    {
        /// <summary>順のある object。</summary>
        internal sealed class J : List<(string key, object? value)> { }

        internal static J Object(IEnumerable<(string key, object? value)> fields)
        {
            var j = new J();
            j.AddRange(fields);
            return j;
        }

        internal static string Write(object? value)
        {
            var sb = new StringBuilder();
            Value(sb, value);
            return sb.ToString();
        }

        private static void Value(StringBuilder sb, object? value)
        {
            switch (value)
            {
                case null: sb.Append("null"); break;
                case string s: Quote(sb, s); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case int or long or short or byte: sb.Append(Convert.ToString(value, CultureInfo.InvariantCulture)); break;
                case double or float: sb.Append(Convert.ToDouble(value, CultureInfo.InvariantCulture).ToString("R", CultureInfo.InvariantCulture)); break;
                case J j:
                    sb.Append('{');
                    for (var i = 0; i < j.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        Quote(sb, j[i].key);
                        sb.Append(':');
                        Value(sb, j[i].value);
                    }
                    sb.Append('}');
                    break;
                case IEnumerable e:
                    sb.Append('[');
                    var first = true;
                    foreach (var item in e)
                    {
                        if (!first) sb.Append(',');
                        first = false;
                        Value(sb, item);
                    }
                    sb.Append(']');
                    break;
                default: Quote(sb, value.ToString() ?? ""); break;
            }
        }

        private static void Quote(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (var c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
