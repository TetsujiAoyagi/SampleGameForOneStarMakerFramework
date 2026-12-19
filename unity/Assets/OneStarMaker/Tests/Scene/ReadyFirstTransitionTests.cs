#nullable enable

using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.ReadyFirst;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 「新しい Scene を先に Ready にしてから旧い Scene を外す」別の遷移の手順を、test の中の code として、寿命の公開の契約だけで、
    /// 実の Scene System の木を通して書けるかを示す（製品には入れない）。寿命の調停と個体の手順は変えない。
    /// </summary>
    [TestFixture]
    public sealed class ReadyFirstTransitionTests : SceneOperationTestBase
    {
        private FakeLoadingDisplay _display = null!;

        private IScenes Scenes => Director;

        /// <summary>新旧が同時に IsAvailable の時点があり、その後で旧い個体を外し、新しい個体だけが残る。</summary>
        [UnityTest]
        public IEnumerator Coexists_ThenRemovesOld() => UniTask.ToCoroutine(async () =>
        {
            Build();
            var old = await Within(Scenes.Add("A"));
            var coexisted = false;
            var procedure = new ReadyFirstProcedure(Scenes, _display)
            {
                OnCoexist = (o, n) => coexisted = o.IsAvailable && n.IsAvailable,
            };

            var result = await Within(procedure.Run(old, "B"));

            Assert.That(coexisted, Is.True, "both were available at one point");
            Assert.That(result.Status, Is.EqualTo(ReadyFirstStatus.Completed));
            Assert.That(old.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(Scenes.Find("A"), Is.Null);
            Assert.That(Scenes.Find("B")?.IsAvailable, Is.True);
            Assert.That(_display.HideCallCount, Is.EqualTo(1));
        });

        /// <summary>新しい Add が失敗したら、旧い個体は IsAvailable のまま残る。</summary>
        [UnityTest]
        public IEnumerator AddFails_KeepsOld() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            Build();
            Factory.OnCreated = created =>
            {
                if (created.SceneResource.Identity == "B")
                {
                    created.LoadedAction = _ => throw new InvalidOperationException("B OnLoaded fault");
                }
            };
            var old = await Within(Scenes.Add("A"));

            var result = await Within(new ReadyFirstProcedure(Scenes, _display).Run(old, "B"));

            Assert.That(result.Status, Is.EqualTo(ReadyFirstStatus.AddFailed));
            Assert.That(result.AddOutcome?.Status, Is.EqualTo(SceneRequestStatus.NotReady));
            Assert.That(old.IsAvailable, Is.True, "the old instance stays");
            Assert.That(_display.HideCallCount, Is.EqualTo(1));
        });

        /// <summary>旧い個体の解放が失敗しても、手順の結果は「新しい個体 Ready・旧い撤去の失敗」で終端まで決まる。</summary>
        [UnityTest]
        public IEnumerator RemoveOldFails_ResultIsTerminal() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            Build();
            Director.UnitySceneUnloadAction = id => id == "A"
                ? UniTask.FromException(new InvalidOperationException("A release fault"))
                : UniTask.CompletedTask;
            var old = await Within(Scenes.Add("A"));

            var result = await Within(new ReadyFirstProcedure(Scenes, _display).Run(old, "B"));

            Assert.That(result.Status, Is.EqualTo(ReadyFirstStatus.RemoveOldFailed));
            Assert.That(result.AddOutcome?.Status, Is.EqualTo(SceneRequestStatus.Ready));
            Assert.That(result.RemoveFailure, Is.InstanceOf<SceneReleaseFailedException>());
            Assert.That(Scenes.Find("B")?.IsAvailable, Is.True);
            Assert.That(_display.HideCallCount, Is.EqualTo(1));
        });

        /// <summary>Show の失敗では何も変えず、Hide の失敗では新旧の結果が決まったまま表示の失敗を持つ。</summary>
        [UnityTest]
        public IEnumerator DisplayFails_ResultIsTerminal() => UniTask.ToCoroutine(async () =>
        {
            Build();
            var old = await Within(Scenes.Add("A"));
            _display.ShowFailure = new InvalidOperationException("show failure");

            var showFailed = await Within(new ReadyFirstProcedure(Scenes, _display).Run(old, "B"));

            Assert.That(showFailed.Status, Is.EqualTo(ReadyFirstStatus.ShowFailed));
            Assert.That(old.IsAvailable, Is.True);
            Assert.That(Scenes.Find("B"), Is.Null);
            Assert.That(_display.HideCallCount, Is.EqualTo(1));

            _display.ShowFailure = null;
            _display.HideFailure = new InvalidOperationException("hide failure");
            var hideFailed = await Within(new ReadyFirstProcedure(Scenes, _display).Run(old, "B"));

            Assert.That(hideFailed.Status, Is.EqualTo(ReadyFirstStatus.Completed));
            Assert.That(hideFailed.DisplayFailure, Is.SameAs(_display.HideFailure));
            Assert.That(hideFailed.AddOutcome?.Status, Is.EqualTo(SceneRequestStatus.Ready));
            Assert.That(old.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(Scenes.Find("B")?.IsAvailable, Is.True);
        });

        /// <summary>手順の型も、遷移の層と同じ検査器で、Scene System の公開の契約だけを参照すると確かめる。</summary>
        [Test]
        public void Procedure_ReferencesOnlyPublicSceneContract()
        {
            const string ns = "OneStarMaker.Tests.SceneSystem.ReadyFirst";
            var types = SceneContractScanner.TypesInNamespace(typeof(ReadyFirstProcedure).Assembly, ns);
            Assert.That(types, Does.Contain(typeof(ReadyFirstProcedure)));

            var violations = SceneContractScanner.Scan(types, ns);

            Assert.That(violations, Is.Empty, string.Join("\n", violations));
        }

        private void Build()
        {
            _display = new FakeLoadingDisplay();
            BuildTree(_display, ("A", null, LoadType.OnDemand), ("B", null, LoadType.OnDemand));
        }
    }
}

namespace OneStarMaker.Tests.SceneSystem.ReadyFirst
{
    public enum ReadyFirstStatus
    {
        Completed,
        ShowFailed,
        AddFailed,
        RemoveOldFailed,
    }

    public readonly struct ReadyFirstResult
    {
        public ReadyFirstResult(
            ReadyFirstStatus status, SceneAddOutcome? addOutcome, SceneEnd? oldEnd, Exception? removeFailure, Exception? displayFailure)
        {
            Status = status;
            AddOutcome = addOutcome;
            OldEnd = oldEnd;
            RemoveFailure = removeFailure;
            DisplayFailure = displayFailure;
        }

        public ReadyFirstStatus Status { get; }

        public SceneAddOutcome? AddOutcome { get; }

        public SceneEnd? OldEnd { get; }

        public Exception? RemoveFailure { get; }

        public Exception? DisplayFailure { get; }
    }

    /// <summary>
    /// 先に新しい Scene を Ready にしてから旧い個体を外す手順。IScenes・ISceneInstance・SceneRequest・SceneRemoval・ILoadingDisplay だけを使う。
    /// Show → Add（Ready まで）→ 新旧が同時に在る点 → 旧い個体の Remove → Hide。Add が Ready に達しなければ旧い個体を外さない。
    /// </summary>
    public sealed class ReadyFirstProcedure
    {
        private readonly IScenes _scenes;
        private readonly ILoadingDisplay _display;

        public ReadyFirstProcedure(IScenes scenes, ILoadingDisplay display)
        {
            _scenes = scenes;
            _display = display;
        }

        /// <summary>新旧が同時に在る点で呼ぶ（旧い個体, 新しい個体）。</summary>
        public Action<ISceneInstance, ISceneInstance>? OnCoexist { get; set; }

        public async UniTask<ReadyFirstResult> Run(ISceneInstance old, string to, LoadingDisplayType displayType = LoadingDisplayType.BlackScreen)
        {
            var status = ReadyFirstStatus.Completed;
            SceneAddOutcome? addOutcome = null;
            SceneEnd? oldEnd = null;
            Exception? removeFailure = null;
            Exception? displayFailure = null;
            try
            {
                await _display.Show(displayType, CancellationToken.None);
            }
            catch (Exception)
            {
                status = ReadyFirstStatus.ShowFailed;
            }

            if (status == ReadyFirstStatus.Completed)
            {
                var outcome = await _scenes.Add(to, CancellationToken.None).Outcome;
                addOutcome = outcome;
                if (outcome.Status != SceneRequestStatus.Ready)
                {
                    status = ReadyFirstStatus.AddFailed;
                }
                else
                {
                    OnCoexist?.Invoke(old, outcome.Instance!);
                    try
                    {
                        oldEnd = await _scenes.Remove(old);
                    }
                    catch (Exception ex)
                    {
                        removeFailure = ex;
                        status = ReadyFirstStatus.RemoveOldFailed;
                    }
                }
            }

            try
            {
                await _display.Hide(CancellationToken.None);
            }
            catch (Exception ex)
            {
                displayFailure = ex;
            }

            return new ReadyFirstResult(status, addOutcome, oldEnd, removeFailure, displayFailure);
        }
    }
}
