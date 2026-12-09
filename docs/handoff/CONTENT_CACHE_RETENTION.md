# S4-3c-3 保持の根と最終利用（HANDOFF、Phase A revision 1）

## 0. メタデータ

- type: `slice`
- status: `D`（全回帰ゲート通過（`f302965b`）。owner がマージを指示済み。Phase D の保存・引渡し確認と harvest は §9 に済んだ。本書の削除は次の commit）
- branch: `claude/s4-3c-3-cache-retention`
- implementation base commit: `443272d5`（`develop` の head、2026-12-09。PR #256 のマージ）
- implementation head commit: `94313b33`
- A3 凍結記録: owner（root）が 2026-12-10 に凍結した。対象は revision 1（外部計画レビュー 3 回目を反映した commit `5f378708` の本文。この凍結の記録だけを足した commit が凍結版）。根拠: 外部計画レビュー 3 回目（PR #257）の「A3 の凍結と Phase B への移行を推奨。新しい凍結の阻害は無い」と、その確認の後に凍結するという owner の会話での指示（「それ終わったら凍結しよ」）。A1-12 の公開の欄の追加は、この凍結が承認した。未決事項はなし
- risk: `high`（自動の削除の対象を決める規則と、凍結済みの保証（13 章の「先読みが要求を悪くしない範囲」と S4-4b-6 の I2）を変える。公開 API を足し、`MarkKnownGood` を置き換える）
- owner: root（依頼者）
- created: 2026-12-09
- expires: 2027-01-31、または Phase D の harvest
- harvest to: `unity/Assets/Docs/Architecture/13-resource-system.md`「DIST transport と disk cache の境界」「壊れと片付け」「単位の追加」の「先読み」「まだ保証しないこと」（契約は Phase B が実装と一緒に書き換える。harvest で足すのは結論と実測だけ）、`35-declared-play-path.md`（host が根を書く時点）、`docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`（実機の case F の観測）、`docs/handoff/CONTENT_CACHE_STRATEGY.md` §6.1 の S4-3c-3 の行と `PLAY_CONTENT_RESOLUTION_PROGRAM.md` §8（結論の pointer）
- 上位の計画: [CONTENT_CACHE_STRATEGY.md](CONTENT_CACHE_STRATEGY.md)（A0。§3.2・§3.4・§6.1・§6.3 の S4-3c-3 の行・§8 の S4-3c-3・§9）と、[PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md) の「S4-3c-2 から移送した入力」の S4-3c-3 の項。owner は 2026-12-09 に A0 の §10 の D-2・D-3 を推奨どおり採用した。この HANDOFF はその形を前提にする
- Phase A snapshot の取得案内・状態: 不要（機械向けの期待値 file と照合 script は作らない。§5）
- Phase B result snapshot の取得案内・状態: 未生成（stage は使っていない。T1 の XML と case F の run の root は §6 の path に在る）
- evidence bundle の取得案内・状態: 判定 C（head `f8bbc168`、製品の tree は `94313b33`）の限定 run・patch の run・case F の生の証拠を進行役が生成した（evidence stage・local、task `s4-3c-3`、586 file。別 process の fetch（status passed、586 file）で読み戻した）。取得案内は repo の外の取得案内の置き場の `evidence-guides/s4-3c-3/s43c3-judge-evidence-guide.md`。bundle 2（判定 C の P2 の取り直し `c-judge-r2`、evidence stage・local、task `s4-3c-3`、11 file。別 process の fetch（status passed、11 file）で読み戻した）の取得案内は同じ置き場の `evidence-guides/s4-3c-3/s43c3-ev2-guide.md`。全回帰ゲートの証拠（判定 C・C' の入力ではない。evidence stage・local、task `s4-3c-3`、8 file。別 process の fetch（status passed、8 file）で読み戻した）の取得案内は同じ置き場の `evidence-guides/s4-3c-3/s43c3-gate-guide.md`
- C' blind bundle の取得案内・状態: 証拠の監査の bundle を進行役が生成した（evidence stage・local、task `s4-3c-3-cprime`、599 file。凍結版の計画、所見を含まない §6（`4941e341` の版）、完全 diff `443272d5..94313b33`、source（catalog の上限のため code と文書を `source.zip` にまとめ、中の file の SHA-256 の索引を同じ bundle に入れた）、T1、判定 C と同じ生の証拠、工程の規則、作業の指示。別 process の fetch（status passed、599 file）で読み戻した）。所見を含まない取得案内は同じ置き場の `evidence-guides/s4-3c-3/s43c3-cprime-audit-guide.md`。2 巡目の bundle（凍結版の計画、C' 用決定記録、P2 の取り直しと前の記録、限定 run、自分の 1 巡目の出力、規則、作業の指示。evidence stage・local、task `s4-3c-3-cprime`、36 file。別 process の fetch（status passed、36 file）で読み戻した）の取得案内は同じ置き場の `evidence-guides/s4-3c-3/s43c3-cp2-guide.md`
- 引継ぎ票:
  - 次の Phase・役割: Phase D（保存・引渡しの確認の記録と harvest）。判定 C GO（`94313b33`）、証拠の監査 PASS（2 巡目）、所見の突き合わせ（§8、owner が P29M の採用を確認）、外部実装レビュー 2 回目（阻害なし）、全回帰ゲート通過（`f302965b`、§7）は済んだ。owner はマージを指示済み（「全回帰ゲート通ったらPhaseDを進めて / PhaseDが終わったらマージして後始末して」）。
  - 次の作業: (1) §9 を [テンプレート](../../.agents/skills/osm-workflow/references/handoff-template.md) の §9 の項目で書く。保存・取得の確認は §0 の取得案内の行の結果（進行役が各 bundle を別 process の fetch で読み戻した）を再利用し、Phase D のための再 stage・再取得・Unity の再テストはしない。Evidence の日次清掃の `evidence schedule status` は進行役が流して `failed`・`scheduler-identity-mismatch` だった（この確認では直さず、owner が Artifacts README の「自動清掃」の切替手順で処置する。未完了事項に書く）。task の終了と worktree の後始末はマージの後に進行役が行う（未完了事項に書く）。(2) harvest: §0 の harvest to に挙げた先（13 章、`35-declared-play-path.md`、`docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`（case F の観測）、`docs/handoff/CONTENT_CACHE_STRATEGY.md` §6.1 の S4-3c-3 の行、`PLAY_CONTENT_RESOLUTION_PROGRAM.md`）へ、恒久的に残す結論と実測だけを書く。§7 の後続スライスの入力（Play を押すたびの余分な `Inspect` → S4-3c-4、外から届かない `CapacityHolders` → S5 など）を移送先の文書に移す。case F の driver `tools/s43c3-cache-retention.ps1` を残すなら、前のスライスと同じく program の driver の表に登録する。`docs/README.md` に関係する段落があれば直す。前のスライスの Phase D（`191b0125`・`345efe34`）を形の手本にする。(3) `pwsh tools/docs-audit.ps1` と `pwsh tools/contract-audit.ps1` を流す。(4) §9 と harvest を 1 つの記録 commit に切り、その後に HANDOFF を `git rm` する commit を切る（harvest で HANDOFF への link が残らない事を grep で確かめる）。
  - 読む範囲: §0〜§9 と harvest 先の文書。
  - 必要な権限: なし（文書の編集と audit の script だけ。Unity も資格情報も要らない）。
  - 停止規則: 凍結条件の意味・合否を変える記述をしない。製品の code・test を変えない。harvest 先の文書の構成を変える判断が要る時は、最小の追記に留めて §9 に理由を書く。
  - 出口: 2 つの commit（harvest と §9 の記録、HANDOFF の削除）。push、PR #257 の本文・状態ブロックの更新、マージ、task の終了、後始末は進行役が行う（担当は push しない）。
  - 起動の形: 進行役が CLI の非対話の session として起こす。他の担当（subagent を除く session・外部 CLI）を起こさない。
  - owner の不在: 担当は確認を求めず、決められる事は決めて記録し、止まる時はこの票の停止規則で止まって理由を該当の節に書く。資格情報の入力と機械データの commit が要る所だけは、行わずに止まる。

## 1. 目的と対象外

- 目的: OSM を使う開発者が、content の cache を操作しなくても、今の作業に要る content を容量の圧力で失わず、要らなくなった物（特に、先読みが入れて使われなかった物）から先に回収される。そのために何を残すかを、入れた時刻ではなく、host が宣言した「今の作業に要る revision」と、最後に使った順で決める。
- 利用者: (a) 編集する開発者（1 台の PC に複数の checkout を持ち、1 つの cache root を分け合う）。(b) 遊ぶだけの人（source を持たず、content だけで Play する）。(c) host application を作る人（cache root・予算・「今の作業に要る revision」を決める code を書く）。(d) 観測の UI と明示の操作の menu を作る S5 の担当。

（2 欄は A0（上位の計画の §1）の目的と利用者から、このスライスが答える部分を切り出して書いた。A0 の文言そのものは変えていないので、A2 の前の人間の承認は要らない。）

- 対象外（所有は §2.4）: 検証の省略（指紋）、cache root の lock の範囲と別の process との競りの保証、走っている先読みを要求で止める形、UI と menu、content hash による共有、複数の contentSet を別々の revision で重ねる入口、Player の実装、取得元の側の保持、古い版の OSM の checkout が同じ cache root を使う時の保護。
- 現況（base `443272d5` で読んだ）:
  - **残す順は入れた時刻だけ。** `ContentEvictionPolicy.Select`（`ContentEvictionPolicy.cs:15`）は、保護の key に無い entry を `InstalledUtc` → `ContentSet` → `Revision` の順に並べる。供給の要求の組だけが、memory の列（下）を渡して順を変える。
  - **保護の記録に製品の書き手が無い。** `ContentCacheStore.MarkKnownGood`（`ContentCacheStore.cs:301`）の製品の呼び手は 0 件（test だけ）。`control/known-good.json` は contentSet ごとに 1 件（`contentSet`・`revision`・`digest`）で、保護の key は `contentSet + 改行 + revision`（entry の directory の名前）なので、単位の revision（entry は `<revision>.u.<unit>`）を表せない。`MarkKnownGood` は書く前に `ValidateInstalledUnsafe`（全 hash）を走らせる。読みは `ReadPinFile`（`:457`）で、判定できない・別の版の時は、その回の確保が正常な entry を 1 つも追い出さない（S4-3c-2 の I8）。
  - **投機の印と取得の順は供給の memory だけにある。** `ContentUnitSupply` の `_speculative`（`ContentUnitSupply.cs:73`。この供給の先読みが `Acquired` で入れた未登録の単位）と `_acquireOrder`（`:78`。この session で要求が初めて取った単位の通し番号）は instance の memory で、`RunBatchAsync`（`:407`）が `reclaimFirst`・`acquireOrder` として 1 回の確保に渡す。次の Play・別の Editor には伝わらず、前の Play の先読みの残りは普通の entry として `InstalledUtc` の順に並ぶ。
  - **入らない要求も、先に追い出してから失敗する。** `MakeRoom`（`ContentCacheStore.cs:348`）は候補を 1 件ずつ消し、最後に `required > budgetBytes` なら `BudgetUnsatisfied` を投げる。候補を全て消しても入らない要求が、消してから失敗する。単位の組（`ContentUnitAcquisition.AcquireUnitsAsync`、`ContentUnitAcquisition.cs:366`）は単位ごとに確保するので、後ろの単位が入らない組も、前の単位の確保で既存の entry を消す。
  - **予算は呼び出しごとの引数。** `ContentInstallRequest.DiskBudgetBytes`・`ContentAcquisitionRequest.DiskBudgetBytes`・`ContentUnitAcquisitionRequest.DiskBudgetBytes`・`Evict(budgetBytes)`。SampleGame は checkout ごとの `UserSettings/OSMContentDelivery.json` の `budget`（既定 10 GiB。`ContentDeliveryWindow.cs:209`）を渡し、cache root の既定は Windows の user ごとに 1 つである。
  - **回収の入口は書き込みの直前だけ。** `Evict` の製品の呼び手は 0 件。
  - **host が持つ選択の入力。** SampleGame は checkout の pin（`ContentPinFile`、`UserSettings/OSMContentPin.json`）と、取得で選んだ base の記録（`ContentBaseSelection`、`UserSettings/OSMContentBaseSelection.json`。取得が組を取れた時に `ContentAcquirePorts.SaveSelection` が書く。`ContentAcquireLauncher.cs:571`）を持ち、Play の候補の選択（`PlayEntryInterceptor.cs:327`〜`:334`、`PlayEntryCandidates.Select`）にだけ使う。起動の観測は `PlayEntryRecord`（`MarkEnteredPlay`、`:276`。観測の終わりは `StopObserving`、`:385`）が持つ。
  - **`control/` の記録の読みの形。** `ReadPinFile` と `ReadLastSweepFile`（`ContentCacheStore.Sweep.cs:546`）は、親の列挙で在否を確かめ、投げずに分類（正常・確定した破損・判定できない・別の版）を返す。`SweepControl`（`:218`）は確定した破損の記録と一時 file だけを消し、この版が知らない名前の file は消さない。
  - **store に時計の口が無い。** install の時刻は `ContentInstaller` が `DateTime.UtcNow` を直接読む（`ContentInstaller.cs:88`）。
- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの | 誰がいつ決めるか | 目的からの正当化 |
|---|---|---|---|---|
| UC1 Play・取得をする（開発者） | なし（pin と取得元は今のまま。このスライスで増やさない） | 何を根にするか（今の pin か選んだ base、最後に起動に成功した revision）、分類、回収の順、根の期限 | 自動導出（host が選択の評価・取得の成功・起動の観測の終わりに書く。Framework が確保の時に読む） | 目的が「cache を操作しなくても」なので、入力を置かない |
| UC2 host を作る（host の作者） | 持ち主の名前（不透明な文字列）、どの revision が今の作業に要るか、起動の成功の判定、根の期限（既定 14 日） | 根の和、期限の計算、保護 | 開発時の宣言（host の code が `DeclareSelection`・`MarkLaunched` を呼ぶ。持ち主を消す時は `ReleaseOwner`。A0 の D-3 の「持ち主ごとに宣言・解除できる」。このスライスの製品の呼び手は無く、S5 の menu が呼ぶ） | 「今の作業に要る revision」を知るのは host だけ（Framework は checkout・目的・VCS を知らない）。期限は消えた checkout の根を外すために要り、値は既定を持つ |
| UC3 予算を変える（開発者） | 予算の値（変えたい時だけ） | cache root の予算の記録、違う値の検出 | 実行時の操作（SampleGame の Content Delivery の窓。後に S5） | 上限は利用者の storage の事情でしか決まらない。root に 1 つにするのは、checkout ごとの値が同じ root に渡って答えが分かれるのを無くすため |
| UC4 容量を返す（`Evict`） | 呼ぶ時点と、空ける目標の bytes | 消す順（投機 → 利用済みの古い順）、根と使用中を残すこと | 実行時の操作（host の code、後に S5 の menu） | 普段は要らない（確保が回収する）。予算を下げた後や、今すぐ返したい時の手段 |
| UC5 cache の状態を読む（`Inspect`） | 呼ぶ時点 | entry ごとの分類・根の持ち主・利用の順、根の一覧、予算、回収できる量 | 実行時の操作 | 何が容量を持ち、なぜ残っているかを利用者 (d) が示せること。観測で、削除の許可ではない |

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 今の作業に要る content が容量の圧力で消えず、要らない物（特に、使われなかった先読み）から先に回収されるか。その時、入らない要求が正常な entry を消さず、保持の記録を失っても取得と Play が止まらないか。

### 2.1 用語

- **entry**: `installed/<contentSet>/<名前>` の 1 つ（目的 build の revision か、1 つの単位 `<revision>.u.<unit>`）。
- **持ち主**: host が渡す不透明な名前。SampleGame では checkout（project の root の path を正規化した文字列）。
- **根**: 持ち主が「今の作業に要る」と書いた revision。持ち主は contentSet ごとに、**選択の根**（今の pin か、取得で選んだ base）を 0〜1 件、**起動の根**（最後に起動に成功した revision）を 0〜1 件持つ。根は contentSet・revision・digest（目的 build なら manifest の digest、単位の revision なら索引の digest）の組で、形（単位の revision か）を持たない（pin は形を持たず、cache に無い revision の形は host に分からない。`ContentPinFile.cs:16`〜`:31`）。まだ cache に無い revision を指してよい。
- **有効な根**: 持ち主の最後の活動（その持ち主が根を書いた最後の時刻）から期限（持ち主ごとの値。既定 14 日）が過ぎていない根。今の時刻が最後の活動より前（時計の逆行）なら有効とする。未来の最後の活動は、誰かが根の記録を書く時に、その時刻へ丸める（進みすぎた時計で書いた根が、時計を戻した後に切れなくなるのを防ぐ）。
- **根が守る entry**: 有効な根の contentSet の entry のうち、名前が revision と同じで receipt の digest が根の digest と同じ物（目的 build）と、名前が `<revision>.u.` で始まる物（単位）。どちらも分類が投機でない物に限る。これに加えて、起動の根が名指しした単位（起動に使った単位。根の記録に名前を持つ）は、分類に依らず守る。根は、確保の要求の contentSet に依らず効く（別の contentSet の取得の確保でも守る）。
- **分類**: entry ごとに 1 つ。**投機**（先読みの取得が入れて、要求の取得がまだ着いていない）、**利用済み**（それ以外）。利用の記録が無い entry は利用済みである。
- **利用の順**: cache root に 1 つの通し番号（時計を読まない）。要求の取得が entry に着く（新しく入れた・既に在った）たびに、その entry が新しい番号を持つ。先読みの取得は、新しく入れた時だけ番号を持つ。host が起動の成功を書く時（`MarkLaunched`）、起動に使った entry も利用済みになり、新しい番号を持つ。記録が無い entry の番号は 0。
- **要求の取得・先読みの取得**: 取得の意図（`Demand`・`Speculative`）。今の `Evict` の真偽（installed を変えてよいか）と同じ区別で、先読みの取得は installed を変えない。
- **保持の記録**: `control/roots.json`（根）、`control/usage.json`（分類と利用の順）、`control/budget.json`（予算）。どれも失っても作り直せる写しで、正は host の入力（pin・選んだ base・設定）にある。
- **回収の候補**: 正常な entry のうち、根が守る entry・今回の対象・呼び手がその 1 回に渡した保護の列を除いた物。使用中かどうか（lease）は候補の段では見ず、削除の時に lease が決める（今のまま）。
- **回収できる量**: 回収の候補の entry の bytes の和に、installed の単位が全て候補である単位の revision の、索引の写しと単位の記録の写し（`indexes/<contentSet>/<revision>.json` と `.units/`）の bytes を足した値。最後の単位を消すと、同じ transaction で写しも消える（`ContentCacheStore.cs:433`、`ContentCacheStore.Units.cs:160`〜`:173`）ので、数えないと入る取得を拒む。

### 2.2 進める最低条件

**不変条件（起きてはいけないこと）:**

- **I1 根・使用中・今回の対象は、自動の回収で消えない。** 有効な根が守る entry、lease を持つ entry、今回の対象と保護の列の entry は、容量の確保・`Evict`・先読みのどれでも消えない。例外は 2 つで、どちらも今のまま: 確定した破損の entry は片付けが隔離する（根が守るのは正常な content である）。`Clear` は根を越えて消す（利用者の明示の操作）。
  - 主張を崩しうる経路: `MakeRoom` の候補の作り方（`ContentCacheStore.cs:384`〜`:390`）、`ContentEvictionPolicy.Select`、`EvictEntry`、供給が渡す `reclaimFirst`（保護より先に見る列。今回なくす）、`WriteRevisionIndex`・`WriteUnitRecords` の確保（`ContentCacheStore.Units.cs:40`・`:115`。同じ `MakeRoom`）、`Evict`。根の記録が読めない時の扱い（空の保護と読むと全てが候補になる）。期限の計算（時計の逆行で根が外れる）。単位の根の照合（名前の前置だけで守るので、守りすぎる側にだけ外れる）。
  - 探索した境界: `MakeRoom` を呼ぶ全ての経路（install、索引の写し、単位の記録の写し、`Evict`）と、`EvictEntry`・`QuarantineUnsafe`・`Clear`・`Verify` の削除。未確認: 別の process が同じ時に走らせる確保（transaction が直列化するが、古い版の OSM の process は根を読まない。§2.4）。
- **I2 入らない要求は、正常な entry を 1 つも消さずに失敗する。** 新しい bytes を予約する確保（要求の bytes が 0 より大きい確保: install、索引の写し、単位の記録の写し）は、回収できる量を全て回収しても予算に入らない時、追い出しを 1 件も行わずに `BudgetUnsatisfied` で失敗し、容量を持っている物を結果に入れる。単位の組は、最初の単位を入れる前に、組の下限（正常に installed でない単位の content の bytes の和に、その入口が実際に予約する索引の写しの bytes を足した値。A1-11）でこれを確かめる。`Evict(target)` はこの確認の対象でない: 目標に届かなくても候補を順に回収し、届かなければ回収の後に `BudgetUnsatisfied` を返す（今のまま。明示の「できるだけ返す」操作）。
  - この不変条件の外（I3 の形で失敗する）: 確認の後に別の process が lease や容量を取る場合。候補の削除が拒まれる場合（確認は lease を見ない）。組の下限は通るが、単位ごとの manifest・receipt・marker と単位の記録の写しの上乗せで入らない組（上乗せは取る前に分からない）。索引の写しの bytes は取る前に分かるので、この例外に入らない。
  - 主張を崩しうる経路: `MakeRoom` の追い出しの loop（消してから判定する）、`AcquireUnitsAsync` の単位ごとの確保、写しの書き込みの確保、確認を `Evict` にも掛ける実装（根が在る限り `Evict` が何も消さなくなる）、回収できる量に写しを数えない実装（入る取得を拒む）。
- **I3 途中で失敗した組は巻き戻さず、検証していない物を残さない。** 確認を通った組が途中で失敗した時、入った単位は検証済みの entry として残り、回収した entry は戻らない。これ以外の半端な物（staging など）は次の片付けが消す（S4-3c-2 のまま）。
  - 主張を崩しうる経路: `AcquireUnitsAsync` の途中の return、installer の失敗の後始末（`CleanupAfterFailure`）。変えない。
- **I4 保持の記録の欠落と破損は、取得と Play を失敗させない。** 3 つの記録のどれが無くても・確定した破損でも、取得・登録の前の検証・Play は成功する（失われるのは保持の保証だけで、順は記録の無い形へ落ちる）。判定できない・別の版の `roots.json` は、S4-3c-2 の I8 のとおり全ての正常な entry を保護する（追い出しが要る確保だけが `BudgetUnsatisfied` になる）。判定できない・別の版の `usage.json`・`budget.json` は、記録が無い時と同じに読み、書き換えない。利用の記録の書き込みの失敗も取得と Play を失敗させないが、その時に失われる保証を限定して書く（下の I7）。観測（`Inspect`）も同じで、どの記録がどの状態でも成功する（Play の候補の選択と取得の確かめが `Inspect` を読む）。
  - 主張を崩しうる経路: 記録の読みの例外が `Execute` を通って `IoFailure` になる経路、利用の記録の書き込みの失敗が install・再利用の結果を変える経路、host の根の書き込みの失敗（`Busy`・読めない記録）が Play の入口を止める経路、`SweepControl` が知らない名前を消さない規則（`known-good.json` の残り）、`Inspect` が記録の読みの失敗を投げる経路、`ReleaseOwner`・`SetBudget` が読めない記録を上書きする経路。
- **I5 根は選択を変えない。** どの revision で Play するかは、今どおり pin・取得元の head・選んだ base の記録が決める。根の記録は候補の選択に読まれない。
  - 主張を崩しうる経路: `PlayEntryCandidates.Select`・`SelectPinned`、`ContentAcquireLauncher` の候補の確かめ（`:589`）。どちらも store の `Inspect` を読むので、`Inspect` に足す根の欄を選択に使う変更が入りうる。
- **I6 先読みは installed を消さず、利用済みを投機に戻さない。** 先読みの取得は installed の entry を 1 つも消さない（今のまま）。既に在る entry に先読みの取得が着いても、その分類と利用の順は変わらない。取り直した entry は古い分類を引き継がず、その取得の意図から決まる。
  - 主張を崩しうる経路: 利用の記録を書く所（installer の公開、再利用の枝、到着点の観測）が意図を見ない経路。前の entry の行が、同じ名前で取り直した entry に当たる経路（記録の書き込みに失敗した時）。先読みの確保が片付けの (3)(4)(5) へ進む経路（S4-3c-2 の I5）。

- **I7 保持の保証は、記録の書き込みの成功を条件とし、失敗は観測できる。** 根の書き込みが失敗した時、その根の保護は無い（host は戻り値で知る）。要求の取得が着いた時の利用の記録（投機から利用済みへの昇格と番号）が失敗した時、その entry は古い行のまま（投機なら投機のまま）で、根が在っても守られない。この時、取得の結果は成功のまま、結果の internal の欄（利用の記録に失敗した）が真になり、供給の終わりの log の行の欄（`usageRecord=failed`。成功は `ok`、書いていなければ `-`）に出る。昇格は次に要求の取得が着いた時にもう一度試される。起動に使った単位は、この条件の外に置く: 起動の根が単位を名指しし、名指しは根と同じ 1 回の置き換えで書かれるので、`usage.json` の書き込みだけが失敗しても守られる。
  - 主張を崩しうる経路: 利用の記録の失敗を握りつぶして結果に出さない実装（保証の劣化が見えない）。`MarkLaunched` が単位の名前を `usage.json` にだけ書く実装（片方だけ成功すると、使った単位が投機のまま根の外に残る）。

**成立条件（起きなければならないこと）:**

- **S1** 有効な根が守る古い entry と、根の無い新しい entry が在る cache に、予算を超える取得を入れると、消えるのは根の無い方である（目的 build の根と単位の根、選択の根と起動の根のそれぞれ）。
- **S2** その後、取得元を使わずに、根の revision が登録の前の検証を通る。
- **S3** 前の session の先読みが入れて要求が着かなかった単位は、新しい session の要求の確保で、利用済みの entry より先に消える。根の revision の単位でも同じである。
- **S4** 要求の確保の候補の順は、投機（利用の順の小さい順）→ 利用済み（利用の順の小さい順。同じなら `InstalledUtc` → `ContentSet` → `Revision`）である。要求の取得が着いた entry は利用済みになり、最も後ろへ回る（既に在った entry に着いた時も）。
- **S5** 活動の止まった持ち主の根は期限の後に外れ、その entry が候補に入る。期限の前に持ち主が根の口のどれかを呼べば（同じ根でも、null の宣言でも）期限は延びる。期限は持ち主ごとの値で、他の持ち主の期限に影響しない。
- **S6** 2 人の持ち主が別の revision を根にした時、どちらも守られる。持ち主が選択の根を変えた・外した時、古い選択の根はその場で外れる（同じ revision が、その持ち主の起動の根か別の持ち主の根でなければ、候補に入る）。
- **S7** cache root に予算の記録が在る時、容量の確保はその値を使い、呼び手が渡した値を使わない。記録の値は `Inspect` で読める。SampleGame は記録が無ければ自分の設定の値を書き、違う時は警告を出して記録の値を変えない。
- **S8** SampleGame の host が、選択の評価のたびに選択の根を宣言し、取得が組を取れた時に宣言し直し、content の候補で入った Play の観測が成功で終わった時に起動の根を書く。その時、起動に使った entry（先読みが入れて、取得を経ずに登録された単位を含む）が利用済みになる。
- **S9** 窓のある Editor の起動の後に 1 回、SampleGame が、この checkout の選択の根を宣言し、宣言が書けた時だけ、合間の回収（片付けと、予算までの `Evict`）を呼ぶ。batch mode では呼ばない。
- **S10** `Inspect` が entry ごとの分類・根の持ち主・利用の順と、根の一覧・予算・回収できる量を返す。
- **S11（実機）** SampleGame の実際の Play の成功の後に根が書かれ、別の取得が容量を使った後、取得元を止めた状態でも、同じ revision で Play に入れる。

### 2.3 受け入れ条件

各条件は offline の EditMode の test（一時 directory の cache root）で示す。AC18 だけ実機。時刻は store の時計の口（§2.5 の A1-13）で進め、待たない。「別の session」は、同じ cache root に対する新しい store と新しい供給の instance である。「予算を超える取得」は、明示しない限り、候補を 1 件回収すれば入る大きさとする。

| AC | 条件 | 内容（合否） |
|---|---|---|
| AC1 | S1・I1 | (a) 目的 build の entry `ra`（先に入れる）と `rb`（後）。`ra` を選択の根にして、`rc` の取得が予算を超える → `rb` が消え、`ra` が残り、`rc` は `Acquired`。(b) 同じ形で起動の根。(c) 単位の revision `R1` の単位 2 つ（先）と `R2` の単位（後）。`R1` を単位の根にする → `R2` の単位が消え、`R1` の単位が残る。(d) 根の digest が `ra` の receipt の digest と違う目的 build の根は `ra` を守らない（`ra` が消える）。合格例: 削除の結果に `ra` が無く、`installed/` に在る。不合格例: `rb` が残って `ra` が消える（今の順）。(e) contentSet `A` の根が守る entry は、別の contentSet `B` の取得の確保でも残る（`B` の取得が予算を超える時、消えるのは根の無い entry）。(f) 形を持たない根 1 つが、同じ名前の目的 build の entry（digest が合う）と `<revision>.u.` の単位の両方を守る |
| AC2 | S2 | AC1 (a)(c) の後、取得元を 1 つも渡さずに、`ra` の `ValidateInstalled` と `R1` の `ContentUnitAcquisition.VerifyInstalledSet` が成功する |
| AC3 | S3・I6 | session 1: 単位 `u_old` を要求で取る（利用済み）。その後、先読みが `u_spec` を入れる（投機）。session 1 を止める。session 2（新しい store と供給）: 要求の組 `u_new` の確保が予算を超える → `u_spec` が消え、`u_old` が残る。(b) 同じ形で、revision を単位の根にしても `u_spec` が先に消える（根は投機を守らない）。不合格例: `u_old` が消える（今の順は `InstalledUtc` の古い方）。(c) 投機の `u_spec` を、取得を経ずに起動に使う（`MarkLaunched` に単位の名前を渡す）→ `Inspect` の分類が利用済みで利用の順が 0 より大きく、根の行に名前が在り、予算を超える取得で消えない。(d)（I7）正常な `usage.json` に、同じ根の revision の投機の `u` と `v` の行が在り、根の無い利用済みの対照 `w`（別の revision）が在る。`usage.json` の置き換えを失敗させて（下の「失敗の注入」）`MarkLaunched` に `u` だけを渡す → 戻り値は `Written`、`usage.json` の bytes は前と同じ、`roots.json` の起動の根に `u` の名前が在る。注入を外し、新しい store で、`v` を回収すれば入る取得 → `v` が消え、`u` と `w` が残る。続けて `w` も回収しないと入らない取得 → `w` が消え、`u` が残る。不合格例: `u` が消える（名指しが無い）。`v` が残って `w` が先に消える（起動の根が投機を全て守る） |
| AC4 | S4 | (a) 利用済みの `e1`・`e2`・`e3` を順に入れ、**新しい store で**（番号が cache root の記録から続く事を見る）`e1` に要求の取得がもう一度着く（`AlreadyInstalled`）→ 次に予算を超える取得で消えるのは `e2`。(b) 投機の `s1`・`s2`（この順に先読みが入れた）と利用済み `e1` → 回収の順は `s1`・`s2`・`e1`。(c) 利用の記録の無い entry 2 つは `InstalledUtc` の古い方が先。(d) 投機の `s1` に要求の取得が着く → 利用済みになり、(a) の規則で最も後ろへ回る。(e) 投機の `s1` の削除が lease で拒まれた時、次に消えるのは根の無い利用済みで、有効な根が守る entry は消えない（足りなければ `BudgetUnsatisfied`） |
| AC5 | S5・I1 | 期限 14 日。(a) 最後の活動から 15 日進めると、根が守っていた entry が候補に入る。(b) 13 日目に同じ根を書き直し、さらに 13 日進めても守られる。(c) 時計を最後の活動より前へ戻しても守られる（1 日戻す・20 日戻すの TestCase。期限より大きい逆行でも外れない）。(d) 起動の根だけを持つ持ち主も、選択の根を書き直せば（null の宣言でも）期限が延びる（期限は持ち主の活動から数える）。(e) 期限 1 日の持ち主 `A` と 30 日の持ち主 `B`: 2 日進めると `A` の根だけが外れる。その後 `B` が書いても `A` の根は戻らず、`A` が書いても `B` の期限は変わらない。(f) 時計を 1 年進めて `A` が宣言し、時計を戻して `B` が宣言する → `A` の最後の活動は `B` が書いた時刻に丸められ、そこから 15 日で `A` の根が外れる。(g) 期限の 2 倍を過ぎた持ち主は、次に誰かが書いた時に記録から落ちる（それまでは期限切れの根として `Inspect` に出る） |
| AC6 | S6 | (a) 持ち主 `A` が `ra`、`B` が `rb` を選択の根にする → 予算を超える取得はどちらも消さない（他に候補が無ければ `BudgetUnsatisfied`）。(b) `A` が選択の根を `rd` に変える → `ra` が候補に入る。(c) `A` が選択の根を外す（null）→ 同じ。(d) `A` の起動の根が `ra` なら、選択の根を変えても `ra` は守られる。(e) `ReleaseOwner(A)` は `A` の根を全て外し、`B` の根を変えない。(f) `A` が contentSet `c1` と `c2` に選択の根を持つ時、`c1` の宣言と `MarkLaunched` は `c2` の根を変えない。(g) 持ち主の名前は path の形（`d:/work/checkout a`）でも受け取る（TestCase の 1 人をこの形にする）。空・改行を含む名前は引数の誤り |
| AC7 | I2 | (a) 根が守る entry と今回の対象だけで予算を超える取得 → 削除の結果に `Area=Installed` の `Deleted` が 0 件、`BudgetUnsatisfied`、失敗の `CapacityHolders` に根の entry（持ち主の名前と bytes）が在る。(b) 候補を全て回収しても入らない取得（候補が在る）→ `Deleted` が 0 件で失敗する。(c) 単位の組 `[u1, u2]` で、`u1` は候補を 1 件回収すれば入り、組の下限は候補を全て回収しても入らない → 追い出しが 0 件、`u1` も入らずに失敗する。公開の組の取得（`ContentUnitAcquisition.AcquireAsync`）と供給の要求（`AcquireLeasedAsync`）の両方の入口の TestCase。不合格例: `u1` を入れるために候補が消えてから失敗する。(d) 境界: 候補が他の単位の revision の最後の単位 `q`（10 MiB）とその写し（fixture が大きさを決める）で、空ける量が `q` の bytes より大きく `q` と写しの和以下の取得 → 拒まれずに `Acquired`（回収できる量に写しを数える）。(e) 確定した破損の大きな entry が在る cache で、片付けの後なら入る組 → 組の確認が拒まない（確認は片付けの後の使用量で行う）。(f) 予約 0: 組の単位が全て正常に installed（receipt の digest と target が索引と合う）で、公開の組の取得では同じ bytes の索引の写しも在り、使用量が既に予算を超えている → 確認は拒まず、組は成功する（cache hit を拒まない）。(g) 索引の予約は `WriteRevisionIndex` と同じ規則で、片付けの後の状態から数える。3 つの対照で、予算を「組の content の bytes だけなら候補を回収して入るが、索引の bytes を足すと候補を全て回収しても入らない」値に置く（fixture がこの 2 つの不等式と、成功する側（(g1)・(h)）が単位ごとの実際の予約（content と manifest・receipt・marker の上乗せ）でも入る事を、自分の原値で assert する。索引の bytes を上乗せより大きくして、この区間が在る fixture にする）: (g1) 同じ bytes の写しが在る（片付けで写しが消えないように、その revision の正常な別の単位が installed に在る）→ 予約 0 で、組は候補を回収して成功する。(g2) 同じ path に違う bytes の写しが在る → 追い出し 0 件で失敗する。(g3) その revision の最後の単位が確定した破損で、片付けが隔離して写しも消える（隔離と写しの消失そのものも見る）→ 追い出し 0 件で失敗する。(g2)(g3) は、正常な候補が全て在って bytes が同じ事、始めた単位が 0 件である事を見る。(h) 供給の要求（写しを置かない）は索引の bytes を足さない: (g2) と同じ cache と予算で、供給の要求は候補を回収して成功する。(i) 単位が installed かは、名前の在否でなく receipt の digest と target の一致で数える（`ReadUnitStates` と同じ。digest の違う同名の entry は「installed でない」に数える）。(j) 確認の失敗は、公開の組の取得の実際の結果（`UnitFailed`、`Units` が 0 件、`CapacityHolders` が 1 件以上）と、供給の実際の失敗（組の状態が `Failed`、例外の `CapacityHolders` が 1 件以上）の両方から読む。store の口を直接呼ぶだけの test で代えない |
| AC8 | I3 | 確認を通る組 `[u1, u2]`。`u2` の確保で回収する候補の削除の lease を、別の process の模擬（`RevisionProcessLease` を直接取る）が持つ → 組は失敗し、`u1` は installed のまま検証を通り、`u1` の確保で消えた entry は戻らず、staging は次の片付けの後に空である |
| AC9 | I4 | (a) `roots.json`・`usage.json`・`budget.json` のそれぞれを、消した時・JSON として壊した時（確定した破損）に、取得が `Acquired`、`ValidateInstalled` が成功し、その取得の確保の片付けが壊れた記録を消す。(b) `usage.json` が無い時、順は AC4 (c) になる。(c) 判定できない `roots.json`（`FileShare.None` で開いたまま）、版 2 の `roots.json`、在るが属性の読めない `roots.json`（今の `HiddenKnownGood_…` の形）→ 予算を超える取得は正常な entry を消さずに `BudgetUnsatisfied`、予算に入る取得は成功、`DeclareSelection`・`MarkLaunched`・`ReleaseOwner` は記録を書き換えずに `RecordUnreadable` を返す（bytes が同じ）。(d) 判定できない・版 2 の `usage.json` と `budget.json` → 取得は成功し、記録は書き換えられない（bytes が同じ）。`SetBudget` は書き換えずに `RecordUnreadable` を返す。(e) 利用の記録の置き換えを失敗させた時（下の「失敗の注入」。fixture は、置き換えが実際に失敗した事を `usage.json` の bytes が前と同じである事で assert する）、install は `Acquired`、既に在る entry への要求の取得は `AlreadyInstalled`、先読みの公開は `Acquired` のまま（3 つの枝の TestCase）。(f) `control/known-good.json` が在る cache → 片付けが消し、確保は止まらない。(g) 3 つの記録 × 無い・壊れた・判定できない・版 2 で、`Inspect` が成功し（読めない記録の欄は「記録なし」の値）、SampleGame の `PlayEntryCandidates.Select` が、記録が正常な時と同じ候補を返す。(h)（I7。2 つの独立した fixture）共通: 正常な `usage.json` に投機の `u` の行が在り、revision が根である。置き換えを失敗させて、実際の供給の要求の経路で `u` に着く → 組は成功し、`usage.json` の bytes は前と同じで、供給の終わりの log の行が `usageRecord=failed` を持つ（同じ test の注入なしの対照では `usageRecord=ok`）。(h1) 注入を外し、供給を止めて lease を返してから、新しい store で予算を超える取得 → `u` が最初に消える（保証の限定のとおり。削除の結果の `Reason` は投機）。(h2) 注入を外し、同じ cache root の新しい session と供給（`u` が未登録。登録済みの単位への要求は取得まで届かない。`ContentUnitSupply.cs:137`〜`:145`）で要求がもう一度 `u` に着く → 供給の行が `usageRecord=ok`、分類が利用済みになり、予算を超える取得で残る |
| AC10 | I5 | SampleGame: cache に `ra`・`rb` が在り、`roots.json` に `ra` の根だけが在り、pin が `rb` を指す → `PlayEntryCandidates.Select` の候補は `rb`。pin が cache に無い `rx` を指す → 候補なし（`ra` へ切り替えない） |
| AC11 | I6 | (a) 利用済みの `u1` に、別の session の先読みの取得が着く（`AlreadyInstalled`）→ `u1` の分類と利用の順は変わらない（`Inspect` の値が同じ）。(b) 投機の `u1` を回収した後、要求の取得が `u1` を取り直す → 利用済み。(c) 利用済みの `u1` を回収した後、先読みの取得が `u1` を取り直す → 投機。(d) `usage.json` の `u1` の行の install の時刻が receipt と違う（取り直しの後に記録の書き込みが失敗した形を fixture で作る）→ その行は読まれず、`u1` は記録なし（利用済み・順 0）。(e) 先読みの取得は、予算を超える時に installed の entry を 1 つも消さずに失敗する（既存の test のまま）。(f) entry の回収・隔離は、同じ transaction でその行を消す（回収の後の `usage.json` に行が無い）。(g) 行の削除が失敗して古い行が残った形（fixture が、回収の後の `usage.json` に、投機の `u1` の古い行を明示的に置き、在る事を assert する）で、要求の取得が `u1` を取り直す → 分類が利用済みで、利用の順が 0 より大きく、行の印が新しい receipt と同じ（古い行が公開の時に置き換わる）。同じ時刻の印での取り直し（A1-8 の限界）は受け入れ条件にしない: 保証しない振る舞いを test で固定しない |
| AC12 | S7 | (a) `SetBudget(B)` の後、`B` より大きい値を渡した取得が `B` で判定される（`B` を超えると回収が起き、`BudgetUnsatisfied` の `availableBytes` は `B`）。manifest の合計が渡した値より大きく `B` より小さい取得は成功する（manifest の事前の判定も記録の値を使う。fixture の合計をこの範囲に置く）。索引の写しの確保と組の確認も `B` で判定される（TestCase）。(b) 記録が無い時は渡した値で判定され、記録は書かれない。(c) `Inspect().BudgetBytes` は記録の値（無ければ null）。(d) `Evict(target)` は記録に依らず `target` まで回収する。(e) SampleGame: 記録が無い → host の宣言が設定の値を `SetBudget` する。記録が設定と違う → host の宣言の結果に警告の 1 行（両方の値を含む）が載り、記録は変わらない。Content Delivery の窓の保存は、予算の欄を変えた時だけ `SetBudget` を呼ぶ（他の欄だけを変えた保存は呼ばない） |
| AC13 | S8 | SampleGame の host（store を port で差し替える）: (a) pin がある選択の評価 → 持ち主の選択の根が pin の revision と digest になる。(b) pin が無く、選んだ base の記録がある → 記録の revision と digest。(c) どちらも無い → 選択の根を外す。(d) 取得が組を取れて `SaveSelection` が走った後 → (a)〜(c) と同じ規則で宣言し直される（pin が無ければ、その base が選択の根になる）。(e) content の候補で入った Play の観測が `EnteredPlay` のまま終わる → 起動の根が、その候補の revision と digest になり、record の bootstrap の単位の名前が `MarkLaunched` に渡る。`StartupFailed`・`Blocked` で終わる・候補を選ばなかった Play（経路 Source、素通り）→ `MarkLaunched` を呼ばない。(f) 根の書き込みが `Busy`・`RecordUnreadable` を返す・store が投げる → 選択の評価と Play の入口は今どおりの結果を返す。(g) 持ち主の名前は A1-20 の正規化の表（大小文字、`\` と `/`、末尾の区切りが違う同じ path → 同じ名前。別の path → 違う名前）に合う。(h) cache root に `installed/` が無い時、選択の評価は宣言を飛ばし、cache root を作らない |
| AC14 | S9 | SampleGame の合間の回収: (a) Editor の session で 1 回だけ走る（domain reload の後の 2 回目の呼び出しは何もしない）。(b) cache root に `installed/` が無ければ何もせず、作らない。(c) transaction が取れない（`Busy`）時は飛ばして投げない。(d) 予算の記録が在る時だけ、その値まで `Evict` する（無ければ片付けだけ）。(e) batch mode（port の `isBatchMode` が真）では何もしない。(f) `Evict` の前に、選択の評価と同じ宣言をする: 期限の切れたこの checkout の pin の revision が、宣言の後の `Evict` で残る。(g) `Evict` が `BudgetUnsatisfied` で終わっても投げない（根だけで予算を超える cache）。(h) 宣言が `Busy`・`RecordUnreadable` を返す・投げる時、`Evict` を呼ばない（port の store は `Evict` を受け付ける状態にしておき、呼ばれない事と、期限の切れた pin の revision が残る事を見る）。log に見送りの理由が出る。(i) 「1 回」は試行の 1 回である: 見送った session は、domain reload の後にもう一度試さない（次の Editor の起動で試す） |
| AC15 | S10 | `Inspect` の entry が分類（投機・利用済み）、根の持ち主の列、利用の順、最後に使った時刻を返し、snapshot が、記録に在る根の一覧（持ち主・種別・contentSet・revision・digest・最後の活動・期限・有効か）、`BudgetBytes`、`ReclaimableBytes`（§2.1 の回収できる量。AC7 (d) の fixture で、写しを含む値に合う）を返す。`Evict(target)` の削除の結果の `Reason` が、消した entry の分類を含む |
| AC16 | I1・I2 | `Evict(0)` は、有効な根が守る entry と lease を持つ entry を残し、他の正常な entry を全て消してから `BudgetUnsatisfied`（`CapacityHolders` に残した物）を返す。残す物が無ければ成功する。索引の写しと単位の記録の写しの確保（`WriteRevisionIndex`・`WriteUnitRecords`）も根を守る |
| AC17 | D-2 の置き換え | 供給: (a) 同じ session の先読みが入れた単位は、要求の組の確保で利用済みより先に消える（今の test の期待のまま）。(b) 要求の組が投機の単位を含む時、その単位は組の保護の列で守られ、取得が着いた時に利用済みになる。(c) 先読みの失敗・停止は要求を失敗させない（既存の test のまま）。(d) 供給は投機の列と取得の順の列を memory に持たない（GO 候補の head の `unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/` に、`_speculative`・`_acquireOrder`・`reclaimFirst`・`acquireOrder`・`ReclaimFirstRevisions`・`AcquireOrderRevisions` の検索の該当が 0 件） |
| AC18 | S11（実機） | §5 の検証経路の case F |

### 2.4 ここでは答えない問いと所有する後続スライス

| 問い | 所有 |
|---|---|
| 検証の省略（指紋）と、確保のたびの木の走査の費用 | `CONTENT_CACHE_STRATEGY.md` §6.1 の S4-3c-4 |
| cache root の lock を狭める、別の process との競り、走っている先読みを要求で止める、合間の回収を background へ移す | `PLAY_CONTENT_RESOLUTION_PROGRAM.md` §8 の S4-4b-10 の前提の行 |
| 観測の UI、`Evict`・`Clear`・`Verify`・予算・根の解除の menu、entry が使用中かの表示 | 同 S5 |
| Player の根の持ち主と、Player での回収の時点 | 同 S4-5 |
| 古い版の OSM の checkout が同じ cache root を使う時、その process は根を読まずに `installedUtc` の順で消す | 所有なし（保証しないことに書く。版をまたぐ共有の契約は program の U11 へ入力として送る） |
| head を追う取得で、取得の成功から選択の根を書くまでの窓（別の process の確保がその間に走る） | S4-4b-10 の前提の行（別の process との競りと同じ窓） |
| 取得も起動の成功も経ない利用（失敗で終わった Play、Play の外の登録）で、entry の利用の順を進めること | S5（観測で順が合わないと分かった時の入力） |
| 根の記録を持ち主ごとの file にして lock を取らずに書く形（別の checkout の取得中でも根が書ける。A2 の代替構成の案） | S4-4b-10 の前提の行（lock を狭める時の入力。今は Play の入口の `Inspect` が同じ lock で `Busy` になるので、根の書き込みだけを外しても入口は変わらない） |
| content hash による共有、複数の contentSet を別々の revision で重ねる入口 | owner の未決定（`CONTENT_CACHE_STRATEGY.md` §3.2） |

- スライス分割の判断: 分割しない。検討の契機は「独立した変更理由の混在」（保持の順、予算の置き場、合間の回収の時点）である。予算（S7）と合間の回収（S9）は、保持の順と変わる理由が違うが、どちらも小さく（予算は記録 1 つ・公開の口 1 つ・`MakeRoom` の 1 か所、合間の回収は host の 1 つの呼び出し）、このスライスが足す `control/` の記録の読みの形をそのまま使い、offline の test で閉じる。別のスライスにすると、Phase A〜D の 1 巡が、それぞれ数十行の変更のために要る。実機で独立に失敗しうる未知は case F の 2 つの操作（probe による詰め物の install、取得元を止めた Play）で、どちらも保持の問いの同じ筋の中にあり、不成立の時の形を §5 に決めた。上位の計画の割り当て（§4 の表、§8 の S4-3c-3 の 4・13）は変えない。
- 判定定義: **GO** = AC1〜AC18 が全て成立（§5 の表の test が全て XML に在って `Passed`、誤った実装の patch が全て名指しの test を赤にする、実機の case F の観測が全て合う）。**NO-GO** = 受け入れ条件に反する観測が 1 つでも在る（test の `Failed`、誤った実装の patch が名指しの TestCase を赤にしない、実機の観測の不一致）。**判定不能** = 反する観測は無いが、要る証拠が揃わない（test が XML に無い・`Inconclusive`・`Ignored`、patch の run が §5 の「殺した」の条件を満たさない、実機の run が §5 の「不成立」に当たる）。判定不能は GO でも NO-GO でもなく、証拠を取り直すまで判定を出さない。失敗を判定不能に落とさない: どの観測がどれに当たるかは §5 が決め、C はその場で分類を変えない。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし
- 未決事項: なし

### 2.5 担当が決めた設計（A1）

- **A1-1 記録は 3 つに分ける。** `roots.json`（書き手は host の宣言）、`usage.json`（書き手は取得）、`budget.json`（書き手は明示の設定）。書き手と、読めない時の規則（I4）が違うので 1 つにしない。3 つとも読み手は S4-3c-2 の A1-8 の形（親の列挙で在否を確かめ、投げずに正常・確定した破損・判定できない・別の版を返す）で、今の `ReadPinFile`・`ReadLastSweepFile` と合わせて 1 つの読みの関数にまとめる。確定した破損と一時 file は片付けの (5) が消す。
- **A1-2 `known-good.json` と `MarkKnownGood` を置き換える。** `MarkKnownGood` を削除し、`known-good.json` の名前を「この版が退役させた名前」として片付けの (5) が消す（製品の書き手が無かったので、失う保護の意思は無い）。置き換えであり、参照 0 を理由にした削除ではない（A0 の §3.2・§6.3 の決定）。
- **A1-3 根の公開の口。** `ContentCacheStore` に `DeclareSelection(owner, contentSet, root?, lifetime)`（その持ち主・contentSet の選択の根を置き換える。null で外す）、`MarkLaunched(owner, root, lifetime)`（起動の根を置き換える）、`ReleaseOwner(owner)` を足す。`MarkLaunched` は起動に使った単位の名前の列（省略できる）を受け取り、その名前を起動の根の行に書く（名指し。根と同じ 1 回の置き換えで書かれ、分類に依らず守る。I7）。続けて、根の revision の entry（目的 build の entry と、渡された単位）を利用済みにして番号を進める（A1-7。`usage.json` の別の書き込みで、失敗しても戻り値は `Written` のまま、名指しが守る）。3 つとも持ち主の最後の活動を今の時刻にし（null の宣言も活動である）、未来の最後の活動を今の時刻へ丸め、期限の 2 倍を過ぎた持ち主を記録から落とす（期限が切れただけの持ち主は、観測のために残す。持ち主の数は checkout の数で、落とす規則は記録が増え続けないためだけにある）。戻り値は `Written`・`RecordUnreadable`・`Busy` で、引数の誤り以外では投げない（I4）。読めない記録（判定できない・別の版）は、どの口も上書きしない。根は検証しない（cache に無い revision を指してよい。全 hash を走らせない）。持ち主の名前は空でなく改行を含まない文字列で、それ以外の検査をしない（path の文字を拒まない）。
- **A1-4 根の照合。** 根は形を持たず、名前が revision と同じ entry を receipt の digest で、名前が `<revision>.u.` で始まる entry を前置だけで照合する（両方を守る）。照合は根の contentSet の中で行い、確保の要求の contentSet に依らない（今の保護の key は要求と同じ contentSet の物だけなので、根の保護はそれと別に全ての contentSet について作る）。単位で digest を照合しないのは、索引の写しを読んで hash する費用を確保のたびに払わないためで、同じ名前で中身の違う単位の revision（identity の衝突）を守りすぎる側にだけ外れる。根の digest は記録に残す（観測と、後で照合を締める時のため）。
- **A1-5 期限は持ち主の活動から数え、壁時計を使う。** 順には時計を使わない（A1-6）。時計が要るのは期限（日の粒度）だけで、逆行は「有効」に倒す。
- **A1-6 利用の順は cache root の通し番号にする。** A0 の K4（壁時計の逆行・同値）は、順を時計から切り離して閉じる。`usage.json` が次の番号を持ち、transaction の中で進める。最後に使った時刻も記録するが、観測（S5 の表示）にだけ使う。供給の `_acquireOrder`（session の中の論理の順）は、これが Play と process をまたいで同じ役を果たすので無くす。
- **A1-7 利用を記録する時点は、取得が entry に着いた時だけにする。** 要求の取得が着いた時（installer の公開、再利用の枝、到着点の観測が正常と判定した時）に利用済みと新しい番号を書き、先読みの取得は公開した時だけ投機と番号を書く。1 回の要求の取得で番号が 2 回以上進んでもよい（順だけを使う）。登録の前の検証（取得を経ない Play）では記録しない: 登録の経路に cache の書き込みと transaction の取得を足さないためである。その代わりに、host が起動の成功を書く時（`MarkLaunched`。登録の経路の外の 1 回の transaction）に、起動に使った entry を利用済みにして番号を進める。これが無いと、前の session の先読みが入れた単位が、次の Play で取得を経ずに bootstrap の組として登録された時に投機のまま残り、根が守らず（根は投機を守らない）、毎回使う単位が最初に消える。失敗で終わった Play の利用は記録されない（§2.4）。
  - 到着点の観測（`ContentAcquisition.ObserveArrival` → `JudgeInstalled`）は読み取りの口で、自分の transaction を閉じてから戻る。利用の記録は、別に transaction を取る internal の口（`NoteArrival(contentSet, 名前, receipt の時刻, 意図)`）で書き、`JudgeInstalled` に書き込みを足さない。2 つの transaction の間に entry が取り直されても、A1-8 の印で無害になる。この書き込みの `Busy`・失敗は取得の結果を変えない（I4）。
- **A1-8 行の同定は install の時刻の印で行う。** `usage.json` の行は contentSet・entry の名前・receipt の `installedUtc` を持ち、receipt と印が合わない行は読まない（I6 の「取り直した entry は古い分類を引き継がない」を、記録の書き込みが失敗しても保つ）。installed に無い entry の行と印の合わない行は、容量の確保が snapshot を取った後に落とす。entry を回収・隔離する時は、同じ transaction でその行も消す（失敗しても削除は進める）。印は壁時計の文字列（100 ns の粒度）なので、同じ文字列での取り直しを別の個体と見分けられない。これが起きるのは、行を消す書き込みと公開の時の書き込みが続けて失敗し、かつ時計の逆行で同じ値が出た時だけである。公開ごとの識別子を receipt に足せば閉じるが、receipt は欄の集合を検査する形式（`ContentDeliveryFiles.cs:106`）で、足すと古い版の cache との互換の規則が要る。このスライスでは保証を限定し（13 章の「保証しないこと」に書く。限界の振る舞いそのものは test で固定しない）、形式の変更は検証の省略（S4-3c-4。同じ receipt に指紋の欄を足す検討をする）へ入力として送る。
- **A1-9 投機から利用済みへ移す時点は、要求の取得が着いた時にする。** 今の `_speculative` を外す規則（取得に着いた単位は、組の成否に依らず、もう先読みの物でない）と同じで、登録の成功を待たない。
- **A1-10 取得の意図を 1 つの internal の値にする。** `ContentAcquisitionRequest`・`ContentInstallRequest` の internal の `Evict`・`ReclaimFirstRevisions`・`AcquireOrderRevisions` を、internal の `Intent`（`Demand`・`Speculative`。既定は `Demand`）に置き換える。installed を変えてよいか（今の `Evict`）は `Intent == Demand` から導く。`EnsureCapacityUnsafe` と `MakeRoom` の `reclaimFirst`・`acquireOrder` の引数を無くす。
- **A1-11 入るかの確認は、新しい bytes を予約する確保にだけ置く。** `MakeRoom` の追い出しの loop の前（片付けの後）に、要求の bytes が 0 より大きい時だけ、「使用量 + 要求の bytes − 回収できる量（§2.1）> 予算」なら追い出さずに失敗する。`Evict`（要求の bytes が 0）には掛けない: 掛けると、候補にならない bytes（根の entry、別の版の entry、候補でない revision の写し）が少しでも在る cache で、`Evict` が 1 件も消さなくなる。
  - 単位の組の確認は、store の internal の口（`CheckDemandFits(contentSet, bytes, 保護の名前)`）で行う。自分の transaction を取り、要求の確保と同じ片付けを走らせ（`last-sweep.json` は今どおり書かれる）、同じ式で確かめて、追い出さずに戻る。`ContentUnitAcquisition.AcquireUnitsAsync` が、要求の取得の時だけ、最初の単位の前に 1 回呼ぶ（公開の組の取得と供給の要求の両方がここを通る）。予約する bytes が 0（組が全て正常に installed）なら確認は拒まない。確認の失敗は例外を漏らさない。base の結果の型（`UnitRun`・`ContentUnitAcquisitionResult`。`ContentUnitAcquisition.cs:127`〜`:145`）は、単位の結果の外に失敗を運ぶ欄を持たないので、公開の欄を足す（A1-12）。状態は既存の `UnitFailed`（`Units` は 0 件、`Reason` に `BudgetUnsatisfied`）で、enum の値は足さない。
  - 組の bytes は下限で、store が片付けの後の状態から数える。呼び手は、組の単位（identity・manifest の digest・target・`ContentBytes`）と、索引の写しを置くならその bytes（公開の組の取得 `AcquireAsync` は索引の bytes、供給の要求 `AcquireLeasedAsync` は写しを置かないので null）を渡す。store は、単位を `ReadUnitStates` と同じ規則（receipt の digest と target が索引と合う。`ContentCacheStore.Units.cs:55`〜`:70`）で「正常に installed」かを数え、索引の予約を `WriteRevisionIndex` と同じ規則（同じ bytes の写しが在れば 0、無い・違う bytes なら全ての bytes。`:31`〜`:48`）で数える。片付けで最後の単位が隔離されて写しが消えた時（`:160`〜`:173`）は、消えた後の状態で数えるので予約が要る。名前が同じで digest の違う entry（identity の衝突）の扱いは、今の失敗の契約のまま変えない（確認は「installed でない」に数えるだけである）。単位ごとの manifest・receipt・marker と単位の記録の写しは取る前に分からないので入れない。下限を通って上乗せで足りない組は、I3 の形で途中で失敗する（I2 の外として明記した）。A0 の §3.4 の「写しと staging の予約を含む」からの変更で、理由は上乗せが取る前に分からない事である。
- **A1-12 容量の持ち主は失敗の `Data` と、取得の結果の公開の欄に入れる。** 公開の欄は `ContentAcquisitionResult.CapacityHolders`・`ContentUnitAcquisitionResult.CapacityHolders`・`ContentUnitSupplyException.CapacityHolders`（どれも追加だけで、既定は空。既存の欄と enum を変えない）で、利用者 (d) が「なぜ入らないか」を例外の `Data` を掘らずに読める。この公開面の追加は、この計画の凍結が承認する。 `BudgetUnsatisfied` の失敗に、今の `DeletionResults` と同じ形で `CapacityHolders`（種別（根・今回の対象と保護・消せなかった物）、contentSet、名前、bytes、根の持ち主の列）を入れる。
- **A1-13 store に時計の口を足す。** internal の `UtcNow`（既定は `DateTime.UtcNow`）。期限と最後に使った時刻が読む。test が進める（`MoveDirectory` と同じ形の差し替え）。
- **A1-14 予算は記録が在れば記録の値。Framework は自分では書かない。** `SetBudget(bytes)` が `budget.json` を書き、`MakeRoom` は記録が正常に読めた時だけその値を使う。記録が無い時は渡された値を使う（既存の呼び手と test の答えを変えない）。「最初の確保が渡された値を記録する」形は採らない: 既存の test の多くが同じ root に違う予算を続けて渡しており、暗黙の書き込みは Framework の全ての確保の答えを変える。記録を最初に書くのは host である（S7）。違う値の検出は、`Inspect().BudgetBytes` と host の設定の比較で host が行い、利用者に知らせる。`Evict(target)` の `target` は明示の目標で、記録に依らない。manifest の事前の判定（`ContentManifestValidation.cs:169` の `total > request.DiskBudgetBytes`）は呼び手の値を見ているので、合計と予算の比較を manifest の検査から外し、installer の確保（`MakeRoom` の確認。実効の予算を使う）に任せる。`DiskBudgetBytes <= 0` の検査は残す。失敗の種別（`BudgetUnsatisfied`）と `requiredBytes`・`availableBytes` は変えない。`SetBudget` の戻り値は根の口と同じ 3 つで、判定できない・別の版の `budget.json` を上書きしない。
- **A1-15 `Evict` の名前は変えない。** A0 が `Trim` と呼んだ操作は、今の `Evict(target)` に新しい順と根を当てた物である。呼び手（test を含む）の多さに対して名前を変える利得が無い。S5 の menu の語は S5 が決める。
- **A1-16 合間の回収は、Editor の起動の後に main thread で 1 回、同期で呼ぶ。** background で走らせると、その間に押した Play の取得と候補の選択が `Busy` で失敗する（lock を待たない今の規則）。main thread の同期なら、同じ Editor の中では Play と重ならない。所要は片付けと木の走査（hash しない）で、値を log の 1 行に出す（S4-3c-4 の測定の入力）。別の Editor が握っていれば飛ばす。batch mode（test の実行・build）では呼ばない: cache root の既定は user ごとに 1 つ（`VerifyPlayLauncher.cs:238`〜`:241`）で、batch の Unity の起動が開発者の cache に回収を掛ける事になる（既存の入口も batch mode を除く。`PlayEntryInterceptor.cs:270`）。`Evict` の前に、選択の評価と同じ宣言（A1-17 (1)）をする: しばらく開かなかった checkout の根は期限が切れているので、宣言の前に回収すると、戻ってきた本人の起動が自分の pin の revision を消す。`Evict` は、この宣言が `Written` を返した時だけ呼ぶ: 宣言が `Busy`・`RecordUnreadable`・失敗の時は、期限の切れた自分の根が戻っていないので、その回の回収を見送って理由を log に出す（Play の入口は、今どおり宣言の失敗で止めない。見送るのは自動の回収だけである）。SessionState の印は試行で立てる（見送った session はもう試さず、次の Editor の起動で試す）。`Evict` の `BudgetUnsatisfied`（根だけで予算を超える）は log の 1 行にして投げない。撤去の条件: lock を狭める行が、合間の回収を止められる・待たせない形にした時に background へ移す。
- **A1-17 host が根を書く時点。**
  - (1) 選択の評価（Play の押下の候補の選択と、取得の開始の snapshot）のたびに、pin が在れば pin、無ければ選んだ base の記録、どちらも無ければ null を選択の根として宣言する（pin は取得の前に書かれるので、まだ cache に無い revision を指す）。cache root に `installed/` が無い時は飛ばす（宣言は lock のために `control/` を作る。今の候補の選択は、未作成の root を探索のためだけに作らない。`PlayEntryCandidates.cs:65`）。その時の対象は取得の保護の key が守り、(2) が根を書く。
  - (2) 取得が組を取れて `SaveSelection` が走った直後に、(1) と同じ規則で宣言し直す（pin が無ければ、選んだ base が根になる。head を追う取得は対象が取得の中で決まるので、根は取得の成功の後になる。取得の終わりから根を書くまでの窓は §2.4 に送る）。
  - (3) 起動の根は、content の候補を選んだ Play の観測が `EnteredPlay` のまま終わった時だけ書く（`MarkEnteredPlay` の時点では、観測の窓の中の失敗がまだ分からない。経路 Source と素通りの Play は revision を持たない。`PlayEntryRecord.cs:517`〜`:518`）。呼ぶ場所は `PlayEntryInterceptor` の EnteredEditMode の処理（`PlayEntryInterceptor.cs:211`〜`:215`）で、`StopObserving` の直後である。`PlayEntryRecord` は値を返すだけで、cache を書かない（観測の record と cache の I/O を混ぜない）。照合に要る digest は record に無い（今の record は revision・contentForm と、単位の候補の `indexSha256` だけを持つ。`PlayEntryRecord.cs:153`〜`:191`）ので、候補を選んだ時に、候補の digest（単位なら索引の digest、目的 build なら receipt の manifest の digest）を record の欄に足す。`MarkLaunched` には、record の bootstrap の単位の名前を渡す（A1-7）。
  - (4) 予算の種と照合は (1) の宣言と同じ呼び出しで行い、結果（書いた・違う時の警告の 1 行）を戻り値で返す。入口と取得が、その 1 行を今の警告の列に足す。`PlayEntryCandidates` は保持を知らないまま変えない（I5 の対象の module に保持への依存を入れない）。
- **A1-18 host の置き場。** SampleGame の `DependOnAll/Editor/Build/` に 1 つの file（`ContentRetentionHost`）を足し、持ち主の名前・根の宣言・起動の根・合間の回収・予算の照合を置く。入口（`PlayEntryInterceptor`）・取得（`ContentAcquireLauncher`）・窓（`ContentDeliveryWindow`）は、それを 1 行で呼ぶ。根を書く時点・合間の回収・予算の照合は変わる理由が違うが、どれも「この checkout が cache root に何を宣言するか」の 1 つの責務で、同じ入力（持ち主の名前、cache root、pin と選んだ base の読み）を使い、合わせて 200 行に満たないので 1 つの file に置く。Framework の Editor adapter には置かない: cache root の場所を決めるのは host で、Framework の Editor の側に cache root を知る code が無い。
- **A1-19 13 章の先読みの保証を置き換える（D-2）。** 「先読みが要求を悪くしない範囲」の、先読みの無い時と同じであることの保証（と、その前提の列）を外し、次の 4 つにする: (a) 先読みは installed の content を消さない。(b) 要求の確保は、投機の entry を、利用済み・根の entry より先に回収する（組の自分の単位を除く）。(c) 投機の entry の回収が拒まれた時に代わりに消えうるのは、根でも使用中でもない entry だけである。(d) 先読みの失敗・停止は要求を失敗させない。あわせて「cache は巻き戻さない」（I3）と、組の確認（I2）を書く。
- **A1-20 持ち主の名前の正規化。** SampleGame の持ち主の名前は、project の root の絶対 path を、区切りを `/` に揃え、末尾の区切りを除き、小文字（invariant）にした文字列である。実機の driver は同じ規則を自分で適用して期待を作る（製品の method を呼ばない）。

### 2.6 異常の検出と正常の識別（答え分け）

判定 C が、誤った実装を GO にしないための対応。観測は全て `Inspect`・削除の結果・失敗の `Data`・`installed/` と `control/` の file の在否と bytes で、製品の method で期待を算出しない（期待は fixture が入れた順と大きさから手で決まる）。

| 誤り | 今の観測で GO になるか | 落とす AC |
|---|---|---|
| 根を保護に足さない | AC1 が落ちる | AC1 |
| 単位の根を名前の完全一致で照合する | AC1 (c) | AC1 |
| 目的 build の根の digest を見ない | AC1 (d) | AC1 |
| 投機の印を memory にだけ持つ | 同じ session の test（AC17 (a)）は通る。session をまたぐ AC3 が落とす | AC3 |
| 根が投機の単位も守る | AC3 (b) | AC3 |
| 既に在る entry への要求で順を進めない | AC4 (a) | AC4 |
| 根を候補の最後に置く（除かない） | AC1 は通りうる（先に他が消えて足りる）。AC7 (a)・AC4 (e) が落とす | AC7 |
| 期限を適用しない／最初の宣言から数える／逆行で外す | AC5 (a)／(b)／(c) | AC5 |
| 持ち主を見ずに contentSet だけで根を置き換える | AC6 (a) | AC6 |
| 選択の根を足すだけで古い物を外さない | AC6 (b) | AC6 |
| 入るかの確認を置かない（消してから失敗する） | AC7 (b) | AC7 |
| 組の確認を最初の単位の bytes だけで行う | AC7 (c) | AC7 |
| 途中で失敗した組が、入った単位を消して巻き戻す | AC8 | AC8 |
| 読めない根の記録を空の保護と読む | AC9 (c) | AC9 |
| 利用の記録の読み・書きの失敗を取得の失敗にする | AC9 (a)(e) | AC9 |
| 候補の選択が根へ切り替える | AC10 | AC10 |
| 先読みの `AlreadyInstalled` で投機と書く | AC11 (a) | AC11 |
| 取り直しで古い行の分類を引き継ぐ | AC11 (b)(c)(d) | AC11 |
| 予算の記録が在っても渡された値を使う | AC12 (a) | AC12 |
| host が違う予算を見つけた時に記録を書き換える | AC12 (e) | AC12 |
| 起動の根を `EnteredPlayMode` の時点で書く | AC13 (e) | AC13 |
| 合間の回収が domain reload のたびに走る | AC14 (a) | AC14 |
| 根が、要求と同じ contentSet の確保でしか効かない | AC1 (a)〜(d) は 1 つの contentSet で閉じるので通る。AC1 (e) が落とす | AC1 |
| 入るかの確認を `Evict` にも掛ける | AC16（根が在ると 1 件も消えない） | AC16 |
| 回収できる量に写しを数えない | AC7 (d) | AC7 |
| 組の確認を片付けの前の使用量で行う | AC7 (e) | AC7 |
| 組の確認を公開の組の取得にだけ置く | AC7 (c) の供給の TestCase | AC7 |
| 番号を store の instance ごとに 1 から始める | AC4 (a) の新しい store | AC4 |
| 期限を持ち主ごとに持たず固定の 14 日にする／書いた人の期限で他の持ち主を判定する | AC5 (e) | AC5 |
| 逆行を絶対値で判定する（大きく戻すと外れる） | AC5 (c) の 20 日 | AC5 |
| 未来の最後の活動を丸めない | AC5 (f) | AC5 |
| 起動に使った投機の単位を利用済みにしない | AC3 (c) | AC3 |
| 記録が読めない時に `Inspect` が投げる | AC9 (g) | AC9 |
| 利用の記録の失敗を、到着点・先読みの公開の枝では吸収しない | AC9 (e) | AC9 |
| `ReleaseOwner`・`SetBudget` が読めない記録を上書きする | AC9 (c)(d) | AC9 |
| 宣言・`MarkLaunched` が、持ち主の全ての contentSet の根を置き換える | AC6 (f) | AC6 |
| 持ち主の名前を path の segment として検査して拒む | AC6 (g) | AC6 |
| manifest の事前の判定が呼び手の予算を使い続ける | AC12 (a) の「合計 > 渡した値、合計 < B」 | AC12 |
| 窓のどの保存でも `SetBudget` する（別の checkout の値を黙って上書きする） | AC12 (e) | AC12 |
| 合間の回収が batch mode で走る／宣言の前に回収する／`BudgetUnsatisfied` を投げる | AC14 (e)／(f)／(g) | AC14 |
| 選択の宣言が cache root を作る | AC13 (h) | AC13 |
| `MarkLaunched` が単位の名前を `usage.json` にだけ書く（根の行に名指ししない） | 書き込みが両方成功する AC3 (c) は通る。AC3 (d) が落とす | AC3 |
| 利用の記録の失敗を結果に出さない | AC9 (e) は戻り値だけなので通る。AC9 (h) が落とす | AC9 |
| 合間の回収が、宣言の失敗の後に `Evict` する | AC14 (f) は順しか見ないので通る。AC14 (h) が落とす | AC14 |
| 組の下限に、供給の要求でも索引の bytes を足す／公開の組の取得で足さない | AC7 (h) | AC7 |
| 予約が 0 の組を、予算超過の cache で拒む | AC7 (f) | AC7 |
| entry を消す時に行を残す | AC11 (f) | AC11 |
| 起動の根が、名指しでなく投機の単位を全て守る | AC3 (d) の `u` だけを見れば通る。名指しされない `v` が消える事が落とす | AC3 |
| 組の確認が、bytes の違う既存の写しを「在る」として予約 0 と数える／片付けで写しが消えた後を数えない | AC7 (g2)／(g3) | AC7 |
| 組の確認が、単位を名前の在否で数える | AC7 (i) | AC7 |
| 確認の失敗が、供給の入口では構造の無い文だけになる | AC7 (j) | AC7 |
| 効かない失敗の注入で fault の test が緑になる（test の誤り） | 各 fixture が注入の効果を assert する（§5） | — |

## 3. 責務マップ

path は `unity/Assets/OneStarMaker/Scripts/` と `unity/Assets/SampleGame/` からの相対。

| file | 責務 | 変更理由 | 所有・寿命 | 依存 | 公開面 | テスト境界 | 現在行数 → 予想 |
|---|---|---|---|---|---|---|---|
| `Runtime/BuildContent/Distribution/ContentRetentionRecords.cs`（新規） | 3 つの記録の形（serialize する型）と、状態を持たない規則: 記録の値の検査、期限の判定、根と entry の照合、行の印の照合 | 何を根・利用の記録として正しいと読むか | 状態なし（static） | `ContentManifestValidation`、`ContentCacheDamage`（分類） | internal | 一時 directory も Unity の API も使わない純粋な test（値の表） | 0 → 170 |
| `Runtime/BuildContent/Distribution/ContentCacheStore.Retention.cs`（新規、partial） | 記録の読み書き（transaction の中）、`DeclareSelection`・`MarkLaunched`・`ReleaseOwner`・`SetBudget`、利用の記録の書き込み（呼び手が transaction を持つ `NoteUseUnsafe` と、自分で取る `NoteArrival`）、行の掃除 | 保持の記録をいつ・どう書くか | cache root（store の `_root`）。transaction の中だけ | `ContentRetentionRecords`、`ReplaceControlFile` | public: 上の 4 つの口。internal: `NoteUseUnsafe`・`NoteArrival` | 一時 directory の EditMode test | 0 → 280 |
| `Runtime/BuildContent/Distribution/ContentRetentionTypes.cs`（新規） | 保持の公開の型: `ContentRetentionRoot`、`ContentRootWriteStatus`、`ContentRetentionClass`、`ContentCapacityHolder`、`ContentCacheRootInfo` | 公開の値の形 | 値（不変） | — | public | 上の test が値を読む | 0 → 110 |
| `Runtime/BuildContent/Distribution/ContentEvictionPolicy.cs` | 候補の順（投機 → 利用済み、利用の順）と、回収の候補・回収できる量の算出 | 何を先に消すか | 状態なし | `ContentCacheEntry`、分類と順の値 | internal | 純粋な test（順の表） | 32 → 80 |
| `Runtime/BuildContent/Distribution/ContentCacheStore.cs` | 容量の確保（`MakeRoom`: 記録を読む、保護を作る、入るかの確認、追い出し）、組の確認の口（`CheckDemandFits`。自分の transaction、片付け、確認、追い出さない）、観測（`Inspect` の欄） | 容量の確保の規則と観測の値 | 同上 | 上の 3 つ | `ContentCacheEntry`（`Class`・`RootOwners`・`UseOrder`・`LastUsedUtc`）、`ContentCacheSnapshot`（`Roots`・`BudgetBytes`・`ReclaimableBytes`）。`MarkKnownGood` を削除。`KnownGoodFile` と `ReadPinFile` を Retention へ移して置き換える。internal: `CheckDemandFits` | 同上 | 554 → 560 |
| `Runtime/BuildContent/Distribution/ContentCacheStore.Sweep.cs` | 片付けの (5) が 3 つの記録と退役した名前を扱う。記録の読みの共通の関数 | 記録の名前の追加 | 同上 | `ContentCacheDamage` | internal | 既存の `ContentCacheSweepTests` | 596 → 610 |
| `Runtime/BuildContent/Distribution/ContentCacheDamage.cs` | `control/` の名前の分類に 3 つの記録と退役した名前 | 同上 | 状態なし | — | internal | `ContentCacheDamageTests` | 184 → 195 |
| `Runtime/BuildContent/Distribution/ContentInstaller.cs` | 公開と再利用の枝で利用を記録する呼び出し。意図から installed を変えてよいかを導く | 取得の意図の受け渡し | 1 回の呼び出し | store の `NoteUseUnsafe` | 変えない | 既存の `ContentInstallerTests` | 207 → 215 |
| `Runtime/BuildContent/Distribution/ContentAcquisition.cs`・`ContentAcquisitionTypes.cs`・`ContentTransportManifest.cs`・`ContentAcquisitionRules.cs` | internal の `Intent`（A1-10）。到着点の観測の後に `NoteArrival` を呼ぶ。`ContentAcquisitionRules.ForArrival(observation, bool evict)` と `ContentAcquisitionRequest.Evict` への cref（`ContentAcquisitionRules.cs:84`〜`:88`）を意図に置き換える | 同上 | 1 回の取得 | — | internal の欄の置き換えだけ（public の型と欄は変えない） | 既存の `ContentAcquisitionTests` | 384 → 392、213 → 205、240 → 236、— → ±0 |
| `Runtime/BuildContent/Distribution/ContentManifestValidation.cs` | 合計と予算の比較（`:169` の `total > request.DiskBudgetBytes`）を外す（A1-14。`<= 0` の検査は残す） | 実効の予算の置き場 | 状態なし | — | internal | `ContentCacheBudgetTests`、既存の manifest の test | −1 行 |
| `Runtime/BuildContent/Distribution/ContentUnitAcquisition.cs` | 組の確認（A1-11）の呼び出し（入口ごとに索引の bytes か null を渡す）。確認の失敗を結果へ運ぶ。`evict`・`reclaimFirst`・`acquireOrder` の引数を意図 1 つに置き換える | 組の確保の規則 | 1 回の組 | store の確認の口 | public: `ContentUnitAcquisitionResult.CapacityHolders`（追加）。`ContentAcquisitionTypes.cs` の `ContentAcquisitionResult.CapacityHolders`（追加）と internal の「利用の記録に失敗した」の欄 | `ContentUnitAcquisitionTests` | 639 → 640 |
| `Runtime/BuildContent/ContentUnitSupply.cs` | `_speculative`・`_acquireOrder`・`_nextAcquireOrder` と、それを渡す code を削る。先読みは `Speculative`、要求は `Demand` を渡す。組の記録が利用の記録の成否を数え、`ContentUnitSupplyRecords.cs` の終わりの log の行の末尾（`failure=` の前）に `usageRecord=` の欄を足す（書式は照合の script の入力なので、欄の追加を 13 章の log の書式の節にも書く）。失敗の例外が `CapacityHolders` を運ぶ | 投機の印と順の置き場の移動、保証の劣化の通知 | 供給の寿命 | — | public: `ContentUnitSupplyException.CapacityHolders`（追加） | `ContentUnitPrefetch*` の test | 712 → 680 |
| `SampleGame/DependOnAll/Editor/Build/ContentRetentionHost.cs`（新規） | 持ち主の名前（A1-20）、選択の根と起動の根の宣言、合間の回収、予算の種・照合と警告の 1 行（A1-16〜A1-18） | host が cache root に何を宣言するか | Editor の session。状態は SessionState の 1 つの印（合間の回収を 1 回にする） | `ContentCacheStore`、`ContentPinRead`、`ContentBaseSelectionRead`、`ContentAcquireSettings`・`ContentDeliveryWindow.Settings`（cache root と予算）、`PlayEntryRecord` の値（revision・digest・bootstrap の単位） | internal | store・batch mode の判定・SessionState を port で差し替える EditMode test | 0 → 190 |
| `SampleGame/DependOnAll/Editor/Build/PlayEntryInterceptor.cs`・`ContentAcquireLauncher.cs`・`ContentDeliveryWindow.cs` | host の関数を呼ぶ 1 行ずつ（選択の評価、`SaveSelection` の後、EnteredEditMode の `StopObserving` の直後）。host の警告の 1 行を今の警告の列に足す。窓は予算の欄を変えた保存で `SetBudget` する | 呼ぶ時点 | — | `ContentRetentionHost` | internal | 既存の Play の入口の test と AC13 | 379 → 390、約 900 → +6、212 → 225 |
| `SampleGame/DependOnAll/Editor/Build/PlayEntryRecord.cs` | record に候補の digest の欄を足す（SessionState の record の形が変わる。古い形の record は digest が空で、起動の根を書かない）。観測の終わりの値（状態・revision・digest・bootstrap の単位）を返す。cache は書かない | 起動の根に要る値 | Editor の session（SessionState） | — | internal | 既存の `PlayEntryRecord` の test と AC13 (e) | 541 → 555 |
| `SampleGame/DependOnAll/Editor/Verification/SampleGameUnitPlayProbe.cs` | 実機の case F の操作: 詰め物の revision を Framework の installer で入れる、取得元の directory を退避する、`Inspect` と `roots.json` を JSON で書き出す | 検証の操作と観測 | Editor の検証の間 | Framework の installer | internal（eval から呼ぶ） | 実機の case だけ | 既に閾値を超える（587）→ +100 |
| `tools/s43c3-cache-retention.ps1`（新規） | 実機の case F の driver | 検証の手順 | run | `tools/Harness/Scenario.psm1` | — | `-DryRun` | 0 → 400（`tools/s43c2-cache-repair.ps1` の写し） |
| `unity/Assets/Docs/Architecture/13-resource-system.md`・`35-declared-play-path.md` | 契約の文 | 契約の変更（実装と一緒に） | — | — | 公開文書 | `docs-audit` | — |

- 行数の警報: `ContentCacheStore.cs`（554）と `ContentCacheStore.Sweep.cs`（596）は既に 500 を超えている。保持の記録の読み書きは、容量の確保・片付けと変わる理由が違う（何を記録するか・いつ書くか）ので、新しい partial（`ContentCacheStore.Retention.cs`）に置く。同じ `_root`・transaction を使い、所有と寿命が同じなので別の class にはしない（`Units`・`Sweep`・`Maintenance` の前例）。値の規則（期限・照合・印）は状態を持たず、file も Unity も無しに表で test できるので、別の static の class（`ContentRetentionRecords`）にする。保持の公開の型は `ContentRetentionTypes.cs` に置き、`ContentCacheStore.cs` を増やさない。`ContentCacheStore.cs` は `MarkKnownGood`・`KnownGoodFile`・`ReadPinFile` が出て、`MakeRoom` の確認・`CheckDemandFits`・`Inspect` の欄が入るので、ほぼ同じ行数に留まる見込みである（超えたら、Phase B は確認と回収できる量の算出を `ContentEvictionPolicy` へ寄せる）。`ContentUnitSupply.cs`（712）は減る。`SampleGameUnitPlayProbe.cs` は検証の操作を足すだけで、変更理由（Play の検証の操作と観測）が既存と同じなので分けない。
- 新しい中核ロジックの単体テスト: 順（`ContentEvictionPolicy`）と記録の規則（`ContentRetentionRecords`）は純粋な関数の表で、記録の読み書きと確保は一時 directory の fixture（`ContentCacheFixture`）で、host は store の port で、Unity の Player も AssetDatabase も使わずに test できる。
- `PlayEntryCandidates.cs` は変えない（I5。diff に出れば違反）。
- 依存: asmdef の参照は足さない（`SampleGame.DependOnAll.Editor` は既に `OneStarMaker.Runtime` を参照し、Runtime の `InternalsVisibleTo` は 2 つの test の asmdef を含む。A2 が確かめた）。Framework は SampleGame を知らず、持ち主の名前の中身を読まない。

## 4. 実装計画

- 変更対象: §3 の表の file と、test（§5）。
- 順序:
  1. `ContentRetentionRecords` と `ContentEvictionPolicy` の順、その純粋な test。
  2. store の時計の口、記録の読みの共通の関数、`ContentCacheStore.Retention.cs`（3 つの記録、公開の口、`NoteUseUnsafe`）、片付けの (5) と名前の分類、`MarkKnownGood` の削除。
  3. `MakeRoom`（記録を読む → 保護 → 候補 → 入るかの確認 → 追い出し）と `Inspect` の欄、`CapacityHolders`。
  4. 取得の意図（A1-10）と、installer・到着点の観測の利用の記録、組の確認（A1-11）。
  5. 供給から `_speculative`・`_acquireOrder` を削る。
  6. SampleGame の `ContentRetentionHost` と、それを呼ぶ 1 行ずつ。
  7. 既存の test の期待の更新（下の表）と新しい test。
  8. 13 章の契約の書き換え: 「DIST transport と disk cache の境界」の known-good の 2 文（`:310`〜`:313`）を根の契約に、「壊れと片付け」の「保護の記録」を `roots.json` に、「単位の追加」の「要求の確保の回収の順」「先読みが要求を悪くしない範囲」「保証しないこと」（`:253`〜`:255`）を A1-19 に、「古い install を消しうる」（`:576`）と「まだ保証しないこと」の cache の項（`:786`）を新しい規則に。§2.4 の「保証しないこと」の項（古い版の checkout、head を追う取得の窓、取得を経ない Play の順、単位の根の守りすぎ、記録を失った間、利用の記録の書き込みに失敗した時の昇格（I7）、同じ時刻の印での取り直し（A1-8））を書く。35 章に host が根を書く時点（A1-17）を書く。
  9. 実機の case F の probe の操作と driver。
- 期待が変わる既存の test:

| test | 今の期待 | 新しい期待 |
|---|---|---|
| `OneStarMaker.Tests.Editor.Build.Units.ContentUnitPrefetchReclaimOrderTests.ALaterReuse_DoesNotRenewTheOrder` | 後の再利用は順を進めない | 要求の取得が着けば順が進む（名前と期待を変える。AC4 (a)） |
| `…ContentUnitPrefetchReclaimOrderTests.PreexistingUnits_AreNotPromoted_AndGoBeforeTheSessionEntries` | session の前からある entry は、この session の entry より先 | 利用の順で並ぶ（記録の無い entry は順 0 で先。この session の要求が着いた entry は後ろ） |
| `…ContentUnitPrefetchReclaimOrderTests` の残りの 4 件 | 供給の memory の列で順を作る | 同じ答えを、cache の記録から読む（期待の値は変えない。`reclaimFirst`・`acquireOrder` を渡す setup を消す） |
| `…ContentUnitPrefetchTests` のうち、先読みの有無で回収する entry が同じであることを比べる test | 先読みの無い時と同じ | A1-19 の (a)〜(d) を確かめる形に書き換える（Phase B が該当の test を列挙して §6 に書く） |
| `OneStarMaker.Tests.BuildContent.Distribution.ContentCacheSweepTests` の `MarkKnownGood` を使う 3 件（`:466`・`:493`・`:522`。`UnreadableKnownGood_ProtectsEveryValidEntry`・`UnreadableKnownGood_IsNotOverwrittenByMarkKnownGood`・`HiddenKnownGood_…`）、`ContentHttpArtifactSourceTests`（`:166`）、`SampleGame.Tests.Editor.Build.BuildContentDirectoryIntegrationTests`（`:395`） | `MarkKnownGood` で保護する | `DeclareSelection` で保護する。読めない記録の 2 件は `roots.json` に対する同じ主張（AC9 (c)）に名前ごと移す |
| `ContentCacheSweepTests.HiddenKnownGood_ProtectsEveryValidEntryAndIsNotOverwritten`（`:516`）と、fixture の `T11BrokenKnownGood`（`:61`・`:184`） | 在るが読めない・壊れた known-good | `roots.json` に対する同じ主張（AC9 (a)(c)）。`known-good.json` 自体は退役した名前として消える（AC9 (f)） |
| `ContentAcquisitionTests.CorruptKnownGood_IsSweptAndTheTargetIsAcquired`（`:212`） | 壊れた known-good が片付けで消える | 壊れた `roots.json` に名前ごと移す（AC9 (a)） |
| `ContentCacheDamageTests`（`:129`。`control/` の名前の分類が `KnownGood`） | known-good の分類 | 3 つの記録と退役した名前の分類 |
| `ContentHttpArtifactSourceTests`（`:160`〜`:185`。known-good の bytes が残る事を assert する） | `MarkKnownGood` の記録が残る | `DeclareSelection` の `roots.json` の bytes が残る |
| test の fixture `ContentCacheFixture.cs:73`（`request.Evict = evict`） | 真偽 | 意図（`Demand`・`Speculative`）を渡す |
| manifest の合計が予算を超える事を manifest の検査で落とす test（在れば。Phase B が検索して §6 に書く） | manifest の検査が `BudgetUnsatisfied` | 同じ種別と値が installer の確保から返る（A1-14） |

  他の既存の test が新しい規則で赤になったら、Phase B は、それが上の表と同じ規則の変更（§2.5 の決定の直接の帰結）かを確かめ、そうなら期待を直して §6 に列挙する。そうでなければ Phase A へ戻す。予算の記録は Framework が自分では書かないので（A1-14）、予算を呼び出しごとに変える既存の test の答えは変わらない。変わったら Phase A へ戻す。
- Phase B から Phase A へ差し戻す条件: §3 に無い公開 API・状態・asmdef の参照が要る。利用の記録を、登録の経路（`ContentRevisionGate`・`ContentDirectorySession`）から書かないと AC が成り立たない。`Inspect` の根の欄を候補の選択が読まないと既存の Play の入口の test が通らない（I5）。入るかの確認が、回収できる量に写しを数えた後も、既存の「回収して入る」取得を拒む（数え方が使用量の数え方とまだ合わない）。manifest の合計と予算の比較を確保へ移すと、既存の test の失敗の種別・値・download の有無が変わる。先読みの経路が `roots.json` を読む・installed を変える必要が出る（I6）。host の根の宣言が、Play の入口の同期の区間に、利用者が気づく待ちを足す。
- 対象外を維持する方法: lock の取り方（`AcquireTransaction` の区間）を変えない。`InstalledRevisionVerifier`・`ContentDeliveryFiles.VerifyTree`・登録の経路（`ContentRevisionGate`・`ContentDirectorySession`）を変えない（diff に出れば違反）。`Clear`・`Verify`・片付けの (1)〜(4) の規則を変えない。public の request の型の欄（`DiskBudgetBytes`・`ProtectedRevisions`）を変えない。

## 5. テストとレビュー計画

- 単体テスト: `ContentEvictionPolicy` の順の表（投機・利用済み・順 0・同値の tie-break・保護の除外）。`ContentRetentionRecords` の表（期限の前後と逆行、目的 build と単位の照合、digest の不一致、印の不一致、値の検査で確定した破損になる形（持ち主の空・重複、同じ持ち主と contentSet に選択の根が 2 件、負の番号）、版 2 → 別の版）。
- AC と test の完全名（Phase B が書く。名前は担当が変えてよいが、表を同じ commit で更新する。表・XML に無い・`Passed` でない小項目は証拠不足）。`D` = `OneStarMaker.Tests.BuildContent.Distribution`、`U` = `OneStarMaker.Tests.Editor.Build.Units`、`S` = `SampleGame.Tests.Editor.Build`:

| AC | test |
|---|---|
| AC1 | `D.ContentCacheRetentionTests.RootedOlderEntry_SurvivesAndUnrootedNewerIsEvicted`（(a)(b)(c) の TestCase）、`D.ContentCacheRetentionTests.WholeRootWithAnotherDigest_DoesNotProtect`、`D.ContentCacheRetentionTests.Root_ProtectsAcrossContentSets`（(e)）、`D.ContentCacheRetentionTests.FormlessRoot_ProtectsWholeAndUnitEntries`（(f)） |
| AC2 | `D.ContentCacheRetentionTests.RootedRevision_ValidatesWithoutAnyOrigin`（目的 build と単位） |
| AC3 | `U.ContentUnitPrefetchReclaimOrderTests.SpeculativeUnitOfAnEarlierSession_IsReclaimedBeforeUsedUnits`、`U.ContentUnitPrefetchReclaimOrderTests.RootDoesNotProtectSpeculativeUnits`、`D.ContentCacheRetentionTests.LaunchedSpeculativeUnit_BecomesUsedAndRooted`（(c)）、`D.ContentCacheRetentionTests.LaunchedUnit_StaysProtectedWhenOnlyTheUsageWriteFails`（(d)。名指しされない投機 `v` と対照 `w` を含む） |
| AC4 | `D.ContentCacheRetentionTests.DemandArrival_MovesTheEntryToTheBack`、`D.ContentEvictionPolicyTests.Order_IsSpeculativeThenUsedByUseOrder`、`D.ContentCacheRetentionTests.UnrecordedEntries_FallBackToInstallTime`、`D.ContentCacheRetentionTests.DemandArrival_PromotesASpeculativeEntry`、`D.ContentCacheRetentionTests.RefusedSpeculativeEntry_IsReplacedOnlyByUnrootedEntries` |
| AC5 | `D.ContentCacheRetentionTests.Root_ExpiresAfterTheOwnerStopsWriting`（(a)〜(d)(g) の TestCase）、`D.ContentCacheRetentionTests.Lifetime_IsPerOwner`（(e)）、`D.ContentCacheRetentionTests.FutureActivity_IsClampedOnTheNextWrite`（(f)） |
| AC6 | `D.ContentCacheRetentionTests.RootsOfTwoOwners_AreBothProtected`、`D.ContentCacheRetentionTests.ReplacedOrClearedSelectionRoot_IsReleasedAtOnce`、`D.ContentCacheRetentionTests.LaunchedRoot_SurvivesASelectionChange`、`D.ContentCacheRetentionTests.ReleaseOwner_RemovesOnlyThatOwner`、`D.ContentCacheRetentionTests.RootWrites_AreScopedToOneContentSet`（(f)）、`D.ContentCacheRetentionTests.OwnerName_AcceptsPathsAndRejectsEmptyOrMultiline`（(g)） |
| AC7 | `D.ContentCacheRetentionTests.InfeasibleRequest_EvictsNothingAndNamesTheHolders`（(a)(b)）、`D.ContentUnitAcquisitionTests.InfeasibleSet_EvictsNothingAndInstallsNothing`（(c)。公開の組の取得と供給の要求の TestCase）、`D.ContentCacheRetentionTests.Feasibility_CountsCopiesOfFullyReclaimableRevisions`（(d)）、`D.ContentUnitAcquisitionTests.SetCheck_RunsAfterTheSweep`（(e)）、`D.ContentUnitAcquisitionTests.SetCheck_ReservesNothingForAFullyInstalledSet`（(f)）、`D.ContentUnitAcquisitionTests.SetCheck_ReservesTheIndexLikeWriteRevisionIndex`（(g1)(g2)(g3) の TestCase）、`U.ContentUnitDemandTests.DemandSetCheck_ReservesNoIndex`（(h)）、`D.ContentUnitAcquisitionTests.SetCheck_CountsUnitsByReceiptDigest`（(i)）、`D.ContentUnitAcquisitionTests.SetCheckFailure_IsReadFromTheResult` と `U.ContentUnitDemandTests.SetCheckFailure_IsReadFromTheSupplyFailure`（(j)） |
| AC8 | `D.ContentUnitAcquisitionTests.SetFailingAfterTheCheck_IsNotRolledBack` |
| AC9 | `D.ContentCacheRetentionTests.MissingOrCorruptRecord_NeverFailsAcquisitionOrValidation`（3 つの記録 × 無い・壊れた）、`D.ContentCacheRetentionTests.UnreadableRoots_ProtectEveryValidEntryAndAreNotOverwritten`、`D.ContentCacheRetentionTests.UnreadableUsageOrBudget_IsIgnoredAndNotOverwritten`、`D.ContentCacheRetentionTests.FailedUsageWrite_DoesNotFailTheInstall`、`D.ContentCacheSweepTests.RetiredKnownGoodFile_IsSwept`、`D.ContentCacheRetentionTests.Inspect_SucceedsWhateverTheRecordsAre` と `S.PlayEntryCandidatesTests.Candidates_AreTheSameWhateverTheRetentionRecordsAre`（(g)）、`U.ContentUnitDemandTests.FailedPromotion_IsLoggedAndTheUnitStaysSpeculative`（(h1)）、`U.ContentUnitDemandTests.FailedPromotion_IsRetriedOnTheNextArrival`（(h2)） |
| AC10 | `S.PlayEntryCandidatesTests.RootNeverChangesTheSelection` |
| AC11 | `U.ContentUnitPrefetchTests.PrefetchArrivingAtAUsedUnit_DoesNotDemoteIt`、`D.ContentCacheRetentionTests.ReacquiredEntry_TakesItsClassFromTheNewAcquisition`（(b)(c)）、`D.ContentCacheRetentionTests.StaleUsageRow_IsNotApplied`、`U.ContentUnitPrefetchTests.PrefetchUnderABudget_RemovesNoInstalledContent`（既存の「先読みは追い出さない」test）、`D.ContentCacheRetentionTests.EvictedEntry_LosesItsUsageRow`（(f)）、`D.ContentCacheRetentionTests.ReacquiredEntry_ReplacesALeftoverRow`（(g)） |
| AC12 | `D.ContentCacheBudgetTests.RecordedBudget_OverridesTheCallValue`、`D.ContentCacheBudgetTests.NoRecord_UsesTheCallValueAndWritesNothing`、`D.ContentCacheBudgetTests.Evict_UsesItsTargetNotTheRecord`、`S.ContentRetentionHostTests.Budget_IsSeededWhenAbsentAndOnlyWarnedWhenDifferent`、`S.ContentRetentionHostTests.WindowSave_SetsTheRootBudget`、`D.ContentCacheBudgetTests.ManifestLargerThanTheCallValue_FitsTheRecordedBudget`、`D.ContentCacheBudgetTests.CopiesAndSetCheck_UseTheRecordedBudget`、`D.ContentCacheBudgetTests.SetBudget_DoesNotOverwriteAnUnreadableRecord` |
| AC13 | `S.ContentRetentionHostTests.SelectionRoot_FollowsPinThenRecordThenNone`、`S.ContentRetentionHostTests.AcquiredBase_BecomesTheSelectionRoot`、`S.ContentRetentionHostTests.LaunchedRoot_IsWrittenOnlyWhenObservationEndsEntered`、`S.ContentRetentionHostTests.RootWriteFailure_DoesNotChangeTheEntryResult`、`S.ContentRetentionHostTests.OwnerName_IsStablePerCheckout`、`S.ContentRetentionHostTests.Declaration_IsSkippedWhileTheCacheRootHasNoInstalled`（(h)） |
| AC14 | `S.ContentRetentionHostTests.IdleReclaim_RunsOncePerEditorSession`（(a)〜(d)）、`S.ContentRetentionHostTests.IdleReclaim_SkipsBatchMode_DeclaresFirst_AndNeverThrows`（(e)(f)(g)）、`S.ContentRetentionHostTests.IdleReclaim_IsSkippedUnlessTheDeclarationWasWritten`（(h)(i)） |
| AC15 | `D.ContentCacheRetentionTests.Inspect_ReportsClassOwnersOrderRootsBudgetAndReclaimable`、`D.ContentCacheRetentionTests.Evict_ReasonNamesTheClass` |
| AC16 | `D.ContentCacheRetentionTests.EvictToZero_KeepsRootsAndLeasedEntries`、`D.ContentUnitRecordCopyTests.CopyReservation_KeepsRootedEntries`。`EvictToZero_…` は `BudgetUnsatisfied` と `CapacityHolders` も見る |
| AC17 | `U.ContentUnitPrefetchReclaimOrderTests` の残る test（(a)(b)。`PromotedUnits_AreReclaimedInTheRequestOrder_NotThePrefetchInstallOrder`、`OrdinaryAcquisitionsInTheBatch_AreOrderedAfterThePromotedUnit`、`PreexistingUnits_AreNotPromoted_AndGoBeforeTheSessionEntries`、`ALaterReuse_RenewsTheOrder`、`AUnitAcquiredAgainAfterItsReclaim_TakesANewOrder`、`UnitsTheRequestDidNotReach_StayPrefetched_AndAreReclaimedFirst`）、`U.ContentUnitPrefetchTests.PrefetchFailure_StopsFurtherPrefetch_ButNotTheSupplyOrTheRequests` と `U.ContentUnitPrefetchTests.Stop_CancelsTheRunningPrefetch_StartsNoMore_AndWritesNoLateLog`（(c)）。(d) は AC17 (d) の検索の該当 0 件で確かめる（判定 C が GO 候補の head で検索し、command と出力を記録する） |
| AC18 | 実機の case F（下の検証経路） |

- 誤った実装の patch（patch ごとの言明、受け入れ条件、名指しの test。patch の file は判定 C の担当が言明から書く。名指しの test を含む class の限定 filter で流す）:

| patch | 言明（製品の code に入れる誤り） | AC | 名指しの test |
|---|---|---|---|
| P1 | `MakeRoom` が根の entry を保護に足さない | AC1 | `…RootedOlderEntry_SurvivesAndUnrootedNewerIsEvicted` |
| P2 | 単位の根を、名前の完全一致で照合する | AC1 | 同（(c) の TestCase） |
| P3 | 目的 build の根の照合で digest を比べない | AC1 | `…WholeRootWithAnotherDigest_DoesNotProtect` |
| P4 | 先読みの公開が利用の記録を書かない（投機が記録に残らない） | AC3 | `…SpeculativeUnitOfAnEarlierSession_IsReclaimedBeforeUsedUnits` |
| P5 | 根の照合が分類を見ない（投機の単位も守る） | AC3 | `…RootDoesNotProtectSpeculativeUnits` |
| P6 | 既に在る entry への要求の取得が番号を進めない | AC4 | `…DemandArrival_MovesTheEntryToTheBack` |
| P7 | 順が投機と利用済みを分けず、番号だけで並べる | AC4 | `…Order_IsSpeculativeThenUsedByUseOrder` |
| P8 | 根を候補から除かず、候補の最後に置く | AC7・AC4 | `…InfeasibleRequest_EvictsNothingAndNamesTheHolders`、`…RefusedSpeculativeEntry_IsReplacedOnlyByUnrootedEntries` |
| P9 | 期限を見ない（根が切れない） | AC5 | `…Root_ExpiresAfterTheOwnerStopsWriting`（(a)） |
| P10 | 根を書き直しても最後の活動を進めない | AC5 | 同（(b)） |
| P11 | 今の時刻が最後の活動より前の時に、期限切れと読む | AC5 | 同（(c)） |
| P12 | 選択の根を contentSet だけで置き換える（別の持ち主の根を消す） | AC6 | `…RootsOfTwoOwners_AreBothProtected` |
| P13 | 選択の根を足すだけで、同じ持ち主の古い選択の根を残す | AC6 | `…ReplacedOrClearedSelectionRoot_IsReleasedAtOnce` |
| P14 | 入るかの確認をしない（消してから失敗する） | AC7 | `…InfeasibleRequest_EvictsNothingAndNamesTheHolders`（(b)） |
| P15 | 組の確認を、最初の単位の bytes だけで行う | AC7 | `…InfeasibleSet_EvictsNothingAndInstallsNothing` |
| P16 | 組が途中で失敗した時に、その組が入れた単位を消す | AC8 | `…SetFailingAfterTheCheck_IsNotRolledBack` |
| P17 | 判定できない `roots.json` を、記録なし（空の保護）と読む | AC9 | `…UnreadableRoots_ProtectEveryValidEntryAndAreNotOverwritten` |
| P18 | 利用の記録の書き込みの失敗を install の失敗にする | AC9 | `…FailedUsageWrite_DoesNotFailTheInstall` |
| P19 | pin の revision が cache に無い時、候補の選択が根の revision を返す | AC10 | `…RootNeverChangesTheSelection` |
| P20 | 先読みの取得が `AlreadyInstalled` の entry に投機を書く | AC11 | `…PrefetchArrivingAtAUsedUnit_DoesNotDemoteIt` |
| P21 | 公開の時に、同じ名前の既存の行が在れば、その分類と番号を保って印だけを新しくする | AC11 | `…ReacquiredEntry_ReplacesALeftoverRow`（古い行を明示的に置く fixture。行を消す規則が在っても、この分岐に入る） |
| P22 | 行の印（install の時刻）を照合しない | AC11 | `…StaleUsageRow_IsNotApplied` |
| P23 | 予算の記録が在っても、渡された値で判定する | AC12 | `…RecordedBudget_OverridesTheCallValue` |
| P24 | host が、記録と設定が違う時に設定の値で記録を書き換える | AC12 | `…Budget_IsSeededWhenAbsentAndOnlyWarnedWhenDifferent` |
| P25 | 起動の根を `MarkEnteredPlay` の時点で書く | AC13 | `…LaunchedRoot_IsWrittenOnlyWhenObservationEndsEntered` |
| P26 | 合間の回収が session の印を見ない | AC14 | `…IdleReclaim_RunsOncePerEditorSession` |
| P27 | 根の保護を、確保の要求と同じ contentSet の根だけで作る | AC1 | `…Root_ProtectsAcrossContentSets` |
| P28 | 入るかの確認を、要求の bytes が 0 の `Evict` にも掛ける | AC16 | `…EvictToZero_KeepsRootsAndLeasedEntries` |
| P29 | 回収できる量に索引の写しと単位の記録の写しを数えない | AC7 | `…Feasibility_CountsCopiesOfFullyReclaimableRevisions` |
| P30 | `usage.json` の次の番号を読まず、store の instance ごとに 1 から数える | AC4 | `…DemandArrival_MovesTheEntryToTheBack` |
| P31 | 期限を根を読む時の固定の 14 日で判定する（持ち主の値を使わない） | AC5 | `…Lifetime_IsPerOwner` |
| P32 | 根を書く時に、未来の最後の活動を丸めない | AC5 | `…FutureActivity_IsClampedOnTheNextWrite` |
| P33 | `MarkLaunched` が、渡された単位を利用済みにしない（根の行の名指しはする） | AC3 | `…LaunchedSpeculativeUnit_BecomesUsedAndRooted`（分類と利用の順の assert） |
| P34 | `Inspect` が、判定できない `usage.json` の読みの失敗を投げる | AC9 | `…Inspect_SucceedsWhateverTheRecordsAre` |
| P35 | 到着点の `NoteArrival` の失敗を取得の失敗にする | AC9 | `…FailedUsageWrite_DoesNotFailTheInstall`（`AlreadyInstalled` の TestCase） |
| P36 | `ReleaseOwner` が、判定できない `roots.json` を空の記録で上書きする | AC9 | `…UnreadableRoots_ProtectEveryValidEntryAndAreNotOverwritten` |
| P37 | `DeclareSelection` が、その持ち主の全ての contentSet の選択の根を置き換える | AC6 | `…RootWrites_AreScopedToOneContentSet` |
| P38 | manifest の検査が、呼び手の予算との比較を残す | AC12 | `…ManifestLargerThanTheCallValue_FitsTheRecordedBudget` |
| P39 | 合間の回収が、宣言の前に `Evict` する | AC14 | `…IdleReclaim_SkipsBatchMode_DeclaresFirst_AndNeverThrows` |
| P40 | 組の確認を、公開の組の取得（`AcquireAsync`）にだけ置く | AC7 | `…InfeasibleSet_EvictsNothingAndInstallsNothing`（供給の TestCase） |
| P41 | `MarkLaunched` が、起動の根の行に単位を名指ししない（`usage.json` の昇格だけ） | AC3 | `…LaunchedUnit_StaysProtectedWhenOnlyTheUsageWriteFails` |
| P42 | 合間の回収が、宣言の戻り値を見ずに `Evict` する | AC14 | `…IdleReclaim_IsSkippedUnlessTheDeclarationWasWritten` |
| P43 | 利用の記録の失敗を、取得の結果の欄と供給の log に出さない | AC9 | `…FailedPromotion_IsLoggedAndTheUnitStaysSpeculative` |
| P44 | 組の確認が、索引の写しが在れば（bytes が違っても）予約を 0 と数える | AC7 | `…SetCheck_ReservesTheIndexLikeWriteRevisionIndex`（(g2)） |
| P45 | 起動の根が、名指しでなく、根の revision の投機の単位を全て守る | AC3 | `…LaunchedUnit_StaysProtectedWhenOnlyTheUsageWriteFails`（`v` が消える assert） |

- 失敗の注入（fixture の規則）: 記録の置き換えを失敗させる時は、別の handle が、読みを共有して削除と書き込みを共有しない形で file を開いたままにする（読みは通り、置き換えだけが失敗する）。属性の read-only は使わない（置き換えが失敗するかを確かめていない）。**未確認: この開き方で、store の記録の読みが通り、置き換えが失敗するか。初回確認は Phase B の最初の fault の test**（不成立なら、store の置き換えの口を test から差し替える internal の継ぎ目に変える。`MoveDirectory` と同じ形）。どの fault の test も、注入が効いた事（置き換えの後の bytes が前と同じ、または戻り値）を自分で assert し、効かない注入で緑にならない。bytes が同じ事は、注入なしの対照（同じ操作で bytes が変わる）と組にして見る。
- 誤った実装の patch の run の規則: patch は clean な GO 候補の head から 1 つずつ作り、戻した後に working tree が clean である事を確かめる。**殺した**と数えるのは、(i) patch を当てた code が compile でき、(ii) 表の名指しの TestCase（parameterized の case は XML の fullname で特定する）が、その小項目の期待の assertion で `Failed` になり、(iii) 同じ TestCase が patch なしの head で `Passed` である時だけである。test が見つからない、compile の失敗、fixture の setup の失敗、timeout、別の assertion での失敗は殺したに数えず、その patch は判定不能である（有効な run が無い）。(i) と (iii) が成り立ち、名指しの TestCase が `Passed` のままの patch は、判定不能でなく NO-GO の観測である（誤った実装が生き残った）。この 2 つは排他に読む。C は patch ごとに、diff・head・対象の XML の fullname・落ちた assertion の文を記録し、C' に渡す（既存の証拠の方式で足りる。新しい照合の仕組みは作らない）。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.BuildContent.Distribution.ContentCache|OneStarMaker.Tests.BuildContent.Distribution.ContentEvictionPolicyTests|OneStarMaker.Tests.BuildContent.Distribution.ContentInstallerTests|OneStarMaker.Tests.BuildContent.Distribution.ContentDeliveryFailureMatrixTests|OneStarMaker.Tests.BuildContent.Distribution.ContentAcquisition|OneStarMaker.Tests.BuildContent.Distribution.ContentHttpArtifactSourceTests|OneStarMaker.Tests.BuildContent.Distribution.ContentUnit|OneStarMaker.Tests.Editor.Build.Units.ContentUnitPrefetch|OneStarMaker.Tests.Editor.Build.Units.ContentUnitDemandTests|OneStarMaker.Tests.Editor.Build.Units.ContentUnitSessionTests|SampleGame.Tests.Editor.Build.PlayEntry|SampleGame.Tests.Editor.Build.ContentRetentionHostTests|SampleGame.Tests.Editor.Build.BuildContentDirectoryIntegrationTests`。変えた型・member を参照する既存の test を検索で足してよい（C も根拠付きで変えてよい。受け入れ条件の追加ではない）。T1 の Unity 実行は、この filter を A3 で凍結するので Phase B が流してよい。
- 判定必須テスト: 上の表の test の限定 run（表の test が全て XML に在って `Passed`）、誤った実装の patch P1〜P45 の run（名指しの test の赤）、実機の case F。全 EditMode 回帰は含めない。
- 全回帰ゲートの適用除外: なし（証拠の監査と外部実装レビューの後に、最終の head で 1 回流す）
- 全回帰ゲートの実行条件: `-WithGraphics` を付けずに流し、描画を要する test の Inconclusive を XML の読みで許す（step の `failed` の理由が Inconclusive だけである事を確かめる）。
- 統合・Unity テスト: 実機の case F だけ。
- 操作・実行時・目視条件の検証経路（AC18）:
  - 担当: 動作確認は Phase B の session が出口で 1 回（判定の入力にはしない）。判定 C の実行担当が GO 候補 head で 1 回。
  - 環境・初期状態: この PC、検証用の checkout X（基盤が用意する）、run ごとの空の cache root と取得元の root（基盤の外部 root）。pin の file は置かない。checkout X の設定の予算は既定（10 GiB）のままにする。大きさは全て、driver が F2 の後の `Inspect` の写しから決める（`spring-full` の大きさと、Play の間に先読みが入れた量を前提にしない）。
  - 操作（driver `tools/s43c3-cache-retention.ps1`。case の列）:
    - `F1` batch の Unity で `SampleGameUnitReleaseBatch.Run`（`spring-full`）を呼び、取得元へ単位の revision `R` を出す（S4-3c-2 の E1 と同じ）。
    - `F2` 窓のある Editor で、空の cache から Play ボタンを押して Title まで進め、開始を 1 回送って季節の Stable まで進め、ExitPlaymode で止める。起動の観測の終わり（`StopObserving`）を待ってから、probe が `Inspect` の写し（entry の名前・bytes・分類・根の持ち主）と `control/roots.json`・`control/budget.json` の bytes を書き出す。driver が、下の「期待の出所」の集合（製品の分類ではなく、Play record・log・file system から作る）から `S` を決め、詰め物の大きさ `G = 2S + 8 MiB`（MiB に切り上げ）を決める。
    - `F3` probe が、別の contentSet（`probe-filler`）の詰め物の revision `X`（content は `G` bytes の file 1 つ）を、Framework の installer で同じ cache root に入れる。probe が `Inspect` の使用量 `U1` を書き出し、driver が予算 `B = U1 + G/2` を決め、probe が `SetBudget(B)` を呼ぶ。続けて同じ大きさの `Y` を入れる（installer には `2B` を渡す。記録の `B` が使われる）。`Y` に空ける量は `G/2` と `Y` の上乗せの和で、`S` より大きい（投機を全て回収しても足りない）。`X` も回収すれば入る。probe が `Y` の取得の結果と、`Inspect` の写し（`LastSweep` の削除の結果を含む）を書き出す。
    - `F4` probe が取得元の directory を別の名前へ退避する（取得元を止める）。その時点の Editor log の bytes の長さを record に残す。
    - `F5` 同じ Editor でもう一度 Play ボタンを押して Title まで、開始を 1 回送って季節の Stable まで進める（F2 と同じ経路）。記録器の全区間を退避して ExitPlaymode で止める。probe が `control/budget.json` の bytes を書き出す。
    - `Cleanup` 取得元の directory と、管理する file を戻す。
  - 期待の出所（製品の分類を期待に使わない）: driver は、製品の `Inspect` の分類からでなく、次の原記録から集合を作る。
    - `Used_F2`（F2 が実際に使った単位）= F2 の Play record の `bootstrapUnits` と、F2 の Editor log の `kind=Request` で `state=Succeeded` の supply の行の `units` の和。entry の名前は `R.u.<単位>`。
    - `Spec_F2`（F2 の先読みが入れて、使われなかった単位）= F2 の Editor log の `kind=Prefetch` で `state=Succeeded` の supply の行の `units` から、`Used_F2` を除いた物。
    - `Other_F2` = F2 の終わりに `installed/<contentSet>/` に在る `R.u.*` の directory（driver が file system を列挙する）のうち、`Used_F2` にも `Spec_F2` にも無い物（どの意図で入ったかを原記録から言えない単位。使われていない単位を、それだけで投機と数えない）。
    - `S` は `Spec_F2` と `Other_F2` の directory の bytes の和（driver が測る。大きさを決めるためだけに使う）。
    - installed の一覧（名前・directory の bytes・`receipt.json` の `installedUtc`）を、F2 の終わり・`X` の後・`Y` の後・F5 の後に、driver が file system から取る。
  - 観測と合否（構造・値の検査だけ。画像は使わない）:
    - (1) 根: F2 の `roots.json` に、持ち主が A1-20 の規則で checkout X の path から決まる名前（driver が自分で正規化する）で、contentSet が `spring-full` の宣言の名前、revision が `R`、digest が取得元の索引の file の SHA-256（driver が `Get-FileHash` で読む）である根が、選択と起動の両方に在る。起動の根の名指しの単位が、F2 の Play record の `bootstrapUnits` と同じ集合である。
    - (2) 予算の種: F2 の `budget.json` の値が、設定の既定（10 GiB）である。
    - (3) 分類（検査の対象）: F2 の `Inspect` の写しで、`Used_F2` の全ての単位が、分類が利用済みか、起動の根の名指しに在る。`Spec_F2` の全ての単位の分類が投機である。`Other_F2` が空である（空でなければ、期待の集合の作り方が F2 の実際の取得を捉えていない。Phase B の動作確認がここを先に確かめる）。
    - (4) 圧力の成立（原値で示す）: driver の record に `S`・`G`・`X` の directory の bytes・`U1`・`B` が在り、`S < G/2`（投機を全て回収しても `Y` の content の分に足りない）が成り立つ。`X`・`Y` の実際の directory の bytes と、`Y` の前後の使用量も record に在る。`X` の `installedUtc` が、`Used_F2` の全ての単位の `installedUtc` より後である（根を効かせない順なら、`R` の単位が `X` より先に候補になる）。
    - (5) 回収: F3 の `Y` が `Acquired`。`Y` の前後の installed の一覧の差で、`X` が消え、`Used_F2` の全ての単位が在り、消えた物が `Spec_F2`・`Other_F2` と `X` だけである。`LastSweep` の `Area=Installed` の `Deleted` の集合が、この差と同じである（`Area` が他の行は片付けの結果なので見ない）。
    - (6) 同じ revision での起動: F2 の Play record の状態が `EnteredPlay` で、F2 でも季節の Stable の記録が在る。F5 の Play record（観測の終わりの後）の状態が `EnteredPlay`、`effectiveMode` と `contentForm` が F2 の record と同じ（Source への切り替えでない）、`revision` が `R`、`indexSha256` が (1) の digest である。季節の Stable の記録が在る。
    - (7) 取得元なしの要求: driver が、F4 の後に取得元の directory が無い事（`Test-Path`）と、checkout X の設定の取得元がその 1 つだけである事を record に残す。F4 で記録した長さより後の Editor log に、`kind=Request` の supply の行が 1 件以上在り、その全てが `state=Succeeded`・`deliveredBytes=0`・`alreadyInstalled` が `units` の数と同じ・`failure=` なし・`usageRecord=ok` で、`units` が `Used_F2` に含まれる。
    - (8) 予算の記録: F5 の後の `budget.json` の値が `B` のままである（設定の 10 GiB と違っても、host は記録を書き換えない）。
    - (9) 合間の回収の配線: F2・F5 の窓のある Editor の log に、合間の回収の行（走った、または見送った理由）が 1 回だけ在り、F1 の batch の log に無い（offline の AC14 は port の上の規則だけを見るので、`[InitializeOnLoad]` からの実際の呼び出しと batch の除外はここで見る）。
  - run の分類（C はこの表のとおりに分類し、その場で変えない）:
    - **不成立（判定不能。GO の証拠にも NO-GO の証拠にも数えず、手順を直して流し直す）** は次だけである: 基盤の失敗（Unity が起動しない、Play を押す前の harness の step の timeout）。F1 の batch の失敗。probe の詰め物の manifest が検査を通らない（未知の経路 (i)）。取得元の directory の退避に失敗した。`Used_F2` が空である。
    - **失敗（NO-GO の観測）** は、上の不成立に当たらない全ての不一致である。特に、次を不成立に落とさない: F2・F5 が Stable に届かない。F3 の後に `Used_F2` の単位が消えている。F5 の `kind=Request` の行が `Used_F2` に無い単位を要求した・失敗した・bytes を取った。F5 の record の経路・revision・digest が F2 と違う。どこかの supply の行が `usageRecord=failed` を持つ。C は、失敗の原因が手順の側にあると考えた時も、この run を失敗として記録し、根拠を原記録から書いて Phase A へ戻す（手順の変更は計画の変更である）。
  - この case が示さない事: F2 の写しに投機の単位が 0 件の時（`S = 0`）、この run は「投機を先に回収する」事の証明にならない（その証明は AC3 が受け持つ。driver は `S` の値を record に残し、0 件でも不成立にしない）。この case が実機で示すのは、根の保護（実際に使った `R` の単位が残り、根の無い `X` が消える）、予算の記録、同じ revision での取得元なしの Play、host の配線である。
  - 誤った実装が落ちる所: 今の順（`installedUtc` の古い順）と、根を効かせない実装（利用の順だけ）は、`R` の利用済みの単位が `X` より先に消えるので (5) が落ちる。根が要求と同じ contentSet でしか効かない実装も、`Y` の contentSet が `probe-filler` なので同じく (5) が落ちる。根を書かない実装は (1) が落ちる。予算の記録を使わない実装は、`2B` で判定して何も回収しないので (5) の `X` の削除が落ちる。使った単位を投機と誤って分類する実装は (3) が落ちる（期待は Play record と log から作るので、製品の分類の誤りが期待に写らない）。F5 が別の候補・経路で入る実装は (6) が落ちる。
  - 対象版・保存証拠: driver の `driver.jsonl`（集合・installed の一覧・(4) の原値を含む）、F1 の batch の log と Editor log、probe の JSON（F2・F3 の `Inspect`）、F2・F5 の Play record の JSON、`roots.json`・`usage.json`・`budget.json` の raw bytes（F2・F3・F5）、記録器の退避、取得元の索引の写し。C' は、これらから (1)〜(9) と run の分類を計算し直せる。判定 C の evidence bundle に入れ、C' は blind bundle で読む。
- 未知の操作経路の疎通: 新しい操作は 2 つで、どちらも **未確認。初回確認は Phase B の動作確認**（理由: Unity の実行が要る。担当: Phase B の session。確認地点: 動作確認の F3 と F5）。(i) probe が詰め物の manifest（`transport.json`）を自分で組み立てて Framework の installer に渡す操作。不成立（manifest の検査を通らない）なら、Phase A へ戻す（詰め物の大きさを F2 の観測から決められる事が、観測 (3) の答え分けの前提である。別の revision の取得に置き換えると大きさを選べない）。(ii) 取得元を止めた状態で、pin なしの Play が選んだ base の記録の revision で入ること。不成立（取得元の失敗が Play を止める）なら、`F4` で probe が pin の file を `R` と索引の digest で置く。どちらの直しも検証の手順の変更で、受け入れ条件は変えない。
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし（実機の case F は Editor の 1 run と batch の 1 run で、不可逆な操作を含まない）
- 判定 C の照合 script の方式: なし（照合は AC18 の 9 つの観測と run の分類を判定 C が原記録から読む。値の導出の規則は上の「観測と合否」のとおりで、機械向けの期待値 file を作らない）
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、offline の .NET テスト（CI）。
- A0/A1 主担当・モデル・ベンダー: A0 は上位の計画（PR #254）。A1 は Anthropic（Claude Fable 5.2。owner が起こした session）。
- 独立レビュー・証拠の監査の担当・モデル・ベンダー: 未定（Phase C の開始の時に、Phase A〜C に関与していない系列を優先して選ぶ。Phase A の A2 で使った系列は §5.1 に記録する）。
- 独立性の推奨（別系列）を満たせない場合の記録: A2 は 3 件とも起草と同じ系列で行った（§5.1）。別系列の読みは、凍結の前に owner が出す外部の計画レビューが受け持つ。

### 5.1 A2 の独立レビューと A3 の採否

**A2 の記録（2026-12-09）。** 入力版は、固定 base `443272d5` の clean な detached checkout と、A1 初稿の固定 copy（sha256 `38c5c796b898b7d1accba4e2aac21194ffc8fc6799cad39fb61352f4aecc5070`）。3 件とも Anthropic の Claude Opus の、互いに独立した別 session で行い、各担当に他の担当の指摘を渡していない。起草（Claude Fable 5.2）と同じ系列なので、共通の盲点がありうる。

| レビュー | 観点 | 入力 |
|---|---|---|
| アーキテクチャゲート | 責務・依存の向き・公開面・行数・計画が書いた code の事実 | 初稿の copy と base の code |
| 反証 | 不変条件を破る順序、誤った実装が GO になる AC、実機の case の答え分け、2 通りに読める条件 | 同上 |
| 目的レビュー | 目的と利用者の原文だけから、保証すべき事と作らない事 | §1 の 2 欄の原文（sha256 `b09c33984ce59f55777e9296ab13e48f77348da12dac4ac008e4b193e9fae48d`）だけ |
| 代替構成（high risk） | A0 だけから別の構成を出す | 目的レビューの担当に、回答の記録の後で A0 の該当節と base の code を渡した。初稿は渡していない |

**目的レビューの回答と初稿の突き合わせ。** 保証すべき事の 10 項は、初稿の I1・I6・S1〜S10 と対応した。食い違いは 3 つで、どれも計画を変えない:

- 「経過時間での期限切れを作らない」: 回答が指すのは entry の TTL で、初稿に無い。根の期限（持ち主の活動から 14 日）は別の物で、回答は「宣言がいつ外れるかは原文から読み取れない」とした。これは A0 の D-3（owner が採用済み）が決めている。
- 「容量の圧力が無い時の定期回収を作らない」: 合間の回収（S9）は予算の記録までの回収と片付けだけで、予算の中に収まっている cache からは何も消さない。A0 の §8 の項である。
- 「要る物だけで予算を超えた時の扱いは読み取れない」: I2 と AC7 (a) が決めている（失敗し、容量の持ち主を返す）。

**採否。** `AR` はアーキテクチャゲート、`R`・`C`・`D` は反証、`ALT` は代替構成の番号。

| 指摘 | 採否 | 反映 |
|---|---|---|
| AR-1・R1・C1 入るかの確認を `Evict` に掛けると、根が在る限り何も消えない | 採用 | I2、A1-11、AC16、P28 |
| AR-2・R3 回収できる量に写しを数えない。組の確認が片付けの前の使用量を見る | 採用 | §2.1「回収できる量」、A1-11、AC7 (d)(e)、AC15、P29 |
| R2 組の下限を通って上乗せで足りない組が I2 を破る。索引の写しの bytes は組の前に分かる | 採用 | I2 の「この不変条件の外」、A1-11（索引の写しを下限に入れる） |
| AR-3 pin から作る根の形を host が決められない | 採用 | 根から形を外した（§2.1、A1-4、AC1 (f)） |
| AR-4 起動の根の digest が record に無い。record の中で cache を書く | 採用 | A1-17 (3)、§3 の `PlayEntryRecord.cs` の行、AC13 (e) |
| AR-5・C4 合間の回収が batch mode で走る | 採用 | A1-16、AC14 (e) |
| AR-6 選択の宣言が cache root を作る | 採用 | A1-17 (1)、AC13 (h)、AC14 (b) |
| AR-7 到着点で利用を書く口と、組の確認の口が責務マップに無い | 採用 | A1-7（`NoteArrival`）、A1-11（`CheckDemandFits`）、§3 |
| AR-8 予算の警告が `PlayEntryCandidates` に保持への依存を入れる | 採用 | A1-17 (4)。`PlayEntryCandidates.cs` は変えない |
| AR-9 host の非分割の理由と依存の記載 | 採用 | A1-18、§3 |
| AR-10 公開の型の置き場。`ReleaseOwner` の根拠 | 採用 | §3 の `ContentRetentionTypes.cs`、UC2（A0 の D-3 の「解除」） |
| AR-11 行の参照の誤り | 採用 | I1、§3 の行数 |
| AR-12 表に無い呼び手と既存の test | 採用 | §3 の `ContentAcquisitionRules.cs`、§4 の表、AC9 (c) の「属性の読めない記録」 |
| R4 取得を経ずに登録された投機の単位が、根に守られず最初に消える | 採用 | `MarkLaunched` が起動に使った entry を利用済みにする（§2.1、A1-3、A1-7、S8、AC3 (c)、P33） |
| R5 合間の回収が、この checkout の宣言の前に走る | 採用 | A1-16、S9、AC14 (f)、P39 |
| R6 進みすぎた時計で書いた根が切れない | 採用 | §2.1、A1-3、AC5 (f)、P32 |
| R7 記録が読めない時の `Inspect` を AC が見ない | 採用 | I4、AC9 (g)、P34 |
| R8 根が要求と同じ contentSet でしか効かない実装が GO になる | 採用 | §2.1、A1-4、AC1 (e)、P27、case F の (3) |
| R9・R10・R11・R12・R14・R15 誤った実装を分けられない TestCase | 採用 | AC5 (c)(e)、AC4 (a)、AC9 (e)(c)(d)、AC6 (f)(g)、P30・P31・P35〜P37 |
| R13・C6 manifest の事前の判定が呼び手の予算を使う | 採用 | A1-14、§3 の `ContentManifestValidation.cs`、AC12 (a)、P38 |
| C2 期限切れの根の一覧と、書くたびに落とす規則 | 採用 | A1-3（落とすのは期限の 2 倍の後）、AC5 (g)、AC15 |
| C3 null の宣言が活動か | 採用 | A1-3、S5、AC5 (d) |
| C5 窓の保存が `SetBudget` を呼ぶ条件 | 採用 | AC12 (e) |
| C8 壊れた記録が消える時点 | 採用 | AC9 (a) |
| C9 組の確認の入口 | 採用 | AC7 (c)、P40 |
| D1・D2・D6 case F の大きさが前提に頼り、根を効かせない実装でも合う・正しい実装でも追い出しが起きない | 採用 | 大きさと予算を F2・F3 の `Inspect` から決める形に書き直した（§5） |
| D3・D4・D5・D7 `LastSweep` の範囲、空で真になる観測、持ち主の名前の正規化、F5 の経路 | 採用 | §5 の観測 (3)(5) と前提、A1-20 |
| ALT 根を持ち主ごとの file にし、lock を取らずに書く | 不採用（後続へ入力） | 別の checkout の取得中に根の書き込みが `Busy` になる事への案である。今は Play の入口の `Inspect` が同じ lock で `Busy` になるので、根の書き込みだけを lock から外しても入口は変わらない。lock を狭める行（§2.4）へ入力として送った |
| ALT 予算、組の確認、host の配線と実機を別のスライスにする | 不採用 | §2.4 の分割の判断のとおり。予算は記録 1 つと確認の 1 か所、組の確認は同じ式の 1 つの口で、どちらも offline の test で閉じる。起動の成功の定義は A1-17 (3) がこの計画で決めた。凍結の前の外部の計画レビューが分割を求めた時は、Framework（記録・順・確認）と host（配線・実機）の境で切る |
| ALT A0 の §8 の 7（記録を壊しても取得は失敗しない）と S4-3c-2 の I8 の優先が書かれていない | 採用済み（初稿のまま） | I4 が分けている: 確定した破損は片付けて進む。判定できない・別の版の `roots.json` だけが I8 に従う |
| ALT A0 が、写しの書き込みの確保で投機を先に回収する経路に触れていない | 採用済み（初稿のまま） | 順は `MakeRoom` の 1 か所で決まり、写しの確保も同じ順と根を使う（AC16） |

保留の指摘は無い。

**外部の計画レビュー 1 回目（2026-12-09、PR #257 のコメント）。** OpenAI の GPT-6.2。入力版は統合案の commit `62783617` と base `443272d5`。静的なレビューで、Unity は実行していない。判定は「凍結は保留（P1 が 2 件）」で、A0 の方針とスライスを分割しない判断は支持された。指摘した code の事実（`AcquireLeasedAsync` が索引の写しを置かない事、receipt の印が壁時計である事）は base で確かめた。

| 指摘 | 採否 | 反映 |
|---|---|---|
| P1-1 利用の記録の書き込みだけが失敗すると、使った単位が投機のまま残り、根が守らない。AC9 (e) と AC3 (c) の両方を通る | 採用 | 起動に使った単位は、起動の根が名指しして守る（根と同じ 1 回の置き換え。§2.1、A1-3、AC3 (d)、P41）。要求の取得の昇格は「記録の書き込みの成功を条件とする」と限定し、失敗を結果の欄と log に出して次の到着でやり直す（I7、AC9 (h)、P43）。投機の全てを根で守る変更は採らない（S3 に反する） |
| P1-2 合間の回収が、宣言の失敗の後に `Evict` する | 採用 | 宣言が `Written` の時だけ `Evict` する。SessionState の印は試行の 1 回（A1-16、S9、AC14 (h)(i)、P42） |
| P2-1 install の時刻を同じ個体の証明にしている | 一部採用 | entry を消す時に行を消す規則を足し（AC11 (g)）、同じ値での取り直しは保証の限界として書いた（A1-8、AC11 (f)）。公開ごとの識別子は receipt の形式を変えるので、S4-3c-4 へ入力として送る |
| P2-2 組の下限の計算の位置、予約が 0 の組、確認の失敗の結果の形 | 採用 | 下限は store が片付けの後に数え、呼び手が自分の予約する索引の bytes を渡す。予約 0 は拒まない。失敗は例外にせず既存の結果の形で返す（A1-11、AC7 (f)〜(i)） |
| case F: 投機が 0 件の run は投機優先の証明でない事を明示する | 採用 | §5「この case が示さない事」 |
| patch を理由なく増やさない・全回帰は最終 head の 1 回 | 採用 | 足した patch は P41〜P43 の 3 つで、どれも上の反例を分ける。全回帰の規則は変えていない |

**外部の計画レビュー 2 回目（2026-12-09、PR #257 のコメント）。** OpenAI の GPT-6.2。入力版は統合案の commit `16cc0ed4` と base `443272d5`。観点は「誤った実装に判定 C が GO を出さないか」。静的なレビューである。指摘した code の事実（供給の `DeliveredBytes` は `Acquired` の単位の bytes の和で 0 は成功を意味しない事、`WriteRevisionIndex` の予約の規則、`ReadUnitStates` の照合、結果の型に失敗の欄が無い事、Play record が候補の情報を持つ事）は base で確かめた。

| 指摘 | 採否 | 反映 |
|---|---|---|
| P1-C1 case F が、同じ revision を取得元なしで実際に使った事の独立した証拠を欠く。期待を製品の分類から作っている | 採用 | 期待の集合を Play record と supply の log と file system から作り、`Inspect` の分類を検査の対象にした。F5 の record の経路・revision・digest と、要求の成功を照合する。圧力の成立を原値で示す（§5 の (1)〜(8)） |
| P1-C1 前提の違反と製品の失敗を区別し、失敗を「不成立」で捨てない | 採用 | run の分類を表にした。不成立は基盤と手順の 5 つだけで、それ以外の不一致は失敗である（§5、§2.4 の判定定義） |
| P1-C2 組の下限の索引の予約が `WriteRevisionIndex` と同じ状態・規則で数えられていない。確認の失敗を運ぶ結果の欄が無い | 採用 | A1-11（規則と片付けの後の状態、単位は receipt の digest で数える）、A1-12（公開の欄の追加。この凍結が承認する）、AC7 (f)〜(j)、P44 |
| P2-C3 AC3 (d) が「投機を全て守る」誤りを通す。AC9 (h) の 2 つの結末が 1 つの fixture に混ざる。供給の log を見ていない。P21 が行を消す規則の後は分岐に入らない。AC11 (f) が保証しない振る舞いを固定する | 採用 | AC3 (c)(d)（`v` と `w` の対照、分類の assert）、AC9 (h1)(h2)（実際の供給の経路と log）、AC11 (f)(g)（古い行を明示的に置く。限界は test にしない）、P21・P33 の言明の書き直し、P45 |
| patch の run の規則（殺したと数える条件、判定不能の扱い、C' に渡す記録） | 採用 | §5「誤った実装の patch の run の規則」 |

**外部の計画レビュー 3 回目（2026-12-09、PR #257 のコメント）。** OpenAI の GPT-6.2。入力版は統合案の commit `34de2352` と base `443272d5`。判定は「A3 の凍結と Phase B への移行を推奨。新しい凍結の阻害は無い」（計画のレビューの GO で、実装と判定 C の GO ではない）。阻害でない 4 つの注意を、受け入れ条件の意味を変えずに本文へ反映した。

| 注意 | 反映 |
|---|---|
| AC9 (h2) の 2 回目の到着は、`u` が未登録の新しい session と供給で行う（登録済みの単位への要求は取得に届かない。base で確かめた）。(h1) は lease を返してから回収する | AC9 (h1)(h2) |
| AC7 (g1)・(h) の成功の側が、実際の予約でも入る予算の区間を fixture が原値で示す。(g1) は写しが消えない状態、(g3) は隔離と写しの消失そのものを見る | AC7 (g) |
| case F の F2 の記述に、`Inspect` の分類から `S` を作る旧い文が残っていた。使われていない単位を、それだけで投機と数えない | F2 の文を「期待の出所」に揃えた。`Spec_F2` を先読みの成功の行から作り、どちらにも無い単位を `Other_F2` として (3) で空である事を見る |
| AC17 (d) の「diff で確かめる」と検索 0 件の不一致。patch の NO-GO と判定不能を排他に読む。bytes が同じ事は対照と組にする | §5 の表、patch の run の規則、失敗の注入の規則 |

**起草の担当の点検（同じ日、owner の指示「正常は正常、失敗は失敗、わからないものはわからないと識別できるか」）。** 上の採用に加えて、次を足した。

| 見つけた穴 | 反映 |
|---|---|
| 判定が GO と NO-GO の 2 値で、証拠が揃わない場合が NO-GO か GO のどちらかへ落ちる | 判定定義に「判定不能」を足し、何がそれに当たるかを §5 に列挙した |
| 統合案 2 の case F の「前提が成り立たなければ不成立」が、F5 の経路の違い（製品の誤りでも起きる）を合否から外していた | 不成立の一覧から外し、失敗に分類した |
| case F の回収の観測が `last-sweep.json`（確保のたびに上書きされる製品の記録）だけに頼っていた | driver が取る installed の一覧の差を主にし、`LastSweep` は一致を見るだけにした（(5)） |
| 利用の記録の失敗の注入が属性の read-only で、置き換えが実際に失敗するかを確かめていない。効かない注入では fault の test が何も示さずに緑になる | 注入の方法を決め、未確認として初回確認の地点を書き、どの fault の test も注入の効果を assert する規則にした（§5「失敗の注入」） |
| 合間の回収・起動の根の配線は port の上の test だけで、実際の Editor で呼ばれるかを見る観測が無い | case F の (1)（名指しが record の bootstrap と同じ）と (9)（log の行が窓のある Editor に 1 回、batch に無い） |
| AC17 (d) が「diff で確かめる」で、読む人に依る | 検索の該当 0 件という機械的な条件にした |

## 6. Phase B 実装結果

- 実装 commit: `e2743230`（実装）と `9e5ffbcb`（case F の driver の記録の欠陥の修正。implementation head）（base は凍結版 `0874dc44`）。push の前に進行役が、途中の WIP commit `426d2f17` と実装 commit `ca5afbaa` を 1 つにまとめた（tree は `ca5afbaa` と同じ。T1 と動作確認の記録の「`ca5afbaa`」は、この tree を指す）。
- 実装の要約（§4 の順）:
  - Framework（`OneStarMaker.Runtime`）: 保持の記録 3 つ（`ContentRetentionRecords.cs`。`roots.json`・`usage.json`・`budget.json` の形・内容の検査・期限・照合 `Protects`・行の印 `RowApplies`）、公開の型（`ContentRetentionTypes.cs`。`ContentRootWriteStatus`・`ContentRetentionClass`・`ContentRootKind`・`ContentRetentionRoot`・`ContentCacheRootInfo`・`ContentCapacityHolder(Kind)`）、store の口（`ContentCacheStore.Retention.cs`。`DeclareSelection`・`MarkLaunched`・`ReleaseOwner`・`SetBudget`、internal の `UtcNow`・`NoteUseUnsafe`・`NoteArrival`・`CheckDemandFits`（`ContentCacheStore.cs`）・行の掃除）、順（`ContentEvictionPolicy.Order`・`Reclaimable`・`Holders`）、`MakeRoom` の入るかの確認と容量の持ち主、`Inspect` の新しい欄（`Roots`・`BudgetBytes`・`ReclaimableBytes`、entry の `Class`・`UseOrder`・`LastUsedUtc`・`RootOwners`）、取得の意図 `ContentAcquisitionIntent`（`Evict`・`ReclaimFirstRevisions`・`AcquireOrderRevisions` を置き換え）、結果の `CapacityHolders`（公開）と `UsageRecord`（internal）、供給の memory の列の撤去と log の `usageRecord=` 欄、`MarkKnownGood`・`known-good.json` の置き換え（退役した名前として片付けが消す）、manifest の事前の判定の予算の比較を外した（記録の予算で `MakeRoom` が判定する）。
  - SampleGame: `ContentRetentionHost`（持ち主の名前、選択の根・起動の根、予算の種と照合、合間の回収）、`PlayEntryRecord` の `candidateDigest` と起動の値（`Launch`・`LaunchOf`・`StopObserving` の戻り値）、`PlayEntryInterceptor`（候補の段の宣言、EnteredEditMode の `MarkLaunched`）、`ContentAcquireLauncher`（開始の snapshot と base の保存の後の宣言、警告の列）、`ContentDeliveryWindow`（予算の欄を変えた保存だけ `SetBudget`。test のために保存を `internal static Save(path, settings, ports)` にした）、case F の probe の操作（`SampleGameUnitPlayProbe` の `ReadRetention`・`InstallFiller`・`SetBudget`・`MoveDirectory`）。
  - driver: `tools/s43c3-cache-retention.ps1`（`tools/s43c2-cache-repair.ps1` の写し。F1・F2F5・Cleanup）。
  - 文書: 13 章（配信 cache の行、transaction と予算の段落、「保持の根と利用の順」、「保持の記録」、「組の確認」、先読みの回収の順と A1-19 の (a)〜(d)、保証しないこと、log の書式、古い install、まだ保証しないことの cache の項と §2.4 の項）、35 章（「cache の保持の根」の項。A1-17・A1-16）。
  - 行数: `ContentCacheStore.cs` は 602 行（§3 の見込み 560 より多い。`CheckDemandFits` と `MakeRoom` の確認を同じ file に置いた）。`ContentRetentionHost.cs` は 254 行（見込み 190。port の既定の実装と XML 文書の分）。他は見込みの範囲。
- 決めた事（設計判断を増やさない範囲の実装の選択）:
  - 組の確認の下限は単位の content の bytes（索引の `ContentBytes`）で、単位ごとの予約の上乗せ（transport.json・receipt・印）を含まない（A1-11 の「下限」の読み）。このため `D.ContentUnitAcquisitionTests.BudgetThatCannotHoldTheSet_FailsInsteadOfEvictingAnAncestor`（予算 = 4 単位の directory の bytes − 1）は確認を通り、今までどおり祖先を入れてから u1 で失敗する（期待は変えていない）。
  - AC7 (h) の `U.ContentUnitDemandTests.DemandSetCheck_ReservesNoIndex`: 供給は登録の前の検証で索引の写しを digest で読むので、(g2) の「同じ path の違う bytes の写し」を要求の全体に置けない（置くと検証が失敗する。初回の run で確かめた）。組の確認と取得の間だけ違う bytes にし、供給の test の口 `AfterAcquiredForTest`（取得の後・検証の前）で元の bytes に戻す形にした。口の中で写しが違う bytes のままだった事を assert する。
  - AC7 (j) の `U.ContentUnitDemandTests.SetCheckFailure_IsReadFromTheSupplyFailure`: 単位 fixture は content が小さく、組の下限と単位ごとの予約の間に区間を置けないので、空きの無い cache で組を要求して供給の実際の失敗（組 `Failed`、例外の `CapacityHolders`、単位が 1 つも入らない）を読む形にした。「u1 だけ入らない」形の区別は `D.ContentUnitAcquisitionTests.InfeasibleSet_EvictsNothingAndInstallsNothing`（`SupplyDemand` の TestCase）が見る。
  - 読めない pin（`ContentPinRead` の `Problem` が空でない）の時、host は選択の根を宣言しない（`ContentRetentionHost.cs:126`。前の根を変えない）。A1-17 (1) が決めていない場合で、外す（null の宣言）より守る側に倒した。宣言が `Written` でないので、合間の回収もその回は見送る（A1-16）。発見 C の「読み方の確定」を差し戻しの修正で記録した（凍結条件の合否を変えない）。
  - T1 の filter に、§5 の起点の filter の外で変えた型を参照する test を足した: `OneStarMaker.Tests.BuildContent.Distribution.ContentRetentionRecordsTests`（新規。起点の名前に当たらない）、`OneStarMaker.Tests.BuildContent.Distribution.HttpContentOriginTests`（予算と known-good に触れる）、`SampleGame.Tests.Editor.Build.ContentAcquireLauncherTests`（`ContentAcquirePorts` を変えた）、`SampleGame.Tests.Editor.Build.ContentUnitAcquireStepTests`（単位の取得の結果の型）。
- 失敗の注入の初回確認（§5「失敗の注入」）: 成立。別の handle が `FileShare.Read` で `usage.json` を開いたままにすると、store の読みは通り、置き換えだけが失敗する。`D.ContentCacheRetentionTests.FailedUsageWrite_DoesNotFailTheInstall`（3 つの枝）と `U.ContentUnitDemandTests.FailedPromotion_*` は、注入の下で bytes が前と同じ事と、注入なしの対照で bytes が変わる事を assert して `Passed`。internal の継ぎ目は足していない。
- T1:
  - 最終: `TestResults/b-t1-final/97fa2a83-1525-4b78-b201-5c25e14f32aa/results.xml`（filter は `TestResults/t1-filter.txt` と同じ。§5 の起点 filter に上の 4 つを足した物）。994 件、994 Passed・0 Failed・0 Skipped・0 Inconclusive。step は `passed`・exit 0、XML は完成、強制の停止なし。対象 head は `ca5afbaa` の tree と同じ（`9e5ffbcb` は driver だけを変えた）。§5 の表の test 名（79 個）は全て XML に在って `Passed`。
  - 途中の run（証拠にしない）: `TestResults/b-t1-1`（新しい test の `Assert.ThrowsAsync` が main thread を塞いで止まった。CIM の Terminate で止め、`stall-note.json` を残した。`ContentCacheRepairTests` の注記と同じ原因で、`await` で受ける形に直した）、`b-t1-2`（compile error: using の欠け）、`b-t1-3`（994 件中 987 Passed・7 Failed。下の期待を変えた 4 件と、test の誤り 3 件を直した）、`b-fix1`・`b-fix2`（直した class だけの確かめ）。
- 期待を変えた既存の test:
  - `OneStarMaker.Tests.Editor.Build.Units.ContentUnitPrefetchReclaimOrderTests.ALaterReuse_DoesNotRenewTheOrder` → `ALaterReuse_RenewsTheOrder`（名前と期待。後の要求が group に着くと順が進むので、確保が消すのは pair。§4 の表のとおり）。
  - `…ContentUnitPrefetchReclaimOrderTests.PreexistingUnits_AreNotPromoted_AndGoBeforeTheSessionEntries`（期待だけ。前からあった pair も、この session の要求（u4 の組）が group の後に着くので後ろになり、確保が消すのは group。§4 の表の「この session の要求が着いた entry は後ろ」）。名前は §4・§5 の表に合わせて変えていない。
  - `…ContentUnitPrefetchReclaimOrderTests` の残りの 4 件: 期待は変えていない（供給に順の列を渡す setup は元から test に無く、同じ答えを cache の記録から読む）。
  - `OneStarMaker.Tests.Editor.Build.Units.ContentUnitPrefetchTests` の log の行の期待（`ExpectedLine`。`EndLogs_AreWrittenOnTheMainThread_InTheRecordedForm` ほか）: 末尾に `usageRecord=` の欄を足した。
  - `OneStarMaker.Tests.BuildContent.Distribution.ContentCacheSweepTests`: `UnreadableKnownGood_ProtectsEveryValidEntry`・`UnreadableKnownGood_IsNotOverwrittenByMarkKnownGood`・`HiddenKnownGood_ProtectsEveryValidEntryAndIsNotOverwritten` を外し、同じ主張を `roots.json` に対して `D.ContentCacheRetentionTests.UnreadableRoots_ProtectEveryValidEntryAndAreNotOverwritten` に移した。`RetiredKnownGoodFile_IsSwept` を足した。一時 file の名前を `roots.json.*.tmp` にした。
  - `OneStarMaker.Tests.BuildContent.Distribution.ContentAcquisitionTests.CorruptKnownGood_IsSweptAndTheTargetIsAcquired` → `CorruptRoots_IsSweptAndTheTargetIsAcquired`（壊れた `roots.json`）。
  - `ContentCacheDamageTests`（control の名前の分類）、`ContentAcquisitionRulesTests`（真偽から意図への写し）、`ContentCacheFixture`（`T11BrokenKnownGood` → `T11BrokenRoots`、意図の引数）、`ContentCacheRepairTests`・`ContentCacheSweepTests` の `evict: false`（→ `ContentAcquisitionIntent.Speculative`。setup だけ）、`ContentHttpArtifactSourceTests`・`SampleGame.Tests.Editor.Build.BuildContentDirectoryIntegrationTests`（`MarkKnownGood` → `DeclareSelection`）。
- 動作確認（case F、1 回。判定の入力にしない）: 対象 head `ca5afbaa`（実装の commit。driver の記録の欠陥 2 つを直した `9e5ffbcb` は製品と probe を変えていない）。`pwsh -NoProfile -File tools/s43c3-cache-retention.ps1 -RunId b-f1 -Head ca5afbaa`、run の root は `TestResults/scenario/s43c3/b-f1/`（`driver.jsonl`、証拠は `evidence/F1/1/`・`evidence/F2F5/1/`。checkout X は 基盤が用意した checkout（`osm-v` の `s43c3-X`）、外部 root は 基盤の外部 root の `s43c3/b-f1`）。F1・F2F5・Cleanup とも `base=ok`、Editor は自然終了（強制なし、終了コード 0）。検証経路の期待との差は無い（合否は書かない）。
  - 未知の経路 (i)（probe が組み立てた詰め物の manifest を Framework の installer に渡す）: 成立。`X`・`Y` とも `Acquired`。
  - 未知の経路 (ii)（取得元を止めた状態で、pin なしの Play が選んだ base の記録の revision で入る）: 成立。F4 で取得元の directory を退避し（`originExists=false`、設定の取得元は 1 つ）、F5 は `EnteredPlay`・同じ revision・`indexSha256` が索引の digest。pin の file は置いていない。
  - `Other_F2` は空。`Used_F2` = common・OutGameScene・InGameScene・Season_Spring（bootstrap は common・OutGameScene）、`Spec_F2` は空（F2 の先読みが入れた InGameScene・Season_Spring は同じ Play の要求が着いた）。よって `S = 0`、`G = 8 MiB`（この run は「投機を先に回収する」事の証明にならない。§5 のとおり不成立にはしない）。
  - (1) `roots.json` の持ち主は checkout X の `unity` の path を driver と同じ規則で正規化した名前（driver の正規化と同じ）、contentSet `spring-full`、revision R `20261209T172052585Z-dfaea1a4dfdd4ae1a8ed73a7827bc441`、digest は取得元の索引の SHA-256 `3b8b303e…7ab1c`。選択と起動の両方の根が在り、起動の根の名指しは common・OutGameScene（record の `bootstrapUnits` と同じ）。
  - (2) F2 の `budget.json` は 10737418240。
  - (3) F2 の `Inspect` で `Used_F2` の 4 単位は全て `Used`（順 5〜8）、根の持ち主を持つ。
  - (4) `S=0`・`G=8388608`・`X` の directory 8389612 bytes・`U1=18652668`・`B=22846972`・`S < G/2`。`Y` の directory 8389612 bytes、`Y` の前後の使用量は 18652668 のまま。`X` の `installedUtc`（17:27:47）は `Used_F2` の全ての単位（17:26:14〜17:26:24）より後。
  - (5) `Y` は `Acquired`。`Y` の前後の installed の差で消えたのは `probe-filler/filler-x` だけで、`Used_F2` は全て在る。`LastSweep` の `Area=Installed` の `Deleted` は `probe-filler/filler-x`（`Evicted (Used).`）だけで、差と同じ。
  - (6) F2・F5 とも record は `EnteredPlay`・`directory`・`Units`・revision R・`indexSha256` と `candidateDigest` が (1) の digest。季節の Stable（InGameSession・Spring_Cell_0_4）と記録（Spring_Cell_0_4・Spring_Lighting・PlayerScene）が両方の Play に在る。
  - (7) F4 の後の Editor log（`f5-editor-log.txt`）に `kind=Request` の行が 2 件（InGameScene・Season_Spring）、どちらも `Succeeded`・`deliveredBytes=0`・`alreadyInstalled=1`・`failure=` なし・`usageRecord=ok`。どの supply の行にも `usageRecord=failed` は無い。
  - (8) F5 の後の `budget.json` は 22846972（`B` のまま）。F5 の入口の行に、記録と設定（10 GiB）の違いの警告が出た。
  - (9) 窓のある Editor の log に合間の回収の行が 1 回（`[ContentRetention] idle reclaim skipped: the cache root has no installed content.`。Editor の起動の時点で cache は空）、F1 の batch の log には 0 件。
  - driver の欠陥（`9e5ffbcb` で直した。記録だけで、製品・probe・手順は変えていない）: receipt の `installedUtc` を `ConvertFrom-Json` が地域の書式の時刻の文字列に変えていた（上の (4) の時刻は原記録の receipt で読める）、F5 の `requestLines` が `-split` を関数の引数と解釈して空だった（上の (7) は保存した `f5-editor-log.txt` から数えた）。直した 2 つの式は、この run の証拠で offline に確かめた（2 件・ISO の文字列）。
- 静的検査: `pwsh tools/contract-audit.ps1` errors=0 warnings=0。`pwsh tools/docs-audit.ps1` errors=0（warnings 3 件は他の HANDOFF の既存の物）。AC17 (d) の検索（`unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/` に `_speculative`・`_acquireOrder`・`reclaimFirst`・`acquireOrder`・`ReclaimFirstRevisions`・`AcquireOrderRevisions`）は 0 件。

### 差し戻し 1 巡目の修正（2026-12-10）

- 修正 commit: `94313b33`（base は `9e5ffbcb`。`810cee86` までの HANDOFF の記録の上に切った）。変えた file は 4 つ: `ContentCacheStore.cs`・`ContentCacheStore.Retention.cs`（製品）、`ContentUnitAcquisitionTests.cs`（test）、`13-resource-system.md`（文書）。新しい事実の分類は 2 件とも B 適応（凍結した I2・I4 と A1-11 の規則に実装・文書を揃える直しで、§2.1 の「回収できる量」と A1-11 の定義、公開 API・状態・所有・依存は変えていない）。
- B-1（文書だけ）: 13 章の 2 か所（「回収の順」と「保持の記録」）を、I4 と実装（`ReadRetentionUnsafe` が判定できない・別の版の `usage.json` を記録なしとして読む）に揃えた。「利用の記録が判定できない時は、記録が無い時と同じに読む（全て利用済み・順 0、順は `installedUtc` の順に落ちる。候補は作り、追い出しは起きる）」と書き、候補を作らないのは先読みの確保と根の記録が判定できない時だけにした。書き換えないこと（`SetBudget` は `RecordUnreadable`）は変えていない。
- B-2（製品）: `CheckDemandFits` は、同じ bytes の索引の写しが在って索引の予約を 0 と数えた時、その revision の写し（索引と単位の記録）を回収できる量に数えない（`ReclaimableUnsafe` の `keptCopy`）。写しを「残る」と「消える」の両方に数えていたのを、残る側だけにした。回収した後の状態で数えて予約を全ての bytes にするのと、索引の分は同じ答えになる。I2 の組の下限（「その入口が実際に予約する索引の写しの bytes」）の読みは変えていない。供給の要求（`indexBytes` が null）・写しの bytes が違う時・`MakeRoom`（install・写しの確保・`Evict`）は変わらない。13 章の「組の確認」の文に、この数え方を 1 句足した。
- 決めた事: 写しを数えないのは、組の確認が予約 0 と数えた revision（組の contentSet と revision）の写しだけにした。単位の記録の写しも一緒に数えない（最後の単位と一緒に消える同じ写しの組なので、索引だけを外すと半分だけ二重に数える）。単位の記録の写しは上乗せ（I2 の外）なので、確認を厳しくする側にだけ効く。
- test: AC7 (g) の名指しの test `D.ContentUnitAcquisitionTests.SetCheck_ReservesTheIndexLikeWriteRevisionIndex` に TestCase `g4-same-copy-of-a-revision-whose-units-are-all-candidates` を足した（名前と置き場は変えていないので §5 の表は直していない）。形: u1 の組を取った後に祖先の common・boot の entry を消し（祖先が前に回収された後の形）、revision に残る単位（group・u1）と目的 build の `c1` が全て候補、同じ bytes の写しが在る cache で、組 `[u2]`（common・boot・u2）を取る。予算は「写しを予約 0 と回収できる量の両方に数えると確認を通る」「写しを残すなら候補を全て回収しても入らない」「写しも消えるなら索引の書き直しで入らない」の 3 つを自分の原値で assert する値。期待: `UnitFailed`・理由に `BudgetUnsatisfied`・`Units` 0 件・追い出し 0 件・`c1` の bytes が同じ・group と u1 が在る・写しの bytes が同じ。
- 対照の run（直しの前の振る舞いの確認。証拠にしない）: 製品の直しだけを戻した tree で、名指しの test の限定 filter（`OneStarMaker.Tests.BuildContent.Distribution.ContentUnitAcquisitionTests.SetCheck_ReservesTheIndexLikeWriteRevisionIndex`）を流した。`TestResults/b-r1-control/f59b7bd5-31a6-4368-91e5-2198d4c5d18e/results.xml`: 4 件中 3 Passed・1 Failed（g4）。g4 は `Expected: UnitFailed / But was: Incomplete`、理由は「The units common, boot, u2 were installed, but the revision index copy could not be saved (BudgetUnsatisfied …)」で、発見 C の B-2 の順序（候補を消して単位を入れてから、索引の写しの確保が追い出し 0 件で失敗する）と同じ。run の後に直しを戻し（`git apply`）、下の T1 はその tree で流した。
- T1:
  - 最終: `TestResults/b-r1-t1-final/89e9bfae-8334-421c-bce5-99f736a765d4/results.xml`（filter は §6 の T1 と同じ `TestResults/t1-filter.txt`）。995 件（前回の 994 件に g4 の 1 件）、995 Passed・0 Failed・0 Skipped・0 Inconclusive、root `Passed`。step は `passed`・exit 0、XML は完成、強制の停止なし（見張りの `forcedStop` 偽）。対象の tree は `94313b33` と同じ。
  - 途中の run（証拠にしない）: `TestResults/b-r1-t1`（995 件中 994 Passed・1 Failed。g4 の fixture の前提の assert（単位の記録の写しが在る）が誤りで、この fixture の索引は単位の記録の写しを置かない。前提の assert を外した。写しの bytes は在れば数え、無ければ 0）。
- 動作確認（case F）: 流し直していない。理由: B-1 は文書だけ。B-2 で答えが変わるのは、公開の組の取得（索引の bytes を渡す入口）で予約する単位が 1 つ以上あり、かつ同じ bytes の写しが既に在る時だけである。case F の F2 は空の cache から始まり、最初の取得の時点で写しは無い（直しの前と同じ数え方）。F2・F5 の supply の要求は `indexBytes` が null で変わらない。F5 の単位は全て installed（`alreadyInstalled` が `units` の数と同じ）で、予約 0 で確認が直しの行の前に戻る。F3 の詰め物は installer の `MakeRoom` を通り、`CheckDemandFits` を通らない。よって直しは case F の操作・観測の経路に届かない。
- 静的検査: `pwsh tools/contract-audit.ps1` errors=0 warnings=0（修正の後の tree）。`pwsh tools/docs-audit.ps1` errors=0（warnings 4 件は §7/§8 が埋まった HANDOFF の harvest の頃合いの既存の警告で、この HANDOFF を含む）。

## 7. Phase C

### 発見 C（2026-12-10、差し戻し）

- 種別・入力: 発見 C。implementation base `443272d5` / head `9e5ffbcb` の commit 固定の完全な差分（引き継ぐ commit `f2793ded`。`9e5ffbcb` からの差分が HANDOFF だけである事を確かめた）。evidence bundle・stage は使っていない（未生成）。
- 担当: Anthropic の Claude Opus 5.5。進行役が起こした非対話の CLI session で、実装と動作確認の session とは別（subagent は使っていない）。実装と同じ系列なので、共通の盲点がありうる。
- 読んだ範囲: §0〜§6（§2.6・§5.1 を含む）、Framework の製品の差分（`Distribution/` の保持の記録・順・容量の確保・取得の意図・組の確認、供給）、SampleGame の host と配線、AC の主な test、13 章・35 章の差分。probe と driver は手順の流れだけを読んだ。
- 実行した確認（Unity は流していない）:
  - `pwsh tools/contract-audit.ps1`: errors=0 warnings=0。
  - §5 の表の test 名 79 個が head の code に在り、§6 の T1 の XML（994 件、994 Passed・0 Failed・0 Inconclusive、root `Passed`）で全て `Passed`。§6 の記録と合う。
  - AC17 (d) の検索（`unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/` で `_speculative|_acquireOrder|reclaimFirst|acquireOrder|ReclaimFirstRevisions|AcquireOrderRevisions`）: 0 件。判定 C の検索の代わりにはしない。
  - §3・§4 が「diff に出れば違反」とした file（`PlayEntryCandidates.cs`・`InstalledRevisionVerifier`・`ContentRevisionGate`・`ContentDirectorySession`）と asmdef は差分に無い。`ContentDeliveryFiles.cs` の変更は `ReadJson` の欄の検査（`KnownGoodFile` を 3 つの記録へ置き換えた帰結）だけで、`VerifyTree` は変わっていない。
  - 新規・変更の Unity 側の `.cs` は全て先頭が `#nullable enable` で、`record` は無い。
- 構造適合: 責務マップと合う。依存の向き・asmdef・Runtime と Editor の境界は計画どおり。行数の説明（分割の命令ではない）:
  - `ContentCacheStore.cs` は 602 行（500 を超え、見込みは 560）。回収できる量の算出は `ContentEvictionPolicy.Reclaimable` に寄せてあり、残ったのは transaction・片付け・file の読みを伴う `MakeRoom` の確認と `CheckDemandFits` で、状態を持たない policy へは移せない。§3 の「超えたら寄せる」はこの範囲で満たしたと読む。
  - `ContentCacheStore.Retention.cs` は 447 行（見込みは 280）。取得の意図・利用の記録の結果・組の単位の internal の型 3 つと、記録の読みの共通の関数 `ReadControlRecord`（§3 は Sweep.cs に置くとした）の分で、変更理由は「保持の記録の読み書き」の 1 つのまま。分割は要らない。
- 阻害の指摘（B へ戻す。どちらも B 適応で直せると読む）:
  - **B-1 13 章が、読めない `usage.json` の時の振る舞いを実装・凍結条件と逆に書いている。** 違反根拠: I4（「判定できない・別の版の `usage.json`・`budget.json` は、記録が無い時と同じに読み」）と §4 の 8（13 章の契約を凍結した決定へ書き換える。harvest もこの文に頼る）。一次証拠: `13-resource-system.md:334`〜`:335`「先読みの確保と、利用の記録・根の記録が判定できない時は候補を作らない」、`:386`〜`:387`「判定できない・別の版の `usage.json` の時は候補を作らず」。実装は `ContentCacheStore.cs:407` で候補を空にするのが `RootsUnreadable` の時だけで、読めない `usage.json` は `ReadRetentionUnsafe`（`ContentCacheStore.Retention.cs:327`）が記録なし（全て利用済み・順 0、`InstalledUtc` の順）として読み、追い出しは起きる。公開の契約が実際より強い保護を約束している。直し: 2 か所の文を「記録が無い時と同じに読み（順は `installedUtc` の順に落ちる）、書き換えない」に揃える。
  - **B-2 公開の組の取得の組の確認が、同じ bytes の索引の写しを「予約 0」と「回収できる量」の両方に数え、入らない組で追い出してから失敗する。** 違反根拠: I2（「入らない要求は、正常な entry を 1 つも消さずに失敗する」。組の下限は「その入口が実際に予約する索引の写しの bytes」を足す）。一次証拠: `CheckDemandFits` は同じ bytes の写しが在れば索引の予約を 0 にし（`ContentCacheStore.cs:457`）、同じ候補で回収できる量を数える（`:468`）。回収できる量は、installed の単位が全て候補である単位の revision の写しを足す（`ContentEvictionPolicy.cs:49`）ので、組の revision の写しが「残る（予約 0）」と「消える（回収できる）」の両方に数えられる。順序: contentSet `A` の単位の revision `R` に、installed の単位は `R.u.sib` だけ（組の単位とその祖先は installed でない。例えば祖先が前に回収された後）で、`R` の索引の写し（`C` bytes。新しい索引と同じ bytes）が在り、他に候補でない物（根の entry など）`P` が在る。予算 `B` を `P + b + 上乗せ ≤ B < P + b + C`（`b` は組 `[u1]` の content の bytes、`C` は上乗せより大きい）に置いて、`ContentUnitAcquisition.AcquireAsync` で `[u1]` を取る → 組の確認は `使用量 + b − (sib + C) = P + b ≤ B` で通る → `u1` の確保が `R.u.sib` を回収し、最後の単位なので写しも消える（`ContentCacheStore.Units.cs:160`〜`:173`）→ `u1` が入る → `WriteRevisionIndex` は `C` の予約が要り、候補が無いので追い出し 0 件で `BudgetUnsatisfied` → 組は `Incomplete`。全てを回収した状態では `P + b + C > B` で入らない組なのに、正常な `R.u.sib` が消えた。I2 の「この不変条件の外」（上乗せ・別の process・削除の拒否）のどれにも当たらない。AC7 (g1) は祖先（common・boot）が installed で保護されるので、`R` の単位が全て候補にならず、この形を通らない。直しの方向（B 適応の範囲と読む。違えば A へ返す）: 索引の予約を同じ bytes の写しのために 0 と数えた時は、その revision の写しを回収できる量に数えない（回収した後の状態で数えるなら、予約を全ての bytes にするのと同じ）。供給の要求（`indexBytes` が null）には効かない。AC7 の名指しの test（`D.ContentUnitAcquisitionTests.SetCheck_ReservesTheIndexLikeWriteRevisionIndex`）に、この順序の TestCase（追い出し 0 件・`UnitFailed`・`Units` 0 件）を足して示す。
- 後続スライスの入力（現スライスでは実装しない）:
  - host の `RecordedBudget` は store の `Inspect` を丸ごと呼ぶ（`ContentRetentionHost.cs:48`）ので、Play の押下ごとに宣言の transaction に加えて木の走査が 1 回増える（候補の選択の `Inspect` と合わせて 2 回）。§4 の「Play の入口の同期の区間に、利用者が気づく待ちを足す」に当たるかの実測は §6 に無い。今の観測で待ちを示す証拠は無いので阻害にしない。確保・観測のたびの木の走査の費用として S4-3c-4（`CONTENT_CACHE_STRATEGY.md` §6.1）へ送る。予算の記録だけを読む internal の口にすれば走査は要らない。
  - `ContentUnitSupplyException` は base から `internal` の型なので、A1-12 の `public` の `CapacityHolders` は外の利用者から読めない。公開面の扱いは観測の UI（S5）の入力にする。
- 読み方の確定（凍結条件の合否を変えない）: host は読めない pin の時に選択の根を宣言しない（`ContentRetentionHost.cs:126`。前の根を変えない）。A1-17 (1) が決めていない場合で、外す（null）より守る側に倒しており、合間の回収もその回は見送る。B は差し戻しの修正の時に、この選択を §6 の「決めた事」に足す。
- 判定必須のうち未実行: 全て（判定 C が GO 候補 head で取る）。
- B と発見 C の差し戻しの巡: これを受けた修正が 1 巡目（上限 4 巡）。
- 全回帰ゲート: 未実施

### 発見 C（修正差分の確認、2026-12-10）

- 種別・入力: 発見 C（差し戻し 1 巡目の修正差分の確認）。引き継ぐ commit `9c50c91b`（開始時の HEAD と一致、作業ツリーは clean）。対象は `9e5ffbcb..94313b33` の HANDOFF を除く 4 file（`ContentCacheStore.cs`・`ContentCacheStore.Retention.cs`・`ContentUnitAcquisitionTests.cs`・`13-resource-system.md`）。`94313b33..9c50c91b` は HANDOFF だけである事を確かめた。
- 担当: Anthropic の Claude Opus 5.5。進行役が起こした非対話の CLI session で、1 巡目の発見 C・実装の session とは別（subagent は使っていない）。実装と同じ系列なので、共通の盲点がありうる。
- 実行した確認（Unity は流していない）:
  - `pwsh tools/contract-audit.ps1`: errors=0 warnings=0（`94313b33` と同じ tree）。
  - §6 の 2 つの XML を読んだ（`osm-c3b` の worktree の `TestResults/` に在る）。T1 の最終 `b-r1-t1-final/89e9bfae-…/results.xml`: total 995・passed 995・failed 0、root `Passed`、g4 の TestCase は `Passed`。対照 `b-r1-control/f59b7bd5-…/results.xml`: total 4・passed 3・failed 1、g4 は `Failed`。§6 の記録と合う。
  - 読めない `usage.json` の扱いの突き合わせ: 候補を空にするのは `RootsUnreadable`（`ContentCacheStore.cs:349`・`:407`・`:467`）と先読みの確保・測れない使用量だけで、利用の記録の読めなさは条件に無い。13 章で `usage.json` の扱いを書く行（`:254`・`:327`・`:333`〜`:336`・`:385`〜`:388`）に、候補を作らないと書く所は残っていない。
- **B-1: 閉じた。** 13 章の 2 か所（`:333`〜`:336`、`:386`〜`:388`）が「記録が無い時と同じに読む（`installedUtc` の順に落ち、追い出しは起きる）、書き換えない」になり、I4 と実装に合う。候補を作らない場合は先読みの確保と根の記録が判定できない時だけで、これも実装と合う。
- **B-2: 閉じた。** `CheckDemandFits` は同じ bytes の写しが在って索引の予約を 0 と数えた時、その revision（組の contentSet と revision）の写しを `ReclaimableUnsafe` の `keptCopy` で回収できる量から外す（`ContentCacheStore.cs:457`〜`:470`、`ContentCacheStore.Retention.cs:425`〜`:438`）。1 巡目の順序（候補を全て回収すると写しも消えて索引の書き直しが要る組）では、確認が「写しが残る状態」の和（使用量 + 組の content − 候補）で判定するので、入らない組は追い出し 0 件で `UnitFailed` になる。写しが消える状態の和は、索引の分だけ見ればこれと同じ値（写しの `C` を回収して `C` を予約し直す）で、どちらの状態でも I2 の下限は越えない。`MakeRoom`（install・写しの確保・`Evict`）と供給の要求（`indexBytes` が null）の呼び方は変わらない（`:349`・`:411` は引数なし）。test の g4 は、1 巡目の順序の形（祖先の common・boot を消し、revision に残る group・u1 と `c1` が全て候補、同じ bytes の写しが在る）で、前提の 3 つの assert と、追い出し 0 件・`UnitFailed`・group と u1 と写しが残る事を見る。対照の run で、直しの前の tree で g4 が `Incomplete` に落ちる（1 巡目の順序が再現する）事が XML で確かめられる。
- 新しい阻害の指摘: なし。
- 読み方の確定（凍結条件の合否を変えない）: B が「決めた事」で単位の記録の写し（`.units/`）も一緒に外した分は、写しが消える状態で数える時より、確認を最大でその revision の `.units/` の bytes だけ厳しくする。この幅で入る組を拒みうるが、写しが消える状態では新しい組の単位の記録の写しを書き直す上乗せ（I2 の外。取る前に分からない）が要り、凍結した AC で入る事を求めている形でもないので、阻害にしない。§6 の「決めた事」の記述（確認を厳しくする側にだけ効く）と合う。
- 1 巡目の「読み方の確定」（読めない pin で選択の根を宣言しない）は、B が §6 の「決めた事」に記録した（§6 の差し戻し前の「決めた事」の項）。
- 後続スライスの入力: 1 巡目のとおり（追加なし）。
- 判定必須のうち未実行: 全て（判定 C が `94313b33` で取る）。
- B と発見 C の差し戻しの巡: 1 巡目で収束した（上限 4 巡）。
- 全回帰ゲート: 未実施

### 判定 C（2026-12-10）

- **判定: GO**（GO 候補 head `94313b33`。AC1〜AC18 が全て成立）。
- 種別・入力: 判定 C。引き継ぐ commit `f8bbc168`（開始時の HEAD と一致、作業ツリーは clean。`94313b33..f8bbc168` は HANDOFF だけ、`94313b33` は HEAD の祖先、PR #257 の状態ブロックの `引き継ぐ commit`・implementation base / head と一致）。PR の timeline に、外部実装レビューなど判定の前に読むべき新着は無かった。全ての run は `f8bbc168` の checkout（`unity/` の tree は `94313b33` と同じ）、case F は checkout X を `94313b33` にして取った。
- 担当: Anthropic の Claude Opus 5.5。進行役が起こした非対話の CLI session で、実装・動作確認・発見 C の session とは別（subagent は使っていない）。実装と同じ系列なので、共通の盲点がありうる。
- 証拠の置き場（この checkout の `TestResults/`、git の外）: 限定 run `c-limited/`、patch の run `c-judge/`（`patches/` の patch の file、`runs/<patch>/` の run、`patch-runs.jsonl`（patch ごとの head・変えた file・filter・時刻・戻した後の clean）、`patch-table.md`・`patch-report.json`（名指しの TestCase の XML の fullname・結果・落ちた assertion の文・patch なしの結果）、`make-patches.py`（patch の生成）・`run-patches.ps1`・`read-patch-runs.py`、`ac17d-search.txt`、`limited-table-check.txt`）、case F `scenario/s43c3/c-f1/`。
- **(1) 受け入れ条件の表の test の限定 run: 成立。** filter は `TestResults/t1-filter.txt`（§6 の T1 と同じ集合）。`c-limited/826ecf5f-8c8c-4885-8673-abf609f6f46a/results.xml`: 995 件、995 Passed・0 Failed・0 Skipped・0 Inconclusive、root `Passed`。step は `passed`・exit 0、見張りの `forcedStop` 偽（自然終了）、所要約 29 分。§5 の表の test 79 個は全て XML に在って全ての case が `Passed`（`limited-table-check.txt`）。
- **AC17 (d) の検索: 該当 0 件。** `grep -rnE "_speculative|_acquireOrder|reclaimFirst|acquireOrder|ReclaimFirstRevisions|AcquireOrderRevisions" unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/` の終了コード 1（出力なし。`ac17d-search.txt`）。
- **(2) 誤った実装の patch の run: P1〜P45 の全ての言明で、名指しの test が赤になった。** patch は言明から書き（`make-patches.py`）、1 つずつ当てて名指しの test を含む class の限定 filter で流し、戻した後に working tree が clean である事を確かめた。全ての run で compile error 0、XML は完成、強制の停止なし。名指しの TestCase は全て、同じ fullname が patch なしの限定 run で `Passed`。patch ごとの diff・head・XML の fullname・落ちた assertion の文は `patch-table.md` にある。読みを要した patch は次のとおり（どれも §5 の「殺した」の規則の当てはめで、分類は変えていない）:
  - P15: 最初の patch は単位の content を最初の単位だけにしたが、公開の組の取得の索引の bytes を足したまま残した。この形は名指しの test の `SupplyDemand` の case だけを赤にし、`PublicSet` の case は緑だった（この fixture では最初の単位 + 索引で既に入らない）。言明は「最初の単位の bytes **だけ**で行う」なので、索引も足さない形 P15L を書いて流し、`PublicSet`・`SupplyDemand` の両方が期待の assertion（「単位の取得を始めていない」）で赤になった。P15 の判定は P15L で行う。最初の run は記録として残す（索引の bytes を数えたまま単位を最初の 1 つに絞る誤りは、公開の入口の case では見えない）。
  - P29: 最初の patch（回収できる量の算出そのものから写しを外す）は、名指しの test の中の AC15 の assert（`Inspect().ReclaimableBytes` が写しを含む）で落ち、AC7 (d) の期待の assertion（拒まれずに `Acquired`）まで届かなかった。§5 の「別の assertion での失敗」に当たりうるので殺したに数えず、同じ言明を入るかの確認（`MakeRoom`）の回収できる量にだけ写しを数えない形 P29M で流した。P29M は AC7 (d) の assertion（`Expected: Acquired / But was: ArrivalFailure`、理由は何も追い出さずに `BudgetUnsatisfied`）で赤になった。P29 の判定は P29M で行う。
  - P13: 「足すだけで古い選択の根を残す」を素直に書くと、同じ持ち主・contentSet に選択の根が 2 件ある記録が内容の検査で確定した破損になり、片付けが記録ごと消す（古い根が残らず、言明が実現しない）。古い根が効き続けるよう、選択の根の重複を拒む検査も外す形で書いた（run は 1 回。`replace`・`clear` の両方が期待の assertion で赤）。
  - P4: 名指しの test の「前提: group は投機」の assert で落ちた。言明が入れる誤り（先読みの公開が投機を記録しない）を直接見る assert で、AC3 の文の「（投機）」に当たり、誤りに無関係な setup の失敗ではない。言明のどの写し方でも記録が無ければ分類は利用済みになり、この assert で止まる。殺したと数えた。
  - P5・P35・P38: 期待の assertion が見る操作そのもの（P5 は session 2 の要求の組、P35 は既に在る entry への要求の取得、P38 は記録の予算で入るはずの install）が、patch の誤りによる例外（P5 は候補が無く何も追い出さない `BudgetUnsatisfied`、P35 は利用の記録の失敗、P38 は manifest の検査の `BudgetUnsatisfied`）で失敗した。P5 は test の注記が「守れば候補が無く失敗する」と決めている落ち方である。殺したと数えた。
  - P36: patch は A1-3 の「読めない記録（判定できない・別の版）」を空で上書きする形。名指しの test の `Version2` の case が期待の assertion（`ReleaseOwner` が `RecordUnreadable` のはずが `Written`）で赤。言明が名指す「判定できない」の 2 case（`Exclusive` は排他で開いたまま、`Hidden` は読みと属性の読みを拒否）は緑のままだが、どちらも置き換えそのものが物理的に失敗するので、誤った実装も正しい実装と同じ戻り値と bytes になる（この fixture では誤りが観測できる差を生まない）。殺したと数えた。
  - 名指しの test の一部の case が緑のままの patch（P2 の (c) 以外、P9〜P11 の他の小項目、P14 の `RootsOnly`、P17 の `Version2`、P18 の `Install` 以外の枝、P25 の `startupFailed`・`blocked`・`source`、P34 の `usage.json` の `Exclusive` 以外、P35 の `AlreadyInstalled` 以外の枝、P40 の `PublicSet`、P44 の (g2) 以外）は、§5 の表が名指した小項目・case か、言明の誤りが届く case（P17 は判定できない記録、P18 は新しい install の公開、P25 は観測中に起動の値を返す entered・closedTwice、P34 は判定できない `usage.json`）が赤になり、誤りが届かない case が緑のままだった。
- **(3) 実機の case F: 観測 (1)〜(9) が全て合う。run の分類は成立**（不成立の条件のどれにも当たらない）。`pwsh -NoProfile -File tools/s43c3-cache-retention.ps1 -RunId c-f1 -Head 94313b3359f2fb08eecfa2cc2a61e315353d1b73`、run の root は `TestResults/scenario/s43c3/c-f1/`（`driver.jsonl`、証拠は `evidence/F1/1/`・`evidence/F2F5/1/`）。F1・F2F5・Cleanup とも `base=ok`、exit 0。revision R は `20261209T212530202Z-85700bddc9024425ad03cac91144c5be`。
  - F1 の batch の Unity は、R を出し終えた（log の `released revision=…`、21:27Z に log が閉じた）後に既知の終了 stall に入った（1 thread のまま CPU 時間が 30 秒で 30 秒増える）。Harness README の停止規則のとおり、親が自分の driver の pwsh、command line が checkout X、作成時刻が case の開始の後である事を CIM で確かめ、`evidence` と同じ run の `base/F1/1/stall-note.json` に値を書いてから Terminate で止めた（戻り値 0、CIM で居なくなった事を確認）。driver の `case-end` は README の注記どおり `exited`・`forced` 偽と書いている。F1 の成果（取得元の R と索引）は止める前に揃っており、観測 (1)〜(9) は F1 の終了の仕方に依らない。stall の原因調査はしていない。
  - (1) F2 の `roots.json`: 持ち主は checkout X の `unity` の path（ローカルの path なので原記録の `roots.json` だけに在る。driver が A1-20 の規則で checkout X の path から作った期待と同じ）、contentSet `spring-full`、revision R、digest `9f4e933b…db1cc`。この digest は取得元の索引の写し（`evidence/F1/1/revision.json`・`evidence/F2F5/1/revision.json`）を判定 C が `sha256sum` した値と一致。選択の根と起動の根の両方が在り、起動の根の名指しは `common`・`OutGameScene`（F2 の Play record の `bootstrapUnits` と同じ集合）。
  - (2) F2 の `budget.json` は 10737418240。
  - (3) `Used_F2` = common・OutGameScene・InGameScene・Season_Spring、`Spec_F2`・`Other_F2` は空（F2 の先読みが入れた InGameScene・Season_Spring は同じ Play の要求が着いた）。F2 の `Inspect` で 4 単位とも `Used`（順 5〜8）で根の持ち主を持つ。
  - (4) `S=0`・`G=8388608`・`X` の directory 8389612 bytes・`U1=18652665`・`B=22846969`・`S < G/2`。`Y` の directory 8389612 bytes、`Y` の前後の使用量は 18652665 のまま。`X` の `installedUtc`（21:49:14Z）は `Used_F2` の全ての単位（21:47:40〜21:47:50Z）より後。`S = 0` なので、この run は「投機を先に回収する」事の証明にならない（§5 のとおり不成立にはしない。証明は AC3 の offline の test が受け持つ）。
  - (5) `Y` は `Acquired`。`Y` の前後の installed の差で消えたのは `probe-filler/filler-x` だけで、`Used_F2` は全て在る。`LastSweep` の `Area=Installed` の `Deleted` は `probe-filler/filler-x`（`Evicted (Used).`）だけで、差と同じ。
  - (6) F2・F5 の Play record とも `EnteredPlay`・`directory`・`Units`・revision R・`indexSha256` と `candidateDigest` が (1) の digest。季節の Stable（InGameSession・Spring_Cell_0_4）と記録（Spring_Cell_0_4・Spring_Lighting・PlayerScene が `stable` かつ `hasRecord`）が両方の Play に在る。
  - (7) F4 の後に取得元の directory が無い（`originExists=false`）、設定の取得元は 1 つ。F4 で記録した長さより後の log（`f5-editor-log.txt`）の `kind=Request` の行は 2 件（InGameScene・Season_Spring）で、どちらも `Succeeded`・`deliveredBytes=0`・`alreadyInstalled=1`・`failure=` なし・`usageRecord=ok`。run の全ての log に `usageRecord=failed` は 0 件。
  - (8) F5 の後の `budget.json` は 22846969（`B` のまま）。
  - (9) 窓のある Editor の log（`base/F2F5/1/editor-1.log`）に合間の回収の行が 1 回（`idle reclaim skipped: the cache root has no installed content.`。Editor の起動の時点で cache は空）、F1 の batch の log には 0 件。
- 検証の後の head の変更: なし（判定の run は全て同じ head。再利用の表は該当なし）。
- 実行の経過（証拠にしない）: patch の run の script は P2 の後に一度止まった（戻した file の中身は HEAD と同じだが、git の stat の判定が残って dirty と出た。戻した後に patch が触った file を `git checkout` で揃えてから clean を確かめる形に直して再開した）。P3 の後にも一度止まった（`-File` 越しに配列を渡したため最初の 1 件だけが流れた）。どちらも run の中身には影響せず、流し直した run は無い。case F は最初の起動で `-Head` に誤った完全な SHA を渡し、driver が事前の検査で止めた（何も起動していない）。
- **取り直し（P2）（2026-12-10）: 殺した。戻した後の clean も確かめた。判定 C の GO は変わらない。** 証拠の監査 1 巡目の B1（§8。前の run の `cleanAfterRevert: false`）による。
  - 担当: Anthropic の Claude Opus 5.5。進行役が起こした非対話の CLI session で、実装・発見 C・判定 C の最初の session・証拠の監査とは別（subagent は使っていない）。実装と同じ系列なので、共通の盲点がありうる。
  - 入力・head: 引き継ぐ commit `207dd446`（開始時の HEAD と一致、作業ツリーは clean。`git diff 94313b33 207dd446 -- . ':!docs'` は空で、製品と test の tree は `94313b33` と同じ）。patch は `TestResults/c-judge/patches/P2.patch` を変えずに使った（SHA-256 `6523f498…2d49`）。前の run `TestResults/c-judge/runs/P2/` は残した。
  - 手順: `TestResults/c-judge-r2/run-p2-r2.ps1`（元の `run-patches.ps1` と同じ手順。`git apply -R` の直後の status と file の blob の照合を足した）。当てる前の `git status --porcelain` が空 → `git apply` → 見張り付きの限定 run → `git apply -R`（exit 0）→ patch が触った file を `git checkout` → `git status --porcelain` が空。変えた file は `unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/Distribution/ContentRetentionRecords.cs` だけ。filter は `OneStarMaker.Tests.BuildContent.Distribution.ContentCacheRetentionTests`。時刻は 2026-12-09T22:16:07Z〜22:19:10Z（UTC）。
  - 戻した後の clean: `git apply -R` の直後の時点で、すでに `git status --porcelain` が空で、作業ツリーの file の blob（`ad0ce67d`）は HEAD の blob と同じだった。`git checkout` の後も空（`cleanAfterRevert: true`）。記録は `TestResults/c-judge-r2/patch-runs.jsonl`。
  - run: 見張りの exit 0、`forcedStop` 偽（自然終了）、XML は完成、compile error 0。69 件のうち 66 Passed・3 Failed（step は test の失敗で `failed`・exit 1）。XML は `TestResults/c-judge-r2/P2/d00ec94e-cf5a-486d-91e0-06762dfb3713/results.xml`。
  - 名指しの TestCase: `OneStarMaker.Tests.BuildContent.Distribution.ContentCacheRetentionTests.RootedOlderEntry_SurvivesAndUnrootedNewerIsEvicted("UnitRoot")`（(c)）が `Failed`。落ちた assertion は test の 82 行目の、追い出されたのが根の無い新しい entry だけである事を見る期待の assertion で、文は `Expected: "set/r2.u.a" / But was: "set/r1.u.a"`（根のある単位の entry が消えた）。patch なしの限定 run（`c-limited/826ecf5f-…/results.xml`）で同じ fullname は `Passed`。`("Selection")`・`("Launch")` は patch でも `Passed`（単位の根の照合に届かない case。前の run と同じ）。§5 の「殺した」の (i)〜(iii) を満たす。
  - 名指し以外の失敗: `FormlessRoot_ProtectsWholeAndUnitEntries` と `RootedRevision_ValidatesWithoutAnyOrigin("Units")`。どちらも単位の根を名前で照合する所に届く test で、patch なしでは `Passed`。前の run と同じ 3 件の構成。読み出しは `TestResults/c-judge-r2/patch-report.json`（`read-p2-r2.py`）。
  - 他の patch・限定 run・case F は取り直していない（取り直しの理由が無い。製品の tree は変わっていない）。
- 判定 C と発見 C の所見を、C' の証拠の監査の入力へ渡さない。C' に渡すのは patch の run の記録と証拠（上の `c-judge/` と case F の run の root、限定 run の XML）である。

### 全回帰ゲート（2026-12-10）

- **結果: 通過**（既知の終了 stall で止めた run の例外と、§5 で凍結した Inconclusive の扱いを当てた。受容した test の失敗は無い）。
- 担当: Anthropic の Claude Opus 5.5。進行役が起こした非対話の CLI session で、実装の session とは別（subagent は使っていない）。
- head: `f302965b`（開始時の HEAD と一致、作業ツリーは clean。`git diff --name-only 94313b33 f302965b` は `docs/handoff/CONTENT_CACHE_RETENTION.md` だけ）。
- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -OutputRoot <この checkout の TestResults/full-gate>`（空 filter、EditMode、`-WithGraphics` なし。runner は `tools/run-tests.ps1`、Unity 6000.6.9f1、`-nographics -batchmode`）。開始の時に動いていた Unity は無かった（`unityAtStart` 空）。1 回だけ流した。
- step（invocation `3ed7f824-2de6-44f5-9926-4d649474a579`）: `status=failed`・`exitCode=1`、`filter` 空、`withGraphics` 偽、compile error 0。`failure` は「Inconclusive のテストがあります」の 1 件だけ。
- XML の件数: total 3885 / passed 3809 / failed 0 / skipped 51 / inconclusive 25、root の result `Passed`。
  - Inconclusive 25 件は全て `SampleGame.Tests.Rendering.Vfx` の test で、理由は全て「この環境では VFX Graph を有効化しない: No graphics device (GraphicsDeviceType.Null)」。§5 の実行条件（描画を要する test の Inconclusive を XML の読みで許す）に当たる。
  - Skipped 51 件は全て `Explicit`（名前を選んで走らせる Player の end-to-end・ContentUnit の case・R8）。
- 終了: XML の完成（23:22:04Z）の後、Unity（PID 22116、親は runner の pwsh PID 2668、command line はこの checkout の `unity` と今回の `results.xml`、作成 22:36:04Z は run の開始の後）が 1 thread のまま CPU 時間が 30 秒で約 29.8 秒増え、既知の終了 stall と一致した。見張りが停止規則どおり CIM の `Terminate` で止めた（23:24:35Z、戻り値 0、居なくなった事を確認）。見張りの summary は `watchExit=0`・`xmlComplete` 真・`forcedStop` 真・`stopConfirmed` 真・`runnerExitedAfterStop` 真。stall の原因調査はしていない。
- 所要時間: run の開始 22:36:02Z から見張りの終了 23:24:36Z まで約 48.5 分（XML の duration 2725 秒、約 45.4 分）。
- 証拠の置き場（この checkout の `TestResults/full-gate/`、git の外）: `watch-summary.json`・`launcher.json`・`runner-stdout.txt`・`runner-stderr.txt`、run の directory `3ed7f824-2de6-44f5-9926-4d649474a579/`（`results.xml`・`step.json`・`unity.log`・`stall-note.json`）。判定 C の evidence bundle と C' の blind bundle には入れない。

## 8. Phase C'

- 独立レビュー: 完了（1 巡目、head `9e5ffbcb`）。阻害の指摘なし。
  - 担当: OpenAI の Codex CLI（`gpt-5.6-luna`、effort medium）の新しい session。実装（Anthropic）・発見 C（Anthropic の別 session）と別系列。発見 C と同時に起こし、発見 C の所見は渡していない。
  - 入力（blind）: 凍結版 `ae1ddb94` の HANDOFF（Phase A snapshot の代わり）、§6 の Phase B の実装結果（`4941e341` の版。所見を含まない）、完全 diff（`0874dc44..9e5ffbcb`、HANDOFF を除く）、head の source、T1 の `results.xml`・`step.json`、工程の規則と `AGENTS.md`。PR は読んでいない。
  - 後続・軽微: N1（§6 の implementation base の記載を `0874dc44` と読んだ）。進行役の読み: diff の起点の `0874dc44` は HANDOFF だけを足した commit で、implementation base は §0 の `443272d5` のまま。証拠の head と worktree の対応は判定 C の記録で確かめる。
  - 見た範囲の制約: 所要は約 5 分・約 20 万 token。diff は hunk の索引と 2 区間を読み、主要な製品の source（`ContentCacheStore`・Retention・供給・host）を全文で読んだ。diff の全行を読んだとは言えない。発見 C が見つけた B-1・B-2 は挙げていない（独立レビューが見落とした欠陥として記録する）。
- 独立レビュー 2 巡目: 完了（修正差分 `9e5ffbcb..94313b33`、HANDOFF を除く）。阻害の指摘なし。
  - 担当: OpenAI の Codex CLI（`gpt-5.6-luna`、effort high。1 巡目の読みが浅かったので上げた）の新しい session。発見 C の 2 巡目と同時に起こした。
  - 入力（blind）: 凍結版の HANDOFF、§6（`9c50c91b` の版。「差し戻し 1 巡目の修正」を含む）、修正差分、`94313b33` の source、修正後の T1 の `results.xml`・`step.json`、自分の 1 巡目の出力、工程の規則と `AGENTS.md`。発見 C の §7 は渡していない。ただし §6 の修正の記録は直した欠陥（B-1・B-2）の内容を書いているので、欠陥の存在自体は入力に含まれる（修正の妥当性の確認として扱い、独立の発見とは数えない）。
  - 読んだ範囲: 修正差分の全体と、`CheckDemandFits`・`ReclaimableUnsafe`・`ContentEvictionPolicy`・`ContentCacheStore.Units.cs`・test の fixture。`keptCopy` の当たる範囲（別の revision・set、候補でない単位が残る revision、片付けで写しが消える時）と g4 の前提の assert が直しの前後を区別する事を確かめた。
  - 軽微: g4 は単位の記録の写しが在る形の実例ではない（この fixture の索引は `.units/` を置かない）。製品の code は同じ revision の索引と `.units/` をまとめて外すので凍結条件の違反ではない。発見 C 2 巡目の「読み方の確定」と同じ読み。
- 証拠の監査（1 巡目、head `94313b33`）: FAIL（阻害の指摘 1 件）。
  - 担当: OpenAI の Codex CLI（`gpt-5.6-luna`、effort high）の新しい session。実装（Anthropic）・判定 C（Anthropic の別 session）と別系列で、実装にも判定にも関わっていない。
  - 入力（blind）: §0 の C' blind bundle（task `s4-3c-3-cprime`、599 file）を進行役が fetch した写しと、その中の `source.zip` を展開した物。発見 C・判定 C の結論と所見、進行役の疑念は入れていない。PR は読んでいない。
  - 阻害の指摘 B1: `evidence/c-judge/patch-runs.jsonl` の P2 の行が `cleanAfterRevert: false`。P2 の名指しの TestCase は `Failed`・compile error 0・patch なしで `Passed` なので殺したは成立するが、§5 の「戻した後に working tree が clean である事を確かめる」の証拠が無い。範囲: P2 の apply → run → revert → clean の確認だけの取り直し。
  - 進行役の受け取り: 指摘を受け入れ、判定 C（取り直し）へ返した（§0 の引継ぎ票）。違反根拠は §5 の patch の run の規則で、示されている。
  - 他の読み（阻害しない。所見の突き合わせで扱う）: 限定 run は 995 件 Passed で §5 の表の test が全て在る。case F の観測 (1)〜(9) は記録と合い、F1 の停止は Harness README の条件を満たす（case F は成立）。case F は投機の単位が 0 件で投機の優先は実証していない（§5 の分類では不成立にならない。AC3 の offline の test が受け持つ）。P1〜P45 は全て殺した（P2 は上の B1 つき）。`P15L` と `P29M` は表の外の補助の run として数えていない。
  - 見られなかった範囲: 実行・再現、PR・network・git、実装の diff の一般的なレビュー、bundle の外の証拠。
- 外部実装レビュー（owner が頼んだ外部再レビュー、PR #257 のコメント、2026-12-10、head `207dd446`）: P2 だけの取り直しを支持し、製品の差し戻し・全 patch の流し直しは求めない。証拠の阻害 1 件（P1-E1）: P29 と P15 で、判定 C が採用した run（P29M・P15L）と証拠の監査 1 巡目の読み（表と同じ名前の patch で殺した、別の名前の patch は表の外の補助）が食い違うので、凍結した言明ごとに有効な run を 1 つに対応付けて原記録で照合する事。あわせて P3 以降の run が当てる前に clean だった事を記録で確かめ、§7 の「全て clean」と P2 の例外の不一致を最終の記録で明示する事。
  - 進行役の扱い: 証拠の監査 2 巡目の範囲に足した。外部レビューの期待する結論は渡さず、凍結した規則と 4 つの run（P15・P15L・P29・P29M）の原記録と patch の script を渡し、言明ごとの採用 run を監査の担当に決めさせる（依頼の文面は範囲の指示として渡したので、監査の独立性に「どの patch を見るか」の指示が入った事を制約として記録する）。範囲を足す前に起こした 2 巡目の session は、読み始めの段で止めて捨てた（出力なし）。
- 証拠の監査（2 巡目、head `94313b33`）: PASS（阻害の指摘なし）。
  - 担当: 1 巡目と同じ Codex CLI（`gpt-5.6-luna`、effort high）の新しい session。入力は §0 の 2 巡目の bundle（取得案内 `s43c3-cp2b-guide.md`、71 file）を進行役が fetch した写し。
  - B1: 解消。P2 の取り直しは同じ patch の file（SHA-256 一致）、compile error 0、名指しの `("UnitRoot")` が期待の assertion で `Failed`、patch なしで `Passed`、戻した直後と揃え直した後の `git status --porcelain` が空、自然終了・XML 完成。
  - P15・P29 の採用 run（監査の読み）: P15 は表と同じ名前の patch（P15L は索引の予約も外す 2 つ目の誤りを含むので不採用）。P29 も表と同じ名前の patch（P29M は別の誤りとして不採用）。
  - P2 以外の当てる前の clean: `run-patches.ps1` が当てる前に `git status --porcelain` を確かめ、dirty なら止まる。P2 以外の 46 run は戻した後に clean。値として当てる前の clean は記録に無いが、guard と連続した run の記録で確かめられる。
- 所見の突き合わせ（判定 C と証拠の監査。owner の不在のため進行役が行った、2026-12-10）:
  - P2: 判定 C の取り直しの記録と監査 2 巡目が合う。§7 の判定 C の「戻した後に working tree が clean」は、P2 の最初の run だけ記録が `cleanAfterRevert: false` で、取り直しで clean を記録した（最初の run は残してある）。
  - P15: 監査の読みを採った。P15L は言明（「最初の単位の bytes だけで行う」）に加えて索引の予約を外す誤りを入れるので、誤りを 1 つだけ入れる patch でない。P15（元の patch）は `("SupplyDemand")` が期待の assertion で `Failed`、patch なしで `Passed`。`("PublicSet")` は緑のままだが、表は test を case なしで名指ししており、case の一部が赤なら殺したと読むのは他の case なしの名指し（P17・P25・P34・P36 など）と同じ読みで、判定 C も監査もこの読みを使っている。判定 C の P15L の採用は取り消す。
  - P29: 判定 C の読み（P29M）を採った。最初の P29（`ContentEvictionPolicy.Reclaimable` の写しの bytes を 0 にする）は、名指しの test の 572 行の AC15 の assertion（`Inspect().ReclaimableBytes`、`Expected: 11535385 / But was: 10486809`）で落ち、AC7 (d) の期待の assertion（580 行の `Acquired`）に届かない。§5 の「別の assertion での失敗」に当たり、殺したに数えない。P29M は `MakeRoom` の入るかの確認の回収できる量を `candidates.Sum(x => x.Bytes)` にする。`Reclaimable` は「候補の bytes の和 + 写しの bytes」なので、これは確認の回収できる量から写しだけを外す 1 つの誤りで、言明（AC7、§2.5 の表の「回収できる量に写しを数えない」→ AC7 (d)）を写している。580 行の `Expected: Acquired / But was: ArrivalFailure`（何も追い出さずに `BudgetUnsatisfied`）で `Failed`、patch なしで `Passed`。監査が P29M を「候補の bytes 全体を使う別の誤り」とした読みは code と合わない。外部再レビュー（P1-E1）の「P29M を採用 run とし、最初の P29 を AC7 (d) の判定証拠にしない」とも合う。
  - 結論: 45 の言明はどれも有効な run 1 つ（P15 は P15、P29 は P29M、他は表と同じ名前）で殺したに当たる。判定 C の GO と証拠の監査の PASS は変わらない。外部再レビューの P1-E1 はこの記録で閉じた。
  - owner の確認（2026-12-10、会話）: 「P29M採用でいいよ、そのまま進めて」。P29 の採用 run を P29M とする突き合わせを owner が承認した。
- 外部実装レビュー 2 回目（owner が頼んだ外部再レビュー、PR #257 のコメント、head `f302965b`）: P1-E1 は解消、新しい阻害なし、全回帰ゲートの継続を支持。P15 の元の patch の採用と、P29M の採用（`ContentEvictionPolicy.Reclaimable` と `MakeRoom` の容量の確認の code で確かめた）を妥当とし、監査の PASS を書き換えずに突き合わせとして残す扱いを支持した。`94313b33..f302965b` は HANDOFF だけである事を確かめた。

## 9. Phase D

リポジトリルートの `.agents/skills/osm-workflow/references/review-evidence.md` の「Phase D の保存・引渡し確認」に従う。以下は公開可能な要約だけを記録し、内部台帳や機微なpathをこのtracked文書へ転記しない。実際の取得案内は次の担当が利用できる既存の引渡し先に残す。

- 担当: Anthropic の Claude Opus 5.5。進行役が起こした非対話の CLI session（subagent は使っていない）。開始時に、渡された引き継ぐ commit `613672f6` と HEAD の一致、作業ツリーが clean、implementation head 欄の `94313b33` が HEAD の祖先で `94313b33..613672f6` が本書だけ、PR #257 の状態ブロックの `引き継ぐ commit`（`613672f6`）と implementation base / head（`443272d5` / `94313b33`）が §0 と一致する事を確かめた。
- C / C' の突合: 済み（§8 の「所見の突き合わせ」、2026-12-10、進行役。P29 の採用 run を P29M とする事は owner が確認した）。判定 C の GO と証拠の監査 2 巡目の PASS は変わらず、45 の言明はどれも有効な run 1 つ（P15 は P15、P29 は P29M、他は表と同じ名前）で殺したに当たる。外部実装レビューの P1-E1 はこの突き合わせで閉じ、外部実装レビュー 2 回目は阻害なし。全回帰ゲートは `f302965b` で通過（§7）。
  - ゲートの後の差分: `f302965b` からこの記録の commit までは `docs/`（本書と harvest 先の文書）と `unity/Assets/Docs/` の文書だけで、全 EditMode の実行の入力に届かない（flow.md「通過の後に head が変わった時」）。次の削除の commit は本書の削除と、`tools/s43c3-cache-retention.ps1` の冒頭の注釈 1 行（HANDOFF の所在の文）だけを変える。この driver は `unity/` の外に在り、runner（`tools/run-tests.ps1`）とその入力（`tools/Harness/`、`tools/path-budget.json`）でも runner が読む file でもない（実機の case F を順に呼ぶ道具で、全 EditMode の実行は読まない）ので、届かない。ゲートは流し直さない。
- マージ判断: owner がマージを指示済み（会話、2026-12-10:「全回帰ゲート通ったらPhaseDを進めて / PhaseDが終わったらマージして後始末して」）。マージは進行役が行う。
- 必要なEvidenceの保存・取得・必須内容の閲覧確認: 確認済み（2026-12-10、Phase D の担当）。§0 の取得案内の行の結果（進行役が各 bundle を別 process の fetch で読み戻した）を再利用し、Phase D のためだけの再 publish・再取得・Unity の再テストはしていない。
  - 判定の入力: 判定 C の evidence bundle（task `s4-3c-3`、ローカル固定・未昇格、586 file。限定 run、patch の run P1〜P45 と P15L・P29M、case F の `c-f1`）と bundle 2（同じ task、11 file。P2 の取り直し `c-judge-r2`）。どちらも進行役が別 process の fetch（status passed、586 file・11 file）で読み戻した。判定 C は判定の checkout の原 source で判定し、進行役がその run を bundle にした（§7）。
  - 証拠の監査の入力: 1 巡目は C' の blind bundle（task `s4-3c-3-cprime`、599 file）。2 巡目は取得案内 `s43c3-cp2b-guide.md` の bundle（同じ task、71 file。cp2（36 file）に、外部再レビューの依頼による P15・P15L・P29・P29M の patch と run と patch の script を足した版）。どちらも進行役が別 process の fetch（status passed）で読み戻し、監査の担当がその写しを読んだ（§8）。§0 の C' の行は 2 巡目の bundle を cp2（36 file、`s43c3-cp2-guide.md`）と書いているが、監査が読んだのは cp2b（71 file）で、§8 の記録と cp2b の取得案内（「cp2 は使わずに取り下げた」）が正しい。cp2 の bundle は使われずに store に残り、task の保持条件で消える。
  - 全回帰ゲートの証拠: task `s4-3c-3`、8 file（XML・`step.json`・log・`stall-note.json`・見張りの summary）。進行役が別 process の fetch（status passed、8 file）で読み戻した。判定 C・C' の入力ではない。
  - 最終のレビュー所見: 発見 C 2 回、独立レビュー 2 巡、判定 C と P2 の取り直し、証拠の監査 2 巡、外部実装レビュー 2 回、所見の突き合わせの全文は、git 履歴（本書の §6〜§8）と PR #257 のコメント。blind の入力と所見は別の task（`s4-3c-3` と `s4-3c-3-cprime`）・別の bundle で分けたまま。
  - 未保存分: B の T1・差し戻しの T1 と対照の run・動作確認の case F の run（この worktree の `TestResults/` の `b-t1-*`・`b-fix*`・`b-r1-*`・`scenario/s43c3/b-f1`）は判定の入力にしていないので保存しない（T1 の最終の XML は C' の blind bundle に写した）。
  - 昇格しない理由: 読み手は同じ PC・同じ Windows ユーザーの session と owner で、Cloud・別 host の読み手も owner の昇格の指示も無い。保持は Storage の条件（task の終了 + 30 日）。
  - Evidence の日次清掃 job: 進行役が非仮想化の pwsh で `pwsh tools/artifacts.ps1 evidence schedule status --profile osm --config <v2-config>` を流し、`failed`・`scheduler-identity-mismatch` だった。この確認では直さない（下の未完了事項）。
- 取得案内の引渡し確認（削除予定worktreeだけに残さない）: 確認済み。取得案内 6 つ（`evidence-guides/s4-3c-3/` の判定 C の bundle、bundle 2、全回帰ゲート、C' の 1 巡目、cp2、cp2b）が、repo のどの checkout にも属さない git 管理外の取得案内の置き場（worktree の削除で消えない）に在ることを、Phase D の担当が確かめた。どれも reference・期待 packageSha256・base / head・用途・task・保持条件・locality `local`・取得の手順・読み戻しの結果を持つ。C' の 3 つの案内は、発見 C・判定 C の結論と所見を含まない（cp2b は外部再レビューの依頼で足した範囲を用途に書くだけ）。reference と hash の実値は案内だけに在り、本書と PR には書いていない。
- harvest: 済み（2026-12-10、この commit）。13 章・35 章の契約は Phase B が実装と一緒に書いたので、足したのは結論・実測・pointer だけ。契約を緩める読みは足していない。
  - 13 章「DIST transport と disk cache の境界」の「保持の根と利用の順」: 「測った設定」を足した（offline の EditMode の fixture の作り方、誤った実装 45 件がどれも名指しの test で落ちたこと、実機の case の要旨と実測の節への pointer、投機の単位が 0 件だった事と合間の回収の `Evict` が実機で走っていない事、測っていないもの）。
  - 35 章「cache の保持の根」: 実機の観測（Play の成功の後の 2 つの根と名指し、予算の種、合間の回収の行の回数）と実測の節への pointer を 1 文足した。
  - `CONTENT_DIRECTORY_BUILD_FACTS.md`: 節「保持の根が Play に使った単位を残す（Editor、6000.6.9f1）」。判定の run `c-f1` の観測 (1)〜(9) の値（根・分類・詰め物と予算の大きさ・回収で消えたのが詰め物だけ・取得元なしの Play の要求の行・予算の記録・合間の回収の行・終了）、動作確認の run も同じ形、測っていないもの。持ち主の名前（checkout の local の path）と digest の実値は書いていない。
  - CONTENT_CACHE_STRATEGY: §0 の status に完了、§6.1 の S4-3c-3 の行を完了にして結論・契約・実測・後続への pointer を足し、引継ぎ票を次の S4-3c-4 の Phase A（着手の前の測定）に書き換えた（§6.1 の開始の条件「S4-3c-3 の Phase D」を満たすため。順は owner が採用済み）。§12 の未確認の 2 項（持ち主の名前、供給の memory の列）に S4-3c-3 の答えを書いた。
  - program: §5.3 に「保持の根と最終利用」、§8 に「S4-3c-3 から移送した入力」（閉じた入力、今回の GO の範囲、S4-3c-4 の余分な `Inspect`・合間の回収の所要・receipt の欄、S5 の外から読めない `CapacityHolders`・取得を経ない利用・menu と表示、S4-5 の Player の根、lock を狭める行の根を書くまでの窓・持ち主ごとの file・合間の回収の background、U11 の (be)、未確認のまま残した事項）、§9.1 の利用者表に S4-3c-3 の行を足した。「S4-4b-6 から移送した入力」の S4-3c-2 の項と「S4-3c-2 から移送した入力」の S4-3c-3 の項に、S4-3c-3 が閉じたことを書いた。U11 に (be)（古い版の OSM と cache root を分け合う時）を足した。§8 の表には S4-3c-3 の行が無く（CONTENT_CACHE_STRATEGY §6 が持つ）、足していない。
  - `docs/README.md`: 「S4-3c-3（完了）」の段落と、戦略の段落に完了の 1 句。
  - 対応不要で閉じた物: 発見 C の B-1・B-2 は差し戻しの修正で閉じた（§6・§7）。独立レビューの N1（implementation base の読み）と 2 巡目の軽微（g4 は単位の記録の写しの実例でない）は §8 の読みで閉じた。発見 C 2 回目の読み方の確定（`.units/` を回収できる量に数えない幅）は program の「未確認のまま残した事項」に残した。
  - slice 用の一時の道具の扱い: 実機の case F の driver `tools/s43c3-cache-retention.ps1` は残す。S4-3c-2 の driver と同じく、実機の検証の基盤の利用者として program §9.1 に行を足した（S4-3c-4 の測定や、投機の単位が在る形の実機の case の土台になる）。HANDOFF への参照は、削除の commit で、この harvest の commit の本書を指す形に直す（S4-3c-2 の driver と同じ）。SampleGame の probe の操作（`SampleGameUnitPlayProbe` の `ReadRetention`・`InstallFiller`・`SetBudget`・`MoveDirectory`）は実装の一部で、製品の code と test を変えない停止規則のとおり触っていない。判定 C の patch の生成と連続 run の script（`make-patches.py`・`run-patches.ps1`・`read-patch-runs.py`・`run-p2-r2.ps1`）と誤った実装の patch は判定の checkout の git 管理外に在り、bundle に収録済みなので、repo には入れない。
- 削除確認: 本書は次の commit で削除する（harvest の後）。削除の後に、tracked の文書・道具から本書への link が残らない事を grep で確かめる。
- 通常のtask終了・後始末の状態と未完了事項: Phase D の担当は push・PR の更新・マージ・`workflow-task.ps1 end`・後始末をしていない（進行役が行う）。未完了事項（実装・マージの状態と分けて書く）:
  - 進行役: push、PR #257 の状態ブロック（`引き継ぐ commit` を削除の commit に）と本文の要約・効果の測定の値の更新、マージ、task `s4-3c-3`・`s4-3c-3-cprime` の通常の終了、依頼範囲の作業領域（このスライスの worktree、検証用の checkout X、run の外部 root）の後始末。
  - owner: Evidence の日次清掃 job の `scheduler-identity-mismatch` の処置（Artifacts README「自動清掃」の切替手順）。処置するまで、日次清掃が期待どおり走っている事は確かめられていない。
  - Evidence: bundle は全てローカル固定・未昇格。保持は task の終了 + 30 日。
