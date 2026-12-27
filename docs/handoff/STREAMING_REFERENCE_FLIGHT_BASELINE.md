# 参照フライトと、今の SceneDirector の Player 基準値（S-9-5 と S-9-6 の統合）

## 0. メタデータ

- type: `slice`
- status: `C`（revision 1。判定 E・P・W は GO。証拠の監査は阻害なしで終わり、全回帰ゲートは通過した。次は Phase D）
- branch: `claude/s9-reference-flight-baseline`（PR の base は `develop`）
- implementation base commit: `40f34714bbd77f682bd3999550514f9c922dd51f`（PR #357 のマージ）
- implementation head commit: `d2c6aaf004832958550b11aa2751217144689c76`
- A3 凍結記録: 2026-12-27、owner が、外部計画レビュー 2 巡目の 2 件に対応したら凍結すると指示した（条件は、2 件の修正と、追加した合成の場合を含む最終版の照合の合格）。2 件は反映済みで、照合は 35 件とも期待と一致した（§5.1）。対象は revision 1。承認の時の PR の head は `3673b6f4a2ff86a90694f2e6a91deb03819b40c3` で、凍結版はそこに §5.1 の「外部計画レビュー 2 巡目」と「最終版の照合」の反映を足した、この票を含む commit
- risk: `high`（ロードの並行処理、close の寿命、初めての Player での実経路の観測）
- owner: root
- created: 2026-12-27
- expires: 2027-02-28 またはこのスライスの Phase D
- harvest to: `docs/streaming/STREAMING_CURRENT_SPEC.md` §6（測定記録）、`STREAMING_S9_PROGRAM.md` §9 と `SCENE_SYSTEM_PROGRAM.md` §9 の結果欄、Architecture §21 §9・§24 §16.7・§28、`tools/Harness/README.md`
- Phase A の固定入力: この票を含む凍結の commit の HANDOFF。合成の場合と期待は §5.4 の表に全部在り、Git の外の補助 file と機械向けの期待値は無い
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 判定 E と P の分は固定済み（local）。E は NO-GO の時と続き（GO）の生の証拠と記録が 1 つずつ、P は生の証拠と記録が 1 つずつ。Player の build と content の生の証拠は、E の NO-GO の時の分に在る。判定 W は、NO-GO の時と続き（GO）の生の証拠と記録が 1 つずつ。測定用の build と飛行 13 本は、NO-GO の時の分に在る。全回帰ゲートの原記録も固定済み（local）で、判定と監査の入力にはしない
- C' blind bundle の取得案内・状態: 進行役が、凍結版の HANDOFF・所見を除いた B の結果・完全 diff・head の source・生の証拠 5 つ（取得済みの写し）を 1 つの folder に置いて渡した。中身は全部、commit と固定済みの証拠から作り直せる。監査は終わったので、後始末で消す
- 2 点の head: Hα は、発見 C が阻害なしで終わったので `cb6cd53515477b38e550b25da115711df4e151f4` で固定した（独立レビューも阻害なし。修正の前の Hα は `041db3c0911db4ffbefe30a89d2b230c5846731b` で、判定 E の NO-GO の対象）。Hβ は `e44fb1398ff4188b87ea44e7a4fadc2d1bedb764`（B-2 の実装。2026-12-27 に固定。発見 C と独立レビューは収束。判定 W の NO-GO の対象）。修正の後の Hβ は `d2c6aaf004832958550b11aa2751217144689c76` で固定した（2026-12-27。差分は test の 1 file だけ。発見 C と独立レビューは収束）。上の implementation head の行は今の段の head を指す
- 引継ぎ票: 全回帰ゲートは、`ac2917db899afc6a83c826b6b147bc3b2b16149b` で通過した（§7 の「全回帰ゲート」）。次は **Phase D**（進行役）。
  - する事: PR の要約と「効果の測定」、harvest、マージ、後始末。マージの条件は、下の「進行の条件」の「マージの承認」に従う。最終 head の CI の成功は、この票の commit を push した後に確かめる。
  - 通過した head からこの票の commit までの差分は、この HANDOFF だけである。文書だけの変更なら流し直さない。`unity/` の文書でない file、runner とその入力が変わった時は、`flow.md` の「通過の後に head が変わった時」に従う。
  - `develop` は PR #364（`fe403178b45c13989bebde540a011f94673c9eaf`）まで進んだ。差分に `tools/Harness/` の file が在るので、`develop` をこの branch へ取り込むと、通過した head からの差分に runner の側の file が入り、`flow.md` の規則では流し直しになる。取り込まずにマージできるかを先に見る。
  - PR の状態ブロックの全回帰ゲートの欄は `通過（ac2917db899afc6a83c826b6b147bc3b2b16149b）` に直す。
  - 取得案内の置き場は起動指示で渡す（§0 には状態だけ）。
- 進行の条件（2026-12-27 から。各担当に共通）:
  - 進行役が取りまとめ、担当は非対話の新しい session で動く。owner は途中で答えられない。確認を求めず、決められる事は規則の中で決め、停止規則に当たったら止めて最後のメッセージに事実を書く。他の担当は起こさない（読み取りの補助の subagent は使ってよい）。
  - push、PR のコメントと状態ブロックの更新、独立レビュー・証拠の監査の §8 への記入は進行役がする。他の担当は、担当の節と §0 の票を直した記録 commit を切って終える。直した後の `docs-audit` を通す。
  - Unity・build・Player の run の前に、全部の checkout の `Unity.exe`・build・test・測定の Player が動いていない事を process の一覧で確かめる。動いていたら止めずに待つ。止めてよいのは自分が起こした process だけ。長い run は切り離して起こし、10 分以内の前景の確かめを繰り返す（turn を終えると session が終わる）。
  - 証拠の監査の担当が B・C と同じモデルの系列でも、`独立性制約あり` と記録して進めてよい（owner が受容した）。新しい session と所見の隔離は変えない。
  - マージの承認: E・P・W（W を再分割した時は E・P）が GO、証拠の監査に未解決の指摘が無く、全回帰ゲートが通過し、最終 head の CI が成功していれば、PR #363 の `develop` へのマージと後始末までを owner が承認済み。条件を満たさないマージ、凍結した条件の意味・合否・責務の配置・公開 API・asmdef の変更、資格情報、force push、自分たちが作っていない物の削除は、進行役が owner に返す。

## 1. 目的と対象外

- 目的: S-9 本来の観測基盤の実経路検証と、SS-Kernel の置き換え判断に必要な現行 SceneDirector の Player 基準値の取得。
- 利用者: OSM を使うゲームの開発者と、OSM の開発者（同じ条件での前後比較をする人）、検証の driver と判定の担当。
- 対象外:
  - Kernel 候補の本配線、候補の測定、合格の線、採否の判断（`SCENE_SYSTEM_PROGRAM.md` §9 の「次の作業」の 6・8）。
  - ロードの幅を製品で広げる実装と、その判断（同 §9 の「owner に返す事」の 1）。このスライスは材料を渡す。
  - 専用の測定フレームワーク、記録器、地点ごとの待ち合わせ、表の生成器、専用の画面。
  - 予算での合否（W-8、A-1・A-2）。SampleGame の値を実ゲーム一般へ広げる事。
  - 到着の時間（O5・O6 の形）の測定。距離セルの飛行には出ない（同「次の作業」の 6 が別の場面で測る）。
  - 常に simulate する配置済み VFX の画面外の費用（Architecture §24 §16.7）。有無の対照が要る別の問いで、目的のどちらにも使わない。§16.7 に残す。

### 1.1 A0: 統合の経緯と現況

S-9-5（Editor）と S-9-6（Player）は、同じ飛行・同じ条件・同じ観測の口を使う。owner は 2026-12-27 に、この 2 つを 1 つのスライスで行い、幅 1 の基準値を先に取り終え、幅の切替を後の段に置き、詰まったらそこで再分割する、と指示した。番号と受け入れ条件は残す（対応は §2.4）。

code と記録で確かめた事（§0 の base）:

- 測る口は 4 つとも製品に在る（PR #345）。Summary で `ContentSceneLoad`・`UpdateActivationGate`・`SceneLoadPeriod`・`FrameIntervalSummary` が出る。前の 3 つは session ごとの連番 `probeSequence` を共用し、欠落を数えられる。読み方の正本は [Telemetry v3](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md#scene-load-probes)。
- `ScenePhase`・`SceneRequest`・`StreamingStats` の詳細・`ProfilerSummary`（平均の frame 時間と memory）は Verbose だけに出る。release の Player の既定は Summary である。
- **Player の疎通（2026-12-27。測定ではない）。** base の code に使い捨ての変更（Title の自動開始、§3.1 と同じ経路の再生、環境変数での幅 2）を入れた Player（遊べる Player と同じ構成。IL2CPP、stripping High、非 Development）を 1 回 build し、2 周の飛行を 5 回行った（幅 1 が 2 回、幅 2 が 2 回、幅 2 の Verbose が 1 回）。変更と Player は消した。
  - 5 回とも、Title → Home → InGame → Title → 再入場を通って完走し、Error・Warning の行は 0、窓への終了要求で exit 0。1 run は約 4 分 10 秒。InGame を閉じる通常の口（世界の操作を止めてから `SceneFlow`）は、Player で動いた。
  - 4 つの口は、値まで DebugStudio の保存に届いた（208・219・95・約 3,440 行）。`probeSequence` の欠番は 0、frame の窓の抜けも 0。窓の中の欠測は起動直後の 1 slot だけで、飛行の間の窓は全部が完全だった（値を読んだ 2 run）。`debugsocket.runtime-diagnostics` は Player で読める。`osm.scenes` は未登録、`gpuAvailable` は false。baked の設定は DebugSocket が無効なので、起動の側で有効にする。
  - 幅 1 では native の重なりが 0 組で、別の identity の保持を待った load が 47 件。幅 2 では native の重なりが 45 組、同時の数の最大は 2、同じ identity の重なりは 0。close は通常の終了でだけ通り、2 本がロード中の close は試していない。
  - Stable になったセルは 26 個で、§5.4 の規則で計算した集合と一致した。「届かない」セルは出ていない。
  - **見つけた欠陥: app の log が DebugStudio の保存から無言で抜ける。** 3 run の 1,361 行のうち 74 行が届かなかった（接続の前の行を含む）。受け手（`DebugSocketProtocol.TryDeserializeEnvelope`）は、1 つの message に frame がちょうど 1 つ入っていなければ全体を捨てる。log の送り手（`DebugSocketRealtimeStream.Write`）は 1 回の書き込みを 1 つの message にし、短い間に続いた行はまとめて書き込まれる。同じ版の ZLogger（2.5.10）を単独で動かして、8 行が 1 回の書き込みに入る事と、続く量が約 64 KiB を超えると 1 つの frame が 2 回の書き込みに割れる事を確かめた（つなげれば全部戻る）。破棄の件数には数えられない。飛行の区間の行も抜けた。telemetry は 1 件ずつ送るので当たらない。
  - telemetry と log は連番（`producerSequence`）を共用し、照合した幅 1 の 1 run の欠番 25 個は全部、抜けた log の行に対応した。絞り込む前の保存なら、欠落の検査に使える（name や level で絞った行だけで数えると、欠番は欠落を意味しない）。
  - DebugStudio の build が古いと、測る口の値が落ち、`shape` が `Unknown` になる（12-02 の build で実際に起きた。今の code の build で解消した）。
  - 規模の目安（1 回ずつで、暖機も反復も無い。基準値にも比較にも使わない）: `ContentSceneLoad` の中央値は 1.5 ms 前後、競合した待ちの中央値は幅 1 で 1.9 ms。ロード中に外された個体は 0。
- Player には外から操作を入れる口が無い（eval と `osm.scenes` は Editor だけ）。Title の開始は UI の操作だけで、InGame を閉じる製品の契機（`Result`）を呼ぶ code は無い。
- 距離政策は 0.2 秒周期、LoadRadius 375、UnloadRadius 550、同時の Add は 2。companion が 1 つ加わり、ロードの同時の要求は 3 に届きうる。
- `AssetManagement` の `_contentSceneLoadGate`（幅 1）は、台帳の照合からロードの完了と登録まで保持され、幅の制限と台帳の保護を兼ねる。使う所は 3 つ（`LoadContentSceneCoreAsync`、`AdoptSceneAsync`、`CloseContentDirectoryAsync`）。幅だけを 2 にすると、同じ identity の 2 つ目が照合をすり抜け、close が 1 本の完了しか待たない。
- 候補の配線は `SceneLoad`・`SceneUnload`・`FrameIntervalCapture` を出さない。両方で出る口は、上の 4 つと `SceneRequest`・`ScenePhase` である。
- 予備確認（取り下げた S-9-1。2026-12-01 に Editor で 1 回ずつ）から使う事実: installed の候補の Built Play で Title に届き、開始ボタンへの決定の event から Home を経て InGame が Stable になり、rig は `(125, 28, 1125)` に在った。空の Scene からの Play As では Title が載らない。候補は Spring のセル 54 件で、実行時の候補は active な Controller から読む。入力 ON の間は keyboard と F1〜F4 が位置を動かす。入力 OFF では速度が 0 になり、`Teleport` で毎 frame 位置を与えると Focus が追従する。debug の Teleport の後始末は入力を ON に戻す。unload の後に rig へ触れない。`IsSceneLoaded` は unload の開始で false になるので、片付いた証明に使わない。端点の event は途中で出るので、「止まった後の新しい event」を待つと timeout する。

問いは §2 の「答える問い」、後続へ送る問いは §2.6 に置く。

### 1.2 UC ごとの利用者の入力

| UC | 利用者が入れる物 | 機械が決める物 | 入力の正当化 |
|---|---|---|---|
| 飛行を起動する（検証の担当、起動時） | 周回数 `referenceFlight:laps` | 経路、速度、休止、終了（code の経路の版） | 無人で始めるために要る。無ければ 0 で、何も登録しない |
| 幅を選ぶ（同、起動時。測定用の build と Editor だけ） | `measurement:contentSceneLoadWidth` = 1 か 2 | 既定 1 | 同じ build で対照を取るために要る |
| 記録を読む（開発者・判定の担当） | 既存の CLI の `--session`・`--name` | なし | 既存の口。足さない |

ゲームを遊ぶ人の操作・設定は増えない。経路・速度・contentSet を選ぶ設定は作らない（値を変えたら別の workload になる）。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い:
  - **E（S-9-5）:** DebugStudio の保存と CLI だけで、S-9 が実行時に提供すると決めた問い（L1〜L3、L4 の frame 時間、L5、S1〜S3、S5）に、横断の実経路で答えられるか。出入りを繰り返しても寿命の契約は保たれるか。
  - **P（S-9-6 の前半）:** Player でも同じ記録が取れるか。今の SceneDirector の幅 1 の frame・memory・ロードの値はいくつで、反復でどれだけ揺れるか。
  - **W（S-9-5 の切替と S-9-6 の後半）:** 幅 2 で違う identity のロードを同時に渡せるか。その時、同じ飛行の所要はどう変わるか。

### 2.1 段と判定

段は直列に進め、前の段の判定が GO になるまで次へ進まない。3 つの問いは別々に判定し、1 つの不成立を他の成立で隠さない。

| 段 | 中身 | 対象の head | 判定 |
|---|---|---|---|
| 1 | 駆動役を実装し、Editor で幅 1 の飛行を取る | Hα | E |
| 2 | 製品と同じ build の Player で、幅 1 の基準値を取り終える | Hα | P |
| 3 | 測定用の切替を足し、Editor で成立を確かめる | Hβ | W の前半 |
| 4 | 測定用の build の Player で、幅 1 と 2 の組を取る | Hβ | W の後半 |

### 2.2 進める最低条件

**不変条件（起きてはいけない事）**

- **N1. 設定が無い時、ゲームの振る舞いは今と同じである。** 飛行の登録、Title の自動開始、入力の占有が起きない。崩しうる経路: `AppInitializer` の登録、`GameSceneFactory` からの注入、`TitleScene`・`PlayerScene` の分岐。探索した境界: Title の開始、InGame への入場、InGame の撤去。
- **N2. 飛行は、撤去が始まった rig に触れず、入力を占有したままにしない。** 崩しうる経路: 飛行中の撤去、`Teleport` の例外、最後の周回の終わり、debug の Teleport の後始末。`Application.quitting` は Framework の一括解放が先に走り、Scene の撤去の通知を通らない。
- **N3. 記録の欠落・別条件の run を、基準値に数えない。** 崩しうる経路: まとめて書かれた log の行の無言の破棄（§1.1）、DebugSocket の送信待ちの上限（1,024 件）での破棄、値を読めない古い DebugStudio の build、Verbose のままの費用 run、別の revision の content、途中で失敗した飛行、他の Unity process の同時実行。
- **N4. 測定用の幅の切替は、製品の Player に入らない。** 崩しうる経路: define の漏れ、guard の外の変更、`Playable` の build 設定。
- **N5. 幅 2 でも、native の開始の後に取消されない load では、同じ identity を同時に 2 回 native へ渡さず、close の後に生きた Scene と台帳の行を残さない。** 崩しうる経路: 上の gate の 3 か所、gate の待ちの中の取消、追加（Append）の待ちで permit を持ったままの load、Play 停止の同期の片付け、全部の permit を取る操作どうし（close と預かり、預かりどうし）が 1 つずつ取り合って止まる死鎖（幅 1 には無い。預かりは asset の gate を取らないので、今の gate の順では防げない）。native の開始の後の取消は、今の code でも呼び手が先に抜けて gate を返し、native は観測者が続けるので、次の同じ identity が native へ進める（幅 1 でも同じ）。Director は取消できない token を渡すので、この飛行では起きない。ここでは直さず、§2.6 に送る。探索した境界: `AssetManagement` と `ContentDirectorySession`（主 thread の上で動き、件数は `_pendingOperations` が数える）。Player の疎通では、幅 2 の 3 run で失敗は出なかった。未確認: 2 本がロード中の close と、この飛行に出ない組み合わせ。
- **N6. 段 2 の基準値は、段 3 の変更の影響を受けない。** 段 3 の code が入る前の head と製品の build で取る。

**成立条件（起きなければならない事）**

- **Y1.** 通常の Title → Home → InGame → Title の遷移だけを使い、決めた経路を 2 周し、完了を記録に残す。Editor と Player で同じ code が動く。
- **Y2.** E の 9 つの問いに、保存された記録と CLI の出力だけで答えられる。未提供の値（S4 の実行時の値、L4 の frame ごとの確保）は未提供と書く。
- **Y3.** Player の幅 1 の値が、4 つの口と memory について、反復と揺れを添えて残る。
- **Y4.** Kernel 候補を載せた build でも、同じ起動・飛行・完走の判定・集計をそのまま使える。
- **Y5.** 幅 2 の切替が native 区間の重なりで確かめられ、幅 1→2 と 2→1 の組が同数残る。

### 2.3 受け入れ条件

| ID | 条件（検証する最低条件） | 合格例 / 不合格例 |
|---|---|---|
| **E1** | 設定が無い時、駆動役は作られず、Title は押すまで始まらず、入場後の入力は ON になる（N1） | 不合格: 登録だけされて何もしない |
| **E2** | 占有は同期に行い、入力を OFF にする。撤去の開始・例外・終わりのどれでも、撤去が始まった後の rig に触れない。生きている rig には入力を返す（N2） | 不合格: 破棄済みの rig への書き込み。例外の後に入力 OFF が残る |
| **E3** | 1 回の起動で 2 周し、各周の区間の記録（§3.2）が順に揃い、行の実位置が経路と合う。独立に計算した区間ごとのセルの期待（§5.4）が成り立ち、「届かない」セルが 1 つも要求されない（Y1） | 不合格: `boost` だけ動かず、`cross` で載ったセルで満たしたように見える |
| **E4** | 次の表の 9 問に、指定した標本で答えを導ける（Y2） | 不合格: 行は在るが、個体を一意に結べない |
| **E5** | 寿命: 全部の個体の `ScenePhase` が `AfterUnloading` で閉じるか、常駐と説明できる。同じ identity の寿命が重ならない。静止区間の終わりに retain の外の resident が 0。2 周目の InGame は 1 周目と別の個体。Error・Critical の行が 0。Verbose の run で判定し、Summary の run は `ScenePhase` に依らない部分（retain の外の resident、Error・Critical）だけを見る（Y2、寿命の契約） | 合格: 飛行の終わりに Title とその祖先だけが生きている。不合格: 1 周目のセルが残る |
| **E6** | 記録の完全性。範囲は、飛行の開始の行から完了の行まで。(1) 2 つの行が 1 つずつ在り、同じ session の telemetry と log を合わせた `producerSequence` の欠番がその間で 0（絞り込む前の保存で数える）。(2) 前の 3 つの口が共用する `probeSequence` がその間で連続する。(3) frame の窓が §5.3 の「完全な飛行」を満たす。(4) 完了の後に CLI で読む `debugsocket.runtime-diagnostics` の、送信待ちの溢れの件数が 0。(5) 4 つの口（`ContentSceneLoad`・`SceneLoadPeriod`・`UpdateActivationGate`・`FrameIntervalSummary`）の行の `shape` が `Unknown` でない。(6) 終わったロードの行に、待ちと native の欄が在る（§5.3）。欠けたら、その run を不成立にして取り直す（N3） | 不合格: 番号も窓の範囲も連続するが、窓の中に欠測が在り、超過数が少なく見える |
| **P1** | Hα の `Playable` の build で E3・E6 が成り立つ。`Playable` の build の条件は変えない（Y1・Y3・N3） | 不合格: Development build の値 |
| **P2** | Summary・幅 1 の本番 run が 6 本、同じ build・revision・起動条件で揃う。開始の行の Level が Summary で、Verbose だけに出る行（`ScenePhase`・`SceneRequest`・`ProfilerSummary`・`CameraSystemSnapshot`）が 0 件である。暖機の 1 本は集計に入れない（Y3） | 不合格: 途中で build を作り直して混ぜる |
| **P3** | run・周・区間ごとに、§5.3 の値と、反復の揺れ（奇数 run と偶数 run の差、run 間の範囲）が出る。該当が 0 件の値は 0、取れない値は欠測と書く（Y3） | 合格: 「ロード中に外された個体 0。この飛行では得なし」 |
| **P4** | Verbose の Player の run 1 本で、E4 の 9 問の全部と E5 に答えられる。`osm.scenes` は Player で未提供なので、L3 は `AssetRetention` で答え、管理集合は未提供と書く。費用の集計から外す（Y2・Y3） | 不合格: Editor で答えた問いを Player でも答えたと書く |
| **P5** | 完走の判定と P3 の集計が、候補の配線でも出る行と飛行の記録だけを使う。`SceneLoad`・`SceneUnload` から取る値は別の欄にし、「候補では出ない」と書く。実行の script は Player の directory を引数で受け、build を作り替えない（Y4） | 合格: `SceneLoad`・`SceneUnload`・`FrameIntervalCapture` を抜いた 2 周の合成の場合で、完走と集計が成立し、memory だけが欠測になる |
| **W1** | `Playable` の build の受領書の define が空で、測定用の build だけに define が 1 つ在る（受領書の値は、build に実際に渡した options から写す）。Hα から Hβ への差分の全 file が §4 の許可の一覧に在り、runtime の file は guard の中を除いた本文が Hα と同じで、`Playable` に渡す build の options も同じ（N4・N6） | 不合格: guard の外で共通化のために書き換えた。起動の初期化の file だけ照合から漏れた |
| **W2** | 幅 2 で、違う identity の 2 つは同時に native へ渡り、同じ identity は 1 回だけ渡る。3 つ目は待つ。同じ identity の 2 つ目は permit を持たずに待ち、別の identity を塞がない。待ちの取消は identity の順番も permit も残さない（N5） | — |
| **W3** | 幅 2 で 2 本がロード中の close は、両方の終端を待ち、両方を unload し、その後の load を拒む。directory から読んだ Scene の台帳の行と token が 0（預かった Scene は今の契約どおり close の対象外で、寿命を変えない）。2 本がロード中に、預かりと close、または預かり 2 本が競合しても、全部が終わり、permit が元の数に戻る（N5） | 不合格: 1 本だけ待って close が返る。預かりと close が 1 permit ずつ持って止まる |
| **W4** | W の全部の run に、計画した幅と同じ実効値の行が在る（§5.3）。Editor と Player の幅 2 の run で、違う identity の native 区間の重なりが 1 組以上、同じ identity の重なりが 0。幅 1 では重なりが 0。E3・E6 が全部の run で、E5 が Verbose の run で成り立つ（Y5・N5） | 不合格: 幅 1 の設定が届かず今の経路を通った run を、重なり 0 だから幅 1 と数える |
| **W5** | 暖機 1 本の後に、1→2、2→1、1→2、2→1 の 4 組が、同じ測定用の build で揃う。2 つの幅は同じ gate の実装を通り、違いは permit の数だけである。Summary の run には、P2 の Level の条件（開始の行の Level、Verbose だけの行が 0 件）を同じく当てる。各 run に組・順番・幅が残り、`ContentSceneLoad.elapsedMs` と `SceneLoadPeriod.elapsedMs` の幅ごとの分布と組ごとの差が出る（Y5） | 合格: 差が揺れより小さく「差は言えない」と書く。段 2 の幅 1 と、測定用の build の幅 1 のずれも書き、新しい gate の費用の目安にする（build も違うので、断定しない） |

**9 問の答え方（E4）。** 標本は「1 周目の横断で初めて載るセル」と「2 周目に再び載る同じセル」とする。

| 問い | 使う行 | 導く答え |
|---|---|---|
| L1 | `ScenePhase`・`SceneLoadPeriod`（Verbose） | 受付から Stable までと、最も長い phase |
| L2 | `SceneRequest`・`StreamingStats` の `AddEnded` | 出した要求の結末の件数と、標本の結末 |
| L3 | `AssetRetention`、`osm.scenes`（Editor） | Title に戻った後の保持数と管理集合 |
| L4 | `FrameIntervalSummary` | 区間ごとの超過数と最大の間隔 |
| L5 | `probeSequence`・窓の連続・`detailSequence` | 欠落の有無。Off の費用は S-9-4c の証拠を参照し、測り直さない |
| S1 | `StreamingStats` の `Candidate`・`TickEnd` | 標本が載るまでの状態の列（枠待ちを含む） |
| S2 | `StreamingStats` と `ScenePhase` | 需要の開始 → 発行 → Stable |
| S3 | `StreamingStats` の Summary と詳細 | 最速の区間の backlog、stale の件数、取消の比 |
| S5 | `StreamingStats` | 静止区間の終わりの retain 外の resident 数 |

報告は、fixture の前提の不一致、経路の再生の失敗、記録の取得の失敗、記録が提供しない値、Framework の契約の違反の 5 つに分ける。最初の 3 つは値を出さず、原因を直して取り直す。

SS-R1（活性化の gate の待ち）は `UpdateActivationGate` の値として P3 で取る。待ちの長さに合否は付けない。

### 2.4 S-9-5・S-9-6 の要求との対応

| 元の要求 | 受ける所 |
|---|---|
| S-9-5: 9 問、出入りの繰り返しと寿命 | E4・E5 |
| S-9-5: 中央の横断・boost・teleport・枝の撤去・終わりの静止 | §3.1、E3 |
| S-9-5: run の記録、Editor の code 最適化、繰り返しと揺れ | §5.2、P3 |
| S-9-5: 幅の切替（両方の build、製品に入れない）と native 区間の検査 | W1〜W4 |
| S-9-5: Verbose の別 run | §5.2 の E-V・P-V |
| S-9-5: 対照の件数を 1 本目の後に決める | 経路が速度 2 種と teleport を含むので既定は 0 本。1 本目の後に判定の担当が問いを書けた時だけ、Editor で 2 本まで足す |
| S-9-5: S-5 への入力（Play の実経路での枝の保証） | E5（InGame の一括の撤去と再入場）。季節の切替は公開の操作が無いので S-5 に残す |
| S-9-6: Player での同じ記録、frame・memory・絶対値 | P1〜P4 |
| S-9-6: 幅 1 の基準値、暖機の後の交互の組、同じ build | P2・P3・W5 |
| S-9-6: frame の上限なし、観測時間あたりの比較 | §5.3 |
| S-9-6: §24 §16.7 の VFX の描画の確認 | 引き取る。P-V の run の spawn の休止で画面を 1 枚撮り、見えたかを記録する。目的の外なので合否にせず、見えなければ §16.7 に事実を残す |
| S-9-6: §24 §16.7 の画面外の費用 | 引き取らない（§1 の対象外） |
| Scene program「次の作業」の 3: 4 つの口の基準値、外された個体の数と時間 | P3 |
| 同 6: 同じ飛行・同じ口、今どうしの揺れ | P3・P5。候補と比べる時は、今と候補を同じ日に交互に取り直す。このスライスの値を片側だけの比較の相手にしない |

### 2.5 判定定義、分割、停止規則

- **GO:** E・P・W が全部 GO。
- **NO-GO:** どれかの条件に反する。原因が計画の範囲に在れば B へ戻す。
- **スライス分割の判断:** 契機は 2 つ在る（初めての実機の未知が複数、問いが 3 つ）。それでも 1 つで進める。理由: E と P は同じ飛行・記録・集計で、分けると条件の固定と再利用の証明を 2 回行う。W は別の変更理由（並行ロード）を持つので、最も危険な部分として後の段へ隔離し、判定と head を分ける。
- **W の再分割:** 次のどれかに当たれば、W を新しいスライスへ移し、このスライスは E と P の GO で終える（owner の指示「詰まったらそこで再分割する」。凍結をこの扱いの承認とし、もう一度は聞かない）。
  1. 切替に、§3 に書いた guard の外（`ContentDirectorySession`、native の境界、Director、政策）の変更が要る。
  2. 幅 2 で出た失敗の原因が Unity か `ContentDirectorySession` に在る。
  3. B-2 の実装を始めた後の修正の往復が、合わせて 2 回を超える。数えるのは、発見 C・独立レビュー・判定・測定用の build の失敗を受けて code を直した回（文書だけの修正は数えない）。原因を特定できない時も 1 回と数える。
  4. 段 2 の全部の run で、`ContentSceneLoad` の待ちの区間が、別の identity の gate の保持の区間と重なる行が 0 件で、不明の行も無い（区間の作り方は §5.3。この飛行では幅を広げても効かない。この事実を「owner に返す事」の 1 の材料として渡す）。待ちの µs は競合が無くても 0 にならないので、µs の大きさでは判定しない。疎通の幅 1 の run では 47 件あったので、当たる見込みは低い。
  移す時は、段 3 の commit を PR から外し、Hα を最終の head の土台にする。W の行を §2.4 の対応のまま新しいスライスの A0 へ移す。
- **P の再分割:** Hα の Player で記録が取れず、直すのに Framework の契約・公開面・asmdef の変更が要る時は、実装を足さずに Phase A の新しい revision にする。E の証拠は残す。
- **停止規則:** E・P・W の条件を満たし、致命的な反証が無ければ終わる。値が良いか悪いかは停止の理由にしない。揺れが大きくても run を足さず、揺れの大きさを結果として書く。
- A3 後の例外承認: なし
- 決定記録: なし
- 未決事項: なし

### 2.6 ここでは答えない問い

- 候補との比較と合格の線: `SCENE_SYSTEM_PROGRAM.md` §9 の「次の作業」の 6。置き換えの判定: 同 8。
- 幅を広げるか: 同「owner に返す事」の 1。その時は、native の開始の後の取消で同じ identity が 2 回 native へ進める今の振る舞い（N5）も一緒に決める。
- OSM は何を変えるか: S-9-7。
- 候補の配線での memory の口: 6 の Phase A（`SceneLoad` の memory は候補で出ない。`ProfilerSummary` は Verbose だけ）。
- GPU の時間: 未提供（Player で `gpuAvailable` は false）。

## 3. 責務マップ

| file | 責務（一文） | 所有者・寿命 / 依存 / 公開面 | 現在行 → 増分 |
|---|---|---|---|
| `SampleGame/InGame/InGameSession/PlayerScene/ReferenceFlightRoute.cs`（新規） | 経過時間から、区間・位置・向きを返す純粋な経路 | 状態なし / `Vector3` だけ / internal | 0 → 90 |
| 同 `ReferenceFlightDriver.cs`（新規） | 時刻から区間を決め、付いた rig を動かし、区間を log に書き、退出と開始を要求する | App 寿命。rig と Title の口は借りるだけ / `IUpdateElement`・`IPlayerReadyActor`・`ILogger<T>` / `DependOnAll` が使う型と口だけ public | 0 → 190 |
| `SampleGame/DependOnAll/ReferenceFlightInstaller.cs`（新規） | 設定を読み、在る時だけ駆動役を作り、登録し、解放する | `AppInitializer` が所有 / `UpdateCoordinator` / internal | 0 → 80 |
| `PlayerScene.cs` | 入場の後に駆動役へ rig と生存の判定を渡し、退出の要求で世界の操作を止めて `SceneFlow` を呼び、撤去の始めに外す | 既存 / 公開の `SceneFlow` | 200 → +25 |
| `TitleScene.cs` | Ready になり遷移が空いたら、開始の要求を渡し、開始の受付を閉じる時に外す（任意の注入） | 既存 / 注入された delegate だけ。InGame を知らない | 172 → +25 |
| `GameSceneFactory.cs` | 駆動役を 2 つの Scene へ配る | 既存 | 153 → +8 |
| `AppInitializer.cs` | installer を呼び、起動の失敗・quitting・SubsystemRegistration の 3 か所で解放する | 既存。500 行の手前に留める | 476 → +12 |
| `OneStarMaker/.../AssetManagement/Internal/MeasuredSceneLoadGate.cs`（新規、file 全体を guard） | 違う identity を幅まで通し、同じ identity と close を直列にする | `AssetManagement` と同じ寿命 / Unity に依らない / internal | 0 → 90 |
| `AssetManagement.ContentDirectory.cs`・`AssetManagement.AdoptedScene.cs` | gate を取る・返す 3 か所に、guard 付きの分岐を足す | 既存 | +25・+10 |
| `AbstractApplicationInitializer.cs` | 測定用の幅を設定から渡し、適用した後の実効値を log に書く（guard 付き） | 既存。1,500 行を超えるが、起動の設定の読みは今もここに在り、guard ごと消す予定なので分けない | 1,640 → +8 |
| `UnityPlayerBuildAdapter.cs`・`SampleGamePlayerBuildCoordinator.cs` | 測定用の種類（`Playable` と同じ宣言と baked。define と出力先だけ違う）を足す。受領書の define の欄は B-1 で入れ、build に渡した options から写す | Editor だけ | +6・+25 |
| `SampleGame/Tests/Editor/Build/PlayerKindEndToEndTests.cs` | 測定用の種類の build の入口・写し先・記録の名前を分ける（今は Smoke 以外が全部 `playable` になる） | 既存（491 行）。種類の対応表だけを直し、500 行を超える時は build の入口を別の file に分ける | +8 |
| `OneStarMaker/.../DebugSocketServices/DebugSocketRealtimeStream.cs` | 書き込みの列から、長さの前置きで frame を 1 つずつ切り出して送る | 既存。受け手の「1 message = 1 frame」の契約は変えない / internal | 82 → +30 |
| `tools/Harness/DebugStudioCapture.psm1`（移動） | DebugStudio の起動・占有の確認・保存の末尾の回収・CLI の呼び出し | `s94a-streaming-stats.ps1`（852 行）の既存の関数をそのまま移し、両方から使う | 0 → 150（元は −140） |
| `tools/Harness/tests/S94aListeners.Tests.ps1`・`S94cFrameTelemetry.Tests.ps1` | 関数を取り出す元を module へ変える（今は driver の AST から取り出すので、移すと落ちる） | 既存。関数を取り出して test の scope に置く形は変えない | 数行 |
| `tools/Harness/reference-flight.ps1`（新規） | run の並び（幅の並びも B-1 で入れる）を実行し、起動条件と原記録を保存する。値を計算しない | Harness の scenario 基盤 | 0 → 320 |

- **log の抜けの修理は、送り手の側で行う。** このスライスの証拠（区間の行）が依り、S-9 の観測の基盤の欠陥でもあるので、B-1 の最初に直す。規則: 1 回の書き込みに複数の frame が在れば分け、途中で切れた残りは次の書き込みへ持ち越す（割れるのは正常で、失敗ではない）。長さが 0 以下か 16 MiB を超えたら、持ち越しとその書き込みの残りを捨て、`Debug.LogError` で 1 回だけ知らせ、次の書き込みを frame の先頭として読む。`Write` から例外は出さない（ZLogger は書き込みが例外になると同じ内容を次の書き込みで送り直すので、送れた行が重複し、不正な frame が残り続ける）。`offset` を守る。借りた buffer は、送れた時は送信の側が、送れない時（未接続、溢れ、例外）は捨てる側が 1 回だけ返す。受け手を複数の frame を読む形にする案は、wire の契約を変え、古い DebugStudio で抜けたままになるので採らない。
- **位置を動かす所。** 毎 frame の処理なので、常時契約どおり `UpdateSystemRuntime` に登録する。登録は App の起動時に 1 回だけ、Profiler と同じ形（`UpdateCoordinator.RegisterElement` の直後に `ActivatePendingRegistrations`）で行う。専用の LayerId を持ち、順序は Camera より前とする。飛行の途中で登録すると `UpdateActivationGate` の測る対象を自分で増やすので、行わない。
- **受け渡しの持ち主。** 時刻の判断（休止の 5 秒も）と要求は駆動役が持つ。InGame を閉じる手順は `PlayerScene` が、開始の処理は `TitleScene` が実行する。どちらの Scene も、自分が閉じる時に渡した口を外す。駆動役は古い Scene の口を持ち続けない。
- **例外と生存の判定。** 今の実行の backend は要素の例外を捕まえないので、駆動役が自分の中で閉じ、失敗を記録して以後動かない。rig の interface の `!= null` は Unity の偽 null を見ないので、`PlayerScene` が `UnityEngine.Object` としての判定を渡す。
- **Title と InGame の間。** `SampleGame.OutGame` は `SampleGame.InGame` を参照しない。delegate を `DependOnAll` で結ぶ。asmdef の参照は足さない。
- **Title の自動開始は、program の「足すのは経路の再生と入力の占有・返却だけ」に対する最小の追加である。** Player に外から開始を送る口が無い（Home は今も自動で InGame へ進むので、触れない）。比べて捨てた案: OS の入力を送る（窓の前面と座標に依り、人の代行が要る）、DebugSocket の command を Player に開く（製品の操作の口が増える）。自動開始は、ボタンと同じ `HandleStartRequested` を呼ぶ。
- **幅の guard は `#if UNITY_EDITOR || OSM_SCENE_LOAD_WIDTH_MEASUREMENT` とする。** ProjectSettings に触れず、Editor と測定用の build の両方で選べる。設定が無い時は今の semaphore の経路をそのまま通る（段 1・2 と、普段の Editor）。設定が 1 か 2 の時は、どちらも `MeasuredSceneLoadGate` を通り、permit の数だけが違う（幅 1 だけ今の経路を通すと、gate の実装の差が幅の差に混ざる）。gate の規則:
  - load は identity の順番 → permit 1 つの順に取り、逆の順に返す。
  - close と預かりは、排他の順番 → 全部の permit の順に取り、逆の順に返す。全部の permit を取る操作は、排他の順番で 1 つずつ通す。取る途中の取消・例外では、取れた分だけを返す。
  - identity ごとの待ちは、一度作ったら gate の寿命の間は消さない（返す時に消すと、2 本目と 3 本目が別の待ちで進み、二重ロードになる）。
  - close の今の順（停止の通知 → asset の gate → scene の gate）は変えない。
  - 待ちは `SemaphoreSlim` で作り、再開の仕方を今と揃える。
  不正な値は起動を失敗にする。**撤去の条件:** 「owner に返す事」の 1 の答えが出た時、または 2027-02-28 の早い方に、guard の中を全部消す（S-9-7 の作業に入れる）。

### 3.1 経路（版 `rf-1`）

高さ 28。位置は `unscaledTime` の経過だけで決まる。

| # | 区間 | 動き | 時間 |
|---|---|---|---|
| 1 | `fill` | spawn `(125, 1125)` で静止 | 10 秒 |
| 2 | `approach` | `(125, 750)` へ 42 m/s | 8.9 秒 |
| 3 | `cross` | `(2125, 750)` へ 42 m/s（常駐の多い中央の横断） | 47.6 秒 |
| 4 | `boost` | `(125, 750)` へ 100.8 m/s | 19.8 秒 |
| 5 | `teleport` | `(2125, 125)` へ瞬間移動して静止 | 10 秒 |
| 6 | `still` | `(125, 1125)` へ瞬間移動して静止（出入りの止まった時間） | 20 秒 |
| 7 | `leave` | 入力を返し、世界の操作を止め、InGame → Title の遷移を出す（枝の撤去） | 遷移の所要 |
| 8 | `rest` | Title で待つ。周回が残っていれば開始を要求する | 5 秒 |

1 周は約 2 分、1 run は 2 周。座標・速度・時間を変えたら版を上げる。セルの配置が変わっても版は変えず、content の revision の違う別の workload として扱う。

### 3.2 飛行の記録

新しい記録器は作らない。駆動役は既存の `ILogger` で、開始・各区間の始まり・周の終わり・完了・失敗を 1 行ずつ書く。各行に、経路の版、周、区間、4 つの口と同じ単調時計の µs、frame を入れる。DebugStudio の log の保存に残るので、telemetry の行を区間へ割り当てられる。区間の行には、rig の実際の位置も入れる。区間の始点へ動かした後に書くので、`teleport`・`still` の行は移動の後の位置になる。失敗の行が在る run は E3 不成立とする。周回数・実効の Level・profiler の有効は開始の行に書く。幅は駆動役が書かない（設定の値を写すと、切替の無い build でも「2」と残る）。適用した側が実効値を書き、その行が無い run は「切替なし」と記録する（E・P ではこれが正しい。W では不成立。§5.3）。

開始の行は、最初の Title の休止（5 秒）の後、開始を要求する直前に出す。完了の行は、最後の周で Title に戻り、休止が終わった時に出す。script は DebugStudio の待ち受けを確かめてから Player を起動する。開始の行が保存に在れば接続は先に済んでいるので、開始の前の診断は要らない（溢れの件数は process の開始からの累計なので、完了の後に 1 回読めば足りる）。途中で切れて行を失えば `producerSequence` の欠番に出る。保存は、DebugStudio を閉じて書き終わった後に読む。

## 4. 実装計画

- **開始条件:** (1) この HANDOFF が凍結されている。(2) PR #357 を含む `develop` を取り込んである（2026-12-27 に済み。owner の指示。**実測は全部、#357 を含む head で行う**）。B の開始の時に `develop` がさらに進んでいたら取り込み、§3 の file の形の違いが配置・契約を変えない事を確かめる。
- **順序:**
  1. B-1: log の抜けの修理、駆動役、受領書の define の欄、Harness の関数の移動と `reference-flight.ps1`（幅の並びを含む）、test。→ 発見 C と独立レビュー → Hα を固定 → 判定（E、続けて P）。
  2. P の証拠を固定する（local tag と evidence）。§2.5 の W の再分割の 4 を判断する。
  3. B-2: 幅の切替と測定用の build、test。→ B-1 からの差分だけを発見 C と独立レビュー → Hβ を固定 → 判定（W）。
  4. 証拠の監査（C'）を E・P・W についてまとめて 1 回。→ 最終の head で全回帰ゲートを 1 回。→ Phase D。
- **標準の工程との違い:** 実装とレビューが 2 巡になる。幅 1 の基準値を切替の前に取り終える owner の指示のためである。Phase A・HANDOFF・PR・C'・全回帰ゲートは 1 回のまま。
- **Hβ での E・P の証拠の再利用:** 差分の許可の一覧は、guard の中（`MeasuredSceneLoadGate.cs`、`AssetManagement` の 2 file、`AbstractApplicationInitializer.cs`）、build の adapter・coordinator の測定用の種類、B-2 の test、文書とする。`tools/Harness/` は変えない。W1 の照合が全 file を見る。一覧に収まれば E・P の飛行の証拠を再利用し、外れたら届く範囲を取り直す。判定必須の限定 run は Hβ でも 1 回流す。誤った実装の patch（X1〜X6）の再利用は [flow](../../.agents/skills/osm-workflow/references/flow.md) の点検に従う。
- Phase B から Phase A へ戻す条件: asmdef の参照、公開 API、`SceneState`、Telemetry の name・payload の追加が要る。候補で出ない行に依らないと完走を判定できない。
- 対象外を維持する方法: `SceneDirector`・`WorldStreamingController`・Telemetry・DebugStudio の製品の code は変えない（DebugSocket の送り手の §3 の修理だけが例外）。記録が足りない時は「提供しない値」として報告し、このスライスで口を足さない。

## 5. テストとレビュー計画

- 単体テスト（EditMode。Unity の Scene を開かない）: `ReferenceFlightRouteTests`、`ReferenceFlightDriverTests`、`TitleAutoStartTests`、`ReferenceFlightWiringTests`、`DebugSocketRealtimeStreamTests`（1 つ・複数・複数の書き込みに割れた frame、長さの前置きの途中での割れ、0 でない offset、不正な長さの後の正常な書き込みが 1 回だけ届く事、未接続と溢れの時の buffer の返却）、`MeasuredSceneLoadGateTests`、`ContentSceneLoadWidthTests`（偽の native）、`PlayerBuildKindDefinesTests`。時間は注入し、待ちは signal で行う。W3 の競合は、2 本を進行中にして預かりと close（と、預かり 2 本）を待たせ、2 本を 1 つずつ終わらせる順で確かめる。
- 差し戻し中の起点 `-Filter`: `ReferenceFlight|TitleAutoStart|TitleStartReadiness|PlayerWorldReadySequence|FlyController|DebugSocketRealtimeStream`（B-1）。`MeasuredSceneLoadGate|ContentSceneLoadWidth|ContentDirectorySession|PlayerBuildKindDefines`（B-2）。
- 判定必須テスト:

| 受け入れ条件 | test（class 名。method 名は B が決め、判定 C が対応表に完全名を書く） |
|---|---|
| E1 | `ReferenceFlightWiringTests`（installer）、既存の `TitleStartReadinessTests` |
| E2・E3 | `ReferenceFlightDriverTests`、`ReferenceFlightRouteTests`、`TitleAutoStartTests` |
| E6 | `DebugSocketRealtimeStreamTests` と、run の照合 |
| W1 | `PlayerBuildKindDefinesTests` と、本文の照合 |
| W2・W3 | `MeasuredSceneLoadGateTests`、`ContentSceneLoadWidthTests` |

- 誤った実装の patch:

| ID | 誤り | 条件 | 赤くなる test |
|---|---|---|---|
| X1 | 横断の区間で位置を更新しない | E3 | Route / Driver |
| X2 | 占有の時に入力を OFF にしない | E2 | Driver |
| X3 | 外した後も rig を動かす | E2 | Driver |
| X4 | 例外の後に入力を返さない | E2 | Driver |
| X5 | 設定が無くても駆動役を作る | E1 | Wiring |
| X6 | 進行中の遷移を待たずに Title を始める（2 周目が始まらない） | E3 | TitleAutoStart |
| X7 | 同じ identity の直列化を外す | W2 | Gate / Width |
| X8 | close が permit を 1 つだけ取る | W3 | Width |
| X9 | permit の待ちの取消で、identity の順番を返さない | W2 | Gate |
| X17 | identity の待ちを、返す時に消す（同じ identity の 3 本で二重になる） | W2 | Gate |
| X18 | 不正な長さで `Write` から例外を出す | E6 | RealtimeStream |
| X10 | `Playable` に define を渡す | W1 | Defines |
| X11 | 同じ identity の 2 つ目が permit を先に取る（別の identity を塞ぐ） | W2 | Gate |
| X13 | 1 回の書き込みの 2 つ目以降の frame を送らない | E6 | RealtimeStream |
| X14 | 割れた frame の残りを次の書き込みへ持ち越さない | E6 | RealtimeStream |
| X15 | 全部の permit を取る操作を、排他の順番で通さない | W3 | Gate / Width |
| X16 | 全部の permit を取る途中の取消で、取れた分を返さない | W2 | Gate |
| X12 | Title・InGame が閉じた後も、駆動役が渡された口を呼ぶ | E2 | Driver |

- 全回帰ゲートの適用除外: なし。最終の head で 1 回、`-WithGraphics` を付けて流す。
- Harness の offline test: 移した関数の既存の test（`S94aListeners`・`S94cFrameTelemetry`）と、`reference-flight.ps1` の run の並び・中断・他の Unity の検出の test。

### 5.1 A2 の独立レビューと A3 の採否

入力は base `40f34714` の clean checkout と、初稿の固定 copy（SHA-256 `e6c42c6b814bf7e92b72be9a691f1d629436e33fc57a4511a6c800fb34896bb8`）。3 つの担当は互いの指摘を見ていない。計画と同じ系列なので `独立性制約あり`。全部静読で、Unity・test・build は動かしていない。

**目的レビュー**（入力は §1 の「目的」「利用者」の原文だけ。SHA-256 `ba1b32d2565283d204bffcd9bfb8c0a740f51f60db128d49f130f44bcce093ab`）。保証すべき事 8 件と、作らない物 8 件は、初稿の §1 の対象外と §2.2 に含まれていた。対応: 実経路の Player の値 = Y1・P1、同じ条件での再実行 = Y4、内部の構造に依らない口 = P5、欠落を良い値に見せない = E6・N3、揺れ = P3、操作との突き合わせ = E3、元の data からの再現 = §5.4。「観測の負荷が比較を歪めない」は、測り直さず S-9-4c の証拠を使い、比べる両側を同じ Level にする事で受ける。目的・利用者の欄の文言を問う指摘は無かった。

**代替構成**（同じ担当へ §1.1 だけを渡した）。段・飛行・Title の開始・固定した基準値の案は同じ形だった。

| 違い | 採否 | 理由 |
|---|---|---|
| 駆動役を測定用の assembly に置き、測定の build にだけ入れる | 不採用 | 段 2 は製品と同じ build の値を取る。別の build にすると、基準値が製品の値でなくなる。asmdef も増える |
| 幅の切替を、マージしない commit に置く | 不採用 | 判定した head と最終の head がずれ、W の証拠と test が PR の外に残る。guard と撤去の条件で製品から外す |
| 段 2 の幅 1 と、切替の build の幅 1 のずれを見る | 採用 | W5 に足した |
| 区間の印を telemetry に出す | 不採用 | name・payload の追加になる。log の保存で足りる |

**アーキテクチャゲート**

| 指摘 | 採否 | 反映 |
|---|---|---|
| gate の待ちの部品と取得の順が無く、幅以外の差が混ざる。permit を先に取ると別の identity を塞ぐ | 採用 | §3、W2、X11 |
| 駆動役が書く幅は実効値にならない | 採用 | §3.2。適用した側が書く |
| native の開始の後の取消で、今の code でも同じ identity が 2 回 native へ進める | 採用 | N5 の範囲を限り、§2.6 へ送る。直すのは切替の範囲の外 |
| 測定用の種類が `playable` と同じ写し先・記録の名前になる。受領書に define の欄が無い | 採用 | §3。欄は B-1 で入れる |
| 退出・休止・Title の口の持ち主が無い | 採用 | §3、X12 |
| 登録の口・Layer・例外の扱い | 採用 | §3。`ReferenceFlightInstaller` を分けた |
| rig の偽 null と、quitting の順 | 採用 | N2、§3 |
| 関数の移動で既存の Harness の test が落ちる | 採用 | §3 |

asmdef の参照の追加は要らない。close が全部の permit を取る形に、死鎖の列は見つからなかった。

**統合のリスク・再分割の条件・独立した検証**

| 指摘 | 採否 | 反映 |
|---|---|---|
| W4 が Summary の run に E5 を求め、必ず未達になる | 採用 | E5・W4、WP-V を足した |
| `boost` が動かなくても E3 が GO になる | 採用（直し方を変更） | 区間ごとの期待と実位置。提案の「Stable を求める」は、ロードが追いつかないだけの正しい実装を落とすので、行が出る事に変えた |
| 待ちの µs は 0 にならず、再分割の 4 が当たらない | 採用 | §2.5 の 4 |
| `reference-flight.ps1` を Hβ で変えると、patch の全部の取り直しになる | 採用 | 幅の並びを B-1 へ移し、§4 で Harness を固定した |
| W1 の照合が `AssetManagement` しか見ない | 採用 | W1、§4 |
| Player で 9 問に答えていない | 採用 | P4 |
| 連番は末尾と他の行の欠落を見逃す | 採用 | E6 |
| gate の待ちが別の区間に付く | 採用 | §5.3 |
| 再分割の 2・3 に、レビューの往復と build の失敗の穴 | 採用 | §2.5 の 3 |
| P5 を確かめる場合が無い | 採用 | P5、§5.4 |

**A2 の後の追記（2026-12-27、疎通の結果）。** log の抜けの修理（§3、X13）、E6 の `producerSequence` と `shape` の条件、DebugStudio の build の条件を足した。この分は A2 の独立レビューを受けていないので、外部計画レビューで見る。

**外部計画レビュー**（2026-12-27、対象 commit `b251e9ee`。静読。統合の方針、E→P→W の順、Hα の固定、W の再分割の条件は支持）

| 指摘 | 採否 | 反映 |
|---|---|---|
| P1: 全部の permit を取る操作どうしが、幅 2 で死鎖する。W3 の範囲に預かりの Scene が混ざる | 採用 | N5、W3、§3 の gate の規則、X15・X16。預かりが asset の gate を取らない事を code で確かめた |
| P1: 連続した窓は、完全な標本を保証しない | 採用 | E6、§5.3、§5.4 の合成の場合。欠測の在る run は取り直す側に決めた（疎通では飛行中の欠測が 0 で、満たせる条件である） |
| P2: 対照が「幅だけ」でない | 採用（同じ gate を通す案） | §3、W5。本数は増えない |
| P2: 開始の行、接続、診断の順が決まっていない | 採用（開始の前の診断をやめる形） | E6、§3.2。範囲の両端を行で決め、欠番で欠落を見る |
| P2: log の書き込みの境界を確かめてから修理を決める | 採用 | §1.1、§3、X14、test。frame は実際に割れるので、持ち越す契約にした |

**変えた所の再レビュー**（2026-12-27。gate の規則と log の修理だけ。A2 のアーキテクチャの担当。入力の SHA-256 `e281408759e7b0a4d3d71b58d41b0a39f1a257d272cde9d18f7f58a39a22dfaa`）。gate の規則に死鎖・二重ロードの列は見つからなかった。他の観点（目的、統合のリスク、照合）は、目的・段・判定の構成を変えていないので再レビューしない。

| 指摘 | 採否 | 反映 |
|---|---|---|
| `Write` から例外を出すと、送れた行の重複と不正な frame の送り直しが続く | 採用 | §3、X18。送り直しは ZLogger を単独で動かして確かめた |
| X9 が、load で実際に漏れうる物（identity の順番）を突いていない | 採用 | X9 |
| identity ごとの待ちの寿命が決まっていない | 採用（消さない） | §3、X17。identity の種類は content の Scene の数で上限が決まり、測定用の code だけに在る |

**外部計画レビュー 2 巡目**（2026-12-27、対象 commit `3673b6f4`。静読。1 巡目の 4 件は解消。下の 2 件を直し、合成の場合の全件を最終版で通せば凍結に賛成）

| 指摘 | 採否 | 反映 |
|---|---|---|
| P2: 待ちの区間を native の開始から逆算すると、実際の待ちとずれ、競合を見落とす | 採用 | §5.3、§2.5 の 4、K26〜K28。gate の取得の後に受付の検査と content の追加の待ちが入る事を code で確かめた。疎通の記録では取得から native の開始まで 3〜131 µs で、正しい端点で数え直しても競合は幅 1 で 47 件、幅 2 で 46 件のまま |
| P2: 幅の行が無い W の run を幅 1 と見なせてしまう | 採用 | §5.3、W4、W5、§3.2、K29〜K32 |

A2 の再レビューはしない。変えたのは記録の読み方と W の run の成立条件だけで、設計・配置・段の構成は変えていない。読み方は code と疎通の記録と、下の最終版の照合で確かめた。

**照合の試行**（2026-12-27。外部計画レビューの反映の後。起草に関わっていない担当が、判定の規則の抜粋と K1〜K23 の条件だけから照合を書いた。`独立性制約あり`。抜粋の受け入れ条件の表に不合格例が在るので、K4・K11 などは盲検でない）

- 試行した HANDOFF の copy の SHA-256 は `e0718c4c8d4507e95237f745ce913478246e3ebfa832912eff341023f415e831`。23 件のうち、期待と一致 23、不一致 0、未実施 0。
- これは試行した版の結果で、下の修正を入れた版の検証ではない。K24・K25 は試行の後に足した。直した後の版は、下の「最終版の照合」で通した。K1〜K23 の期待は、修正の後も変わらない事を 1 件ずつ見直した。
- 答えを変える読みは全部、本文で 1 つに閉じた: 区間の行の位置、窓の両端、再分割の 4 の範囲、幅の行が無い run、要求の証拠、失敗の行、E5 の Summary での範囲、集計を止める条件、0 件の値、p95、K2 の番号、`Stable` の行の範囲、`boost` の新しい個体。E3 は開始の行を見ない（E6 が見る）。
- 見つかった穴と採否:
  - `boost` の後にロードが止まっても E3 が成立する: 採用。`Stable` に数える行の範囲を限り、`teleport` にも期待を置いた（K24）。
  - 所要の ms の丸めで、幅 1 が重なって見える: 採用。µs の欄だけで計算する（K25）。
  - identity と中心の対応が run の記録に無い: 採用。
  - 中央のセルが常駐していると `boost` で正しい記録が落ちる: 不採用。対象は 550 を超えて離れたセルだけで、そこに残っていれば retain の外の残留である。
- 直した規則（E3 の期待、native の重なり、競合した待ち。待ちは 2 巡目の指摘の後の作り方で数え直した）を、疎通の Player の記録（幅 1 と幅 2 の各 1 run、計 4 周）に当てた。1 周 39 件の期待に不足は無く、`boost` は 5 列とも行が在り、native の重なりは幅 1 で 0 組、幅 2 で 45 組、競合した待ちは 47 件と 46 件だった。log の抜けで失われた `fill` の行の時刻は、次の区間から逆算した。

**最終版の照合**（2026-12-27。外部計画レビュー 2 巡目の反映の後。照合の試行と同じ担当。前回の自分の照合を直して使ったので、独立の 2 人目ではない）

- 照合した HANDOFF の copy の SHA-256 は `668d2439b556e21a507dfd4ac752f04568d448520db554b875ecfe2ab7dd51de`。判定の規則の抜粋は `98a20bec51175c02cba3d25ff6ae42c42b941635f0d6acb54ca9f8a2f6585b22`、合成の場合の条件は `728e90f61488a2b056ce5774c49b762cebf6bfaccd453f01888fe2492b9c0b1e`。凍結版との違いは §0・§2.5 の未決事項の行・この節の記録だけで、判定の規則と合成の場合は同じである。
- 結果: K1〜K35 の 35 件のうち、期待と一致 35、不一致 0、未実施 0。
- 誤った照合を 2 つ当てた。待ちを native の開始から逆算すると K26 が「当たる」に変わり、幅の行が無い W の run を幅 1 と見なすと K29 が成立に変わる。2 巡目の指摘の誤りを、合成の場合が見分ける。
- 通す途中で見つけて直した所: 欄が丸ごと欠けた行を「競合・重なり無し」と読めた（E6 の (6)、K33〜K35）。1 周目の周の始まり、`nativeMicroseconds` が長さである事、再分割の 4 に使う run、W4 を当てる run、W5 に入れる run を 1 つに決めた。この変更に合わせて K21・K25 を測定用の build の run に直した。
- run の採否を変える読みは、試した範囲で残っていない。§3.1 の「常駐の多い中央」は、resident の数が多い場所という意味で、離れても外れないセルの意味ではない（疎通の 4 周で、`cross` と `boost` の期待は全部満たされた）。

統合の妥当性: 統合で増える危険は、W の失敗が E・P を止める事と、後の変更が基準値を汚す事の 2 つである。前者は段の直列・別々の判定・再分割の条件で、後者は Hα の固定と W1 の照合で受ける。E と P を分ける利点（失敗の切り分け）は、判定を分ける事で保てる。W を初めから別のスライスにする案は、同じ飛行の照合・C'・全回帰をもう 1 回行う費用に対して得る物が無いので採らない。

### 5.2 実行時の検証経路

担当は判定 C（AI。人の操作は要らない）。同じ PC で、他の Unity・build・test が動いていない時に行う。script は他の `Unity.exe` を見つけたら始めず、飛行の間に現れたらその run を不成立にする。

| run | 場所 | Level / 幅 | 本数 | 用途 |
|---|---|---|---|---|
| E-S | Editor（installed の Built Play） | Summary / 1 | 2 | E3・E6、L4 |
| E-V | 同 | Verbose / 1 | 1 | E4・E5 |
| P-W・P-1〜P-6 | `Playable` | Summary / 1 | 暖機 1 + 6 | P1〜P3 |
| P-V | 同 | Verbose / 1 | 1 | P4・E5、VFX の画面 |
| WE-1・WE-2・WE-V（幅はどれも設定で明示） | Editor（Hβ） | Summary / 1・2、Verbose / 2 | 各 1 | W4 |
| WP-W・WP-1〜WP-8（同） | 測定用の build | Summary / 1→2、2→1、1→2、2→1 | 暖機 1 + 8 | W4・W5 |
| WP-V | 同 | Verbose / 2 | 1 | W4 の E5（費用の集計から外す） |

- content は `spring-full` を Editor と Player の両方で使い、同じ revision にする。Editor の Built Play の候補は Player 向けの content を読むので、同じ物を install できる見込みだが、`spring-full` での実行は未確認。成立しない時は `spring-planner-whitebox` を Editor だけで使い、companion の有無が違うと書く（E の判定は変わらない）。
- Player は script から直接起動する（build は既存の `BuildPlayable` の test で行い、測定の間は Editor を閉じる）。起動の引数は窓・1280×720。環境変数は、周回数、DebugSocket の有効・接続先、Level、幅だけを置き、他の `SAMPLEGAME_` は消す。
- 完了は、DebugStudio の log の保存に完了の行が出た事で知る。上限は 1 run 8 分。その後に窓へ終了を要求し、exit 0 を確かめる。保存の drain は DebugStudio を閉じて確かめる。
- run ごとに残す物: commit、build の受領書、content の identity・digest・contentSet、候補数・resident・desired・Focus の数（`StreamingStats`）、`LoadRadius`・`UnloadRadius`・`maxInFlight`、経路の版、周回、組・順番・幅、Level・profiler の実効値、Unity と package の版、Editor / Player、scripting backend、Editor の code 最適化、quality、解像度、機種、開始と終了の時刻、暖機の有無。identity とセルの中心の対応（content の候補から写す。格子の列 i・行 j は identity の 2 つの番号）。cache の状態は測らないので「不明」と書く。HUD は通常の表示のまま。
- DebugStudio（App と CLI）は、run の前に判定の head の code から build した物を使い、build の commit を run の記録に残す。
- 初回の実機の未知（InGame への入場、4 つの口の IL2CPP での出方、幅 2 の同時ロード）は 2026-12-27 に確かめた（§1.1）。B で同じ確認の run は行わない。Editor の Built Play で `spring-full` を使う事だけが未確認で残る。
- 所要の見込み: Player は段 2 が約 40 分、段 4 が約 50 分、Editor は合わせて約 30 分。build と起動は別。

### 5.3 基準値の値と読み方

- 単位は run × 周 × 区間。1 周目（起動後の初回）と 2 周目（再入場）を混ぜない。区間への割り当ては、行の終点の単調時計で行う。`UpdateActivationGate` だけは、終点から所要を引いた始点の区間に入れ、跨いだ数を添える（行は gate が開いた時に出るので、終点で割り当てると、横断の間の待ちが静止の値になる）。
- ロード: `ContentSceneLoad` の件数と、`elapsedMs`・待ち・native の中央値・p95・最大。`SceneLoadPeriod` は閉じた理由ごとの件数と所要、ロード中に外された個体の数とロードに使った時間。
- gate: `UpdateActivationGate` の件数・中央値・最大・閉じていた Update の回数。
- frame の窓の条件（「完全な飛行」）: 開始の行と完了の行の間に全体が入る窓（`firstFrame`・`lastFrame` は両端を含む）が 1 つ以上在り、隙間も重なりも無く続く。その全部で、`expectedSlots` と `validSlots` が 120、`missingSlots` が 0、範囲が 120 frame、4 つの桶の合計が `validSlots`、16.667 ms と 33.334 ms の追加の件数が在り、桶の合計と矛盾しない。最初の窓の始まりは開始の行の frame から 120 以内、最後の窓の終わりは完了の行の frame の手前 120 以内。
  - 1 つでも満たさない run は、値を集計せずに取り直す。観測率で補正しない。
  - 両端の 120 frame 未満は仕様で窓に入らないので、失敗ではない。飛行の時間と、窓が覆った時間を別の欄に書き、割る数には覆った時間を使う。
- frame の値: 16.667 ms 以上と 33.334 ms 以上の数、`maxIntervalMicroseconds` が 50,000 以上の窓の数を、窓が覆った観測時間（単調時計）で割る。窓が区間を跨ぐ時は、終点の区間に入れ、跨いだ数を書く。上限なしで回すので、frame の数では割らない。
- memory: Summary の `SceneLoad`・`SceneUnload` の native・managed の最大と、周の終わりの値。`AssetRetention` の保持数。候補では前者が出ないと添える。
- 数え方: 集計するのは E3・E6・P2 が成り立つ run だけ。該当の行が 0 件なら、件数は 0、中央値・p95・最大は「該当なし」とする（欠測とは別に書く）。p95 は、小さい順に並べた時の順位が 0.95 × 件数以上になる最初の値（補間しない）。1 周目の開始の行から `fill` まで、2 周目の前の周の終わりの行から `fill` までは「入場」という別の区間に入れる。
- native の区間（W4）は、[`nativeStartMicroseconds`, `nativeStartMicroseconds` + `nativeMicroseconds`) とし、整数の µs の欄だけから読む（`nativeMicroseconds` は長さ）。native を始めなかった行（読み込み済み、途中の取消・失敗）は対象外。端が接するだけなら重なりと数えない。
- 欄の欠け: 結末が `Completed` の `ContentSceneLoad` の行には、`queueMicroseconds`・`nativeStartMicroseconds`・`nativeMicroseconds` が全部在る事を求める。結末（`stage`）の無い行も、欠けた行に数える。欠けた行が 1 つでも在る run は E6 不成立とする（重なりや競合が「無い」と「読めない」を混ぜないため。疎通の 2 run では 208 行とも在った）。
- W4 の重なりの条件は W の run に当てる。E・P の run の重なりは値として書き、1 組以上在れば、読み方か実装の誤りとして止めて調べる（原因が分かるまで、その run の値を集計しない）。W5 に入れるのは、E3・E6・Level・幅の条件を満たす run とする。
- 待ちと保持の区間（再分割の 4）は、`ContentSceneLoad` の行から次のように作る。gate を取ってから native を始めるまでに受付の検査や content の追加の待ちが入るので、`nativeStartMicroseconds` から逆算しない。
  - 始まり = `observationMicroseconds` − round(`elapsedMs` × 1000)。取得 = 始まり + `queueMicroseconds`。待ち = [始まり, 取得)。保持 = [取得, `observationMicroseconds`)。
  - native を始めなかった行も、待ちと保持の両方を数える。`queueMicroseconds` も native の欄も無い行は gate を取らずに終わった行なので、待ちを [始まり, `observationMicroseconds`) とし、保持は無い。
  - 不明とする行: `queueMicroseconds` が無いのに native の欄が在る。または、`elapsedMs` × 1000 が整数から 0.01 を超えて離れる。または、始まり ≤ 取得 ≤ `nativeStartMicroseconds` ≤ native の終わり ≤ `observationMicroseconds` の順（在る欄だけ）が崩れる。1 つの run の `elapsedMs` が全部、整数の ms なら、丸められたと見てその run の全部の行を不明とする。
  - 数えるのは、段 2 の本番の 6 run（P-1〜P-6）の、開始の行から完了の行までの行。E3・E6 が成り立つ 6 run が揃ってから判定し、揃うまでは「未判定」とする（不成立の run は取り直す）。競合した行が 1 件でも在れば、4 に当たらない。競合が 0 件で不明の行が在る時は「不明」と書き、4 に当たるとはしない。
- 幅: E・P（Hα）は切替が無いので、幅の行が無い事を求め、幅 1 として見る。W（Hβ）の run は暖機も含めて全部、適用した側が書いた実効値の行が 1 つ在り、計画した幅と同じ事を求める。無い・違う run は W4・W5 を不成立とし、幅 1 とは見なさない。
- 揺れ: 値ごとに 6 本の範囲と、奇数の 3 本と偶数の 3 本の中央値の差。これより小さい差は言わない。合格の線は決めない。

### 5.4 高コスト証拠と判定 C の照合

- 高コスト証拠: Player の build 2 種と、飛行の run。取り方は §5.2。
- 方式: **判定 C の offline 実行。** 判定 C の担当が照合を書き、保存の複製に当てる。先に、A3 で凍結する合成の場合に通す。
- 期待値の導出の規則（実装から独立）: セルの中心は、各列 x = 125 + 250i（i = 0〜8）、各行 z = 125 + 250j（j = 0〜5）。経路の表から 0.2 秒ごとの位置を計算し、中心までの XZ の距離が 375 以下の時刻を desired とする。期待は周と区間ごとに作る。
    - `boost` の他の全部の区間: その区間の間に連続して 5 秒以上 desired のセルは、`Stable` の行を持つ。数える行は、経路の計算で、そのセルがその区間で desired になる前に、最後に 550 を超えて離れていた時刻（その周で離れていなければ周の始まり。1 周目は開始の行、2 周目は 1 周目の終わりの行）より後で、次の区間の終わり（`still` はその終わり）までの物だけとする。前に載った時の行で満たした事にしない。
    - `boost`: `cross` の終わりに 550 を超えて離れていて、`boost` で連続して 5 秒以上 desired になるセルについて、列ごとに 1 つ以上、始まりが `boost` の間に在る個体の `SceneLoadPeriod` の行（結末は問わない）が在る。最速の区間でロードが追いつかない事は S3 の答えであって失敗ではないので、`Stable` は求めない。
    - 行の実位置と経路の差は 1 m 以内。
    - 「届かない」は、全部の時刻で 375 + 25 を超えるセル。要求されたかは、`SceneRequest`・`SceneLoadPeriod`・`ContentSceneLoad` のどれかの行が在るかで見る。content の候補の体積の中心がこの格子と違えば、fixture の前提の不一致として止める。
- 合成の場合と期待（凍結する表）。書いていない条件は、K1 と同じ正しい値とする。

| ID | 条件 | 期待 |
|---|---|---|
| K1 | Summary・幅 1 の正常な 2 周 | E3・E6 成立 |
| K2 | K1 から `SceneLoad`・`SceneUnload`・`FrameIntervalCapture` を抜いた物（出さない配線なので、番号は詰めて振る） | E3・E6 成立。P3 の値は出て、memory だけ欠測 |
| K3 | 区間の行は順に揃うが、実位置は spawn のままで、spawn の近くのセルだけが載る | E3 不成立 |
| K4 | `boost` の間だけ `(2125, 750)` に留まり、西側のセルの新しい個体が出ない | E3 不成立 |
| K5 | 1 周目の後、2 周目が始まらず、完了の行が無い | E3・E6 不成立 |
| K6 | 「届かない」セルの `SceneLoadPeriod` の行が 1 つ在る | E3 不成立 |
| K7 | Verbose。1 周目のセルの個体 1 つに `AfterUnloading` が無い | E5 不成立 |
| K8 | Verbose。同じ identity の 2 つの個体の寿命が重なる | E5 不成立 |
| K9 | log の行が 1 つ抜け、`producerSequence` が 1 つ欠ける。`probeSequence` は連続 | E6 不成立 |
| K10 | 番号は連続するが、送信待ちの溢れの件数が 1 | E6 不成立 |
| K11 | 番号も窓の範囲も連続するが、飛行の途中の窓 1 つの `missingSlots` が 1（`validSlots` は 119） | E6 不成立 |
| K12 | 窓 1 つの桶の合計が `validSlots` と違う | E6 不成立 |
| K13 | 途中の窓が 1 つ無い（番号は振り直して連続） | E6 不成立 |
| K14 | 最後の窓の後、完了の行まで 80 frame が窓に入っていない | E6 成立 |
| K15 | 開始の行が無い | E6 不成立 |
| K16 | 4 つの口の行の `shape` が `Unknown` | E6 不成立 |
| K17 | 幅 1 の費用 run に `ScenePhase` の行が混じる | P2 不成立（その run を数えない） |
| K18 | ロード中に外された個体が 0 | P3 は「0。得なし」。欠測ではない |
| K19 | 幅 2 で、native の重なりが 0 組 | W4 不成立 |
| K20 | 幅 2 で、違う identity の重なりと、同じ identity の重なりが 1 組ずつ | W4 不成立 |
| K21 | 測定用の build の幅 1（実効値の行「1」は在る）で、native の重なりが 1 組 | W4 不成立 |
| K22 | 幅 2 で、違う identity の重なりが 3 組、同じ identity は 0（Summary） | W4 の重なりの条件は成立 |
| K23 | 段 2 の 6 run の全部で、待ちの µs は 1〜5 だが、別の identity の保持と重なる行が 0 | 再分割の 4 に当たる |
| K24 | `boost` の後、`teleport` と `still` の間のロードが止まり、そこで新しく載るはずのセルの行が無い | E3 不成立 |
| K25 | 測定用の build の幅 1（実効値の行「1」は在る）で、native の区間が µs で接していて、重なりは無い | W4 の重なりの条件は成立 |
| K26 | K23 の run の 1 つに次の 2 行が在る。A は gate の取得 100・終わり 200、別の identity の B は始まり 150・取得 200・native の開始 300（単位は µs、飛行の中の時刻からの差） | 競合 1 件。再分割の 4 に当たらない |
| K27 | K23 の run の 1 つで、gate を待つ間に取り消された行（`queueMicroseconds` と native の欄が無い）の待ちが、別の identity の保持と重なる | 競合 1 件。再分割の 4 に当たらない |
| K28 | K23 の 6 run の `elapsedMs` が全部、整数の ms に丸められている | 不明。再分割の 4 に当たるとしない |
| K29 | 測定用の build の幅 1 の run に、幅の実効値の行が無い。native の重なりは 0 | W4 不成立 |
| K30 | 測定用の build で、計画は幅 2、実効値の行は 1。native の重なりは 0 | W4 不成立 |
| K31 | 測定用の build の幅 1 の run に、実効値の行「1」が在り、重なりは 0 | W4 の幅と重なりの条件は成立 |
| K32 | 測定用の build の Summary の費用 run に `ScenePhase` の行が混じる | その run を W5 の集計に数えない |
| K33 | K26 と同じ競合が在る run で、全部の `ContentSceneLoad` の行から `queueMicroseconds` だけが欠けている | E6 不成立。再分割の 4 に当たるとしない |
| K34 | 測定用の build の幅 1 で native の重なりが在るが、`Completed` の行から native の欄が全部欠けている | E6・W4 不成立 |
| K35 | K34 で、同じ行から `stage` も欠けている | E6・W4 不成立 |

- 照合の試行: 2026-12-27 に 1 回行った（§5.1）。
- 人間の判断が要る条件: なし
- 独立性: A2 は同じ系列の別の文脈で行い、`独立性制約あり` と記録する。C' は A・B・C に関わっていない担当を充てる。

## 6. Phase B 実装結果

### B-1（§4 の順序 1）

- 開始の時に `develop`（`da0104c6`）を取り込んだ。進んでいたのは PR #352（Update の層の走査の修正）だけで、§3 の配置・契約に触れない。
- 実装: 責務マップのうち B-1 の行を全部。log の抜けの修理、駆動役・経路・installer と 2 つの Scene の口、受領書の `extraScriptingDefines`、Harness の関数の移動、`reference-flight.ps1`（E・P・WE・WP の並び）、test。asmdef の参照・`SceneState`・Telemetry の name と payload は変えていない。public にしたのは、`DependOnAll` が使う `ReferenceFlightDriver` と、既存の Scene・factory の省略できる引数だけ。
- HANDOFF との差（配置と条件は変えていない）:
  - 行数が見込みを超えた。`ReferenceFlightDriver.cs` 312 行（見込み 190）、`DebugSocketRealtimeStream.cs` 約 +95 行（見込み +30）、`reference-flight.ps1` 357 行（見込み 320）。どれも責務は 1 つのままで、増えたのは失敗の経路と理由の comment。
  - `reference-flight.ps1` の Player の run は、identity とセルの中心の対応を Player から読めないので、Editor の run が保存した `cell-centers.json` を引数で受け取り、写して残す。中には content の revision も入る。
  - `reference-flight.ps1` は、受領書の define で Player の種類の取り違えを起動の前に拒み、開始の行の周回・Level・profiler が指定と違う run を止める。値の合否は判定しない。
  - 責務マップに無い変更は 2 つ。`tools/Harness/tests/ScenarioDriver.Tests.ps1` に新しい driver の dry-run の test を 1 件足した。`tools/Harness/README.md` の「driver が import するのは `Scenario.psm1` だけ」に、`DebugStudioCapture.psm1` の例外を書いた。
  - `PlayerBuildKindDefinesTests` は、受領書の欄の分だけを B-1 で作った。測定用の種類の分は B-2 で足す。
- 実行した確認（implementation head と同じ内容の working tree。判定の証拠ではない）:
  - Unity の EditMode。§5 の B-1 の起点 filter に、変えた型を使う既存の test（`GameSceneFactoryTests`・`PlayerBuildKindDefines`・`SceneFlowTests`・`MessagePackZLoggerFormatter`・`InvalidCompanionConfigStartup`・`UpdateCoordinator`）を足し、160 件中 160 件が成功。
  - offline test: `ReferenceFlight`、`S94aListeners`、`S94cFrameTelemetry`、`Scenario`（25 件）、`ScenarioUnity`（31 件）、`ScenarioDriver`（23 件）、`Harness`（38 件）が全部成功。移した関数の本文は、移す前と 1 行も違わない事を差分で確かめた。
  - `contract-audit` と `docs-audit` は違反 0。
  - `reference-flight.ps1` が Editor へ送る読み取りと準備の C# は、Unity 同梱の compiler で今の assembly に対して compile できる事だけを確かめた。
- 未実行:
  - `reference-flight.ps1` の本番の run（Editor・Player とも。動かしたのは offline test と dry-run だけ）。検証用の checkout `reference-flight-E` に content を install する所と、Editor での `spring-full` も未確認。
  - 関数を移した後の `s94a-streaming-stats.ps1` の本番の run。
  - 受領書の新しい欄を持つ Player の build。
  - 誤った実装の patch（X1〜X6・X12〜X14・X18）の run と、全 EditMode 回帰（それぞれ判定 C と全回帰ゲートで行う）。
- implementation head commit: `041db3c0911db4ffbefe30a89d2b230c5846731b`
- Phase B 担当: root の、Phase A とは別のセッション。

### B-1 の修正（判定 E の NO-GO を受けて）

- 直した所: `Get-OtherUnityProcess` の先頭で、一覧から `$null` を除く。`Unity.exe` が 1 つも無いと、`Get-UnityProcessSnapshot` の空の戻り値が関数の境界で `$null` になり、1 件の process として読まれていた。起動の前の検査と、飛行の終わりを待つ間の検査は同じ関数を通るので、1 か所で両方に効く。他の Unity と自分の Editor の見分け方は変えていない。
- 足した test: `ReferenceFlight.Tests.ps1` に 1 件。`Get-CimInstance` だけを差し替え、実際の一覧の関数を通して、driver の 2 つの呼び出しと同じ式を動かす。0 件なら起動の前も待つ間も通り、他の Editor が 1 つ在ればどちらも見つける。直す前の code では、判定 E と同じ例外で赤になる事を確かめた。
- 同じ形の他の所: `reference-flight.ps1` と `DebugStudioCapture.psm1` の全体を読み、空の戻り値を受ける所を見た。他には無かった（受ける側が `@()` で包むか、`foreach` か、`$null` との比較で読んでいる）。直した所は上の 1 つだけである。
- 実行した確認（判定の証拠ではない）:
  - offline test は `ReferenceFlight`（13 件）、`S94aListeners`（15 件）、`S94cFrameTelemetry`（44 件）、`ScenarioDriver`（23 件）、`Scenario`（25 件）が全部成功。`contract-audit` と `docs-audit` は違反 0。
  - 本番の起動: `Unity.exe`・Player・DebugStudio が 1 つも無い事を確かめてから、この head で `-Group E -Only E-S1` を起動した。最初の検査を通り、2 番目の検査（port 5011 の占有）で止まった。飛行を始めないよう、port は確認の側で先に塞いでおいたので、この停止は意図した物である。検査の後の checkout の差分は 0。
- 未実行: Unity の test・build・飛行（`unity/` の差分は 0）。Player の run での 0 件の経路は offline test だけで確かめた。
- 検証用の checkout `reference-flight-E` は、上の起動でこの head に切り替わった。中の Player と content の cache はそのまま在る。
- implementation head commit: `cb6cd53515477b38e550b25da115711df4e151f4`
- 担当: 判定 E とは別の新しいセッション（Claude Opus 5.6）。

### B-2（§4 の順序 3）

- 実装: 責務マップの B-2 の行を全部と、§5 の B-2 の test。asmdef の参照・公開 API・`SceneState`・Telemetry の name と payload・`tools/Harness/` は変えていない。guard の外の変更は要らなかったので、§2.5 の「W の再分割」の 1 には当たらない。
- 使い方（判定 W の担当へ）:
  - 測定用の Player は、`PlayerKindEndToEndTests.BuildSceneLoadWidth` で build する。写しは `TestResults/s41/<S41_RUN_ID>/width/player`、build の記録は `width.json`、publish 先は `artifacts/width`。遊べる Player との違いは、define（`OSM_SCENE_LOAD_WIDTH_MEASUREMENT`）と出力先だけである。
  - 実効値の行は、DebugStudio の log の保存に `[SceneLoadWidth] effective=<幅>` の形で 1 回出る（category は `OneStarMaker.Runtime.AbstractApplicationInitializer`）。設定が無ければ出ない。
- HANDOFF との差（配置と条件は変えていない）:
  - 実効値の行は、適用した時ではなく、DebugSocket の接続が成立した時に書く。適用は最初の Scene の前で、まだ接続が無い。未接続の間の行は捨てられ、`reference-flight.ps1` は Player の log を保存しないので、適用の時に書くと W4 の行が必ず欠ける。値は設定からではなく、適用した gate から読む。接続を使わない起動ではすぐに書く。
  - このため `AbstractApplicationInitializer.cs` は +39 行になった（見込み +8）。`AssetManagement.ContentDirectory.cs` は +39 行（見込み +25）、`AdoptedScene.cs` は +8 行、gate は 95 行。全部が guard の中に在る。
  - gate を返す 3 か所は、`#if` に切替の版、`#else` に Hα の行をそのまま置く形にした。`finally` の 1 行の中へは、元の行を変えずに分岐を足せないためである。W1 の照合は、`#if` の側を捨てて `#else` の側を残して読む（製品の Player が compile する本文と同じになる）。
- 実行した確認（implementation head と同じ内容の working tree。判定の証拠ではない）:
  - Unity の EditMode。§5 の B-2 の起点 filter に、変えた型を使う既存の test（`AdoptedSceneTests`・`SealedAssetBackend`・`EditorSnapshotLoader`・`BeforeSceneLoadServiceStaging`・`FrameworkDebugCommands`・`PlayerContentConfiguration`・`InvalidCompanionConfigStartup`・`Bs4FixtureComposer`・`PlayHostBoundary`）を足し、211 件中 211 件が成功。その前の 2 回は、足した test の compile error で test が始まらなかった（製品の code の error ではない）。
  - W1 の下見: 3 つの runtime の file は、上の読み方で Hα と 1 行も違わない。gate の file は、guard の外が `#nullable enable` だけ。Hα からの差分の file は全部、§4 の許可の一覧に在る。
  - Player の側の compile: Unity 同梱の compiler で `OneStarMaker.Runtime` を `UNITY_EDITOR` なしで compile した。define なしでは gate の型も設定の key も assembly に無く、define ありでは在る。
  - `contract-audit` と `docs-audit` は違反 0。
- 未実行:
  - 測定用の Player の build と起動、Editor と Player の飛行（WE・WP）。実効値の行が DebugStudio の保存に届く事は、書く時点の test だけで、実機では未確認。
  - 誤った実装の patch（X7〜X11・X15〜X17）の run と、全 EditMode 回帰（それぞれ判定 C と全回帰ゲートで行う）。
- 修正の往復（§2.5 の「W の再分割」の 3）: 0 回。
- implementation head commit: `e44fb1398ff4188b87ea44e7a4fadc2d1bedb764`
- Phase B 担当: B-1・レビュー・判定とは別の新しいセッション（Claude Opus 5.6）。

### B-2 の修正（判定 W の NO-GO を受けて）

- 直した所: `ContentSceneLoadWidthTests` だけ。操作の最初の待ちの継続を test が預かり、届いてから走らせて、操作が次の待ちまで進んだ後の状態を見る（`HeldWait`）。継続が届かなければ、合格ではなく失敗になる。製品の code・他の test・asmdef は変えていない。
- 原因: permit が返ると、close の継続は `SynchronizationContext` へ投函される。その到着は thread の都合で決まり、30 回の yield が先に終わる事があった。
- 同じ形の他の所（この file と `MeasuredSceneLoadGateTests` の全部の test を読んだ）:
  - 直した: `AdoptionAndCloseDuringTwoLoads_BothEnd` と `TwoAdoptionsDuringTwoLoads_BothEnd_AndSurviveTheClose`。A の終端の直後に、待たずに「まだ預かっていない」と見ていた。前の 1 つは close が先に受付を止めるので、取得の数は誤った実装でも 0 になる。見る物を「先に待った側が終わっていない事」と drain に変えた。
  - 残した: `CloseDuringTwoLoads_ReturnsEveryTokenOfTheSession` の途中の `close.IsCompleted`。実物の session も自分で終端を待つので gate の誤りはここでは分からず、この test は終わりの token と unload の数で判定する。
  - 残した: `MeasuredSceneLoadGateTests.TwoExclusiveEntries_BothFinish_WhenTheLoadsEndOneByOne` の途中の `first.IsCompleted`。全部の permit を取る事は、`CancelHalfwayThroughTheExclusiveEntry_ReturnsWhatWasTaken` が待ちを挟まずに見ている。
- 実行した確認（implementation head と同じ内容の working tree。判定の証拠ではない。どの run も自然終了し、compile error は 0）:

| run | 結果 | 赤になった test と理由 |
|---|---|---|
| patch なし（B-2 の起点 filter に `AdoptedScene` を足した） | 98 件中 98 件が成功 | — |
| X8（判定 W の patch と同じ bytes） | 29 件中 2 件が赤 | `CloseDuringTwoLoads_WaitsForBoth_UnloadsBoth_AndRejectsLaterLoads`（drain が 1）と、close が先の `AdoptionAndCloseDuringTwoLoads_BothEnd` |
| X15（同上） | 29 件中 4 件が赤 | 預かりと close の 2 件、預かり 2 本、Gate の 1 件。どれも「待ちが終わらない」 |
| 預かりが permit を 1 つだけ取る誤り（凍結した表には無い。直した test の検出力を見るため） | 29 件中 2 件が赤 | 預かりが先の `AdoptionAndCloseDuringTwoLoads_BothEnd` と、`TwoAdoptionsDuringTwoLoads_BothEnd_AndSurviveTheClose` |

- `contract-audit` と `docs-audit` は違反 0。patch は戻し、差分がこの test の 1 file だけである事を確かめた。原記録は main checkout の `TestResults/s9-reference-flight-Bfix1`（git 管理外）。
- 未実行: X7 の取り直しと、判定必須の限定 run（判定 W の続き）。全 EditMode 回帰。Player の build と飛行（差分が test だけなので、判定 W の物を再利用する）。
- 修正の往復（§2.5 の「W の再分割」の 3）: 1 回。
- implementation head commit: `d2c6aaf004832958550b11aa2751217144689c76`
- 担当: B-2・レビュー・判定 W とは別の新しいセッション（Claude Opus 5.6）。

### 動作確認

- 未実施。経路・4 つの口・再入場の初回の確認は Phase A の疎通で済んでいて（§1.1）、B で同じ確認の run は行わない（§5.2）。実機の観測は判定 C が、E と P は Hα で、W は Hβ で取る。

## 7. Phase C

### 発見 C（B-1）

- 種別: 発見。GO の判定はしていない。
- 対象: `da0104c6` から implementation head `041db3c0911db4ffbefe30a89d2b230c5846731b` までの差分。その後の commit は、この票だけを変えている。
- evidence bundle: 未生成（固定した commit の差分を直接読んだ）。
- 構造適合: 適合。
  - B-1 の行の責務・所有者・依存は §3 の責務マップと一致した。asmdef・`SceneState`・Telemetry の name と payload の変更は無い。public の追加は §6 に書かれた物だけだった。
  - `ReferenceFlightDriver.cs`（312 行、見込み 190）は非分割妥当。周回の状態と、借りた口の受け渡し・失敗の後始末は、同じ状態を読み書きし、変わる理由も同じである。`reference-flight.ps1`（357 行）も run の実行と原記録の保存に留まり、値の計算を持たない。`AppInitializer.cs` は 481 行で、500 行の手前に収まる。
  - `DebugStudioCapture.psm1` へ移した 7 つの関数は、移す前の本文と改行 code の他は同じだった。
- 現在の問いを阻害する findings: なし。
- 確かめた主な経路:
  - N1: 周回数が無い・0・負・数でない時は駆動役を作らず、Title と PlayerScene の分岐も通らない。
  - N2: 入場の継続は、初期の枝の完了と同じ stack で走り、入力の ON から占有までに Update が挟まらない。撤去・破棄・例外・終了のどれでも、手放した rig に触れない。`Application.quitting` では Framework の一括解放が先に走り、`PlayerScene` の Dispose が rig を外す。その後の登録の解除は、破棄の後でも例外を出さない。
  - 2 周目の開始: 遷移の層は、進行の印を下ろしてから結果を確定する。Title の待ちはその後に空きを見るので、「遷移中」で無視されない。
  - log の修理: frame の切り出し、持ち越し、不正な長さの後の復帰、buffer の返却は §3 の規則と一致した。送信の queue は 1 つの frame を 1 つの message で送る。
  - `reference-flight.ps1`: 環境変数の名前、反射で呼ぶ member、受領書と baked の設定の key、距離政策の定数、log の保存の欄の名前が、今の code と一致した。
- 誤った実装の patch の言明: B-1 の X1〜X6・X12〜X14・X18 は、どれも起点 filter に入る test が赤になる経路を code で確かめた。赤にならない言明は無い。run は判定 C で行う。
- 判定 C の担当への注意（阻害ではない。code の変更は求めない）:
  - `reference-flight.ps1` は、`-CellCenters` で受け取った対応表の revision と、Player の content の revision を比べない。両方とも run の記録に残るので、照合の側で一致を確かめる（§5.2 の「同じ revision にする」）。
  - 開始の要求が Title の側で無視された時（content の準備の失敗など）、駆動役は失敗の行を書かず、script は 8 分の上限で止まる。完了の行が無いので E3 は不成立になり、誤って成立にはならない。原因は Title の log の行で読む。
- 後続スライスへ移送する findings: なし。
- 実行したテスト: `ReferenceFlight`・`S94aListeners`・`S94cFrameTelemetry` の offline test は全部成功。`ScenarioDriver` も 23 件が全部成功。`contract-audit` と `docs-audit` は違反 0。
- 未実行: Unity の test は流していない。B が同じ内容で起点 filter の 160 件を通していて、code の読みで再現の要る疑いが出なかったためである。判定必須の test の限定 run、patch の run、実機の証拠は判定 C で取る。
- 未確認事項: §6 の「未実行」に書かれた実機の経路（Editor の `spring-full`、script の本番の run、受領書の新しい欄を持つ Player の build）。
- 担当: B とは別の新しいセッション（Claude Opus 5.6）。独立レビューの所見は読んでいない。PR のコメントは、自分の読みを終えた後に読んだ（外部の計画レビュー 2 件と実装レビューの依頼文だけで、実装への所見は無かった）。

### 発見 C（B-1 の修正。差分だけ）

- 種別: 発見。GO の判定はしていない。
- 対象: `041db3c0911db4ffbefe30a89d2b230c5846731b` から `cb6cd53515477b38e550b25da115711df4e151f4` までの、`docs/` を除く差分。`reference-flight.ps1`（+2 行）と `ReferenceFlight.Tests.ps1` の 2 file だけで、`unity/` の差分は 0。固定した commit の差分を直接読んだ。
- 構造適合: 適合。直した所は、起動の前と飛行の間の 2 つの検査が共に通る `Get-OtherUnityProcess` の中の 1 か所で、責務・依存・配置は変わらない。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings: なし。
- 確かめた事:
  - `$null` を除いた後も、他の Editor・自分の Editor とその worker・path を読めない process の見分け方は変わらない。
  - 一覧の取得そのものが失敗した時は、0 件と読まずに例外で止まる（失敗する取得に差し替えて動かした）。「無い」と「読めない」は混ざらない。
  - 足した test は、直した 1 行を外した写しで、判定 E と同じ例外になって赤になる。
  - `Unity.exe` が 1 つも無い実際の PC で、一覧の戻り値は `$null` になり、検査は 0 件を返す。
  - 誤った実装の patch の言明（X1〜X6・X12〜X14・X18）は、どれも `unity/` の code と test だけを通るので、前の発見 C の読みは変わらない。run は §0 の決定どおり全部取り直す。
- 実行したテスト: `ReferenceFlight`（13 件）、`S94aListeners`（15 件）、`S94cFrameTelemetry`（44 件）、`ScenarioDriver`（23 件）が全部成功。`contract-audit` と `docs-audit` は違反 0。
- 未実行・未確認: Unity の test・build・飛行。修正した script の本番の飛行は、判定 E の続きで初めて流れる。
- 担当: B-1 の修正・判定 E とは別の新しいセッション（Claude Opus 5.6）。並行の独立レビューの所見は読んでいない。

### 発見 C（B-2 の差分）

- 種別: 発見。GO の判定はしていない。
- 対象: Hα（`cb6cd53515477b38e550b25da115711df4e151f4`）から `e44fb1398ff4188b87ea44e7a4fadc2d1bedb764` までの、`docs/` を除く差分（13 file）。固定した commit の差分を直接読んだ。
- 構造適合: 適合。
  - 差分の file は全部、§4 の許可の一覧に在る。asmdef・公開 API・`SceneState`・Telemetry・`tools/Harness/`・ProjectSettings の変更は無い。§2.5 の「W の再分割」の 1 には当たらない。
  - gate は permit と順番だけを持ち、台帳・Scene・Unity に依らない。`AbstractApplicationInitializer.cs` の増分（+39 行、見込み +8）は非分割妥当。設定の読み・適用・実効値の行は、同じ guard で一緒に消える。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings: なし。
- 確かめた事:
  - N4・W1: 3 つの runtime の file は、guard の `#if` の側を捨てて `#else` の側を残すと、Hα と 1 行も違わない（script で照合した）。gate の file で guard の外に残るのは `#nullable enable` と空行だけ。define を渡すのは測定用の種類だけで、受領書の値は build に渡した options の配列そのものである。`Playable` に渡す options は Hα と同じ。
  - `#else` の形: W1 を緩めない。`#else` の側は、製品の Player が compile する本文そのもので、guard の外の書き換えは同じ照合で見つかる。
  - N5・W2・W3（gate）: 取る順・返す順は §3 の規則と一致した。取得が例外で終わった時は、その場で取れた分だけを返し、呼び手は返さない。gate の切替は directory の登録より前だけなので、取った gate と返す gate は食い違わない。
  - close: 停止の通知 → asset の gate → scene の gate の順は変わらない。追加の待ちで 2 本の load が permit を 2 つとも持っていても、停止の通知が両方を起こし、受付の拒否で permit が返るので、close は進める。close の後に順番が来た load も、受付の検査で拒まれて permit を返す。
  - 実効値の行: 適用した gate の幅を読むので、設定が届かなければ出ない。log を捨てる条件は「session が無い」だけで、書く条件はその session が在る事なので、時点を接続の後へ移した理由は code と合う。終了の時は取消を先に見るので、接続の無いまま偽の行を書かない。DebugSocket が動いていない起動では待たずに書く。
  - 設定の名前: `reference-flight.ps1` が置く環境変数は、この設定の key に届く（大文字・小文字は区別しない）。Player の種類の取り違えは、受領書の define で起動の前に止まる。
- 誤った実装の patch の言明: X7〜X11・X15〜X17 は、どれも §5 の表の test が赤になる経路を code で確かめた。赤にならない言明は無い。run は判定 C で行う。
  - X8 は、`EnterExclusiveAsync` の側を 1 つにする patch なら Gate の test も赤になる。close の側だけを変える patch では、`CloseDuringTwoLoads_WaitsForBoth_UnloadsBoth_AndRejectsLaterLoads` の drain の検査が赤になる。
- 判定 W の担当への注意（阻害ではない。code の変更は求めない）:
  - W1 の本文の照合は、§6 の「B-2」の読み方（`#else` の側を残す）で行う。guard を `#else` ごと捨てると、元の行が消えて違いが出る。
  - 測定用の build は content も作り直す。content の revision が `cell-centers.json` と P の run の物と同じかは、script は比べない。照合の側で確かめる。
  - `ContentSceneLoad` の待ちには、同じ identity の順番の待ちも入る。
- 実行した検査: `contract-audit` と `docs-audit` は違反 0。
- 未実行: Unity の test・build・飛行は流していない。B が同じ内容で 211 件を通していて、code の読みで再現の要る疑いが出なかったためである。`tools/Harness/` の差分は 0 なので、offline test も流していない。
- 未確認事項: §6 の「B-2」の「未実行」に書かれた実機の経路（測定用の Player の build と起動、幅 2 の飛行、実効値の行が保存に届く事）。
- 担当: B-2 の実装とは別の新しいセッション（Claude Opus 5.6）。並行の独立レビューの所見は読んでいない。

### 発見 C（B-2 の修正。差分だけ）

- 種別: 発見。GO の判定はしていない。
- 対象: `e44fb1398ff4188b87ea44e7a4fadc2d1bedb764` から `d2c6aaf004832958550b11aa2751217144689c76` までの、`docs/` を除く差分。`ContentSceneLoadWidthTests.cs` の 1 file だけで、製品の code の差分は 0。固定した commit の差分を直接読んだ。
- 構造適合: 適合。足した `HeldWait` はこの test class の private な補助で、責務・依存・asmdef は変わらない。`Task.Delay`・`Thread.Sleep` は無い。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings: なし。
- 確かめた事:
  - 預かる継続は 1 つだけで、取り違えない。操作を始めた時に空いている gate と順番は同期に通るので、最初の待ちは 1 つ目の permit の待ちになる。間の UniTask の待ちは `SynchronizationContext` へ投函しない。
  - `Resume` は、継続を test の側で同期に走らせる。戻った時には、正しい実装は 2 つ目の permit の待ちに、誤った実装は drain・取得・終わりのどれかに着いている。判定 W で見逃した時間の関係は残らない。
  - 継続が 600 回の yield の中に届かなければ失敗になる。遅い PC で誤って赤になる事は原理の上ではありうるが、誤って成功にはならない。同じ上限は、この class の他の待ちが前から使っている。
  - 始めた後は元の context に戻すので、後から始める操作と、操作の 2 つ目からの待ちは、今までと同じ継続の経路を通る。
  - 預かりと close の test: close が受付を止めた後の預かりは取得の前に拒まれるので、取得の数では誤りが分からない。見る物を「先に待った側が終わっていない事」に変えた理由は code と合う。取得が 0 である事は終わりに見ていて、条件は弱まっていない。
  - 残した 2 か所: `CloseDuringTwoLoads_ReturnsEveryTokenOfTheSession` は終わりの token と unload の数で判定する。`TwoExclusiveEntries_BothFinish_WhenTheLoadsEndOneByOne` の途中の検査が見る事は、`CancelHalfwayThroughTheExclusiveEntry_ReturnsWhatWasTaken` が待ちを挟まずに見ている。どちらも残してよい。
- 誤った実装の patch の言明: X7・X8・X15 は、名指しの test が赤になる経路を code で確かめた。X8 は `Resume` の中で drain まで進み、直後の検査で赤になる。X7 は待ちを挟まない検査（始まったロードの一覧）で赤になり、この差分の影響を受けない。X9・X10・X11・X16・X17 の名指しの test とその補助には差分が無い。run は判定 C で行う。
- B の原記録との照合（`TestResults/s9-reference-flight-Bfix1`）: 4 つの run の件数・赤になった test・理由は §6 の表と一致し、compile error は 0。X8 と X15 の patch は、判定 W の物と hash が同じである。
- 実行した検査: `contract-audit` と `docs-audit` は違反 0。
- 未実行: Unity の test は流していない。B が同じ内容で patch なしと X8・X15 を流していて、code の読みで再現の要る疑いが出なかったためである。`tools/Harness/` の差分は 0 なので、offline test も流していない。
- 未確認事項: 修正した test の繰り返しでの安定（patch なしの run は B の 1 回だけ。次は判定 W の続きの限定 run で流れる）。
- 担当: B-2 の修正・判定 W とは別の新しいセッション（Claude Opus 5.6）。並行の独立レビューの所見は読んでいない。

### 判定 C

#### 判定 E（2026-12-27）

- **判定: NO-GO。** 原因は Harness の script の不具合で、駆動役・Framework・観測の口の失敗ではない。E1・E2 は成立、E3〜E6 は有効な run が無く未達。
- 対象: Hα = `041db3c0911db4ffbefe30a89d2b230c5846731b`（専用の checkout。run の前後とも、build の生成物を戻した後の差分は 0）。
- 分類（§2.3）: **記録の取得の失敗。** E-S1 は、Editor を起こす前に `reference-flight.ps1` の中で例外になって止まった。飛行は 1 秒も行われていない。
- 原因: `Unity.exe` が 1 つも無い時、`Get-UnityProcessSnapshot` の空の戻り値は `$null` になる。`Get-OtherUnityProcess` は `$null` を 1 件の process として読み、StrictMode の下で `ProcessId` が無いという例外を出す。§5.2 は他の Unity が動いていない事を求めるので、正しい条件で始めると必ず止まる。関数だけを取り出して、空の時に例外、自分の Editor だけの時に 0 件、他の Editor が在る時に 1 件になる事を再現した。既存の offline test は `@()` を直接渡しているので、この形を通らない。Player の run も同じ関数を使う。
- 規則に従い、code は直していない。E-S1 の後の E-S2・E-V は流していない。

| 条件 | 結果 | 根拠 |
|---|---|---|
| E1 | 成立 | 限定 run と X5 |
| E2 | 成立 | 限定 run と X2・X3・X4・X12 |
| E3 | 未達 | test（限定 run、X1・X6）は通った。有効な飛行が無い |
| E4 | 未達 | 有効な Verbose の飛行が無い |
| E5 | 未達 | 同上 |
| E6 | 未達 | test（限定 run、X13・X14・X18）は通った。有効な飛行が無い |

**判定必須の test の限定 run:** 69 件が全部成功。失敗・skip・強制停止・compile error は 0。

| 条件 | 完全名（class の中の全部の test） | 件数 |
|---|---|---|
| E1 | `OneStarMaker.Tests.SampleGame.ReferenceFlightWiringTests` | 11 |
| E1 | `SampleGame.Tests.Editor.OutGame.TitleStartReadinessTests` | 7 |
| E2・E3 | `OneStarMaker.Tests.Streaming.ReferenceFlightDriverTests` | 14 |
| E2・E3 | `OneStarMaker.Tests.Streaming.ReferenceFlightRouteTests` | 10 |
| E2・E3 | `SampleGame.Tests.Editor.OutGame.TitleAutoStartTests` | 7 |
| E6 | `OneStarMaker.Tests.Foundation.DebugSocketRealtimeStreamTests` | 15 |
| 起点 filter の残り | `OneStarMaker.Tests.Streaming.PlayerWorldReadySequenceTests`、`SampleGame.Tests.Streaming.FlyControllerTeleportTests`、`SampleGame.Tests.Editor.Build.PlayerBuildKindDefinesTests` | 3・1・1 |

**誤った実装の patch:** X1〜X6・X12〜X14・X18 の 10 件は、どれも §5 の表で名指しした test が赤になった（X1 は Route と Driver の両方）。compile error による赤は無い。どれも run の後に戻し、差分 0 を確かめた。

**照合 script と合成の場合:** K1〜K35（W の分を含む）は全部、凍結した期待と一致した。

**Player の build と content:**

- 1 回目の `BuildPlayable` は、`Universal Render Pipeline/Lit` の variant 1 つの compile が `out of memory during compilation` で失敗し、test も失敗した。PC の commit の残りが少なかったためで、code の原因ではない。
- そのまま build し直した 2 回目は、content の build cache から欠けた出力を再利用した（content の file が 1 回目と同じ bytes だった）。`BuildPipeline.CleanBuildCache()` の後の 3 回目は、`Library/ShaderCache` に残った失敗の記録から、同じ error を再現した。2・3 回目は、結果を使わないと決めた後に、起動した担当が Unity を止めた。
- 両方の cache を空にした 4 回目は shader error が 0 で、XML は成功。`step.json` は `failed` だが、test の後の Project Auditor の `CS8773` だけによる既知の形である（`CONTENT_DIRECTORY_BUILD_FACTS.md`）。XML の完成の後の終了 stall は、見張りが規則どおりに止めた（1・4 回目）。受領書の `extraScriptingDefines` は空、content は `spring-full` で、これを専用の cache へ install した。

**診断の飛行（証拠に数えない）:** 他にも止まる所が在るかを見るために、script の写しを repo の外に置き、`$null` を空の一覧に直す 1 行だけを足して、Verbose で 1 本流した。

- `spring-full` の Built Play は Editor で成立し、2 周を完走して exit 0 だった。`-CellCenters` の元になる対応表と、完了の後の `osm.scenes` も取れた。
- 照合 script では E3・E5・E6 と 9 問の全部が成り立つ形だった（セルの照合 88 件、欠番 0、retain の外の resident 0、同じ identity の寿命の重なり 0、完了の時に生きていたのは `Title` と `OutGameScene` だけ）。上の不具合の他に、E を止める物は見つかっていない。Summary の run と Player の run は試していない。
- 記録の `cell-centers.json` には 4 季節のセルが同じ格子で並ぶ。照合 script は最初これを想定しておらず、`contentSet` の季節のセルだけを使い、他の季節のセルに行が在れば「届かない」セルと同じく不成立にする形へ直した。凍結した期待は変えていない。直した後に合成の場合を通し直した。

**対照の本数（§2.4）:** 有効な 1 本目が無いので未判断。判定 E の続きで決める。

**次の run への注意:** 飛行の間の commit は 40.3 GB / 上限 40.8 GB まで上がった。余裕が無いと、build の shader の失敗や、飛行の間の長い frame の原因になりうる。始める前に commit の残りを確かめる。

**未実行:** E-S1 の有効な run、E-S2、E-V、E3〜E6 の照合、対照の判断。

#### 判定 E の続き（2026-12-27。Hα での取り直し）

- **判定: GO。** E1〜E6 の全部が成立した。
- 対象: Hα = `cb6cd53515477b38e550b25da115711df4e151f4`（専用の checkout。全部の run の前後で差分は 0）。
- 流した物: 限定 run 1 本、patch の run 10 本、飛行 3 本（E-S1・E-S2・E-V。どれも 1 回目で完走し、Editor と DebugStudio は exit 0、強制停止なし）。取り直した run は無い。

| 条件 | 結果 | 根拠 |
|---|---|---|
| E1 | 成立 | 限定 run と X5 |
| E2 | 成立 | 限定 run と X2・X3・X4・X12 |
| E3 | 成立 | 限定 run と X1・X6。3 本とも 2 周の区間の行が順に揃い、実位置の差は 0 m、セルの照合 88 件が成り立ち、「届かない」セルの行は 0 |
| E4 | 成立 | E-V で 9 問の全部に答えが出た（下の表） |
| E5 | 成立 | E-V の個体 216 が、完了の時に生きていた `Title` と `OutGameScene` を除いて全部閉じた。同じ identity の寿命の重なりは 0。3 本とも、静止の終わりの retain の外の resident は 0、InGame は周ごとに別の個体、Warning 以上の log は 0 行 |
| E6 | 成立 | 限定 run と X13・X14・X18。3 本とも、`producerSequence`（1,468・1,499・7,948 行）と `probeSequence`（495・511・495 行）の欠番 0、窓（93・95・90）は全部完全、送信待ちの溢れ 0、`Unknown` と欄の欠け 0 |

**判定必須の test の限定 run:** 69 件が全部成功（失敗・skip・強制停止・compile error は 0）。完全名と件数は、上の判定 E の表と同じである。

**誤った実装の patch:** 前の Hα（`041db3c0`）からの `D` は `tools/Harness/reference-flight.ps1` と `tools/Harness/tests/ReferenceFlight.Tests.ps1`。runner の側の入力が入るので、点検 3 により全部取り直した。同じ bytes がそのまま当たり、10 件とも名指しの test が赤になった。compile error による赤は無い。

| patch | 受け入れ条件 | 名指しの test（赤になった class） | run を取った head | 扱い | 理由 |
|---|---|---|---|---|---|
| X1 | E3 | `ReferenceFlightRouteTests`・`ReferenceFlightDriverTests` | `cb6cd535` | 取り直し | 点検 3 |
| X2・X3・X4・X12 | E2 | `ReferenceFlightDriverTests` | `cb6cd535` | 取り直し | 点検 3 |
| X5 | E1 | `ReferenceFlightWiringTests` | `cb6cd535` | 取り直し | 点検 3 |
| X6 | E3 | `TitleAutoStartTests` | `cb6cd535` | 取り直し | 点検 3 |
| X13・X14・X18 | E6 | `DebugSocketRealtimeStreamTests` | `cb6cd535` | 取り直し | 点検 3 |

**Player と content の再利用:** build-4 とその content を使う。`unity/` の差分は 0 で、差分の 2 file は `unity/` の code から参照されず、build の入力ではない。Player の全 300 file が、build の時に残した hash の一覧と一致した。3 本の飛行が読んだ content は、この build の revision と digest に一致した。

**照合 script:** 前の判定 E と同じ bytes を使い、使う前に合成の場合（K1〜K35）が全部、凍結した期待と一致する事を通し直した。

**9 問の答え（E-V。標本は 14 セル。値は 1 周目 / 2 周目の中央値。Editor の値で、基準値ではない）:**

| 問い | 答え |
|---|---|
| L1 | 受付から Stable まで 57.8 / 58.8 ms。最も長い phase は全部 `Loading` |
| L2 | 要求の結末は 200 件とも `Ready`。距離の政策が出した 86 件は全部 `Completed`、終わりの無い物は 0 |
| L3 | Title に戻った後の登録は 2、token は 4 で、2 周とも同じ（増えない）。完了の後の `osm.scenes` は `Title` と `OutGameScene` だけ |
| L4 | 33.334 ms 以上は、横断で毎秒 4.6 / 4.8 回、最速の区間で 5.3 / 5.4 回。最大の間隔は区間ごとに 60〜228 ms |
| L5 | 詳細の行 3,333 の欠番 0。Off の費用は測り直していない（S-9-4c を参照） |
| S1 | 標本は、需要になったのと同じ評価の中で発行され、枠を待った Tick は 0 |
| S2 | 需要から発行まで 0.6 / 0.6 ms、発行から Stable まで 57.9 / 58.9 ms |
| S3 | 最速の区間の backlog は最大 2、stale 0、取消 0（発行は 12 件ずつ） |
| S5 | 静止の終わりの retain の外の resident は 0 / 0 |

未提供の値は、S4 の実行時の値と、L4 の frame ごとの確保である。

**幅:** 切替の行は無く、native の重なりは 3 本とも 0。

**読む時の注意（合否には影響しない）:**

- E-S2 だけ、載ったセルが 4 個多い（30。他は 26）。増えた `Spring_Cell_3_1`・`3_4`・`4_1`・`4_4` は、経路からの最短の距離がちょうど 375 m（LoadRadius と同じ値）で、政策の評価がその瞬間に当たった時だけ需要になる。companion も 4 つ増えるので、ロードは 204 件でなく 212 件になる。期待の表にも「届かない」セルにも入らない。判定 P でも run の間でこの件数の揺れが出うる。
- Editor では、Title の休止を含むほぼ全部の窓に 50 ms 以上の frame が在る。飛行の負荷だけによる値ではないので、frame の値は判定 P の Player で読む。Editor の code 最適化は Debug だった。
- E-S1 と E-V の Editor の log には、終了の途中で Pipeline package の server が出した `ObjectDisposedException` が 1 行ずつ在る。完了の行の後で、app の log ではない。

**対照の本数（§2.4）:** 0 本。経路が速度 2 種と teleport を含み、E の答えを変えうる問いを追加で書けなかった。

- 実行した他の確認: offline test（`ReferenceFlight`・`S94aListeners`・`S94cFrameTelemetry`）は全部成功。`contract-audit` と `docs-audit` は違反 0。
- 未実行: 判定 P・W、全回帰ゲート。
- 担当: B・レビュー・前の判定 E とは別の新しいセッション（Claude Opus 5.6）。

#### 判定 P（2026-12-27）

- **判定: GO。** P1〜P5 の全部が成立した。**再分割の 4 には当たらない**ので、W は続ける。
- 対象: Hα = `cb6cd53515477b38e550b25da115711df4e151f4`（local tag で固定した。専用の checkout で、全部の run の前後の差分は 0）。
- 流した物: `reference-flight.ps1 -Group P` の 8 本（P-W、P-1〜P-6、P-V。どれも 1 回目で完走し、Player と DebugStudio は exit 0）。取り直した run は無い。run の前後に、他の Unity・build・Player は動いていなかった。
- Player: 判定 E の build-4 をそのまま使った。300 file の hash は、run の前も後も build の時の一覧と一致した（後は、Player が自分の folder に書いた log だけが増えた）。

| 条件 | 結果 | 根拠 |
|---|---|---|
| P1 | 成立 | 受領書の define は空、IL2CPP、stripping High、種類は `playable`。8 本とも、2 周の区間の行が順に揃い、実位置の差は 0 m、セルの照合 88 件が成り立ち、「届かない」セルの行は 0。`producerSequence`・`probeSequence` の欠番 0、窓（1 run に約 3,100〜3,400）は全部完全、溢れ 0、`Unknown` と欄の欠け 0 |
| P2 | 成立 | P-1〜P-6 で、commit・受領書・content の revision と digest・環境変数・窓・機種・設定の file が全部同じ。開始の行の Level は `Summary`、Verbose だけの行は 0。対応表・受領書・Player の content の revision も一致。P-W は集計に入れていない |
| P3 | 成立 | 下の基準値。全部の区間の値と揺れは、判定の記録に在る |
| P4 | 成立 | P-V で 9 問の全部に答えが出た（下の表）。E5 は、個体 216 が完了の時に生きていた `Title` と `OutGameScene` を除いて全部閉じ、同じ identity の寿命の重なり 0、静止の終わりの retain の外の resident 0、InGame は周ごとに別の個体、Warning 以上の log 0 行 |
| P5 | 成立 | `SceneLoad`・`SceneUnload`・`FrameIntervalCapture` を抜いた合成の 2 周を 6 本並べても、完走の判定と集計が成立し、memory の他の値は全部同じで、memory だけが欠測になった。script は Player の folder を引数で受け、build しない |

**再分割の 4:** 別の identity の gate の保持を待った行は、6 本とも 204 行のうち 46 行（計 276 行）。不明の行は 0。競合した待ちは中央値 1.69〜1.88 ms、最大 4.28〜5.26 ms、1 run（約 244 秒）の合計で 98〜106 ms だった。「owner に返す事」の 1 の材料として、W の値と一緒に渡す。

**幅:** 切替の行は無く、native の重なりは 8 本とも 0。

**基準値（今の SceneDirector、幅 1。6 本の中央値 [最小–最大] 奇数の run と偶数の run の中央値の差。単位は、書いていなければ ms。1 つの数だけの欄は 6 本とも同じ）:**

| 周 / 区間 | ロードの件数 | 所要の中央値 | 所要の p95 | 所要の最大 | native の中央値 | 待ちの最大 |
|---|---|---|---|---|---|---|
| 1 / 入場 | 5 | 2.78 [2.49–3.73] 0.68 | 14.48 [14.01–15.73] 0.02 | 14.48 [14.01–15.73] 0.02 | 2.74 [2.46–3.58] 0.67 | 4.444 [3.942–4.691] 0.495 |
| 1 / `fill` | 11 | 1.34 [1.26–1.56] 0.06 | 5.41 [4.98–5.67] 0.27 | 5.41 [4.98–5.67] 0.27 | 1.12 [1.05–1.20] 0.07 | 4.332 [3.824–4.472] 0.098 |
| 1 / `approach` | 4 | 1.17 [1.06–1.44] 0.09 | 1.51 [1.25–2.48] 0.01 | 1.51 [1.25–2.48] 0.01 | 1.13 [1.03–1.32] 0.09 | 0.004 [0.004–0.007] 0.000 |
| 1 / `cross` | 32 | 1.54 [1.50–1.79] 0.17 | 4.35 [3.91–4.58] 0.46 | 4.97 [4.33–5.76] 0.63 | 1.28 [1.15–1.33] 0.02 | 3.564 [3.293–4.184] 0.146 |
| 1 / `boost` | 28 | 1.59 [1.45–1.68] 0.09 | 3.59 [3.20–4.13] 0.32 | 4.48 [3.59–5.28] 0.54 | 1.28 [1.21–1.41] 0.12 | 3.323 [2.657–4.074] 0.422 |
| 1 / `teleport` | 8 | 1.20 [1.08–1.29] 0.09 | 3.53 [2.98–4.58] 0.73 | 3.53 [2.98–4.58] 0.73 | 1.08 [1.02–1.19] 0.13 | 1.702 [1.589–1.930] 0.181 |
| 1 / `still` | 12 | 1.25 [1.16–1.38] 0.02 | 3.65 [2.32–5.02] 0.57 | 3.65 [2.32–5.02] 0.57 | 1.12 [1.06–1.23] 0.04 | 1.762 [1.428–3.365] 0.231 |
| 1 / `leave` | 2 | 1.31 [1.14–1.99] 0.23 | 1.33 [1.21–2.75] 0.27 | 1.33 [1.21–2.75] 0.27 | 1.28 [1.11–1.96] 0.23 | 0.003 [0.002–0.004] 0.001 |
| 2 / 入場 | 5 | 2.71 [2.10–3.10] 0.23 | 11.02 [10.58–11.32] 0.22 | 11.02 [10.58–11.32] 0.22 | 2.52 [2.07–2.80] 0.12 | 2.984 [2.472–3.429] 0.341 |
| 2 / `fill` | 11 | 1.37 [1.25–1.75] 0.14 | 4.37 [3.86–6.23] 0.64 | 4.37 [3.86–6.23] 0.64 | 1.16 [1.04–1.27] 0.12 | 3.513 [2.994–5.260] 0.579 |
| 2 / `approach` | 4 | 1.15 [1.03–1.27] 0.12 | 1.35 [1.21–3.92] 0.17 | 1.35 [1.21–3.92] 0.17 | 1.12 [1.00–1.24] 0.13 | 0.004 [0.003–0.005] 0.000 |
| 2 / `cross` | 32 | 1.48 [1.40–1.65] 0.12 | 3.91 [3.68–4.30] 0.22 | 4.90 [4.44–6.23] 0.10 | 1.27 [1.21–1.34] 0.01 | 3.619 [3.130–4.086] 0.251 |
| 2 / `boost` | 28 | 1.50 [1.33–1.52] 0.00 | 3.61 [2.99–4.65] 0.56 | 4.44 [3.39–4.88] 0.41 | 1.22 [1.17–1.29] 0.01 | 2.978 [2.194–3.691] 0.445 |
| 2 / `teleport` | 8 | 1.15 [1.04–1.38] 0.02 | 3.16 [2.84–3.69] 0.38 | 3.16 [2.84–3.69] 0.38 | 1.10 [0.99–1.21] 0.08 | 1.585 [1.556–1.825] 0.197 |
| 2 / `still` | 12 | 1.26 [1.20–1.41] 0.07 | 3.45 [2.82–4.43] 0.54 | 3.45 [2.82–4.43] 0.54 | 1.08 [1.03–1.22] 0.06 | 2.301 [1.647–2.841] 0.832 |
| 2 / `leave` | 2 | 1.56 [1.24–1.88] 0.10 | 1.74 [1.31–2.48] 0.14 | 1.74 [1.31–2.48] 0.14 | 1.53 [1.21–1.85] 0.10 | 0.003 [0.002–0.003] 0.000 |

| 周 / 区間 | gate の件数 | gate の中央値 | gate の最大 | 閉じていた Update | 最大の frame 間隔 | native memory の最大（MiB） |
|---|---|---|---|---|---|---|
| 1 / 入場 | 1 | 44.03 [42.93–46.05] 1.36 | 44.03 [42.93–46.05] 1.36 | 20.5 [20.0–22.0] 2.0 | 1.73 [1.59–4.15] 0.08 | 485 [470–495] 6 |
| 1 / `fill` | 4 | 1.32 [0.86–2.86] 0.43 | 5.19 [4.31–7.26] 0.93 | 4.0 | 6.57 [5.55–7.35] 0.79 | 485 [470–495] 6 |
| 1 / `approach` | 4 | 0.21 [0.19–0.25] 0.01 | 0.33 [0.24–1.39] 0.16 | 0.0 | 2.78 [2.35–4.65] 0.62 | 440 [425–464] 12 |
| 1 / `cross` | 14 | 1.87 [1.78–2.08] 0.10 | 12.16 [11.01–14.90] 2.03 | 20.0 [19.0–21.0] 0.0 | 4.15 [3.69–22.02] 0.09 | 442 [437–465] 8 |
| 1 / `boost` | 12 | 1.86 [1.76–2.10] 0.00 | 11.13 [10.82–12.84] 0.52 | 19.0 [18.0–19.0] 0.0 | 3.95 [3.07–6.30] 0.32 | 421 [408–450] 1 |
| 1 / `teleport` | 4 | 1.81 [1.58–2.43] 0.17 | 4.62 [3.38–5.36] 1.50 | 5.0 | 3.27 [2.54–4.59] 0.72 | 418 [403–432] 4 |
| 1 / `still` | 6 | 1.80 [1.61–2.55] 0.06 | 3.56 [3.17–4.01] 0.60 | 7.0 | 3.46 [3.42–3.73] 0.10 | 418 [402–432] 4 |
| 1 / `leave` | 1 | 250.24 [248.61–250.50] 0.19 | 250.24 [248.61–250.50] 0.19 | 530.0 [494.0–539.0] 2.0 | 2.93 [2.65–4.22] 0.94 | 418 [402–428] 4 |
| 2 / 入場 | 1 | 31.32 [29.86–34.48] 1.96 | 31.32 [29.86–34.48] 1.96 | 23.5 [22.0–28.0] 4.0 | 1.76 [1.66–3.70] 0.47 | 428 [406–440] 6 |
| 2 / `fill` | 3 [3–4] 1 | 0.31 [0.17–1.13] 0.76 | 9.10 [6.70–16.06] 0.19 | 5.0 [4.0–5.0] 1.0 | 3.49 [3.27–9.93] 1.78 | 428 [406–440] 6 |
| 2 / `approach` | 4 | 0.21 [0.17–0.24] 0.01 | 0.29 [0.24–1.23] 0.10 | 0.0 | 3.62 [3.10–4.27] 0.25 | 418 [400–431] 15 |
| 2 / `cross` | 14 | 1.86 [1.81–2.07] 0.04 | 11.96 [10.67–12.55] 0.33 | 20.5 [20.0–22.0] 1.0 | 4.16 [3.40–4.61] 0.88 | 424 [410–432] 11 |
| 2 / `boost` | 12 | 1.85 [1.78–2.10] 0.10 | 12.03 [10.42–12.40] 0.32 | 19.0 | 3.42 [3.02–3.94] 0.10 | 422 [406–433] 17 |
| 2 / `teleport` | 4 | 2.31 [1.52–2.48] 0.53 | 3.72 [3.27–4.83] 0.73 | 5.0 | 3.47 [3.07–3.93] 0.03 | 420 [397–429] 25 |
| 2 / `still` | 6 | 1.76 [1.57–2.32] 0.04 | 3.13 [3.02–4.35] 0.07 | 7.0 | 2.86 [2.65–34.13] 0.19 | 420 [397–429] 25 |
| 2 / `leave` | 1 | 250.74 [250.13–251.32] 1.05 | 250.74 [250.13–251.32] 1.05 | 508.0 [484.0–526.0] 6.0 | 2.78 [2.62–3.76] 0.10 | 420 [397–429] 25 |

- 1 run の全体: ロード 204 件、所要の中央値 1.43 [1.39–1.50] 0.02、p95 4.29 [4.10–4.41] 0.07、最大 14.48 [14.01–15.73] 0.02。native の中央値 1.22 [1.20–1.25] 0.02。待ちの中央値は 0.003 で、p95 は 2.90 [2.81–3.15] 0.14。
- ロード中に外された個体: 6 本とも 0。この飛行では得なし。
- frame: 1 秒に約 1,650〜1,690 frame（上限なし）。16.667 ms 以上は 6 本を合わせて 2 回（P-3 の 2 周目の `still` で 34.1 ms、P-5 の 1 周目の `cross` で 22.0 ms）、33.334 ms 以上はそのうちの 1 回、50 ms 以上の窓は 0。同じ区間の他の 5 本には出ていないので、区間の負荷の値とは読まない。窓は、開始から完了までの 243.9 秒のほぼ全部を覆った。
- memory（`SceneLoad`・`SceneUnload` の行から。**候補では出ない**）: native の最大 485 [470–495] 6 MiB、managed の最大 8.1 [8.0–8.3] 0.1 MiB。周の終わりの native は 413 [396–425] 7 / 417 [395–427] 22 MiB、managed は 7.1 [6.9–7.4] 0.2 / 7.7 [7.5–7.9] 0.2 MiB。
- `AssetRetention` の保持: Title に戻った後の登録は 1、token は 4 で、6 本とも 2 周で増えない。

**読む時の注意:**

- `leave`（枝の撤去）の gate は、2 周とも約 250 ms 閉じ続け、その間に約 500 回の Update が回った。6 本の差は 3 ms 以内である。理由は調べていない（SS-R1 の入力。「距離セルが出入りし続ける間」の値は `cross`・`boost` の行で、中央値は約 1.9 ms、最大は 15 ms 以下）。
- 入場の gate は、2 周とも入場で閉じ、`fill` に入ってから開いた（跨いだ数は 1 ずつ。他の区間は 0）。`入場` と `leave` は窓が 3〜5 個しか入らないので、frame の値はその 0.2〜0.3 秒の物である。
- ロードの件数は 8 本とも 204 で、判定 E の E-S2 で見た境目のセル（距離がちょうど 375 m）は出なかった。
- 値は、この PC・この content・この build の物である。候補と比べる時は、同じ日に交互に取り直す（§2.4）。

**9 問の答え（P-V。標本は 14 セル。値は 1 周目 / 2 周目の中央値。費用の集計には入れない）:**

| 問い | 答え |
|---|---|
| L1 | 受付から Stable まで 5.4 / 4.9 ms。最も長い phase は全部 `Loading` |
| L2 | 要求の結末は 200 件とも `Ready`。距離の政策が出した 86 件は全部 `Completed`、終わりの無い物は 0 |
| L3 | Title に戻った後の登録は 1、token は 4 で、2 周とも同じ。管理集合は未提供（Player に `osm.scenes` が無い） |
| L4 | 16.667 ms 以上は、2 周目の `cross` に最大 22.7 ms の窓が在る他は無い。区間ごとの最大の間隔は 6〜23 ms |
| L5 | 詳細の行 3,422 の欠番 0。Off の費用は測り直していない（S-9-4c を参照） |
| S1 | 標本は、需要になったのと同じ評価の中で発行され、枠を待った Tick は 0 |
| S2 | 需要から発行まで 0.22 / 0.21 ms、発行から Stable まで 5.5 / 4.9 ms |
| S3 | 最速の区間の backlog は最大 2、stale 0、取消 0（発行は 12 件ずつ） |
| S5 | 静止の終わりの retain の外の resident は 0 / 0 |

未提供の値は、管理集合、S4 の実行時の値、L4 の frame ごとの確保、GPU の時間である。

**VFX の画面（§2.4。合否にしない）:** P-V の spawn の休止で撮った画面に、`Spring_AtmosphereVFX` を置いた位置から出る粒子が見えた。1 周目と、再入場した後の 2 周目の `fill`・`still` の 4 枚を残した。§16.7 の「Player での Season / Cell VFX の描画の確認」のうち、Season の分の証拠になる。Cell の VFX（`Spring_VFX_4_2`）は経路から見ていない。

**照合 script:** `flight.py` と凍結の合成の場合（K1〜K35）は判定 E と同じ bytes で、使う前に全部一致した。足した物は、組の条件（P2）・区間の値と揺れ（P3）の script と、その合成の場合 23 件、9 問の script で L3 の管理集合を「未提供」と渡せる 1 行である。`SceneLoad`・`SceneUnload` の行には単調時計の欄が無かったので、区間への割り当てを番号の順に変え、合成の行も同じ形にして通し直した。主な値は、これらの script を使わない別の読み方でも原記録から出し、不一致は 0 だった。

- 画面を撮る見張りは、P-V の前に P-W でも動かして撮り方を確かめた（P-W は集計に入れない）。費用の 6 本では動かしていない。
- 未実行: 判定 W、証拠の監査、全回帰ゲート。
- 担当: B・レビュー・判定 E とは別の新しいセッション（Claude Opus 5.6）。

#### 判定 W（2026-12-27）

- **判定: NO-GO。** W1・W2・W4・W5 は成立した。W3 は、X8（close が permit を 1 つだけ取る）で名指しの test が赤にならず、未達。製品の code の誤りではなく、test の検出力の不足である。
- 対象: Hβ = `e44fb1398ff4188b87ea44e7a4fadc2d1bedb764`（専用の checkout。飛行の前後の差分は全部 0。patch と build の後は、戻してから差分 0 を確かめた）。
- 規則に従い、code は直していない。**再分割の 2 には当たらない**（幅 2 の飛行の失敗は無く、X8 の原因は Unity でも `ContentDirectorySession` でもない）。直せば、再分割の 3 の往復の 1 回目になる。

| 条件 | 結果 | 根拠 |
|---|---|---|
| W1 | 成立 | X10。`Playable`（build-4）の受領書の define は空、測定用の build は `OSM_SCENE_LOAD_WIDTH_MEASUREMENT` の 1 つだけ。Hα からの差分の全 file が §4 の一覧に在り、runtime の 4 つの `.cs` は guard の外の本文が Hα と同じ（新しい file は全体が guard の中） |
| W2 | 成立 | 限定 run と X7・X9・X11・X16・X17 |
| W3 | **未達** | 限定 run と X15 は通った。X8 は 33 件とも成功で、赤にならない |
| W4 | 成立 | 13 本とも、実効値の行が 1 つ在り計画の幅と同じ。幅 2 の 7 本は、違う identity の native の重なりが 44〜51 組、同じ identity は 0。幅 1 の 6 本は 0。E3・E6 は 13 本、E5 は WE-V・WP-V で成立 |
| W5 | 成立 | 暖機の後の 4 組が同じ build で揃い、組・順番・幅の記録、Level、build と content の一致が成り立つ。値は下の表 |

**X8 が赤にならない理由:** `CloseDuringTwoLoads_WaitsForBoth_UnloadsBoth_AndRejectsLaterLoads` は、A の終端の後に `UniTask.Yield()` を 30 回回してから、drain が 0 である事を見る。30 回は、誤った close の継続が drain へ進むより先に終わる。診断で 30 を 600 に変えると、X8 で drain が 1 になり、期待どおり赤になった（1 run。証拠に数えない）。patch は compile されて当たっていた。発見 C の「赤になる」という読みは、この時間の関係を見ていなかった。

**B への差し戻し（直すのは test だけ）:**

- 上の待ちを、回数でなく、close が 1 つ目の permit を受け取って先へ進める状態になった事を確実に見る形にする。`Task.Delay`・`Thread.Sleep` は使えない。回数を増やすだけでは、別の PC で同じ事が起きる。
- 渡す前に、X8 で赤、patch なしで成功になる事を B が確かめる。同じ形の待ちが他の test に残っていないかも見る。
- 直した後: 限定 run と、`ContentSceneLoadWidthTests` を名指しする X7・X8・X15 を取り直す。X9・X10・X11・X16・X17 は、名指しの test とその補助に差分が無ければ、点検のうえ再利用できる。差分が test だけなら Player に入らないので、build と 13 本の飛行、W1・W4・W5 の結果は再利用できる。

**判定必須の test の限定 run:** 152 件が全部成功（失敗・skip・強制停止・compile error は 0）。

| 条件 | 完全名（class の中の全部の test） | 件数 |
|---|---|---|
| W2・W3 | `OneStarMaker.Tests.AssetManagement.ContentSceneLoadWidthTests`、`OneStarMaker.Tests.AssetManagement.MeasuredSceneLoadGateTests` | 19・10 |
| W3（今の契約） | `OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests` | 51 |
| W1 | `SampleGame.Tests.Editor.Build.PlayerBuildKindDefinesTests` | 4 |
| E・P の分 | 判定 E の表の、`PlayerBuildKindDefinesTests` を除く 8 class（件数も同じ） | 68 |

**誤った実装の patch と、E・P の再利用:** compile error による赤と強制停止は無い。`D`（Hα から Hβ）は 13 file で、表の「再利用」の patch が触る file・名指しの test・その入力を含まず、asmdef と runner の変更も無い。`AbstractApplicationInitializer` などの runtime の変更は guard の中だけなので、再利用する test の経路に入らない。

| patch | 受け入れ条件 | 名指しの test（赤になった class） | run を取った head | 扱い |
|---|---|---|---|---|
| X7 | W2 | `MeasuredSceneLoadGateTests`・`ContentSceneLoadWidthTests` | `e44fb139` | 新規 |
| X8 | W3 | `ContentSceneLoadWidthTests`（**赤にならない**） | `e44fb139` | 新規 |
| X9・X11・X16・X17 | W2 | `MeasuredSceneLoadGateTests` | `e44fb139` | 新規 |
| X10 | W1 | `PlayerBuildKindDefinesTests` | `e44fb139` | 新規 |
| X15 | W3 | `MeasuredSceneLoadGateTests`・`ContentSceneLoadWidthTests` | `e44fb139` | 新規 |
| X1・X6 | E3 | 判定 E の続きの表と同じ | `cb6cd535` | 再利用 |
| X2・X3・X4・X12 | E2 | 同上 | `cb6cd535` | 再利用 |
| X5 | E1 | 同上 | `cb6cd535` | 再利用 |
| X13・X14・X18 | E6 | 同上 | `cb6cd535` | 再利用 |

E・P の飛行と build-4 は、W1 の差分が一覧に収まり、guard の外の本文と `Playable` の options が同じなので、Hα の証拠のまま再利用する。

**測定用の build:** XML は成功。`step.json` の `failed` は `CS8773` だけによる既知の形で、終了 stall は見張りが規則どおりに止めた。shader error は 0。build-4 と違うのは、受領書では define と build ごとの識別だけ、content では 253 file のうち revision が入る 3 file だけである。revision は build ごとに変わるので、`-CellCenters` は判定 E の物でなく WE-1 の対応表を使い、WE・WP の revision を揃えた。Player の 300 file の hash は、13 本の後も build の時と一致した。

**照合 script を run の後に 1 か所直した:**

- WE-2 は、直す前の script では E3 不成立だった（1 周目の `still` の 2 セルが「`Stable` にならない」）。記録には、2 セルとも `still` の行の 0.049 秒後に `Stable` の行が在る。
- §5.4 の「最後に 550 を超えて離れていた時刻」を、区間の行＋表の秒数で作っていた。`teleport` の実測は 9.950 秒で表の 10 秒より短く、その時刻が、実際に移動した後の `still` の行を 0.05 秒過ぎていた。次の区間の行を上限にした。凍結した定義は変えていない。
- 直した後: K1〜K35 と足した合成の場合は全部一致。実測が短い時の合成 4 件（移動の後の行は数え、移動の前の行は数えない）も一致。E・P・W の先に取れていた 14 本に前後の script を当て、答えと値が変わったのは WE-2 だけだった。WE-2 は取り直さず、最初の記録を使った。
- 主な値は、この script を使わない別の読み方でも原記録から出し、不一致は 0 だった。

**W5 の値（WP-1〜WP-8。幅ごとに 4 本の中央値 [最小–最大]。差は、組ごとの「幅 2 − 幅 1」の中央値。単位は ms）:** 「差」と書くのは、4 組の符号が全部同じで、差の大きさが各幅の 4 本の範囲の大きい方を超える時だけとし、run の前に決めた。

| 値（1 run の全体） | 幅 1 | 幅 2 | 差 | 読み |
|---|---|---|---|---|
| `ContentSceneLoad` の中央値 | 1.478 [1.461–1.488] | 1.418 [1.399–1.438] | −0.057 | 差 |
| 同 p95 | 4.03 [3.97–4.33] | 3.43 [3.21–3.56] | −0.59 | 差 |
| 同 最大 | 13.66 [12.63–14.68] | 9.89 [9.61–10.32] | −4.00 | 差 |
| 同 合計（204 件。WP-6 は 208 件） | 413.7 [408.7–417.0] | 358.5 [354.8–363.5] | −54.5 | 差 |
| そのうち待ちの合計 | 101.7 [97.9–102.9] | 6.5 [5.4–7.7] | −94.3 | 差 |
| そのうち native の中央値 | 1.224 [1.218–1.230] | 1.379 [1.363–1.418] | +0.155 | 差（幅 2 が遅い） |
| `SceneLoadPeriod`（`Stable`）の中央値 | 1.739 [1.676–1.786] | 1.611 [1.599–1.618] | −0.133 | 差 |
| 同 p95 | 6.93 [6.28–7.35] | 5.07 [4.81–5.39] | −1.78 | 差 |
| 同 最大（`leave` の区間） | 252.6 [252.1–253.9] | 252.6 [252.0–253.4] | +0.26 | 差は言えない |
| native の memory の最大（MiB） | 471 [468–477] | 480 [470–480] | +5.5 | 差は言えない |

- 区間ごとでは、入場のロードの最大が 13.7 → 9.9（1 周目）、10.5 → 8.1（2 周目）、2 周目の `cross` の p95 が 4.1 → 2.9 で「差」。`cross`・`boost` のロードの中央値は、2 周目の `boost`（1.58 → 1.48）だけが「差」で、他は言えない。
- gate が閉じていた Update の回数は、`cross`・`boost` で 18〜21 → 13〜14 に減った（差）。gate の最大は、入場（42.6 → 36.8、28.7 → 24.3）だけが「差」である。
- frame: 最大の間隔は、どの区間も差は言えない。16.667 ms 以上は 8 本を合わせて 1 回だけで、WP-7（幅 2）の 2 周目の `cross` の 55.6 ms である。他の幅 2 の 3 本には無い。1 回なので、幅のせいとも偶然とも言えない。
- 待ちは約 94 ms 減るが、native が 1 件ずつ遅くなるので、所要の合計の減りは約 55 ms（約 13%）に留まる。1 run は約 244 秒である。「owner に返す事」の 1 の材料として渡す。

**段 2 の幅 1 とのずれ（新しい gate の費用の目安。build も違うので断定しない）:** 比べた 626 の値のうち、範囲が重ならないのは 26。待ちの中央値が 0.003 → 0.005 ms になった物が多く、gate を通る費用の目安は 1 件に約 0.002 ms である。他は、2 周目の `boost` のロードの中央値（1.50 → 1.58 ms）、2 周目の入場の gate（31.3 → 28.7 ms。逆向き）、窓の数、周の所要の数 ms の差である。多くの値を同時に比べているので、単独では意味づけない。

**読む時の注意:**

- WE-1・WE-V・WP-6 は、判定 E で見た境目のセル（距離がちょうど 375 m）が載り、件数が 4〜12 多い。
- 飛行の間、他の Unity・build・Player は動いていなかった。commit の残りの最小は 20.5 GB。
- 実行した他の確認: `contract-audit` は違反 0。`tools/Harness/` の差分は 0 なので、offline test は流していない。
- 未実行: X8 の修正と判定 W の続き、証拠の監査、全回帰ゲート。
- 担当: B・レビュー・判定 E・P とは別の新しいセッション（Claude Opus 5.6）。

#### 判定 W の続き（2026-12-27。修正の後の Hβ）

- **判定: GO。** W1〜W5 の全部が成立した。E・P の GO と合わせて、§2.5 の 3 つの問いは全部 GO である。
- 対象: Hβ = `d2c6aaf004832958550b11aa2751217144689c76`（専用の checkout。run の前後とも差分は 0）。前の Hβ（`e44fb139`）からの `D` は `ContentSceneLoadWidthTests.cs` の 1 file だけで、製品の code の差分は 0。
- 流した物: 限定 run 1 本と、X7・X8・X15 の patch の run。どれも 1 回目で自然終了し、強制停止と compile error は 0。再分割の 3 の往復は 1 回のままである。

| 条件 | 結果 | 根拠 |
|---|---|---|
| W1 | 成立 | X10（再利用）。新しい head で照合し直した: Hα からの差分の 13 file は全部 §4 の一覧に在り、runtime の 4 つの `.cs` は guard の外の本文が Hα と同じ。`tools/`・ProjectSettings・Packages の差分は 0。受領書の define は前の判定 W のとおり |
| W2 | 成立 | 限定 run と X7（取り直し）、X9・X11・X16・X17（再利用） |
| W3 | 成立 | 限定 run と X8・X15（取り直し）。X8 で、名指しの test が期待どおり赤になった |
| W4 | 成立 | 前の判定 W の飛行 13 本を再利用 |
| W5 | 成立 | 同上。値は前の判定 W の表のとおり |

**判定必須の test の限定 run:** 152 件が全部成功（失敗・skip は 0）。完全名の集合は前の判定 W の限定 run と 1 件も違わないので、class ごとの件数は前の表と同じである。

**取り直した patch（前の判定 W と同じ bytes がそのまま当たった。どれも 33 件の run）:**

| patch | 赤になった test と理由 |
|---|---|
| X7 | Width の 1 件（同じ identity が 2 回 native へ渡る）と、Gate の 3 件（2 つ目・3 つ目が待たずに進む） |
| X8 | `CloseDuringTwoLoads_WaitsForBoth_UnloadsBoth_AndRejectsLaterLoads`（B がロード中のまま drain が 1）と、close が先の `AdoptionAndCloseDuringTwoLoads_BothEnd`（先に待った側が進んだ） |
| X15 | 預かりと close の 2 件、預かり 2 本、Gate の 1 件（どれも「待ちが終わらない」） |

**誤った実装の patch の再利用（前の判定 W の表を、この表で置き換える）:** 元の head から新しい head までの累積の `D` で、patch ごとに点検した。E・P の patch の `D` は 13 file、W の patch の `D` は 1 file である。

| patch | 受け入れ条件 | 名指しの test（赤になった class） | run を取った head | 扱い | 理由 |
|---|---|---|---|---|---|
| X7 | W2 | `MeasuredSceneLoadGateTests`・`ContentSceneLoadWidthTests` | `d2c6aaf0` | 取り直し | 点検 2（名指しの test の file に差分） |
| X8 | W3 | `ContentSceneLoadWidthTests` | `d2c6aaf0` | 取り直し | 点検 2 と 4（指摘の違反根拠が W3） |
| X15 | W3 | `MeasuredSceneLoadGateTests`・`ContentSceneLoadWidthTests` | `d2c6aaf0` | 取り直し | 点検 2 と 4 |
| X9・X11・X16・X17 | W2 | `MeasuredSceneLoadGateTests` | `e44fb139` | 再利用 | 点検 1〜4 を満たす。`D` は test の側だけで、変わった file を Gate の test は使わない |
| X10 | W1 | `PlayerBuildKindDefinesTests` | `e44fb139` | 再利用 | 同上 |
| X1・X6 | E3 | 判定 E の続きの表と同じ | `cb6cd535` | 再利用 | 点検 1〜4 を満たす。`D` の製品の file は guard の中と build の種類だけで、誤りから assert までの経路に入らない |
| X2・X3・X4・X12 | E2 | 同上 | `cb6cd535` | 再利用 | 同上 |
| X5 | E1 | 同上 | `cb6cd535` | 再利用 | 同上 |
| X13・X14・X18 | E6 | 同上 | `cb6cd535` | 再利用 | 同上 |

**build と飛行の再利用:** `D` は Editor だけの test の assembly の file なので、Player の build の入力にも、Editor と Player の飛行の経路にも届かない。測定用の Player の 300 file は、build の時に残した hash の一覧と今も一致した。E・P の飛行と build-4 を再利用する理由は、前の判定 W と同じである（Hα からの差分の製品の側は変わっていない）。

- 証拠: 生の証拠と記録に分けて固定し（local）、取得して中の全 file の hash を確かめた。
- 実行した他の確認: `contract-audit` と `docs-audit` は違反 0。`tools/Harness/` の差分は 0 なので、offline test は流していない。
- 未実行: 証拠の監査、全回帰ゲート。
- 担当: B・レビュー・前の判定 W とは別の新しいセッション（Claude Opus 5.6）。

### 全回帰ゲート

**通過（`ac2917db899afc6a83c826b6b147bc3b2b16149b`）。** 適用除外なし。2026-12-27、Windows、Unity 6000.6.9f1。

- 流した head: implementation head（`d2c6aaf004832958550b11aa2751217144689c76`）との差分は、この HANDOFF の 1 file だけ。専用の checkout で流し、run の前後とも HEAD は同じで差分は 0。起動の前に他の Unity は動いていなかった。
- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -WithGraphics -OutputRoot <出力先>`（空 filter、EditMode、描画あり）。1 回だけ流した。
- step: `status=passed`、`exitCode=0`、`failure` の行は 0、compile error は 0。
- 終了: 自然終了（Unity の終了コード 0。見張りは何も止めていない）。
- XML: total 6,261、passed 6,193、failed 0、inconclusive 0、skipped 68（全部 `Explicit`）、root の result は `Passed`。
- 受容した失敗: なし。
- 所要: 43 分 13 秒（順番待ちは 1 秒未満）。
- 証拠: XML・log・`step.json`・見張りの summary を固定し（local）、取得して全 9 file の hash が原 file と一致した。
- 担当: 実装・レビュー・判定・監査とは別の新しいセッション（Claude Opus 5.6）。

## 8. Phase C'

- 状態（工程ごと）: 独立レビュー（B-1 とその修正）完了、独立レビュー（B-2 とその修正）完了、証拠の監査 完了（阻害 0 件）。

### 独立レビュー（B-1）

- 担当・モデル: AI。OpenAI の Codex（`gpt-5.6-luna`）の新しいセッション。A・B・発見 C とは別の系列。所見は進行役が最後のメッセージから要約した。
- 入力: 凍結した計画と B の結果（`1331ab31` の HANDOFF。発見 C の記録より前）、`da0104c6` から Hα までの code の完全 diff、同じ head の worktree。発見 C と外部実装レビューの所見は渡していない。
- 1 巡目（全体）: 阻害とされた物が 2 件、後続の入力が 4 件。2 巡目（決定記録の確認）: 阻害は 0 件で収束した。code は変えていない。
- 阻害とされた 2 件と決定:
  - 撤去の時に入力を返さない（E2・N2）: 不採用。撤去が始まった rig に触れないのが凍結した条件である。
  - 入場の待ちの後に撤去が始まると、rig を渡し直しうる（E2・N2）: 不採用。`AttachExternalCancellation` は、取消が先なら取消の例外になり、完了が先なら同じ stack で占有まで進む。間に撤去が挟まる順序は無い。
- 後続の入力:
  - 退出の処理（`StopWorldOperations`・`SceneFlow`）が例外を投げると、飛行の失敗の行が出ない。完了の行が無いので E3 は不成立になり、誤って成立にはならない。原因は App の log で読む。
  - DebugStudio が固まると、script は強制終了せず、次の run が port の検査で止まる。
  - 対応表と Player の content の revision の一致は、照合の側で確かめる（発見 C と同じ指摘）。
- 決定した「変更しない」: `EnqueueRealtimeLogFrame` へ渡した後の buffer の返却は service の側が持つ。送れない経路は全部返す事を code で確かめた。
- 残存リスク・見られなかった範囲: Unity・test・build・実機は動かしていない。DebugStudio の終了の挙動と、IL2CPP での Scene の撤去は読みだけである。
- 発見 C との突合: 矛盾は無い。

### 独立レビュー（B-1 の修正。差分だけ）

- 担当・モデル: AI。OpenAI の Codex（`gpt-5.6-luna`）の新しいセッション。所見は進行役が最後のメッセージから要約した。
- 入力: `041db3c0911db4ffbefe30a89d2b230c5846731b` から `cb6cd53515477b38e550b25da115711df4e151f4` までの、`docs/` を除く差分、修正の理由の 1 文、同じ head の worktree。発見 C の所見は渡していない。
- 結果: 阻害の指摘なし、後続の入力なし。`Unity.exe` が 0 件・自分の Editor と worker・他人の Editor・path を読めない process の各場合、2 つの呼び出し、足した test の経路、同じ形の残りが無い事を code で確かめた。
- 見られなかった範囲: test・build・Unity と、実機の process の一覧。
- 発見 C との突合: 矛盾は無い。Hα は `cb6cd53515477b38e550b25da115711df4e151f4` で確定した。

### 独立レビュー（B-2 の差分）

- 担当・モデル: AI。OpenAI の Codex（`gpt-5.6-luna`）の新しいセッション。所見は進行役が最後のメッセージから要約した。
- 入力: 凍結した計画と B の結果（§0〜§6。§7・§8 は除いた）、Hα から `e44fb1398ff4188b87ea44e7a4fadc2d1bedb764` までの、`docs/` を除く完全 diff、同じ head の worktree。発見 C と外部実装レビューの所見は渡していない。
- 1 巡目（全体）: 阻害とされた物が 1 件。2 巡目（決定記録の確認）: 決定に同意し、阻害は 0 件で収束した。code は変えていない。
- 阻害とされた 1 件と決定: 接続の成立を見た直後、実効値の行を書く前に切断されると、行が捨てられて再送されない（W4・N3）: 不採用。順序は在り得るが、§5.3 は行の無い W の run を W4・W5 不成立とし、K29 が照合でそれを確かめている。誤った合格にも、別の幅の値にもならない。
- 後続の入力（判定 W の担当へ）: 実効値の行が無い run は、W4 不成立として扱い、記録の取得の失敗として取り直す。
- 確かめた範囲: permit の取得と返却（取消・例外・部分取得）、close・預かり・load の重なり、同じ identity の直列化、製品の経路と build の options、X7〜X11・X15〜X17 が赤になる経路。違反は見つかっていない。
- 見られなかった範囲: Unity・test・build・実機。
- 発見 C との突合: 矛盾は無い。Hβ を `e44fb1398ff4188b87ea44e7a4fadc2d1bedb764` で固定した。

### 独立レビュー（B-2 の修正。差分だけ）

- 担当・モデル: AI。OpenAI の Codex（`gpt-5.6-luna`）の新しいセッション。所見は進行役が最後のメッセージから要約した。
- 入力: `e44fb1398ff4188b87ea44e7a4fadc2d1bedb764` から `d2c6aaf004832958550b11aa2751217144689c76` までの、`docs/` を除く差分、修正の理由、W3・X7・X8・X15 の文、同じ head の worktree。発見 C の所見は渡していない。
- 1 巡目: 阻害とされた物が 1 件。2 巡目（決定記録の確認）: 決定に同意し、阻害は 0 件で収束した。code は変えていない。
- 阻害とされた 1 件と決定: 預かりが 1 つ目の permit を同期に取るので、正しい実装でも継続が届かず、預かりの 2 つの test が失敗する（W3・X15）: 不採用。預かりを始める時、permit は 2 つとも A と B が持っている。1 つ目の permit も待ちになり、A の終わりで継続が届く。B の記録でも、patch なしの 98 件は全部成功している。
- 途中の取得の数の言明を替えた事: 弱めていない。close が受付を止めた後の預かりは取得の前に拒まれるので、取得の数では誤りが分からない（発見 C と同じ読み）。
- 見られなかった範囲: Unity・test・build。
- 発見 C との突合: 矛盾は無い。Hβ を `d2c6aaf004832958550b11aa2751217144689c76` で固定した。

### 証拠の監査（E・P・W をまとめて 1 回。2026-12-27）

- 担当・モデル: AI。OpenAI の Codex（`gpt-5.6-luna`）の新しいセッション 2 つ。A・B・C とは別の系列で、互いの作業も見ていない。1 つ目（以下 A）は記録の同一性・test・誤った実装の patch・再利用・再分割の 1〜3、2 つ目（以下 B）は飛行 24 本と値・再分割の 4。所見は進行役が最後のメッセージから要約した。
- 対象の head: `d2c6aaf004832958550b11aa2751217144689c76`。
- 入力: 凍結版の HANDOFF（`ef1d772b`）、B の結果（修正の 2 節は、変えた file だけに縮めた）、implementation base から head までの完全 diff（`docs/handoff/` を除く。Hα と修正の前の Hβ で 3 つに分けた）、head の source、生の証拠 5 つ。判定の記録・§7・§8・PR の会話は渡していない。
- 1 巡目: 阻害とされた物が A で 1 件、B で 2 件（と、その伝播）。2 巡目（決定記録の確認。新しい session）: どちらも決定に同意し、**阻害は 0 件で収束した。** code・証拠・凍結した条件は変えていない。
- 条件: E1〜E6、P1〜P5、W1〜W5 を満たす。§2.5 の W の再分割の 1〜4 はどれも当たらない。
- 阻害とされた物と決定:
  - A: `Playable` の build の step が `failed`（compile error 70 件）なので W1・N3・N6 の証拠が足りない: 不採用。70 件は全部 `CS8773` で、`Build Finished, Result: Success.` の後に、test の中の Player の build の後で走る Project Auditor の compile が出した物である（`CONTENT_DIRECTORY_BUILD_FACTS.md` の「test の中の Player の build と Project Auditor」に凍結の前から在る観測）。測定用の build も同じ形だった。W1 が求める受領書・差分・build の options は揃っている。
  - B: E3 の `Stable` の行が全 run で 4 件ずつ足りない: 不採用。監査の script が、周の始まりを `fill` の行にしていた。凍結した文は開始の行と 1 周目の終わりの行である。B が直して 24 本を計算し直し、期待 78 件・欠落 0 件になった。
  - B: P5 の候補の配線の飛行が無い: 不採用。凍結した文が求めるのは、3 つの口を抜いた合成の場合である。B が P-1〜P-6 の写しから自分で合成し、6 本とも完走と集計が成立し、memory だけが欠測になった。
- 値の訂正（合否には当たらない）: 1 巡目の「16.667 ms 以上の frame」は起動の直後の窓を含み、「競合した待ち 48 件」は待ちの終わりの取り方が違った。凍結した範囲で数え直すと、P の 6 本で 2 回と、1 run に 46 件で、判定 P と同じになった。
- 判定 C との突合: 矛盾は無い。B が独立に計算した所要・待ち・native の合計と分布、件数、native の重なり（幅 2 で 44〜51 組、幅 1 で 0、同じ identity は 0）は、判定 P・W の値と合う。中央値の小さな差は、偶数件の時に下側の値を取ったため。
- 後続の入力:
  - 限定 run の `step.json` に head の欄が無い。今回は、流した script が前後に HEAD と差分 0 を確かめている。
  - Player を build する test の step は、成功しても `failed` になる。読み方は、XML・`Build Finished`・受領書で決める。
  - 照合の規則の「周の始まり」は、読み手が区間の行と取り違えやすい。Kernel の計画で同じ照合を使う時は、行の event の名前（`start`・`lap-end`）で書く。
- 見られなかった範囲: Unity・build・Player の再実行。保存した 24 本の外の経路（取消・失敗・close の最中の競合）は、test と patch の証拠だけで見た。
