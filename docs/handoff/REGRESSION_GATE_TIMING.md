# 全回帰ゲートの時間分析を自動で残す

## 0. メタデータ

- type: `slice`
- status: `C` 判定完了、全回帰ゲート待ち、revision 3（A3 凍結済み）
- task: `regression-gate-timing`
- branch: `codex/regression-gate-timing`
- implementation base commit: `da0104c6bbd89929097a1589d6d2b3a8c84070d4`
- implementation head commit: `b3b456e157ce84e245a0fc8551ff26acc8e2afa8`
- A3 凍結記録: owner（root）が 2026-12-27 JST、本作業の会話で revision 3（承認対象 `9ba6ecc920ed9f9cf694bf1d521b95a231f5c009`）を「凍結承認します」と明示承認。下記の標準入口の終了確認を含む。
- risk: `normal`。診断は watcher/runner の後段に置き、Unity の suite、process の所有権、runner の合否は既存契約を使う。標準入口では既存 watcher の終了確認が必須になる。これは直接 runner から切り替える標準ゲートの判定を厳しくする変更なので、以下を owner の凍結判断に含める。
- 凍結時の確認事項: 新しい標準入口で watcher exit 2〜6 の回はゲート不成立。たとえば `MaxMinutes` 超過で exit 4 が先に返った回は、その後 Unity が自然終了して `passed` step が出ても不成立を維持する。明示の旧コマンドで凍結済みの計画はその条件を使う。
- owner: root
- created: 2026-12-27
- expires: 2027-02-28 または Phase D で harvest
- harvest to: [Harness の利用手順](../../tools/Harness/README.md)、[全回帰ゲートの運用](../../.agents/skills/osm-workflow/references/flow.md#全回帰ゲート)、[K 系列への引渡し](VERIFICATION_LAYERS_PROGRAM.md#8-成立の判断)
- Phase A / B snapshot: `regression-gate-timing/phase-a-revision3.md` と `phase-b-result.md`。同一 PC でローカル固定済み。受領側で取得し、A の 2 ファイルと B の 10 ファイルを照合した。
- Phase C Evidence: 判定入力と offline 実行記録、再開時の再検証、独立実装レビューの固定入力、レビュー所見はローカル固定し、別 session で取得・照合・閲覧を確認した。取得案内は `regression-gate-timing/phase-c-judgment.md`、`phase-c-judgment-resumed.md`、`phase-c-implementation-blind.md`、`phase-c-review-records.md`。tracked HANDOFF 方式を使用。
- 引継ぎ票: 全回帰ゲートの実行担当。渡された引継ぎ commit・worktree HEAD・PR 状態ブロック・implementation base / head を照合する。owner から Unity 利用可の連絡を受けた。§7 の判定と §8 の扱いを確認し、Editor が閉じている条件で、描画ありの全 EditMode を標準入口から 1 回流す。終了と計時を照合し、同じ試行の原本と計時を保存・引渡しへ渡す。

## 1. 目的と対象外

- 目的: 全回帰ゲートを1回流すごとに時間分析を自動で残し、K系列の担当AIが、どの待ちやテストに手を付けると全回帰の実時間を削れそうかを、後から原記録まで辿って判断できるようにする。
- 利用者: 全回帰ゲートを実行する検証担当と、次の短縮施策を選び効果を確認するK系列の担当AI。
- 対象外: テストの選別・並列化・高速化、runner の合否と stall 例外の改訂、明示承認済みの旧ゲートの再凍結、既存 run の一括移行、別 PC の履歴共有、DebugStudio/Elastic の取込・UI。標準入口の終了確認は §0 と §2 のとおり。K3/K4/K6 の原因の切り分けや V4 の選別条件は [検証の層 §6.3](VERIFICATION_LAYERS_PROGRAM.md#63-v2v5-と-r1-の範囲各-a1-への入力) に送る。

### 現況と保存先

- K5 は watcher の終了待ちを短縮済み。K2（PR #360）の全回帰は runner 2,432.064 秒、XML root 2,222.1878327 秒、6,048 件、描画あり。既知の終了 stall を確認して停止した。同 PR の限定計測の短縮量を全回帰の削減量へ転用できない。[K5/K2 の正本](VERIFICATION_LAYERS_PROGRAM.md#8-成立の判断)
- 現在の runner は `step.json` に runner/process の時間、XML の root 時刻・duration と結果を保存する。slot は `run-slot.json`、終了観測は `watch-summary.json` と `launcher.json`、停止時は `stall-note.json`。XML は assembly / fixture / leaf の時間を含む。保存済みの2026-12-20の描画あり run（4,509件）で同じ構造を確認した。時刻・個別計測が足りず試行同士を比較できなかった事例もある。[Unity テスト計測調査](UNITY_TEST_TIMING_STUDY.md)
- その旧 run を読み取り専用で照合した。runner 3,483.732 秒、slot 0.288 秒、Unity 起動から XML 開始の表示差 62.49 秒、XML root 3,246.8847604 秒、XML 終了から Unity 終了確認までの表示差 170.52 秒（強制停止あり）。step の GUID、raw XML/log の合成 hash、watcher と launcher の PID/exit は一致した。K2以前の実行であり、このスライスでは出力形式の確認にだけ使う。
- 同じ XML の leaf 27 件の完全名に、URL または絶対パスに見える文字列があった。分析 JSON の表示名は assembly 名・型名・メソッド名から作り、パラメーターを含む完全名は原 XML に保持する。分析からの照合には完全名を含むキーの SHA-256 と実行内の出現順を使う。
- 外部レビュー2巡目後に同じ Windows 端末で読み取り専用の計時を1回行った。clean checkout の `git rev-parse HEAD` と porcelain 取得は計0.28秒。保存済み4,509件の raw は、pwsh 起動、step/summary 読取、XML 約4.65 MB・ログ約15.57 MB の読取と合成 hash 照合、安全な XML 解析、341 suite と leaf の簡易集計まで1.32秒だった。ローカルの既存 raw を使った参考値。新入口、終了直後の負荷、復帰照合の全工程、書込、6,048件の実測は含まない。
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
| AC1（I1） | `pwsh -NoProfile -File tools/Harness/run-regression-gate.ps1 -OutputRoot <空の証拠出力先>` は同じ絶対 `OutputRoot` のまま、同一 checkout の watcher を `-WithGraphics`・空 filter・EditMode で一回呼ぶ。省略可能な `-UnityRoot`・`-UnityExe`・`-MaxMinutes` は指定時にそのまま渡し、未指定時は既存の既定に従う。watcher の stdout（`WATCH_SUMMARY` を含む）と stderr を元の stream に透過し、子の実 exit を `REGRESSION_WATCH_EXIT` で通知してから計時・保存を行う。最終の `REGRESSION_TIMING` は試行 ID、計時・保存の状態と所要時間を示し、wrapper 自身は子の実 exit で返る。exit 0 は watcher の完了を示す。ゲートの合否は従来の step・XML・終了確認から判断する。既知 stall の例外、描画なし25件 Inconclusive の owner 記録と追加異常の扱いは現行契約どおり。旧計画の明示コマンド、限定再試行、通常 `run-tests.ps1` および通常 watcher の入口も従来通り有効。 |
| AC2（I2, S1） | 起動前と watcher 復帰後に attempt UUID、checkout の Git HEAD、clean/dirty/unknown、UTC 境界を記録する。比較候補には両端で一致した clean head を要求する。短い途中変更を両端の観測だけで否定できないため、検証担当は現行規則どおり最終 head の固定 checkout を run 中に変更しない。終了側はこの子 pwsh の唯一の `WATCH_SUMMARY` の内容、実 exit と raw summary を突き合わせる。XML/log の hash は `UnityTestOutput` と同じ決め方で step と照合する。さらに summary の root/子 directory と唯一の `UNITY_TEST_RESULT` marker、step の invocationId と子名、`launcher.json` の `exited`・正の runner PID・整数の runner exit と summary の launcher 終了・state/exit を突き合わせる。summary の runner PID が取得済みなら一致が必要で、未捕捉なら launcher の PID を出所とする。`run-slot.json` は同じ子の出力から読み、既存 reader の結果と summary の観測が一致する項目だけ採用。絶対 path は収録時の関係を検証する資料。fetch 後は同じ相対配置の検証済みコピーだけを読む。違う root、重複 marker、hash 不一致、dirty/different/unknown head、途中の出力や欠落は理由付きで比較候補外。欠測は `null`。終了未確認の途中 XML は集計しない。watcher が記録した停止は終了確認済みの場合も自然終了群に混ぜない。 |
| AC3（I2, S1） | `schemaVersion`、attempt ID、runner invocation、対象 head、時刻、描画、platform、実行 Unity の版（取得できなければ理由付き `null`）、テスト総数・結果別件数、wrapper 開始時点での Library の有無、他 Editor/slot 設定の観測値、終了クラスを持つ。秒単位で (1) watcher の `startedAt`→`endedAt`、(2) step の runner 計時、(3) slot 待ち、(4) runner が観測した Unity process 所要、(5) process 開始→XML root start、(6) XML root duration、(7) XML root end→process 終了確認、(8) process 終了確認→watcher の `endedAt` を記録する。`endedAt` は summary 構築時で、再集計の時刻を含めない。既存の記録で区切れない残りは `(4) - (6)` を **XML 区間外の差** として表示し、内訳未知とする。(4) と、秒精度の XML 時刻を含む (5)/(7) との足し算で総時間を復元しない。負値・順序矛盾は理由付き欠測とし、`xmlCompletedAt` は poll で閉じタグを見た時刻としてのみ記載する。pre-test を import/compile と断定しない。assembly/fixture は suite 自身の wall duration と、実施 leaf の合計・件数を別々に出す。最長20 leaf は `duration` 降順、同値は assembly/fullname/実行内の出現順で決める。未実施 leaf・欠測を 0 にしない。suite と leaf の累積を gate wall time や短縮可能額として扱わない。 |
| AC4（S2, I2） | 起動元の wrapper が確認済みの run の要約を raw 側に確定し、同じ bytes を `UserProfile` Known Folder 直下 `OneStarMaker/RegressionTiming/v1/<attemptId>.json` に保存する。書込みは一時ファイルから置換なしで公開し、同一内容の再実行だけを既存成功として扱う。通常の再集計 `measure-regression-gate.ps1 -OutputRoot <raw または fetch copy>` は読み取り専用で JSON を標準出力に返す。raw・履歴・元の checkout へ書き込まず、fetch した回を取得先 PC の履歴や全体比較候補に入れない。履歴を再保存できるのは下記の起動元ローカル復旧経路に限る。履歴は原本の複製、reference、資格情報、絶対 path、ログ本文、任意の引数列を持たず、attempt ID・対象 SHA・原本の相対名と hash で辿る。保存担当は要約と原本（開始/復帰記録、step、XML、log、runner stdout、slot、launcher、watch-summary、停止時の note）を既存 Evidence にまとめ、取得案内を `OneStarMaker/handoff-guides/regression-timing/<attemptId>.md` に置く。§7 / 引継ぎでは attempt ID と案内の確認状態を伝える。原本が見つからない時は取得未確認または失効を示す。履歴は同一 PC の作業領域の管理に従い、原本の保持延長と連動させない。 |
| AC5（S2, I2） | Harness README に head/attempt で探す例、条件で揃えて比較する例、raw の照合例を載せる。起動元の同じローカル履歴にある、自然終了した正常な結果同士で、実行 Unity の版・選択された実行ファイルの指紋、描画、platform、対象テストと各 leaf の結果、Library の観測、gate の実効 `MaxMinutes` と slot 設定が揃う回を全体比較候補にする。バイナリ内容の監査はこの指紋の対象外とし、選択された実行ファイルの正規化パスから導出した識別値だけを保存する。テスト集合は assembly と完全名、実施と結果の一致はそれに leaf の result を加えた ordinal 昇順の multiset（重複保持）の fingerprint で識別する。同じ成功数と skip 数でも別の test を skip した回、設定の不明値がある回、出所の違う履歴を持ち寄った回は全体比較候補外。Library は順番待ち前の観測で、待機中の別 run や cache 温度・マシン負荷は分からない。既知 stall は別群に置き、確認済みの XML 本体や同じ leaf の値を参照できる。効果と判断する時は K 担当が同条件の前後と原本を確認する。 |

- AC2 の slot 照合: 正常・終了確認済み run では既存の最終 `UNITY_RUN_SLOT` stdout と `run-slot.json` の同内容、`self.runnerPid`・checkout・platform・filter・描画条件と launcher/step の一致を根拠にする。summary の slot 値は同じ記録の要約であり、独立した証拠に数えない。
- AC3〜AC5 の識別子: raw の assembly と完全名の組は内部の ordinal 比較・fingerprint に使い、パラメーター文字列は要約に転記しない。要約の assembly/fixture/leaf の表示は assembly の basename、型名、メソッド名に限り、形が不正なら表示 `null` とキーを出す。パラメーター付き同型 fixture と同名 leaf はそれぞれ区別する。
- AC2 の Git 状態: HEAD の解決と `git --no-optional-locks status --porcelain=v1 --untracked-files=normal` を起動前と watcher 復帰後に同じ checkout で実行する。成功時に出力なしなら `clean`、tracked の差分や ignore されない untracked があれば `dirty`。どちらかの失敗・期限超過は `unknown`。現在の checkout ではこのコマンドと `TestResults/` の ignore を確認済み。K2 当時の終了直後の状態は未確認で、T2 の最初の確認点で記録する。
- AC4 の復旧: raw と起動元の private 確定は別々に試す。private への開始記録を作れなくても、wrapper が保持した開始・復帰記録を確認済み raw root に保存して再集計できる。raw への転記が失敗しても private の両記録が残れば、通知された attempt ID を使って `measure-regression-gate.ps1 -RecoverLocal -OutputRoot <起動時の root> -AttemptId <ID>` で復旧できる。このモードは起動元が作った `pending/` の両記録、ID、正規化された起動時の `OutputRoot`、watcher の出力と同一の原本が揃う場合だけ書き込める。private が全面的に使えず raw だけに残った回は raw から読み取り専用で再分析できる。両方に記録できない場合は通知に保存失敗を残し、後から起動時点の値を補わない。

### watcher 復帰時の確定条件（AC1、AC2、AC4）

exit 0 または 2 で、復帰時の `WATCH_SUMMARY` が実 exit と一致し、`launcherExited=true`、`stepPresent=true`、`stepReadError=null` が揃う時だけ、該当する launcher/step の資料を開く。`launcher.json` の終了記録、step の status/exit と summary、invocation と marker の一致を確認する。XML・log・slot の分析は、runner が Unity の終了コードを確かめた同じ invocation の `unity-tests` step があり、復帰時の summary が XML 完成を観測している場合に行う。XML が未完成なら、終了を確認できた他の計時だけを診断に残せる。runner の preflight step は起動前失敗の診断とする。強制停止の既知例外は現行の `stall-note` と停止確認の条件をそのまま適用する。これらの観測は復帰時の stdout を固定して用い、後から書かれた summary で補わない。

| watcher の観測 | 計時の確定と復旧 |
|---|---|
| exit 0、今回の launcher/runner/step と Unity 終了を照合できる | 正常・テスト失敗・既知 stall の区分を付けて確定できる。比較候補は自然終了の正常な結果だけ。 |
| exit 0 または 2、今回の launcher/runner と正式な preflight step を照合できる | 起動前失敗の診断を確定できる。Unity の計時は欠測。 |
| exit 2、上記と同じ終了証拠が揃う場合 | 確認できた計時を診断として確定できる。watcher 異常のため比較候補外で、ゲート通過にも使えない。 |
| exit 3〜6、または exit 0/2 で上記の終了確認を得られない場合 | `pending`。終了が証明されない raw に分析側から追記せず、進行中の XML・log を解析しない。private 記録と通知に理由を置き、確定履歴は作らない。 |
| exit 1・summary なし、または未知の exit | `incomplete`。起動可否は推定せず、当該 raw を開かない。非空を事前に確認した別 run の root には private 記録も作らない。 |

後から step が現れても、当初の watcher が確認できなかった終了は初版の計時履歴へ昇格させない。起動元ローカル復旧は、**復帰時点に上表の確定条件が成立し、保存だけが失敗した回**を対象とする。pending の原本の扱いは既存の停止・証拠保全の規則に従う。新入口で exit 2〜6 だった回は、後で `passed` step が出てもその試行のゲート通過と扱わない。この読みを Harness README と `flow.md` の入口変更に明記する。

- 単位の合格例: watcher elapsed 250 秒、runner 245 秒、slot 20 秒、Unity process 210 秒、XML root 180.25 秒、process→XML start 15 秒、XML end→process 終了10秒、process 終了→watch 完了8秒をその観測どおり出す。`210 - 180.25 = 29.75` は区間外の差。suite wall 120 秒と leaf 合計 135 秒を別欄に持つ。失格例は suite と leaf の合計を総時間へ加える、欠けた slot を0秒、途中 XML を終了扱い、watcher 0 を通過、stall の所要を自然終了群へ入れること。
- スライス分割: 集計、履歴、既存 Evidence の導線は一回の観測が後から使える条件なので同時に入れる。DebugStudio、ストレージ利用規約の変更、Bee/import 区間の新しい観測、過去の全回帰の復元、K の施策実装にはそれぞれ独立した変更理由があり、必要になった後続へ送る。
- 判定定義／停止: AC1〜AC5 が offline の実行経路と別 session の読取りで成立し、致命的な反証がなければ GO。Phase D へ進む前に既定の全回帰を一回流して通常ゲートと計時結果を別々に記録する。計時だけが失敗した場合は原本を保持して再分析し、採用に必要な計時の成立と全回帰の合否を区別する。計時だけを理由に全回帰を再実行しない。
- A3 後の例外承認／決定記録: なし。人間の価値判断の未決事項: なし。凍結承認は別途。

## 3. 責務マップ

| 場所（現行→増分目安） | 責務・所有者・依存／確認境界 |
|---|---|
| `tools/Harness/run-regression-gate.ps1`（0→約150行） | Windows の標準全回帰入口。既存 watcher 一回の実 exit と stream の透過、前後観測を保持し、計時 worker の待ちに期限を設ける。所有は wrapper の子と自分が作成した private 記録。Unity の process handle と停止条件は watcher/runner が所有。fake watcher と応答しない計時 worker で実行引数、順序、exit を確かめる。 |
| `tools/Harness/measure-regression-gate.ps1`（0→約200行） | 一回の完了 raw を読み、相対配置・出所・終了を照合して集計入力を組み立てる。公開の通常モードは読み取り専用。保存は起動時の計時 worker と、起動元 private 記録で照合できるローカル復旧モードに限る。既存 `UnityTestOutput` の hash 実装・slot reader を再利用。原本は既存の run 担当と Artifact Storage、履歴は Harness の private writer が所有。ファイルの読み書きを差し替えて失敗と復旧を確認する。 |
| `tools/Harness/RegressionGateTiming.psm1`（0→約180行） | 検証済み入力と欠測理由から JSON 用の値を導出する。Unity の XML 仕様に依存する純粋な集計。XML reader は DTD/外部実体禁止。ファイル変更・process 制御・Artifact/DebugStudio への依存を持たない。合成入力だけで時間、test グループ、比較候補の分類を確かめる。 |
| `tools/Harness/tests/RegressionGateTiming.Tests.ps1`（0→約300行）、`.github/workflows/offline-checks.yml`（150→+2行） | 既存 offline テストと同型の実行。runner/watcher の fake、計時 worker の期限、最小の XML/JSON を利用。fixture 以外のユーザー領域に書かない。 |
| `tools/Harness/README.md`（302→+45行）、`.agents/skills/osm-workflow/references/flow.md`（171→+6行） | Harness が schema、コマンド、読み方、復旧と保持の説明を所有。workflow は通常 gate の入口、実 exit と証拠による判断、既存 Evidence への収録を指定する。 |

## 4. 実装計画

1. 計時処理を terminal な証拠の offline 読取として実装し、XML の assembly/fixture の親を辿る。結果と時間の出所は JSON の相対参照で示す。未知の schema や不足する資料は原値を修正せず理由を出す。
2. 標準入口を watcher の外側に置く。`OutputRoot` は一回専有とし、Unity が受け取る path は延ばさない。wrapper が起動前に空を確認し、非空または確認不能なら計時用の記録を作らず watcher に渡す。正式な拒否と exit は watcher に任せる。一度空を観測した場合でも、watcher が今回の launcher と raw を結べる出力を返した回だけに書き、exit 1 や例外文面から既存の raw を今回のものと推定しない。
3. 起動前の観測は wrapper のメモリに保持する。worktree と出力の外にある private `OneStarMaker/RegressionTiming/v1/pending/<attemptId>/` は期限付きの補助書込みに使う。private 側が失敗してもメモリを正本にして watcher を起動する。復帰側の worker は最初に Git を観測し、捕捉済みの実 exit・`WATCH_SUMMARY` と開始/復帰の観測を保存する。§2 の launcher/step/marker の終了確認が揃えば raw 側を優先し、転記失敗や未終了なら private 側に置く。この保存を XML・log の hash、leaf 集計、要約生成より先に行う。観測の保存だけでは時間分析の確定やゲート通過を示さない。確認済みの計時要約は raw 側へ確定し、同じ bytes を履歴へ保存する。`pending/` は履歴の集計対象外。raw と履歴の要約を確定できた時だけこの呼出が作った private 一時記録を片付ける。
4. 事前の Git 観測と private 補助書込みの待ちは合計最大10秒。観測を先に wrapper に返し、補助書込みを待ち切れなくても保持した観測を使う。watcher 復帰後は `REGRESSION_WATCH_EXIT` を先に通知し、Git 観測・raw 検証・保存を専用の計時 worker に渡して最大30秒待つ。事前・事後の計時 worker とその子の標準入出力 handle は呼び手の pipe から分離する。期限を超えたら wrapper が自分で起動した計時 worker とその子だけに停止を要求し、停止確認・stream の EOF を待たず `REGRESSION_TIMING` に `timeout` と保存未確認を記録して watcher の実 exit で返る。他の Unity、runner、watcher、作業の process は停止対象外。期限到達時の一時ファイルは確定と読まない。再処理は確定済みファイルと private 記録がある場合だけ §2 の規則で行う。
5. T2 の標準入口を新 wrapper にする。watcher の `MaxMinutes`、grace 後の所有確認と停止を標準に適用する。直接 runner を指定して凍結した旧計画と限定再試行は従来経路を使える。既存 Evidence の選択ファイルに計測記録を添え、Artifact Storage の保持設定と公開範囲は既存規約を使う。同一 run の関係付けが既存の marker・raw と wrapper 記録で成立しない場合、watcher/runner の契約を Phase B で広げず A に戻す。

## 5. テストとレビュー計画

- T1 起点／判定必須: `pwsh -NoProfile -File tools/Harness/tests/RegressionGateTiming.Tests.ps1`（新設）、既存 `WatchUnityRun.Tests.ps1` / `UnityTestRunner.Tests.ps1` / `UnityRunSlot.Tests.ps1`。判定 C は別 session・固定実装 head で、正常、既知 stall、watcher exit 1〜6、未捕捉 runner PID、事前失敗、step/slot/hash/marker 欠落・混線、負値・時刻精度、パラメーター付き同名・skip、書込拒否と再処理、異なる root への fetch・同時確定を確認する。テストの期待は §2 の値・状態から導く。本番集計へ渡す fixture と期待を同じ集計関数で生成しない。実装の赤 patch はなし。判定 C 専用照合 script はなし（固定 fixture の既存形式の suite と、取得案内を使った機械出力／原本の照合）。
- 外部レビューで具体化した fixture は §2 の復帰表の各行（exit 2 の確認済み／未確認を含む）、exit 3/4/5/6 の後に `passed` step が現れる場合、既存非空 root と空 root からの launch 前失敗、stdout/stderr・exit と追加行の順、任意 Unity 引数の透過、計時 worker の期限、private だけ拒否・raw だけ拒否・両方拒否、起動元ローカル復旧と fetch copy の読み取り専用を含む。計時 worker またはその子の停止が未確認でも、呼び手が期限後に wrapper の実 exit と stream の完了を受け取れることを確認する。違う profile の fixture を使い、別 PC のコピーに対して履歴を変更しないことを機械確認する。
- 期限の fixture では、開始/復帰記録を保存した後、集計中に worker を打ち切る。raw に記録済みなら読み取り専用の再集計、raw 転記が拒否され private の両記録が残った場合は `-RecoverLocal` で、期限切れが無い対照と同じ要約を得る。これらの手動再集計に wrapper の30秒制限は適用しない。観測の保存前に打ち切った回は復旧の入力が欠けたまま扱う。T2 は起動前の観測時間と実際の計時 worker 所要を出力から確認する。
- 保存・読取り: C は同一 Windows ユーザーの PowerShell 7 で、一回の offline fixture の raw と JSON を指定して既存 `evidence stage` を使う。新しい session 側は head または attempt ID から履歴と取得案内を見つけ、`fetch` して hash、相対配置と必須内容、履歴を照合する。既存保存済みの 4,509 件は XML 集計の形式確認に利用可。正式な head を立証できない旧 run を基準試料として登録しない。A0 で Workflow の task 開始と同一ユーザー領域の存在を確認済み。新入口と既存 stage/fetch の組合せは未確認。C の最初の確認点とし、操作が不成立なら元資料を保持して原因を切り分ける。別環境への自動 fallback は行わない。
- 判定 C の高コスト証拠: なし。T2 の実運用出力: 通常の最終 head の T2 を新入口で1回（`-WithGraphics` 固定。空 filter、全 EditMode）。適用除外なし。検証開始前に Harness の停止規則を読む。従来の raw に加え計時の出所と report ID を §7 に記録し、同じ invocation の原本の時刻差、step、XML の別集計を照合する。T2 は判定 C の受け入れと監査に使わない。動作確認は対象なし（新しい実行経路は offline fixture で確認し、実 Unity は全回帰時。目視や人間の判断条件はなし）。
- 機械検査: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1` と上の offline suite。実行する PowerShell はユーザーが通常使用する非仮想化 Windows の PowerShell 7。raw はログを明示選択し保護名と公開可否を確認。取得案内の実値は Git 外に置く。
- A0/A1 主担当: Codex / GPT-6（OpenAI）。Phase C' の独立実装レビューと監査は `risk: normal` の標準で省略可。A2 の担当と実績は §5.1。

### 5.1 A2 の独立レビューと A3 の採否

- 目的レビュー: Codex / GPT-6（OpenAI）の新規 session。入力は目的と利用者の原文だけ（SHA-256 `7834221398da97d21b13709d1b86828ae7e5ef8118f674c82e678f3d8f58a3a1`）。採用: 毎回の自動記録、ゲート結果と計測の成否の独立、同じ実行の原本への導線、集計値の混同防止。実行中の追加トレーシングは保留。既存の境界・wall time・leaf 合計で初版の判断はでき、テスト間の重なりやコンパイルの原因まで確定する場合は §1 の後続へ渡す。専用 UI、施策の自動適用、時間による合否は対象外。
- アーキテクチャレビュー: Codex / GPT-6（OpenAI）の別 session。固定 base は §0、A1 copy SHA-256 `5ebb391efeb55d9fd3ec3927c72d30676cb1480f47b36fade69854ab505b6eb9`。A1 を読む担当と目的レビューを分離した。同系列のため共通の盲点がありうる。
- A3 統合担当: Codex / GPT-6（OpenAI）。採用: watcher は poll 前に終わった runner の PID を summary に持たない正規経路があるため、launcher の終了記録を照合し、捕捉した PID の明示不一致だけを拒む。pre-launch の失敗で exit 1・summary 無しの経路を追加。開始記録を worktree 外へ移し、Unity の path 予算を消費せず、復帰側の欠如を理由付き欠測にする。watcher の時間端から集計を導出し、純粋集計を I/O から分ける。attempt ID から既存の取得案内に直接辿れる規約と、fetch 後の相対配置照合を追加。skip が入れ替わった時の誤比較を result を含む集合で区別する。合成試験は CLI と同じ呼出経路と既存 watcher＋fake runner の接続も含める。新規の checkout lease は不採用。前後の観測では途中変更を捕捉できないため、現行の固定 checkout の責任を明記した。目的・利用者の原文はレビュー時のまま。
- アーキテクチャ担当の差分再確認（統合候補 SHA-256 `9adcf05af7ec64a915570ae89fab8fef36cd87629e78bb3d3d3a57503d91065a`）で、path、watcher 終了、leaf 比較、取得案内の4件が解消。復旧の1件は「raw 転記に失敗した回で ID を得られること」と「別 root で private 記録を取り違えないこと」が残った。AC4 の復旧条件と試験へ指定どおり追加した。独立性の追加要件や目的レビューの再実施を生む変更は無い。
- [外部計画レビュー1巡目](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/364#pullrequestreview-6518933955)（Claude Code、対象 `798c8e6040e747b27e3184c70ace999c61bf2354`）を反映。owner 凍結: 未承認。

| 指摘 | 採否と根拠 |
|---|---|
| F1（別 PC の回が履歴へ混入） | 採用。通常の再集計は読み取り専用。書込みを起動元の実行と private 記録が残るローカル復旧に限り、環境識別用の新しい恒久 ID を増やさない。 |
| F2（private 保存失敗で原本も復旧不可） | 採用。メモリの開始観測から raw 側を独立して確定し、書込拒否の3通りを明示した。両方の失敗は計時失敗として残す。 |
| F3（復帰と run 終了の混同） | 採用。終了確認の要件、確定と保留の表、保留後の非昇格を追加した。復帰後に現れた step を既存 watcher の確認へ繰り上げる設計は採用しない。 |
| F4（分析処理による exit の遅延） | 採用。watcher の実 exit を先に通知し、観測と計時処理をそれぞれ期限付きにした。分析の期限切れで Unity を再起動しない。 |
| F5（clean 状態の定義） | 採用。ignore されない untracked を含む porcelain として定義した。実機全回帰直後の状態は最初の通常 T2 で確認する。 |
| F6（exit、stream、Unity 引数） | 採用。実 exit と元の stream、既存の3引数の透過、合否の読みと時間比較に持つ値を明記した。 |
| F7（非空 root の拒否を exit から推定） | 採用。起動前の空の確認と、今回の終了証拠なしに保存を始めない条件を追加した。 |

目的・利用者と大枠の配置は初回 A2 のまま。A2 アーキテクチャ担当が wrapper の待ち、raw と履歴の所有・復旧の差分を再確認した（確認 copy SHA-256 `b96dea67340c5634d2c5acfc80b8e5de1fb73974014608ab8999756431095460`）。復旧の導線は閉じたという所見。期限後も生存する計時 worker の子が呼び手の pipe を保持できるという指摘は採用し、handle 分離と EOF の試験を加えた。

[外部計画レビュー2巡目](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/364#pullrequestreview-6519011479)（Claude Code、対象 `317a5990c67e013ec9786c71dd34a679e004fec1`）で F1〜F3 の解消と新規阻害なしを確認。非阻害の N1 は採用し、復帰観測の先行保存と期限切れ後の再集計 fixture を追加した。§1 の既存 raw の計時を根拠に事前10秒・復帰後30秒の値を維持し、実際の経路の所要は T2 で確認する。N2 は採用し、標準ゲートの判定が厳しくなる箇所を §0 の凍結時の確認事項に移した。Phase A の目的、配置、終了の判定条件と保存先の所有は変更していないため、追加の A2 は行わない。外部計画レビュー完了。owner の凍結承認は §0 に記録した。

## 6. Phase B 実装結果

- 実装担当は Codex / GPT-6（OpenAI）。実装 head は §0。
- AC1・AC2。`run-regression-gate.ps1` に、対象 watcher を一度だけ呼ぶ標準入口、元の stdout/stderr と exit の透過、10秒・30秒の計時待ちを実装した。計時の worker は標準ハンドルを切り離し、同一ユーザーの専用 named pipe で観測を返す。終了が確認できた試行では、重い集計の前に watcher・launcher・runner を結ぶ資料の hash と開始・復帰観測を固定する。
- AC3〜AC5。`RegressionGateTiming.psm1` が XML と検証済みの観測から時間・欠測・件数・比較条件を導出する。`measure-regression-gate.ps1` が原本の照合、置換なしの保存、読み取り専用の再集計、起動元ローカル復旧を担当する。比較の指紋には leaf の重複と結果を保持し、パラメーター文字列は原 XML から辿る。Harness README と workflow の標準全回帰に実行、復旧、取得案内を反映した。
- 凍結条件・責務の変更はなし。実ファイルの `name` 属性と XML 要素名は CLR の要素名を使って区別した。計時の入出力と記録の検証・復旧がある `measure-regression-gate.ps1` は 346 行。既存 watcher/runner との接続はファイル・stdout の読取に閉じ、純粋集計と wrapper は §3 の位置に置いた。offline fixture は Windows CI の既存 suite に追加した。

Windows の PowerShell 7.7.1 で実行。offline suite の各コマンドは `pwsh -NoProfile -File tools/Harness/tests/<ファイル名>`。

| 検査 | Phase B 結果 |
|---|---|
| `RegressionGateTiming.Tests.ps1` | 9 グループ通過。既存 watcher＋fake runner、exit 1〜6、出所混線、既知 stall、保存拒否と期限切れ、取得コピーの再集計、競合確定を含む |
| `WatchUnityRun.Tests.ps1` | 22 件通過 |
| `UnityTestRunner.Tests.ps1` | 36 件通過 |
| `UnityRunSlot.Tests.ps1` | 16 件通過 |
| `pwsh tools/docs-audit.ps1` | エラー 0、既存警告 7 |
| `pwsh tools/contract-audit.ps1` | エラー 0、警告 0 |

動作確認は §5 のとおり対象なし。Unity バッチ、Editor コンパイル、描画ありの全回帰と判定は未実施。別 session での取得と判定・全回帰は Phase C に引き継ぐ。

## 7. Phase C

- 発見 C: 実装 `b3b456e157ce84e245a0fc8551ff26acc8e2afa8`、発見 C への引継ぎ `86f9a4b0a00454cb84b770b74c711713e78a8b90`。別の `gpt-6-luna` session が I1/I2、AC1〜AC5、責務マップを確認した。阻害指摘 0 件。contract-audit はエラー 0、警告 0。
- 判定 C 初回: **NO-GO**。上記実装 head の固定 checkout で、非仮想化 PowerShell 7.7.1 を使用。`RegressionGateTiming.Tests.ps1` は 4/9 グループ通過、実 exit 1。4 グループで wrapper または標準 stream が fixture の期限内に終わらず、1 グループで期限切れ時に必要な開始・復帰観測を確認できなかった。ほかの必須 suite は `WatchUnityRun` 22/22、`UnityTestRunner` 36/36、`UnityRunSlot` 16/16。機械検査はエラー 0、docs-audit の既存警告 7 件。
- 判定 Evidence は同一 PC にローカル固定済み。取得案内は §0。別に保持した通常の合成 fixture は 1/1 通過、attempt ID `82aee96b-dede-4c37-90c1-1c342473aafc`。初版の取得で `launcher.json` の収録漏れを確認し、既存要約の hash と一致する同じ試行の原本を追加した。訂正版の 43 ファイルは別の `gpt-6-luna` session が取得し、hash 照合、原本の読み取り専用再集計、隔離履歴との一致を確認した。レビュー所見一式も 5 ファイルを受領した。補助用の一時コピーが選択誤りで suite 全体を実行した 8/9 の記録は診断資料として保存した。必須 suite の合否は上記の正式実行で読む。
- 判定 C 再開: **GO**。引継ぎ `5787c2f8b36db9b75a447cfb5d7b6c404c335895` から、同じ実装と非仮想化 PowerShell 7.7.1 で失敗した suite だけを 1 回再検証し、9/9、実 exit 0、stderr 空を確認した。別 session が再検証証拠 8 ファイル、実装 SHA、前後のハッシュと結果を照合した。既存 3 suite と合成 fixture の保存・取得証拠を同じ head に再利用し、AC1〜AC5 を満たす。同じ実装の CI でも計時 suite が 9/9 だった。初回の期限超過は再現せず、原因は特定できていない。初回ログは保全した。
- 全回帰ゲート: 未実施。全回帰の計時と attempt ID は未取得。

## 8. Phase C'

- 独立レビュー: 完了。`claude-opus-5-5` の新規 session が、発見 C の所見を含まない固定入力で同じ実装 head を確認した。阻害指摘 0 件、非阻害 5 件。所見と突き合わせを §0 のレビュー取得案内に保存した。
- 証拠の監査: 省略（risk: normal）。独立実装レビューで失敗経路を確認済み。同じ実装 head の offline suite の合否と、原本の配置・ハッシュ・再集計・保存済み履歴を別 session で照合した。再開時に製品・fixture の変更はない。

## 9. Phase D

未実施。Evidence の保存・引渡し、harvest、task の完了処理は未到達。
