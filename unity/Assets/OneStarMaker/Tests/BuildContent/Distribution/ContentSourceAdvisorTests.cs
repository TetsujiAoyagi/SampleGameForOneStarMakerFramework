#nullable enable

using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using F = OneStarMaker.Tests.BuildContent.Distribution.ContentCacheFixture;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>入れた revision の source の助言（HANDOFF S4-3c-4 の AC7）: 検証と manifest の読みを同じ lease の 1 回の全 hash で行う。</summary>
    public sealed class ContentSourceAdvisorTests
    {
        private F _f = null!;

        [SetUp] public void SetUp() => _f = new F();

        [TearDown]
        public void TearDown()
        {
            ContentDeliveryFiles.VerifyTreeObserved = null;
            _f.Dispose();
        }

        [Test]
        public async Task Inspect_HashesEachRevisionOnce()
        {
            _f.Publish(F.Healthy, new string('p', 300));
            var acquired = await _f.AcquireAsync(F.Healthy);
            Assert.That(acquired.State, Is.EqualTo(ContentAcquisitionState.Acquired), acquired.Reason);
            var hashes = 0;
            ContentDeliveryFiles.VerifyTreeObserved = () => hashes++;

            var advice = ContentSourceAdvisor.InspectInstalled(acquired.Install!, _f.Root);

            Assert.That(advice.Status, Is.EqualTo(ContentSourceStatus.Complete));
            Assert.That(hashes, Is.EqualTo(1), "installed の revision 1 つあたり全 hash は 1 回");
        }
    }
}
