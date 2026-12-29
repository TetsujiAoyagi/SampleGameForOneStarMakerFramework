#nullable enable

using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.ContentResolution;
using UnityEngine;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// Scene の実体を読む所。個体も Director も知らず、状態を持たない。いつ読むかは中核が決め、段の実行（SceneStageRunner）が呼ぶ。
    /// </summary>
    internal interface ISceneBodySource
    {
        /// <summary>実体を読む。返した実体は個体が持ち、返す時は実体の <see cref="ISceneBody.Unload"/> が呼ばれる。</summary>
        /// <remarks>
        /// <para>例外で抜けたら、実体は段の実行へ渡っていないので、Unload は呼ばれない。取得の途中の失敗の後始末は、取得した側
        /// （loader と AssetManagement）が持つ。その unload も失敗すれば、Scene は残り、log に出る。</para>
        /// <para>Scene を取得した後に失敗しうる処理は、ここに書かず、実体を返してから <see cref="ISceneBody.GetRoots"/> で行う。
        /// 供給元の中に unload を足さない（兄弟の片付けの順と、閉鎖の後に何も始めない約束を、中核が守るため）。</para>
        /// <para>閉鎖の後に戻った load の例外の型は約束しない。Add の待ち手は閉鎖の時に決着していて、誰も受け取らない。</para>
        /// </remarks>
        UniTask<ISceneBody> Load(string identity, SceneResource resource, int priority);
    }

    /// <summary>読めた実体 1 つ。返し方は自分が知る。</summary>
    internal interface ISceneBody
    {
        /// <summary>要求時解決の loader で読んだ時の記録。ほかの読み方では null。</summary>
        ContentLoadRecord? Record { get; }

        /// <summary>Scene の根。実体が無ければ空。例外を投げると、個体は失敗し、この実体は普通の片付けで 1 回返される。</summary>
        GameObject[] GetRoots();

        /// <summary>
        /// 読んだ所へ返す。返せなければ例外を投げる。解放のやり直しで、もう一度呼ばれうる。閉鎖の後は呼ばれない。
        /// </summary>
        /// <remarks>
        /// 閉鎖の時は、直後の AssetManagement.ReleaseAll が台帳の印と token を片付け、Scene は Play の終了で Unity が解体する。
        /// 台帳の外に返す物を持つ供給元は、閉鎖の時の返し方を自分で決める必要がある。
        /// </remarks>
        UniTask Unload();
    }
}
