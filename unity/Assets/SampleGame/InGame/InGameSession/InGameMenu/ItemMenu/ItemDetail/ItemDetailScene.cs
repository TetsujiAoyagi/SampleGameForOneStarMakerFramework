#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OneStarMaker.Runtime.SceneSystem;

namespace SampleGame.InGame.Menu
{
    /// <summary>Item の詳細の画面の Scene。開いた側が <see cref="SceneContext"/> に入れた Item を、View に渡す。</summary>
    public sealed class ItemDetailScene : InGameMenuChildScene
    {
        public ItemDetailScene(SceneResource sceneResource, ISceneQuery sceneQuery, ILoggerFactory loggerFactory)
            : base(sceneResource, sceneQuery, loggerFactory)
        {
        }

        /// <inheritdoc />
        protected override async UniTask OnLoadedImpl(CancellationToken ct)
        {
            await base.OnLoadedImpl(ct);
            var view = UIView as ItemDetailView;
            if (view == null)
            {
                throw new InvalidOperationException("ItemDetail.unity に ItemDetailView がありません。");
            }

            // 中身の無い詳細を見せるより、ロードの失敗として一覧へ戻す。
            view.Item = Context?.Get<ItemData>()
                ?? throw new InvalidOperationException("ItemDetail を開く時に Item が渡されていません。");
        }
    }
}
