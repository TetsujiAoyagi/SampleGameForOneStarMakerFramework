#nullable enable

using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("OneStarMaker.Tests")]
[assembly: InternalsVisibleTo("OneStarMaker.Tests.Editor")]
[assembly: InternalsVisibleTo("OneStarMaker.Editor")]
// 移したアプリの EditMode は SceneBase の寿命フックと AssetManagement のテスト用コンストラクタを使う。
// これらを本番 API にせず、移先の SampleGame.Tests だけに見せる。
[assembly: InternalsVisibleTo("SampleGame.Tests")]
// Content Directory の統合テストはアプリの bootstrap 合成と一緒に SampleGame.Tests.Editor へ置いた。
// RegisterVerified などの internal を本番 API にせず、そのテストアセンブリだけに見せる。
[assembly: InternalsVisibleTo("SampleGame.Tests.Editor")]
// installer と cache が使う staging の移動の再試行（ContentStagingMove）を、content の build と publish（Editor）も同じ規則で使う。
[assembly: InternalsVisibleTo("OneStarMaker.Build.Content")]
