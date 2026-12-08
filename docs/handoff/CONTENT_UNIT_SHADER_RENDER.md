# 単位の間で id が同じで bytes の違う shader の描画 — S4-4b-9

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。

- type: `slice`（スパイク。[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4b-9。HANDOFF 名は着手の時に決めると program にあり、本書で `CONTENT_UNIT_SHADER_RENDER` に決めた）
- status: `D`（判定 C を完了（§7）。スパイクは GO（描画の答えは行 O）。次は Phase D の owner のマージの判断と harvest。Phase A は revision 1 で凍結、implementation head `8daf785c`）
- branch: `claude/content-unit-shader-render`（`develop` の `7925ed8c` から切った。PR の base は `develop`）
- implementation base commit: `7925ed8c`（`develop`、2026-12-08。S4-4b-8 のマージの後）
- implementation head commit: `8daf785c268ab02da73c817be3403057b713d167`
- A3 凍結記録: 承認者 owner（root）、2026-12-09、対象 Phase A revision 1（外部計画レビュー 2 巡目の整合 3 点を入れた本文。§5.1）。根拠: 外部計画レビュー 2 巡目の「新規の阻害なし」と、owner の会話の「コメント来たので確認して / それから凍結しよ」。凍結版の commit はこの記録を含む commit（SHA は票の外で渡す）
- risk: `normal`（program の行のまま。§2.3 の D-8）
- owner: root（依頼者）
- created: 2026-12-08
- expires: 2027-01-31、または Phase D で harvest・削除した時点
- harvest to: [実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（新しい節「単位の間で id が同じで bytes の違う shader（Editor、6000.6.9f1）」と、「SampleGame を単位に分けて出し、Play ボタンで遊ぶ」の「複製と同じ path」の読みの訂正）、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「単位に分けた revision の登録」の「保証しないこと」（答えが保証の範囲を変える時だけ）、[18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「単位に分けた build」の「配布での共有の意味」（同上）、[Harness README](../../tools/Harness/README.md)「実機の検証の scenario」（`Invoke-ScenarioTests -WithGraphics`）、program §8 の S4-4b-9 の行・§5.3 の結論・移送の項
- Phase A snapshot の取得案内・状態: 不要（A3 凍結 script・機械向けの期待値 file を置かない。答えは判断担当が凍結版の §2.5 の規則で生の記録から導く）
- Phase B result snapshot の取得案内・状態: 不要（スパイクの工程。判定の入力は実行担当の evidence bundle。動作確認の生の記録は B の手元の driver の run root（RunId `opcheck1`）に残し、判定の入力にしない）
- evidence bundle の取得案内・状態: ローカル固定済み（未昇格）。task `content-unit-shader-render` に実行担当の bundle（exec-1。全 EditMode 回帰と driver の run `exec1` の全記録）と判断担当の照合 script・出力の bundle（judge-1）の 2 つを `evidence stage` で置き、どちらも別 process の fetch で確かめた。取得案内は main checkout の git 管理外の取得案内の置き場にある（引渡し先: Phase D の owner。file 名は進行役の最終メッセージで渡す）
- C' blind bundle の取得案内・状態: 不要（`risk: normal` のスパイクで、独立レビューと証拠の監査を置かない。§5）
- 引継ぎ票:
  - **判定 C の出口（2026-12-09）:** 実行担当（全 EditMode 回帰 1 回と driver の 1 run）と判断担当（§2.5 の規則の offline の照合）を終えた（§7）。スパイクは GO で、B へ戻す指摘は無い。**次の Phase・役割: Phase D**（owner。マージの判断、harvest（§0 の harvest to）、HANDOFF の削除、Phase D の保存・引渡し確認）。**引き継ぐ commit:** この票を含む記録 commit（SHA は進行役の最終メッセージと PR #253 の状態ブロックで渡す）。implementation head は §0 の欄の SHA（この記録 commit は HANDOFF だけを変える）。
  - **Phase B の出口（2026-12-09）:** §4 の順に実装し、T0・T1 と動作確認（driver の 1 run）を終えた（§6）。差し戻しの条件と graphics device の `Null` には当たらなかった。**次の Phase・役割: 実行担当**（進行役が新しい session で起こす。下の進行役の手順 3 から）。**引き継ぐ commit:** この票を含む記録 commit（SHA は進行役が起動指示と PR #253 の状態ブロックで渡す）。implementation head は §0 の欄の SHA（実装 commit。この記録 commit は HANDOFF だけを変える）。push はしていない（手順 3 で進行役が行う）。
  - **Phase A の出口（凍結、2026-12-09）:** 外部計画レビュー 2 巡目の整合 3 点を入れて revision 1 で凍結した（§5.1）。**次の Phase・役割: Phase B**（進行役が起こす）。**引き継ぐ commit:** この票を含む commit（凍結版。SHA は進行役の起動指示と PR #253 の状態ブロックの `引き継ぐ commit` 行で渡す）。implementation base `7925ed8c`、implementation head は `未固定`。
  - **工程（flow.md の「スパイク・`research`」の行）:** Phase B（§4 の順に実装し、T0・T1 と動作確認を 1 回）→ 実行担当（新しい session。全 EditMode 回帰 1 回と driver の 1 run）→ 判断担当（新しい session。§2.5 の規則で生の記録から答えを出し、AC-7 の照合をし、基盤の差分を読む）→ owner（Phase D）。発見 C・独立レビュー・証拠の監査は置かない（§5）。
  - **読む範囲:** 進行役は §0・§2・§3・§4・§5 と、[SKILL.md](../../.agents/skills/osm-workflow/SKILL.md)、[flow.md](../../.agents/skills/osm-workflow/references/flow.md)、[phases-and-handoff.md](../../.agents/skills/osm-workflow/references/phases-and-handoff.md) の「引継ぎ票」「動作確認（Phase B の後）」「PR 状態ブロック」「実行担当と判断担当」、[review-evidence.md](../../.agents/skills/osm-workflow/references/review-evidence.md)、[Harness README](../../tools/Harness/README.md) の実機の検証の scenario と停止規則。各担当は SKILL.md の「作業ごとの読み先」の表のとおり。
  - **進行役の手順:**
    1. 開始の照合: 渡された SHA と HEAD が一致し、作業 tree が clean で、branch が `claude/content-unit-shader-render`。PR #253 の状態ブロックの `引き継ぐ commit` が同じ SHA。§0 の A3 凍結記録と票の次担当 B を確かめる。他の `Unity.exe` が動いていないか CIM で確かめ、動いていれば記録して終わるまで待つ（人や他の session の Unity を止めない）。
    2. Phase B の担当を起こす。B は main checkout の同じ branch で §4 の順に実装し、T0・T1（§5）を流し、§6 に実装の結果、領域 L・R・P・B の位置と画素の範囲（§2.4）、record・dump の書式を書く。続けて §5 の検証経路の動作確認（driver の 1 run。E1 と S）を 1 回流し、§6 の「動作確認」に対象 head・コマンド・生の観測・期待との差を書く（合否は書かない）。§4 の「Phase B から Phase A へ差し戻す条件」か、graphics device が `Null`（§5）に当たったら止まって §6 に書く。implementation head を §0 に固定し、実装と票を commit する（票の書き方は phases-and-handoff.md「引継ぎ票」）。push はしない。
    3. B の process の終了を待ち、commit を確かめる（差分が §3 の file と HANDOFF だけ、`*.asmdef` の差分が無い、implementation head の欄が規則どおり、検証用の checkout の後の `git status` が §6 で clean）。branch を push し、PR の本文の要約と状態ブロックを B と動作確認の完了に更新する（PR は Draft のままでよい）。
    4. 実行担当を起こす（新しい session、B の会話を渡さない）。実行担当は implementation head で (a) 全 EditMode 回帰 1 回（`pwsh tools/run-tests.ps1`、空 filter）、(b) driver `tools/s44b9-shader-units.ps1` の 1 run（§5 の検証経路。E1・S・Cleanup。保存する証拠を全て退避する）。Unity の実行は直列にする。証拠は review-evidence.md に従って `evidence stage` で固定する（task `content-unit-shader-render`。他のスライスの task は使い回さない）。最終メッセージに bundle の取得案内の所在と、各 process の終わり方を書く。
    5. 判断担当を、実行担当の process が終わった後に起こす。判断担当は bundle を取得し、凍結版の §2.5 の規則から照合 script を書いて offline で実行し（Unity は実行しない）、§2.7 の描画の答え（行 H・F・X・O）、bytes の答え（`PP`・`PE` ごとに観測と原因の読み）、正しい描画の比べ方、実データの答え（D-1 の表）を出し、AC-7 の照合をし、基盤（D-7）の差分を読んで指摘を返す。照合 script の本体は git に入れない。進行役が §7 に写して commit・push し、状態ブロックを「判定 C 完了」相当に更新する（結論は状態ブロックに書かない）。
    6. 行 H・AC-7 の食い違いなら、B に修正させ（修正 1 巡につき 1 commit）、判断担当が決めた[取り直し](../../.agents/skills/osm-workflow/references/flow.md#取り直しと既知の失敗の受容)の範囲で実行担当・判断担当をやり直す。B へ戻すのは 2 回まで（§2.7 の停止規則。3 回目は止まる）。行 F、graphics device が `Null`、§4 の差し戻しの条件は、事実と一次証拠を §7 に書いて止まる（設計を足さない）。
    7. 止まる時と終わる時: §0 の status と票を次の担当（Phase D の owner、または止まった理由）へ書き換えて commit・push し、PR の状態ブロックを更新し、最終メッセージに経過・各担当の結果・未完了の事・flow.md の「効果の測定」の値を書く。
  - **担当の起こし方（owner の指定）:** 担当は進行役が CLI で background に起こす（`claude -p --model opus --permission-mode auto --output-format stream-json --verbose -n <名前> "<指示>"`。launcher で `[Console]::OutputEncoding` と `$OutputEncoding` を UTF-8 にしてから呼ぶ。start_session のカードは使わない）。Claude の担当は Opus。**Fable と、Codex の astra・sol は使わない（owner、2026-12-09）。** Sonnet・cursor-agent・cursor[bot] も使わない。別系列の担当は置かない。担当への指示は「`docs/handoff/CONTENT_UNIT_SHADER_RENDER.md` の §0 の引継ぎ票に従って <Phase と役割> を行う。引き継ぐ commit は <SHA>。」と、役割に固有の入力（bundle の取得案内の所在）だけにする。担当の完了は result の行ではなく process の終了で待つ（result の後も process が生きている間は `--resume` しない）。実行担当・判断担当は B と同じ model の別 session で、「独立性制約あり（同じ系列の別 session。共通の盲点がありうる）」と §7 に記録する。
  - **担当に共通の非対話の前提:** owner は答えられない。担当は確認を求めず、停止規則で止まる。他の担当を起こさない。B 以外の担当は HANDOFF を編集せず、commit・push・PR へのコメントをしない（記録・push・状態ブロックの更新は進行役）。結果は最終メッセージに全部書く。Unity を伴う run は `Start-Process` で切り離し、10 分以内の前景の確かめを繰り返して待つ。run の終わりを待たずに turn を終えない。Unity の終了の stall は [Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) の停止規則で止め、止めた run も XML・結果 file が揃っていれば証拠にする。既知の受容（`-nographics` の VFX の `Inconclusive`、content build の staging の `Directory.Move` の access denied、終了の stall、`Main thread operation timed out` の 1 句）は差し戻しにしない。
  - **必要な権限:** main checkout の読み書きと branch への通常の push（進行役だけ。force push と develop・main への push はしない）、Unity 6000.6.9f1 の batch 実行（`-WithGraphics` を含む）、検証用の checkout の操作（Harness README の「検証用の checkout の操作」）、Artifact Storage の通常操作（fetch・stage・inspect。AGENTS.md の Artifact Storage の通常操作の必読文書を先に読む）。資格情報の操作が要る時は止まる。
  - **停止規則:** 凍結条件（§2）を変えない。設計判断が要る時・凍結済みの条件の意味が変わる読みが要る時は止まって §7 に書く。§3 に無い製品の code・SampleGame の asset を変えない。機械向けの期待値・照合 script の本体を git に入れない。
  - **引き渡さないもの:** 前の担当の会話。判断担当に実行担当の会話を渡さない（記録された §6 と bundle は読んでよい）。

### 実測の方法

- base `7925ed8c` の main checkout（clean）で code・文書・手元の build の出力を読んだ。Unity の build・test・Editor は使っていない。
- 計画の入力: program §8 の S4-4b-9 の行、「S4-4b-5 から移送した入力」の S4-4b-9 の (1)(2)（(2) は「S4-4b-2 から移送した入力」の S4-4b-5 の (2)）、§5.3 の S4-4b-5・S4-4b-8 の結論、実測の事実の「build をまたぐ同じ file」「同じ id で中身の違う file を持つ 2 つの directory の登録（上書き）」「同じ revision の単位を load の後に足す」「SampleGame を単位に分けて出し、Play ボタンで遊ぶ」。
- 手元の出力で確かめた事実（D-0 の根拠）: 宣言の無い `spring-full` の build の出力（`artifacts/bs2b/work/StandaloneWindows64-Player/spring-full/`）の Unity の manifest（`.json`、欄 `SerializedFiles` の各項目が `ID`（`<32 桁>.cfid`）と `ContentHash` を持つ）を読み、212 項目のうち 211 項目で directory の file 名が `<ContentHash>.cf` に一致し、`<ID>` を名前にした file は 0 だった（残る 1 項目は built-in の `Library/unity default resources`）。`unity/Library/BuildHistory/*/ContentLayout.json` の 50 個で、URP の `Lit`（`Packages/com.unity.render-pipelines.universal/Shaders/Lit.shader`）の serialized file の `ID` は全て `60e222f25a95302c94c80eef3f2e71ce.cfid` だった。
- 読んだ code（主な物）: `UnityContentDirectoryAdapter`（:68-71 target の検査、:146-151 build の引数、:207-213）、`tools/s44b5-samplegame-units.ps1`（:114-150 E1 の退避）、`tools/Harness/Scenario.psm1`（:653-700 `Invoke-ScenarioTests`）、`tools/Harness/ScenarioUnity.psm1`（:80 batch の引数に `-nographics`）、`tools/run-tests.ps1`（:17-30、:222 `-WithGraphics`）、`VfxPlayTestFixture`（:38、:180-196 graphics の前提）。Unity 6000.6.9f1 の `UnityEditor.dll` と `UnityEditor.xml` で `ShaderUtil.allowAsyncCompilation`・`ShaderUtil.anythingCompiling`・`IPreprocessShaders.OnProcessShader` と `BuildContentOptions` の値を確かめた。
- S4-4b-0 の HANDOFF（`653ac252^`、spike の形と round を process ごとに分けた理由）と S4-4b-8 の HANDOFF（`5959c51f^`、計画の形）を読んだ。

## 1. 目的と対象外

- 目的: OSM の利用者が、1 つの revision を単位に分けて出した時に、単位ごとの build が別々に持つ同じ shader（同じ id で bytes が違いうる）を並べて登録しても、Editor の Play の描画が分けない revision と同じになるかを知り、壊れるなら何が起きるか（どの単位の写しが使われるか）、Editor の Play の描画が単位の bytes に依るのか、正しい描画を何と比べればよいかを、測った事実として持てるようにする。あわせて、SampleGame の実データで単位の間に id が同じで bytes の違う file がどれだけあるかを知る。
- 利用者: OSM で単位に分けた revision を作り、Editor の Play で遊ぶ開発者（SampleGame の開発者を含む）と、後続の行（Player の S4-5、分け方を直す行）の計画の担当。
- 対象外:
  - Player での描画（S4-5。Player は単位の bytes の variant だけを持つ見込みで、本スライスの答えは入力になる）。
  - SampleGame の実データの描画の画素の比べ（本スライスは実データの衝突を数えるだけ。§2.6）。
  - 描画が壊れた時の直し方（shader を祖先の単位に置く、variant の和を持たせる等。答えが「壊れる」なら program に新しい行を立てる入力にする）。
  - 窓のある Editor、Domain Reload 有効の Play、非同期の shader の compile の途中の表示（§2.3 の D-5）、Graphics・URP の stripping の設定の違い、別の PC・`Library`・graphics API。
  - script をまとめた file の衝突（既知。実測の事実「同じ revision の単位を load の後に足す」と S4-4b-8 の結論）。
- 現況（base `7925ed8c`）:

| 部品・事実 | 今あるもの | 欠け |
|---|---|---|
| 単位の build | 単位ごとに別の `BuildContentDirectory` を呼び、子の root が直接参照する祖先の持ち主の asset と、持ち主の無い asset（package の shader を含む）を、それを使う単位の全てに写す（18 章「単位に分けた build」の「配布での共有の意味」） | 写した shader の bytes が単位の間で違うかを、id で見たことが無い |
| `Lit` の bytes | 別々の build の間で、URP の `Lit` は root の集合で bytes が変わる（S2-0。理由は未確認で、build の material の keyword で variant の集合が変わるという仮説） | 単位の間で並べた時の描画を見ていない |
| 同じ id の file の登録 | 中身の違う同じ id の file を両方登録すると、root から引く要求は後から登録した単位の file に寄り、Scene の直接参照はその Scene のある単位の中で解決し、既に載っている同じ file の実体があればそれを返す、と読むと全ての観測と合う（推測。S4-4b-0） | shader について確かめていない。`-nographics` なので variant の欠けは見えなかった |
| S4-4b-5 の入力 | 「単位の間で同じ相対 path・違う SHA-256 の file」は `BuildManifestHash.txt` の 1 件 | **この検査は shader の衝突を見つけられない。** file 名は Unity の内容 hash で、bytes が違えば名前も違う。id（`.cfid`）は manifest の中にだけある（§0 の実測の方法。D-0） |
| 描画の手段 | `run-tests.ps1 -WithGraphics`（`-nographics` を付けない）、VFX の PlayTests の RenderTexture | 実機の検証の基盤（`Invoke-ScenarioTests`・`Invoke-ScenarioBatch`）は graphics を付けられない（`run-tests.ps1` へ `-WithGraphics` を渡す口が無く、batch は `-nographics` 固定） |

- UC ごとの利用者の入力: なし（本スライスは測るだけで、利用者の操作を足さない・変えない）。

## 2. 意思決定と受け入れ境界

### 2.1 用語

- **Lit:** URP の `Packages/com.unity.render-pipelines.universal/Shaders/Lit.shader`。
- **写し:** ある単位の directory にある、ある asset の serialized file（manifest の `SerializedFiles` の 1 項目）。
- **衝突:** 2 つ以上の単位の manifest に同じ `ID` があり、`ContentHash` が違うこと。`ContentHash` も同じなら **重複**。
- **fixture の単位:** §2.3 の D-2 の合成の単位 `UP`・`UE` と、分けない対照 `UA`。
- **round:** Unity の process 1 つの中の 1 回の Play で、登録・load・描画・記録・解除を行う 1 組（S4-4b-0 と同じく、process ごとの最初の Play）。

### 2.2 理想の形と根

- **理想:** 単位に分けた revision は、どの登録の順・load の順でも、分けない revision と同じ描画になる。利用者は単位の境界を意識しない。
- **根（仮説）:** 単位ごとの build は、その単位の material だけを見て shader の variant を作る（S2-0 の仮説）。同じ id の shader の写しが単位ごとに違う variant の集合を持ち、Play の中では同じ id の実体が 1 つに寄りうる（S4-4b-0 の推測）。寄った実体が、ある material の要る variant を持たなければ、その material は別の variant で描かれる。
- **未知（このスライスが測る）:** (a) 単位の build で Lit の写しが分かれるか（衝突が起きるか）。(b) Editor の Play の描画が、単位の bytes の variant に限られるか（Editor が自分で compile するなら、Editor では壊れない）。(c) 並べた時に、どの写しが使われ、描画が分けない対照と同じか。(d) 実データでの衝突の量と種類。
- 距離が分からないので、直す設計の前に測る。答えは program の次の行（直す行を立てるか、S4-5 へ送るか）を決める入力にする。

### 2.3 設計の決定（担当が決めた物。理由つき）

- **D-0 衝突は manifest の `ID` と `ContentHash` で数える。** 単位の directory の Unity の manifest（`SerializedFiles`）を単位ごとに読み、`ID` で突き合わせ、`ContentHash` が違えば衝突、同じなら重複とする。`ID` から source asset の path へは、その単位の build の `ContentLayout.json`（`SerializedFiles` の `ID` と `SourceAssets`）で引く。manifest と layout の対は、layout の `BuildManifestHash` が単位の directory の `BuildManifestHash.txt` の中身に一致する物とする（3 つの値は改行と BOM を除いて比べる。対が 1 つに決まらない時は、その単位の path を「分からない」にする）。`IsBuiltIn` の項目（`Library/unity default resources`。`ContentHash` が無い）は数えない。1 つの serialized file は多くの source asset を持ちうるので（手元の layout に 451 件の file がある）、表は `ID` ごとに単位ごとの `SourceAssets` の path の列を並べ、種類は次の順で決める: `ID` が `0000000000000000f000000000000000.cfid`（built-in の extra）なら「built-in」、`SourceAssets` に `.shader` か `.shadergraph` があれば「shader」、`.cs` の MonoScript だけなら「script」、それ以外は「その他」。root の注記は単位ごとに付ける: その単位の layout の `LoadableObjectIds`・`LoadableSceneIds` の GUID を root の asset とし、`SourceAssets` が全て root の asset なら「root」、root の asset を含まなければ「非 root」、両方を含めば「混在」、layout の対が決まらなければ「不明」。種類も layout の対が決まらなければ「不明」とし、衝突・重複の数そのもの（manifest だけで決まる）とは分けて書く（外部計画レビュー P2）。S4-4b-5 の「同じ相対 path・違う SHA-256」の検査は file 名が内容 hash なので衝突を数えられず、入力として使わない（harvest で実測の事実の該当の文に読みの注を足す）。
- **D-1 実データは数えるだけにする（問い (d)。「S4-4b-5 から移送した入力」の S4-4b-9 の (2)）。** SampleGame の `spring-full` を S4-4b-5 と同じ製品の batch（`SampleGameUnitReleaseBatch`）で単位に分けて出し、4 単位の manifest と layout を退避して、判断担当が D-0 の規則で衝突と重複の表（`ID`、種類、単位ごとの root の注記（root・非 root・混在・不明。D-0）と source asset の path、`ContentHash` ごとの単位）と、比べた総数（単位ごとの項目の数、2 つ以上の単位にある `ID` の数）を作る。root でない依存の衝突は、どれかの単位の注記が「非 root」か「混在」の行として読み、「不明」の行は別に数える（外部計画レビュー 2 巡目の 1）。実データの描画は測らない（理由は §2.6）。
- **D-2 描画は合成の fixture で測る（問い (a)(b)(c)。移送の (1) の「bytes の違う shader の file が並ぶ単位の組を作る手段」の決定）。** fixture は repo に commit する asset（`unity/Assets/OneStarMaker/Tests/Editor/Spikes/ShaderUnits/Fixture/`、固定 GUID の `.meta` つき。harvest の後に harness ごと消す）:
  - material `MatPlain`: shader Lit、`_BaseColor` 黒（0,0,0,1）、`_EmissionColor` 青（0,0,1）、keyword `_EMISSION` なし、`m_LightmapFlags` 4（`EmissiveIsBlack`）、`_Metallic` 0、`_Smoothness` 0。
  - material `MatEmit`: shader Lit、`_BaseColor` 黒、`_EmissionColor` 赤（1,0,0）、keyword `_EMISSION` あり、`m_LightmapFlags` 2（`BakedEmissive`）、`_Metallic` 0、`_Smoothness` 0。
  - URP は import と Inspector で `m_LightmapFlags` から `_EMISSION` を書き直す（`MaterialPostprocessor`、`BaseShaderGUI` の `FixupEmissiveFlag`。A2 の CX-6）ので、上の flags を keyword と揃えて保存し、URP の material の版の sub-asset（AssetVersion）つきで commit する。B は保存の後に Editor を開き直しても `.mat` が変わらないこと（`git status` が clean）を確かめる。
  - Scene `ScenePlain`: built-in の Quad の mesh に `MatPlain` を付けた GameObject 1 つ（位置は §2.4 の領域 L）。light・camera・script を置かない。Scene の lighting は ambient を Flat の黒、skybox なし、反射の強さ 0、fog なし。
  - Scene `SceneEmit`: 同じ形で `MatEmit`（位置は領域 R）。
  - 単位: `UP`（root `ScenePlain`）と `UE`（root `SceneEmit`）を別々の build に、対照 `UA`（root `ScenePlain` と `SceneEmit`）を 1 つの build にする。directory の root は S4-4b-0 と同じく、メモリ上の `BuildContentRoot`（製品の `OneStarMaker.Runtime`）で、entry は Scene の `LoadableSceneId`（`Unity.Loading`）にする（製品の `UnityContentDirectoryBackend.GetRoots` が読む形。A2 の AG-3）。`BuildContentRoot` は script の型なので各単位に script をまとめた file が入り、その file の衝突は既知（S4-4b-0 で Error 0）で答えに使わない。harness は `Assets/` の下に asset を作らず、Scene を保存しない。build は製品の adapter と同じ引数（`BuildCompression.Uncompressed`、`extraScriptingDefines` は空、Active Build Target は StandaloneWindows64 の Player）に `BuildContentOptions.CleanBuildCache` だけを足して（製品は `None`）、`BuildPipeline.BuildContentDirectory` を直接呼ぶ（S4-4b-0 と同じ。単位の build は単位ごとに別の呼び出しなので、Unity から見て同じ形）。`CleanBuildCache` は build の cache が当たって D-4 の variant の記録の callback が呼ばれない道を消すため（A2 の CX-7）で、S2-0 は `CleanBuildCache` の有無で同じ bytes を見た。出力は run の外部 root に置く。
  - **選んだ理由:** 衝突を確実に作り、正しい描画と間違った描画を material の設計から導ける。base color を黒にしたので、light が無ければ拡散の寄与は 0 で、色は emission だけで決まる。`MatPlain` は正しい variant（`_EMISSION` なし）なら黒、`_EMISSION` のある variant で描かれれば青になり、`MatEmit` は正しければ赤、`_EMISSION` の無い variant で描かれれば黒になる。どちらの間違いも、正しい色から遠い色に写る。
  - **退けた手段:** (i) 別の宣言（`spring-whitebox` 等）の実 build: Lit が分かれる保証が無く、正しい描画を導けない。(ii) 別の時点の build: source が同じなら bytes が同じ（S2-0）。(iii) 上書き: 上書きの root が base を隠す別の規則が混ざる。(iv) SampleGame の実データの Play の画面: 衝突が無ければ何も測れず、あっても正しい画面を導く対照が無い。
- **D-3 round は process ごとに分け、対照を 2 つ置く。** round（どれも Editor の Play、`-WithGraphics`）:
  - `R0`（Editor の対照。content を使わない）: `ScenePlain`・`SceneEmit` を `EditorSceneManager.LoadSceneInPlayMode` で asset の path から additive に load し、描画する。続けて probe の quad（§2.4）を描く。harness・camera・領域・閾値が正しいことの対照。
  - `RA`（分けない対照）: `UA` だけを登録し、両 Scene を load して描画し、probe の quad を描く。**正しい描画の基準**（問いの「何と比べるか」の答えの候補）。
  - `RPE`（主。`UP` が先）: `UP` を登録 → `ScenePlain` を load → 確認点 C1（描画）→ `UE` を登録 → `SceneEmit` を load → 確認点 C2（描画）→ 全て離して解除。
  - `REP`（主。`UE` が先）: `RPE` の `UP` と `UE`、`ScenePlain` と `SceneEmit` を入れ替えた列。
  - `PP`（probe。`UP` だけ）: `UP` を登録 → `ScenePlain` を load → 確認点 C1（描画）→ probe（D-4）→ 解除。
  - `PE`（probe。`UE` だけ）: `UE` を登録 → `SceneEmit` を load → 確認点 C1（描画）→ probe → 解除。
  - **主の round は probe をしない**（外部計画レビュー P1-2: probe が compile・再利用させた variant が同じ process の後の描画の欠けを隠しうる）。probe は自分の process の単一の単位の round で行う。
  - `RBoth`（主。load の前に両方登録）: `UP` → `UE` の順に登録 → `ScenePlain` → `SceneEmit` の順に load → 確認点 C1（描画）→ 解除。`ScenePlain` の Lit の参照が後から登録した `UE` の写しへ寄るかを見る（S4-4b-0 は root の要求が後から登録した単位へ寄るのを見たが、root でない依存の寄り方は見ていない）。
  - `RBothRev`（主）: `UE` → `UP` の順に登録 → `SceneEmit` → `ScenePlain` の順に load → 確認点 C1 → 解除。`SceneEmit` の Lit の参照が `UP` の写しへ寄るかを見る。
  - **測る経路の範囲（A2 の CX-5）:** 各 material は 1 つの単位にだけあり、Scene の直接参照から載る。material を root から引く要求と、material を複数の単位に複製した形（実データの `DemoCellLit.mat`）は測らない（§2.8）。
  - 各 round は別の Unity の process（`run-tests.ps1 -WithGraphics -Filter <その round の test>`）で、その process の最初の Play で行う（同じ process の前の round の実体を持ち込まない）。順は build の process → `RPE` → `REP` → `RBoth` → `RBothRev` → `PP` → `PE` → `RA` → `R0` で、process は 9 つ（build 1、round 8）。この順と数を §5 の driver も使う（外部計画レビュー P1-1）。probe と対照の probe は Editor の variant を compile して `Library` の shader cache に残しうるので、主の round の後に置く（A2 の CX-9）。`Library` の cache は動作確認・build・全回帰・前の run で温まっている可能性があり、cold であることは求めない。round ごとの cache の一覧と、主の round が probe なしの条件で取れたことを成果の範囲に書く。各 round の前後に `Library/ShaderCache` の file の一覧（名前・size・更新時刻）を記録する。cache は process をまたいで残り、検証用の checkout の `Library` は run の間で使い回すので、成果の範囲に cache の状態を書く。
  - **印:** round の test は、native の登録の直前に「round 開始」、各確認点の描画の前後に「確認点 Cn 開始・終了」、probe の round と対照の probe の前後に「probe 開始・終了」、解除の後に「round 終了」の印を record に書く（A2 の CX-4）。
- **D-4 probe の quad で「Editor の描画が単位の bytes に限られるか」を見る（問い (b)）。** `PP`・`PE` の確認点 C1 の後に、load した Scene の material（`PP` では `MatPlain`、`PE` では `MatEmit`）から `new Material(m)` で runtime の写しを作り、`PP` では `_EMISSION` を有効に、`PE` では無効にして、harness が作る quad（領域 P）に付けて描画する。`PP` の probe は、`UP` の写しの Lit の `_EMISSION` の variant で描ければ青、描けなければ黒になる見込み。`PE` の probe は、`UE` の写しの `_EMISSION` なしの variant で描ければ黒、描けなければ（Unity が近い variant を選び）赤になる見込み。probe の material について、runtime の `shaderKeywords` と `IsKeywordEnabled("_EMISSION")`、shader の名前と `EntityId`（元の material の shader と同じか）、`passCount` を記録する（外部計画レビュー P1-3）。`R0`・`RA` の probe（`MatPlain` の写しに `_EMISSION`）は青になるはず（keyword の切り替えが効く対照）。
  - probe は確認点 C1 の L・R・B の描画と記録が終わった後に、印「probe 開始」「probe 終了」の間で行い、終わったら probe の quad と material を破棄する。`PP`・`PE` の色と log は bytes の答えにだけ使い、描画の答え（§2.7 の行 X・O）には使わない（A2 の CX-2）。`R0`・`RA` の probe も同じ形（`MatPlain` の写しに `_EMISSION`）で、keyword の切り替えが効く対照にする。
  - **variant の記録の限界:** callback の記録は build の途中の variant の一覧で、serialized file の bytes の中身の棚卸しではない。また描画が実際に使った pass は観測しない。記録は「その build の callback が見た Lit の variant に、probe の keyword の状態の物が無かった」ことまでを示す。
  - **variant の記録:** harness の build の process は、`IPreprocessShaders` の実装（`callbackOrder` は `int.MaxValue`。他の stripping の後に残った variant を見る）で、harness の build の呼び出しの間だけ（static の旗で有効にする。それ以外の build では何もしない）、Lit の variant ごとの pass の名前・snippet の種類・keyword の名前の列を build ごとに file に書く。build ごとに callback が呼ばれた回数（Lit とそれ以外）も書く。Unity が content の build でこの callback を呼ぶかは未確認で、呼ばれなかった事実も記録する（§5 の未知の経路）。
  - **recorder の制約（I1。A2 の AG-4）:** 旗は harness の各 `BuildContentDirectory` の呼び出しの周りで try/finally で立てて下ろす。callback は旗が立っていても `IList<ShaderCompilerData>` を変えない（読むだけ）。書き先は旗と一緒に static で渡し、callback の中で環境変数を読まない。旗が下りている時は何もせずに返る。test の asmdef（`defineConstraints: UNITY_INCLUDE_TESTS`）の中にあるので、harvest までは test framework のある全ての Editor の build で登録されるが、旗の無い build では読むだけでもない（何もしない）。判断担当は差分でこの 4 点を読む。recorder を入れた状態で測ったことを成果の範囲に書く。
- **D-5 描画の条件を固定する。** camera は harness が round の中で作る（Scene に置かない）: 正射影、`orthographicSize` 1、位置 (0,0,-10)、+z を向く、背景は単色で、URP は背景色を sRGB として線形へ直して clear する（`UniversalRenderPipeline` の `ConvertSRGBToActiveColorSpace`。project は Linear）ので、`backgroundColor` を sRGB の (0.5,0.5,0.5,1)（線形で約 0.214）にする（A2 の CX-1）。post processing なし、target は 64×64 の RenderTexture（線形、`ARGBHalf`）。描画は確認点ごとに `Camera.Render()` を 2 回呼び、それぞれ `ReadPixels`（`RGBAFloat`）で読む（2 回の差を揺れとして記録する）。描画の前に `ShaderUtil.allowAsyncCompilation = false` にし（非同期の compile の仮の色を答えに混ぜない）、round の終わりに元の値に戻す。描画の前と後の `ShaderUtil.anythingCompiling` を記録する。harness は round の初めに空の Scene を作って active にし、その `RenderSettings` を ambient の Flat の黒、反射の強さ 0、skybox なし、fog なしにし、描画の前に有効な `Light` の数を記録する（fixture の Scene は light を持たないので 0 の見込み。0 でなければ harness の欠け）。
- **D-6 harness は記録だけを書き、答えは判断担当が生の値から出す。** harness は色を分類しない。領域ごとの線形の RGB の平均（float）と、全画素の線形の RGBA の値の dump（JSON、64×64）と、目で見るための PNG（sRGB に直した 8 bit。判定には使わない）、各 material と shader の観測（名前、`EntityId`、`AssetDatabase.Contains`、material の `shaderKeywords`）を書く。分類と答えは判断担当が §2.5 の規則で出す（harness の分類の誤りで答えが変わる道を作らない）。
- **D-7 基盤に `Invoke-ScenarioTests -WithGraphics` を足す。** 今の基盤は graphics を付けられない。`Invoke-ScenarioTests`（`Scenario.psm1`）に switch を 1 つ足し、子の argv を組む `Invoke-ScenarioTestRunner`（`ScenarioUnity.psm1`）を通して `run-tests.ps1 -WithGraphics` へ渡し、driver の記録（`test-run` の行）に `withGraphics` を残す。「今回の step」の判定（今は `projectPath` と `filter` を比べる）に step の `withGraphics` の一致を足し、Harness README の判定の文も合わせる（A2 の AG-2）。offline test（`ScenarioUnity.Tests.ps1` の argv の test と `ScenarioDriver.Tests.ps1`）に、switch の有無で子の引数と step の照合が変わることの test を足す。基盤は `run-tests.ps1` の process を止めない契約のまま（期限は足さない。A2 の AG-1・CX-3）。harvest の後も残す（Player の行や描画の検証が使う。小さく、使い手が program にある）。`Invoke-ScenarioBatch` は変えない（D-1 の batch は graphics が要らない）。
- **D-8 risk は `normal`。** 製品の Runtime・Editor の code を変えない。残る変更は基盤の switch 1 つ。spike の code と fixture は harvest の後に消す。

### 2.4 このスライスの問いと、進める最低条件

- **このスライスが答える問い:** 単位の間で id が同じで bytes の違う Lit を並べて登録した Editor の Play で、描画は分けない revision と同じになるか。正しい描画を何と比べればよいか。Editor の Play の描画は単位の bytes の variant に限られるか。SampleGame の実データの単位の間に、id が同じで bytes の違う file はどれだけあるか。
- **成果の範囲:** 「この PC、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、Enter Play Mode は Domain Reload 無効、`run-tests.ps1 -WithGraphics` の batch（D3D11 の想定。実の graphics API を記録する）、loose file、合成 fixture 1 つ、同じ `Library`、製品の登録の口と検証を通さない native の登録、非同期の shader の compile を止めた描画、fixture の build に `CleanBuildCache`、variant の recorder を入れた Editor、検証用の checkout の `Library` の shader cache の状態（round ごとの一覧）、各 material が 1 つの単位にだけあり Scene の直接参照から載る経路」に限る。record の先頭に書く。
- **領域:** RenderTexture の画素の範囲で、L（`ScenePlain` の quad。左上）、R（`SceneEmit` の quad。右上）、P（probe の quad。下の中央）、B（背景。quad の外の角）。位置と画素の範囲は Phase B が決めて §6 に写し、`R0` の記録で quad が領域を覆うことを確かめる。確認点でまだ載せていない Scene の領域は背景であることを読む（`RPE` の C1 の R は背景が正しい）。
- **不変条件:**
  - **I1 測る物を変えない。** fixture の build・round は製品の asset・設定・`Library` の外の状態を変えない（Graphics・URP の設定、Player の設定、SampleGame の asset）。崩しうる経路: harness が `RenderSettings` を Scene の asset に保存する、`IPreprocessShaders` が他の build（全回帰の content build、SampleGame の build）でも variant を落とす・記録する、round の後に `allowAsyncCompilation` を戻さない、fixture の material を Play の中で直接書き換えて保存する。
  - **I2 否定の結果を未判定に落とさない。** 対照（`R0`・`RA`）が成り立つ時、主の round の「round 開始」の印の後に起きた描画の違い・Error・Exception・Assert・確認点の記録の欠け・process の異常の終了・NUnit の `[Timeout]`・`Inconclusive` は、描画の答え（壊れる）に入れ、未判定にしない。崩しうる経路: 主の round の失敗を harness の失敗と読む、Error を描画の区間でしか数えない、他の thread の log を落とす、主の round の process の異常を「記録が無い」で未判定にする。
  - **I2b 描画と関係の無い失敗を否定の答えにしない。** 「round 開始」の印より前の失敗（起動・import・compile、`-Filter` の 0 件・`-ExpectedTotal 1` の不一致、graphics device が `Null`）と、probe の round（`PP`・`PE`）の事象は、描画の答えに入れない。崩しうる経路: process の異常を印を見ずに行 X に入れる、probe の round の Error を描画の答えに混ぜる。
  - **I3 対照が成り立たなければ答えを出さない。** `R0` か `RA` が §2.5 の期待と違えば、主の round の結果から描画の答えを出さず、harness か前提の欠けとして B へ戻す。
- **成立条件:**
  - **S0 主の round は probe なし:** `RPE`・`REP`・`RBoth`・`RBothRev` の process は probe の印を持たない。
  - **S1 前提が揃う:** `UP` と `UE` の manifest に Lit の `ID` があり `ContentHash` が違う（衝突。D-0）、`UA` にも Lit がある、fixture の material の保存された keyword が D-2 のとおり。
  - **S2 対照が成り立つ:** `R0` と `RA` の L・R・B が §2.5 の正しい色で、P が「描けた時の色」。
  - **S3 主の round の記録が揃う:** `RPE`・`REP`・`RBoth`・`RBothRev` の各確認点の領域の値と観測、各 round の Error・Exception の数、process の終わり方。
  - **S4 実データを数えた:** `spring-full` の 4 単位の衝突と重複の表が証拠に在る。

### 2.5 受け入れ条件（判断担当の規則）

- **AC-1（S1）:** 判断担当が退避した manifest と layout から D-0 の規則で、`UP`・`UE`・`UA` の Lit の `ID` と `ContentHash` を求める。`UP` と `UE` の Lit が衝突なら成り立つ。重複（`ContentHash` が同じ）なら S1 は成り立たず、描画の答えは「この fixture では Lit の bytes が分かれなかった」（§2.7 の行 F）。material の keyword は checkout の `.mat` の `m_ValidKeywords`（無ければ `m_ShaderKeywords`）を読み、`MatPlain` に `_EMISSION` が無く `MatEmit` にあることを確かめる（違えば fixture の欠けで B へ戻す）。
- **AC-2 色の分類（判断担当が全画素の dump から領域の線形の RGB の平均を自分で求めて出す。2 回の描画の両方で同じ分類の時だけその分類、違えば「他」）:** 赤 = R ≥ 0.5 かつ G・B ≤ 0.1。青 = B ≥ 0.5 かつ R・G ≤ 0.1。黒 = R・G・B ≤ 0.06。背景 = R・G・B がどれも 0.15〜0.30 で、互いの差が 0.03 以下。それ以外は「他」（error の magenta、async の仮の色を含む）。黒と背景の範囲は重ならない（A2 の CX-1）。
- **AC-3 正しい色:** 載せた Scene の L は黒、R は赤、まだ載せていない Scene の領域と B は背景。P は正しい色と呼ばず、「描けた時の色」（`R0`・`RA`・`PP` は青、`PE` は黒）と「描けなかった時の色」（`PP` は黒、`PE` は赤）で読む。
- **AC-4（S2）:** `R0` と `RA` で、描画した全ての領域が AC-3 の正しい色で、その round の区間（登録の前から解除の後まで）の Error・Exception・Assert の記録が 0 で、process が自分で終わり test が `Passed`。`R0`・`RA` の P が「描けた時の色」であること。描画の後の `anythingCompiling` が偽で、有効な `Light` が 0 であること。両 material の runtime の `shaderKeywords` が D-2 の keyword であること。`R0` の記録で、`MatPlain`・`MatEmit` の shader が `AssetDatabase.Contains` の真の Lit であること。`RA` の記録で、両 material の shader が同じ `EntityId` で `AssetDatabase.Contains` が偽であること（content から載った写し）。どれかが違えば I3 で B へ戻す（理由と生の値を記録する）。
- **AC-5（S3、主の round）:** `RPE`・`REP`・`RBoth`・`RBothRev` の各確認点で、L・R（その時点で載せた物）・B の色、両 material の shader の `EntityId` が同じか、`AssetDatabase.Contains`、Error・Exception・Assert の数（「round 開始」から「round 終了」まで。`Application.logMessageReceivedThreaded` で他の thread の log も受ける。A2 の CX-8）、印の有無、描画の後の `anythingCompiling`、XML の test の結果（`Passed`・`Failed` とその message）、process の終わり方（自分で終わった・Unity の終了の既知の stall で止めた・異常の終了・NUnit の `[Timeout]`（round の test は 30 分、build の test は 60 分）・XML の無い停滞を実行担当が Harness README の停止規則で止めた）を記録から読む。既知の終了 stall（XML の完成の後）は終わり方を「stall」と書き、記録が揃っていれば読む。主の round の描画の後に `anythingCompiling` が真なら、非同期の compile を止められていない harness の欠けとして B へ戻す。主の round の process に probe の印がある（S0 が成り立たない）時も harness の欠けとして B へ戻す（行 H）。
- **AC-6（S4）:** 判断担当が D-1 の表を作る。表が作れれば成り立つ（数の大小は合否にしない）。
- **AC-7 記録と生の証拠の照合:** 判断担当は、harness の記録の領域の平均が dump から求めた平均と 0.01 以内で一致すること、round の process の終わり方を `run-tests.ps1` の step と XML で、Error の数を round の区間の Editor.log（`Error`・`Exception` の行）で確かめる。あわせて、driver が呼んだ process の一覧と順が D-3 の 9 process と一致することを step の記録で確かめる（build の process の失敗で round を呼ばなかった時を除く）。食い違いは harness の欠けとして B へ戻す。
- 例（時点と優先の読み違いを防ぐ）: `RPE` の C2 で R が黒、他は正しく Error 0 → 「壊れる」（`MatEmit` が `_EMISSION` の無い variant で描かれた）。`RPE` の process が「round 開始」の後、C2 の印の前に異常に終わり、`R0`・`RA` は成り立つ → 「壊れる」（I2。未判定にしない）。`RPE` の process が「round 開始」の前に compile error で終わる → harness の欠け（I2b。B へ戻す）。`RPE` の C1 の R が背景 → 正しい（`SceneEmit` はまだ載せていない）。`PP` の probe の区間に Error が 1 件、主の round は全て正しく Error 0 → 描画の答えは行 O、Error は bytes の答えに書く。`RBoth` の色が全て正しく Error 0 で process は自分で終わったが、XML の test が `Failed`（harness の assert）→ 行 O にしない（行 X の「証拠の欠け」か、印より前なら行 H）。`R0` の P が黒 → I3 で B へ戻す（keyword の切り替えが効かない harness）。

### 2.6 スライス分割の判断（A1 の終わり）

- 契機: 「受け入れ条件に別の問いの判定に使うものが混じる」に当たりうる（実データの衝突の数え（d）と、合成の描画（a)(b)(c)）。
- 判断: 分けない。(d) は E1 の batch 1 回と判断担当の offline の数えで、描画の round と独立に失敗しうるが、どちらも同じ根（単位の写しの衝突）の量と影響を測り、program の次の行を決める 1 つの入力になる。(d) が失敗しても (a)〜(c) の答えは出せ、逆も同じ（§2.7 で別々に答える）。
- 実データの描画の画素は採らない: 正しい画面を導く対照が無く（分けない `spring-full` の Play の画面は camera・時刻・VFX で揺れる）、(d) で Lit の衝突が無ければ測る物が無い。(d) に Lit の衝突があれば、合成の答えをその単位の組に当てはめる読みを結論に書き、画素の確かめは後続へ送る（§2.8）。

### 2.7 判定定義（スパイクの答え）と停止規則

問いごとに答えを出す。描画の答えは次の表で、上の行から当てはめる。

| 行 | 条件 | 描画の答え | 次 |
|---|---|---|---|
| H | `R0` か `RA` が AC-4 を満たさない、fixture の keyword が D-2 と違う、主の round の「round 開始」の印より前の失敗（I2b）、AC-7 の食い違い、主の round の描画の後に `anythingCompiling` が真、S0 が成り立たない | 答えを出さない | B へ戻す（harness・fixture の欠け。I3。graphics device が `Null` の時は §5 のとおり Phase A へ返す） |
| F | AC-1 で `UP` と `UE` の Lit が重複 | 「この fixture の keyword の差では Lit の bytes が分かれなかった」 | 結論に書き、描画は未測と書く。Phase A の新しい revision で fixture の差を選び直すかを owner に返す（凍結条件の意味を変えるので担当は決めない） |
| X | 主の round のどれかで、「round 開始」の印の後に、L・R・B が AC-3 の正しい色でない・「他」がある、Error・Exception・Assert が 1 以上、確認点の記録の欠け、XML の test が `Passed` でない、process の異常の終了・`[Timeout]`・停滞・`Inconclusive`（既知の終了 stall を除く） | **壊れる**。答えは次の 3 つに分けて書く（外部計画レビュー P2）: (x1) 描画の不一致（色。どの round・確認点・領域で、どの色か）、(x2) 登録・load の失敗（Error・例外の message と印の位置）、(x3) 証拠の欠け（記録の欠け・`[Timeout]`・停滞・`Inconclusive`・他の test の失敗。原因を描画と断定しない）。両 material の shader の `EntityId` が同じかを添える | 結論。program に直す行の候補を書く（owner が立てる）。x3 だけの時は「否定の事象が起きたが原因は描画と確かめていない」と書く。直す行の候補は、x1・x2 の観測か原因の読みがある物と、x3 だけから推した物を分けて書く。harvest でも x1〜x3 の内訳を保ち、x3 だけの結果を「壊れる」と短縮しない（外部計画レビュー 2 巡目の 3） |
| O | 主の round の全ての確認点で L・R・B が正しい色、区間の Error・Exception・Assert 0、XML の test が全て `Passed`、process が自分で終わったか既知の stall | **壊れない**（この範囲で）。答えに必ず、各確認点の両 material の shader の `EntityId` が同じか（写しが 1 つに寄ったか）と、寄った側の写しがもう一方の material の要る variant を欠くかの variant の記録の読みを添える（欠かない時は「寄っても見えない組だった」と書く。A2 の CX-5） | 結論 |

- **bytes の答え（問い (b)）:** `PP` と `PE` ごとに、観測と原因の読みを分けて書く（外部計画レビュー P1-3）。
  - 対照の P（`R0`・`RA`）が「描けた時の色」でない → 答えを出さない（行 H と同じ）。
  - **観測:** probe の印が無い・process が probe の前に終わった → 「観測なし」。probe の material の記録の keyword の状態が D-4 と違う（`PP` で `_EMISSION` が無効、`PE` で有効）か、shader の `EntityId` が元の material の shader と違う → 「probe が設計どおりでない」。それ以外で P が「描けた時の色」→ 「期待した描画になった」、「描けなかった時の色」→ 「期待した描画にならなかった」、それ以外の色 → 「想定外の色」（色を書く）。
  - **原因の読み:** その単位の build の variant の記録が在り、callback の Lit の回数が 1 以上で、ForwardLit の pass の variant を 1 つ以上含み、そのどれも probe の keyword の状態を持たない時だけ、「記録の上では単位の写しに無い variant」と書ける。その上で、観測が「期待した描画にならなかった」なら **単位の写しの variant に依ると読める**（Editor の Play の描画は単位の bytes に限られる見込み）、「期待した描画になった」なら **単位の写しに無いと記録された variant で描けた**（Editor は単位の bytes だけに限られない見込み）。記録の条件を満たさない時は、観測だけを書いて **原因は不明** とする。どちらの読みにも D-4 の「variant の記録の限界」（bytes の棚卸しでない、使った pass を観測していない）を添える。
  - `PP` と `PE` の読みが違えば両方を書く。
- **正しい描画の比べ方（問い）:** 答えは「`RA`（分けない同じ root の 1 つの build）の描画を基準にし、色は material の設計から導いた分類で比べる」を既定とし、`RA` が AC-4 を満たした時に結論に書く。`RA` と `R0` の領域の値の差と、各確認点の 2 回の描画の差（揺れ）を観測として書く（分類の閾値はこの揺れより十分広いことを確かめる。揺れが 0.03 を超える領域があれば、その事実を結論に書く）。
- **後続への写し:** bytes の読みが「単位の写しに無いと記録された variant で描けた」なら、結論に「この fixture・variant・経路・環境の Editor の Play では、単位の写しに無い variant でも描けた。写しの差が描画に出るかは Player（S4-5）で測る」と書いて S4-5 の入力に送る。「単位の写しの variant に依ると読める」なら、行 X・O の答えをこの範囲の Editor の事実として書く。どちらも観測した範囲の外へ一般化せず、D-4 の variant の記録の限界を保って、最終の bytes に variant が欠けていると実証したとは書かない（外部計画レビュー P1-3、2 巡目の 3）。
- **どの写しが使われたか:** `EntityId` が同じかは観測で、どの単位の写しかは推定である（Unity は写しの帰属を返さない）。`RBoth` と `RBothRev` は登録の順と load の順を同時に変えるので、2 つの差の原因はどちらか一意に決めない（因果の分離は §2.8）。
- **実データの答え（問い (d)）:** AC-6 の表の衝突・重複の件数を、比べた総数と一緒に書き、別の内訳として種類ごと（built-in、shader、script、その他、不明）と単位ごとの root の注記（root・非 root・混在・不明）の件数を書く（D-0。単位ごとの分類を 1 つにまとめない）。Lit の衝突があれば、その単位の組と、合成の答えをその組に当てはめた読みを書く。E1 が失敗したら「数えられなかった」と理由を書く（描画の答えに影響しない）。
- **GO（スパイクの正常な終了）:** 描画の答えが行 F・X・O のどれかで、bytes の答えと実データの答えが出て（「分からない」「数えられなかった」は理由つきで答えに含む）、AC-7 の照合が通った。行 H、AC-7 の食い違いは B へ戻す（直した harness で、[取り直し](../../.agents/skills/osm-workflow/references/flow.md#取り直しと既知の失敗の受容)の範囲を判断担当が決めて取り直す）。
- **停止規則:** 上の GO で終わる。CONDITIONAL ACCEPT は置かない（「分からない」は答えの 1 つ）。行 F は owner に返して止まる。B へ戻すのは 2 回まで（3 回目は止まって owner に返す）。

### 2.8 ここでは答えない問いと所有する後続

- Player での描画と、Player が単位の bytes の variant だけを持つか: S4-5（答えを入力として送る）。
- 描画が壊れた時の直し方（shader を `common` の root に置く、variant の和、stripping の設定）: 行 X なら program に新しい行の候補を書き、owner が立てる。
- SampleGame の実データの描画の画素: 実データに Lit の衝突があれば、後続の行（直す行か S4-5）の入力に送る。
- 窓のある Editor・非同期の compile の途中の表示・Domain Reload 有効・別の graphics API・3 つ以上の写し・解除の途中: U11（所有なし）。
- 衝突する他の種類の file（D-1 の表の shader 以外の行）の影響: 表を結論に書き、影響の測りは後続の入力にする。
- `RBoth`・`RBothRev` の差が出た時の、登録の順と load の順の因果の分離: 差が出た時だけ後続の入力（直す行か S4-5）にする。
- material を root から引く要求と、material を複数の単位に複製した形での写しの寄り方（D-3 の範囲の外）: 行 X なら直す行の入力、行 O なら S4-5 の入力に送る（U11 に置かない。実データに複製の material がある）。

### 2.9 本文へ転記した実装制約

- Unity 側の新しい・編集する `.cs` は先頭に `#nullable enable`、`record` を使わない、Editor の code は Editor の asmdef（`OneStarMaker.Tests.Editor` は `includePlatforms: Editor`）。
- テストで `Task.Delay`・`Thread.Sleep` を使わない（描画の待ちは frame の `yield` か、非同期の compile を止めた同期の描画）。
- 破棄されうる `UnityEngine.Object` は `== null` で判定する。`GetInstanceID` は使わず `EntityId` を使う。
- asmdef の参照を足さない（shader は `AssetDatabase.LoadAssetAtPath<Shader>` か material から得る。URP の型を参照しない）。
- 機械向けの期待値・照合 script を git に入れない。fixture の asset は人が読める test の asset として commit し、harvest の後に消す。
- 検証用の checkout で走らせる。driver は基盤の上に case を書き、git・process・削除の code を持たない（Harness README）。harness は `Assets/` の下に asset を作らず、Scene を保存せず、出力・record・dump・PNG を環境変数で渡す run の外部 root に置く。
- 基盤は `run-tests.ps1` の process を止めない（`-KillOnTimeout` を渡さない）。期限は round の test の NUnit `[Timeout]` で付ける。

### 2.10 例外承認・決定記録・未決事項

- A3 後の例外承認: なし。
- 決定記録: なし。
- 未決事項: なし。

## 3. 責務マップ

| file | 責務 | 変更理由 | 所有者・寿命 | 依存 | テスト境界 | 行数（今 → 予想） |
|---|---|---|---|---|---|---|
| `unity/Assets/OneStarMaker/Tests/Editor/Spikes/ShaderUnits/Fixture/`（`MatPlain.mat`・`MatEmit.mat`・`ScenePlain.unity`・`SceneEmit.unity` と `.meta`。新規） | D-2 の fixture | スパイクの入力 | harvest の後に消す | URP の Lit、built-in の Quad | `R0` が対照 | 新規（YAML） |
| `.../Spikes/ShaderUnits/ShaderUnitBuilds.cs`（新規） | build の process（メモリ上の `BuildContentRoot` で `UP`・`UE`・`UA` を build、出力の manifest・layout・全 file の一覧の退避、variant の記録の有効化） | D-2・D-4 | 同上 | `UnityEditor`、`OneStarMaker.Runtime` の `BuildContentRoot`、`Unity.Loading` の `LoadableSceneId` | `[Explicit]` の test 1 つ、`[Timeout]` | 新規 約 200 |
| `.../Spikes/ShaderUnits/ShaderVariantRecorder.cs`（新規） | `IPreprocessShaders`。旗が立っている間だけ Lit の残った variant を記録する | D-4 | 同上 | `UnityEditor.Build`・`UnityEditor.Rendering` | 旗が無い時は何もしない（I1） | 新規 約 60 |
| `.../Spikes/ShaderUnits/ShaderUnitRounds.cs`（新規） | round の test（`RPE`・`REP`・`RBoth`・`RBothRev`・`PP`・`PE`・`RA`・`R0`）の列、印、log の記録 | D-3 | 同上 | 製品の `UnityContentDirectoryBackend`（登録・load・解除。internal は `InternalsVisibleTo` で見える）、`Unity.Loading` | `[Explicit]`、round ごとに 1 test、`[Timeout]` | 新規 約 250 |
| `.../Spikes/ShaderUnits/ShaderUnitCamera.cs`（新規） | 空の Scene と `RenderSettings`、camera と RenderTexture、2 回の描画と読み、領域の平均・dump・PNG・`anythingCompiling`・light の数 | D-5・D-6 | 同上 | `UnityEditor.ShaderUtil` | round の test から | 新規 約 150 |
| `.../Spikes/ShaderUnits/ShaderUnitRun.cs`（新規） | run の root の受け取り（環境変数）と record の行（JSON Lines）の書き出し | 記録の共通 | 同上 | なし | — | 新規 約 80 |
| `tools/s44b9-shader-units.ps1`（新規） | driver。case `E1`（実データの batch と退避）、`S`（build の process → `RPE` → `REP` → `RBoth` → `RBothRev` → `PP` → `PE` → `RA` → `R0` を `Invoke-ScenarioTests -WithGraphics` で順に）、`Cleanup`（`Reset-ScenarioFiles` で管理する file を戻す。A2 の AG-5） | §5 の検証経路 | harvest の後に消す | `Scenario.psm1` だけ | 基盤の offline test の構文木の走査 | 新規 約 220 |
| `tools/Harness/Scenario.psm1` | `Invoke-ScenarioTests` に `-WithGraphics` | D-7 | 残す | `ScenarioUnity.psm1` | 下の test | 既存 +約 6 |
| `tools/Harness/ScenarioUnity.psm1` | `Invoke-ScenarioTestRunner` の argv に `-WithGraphics`、今回の step の照合に `withGraphics` | D-7 | 残す | `run-tests.ps1` | 下の test | 既存 +約 10 |
| `tools/Harness/tests/ScenarioUnity.Tests.ps1`・`ScenarioDriver.Tests.ps1` | switch の有無と子の引数、step の照合の test | D-7 | 残す | — | — | 既存 +約 30 |
| `tools/Harness/README.md` | `-WithGraphics` の口 | D-7 | 残す（harvest で書く） | — | — | — |

- 行数の警報: 新規の file はどれも 500 行未満。round の列・描画・記録の 3 責務は、描画と読みを `ShaderUnitCamera.cs` に分けた（A2 の AG-6）。round の列と記録は寿命と消す時期が同じスパイクの code なので分けない。`Scenario.psm1`・`ScenarioUnity.psm1` は既存の大きな module だが、足すのは引数の受け渡しと照合の 1 項目だけで責務を足さない。
- 配置の理由: spike は S4-4b-0 と同じく `OneStarMaker.Tests.Editor` の `Spikes` の下（content の native の登録は OSM の責務で、SampleGame に依らない）。新しい asmdef は作らない（runtime の script の型が要らない）。`Spikes/`・`Spikes/ShaderUnits/`・`Fixture/` の folder の `.meta` も新規で、harvest の後に一緒に消す（A2 の AG-7）。

## 4. 実装計画

- 順序: (1) 基盤の `-WithGraphics` と offline test。(2) fixture の asset（一時の Editor script で作り、commit の前に script を消す。保存された `.mat` の keyword を確かめる）。(3) recorder・build・round の harness。(4) driver。(5) T0・T1。(6) 動作確認（driver の 1 run）と、その後の検証用の checkout の `git status` が clean であることの確かめ（Unity の import が fixture を書き換えていない）。
- Phase B から Phase A へ差し戻す条件: §3 の外の製品の code・設定を変えないと round が成り立たない（例: URP の設定を変える、asmdef の参照を足す）。`IPreprocessShaders` を旗で他の build から切り離せない。基盤の口を足す以外の基盤の変更が要る。
- 対象外を維持する方法: 製品の Runtime・Editor の code に触れない（差分の file の一覧を §3 と照合する）。Player の build をしない。

## 5. テストとレビュー計画

- 工程: flow.md の「スパイク・`research`」の行。発見 C・独立レビュー・証拠の監査は置かない。理由: 製品の code を変えず、答えは判断担当が生の記録から自分で導き（D-6）、harness の欠けは対照（I3）と AC-7 の照合で B へ戻る。残る基盤の変更は offline test と CI の T0 で見て、判断担当が差分を読む。
- 単体テスト: 基盤の offline test（D-7）。harness は `[Explicit]` の test で、通常の回帰では走らない。
- 差し戻し中の起点 `-Filter`: 該当なし（harness は driver が名指しで走らせる）。T1 は compile（driver の build の process の起動で兼ねる）と基盤の offline test（`pwsh -NoProfile -File tools/Harness/tests/ScenarioDriver.Tests.ps1`。CI の offline-checks と同じ入口）。
- 判定必須テスト: 全 EditMode 回帰 1 回（`pwsh tools/run-tests.ps1`、空 filter。recorder が他の build を変えないことの確かめを兼ねる。I1）。合格は XML の failed 0 と root result `Passed`（`-nographics` の VFX の `Inconclusive` で step が `failed` になる件、content build の staging の `Directory.Move` の access denied（`<failure><message>` に `Directory.Move`・`Access to the path`・`is denied`）、XML の後の終了の stall は既知の受容）。driver の 1 run。
- 全 EditMode 回帰の適用除外: なし。
- 操作・実行時・目視条件の検証経路（driver `tools/s44b9-shader-units.ps1`。実行担当がそのまま実行する）:
  - **共通の初期状態:** 判定の対象の head の検証用の checkout X を 1 つ（基盤が用意。Active Build Target は StandaloneWindows64 の Player）。run の外部 root（`Get-ScenarioDirectory`）に build の出力と round の記録を置く。他の `Unity.exe` が動いていないことを確かめる。Unity の実行は直列。
  - **E1（実データ。graphics なし）:** S4-4b-5 の driver の E1 と同じ batch（`Invoke-ScenarioBatch`、`-executeMethod SampleGame.DependOnAll.Editor.Build.SampleGameUnitReleaseBatch.Run -osmPurpose spring-full`、上限 120 分、`-KillOnTimeout`）。取得元の root は run の外部 root の下（`UserSettings/OSMContentOrigin.json` を基盤の管理する file で書く）。退避: 終了コード、`last-unit-result.json`、head・索引・各単位の `transport.json`、各単位の directory の Unity の manifest（`SerializedFiles` を持つ `.json`）と `BuildManifestHash.txt`、batch の区間に作られた `Library/BuildHistory/` の各 build の `ContentLayout.json`（区間の前後の一覧の差で選ぶ）。
  - **S（合成）:** 1 つの case の body で、`Invoke-ScenarioTests -WithGraphics -Filter <完全名を escape して `^…$` で囲んだ正規表現> -Environment @{ OSM_S44B9_RUN = <run の root> }` を、D-3 の順（build の process → `RPE` → `REP` → `RBoth` → `RBothRev` → `PP` → `PE` → `RA` → `R0`。9 process）に 1 つずつ呼ぶ（各呼び出しは XML の `total` が 1 であることを `-ExpectedTotal 1` で確かめる。`-Filter` は部分一致で、前方一致する別の test も走るため（Harness README）。前の process が失敗しても次を呼ぶ。build の process が失敗した時だけ、round を呼ばずに記録する）。基盤は `run-tests.ps1` の process を止めないので、期限は round の test の `[Timeout]`（30 分）と build の test の `[Timeout]`（60 分）で付け、XML の Timeout の failure として読む。XML の無い停滞は、実行担当が Harness README の停止規則（CIM で止め、note を残す）で止め、記録の印で §2.7 に当てる。退避: 各出力 directory の全 file の一覧（名前・size・SHA-256）と manifest と `BuildManifestHash.txt`、build ごとの `ContentLayout.json`、variant の記録の file、round ごとの record（印を含む）・dump・PNG・step・XML・Editor.log の区間・`Library/ShaderCache` の一覧、case の後の検証用の checkout の `git status`。
  - **Cleanup:** 最後の case で `Reset-ScenarioFiles` を呼び、E1 が書いた管理する file を戻す（S4-4b-5 の driver と同じ）。
  - **Error の数え方:** round の test が `Application.logMessageReceivedThreaded` で、test の開始から終わりまでの全ての log を印と一緒に時刻つきで記録する。判断担当は主の round の「round 開始」から「round 終了」までの `Error`・`Exception`・`Assert` を描画の答えに、`PP`・`PE` の物を bytes の答えに使う（I2・I2b）。test framework が log の Error で test を落とさないよう、round の test は log を失敗にしない（`LogAssert.ignoreFailingMessages`）。
  - **担当:** 動作確認は Phase B の session が出口で 1 回行ってよい（観測は判定の入力にしない）。判定の run は実行担当が 1 回取る。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点:
  - 基盤から `-WithGraphics` の run: 未確認（D-7 で口を足す）。初回確認は動作確認（担当: Phase B の session）。不成立時: `-WithGraphics` の batch の Unity が graphics device を作れない（`SystemInfo.graphicsDeviceType` が `Null`）なら、round の test は「round 開始」の前に `Inconclusive` を返して記録し（I2b）、B は止まって Phase A へ返す（窓のある Editor へ移すかは設計判断）。
  - URP の camera の `Camera.Render()` と RenderTexture の読み: 未確認（VFX の PlayTests は VFX の描画を読んだ）。初回確認は動作確認の `R0`。不成立時: URP の描画要求（`RenderPipeline.SubmitRenderRequest`）に替える（B 適応。§6 に記録）。
  - content の build で `IPreprocessShaders` が呼ばれるか: 未確認。初回確認は動作確認。呼ばれなくても止めない（bytes の答えの規則が「分からない」を持つ）。
  - E1: 既知（S4-4b-5・S4-4b-8 の driver）。単位の directory の Unity の manifest の file 名と、layout の `BuildManifestHash` との対は未確認。初回確認は動作確認の E1（不成立時は対の規則を D-0 の「分からない」で読む）。
- 人間の判断が必要な条件: なし（色は分類の規則、PNG は照合の補助）。
- 高コスト証拠: E1（実 build）と S（9 process: build 1、round 8）。取得の手順は上。期待の導出は §2.5 の規則と D-2 の material の設計からで、製品の method で算出しない。
- 判定 C の照合 script の方式: 判断担当の offline 実行（凍結版の §2.5 の規則から、記録・manifest・layout を読んで答えを出す script を書く）。照合の試行は対象外（合成の期待は色の規則で、機械の期待値 file を凍結しない）。
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、`#nullable enable` と `record` の grep、差分の file の一覧と §3 の照合、`*.asmdef` の差分が無いこと。
- A0/A1 主担当・モデル・ベンダー: Anthropic Claude（進行役の session）。
- 独立レビュー・証拠の監査の担当: 省略（`risk: normal` のスパイク）。
- 独立性の推奨（別系列）を満たせない場合の記録: A2 は同じ系列の別 session（§5.1 に記録する）。実行担当・判断担当も同じ系列の別 session の見込みで、共通の盲点がありうる。

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビュー（2026-12-08。3 件とも Anthropic Claude Opus の別 session（subagent）。起草と同じ系列で、共通の盲点がありうる。互いの指摘を渡していない）:
  - **目的レビュー:** 入力は §1 の目的と利用者の原文だけ（sha256 `ac6334551072eb054585a86ca6cbfab110da6c4ac09f29d7d580cf1698783633`）。問いは固定の 2 つ。tool は使っていない。
  - **アーキテクチャゲート:** 入力は固定 base `7925ed8c` の clean な detached checkout と、A1 の本書の固定 copy（sha256 `f64429e33e3788f36d33194fa06bae9b038e71e6aea86f2ec2ab1183d636c99a`）。阻害 1・非阻害 6。
  - **反例と答え分け:** 入力は同じ base と copy。計画の対象は実装済みと仮定する枠を prompt に書いた。観点に「否定の結果が未判定・肯定へ落ちる道」を入れた。阻害 5・非阻害 6。
- A3 統合担当・モデル: 進行役（Anthropic Claude Opus、A1 と同じ session）。
- A3 の採否（全件の要旨。理由は反映の列）:

  | 指摘 | 内容 | 採否 | 反映 |
  |---|---|---|---|
  | 目的-1 | 比べる基準と比べ方を事実として決める | 採用（初稿のまま） | D-3 の `RA`、AC-2・AC-3、§2.7 の「正しい描画の比べ方」 |
  | 目的-2 | 基準の揺れを測ってから閾値を決める | 一部採用 | 確認点ごとに 2 回描いて差を記録し、閾値より十分小さいことを確かめる（D-5、§2.7）。閾値を揺れから決め直す手順は置かない（色の設計で正しい色と間違った色が遠いため） |
  | 目的-3 | bytes に依るかを反事実の対照で確かめる | 採用（初稿のまま、形は probe） | D-4。bytes をわざと壊す形は採らない（content の file の改変は Unity の読みの検査に当たり、描画の問いから外れる） |
  | 目的-4 | どの写しが使われるかを識別し、順を 2 通り以上 | 採用 | `RPE`・`REP`、`RBoth`・`RBothRev`、`EntityId` の記録と行 O の添え書き |
  | 目的-5 | 壊れた時の現れ方を種類で記録 | 採用（初稿のまま） | 行 X の答えの中身 |
  | 目的-6 | 否定の結果を答えへ写す規則を先に決め、Editor が bytes に依らない時は Player へ持ち越すと書く | 採用 | §2.7 の「後続への写し」 |
  | 目的-7 | 実データの数を範囲・定義・総数つきで | 採用 | D-0（`ID`・`ContentHash` の定義）、D-1（総数） |
  | 目的-8・9 | 再現できる入力の記録、id の定義 | 採用 | §2.4 の成果の範囲、D-0 |
  | 目的（作らない物） | 解く機構・Player・選ぶ入力・guard・画像比較の層・網羅・原因分析・性能・目視の合否・恒久の test | 採用（初稿のどれも作らない） | §1 の対象外。harness は harvest で消す |
  | AG-1・CX-3（阻害） | 基盤は `run-tests.ps1` の process を止めず、`-KillOnTimeout` で throw する | 採用 | 期限は NUnit の `[Timeout]`、XML の無い停滞は README の停止規則と印で読む（§2.5・§2.7・§5・§2.9） |
  | AG-2 | `-WithGraphics` は `ScenarioUnity.psm1` も変え、step の照合に足す | 採用 | D-7、§3 |
  | AG-3 | root はメモリ上の `BuildContentRoot` と `LoadableSceneId`、依存の書き違い | 採用 | D-2、§3 |
  | AG-4 | recorder の切り離しは全回帰では示せない。構造で保証する | 採用 | D-4 の recorder の制約、成果の範囲 |
  | AG-5 | 管理する file を戻す case が無い、checkout の汚れ | 採用 | driver の `Cleanup`、§2.9、§4 の `git status` |
  | AG-6 | round の file の 3 責務 | 採用 | 描画と読みを `ShaderUnitCamera.cs` に分けた（§3） |
  | AG-7 | `Spikes` の `.meta` | 採用 | §3 |
  | CX-1（阻害） | 背景色は URP が sRGB として線形へ直し、黒に分類される。描かれない quad が黒＝正しいになる | 採用 | D-5 の背景を sRGB 0.5（線形 約 0.214）、AC-2 の範囲を重ならないように |
  | CX-2（阻害） | probe の異常が行 X に混ざる、P の色を正しい色と呼ぶ | 採用 | D-4 の probe の区間と破棄、AC-3 の呼び方、行 X・O は probe の区間を除く |
  | CX-4（阻害） | round の前の失敗まで壊れるになる、記録の欠けがどの行にも当たらない | 採用 | D-3 の印、I2b、行 H・X の書き分け、P の欠けは「分からない」 |
  | CX-5（阻害） | fixture は Scene の直接参照の経路だけ。行 O が一般化される | 採用 | 成果の範囲、`RBoth`・`RBothRev`（root でない依存の寄り方）、行 O の添え書き、§2.8 に material の root の要求と複製の形を送る |
  | CX-6 | URP が `m_LightmapFlags` から `_EMISSION` を書き直す | 採用 | D-2 の flags と AssetVersion、AC-4 の runtime の keyword、§4 の `git status` |
  | CX-7 | bytes の答えの規則の穴、build cache で callback が呼ばれない | 採用 | §2.7 の bytes の答えの規則、callback の回数、`CleanBuildCache` |
  | CX-8 | 他の thread の log が抜ける | 採用 | `logMessageReceivedThreaded`、AC-7 の Editor.log の照合 |
  | CX-9 | 対照が Library の shader cache に variant を残す | 採用 | round の順を主 → 対照、cache の一覧と成果の範囲。cache が答えを変えても「限られない」の意味（Editor が単位の写しに無い variant で描いた）は保たれる |
  | CX-10 | 載せていない領域・load の順・PNG の色空間・描画の後の compile・light | 採用 | §2.4 の領域、`RBoth` の順、dump を判定の正にし PNG は見るだけ、`anythingCompiling` の前後、light の数 |
  | CX-11 | 1 file に多くの asset、built-in、hash の無い項目、対の比べ方 | 採用 | D-0 の規則 |

- 影響する A2 観点の再レビューの要否: 要らない。阻害の修正はどれも指摘した観点の案どおりで（期限の置き場、背景の値、probe の区間、印、経路の範囲）、目的・利用者・責務の配置・依存（asmdef を足さない）を変えていない。round を 1 つ（`RBothRev`）と描画の file を 1 つ（`ShaderUnitCamera.cs`）足したのも指摘の範囲。目的・利用者の欄は変えていない（目的レビューのやり直しは不要）。外部計画レビュー（Draft PR）で全体を読む。
- 外部計画レビュー 1 巡目（2026-12-08、PR #253 のコメント。対象 `d60810a5`、base `7925ed8c`。Unity は実行していない静的レビュー）: 判定は「凍結前に P1 を修正。スパイクの目的・分割・risk normal は支持。製品の実装は要らない」。A3 の採否（全件採用。主担当が決めた）:

  | 指摘 | 内容 | 反映 |
  |---|---|---|
  | P1-1 | §5 の driver の round の列が D-3 と違い（`RBothRev` が無く対照が先）、process 数も合わない | §5 の列を D-3 の順に揃え、process 数（9）を D-3・§5・高コスト証拠で一致させた |
  | P1-2 | 主の round の中の probe が、後の描画の欠けを隠しうる | probe を主の round から外し、単一の単位の round `PP`・`PE` に移した（主の round の後、対照の前）。成立条件 S0（主の round は probe なし）。cache が温まっている可能性を成果の範囲に書き、cold は求めない |
  | P1-3 | variant の観測と原因の断定を分ける。記録の限界、一般化の言い過ぎ | §2.7 の bytes の答えを観測と原因の読みに分け、probe の material の keyword・shader の identity・`passCount` を記録し、記録の限界を D-4 に書き、後続への写しを観測した範囲に限った |
  | P2 | root の二分、行 X の原因の誤帰属、XML の失敗で行 O になる道、`RBoth`・`RBothRev` の因果 | D-0 の root・非 root・混在・不明と分類の「不明」、行 X を x1〜x3 に分けた、行 O に XML の全件 `Passed`、写しの帰属は推定と書き因果の分離を §2.8 へ |

- 外部計画レビュー 1 巡目の反映の再レビューの要否: A2 の観点の再レビューは要らない（検証計画の局所の修正で、目的・利用者・責務の配置・依存を変えていない。round を 2 つ（`PP`・`PE`）足し、主の round から probe を除いた）。外部計画レビューの 2 巡目は修正差分を読む。
- 外部計画レビュー 2 巡目（2026-12-08、PR #253 のコメント。対象 `ac992f48`。Unity は実行していない静的レビュー）: 判定は「新規の阻害なし。前回の P1 は実質解消。凍結時に小さな整合を合わせて Phase B へ。再レビューと scope の追加は要らない」。凍結時に合わせた 3 点（全件採用。主担当が決めた）:

  | 指摘 | 内容 | 反映 |
  |---|---|---|
  | 2-1 | D-1 と §2.7 の実データの答えが root の二分のまま | D-1 の表と非 root の依存の読みを D-0 の単位ごとの注記に揃え、§2.7 の実データの答えを衝突・重複の数と別の内訳（種類、単位ごとの注記）にした |
  | 2-2 | S0 の不成立の扱い、AC-7 で D-3 の round の一覧と順を確かめる | AC-5 と行 H に S0 の不成立を harness の欠けと書き、AC-7 に process の一覧と順の確かめを足した |
  | 2-3 | x3 だけを「壊れる」と短縮しない、直す行の候補の区別、bytes の写しの限界 | 行 X の次の欄と §2.7 の後続への写しに書いた |

- 2 巡目の反映の再レビューの要否: 要らない（指摘の文の整合だけで、round・AC の意味・目的を変えていない。レビューも再レビューを要らないとした）。
- 照合の試行: 対象外（A3 凍結 script・合成の期待値 file を凍結しない。判断担当が凍結版の規則から書く）。

## 6. Phase B 実装結果

- 担当: Phase B の session（Anthropic Claude Opus。進行役が CLI で起こした別 session）。implementation head `8daf785c`（base `7925ed8c` から実装 commit 1 つ）。
- 差分の file: §3 の行のとおり（基盤の `Scenario.psm1`・`ScenarioUnity.psm1`・offline test 2 つ・README、driver `tools/s44b9-shader-units.ps1`、`unity/Assets/OneStarMaker/Tests/Editor/Spikes/`（folder の `.meta`、fixture 4 つと `.meta`、`.cs` 5 つと `.meta`））。製品の Runtime・Editor の code、SampleGame の asset、`*.asmdef` の差分は無い。
- 実装:
  - **基盤（D-7）:** `Invoke-ScenarioTests -WithGraphics` を `Invoke-ScenarioTestRunner` を通して `run-tests.ps1 -WithGraphics` へ渡し、`test-run` の行に `withGraphics` を残す。今回の step の照合に「step の `withGraphics` が switch と同じ」を足した。`run-tests.ps1` の `preflight` の step（path 予算で Unity を起動しない）はこの欄を持たないので、その時だけ欄を照合しない（`run-tests.ps1` は §3 の外で変えない）。test の step に欄が無い・値が違う時は今回の step と読まず、既存の規則どおり隔離する。README の判定の文と body の関数の説明を合わせた。
  - **fixture（D-2）:** 一時の eval（commit しない）で作った。`.mat` は `m_ValidKeywords` が `MatPlain` は空・`MatEmit` は `_EMISSION`、`m_LightmapFlags` は 4・2、URP の AssetVersion（version 10）つき。Scene は quad（collider を外し、影・light probe・反射 probe を切った）1 つと、ambient Flat 黒・skybox なし・反射 0・fog なし。quad は 0.8 倍で、`ScenePlain` は (-0.5,0.5,0)、`SceneEmit` は (0.5,0.5,0)。
  - **build の process（`ShaderUnitBuilds.Build`）:** UP・UE・UA を `CleanBuildCache`・`Uncompressed`・define なしで別々に build し、build ごとに variant の記録（`variants/<unit>.jsonl`）、callback の回数、`BuildManifestHash` で対にした `layouts/<unit>/ContentLayout.json`、出力の全 file の一覧（相対 path・size・SHA-256）を record に書く。
  - **round（`ShaderUnitRounds.<round>`）:** 8 つの test。登録・load・解除は製品の `UnityContentDirectoryBackend`（R0 は `EditorSceneManager.LoadSceneAsyncInPlayMode`）。描画と読みは `ShaderUnitCamera`（D-5 の条件）。
  - **driver:** case `E1`・`S`・`Cleanup`。S は 9 process を D-3 の順に、完全名を escape した `^…$` と `-ExpectedTotal 1` で呼び、最後に外部 root の `shader/` の全 file を証拠 `evidence/S/<試行>/s-<相対 path>` へ写す（対応表は `s.json` の `saved`）。offline test の構文木の走査の一覧に足し、dry-run の順（`E1,S,Cleanup` と S の 9 process）の test を足した。
- **B 適応（設計を変えない実装の詳細。理由つき）:**
  1. **root の一時 asset。** `BuildContentDirectoryParameters` の root は `rootAssetPaths`（asset の path）だけを受ける（6000.6.9f1 の `UnityEditor.xml`）。D-2 の「メモリ上の `BuildContentRoot`（S4-4b-0 と同じ）」は、S4-4b-0 と製品の adapter と同じく、build の間だけ `Assets/OsmSpikeShaderRoots/Root_<unit>.asset` に置いて finally で消す形にした。始める時に folder があれば消さずに止め、前後の `git status` が違えば test を失敗にする（I1）。§2.9 の「`Assets/` の下に asset を作らない」はこの build の process の一時 root だけを例外とし、round は何も作らない。
  2. **Game の起動を静める。** Play に入ると製品の bootstrap が必ず起動する。S4-4b-0・VFX の PlayTests と同じく、process の環境変数で content の mode を `addressables`、DebugSocket を無効にし（接頭辞は Framework の型から見つける）、round 開始の印の前に bootstrap の Scene lifecycle の接続を待つ（上限 3000 frame）。起動の log を round の区間に混ぜないため。
  3. **camera の補足。** `allowHDR`・`allowMSAA` を切った（RenderTexture は ARGBHalf、色は線形のまま読む）。
- **領域（§2.4。RenderTexture の画素の半開区間 [x0,x1)×[y0,y1)、y は下から）:** L = [6,26)×[38,58)、R = [38,58)×[38,58)、P = [22,42)×[6,26)、B = [0,10)×[0,10)。1 単位が 32 画素で、0.8 倍の quad の内側 20×20 画素。probe の quad は (0,-0.5,0)。
- **record の書式:** run の外部 root の `shader/` の下（driver が環境変数 `OSM_S44B9_RUN` で渡す）。
  - `records/<process>.jsonl`（`build`、各 round 名）: 1 行 1 JSON。全行に `process`・`seq`（file の順）・`type`・`at`（UTC）・`head`・`unity`。先頭の `scope` に成果の範囲・`graphicsDeviceType`・色空間・target・Enter Play Mode。印は `type=mark` の `mark`（`enter-play`・`round-start`・`checkpoint-start`/`checkpoint-end`（`checkpoint`）・`probe-start`/`probe-end`・`round-end`・`exit-play`）。log は `type=log`（`logType`・`message`・`stackTrace`・`mainThread`。`logMessageReceivedThreaded` を受けた時に書く）。round の主な行: `round-header`（列、`shaderCacheBefore`）、`bootstrap`、`play-state`、`camera`、`op-begin`/`op-end`（register・load・load-editor）、`checkpoint`（`capture`: `anythingCompilingBefore`/`After`・`enabledLights`・`enabledCameras`・`renders[]` の `regions` の L・R・P・B の線形の RGBA の平均と dump・PNG の名前、`materials[]`: 名前・`materialEntityId`・`shader`・`shaderEntityId`・`shaderInAssetDatabase`・`shaderKeywords`・`emissionEnabled`・`passCount`、`sameShaderEntityId`）、`probe`（`probeMaterial` に `sourceShaderEntityId`・`sameShaderAsSource`・`requestedEmission`）、`round-error`（印の後の例外と位置）、`round-cleanup`、`process-end`（`shaderCacheAfter`、`git status`）。build の行: `build-start`/`build-end`（`litCallbacks`・`otherCallbacks`・`recordErrors`）、`layout`、`inventory`。
  - `dumps/<round>-<C1|C2|P>-r<1|2>.json`: `pixels[y][x]` が線形の [r,g,b,a]（`origin` bottom-left）。同名の `.png` は sRGB 8 bit（見るだけ）。
  - `variants/<unit>.jsonl`: Lit の variant 1 つが 1 行（`call`・`pass`・`passType`・`snippet`・`platform`・`keywords`）。
  - `out/<unit>/`（build の出力）、`layouts/<unit>/ContentLayout.json`。
- **T0・T1:** `pwsh tools/contract-audit.ps1` exit 0、`pwsh tools/docs-audit.ps1` exit 0（警告 3 件は既存の program の節）、`ScenarioUnity.Tests.ps1` 30 件 failed 0（D-7 の test を含む）、`ScenarioDriver.Tests.ps1` 20 件 failed 0（driver の走査と dry-run を含む）、`#nullable enable` は新しい `.cs` 5 つの先頭、`record` の型なし。compile は main checkout の Editor（6000.6.9f1）で `error CS` なし、動作確認の build の process の起動でも compile error なし。
- **fixture の保存の確かめ（§4 (2)・(6)）:** main checkout で Editor を閉じた後の `git status` に fixture の差分なし。検証用の checkout では Unity を 10 回起動し（E1 の batch と S の 9 process）、各 case の後の `git status --porcelain` が空（基盤の `after.status`）。
- 全 EditMode 回帰: 未実行（実行担当の (a)）。

### 動作確認

- 対象 head `8daf785c`。実行担当: Phase B の session（観測は判定の入力にしない）。コマンド: `pwsh -NoProfile -File tools/s44b9-shader-units.ps1 -RunId opcheck1 -Head 8daf785c`（main checkout から。検証用の checkout `osm-v\s44b9-X` は基盤が作った）。driver の exit 0、case は E1・S・Cleanup の全てが `base=ok`。
- **E1:** batch は publish を終えた（`last-unit-result.json` は `state=Released`、4 単位）。log の終わり（約 10 分の時点）の後、process が thread 1 つで CPU を使い続けた（既知の終了 stall）。Harness README の停止規則で、command line・作成時刻・`batch-start` の PID を確かめて CIM の `Terminate` で止め、note（時刻・PID・確かめた値）を run root の `stall-note-E1.json` に置いた。基盤の記録は `forced=false`・終了コード 0 と書く（README の既知の事実）。4 単位とも content の直下に Unity の manifest（`SerializedFiles` を持つ `.json`）1 つと `BuildManifestHash.txt` があり、区間に作られた BuildHistory の 4 つの layout と `BuildManifestHash` で 1 対 1 に対になった（§5 の未確認の経路の初回確認）。
- **S:** 9 process とも step `passed`・`total` 1・`stepIsCurrent`・終了の確認あり、`withGraphics=true`。各 round 約 45 秒。全 process の `graphicsDeviceType` は `Direct3D11`（`Null` ではない）。`Camera.Render()` と RenderTexture の読みは成り立った（`SubmitRenderRequest` への切替は不要）。
  - build: UP・UE・UA とも `Succeeded`、Lit の callback は各 32 回・他 8 回・記録の失敗 0（content の build で `IPreprocessShaders` は呼ばれた）。Lit の serialized file の `ID` は 3 つとも `60e222f25a95302c94c80eef3f2e71ce.cfid`、`ContentHash` は UP が `d1e5d7ea…`、UE と UA が `8f7b3fb3…`。
  - round: 全 round で印が列のとおり揃い、主の round に probe の印なし、`round-start`〜`round-end` の Error・Exception・Assert 0（process 全体でも 0）、有効な Light 0、描画の後の `anythingCompiling` 偽、解除の後の登録 0。領域の線形の平均（2 回の描画で同じ値）: 載せた `ScenePlain` の L は (0,0,0)、載せた `SceneEmit` の R は (1,0,0)、載せていない領域と B は約 (0.214,0.214,0.214)。probe の P は R0・RA が (0,0,1)、PP が (0,0,0)、PE が (0,0,0)。R0 の両 material の shader は `AssetDatabase.Contains` 真で同じ `EntityId`（pass 9）、RA は偽で同じ `EntityId`（pass 5）。主の round の両 material の shader の `EntityId` は C2・C1 とも違った。
- **期待との差:** なし（検証経路の手順はそのまま実行でき、§5 の未確認の経路 4 つは成り立ち、record・dump・証拠の退避は §2.5 の照合に要る物が揃った。描画の答えは判断担当が出す）。未実施: なし。
- Unity の実行（この session）: main checkout の Editor 1 回（fixture の作成と compile の確認、約 25 分）、動作確認の Unity 10 process（E1 約 32 分（stall の約 22 分を含む）、S 約 8 分）。

## 7. Phase C

- 工程: flow.md の「スパイク・`research`」の行（実行担当 → 判断担当）。発見 C・独立レビュー・証拠の監査は置かない（§5）。
- 独立性: 実行担当・判断担当は、進行役が CLI で起こした Anthropic Claude Opus の別 session（B とも互いにも別）。独立性制約あり（同じ系列の別 session。共通の盲点がありうる）。判断担当に実行担当の会話を渡していない。
- 対象: implementation head `8daf785c`、引き継いだ commit `5701d713`。取り直し: なし（判断担当の判断）。B へ戻した回数: 0。

### 実行担当（2026-12-09）

- 開始の照合: HEAD・PR の状態ブロック・渡された SHA が `5701d713` で一致、作業 tree は clean、implementation head は HEAD の祖先で差分は HANDOFF だけ。開始前の `Unity.exe` は 0（CIM）。task `content-unit-shader-render` を `workflow-task start` で開始した（version 1）。
- **(a) 全 EditMode 回帰（空 filter、main checkout の `5701d713`。implementation head との差は HANDOFF だけ）:** XML の root result `Passed`、total 3616、passed 3531、failed 0、inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx.*` の PlayTests、`-nographics` の既知の受容）、skipped 60（全て `[Explicit]`。spike の 9 件を含む）、compile error 0。step は `failed`・exit 1（Inconclusive と Unity の終了コード 2 による。既知の受容）。止めずに終わった（`forcedStop=false`）。XML の区間で約 37 分。
- **(b) driver の 1 run（RunId `exec1`、`-Head 8daf785c`）:** driver の exit 0、E1・S・Cleanup は全て `base=ok`、各 case の後の `git status` は変わらない。
  - E1: `Released`、4 単位、layout 4 つを退避。約 2 分、止めずに終わった。
  - S: 9 process が D-3 の順に走り、全て `passed`・`total` 1・`stepIsCurrent`・`terminationConfirmed`・`withGraphics=true`。build の process は XML（Passed 1/1）の完成の約 17 分後も Unity が残り（thread 1 つで CPU 時間が増え続けた。既知の終了 stall）、Harness README の停止規則で所有を確かめて CIM で止め、note を run root に置いた。round の 8 process は停止が要らなかった。
  - Cleanup: 管理する file 3 つを戻した。
- 証拠: 回帰の出力一式と run root 全体、実行の要約、base..implementation head の diff・stat・name-status、全 file の bytes・SHA-256 の一覧を `evidence stage` で固定（190 file、locality local）。別 process の fetch が passed。
- 終わった時の状態: `Unity.exe` 0、main checkout `5701d713` clean、検証用の checkout `8daf785c` clean。Unity の実行は回帰 1 回と driver の 10 process（E1 1、S 9）。

### 判断担当（2026-12-09）

- 下は判断担当の最終メッセージの写し（見出しの段と、ローカルの path の書き方だけを変えた）。照合 script の本体は git に入れていない（judge-1 の bundle にある）。

**結論: スパイクは GO で正常に終わりました。** 描画の答えは行 O「壊れない」で、bytes の答え、実データの答え、AC-7 の照合もそろいました。B へ戻す指摘はありません。HANDOFF の編集、commit、push は票のとおり行っていません。§7 への記録は進行役の担当です。

#### 開始の照合
- HEAD は渡された `5701d713` と一致し、作業 tree は clean、branch は `claude/content-unit-shader-render` でした。
- implementation head `8daf785c` は HEAD の祖先で、HEAD との差分は HANDOFF だけです。
- PR #253 の状態ブロックの「引き継ぐ commit」と base / head も一致しました。
- bundle（取得案内 `content-unit-shader-render-exec-1.txt`）は、この別 session で fetch が passed になり、190 file を読めました。

#### 照合の方法
凍結版 §2.5 の規則から照合 script を書き、Python で offline 実行しました。Unity は実行していません。

#### 受け入れ条件
- **AC-1（S1）: 成立。**
  - 3 単位の Lit の `ID` は全て `60e222f2…cfid` でした。
  - `ContentHash` は UP が `d1e5d7ea…`、UE と UA が `8f7b3fb3…` です。UP と UE の間で衝突が起きています。
  - 単位ごとに manifest と layout が 1 対 1 で対になりました。
  - `.mat` の `m_ValidKeywords` は MatPlain が空、MatEmit が `_EMISSION` で、D-2 のとおりです。
- **AC-4（S2）: R0・RA とも成立。**
  - 全画素の dump から求めた色は L が黒、R が赤、B が背景で、P は青でした。
  - Error は 0 件、`anythingCompiling` は偽、有効な Light は 0、runtime の keyword は D-2 のとおりでした。
  - R0 の shader は AssetDatabase の Lit（pass 9）です。RA の shader は同じ `EntityId` で、AssetDatabase には無い写し（pass 5）でした。
- **S0: 成立。** 主の round 4 つ（RPE・REP・RBoth・RBothRev）に probe の印はありません。
- **AC-5: 主の 4 round の全確認点が正しい色でした。**
  - 載せていない領域は背景、Error・Exception・Assert は 0 件、XML の test は `Passed` で、process は自分で終わりました。
  - 2 回の描画の差（揺れ）は 0.0 でした。
- **AC-7: 食い違いなし。**
  - harness が記録した領域の平均と、dump から求めた平均の差は 0.01 以内でした。
  - step と XML の結果は 9 process 全てで `passed`・`Passed`・total 1・`withGraphics=true` です。
  - driver が呼んだ process の順は Build→RPE→REP→RBoth→RBothRev→PP→PE→RA→R0 で、D-3 と一致しました。
  - Editor.log の Play 区間で「Error」「Exception」に当たる行は 13 行ありました。どれも通常の Log の stack trace の行で、引数の型名 `System.Exception` に当たったものです。区間の log の先頭行は全て通常の Log・Warning なので、record の Error 0 件と一致します。
- **AC-6: 表を作れたので成立**（下の実データの答え）。

#### 描画の答え: 行 O「壊れない」（この範囲で）
- 主の round の全確認点で、2 つの material の shader の `EntityId` は**違いました**（RPE の C2、REP の C2、RBoth、RBothRev）。同じ id の Lit の写しは 1 つの実体に寄らず、各 Scene はそれぞれ自分の単位から載った写しで描かれました。どの単位の写しかは推定です。
- variant の記録では、寄った時に色が変わって見える組でした。UP の写しは ForwardLit に `_EMISSION` の variant を 1 つも持たず（40 個中 0 個。うち fragment が 32 個）、UE の写しは `_EMISSION` の有無の両方を持ちます。描画が壊れなかったのは寄らなかったからで、寄った場合を見えなかったからではありません。
- 測ったのは、各 material が 1 つの単位にだけあり Scene の直接参照から載る経路です。

#### bytes の答え
- **PP（単位 UP、probe は `_EMISSION` を有効にした）**
  - 観測は「期待した描画にならなかった」です。P は黒で、2 回とも (0,0,0) でした。
  - 原因の読み: UP の記録は Lit の callback が 32 回あり、ForwardLit の variant 40 個のどれも `_EMISSION` を持ちません。記録の条件を満たすので、**Editor の Play の描画は単位の写しの variant に依ると読めます**。
  - 同じ仕組みの probe が R0・RA では青になったので、keyword の切り替えは効いています。
- **PE（単位 UE、probe は `_EMISSION` を無効にした）**
  - 観測は「期待した描画になった」です。P は黒でした。
  - 原因の読み: UE の記録には `_EMISSION` の無い ForwardLit の variant がある（fragment 64 個中 32 個）ので、凍結した規則の条件に当たらず、**原因は不明**です。記録は、要る variant が UE の写しにあることと矛盾しません。
- どちらの読みにも D-4 の限界が付きます。記録は build の途中の variant の一覧で、bytes の棚卸しではなく、描画が実際に使った pass も見ていません。
- 後続へは「単位の写しの variant に依ると読める」側で写します。行 O はこの範囲の Editor での事実です。最終の bytes に variant が欠けていると実証したとは書きません。

#### 正しい描画の比べ方
RA（分けない同じ root の 1 つの build）の描画を基準にし、色は material の設計から導いた分類で比べます。RA と R0 の領域の値の差は 0.0、揺れの最大も 0.0 で、分類の閾値に比べて十分小さい値でした。

#### 実データの答え（`spring-full` の 4 単位）
単位ごとの項目数（built-in を除く）は common 40、InGameScene 12、OutGameScene 14、Season_Spring 158 です。2 つ以上の単位にある `ID` は 6 つで、うち衝突が 3、重複が 3 でした。

| `ID` | 状態 | 種類 | 単位と root の注記 | 中身 |
|---|---|---|---|---|
| `0000…f000…` | 衝突 | built-in | 4 単位とも非 root | common だけ hash が違う |
| `60e222f2…`（Lit） | 衝突 | shader | InGameScene・Season_Spring、両方とも非 root | hash は `28c84655…` と `31d26bac…` |
| `a2a42d71…` | 衝突 | script | 4 単位とも非 root | 4 つとも hash が違う（既知の種類） |
| `343caec6…` | 重複 | shader | InGameScene・Season_Spring、非 root | `FallbackError.shader` |
| `99d29784…` | 重複 | shader | InGameScene・Season_Spring、非 root | `FallbackShader.shader` |
| `5704d354…` | 重複 | その他 | InGameScene が root、Season_Spring が非 root | `DemoCellLit.mat` |

- 内訳: 衝突は built-in 1・shader 1・script 1、重複は shader 2・その他 1 です。注記が「不明」の行は 0 でした。
- 実データにも Lit の衝突があります（InGameScene と Season_Spring）。合成の答えをこの組に当てはめると、Scene の直接参照の経路では各単位の写しで描かれる見込みです。
- ただし実データでは `DemoCellLit.mat` が両方の単位に複製されています。これは測った経路の外なので、§2.8 に従い行 O として S4-5 の入力に送ります。

#### 全 EditMode 回帰
- XML の root result は `Passed` で、総数 3616、passed 3531、failed 0、inconclusive 25、skipped 60 でした。
- Inconclusive の 25 件は全て VFX の test で、message は `No graphics device (GraphicsDeviceType.Null)` でした。凍結済みの既知の受容に当たります。step の `failed` と Unity の exit 2 はこの件によるものです。
- skipped の中には spike の 9 test が `Explicit` として入っています。
- `Directory.Move` の失敗は 0 件でした。

#### 基盤の変更と recorder の差分を読んだ結果（指摘なし）
- **基盤（D-7）:** `Scenario.psm1` と `ScenarioUnity.psm1` が足すのは、`-WithGraphics` を `run-tests.ps1` へ渡すことと、step の照合に `withGraphics` を足すことだけです。
  - 欄の無い test の step は今回の物と読まず隔離します。Unity を起動しない preflight の step だけは照合を免除します。offline test はこれらの場合を網羅しています。
  - process を止めない契約は保たれています。
  - `run-tests.ps1` は 2026-10-01 から test の step に `withGraphics` を書いています。
- **recorder:** 凍結した制約の 4 点を満たしています。
  - 旗は `Begin` と `End` で立てて下ろし、各 build の呼び出しを try/finally で囲んでいます。
  - variant の list を読むだけで変えません。
  - 書き先は static で渡し、callback の中で環境変数を読みません。
  - 旗が下りていれば何もせずに返ります。
- **B が理由つきで設計を変えずに合わせた 1 点を、そのまま受け入れました。** build の間だけ `Assets/OsmSpikeShaderRoots` に一時の root asset を置く形です。I1 は保たれています。build の前後の `git status` が空で、case の後の復元でも `gitStatusSame` が true でした。

#### 成果の範囲に足す観測
- batch では `allowAsyncCompilation` が始めから false で、round の後も false に戻っていました。
- 検証用の checkout の `Library/ShaderCache` は 1076 file のまま、8 round の前後で 1 つも増減・更新されませんでした。cache は温まった状態です。
- 独立性: 実行担当と判断担当は、B と同じ系列（Opus）の別 session です。共通の盲点がありえます。実行担当の会話は受け取っていません。

#### 引き渡すもの・未完了
- 照合 script と出力を `evidence stage` で固定しました（task `content-unit-shader-render`、4 file、locality は local）。取得案内は main checkout の git 管理外の取得案内の置き場（judge-1） にあります。別 process の fetch は passed でした。
- 元の file は判断担当の手元の git の ignore の対象の folder にある。
- 取り直す物はありません。この session の Unity の実行は 0 回です。
- 未決事項はありません。次は、進行役が §7 に記録して状態ブロックを更新し、owner の Phase D へ渡すことです。


## 8. Phase C'

- 状態: 独立レビュー 省略（risk: normal）、証拠の監査 省略（risk: normal）。

## 9. Phase D

（未着手）
