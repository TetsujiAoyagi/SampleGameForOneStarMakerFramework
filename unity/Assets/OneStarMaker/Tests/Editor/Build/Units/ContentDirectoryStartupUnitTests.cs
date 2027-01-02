#nullable enable

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.BuildContent;
using F = OneStarMaker.Tests.Editor.Build.Units.UnitRegistrationFixture;
using O = OneStarMaker.Tests.Editor.Build.Units.ContentUnitOverlayStartupTests;

namespace OneStarMaker.Tests.Editor.Build.Units
{
    /// <summary>
    /// 単位の base に上書きを重ねる起動で、<see cref="ContentDirectoryStartup"/> が残りの単位を待つ間から session を持つ事。
    /// 供給を保留した所で持ち主を直接見る。native は fake、AssetManagement と供給は実物。
    /// </summary>
    public sealed class ContentDirectoryStartupUnitTests
    {
        [TearDown]
        public void DestroyObjects() => new O().DestroyObjects();

        [Test]
        public Task Register_UnitOverlay_OwnsTheSessionWhileWaiting() => F.WithAsync(async f =>
        {
            O.Overlay(f);
            var assets = new AssetManagement();
            var settings = O.Settings(f, "common,boot,group,u1");
            var startup = new ContentDirectoryStartup(new ContentDirectoryStartupConfiguration(settings.CacheRoot, settings.Revision,
                settings.Representation, string.Empty, _ => null, units: settings));
            ContentUnitSupply? supply = null;
            ContentUnitSupplyHold? hold = null;

            var register = startup.RegisterAsync(assets, name => f.Natives[name],
                (s, o, st, d, b) => { supply = O.Supply(s, o, st, d, b); hold = supply.InstallHoldForTest(); return supply; },
                CancellationToken.None).AsTask();
            Exception? thrown = null;
            try
            {
                await hold!.Reached;
                Assert.That(register.IsCompleted, Is.False);
                var session = startup.Session;
                Assert.That(session, Is.Not.Null, "残りの単位を待つ間に、持ち主が session を持っていない");
                Assert.That(startup.HasUnitSession, Is.True);

                startup.CompletePlayStop(assets);

                Assert.That(session!.IsClosed, Is.True);
                Assert.That(startup.Session, Is.Null);
            }
            finally
            {
                // 持ち主が session を持たない誤りの時も、登録と供給の worker を後の test に残さない。
                assets.CompleteContentDirectoryPlayStop();
                try { await register; }
                catch (Exception exception) { thrown = exception; }
                hold!.Release();
                await supply!.WhenWorkerDoneAsync();
            }

            Assert.That(thrown, Is.Not.Null, "止めた起動の登録が成功で終わった");
            Assert.That(startup.Session, Is.Null);
            Assert.That(f.Log, Has.None.EqualTo("overlay register"), "上書きの層を足さない");
            Assert.That(f.Log.Count(x => x.EndsWith(" register")), Is.EqualTo(f.Log.Count(x => x.EndsWith(" unregister"))), "全ての層を解除した");
            Assert.That(f.NoReservation(), Is.True);
            Assert.That(ContentDirectoryLayers.HasPendingRollback, Is.False);
        });
    }
}
