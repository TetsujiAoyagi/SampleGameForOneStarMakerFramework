# Unity の偽 null 診断

UnityEngine.Object とその派生型では、破棄済みのインスタンスが CLR 参照を保持していても、Unity の比較演算子で null と判定されます。このアナライザーは、静的型からその差が分かる式を通常の Unity コンパイルで警告するためのものです。

| ID | 対象 |
|---|---|
| OSMFN001 | 条件付きメンバーアクセスと索引アクセス |
| OSMFN002 | null 合体と null 合体代入の左辺 |
| OSMFN003 | 直接の null パターンとその否定。パターンや null リテラルを囲む括弧を含む |
| OSMFN004 | 片側が null 定数である `System.Object.ReferenceEquals`。呼び出し先を囲む括弧を含む |

生存判定には `x == null` または `x != null` を使います。呼び出しなど副作用のある式は一時変数に保存して、元の式を一度だけ評価します。参照が渡された事実を破棄後も記憶するなど、CLR の同一性を使う必要がある箇所では、意図を記述してその式の診断だけを disable / restore で囲みます。

対象は `Assets/OneStarMaker/` と `Assets/SampleGame/` 以下の C# です。生成コードと Packages は除外します。絶対パスの Unity プロジェクト名は `unity` を使用し、`/unity/Assets/`、`/unity/Packages/`、`/unity/Library/` の境界が合計 1 箇所のときに判定します。別名のプロジェクトルート、複数の境界候補、複合パターン、`switch`、`dynamic`、`object` やインターフェースに変換した後の追跡は保証範囲外です。ファイル範囲は `#line` で切り替わりません。

## offline 検証

リポジトリルートで実行します。固定 SDK 8.0.302 と、初回の復元に NuGet package が必要です。

```powershell
git lfs pull --include=unity/Assets/OSMAnalyzers/OSM.UnityNullAnalyzer.dll
pwsh -NoProfile -File tools/UnityNullAnalyzer/verify.ps1
```

検証は依存関係を lockfile で復元し、Release ビルド、配布 DLL の byte 一致、import 設定、AC1〜3 の合成コンパイルを確認します。配布物の更新は次の手順で明示的に行います。

```powershell
Push-Location tools/UnityNullAnalyzer
dotnet restore --locked-mode
dotnet build -c Release --no-restore --no-incremental
Copy-Item bin/Release/netstandard2.0/OSM.UnityNullAnalyzer.dll ../../unity/Assets/OSMAnalyzers/OSM.UnityNullAnalyzer.dll
Pop-Location
pwsh -NoProfile -File tools/UnityNullAnalyzer/verify.ps1
git add unity/Assets/OSMAnalyzers/OSM.UnityNullAnalyzer.dll
git lfs ls-files --include=unity/Assets/OSMAnalyzers/OSM.UnityNullAnalyzer.dll
```

配布物は `RoslynAnalyzer` ラベルを持つ DLL 1 件です。Roslyn 4.8.0 の API を使用し、Unity がコンパイラを通して読み込みます。[Unity の analyzer 指定](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Compilation.ScriptCompilerOptions.RoslynAnalyzerDllPaths.html)

## Unity での確認

`tools/UnityNullAnalyzer/verify-unity.ps1` は同じ SHA の登録済み checkout で `-DryRun`、別の新規 checkout で本番を実行します。初回コンパイルは既存 Library のない checkout で行います。各 case の Harness 出力には Unity ログ、XML、runner の step が残ります。

`OneStarMaker.Runtime` と `SampleGame.Common` の Bee 応答ファイルでは、DLL のパスが `-analyzer:` に指定されていることと、通常の assembly 参照に含まれないことを確認します。実ロードは両 assembly の陽性警告と、修正後に残した再コンパイル確認用の警告で確認します。配布 DLL の SHA-256 は Git LFS OID および offline の再ビルドと照合します。
