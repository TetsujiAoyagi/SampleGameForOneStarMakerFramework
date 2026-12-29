#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetManagement.Internal;

namespace OneStarMaker.Tests.AssetManagement
{
    /// <summary>
    /// 幅の測定用の gate の規則。どの test も、終わりに permit が元の数へ戻る事まで見る。
    /// 退行時の障害: 同じ Scene の二重ロード、close の死鎖、取消の後に誰も進めない identity。
    /// </summary>
    public sealed class MeasuredSceneLoadGateTests
    {
        [Test]
        public async Task DifferentIdentities_PassUpToTheWidth_AndTheNextOneWaits()
        {
            var gate = new MeasuredSceneLoadGate(2);
            await Now(gate.EnterLoadAsync("A", default));
            await Now(gate.EnterLoadAsync("B", default));
            var third = gate.EnterLoadAsync("C", default).AsTask();
            Assert.That(third.IsCompleted, Is.False);

            gate.ExitLoad("A");
            await Ends(third);

            gate.ExitLoad("B");
            gate.ExitLoad("C");
            Assert.That(gate.AvailablePermits, Is.EqualTo(2));
        }

        [Test]
        public async Task WidthOne_PassesOneAtATime()
        {
            var gate = new MeasuredSceneLoadGate(1);
            await Now(gate.EnterLoadAsync("A", default));
            var second = gate.EnterLoadAsync("B", default).AsTask();
            Assert.That(second.IsCompleted, Is.False);

            gate.ExitLoad("A");
            await Ends(second);

            gate.ExitLoad("B");
            Assert.That(gate.AvailablePermits, Is.EqualTo(1));
        }

        [Test]
        public async Task SecondLoadOfTheSameIdentity_WaitsWithoutAPermit()
        {
            var gate = new MeasuredSceneLoadGate(2);
            await Now(gate.EnterLoadAsync("A", default));
            var again = gate.EnterLoadAsync("A", default).AsTask();
            Assert.That(again.IsCompleted, Is.False);
            Assert.That(gate.AvailablePermits, Is.EqualTo(1), "順番を待つ load が permit を持っている");

            await Now(gate.EnterLoadAsync("B", default));

            gate.ExitLoad("A");
            await Ends(again);
            gate.ExitLoad("A");
            gate.ExitLoad("B");
            Assert.That(gate.AvailablePermits, Is.EqualTo(2));
        }

        [Test]
        public async Task ThirdLoadOfTheSameIdentity_WaitsForTheSecond()
        {
            var gate = new MeasuredSceneLoadGate(2);
            await Now(gate.EnterLoadAsync("A", default));
            var second = gate.EnterLoadAsync("A", default).AsTask();
            gate.ExitLoad("A");
            await Ends(second);

            var third = gate.EnterLoadAsync("A", default).AsTask();
            Assert.That(third.IsCompleted, Is.False, "2 本目が持つ間に、3 本目が別の順番で進んだ");

            gate.ExitLoad("A");
            await Ends(third);
            gate.ExitLoad("A");
            Assert.That(gate.AvailablePermits, Is.EqualTo(2));
        }

        [Test]
        public async Task CancelWhileWaitingForAPermit_ReturnsTheIdentityTurn()
        {
            var gate = new MeasuredSceneLoadGate(2);
            using var cancellation = new CancellationTokenSource();
            await Now(gate.EnterLoadAsync("A", default));
            await Now(gate.EnterLoadAsync("B", default));
            var canceled = gate.EnterLoadAsync("C", cancellation.Token).AsTask();
            Assert.That(canceled.IsCompleted, Is.False);

            cancellation.Cancel();
            await Cancels(canceled);
            gate.ExitLoad("A");
            await Ends(gate.EnterLoadAsync("C", default).AsTask());

            gate.ExitLoad("B");
            gate.ExitLoad("C");
            Assert.That(gate.AvailablePermits, Is.EqualTo(2));
        }

        [Test]
        public async Task CancelWhileWaitingForTheIdentity_LeavesNothingBehind()
        {
            var gate = new MeasuredSceneLoadGate(2);
            using var cancellation = new CancellationTokenSource();
            await Now(gate.EnterLoadAsync("A", default));
            var canceled = gate.EnterLoadAsync("A", cancellation.Token).AsTask();
            Assert.That(canceled.IsCompleted, Is.False);

            cancellation.Cancel();
            await Cancels(canceled);
            Assert.That(gate.AvailablePermits, Is.EqualTo(1));

            gate.ExitLoad("A");
            await Now(gate.EnterLoadAsync("A", default));
            gate.ExitLoad("A");
            Assert.That(gate.AvailablePermits, Is.EqualTo(2));
        }

        [Test]
        public async Task CancelHalfwayThroughTheExclusiveEntry_ReturnsWhatWasTaken()
        {
            var gate = new MeasuredSceneLoadGate(2);
            using var cancellation = new CancellationTokenSource();
            await Now(gate.EnterLoadAsync("A", default));
            var canceled = gate.EnterExclusiveAsync(cancellation.Token).AsTask();
            Assert.That(canceled.IsCompleted, Is.False);
            Assert.That(gate.AvailablePermits, Is.Zero, "1 つ目の permit を取って 2 つ目を待つ所まで進んでいない");

            cancellation.Cancel();
            await Cancels(canceled);
            Assert.That(gate.AvailablePermits, Is.EqualTo(1));

            gate.ExitLoad("A");
            await Now(gate.EnterExclusiveAsync());
            gate.ExitExclusive();
            Assert.That(gate.AvailablePermits, Is.EqualTo(2));
        }

        [Test]
        public async Task TwoExclusiveEntries_BothFinish_WhenTheLoadsEndOneByOne()
        {
            var gate = new MeasuredSceneLoadGate(2);
            await Now(gate.EnterLoadAsync("A", default));
            await Now(gate.EnterLoadAsync("B", default));
            var first = gate.EnterExclusiveAsync().AsTask();
            var second = gate.EnterExclusiveAsync().AsTask();

            gate.ExitLoad("A");
            Assert.That(first.IsCompleted, Is.False, "1 本がロード中のまま排他に入った");
            gate.ExitLoad("B");
            await Ends(first);
            Assert.That(second.IsCompleted, Is.False);
            Assert.That(gate.AvailablePermits, Is.Zero);

            gate.ExitExclusive();
            await Ends(second);
            gate.ExitExclusive();
            Assert.That(gate.AvailablePermits, Is.EqualTo(2));
        }

        [TestCase(0)]
        [TestCase(3)]
        public void OtherWidths_AreRejected(int width)
            => Assert.Throws<ArgumentOutOfRangeException>(() => new MeasuredSceneLoadGate(width));

        // 空いている時は同期に入れる（今の gate と同じ）。
        private static async Task Now(UniTask entry)
        {
            Assert.That(entry.Status, Is.EqualTo(UniTaskStatus.Succeeded), "空いているのに待った");
            await entry;
        }

        internal static async Task Ends(Task task)
        {
            await WaitForCompletion(task);
            await task;
        }

        internal static async Task WaitForCompletion(Task task)
        {
            if (task.IsCompleted) return;

            // SemaphoreSlim の継続が届くまで待つ。失敗時の上限は Editor の tick 数に依存させない。
            var timedOut = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var timer = new Timer(_ => timedOut.TrySetResult(true), null, TimeSpan.FromSeconds(5), Timeout.InfiniteTimeSpan);
            var completed = await Task.WhenAny(task, timedOut.Task);
            Assert.That(completed, Is.SameAs(task), "待ちが終わらない");
        }

        internal static async Task Cancels(Task task)
        {
            try { await Ends(task); }
            catch (OperationCanceledException) { return; }
            Assert.Fail("取消で終わらなかった");
        }
    }
}
