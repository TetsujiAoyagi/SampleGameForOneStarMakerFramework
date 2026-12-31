#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>候補の選択（AC3）。一時 cache root へ実物の installer で install し、receipt・manifest・content の実 file で確かめる。</summary>
    public sealed class PlayEntryCandidatesTests
    {
        private string _root = "";
        private string _cache = "";

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "osm-pe", Guid.NewGuid().ToString("N").Substring(0, 12));
            _cache = Path.Combine(_root, "cache");
            Directory.CreateDirectory(_root);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private PlayEntryCandidateSelection Select(string? target = null) =>
            PlayEntryCandidates.Select(_cache, SampleGameBuildPurposes.SpringFull, target ?? VerifyPlayLauncher.Target, SampleGameBuildPurposes.FirstSceneOf);

        [Test]
        public void MissingCache_HasNoCandidate_AndDoesNotCreateTheRoot()
        {
            var selection = Select();
            Assert.That(selection.Candidate, Is.Null);
            Assert.That(selection.Failure, Is.Empty);
            Assert.That(Directory.Exists(_cache), Is.False);
        }

        [Test]
        public async Task ValidRevision_IsSelected_WithTheDirectoryPlayValues()
        {
            var installed = await InstallAsync("rev-a", "spring-full", "Full", "Full");
            var selection = Select();
            Assert.That(selection.Candidate, Is.Not.Null, selection.Failure);
            Assert.That(selection.Candidate!.Revision, Is.EqualTo("rev-a"));
            Assert.That(selection.Candidate.HasMultiple, Is.False);
            var values = selection.Candidate.PlacedEnvironment.ToDictionary(x => x.Key, x => x.Value);
            Assert.That(values["SAMPLEGAME_CONTENT__RUNTIMEMODE"], Is.EqualTo("directory"));
            Assert.That(values["SAMPLEGAME_CONTENT__INSTALLEDREVISIONPATH"], Is.EqualTo(installed.RevisionRoot));
            Assert.That(values["SAMPLEGAME_CONTENT__MANIFESTSHA256"], Is.EqualTo(installed.ManifestSha256));
            Assert.That(values["SAMPLEGAME_CONTENT__BUILDIDENTITY"], Is.EqualTo("rev-a"));
            Assert.That(values["SAMPLEGAME_CONTENT__REPRESENTATION"], Is.EqualTo("Full"));
            Assert.That(values["SAMPLEGAME_CONTENT__FIRSTSCENE"], Is.EqualTo("Title"));
            Assert.That(values["SAMPLEGAME_WORLD__CELLCOMPANIONSET"], Is.EqualTo("Full"));
        }

        [Test]
        public async Task ValidRevision_CarriesTheValidatedInstallResult()
        {
            var installed = await InstallAsync("rev-a", "spring-full", "Full", "Full");
            var install = Select().Candidate!.Install;
            Assert.That(install, Is.Not.Null, "上書きの計画の base として、検証した install の結果を捨てない");
            Assert.That(install!.RevisionRoot, Is.EqualTo(installed.RevisionRoot));
            Assert.That(install.ManifestSha256, Is.EqualTo(installed.ManifestSha256));
            Assert.That(install.Revision, Is.EqualTo("rev-a"));
        }

        [Test]
        public async Task DifferentDeclarationRecordedInTheManifest_IsNotACandidate()
        {
            await InstallAsync("rev-a", "spring-planner-whitebox", "Whitebox", "Planner");
            var selection = Select();
            Assert.That(selection.Candidate, Is.Null);
            StringAssert.Contains("spring-planner-whitebox", selection.Failure);
        }

        [Test]
        public async Task OtherTarget_IsNotACandidate()
        {
            await InstallAsync("rev-a", "spring-full", "Full", "Full");
            var selection = Select("Android-Player");
            Assert.That(selection.Candidate, Is.Null);
            Assert.That(selection.Failure, Is.Empty);
        }

        [Test]
        public async Task CorruptedContent_FailsValidation_WithTheReason()
        {
            var installed = await InstallAsync("rev-a", "spring-full", "Full", "Full");
            File.WriteAllText(Path.Combine(installed.RevisionRoot, "content", "payload.bin"), "tampered bytes");
            var selection = Select();
            Assert.That(selection.Candidate, Is.Null);
            StringAssert.Contains("rev-a", selection.Failure);
        }

        [Test]
        public async Task CorruptReceipt_IsReported_NotSelected()
        {
            var installed = await InstallAsync("rev-a", "spring-full", "Full", "Full");
            File.WriteAllText(Path.Combine(installed.RevisionRoot, "receipt.json"), "{ not json");
            var selection = Select();
            Assert.That(selection.Candidate, Is.Null);
            StringAssert.Contains("receipt", selection.Failure);
        }

        [Test]
        public async Task SeveralRevisions_TheLatestInstallIsSelected()
        {
            var older = await InstallAsync("rev-older", "spring-full", "Full", "Full");
            var newer = await InstallAsync("rev-newer", "spring-full", "Full", "Full");
            SetInstalledUtc(older.RevisionRoot, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            SetInstalledUtc(newer.RevisionRoot, new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));
            var selection = Select();
            Assert.That(selection.Candidate!.Revision, Is.EqualTo("rev-newer"));
            Assert.That(selection.Candidate.HasMultiple, Is.True);
        }

        [Test]
        public async Task NewestFailsValidation_OlderIsUsed_AndTheSkipIsNamed()
        {
            var older = await InstallAsync("rev-older", "spring-full", "Full", "Full");
            var newer = await InstallAsync("rev-newer", "spring-full", "Full", "Full");
            SetInstalledUtc(older.RevisionRoot, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            SetInstalledUtc(newer.RevisionRoot, new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));
            File.WriteAllText(Path.Combine(newer.RevisionRoot, "content", "payload.bin"), "tampered bytes");
            var selection = Select();
            Assert.That(selection.Candidate!.Revision, Is.EqualTo("rev-older"));
            Assert.That(selection.Warnings.Single(), Does.Contain("rev-newer"), "黙って別の revision へ切り替えない");
        }

        // ─── 別名の共有ビルド: 探すのは供給、起動値は利用目的 ───

        // 供給 spring-full-whitebox（主値 Full・companion Full）と利用目的 spring-planner-whitebox（Whitebox・Planner）は、2 つの値が両方違う。
        private async Task<System.Collections.Generic.Dictionary<string, string>> AliasedLaunchAsync()
        {
            await InstallInto(_root, _cache, "rev-shared", "spring-full-whitebox", "Full", "Full", "spring-full-whitebox");
            var selection = PlayEntryCandidates.Select(_cache, SampleGameBuildPurposes.SpringFullWhitebox, VerifyPlayLauncher.Target,
                SampleGameBuildPurposes.FirstSceneOf, runPurpose: SampleGameBuildPurposes.SpringPlannerWhitebox);
            Assert.That(selection.Candidate, Is.Not.Null, selection.Failure);
            Assert.That(selection.Candidate!.Revision, Is.EqualTo("rev-shared"));
            return selection.Candidate.PlacedEnvironment.ToDictionary(x => x.Key, x => x.Value);
        }

        [Test]
        public async Task AliasedBase_PlacesRepresentationOfRunPurpose() =>
            Assert.That((await AliasedLaunchAsync())["SAMPLEGAME_CONTENT__REPRESENTATION"], Is.EqualTo("Whitebox"));

        [Test]
        public async Task AliasedBase_PlacesRuntimeDefaultsOfRunPurpose() =>
            Assert.That((await AliasedLaunchAsync())["SAMPLEGAME_WORLD__CELLCOMPANIONSET"], Is.EqualTo("Planner"));

        [Test]
        public async Task AliasedBase_StillRejectsASharedBuildWhoseDeclarationChanged()
        {
            await InstallInto(_root, _cache, "rev-shared", "spring-full-whitebox", "Full", "Planner", "spring-full-whitebox");
            var selection = PlayEntryCandidates.Select(_cache, SampleGameBuildPurposes.SpringFullWhitebox, VerifyPlayLauncher.Target,
                SampleGameBuildPurposes.FirstSceneOf, runPurpose: SampleGameBuildPurposes.SpringPlannerWhitebox);
            Assert.That(selection.Candidate, Is.Null, "manifest の宣言は供給の宣言と照合する");
            Assert.That(selection.Failure, Does.Contain("rev-shared"));
        }

        // ─── 遊べる Player の base（D6 の (2)）───

        private PlayerBaseResolution ResolveBase(string identity, string sha) =>
            PlayEntryCandidates.ResolvePlayerBase(_cache, SampleGameBuildPurposes.SpringFull, VerifyPlayLauncher.Target, identity, sha, @"D:\transport\" + identity);

        [Test]
        public void PlayerBase_WithoutAnyInstall_IsNotInstalled_WithTheInstallGuidance()
        {
            var resolution = ResolveBase("rev-a", "abc");
            Assert.That(resolution.Install, Is.Null);
            Assert.That(resolution.IsNotInstalled, Is.True);
            StringAssert.Contains(@"D:\transport\rev-a", resolution.Failure);
            Assert.That(Directory.Exists(_cache), Is.False);
        }

        [Test]
        public async Task PlayerBase_UsesTheInstallOfThePlayersRevisionAndDigest_EvenWhenANewerInstallExists()
        {
            var player = await InstallAsync("rev-player", "spring-full", "Full", "Full");
            var newer = await InstallAsync("rev-newer", "spring-full", "Full", "Full");
            SetInstalledUtc(player.RevisionRoot, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            SetInstalledUtc(newer.RevisionRoot, new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));
            var resolution = ResolveBase("rev-player", player.ManifestSha256);
            Assert.That(resolution.Install, Is.Not.Null, resolution.Failure);
            Assert.That(resolution.Install!.RevisionRoot, Is.EqualTo(player.RevisionRoot));
            Assert.That(resolution.Install.Revision, Is.EqualTo("rev-player"));
        }

        [Test]
        public async Task PlayerBase_OtherRevisionOrDigest_IsNotInstalled()
        {
            var installed = await InstallAsync("rev-a", "spring-full", "Full", "Full");
            Assert.That(ResolveBase("rev-b", installed.ManifestSha256).IsNotInstalled, Is.True, "別の revision へ縮退しない");
            var digestMismatch = ResolveBase("rev-a", new string('0', 64));
            Assert.That(digestMismatch.Install, Is.Null);
            Assert.That(digestMismatch.IsNotInstalled, Is.True);
            StringAssert.Contains("manifest digest", digestMismatch.Failure);
        }

        [Test]
        public async Task PlayerBase_DeclarationMismatchOrTamperedContent_IsInvalid()
        {
            var planner = await InstallAsync("rev-a", "spring-planner-whitebox", "Whitebox", "Planner");
            var mismatch = ResolveBase("rev-a", planner.ManifestSha256);
            Assert.That(mismatch.Install, Is.Null);
            Assert.That(mismatch.IsNotInstalled, Is.False);
            StringAssert.Contains("spring-planner-whitebox", mismatch.Failure);

            var full = await InstallAsync("rev-b", "spring-full", "Full", "Full");
            File.WriteAllText(Path.Combine(full.RevisionRoot, "content", "payload.bin"), "tampered bytes");
            var tampered = ResolveBase("rev-b", full.ManifestSha256);
            Assert.That(tampered.Install, Is.Null);
            Assert.That(tampered.IsNotInstalled, Is.False);
        }

        // ─── 選んだ base の記録（AC6） ───

        private static ContentBaseSelectionRead Selection(InstalledContent installed, DateTime selectedUtc, string? digest = null) =>
            new(new ContentBaseSelectionEntry
            {
                revision = installed.Revision, manifestSha256 = digest ?? installed.ManifestSha256, contentSet = "spring-full",
                target = VerifyPlayLauncher.Target, selectedUtc = selectedUtc.ToString("O"),
            }, string.Empty);

        private PlayEntryCandidateSelection Select(ContentBaseSelectionRead selection) =>
            PlayEntryCandidates.Select(_cache, SampleGameBuildPurposes.SpringFull, VerifyPlayLauncher.Target, SampleGameBuildPurposes.FirstSceneOf, selection);

        [Test]
        public async Task SelectedOlderRevision_ComesFirst_UntilANewerInstall()
        {
            var older = await InstallAsync("rev-older", "spring-full", "Full", "Full");
            var newer = await InstallAsync("rev-newer", "spring-full", "Full", "Full");
            SetInstalledUtc(older.RevisionRoot, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            SetInstalledUtc(newer.RevisionRoot, new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));
            var selection = Select(Selection(older, new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(selection.Candidate!.Revision, Is.EqualTo("rev-older"));
            Assert.That(selection.Warnings, Is.Empty);
            Assert.That(Select().Candidate!.Revision, Is.EqualTo("rev-newer"), "記録を渡さない時は今の並び");
        }

        [Test]
        public async Task InstallAfterTheSelection_ComesFirst()
        {
            // 製品の書く経路（実の時計）で記録を作り、その後に本物の installer で別の revision を install する。
            var selected = await InstallAsync("rev-selected", "spring-full", "Full", "Full");
            var record = Path.Combine(_root, "selection.json");
            ContentBaseSelection.Write(record, new ContentBaseSelectionEntry
            {
                cacheRoot = _cache, contentSet = "spring-full", target = VerifyPlayLauncher.Target, revision = selected.Revision,
                manifestSha256 = selected.ManifestSha256, selectedUtc = DateTime.UtcNow.ToString("O"),
            });
            await InstallAsync("rev-later", "spring-full", "Full", "Full");
            var read = ContentBaseSelection.Read(record, _cache, "spring-full", VerifyPlayLauncher.Target);
            Assert.That(Select(read).Candidate!.Revision, Is.EqualTo("rev-later"));
        }

        [Test]
        public async Task SelectionWithAnotherDigestOrMissingRevision_IsIgnoredWithAWarning()
        {
            var older = await InstallAsync("rev-older", "spring-full", "Full", "Full");
            var newer = await InstallAsync("rev-newer", "spring-full", "Full", "Full");
            SetInstalledUtc(older.RevisionRoot, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            SetInstalledUtc(newer.RevisionRoot, new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));
            var wrongDigest = Select(Selection(older, new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc), new string('f', 64)));
            Assert.That(wrongDigest.Candidate!.Revision, Is.EqualTo("rev-newer"));
            Assert.That(wrongDigest.Warnings, Has.Some.Contains("different digest"));
            Directory.Delete(older.RevisionRoot, true);
            var missing = Select(Selection(older, new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(missing.Candidate!.Revision, Is.EqualTo("rev-newer"));
            Assert.That(missing.Warnings, Has.Some.Contains("no longer installed"));
        }

        [Test]
        public async Task UnreadableSelectionRecord_DoesNotRejectPlay()
        {
            await InstallAsync("rev-a", "spring-full", "Full", "Full");
            var record = Path.Combine(_root, "selection.json");
            File.WriteAllText(record, "{ not json");
            var selection = Select(ContentBaseSelection.Read(record, _cache, "spring-full", VerifyPlayLauncher.Target));
            Assert.That(selection.Candidate!.Revision, Is.EqualTo("rev-a"));
            Assert.That(selection.Warnings, Has.Some.Contains("cannot be read"));
        }

        [Test]
        public async Task CacheLockHeldByAnInstall_IsReportedAsUnreadable()
        {
            await InstallAsync("rev-a", "spring-full", "Full", "Full");
            // 待ちの上限 0 で「待っても取れない」を即座に作る（候補の選択の中で作られる store にも process の口が効く）。
            using (NoWait())
            using (new ContentCacheStore(_cache).AcquireTransaction())
            {
                var selection = Select();
                Assert.That(selection.Candidate, Is.Null);
                StringAssert.Contains("cannot be read", selection.Failure);
            }
        }

        // ─── checkout の pin（S4-3d の AC4）。pin がある時は pin の組の install だけが候補 ───

        // cache の待ちの口を上限 0 にし、破棄で戻す（lock を握ったまま「読めない」を即座に作る）。
        private static IDisposable NoWait()
        {
            var previous = ContentCacheLock.Waiting;
            ContentCacheLock.Waiting = new ZeroWait();
            return new Restore(() => ContentCacheLock.Waiting = previous);
        }

        private sealed class ZeroWait : ContentCacheWaiting
        {
            internal override TimeSpan Limit => TimeSpan.Zero;
        }

        private sealed class Restore : IDisposable
        {
            private Action? _undo;
            internal Restore(Action undo) => _undo = undo;
            public void Dispose() { _undo?.Invoke(); _undo = null; }
        }

        private string PinFile(string json)
        {
            var path = Path.Combine(_root, "pin.json");
            File.WriteAllText(path, json);
            return path;
        }

        private string PinFile(string contentSet, string revision, string digest) =>
            PinFile("{\"version\":1,\"pins\":[{\"contentSet\":\"" + contentSet + "\",\"target\":\"" + VerifyPlayLauncher.Target
                    + "\",\"revision\":\"" + revision + "\",\"manifestSha256\":\"" + digest + "\"}]}");

        private PlayEntryCandidateSelection SelectPinned(string pinPath, ContentBaseSelectionRead? selection = null) =>
            PlayEntryCandidates.Select(_cache, SampleGameBuildPurposes.SpringFull, VerifyPlayLauncher.Target, SampleGameBuildPurposes.FirstSceneOf,
                selection, ContentPinFile.Read(pinPath, "spring-full", VerifyPlayLauncher.Target));

        [Test]
        public async Task Pin_OtherThanTheInstalls_HasNoCandidate_AndTheFailureNamesThePinAndItsFile()
        {
            await InstallAsync("rev-2", "spring-full", "Full", "Full");
            var pin = PinFile("spring-full", "rev-1", new string('a', 64));
            var selection = SelectPinned(pin);
            Assert.That(selection.Candidate, Is.Null, "pin rev-1 の時に rev-2 の install を候補にしない");
            Assert.That(selection.Failure, Does.Contain("rev-1").And.Contain(pin).And.Contain("not installed"));
        }

        // S4-3c-2 の AC13: pin がある時に cache が読めない（lock が取れない）と、理由の文に pin の行が入る。
        [Test]
        public async Task CacheUnreadableWithPin_NamesThePin()
        {
            await InstallAsync("rev-1", "spring-full", "Full", "Full");
            var pin = PinFile("spring-full", "rev-1", new string('a', 64));
            var expected = ContentPinFile.Read(pin, "spring-full", VerifyPlayLauncher.Target).Describe();

            PlayEntryCandidateSelection selection;
            using (NoWait())
            using (new ContentCacheStore(_cache).AcquireTransaction())
                selection = SelectPinned(pin);

            Assert.That(selection.Candidate, Is.Null);
            Assert.That(selection.Failure, Does.StartWith(expected).And.Contain("cannot be read"));
        }

        [Test]
        public async Task Pin_SameAsAnInstall_IsTheCandidate_EvenWhenTheSelectionRecordAndTheNewestInstallPointElsewhere()
        {
            var older = await InstallAsync("rev-1", "spring-full", "Full", "Full");
            var newer = await InstallAsync("rev-2", "spring-full", "Full", "Full");
            SetInstalledUtc(older.RevisionRoot, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            SetInstalledUtc(newer.RevisionRoot, new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));
            var pin = PinFile("spring-full", "rev-1", older.ManifestSha256);
            var selection = SelectPinned(pin, Selection(newer, new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(selection.Candidate, Is.Not.Null, selection.Failure);
            Assert.That(selection.Candidate!.Revision, Is.EqualTo("rev-1"));
            Assert.That(selection.Candidate.HasMultiple, Is.False, "「最新を使う」の Warning を立てない");
            Assert.That(selection.Warnings, Has.Some.Contains("pinned revision rev-1"));
            Assert.That(selection.Candidate.Install!.ManifestSha256, Is.EqualTo(older.ManifestSha256));
        }

        [Test]
        public async Task Pin_SameRevisionWithAnotherDigest_HasNoCandidate()
        {
            await InstallAsync("rev-1", "spring-full", "Full", "Full");
            var pin = PinFile("spring-full", "rev-1", new string('b', 64));
            var selection = SelectPinned(pin);
            Assert.That(selection.Candidate, Is.Null);
            Assert.That(selection.Failure, Does.Contain("rev-1").And.Contain(pin).And.Contain("different manifest digest"));
        }

        [Test]
        public async Task Pin_InstallThatFailsVerification_HasNoCandidate_AndDoesNotFallBackToAnotherRevision()
        {
            var pinned = await InstallAsync("rev-1", "spring-full", "Full", "Full");
            await InstallAsync("rev-2", "spring-full", "Full", "Full");
            File.WriteAllText(Path.Combine(pinned.RevisionRoot, "content", "payload.bin"), "tampered bytes");
            var pin = PinFile("spring-full", "rev-1", pinned.ManifestSha256);
            var selection = SelectPinned(pin);
            Assert.That(selection.Candidate, Is.Null);
            Assert.That(selection.Failure, Does.Contain(pin).And.Contain("rev-1: "));
        }

        [Test]
        public void Pin_WithoutAnInstalledDirectory_HasNoCandidate_AndTheFailureNamesThePin()
        {
            var pin = PinFile("spring-full", "rev-1", new string('a', 64));
            var selection = SelectPinned(pin);
            Assert.That(selection.Candidate, Is.Null);
            Assert.That(selection.Failure, Does.Contain("rev-1").And.Contain(pin));
            Assert.That(Directory.Exists(_cache), Is.False);
        }

        [Test]
        public async Task UnreadablePin_HasNoCandidate_WithTheReasonAndThePath_AndDoesNotThrow()
        {
            await InstallAsync("rev-1", "spring-full", "Full", "Full");
            var pin = PinFile("{ not json");
            PlayEntryCandidateSelection? selection = null;
            Assert.DoesNotThrow(() => selection = SelectPinned(pin));
            Assert.That(selection!.Candidate, Is.Null, "読めない pin で install を候補にしない");
            Assert.That(selection.Failure, Does.Contain(pin).And.Contain("cannot be read"));
        }

        [Test]
        public async Task UnresolvedPin_HasNoCandidate_AndBuiltIsBlocked_ThoughAnOlderInstallIsUsable()
        {
            var older = await InstallAsync("rev-older", "spring-full", "Full", "Full");
            var control = SelectPinned(PinFile("spring-full", "rev-older", older.ManifestSha256));
            Assert.That(control.Candidate!.Revision, Is.EqualTo("rev-older"), "対照: この install は候補になれる");

            const string reason = "no content is recorded for commit abc. Check CI, then sync again.";
            var selection = SelectPinned(PinFile("{\"version\":2,\"unresolved\":\"" + reason + "\",\"pins\":[]}"));
            Assert.That(selection.Candidate, Is.Null, "合う版が不明な時に、使える旧い install を候補にしない");
            Assert.That(selection.Failure, Does.Contain(reason));

            var plan = PlayEntryDecision.Decide(new PlayEntryFacts
            {
                RunPurpose = SampleGameBuildPurposes.SpringFull.Name,
                Route = PlayEntryRoute.Built,
                IsFastMode = true,
                SourceEnvironment = PurposeLaunchSettings.PlayAs(SampleGameBuildPurposes.SpringFull).PlacedEnvironment,
                Candidate = selection.Candidate,
                CandidateFailure = selection.Failure,
            });
            Assert.That((plan.Action, plan.Rule), Is.EqualTo((PlayEntryAction.Reject, PlayEntryRule.NoVerifiedCandidate)));
            Assert.That(plan.Reason, Does.Contain(reason));
        }

        [Test]
        public async Task PinForAnotherContentSetOnly_IsTheSameAsNoPin()
        {
            var older = await InstallAsync("rev-older", "spring-full", "Full", "Full");
            var newer = await InstallAsync("rev-newer", "spring-full", "Full", "Full");
            SetInstalledUtc(older.RevisionRoot, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            SetInstalledUtc(newer.RevisionRoot, new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));
            var selection = SelectPinned(PinFile("spring-whitebox", "rev-older", older.ManifestSha256));
            var none = Select();
            Assert.That(selection.Candidate!.Revision, Is.EqualTo(none.Candidate!.Revision));
            Assert.That(selection.Candidate.HasMultiple, Is.EqualTo(none.Candidate.HasMultiple));
            Assert.That(selection.Warnings, Is.EqualTo(none.Warnings));
            Assert.That(selection.Failure, Is.EqualTo(none.Failure));
        }

        [Test]
        public async Task MissingPinFile_IsTheSameAsNoPin()
        {
            await InstallAsync("rev-a", "spring-full", "Full", "Full");
            var selection = SelectPinned(Path.Combine(_root, "absent-pin.json"));
            Assert.That(selection.Candidate!.Revision, Is.EqualTo("rev-a"));
            Assert.That(selection.Warnings, Is.Empty);
        }

        // ─── fixture ───

        // ─── 保持の記録は候補の選択を変えない（S4-3c-3 の AC9 (g)・AC10） ───

        private string ControlFile(string name) => Path.Combine(_cache, "control", name);

        [Test]
        public async Task Candidates_AreTheSameWhateverTheRetentionRecordsAre(
            [Values("roots.json", "usage.json", "budget.json")] string recordFile,
            [Values("missing", "corrupt", "undetermined", "version2")] string state)
        {
            var older = await InstallAsync("rev-older", "spring-full", "Full", "Full");
            var newer = await InstallAsync("rev-newer", "spring-full", "Full", "Full");
            var store = new ContentCacheStore(_cache);
            Assert.That(store.DeclareSelection("owner", "spring-full", new ContentRetentionRoot("spring-full", older.Revision, older.ManifestSha256)),
                Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(store.SetBudget(1024 * 1024), Is.EqualTo(ContentRootWriteStatus.Written));
            var expected = Select();
            Assert.That(expected.Candidate, Is.Not.Null, expected.Failure);
            var expectedPinned = SelectPinned(PinFile("spring-full", older.Revision, older.ManifestSha256));
            Assert.That(expectedPinned.Candidate, Is.Not.Null, expectedPinned.Failure);

            var path = ControlFile(recordFile);
            Assert.That(File.Exists(path), Is.True, "正常な記録が在る状態から変える");
            FileStream? hold = null;
            switch (state)
            {
                case "missing": File.Delete(path); break;
                case "corrupt": File.WriteAllText(path, "{ not json"); break;
                case "undetermined": hold = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None); break;
                case "version2":
                    File.WriteAllText(path, recordFile switch
                    {
                        "roots.json" => "{\"version\":2,\"owners\":[]}",
                        "usage.json" => "{\"version\":2,\"next\":1,\"rows\":[]}",
                        _ => "{\"version\":2,\"bytes\":100}",
                    });
                    break;
            }
            try
            {
                Assert.DoesNotThrow(() => store.Inspect());
                var actual = Select();
                Assert.That(actual.Candidate?.Revision, Is.EqualTo(expected.Candidate!.Revision), actual.Failure);
                Assert.That(actual.Failure, Is.EqualTo(expected.Failure));
                var pinned = SelectPinned(Path.Combine(_root, "pin.json"));
                Assert.That(pinned.Candidate?.Revision, Is.EqualTo(expectedPinned.Candidate!.Revision), pinned.Failure);
            }
            finally
            {
                hold?.Dispose();
            }
        }

        [Test]
        public async Task RootNeverChangesTheSelection()
        {
            var ra = await InstallAsync("rev-ra", "spring-full", "Full", "Full");
            var rb = await InstallAsync("rev-rb", "spring-full", "Full", "Full");
            Assert.That(new ContentCacheStore(_cache).DeclareSelection("owner", "spring-full", new ContentRetentionRoot("spring-full", ra.Revision, ra.ManifestSha256)),
                Is.EqualTo(ContentRootWriteStatus.Written));

            var pinnedB = SelectPinned(PinFile("spring-full", rb.Revision, rb.ManifestSha256));
            Assert.That(pinnedB.Candidate?.Revision, Is.EqualTo("rev-rb"), pinnedB.Failure);

            var pinnedX = SelectPinned(PinFile("spring-full", "rev-rx", new string('c', 64)));
            Assert.That(pinnedX.Candidate, Is.Null, "根の在る ra へ切り替えない");
            StringAssert.Contains("rev-rx", pinnedX.Failure);
        }

        private Task<InstalledContent> InstallAsync(string revision, string declaration, string representation, string companion) =>
            InstallInto(_root, _cache, revision, declaration, representation, companion);

        /// <summary>実物の installer で <paramref name="cache"/> へ install する（他の test も cache の実物を作るのに使う）。</summary>
        internal static async Task<InstalledContent> InstallInto(string root, string cache, string revision, string declaration = "spring-full",
            string representation = "Full", string companion = "Full", string contentSet = "spring-full")
        {
            var published = Path.Combine(root, "published-" + revision);
            var digest = WritePublished(published, revision, declaration, representation, companion, contentSet);
            var stages = new VerifyPlayLauncher.ReceivedStages("unused", () => null, false, SampleGameBuildPurposes.FirstSceneOf,
                new ContentDeliveryWindow.Settings { cacheRoot = cache });
            var manifest = JsonUtility.FromJson<ContentTransportManifest>(File.ReadAllText(Path.Combine(published, "transport.json")));
            return await stages.InstallAsync(VerifyPlayLauncher.ToPublished(published, digest, manifest), CancellationToken.None);
        }

        private static void SetInstalledUtc(string revisionRoot, DateTime value)
        {
            var path = Path.Combine(revisionRoot, "receipt.json");
            var text = Regex.Replace(File.ReadAllText(path), "\"installedUtc\"\\s*:\\s*\"[^\"]*\"", "\"installedUtc\":\"" + value.ToString("o") + "\"");
            File.WriteAllText(path, text);
        }

        /// <summary>content set の既定は spring-full で、manifest の宣言だけを変えられる（cache の entry と宣言の食い違いを作るため）。</summary>
        private static string WritePublished(string published, string revision, string declaration, string representation, string companion,
            string contentSet)
        {
            Directory.CreateDirectory(Path.Combine(published, "content"));
            var payload = Encoding.UTF8.GetBytes("play entry payload");
            File.WriteAllBytes(Path.Combine(published, "content", "payload.bin"), payload);
            var manifest = new ContentTransportManifest
            {
                version = 1, product = "OneStarMaker", contentSet = contentSet, revision = revision,
                target = VerifyPlayLauncher.Target, unityVersion = Application.unityVersion,
                rootSchemaVersion = 2, playerConfigSchemaVersion = 1,
                files = new[] { new ContentTransportFile { path = "payload.bin", size = payload.Length, sha256 = Sha(payload) } },
                declaration = new ContentManifestDeclaration
                {
                    name = declaration, representation = representation,
                    runtimeDefaults = new[] { new ContentManifestDeclarationValue { key = "world:cellCompanionSet", value = companion } },
                },
            };
            var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(manifest));
            File.WriteAllBytes(Path.Combine(published, "transport.json"), bytes);
            return Sha(bytes);
        }

        private static string Sha(byte[] value)
        {
            using var hash = SHA256.Create();
            return BitConverter.ToString(hash.ComputeHash(value)).Replace("-", "").ToLowerInvariant();
        }
    }
}
