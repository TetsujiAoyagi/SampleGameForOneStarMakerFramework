#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetBuildIntegration;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.Build.Units
{
    /// <summary>単位の列の登録（fake の native）。検証・予約・登録・照合・巻き戻しと、key の解決の答え。</summary>
    public sealed class ContentUnitSessionTests
    {
        [Test]
        public Task UnitSession_ResolvesKeysByTheIndexAndNamesTheMissingUnit() => UnitRegistrationFixture.WithAsync(async f =>
        {
            var partial = f.Register("common", "boot");
            LayerResolution bootInPartial;
            try
            {
                Assert.That(partial.TryFindEntry("Boot", BuildContentKind.Scene, "Full", out _), Is.True);
                bootInPartial = partial.ResolveEntry("Boot", BuildContentKind.Scene, "Full");
                var missing = partial.ResolveEntry("TexU1", BuildContentKind.Object, "Full");
                Assert.That(missing.Entry, Is.Null);
                Assert.That(missing.UnregisteredUnit, Is.EqualTo("u1"));
                var error = Assert.ThrowsAsync<ContentDirectoryException>(async () => await partial.LoadAssetAsync<Texture2D>("TexU1", "Full", default));
                Assert.That(error!.Code, Is.EqualTo(ContentDirectoryFailureCode.EntryMissing));
                StringAssert.Contains("unit u1", error.Message);
                Assert.That(partial.ResolveEntry("Nowhere", BuildContentKind.Object, "Full").UnregisteredUnit, Is.Null);
            }
            finally { await partial.CloseAsync(); }

            var full = f.Register("common", "boot", "group", "u1");
            try
            {
                Assert.That(full.TryFindEntry("TexU1", BuildContentKind.Object, "Full", out var tex), Is.True);
                Assert.That(tex!.LogicalKey, Is.EqualTo("TexU1"));
                Assert.That(full.ResolveEntry("TexU1", BuildContentKind.Object, "Whitebox").Entry, Is.SameAs(tex), "表現の fallback は単位の中");
                Assert.That(full.ResolveEntry("Boot", BuildContentKind.Scene, "Full").Entry, Is.SameAs(bootInPartial.Entry),
                    "boot の key の答えは登録した単位の集合に依らない");
                Assert.That(full.ResolveEntry("SceneU2", BuildContentKind.Scene, "Full").UnregisteredUnit, Is.EqualTo("u2"));
            }
            finally { await full.CloseAsync(); }
            Assert.That(f.Log, Is.EqualTo(new[]
            {
                "common register", "boot register", "boot unregister", "common unregister",
                "common register", "boot register", "group register", "u1 register",
                "u1 unregister", "group unregister", "boot unregister", "common unregister"
            }), "登録は親 → 子、解除は逆順");
            Assert.That(f.NoReservation(), Is.True);
        });

        [Test]
        public Task UnitSession_IdentityAndCacheKeysComeFromTheRevisionAndIndex() => UnitRegistrationFixture.WithAsync(async f =>
        {
            var session = f.Register("common", "boot", "group", "u1");
            try
            {
                Assert.That(session.BuildIdentity, Is.EqualTo(UnitRegistrationFixture.Revision));
                Assert.That(session.Declaration!.Name, Is.EqualTo("purpose"));
                Assert.That(session.VerifiedRevision, Is.Null, "要求時解決は単位の session に route を作らない");
                Assert.That(session.VerifiedUnits!.IndexSha256, Is.EqualTo(f.IndexSha));
                Assert.That(session.VerifiedUnits.UnitNames, Is.EqualTo(new[] { "common", "boot", "group", "u1" }));
                Assert.That(session.OverlayLayer, Is.Null, "bootstrap の層を上書きと扱わない");
                Assert.That(session.CachePrefix, Is.EqualTo(ContentDirectoryIndex.UnitsPrefix(UnitRegistrationFixture.Revision, f.IndexSha, UnitRegistrationFixture.Target)));
                Assert.That(new ContentDirectoryAssetBackend(session).GetObjectKey("TexU1", "Full"), Is.Not.EqualTo(new ContentDirectoryAssetBackend(session).GetObjectKey("ProbeState", "Full")));
            }
            finally { await session.CloseAsync(); }
        });

        [Test]
        public Task UnitDirectories_CannotBeRegisteredThroughTheOtherEntryPoints() => UnitRegistrationFixture.WithAsync(async f =>
        {
            var unit = f.Verify("common").Units.Single();
            var native = f.Natives["common"];
            var viaVerified = Assert.Throws<ContentDirectoryException>(() => ContentDirectorySession.RegisterVerified(unit, native));
            Assert.That(viaVerified!.Code, Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration));
            var viaPath = Assert.Throws<ContentDirectoryException>(() =>
                ContentDirectorySession.Register(unit.ContentPath, unit.Identity, unit.Target, native));
            Assert.That(viaPath!.Code, Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration));
            await OverlayRegistrationFixture.WithAsync(async o =>
            {
                o.Arrange(Array.Empty<BuildContentEntry>(), Array.Empty<BuildContentEntry>());
                var viaOverlay = Assert.Throws<ContentDirectoryException>(() => ContentDirectorySession.RegisterVerifiedWithOverlay(
                    o.Verified, o.BaseNative, unit.ContentPath, unit.Identity, native));
                Assert.That(viaOverlay!.Code, Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration));
                Assert.That(o.Log, Is.Empty);
                await Task.CompletedTask;
            });
            var withOverlay = Assert.Throws<ContentDirectoryException>(() =>
                ContentDirectorySession.RegisterVerifiedUnits(f.Verify("common"), name => f.Natives[name], f.Root));
            Assert.That(withOverlay!.Code, Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration), "単位の列に上書きを重ねない");
            Assert.That(f.Log, Is.Empty, "native の登録の前に拒む");
            Assert.That(f.NoReservation(), Is.True);
        });

        [Test]
        public Task OrdinaryInstalledRevision_StillRegisters() => OverlayRegistrationFixture.WithAsync(async o =>
        {
            Assert.That(ContentRevisionIndex.IsUnitIdentity(o.Verified.Identity), Is.False);
            o.BaseNative.Root = o.Root(OverlayRegistrationFixture.Revision, Array.Empty<BuildContentEntry>());
            var session = ContentDirectorySession.RegisterVerified(o.Verified, o.BaseNative);
            Assert.That(session.BuildIdentity, Is.EqualTo(OverlayRegistrationFixture.Revision));
            Assert.That(session.OverlayLayer, Is.Null);
            Assert.That(session.VerifiedUnits, Is.Null);
            Assert.That(session.CachePrefix, Is.EqualTo(ContentDirectoryIndex.CachePrefix(o.Verified.ContentPath, o.Verified.Identity, o.Verified.Target)));
            await session.CloseAsync();
        });

        [Test]
        public Task InstalledUnitReceipts_KeepTheReceiptFields() => UnitRegistrationFixture.WithAsync(f =>
        {
            var json = File.ReadAllText(Path.Combine(f.UnitRoot("u1"), "receipt.json"));
            var fields = System.Text.RegularExpressions.Regex.Matches(json, @"""(\w+)""\s*:").Cast<System.Text.RegularExpressions.Match>()
                .Select(x => x.Groups[1].Value).OrderBy(x => x, StringComparer.Ordinal);
            Assert.That(fields, Is.EqualTo(new[] { "contentSet", "installedUtc", "manifestSha256", "revision", "target", "version" }),
                "単位の install の receipt は今の欄のまま");
            return Task.CompletedTask;
        });

        [Test]
        public Task MismatchedIndexCopyOrReceipt_IsRejectedBeforeNativeRegistration() => UnitRegistrationFixture.WithAsync(f =>
        {
            Assert.Throws<ContentDeliveryException>(() => InstalledRevisionUnits.Verify(f.Store, UnitRegistrationFixture.Set, UnitRegistrationFixture.Revision,
                new string('0', 64), new[] { "common" }, UnitRegistrationFixture.Target), "索引の写しの digest が pin と違う");
            var unknown = Assert.Throws<ContentDeliveryException>(() => f.Verify("common", "nowhere"));
            StringAssert.Contains("nowhere", unknown!.Message);

            var receipt = Path.Combine(f.UnitRoot("boot"), "receipt.json");
            var original = File.ReadAllText(receipt);
            var verified = f.Verify("common", "boot");
            // 予約の前の検証の後に receipt が書き換わった（別の publish の同じ名前の単位が入った）。予約の中の再検証が拒む。
            File.WriteAllText(receipt, original.Replace(verified.Units[1].ManifestSha256, new string('1', 64)));
            var error = Assert.Throws<ContentDirectoryException>(() => ContentDirectorySession.RegisterVerifiedUnits(verified, name => f.Natives[name]));
            Assert.That(error!.InnerException, Is.InstanceOf<ContentDeliveryException>());
            StringAssert.Contains("boot", error.InnerException!.Message);
            Assert.Throws<ContentDeliveryException>(() => f.Verify("common", "boot"), "索引と manifest の digest が違う単位");
            Assert.That(f.Log, Is.Empty);
            Assert.That(f.NoReservation(), Is.True);
            File.WriteAllText(receipt, original);
            return Task.CompletedTask;
        });

        // S4-3c-2 の AC6: 修理で取り直した単位も、登録の予約の中の再検証を通る。検証の後に content の bytes が 1 byte 変われば、
        // 予約の中の再検証が拒み、native の登録は始まらない（取得の Repaired を再検証の代わりにしない）。
        [Test]
        public Task RepairedUnitChangedBeforeRegistration_IsRejectedBeforeNativeRegistration() => UnitRegistrationFixture.WithAsync(async f =>
        {
            var file = Directory.GetFiles(Path.Combine(f.UnitRoot("boot"), "content"), "*", SearchOption.AllDirectories)
                .OrderBy(x => x, StringComparer.Ordinal).First();
            FlipByte(file);
            var repaired = await ContentUnitAcquisition.AcquireAsync(new ContentUnitAcquisitionRequest(UnitRegistrationFixture.Set, UnitRegistrationFixture.Target, 2, UnitRegistrationFixture.Revision, f.IndexSha, new[] { "boot" }, 1024 * 1024),
                new LocalContentArtifactSource(f.Origin),
                new[] { new ContentAcquisitionOrigin(ContentOrigins.Directory("o", f.Origin), ContentOriginTrust.AcceptDeclared) },
                f.Store, System.Threading.CancellationToken.None);
            Assert.That(repaired.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), repaired.Reason);
            Assert.That(repaired.Units.Single(x => x.Unit == "boot").Result.Repaired, Is.True);

            var verified = f.Verify("common", "boot");
            FlipByte(file);
            var error = Assert.Throws<ContentDirectoryException>(() => ContentDirectorySession.RegisterVerifiedUnits(verified, name => f.Natives[name]));
            Assert.That(error!.InnerException, Is.InstanceOf<ContentDeliveryException>());
            StringAssert.Contains("boot", error.InnerException!.Message);
            Assert.That(f.Log, Is.Empty);
            Assert.That(f.NoReservation(), Is.True);
        });

        private static void FlipByte(string path)
        {
            var bytes = File.ReadAllBytes(path);
            bytes[0] ^= 0x5a;
            File.WriteAllBytes(path, bytes);
        }

        [Test]
        public Task MissingAncestor_IsRejectedBeforeAndInsideTheReservation() => UnitRegistrationFixture.WithAsync(f =>
        {
            var error = Assert.Throws<ContentDeliveryException>(() => f.Verify("common", "boot", "u1"));
            StringAssert.Contains("group", error!.Message);
            var complete = f.Verify("common", "boot", "group", "u1");
            var withoutGroup = new VerifiedRevisionUnits(complete.CacheRoot, complete.IndexPath, complete.Index,
                new[] { "common", "boot", "u1" }, complete.Units.Where((_, i) => i != 2).ToArray());
            var inside = Assert.Throws<ContentDirectoryException>(() => ContentDirectorySession.RegisterVerifiedUnits(withoutGroup, name => f.Natives[name]));
            StringAssert.Contains("group", inside!.InnerException!.Message);
            Assert.That(f.Log, Is.Empty);
            Assert.That(f.NoReservation(), Is.True);
            return Task.CompletedTask;
        });

        [Test]
        public Task EvictedAncestorAfterVerification_FailsTheRegistration_AndReacquiringFixesIt() => UnitRegistrationFixture.WithAsync(async f =>
        {
            var verified = f.Verify("common", "boot", "group", "u1");
            // 取得の後、登録の前に別の操作が group を消す（他の単位は古くないので group だけを追い出す）。
            var receiptPath = Path.Combine(f.UnitRoot("group"), "receipt.json");
            var receipt = JsonUtility.FromJson<ContentInstallReceipt>(File.ReadAllText(receiptPath));
            receipt.installedUtc = new DateTime(1999, 1, 1, 0, 0, 0, DateTimeKind.Utc).ToString("O");
            File.WriteAllText(receiptPath, JsonUtility.ToJson(receipt, true));
            var managed = new[] { "installed", "indexes" }.Sum(x => Directory.GetFiles(Path.Combine(f.CacheRoot, x), "*", SearchOption.AllDirectories)
                .Sum(p => new FileInfo(p).Length));
            f.Store.Evict(managed - 1);
            Assert.That(Directory.Exists(f.UnitRoot("group")), Is.False);

            var error = Assert.Throws<ContentDirectoryException>(() => ContentDirectorySession.RegisterVerifiedUnits(verified, name => f.Natives[name]));
            StringAssert.Contains("group", error!.InnerException!.Message, "予約の中の再検証が欠けた単位を理由にする");
            Assert.That(f.Log, Is.Empty);
            Assert.That(f.NoReservation(), Is.True);

            var again = await ContentUnitAcquisition.AcquireAsync(new ContentUnitAcquisitionRequest(UnitRegistrationFixture.Set, UnitRegistrationFixture.Target, 2, UnitRegistrationFixture.Revision, f.IndexSha, new[] { "u1" }, 1024 * 1024),
                new LocalContentArtifactSource(Path.Combine(f.Root, "origin")),
                new[] { new ContentAcquisitionOrigin(ContentOrigins.Directory("o", Path.Combine(f.Root, "origin")), ContentOriginTrust.AcceptDeclared) },
                f.Store, System.Threading.CancellationToken.None);
            Assert.That(again.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), again.Reason);
            var session = f.Register("common", "boot", "group", "u1");
            await session.CloseAsync();
        });

        [Test]
        public Task NativeFailureOnTheThirdUnit_RollsBackInReverse() => UnitRegistrationFixture.WithAsync(f =>
        {
            f.Natives["group"].InvalidHandle = true;
            var error = Assert.Throws<ContentDirectoryException>(() => f.Register("common", "boot", "group", "u1"));
            Assert.That(error!.Code, Is.EqualTo(ContentDirectoryFailureCode.RegistrationFailed));
            Assert.That(f.Log, Is.EqualTo(new[] { "common register", "boot register", "group register", "boot unregister", "common unregister" }),
                "有効な handle を得た層だけを逆順に解除する");
            Assert.That(f.NoReservation(), Is.True);
            return Task.CompletedTask;
        });

        [TestCase("Identity")]
        [TestCase("EntriesDifferFromTheIndex")]
        [TestCase("SameNativeId")]
        [TestCase("Declaration")]
        public Task RootChecksAfterNativeRegistration_RollBackEverything(string variant) => UnitRegistrationFixture.WithAsync(f =>
        {
            var u1 = UnitRegistrationFixture.Tree.Single(x => x.Name == "u1").Roots;
            var expected = ContentDirectoryFailureCode.InvalidRoot;
            switch (variant)
            {
                case "Identity":
                    f.Natives["u1"].Root = f.NewRoot(UnitRegistrationFixture.Identity("u2"), u1.Select(x => UnitRegistrationFixture.Entry(x.Key, x.Kind, x.Guid)).ToArray());
                    expected = ContentDirectoryFailureCode.IdentityMismatch;
                    break;
                case "EntriesDifferFromTheIndex":
                    f.Natives["u1"].Root = f.NewRoot(UnitRegistrationFixture.Identity("u1"), new[] { UnitRegistrationFixture.Entry(u1[0].Key, u1[0].Kind, u1[0].Guid) });
                    break;
                case "SameNativeId":
                    // u1 の TexU1 と同じ loadable の id を持つ entry を group の root に置く（key は group の GroupData のまま）。
                    f.Natives["group"].Root = f.NewRoot(UnitRegistrationFixture.Identity("group"),
                        new[] { UnitRegistrationFixture.Entry("GroupData", BuildContentKind.Object, u1[1].Guid) });
                    expected = ContentDirectoryFailureCode.EntryAmbiguous;
                    break;
                case "Declaration":
                    f.Natives["u1"].Root = f.NewRoot(UnitRegistrationFixture.Identity("u1"),
                        u1.Select(x => UnitRegistrationFixture.Entry(x.Key, x.Kind, x.Guid)).ToArray(), "other");
                    break;
            }

            var error = Assert.Throws<ContentDirectoryException>(() => f.Register("common", "boot", "group", "u1"));

            Assert.That(error!.Code, Is.EqualTo(expected), error.Message);
            Assert.That(f.Log.Count(x => x.EndsWith(" register")), Is.EqualTo(f.Log.Count(x => x.EndsWith(" unregister"))), "登録 0 件に戻る");
            Assert.That(f.Log.Where(x => x.EndsWith(" unregister")).Select(x => x.Split(' ')[0]),
                Is.EqualTo(f.Log.Where(x => x.EndsWith(" register")).Select(x => x.Split(' ')[0]).Reverse()), "逆順");
            Assert.That(f.NoReservation(), Is.True);
            return Task.CompletedTask;
        });

        [Test]
        public void LayersAndSession_AddUnitsOnlyThroughTheAppendMembers_AndRemoveNone()
        {
            // 作った後に層を足すのは単位の追加の口と、単位の列に最初の load の前に上書きを足す口だけ（13 章「単位に分けた revision の登録」の「単位の追加」）。層を外す口は作らない（外すのは終わりの解除だけ）。
            var expected = new Dictionary<Type, string[]>
            {
                [typeof(ContentDirectoryLayers)] = new[] { "AppendOverlay", "AppendUnits" },
                [typeof(ContentDirectorySession)] = new[] { "AppendOverlayInSection", "AppendUnitsInSection", "AttachUnitSupply" },
            };
            foreach (var pair in expected)
            {
                var members = pair.Key.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                    .Where(x => x.IsPublic || x.IsAssembly || x.IsFamilyOrAssembly)
                    .Select(x => x.Name).ToArray();
                Assert.That(members.Where(x => new[] { "Add", "Append", "Insert", "Register", "Attach" }.Any(x.StartsWith)).OrderBy(x => x),
                    Is.EqualTo(pair.Value.OrderBy(x => x)), pair.Key.Name);
                Assert.That(members.Where(x => new[] { "Remove", "Detach", "UnregisterLayer", "UnregisterUnit" }.Any(x.StartsWith)), Is.Empty, pair.Key.Name);
            }
            var ledger = typeof(ContentDirectoryLayers).GetField("_ledger", BindingFlags.Instance | BindingFlags.NonPublic)!;
            Assert.That(ledger.IsInitOnly, Is.True);
        }

        [Test]
        public Task SecondSessionInstall_IsStillRejected() => UnitRegistrationFixture.WithAsync(async f =>
        {
            var assets = new AssetManagement();
            var session = f.Register("common", "boot");
            assets.InstallContentDirectory(session);
            Assert.Throws<InvalidOperationException>(() => assets.InstallContentDirectory(session));
            await assets.CloseContentDirectoryAsync();
        });
    }
}
