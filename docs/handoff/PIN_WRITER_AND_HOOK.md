# S5-E pin の更新と checkout 後の Content 取得

## 0. メタデータ

- type: `slice`
- status: `A`、revision 2 検討中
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

- 目的: 開発者が Git または SVN から取得したビルド前の Unity アセットを、プロジェクト内でそのまま編集・ビルドに使えるようにする。ビルド済みの配布 Content は R2 や LAN の配布経路から取得し、更新後に取得を依頼する場合も手作業・明示 batch と同じ pin と設定で同じ base を選べるようにする。pin を書く場合は他の pin を保全する。SVN リポジトリは当面、同じ PC の別フォルダに置く。
- 利用者: OSM を採用した Unity プロジェクトでアセットを編集・ビルドする開発者と、そのチェックアウト・更新や配布 Content の取得を自動化する担当者。
- 目的・利用者の修正: revision 1 の原文は [Draft PR #384 の f4226cda](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/f4226cdac10ad0ea5f5ebbe928e28c4d55496552/docs/handoff/PIN_WRITER_AND_HOOK.md#1-目的と対象外)。owner は凍結確認で計画の修正を選び、ビルド前のアセットは SVN/Git、ビルド済みのアセットは R2 などのクラウドか LAN から取得する意図を明示した。この指示をもとに、pin 指示 JSON を SVN の代表とした初稿を訂正し、Unity で使う元アセットの checkout を検証対象に入れる。
- 対象外: Workset の列挙・選択・管理、既存 Git 履歴や Unity project の SVN への移行、remote SVN サーバーの構築、hook の自動登録、配布物の VCS 保存、新規 R2 adapter・配信経路・選択順位の変更。S5-D2 の移設と公開は別 PC の担当が所有する。
- 現況: 上位 [S5 program](EDITOR_WORKFLOW_PROGRAM.md) §5・§7 と [Content 解決 program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8・U7 が入力。用語と置き場は次のとおり。
  - **元アセット**はビルド入力として Unity が読む Scene、Prefab、素材等と対応する `.meta`。Git はプロジェクト内の既存の管理方法を使う。SVN リポジトリ本体はこの PC の別フォルダ、working copy は対象の Unity プロジェクトの `Assets/` 内に専用サブフォルダを一つ選ぶ。担当するファイルを二つの VCS に重ねない。SVN の checkout/update の単位は、このアセット用 working copy。
  - **配布 Content** は既存 BuildSystem が生成する bundle、manifest、索引等。R2 は [既存の `content fetch`](../../tools/Artifacts/README.md#開発content-1件の保存と取得content-collect--inspect--fetch) で検証済みの `payload/` に取得する。その配布物を pin 経路で使う場合は、利用者が通常配布物の `transport.json` と `content/` を既存の供給 root の `<revision>/` に配置し、同じ revision と期待 digest を指定する。LAN は既存供給元の設定で利用する。配布経路は元アセットの checkout と独立している。
  - **pin** は配布 Content の revision と期待 digest を指す。ローカル pin と通知は `UserSettings/` に置く。checkout だけで配布物の版を選び直す操作は発生せず、明示設定した場合だけ pin writer と取得の依頼へつなぐ。
- 現行経路: `tools/content-acquire-request.ps1` は v1 の依頼を replace する。依頼は作成時の pin を保持せず、`ContentAcquireRequestProcessor` が処理時の設定と pin を `ContentAcquireLauncher` へ渡す。batch では `ContentAcquireRequests` の通常購読が動かない。Play 側にも同じ launcher と選択契約の呼出がある。

| UC | 利用者が決める入力 | 機械が決める値と根拠 |
|---|---|---|
| pin の追加・更新 | 作業時に pin の一件（contentSet、target、提供済みの revision と期待 manifestSha256）。別 project から使う場合だけ projectPath。どの配布物を許すかを表明する入力 | 既定 project は script の checkout の `unity`。出力は既存の `UserSettings/OSMContentPin.json`。既存 entry と未知の key を引き継ぐ |
| 元アセットを checkout/update | Git では利用するブランチ、SVN は初回にリポジトリ URL と対象プロジェクト内の専用 `Assets/` サブフォルダ。実行時に対象 working copy を選ぶ | VCS が元アセットと `.meta` を一緒に展開し、Unity は通常の import で読む |
| 更新後に取得を依頼 | 利用する場合のみ hook／wrapper に対象 project と取得依頼を設定する。意図的に pin を変えるときだけ一件の指示を渡す | 明示の pin があれば更新を確定してから共通依頼 script を呼ぶ。指示無しの取得依頼では既存の pin と設定を使う |
| 閉じた Editor で取得 | 実行時に project を選び、明示 batch で処理する。既存設定で RunPurpose と取得元を選ぶ | 起動例は Unity の指定版を使い、起動前に通知の ID を読み取って batch へ渡す。ID の手入力は不要。batch はその依頼を一件処理し、既存取得の結果に従って終了する |

## 2. 意思決定と受け入れ境界

**問い。** Git／SVN から得た元アセットを Unity で直接利用でき、更新後に配布 Content の取得を依頼した場合に手動・明示 batch と同じ取得・選択になるか。

**進める最低条件の不変条件**

- I1。pin の読み書きで残りの entry と未知の key を失わない。壊れた既存 file、書込失敗・競合で依頼を先に公開しない。探索先は `ContentPinFile.Parse`、`ContentPin`、通知 script の rename と処理時読取り。手書きと tool の同時編集は tool の排他範囲外。既に公開済みの通知は従来どおり現在値を処理する。
- I2。取得と base 選択は既存の処理を通り、pin 不成立時に head へ降格しない。通常の Unity batch は通知を消費しない。探索先は `ProductPorts`、`TakeSnapshot`、`ContentUnitAcquireStep`、`ContentBaseSelection`、Play 側の取得。新規 batch の domain reload と終了は実機で観測する。
- I3。VCS 呼出は `tools/` 側が持つ。失敗または競合の残った SVN checkout/update は pin と通知に達しない。Framework と Runtime の VCS 実行・型・SDK 依存を audit が拒否する。探索先は既存 asmdef、contract-audit の assembly 解決・ソース走査。SVN の実環境は §5 に記録する。
- I4。元アセットと `.meta` の所有を同じ VCS に置く。SVN の例は承認済みの専用範囲にだけ展開し、既存の Git 管理ファイルや利用者の別のアセットを上書きしない。build 出力と取得 cache は既存の配布・取得経路が所有する。SVN の repo revision と配布 Content の revision/digest に変換規則を設けない。調査起点は既存 `Assets/` の Git 管理、Unity の asset import、既存の R2 fetch と Local/LAN directory。

**成立条件。** この PC の別フォルダの SVN と Git から取得した元アセットを Unity に直接置いて import できる。必要な場合に明示指定した pin を保存し、更新後の取得を依頼できる。Editor を閉じた状態から明示 batch が取得と検収を終える。手動・Git・SVN・batch は、共通の設定と pin に対し同じ配布 base の identity を選ぶ。

| ID | 条件 | 合格と失敗の境界 |
|---|---|---|
| AC1 / I1 | tool は既存 v1 を全件検証し、完全一致の contentSet/target の revision と digest だけ差し替えるか一件追加。未知の root/entry の property と他の entry の値を保つ。UTF-8 で同一ディレクトリの一時 file から置換 | 不存在だけ新規作成できる。構文、重複した既知 key、重複の組、必須値、他 entry が不正、読取拒否、置換エラー時は既存 bytes と通知を維持し非 0。並行 tool 二件は排他で順番に書くか一方が明示失敗。両方成功して片方が消えた場合は失敗 |
| AC2 / I1・I3 | Git の opt-in post-checkout 例と SVN のクライアント側の例は、元アセットの更新に成功した後、設定されている場合だけ既存依頼を公開。pin 更新を伴う場合は共通 tool で保存した後に公開 | checkout のみでは pin と通知に触れない。既存 pin で依頼する場合は pin 指示 JSON が不要。明示した指示の欠落・不正、SVN 更新失敗・競合時は新規通知が 0 件。依頼の書込だけが失敗した場合は保存済み pin を保ち、失敗を返して再実行を案内 |
| AC3 / I2 | 明示 batch だけが起動前に固定した request ID の依頼を一件処理する。共通 processor の claim 時に照合してから取得を開始し、同じ request ID と operation ID の終端・処理中 file の回収・結果記録を確認する | exit 0 は対象 outcome が `Acquired` / `AlreadyInstalled`、`selectionSaved` が真、`playRevision` が非空かつ取得 revision と一致し、処理中 file の回収と今回の終端出力が成立した場合だけ。空・拒否・取得/選択失敗・停止・期限切れ・reload は非 0。起動後の最初の claim より前に通知が置き換わっても、後着に対する取得を始めず非 0。未処理の通知は既存 processor の復旧契約で残す。普通の batch は依頼 bytes を保持する |
| AC4 / I2 | 手動の Play 入口と通知、Git/SVN の通知、明示 batch が共通 launcher と選択を通る。共通の P を pin、別の H を origin head とする。開始時に対象 cache は空 | それぞれの request/operation/Play record、選択 ledger と通常 receipt から同じ revision・manifest digest を照合。H の選択は失敗。破損または未供給の P は理由付き失敗となり H を install・選択しない |
| AC5 / I3 | Framework と Runtime のコンパイル対象に VCS client 呼出・SDK 参照が無い。外部 tool のみに置いた正例は audit に通る | 依存または直接の具体 client 呼出を追加した fixture を audit が拒否。コメントや一般的な checkout/selection 語は対象外。動的に隠した任意プログラムを検出する保証は置かない |
| AC6 / I4 | 新規 SVN working copy に checkout し、次の revision へ update した元アセットを Unity がそのパスから import する。Git の代表 checkout も元アセットを含む。配布 Content の取得は既存供給元から行う | Unity の path・GUID・import 後の内容が元アセットと同じで、更新は同じ GUID で観測できる。Git 管理ファイルと重複する SVN 配置を拒否。取得依頼を付けない元アセットの更新前後で配布 cache と pin が同じ。配布取得は別の供給元からの bytes を結果と供給側の記録で確認する |

- S5-D2 との照合: [PR #383](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383) は Draft（確認した head `f88e4516fa23ee771cef51d59d0a8471cc32bdf0`）。公開差分は移設計画の HANDOFF。計画上は `ContentAcquireRequests.cs`、`ContentAcquireLauncher.cs`、`ContentPinFile.cs`、対応する Editor tests の移動、`tools/contract-audit{,.tests}.ps1` の変更が重なる。S5-E の Phase A はこのまま進める。Phase B は S5-D2 の Phase D の後、最新 develop と open PR の予定・差分、namespace・型の可視性・検査番号を照合して開始する。batch と processor は同じ既存 Editor asmdef に置き、対応テストは移設済みの既存テスト asmdef の内部アクセスを使う。移設だけなら記録を更新し、受け入れ条件または責務が変わるなら A の revision を改める。
- ここで答えない問い: SVN へ移す Unity asset の集合と将来のリモート運用は owner の運用計画。Framework 公開化は S5-D2。Player の取得は [S4-5](PLAY_CONTENT_RESOLUTION_PROGRAM.md)。
- 分割の判断: 外部 tool は独立してテストできるが、スライスの出口は共通の取得・選択に接続した対照。実装は外部 I/O、Editor の配線、検査を分ける。検証基盤の変更が汎用 API 追加を越える場合は先行基盤の切り出しを A で判断する。
- 判定: AC1〜AC6 の必要証拠が揃い、常時契約違反が無ければ GO。未充足は NO-GO。A3 後の例外承認 / 決定記録: なし。
- 未決事項: owner の A3 凍結判断。永続 SVN の実パスは運用設定。計画へ実パスの固定は不要。

## 3. 責務マップ

| 予定ファイル | 責務・依存・寿命・テスト境界 | 現在 → 増分（概算） |
|---|---|---|
| `tools/content-pin.ps1`、`tools/ContentPinFile.psm1` | 公開 CLI の対象 project と一件の pin 受付、任意の通知。module は一件の指示 JSON と既存 v1 の検査・編集・一時 file・writer 排他。PowerShell/.NET のみ。資源は一回の tool invocation と checkout の UserSettings。JSON ケースとファイル競合を offline で検査 | 0 → 75 / 185 |
| `tools/examples/content-pin-post-checkout.ps1`、`tools/examples/svn-content-update.ps1` | 各 VCS の任意の接続例。SVN は元アセット用 working copy の境界、checkout/update と status XML を持つ。取得依頼が設定されている場合だけ共通入口へ渡す。取得先選択・cache は既存処理の所有。working copy は利用者所有。失敗境界は fake client と実 SVN で検証 | 0 → 40 / 145 |
| 移設先の `ContentAcquireBatch.cs` | Editor の明示 `-executeMethod` 入口。Editor update の購読、対象の一件の追跡、期限、結果と exit。process/domain の寿命。内部 processor/host/UnityEditor に依存。引数と終端の判定を限定 EditMode で検査 | 0 → 170 |
| 移設先の `ContentAcquireRequests.cs` | 現 processor の claim・処理中 file と既存 ports が唯一の owner。明示実行側が同じ request と終端を観測する小さな内部の継ぎ目。通常購読と batch guard は維持。port で失敗・reload を検査 | 現配置約 420 → 45。既存状態機械の観測なのでここに置く。batch の起動・期限・exit は別 file |
| 移設先の `ContentPinFile.cs` | 読取専用の契約と外部 writer をコメントで結ぶ。read/parse の実装変更は予定しない | 約 190 → 4 |
| `tools/contract-audit.ps1` / `tools/contract-audit.tests.ps1` | 既存の scope と assembly 解決を再利用した VCS 境界検査と正負の fixture。tracked Framework ソース・asmdef の SDK 参照と具象 client 実行を対象にし、既存範囲で Runtime と Editor を確認 | 559 / 437 → 45 / 65。登録と実行経路を二重に持たず、走査を独立した関数にする |
| `tools/Harness/Scenario.psm1`・`ScenarioUnity.psm1`・`tools/Harness/tests/ScenarioUnity.Tests.ps1` | 既存 `Invoke-ScenarioBatch` の `-quit` を明示 opt-in 時だけ外す引数と argv の正負テスト。process timeout/終了確認は既存 owner | 897 / 101 / 817 → 計約 45。同じ batch 起動責務の一引数。別 runner を作らない |
| `tools/content-pin.tests.ps1`、移設先の `ContentAcquireBatchTests.cs` と既存 request/pin tests、`tools/s5e-content-acquire.ps1` | offline の外部境界、Editor 内部の start/finish と v1 の相互運用、実機 driver を別に置く。driver は既存 Scenario の API を使用し、実行ごとに専用 cache/checkout を扱う | 新規約 230 / 160 / 220。既存 request test 613 行には既存 processor の終端観測、pin test 326 行には reader の互換性確認を計約 55 行。一件ずつ既存 fixture の責務内 |
| Architecture 18 章・35 章 | 検証済みの CLI 文書と手順。R2 fetch 後の `payload/` から既存供給 root の `<revision>/` への手動配置と、pin の revision/digest 入力を説明する。実フォルダ名は運用者が設定する | 既存大規模 → 計約 55。既存の pin・依頼の節へ追記 |

## 4. 実装計画

1. S5-D2 の着地点、既存 pin の reader 契約、対象を確定する。Unity C# は `#nullable enable`、Editor 所属、asmdef 参照の追加無し。
2. writer は PowerShell の暗黙の object 化による大小文字・重複・数値の丸めを避け、`System.Text.Json` で編集する。reader と同じ decoded Ordinal の既知 key、改行区切りの組の衝突検査、revision の `ContentOriginQuery.RequireSegment` 相当、64 桁小文字 digest を適用する。contentSet/target は既存 reader の受理範囲を保ち、新規・既存の全体を置換前に再検証。未知の key と値は保持する。writer の read→replace→通知を project 単位のファイルハンドルで保護する。通知だけの従来 CLI は変更しない。ロックを消して別 writer に開かせる方式は使わず、競合は理由付きを返す。
3. SVN は Windows の同一 PC にある `file:///` URL を使う。リポジトリ本体は project の外に置き、ここで検証する Git と SVN の併用例では working copy を `Assets/` 直下の専用サブフォルダに置く。絶対 path を解決し、reparse point と Git に既に登録された範囲との重複を拒否する。Git 管理の親では専用サブフォルダだけを除外し、そのフォルダ自身の隣接 `.meta` は親が管理する。配下のアセットと `.meta` は SVN に置く。親が Git 管理下に無い場合は Git 除外確認を適用しない。初回は未作成または空の範囲に checkout、以降は `svn info` で working copy ルートと期待する URL を照合して update。非対話で競合を解決せず、externals を取らない。内容・property・tree conflict、status 失敗と不明な形があれば通知に進まない。対応する運用は同じ working copy の checkout/update から任意の通知完了までの直列実行。Git の例は元アセットを含む branch checkout を対象とする。
   - 取得を依頼する場合は、既存 pin を使うか、明示した一件を書いてから依頼するかを利用者が決める。`-PinSpecPath` は任意で、指定時だけ v1 形式の一件を検証する。version 管理下の指示を利用すると明示した場合はそのパスの管理状態と変更なしを確認し、未管理の残骸を使わない。明示が無いときは指示ファイルを探さない。build 出力の配置と取得は既存の R2／LAN 手順に従う。
4. 明示 batch は通常の import/test の guard を維持したまま、登録済み host の共通 request 処理を一件回す。文書の起動例は pending 通知を読み、request ID が取れなければ失敗する。Unity 起動時に `-batchmode -nographics -executeMethod OneStarMaker.Editor.Play.ContentAcquireBatch.Run -osmContentAcquireRequestId <観測したID>` を使う（`-quit` は付けず入口が exit）。正式な型名は D2 の結果と照合する。processor は原子的な claim の後、JSON の ID を取得開始前に期待値と照合する。不一致または識別不能なら既存の PutBack で返し、取得を行わず非 0 で終える。既存の最新通知優先は維持する。processor は claim と cleanup の確定点を内部イベントで通知する。batch は main thread をブロックせず、開始と受理済み ID を SessionState に置き、対象の終端で購読を閉じる。reload 後はこの印があれば中断を記録し非 0 で exit し、新しい依頼を claim しない。期限切れは対象 operation だけを既存の入口から取消し、終端未確認なら成功とせず、次回の既存 recovery が処理中 file を引き取る。再試行時は現在の pending を確認し、処理中 file だけが残っていれば同じ意図で通知を再作成する。終端は request ID、operation ID（未受理なら空）、state、reason を batch log の専用行へ一回記録する。
5. 既存の audit に再導入検査を足す。Framework 配下の C#/asmdef のうち既存の asmdef/asmref 対応で Runtime・Editor と判定した製品を対象にする。既知 SDK の assembly/namespace と明示の `Process.Start` / `ProcessStartInfo` の `git[.exe]` / `svn[.exe]` literal を検出する。既存の行正規化は文字列を消すため、呼出名と引数の判定はコメントを除いた入力上で行う。新依存、守れない既存通知契約、S5-D2 と異なる lifetime や実機経路の追加が必要なら Phase A に返す。

## 5. テストとレビュー計画

| 条件 | 必須テスト・観測 |
|---|---|
| AC1、AC2 | `pwsh -NoProfile -File tools/content-pin.tests.ps1`。追加/更新/未知/別組/壊れ/競合/置換失敗/通知の順/通知失敗/更新失敗、text・prop・tree conflict、取得依頼なし、既存 pin での依頼、明示指示欠落・未管理・ローカル変更の各 fixture。実 SVN case V |
| AC1、AC3 | `pwsh tools/run-tests.ps1 -Filter '(ContentPinFileTests|ContentAcquireRequestsTests|ContentAcquireBatchTests|ContentAcquireLauncherTests)'` と末端名の照合。新規 leaf は `OneStarMaker.Tests.Editor.Play.ContentPinFileTests.ExternalWriterOutputKeepsReaderContract`、`OneStarMaker.Tests.Editor.Play.ContentAcquireBatchTests.OnlyClaimedRequestCanSucceed`、`OneStarMaker.Tests.Editor.Play.ContentAcquireBatchTests.FailedOrDeferredRequestCannotSucceed`、`OneStarMaker.Tests.Editor.Play.ContentAcquireBatchTests.ReloadAfterClaimExitsWithoutConsumingNextRequest`。実 batch case B0/B1/B2/B3/B4 |
| AC4 | 実取得 case M/G/V/B1/B2。限定 run の `OneStarMaker.Tests.Editor.Play.ContentAcquireLauncherTests` から `Pin_RevisionMissingAtTheOrigin_IsNotFound_TakesNothing_AndKeepsTheRecord`、`Pin_DigestDifferentFromTheTransport_IsIntegrityFailure_TakesNothing_AndKeepsTheRecord`、`UnreadablePin_IsRefused_PublicStartIsFailed_AndTheCacheRootIsNotCreated` の Passed を照合。D2 後も既存 request と launcher の fixture が同じ port に達することを diff で照合 |
| AC5 | `pwsh tools/contract-audit.ps1` と `pwsh tools/contract-audit.tests.ps1`。Framework Editor / Runtime の実行、assembly 参照の拒否、tools の許可、コメントの許可。Harness の差分は `pwsh tools/Harness/tests/ScenarioUnity.Tests.ps1`、driver の dry-run、`pwsh tools/docs-audit.ps1` |
| AC6 | 実 checkout case G/V。Git/SVN それぞれの元アセットの取得前後と `.meta`、Unity の `AssetDatabase` の GUID・path・読み出し値を観測。関連する専用サブフォルダでの Git 管理衝突の拒否は offline と real Git の専用 fixture。配布 Content の identity は install receipt、配布 bytes の origin は同一 operation の `bytesOrigin` と LAN server の配信記録を照合 |

- 相互運用は offline テストで実 writer の合成入力に対する出力をテスト fixture と照合し、Unity では同じ fixture を実 `ContentPinFile.Read` に渡す。未知 key の値、大小文字が異なる組、重複失敗と不正 Unicode、revision/digest の境界を含める。`OnlyClaimedRequestCanSucceed` の負例は既存の Move port で claim の直前に後着へ差し替える場合、選択 ledger の保存が失敗し旧値が残る場合、処理中 file の削除だけが失敗する場合を含む。ID が欠落・重複した batch 引数は processor を呼ばない。
- 起点 filter: `(ContentPinFileTests|ContentAcquireRequestsTests|ContentAcquireBatchTests|ContentAcquireLauncherTests)`。影響を読む起点。B の Unity 実行はコンパイルまで。判定 C の限定 run は上表の集合。VFX に関わる描画条件はない。全回帰ゲート: 流さない。
- offline .NET の証拠: 該当なし。外部 PowerShell と SVN の必須証拠は判定 C のこの PC で取得。誤った実装の別 patch run: なし。P と H が異なる正常対照と失敗対照を必須とする。
- 実機は独立した判定 C が `pwsh tools/s5e-content-acquire.ps1 -RunId <id> -Commit <GO SHA> [-Only <case>]`。既存の `tools/s43c-acquire-triggers.ps1` の origin publish と Editor 接続を再利用し、元アセットの VCS 履歴とは独立に P と H の二つの通常配布 revision を用意する（単位配布と分ける fixture）。LAN の配布接続は `tools/s43b-lan-server.ps1` の既存検証経路を使う。R2 は既存の取得と配置の手順を記載する。S5-E で実クラウドへの新規接続検証は増やさない。
- M は Built を選んで手動 pin の後に Play 押下で取得し、別の空 cache で共通通知も確認。G は専用の実 Git checkout で元アセットと `.meta` を更新して opt-in hook。V は同じ PC の使い捨ての別フォルダ SVN に Editor が生成した小さな元アセットと `.meta` を入れる。専用 Unity checkout の親 Git で `/unity/Assets/<専用名>/` だけを除外し、隣接するフォルダの `.meta` は親の fixture で管理する。V は v1 初回 checkout、取得を設定しない v2 への実更新、指示 JSON の無い既存 pin での v3 への実更新を順に行う。G/V の期待 GUID は checkout 前に Git tree または SVN リポジトリの `.meta` から採り、実 Editor の GUID と path の相互 lookup、型付き asset の内容が旧値から新値に変わることを比較する。V の v2 は pin・通知・cache の前後不変、v3 は P の receipt と LAN の配信を確認。競合の負例で通知・pin の前後を照合する。配布物は各 VCS の作業コピー外に置く。
- B0 は pending 通知のある通常 batch、B1 は Editor 未起動状態で正しい明示 batch、B2 は指定した P が取得元に無い明示 batch。digest 不一致は限定 Unity run で証明する。各成功 case の独立した空 cache から、設定・宣言・供給を揃えて P と H を区別する。供給 receipt と ledger、最新 run の XML、ログ、argv（秘密除く）、process exit、通知前後と ID、元アセットの import の観測を保存する。
- B の出口は対象の offline テストと Editor コンパイル、手動 CLI、実 Git hook、SVN checkout/update の軽い動作確認。各 route の一件の pin と依頼 file の前後・終了コードを専用 checkout で保存する。Unity 限定 EditMode、明示 batch・Build・Play の対照は Editor 運用に従い C へ渡す。古いログや exit 0 単独を証拠にしない。Harness の watch/停止規則を適用し、強制終了を batch 成功にしない。証拠は同一 PC の Artifact Storage で固定して引渡す。
- B3 は `Add-ScenarioCase -Patches` で専用 checkout だけに検証用 Editor fixture を当てる。共通 launcher の worker を保持し、終了ログに先立つ claim ID を観測した fixture が二件目の通知を置いて `EditorUtility.RequestScriptReload` を一回要求する。claim、後着通知、reload の順をログへ残す。開始した一件の中断と非 0、二件目の未消費、次回 cleanup で新しい通知を上書きしないことを確認する。B1/B2 と同じ製品 batch 入口を使い、test 用の分岐を公開入口に追加しない。
- B4 は通知 A の ID を渡して起動する前に通知 B に置き換える。取得開始 0 件、A の outcome を成功にせず非 0、B の bytes が pending に残ることを実機で確認する。
- 実行見積もり（判定一巡、実測値が長ければそちらで判定）: origin 準備 15 分、限定 Unity run 15 分、M/B0/B1/B2/B3/B4 は各 8 分、G/V は各 15 分、offline 計 5 分。総額上限見積もり 113 分、各一回。対象の専用時間を確保し、既存 Unity/重い処理と重ねない。実行前に現測と累計を確認する。
- 未知経路: A で Apache Subversion CLI 1.15.0（VisualSVN 配布の展開版）を使い、空白を含む別フォルダに作った使い捨てリポジトリへ `svnadmin create` → `file:///` checkout → 他 working copy から commit → update → `status --xml` を実行した。text conflict の update は exit 0、XML には `item="conflicted"` が 1 件。revision 2 では試験用の `Assets/` サブフォルダへ元ファイルと対応する `.meta` を直接 checkout し、update で本文が変わり `.meta` が同じ bytes で残ることをファイル上で確認。実際の Unity import は判定 C の G/V、明示 batch の update 継続・終了・reload は B0/B1/B3/B4 で初回確認する。成立しなければ起動・観測基盤の不足と製品の欠陥を判別して A へ戻す。
- 高コスト証拠: 初回起動を含む上記一巡は判定 C で一回。期待の P は driver が実行前に固定した公開済み fixture の revision と manifest bytes の digest から導出し、製品の出力を正本にしない。照合は判定担当が原記録を読んで表にする。独自の照合 script 凍結および人間の目視判定は無し。
- A0/A1 主担当: Codex / GPT-6 / OpenAI。C' は normal のため独立レビューと証拠の監査を省略する計画。A2 の独立レビューは次節。

### 5.1 A2 の独立レビューと A3 の採否

- A2 入力版: 固定 base `bc767eddf96177868c8837597b5373277e96b2a6`、architecture の copy SHA-256 `b8647d63738d5a3c4b1b278b8fb47e7de33ba545fbb094d781f412a2a6fea1a6`。担当は別 Codex / GPT-6 / OpenAI。clean detached checkout と copy を照合。他方の所見の事前共有なし。同系列の共通の盲点はあり得る。
- A2 目的レビュー: 原文 SHA-256 `7dc8c948480bf4575f97eaa80d814c327446fd5c83cadbd04ad1d3f0030601d6`。別 Codex / GPT-6 / OpenAI。目的・利用者のみを入力。対象 pin の保全、入口間の同じ base、機械可読な失敗、別フォルダ SVN、常駐処理・hook 管理不要を採用。SVN の管理対象は checkout と pin の入力。配信 Content bytes は既存の取得元を使う。pin を選んで利用する経路の失敗を閉じ、旧来の意図的な pin なしは維持する。
- A3 統合（Codex / GPT-6 / OpenAI）: P1 の reload 観測と非 0 終了、ID に紐付く取得・選択・cleanup・ログを採用。P2 の v1 互換、working copy の対応運用の直列化、一件指示の reader 所有、VCS audit の走査、D2 の配置と T1 の役割を採用。計画の目的・利用者の文言は維持した。アーキテクチャ担当は固定 copy `f98fac85676346749f7b1b60aeb154f8f1bf96ceebd4d1114f1286cc3f0e9bda` の差分で P1 の解消を確認。追加の実証手順 3 件は B3 の検証用 patch、同一 pin fixture の受け渡し、Phase B の実行区分に反映した。
- 外部計画レビュー 1 巡目: [Draft PR #384](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384)、head `acd56167a36ee641b239d7b6d851b18742483bb7`、起草・A2 に関与していない別 Codex / GPT-6 / OpenAI。P1 は起動前に ID を固定し、claim 前に置き換わった通知を未処理のまま残す条件と B4 を採用。P2 は SVN の指示 file 自身の管理状態確認、既存 launcher の負例 3 件と Built の実機条件を採用。目的・利用者の文言は維持する。
- A2 のアーキテクチャ担当は固定 copy `44a2ee8e8a618ca53d8cf0e5104f4c38f3a5a32877f88542cf6405cadf5fb664` で AC3 の取得開始境界を再確認。既存 processor が claim と PutBack を所有する設計を確認し、負例に Move 直前の通知差し替えと ID 引数の拒否を追加した。
- revision 1 の外部差分レビュー: head `f4226cdac10ad0ea5f5ebbe928e28c4d55496552`。別 Codex / GPT-6 / OpenAI が前巡の3件の解消と新規の阻害なしを確認。owner は凍結せず §1 の修正方針を示した。
- revision 2 の目的レビュー: 新しい原文 SHA-256 `a1089c1df350cf7fc6c68f855a237af3709f436aa121418b82fb90849eabf5cd`。別 Codex / GPT-6 / OpenAI、目的・利用者のみを入力。元アセットと `.meta` の直接配置、R2／LAN の配布経路、任意の取得依頼、別々の入力や自動強制の回避を採用。
- revision 2 のアーキテクチャ差分レビュー: 同じ base、copy SHA-256 `6517b83320c40fdadd9284c138e3fccb5a6328edb11f052e1c9f8a00b626e20d`。別 Codex / GPT-6 / OpenAI。通常の install receipt と bytes origin の証拠を分け、Git の除外範囲・既存の追跡範囲、G/V の GUID と元アセットの読込、V の三段階の checkout/update を具体化する指摘を採用した。
- revision 2 の外部計画レビュー 1 巡目: head `c6c49f5a5d56242581e588e856d5c885d544dd36`。別 Codex / GPT-6 / OpenAI。VCS と配布の分離、SVN 本体と Unity 配下 working copy、任意通知と G/V の検証の整合を確認。R2 fetch が private `payload/` に展開する時点で終わる指摘を採用し、既存供給 root への手動配置の責務を §1・§3 に明記した。
- revision 2 の外部計画差分確認と owner 凍結: 未完了。

## 6. Phase B 実装結果

- 未着手。動作確認も未実施。

## 7. Phase C

- 判定: 未実施

## 8. Phase C'

- 独立レビュー: 未実施
- 証拠の監査: 未実施

## 9. Phase D

- 未着手。
