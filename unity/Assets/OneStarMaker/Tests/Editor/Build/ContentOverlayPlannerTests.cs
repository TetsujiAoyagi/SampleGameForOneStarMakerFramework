#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Editor.Build.Materialization;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Tests.Editor.Build
{
    /// <summary>
    /// 手元の編集から上書きを決める計画の、編集の検出（受け入れ条件 AC2）と分類（AC4）。test は編集の一覧を渡さず、
    /// 偽の手元（<see cref="OverlayPlanWorld"/>）の file と GUID の対応だけを変える。base の manifest は bytes で組む。
    /// 世界: Scene A（Full と Whitebox）・B が texture T を、Scene C が material M（texture U を参照）を参照する。base は A の Full・B・C を選ぶ。
    /// </summary>
    public sealed class ContentOverlayPlannerTests
    {
        private OverlayPlanWorld _world = null!;
        private OverlayPlanWorld.RootDef _a = null!, _aw = null!, _b = null!, _c = null!;

        [SetUp]
        public void SetUp()
        {
            _world = new OverlayPlanWorld();
            foreach (var path in new[] { "Assets/F/T.png", "Assets/F/U.png", "Assets/F/M.mat", "Assets/F/A.unity", "Assets/F/AW.unity", "Assets/F/B.unity", "Assets/F/C.unity" })
                _world.Put(path);
            _a = _world.Root("A", "Full", "Assets/F/A.unity", "Assets/F/T.png");
            _aw = _world.Root("A", "Whitebox", "Assets/F/AW.unity", "Assets/F/T.png");
            _b = _world.Root("B", "Full", "Assets/F/B.unity", "Assets/F/T.png");
            _c = _world.Root("C", "Full", "Assets/F/C.unity", "Assets/F/M.mat", "Assets/F/U.png");
        }

        private OverlayPlanWorld.BaseManifest Base(int recordVersion = 1) => _world.Publish(new[] { _a, _b, _c }, recordVersion);
        private ContentOverlayPlan PlanLocal(OverlayPlanWorld.BaseManifest baseManifest, IEnumerable<string>? supplied = null)
            => _world.Plan(baseManifest, new[] { _a, _b, _c }, new[] { _aw }, supplied);

        private static string[] Edits(ContentOverlayPlan plan) => plan.Edits.Select(x => x.Kind + ":" + x.Path).ToArray();
        private static string[] Overlay(ContentOverlayPlan plan) => plan.OverlayRoots.Select(x => x.Root.LogicalKey + "/" + x.Root.StableKey.Split('-').Last()).ToArray();
        private static string[] Unbuildable(ContentOverlayPlan plan) => plan.Unbuildable.Select(x => x.Root.LogicalKey + ":" + x.Reason).ToArray();
        private static string[] Supplied(ContentOverlayPlan plan) => plan.Supplied.Select(x => x.Root.LogicalKey + "/" + x.Root.Representation).ToArray();

        // ─── AC2: 編集の検出 ───

        [Test]
        public void Detect_ChangedMetaOnlyAddedMovedAndMovedEdited_AllFromTheSameInput()
        {
            var baseManifest = Base();
            _world.Put("Assets/F/N.png");
            var localC = _world.Root("C", "Full", "Assets/F/C.unity", "Assets/F/M.mat", "Assets/F/U.png", "Assets/F/N.png");
            _world.Edit("Assets/F/A.unity", "v2");               // 内容の変更
            _world.EditMeta("Assets/F/U.png");                    // .meta だけの変更
            _world.Move("Assets/F/M.mat", "Assets/G/M.mat");      // 移動
            _world.Move("Assets/F/T.png", "Assets/G/T.png");      // 移動して編集
            _world.Edit("Assets/G/T.png", "v2");
            var plan = _world.Plan(baseManifest, new[] { _a, _b, localC }, new[] { _aw });
            Assert.That(Edits(plan), Is.EquivalentTo(new[]
            {
                "Changed:Assets/F/A.unity", "Changed:Assets/F/U.png", "Added:Assets/F/N.png",
                "Moved:Assets/G/M.mat", "Moved:Assets/G/T.png", "Changed:Assets/G/T.png"
            }));
            Assert.That(plan.Edits.Single(x => x.Kind == ContentOverlayEditKind.Moved && x.Path == "Assets/G/T.png").BasePath, Is.EqualTo("Assets/F/T.png"));
            Assert.That(plan.Edits.Where(x => x.Kind != ContentOverlayEditKind.Added).All(x => x.Guid != null), Is.True, "記録のある base は GUID で突き合わせる");
        }

        [Test]
        public void Detect_MissingAssetDoesNotHideOtherEdits_AndIsNotAnEdit()
        {
            var baseManifest = Base();
            _world.Remove("Assets/F/C.unity");
            _world.Edit("Assets/F/T.png", "v2");
            Assert.That(Edits(PlanLocal(baseManifest)), Is.EqualTo(new[] { "Changed:Assets/F/T.png" }));
        }

        [TestCase(1)]
        [TestCase(0)]
        public void Detect_CaseOnlyPathDifference_IsNotAnEdit(int recordVersion)
        {
            var baseManifest = Base(recordVersion);
            _world.Move("Assets/F/T.png", "Assets/F/t.png");
            Assert.That(PlanLocal(baseManifest).Edits, Is.Empty);
        }

        [Test]
        public void Detect_WithoutRecord_ComparesByPath()
        {
            var baseManifest = Base(recordVersion: 0);
            _world.Put("Assets/F/N.png");
            var localC = _world.Root("C", "Full", "Assets/F/C.unity", "Assets/F/M.mat", "Assets/F/U.png", "Assets/F/N.png");
            _world.Edit("Assets/F/T.png", "v2");
            _world.EditMeta("Assets/F/U.png");
            _world.Move("Assets/F/M.mat", "Assets/G/M.mat");
            var plan = _world.Plan(baseManifest, new[] { _a, _b, localC }, new[] { _aw });
            Assert.That(Edits(plan), Is.EquivalentTo(new[]
                { "Changed:Assets/F/T.png", "Changed:Assets/F/U.png", "Added:Assets/F/N.png", "Added:Assets/G/M.mat" }), "移動は path の比較では追加に見える");
            Assert.That(plan.Edits.All(x => x.Guid == null), Is.True);
        }

        [TestCase(1)]
        [TestCase(0)]
        public void Detect_FileOnlyInAnExcludedCandidatesClosure_IsNotAnEdit(int recordVersion)
        {
            var baseManifest = Base(recordVersion);
            _world.Edit("Assets/F/AW.unity", "v2");
            var plan = PlanLocal(baseManifest);
            Assert.That(plan.Edits, Is.Empty);
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.NotRequired));
        }

        // ─── AC4: 分類 ───

        [Test]
        public void Plan_SharedEdit_PutsEveryRootWhoseClosureHasItIntoTheOverlay()
        {
            var baseManifest = Base();
            _world.Edit("Assets/F/T.png", "v2");
            var plan = PlanLocal(baseManifest);
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.BuildRequired));
            Assert.That(Overlay(plan), Is.EqualTo(new[] { "A/Full", "B/Full" }));
            Assert.That(plan.OverlayRoots.All(x => x.Edits.SequenceEqual(new[] { "Assets/F/T.png" })), Is.True);
            Assert.That(plan.Unbuildable, Is.Empty);
            Assert.That(plan.Key, Is.Not.Null.And.Length.EqualTo(64));
            Assert.That(plan.BaseIdentity.ManifestDigest, Is.EqualTo(baseManifest.Digest));
        }

        [Test]
        public void Plan_RootFileAbsent_IsUnbuildableEvenWhenItsKeyIsSupplied()
        {
            var baseManifest = Base();
            _world.Remove("Assets/F/B.unity");
            _world.Edit("Assets/F/T.png", "v2");
            var plan = PlanLocal(baseManifest, supplied: new[] { "B" });
            Assert.That(Unbuildable(plan), Is.EqualTo(new[] { "B:SourceAbsent" }));
            Assert.That(plan.Supplied, Is.Empty);
            var b = plan.Unbuildable.Single();
            Assert.That(b.Edits, Is.EqualTo(new[] { "Assets/F/T.png" }));
            Assert.That(b.MissingFiles, Is.EqualTo(new[] { "Assets/F/B.unity" }), "root の GUID が解決しない時は記録の path で補う");
            Assert.That(b.Root.Kind, Is.EqualTo("Scene"), "kind は記録から取る");
            Assert.That(Overlay(plan), Is.EqualTo(new[] { "A/Full" }));
        }

        [Test]
        public void Plan_SuppliedKey_AppliesToEveryRepresentationOfTheSceneNode_ButNotToAttachedAssets()
        {
            _world.Put("Assets/F/P.prefab");
            var prop = _world.Root("A:prop", "Full", "Assets/F/P.prefab", "Assets/F/T.png");
            var baseManifest = _world.Publish(new[] { _a, _aw, _b, prop });
            _world.Edit("Assets/F/T.png", "v2");
            var plan = _world.Plan(baseManifest, new[] { _a, _aw, _b, prop }, null, supplied: new[] { "A" });
            Assert.That(Supplied(plan), Is.EqualTo(new[] { "A/Full", "A/Whitebox" }));
            Assert.That(Overlay(plan), Is.EqualTo(new[] { "A:prop/Full", "B/Full" }));
        }

        [Test]
        public void Plan_SuppliedSceneWithMissingDependency_IsSupplied_NotUnbuildable()
        {
            var baseManifest = Base();
            _world.Remove("Assets/F/M.mat");
            _world.Edit("Assets/F/U.png", "v2");
            var plan = PlanLocal(baseManifest, supplied: new[] { "C" });
            Assert.That(Supplied(plan), Is.EqualTo(new[] { "C/Full" }));
            Assert.That(plan.Unbuildable, Is.Empty);
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.NotRequired));
        }

        [Test]
        public void Plan_RecordAssetUnresolvedLocally_MakesTheRootSourceAbsent_EvenThoughUnityReturnsASmallerClosure()
        {
            // material M を退かすと Unity は C の依存に M を返さない（欠けの記録が出ず、手元の閉包が小さく見えるだけ）。記録の閉包で欠けを見つける。
            var baseManifest = Base();
            _world.Remove("Assets/F/M.mat");
            _world.Edit("Assets/F/U.png", "v2");
            var plan = PlanLocal(baseManifest);
            Assert.That(Unbuildable(plan), Is.EqualTo(new[] { "C:SourceAbsent" }));
            Assert.That(plan.Unbuildable.Single().Edits, Is.EqualTo(new[] { "Assets/F/U.png" }));
            Assert.That(plan.Unbuildable.Single().MissingFiles, Is.EqualTo(new[] { "Assets/F/M.mat" }));
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.UnbuildableOnly));
        }

        [Test]
        public void Plan_MovedAndEditedAsset_HitsTheRecordClosureOfASourceAbsentRoot()
        {
            var baseManifest = Base();
            _world.Remove("Assets/F/B.unity");
            _world.Move("Assets/F/T.png", "Assets/G/T.png");
            _world.Edit("Assets/G/T.png", "v2");
            var plan = PlanLocal(baseManifest);
            Assert.That(Unbuildable(plan), Is.EqualTo(new[] { "B:SourceAbsent" }));
            Assert.That(plan.Unbuildable.Single().Edits, Is.EqualTo(new[] { "Assets/G/T.png" }));
            Assert.That(Overlay(plan), Is.EqualTo(new[] { "A/Full" }));
        }

        [Test]
        public void Plan_RecordRootMissingFromLocalSelection_WithEdit_IsNotInLocalSelection()
        {
            var baseManifest = Base();
            _world.Edit("Assets/F/U.png", "v2");
            var plan = _world.Plan(baseManifest, new[] { _a, _b }, new[] { _aw });
            Assert.That(Unbuildable(plan), Is.EqualTo(new[] { "C:NotInLocalSelection" }));
            Assert.That(plan.Unbuildable.Single().Root.StableKey, Is.Null);
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.UnbuildableOnly));
        }

        [TestCase(0, ContentOverlayUnbuildableReason.RecordMissing)]
        [TestCase(2, ContentOverlayUnbuildableReason.RecordUnsupported)]
        [TestCase(-1, ContentOverlayUnbuildableReason.RecordInvalid)]
        public void Plan_WithoutUsableRecord_EveryAbsentSelectedRootIsUnbuildable_EvenWithNoEdits(int recordVersion, ContentOverlayUnbuildableReason reason)
        {
            var baseManifest = Base(recordVersion);
            _world.Remove("Assets/F/B.unity");
            var plan = PlanLocal(baseManifest);
            Assert.That(plan.Edits, Is.Empty);
            Assert.That(Unbuildable(plan), Is.EqualTo(new[] { "B:" + reason }));
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.UnbuildableOnly), "「上書き不要・作り直せない root なし」を返さない");
        }

        [Test]
        public void Plan_WithoutRecord_RootWhoseDependencyUnityReportsMissing_IsUnbuildable()
        {
            var baseManifest = Base(recordVersion: 0);
            _world.ReportMissingDependencies = true;
            _world.Remove("Assets/F/M.mat");
            var plan = PlanLocal(baseManifest);
            Assert.That(Unbuildable(plan), Is.EqualTo(new[] { "C:RecordMissing" }));
            Assert.That(plan.Unbuildable.Single().MissingFiles, Is.EqualTo(new[] { "Assets/F/M.mat" }));
        }

        [TestCase(1)]
        [TestCase(0)]
        [TestCase(2)]
        [TestCase(-1)]
        public void Plan_FullCheckout_SameAnswerWithOrWithoutUsableRecord(int recordVersion)
        {
            var baseManifest = Base(recordVersion);
            _world.Edit("Assets/F/T.png", "v2");
            var plan = PlanLocal(baseManifest);
            Assert.That(Overlay(plan), Is.EqualTo(new[] { "A/Full", "B/Full" }));
            Assert.That(plan.Unbuildable, Is.Empty);
        }

        [Test]
        public void Plan_RootAddedLocally_GoesToOverlayWithoutEdits_OrIsNotInBaseWhenItsSourceIsAbsent()
        {
            var baseManifest = Base();
            _world.Put("Assets/F/D.unity");
            var d = _world.Root("D", "Full", "Assets/F/D.unity", "Assets/F/T.png");
            var plan = _world.Plan(baseManifest, new[] { _a, _b, _c, d }, new[] { _aw });
            Assert.That(Overlay(plan), Is.EqualTo(new[] { "D/Full" }));
            Assert.That(plan.OverlayRoots.Single().NotInBase, Is.True);

            _world.Remove("Assets/F/D.unity");
            plan = _world.Plan(baseManifest, new[] { _a, _b, _c, d }, new[] { _aw });
            Assert.That(Unbuildable(plan), Is.EqualTo(new[] { "D:NotInBase" }));
        }

        [Test]
        public void Plan_WithoutRecord_RootAddedLocally_IsNotInBase_AndKeepsItsNewFileEdit()
        {
            // D は base の索引に無いので、記録が無くても base に無い root と分かる（記録の「あり」と同じ NotInBase の印）。
            var baseManifest = Base(recordVersion: 0);
            _world.Put("Assets/F/D.unity");
            var d = _world.Root("D", "Full", "Assets/F/D.unity", "Assets/F/T.png");
            var plan = _world.Plan(baseManifest, new[] { _a, _b, _c, d }, new[] { _aw });
            Assert.That(Overlay(plan), Is.EqualTo(new[] { "D/Full" }));
            Assert.That(plan.OverlayRoots.Single().NotInBase, Is.True);
            Assert.That(Edits(plan), Is.EqualTo(new[] { "Added:Assets/F/D.unity" }));
        }

        // ─── 記録の無い base で base の root の一覧（索引）を使う見分け ───
        // D は base に既にある file だけを指す root（root の file は C の依存の material M、依存は texture U）。base の索引に無く、編集は 0 件。

        private OverlayPlanWorld.RootDef ExistingAssetRootD(params string[] extraDeps)
            => _world.Root("D", "Full", "Assets/F/M.mat", new[] { "Assets/F/U.png" }.Concat(extraDeps).ToArray());

        // 索引の entry を落として bytes と digest を作り直す（閉包の記録の版 0 の base なので、記録の root とは食い違わない）。
        private static OverlayPlanWorld.BaseManifest WithoutIndexEntries(OverlayPlanWorld.BaseManifest baseManifest, Func<ContentTransportIndexEntry, bool> drop)
        {
            baseManifest.Manifest.index.entries = baseManifest.Manifest.index.entries.Where(x => !drop(x)).ToArray();
            return baseManifest.Refresh();
        }

        [TestCase(0)]
        [TestCase(2)]
        [TestCase(-1)]
        public void Plan_WithoutUsableRecord_RootNotInTheBaseIndex_EntersTheOverlayWithoutEdits(int recordVersion)
        {
            var baseManifest = Base(recordVersion);
            var d = ExistingAssetRootD();
            var plan = _world.Plan(baseManifest, new[] { _a, _b, _c, d }, new[] { _aw });
            Assert.That(plan.Edits, Is.Empty, "前提: D の閉包は全て base の sourceFiles と同じ");
            Assert.That(Overlay(plan), Is.EqualTo(new[] { "D/Full" }));
            Assert.That(plan.OverlayRoots.Single().NotInBase, Is.True);
            Assert.That(plan.OverlayRoots.Single().Edits, Is.Empty);
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.BuildRequired));
        }

        [TestCase(0, false)]
        [TestCase(2, false)]
        [TestCase(-1, false)]
        [TestCase(0, true)]
        [TestCase(2, true)]
        [TestCase(-1, true)]
        public void Plan_WithoutUsableRecord_AbsentRootNotInTheBaseIndex_IsNotInBase(int recordVersion, bool onlyItsOwnDependencyMissing)
        {
            // D 専用の依存 E は A・B・C の閉包に無いので base の sourceFiles にも無い。
            _world.Put("Assets/F/E.png");
            var baseManifest = Base(recordVersion);
            var d = ExistingAssetRootD("Assets/F/E.png");
            if (onlyItsOwnDependencyMissing)
            {
                _world.ReportMissingDependencies = true;
                _world.Remove("Assets/F/E.png");
            }
            else _world.Remove("Assets/F/M.mat");
            var plan = _world.Plan(baseManifest, new[] { _a, _b, _c, d }, new[] { _aw });
            Assert.That(Unbuildable(plan), Is.EqualTo(new[] { "D:" + ContentOverlayUnbuildableReason.NotInBase }));
            Assert.That(plan.OverlayRoots, Is.Empty);
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.UnbuildableOnly));
        }

        [TestCase(0)]
        [TestCase(2)]
        public void Plan_WithoutRecordAndWithoutUsableIndex_GivesTheSameAnswerAsBefore(int indexVersion)
        {
            var baseManifest = _world.Publish(new[] { _a, _b, _c }, recordVersion: 0, indexVersion: indexVersion);
            var d = ExistingAssetRootD();
            var plan = _world.Plan(baseManifest, new[] { _a, _b, _c, d }, new[] { _aw });
            Assert.That(plan.OverlayRoots, Is.Empty, "一覧が無いので base に無いと決めない（既知の制約のまま）");
            Assert.That(plan.Unbuildable, Is.Empty);
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.NotRequired));

            _world.Remove("Assets/F/M.mat");
            plan = _world.Plan(baseManifest, new[] { _a, _b, _c, d }, new[] { _aw });
            Assert.That(Unbuildable(plan), Is.EqualTo(new[] { "D:" + ContentOverlayUnbuildableReason.RecordMissing }));
        }

        [Test]
        public void Plan_WithRecord_RootWithTheSameEntryButAnotherGuid_IsStillNotInBase()
        {
            // 記録の root B と logical key・kind・表現が同じで、root の GUID だけが違う（root の file は A の Scene）。索引は GUID を持たないので
            // 一覧で決めると「base にある」になるが、記録の「あり」は記録の root の集合（GUID まで比べる）で決める。
            var baseManifest = Base();
            var otherB = _world.Root("B", "Full", "Assets/F/A.unity", "Assets/F/T.png");
            var plan = _world.Plan(baseManifest, new[] { otherB, _c });
            Assert.That(plan.Edits, Is.Empty);
            Assert.That(Overlay(plan), Is.EqualTo(new[] { "B/Full" }));
            Assert.That(plan.OverlayRoots.Single().NotInBase, Is.True);
        }

        [Test]
        public void Plan_WithoutRecord_RootWhoseKindIsUnknown_IsComparedByLogicalKeyAndRepresentation()
        {
            var baseManifest = Base(recordVersion: 0);
            _world.Remove("Assets/F/B.unity");
            var plan = PlanLocal(baseManifest);
            Assert.That(Unbuildable(plan), Is.EqualTo(new[] { "B:" + ContentOverlayUnbuildableReason.RecordMissing }));
            Assert.That(plan.Unbuildable.Single().Root.Kind, Is.Empty, "前提: root の GUID が解決せず記録も無いので kind は分からない");

            var z = _world.Root("Z", "Full", "Assets/F/Z.unity");
            plan = _world.Plan(baseManifest, new[] { _a, _c, z }, new[] { _aw });
            Assert.That(Unbuildable(plan), Is.EqualTo(new[] { "Z:" + ContentOverlayUnbuildableReason.NotInBase }));
            Assert.That(plan.Unbuildable.Single().Root.Kind, Is.Empty);
        }

        [Test]
        public void Plan_WithoutRecord_UntaggedIndexEntry_IsTheSameRootAsLocalFull()
        {
            // 旧 build の未タグの entry（表現 ""）。実行時の解決は "" と Full を同じに扱う。
            var baseManifest = Base(recordVersion: 0);
            foreach (var entry in baseManifest.Manifest.index.entries.Where(x => x.logicalKey == "B")) entry.representation = "";
            baseManifest.Refresh();

            var plan = PlanLocal(baseManifest);
            Assert.That(plan.OverlayRoots, Is.Empty, "B は base にあるので、編集が無ければ上書きに入らない");
            Assert.That(plan.Unbuildable, Is.Empty);

            _world.Remove("Assets/F/B.unity");
            plan = PlanLocal(baseManifest);
            Assert.That(Unbuildable(plan), Is.EqualTo(new[] { "B:" + ContentOverlayUnbuildableReason.RecordMissing }));
        }

        // base は A の Full と Whitebox の両方の file を sourceFiles に持つが、索引には A の Full だけを残す（手元は A を Whitebox でも宣言する）。
        private OverlayPlanWorld.BaseManifest BaseWithoutWhiteboxEntry(bool dropFullToo = false)
            => WithoutIndexEntries(_world.Publish(new[] { _a, _aw, _b, _c }, recordVersion: 0),
                x => x.logicalKey == "A" && (dropFullToo || x.representation == "Whitebox"));

        [Test]
        public void Plan_WithoutRecord_RootResolvableOnlyByFullFallback_EntersTheOverlayWithoutEdits()
        {
            var baseManifest = BaseWithoutWhiteboxEntry();
            var plan = _world.Plan(baseManifest, new[] { _a, _aw, _b, _c });
            Assert.That(plan.Edits, Is.Empty);
            Assert.That(Overlay(plan), Is.EqualTo(new[] { "A/Whitebox" }), "base に完全一致の entry が無いので、作れる Whitebox を base の Full で済ませない");
            Assert.That(plan.OverlayRoots.Single().NotInBase, Is.True);
            Assert.That(plan.Unbuildable, Is.Empty);
        }

        [TestCase(false, true, ContentOverlayUnbuildableReason.RecordMissing)]
        [TestCase(true, true, ContentOverlayUnbuildableReason.RecordMissing)]
        [TestCase(false, false, ContentOverlayUnbuildableReason.NotInBase)]
        [TestCase(true, false, ContentOverlayUnbuildableReason.NotInBase)]
        public void Plan_WithoutRecord_AbsentRoot_IsNotInBaseOnlyWithoutAFullFallbackEntry(bool rootFileAbsent, bool indexHasFull,
            ContentOverlayUnbuildableReason reason)
        {
            // rootFileAbsent が偽なら Whitebox 専用の依存 E だけが欠けて Unity がその path を返す（kind が分かる）、真なら root の file が無い（kind が分からない）。
            // 索引に A の entry が無い case では A/Full の root の file も消す（A/Full は宣言にあるが上書きに入らず、base にも上書きにも A の Full が無い）。
            _world.Put("Assets/F/E.png");
            var baseManifest = BaseWithoutWhiteboxEntry(dropFullToo: !indexHasFull);
            var aw = _world.Root("A", "Whitebox", "Assets/F/AW.unity", "Assets/F/T.png", "Assets/F/E.png");
            if (!indexHasFull) _world.Remove("Assets/F/A.unity");
            if (rootFileAbsent) _world.Remove("Assets/F/AW.unity");
            else
            {
                _world.ReportMissingDependencies = true;
                _world.Remove("Assets/F/E.png");
            }
            var plan = _world.Plan(baseManifest, new[] { _a, aw, _b, _c });
            var whitebox = plan.Unbuildable.Where(x => x.Root.Representation == "Whitebox").ToArray();
            Assert.That(whitebox.Select(x => x.Root.LogicalKey + ":" + x.Reason), Is.EqualTo(new[] { "A:" + reason }));
            Assert.That(whitebox.Single().Root.Kind, Is.EqualTo(rootFileAbsent ? "" : "Scene"));
            Assert.That(plan.OverlayRoots.Where(x => x.Root.LogicalKey == "A"), Is.Empty, "前提: 上書きに A の root は無い");
        }

        // 索引から A の entry を全て落とした base（記録の版は引数）。extra は base の build に含める root（sourceFiles に入る）。
        private OverlayPlanWorld.BaseManifest BaseWithoutAnyAEntry(int recordVersion, params OverlayPlanWorld.RootDef[] extra)
            => WithoutIndexEntries(_world.Publish(new[] { _a, _aw, _b, _c }.Concat(extra), recordVersion), x => x.logicalKey == "A");

        // 索引に A の entry が無く、A/Full は source が揃って上書きに入る。A の Full でない別の表現の root W が欠けても、実行時は上書きの A/Full へ
        // fallback して載るので、理由は記録の無いことによる理由のまま。Blockout は stable key が A/Full より ordinal で前に来る（LocalRoots で先に見る）。
        [TestCase("Whitebox", false, 0, ContentOverlayUnbuildableReason.RecordMissing)]
        [TestCase("Whitebox", true, 0, ContentOverlayUnbuildableReason.RecordMissing)]
        [TestCase("Blockout", false, 0, ContentOverlayUnbuildableReason.RecordMissing)]
        [TestCase("Blockout", true, 0, ContentOverlayUnbuildableReason.RecordMissing)]
        [TestCase("Whitebox", false, 2, ContentOverlayUnbuildableReason.RecordUnsupported)]
        [TestCase("Whitebox", false, -1, ContentOverlayUnbuildableReason.RecordInvalid)]
        public void Plan_WithoutRecord_AbsentRootThatFallsBackToAFullInTheOverlay_KeepsTheRecordReason(string representation, bool rootFileAbsent,
            int recordVersion, ContentOverlayUnbuildableReason reason)
        {
            _world.Put("Assets/F/E.png");
            _world.Put("Assets/F/AB.unity");
            var baseManifest = BaseWithoutAnyAEntry(recordVersion);
            var rootPath = representation == "Whitebox" ? "Assets/F/AW.unity" : "Assets/F/AB.unity";
            var w = _world.Root("A", representation, rootPath, "Assets/F/T.png", "Assets/F/E.png");
            if (rootFileAbsent) _world.Remove(rootPath);
            else
            {
                _world.ReportMissingDependencies = true;
                _world.Remove("Assets/F/E.png");
            }
            var plan = _world.Plan(baseManifest, new[] { _a, w, _b, _c });
            Assert.That(Overlay(plan), Is.EqualTo(new[] { "A/Full" }), "A/Full は索引に完全一致が無いので、編集が無くても上書きに入る");
            Assert.That(plan.OverlayRoots.Single().NotInBase, Is.True);
            Assert.That(plan.OverlayRoots.Single().Edits, Is.Empty);
            Assert.That(Unbuildable(plan), Is.EqualTo(new[] { "A:" + reason }));
            Assert.That(plan.Unbuildable.Single().Root.Representation, Is.EqualTo(representation));
            Assert.That(plan.Unbuildable.Single().Root.Kind, Is.EqualTo(rootFileAbsent ? "" : "Scene"));
        }

        // 索引に A の entry が無く、上書きに入る A の root が、A/Whitebox の要求の fallback 先にならない（Full でない表現、または kind の違う Full）。
        // 実行時は上書きにも base にも要求の表現と kind の合う Full が無いので、欠けた A/Whitebox（kind が分かる）は要求で失敗する。
        [TestCase(false)]
        [TestCase(true)]
        public void Plan_WithoutRecord_AbsentRoot_IsNotInBase_WhenTheOverlayHasNoFullOfItsKind(bool otherKindFull)
        {
            _world.Put("Assets/F/E.png");
            _world.Put("Assets/F/AB.unity");
            var blockout = _world.Root("A", "Blockout", "Assets/F/AB.unity", "Assets/F/T.png");
            var objectFull = _world.Root("A", "Full", "Assets/F/M.mat", "Assets/F/U.png");
            var baseManifest = BaseWithoutAnyAEntry(0, blockout);
            var aw = _world.Root("A", "Whitebox", "Assets/F/AW.unity", "Assets/F/T.png", "Assets/F/E.png");
            _world.ReportMissingDependencies = true;
            _world.Remove("Assets/F/E.png");
            var plan = _world.Plan(baseManifest, new[] { otherKindFull ? objectFull : blockout, aw, _b, _c });
            Assert.That(plan.Edits, Is.Empty, "前提: 上書きに入る A の root は source が揃い、編集が無い");
            Assert.That(Overlay(plan), Is.EqualTo(new[] { otherKindFull ? "A/Full" : "A/Blockout" }));
            Assert.That(Unbuildable(plan), Is.EqualTo(new[] { "A:" + ContentOverlayUnbuildableReason.NotInBase }));
            Assert.That(plan.Unbuildable.Single().Root.Representation, Is.EqualTo("Whitebox"));
            Assert.That(plan.Unbuildable.Single().Root.Kind, Is.EqualTo("Scene"));
        }

        [TestCase("NoEdits")]
        [TestCase("OwnDependencyMissing")]
        [TestCase("RootFileAbsent")]
        public void Plan_WithoutRecord_SuppliedSceneNotInTheBaseIndex_KeepsTheClassificationOrder(string localState)
        {
            _world.Put("Assets/F/S.unity");
            _world.Put("Assets/F/E.png");
            var s = _world.Root("S", "Full", "Assets/F/S.unity", "Assets/F/T.png", "Assets/F/E.png");
            // S の file は base の sourceFiles にあるが、索引に S の entry は無い。
            var baseManifest = WithoutIndexEntries(_world.Publish(new[] { _a, _b, _c, s }, recordVersion: 0), x => x.logicalKey == "S");
            if (localState == "OwnDependencyMissing")
            {
                _world.ReportMissingDependencies = true;
                _world.Remove("Assets/F/E.png");
            }
            else if (localState == "RootFileAbsent") _world.Remove("Assets/F/S.unity");
            var plan = _world.Plan(baseManifest, new[] { _a, _b, _c, s }, null, supplied: new[] { "S" });
            if (localState == "RootFileAbsent")
            {
                Assert.That(Unbuildable(plan), Is.EqualTo(new[] { "S:" + ContentOverlayUnbuildableReason.NotInBase }), "root の file が無ければ他の供給元に逃がさない");
                Assert.That(plan.Supplied, Is.Empty);
            }
            else
            {
                Assert.That(Supplied(plan), Is.EqualTo(new[] { "S/Full" }));
                Assert.That(plan.Unbuildable, Is.Empty);
            }
            Assert.That(plan.OverlayRoots, Is.Empty);
        }

        [Test]
        public void Plan_SameEditOnSuppliedSceneAndSourceAbsentRoot_IsUnbuildableOnly_AndKeepsTheSuppliedScene()
        {
            var baseManifest = Base();
            _world.Remove("Assets/F/B.unity");
            _world.Edit("Assets/F/T.png", "v2");
            var plan = PlanLocal(baseManifest, supplied: new[] { "A" });
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.UnbuildableOnly));
            Assert.That(Supplied(plan), Is.EqualTo(new[] { "A/Full" }));
            Assert.That(Unbuildable(plan), Is.EqualTo(new[] { "B:SourceAbsent" }));
            Assert.That(plan.Key, Is.Null);
        }

        [Test]
        public void Plan_AllEditedRootsSupplied_IsNotRequired_AndKeepsTheSuppliedRoots()
        {
            var baseManifest = Base();
            _world.Edit("Assets/F/T.png", "v2");
            var plan = PlanLocal(baseManifest, supplied: new[] { "A", "B" });
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.NotRequired));
            Assert.That(Supplied(plan), Is.EqualTo(new[] { "A/Full", "B/Full" }));
        }

        [Test]
        public void Plan_SourceAbsentRootWithoutEditsInItsRecordClosure_AppearsNowhere()
        {
            var baseManifest = Base();
            _world.Remove("Assets/F/B.unity");
            _world.Remove("Assets/F/M.mat");
            var plan = PlanLocal(baseManifest);
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.NotRequired));
            Assert.That(plan.Unbuildable, Is.Empty);
            Assert.That(plan.Supplied, Is.Empty);
        }

        [Test]
        public void Plan_SelectedRootWithNeitherClosureNorAbsence_Throws()
        {
            // 合成が欠けの記録を落とした snapshot（閉包の無い selected の root が黙って通らない）。
            var baseManifest = Base();
            _world.Remove("Assets/F/B.unity");
            var (plan, snapshot) = _world.Select(new[] { _a, _b, _c }, new[] { _aw });
            var dropped = new BuildMaterializationSnapshot(snapshot.Candidates,
                snapshot.Candidates.ToDictionary(x => x.StableKey, x => (IReadOnlyList<BuildTag>)snapshot.TagProviders.SelectMany(p => p.GetTags(x)).ToList()),
                snapshot.Requirements, snapshot.Dependencies);
            Assert.Throws<ArgumentException>(() => _world.PlanWith(baseManifest, plan, dropped));
        }

        [TestCase("TooLarge")]
        [TestCase("DigestMismatch")]
        [TestCase("NotJson")]
        [TestCase("ContentSetMismatch")]
        [TestCase("RevisionMismatch")]
        [TestCase("TargetMismatch")]
        public void Plan_BaseManifestThatDoesNotMatchTheInstall_ThrowsInsteadOfClassifying(string mismatch)
        {
            var baseManifest = Base();
            _world.Edit("Assets/F/T.png", "v2");
            switch (mismatch)
            {
                case "TooLarge": { var big = new byte[4 * 1024 * 1024 + 1]; baseManifest.SetBytes(big, OverlayPlanWorld.Sha(big)); break; }
                case "DigestMismatch": baseManifest.SetBytes(baseManifest.Bytes, new string('0', 64)); break;
                case "NotJson": { var bytes = System.Text.Encoding.UTF8.GetBytes("not json"); baseManifest.SetBytes(bytes, OverlayPlanWorld.Sha(bytes)); break; }
                case "ContentSetMismatch": baseManifest.Manifest.contentSet = "other"; baseManifest.Refresh(); break;
                case "RevisionMismatch": baseManifest.Manifest.revision = "other"; baseManifest.Refresh(); break;
                case "TargetMismatch": baseManifest.Manifest.target = "other"; baseManifest.Refresh(); break;
            }
            Assert.Throws<InvalidOperationException>(() => PlanLocal(baseManifest));
        }

        // ─── 別名の共有ビルドを base に使えない理由（計画の結果に載る。分類は変わらない） ───

        private static BuildPurposeDeclaration Purpose(params string[] preference) => new("purpose", new[] { "A" },
            new BuildRequest(Array.Empty<BuildTag>()), new BuildRepresentationSelection(preference, BuildRepresentationMode.First));

        [TestCase(0, "Missing")]
        [TestCase(2, "Unsupported")]
        [TestCase(-1, "Invalid")]
        public void ClosureNotPresentWithoutEdits_IsReportedAsUnusableAliasedBase(int recordVersion, string state)
        {
            var plan = PlanLocal(Base(recordVersion));
            Assert.That(plan.OverlayRoots, Is.Empty);
            Assert.That(plan.Edits, Is.Empty, "編集が無い時も、記録の状態が分かる");
            Assert.That(plan.AliasedBaseProblems.Single(), Does.Contain("closure record").And.Contain(state));
            Assert.That(PlanLocal(Base()).AliasedBaseProblems, Is.Empty);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void StalePrimaryHidingLocalFull_IsReportedAsUnusableAliasedBase(bool edited)
        {
            // base は A の Full と Whitebox を持つ。手元は A の Whitebox の宣言を外したので、Whitebox を主値にする目的も A は Full で答える。
            var baseManifest = _world.Publish(new[] { _a, _aw, _b, _c });
            if (edited) _world.Edit("Assets/F/A.unity", "v2");
            var plan = _world.Plan(baseManifest, new[] { _a, _b, _c }, declaration: Purpose("Whitebox", "Full"));
            Assert.That(Overlay(plan), Is.EqualTo(edited ? new[] { "A/Full" } : Array.Empty<string>()));
            Assert.That(plan.AliasedBaseProblems.Single(), Does.Contain("'A'").And.Contain("Whitebox"));

            // 主値が Full の目的は Whitebox を要求しない。手元も A の Whitebox で答える目的は、同じ key を隠さない。
            Assert.That(_world.Plan(baseManifest, new[] { _a, _b, _c }, declaration: Purpose("Full")).AliasedBaseProblems, Is.Empty);
            Assert.That(_world.Plan(baseManifest, new[] { _aw, _b, _c }, new[] { _a }, declaration: Purpose("Whitebox", "Full")).AliasedBaseProblems, Is.Empty);
        }

        [Test]
        public void Plan_WritesNothing_AndNeverBuilds()
        {
            var baseManifest = Base();
            _world.Edit("Assets/F/T.png", "v2");
            var root = Path.Combine(Path.GetTempPath(), "osm-s34a-plan-" + Guid.NewGuid().ToString("N"));
            var plan = _world.Plan(baseManifest, new[] { _a, _b, _c }, new[] { _aw }, null, root);
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.BuildRequired));
            Assert.That(Directory.Exists(root), Is.False, "計画は成果物の root を作らない");
        }
    }
}
