#nullable enable

using System;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.Telemetry;

namespace OneStarMaker.Runtime.AssetTelemetry
{
    /// <summary>AssetManagement が知らせる content の Scene の load を、計測が有効な時だけ計測につなぐ。</summary>
    internal sealed class ContentSceneLoadObserver : IContentSceneLoadObserver
    {
        private readonly Func<LoadProbeTelemetry.Point> _capture;
        private readonly Func<long> _now;

        internal ContentSceneLoadObserver()
            : this(LoadProbeTelemetry.Capture, LoadProbeTelemetry.ObservationMicroseconds) { }

        internal ContentSceneLoadObserver(Func<LoadProbeTelemetry.Point> capture, Func<long> now)
        {
            _capture = capture ?? throw new ArgumentNullException(nameof(capture));
            _now = now ?? throw new ArgumentNullException(nameof(now));
        }

        // 有効かは load ごとに読む。起動処理がこれを作るのは計測の水準を決める前なので、生成の時に読むと常に Off になる。
        public IContentSceneLoadObservation? Begin()
            => AppTelemetry.IsEnabled ? new ContentSceneLoadProbe(_capture(), _now) : null;
    }
}
