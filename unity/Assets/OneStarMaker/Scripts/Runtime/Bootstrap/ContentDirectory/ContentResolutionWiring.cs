#nullable enable

using System;
using System.Linq;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.ContentResolution;
using UnityEngine;

namespace OneStarMaker.Runtime
{
    /// <summary>要求時解決の配線の結果。配線しなかった時は <see cref="Loader"/> が null で、fallback の表現は空。</summary>
    internal readonly struct ContentResolutionWiringResult
    {
        internal ContentResolutionWiringResult(ContentRequestLoader? loader, string fallbackRepresentation, bool hasSnapshotProvider)
        {
            Loader = loader;
            FallbackRepresentation = fallbackRepresentation;
            HasSnapshotProvider = hasSnapshotProvider;
        }

        internal ContentRequestLoader? Loader { get; }
        /// <summary>SceneDirector が要求に明示する fallback の表現。</summary>
        internal string FallbackRepresentation { get; }
        /// <summary>loader の policy の先頭に Editor の Play の複製（snapshot）の供給元を置いたか。Player では常に偽。</summary>
        internal bool HasSnapshotProvider { get; }
    }

    /// <summary>
    /// 登録した directory を要求時解決の供給元にする配線。組み立ての判断は <see cref="RegisteredDirectoryRoute"/> が持ち、
    /// ここは呼び出しと log と、Editor の Play の複製の供給元の据え付けだけを置く。状態を持たない。
    /// </summary>
    internal static class ContentResolutionWiring
    {
        /// <summary>content の解決の log の接頭辞（Editor の Play 入口の record がこの接頭辞で起動の結果を拾う）。</summary>
        internal const string LogPrefix = "[AppInit] Content resolution: ";

        /// <summary>
        /// loader を作り、1 行出す。検証済みでない登録は配線せず、理由を 1 行出して直接の経路で動く。
        /// 検証済みの登録で route が投げた例外は握らない（起動の失敗にする。黙って直接の経路で Play を続けない）。
        /// </summary>
        /// <param name="expectsEditorSnapshots">この Play が Editor の Scene の複製を宣言したか。</param>
        internal static ContentResolutionWiringResult Wire(ContentDirectorySession session, AssetManagement.AssetManagement assetManagement,
            bool expectsEditorSnapshots)
        {
#if UNITY_EDITOR
            var snapshot = expectsEditorSnapshots ? CreateEditorSnapshotProvider() : null;
            RegisteredDirectoryRoute? route;
            string notCreatedReason;
            var created = snapshot == null
                ? RegisteredDirectoryRoute.TryCreate(session, assetManagement, out route, out notCreatedReason)
                : RegisteredDirectoryRoute.TryCreate(session, assetManagement, snapshot.Value.Provider, out route, out notCreatedReason);
            if (!created)
#else
            if (!RegisteredDirectoryRoute.TryCreate(session, assetManagement, out var route, out var notCreatedReason))
#endif
            {
                Debug.Log($"{LogPrefix}wired=false reason={notCreatedReason}");
                return new ContentResolutionWiringResult(null, string.Empty, false);
            }

            Debug.Log(FormatWired(route!));
            var hasSnapshotProvider = false;
#if UNITY_EDITOR
            if (snapshot != null)
            {
                // 預け元を据えて宣言の identity を予約する（以後、その identity は directory の content 入口から読めない）。
                // 予約の時点で同じ identity の Scene が台帳にあれば例外で、起動の失敗にする。
                assetManagement.InstallAdoptedSceneSource(snapshot.Value.Source);
                hasSnapshotProvider = true;
                Debug.Log($"{LogPrefix}snapshot provider={snapshot.Value.Provider.Id} " +
                          $"scenes={snapshot.Value.Provider.DeclaredCount} requested={snapshot.Value.RequestedCount}");
            }
#endif
            return new ContentResolutionWiringResult(route!.Loader, route.FallbackRepresentation, hasSnapshotProvider);
        }

        /// <summary>
        /// 配線に成功した時の 1 行。単位の session の route は base の層の供給元を持たない（<see cref="RegisteredDirectoryRoute.Provider"/> は投げる）ので、
        /// 単位の供給元の id と identity を出す。
        /// </summary>
        internal static string FormatWired(RegisteredDirectoryRoute route)
        {
            if (route == null) throw new ArgumentNullException(nameof(route));
            var provider = (IContentProvider?)route.UnitsProvider ?? route.Provider;
            var identity = route.UnitsProvider != null ? route.UnitsProvider.Identity : route.Provider.Identity;
            // 単位の route に上書きの層があれば、上書きの供給元の id も書く（Provider は単位の route で投げるので読まない）。
            var overlay = route.UnitsProvider != null && route.OverlayProvider != null ? " overlayProvider=" + route.OverlayProvider.Id : string.Empty;
            return $"{LogPrefix}wired=true provider={provider.Id} contentSet={identity.ContentSet} " +
                   $"revision={identity.Revision} target={identity.Target} manifestSha256={identity.Digest}{overlay}";
        }

#if UNITY_EDITOR
        /// <summary>
        /// 預け元と供給元を、bridge にある同じ宣言の instance から作る。宣言が無ければ null で、
        /// 複製を宣言したのに供給元が無い Play は起動の計画が起動の失敗にする。
        /// </summary>
        private static (EditorSnapshotSceneSource Source, EditorSnapshotProvider Provider, int RequestedCount)? CreateEditorSnapshotProvider()
        {
            var declaration = EditorPlaySnapshotBridge.Declaration;
            var loadScene = EditorPlaySnapshotBridge.LoadScene;
            if (declaration == null || loadScene == null)
                return null;

            var source = new EditorSnapshotSceneSource(EditorPlaySnapshotIntake.ToDeclaredScenes(declaration), new UnityEditorSnapshotSceneIo(loadScene));
            // 表現の指定が無い要求に申告する表現は、directory が代わりに返す Full と同じ値にする。
            var provider = new EditorSnapshotProvider(source, ContentEntryMatch.Full);
            return (source, provider, declaration.Count(x => x.RequestAtStartup));
        }
#endif
    }
}
