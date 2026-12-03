#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.Serialization;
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
using E = OneStarMaker.Tests.Editor.Spikes.UnitAppend.UnitExpected;
using Object = UnityEngine.Object;

namespace OneStarMaker.Tests.Editor.Spikes.UnitAppend
{
    /// <summary>
    /// round の process（HANDOFF §2.2 の round、AC2〜AC7・AC9）。1 つの Unity process が 1 つの round だけを、その process の最初の Play で行う。
    /// 操作の列は <see cref="UnitExpected.Script"/> をそのまま実行し、生の値（snapshot、Scene の一覧、登録の一覧、`_runtime`、log）を record に書く。
    /// 判定しない（補助の判定は UnitVerdict が record から決め、判定 C は record の観測の行から自分で読む）。
    /// 登録・root の取得・解除と Loadable の load は製品の UnityContentDirectoryBackend を無改変で使う。Scene の load は同じ Scene の id の copy を
    /// 要求ごとに見分けるため、round の code が SceneManager.LoadSceneAsync を 1 つずつ呼び、呼ぶ前後の Scene の一覧の差で新しい copy を決める
    /// （S4-4a の §2.2 の (l)）。登録の一覧は Unity の公開 API ContentLoadManager.GetContentDirectories() を直接読む。
    /// StateSo の `_runtime` は probe の型を参照せず reflection（field 名 `_runtime`、int、NonPublic | Instance）で読み書きする（HANDOFF §2.1）。
    /// test が assert するのは harness の成立（開始行と終了行、後始末、log の購読と LogAssert の復元）だけで、答えの向きは assert しない。
    /// 前提: Enter Play Mode で Domain Reload が無効（本 project の既定）。開始時に確かめ、違えば Play に入らない。
    /// </summary>
    public sealed class UnitRounds
    {
        // 測定の途中の hang は round の test の Timeout（30 分）で止まる（HANDOFF §2.5 の試行の採否）。
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator AloneU1() => Run(E.AloneU1);
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator AloneU2() => Run(E.AloneU2);
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator AloneU3() => Run(E.AloneU3);
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator PreU() => Run(E.PreU);
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator LateU() => Run(E.LateU);
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator LateDisjoint() => Run(E.LateDisjoint);
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator LateOverlay() => Run(E.LateOverlay);
        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator LateOverlayRestack() => Run(E.LateOverlayRestack);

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
            private static readonly string[] FixtureNames = E.Textures.Concat(E.Materials).Concat(E.RootObjectNames)
                .Concat(new[] { E.StateSo, E.SharedShaderName, E.U3ShaderName }).ToArray();
            private UnitRun _run = null!;
            private UnitAftercare? _care;
            private UnitLog? _log;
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
            // 離した物の参照（解除の直後に == null を記録するため。答えに使わない。HANDOFF §2.2 の表の下）。
            private readonly List<(string label, Object? asset)> _dropped = new List<(string, Object?)>();
            // 最初に失敗した操作の key。以後の操作は行わず、観測の行は「観測できなかった（この操作の後）」で書く（HANDOFF §2.5 の観測の値）。
            private string? _stoppedAfter;
            private int _order;
            private bool _ended, _cleanedUp;

            public bool Ready { get; private set; }
            public List<string> HarnessFailures { get; } = new List<string>();

            public static Session Start(string round)
            {
                var s = new Session { _round = round };
                s._run = UnitRun.OpenRound();
                s._run.Round = round;
                s._run.WriteScope();
                var first = File.Exists(s._run.FirstFactsPath) ? UnitJson.Parse(File.ReadAllText(s._run.FirstFactsPath)) as JsonObject : null;
                List<string> digests;
                try { digests = UnitBuilds.Digests(s._run.Root); }
                catch (Exception ex) { digests = new List<string> { "unreadable: " + ex.Message }; }
                var firstDigests = first?.Strs("digests").ToList() ?? new List<string>();
                var domainReloadDisabled = EditorSettings.enterPlayModeOptionsEnabled && (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) != 0;
                var targetOk = EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneWindows64 && EditorUserBuildSettings.standaloneBuildSubtarget == StandaloneBuildSubtarget.Player;
                var runMatched = first != null && first.Str("runId") == s._run.RunId;
                var headMatched = first != null && first.Str("head") == s._run.Head && s._run.Head.Length == 40;
                var digestsMatched = firstDigests.Count == E.Directories.Length && digests.SequenceEqual(firstDigests);
                s._run.Write("round-header", ("domainReloadDisabled", domainReloadDisabled), ("activeBuildTarget", EditorUserBuildSettings.activeBuildTarget.ToString()),
                    ("standaloneBuildSubtarget", EditorUserBuildSettings.standaloneBuildSubtarget.ToString()), ("targetOk", targetOk),
                    ("runId", s._run.RunId), ("firstRunId", first?.Str("runId")), ("firstHead", first?.Str("head")), ("runMatched", runMatched), ("headMatched", headMatched),
                    ("digests", digests), ("firstDigests", firstDigests), ("digestsMatched", digestsMatched));
                s._care = UnitAftercare.Begin(s._run);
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
                    s._run.Write("round-abort", ("reason", "the Play conditions (HANDOFF AC9) do not hold; Play was not entered"));
                    s.HarnessFailures.Add("the Play conditions do not hold");
                }
                return s;
            }

            public void BeforePlay()
            {
                _log = UnitLog.Start(_run);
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
                    var sourceInAssetDatabase = AssetDatabase.IsValidFolder(UnitFixture.Folder);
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
                        case RoundStep.WriteRuntime: ok = WriteRuntime(step, end); break;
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
                    ("entityId", snapshot != null && snapshot.Bool("null") == false ? snapshot.Str("id") : ""), ("snapshot", snapshot));
            }

            private bool Register(RoundStep step, JsonObject end)
            {
                var d = new Dir(step.Directory);
                // 例外の時も cleanup が解除できるよう、呼ぶ前に台帳へ入れる。
                _dirs.Add(d);
                // 登録が例外で拒まれた時も、その直後の一覧の件数を record に残す（HANDOFF の AC4・AC7。拒否の直後の一覧は
                // 後の行のどこにも出ないので、ここで読まないと失われる）。例外は一覧を書いた後に投げ直し、StepAsync が error に書く。
                var ok = false;
                Exception? failure = null;
                try { ok = d.Backend.Register(UnitBuilds.Output(_run.Root, step.Directory)); }
                catch (Exception ex) { failure = ex; }
                var roots = new List<string>();
                if (ok)
                {
                    try { roots = d.Backend.GetRoots().Select(r => r == null ? "null" : r.BuildIdentity).ToList(); }
                    catch (Exception ex) { roots.Add("unreadable: " + ex.Message); }
                }
                end["handleValid"] = ok;
                end["rootsOfHandle"] = roots;
                end["identityMatched"] = roots.Count == 1 && roots[0] == E.IdentityOf(step.Directory);
                WriteListing(end, failure);
                if (failure != null) ExceptionDispatchInfo.Capture(failure).Throw();
                return ok;
            }

            // 一覧の読みが失敗しても、先に起きた登録・解除の例外を失わない（一覧の読みの例外は listingError に残す）。
            private static void WriteListing(JsonObject end, Exception? pending)
            {
                try
                {
                    var listing = Listing();
                    end["listing"] = listing;
                    end["listingCount"] = listing.Count;
                }
                catch (Exception ex) when (pending != null)
                {
                    end["listingError"] = ex.GetType().FullName + ": " + ex.Message;
                }
            }

            private bool Unregister(RoundStep step, JsonObject end)
            {
                var d = _dirs.FirstOrDefault(x => x.Name == step.Directory) ?? throw new InvalidOperationException(step.Directory + " is not registered by the round.");
                // 登録と同じく、解除が例外を投げた時も直後の一覧を残してから投げ直す。失敗した物は台帳に残し、後始末が解除を試みる。
                Exception? failure = null;
                try { d.Backend.Unregister(); }
                catch (Exception ex) { failure = ex; }
                if (failure == null) _dirs.Remove(d);
                WriteListing(end, failure);
                if (failure != null) ExceptionDispatchInfo.Capture(failure).Throw();
                // 解除の直後の、離した物の == null（帰属の手がかり。答えに使わない）。
                end["droppedNull"] = _dropped.Select(x => (object?)new JsonObject { ["label"] = x.label, ["null"] = x.asset == null }).ToList();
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
                // GameObject には ?? を使わない（Unity の偽 null。AGENTS.md）。1 つ目を受けて == null で 2 つ目に落とす。
                var root = roots.FirstOrDefault(x => x != null && E.RootObjectNames.Contains(x.name));
                if (root == null) root = roots.FirstOrDefault(x => x != null);
                held.Root = root;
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
                // 要求ごとに同じ LoadableObjectId から別の Loadable を作って製品の backend に渡す（S4-4a と同じ。保持中の operation を
                // もう一度 await すると Unity が例外を投げる）。型は Object で受け、返った物の型を snapshot に書く（型の誤りを例外にせず観測する）。
                var request = new BuildContentEntry(entry.LogicalKey, entry.StableKey, entry.Representation, new Loadable<Object>(source.LoadableObjectId),
                    entry.FileGuid, entry.LocalFileId, entry.Category);
                var token = await d.Backend.LoadObjectAsync<Object>(request);
                var held = new Held(step, d) { Token = token, Asset = token.Asset };
                _held.Add(held);
                held.LoadSnapshot = AssetSnapshot(step.Item, held.Asset);
                end["entityId"] = Id(held.Asset);
                end["assetType"] = held.Asset == null ? "" : held.Asset.GetType().FullName;
                return (held.Asset != null, held, idValue);
            }

            // L0 の後に 1 回だけ、保持している StateSo の _runtime に書く（HANDOFF §2.2 の (e)）。
            private bool WriteRuntime(RoundStep step, JsonObject end)
            {
                var h = Find(step.Label, false);
                var field = h.Asset == null ? null : h.Asset.GetType().GetField("_runtime", BindingFlags.NonPublic | BindingFlags.Instance);
                end["assetType"] = h.Asset == null ? "" : h.Asset.GetType().FullName;
                end["value"] = (long)E.Written;
                if (field == null || field.FieldType != typeof(int)) { end["reason"] = "no int _runtime field"; return false; }
                field.SetValue(h.Asset, E.Written);
                end["readBack"] = Runtime(h.Asset);
                return true;
            }

            private Held Find(string label, bool scene) =>
                _held.FirstOrDefault(x => x.Step.Label == label && x.IsScene == scene) ?? throw new InvalidOperationException("Not held: " + label);

            private async UniTask<bool> UnloadAsync(Held h)
            {
                var operation = h.Scene.IsValid() && h.Scene.isLoaded ? SceneManager.UnloadSceneAsync(h.Scene) : null;
                if (operation != null) await operation;
                var stillLoaded = h.Scene.IsValid() && h.Scene.isLoaded;
                if (!stillLoaded) { _held.Remove(h); _dropped.Add((h.Step.Label, h.Root)); }
                return !stillLoaded;
            }

            private bool Release(Held h)
            {
                if (h.Token != null) h.Owner.Backend.Release(h.Token);
                _held.Remove(h);
                _dropped.Add((h.Step.Label, h.Asset));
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
                    var now = h.IsScene ? ObjectSnapshot(h.Root) : AssetSnapshot(h.Step.Item, h.Asset);
                    return (object?)new JsonObject
                    {
                        ["label"] = h.Step.Label, ["item"] = h.Step.Item, ["dir"] = h.Step.Directory, ["group"] = h.Step.Group,
                        ["sceneLoaded"] = h.IsScene ? h.Scene.IsValid() && h.Scene.isLoaded : (object?)null,
                        ["snapshot"] = now,
                        // 補助（判定に使わない）: load した直後の値との比較。判定 C は loaded の行の snapshot と比べ直す。
                        ["broken"] = UnitVerdict.BrokenItems(h.LoadSnapshot, now),
                    };
                }).ToList();
                var directories = Native("listing", step.ObservationKey, Listing);
                Write("checkpoint", ("key", step.ObservationKey), ("name", step.Label), ("observed", true), ("items", items),
                    ("dropped", _dropped.Select(x => x.label).ToList()), ("directories", directories));
            }

            // 確認点・計数の読みの前に書く行と、読みの中の native の呼び出しの前後に書く行（S4-4a と同じ。key を持たない）。
            private void ReadBegin(RoundStep step) => Write("read-begin", ("read", step.Kind), ("name", step.Label));

            private T Native<T>(string call, string where, Func<T> read)
            {
                Write("native-begin", ("call", call), ("in", where));
                try { return read(); }
                finally { Write("native-end", ("call", call), ("in", where)); }
            }

            // 実体の数（HANDOFF §2.1「実体の数」）。保持している物から参照をたどった EntityId と経路と、Resources.FindObjectsOfTypeAll の
            // 同名・同型の列挙を物ごとに書く。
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
                string? ItemOf(Object o) => o is Shader s ? ShaderItem(s.name) : E.Counted.Contains(o.name) ? o.name : null;
                void Material(Material? m, string route)
                {
                    if (m == null) return;
                    Add(ItemOf(m), m, route);
                    if (m.shader != null) Add(ItemOf(m.shader), m.shader, route);
                    if (m.mainTexture != null) Add(ItemOf(m.mainTexture), m.mainTexture, route);
                }
                foreach (var h in _held)
                {
                    var route = h.Step.Label;
                    if (!h.IsScene)
                    {
                        if (h.Asset is Material m) Material(m, route);
                        else if (h.Asset != null) Add(ItemOf(h.Asset), h.Asset, route);
                        continue;
                    }
                    var go = h.Root;
                    if (go == null) continue;
                    var renderer = go.GetComponent<Renderer>();
                    if (renderer != null) foreach (var m in renderer.sharedMaterials) Material(m, route);
                    var state = StateOf(go);
                    if (state != null) Add(ItemOf(state), state, route + "._state");
                }
                var items = E.Counted.Select(item => (object?)new JsonObject
                {
                    ["item"] = item, ["reached"] = reached[item],
                    ["enumerated"] = item switch
                    {
                        E.SharedShader => Enumerate<Shader>(E.SharedShaderName),
                        E.U3Shader => Enumerate<Shader>(E.U3ShaderName),
                        E.StateSo => Enumerate<ScriptableObject>(item),
                        _ when E.Materials.Contains(item) => Enumerate<Material>(item),
                        _ => Enumerate<Texture2D>(item),
                    },
                }).ToList();
                Write("counts", ("key", step.ObservationKey), ("name", step.Label), ("observed", true), ("items", items));
            }

            private static string? ShaderItem(string name) => name == E.SharedShaderName ? E.SharedShader : name == E.U3ShaderName ? E.U3Shader : null;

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
                foreach (var h in ContentLoadManager.GetContentDirectories().Where(x => x.IsValid && x.BuildName.StartsWith(E.BuildPrefix, StringComparison.Ordinal)))
                {
                    try { ContentLoadManager.UnregisterContentDirectory(h); reclaimed.Add(h.BuildName); }
                    catch (Exception ex) { errors.Add("reclaim " + h.BuildName + ": " + ex.Message); }
                }
                _dropped.Clear();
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

            // Loadable の物の snapshot。物の名前から形を決め、返った物の型は型として書く（型の誤りは Q4 が読む）。
            private static JsonObject AssetSnapshot(string item, Object? asset)
            {
                if (item == E.StateSo) return StateSnapshot(asset);
                if (E.Textures.Contains(item)) return TextureSnapshot(asset);
                if (E.Materials.Contains(item)) return MaterialSnapshot(asset);
                return new JsonObject { ["kind"] = "object", ["null"] = asset == null, ["id"] = Id(asset), ["type"] = asset == null ? "" : asset.GetType().FullName };
            }

            // GameObject の snapshot（HANDOFF §2.1 の「壊れた」「正しい class」の材料）。component は GetComponents<Component>() の並びのまま、
            // Missing（== null）も位置に残す。値は MonoBehaviour だけ JsonUtility で読み、_state は「null か、参照先の名前と _tag」に読み替える。
            private static JsonObject ObjectSnapshot(GameObject? go)
            {
                if (go == null) return new JsonObject { ["kind"] = "object", ["null"] = true };
                var components = go.GetComponents<Component>().Select(c => (object?)(c == null
                    ? new JsonObject { ["missing"] = true, ["type"] = "", ["json"] = "" }
                    : new JsonObject { ["missing"] = false, ["type"] = c.GetType().FullName ?? "", ["json"] = c is MonoBehaviour mb ? ComponentJson(mb) : "" })).ToList();
                var renderer = go.GetComponent<Renderer>();
                var materials = (renderer == null ? Array.Empty<Material>() : renderer.sharedMaterials).Select(m =>
                {
                    if (m == null) return (object?)new JsonObject { ["null"] = true };
                    var o = MaterialFields(m);
                    o["null"] = false;
                    return o;
                }).ToList();
                var state = StateOf(go);
                var stateRef = state == null ? new JsonObject { ["null"] = true } : StateSnapshot(state);
                return new JsonObject
                {
                    ["kind"] = "object", ["null"] = false, ["id"] = Id(go), ["name"] = go.name, ["rendererNull"] = renderer == null,
                    ["components"] = components, ["materials"] = materials, ["stateRef"] = stateRef,
                };
            }

            // ProbeBoth の _state（serialize された参照）。field が無い・値が無い時は null。
            private static Object? StateOf(GameObject go)
            {
                foreach (var c in go.GetComponents<MonoBehaviour>())
                {
                    if (c == null) continue;
                    var field = c.GetType().GetField("_state", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (field == null) continue;
                    var value = field.GetValue(c) as Object;
                    return value == null ? null : value;
                }
                return null;
            }

            private static string ComponentJson(MonoBehaviour c)
            {
                var json = JsonUtility.ToJson(c);
                var field = c.GetType().GetField("_state", BindingFlags.NonPublic | BindingFlags.Instance);
                if (field == null) return json;
                var parsed = UnitJson.Parse(json) as JsonObject;
                if (parsed == null) return json;
                var state = field.GetValue(c) as Object;
                parsed["_state"] = state == null ? new JsonObject { ["null"] = true }
                    : new JsonObject { ["null"] = false, ["name"] = state.name, ["tag"] = Field(state, "_tag") as string ?? "" };
                return UnitJson.Write(parsed);
            }

            private static object? Field(Object o, string name) => o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(o);

            private static JsonObject StateSnapshot(Object? o)
            {
                if (o == null) return new JsonObject { ["kind"] = "state", ["null"] = true };
                return new JsonObject
                {
                    ["kind"] = "state", ["null"] = false, ["id"] = Id(o), ["name"] = o.name, ["type"] = o.GetType().FullName,
                    ["json"] = o is ScriptableObject ? JsonUtility.ToJson(o) : "", ["runtime"] = Runtime(o),
                };
            }

            // _runtime の読み（HANDOFF §2.1）。field が見つからない・型が違う・例外の時は ok が false で理由を書く。
            private static JsonObject Runtime(Object? o)
            {
                if (o == null) return new JsonObject { ["ok"] = false, ["reason"] = "null" };
                try
                {
                    var field = o.GetType().GetField("_runtime", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (field == null || field.FieldType != typeof(int)) return new JsonObject { ["ok"] = false, ["reason"] = "no int _runtime on " + o.GetType().FullName };
                    return new JsonObject { ["ok"] = true, ["value"] = (long)(int)field.GetValue(o)! };
                }
                catch (Exception ex) { return new JsonObject { ["ok"] = false, ["reason"] = ex.GetType().Name + ": " + ex.Message }; }
            }

            private static JsonObject MaterialSnapshot(Object? o)
            {
                var m = o as Material;
                if (m == null) return new JsonObject { ["kind"] = "material", ["null"] = true, ["type"] = o == null ? "" : o.GetType().FullName };
                var s = MaterialFields(m);
                s["kind"] = "material";
                s["null"] = false;
                return s;
            }

            private static JsonObject MaterialFields(Material m)
            {
                var tex = m.mainTexture;
                return new JsonObject
                {
                    ["id"] = Id(m), ["name"] = m.name,
                    ["shaderNull"] = m.shader == null, ["shaderId"] = Id(m.shader), ["shader"] = m.shader == null ? "" : m.shader.name,
                    ["texNull"] = tex == null, ["texId"] = Id(tex), ["tex"] = tex == null ? "" : tex.name, ["texPixels"] = Pixels(tex as Texture2D),
                };
            }

            private static JsonObject TextureSnapshot(Object? o)
            {
                var tex = o as Texture2D;
                return tex == null
                    ? new JsonObject { ["kind"] = "texture", ["null"] = true, ["type"] = o == null ? "" : o.GetType().FullName }
                    : new JsonObject { ["kind"] = "texture", ["null"] = false, ["id"] = Id(tex), ["name"] = tex.name, ["pixels"] = Pixels(tex) };
            }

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
                    else if (_setup.All(x => File.Exists(Path.Combine(UnitRun.RepoRoot, "unity", x.path))) && _setup.Any(x => x.isActive))
                        EditorSceneManager.RestoreSceneManagerSetup(_setup);
                    else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                }
                var problems = new List<string>();
                if (_care != null) UnitAftercare.End(_run, _care, problems, false);
                HarnessFailures.AddRange(problems);
                _run.Write("process-end", ("harnessFailures", HarnessFailures.ToList()), ("ended", _ended), ("cleanedUp", _cleanedUp));
            }

            // project の Game の bootstrap は Play に入ると必ず起動する。process の環境変数で addressables mode を与え、Content Directory を
            // 登録させない（P0 が確かめる）。Game の名前は書かず Framework の型から発見する（S4-4a と同じ）。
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
