# Unity の破棄済みオブジェクトを見落とす null 判定をコンパイル時に警告する

## 0. メタデータ

- type: `slice`
- status: `B`（revision 1、外部レビュー差し戻しの修正・offline 検証完了）
- branch: codex/unity-fake-null（base は develop）
- implementation base commit: b5633d9a829b15ed7bd2b06fc02905df68cc620e
- implementation head commit: 99ed1556903ce880735633b5b470428b5bf80f5c
- A3 凍結記録: 2026-12-24、owner が第 2 巡の阻害指摘なしを条件に revision 1 の凍結と B 着手を承認。対象 1c5b10a6257ccbb8491eeba9094a725a8cc7158a とレビュー対象の一致を確認し凍結。
- risk: high（全 assembly のコンパイラに DLL を載せる。依存と配布を検証する）
- owner: 統合担当、凍結とマージは owner
- created: 2026-12-24
- expires: 2027-02-28 または harvest
- harvest to: tools/UnityNullAnalyzer/README.md と tools/contract-audit.ps1 の検査範囲
- Phase A と初回 Phase B snapshot は受領側が期待 hash と Git を照合済み。修正後の B snapshot と旧 head のレビュー・DryRun 証拠はローカル固定済み（未昇格）。取得案内は専用 task のローカル引継ぎに保全。判定 C 用の証拠と最終監査用 blind bundle は未生成。
- 引継ぎ票: 次は修正差分の発見 C・独立・外部実装レビュー。凍結版と修正後の固定差分・offline 原記録を照合する。独立担当には他の所見を渡さない。AC4 はレビュー収束後に修正 SHA の登録済み checkout で DryRun を取得し、別の新規 checkout で本番を実行する。動作確認は対象なし。

## 1. 目的と対象外

- 目的: OSM と SampleGame の Unity C# を書く際、破棄済み UnityEngine.Object を生存扱いする null 判定の誤りを、通常のコンパイルで人間と AI が発見し修正できるようにする。
- 利用者: このリポジトリで Unity C# を変更する開発者と AI エージェント。
- 現況: AGENTS.md は生存判定に == null / != null を求める。tools/contract-audit.ps1 の50行付近は文字検索の誤報を理由に目視へ委ねている。VfxHandle.cs:81 の IsAdopted は配置時の参照の有無を記憶し、破棄後も true を保つ。機械置換はこの意味を壊す。
- 制約: ProjectVersion は 6000.6.9f1。手元の同版の DotNetSdk 内 Roslyn/bincore の CSharp は assembly 4.10.0.0。既存の Bee の Runtime 応答ファイルには C# 9 と MessagePack の analyzer 指定がある。既存環境の参考観測であり本 DLL の動作証拠ではない。
- 対象外: 自動修正、寿命の実行時追跡、全違反の一括修正、警告のエラー化、IDE 固有拡張、一般の nullable 診断、他の規約。

| UC | 利用者が決める入力と理由 | 自動導出・既定 |
|---|---|---|
| 変更する | 開発時に C# と意図した判定を書く。変更対象そのもの | 通常の LFS 展開済み checkout で Unity が再コンパイル。型・箇所を導出し Console とコンパイルログに警告。個別設定不要 |
| 直す | 開発時に生存確認なら明示比較へ変更。参照そのものを調べる必要がある時だけ理由と局所抑制をレビューに示す | 次のコンパイルで当該警告が消える。他行の診断は残る |

### 採用判断

[Microsoft.Unity.Analyzers の診断一覧](https://github.com/microsoft/Microsoft.Unity.Analyzers/blob/main/doc/index.md) の UNT0007、0008、0023、0029 は順に合体、条件付きアクセス、合体代入、null パターンの候補。ReferenceEquals の専用診断は一覧で確認できない。既定の全規則・抑制器を持ち込むと対象外の診断にも影響し得る。文書比較であり実行評価ではない。

外部単体では契約の穴が残り、併用では追加 DLL、他規則の選別と重複対策も維持する。このため **Roslyn API を利用して専用 DiagnosticAnalyzer を一つ作る**。外部のソースを転用しない。Unity の [RoslynAnalyzer 指定](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Compilation.ScriptCompilerOptions.RoslynAnalyzerDllPaths.html) を使い、6.6 での成立は AC4 で判定する。

## 2. 意思決定と受け入れ境界

**問い**　通常の Unity コンパイルで、静的型から分かる危険な判定だけを修正可能な位置で指摘できるか。

**進める最低条件**

- I1 通常の CLR 判定と明示的な Unity 比較を誤報せず、既存の実行結果を変えない。VfxHandle、SceneBase（IDisposable）、各種 ReferenceEquals の用例を調査。object への暗黙変換や同名 API で型を取り違え得る。全既存箇所の意図は未確認。
- I2 Runtime・Editor の参照や他社コードの診断を増やさない。Assets 直下の DLL は広く読まれる。既存の Packages 内 analyzer と asmdef 配置、.gitattributes の DLL 指定を確認。実際の import と生成コードの扱いは未確認。
- S1 対象の各式で一意の警告が出て明示比較で消える。
- S2 配布したバイナリで OSM・ゲームの両側に届き、読込失敗や無実行を成功扱いしない。

| 受け入れ条件 | 検証例と合格条件 | 対応 |
|---|---|---|
| AC1 | x が対象型なら x?.name、x?[0]（索引を持つ派生型）、x ?? y、x ??= y、x is null、x is not null、object.ReferenceEquals(x,null) と逆順で各演算子・メソッド名に Warning 1 件。別名、完全修飾、否定、名前付き引数、var、nullable 注釈、T : Component、入れ子の別演算子も各々確認。明示比較へ変更すると 0 | S1 |
| AC2 | x == null、null != x、if (x)、通常クラス、同名異型、独自 ReferenceEquals、object / interface 変数、無制約 T、Unity 型を右辺にだけ置く合体、非 null 同士の同一性比較は 0。LocalSuppression は同一ファイルで UnityEngine.Object? placed に対する `!ReferenceEquals(placed, null)` を理由付きの `#pragma warning disable OSMFN004` の前、抑制中、対応する restore の直後に置く。各 ReferenceEquals の OSMFN004 は順に 1、0、1 件。型不明や Unity 参照のない compilation で例外なし | I1 |
| AC3 | 同じ陽性式を対象外 path・生成コードへ置くと 0。同一 fixture で絶対形の /repo/unity/Assets/OneStarMaker/X.cs は 1、/repo/unity/Packages/pkg/Assets/OneStarMaker/X.cs と /unity/Assets/OneStarMaker/repo/unity/Packages/pkg/X.cs は 0。別 compilation の型を再利用しない。配布 DLL と再ビルドの一致、import 設定、既存 asmdef・実行コード・他 analyzer の不変を照合。欠損・LFS pointer・古い DLL は検査失敗 | I2,S2 |
| AC4 | 実 Editor コンパイルで §5 の陽性位置と ID が一致し陰性位置は 0。実行時参照なし。通常版で新規の未処理警告を残さず VFX の既存 test が通る | I1,I2,S1,S2 |

### 診断の仕様

- OSMFN001（条件付きアクセス）、002（?? と ??=）、003（直接の null パターンとその not）、004（System.Object.ReferenceEquals の片側が null 定数）。全て既定 Warning、先頭辞は共通。メッセージに静的型、破棄済みを見落とす理由、== null / != null の修正例を含める。004 は「参照の有無が目的なら意味を確認」とも伝える。副作用がある場合は一時変数で一度だけ評価する旨を診断またはそのリンク先で案内。
- compilation ごとに UnityEngine.CoreModule の UnityEngine.Object を解決。実型の基底列・型パラメータの有効な制約を辿り SymbolEqualityComparer.Default で判定。ReferenceEquals は解決済みメソッドの同一性と暗黙変換前の引数を使う。明示的に object 化した後の追跡、複合パターン、switch、dynamic は保証外。二者の同一性一般は機械判定外で目視継続。常時契約は緩めない。
- Roslyn の生成コード除外を有効化。SourceScope は物理ファイルの区切りを / に揃え、.. を含む入力を拒否。相対形は先頭が Assets/OneStarMaker/ または Assets/SampleGame/ の .cs のみ。絶対形はこの repo の Unity project ディレクトリ名 unity を境界に、/unity/Assets/、/unity/Packages/、/unity/Library/ の出現が合計ちょうど一つの時だけその境界から project 相対化して同じ判定を行う（大文字小文字を区別し、部分一致で Assets を探さない）。候補が複数ある絶対形は誤報を避けて診断しない。これと別名の project root は保証外として README に明記。Packages、Assets/Packages、類似接頭辞、生成された木、空 path は除外。#line の表示名で対象を決めない。
- 本診断の既存警告は C の初回コンパイルで全件分類して場所と理由を §7 に残す。VfxHandle の当該式だけ理由付き pragma disable / restore OSMFN004 を許可。既存の他の陽性は件数を記録し後続へ。新規とはこの差分で追加された危険な式を指す。全体抑制・既存警告の黙殺・警告を消すためのキャストは禁止。

分割判断は、診断と配布が揃って初めて同じ問いに答えられるので一体とする。既存箇所の意味変更は別の理由で失敗するので後続候補 UNITY_FAKE_NULL_CLEANUP、CI で製品の新規違反を拒否するかは UNITY_FAKE_NULL_GATE に分離する（ともに未着手）。全 AC 成立かつ反証なしで GO・終了。未達、観測不能、例外は NO-GO として原因を切り分ける。例外承認・決定記録（以後ここへ担当・版・理由・適用点を追記）・未決事項はなし。

## 3. 責務マップ

増分は概算。新規は全て 0 行から。tools の namespace は OSM.UnityNullAnalyzer。下記以外の製品 API、asmdef 参照、寿命、SceneState は変更しない。

| 配置 | 現在 → 増分 | 変更理由、所有・依存・テスト境界 |
|---|---|---|
| tools/UnityNullAnalyzer/UnityNullAnalyzer.csproj、packages.lock.json、global.json | 新規 +35/+100/+6 | 開発ツールのビルド依存・再現性。ビルド単位。AC3 |
| 同 FakeNullAnalyzer.cs、UnityObjectType.cs、SourceScope.cs | 新規 +180/+65/+45 | 順に構文と診断の登録、静的型の判定、対象ファイル判定。公開は発見用 analyzer のみ。Roslyn だけに依存し状態は compilation 内、残り internal。AC1〜3 |
| 同 Tests/Probe.csproj、Tests/Program.cs、Tests/Cases.cs、Tests/packages.lock.json | 新規 +25/+110/+160/+100 | .NET 8 の独立実行。順に参照、合成 compilation の生成と照合、例の一覧、復元固定。process 内で完結、Unity 不要。AC1〜3 |
| 同 verify.ps1、README.md | 新規 +80/+55 | 配布の同一性検査と更新方法・利用例。実行ごとに読み取り、AC3 |
| unity/Assets/OSMAnalyzers.meta、同フォルダ内 OSM.UnityNullAnalyzer.dll と .meta | 新規 +10/バイナリ/+60 | Unity compiler が所有する配布物。asmdef 外で両領域に届かせる。AC3〜4 |
| VfxHandle.cs（OneStarMaker/Scripts/Runtime/Rendering/Vfx/Implements） | 394 +3 | 既存意図の局所説明のみ。実行文不変。AC2,4 |
| tools/UnityNullAnalyzer/verify-unity.ps1、同 positive.patch・fixed.patch | 新規 +120/+40/+40 | Harness の case と陽性・陰性 fixture の投入。run 内に限定。各 patch は UTF-8、C# 対象と同じ改行規則で作り B が git apply --check で事前確認。独立に base の両ファイルに適用する恒久入力。Add-ScenarioCase の -Patches に checkout 相対で渡す。AC4 |
| .github/workflows/offline-checks.yml、tools/contract-audit.ps1 | 129 +18、380 ±4 | 前者は独立 job を起動、後者は目視境界の説明だけ更新。判定ロジックを重複させない。AC3 |

新規ファイルは独立した変更理由で分割済み。ロックは生成単位を維持する。ツールの入出力は判定クラスに持ち込まない。

## 4. 実装計画

1. tools 側で netstandard2.0、Microsoft.CodeAnalysis.CSharp 4.8.0（PrivateAssets=all、共通 API に限定）、SDK 8.0.302 固定、locked restore、Release deterministic、PathMap と DebugType=none で組む。Tests のソースを本体 glob から除外。UnityEngine 参照をリンクしない。並列実行を許容し static に symbol を保持しない。
2. §5 の fixture を先に作り、診断実装後に通す。verify.ps1 は自身の directory で SDK を解決し毎回再ビルド、配布実体と byte 比較、meta と test 結果を検査。失敗は非 0。通常実行で配布先を更新しない。README に明示更新手順を記載。
3. DLL だけを既存 LFS 規則で登録。固定 GUID、RoslynAnalyzer ラベル、Any Platform・Editor・Player の通常プラグイン読み込みを全て無効化。依存 DLL、PDB、CodeFix は配らない。CI の別 job は windows-latest、checkout 後に git lfs pull --include=unity/Assets/OSMAnalyzers/OSM.UnityNullAnalyzer.dll で当該 DLL だけ取得、setup-dotnet で同 SDK、verify.ps1 を実行。既存 job は維持。
4. 実機 case を用意。Unity 側の編集は #nullable enable を先頭に置き record 禁止、path は相対150字以内。既存の Unity 資産や他の analyzer を書き換えない。実行意味、依存、保証、配布方法を変える必要が出れば A へ。原因不明は観測を絞り、単なる API の呼び方は B で調整。

## 5. テストとレビュー計画

- 起点は pwsh tools/UnityNullAnalyzer/verify.ps1。Unity の起点 filter は OneStarMaker.Tests.Rendering.Vfx.VfxSystemAdoptTests。B は offline のみ、Unity テスト・Build は C。動作確認の独立操作は対象なし。
- GO 候補の判定必須は以下。offline は verify.ps1 から dotnet run --project Tests/Probe.csproj -c Release で全群を呼び、各群の実行数・失敗を出す。全群実行、各群 1 件以上、失敗 0 が必要。実装とは別に式ごとの期待 ID・位置・件数を fixture に書く。合成 CoreModule を別 assembly として emit し、正常例はコンパイルエラー 0 を先に検査。型不明例の意図したエラーだけ別扱い。

| AC | 必須 test 完全名・経路 |
|---|---|
| 1 | OSM.UnityNullAnalyzer.Tests.Cases.Operators |
| 2 | OSM.UnityNullAnalyzer.Tests.Cases.NonTargets、OSM.UnityNullAnalyzer.Tests.Cases.LocalSuppression |
| 3 | OSM.UnityNullAnalyzer.Tests.Cases.ScopeAndIsolation、verify.ps1。比較関数を一時領域の欠落、pointer、1 byte 変更でも実行し拒否を確認。git diff と meta、LFS 登録を照合 |
| 4 | 下記の実機 case と通常版。全 3 case で OneStarMaker.Tests.Rendering.Vfx.VfxSystemAdoptTests.Adopt_RegistersOnly_ThenStartsAtFirstReflectionPoint を filter に指定し XML に同名 Passed、失敗 0、正常終了を確認 |

**実機経路**　判定 C の実行担当が Windows、指定版、LFS 復元済み、Editor を閉じた状態で行う。B が作る driver は tools/Harness/Scenario.psm1 のみを import し、`New-Scenario -Name unity-null -Checkout E` で E を宣言する。呼び出しは `pwsh tools/UnityNullAnalyzer/verify-unity.ps1 -Commit <対象SHA> -RunId <新規ID> -CheckoutPlace <短い親>`。Commit、RunId、CheckoutPlace、DryRun を Invoke-Scenario に渡し、終了コードを返す。process 管理と patch の復元は基盤に任せる。

- 事前確認は別 RunId と専用の短い親を選び、その直下の `unity-null-E` を E とする。同じ repo で `git worktree add --detach <E> <対象SHA>`、LFS 展開と clean を確認し、`pwsh tools/Harness/scenario-checkout.ps1 -Operation register -Path <E>` を実行する。上記呼び出しに `-DryRun` を付け、CheckoutPlace に E の親を渡す。全 3 case の進行、patch 適用・復元と終了コード 0 を確認する。DryRun は checkout を作成・切替せず、Unity を起動しない。step、XML、ログ、Bee 応答ファイルの採取・照合は本番だけで行う。事前確認の成功を AC4 の合格に数えない。
- 本番は別の未使用の短い親と新規 RunId で、同じ SHA を指定し `-DryRun` を外す。基盤が作った E で通常版開始前に unity/Library 不在と LFS 実体を確認し、違えば止める。以下の 3 case は同じ E で順に `Invoke-ScenarioTests -Context $Context -WithGraphics -Filter <上記完全名>` を実行する。

1. 初回コンパイルの通常版（Library がない新しい検証先）で対象全域の既存警告を収集。Unity.log、対象の Bee 応答ファイルの analyzer 入力と通常参照、DLL の内容 hash を保存。読み込み失敗、分析例外、対象 DLL の通常参照、想定外の新規警告は不合格。
2. 同じ head の検証専用 case（positive.patch） で Runtime/AssemblyInfo.cs（OSM）と SampleGame/Common/AssemblyInfo.cs の末尾に、互いに異なる未呼出クラスを固定 patch で追加。各々 GameObject x の x?.name、x ?? x、x is null、object.ReferenceEquals(x,null) を別行に、明示比較と string の条件付きアクセスを陰性行に置く。行を記録し強制的に再コンパイルさせる。ログの重複転記は物理 path・行列・ID で一意化。各ファイル 4 箇所、計 8、陰性 0。ログが取れない場合も成功にしない。復元を確認。
3. 復元済みの同じ head に fixed.patch で同じクラスの修正版を追加する。4 式をそれぞれ明示比較で分岐し、当該診断 0 を両ファイルで確認。各クラス末尾に別の x?.name を 1 件ずつ残し、再コンパイルと診断の稼働を確認する（計 2）。復元後に検証用差分が残らないこと。
4. 判定担当が head、patch、step、XML、ログ、応答ファイル、offline 出力と期待位置を突き合わせる。既存の scenario に patch と batch の実績あり。本 DLL の実ロードと警告採取は未確認。初回確認は Phase C（Unity テスト必須）。不成立なら import・観測支援を切り分け B へ、条件変更は A へ。原記録は evidence に保持、所見を分けて blind bundle で監査へ。

機械検査は docs-audit、contract-audit、上記 offline job。誤実装 patch はなし（陽性入力で直接観測）。高コスト証拠は上記実機 3 case をレビュー後に各 1 回。照合 script はなし、判定担当が原記録と表を直接比較。目視による人間判断なし。全回帰の除外なし。監査と依頼した外部実装レビュー後に最終 head で pwsh tools/run-tests.ps1 -WithGraphics を空 filter で 1 回。既知の終了 stall は Harness の停止規則と全回帰限定の例外を守る。

A0・A1 は OpenAI Codex（GPT-6）。C' は未関与の新規担当を予約、可能なら別系列。実装と判定を分離し同じ固定入力の所見を隔離する。

### 5.1 A2 の独立レビューと A3 の採否

- A2 は OpenAI GPT-6 の別 session に入力を分離。相互の所見を渡していない。同系列であるため共通の見落としの可能性がある。統合は主担当。
- 目的担当（原文 SHA-256 D780A52E3F92EA166F5AC7106BCEF0EB8C69C3BF095EC464B5C86FB93CF4471B）。採用。入力追加なし、両側での型判定、安定した診断と一度だけ評価する直し方を維持。初稿では実機での修正後の消失が弱く、別の陽性を残した修正版を追加した。目的・利用者の変更なし。
- 代替構成担当（初稿非開示、A0 のみ）。型限定・局所抑制・両領域の実測を採用。外部単体の試験を先行させる案は不採用。§1 の規則範囲に加え、他診断の制御を要し、専用規則の実装がいずれにせよ残るため。
- 構造担当（§0 の固定 base、初稿 SHA-256 51091FB24844F76F58A3EC2460B35378B0BD8D145735AF92515F4DDE52CAE03B）。採用。固定 patch を責務表へ追加し、再利用した Library による警告の欠落を避ける。全件分類は初回実機の C が行う。Packages 内に同名フォルダがある反例を採用し、絶対形の境界と陰性例を追加。VFX は実行文不変を差分で照合。
- 構造担当の差分再確認（同 base、統合途中 SHA-256 822FD3ABD7E542AC4622BA70FEE335039CE3E5F7FA1BA6D44CA6C3F0C8BA080D）。先の 3 件は解消。追加の反例を採用し、checkout の親にも境界候補がある場合の除外と AC3 の負例を追加。AC4 は全 3 case と明記。2 巡後のため読み直しを重ねず境界の例を照合。目的・利用者の変更なし、保留なし。
- [外部計画レビュー第 1 巡](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/346#issuecomment-8032126920)（34c9919c、2026-12-24）。レビュー後に同じ Codex セッションが統合を引き継いだ。以下 2 件を採用。保留なし。
  - AC4 の事前確認。Scenario.psm1 の Open-ScenarioInvocation は DryRun 時に use 以外を拒む。登録済みの同一 SHA を事前確認に使い、本番の新規 checkout と分けた。Invoke-ScenarioTests の dry-run 応答には step がないため、実測の照合は本番に限定した。
  - AC2 の局所抑制。VfxHandle と同じ非修飾呼び出しを抑制の前後にも置き、呼び出し自体の検出漏れを抑制成功と取り違えないようにした。
- A2 の再レビューは不要。目的・利用者・診断対象・責務配置は不変。既存の抑制条件を具体化し、既存 Harness の手順を修正した。実機 3 case の合否と実行回数は変わらない。

- [外部計画レビュー第 2 巡](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/346#issuecomment-8032531436) で前巡 2 件の解消と阻害なしを確認。AC3 の具体例を採用。同じ analyzer に別々の CoreModule の間に Unity 参照なしの通常型を挟んで渡し、同一の式・パスで 1、0、1 件を確認する。既存の compilation 分離の検証例で、条件・目的・構造に変更はなく A2 の再実施は不要。

## 6. Phase B 実装結果

- 担当は OpenAI Codex（GPT-6）。専用 worktree で revision 1 の凍結 commit、実装 base、作業ツリーと PR の状態ブロックを照合。ローカルの workflow task `unity-fake-null` を開始した。
- OSMFN001〜004 の Warning と物理パスの範囲判定、compilation 内で完結する型解決を実装した。配布 DLL は .NET SDK 8.0.302、Roslyn 4.8.0、netstandard2.0。固定 GUID の `RoslynAnalyzer` importer と独立の offline CI job を追加した。VfxHandle の処理には理由付きの局所抑制を適用し、実行文を保持した。
- `pwsh -NoProfile -File tools/UnityNullAnalyzer/verify.ps1` は build エラー・警告 0。Operators 21 件、NonTargets 16 件、LocalSuppression 1 件、ScopeAndIsolation 21 件で失敗 0。AC2 の同一ファイル内および AC3 の同一インスタンス・同一式・同一パスの件数は各 `1 / 0 / 1`。再ビルドと配布 DLL の byte 一致、meta、欠損・ポインター・1 byte 改変の拒否を確認した。
- `positive.patch` と `fixed.patch` はそれぞれ `git apply --check --whitespace=nowarn` を通過。driver の構文を確認した。判定担当がログで照合する位置を以下に記す。列は 1 始まり。正例の両ファイルで明示比較と string の条件付きアクセスも 0 件を要求する。

| case | 対象 | OSMFN001 | OSMFN002 | OSMFN003 | OSMFN004 |
|---|---|---|---|---|---|
| positive | OneStarMaker Runtime AssemblyInfo.cs | 21:14 | 22:15 | 23:15 | 24:20 |
| positive | SampleGame Common AssemblyInfo.cs | 12:14 | 13:15 | 14:15 | 15:20 |
| fixed | OneStarMaker Runtime AssemblyInfo.cs | 27:14（再コンパイル確認） | 0 件 | 0 件 | 0 件 |
| fixed | SampleGame Common AssemblyInfo.cs | 18:14（再コンパイル確認） | 0 件 | 0 件 | 0 件 |

- 初回 CI の DLL byte 比較は失敗した。SDK が informational version に checkout の Git SHA を付与していたため、SHA の付与を無効にして DLL を更新した。Git 作業ツリーの CRLF ソースと別パスに展開した LF ソースからの Release ビルドが一致した。診断仕様、依存、配布先は凍結 revision 1 のとおり。
- Git LFS pointer の OID とサイズは実体と一致した。`contract-audit` はエラー・警告 0、`docs-audit` はエラー 0・既存警告 6。原記録は B result snapshot に保存した。
- Unity Editor コンパイル、driver DryRun、VFX、実機 3 case は判定 C。動作確認は対象なし。

- 差し戻しの修正は別 session の OpenAI Codex（GPT-6）。AC1・S1 の外部指摘を受け、直接の null パターンと `System.Object.ReferenceEquals` の診断が括弧を付けても出るようにした。旧 DLL では 4 陽性例すべてで未診断を再現。修正後は Operators 25、NonTargets 17、LocalSuppression 1、ScopeAndIsolation 21 の計 64 件が失敗 0。括弧付きの独自メソッドは診断なし。配布 DLL を固定 SDK で再生成し、LFS OID と再ビルドの一致を確認。凍結条件と依存・配布方法は revision 1 のまま。

## 7. Phase C

- 発見 C（OpenAI Codex GPT-6）: 初回実装 head `4d069dbadb49f118eb6d7426cbfcc2bfda9ad2aa` の構造・契約確認で阻害指摘 0 件。外部実装レビューが同 SHA で AC1・S1 の検出漏れ 2 件を指摘し、4 例で再現したため B 適応へ戻した。修正差分の確認待ち。[外部レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/346#issuecomment-8033564016)
- 判定 C（B と別 session の OpenAI Codex GPT-6）: 旧 head の登録済み checkout で DryRun 3 case・patch 復元・clean・exit 0 を確認し証拠を保全。修正 SHA の DryRun と graphics-enabled 本番は未実施。
- 全回帰ゲート: 未実施

## 8. Phase C'

- 独立レビュー: 初回 head で別 session の OpenAI Codex GPT-6 が凍結版、固定した完全差分、offline 原記録を取得・照合し、阻害指摘 0 件。発見 C・外部実装レビューの所見、PR、可変 HANDOFF を入力にせず、同系列のため共通の見落としの可能性あり。修正 SHA の独立レビューは未実施。
- 証拠の監査: 未実施

## 9. Phase D

マージ判断・証拠の保存と引渡し・harvest・後始末は未実施。