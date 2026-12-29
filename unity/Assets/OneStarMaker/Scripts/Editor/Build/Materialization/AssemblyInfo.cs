#nullable enable

using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("OneStarMaker.Tests.Editor")]
// アプリの build テストが internal な snapshot / AssetDatabase gateway を直接組む。
[assembly: InternalsVisibleTo("SampleGame.Tests.Editor")]
