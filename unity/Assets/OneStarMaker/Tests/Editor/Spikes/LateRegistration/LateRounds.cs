#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using Unity.Loading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using E = OneStarMaker.Tests.Editor.Spikes.LateRegistration.LateExpected;
using Object = UnityEngine.Object;

namespace OneStarMaker.Tests.Editor.Spikes.LateRegistration
{
    /// <summary>
    /// round の process（HANDOFF §2.2 の round、AC2〜AC5・AC7）。1 つの Unity process が 1 つの round だけを、その process の最初の Play で行う。
    /// 操作の列は <see cref="LateExpected.Script"/> をそのまま実行し、生の値（snapshot、Scene の一覧、登録の一覧、log）を record に書く。判定しない
    /// （補助の判定は LateVerdict が record から決め、判定 C は record の観測の行から自分で読む）。
    /// 登録・root の取得・解除と Loadable の load は製品の UnityContentDirectoryBackend を無改変で使う。Scene の load は同じ Scene の id の copy を
    /// 要求ごとに見分けるため、round の code が SceneManager.LoadSceneAsync を 1 つずつ呼び、呼ぶ前後の Scene の一覧の差で新しい copy を決める
    /// （HANDOFF §2.2 の (l)）。登録の一覧は Unity の公開 API ContentLoadManager.GetContentDirectories() を直接読む（同 (d)）。
    /// test が assert するのは harness の成立（開始行と終了行、後始末、log の購読と LogAssert の復元）だけで、答えの向きは assert しない。
    /// 前提: Enter Play Mode で Domain Reload が無効（本 project の既定）。有効だと test の enumerator の位置が Play の出入りで失われるので、
    /// 開始時に確かめ、違えば Play に入らない。
    /// </summary>
    public sealed class LateRounds
    {
        // 測定の途中の hang は round の test の Timeout（30 分）で止まる（HANDOFF §2.5 の判定定義）。
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator AloneA() => Run(E.AloneA);
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator AloneB() => Run(E.AloneB);
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator Control() => Run(E.Control);
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator LateKeep() => Run(E.LateKeep);
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator LateDrop() => Run(E.LateDrop);

        // この process の Play の回数。Domain Reload 無効の Play では static が残るので、前の Play があれば 2 以上になる（HANDOFF §2.2 の (c)）。
        private static int s_playCount;

        private static IEnumerator Run(string round)
        {
            var s = Session.Start(round);
            try
            {
                if (s.Ready)
                {
                    s.BeforePlay();
                    yield return new EnterPlayMode(false);
                    yield return UniTask.ToCoroutine(() => s.PlayAsync());
                    yield return new ExitPlayMode();
                    s.AfterPlay();
                }
            }
            finally { s.Finish(); }
            Assert.That(s.HarnessFailures, Is.Empty, string.Join("\n", s.HarnessFailures));
        }

        private sealed class Dir
        {
            public Dir(string name) => Name = name;
            public string Name { get; }
            public UnityContentDirectoryBackend Backend { get; } = new UnityContentDirectoryBackend();
        }

        /// <summary>
        /// round が保持している物 1 つ。Scene の copy は SceneManager の Scene（要求ごとに一覧の差で決めた物）と、その root の GameObject の参照、
        /// Loadable は製品の backend の token と asset の参照を持つ。参照は確認点まで保持する（HANDOFF §2.2 の (e)）。
        /// </summary>
        private sealed class Held
        {
            public Held(RoundStep step, Dir owner) { Step = step; Owner = owner; }
            public RoundStep Step { get; }
            public Dir Owner { get; }
            public Scene Scene;
            public GameObject? Root;
            public IBackendAsset? Token;
            public Object? Asset;
            public JsonObject LoadSnapshot = new JsonObject();
            public bool IsScene => Step.Kind == RoundStep.LoadScene;
        }

        private sealed class Session
        {
            private static readonly string[] FixtureNames = { E.SharedTex, E.SharedMat, E.ShaderObjectName, E.EditedTex, E.EditedMat, E.KeepTex, E.KeepMat,
                E.SharedPrefab, E.Keeper, E.MarkerV1, E.MarkerV2, E.LateRootName };
            private LateRun _run = null!;
            private LateAftercare? _care;
            private LateLog? _log;
            private string _round = "";
            private string _phase = "";
            private SceneSetup[] _setup = Array.Empty<SceneSetup>();
            private SceneAsset? _startScene;
            private bool _sceneSetupTaken;
            private string _envKey = "";
            private string? _envPrevious;
            // round の状態。Play の中でだけ使い、cleanup で空にする。
            private readonly List<Dir> _dirs = new List<Dir>();
            private readonly List<Held> _held = new List<Held>();
            private readonly List<string> _dropped = new List<string>();
            // 最初に失敗した操作の key。以後の操作は行わず、観測の行は「観測できなかった（この操作の後）」で書く（HANDOFF §2.5 の表の下）。
            private string? _stoppedAfter;
            private int _order;
            private bool _ended, _cleanedUp;

            public bool Ready { get; private set; }
            public List<string> HarnessFailures { get; } = new List<string>();

            public static Session Start(string round)
            {
                var s = new Session { _round = round };
                s._run = LateRun.OpenRound();
                s._run.Round = round;
                s._run.WriteScope();
                var first = File.Exists(s._run.FirstFactsPath) ? LateJson.Parse(File.ReadAllText(s._run.FirstFactsPath)) as JsonObject : null;
                List<string> digests;
                try { digests = LateBuilds.Digests(s._run.Root); }
                catch (Exception ex) { digests = new List<string> { "unreadable: " + ex.Message }; }
                var firstDigests = first?.Strs("digests").ToList() ?? new List<string>();
                var domainReloadDisabled = EditorSettings.enterPlayModeOptionsEnabled && (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) != 0;
                var targetOk = EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneWindows64 && EditorUserBuildSettings.standaloneBuildSubtarget == StandaloneBuildSubtarget.Player;
                var runMatched = first != null && first.Str("runId") == s._run.RunId;
                var headMatched = first != null && first.Str("head") == s._run.Head && s._run.Head.Length == 40;
                var digestsMatched = firstDigests.Count == LateBuilds.Directories.Length && digests.SequenceEqual(firstDigests);
                s._run.Write("round-header", ("domainReloadDisabled", domainReloadDisabled), ("activeBuildTarget", EditorUserBuildSettings.activeBuildTarget.ToString()),
                    ("standaloneBuildSubtarget", EditorUserBuildSettings.standaloneBuildSubtarget.ToString()), ("targetOk", targetOk),
                    ("runId", s._run.RunId), ("firstRunId", first?.Str("runId")), ("firstHead", first?.Str("head")), ("runMatched", runMatched), ("headMatched", headMatched),
                    ("digests", digests), ("firstDigests", firstDigests), ("digestsMatched", digestsMatched));
                s._care = LateAftercare.Begin(s._run);
                for (var i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("An open scene has unsaved changes.");
                // Play は空の untitled Scene から始める。Play の初期 Scene の設定を退避して外し、Finish で戻す。
                s._setup = EditorSceneManager.GetSceneManagerSetup();
                s._startScene = EditorSceneManager.playModeStartScene;
                s._sceneSetupTaken = true;
                EditorSceneManager.playModeStartScene = null;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                s.QuietGameBootstrap();
                s.Ready = domainReloadDisabled && targetOk && runMatched && headMatched && digestsMatched;
                if (!s.Ready)
                {
                    s._run.Write("round-abort", ("reason", "the Play conditions (HANDOFF AC7) do not hold; Play was not entered"));
                    s.HarnessFailures.Add("the Play conditions do not hold");
                }
                return s;
            }

            public void BeforePlay()
            {
                _log = LateLog.Start(_run);
                Phase("enter-play");
            }

            public void AfterPlay()
            {
                Phase("exit-play");
                _log?.Stop("exit-play");
                _log = null;
            }

            public async UniTask PlayAsync()
            {
                try
                {
                    s_playCount++;
                    Phase("round-start");
                    var listing = Listing();
                    var leftovers = FixtureNames.Select(n => n + "=" + Enumerate<Object>(n).Count).ToList();
                    var leftoverTotal = FixtureNames.Sum(n => Enumerate<Object>(n).Count);
                    var sourceInAssetDatabase = AssetDatabase.IsValidFolder(LateFixture.Folder)
                        || AssetDatabase.AssetPathToGUID(LateFixture.SceneEdit, AssetPathToGUIDOptions.OnlyExistingAssets).Length != 0;
                    var p0 = listing.Count == 0 && leftoverTotal == 0;
                    Write("round-start", ("playCount", s_playCount), ("isPlaying", Application.isPlaying), ("directoryCount", listing.Count), ("directories", listing),
                        ("fixtureLeftovers", leftovers), ("leftoverTotal", leftoverTotal), ("sourceInAssetDatabase", sourceInAssetDatabase), ("p0", p0),
                        ("script", E.RequiredKeys(_round).ToList()));
                    if (!Application.isPlaying || s_playCount != 1 || !p0)
                    {
                        Write("round-abort", ("reason", "play count, Play state or P0 does not hold"));
                        HarnessFailures.Add("play count, Play state or P0 does not hold");
                        return;
                    }
                    foreach (var step in E.Script(_round)) await StepAsync(step);
                    Phase("round-end");
                    Write("round-end", ("stoppedAfter", _stoppedAfter), ("held", _held.Select(h => h.Step.Label).ToList()));
                    _ended = true;
                }
                catch (Exception ex)
                {
                    HarnessFailures.Add(_round + ": " + ex.Message);
                    Write("round-abort", ("reason", "harness exception"), ("error", ex.ToString()));
                }
                finally
                {
                    await CleanupAsync();
                }
                if (!_ended) HarnessFailures.Add(_round + ": no end line");
                if (!_cleanedUp) HarnessFailures.Add(_round + ": cleanup did not finish");
            }

            // ───── 操作と観測 ─────

            private async UniTask StepAsync(RoundStep step)
            {
                switch (step.Kind)
                {
                    case RoundStep.Checkpoint: Checkpoint(step); return;
                    case RoundStep.Counts: Counts(step); return;
                    case RoundStep.Ids: Ids(step); return;
                }
                if (_stoppedAfter != null)
                {
                    Write("op-end", ("key", step.OpKey), ("op", step.Kind), ("label", step.Label), ("observed", false), ("succeeded", null), ("unobservedAfter", _stoppedAfter));
                    if (step.IsLoad) WriteLoaded(step, null, "", unobserved: true);
                    return;
                }
                Phase(step.OpKey);
                // native の呼び出しの前に開始行を書く（落ちた時に「native の呼び出しの中」で止まったと読めるように。HANDOFF §2.5 の T2）。
                Write("op-begin", ("op", step.Kind), ("label", step.Label));
                var end = new JsonObject();
                var ok = false;
                var error = "";
                Held? loaded = null;
                var idValue = "";
                try
                {
                    switch (step.Kind)
                    {
                        case RoundStep.Register: ok = Register(step, end); break;
                        case RoundStep.Unregister: ok = Unregister(step, end); break;
                        case RoundStep.LoadScene:
                            (ok, loaded, idValue) = await LoadSceneAsync(step, end);
                            break;
                        case RoundStep.LoadObject:
                            (ok, loaded, idValue) = await LoadObjectAsync(step, end);
                            break;
                        case RoundStep.UnloadScene: ok = await UnloadAsync(Find(step.Label, true)); break;
                        case RoundStep.Release: ok = Release(Find(step.Label, false)); break;
                        case RoundStep.DropAll: ok = await DropAllAsync(end); break;
                        case RoundStep.UnloadUnused: await Resources.UnloadUnusedAssets(); ok = true; break;
                        default: throw new InvalidOperationException("Unknown step " + step.Kind);
                    }
                }
                catch (Exception ex)
                {
                    ok = false;
                    error = ex.GetType().FullName + ": " + ex.Message;
                    end["exception"] = ex.ToString();
                }
                // 例外で戻った load も、渡した id の値を結果の行に残す（HANDOFF AC4 の「要求ごとに渡した id の値」）。
                if (idValue.Length == 0) idValue = end.Str("sceneId").Length != 0 ? end.Str("sceneId") : end.Str("loadableId");
                var fields = new List<(string, object?)> { ("key", step.OpKey), ("op", step.Kind), ("label", step.Label), ("observed", true), ("succeeded", ok), ("error", error) };
                fields.AddRange(end.Select(kv => (kv.Key, kv.Value)));
                Write("op-end", fields.ToArray());
                if (step.IsLoad) WriteLoaded(step, loaded, idValue, unobserved: false, succeeded: ok);
                if (!ok) _stoppedAfter = step.OpKey;
            }

            private void WriteLoaded(RoundStep step, Held? held, string idValue, bool unobserved, bool succeeded = false)
            {
                var order = ++_order;
                if (unobserved)
                {
                    Write("loaded", ("key", step.LoadedKey), ("label", step.Label), ("item", step.Item), ("dir", step.Directory), ("group", step.Group), ("order", order),
                        ("observed", false), ("unobservedAfter", _stoppedAfter));
                    return;
                }
                var snapshot = held?.LoadSnapshot;
                Write("loaded", ("key", step.LoadedKey), ("label", step.Label), ("item", step.Item), ("dir", step.Directory), ("group", step.Group), ("order", order),
                    ("idValue", idValue), ("observed", true), ("succeeded", succeeded && held != null),
                    ("entityId", snapshot?.Str("id") ?? ""), ("version", LateVerdict.VersionOf(step.Item, snapshot)), ("snapshot", snapshot));
            }

            private bool Register(RoundStep step, JsonObject end)
            {
                var d = new Dir(step.Directory);
                // 例外の時も cleanup が解除できるよう、呼ぶ前に台帳へ入れる。
                _dirs.Add(d);
                var ok = d.Backend.Register(LateBuilds.Output(_run.Root, step.Directory));
                var listing = Listing();
                var roots = new List<string>();
                if (ok)
                {
                    try { roots = d.Backend.GetRoots().Select(r => r == null ? "null" : r.BuildIdentity).ToList(); }
                    catch (Exception ex) { roots.Add("unreadable: " + ex.Message); }
                }
                end["handleValid"] = ok;
                end["listing"] = listing;
                end["listingCount"] = listing.Count;
                end["rootsOfHandle"] = roots;
                end["identityMatched"] = roots.Count == 1 && roots[0] == E.BuildName(step.Directory);
                return ok;
            }

            private bool Unregister(RoundStep step, JsonObject end)
            {
                var d = _dirs.FirstOrDefault(x => x.Name == step.Directory) ?? throw new InvalidOperationException(step.Directory + " is not registered by the round.");
                d.Backend.Unregister();
                _dirs.Remove(d);
                var listing = Listing();
                end["listing"] = listing;
                end["listingCount"] = listing.Count;
                return true;
            }

            // root の entry の引き方は harness の前提なので、見つからなければ例外（操作の失敗として record に残る）。
            private BuildContentEntry Entry(string directory, string item)
            {
                var d = _dirs.FirstOrDefault(x => x.Name == directory) ?? throw new InvalidOperationException(directory + " is not registered by the round.");
                var roots = d.Backend.GetRoots();
                if (roots.Length != 1) throw new InvalidOperationException(directory + " has " + roots.Length + " roots.");
                return roots[0].Entries.FirstOrDefault(x => x.LogicalKey == item) ?? throw new InvalidOperationException(directory + " has no entry " + item);
            }

            private async UniTask<(bool ok, Held? held, string idValue)> LoadSceneAsync(RoundStep step, JsonObject end)
            {
                var d = _dirs.First(x => x.Name == step.Directory);
                end["outcome"] = "exception";
                var entry = Entry(step.Directory, step.Item);
                var idValue = entry.SceneId.ToString();
                end["sceneId"] = idValue;
                var before = Scenes();
                end["before"] = Describe(before);
                AsyncOperation? operation = null;
                Exception? failure = null;
                try
                {
                    operation = SceneManager.LoadSceneAsync(entry.SceneId, new LoadSceneParameters(LoadSceneMode.Additive));
                    if (operation != null) await operation;
                }
                catch (Exception ex) { failure = ex; }
                var after = Scenes();
                var added = after.Where(x => !before.Contains(x)).ToList();
                end["after"] = Describe(after);
                end["operationStarted"] = operation != null;
                end["operationDone"] = operation != null && operation.isDone;
                end["newCopies"] = added.Select(x => x.handle.ToString()).ToList();
                if (failure != null)
                {
                    end["exception"] = failure.ToString();
                    // 例外の時も載った copy があれば cleanup が unload できるよう、名前で拾えるように残す（帰属はしない）。
                    return (false, null, idValue);
                }
                if (operation == null) { end["outcome"] = "did-not-start"; return (false, null, idValue); }
                if (added.Count == 0) { end["outcome"] = "no-new-copy"; return (false, null, idValue); }
                if (added.Count > 1) { end["outcome"] = "multiple-new-copies"; return (false, null, idValue); }
                end["outcome"] = "new-copy";
                var scene = added[0];
                var held = new Held(step, d) { Scene = scene };
                var roots = scene.GetRootGameObjects();
                end["roots"] = roots.Select(x => x == null ? "null" : x.name).ToList();
                held.Root = roots.FirstOrDefault(x => x != null && E.RootObjectNames.Contains(x.name)) ?? roots.FirstOrDefault(x => x != null);
                held.LoadSnapshot = ObjectSnapshot(held.Root);
                _held.Add(held);
                return (true, held, idValue);
            }

            private async UniTask<(bool ok, Held? held, string idValue)> LoadObjectAsync(RoundStep step, JsonObject end)
            {
                var d = _dirs.First(x => x.Name == step.Directory);
                var entry = Entry(step.Directory, step.Item);
                var source = entry.Object ?? throw new InvalidOperationException(step.Directory + " entry " + step.Item + " has no loadable.");
                var idValue = source.LoadableObjectId.ToString();
                end["loadableId"] = idValue;
                // root の entry の Loadable は 1 つの instance で、保持中の load の operation をもう一度 await すると Unity が例外を投げる
                // （"is being awaited multiple times"。B の session の確かめで観測）。要求ごとに同じ LoadableObjectId から別の Loadable を作り、
                // 製品の backend に渡す（id と backend は変えない。登録の答えではなく harness の都合で起きる失敗を測らない）。
                var request = new BuildContentEntry(entry.LogicalKey, entry.StableKey, entry.Representation, new Loadable<Object>(source.LoadableObjectId),
                    entry.FileGuid, entry.LocalFileId, entry.Category);
                var token = step.Item == E.EditedTex ? await d.Backend.LoadObjectAsync<Texture2D>(request) : await d.Backend.LoadObjectAsync<GameObject>(request);
                var held = new Held(step, d) { Token = token, Asset = token.Asset };
                _held.Add(held);
                held.LoadSnapshot = step.Item == E.EditedTex ? TextureSnapshot(held.Asset as Texture2D) : ObjectSnapshot(held.Asset as GameObject);
                end["entityId"] = Id(held.Asset);
                return (held.Asset != null, held, idValue);
            }

            private Held Find(string label, bool scene) =>
                _held.FirstOrDefault(x => x.Step.Label == label && x.IsScene == scene) ?? throw new InvalidOperationException("Not held: " + label);

            private async UniTask<bool> UnloadAsync(Held h)
            {
                var operation = h.Scene.IsValid() && h.Scene.isLoaded ? SceneManager.UnloadSceneAsync(h.Scene) : null;
                if (operation != null) await operation;
                var stillLoaded = h.Scene.IsValid() && h.Scene.isLoaded;
                if (!stillLoaded) { _held.Remove(h); _dropped.Add(h.Step.Label); }
                return !stillLoaded;
            }

            private bool Release(Held h)
            {
                if (h.Token != null) h.Owner.Backend.Release(h.Token);
                _held.Remove(h);
                _dropped.Add(h.Step.Label);
                return true;
            }

            // 保持している物を載せた順の逆に全て離す。1 つが失敗しても残りを続け、項目ごとの結果を書く。
            private async UniTask<bool> DropAllAsync(JsonObject end)
            {
                var items = new List<object?>();
                var all = true;
                foreach (var h in Enumerable.Reverse(_held).ToList())
                {
                    var ok = false;
                    var error = "";
                    try { ok = h.IsScene ? await UnloadAsync(h) : Release(h); }
                    catch (Exception ex) { error = ex.GetType().FullName + ": " + ex.Message; }
                    all &= ok;
                    items.Add(new JsonObject { ["label"] = h.Step.Label, ["succeeded"] = ok, ["error"] = error });
                }
                end["items"] = items;
                return all;
            }

            private void Checkpoint(RoundStep step)
            {
                Phase(step.ObservationKey);
                if (_stoppedAfter != null)
                {
                    Write("checkpoint", ("key", step.ObservationKey), ("name", step.Label), ("observed", false), ("unobservedAfter", _stoppedAfter));
                    return;
                }
                ReadBegin(step);
                var items = _held.Select(h =>
                {
                    var now = h.IsScene || h.Step.Item == E.SharedPrefab ? ObjectSnapshot(h.IsScene ? h.Root : h.Asset as GameObject) : TextureSnapshot(h.Asset as Texture2D);
                    return (object?)new JsonObject
                    {
                        ["label"] = h.Step.Label, ["item"] = h.Step.Item, ["dir"] = h.Step.Directory, ["group"] = h.Step.Group,
                        ["sceneLoaded"] = h.IsScene ? h.Scene.IsValid() && h.Scene.isLoaded : (object?)null,
                        ["snapshot"] = now,
                        // 補助（判定に使わない）: load した直後の値との比較。判定 C は loaded の行の snapshot と比べ直す。
                        ["broken"] = LateVerdict.BrokenItems(h.LoadSnapshot, now),
                    };
                }).ToList();
                var directories = Native("listing", step.ObservationKey, Listing);
                Write("checkpoint", ("key", step.ObservationKey), ("name", step.Label), ("observed", true), ("items", items), ("dropped", _dropped.ToList()),
                    ("directories", directories));
            }

            // 確認点・計数・id の読みの前に書く行と、読みの中の native の root の取得（登録の一覧の読みと GetRoots）の前後に書く行
            // （HANDOFF §2.5 の T2 の段落、発見 C の C-1）。読みの中で止まった record の最後の行から、native の呼び出しの中か、
            // harness の確認点の読みの中かを区別できるようにする。操作（op-begin と op-end の間）の中の native の呼び出しは op-begin が覆うので書かない。
            // どちらの行も key を持たない（補助の判定の必須の行・未知の行の照合に入れない）。
            private void ReadBegin(RoundStep step) => Write("read-begin", ("read", step.Kind), ("name", step.Label));

            private T Native<T>(string call, string where, Func<T> read)
            {
                Write("native-begin", ("call", call), ("in", where));
                try { return read(); }
                finally { Write("native-end", ("call", call), ("in", where)); }
            }

            // 実体の数（HANDOFF §2.1「実体の数」、Q4）。保持している物から参照をたどった EntityId と、その経路（保持している物の label）と、
            // Resources.FindObjectsOfTypeAll の同名・同型の列挙を物ごとに書く。物の名前で分類する。
            private void Counts(RoundStep step)
            {
                Phase(step.ObservationKey);
                if (_stoppedAfter != null)
                {
                    Write("counts", ("key", step.ObservationKey), ("name", step.Label), ("observed", false), ("unobservedAfter", _stoppedAfter));
                    return;
                }
                ReadBegin(step);
                var reached = E.Counted.ToDictionary(x => x, _ => new List<object?>());
                void Add(string? item, Object? o, string route)
                {
                    if (item == null || !reached.TryGetValue(item, out var list) || o == null) return;
                    list.Add(new JsonObject { ["id"] = Id(o), ["route"] = route });
                }
                string? ItemOf(Object o) => o is Shader s ? (s.name == E.ShaderObjectName ? E.SharedShader : null) : E.Counted.Contains(o.name) ? o.name : null;
                foreach (var h in _held)
                {
                    var route = h.Step.Label;
                    var go = h.IsScene ? h.Root : h.Asset as GameObject;
                    if (h.Asset is Texture2D t && t != null) Add(ItemOf(t), t, route);
                    if (go == null) continue;
                    if (!h.IsScene) Add(ItemOf(go), go, route);
                    var renderer = go.GetComponent<Renderer>();
                    if (renderer == null) continue;
                    foreach (var m in renderer.sharedMaterials)
                    {
                        if (m == null) continue;
                        Add(ItemOf(m), m, route);
                        if (m.shader != null) Add(ItemOf(m.shader), m.shader, route);
                        if (m.mainTexture != null) Add(ItemOf(m.mainTexture), m.mainTexture, route);
                    }
                }
                var items = E.Counted.Select(item => (object?)new JsonObject
                {
                    ["item"] = item, ["reached"] = reached[item],
                    ["enumerated"] = item switch
                    {
                        E.SharedShader => Enumerate<Shader>(E.ShaderObjectName),
                        E.SharedPrefab => Enumerate<GameObject>(item),
                        E.SharedMat or E.EditedMat => Enumerate<Material>(item),
                        _ => Enumerate<Texture2D>(item),
                    },
                }).ToList();
                Write("counts", ("key", step.ObservationKey), ("name", step.Label), ("observed", true), ("items", items));
            }

            // 対照の K1: 2 つの root の SceneEdit の id と EditedTex の LoadableObjectId（HANDOFF AC3）。
            private void Ids(RoundStep step)
            {
                Phase(step.ObservationKey);
                if (_stoppedAfter != null)
                {
                    Write("ids", ("key", step.ObservationKey), ("name", step.Label), ("observed", false), ("unobservedAfter", _stoppedAfter));
                    return;
                }
                ReadBegin(step);
                var where = step.ObservationKey;
                var sa = Native("get-roots:" + E.A, where, () => Entry(E.A, E.SceneEdit)).SceneId;
                var sb = Native("get-roots:" + E.B, where, () => Entry(E.B, E.SceneEdit)).SceneId;
                var la = Native("get-roots:" + E.A, where, () => Entry(E.A, E.EditedTex)).Object!.LoadableObjectId;
                var lb = Native("get-roots:" + E.B, where, () => Entry(E.B, E.EditedTex)).Object!.LoadableObjectId;
                Write("ids", ("key", step.ObservationKey), ("name", step.Label), ("observed", true), ("sceneIdA", sa.ToString()), ("sceneIdB", sb.ToString()),
                    ("loadableIdA", la.ToString()), ("loadableIdB", lb.ToString()), ("sceneIdsEqual", sa.Equals(sb)), ("loadableIdsEqual", la.Equals(lb)));
            }

            // ───── 後始末（例外の時も） ─────

            private async UniTask CleanupAsync()
            {
                Phase("cleanup");
                var errors = new List<string>();
                foreach (var h in Enumerable.Reverse(_held).ToList())
                {
                    try
                    {
                        if (h.IsScene) { if (!await UnloadAsync(h)) errors.Add("unload " + h.Step.Label + " left the scene loaded"); }
                        else Release(h);
                    }
                    catch (Exception ex) { errors.Add("drop " + h.Step.Label + ": " + ex.Message); }
                }
                _held.Clear();
                // 帰属できなかった copy（例外・2 つ以上の差）も、fixture の Scene の名前で unload する。
                foreach (var scene in Scenes().Where(x => x.isLoaded && E.Scenes.Contains(x.name)).ToList())
                {
                    try { var op = SceneManager.UnloadSceneAsync(scene); if (op != null) await op; }
                    catch (Exception ex) { errors.Add("unload " + scene.name + ": " + ex.Message); }
                }
                // 登録の逆順に解除する（後から登録した側を先に）。
                foreach (var d in Enumerable.Reverse(_dirs).ToList())
                {
                    try { d.Backend.Unregister(); }
                    catch (Exception ex) { errors.Add("unregister " + d.Name + ": " + ex.Message); }
                }
                _dirs.Clear();
                // wrapper の解除の後に登録が残れば、一覧の handle から直接回収する。
                var reclaimed = new List<string>();
                foreach (var h in ContentLoadManager.GetContentDirectories().Where(x => x.IsValid && x.BuildName.StartsWith("late-", StringComparison.Ordinal)))
                {
                    try { ContentLoadManager.UnregisterContentDirectory(h); reclaimed.Add(h.BuildName); }
                    catch (Exception ex) { errors.Add("reclaim " + h.BuildName + ": " + ex.Message); }
                }
                try { await Resources.UnloadUnusedAssets(); }
                catch (Exception ex) { errors.Add("unload unused: " + ex.Message); }
                var remaining = Listing();
                var scenesLoaded = Scenes().Any(x => x.isLoaded && E.Scenes.Contains(x.name));
                _cleanedUp = remaining.Count == 0 && !scenesLoaded && errors.Count == 0;
                Write("round-cleanup", ("reclaimed", reclaimed), ("remaining", remaining), ("fixtureScenesLoaded", scenesLoaded), ("errors", errors),
                    ("countsAfter", FixtureNames.Select(n => n + "=" + Enumerate<Object>(n).Count).ToList()), ("cleanedUp", _cleanedUp));
            }

            // ───── 観測の部品 ─────

            private static List<object?> Listing() => ContentLoadManager.GetContentDirectories().Select(h =>
            {
                var roots = new List<string>();
                if (h.IsValid)
                {
                    try { roots = ContentLoadManager.GetRootAssets<BuildContentRoot>(h).Select(r => r == null ? "null" : r.BuildIdentity).ToList(); }
                    catch (Exception ex) { roots.Add("unreadable: " + ex.GetType().Name); }
                }
                return (object?)new JsonObject { ["buildName"] = h.IsValid ? h.BuildName : "invalid", ["valid"] = h.IsValid, ["roots"] = roots };
            }).ToList();

            private static List<Scene> Scenes() => Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).ToList();

            private static List<object?> Describe(IEnumerable<Scene> scenes) => scenes.Select(s => (object?)new JsonObject
            {
                ["handle"] = s.handle.ToString(), ["name"] = s.name, ["isLoaded"] = s.isLoaded,
                ["roots"] = s.isLoaded ? s.GetRootGameObjects().Select(x => x == null ? "null" : x.name).ToList() : new List<string>(),
            }).ToList();

            // Unity の偽 null を見落とさないよう、== null で判定する（AGENTS.md）。
            private static string Id(Object? o) => o == null ? "null" : EntityId.ToULong(o.GetEntityId()).ToString();

            private static List<string> Enumerate<T>(string name) where T : Object =>
                Resources.FindObjectsOfTypeAll<T>().Where(x => x != null && x.name == name).Select(x => Id(x)).ToList();

            // GameObject の snapshot（HANDOFF §2.1 の「壊れた」「正しい class」の材料）。component は GetComponents<Component>() の並びのまま、
            // Missing（== null）も位置に残す（同 §2.2 の (f)）。値は MonoBehaviour だけ JsonUtility で読む。
            private static JsonObject ObjectSnapshot(GameObject? go)
            {
                if (go == null) return new JsonObject { ["kind"] = "object", ["null"] = true };
                var components = go.GetComponents<Component>().Select(c => (object?)(c == null
                    ? new JsonObject { ["missing"] = true, ["type"] = "", ["json"] = "" }
                    : new JsonObject { ["missing"] = false, ["type"] = c.GetType().FullName ?? "", ["json"] = c is MonoBehaviour ? JsonUtility.ToJson(c) : "" })).ToList();
                var renderer = go.GetComponent<Renderer>();
                var materials = (renderer == null ? Array.Empty<Material>() : renderer.sharedMaterials).Select(m =>
                {
                    if (m == null) return (object?)new JsonObject { ["null"] = true };
                    var tex = m.mainTexture;
                    return new JsonObject
                    {
                        ["null"] = false, ["id"] = Id(m), ["name"] = m.name,
                        ["shaderNull"] = m.shader == null, ["shaderId"] = Id(m.shader), ["shader"] = m.shader == null ? "" : m.shader.name,
                        ["texNull"] = tex == null, ["texId"] = Id(tex), ["tex"] = tex == null ? "" : tex.name, ["texPixels"] = Pixels(tex as Texture2D),
                    };
                }).ToList();
                return new JsonObject
                {
                    ["kind"] = "object", ["null"] = false, ["id"] = Id(go), ["name"] = go.name, ["rendererNull"] = renderer == null,
                    ["components"] = components, ["materials"] = materials,
                };
            }

            private static JsonObject TextureSnapshot(Texture2D? tex) => tex == null
                ? new JsonObject { ["kind"] = "texture", ["null"] = true }
                : new JsonObject { ["kind"] = "texture", ["null"] = false, ["id"] = Id(tex), ["name"] = tex.name, ["pixels"] = Pixels(tex) };

            // GetPixels32 の順（index は y×幅+x）に RGBA で並べた bytes の sha256。読めない時は理由の文字列（どの版でもない）。
            private static string Pixels(Texture2D? tex)
            {
                if (tex == null) return "null";
                try
                {
                    var pixels = tex.GetPixels32();
                    var bytes = new byte[pixels.Length * 4];
                    for (var i = 0; i < pixels.Length; i++)
                    {
                        bytes[i * 4] = pixels[i].r; bytes[i * 4 + 1] = pixels[i].g; bytes[i * 4 + 2] = pixels[i].b; bytes[i * 4 + 3] = pixels[i].a;
                    }
                    return E.Sha256(bytes);
                }
                catch (Exception ex) { return "unreadable: " + ex.GetType().Name; }
            }

            // ───── record と log ─────

            // log を、その log の後に書く行より前に出す（発生順を保ち、段に結びつける。HANDOFF §2.2 の (j)）。
            private void Write(string type, params (string key, object? value)[] fields)
            {
                _log?.Flush(_phase);
                _run.Write(type, fields);
            }

            private void Phase(string phase)
            {
                _phase = phase;
                _log?.Flush(phase);
            }

            // ───── 終了 ─────

            public void Finish()
            {
                // round の途中で止まった時も、log の購読と LogAssert を元へ戻す。
                _log?.Stop("finish");
                _log = null;
                RestoreGameBootstrap();
                if (_sceneSetupTaken)
                {
                    EditorSceneManager.playModeStartScene = _startScene;
                    if (EditorApplication.isPlaying) HarnessFailures.Add("finished while still in Play; the scene setup was not restored");
                    else if (_setup.All(x => File.Exists(Path.Combine(LateRun.RepoRoot, "unity", x.path))) && _setup.Any(x => x.isActive))
                        EditorSceneManager.RestoreSceneManagerSetup(_setup);
                    else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                }
                var problems = new List<string>();
                if (_care != null) LateAftercare.End(_run, _care, problems, false);
                HarnessFailures.AddRange(problems);
                _run.Write("process-end", ("harnessFailures", HarnessFailures.ToList()), ("ended", _ended), ("cleanedUp", _cleanedUp));
            }

            // project の Game の bootstrap は Play に入ると必ず起動する。process の環境変数で addressables mode を与え、Content Directory を
            // 登録させない（P0 が確かめる）。Game の名前は書かず Framework の型から発見する（a304963b と同じ）。
            private void QuietGameBootstrap()
            {
                var initializers = TypeCache.GetTypesDerivedFrom<AbstractApplicationInitializer>()
                    .Where(t => !t.IsAbstract && t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                        .Any(m => m.IsDefined(typeof(RuntimeInitializeOnLoadMethodAttribute), false))).ToArray();
                var method = initializers.Length == 1 ? initializers[0].GetMethod("GetEnvironmentVariablePrefix",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, Type.EmptyTypes, null) : null;
                // constructor の副作用を避けるため、初期化しない instance で override を呼ぶ。
                var prefix = method?.Invoke(FormatterServices.GetUninitializedObject(initializers[0]), null) as string;
                if (prefix != null)
                {
                    _envKey = prefix + "CONTENT__RUNTIMEMODE";
                    _envPrevious = Environment.GetEnvironmentVariable(_envKey, EnvironmentVariableTarget.Process);
                    Environment.SetEnvironmentVariable(_envKey, "addressables", EnvironmentVariableTarget.Process);
                }
                _run.Write("environment", ("gameBootstrap", initializers.Length), ("envKey", _envKey), ("mode", "addressables"));
            }

            private void RestoreGameBootstrap()
            {
                if (_envKey.Length != 0) Environment.SetEnvironmentVariable(_envKey, _envPrevious, EnvironmentVariableTarget.Process);
            }
        }
    }
}
