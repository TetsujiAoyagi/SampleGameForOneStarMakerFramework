#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Tests.Editor.Build;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.Build.Units
{
    /// <summary>
    /// 単位に分けた base に上書きを重ねる計画（記録の和・上書きの要る単位・base の identity）。
    /// 世界は判定の合成 fixture と同じ形: common {ProbeState}、Boot {Boot, TexCommon}、Group {GroupData}、U1 {SceneU1, TexU1}、U2 {SceneU2, TexU2}。
    /// SceneU1・SceneU2 → TexCommon、GroupData・ProbeState → 同じ script、SceneU1 → X（root でない依存）。Boot は TexCommon を参照しない。
    /// 目的 build の manifest（<see cref="OverlayPlanWorld.Publish"/>）から、publisher の絞り方と同じ規則で単位の記録を作り（group は単位ごとに振る）、
    /// 目的 build に重ねる計画と同じ分類になることと、表の期待（S4-4b-4 の HANDOFF §5 の P-A〜P-G、R-A〜R-F。git の commit a492dd79 の docs/handoff/CONTENT_UNIT_OVERLAY.md。計画の method で算出しない）を確かめる。
    /// </summary>
    public sealed class ContentUnitOverlayPlannerTests
    {
        private const string Declaration = "fx-declaration";
        private static readonly string[] Bootstrap = { "common", "Boot" };
        // 索引の単位の並び（登録の順）は単位の木の親 → 子、同じ深さは名前の ordinal 順（ContentRevisionIndex）。Group と U2 が同じ深さ。
        private static readonly string[] AllUnits = { "common", "Boot", "Group", "U2", "U1" };

        private OverlayPlanWorld _world = null!;
        private OverlayPlanWorld.RootDef _probe = null!, _boot = null!, _texCommon = null!, _group = null!, _sceneU1 = null!, _texU1 = null!, _sceneU2 = null!, _texU2 = null!;
        private (string Name, string Parent, OverlayPlanWorld.RootDef[] Roots)[] _tree = null!;

        [SetUp]
        public void SetUp()
        {
            _world = new OverlayPlanWorld();
            foreach (var path in new[]
                     {
                         "Assets/Fx/Common/ProbeState.asset", "Assets/Fx/Common/Probe.cs", "Assets/Fx/Boot/Boot.unity", "Assets/Fx/Boot/TexCommon.png",
                         "Assets/Fx/Group/GroupData.asset", "Assets/Fx/U1/SceneU1.unity", "Assets/Fx/U1/TexU1.png", "Assets/Fx/U1/X.asset",
                         "Assets/Fx/U2/SceneU2.unity", "Assets/Fx/U2/TexU2.png",
                     })
                _world.Put(path);
            _probe = _world.Root("ProbeState", "Full", "Assets/Fx/Common/ProbeState.asset", "Assets/Fx/Common/Probe.cs");
            _boot = _world.Root("Boot", "Full", "Assets/Fx/Boot/Boot.unity");
            _texCommon = _world.Root("TexCommon", "Full", "Assets/Fx/Boot/TexCommon.png");
            _group = _world.Root("GroupData", "Full", "Assets/Fx/Group/GroupData.asset", "Assets/Fx/Common/Probe.cs");
            _sceneU1 = _world.Root("SceneU1", "Full", "Assets/Fx/U1/SceneU1.unity", "Assets/Fx/Boot/TexCommon.png", "Assets/Fx/U1/X.asset");
            _texU1 = _world.Root("TexU1", "Full", "Assets/Fx/U1/TexU1.png");
            _sceneU2 = _world.Root("SceneU2", "Full", "Assets/Fx/U2/SceneU2.unity", "Assets/Fx/Boot/TexCommon.png");
            _texU2 = _world.Root("TexU2", "Full", "Assets/Fx/U2/TexU2.png");
            _tree = new[]
            {
                ("common", "", new[] { _probe }), ("Boot", "common", new[] { _boot, _texCommon }), ("Group", "Boot", new[] { _group }),
                ("U1", "Group", new[] { _sceneU1, _texU1 }), ("U2", "Boot", new[] { _sceneU2, _texU2 }),
            };
        }

        private OverlayPlanWorld.RootDef[] BaseRoots => _tree.SelectMany(x => x.Roots).ToArray();

        // ─── 単位の記録を作る（publisher の StageDirectory と同じ絞り方。期待は計画の method で作らない） ───

        private sealed class UnitBase
        {
            internal UnitBase(ContentRevisionIndex index, List<KeyValuePair<string, byte[]?>> records, Dictionary<string, ContentTransportManifest> manifests)
            { Index = index; Records = records; Manifests = manifests; }
            internal ContentRevisionIndex Index { get; }
            internal List<KeyValuePair<string, byte[]?>> Records { get; }
            internal Dictionary<string, ContentTransportManifest> Manifests { get; }
        }

        /// <param name="rootsBeforeChange">
        /// 真なら索引の単位の root を <paramref name="change"/> の前の単位の記録の index から取る（記録の index だけを索引とずらす）。
        /// 偽なら変更の後の index から取る（publisher と同じく両者は一致する）。
        /// </param>
        private UnitBase Units(Action<string, ContentTransportManifest>? change = null, string planDigest = "", bool rootsBeforeChange = false)
        {
            var full = _world.Publish(BaseRoots).Manifest;
            var closures = ContentSourceClosureRecord.Read(full);
            Assert.That(closures.State, Is.EqualTo(ContentSourceClosureState.Present), closures.Detail);
            var manifests = new Dictionary<string, ContentTransportManifest>(StringComparer.Ordinal);
            var unitFiles = new List<ContentRevisionIndexUnitFile>();
            var records = new List<KeyValuePair<string, byte[]?>>();
            foreach (var (name, parent, roots) in _tree)
            {
                var keys = new HashSet<string>(roots.Select(r => r.LogicalKey), StringComparer.Ordinal);
                var unitRoots = closures.Roots.Where(r => keys.Contains(r.LogicalKey)).ToArray();
                var paths = new HashSet<string>(unitRoots.SelectMany(r => r.Assets).SelectMany(a => new[] { a.Path, a.Path + ".meta" }), StringComparer.Ordinal);
                var identity = ContentRevisionIndex.UnitIdentity(OverlayPlanWorld.Revision, name);
                var manifest = new ContentTransportManifest
                {
                    version = 1, product = full.product, contentSet = OverlayPlanWorld.ContentSet, revision = identity, target = full.target,
                    unityVersion = full.unityVersion, rootSchemaVersion = 2, playerConfigSchemaVersion = 1,
                    files = full.files, sourceFiles = full.sourceFiles.Where(f => paths.Contains(f.path)).ToArray(),
                    declaration = new ContentManifestDeclaration { name = Declaration, representation = "Full" },
                    index = new ContentTransportIndex { version = 1, entries = full.index.entries.Where(e => keys.Contains(e.logicalKey)).ToArray() },
                    sourceClosure = ContentSourceClosureRecord.Create(unitRoots),
                };
                var entriesBeforeChange = manifest.index.entries
                    .Select(e => new ContentTransportIndexEntry { logicalKey = e.logicalKey, kind = e.kind, representation = e.representation }).ToArray();
                change?.Invoke(name, manifest);
                manifests[name] = manifest;
                var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(manifest));
                records.Add(new KeyValuePair<string, byte[]?>(name, bytes));
                unitFiles.Add(new ContentRevisionIndexUnitFile
                {
                    name = name, parent = parent, identity = identity, manifestSha256 = OverlayPlanWorld.Sha(bytes), contentBytes = 1, buildMilliseconds = 1,
                    roots = (rootsBeforeChange ? entriesBeforeChange : manifest.index.entries).Select(e => new ContentTransportIndexEntry { logicalKey = e.logicalKey, kind = e.kind, representation = e.representation })
                        .ToArray(),
                });
            }
            var file = new ContentRevisionIndexFile
            {
                version = 1, contentSet = OverlayPlanWorld.ContentSet, revision = OverlayPlanWorld.Revision, target = full.target,
                unityVersion = full.unityVersion, rootSchemaVersion = 2, bootstrapUnit = "Boot",
                planDigest = string.IsNullOrEmpty(planDigest) ? new string('a', 64) : planDigest, units = unitFiles.ToArray(),
            };
            var indexBytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(file));
            var index = ContentRevisionIndex.Read(indexBytes, OverlayPlanWorld.Sha(indexBytes));
            Assert.That(index.IsValid, Is.True, index.Failure + ": " + index.Detail);
            // 記録は索引の単位の順で渡す（ContentUnitAcquisition.ReadUnitRecords と同じ順）。
            var ordered = index.Units.Select(u => records.Single(r => r.Key == u.Name)).ToList();
            return new UnitBase(index, ordered, manifests);
        }

        private ContentOverlayPlan PlanUnits(UnitBase unitBase, IEnumerable<OverlayPlanWorld.RootDef>? selected = null)
        {
            var (plan, snapshot) = _world.Select(selected ?? BaseRoots);
            return ContentOverlayPlanner.Plan(unitBase.Index, unitBase.Records,
                ContentOverlayPlanner.Input(plan, snapshot, Array.Empty<string>(), OverlayPlanWorld.OverlaySet, "unused-artifacts", null, null), _world.Local);
        }

        private ContentOverlayPlan PlanWhole(OverlayPlanWorld.BaseManifest whole, IEnumerable<OverlayPlanWorld.RootDef>? selected = null)
            => _world.Plan(whole, selected ?? BaseRoots);

        private static string[] Overlay(ContentOverlayPlan plan)
            => plan.OverlayRoots.Select(x => x.Root.LogicalKey + (x.NotInBase ? "(NotInBase)" : "")).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        private static string[] Unbuildable(ContentOverlayPlan plan)
            => plan.Unbuildable.Select(x => x.Root.LogicalKey + ":" + x.Reason).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        // key の値は計画の欄そのもの（test は値を作り直さない）。
        private static string? Value(ContentOverlayPlan plan) => plan.UnitOverlayBaseUnitsValue;

        private static void AssertSameClassification(ContentOverlayPlan units, ContentOverlayPlan whole)
        {
            Assert.That(units.State, Is.EqualTo(whole.State), "計画の状態が目的 build と同じ");
            Assert.That(Overlay(units), Is.EqualTo(Overlay(whole)), "上書きの root（NotInBase の印を含む）が目的 build と同じ");
            Assert.That(Unbuildable(units), Is.EqualTo(Unbuildable(whole)), "作り直せない root と理由が目的 build と同じ");
        }

        // ─── AC-P1・AC-P3: 合成の場合 ───

        [Test]
        public void PA_NoEdit_NotRequired_AndNoRequiredUnits()
        {
            var unitBase = Units();
            var whole = _world.Publish(BaseRoots);

            var plan = PlanUnits(unitBase);

            AssertSameClassification(plan, PlanWhole(whole));
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.NotRequired));
            Assert.That(Overlay(plan), Is.Empty);
            Assert.That(Unbuildable(plan), Is.Empty);
            Assert.That(plan.RequiredBaseUnits, Is.Null, "R-C: 上書きを作らない計画は起動の組を出さない");
            Assert.That(Value(plan), Is.Null, "R-C: key を置かない");
        }

        [Test]
        public void PB_RA_TexU1Changed_OverlayHasTexU1_AndRequiredUnitsEndWithU1()
        {
            var unitBase = Units();
            var whole = _world.Publish(BaseRoots);
            _world.Edit("Assets/Fx/U1/TexU1.png", "v2");

            var plan = PlanUnits(unitBase);

            AssertSameClassification(plan, PlanWhole(whole));
            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.BuildRequired));
            Assert.That(Overlay(plan), Is.EqualTo(new[] { "TexU1" }), "1 つの単位の記録だけを読むと他の単位の root が NotInBase で入る");
            Assert.That(Unbuildable(plan), Is.Empty);
            Assert.That(plan.RequiredBaseUnits, Is.EqualTo(new[] { "common", "Boot", "Group", "U1" }));
            Assert.That(Value(plan), Is.EqualTo("common,Boot,Group,U1"));
        }

        [Test]
        public void PC_TexCommonChanged_OverlayHasTexCommonAndBothScenes()
        {
            var unitBase = Units();
            var whole = _world.Publish(BaseRoots);
            _world.Edit("Assets/Fx/Boot/TexCommon.png", "v2");

            var plan = PlanUnits(unitBase);

            AssertSameClassification(plan, PlanWhole(whole));
            Assert.That(Overlay(plan), Is.EqualTo(new[] { "SceneU1", "SceneU2", "TexCommon" }));
            Assert.That(plan.RequiredBaseUnits, Is.EqualTo(AllUnits));
        }

        [Test]
        public void PD_RB_TexCommonChangedAndU2SourceAbsent_U2IsRequiredForTheEditedAssetCopy()
        {
            var unitBase = Units();
            var whole = _world.Publish(BaseRoots);
            _world.Edit("Assets/Fx/Boot/TexCommon.png", "v2");
            _world.Remove("Assets/Fx/U2/SceneU2.unity");
            _world.Remove("Assets/Fx/U2/TexU2.png");

            var plan = PlanUnits(unitBase);

            AssertSameClassification(plan, PlanWhole(whole));
            Assert.That(Overlay(plan), Is.EqualTo(new[] { "SceneU1", "TexCommon" }));
            Assert.That(Unbuildable(plan), Is.EqualTo(new[] { "SceneU2:SourceAbsent" }));
            Assert.That(plan.RequiredBaseUnits, Is.EqualTo(AllUnits),
                "U2 の root は作り直せないが、U2 の directory は編集した TexCommon の写しを持つので、上書きより先に登録する");
            Assert.That(Value(plan), Is.EqualTo("common,Boot,Group,U2,U1"));
        }

        [Test]
        public void PE_RD_NewRootInGroupFolder_IsNotInBase_AndNeedsOnlyTheBootstrapSet()
        {
            var unitBase = Units();
            var whole = _world.Publish(BaseRoots);
            _world.Put("Assets/Fx/Group/TexNew.png");
            var texNew = _world.Root("TexNew", "Full", "Assets/Fx/Group/TexNew.png");
            var selected = BaseRoots.Concat(new[] { texNew }).ToArray();

            var plan = PlanUnits(unitBase, selected);

            AssertSameClassification(plan, PlanWhole(whole, selected));
            Assert.That(Overlay(plan), Is.EqualTo(new[] { "TexNew(NotInBase)" }));
            Assert.That(plan.RequiredBaseUnits, Is.EqualTo(Bootstrap), "folder の持ち主の単位 Group は入らない");
            Assert.That(Value(plan), Is.EqualTo("common,Boot"), "bootstrap の組だけでも値は空にならない");
        }

        [Test]
        public void PF_RE_U2RecordVersion0_HasTheMissingRecordClassification_AndRequiresEveryUnit()
        {
            var unitBase = Units((name, manifest) => { if (name == "U2") manifest.sourceClosure = new ContentSourceClosure { version = 0 }; });
            var whole = _world.Publish(BaseRoots, recordVersion: 0);
            _world.Edit("Assets/Fx/U1/TexU1.png", "v2");

            var plan = PlanUnits(unitBase);

            AssertSameClassification(plan, PlanWhole(whole));
            Assert.That(Overlay(plan), Does.Contain("TexU1"));
            Assert.That(plan.RequiredBaseUnits, Is.EqualTo(AllUnits), "要るか示せない時は少なくしない");
            Assert.That(Value(plan), Is.EqualTo("common,Boot,Group,U2,U1"));
        }

        [Test]
        public void PG_RF_DependencyNewlySelectedAsRoot_IsNotInBase_AndItsUnitIsRequired()
        {
            var unitBase = Units();
            var whole = _world.Publish(BaseRoots);
            var x = _world.Root("X", "Full", "Assets/Fx/U1/X.asset");
            var selected = BaseRoots.Concat(new[] { x }).ToArray();

            var plan = PlanUnits(unitBase, selected);

            AssertSameClassification(plan, PlanWhole(whole, selected));
            Assert.That(plan.Edits, Is.Empty, "編集なし");
            Assert.That(Overlay(plan), Is.EqualTo(new[] { "X(NotInBase)" }), "X を参照する SceneU1 は編集が無いので作り直さない");
            Assert.That(plan.RequiredBaseUnits, Is.EqualTo(new[] { "common", "Boot", "Group", "U1" }), "X は U1 の閉包に在る");
            Assert.That(Value(plan), Is.EqualTo("common,Boot,Group,U1"));
        }

        [Test]
        public void UnbuildableOnly_HasNoRequiredUnits()
        {
            // 編集した X は SceneU1 の閉包にだけあり、SceneU1 の root の file が無い（作り直せない root だけが編集の影響を受ける）。
            var unitBase = Units();
            _world.Edit("Assets/Fx/U1/X.asset", "v2");
            _world.Remove("Assets/Fx/U1/SceneU1.unity");
            var plan = PlanUnits(unitBase);

            Assert.That(plan.State, Is.EqualTo(ContentOverlayPlanState.UnbuildableOnly), string.Join(",", Unbuildable(plan)));
            Assert.That(plan.RequiredBaseUnits, Is.Null, "R-C");
            Assert.That(Value(plan), Is.Null, "R-C");
        }

        // ─── AC-P2: 記録の和の状態 ───

        [Test]
        public void UnitGroupsDiffer_ButTheUnionIsPresent()
        {
            var unitBase = Units();
            var texCommon = OverlayPlanWorld.Guid("TexCommon.png");
            var bootGroup = unitBase.Manifests["Boot"].sourceClosure.assets.Single(a => a.guid == texCommon).group;
            var u1Group = unitBase.Manifests["U1"].sourceClosure.assets.Single(a => a.guid == texCommon).group;
            Assert.That(bootGroup, Is.Not.EqualTo(u1Group), "前提: 同じ asset が単位ごとに別の group に入る");

            var record = ContentUnitBaseRecord.Create(unitBase.Index, unitBase.Records);

            Assert.That(record.Closure.State, Is.EqualTo(ContentSourceClosureState.Present), record.Closure.Detail);
            Assert.That(record.Closure.Roots.Select(r => r.LogicalKey).OrderBy(k => k, StringComparer.Ordinal),
                Is.EqualTo(new[] { "Boot", "GroupData", "ProbeState", "SceneU1", "SceneU2", "TexCommon", "TexU1", "TexU2" }));
            Assert.That(record.DeclarationName, Is.EqualTo(Declaration));
        }

        // 記録の状態の enum は internal なので、名前で渡す。
        [TestCase(2, "Unsupported", ContentOverlayUnbuildableReason.RecordUnsupported)]
        [TestCase(-1, "Invalid", ContentOverlayUnbuildableReason.RecordInvalid)]
        [TestCase(0, "Missing", ContentOverlayUnbuildableReason.RecordMissing)]
        public void OneUnitRecordNotReadable_GivesTheTargetBuildClassification_AndEveryUnit(int version, string stateName,
            ContentOverlayUnbuildableReason reason)
        {
            var state = (ContentSourceClosureState)Enum.Parse(typeof(ContentSourceClosureState), stateName);
            var unitBase = Units((name, manifest) => { if (name == "U2") manifest.sourceClosure = new ContentSourceClosure { version = version }; });
            var whole = _world.Publish(BaseRoots, recordVersion: version);
            _world.Edit("Assets/Fx/U1/TexU1.png", "v2");
            _world.Remove("Assets/Fx/U2/TexU2.png");

            var record = ContentUnitBaseRecord.Create(unitBase.Index, unitBase.Records);
            var plan = PlanUnits(unitBase);

            Assert.That(record.Closure.State, Is.EqualTo(state), record.Closure.Detail);
            AssertSameClassification(plan, PlanWhole(whole));
            Assert.That(Unbuildable(plan), Is.EqualTo(new[] { "TexU2:" + reason }), "欠けた root は記録の状態の理由で作り直せない");
            Assert.That(plan.RequiredBaseUnits, Is.EqualTo(AllUnits));
        }

        // ─── 記録の和が「あり」でない単位の base で、base の root の一覧（revision の索引の root の和）を使う見分け ───

        [Test]
        public void U2RecordVersion0_ExistingAssetDeclaredAsRoot_IsNotInBase_LikeTheTargetBuild()
        {
            var unitBase = Units((name, manifest) => { if (name == "U2") manifest.sourceClosure = new ContentSourceClosure { version = 0 }; });
            var whole = _world.Publish(BaseRoots, recordVersion: 0);
            // X は U1 の閉包の asset（SceneU1 の依存）で、どの単位の root でもない。
            var x = _world.Root("X", "Full", "Assets/Fx/U1/X.asset");
            var selected = BaseRoots.Concat(new[] { x }).ToArray();

            var plan = PlanUnits(unitBase, selected);

            AssertSameClassification(plan, PlanWhole(whole, selected));
            Assert.That(plan.Edits, Is.Empty, "編集なし");
            Assert.That(Overlay(plan), Is.EqualTo(new[] { "X(NotInBase)" }));
            Assert.That(plan.RequiredBaseUnits, Is.EqualTo(AllUnits), "記録の和が「あり」でない時は全ての単位（今の規則のまま）");
        }

        [TestCase(0, ContentOverlayUnbuildableReason.RecordMissing)]
        [TestCase(2, ContentOverlayUnbuildableReason.RecordUnsupported)]
        [TestCase(-1, ContentOverlayUnbuildableReason.RecordInvalid)]
        public void UnitRecordIndexLacksARootOfTheRevisionIndex_TheRevisionIndexKeepsItInTheBase(int version, ContentOverlayUnbuildableReason reason)
        {
            // U2 の記録の index から TexU2 を除くが、revision の索引（digest で照合済み）の root は変えない。一覧の正本は revision の索引。
            var unitBase = Units((name, manifest) =>
            {
                if (name != "U2") return;
                manifest.index.entries = manifest.index.entries.Where(e => e.logicalKey != "TexU2").ToArray();
                manifest.sourceClosure = new ContentSourceClosure { version = version };
            }, rootsBeforeChange: true);
            Assert.That(unitBase.Index.Units.Single(u => u.Name == "U2").Roots.Select(r => r.logicalKey), Does.Contain("TexU2"), "前提: 索引の root は変えていない");
            Assert.That(unitBase.Manifests["U2"].index.entries.Select(e => e.logicalKey), Does.Not.Contain("TexU2"), "前提: 単位の記録の index には無い");
            _world.Remove("Assets/Fx/U2/TexU2.png");

            var plan = PlanUnits(unitBase);

            Assert.That(Unbuildable(plan), Is.EqualTo(new[] { "TexU2:" + reason }), "revision の索引にある root は記録の無いことによる理由（NotInBase ではない）");
        }

        [Test]
        public void SourceFileHashDiffersBetweenUnits_IsInvalid()
        {
            var unitBase = Units((name, manifest) =>
            {
                if (name != "U2") return;
                foreach (var file in manifest.sourceFiles.Where(f => f.path == "Assets/Fx/Boot/TexCommon.png")) file.sha256 = new string('0', 64);
            });

            var record = ContentUnitBaseRecord.Create(unitBase.Index, unitBase.Records);

            Assert.That(record.Closure.State, Is.EqualTo(ContentSourceClosureState.Invalid));
            StringAssert.Contains("TexCommon.png", record.Closure.Detail);
        }

        [Test]
        public void AssetPathDiffersBetweenUnits_IsInvalid()
        {
            var texCommon = OverlayPlanWorld.Guid("TexCommon.png");
            var unitBase = Units((name, manifest) =>
            {
                if (name != "U2") return;
                foreach (var asset in manifest.sourceClosure.assets.Where(a => a.guid == texCommon)) asset.path = "Assets/Fx/U2/TexCommonMoved.png";
                manifest.sourceFiles = manifest.sourceFiles.Concat(new[] { new ContentSourceFile { path = "Assets/Fx/U2/TexCommonMoved.png", sha256 = new string('1', 64) } })
                    .ToArray();
            });

            var record = ContentUnitBaseRecord.Create(unitBase.Index, unitBase.Records);

            Assert.That(record.Closure.State, Is.EqualTo(ContentSourceClosureState.Invalid));
            StringAssert.Contains(texCommon, record.Closure.Detail);
        }

        [Test]
        public void DeclarationNameDiffersBetweenUnits_IsInvalid()
        {
            var unitBase = Units((name, manifest) => { if (name == "U1") manifest.declaration.name = "another"; });

            var record = ContentUnitBaseRecord.Create(unitBase.Index, unitBase.Records);

            Assert.That(record.Closure.State, Is.EqualTo(ContentSourceClosureState.Invalid));
            StringAssert.Contains("declaration", record.Closure.Detail);
        }

        [Test]
        public void UnitWithoutItsRecord_StopsThePlan_NamingTheUnit()
        {
            var unitBase = Units();
            var u2 = unitBase.Records.FindIndex(x => x.Key == "U2");
            unitBase.Records[u2] = new KeyValuePair<string, byte[]?>("U2", null);
            _world.Edit("Assets/Fx/U1/TexU1.png", "v2");

            var failure = Assert.Throws<InvalidOperationException>(() => PlanUnits(unitBase));

            StringAssert.Contains("U2", failure!.Message);
            StringAssert.Contains("acquire", failure.Message);
        }

        // ─── AC-P4: 単位の base の identity ───

        [Test]
        public void BaseIdentity_IsTheRevisionAndTheIndexDigest_AndTheReuseKeyFollowsTheDigest()
        {
            var first = Units();
            var second = Units(planDigest: new string('b', 64));
            _world.Edit("Assets/Fx/U1/TexU1.png", "v2");
            Assert.That(second.Index.Sha256, Is.Not.EqualTo(first.Index.Sha256));

            var plan = PlanUnits(first);
            var other = PlanUnits(second);

            var identity = plan.BaseIdentity;
            Assert.That(identity.ContentSet, Is.EqualTo(OverlayPlanWorld.ContentSet));
            Assert.That(identity.Revision, Is.EqualTo(OverlayPlanWorld.Revision));
            Assert.That(identity.Revision, Does.Not.Contain(ContentRevisionIndex.UnitSeparator));
            Assert.That(identity.Target, Is.EqualTo(BuildContentCoordinator.TargetName));
            Assert.That(identity.ManifestDigest, Is.EqualTo(first.Index.Sha256), "digest の欄は索引の digest（単位の manifest の digest ではない）");
            Assert.That(first.Index.Units.Select(u => u.ManifestSha256), Has.None.EqualTo(identity.ManifestDigest));
            Assert.That(identity.DeclarationName, Is.EqualTo(Declaration));
            Assert.That(plan.Key, Is.Not.Null);
            Assert.That(other.Key, Is.Not.EqualTo(plan.Key), "索引の digest が違えば再利用しない");
        }
    }
}
