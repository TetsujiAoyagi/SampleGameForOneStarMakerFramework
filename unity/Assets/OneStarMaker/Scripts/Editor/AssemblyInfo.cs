#nullable enable

using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("OneStarMaker.Tests.Editor")]
// 一時措置: SampleGame の Play 入口が RuntimeLogMarkers の 2 定数だけを使う。Play 入口を Framework へ移す時に消す。
[assembly: InternalsVisibleTo("SampleGame.DependOnAll.Editor")]
