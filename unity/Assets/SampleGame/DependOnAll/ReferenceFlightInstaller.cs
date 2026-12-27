#nullable enable

using System;
using Microsoft.Extensions.Logging;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Foundation.UpdateSystem.World;
using SampleGame.InGame.Player;
using UnityEngine;

namespace SampleGame.DependOnAll
{
    /// <summary>
    /// 設定に周回数が在る時だけ、参照フライトの駆動役を作り、登録し、解放する。無ければ何も作らず、ゲームの振る舞いを変えない。
    /// </summary>
    internal sealed class ReferenceFlightInstaller
    {
        internal const string LapsKey = "referenceFlight:laps";
        internal const string LayerId = "ReferenceFlight";

        /// <summary>入力（-100）より後、Gameplay（0）と Camera（50）より前。Camera が、その frame に動かした後の rig を追う。</summary>
        internal const int LayerOrder = -50;

        private UpdateCoordinator? _coordinator;

        internal ReferenceFlightDriver? Driver { get; private set; }

        internal void Install(AppConfig? config, UpdateCoordinator? coordinator, ILoggerFactory? loggerFactory)
        {
            var laps = config?.GetInt(LapsKey) ?? 0;
            if (laps <= 0 || Driver != null || config == null || coordinator == null || loggerFactory == null)
            {
                return;
            }

            var driver = new ReferenceFlightDriver(
                loggerFactory.CreateLogger<ReferenceFlightDriver>(),
                laps,
                config.GetBool("telemetry:profiler:enabled", true));
            if (!coordinator.RegisterElement(LayerId, driver, layerOrder: LayerOrder))
            {
                throw new InvalidOperationException("参照フライトの UpdateElement を登録できませんでした。");
            }

            Driver = driver;
            _coordinator = coordinator;
            Application.quitting += Release;

            // 起動の時に active にしておく。飛行の途中で登録すると、測る対象の活性化の gate の行を自分で増やす。
            coordinator.ActivatePendingRegistrations();
        }

        /// <summary>冪等。登録の解除は構造変更の段まで遅れうるので、先に動かなくする。</summary>
        internal void Release()
        {
            Application.quitting -= Release;
            if (Driver != null)
            {
                Driver.Deactivate();
                _coordinator?.UnregisterElement(Driver);
            }

            Driver = null;
            _coordinator = null;
        }
    }
}
