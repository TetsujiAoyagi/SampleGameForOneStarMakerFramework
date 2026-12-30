#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEditor;
using UnityEditor.Compilation;

namespace OneStarMaker.Editor.Play
{
    /// <summary>
    /// 登録の状態。全候補を確認して宣言が無い domain では、入口は Unity の Play に介入しない。
    /// </summary>
    public enum PlayHostState { Unadopted, NotReady, Invalid, Ready }

    /// <summary>ゲームの登録の答え。未採用は <see cref="NotAdopted"/> の明示の値だけで表し、欠落や失敗を未採用に読み替えない。</summary>
    internal sealed class PlayHostRegistration
    {
        private PlayHostRegistration(PlayEntryHostDefinition? definition) => Definition = definition;

        internal PlayEntryHostDefinition? Definition { get; }

        internal static PlayHostRegistration NotAdopted { get; } = new(null);

        internal static PlayHostRegistration Adopt(PlayEntryHostDefinition definition) =>
            new(definition ?? throw new ArgumentNullException(nameof(definition)));
    }

    /// <summary>1 回の読取の結果。</summary>
    internal sealed class PlayHostRead
    {
        private PlayHostRead(PlayHostState state, PlayEntryHost? host, PlayRefusal? refusal)
        { State = state; Host = host; Refusal = refusal; }

        internal PlayHostState State { get; }
        internal PlayEntryHost? Host { get; }
        /// <summary>Ready 以外の理由（利用者向けの文）。</summary>
        internal string Reason => Refusal?.Reason ?? string.Empty;
        internal PlayRefusal? Refusal { get; }
        internal bool IsReady => State == PlayHostState.Ready;
        internal bool IsUnadopted => State == PlayHostState.Unadopted;

        /// <summary>Ready の登録。他の状態は理由つきの <see cref="InvalidOperationException"/>（既定の値へ落とさない）。</summary>
        internal PlayEntryHost Require() => Host ?? throw Refusal!.ToException();

        internal static PlayHostRead Ready(PlayEntryHost host) => new(PlayHostState.Ready, host, null);
        internal static PlayHostRead Unadopted() => new(PlayHostState.Unadopted, null,
            PlayRefusal.HostUnused());
        internal static PlayHostRead NotReady(string reason) => new(PlayHostState.NotReady, null,
            PlayRefusal.Create(PlayRefusalCode.HostNotReady, reason));
        internal static PlayHostRead Invalid(string reason) => new(PlayHostState.Invalid, null,
            PlayRefusal.Create(PlayRefusalCode.HostInvalid, reason));
    }

    /// <summary>
    /// Main-thread reader. A finished discovery result belongs to the current domain.
    /// </summary>
    internal sealed class PlayHostAccess
    {
        private readonly Func<PlayHostRegistration>? _factory;
        private readonly Func<IReadOnlyList<IList<CustomAttributeData>>?>? _discover;
        private readonly Func<bool> _busy;
        private readonly Action<PlayEntryHost>? _validateAssets;
        private readonly Action<PlayEntryHost>? _validatePlayerOutput;
        private PlayHostRead? _built;
        private bool _building;

        internal PlayHostAccess(Func<PlayHostRegistration>? factory)
        {
            _factory = factory;
            _busy = () => false;
        }

        internal PlayHostAccess(Func<IReadOnlyList<IList<CustomAttributeData>>?> discover, Func<bool> busy,
            Action<PlayEntryHost>? validateAssets = null, Action<PlayEntryHost>? validatePlayerOutput = null)
        {
            _discover = discover;
            _busy = busy;
            _validateAssets = validateAssets;
            _validatePlayerOutput = validatePlayerOutput;
        }

        internal static PlayHostAccess Default { get; } = new(ReadAttributes, EditorBusy, ValidateAssets, ValidatePlayerOutput);

        private static bool EditorBusy() => IsEditorBusy(EditorApplication.isCompiling, EditorApplication.isUpdating);

        internal static bool IsEditorBusy(bool compiling, bool importing) => compiling || importing;

        internal PlayHostRead ReadPinned(PlayEntryHost host) => _busy() ? ImportPending() : CheckCurrentAssets(PlayHostRead.Ready(host));

        internal PlayHostRead Read() => ReadCore(validateCurrentAssets: false);

        internal PlayHostRead ReadForOperation() => ReadCore(validateCurrentAssets: true);

        private PlayHostRead ReadCore(bool validateCurrentAssets)
        {
            if (_built is { } built)
            {
                if (built.IsUnadopted) return built;
                if (_busy()) return ImportPending();
                return validateCurrentAssets && built.IsReady ? CheckCurrentAssets(built) : built;
            }
            if (_building) return PlayHostRead.NotReady("The Play entry host is still being registered; try again after it finishes.");
            _building = true;
            try
            {
                var result = Build();
                if (result.State != PlayHostState.NotReady) _built = result;
                return result;
            }
            finally { _building = false; }
        }

        /// <summary>
        /// 新しい操作の入口の判定（全ての入口が同じ読取を使う）。Ready なら登録、未採用なら null（呼び手は何もしない）、未準備・不正なら
        /// 理由つきの <see cref="InvalidOperationException"/>（呼び手は開始せずに理由を返す。既定の動きへ落とさない）。
        /// </summary>
        internal PlayEntryHost? ForNewOperation()
        {
            var read = ReadForOperation();
            return read.IsUnadopted ? null : read.Require();
        }

        private PlayHostRead CheckCurrentAssets(PlayHostRead ready)
        {
            // Asset edits can invalidate this operation. Keep the domain registration so a restored asset
            // can be used again with the same host and accepted operations can finish with their existing ownership.
            try { _validateAssets?.Invoke(ready.Host!); }
            catch (Exception ex) { return PlayHostRead.Invalid("Validating the Play entry host assets failed: " + ex.GetBaseException().Message); }
            return ready;
        }

        private PlayHostRead Build()
        {
            try
            {
                var factory = _factory;
                if (_discover != null)
                {
                    CustomAttributeData[]? markers;
                    try
                    {
                        // Unity Mono の AttributeType は Constructor の override を経由しない。
                        markers = _discover()?.SelectMany(list => list)
                            .Where(attribute => attribute.Constructor.DeclaringType == typeof(PlayEntryHostAttribute)).ToArray();
                    }
                    catch (Exception) when (_busy()) { return ImportPending(); }
                    if (markers == null) return ImportPending();
                    if (markers.Length == 0) return PlayHostRead.Unadopted();
                    if (_busy()) return ImportPending();
                    if (markers.Length != 1) return PlayHostRead.Invalid("Multiple Play entry providers are registered.");

                    var arguments = markers[0].ConstructorArguments;
                    if (arguments.Count != 1 || arguments[0].Value is not Type providerType ||
                        !typeof(IPlayEntryHostProvider).IsAssignableFrom(providerType) ||
                        providerType.IsAbstract || providerType.ContainsGenericParameters ||
                        providerType.GetConstructor(Type.EmptyTypes) == null)
                        return PlayHostRead.Invalid("The Play entry provider must implement IPlayEntryHostProvider and have a public parameterless constructor.");
                    factory = () => PlayHostRegistration.Adopt(
                        ((IPlayEntryHostProvider)Activator.CreateInstance(providerType)!).CreateDefinition());
                }

                if (factory == null) return PlayHostRead.Invalid("The Play entry host is missing its provider factory.");
                var registration = factory();
                if (registration == null) return PlayHostRead.Invalid("The Play entry host registration returned nothing.");
                if (registration.Definition == null) return PlayHostRead.Unadopted();
                var host = new PlayEntryHost(registration.Definition);
                _validateAssets?.Invoke(host);
                _validatePlayerOutput?.Invoke(host);
                return PlayHostRead.Ready(host);
            }
            catch (Exception ex)
            {
                return PlayHostRead.Invalid("Registering the Play entry host failed: " + ex.GetBaseException().Message);
            }
        }

        private static PlayHostRead ImportPending() =>
            PlayHostRead.NotReady("The Play entry host is waiting for Editor compilation, import, or assembly loading to finish.");

        private static IReadOnlyList<IList<CustomAttributeData>>? ReadAttributes()
        {
            var editorAssembly = typeof(PlayEntryHostAttribute).Assembly.GetName().Name;
            var candidates = CompilationPipeline.GetAssemblies(AssembliesType.Editor)
                .Where(assembly => assembly.assemblyReferences.Any(reference => reference.name == editorAssembly))
                .Select(assembly => assembly.name)
                .ToArray();
            var loaded = AppDomain.CurrentDomain.GetAssemblies().ToLookup(assembly => assembly.GetName().Name);
            var attributes = new List<IList<CustomAttributeData>>(candidates.Length);
            foreach (var name in candidates)
            {
                var assembly = loaded[name].SingleOrDefault();
                if (assembly == null)
                {
                    if (EditorBusy()) return null;
                    throw new InvalidOperationException("Play entry discovery could not inspect Editor assembly " + name + ".");
                }
                attributes.Add(assembly.GetCustomAttributesData());
            }
            return attributes;
        }

        private static void ValidateAssets(PlayEntryHost host)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneResourceMap>(host.SceneResourceMapPath) == null)
                throw new InvalidOperationException("The Play entry SceneResourceMap is missing: " + host.SceneResourceMapPath);
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(host.UiCommonPath) == null)
                throw new InvalidOperationException("The Play entry UI scene is missing: " + host.UiCommonPath);
        }

        private static void ValidatePlayerOutput(PlayEntryHost host)
        {
            if (host.Player is { } player)
            {
                var artifacts = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "..", "artifacts"));
                var destination = Path.GetFullPath(player.ArtifactsRoot);
                if (!destination.StartsWith(artifacts + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("The Player output must be inside the project's artifacts directory.");
                ContentDeliveryFiles.RejectReparseAncestors(artifacts, destination);
            }
        }
    }
}
