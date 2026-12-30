# S4-5c — Windows Player の起動成功の保持と cache 回収

## 0. メタデータ

- type: `slice`
- status: Phase B 完了。owner 承認の画面キャプチャ版 BExitSmoke で出口の2点を観測。
- task: `s4-5c`
- branch: `codex/s4-5c-player-cache`
- implementation base commit: `c5bed5600d58bd177303e154fa95c8738988e0f1`
- implementation head commit: `この票を含む commit`
- A3 凍結記録: owner（依頼者）の 2026-12-30 の指示「それ終わったら凍結しよ」に基づき、§5.6 の5件を反映した revision 6 を凍結。B 出口に限り §5 の `BuildPlayable`・`CopyUnitPlayer`・`PublishA` と完全修飾名 `SampleGame.Tests.Editor.Build.PlayerUnitEndToEndTests.BExitSmoke` の Explicit leaf を許可する。B 出口 45 分、判定 C 175 分の合計上限 220 分を承認範囲に含める。実機観測は B/C で取得する。
- risk: `high`（永続する保持の所有者、別 process と並行する回収、アプリ起動の寿命）
- owner: root
- created: 2026-12-30
- expires: 2027-02-28 または Phase D の harvest
- harvest to: [起動契約 §4.7](../../unity/Assets/Docs/Architecture/04-app-startup.md#47-設定の読み込みappconfig)、[cache 契約](../../unity/Assets/Docs/Architecture/13-resource-system.md)、[Windows Player 実測](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)、親 program §8。要求側の容量不足で保持主体と `required`／`available` の値を読めるようにする後続入力は、Phase D で [親 program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §10 の U11 (n) に追記する。
- Phase A snapshot: 本 HANDOFF の A3 revision 6 凍結コミット。固定 SHA は PR #388 の状態ブロックと B への引継ぎで渡す。A3 の凍結入力に Git 外の補助ファイルはない。A2 の入力と結果は §5.1。
- Phase B result snapshot: §6。観測成立回の取得案内は `s4-5c/phase-b-exit-screen.json`、試行1・2の取得案内は `s4-5c/phase-b-exit.json`。両方とも同一 Windows PC の私有引継ぎ先にローカル固定済み（未昇格）。判定 evidence bundle と C' blind bundle は未生成。
- 引継ぎ票: 次の担当は修正差分の再確認。進行役は Draft PR #388 の状態ブロックを新しい implementation head に更新する。凍結時の §0–§5 と今回の §6 を読み、正式な時間上限、再起動後の回収と全 AC の判定は §5 に従い判定 C で実施する。

## 1. 目的と対象外

- 目的: 単位に分けた revision を明示起動する Windows Player で、前回起動できた内容を保持しながら別の revision を試せるようにする。取得中に終了した後も同じ置き場から起動し直せ、共有中のデータを守りながら残骸を回収し、容量が不足した理由が分かること。
- 利用者: Windows 上で遊べる Player を使って content の revision を検証する開発者。
- 現況と根拠: [親 program §8](PLAY_CONTENT_RESOLUTION_PROGRAM.md#8-スライス列) と [S4-5 の残りの進め方](PLAY_CONTENT_RESOLUTION_PROGRAM.md#s4-5-の残りの進め方) の c、および [cache 戦略 §9.2](CONTENT_CACHE_STRATEGY.md#92-editor-と-player)。S4-5b は PR #343、S5-c2 は PR #368 で完了。S5-d2 の移設も PR #383 で完了。c は U10 の拡張承認を開始・凍結の前提に持たない。現行の Player は単位の組を検証・登録して初回 Scene の後に先読みする。Player 用の起動成功の根・明示の起動時回収の接続は無い。登録済み単位は既存の session の lease が守り、store には `MarkLaunched` と `Trim` がある。
- 対象外: Player overlay（d/e）、別 PC や実回線（f/g/m）、他 OS と設定搬送（h・h-A・h-I）、端末の install・更新・撤去（s-A・s-I）、hash 性能（k）、Editor の選択根/操作変更、配信と自動フォールバック。

| UC | 開発者の入力・操作 | 機械が決めること |
|---|---|---|
| 遊べる Player の明示起動 | 起動時に現行の revision・索引 digest・取得元と、ローカル NTFS の cache root・正の予算を渡す。対象の選択と開発用 disk の利用上限の指定に使う | 起動側が同じ Windows Player 配置から持ち主を導出して store へ明示。起動成功に対応する根と使用単位、共有予算の実効値、回収候補を既存の規則で決める |
| 終了・再起動・容量不足後の再試行 | 同じ置き場と Player の配置で、検証したい revision を指定して起動し直す | 残骸の判定、再取得、根の更新、回収は自動。取得する revision はその起動の明示指定で決まる |

Windows の持ち主は `Application.dataPath` を `Path.GetFullPath` で絶対 path にした後、区切りを `/` に揃え、末尾の区切りを除き、`ToLowerInvariant()` で小文字に揃えた配置名へ `player-windows:` を付けた値。Windows の通常の大小文字非区別の NTFS 配置では、同じ配置の綴り違いを結び、異なる `_Data` 配置を区別する。大小文字の区別を明示的に有効にした directory、別名経由・移設をまたぐ同一性、install ID の発行は今回の配置契約の外に置く。設定入力は現行 key を使う。新しい起動ログで使う配置の識別は固定ラベル `cache=unitCache` とし、持ち主はローカルの store に記録する。

## 2. 意思決定と受け入れ境界

**問い。** 同じ Windows Player 配置と明示の cache root で、最後に起動できた revision を保護しながら、別の起動試行、容量不足からの再試行、取得途中の終了からの再起動が成立するか。

### 最低条件

| ID | 不変条件と、それを崩しうる既存経路 |
|---|---|
| I1 | 失敗した起動が同じ持ち主・contentSet の成功根を書き換えず、根が起動の選択を変更しない。調査境界は `ContentUnitStartup.Decide/Install`、initializer の Playable 分岐、`StartupSceneRequests.Add` と `MarkLaunched`。Add の正常 return には自己取消・撤去も含まれ、名前で引いた Stable は同じ個体の証明にならない。 |
| I2 | 回収は起動の組、有効な保持根が保護する正常な単位、使用中の lease、生きた取得予約と staging を守る。生存や同一性が不明な対象も保持する。確定した破損は、lease と同一性の再確認を経て既存の隔離契約を適用する。調査境界は `RegisterVerifiedUnits` の再検証と layer lease、`Trim` の分割 transaction、`CheckDemandFits` と sweep の所有判定。登録前の trim と、判定結果を保存して後から直接削除する順序を避ける。 |
| I3 | 未検証の単位が installed に公開・登録されない。調査境界は `ContentUnitSupply` → `ContentUnitAcquisition` → lease 付き公開と再検証。body の受信と installed の公開を同義にしない。 |
| I4 | 通常の同梱起動、smoke、Editor Play は Player 用の根と起動時回収を起動しない。調査境界は baked の種類・明示の単位決定と初回 Scene の分岐。Player 判定だけ、または cache の path だけの条件では他経路へ漏れる。 |
| I5 | 根の保存・回収の失敗で、成立済みの初回 Scene の撤去、session の close、Player の失敗終了が起きない。起動時 `Trim` の前提は今回の根の `Written`。調査境界は Playable 分岐から `CleanupAfterStartupFailureAsync` への catch、`MarkLaunched` の戻りと引数検査、`Trim` の worker からの例外と復帰。 |

- S1: 同じ Player 配置・contentSet で初回 Scene の個体が Stable に達して使える起動だけが、検証済み索引とその時点で同じ session に登録済みの単位を成功根へ記録する。
- S2: 起動時の回収と要求側の予算判定が store の実効予算・保護規則を使う。起動時の回収では、上限未達と使用量・実効上限・保護種別が分かる。要求側では、既存の failure report で `BudgetUnsatisfied` を特定でき、保持を解放して同じ要求を再試行できる。要求側の保護主体や byte 数の詳細化は親 program §10 U11 (n) の観測の入力に送る。
- S3: 閉窓・強制終了それぞれで、残骸のある場合は次の回収で片付き、同じ cache で再取得し、さらに 1 回再起動して有効な単位を失わない。
- 未観測: 強制終了直後に残骸が残るか、Win32 自動クリックが Title に届くかは、Phase B の最後に製品相当の IL2CPP Player で §5 の限定動作確認を行う。各検証が上限時間に収まるかと、IL2CPP での各受け入れ条件の判定は Phase C に置く。

### 受け入れ条件

| AC | 判定例と失敗対照 | 条件・証拠 |
|---|---|---|
| AC1 | 同じ exe と置き場で A を起動し、成功根を確認。明示した B の bootstrap を試行用 cache で不足させて起動を失敗させる。A の根の revision/digest/単位と活動時刻を保ち、B の指定した bootstrap の欠けによる起動失敗を、fixture の欠け・起動段・例外と実終了コードで照合する。A や同梱への切替えは 0 件。取得元を止めた状態で A を明示して初回 Scene へ再到達できることを確認する。B の組を正規の取得で揃えて再起動し、B の初回 Scene の個体で Stable/Ready に達した時だけ B に置換。別の持ち主・別 contentSet の有効な根を保つ。配置名の大文字小文字、区切り、末尾区切りの違いは同じ持ち主として扱い、別配置は別の持ち主とする。同名の別世代が利用可能でも、返された初回個体が閉じていれば根の更新は 0 件。起動 token が取消済みの対照も 0 件。 | I1・S1。T1 と T3 LaunchRoots。 |
| AC2 | 起動済みの bootstrap と初回 Scene までに登録した追加単位を session が保持した状態で回収。他の持ち主の根、別 process の read lease、body 停止中の予約/staging、判定不能な残骸を候補と区別する。圧力の対照で候補のみ回収される。保護された量で予算に届かない場合は起動時 `Trim` の状態、処理段、使用量、実効上限、保護の種別と各対象の型付き結果を照合する。測定不能の値はその状態を示す。記録済み共有予算を適用し、入力値での上書きは 0 件。要求側は押下後の `kind=Request` と同じ batch の failure report に `BudgetUnsatisfied` があり、対象の登録 0 件であることを確認し、lease・予約を解放して同じ revision の要求が成功することを確かめる。 | I2・S2。T1 と T3 Pressure。初回 Scene までに登録した追加単位の保護と判定不能の対照は T1。`spring-full` で T3 が観測する起動の組は bootstrap。 |
| AC3 | 有効な取得が body 1 byte を送り、予約と staging の実在を確認してから、取得中の Player に閉窓を送る系と自分の process だけを強制終了する系をそれぞれ実行。閉窓系は `WM_CLOSE` の送信成功と自然終了を、強制終了系は body 停止を確認して行う意図した kill と終了を必須にする。timeout 後の後片付けの kill はどちらの証拠にも使えない。終了を確認し、停止対象の installed/登録は 0。強制終了系では終了直後に残った予約/staging の少なくとも 1 組を識別し、次の起動の回収前後で消失を確認。閉窓系は終了時に消えていてもよい。両系で一度目の再起動後は同じ単位の取得と登録に成功し、二度目は、直前の起動で取得・検証済みの単位を同じ cache に残し、その単位の本体 GET は 0 件。未取得単位の先読み GET はこの件数から外す。 | I2・I3・S3。T3 RecoverClose と RecoverKill、T1 の既存 sweep 対照。 |
| AC4 | Player の保持処理は単位の Playable に限る。既存起動の経路選択、明示 key の拒否、同梱・smoke の到達判定、Editor Play の根と overlay の扱いを契約どおりに保つ。単位 session が無い場合に Player の持ち主名や記録が作られると失敗。 | I4。既存 T1 と同一 Playable の通常起動・smoke の既存入口を使う T3 対照。 |
| AC5 | A の根がある cache で B の初回 Scene が成立した後、根の書き込みが `Busy`、`RecordUnreadable` または例外なら、A の成功記録を B の成功と報告せず、起動時 `Trim` の呼び出しとその削除は 0 件。回収側だけが例外になる場合は `Written` を維持し、回収失敗を別に報告。いずれも playable の本番継続が正常に戻り、Scene と session を保持し、受付中かつ未取消なら先読みへ 1 回進む。起動失敗の cleanup と失敗通知は 0 件。 | I5・S1。T1 の故障注入。 |
| AC6 | 起動時の新規診断は固定ラベル、型付き状態、計数、安全性を確認した相対識別子で結果を示す。他 process の未調査、使用量の測定不能、根の読み取り不能、対象単位の判定不能／削除失敗を区別する。store の自由文や例外に絶対 path と持ち主を含む対照でも、新規ログの照合結果は同じ状態・理由区分を示し、これらの値を転記しない。 | I2・I5・S2。T1 のログ対照。 |

成功時点は、初回 Scene の `StartupSceneRequests.Add` で受けた同一個体の `IsAvailable` と `IsServicePublished` が真で、同じ session が `IsAccepting`、起動の token が未取消の時点とする。名前だけの `IsSceneStable`、native 登録成功、先読み成功、Title の入場成功は代用しない。根の正本は store の transaction での成功書き込みで、同じ持ち主の並行した更新は transaction の確定順に決まる。失敗した試行には永続 Selection 根を作らない。根は store 既定の活動期限内で記録が読める時の保証。記録の書き込み失敗は未保存と状態を報告する。終了時にも成功根は既存の有効期限に従って残る。A は B の成功根の `Written` まで保持根で保護される。書き込み後は、A に他の根・lease などの保護が無ければ、同じ B 起動の `Trim` から回収候補になりうる。Title 操作や InGame で後から B の問題に気付いた場合、A を取得元なしで再起動できる保証はない。

回収は最初の Scene が上の条件を満たし、今回の根を `Written` にできた後、session の lease が有効な間に試みる。要求で初回 Scene に追加単位が要れば既存の要求・予算処理で揃える。書き込みが非 `Written` の場合は、その起動の `Trim` 全体（予算のための回収と残骸の掃除）を見送り、書き込みと回収の結果を別々に記録する。残骸は、次に成功根を保存できた起動の回収か、未取得単位の要求時に store が既存の規則で行う掃除で扱う。回収が予算に届かない時や、根の保存または回収が失敗した時も、既に成立した初回 Scene は維持する。追加取得は既存の予算判定と再試行に従う。

- 分割判断: 永続の成功根と回収は起動の同じ所有者・lease 境界を通す一スライス。Scene/Content の互換性、設定の搬送、配信・端末の独立した未知は上記の所有スライスに置く。
- 判定: 各 AC を成立・不成立・判定不能で記録する。現行 head で全件成立なら GO、条件への違反を原記録で示せたら不成立（NO-GO、B へ差し戻し）。観測失敗や前提の欠落で条件を評価できないものは判定不能（判定 C 未完了）。依存する後続段も判定不能とし、観測の支援・環境を正して必要な範囲だけ取り直す。条件の意味を変える必要があれば Phase A へ戻す。C' は独立して監査する。
- 停止規則: 選択や根の意味、許可する回収対象、公開 API・依存・所有者・寿命を変更する必要が生じた場合は Phase A へ戻す。別の問いの証拠を追加取得しない。
- A3 後の例外承認・決定記録: なし。
- 未決事項: なし。旧版が回収候補に移る時点は上記の契約。凍結と §5 の実行上限の承認範囲は §0。

## 3. 責務マップ

| ファイル（base 行数 → 増分見込み） | 責務・所有者・配置とテスト境界 |
|---|---|
| `Runtime/Bootstrap/AbstractApplicationInitializer.cs`（1695 → +12〜25） | App の起動順。Playable 分岐だけで、初回の結果と検証済み単位を cache 配線へ渡す。Unity の path と main thread の判断はここで得る。既に 500 行を超えるため本体は呼び出し順に限定し、保持 policy と store I/O を移す名目の既存クラス再編は別の BOOTSTRAP 作業に属する。 |
| `Runtime/Bootstrap/PlayerUnitCacheStartup.cs`（0 → +90〜140） | Runtime 内部の起動用 adapter。持ち主を導出し、起動成功を記録し、`Written` の時だけ回収を試みる。処理段の結果を起動報告へ写す。この配線の通常の例外は説明可能な状態へ写し、起動本体の catch へ伝播させない。同じ App 起動に閉じ、永続記録の所有は store、lease は session。Unity/Editor 型や asset の API に依存しない。実際の起動判定を合成 Scene 個体と session の入力で通し、記録と回収は実 store fixture で検証。 |
| `Runtime/Bootstrap/ContentUnitStartup.cs`（472 → 0）、`Runtime/BuildContent/ContentDirectorySession.cs`（805 → 0） | 既存の索引照合・登録の lease、取得・取消・公開、保持記録、予算と回収。正常系で得た `VerifiedUnits` から根を導出し、回収には `Trim` を使用。新しい policy や transaction を分散させず、API と永続形式を再利用。 |
| `Runtime/BuildContent/Distribution/ContentCacheSnapshot.cs`（236 → +8〜15）、`ContentCacheOperationResult.cs`（40 → +3〜8）、`ContentCacheStore.Observation.cs`（166 → +3〜8）、`ContentCacheStore.Reclaim.cs`（261 → +5〜12、いずれも同じ Distribution 配下） | 観測と回収が保護要因を作る場所で internal の理由区分を付与し、回収末尾の既存観測の状態を internal の結果に渡す。既存の `Kind`、`Reason`、公開 API、保存形式と削除判断は従来の契約に従う。adapter は同じ Runtime assembly の型付き値から診断を作り、分類のために自由文を読まない。 |
| `Tests/Editor/Build/Units/PlayerUnitCacheStartupTests.cs`（0 → +190〜280） | Framework 層の App 起動 adapter と store の結果を専用 cache・試験 clock で照合。既存の単位 fixture を再利用し、fake は Scene 結果と必要な故障注入の境界に限る。 |
| `SampleGame/Tests/Editor/Build/PlayerUnitEndToEndTests.Cache.cs`（0 → +200〜310）、`tools/s45c-player-cache.ps1`（0 → +110〜190） | 既存 `PlayerUnitEndToEndTests`、`PlayerProcessRun`、Scenario、loopback HTTP を使って Player 実経路を駆動し生の観測を残す。Title 操作の Win32 入力と PID 照合は test assembly 内に置く。事前取得・事前検査は S4-5c 専用 fixture で試行ごとの想定 installed 集合を扱い、既存の空 cache 制約を他の case から外す修正は要らない。Player は配布用の通常コードで起動する。Pressure の保持側だけ fixture が HTTP の期限を設定する。ケースが肥大化する時は fixture の準備と Player の観測を独立した変更理由に従って分ける。各試行・段の終端状態は Player の観測側が記録し、driver は必須の記録と順序を照合する。B 出口の `BExitSmoke` は既存の入力・停止・予約観測の支援を組み合わせる明示 case とし、判定 C の既定ケース列から外す。 |
| `tools/s5c2-cache-lease.ps1`（38 → +3〜8） | test 専用の別 process で既存の read lease を保持・解放する。保持上限を任意引数にし、既定 300 秒は S5-c2 と同じ。Pressure では 720 秒を渡し、Player の挙動に依存せず signal または helper の期限で保持を終える。 |

パス接頭辞は Framework が `unity/Assets/OneStarMaker/Scripts`（テストは同階層の `Tests`）、SampleGame のテストは `unity/Assets/SampleGame/Tests`。asmdef edge、公開 API、serialized data の追加なし。同時進行の open PR の差分と照合した。#276 は親 program にも変更があるため、この計画の tracked 差分は独立した HANDOFF に置く。

## 4. 実装計画

1. 現行の単位起動が検証済み bootstrap を登録して取得元を接続する順を使用する。起動用の adapter は最初の Scene の個体の生存と session の受入可否を同じ main-thread 継続上で確認する。起動の cancel/close と非単位の分岐はここで抜ける。
2. Stable/Ready の log を既存の形式で出し、同じ main-thread 継続で `ISceneInstance`・起動 token・session の条件を照合する。最新の `VerifiedUnits` の contentSet・revision・index digest・登録済みの単位名を取り、`MarkLaunched` を同期で 1 回呼ぶ。現行 API に取消境界を足さず、終了開始と成功記録の離れた継続を作らない。根の一度の transaction 待ち（現行の既定上限 10 秒）と記録 I/O は main thread に載る。回収の走査や再試行はこの継続に置かない。先読みは待機する。
3. `MarkLaunched` が `Written` の時だけ今回の cache 設定の予算を `Trim` の fallback として渡し、store の記録済み予算、残骸の生存判定と削除結果を尊重する。根・選択・予算の規則は現在の store と起動入力に従い、削除は store が行う。回収の file I/O は main thread の外で行い、起動 token を渡す。main thread に戻ってまだ同じ session が受付中かつ起動 token が未取消なら既存の先読みへ進む。回収の cancel 後の未処理分は次回の通常回収に委ねる。終了・取消は既存の session と取得の停止経路に預ける。
4. 保存側の path 正規化から store 呼び出しまでと、回収 worker の呼び出しを、段別の非致命的な例外境界に置く。無効な入力や I/O 等の例外は stage と例外の型で報告する。根の段で例外なら回収は未実施、回収の段で例外なら保存済みの根を維持して回収失敗とする。取消済みでは先読みせず、通常の書き込み失敗・回収失敗と合わせて終了の既存経路へ例外を流さない。初回 Scene の load 本体などの失敗は既存の起動エラー処理に従う。worker の結果と例外は main thread に復帰して扱う。
5. 同じ起動の保存・回収の状態（見送りも含む）と `Trim` の戻り値から得た使用量・実効上限・record の書き込み状態・保護種別・管理領域・結果・件数を、その処理の終端行に関連付ける。相対キーを安全と確認できない場合は `omitted`、使用量・実効上限の null は `unknown` を明示する。`Unknown` は分類を作る側で `not-probed`（他 process の利用を未調査）、`usage-unknown`、`roots-unreadable`、`item-undetermined`、`item-delete-failed` を internal の区分として設定し、ログは対応する固定語彙で出す。回収末尾の観測が `Busy` または `Unavailable` の時は、その状態と確認済みの部分結果を記録する。部分結果に載らない保持者の不存在は推定しない。`Reason`（回収全体、`RecordReason`、`Holders[].Reason`、`Deletions[].Reason` を含む）や例外の `Message`・全文は新規ログへ転記しない。共有 `last-sweep.json` は別操作で置換されるため補助観測に使う。契約の変更と実測は harvest 先の既存文書へ反映する。

実装制約: Game → Framework、Editor 依存と新しい公開面を増やさない。asset は既存の `IAssetManagement` と `AssetOwner` の寿命に従う。SceneState を増減・並べ替えず、SceneLifecycleManager の状態を直接変更しない。Unity C# は先頭 `#nullable enable`、`record` 禁止、UnityEngine.Object は `== null` / `!= null`、ログの公開抽象は `ILogger<T>`。Unity の tests は `Task.Delay` / `Thread.Sleep` を使わず、通知・同期境界・注入時間で進める。新しい Update は要らない。追跡可能な I/O を、既存 store の transaction と検証を経ずに実装しない。

## 5. テストとレビュー計画

### 限定テスト

起点 filter は次の完全 class 名の集合（各名を正規表現で escape し、class の後ろを `\.` で区切る）。影響 member 参照を追加確認する。B の通常確認では起点と影響範囲を確定し、限定テストの実行は C で行う。B で行う Unity の build・publish・Player 実行は後述の B 出口のケースに限る。Phase C の限定 run は `tools/Harness/watch-unity-run.ps1 -Filter <集合> -WithGraphics -OutputRoot <空の出力先>`。最新 invocation の step・Unity の自然終了・XML の leaf 名と件数を照合する。

| AC | 判定必須の test（test 名は新規分の予定） |
|---|---|
| AC1 | `OneStarMaker.Tests.Editor.Build.Units.PlayerUnitCacheStartupTests.StablePlayer_RecordsRegisteredUnitsForTheSameOwner`、`FailedClosingOrCanceledScene_KeepsPriorLaunch`、`UnreadableRoot_ReportsFailureWithoutReplacingTheRecord`（後 2 件は同じ class）。`PlayerOwner_NormalizesWindowsPathWithinItsNamespace` で綴り違いと別配置を照合する。 |
| AC2 | 同 class `StartupTrim_KeepsEffectiveBudgetAndReportsProtectedCapacity` は bootstrap と初回 Scene までに登録した追加単位を保持したまま実 `Trim` を通す。`StartupTrim_KeepsUndeterminedStagingAndReportsIt` は生存判定不能な staging を専用 cache に置き、本番 adapter から実 `Trim` を通し、同一予約と実体が残り、判定不能として報告されることを照合する。既存の `OneStarMaker.Tests.BuildContent.Distribution.ContentCacheBudgetTests.RecordedBudget_OverridesTheCallValue` と `OneStarMaker.Tests.BuildContent.Distribution.ContentStagingReservationTests.LiveReservationWithoutReadableRecord_MakesUsageUnknown` も対象。 |
| AC3 | `OneStarMaker.Tests.BuildContent.Distribution.ContentCacheSweepTests.CrashCut_IsConvergedByNextSweep`、`HeldByAnotherProcess_IsReportedAndCountedThenSwept`（同じ class）。強制終了・再起動の判定は T3。 |
| AC4 | 同新規 class `NonUnitOrNonPlayable_DoesNotRunPlayerCacheMaintenance`、既存 `OneStarMaker.Tests.Bootstrap.ContentUnitStartupDecideTests`、`OneStarMaker.Tests.BuildContent.PlayerContentConfigurationTests` と `OneStarMaker.Tests.Editor.Build.Units.ContentUnitStartupInstallTests` の非 Explicit leaf。 |
| AC5 | 同新規 class `RootNotWritten_SkipsTrimAndContinuesPrefetch`（既存 A の根・予算超過・他の根や lease の無い回収候補を用意し、`Busy`／`RecordUnreadable` を注入。保持側の戻りに対して `Trim` の呼び出し 0 と候補の残存を直接検査。同じ条件で `Written` の時は実 `Trim` に進み、候補の削除を確認する）、`CacheMaintenanceException_LeavesPlayableStartupRunning`（保存と回収の両段に独立に例外注入）。後者はテスト専用の判定を書かずに Playable の本番 post-Stable 継続を通し、初回個体を維持した正常完了、session と先読み、失敗処理に渡す例外が出ないことを照合する。保存側の例外では回収呼び出し 0、回収側の例外では保存済みの根が残る。P3 の回数は adapter から `Trim` に入る境界で数え、store が lock を取得した後の通知は使わない。 |
| AC6 | 同新規 class `StartupCacheReport_UsesOnlySafeStructuredValues`。owner の path、絶対 path の入った各 `Reason`・例外、絶対または領域外を指すキーを対照として入れ、報告側にそれらの値が出ず型付きの結果が残ることを照合する。通常の `not-probed`、`usage-unknown`、`roots-unreadable`、`item-undetermined`、`item-delete-failed`、部分観測の `Busy` を区別し、`omitted` と数値の `unknown` も別に読む。 |

- 誤実装 patch: P1 は「初回 Scene の要求が正常 return しただけで成功根を置換する」を入れて `FailedClosingOrCanceledScene_KeepsPriorLaunch` が失敗する（AC1）。P2 は「記録済み予算を無視して Player の指定で Evict する」を入れ、`StartupTrim_KeepsEffectiveBudgetAndReportsProtectedCapacity` が失敗する（AC2）。P3 は「根の書き込み結果が非 `Written` でも起動時 `Trim` を呼ぶ」を入れ、`RootNotWritten_SkipsTrimAndContinuesPrefetch` の非 `Written` の対照が `Trim` の呼び出し回数で失敗する（AC5）。各 patch の filter は名指しの 1 メソッドとその引数展開に限る。判定 C が別 checkout で作る。
- offline .NET の判定必須証拠: なし。T0 は docs-audit、contract-audit、CI の変更対象選択。全回帰ゲートは流さない。変更範囲の影響確認は上記の T1 と T3 に置く。

### Phase B の最後の限定動作確認

実装と driver の準備が揃い、B の実装 head を固定した時点で、発見 C へ渡す前に Windows 実行担当が `BExitSmoke` を行う。このスライスに限る Phase B の運用確認の例外で、owner の承認記録は §0。Unity 作業の要件は [osm-unity-editor](../../.agents/skills/osm-unity-editor/SKILL.md)、実行前確認と既知の終了 stall は [Harness](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) に従う。製品相当の `StandaloneWindows64-Player`・IL2CPP・Managed Stripping High・非 development の Playable と、単位起動の専用 cache を使う。

1. 同じ B 実装 head の Playable と単位 revision が利用可能なら、build report・artifact の由来と設定を確認して再利用する。必要な場合は短い path の Harness 専用 detached worktree で、同じ head から既存の `BuildPlayable`、写しを作る `CopyUnitPlayer`、`spring-full` の A を publish する `PublishA` を各1回行える。元の同梱 content はそのまま残し、単位起動の写しだけで空にする。準備込みは `tools/s45c-player-cache.ps1` の `-Only` にこの3ケースと `BExitSmoke` を指定できる。準備済みの同じ RunId の出力を使う時は `BExitSmoke` のみを指定する。B で許可する追加の NUnit 実行は Explicit leaf `SampleGame.Tests.Editor.Build.PlayerUnitEndToEndTests.BExitSmoke` の完全修飾名による選択1件だけとする。
2. network fixture は先読みの body を 1 byte 送って止め、`stall-start` と対象 Player が保持する予約 ID・staging を記録する。同じ Player の Title の Start に自動クリックを1回送り、新しい `Start requested.` と `supply wait units=… behindPrefetch=…` が同じ先読み batch を指すことを照合する。要求は進行中の先読みに並ぶ。
3. body idle の既定 30 秒内に、同じ予約 ID と staging が生きていることを再確認し、保持 handle の Player を強制終了して終了 signal を確認する。操作と後片付けの kill は別に記録する。signal 確認後、再起動や掃除の前に、同じ `<id>.reservation.json` と `staging/<id>/` が残り、`<id>.lock` が `DeleteOnClose` で消えたことを確認する。この 30 秒は、製品の timeout より先に操作したことの確認に使う。

| B 出口の観測 | 次の扱い |
|---|---|
| 押下が要求として受理され、期限内の意図した kill 後に期待どおりの残骸を観測 | §6 に記録して発見 C に渡す。 |
| `Start ignored` | Title には届いた。B で押下前の readiness と待機を直す。 |
| 対応する Title のログがない | B で対象窓・入力・ログ採取を直す。同じ手順で到達を示せなければ A に戻して確認方法を見直す。 |
| 期限超過、予約の生存や終了 signal の証拠不足、予約ファイルと staging は残るが終了後も lock が残る | 判定不能。B で fixture と観測を切り分ける。 |
| 期限内の意図した kill は確認できたが、同じ予約ファイルか staging が残らない | 発見 C へ渡す前に A に戻し、AC3 の残骸と回収を立証する手順を見直す。 |

通常は Player 1 回の起動で2点を確認する。観測手順の問題を直した場合は、記録を残し、同じ head の有効な artifact を使い、新しい run cache で追加の観測を1回だけ行える。新たな build・publish や追加の再試行が必要になれば、累積実費と見積りを添えて次の実行枠の承認を得る。B に戻した場合は通常の最大4サイクルに数える。使用した head・build 設定・PID・入力と先読みのログ・操作前後の予約と staging・lock・期待との差を §6 に残す。各検証の所要時間の検証、再起動後の回収、容量・各 AC の正式判定は判定 C で行う。

B の作業枠は build と写し 30 分・publish 10 分・操作と採取 5 分の合計 **45 分**。中断分と再試行の実費もこの枠に含める。C の 175 分と合わせた承認上限は **220 分**。Smoke build、正式な T3 と T1、全回帰は B 出口の対象外。正式な T3 と T1 の実行範囲は以下に記す。

### Windows Player（T3、高コスト証拠）

判定 C の Windows 実行担当が実施。短い path の Harness 専用 detached worktree を GO 候補 head に固定。案の起動口は `pwsh tools/s45c-player-cache.ps1 -RunId <新しいID> -Commit <head> -XRoot <登録済みcheckout>`。driver は `Scenario.psm1` の case だけを定義する。`-DryRun`、`-Only` を備え、事前準備失敗・期限超過の後に後続を実行しない。`-RunId` は Harness と server の両方で有効な 32 文字以内の ASCII `^[A-Za-z0-9]+(-[A-Za-z0-9]+)*$` とし、Harness の予約名も拒否する。`s45c-b01` は受理し、`s45c_01` と `s45c.01` は `-DryRun` でも拒否し、実行時は build・publish 前に止める。同じ RunId を server に渡す。S4-5b と同じ `6000.6.9f1`、`StandaloneWindows64-Player`、IL2CPP/High/非 development。通常経路で Playable の exe を 1 回 build、元を残して写しの同梱 content を空にする。 `spring-full` を 2 回 publish して互いに異なる revision A/B と索引 digest を得る。各ケースを固有の cache + loopback origin で隔離する。case 内で再起動を指示した時だけ同一 cache を再利用する。通常同梱は元の写し、smoke は既存方式の別出力。

| Case | 初期状態・操作・合否の観測 |
|---|---|
| LaunchRoots | 同じ Playable path と cache で A 成功 → B bootstrap が欠ける失敗 → 取得元を止めて A を明示起動 → B の組を取得して B の明示起動に成功。初期配置は既存の取得の口を使い、A が残る cache へ B の索引・bootstrap を段階的に準備する。S4-5c fixture は B の欠けを期待値として起動できること。A を再起動する前に、B が A の根を変えなかったことを照合する。A/B は同じ contentSet。毎回 Player の実 PID・起動時刻・選択と初回 Scene/登録ログ、`MarkLaunched` 結果、終了後の根と installed を採る。B 不足試行では `InvalidConfiguration` の bootstrap 検証失敗と当該試行の欠けを結び、失敗終了を確認する。B や別 revision が登録され、または Stable の証拠があれば不成立。 |
| Pressure | 試行専用 cache に A/B、内容が特定できる回収候補と別所有者の根を準備。別 process の read lease は [S5-c2 の probe](../../tools/s5c2-cache-lease.ps1) を保持上限 720 秒で使う。実予約は Player の要求と別の identity の取得を既存の pin と `ContentAcquisition.AcquireAsync` で開始し、loopback の body 途中を停止して作る。停止を続けるのは Pressure fixture の保持側だけ。起動時回収と Title の最初の要求が失敗するまで、同じ lease と予約を保持する。大きい予算で準備し、lease と予約の ready 後に既存の予算操作で実効上限 L を設定してから Player を起動する。Player に渡す fallback は別値とし、L が効くことを立証する。要求側の組の事前判定が他 process の read lease の entry を回収可能に数えても、有効な根・実予約・残る管理データの量で L を超える構成を作る。lease／予約を解放して回収した後は、保護を継続する分と要求の追加分の合計が L 以下になることを原本で照合する。索引・manifest・receipt・marker の実際の管理量と当該要求の予約量も数える。生存不明の対照は予算測定を不成立にしうるため T1 の専用 case で観測する。起動時の回収の limit/used/holder、削除結果、lease と staging の前後を採る。起動時 `Trim` の完了行までは fixture 側で予約・staging のファイルを読み取るだけとし、store の観測 API による transaction を競合させない。初回押下の `Start requested.` の後の `kind=Request` と同じ batch の `Unit request failed` をつなぎ、`BudgetUnsatisfied` と対象の登録 0 件を確認する。押下前の `kind=Prefetch` の容量拒否は別の期待観測として保存する。拒否の直後にも保持側 process・同じ予約 ID の生存・予約量・staging を再確認する。試験側の解放 signal で lease を返し、保持用取得を caller token で取り消し、終了と予約解放を確認してから、同じ画面の再試行で登録・入場することを照合する。 |
| RecoverClose / RecoverKill | body を 1 byte 送った `stall-start` と予約 ID・staging を記録する。操作直前に同じ予約と staging の生存を確認し、既定の body idle 30 秒内に、自分の Player の保持済み handle に閉窓／強制終了を行う。強制終了の終了 signal も同じ期限内で確認し、再起動や掃除の前に同じ予約ファイルと staging の残存、lock の消失を観測する。閉窓の終了は自然終了の exit 0 を採る。期限や操作直前の生存を立証できない試行は AC3 の証拠に採用しない。正常応答へ戻して同じ cache/Player のまま再起動 → 正規の要求で登録 → 終了 → 2 度目の再起動と要求で warm 再利用。比較は起動直前、起動時 `Trim` の完了を観測してから試験側が追加の応答を許す前、取得・登録後、最後の終了後。旧 process の予約・staging の識別子を同じ起動の `Trim` の `Deleted` 行と照合する。意図した kill は PID・起動時刻、操作時刻、直前の `stall-start` と予約 ID、保持 handle の終了 signal を後片付けの kill とは別レコードにする。fixture が同じ `-RunId` で server を起動し、専用の `StateDirectory/scenario-ready.json` を準備する。二度目の起動を挟んで同じ server に `GET /.scenario/<RunId>/ready` を1回ずつ送り、両方の 200 の記録が同じ log に在ることを確認する。該当単位の本体 GET 0 件をその区間で数え、対象単位の `alreadyInstalled`、全て cache hit した batch の `deliveredBytes=0` と登録成功も照合する。 |
| 通常起動・smoke | S4-5b の LaunchPlayable / LaunchSmoke の起動口で、同梱は初回 Scene とその後60秒以上の生存、smoke は完了 receipt、両方は自然終了の exit 0 を確認する。同じ head の LaunchRoots の正例で実際に出た Player 用の根更新・起動時回収の行を、各対照の起動から終了までの完全な log で検索し、0 件を確認する。既存の Editor Play は T1 で分岐の対照を取る。 |

Pressure の保持用取得は同じ Unity batch の fixture の `Task.Run` で開始し、通知・取消・解放が test の Unity main thread の同期待ちに依存しないようにする。保持用の origin にだけ既存 internal の `IndexedContentOrigin.Http` の response 30 秒・body idle 720 秒を渡し、case 上限 600 秒以内に明示取消する。Player と RecoverClose / RecoverKill は既存の HTTP 期限を使う。予約が最初の拒否より先に消えた試行は AC2 の証拠に採用しない。例外時も自分の取得を取り消し、helper へ解放 signal を送り、保持した process の終了を確認する。期限延長で batch や Player の起動回数は増えない。

warm 再利用の観測区間は server の `requests.jsonl` と同じ server の標準エラーを保存する。append 失敗ログの原行から対象の本体 GET が確認できた場合は不成立。記録の欠落を復元できない場合は判定不能とし、前後の目印 GET だけで本体 GET 0 件を成立扱いにしない。

Title の開始は B 出口と C の各実行担当が同じ Windows desktop の当該 Player だけを対象に自動操作する。試験用に固定した窓サイズで Title と Start の位置を確認し、保持した process の PID・主窓と foreground、クリック位置のウィンドウの所有 PID を照合して Win32 入力を 1 回送る。`Start requested.` の新規行と、その後の失敗／到達を操作の成否に使う。再押下は前の `Start blocked` と lease／予約の解放確認後に行う。対象を照合できない時は入力を送らず停止する。

既存実績は [S4-5b の Windows Player 実測](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md#遊べる-windows-player-の先読みと入場待ち600069f1) と S5-c2。既存 `PlayerProcessRun.RequestClose` は PID に対応する主窓へ `WM_CLOSE` を post する。正常閉窓に Mono の `Process.CloseMainWindow` は使わない。強制終了は `PlayerUnitEndToEndTests` の既存の保持 process の `Kill` と終了待ちを、故障を入れる操作として使う。Win32 入力と強制終了の操作経路は、まず B の最後の限定動作確認で試す。判定 C では Pressure の最初の押下を同じ起動内の疎通点にし、同じ窓で新規の start 行を確認してから後続操作に進む。ルート・実行権限・観測の疎通が成立しなければ、該当 AC は判定不能とし、消費した実行時間と原記録を残して §2 の扱いに従う。人間の操作・目視を受け入れ条件にしない。

実行上限。既存の S4-5b は単位起動の準備と launch を別々の Unity batch で実行した。今回の driver は各 case の fixture 準備と起動を 1 つの `Invoke-ScenarioTests` にまとめる。case 内の Player は順番に起動・終了し、複数回の launch を 1 leaf で実行する。判定には leaf の `Passed` と、各起動・各段の終端原記録の両方を照合する。CopyUnitPlayer はファイルの写しだけなので batch を起動せず、BuildPlayable の上限に含める。

| 判定 C の集合 | Unity batch | Player 起動 | 上限（分） | 直近の参照実績と上限の範囲 |
|---|---:|---:|---:|---|
| BuildPlayable と単位用の写し | 1 | 0 | 30 | S4-5b は build 出力を得た。c26c の Unity 終了は個別受容。コンパイル・build・写し・今回の自然終了確認を含む。 |
| BuildSmoke | 1 | 0 | 25 | S4-5b と同じ入口。今回の batch の終端まで含む。 |
| Publish A / B | 2 | 0 | 20 | c26c の Publish は 1 batch で自然終了。今回は各 10 分を見込む。 |
| LaunchRoots | 1 | 4 | 12 | A・B 切替えと失敗の一系列は未計時。cache 準備、4 回の起動・終了と証拠確認を含む。 |
| Pressure と Title 入力の疎通 | 1 | 1 | 10 | S4-5b の停止応答では最初の押下から失敗まで 33.21 秒。今回の容量拒否は別経路。lease と予約の準備・解放、2 回の押下、終了を含む。 |
| RecoverClose | 1 | 3 | 12 | S4-5b の閉窓要求から exit 0 は 1.08 秒。今回追加する 2 回の再起動、回収の観測と再取得を含む。 |
| RecoverKill | 1 | 3 | 12 | 強制終了からの 2 回の再起動は未計時。残骸の前後と同じ単位の再取得を含む。 |
| LaunchPlayable（同梱） | 1 | 1 | 5 | S4-5b の初回 Scene 後 60 秒以上の生存を同じように照合し、自然終了まで取る。 |
| LaunchSmoke | 1 | 1 | 4 | S4-5b の Player 自然終了は 3.62 秒。Unity batch 立ち上げ・receipt 照合・終端を含む。 |
| **T3 1 巡** | **10** | **13** | **130** | 起動・疎通・回復の 6 case は 55 分。成功分と失敗・中断分を同じ巡に計上する。 |

S4-5b（c26c）の秒数は Player 内の区間で、今回の batch 全体の計時は未取得。T1 は限定集合 1 回 15 分、patch は 3 件各 10 分。判定 C の承認上限は 175 分で、B 出口の 45 分と合わせて 220 分。起動前には直近 5 回までの同条件の実行記録と比較し、計画または実測の長い方で一巡を見積もる。承認上限を超える見込みなら着手前に更新を得る。60 分以上の T3 は owner が §0 で承認した一巡を対象とする。S4-5b の c26c の build 終了 stall は当該 run 限定の判断。今回の build は保持 process handle の signal と自然終了を確認する。直前に `Win32_Process` を確認し、他の Unity・Player・build、順番待ちや重い process と重ねず、終了を確認して枠を解放する。詳細は [Harness の scenario](../../tools/Harness/README.md#実機の検証の-scenario) と [既知の Unity 終了 stall](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則)。

### 判定 C で確認する範囲

| 項目 | 判定 C の確認場所と残す証拠 |
|---|---|
| 各検証の上限時間 | 上の表の全 case、T1 と各 patch を対象に、起動から終端確認までの経過と stage の時刻を記録する。上限到達時は最後の到達段と未観測項目を残す。計画時間内に証拠が取れないときは、製品の違反を示す原記録がある場合を除いて該当箇所を判定不能とする。 |
| 強制終了と Title 入力の正式証拠 | B 出口で軽く確認した2点も、GO 候補 head の RecoverKill と Pressure の正式試行に含める。RecoverKill は停止前の予約 ID と同じ残骸の実在から再起動後の回収まで、Pressure は PID・押下と新規 `Start requested.` を起点に要求の結果まで照合する。 |
| 製品と同じ IL2CPP ビルドでの判定 | GO 候補 head の製品構成で build report の実設定と実行した exe/build の同一性を照合し、§5 の正式な T3 を実施する。単位起動の試行では計画どおり同梱 content を空にした写しを使う。 |

### 段ごとの判定

各起動・操作・回収の段に、対象起動と PID、開始・観測・終了時刻、前提、到達・期限切れ・先行終了・前提不一致の終端と生の証拠を残す。途中終了した case の、観測できなかった段を成功扱いにしない。判定不能の段に依存する後続判定も判定不能とする。ただし独立に確認した不変条件の違反は不成立として記録する。

| 観測 | 成立 | 不成立 | 判定不能 |
|---|---|---|---|
| B 不足時の起動（AC1） | B の bootstrap 不足と一致する検証段で終了し、A の根が同一。 | A の根が変わる、B が登録・到達する、別 revision に切り替わる。 | 別の原因で起動失敗、欠け・終了の記録が不足、観測の期限超過。 |
| 成功根（AC1） | 対象起動の `Written` と、実際の根の revision・digest・単位が一致。 | `Written` の内容と根の不一致、対象外の単位や起動の根の更新。 | 書き込み状態や実物を観測できない、環境要因で `Busy`。 |
| Pressure の起動時回収（AC2） | `Trim` 完了時の used・limit・holder と削除結果が、事前に積算した管理量・予約量・実効上限・保持主体と一致し、削除が回収可能な entry に限られる。 | 前提を観測した上で used・limit・holder または対象に不一致がある、保持対象を削除した。 | 終端が欠ける、`usage-unknown`、または保持対象の観測に `Busy` があり、独立した反証もない。 |
| Title の押下と Pressure（AC2） | `Start requested.` に続く同一要求 batch が容量不足で終わり、同じ予約が生存し、解放後の再押下で登録。 | 要求と保護を観測できているのに期待と異なる容量判定、登録または破壊。 | `Start requested.` が無い、`Start ignored` のみ、要求の終端や実予約の生存が未確認。 |
| 閉窓と回収、warm 再起動（AC3） | 生きた予約に対応する Player への `WM_CLOSE` 送信と自然終了 exit 0 を確認。旧残骸は終了時に消えているか、次回起動の `Trim` で消え、再取得・登録と warm 再利用の証拠が揃う。 | 有効な送信と前提を確認した上で、自然終了が exit 0 以外、製品側の終了条件の違反、旧残骸の回収漏れ、warm 時の本体再 GET などの反証がある。 | 送信・自然終了・回収を観測できない、後片付けの kill の記録しかない、または HTTP/Player の観測が欠ける。 |
| 強制終了と回収、warm 再起動（AC3） | 期限内の意図した kill 後に同じ予約ファイルと staging の残存および lock の消失を確認でき、再起動の `Trim` で消え、再取得・登録の後に上記の二重の証拠で warm 再利用を確認。 | 回収完了後にも旧残骸が残る、生きた予約が消える、取得・検証済みの対象単位の本体を取り直すなどの反証がある。 | kill の種別・終了を確認できない、終了直後に同じ残骸が確認できない、回収行や HTTP/Player の観測が欠ける。 |
| 同梱・smoke の対照（AC4） | 所定の到達・生存／receipt・自然終了と LaunchRoots の正例が揃い、完全な log で新規行が 0 件。 | 条件外で起動時回収・根更新が発生、または製品が要求された経路で失敗したことを観測。 | 対象 log、正例、所定の到達または終了を観測しきれない。 |

### 判定と引渡し

- 期待は A/B の input と索引、起動・終了・server 操作、事前に計量した bytes、fixture の所有と lease の一覧から導出する。製品の出力だけから選択、候補、合否を逆算しない。原本は Runtime/Unity/server の log、時系列、決定に使った index/receipt、cache の状態・サイズ・digest、根と削除の記録、限定 test の XML と step。
- 判定 C の照合 script: なし。driver は取得と構造上の前提検査だけ行う。判定 C は AC ごとに原本と上記の期待を照合し、C' は所見を含まない固定入力で別に判定する。
- 判定・C' に必要な非秘密ファイルを manifest で固定し、同一 PC の Artifact Storage で stage し、案内を private の引継ぎ先へ渡して別 session で fetch・内容を確認する。実値、ローカル path、証拠の全体を tracked 文書や PR に入れない。C' の独立実装レビューと証拠監査は Phase A に未参加の担当を予約する。
- 機械検査: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`。製品の code に着手するのは凍結後。
- A0/A1 主担当: Codex（GPT-6 系、OpenAI）。

### 5.1 A2 の独立レビューと A3 の採否

A2 は互いの所見を渡さず、新規 Codex session 3 件（GPT-6 系、OpenAI）で実施。同じ系列の共通の盲点はありうる。主担当は A0/A1 と同じ Codex。レビューは静的確認。アーキテクチャの同担当は統合差分を再確認し、初回の阻害 4 件の解消を確認した。再確認で受けた T1 の証拠不足は下表に反映した。

| 観点・入力 | 所見 | A3 の採否 |
|---|---|---|
| 目的。原文 SHA-256 `4db2b965f62a68f67a47f9e1caca6bc2469e1047f089cc3147bcbe33564f7ff8` | 旧版を残す事は旧版を指定して再起動できて初めて利用者の役に立つ。手動の確定・修復・別版への自動切替えは不要。容量の不足がどこで起きたかを知りたい。 | 採用。AC1 に取得元を止めた A の明示再起動を加え、容量の診断を処理段と実効上限で明記した。既存入力と自動回収は維持。目的・利用者欄の文言は同一。 |
| アーキテクチャ。base `c5bed5600d58bd177303e154fa95c8738988e0f1`、固定 A1 SHA-256 `356dde07ce372ddc74bedf5a7c84d5a53693546c27599e93fbc98efc721f4f48` | 有効な根があっても `Trim` は確定破損を隔離しうる。 | 採用。I2 を正常な保護対象、使用中、生存不明と既存の確定破損の隔離に合わせた。store の削除 policy 変更を要しない。 |
| 同上 | 既存 E2E の空 cache 前提と手動 Start、通常の後始末 kill では失敗・再起動の条件を識別できない。 | 採用。専用 fixture と PID 照合付きの Title 操作を検証支援に含め、閉窓と強制終了の操作と証拠を分けた。 |
| 同上 | 同一 identity の取得に合流すれば容量拒否にならず、予算の大小関係だけでは試験結果を決められない。 | 採用。別 identity の実予約と fixture の実効予算 L、解放前後の不等式を AC2 の証拠手順に入れた。 |
| 同上 | `last-sweep.json` は並行操作で上書きされる。根の更新は個体を照合できる継続に置く必要がある。 | 採用。実行した `Trim` の戻り値に結ぶ起動側の記録を一次証拠にした。root の同期確定と回収の worker を分け、P1 に同名別個体の対照を含める。 |
| アーキテクチャ再確認。統合案 copy SHA-256 `3b5840c4c1e5d211ddea24181874d19380ff94f8d300f15c538540eee0d2eed0` | 既存 T1 は staging census の測定不能を示すが、起動時の回収を通る残存と診断を示さない。 | 採用。AC2 に本番 adapter と実 `Trim` を使った T1 の対照を追加した。 |
| 高リスク代替構成。A0 と同じ固定 base を提示、A1 は未提示 | Scene 個体、lease、成功書き込みの境界を分け、Selection は作らない案。保持不能と容量拒否を診断する。 | 採用。AC1・AC2 と寿命に反映。要求側レポートの容量の詳細は、外部レビュー第1巡で範囲を明記した。 |
| 同上 | Player が未準備の bootstrap を自分で初回取得する案。閉窓と kill を同じ回復系列に連ねる案。 | 不採用。既存の明示起動は検証済み bootstrap の事前配置を契約として持つ。両方を個別の新規 cache で観測し、それぞれ終了後に同じ cache で 2 回再起動する方が、終了方式ごとの回収と冪等性を判定できる。 |

### 5.2 外部計画レビュー第1巡の採否

[外部レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#pullrequestreview-6554074970) の対象 head は `787a8343a582e1a010239dac0e948796aedd2bd7`。Claude Code による静的レビュー。主担当が以下を revision 2 に反映した。

| # | 採否と根拠 |
|---|---|
| [1](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093306230) | 採用。既存レポートには保持主体が伝播せず、byte 数も経路による。起動時 `Trim` の診断と要求側の `BudgetUnsatisfied`・再試行を S2 / AC2 で分けた。供給全体への詳細項目の追加は §10 U11 (n) の観測の入力とする。 |
| [2](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093306235) | 採用。起動本体の catch が Scene と session を片付けるため、後続の cache 保持処理の例外境界を分けた。AC5 の本番継続に保存側・回収側で例外を注入する。 |
| [3](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093306240) | 採用。今回の成功根が `Written` の時だけ起動時 `Trim` に進む。旧根は読めても今回の根が書けない対照を AC5 に追加した。 |
| [4](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093306246) | 採用。新規診断は自由文を転記せず、既知の型と安全な相対キーを使う。AC6 で各 `Reason` と例外文、領域外のキーを対照にする。 |
| [5](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093306251) | 採用。大小文字を区別しない Windows 配置の持ち主判定を Editor の正規化と揃えた。Player 専用の名前空間は保持する。 |
| [6](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093306252) | 採用。起動 case は準備込みで各 1 batch、T3 の計 10 batch・13 起動と各上限を表にした。既知の Player 内区間と batch 全体の未計時を分けて記載した。 |
| [7](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093306256) | 採用。取得済み単位の本体 GET に限定し、初回の追加登録の保護を T1 に割り当て、責務マップの path を直した。 |
| [8](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093306260) | 明記。B の成功根の書き込み後で、他の保護がない A は同じ起動の回収候補になる。親 program の成功境界の範囲を §2 に記載し、凍結時の確認に含める。 |

目的・利用者の原文は第1版と同じ。アーキテクチャ担当は、失敗時の境界と観測が変わる #1〜#5・#8、実行計画と証拠の割当てを明記した #6〜#7 を含む差分を独立に再確認し、新規の阻害は見つからなかった。固定 base は §0、旧版はレビュー対象 head、新版は §0〜§5 の固定 copy（SHA-256 `e7ce1b091aeb18eb5e6b6ca000bdceb900adbc02a318335eee649690d508f855`）。

### 5.3 外部計画レビュー第2巡の採否

[再レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#pullrequestreview-6554151795) の対象 head は `ba33930105271b3f131d2d25ded90410b5142531`。Claude Code の静的レビューで第1巡の8件の解消が確認された。新しい指摘は以下を revision 3 に反映した。

| # | 採否と根拠 |
|---|---|
| [1](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093371189) | 採用。保持用の HTTP 無通信期限と read lease の保持上限を Pressure の case 上限より長くし、最初の要求の拒否直後まで同じ予約が生きていたことを証拠にする。解除後の再試行と区別するため、取得の取消と予約解放を先に確認する。 |
| [2](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093371198) | 採用。P3 を追加し、非 `Written` でも `Trim` を呼ぶ誤実装で AC5 の呼び出し回数が不一致になることを確認する。同じ fixture の `Written` では実回収が成立する。判定 C の上限案に 10 分を加えた。 |
| [3](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093371208) | 採用。§0 の harvest 先に親 program §10 U11 (n) への追記を明記した。 |
| 残骸の掃除 | §2 に、非 `Written` では起動時掃除も見送り、次の成功書き込みか未取得単位の要求時に既存の掃除を使うことを明記した。 |

期限の小さなスパイクでは、base の `ContentArtifactSource.cs` を .NET 上で動かし、1 byte の後の読みを止める fake HTTP と注入したタイマーで対照を取った。既定の無通信タイマーは 30 秒で設定され、発火させると取得が失敗した。保持用では 720 秒で設定され、case 上限の 600 秒時点を模した入力で、呼び手の取消により終了した。ネットワーク・実時間待ち・Unity は使わなかった。予約の生存と解放の実測は §5 の Pressure が行う。

製品の保持・回収境界と目的・利用者は前版の同じ条件を維持した。第2巡の変更は検証 fixture、検証の負対照、後続への引渡しに限るため、追加の文書レビューに代えて上記のスパイクと検証条件の照合を行った。現在の `develop`（`9f25bcfa`）との差分も確認した。SourceAssets と別 program の変更で、今回の対象コード・Harness と重ならないため固定 base は維持する。

### 5.4 外部計画レビュー第3巡の採否

[再レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#pullrequestreview-6554235736) の対象 head は `249d27a9d7202f14e8ae893a4fea403292a88d0a`。Claude Code の静的確認で第2巡の3件と補足が反映済みと確認された。新規6件は次のとおり revision 4 に反映した。

| # | 採否と根拠 |
|---|---|
| [1](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093441304) | 採用。stage の原記録を基に成立・不成立・判定不能と処置を分け、前提不足の後続段と既存 leaf の `Passed` の扱いを明記した。 |
| [2](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093441309) | 採用。押下後の Request と同じ batch の失敗を使い、先読みは独立して記録。回収完了行までは fixture から観測の transaction を取らない。 |
| [3](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093441313) | 採用。既存 store の分類元に internal の理由区分と観測状態を持たせ、計測不能と未調査、部分結果を安全な語彙で区別する。公開 API と store の動作を変えず、T1 で型付き診断を照合する。 |
| [4](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093441318) | 採用。warm 再利用は前後の server の目印と Player の終端・登録を照合する。意図した kill は入力と終了を別レコードにした。 |
| [5](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093441326) | 採用。通常・smoke 対照は既定の到達と自然終了、同じ head の正例、完全な log を合わせて確認する。 |
| [6](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093441330) | 採用。保持用取得は worker で開始し、待機中の main thread に終了を依存させない。 |
| AC5 補足と実機の未確認事項 | AC5/P3 の計数点を adapter の呼び出し境界に明記。ユーザー指定の4点は §5 にまとめ、実装完了後の Phase C の記録まで §6 から引き継ぐ。 |

合成の観測列8件で、`Passed` だけの場合、先読みだけの失敗、別 batch の失敗、予約消失、HTTP の目印欠落、観測の成立、直接の反証を判定表の期待に照らした。実機初回確認4点は未実施。目的・利用者の原文は同じで、A2 アーキテクチャ担当は internal の診断の伝播と証拠の差分を独立に確認した。そこで見つかった server の目印 GET の前提と append 失敗の扱いを §5 に追記した。

### 5.5 Phase B 出口の確認時期の指定

owner の追加指示を revision 5 に反映した。Title 自動クリックと強制終了直後の残骸は、Phase C の前に B 実装 head の Playable で軽く確認する。製品相当の IL2CPP はその実行条件に置き、時間上限の検証と正式な判定は Phase C に残す。この変更は動作確認の時期と限定経路の指定で、各 AC の条件と証拠の読み方は維持する。

### 5.6 外部計画レビュー第4巡の採否

[PR #388 の review 6554364572](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#pullrequestreview-6554364572) の5件を revision 6 に採用した。

| 指摘 | 採用内容 |
|---|---|
| [B 出口の許可範囲](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093542547) | 1 スライスの例外として準備3ケースと Explicit leaf 1件を固定。B 45 分、C 175 分、合計 220 分。 |
| [先読みと操作時の生存](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093542557) | 現行 `ContentUnitSupply` は Title の要求を先読みに並べる。B で同じ先読み batch と予約を照合し、C の RecoverClose / RecoverKill にも操作直前の生存と既定の body idle の前提を明記。 |
| [残骸の期待値と分岐](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093542563) | 予約と staging の残存、lock の消失を固定。観測手順を直した場合の再試行を制限し、有効な kill 後に残骸が得られなければ A に戻る。 |
| [Pressure と閉窓の判定](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093542571) | 起動時 `Trim` と自然終了・閉窓後の回収の成立、不成立、判定不能を個別に定義。 |
| [RunId の事前検査](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/388#discussion_r5093542580) | Harness と server の共通形式と予約名を整理し、`-DryRun` および build・publish の前に検査。 |

## 6. Phase B 実装結果・動作確認

- 差し戻し第2巡（gpt-6.1-terra）: T1 の回収対象 u2 と Pressure の B の lease・回収対象を投機取得し、Demand の根による保護と分離した。T1 正例と非 Written 対照は同条件とし、同一 owner の別 contentSet の根の維持も既存 leaf で照合する。製品コードは変更しない。Unity・Player・T1 再実行は未実施。修正後の成立は後続の限定 T1 と Pressure で確認する。

- Pressure fixture の B 適応: B の `Season_Spring` を取得済みの回収候補、B の `InGameScene` を read lease の対象とし、別 identity の合成 payload を専用 loopback root から 1 byte で停止する。上限は A の全未取得単位と保護済みデータ・索引の管理量を含め、予約単独でも上限を超えることを検査する。同一 Request batch の容量拒否と登録 0、保持前後の reservation・cache・使用量を記録する。製品コードと A/B publish は変更しない。
- 検証: contract-audit エラー 0、docs-audit エラー 0（既存警告 7）。Unity batch、BExitSmoke、T1/T3、ゲーム操作は未実施。Pressure の実行と合成配信・解除後の成立は未確認。

- 担当: Codex（GPT-6 系、OpenAI）。開始時に Draft PR #388 の branch、凍結 SHA `5cae3dc986f25efc8b5035ee2d75852fa527fd85`、§0 の base、owner 承認、A3 revision 6 と次担当 B を照合した。
- 実装: Windows の単位 Playable で初回 Scene の同一個体・受入中 session・取消を確認し、最新の登録単位で成功根を同期保存する。`Written` の時だけ store の `Trim` を worker で行い、main thread に戻って結果を記録し、受付中なら先読みへ進む。保持理由と末尾の観測状態を internal の型付き値で渡す。T1 fixture、`s45c-player-cache.ps1` と T3 の Explicit case を追加した。
- 検査: 契約監査と文書監査はエラー 0。Unity の C# コンパイルを BuildPlayable の実行で確認した。driver の dry-run で B の4ケースの順序を確認し、`s45c_01`、`s45c.01`、`CON` の拒否も確認した。CI の選択では基点と同じ Harness reviewed inputs の mismatch を確認した。C の限定集合の直接影響に `OneStarMaker.Tests.BuildContent.Distribution.ContentCacheOperationTests` と `SampleGame.Tests.Editor.Build.CacheWindowTests` を加える。
- Playable の由来: run `s45c-b03`。製品 build と実行 checkout の SHA は `40e256abf930470856e57d8f1db7b578ee204926`。Unity 6000.6.9f1、`StandaloneWindows64-Player`、IL2CPP、Managed Stripping High、非 development を build record と写しの exe・GameAssembly の hash で確認した。BuildPlayable と PublishA の Unity は自然終了。先行 run `s45c-b02` は既定の Editor 探索先の drive が無く起動前に停止したため、実行時は同じ版の Hub インストールを明示した。
- 再試行の差分: 既存の `ContentUnitSupply` は先読みの開始行を出さず、単位ごとに1回の先読みを直列に進める。B 適応として、試験側を対象単位の `Speculative` 予約と新しい `behindPrefetch` の照合へ修正した。再試行は同じ build SHA の checkout に試験2ファイルだけを一時適用し、同じ exe・GameAssembly と PublishA、新規 cache を使った。§0 の head はその試験差分を含む。製品ソースと build 入力の差分は無い。

| BExitSmoke | Title の入力と先読み待ち | 取得時の予約と終了直後 |
|---|---|---|
| 試行1、PID 16612 | Title の `stable=True` と `Trim status=Completed` を記録。試験が先読み開始行を必須と誤認して、クリック前に停止。 | 03:13:49.514 UTC の `stall-start` で 1 byte。予約 `813b5f482f3642a4b273dd19090db0ec` の record・staging・lock の実在と `Live` を確認。後片付けの kill を記録した。 |
| 試行2、PID 16800 | Title の `stable=True` と `Trim status=Completed` を記録。1280×720 の対象前面窓を確認した後、座標変換とクリック地点の PID 照合を組にした検査が失敗した。失敗行は `The Start location belongs to another window.`。どちらの検査が失敗したかの個別記録は無く、入力を送らず停止した。 | 03:17:24.232 UTC の `stall-start` で 1 byte。予約 `daf2f6bfd8a14e048c77de01061af87e` の record・staging・lock の実在と `Speculative`・`Live` を確認。後片付けの kill を記録した。 |

- 期待との差: 両試行とも、押下に対応する `Start requested.` と `behindPrefetch` は未観測。意図した kill は未実施で、その終了 signal と直後の同一 record・staging の残存および lock 消失は未観測。後片付けの kill を代用しない。両 NUnit run は対象 leaf 1 件で停止し、Unity の実終了コードは 2。再起動後の回収、各検証の上限の適否、T1・正式 T3・全 AC の判定は未実施。
- 実費: 本 run の BuildPlayable 開始から再試行終端まで 24分19秒。起動前の失敗を含む B 出口の経過は約26分。BuildPlayable と写しは約17分28秒、PublishA は約2分14秒、BExitSmoke の2試行は合計約2分7秒。追加の build・publish は行っていない。
- 原記録: Harness run `s45c-b03` の scenario record、BuildPlayable と BExitSmoke 2試行の XML・step・Unity log、PublishA log、Player log、server の `requests.jsonl`、予約と staging と後片付け操作の各記録。起動前の失敗記録と再試行で当てた観測専用 patch も同じ証拠セットに含む。Artifact Storage のローカル固定と送信側の hash 指定による読み戻しを確認した。受け手の取得案内は既存の私有引継ぎ先の `s4-5c/phase-b-exit.json`。受け手の確認は次のセッションで行う。

### owner 指示による Phase B の継続

- クリック地点の特定は画面キャプチャを使う試験側の修正で扱えるため、owner の指示で Phase A への差し戻しを取り消した。受け入れ条件と製品ビルド入力は維持する。
- .NET の Win32 呼び出しで対象 Player の前面窓を物理ピクセル座標のまま撮る。Title の上下に並んだ2つのボタンを画像から照合して上側の位置を決め、画面座標へ変換する。同じ窓の位置と座標の所有 PID を入力直前に再確認する。画像と hit-test の記録を試行の原記録に加える。
- 既存の Unity 参照と C# コンパイラで Editor テスト assembly のコンパイルを確認した。1280×750 と 1920×1100 の合成画像で上側のボタンを特定し、ボタンなし・1つのみ・複数候補を拒否することを確認した。
- owner の承認「追加1回を承認する」に基づき、追加枠5分で `s45c-b03` の BExitSmoke を1回実行した。既存 Player の exe と GameAssembly の hash、および PublishA の索引 digest を事前に再照合した。製品 build と実行 checkout は同じ `40e256abf930470856e57d8f1db7b578ee204926`。再ビルドと PublishA の再実行は行わず、試験の観測差分だけを一時適用した。実施試行は下記。

### 画面キャプチャ版 BExitSmoke の観測

- 2026-12-30、run `s45c-b03`、試行3、PID 24848。画面キャプチャ上の Start は画面座標 (960, 657)。前面窓と地点の所有 PID が共に 24848 であることを確認して 03:39:53.596 UTC に1クリックを送り、03:39:53.670 UTC の新規 `Start requested.` を確認した。続く `supply wait units=InGameScene behindPrefetch=InGameScene` を、同じ実行で止めた `InGameScene` の投機取得に照合した。
- 03:39:51.649 UTC に body 1 byte で停止。03:39:54.724 UTC に同じ予約 `4d0f5ddf08624e7b8ffd43586ef69f0a` の record・staging・lock の実在と `Live` を再確認し、03:39:54.731 UTC に保持した PID を意図して強制終了した。停止から約3.19秒の 03:39:54.834 UTC に終了 signal を確認し、同じ予約ファイルの hash と staging の残存、lock の消失を直後に確認した。
- 期待との差は試行3の2点では無し。NUnit XML は指定 Explicit leaf 1件が `Passed`。Unity と HTTP helper は自然終了 exit 0、checkout の復元も確認した。追加実行のケース区間は約71.4秒。再起動後の回収、各検証の上限の適否、全 AC の正式判定は判定 C に残す。
- 原記録は Artifact Storage のローカル固定済み。取得案内は私有引継ぎ先の `s4-5c/phase-b-exit-screen.json`。スクリーンショット、入力、HTTP 停止、kill と終了 signal、予約の前後、製品 build の由来、観測差分、XML と Unity log を含む。送信側の hash 指定による読み戻しを確認した。受け手は §0 の手順で取得・照合する。

## 7. Phase C

未実施

## 8. Phase C'

- 独立レビュー: 未実施
- 証拠の監査: 未実施

## 9. Phase D

未到達。
