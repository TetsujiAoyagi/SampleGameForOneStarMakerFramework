# 全回帰ゲートの時間分析を自動で残す

## 0. メタデータ

- type: `slice`
- status: `A`、revision 1（A3 統合案、未凍結）
- task: `regression-gate-timing`
- branch: `codex/regression-gate-timing`
- implementation base commit: `da0104c6bbd89929097a1589d6d2b3a8c84070d4`
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: `normal`。watcher/runner の後段から読む診断。Unity の suite、process の所有権、gate の合否に触れない。
- owner: root
- created: 2026-12-27
- expires: 2027-02-28 または Phase D で harvest
- harvest to: [Harness の利用手順](../../tools/Harness/README.md)、[全回帰ゲートの運用](../../.agents/skills/osm-workflow/references/flow.md#全回帰ゲート)、[K 系列への引渡し](VERIFICATION_LAYERS_PROGRAM.md#8-成立の判断)
- Phase A snapshot / Phase B result snapshot / 判定 evidence / C' blind bundle: 未生成。tracked HANDOFF 方式を使用。
- 引継ぎ票: Phase A3 の外部計画レビュー。Draft PR の同じ head で §1〜§5.1 を確認する。Phase B の着手は外部計画レビュー収束と owner の凍結承認後。

## 1. 目的と対象外

- 目的: 全回帰ゲートを1回流すごとに時間分析を自動で残し、K系列の担当AIが、どの待ちやテストに手を付けると全回帰の実時間を削れそうかを、後から原記録まで辿って判断できるようにする。
- 利用者: 全回帰ゲートを実行する検証担当と、次の短縮施策を選び効果を確認するK系列の担当AI。
- 対象外: テストの選別・並列化・高速化、合否と stall 例外の改訂、明示承認済みの旧ゲートの再凍結、既存 run の一括移行、別 PC の履歴共有、DebugStudio/Elastic の取込・UI。K3/K4/K6 の原因の切り分けや V4 の選別条件は [検証の層 §6.3](VERIFICATION_LAYERS_PROGRAM.md#63-v2v5-と-r1-の範囲各-a1-への入力) に送る。

### 現況と保存先

- K5 は watcher の終了待ちを短縮済み。K2（PR #360）の全回帰は runner 2,432.064 秒、XML root 2,222.1878327 秒、6,048 件、描画あり。既知の終了 stall を確認して停止した。同 PR の限定計測の短縮量を全回帰の削減量へ転用できない。[K5/K2 の正本](VERIFICATION_LAYERS_PROGRAM.md#8-成立の判断)
- 現在の runner は `step.json` に runner/process の時間、XML の root 時刻・duration と結果を保存する。slot は `run-slot.json`、終了観測は `watch-summary.json` と `launcher.json`、停止時は `stall-note.json`。XML は assembly / fixture / leaf の時間を含む。保存済みの2026-12-20の描画あり run（4,509件）で同じ構造を確認した。時刻・個別計測が足りず試行同士を比較できなかった事例もある。[Unity テスト計測調査](UNITY_TEST_TIMING_STUDY.md)
- その旧 run を読み取り専用で照合した。runner 3,483.732 秒、slot 0.288 秒、Unity 起動から XML 開始の表示差 62.49 秒、XML root 3,246.8847604 秒、XML 終了から Unity 終了確認までの表示差 170.52 秒（強制停止あり）。step の GUID、raw XML/log の合成 hash、watcher と launcher の PID/exit は一致した。K2以前の実行であり、このスライスでは出力形式の確認にだけ使う。
- 同じ XML の leaf 27 件の完全名に、URL または絶対パスに見える文字列があった。分析 JSON の表示名は assembly 名・型名・メソッド名から作り、パラメーターを含む完全名は原 XML に保持する。分析からの照合には完全名を含むキーの SHA-256 と実行内の出現順を使う。
- **提案は Harness で集計し、原本は同じ全回帰 Evidence に、比較用 JSON は同一ユーザーの worktree 外に置く。** Artifact Storage の既存 bundle に原本と同じ回の分析を収録する。受渡しと改ざん検知を既存の stage/fetch に任せ、AI は直近の分析を作業 checkout や task の横断検索なしで読める。task 終了から30日で原本の保持が満了しうる。比較に必要な数値と由来だけを残す JSON は独立して読める。原本が満了した回は二次資料として扱う。[Evidence 保存規約](../../.agents/skills/osm-workflow/references/review-evidence.md#保存先とリモートへの配布)
- Artifact Storage 単独は保存箇所が一つになる。現行の task 単位の取得と満了では、後続が全 run の一覧と元の分析値を保って読む用途が弱い。DebugStudio はゲームから届く Telemetry の収集・取込・表示を持つ。同じ分析を載せると viewer と運用面を増やす。担当 AI は file を直接読めるので、表示の必要が出た時に同じ JSON を読む口を検討する。

| 操作 | 検証／分析の時に選ぶもの | 自動で決まるものと理由 |
|---|---|---|
| 全回帰を起動 | 対象の最終 head が入った checkout と空の証拠出力ルート。短い checkout 外の位置か既存の ignore 済み `TestResults/` 配下を使うと、raw が終了時の Git 状態に混ざらない | Harness が描画あり・全 EditMode、run ID、原本の所在、計時、保存名を決める。計時オプションやタグの手入力は要らない。 |
| 保存・引渡し | 既存の全回帰 bundle に収録する非秘密ファイルの確認 | 同じ run の原本と分析を既存の一回の stage/fetch で扱う。分析専用のアップロード操作は要らない。 |
| K の候補を調べる | 担当 AI が対象の head または run、比較相手と着目する時間を選ぶ | 定位置の JSON から PowerShell で一覧・抽出できる。原本が必要な時はその run の既存取得案内を使う。常時の人間操作は不要。 |

## 2. 意思決定と受け入れ境界

**問い** 通常の全回帰一回で、K の優先順位と次の同条件比較に使える結果と時間が、他 run と混ざらず後から取り出せるか。

### 進める最低条件

- **I1（不変）** 分析の失敗や保存先の不在で、実行した Unity の回数、選択、描画、watcher の exit、runner/step/XML・終了の判定が変わらない。崩れうる経路は gate の新入口で追加起動・別引数・失敗の上書きをする、writer が停止や slot に接続する、watcher の exit 0 を gate 合格にすること。探索は `flow.md`、runner と watcher の起動・末尾・slot を対象とした。実機の新入口は C の既定全回帰で初めて使う。
- **I2（不変）** 別 invocation の計測、欠測、強制・未確認終了を、同じ正常な run の観測や短縮額として出さない。崩れうる経路は watcher の唯一の子 directory からの推定、step の head 欠落、slot の invocation ID 欠落、標本ごとの時計差、`xmlCompletedAt` を実際の書込完了とする解釈、XML suite と leaf の二重加算。runner の出力、watcher の summary、XML の実例まで調べた。旧 bundle 全種類の同定は今回の境界外。
- **S1（成立）** 一回の gate が、全体の費用、テスト前後の待ち、重い assembly/fixture/leaf を追跡できる JSON を作る。
- **S2（成立）** 別 worktree の AI が、task や checkout を移った後も JSON から run と条件を選べる。raw の保持中に既存 Evidence を取得して照合できる。

| 条件 | 受け入れ条件 |
|---|---|
| AC1（I1） | `pwsh -NoProfile -File tools/Harness/run-regression-gate.ps1 -OutputRoot <空の証拠出力先>` は同じ絶対 `OutputRoot` のまま、同一 checkout の watcher を `-WithGraphics`・空 filter・EditMode で一回呼ぶ。分析は watcher 復帰後だけ行う。0・1・2〜6を含む子の実 exit を透過し、集計・保存の状態と所要時間は別の `REGRESSION_TIMING` 行に出す。summary を作る前に watcher が失敗した場合も exit を透過する。launcher と runner の実 exit は raw のものを使う。通常の全回帰の pass/fail、既知 stall の例外、描画なし25件 Inconclusive の owner 記録と追加異常の扱いは現行契約どおり。旧計画の明示コマンド、限定再試行、通常 `run-tests.ps1` および通常 watcher の入口も従来通り有効。 |
| AC2（I2, S1） | 起動前と watcher 復帰後に attempt UUID、checkout の Git HEAD、clean/dirty/unknown、UTC 境界を記録する。比較候補には両端で一致した clean head を要求する。短い途中変更を両端の観測だけで否定できないため、検証担当は現行規則どおり最終 head の固定 checkout を run 中に変更しない。終了側はこの子 pwsh の唯一の `WATCH_SUMMARY` の内容、実 exit と raw summary を突き合わせる。XML/log の hash は `UnityTestOutput` と同じ決め方で step と照合する。さらに summary の root/子 directory と唯一の `UNITY_TEST_RESULT` marker、step の invocationId と子名、`launcher.json` の `exited`・正の runner PID・整数の runner exit と summary の launcher 終了・state/exit を突き合わせる。summary の runner PID が取得済みなら一致が必要で、未捕捉なら launcher の PID を出所とする。`run-slot.json` は同じ子の出力から読み、既存 reader の結果と summary の観測が一致する項目だけ採用。絶対 path は収録時の関係を検証する資料。fetch 後は同じ相対配置の検証済みコピーだけを読む。違う root、重複 marker、hash 不一致、dirty/different/unknown head、途中の出力や欠落は理由付きで比較候補外。欠測は `null`。終了未確認の途中 XML は集計しない。watcher が記録した停止は終了確認済みの場合も自然終了群に混ぜない。 |
| AC3（I2, S1） | `schemaVersion`、attempt ID、runner invocation、対象 head、時刻、描画、platform、実行 Unity の版（取得できなければ理由付き `null`）、テスト総数・結果別件数、wrapper 開始時点での Library の有無、他 Editor/slot 設定の観測値、終了クラスを持つ。秒単位で (1) watcher の `startedAt`→`endedAt`、(2) step の runner 計時、(3) slot 待ち、(4) runner が観測した Unity process 所要、(5) process 開始→XML root start、(6) XML root duration、(7) XML root end→process 終了確認、(8) process 終了確認→watcher の `endedAt` を記録する。`endedAt` は summary 構築時で、再集計の時刻を含めない。既存の記録で区切れない残りは `(4) - (6)` を **XML 区間外の差** として表示し、内訳未知とする。(4) と、秒精度の XML 時刻を含む (5)/(7) との足し算で総時間を復元しない。負値・順序矛盾は理由付き欠測とし、`xmlCompletedAt` は poll で閉じタグを見た時刻としてのみ記載する。pre-test を import/compile と断定しない。assembly/fixture は suite 自身の wall duration と、実施 leaf の合計・件数を別々に出す。最長20 leaf は `duration` 降順、同値は assembly/fullname/実行内の出現順で決める。未実施 leaf・欠測を 0 にしない。suite と leaf の累積を gate wall time や短縮可能額として扱わない。 |
| AC4（S2, I2） | `UserProfile` Known Folder 直下 `OneStarMaker/RegressionTiming/v1/<attemptId>.json` に自己完結した要約を一時ファイルから衝突せず確定する。同時 run や読み手は他の record を上書きせず半書きの JSON を拾わない。raw 側にも同じ JSON を置き、その run の原本（開始/復帰記録、step、XML、log、runner stdout、slot、launcher、watch-summary、停止時の note）と既存 Evidence にまとめる。履歴は原本の複製、reference、資格情報、絶対 path、ログ本文や任意の引数列を保存せず、attempt ID・対象 SHA・原本の相対名と hash で辿る。保存担当は既存の全回帰 Evidence 取得案内一件を `OneStarMaker/handoff-guides/regression-timing/<attemptId>.md` に置く。§7 / 引継ぎでは attempt ID と案内の確認状態を伝える。原本が見つからなければ `取得未確認` または失効の理由を出す。履歴の保持に原本の保持延長を連動させない。初版の履歴保持は同一 PC の作業領域の管理に従い、自動期限切れを持たない。完成した同じ run の分析は `measure-regression-gate.ps1 -OutputRoot <その run の root> [-AttemptId <通知された ID>]` で再集計できる。raw 起点の記録を優先し、raw への転記失敗時だけ private 側の残存記録を使う。どちらにも開始・復帰の記録が揃わなければ欠測として扱う。同じ入力からは同一内容の履歴が得られ、異なる確定済み内容への上書きを拒む。別 root の fetch copy からの再分析でも以前の checkout を開かない。 |
| AC5（S2, I2） | Harness README に head/attempt で探す例、条件で揃えて比較する例、raw の照合例を載せる。自然終了の正常な結果同士で、同一 PC、同一実行 Unity・描画・platform、対象テストと各 leaf の結果、Library の観測、gate/slot の設定が揃う回を全体比較候補にする。テスト集合は assembly と完全名、実施と結果の一致はそれに leaf の result を加えた ordinal 昇順の multiset（重複保持）の fingerprint で識別する。同じ成功数と skip 数でも、別の test を skip した回の全体値は比較候補外。設定の不明値同士を一致扱いせず、構成が違う run は差を記し傾向の参考まで。Library の有無は順番待ち前の proxy で、待機中の先行 run の影響、cache 温度・マシン負荷は分からない。既知 stall は別群に置き、確認済みの XML 本体や同じ leaf の値を別に参照できる。施策の効果と判断する時は K 担当が同条件の前後と原本を確認する。 |

- AC2 の slot 照合: 正常・終了確認済み run では既存の最終 `UNITY_RUN_SLOT` stdout と `run-slot.json` の同内容、`self.runnerPid`・checkout・platform・filter・描画条件と launcher/step の一致を根拠にする。summary の slot 値は同じ記録の要約であり、独立した証拠に数えない。
- AC3〜AC5 の識別子: raw の assembly と完全名の組は内部の ordinal 比較・fingerprint に使い、パラメーター文字列は要約に転記しない。要約の assembly/fixture/leaf の表示は assembly の basename、型名、メソッド名に限り、形が不正なら表示 `null` とキーを出す。パラメーター付き同型 fixture と同名 leaf はそれぞれ区別する。
- AC4 の復旧: `REGRESSION_TIMING` は保存失敗時にも attempt ID を出す。raw への転記だけ失敗した場合は、その ID と正規化した `OutputRoot` が private 開始/復帰記録の両方と一致すれば再集計できる。違う root や片側だけの記録は `incomplete`。offline 試験では転記だけを失敗させ、通知行の ID から再集計する。
- 単位の合格例: watcher elapsed 250 秒、runner 245 秒、slot 20 秒、Unity process 210 秒、XML root 180.25 秒、process→XML start 15 秒、XML end→process 終了10秒、process 終了→watch 完了8秒をその観測どおり出す。`210 - 180.25 = 29.75` は区間外の差。suite wall 120 秒と leaf 合計 135 秒を別欄に持つ。失格例は suite と leaf の合計を総時間へ加える、欠けた slot を0秒、途中 XML を終了扱い、watcher 0 を通過、stall の所要を自然終了群へ入れること。
- スライス分割: 集計、履歴、既存 Evidence の導線は一回の観測が後から使える条件なので同時に入れる。DebugStudio、ストレージ利用規約の変更、Bee/import 区間の新しい観測、過去の全回帰の復元、K の施策実装にはそれぞれ独立した変更理由があり、必要になった後続へ送る。
- 判定定義／停止: AC1〜AC5 が offline の実行経路と別 session の読取りで成立し、致命的な反証がなければ GO。Phase D へ進む前に既定の全回帰を一回流して通常ゲートと計時結果を別々に記録する。計時だけが失敗した場合は原本を保持して再分析し、採用に必要な計時の成立と全回帰の合否を区別する。計時だけを理由に全回帰を再実行しない。
- A3 後の例外承認／決定記録: なし。人間の価値判断の未決事項: なし。凍結承認は別途。

## 3. 責務マップ

| 場所（現行→増分目安） | 責務・所有者・依存／確認境界 |
|---|---|
| `tools/Harness/run-regression-gate.ps1`（0→約110行） | Windows の標準全回帰入口。呼び出しは既存 watcher 一回、前後の出所記録と完了後の計時呼出。所有は一回の呼出と作成した private 記録。Unity の process handle と停止条件は watcher/runner が所有。fake watcher で実行引数と exit を確かめる。 |
| `tools/Harness/measure-regression-gate.ps1`（0→約150行） | 一回の完了 raw を読み、相対配置・出所・終了を照合して集計入力を組み立て、結果を raw 側と履歴へ確定する。既存 `UnityTestOutput` の hash 実装・slot reader を再利用。原本は既存の run 担当と Artifact Storage、履歴は Harness の private writer が所有。ファイルの読み書きを差し替えて失敗と復旧を確認する。 |
| `tools/Harness/RegressionGateTiming.psm1`（0→約180行） | 検証済み入力と欠測理由から JSON 用の値を導出する。Unity の XML 仕様に依存する純粋な集計。XML reader は DTD/外部実体禁止。ファイル変更・process 制御・Artifact/DebugStudio への依存を持たない。合成入力だけで時間、test グループ、比較候補の分類を確かめる。 |
| `tools/Harness/tests/RegressionGateTiming.Tests.ps1`（0→約220行）、`.github/workflows/offline-checks.yml`（150→+2行） | 既存 offline テストと同型の実行。runner/watcher の fake と最小の XML/JSON を利用。fixture 以外のユーザー領域に書かない。 |
| `tools/Harness/README.md`（302→+30行）、`.agents/skills/osm-workflow/references/flow.md`（171→+4行） | Harness が schema、コマンド、読み方、復旧と保持の説明を所有。workflow は通常 gate の入口変更と既存 Evidence への収録を指定する。終了・合否の契約は既存節を参照。 |

## 4. 実装計画

1. 計時処理を terminal な証拠の offline 読取として実装し、XML の assembly/fixture の親を辿る。結果と時間の出所は JSON の相対参照で示す。未知の schema や不足する資料は原値を修正せず理由を出す。
2. 標準入口を watcher の外側に置く。watcher が使う空の `OutputRoot` は従来どおり一回専有とし、Unity が受け取る path は延ばさない。起動前の記録は checkout と Unity 出力の外にある private `OneStarMaker/RegressionTiming/v1/pending/<attemptId>/` に確定する。watcher の子 pwsh が返った直後に実 exit、終了の観測、照合用の summary の出力を同じ場所に新規確定する。旧ファイル探索で埋めず、開始/復帰が揃わない場合は `incomplete`。watcher 終了確認後に同じ記録を raw root 直下のファイルとして保存し、raw と要約の確定確認後にこの呼出が作った private 一時記録を片付ける。Git 読取、記録や JSON の保存が失敗しても、watcher の呼出と実 exit を優先する。比較用 JSON を読む担当は `pending/` を集計対象にしない。
3. T2 の標準入口を新 wrapper にする。運用上既に使われる watcher の `MaxMinutes`、grace 後の所有確認と停止が標準に適用される。直接 runner を指定して凍結した旧計画、早期の限定再試行の経路は従来どおり。作業中の run や起動前に watcher が拒否した非空 root に対して読み取り・保存を行わない。既存 Evidence のファイル選択に計測ファイルを添える。Artifact Storage の保持設定と公開範囲は既存規約を使う。
4. 同一 run の関係付けが既存の marker・raw と公開できる wrapper 記録では成立しない場合、watcher/runner の契約や状態を Phase B で追加せず A に戻す。

## 5. テストとレビュー計画

- T1 起点／判定必須: `pwsh -NoProfile -File tools/Harness/tests/RegressionGateTiming.Tests.ps1`（新設）、既存 `WatchUnityRun.Tests.ps1` / `UnityTestRunner.Tests.ps1` / `UnityRunSlot.Tests.ps1`。判定 C は別 session・固定実装 head で、正常、既知 stall、watcher exit 1〜6、未捕捉 runner PID、事前失敗、step/slot/hash/marker 欠落・混線、負値・時刻精度、パラメーター付き同名・skip、書込拒否と再処理、異なる root への fetch・同時確定を確認する。テストの期待は §2 の値・状態から導く。本番集計へ渡す fixture と期待を同じ集計関数で生成しない。実装の赤 patch はなし。判定 C 専用照合 script はなし（固定 fixture の既存形式の suite と、取得案内を使った機械出力／原本の照合）。
- 保存・読取り: C は同一 Windows ユーザーの PowerShell 7 で、一回の offline fixture の raw と JSON を指定して既存 `evidence stage` を使う。新しい session 側は head または attempt ID から履歴と取得案内を見つけ、`fetch` して hash、相対配置と必須内容、履歴を照合する。既存保存済みの 4,509 件は XML 集計の形式確認に利用可。正式な head を立証できない旧 run を基準試料として登録しない。A0 で Workflow の task 開始と同一ユーザー領域の存在を確認済み。新入口と既存 stage/fetch の組合せは未確認。C の最初の確認点とし、操作が不成立なら元資料を保持して原因を切り分ける。別環境への自動 fallback は行わない。
- 判定 C の高コスト証拠: なし。T2 の実運用出力: 通常の最終 head の T2 を新入口で1回（`-WithGraphics` 固定。空 filter、全 EditMode）。適用除外なし。検証開始前に Harness の停止規則を読む。従来の raw に加え計時の出所と report ID を §7 に記録し、同じ invocation の原本の時刻差、step、XML の別集計を照合する。T2 は判定 C の受け入れと監査に使わない。動作確認は対象なし（新しい実行経路は offline fixture で確認し、実 Unity は全回帰時。目視や人間の判断条件はなし）。
- 機械検査: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1` と上の offline suite。実行する PowerShell はユーザーが通常使用する非仮想化 Windows の PowerShell 7。raw はログを明示選択し保護名と公開可否を確認。取得案内の実値は Git 外に置く。
- A0/A1 主担当: Codex / GPT-6（OpenAI）。Phase C' の独立実装レビューと監査は `risk: normal` の標準で省略可。A2 の担当と実績は §5.1。

### 5.1 A2 の独立レビューと A3 の採否

- 目的レビュー: Codex / GPT-6（OpenAI）の新規 session。入力は目的と利用者の原文だけ（SHA-256 `7834221398da97d21b13709d1b86828ae7e5ef8118f674c82e678f3d8f58a3a1`）。採用: 毎回の自動記録、ゲート結果と計測の成否の独立、同じ実行の原本への導線、集計値の混同防止。実行中の追加トレーシングは保留。既存の境界・wall time・leaf 合計で初版の判断はでき、テスト間の重なりやコンパイルの原因まで確定する場合は §1 の後続へ渡す。専用 UI、施策の自動適用、時間による合否は対象外。
- アーキテクチャレビュー: Codex / GPT-6（OpenAI）の別 session。固定 base は §0、A1 copy SHA-256 `5ebb391efeb55d9fd3ec3927c72d30676cb1480f47b36fade69854ab505b6eb9`。A1 を読む担当と目的レビューを分離した。同系列のため共通の盲点がありうる。
- A3 統合担当: Codex / GPT-6（OpenAI）。採用: watcher は poll 前に終わった runner の PID を summary に持たない正規経路があるため、launcher の終了記録を照合し、捕捉した PID の明示不一致だけを拒む。pre-launch の失敗で exit 1・summary 無しの経路を追加。開始記録を worktree 外へ移し、Unity の path 予算を消費せず、復帰側の欠如を理由付き欠測にする。watcher の時間端から集計を導出し、純粋集計を I/O から分ける。attempt ID から既存の取得案内に直接辿れる規約と、fetch 後の相対配置照合を追加。skip が入れ替わった時の誤比較を result を含む集合で区別する。合成試験は CLI と同じ呼出経路と既存 watcher＋fake runner の接続も含める。新規の checkout lease は不採用。前後の観測では途中変更を捕捉できないため、現行の固定 checkout の責任を明記した。目的・利用者の原文はレビュー時のまま。
- アーキテクチャ担当の差分再確認（統合候補 SHA-256 `9adcf05af7ec64a915570ae89fab8fef36cd87629e78bb3d3d3a57503d91065a`）で、path、watcher 終了、leaf 比較、取得案内の4件が解消。復旧の1件は「raw 転記に失敗した回で ID を得られること」と「別 root で private 記録を取り違えないこと」が残った。AC4 の復旧条件と試験へ指定どおり追加した。独立性の追加要件や目的レビューの再実施を生む変更は無い。
- 外部計画レビュー: 未実施。owner 凍結: 未承認。

## 6. Phase B 実装結果

未実施。動作確認は対象なし。

## 7. Phase C

- 判定: 未実施
- 全回帰ゲート: 未実施

## 8. Phase C'

- 独立レビュー: 未実施
- 証拠の監査: 未実施

## 9. Phase D

未実施。Evidence の保存・引渡し、harvest、task の完了処理は未到達。
