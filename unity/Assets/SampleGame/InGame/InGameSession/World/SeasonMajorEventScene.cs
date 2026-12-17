#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.Rendering.Vfx;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using UnityEngine;
using ZLogger;
using Object = UnityEngine.Object;

namespace SampleGame.InGame.World
{
    /// <summary>
    /// Season 直下の major Event Scene（例: Spring_Event_MultiCellProof）の no-UI lifecycle scene。
    /// Add / Unload は Season 枝の major Event driver が所有し、この class は Event の中身だけを持つ。
    /// <list type="bullet">
    /// <item><description>Load: anchor の VFX source をこの Scene 所有（<c>Scene(id)</c>）でロードする。</description></item>
    /// <item><description>Stable: anchor ごとに VFX をこの Scene 所有で起動する。要求の context から完了の通知先を読み、完了の受付を始める。</description></item>
    /// <item><description>完了: 受付の開始後の最初の進入で、driver が context で渡した通知先（<see cref="MajorEventCompletion"/>）へ 1 回通知する。撤去は driver が進める。</description></item>
    /// </list>
    /// </summary>
    /// <remarks>
    /// <para>
    /// 回収は Framework の <c>Scene(id)</c> 所有の経路に任せ、ここでは <c>Stop</c> しない: unload の開始（PreUnloading）で
    /// instance が壊れ、その後で Unity Scene の unload と source の解放（ReleaseScene）が進む。
    /// 親の生存は確かめない。Season の unload 中に Stable に達して起動しても、保留された unload の同じ経路が壊す。
    /// </para>
    /// <para>
    /// Stable の時点で既に完了の体積の中にいる物体は、出て入り直すまで完了にしない（受付の前の進入は捨てる）。
    /// </para>
    /// </remarks>
    public sealed class SeasonMajorEventScene : SceneBase
    {
        private readonly ILogger<SeasonMajorEventScene> _logger;
        private readonly IVfxSystem _vfx;
        // Address ではなく、この Scene の SceneResource が宣言した付随 asset の名前。
        private readonly List<(Vector3 Position, Quaternion Rotation, string AssetName)> _anchors = new();
        private readonly Dictionary<string, Object> _sources = new(StringComparer.Ordinal);
        private MajorEventCompletion? _completion;
        private bool _accepting;
        private bool _completed;

        public SeasonMajorEventScene(
            SceneResource sceneResource,
            ISceneQuery sceneQuery,
            ISceneController sceneController,
            ILoggerFactory loggerFactory,
            IVfxSystem vfx)
            : base(sceneResource, sceneQuery, sceneController)
        {
            if (sceneResource.Parent == null || sceneResource.Parent.StreamByDistance)
            {
                throw new ArgumentException("SeasonMajorEventScene requires a non-streaming Season parent.", nameof(sceneResource));
            }
            if (loggerFactory == null)
            {
                throw new ArgumentNullException(nameof(loggerFactory));
            }

            _vfx = vfx ?? throw new ArgumentNullException(nameof(vfx));
            _logger = loggerFactory.CreateLogger<SeasonMajorEventScene>();
            _logger.ZLogInformation($"Create SeasonMajorEventScene {sceneResource.Identity}");
        }

        /// <summary>完了の通知先を持っているか（OnStabled で要求の context から読んだ後に true）。test・診断用。</summary>
        internal bool HasCompletionTarget => _completion != null;

        protected sealed override UIView? SearchUIView() => null;

        protected override void OnInitialize()
        {
            foreach (var root in RootObjects)
            {
                if (root == null)
                {
                    continue;
                }

                foreach (var anchor in root.GetComponentsInChildren<MajorEventVfxAnchor>(includeInactive: true))
                {
                    var transform = anchor.transform;
                    _anchors.Add((transform.position, transform.rotation, anchor.VfxAsset));
                }

                foreach (var trigger in root.GetComponentsInChildren<MajorEventCompletionTrigger>(includeInactive: true))
                {
                    trigger.Attach(OnCompletionEntered);
                }
            }
        }

        protected override async UniTask OnLoadedImpl(CancellationToken ct)
        {
            // OnLoadedImpl はキャンセル窓の外なので、この Scene の unload はロードの完了まで保留され、
            // ReleaseScene がロードの完了より前に起きない。handle は個別に Release せず、Scene の ReleaseScene に任せる。
            foreach (var (_, _, assetName) in _anchors)
            {
                if (_sources.ContainsKey(assetName))
                {
                    continue;
                }

                Object? source;
                try
                {
                    // 付随 asset の名前で、この Scene 所有で読む。directory の Play では directory の entry から読み、Addressables には抜けない。
                    source = (await LoadAttachedAssetAsync<Object>(assetName, ct)).Value;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    // VFX は演出なので Event の失敗にしない（宣言の無い名前や directory に entry の無い build でもここで止まる）。
                    _logger.ZLogError(exception, $"Major event VFX source failed to load and stays inactive: {SceneResource.Identity} ({assetName})");
                    continue;
                }

                if (source == null)
                {
                    _logger.ZLogError($"Major event VFX source loaded nothing and stays inactive: {SceneResource.Identity} ({assetName})");
                    continue;
                }

                _sources[assetName] = source;
            }
        }

        protected override UniTask OnStabledImpl()
        {
            foreach (var (position, rotation, assetName) in _anchors)
            {
                if (_sources.TryGetValue(assetName, out var source))
                {
                    _vfx.Spawn(new VfxSpawnRequest(source, position, rotation), SceneAssetOwner).Play();
                }
            }

            // context は PreLoad の後・Unity のロードの前に入る（個体を作った要求の物だけ）。受付の開始の前に通知先を読む。
            // 通知先が無い（driver 以外の経路で出した）Event は、完了を誰にも通知しない（今までと同じ）。
            _completion = Context?.Get<MajorEventCompletion>();

            _accepting = true;
            return UniTask.CompletedTask;
        }

        protected override UniTask OnPreUnLoadedImpl()
        {
            // unload の開始の後は完了を通知しない（driver が既に unload を進めているか、枝・Session の終了による回収）。
            _accepting = false;
            _sources.Clear();
            return UniTask.CompletedTask;
        }

        private void OnCompletionEntered()
        {
            // 物理の callback の中では delegate を呼ぶだけ。unload は driver が非同期に進める。
            if (!_accepting || _completed || _completion == null)
            {
                return;
            }

            _completed = true;
            _completion.Notify();
        }
    }
}
