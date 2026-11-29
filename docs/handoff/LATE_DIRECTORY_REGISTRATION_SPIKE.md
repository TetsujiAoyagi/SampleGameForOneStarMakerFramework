# load の後の Content Directory の登録の実測 — S4-4a

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。空欄を保存済み・引渡し済みと扱わない。

- type: `slice`（スパイク。[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4 を 3 行に分けた最初の行 S4-4a。分け方は §2.8）
- status: `D`（2026-11-29、Phase D が Evidence の保存・引渡しを確かめ、判定 C と C' を突き合わせ、harvest した。次の commit で本書と spike の code を消す。§9）
- branch: `claude/on-demand-content-registration`（PR の base は `develop`）
- implementation base commit: `3b79733b5c43ac0a9ef71393d6df831b5c1fe415`（`develop`、2026-11-28）
- implementation head commit: `329a0b1cea47f036313df49571992db957032643`
- A3 凍結記録: 2026-11-29、owner が Phase A revision 0 の凍結を判断した（PR #220 の会話）。対象は本書の revision 0（外部計画レビュー 3 巡、横断計画レビュー、個別計画レビュー、判定 C の照合の試行を反映した版。§2.11 の D-1〜D-4 は同日に owner が推奨案で裁定済み）。次の担当は Phase B。凍結の commit はこの記録を含む commit で、SHA は PR の状態ブロックと起動指示で渡す
- risk: `high`（製品 code は変えない。program の行の指定が `high`。結論が S4-4b の形（Play の途中で directory を足すか）を決める。Phase D まで test の制約の無い asmdef を 1 つ project に戻す。§3）
- owner: root（依頼者）
- created: 2026-11-28
- expires: 2026-12-31、または Phase D で harvest・削除した時点
- harvest to: [実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（新しい節「load の後の登録（Editor、6000.6.9f1）」、「測り直し」に harness の commit、上書きの節の「測っていないもの」の「Scene を load した後に上書きを登録する順」の語）、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「base と上書きの登録契約」の「時点」と「測った設定」（実測の在処を足す。**禁止は解かない**。解くのは製品の口で確かめる S4-4b）、[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4a の行と S4-4b への移送。実験の code は製品に残さず git 履歴に置く（S2-0b・S2-1・S4-0 と同じ）
- Phase A snapshot の取得案内・状態: ローカル固定済み（未昇格）。§5 の判定 C の合成 fixture S-1〜S-31 の場合と期待する答え（README、`expectations.json`。内容は凍結の直前の commit `9a4eb034` の §5 と同じ）を task `s4-4a-late-directory-registration` に `evidence stage` で固定し、別の process の `fetch` で 2 file の一致を確かめた（2026-11-29）。取得案内は A3 の統合担当がこの PC の手元の取得案内の置き場に置いた（reference と packageSha256 はそこにだけある）。引渡し先は判定 C の担当（と C'）で、Phase B には渡さない。照合 script 本体は判定 C の offline 実行で、snapshot に入れない。A3 の前の照合の試行（§5.1）の script と合成の record も、直す前の版に対して作った物なので入れない
- Phase B result snapshot / evidence bundle / C' blind bundle の取得案内・状態:
  - Phase B result snapshot: 未生成（作らない。C' 用の Phase B の実装結果は C' blind bundle に入れた）。
  - 判定 C の evidence bundle: ローカル固定済み（未昇格）。task `s4-4a-late-directory-registration` に `evidence stage` で固定し、判断担当が別の process の fetch で manifest の全 hash を確かめた（2026-11-29）。中身は §7 の「判定 C の判断」の最後の項目。取得案内はこの PC の手元の取得案内の置き場（Phase A snapshot と同じ所）。引渡し先は Phase D（owner）で、C' には渡さない。元の run の root と回帰の出力は session worktree `s44` の `TestResults/` にも残っている。
  - C' blind bundle（1 巡目）: ローカル固定済み（未昇格）、引渡し確認済み（C' の進行役が別の process で fetch し、C' が読んだ。§8）。同じ task に `evidence stage` で固定し、判断担当が別の process の fetch で manifest の全 hash を確かめた（2026-11-29）。中身: implementation base..head の完全 diff（本書を除く）・stat・name-status、A3 凍結の commit `695ab057` の本書の §0〜§5（§5.1 を除く）、B の記録の commit `a785eeaa` の §6、run `cj1-329a0b1c` の run の root、止めた記録の note と driver・回帰の標準出力、全 EditMode 回帰の XML・step・log、`ScenarioDriver.Tests.ps1`・docs-audit・contract-audit の出力。発見 C・判定 C の所見と照合 script は入れていない。取得案内は同じ置き場の C' 用の案内で、Phase A snapshot の案内と合わせて C' に渡す。C' 用決定記録: なし。
- 引継ぎ票:
  - 次の Phase・役割: Phase D（owner。C / C' の突合とマージの判断）。
  - 判定 C の作業: 完了（2026-11-29）。GO、スパイクの答え 2（§7 の「判定 C の判断」）。
  - C' の作業: 完了（2026-11-29、1 巡目）。GO、スパイクの答え 2（§8）。
  - Phase D の作業: §7 と §8 を突き合わせ、マージを判断する。§0 の各 bundle の保存・引渡しを確かめ、harvest と後始末へ進む（SKILL.md の Phase D）。
  - 読む範囲: §0、§7、§8（Phase D は全節を見てよい）。
  - 引き継ぐ commit: この票を含む commit（SHA は PR の状態ブロックと起動指示で渡す。C' は PR を読まないので起動指示だけ）。implementation head は上の欄の SHA。
  - 必要な権限: Artifact Storage の通常操作（fetch）。Unity は要らない（使う時は `tools/Harness/README.md` の停止規則と AGENTS.md の Unity の運用に従う）。資格情報の新しい登録と network の外部への配布は要らない。
  - 停止規則: §2.6。製品の code・設定・asmdef の参照の変更が要る指摘は owner へ返す。C' の指摘による差し戻しは B と発見 C の巡と別に数えて上限 3 巡。
  - 引き渡さないもの: §7 の発見 C・判定 C の所見と結論、判定 C の evidence bundle とその取得案内、PR の会話。C' の bundle の file を加工しない（混入を見つけたら判定 C の担当に作り直させる）。
  - Phase C の進め方（進行役、2026-11-29）: 発見 C・判定 C（判断と実行）・C'（と差し戻しの B）は、進行役が非対話の CLI の新しい session として起こす。owner は不在で、質問・承認に答えられない。各担当は確認を求めず、§2.6 の停止規則に当たったら理由を自分の Phase 欄に書いて commit して終える。他の session・subagent の担当を起こさない（Phase の受け渡しは進行役が行う）。push と PR の状態ブロックの更新は進行役が行う。
    - 独立性: Codex CLI は 2026-11-29 にクレジット上限で使えない。発見 C・判定 C は B と同じ model の新しい session で行い、§7 の担当の欄に「独立性制約あり（B と同じ model、owner 受容）」と書く。
    - 権限: owner は進行役への依頼で本書の §0 に従って進めることを指示した。この票の「必要な権限」の範囲（Unity の batch と driver、Artifact Storage の通常操作）は、各担当が session ごとの許可を取り直さずに行う。範囲の外（資格情報の登録、外部への配布）は行わずに止める。
    - 各 Phase の出口では、§0 の status と引継ぎ票を次の担当向けに書き換え、HANDOFF だけの記録 commit を切る（implementation head の欄は SHA のまま）。

### 実測の方法

- base `3b79733b` の code と文書を読み、`wc -l` と `grep` で確かめた。過去の spike の harness は `git show <commit>:<path>` で読んだ（S2-1 の `a304963b`、S4-0 の `b101b382`）。Unity は起動していない。

## 1. 目的と対象外

- 目的: Editor の Play で、1 つの Content Directory（A）から最初の Scene と asset を load して保持したまま、2 つ目の directory（B）を登録した時に、(1) 既に載せた A の物が、B の登録・B から載せた物・B の解除で壊れないか、(2) B を登録した後の要求が、どちらの directory の版と実体になるか、(3) B から載せた物の component に正しい class と値が付くか、を Unity 6000.6.9f1 の実測だけで確かめる。その結果から、owner と要求の時点の install と登録（S4-4b）の A1 が、Play の途中で directory を足す形を取れるか、取れるならどの解除の規則が要るか、取れないなら登録を Play の始まりに限る形にするかを、実装の前に決められるようにする。
- 利用者: OSMFramework の開発者（S4-4b で要求の時点の install と登録を設計する owner と、それを実装する人）。本スライスに実行時の利用者の操作は無い。
- 対象外（所有する後続は §2.7）:
  - 製品の登録の口（`ContentDirectorySession`・`ContentDirectoryLayers`・`ContentRevisionGate`・`AssetManagement`）に、Play の途中で層を足すこと。13 章の「時点」の禁止を解くこと。本スライスは製品 code を変えない。測るのは Unity の native の登録の答えで、製品の口を通した確認は S4-4b が持つ。
  - 登録の寿命（Play に入る時の domain reload、Play の間の script の compile で session が失われた後、reload の後の OS の lease の file handle）。S4-4c（§2.8）。
  - 初回要求の install の合流・cancel・進捗・timeout（program §9 の G25、R2 の M-02）、要求をまたぐ pin と revision の一貫、`IContentProvider.Id` / `SourceKind` の getter の契約、片方の directory の file が disk から消えた時の読み先、load の途中に登録すること。S4-4b。
  - Player。Player での要求時解決は program §10 の U10 で対象外なので、Play の途中の登録を Player で使う製品の経路は無い。
  - Domain Reload を有効にした Play。1 つの round を 1 つの process の最初の Play で行うので、round の中の答えは reload の設定に依らない見込みだが、測らない。
  - 3 つ以上の directory、archive、Scene に置いた prefab instance・sprite atlas・audio、GPU 側の資源の重複、性能と所要（record に残るが判断に使わない）。
- 現況（base `3b79733b`）:

| 事実 | 出所 |
|---|---|
| 13 章の「時点」: 両方の登録を、最初の Scene と asset の load より前に終える（load の後の登録は未測定のため禁止）。層は登録の口の引数だけで決まり、session に層を足す・外す member は無い | `unity/Assets/Docs/Architecture/13-resource-system.md:132` |
| 13 章の「解除」: 途中の解除と base を先に解除する順は禁止（後から登録した側の解除が、先に登録した側から載せた物を Error なしに壊した実測がある） | 同 `:152` |
| 実測: 同じ file を持つ 2 つの directory を load の前に両方登録した時、先に登録した側から `Loadable` で載せた物は、後から登録した側の解除の直後（同じ frame）に `== null` になった。Error・Exception は無かった | `docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md:45` |
| 実測: 同じ id で中身の違う file を持つ 2 つの directory を base → 上書きの順に load の前に登録すると、どちらの root の id から要求しても上書きの版が出て、base だけにある Scene の直接参照は base の版、script の顔ぶれが違っても class は正しく、実体の数は共通物と編集した物が 2 つずつ、寿命は解除まで無傷だった（6000.6.9f1 で測り直して同じ） | 同 `:56-60`、`:167` |
| 実測で測っていないもの（上書きの節）: 「Scene を load した後に上書きを登録する順」「Play の途中の上書きの解除」 | 同 `:65` |
| 製品の 1 つの session が層（base と任意の上書き 1 つ）を持ち、層は作った後に足せず外せない。`AssetManagement` は 2 件目の session を拒む | `Scripts/Runtime/BuildContent/ContentDirectorySession.cs:126-149`（501 行）、`ContentDirectoryLayers.cs:14-17`（276 行）、`Scripts/Runtime/AssetManagement/AssetManagement.ContentDirectory.cs:20-25`（178 行） |
| gate は process に登録を 1 件だけ予約し、層ごとに OS の read lease を取る | `Scripts/Runtime/BuildContent/ContentRevisionGate.cs:89-137`（303 行）、`RevisionProcessLease.cs:44-79`（129 行） |
| native の口は Unity の公開 API だけを呼ぶ（`ContentLoadManager.RegisterContentDirectory`・`GetRootAssets`・`UnregisterContentDirectory`、`Loadable<T>.LoadAsync`・`Release`、`SceneManager.LoadSceneAsync(LoadableSceneId, …)`・`UnloadSceneAsync`）。internal で、test の assembly から呼べる | `Scripts/Runtime/BuildContent/UnityContentDirectoryBackend.cs:15-33`（133 行） |
| 起動は directory を UICommon と SceneResourceMap より前に登録し（Editor の directory Play と遊べる Player）、その 2 つを content から読んで Play の間保持する | `Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs:359-394`・`832-869`（1,486 行）、`04-app-startup.md:229-239` |
| 前例の harness（S2-1、commit `a304963b`）: `Tests/Editor/Spikes/OverlayRegistration/` の `OverlayFixture.cs`（285 行。固定 GUID の v1・v2 の fixture）、`OverlayBuilds.cs`（493 行。2 回の build、棚卸し、前提 P1〜P3）、`OverlayRounds.cs`（746 行。round を 1 つずつ新しい Play で行う `[UnityTest][Explicit]`、Domain Reload 無効を確かめて止める）、`OverlayVerdict.cs`（511 行）、`OverlayVerdictTests.cs`（403 行）と、test の制約の無い asmdef の `Tests/Spikes/OverlayProbes/`（probe 3 つ）。補助の判定 code は、対照の順の class を上書きの版が出る前提で読む既知の誤りを持つ | `git show a304963b --stat`、実測の事実 `:314-328` |
| 検証の基盤: driver が import するのは `tools/Harness/Scenario.psm1`（839 行）だけ。`Invoke-ScenarioTests` は checkout の `run-tests.ps1` を子の `pwsh` で起動し、実行件数と今回の step を確かめ、run-tests の起動では process を止めない（実機で通した (a) の操作）。driver の構文の走査は `tools/Harness/tests/ScenarioDriver.Tests.ps1:284-286` の列に driver を足して行う | `tools/Harness/Scenario.psm1:653-681`・`836-839`、`tools/Harness/README.md:141-174` |
| 製品の上書きの登録の test（参考。本スライスは変えない）: `SampleGame/Tests/Editor/Build/OverlayRegistrationIntegrationTests.cs`（392 行）、`OneStarMaker/Tests/Editor/Build/OverlayRegistrationFixture.cs`（274 行）、`ContentDirectorySessionTests.cs`（763 行） | `wc -l` |

  - Unity 上では何も実行していない。
- UC ごとの利用者の入力: `なし`（開発時の宣言も実行時の操作も無い）。
- 自己点検: 目的は「実装の前に決められるようにする」で、利用者の入力を求めない。本スライスが作る物は spike の harness と driver だけで、Phase D に消す（§4）。

## 2. 意思決定と受け入れ境界

### 2.1 用語

- **A / B:** fixture の source を v1 の状態で build した directory が A。続けて source を v2 に変え、一部の root（`SceneEdit`、`EditedTex`）と B にだけある root（`SceneLate`）を build した directory が B。A と B は同じ `Library` で build する。B の root は製品の上書きの記録（`OverlayBase`）を持たない（製品の口を通さないので要らない）。
- **先の登録 / 後の登録:** load の前に A と B を両方登録する順（A → B）が先の登録で、S2-1 の主の順と同じ形。A の Scene と asset を load して保持した後に B を登録するのが後の登録で、本スライスが測る形。
- **round:** Unity の process 1 つが、その process の最初の Play で行う、登録・load・観測・解除の 1 組。round の種類は 5 つ（§2.2）。
- **record:** round ごとに、その process が自分で書く JSONL の file 1 つ（行ごとに flush し、書いた時刻を持つ）。開始行（先頭）と終了行がある。
- **版:** `SceneEdit` は root の GameObject の名前（v1 は `Marker_v1`、v2 は `Marker_v2`）、`EditedTex` は pixel の sha256（v1 と v2 で違う単色）、`SceneLate` は root の名前 `Late_v2`。load は成功したが v1 でも v2 でもない時は「どの版でもない」。
- **正しい class:** 決めた GameObject の `GetComponents<Component>()` に `== null` が無く、fixture が付けた順の期待の列と、長さ・位置ごとの class の完全名・probe の値（`JsonUtility.ToJson` で読む `_tag`・`_value`。全ての probe の component で互いに違える）が一致すること。
- **実体の数:** load の結果から参照をたどって集めた、相異なる `EntityId`（`EntityId.ToULong(GetEntityId())`）の個数。`Resources.FindObjectsOfTypeAll` の同名・同型の列挙と照合する。
- **壊れた:** 保持している物が、`== null` になる、texture の pixel の sha256・material の `mainTexture`・`shader`・Renderer の `sharedMaterial`・component の列（class と値、Missing の位置）が **その物を load した直後の値から変わる**、のどれか。偽 null は `== null` で判定する。
- **確認点:** round の中で、保持している全ての物を「壊れた」の項目で読む時点。
- **既載の物:** 後の登録の round で、B を登録する前に A から載せて保持している物。
- **単独の基準:** A だけ・B だけを登録した round が、fixture の定義どおりに読めること。読み方と数え方が成り立つことの確認に使う。
- **対照:** 先の登録の round。後の登録の答えを、同じ harness・同じ fixture の先の登録の答えと比べるために置く。

#### 2.1.1 fixture の定義（判定の期待値の正本。S2-1 の `a304963b` の fixture を継承し、`SceneLate` を足す）

判定 C と C' は期待値をここから導き、harness の定数（`LateFixture`）から読まない。継承した部分は `a304963b` の `OverlayFixture.cs` と `OverlayVerdict.cs`（`OverlayExpected`）の値と同じで、違えば本書を正とする。

- **asset（固定 GUID。GUID は fixture の folder からの相対 path の MD5 で決める）:** shader `SharedShader`（`_MainTex` だけを持つ自作の不透明 shader。Object の名前は `OsmSpikeOvl/SharedShader`）。texture は全て読める（`isReadable`）・mipmap なし・非圧縮の RGBA32: `SharedTex`（16×16、pixel (x, y) は RGBA = (16x, 16y+64, 97, 255)。各成分は 256 で割った余り（`a304963b` の `(byte)` の変換と同じ））、`KeepTex`（16×16、(16x, 16y+128, 194, 255)。同じく 256 の余り）、`EditedTex`（8×8 の単色。v1 は (200, 40, 40, 255)、v2 は (40, 40, 200, 255)）。material は全て `SharedShader` で `_MainTex` だけを持つ: `SharedMat`（→ `SharedTex`）、`EditedMat`（→ `EditedTex`）、`KeepMat`（→ `KeepTex`）。
- **GameObject の形:** 下の物は全て、root の GameObject 1 つに `Transform`・`MeshFilter`（built-in の Cube）・`MeshRenderer`・probe の順で component を持つ。`GetComponents<Component>()` の期待の列は、この順の 3 つと probe（下の表の順）で、長さは 5。
- **probe の値（`_tag`・`_value`。型の namespace は `OneStarMaker.Tests.Spikes.OverlayProbes`）:**

| 物（root の GameObject の名前） | `sharedMaterials` | probe の列 |
|---|---|---|
| `SceneKeep`（`Keeper`） | `SharedMat`、`EditedMat`、`KeepMat` | `ProbeBaseOnly`（`keep.baseOnly`、101）、`ProbeBoth`（`keep.both`、102） |
| `SharedPrefab`（`SharedPrefab`） | `SharedMat` | `ProbeBaseOnly`（`prefab.baseOnly`、401）、`ProbeBoth`（`prefab.both`、402） |
| `SceneEdit` v1（`Marker_v1`） | `SharedMat`、`EditedMat` | `ProbeBaseOnly`（`edit.v1.baseOnly`、201）、`ProbeBoth`（`edit.v1.both`、202） |
| `SceneEdit` v2（`Marker_v2`） | `SharedMat`、`EditedMat` | `ProbeOverlayOnly`（`edit.v2.overlayOnly`、301）、`ProbeBoth`（`edit.v2.both`、302） |
| `SceneLate`（`Late_v2`。本書が足す） | `SharedMat`、`EditedMat` | `ProbeOverlayOnly`（`late.overlayOnly`、501）、`ProbeBoth`（`late.both`、502） |

- **directory の root の entry:** A は `SceneKeep`・`SceneEdit`（v1）・`SharedPrefab`・`EditedTex`（v1）。B は `SceneEdit`（v2）・`EditedTex`（v2）・`SceneLate`。root の asset は directory ごとに別の固定 GUID（`Root_A`、`Root_B`）。
- **版の読み:** `SceneEdit` は root の GameObject の名前、`EditedTex` は `GetPixels32` が返す順（index は y×幅+x、y=0 は Unity の texture の最下行。fixture は同じ index で `SetPixels32` に書く）の全 pixel を RGBA の順に並べた bytes の sha256（他の texture の pixel の sha256 も同じ並び）（v1・v2 の値は上の色から計算する）、`SceneLate` は名前 `Late_v2`。
- **参照の図（Q4 の経路の正本）:** Scene の Renderer の `sharedMaterials` は、その Scene のある directory の中の material を直接参照する（`SceneKeep` は A の `SharedMat`・`EditedMat`・`KeepMat`、A の `SceneEdit` は A の `SharedMat`・`EditedMat`、B の `SceneEdit` と `SceneLate` は B の `SharedMat`・`EditedMat`）。material はそれぞれの texture と `SharedShader` を参照する。`SharedPrefab` は A の `SharedMat` を参照する。`Loadable` の `EditedTex` は要求した root の entry の id で読む。

### 2.2 このスライスが答える問い

- このスライスが答える問い: A の Scene と asset を load して保持した後に B を登録した Editor の Play で、既に載せた A の物が B の登録・B から載せた物・B の解除で壊れず、B から載せた物に正しい class と値が付くか。B を登録した後の要求はどちらの版と実体になるか。
- 成果の範囲: 結論は「この PC、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、Enter Play Mode は Domain Reload 無効、`run-tests.ps1` の batch（`-nographics`）、loose file、合成 fixture 1 つ、A と B を同じ `Library` で build、製品の口と検証を通さない native の登録」に限る。record の先頭に書く。言えるのは「測った範囲でこう振る舞った」までで、仕組みの推測は事実と分けて書く。B は A と同じ id で中身の違う file（`SceneEdit`・`EditedTex`）と、違う script の集合を持つ（上書きと同じ、id と型が衝突する条件）。答えを、id も型も登録中の content と重ならない directory を後から足す場合（要求の時点に別の領域を足す用途）へ広げない。
- round の種類（どれも 3 つの process で 1 回ずつ。計 15 の process）:

| round | 登録と操作の列 |
|---|---|
| `AloneA` | A を登録 → `SceneKeep`・`SceneEdit`（v1）を load、`EditedTex`・`SharedPrefab` を `Loadable` で load → 確認点 → unload と load し直し・`UnloadUnusedAssets` → 確認点 → 全て離して A を解除 |
| `AloneB` | B を登録 → `SceneEdit`（v2）・`SceneLate` を load、`EditedTex` を load → 確認点 → 全て離して B を解除 |
| `Control`（対照） | A → B を登録 → `SceneKeep` を load、`SceneEdit` を A の id から load、`SharedPrefab` を `Loadable` で load、`EditedTex` を A の id と B の id から load（保持の集合はこの列を正とする。実測の事実 `:59` と同じ集合）→ 確認点 K1（AC3 の計数と版はここで見る）→ `SceneEdit` の 2 つ目を B の id から additive に load → 確認点 K2（版と class）→ `SceneLate` を load → 確認点 K3（版と class と、その時点の数。再現の条件にしない）→ unload と load し直し・`UnloadUnusedAssets` → 確認点 K4 → 全て離して B → A の順に解除 |
| `LateKeep` | A を登録 → L0（`AloneA` と同じ load。保持する）→ 確認点 C0 → **B を登録** → 確認点 C1 → L3（`EditedTex` を A の root の id と B の root の id から load、`SceneEdit` の 2 つ目を A の id と B の id から additive に load、`SceneLate` を load）→ 確認点 C2 → L5（`SceneEdit` の全ての copy の unload（L0 の copy を含む。以後の確認点の既載から外す）、L3 で得た `EditedTex` の handle の解放、`UnloadUnusedAssets`、`EditedTex` を A の id から load し直す）→ 確認点 C3 → 全て離して B → A の順に解除 |
| `LateDrop` | A を登録 → L0（保持する）→ C0 → **B を登録** → C1 → `EditedTex` を A の id から load して保持、`SceneLate` と B の id の `EditedTex` を load → 確認点 C5 → B から載せた物（`SceneLate`、B の id の `EditedTex`）を全て離す（`SceneLate` の unload を含む）→ 確認点 C6（B の解除の直前）→ **B を解除**（A の物は保持したまま）→ 確認点 C4 → A の id から `SceneEdit` と `EditedTex` を load し直す → 確認点 C7 → 全て離して A を解除 |

- 「unload と load し直し・`UnloadUnusedAssets`」は、保持している Scene の copy を全て unload し `Loadable` を全て `Release` → `UnloadUnusedAssets` → 同じ load を同じ順で行い直す、の順で行う。その後の確認点（`AloneA` の 2 つ目、`Control` の K4）の「壊れた」は、load し直した直後の値と比べる。
- どうすればこの問いに誤った答えを出せるか（C と C' はこれを探す）:
  - (a) 危険な条件が fixture に入っていない（script をまとめた file が A と B でたまたま同じ中身になる、編集したはずの file が同じ bytes になる、`SceneLate` が A にも入る）。前提 P1〜P3・P5（§2.4 の AC1）で確かめ、満たさなければ未判定。
  - (b) 「後の登録」のつもりで、B の登録が L0 の load より前に走る（record の操作の行の順を round の定義と照合する。違えば未判定）。
  - (c) 前の Play が読んだ物が残った状態で測る（Domain Reload 無効の Play では残りうる）。1 つの process は 1 つの round だけを行い、record の先頭に、その process の Play の回数（harness の static の数で 1）を書く。1 でなければその record は未判定。
  - (d) 製品の起動が directory を登録する・fixture の名前の物を載せる（前提 P0: 最初の登録の前に native の登録の一覧が 0 件、fixture の名前の物が 0 件）。登録の一覧は、round の code が Unity の公開 API `ContentLoadManager.GetContentDirectories()` を直接呼んで読み（製品の `UnityContentDirectoryBackend` は一覧を返さない。既存の `OverlayRegistrationIntegrationTests.cs:66` と同じ読み方）、件数と各 handle の root の `BuildIdentity` を record に書く。自分が持つ handle の数で代えない。
  - (l) 同じ Scene の id の copy が 2 つ以上 load された時、別の copy を観測・unload する（製品の backend は load の後に `GetSceneByLoadableSceneId` で Scene を引くので、copy を要求ごとに見分けない。`UnityContentDirectoryBackend.cs:49-56`）。Scene の load は round の code が `SceneManager.LoadSceneAsync(LoadableSceneId, additive)` を 1 つずつ順に呼び、呼ぶ前と完了した後の `SceneManager` の Scene の一覧（`Scene.handle`）の差から新しい copy を 1 つ決めて保持し、unload もその `Scene` で行う。呼び出しごとに、`AsyncOperation` の成否と例外、前後の Scene の一覧（`Scene.handle`・名前・`isLoaded`・root の GameObject の名前）を生のまま record に書く。差がちょうど 1 つならそれが新しい copy。呼び出しが例外なく完了したのに差が 0 件なら「新しい copy が出ない」という測定の結果で、主の round では T1 の load の失敗（答え 3）、単独の基準と対照では基準の不成立（U1）にする。差が 2 件以上は帰属できないので harness の失敗（U2、未判定）にする。製品の backend を使うのは登録・root の取得・解除と `Loadable` の load だけにする。意図して unload した copy は所有の終わりとして、以後の確認点の対象から外す。
  - (e) 保持の仕方の誤りで「壊れた」を作る（確認点まで参照を保持する）。`?.`・`is null` で偽 null を見落とす。
  - (f) Missing の component が列から落ちて見えない（`GetComponents<Component>()` の長さと `== null` を数え、script の無いことを言う log の行も数える）。
  - (g) 落ちた・途中で切れた record の、切れる前の行だけで肯定の答えを出す（終了行の無い record からは、§2.5 の判定の表の T2 で否定の答えだけを出す）。
  - (h) 否定の結果を harness の失敗として未判定に落とす（B の登録の失敗、B の後の load の失敗、壊れた、Error は、単独の基準と対照が成り立っていれば答えに入れる）。
  - (i) 対照が実測の事実と違うのに、後の登録の差を後の登録のせいにする（対照が実測の事実を再現しない時は未判定）。
  - (j) Unity の Error・Exception を握りつぶす（log の捕捉は `LogType.Log` も残して発生順を保ち、段に結びつけて record に書く。S2-0b の教訓）。
  - (k) B が書いた補助の判定 code の誤りを答えにする（判定 C は record の観測の行から自分で読む。§5）。前例の `OverlayVerdict` の誤り（対照の順の class を上書きの版の前提で読む）を写す。

### 2.3 進める最低条件

**不変条件（起きてはいけないこと）**

| ID | 守る主張 | 主張を崩しうる経路と、探索した境界 |
|---|---|---|
| N1 | 答えは、P1〜P3・P5 が登録の前の record で成り立ち、round が読んだ 2 つの directory が第 1 process の build の出力と digest で同じだと照合できた実行からだけ出す | (1) A と B の component の型の集合が同じになり、script をまとめた file が同じ bytes になる（probe の 3 型で差を作り P1 で確かめる）。(2) v2 への書き換えが import されず B に v1 の file が入る（P2）。(3) 共通物が他の asset と同じ file に入り bytes が変わる（P3）。(4) layout を名前で引いて別の asset の file を見る（固定 GUID と local id）。(5) A と B の root を同じ asset の書き換えで作り、A の handle が B の root を返す（root は別の固定 GUID の asset にし、handle ごとの `BuildIdentity` を照合する）。(6) 前の実行の出力を登録する（実行 id ごとの外部 root と、round の開始時の digest の照合）。探索した境界: S2-0b・S2-1・S4-0 の harness と実測。未確認: `SceneLate` を足した fixture で、P1〜P3 が S2-1 と同じく成り立つか（AC1 が確かめる） |
| N2 | 答えは、round の process 自身がその process の最初の Play で書いた record の生の値と、その process の Unity の log だけから出す。否定の結果と観測できなかった結果を、未判定や肯定に読まない | (1) Domain Reload 無効で、前の Play の物が残る（1 process 1 round と Play の回数の記録）。(2) 製品の起動が directory を登録する（P0）。(3) 落ちた round の切れる前の行で肯定する（§2.5 の判定の表の T2・U3・U4）。(4) 対照の不一致を見ずに差を帰す（AC3 を先に満たす）。(5) 補助の判定 code の誤り（判定 C の offline の読み。§5）。(6) log の取りこぼし（`LogType.Log` を含む全件を発生順に記録）。(7) 観測できなかった物を「無傷」に数える（操作の失敗か切れ目の後の物は「観測できなかった」と書き、無傷に数えない）。探索した境界: S2-1・S4-0 の判定の語と「誤った答えの出し方」の一覧。未確認: `-nographics` の batch で、後の登録の後の `GetPixels32` が読めること（単独の基準が先に確かめる） |
| N3 | Phase B の commit が変える file は §3 の file と本書・program だけで、製品の code・設定・tracked の asset を変えず、実験の asset・process を repo と PC に残さない | (1) fixture の folder（`Assets/` の下）と `.meta` の残り（marker で所有を示し、第 1 process の終わりに消す。marker の無い folder には触れない）。(2) Active Build Target や Enter Play Mode の設定を harness が変える（変えずに、違えば止める）。(3) Unity の起動が tracked の file（URP の global settings など）を書き換える（基盤が case の前後の `git status` を残し、書き換えがあれば止まる）。(4) Unity の process の残り（基盤の台帳と終了の確認）。(5) probe の asmdef が Phase D まで SampleGame の Player の compile に入る（probe は `[RuntimeInitializeOnLoadMethod]` を持たない `MonoBehaviour` だけで、SampleGame の Scene からは参照されない）。範囲: git が追跡する file、fixture の folder、外部 root の外。`Library` の cache は対象にしない |

**成立条件（起きなければならないこと）**

| ID | 条件 |
|---|---|
| E1 | 準備: A と B を build でき、P1〜P3・P5 と、build の設定と出力の棚卸し（名前・size・sha256）と digest が record にある |
| E2 | 基準: `AloneA`・`AloneB`・`Control` の round が 3 つの process ずつ record にあり、単独の基準と対照が成り立つ（AC2、AC3） |
| E3 | 答え: `LateKeep`・`LateDrop` の round が 3 つの process ずつ record にあり（終了行まで、または §2.5 の判定の表の T1・T2 で答えが決まる所まで）、§2.5 のスパイクの答えが一意に読める |

### 2.4 受け入れ条件

- **AC1（E1・N1）準備:** 第 1 process（`LateBuilds.FirstProcess`）が、fixture を固定 GUID で作り、A（v1 の全ての root）と B（v2 の `SceneEdit`・`EditedTex` と `SceneLate`）を build し、両方の出力の棚卸しと `ContentLayout.json` から次を登録の前に record に書く。P1: MonoScript をまとめた file が両方にあり id が同じで sha256 が違い、layout の `SourceAssets` は A に `ProbeBaseOnly`・`ProbeBoth` があって `ProbeOverlayOnly` が無く、B に `ProbeOverlayOnly`・`ProbeBoth` があって `ProbeBaseOnly` が無い（path は script の `.meta` の GUID と結びつけて照合）。P2: `SceneEdit` と `EditedTex` の file が両方にあり id が同じで sha256 が違う。P3: `SharedTex`・`SharedMat`・`SharedShader`・`EditedMat` の file が両方にあり名前と sha256 が同じ。P5: `SceneLate` の file が B にだけあり、A の layout の source に `SceneLate` が無い。終わりに fixture の folder を消し、process の後の `git status --porcelain` が process の前と同じ。folder を消せなかった時は、record にその行を書いて test を失敗にし、基盤の `after.*` に残った差分で checkout は戻されずに隔離される（後続の round を走らせない）。P1〜P5 の判定は `LateVerdict` の純粋な関数が、record に書いた棚卸しと layout の生の値から決める。検証: record の `first-facts` の行と、基盤の `before.*`・`after.*` の原出力。不合格の例: P2 が偽（v2 の書き換えが import されていない）→ 未判定で B へ戻す。
- **AC2（E2・N2）単独の基準:** `AloneA` と `AloneB` の 3 つの process の全てで、終了行があり、操作が全て成功し、round の段（最初の登録の開始行から終了行まで）の Error・Exception が 0 件で、版・class の列と値・pixel・実体の数（その round で載せた物ごとに 1、載せていない物は 0。参照をたどった集合と列挙の集合が一致）・確認点の壊れた項目が fixture の定義と一致し、process の間で観測の行が一致する。検証: record の観測の行。不合格の例: `AloneB` で `SceneLate` の `ProbeOverlayOnly` の位置が Missing → 未判定（B の build か probe の asmdef の問題）。
- **AC3（E2・N2）対照:** `Control` の 3 つの process の全てで、AC2 のうち終了行・操作の成功・Error・Exception が 0 件・観測の行が fixture の定義の値と合うこと・process の間の一致を引き継ぎ（実体の数と版は AC2 の単独の値でなく、以下の期待で読む）、加えて実測の事実（`CONTENT_DIRECTORY_BUILD_FACTS.md:56-60`）を再現する。K1 で、A の id の `SceneEdit` は v2、`EditedTex` は A の id からも B の id からも v2 で同じ `EntityId`、2 つの root の `SceneEdit` の id と `EditedTex` の `LoadableObjectId` は等しく、`SceneKeep` の Renderer が直接参照する `EditedMat` の `mainTexture` は v1、class は全て正しい、実体の数は `SharedTex`・`SharedMat`・`SharedShader`・`EditedMat`・`EditedTex` が 2 つずつ、`KeepTex`・`SharedPrefab` が 1 つずつ。K2 で B の id の `SceneEdit` は v2 で class が正しい。K3 の `SceneLate` は版と class が正しい（K3 の数は record に残し、再現の条件にしない）。K4 まで寿命は無傷、終わりの解除の後に登録が 0 件。検証: record。不合格の例: `EditedTex` が A の root の id から v1 → 未判定（harness の問題でないと B が確かめた時は、6000.6.9f1 の対照の答えが変わったという事実として owner へ返す）。
- **AC4（E3・N2）後の登録（保持したまま）:** `LateKeep` の 3 つの process の全てで、record に、登録の順（A の登録の結果の行が L0 の最初の load の開始行より前、B の登録の開始行が C0 の行より後）、L0 の各物の load の直後の値（`EntityId`、版、class の列、参照の内容、pixel。C0 で fixture の定義と照合する。§2.5 の U1）、B の登録の結果（handle の有効、例外、登録の一覧の件数、handle ごとの root の `BuildIdentity`）、C1・C2・C3 の壊れた項目、L3 と L5 の各要求の結果（版、`EntityId`、既載の物と同じ `EntityId` か、class の列、参照の内容（Renderer の `sharedMaterials` の名前、各 material の `shader` と `mainTexture` の pixel の sha256 と `EntityId`））、要求ごとに渡した id の値（Scene の `LoadableSceneId`、`Loadable` の `LoadableObjectId`）と要求の順、終わりの B → A の解除の結果と登録の一覧の件数、段ごとの Error・Exception がある。または、§2.5 の判定の表で答えが決まる所まである。検証: record。合格の例: B の登録の後に A の id から `EditedTex` を load して、既載の v1 と別の `EntityId` で v2 が出た（Q2 は「後勝ち」と読める）。不合格の例: B の登録の開始行が L0 の最初の load の開始行より前にある → その record は未判定。
- **AC5（E3・N2）後の登録の途中の解除:** `LateDrop` の 3 つの process の全てで、record に、C1・C5・C6 の壊れた項目、B から載せた物を全て離した時点の行、B の解除の結果（例外、解除の後の登録の一覧に B の handle が残るか）、C4 の壊れた項目（既載の物と、B の登録の後に A の id から載せた物を分けて）、B の解除の後の登録の一覧（A の handle とその root の `BuildIdentity` が残り、B の handle が無いか）、C7 の版・class の列と値・参照の内容、終わりの解除の結果と解除の後の一覧の件数がある。合格の例: C6 まで無傷で C4 で既載の `SharedPrefab` が `== null`（Q5 が壊れた、答え 2 の候補）。不合格の読みの例: C6 で（`SceneLate` の unload の後に）既載の material が壊れたのに、C4 の壊れたとして Q5 に入れる（解除の前の破損は Q1 に入る）。または §2.5 の判定の表で答えが決まる所まである。検証: record。
- **AC6（N2）判定の語の写像:** 補助の判定 code（`LateVerdict`）の単体 test（Unity を使わない合成の record）が、§2.5 の判定の表の全ての行と Q2 の (i)〜(v) の各分類に 1 件以上の record を持ち、§5 の合成の場合 S-1〜S-31 と同じ答えを返す（record は B が自分で作り、判定 C の合成 fixture と共有しない）。欠けた値を既定値（`false`、空の配列、0）で埋めて Q1〜Q5 の肯定（無傷・正しい・収まる）や答え 1・2 にしないことを、問ごとに 1 件以上で固定する。検証: `OneStarMaker.Tests.Editor.Spikes.LateRegistration.LateVerdictTests` の XML。この test は harness の写像を守るだけで、判定 C の読みの代わりではない（§5）。
- **AC7（N2）Play の条件:** 全ての round の record の先頭に、Domain Reload 無効が真、Active Build Target が StandaloneWindows64 の Player、その process の Play の回数が 1、run id と head が第 1 process と同じ、round の開始時に取り直した 2 つの directory の digest が第 1 process の値と同じ、が書かれている。どれかが違う record は未判定。検証: record の先頭。
- **AC8（N3）残さない:** Phase B の commit が変える file が §3 の file と本書・program の §8・§9.1 だけである（`git diff --stat <implementation base> <implementation head>`。Phase A の commit が変えた本書と program は除いて読む）。測定の run の全ての case で、基盤の `after.*` の `git status --porcelain` が空で、基盤の台帳に終了を確かめていない Unity の process が無い。検証: `git diff --stat` と run の root の原出力。不合格の例: `ProjectSettings/EditorBuildSettings.asset` が diff に出る。
- **AC9（N3）基盤の境界:** driver（`tools/s44a-late-registration.ps1`）が `Scenario.psm1` だけを import し、`ScenarioDriver.Tests.ps1` の走査の列に足して `Get-DriverScanFindings` が 0 件、`-DryRun` が Unity を起動せずに case の列（`Builds`、15 の round、`Verdict`）を順に通す。検証: `pwsh -NoProfile -File tools/Harness/tests/ScenarioDriver.Tests.ps1` の結果。
- **AC10（全体）全 EditMode 回帰:** GO 候補 head で `pwsh tools/run-tests.ps1` の XML の failed 0 と root result `Passed`。ただし (1) に当たる failure は数えない（(1) に当たるのは、`<failure><message>` が S5-0 の再試行の上限を超えた時の文言 `The staging directory could not be moved after` と `Last failure:`・`Access to the path`・`is denied` を全て含み、`<stack-trace>` が `ContentStagingMove.Move` を通り、それを呼んだのが `BuildContentCoordinator` か `ContentTransportPublisher` である物だけで、test の名前・message・stack trace の該当行を判定の記録に挙げる。再試行を通らない `Directory.Move` の失敗と、spike の test の失敗は受容しない）。(1) を除いて failed が 1 件でもあれば不合格で、その時 root result は見ない。XML と `step.json` は証拠に残す。既知の受容（最初から書く）: (1) content build と publish の staging の移動の access denied が、S5-0 の再試行（`ContentStagingMove`）の上限を超えた物（照合は上のとおり。落ちる test は run ごとに変わる）、(2) `-nographics` の VFX の Inconclusive で `step.json` が `failed` になること、(3) XML の完成の後の Unity の終了 stall（`tools/Harness/README.md` の停止規則）。spike の `[Explicit]` の test は回帰に入らず、`LateVerdictTests` は入る。

### 2.5 各問の答え、スパイクの答え、判定定義

- **各問の答え（主の round の観測から機械的に決める）:**
  - **Q1 既載の無傷（`LateKeep` の C1・C2・C3、`LateDrop` の C1・C5・C6。B の解除より前の全ての確認点）:** **無傷**（全ての確認点で既載の物が壊れていない）/ **壊れた**（どの確認点のどの物の、どの項目か）。B から載せた物を離したこと（`SceneLate` の unload を含む）で起きた破損も、B の解除の前ならここに入る。
  - **Q2 後の要求の版（`LateKeep` の L3。`EditedTex` と `SceneEdit` のそれぞれに付ける）:** record には要求ごとに独立の値を書く: 要求した root（A / B）、load の成否、版（v1 / v2 / どの版でもない）、`EditedTex` では既載の v1 と同じ `EntityId` か。分類はこの値から次の順で 1 つに決める（最初に当たった物）。(i) B の要求が失敗した、どの版でもない、または `EditedTex` で既載でない v1 → **不成立**。(ii) B の要求が既載の v1（`EditedTex` は同じ `EntityId`、`SceneEdit` は v1 の copy）→ **既載が返る**。(iii) B の要求が v2 で、A の要求が失敗した・どの版でもない → **不成立**。(iv) B の要求が v2 で、A の要求も v2 → **後勝ち**。(v) B の要求が v2 で、A の要求が v1（既載か新しい実体かを添える）→ **要求で分かれる**。A か B の要求が観測できなかった時は、B の値だけで (i) に当たればそれ、そうでなければ「観測できなかった」と書く（T4 に当たらない）。分類は観測の名前で、原因（native の解決が directory ごとに分かれる等）は推測として分けて書く。あわせて L5 の load し直しの版（v2 / v1 / どの版でもない）を書く。L3 の要求は A の root → B の root の固定の順で行い、record に要求ごとに渡した id の値と順を書く。分類は「この固定の順での観測」で、要求の順や root の選び方が結果を決めたとは言わない（load の API は directory の handle を取らず、2 つの root の id は等しい。実測の事実 `:56-60`。逆の順を測るかは結果を見て owner が決める）。
  - **Q3 新しく載せた物の中身（B の登録の後に新しく載せた全ての物: `LateKeep` の L3 と L5 の物（A の root の id から載せた `SceneEdit` の copy と `EditedTex` を含む）と、`LateDrop` の B の解除より前に載せた物。加えて C1・C2 の `SharedPrefab`。`LateDrop` の C7 は Q5 が読む）:** 期待は、要求した root ではなく **実際に載った版**（§2.1 の版の読み）から §2.1.1 で導く: class の列と値、Renderer の `sharedMaterials` の名前、各 material の `shader` と `mainTexture` の pixel の sha256（その版の Scene が §2.1.1 の参照の図で指す texture の値）。**正しい** / **誤り**（class の位置と型、または参照の内容の違い。`ProbeOverlayOnly` の位置だけが Missing かを分けて書く）。参照の内容の違いのうち、`mainTexture` が既載の v1 の `EditedTex` と同じ `EntityId` の物は「参照が既載に解決」と書き、誤りにせず Q2 の既載が返ると同じ扱いにする（答えの番号を変えず、写しの表の「Q2 に既載が返る」の行に入れる）。それ以外の違い（`== null`、どの版でもない、既載でない別の版）は誤り。texture（`EditedTex`）は class の列を持たないので版（pixel）だけを読み、どの版でもない物は誤り。
  - **Q4 実体の数（`LateKeep` の C2）:** **収まる** / **超える**。各物の相異なる `EntityId` を、その round で物を載せた経路（record の load の行。`SceneKeep` の直接参照、`SceneEdit` の各 copy の直接参照、`SceneLate` の直接参照、`Loadable` の各要求）に対応付ける。「収まる」は、全ての `EntityId` がどれかの経路に対応付けられ、各物の数が下の上限以下であること。上限は、fixture の参照の図（§2.1.1）と §2.2 の操作の列から、その物を別の実体として載せうる経路の数として導いた値で、Q4 を読む `LateKeep` の C2 ではこの列を正とする（`EditedTex` は既載の v1 と `SceneKeep` の直接参照の v1 を別の経路に数える）: `SharedTex`・`SharedMat`・`SharedShader`・`EditedMat` が 2 以下（A の Scene の直接参照、B の Scene の直接参照）、`EditedTex` が 3 以下（既載の `Loadable` の v1、`SceneKeep` の直接参照の v1、v2）、`KeepTex`・`SharedPrefab` が 1 になる。どの経路にも対応付けられない `EntityId` が 1 つでもあれば「超える」。参照をたどった数と列挙の数が違う物は多い方で読む。後の登録では対照と違う数になりうる（それが問いの一部）ので、対照との違いは全て挙げるが、違いだけでは「超える」にしない。対照の数は AC3 が完全一致で見る。経路への対応付けは参照元・要求・版の観測で行い、どちらの directory の file が実際に読まれたかは言わない（それを読む API は無い）。数は参照の内容の正しさ（Q3）の代わりにしない。
  - **Q5 途中の解除（`LateDrop` の B の解除、解除の後の一覧、C4、C7。C6 まで既載の物が無傷だった時だけ読む）:** **無傷** / **壊れた**（C4 で。既載の物と、B の登録の後に A の id から載せた物を分けて書く）/ **解除できない**（B の解除が例外を投げた、または解除の後の登録の一覧に B の handle が残る）/ **A だけに戻らない**（解除の後の一覧に A の handle が無いか、その root の `BuildIdentity` が A の build の物と違う。または C7 で A の id から load し直した `SceneEdit` と `EditedTex` が `AloneA` の期待（`SceneEdit` は v1 で、class の列と値と参照の内容が §2.1.1 の v1 のとおり、`EditedTex` は v1 の pixel）にならない: load の失敗、v2、どの版でもない、class・値・参照の内容の違いのどれか）。C6 までに破損があった時は Q1 が壊れたなので、Q5 は「読まない（Q1 で外れた）」と書く。外れが複数ある時は全て書く（答えはどれも T8 の 2）。
  - **X 段の Error・Exception:** 主の round の段の Unity の Error・Exception の件数。数える段は、`LateKeep` は最初の登録の開始行から終了行まで、`LateDrop` は最初の登録の開始行から途中の B の解除の開始行の前まで（Q5 が無傷の時だけ終了行まで。Q5 が「読まない」「観測できなかった」の時も解除の開始行の前まで）。終了行が無い時は最後の行まで。それより後の件数と Warning は数えず全件を添える。
- **スパイクの答え:** 1 **途中で足せて、途中で外せる** / 2 **途中で足せるが、外すのは終わりだけ** / 3 **途中で足せない**。主の round（`LateKeep`・`LateDrop`）の 6 つの record のそれぞれを下の判定の表で読み、どれかが未判定なら全体を未判定、そうでなければ 6 つの中で最も悪い答え（3 > 2 > 1）を採る。答えには Q2 の値（物ごと）を必ず添える（Q2 は不成立の時だけ答えの番号に効き、それ以外は S4-4b の設計を変える。下の写しの表）。
- **判定の表（record の状態 → その record の答え。判定の規則はこの表だけに置く）:** まず U の行を上から見て、当たれば未判定。当たらなければ T の行を全て見て、当たった行の答えの中で最も悪い物がその record の答えで、どれにも当たらなければ 1。record の上の早い外れを優先しない（後の外れが悪ければ悪い方を採る）。C6 まで無傷かは、破損を Q1（T3）と Q5（T8）のどちらに入れるかだけを決める。

| 行 | record の状態 | 答え |
|---|---|---|
| U1 | 前提の外れ: A か B を build できない、P1〜P3・P5 のどれかが偽、round の開始時の digest が第 1 process と違う、先頭が AC7 を満たさない、P0 が偽、開始行が無い、登録の順が round の定義と違う、登録の直後に読んだ handle の `BuildIdentity` がその directory の build の物と違う（`LateDrop` の途中の B の解除の後の一覧は Q5 が読む）、A の登録（最初の登録）が失敗した、単独の基準（AC2）か対照（AC3）が成り立たない、主の round の C0（B の登録の前）の観測が fixture の定義（`AloneA` の期待: 版、class の列と値、参照の内容、pixel）と違う（比べる前提の不成立） | 未判定 |
| U2 | 終了行があるのに、必須の観測の行（確認点 C0〜C7・K1〜K4、各操作（登録・解除・load・unload・`Release`・`UnloadUnusedAssets`）の結果の行、Q2 の各要求、Q3 の class の列と参照の内容、Q4 の計数、登録の一覧）が欠けている・重複している・round の定義と順が逆・未知の値を持つ（値「観測できなかった（どの操作の後か）」を持つ行は欠けにも未知の値にも当たらない。最初の操作の失敗の後の行は、その値で書かれていれば足りる。ただし、その行より前に操作の失敗の行（T1 の操作の失敗か、T1 から除いた `LateDrop` の途中の B の解除・C7 の load し直しの失敗。失敗した load の行そのものは、失敗の値を持つ結果の行として読む）が無いのにその値を持つ行は、未知の値に当たる）。または load の操作が全て成功しているのに実体の数が 0 の物がある。または（終了行の有無に依らず）Scene の load の前後の差が 2 件以上で、新しい copy を帰属できない（§2.2 の (l)） | 未判定 |
| U3 | 終了行が無く、最後の行が B の登録の開始行より前 | その試行を採らない（下の「試行の採否」で 1 回だけ取り直し、取り直しも U3 か U4 なら、その round を未判定として B へ戻す） |
| U4 | 終了行が無く、実行の担当が止めた記録（§2.5 の判定定義）があり、止めた時刻の直前の 60 秒の間に record の行が増えていた（止めた記録の無い・落ちた record は U4 に当たらない） | U3 と同じ（B へ戻す時は harness の上限を見直す） |
| T1 | 操作の失敗: B の登録、B の登録の後の load（例外か、完了したのに Scene の新しい copy が出ない。§2.2 の (l)）・unload・`UnloadUnusedAssets`・`Release`、`LateKeep` の終わりの解除、`LateDrop` の最後の A の解除のどれか。終わりの解除の後の登録の一覧が 0 件でない時も解除の失敗に入れる。除くのは `LateDrop` の途中の B の解除そのものと C7 の load し直し（どちらも Q5 と T8 が扱う）と、Q5 が無傷でない時の、途中の B の解除より後の全ての操作（物の解放、最後の A の解除。成否は添えるだけ）。Q5 が無傷の時は、途中の B の解除より後の操作（C7 の load し直しを除く）の失敗も T1 に入る | 3（登録できない / load できない / 新しい copy が出ない / 解除できない） |
| T2 | 終了行が無く、最後の行が B の登録の開始行かそれより後で、U4 に当たらない（落ちた・止めた。`LateDrop` の途中の B の解除の最中を含む） | 3（落ちた / 終わらない） |
| T3 | Q1 が壊れた（B の解除より前の確認点。B から載せた物を離した後の C6 を含む） | 3 |
| T4 | Q2 がどれかの物で不成立 | 3 |
| T5 | Q3 が誤り（Q3 の対象の範囲で。class か参照の内容。「参照が既載に解決」は入れない） | 3 |
| T6 | Q4 が超える | 3 |
| T7 | X が 1 件以上（X の数える段で） | 3 |
| T8 | C6 まで無傷で、Q5 が壊れた・解除できない・A だけに戻らないのどれか | 2 |

- T1・T2 で答えを出せるのは、その record に先頭、成り立った P0、A の登録の成功の行があり、単独の基準と対照が成り立つ時だけ（そうでなければ U1）。失敗した操作の行、その段の log、最後の行を添える。
- T2 の record には、止まった所を添える: round の code は native の呼び出し（登録・解除・root の取得・load・unload・`UnloadUnusedAssets`・`Release`）の前後と確認点の読みの前後に行を書くので、最後の行が native の呼び出しの開始行で結果の行が無ければ「native の呼び出しの中」、それ以外なら「harness の待ちか確認点の読みの中」、行から決められなければ「区別できない」と書く。止めた記録（§2.5 の判定定義）と Unity の log の最後の行も添える。T2 は答え 3 のままにするが、言えるのは「この PC・この手順で成立しなかった」までで、Unity の一般の制約と書かない（下の写しの表）。
- 操作の失敗か record の切れ目の後で観測できなかった物は「観測できなかった（どの操作の後か）」と書き、無傷・正しい・収まるに数えない。round の code は、その確認点・要求の行を省かずに、この値で record に書く（行そのものが無ければ U2）。`LateDrop` の途中の B の解除の後の観測（C4・C7）と、その後の操作の成否は、T1・T8・Q5 の読みと、上の数える範囲のとおりに使い、それ以外は添えるだけにする。
- **印「process の間で観測が違う」:** 主の round で、同じ round の 3 つの process の観測の行（版、`EntityId` が既載と同じか、class の列と値、数、確認点ごとの壊れた項目、操作の成否、数える段の Error・Exception の件数）が一致しない時、答えがどれでも付け、違った観測ごとに 3 つの値を並べる。`EntityId` の値そのもの、時刻、pid は比べない。
- **判定定義（合否は「答えが証拠付きで出たか」で決め、答えの向きは合否に使わない）:** 未判定の時は結論を出さず、harness・fixture・環境の問題は B へ戻し、Unity の挙動が定義した語で読めない時は Phase A へ戻す。
  - **試行の採否（基盤の記録の値で読む。§5 の検証経路と合わせる）:** round の case の body は、基盤が失敗を記録しても record を証拠に退避してから戻る。ある試行を答えに採るのは、次の 3 つが全て成り立つ時だけである。(a) その試行の `case-end` の基盤の失敗が 0 件か、`test-run` の失敗の文 `実行件数 … が期待（1）と違います` だけか、隔離（`quarantine` の行の `reason` が `termination-unconfirmed` だけで、実行の担当が下の止め方で止めた記録がある）だけである。(b) `test-run` の行の `terminationConfirmed` が真か、(a) の止めた記録がある。(c) 退避した record が証拠にあり、判定の表で U3・U4 に当たらない（U3・U4 の試行は採らず、同じ round を 1 回だけ取り直す。取り直しも U3 か U4 なら、その round を未判定として B へ戻す。終了 stall で XML と終了行がある試行はここで採り、その後に隔離が起きても採否を変えない）。それ以外の基盤の失敗（`UNITY_TEST_RESULT の marker がありません`、step が今回の物でない、`Unity の終了コードが step にありません` で止めた記録も無い、`project-lock-held`、復元の後の不一致、証拠の退避の失敗）の試行は採らず、同じ round を `-Only` で新しい試行として取り直す。採れる試行が 1 つでもあれば、否定の答えでも最初のその試行を採り、取り直して選び直さない。全ての試行を記録に残す。
  - **測定の途中の hang と終了の stall:** 終了の stall は XML と record の終了行が書かれた後に Unity が終わらない事象で、`tools/Harness/README.md` の停止規則で止め、答えは XML と record で読む。測定の途中の hang は record に終了行が無いまま Unity が動き続ける事象で、round の test の `Timeout`（30 分）か、実行の担当が record の file の最後の書き込みから 10 分の間に行が増えないことを確かめた時に、停止規則と同じ確かめ（command line、作成の時刻、PID）で止め、止めた時刻と最後の行の時刻を証拠に添える（その record は T2 か U4 で読む）。止めた後に基盤が checkout を隔離した時は、`scenario-checkout.ps1 -Operation release` の後に `-Only` で残りの case を続ける（隔離されなければそのまま続ける）。
  - **GO（答えが出た）:** 未判定に当たらず、record からスパイクの答え（1 / 2 / 3）が一意に読める。読めた Q1〜Q5 と X を全て書く。操作の失敗か record の切れ目の後で観測できなかった物は「観測できなかった（どの操作の後か）」と書く。
  - CONDITIONAL ACCEPT と NO-GO は使わない。答え 3 は GO の一形である。
  - **test の合否と判定は別である。** round の test が assert するのは harness の成立（開始行と終了行の記録、後始末、log の購読の復元）だけで、答えの向きは assert しない。XML の failed 0 は「harness が最後まで動いた」だけを意味する。終了行の後の process の終わり方（終了 code、終わらない）は答えにも基準にも使わず、記録して添える。
- **S4-4b の設計への写し（判定ではない。結論に添えて owner へ渡す。当たった行を全て書く）:** どの答えも native の登録の答えで、製品の resolver・SceneSystem・`AssetManagement` での identity・所有・lease が成り立つことの証明ではない。S4-4b は本書の答えと S4-4c の答え（reload・compile・file handle の後に登録が何を残すか）を合わせて、A1 の設計と凍結の条件にする。答えは id と型が衝突する条件（§2.2 の成果の範囲）で取るので、要求の時点に別の領域を足す用途と同一視しない。13 章の「時点」の禁止は、S4-4b が製品の経路で確かめるまで残す。

| 答え・観測 | S4-4b |
|---|---|
| 1、Q2 が後勝ち | Play の途中で層を足す形を取れる。足した層は以後の新しい load に効くが、既載の物は版を変えない（同じ Play に 2 つの版が出る）。S4-4b の A1 は、足す directory が登録中の content と同じ id を持つ時に許すか、record がどう言うかを決める。13 章の「時点」の禁止は S4-4b が製品の口で確かめてから、測った形の範囲で解く |
| 1、Q2 が要求で分かれる | 同上。ただし A の root の id からの要求は A の版のままなので、S4-4b の層の解決と id による影の規則（13 章「id による影」）が後から足した層で成り立つかを、S4-4b が確かめてから決める（原因は推測のまま渡す） |
| Q2 に既載が返る、または Q3 に「参照が既載に解決」がある | 後から足した directory は、既に載った id を置き換えない。S4-4b は、足す directory を登録中の content と id が重ならない物（重なるのは同じ bytes の共通物だけ）に限るか、重なる要求を拒むかを決める（owner へ返す） |
| 2 | 途中で足せるが、足した層は Play の終わりまで保持し、全て離してから逆順に解除する（今の上書きの解除の契約と同じ形）。Play の途中で層を外す・cache から消す経路を作らない |
| 3（Q3 の `ProbeOverlayOnly` の Missing だけが原因で、他は 1 か 2 の条件を満たす） | 後から足した directory の新しい script の型は、既に読んだ script の file から解決される見込み（推測）。S4-4b は、足す directory の script の型を登録中の content の型に限るか、途中で足すのをやめるかを決める（owner へ返す） |
| 3（それ以外） | 登録中の content と id か型が重なる directory を Play の途中に登録しない。要求の時点の install（取得と検証と install）は Play の間にしてよいが、登録は次の Play の始まり（Play の入口の transaction のやり直しか、入口の先読み（S4-3c））に限る形を S4-4b の A1 の既定にする。13 章の禁止は残す。id も型も重ならない directory を途中で足せるかは測っていないので、owner が結果を見て、それを別の問いとして測るか（追加の実測の行を置くか）を裁定する（§2.7）。方向は owner が裁定する |
| 3 で、当たった T が T2 だけ | 上の行に加えて、「この PC・この手順で成立しなかった」と記録する。T2 の止まった所が「native の呼び出しの中」でない時（harness の待ちの中・区別できない）は、S4-4b の A1 の前に、owner が取り直しか原因の調査を裁定する。Unity の一般の制約として 13 章と実測の事実に書かない |
| 印「process の間で観測が違う」 | S4-4b を自動では始めない。揺れた観測と常に同じだった観測を添えて owner へ返す |
| 未判定（単独の基準か対照が成り立たない） | 後の登録に固有でない問題である。harness の誤りでないことを B が確かめた上で Phase A へ戻し、owner へ返す |

### 2.6 停止規則、例外承認、決定記録

- 停止規則: 進める最低条件（N1〜N3、E1〜E3、AC1〜AC10）を満たし、問いに致命的な反証がなければ GO で終了する。最低条件未達（未判定を含む）のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし

### 2.7 ここでは答えない問いと所有する後続

program §8 の「S4-0 の A1 が振り分けた入力」の **S4-4** の項目と、S4-1a の (5)、S4-3a の HANDOFF が S4-4 へ送った項目の振り分け。中身は元の箇所を正とする。

| 入力 | 行き先 |
|---|---|
| 最初の Scene と asset の load の後に directory を登録した時の実測（program の行の A1 の最初の gate） | **S4-4a（本書）** |
| 要求の時点の install と登録（S3-1 から）、初回要求の install の合流・cancel・進捗・timeout（G25、R2 の M-02）、IoStore OnDemand（実行中の install）の類似事例 | S4-4b |
| 要求をまたぐ pin と revision の一貫、`IContentProvider.Id` / `SourceKind` の getter の契約（resolver は probe ごとに 1 回ずつ読む。`ContentResolver.cs:51-52`）、片方の directory の file が disk から消えた時の読み先（S4-3a の HANDOFF が S4-4 へ送った 3 項目） | S4-4b（file が消えた時の読み先を測るかは S4-4b の A1 が決める） |
| load の途中（発行済みの native の処理がある間）に登録すること | S4-4b（本書の round は、登録の時点で発行済みの処理を持たない） |
| Play の間の script の compile で session が失われた後の扱い、製品が解除し損ねた native の登録を Play に入る時の reload が消すか、reload の後の OS の lease の file handle（S3-2・S3-4b から） | S4-4c（§2.8） |
| UICommon と map を content から読んだ後の起動の失敗で、後始末の close が生きている token のために失敗する境界（S4-1a の (5)） | S4-4b の入力のまま。本書の round は製品の session を使わず、この境界に触れない。本書の答えを「同じ process の中で登録を解いて再試行できる」ことへ広げない |
| id も型も登録中の content と重ならない directory を、load の後に登録した時の実測（本書の答えが 3 の時の追加の対照） | 所有なし。本書の結果を見て owner が要否を裁定し、要るなら別の問いの行を置く（本書の主の round と判定は変えない） |
| 取得の途中の domain reload（thread pool で走る取得の task、staging と lock の file の handle） | S4-3c（取得の寿命。PR #221 の S4-3b が S4-3c へ送った項目）。S4-4c が測る登録の寿命とは別の事実として扱い、どちらかの答えをもう片方へ広げない |
| 後の登録を Player で測ること、Domain Reload 有効の Play | 所有なし（Player での要求時解決は U10 で対象外。要る時に owner が行を置く） |

### 2.8 スライス分割の判断（A1 の終わり）

program の行 S4-4 を 3 行に分ける。program §8 の S4-4 の行を S4-4a・S4-4b・S4-4c に置き換えた（owner は 2026-11-29 に承認した。§2.11 の D-1）。

| 行 | 答える問い | 開始条件 |
|---|---|---|
| S4-4a（本書。spike） | §2.2 | なし（製品 code を変えないので S4-3b〜d と並行できる） |
| S4-4c（spike。HANDOFF 名は A1 で決める） | 製品が解除し損ねた native の登録と OS の lease の file handle が、Play に入る時の domain reload と Play の間の script の compile の後に何を残し、次の Play の登録が成り立つか | なし（S4-3 にも S4-4a にも依らない。今ある Editor の上書きの Play に関わる） |
| S4-4b（製品） | 要求の時点の install と登録（起動の順序を含む）を、13 章の登録の契約を弱めずに持てるか（program の元の問い） | S4-4a と S4-4c の Phase D、S4-3b〜d の Phase D の後に A1 を始める |

- 契機 2（独立して失敗しうる未知が複数）: 後の登録（本書）と登録の寿命（S4-4c）は、どちらも 13 章が未測定のため禁止・保留している事実だが、失敗の仕方が独立している（片方が成り立たなくても、もう片方の答えは変わらない）。harness の形も違う。本書は `run-tests.ps1` の batch の `[UnityTest]` が Play に入って round を行う形で、基盤の (a) の操作（`Invoke-ScenarioTests`）だけで足りる。S4-4c は Play の間に script を compile させ、domain reload をまたいで Editor を読み直し、別の process から lock の file を開いて確かめる形で、窓のある Editor と基盤の (b) の拡張点（Play 中の操作、reload をまたいだ `eval` の読み直し、Editor の再起動、OS の handle の観測）の実の使い方が要る。1 つの spike に束ねると、片方の harness の不成立がもう片方の答えを未判定にする。S4-4c の答えは今ある上書きの Play（`ContentDirectoryLayers` の巻き戻しの再試行の前提。`ContentDirectoryLayers.cs:26-28`）にも効くので、S4-4b を待たずに始められるようにする。
- 契機 1（独立した変更理由の混在）: 製品の行（S4-4b）の設計は、本書の答えで分岐する（§2.5 の表）。答えの前に製品の契約を凍結すると、途中で足す形と始まりに限る形の両方を設計することになる。spike を先に分ける（S4-0 → S4-2 と同じ形）。
- 契機 3（別の問いの判定に使う受け入れ条件）: 本書の AC はどれも §2.2 の問いの判定に使う。対照（AC3）は後の登録の差を帰すための基準で、別の問いではない。
- 製品の行の名前は S4-4b のままにした（進行役の見立てと同じ）。寿命の spike を S4-4c にしたので、記号の順と着手の順は一致しない（S4-4c は S4-4b より先に始めてよい）。

### 2.9 他の行との境界と前提

- **前提にする他の行の契約:** なし。本書は製品の口・取得・Play の入口を使わず、S4-3b〜d の merge に依らない。
- **Phase B が変える file:** §3 の file だけ。製品の code は 0 件。他の行と共有する file は `tools/Harness/tests/ScenarioDriver.Tests.ps1` の 1 つで、変えるのは driver の構文の走査の列（`:284-286` の `foreach ($driver in @(...))`）に本書の driver を足すことと、`-DryRun` の case の順を確かめる test 1 つを足すことだけ。S4-3b〜d も同じ列に自分の driver を足しうるので、後の merge の側が列を合わせる。
- **program の共通の更新:** 本書と PR #221（S4-3b）・#222（S4-3d）・#223（S4-3c）は、どれも program（§8 の行、移送した入力、§9.1 の利用者表）を変える。後に merge する側が、merge の時に、先に入った行の移送と開始条件（本書では §8 の S4-4a〜c の 3 行と §9.1 の 3 行）が欠けていないことを確かめてから merge する。
- **基盤（§9.1）:** 使うのは (a) の操作（checkout の用意と事前確認、`Invoke-ScenarioTests`、run ごとの外部 root、証拠の退避、停止規則）だけで、基盤を変えない。§9.1 の利用者表の S4-4 の行を、S4-4a・S4-4c・S4-4b の 3 行に分けた（S4-4b の行は S4-4b の A3 で確かめ直す）。
- **S4-4c との関係:** S4-4c の拡張点の実の使い方（reload をまたいだ `eval`）は S4-3c も使う。先に merge した行が実装し、後の行は base を取り直す。本書は関わらない。
- **延期中の 2 文書:** `BUILDSYSTEM_STANDALONE_ENTRY.md` §0「延期と再開」と `RUNTIME_REFACTOR_CONTENT_DIRECTORY_STARTUP.md` は、再開を「S4-4 の Phase D の後」と書く。行を分けたので、owner が S4-4b の Phase D と裁定した（2026-11-29。§2.11 の D-3）。本書はこの 2 文書を変えない。

### 2.10 本文へ転記した実装制約

- 新規・編集する Unity 側の `.cs` は先頭に `#nullable enable` を置く。`record` を使わない。
- Editor の code（`UnityEditor`）は Editor の asmdef（`OneStarMaker.Tests.Editor`）に置く。probe の asmdef は `UnityEditor` を参照しない。
- 製品の公開 API を足さない（spike の型は internal か test の class。例外は build に入れるための probe の public な `MonoBehaviour` 3 型で、spike の間だけある）。log の抽象を公開面に出さない。
- 破棄されうる `UnityEngine.Object` は `== null` / `!= null` で判定し、`?.`・`??`・`is null`・`ReferenceEquals` を使わない。
- test で `Task.Delay` / `Thread.Sleep` を使わない。待ちは Unity の操作の完了（`AsyncOperation`、`UniTask`）と frame で行う。
- asmdef の参照を足さない。probe の asmdef は参照 0 で、test の asmdef から参照しない（fixture は `.meta` の GUID から `MonoScript` を引いて component を付ける。S2-1 と同じ）。asmdef を 1 つ project に足すこと自体は設計判断なので、§3 に理由を書き、Phase D で消す。
- 参照 0 を削除理由にしない（Phase D の削除の理由は「spike の code を製品に残さない」）。
- path は `tools/path-budget.json` の予算（repo 相対で 150 文字）に従う。§3 の最長の path は 98 文字（probe の asmdef の `.meta`）。
- 依存は Game → Framework の一方向。spike の code は `OneStarMaker/Tests/` と `tools/` に置き、SampleGame を参照しない。
- driver は `tools/Harness/Scenario.psm1` だけを import し、process の起動と終了・checkout の確認と復元・証拠の退避・patch の適用・削除を自分で書かない。
- Unity の終了 stall: process の自然な終了を合否に使わない。答えは XML と record で読み、stall の時は `tools/Harness/README.md` の停止規則に従う。

### 2.11 owner の裁定と、決定済みの項目

**owner の裁定（2026-11-29、owner が D-1〜D-4 を全て推奨案のとおり採用した。横断計画レビューも全て承認を推奨）**

| ID | 何を決めるか | 推奨案 | 理由 | 認めない時にどうなるか |
|---|---|---|---|---|
| D-1（採用） | program の行 S4-4 を 3 行（S4-4a 後の登録の spike、S4-4c 登録の寿命の spike、S4-4b 製品）に分け、行の gate の「A1 の最初の gate」を S4-4a に、「登録の寿命の未測定」を S4-4c に送るか | 分ける | 2 つの未測定は失敗の仕方が独立し、harness の形も違う（S4-4a は `run-tests.ps1` の batch だけ、S4-4c は窓のある Editor と基盤の (b) の拡張点）ので、束ねると片方の不成立がもう片方を未判定にする。S4-4b の設計は S4-4a の答えで分岐するので、答えの前に製品の契約を凍結しない方が手戻りが少ない | S4-4 を 1 行のまま A1 からやり直し、2 つの実測と製品の設計を 1 つの HANDOFF に入れる。本書は製品の行の最初の gate の節に縮める |
| D-2（採用） | program の行の開始条件「S4-3 の後」を S4-4b だけに掛かると読み、S4-4a と S4-4c を S4-3b〜d と並行してよいとするか | 並行してよいと読む | どちらの spike も製品の code・取得・Play の入口に触れず、S4-3b〜d の merge に依らない（§2.9）。S4-4c の答えは今ある上書きの Play の巻き戻しの前提にも効くので、早く取るほど S4-4b と S4-3c が前提にできる | S4-4a と S4-4c の Phase B は S4-3d の Phase D の後まで待つ。Phase A は凍結だけしておく |
| D-3（採用） | 延期中の `BUILDSYSTEM_STANDALONE_ENTRY` と `CONTENT_DIRECTORY_STARTUP` の再開の条件「S4-4 の Phase D の後」を、どの行の Phase D と読むか | S4-4b の Phase D | 起動・登録・寿命の契約を変えるのは製品の行 S4-4b で、spike は契約を変えない（§1 の対象外）。両文書の延期の理由は「S4-4 が変える契約と責務が重なる」なので、契約が固まる時点に合わせる | S4-4a か S4-4c の Phase D で再開できる読みになり、S4-4b が後から変える起動・登録の契約で、再開した 2 文書の A1 を作り直すことになりうる |
| D-4（採用） | §1 の目的・利用者の 2 欄の文言を認めるか（新規。A2 の前に owner の承認は無い） | 今の文言で認める | 目的は「実装の前に S4-4b の形を決められるようにする」で、program の行の gate（13 章が未測定のため禁止している load の後の登録）に結び付いており、利用者の操作を足さない。目的レビュー（A2）も初稿に無い保証・要らない物を挙げなかった | 文言を owner が直し、変えた 2 欄で目的レビューを 1 回やり直してから凍結する |

**決定済みの項目（担当が決めた。理由つき）**

- 測るのは Editor の Play だけ。Player での要求時解決は U10 で対象外で、Play の途中の登録を Player で使う製品の経路が無い。
- harness は S2-1（`a304963b`）の fixture・build・round の形を写し、probe の asmdef（`Tests/Spikes/OverlayProbes/`）は同じ path・同じ GUID で戻す。fixture には B にだけある root `SceneLate` を足す。要求の時点の install が足すのは、登録中の content に無い root を持つ directory だからである。判定の写像は写さずに書き直す（前例の既知の誤りを避ける）。
- 各 round を 3 つの process で行う（S4-0 と同じ。1 回の観測で答えない）。
- driver は検証の基盤の上に書く（program §9.1 の境界）。基盤の (a) の操作で足り、基盤を変えない。
- 判定 C の照合は offline 実行（§5）。高コスト証拠は無い（Player の build も人の観察も無く、測定の run は同じ head で取り直せる）。
- 全 EditMode 回帰を判定必須に含める（spike が test の制約の無い asmdef と、回帰に入る判定の単体 test を足すため）。

### 2.12 未決事項

- なし（D-1〜D-4 は 2026-11-29 に owner が推奨案で裁定した。§2.11）。

## 3. 責務マップ

新規の file は全て spike の code で、Phase D に消す（git 履歴に残し、実測の事実の「測り直し」から commit で指す）。既存の共有の file（`ScenarioDriver.Tests.ps1`）は消さず、本スライスが足した走査の列の 1 項目と専用の test だけを取り除く（file を古い版へ戻さない。他の行の変更を保つ）。製品の file は 0 件。新しい型の namespace は `OneStarMaker.Tests.Editor.Spikes.LateRegistration`（test の asmdef の root namespace の下。`-Filter` の名前と揃える）。戻す probe は `a304963b` の namespace と GUID のまま（fixture は GUID で引くので、変えると P1 の照合の前提が変わる）。製品の公開 API は足さない。例外は、content の component として build に入れるために public にする probe の `MonoBehaviour` 3 型で、spike の間だけある。

| file（新規。行数は予想） | 責務（1 文） | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 配置の理由 |
|---|---|---|---|---|---|---|---|
| `unity/Assets/OneStarMaker/Tests/Editor/Spikes/LateRegistration/LateFixture.cs`（約 320） | 固定 GUID の v1・v2 の fixture（S2-1 の fixture と `SceneLate`）を marker 付きで作り、消す | fixture の形 | 第 1 process の中だけ。終わりに消す | `UnityEditor`、probe の `.meta` の GUID | internal | 第 1 process（AC1） | Editor の asset 操作なので Editor の test の asmdef |
| `.../LateRegistration/LateBuilds.cs`（約 400） | 第 1 process: A と B の build と、棚卸し・layout の生の値の取得、digest、`first-facts` の書き込み | build の操作 | 外部 root の出力。Phase D で消す | `BuildPipeline`、`LateFixture`、`LateVerdict`（前提の判定） | internal、`[Test][Explicit]` 1 つ | AC1 | 同上 |
| `.../LateRegistration/LateRounds.cs`（約 750） | 5 種の round を 1 process 1 round で行い、生の値と log を record に書く（判定しない） | round の操作の列と観測の取得 | round の Play の中。cleanup で native の登録を全て解除し、自分で load した Scene の copy を unload する | `UnityContentDirectoryBackend`（internal。登録・root・解除・`Loadable`）、`ContentLoadManager.GetContentDirectories`・`SceneManager`（Unity の公開 API）、test framework | internal、`[UnityTest][Explicit]` 5 つ | AC2〜AC5・AC7 | Play の往復は test framework、登録は Runtime の native の口を無改変で使う |
| `.../LateRegistration/LateVerdict.cs`（約 550） | 生の値から、前提 P1〜P3・P5、確認点の「壊れた」（load の直後の値との比較）、Q1〜Q5・X・答え・未判定を決める補助の写像 | 判定の語 | 純粋な関数 | なし（Unity を使わない） | internal | AC6（前提と「壊れた」の判定も合成の値で test する） | 取得した値から決める判定は Unity の操作と独立に変わるので round と build の code から分け、Unity なしで test する |
| `.../LateRegistration/LateVerdictTests.cs`（約 350） | 合成の record で写像を固定する | 同上 | — | `LateVerdict` | test | 全 EditMode 回帰に入る | 同上 |
| `unity/Assets/OneStarMaker/Tests/Spikes/OverlayProbes/`（asmdef と probe 3 つ。`a304963b` から同じ path・GUID で戻す。約 60） | content の component の class を見分ける probe | なし（戻すだけ） | Phase D まで project にある | 参照 0 | public の `MonoBehaviour` 3 つ | AC1〜AC3 の P1 と class | probe は test の制約の無い asmdef でないと content の build の script に入らない（実測の事実 `:314`）。新しい asmdef は spike の間だけで、asmdef の参照は足さない |
| `tools/s44a-late-registration.ps1`（約 130） | 基盤の上の driver: `Builds`、15 の round、`Verdict` の case を `Invoke-ScenarioTests` で 1 つずつ走らせ、record を証拠に退避する | case の列 | run の root と外部 root（基盤が所有） | `Scenario.psm1` だけ | `-RunId`・`-Only`・`-DryRun` | AC9 | 既存の driver（`tools/s42-player-overlay.ps1`、`tools/s43a-local-origin.ps1`）と同じ置き場 |
| `tools/Harness/tests/ScenarioDriver.Tests.ps1`（今 459 行、+約 20） | 走査の列に driver を足し、`-DryRun` の case の順を確かめる | 基盤の境界の検査 | — | — | — | AC9 | 既存の driver の検査と同じ file |

- 行数の警報: `LateRounds.cs`（約 750）と `LateVerdict.cs`（約 550）が 500 行を超えうる。`LateRounds.cs` は **分けない。** 残る責務は「Unity の操作をして生の値と log を record に書く」で、操作の列・値の取得・JSONL の書き込み・log の購読は、同じ依存（Unity の Play と native の口）・同じ寿命（1 回の Play）・同じ test の方法（Unity の process での実行）を持つ。前提と「壊れた」の判定は値だけから決まり独立に変わるので `LateVerdict.cs` へ移した（A2 の G-1）。record と log の購読を別の具象型に分けるのは、round の code と別に直す必要が Phase B で出た時だけにする（interface・port は作らない）。`LateVerdict.cs` も **分けない**（判定の語の 1 つの変更理由で、純粋な関数だけ）。既存の共有の file `ScenarioDriver.Tests.ps1` は 459 → 約 479 行（約 4%）で警報に当たらない。
- 新しい公開 API: なし。asmdef の参照の追加: なし。新しい asmdef: probe の 1 つ（spike の間だけ）。状態の一覧の変更: なし（`SceneState` に触れない）。

## 4. 実装計画

- 変更対象: §3 の file。
- 順序:
  1. `a304963b` から S2-1 の harness を読み、probe の asmdef を同じ path・GUID で戻す。fixture・build・round の code を `LateRegistration/` に写し、名前と record の置き場（外部 root。driver が環境変数で渡す）を変え、fixture に `SceneLate` を足す。
  2. `LateVerdict` と `LateVerdictTests` を先に書く（AC6 の写像）。
  3. 5 種の round を書く。round は開始時に AC7 の条件を record に書き、満たさなければ止める。登録の一覧は `ContentLoadManager.GetContentDirectories()` で読み、Scene の copy は §2.2 の (l) のとおり round の code が 1 つずつ load して見分ける。
  4. driver を書き、走査の列に足し、`-DryRun` と offline test を通す。
  5. B の session で `LateVerdictTests` と、`Builds` と各 round を 1 回ずつ走らせて harness の成立を確かめる（判定の入力にしない）。
  6. 全 EditMode 回帰。
- Phase B から Phase A へ差し戻す条件: 製品の code・設定・asmdef の参照の変更が要る。round の操作の列を §2.2 から変えないと測れない（例: 後の登録の前に保持した物を離さないと B を登録できない）。判定の語（§2.1・§2.5）で Unity の挙動が読めない。
- 対象外を守る方法: 製品の file を開かない（`git diff --stat` が §3 の file だけ）。round は `UnityContentDirectoryBackend` を無改変で 2 つ持ち、`ContentDirectorySession`・`ContentRevisionGate`・`AssetManagement` を呼ばない。
- Phase D: harvest の後、spike の新規 file（§3）と、`ScenarioDriver.Tests.ps1` に本書が足した走査の列の 1 項目と専用の test と、本書を消す commit を切り、`git diff --stat <implementation base> <その commit>` が文書（実測の事実、13 章、program）だけであることを確かめる。

## 5. テストとレビュー計画

- 単体テスト: `LateVerdictTests`（AC6）。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.Editor.Spikes.LateRegistration.LateVerdictTests`。harness の確認は driver の `-Only <case>`。
- 判定必須テスト（GO 候補 head）: (1) driver の測定の run 1 回（`Builds`、15 の round、`Verdict`）。(2) `LateVerdictTests`。(3) 全 EditMode 回帰（AC10）。(4) `pwsh -NoProfile -File tools/Harness/tests/ScenarioDriver.Tests.ps1`（AC9）。(5) `pwsh -NoProfile -File tools/docs-audit.ps1` と `pwsh -NoProfile -File tools/contract-audit.ps1`。
- 全 EditMode 回帰の適用除外: なし
- 統合・Unity テスト: 上の (1) と (3)。
- 操作・実行時・目視条件の検証経路:
  - **担当:** 判定 C の実行担当（B の session ではない。B の session が取った record は判定の入力にしない）。
  - **環境・初期状態:** この PC。全ての Unity Editor を閉じる。検証用の checkout は基盤が `<主の worktree の親>\osm-v\s44a-X` に GO 候補 head で用意する（無ければ作る）。前の run の外部 root が残っていてもよい（run id で分かれる）。
  - **操作:** `pwsh tools/s44a-late-registration.ps1 -RunId <id>`（GO 候補 head の checkout で）。driver は `Builds`（`LateBuilds.FirstProcess`、`-ExpectedTotal 1`）→ 15 の round（`LateRounds.<round>$` を 1 つずつ、各 `-ExpectedTotal 1`）→ `Verdict`（`LateVerdictTests` と、record を読む補助の判定）の順に、それぞれ別の Unity process で走らせ、各 case の body は `Invoke-ScenarioTests` の戻りの後、基盤の失敗の有無に関わらず record を `evidence/<case>/<試行>/` へ退避し、step の Unity の終了コードの有無を scenario の行に書く。基盤の失敗で run が止まった時は、§2.5 の「試行の採否」で試行を採るか決め、`-Only <残りの case>`（採れない試行は同じ case）で続ける。Unity が XML を書いた後に終わらない（終了の stall）時と、測定の途中の hang（§2.5）の時は、`tools/Harness/README.md` の停止規則の確かめで止め、止めた時刻と record の最後の行の時刻を証拠に添え、基盤が checkout を隔離した時は `scenario-checkout.ps1 -Operation release` で戻してから続ける（隔離されなければそのまま続ける）。実行の担当は round の case の間、record の file の最後の書き込みの時刻を見て、10 分増えなければ hang として扱う。
  - **観測と合否:** run の root の `driver.jsonl`（`case-end` の `base` が `ok`）、各 case の `base/` の原出力（`git status`、step、XML）、`evidence/` の record。合否は §2.4 と §2.5 で、判定 C が record の観測の行から自分で読む。補助の判定の行は参考にする。
  - **保存と受け渡し:** run の root（`driver.jsonl`、`base/`、`evidence/`）を判定 C の evidence bundle に収め、C' の blind bundle は `review-evidence.md` の C' 用の構成に従い、同じ implementation base / head の完全 diff、所見を含まない Phase B の実装結果、凍結した本書（§0〜§5。§5.1 の A2 と外部計画レビューの指摘は除く）、run の root の生の結果（record・XML・step・`base/` の原出力）、機械検査の結果（全 EditMode 回帰の XML、`ScenarioDriver.Tests.ps1`、docs-audit、contract-audit）を入れる。発見 C・判定 C の所見と疑念候補は入れない。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: なし（基盤を通した `run-tests.ps1` の起動は S4-2 の driver と `scenario-editor-smoke.ps1` で実機で通した。`run-tests.ps1` の batch で `[UnityTest]` が Play に入る round は S2-1 と S4-0 の Editor の対照の形で通っている）。
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし
- 判定 C の照合 script の方式: **判定 C の offline 実行。** 判定 C の担当が、evidence bundle の record の複製に対して自分の環境で照合を書いて走らせる（資格情報・network に届かない環境。record は JSONL の file だけ）。期待値の導出の規則: 版・class の列と値・pixel は §2.1.1 の fixture の定義（`LateFixture` の定数ではなく本書から）、対照の期待は AC3（実測の事実の `:56-60`）、Q4 の上限は §2.1.1 の参照の図と §2.5 の規則、答えは §2.5 の Q2 の分類と判定の表。`review-evidence.md` の「判定 C の照合 script」のとおり、原記録へ当てる前に、A3 で期待値を凍結した合成 fixture で一度通す。合成 fixture は次の場合を持つ（record の形は Phase B の record の形に合わせて判定 C が作るが、期待する答えはここで凍結する。説明に無い所は S-1 と同じにし、外れは、説明に process の数が無ければその round の 3 つの process の全てに入れる。1 つだけに入れると印が付く）: (S-1) 全て期待どおりで Q2 が後勝ち → 答え 1。(S-2) C6 まで無傷で C4 が壊れ、C4 の読みで Error が出て、C7 は観測できた → 答え 2（T8。解除の開始の後の Error は添えるだけ。C7 は v1 のとおり）。(S-3) C6 まで無傷で途中の B の解除が例外を投げ、その後に Error が出て、C4・C7 は観測できなかった → 答え 2（T8。Q5 は解除できない、C4・C7 は「観測できなかった（B の解除の後）」で、無傷・正しいに数えない）。(S-4) C5 で既載の物が壊れた → 答え 3（Q1）。(S-5) B の登録の例外で、C1〜C3 と L3 の行が値「観測できなかった（B の登録の後）」を持つ → 答え 3（T1。Q1 の C1〜C3、Q2、Q3、Q4 は観測できなかったで、無傷・正しい・収まるにしない）。(S-6) B の登録の開始行の後で切れた → 答え 3（T2 の落ちた。切れ目の後の確認点の Q1・Q3・Q4 は観測できなかったで、肯定にしない）。(S-7) B の登録の開始行より前で切れ、1 回の取り直しも同じ所で切れた → 未判定（U3）。(S-8) 対照の K1 で `EditedTex` が A の id から v1 → 未判定。(S-9) Q2 の (ii) と (v) の組 → それぞれ既載が返る・要求で分かれる（答えの番号は他の問で決まる）。(S-10) 終了行があり C2 の行が欠けた → 未判定。(S-11) `LateKeep` の 2 つの process が Q2 (iv) 後勝ち、1 つが (v) 要求で分かれる、他は S-1 と同じ → 答え 1 に印「process の間で観測が違う」。(S-12) C6 まで無傷で C4 が壊れ、C7 の再 load の `SceneEdit` の `ProbeBoth` の位置が Missing → 答え 2（C7 の外れも Q5 の中で読み、Q3 に入れない）。(S-13) C6 まで無傷で C4 が壊れ、`LateKeep` の C2 で `SceneLate` の `ProbeOverlayOnly` の位置が Missing → 答え 3（T5。最も悪い外れ）。(S-14) 途中の B の解除は例外を投げず、解除の後の登録の一覧に B の handle が残る → 答え 2（T8 の解除できない）。(S-15) Play の回数が 2 の record → 未判定（U1）。(S-16) 終了行が無く、止める直前の 60 秒に行が増えていた → 採らずに 1 回取り直し、取り直しも同じなら未判定（U4）。(S-17) B の登録の例外の後、C1〜C3 と L3 の行が値「観測できなかった」でなく行ごと無い、終了行あり → 未判定（U2。S-5 は同じ失敗でこれらの行を値つきで持つ形）。(S-18) `LateDrop` で Q5 が無傷、最後の A の解除が失敗 → 答え 3（T1）。(S-19) `LateDrop` で C6 まで無傷、C4 が壊れ、C7 の load し直しの最中に process が落ちた → 答え 3（T2。1 つの record の中の後の悪い外れ）。(S-20) 終了行があり、操作の失敗の行が無いのに、C2 の行が値「観測できなかった」を持つ → 未判定（U2。先行する失敗の無い「観測できなかった」は未知の値）。(S-21) `LateDrop` で C4 まで無傷、C7 の A の id の `SceneEdit` が v2（class と値は v2 として正しい）、他は S-1 と同じ → 答え 2（T8 の A だけに戻らない。答え 1 にしない）。(S-22) S-21 で、C7 の `SceneEdit` は v1 のとおりで、`EditedTex` がどの版でもない pixel → 答え 2。(S-23) S-21 で、C7 の `SceneEdit` の load が例外 → 答え 2（T1 に入れない）。(S-24) 途中の B の解除は例外なく B の handle も消えたが、解除の後の一覧に A の handle が無い → 答え 2。(S-25) `LateKeep` の終わりの B → A の解除が例外なく終わったが、解除の後の一覧が 1 件 → 答え 3（T1）。(S-26) `LateKeep` の C0 で `SceneKeep` の `EditedMat` の `mainTexture` の pixel が v1 でない（以後は変わらず、他は S-1 と同じ）→ 未判定（U1）。(S-27) `LateKeep` の L3 の `SceneLate` の class と値は正しいが、`EditedMat` の `mainTexture` が v1 の pixel で、既載の v1 の `EditedTex` と別の `EntityId` → 答え 3（T5）。(S-28) S-27 で `mainTexture` が既載の v1 の `EditedTex` と同じ `EntityId` → 答え 1、Q3 に「参照が既載に解決」を添え、写しの表の「Q2 に既載が返る」の行に当たる。(S-29) `LateKeep` の L3 で A の id から載せた `SceneEdit` の copy の `ProbeBoth` の位置が Missing → 答え 3（T5）。(S-30) `LateKeep` の L3 の B の id の `SceneEdit` の `LoadSceneAsync` が例外なく完了したが、Scene の新しい copy が 0 件 → 答え 3（T1 の新しい copy が出ない）。(S-31) 同じ要求で新しい copy が 2 件 → 未判定（U2）。S-13 は record をまたぐ最も悪い答えの場合である。この 31 件の場合と期待する答えの表は、A3 の凍結の時に進行役が機械向けの形にして Phase A snapshot に収める（§0）。B の `LateVerdictTests` の fixture は判定 C の合成 fixture に使い回さない。
- 機械検査: `tools/docs-audit.ps1`、`tools/contract-audit.ps1`（`#nullable enable`、`record` の禁止、path 予算）、`ScenarioDriver.Tests.ps1` の走査。
- A0/A1 主担当・モデル・ベンダー: Claude Code の subagent（Anthropic、Claude Opus 5.5）。行の境界と制約の決定・A3 の統合の確認は進行役の session（Anthropic、Claude Fable 5.2）。
- C' 用に予約した担当・モデル・ベンダー: OpenAI の Codex CLI の新しい session（C' の開始の時に使えれば。Phase A の A2 と外部計画レビュー 1 件目に関わっていない model・session にする）。使えなければ Anthropic の新しい session（Phase A〜C に関わっていない session）。xAI の Grok（cursor-agent）は 2026-12-05 以降に使えないので予約しない（2026-11-29 に予約を改めた。前の予約は Grok だった）。Google の系列は使えない。
- 独立性の強化条件を満たせない場合の理由: Phase A に Anthropic（主担当・統合・外部計画レビュー 2〜3 巡）と OpenAI（A2 の 3 件、外部計画レビュー 1 件目）を使い、C' の時点で使える系列はこの 2 つだけになる見込み。C' はどちらでも `独立性制約あり` と記録し、理由と残存リスク（Phase A に関わった系列の見落としを共有しうる）を §8 に書き、採否は owner が決める。

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビューごとの観点・担当・モデル・ベンダー、入力版（3 件とも新しい session で、互いの指摘を見せていない。2026-11-28）:
  - 目的レビュー（P）: OpenAI の Codex CLI、`gpt-5.6-luna`、effort `medium`、空の directory。入力は §1 の目的と利用者の欄の原文だけ（sha256 `9ddab2a872615b7392143d2d75c2ef47cbc7f0f2800f1af1ad1ef0e7f4282000`）。
  - アーキテクチャゲート（G）: OpenAI の Codex CLI、`gpt-6-astra`、effort `high`（risk `high`）。固定 base `3b79733b5c43ac0a9ef71393d6df831b5c1fe415` の clean な detached checkout と、A1 初稿の copy（sha256 `4bbf301eee6568f404aee7d3f901b9606b551c046ae79f84104275a1542d842f`）。
  - 不変条件・受け入れ条件・検証経路（V）: OpenAI の Codex CLI、`gpt-5.6-luna`、effort `medium`。入力は G と同じ。
- 指摘と採否:

| ID | 重さ（担当の申告） | 要旨 | 採否 | 理由と反映 |
|---|---|---|---|---|
| P（問い 1・2） | — | 保証すべき物（A の保持、後の要求の版と実体、B の物の class、実装前に決められる証拠）と、作らない物（利用者の操作、Play の途中に足す実装、汎用の解除機構、結果から決める規則の先取り） | 採用（変更なし） | 初稿の §1〜§2.5 と一致した。初稿に無い保証、初稿が作る要らない物の指摘は無かった。目的・利用者の文言を問う指摘も無い |
| G-1 | 要修正 | `LateBuilds`・`LateRounds` に、値から決まる判定（前提、壊れた）が混ざり、非分割の根拠が弱い | 採用（一部） | 前提 P1〜P5 と「壊れた」の判定を `LateVerdict` の純粋な関数へ移し、round と build は操作と生の値の取得だけにした（§3、AC1、AC6）。record と log の購読を別の型に分けるのは、要る時だけにした（同じ依存・寿命・test の方法なので） |
| G-2 | 要修正 | 同じ Scene の id の copy を要求ごとに誰が見分け、所有するかが無い（製品の backend は `GetSceneByLoadableSceneId` で引く） | 採用 | Scene は round の code が 1 つずつ load し、`Scene.handle` の一覧の差で copy を決めて保持・unload し、差が 1 つでなければ未判定にした。unload した copy は確認点から外す（§2.2 の (l)、§3、§4） |
| G-3 | 要修正 | Phase D で「§3 の全てを消す」と、共有の `ScenarioDriver.Tests.ps1` が両立しない | 採用 | 新規 file は消し、共有の file は本書が足した 1 項目と専用の test だけを取り除くと書いた（§3、§4） |
| G-4 | 提案 | namespace の理由、public の probe と「公開 API なし」の関係、共有の file の増分の警報 | 採用 | §3 の冒頭と行数の警報、§2.10 に書いた |
| V-1 | 阻害 | P0 と登録の一覧の件数を読む API が計画に無い（製品の backend は一覧を返さない） | 採用 | round の code が `ContentLoadManager.GetContentDirectories()` を直接呼ぶと書いた（§2.2 の (d)、§3、§4）。test の asmdef は既に `Unity.Loading` を使う前例（S2-1）があり、asmdef の参照は足さない |
| V-2 | 要修正 | Q4 の上限が余計な複製を見逃し、対照と同じ誤りも見逃す | 採用（一部） | 各 `EntityId` を record の load の経路に対応付け、対応付けられない物があれば「超える」にし、上限は fixture の参照の図から導くと書いた（§2.5）。後の登録の正確な数は問いの答えなので完全一致にはしない。対照（AC3）は今も完全一致で見る |
| V-3 | 要修正 | AC10 の「failed 0」と既知の受容 (1) が両立しない | 採用 | (1) に当たる failure の条件（message の 3 語）を書き、それを除いた failed が 0、spike の test は受容しない、と書いた（AC10）。(2) は `step.json` の話で XML の合否に関わらない |
| V-4 | 要修正 | 終了行のある record で観測の行が欠けた・重複した・順が逆の時に、既定値で肯定に落ちる道 | 採用 | AC6 に、その record を未判定にし、問ごとに合成の record で固定すると書いた |
| V（N3 の補足） | — | fixture の folder を消せない時の止まり方 | 採用 | AC1 に、test の失敗と基盤の隔離で後続の round を走らせないと書いた |

- A3 統合担当・モデル・採否: Claude Code の subagent（Anthropic、Claude Opus 5.5）が上の表のとおり統合した。採否の確認は進行役の session（Anthropic、Claude Fable 5.2）と owner。目的・利用者の 2 欄は変えていないので、目的レビューのやり直しは要らない。V-1・V-2・G-2 は受け入れ条件と責務マップを変えたが、指摘した観点の中の直しで新しい設計判断を足していないので、A2 の再レビューは行わない（外部計画レビューで確かめる）。

**外部計画レビュー（1 件目）**

- 担当: OpenAI の Codex CLI、`gpt-6-astra`、effort `high`、A2 とは別の新しい session（2026-11-28）。入力は Draft PR #220 の commit `3a42402b` の統合案と、base `3b79733b` の checkout。
- 指摘と採否（7 件とも採用）:

| ID | 重さ（担当の申告） | 要旨 | 採否 | 理由と反映 |
|---|---|---|---|---|
| X-1 | 阻害 | `LateDrop` に B の load の後と B の解除の直前の確認点が無く、解除の前の破損（`SceneLate` の unload による等）を Q5 に入れて答え 2 にできる | 採用 | `LateDrop` に C5（B の load の後）と C6（B から載せた物を離した後・解除の直前）を足し、Q1 を B の解除より前の全ての確認点に広げ、Q5 は C6 まで無傷の時だけ読むことにした（§2.2、AC5、§2.5 の Q1・Q5） |
| X-2 | 阻害 | `LateDrop` の途中の B の解除の失敗が、答え 2 と「答えにできる失敗」（答え 3）の両方に入る | 採用 | 途中の解除の失敗を Q5 の「解除できない」（答え 2）にして (A) から除き、解除の最中に切れた record は答え 3（落ちた）、後始末の成否は答えに使わない、record の上で最も早い外れで答えを決める、と書き、AC6 と判定 C の合成 fixture（S-3・S-4）で固定した（§2.5、AC6、§5） |
| X-3 | 阻害 | Q2 の分類が重なり（A→既載 v1・B→v2、B→既載 v1）、原因の断定も混ざる | 採用 | 要求ごとの値（root、成否、版、既載と同じか）を独立に記録し、(i)〜(v) の順で 1 つに決める分類に改め、「root で分かれる」を観測の名前「要求で分かれる」にして原因は推測として分けた。S4-4b への写しの表も直した（§2.5） |
| X-4 | 阻害 | XML の無い中断を答え 3 に採る経路が基盤の失敗（実行件数の不一致）と衝突し、測定の途中の hang の止め方が無い | 採用 | 基盤は変えず、record を基盤の失敗の後も退避すること、採れる中断の条件（基盤の失敗が件数か XML の欠けだけ・Unity の終了を確かめた・record が条件を満たす）、採れない試行の取り直し、最初の採れる試行を選び直さないこと、測定の途中の hang の検出（10 分）と止め方を、終了の stall と分けて書いた（§2.5、§5 の操作） |
| X-5 | 阻害 | 期待値を本書から導くと書くのに、fixture の component の列・値・色・参照の図が本文に無い。合成 fixture の期待値も凍結されていない | 採用 | §2.1.1 に fixture の定義（asset、色と大きさ、component の列、probe の値、root の entry、参照の図。`SceneLate` を含む）を足した。判定 C の合成 fixture の 11 件の場合と期待する答えを §5 に書き、A3 の凍結の時に Phase A snapshot に収めることにした（§0、§5） |
| X-6 | 要修正 | `Control` の操作に B の id の `SceneEdit` の要求が無く、`SceneLate` の後の確認点では AC3 の計数を実測と同じ保持の集合で見られない | 採用 | `Control` を K1（実測と同じ保持の集合での版と計数）→ K2（B の id の `SceneEdit`）→ K3（`SceneLate`）→ K4（寿命）に分け、AC3 をそれに合わせた（§2.2、AC3） |
| X-7 | 要修正 | C' の blind bundle に完全 diff・凍結した仕様・機械検査が無い | 採用 | `review-evidence.md` の C' 用の構成に合わせ、完全 diff、所見を含まない実装結果、凍結した本書（指摘の記録を除く）、生の結果、機械検査を入れると書いた（§5） |

- A2 の観点の再レビュー: 行わない。X-1〜X-6 は V の観点（不変条件・受け入れ条件・判定・検証経路）の受け入れ条件と判定の語を変えたが、どれも指摘した反例を塞ぐ直しで、問い・round の種類・責務マップ・依存・公開面は変えていない（G の観点に当たる変更は無い）。同じ観点の確かめは、外部計画レビューの次の巡で行う。目的・利用者の 2 欄は変えていない。

**外部計画レビュー（2 巡目）**

- 担当: Anthropic の Claude Opus 5.5、新しい session（2026-11-29）。入力は commit `3a42402b..ef61bfb1` の修正差分と修正後の本書。範囲は修正差分。1 巡目の解消の状態は、X-1・X-3・X-5・X-6・X-7 が解消、X-2・X-4 が一部（下の Y-1〜Y-3）。
- 指摘と採否（5 件とも採用）:

| ID | 重さ（担当の申告） | 要旨 | 採否 | 理由と反映 |
|---|---|---|---|---|
| Y-1 | 阻害 | 止めた試行は隔離されると書きつつ、隔離した試行を採らない規則があり、「終わらない」と終了 stall の試行が採れない（取り直しで否定が肯定へ落ちる）。基盤は終了コードがあれば隔離しない | 採用 | 試行の採否を基盤の記録の値（`case-end` の失敗の文、`terminationConfirmed`、`quarantine` の `reason`）で書き直し、止めた記録のある `termination-unconfirmed` の隔離と、XML と終了行のある終了 stall の試行を採ると明記し、「どちらも隔離する」を「隔離された時は」に直した（§2.5 の判定定義、§5 の操作） |
| Y-2 | 阻害 | 答え 2 の合成の場合（S-2・S-3）が、X と「観測できなかった」の規則で答え 3 にも読める | 採用 | X の数える段を `LateDrop` の途中の B の解除の開始の前まで（Q5 が無傷なら終了行まで）にし、Q3 の C7 は Q5 が無傷の時だけ入れると決め、S-2・S-3 に解除の後の Error と C7 の観測の有無を入れて期待を固定した（§2.5 の Q3・X、§5） |
| Y-3 | 阻害 | 「最も早い外れで決める」が答え 3 の定義と矛盾し、後の悪い外れを答え 2 に落とす | 採用 | 優先の規則を消し、答えは record の全ての外れの中で最も悪い物で決め、C6 まで無傷かは Q1 と Q5 の振り分けだけに使うと書いた。破る順序を S-12・S-13 に足した（§2.5 の判定の表、§5） |
| Y-4 | 要修正 | AC5 の不合格の読みの例が C5 の時点に `SceneLate` の unload を置いている | 採用 | C6 に直した（AC5） |
| Y-5 | 提案 | S-11 の期待が値で凍結されておらず、「解除できない」の handle が残る型が未固定 | 採用 | S-11 を値で固定し、handle が残る型を S-14 に足した。あわせて U1・U4 の場合を S-15・S-16 に足した（§5） |

- 判定の規則の書き方: 直しが重なったので、答えの規則を §2.5 の 1 つの判定の表（record の状態 → 答え）にまとめ、旧「答えにできる失敗」「失敗の箇所の優先」の文を消した。AC6 と他の節は表の行を参照するだけにした（同じ規則を 2 か所に書かない）。
- A2 の観点の再レビュー: 行わない。判定の語と検証経路（V の観点）の直しで、問い・round の種類・責務マップ・依存・公開面は変えていない。目的・利用者の 2 欄は変えていない。
- あわせて、owner の指示で §2.11 の裁定待ちの表を「何を決めるか / 推奨案 / 理由 / 認めない時にどうなるか」の欄に書き直した（項目は D-1〜D-4 のまま）。

**外部計画レビュー（3 巡目。最終の確かめ）**

- 担当: Anthropic の Claude Opus 5.5 の新しい session（2026-11-29）。入力は commit `ef61bfb1..6b9662d1` の差分と、それが触れた節。2 巡目の Y-1〜Y-5 は全て解消と読まれた。
- 指摘と採否（4 件とも採用）:

| ID | 重さ（担当の申告） | 要旨 | 採否 | 理由と反映 |
|---|---|---|---|---|
| Z-1 | 阻害 | U2（必須の行の欠け）が T より先に読まれ、操作の失敗で書けなかった確認点の行が欠けると、否定の答えが未判定に落ちる | 採用 | 操作の失敗の後の確認点・要求の行は値「観測できなかった（どの操作の後か）」で省かずに書き、その値は U2 の欠け・未知の値に当たらないと書いた。行ごと無い形を S-17 に足した（§2.5 の判定の表と表の下、§5） |
| Z-2 | 要修正 | 旧文を消して「`LateDrop` の後始末」が未定義になり、C7 の load し直しと最後の A の解除の失敗が T1 に入るか決まらない（Q5 が無傷で最後の解除が失敗すると答え 1 に落ちうる） | 採用 | T1 の除外を名指し（途中の B の解除そのものと、Q5 が無傷でない時のそれより後の操作）にし、Q5 が無傷の時は C7 の load し直しと最後の A の解除も T1 に入れ、「後始末」の語を表から消した。S-18 を足した（§2.5、§5） |
| Z-3 | 要修正 | U3・U4 を未判定とする表と、U3・U4 の試行を取り直す採否の規則が同じ record に 2 つの扱いを与え、取り直しの上限も無い | 採用 | U3・U4 の答えの欄と採否の (c) を「採らずに 1 回だけ取り直し、取り直しも U3 か U4 ならその round を未判定として B へ戻す」に揃えた（§2.5、§5 の S-16） |
| Z-4 | 提案 | T8 の括弧が別の record（`LateKeep`）を条件にしている。S-13 は record をまたぐ場合で、1 つの record の中の後の悪い外れの場合が無い | 採用 | 1〜2 行の直しなので採った。T8 の答えを「2」だけにし（`LateKeep` の終わりの解除はその record の T1 が扱う）、1 つの record の中の場合を S-19 に足した（§2.5、§5） |

- この反映の後の確かめは未実施（3 巡目が最後の巡で、再レビューはしない）。A2 の観点の再レビューも行わない（判定の語の直しで、問い・round・責務マップ・依存・公開面は変えていない）。目的・利用者の 2 欄と裁定待ちの表は変えていない。

**横断計画レビュー（対象 head `0efee31d`）**

- 担当: owner が Draft PR #220 に載せた横断計画レビュー（2026-11-29。program の S4-3b〜d の PR #221〜#223 と並べて読んだもの。Unity は未実行）。判定は「補正の上で先行実施を推奨」で、D-1〜D-4 は全て承認を推奨（特に D-2）。
- A3 の統合: Claude Code の session（Anthropic、Claude Opus 5.5）が、owner の指示で A3 を引き継いで反映した（2026-11-29）。
- 指摘と採否（5 件とも採用）:

| ID | 重さ（担当の申告） | 要旨 | 採否 | 理由と反映 |
|---|---|---|---|---|
| H-1（P1） | 補正 | 本書の fixture は id と型が衝突する条件なので、答え 3 が出ても、衝突しない directory の後の登録まで不可能とは言えない。写しの表は Q3 以外の答え 3 で途中の登録をやめる方向になっている。要求の時点に別の領域を足す用途と、上書きの版の衝突を同一視しない | 採用 | 主の round と判定は変えず、成果の範囲に衝突する条件であることと別の領域の用途へ広げないことを書き（§2.2）、写しの表の「3（それ以外）」を「id か型が重なる directory を途中に登録しない」に狭め、重ならない directory の追加の実測の要否を owner が結果から裁定すると書いた（§2.5 の写し、§2.7 に所有なしの行） |
| H-2（P2 の 1） | 補正 | T2 の hang を答え 3 にするのはよいが、native の API の中の停止と harness の待ちの不備を区別できる観測を残し、原因不明なら「この手順で成立しなかった」と書き、Unity の一般の制約と断定しない | 採用 | T2 の record に止まった所（native の呼び出しの中 / harness の待ちか確認点の読みの中 / 区別できない）と止めた記録・log の最後の行を添えると書き、写しの表に「T2 だけ」の行（この手順で成立しなかったと記録し、native の中でない時は owner が取り直しか調査を裁定する。13 章と実測の事実に一般の制約として書かない）を足した（§2.5）。答えの番号は変えない（否定の結果を未判定に落とさない (h) を保つ） |
| H-3（P2 の 2） | 補正 | 「観測できなかった」が Q1・Q3・Q4 の肯定を生まないことを、B の補助の判定に依らない判定 C の合成 fixture でも確かめ、観測できない原因に先行する失敗の記録があることを照合する | 採用 | U2 に、先行する操作の失敗の行が無いのに「観測できなかった」を持つ行は未知の値と書き、判定 C の合成 fixture の S-3・S-5・S-6 の期待に Q ごとの「観測できなかった」（肯定にしない）を足し、先行する失敗の無い場合を S-20 に足した（§2.5 の U2、§5。場合は 20 件） |
| H-4（P2 の 3） | 補正 | native の登録の成功は、製品の resolver・SceneSystem・`AssetManagement` の identity・所有・lease の成立とは別の証明。S4-4c の実測と合わせて S4-4b の設計・凍結の条件にする。取得の途中の reload（#221・#223）と登録の寿命を混同しない | 採用 | 写しの表の前置きに、製品の口の証明でないこと、S4-4a と S4-4c の答えを合わせて S4-4b の A1 の設計と凍結の条件にすること、13 章の禁止を S4-4b の製品の経路の確かめまで残すことを書いた（§2.5）。取得の途中の reload を S4-3c の行として §2.7 に足し、S4-4c と分けた |
| H-5（P2 の 4） | 補正 | program の共通の更新が #221〜#223 と重なるので、merge の時に移送と開始条件の欠けを確かめる | 採用 | §2.9 に、後に merge する側が先に入った行の移送と開始条件の欠けを確かめてから merge すると書いた |

- A2 の観点の再レビュー: 行わない。H-1〜H-5 は成果の範囲の明記、写しの表（判定ではない）、§2.7・§2.9 の移送と運用、U2 の読みと合成 fixture の追加で、問い・round の種類・責務マップ・依存・公開面・主の判定の答えの番号は変えていない。H-3 の U2 の直しは否定・観測できなかった物を肯定へ落とす道を塞ぐ向きだけである。目的・利用者の 2 欄と裁定待ちの表は変えていない。この反映の後の外部の確かめは行っていない。

**個別計画レビュー（対象 head `25582678`）**

- 担当: owner が Draft PR #220 に載せた個別計画レビュー（2026-11-29。Unity は未実行）。判定は「P1 の 3 件を解消してから A3 の凍結を推奨」。分割と D-1〜D-4 の裁定を開き直す必要は無く、H-1〜H-5 の反映も確かめたとした。
- A3 の統合: 横断計画レビューと同じ Claude Code の session（Anthropic、Claude Opus 5.5）。
- 指摘と採否（5 件とも採用）:

| ID | 重さ（担当の申告） | 要旨 | 採否 | 理由と反映 |
|---|---|---|---|---|
| I-1（P1-1） | P1 | 途中の解除の後の C7 で、A の root から load し直した物が v2（B の版）でも、どの T にも当たらず答え 1 になりうる。B の解除の後に A の handle が残ること、終わりの解除の後の一覧が 0 件であることも判定の条件でない。C7 の失敗の分類は owner が選ぶ | 採用 | Q5 に **A だけに戻らない**（解除の後の一覧に A の handle が無い・`BuildIdentity` が違う、または C7 が `AloneA` の期待（v1 の版・class・値・参照の内容・pixel）にならない: load の失敗、v2、どの版でもない、中身の違い）を足し、T8 の答え 2 にした。C7 の load し直しを T1 から外し、Q3 の対象からも外した（C7 は Q5 だけが読む）。終わりの解除の後の一覧が 0 件でない時は T1 の解除の失敗にした。S-21〜S-25 を足した（§2.5、AC5、§5）。C7 の失敗の分類は担当が答え 2 に決めた。後の登録そのものは `LateKeep` が別に答えを持ち（その外れは T1〜T7 の 3 で、6 つの record の最も悪い答えに効く）、C7 の外れは途中の解除の後に起きる外れなので、「外すのは終わりだけ」に当たる。owner は凍結の時に変えられる |
| I-2（P1-2） | P1 | 主の round の C0 の初期値を fixture と照合していない。B の登録の後に新しく載せた物の参照の内容（`mainTexture` の pixel 等）の誤りを落とす T が無い。Q4 の数は参照の正しさの代わりにならない。L3 で A の root から載せた `SceneEdit` の class が Q3 の対象に無い | 採用 | 主の round の C0 が fixture の定義（`AloneA` の期待）と違えば U1 にした。Q3 を「新しく載せた物の中身」に広げ、B の登録の後に新しく載せた全ての物（A の root の要求を含む）を、**実際に載った版**から導く class・値・`sharedMaterials`・`shader`・`mainTexture` の pixel で読むことにした（S2-1 の教訓どおり要求元の版を期待にしない）。参照の版の違いのうち、既載の v1 と同じ `EntityId` に解決した物は「参照が既載に解決」として Q2 の既載が返ると同じ扱い（答えの番号を変えず、写しの表で owner へ返す）にし、それ以外の違いは誤り（T5 の 3）にした。この分け方も担当が決めた（Q2 の (ii) と同じ現象を参照の側で見た物なので、要求の側と同じ扱いにそろえる）。Q4 に、数は Q3 の代わりにしないと書いた。S-26〜S-29 を足した（§2.5、AC4、§5） |
| I-3（P1-3） | P1 | (l) で Scene の差が 1 つでなければ一律に未判定にすると、B の登録の後に新しい copy が出ないという否定の結果まで未判定に落ちる（N2・(h) に反する）。T1 の load の失敗との境界も曖昧 | 採用 | 呼び出しの成否・例外・前後の Scene の一覧（handle・名前・`isLoaded`・root の名前）を生で残すことにした。例外なく完了して差が 0 件なら「新しい copy が出ない」として主の round では T1（答え 3）、単独の基準と対照では U1 にした（観測の方法が成り立つことは `AloneA` の load し直しと `Control` の K2 が先に確かめる）。差が 2 件以上は帰属できないので U2 にした。S-30・S-31 を足した。汎用の Scene の同定の仕組みは足さない（§2.2 の (l)、§2.5 の T1・U2、§5） |
| I-4（P2-1） | P2 | L3 は A → B の固定の順で、「要求で分かれる」を root の選び方による挙動とまでは言えない。渡した id の値と順を保存し、Q2 を固定の順での観測と書く。Q4 の対応付けで、どちらの directory の file が読まれたかを断定しない | 採用 | AC4 に要求ごとに渡した id の値と順を足し、Q2 に「この固定の順での観測」で順や root の選び方が結果を決めたとは言わないこと、逆の順を測るかは結果を見て owner が決めることを書いた。Q4 に、どちらの directory の file が読まれたかは言わないと書いた。round は増やさない（§2.4、§2.5） |
| I-5（P2-2） | P2 | AC3 の「AC2 と同じ成立」が各物 1 の数まで引き継ぐように読め、K1 の 2 件と衝突する。AC10 の既知の受容が 3 語の一致だけだと、別の所の新しい failure を免除しうる | 採用 | AC3 が AC2 から引き継ぐ物（終了行・操作の成功・Error 0・fixture の値・process の間の一致）を名指しし、数と版は AC3 の期待で読むと書いた。AC10 の (1) を、S5-0 の再試行の上限を超えた時の文言（`The staging directory could not be moved after` と `Last failure:`・`Access to the path`・`is denied`）と、stack trace が `ContentStagingMove.Move` を通り、それを `BuildContentCoordinator` か `ContentTransportPublisher` が呼んだ物だけに限り、該当行を記録に挙げることにした（`ContentStagingMove.cs:89-91`）。再試行を通らない `Directory.Move` の失敗は受容しない |

- A2 の観点の再レビュー: 行わない。I-1〜I-5 は判定の表（Q3・Q5・T1・T5・T8・U1・U2）と受け入れ条件の記録の項目、(l) の読み方、合成 fixture（31 件）の直しで、問い・round の種類と操作の列・責務マップ・依存・公開面は変えていない。どれも、誤った版・観測できない結果・否定の結果を肯定や未判定に落とす道を塞ぐ向きの直しである。目的・利用者の 2 欄と §2.11 の裁定は変えていない。この反映の後の外部の確かめは行っていない。

**判定 C の照合の試行（凍結の前、2026-11-29）**

- 目的: 判定 C が凍結の後に書く offline の照合を凍結の前に一度書き、本書の文章だけから §5 の合成 fixture の期待する答えを一意に導けるかを確かめる。
- 担当: Claude Code の新しい subagent（Anthropic、Claude Opus 5.5。A3 の統合をした session が起こし、この会話もレビューの記録も渡していない。`独立性制約あり`（A3 の統合と同じ model））。入力は本書の固定 copy（C' の予約を改めた後、この試行の直しの前の版。sha256 `27f80c324c9ae0e294cf101639890f2474e9c40e0680c22ace41939468450ccb`）の §2.1〜§2.5 と §5 の照合の方式の段落だけ（§5.1、repo の他の file、git、PR は読ませていない）。Unity は使わない。script と合成の record は session の作業 folder に置き、git にも Phase A snapshot にも入れていない（判定 C は自分で書き直す）。
- 方法: 担当が §2 から record の形を決め、期待値を §2.1.1・§2.4・§2.5 から導く照合を Python で書き（§5 の期待する答えを code に書き込まない）、S-1〜S-31 の合成の record を 15 の round の分まで作って走らせ、§5 の期待と比べた。
- 結果: **31 件全てが §5 の期待と一致した**（S-16 の取り直しが正常な変種と、外れを 1 つの process だけに入れた変種でも答えの番号は同じ）。ただし一致は担当が選んだ読みに依った。読み方を選んだ所は 20 か所で、そのうち別の読みなら答えが変わる所は 3 か所（S-23、S-7、外れを入れる process の数による印）だった。
- 反映（どれも曖昧さを除く直しで、意図した読みを本文に書いた。答えの番号の期待、問い・round・責務マップは変えていない）:
  - U2 の「先行する失敗」に、T1 から除いた C7 の load し直しの失敗を入れた（S-23 が未判定に読める道を閉じた）。失敗した load の行は失敗の値を持つ結果の行として読む。必須の行に各操作の結果の行と Q3 の参照の内容を入れ、Scene の差が 2 件以上は終了行の有無に依らず U2 とした。
  - S-7 を「1 回の取り直しも同じ所で切れた」と書き、合成の場合の外れは説明に無ければ 3 つの process 全てに入れると書いた（印の読み違いを除く）。
  - Q4 の上限の一般の文（directory と版の組の数）が `EditedTex` の明示の 3 と食い違ったので、明示の列を正とし、`EditedTex` の 2 つの v1 の経路を別に数えると書いた。
  - §2.1.1 の pixel の各成分は 256 の余り（`a304963b` の `OverlayFixture.Pattern` の `(byte)` の変換を確かめた）、sha256 の並びは `GetPixels32` の順（index は y×幅+x、y=0 は最下行）と書いた。
  - U1 の `BuildIdentity` の照合は登録の直後の handle だけで、途中の B の解除の後の一覧は Q5 が読むと書いた。T1 の除外を「Q5 が無傷でない時の、途中の B の解除より後の全ての操作」にし、§2.2 に無い「B の解除の再試行」の語を消した。X の数える段の Q5 が無傷でない時と終了行が無い時、Q3 の texture の読み、Q2 の要求が観測できなかった時、U4 が止めた記録のある record だけに当たること、L5 の unload が L0 の copy を含むこと、「unload と load し直し」の順と比べる相手、`Control` の保持の集合はこの列を正とすること、AC2 の実体の数（載せていない物は 0）を書いた。
  - 直さなかった所: P1 の照合を担当が layout の名前だけで簡略化した所（AC1 は GUID との結び付けを求めており、本文は曖昧でない）。確認点の読みの前後の行を担当が 1 行にまとめた所（§2.5 の T2 の段落が前後に書くと決めている）。
- 試行で確かめられなかった所: 担当の generator と照合は round の操作の列の写しを共有し、pixel の読みも同じ実装だったので、§2.2 の写し誤りと pixel の解釈の誤りはこの試行では見つけられない（判定 C は Phase B の実際の record に当てる）。上の直しの後の版で照合をやり直してはいない。

## 6. Phase B 実装結果

- 実装: §3 の file を §4 の順で書いた。
  - probe の asmdef（`Tests/Spikes/OverlayProbes/`。folder の `.meta` を含め `a304963b` と同じ path・GUID・中身）と、`Tests/Spikes.meta`・`Tests/Editor/Spikes.meta`（同じく `a304963b` から）を戻した。
  - `LateFixture.cs`（304 行）: `a304963b` の fixture に `SceneLate`（`ApplyV2` で作る。B にだけ入る）を足した。folder・固定 GUID の規則・shader の名前・marker は `a304963b` と同じ。
  - `LateBuilds.cs`（493 行）: 第 1 process（`[Test][Explicit]`）、外部 root と process ごとの JSONL の record（`LateRun`。driver が環境変数 `S44A_ROOT`・`S44A_RUN_ID`・`S44A_PROCESS` で渡す）、log の捕捉、process の前後の比較と後始末。
  - `LateRounds.cs`（696 行）: 5 種の round（`[UnityTest][Explicit]`、Timeout 30 分）。操作の列は `LateExpected.Script` をそのまま実行し、生の値（load した直後と各確認点の snapshot、Scene の一覧の前後、登録の一覧、log）を書く。最初の操作の失敗の後は操作をせず、以後の観測の行を「観測できなかった（その操作の後）」で書く。
  - `LateVerdict.cs`（1,293 行）: record の JSON の読み書き、§2.1.1 の fixture の定義、round の操作の列、前提 P1〜P3・P5、「壊れた」、Q1〜Q5・X、判定の表、全体の答え（純粋な関数）。
  - `LateVerdictTests.cs`（848 行）: 合成の record で写像を固定する 49 件（判定の表の全ての行、Q2 の (i)〜(v)、S-1〜S-31 と同じ答え、問ごとの欠けた値）と、補助の判定を書く `LateVerdictReport.Judge`（`[Explicit]`）。
  - `tools/s44a-late-registration.ps1`（127 行）と、`ScenarioDriver.Tests.ps1` の走査の列への追加と `-DryRun` の test 1 つ（459 → 481 行）。
- HANDOFF との差:
  - B 適応: Loadable の要求ごとに、root の entry の `LoadableObjectId` から別の `Loadable` を作って製品の backend に渡す。root の entry の `Loadable` は 1 つの instance で、保持中の load をもう一度 await すると Unity が例外（`is being awaited multiple times`）を投げた（B の確かめの 1 回目、`LateKeep` の L3）。渡す id と backend は変えず、round の操作の列も変えていない。
  - B 適応: 確認点の行の items が、操作の列から決まる保持の集合と違う時と、観測した counts の行に物が欠ける時を U2（未知の値）として読む。欠けた items で「無傷」と読まないための補助の判定の読み方で、判定の表の行は変えていない。
  - 行数: `LateVerdict.cs` は予想（約 550）を大きく超えた（1,293）。record の JSON の読み書き（Unity の `JsonUtility` に頼らないため）、fixture の定義、操作の列を同じ file に置いたためで、§3 の非分割の判断（判定の語の 1 つの変更理由、純粋な関数だけ）は変えていない。`LateVerdictTests.cs` も予想（約 350）より多い（848）。
  - 判定の表の S-30 の場合は、B の要求の load の失敗が Q2 の (i)（T4）にも当たる（答えは 3 のまま）。
- 未実行: driver の測定の run（15 の round。判定 C の実行担当が行う）。docs-audit は本書の更新の後に実行した（下の動作確認の欄）。
- implementation head commit: `93d1ecfeb4811f8642567725dafdb1bc277ff1b0`
- Phase B 担当・モデル・ベンダー: Claude Code の session（Anthropic、Claude Opus 5.5）。

### 動作確認

- 対象 head: `93d1ecfe`
- 条件ごとの実行担当・環境・実行したコマンド: `対象なし`（§5 の検証経路の条件は driver の測定の run と全 EditMode 回帰で、どちらも Unity の batch の実行。動作確認の対象外）。以下は B の session が §4 の 5・6 で行った harness の成立の確かめで、判定の入力にしない。
  - offline: `LateVerdictTests` を .NET 8 の一時 project（git 管理外）で 49 件実行し、49 件合格。`pwsh -NoProfile -File tools/Harness/tests/ScenarioDriver.Tests.ps1` は 16 件実行・0 件失敗（`AC8 AC9 drivers hold only cases and declared evidence` と、本書の driver の `-DryRun` の test を含む）。`pwsh -NoProfile -File tools/contract-audit.ps1` は errors 0。
  - Unity（この PC、検証用の checkout `osm-v\s44a-X`）: `tools/s44a-late-registration.ps1 -RunId <id> -Only Builds,AloneA-1,AloneB-1,Control-1,LateKeep-1,LateDrop-1,Verdict` を 2 回（`0b1cd6e5` と `93d1ecfe`）。
  - 全 EditMode 回帰: `osm-v\s44a-X`（`93d1ecfe`）で `pwsh -NoProfile -File tools/run-tests.ps1 -OutputRoot <scratchpad>`。
- 生の観測（合否は書かない）と保存先・状態:
  - 1 回目（`0b1cd6e5`）: 全ての case の基盤の `case-end` が `ok`。Builds の test は XML で Passed で、step は `run-tests.ps1` が `unity.log` を読めなかった（他の process が使用中）ことで `failed`。第 1 process の後に `unity/Assets/OneStarMaker/Tests/Spikes/OverlayProbes.meta` が未追跡で出た（folder の `.meta` を戻していなかった）。`preconditions` の P1 が空の script の一覧で偽（判定の JSON の helper が round の中で組み立てた `List<string>` を配列として読まなかった）。`LateKeep` の L3 の A の id の `EditedTex` の load が上の `awaited multiple times` の例外で失敗した。3 つとも直した（`93d1ecfe`）。
  - 2 回目（`93d1ecfe`）: 全ての case の基盤の `case-end` が `ok`、全ての test が Passed（Verdict は `LateVerdictTests` 49 件と `LateVerdictReport.Judge` 1 件）、全ての試行で `terminationConfirmed` が真で step に Unity の終了コードがあった。`preconditions` は真。各 round の record は開始行から終了行まであり、`round-cleanup` で登録 0 件・fixture の Scene なし。補助の判定は round ごとに 1 つの process しか無いので未判定（想定どおり）。主の round の観測の値は、判定の入力にしないので本書に書かない。
  - 全 EditMode 回帰: XML の root result `Passed`、total 2785、passed 2718、failed 0、inconclusive 25、skipped 42。spike の `[Explicit]` の 7 件は Skipped、`LateVerdictTests` の 49 件は Passed。XML の完成（03:53:43Z）の後に Unity が thread 1 本で CPU を使い続けて終わらなかった（既知の終了 stall）ので、`tools/Harness/README.md` の停止規則の確かめ（command line、作成の時刻、親の `run-tests.ps1` の pwsh）の後に CIM の `Terminate` で止めた（2026-11-29T13:44:29+09:00、PID 26476）。step は exit 1。この取得は自然終了の証拠にしない。
  - 保存先: run の root（`TestResults/scenario/s44a/<RunId>/`）と回帰の出力は、この worktree と scratchpad の手元だけにある（git 管理外。未保存）。判定の入力にしないので Artifact Storage に保存していない。
- 検証経路の期待と違う観測と、B への差し戻し: なし（上の 1 回目の 3 つは B の中で直した）。
- `未実施` の条件と理由・担当: driver の測定の run（判定必須 (1)）は判定 C の実行担当。

### 差し戻し 1 巡目（発見 C の C-1。2026-11-29）

- 引継ぎの確かめ: HEAD が引き継いだ commit `19d79cb8` で clean、§0 の implementation head `93d1ecfe` は HEAD の祖先。
- 直した物（B 適応。round の操作の列・判定の表・答えの番号・責務マップ・依存は変えていない）:
  - `LateRounds.cs`: 確認点・計数・id の読みの前に `read-begin` の行（`read`・`name`）を書く。読みの中の native の root の取得（確認点の登録の一覧の読み、id の読みの 4 回の `GetRoots`）の前後に `native-begin` と `native-end` の行（`call`・`in`）を書く。操作の中の native の呼び出し（`Register`・`Unregister` の中の一覧の読み、load の中の `GetRoots`）は従来の `op-begin` が覆うので書かない。新しい行は key を持たず、補助の判定の必須の行・未知の行の照合（U2）は変わらない。最初の操作の失敗の後の読みは従来どおり「観測できなかった」の行だけを書き、新しい行を書かない。
  - `LateVerdict.cs` の `StoppedWhere`: 最後の行が `op-begin` か `native-begin` なら「native の呼び出しの中」、`read-begin` などそれ以外なら「harness の待ちか確認点の読みの中」と読む。round の test の Timeout で止まった時に `Finish` が round の後に足す行（log の捕捉の終わりの `unity-log` と `log-capture`、`process-aftercare`、`process-end`）は飛ばして読む。C-1 の要件の外の直しで、足さないと Timeout で止まった record は常に `process-end` を最後の行として「harness の待ち」になるため（T2 の段落の「最後の行」を round の code が書いた最後の行と読んだ）。判定 C は record の行から自分で読むので、この読み方を写さなくてよい。
  - `LateVerdictTests.cs`: 合成の record に新しい行を round の code と同じ位置で書き、失敗の後の行から消す。止まった所の読みの test を 2 件足した（`LateKeep` の C1 の一覧の読みの中・Timeout の後の行あり → native の呼び出しの中、C1 の `read-begin` の後・`native-end` の後・B の登録の `op-end` の後（Timeout の後の行あり）→ harness の待ちか確認点の読みの中）。49 → 51 件。
  - §7 の「後続・申し送り」の項目は直していない（判定 C への申し送りで、補助の判定の範囲の外）。
- implementation head commit: `329a0b1cea47f036313df49571992db957032643`（直す前の head `93d1ecfe` からの差分は上の 3 file、+100 / −14）。
- 確かめ（B の session の確かめで、判定の入力にしない）:
  - offline: `LateVerdictTests` を .NET 8 の一時 project（git 管理外）で 51 件実行し、51 件合格。`pwsh -NoProfile -File tools/contract-audit.ps1` は違反なし。
  - Unity（この PC、検証用の checkout `osm-v\s44a-X`、`329a0b1c`）: `tools/s44a-late-registration.ps1 -RunId b2-c1-1 -Only Builds,LateKeep-1,Verdict`。driver は exit 0。3 つの case の基盤の `case-end` が `ok`、全ての run の step が `passed`、`terminationConfirmed` が真で step に Unity の終了コードがあった。Verdict の `LateVerdictTests` は XML で total 51・passed 51（起点の `-Filter` `OneStarMaker.Tests.Editor.Spikes.LateRegistration.LateVerdictTests`）、`LateVerdictReport.Judge` は 1 件 Passed。`LateKeep-1` の record は開始行から終了行まであり、5 つの読み（C0〜C3 の確認点と C2 の計数）の前に `read-begin`、4 つの確認点の一覧の読みの前後に `native-begin` / `native-end` が、`op-end` と観測の行の間に出た。`round-cleanup` は `cleanedUp` が真。
  - 終了 stall: Builds の Unity（PID 35044）が XML の完成（05:58:27Z）の後に thread 1 本で CPU を使い続けて終わらなかったので、`tools/Harness/README.md` の停止規則の確かめ（command line が `osm-v\s44a-X\unity` を指す、作成 14:56:43 +09:00 が run の開始より後、親が今回の run の `run-tests.ps1` の pwsh（PID 44100）、5 秒で CPU 時間が増加）の後に CIM の `Terminate` で止めた（2026-11-29T15:07:37+09:00）。基盤はこの試行の終了を確認済みと記録したが、強制終了した取得で自然終了の証拠にしない。`LateKeep-1` と Verdict の Unity は自然に終わった。
  - 保存先: run の root（`TestResults/scenario/s44a/b2-c1-1/`）はこの worktree の手元だけにある（git 管理外。未保存）。判定の入力にしないので Artifact Storage に保存していない。
- 未実行: driver の測定の run（15 の round）と全 EditMode 回帰は判定 C の実行担当（§5 の判定必須の範囲は変えていない）。
- Phase B 担当・モデル・ベンダー: Claude Code の新しい session（Anthropic、Claude Opus 5.5）。

## 7. Phase C

### 発見 C（1 回目。2026-11-29）

- 種別: 発見 C。GO 判定はしない。
- 入力: implementation base `3b79733b` / head `93d1ecfe` の commit（引き継いだ commit `c400c0ec` との差分は本書だけ）。完全 diff は 26 file、+4,442 / −3。evidence bundle は作っていない（下の状態）。
- 使用したevidence bundle の取得案内・状態: 未生成（発見 C は commit で固定した diff と機械検査だけで行った。判定 C の bundle は GO 候補 head の測定の run の後に作る）。
- 引継ぎの確かめ: HEAD が `c400c0ec` で clean、`93d1ecfe` は HEAD の祖先で差分は本書だけ、PR #220 の状態ブロックの `引き継ぐ commit`・implementation base / head が一致、PR の timeline に B の後の新着は無い。
- 構造適合:
  - 変更した file は §3 の file（probe の asmdef と folder の `.meta` を含む）・本書・program だけで、製品の file は 0 件（AC8 の diff の側）。probe の 11 file と `Tests/Spikes.meta`・`Tests/Editor/Spikes.meta`・`OverlayProbes.meta` は `a304963b` と bytes が同じ。asmdef の参照の追加・新しい公開 API は無い。
  - `LateFixture` は `a304963b` の `OverlayFixture` との差が `SceneLate` の追加と名前の付け替えだけで、§2.1.1 の色・大きさ・component の列・probe の値・参照の図と一致する（`LateExpected` の定数を §2.1.1 と突き合わせた）。
  - `LateExpected.Script`（round の code が実行し、補助の判定が順を照合する操作の列）を §2.2 の 5 つの round の表と 1 操作ずつ照合し、一致した（`unload と load し直し` の順、`Control` の保持の集合と K1〜K4、`LateKeep` の L3 の A → B の固定の順と L5、`LateDrop` の C5・C6・C4・C7 の位置）。
  - 行数: `LateVerdict.cs` は 1,293 行（§3 の予想 約 550 の 2.3 倍）で、record の JSON の読み書き、§2.1.1 の定義、round の操作の列を同じ file に持ち、`LateRounds` が操作の列と JSON の型に依る。§3 の非分割の判断（純粋な関数で Unity に依らない、spike の間だけある）は保たれており、操作の列が 1 か所にあるので実行と照合の順がずれない利点もある。分割は求めない。ただし、操作の列の誤りは補助の判定にも写って見えなくなるので、判定 C は §2.2 から自分で順を読む（§5 のとおり。上の照合は発見 C の確かめで、判定 C の代わりではない）。
- 現在の問いを阻害する findings:
  - **C-1（B 適応）確認点・計数・id の読みの前に行が無く、その中の native の root の取得にも前後の行が無い。** 違反する凍結済み条件: §2.5 の T2 の段落「round の code は native の呼び出し（登録・解除・root の取得・load・unload・`UnloadUnusedAssets`・`Release`）の前後と確認点の読みの前後に行を書く」（横断計画レビュー H-2 の採用。写しの表の「3 で、当たった T が T2 だけ」の行の入力）。一次証拠: `LateRounds.cs:424-446` の `Checkpoint` は読み終えた後に `checkpoint` の行を 1 行書くだけで、その中の `Listing()`（`:445`、`:560-569`）が `ContentLoadManager.GetContentDirectories` と `GetRootAssets` を呼ぶ。`:497-511` の `Ids` は `Entry()`（`:315-321`、`GetRoots`）を行なしで呼ぶ。`:450-494` の `Counts` も前の行が無い。`LateVerdict.cs:1041-1047` の `StoppedWhere` は最後の行が `op-begin` の時だけ「native の呼び出しの中」と読む。違反に至る順序: `LateKeep` で B を登録した後の C1 の `Listing()` の `GetRootAssets` が戻らない → 実行の担当が 10 分で止める → record の最後の行は B の登録の `op-end`（か `unity-log`）→ T2 の止まった所が「harness の待ちか確認点の読みの中」になる → 写しの表で「native の呼び出しの中でない」扱いになり、owner に取り直しか原因の調査の裁定を求める記録になる（実際は native の root の取得の中）。答えの番号（3）は変わらないが、凍結した記録の項目と止まった所の区別が成り立たない。直し方の要件（実装は B が決める）: 確認点・計数・id の読みの前に行を書き、その中の native の root の取得（登録の一覧の読みと `GetRoots`）の前後にも、最後の行から「native の呼び出しの中」と読める行を書く。`StoppedWhere` をそれに合わせ、`LateVerdictTests` に止まった所の読みの場合を足す。新しい行は key を持たない（U2 の必須の行・未知の行の照合を変えない）。分類: B 適応（round の操作の列・判定の表・責務マップ・依存を変えない、記録の行の追加だけ）。
- 後続・申し送り（阻害しない。凍結済み条件への違反根拠が無い、または補助の判定だけの事柄）:
  - 判定 C へ: `LateVerdict.Judge` は単独の基準と対照で各 case の最初の試行を採り、主の round でも U3・U4 しか取り直さない。§2.5 の「試行の採否」(a)(b) の基盤の記録（`case-end` の失敗、`terminationConfirmed`、`quarantine`）は見ないので、`-Only` で取り直した試行がある時、補助の判定は採れない試行を採りうる。判定 C は `driver.jsonl` から採否を自分で決める（code の注記どおりで、AC6 の範囲の外）。
  - 判定 C へ: AC7 の digest（`LateBuilds.Digest`）は出力の直下の file の名前と sha256 だけを覆い、sub directory は名前（`directory:`）だけ入る。判定 C は `inventory` の行に `directory:` の項目があるかを見る。あれば、その中身の取り違えは digest で塞がれていない（run id ごとの外部 root は別に塞ぐ）。
  - 判定 C へ: 補助の判定の単独の基準の計数は「多い方の数」と「列挙にあって参照に無い id」だけを見て、参照にあって列挙に無い id を外れにしない。AC2 の「参照をたどった集合と列挙の集合が一致」は判定 C が集合で読む。印の署名（`MainSignature`）も「`EntityId` が既載と同じか」を Q2 の分類の外では持たない。
  - 確かめて問題なしとした所: `LateRounds.cs:360` の `GameObject` への `??` は、左辺が `x != null` で絞った `FirstOrDefault` の結果（生きた物か本物の null）なので偽 null の誤りにならない。`LoadableSceneId` と `LoadableObjectId` の `ToString()` は製品（`ContentDirectoryIndex.cs:125`）と既存の test（`OverlayRegistrationIntegrationTests.cs:228-229`）が識別の値として使っており、AC4 の「渡した id の値」の記録に使える。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由:
  - `pwsh -NoProfile -File tools/contract-audit.ps1`: `AUDIT_RESULT kind=contract files=901 errors=0 warnings=0`。
  - `pwsh -NoProfile -File tools/docs-audit.ps1`: errors 0、warnings 2（どちらも本書以外の HANDOFF の harvest の催促）。
  - `pwsh -NoProfile -File tools/Harness/tests/ScenarioDriver.Tests.ps1`: 16 件実行・0 件失敗（本書の driver の走査と `-DryRun` の順の test を含む）。
  - 変更した `.cs` の `#nullable enable`・`record`・`Task.Delay` / `Thread.Sleep`・偽 null の型の grep（上の `??` 1 件だけが flag で、問題なし）。
  - Unity は起動していない。C-1 は静的に確かめられ、差し戻しが決まったので、判定必須の Unity の実行（測定の run・全 EditMode 回帰）は発見段階で行わない（`review-evidence.md` の「差し戻しが決まったあとに最終判定用の検証一式を実行しない」）。
- テスト結果（XML 上の実行テスト名と件数）: なし（Unity の test は実行していない）。
- 判定必須のうち未実行: §5 の (1) 測定の run、(2) `LateVerdictTests`、(3) 全 EditMode 回帰。(4)・(5) は上のとおり `93d1ecfe` と同じ code で通したが、GO 候補 head で判定 C が取り直す。
- 判定必須テストの発見段階の実行範囲（票の次の作業の答え）: 発見段階では Unity を使わない。差し戻し中の B は起点 `-Filter`（`OneStarMaker.Tests.Editor.Spikes.LateRegistration.LateVerdictTests`）で足りる。C-1 は record の行を足すので、B は自分の確かめとして driver の `-Only Builds,LateKeep-1` 程度で行が出ることを見てよい（判定の入力にしない）。判定必須の (1)〜(5) の範囲は §5 のまま変えない。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし。
- 未確認事項: 実際の record の形（Phase B の record は判定の入力にしないので読んでいない）。出力の directory に sub directory があるか（上の申し送り）。
- 担当・モデル: Claude Code の新しい session（Anthropic、Claude Opus 5.5）。独立性制約あり（B と同じ model、owner 受容。§0 の進め方）。

### 発見 C（再レビュー。差し戻し 1 巡目の後。2026-11-29）

- 種別: 発見 C の再レビュー（差し戻し 1 巡目の修正の確かめ）。GO 判定はしない。
- 入力: 直す前の head `93d1ecfe` から implementation head `329a0b1c` までの commit の差分（code は `LateRounds.cs`・`LateVerdict.cs`・`LateVerdictTests.cs` の 3 file、+100 / −14）と、§6 の「差し戻し 1 巡目」。evidence bundle は作っていない。
- 使用したevidence bundle の取得案内・状態: 未生成（commit で固定した diff と機械検査だけで行った）。
- 引継ぎの確かめ: HEAD が引き継いだ commit `9159e34a` で clean、`329a0b1c` は HEAD の祖先で差分は本書だけ、`93d1ecfe` は `329a0b1c` の祖先。PR #220 の状態ブロックの `引き継ぐ commit`・implementation base / head が一致し、PR の timeline に B の後の新着は無い。
- C-1 の解消: 解消した。
  - `Checkpoint`・`Counts`・`Ids` は、観測できなかった時の分岐の後、読みの最初に `read-begin`（`read`・`name`）を書く（`LateRounds.cs:432`、`:473`、`:521`）。確認点の後の行は従来の `checkpoint`・`counts`・`ids` の行で、§2.5 の T2 の段落の「確認点の読みの前後」が揃う。
  - 読みの中の native の root の取得は `Native`（`:456-461`）が前後に `native-begin` / `native-end`（`call`・`in`）を書く。確認点の `Listing()`（`GetContentDirectories` と `GetRootAssets`）が 1 つの `listing`、`Ids` の `Entry()` の 4 回の `GetRoots` が `get-roots:<dir>`。`native-end` は `finally` で書くので、読みが投げた時も結果の行が残る。`Counts` は root の取得を呼ばない（`Resources.FindObjectsOfTypeAll` と component の読みだけで、T2 の段落の native の呼び出しの列に無い）ので `read-begin` だけで足りる。
  - `StoppedWhere`（`LateVerdict.cs:1045-1064`）は最後の行が `native-begin` なら「native の呼び出しの中」、`read-begin` と `native-end` は「harness の待ちか確認点の読みの中」と読む。C-1 の順序（B の登録の後の C1 の `Listing()` が戻らず、実行の担当が止める）の record の最後の行は `native-begin`（`listing`、`cp:C1`）になり、写しの表の「native の呼び出しの中」に入る。
  - 新しい行は key を持たない。補助の判定の行の索引は key だけで引き（`LateVerdict.cs:942` の未知の行の照合を含む）、`unity-log` の数え方も行の型で絞るので、U2・X の読みは変わらない。最初の操作の失敗の後は `read-begin` の前に観測できなかった時の分岐で戻るので、新しい行は失敗の後に出ない（`LateVerdictTests` の `FailAt` もそれに合わせて消す）。
  - `LateVerdictTests` の 2 件は、合成の record を C1 の `native-begin`・`read-begin`・`native-end`・B の登録の `op-end` の後で切り、Timeout の後の行（`unity-log`、`log-capture` の `subscribed` 偽、`process-aftercare`、`process-end`）の有無で読みが変わらないことを固定する。合成の record の新しい行の位置は round の code の順と一致する。
- 要件の外の直し（`StoppedWhere` が Timeout の後に `Finish` が足す行を飛ばす）: 新しい違反は無い。飛ばす行の型と順は `Finish` → `LateLog.Stop`（溜まった `unity-log` の後に `log-capture` の `subscribed` 偽、`LateBuilds.cs:409-417`）→ `LateAftercare.End`（`process-aftercare`、`:461`）→ `process-end`（`LateRounds.cs:685`）と一致する。`log-capture` の `subscribed` 偽が無い時は `unity-log` を飛ばさないので、round の中の log の行を飛ばして読みを動かすことは無い。判定 C は record の行から止まった所を自分で読む（§6 のとおり）。
- 直しが作る新しい違反: なし。確かめた所:
  - 変更は §3 の file のうち上の 3 つだけで、製品の file・asmdef の参照・公開 API・round の操作の列（`LateExpected.Script`）・判定の表の変更は無い。
  - round の始まりの `Listing()`（`round-start` の行の前）と後始末の native の呼び出しには行を足していないが、T2 の止まった所に関わらない。前者は B の登録の開始行より前なので T2 に当たらず（§2.5 の判定の表の T2 の条件）、後者は終了行の後か、round の中の例外（`round-abort` の行。補助の判定は前提を不成立と読む、`LateVerdict.cs:728`）の後でだけ走る。C-1 の前と同じ。
- 現在の問いを阻害する findings: なし。
- 後続・申し送り: 1 回目の §7 の申し送り（試行の採否、AC7 の digest の sub directory、単独の基準の計数の片側、印の署名）はそのまま判定 C へ渡す（この差分は触れていない）。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由:
  - `pwsh -NoProfile -File tools/contract-audit.ps1`: `AUDIT_RESULT kind=contract files=901 errors=0 warnings=0`。
  - `pwsh -NoProfile -File tools/docs-audit.ps1`: `AUDIT_RESULT kind=docs files=126 errors=0 warnings=2`（どちらも本書以外の HANDOFF の harvest の催促）。
  - 変更した 3 file の先頭の `#nullable enable` と、diff の追加行の `record`・`Task.Delay` / `Thread.Sleep`・`?.` / `??` / `is null` / `ReferenceEquals` の grep: 追加行の hit は「record」の語を含む comment 2 件だけ（C# の `record` ではない）。
  - Unity は起動していない。差分は record の行の追加と純粋な関数の読みだけで静的に確かめられ、判定必須の (1)〜(3) は GO 候補 head で判定 C がまとめて行う（`ScenarioDriver.Tests.ps1` は driver の file が変わっていないので再実行していない。判定 C の (4) で取る）。
- テスト結果（XML 上の実行テスト名と件数）: なし（Unity の test は実行していない。B の session の 51 件の合格は判定の入力にしない）。
- 判定必須のうち未実行: §5 の (1)〜(5) の全て（GO 候補 head `329a0b1c` で判定 C が行う。上の (5) は発見 C の機械検査で、判定 C が取り直す）。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし。
- 未確認事項: `LateVerdictTests` の 51 件が Unity の EditMode で通ること（判定必須の (2)・(3)）。実際の record に新しい行が round の code の順で出ること（B の確かめの記録はあるが判定の入力にしない。判定 C の測定の run の record で見る）。
- 結論: C-1 は解消し、現在の問いを阻害する指摘は無い。`329a0b1c` を GO 候補 head として判定 C へ渡す（差し戻しは 1 巡で収束）。
- 担当・モデル: Claude Code の新しい session（Anthropic、Claude Opus 5.5）。独立性制約あり（B と同じ model、owner 受容。§0 の進め方）。

### 判定 C の実行（実行担当。2026-11-29）

- 種別: 判定 C の実行担当。§5 の判定必須 (1)〜(5) のコマンドだけを実行した。合否は書かない（判断担当が読む）。evidence bundle は作っていない。
- 引継ぎの確かめ: HEAD が引き継いだ commit `af3b128a` で clean、`329a0b1c` は HEAD の祖先で差分は本書だけ。PR #220 の状態ブロックの `引き継ぐ commit`・implementation base / head が一致し、PR の timeline に発見 C の再レビューの後の新着は無い。
- 対象 head: `329a0b1cea47f036313df49571992db957032643`（GO 候補 head）。検証用の checkout `osm-v\s44a-X` は開始の時に HEAD がこの commit で clean、Unity の process は 0 件だった。
- 環境の観測: 回帰の実行中（15:40 以降）、別の session の Unity（project `osm-v\s43b-X`、親は別の pwsh）が同じ PC で並行して走っていた。触れていない。(1) の間（15:17〜15:39）に並行の Unity は見ていない（確かめた時点では本 run の Unity だけ）。
- (1) driver の測定の run:
  - コマンド: driver の checkout（この session の worktree `s44`、HEAD `af3b128a`。driver と code は `329a0b1c` と同じ）から `pwsh -NoProfile -File tools/s44a-late-registration.ps1 -RunId cj1-329a0b1c -Commit 329a0b1cea47f036313df49571992db957032643`。`Start-Process -WindowStyle Hidden` で切り離し、sandbox の外で起動した（2026-11-29T15:17:28+09:00）。
  - run id: `cj1-329a0b1c`。run の root: worktree `s44` の `TestResults/scenario/s44a/cj1-329a0b1c/`（`driver.jsonl`、`base/`、`evidence/`）。外部 root: `<drive>\ovr\s44a\cj1-329a0b1c`。driver の標準出力・標準エラーと止めた記録の note（`stops.txt`）は run の root の外の `TestResults/s44a-judge-cj1/`。全て git 管理外で、この PC の手元だけにある（未保存）。
  - `driver.jsonl`: `run-start` 1（`mode` run、`commit` `329a0b1c`、checkout X の `head` `329a0b1c`・`unityVersion` 6000.6.9f1・`action` use、`priorQuarantines` 空）、`case-start` 17、`case-end` 17、`test-run` 18、`restore` 17、`in-use` 34、`quarantine` 0。全ての case が試行 1 だけで、取り直した試行は無い。
  - `case-end` の要約: Builds、AloneA-1〜3、AloneB-1〜3、Control-1〜3、LateKeep-1〜3、LateDrop-1〜3、Verdict の 17 件の全てで `base` が `ok`。scenario の行は全ての case で `gitStatusSame` 真、各 run の `status` passed・`terminationConfirmed` 真・`unityExitCodePresent` 真。証拠は Builds が `record.jsonl`・`first-facts.json`・`layout-A.json`・`layout-B.json`、round が `record.jsonl`、Verdict が `verdict.json`（`.missing.txt` は無い）。
  - XML の root と step（`base/<case>/1/runner-<n>/`）: Builds と 15 の round の各 1 件が result Passed・total 1・passed 1・failed 0・inconclusive 0・skipped 0、step `passed`・exit 0・Unity の終了コード 0。Verdict は runner-1（`LateVerdictTests`）が total 51・passed 51、runner-2（`LateVerdictReport.Judge`）が total 1・passed 1、どちらも step `passed`・exit 0。
  - record の最後の行（退避した `record.jsonl`）: 全ての試行で `type` が `process-end`。行数は Builds 36、AloneA 69、AloneB 44、Control 109、LateKeep 93、LateDrop 88（3 つの process で同じ数）。
  - 終了の stall: Builds の Unity（PID 29760）が XML の完成（15:18:45.08 +09:00。record の最後の行 `process-end` は 06:18:45.03Z）の後に終わらず、15:27 の確かめで thread 1 本・CPU 時間が 5 秒で 5.31 秒増えていた。`tools/Harness/README.md` の停止規則の確かめ（command line の `-projectPath` が `osm-v\s44a-X\unity`、作成 15:17:31.67 が run の開始 15:17:28 より後、親 PID 17436 が今回の run の `run-tests.ps1` の pwsh で、その親が driver の pwsh）の後に、CIM の `Terminate` で止めた（2026-11-29T15:27:27.85+09:00、戻り値 0）。基盤はこの試行を `terminationConfirmed` 真・step `passed`・Unity の終了コード 0 と記録したが、強制終了した取得で、終了コード 0 は自然終了の証拠でない（README のとおり）。他の 16 case の Unity は自然に終わった。
  - driver の終了コード: 取っていない（切り離して起動し、終了を待たなかった）。標準出力の最後の行は `[s44a] done: …driver.jsonl`、標準エラーは空。
- (2) `LateVerdictTests`: (1) の Verdict の case（runner-1、`-Filter` `OneStarMaker.Tests.Editor.Spikes.LateRegistration.LateVerdictTests`）で total 51・passed 51。(3) の全 EditMode 回帰の XML でも `LateVerdictTests` の 51 件が Passed。
- (3) 全 EditMode 回帰:
  - コマンド: 検証用の checkout `osm-v\s44a-X`（`329a0b1c`、開始の時に clean、Unity の process 0 件）で `pwsh -NoProfile -File tools/run-tests.ps1 -OutputRoot <worktree s44 の TestResults/s44a-judge-cj1/regression>`。(1) の driver の終了の後に、切り離して sandbox の外で起動した（15:40:25 +09:00）。出力: 上の置き場の `regression/18bf15bc-9518-43f2-b99e-6219bbfe8168/`（`results.xml`、`unity.log`、`step.json`）。git 管理外・未保存。
  - XML の root: result `Passed`、total 2787、passed 2720、failed 0、inconclusive 25、skipped 42（06:40:56Z〜07:08:02Z）。spike の `[Explicit]` の 7 件（`LateBuilds` 1、`LateRounds` 5、`LateVerdictReport` 1）は Skipped。`unity.log` に `error CS\d+` は 0 件。
  - step: `status` failed、`exitCode` 1、Unity の終了コード 0。`failure` は「`unity.log` を読み取れません（他の process が使用中）」と「Inconclusive のテストがあります」。
  - 終了の stall: Unity（PID 31668）が XML の完成（16:08:05.71 +09:00）の後に終わらず、16:10:50 の時点で thread 1 本・CPU 時間が増え続けていた。停止規則の確かめ（`-projectPath` が `osm-v\s44a-X\unity`、作成 15:40:26.97 が起動の 15:40:25.78 より後、親 PID 24688 が今回の `run-tests.ps1` の pwsh、5 秒で CPU 時間が 5.09 秒増加）の後に CIM の `Terminate` で止めた（2026-11-29T16:11:03.46+09:00、戻り値 0）。上の Unity の終了コード 0 は強制終了の後の値で、自然終了の証拠でない。止めた後に `osm-v\s44a-X` を指す process は 0 件、`git status --porcelain` は空。
- (4) `pwsh -NoProfile -File tools/Harness/tests/ScenarioDriver.Tests.ps1`: `Scenario driver offline: 16 executed, 0 failed`（`AC9 the S4-4a scenario dry-run passes Builds, the 15 rounds and Verdict in order and starts no Unity` を含む）。worktree `s44`（`af3b128a`。`329a0b1c` との差は本書だけ）で実行。
- (5) worktree `s44` で `pwsh -NoProfile -File tools/docs-audit.ps1`: `AUDIT_RESULT kind=docs files=126 errors=0 warnings=2 checks=1,2,3`（警告はどちらも本書以外の HANDOFF の harvest の催促）。`pwsh -NoProfile -File tools/contract-audit.ps1`: `AUDIT_RESULT kind=contract files=901 errors=0 warnings=0 checks=1,2,3,4,5,6,7,8,9 applicable8=False`。
- 取り直した試行とその理由: なし。
- 担当・モデル: Claude Code の新しい session（Anthropic、Claude Opus 5.5）。独立性制約あり（B と同じ model、owner 受容。§0 の進め方）。

### 判定 C の判断（判断担当。2026-11-29）

- 種別: 判定 C（判断）。対象は GO 候補 head `329a0b1c`（発見 C の再レビューの head と同じで、実装の diff は変わっていない）。
- 引継ぎの確かめ: HEAD が引き継いだ commit `eae01f80` で clean、`329a0b1c` は HEAD の祖先で差分は本書だけ。
- 入力: 上の「判定 C の実行」の run `cj1-329a0b1c` の run の root（`driver.jsonl`、`base/`、`evidence/`）、外部 root の build の出力（棚卸しとの照合だけ）、止めた記録の note、全 EditMode 回帰の `results.xml`・`step.json`・`unity.log`。Phase A snapshot（S-1〜S-31 の期待）は取得案内のとおり fetch した（Artifacts の fetch は、この worktree に 3 project の Release build が無く最初 `unconfirmed` だったので、README の手順で build してから取った。git の差分は出ない）。
- 結論: **GO。スパイクの答えは 2「途中で足せるが、外すのは終わりだけ」。** Q2 は `EditedTex` も `SceneEdit` も (iv) **後勝ち**（L5 の load し直しは v2）。印「process の間で観測が違う」は付かない（主の round の 6 つの record と、基準の 9 つの record のどちらも 3 process で観測が一致）。未判定に当たる record は無い。
- 照合の方式と順: §5 の offline 実行。照合 script（Python。期待値は §2.1.1・§2.2・§2.4・§2.5 から導き、`LateFixture`・`LateExpected`・`LateVerdict` と record の派生の欄（`version`・`broken`・`identityMatched`・`outcome`・`p0` 等）を読まずに生の値から計算する）と、合成 fixture の生成 script を書いた。合成 fixture は測定の record を形の雛形にし、S-1 は観測された外れ（下の C4）を消して作り、他の場合は S-1 を場合の文のとおりに変えた。Phase A snapshot の `expectations.json` の 31 件と照合して **31 / 31 一致**（S-9 は Q2 の分類 (ii)・(v)、S-11 は答え 1 と印、S-16 は 2 回の試行がどちらも採られず未判定、S-3・S-5・S-28 は文が言う観測できなかった・参照が既載に解決も確かめた）。順の外れ: script を record の形に合わせて書く途中で原記録に当てた（答えは 2）。その後に合成 fixture を通し、通った版の script で原記録に当て直して同じ答えを得た。答えはこの最終の版から取った。
- 試行の採否（§2.5、`driver.jsonl` と `base/` から自分で読んだ）: 17 の case は全て試行 1 だけで、`case-end` の失敗 0 件、`quarantine` 0 件、`test-run` の `terminationConfirmed` 真、`restore` は `gitStatusSame`・`headSame`・`indexClean` が真、record が証拠にあり U3・U4 に当たらない。全て採った。Builds の試行は終了 stall を止めた記録（note）があるが、(a)(b) をどちらも満たす。
- 受け入れ条件:
  - AC1 合格。P1: script の file は両方で id `a2a42d71….cfid`、sha256 が違い、layout の `SourceAssets` は A が `ProbeBaseOnly`・`ProbeBoth`、B が `ProbeOverlayOnly`・`ProbeBoth`。P2: `SceneEdit`・`EditedTex` は同じ id で sha256 が違う。P3: `SharedTex`・`SharedMat`・`SharedShader`・`EditedMat` は名前と sha256 が同じ。P5: `SceneLate` は B だけにあり A の layout に無い。layout の写しの content hash の集合は各 directory の棚卸しの `.cf` の集合と一致し、外部 root の出力を読み直した名前・size・sha256 は棚卸しと一致した。後始末は `fixtureFolderExists` 偽・`gitStatus` 空、`base/` の前後の `git status` は空。
  - AC2 合格。`AloneA`・`AloneB` の 6 record で、終了行、操作の全成功、段の Error・Exception 0 件、版（A は v1、B は v2）、class の列と値・参照の内容・pixel（§2.1.1 から計算した sha256 と一致）、実体の数（A は 7 物が 1、B は `KeepTex`・`SharedPrefab` が 0 で他が 1）、参照をたどった集合と列挙の集合の一致（集合で照合。§7 の 1 回目の申し送り 3 つ目）、確認点の無傷、process の間の一致。
  - AC3 合格。`Control` の 3 record で、K1 の A の id の `SceneEdit` は v2、`EditedTex` は A と B の id から v2 で同じ `EntityId`、2 つの root の id は等しく（`ids:K1`）、`SceneKeep` の `EditedMat` の `mainTexture` は v1、class は全て正しく、実体の数は 5 物が 2・`KeepTex`・`SharedPrefab` が 1。K2・K3 の版と class は正しく、K4 まで無傷、B の解除の後の一覧は A だけ、終わりの解除の後は 0 件。K3 の数は K1 と同じ（記録のみ）。
  - AC4・AC5 合格（record に必要な行が揃い、round の定義の順と一致した。登録の順、要求ごとの id の値、B の登録の結果（handle 有効、一覧 2 件、handle ごとの root が `late-A`・`late-B`）、解除の結果と一覧）。
  - AC6 合格。Verdict の case と全回帰の XML で `LateVerdictTests` 51 件が Passed。test の名前で、判定の表の全ての行、Q2 の (i)〜(v)、S-01〜S-31、問ごとの欠けた値の場合があることを見た（test の本体は読んでいない。この test は判定の代わりでない）。
  - AC7 合格。15 の round の record の先頭で、Domain Reload 無効が真、StandaloneWindows64 の Player、Play の回数 1、run id と head が第 1 process と同じ、digest が第 1 process と同じ。棚卸しに `directory:` の項目は無く、出力に sub directory も無い（申し送り 2 つ目。digest は出力の全 file を覆う）。
  - AC8 合格。`git diff --stat 3b79733b 329a0b1c` の 26 file は §3 の file（folder の `.meta` を含む）と本書・program だけで、program は Phase A の commit だけが変えた。17 の case の `base/` の `after.status.txt` は空で、Unity の process は全て終了を確かめた（Builds と全回帰の 2 つは停止規則で止めた）。
  - AC9 合格。判断担当が `eae01f80`（`329a0b1c` との差は本書だけ）で取り直し、`Scenario driver offline: 16 executed, 0 failed`（S4-4a の `-DryRun` の test を含む）。
  - AC10 合格。XML の root result `Passed`、total 2787、passed 2720、**failed 0**、inconclusive 25、skipped 42。(1) の受容に当てた failure は無い。Inconclusive の 25 件は全て `SampleGame.Tests.Rendering.Vfx` の test（`No graphics device (GraphicsDeviceType.Null)`）で受容 (2)。step の `failed` の理由は Inconclusive と「`unity.log` を読み取れません（他の process が使用中）」で、後者は終了 stall の Unity を止めた時刻に `run-tests.ps1` が log を読んだもの（受容 (3) の事象の続き）。AC10 の合否は XML の failed と root result で決まり、step の status はその条件に入らないので合格と読む。log は今は読めて `error CS\d+` は 0 件。
- 各問の答え（主の round。3 process で同じ）:
  - `LateKeep`（3 record とも答え 1）: Q1 無傷（C1・C2・C3）。Q2 `EditedTex` は A の id も B の id も v2 で、既載の v1 と別の同じ `EntityId`（後勝ち）、`SceneEdit` も A・B とも v2（後勝ち）、L5 は v2。Q3 正しい（L3 の 5 物・L5・C1 と C2 の `SharedPrefab`。参照が既載に解決は無い）。Q4 収まる（C2 の数は `SharedTex`・`SharedMat`・`SharedShader`・`EditedMat`・`EditedTex` が 2、`KeepTex`・`SharedPrefab` が 1。全ての `EntityId` が経路に対応付き、対照 K1 との違いは無い）。X 0 件（数える段の外も 0 件、Warning 0 件）。
  - `LateDrop`（3 record とも答え 2、T8）: Q1 無傷（C1・C5・C6）。Q3 正しい（M の 3 物と C1 の `SharedPrefab`）。Q5 **壊れた**: B の解除は例外なく終わり、解除の後の一覧は A の handle だけ（root `late-A`）。C4 で既載の L0 の 4 物は無傷、**B の登録の後に A の id から載せた `EditedTex`（`M.EditedTex@A`、v2）が `== null`**。C7 で A の id から load し直した `SceneEdit` は v1 で class・値・参照の内容が §2.1.1 のとおり、`EditedTex` は v1 で既載の v1 と同じ `EntityId`（A だけに戻る、の外れは無い）。X 0 件（途中の B の解除の開始行の前まで。その後も 0 件）。
- 写しの表で当たる行: 「2」（足した層は Play の終わりまで保持し、全て離してから逆順に解除する。Play の途中で層を外す経路を作らない）。Q2 は後勝ちで、「既載が返る」「参照が既載に解決」の行には当たらない。推測（事実と分けて書く）: Q5 で壊れた物は、B の登録の後に A の root の id で要求して v2 が返った物で、B の解除で消えた。後勝ちで返った実体が B の file に属していたと読むのが自然だが、どの directory の file が読まれたかを示す API は無く、確かめていない。
- §7 の 1 回目の「後続・申し送り」の 4 項目: (1) 試行の採否は上のとおり `driver.jsonl` から自分で決めた。(2) digest の sub directory は無い（AC7）。(3) 単独の基準の計数は集合で照合した（AC2）。(4) 印の署名に Q2 の分類と、B の登録の後に載せた全ての `EditedTex` の「`EntityId` が既載と同じか」（`LateDrop` の C7 の `EditedTex` は同じ、他は違う）を入れて比べ、3 process で一致した。
- 構造適合: 実装の diff は発見 C の再レビューの対象と同じ（`329a0b1c`）で、構造の再確認はしていない。上の AC8 のとおり diff の範囲は §3 と一致する。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings: なし（S4-4b への入力は上の答えと写しの表の行で、§2.5 のとおり owner へ渡す）。
- 実行したコマンド（判断担当）: `pwsh -NoProfile -File tools/Harness/tests/ScenarioDriver.Tests.ps1`（16 executed, 0 failed）、`pwsh -NoProfile -File tools/docs-audit.ps1`（`AUDIT_RESULT kind=docs files=126 errors=0 warnings=2`。警告は本書以外の HANDOFF の harvest の催促）、`pwsh -NoProfile -File tools/contract-audit.ps1`（`AUDIT_RESULT kind=contract files=901 errors=0 warnings=0`）、照合 script の合成 fixture の実行と原記録への適用、Artifacts の fetch・stage。Unity は起動していない。
- 判定必須のうち未実行: なし（(1)〜(3) は実行担当が `329a0b1c` で取り、(4)・(5) は実行担当と判断担当がそれぞれ取った）。
- 未確認事項: `LateVerdictTests` の各 test の本体（名前だけ見た）。Q5 で消えた実体の帰属（上の推測）。
- 使用した evidence bundle の取得案内・状態: 判定 C の evidence bundle（run の root、止めた記録の note、driver と回帰の標準出力、全回帰の XML・step・log、機械検査の出力、完全 diff、照合 script・合成 fixture の生成 script・その結果・原記録への適用の結果）と C' の blind bundle を、task `s4-4a-late-directory-registration` に `evidence stage` で固定した（ローカル固定済み（未昇格））。取得案内はこの PC の手元の取得案内の置き場（Phase A snapshot の案内と同じ所）に置いた。別の process で取得案内から fetch し、manifest の全 file の sha256 が一致し、fetch した判定 C の bundle の写しに照合 script を当てて同じ答えになることを確かめた。C' の bundle は所見を含まない（下の §0）。
- 担当・モデル: Claude Code の新しい session（Anthropic、Claude Opus 5.5）。独立性制約あり（B と同じ model、owner 受容。§0 の進め方）。

## 8. Phase C'

- 担当方式: AI。進行役が cursor-agent CLI の非対話の新しい session（`-p --trust --mode=ask`、読み取り専用の ask モード）として起こし、所定の blind 入力を置いた packet の dir だけを workspace にした。担当は file を書かず、所見の全文を最終メッセージで返し、進行役が下の欄に写した（要約は進行役。原文は取得案内の置き場の C' の出力の写し `cprime-r1-output.md` にある。git 管理外、Artifact Storage には入れていない）。
- 種別と巡: C' の 1 巡目（全体を初見で監査。高コスト証拠は無いので最終 C' に分けない）。
- 受け取った決定記録の版: なし（1 巡目）。
- 使用したblind audit bundle の取得案内・状態: C' blind bundle（1 巡目）と Phase A snapshot。進行役が C' 用の取得案内と Phase A snapshot の取得案内だけから、別の process の `fetch` で 2 つとも `passed`（2026-11-29）。bundle の 318 file と snapshot の file を加工せずに packet に写し、所見の語（`発見 C`・`判定 C の判断`・`C-1`・`疑念`）の grep で混入が無いことを確かめた（当たりは凍結した §5 の手順の一文だけ）。packet に足した物は bundle の外の 3 つ: implementation head `329a0b1c` の `git archive`（本書を除く。`unity/Assets/OneStarMaker`・`unity/Assets/Docs`・`unity/Assets/README.md`・`tools`・`docs`・`AGENTS.md`）、規則の写し（`phase-c-prime.md`・`phases-and-handoff.md`・`review-evidence.md`）、指示書（入力の場所・作業・出力の形だけ。所見と誘導を含まない。写しは取得案内の置き場の `cprime-r1-instructions.md`）。状態: 引渡し確認済み（C' が fetch した入力を読んだ）。
- 確認範囲・方法（担当の記述）: head `329a0b1c`、base `3b79733b`、run `cj1-329a0b1c`。§2.3〜§2.5 を `evidence/` の観測の行（loaded、checkpoint、counts、op-end、round-header）から読み、record の `version` の欄と `verdict.json` は答えに使わず、pixel の sha256・GameObject の名前・probe の JSON で版を読んだ。前提 P0〜P5、単独の基準、対照、`driver.jsonl` の 17 case、回帰の XML を見た。diff は name-status と契約の箇所（`#nullable`、偽 null、`record`、Sleep、asmdef の参照、製品の file が無いこと、program の §8 と §9.1）を見た。
- 判定: **GO。スパイクの答えは 2「途中で足せるが、外すのは終わりだけ」。** Q2 は `EditedTex` も `SceneEdit` も後勝ち。6 つの主の record の最も悪い答えは `LateDrop` の 2（T8）で、`LateKeep` は 1。process の間の観測は一致（`EntityId` の値そのものは比べていない）。写しの表で当たるのは「2」の行だけ。各問: Q1 無傷、Q2 後勝ち（`LateKeep-1` の 44〜53・77 行など）、Q3 正しい（既載の v1 への解決なし）、Q4 収まる、Q5 壊れた（`LateDrop-1` の C4（68 行）で、B の登録の後に A の id から載せた `EditedTex` が `== null`。解除は例外なく、一覧は `late-A` だけ。C7 は v1）、X は 0。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings: なし（答え 2 と、壊れる実体が「B の登録の後に A の id から載って v2 の bytes になった `EditedTex`」で既載の v1 は残ることは、S4-4b が §2.5 の写しの行「2」で受け取る観測。id も型も重ならない directory へは広げない、と担当は書いた）。
- 残存リスク（担当の記述）: 回帰の `step.json` は `failed`（`unity.log` の共有違反と Inconclusive 25）だが XML は failed 0・`Passed` で AC10 の (2)(3)。Builds と回帰は XML の後に停止規則で止めた（`notes/stops.txt`）。record には終了行がある。Play の中に SampleGame の Addressables の起動の log が出るが、最初の登録の前の directory は 0 件。要求ごとの `Loadable` は同じ `LoadableObjectId` の別の instance（`LateRounds.cs` の load）。対照が既知の事実（A の id から v2）を再現している。
- 監査できなかった範囲: 担当の記述では、test の再実行、色からの pixel の sha256 の再計算（版は単独の A・B の生の hash と名前で対応づけた）、回帰の `unity.log` の全文、基準の round の確認点の全ての snapshot、`LateVerdict.cs` の合成の test の本文（契約に触れる箇所と回帰の XML の 51 件 Passed まで）。進行役の観測: 指示書は `full.diff` を全文読むよう指定したが、担当は確認範囲を「name-status と契約の箇所」と書いており、完全 diff を全文読んだとは書いていない。
- 独立性: `独立性制約あり` ではなく、強化条件を記録上満たす。§5 の C' の予約（OpenAI の Codex CLI）は、Codex が 2026-11-29 にクレジット上限で使えなくなった（owner）ので使わなかった。owner の条件（2026-11-29、進行役への依頼）「12/5 より前で cursor-agent が通るなら Grok」に従い、最小のプローブで cursor-agent（`grok-4.7-high`）が応答したことを確かめて、xAI の Grok に予約を変えた。最低条件: B（Anthropic）・発見 C と判定 C（Anthropic）と異なる model、新しい session、blind bundle。強化条件: 記録上、Phase A（Anthropic・OpenAI）・B・C（Anthropic）に Grok は関わっていない（PR #220 に cursor[bot] のレビューは無い）。owner が Draft PR に載せた個別計画レビュー（§5.1）2 件は OpenAI の ChatGPT だった（Phase D の前の owner のコメント、2026-11-29）ので、Grok は関わっていない。
- 発見 C / 判定 C 結論の事前閲覧・設計実装への関与: なし（入力は packet の固定入力だけで、本書・PR・§7 を読んでいない。設計・実装に関わっていない）。
- 担当・モデル: cursor-agent の新しい session（xAI、`grok-4.7-high`）。2026-11-29、約 8 分、tool の呼び出し 172 回、input 224,275・output 29,635・cache read 3,847,808 token。

## 9. Phase D

### Evidence の保存・引渡し確認（2026-11-29）

- 担当: Phase C の進行役の session（owner の指示「Blocker なし、Phase D やってマージして後始末して」、2026-11-29）。HEAD は C' の記録の commit `a13feba0` で clean、implementation head `329a0b1c` は HEAD の祖先で差分は本書だけ、PR の状態ブロックの `引き継ぐ commit` と implementation base / head が一致した。PR の timeline の新着は owner の Phase D 前レビュー 1 件（下）だけだった。
- 判定 C の evidence bundle: 取得案内の reference と期待 packageSha256 で、非仮想化の pwsh から fetch して `passed`（322 file）。全 EditMode 回帰の XML の root（`Passed`、total 2787、failed 0）、`LateDrop` の 3 つの process の record の C4 の行（`M.EditedTex@A` が `null`）、照合 script・合成 fixture の結果・停止の note を読めた。状態: **確認済み**（ローカル固定、未昇格）。
- C' blind bundle と Phase A snapshot: C' の起動の前に同じく fetch で `passed`、C' が読んだ（§8）。状態: **確認済み**（ローカル固定、未昇格）。
- C' の出力: 原文・指示書・stream-json の log の 3 file を同じ task に `evidence stage` で固定し、別の process の fetch で `passed`、原文を読めた。取得案内は同じ置き場（C' の出力の案内）。状態: **確認済み**（ローカル固定、未昇格）。
- 昇格しない理由: 読み手は全て同じ PC・同じ Windows ユーザーの session と owner で、Cloud・別 host の読み手は無く、owner の昇格の指示も無い（review-evidence「保存先とリモートへの配布」の既定）。保持は Storage の条件（task の終了 + 30 日）に従う。
- 未保存分: 無い。発見 C・判定 C・C' の所見と AC の根拠は本書（git 履歴）にあり、結論は harvest 先と program §5.3 に移した。
- Evidence の日次清掃 job: `pwsh tools/artifacts.ps1 evidence schedule status` が `passed`（登録あり、次回 2026-11-30 03:00）。job 自身の前回の結果は `partial`（blocked 17）で、この確認の基準の外なので直していない。

### 判定 C と C' の突き合わせ

- 答え: 判定 C（§7）は GO・答え 2、C'（§8）も record の観測の行から GO・答え 2 と読んだ。Q1〜Q5 と X の読みも一致した（`LateKeep` は答え 1、`LateDrop` は答え 2 で T8。Q2 は `EditedTex` も `SceneEdit` も後勝ち。Q5 は B の登録の後に A の id から載せた `EditedTex` が B の解除で `== null`、解除は例外なし、一覧は A だけ、C7 は v1）。写しの表で当たる行も両方とも「2」だけ。
- 阻害する指摘: 両方とも無し。後続へ移送する指摘も両方とも無し。発見 C の C-1（record の行の不足）は差し戻し 1 巡目で直り、判定 C と C' はその後の head `329a0b1c` を見た。
- 手順の逸脱と受容（owner の Phase D 前レビューの D-2）: 判定 C は照合 script を record の形に合わせて書く途中で原記録に当て、その後に合成 fixture S-1〜S-31 を通し、通った版で原記録に当て直した（§7）。§5 の「原記録へ当てる前に合成 fixture で一度通す」と順が違う。期待値は Phase A snapshot として先に固定され、最終の版の答えは途中の版と同じで、blind の C' が別の系列で同じ答えに着いたので、結論を退ける根拠にしない。手順どおりだったとは扱わない。
- C' が監査しなかった範囲（D-2）: §8 のとおり、完全 diff の全文、回帰の `unity.log` の全文、基準の round の確認点の全ての snapshot、合成の test の本文を C' は読んでいない。完全 diff の構造・契約は発見 C（1 回目と再レビュー）が §3 の責務マップ・§2.2 の操作の列と 1 行ずつ照合し、record の生の値は判定 C が fixture の定義から計算した照合で全て見た。規則の上で C' の全文の監査は判定の条件でなく（phase-c-prime.md は同じ test の再実行も求めない）、未監査の範囲は §8 に明記した。C' のやり直しはしない。
- 記録として残す別の事実（D-2）: 回帰の `step.json` は `failed`（`unity.log` の共有違反と Inconclusive 25。AC10 の受容 (2)）。Builds と回帰の Unity は XML の後に停止規則で止めた（自然終了ではない）。回帰の実行中に別の checkout の Unity が並行していた。driver の終了 code は取っていない。GO は XML の成立、record の終了行、基盤の `terminationConfirmed` に依る。「runner が正常に終わった」「2787 件が全て Passed」とは書かない（passed 2720、inconclusive 25、skipped 42）。

### PR のレビューへの対応

- owner の Phase D 前レビュー（2026-11-29、head `329a0b1c`。判定は「D の確認・harvest を条件にマージ推奨、差し戻しなし」）: D-1 は harvest の文言（実測の事実の新しい節の「途中で B を外した時」「含意」と、program §5.3 の「S4-4b への入力」）に入れた。D-2 は上の突き合わせに書いた。D-3 は上の Evidence の確認と、下の削除の確かめで扱った。個別計画レビュー 2 件の担当が ChatGPT だったことを §8 の独立性に書いた。

### harvest と後始末

- harvest: [CONTENT_DIRECTORY_BUILD_FACTS.md](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md) に「load の後の登録（Editor、6000.6.9f1）」の節と「測り直し」の harness（commit `329a0b1c`、driver の起動）を足し、冒頭の範囲の段落と、上書きの節の「測っていないもの」の「Scene を load した後に上書きを登録する順」「Play の途中の上書きの解除」の語を直した。[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「base と上書きの登録契約」の実測の在処、「時点」、「解除」に実測を足した（**禁止は解いていない**）。program §5.3 に結論と S4-4b への入力、§8 の S4-4a の行を完了に、S4-4b の行の参照を §5.3 に直した。
- 削除: spike の code（`Tests/Editor/Spikes/LateRegistration/`、`Tests/Spikes/OverlayProbes/` と folder の `.meta`）、driver の `tools/s44a-late-registration.ps1`、`ScenarioDriver.Tests.ps1` の走査の列と `-DryRun` の test、本書を次の commit で消す。製品の file は変えていない。git 履歴の `329a0b1c` に残る。
- task の終了（`workflow-task.ps1 end`）: マージの後に行う。
- 担当・モデル: Claude Code の session（Anthropic、Claude Opus 5.5）。
