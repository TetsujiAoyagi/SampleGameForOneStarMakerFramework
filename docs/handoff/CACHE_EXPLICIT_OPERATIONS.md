# S5-c2 — Editor の content cache の観測と明示操作

## 0. メタデータ

- type: `slice`
- status: `D`（判定 C・証拠再監査・全回帰ゲート通過。保存と引渡し確認へ）
- task: `s5-c2`、tracked HANDOFF
- branch: `codex/s5-c2-cache-operations`
- implementation base commit: `18cc6e61f7605396b421d89926e206c9dbe8f3e0`
- implementation head commit: `70c315cf9d65ca873b6649ea5be2b43a501e13c4`
- develop 取り込み前の revision 3 実装 base / head は `30d5984b4049654313d1a292d3381a183ff7b422` / `8ec814f54ea47c310557a13a90367f42e9dd7c6d`。凍結 snapshot の対象版と取り込み前の証拠はこの組を保持する。
- revision 3 の A3 凍結記録: owner（root）が 2026-12-28 のチャットで、第2巡のコメントを確認・反映した後に凍結するよう指示した。外部計画レビュー第2巡は前巡の阻害解消・新規阻害 0 件。非阻害 2 件を反映した計画 commit `d7ba3fe956b0ec92d83e7beb47e40dc7190e9645` の §1〜§5（§5.1 のレビュー記録を除く）を revision 3 として凍結した。
- revision 2 の A3 凍結記録: owner（root）が 2026-12-28 にチャットで凍結を指示した。外部計画レビュー 2 巡目の結論は阻害 0 件。非阻害 2 件を反映した計画 `4e8a455a0607e5b2bedacda343f2eac62af80d6f` の §1〜§5 を revision 2 として凍結する。
- risk: `high`（共有 cache の lock・lease と明示的な削除、既存の Runtime 公開入口）
- owner: root
- created: 2026-12-28
- expires: 2027-02-28 または置換 revision
- harvest to: [Architecture 13](../../unity/Assets/Docs/Architecture/13-resource-system.md)、[Architecture 35](../../unity/Assets/Docs/Architecture/35-declared-play-path.md)、[S5 program](EDITOR_WORKFLOW_PROGRAM.md) §5・§8、README「試す」
- revision 2 の Phase A snapshot の取得案内・状態: 元 PC の `phase-a-r2.json` と未昇格 package はこの PC から未取得。凍結 commit `d24a3cbc20c9f4f4c58c300603e987d20d133d52` の §1〜§5（§5.1 のレビュー記録を除く）を、§0 が名指しする計画 commit と照合した。同一内容の契約の写しを Phase B result に同梱した。
- revision 2 の Phase B result: `phase-b-review-r1.json` で受取側が別プロセスから取得し、payload 全17点と T0・限定 T1・Smoke の生成元13点を照合した。ローカル固定済み（未昇格）。初回の原本は `phase-b-result.json` で取得できる。
- Phase C の記録: 固定レビュー入力は `phase-c-review-input-r1.json`。所見と初回の差し戻し決定は `phase-c-findings-r1.json`、Phase A への差し戻しは `phase-a-return-r1.json`。同じ PC の S5-c2 取得案内でローカル固定・読み戻し済み（未昇格）。
- Phase A 受取照合: 4 件の案内を別 PowerShell プロセスで取得し、期待 package SHA-256、固定 base/head、発見 C と独立 C′ の原本・差し戻し判断、固定レビュー入力の manifest 記載 23 点、Phase B の manifest 記載 16 点（manifest 本体を含めて 17 点）を確認した。Phase B と C の製品差分は Git と一致。Phase B 差分には当時の HANDOFF が加わり、C では契約の写しと事実記録を別に収録する。凍結契約は両 bundle および §0 が指す凍結・計画 commit と同じ内容。T1 XML 881 Passed、失敗・スキップ・Inconclusive 0、Smoke の `Written` と 1,048,576 bytes の保存、双方の原本コピーが一致した。
- revision 3 の Phase A snapshot: `phase-a-r3.json` でローカル固定済み（未昇格）。凍結対象の計画 commit の §1〜§5 を別 PowerShell プロセスで取得し、契約と manifest の SHA-256 を照合した。同一 PC・同一 Windows ユーザーの Phase B、Phase C、独立レビュー・証拠監査の担当に渡す。受取側は開始時に別プロセスで取得・照合する。
- develop 取り込み後の Phase B result: 既存の S5-c2 取得案内の `phase-b-r3-develop-18cc6e61.json`。統合後の実装差分と T0・限定 T1 の原本をローカル固定し、送信側が別プロセスで全15点を読戻し照合済み（未昇格）。次の担当は別 session で取得する。
- develop 取り込み前の revision 3 Phase B result: 既存の S5-c2 取得案内の `phase-b-r3.json`。固定実装の完全な製品差分、T0・限定 T1 のコマンド、結果、XML・ログ・終了記録をローカル固定し、送信側が別プロセスで読戻し照合済み（未昇格）。動作確認担当と、後続のレビュー用固定入力を作る担当に渡す。次の担当は別 session で取得する。
- 判定 C と C′ 証拠監査の固定入力は `phase-a-r3.json`、`phase-b-r3-b5a4e0aa.json`、`phase-c-e1-b5a4e0aa-originals.json`、`phase-c-test-raw-r3-b5a4e0aa.json`。所見を除いた案内を監査担当へ渡す。
- develop 取り込み後の Smoke 原本: S5-c2 取得案内の `smoke-r3-develop-18cc6e61.json`。ローカル固定済み（未昇格）。発見 C・C′ 独立実装レビューへ引き渡し、受取側で取得・閲覧する。
- revision 3 統合後レビューの所見原本: `phase-c-findings-r3-integrated.json`。別々に確定した発見 C と C′ 独立実装レビューをローカル固定済み（未昇格）。Phase B と Phase D 向け。
- revision 3 の差し戻し修正結果: `phase-b-r3-f268597b.json`。固定全差分、修正差分、T0・限定 T1 の原本をローカル固定済み（未昇格）。
- 差し戻し修正後の Smoke 原本: `smoke-r3-f268597b.json`。ローカル固定済み（未昇格）。
- revision 3 修正差分の所見原本: `phase-c-findings-r3-f268597b.json`。別々に確定した発見 C と C′ の所見をローカル固定済み（未昇格）。
- 初回 E1 試行の原本は `phase-c-e1-f268597b-originals.json`、所見と全原本 inventory は `phase-c-e1-f268597b-findings.json`。ローカル固定済み（未昇格）。
- E1 検証経路修正後の Phase B 証拠は `phase-b-r3-2ba96be4.json`。完全差分、修正差分、T0・限定 T1 をローカル固定済み（未昇格）。
- E1 検証経路修正後の Smoke 原本は `smoke-r3-2ba96be4.json`。ローカル固定済み（未昇格）。
- E1 検証経路の修正差分に対する所見は `phase-c-findings-r3-2ba96be4.json`。別々に確定した原本をローカル固定済み（未昇格）。
- 2 回目の E1 は `phase-c-e1-2ba96be4-originals.json` に原本、`phase-c-e1-2ba96be4-findings.json` に所見と全原本 inventory をローカル固定済み（未昇格）。
- E1 時刻照合修正の固定全差分、差分確認、T0 と offline 原本は `phase-b-r3-b5a4e0aa.json`。ローカル固定済み（未昇格）。
- 時刻照合修正に対する発見 C と独立実装レビューの別々の記録は `phase-c-findings-r3-b5a4e0aa.json`。ローカル固定済み（未昇格）。
- 固定 `b5a4e0aa` の実 Editor E1 原本は `phase-c-e1-b5a4e0aa-originals.json`。ローカル固定済み（未昇格）。
- 判定 C の限定 run と負の対照の原本は `phase-c-test-raw-r3-b5a4e0aa.json`。ローカル固定済み（未昇格）。
- M6 の再取得原本は `phase-c-m6-retry-b5a4e0aa.json`。初回の反証は経緯として元の bundle に残し、判定と監査は同じ実装 head の再取得原本を使う。独立監査と再監査の所見は `phase-c-prime-r3-b5a4e0aa.json`。いずれもローカル固定済み（未昇格）。
- 全回帰 `8be49d9c` の XML・終了記録・計時原本は `phase-c-regression-8be49d9c.json`。S5-c2 と develop の絞った診断の原本は `phase-c-regression-diagnostics-8be49d9c.json`。Scene 幅テストの固定修正差分と契約検査の取得案内は `phase-b-scene-width-70c315cf.json`。
- テスト修正に対する発見 C と独立実装レビューの記録は `phase-c-scene-width-review-70c315cf.json`。ローカル固定済み（未昇格）。
- 新 head の判定用限定 run は `phase-c-t1-70c315cf.json`。絞った全回帰ゲートの原本は `phase-c-scoped-regression-70c315cf.json`。これらと本票、最終再監査の所見を Phase D から取得確認する。
- 引継ぎ票:
  - 次の担当: Phase D。
  - 次の作業: 保存・取得と引渡しを確かめ、§9 の後続入力と恒久知見を移してから本票を削除する。PR #368 の最終 CI、head とゲートの対応を確認する。
  - 必要な権限と停止規則: owner のマージ条件と合致した時に develop へマージし、S5-c2 の専用領域と Workflow task を閉じる。

## 1. 目的と対象外

- 目的: Editor で使う content の disk cache について、開発者が取得中にも今の状態と容量を占める理由を把握でき、必要なときだけ容量を返す・整合性を確かめる・予算や保持を調整する操作を行い、何が起きたかを理由つきで確認できるようにする。取得中・使用中のデータを守り、普段の Play や取得に新しい手順を要求しない。
- 利用者: OneStarMaker の Editor Play と content 取得を使い、同じ Windows の disk cache を複数の checkout から使うことがあるゲーム開発者。
- 対象外: Play の入口の移設と host 向け公開面（S5-d）、pin/hook（S5-e）、Player 用 UI、保存形式・配信方式・lease の identity・通常取得の予算 policy の改定、追加の修理操作。
- 現況: [S5 program](EDITOR_WORKFLOW_PROGRAM.md) §5 の S5-c1 は PR #307 の Phase D で完了（merge `b5633d9a`）。S5-c1 に cache 設定と保持の結果の読み口がある。`ContentDeliveryWindow` は既存の配信窓で、Prepare / Receive などの設定保存時は前回保存した checkout の予算値と比較し、値が変わった場合だけ共有予算を書く。選択の評価には共有予算が無いときの初期化がある。`ContentCacheStore` の `Inspect`、`Clear`、`Verify`、`Evict`、`SetBudget`、`ReleaseOwner` は在る。`Inspect()` は transaction が取れないと例外、`Evict(long)` は回収の全区間を握り、不足時は例外 `Data` に一部の結果と容量保持者を持つ。`Clear` / `Verify` は entry 単位で transaction を切る。`Verify` は確定破損を隔離する。`Protected` の通常の回収結果、読み用の容量保持者、使用中の表示、独立した `Trim`、回収と隔離の行は不足している。§2.4 (3) の「待たずに Busy」は旧い調査時点の記述で、基点は transaction の標準値が 10 秒。S5-c1 merge からこの基点まで対象 Framework 配信フォルダと表示の主要ファイルに tracked の変更は無い。

操作は `OneStarMaker/Content/Delivery` の cache 欄にまとめ、Play Entry にはこの窓への入口と観測の要約を置く。

| UC | 開発者が操作時に決めるもの | 自動導出と入力の理由 |
|---|---|---|
| 観測 | 窓を開く・更新 | 保存済み配送設定から root（空なら標準経路の既定）を解決する。対象を表示して共有範囲を確かめられる。入力済みで未保存の設定から操作対象を変えない |
| Trim | 実行 | 記録済みの共有予算、記録無しなら表示中の checkout の有効な予算、回収順と候補は store が決める。同じ上限を入力し直さず回収する |
| Evict | 今回の残量上限（0 を含む）と実行 | 共有予算を設定し直さず、その回だけ容量を空ける。保護と順は Trim と同じ |
| Clear | root と効果を示した上で確認して実行 | lease で使用中のものを残し、根による保護は越える。共有 cache の広い整理を明示する |
| Verify | 確定破損を隔離することを示した上で実行 | 全 hash と判定は既存 store の検証。対象、隔離の結果、見送りを表示。再取得は開始しない |
| 共有予算の更新 | 新しい正の bytes と実行 | cache root 全体に適用される値。記録を書き、回収は別の指示で起こす |
| 根の解除 | この checkout の保持を解除する確認 | owner 名は host から導出。自分の選択・起動の根だけを外す。次の通常の選択・起動で再宣言されうることを示す |
| 取消 | 実行中に取消 | 開始済みの entry の処理・記録は閉じ、次の entry を開始しない。完了済みの結果から判断できる |

## 2. 意思決定と受け入れ境界

問いは、S5-c1 の入口に cache 管理を加え、利用者が取得中も状態と操作の理由を別々に読めて、通常の取得・Play の保護を保てるか。

### 進める最低条件

| | 条件 | 崩しうる経路と調査した境界 |
|---|---|---|
| I1 | 取得予約と read / 登録の lease を守る。回収・隔離は操作ごとの policy と entry の現在の同一性を確かめてから行う | `Clear` は最初の path 列を処理する。`Evict` は選定時の根を全区間 lock で守る。`Verify` は全 hash 後に削除 lease で再判定する。`ContentRevisionGate` の process 内と `RevisionProcessLease` の OS gate、取得の `EnsureCapacityUnsafe` を照合した。異なる process の同時操作の証拠は Phase C で取る |
| I2 | 観測、観測の拒否、操作、操作の部分結果を混同しない。観測で回収・全 hash・利用順更新・排他削除 lease の取得をしない | `Inspect()` は Busy を throw し、`InspectCore` の `UsageComplete`・根・予算は一部の未知を含む。`ContentDeliveryWindow` は進捗/拒否を文字列 1 本に載せる。`PlayStateReader` は schedule によらず描画からも読まれる。描画中の I/O と再オープン後の結果配送は未実測 |
| I3 | 新しい UI 操作は既存の host 状態と対象確定を守る。窓を閉じる・reload・新しい描画で古い command の結果を誤配送しない。需要取得・自動先読み・起動の契約を維持する | `ContentDeliveryWindow._cts` は取得の所有権、`ContentDeliverySettings.Save` は予算欄の変更時に共有予算を書き、`ContentRetentionHost.DeclareSelection` は読取と初期化を別 transaction で行う、`ContentRetentionHost.RunIdleReclaim` は起動時に根を先に書く。`ContentInstaller` と `ContentUnitAcquisition` は標準の bounded transaction を持つ。新機能を通した操作は Phase B/C で確認する |
| S1 | cache の中身と取得中の観測を Play 状態の読み口と配信窓で確認できる | AC1、AC6 |
| S2 | 6 操作を窓から実行でき、個別の結果と回収・隔離の行で理由を確認できる | AC2〜AC6 |

### 受け入れ条件

| ID | 合格の観測と不合格例 |
|---|---|
| AC1 I2/S1 | 新しい管理用観測 API は `Available`（値と観測時点）、transaction 競合の `Busy`、読めない場合の `Unavailable` を型で返す。Busy は最初の OS lock 試行から返し、標準 waiter を呼ばない。転送の stream が開いていて transaction が空けば中間 snapshot が読め、予約は live / 未確定を分け、古い snapshot は古いと表示する。entry ごとの set/revision/単位・bytes・導入と最終利用の時刻・分類・根・使用状態、全体の使用量・予算・回収候補量・ごみ量・予約・最後の sweep/回収を表示する。容量保持者は根と確認できた競合、予約、未知を構造で返す。使用中は既存 process の台帳で確認した事実を表示し、別 process の保持を排他 probe せず未知として扱う。`ReclaimableBytes` は同じ時点の policy 上の候補量と明示し、未知の使用や使用量がある時は確定の返却可能量として表示しない。記録無しと破損・権限・別版を分け、予約を含む `UsedBytes` と物理量の意味を明示する。`UsageComplete` が偽なら測れた下限を表示する。第一試行で競合しない I/O エラーは `Unavailable` に返す。存在しない root の観測はディスクへ作成せず未作成と表示する。既存 `Inspect()` の例外契約は維持する |
| AC2 I1/I3/S2 | Trim は記録済み予算、未記録時は checkout の設定値を使い、Evict は今回の上限を使う。各 entry の transaction 内で使用量・有効な根・分類・予約と entry の同一性を再確認し、現在の候補を既存順で選び、削除 lease を待たずに試してから回収する。後から根や lease を得た entry や同じ path に入れ直された entry は残る。`Protected`・`DeferredBusy`・`Undetermined`・`DeleteFailed`・`Deleted` を区別し、上限に届かない時も処理済み結果と容量保持者を返す。未読の根、使用量の不明、世代不明では通常の installed eviction を見送り、取消と途中の transaction Busy でも部分結果を保持する。開始時の有限集合の範囲を処理し、全件を囲む transaction を置かない。管理用の明示回収に適用し、既存の公開 `Evict(long)`・起動時回収と取得の原子的な admission の入口は互換を保つ |
| AC3 I1/S2 | Clear は確認後に既存 lease の下で使用中と live staging を守る。Clear は根を越える。Verify は既存の全 hash と再判定で確定破損だけを隔離し、未確定・別版・使用中のため隔離できないものを理由付きで残す。列挙時のディレクトリ実体を失った entry は消さない。この条件は同じ receipt や receipt 無しで入れ直した場合にも適用する。物理削除に失敗した tombstone は使用量に含む。取消・再取得した transaction の Busy・last sweep の書込失敗でも、既に完了した明示処理結果と記録の成否を独立して返す。別の store が stamp 取得済みの entry を先に回収でき、物理回収後は tombstone を残さず使用量が完全である。先に消えた対象の元の path に別の実体が現れても、保留中の操作はそこへ変更を加えない。手放した lease と処理済みの結果を取消で巻き戻さない |
| AC4 I1/I3/S2 | 共有予算は書込の失敗を typed outcome で返し、記録の書込だけで削除を始めない。Play 押下・取得開始・起動時回収など選択の根の評価で行う予算の初期化は、transaction 内で再読し、先に明示更新された値を上書きしない。cache 欄の明示更新は共有予算を変える。checkout の設定値は共有予算の記録が無い場合の値として区別して表示する。有効な共有予算と checkout 値が異なる場合は、双方の値を含む既存の通知を 1 件返す。通知は適用される共有値と未記録時の checkout 値を説明し、再設定を促す文面を改める。根の明示解除は現在の checkout の owner の行だけを外す。他 owner の行や時刻、pin/選択ファイルを変えない。通常の選択・起動が根を再宣言する。未採用・未準備・不正な host、読めない設定、表示後に切り替わった root の操作は理由と次の操作を返して拒む。既定 root は設定の不在または空が確定した場合だけ使う |
| AC5 I1/I2/S2 | 回収・隔離で実際に rename または物理回収した entry は、cache 内の相対識別子・分類または判定理由・操作・結果を Runtime の 1 行で追える。実際の rename 成功と物理処理の成否で部分失敗を表す。`Directory.Exists` や結果の表示文から逆算しない。取得時回収や自動修理の行も同じ確定点へ集め、共有 lock・削除 lease を返してから log sink へ渡す。回収の再試行で tombstone が消えたときは別の実行の実績になる。画面から同じ実績の log を出さない。先読みで installed を追い出す実装は不合格 |
| AC6 I2/I3/S1/S2 | 製品の窓が型付き状態と操作結果の別欄を描画し、更新は進行中の取得でも起動できる。新たな cache I/O・全 hash・回収は worker で実行する。受理時に保存済み root・host・owner・入力を写し、画面へは同一の root と世代にのみ main thread で反映する。Play Entry と GameView の読み口は同じ値の要約を返す。既存の 4 Play 経路の設定・結果と取得の入口を保つ。窓を閉じたら配送を閉じて取消し、開始済み item の結果を store で閉じる。reload 前はすべての新規受理を閉じ、取消後に main thread の継続を除いた worker だけを最大 5 秒待つ。上限超過時は旧世代を中断と記録し、main thread の callback を返す。5 秒は callback の待機上限で、Unity の reload 完了時刻や lease の解放時刻は保証しない。旧 worker は新しい item や破壊処理へ入る前に取消を確認し、開始済みの処理から抜ける際は `finally` で stamp・transaction・lease を返す。新 domain は通常の OS gate を使い、競合中の拒否を返却済みとして扱わない。旧結果を再配信せず、成功と記録しなかった途中の rename は次の取得の sweep が tombstone として回収する。窓の再作成先が同じ root でも旧結果を配らない |

明示操作の共通境界は、一度の列挙で確定した対象、各 item の開始前の取消確認、item ごとの transaction とする。構造 sweep と staging/tombstone/index/control の cleanup もこの境界に含める。staging の記録・残り・生存の file は同じ予約を 1 item として扱う。最初から live または生存不明の予約には属性 handle を残さない。現在の liveness・同一性・安全性は実行する transaction 内で再確認する。installed の最後の単位を消した場合も、索引や単位レコードの写しは初回の cleanup 対象に含まれ、同一性と現在 orphan であることが判定できた item だけを別区間で消す。既存 `Evict(long)` と取得の索引片付けは従来の区間を使う。

Verify の read と hash は transaction の外に置く。根の保護は通常の installed 追い出しに適用する。確定破損の隔離、Clear が根を越える範囲、live/不明な予約の保護は従来の policy を使う。Trim の設定値への fallback は、開始時と回収区間の両方で予算記録の不存在を確認できた場合だけ使う。破損した予算は cleanup で不存在になっても、その回の設定値への切り替えを許可しない。Busy・不明の表示は理由と、再読取や設定を確認する次の操作を示す。

reload 後の一貫性は、既存の rename により installed に完成した entry か不在のどちらかが残ること、実体の照合を OS gate の下で行うこと、残った tombstone を通常の sweep が回収できることに依る。物理処理中の完了や記録を推測せず、次の取得は現在の実体を検証し直す。Unity/Mono が実際に worker と handle を収束させるかは E1 の上限超過の対照で確かめる。収束しない場合は未検証のまま進めず Phase A に戻す。

GO は AC1–6 の判定必須 leaf、patch の赤、実 Editor の経路が揃い I1–3 と S1–2 を破る反証が無い場合。NO-GO はいずれかが欠ける場合。全回帰は Phase D の前の別ゲート。条件に関係しない発見は以下の所有先へ送って止める。

- スライス分割: 競合下の store と UI は独立した変更理由を持つ。テストと実装順を分け、条件を一緒に判定する。どちらかだけでは G2 を閉じず、既存 store と窓を繋ぐ一枚の小さな実 Editor fixture で未知を分けて観測できるため、現時点で branch を分けない。
- 後続: Play の機構・公開面の移設は S5-d、pin の編集は S5-e、配信/cache の上限 policy や storage 方式の変更は [cache program](CONTENT_CACHE_STRATEGY.md) の再計画。
- A3 後の例外承認・決定記録・個別の未決事項: なし。
- 実装制約: Game → Framework、既存 asmdef と path budget、Unity C# の `#nullable enable`・`record` 禁止、UnityEngine.Object の偽 null、Editor API の Runtime 依存禁止。取得、install、登録の lease と cache transaction の既存順を変えない。新規テストは signal で調停する。

### Revision 3 の受け入れ条件案

- I3 / AC4 / AC6 の明示書込を具体化する。閉窓・reload・既存の取消操作は、受理した操作の token を store へ渡す。別 handle が同じ transaction を保持している間に取消した旧 worker は、保持側の解放を待つ必要なく終了でき、予算・根の既存 record の内容を変えない。取得競合が解けた後、別の通常取得が従来の transaction を使って進める。
- 取消を確認する範囲は transaction 待機と、取得後に既存 record を再読・判定した後の書込開始直前まで。既存の同一 transaction 内で最終確認してから `ReplaceControlFile` に入る。ここを処理開始点とし、以後の一時ファイル作成・置換・後始末は既存の手順で閉じる。開始後の取消は確定済みの書込を巻き戻さない。閉窓・reload 後の結果配送と、実際に成立した書込は別に判定する。
- Trim / Evict / Clear / Verify が処理を開始済みの場合、取消後も既存の bounded transaction 待機（標準 10 秒）で `last-sweep.json` の書込を試す。処理済みの項目を後から確認するための記録で、競合解放後にこの記録が更新される場合がある。予算・根の明示書込は、保持側の解放を待つ必要なく取消で終了できる契約とする。
- 同じ root に再度開いても旧操作の結果を表示しない。既存の 5 秒は reload callback の待機上限。開始済みの処理や native I/O の終了時刻には別の保証を加えない。
- AC1〜AC6、GO / NO-GO、各保護・観測・ログ・描画経路は従来の条件を引き継ぎ、今回の書込境界と下記の未解決指摘を判定に加える。

- スライス分割の判断。S5-c2 を一つの PR・判定単位とする。予算・根・cleanup の取消は、同じ窓から Runtime の記録と実体を守る契約。C2〜C4 は今の表示・観測の合格条件、C5 はその実 Editor の判定経路なので、後送りすると S5-c2 の合否が残る。実装は Runtime の取消、Editor の対象と表示、E1 の検証支援の順に進め、個別に失敗を判別する。大きな cache での計測と短縮は別の問いとして [Play Content Resolution program §10](PLAY_CONTENT_RESOLUTION_PROGRAM.md) の (bn) に渡す。

## 3. 責務マップ

Runtime は `OneStarMaker.Runtime` asmdef の `OneStarMaker.Runtime.BuildContent.Distribution` namespace、Editor は `SampleGame.DependOnAll.Editor` asmdef の `SampleGame.DependOnAll.Editor.Build` namespace。実データの所有は store（cache root の寿命）と OS lease。Editor は host 登録から解決した対象と一操作の寿命だけを持つ。行数は固定 base の物理行数と見積もり。

| ファイル | 行数の見積もり | 責務、依存と検証境界 |
|---|---:|---|
| `ContentCacheStore.cs` | 735、−200〜−70 | 取得・公開既存口の互換、transaction 内の admission。snapshot 型と読取投影を別ファイルへ出す。容量確保の既存 test を維持する |
| `ContentCacheSnapshot.cs`（新規） | 0 +160〜215 | 現 snapshot 型の移動と、不明を区別する観測・保持者の公開 DTO。値の寿命のみ |
| `ContentCacheStore.Observation.cs`（新規） | 0 +110〜170 | store の観測と容量保持者。既存 census/measure/retention の投影。`Inspect()` と管理用の wait を分け、通常の計画・選択で lease 観測を起こさない |
| `ContentCacheLock.cs` | 186 +15〜35 | OS lock の同じ open とエラー正規化に 1 回試行を足す。10 秒の既存分岐は取得用。signal test と異なる handle で検証 |
| `ContentRevisionGate.cs` | 440 +12〜30 | 既存 process 内 ledger の読み専用照会。登録・read・削除の owner に属する。OS lease を開かない |
| `ContentCacheEntryStamp.cs`（新規） | 0 +45〜90 | NTFS の volume と file ID を `FileIdInfo` で照合する。削除単位そのものに reparse の確認後 `CreateFileW`（`OPEN_EXISTING`、desired access 0、`FILE_SHARE_READ` / `WRITE` / `DELETE`、directory は `FILE_FLAG_BACKUP_SEMANTICS`）で metadata handle を開く。installed は entry の root、tombstone は GUID directory、確定した死んだ staging は予約 directory を対象とし、予約の記録や lock の file は GUID と liveness を transaction 内で再確認する。索引と control は単独 file または `.units` の cleanup 単位の root にだけ開く。`.units` 内の temporary file は GUID 付き名で再確認し、親の下に長寿命の handle を残さない。未確定の同一性や新しい子を検出した item は `Undetermined` として残す。ID の再利用を避けるため列挙時 handle は最終照合まで持ち、その transaction 内で必要な削除 lease の下、削除前に閉じる。取消・拒否・例外でも閉じる。別の取得が通常の gate を通って行う rename・物理回収を妨げないことは AC3 の実 NTFS leaf で確かめる |
| `ContentCacheStore.Reclaim.cs`（新規） | 0 +140〜210 | Trim と新しい typed 明示回収の orchestration、窓の操作結果を出す。現 `ContentEvictionPolicy` / receipt / gate / retention を使い、永続状態・Unity I/O を持たない |
| `ContentCacheOperationResult.cs`（新規） | 0 +50〜95 | 実行状態と entry 結果、部分完了と容量保持者の公開の値。観測型と独立 |
| `ContentCacheStore.Maintenance.cs` | 153 +45〜75 | Clear/Verify の開始・結果の組立。既存の公開メソッドの呼出契約を保ち、窓は別の typed 境界で処理済みと cleanup の結果を取得する |
| `ContentCacheStore.Cleanup.cs`（新規） | 0 +100〜170 | 明示操作の cleanup の有限集合と item 実行。staging group・tombstone・索引・control の既存判定/変更処理を共有し、操作側の停止と部分結果だけを所有する |
| `ContentCacheStore.Sweep.cs` | 730 −80〜+20 | 共通の削除/隔離確定点と既存 sweep の順序。`DeleteEntry` の rename 成功直後・物理削除直前に試験専用の停止点と物理削除失敗の注入口を置く。item の判定・変更を取り出して共有し、取得の sweep を一括 transaction のまま使えるようにする |
| `ContentCacheStore.Retention.cs` | 459 +20〜45 | 根・予算の書込を再利用する。通常の予算初期化に atomic な seed、明示操作専用の `ReleaseOwnerOnly` で他の行を保持する。同じ transaction と書式の置換を使い、既存 `ReleaseOwner` の整理の挙動を保つ。500 行警報に当たる場合も、同じ format・所有者・テスト境界の制御記録なので同じ配置を採る |
| `ContentCacheLog.cs`（新規） | 0 +35〜55 | BuildContent 既存の Unity log に合わせ、共通確定点の item event を 1 行化する。ログ例外が結果を変えない。公開 API に logger 実装型を出さない |
| `ContentInstaller.cs` | 576 +5〜15 | 自動修理の quarantine を呼ぶ最外の既存 lease 境界で、確定済み log を受け取って lease 解放後に出す。修理の lease を外から扱う別クラスには分けず、ログ組み立ては `ContentCacheLog` に置く |
| `ContentDeliveryWindow.cs` / `ContentDeliverySettings.cs` | 284 +18〜35 / 58 +0〜20 | cache 欄と既存設定を接続する。描画内に store I/O を足さない。既存の設定保存は前回保存した予算値との差分で共有予算を書き、cache 欄の明示更新で checkout の値は変更しない |
| `CacheWindowController.cs` / `CacheWindowPanel.cs`（新規） | 0 +110〜165 / 0 +80〜140 | controller は host の拒否・root/owner/世代の確定と実行の寿命、panel は値の表示と確認。取得 CTS を共有しない。読みの更新主体は配信窓の open/refresh と操作完了時の refresh。共有する値は保存済み root と host/設定世代にタグ付けし、Editor session の in-memory の最新値だけを Reader が読む。open 前は未観測、読み直しが Busy でも前回値の時点と操作結果を保持する |
| `PlayStateReader.cs` / `PlayStateView.cs` / `PlayStateRows.cs` / `PlayEntryWindow.cs` | 353 +15 / 149 +20 / 152 +15 / 294 +15 | 同じ観測値の要約を読み口に載せる。取得・GameView の描画から disk を走査せず、取得結果や Play record の意味を維持する |
| `ContentRetentionHost.cs` / `ContentRetentionHostTests.cs` | 271 +10〜25 / 533 +10〜25 | checkout owner と既存の起動時処理。予算 seed の新しい口と同じ fixture の test fake を接続し、共有の適用値と checkout の fallback 値が違う場合の案内の文面を調整する。既存 `Budget_IsSeededWhenAbsentAndOnlyWarnedWhenDifferent` の通知 1 件・両方の値の assertion と、1 回の起動時回収を保つ。scheduler は追加しない |
| `PlayHostBoundaryTests.cs` | 既存 +2〜6 | `CacheWindowController.cs` と `CacheWindowPanel.cs` を既存の機構の列挙へ追加し、件数を合わせる。禁止値と機構・host 境界の検査を維持する |
| `ContentCacheOperationTests.cs` / `CacheWindowTests.cs`（新規） | 0 +270〜400 / 0 +150〜210 | Runtime の実ファイルと fake transport/時計、Editor の状態とポートを別に試す。既存 fixture を使い timer sleep を置かない |
| `tools/s5c2-cache-operations.ps1`、`tools/s5c2-cache-lease.ps1`、`CacheOperationProbe.cs`（新規） | 0 +135〜210 / 0 +35〜70 / 0 +90〜150 | 検証用の run、別 PID の lease fixture、製品の実表示・操作の接続と reload 時の停止点。Harness が起動・停止・証拠を所有。probe は Editor の既存 Verification に置き、製品の cache 判定を持たない |

## 4. 実装計画

1. `Inspect` の列と公開 ABI を保ち、管理用観測で wait の選択と per-field の既知性を足す。描画で採る値は root と観測世代で束ねる。
2. 管理用の明示回収は初回に有限の候補を固定して、対象ごとに transaction/lease を閉じる。`Evict(long)` と取得 admission は従来の orchestration を残し、policy と削除の実行を共有する。Clear/Verify は詳細結果を足す。Verify の検査は既存どおり transaction 外の read lease 内で行い、削除 lease を取得してからの再検査の前と rename の transaction 内で実体を照合する。read lease は削除 lease の取得前に返す。確定時は削除結果に必要な情報を保持し、共通の削除確定点で log 用の通知を積む。
3. 既存配送窓の cache 欄と Play Entry の開く操作を接続する。保存済みの root の表示とクリック時の一致を確かめ、予算・根・回収・Verify を一操作ずつ受理する。取消時も実行結果と記録を閉じる。設定や host が変更された古い完了を新しい画面へ配らない。
4. UI の製品入口を実 editor probe に通し、テスト seam・ログ及び退行 filter を揃える。既存試験を仕様変更扱いで書き換える必要が出たら差し戻す。必要な新しい asmdef edge、予約/lease の互換変更、新しい保存記録、既存 policy の変更、保持対象の拡張も A へ戻す。

revision 2 では `Observe` と `Trim` / `EvictDetailed` / `ClearDetailed` / `VerifyDetailed` の値型を Runtime の公開面に追加し、共有予算に `SetBudget`、根の明示解除に `ReleaseOwnerOnly` を使った。revision 3 の呼出境界は本節の追加案を適用する。`ReleaseOwnerOnly` は確定して読めた根の記録から対象 owner の行だけを除き、他 owner の時刻や期限切れ行を保存する。対象行が無い場合は idempotent に成功を返し、読めない記録は書き換えない。予算 seed が必要な場合だけ既存の Runtime/Editor 境界に atomic な専用口を追加する。既存メソッドと既存 DTO の互換性を維持し、S5-d の host 公開面とは独立した store の境界に留める。

### S4-4b-10 と共有する cache transaction

`Observe` は lock の競合時に待たずに `Busy` を返す。取得できた場合は、その区間の走査中に並行取得の予約・公開が待つ可能性がある。明示回収では、削除直前の使用量・根・予約・対象の再確認を保つ。現行の Trim / Evict は候補ごとに transaction 内で `MeasureManagedUsage()` を呼び、物理使用量を再計測する。候補ごとの receipt の再読を含む `InspectCore` の走査とは区別する。大規模 cache での保持時間の計測と短縮は上位 program §10 の (bn) に渡す。先読みの取消から予約が解放されて要求が進むまでの確認は、[S4-4b-10 の計画入力](PLAY_CONTENT_RESOLUTION_PROGRAM.md#s4-4b-10-への補足)に渡す。

### Revision 3 の実装計画案

**選定。** `ContentCacheStore` の既存 `SetBudget(long)`・`ReleaseOwnerOnly(string)` を実在するメソッドとして維持し、それぞれ必須の `CancellationToken` を最後に取る public overload を追加する。従来の入口は `CancellationToken.None` を渡して同じ実装を共有する。任意引数への置換は既存のバイナリ呼出を壊す。`SampleGame.DependOnAll.Editor.asmdef` は既に `OneStarMaker.Runtime` を参照する。Runtime の `AssemblyInfo.cs` には本番の SampleGame Editor は含まれず、`OneStarMaker.Editor` から SampleGame Editor への一時の開示はログ定数のために置かれている。Runtime friend の追加や Editor facade は開示・経由の責務と後の移設を増やす。Editor 側の外部 lock は store が同じ lock を再取得し、事前 token 確認や結果の破棄だけでは待機後の書込を止められない。

**責務と互換性。** この差し戻しでは、既存 store の予算・roots 記録と既存 controller の操作寿命に取消を通す。500 行警報が既に該当する store や test は、同じ fixture と scenario の対照を足すため既存の配置を維持し、実装時に追加行数と責務を再確認する。

| 配置 | 変更理由・依存・検証 |
|---|---|
| Runtime `BuildContent/Distribution/ContentCacheStore.Retention.cs`（目安 +25〜50 行） | 既存の budget / roots 記録の所有者として、引数検証、transaction、読取・判定、書込を 1 か所に保持する。Store の private `WriteRecord` から既存の `ContentCacheLock.Acquire` に `WaitingOrDefault` と操作 token を渡し、`using` 下で transaction 取得直後と、既存 record の再読・判定と変更内容を確定した後に操作 token を確認する。最後の確認後は、書込みが必要な場合に直ちに既存の `ReplaceControlFile` へ入る。対応する token が取消された `OperationCanceledException` だけを既存の catch-all より前で伝え、旧入口では従来の例外写像を保つ。`Busy`（timeout・既存の lock 不成立の写し）、`RecordUnreadable`、`Written`、引数例外、存在しない owner の成功、予算記録の既存判定、他 owner の時刻・期限切れ行と全項目を保存する挙動、JSON と atomic replace は維持する。新規の書込ポリシーや writer 型を設ける理由はない。取消検証は Runtime test の waiter と実ファイルで行う |
| Editor `DependOnAll/Editor/Build/CacheWindowController.cs`（取消対応 +2〜5 行） | 閉窓・reload・取消が共有する worker CTS と main thread への配送を所有する。`Work` の明示書込 2 分岐に同じ token を渡し、既存の取消メッセージへ写す。閉窓・reload は配送を閉じる。API には窓、OS lock、Unity の型を渡さない。既存の fake ports と Windows の分離した cache fixture で接続を確認する |
| 既存の Runtime/Editor test、`CacheOperationProbe.cs` と E1 driver | fixture が一時 root・別 handle・signal・期限を所有し、コード本来の待機と書込の停止点を制御する。実 Editor では製品の handler と描画を使い、Harness が起動と終了を担当する。追加 seam は既存の内部テスト／検証層に置く。最終取消確認の手前と、開始後の一時ファイル作成直後をこの 2 操作に限って観測可能にする。明示 cleanup にも、`DeleteLeftover` で `SafeToDelete` が成功した後、最初の物理変更の取消確認直前に対象 item を通知する内部 seam を許す。自動 sweep はこの seam を使わない。既存の transaction と必要な lease の区間を使い、永続状態や新しい asmdef edge を作らない。C1 cleanup と C2〜C5 の変更理由・配置は下表に限る |

`ContentRetentionHost.SaveBudget` の既存 port と実装、予算 seed、`ReleaseOwner`、選択・起動の記録、通常の取得 reservation / 公開 / 登録 lease は従来の入口と順序を使う。`SampleGameUnitPlayProbe` の既存呼出もそのまま通る。`ContentRetentionTypes.cs` の enum 共通説明と既存 `see cref` は、必要箇所で旧シグネチャ／新 overload に結び、取消例外を二つの新 overload の XML コメントに明記する。オーバーロードの戻り値は既存の `ContentRootWriteStatus`、取消は例外として区別する。既存 enum、DTO の既存メンバー、保存 schema は維持する。C4 の観測 DTO に追加する利用記録状態は下表に限定する。固定実装の code / tools に名前だけで旧メソッドを選ぶ reflection は確認できなかった。Phase B では 1 引数の公開シグネチャを型リストで照合し、既存呼出を含むコンパイルと既存の挙動を検証する。

S5-d では移設後の呼出側から同じ Runtime store の overload を利用可能。S5-d の host 登録面、fixture の公開面、asmdef と一時 friend の撤去は S5-d の判断に残す。窓が所有する取消は host の登録や storage policy の設定に広げない。

| 未解決指摘 | Revision 3 の扱いと再確認 |
|---|---|
| C1 cleanup | 予算・根とは別の既存 AC6 の反例として B へ。`ContentCacheStore.Reclaim.cs` / `Cleanup.cs` / `Sweep.cs` の既存 item と transaction の区間を使う。liveness・同一性・`DeleteLeftover` 内の安全検査まで終え、最初の物理変更の直前に確認する。staging group は 1 item として、最初の変更開始後は既存手順で各構成要素を閉じる。自動 sweep は従来の手順で通し、明示 cleanup の再判定中に取消を挟んで dead staging の全構成要素と tombstone・index/control の代表経路を検証する。直前までの確定結果と tombstone の記録も照合する |
| C2 | AC4/AC6 の B 適応。`ContentDeliverySettings` が既存同期区間で保存済み root / 予算 / 世代を組にして返す。`CacheWindowController` は表示・確認した host、owner とこの対象の組を受理時に照合し、固定して worker へ渡す。`PlayHostAccess.Read` は main thread で呼ぶ。worker は cache I/O 前に設定の組を再取得して世代まで比較する。A→B→A の値一致で世代を復活させない。対象が有効なまま worker の照合を終えた操作は固定した root を実行対象とし、以後の設定変更は完了時に検出して旧結果をすべて外す。無効化時は旧 `Write` と `OperationMessage` も外す。開いている窓では、store の操作入口に入る前の拒否なら対象変更で操作を始めなかったことを案内し、旧 root の操作入口に入った後なら前の root での開始を伝え、その root のパスを既存の案内に示して確認できるようにする。確定結果を現 root の成功として表示しない。同一世代 Busy 時の前回操作表示は保持する。明示取消・閉窓・reload は Runtime 待機と書込開始点まで届く |
| C3 | AC1/AC6 の B 適応。`CacheWindowController` の既存共有要約に、同じ host・設定 path・root・予算・世代の再オープンで初回 Refresh が `Busy`、`Unavailable` または例外で新しい観測を得られない場合、前回観測時刻と stale を反映する。例外で対象の一致も確かめられない場合は共有要約を未確認にする。新窓と共有要約は同じ鮮度を示し、操作結果と分ける。取得し直せたときに新しい時点と鮮度に戻る |
| C4 | AC1 の B 適応。Runtime の `Retention.cs` / `Observation.cs` が既存の `ReadUsageFile` の判定を再利用する。`ContentCacheSnapshot.cs` の管理用 `ContentCacheObservation` に既存 enum 型の読み取り専用 `ContentCacheRecordState? Usage` を 1 件追加する。`Available` では `Missing` / `Corrupt` / `Unreadable` / `Foreign` / `Recorded`、`Busy` / `Unavailable` では null。`CacheWindowPanel` が記録全体の状態と個々の entry の利用時刻を区別する。保存形式・既存 `Inspect()`・利用順を維持する |
| C5 | 既存 E1 の欠落として B から検証支援へ。`CacheOperationProbe.cs` / `tools/s5c2-cache-operations.ps1` は Clear と根の解除の製品確認を経由する。拒否時には store を呼ばず、承認時だけ該当操作が始まることを観測する。同一 domain の対照で、旧 `Task` の終端と旧 `EditorApplication.update` の完了 callback を実際に消費したことを別 signal にする。その後の新窓の repaint と旧 action の結果不在を固有の窓・action ID で照合する。`resumed` や前の描画の再読だけでは成立しない。reload の対照は旧 domain 終了と新 domain 初回描画を分けて観測する。 |

配置の目安（既存ファイルへの追加行）は C1 が Runtime の明示 cleanup と sweep の境界で +15〜40、C2・C3 が Editor の設定・controller と確認・表示で +40〜90、C4 が Runtime の既存観測と Editor 表示で +15〜35、C5 が既存 probe・driver と描画観測点で +35〜90。必要な検証 leaf は既存 Runtime/Editor fixture に計 +160〜300 行を見込む。既存の namespace と asmdef に置き、サイズだけを理由に処理を分けない。

- 固定実装の行数と変更理由。`Retention.cs` は 498 行で 500 行を越える見込み。予算と根は同じ制御記録・読取・置換・transaction・試験境界を持つため非分割。`ContentCacheStore.cs` は 512 行で既存の原子的置換とテスト用の停止点に限る。`Sweep.cs`（766 行）と `Reclaim.cs`（252 行）／`Cleanup.cs`（249 行）は共有削除責務にある安全確認の直後を明示操作へ渡すだけで、明示・自動の削除ロジックを複製しない。
- Editor の `ContentDeliverySettings.cs`（107 行、実装 base では 58 行）は保存済み設定と世代の所有者、`CacheWindowController.cs`（266 行）は固定対象・操作・配送の所有者、`CacheWindowPanel.cs`（125 行）は確認と表示。`PlayEntryWindow.cs`（295 行）と `PlayStateGameView.cs`（216 行）で必要な計測は描画の窓内の観測に限る。`ContentCacheSnapshot.cs`（233 行）の C4 は記録判定を受ける読み取り専用の値のみ。`Observation.cs`（165 行）は同じ transaction で観測を組み立てる。
- `ContentCacheOperationTests.cs`（557 行）と `CacheWindowTests.cs`（306 行）は既存 fixture と同じテスト境界を使う。`CacheOperationProbe.cs`（241 行）と driver（341 行）は E1 の寿命・ログ・signal の観測に限る。増分が大きくなる場合も、新しい変更理由が生じるかで分割の要否を再確認する。

C1〜C5 は各指摘の反例を添えて差し戻す。計画に挙げた overload と観測プロパティを越える公開 API、依存 edge、永続状態、lock 順、または受け入れ条件の変更が必要になった場合は Phase A へ再び返す。この表は既存 AC への適合範囲での B 適応を指定する。

## 5. テストとレビュー計画

- T1 の起点は `ContentCacheOperationTests|CacheWindowTests|ContentCacheMaintenanceTests|ContentCacheConcurrencyTests|ContentCacheBudgetTests|ContentCacheRetentionTests|ContentCacheSweepTests|ContentCacheRepairTests|ContentEvictionPolicyTests|ContentRevisionGateTests|ContentInstallerTests|ContentUnitAcquisitionTests|ContentUnitSetAcquisitionTests|ContentRetentionHostTests|ContentDeliverySettingsTests|ContentDeliveryPlayBridgeTests|MainThreadInstallTrackerTests|PlayStateViewTests|PlayStateRowsTests|PlayStateGameViewTests|PlayEntryCandidatesTests|PlayEntryDecisionTests|PlayEntryLocalEditsDecisionTests|PlayRefusalCatalogTests|PlayHostBoundaryTests|VerifyPlaySequenceTests|PublishedDirectoryReceiveTests|ContentAcquireLauncherTests|ContentUnitAcquireStepTests|PlayEntryRecordTests|PlayEntryBuildRecoveryTests|PlayHostMenuTests`。B は変更 member の利用を `rg` で確認して必要な既存クラスを加える。起点と追加規則を B の限定実行口として凍結し、B が追加した class と理由を §6 に記録する。B と判定 C は対象 project の Editor を閉じ、`pwsh -NoProfile -File tools/run-tests.ps1 -Platform EditMode -WithGraphics -Filter '<対象 filter>' -OutputRoot <新規の出力先>` を使う。判定 C は起点 filter と §6 に記録した追加 class の和集合で候補 head の限定 run を行い、次表と退行 leaf を実行済み `Passed` として照合する。

テストの名前空間は Runtime が `OneStarMaker.Tests.BuildContent.Distribution.ContentCacheOperationTests`、Editor が `SampleGame.Tests.Editor.Build.CacheWindowTests`。次表のクラスとメソッドをそれぞれに結ぶ。

| AC | 必須 leaf | 誤った実装の patch の言明、名指し leaf |
|---|---|---|
| AC1 | `ContentCacheOperationTests.ObserveDuringTransferAndReturnBusyWithoutWaiting`、`ContentCacheOperationTests.ObserveMissingRootDoesNotCreateIt`、`CacheWindowTests.UnknownAndBusyAreSeparateFromZeroAndFromOperationResult` | M1 管理用観測だけを bounded acquire に戻す。1 件目の別 handle による競合で、`Begin` を数え即 `Expired` を返す偽 waiter を使う。`Begin` 0 回の assertionで赤 |
| AC2 | `ContentCacheOperationTests.ReclaimRechecksNewRootLeaseAndReplacement`、`ContentCacheOperationTests.TrimAndEvictReturnProtectedItemsAndPartialResults`、`ContentCacheOperationTests.TrimDistinguishesMissingBudgetFromUnreadableBudget`、`ContentCacheOperationTests.ReclaimKeepsIndexCopiesAddedAfterEnumeration` | M2 各候補の現時点の根の確認を省く。1 件目が新しい根を持つ実ファイルの保持で赤 |
| AC3 | `ContentCacheOperationTests.ClearAndVerifyRespectLeasesAndPreservePartialResults`、`ContentCacheOperationTests.ClearKeepsReplacementWithIdenticalReceipt`、`ContentCacheOperationTests.VerifyKeepsReplacementAfterReadLeaseRelease`、`ContentCacheOperationTests.CleanupCancellationLeavesNextItemAndTombstoneAccounting`、`ContentCacheOperationTests.PartialResultsSurviveTransactionAndRecordFailure`、`ContentCacheOperationTests.HeldStampDoesNotBlockOtherStoreEviction` | M3a Clear の世代照合を省く。2 件目が同じ receipt の置換後のファイル保持で赤。M3b Verify の read lease 解放後の世代照合を省く。3 件目が同じ digest の確定破損 B を残す assertion で赤 |
| AC4 | `ContentCacheOperationTests.WritingBudgetDoesNotEvictAndSeedDoesNotOverwrite`、`ContentCacheOperationTests.ReleasePreservesOtherOwnerRows`、`CacheWindowTests.BudgetAndReleaseAreScopedAndDoNotReclaim`、`CacheWindowTests.HostRefusalDoesNotCallStore` | M4 実 store の予算書込成功後に Trim を始める。1 件目が回収可能ファイルの保持で赤 |
| AC5 | `ContentCacheOperationTests.LogOneLinePerReclaimedOrQuarantinedEntry`、`ContentCacheOperationTests.AutomaticReclaimAndRepairLogRenameAndPhysicalResult`、`CacheWindowTests.ReclaimResultDoesNotLogRuntimeDeletionAgain` | M5 自動修理の確定通知だけを外す。2 件目が実 rename とその操作の log 行数の対応で赤 |
| AC6 | `CacheWindowTests.ProductActionsAndRefreshOwnSeparateResults`、`CacheWindowTests.ClosedWindowCannotPublishIntoSameOrChangedRoot`、`CacheWindowTests.ReloadWaitsOnlyForWorkerAndRetiresCompletion`、Editor E1 | M6 root 一致だけで旧世代の完了を反映する。2 件目が同 root の再オープンに古い行が入らない assertion で赤 |

- patch ごとに、名指しの leaf の属するクラス名を `-Filter` で指定する。コンパイル・起動不成立や別 leaf の失敗を期待した赤と扱わない。fixture は既存 cache fixture、`ContentCacheWaiting` の手動時計、TCS / barrier を使う。M1 は観測側に別 handle で transaction を競合させる。AC2 の予算試験では破損の記録を cleanup が除いた後も fallback で消えないことを確認する。AC3 は同じ receipt と receipt 無しの置換、実 NTFS 上で照合後に handle を閉じた正常な rename と物理削除、rename 不成立、処理後の tombstone 残りを比べる。
- AC1 の未作成 root の leaf は `Observe` 後も root 自体と `control/transaction.lock` が無いことを見る。AC2 の候補列挙後の lease は `ReclaimRechecksNewRootLeaseAndReplacement` の初回列挙完了 signal の後に別 entry の lease を取得して作る。Runtime leaf と E1 の両方で保持中の拒否・保持解除後の実削除を確認する。既存の削除 gate の拒否を使うため、この分岐専用の patch は追加しない。
- AC3 の `HeldStampDoesNotBlockOtherStoreEviction` は Windows の Unity 上の実 NTFS で、A が列挙 transaction を返し、X の stamp だけを持つ所を signal で止める。B の別 store で通常取得の予算確保から X を回収し、A の handle を持ったまま `Deleted`、確保成功、使用量の `Complete`、tombstone 無しを確認する。A が再開した後も同じ path に入れ直した entry は残す。2 者の進行は signal で制御する。
- 凍結前の小調査（2026-12-28、Windows のローカル NTFS、PowerShell の .NET 11）。削除単位の directory 自体に desired access 0・共有 read/write/delete で handle を保持したまま `FileIdInfo` を取得でき、tombstone への rename と親 tombstone の物理削除が成功した。`RemoveDirectoryW` の対照でも entry と親の削除が成功し、親の残りは無かった。子ファイルの handle を保持した対照では親 directory の rename が失敗した。Unity/Mono の取得・容量確保の経路は未実測で、上記 leaf が判定する。
- AC4 の根の fixture には対象の owner、未来時刻の別 owner、期限の 2 倍を過ぎた別 owner を置く。明示解除の前後で別 owner の時刻と根の全項目を照合する。予算 fixture は checkout の設定値と異なる共有値を書き、次の選択の評価で共有値が維持されること、通常の設定保存でこの差だけを理由に上書きしないことを確認する。
- AC5 の `LogOneLinePerReclaimedOrQuarantinedEntry` は既存の削除 lease と cache transaction を log sink から同じ対象で 1 回ずつ非待機で取得でき、確定通知時に返却済みであることを確かめる。自動回収・修理の leaf も同じ再取得を log sink で確認し、rename 後の物理失敗を raw 行と照合する。Editor の leaf は 1 件の確定済み結果を表示しても、UI が Runtime の回収実績を重ねて log しないことを確認する。
- 必須の既存 leaf は `OneStarMaker.Tests.BuildContent.Distribution.ContentCacheConcurrencyTests.AC3_LoweredBudget_KeepsTheReservation_AndCountsItForTheNextAdmission`、`OneStarMaker.Tests.BuildContent.Distribution.ContentInstallerTests.Install_ExistingRevisionSameDigest_IgnoresMutatedSourceBytes`、`OneStarMaker.Tests.BuildContent.Distribution.ContentUnitSetAcquisitionTests.EmptyCache_ChoosingBoot_InstallsOnlyItsClosureAndTouchesNothingElse`、`SampleGame.Tests.Editor.Build.ContentRetentionHostTests.WindowSave_SetsTheRootBudget`、`SampleGame.Tests.Editor.Build.ContentRetentionHostTests.Budget_IsSeededWhenAbsentAndOnlyWarnedWhenDifferent`、`SampleGame.Tests.Editor.Build.ContentDeliverySettingsTests.ChangedDeliveryInputAfterPrepareRefusesUseForNextPlay`、`SampleGame.Tests.Editor.Build.ContentDeliveryPlayBridgeTests.OnePlay_PlayThenEditMode_RestoresOnlyOnEnteredEditMode`、`SampleGame.Tests.Editor.Build.PlayHostBoundaryTests.EveryFileIsClassified_AndTheMechanismHasNoHostValues`。Play の Route は `SampleGame.Tests.Editor.Build.PlayEntryDecisionTests.Row6_Source_PlacesThePurposeEnvironment`、同 `Row9_BuiltWithCandidate_PlacesTheVerifiedPair` と `Snapshot_WithCandidateAndSavedScene_IntervenesWithoutTheFirstScene`、`SampleGame.Tests.Editor.Build.PlayEntryLocalEditsDecisionTests.PassingLocalEdits_IsTheNewRule_WithTheSnapshotValues` を見る。
- B 後の動作確認は、B 後の固定 head で実行担当が `pwsh -NoProfile -File tools/s5c2-cache-operations.ps1 -Head <固定 SHA> -RunId <新規 ID> -Only Smoke` を使う。分離した root が表示され、観測を更新でき、書込される予算結果が別に出ることを確かめ、raw rows・保存内容・Editor の終了を残す。
- 判定 C の E1（AC1–6）では Windows 実行担当が同じ driver に `-Only E1` を渡す。Harness の窓のある固定 checkout、run 専用 NTFS cache と固有 contentSet/revision を使う。配送設定に root を書いて Editor を起動。起動時の回収が終わってから、keep・回収候補・破損・二つの owner を seed し、操作前の実体を保存する。既定の共有 cache や Player Build は使わない。
- E1 の一つの run で次を順に観測する。取得側は本物の install に input stream の停止を注入し、開いた signal の後で窓から観測して live 予約・終了前後の行を読む。その後に stream を解放して取得の完了を確認する。別の helper が run 固有の identity/target と path の既存 OS lock 2 本を read の共有モードで保持する。PID・対象・ready/release を保存し、その間の Evict で `DeferredBusy` と実ファイル保持、解放した後の実削除を比べる。Trim、Clear（確認後）、Verify（確定破損の隔離）、予算更新、根の解除を各々の製品 handler と描画行で確かめる。fixture を段階ごとに分け、各操作の事前ファイルを保存する。
- E1 の表示対照では、成功 snapshot と成功操作の表示後に別 handle で run 専用 `control/transaction.lock` を排他保持し、製品 refresh が Busy、前回観測の時点、別欄の操作結果を出すことを読む。排他を解放して再読取する。同 root の再オープンには待機中の旧結果を配送しないことも確認する。GameView は Play 中だけ描かれるので、`tools/s5a-play-record.ps1` の表示確認と同様に、Source Play に入り GameView に focus する。入場後の domain で配信窓を開いて更新し、Play Entry の要約と GameView の実描画が最新の対象 root と同じ観測世代を扱うことを確認する。Play と設定は scenario の復元手順で閉じる。
- E1 の reload 対照は Source Play から戻った後、専用 entry の Verify を製品 handler で始め、rename 完了後・物理削除の前の managed signal 待ちで止める。旧 domain の印と rename 済みの証拠を取り、`tools/s43c-acquire-triggers.ps1` の reload 観測と同じ順序で `RequestScriptReload` を送り、移行中は log で待つ。5 秒上限超過と worker 未終了を log で観測した外部 driver は、停止点の状態・tombstone・transaction の非待機照会結果を外から記録し、新 domain の初期化を待たずに停止点を解放する。次の取得までに同じ tombstone が残る経路は二つ許容する。旧 worker が停止点から復帰した場合は試験専用の注入口で物理削除を失敗させる。domain unload が先に待ちを中断した場合は、停止後の物理削除に到達せず tombstone が残る。driver の解放 signal、停止点の復帰と物理削除の注入結果、旧・新 domain の印を保存し、どちらを通ったか識別する。初期化後は同じ root の新しい窓に旧操作の成功や結果が出ないことを確認する。次の取得直前に tombstone の実体を保存し、transaction と revision の lease を各 gate から非待機で再取得・返却できることを確認する。その後に同じ identity の通常取得を開始し、その取得の sweep が tombstone を回収し、取得した entry と容量を再観測できれば対照成立。新 domain に到達しないときは scenario の期限で停止点を解放し、不成立を記録して自分の run の後始末を行う。
- E1 で実 UI に渡した行と action ID、操作と取得の signal、typed 結果、処理前後の実ファイル、Unity log と全 process の終了を raw 保存する。期待値は保持する fixture、実ファイルの存在と reservation/lease signal、操作前の入力から直接導く。probe の表示値そのものを期待値にしない。判定 C / C' は固定 head と結び、Artifact Storage の通常手順で受け渡す。C' の bundle に判定所見を入れない。
- 既知の窓と検証基盤は S5-c1 および S4-3c の既存 scenario が通過。新設 Smoke の最初の実行は B 後の動作確認。別 process fixture・取得停止・明示操作の途中の reload を含む E1 の初回確認は Phase C。B 後は root の隔離・表示・書込まで、C は helper の ready、lease 保持、stream signal、窓の表示、結果保存を確認する。操作が 5 秒を超える reload 経路は未確認で、Unity での初回確認は判定 C。不成立なら Harness / fixture の範囲で直す。条件を支える経路が成立しなければ Phase A に戻る。人間の目視判定はなし。
- 高コスト証拠: なし。E1 は再現可能な使い捨て cache の 1 run。判定 C の独立照合 script: なし。fixture の実ファイルと signal / log / XML を直接照合し、controller や probe 自身の期待表示を合否の正本にしない。
- T0 は `pwsh tools/docs-audit.ps1`、B/CI は `pwsh tools/contract-audit.ps1`。T2 は適用除外なし。判定・証拠監査・該当外部レビューの後に固定した最終 head で `pwsh -NoProfile -File tools/Harness/run-regression-gate.ps1 -OutputRoot <空の証拠出力先>` を 1 回流す。この入口は `-WithGraphics` と空 filter を設定する。`REGRESSION_WATCH_EXIT=0`、当該 step/XML、終了、`Inconclusive=0` を照合する。別の `-nographics` run で観測した既知 VFX 25 件は Inconclusive として記録する。
- A0/A1: Codex / GPT-6 / OpenAI。C' は実装・判定やレビュー所見と隔離した新 session を確保し、利用可能な未関与の系列を優先する。

### Revision 3 の判定追加案

- 描画あり Windows NTFS、専用 root。T1 起点は既存 filter に `ContentCacheOperationTests` / `ContentCacheConcurrencyTests` / `ContentCacheBudgetTests` / `ContentCacheRetentionTests` / `CacheWindowTests` / `ContentRetentionHostTests` が既に含まれる。従来の判定必須 leaf と M1〜M6 および E1 を保つ。Phase B の 881 件と Smoke は起点確認の原本として使う。revision 3 の成立は修正後の固定 head で判定する。
- **待機中の取消。** `ContentCacheOperationTests.CancelRecordWriteWhileWaitingForTransaction` を budget と roots の 2 case にする。`control/budget.json` と `control/roots.json` を、それぞれ正常な操作で必ず bytes が変わる値で seed し、先に別 `FileStream` が run 固有の `control/transaction.lock` を排他保持する。worker は新 overload を呼ぶ。実 OS 共有違反後に `ContentCacheWaiting` が作る `ContentCacheWaiter` の `Pause(token)` 到達を signal し、排他を保持したまま CTS を cancel する。保持中に旧 worker 自身が終了して同じ token の取消を返したかを確定記録する。保持中の終了を確認できた場合も、その後に handle を返す。競合を作る waiter の期限は進めず、fixture の外側の期限を異常時の回収にだけ使う。期限時は保持中未終了を記録し、`finally` で OS handle を解放してから waiter を救済・回収する。解放後の終了で保持中の記録を書き換えない。`Task.Delay` / `Thread.Sleep` は使わない。旧 worker の終了後、次の取得の sweep より先に対象 record の実 bytes と一時ファイルの不存在を照合し、別 store から通常取得の新 identity を reservation / 公開まで進める。
- **取得後の取消。** `ContentCacheOperationTests.CancelRecordWriteBeforeReplacement` で budget / roots の record 再読と変更内容の確定後、最後の token 確認の直前に、呼出単位の internal test seam で signal 待ちを置く。区間保持の確認 → 取消 → worker 再開 → 区間返却 → 新たな通常取得までを観測する。worker の結果または例外をいったん捕捉し、対象 record の bytes 同一を先に、同じ token の取消を次に照合する。既存の temp 用意・置換・解放を使う。取消なしの対照で同じ操作が対象 record を変更し、roots の別 owner の全項目が同じことを示す。既存の token なし入口と新入口の `CancellationToken.None` で通常成功・競合 timeout・読めない／別版の記録・引数誤り・対象 owner 不在の契約を比較する。確定破損の budget は従来どおり置換でき、確定破損の roots は保全することも確認する。
- **書込開始後の取消。** `ContentCacheOperationTests.RecordWriteFinishesAfterStartDespiteCancellation` を budget / roots の必須 leaf にする。必要なら 2 つの明示操作だけに渡す内部 seam で、一時ファイル作成が終わった後、置換前に止める。一時ファイルが存在し、対象 record は旧 bytes の状態を確認してから取消す。取消して再開し、`Written`、意図した新 bytes、他 owner の全項目、残存 temp 無し、別 handle による transaction の再取得・返却を確認する。これらの停止点があるのは fixture 内だけ。稼働時も書込開始点の直後に再待機や取消確認を加えない。
- **Editor 接続。** `CacheWindowTests.WindowCancellationCancelsWaitingRecordWrite` で budget / roots × `Cancel()` / 閉窓 / `RetireWorkers` を製品 controller と実 store で試す。fresh な観測から、別 handle 保持 → 実 transaction の待機到達 → 取消 → handle 解放 → 旧 worker 終端 → 両 record の bytes 照合の順を signal で固定する。開いたままの Cancel は `Operation canceled.`、空の `Write`、前回観測の stale を確認する。閉窓・reload は同 root の新窓に旧 `Written` が現れないことを確認する。実 Editor E1 は C5 の修正版で、製品ボタンと同じ handler に確認の応答だけ注入し、拒否で store 呼出 0、承認で実操作と描画を採る。Play Entry / GameView は reader の再計算値だけで代用せず、要求した root と観測時点・世代に対応する実描画を照合する。旧 worker と配送時点を観測し、既存 reload の tombstone 回復対照も維持する。Play 経路の変更は既存 Harness の書込入口を 1 度だけ呼ぶ。変更前に保存値の生値（未設定を含む）を読み、`finally` での復元・読戻しを記録する。Play 移行は log で到達を確認してから eval を再開する。実 Editor の新規観測経路の初回は C。必要な信号を既存 Harness と内部 seam で採れない場合は Phase A に戻る。
- **cleanup の再判定中の取消。** `ContentCacheOperationTests.CleanupCancellationDuringRevalidationLeavesItem` は dead staging の予約群、tombstone、control の一時ファイル `control/roots.json.0123.tmp` を別 case で seed する。control は index / control が共用する経路の代表とする。各 case の最初の物理変更を対象とし、`DeleteLeftover` で `SafeToDelete` が真を返し、最終取消確認の直前であることを内部 seam の signal で確認する。既存の transaction と対象に必要な lease の下で取消し、worker を再開して回収した後、予約群の全構成ファイル・tombstone・control の一時ファイルのうち case で指定した対象すべてが残ることを先に照合する。続いて `Canceled`、それまでの項目結果、sweep 記録を照合する。
- **追加の負の対照。** M7a は新 overload で transaction 待機に渡す token だけを外す。上記の待機 leaf の保持中終了の観測が赤になり、fixture の解放・回収は成立する。M7b は取得後の書込開始直前の確認だけを外す。書込開始前 leaf の record bytes の同一性が赤になる。M7a/b は budget / roots の該当 case を指名する。M8 は明示 cleanup の最初の物理変更直前の確認だけを外し、停止点・資源解放・自動 sweep の処理を保持する。上記 cleanup leaf の dead staging と tombstone の両 case が、取消時に対象の実体が消えることで赤になる。コンパイルや fixture 初期化の失敗は期待した赤に含めない。
- 必須 leaf に `ContentCacheOperationTests.CleanupCancellationDuringRevalidationLeavesItem`、`CacheWindowTests.StaleConfirmationAndInvalidatedResultCannotCrossCacheGenerations`、`CacheWindowTests.ReopenedFailedRefreshMarksSharedObservationStale`、`ContentCacheOperationTests.ObserveDistinguishesUsageRecordStates` と `CacheWindowTests.UsageRecordStatesAreShownSeparately` を加える。C2 は製品の `ContentDeliverySettings.Save` で root 変更時の世代を進める。A を表示して B に保存してから A の旧確認で実行を押す対照（worker 入口の前に A に復帰）、正しく受理した直後から worker の cache I/O 前までに A→B→A を挟む対照、旧 `Write` / `OperationMessage` を用意して世代無効時の描画を確認する対照を分ける。拒否時は store 呼出 0 と record の bytes を照合する。固定した旧 root で操作した対照は元の記録の変化を確認し、旧結果を外すことと、実行前の拒否と異なる案内を確かめる。C3 は fresh の `Available` から書込を挟まず閉窓し、同 root 初回 Refresh を `Busy`・`Unavailable`・例外に分けて、前回時刻と stale または対象未確認の表示、その後の fresh を照合する。C4 は保存形式を共有する記録無し、破損、排他保持による読取不能、別版、正常の fixture で判別する。C5 は上記 E1 の成立に含める。E1 は前回の Smoke で確認した起動・描画・書込の基盤を使う。確認応答の注入、旧 callback 通過、現在世代の両画面の描画の接続は未確認。B が観測 seam を用意し、初回実 Editor 照合は判定 C の実行担当が行う。判定は XML、fixture が seed した bytes、別 handle と worker の signal、実描画 raw、終了を直接照合する。高コスト証拠・独立照合 script は追加しない。

### 5.1 A2 の独立レビューと A3 の採否

- 独立担当は起草セッションを継承しない新規 session。互いの入力・所見は渡していない。担当と統合は Codex / GPT-6 / OpenAI。別系列を使っていないため共通の盲点がありうる。C' には今回未関与の担当を使う。
- 目的レビューの入力は §1 の目的・利用者の原文のみ。SHA-256 `14041496bb8aa17826ae07b9aa81bc18ca2ad8d2c3d4207585a75ce64fe4d990`。A0 から目的・利用者の文言は維持。
- 代替構成は A0 planning packet のみ。SHA-256 `96672524ea96edb52b3248618bd6d5af7c4cc724d721cf24fb13edb6b46ac10f`。
- アーキテクチャゲートと検証レビューは固定 base `30d5984b4049654313d1a292d3381a183ff7b422` と A1 copy SHA-256 `fcf1bbebed5c0c50801c5bc38243297807d487b06d551f8343b9d08b854ec2fa` をそれぞれ照合した。

| 入力 | A3 担当の採否と反映 |
|---|---|
| 目的 | **採用。** 対象 root と観測の時点、共有の効果、途中結果、理由と次の操作を明記。予算更新で回収を始めず、通常の Play に新操作を要求しない。**不採用。** 読み取り専用 Verify を別に作る提案。確定破損だけを隔離する既存の Verify を明示操作として説明し、取得と通常の観測は独立させる。独立レビューによる目的・利用者の文言変更の要求はなかった |
| 代替構成 | **採用。** 既存窓の観測とコマンドを別の口にし、lease と確定処理は store に残す。部分失敗と同一 root の再表示を試験する。checkout owner の導出を既存 host から使い、窓や fixture に保持 policy を再実装しない |
| アーキテクチャ | **採用。** 論理キーと receipt の一致を削除時の同一性に使わず、Verify の lease 切り替え後も実体を照合する。全件 sweep と既存 admission を管理用の item 単位の処理から分ける。設定の確定不存在を区別し、予算 seed を atomic にし、根は対象 owner 行だけを除く。容量の unknown と同一 identity による別 path での gate 競合を実使用と分ける。実際の rename と物理回収位置で event を捕まえ、lease の外で log を出す。asmdef と Editor の所有者を修正。統合差分の再確認で、索引削除の有限性、予算 fallback、属性 handle の解放を補った。**不採用。** `staging-owner.json` の GUID だけで全 item を同定する案。古い entry や cleanup の対象にも同じ判定を適用するため、NTFS の実体を共通の根拠とする |
| 検証 | **採用。** E1 に 6 操作すべて、止めた取得、別 PID の lease 保持と解放、Play Entry と GameView の行を含めた。Smoke を B 後に分け、起動時回収の後で seed する。M1 の待ち呼出、M3 の Verify 置換、M4 の実 store、M5 の自動修理、M6 の同一 root の再オープンを名指し。4 経路の既存 leaf、途中の lock/記録失敗、明示予算の競合、reload の停止範囲を §5 に追加。統合差分の再確認で、E1 の Source Play 中の実描画、transaction lock による Busy、Built + open scenes の成功 leaf を補った。**保留。** E1 の接続確認は実行可能な実装が揃う C で行う。詳細は §5 |

#### 外部計画レビュー 1 巡目と revision 2 の採否

Claude Code（Anthropic）の独立 session が `d59246c10b1e6dc863fb693a1f18a76a0cdd30e9` の計画を基点のコードと照合した。S4-4b-10 への引継ぎを追記した `41c1cc35` に指摘を反映した。外部担当の再確認は 2 巡目に記録する。

| 指摘 | A3 における採否と反映 |
|---|---|
| P1 | **採用。** stamp の access/share と開く path を固定し、Windows の小調査を記録した。Unity/Mono では別 store の通常取得と容量集計で確認する。 |
| P2 | **採用。** 5 秒で旧世代を退役させた後も既存の OS gate で保護し、lease や tombstone の回復を確かめる E1 の実 reload を追加した。収束または証拠が得られない場合は Phase A に戻す。 |
| N1 | **採用。** 明示解除用の `ReleaseOwnerOnly` を選び、従来の `ReleaseOwner` を維持する。期限切れと未来時刻を持つ別 owner を照合する。 |
| N2 | **採用。** 基点の設定保存の挙動と、選択の評価時の予算 seed を明記した。明示更新は共有値を変え、checkout の値は未記録時に使う。値の違いを表示し、再設定を繰り返し促す警告を改める。 |
| N3 | **採用。** 直接影響する既存 9 class を起点に追加し、判定 C は §6 に記録された追加 class も実行する。機構の 2 新規ファイルを既存の構造検査に分類する。 |
| N4 | **採用。** M1 の偽 waiter を即満了にし、未作成 root、回収 log の lease 解放後の発行と UI の重複、候補列挙後の lease の検証方法を固定した。 |

目的・利用者の原文は A2 の入力時と同じため、目的レビューの再実施は不要。アーキテクチャと検証の A2 担当が修正差分を固定 base と copy（SHA-256 `0c185717487cc5902398b5b757e517b3461358f42bdb1fec067eec8d3a81b791`）で再確認した。列挙 transaction の返却を P1 の制御点とし、P2 は 5 秒超過の記録を見てから外部 driver が停止点を解放する順に直した。物理削除失敗の対照、列挙後の lease、自動修理側の log 発行順も補った。外部計画レビューは修正差分と指摘の解消を確認する。

#### 外部計画レビュー 2 巡目と凍結前の採否

Claude Code（Anthropic）が `a4b9f45de94f56c6b36034c09d968190e3abd5de` の修正差分を確認した。P1・P2 は解消済みで、新しい阻害指摘は 0 件。目的・利用者と受け入れ境界は維持し、次の非阻害の明文化で外部計画レビューを完了する。

- **R2-1 採用。** 共有予算と checkout 値が異なる場合の既存通知は、件数 1 と両方の値を保つ。警告 0 件と読む余地を解消し、既存 leaf を判定対象に加えた。 [レビューコメント](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368#discussion_r5068867571)
- **R2-2 採用。** 既存の隔離区間内に試験専用の停止・障害注入を計画した。旧 worker の待ちが unload で中断した場合と、解放後に物理削除の試験障害を通った場合を識別し、次の取得による回復をどちらにも求める。 [レビューコメント](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368#discussion_r5068867575)

R2-1 は既存の通知契約を保つ。R2-2 は試験 seam と旧 worker の停止経路を明記する。製品の責務と判定する保証を変えないため、A2 の再実施は不要。

#### Revision 3 の A2 と統合案

A0/A1 と統合は Codex / GPT-6 / OpenAI。A2 はすべて起草・統合の履歴を継承しない新規セッションの Codex / GPT-6 / OpenAI。担当間の所見と Draft PR は分離した。同系列のため共通の盲点があり得る。Phase C′ には実装・判定と分離した未関与セッションを割り当てる。

| A2 の担当・観点 | 固定入力 |
|---|---|
| 目的 | §1 の目的・利用者の原文のみ。SHA-256 `14041496bb8aa17826ae07b9aa81bc18ca2ad8d2c3d4207585a75ce64fe4d990` |
| 高リスクの代替構成 | A0 の事実・制約・未決事項のみ。SHA-256 `0bec00897fd031230abf1ec546f286bbfba2d09549611a030f9a3625c501be76`。A1 初稿と目的レビューの所見は入力から分離 |
| アーキテクチャゲート | clean detached の審査起点 `ed88b778e5ebf1e84d36f085d91ebfefc2f34de8`（実装差分の base は §0）と A1 の §1〜§5 固定 copy。読取前に照合した SHA-256 `8ca71d035670baf16365c04446085dd72f1f995ec7649a1883bd311b2065358d` |
| 検証経路 | 同じ clean detached 起点と同じ A1 copy を検証担当が別に照合。A1 のレビュー記録・他担当の所見は入力から分離 |

| A2 所見 | 採否と反映 |
|---|---|
| 目的。取得・利用の保護、観測の不明と使用量、操作の範囲・理由、予算額と結果の区別。追加の入力、確認の強制、常駐機構の不要性 | 採用。既存 AC1〜AC6、UC と scope に含まれる。表示の走査が取得を一切待たせない保証と Verify を常に読取専用にする提案は不採用。前者は既存の短い観測 transaction の契約を広げ、後者は明示した確定破損の隔離を変える。目的・利用者の文言を維持 |
| 代替構成。Runtime が待機・書込・解放を持ち、既存署名を保つ。Editor 経由の二操作専用 bridge を第一候補にする | 責務分離、開始前の token 付き取消、終了結果と配送の区別、signal による反証を採用。bridge は不採用。SampleGame 側から内部の橋を渡るにはログ定数に限った一時開示の転用が要り、公開の橋なら Editor 側にも二操作の API を持たせる。Runtime overload で既存依存と S5-d の移設の関心を分けられる |
| アーキテクチャ／検証。C1 cleanup の `DeleteLeftover` 内の再帰安全判定が上流の取消点をすり抜ける | 採用。明示 cleanup の既存最終変更点で確認し、staging group の開始済み処理を閉じる。既存の item 間取消に再判定中の対照を追加 |
| アーキテクチャ／検証。C2 の表示世代・受理・worker 入口と完了配送、C3 の再オープンの共有要約、C4 の DTO | 採用。C2 の保存経路と完了値の対照、C3 の fresh から Busy への対照を指定。C4 は既存観測型への `Usage` のみを計画に加えた。設定変更による失効と閉窓・reload による取消の境界を明記 |
| アーキテクチャ。責務マップ、固定実装での閾値、既存例外仕様の XML | 採用。記録・transaction・観測・Editor の所有者を明記し、既存配置の理由と変更規模を記録。旧入口と新入口の例外説明を分ける |
| 検証。待機中終了の確定、M7a/b の assertion 順、書込開始後の取消の必須 leaf、既存の破損記録に対する非退行 | 採用。保持中の worker 終了と最終確認前後を区別し、bytes と temp、型付き結果、通常取得を別々に観測する |
| アーキテクチャ／検証。C5 の確認分岐、旧 worker 終端と完了 callback、両画面の実描画、route の復元 | 採用。製品の確認経路を通る、旧 callback の消費後に再描画する、実描画を時点と照合する、変更前の保存値を回復する E1 とした。初回の実 Editor での成立は判定 C に残る |

統合で変えた C1〜C5 の配置・テストはいずれも A2 が確認した既存反例を閉じるための具体化。書込開始後の leaf は A1 で定義した開始点を判別する。C4 で追加する公開読み取りメンバーはアーキテクチャ所見と同じ既存 DTO・型に限定し、設定世代の案は当該担当と確認した既存保証の解釈を採った。初稿と異なる目的・利用者の文言や新規依存は生じないため、目的の再レビューや独立 A2 の取り直しは不要と判断した。Draft PR の外部計画レビューと owner の凍結判断を引き継ぐ。

#### Revision 3 の外部計画レビュー 1 巡目

Claude Code（Anthropic）の別セッションが `38012d0d827bbaa55714f732eb567375d057edad` を静的に確認し、阻害 1 件、非阻害 5 件を返した。[外部計画レビュー 1 巡目](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368#pullrequestreview-6531379029)

| 指摘 | 判断と反映 |
|---|---|
| R3-P1 | 採用。`SafeToDelete` 成功後の停止点を固定し、最終確認を失った実装を M8 で判別する。 |
| R3-N1 | 保証の明文化を採用。`last-sweep.json` は開始済みの操作の記録なので、既存の bounded 待機と部分結果から独立した成功・失敗を維持する。一回試行への変更は見送る。 |
| R3-N2 | 採用。初回 Refresh が `Busy`・`Unavailable`・例外の場合に観測の鮮度を示す。同じ対象を確定できない場合は共有要約を未確認とする。 |
| R3-N3 | 採用。世代不一致で実行前に拒否した時と、旧 root で操作を開始してから結果を破棄した時の案内を分ける。 |
| R3-N4 | 採用。現行の候補ごとの使用量再計測を記し、transaction 保持時間の計測と最適化は上位 program の既存課題へ渡す。 |
| R3-N5 | 採用。生きた窓の Cancel を追加し、型付き書込結果・取消メッセージ・古い観測と実ファイルを確認する。 |

R3-P1 は既存 AC6 の検証点を具体化した。R3-N2・N3・N5 は既存の観測・表示・取消経路の追加対照、R3-N1・N4 は製品で維持する現行の挙動の記述。A2 が確認した目的、依存、所有、公開 API と受け入れ境界を維持するため、独立 A2 の再実施は不要と判断した。外部計画レビュー 2 巡目は阻害の解消と修正差分を確認する。その後の owner の判断は revision 3 全体を凍結するかの 1 件。

#### Revision 3 の外部計画レビュー 2 巡目

Claude Code（Anthropic）の同じ外部レビューセッションが `c529cb507d35596ec6418323d5aa104f7f1c8ded` の修正差分を確認し、R3-P1 の解消、新規阻害 0 件とした。[外部計画レビュー 2 巡目](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368#pullrequestreview-6531473605)

- R3b-1 は採用。`DeleteLeftover` へ合流する共通の index / control の呼出を、`control/roots.json.0123.tmp` の対照で確認する。M8 は dead staging と tombstone の 2 ケースを対象とする。
- R3b-2 は採用。候補ごとの使用量再計測と transaction 保持時間の計測・短縮を、Phase D で上位 program §10 の (bn) に残す手順を §9 に指定した。
- 2 件は既存の C1 検証と後続入力の受け渡しを具体化する。分割、目的、責務、公開面、受け入れ境界は変わらず、独立 A2 と外部計画レビューの取り直しは不要と判断した。

## 6. Phase B 実装結果と動作確認

### 全回帰で見つかった Scene 幅テストの待機修正

- 別実装 session（Codex / GPT-6 系）が `ContentSceneLoadWidthTests` の失敗した 4 メソッドと、その失敗ケースだけが使う helper を修正した。Task の完了を待ち、終了しない場合は 5 秒で失敗とする。既存 assertion、テスト名と case、共有 helper、合格した `AdoptionAndCloseDuringTwoLoads_BothEnd(True)` の経路を維持する。固定 `70c315cf` の差分はテスト 1 ファイルのみ。契約検査 0 errors / 0 warnings。

### E1 時刻照合の修正

- Phase B `/root/phase_b_fix`（`gpt-6.1-terra`）。固定 `b5a4e0aa370d0bdc68a9ef1948f319a286833214`。driver の `Capture-CacheWindow` の JSON 変換 2 箇所に `-DateKind String` を指定して ISO の原本文字列を保持する。描画行の比較条件は同じ。2 回目の E1 原本を用いた offline 照合で文字列型、root・時刻・世代と両描画行の一致を確認した。PowerShell 構文と T0 は通過。凍結条件は維持した。
- 差分は fixture driver だけで Unity 入力や test を変えず、Smoke は時刻 JSON の型を判定に使わない。よって限定 T1 と Smoke は実行時 head `2ba96be4da43cf74379623efb8ad96481477e13f` の原本を再利用する。次の判定 C の限定 run と E1 は新しい固定 head で実行する。

### Revision 3 の E1 検証経路修正

- Phase B `/root/phase_b_fix`（`gpt-6.1-terra`）が driver と既存の Editor probe を修正した。Play 入場後の初回 Busy を観測し、transaction の空きを確認した後に製品 Refresh で新しい実描画を得る。終了の到達は probe が log に書く Editor の `EnteredEditMode` で確認する。
- raw 設定と有効な経路を別に読み、すでに Source を使う場合は route を書き換えない。終了観測に失敗しても復元・読戻しを試み、主処理と片付けの失敗をそれぞれ保存する。初回の専用 checkout は保全中。Unity API への null 書込は空値を残し、開始前の未設定と一致しなかった。保全した checkout を次の実測では使わない。
- 固定実装 `2ba96be4da43cf74379623efb8ad96481477e13f`。PowerShell 構文と両監査のエラー 0 を確認。描画あり限定 T1 は 903 Passed、failed / skipped / inconclusive 0、凍結必須 49 と追加 2 leaf を含み、Unity・runner は自然終了した。修正後の E1 は判定 C で取得する。

- E1 検証経路修正後の動作確認は新規 session `/root/smoke_e1_fix`（`gpt-6.1-terra`）。run `s5c2-smoke-r3-2ba96be4` は新しい分離 checkout と NTFS cache で実施。Refresh 前後とも Available、観測時刻は `2026-12-28T18:00:11.9128421Z` から `2026-12-28T18:00:23.8027213Z` に更新した。独立の予算書込結果は Written、保存値は 1,048,576 bytes。Editor は自然終了し、配送設定と checkout は復元した。期待との差・未実施項目はなし。

### Revision 3 統合後の差し戻し修正

- 新規 Phase B session `/root/phase_b_fix`（`gpt-6.1-terra`）が実装を修正。明示回収は現時点の利用記録・根による順序選択を保ち、選んだ entry の receipt を再読する。install 時刻、target、digest が変わった世代は見送り、削除 lease 内でも install 時刻を照合する。固定候補すべての receipt の再読は加えない。
- M2・M3a・M3b の名指し leaf は結果型の assertion より先に対象ファイルの存在を検査する。M3b は read lease 解放後の同一性照合を対象とし、判定 C まで mutation の赤は未実測。Trim と Evict の両経路で同じディレクトリ内の receipt が途中で変わる対照を追加した。
- 修正実装は `f268597bd73cde9b65eb5e96a721af9c715523c5`。contract-audit はエラー・警告 0、docs-audit はエラー 0・既存警告 8。Unity 6000.6.9f1、従来と同じ描画あり限定 filter の EditMode は 903 Passed、failed / skipped / inconclusive 0。凍結必須 49 leaf、追加の 2 leaf と自然終了を XML と終了原本で確認した。

- 修正後の動作確認は別 session `/root/smoke_repair`（`gpt-6.1-terra`）、run `s5c2-smoke-r3-f268597b`、exit 0。分離 NTFS cache と表示 root が一致し、Refresh で観測時刻が `2026-12-28T17:07:27.1505121Z` から `2026-12-28T17:07:37.1110870Z` に進んだ。予算結果の独立欄は `Written`、保存値は 1,048,576 bytes。Unity の自然終了、設定の不在への復元、checkout の復元を確認した。期待との差・未実施項目はなし。

### Develop 取り込み後の再確認

- owner の指示で `develop` の `18cc6e61f7605396b421d89926e206c9dbe8f3e0` を取り込んだ。統合前後で、それぞれの実装 base からの S5-c2 差分（この HANDOFF を除く完全な diff）を照合し、バイト単位で一致した。統合後の実装 head は `996bc9260baaba1715ed42c718edbf8c4d861c74`。A3 の凍結本文と判定条件は同じ。
- 取り込みでは Scene の起動・寿命まわりの Unity 実装が変わった。統合した head で T0 と、revision 3 の描画あり限定 T1 を同じ filter で実行した。T0 は両監査ともエラー 0、contract-audit の警告 0、docs-audit の既存警告 8 件。
- Unity 6000.6.9f1 の EditMode は 901 件 Passed、失敗・スキップ・Inconclusive 0。取り込み前の 901 件と凍結必須 49 leaf を XML で照合した。step は passed / exit 0、Unity と runner は自然終了した。
- 次の動作確認は統合後の固定実装 head で `pwsh -NoProfile -File tools/s5c2-cache-operations.ps1 -Head 996bc9260baaba1715ed42c718edbf8c4d861c74 -RunId <新規 ID> -Only Smoke` を使う。分離 root、再観測、共有予算結果、記録 bytes、Editor の終了と復元を残す。

### Develop 取り込み後の動作確認

- 担当は新規 Codex session `/root/smoke`（`gpt-6.1-terra`）。固定実装は `996bc9260baaba1715ed42c718edbf8c4d861c74`。 `-Only Smoke`、run ID `s5c2-smoke-r3-int-20261229`、exit 0。最初の RunId は 32 字の上限を超え、起動前に拒否された。
- 専用 NTFS cache と表示 root が一致した。Refresh で観測は `Available`、時刻は `2026-12-28T16:22:02.7481488Z` から `2026-12-28T16:22:13.8551646Z` に進んだ。独立した操作結果欄は `Shared budget · Written`、実ファイル `budget.json` の `bytes` は 1,048,576。
- Editor の保持 handle は signal 済み、exit 0、強制終了なし。設定ファイルの元の不在と固定 checkout の HEAD・index・作業状態が復元された。期待との差・未実施項目はなし。原本の取得案内は §0。

### Revision 3 の実装と検証（develop 取り込み前）

- 担当は Codex（GPT-6 / OpenAI）の新規 session。clean HEAD、Draft PR #368、§0 の実装 base / head を照合した。revision 3 の凍結契約を別 PowerShell プロセスで取得し、bundle、manifest の契約ハッシュ、計画 commit と引継ぎ commit の §1〜§5（§5.1 を除く）を照合した。差し戻しと所見の原本も同じ経路で確認した。
- 共有予算更新・checkout の根の解除に token 必須の overload を追加した。別 handle と競合する待機、取得直後、record を再読して書込内容を確定した後に取消を受ける。書込開始後は既存の一時ファイル・原子的置換で確定する。1 引数 API、以前の例外・typed 結果、保存形式、取得・公開・lease の順を維持した。
- C1 の明示 cleanup は、item の安全確認から最初の物理変更まで取消を確認し、開始済みの staging group では構成要素の処理を閉じる。C2/C3 は、表示・受理・worker・完了で保存済み対象の世代を突き合わせ、無効になった対象の結果を外す。同一対象の Refresh 失敗時は窓と共有要約に観測時刻と stale を出す。C4 は利用記録全体と各 entry の利用時刻を別に表示する。
- C5 は既存製品 handler の確認、旧 Task の終端、旧 update callback の消費、その後の新窓の repaint を採る。Play Entry / GameView は実際に描画した要約を採り、Play route の生値を読戻して復元を確認する。E1 の初回実 Editor 実行は判定 C の担当。
- 既存の Runtime・Editor fixture に、取消前後の record bytes、通常取得、cleanup の全構成要素、世代往復、stale と利用記録を照合する対照を加えた。fixture の追加は計画時の行数見積もりを超えた。同じ cache と窓の fixture を再利用し、asmdef の参照を増やさず、凍結した停止点と観測点を既存の所有境界に置いた。
- T0 は contract-audit のエラー・警告 0 件、docs-audit のエラー 0 件・既存警告 8 件。差分検査と PowerShell driver の構文検査は通過した。
- T1 は Unity 6000.6.9f1 の EditMode、描画あり。§5 の起点と下記 revision 2 の追加 12 クラスに `ContentStagingReservationTests` を追加した。明示 cleanup が既存の staging census と生存判定を使うため。実行前後で固定実装 HEAD を確認した。XML は 901 件 Passed、失敗・スキップ・Inconclusive 0。既存 881 件と凍結必須 49 leaf の実行結果を照合した。Unity・runner は自然終了し、step は passed / exit 0、強制停止なし。
- 初回の限定 T1 は 899 件 Passed・2 件 Failed。対象確定前の host 拒否で観測欄を消す挙動と、別版の予算 fixture に必須項目が無かった点を修正して同じ filter で取り直した。初回の XML・ログと最終の実行を別々に収録した。
- 取り込み前の T0・T1 の取得案内は §0。未決の設計判断はなし。

### Revision 2 の記録

- 担当は Codex（GPT-6 / OpenAI）の別 session。旧 PC の worktree はこの PC に無いため、引継ぎ commit `d24a3cbc20c9f4f4c58c300603e987d20d133d52` で専用 worktree を復元した。clean HEAD、Draft PR #368 の head と状態ブロック、§0 の基点・凍結記録を照合した。
- 管理用観測は取得時と同じ OS transaction を 1 回試行し、操作結果とは独立した snapshot を返す。明示回収・Clear・Verify は初回に列挙した実体を項目ごとに再確認し、処理済みの結果と sweep 記録の成否を保持する。予算の初期化は同一 transaction で再読し、明示解除では対象 owner の行だけを外す。取得予約・公開・read/登録 lease の順序と既存公開口の契約を維持した。
- Delivery 窓は観測・操作・拒否を別欄に表示し、保存済み対象の確認と cache I/O を worker で行う。Play Entry と GameView は同じ観測要約を使う。旧窓への結果配送を閉じ、reload は cache worker のみを最大 5 秒待つ。NTFS の属性 handle は Unity 同梱 Mono の小試験でも確認し、限定 T1 では別 store の通常取得による回収と同一 path の置換を確認した。
- 共通の回収確定点を使うため、既存の最終単位の索引回収にも物理削除直後の log 通知を接続した。索引の削除区間は従来どおり。検証 probe は既存 Verification の方式で試験 seam に接続した。asmdef や friend 宣言の追加は無い。

### T0 と描画あり限定 T1

- T0 は `pwsh tools/contract-audit.ps1` がエラー 0、警告 0、`pwsh tools/docs-audit.ps1` がエラー 0、既存警告 7。`git diff --check` と Smoke / E1 ドライバーの PowerShell 構文検査を通過した。
- 最終 T1 は §5 の起点と下表の和集合（44 クラスを filter に指定）。Unity 6000.6.9f1 の `EditMode -WithGraphics` を `watch-unity-run.ps1` 経由で起動した。対象は `11e5b3fb1d255d2d447a106c9336fe304efac45f`。XML 873 Passed、failed/skip/inconclusive 0、凍結表の新規必須 leaf 23 件を全て実行。step は `passed` / exit 0、Unity は自然終了。最終実装 head との差分は Smoke/E1 の eval を組み立てる PowerShell ドライバーだけ。
- 初回の広めの試行は XML 882 Passed。XML 完成後の Unity 終了 stall が既知症状と一致したため、対象 PID を確認して停止し、`stall-note.json` を保存した。初回だけ追加した実 Content build / Play の統合 fixture 6 クラスは最終 T1 から外した。BuildContentDirectoryIntegrationTests、EditorSnapshotCandidateIntegrationTests、OverlayRegistrationIntegrationTests、PurposeBuildIndexIntegrationTests、RegisteredDirectoryRouteIntegrationTests、PublishedOriginAcquireIntegrationTests は全回帰側の対象。

| T1 追加クラス | 直接の影響 |
|---|---|
| ContentCachePlaceTests、ContentDeliveryFailureMatrixTests | cache の置き場、観測、回収、破損と失敗の分類 |
| ContentUnitLeasedAcquisitionTests、ContentUnitRecordCopyTests | read lease 下の回収拒否と、最後の単位を回収した時の索引・記録の写し |
| ContentHttpArtifactSourceTests、ContentManifestValidationTests、ContentPurposeIndexInstallTests | 変更した installer の通常確保・公開入口と失敗経路 |
| RegisteredDirectoryProviderTests、ContentPurposeIndexPublishTests | fixture の取得から登録までと、索引の写しを伴う install |
| ContentInstallTestOperationTests | Editor の取得の取消・終了と transaction の返却 |
| PlayHostAccessTests、PlayHostBindingTests | host の拒否、起動時回収、保存済み配送設定の読取 |

### 固定 head の Editor Smoke

- `-Only Smoke`、run ID `b-smoke-20261228-r2`、head `05567f67708a5d8bfd3f2c6627268809ffcd8088`。専用 NTFS cache を表示し、初回 paint で観測 `Available`、使用量 0、共有予算 `Missing`、checkout の fallback 16,777,216 bytes を得た。Refresh の後も同じ root で `Available` を得て、描画された観測時刻が `2026-12-28T11:00:36.7465525Z` から `2026-12-28T11:00:40.5239214Z` に進んだ。
- 予算操作後の別欄は `Operation result: Shared budget · Written`。観測欄は `Available`、共有予算 1,048,576 bytes。保存された `budget.json` は `version=1`、`bytes=1048576`。3 回とも反映世代と描画世代が一致した。Editor の保持 handle は signal、exit 0、強制終了なし。Harness は元の settings と checkout の復元を記録した。
- 初回 Smoke で PowerShell の自動変数との衝突により eval の生成が失敗した。ドライバーだけを直し、上の固定 head で取り直した。期待との差は修正後の Smoke では観測されなかった。
- 未実施は発見 C、独立実装レビュー、判定 C の E1・誤実装 patch、証拠の監査、全回帰ゲート。E1 の別 PID・実 reload・Source Play の GameView 描画は初回が判定 C の担当。原本と取得案内の状態は §0。

### 外部実装レビュー 1 巡目の対応

- 2026-12-28 11:34 UTC 受領。Claude Code が PR head `5a1a068b5ae2891ac82bc48b7146441675540527`（修正前の実装 head `05567f67708a5d8bfd3f2c6627268809ffcd8088`）を読んだ所見。阻害 4 件と非阻害 5 件を凍結 revision 2 の範囲で採用した。修正差分の再確認は下記の 2 巡目。発見 C と独立実装レビューは未実施。[外部実装レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368#pullrequestreview-6529790292)

| 指摘 | 対応 | PR コメント |
|---|---|---|
| I1 | 同定できない installed 直下のファイルは `Undetermined` として残す。実体を残したまま rename が不成立になる経路も確認する。 | [I1](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368#discussion_r5073419568) |
| I2 | 変更操作の受理時に前回の観測を stale にする。部分取消や閉窓でも、操作結果と前回の観測の鮮度を別に扱う。 | [I2](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368#discussion_r5073419580) |
| I3 | 保存済みの解決後 root と checkout 予算が変わった時だけ設定世代を進める。Prepare の保存と重なっても同じ対象の結果を反映する。 | [I3](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368#discussion_r5073419583) |
| I4 | 通常取得と自動修理の各 log sink で transaction と削除 lease の再取得を確認する。明示操作の rename 不成立と、他 owner の行の全項目も検証する。 | [I4](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368#discussion_r5073419592) |
| N1 | 根の読取失敗を理由に示す。rename 前の取消を、実体の置換と区別する。 | [N1](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368#discussion_r5073419622) |
| N2 | 最後の観測が Busy でも保護済みの根を返す。観測と操作から得た同じ種類・path の保持者は一行にまとめる。 | [N2](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368#discussion_r5073419628) |
| N3 | 片付けの領域と項目ごとに読取失敗の理由を残し、独立した領域の処理を続ける。 | [N3](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368#discussion_r5073419638) |
| N4 | 列挙後に公開を終えた予約を保持者から外す。予約の再読取ができない時は理由を残す。 | [N4](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368#discussion_r5073419649) |
| N5 | Play Entry と GameView が共通の source から cache 観測を読み、同じ stale の値を表示することをテストする。 | [N5](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368#discussion_r5073419656) |

#### 修正後の再検証

- T0 の `contract-audit` はエラー・警告 0、`docs-audit` はエラー 0、既存警告 7。`git diff --check` は通過。
- 同じ固定実装 head `ed88b778e5ebf1e84d36f085d91ebfefc2f34de8` で、Unity 6000.6.9f1 の描画あり限定 EditMode を実行した。§5 の起点と上表の追加 12 クラスの和集合を再使用した。8 件の回帰 leaf は既存の `ContentCacheOperationTests`、`CacheWindowTests`、`PlayStateViewTests` に追加した。XML は 881 Passed、failed / skipped / inconclusive 0。必須の新規 23 件・既存 12 件と今回追加の 8 件を実行済み `Passed` として照合した。watch・runner・step は exit 0、`stepStatus=passed`、`forcedStop=false`。
- Editor Smoke は同じ head の `-Only Smoke`、run ID `b-review-r1-smoke-1228`。分離した NTFS root と表示 root が一致した。初回表示は `Available`、使用量 0、`Shared budget: Missing`、checkout fallback `16777216 bytes`。Refresh で観測時刻が `2026-12-28T11:58:40.6927731Z` から `2026-12-28T11:58:50.9845045Z` に進んだ。
- 予算更新後の操作欄は `Operation result: Shared budget · Written`、観測欄は `Available` と `Shared budget: 1048576 bytes`。`budget.json` は `version=1`、`bytes=1048576`。反映世代と描画世代は open、refresh、budget の順に 1、2、4 で一致。Editor は `signaled=true`、`exitCode=0`、`forced=false`、driver は設定復元と checkout の in-use 解除を記録した。期待との差は観測されなかった。
- 誤実装 patch、E1 と全回帰ゲートは後続担当に引き継ぐ。再検証の raw evidence は §0 の `phase-b-review-r1.json` から取得する。

### 外部実装レビュー 2 巡目と Phase C への固定

- 2026-12-28 12:35 UTC 受領。Claude Code が PR head `aed6042a4b333e016f6fe05ba5621515584ae5c7` の修正差分を再確認した。1 巡目の阻害 4 件は解消し、新規阻害は 0 件。[外部実装レビュー 2 巡目](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368#pullrequestreview-6530410964)
- R2-1 は後続の表示改善へ送る。最終観測の `set/revision` と操作行の `staging/<guid>` が同じ live 予約を別のキーで表すと、操作の保持者に 2 行出る。観測の予約 bytes と回収の判断は、それぞれの測定値から得る。[R2-1](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368#discussion_r5073924593)
- R2-2 は後続の表示改善へ送る。列挙後に消えた entry は `Undetermined` で削除を見送り、理由が `The entry cannot be identified.` になりうる。そこから作る `Unknown` の保持者行は操作時の未確定を表し、使用量への加算はない。改善時は実体の欠落と読取失敗を区別できる観測が要る。[R2-2](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368#discussion_r5073924604)
- owner の指示で、実装 head `ed88b778e5ebf1e84d36f085d91ebfefc2f34de8` を Phase C の開始入力として固定する。2 巡目は記録のみの更新で、同じ実装 head の限定 T1 と Editor Smoke の原本を §0 の案内から取得できる。Phase C の必須検証と証拠の監査は後続担当が行う。

## 7. Phase C

### E1 時刻照合修正の差分レビューと E1 の再取得

- 発見 C `/root/discovery`（`gpt-6.1-terra`）と C′ `/root/implementation_review`（`gpt-6-luna`）は固定 `b5a4e0aa370d0bdc68a9ef1948f319a286833214` をそれぞれ確認し、修正差分の阻害指摘は 0 件。時刻の JSON 解析 2 箇所だけが変わり、Unity の入力と Smoke の判定条件は同じ。Phase B の限定 T1 と Smoke は実行時 head `2ba96be4` の原本を使う。
- 判定 C（別 Codex session）の `s5c2-e1-r3-b5a4e0aa` は exit 0。Play Entry と GameView の実描画で、最新観測の root・時刻・世代と行が一致した。リロード時の待機上限、旧結果の非配送、transaction と revision の lease の再取得・返却、通常取得による tombstone の回復を採取した。Editor と helper は保持 handle が signal、exit 0、強制終了なし。Play route の読戻しは開始前と一致し、配送設定と checkout の復元を確認した。原本は §0。
### Revision 3 の判定 C

- 対象は `b5a4e0aa370d0bdc68a9ef1948f319a286833214`。Unity 6000.6.9f1、描画あり EditMode、§5 と §6 の追加を合わせた 45 クラスで 903 Passed、failed・skipped・Inconclusive 0。XML で凍結必須 49 と修正対照 2 の実行を確認。step は passed / exit 0、Unity と runner は自然終了した。初回の 44 クラスの採取には既存の追加 `ContentStagingReservationTests` 4 件が含まれていなかったため、判定には 45 クラスを一括実行した原本を使った。
- 誤実装 patch 10 種の指定 leaf 13 件が意図した assertion で失敗した。M3b は同じ呼出の read lease 解放後に行われる 2 箇所の世代照合を外し、取消確認、stamp の返却、再 hash を保った。M8 は staging と tombstone の実ファイル保持で判定した。各 run は自然終了し、隔離 checkout の差分を戻した。実行と patch の原本は §0 の案内に固定した。
- 初回の M6 は、閉じた旧窓側の assertion で先に失敗した。C′ の指摘を受け、同じ root に開いた新窓を配送先に選ぶ対照に修正し、固定 head を保って M6 だけを再取得した。XML は 13 件中 12 Passed、指定の新窓側の assertion で 1 Failed。Unity はテスト失敗による exit 2 で自然終了し、元の checkout を復元した。他の 9 対照、限定 run、E1 は同じ head の元の原本を使う。
- `b5a4e0aa` は再取得した M6 を含めて判定 C が GO、C′ の再監査に未解決の阻害なし。全回帰ゲートとテスト修正後の判定は下記。

### 全回帰ゲートの初回

- 不成立（`8be49d9c9411330816fe46ca1400e5dddd1a5754`）。`pwsh -NoProfile -File tools/Harness/run-regression-gate.ps1 -OutputRoot <証拠出力先>`。描画あり、空 filter、Unity 6000.6.9f1。XML は 5,584 total / 5,512 Passed / 4 Failed / 68 skipped / Inconclusive 0、root は `Failed(Child)`。step は failed / exit 1、`REGRESSION_WATCH_EXIT=0`。実行は約 40 分 47 秒。attempt `dfbb51e0-cbc4-4019-8f6c-6767d67f883c`。
- XML 完成後の終了停滞で、見張りが実行対象を確認して停止した。`stopConfirmed` と `runnerExitedAfterStop` は true。failure は「失敗したテストがあります」と「XML root result が Passed ではありません」の 2 行。終了の原記録と計時を §0 に固定した。
- 失敗は全件 `ContentSceneLoadWidthTests` の `MeasuredSceneLoadGateTests.Ends`（600 yield）にあり、各テストは 0.05〜0.08 秒で失敗した。絞った描画あり EditMode は、同じ head と `develop/823dcc0a` のいずれでも 19 件中 3 Failed。該当 3 leaf の完全名、message、stack は一致した。実行範囲の狭い比較では残る 1 leaf は両 head で Passed。Scene ロードの製品経路に手を入れず、失敗した test が継続の到着を待つよう B で修正した。

### Revision 3 の外部実装レビュー

- 2026-12-28 22:44 UTC 受領。Claude Code が PR head `496235d5b3cd8ab274bb7c319bec82ef2cbca7ae`（実装 head `b5a4e0aa370d0bdc68a9ef1948f319a286833214`）を確認した。阻害 0 件、非阻害 3 件。[外部レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368#pullrequestreview-6537474101)
- R4-1 は受理時の A→B→A の追加対照を後続入力にする。製品の受理は `Target.Same` で世代を比較し、凍結した受理側・worker 側の対照は成立した。追加対照では確認 callback 内で A に戻し、store 呼出 0、根の bytes、開始しなかった旨の表示を確かめる。
- R4-2 は上記の M3b の patch と XML で確認済み。R4-3 は表示改善の後続入力にする。同一性を判定できない対象を `Undetermined` として保全する契約は成立した。表示では receipt の再読失敗の理由と、読めた receipt の差異を区別できるようにする。

- 2026-12-28 22:53 UTC に Claude Code の修正記録レビューを受領。対象 PR head は `bcc0259e786092cd910e060169e59eec60f8e292`。阻害 0 件。R5-1 は §9 で後続 4 件の移し先を指定し、R5-2 は revision 2 当時の判定状態を見出しで区切った。[追加レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368#pullrequestreview-6537547798)

### Revision 3 判定 C の 2 回目の E1（不成立）

- 判定 `/root/judgment`（`gpt-6.1-terra`）、head `2ba96be4da43cf74379623efb8ad96481477e13f`、run `s5c2-e1-r3-2ba96be4`。Source Play と製品 Refresh の Available 描画まで到達した。Play Entry と GameView を照合する条件式で PowerShell が ISO 時刻を DateTime に変換し、`String.Contains` が overload を決められず停止した。後続の実描画照合と reload 対照の採取は未成立。
- 自分の Editor と helper は自然終了し、checkout と配送設定を復元。Play route は終了と読戻しを採り、開始前後とも未設定と一致した。判定 C は E1 証拠の欠測で NO-GO。driver の時刻照合を B 適応で修正する。限定判定 run、誤実装 patch、証拠監査、全回帰は未実施。

### E1 検証経路の修正差分レビュー

- 発見 C `/root/discovery`（`gpt-6.1-terra`）と C′ `/root/implementation_review`（`gpt-6-luna`）は `2ba96be4da43cf74379623efb8ad96481477e13f` の修正差分を別々に確認した。所見を確定して突き合わせ、新規阻害なし。独立レビューは同じ OpenAI 系列で、別 session・固定盲検入力。実 Editor での観測と合否は判定 C で確認する。証拠の監査と全回帰は未実施。

### Revision 3 判定 C の初回 E1（不成立）

- 判定担当 `/root/judgment`（`gpt-6.1-terra`）。固定実装 `f268597bd73cde9b65eb5e96a721af9c715523c5`、run `s5c2-e1-r3-f268597b`、driver exit 1。Source Play 入場後、初回描画の観測が Busy だった。driver は Refresh を送る前に Available を待ったため、Play Entry と GameView の同じ観測の描画および後続の reload 対照を採れなかった。
- Editor と helper は保持 handle が signal、exit 0、強制なし。配送設定と checkout は復元した。Play 終了のログ待ちの例外が最初の失敗を隠し、Play route の復元・読戻しには到達していない。開始前の保存値の原本は未設定。
- E1 の欠測により判定 C は NO-GO。凍結条件内で検証経路を Phase B に戻す。限定判定 run と誤実装 patch は未実施。証拠の監査と全回帰は未実施。原本と判定所見は §0 の別案内。

### Revision 3 修正差分の確認

- 発見 C（`/root/discovery`、`gpt-6.1-terra`）は `f268597bd73cde9b65eb5e96a721af9c715523c5` で前巡の AC2 と M2/M3a/M3b の観測経路を静的に閉鎖し、新規阻害なし。M3b は同一呼出の read lease 解放後の世代判定だけを mutation で省き、他の安全確認、資源の返却・記録と再 hash を維持する。各名指し assertion の実測は判定 C が担う。
- 発見 C と独立実装レビューの修正差分所見を別々に確定して突き合わせ、未解決の阻害はなし。判定 C、証拠の監査、全回帰は未実施。所見原本は §0。

### Revision 3 統合後の発見 C（Phase B へ差し戻し）

- `996bc9260baaba1715ed42c718edbf8c4d861c74` を発見 C（`/root/discovery`、`gpt-6.1-terra`）と C′ が同じ固定入力で別々に読んだ。両記録を確定後に突き合わせた。発見 C は構造適合を確認し、contract-audit のエラーと警告は 0。次の 2 群を未解決の阻害として Phase B に戻す。
- AC2 / I1。明示 Trim・Evict は初回 receipt を後続 transaction の分類に用い、最終 receipt の照合は target と digest を見る。同じディレクトリで install 時刻が変わると、古い利用行を適用して現在の根の保護を誤る経路がある。固定の候補集合・同一性の保護の下、現在の receipt と分類の依存を確認する。
- §5 の M2・M3a・M3b。誤りで実体が消えた場合、実体保持の assertion に達する前に結果型の assertion が失敗する。凍結した名指し leaf と誤りの内容を保ち、実体の不在が最初に観測できるよう検証経路を修正する。M3b は post-read の世代照合を除いたときの到達経路も再確認する。
- 分類は B 適応。根拠と固定所見は §0 の取得案内。判定 C と全回帰は未実施。

### Revision 2 当時の発見 C と差し戻し

- 発見 C: 初回完了。対象は revision 2 の実装 head `ed88b778e5ebf1e84d36f085d91ebfefc2f34de8`。revision 3 の修正差分は確認待ち。構造は概ね責務マップに沿い、asmdef の参照追加はない。T0 の `contract-audit` はエラー・警告 0。発見 C と独立レビューの全所見を確定後に突き合わせた。
- revision 2 の阻害所見（revision 3 の実装結果は §6、修正差分の確認は後続担当）:
  - C1（AC6/I3）: 明示 cleanup が再判定中の取消後に削除を開始できる。共有予算更新と根の解除も、transaction 待機中に取消されてから保持 handle が解放されると記録を書き換えうる。`ContentCacheStore.Reclaim.cs:176–197`、`ContentCacheStore.Cleanup.cs:158–239`、`ContentCacheStore.Retention.cs:124–155,232–243`、`CacheWindowController.cs:171–185`。
  - C2（AC4/AC6/I3）: 表示時の対象と設定世代が受理時に結び付かず、保存先 A → B → A の間に旧確認で操作できる。無効化後にも旧 root の書込結果が残る。`CacheWindowController.cs:89–137,171–185`。
  - C3（AC1/AC6）: 同じ root を開き直して初回 Refresh が Busy の時、共有要約が以前の観測を stale 表示なしで返す。`CacheWindowController.cs:147–158,225–238`。
  - C4（AC1/I2）: 利用記録の未記録・破損・読取不能・別版が同じ表示になる。`ContentCacheStore.Retention.cs:372–379`、`ContentCacheStore.Observation.cs:117–121`。
  - C5（凍結 §5 E1、AC3/AC6）: E1 が Clear の確認分岐を通らない。再オープンも旧 worker の完了が配送され得る時点より後に新窓を観測したことを保証できない。`tools/s5c2-cache-operations.ps1:226–231,252–264`、`CacheOperationProbe.cs:116–128,181–187`。
- 差し戻し: 初回は B 適応として割り振った。C1 の予算と根の書込で、既存の公開入口とアセンブリ契約では取消を Runtime の書込に渡せず、Phase A に切り替えた。同じ実装 head を保持。B が保全した途中の差分は未適用。決定根拠と次の計画への入力は §0 の取得案内に記録した。
- 当時の後続入力は大規模 cache の transaction 保持時間、構造整理、外部レビュー第2巡の表示改善 2 件。現在の移送先と revision 3 の追加入力は §9。
- 判定 C: 未実施。判定用の描画あり限定 T1、誤実装 patch M1〜M8（M3 と M7 は a/b）、実 Editor E1 は後続担当が実行する。Phase B の限定 T1 と revision 2 の Smoke は §6 に記録。
- 全回帰ゲート: 未実施。
- 担当: 進行・発見 C は Codex / GPT-6 / OpenAI の別 session。差し戻し調査は別の Phase B session。

### Scene 幅テスト修正のレビューと判定入力

- `70c315cf` の修正差分を発見 C と独立実装レビューが別々に確認した。固定差分に阻害の指摘はない。変更は `ContentSceneLoadWidthTests.cs` の失敗テストと、そのテスト内だけの完了待機 helper。19 case の名前・assertion と共有 fixture を維持した。元の全回帰の失敗集合はこのクラスだけで、同条件の絞ったゲートで XML を照合する範囲に収まる。
- 旧 head `b5a4e0aa` から新 head `70c315cf` の `D` は `unity/Assets/OneStarMaker/Tests/AssetManagement/ContentSceneLoadWidthTests.cs` のみ。判定用限定 run は新 head で取得する。E1 は製品と driver、設定・fixture の入力に差分が無いので旧 head の原本を使う。
- 次のすべての patch は旧 head で取った原本を再利用する。patch が触る製品 file、名指しの test と入力、runner の差分は無く、修正理由は AssetManagement の別クラスの待機だけ。各 patch の受け入れ条件には届かない。

| patch | 条件 | 実行 head | 扱い |
|---|---|---|---|
| M1 | AC1 | `b5a4e0aa` | 再利用 |
| M2 | AC2 | `b5a4e0aa` | 再利用 |
| M3a | AC3 | `b5a4e0aa` | 再利用 |
| M3b | AC3 | `b5a4e0aa` | 再利用 |
| M4 | AC4 | `b5a4e0aa` | 再利用 |
| M5 | AC5 | `b5a4e0aa` | 再利用 |
| M6（再取得） | AC6 | `b5a4e0aa` | 再利用 |
| M7a | AC4 / AC6 | `b5a4e0aa` | 再利用 |
| M7b | AC4 / AC6 | `b5a4e0aa` | 再利用 |
| M8 | AC3 / AC6 | `b5a4e0aa` | 再利用 |

### 修正後の判定と全回帰ゲート

- `70c315cf` の描画あり限定 45 クラスは 903 Passed、failed / skipped / Inconclusive 0。凍結必須 49 と追加対照 2 は前 head の原本と同じ完全名で全件通過した。step passed / exit 0、Unity と runner は自然終了。修正差分の再監査を突き合わせ、旧 head の E1 と 10 対照を再利用した。判定 C は GO。
- 全回帰ゲートは通過（全件 `8be49d9c9411330816fe46ca1400e5dddd1a5754` + 絞った run `70c315cf9d65ca873b6649ea5be2b43a501e13c4`）。描画あり EditMode、同じ Unity 6000.6.9f1。絞った `OneStarMaker.Tests.AssetManagement.ContentSceneLoadWidthTests` は 19 Passed、failed / skipped / Inconclusive 0。watcher 0、step passed / exit 0、Unity exit 0 の自然終了。runner の実行は約 26 秒。
- 全件からの差分は文書と失敗したテストクラスの待機だけ。元の全件で当該クラスの Passed はすべて同名で Passed のまま、Failed 4 件も同名で Passed。旧全件の終了確認と計時、絞った run の原本は §0 の案内に置く。owner の指示に従い、全件の採取 1 回と、失敗クラスの再検証 1 回を採用した。

## 8. Phase C'

### Scene 幅テスト修正後の再監査

- `70c315cf` の再監査は PASS、阻害なし。前巡の独立した監査担当が自身の旧監査、固定修正差分と新しい限定 run の原本から確認した。903 完全名の一致、凍結 leaf、自然終了を確認し、旧 head の E1 と 10 対照の再利用を認めた。所見は Phase D で本票と固定する。

### Revision 3 の独立証拠監査

- 完了・PASS。実装・判定から隔離した Codex / GPT-6 系の新規 session が凍結契約、固定差分、限定 run・対照・E1 の原本を別 PowerShell で取得し照合した。判定、発見、外部レビューの所見は共有せず、再監査は同じ監査担当が自身の前巡所見と M6 の原本だけから確認した。初回の AC6/M6 の阻害は解消した。同系列の共通の盲点は残りうる。
- 通常 Verify 直後の専用ディスク一覧は収録されていない。操作前の実体、直後の型付き結果と描画、Runtime 確定行、後続の実ファイル一覧を突き合わせて判断した。監査の初回・再確認の所見は §0 の案内に固定した。

### E1 時刻照合修正の独立実装レビュー

- 完了（対象 `b5a4e0aa370d0bdc68a9ef1948f319a286833214`）。前巡の C′ 担当が、発見 C と隔離した同じ blind session で固定契約、修正差分、Smoke 原本を確認した。阻害なし。旧 T1 の原本は今回の再取得に失敗し、既読だった前巡の記録が参照された。今回の判定用限定 run と証拠監査は別工程。

### Revision 3 修正差分の独立実装レビュー

- 完了（対象 `f268597bd73cde9b65eb5e96a721af9c715523c5`）。前巡の C′ 担当 `/root/implementation_review`（`gpt-6-luna`）が凍結契約、固定全差分と修正差分、T0・T1・Smoke を取得し、修正の影響経路を盲検で確認。阻害なし。発見 C・実装とは別 session、同じ OpenAI 系列。証拠の監査は未実施。

### Revision 3 統合後の独立実装レビュー

- 独立レビューは完了（対象実装 `996bc9260baaba1715ed42c718edbf8c4d861c74`）。`/root/implementation_review`（`gpt-6-luna`）が新規の blind session で凍結契約、完全差分、T0/T1・Smoke 原本を別プロセスで取得し、閲覧した。担当の阻害指摘はなし。PR、可変 HANDOFF、他担当の所見の共有なし。同じ OpenAI 系列のため共通の盲点はありうる。原本は §0 の所見案内。
- 証拠の監査は未実施。

- 独立レビュー: revision 2 の初回は完了（実装 head `ed88b778e5ebf1e84d36f085d91ebfefc2f34de8`）。revision 3 の修正差分は確認待ち。23点の manifest と固定入力を照合。残る所見は §7 に統合し、単独の所見は `phase-c-findings-r1.json` に保存した。
- 証拠の監査: 未実施。
- 独立性: Codex / GPT-6 / OpenAI の新規 session。PR、可変 HANDOFF、外部レビューと発見 C の所見を渡さず、凍結契約、全実装差分と所見を除いた結果・原本から確認した。Phase A/B/C と同系列で、共通の盲点があり得る。

## 9. Phase D

全回帰ゲート通過。証拠の保存・取得・引渡しを確認してから harvest、削除、task 終了を行う。

- HANDOFF を削除する前に、現在の Trim / Evict が候補ごとに `MeasureManagedUsage()` で使用量を再計測する事実と、大規模 cache での transaction 保持時間の計測・短縮の課題を [Play Content Resolution program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §10 の (bn) に移す。
- R4-1 は [S5 program §8](EDITOR_WORKFLOW_PROGRAM.md#8-未確認) の S5-d の追加テスト入力に移す。確認 callback 内で A→B→A と保存し、旧確認の承認で store を呼ばず、根の bytes を保ち、開始しなかった旨を表示することを確かめる。
- R4-3 は同節の配信窓の表示改善に移す。receipt の再読失敗理由と、読めた receipt が列挙時から変わった場合を区別する。
- R2-1 は同節の配信窓の表示改善に移す。確認済みの予約保持者が一覧で重複して見える場合の表示を整理する。
- R2-2 は同節の配信窓の表示改善に移す。列挙後に消えた entry の見送り理由を、同じ場所に別の実体が入った場合と区別する。
