# Streaming 純政策ベンチマーク: Oracle と件数 Runner（S-9a-2）

## 0. メタデータ

- type: `slice` / status: `Phase D`（revision 3。判定 C は owner の裁定 DR1（下の決定記録）による GO（§7）。最終 C′ は、監査担当の結論が未判定のまま、DR1 で閲覧範囲を明示した最終 C′ の監査記録として数えた（§8）。監査担当は GO を述べていない。C′ の差し戻しは 1/3 巡目で終了。Phase D の記録は §9）
- branch: `codex/streaming-benchmark-s9a2`
- implementation base commit: `61a1b6adf40c8f83b58778fd7cc5bfc2eec59617`
- implementation head commit: `c53bd989b41d0b35df83de8c2a24db5cb5c7ac38`
- A3 凍結記録: owner が 2026-11-29 に PR #229 revision 2 の外部レビューを踏まえ「Blockerなし、凍結」と指示。Q1〜Q4 を下記のとおり反映した revision 3 を凍結。
- risk: normal。owner: root。created: 2026-11-29。expires: 2026-12-31 または置換 revision。
- harvest to: `docs/handoff/STREAMING_POLICY_BENCHMARK.md` §4・§5（次スライスへの契約）。
- Phase A snapshot / B result: ローカル固定済み（未昇格）。Phase A snapshot は動作確認・発見 C 1 巡目・その差し戻し対応の B・発見 C 2 巡目・その続き・判定 C・暫定 C′ の差し戻し対応の B・現 head の動作確認・発見 C 3 巡目・現 head の判定 C が取得・閲覧済み。B result は現 implementation head の版をローカル固定済み（未昇格、所見なし）、送信側の別 process fetch で全 5 file の hash 一致、現 head の動作確認・発見 C 3 巡目・現 head の判定 C が取得・閲覧済み。動作確認の生記録（現 head `c53bd989b41d0b35df83de8c2a24db5cb5c7ac38`、r3）: ローカル固定済み（未昇格）、送信側の別 process fetch で全 13 file の hash 一致、発見 C 3 巡目と現 head の判定 C が取得・閲覧済み（確認済み）。head `79197c09d373240733b12931a507b2ab946fccbb` の B result は発見 C 2 巡目・その続き・判定 C が取得・閲覧済みで、head `8f4c2ba721c1d8ef095496aaac035fbfdb8c7348` の版とともに保持。動作確認の生記録（head `8f4c2ba721c1d8ef095496aaac035fbfdb8c7348`）: 訂正版 r2 をローカル固定済み（未昇格）、発見 C 1 巡目・差し戻し対応の B・発見 C 2 巡目・その続きが取得・閲覧済み。最初の r1 は環境の記述に誤りがあり、保持したまま r2 で置き換えた（r1 の取得案内に置換先を明記）。判定 C も上記の入力のうち当時の版をすべて取得・閲覧した。
- 判定 evidence（暫定段）と暫定 C′ 2 巡目用 blind bundle（現 implementation head `c53bd989b41d0b35df83de8c2a24db5cb5c7ac38`）: 同じ source から生成し、ローカル固定済み（未昇格）。送信側の別 process fetch で全 file の hash 一致（blind 44 file、判定 47 file。共通の 44 file は同じ bytes）。blind bundle は暫定 C′ 2 巡目が取得した（fetch passed。閲覧した範囲は §8）。判定用は判定 C の最終証拠ラウンドが取得（fetch passed）・閲覧した（確認済み）。blind bundle は所見を含まず、範囲内の HANDOFF を diff から除いて凍結版の HANDOFF を収録し、前巡の head `79197c09d373240733b12931a507b2ab946fccbb` からの修正差分（同じ HANDOFF を除く）を加えた。発見 C・判定 C の所見と C′ の前巡の監査記録は収録しない。取得案内は判定用と C′ 用を分けて同一 PC の担当へ非公開で引き渡す。
- 判定 evidence（暫定段）と暫定 C′ 1 巡目用 blind bundle（head `79197c09d373240733b12931a507b2ab946fccbb`）: 同じ source から生成し、ローカル固定済み（未昇格）で保持。送信側の別 process fetch で全 file の hash 一致（blind 38 file、判定 41 file。共通の 38 file は同じ bytes）。blind bundle は暫定 C′ 1 巡目が取得し全 38 file を検証した（確認済み）。判定用は Phase D が取得・閲覧した（確認済み、§9）。現 head の合格証拠には流用しない。
- 暫定 C′ 1 巡目の監査記録（head `79197c09d373240733b12931a507b2ab946fccbb`、所見あり。blind bundle には収録しない）: 無加工の原記録 1 file をローカル固定済み（未昇格）。差し戻し対応の B が取得・閲覧済み。取得案内は blind 用と分けて非公開で、次の暫定 C′（自身の前巡の指摘としてだけ）と Phase D へ引き渡す。暫定 C′ 2 巡目が取得（fetch passed）・閲覧した（確認済み）。
- 暫定 C′ 2 巡目の監査記録（現 implementation head。blind bundle には収録しない）: 無加工の原結果と起動 prompt の 2 file をローカル固定済み（未昇格）、送信側の別 process fetch で hash 一致、最終 C′ が取得（fetch passed）・閲覧した（確認済み）。取得案内は非公開で、Phase D へ引き渡す。
- 最終全 EditMode（高コスト証拠）の生記録（現 implementation head。所見・判定を含まない）: ローカル固定済み（未昇格）、送信側の別 process fetch で全 11 file の hash 一致、判定 C の最終証拠ラウンドが取得（fetch passed）・閲覧した（確認済み）。取得案内は非公開で、判定 C の最終判定（最終 C′ 用 blind bundle の入力にも使う）と Phase D へ引き渡す。
- 判定 evidence（最終証拠ラウンド）と最終 C′ 用 blind bundle（現 implementation head）: 判定 C が判定を始める前に同じ source から生成し、ローカル固定済み（未昇格）。送信側の別 process fetch で全 file の hash 一致（blind 55 file、判定 58 file。共通の 55 file は同じ bytes）。blind bundle は、暫定 C′ 2 巡目の blind bundle と同じ bytes の 43 file、最終 C′ 用に書き直した README、最終全 EditMode の生記録 11 file で、所見を含まない。範囲内の HANDOFF は diff から除き凍結版を収録した。前回の C′ から implementation head は変わらないので修正差分は無い。発見 C・判定 C の所見と C′ の前巡の監査記録は収録しない。判定用は blind と共通の 55 file に暫定段の judgment/ の 3 file を加えたもの。判定用は Phase D が取得・閲覧した（確認済み、§9）。blind bundle は最終 C′ が取得（fetch passed）したが、閲覧は一部（範囲は §8）。取得案内は判定用と C′ 用を分けて同一 PC の担当へ非公開で引き渡す。
- 最終 C′ の監査記録（現 implementation head。blind bundle には収録しない）: 無加工の原結果と起動 prompt の 2 file をローカル固定済み（未昇格）、送信側の別 process fetch で hash 一致、Phase D が取得・閲覧した（確認済み、§9）。DR1 により次巡の C′ は行わない。
- 発見 C の固定入力: 1 巡目（head `8f4c2ba721c1d8ef095496aaac035fbfdb8c7348`）と 2 巡目（head `79197c09d373240733b12931a507b2ab946fccbb`。完全 diff・stat・name-status・1 巡目 head からの修正 diff・機械検査・Unity 占有の観測）をローカル固定済み（未昇格、所見なし）。2 巡目は送信側の別 process fetch で全 file の hash 一致、発見 C 2 巡目の続きが取得・閲覧済み。3 巡目（現 implementation head。完全 diff・stat・name-status・前 head からの修正 diff・機械検査に、起点 filter 1 回の生証拠（Unity 占有・results.xml・unity.log・step.json・runner の stdout と exit・31 case の照合）を同じ bundle に収録）: ローカル固定済み（未昇格、所見なし）、送信側の別 process fetch で全 15 file の hash 一致、現 head の判定 C が取得・閲覧済み（確認済み）。それ自体は判定 evidence ではなく、起点 filter の生証拠は判定 C が採用して判定 evidence に収録した。
- 発見 C 2 巡目の続きの起点 filter の生証拠（head `79197c09d373240733b12931a507b2ab946fccbb`。results.xml・unity.log・step.json・runner の stdout と exit・起動前の Unity 占有・§7 の照合表との対応）: ローカル固定済み（未昇格、所見なし）。送信側の別 process fetch で全 9 file の hash 一致、判定 C（暫定段）と Phase D が取得・閲覧した（確認済み、§9）。判定 evidence ではない。
- 判定 evidence を取った head `79197c09d373240733b12931a507b2ab946fccbb` は、push しないローカル tag `evidence/s9a2-streaming-benchmark-runner/1` で到達可能に保つ。
- 決定記録 DR1（版 1。owner、2026-11-30。適用時点はこの記録 commit。凍結 §2 の「A3 後の決定記録・例外承認: なし」は凍結時点の記述で、A3 後の決定記録はこの欄に置く）:
  - owner の原文（全回帰の生の結果と最終 C′ の閲覧範囲の説明を受けた後）: 「流石にやり直しはベネフィット薄すぎると思う 実装目的のテストが出来てりゃええす そうでないならやり直すのもやぶさかではないが 出来てるなら受け入れ」。
  - (1) 全回帰: 最終全 EditMode の run（§7 の高コスト証拠の実行記録）を、凍結 §5 の全回帰の規定結果として条件付きで受け入れる。条件は実装目的のテストができていること。記録担当が凍結記録と照合した結果、条件を満たす: 対象の Runner 7・Metrics 24 の 31 case は起点 filter の run（§7 の判定 C 暫定段）と本 run（§7 の最終証拠ラウンド）の双方で Passed、実 Controller の小疎通は動作確認 r3 で凍結の手表と一致、AC1〜AC7・F1〜F3・B4 の fixture と構造・差分の検査は §7 の判定 C の記録で満たす。凍結 §5 は、反証がなく step failed・非 0 exit・他の Skipped / Inconclusive がある場合に理由を特定して owner の裁定まで全回帰を未判定とすると定める。この裁定はその手続きの中の判断で、凍結条件の意味・合否を変えない（凍結 §5 の「対象 case が全て Passed、かつ全体に Failed が無い」は満たす）。変えずに残すもの: XML の Inconclusive 25（Vfx PlayTests、`No graphics device`）と Skipped 35（Explicit）、step `status=failed`・`exitCode=1`、Unity exit 2、runner exit 1。これらを Passed・exit 0 に読み替えない。全件実行の実行担当が Phase B と同じモデルだった逸脱（§7 の最終証拠ラウンド）も逸脱として残す。
  - (2) 最終 C′: §8 の最終 C′ の監査記録を、閲覧範囲（§8 の「閲覧範囲」と「監査記録の読み方に関わる制限」）を明示した最終 C′ として数え、C′ をやり直さない。理由は owner の原文のとおり、目的のテストができていればやり直しの利益が薄いこと。旧引継ぎ票の記録担当の推奨（数えずにやり直す）は採らない。監査担当の結論は未判定のままで、監査担当は GO を述べていない。未読の範囲と、前巡と同じモデルの再利用は変えずに残す。
  - スライスの扱い: 判定 C は GO（§7）。最終 C′ は DR1 (2) で数えた監査記録で、阻害指摘は無く、未判定とした理由に挙げた全回帰の扱いは owner が DR1 (1) で裁定した。両方が揃ったとして Phase D へ進む。この扱いは owner の裁定によるもので、監査担当の GO ではない。
  - 状態: 適用済み。C′ 用決定記録として渡す次巡の C′ は無い。
- 決定記録 DR2（版 1。owner、2026-11-30。適用時点は Phase D の記録 commit）:
  - owner の原文: 「9a-3の前に小さいスライス作ってそこで直そうか blockerなしとして phaseDやってマージして後始末頼む 最後に新スライス向けのphaseA3凍結前までのプロンプト教えて」。
  - 対象: PR #229 の head `d7d079b0a4b14d46ca2518a7f176160358c2fa98` への外部レビューの P1（模型が作れない pending を新規に現れた Tick では検出せず、配送の検査に当たる前に観測が終わる列を有効と扱う。issuecomment-7277096375 と issuecomment-7277270219、§9）。
  - 裁定: S-9a-2 の blocker にしない。本スライスでは実装を直さない。S-9a-3 の実測の前に、別の小スライス（小計画 §4 の S-9a-2b）で直す。
  - 凍結条件との関係: 凍結 AC6 は検出範囲を列挙して汎用 trace validator を対象外にしており、P→Q の新規 pending が模型で作れるかはその列挙に無い。この裁定は後続への移送で、凍結条件の意味・合否を変えない。DR1 は変えない。
  - 状態: 適用済み。C′ 用決定記録として渡す次巡の C′ は無い。
- 引継ぎ票: Phase D を実行中（§9）。残りは harvest（小計画 §4・§5）、本 HANDOFF の削除、PR の更新と push、`develop` へのマージ、task の終了、後始末で、どれも Phase D の担当が owner の指示（DR2 の原文）で行う。本 HANDOFF の削除の後の状態は PR #229 の本文に書く。次のスライスは小計画 §4 の S-9a-2b の Phase A（本 Phase D では作らない）。Unity の実行は含めない。

## 1. 目的と対象外

- 目的: Streaming の純政策ベンチマークで、実 Controller を測る前に、距離政策の期待集合と件数計測が小さい決定的な入力列で正しいことを確かめる。
- 利用者: 後続スライスで Controller の件数を測り、その結果を判定する開発者。
- 対象外: 24 workload と結果、予算合否、時間・確保、実 backend の妥当性、Runtime・共通 Harness・Telemetry・DebugStudio の変更。
- 現況: S-9a-1 の模型は program §5.1 で固定済み。Add/Remove は正の遅延で配送され、配送時に Controller の await 継続が同期実行される。模型は要求履歴・priority を持たず duplicate は完了済み task を返す。zero delay はこの runner の入力範囲外とする。実 backend の取消や失敗を再現しない。
- UC: 開発者が test fixture と focus の Tick 列、停止 Tick、候補、settings、正の Add/Remove 遅延、観測終了 Tick を開発時に宣言する。決定的な異なる入力列で計測器を検証するため各入力が必要。集合、完了、各件数と収束は自動導出し、期待値は手計算した test 側の定数として与える。実行時の手入力・設定画面は不要。

## 2. 意思決定と受け入れ境界

- 問い: Controller と模型が接続でき、独立した集合 oracle と件数 runner が、手計算可能な時系列の正常・異常を正しく識別できるか。
- 不変条件 I1: Oracle は Controller、既存距離 helper、Controller の並べ替え・要求実装・backend の状態を呼ばない。候補中心と focus の XZ 座標と半径から二乗距離を double で計算し、半径の二乗以下なら集合に含める。有限の座標と半径に限定する。精度差により境界が変わりうる一般 float は実物との完全一致を主張せず、自己 test は厳密に手計算できる入力を使う。既存の `GetNearestFocusDistance`、`CompareByDistance`、fixture の `WithinRadius` が共通誤りを持ちうる経路であり使用しない。I2: duplicate 発生を成功に変換しない。模型の duplicate は完了済み task を返し Controller の会計を崩しうるため、反復全体を FAIL・無効とし、その Tick を含め後続の計数は無効、それ以前の値も診断用に限定する。I3: snapshot の差で順序や priority を復元したと偽らない。正遅延と duplicate 不在が差分復元の前提。I4: 未完了の待ち・stale を 0 と扱わない。終了時に未完了として明示する。
- 成立条件: 実 Controller と模型の疎通、手計算の集合と時系列による各測定器の検証、異常を意図的に入れた検出、独立した Phase C による確認。
- Tick k: k=0 は初期状態、k>0 は focus[k] 確定後 `AdvanceTick` を 1 回呼ぶ。配送列は直ちに添字で読み取る。配送後・要求前 snapshot P[k]、`Tick` 呼び出し、要求後 snapshot Q[k] の順。観測の読み口は `IsLoaded` の計数に含めない。正遅延の時のみ Q の新規 pending と P の差で発行 id を求める。stale はその Tick の focus で算出した retain に対し各 Add 配送を検査し、同じ配送内の後続 Remove で未ロードになる場合は 0 Tick。前回 focus を使わない。
- 指標: backlog は Q の desired のうち未ロードかつ Add pending が無い id。最大 in-flight は Q の pending Add 数。問い合わせと要求数は累計差。発行可能は P の desired かつ未ロード、Add/Remove pending とも無しの id で、枠満杯でも個々の候補として含む。長い未発行は P の発行可能 id が Q でも未発行である連続 Tick 数を最大化し、即発行は 0、2 Tick 見送って発行は 2 とする。連続性は発行可能でない Tick、desired 離脱、または発行で切る。距離順違反は P の発行可能集合のうち、発行された id より距離が小さい未発行 id の組数（同距離は違反としない）。要求の順序や priority は検査しない。
- desired 待ち: id ごとに desired に入った Tick を開始 e とし、離脱直前または観測終了までを一つの連続区間とする。初回ロード待ちは区間中の最初の P または Q が loaded の Tick から e を引く。同期限 Add→Remove の配送途中だけの loaded は数えない。開始時 loaded かつ Remove pending でも初回ロード待ちは 0、後の再ロードは初回値を上書きしない。発行待ちは観測済みの **各実 Add 発行 Tick − e** の最大を数える。区間中に複数発行があれば全てを計数する。desired 区間が観測終了まで続いても、すでに観測した発行待ちと確定した初回ロード待ちは最大に含め、区間継続中であることを別に報告する（観測区間外の未来の最大は主張しない）。実発行なしでロード達成後に desired を離脱した場合だけ `発行不要` とする。未発行のまま観測終了した継続区間は `発行なし・継続中`、未発行・未達で desired を離脱した区間は `発行なし・離脱` とし、それぞれ件数を残す。ロード未達で離脱した場合は `ロード未達・離脱`、観測終了時に未達なら `ロード未達・観測中断` とし、確定値 0 と混同しない。発行済みでもロード前に観測が終われば発行待ちを保持し、ロード待ちは未達・観測中断として別に記録する。再入時の Add pending は仮の状態であり、区間が閉じるまで発行不要と確定しない。観測された最大と未達・中断の件数を別に報告する。
- desired 区間の状態は発行有無 × 初回ロード達成有無 × 終了（離脱 / 観測終了で継続）の 8 通りを漏れなく扱う。発行ありの発行側は観測した発行待ち、発行なし・ロード達成・離脱は発行不要、発行なし・未達・離脱は発行なし・離脱、発行なし・継続はロードの達成有無によらず発行なし・継続中。ロード側は達成なら初回ロード待ち、未達なら離脱 / 観測中断を記録する。終了時にロード未達でも観測済みの発行待ちは捨てない。
- stale 残留: retain 外で配送した Add ごとに開始し、配送順中の Remove または後続 Tick の未ロードで終了、Tick 差を記録。途中の retain 再入は取り消さず別状態として記録する。観測末まで未ロードにならなければ未完了として明示。保留中 Add に既に Remove がある同期限配送は 0、配送後に初めて Remove を出す場合は正の遅延分。
- 収束: 停止 Tick s の P から開始し、P[k] で desired ⊆ resident ⊆ retain、Add/Remove pending が共に 0、かつ k の Tick が要求を出さない最初の k を、事後確認した収束 Tick とする。収束 Tick 数は k-s。これは program §5.3 の「次の Tick が要求なし」を同じ Tick の確認へ置き換える提案であり、S-9a-2 の harvest 時に program の収束・終端 50 Tick の起点・B4 を整合させる。確認 Tick に出た要求が 1 件以上なら収束ではない。終了時未成立は未収束。指定された閉区間 [a,b] は収束とは独立に集計する。各 Tick の Q の retain 外 resident 数と Add・Remove pending 数、P→Q の Add・Remove 要求数を別々に合計し、無効・未完了も別に返す。観測が b に達しなければ窓全体を未完了とする。後続の終端 50 Tick はその workload が窓を指定する。
- 受け入れ条件:
  1. 実 Controller + backend、1 候補 Add 3/Remove 1、maxInFlight 1: Tick 0 内 Add、Tick 3 配送後 loaded、Tick 3 で遠方へ移り Remove 発行、Tick 4 未ロード・両 pending 0。各 Tick の P/Q、要求累計と duplicate 0 を手表で照合。もう 1 列は Add 3 / Remove 1、maxInFlight 1、Tick 0 内・1 外・2 内・3 内・4 以降内。Tick 0 Add、1 Remove、3 の配送順 Add→Remove、同 Tick に再 Add、6 に Add 完了、要求累計 Add 2 / Remove 1、duplicate 0。Tick 2 に始まる desired 区間の再 Add 発行待ちは 1、初回ロード待ちは 4。P/Q の loaded と両 pending も手表で確認する。この列は finally の枠解放と再収束の確認であり、Remove ガード単独の証明ではない。
  2. oracle: 非対称座標、複数 focus 和集合、半径の内・境界・外、Y を変えても不変、同距離、空でない候補での空集合を、Controller/helper を通さない固定期待集合と照合。半径境界の比較と複数 focus の和の誤りを検出する失敗 fixture を含める。
  3. runner: 明示的な時系列から発行、照会差、最大 pending、backlog、連続待ち、距離違反（遠い id 発行・近い id 未発行の 1 組、同距離 0）、即発行 0 と連続 2 Tick 見送り、収束・未収束、区間残留の全値を個別の期待定数と照合。各 Tick の集合も照合し、同数だが ID が違う場合、前 Tick の持ち越し、同一入力の繰返しを検出する。失敗時は Tick と期待・実際の ID 差、値を出す。発行・ロード待ちは上記再入列に加え、loaded + Remove pending で再入して後に再 Add する列（開始 P の初回ロード待ち 0、次 Tick の再 Add 発行待ち 1）と、発行なし達成、未達、観測中断、同区間複数発行、Add 3 / Remove 1・M=1・Tick 0 内、1 外、2 内、3 外で Tick 2 の区間が発行なし・ロード未達・離脱となる列、および発行後ロード前の観測終了（発行待ちは保持、ロード待ちは未達・観測中断）を検証する。測定器の期待を oracle や Controller に計算させない。
  4. stale: Add 3/Remove 1、1 id、Tick 0〜2 retain 内、Tick 3 外では Tick 3 Add 配送が stale、Tick 3 Remove 発行、Tick 4 未ロードで残留 1。別列では Tick 3 前に Remove が発行済みで Tick 3 に Add→Remove が配送され残留 0。再入と終了時未完了も照合。
  5. duplicate の 3 種の少なくとも各 1 件はその Tick を FAIL・以後無効と記録、後の値を有効扱いしない。正遅延で snapshot 差から再構成した id と、test 用の既知の要求列を照合。配送 view は次の AdvanceTick 前に消費する。
  6. 観測入力と結果の識別: P[0] が模型初期状態（Tick 0、全 id 未ロード・両 pending なし・累計 0）と不一致、Tick の欠落・重複、duplicate が 0 なのに P→Q の resident が変化、既存 pending が消滅、新規 Add/Remove pending id 数が種別ごとの要求累計差と不一致、または直前 Q・配送列・次 P が模型と整合しない場合は、対象反復を入力不正として無効にする。配送は種別・順に適用するため同期限 Add→Remove は合法。検出はこの範囲に限り汎用 trace validator は作らない。遠い id の優先と未収束は入力が整合するなら有効な政策の結果として残す。duplicate は他の不整合より先に反復全体を明示 FAIL・無効とし、その Tick 以後の件数は無効、それ以前の値は診断用に残す。各場合について、意図的に期待する判定を返したとき NUnit の自己 test が Passed となることを確かめ、意図的な FAIL を Unity テスト自体の失敗と混同しない。
  7. 実装は Streaming の test 領域に閉じ、Runtime、asmdef、共通 Harness 等に変更しない。`#nullable enable`、日本語の設計意図と test の保証を記述する。
- B4 導出案（予算凍結は S-9a-3）: 停止 Tick s の P で `need` = desired のうち未ロードまたは Remove pending の個数、M = maxInFlight、A/R は正の遅延、D = max(A,R)。候補・settings 固定、模型への要求は当該 Controller だけ、duplicate・再入例外なし、focus が s 以降固定、各 Tick で Controller を呼ぶ模型の下で、保守上界 `D + ceil(need/M) * A` を提案する。s より前の Add/Remove と、s の retain 外への Remove は遅くとも s+D に配送される（保留 Add への Remove は両期限の遅い方）。s 以後 desired 外への Add は出ず、desired への新 Remove も出ない。s+D には desired の Remove は消え、以後 need 以下の残りを同時 M 件、A Tick 以下の波で運べる。s で loaded かつ Remove pending でない desired は失われない。最後の配送後の同 Tick は要求なしの確認にも使える。さらに Oracle の desired・retain と Controller の集合、および Oracle の距離順と Controller の順序が、その入力の全候補・focus・該当 Tick で一致する領域に限る。float の丸めで半径境界・距離順が変わりうるため、有限値というだけでは保証しない。S-9a-3 は測定前に独立した根拠で各 workload の成立域を確認するか、曖昧な結果を別分類する。測定後に不都合な結果を前提違反として消さず、測定結果と適用可否の根拠を併記する。これは条件付きの静的な導出案で、実 Controller の有限試行だけを証明としない。停止時既存の外側 Add で枠が満杯、両 pending、Remove 中の desired への再入、need=0 安定を手表で検証し、A2・外部レビューが導出を検討する。
- 分割判断: 接続と計測器は独立に失敗しうるが、接続は計測器を実対象へ適用する最低条件で、同じ小さい test と同一 Phase C で判定できる。program の約 500 行に対し計画は約 800〜1,050 行で 50% 以上増える見込み（実 Controller の接続と Metrics 分離・失敗経路の test を含む）。構造警報を認識した上で今回の問いと証拠が一体のためスライスは分割しない。Metrics 内は入力検証と集計の責務を分けて記述し、独立変更理由が混在すれば Phase A に戻す。workload 実測は別スライスのままとする。
- 判定の優先順: 信頼できる必須 case の Failed、または AC・常時契約への具体的な反証があれば、exit の値にかかわらず NO-GO。反証はないが必須 case が未実行・欠落・Skipped・Inconclusive、XML 不在・不整合、終了異常などで証拠が不足する場合は未判定。GO は AC1〜7 全件の証拠と全 EditMode の規定結果、構造・差分検査が揃い阻害反証がない場合だけ。Unity の XML・step とプロセス終了結果はそれぞれ記録する。
- 停止: 契約の変更、ゼロ遅延対応、Runtime hook が必要、独立な期待の導出不能、接続の前提が破れる場合は B を止め A に戻す。A3 後の決定記録・例外承認: なし。未決事項: なし。C' は B/C と異なるモデルの独立担当を割り当て、条件を満たせなければ未実施とする。

## 3. 責務マップ

- `Tests/Streaming/Benchmark/StreamingBenchmarkOracle.cs` 新規 0→約 100 行: 候補と focus から集合と距離を独立計算。test 内、実行ごとの寿命。Runtime のデータ型のみ依存。
- `StreamingBenchmarkRunner.cs` 新規 0→約 150 行: Tick 順序と実 Controller・backend 接続、snapshot 採取。1 反復の寿命。backend と Oracle を利用。
- `StreamingBenchmarkMetrics.cs` 新規 0→約 200〜300 行: 同一形式の P/Q、配送列、counters と oracle の desired・retain 集合および id ごとの最小二乗距離を受け取り AC6 の入力検証と純集計を行う。duplicate と入力不正を先に検出し、無効な列を計数に渡さない。入力検証は Metrics の内部責務とし、別の汎用 validator は作らない。配送 view は次の AdvanceTick 前にコピーする。実接続と手書きの異常列の両方が同一集計経路を通る。test は配送を記述し、期待値を集計器や oracle から生成しない。
- 対応 test 群 新規 0→約 350〜500 行: 手表と異常列、実 Controller 接続。test case がそれぞれ独立した保証を持つよう分ける。500 行・3 責務・50% 増を超える場合は理由を構造レビューで再評価。
- 既存 backend 416 行: 原則変更なし。履歴追加なし。新規型は既存 `OneStarMaker.Tests` 内、公開 API と asmdef を増やさない。

## 4. 実装計画

接続 test を先に作り、その後 Oracle と固定期待、runner と既知列の自己 test を作る。観測不能な順序・priority を要求しない。B は Editor compile まで、Unity test は C。差し戻し時は §2 の停止線に従う。

## 5. テストとレビュー計画

- 手計算 fixture の最小基準（実装者は case ID を維持し期待値を test に明記する）:
  - F1: 2 id A/B の中心は (0,0,0)/(1,0,0)、常時 focus (0,0,0)、load 半径 2、unload 半径 3。共に常時 desired・retain、初期未ロード、M=1、Add/Remove 遅延とも 1。Tick 0 P は空、Q で A pending、Tick 1 P は A loaded、Q で B pending、Tick 2 P は A/B loaded・pending 0、Q で要求なし。各 Tick の IsLoaded 差は 2、Add 要求は 1/1/0、Q backlog は 1/0/0、pending Add 最大 1、発行待ちは A=0/B=1、ロード待ちは A=1/B=2、停止 Tick 0 から収束 2。集合も各時点で照合し、同数異 ID を失敗させる。
  - F2: Tick 0 の P で A/B は発行可能、距離 A=1/B=2、Q で B のみ Add pending。順序違反は 1 組、A の未発行連続は 1。A/B が同距離なら違反 0。入力は合法で、政策の観測結果は有効。
  - F3: AC1 第2列と AC4 の stale 0/1、上記の loaded + Remove pending 再入の値、および AC6 の不正・duplicate の分類を個別に照合する。P[0] は初期状態で、Tick 0 に A を Add（遅延 1）、Tick 1 の配送後は focus を外へ移し、観測区間 [1,2] の両 Tick で同一の A が retain 外 loaded、両 pending と要求が 0 の合法な不良政策列なら、未収束でも残留合計 2・pending 合計 0・要求合計 0。終了が Tick 1 なら窓未完了。
- 固定 fixture は各 AC ごとに case ID と入力、Tick 毎の期待 P/Q・配送・値を test 内に手書きし、判定 C が一覧と test の対応を確認する。非ゼロ値だけでなく 0・未完了も明示する。B4 の少なくとも M=1、A=2、R=2、s の P が desired 2 個とも loaded かつ Remove pending の場合、need=2、D=2、上界 6 を手計算する。具体列は A/B の中心 (0,0,0)/(1,0,0)、内 focus (0,0,0)、外 focus (20,0,0)、load 半径 2、unload 半径 3 で、Tick 0 に A Add、2 に A 完了・B Add、4 に B 完了、5 に focus を外へ動かして A/B Remove、6 に戻り停止（s=6）、7 に両 Remove 完了・A Add、9 に A 完了・B Add、11 に B 完了・要求なし。実収束は 5、上界は 6。need=0 で保留なしの安定状態の実収束は 0、上界は 2 として過大評価を許す。
- 差し戻し起点 filter: `OneStarMaker.Tests.Streaming.Benchmark`。判定必須: 上記 fixture 全件と最終全 EditMode。全回帰除外なし。C は XML の実行名と各 AC・F1〜F3 の対応を確認し、該当 case は全て Passed とする。0 件・欠落・Skipped・Inconclusive は証拠不足、Failed は失敗と区別し、いずれも GO にしない。名前の接頭辞だけを証拠としない。
- Phase C: `pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Streaming.Benchmark` と `pwsh tools/run-tests.ps1`。Editor バージョン、head、XML・log・step と runner exit / Unity exit を保存し独立判定。全回帰では XML の整合性・実行集合・Failed/Skipped/Inconclusive の全件と各理由を照合する。対象 case が全て Passed、かつ全体に Failed が無いことが必要。信頼できる XML の Failed は step や exit の値に優先して NO-GO。反証がなく step failed・非 0 exit・他の Skipped/Inconclusive がある場合は成功に読み替えず、理由を特定して owner の裁定まで全回帰を未判定とする。XML 不在・壊れ・0 件も反証がなければ未判定とし、stall は定められた停止規則に従う。実行前に Harness README の native stall 停止規則を読む。動作確認は B 完了後に新 session が対象 head の小さい疎通を実行して生記録を残す。未知の接続経路は未確認、初回確認は Phase C。疎通できなければ基盤・契約・実装欠陥を分け A へ戻す。
- 高コスト証拠: 最終全 EditMode。判定 C は先に非高コストの必須 case を実行し、暫定 C' の後、同じ head で全回帰を一度取得し、判定 C の最終判定と最終 C' を行う。独立期待は AC の手表と test 定数、XML/log/step を固定対象とする。照合 script は不要（固定された小規模 case と test 名・結果・AC 対応表を C が直接照合）。fixture 本体と期待値は通常の test code、判定 evidence は Artifact Storage の規則に従う。
- 人間の視覚判断: なし。機械検査: `pwsh tools/docs-audit.ps1` と `pwsh tools/contract-audit.ps1`。
- A0/A1: Codex / OpenAI。C' は B・判定 C と異なるモデルを使う独立担当の枠を予約する。具体モデルは各 Phase 開始時の利用可能性で選び、条件を満たせなければ未実施とする（本スライスは normal risk）。

### 5.1 A2 の独立レビューと A3 の採否

目的レビュー（GPT-6.2-sol / OpenAI、目的と利用者原文 hash `6aae08a2b558a1edbc518af3a0ca4c1cd76b446986222d967bc29fcf008655f3`）: 同数異 ID、境界、反復、診断を採用する。実 Controller は目的レビューの最小案では不要だが、模型と実対象の適合確認は依頼の明示条件のため採用しない。利用者の実行時の座標入力や手計算は不要とし、fixture 開発時の宣言と区別する。

アーキテクチャレビュー（GPT-6.2-astra / OpenAI、base `61a1b6adf40c8f83b58778fd7cc5bfc2eec59617`、copy SHA256 `bc26be7bd5111f0371ba84789e6aafeaf0cb9f832a78cf15757b405eee0e9c9f`）: 未発行 Tick、未収束の窓、集計の入力境界、再入の待ち、B4 導出時期、接続 test の観測限界を採用。変更後を同担当が copy SHA256 `4157bcb67a305c6c92a0c50f105e4b3588aa945e979f613ccc7b1af9074524bd` で再レビューし、B4 に Controller 単独所有等の前提、発行可能集合、既 loaded 再入と同期限配送のロード達成時点を明示する指摘を採用した。修正は対象観点の明確化であり新たな責務を増やさない。

外部計画レビュー P1〜P4（PR #229、head `91f556c`）: P1 は数値表現と B4 の成立領域、P2 は desired 区間の初回ロードと実発行待ちの分離、P3 は入力不正・政策結果・duplicate の区別、P4 は harvest での収束定義の置換として採用。Phase C の自己点検で、必須 case の Skipped/Inconclusive、全回帰 XML と exit の不一致、意図的な FAIL の自己 test の読み違いを追加で明確化した。目的・利用者は不変。これらは計数と判定に影響するため、アーキテクチャ・測定観点を同担当が base `61a1b6adf40c8f83b58778fd7cc5bfc2eec59617` と固定 copy SHA256 `d9fc49bb2cec46432d353557b0ffae1fd408b569d7de6897a12a3ca4c8c3c7c0` で再レビューした。観測終了時の達成値保持、Failed と証拠不足の優先順、正遅延における P/Q の不変条件、距離順集計への距離入力を補う指摘を採用。修正 copy SHA256 `e81feefa73810bfec6880393610a8bb9a218f39b4b42b472fed1e365b88fe215` を同担当が再照合し、4点の解消と合法な配送列・F1・判定優先順の整合を確認した。その後は F3 の窓の期待値と高コスト証拠の実施順を具体化した。外部採否は owner の凍結指示を受け Q1〜Q4 を下記のとおり反映。

外部レビュー Q1〜Q4（revision 2、head `e275b7c`）: Q1 は発行なし・離脱の状態と具体列、Q2 は P[0] の初期状態の検証、Q3 は規模警報と AC6 の Metrics 内への責務配置、Q4 は実収束 5 の固定列として採用。目的・利用者は変更しない。Q1/Q2 は既存の区間会計・模型の前提の明確化、Q3 は既存 Metrics 内への配置の明示、Q4 は既存受入例の具体化であり、前回のアーキテクチャ・計数レビューの論点を変更しないため、追加 A2 再レビューは不要と判断した。owner がこのレビューを踏まえて凍結を指示した。

## 6. Phase B 実装結果

- Streaming test 領域に独立 Oracle、実 Controller と backend の接続 Runner、入力検証と件数集計の Metrics、固定期待の test を追加した。Runtime、asmdef、共通 Harness、Telemetry、DebugStudio は変更していない。
- 構造（implementation head `79197c09d373240733b12931a507b2ab946fccbb`）: Oracle 52 行、Runner 80 行、Metrics 239 行、test 463 行。凍結した 3 責務に置き、入力検証は Metrics 内に閉じた。実装・test 合計 834 行で凍結時の規模見積り内。配送 view の即時コピー、正遅延の snapshot 差、duplicate 優先と無効化、未完了の別計数を実装した。
- test 対応: `StreamingBenchmarkRunnerTests` は AC1・AC2・F1・F3 と B4 の実 Controller 列、`StreamingBenchmarkMetricsTests` は F2・F3 と AC3〜AC6 の手書き正常・異常列を持つ。各期待値は test 内の定数であり、実行結果・全件対応の判定は C の責任。
- Editor 6000.6.9f1（head `8f4c2ba721c1d8ef095496aaac035fbfdb8c7348` の記録）: 最終ソースで recompile は up_to_date、recompile_status は failed=false / compilationFailed=false / errors=[]。console ground truth は compiling=false、compilationFailed=false、consoleErrors=0。dirty な Scene と asset はなく、今回起動した Editor の終了と lockfile 消滅を確認した。初回の LFS pointer 由来の compile error は対象 DLL の LFS 復元後に解消。
- head `79197c09d373240733b12931a507b2ab946fccbb` のコンパイル: Editor compile は未実施。確認時点（2026-11-30 07:33 と 07:36 +09:00）で別 checkout（s44c）の Unity Editor が稼働中で、並走を避けて起動しなかった。代わりに Unity 同梱の C# compiler で、この worktree の Editor が最後に書いた `OneStarMaker.Tests` の response file を使い、出力先だけを一時 directory に変えて offline compile した。exit 0、error 0、Streaming/Benchmark の file の警告 0（他の file の警告 26）。参照 assembly は以前の Editor compile の生成物で、Editor compile の代わりにはならない。
- `contract-audit`: errors=0 / warnings=0。`docs-audit`: errors=0、他 HANDOFF の既存警告 2 件（両 head で同じ結果）。Unity test・Build は未実行（Phase C）。
- 動作確認（Phase B の後）: 未実施は `なし`。B 以外の新 session の実行担当が head `8f4c2ba721c1d8ef095496aaac035fbfdb8c7348` で 1 回実行。この worktree の Editor 6000.6.9f1 を起動し、`tools/unity-editor.cmd eval` で `StreamingBenchmarkRunner`（実 `WorldStreamingController` + `StreamingBenchmarkBackend`）に AC1 第1列（1 候補、Add 3 / Remove 1、maxInFlight 1、Tick 0〜2 内・3〜4 外）を流し、Metrics を窓 [3,4]・停止 3 で集計した。Unity test runner・batch test・Build は使っていない。生の観測: Tick 0 Q で A Add pending（Add 累計 1）、Tick 3 配送 Add:A・P loaded・Q で Remove pending（Remove 累計 1）、Tick 4 配送 Remove:A・P/Q とも未ロードで両 pending 0、duplicate 3 種は全 Tick 0。Metrics は Valid、Convergence 1、StaleCompleted 1、MaxStaleTicks 1、WindowComplete。凍結 AC1 第1列・AC4 第1列の手表、および head の test 定数との差は無し。事後に dirty asset・Scene は無く、Editor の終了と lockfile 消滅、`git status` 空を確認。合否は Phase C が判定する。
- 動作確認の訂正: 最初の記録（r1）の「起動時に Unity process 無し」「別 process は終了後に出現」は誤り。別 checkout（s44c、別 project path）の EditMode batch test（2026-11-30 07:16:06 +09:00 起動）が先に稼働しており、本担当の Editor（07:16:54 起動）と並走した。起動直前の process 確認は出力が残っておらず、不在の根拠にならない。観測値は r1 と同じ生出力で、Unity は再実行していない。実行担当のモデルは Claude Opus 5.5（`claude-opus-5-5`）。不確かさ: 測定は Editor 内の純 C# で Tick は呼び出しで進むため、並走が値を変える経路は見当たらないが未確認。本担当の Editor が s44c の batch test の所要・結果へ与えた影響も未確認。同じ project・lockfile・TestResults の共有は無い。他 process には触れていない。
- head `79197c09d373240733b12931a507b2ab946fccbb` では動作確認を再実行していない（その後に判定 C が取った小疎通は §7）。Runner、Oracle、模型の file は `8f4c2ba721c1d8ef095496aaac035fbfdb8c7348` から不変で、実 Controller 接続と Runner の経路は変わらない。上の観測は head `8f4c2ba721c1d8ef095496aaac035fbfdb8c7348` のもので、他の head の観測とは扱わない。
- B result は head ごとに同一 PC の Artifact Storage にローカル固定し、非公開の取得案内を用意する。取得・閲覧の状態は §0。
- head `79197c09d373240733b12931a507b2ab946fccbb` の Phase B 担当・モデル・ベンダー: Claude Sonnet 5.5（`claude-sonnet-5-5`）、Anthropic。

### implementation head `c53bd989b41d0b35df83de8c2a24db5cb5c7ac38`

- 変更は Streaming test 領域の 3 file（+165 / -11）。Metrics の配送検査は、Add は保留があってその時点で未ロード、Remove は保留があってその時点でロード済みであることを求める。実 Controller の fixture は全 Tick の P/Q・配送・desired と retain を手表の定数で照合し、B4 の 2 列は Tick ごとの値と集計値も照合する。不正な配送列の test を 2 件加えた。Oracle、Runner、模型、Metrics の結果型、Runtime、asmdef は不変。
- 起点 filter のこの slice の case は 31（Runner 7、Metrics 24 = Test 16 と TestCase の 8 case）。§7 の照合表の 29 case に `AC6_同期限の配送順が逆の列は次のPが最終集合と一致しても拒む` と `AC6_ロード済みのidへのAdd配送を拒む` が加わる。
- 構造: Oracle 52 行、Runner 80 行、Metrics 242 行、test 614 行（Runner 310 / Metrics 304）。責務と配置は不変。合計 988 行は凍結時の見込み内。test 群は §3 の 500 行を超えた。再評価: 超過の理由は §5 の固定 fixture の Tick ごとの手表の照合と不正列の追加で、実 Controller 接続の test と手書き列の test という 2 file の責務は変わらず、分割しない。
- コンパイル: Editor compile は未実施。確認時点（2026-11-30 08:22 と 08:23 +09:00）で別 checkout（s44c）の Unity が稼働中で、起動しなかった。Unity 同梱の C# compiler の offline compile（前の head と同じ方式、参照 assembly は以前の Editor compile の生成物）は exit 0、error 0、Streaming/Benchmark の警告 0（他の file の警告 26）。Editor compile の代わりにはならない。
- `contract-audit`: errors=0 / warnings=0。`docs-audit`: errors=0、警告 3 件（HANDOFF の整理時期。本 HANDOFF の §7・§8 が埋まった 1 件が増えた）。
- Unity test・Build は未実行（Phase C）。追加・変更した期待値は凍結列と模型の規則からの手計算で、実行では確かめていない。動作確認は B の時点では未実施（下の動作確認 r3 で実施）。
- Phase B 担当・モデル・ベンダー: Claude Sonnet 5.5（`claude-sonnet-5-5`）、Anthropic。
- 動作確認（Phase B の後、r3）: 未実施は `なし`、期待との差は無し。B 以外の新 session の実行担当（Claude Opus 5.5、`claude-opus-5-5`）が worktree HEAD `65a33cb137a9b4f6b04502ce0635f47daadaf3e6`（implementation head からの差分は HANDOFF だけ）で 1 回実行。2026-11-30 08:29 +09:00 は別 checkout（s44c）の判定 C の scenario run が Unity を使っていたので起動を見送った。12:16 +09:00 に Unity process 0、lockfile 無し、s44c の session 無しを確かめてから、この worktree の Editor 6000.6.9f1 を起動した。Editor compile は起動時に走り、isCompiling=False、compilationFailed=False、Console の error 0 件（warning 37 件）。読まれた `OneStarMaker.Tests.dll` は起動後に書かれ、`AC6_ロード済みのidへのAdd配送を拒む` を持つ。`tools/unity-editor.cmd eval` で、動作確認 r2 と判定 C の小疎通と同じ bytes の eval を 1 回送った。`StreamingBenchmarkRunner`（実 `WorldStreamingController` + `StreamingBenchmarkBackend`）に AC1 第1列を流し、Metrics を窓 [3,4]・停止 3 で集計した。生の観測は Tick 0 の Q で A の Add が pending、Tick 3 に Add:A を配送して P loaded、Q で Remove pending、Tick 4 に Remove:A を配送して P/Q とも未ロードで両 pending 0、duplicate 3 種は全 Tick で 0。Metrics は Valid、Convergence 1、StaleCompleted 1、MaxStaleTicks 1、WindowComplete。eval の結果は判定 C の小疎通の出力と同じ文字列。凍結 AC1 第1列・AC4 第1列の手表、および現 head の test `AC1_配送後の状態と要求を実Controllerで観測する` の P/Q・配送・Stale・Convergence の定数との差は無し。この eval は Tick ごとの desired/retain 集合と要求を出さないので、それらは比べていない。事後に dirty な asset・Scene は無く、Editor は `Exit(0)` から 18 秒で終了し、lockfile も消えた。`git status` は空。Unity test runner・batch test・Build は使っていない。生記録は同一 PC の Artifact Storage にローカル固定した（未昇格、取得状態は §0）。Editor の command line の access token・session と、import worker の license・machine の ID は伏せた。他の process には触れていない（CLI 常駐の `unity.exe --internal-identity-serve` も止めていない）。合否は Phase C が判定する。

## 7. Phase C

### 発見 C 1 巡目（implementation head `8f4c2ba721c1d8ef095496aaac035fbfdb8c7348`）

- 種別: 発見 C。GO 判定はしない。C′ は起動しない。担当: B と異なるモデルの新 session（Claude Opus 5.5）。
- 入力: 凍結 Phase A snapshot（取得し、payload が凍結 commit の HANDOFF と同一 bytes であることを確認）、B result、動作確認の訂正版 r2（取得・閲覧済み）、上記の発見 C 1 巡目の固定入力。base / head と HEAD までの差分が HANDOFF だけであることを確認。
- 機械検査: `contract-audit` errors=0 / warnings=0。`docs-audit` errors=0、他 HANDOFF の既存警告 2 件。
- Unity test: 未実行。下記の阻害指摘は静的に確定し、差し戻しが決まったため起点 filter も含め実行しなかった（判定必須は全件未実行）。
- 構造: 責務マップと一致（Oracle 52 / Runner 80 / Metrics 234 / test 421 行、Streaming test 領域の既存 namespace、asmdef・Runtime 変更なし）。Metrics は入力検証と集計を 1 メソッドに持つが凍結した配置どおりで、独立変更理由の混在とは判断しない。Oracle は候補 `Volume.center` の XZ を double で計算し Controller・helper を呼ばない（I1 適合）。`#nullable enable`・`record` なし・待機なし。
- 動作確認: 生記録の値は凍結 AC1 第1列・AC4 第1列と head の test 定数に一致。並走の不確かさは、測定が Editor 内の純 C# で Tick を呼び出しで進めるため値への経路は見当たらず、阻害しない（判定 C の Unity test で再観測される）。

現在の問いを阻害する欠陥（B 適応、Phase A 再開なし）:

- D1（AC5・AC3）: snapshot 差から再構成した Remove の発行 ID（`TickResult.IssuedRemove`、`StreamingBenchmarkMetrics.cs:82`）がどの test でも既知の要求列と照合されていない（test に `IssuedRemove` の参照が無い）。差分の向きや種別を誤っても全 test が通る。修正例: AC1 第1列の Tick 3 と第2列の Tick 1 で `IssuedRemove == {A}`、他 Tick で空を照合し、Tick ごとの Adds / Removes も定数で照合する。
- D2（AC2・I1）: retain（unload 半径）の境界を識別する fixture が無い。AC2 の全候補で Desired と Retain の期待が同じで（`StreamingBenchmarkRunnerTests.cs:80-81`、`:88`）、他の test にも load と unload の間・unload 境界上の候補が無い。`StreamingBenchmarkOracle.cs:45` が loadRadius を使う、または `<` で比較しても全 test が通る。修正例: AC2 に retain だけに入る候補（例: 二乗距離 30）と unload 境界上の候補（距離 6）を加え、Desired と Retain を別々の期待で照合する。
- D3（§2 desired 待ちの「区間継続中であることを別に報告する」、I4）: 発行または初回ロードを観測したまま観測終了まで続いた区間を示す値が結果に無い。`CloseInterval(continuing: true)`（`StreamingBenchmarkMetrics.cs:178-190`）は発行なし・継続中とロード未達・観測中断だけを数える。例: AC1 第2列の Tick 2 の区間は Tick 6 まで継続し発行待ち 1・初回ロード待ち 4 を最大に入れるが、継続中である事実はどこにも出ず、閉じた区間の値と区別できない。修正例: 継続中の区間数（または区間ごとの記録）を結果に加え、AC1 第2列（1）と F1（2）で定数照合する。

後続スライスの入力・nit（現スライスを拡張しない）:

- N1: AC6 の test は Valid / Duplicate / InvalidTick だけを照合し理由を見ない。`StreamingBenchmarkMetricsTests.cs:57` の kind 4 は「保留消失」ではなく初期状態の検査で拒否されている（保留消失は `:182` で別に成立）。修正時に Error の照合を加えることを推奨。
- N2: 8 状態のうち発行なし・ロード達成・継続中の case が無い（実装は §2 どおり発行なし・継続中に数える）。D3 と合わせて加えることを推奨。
- N3: retain ∖ desired（ヒステリシス帯）を Metrics・Runner のどの test も通らない。Metrics の stale 開始・収束の resident ⊆ retain・窓の retain 外を desired で計算しても全 test が通る。凍結 fixture は帯を要求しないため S-9a-3 の入力とする（D2 の修正で帯の候補を足すなら Runner 列で併せて確かめてよい）。
- N4: `StreamingBenchmarkRunner` の構築時、removeDelay が不正でも `nameof(addDelay)` を報告する（`StreamingBenchmarkRunner.cs:37`）。nit。
- N5: `Measure` は stopTick と窓の a ≤ b を検査しない。nit。

findings ledger（全件 発見 C 1 巡目・Claude Opus 5.5・unique）: D1 semantic / D2 semantic / D3 semantic、N1〜N5 obvious。採否と修正 commit は下の B の対応。

### 発見 C 1 巡目への B の対応（implementation head `79197c09d373240733b12931a507b2ab946fccbb`）

担当: Claude Sonnet 5.5。契約・責務配置・受け入れ条件は変えていない（B 適応、Phase A 再開なし）。変更は Streaming の test 領域の 3 file（+50 / -3）。

- D1 accepted。根拠の確認: `8f4c2ba7` の test に `IssuedRemove` の参照が無い。修正: AC1 の 2 列で、全 Tick の `IssuedAdd` / `IssuedRemove` / `Adds` / `Removes` を手表の定数と照合する。
- D2 accepted。根拠の確認: AC2 の Desired と Retain の期待が同一で、Runner・Metrics の test にも load と unload の間・unload 境界上の候補が無い。修正: AC2 に二乗距離 29（retain のみ）、36（unload 境界上、2 つ目の注視点から）、37（retain 外）の候補を加え、Desired と Retain を別の期待で照合し、Y を変えても Retain が変わらないことを加えた。Oracle は変更していない。
- D3 accepted。根拠の確認: `CloseInterval(continuing: true)` は未発行と未達だけを数え、発行済みかつロード済みで継続する区間がどの値にも出ない。修正: Metrics の結果型に `ContinuingIntervals`（観測終了まで続いた区間の数）を追加。AC1 第2列（1）、F1（各切り口で 2）、離脱だけの列（0）、継続だけの列（1）で定数照合する。区間ごとの記録は作らない。
- N2 採用（D3 の test の一部）: 発行なし・ロード達成・継続中の列を加えた。新しい件数がこの組合せも数えることを確かめるため。
- N1 未対応: AC6 の各場合は期待する判定で照合済みで、保留消失は別の test で成立する。理由の照合は後続入力。
- N3 未対応: S-9a-3 の入力（D2 の修正は Oracle の test に閉じ、Runner 列に帯は足していない）。
- N4・N5 未対応: nit。凍結条件・常時契約への違反根拠が無く、Runner は変更しない。
- 動作確認への影響: Metrics の変更は結果の件数 1 つの追加で、動作確認が観測した既存の値の計算は変えていない。
- 修正 commit: D1〜D3 と N2 は `79197c09d373240733b12931a507b2ab946fccbb`。
- 未確認: 追加した期待値は手計算で突き合わせただけで、test は実行していない。誤った実装が追加の照合で落ちることも実行では確かめていない。

### 発見 C 2 巡目（implementation head `79197c09d373240733b12931a507b2ab946fccbb`）

- 種別: 発見 C（1 巡目の差し戻し後の再レビュー）。GO 判定はしない。C′ は起動しない。担当: B と異なるモデルの新 session（Claude Opus 5.5、`claude-opus-5-5`）。
- 開始時の照合: 渡された commit `71e398a550c8c618846714309229f5ded2796353` と HEAD が一致し作業ツリーは clean。implementation head は HEAD の祖先で、HEAD までの差分は本 HANDOFF だけ。PR #229 の状態ブロックの引き継ぐ commit と base / head は §0 と一致。PR の新着は無し（最後のコメント・レビューは 2026-11-29 の外部計画レビュー）。凍結 commit から現 head までの §1〜§5 の変更は無し。
- 入力: 凍結 Phase A snapshot（payload が凍結 commit `4028ae9e54c0f140aef55a8da6cfd2040c32e2b3` の HANDOFF と同一 bytes）、現 head の B result、動作確認 r2、発見 C 1 巡目の固定入力をそれぞれ取得（manifest 検証 passed）・閲覧した。2 巡目の固定入力は §0 のとおり。
- 機械検査: `contract-audit` errors=0 / warnings=0。`docs-audit` errors=0、他 HANDOFF の既存警告 2 件（B の記録と同じ）。
- Unity test: 未実行。開始時（07:43 +09:00）と記録前（07:45）の 2 回、s44c-X の Unity Editor（2026-11-30 07:41:26 起動、別 project）と import worker が稼働中で、この担当は Unity を起動しなかった（観測は 2 巡目の固定入力）。他の process には触れていない。起点 filter は次の担当が実行する。判定必須は全件未実行。
- 構造: 修正差分は Streaming test 領域の 3 file（+50 / -3）。Metrics の変更は結果型の件数 1 つと `CloseInterval` の 1 行で、責務マップの配置と依存は変わらない。現 head は Oracle 52 / Runner 80 / Metrics 239 / test 463 行で、§6 の記録と一致する。`#nullable enable`・`record` なし・待機なし。asmdef・Runtime の変更なし。

1 巡目の指摘の解消（静的。期待値を凍結条件から手で計算し直し、誤った実装がどの照合で落ちるかを確かめた）:

- D1 解消。AC1 の 2 列で全 Tick の `IssuedAdd` / `IssuedRemove` / `Adds` / `Removes` を照合する。手表どおり第1列は Tick 0 に Add {A}、Tick 3 に Remove {A}、第2列は Tick 0 に Add {A}、Tick 1 に Remove {A}、Tick 3 に Add {A}、他は空。差分の向きを逆にした実装は第1列 Tick 3 の Remove {A} で、種別を取り違えた実装は Tick 0 の Remove が空でないことで落ちる。
- D2 解消。追加 3 候補の二乗距離（XZ、注視点 (0,0) と (10,0)）は (-5,2) が 29 / 229、(10,6) が 136 / 36、(-6,1) が 37 / 257 で、test の期待 29・36・37 と一致する。retain に load 半径を使う実装、`<` で比較する実装、最初の注視点だけを使う実装は、どれも Retain の期待（retainOnly・retainEdge を含む 6 件）で落ちる。
- D3 解消。`ContinuingIntervals` の期待値（AC1 第2列 1、F1 の 3 つの切り口とも 2、AC3 の離脱列 0、継続列 1、発行不要の列 0 と離脱前で切った列 1）を区間ごとに数え直して一致した。発行・ロード未達の区間だけを数える実装は F1（2 区間とも発行・ロード済みで継続）で、閉じた区間も数える実装は離脱列の 0 で落ちる。凍結 §2 の「区間継続中であることを別に報告する」を件数で満たす読みは 1 巡目の修正例どおり。
- N2 採用を確認。発行なし・ロード達成・継続中は `NoIssueContinuing` 1・`NoIssueNeeded` 0 で、§2 の 8 状態の規則どおり。
- N1・N3・N4・N5 の不採用に同意。いずれも凍結済み条件・常時契約への違反根拠が無い。N1 の保留消失は `AC6_保留消失と配送の順序不整合を拒む` が P→Q の保留の消失だけを入れた列で成立している。N3 はヒステリシス帯を要求する凍結 fixture が無く、S-9a-3 の入力のまま。

現在の問いを阻害する欠陥: なし（静的レビューの範囲。起点 filter の実行で変わりうる）。

後続スライスの入力・nit: 新規なし。

起点 filter の実行で照合する対応（XML の実行名がこの集合を含み、全件 Passed であること）:

- `StreamingBenchmarkRunnerTests`: `AC1_配送後の状態と要求を実Controllerで観測する`（AC1 第1列・D1）、`AC1_F3_同期限配送後の枠解放と再Addを観測する`（AC1 第2列・F3・D1・D3）、`AC2_非対称座標と複数注視点の境界を独立に計算する`（AC2・D2）、`F1_各時点の集合と件数と収束を照合する`（F1・D3）、`B4_Remove保留中の再入から上界以内に収束する`、`B4_停止時に外側のAddとRemoveが同時保留でも枠の回復後に収束する`、`AC3_保留中に再入して未発行未達のまま離脱する`。
- `StreamingBenchmarkMetricsTests`: `F2_遠い候補の先行は有効な政策結果として1組を数える`、`AC5_duplicateの各種別は明示Failで後続を無効にする`（3 case）、`AC6_不正入力は政策の失敗ではなく入力不正に分類する`（5 case）、`AC6_配送と次のPが食い違う列を拒む`、`AC3_二Tick見送りと即発行を区別し発行後の観測中断も残す`、`F3_未収束の窓も残留と要求を独立に合計する`、`AC4_同期限のAddとRemoveはstale残留0で再入は別に記録する`、`AC3_発行なし未達の離脱と観測中断を区別する`、`AC3_区間中の複数発行と開始時ロード済みの値を保持する`、`AC3_ロード済みで再入し発行せず離脱すれば発行不要となる`、`AC6_保留消失と配送の順序不整合を拒む`、`AC3_ロード済みRemove保留で再入した後のAdd待ちを数える`、`AC6_同数でも別IDの配送と重複Tickを拒む`、`AC4_再入とRemove配送が同じTickでも再入を記録する`、`AC5_先行する入力不正があっても後のduplicateを優先する`、`AC3_見かけ上安定したPでも同Tickに要求があれば収束しない`。
- このスライスの case は合計 29（Runner 7、Metrics 22 = test 14 と TestCase 8）。同じ namespace の既存 `StreamingBenchmarkBackendTests`（S-9a-1）も filter に当たるので XML の total は 29 より大きい。filter は部分一致なので、total だけでなく名前でこの集合を確かめ、既存 test の結果も別に記録する。

未確認: 現 head の Editor compile と起点 filter の実行結果（B の offline compile は Editor compile の代わりにならない）。追加した照合が誤った実装で落ちることは静的な確認だけで、実行では確かめていない。

findings ledger（2 巡目）: 新規の指摘なし。D1〜D3 は resolved（修正 commit `79197c09d373240733b12931a507b2ab946fccbb`、静的確認。実行確認は未了）、N2 accepted・確認済み、N1・N3・N4・N5 は B の不採用に同意。

### 発見 C 2 巡目の続き: 起点 filter の実行（implementation head `79197c09d373240733b12931a507b2ab946fccbb`）

- 種別: 発見 C（2 巡目の続き）。GO 判定はしない。C′ は起動しない。担当: B と異なるモデルの新 session（Claude Opus 5.5、`claude-opus-5-5`）。
- 開始時の照合: 渡された commit `eac6fb7146a07611ea92a28cee50f260e04b0e97` と HEAD が一致し作業ツリーは clean。implementation head は HEAD の祖先で、HEAD までの差分は本 HANDOFF だけ。凍結 commit から HEAD までの変更は §0・§6・§7 だけ。PR #229 の状態ブロックの引き継ぐ commit と base / head は §0 と一致、新着は無し。
- 入力: 凍結 Phase A snapshot（payload の SHA256 が凍結 commit の HANDOFF と一致）、現 head の B result、動作確認 r2、発見 C 2 巡目の固定入力をそれぞれ取得（manifest 検証 passed）・閲覧した。
- 起動前の確認（2026-11-30 07:52 +09:00）: Unity process は無く、この worktree と s44c 系 checkout に UnityLockfile は無い。別 session `s44c-discovery-c`（07:50 起動、REGISTRATION_LIFETIME_SPIKE の発見 C）が動いていたが、Unity の子 process は無かった。他の process には触れていない。
- 実行: `pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Streaming.Benchmark` を sandbox 外の承認済み経路で 1 回（runner 開始 07:53:01）。実行中は unity.log だけを見た（progress・sidecar は開いていない）。license は `LicenseClient-void` に接続。Unity 6000.6.9f1（6000.6.9.9192743）、`-nographics`。
- 結果（それぞれ別に記録）:
  - XML: 07:53:42 に完成。root Passed、total 57 / passed 57 / failed 0 / skipped 0 / inconclusive 0。
  - step: `status=passed`、`exitCode=0`、failure なし、compileErrors なし。unity.log の `error CS` は 0 行。
  - Unity の終了: 自然終了（07:53:55、終了コード 0）。runner の exit 後に Unity process は無い。stall なし、停止操作なし。
  - runner の exit: 0（07:53:55）。
- §7 の照合表との対応: 表の 23 個の名前（Runner 7、Metrics 16）はどれも XML にあり、その 29 case（Runner 7、Metrics 22）は全件 Passed。XML の Runner・Metrics の case のうち表に無いものは 0。filter に当たる既存の `StreamingBenchmarkBackendTests`（S-9a-1）は 28 case が全件 Passed、その他の test は 0。Metrics の 22 の内訳は、通常の test 14 と TestCase 2 本の 8 case（2 巡目の「test 14 と TestCase 8」はこの意味）。
- コンパイル: この batch run が現 head の project を compile し、compile error は 0。窓のある Editor の compile は行っていない。
- 結論: 起点 filter は阻害指摘を生まなかった。現在の問いを阻害する欠陥: なし。B 適応・A 再開の対象なし。B と発見 C の往復は 1/4 巡で終わり、次は判定 C（GO 候補 head = 現 implementation head）。
- 判定 C までに未了のもの: 判定必須のうち最終全 EditMode（高コスト証拠）。GO 候補 head での実環境の観測（動作確認 r2 は旧 head の観測）。判定 evidence と C′ blind bundle の生成。この run の生証拠は発見 C の記録で、判定 C の入力に使うかは判定 C が §5 で決める。
- 証拠: 上の生出力・占有の観測・照合の対応をローカル固定済み（未昇格、所見なし。取得案内の所在は §0）。
- findings ledger（2 巡目の続き）: 新規の指摘なし。D1〜D3 の照合を加えた test は現 head で Passed。誤った実装でそれらが落ちることは、引き続き静的な確認だけ。

### 判定 C の暫定段: 高コスト証拠を除く判定（implementation head `79197c09d373240733b12931a507b2ab946fccbb`）

- 種別: 判定 C（§5 の高コスト証拠の順序の第 1 段）。GO 判定はしない。C′ は起動していない。担当: B と異なるモデルの新 session（Claude Opus 5.5、`claude-opus-5-5`）。
- 開始時の照合: 渡された commit `487a48a77e03dacb03b7f1de17bfa0e5e568d31f` と HEAD が一致し作業ツリーは clean。implementation head は HEAD の祖先で、HEAD までの差分は本 HANDOFF だけ。PR #229 の状態ブロックの引き継ぐ commit と base / head は §0 と一致、新着は無し。
- 入力: 凍結 Phase A snapshot（payload は凍結 commit の HANDOFF と同じ blob）、現 head の B result、動作確認 r2、発見 C 2 巡目の固定入力、起点 filter の生証拠をそれぞれ取得（manifest 検証 passed）・閲覧した。
- 実 Controller の小疎通（現 head）: この担当が 1 回取得した。起動前（08:00 +09:00、起動直前に再確認）に Unity process と UnityLockfile は無く、別 task の session（s44c-discovery-c）は Unity の子 process を持っていなかった。この worktree の Editor 6000.6.9f1 を起動し、現 head の batch compile が書いた `OneStarMaker.Tests.dll`（`ContinuingIntervals` を持つ）が読まれていること、compile 中でも失敗でもないことを確かめてから、動作確認と同じ eval（同じ bytes）で AC1 第1列を 1 回流した。P/Q の表・duplicate 0・Metrics の値は凍結 AC1 第1列・AC4 第1列の手表と head の test 定数に一致し、追加の `ContinuingIntervals` は 0（区間は Tick 3 で離脱して閉じる）。期待との差: なし。dirty asset・Scene は無く、Editor の終了と lockfile の消滅、`git status` 空を確認した。旧 head の r2 は別の観測として扱い、判定の入力にしない。
- 起点 filter の run の採否: 発見 C 2 巡目の続きの run を判定必須の fixture 実行の証拠に採用する。対象 tree が現 implementation head と同一、コマンドが §5 の fixture 実行と同一、実行担当が B 以外、XML・log・step・runner exit・Unity exit が無加工で固定されているため。判定 C が取り直した run ではないことを区別して記録する。この担当が XML を読み直した: total 57 / passed 57 / failed 0 / skipped 0 / inconclusive 0、このスライスの 29 case（Runner 7、Metrics 22）は名前で全件 Passed、残り 28 は既存 `StreamingBenchmarkBackendTests`。step `status=passed`・exit 0、compile error 0、Unity 自然終了 exit 0、runner exit 0。
- fixture の網羅: AC1〜AC7、F1〜F3、B4 の凍結値と test の対応を確かめた（F1 の Add 要求 1/1/0・backlog 1/0/0・発行待ち A=0/B=1・ロード待ち A=1/B=2・収束 2、B4 の凍結列で実収束 5 ≤ 上界 6 と need=0 の実収束 0、F3 の残留 2・pending 0・要求 0 と終了 Tick 1 での窓未完了、AC4 の終了時未完了と再入、AC6 の各場合）。AC7 は name-status が Streaming test 領域の 5 file と meta だけ。
- 機械検査（HEAD 487a48a7）: `contract-audit` errors=0 / warnings=0。`docs-audit` errors=0、他 HANDOFF の既存警告 2 件。
- 結論（この段）: 現在の問いを阻害する欠陥なし。後続スライスの入力は新規なし。高コスト証拠を除く判定必須（fixture 全件）と、操作・実行時の条件（現 head の実 Controller 小疎通）の証拠が GO 候補 head で揃い、`未実施` は無い。次は暫定 C′。
- 判定必須のうち未実行: 最終全 EditMode（高コスト証拠。暫定 C′ の後に取得）。最終判定と最終 C′ は未了。
- 証拠: 判定 evidence（暫定段）と暫定 C′ 用 blind bundle をローカル固定済み（未昇格、状態は §0）。
- findings ledger（判定 C 暫定段）: 新規の指摘なし。

### 発見 C 3 巡目（implementation head `c53bd989b41d0b35df83de8c2a24db5cb5c7ac38`）

- 種別: 発見 C（暫定 C′ 1 巡目の差し戻し対応の B と動作確認 r3 の後）。GO 判定はしない。C′ は起動しない。担当: B と異なるモデルの新 session（Claude Opus 5.5、`claude-opus-5-5`）。
- 開始時の照合: 渡された commit `51e2434f5b0df75b7a0654923560eb22e86784b4` と HEAD が一致し作業ツリーは clean。implementation head は HEAD の祖先で、HEAD までの差分は本 HANDOFF だけ。凍結 commit から HEAD までの §1〜§5 の変更は無し。PR #229 の状態ブロックの引き継ぐ commit と base / head は §0 と一致、新着は無し（最後のレビューは 2026-11-29）。
- 入力: 凍結 Phase A snapshot（payload の SHA256 が凍結 commit の HANDOFF と一致）、現 head の B result、動作確認 r3 をそれぞれ取得（fetch passed）・閲覧した。暫定 C′ の指摘は §8 の写しで読み、監査記録の原本は取得していない。
- 機械検査（HEAD 51e2434f）: `contract-audit` errors=0 / warnings=0。`docs-audit` errors=0、警告 3 件（HANDOFF の整理時期。B の記録と同じ）。
- 構造: 修正差分は Streaming test 領域の 3 file（+165 / -11）。Metrics は `Validate` の配送適用の 2 行と理由のコメントだけで、責務・依存・結果型は不変。現 head は Oracle 52 / Runner 80 / Metrics 242 / test 614 行（Runner 310 / Metrics 304）で §6 と一致。test 群の 500 行超過は Tick ごとの手表の照合と不正列の追加によるもので、2 file の責務（実 Controller 接続と手書き列）は変わらず、分割の必要は認めない。name-status は Streaming test 領域の 5 file と meta だけ（AC7）。`#nullable enable`・`record` なし・待機なし・asmdef と Runtime の変更なし。

暫定 C′ 1 巡目の指摘の解消（静的。期待値を凍結条件と模型の規則から手で計算し直した）:

- CP1 解消。模型（`StreamingBenchmarkBackend`）は、ロード済みまたは Add 保留中の id への Add を duplicate にし、Add 保留中の id への Remove の期限を Add の期限以上にして、同じ期限では先に入った Add を先に配送する。配送中の要求は拒否する。したがって duplicate の無い正遅延の列では「ロード済みへの Add 配送」と「未ロードへの Remove 配送」は起きず、新しい 2 つの拒否は合法な列を落とさない。duplicate は `Validate` より先に判定されるので、優先順も凍結 AC6 どおり。指摘の逆順の列は Tick 3 で `未ロードへの Remove 配送`、ロード済みへの Add の列は Tick 2 で拒否され、旧実装はどちらも有効と扱うので、追加の 2 test は旧実装で落ちる。
- CP2 解消。B4 の再入列は Tick 0〜11 の全 P/Q・配送・desired と retain・要求・照会・backlog・保留数・距離順違反と集計値を定数で照合する。凍結 §5 の列（Tick 0 に A Add、2 に A 完了・B Add、4 に B 完了、5 に A/B Remove、6 で停止、7 に両 Remove 完了・A Add、9 に A 完了・B Add、11 に B 完了・要求なし）と一致し、実収束 5・上界 6、MaxUnissued 2、発行待ち最大 3（2 回目の区間の B）、初回ロード待ち最大 4（2 回目の区間は開始時ロード済みで 0）、継続区間 2、窓 [6,11] の Add 保留合計 4・Remove 保留合計 2・Add 要求 2 を数え直して一致した。need=0 の列の実収束 0 も照合する。
- 同じ §5 の文で B が加えた他の実 Controller fixture の照合（AC1 の 2 列、F1、B4 の停止列、AC3 の保留中再入列）も、Tick ごとの値を手で数え直して一致した（B4 の停止列は実収束 5、MaxUnissued 2、発行待ち最大 2、初回ロード待ち最大 5、stale 1 件 0 Tick、窓 [1,6] の Add 保留合計 5・Remove 保留合計 2）。

起点 filter の実行（修正確認と、影響する既存経路の確認。§5 の差し戻し起点 filter そのもの）:

- 起動前（12:29:00 と 12:29:25 +09:00）: Unity 関連 process は 0、この worktree に UnityLockfile は無い。別 worktree（logging-tail-failure）に 2026-11-14 の lockfile が残るが、誰も保持していない（排他で開けた）。他の agent session は Unity の子 process を持っていなかった。他の process には触れていない。
- 実行: `pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Streaming.Benchmark` を sandbox 外の承認済み経路で 1 回（runner 開始 12:29:31）。実行中は unity.log だけを見た。license は `LicenseClient-void` に接続。Unity 6000.6.9f1（6000.6.9.9192743）、`-nographics`。
- 結果（それぞれ別に記録）:
  - XML: 12:30:09 に完成。root Passed、total 59 / passed 59 / failed 0 / skipped 0 / inconclusive 0。
  - step: `status=passed`、`exitCode=0`、failure なし、compileErrors なし。unity.log の `error CS` は 0 行。
  - Unity の終了: 自然終了（12:30:13、終了コード 0）。runner の exit 後に Unity process は無い。stall なし、停止操作なし。
  - runner の exit: 0（12:30:13）。
- 照合: §7 の 2 巡目の照合表の 29 case に §6 の 2 件を加えた 31 case（Runner 7、Metrics 24 = 通常の test 16 と TestCase 2 本の 8 case）は、名前で全件 XML にあり全件 Passed。Runner・Metrics の case のうち期待集合に無いものは 0、欠落は 0。残り 28 は既存 `StreamingBenchmarkBackendTests`（S-9a-1）で全件 Passed。
- コンパイル: この batch run が現 head の project を compile し、compile error は 0。

現在の問いを阻害する欠陥: なし。B 適応・A 再開の対象なし。C′ の差し戻しは 1/3 巡のまま。次は判定 C（GO 候補 head = 現 implementation head）。

後続スライスの入力・nit: 新規なし。

- 判定 C までに未了のもの: 判定必須のうち最終全 EditMode（高コスト証拠）。現 head の判定 evidence と暫定 C′ 2 巡目用の blind bundle の生成。この run の生証拠は発見 C の記録で、判定 C の入力に使うかは判定 C が §5 で決める。
- 未確認: CP1 の拒否が模型の合法な列を落とさないことは模型の code を読んだ静的な確認で、合法な列を網羅して実行したわけではない（実 Controller の 7 列はすべて有効と判定され Passed）。追加した照合が誤った実装で落ちることも、追加の 2 test 以外は静的な確認だけ。
- 証拠: 上の固定入力と生出力・占有の観測・照合を 1 つの bundle にローカル固定済み（未昇格、所見なし。状態は §0）。
- findings ledger（発見 C 3 巡目）: 新規の指摘なし。CP1・CP2 は resolved（修正 commit `c53bd989b41d0b35df83de8c2a24db5cb5c7ac38`、静的確認と起点 filter の Passed）。

### 判定 C の暫定段: 高コスト証拠を除く判定（implementation head `c53bd989b41d0b35df83de8c2a24db5cb5c7ac38`）

- 種別: 判定 C（§5 の高コスト証拠の順序の第 1 段を現 implementation head でやり直したもの）。GO 判定はしない。C′ は起動していない。担当: B と異なるモデルの新 session（Claude Opus 5.5、`claude-opus-5-5`）。
- 開始時の照合: 渡された commit `6c0e946a1b4197c003af031491f2693de344276d` と HEAD が一致し作業ツリーは clean。implementation head は HEAD の祖先で、HEAD までの差分は本 HANDOFF だけ。凍結 commit と HEAD の §1〜§5 は同一 bytes。PR #229 の状態ブロックの引き継ぐ commit と base / head は §0 と一致、新着は無し（最後のコメント・レビューは 2026-11-29）。
- 入力: 凍結 Phase A snapshot（payload の SHA256 が凍結 commit の HANDOFF と一致）、現 head の B result、動作確認 r3、発見 C 3 巡目の固定入力をそれぞれ取得（fetch passed）・閲覧した。
- 起点 filter の run の採否: 発見 C 3 巡目の run を判定必須の fixture 実行の証拠に採用する。対象 tree が現 implementation head と同一、コマンドが §5 の fixture 実行と同一、実行担当が B 以外、XML・log・step・runner exit・Unity exit が無加工で固定されているため。判定 C が取り直した run ではない。この担当が XML を独立に読み直した: total 59 / passed 59 / failed 0 / skipped 0 / inconclusive 0。head の source が宣言する test は Runner 7 case、Metrics 24 case（`[Test]` 16 と `[TestCase]` 2 本の 3 + 5 case）で、全件が XML にあり Passed、宣言に無い case は 0。残り 28 は既存 `StreamingBenchmarkBackendTests` で全件 Passed、他の class は 0。step `status=passed`・exit 0、compile error 0、Unity 自然終了 exit 0、runner exit 0。
- 操作・実行時の条件: 動作確認 r3 を判定の入力に採用する。対象 tree が GO 候補 head と同一、実行担当が B 以外の新 session、生の観測（eval の出力全文、起動前の占有、Editor compile の状態、事後の dirty 検査と終了）が固定されているため（`osm-workflow` の「動作確認（Phase B の後）」の判定 C との関係）。この担当が生出力を読み直し、P/Q の表・配送・duplicate 0・Metrics の値（Valid、Convergence 1、StaleCompleted 1、MaxStaleTicks 1、WindowComplete、ContinuingIntervals 0）が凍結 AC1 第1列・AC4 第1列の手表と現 head の test 定数に一致することを確かめた。期待との差: なし。この担当は Unity を起動していない。
- fixture の網羅: AC1〜AC7、F1〜F3、B4 の凍結値と head の test の対応を手で数え直して確かめた（AC1 第2列の発行待ち 1・初回ロード待ち 4、AC2 の境界 25・複数注視点・Y 不変・同距離・空集合・retain 29 / 36 / 37、AC3 の凍結が挙げる各列、AC4 の stale 0/1・再入・終了時未完了、AC5 の 3 種と duplicate の優先、AC6 の各場合と合法な同期限 Add→Remove、F1 の Add 要求 1/1/0・照会差 2・backlog 1/0/0・発行待ち A=0/B=1・ロード待ち A=1/B=2・収束 2、F2 の違反 1 組と同距離 0、F3 の窓 [1,2] の残留 2・保留 0・要求 0 と終了 Tick 1 での窓未完了、B4 の凍結列の全 Tick と実収束 5 ≤ 上界 6、need=0 の実収束 0、停止時に外側の Add で枠満杯・両保留の列の実収束 5 ≤ 上界 6）。AC7 は name-status が Streaming test 領域の 5 file と meta だけ、全 file に `#nullable enable`、`record`・待機・既存距離 helper の使用なし。
- 構造: 責務マップどおり（Oracle 52 / Runner 80 / Metrics 242 / test 614 行）。test 群の 500 行超過の再評価は §6 と発見 C 3 巡目に同意する。
- 機械検査（HEAD 6c0e946a）: `contract-audit` errors=0 / warnings=0。`docs-audit` errors=0、警告 3 件（HANDOFF の整理時期。B の記録と同じ）。
- 結論（この段）: 現在の問いを阻害する欠陥なし。後続スライスの入力は新規なし。高コスト証拠を除く判定必須（fixture 全件）と、操作・実行時の条件（現 head の実 Controller 小疎通）の証拠が GO 候補 head で揃い、`未実施` は無い。次は暫定 C′ 2 巡目。
- 判定必須のうち未実行: 最終全 EditMode（高コスト証拠。暫定 C′ の後に取得）。最終判定と最終 C′ は未了。
- 証拠: 判定 evidence（暫定段）と暫定 C′ 2 巡目用 blind bundle を同じ source からローカル固定済み（未昇格、状態は §0）。
- findings ledger（判定 C 暫定段、現 head）: 新規の指摘なし。

### 最終全 EditMode の取得: 高コスト証拠の実行記録（implementation head `c53bd989b41d0b35df83de8c2a24db5cb5c7ac38`、2026-11-30）

- 種別: Phase C の実行担当による、凍結 §5 のコマンドの 1 回の実行と生記録の固定。合否・GO は判定しない。担当: 記録・実行担当の新 session（Claude Sonnet 5.5、`claude-sonnet-5-5`。Phase B と同じモデルで、判定は行っていない）。
- 開始時の照合: worktree HEAD `275799eb1dc74109749cd46cfd5cadc0562eaf23` は起動指示の値と一致し clean。implementation head からの差分は本 HANDOFF だけ。PR #229 の状態ブロックの引き継ぐ commit と implementation base / head は一致し、2026-11-29 より後のコメント・レビューは無かった。暫定 C′ 2 巡目の記録に阻害指摘が無いこと（§8）を確かめてから実行した。
- 起動前の占有（2026-11-30 12:54:17 +09:00）: Unity・run-tests・harness の関連 process 0、保持中の UnityLockfile なし。他の Claude CLI session は 2 本で、起動前に session の記録を読んだ範囲では、1 本は別スライスの Phase D を終えて idle、1 本は別スライスの計画の改訂とレビューで、後者の tool 呼び出しに Unity の起動は無かった。他の process には触れていない。
- コマンド: `pwsh tools/run-tests.ps1`（引数なし）。Unity 6000.6.9f1、EditMode、`-nographics -batchmode`。run は 1 回、invocation `65313780-b0d8-4782-b9eb-d874b54313e4`。
- XML: 13:22:45 に終了。root `Passed`、total 2878 / passed 2818 / failed 0 / skipped 35 / inconclusive 25。test-case 2878 件で完全名の重複なし。`Failed` の node と failure 要素は 0。
- Inconclusive 25: 全件 `SampleGame.Tests.Rendering.Vfx` の PlayTests で、reason は `No graphics device (GraphicsDeviceType.Null)` を含む。Skipped 35: 全件 label `Explicit`。名前と reason は固定した生記録に抜き出した。
- step: `status=failed`、`exitCode=1`。failure は「Inconclusive のテストがあります」と「Unity process が正常終了しませんでした: 2」。compile error 0。
- Unity の終了: exit 2。13:22:51（XML の終了の約 6 秒後）に自然終了した。native stall と強制終了は無い。終了後の Unity 関連 process 0、lockfile なし。
- runner の exit: 1。終了後の `git status` は空。
- 対象 case: 起点 filter の Runner 7 と Metrics 24 の 31 case は全件この XML にあり Passed。benchmark namespace の 59 case の名前は発見 C 3 巡目の起点 filter の run と過不足なく一致し、全件 Passed（残り 28 は既存 backend）。
- 観測（原因は調べていない）: unity.log の完了行は `Exiting with code 2 (Failed). One or more tests failed.` で、XML の failed 0 と文言が合わない。unity.log は 12:55:58 から少なくとも 13:04 まで更新されず、その間も Unity は CPU を使い test の一時 directory が更新されていて、後で出力が続いた。終了前に test の後始末の警告（`Files generated by test without cleanup.`、102 件）、Mono の `abort_threads` の失敗行、`Leak Detected` の行がある。
- 未解決: 凍結 §5 は、反証がなく step failed・非 0 exit・他の Skipped / Inconclusive がある場合は成功に読み替えず、理由を特定して owner の裁定まで全回帰を未判定とする。この run は step failed・非 0 exit・Inconclusive・Skipped を持つ。特定できた理由は上の step の 2 行、Inconclusive の reason、Skipped の label までで、Unity の exit 2 が返った原因は特定していない。適用と owner の裁定の要否は判定 C が扱う。
- 証拠: `results.xml`・`unity.log`・`step.json` の無加工の写し、runner の stdout / stderr / 開始と exit、占有の観測、実行記録、起動 script、XML の抜き出しの 11 file をローカル固定済み（未昇格、状態は §0）。unity.log は Unity の license client の machine id の行を含むので、昇格・公開の前に扱いを確かめる。

### 判定 C の最終証拠ラウンド（implementation head `c53bd989b41d0b35df83de8c2a24db5cb5c7ac38`、2026-11-30）

- 種別: 判定 C（§5 の高コスト証拠の順序の第 4 段の最終判定）。担当: B と異なるモデルの新 session（Claude Opus 5.5、`claude-opus-5-5`）。Unity は起動していない。
- 開始時の照合: 渡された commit `6c504fd56731eda67d75de50e6610245d779801c` と HEAD が一致し作業ツリーは clean。implementation head は HEAD の祖先で、HEAD までの差分は本 HANDOFF だけ。凍結 commit と HEAD の §1〜§5 は同一 bytes。PR #229 の状態ブロックの引き継ぐ commit と base / head は §0 と一致、新着は無し（最後のコメント・レビューは 2026-11-29）。
- 入力: 凍結 Phase A snapshot（payload の SHA256 が凍結 commit の HANDOFF と一致）、B result r3、動作確認 r3、発見 C 3 巡目の固定入力、判定 evidence（暫定段）、最終全 EditMode の生記録をそれぞれ取得（fetch passed）・閲覧した。生記録の 11 file の hash は取得案内の値と一致した。`results.xml`・`unity.log`・`step.json` は、この worktree に残る runner の invocation directory の原 file と同じ bytes で、`step.json` の logHash は XML と log の hash から再計算した値と一致した。
- bundle の固定: 判定を始める前に、判定 evidence（最終証拠ラウンド）と最終 C′ 用 blind bundle を同じ source から生成し、ローカル固定した（§0）。
- 最終全 EditMode の独立評価（この担当が XML・step・log を読み直した。それぞれ別に記録）:
  - XML: 完成（end-time 04:22:45Z）。root Passed、total 2878 / passed 2818 / failed 0 / skipped 35 / inconclusive 25。leaf 2878 件で、完全名は大小文字を区別して重複なし。`result=Failed` の node と failure 要素は 0。
  - 対象 case: benchmark namespace の 59 case は全件 Passed。head の source が宣言する Runner 7 case と Metrics 24 case は名前で過不足なく XML にあり、残り 28 は既存 `StreamingBenchmarkBackendTests`。起点 filter の run の 59 の名前と一致する。
  - Inconclusive 25: `SampleGame.Tests.Rendering.Vfx` の PlayTests 6 class だけ。reason は全件 `No graphics device (GraphicsDeviceType.Null)` を含む。凍結のコマンドは `-WithGraphics` を持たず、runner は `-nographics` で Unity を起動した（step の argv）。この slice の name-status は Streaming test 領域の 5 file と meta だけで、Vfx の test に触れない。Harness README「読み違えやすい結果」にも同じ観測がある。
  - Skipped 35: 全件 label `Explicit`（Build の E2E の 3 class。`PlayerOverlayEndToEndTests` 20、`PlayerKindEndToEndTests` 13、`OverlayFromLocalEditsR8Tests` 2）。
  - step: `status=failed`、`exitCode=1`。failure は `Inconclusive のテストがあります` と `Unity process が正常終了しませんでした: 2` の 2 行。compileErrors 0、unity.log の `error CS` は 0 行。
  - Unity の終了: exit 2。XML の完成の約 6 秒後に自然終了。stall と強制終了は無い。
  - runner の exit: 1（step の合否と同じ）。
- 理由の特定:
  - Unity exit 2: この project の UTF 1.8.0 では、`RunStateCallbacks.TestFinished` が leaf の Failed または Inconclusive で run state を `OneOrMoreTestsExecutedWithOneOrMoreFailed` にし、`Executer` がそれを return code 2 と文言 `One or more tests failed.` に写す。unity.log の完了行 `Exiting with code 2 (Failed). One or more tests failed.` はこの経路の文言で、XML の Failed は 0 なので、Inconclusive 25 によるものと読める。Harness README は同じ結果の集合で exit 0 も観測したと記す（原因は未調査）。この run の 2 は上の経路で説明できるが、0 になる場合の理由は特定していない。
  - step failed と runner exit 1: step の failure の 2 行のとおり、Inconclusive の存在と Unity exit 2 による。
  - unity.log の 12:55:58〜13:04 の無更新、test の後始末の警告（102 file は `Library/BuildInstructions` などの生成物で、Streaming の path は 0）、`abort_threads` と `Leak Detected` の行は、XML の結果や終了の経路を変えたことを示さない（原因は調べていない）。
- 実行担当の独立性: 全回帰の実行担当は Phase B と同じモデル（B とは別の session で、判定はしていない）。「実行担当と判断担当」は B の session による代行を禁じ、実行担当を Phase C に含める。Phase C は B と異なるモデルとする規則に字面では当たる。しかし実行担当が行ったのは凍結コマンドの 1 回の実行と無加工の写しの固定だけで、生出力の同一性は上の照合で確かめ、判定はこの担当が独立に行った。よってこの run を判定の入力に採用する。
- 判定の優先順（凍結 §2）への当てはめ: 信頼できる必須 case の Failed は無く、AC・常時契約への具体的な反証も無いので NO-GO ではない。step failed・非 0 exit・Inconclusive・Skipped があり、凍結 §5 は成功に読み替えず理由を特定して owner の裁定まで全回帰を未判定とすると定めるので、全回帰は未判定。
- 他の GO 条件: AC1〜AC7・F1〜F3・B4 の fixture 全件（起点 filter の run と本 run の両方で Passed）、操作・実行時の条件（動作確認 r3）、構造・差分の検査は、判定 C の暫定段のとおり満たし、本 run にも反証は無い。
- 結論（判定 C の最終判定）: **未判定**。凍結 §5 により、最終全 EditMode について owner の裁定を待つ。GO にしない。
- owner への裁定依頼と担当の推奨: この run を全回帰の規定結果として受け入れることを推奨する。根拠は、Failed 0 の完成した XML、Inconclusive は凍結コマンドの `-nographics` で描画 device を持てない既存の Vfx PlayTests に限られること、Skipped は Explicit だけであること、どちらもこの slice の差分の外にあること、Unity exit 2 と step failed はその Inconclusive から UTF と runner の規則で生じていること。受け入れない場合の代替（例: `-WithGraphics` での取得）は凍結コマンドの変更になるので、owner の指示で扱う。
- 判定必須のうち未実行: なし（凍結コマンドは 1 回取得済み。再実行はしていない）。
- 機械検査（本記録を書いた作業ツリー。implementation head は暫定段から変わらない）: `contract-audit` errors=0 / warnings=0。`docs-audit` errors=0、警告 3 件（HANDOFF の整理時期。暫定段と同じ）。
- findings ledger（判定 C 最終証拠ラウンド）: 現在の問いを阻害する欠陥なし。後続スライスの入力なし。
- 証拠: 判定 evidence（最終証拠ラウンド）をローカル固定済み（§0）。この最終判定の記録は本節。

### 判定 C の結論の確定: owner の裁定 DR1 の適用（implementation head `c53bd989b41d0b35df83de8c2a24db5cb5c7ac38`、2026-11-30）

- 種別: 判定 C の記録担当による最終判定の確定。新しい判定材料の取得、Artifact Storage の再取得、Unity の実行はしていない。担当: Phase B と異なるモデルの新 session（Claude Opus 5.5、`claude-opus-5-5`。判定 C の最終証拠ラウンドと同じモデル）。
- 開始時の照合: 渡された commit `a09cd42f034e69aa1281eb3f1533ef97ca4c688f` と HEAD が一致し作業ツリーは clean。implementation head は HEAD の祖先で、HEAD までの差分は本 HANDOFF だけ。凍結 commit `4028ae9e54c0f140aef55a8da6cfd2040c32e2b3` と HEAD の §1〜§5 は同一 bytes（SHA256 一致）。PR #229 の状態ブロックの引き継ぐ commit と base / head は §0 と一致、新着のコメント・レビューは無し（最後は 2026-11-29）。
- 照合: DR1 (1) の条件を凍結記録と照合した（§0 の DR1）。加えて、この worktree に残る全回帰の invocation directory の原 `results.xml`（最終証拠ラウンドが固定記録と同じ bytes と確かめた file）を数え直した。total 2878 / Passed 2818 / Inconclusive 25 / Skipped 35 / Failed 0。benchmark namespace は Runner 7・Metrics 24・既存 backend 28 が全件 Passed。Inconclusive は全件 `SampleGame.Tests.Rendering.Vfx`、Skipped は `OneStarMaker.Tests.Editor.Build` 15 と `SampleGame.Tests.Editor.Build` 20。原 `step.json` は `status=failed`・`exitCode=1` で、Unity の終了コード 2 を持つ。最終証拠ラウンドの記録と食い違いは無い。起点 filter の run は再照合していない（判定 C 暫定段の記録による）。
- 判定の優先順（凍結 §2）への当てはめ: NO-GO の根拠は無い（最終証拠ラウンドのとおり）。全回帰は DR1 (1) で規定結果として受け入れられ、GO の要件（AC1〜7 全件の証拠と全 EditMode の規定結果、構造・差分検査が揃い阻害反証がない）が揃う。
- 結論（判定 C の最終判定）: **GO**。DR1 の owner の条件付き受け入れによる。
- 変えずに残すもの: 全回帰の生の値（Inconclusive 25、Skipped 35、step failed、Unity exit 2、runner exit 1）。全件実行の実行担当が Phase B と同じモデルだった逸脱（最終証拠ラウンドの「実行担当の独立性」）。unity.log の無更新・後始末の警告・`abort_threads`・`Leak Detected` の原因と、Unity exit が 0 になる場合の理由は調べていない。
- 機械検査（本記録を書いた作業ツリー）: `contract-audit` errors=0 / warnings=0。`docs-audit` errors=0、警告 3 件（HANDOFF の整理時期。最終証拠ラウンドと同じ）。
- findings ledger（判定 C の結論の確定）: 新規の指摘なし。後続スライスの入力なし。
- 次: Phase D（§0 の引継ぎ票）。

## 8. Phase C'

### 暫定 C′ 1 巡目（implementation head `79197c09d373240733b12931a507b2ab946fccbb`、2026-11-30）

- 担当方式: AI。
- 種別と巡: 暫定 C′、1 巡目（全体）。GO 判定には使わない。
- 受け取った決定記録の版: なし。
- 使用した blind audit bundle の取得案内・状態: §0 と同じ暫定 C′ 用の案内。監査担当が取得し、base / head、ZIP と manifest の SHA-256、全 38 file のサイズと hash、凍結 snapshot の blob、完全差分と変更後 10 file の一致を確認した（fetch `passed` / `complete`、ローカル未昇格）。
- 確認範囲・方法: 凍結 revision 3 と上記 head の照合。対象 filter の XML と step は 57/57 Passed（今回追加 29、既存 backend 28）で case ID・実行名・結果が全件一致、Unity と runner の exit は 0。実 Controller の小疎通は生出力で Tick 3 の Add 配送と Remove 発行、Tick 4 の Remove 配送、stale 1、収束 1。機械検査はエラー 0。
- 構造（監査記録）: Oracle の独立した距離計算、Runner の反復単位の所有と採取、Metrics の検証・集計は凍結した責務配置に沿う。844 行の追加は既存の Streaming test 領域内。
- 判定: **差し戻し**。実装上の反証 1 件（CP1）と必須 fixture の証拠不足 1 件（CP2）。監査記録は、この head では最終全 EditMode 回帰へ進む条件を満たしていないとした。

現在の問いを阻害する findings（以下は監査記録の本文の写し。link は repo 相対の位置に置き換え、CP の番号は引継ぎ用に付けた。原記録は §0 の固定した監査記録）:

- **CP1（AC6 — 模型では起きない配送順を有効として集計する）**
  - 違反する凍結条件: §2 受け入れ条件 6。「直前 Q・配送列・次 P が模型と整合しない場合は、対象反復を入力不正として無効にする」。
  - 順序: AC1 第2列と同じく、Tick 0 で A の Add、Tick 1 で Remove を発行し、Tick 2 まで両方を保留する。Tick 3 の配送を `Remove:A → Add:A` に逆転させ、P/Q をともに `loaded={A}`、両 pending 空、要求累計 Add 1 / Remove 1、duplicate 0 とする。focus は内側、停止 Tick は 3。
  - 監査記録の指摘: 凍結 §2 AC6 は模型と整合しない配送列を入力不正とするよう求めている。現実装では Remove 時の `loaded.Remove` の失敗を無視し、後続 Add で最終集合が一致するため、コード上は `Valid=true`、`Convergence=0` になる。正しい模型の配送順 `Add→Remove` は既存 backend の AC2b と実接続の AC1 第2列でも確認できる。
  - 一次証拠: `unity/Assets/OneStarMaker/Tests/Streaming/Benchmark/StreamingBenchmarkMetrics.cs:214`（配送検証）。
- **CP2（凍結 §5 — B4 の必須固定列を Tick ごとに照合していない）**
  - 違反する凍結条件: §5 の固定 fixture。「固定 fixture は各 AC ごとに case ID と入力、Tick 毎の期待 P/Q・配送・値を test 内に手書きし、判定 C が一覧と test の対応を確認する」。
  - 監査記録の指摘: B4 の再入列は収束 5 と上界 6 を検証しているが、状態の照合は Tick 6・7・9・11 の一部に限られ、凍結列で指定された Tick 0・2・4・5 の状態と配送は直接照合されない。該当 NUnit case の `Passed` が裏付けるのは、実際に置かれたアサーションの範囲。
  - 一次証拠: `unity/Assets/OneStarMaker/Tests/Streaming/Benchmark/StreamingBenchmarkRunnerTests.cs:157`（B4 テスト）。

- 後続スライスへ移送する findings: 監査記録に独立した項目は無い。float 境界での一致、24 workload、B4 の予算判定は後続スライスの範囲とした。
- 残存リスク・監査できなかった範囲: 既存 Controller・backend の内部は bundle の収録範囲外で、接続は収録済みの実行証拠まで確認。最終全 EditMode 回帰は計画どおり未取得。
- 独立性: 独立した新規 CLI session。実モデルは `gpt-6.2-sol`（OpenAI。調整担当が turn_context で確認。監査記録内の自己申告は「OpenAI Codex / GPT-6」）。Phase B は `claude-sonnet-5-5`、判定 C は `claude-opus-5-5` で、どちらとも異なる。監査担当は判定 C のモデルを見ておらず記録内では相違の認定を保留し、調整担当が確認した。§5.1 の A2 目的レビューにも同名のモデルが記録されている（本スライスは normal risk）。
- 発見 C / 判定 C 結論の事前閲覧・設計実装への関与: 入力は所見を含まない blind bundle とその取得案内。
- 担当・モデル: 監査は上記。本欄への記録と固定は監査担当ではない記録担当（Claude Sonnet 5.5、`claude-sonnet-5-5`、Anthropic）が行った。
- findings ledger（暫定 C′ 1 巡目、`gpt-6.2-sol`）: CP1・CP2 とも bucket は現在の問いを阻害する欠陥。severity は監査記録の分類で阻害。category の指定は無い。unique / duplicate は未突合（Phase D）。採否と修正 commit は下の B の対応（CP1・CP2 とも accepted、`c53bd989b41d0b35df83de8c2a24db5cb5c7ac38`）。

### 暫定 C′ 1 巡目への B の対応（implementation head `c53bd989b41d0b35df83de8c2a24db5cb5c7ac38`）

担当: Claude Sonnet 5.5（`claude-sonnet-5-5`）。入力: 凍結 Phase A snapshot（取得し、payload が凍結 commit `4028ae9e54c0f140aef55a8da6cfd2040c32e2b3` の HANDOFF と同じ blob であることを確認）と暫定 C′ の監査記録（取得・閲覧）。発見 C・判定 C の所見との突合はしていない（Phase D）。

- CP1 accepted。分類: B 適応（凍結 AC6 が既に求める入力不正の分類を実装が欠いていた。状態・依存・所有者・寿命・公開 API・拒否の契約は変えない）。根拠の確認: head `79197c09d373240733b12931a507b2ab946fccbb` は配送の適用で `loaded.Remove` の結果を見ず、後の Add で最終集合が次の P と一致する。模型は保留中の Add への Remove の期限を Add の期限以上にし、同じ期限では要求順（Add が先）に配送するので、未ロードの id への Remove 配送は起きない。修正: Remove 配送はその時点でロード済みであることを求める。同じ根拠で、Add 配送は未ロードであることを求める（模型はロード済みの id の Add を保留にしない）。test: 指摘の順序（Remove→Add）が理由 `未ロードへの Remove 配送` で Tick 3 から無効になり同じ前半の Add→Remove は有効となる列と、ロード済みの id への Add 配送が Tick 2 で無効になる列を加えた。
- CP1 の修正で扱わない範囲: 配送の期限（Metrics は遅延を受け取らない）と、別の id の間の配送順（直前 Q・配送列・次 P からは決まらない）は検査しない。AC6 の「検出はこの範囲に限り汎用 trace validator は作らない」に従う。
- CP2 accepted。分類: B 適応（凍結 §5 が求める照合を test が欠いていた）。根拠の確認: head `79197c09d373240733b12931a507b2ab946fccbb` の B4 再入列の状態の照合は Tick 6 の P と Tick 7・9・11 だけで、配送の照合は無い。修正: Tick 0〜11 の全 P/Q・配送・desired と retain・要求・照会・backlog・保留数・距離順違反と、集計値、need=0 の列の値を定数で照合する。
- CP2 と同じ §5 の文が当たる他の実 Controller fixture にも照合の欠けがあった（B4 の停止列の一部 Tick と配送、AC1 第2列の Tick 0 の P と大半の配送、AC1 第1列と F1 の配送と集合、AC3 の保留中再入列の P/Q・配送・集合）。監査記録が挙げた範囲より広いが、同じ凍結条件への test の追加だけなので同じ修正に含めた。手書き列の Metrics test は P/Q と配送が入力そのものなので、追加した 2 件のほかは変えていない。
- A 再開: なし。不採用: なし（決定記録なし）。
- 未確認: 追加した期待値と、旧実装が追加の不正列を有効と扱って test が落ちることは静的な確認だけで、test は実行していない。現 head の Editor compile も未実施。

### 暫定 C′ 2 巡目（implementation head `c53bd989b41d0b35df83de8c2a24db5cb5c7ac38`、2026-11-30）

- 担当方式: AI。
- 種別と巡: 暫定 C′、2 巡目（前巡の指摘の解消と、修正差分・影響経路が中心）。GO 判定には使わない。
- 受け取った決定記録の版: なし。
- 使用した blind audit bundle の取得案内・状態: §0 の暫定 C′ 2 巡目用の案内と、C′ 自身の前巡の監査記録の案内。どちらも fetch `passed` / `complete`、`stagingMissing` 0（ローカル未昇格）。
- 判定（監査記録）: 今回の差分に根拠の確かな blocker は見つからない。現在の問いを阻害する findings: なし。
- 前巡の指摘（監査記録の判断）: CP1 は解消。配送を 1 件ずつ適用し未ロードへの Remove を無効にする変更（`StreamingBenchmarkMetrics.cs:217-228`）と、同期限の逆順の列の test を手で追った。CP2 は解消。B4 の test に Tick 0〜11 の P/Q・配送・desired と retain・照会・backlog・保留数が加わり、凍結 §5 の B4 列の Add・Remove の Tick 割り当てと食い違いは見つからない。
- 実行証拠（監査記録）: 起点 filter の XML は 59/59 Passed、step と exit は 0。対象 31 case（Runner 7、Metrics 24）はソースの test の件数と一致するとした（下の閲覧範囲の注を参照）。
- 後続スライスへ移送する findings: 監査記録に独立した項目は無い。
- 未確認点（監査記録。blocker ではないとしたもの）: ロード済みの id への Add 配送の拒否は模型の前提に依存し、模型の本体と program §5.1 は bundle に無く確認していない（模型がその Add を許すなら正当な列を無効にする側に倒れる。duplicate の計数で先に FAIL になるかも未確認）。B4 の上界 6 は固定列 1 本の確認で一般の保証ではない。最終全 EditMode と head の小疎通の再確認は監査の範囲外。fetch に使った `tools/artifacts.ps1` は Storage の runtime の写しで、worktree の版との同一性は確認していない。
- 閲覧範囲（記録担当が監査 session の tool 呼び出しの記録から確認。監査記録の本文ではない）: 開いたのは、2 つの取得案内、前巡の監査記録、bundle の README、凍結 HANDOFF、前巡 head からの修正差分（3 file）、Metrics・MetricsTests・Oracle・Runner の source、Phase B の result、stat と name-status、機械検査の出力の末尾、`results.xml` の冒頭と件数の集計、`step.json` の冒頭、起点 filter の実行記録。`StreamingBenchmarkRunnerTests.cs` の全文（変更箇所は修正差分で閲覧）、`diff/full.diff` の本文（行数と見出しの検索だけ）、`operation/` の全 file、`unity.log`、runner の出力は開いていない。fetch は manifest と全 entry を検証するが、全 file の閲覧ではない。起動 prompt は全ファイルの検証と内容の閲覧を求めていた。
- 閲覧範囲の注: session の記録に XML の class 別の件数を数える command は無い。同じ 31（7 / 24）の照合は bundle の `tests-filter/run-record.txt`（起点 filter の run を実行した発見 C 3 巡目の担当の実行記録）にあり、監査 session はこれを読んでいる。上の件数の一致は、監査担当が独立に照合した結果とは扱わない。この実行記録に指摘や結論の欄は無いが、発見 C の担当が書いた照合が blind bundle に含まれていたことは、独立性の確認事項として残る。
- 独立性: 新規の CLI session `140ec876-3e6b-4095-a582-d9e4dff5092a`（subagent 0、権限拒否 0）。原結果の使用モデルは `claude-haiku-5-5`（Anthropic）だけで、Phase B の `claude-sonnet-5-5`、判定 C の `claude-opus-5-5` と異なる。ベンダーは B・判定 C と同じ。作業 directory は repo の外で、session の記録に project の指示 file と memory の読込は無い。起動 prompt は取得案内の 2 path と読まない対象を指定し、所見を含まない。tool 呼び出しに HANDOFF 原本・PR・判定 evidence・作業 tree の実装の読取は無い。取得の準備として Storage の config と deployment の記録を読み、`artifacts.ps1` を file 名で探している。
- 担当・モデル: 監査は上記。本欄への記録と原結果の固定は、監査担当ではない記録担当（Claude Sonnet 5.5、`claude-sonnet-5-5`、Anthropic）が行った。
- findings ledger（暫定 C′ 2 巡目、`claude-haiku-5-5`）: 新規の指摘なし。CP1・CP2 は resolved（修正 commit `c53bd989b41d0b35df83de8c2a24db5cb5c7ac38`）。
- 証拠: 無加工の原結果と起動 prompt をローカル固定済み（未昇格、状態は §0）。

### 最終 C′（implementation head `c53bd989b41d0b35df83de8c2a24db5cb5c7ac38`、2026-11-30）

- 担当方式: AI。
- 種別と巡: 最終 C′（凍結 §5 の高コスト証拠の順序の第 4 段）。前回の C′（暫定 C′ 2 巡目）と同じ implementation head で、その後の実装差分は無い。
- 受け取った決定記録の版: なし。
- 使用した blind audit bundle の取得案内・状態: §0 の最終 C′ 用の案内と、C′ 自身の前巡の監査記録（暫定 C′ 2 巡目）の案内。どちらも fetch `passed` / `complete`、`stagingMissing` 0（ローカル未昇格）。
- 判定（監査記録）: **未判定**。Streaming の差分に blocker は見つからないが、全回帰 EditMode は未判定で GO にできないとした。

監査記録の最終回答（原結果の `result` 欄の全文。無加工）:

````text
## 最終 C′ 監査結果（claude-haiku-5-5）

**結論: Streaming の差分に blocker は見つかりませんでした。ただし全回帰 EditMode は契約上「未判定」で、GO にはできません。** 最終判定は owner の裁定待ちです。

### 取得と閲覧
- **最終 bundle**: `artifacts.ps1 fetch` は `status=passed`, `reasonCode=complete`。`ready/` に 55 file があり README の件数と一致。`phase-a/handoff.md` の SHA-256 `8912bdde…` も README と一致。manifest は別 file ではなく README の記載と hash 照合で確認しました。
- **前巡 C′ の記録**: 2 回目の fetch も `passed`。`cprime2-raw.json` と `cprime2-prompt.txt` の SHA-256 は README の値と一致。
- **実行した fetch**: runtime `bc3ca436…` の `artifacts.ps1`（hash `7c18b452…`。他の多数の runtime と同じ）。
- **作業ツリー**: worktree の `git rev-parse HEAD`、`git status`、`tools/artifacts.ps1` の sha256 だけ確認しました。実装ファイルは開いていません。
- **未読**: HANDOFF 原本、PR、発見 C・判定 C の記録、`cprime-final` の `selection.json`・`stage-result.json`、作業ツリーの実装。
- Unity の実行、編集、commit、push、merge はしていません。

### 前巡 C′ の指摘の確認
1. **AC6: 同期限の配送順が逆の列**: 解消。`StreamingBenchmarkMetrics.cs` の 217〜228 行で、配送を 1 件ずつ適用し、未ロードへの Remove とロード済みへの Add を拒みます。対応する test は Passed です。
2. **B4 固定列の Tick 0・2・4・5 が未照合**: 解消。Runner test に Tick 0〜11 の P/Q・配送・集合・要求・件数が入りました。HANDOFF §5 の B4 列（A の Add は Tick 0 発行・2 配送、B は 2 発行・4 配送、Remove は 5 発行・7 配送、s=6、収束 5、上界 6）と照合し、食い違いはありませんでした。

### 全回帰 EditMode の証拠（各々を別々に評価）
- **XML**: root `Passed`。total 2878、passed 2818、failed 0、inconclusive 25、skipped 35。Failed は 0 件。
- **step.json**: `status=failed`、`exitCode=1`。失敗理由は「Inconclusive のテストがあります」と「Unity process が正常終了しませんでした: 2」。
- **Unity exit**: 2（自然終了）。unity.log の完了行は「One or more tests failed」で、XML の failed 0 と食い違います。run-record は原因を調べていないと記録しています。
- **runner exit**: 1。
- **Inconclusive 25**: すべて `SampleGame.Tests.Rendering.Vfx` の PlayTests で、理由は「No graphics device」。`-nographics` での環境要因と推測されますが、確認はされていません。
- **Skipped 35**: すべて Explicit。
- **unity.log の停止**: 12:55:58〜13:04 の約 8 分間は更新されませんでした（run-record の記載）。
- **判定**: 契約（HANDOFF §2・§5）では、step failed・非 0 exit・Inconclusive があれば成功と読み替えられません。理由の一部は特定済みですが、Unity exit 2 と XML の不一致が未解明のため、**全回帰は未判定**です。
- **Streaming 関連**: 59 case（Runner 7、Metrics 24、Backend 28）はすべて Passed。31 件の対象 case は名前で全件一致（`case-comparison.txt`）。

### 未確認点
- 「ロード済みへの Add 配送を拒む」規則は、模型（backend）が同じ id へ Add を配送しないことに依存します。backend の source は bundle にないため確認できていません。同じ id への重複 Add は backend の duplicate 検出で先に FAIL するはずなので、安全側に倒れると読みます。
- 「未ロードへの Remove を拒む」規則は、HANDOFF B4 の「保留 Add への Remove は両期限の遅い方」という記述に依存します。模型の実装は未確認です。
- test の期待値は全 59 件を手で再導出していません。確認したのは AC1 と B4 の列の一部です。
- 前巡 C′ の記録は `findings.md`（別 bundle）を参照していますが、今回は読んでいません。
- 前巡 C′ と今回の監査は、記録上どちらも claude-haiku-5-5 です。B（Sonnet 5.5）と判定 C（Opus 5.5）とは異なりますが、C′ 同士の独立性は弱くなっています。
- 全回帰の実行担当（記録上 Sonnet 5.5）は B と同じモデルです。

### 次に必要な判断
owner が、Vfx の Inconclusive 25 件と Unity exit 2・XML 不一致の扱いを裁定する必要があります。それまで全回帰は未判定です。
````

閲覧範囲（以下は記録担当が監査 session の tool 呼び出しの記録から確認したもので、監査記録の本文ではない）:

- fetch と検証: 最終 bundle（55 file）と前巡の記録（2 file）の fetch はどちらも passed。監査担当が自分で hash を計算した bundle の file は、最終 bundle の `phase-a/handoff.md` と前巡の記録の 2 file。他の file の照合は fetch の manifest 検証による。
- 全体が出力されたもの: 2 つの取得案内、bundle の README、`phase-a/handoff.md`、`phase-b/result.md`、`diff/prev-head-to-head.diff`、diff の stat と name-status の 3 file、`checks/contract-audit.txt`、`final-editmode/` の `run-record.txt`・`runner-meta.txt`・`runner-stdout.txt`・`unity-occupancy.txt`・`case-comparison.txt`、`tests-filter/` の `run-record.txt`・`runner-meta.txt`、`operation/` の `status.md`・`observation.md`・`editor-exit.txt`、前巡の記録の 2 file。
- 一部だけのもの: `final-editmode/results.xml`（冒頭 600 bytes と result 属性などの件数の集計）、`final-editmode/step.json`（冒頭 1500 bytes。status・exitCode・failure・argv は含み、`process` の終了コードより前で切れる）、`tests-filter/step.json`（冒頭）、`operation/eval-raw.txt`（冒頭）、`checks/docs-audit.txt` と `phase-b/offline-compile.txt`（末尾）。`final-editmode/unity.log` は行数だけ。
- 開いていないもの: `source/` の 10 file、`diff/full.diff` の本文、`final-editmode/` の `non-passed.txt`・`runner-stderr.txt`（大きさ 0 は確認）・`runner-launcher.ps1`、`tests-filter/` の `results.xml`・`unity.log`・`runner-stdout.txt`・`unity-occupancy.txt`、`operation/` の残りの file、`phase-b/` の監査と占有の記録。
- bundle の外: Storage の deployment の config と記録、runtime の一覧と記録、`artifacts.ps1` の file 名の検索（user directory 配下。path の一覧が出た）と runtime の版の冒頭、作業ツリーの `git rev-parse HEAD`・`git status --short`・`tools/artifacts.ps1` の hash、runtime の各版の同 file の hash。HANDOFF 原本、PR、発見 C・判定 C の記録、判定 evidence、作業ツリーの実装を読む呼び出しは無い。

監査記録の読み方に関わる制限（記録担当の確認。結論は書き換えない）:

- 起動 prompt は全ファイルの検証と内容の閲覧を求めていたが、満たしていない。「最終 C′ は、新しい生証拠の全体と、前回の C′ 以降の差分を見る」（レビュー証拠の規則）のうち、新しい生証拠の全体を読んだとは記録できない。
- XML の root の件数と step の status・failure は監査担当が原 file から読んでいる。Inconclusive の class と reason、Skipped の label、対象 31 case と 59 case の名前の照合、unity.log の完了行と無更新の時間帯は、実行担当が書いた `run-record.txt` と `case-comparison.txt` による。監査担当の独立した照合とは扱わない。Unity の終了コード 2 は step の failure の文と実行記録から、runner の exit 1 は `runner-meta.txt` から読んでいる。
- Metrics の source は開いていない。報告の行番号と解消の判断は、修正差分と C′ 自身の前巡の記録の範囲による。
- `tests-filter/run-record.txt` は発見 C 3 巡目の起点 filter の run を実行した担当の記録で、照合の記述を含む。指摘や結論の欄は無いが、blind bundle に含まれていたことは前巡と同じく独立性の確認事項として残る。
- 独立性: 新規の CLI session `d51f5059-5b8d-4a07-a1bf-0ae8bb0310b1`（subagent 0、権限拒否 0）。原結果の使用モデルは `claude-haiku-5-5`（Anthropic）だけで、Phase B の `claude-sonnet-5-5`、判定 C の `claude-opus-5-5` と異なる。前巡の暫定 C′ 2 巡目と同じモデルで、ベンダーは B・判定 C と同じ。作業 directory は repo の外で、session の記録に project の指示 file と memory の読込は見当たらない。起動 prompt は 2 つの取得案内の path と読まない対象を指定し、所見を含まない。
- 扱い: この監査を最終 C′ の最終判定として数えるかは未決（§0 の引継ぎ票）。
- 担当・モデル: 監査は上記。本欄への記録と原結果の固定は、監査担当ではない記録担当（Claude Sonnet 5.5、`claude-sonnet-5-5`、Anthropic。Phase B と同じモデルで、判定はしていない）が行った。
- findings ledger（最終 C′、`claude-haiku-5-5`）: 実装への新規の指摘なし。CP1・CP2 は resolved との判断（上の閲覧範囲の限り）。未解決は全回帰の未判定と、報告が挙げた未確認点。発見 C・判定 C の所見との突合はしていない（Phase D）。
- 証拠: 無加工の原結果と起動 prompt をローカル固定済み（未昇格、状態は §0）。

### 最終 C′ の扱いの確定: owner の裁定 DR1 (2) の適用（2026-11-30）

- 扱い: 上の最終 C′ の監査記録を、閲覧範囲を明示した最終 C′ として数える（§0 の DR1 (2)）。やり直しの C′ は起動しない。
- 監査記録の結論は **未判定** のまま変えない。監査担当は GO を述べていない。監査記録に阻害指摘は無く、未判定の理由として挙げたのは全回帰の扱い（監査記録の「次に必要な判断」）で、owner はそれを DR1 (1) で裁定した。この裁定は監査担当に返していない。
- 監査の範囲: 上の「閲覧範囲」と「監査記録の読み方に関わる制限」のとおり。「最終 C′ は新しい生証拠の全体を見る」を満たしたとは記録しない。監査記録の未確認点（模型の source、期待値の全件の再導出、前巡の `findings.md`）もそのまま残す。
- 独立性: 最低条件（B・判定 C と異なるモデル、新規 session、blind bundle）は上の記録で満たす。前巡と同じモデル `claude-haiku-5-5` の再利用と、B・判定 C と同じベンダーであることは独立性の制約として残す。本スライスは normal risk で、強化条件の対象ではない。
- 記録担当: 監査担当ではない Claude Opus 5.5（`claude-opus-5-5`）。監査記録の本文と findings ledger は書き換えていない。発見 C・判定 C の所見との突合はしていない（Phase D）。

## 9. Phase D

担当: Phase D の実行担当の新 session（Claude Sonnet 5.5、`claude-sonnet-5-5`、Anthropic。Phase B と同じモデル）。マージは owner の指示（DR2 の原文）による。新しい判定はしていない。Unity は起動していない。

### 開始時の照合（2026-11-30）

- worktree HEAD `d7d079b0a4b14d46ca2518a7f176160358c2fa98` は起動指示の値と一致し clean。implementation head は HEAD の祖先で、HEAD までの差分は本 HANDOFF だけ。
- PR #229: base `develop`、Draft、conflict なし。リモート head は `d7d079b0a4b14d46ca2518a7f176160358c2fa98` で、implementation head までの実装差分を GitHub から取得できる。PR 本文と引継ぎ票の「リモート head は凍結 Phase A のまま」は古い記述だった。状態ブロックの引き継ぐ commit と base / head は §0 と一致。
- 新着（DR1 の後）: owner の account の実装レビュー（issuecomment-7277096375）、`cursor[bot]` へのレビュー依頼と応答（issuecomment-7277112489、issuecomment-7277270219）。どれも静的レビューで Unity は実行していない。
- `origin/develop`（`f0bad7c048478dbd7d4f5fc0ffd03bde11f885b5`）の base からの変更は、本スライスの file と重ならない。
- 他の作業: 他の Claude session と他の worktree があった。それらの process と作業領域には触れていない。

### 外部レビューの P1 と採否

- 内容: `StreamingBenchmarkMetrics.Validate` の P→Q の検査は、resident の不変、既存 pending の包含、要求累計差と新規 pending の件数の一致までで、新規 pending の id が模型の `RequestAdd` / `RequestRemove` で作れるかを見ない。模型はロード済みか Add 保留中の id への Add、未ロードで Add 保留も無い id への Remove を duplicate にして pending を増やさない。したがって、duplicate の計数が 0 のまま、ロード済みの id の Add 保留、未ロードの id の Remove 保留、Remove 保留中のロード済みの id の再 Add を持つ列は、配送の検査に当たる前に観測が終われば `Valid=true` になる。Remove 保留中の再 Add は、Remove が先に配送される列では配送の検査にも当たらない。既存の `AC6_ロード済みのidへのAdd配送を拒む` の前半（a→b）がその例で、この test は次の配送の Tick で無効になることを期待している。
- Phase D の確認: 上は implementation head の source と模型の source の静的な読みで再現した。実行はしていない。
- 採否: accepted、後続スライスへ移送（DR2）。bucket は後続スライスの入力。severity は両レビューとも推奨（S-9a-3 の実測の前）。category: semantic。両レビューは duplicate で、判定 C と C′ には無い指摘。直し方の入力は小計画 §4。
- その他の外部レビューの所見: 阻害欠陥なし。AC1・F1・B4 の実収束 5・Q1 の離脱列の手表との一致（静的）。N4・N5 の残存（発見 C の N4・N5 と duplicate）。harvest で収束定義・終端 50 Tick の起点・B4 の float / double の一致領域・DR1 の区別を落とさないこと（小計画 §5 へ反映する）。

### 判定 C と C′ の所見の初めての突合

発見 C の所見も、同じ指摘が後の担当に出たかを見るために並べる。unique / duplicate はレビュー間の重なりで、採否は各巡の記録のとおり。

| 指摘 | 出した担当（対象 head） | 他の担当との関係 | category | 扱い |
|---|---|---|---|---|
| D1（再構成した Remove の発行 id が未照合） | 発見 C 1 巡目（`8f4c2ba7`） | unique。判定 C・C′ は修正後の head だけを見た | semantic | accepted、`79197c09` で解消 |
| D2（retain 境界を識別する fixture が無い） | 発見 C 1 巡目 | unique（同上） | semantic | accepted、`79197c09` で解消 |
| D3（継続中の区間が結果に出ない） | 発見 C 1 巡目 | unique（同上） | semantic | accepted、`79197c09` で解消 |
| CP1（模型で起きない配送順を有効にする） | 暫定 C′ 1 巡目（`79197c09`） | unique。同じ head の発見 C 2 巡目と判定 C 暫定段は阻害指摘なしだった（C の見落とし） | semantic | accepted、`c53bd989` で解消。C′ 2 巡目・発見 C 3 巡目・判定 C が解消を確認 |
| CP2（B4 の固定列を Tick ごとに照合していない） | 暫定 C′ 1 巡目 | unique。同じ head の判定 C 暫定段は B4 を含む fixture の網羅を確認したと記録しており、食い違う（C の見落とし） | semantic | accepted、`c53bd989` で解消（同上） |
| 全回帰が step failed・非 0 exit・Inconclusive・Skipped を持つ | 判定 C 最終証拠ラウンド、最終 C′ | duplicate。両者とも未判定とした | machine | DR1 (1) で owner が裁定（判定 C は GO）。最終 C′ の結論は未判定のまま |
| 全回帰の実行担当が Phase B と同じモデル | 判定 C 最終証拠ラウンド、最終 C′ の未確認点 | duplicate | obvious | 逸脱として残す（DR1） |
| 配送の拒否規則が依存する模型の source が bundle に無い | 暫定 C′ 2 巡目と最終 C′ の未確認点 | C′ の収録範囲の指摘。発見 C 1 巡目の対応の後の発見 C 3 巡目は模型の code を読んで解消を確認し、Phase D も模型の要求の規則を読んだ | obvious | 阻害にしない。静的確認で、合法な列の網羅実行はしていない |
| B4 の上界は固定列の確認で一般の保証ではない | 暫定 C′ 2 巡目の未確認点 | 凍結 §2 の「条件付きの導出案」と同じ | semantic | S-9a-3（小計画 §5.4） |
| blind bundle に発見 C 担当の実行記録（照合を含む）が入っていた | 暫定 C′ 2 巡目の記録担当、最終 C′ の記録担当 | 判定 C には無い | obvious | 独立性の確認事項として残る。指摘・結論の欄は無い |
| P1（作れない pending を有効にする） | Phase D 前の外部レビュー 2 件（`d7d079b0`） | unique。発見 C・判定 C・C′ のどれにも無い | semantic | accepted、S-9a-2b へ移送（DR2） |

発見 C の N1（AC6 の test が理由を照合しない）・N4・N5 は未対応のまま S-9a-2b の候補、N3（retain と desired の間の帯を通る test が無い）は S-9a-3 の入力、N2 は採用済み。

### Evidence の保存・引渡し確認

- 保存: 判定入力、各 C′ の監査記録、起点 filter と全回帰の生記録は、同一 PC の Artifact Storage にローカル固定済み。worktree に残る 3 回の test run の `results.xml`・`unity.log`・`step.json`（9 file）は、どれも固定済みの bundle の file と同じ hash だった。非公開の引渡し先の下の原 source のうち bundle に無いのは、PR 本文の写しと送信側の照合出力だけで、判定に採用した証拠ではない。task の catalog には取得案内の無い `staged` が 2 件あり、中身は HANDOFF 1 file の版で、取得案内が指す凍結版とは大きさが違う。採用していない。
- 受取: 引継ぎ票で受取未確認だった 4 件（現 head の判定 evidence の判定用、最終 C′ の監査記録、発見 C 2 巡目の続きの起点 filter の生証拠、head `79197c09` の判定 evidence の判定用）を Phase D が取得した。4 件とも fetch `passed` / `complete`、`stagingMissing` 0 で、全 file の hash が原 source と一致した。各 bundle の README、実行記録、判定 C の記録を読み、4 本の `results.xml` の件数（全回帰 2878 / 2818 / Failed 0 / Inconclusive 25 / Skipped 35、起点 filter 59 と 57、benchmark はすべて Passed）と、最終 C′ の原結果の本文が §8 の写しに含まれることを確かめた。このうち起点 filter の生証拠は、取得案内に判定 C の閲覧の追記があり、引継ぎ票の「未確認」は古かった。他の採用 bundle は、各担当の取得・閲覧の確認を再利用した。差し替え済みの動作確認 r1 は採用していないので確認していない。最終 C′ の blind bundle の閲覧が一部であること（§8）は変わらない。
- 昇格: していない（全件 `local`）。残る読み手は同一 PC・同一ユーザーで、昇格を要する条件（Cloud・別 host の読み手、端末喪失に備える owner の指示）が無い。加えて、全回帰と起点 filter の `unity.log` は license client の machine id と session id の行を持ち、一部の操作記録は analytics の project id を伏せていない。これらを含む bundle は、扱いを決めるまで昇格・公開しない。Editor の command line の access token、hub の session id、license と machine の id の引数は、操作記録では伏せてあることを検索で確かめた。秘密の形をした値（秘密鍵、bearer、JWT、メールアドレス等）の検索は 0 件だった。検索は pattern に当たる値の不在の確認で、秘密が無いことの証明ではない。
- 保持: ローカル固定の copy は task 終了から 30 日で清掃対象になる。端末を失うと失われる。原 source は Storage の清掃対象外で、非公開の引渡し先に残す。
- 清掃 job: `evidence schedule status` は `passed`。直近の定期実行の結果は `partial`（削除 0、blocked あり。store 全体の値で、本 task の artifact は終了前のため対象外）。
- 取得案内: 同一 PC の非公開の引渡し先に残し、4 件に Phase D の取得の追記をした。tracked の文書と PR に reference と hash は書かない。

### 残る手順

harvest（小計画 §4・§5）と本 HANDOFF の削除、PR #229 の本文の更新と push、マージ、`workflow-task.ps1 end`、後始末。実施後の状態は PR #229 の本文に書く。
