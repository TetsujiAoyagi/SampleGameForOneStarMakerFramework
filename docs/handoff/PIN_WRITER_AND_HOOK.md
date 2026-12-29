# S5-E pin の更新と checkout 後の Content 取得

## 0. メタデータ

- type: `slice`
- status: `A`、revision 1
- branch: `codex/s5-e-pin-writer`
- implementation base commit: `bc767eddf96177868c8837597b5373277e96b2a6`（A1 の基点。B の前に S5-D2 のマージ結果を照合）
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: `normal`。外部への接続と Editor の明示 batch 入口に限定する。Runtime の選択・取得、公開 C# 契約、asmdef、資源の寿命に変更が必要なら A へ戻す。
- owner: root（依頼者）
- created: 2026-12-29
- expires: 2027-02-28 または Phase D
- harvest to: [18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md) の取得の依頼、および [35 章](../../unity/Assets/Docs/Architecture/35-declared-play-path.md) の pin。
- Phase A snapshot / B result / evidence bundle / C' blind bundle: 未生成。通常の tracked HANDOFF を使う。凍結後の取得案内は同一 PC の B と判定 C へ渡す。
- 引継ぎ票: A3 の主担当が独立レビューと外部レビューを統合し、SVN の検証経路と S5-D2 の重複を確認して owner の凍結判断を受ける。B は凍結承認と重複解消まで開始しない。

## 1. 目的と対象外

- 目的: OSM の Content を取得する人が、手作業、Git または SVN の更新後の自動処理、Editor を閉じたままの取得で、同じ pin と設定から同じ base を選べるようにする。別の pin を失わずに意図した pin を更新でき、当面は同一 PC の別フォルダに置いた SVN リポジトリを利用できるようにする。
- 利用者: OSM を採用した Unity プロジェクトで Content を利用する開発者と、そのチェックアウト・更新を自動化する担当者。
- 対象外: Workset の列挙・選択・管理、既存 Git 履歴や Unity project の SVN への移行、remote SVN サーバーの構築、hook の自動登録、Content bytes の VCS 保存、取得元・選択順位の変更。S5-D2 の移設と公開は別 PC の担当が所有する。
- 現況: 上位 [S5 program](EDITOR_WORKFLOW_PROGRAM.md) §5・§7 と [Content 解決 program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8・U7 が入力。owner の今回の指示で SVN を対象に追加し、Git の既存割当も維持する。SVN リポジトリは当面 Git checkout の外に置き、別の SVN working copy と対象 Unity project を使う。S5-E が保証する SVN 更新単位は、運用者が選んだ一つの working copy のルートと、そこに置く一件の pin 指示 JSON。asset を同じ working copy に置くかは各 project の構成。製品用のローカル pin、依頼、ログは SVN に登録しない。
- 現行経路: `tools/content-acquire-request.ps1` は v1 の依頼を replace する。依頼は作成時の pin を保持せず、`ContentAcquireRequestProcessor` が処理時の設定と pin を `ContentAcquireLauncher` へ渡す。batch では `ContentAcquireRequests` の通常購読が動かない。Play 側にも同じ launcher と選択契約の呼出がある。

| UC | 利用者が決める入力 | 機械が決める値と根拠 |
|---|---|---|
| pin の追加・更新 | 作業時に pin の一件（contentSet、target、提供済みの revision と期待 manifestSha256）。別 project から使う場合だけ projectPath。どの配布物を許すかを表明する入力 | 既定 project は script の checkout の `unity`。出力は既存の `UserSettings/OSMContentPin.json`。既存 entry と未知の key を引き継ぐ |
| 更新後に取得を依頼 | Git は hook 設定時に指示 JSON と対象 project。SVN は初回に URL と working copy、実行時は working copy と対象 project。更新対象と取得先の対応を明示 | SVN は working copy ルートの `osm-content-pin.json` を読む。pin の保存後に共通依頼 script を呼ぶ。開いている Editor が現在の設定で処理する |
| 閉じた Editor で取得 | 実行時に project を選び、明示 batch で処理する。既存設定で RunPurpose と取得元を選ぶ | 起動例は Unity の指定版を使い、起動前に通知の ID を読み取って batch へ渡す。ID の手入力は不要。batch はその依頼を一件処理し、既存取得の結果に従って終了する |

## 2. 意思決定と受け入れ境界

**問い。** SVN を含む作業コピー更新後と手動・明示 batch で、pin を保全しながら同じ取得・選択の契約を使えるか。

**進める最低条件の不変条件**

- I1。pin の読み書きで残りの entry と未知の key を失わない。壊れた既存 file、書込失敗・競合で依頼を先に公開しない。探索先は `ContentPinFile.Parse`、`ContentPin`、通知 script の rename と処理時読取り。手書きと tool の同時編集は tool の排他範囲外。既に公開済みの通知は従来どおり現在値を処理する。
- I2。取得と base 選択は既存の処理を通り、pin 不成立時に head へ降格しない。通常の Unity batch は通知を消費しない。探索先は `ProductPorts`、`TakeSnapshot`、`ContentUnitAcquireStep`、`ContentBaseSelection`、Play 側の取得。新規 batch の domain reload と終了は実機で観測する。
- I3。VCS 呼出は `tools/` 側が持つ。失敗または競合の残った SVN checkout/update は pin と通知に達しない。Framework と Runtime の VCS 実行・型・SDK 依存を audit が拒否する。探索先は既存 asmdef、contract-audit の assembly 解決・ソース走査。SVN の実環境は §5 に記録する。

**成立条件。** 明示指定した pin を保存できる。Git と SVN の例から取得を依頼でき、SVN はこの PC の別フォルダのリポジトリで確認する。Editor を閉じた状態から明示 batch が取得と検収を終える。手動・Git・SVN・batch は、共通の設定と pin に対し同じ base の identity を選ぶ。

| ID | 条件 | 合格と失敗の境界 |
|---|---|---|
| AC1 / I1 | tool は既存 v1 を全件検証し、完全一致の contentSet/target の revision と digest だけ差し替えるか一件追加。未知の root/entry の property と他の entry の値を保つ。UTF-8 で同一ディレクトリの一時 file から置換 | 不存在だけ新規作成できる。構文、重複した既知 key、重複の組、必須値、他 entry が不正、読取拒否、置換エラー時は既存 bytes と通知を維持し非 0。並行 tool 二件は排他で順番に書くか一方が明示失敗。両方成功して片方が消えた場合は失敗 |
| AC2 / I1・I3 | Git の opt-in post-checkout 例と SVN のクライアント側 post-update 例が共通 tool に一件を渡し、pin を置換した後だけ既存依頼を公開。SVN の初回 checkout と update は CLI で扱う | SVN の更新終了と競合無しを確認後に実行。エラー、競合、指示欠落・不正時は新規通知が 0 件。依頼の書込だけが失敗した場合は保存済み pin を保ち、失敗を返して再実行を案内。SVN revision の値から Content revision/digest を導出しない |
| AC3 / I2 | 明示 batch だけが起動前に固定した request ID の依頼を一件処理する。共通 processor の claim 時に照合してから取得を開始し、同じ request ID と operation ID の終端・処理中 file の回収・結果記録を確認する | exit 0 は対象 outcome が `Acquired` / `AlreadyInstalled`、`selectionSaved` が真、`playRevision` が非空かつ取得 revision と一致し、処理中 file の回収と今回の終端出力が成立した場合だけ。空・拒否・取得/選択失敗・停止・期限切れ・reload は非 0。起動後の最初の claim より前に通知が置き換わっても、後着に対する取得を始めず非 0。未処理の通知は既存 processor の復旧契約で残す。普通の batch は依頼 bytes を保持する |
| AC4 / I2 | 手動の Play 入口と通知、Git/SVN の通知、明示 batch が共通 launcher と選択を通る。共通の P を pin、別の H を origin head とする。開始時に対象 cache は空 | それぞれの request/operation/Play record、選択 ledger と通常 receipt から同じ revision・manifest digest を照合。H の選択は失敗。破損または未供給の P は理由付き失敗となり H を install・選択しない |
| AC5 / I3 | Framework と Runtime のコンパイル対象に VCS client 呼出・SDK 参照が無い。外部 tool のみに置いた正例は audit に通る | 依存または直接の具体 client 呼出を追加した fixture を audit が拒否。コメントや一般的な checkout/selection 語は対象外。動的に隠した任意プログラムを検出する保証は置かない |

- S5-D2 との照合: [PR #383](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383) は Draft（確認した head `f88e4516fa23ee771cef51d59d0a8471cc32bdf0`）。公開差分は移設計画の HANDOFF。計画上は `ContentAcquireRequests.cs`、`ContentAcquireLauncher.cs`、`ContentPinFile.cs`、対応する Editor tests の移動、`tools/contract-audit{,.tests}.ps1` の変更が重なる。S5-E の Phase A はこのまま進める。Phase B は S5-D2 の Phase D の後、最新 develop と open PR の予定・差分、namespace・型の可視性・検査番号を照合して開始する。batch と processor は同じ既存 Editor asmdef に置き、対応テストは移設済みの既存テスト asmdef の内部アクセスを使う。移設だけなら記録を更新し、受け入れ条件または責務が変わるなら A の revision を改める。
- ここで答えない問い: SVN へ移す Unity asset の集合と将来のリモート運用は owner の運用計画。Framework 公開化は S5-D2。Player の取得は [S4-5](PLAY_CONTENT_RESOLUTION_PROGRAM.md)。
- 分割の判断: 外部 tool は独立してテストできるが、スライスの出口は共通の取得・選択に接続した対照。実装は外部 I/O、Editor の配線、検査を分ける。検証基盤の変更が汎用 API 追加を越える場合は先行基盤の切り出しを A で判断する。
- 判定: AC1〜AC5 の必要証拠が揃い、常時契約違反が無ければ GO。未充足は NO-GO。A3 後の例外承認 / 決定記録: なし。
- 未決事項: owner の A3 凍結判断。永続 SVN の実パスは運用設定。計画へ実パスの固定は不要。

## 3. 責務マップ

| 予定ファイル | 責務・依存・寿命・テスト境界 | 現在 → 増分（概算） |
|---|---|---|
| `tools/content-pin.ps1`、`tools/ContentPinFile.psm1` | 公開 CLI の対象 project と一件の pin 受付、任意の通知。module は一件の指示 JSON と既存 v1 の検査・編集・一時 file・writer 排他。PowerShell/.NET のみ。資源は一回の tool invocation と checkout の UserSettings。JSON ケースとファイル競合を offline で検査 | 0 → 75 / 185 |
| `tools/examples/content-pin-post-checkout.ps1`、`tools/examples/svn-content-update.ps1` | 各 VCS の任意の接続例。共通 CLI を呼ぶ。SVN は checkout/update、status XML、固定名の入力 file まで。取得先選択・cache に触らない。working copy は利用者所有。失敗境界は fake client と実 SVN で検証 | 0 → 35 / 115 |
| 移設先の `ContentAcquireBatch.cs` | Editor の明示 `-executeMethod` 入口。Editor update の購読、対象の一件の追跡、期限、結果と exit。process/domain の寿命。内部 processor/host/UnityEditor に依存。引数と終端の判定を限定 EditMode で検査 | 0 → 170 |
| 移設先の `ContentAcquireRequests.cs` | 現 processor の claim・処理中 file と既存 ports が唯一の owner。明示実行側が同じ request と終端を観測する小さな内部の継ぎ目。通常購読と batch guard は維持。port で失敗・reload を検査 | 現配置約 420 → 45。既存状態機械の観測なのでここに置く。batch の起動・期限・exit は別 file |
| 移設先の `ContentPinFile.cs` | 読取専用の契約と外部 writer をコメントで結ぶ。read/parse の実装変更は予定しない | 約 190 → 4 |
| `tools/contract-audit.ps1` / `tools/contract-audit.tests.ps1` | 既存の scope と assembly 解決を再利用した VCS 境界検査と正負の fixture。tracked Framework ソース・asmdef の SDK 参照と具象 client 実行を対象にし、既存範囲で Runtime と Editor を確認 | 559 / 437 → 45 / 65。登録と実行経路を二重に持たず、走査を独立した関数にする |
| `tools/Harness/Scenario.psm1`・`ScenarioUnity.psm1`・`tools/Harness/tests/ScenarioUnity.Tests.ps1` | 既存 `Invoke-ScenarioBatch` の `-quit` を明示 opt-in 時だけ外す引数と argv の正負テスト。process timeout/終了確認は既存 owner | 897 / 101 / 817 → 計約 45。同じ batch 起動責務の一引数。別 runner を作らない |
| `tools/content-pin.tests.ps1`、移設先の `ContentAcquireBatchTests.cs` と既存 request/pin tests、`tools/s5e-content-acquire.ps1` | offline の外部境界、Editor 内部の start/finish と v1 の相互運用、実機 driver を別に置く。driver は既存 Scenario の API を使用し、実行ごとに専用 cache/checkout を扱う | 新規約 230 / 160 / 220。既存 request test 613 行には既存 processor の終端観測、pin test 326 行には reader の互換性確認を計約 55 行。一件ずつ既存 fixture の責務内 |
| Architecture 18 章・35 章 | 検証済みの CLI 文書と手順。実フォルダ名は運用者が設定する | 既存大規模 → 計約 55。既存の pin・依頼の節へ追記 |

## 4. 実装計画

1. S5-D2 の着地点、既存 pin の reader 契約、対象を確定する。Unity C# は `#nullable enable`、Editor 所属、asmdef 参照の追加無し。
2. writer は PowerShell の暗黙の object 化による大小文字・重複・数値の丸めを避け、`System.Text.Json` で編集する。reader と同じ decoded Ordinal の既知 key、改行区切りの組の衝突検査、revision の `ContentOriginQuery.RequireSegment` 相当、64 桁小文字 digest を適用する。contentSet/target は既存 reader の受理範囲を保ち、新規・既存の全体を置換前に再検証。未知の key と値は保持する。writer の read→replace→通知を project 単位のファイルハンドルで保護する。通知だけの従来 CLI は変更しない。ロックを消して別 writer に開かせる方式は使わず、競合は理由付きを返す。
3. SVN は Windows の同一 PC にある `file:///` URL を使い、リポジトリ本体・working copy・Unity project を明示して分ける。初回は未作成または空の場所に checkout、その後は working copy の根で update。非対話で競合を解決せず、外部参照は取らない。成功後に `svn status --xml` を確認し、内容・property・tree conflict、status 失敗と不明な形を拒む。指示 file 自身も `svn info --xml` と対象 file の `svn status --xml --verbose` で、同じ working copy の管理下にある変更の無い通常 file と確認してから読む。欠落、未管理、link、ローカル変更は pin と通知を変えずに失敗。共通 CLI の `-PinSpecPath` は v1 と同じ構造で `pins` が一件だけの指示を受ける。対応する運用は同じ working copy の checkout/update から通知完了までの直列実行。例の説明に明記する。Git の例は branch checkout を対象とする。
4. 明示 batch は通常の import/test の guard を維持したまま、登録済み host の共通 request 処理を一件回す。文書の起動例は pending 通知を読み、request ID が取れなければ失敗する。Unity 起動時に `-batchmode -nographics -executeMethod OneStarMaker.Editor.Play.ContentAcquireBatch.Run -osmContentAcquireRequestId <観測したID>` を使う（`-quit` は付けず入口が exit）。正式な型名は D2 の結果と照合する。processor は原子的な claim の後、JSON の ID を取得開始前に期待値と照合する。不一致または識別不能なら既存の PutBack で返し、取得を行わず非 0 で終える。既存の最新通知優先は維持する。processor は claim と cleanup の確定点を内部イベントで通知する。batch は main thread をブロックせず、開始と受理済み ID を SessionState に置き、対象の終端で購読を閉じる。reload 後はこの印があれば中断を記録し非 0 で exit し、新しい依頼を claim しない。期限切れは対象 operation だけを既存の入口から取消し、終端未確認なら成功とせず、次回の既存 recovery が処理中 file を引き取る。再試行時は現在の pending を確認し、処理中 file だけが残っていれば同じ意図で通知を再作成する。終端は request ID、operation ID（未受理なら空）、state、reason を batch log の専用行へ一回記録する。
5. 既存の audit に再導入検査を足す。Framework 配下の C#/asmdef のうち既存の asmdef/asmref 対応で Runtime・Editor と判定した製品を対象にする。既知 SDK の assembly/namespace と明示の `Process.Start` / `ProcessStartInfo` の `git[.exe]` / `svn[.exe]` literal を検出する。既存の行正規化は文字列を消すため、呼出名と引数の判定はコメントを除いた入力上で行う。新依存、守れない既存通知契約、S5-D2 と異なる lifetime や実機経路の追加が必要なら Phase A に返す。

## 5. テストとレビュー計画

| 条件 | 必須テスト・観測 |
|---|---|
| AC1、AC2 | `pwsh -NoProfile -File tools/content-pin.tests.ps1`。追加/更新/未知/別組/壊れ/競合/置換失敗/通知の順/通知失敗/更新失敗、text・prop・tree conflict と、指示欠落・未管理・ローカル変更の各 fixture。実 SVN case V |
| AC1、AC3 | `pwsh tools/run-tests.ps1 -Filter '(ContentPinFileTests|ContentAcquireRequestsTests|ContentAcquireBatchTests|ContentAcquireLauncherTests)'` と末端名の照合。新規 leaf は `OneStarMaker.Tests.Editor.Play.ContentPinFileTests.ExternalWriterOutputKeepsReaderContract`、`OneStarMaker.Tests.Editor.Play.ContentAcquireBatchTests.OnlyClaimedRequestCanSucceed`、`OneStarMaker.Tests.Editor.Play.ContentAcquireBatchTests.FailedOrDeferredRequestCannotSucceed`、`OneStarMaker.Tests.Editor.Play.ContentAcquireBatchTests.ReloadAfterClaimExitsWithoutConsumingNextRequest`。実 batch case B0/B1/B2/B3/B4 |
| AC4 | 実取得 case M/G/V/B1/B2。限定 run の `OneStarMaker.Tests.Editor.Play.ContentAcquireLauncherTests` から `Pin_RevisionMissingAtTheOrigin_IsNotFound_TakesNothing_AndKeepsTheRecord`、`Pin_DigestDifferentFromTheTransport_IsIntegrityFailure_TakesNothing_AndKeepsTheRecord`、`UnreadablePin_IsRefused_PublicStartIsFailed_AndTheCacheRootIsNotCreated` の Passed を照合。D2 後も既存 request と launcher の fixture が同じ port に達することを diff で照合 |
| AC5 | `pwsh tools/contract-audit.ps1` と `pwsh tools/contract-audit.tests.ps1`。Framework Editor / Runtime の実行、assembly 参照の拒否、tools の許可、コメントの許可。Harness の差分は `pwsh tools/Harness/tests/ScenarioUnity.Tests.ps1`、driver の dry-run、`pwsh tools/docs-audit.ps1` |

- 相互運用は offline テストで実 writer の合成入力に対する出力をテスト fixture と照合し、Unity では同じ fixture を実 `ContentPinFile.Read` に渡す。未知 key の値、大小文字が異なる組、重複失敗と不正 Unicode、revision/digest の境界を含める。`OnlyClaimedRequestCanSucceed` の負例は既存の Move port で claim の直前に後着へ差し替える場合、選択 ledger の保存が失敗し旧値が残る場合、処理中 file の削除だけが失敗する場合を含む。ID が欠落・重複した batch 引数は processor を呼ばない。
- 起点 filter: `(ContentPinFileTests|ContentAcquireRequestsTests|ContentAcquireBatchTests|ContentAcquireLauncherTests)`。影響を読む起点。B の Unity 実行はコンパイルまで。判定 C の限定 run は上表の集合。VFX に関わる描画条件はない。全回帰ゲート: 流さない。
- offline .NET の証拠: 該当なし。外部 PowerShell と SVN の必須証拠は判定 C のこの PC で取得。誤った実装の別 patch run: なし。P と H が異なる正常対照と失敗対照を必須とする。
- 実機は独立した判定 C が `pwsh tools/s5e-content-acquire.ps1 -RunId <id> -Commit <GO SHA> [-Only <case>]`。SVN の実在コマンドを入れてから、一回の run で新しい別フォルダの file URL リポジトリと WC を使う。既存の `tools/s43c-acquire-triggers.ps1` の origin publish と Editor 接続を再利用し、P と H の二 revision を使う。M は Built を選んで手動 pin の後に Play 押下で取得、加えて別の空 cache で共通通知。G は実 Git の post-checkout 例、V は SVN の初回 checkout と修正後 update、さらに競合を一件作り通知/既存 pin の前後を照合。B0 は pending 通知のある通常 batch、B1 は Editor 未起動状態で正しい明示 batch、B2 は指定した P が取得元に無い明示 batch。digest 不一致は限定 Unity run で証明する。各成功 case の独立した空 cache から、設定・宣言・供給を揃えて P と H を区別する。既存の供給 receipt と ledger、最新 run の XML、ログ、argv（秘密除く）、process exit、通知前後と ID を保存する。
- B の出口は対象の offline テストと Editor コンパイル、手動 CLI、実 Git hook、SVN checkout/update の軽い動作確認。各 route の一件の pin と依頼 file の前後・終了コードを専用 checkout で保存する。Unity 限定 EditMode、明示 batch・Build・Play の対照は Editor 運用に従い C へ渡す。古いログや exit 0 単独を証拠にしない。Harness の watch/停止規則を適用し、強制終了を batch 成功にしない。証拠は同一 PC の Artifact Storage で固定して引渡す。
- B3 は `Add-ScenarioCase -Patches` で専用 checkout だけに検証用 Editor fixture を当てる。共通 launcher の worker を保持し、終了ログに先立つ claim ID を観測した fixture が二件目の通知を置いて `EditorUtility.RequestScriptReload` を一回要求する。claim、後着通知、reload の順をログへ残す。開始した一件の中断と非 0、二件目の未消費、次回 cleanup で新しい通知を上書きしないことを確認する。B1/B2 と同じ製品 batch 入口を使い、test 用の分岐を公開入口に追加しない。
- B4 は通知 A の ID を渡して起動する前に通知 B に置き換える。取得開始 0 件、A の outcome を成功にせず非 0、B の bytes が pending に残ることを実機で確認する。
- 実行見積もり（判定一巡、実測値が長ければそちらで判定）: origin 準備 15 分、限定 Unity run 15 分、M/G/V/B0/B1/B2/B3/B4 は各 8 分、offline 計 5 分。総額上限見積もり 99 分、各一回。対象の専用時間を確保し、既存 Unity/重い処理と重ねない。実行前に現測と累計を確認する。
- 未知経路: A で Apache Subversion CLI 1.15.0（VisualSVN 配布の展開版）を使い、空白を含む別フォルダに作った使い捨てリポジトリへ `svnadmin create` → `file:///` checkout → 他 working copy から commit → update → `status --xml` を実行した。初回と更新後の内容が変わり、text conflict の update は exit 0、XML には `item="conflicted"` が 1 件。製品用の SVN 設定と hook の実装は未作成。明示 batch の update 継続・終了・reload は未確認。実 Unity が必要なため判定 C の B0/B1/B3 で初回確認する。成立しなければ起動・観測基盤の不足と製品の欠陥を判別して A へ戻す。
- 高コスト証拠: 初回起動を含む上記一巡は判定 C で一回。期待の P は driver が実行前に固定した公開済み fixture の revision と manifest bytes の digest から導出し、製品の出力を正本にしない。照合は判定担当が原記録を読んで表にする。独自の照合 script 凍結および人間の目視判定は無し。
- A0/A1 主担当: Codex / GPT-6 / OpenAI。C' は normal のため独立レビューと証拠の監査を省略する計画。A2 の独立レビューは次節。

### 5.1 A2 の独立レビューと A3 の採否

- A2 入力版: 固定 base `bc767eddf96177868c8837597b5373277e96b2a6`、architecture の copy SHA-256 `b8647d63738d5a3c4b1b278b8fb47e7de33ba545fbb094d781f412a2a6fea1a6`。担当は別 Codex / GPT-6 / OpenAI。clean detached checkout と copy を照合。他方の所見の事前共有なし。同系列の共通の盲点はあり得る。
- A2 目的レビュー: 原文 SHA-256 `7dc8c948480bf4575f97eaa80d814c327446fd5c83cadbd04ad1d3f0030601d6`。別 Codex / GPT-6 / OpenAI。目的・利用者のみを入力。対象 pin の保全、入口間の同じ base、機械可読な失敗、別フォルダ SVN、常駐処理・hook 管理不要を採用。SVN の管理対象は checkout と pin の入力。配信 Content bytes は既存の取得元を使う。pin を選んで利用する経路の失敗を閉じ、旧来の意図的な pin なしは維持する。
- A3 統合（Codex / GPT-6 / OpenAI）: P1 の reload 観測と非 0 終了、ID に紐付く取得・選択・cleanup・ログを採用。P2 の v1 互換、working copy の対応運用の直列化、一件指示の reader 所有、VCS audit の走査、D2 の配置と T1 の役割を採用。計画の目的・利用者の文言は維持した。アーキテクチャ担当は固定 copy `f98fac85676346749f7b1b60aeb154f8f1bf96ceebd4d1114f1286cc3f0e9bda` の差分で P1 の解消を確認。追加の実証手順 3 件は B3 の検証用 patch、同一 pin fixture の受け渡し、Phase B の実行区分に反映した。
- 外部計画レビュー 1 巡目: [Draft PR #384](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384)、head `acd56167a36ee641b239d7b6d851b18742483bb7`、起草・A2 に関与していない別 Codex / GPT-6 / OpenAI。P1 は起動前に ID を固定し、claim 前に置き換わった通知を未処理のまま残す条件と B4 を採用。P2 は SVN の指示 file 自身の管理状態確認、既存 launcher の負例 3 件と Built の実機条件を採用。目的・利用者の文言は維持する。
- A2 のアーキテクチャ担当は固定 copy `44a2ee8e8a618ca53d8cf0e5104f4c38f3a5a32877f88542cf6405cadf5fb664` で AC3 の取得開始境界を再確認。既存 processor が claim と PutBack を所有する設計を確認し、負例に Move 直前の通知差し替えと ID 引数の拒否を追加した。
- A3 外部差分レビューと owner 凍結: 未完了。

## 6. Phase B 実装結果

- 未着手。動作確認も未実施。

## 7. Phase C

- 判定: 未実施

## 8. Phase C'

- 独立レビュー: 未実施
- 証拠の監査: 未実施

## 9. Phase D

- 未着手。
