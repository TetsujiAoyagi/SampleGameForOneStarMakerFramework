#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// AC5: 宣言ごとの固定 menu を窓の選択と Verify に置き換えた。選択の callback が保存する値、Verify の予約から本体に渡る宣言、
    /// 予約から実行までの選択変更・busy・二重押下の拒否を、窓のボタンと同じ callback で確かめる。
    /// </summary>
    public sealed class PlayHostMenuTests
    {
        private string? _savedPurpose;
        private string? _savedRoute;
        private string _root = "";
        private string _savedRefusal = "";

        [SetUp]
        public void SetUp()
        {
            _savedPurpose = EditorUserSettings.GetConfigValue(PlayEntrySettings.RunPurposeKey);
            _savedRoute = EditorUserSettings.GetConfigValue(PlayEntrySettings.RouteKey);
            _savedRefusal = SessionState.GetString(PlayEntryVerifyReservation.RefusalKey, "");
            _root = Path.Combine(Path.GetTempPath(), "osm-hmenu", Guid.NewGuid().ToString("N").Substring(0, 8));
        }

        [TearDown]
        public void TearDown()
        {
            EditorUserSettings.SetConfigValue(PlayEntrySettings.RunPurposeKey, _savedPurpose);
            EditorUserSettings.SetConfigValue(PlayEntrySettings.RouteKey, _savedRoute);
            if (_savedRefusal.Length == 0) SessionState.EraseString(PlayEntryVerifyReservation.RefusalKey);
            else SessionState.SetString(PlayEntryVerifyReservation.RefusalKey, _savedRefusal);
            Assert.That(PlayEntryVerifyReservation.Shared.IsReserved, Is.False, "test は共有の予約を残さない");
        }

        [Test]
        public void SelectedPurpose_SourceSelection_IsSavedForEveryDeclaration()
        {
            var host = PlayHostAccess.Default.Read().Require();
            Assert.That(host.Names.Count(), Is.EqualTo(6));
            foreach (var name in host.Names)
            {
                PlayEntryWindow.SelectRunPurpose(name);
                PlayEntryWindow.SelectRoute(PlayEntryRoute.Source);
                Assert.That(EditorUserSettings.GetConfigValue(PlayEntrySettings.RunPurposeKey), Is.EqualTo(name));
                Assert.That(EditorUserSettings.GetConfigValue(PlayEntrySettings.RouteKey), Is.EqualTo(nameof(PlayEntryRoute.Source)));
                // Source の到達先: その宣言の Play As の値。
                var launch = PurposeLaunchSettings.PlayAs(host.Find(name));
                Assert.That(launch.PlacedEnvironment.Single(x => x.Key == PurposeLaunchSettings.EnvironmentName("content:runtimeMode")).Value,
                    Is.EqualTo("addressables"), name);
            }
            PlayEntryWindow.SelectRoute(PlayEntryRoute.Built);
            Assert.That(EditorUserSettings.GetConfigValue(PlayEntrySettings.RouteKey), Is.EqualTo(nameof(PlayEntryRoute.Built)));
            Assert.Throws<ArgumentException>(() => PlayEntryWindow.SelectRunPurpose("not-declared"));

            // 追加の宣言（別の登録）も同じ保存先に保存する。
            var alt = PlayHostFixture.Host(PlayHostFixture.Definition(_root));
            PlayEntrySettings.SetRunPurpose(alt, PlayHostFixture.Extra);
            Assert.That(PlayEntrySettings.RunPurposeOf(alt), Is.EqualTo(PlayHostFixture.Extra));
        }

        private sealed class Spy
        {
            internal readonly List<string> Verified = new();
            internal readonly List<string> Reports = new();
            internal readonly Queue<Action> Scheduled = new();
            internal string Current = "";
            internal string? Busy;

            internal PlayEntryVerifyPorts Ports(PlayEntryHost host) => new()
            {
                Schedule = Scheduled.Enqueue,
                Host = () => host,
                CurrentRunPurpose = _ => Current,
                BusyReason = () => Busy == null ? null : PlayRefusal.Create(PlayRefusalCode.VerifyBusy, Busy),
                Verify = declaration =>
                {
                    Verified.Add(declaration.Name);
                    return Task.FromResult(VerifyPlayOutcome.PlayRequested());
                },
                Report = Reports.Add,
            };

            internal void RunScheduled()
            {
                while (Scheduled.Count != 0) Scheduled.Dequeue()();
            }
        }

        [Test]
        public void SelectedPurpose_Verify_PassesTheReservedDeclaration()
        {
            var product = PlayHostAccess.Default.Read().Require();
            var alt = PlayHostFixture.Host(PlayHostFixture.Definition(_root));
            foreach (var (host, name) in product.Names.Select(n => (product, n)).Append((alt, PlayHostFixture.Extra)))
            {
                var spy = new Spy { Current = name };
                // 常設のボタンと回復のボタンは同じ callback（RequestVerify）を呼ぶ。
                Assert.That(PlayEntryWindow.RequestVerify(name, spy.Ports(host)), Is.Null, name);
                Assert.That(spy.Verified, Is.Empty, "OnGUI の後に渡す");
                spy.RunScheduled();
                Assert.That(spy.Verified, Is.EqualTo(new[] { name }), name);
                Assert.That(spy.Reports, Is.Empty, name);
                Assert.That(PlayEntryVerifyReservation.Shared.IsReserved, Is.False, name);
            }
        }

        [Test]
        public void SelectedPurpose_Verify_RejectsDoublePressSelectionChangeAndBusy()
        {
            var host = PlayHostFixture.Host(PlayHostFixture.Definition(_root));

            // 二重押下: 2 回目は予約しない。1 回目だけが 1 回渡る。
            var spy = new Spy { Current = PlayHostFixture.Extra };
            Assert.That(PlayEntryWindow.RequestVerify(PlayHostFixture.Extra, spy.Ports(host)), Is.Null);
            Assert.That(PlayEntryWindow.RequestVerify(PlayHostFixture.Extra, spy.Ports(host)), Does.Contain("already reserved"));
            spy.RunScheduled();
            Assert.That(spy.Verified, Is.EqualTo(new[] { PlayHostFixture.Extra }));

            // 予約から実行までの選択変更: 0 回。
            var changed = new Spy { Current = PlayHostFixture.Extra };
            Assert.That(PlayEntryWindow.RequestVerify(PlayHostFixture.Extra, changed.Ports(host)), Is.Null);
            changed.Current = PlayHostFixture.Other;
            changed.RunScheduled();
            Assert.That(changed.Verified, Is.Empty);
            Assert.That(changed.Reports.Single(), Does.Contain("changed to " + PlayHostFixture.Other));
            Assert.That(PlayEntryVerifyReservation.ReadRefusal()?.code, Is.EqualTo(nameof(PlayRefusalCode.RunPurposeChanged)));
            Assert.That(PlayEntryVerifyReservation.ReadRefusal()?.nextAction, Is.Not.Empty);

            // busy: 0 回。
            var busy = new Spy { Current = PlayHostFixture.Extra };
            Assert.That(PlayEntryWindow.RequestVerify(PlayHostFixture.Extra, busy.Ports(host)), Is.Null);
            busy.Busy = "compiling";
            busy.RunScheduled();
            Assert.That(busy.Verified, Is.Empty);
            Assert.That(busy.Reports.Single(), Does.Contain("compiling"));
            Assert.That(PlayEntryVerifyReservation.ReadRefusal()?.code, Is.EqualTo(nameof(PlayRefusalCode.VerifyBusy)));
            Assert.That(PlayEntryVerifyReservation.ReadRefusal()?.nextAction, Is.Not.Empty);

            var entryBusy = new Spy { Current = PlayHostFixture.Extra };
            var busyPorts = entryBusy.Ports(host);
            busyPorts.BusyReason = () => PlayEntryVerifyReservation.CheckBusy(false, false);
            Assert.That(PlayEntryWindow.RequestVerify(PlayHostFixture.Extra, busyPorts), Is.Null);
            entryBusy.RunScheduled();
            Assert.That(entryBusy.Verified, Is.Empty);
            Assert.That(PlayEntryVerifyReservation.ReadRefusal()?.code, Is.EqualTo(nameof(PlayRefusalCode.PlayEntryBusy)));
            Assert.That(PlayEntryVerifyReservation.ReadRefusal()?.nextAction, Is.Not.Empty);

            // 表示した宣言が今の選択でない（回復のボタンの記録の宣言が今の選択と違う）: 予約しない。
            var stale = new Spy { Current = PlayHostFixture.Other };
            Assert.That(PlayEntryWindow.RequestVerify(PlayHostFixture.Extra, stale.Ports(host)), Does.Contain("Run Purpose is now"));
            Assert.That(stale.Scheduled, Is.Empty);

            // 本体の例外でも予約を解く。
            var throwing = new Spy { Current = PlayHostFixture.Extra };
            var ports = throwing.Ports(host);
            ports.Verify = _ => throw new InvalidOperationException("verify boom");
            PlayEntryWindow.RequestVerify(PlayHostFixture.Extra, ports);
            throwing.RunScheduled();
            Assert.That(throwing.Reports.Single(), Does.Contain("verify boom"));
            Assert.That(PlayEntryVerifyReservation.Shared.IsReserved, Is.False);
        }

        [Test]
        public void SelectedPurpose_Verify_IsRejectedWhenTheHostIsNotReady()
        {
            var reports = new List<string>();
            var ports = new PlayEntryVerifyPorts
            {
                Schedule = _ => Assert.Fail("must not schedule"),
                Host = () => new PlayHostAccess(() => throw new InvalidOperationException("no host")).ForNewOperation(),
                Report = reports.Add,
            };
            Assert.That(PlayEntryWindow.RequestVerify("anything", ports), Does.Contain("no host"));
            Assert.That(reports, Has.Count.EqualTo(1));
            Assert.That(PlayEntryVerifyReservation.Shared.IsReserved, Is.False);
        }

        [Test]
        public void SelectedPurpose_BuildMenus_AreKept()
        {
            static string[] MenuPaths(System.Reflection.Assembly assembly) => assembly.GetTypes()
                .SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                .SelectMany(m => m.GetCustomAttributes<MenuItem>())
                .Select(a => a.menuItem)
                .ToArray();
            var gameMenus = MenuPaths(typeof(SampleGameContentBuild).Assembly);
            var playMenus = MenuPaths(typeof(PlayEntryWindow).Assembly);
            // base の Build の menu（宣言ごとの build と Player の build）は残す。
            foreach (var build in new[] { "all-full", "spring-full", "spring-whitebox", "spring-full-whitebox", "spring-planner-whitebox",
                         "BS4 Spring Player", "Spring Playable Player" })
                Assert.That(gameMenus, Has.Member("OneStarMaker/Content/Build " + build));
            Assert.That(playMenus, Has.Member("OneStarMaker/Play Entry"));
            Assert.That(gameMenus.Concat(playMenus).Where(m => m.StartsWith("OneStarMaker/Play As/", StringComparison.Ordinal) ||
                                         m.StartsWith("OneStarMaker/Content/Verify Play/", StringComparison.Ordinal)), Is.Empty);
        }
    }
}
