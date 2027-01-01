#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using OneStarMaker.Build.Selection;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Editor.Play
{
    /// <summary>候補の選択結果。Candidate が null なら Failure に理由（0 件なら空）。Warnings は選んだ時の注意。</summary>
    internal sealed class PlayEntryCandidateSelection
    {
        internal PlayEntryCandidateSelection(PlayEntryCandidate? candidate, string failure, IReadOnlyList<string> warnings)
        { Candidate = candidate; Failure = failure; Warnings = warnings; }

        internal PlayEntryCandidate? Candidate { get; }
        internal string Failure { get; }
        internal IReadOnlyList<string> Warnings { get; }
    }

    /// <summary>
    /// installed cache から、選択した宣言の revision を選んで検証する。新しい install から順に検証し、最初に通ったものを使う。
    /// 検証に失敗した新しい revision を飛ばした時は Warning に名前を出す（黙って別の revision へ切り替えない）。
    /// <para>
    /// 検証は呼び出しの時点の主張で、利用権ではない。起動が渡された pair を再検証するので、検証の後の差し替えは起動の fail-closed が受ける。
    /// </para>
    /// </summary>
    internal static class PlayEntryCandidates
    {
        /// <summary>
        /// <paramref name="selection"/>（取得で選んだ base の記録）を渡さない時は今と同じ並び。渡した時は、記録の組（revision と digest）と
        /// 同じ entry の時刻を「install の時刻と、選んだ時刻の新しい方」と読み、UTC で比べて並べる。「直近の明示の操作が先」ではなく
        /// 「選んだ後の新しい install が先」の限定した規則で、既にある revision の再利用（receipt の時刻を変えない）は後の install に数えない。
        /// receipt の時刻は installer が copy の前に作るので、「後の install」は receipt の時刻の順で、同時の操作の公開の順ではない。
        /// 記録の revision が無い・digest が違う・記録を読めない時は、記録を使わずに今の並びで答えて Warning に出す（Play を拒まない）。
        /// <para>
        /// <paramref name="pin"/>（checkout の pin の file の読み）にその宣言と target の pin がある時は、pin の組（revision と digest）の
        /// install だけを候補にし、記録と並びを使わない。pin の組が無い・検証に通らない時と、pin の file が読めない時は、候補なしで
        /// <see cref="PlayEntryCandidateSelection.Failure"/> に pin の行か読めない理由（どちらも file の path を含む）を返す。別の revision
        /// へ黙って切り替えない（利用者は pin で自分の base を名指している）。pin が無い時は今のまま。
        /// </para>
        /// <para>
        /// 単位に分けた revision: 目的 build の候補の列は単位の install（<c>&lt;revision&gt;.u.&lt;unit&gt;</c>）を除く。pin の digest が pin の revision の
        /// 目的 build の receipt と合えば今の目的 build の候補、cache の索引の写しの SHA-256 と合えば単位の候補で、その 1 つだけを検証する。
        /// pin が無ければ、記録の単位の entry（選んだ時刻）を目的 build の install（install の時刻）と並べ、等しい時刻は目的 build を先にする。
        /// cache の索引の写しを列挙して候補を作らない（digest の出所は pin・記録だけ）。単位の候補の起動の key（予算・取得元）は launcher と
        /// 同じ設定（<paramref name="settings"/>）から作る。設定が無い時は単位の候補を使えない（理由つきで飛ばす）。
        /// </para>
        /// <para>
        /// <paramref name="declaration"/> は供給（install を探し、manifest の宣言と照合する共有ビルドの宣言）。<paramref name="runPurpose"/> が別の宣言なら、
        /// 起動の表現・runtime 既定値・初回 Scene はその利用目的の値を置く。null か同じ宣言なら、今までどおり manifest に記録した値を置く。
        /// </para>
        /// </summary>
        internal static PlayEntryCandidateSelection Select(string cacheRoot, BuildPurposeDeclaration declaration, string target,
            Func<string, string> firstSceneOf, ContentBaseSelectionRead? selection = null, ContentPinRead? pin = null,
            ContentAcquireSettings? settings = null, BuildPurposeDeclaration? runPurpose = null)
        {
            if (declaration == null) throw new ArgumentNullException(nameof(declaration));
            if (firstSceneOf == null) throw new ArgumentNullException(nameof(firstSceneOf));

            if (pin != null && pin.Problem.Length != 0)
                return new PlayEntryCandidateSelection(null, pin.Problem, Array.Empty<string>());
            var pinned = pin?.Pin == null ? null : pin;

            // 未作成の root を候補探索のためだけに作らない（ContentCacheStore は lock のために control を作る）。
            if (!Directory.Exists(Path.Combine(cacheRoot, "installed")))
                return new PlayEntryCandidateSelection(null, pinned == null ? string.Empty : pinned.Describe() + " No content is installed.",
                    Array.Empty<string>());

            ContentCacheStore store;
            ContentCacheSnapshot snapshot;
            try
            {
                store = new ContentCacheStore(cacheRoot);
                snapshot = store.Inspect();
            }
            catch (Exception ex) when (ex is ContentDeliveryException or ArgumentException)
            {
                // pin がある時は、どの pin を探していたかを先に示す（cache が読めない理由だけでは利用者が pin を辿れない）。
                return new PlayEntryCandidateSelection(null, (pinned == null ? string.Empty : pinned.Describe() + " ")
                    + "The content cache cannot be read: " + ex.Message, Array.Empty<string>());
            }

            var problems = new List<string>();
            var setRoot = Path.GetFullPath(Path.Combine(cacheRoot, "installed", declaration.Name)) + Path.DirectorySeparatorChar;
            bool InSet(string path) => Path.GetFullPath(path).StartsWith(setRoot, StringComparison.OrdinalIgnoreCase);
            problems.AddRange(snapshot.CorruptPaths.Where(InSet).Select(path => "Corrupt receipt: " + path));
            problems.AddRange(snapshot.UnverifiedPaths.Where(InSet).Select(path => "Unreadable receipt: " + path));
            problems.AddRange(snapshot.ForeignPaths.Where(InSet).Select(path => "Receipt from another OSM version: " + path));

            // 目的 build の install だけ（単位の install は 1 つの単位で、目的 build として並べない）。
            var matching = snapshot.Entries
                .Where(x => string.Equals(x.ContentSet, declaration.Name, StringComparison.Ordinal)
                            && string.Equals(x.Target, target, StringComparison.Ordinal)
                            && !ContentRevisionIndex.IsUnitIdentity(x.Revision))
                .ToArray();
            var launch = runPurpose == null || string.Equals(runPurpose.Name, declaration.Name, StringComparison.Ordinal) ? null : runPurpose;
            if (pinned != null) return SelectPinned(store, cacheRoot, matching, problems, pinned, declaration, target, firstSceneOf, settings, launch);
            var selectionWarnings = new List<string>();
            var unitRecord = selection != null && selection.Problem.Length == 0 && selection.Entry != null && selection.Entry.IsUnits ? selection.Entry : null;
            var selected = unitRecord == null ? SelectedEntry(selection, matching, selectionWarnings) : null;
            var ordered = matching
                .Select(x => (Time: x == selected && selection!.Entry!.SelectedUtc > x.InstalledUtc.ToUniversalTime()
                    ? selection.Entry.SelectedUtc : x.InstalledUtc.ToUniversalTime(), Whole: x, Unit: (ContentBaseSelectionEntry?)null))
                .ToList();
            if (unitRecord != null) ordered.Add((unitRecord.SelectedUtc, null!, unitRecord));
            // 新しい順。時刻が等しい時は目的 build を先にする（記録の entry の比較が厳密な「より新しい」であることに揃える）。
            var entries = ordered.OrderByDescending(x => x.Time).ThenBy(x => x.Unit == null ? 0 : 1)
                .ThenBy(x => x.Unit?.revision ?? x.Whole.Revision, StringComparer.Ordinal).ToArray();

            foreach (var entry in entries)
            {
                if (entry.Unit != null)
                {
                    var unit = TryUnitCandidate(store, cacheRoot, entry.Unit.revision, entry.Unit.manifestSha256, "record", declaration, target,
                        firstSceneOf, settings, entries.Length > 1, launch, out var unitProblem);
                    if (unit != null)
                        return new PlayEntryCandidateSelection(unit, string.Empty,
                            selectionWarnings.Concat(problems.Select(x => "Skipped while selecting content: " + x)).ToArray());
                    problems.Add(entry.Unit.revision + " (units, acquired " + entry.Unit.selectedUtc + "): " + unitProblem);
                    continue;
                }
                var values = TryValidate(store, entry.Whole, declaration, target, firstSceneOf, settings?.Host, launch, out var problem, out var install);
                if (values != null)
                    return new PlayEntryCandidateSelection(new PlayEntryCandidate(entry.Whole.Revision, values, entries.Length > 1, install,
                        selected != null && entry.Whole == selected ? "record" : "installed"),
                        string.Empty, selectionWarnings.Concat(problems.Select(x => "Skipped while selecting content: " + x)).ToArray());
                problems.Add(entry.Whole.Revision + ": " + problem);
            }
            return new PlayEntryCandidateSelection(null, string.Join(" ", problems), Array.Empty<string>());
        }

        /// <summary>
        /// 単位の候補: cache の索引の写しを <paramref name="indexSha256"/> で照合し直し、bootstrap の組を Framework の検証（起動と同じ規則）で確かめ、
        /// bootstrap の単位の manifest の宣言を選んだ宣言と照合して、単位の起動の key を作る。失敗は null で理由は <paramref name="problem"/>。
        /// </summary>
        private static PlayEntryCandidate? TryUnitCandidate(ContentCacheStore store, string cacheRoot, string revision, string indexSha256, string source,
            BuildPurposeDeclaration declaration, string target, Func<string, string> firstSceneOf, ContentAcquireSettings? settings, bool hasMultiple,
            BuildPurposeDeclaration? launch, out string problem)
        {
            problem = string.Empty;
            if (settings == null)
            {
                problem = "The content acquisition settings (budget and origins) are needed to play a revision divided into units.";
                return null;
            }
            var verified = ContentUnitAcquisition.VerifyInstalledSet(store, declaration.Name, target, revision, indexSha256, null);
            if (!verified.IsValid)
            {
                problem = verified.Reason;
                return null;
            }
            try
            {
                var manifest = JsonUtility.FromJson<ContentTransportManifest>(File.ReadAllText(verified.BootstrapManifestPath!));
                var mismatch = VerifyPlayLauncher.CompareDeclaration(manifest?.declaration ?? new ContentManifestDeclaration(), declaration);
                if (mismatch != null)
                {
                    problem = mismatch;
                    return null;
                }
                var (representation, defaults) = LaunchValues(manifest!.declaration, launch);
                var values = PurposeLaunchSettings.UnitPlay(cacheRoot, declaration.Name, revision, indexSha256, settings.DiskBudgetBytes,
                    settings.OriginRoot, settings.LanBaseUrl, representation, defaults, firstSceneOf((launch ?? declaration).Name), settings.Host);
                return PlayEntryCandidate.Units(revision, values, hasMultiple, indexSha256, source, verified.Units);
            }
            catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
            {
                problem = ex.Message;
                return null;
            }
        }

        // pin の digest が cache の索引の写しの digest か（写しは digest の根拠ではなく、pin の digest との一致だけを見る）。
        private static bool PinNamesUnitRevision(string cacheRoot, string contentSet, string revision, string digest)
        {
            try
            {
                var path = Path.Combine(cacheRoot, "indexes", contentSet, revision + ".json");
                if (!File.Exists(path)) return false;
                using var sha = SHA256.Create();
                var actual = string.Concat(sha.ComputeHash(File.ReadAllBytes(path)).Select(x => x.ToString("x2")));
                return string.Equals(actual, digest, StringComparison.Ordinal);
            }
            catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException or NotSupportedException) { return false; }
        }

        // pin の組と revision・digest が同じ install だけを検証する。無い・通らない時は pin の行を先頭にした理由で候補なし。
        // 単位の pin（digest が cache の索引の写しと合う）はその組だけを検証し、目的 build の install へ移らない。
        private static PlayEntryCandidateSelection SelectPinned(ContentCacheStore store, string cacheRoot, IReadOnlyList<ContentCacheEntry> matching,
            List<string> problems, ContentPinRead pin, BuildPurposeDeclaration declaration, string target, Func<string, string> firstSceneOf,
            ContentAcquireSettings? settings, BuildPurposeDeclaration? launch)
        {
            var revision = pin.KeyRevision;
            var sameRevision = matching.Where(x => string.Equals(x.Revision, revision, StringComparison.Ordinal)).ToArray();
            var entry = sameRevision.FirstOrDefault(x => string.Equals(x.ManifestSha256, pin.KeyManifestSha256, StringComparison.Ordinal));
            if (entry == null && PinNamesUnitRevision(cacheRoot, declaration.Name, revision, pin.KeyManifestSha256))
            {
                var unit = TryUnitCandidate(store, cacheRoot, revision, pin.KeyManifestSha256, "pin", declaration, target, firstSceneOf, settings, false,
                    launch, out var unitProblem);
                if (unit == null)
                    return new PlayEntryCandidateSelection(null, pin.Describe() + " " + revision + " (units): " + unitProblem, Array.Empty<string>());
                var unitWarnings = problems.Select(x => "Skipped while selecting content: " + x).ToList();
                if (matching.Count != 0) unitWarnings.Add("Using the pinned revision " + revision + " from " + pin.Path + "; other installed revisions are not used.");
                return new PlayEntryCandidateSelection(unit, string.Empty, unitWarnings);
            }
            if (entry == null)
                return new PlayEntryCandidateSelection(null, pin.Describe() + (sameRevision.Length == 0
                    ? " It is not installed."
                    : " It is installed with a different manifest digest."), Array.Empty<string>());
            var values = TryValidate(store, entry, declaration, target, firstSceneOf, settings?.Host, launch, out var problem, out var install);
            if (values == null)
                return new PlayEntryCandidateSelection(null, pin.Describe() + " " + entry.Revision + ": " + problem, Array.Empty<string>());
            // 「最新を使う」の Warning（HasMultiple）は pin の候補に当たらないので立てず、他の revision を使わないことを示す。
            var warnings = problems.Select(x => "Skipped while selecting content: " + x).ToList();
            if (matching.Count > 1) warnings.Add("Using the pinned revision " + entry.Revision + " from " + pin.Path + "; other installed revisions are not used.");
            return new PlayEntryCandidateSelection(new PlayEntryCandidate(entry.Revision, values, false, install, "pin"), string.Empty, warnings);
        }

        // 記録の組と revision・digest が同じ entry。使えない記録は理由を Warning に足して null を返す（今の並びに戻る）。
        private static ContentCacheEntry? SelectedEntry(ContentBaseSelectionRead? selection, IReadOnlyList<ContentCacheEntry> entries,
            List<string> warnings)
        {
            if (selection == null) return null;
            if (selection.Problem.Length != 0)
            {
                warnings.Add(selection.Problem + " The acquired base is not used; the content is ordered by install time.");
                return null;
            }
            var record = selection.Entry;
            if (record == null) return null;
            var sameRevision = entries.Where(x => string.Equals(x.Revision, record.revision, StringComparison.Ordinal)).ToArray();
            var entry = sameRevision.FirstOrDefault(x => string.Equals(x.ManifestSha256, record.manifestSha256, StringComparison.Ordinal));
            if (entry != null) return entry;
            warnings.Add("The acquired base " + record.revision + (sameRevision.Length == 0
                ? " is no longer installed"
                : " is installed with a different digest") + "; the content is ordered by install time.");
            return null;
        }

        private static IReadOnlyList<KeyValuePair<string, string>>? TryValidate(ContentCacheStore store, ContentCacheEntry entry,
            BuildPurposeDeclaration declaration, string target, Func<string, string> firstSceneOf, PlayEntryHost? host,
            BuildPurposeDeclaration? launch, out string problem, out ContentInstallResult? install)
        {
            install = Validate(store, entry, declaration, target, out problem, out var recorded);
            if (install == null) return null;
            var (representation, defaults) = LaunchValues(recorded!, launch);
            return PurposeLaunchSettings.DirectoryPlay(install.RevisionRoot, install.ManifestSha256, install.Revision, representation, defaults,
                firstSceneOf((launch ?? declaration).Name), host);
        }

        // 起動の表現と runtime 既定値。別の利用目的（launch）があればその値、無ければ manifest に記録した値。
        private static (string Representation, IEnumerable<KeyValuePair<string, string>> Defaults) LaunchValues(ContentManifestDeclaration recorded,
            BuildPurposeDeclaration? launch) => launch != null
            ? (launch.Representation.Primary, launch.RuntimeDefaults)
            : (recorded.representation, recorded.runtimeDefaults.Select(x => new KeyValuePair<string, string>(x.key, x.value)));

        /// <summary>
        /// install の検証（<c>ValidateInstalled</c>）と、manifest に記録した宣言の照合。Editor の Play の候補と、Player の base の決定が
        /// 同じ検証を通る（複製しない）。失敗は null で、理由は <paramref name="problem"/>。
        /// </summary>
        private static ContentInstallResult? Validate(ContentCacheStore store, ContentCacheEntry entry, BuildPurposeDeclaration declaration,
            string target, out string problem, out ContentManifestDeclaration? recorded)
        {
            problem = string.Empty;
            recorded = null;
            try
            {
                var validated = store.ValidateInstalled(entry.RevisionRoot, entry.ManifestSha256, entry.ContentSet, entry.Revision, target);
                // transport.json の digest は上の検証で receipt と照合済みなので、ここで読むのは検証した bytes と同じ内容。
                var manifest = JsonUtility.FromJson<ContentTransportManifest>(File.ReadAllText(Path.Combine(validated.RevisionRoot, "transport.json")));
                var mismatch = VerifyPlayLauncher.CompareDeclaration(manifest?.declaration ?? new ContentManifestDeclaration(), declaration);
                if (mismatch != null) { problem = mismatch; return null; }
                recorded = manifest!.declaration;
                // 検証した install の結果を捨てずに返す（上書きの計画が base の manifest をこの値と照合して読む）。
                return validated;
            }
            catch (Exception ex) when (ex is ContentDeliveryException or IOException or ArgumentException or UnauthorizedAccessException)
            {
                problem = ex.Message;
                return null;
            }
        }

        /// <summary>
        /// 遊べる Player の base を決める（D6 の (2)）。宣言と target が合い、revision が Player の identity と同じで、manifest の digest が
        /// Player の <c>build-receipt.json</c> の <c>transportManifestSha256</c> と同じ install を 1 つだけ選び、Editor の Play の候補と
        /// 同じ検証を通す。最新の install や別の revision へ縮退しない（Player が指す 1 つだけを使う）。Delivery の ledger は読まない。
        /// </summary>
        internal static PlayerBaseResolution ResolvePlayerBase(string cacheRoot, BuildPurposeDeclaration declaration, string target,
            string playerIdentity, string transportManifestSha256, string transportDirectory)
        {
            if (declaration == null) throw new ArgumentNullException(nameof(declaration));
            var installGuidance = "Install " + transportDirectory + " with the Content Delivery window.";
            // 未作成の root を探索のためだけに作らない（ContentCacheStore は lock のために control を作る）。
            if (!Directory.Exists(Path.Combine(cacheRoot, "installed")))
                return PlayerBaseResolution.NotInstalled("No content is installed for the Player " + playerIdentity + ". " + installGuidance);

            ContentCacheStore store;
            ContentCacheSnapshot snapshot;
            try
            {
                store = new ContentCacheStore(cacheRoot);
                snapshot = store.Inspect();
            }
            catch (Exception ex) when (ex is ContentDeliveryException or ArgumentException)
            {
                return PlayerBaseResolution.Invalid("The content cache cannot be read: " + ex.Message);
            }

            var sameRevision = snapshot.Entries
                .Where(x => string.Equals(x.ContentSet, declaration.Name, StringComparison.Ordinal)
                            && string.Equals(x.Target, target, StringComparison.Ordinal)
                            && string.Equals(x.Revision, playerIdentity, StringComparison.Ordinal))
                .ToArray();
            var entry = sameRevision.FirstOrDefault(x => string.Equals(x.ManifestSha256, transportManifestSha256, StringComparison.OrdinalIgnoreCase));
            if (entry == null)
                return PlayerBaseResolution.NotInstalled(sameRevision.Length == 0
                    ? "The Player's content revision " + playerIdentity + " is not installed. " + installGuidance
                    : "The installed revision " + playerIdentity + " has a different manifest digest from the Player's transport. " + installGuidance);
            var install = Validate(store, entry, declaration, target, out var problem, out _);
            return install == null
                ? PlayerBaseResolution.Invalid("The installed revision " + playerIdentity + " failed verification: " + problem)
                : PlayerBaseResolution.Resolved(install);
        }
    }

    /// <summary>遊べる Player の base の決定の結果。<see cref="Install"/> が null なら <see cref="IsNotInstalled"/> と <see cref="Failure"/>。</summary>
    internal sealed class PlayerBaseResolution
    {
        private PlayerBaseResolution(ContentInstallResult? install, bool isNotInstalled, string failure)
        { Install = install; IsNotInstalled = isNotInstalled; Failure = failure; }

        internal static PlayerBaseResolution Resolved(ContentInstallResult install) => new(install, false, string.Empty);
        internal static PlayerBaseResolution NotInstalled(string failure) => new(null, true, failure);
        internal static PlayerBaseResolution Invalid(string failure) => new(null, false, failure);

        internal ContentInstallResult? Install { get; }
        /// <summary>Player が指す install が無い（install の案内を出す）。偽で <see cref="Install"/> が null なら検証の失敗。</summary>
        internal bool IsNotInstalled { get; }
        internal string Failure { get; }
    }
}
