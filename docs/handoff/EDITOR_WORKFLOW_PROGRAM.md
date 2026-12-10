# 作者の前提を外した Editor Play（S5 の A0 planning packet、revision 1）

## 0. メタデータ

- type: `program`（複数スライスの計画。実装キューではない。各スライスは着手時に `slice` の HANDOFF を切る）
- status: `A`（A0 revision 1、**草案**。owner の依頼（2026-12-10）で、上位の program の S5 の行を横断して見直した案。owner は採用していない。§6 の判断が返るまで、上位の program の S5 の行が正である）
- レビューの状態: 未実施。外部の計画レビューは owner が望む時に Draft PR で受ける。独立レビュー（A2）は各スライスで行う。§5 はスライスの単位の仮の計画で、API の形・変える既存 test・test の列挙は各スライスの A1 が書く
- branch: `claude/s5-editor-workflow-program`（計画ブランチ。PR の base は `develop`）
- 調査の base: `86dd4cb`（`develop` の head、2026-12-10。S4-3c-4 のマージの後）。code の事実は全てこの base で読んだ。S4-3c-5（PR #260、作業中）の変更は含まない。各スライスの着手時に head を取り直す
- implementation head commit: 該当なし（program）
- risk: スライスごとに決める。§5 の S5-2 と S5-3 は `high`（Framework の公開面を足し、入口の機構を host から Framework へ移す）
- owner: root（依頼者）
- created: 2026-12-10
- expires: 2027-02-28、または §5 の各スライスの HANDOFF へ取り込まれた時点（期限は §6 の D-1 で owner が決める）。期限時は owner が更新・廃止を判断する
- harvest to: `unity/Assets/Docs/Architecture/35-declared-play-path.md`（入口の契約。今は「経路は全て SampleGame にある」と書く節を、Framework の入口と host の登録に書き換える）、`04-app-startup.md` §4.6〜§4.8、`13-resource-system.md`（状態の読み口と cache の明示の操作）、`18-asset-description.md`（成果物の root）、`unity/Assets/README.md`（依存図）、`README.md`「試す」「まだできないこと」
- 関連: [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md)（上位の program。§8 の S5 の行、「移送した入力」の S5 の項、§4.3、§10 の U7〜U9 がこの文書の入力。この文書は S5 の行を §5 の 8 行に置き換える案である。上位の program の行そのものの書き直しは、採用の後に別の PR で行う）、[CONTENT_CACHE_STRATEGY.md](CONTENT_CACHE_STRATEGY.md) §9.3（S5 へ渡す cache の契約）、[ASSET_BUILDSYSTEM_INDEPENDENCE.md](ASSET_BUILDSYSTEM_INDEPENDENCE.md) §2.2 の X6・X7 と [BUILDSYSTEM_STANDALONE_ENTRY.md](BUILDSYSTEM_STANDALONE_ENTRY.md)（BuildSystem の単独の入口。延期中）
- owner の決定（この文書の前提）: **S5 の入口は Framework 側に置く**（2026-12-10、owner）。
- 引継ぎ票:
  - 次の Phase・役割: owner が §1 の芯と §6 の判断を確認する。
  - 次の作業: 採用なら、上位の program §8 の S5 の行をこの文書への pointer にし、`docs/README.md` の program の一覧に足す（別の PR）。S5-1 は採用を待たずに始められる（code を変えない調査）。S5-2 の A1 は S5-1 と並行で書き始め、A3 の凍結は S5-1 の記録の後にする。
  - 引き継ぐ commit: この文書を含む計画 PR の最終 commit。
  - 必要な権限: なし（文書だけを変える）。
  - 停止規則: S4-3c-5 と、上位の program の他の S4 の行の作業中の file（`ContentAcquireLauncher`・cache の lock の周り）を、それぞれの Phase D の前に S5-3 で動かさない。
  - 引き渡さないもの: なし。

## 1. 芯

S4 までに示したのは、要求時の解決・取得・pin・cache・上書き・単位の仕組みが**作者の環境で**動くことである。証拠は全て、作者の機械（自分で publish した `artifacts/bs2b/transport`、手で立てた LAN の server、`D:\UnityEditor`、Windows）、作者の game（SampleGame の宣言と、SampleGame の中にある入口の約 8,100 行）、作者の手順（Title を開いてから Play する、`UserSettings/` の JSON を手で書く、VCS の hook を自分で 1 行足す）の上で取った。

**S5 は、これらの前提を 1 つずつ外し、外せない物は利用者が選ぶ明示の設定か既知の限界として書いて、それでも Play ボタンから説明可能に遊べることを示す段にする。** 問いは上位の program の S5 の行と同じ「Workset の無い利用者も Play できるか」だが、その「利用者」を「作者でない人」と読み直す。

これで S5 は 3 つの点で変わる。

1. **作業の単位が、画面の項目から前提の行になる。** 今の S5 の行は Workset・観測 UI・Build の明示回復・menu・README の 5 つの手段を並べ、その後に S0〜S4 から移送した入力が 40 件ほど積まれている。どれを S5 に入れるかの基準が無いので、行は何でも入る箱になっている。§2.2 の前提の棚卸しを基準にすると、「その項目を直すと、作者でない利用者に起きることが変わるか」で入れるかを決められる。変わらない物は S4 の片付けへ返す（§2.3）。
2. **risk は `low` ではない。** 今の行の `low` は「表示と menu の整理」の見積もりである。入口を Framework に置くこと（owner の決定）は、Framework が host に約束する公開面を足すことで、境界・寿命・依存の契約を変える。公開面を決める行と移す行は `high`、表示の行は `normal` にする（§5）。
3. **出口が作者の外の環境になる。** 今の gate（GameView からも観測できる、手動と自動の checkout が同じ policy、SampleGame の streaming case を最後に接続）は、作者の機械と SampleGame だけで全て満たせる。出口を、作者が使っていない環境と、SampleGame の無い host で確かめた事に置く（§3.3 の E1・E2）。

## 2. 現況（base `86dd4cb`）

### 2.1 S4 までで成り立っている事

- Play ボタンの入口（`PlayEntryInterceptor`）が、RunPurpose と経路（Source / Built / Built + open scenes / Built + local edits）から 1 回の Play の ledger を置き、明示設定を書き換えずに Play に入る（35 章「宣言からの Play 経路」）。
- 取得元（手元の publish 済みの directory → LAN の HTTP）から head か pin の revision を取得・検証・install し、単位に分けた revision を要求の時点で取り、cache の根・掃除・修理まで動く（13 章、上位の program §5.3）。
- checkout の後の取得は `tools/content-acquire-request.ps1` が依頼を書き、開いている Editor が拾う（上位の program §10 U7 の結果）。
- これらの判定は全て `SampleGame/DependOnAll/Editor/Build/` にある。35 章は「経路は全て `SampleGame/DependOnAll/Editor/Build/` にあり、Framework は宣言の意味を知らない」と書く。

### 2.2 作者の前提の棚卸し

「困る人」は上位の program §1 の利用者 (a) 編集する開発者、(b) 遊ぶだけの人、(c) 初見の人、(d) OSM の部品を単独で使う人に、(e) **OSM を自分の game に入れる人**（SampleGame を持たない host）を足した物。「扱い」は、外す（S5 で直す）、明示（利用者か host が選ぶ値にする）、限界（外さず、README と入口の文に書く）のどれか。「確かめた」欄は S5-1 が埋める（今は全て未確認で、code と README を読んだだけ）。

| ID | 前提 | 所在（base `86dd4cb`） | 困る人 | 扱い | 行 | 確かめた |
|---|---|---|---|---|---|---|
| P1 | 入口の機構が host（SampleGame）の中にある | `SampleGame/DependOnAll/Editor/Build/` の 42 file・9,572 行。host の知識（宣言の一覧、季節の tag、単位の配置、bootstrap の合成、batch、Player の build の coordinator）は 9 file・約 1,490 行で、残りの約 8,080 行は入口・取得・pin・取得元・選んだ base・cache の根・Delivery・Player の起動の機構（file 名と冒頭で分けた） | (e) | 外す（owner 決定: 入口は Framework） | S5-2、S5-3 | 未 |
| P2 | host が Framework の internal を使う | `OneStarMaker/Scripts/Editor/Build/Materialization/AssemblyInfo.cs` と `Selection/AssemblyInfo.cs` が `SampleGame.DependOnAll.Editor` に `InternalsVisibleTo`。SampleGame の build の経路は他の host が書けない（X6） | (e) | 外すか限界（§6 D-2） | S5-2 | 未 |
| P3 | 成果物の置き場所が repo 直下の `artifacts/` に固定 | 取得元の既定 `artifacts/bs2b/transport`（`ContentOriginSettings.cs` 56 行）、build の出力 root の制限（X7、`BuildContentCoordinator`）、`artifacts/playable` | (e) | 明示（host が渡す値） | S5-2 | 未 |
| P4 | target が `StandaloneWindows64-Player` に固定 | `ContentDeliveryWindow.cs` 105・112 行、`ContentDeliveryPlayBridge.cs` 30 行、`VerifyPlayLauncher.Target` | Windows 以外の全員 | 限界（S4-5 が持つ。§6 D-6） | — | 未 |
| P5 | 既定の RunPurpose が `spring-full`、宣言の一覧が SampleGame の固定の列 | `PlayEntrySettings.cs` 17・25・32 行、`SampleGameBuildPurposes` | (e) | 明示（host が登録） | S5-2 | 未 |
| P6 | Play の前に Title を開いておく | README「試す」の 1（「空の Scene から始めると Title は載りません」）。空の Scene から Play を押した時に何が出るかは試していない | (c) | 外す（入口が初回 Scene を宣言から決めるかを A1 で検討） | S5-1、S5-2 | 未 |
| P7 | 環境変数の接頭辞が `SAMPLEGAME_` | `PurposeLaunchSettings`、`ContentDeliveryWindow.cs` 135 行 | (e) | 明示（host が渡す） | S5-3 | 未 |
| P8 | 検証済みの content の供給が、作者が自分で publish した物か手で立てた LAN の server だけ | CI は publish しない（上位の program §10 U9。program の外） | (b)(c) | 限界（供給が無い時の経路を入口と README で示す） | S5-6 | 未 |
| P9 | 利用者の設定が手で書く JSON | `UserSettings/OSMContentOrigin.json`（`originRoot`・`lanBaseUrl`）、`OSMContentPin.json`、`OSMContentAcquireRequest.json`、`OSMContentBaseSelection.json`、`OSMContentDelivery.json`（cache root は Delivery の窓） | (a)(b) | 明示（全て状態の読み口に出す。編集の UI は A1） | S5-4、S5-5 | 未 |
| P10 | pin の file を書く道具が無い | `ContentPinFile` は読むだけ。「pin なし」は明示の `"pins": []` だけ（上位の program「S4-3d から移送した入力」の S5） | (a) | 外す | S5-7 | 未 |
| P11 | VCS の hook を利用者が自分で足す。Workset と SVN は code に無い | README「試す」の 8。`Workset`・`svn` は `unity/Assets` の `.cs` と `tools/` に 0 件（grep） | (a) | 明示（例 1 本と契約の test） | S5-7 | 未 |
| P12 | 道具が作者の機械の形を前提にする | `tools/*.ps1` は PowerShell 7、`run-tests.ps1` の Unity の既定 path `D:\UnityEditor\<版>`、`tools/path-budget.json`（repo 相対 150 文字と checkout の root の長さ） | (a)(c) | 限界か明示（S5-1 の結果で決める） | S5-1、S5-6 | 未 |
| P13 | 新しい checkout の最初の起動で起きる事を作者が知っている | README「試す」の 6（`UniversalRenderPipelineGlobalSettings.asset` が書き換わり、Player の上書きの起動が止まる） | (a)(c) | 外すか限界（S5-1 の結果で決める） | S5-1 | 未 |
| P14 | 前提条件を作者が揃えておく | Addressables の Play Mode Script と Variant profile（README「試す」の 1、35 章の判定の行 4〜6）。経路 Source は Play Mode Script を揃えるが、Variant profile は止める | (c) | 明示（§4.3 の「黙って直してよいのは Framework が所有する物」を保つ） | S5-1、S5-6 | 未 |
| P15 | menu の場所を作者が覚えている | root が `OneStarMaker/` と `Tools/OSM/` に割れ、`Play As` 6 個と `Content/Verify Play` 6 個が残り（§4.3 の吸収は未実施）、host の作成 menu が `OneStarMaker/Sample/` にある | (a)(b)(c) | 外す（上位の program §10 U8） | S5-5 | 未 |
| P16 | 今の版を作者が覚えている | 観測は Console の 1 行と `Tools/OSM/Play Entry` の窓（EditorWindow）だけ。GameView の中で経路・宣言・content の版を読む場所は無い（§4.3 は GameView の中の検証者も見える場所を 1 つ求める） | (b)(c) | 外す | S5-4、S5-5 | 未 |
| P17 | 観測の「一致」を作者が裏で確かめている | record の照合は上書きの identity だけで、base の revision と path を見ず、install の失敗でも `matched` になりうる（35 章、上位の program S5 の行の S3-4b (1)） | (a)(b) | 外す（読み口が嘘をつかない） | S5-4 | 未 |
| P18 | Play の前に作者が保存している | 未保存の asset の検出の 0 件は、未保存が無いことの証明ではない（35 章「未保存の asset」、S3-4b (3)） | (a) | 限界（今の文のまま。実 Editor の test は §2.3 の片付け） | — | 未 |

この表に無い前提が S5-1 で見つかれば、行を足して §5 の行へ振り分ける。

### 2.3 上位の program から S5 へ送られた入力の振り分け

上位の program の S5 の行と「移送した入力」の S5 の項（§8 の 370 行目と 374〜484 行目、§9.1 の S5 の行、§10 の U8・U9・U11 (u)、M-04）を、§2.2 の行を変えるかで分けた。中身は元の箇所を正とし、ここでは変えない。分け方は担当の初稿で、各スライスの A1 が元の箇所を読んで確定する。

| 入力（元の箇所） | 行き先 |
|---|---|
| 入口の Framework への一般化、経路の統合と menu の整理、開いている Scene を載せずに上書きだけを重ねる Play（S3-4b） | S5-2・S5-3（一般化）、S5-5（menu と経路の統合）。上書きだけの Play は S5-3 の A1 が入れるか決める |
| record と起動の観測の突き合わせの強化（S3-4b (1)）、reload で途切れた押下の record の欄と入口の record の寿命（S4-3c (3)(4)）、Play の record に取得の出所（U11 (u)）、`Rejected` の expected identity が record に残らないこと・probe の理由 code（S0-a・S3）、起動時の読み込みの record（S3） | S5-4（読み口が正しい事を言うための入力） |
| cache の状態の読み口、`Trim`・`Clear`・`Verify`、回収と隔離の記録、`Busy`・`DeferredBusy`（CONTENT_CACHE_STRATEGY §9.3）、`Evict`・予算・根の解除の menu と `Inspect` の表示、`CapacityHolders` の公開面（S4-3c-3） | S5-4（読み口と公開面）、S5-5（menu と表示） |
| pin を書く者が依頼を書く順、Editor を閉じたまま取得を済ませる batch の入口、VCS の adapter と hook の file、Workset（S4-3c (1)(2)）、pin の file を書く道具と未知の key（S4-3d）、削除と未 checkout の区別（S3） | S5-7 |
| 供給が無い間の経路は source-only Play と明示回復（U9、§8 の外部依存の gate）、source-only Play は救済の手段ではなく選択肢（M-04） | S5-6 |
| コメントの「3 key」（S3-4b (2)）、取り込みの log の接頭辞の二重定義、空白を含む Scene 名で token が切れる（S0-d） | S5-3（移す時に同じ file を触る） |
| 未保存の asset の検出の境界の実 Editor の test（S3-4b (3)、§9.1 の S5 の行）、判定の単体の欠けた場合（S0-d）、PlayMode テストの record が `StartupFailed` になる事（S0-c）、`EditorSnapshotSceneSource.cs` の I/O の分け方（S3）、宣言が空・重複の `ArgumentException`（S3）、修理で隔離した後の確保の失敗が記録に残らない事（S4-3c-2 の M1）、利用の順を Play の外で進める事（S4-3c-3）、SampleGame の実データでの索引の大きさ（S2-3） | **片付け**（S4 の行。作者でない利用者に起きる事を変えないので、S5 の出口に入れない。上位の program に「S4 の片付け」の行を 1 つ置くかは owner が決める） |

## 3. 目的・利用者・出口

### 3.1 目的

作者の環境に依らずに、Play ボタンから Editor Play に入り、何で遊んでいるかと、止まった時の理由を利用者が読める事。上位の program の §4.3 の 3 条件（Play ボタンから起動できる、明示設定を壊さない、失敗と由来を診断できる）を、作者の外の環境と SampleGame の外の host で満たす。

### 3.2 問いの分解

- **Q5-1 前提:** 作者の環境の前提は何で、どれが外せ、どれが外せないか（§2.2。S5-1 が実測で埋める）。
- **Q5-2 置き場:** 入口の機構を Framework に置き、host が渡す物を宣言・規則・関数だけにできるか（S5-2・S5-3）。
- **Q5-3 読める:** 経路・宣言・content の版・取得の出所・cache の状態を、1 つの読み口から、Editor の窓と GameView の両方で読めるか。読み口の言う「一致」は確かめた事だけか（S5-4・S5-5）。
- **Q5-4 迷わない:** 供給の無い初見の人が、README と入口の文だけで source-only Play か明示の Build に辿り着けるか（S5-6）。
- **Q5-5 任意:** VCS を使わない人と使う人が同じ policy で動き、Runtime と Framework の core が VCS を知らないままか（S5-7）。

### 3.3 出口（S5 の gate。§6 の D-2 で owner が決める）

- **E1 作者の外の環境:** 作者が使っていない Windows の環境（別の機械、または新しい user profile と別の drive の checkout）で `develop` を clone し、README の「試す」だけを読んで Play ボタンから Play に入り、GameView の中で経路・宣言・content の版（source なら source）を読める。止まる所では、止まった理由と次の操作が入口の文か README にある。
- **E2 SampleGame の無い host:** SampleGame を参照しない最小の host（fixture の宣言 1 つ、Scene 2 つ）が、Framework の公開の入口だけを使って、経路 Source と経路 Built（取得した content）で Play に入り、同じ読み口で由来を読める。

今の gate のうち「手動 checkout と自動 checkout が同じ policy」は S5-7 の受け入れ条件に、「SampleGame の streaming case を最後に接続し、共通 core を書き換えずに済む」は S5-3 の非退行の条件に移す。

### 3.4 対象外

Android・iOS の Player（S4-5）、検証済み content の CI の publish（U9）、Cloud の tier（D5）、Player の中の観測、§2.3 の片付けの行、BuildSystem の単独の入口（X6。§6 の D-2 で E2 に local edits を入れる時だけ前提になる）。

## 4. 不変条件と案の比較

### 4.1 変えない事

- 依存は host → Framework。Framework の入口は SampleGame を参照しない。asmdef の参照の追加は S5-2 の A1 が設計判断として書く。
- Runtime と Framework の core は VCS を知らない（D8）。VCS の adapter は公開の取得の入口を呼ぶだけ。
- §4.3 の 3 条件と、明示設定を書き換えない事・起動内容は検査する事（R2 F-03、G18）を弱めない。fail-closed の経路（拒否して黙って Source にしない）を保つ。
- 黙って直してよい前提条件は Framework が所有する物だけ（§4.3）。
- 画面は状態の読み口の表示に徹し、表示ごとに状態を組み立てない（表示同士が食い違うと、§4.3 (3) の診断を画面が自分で破る）。

### 4.2 入口の置き方の案

| 案 | 中身 | 判断 |
|---|---|---|
| A 全部を移す | `SampleGame/DependOnAll/Editor/Build/` の 9,572 行を Framework へ移す | 採らない。宣言の中身・季節・Player の build の coordinator（約 1,490 行）は host の知識で、移すと Framework が SampleGame を知る |
| B 薄い公開の口 + 機構の移設 | Framework の Editor に、host が登録する口（宣言の一覧と既定、初回 Scene の規則、bootstrap、取得元の列、成果物の root、上書きの build の関数）と、入口が返す口（状態の読み口、record）を置き、機構（約 8,080 行）を移す。SampleGame は登録する呼び手の 1 つになる | **推奨。** 公開面を先に決め（S5-2）、移すのは後（S5-3）。移す時に挙動を変えない |
| C SampleGame に残して文書で補う | 入口は SampleGame のまま、README と 35 章で他の host の作り方を書く | 採らない（owner の決定に反する。E2 を満たせない） |

B で公開面にどこまで入れるか（判定と record だけか、取得・pin・cache の操作の呼び手まで入れるか）は、Framework が何を約束するかの判断なので §6 の D-3 で owner に返す。

## 5. スライス列

順序: S5-1 ‖ S5-2 の A1 → S5-2 → S5-3 → S5-4 → S5-5 → S5-6 → S5-8。S5-7 は S5-2 の Phase D の後に並行。HANDOFF 名は着手の時に決める（下の名は候補）。

| 順 | スライス | 答える問い | risk | 開始の条件 | gate（次へ進む最低条件） |
|---|---|---|---|---|---|
| S5-1 | 前提の実測（`research`。候補 `AUTHOR_ASSUMPTION_PROBE`） | §2.2 の前提は実際にどこで利用者を止め、表に無い前提は何か（Q5-1） | research | いつでも。owner の新しい PC の用意（2026-12 の週末の予定）をそのまま実測にする | §2.2 の「確かめた」欄が全て埋まり、表に無い前提が行として足されている。code は変えない。手順: 新しい環境で clone → README の「試す」のとおりに進む → 止まった所、手で直した所、作者の機械にしか無かった物を、操作と画面の文のまま記録する。記録の形（欄と、止まった時に取る物）は AI が先に用意する |
| S5-2 | 入口の公開契約（候補 `PLAY_ENTRY_PUBLIC_CONTRACT`） | host が宣言・規則・関数だけを渡し、入口の判定・transaction・record・読み口が Framework の公開の型で成り立つか（Q5-2） | high | 上位の program の S4 の作業中の行が触る型（`ContentAcquireLauncher` など）の Phase D の後に Phase B を始める。A1 は S5-1 と並行で書ける | SampleGame を参照しない fixture の host が、公開の型だけで登録と判定を通す EditMode の test。SampleGame の登録は同じ口を呼ぶ形で書けると示す（移設は S5-3）。P2・P3・P5・P6 の扱いを決める。X6 を待つか、build を host の関数に残すかを A1 で決める（§6 D-2） |
| S5-3 | 入口の移設（候補 `PLAY_ENTRY_RELOCATION`） | 機構を Framework へ移し、SampleGame が host の知識だけを渡す形で、今の経路の挙動が全て変わらないか | high | S5-2 の Phase D | 今の判定必須の test（35 章の各経路と取得の test）が移した後も同じ答えで通り、SampleGame の Play（Source、Built、Built + open scenes、Built + local edits）と streaming の case が非退行。移す時に §2.3 の「S5-3」の 3 件を直す。取得系と入口系に分けるかは A1 |
| S5-4 | 状態の読み口（候補 `PLAY_STATE_READER`） | 経路・宣言・content の版・取得の出所・pin・選んだ base・cache の状態（CONTENT_CACHE_STRATEGY §9.3）を 1 つの読み口が返し、その「一致」は確かめた事だけか（Q5-3） | normal（読み口の形は S5-2 の公開面の中で決める。決まらなければ high） | S5-3 の Phase D | §2.3 の「S5-4」の入力が閉じる。record の照合が base の revision と path を見て、install の失敗で `matched` にならない。誤った実装の patch（照合を identity だけに戻す等）を名指しの test が検出する |
| S5-5 | 表示と menu（候補 `PLAY_ENTRY_VIEWS`） | Console の 1 行・Editor の窓・GameView の表示が同じ読み口の表示で、menu の root が 1 つになり、`Play As` と `Verify Play` の 12 個が入口に吸収されるか（Q5-3、U8） | normal | S5-4 の Phase D | 読み口の全ての欄が少なくとも 1 つの表示に出る事を機械で確かめる。GameView の中で版を読める。cache の明示の操作の menu。見た目と配置を受け入れ条件にするかは §6 D-5 |
| S5-6 | 供給の無い利用者の経路と README（候補 `NEWCOMER_PLAY_PATH`） | 供給の無い初見の人が、入口の文と README だけで source-only Play か明示の Build に辿り着けるか。互換な候補が無い時だけ Build を 1 回促す（D3・D7・M-04、Q5-4） | normal | S5-5 の Phase D（文が表示に出るため） | S5-1 の記録で止まった全ての所に、入口の文か README の次の操作がある。README の「試す」を、作者でない人が上から読んで Play に入れる順に書き直す（今は 8 段で、menu・窓・JSON・hook が混ざる） |
| S5-7 | VCS の例と pin を書く道具（候補 `VCS_ADAPTER_EXAMPLE`） | VCS を使う人と使わない人が同じ policy で動き、core が VCS を知らないままか（Q5-5、U7、D8） | normal | S5-2 の Phase D（公開の取得の入口が決まった後）。S5-3〜S5-6 と並行 | hook から公開の取得の入口を呼ぶ例 1 本（VCS は §6 D-4）、pin の file を他の entry を失わずに書く道具、pin を書いてから依頼を書く順。Runtime と Framework の core が VCS を参照しない事を contract-audit の検査にする |
| S5-8 | 出口の確かめ（判定。候補 `S5_EXIT_PROBE`） | §3.3 の E1・E2 が成り立つか | research | S5-3〜S5-7 の Phase D | E1 を S5-1 と同じ手順で新しい環境で取り直し、E2 を fixture の host で取る。成り立たない所は §2.2 の行に戻す |

分け方の理由: 公開面を決める事（S5-2）と、機構を動かす事（S5-3）は、変わる理由と確かめ方が違う。前者は「何を約束するか」で設計のレビューが重く、後者は「挙動を変えない」で非退行の test が重い。読み口（S5-4）と表示（S5-5）も同じで、読み口は契約、表示は反復である。表示の行を契約の行と同じ工程で回すと、文言や配置の調整のたびに重い工程の費用が掛かる。

## 6. owner に返す判断

価値判断が要るのは次の 6 件である。

| ID | 判断 | 推奨 | 選ばない時に変わること |
|---|---|---|---|
| D-1 | この文書を S5 の program として上位の program から分けるか。期限をどうするか | 分ける。上位の program §8 の S5 の行はこの文書への pointer にし、この文書の期限は 2027-02-28。上位の program の期限 2026-12-31 の判断は S5 を除いた S4 の残りだけで行う | 分けないなら、上位の program の期限の判断が S5 の終わりまで延び、§8 の S5 の行に 8 行の列と振り分けを書き足すことになる |
| D-2 | S5 の出口に E1・E2 を置くか。E2 に経路 Built + local edits まで求めるか | E1 と、経路 Source と Built の E2 を出口にする。local edits は host の build が Framework の internal を要る（X6）ので、`BUILDSYSTEM_STANDALONE_ENTRY` の再開まで既知の限界として書く | local edits まで求めるなら、S5-2 の前に X6 の再開が要り、S5 の順序が `BUILDSYSTEM_STANDALONE_ENTRY` の後ろになる。E1・E2 を置かないなら、出口は今の gate のままで、作者の環境だけで満たせる |
| D-3 | 入口の公開面にどこまで入れるか | 入口の判定・transaction・record・状態の読み口と、取得の launcher・pin・取得元・選んだ base の読み書き・cache の明示の操作の呼び手を Framework に入れる。宣言の中身・bootstrap・Player の build・上書きの build の関数は host に残す | 判定と record だけを移すなら、host ごとに取得の配線を書くことになり、E2 の経路 Built を host が自分で組む |
| D-4 | VCS の例を何で作るか。Workset を S5 に残すか | Workset は S5 の出口から外す（code に無く、手動の checkout と同じ policy で済む）。例は owner が今使っている VCS 1 つで作り、他は使う人が出てから | Workset を残すなら、S5-7 に Workset の定義（何を checkout の単位にするか）の A1 が要る。SVN と git の両方なら例と test が 2 本になる |
| D-5 | 表示の行（S5-5）で、見た目と配置を受け入れ条件にするか | 受け入れ条件は「読み口の全ての欄がどこかの表示に出る」と「GameView の中で版を読める」までにし、文言・配置・見た目は条件にしない。owner が触って直す変更は、小さい `risk: normal` の PR で重ねる | 見た目を条件にするなら、判定 C に owner の目視の証拠が要り、調整のたびに検証を取り直す |
| D-6 | X7（出力先と target の固定）をどこで解くか | 出力先の規約（`artifacts/bs2b` などの置き場所）は S5-2 が host の渡す値として外す。target の固定は S4-5 が持ち、S5 では限界として書く | S5 で target まで外すなら S4-5 の前提を先取りし、S5 が Windows 以外の Player の検証まで抱える |

担当が決めた事（異議があればその項目だけ指してほしい）: 前提の棚卸しを S5 の基準にする。入口の置き方は案 B。公開面を決める行と移す行を分ける。読み口と表示を分ける。S5-1 を `research` として先に置き、owner の新しい PC の用意を実測に使う。§2.3 の片付けの入力は S5 の出口に入れない。

## 7. 未確認

- 9,572 行の分類（host の知識 約 1,490 行、機構 約 8,080 行）は file 名と冒頭の要約で分けた。全ての行は読んでいない。S5-2 の A1 が型ごとに確かめる。
- §2.2 の「確かめた」欄は全て未確認。Unity も Player も動かしていない。P6（空の Scene から Play を押した時）と P13（新しい checkout の最初の起動）は README の記述だけに依る。
- §2.3 の振り分けは、上位の program の各項の要約から決めた。元の箇所の全文は読んでいない項がある。
- 作成環境に `pwsh` が無く、`tools/docs-audit.ps1` は未実行。link 先の存在は `git ls-files` で手で照合した。
