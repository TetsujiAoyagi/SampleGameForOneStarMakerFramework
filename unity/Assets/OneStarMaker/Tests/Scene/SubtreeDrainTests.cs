#nullable enable

using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 部分木の drain（<see cref="SubtreeDrain"/>）の数の増減と完了だけを見る（Unity の型と Director に依らない）。
    /// member の状態は一方向（ロード中 → Active → 終端）で、遷移ごとに 1 回だけ数を減らす。登録を締めた後の登録は受けない。
    /// 結線（Director がいつ登録・通知するか）は SceneTreeClosureTests が実 Director で見る。
    /// </summary>
    [TestFixture]
    public sealed class SubtreeDrainTests
    {
        private static bool IsDone(UniTask task) => task.Status != UniTaskStatus.Pending;

        [Test]
        public void Empty_CompletesOnSeal()
        {
            var drain = new SubtreeDrain();
            Assert.That(IsDone(drain.WhenNoLoading), Is.False, "not sealed yet");
            drain.Seal();
            Assert.That(IsDone(drain.WhenNoLoading), Is.True);
            Assert.That(IsDone(drain.WhenAllTerminal), Is.True);
            Assert.That(drain.Live, Is.EqualTo(0));
        }

        [Test]
        public void LoadingMember_ActiveThenTerminal_CountsDownOnce()
        {
            var drain = new SubtreeDrain();
            var member = new object();
            Assert.That(drain.Register(member, active: false, terminal: false), Is.True);
            drain.Seal();
            Assert.That(drain.Loading, Is.EqualTo(1));
            Assert.That(drain.Live, Is.EqualTo(1));
            Assert.That(IsDone(drain.WhenNoLoading), Is.False);

            drain.MarkActive(member);
            Assert.That(drain.Loading, Is.EqualTo(0));
            Assert.That(IsDone(drain.WhenNoLoading), Is.True);
            Assert.That(IsDone(drain.WhenAllTerminal), Is.False);

            // 2 回目の Active は数を変えない。
            drain.MarkActive(member);
            Assert.That(drain.Loading, Is.EqualTo(0));

            drain.MarkTerminal(member);
            Assert.That(drain.Live, Is.EqualTo(0));
            Assert.That(IsDone(drain.WhenAllTerminal), Is.True);

            // 2 回目の終端は数を変えない（負にしない）。
            drain.MarkTerminal(member);
            Assert.That(drain.Live, Is.EqualTo(0));
            Assert.That(drain.Loading, Is.EqualTo(0));
        }

        [Test]
        public void LoadingMember_TerminalWithoutActive_DecrementsBothOnce()
        {
            var drain = new SubtreeDrain();
            var member = new object();
            drain.Register(member, active: false, terminal: false);
            drain.Seal();

            drain.MarkTerminal(member);
            Assert.That(drain.Loading, Is.EqualTo(0));
            Assert.That(drain.Live, Is.EqualTo(0));
            Assert.That(IsDone(drain.WhenNoLoading), Is.True);
            Assert.That(IsDone(drain.WhenAllTerminal), Is.True);

            // 終端の後の Active は数を変えない（状態は一方向）。
            drain.MarkActive(member);
            Assert.That(drain.Loading, Is.EqualTo(0));
        }

        [Test]
        public void ActiveMember_CountsOnlyLive()
        {
            var drain = new SubtreeDrain();
            var member = new object();
            drain.Register(member, active: true, terminal: false);
            drain.Seal();
            Assert.That(drain.Loading, Is.EqualTo(0));
            Assert.That(drain.Live, Is.EqualTo(1));
            Assert.That(IsDone(drain.WhenNoLoading), Is.True);
            Assert.That(IsDone(drain.WhenAllTerminal), Is.False);

            drain.MarkTerminal(member);
            Assert.That(IsDone(drain.WhenAllTerminal), Is.True);
        }

        [Test]
        public void TerminalBeforeRegistration_IsNotCounted()
        {
            // 登録の前に終端した member は終端として登録すれば数に入らない（通知の取りこぼしで数が狂わない）。
            var drain = new SubtreeDrain();
            var member = new object();
            drain.Register(member, active: false, terminal: true);
            drain.Seal();
            Assert.That(drain.Live, Is.EqualTo(0));
            Assert.That(IsDone(drain.WhenAllTerminal), Is.True);
            drain.MarkTerminal(member);
            Assert.That(drain.Live, Is.EqualTo(0));
        }

        [Test]
        public void TransitionsBeforeSeal_AreCountedButCompleteOnlyAfterSeal()
        {
            var drain = new SubtreeDrain();
            var a = new object();
            var b = new object();
            drain.Register(a, active: false, terminal: false);
            drain.Register(b, active: false, terminal: false);
            drain.MarkTerminal(a);
            drain.MarkActive(b);
            Assert.That(IsDone(drain.WhenNoLoading), Is.False, "not sealed yet");
            drain.Seal();
            Assert.That(IsDone(drain.WhenNoLoading), Is.True);
            Assert.That(IsDone(drain.WhenAllTerminal), Is.False);
            drain.MarkTerminal(b);
            Assert.That(IsDone(drain.WhenAllTerminal), Is.True);
        }

        [Test]
        public void RegistrationAfterSeal_AndDuplicate_AreRefused()
        {
            var drain = new SubtreeDrain();
            var member = new object();
            Assert.That(drain.Register(member, active: false, terminal: false), Is.True);
            Assert.That(drain.Register(member, active: false, terminal: false), Is.False, "duplicate");
            drain.Seal();
            Assert.That(drain.Register(new object(), active: false, terminal: false), Is.False, "after seal");
            Assert.That(drain.Live, Is.EqualTo(1));
            Assert.That(drain.Members.Count, Is.EqualTo(1));
        }

        [Test]
        public void UnknownMember_TransitionsAreIgnored()
        {
            var drain = new SubtreeDrain();
            drain.Register(new object(), active: false, terminal: false);
            drain.Seal();
            drain.MarkActive(new object());
            drain.MarkTerminal(new object());
            Assert.That(drain.Loading, Is.EqualTo(1));
            Assert.That(drain.Live, Is.EqualTo(1));
        }

        [Test]
        public void OverlappingDrains_SameMember_EachCountsDown()
        {
            // 1 つの世代は閉じている祖先の数だけの drain の member になりうる。遷移は全部の drain に届く。
            var child = new SubtreeDrain();
            var parent = new SubtreeDrain();
            var grandchild = new object();
            child.Register(grandchild, active: false, terminal: false);
            parent.Register(grandchild, active: false, terminal: false);
            child.Seal();
            parent.Seal();

            child.MarkActive(grandchild);
            parent.MarkActive(grandchild);
            Assert.That(IsDone(child.WhenNoLoading), Is.True);
            Assert.That(IsDone(parent.WhenNoLoading), Is.True);

            child.MarkTerminal(grandchild);
            parent.MarkTerminal(grandchild);
            Assert.That(IsDone(child.WhenAllTerminal), Is.True);
            Assert.That(IsDone(parent.WhenAllTerminal), Is.True);
        }

        [Test]
        public void Close_CompletesWithoutReachingZero()
        {
            var drain = new SubtreeDrain();
            drain.Register(new object(), active: false, terminal: false);
            drain.Seal();
            Assert.That(IsDone(drain.WhenNoLoading), Is.False);
            drain.Close();
            Assert.That(drain.IsClosed, Is.True);
            Assert.That(IsDone(drain.WhenNoLoading), Is.True);
            Assert.That(IsDone(drain.WhenAllTerminal), Is.True);
            Assert.That(drain.Live, Is.EqualTo(1), "close does not pretend the members ended");
        }
    }
}
