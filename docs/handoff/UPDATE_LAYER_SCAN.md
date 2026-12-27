# Update の実行中に層を作っても、処理済みの層を再実行しない（#331）

## 0. メタデータ

- type: `slice`
- status: C（revision 1、`develop` 統合・両レビュー・判定 C・証拠の監査を完了。全回帰ゲートへ）
- branch: `claude/update-layer-reflection`（base は `develop`）
- implementation base commit: 19a8fcc3662062b6b964a0c156a10cb142d38dd1
- implementation head commit: a29465dd358dc4be4ba3ab674081b7035cd31f86
- A3 凍結記録: 2026-12-25、owner の各計画の Phase A・B 実施指示により revision 1（計画 b5972603d68f6f86e80337b525e51379e22ff151）を凍結。§5 の限定経路・対象集合を含む。
- risk: `normal`（毎 frame 通るが、変更は private の走査位置。公開 API・登録の寿命・依存の変更なし）
- owner: root（依頼者）
- created: 2026-12-25
- expires: 2027-02-28 または完了・置換時
- harvest to: [Update の現行仕様](../updater/UPDATER_CURRENT_SPEC.md)「登録フロー」「実行構成変更」
- 取得案内: 凍結原本・実装結果・完全差分・T0 の固定入力はローカルの Artifact Storage から独立レビュー担当が取得・閲覧済み。判定証拠と監査用入力も、別の監査担当が同じ経路から取得・閲覧済み。旧 Phase C の引継ぎコミットと原証拠は未取得。
- 引継ぎ票: 判定 C と証拠の監査の必須結果は一致した。統合 head で描画ありの全 EditMode 回帰ゲートを実行する。

## 1. 目的と対象外

- 目的: Update の要素が実行中に別の層を作っても、すでに処理した層の処理を繰り返さず、これから処理する層を飛ばさず、登録先がもともと空で存在した場合と同じ順と時機で各要素が動くようにする。
- 利用者: OSM のゲームや常駐サービスで、要素の開始時や更新時に別の要素を登録する開発者。
- 対象外: 要素の例外処理、活性化の要求や Scene の安定判定、層の内部にある pipeline の走査、同一 handle の重複登録、全層一括の開始時点への変更。

[Issue #331](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/331)、#327（`8fc51576` の比較レビュー §4 B）、#329（`438bb473` の台帳調査 §4.2）が出発点。Issue の `f33be9c4`、前調査の `b5633d9a` から §0 の base まで、Foundation と Runtime の UpdateSystem 本体と現行仕様に差分はない。過去の .NET での観測は Unity 型の代替を使った入力で、今回の Unity の判定には使わない。

`UpdateSystemRuntime.RegisterElement` は coordinator に登録し、成功で host に活性化を要求する。要素が pending でも `UpdateCoordinator.GetOrCreateLayer`（60–84 行）は層を直ちに追加し、`LayerOrderComparer` が順の昇順、同順なら ID の序数で整列する。活性化・Update・LateUpdate（316–357 行）のどれも、可変の列を添字で進む。たとえば列 X・M・T の M から X より前へ 2 層足すと、次の添字 2 は X。X と M がもう一度走る。件数だけ元に固定すれば T が脱落する。M の Start で同じ M に追加してから前に層を作ると M の活性化をやり直し、追加分まで始まる。層の再実行は native も巻き込む。

現行の Start は層ごとに pending を取り出す。M の Start から未処理の T へ登録すると同じ活性化で始まる。既存の「start 中の登録」の test は同一層だけを検査している。#327 の全層で先に対象を決める案では T の初回が変わる。今回は既存の後順での開始を保つ。

### UC ごとの利用者の入力（A1）

| 操作 | 利用者が決めるものと理由 | 機械が決めるもの |
|---|---|---|
| 開始・更新から別の要素を登録する | 開発時に callback と要素、登録先 ID を指定する。処理の発生条件、実行対象、所属を決めるため。必要な順だけ layerOrder・executionOrder を宣言する | 実行時に Runtime が活性化を要求し、Coordinator が ID の正規化、既存層の再利用、順（省略時は各 0）、実行時点を決める |
| native の処理を別の層で始める | 開発時に対象の registry・backend・mirror・初期値と、必要な層や pipeline の順を指定する。処理と同期先を選ぶため | 実行時に Coordinator が handle を割り当て、まだ処理していない層で実行する。native には managed の Start がない |

層を事前に作る操作や追加の通知は不要。入力の追加はない。

## 2. 意思決定と受け入れ境界

### 2.1 A0 の問いと最低条件

**問い**　層の追加を含む一度の走査が、登録先が最初から空で存在した場合と同じ要素のイベント列になるか。空バッチも受け取る任意の backend の呼出数は比較に含めない。通常の Driver の 1 frame では各段を 1 回ずつ呼ぶ。回数を数える単位は各 API の 1 呼び出しとする。

| 最低条件 | 主張 | 崩しうる経路 |
|---|---|---|
| I1 不変 | 層の追加で既存の有効な層の同じ段が重複・脱落・逆転しない。pause した層に Tick が届かない | managed callback、native backend、直接の層生成、登録を拒否する前の層生成から、走査位置の前へ 1 層以上が入る。現在層の native の後にも挿入できる |
| I2 不変 | Start 済みの層の活性化をやり直さない。通常の Update / LateUpdate 中に登録した managed 要素は明示の活性化なしにその frame で始まらない | Start 中の同一層・前の層への追加と新設の組合せ。callback 内で別の活性化を明示した場合は外側の位置が壊れうる |
| I3 不変 | 空の pending とウォームアップ済みの managed 更新の定常経路に GC 確保を足さない | 3 走査の都度の配列化、列挙子の boxing、捕捉する delegate の生成 |
| S1 成立 | 新旧とも、未処理の層は同じ走査で順に到達する。管理対象の新規要素はその層の次の活性化で一度だけ始まる。以後、有効な各段で一度走る | 前後双方への追加、同順の ID、複数層、同じ層の native → managed の順を含む |

探索は Runtime の登録・Driver、Foundation の Coordinator・Layer・dispatcher・native catalog、既存の EditMode test と仕様まで。層削除と層キーの事後変更はない。手動で同じ段を再帰呼出しする動作、同一層の pipeline 追加、登録の重複、Job 内からの変更、Player の挙動は未確認。通常の owner thread で有限回の層の追加を扱う。別の例外自体で中断した走査に完走を求めない。

**後続の問い**　Start 失敗の出口は `UPDATE_START_FAILURE`（#332・#333）、Tick の例外隔離は未マージの PR #265 に残す。層内で pipeline を追加した時の `NativePipelineCatalog.RunLayer` の再走査は後続候補 `UPDATE_NATIVE_PIPELINE_SCAN`、活性化中の batch 内の重複・取消と全層一括開始の要否は後続候補 `UPDATE_ACTIVATION_BATCH` が扱う。いずれもこの判定には加えない。未決事項はなし。

### 2.2 受け入れ条件（A1）

§5 の検査で次を観測する。X（0）、M（10）、T（30）を既存層とし、各組で新しい Coordinator を用意する。記録は要素名、段、Tick の FrameIndex の列。操作は指定した callback の初回だけ。期待順は数値と ID の序数から手で決め、別の Coordinator に同じ層を事前に空で置いた対照とも比べる。

| 条件 | 観測 |
|---|---|
| AC1（I1・I2・S1） | Update と LateUpdate で別々の新しい Coordinator を使い、M の各段から、新規 B を順 5、同順 10 の ID「B」「Z」、順 20、既存 T のそれぞれへ登録。既存層への登録は明示的に同じ layerOrder を渡す。さらに X より前の 2 層を同時に新設する組、先頭 X と末尾 T が自身より前に追加する組を持つ。frame 1 の両段とも X→M→T 各 1、B の全段 0。frame 2 で B の Start 1、既存各層と B は両段各 1 で指定順。同じ層の同順位は登録順。別組で X を pause すれば Start はあるが X の両 Tick は 0 |
| AC2（I2・S1） | M.Start で同一 M と処理済み X へ追加、X より前へ 2 層新設、未処理の新規層（20）と既存 T へも追加。初回の活性化は X・M・新規 20・元の T・T の追加分の順で 5 件。前の 2 層は空。次の活性化は X と M の追加分だけの 2 件、以後 0。前に挿したため M の追加分が初回に始まれば失敗 |
| AC3（I1・S1） | M に native と managed を置き、両段各々で managed から前へ層を追加。LateUpdate の組では Update で新設済みの ID を使わず、LateUpdate 中に初めて挿入する。別組で M の native backend から前へ空層を追加。どちらも M の native→managed は各段 1 回、T まで届く。前後の各層に異なる registry を用意し、M.Update で新しい前後の別層へ native を登録する組では、前の層は同じ Update に届かず、後の層は届く。LateUpdate には双方とも届く |
| AC4（I1・I2） | M の各 Tick から M より前に B を登録し、Coordinator の活性化を直接 1 回呼ぶ。B.Start はその呼出しで 1、外側の X・M・T は各段 1。B は開始後に到達する段から実行（Update 中なら同 frame の LateUpdate、LateUpdate 中なら翌 Update）。別組で M が既存要素を前の新層に重複登録し、発生する層競合の例外を callback 内で受けても X・M・T は各 1 |
| AC5（I3） | 既存の GC 計測で正の対照を検出し、定常時 1,000 回の GC.Alloc が 0、処理の進行も一致する。層の新設そのもの、pending ありの既存 ToArray、native 側の既存 delegate、例外時はこの計測外 |

**分割判断**　3 走査とも同じ並びと位置の不整合なので一緒に直す。#332・#333 は失敗した登録の寿命と起動の回復が理由で、別スライス。#331 を先に統合し、後続は base と共有箇所を再照合する。#265 の採否や #345 の Host 計測を前提としない。

**判定と停止**　判定 C は全条件の証拠が揃い、常時契約と最低条件に対する阻害指摘が解消すれば GO で終了。欠落・不成立・致命的反証があれば NO-GO。違反条件、一次証拠と発生順を記録して戻す。条件を満たした後は他の問いの調査を足さない。A3 後の例外承認と決定記録はともになし。

## 3. 責務マップ

コードの起点は `unity/Assets/OneStarMaker/`。行数は base → 予想増減。

| ファイル | 行数 | 変更の理由、境界、所有と検査 |
|---|---|---|
| `Scripts/Foundation/UpdateSystem/World/UpdateCoordinator.cs` | 497 → +15〜30 | `OneStarMaker.Foundation.UpdateSystem.World`。層の順序を所有し、3 段の呼び出し直後の走査位置を決める。既存の List と呼出し中だけの局所変数で閉じる。500 行を超え既存の配線も複数あるが、層を作り並べる判断と同じ順序の管理で、別所有者に列を公開する分割はしない。直接の単体テストで検査 |
| `Tests/UpdateSystem/Core/UpdateCoordinatorLayerScanTests.cs` と `.meta` | 新規 250〜400、2 | 既存の `OneStarMaker.Tests.UpdateSystem`。独立した順序の検査を 1,206 行の既存 fixture から分ける。記録用の要素・backend は fixture 内だけ。native registry は毎回 using で破棄。既存 Tests asmdef の参照で足りる |
| `Tests/UpdateSystem/Core/UpdateCoordinatorTests.cs` | 1,206 → ±3 | 既存の冒頭「遅延反映」の説明だけを、同一層で検査している事実に限定。既存の言明や fixture は変更しない |
| `docs/updater/UPDATER_CURRENT_SPEC.md` | 293 → +6〜12 | 直接登録と queue を通る要求を区別し、層の可視性と活性化の時点を明記。現行仕様に集約する |

## 4. 実装計画

1. §5 の独立した検査を追加し、既存仕様で正常な組と重複する組を分ける。
2. Coordinator の活性化では対象層をローカルに取る。Update・LateUpdate でも同じ参照を native と managed の両方に使う。活性化直後と、各 Tick の managed の直後に、private メソッドで処理した層の現在の添字を取り直してから、ループの通常の増分で次へ進む。pause のまま callback を通らない枝はそのまま進む。
3. 元の添字に同じ層があれば定数時間。違えば後ろだけを参照同一性で探す。ID と順が不変で層が消えないので、前に入った数だけ後退した層を必ず見つける。見つからなければ不変条件違反として例外を投げる。先頭へ戻さない。追加分の探索は位置がずれた回だけで、進んだ添字を戻さない。層ごとの印は入れ子の活性化で上書きされ、配列の固定は後順の可視性を変えるため採らない。フレーム間の状態も例外時の復元も不要。
4. §3 の記述を実装と揃える。常時契約どおり Game → Framework の一方向、Runtime → Foundation を保つ。公開 API、asmdef、UnityEditor、SceneState、Service、asset、logger、backend を変えない。Unity C# は先頭に `#nullable enable`、record 不使用、Unity オブジェクトは `== null`、path は `tools/path-budget.json` 内。テストの実時間待機は禁止。製品の登録は UpdateSystemRuntime 経由。例外で他の Tick を止める変更を加えない。Driver の活性化 → Update → LateUpdate → main-thread apply → structural apply の順を保つ。
5. 層の削除・再整列規則変更、別の所有者、状態、依存、公開 API、別の開始時機が必要と判明したら B は停止して A へ戻す。条件変更は新 revision と owner の再承認を要する。

## 5. テストとレビュー計画

単体テストは Coordinator の実物を直接使う。各 method は引数なしの `[Test]` で、§2.2 の各組を独立に準備し順序と回数を検査する。完全名は下の接頭辞と method 名をピリオドでつなぐ。

- L = `OneStarMaker.Tests.UpdateSystem.UpdateCoordinatorLayerScanTests`（新規）
- U = `OneStarMaker.Tests.UpdateSystem.UpdateCoordinatorTests`（既存）
- G = `OneStarMaker.Tests.ScriptSystem.ScriptUpdateElementTests`（既存）

| 条件 | 判定必須の method | 誤りを 1 つ入れる patch と赤になる test |
|---|---|---|
| AC1 | L.`ManagedInsertion_VisitsEachLayerOnce`、U.`RegisterElement_Update中の登録は次フレームのActivate後に開始する`、U.`RunUpdate_LayerがpausedならstartのみでupdateもlateUpdateも走らない` | P1 は RunUpdate の位置補正を外す。P2 は RunLateUpdate の初期件数でループを打ち切る。いずれも左の L で重複または T の欠落 |
| AC2 | L.`StartInsertion_ActivatesOnlyUnvisitedLayers`、U.`RegisterElement_start中の登録は次フレームのActivate後に開始する` | P3 は活性化の位置補正を外す。左の L で初回件数が過大 |
| AC3 | L.`NativeInsertion_PreservesPhaseOrder`、U.`RunUpdate_同一layerではnativeがmanagedより先に実行される` | P4 は RunLateUpdate の位置補正を native の直後へ移し managed の後には行わない。左の L で native の LateUpdate が重複 |
| AC4 | L.`NestedActivation_LeavesOuterPositionIntact` | P1 を同じ patch のままこの L にも当て、外側の M.Update の重複を検出する |
| AC5 | G.`RegisteredUpdateAndLateUpdate_NonterminatingJumpLoop_AllocatesZeroManagedBytesAfterWarmup` | P5 は RunUpdate の入口で層の配列コピーを毎回作り GC.KeepAlive に渡す。左の G で GC.Alloc の増加 |

- 差し戻し中の起点 T1 は `OneStarMaker\.Tests\.UpdateSystem\.|SceneUpdateActivationGateTests|VfxRuntimeHostTests|VfxGraphBackendPlayTests|InputManagerTests|CameraSystemUpdateElementTests|ScriptUpdateElementTests|AssetRetentionTests|HpGaugeScriptViewTests|FrameworkServiceSetTests|BeforeSceneLoadServiceStagingTests`。
- 判定 C の限定 filter は `OneStarMaker\.Tests\.UpdateSystem\.UpdateCoordinator(LayerScan)?Tests\.|ScriptUpdateElementTests\.RegisteredUpdateAndLateUpdate_NonterminatingJumpLoop_AllocatesZeroManagedBytesAfterWarmup$`。既存の例外伝播、順序、構造反映の検査も含む。P1 は AC1 と AC4 の完全名を選択肢にまとめて 1 run。
- 既存の EditMode と同じ経路。実機操作・目視・動作確認は対象なし。未知の操作経路、人間の観察、高コスト証拠、専用の判定 C 照合 script はなし。Unity での新規 test は未実行。

### 検証の進め方

- T0 は `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、`git diff --check`。構造レビューは §3 と実差分、既存 test、公開面を照合する。
- A3 で合意した起点と実行経路を固定した後に限り、B の出口と修正時は T1 を流す。変更した型・member の参照 test を検索し、起点に漏れがあれば足して理由を残す。B の結果は判定には使わない。全 EditMode はここで流さない。B から PR に反映後、発見 C と独立レビューを収束させてから、別 session の判定 C が同一の GO 候補 head で限定 run と patch の run を取る。
- Windows、Unity 6000.6.9f1、対象 checkout と版を照合し、Editor の閉じた project で `pwsh tools/run-tests.ps1 -WithGraphics -Filter '<該当の正規表現>'`。通常は `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -WithGraphics -Filter '<同じ正規表現>' -OutputRoot '<run ごとの空の場所>'` 経由。事前に Harness README の既知 native stall の停止規則を読む。今回の step.json が passed・exitCode 0、自然終了、完成した results.xml の root Passed、failed・Inconclusive 0、必須 leaf が全件存在して Passed を照合。空振り・強制終了・見張りの exit 0 だけでは合格にしない。
- 判定 C は各 patch を同じ head に 1 件ずつ独立に当て、上表の名指しの完全名を正規表現として escape し前後に `^` と `$` を付けた filter を使う。該当 test 自体の期待した言明での失敗を必須とし、無関係な赤、compile error、起動不成立では代替しない。製品の修正を commit しない。run ごとに元の head と差分を照合し、未適用版、patch、コマンド、XML・log・step・終了の原記録を保存する。
- 取得案内は §0 の経路。非秘密の固定入力と原記録を選び同一 PC の Artifact Storage で stage し、受取側が独立した期待 hash で fetch・閲覧する。C' には凍結条件・同じ完全差分と必要な原記録だけを分離し、PR や C の所見を渡さない。取り直しは `flow.md` に従う。
- 全回帰ゲートの適用除外はなし。判定 C・証拠の監査・依頼済みの外部実装レビューの処理と突合を終え、検証側が最終 head で 1 回、空 filter の `pwsh tools/run-tests.ps1 -WithGraphics`。Inconclusive 0、成否・停止・再実行は `flow.md` に従う。判定の証拠と分ける。
- A0/A1 起草は OpenAI GPT-6（Codex）。実装と判定は別 session。C' は設計・実装・判定から独立した新しい担当を確保し、利用可能なら別系列を優先する。同系列なら共通の盲点がありうる旨と実績を残す。

### 5.1 A2 の独立レビューと A3 の採否

- A3 統合担当は OpenAI GPT-6（Codex）。A2 は観点ごとに別の新規セッションで実施。互いの所見は回答の記録まで隔離した。同系列のため共通の見落としはあり得る。
- 目的レビュー（OpenAI GPT-6）は目的と利用者の原文のみ。SHA-256 `38C6D9DC1C3E795D3B2305307CFEDFB406881AFF896711CDB399240AE344461D`。
- 構造・責務・寿命・検証経路（OpenAI GPT-6）は §0 の固定 base の clean detached checkout と A1 全文の固定 copy。SHA-256 `7F7C0B8AEF24B31AFF056EF44A4D7DE23B49342D4CF878C0ADE535BB5E2948A3`。
- 目的レビューの空層との比較と登録時機の維持を採用。手動の事前宣言と一律の翌 frame 送りは要求しない。
- 構造レビューで、現在層の位置を後方だけ探す実装が、順序不変・削除なしの下で入れ子を含め成立すると確認。別層に同じ native registry は接続できないため AC3 を明確化。AC1 で両段独立の初回挿入と既存層の順の指定を明記した。
- 目的と利用者の変更なし。外部計画レビューは下記。凍結は §0 に記録した。

- Draft PR #352 外部計画レビュー1巡目（OpenAI GPT-6、起草・A2 と別の新規セッション）。同系列のため共通の見落としは残る。固定 head `394c050f942cddb4cf9b79eeddfcee3a749501f2` と base の実装を静的に照合。阻害なし。空層の対照の観測対象と P4 で LateUpdate 中に新規挿入する条件の明確化を採用した。目的・利用者は不変。既定の責務・方式と受け入れ条件を変えず観測を具体化したため、A2 は再実施しない。

## 6. Phase B 実装結果

- 実装担当は OpenAI GPT-6（Codex）。凍結 8cb608c8 の revision 1 を照合。活性化・Update・LateUpdate の各走査で、処理直後に同じ層の位置を取り直します。前に新しい層が挿入されても既存の層を二度処理せず、後ろの層は同じ走査で処理します。フレーム間で状態を持たず、走査用の配列も追加していません。
- Unity 6000.6.9f1 EditMode（Windows、描画あり）。§5 の起点に参照元の UpdateSystem、起動、入力、VFX、Scene、Camera、Script、AssetRetention と HP 表示の検査を追加。修正前は新規4件のみ失敗し、既存140件成功。修正後は Start・managed・native・入れ子の走査と既存の割当0の検査を含む144件成功、失敗・不確定0件。自然終了、step passed、exitCode 0。
- Unity 終了時に修正前後とも Persistent の割当9件の警告が残った。原因未特定。判定時に新規 fixture 単独でも確認する。git diff --check、契約・文書監査はエラーなし。動作確認は対象なし。判定 C、証拠監査、全回帰は未実施。
- 動作確認: 対象なし

## 7. Phase C

- 統合: 旧公開 head `4bf4ba7b4b188694fc7036ac59c933ef68ab6e88` に `develop` を競合なしで取り込んだ。凍結時の base は `5249e79ec44a696f792715bf833c4345dd6f2bb2`。PR に記載された旧 Phase C の引継ぎコミット `cfc623ea35f0c9028bc7431b22fb2e1d364ec4dd` は現地で取得できず、公開 head を起点に再開した。revision 1 の条件を使用する。
- 構造・契約レビュー（Codex GPT-6）: 阻害指摘 0。層の生成と順序を所有する `UpdateCoordinator` が、処理済み層の位置を取り直す。層の削除とキー変更がなく、同順位は ID の序数順のため、挿入後の現在層は元の位置以降にある。位置は各呼び出しの局所変数で、入れ子の活性化と共有しない。統合された Host の計測を経由しても Driver の活性化から Update、LateUpdate への順序は保たれる。公開 API・asmdef・走査時の GC 確保は静的確認で新規追加なし。
- 判定経路の確認: P1 は AC1 と AC4 の Update の重複、P2 は前方挿入後の LateUpdate の末尾欠落、P3 は活性化件数の増加、P4 は managed が挿入した場合の native LateUpdate 重複、P5 は計測区間の `GC.Alloc` 増加を観測する。赤になる経路を静的に照合した。実際の失敗位置は判定 C で確認する。
- 検査: `git diff --check` と `contract-audit` は指摘 0。`docs-audit` はエラー 0、既存の harvest 警告 7 件。
- 再利用: 凍結計画、製品差分、既存テストと patch の言明を再利用する。旧判定の原証拠は未取得。統合で `tools/Harness/watch-unity-run.ps1` と launcher が変わるため、限定 run と P1〜P5 は統合 head で取り直す。全回帰は判定・監査の後に行う。
- 判定 C は GO（`a29465dd358dc4be4ba3ab674081b7035cd31f86`）。Windows / Unity 6000.6.9f1、描画あり EditMode、§5 の凍結 filter、標準の見張りを使用。必須 9 件を含む 51 Passed、Failed / Skipped / Inconclusive 0、XML root `Passed`。step `passed` / 0、Unity 自然終了 / 0、見張り exit 0。Unity 実行は約 3 分 51 秒。実行準備から取得後までの checkout 差分はこの HANDOFF のみ。
- P1〜P5 は統合 head に一つずつ適用・復元した。全 run が自然終了し、step `failed` / 1、Unity exit 2、見張り exit 0、XML root `Failed(Child)`。P1 は名指しの 2 件、P2〜P5 は各 1 件が失敗した。Inconclusive と compile error は 0。失敗位置は下表のとおり。

| patch | 条件 | 観測した失敗 |
|---|---|---|
| P1 | AC1・AC4 | 2 件とも `T.Update1` の位置で `M.Update1` が重複した |
| P2 | AC1 | `T.LateUpdate1` が欠落した |
| P3 | AC2 | 初回の活性化件数が期待 5 件に対し 7 件になった |
| P4 | AC3 | `T.LateUpdate1` の位置で `nativeM.LateUpdate1` が重複した |
| P5 | AC5 | 計測区間で `GC.Alloc` が期待 0 件に対し 1,000 件になった |

- 通常実装では AC5 の正の対照が 1 件、計測区間が 0 件で、register の増分は期待どおり 8,000。描画ありの新規 fixture 単独でも 4 件 Passed、step・見張り・Unity は exit 0 で自然終了。Phase B で報告された Persistent 割り当て警告は限定 run と fixture 単独で再現せず、原因は未特定。
- 7 run の原本は実行側に保全した。監査用の固定入力では見張りが記録した他プロセスの引数だけを伏せ、該当ファイルの元 hash を記録した。
- 全回帰ゲート: 未実施

## 8. Phase C'

- 独立レビュー: 完了（`a29465dd358dc4be4ba3ab674081b7035cd31f86`、阻害指摘 0）。別の Codex GPT-6 セッションが、凍結計画・完全差分・必要な固定 head のコードと機械検査結果を読んだ。PR、現行 HANDOFF、発見 C の所見は入力から外した。同系列の盲点は残る。Artifact Storage のローカル固定入力を受取側で取得し、対象の base/head と必須入力を確認した。
- 証拠の監査: PASS（`a29465dd358dc4be4ba3ab674081b7035cd31f86`、阻害指摘 0、必須未確認 0）。実装・判定とは別の Codex GPT-6 セッションが、凍結計画と 7 run の固定入力を取得した。完全差分、実行条件、必須 9 leaf、P1〜P5 の名指し 6 leaf の失敗箇所、自然終了と補助 fixture を照合。見張りについて、伏せた別プロセス引数以外の判定項目も元の記録と照合した。判定 C との突き合わせで差なし。終了時の一般的な MemoryLeaks テレメトリの原因は未判定。

## 9. Phase D

C / C' 突合、owner のマージ判断、Evidence 保存・取得・閲覧と案内の引渡し、harvest、HANDOFF 削除、task 終了・後始末は未実施。
