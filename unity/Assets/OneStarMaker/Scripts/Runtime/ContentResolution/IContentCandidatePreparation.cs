#nullable enable

using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetManagement;

namespace OneStarMaker.Runtime.ContentResolution
{
    /// <summary>
    /// 供給元が、採用された自分の候補を読める状態に整える口（まだ取っていない単位の取得・検証・登録）。
    /// <see cref="ContentRequestLoader"/> は解決の後・照合の前に、候補を返した供給元がこれを持つ時だけ待つ。
    /// </summary>
    /// <remarks>
    /// <para>
    /// probe（<see cref="IContentProvider.FindAsync"/>）では整えない。採られない候補の単位を取らないため、整えるのは loader が採った候補だけにする。
    /// </para>
    /// <para>
    /// 完了は main thread で返す（loader はその後に同期の照合と content 入口の呼び出しを続ける）。呼び手の token の取消は
    /// <see cref="System.OperationCanceledException"/> で返し、それ以外の失敗（供給の停止を含む）は loader が拒否の理由に包む。
    /// public にしない（同じ assembly の連携部分の供給元だけが実装する）。
    /// </para>
    /// </remarks>
    internal interface IContentCandidatePreparation
    {
        UniTask PrepareAsync(ContentCandidate candidate, IAssetManagement assetManagement, CancellationToken cancellationToken);
    }
}
