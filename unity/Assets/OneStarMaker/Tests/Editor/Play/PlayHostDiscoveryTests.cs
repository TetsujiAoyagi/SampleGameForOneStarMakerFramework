#nullable enable

using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Play;
using UnityEditor;

namespace OneStarMaker.Tests.Editor.Play
{
    public sealed class PlayHostDiscoveryTests
    {
        private sealed class Marker : CustomAttributeData
        {
            private readonly Type? _provider;
            internal Marker(Type? provider) => _provider = provider;
            public override ConstructorInfo Constructor => typeof(PlayEntryHostAttribute).GetConstructor(new[] { typeof(Type) })!;
            public override IList<CustomAttributeTypedArgument> ConstructorArguments =>
                new[] { new CustomAttributeTypedArgument(typeof(Type), _provider) };
        }

        public sealed class Provider : IPlayEntryHostProvider
        {
            internal static Func<PlayEntryHostDefinition> Create = Definition;
            internal static int Constructions;
            public Provider() => Constructions++;
            public PlayEntryHostDefinition CreateDefinition() => Create();
        }

        [TearDown]
        public void ResetProvider()
        {
            Provider.Create = Definition;
            Provider.Constructions = 0;
        }

        internal static PlayEntryHostDefinition Definition() => new()
        {
            Declarations = new[] { new BuildPurposeDeclaration("harbor", new[] { "Harbor" },
                new BuildRequest(Array.Empty<BuildTag>()), new BuildRepresentationSelection(new[] { "Full" }, BuildRepresentationMode.First)) },
            DefaultDeclaration = "harbor",
            FirstSceneOf = _ => "Harbor",
            SceneVariantOf = _ => "",
            EnvironmentPrefix = "HARBOR_",
            AppConfigPath = "harbor-config.json",
            SceneResourceMapPath = "Assets/Harbor/SceneResourceMap.asset",
            UiCommonPath = "Assets/Harbor/UI.unity",
        };

        private static PlayHostAccess Discover(params CustomAttributeData[] attributes) =>
            new(() => new[] { attributes }, () => false);

        [Test]
        public void CompleteDiscoveryWithoutDeclarationsIsUnadopted() =>
            Assert.That(Discover().Read().State, Is.EqualTo(PlayHostState.Unadopted));

        [Test]
        public void DuplicateAttributesRejectBeforeProviderConstruction()
        {
            var calls = 0;
            Provider.Create = () => { calls++; return Definition(); };
            var markers = new CustomAttributeData[] { new Marker(typeof(Provider)), new Marker(typeof(Provider)) };
            foreach (var compiling in new[] { true, false })
            {
                var busy = PlayHostAccess.IsEditorBusy(compiling, !compiling);
                var access = new PlayHostAccess(() => new[] { markers }, () => busy);
                Assert.That(Press(access), Is.EqualTo(new[] { "cancel", "reason" }));

                busy = false;
                var read = access.Read();
                Assert.That(read.State, Is.EqualTo(PlayHostState.Invalid));
                Assert.That(read.Reason, Does.Contain("Multiple"));
            }
            Assert.That(Provider.Constructions, Is.Zero);
            Assert.That(calls, Is.Zero);
        }

        [Test]
        public void MalformedAttributeOrMissingOrThrowingProviderIsInvalid()
        {
            foreach (var provider in new[] { null, typeof(object) })
                Assert.That(Discover(new Marker(provider)).Read().State, Is.EqualTo(PlayHostState.Invalid));
            Assert.That(new PlayHostAccess(null).Read().State, Is.EqualTo(PlayHostState.Invalid));
            var marker = new CustomAttributeData[] { new Marker(typeof(Provider)) };
            var compiling = false;
            var importing = false;
            var access = new PlayHostAccess(() => new[] { marker }, () => PlayHostAccess.IsEditorBusy(compiling, importing));
            Provider.Create = () => throw new InvalidOperationException("provider failure");
            var invalid = access.Read();
            Assert.That(invalid.State, Is.EqualTo(PlayHostState.Invalid));
            Assert.That(invalid.Reason, Does.Contain("provider failure"));

            compiling = true;
            Assert.That(Press(access), Is.EqualTo(new[] { "cancel", "reason" }));
            compiling = false;
            importing = true;
            Assert.That(Press(access), Is.EqualTo(new[] { "cancel", "reason" }));
            importing = false;

            Assert.That(access.Read(), Is.SameAs(invalid));
            Assert.That(Provider.Constructions, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EmptyOrDuplicatePurposesAreInvalid(bool duplicate)
        {
            Provider.Create = () =>
            {
                var definition = Definition();
                var purpose = definition.Declarations![0];
                definition.Declarations = duplicate ? new[] { purpose, purpose } : Array.Empty<BuildPurposeDeclaration>();
                return definition;
            };
            Assert.That(Discover(new Marker(typeof(Provider))).Read().State, Is.EqualTo(PlayHostState.Invalid));
        }

        [Test]
        public void LoaderFailureIsInvalidAndNeverUnadopted()
        {
            var busy = true;
            var access = new PlayHostAccess(() => throw new TypeLoadException("loader failure"), () => busy);
            Assert.That(Press(access), Is.EqualTo(new[] { "cancel", "reason" }));
            busy = false;
            var read = access.Read();
            Assert.That(read.State, Is.EqualTo(PlayHostState.Invalid));
            Assert.That(read.Reason, Does.Contain("loader failure"));
        }

        [Test]
        public void ReentrantReadIsNotReadyAndDoesNotCacheTheResult()
        {
            var access = Discover(new Marker(typeof(Provider)));
            PlayHostRead? reentrant = null;
            var calls = 0;
            Provider.Create = () => { calls++; reentrant = access.Read(); return Definition(); };
            var ready = access.Read();
            Assert.That(ready.State, Is.EqualTo(PlayHostState.Ready));
            Assert.That(reentrant!.State, Is.EqualTo(PlayHostState.NotReady));
            Assert.That(access.Read(), Is.SameAs(ready));
            Assert.That(calls, Is.EqualTo(1));
        }

        [TestCase("compiling")]
        [TestCase("importing")]
        public void ConfirmedUnadoptedRemainsPassiveWhileEditorIsBusy(string operation)
        {
            var compiling = false;
            var importing = false;
            var access = new PlayHostAccess(() => Array.Empty<IList<CustomAttributeData>>(),
                () => PlayHostAccess.IsEditorBusy(compiling, importing));
            Assert.That(access.Read().State, Is.EqualTo(PlayHostState.Unadopted));
            compiling = operation == "compiling";
            importing = operation == "importing";
            var calls = Press(access);
            Assert.That(calls, Is.Empty, operation);
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void AcceptedPressDoesNotApplyWhileEditorIsBusy(bool compiling, bool importing)
        {
            var busy = false;
            var access = new PlayHostAccess(() => new[] { new CustomAttributeData[] { new Marker(typeof(Provider)) } },
                () => busy && PlayHostAccess.IsEditorBusy(compiling, importing));
            var host = access.Read().Require();
            var selected = PlayEntrySelection.Resolve(host, "harbor", PlayEntryRoute.Source, "harbor", PlayEntryRoute.Source, "", "");
            var calls = new List<string>();
            var transaction = new PlayEntryTransaction(new PlayEntryPorts
            {
                CollectFacts = _ => new PlayEntryFacts { Host = host, Selection = selected, RunPurpose = "harbor", Route = PlayEntryRoute.Source },
                CollectPinnedFacts = (validate, pinned) => PlayEntryInterceptor.CollectFacts(access, validate, pinned,
                    Array.Empty<string>(), Array.Empty<(string, string)>()),
                CancelPlay = () => calls.Add("cancel"),
                ShowPendingHost = refusal => { Assert.That(refusal.Code, Is.EqualTo(PlayRefusalCode.HostNotReady)); calls.Add("reason"); },
                PublishPlanned = (_, _) => calls.Add("planned"),
                PublishBlocked = (_, _) => calls.Add("blocked"),
                ApplyForOnePlay = _ => calls.Add("ledger"),
                AlignFastMode = () => calls.Add("settings"),
                EnterPlaymode = () => calls.Add("enter"),
                StartAcquisition = () => throw new AssertionException("The busy press started an acquisition."),
            });
            PlayEntryInterceptor.OnPlayModeStateChanged(PlayModeStateChange.ExitingEditMode, transaction);
            Assert.That(transaction.CurrentPhase, Is.EqualTo(PlayEntryTransaction.Phase.WaitingForTick));
            busy = true;
            transaction.OnTick();
            PlayEntryInterceptor.OnPlayModeStateChanged(PlayModeStateChange.EnteredPlayMode, transaction,
                access.Read, () => calls.Add("window"));
            Assert.That(calls, Is.EqualTo(new[] { "cancel", "reason" }));
            Assert.That(transaction.IsEntryIdle, Is.True);
        }

        [Test]
        public void PendingDiscoveryDoesNotPassThroughOrPersistState()
        {
            var access = new PlayHostAccess(() => null, () => true);
            Assert.That(Press(access), Is.EqualTo(new[] { "cancel", "reason" }));
            Assert.That(access.Read().State, Is.EqualTo(PlayHostState.NotReady));
        }

        [TestCase("SceneResourceMap")]
        [TestCase("UI scene")]
        public void MissingRequiredAssetRefusesSelectionAndPinnedPlayUntilRestored(string asset)
        {
            var missing = false;
            var checks = 0;
            var access = new PlayHostAccess(
                () => new[] { new CustomAttributeData[] { new Marker(typeof(Provider)) } }, () => false, _ =>
                {
                    checks++;
                    if (missing) throw new InvalidOperationException("Missing " + asset);
                });
            var ready = access.Read();
            var host = ready.Require();
            var pinned = PlayEntrySelection.Resolve(host, "harbor", PlayEntryRoute.Source, "harbor", PlayEntryRoute.Source, "", "");
            var original = (PlayEntrySettings.StoredRunPurpose, PlayEntrySettings.StoredRoute);
            missing = true;

            Assert.That(access.Read(), Is.SameAs(ready));
            Assert.That(checks, Is.EqualTo(1), "An observation rechecked the registered assets.");
            var result = PlayEntry.SelectWithAccess(access, "harbor", PlayEntryRoute.Built);
            Assert.That(result.Status, Is.EqualTo(PlayEntryCommandStatus.Refused));
            Assert.That(result.Code, Is.EqualTo(PlayRefusalCode.HostInvalid));
            Assert.That(result.Reason, Does.Contain(asset));
            Assert.That((PlayEntrySettings.StoredRunPurpose, PlayEntrySettings.StoredRoute), Is.EqualTo(original));
            var playRefusal = Assert.Throws<InvalidOperationException>(() => PlayEntryInterceptor.CollectFacts(access, true, pinned,
                Array.Empty<string>(), Array.Empty<(string, string)>()));
            Assert.That(playRefusal!.Message, Does.Contain(asset));

            missing = false;
            Assert.That(access.ReadForOperation(), Is.SameAs(ready));
            Assert.That(Provider.Constructions, Is.EqualTo(1));
        }

        private static IReadOnlyList<string> Press(PlayHostAccess access)
        {
            var calls = new List<string>();
            var transaction = new PlayEntryTransaction(new PlayEntryPorts
            {
                CollectFacts = validate => PlayEntryInterceptor.CollectFacts(access, validate, null,
                    Array.Empty<string>(), Array.Empty<(string, string)>()),
                CancelPlay = () => calls.Add("cancel"),
                ShowPendingHost = refusal =>
                {
                    Assert.That(refusal.Code, Is.EqualTo(PlayRefusalCode.HostNotReady));
                    calls.Add("reason");
                },
                PublishPlanned = (_, _) => calls.Add("planned"),
                PublishBlocked = (_, _) => calls.Add("blocked"),
                ReleaseOnePlayLedger = _ => calls.Add("ledger"),
                ReleaseSnapshot = () => calls.Add("snapshot"),
            });
            PlayEntryInterceptor.OnPlayModeStateChanged(PlayModeStateChange.ExitingEditMode, transaction);
            transaction.OnTick();
            PlayEntryInterceptor.OnPlayModeStateChanged(PlayModeStateChange.EnteredPlayMode, transaction,
                () => PlayHostRead.Ready(new PlayEntryHost(Definition())), () => calls.Add("window"));
            return calls;
        }
    }
}
