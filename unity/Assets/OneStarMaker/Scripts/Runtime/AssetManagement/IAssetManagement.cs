#nullable enable

using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetDescriptions;
using UnityEngine;

namespace OneStarMaker.Runtime.AssetManagement
{
    /// <summary>
    /// アセットとシーンのロード寿命をスコープ付きで一元管理する。
    /// </summary>
    public interface IAssetManagement
    {
        /// <summary>
        /// 指定キーのアセットを非同期ロードし、owner の寿命に紐付ける。同じキーのロードが走っていれば合流する。
        /// <paramref name="ct"/> が止めるのは、この要求の待ちだけで、合流したほかの要求は続く。取得が確定した後の取消は効かず、handle が
        /// 返る。取り消し済みの token を渡した要求は、アセットが読み込み済みでも取消で終わる。
        /// </summary>
        /// <exception cref="System.OperationCanceledException">取得の確定までに ct が取り消されたか、Bind 先が破棄された。</exception>
        UniTask<IAssetHandle<T>> LoadAssetAsync<T>(AssetKey key, AssetOwner owner, CancellationToken ct = default)
            where T : Object;

        /// <summary>Content Directory のアセットを非同期ロードし、owner の寿命に紐付ける。</summary>
        /// <exception cref="System.OperationCanceledException">取得の確定までに Bind 先が破棄された。</exception>
        UniTask<IAssetHandle<T>> LoadContentAssetAsync<T>(string logicalKey, string representation, AssetOwner owner, CancellationToken ct = default)
            where T : Object;

        /// <summary>Content Directory の Scene をロードする。確定には要求時の管理側の寿命が必要。</summary>
        /// <exception cref="System.ObjectDisposedException">ReleaseAll 中の要求、または ReleaseAll をまたいで確定しようとした要求。</exception>
        UniTask<ISceneHandle> LoadContentSceneAsync(string sceneIdentity, string representation, SceneLoadOptions options = default, CancellationToken ct = default);

        UniTask<GameObject> InstantiateContentAsync(string logicalKey, string representation, Transform? parent = null, bool worldSpace = false, CancellationToken ct = default);

        /// <summary>Bootstrap 用に App スコープで同期ロードする。</summary>
        IAssetHandle<T> LoadAppAssetSync<T>(AssetKey key) where T : Object;

        /// <summary>
        /// シーンを非同期ロードする。寿命キーとなる sceneIdentity は呼び出し側から明示的に渡す。
        /// （埋め込み SceneAssetDescription は SceneIdentity をシリアライズしないため desc には依存しない。）
        /// </summary>
        /// <exception cref="System.ObjectDisposedException">ReleaseAll 中の要求、または ReleaseAll をまたいで確定しようとした要求。</exception>
        UniTask<ISceneHandle> LoadSceneAsync(
            string sceneIdentity,
            SceneAssetDescription desc,
            string variant = "",
            SceneLoadOptions options = default,
            CancellationToken ct = default);

        /// <summary>
        /// 指定シーン本体を backend（Addressables 等）経由でアンロードする。
        /// 通常の gameplay で呼ぶのは、SceneDirector の撤去だけ（Unity の Scene の unload の段）。
        /// 所有アセットの解放は続けて <see cref="ReleaseScene"/> が担当する。
        /// </summary>
        UniTask UnloadSceneAsync(string sceneIdentity, CancellationToken ct = default);

        /// <summary>Prefab を生成し、生成 GameObject の破棄時にインスタンス寿命を解放する。</summary>
        UniTask<GameObject> InstantiateAsync(
            AssetKey key,
            Transform? parent = null,
            bool worldSpace = false,
            CancellationToken ct = default);

        /// <summary>
        /// owner の種類にかかわらず、このハンドルの取得一回分を明示解放する。
        /// 自動回収済み、明示解放済み、または別の管理インスタンスが発行したハンドルでは何も変えない。
        /// 共有中は <see cref="IAssetHandle.IsValid"/> が true のままでも、同じ取得は二度返せない。
        /// </summary>
        void Release(IAssetHandle handle);

        /// <summary>
        /// 指定シーン identity が所有するアセットだけを解放する（撤去の最後の、所有の解放専用）。
        /// シーン本体の backend Unload は行わない。
        /// registry に「まだ Unload されていない Scene 本体」が残っている状態で呼ぶと
        /// <see cref="System.InvalidOperationException"/> を投げる
        /// （先に <see cref="UnloadSceneAsync"/> するか、teardown なら <see cref="ReleaseAll"/> を使うこと）。
        /// Scene 本体を載せずに <c>AssetOwner.Scene</c> だけで所有しているアセットは、従来どおり解放できる。
        /// </summary>
        void ReleaseScene(string sceneIdentity);

        /// <summary>
        /// プロセス／Play Mode 終了向けの同期 teardown。
        /// Unity 側が既に Scene を解体している前提のため、Addressables の Scene Unload は呼ばない。
        /// 未アンロード扱いの Scene を台帳上だけ MarkUnloaded し、全アセットを同期解放する。
        /// Application.quitting / SubsystemRegistration から Initializer.ReleaseAll 経由で呼ばれる。
        /// </summary>
        /// <remarks>
        /// 実行中の新規 Scene ロードと、境界をまたいで成功した旧ロードは管理ハンドルを返さない。
        /// Unity が動き続ける場合、旧 Scene と native handle が残りうる。
        /// 実 Scene の回収と、同名 Scene を後で再利用する場合の挙動は保証しない。
        /// </remarks>
        void ReleaseAll();
    }
}
