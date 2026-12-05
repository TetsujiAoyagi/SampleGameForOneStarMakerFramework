#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// 索引の探し方（AC-A4）。source を渡された順に `&lt;revision&gt;/revision.json` を読み、無い・読めない・digest の違いは次へ、
    /// digest の合った bytes は以後の source を見ずに確定する。どの反例も後段に成功しうる source を置く。
    /// </summary>
    public sealed class ContentUnitIndexSearchTests
    {
        private static readonly string IndexPath = UnitOriginFixture.Revision + "/" + ContentRevisionIndex.FileName;
        private OriginFixture _fixture = null!;
        private readonly List<string> _opened = new();
        private string _good = null!;
        private string _goodSha = null!;

        [SetUp]
        public void SetUp()
        {
            _fixture = new OriginFixture();
            _opened.Clear();
            _good = _fixture.OriginRoot(9);
            _goodSha = ContentDeliveryFiles.Sha256(UnitOriginFixture.Publish(_good));
        }

        [TearDown] public void TearDown() => _fixture.Dispose();

        private IContentArtifactSource Logged(string name, string root) => new LoggedSource(_opened, name, new LocalContentArtifactSource(root));

        private string Root(int index, byte[]? indexBytes)
        {
            var root = _fixture.OriginRoot(index);
            Directory.CreateDirectory(Path.Combine(root, UnitOriginFixture.Revision));
            if (indexBytes != null) File.WriteAllBytes(Path.Combine(root, IndexPath.Replace('/', Path.DirectorySeparatorChar)), indexBytes);
            return root;
        }

        private Task<ContentUnitIndexSearchResult> Find(IContentArtifactSource[] sources, string? digest = null, CancellationToken token = default)
            => ContentUnitAcquisition.FindIndexAsync(sources, OriginFixture.Set, OriginFixture.Target, UnitOriginFixture.Revision, digest ?? _goodSha, token);

        [Test]
        public async Task AbsentThenAnotherDigestThenTheRightBytes_FoundInTheThirdAfterOpeningEachInOrder()
        {
            var sources = new[]
            {
                Logged("a", Root(1, null)),
                Logged("b", Root(2, Encoding.UTF8.GetBytes("{\"other\":true}"))),
                Logged("c", _good),
            };
            var result = await Find(sources);
            Assert.That(result.State, Is.EqualTo(ContentUnitIndexSearchState.Found), result.Reason);
            Assert.That(result.SourcePosition, Is.EqualTo(2));
            Assert.That(result.Source, Is.SameAs(sources[2]));
            Assert.That(result.Index!.Sha256, Is.EqualTo(_goodSha));
            Assert.That(_opened, Is.EqualTo(new[] { "a:" + IndexPath, "b:" + IndexPath, "c:" + IndexPath }));
        }

        [Test]
        public async Task ThrowingSourceThenTwoRightSources_FoundInTheSecondAndTheThirdIsNeverOpened()
        {
            var sources = new IContentArtifactSource[] { new ThrowingSource(_opened, "a"), Logged("b", _good), Logged("c", _good) };
            var result = await Find(sources);
            Assert.That(result.State, Is.EqualTo(ContentUnitIndexSearchState.Found), result.Reason);
            Assert.That(result.SourcePosition, Is.EqualTo(1));
            Assert.That(_opened, Is.EqualTo(new[] { "a:" + IndexPath, "b:" + IndexPath }));
        }

        [Test]
        public async Task BytesOverTheLimit_MoveToTheNextSource()
        {
            var sources = new[] { Logged("a", Root(1, new byte[ContentManifestValidation.MaxManifestBytes + 1])), Logged("b", _good) };
            var result = await Find(sources);
            Assert.That(result.State, Is.EqualTo(ContentUnitIndexSearchState.Found), result.Reason);
            Assert.That(result.SourcePosition, Is.EqualTo(1));
        }

        [Test]
        public async Task MatchingDigestWithABrokenStructure_StopsAsIndexInvalidBeforeAWellFormedLaterSource()
        {
            var broken = Encoding.UTF8.GetBytes("{\"version\":1,\"broken\":");
            var sources = new[] { Logged("a", Root(1, broken)), Logged("b", _good) };
            var result = await Find(sources, ContentDeliveryFiles.Sha256(broken));
            Assert.That(result.State, Is.EqualTo(ContentUnitIndexSearchState.IndexInvalid), result.Reason);
            Assert.That(result.Index, Is.Null);
            Assert.That(_opened, Is.EqualTo(new[] { "a:" + IndexPath }), "後段を開かない");
        }

        [TestCase("content set")]
        [TestCase("revision")]
        [TestCase("target")]
        public async Task MatchingDigestForAnotherIdentity_StopsAsIdentityMismatch(string field)
        {
            var other = UnitOriginFixture.Publish(Path.Combine(_fixture.Root, "other"), file =>
            {
                if (field == "content set") file.contentSet = "other-set";
                else if (field == "target") file.target = "Android-Player";
                else
                {
                    file.revision = "20261204T000000000Z-ffffffffffffffffffffffffffffffff";
                    foreach (var unit in file.units) unit.identity = ContentRevisionIndex.UnitIdentity(file.revision, unit.name);
                }
            });
            var sources = new[] { Logged("a", Root(1, other)), Logged("b", _good) };
            var result = await Find(sources, ContentDeliveryFiles.Sha256(other));
            Assert.That(result.State, Is.EqualTo(ContentUnitIndexSearchState.IdentityMismatch), field + ": " + result.Reason);
            Assert.That(_opened, Is.EqualTo(new[] { "a:" + IndexPath }), "後段を開かない");
        }

        [Test]
        public async Task CanceledWhileReading_EndsCanceledAndNeverOpensTheLaterSource()
        {
            using var cancel = new CancellationTokenSource();
            var sources = new IContentArtifactSource[] { new CancelingSource(_opened, "a", cancel), Logged("b", _good) };
            var result = await Find(sources, token: cancel.Token);
            Assert.That(result.State, Is.EqualTo(ContentUnitIndexSearchState.Canceled), result.Reason);
            Assert.That(_opened, Is.EqualTo(new[] { "a:" + IndexPath }));
        }

        [Test]
        public async Task NowhereToBeFound_IsNotFound()
        {
            var result = await Find(new[] { Logged("a", Root(1, null)), Logged("b", Root(2, null)) });
            Assert.That(result.State, Is.EqualTo(ContentUnitIndexSearchState.NotFound), result.Reason);
            Assert.That(result.SourcePosition, Is.EqualTo(-1));
            Assert.That(_opened.Count, Is.EqualTo(2));
        }

        private sealed class LoggedSource : IContentArtifactSource
        {
            private readonly List<string> _log;
            private readonly string _name;
            private readonly IContentArtifactSource _inner;
            internal LoggedSource(List<string> log, string name, IContentArtifactSource inner) { _log = log; _name = name; _inner = inner; }

            public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
            {
                lock (_log) _log.Add(_name + ":" + relativePath);
                return _inner.OpenReadAsync(relativePath, cancellationToken);
            }

            public void Dispose() => _inner.Dispose();
        }

        private sealed class ThrowingSource : IContentArtifactSource
        {
            private readonly List<string> _log;
            private readonly string _name;
            internal ThrowingSource(List<string> log, string name) { _log = log; _name = name; }

            public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
            {
                lock (_log) _log.Add(_name + ":" + relativePath);
                throw new InvalidOperationException("fixture source failure");
            }

            public void Dispose() { }
        }

        private sealed class CancelingSource : IContentArtifactSource
        {
            private readonly List<string> _log;
            private readonly string _name;
            private readonly CancellationTokenSource _cancel;
            internal CancelingSource(List<string> log, string name, CancellationTokenSource cancel) { _log = log; _name = name; _cancel = cancel; }

            public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
            {
                lock (_log) _log.Add(_name + ":" + relativePath);
                _cancel.Cancel();
                return Task.FromCanceled<Stream>(cancellationToken);
            }

            public void Dispose() { }
        }
    }
}
