# 同じ revision の単位を Play の途中に足した時の実測 — S4-4b-0

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。空欄を保存済み・引渡し済みと扱わない。

- type: `slice`（スパイク。[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4b の A1 が S4-4b の前に置いた行 S4-4b-0。分け方は §2.8）
- status: `D`（2026-12-03、Phase D が Evidence の保存・引渡しを確かめ、判定 C と C' を突き合わせ、harvest した。次の commit で本書と spike の code を消す。§9）
- branch: `claude/content-unit-append-spike`（PR の base は `develop`）
- implementation base commit: `fd4f84345bf2e0e9541ea1b635b1b7c83ab46e16`（`develop`、2026-12-03）
- implementation head commit: `5f82c51575f4c144dabfcf228cc86f660ec8820f`
- A3 凍結記録: 2026-12-03、owner が Phase A revision 0 の凍結を判断した（会話）。対象は本書の revision 0（A2 の 3 件、外部計画レビュー 2 巡、Phase C の観点の点検と読み直し、判定 C の照合の試行 2 回を反映した版。§2.11 の D-1 は同日に owner が推奨のとおり裁定）。次の担当は Phase B。凍結の commit はこの記録を含む commit で、SHA は PR の状態ブロックと起動指示で渡す
- risk: `high`（製品 code は変えない。答えが S4-4b の層の契約と、Stage II の配布単位の作り方（複製か共通の単位か）を owner と S4-4b の A1 が決める材料になる。Phase D まで test の制約の無い asmdef を 1 つ project に戻す。§3）
- owner: root（依頼者）
- created: 2026-12-03
- expires: 2027-01-31、または Phase D で harvest・削除した時点
- harvest to: [実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（新しい節「同じ revision の単位を load の後に足す（Editor、6000.6.9f1）」と「測り直し」）、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「base と上書きの登録契約」の「時点」「測った設定」（実測の在処を足す。**禁止は解かない**。解くのは製品の口で確かめる S4-4b）、[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §5.3 の配布粒度と §8 の S4-4b-0・S4-4b の行。実験の code は製品に残さず git 履歴に置く（S2-1・S4-4a と同じ）
- Phase A snapshot の取得案内・状態: ローカル固定済み（未昇格）。§5 の判定 C の合成の場合 S-1〜S-48 と期待する答え（README、`expectations.json`。内容は凍結の直前の commit `6be6e848` の §5 から機械的に切り出した）を task `s4-4b-0-content-unit-append` に `evidence stage` で固定し、別の process の `fetch` で 2 file の一致を確かめた（2026-12-03）。取得案内は A3 の統合担当がこの PC の手元の取得案内の置き場に置いた（reference と packageSha256 はそこにだけある）。引渡し先は判定 C の担当（と C'）で、Phase B には渡さない。照合 script 本体は判定 C の offline 実行で、snapshot に入れない。凍結の前の照合の試行（§5.1）の script と合成の record も入れない
- Phase B result snapshot / evidence bundle の取得案内・状態: Phase B result snapshot は別に作っていない（Phase B の結果は C' の blind bundle の `phase-b/result.md` に入れた）。判定の evidence は下の「判定 C の測定の run の証拠」
- C' blind bundle の取得案内・状態: ローカル固定済み（未昇格）。判定 C の判断担当が、所見を含まない 21 file（凍結版の §1〜§5（§5.1 を除く。`05374c6b`）、Phase A snapshot、本書の §6 の Phase B 結果と動作確認、本書を除いた base..head の完全 diff、判定 C の実行担当の証拠の 12 file をそのまま、C' 用の決定記録（なし））を task `s4-4b-0-content-unit-append` に `evidence stage` で固定し、別の process の `fetch` で 21 file の sha256 の一致を確かめた（2026-12-03）。取得案内はこの PC の手元の取得案内の置き場（Phase A snapshot と同じ所）に置いた。引渡し先は C' だけ
- 判定 C の決定の bundle の取得案内・状態: ローカル固定済み（未昇格）。判定 C の判断担当の照合 script、合成の S-1〜S-48 と測定の run への出力、記録の 7 file を同じ task に `evidence stage` で固定し、別の process の `fetch` で 7 file の sha256 の一致を確かめた（2026-12-03）。取得案内は同じ置き場。引渡し先は Phase D（owner）。所見を含むので C' には渡さない
- 判定 C の測定の run の証拠の取得案内・状態: ローカル固定済み（未昇格）。判定 C の実行担当が GO 候補 head `5f82c515` の測定の run（RunId `jc-20261203-a`。run の root 全体の zip と file ごとの sha256 の表）、`-DryRun` の `driver.jsonl`、全 EditMode 回帰（AC12）の XML・step・log、`ScenarioDriver.Tests.ps1` と `contract-audit.ps1` の出力の 12 file を task `s4-4b-0-content-unit-append` に `evidence stage` で固定し、別の process の `fetch` で 12 file の sha256 の一致を確かめた（2026-12-03）。取得案内はこの PC の手元の取得案内の置き場（Phase A snapshot と同じ所）に置いた。引渡し先は判定 C の判断担当。判定 C の所見を含まない
- 動作確認の run の証拠の取得案内・状態: 未保存（RunId `oc-20261203-a` の run の root と外部 root は、この PC の動作確認の worktree にだけある。`evidence stage` していない）。対象は implementation head `f74a1665` で、発見 C の差し戻しの修正で head が `5f82c515` に変わったので、GO 候補 head の判定の入力にはならない（§7）。B の差し戻しの限定の run（RunId `rB3`、§6「発見 C の差し戻し 1 巡目の修正」）も B の session の record で、判定の入力にしない
- 引継ぎ票:
  - 次の Phase・役割: Phase D（owner のマージ判断と、保存・引渡し・harvest・後始末）。判定 C は §7「判定 C（判断担当）」で GO、最終 C' は §8 で PASS（1 巡目）。
  - 次の作業: owner が §7 と §8 を突き合わせてマージを判断する。その後、[保存・引渡し確認](../../.agents/skills/osm-workflow/references/review-evidence.md#phase-d-の保存引渡し確認) で §0 の各 evidence（Phase A snapshot、判定 C の測定の run の証拠、判定 C の決定の bundle、C' blind bundle。どれもローカル固定済み・未昇格）の保存と取得案内を確かめ、harvest to の文書へ反映し、実験の code（§3）を製品から外して本書を削除し、task を終える。
  - 読む範囲: 全節（Phase D は §7・§8 の突き合わせと harvest のため全文を読む）。
  - 引き継ぐ commit: この票を含む commit（SHA は PR の状態ブロックで渡す）。implementation head は §0 の欄の SHA で、そこから引き継ぐ commit までの差は本書だけ。
  - 必要な権限: owner のマージ判断。repo の読み書き。Artifact Storage の `fetch`・`inspect`（と、保存に要るなら `evidence promote`）。
  - 停止規則: マージの判断と、残存リスク（§8 の「残存リスク」、§7 の後続の入力）の受容は owner が決める。
  - 引き渡さないもの: なし（C' は完了した）。
- 進行の条件（2026-12-03、動作確認から C' の完了まで。引継ぎ票を書き換えても残す）:
  - 各担当は進行役が CLI で非対話に起こす。owner は答えない。担当は owner・進行役に確認を求めず、判断が要る所は本書と skill の停止規則で止まり、止まった所と理由を本書の自分の節に書いて終える。
  - 担当は他の担当（session・CLI・subagent の担当）を起こさない。判定 C の実行担当と判断担当は進行役が別々に起こす。
  - 担当は自分の記録 commit を切って終える。push と PR の状態ブロックの更新は進行役が行う（担当は行わない）。

### 実測の方法

- base `fd4f8434` の code と文書を読み、`wc -l` と `grep` で確かめた。S4-4a の harness は `git show 329a0b1c:<path>` で読んだ。Unity は起動していない。

## 1. 目的と対象外

- 目的: 同じ source revision から別々に build した Content Directory（以下、単位）を、Editor の Play で最初の Scene と asset を load した後に足した時に、(1) 既に載せた物が壊れないか、(2) 単位どうしで id が重なる共通の物について、後の要求がどの単位の実体になり、状態を持つ共通の物が 1 つに保たれるか、(3) 足した単位から載せた物と、足した後に先の単位から載せた物に正しい class と値が付くか、(4) 起動の時に重ねた上書きの版が、後から足した単位で隠されないか、を Unity 6000.6.9f1 の実測だけで確かめる。その結果から、owner と S4-4b の A1 が、要求の時点に単位を足す層の契約（上書きとの順を含む）と、Stage II の配布単位を BuildSystem がどう作るか（共通の物を各単位に複製するか、共通の単位に分けるか）を、実装の前に決められるようにする。
- 利用者: OSMFramework の開発者（S4-4b と Stage II の配布単位を設計する owner と、それを実装する人）。本スライスに実行時の利用者の操作は無い。
- 対象外（所有する後続は §2.7）:
  - 製品の登録の口（`ContentDirectorySession`・`ContentDirectoryLayers`・`ContentRevisionGate`・`AssetManagement`）に層を足すこと、13 章の「時点」「個数」の禁止を解くこと。本スライスは製品 code を変えない。測るのは Unity の native の登録の答え。
  - 製品の build・publish・install・検証の経路で単位を作ること（宣言、`transport.json` の索引、installed cache）。単位の作り方（複製か共通の単位か）は本書の答えを見て決める。
  - 要求の時点の取得・install、合流・取消・進捗・期限（G25）、要求をまたぐ pin と revision の一貫。S4-4b。
  - 単位を Play の途中に外すこと。S4-4a が答え 2（外すのは終わりだけ）を出したので、本書は外さない。
  - Play に入った直後の domain reload の crash（Content の reset が Scene の統合の途中に解除を呼ぶ）。program §8 の S4-4d（§2.8）。
  - Player、Domain Reload 有効の Play、archive、性能の合否（record に残すが判断に使わない）。
- 現況（base `fd4f8434`）:

| 事実 | 出所 |
|---|---|
| 13 章の「個数」: base 1 つと上書き 0 か 1 つ。「時点」: 両方の登録を最初の load より前に終える（load の後の登録は禁止）。層は登録の口の引数だけで決まり、足す・外す member は無い | `unity/Assets/Docs/Architecture/13-resource-system.md:131-132` |
| 13 章「まだ保証しないこと」: 供給元は登録した session の層と snapshot の複製だけで、要求の時点の install は無い | 同 `:498` |
| program §5.3 の Stage II（目標）は、1 Scene の要求に、必要な Scene と依存を含む配布単位を索引で特定して取得する形。S2 を縮めた時に作らなかった。「目的別 build 同士を同時に登録する混ぜ方は主にしない」（共通 asset の実体が目的の数だけ増え、解除の寿命を決められない） | `docs/handoff/PLAY_CONTENT_RESOLUTION_PROGRAM.md:230`・`:237` |
| Unity 6.6 の build は自己完結で、別の build の出力を参照先に渡す入力は無い。重複を避ける案内は「各 asset を 1 つの build からだけ参照し、他の build からは実行時に root 経由で引く」 | 同 `:235` |
| 別々に build した directory の間で、共通の texture・material・prefab の file は同じ bytes。build の組み合わせで中身が変わるのは URP `Lit` の shader と script をまとめた file だけ（6000.6.0f1） | 同 `:231`、実測の事実「build をまたぐ同じ file」 |
| 同じ file を持つ 2 つの directory を両方登録すると、`Loadable` からは実体 1、Scene の直接参照からは実体 2。後から登録した側の解除が先の側の物を壊す | 実測の事実「同じ file を持つ 2 つの directory の登録」 |
| S4-4a: load の後に、同じ id で中身の違う file を持つ B を足すと、既載は壊れず、以後の要求は A の id からでも B の版（後勝ち）。途中の解除は A の id で取った物を壊す。測っていないもの: id も型も重ならない directory、後から足す directory が 2 つ以上、製品の口 | 実測の事実「load の後の登録（Editor、6000.6.9f1）」 |
| S4-4c: 解除しない 1 層の登録は Play に入る時の reload と Play の中の compile の reload で全て消える（1 層・Scene なし） | 実測の事実「登録の寿命（Editor、6000.6.9f1）」 |
| 製品の上書きは起動で base → 上書きの順に登録し、上書きにある id は base の版を選べない（後勝ちを契約にした） | 13 章 `:130`・`:133` |
| S4-4a の harness（`Tests/Editor/Spikes/LateRegistration/`: `LateFixture.cs` 304 行、`LateBuilds.cs` 493 行、`LateRounds.cs` 714 行、`LateVerdict.cs` 1,310 行、`LateVerdictTests.cs` 899 行）と probe の asmdef（`Tests/Spikes/OverlayProbes/`、probe 3 つ）、driver `tools/s44a-late-registration.ps1`。build は `BuildPipeline.BuildContentDirectory` を直接呼び、製品への依存は `BuildContentRoot` だけ | `git show 329a0b1c`（`git ls-tree` と `wc -l`） |
| 検証の基盤: `tools/Harness/Scenario.psm1` の (a) の操作（checkout の用意と事前確認、`Invoke-ScenarioTests`、run ごとの外部 root、証拠の退避、停止規則）。S4-4a が実機で通した | program §9.1、`tools/Harness/README.md` |

  - Unity 上では何も実行していない。
- UC ごとの利用者の入力: `なし`（開発時の宣言も実行時の操作も無い）。
- 自己点検: 目的は「実装の前に決められるようにする」で、利用者の入力を求めない。作る物は spike の harness と driver だけで、Phase D に消す（§4）。

## 2. 意思決定と受け入れ境界

### 2.1 用語

- **単位:** 同じ source の状態（以下 S）から、root の集合を変えて `BuildPipeline.BuildContentDirectory` で別々に build した directory。同じ `Library` で build する。U1・U2・U3 と、上書き O がある（§2.1.1）。
- **共通の物:** 2 つ以上の単位に入る asset（固定 GUID で同じ source）。共通の物の native の id は単位の間で等しい見込みで、AC1 が layout から確かめる。
- **足す:** 最初の単位の Scene と asset を load して保持した後に、別の単位を登録すること。S4-4a の「後の登録」と同じ。
- **round / record / 確認点 / 壊れた / 正しい class / 実体の数:** S4-4a の §2.1 と同じ定義（record は process ごとの JSONL、行ごとに flush。壊れたは load の直後の値からの変化と `== null`。正しい class は `GetComponents<Component>()` の列と probe の値の完全一致。実体の数は `EntityId.ToULong(GetEntityId())` の相異なる数を `Resources.FindObjectsOfTypeAll` と照合）。本書はこれを写して判定 C の正本にする（harness の定数から読まない）。component の値の比較（`JsonUtility.ToJson`）では、`UnityEngine.Object` を指す field（`_state`）の実行時の instance の id を比べず、参照は「null か、参照先の名前と `_tag`」に読み替える。`ProbeState` の値は `_tag`・`_value` で、serialize しない `_runtime` は「壊れた」と class の比較に入れない（A2 の F3）。
- **状態の共有:** 状態を持つ共通の物（`ProbeState` の ScriptableObject）の field を、round の code が実行時に書き換えた値（`_runtime`）が、別の経路で取った同じ物から読めること。読めれば「1 つ」、読めなければ「分かれた」。`_runtime` は、test の asmdef が probe の型を参照しないので reflection（field 名 `_runtime`、`int`、`NonPublic | Instance`）で読み書きし、field が見つからない・型が違う・例外の時は「観測できなかった（読みの失敗）」と書く（A2 の F8）。経路は **Loadable**（root の entry を `Loadable` で引いた物）と **直接参照**（Scene の `ProbeBoth` の `_state`）に分けて書き、答えにも分けて写す（A2 の F2）。

#### 2.1.1 fixture の定義（判定の期待値の正本）

S4-4a の fixture の folder・固定 GUID の決め方（folder からの相対 path の MD5）・marker・shader を写し、folder 名だけを `Assets/OsmSpikeUnit` に変える。

- **probe の型（namespace `OneStarMaker.Tests.Spikes.OverlayProbes`。S4-4a の 3 型を同じ GUID で戻し、1 型を足す）:** `ProbeBaseOnly`・`ProbeOverlayOnly`・`ProbeBoth`（`MonoBehaviour`、`_tag`・`_value`）と、新しい `ProbeState`（`ScriptableObject`、serialized の `_tag`・`_value` と、serialize しない `_runtime`（int、既定 0））。
- **asset（S）:** shader `SharedShader`。texture は読める・mipmap なし・非圧縮の RGBA32 で、`SharedTex`（16×16、S4-4a と同じ式）、`EditTex`（8×8 単色、S では (200, 40, 40, 255)）、`U1Tex`（8×8、(40, 200, 40, 255)）、`U2Tex`（8×8、(40, 40, 200, 255)）、`U3Tex`（8×8、(200, 200, 40, 255)）。shader は `SharedShader` のほかに、U3 だけが使う `U3Shader`（`SharedShader` と同じ作りで、別の固定 GUID と Object の名前 `OsmSpikeUnit/U3Shader`。variant の無い自作 shader は build をまたいで同じ bytes になるので、U3 が `SharedShader` を使うと U1・U2 と shader の file を共有する。A2 の F1）。material は `_MainTex` だけを持ち、`U3Mat`（→`U3Tex`）だけが `U3Shader`、他は全て `SharedShader`: `SharedMat`（→`SharedTex`）、`EditMat`（→`EditTex`）、`U1Mat`（→`U1Tex`）、`U2Mat`（→`U2Tex`）。`StateSo`（`ProbeState`、`_tag` = `state`、`_value` = 700）。`KeyTex`（8×8、(120, 120, 120, 255)。Scene から直接参照しない）。
- **Scene（root の GameObject 1 つに `Transform`・`MeshFilter`（built-in の Cube）・`MeshRenderer`・probe の順。加えて `StateHolder`（下）を持つ物は列の最後に置く）:**

| Scene（root の名前） | `sharedMaterials` | probe の列（`_tag`、`_value`） | `StateSo` の参照 |
|---|---|---|---|
| `SceneU1`（`U1Root`） | `SharedMat`、`EditMat`、`U1Mat` | `ProbeBaseOnly`（`u1.baseOnly`、101）、`ProbeBoth`（`u1.both`、102） | あり |
| `SceneU2`（`U2Root`） | `SharedMat`、`EditMat`、`U2Mat` | `ProbeOverlayOnly`（`u2.overlayOnly`、201）、`ProbeBoth`（`u2.both`、202） | あり |
| `SceneU1d`（`U1dRoot`） | `SharedMat`、`EditMat`、`U1Mat` | `ProbeBaseOnly`（`u1d.baseOnly`、111）、`ProbeBoth`（`u1d.both`、112） | なし |
| `SceneU3`（`U3Root`） | `U3Mat` | `ProbeBoth`（`u3.both`、302） | なし |

  - `StateSo` の参照は `ProbeBoth` の serialized の field `_state`（`ProbeState`。S4-4a の `ProbeBoth` に field を 1 つ足す）で持つ。`SceneU1d` と `SceneU3` の `ProbeBoth` は `_state` を空にする（共通の単位の形で、状態を持つ物を Scene から直接参照しない側。A2 の F4）。
- **単位の root の entry（root の asset は単位ごとに別の固定 GUID: `Root_U1` など）:**
  - U1: `SceneU1`、`SharedMat`、`EditTex`、`StateSo`。
  - U2: `SceneU2`、`SharedMat`、`EditTex`、`StateSo`（U1 と同じ共通の物を root にも持つ。自己完結の単位で、共通の物を複製する形）。
  - U1d: `SceneU1d`（`StateSo` を持たない。K と重ならない）。
  - U3: `SceneU3`（script の file を除いて U1・U1d・U2・K と重なる asset を持たない）。
  - K（共通の単位）: `KeyTex`、`StateSo`。状態を持つ共通の物を K だけに置き、Scene の単位（U1d・U3）は key で引く形。
  - O（上書き）: S の `EditTex` を (40, 200, 200, 255) に変えた状態（O の状態）で build した `EditTex` と `SceneU1`。O の build の後に `EditTex` を S に戻す。O は製品の上書きの記録（`OverlayBase`）を持たない（製品の口を通さない）。
  - O2: O の出力の全ての file を別の path に bytes のまま写した directory（上書きの積み直しの round だけが使う。A0 からの代替構成の指摘）。
- **build の順:** S で U1・U1d・U2・U3・K を build → `EditTex` を O の状態に書き換えて O を build → S に戻す → O を O2 へ写す。
- **版の読み:** `EditTex` は pixel の sha256（S と O の色から計算する）。Scene は root の名前。script の顔ぶれは U1 が `ProbeBaseOnly`・`ProbeBoth`・`ProbeState`、U1d が `ProbeBaseOnly`・`ProbeBoth`、U2 が `ProbeOverlayOnly`・`ProbeBoth`・`ProbeState`、U3 が `ProbeBoth`、K が `ProbeState`（layout の `SourceAssets` で確かめる）。

### 2.2 このスライスが答える問い

- このスライスが答える問い: 同じ source の状態から別々に build した単位を、最初の Scene と asset を load した後に足した Editor の Play で、既に載せた物は壊れず、足した後に載せた物は正しい class と値になり、id の重なる共通の物の実体と状態はどうなるか。起動の時に重ねた上書きの版は、後から足した単位で隠されるか。
- 成果の範囲: 「この PC、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、Enter Play Mode は Domain Reload 無効、`run-tests.ps1` の batch（`-nographics`）、loose file、合成 fixture 1 つ、全ての単位を同じ `Library` で build、製品の口と検証を通さない native の登録」に限る。record の先頭に書く。仕組みの推測は事実と分けて書く。
- round の種類（どれも 3 つの process で 1 回ずつ。計 24 の process）:

| round | 登録と操作の列 |
|---|---|
| `AloneU1` | U1 を登録 → `SceneU1` を load、`SharedMat`・`EditTex`・`StateSo` を U1 の root から `Loadable` で load → `StateSo` の `_runtime` に 41 を書く → 確認点（`StateSo` を U1 の root からもう一度 `Loadable` で引いた物と、`SceneU1` の `_state` の `_runtime` を読む。単独の基準）→ 全て離して解除（解除の直後に保持物の `== null` を記録） |
| `AloneU2` | U2 で同じ（`SceneU2`） |
| `AloneU3` | U3 を登録 → `SceneU3` を load → 確認点（class の列と値、`U3Mat` の `mainTexture` の pixel が `U3Tex` の色か。`StateSo` は引かない。単独の基準）→ 全て離して解除（外部の点検の F5） |
| `PreU`（対照） | U1 → U2 を登録（load の前）→ 以後は `LateU` と同じ操作の列: L0（`SceneU1` を load、`SharedMat`・`EditTex`・`StateSo` を U1 の root から load。保持する。`StateSo` の `_runtime` に 41 を書く）→ C0 → （足す登録は無い）→ C1 → L1（`LateU` の L1 と同じ）→ C2 → L2（`LateU` の L2 と同じ）→ C3 → 全て離して U2 → U1 の順に解除（各解除の直後に保持物の `== null` を記録）。`LateU` と違うのは U2 の登録の時点だけ（外部計画レビューの P1-2） |
| `LateU`（主） | U1 を登録 → L0（`AloneU1` と同じ load。保持する。`StateSo` の `_runtime` に 41 を書く）→ C0 → **U2 を足す** → C1 → L1（`SceneU2` を load、`SharedMat`・`EditTex`・`StateSo` を U1 の root と U2 の root から load、`SceneU1` の 2 つ目の copy を load）→ C2（各物の `EntityId`、既載と同じか、`StateSo` の各経路の `_runtime`）→ L2（L1 の物だけを離す。L0 の物は保持したまま。`UnloadUnusedAssets`、`StateSo` を U2 の root から load し直す）→ C3 → 全て離して U2 → U1 の順に解除（各解除の直後に保持物の `== null` を記録） |
| `LateDisjoint`（主） | K → U1d を登録（load の前）→ L0（`SceneU1d` を load、`KeyTex`・`StateSo` を K の root から load、`StateSo` の `_runtime` に 41 を書く）→ C0 → **U3 を足す** → C1 → L1（`SceneU3` を load、`SceneU1d` の 2 つ目の copy を load、`KeyTex`・`StateSo` を K の root から load）→ C2（`StateSo` の `_runtime`、`KeyTex` が既載と同じか）→ 全て離して U3 → U1d → K の順に解除（各解除の直後に記録） |
| `LateOverlay`（主） | U1 → O を登録（load の前。製品の上書きの順と同じ）→ L0（`SceneU1` を load、`EditTex` を U1 の root と O の root から load）→ C0（`EditTex` が O の版であること）→ **U2 を足す** → C1 → L1（`EditTex` を U1・O・U2 の各 root から load、`SceneU1` の 2 つ目の copy を load、`SceneU2` を load）→ C2 → 全て離して U2 → O → U1 の順に解除（各解除の直後に記録） |
| `LateOverlayRestack`（主） | `LateOverlay` の C2 までと同じ → **O2 を足す**（上書きを単位の後に積み直す）→ C4 → L3（`EditTex` を U1・O・U2・O2 の各 root から load、`SceneU1` の 3 つ目の copy を load）→ C5 → 全て離して O2 → U2 → O → U1 の順に解除（各解除の直後に記録） |

- 終わりの解除の後の保持物の記録は帰属の手がかりとして添えるだけで、答えに使わない（途中の解除は S4-4a が答えた）。
- 「足す」は、round の code が `UnityContentDirectoryBackend` の登録を呼ぶ。Scene の load は S4-4a の §2.2 の (l) と同じく、`SceneManager.LoadSceneAsync(LoadableSceneId, additive)` を 1 つずつ呼び、前後の Scene の一覧の差から新しい copy を決める。
- どうすればこの問いに誤った答えを出せるか（C と C' はこれを探す）:
  - (a) 危険な条件が fixture に入っていない: U1 と U2 の共通の物が同じ id でない、script をまとめた file が U1 と U2 で同じ bytes、O の `EditTex` が S と同じ bytes、U3・K・U1d が script の file 以外で重なる、上書きが足す単位の参照しない物だけを編集している（O の `EditTex` は U2 の `SceneU2` も参照する共通の物にした）。前提 P1〜P5（AC1）で確かめ、満たさなければ未判定。
  - (b) 足すつもりの登録が L0 の load より前に走る（record の行の順で照合。違えば未判定）。
  - (c) 前の Play の物が残る（1 process 1 round、Play の回数 1 を record の先頭に書く）。
  - (d) 製品の起動が directory を登録する（前提 P0: 最初の登録の前に `ContentLoadManager.GetContentDirectories()` が 0 件、fixture の名前の物が 0 件）。
  - (e) 状態の共有を、serialize された値（`_value`）で読む、または `UnloadUnusedAssets` で全ての参照を離した後に読み直して「分かれた」と読む。読むのは serialize しない `_runtime` だけで、書き換えは L0 の後の 1 回だけ、比べる間は書いた物を強い参照で保持する。
  - (f) 偽 null を `?.`・`is null` で見落とす。Missing の component が列から落ちて見えない（列の長さと `== null` を数える）。
  - (g) 終了行の無い record の、切れる前の行で肯定の答えを出す。
  - (h) 否定の結果を harness の失敗として未判定に落とす（単独の基準と対照が成り立っていれば答えに入れる）。
  - (i) 対照（`PreU`）が実測の事実（同じ file の 2 つの directory: `Loadable` から実体 1、直接参照から 2）と違うのに、`LateU` の差を足したことのせいにする。直接参照の経路の状態の分かれは load の前に登録しても出る見込み（13 章「実体の重複」）なので、`PreU` と同じなら足したことのせいにしない。
  - (j) Unity の Error・Exception を握りつぶす（`LogType.Log` を含めて発生順に記録）。
  - (k) B が書いた補助の判定 code の誤りを答えにする（判定 C は record の観測の行から自分で読む。§5）。
  - (l) 描画（shader の variant）を問いに含める。`-nographics` の batch では variant の欠けが見えないので、本書は描画を測らない（答えに「描画は未測」と書く）。

### 2.3 進める最低条件

**不変条件（起きてはいけないこと）**

| ID | 守る主張 | 主張を崩しうる経路と、探索した境界 |
|---|---|---|
| N1 | 答えは、P0〜P6 が登録の前の record で成り立ち、round が読んだ単位が第 1 process の build の出力と digest で同じだと照合できた実行からだけ出す | (1) 共通の物が単位の間で別の id になる（layout の `ObjectId`・`SceneId` を P1 で照合）。(2) script の file が同じ bytes（probe の型の集合で差を作り P2 で確かめる）。(3) O の書き換えが import されない（P3）。(4) U3・U1d・K が script の file 以外で互いに file を共有する（自作 shader の共有を含む。P4）。script の file が衝突しない時に、答え D を「script の file が衝突しても足せる」と読む（P6 の値を答えに添える）。(5) build の順の途中で S に戻らず、後の単位に O の状態が入る（P5: U1・U2 の `EditTex` の file の sha256 が等しい）。(6) 前の実行の出力（run id ごとの外部 root と開始時の digest の照合）。探索した境界: S2-0・S2-0b・S2-1・S4-4a の harness と実測。未確認: `ProbeState` を足した fixture で script の file の差が P2 のとおりに出るか（AC1 が確かめる） |
| N2 | 答えは、round の process 自身がその process の最初の Play で書いた record の生の値と、その process の Unity の log だけから出す。否定の結果と観測できなかった結果を、未判定や肯定に読まない | (1) Domain Reload 無効で前の Play の物が残る。(2) 製品の起動が登録する（P0）。(3) 落ちた round の切れる前の行で肯定する。(4) 対照の不一致を見ずに差を帰す（AC3 を先に満たす）。(5) 補助の判定 code の誤り（§5）。(6) log の取りこぼし。(7) 観測できなかった物を無傷・1 つ・正しいに数える。探索した境界: S4-4a の §2.2 の「誤った答えの出し方」と判定の表。(8) `_runtime` の読みを誤って常に 0 にし、状態が「分かれた」と出る（単独の基準 AC2 で Loadable の別の要求から 41 が読めることを先に確かめ、読めなければ未判定）。未確認: `-nographics` の batch で `ScriptableObject` の `_runtime` が Loadable の別の要求から読めるか（AC2 が確かめる） |
| N3 | Phase B の commit が変える file は §3 の file だけで、製品の code・設定・tracked の asset を変えず、実験の asset・process を repo と PC に残さない | S4-4a の N3 と同じ経路（fixture の folder と `.meta`、Build Target と Enter Play Mode の設定、Unity の起動が書き換える tracked の file、Unity の process の残り、probe の asmdef が Phase D まで SampleGame の compile に入る）。範囲: git が追跡する file、fixture の folder、外部 root の外 |

**成立条件（起きなければならないこと）**

| ID | 条件 |
|---|---|
| E1 | 準備: U1・U1d・U2・U3・K・O を build して O2 を写せ、P0〜P6 と、build の出力の棚卸し（名前・size・sha256）と digest が record にある |
| E2 | 基準: `AloneU1`・`AloneU2`・`AloneU3`・`PreU` が 3 つの process ずつ record にあり、単独の基準と対照が成り立つ |
| E3 | 答え: `LateU`・`LateDisjoint`・`LateOverlay`・`LateOverlayRestack` が 3 つの process ずつ record にあり（終了行まで、または §2.5 の判定の表で答えが決まる所まで）、§2.5 の答え A・D・O（O-B の時は R も）が一意に読める |

### 2.4 受け入れ条件

- **AC1（E1・N1）準備:** 第 1 process が fixture を固定 GUID で作り、§2.1.1 の順で build し、棚卸しと `ContentLayout.json` から次を登録の前に record に書く。P1: U1 と U2 の両方にある `SharedMat`・`SharedTex`・`SharedShader`・`EditTex`・`EditMat`・`StateSo` の `ObjectId` が等しく、file の sha256 が等しい。P2: script をまとめた file が U1 と U2 にあり id が同じで sha256 が違い、`SourceAssets` の probe の型が §2.1.1 の顔ぶれと一致する。P3: O の `EditTex` の file の sha256 が U1 の `EditTex` と違い、`ObjectId` が等しい。P4: U3・U1d・K の file のうち、§2.1.1 の asset を含む file（layout で決める）が、script をまとめた file を除いて単位の間で重ならず、U3 の asset を含む file は U1・U2 とも重ならない。単位の間で同じ名前の他の file は、名前・sha256・同じ bytes か衝突かを記録する（外部の点検の F10）。P5: U1 と U2 の `EditTex` の file の sha256 が等しく、O2 の全ての file が O と名前と sha256 で等しい。P6（値の記録。真偽の前提ではない）: script をまとめた file が U3・U1d・K のそれぞれにあるか、その native id が互いに衝突するか、衝突する組の sha256 が違うか、を layout と棚卸しから書く（答え D の範囲を決める。外部計画レビューの P1-3）。終わりに fixture の folder を消し、process の前後の `git status --porcelain` が同じ。判定は補助の判定 code の純粋な関数が record の生の値から決める。不合格の例: P1 で `StateSo` の id が U1 と U2 で違う → 未判定（共通の物の id が重なる前提が崩れ、問いが立たない）で Phase A へ戻す。
- **AC2（E2・N2）単独の基準:** `AloneU1`・`AloneU2`・`AloneU3` の 3 つの process の全てで（`AloneU3` は `StateSo` の項目を除く）、終了行があり、操作が全て成功し、段の Error・Exception・Assert が 0 件で、版・class の列と値・pixel・実体の数（載せた物ごとに 1）・`StateSo` の `_value` が fixture の定義と一致し、`StateSo` の `_runtime` が Loadable の別の要求から 41 と読め（読めない時は `_runtime` の読みが成り立たないので未判定）、`_state`（直接参照）の `_runtime` を記録し（0 でも AC2 は満たす。単独で既に分かれる事実として後の比較の基準にする）、process の間で §2.5 の一致の集合が一致する。不合格の例: `AloneU2` で `ProbeOverlayOnly` の位置が Missing → 未判定。
- **AC3（E2・N2）対照:** `PreU` の 3 つの process の全てで、AC2 の終了行・操作の成功・Error・Exception・Assert 0・process の間の一致を引き継ぎ、record の操作の列が `LateU` と U2 の登録の時点の他は同じで（行の種類と順で照合する）、加えて C2 で、`Loadable` の `SharedMat`・`EditTex`・`StateSo` が U1 の id と U2 の id から同じ `EntityId`を満たす（`SceneU1` と `SceneU2` の class は記録し、誤りは未判定にせず §2.5 の T13 で読む）（実測の事実「同じ file を持つ 2 つの directory の登録」の `Loadable` の実体 1 を再現する）。直接参照の実体の数（`SharedMat`・`SharedTex`・`SharedShader`・`EditMat`・`EditTex` が 2 以下）と `StateSo` の直接参照と `Loadable` が同じ実体か、`StateSo` の各経路（§2.5 の Q3 の経路の名前）の `_runtime` と Q2 の値は記録して `LateU` の対照にし、再現の条件にしない（直接参照の数は 6000.6.0f1 の実測で、`ScriptableObject` は測っていない）。不合格の例: U1 の id と U2 の id の `SharedMat` が別の `EntityId` → 未判定（6000.6.9f1 で対照の答えが変わった事実として owner へ返す）。
- **AC4（E3・N2）`LateU`:** 3 つの process の全てで、record に、登録の順（U1 の登録の結果の行が L0 の最初の load の開始行より前、U2 の登録の開始行が C0 の行より後）、L0 の各物の load の直後の値、U2 の登録の結果（例外、一覧の件数、handle ごとの root の `BuildIdentity`）、C1・C2・C3 の壊れた項目、L1・L2 の各要求の結果（版、`EntityId`、既載と同じか、class の列と値、参照の内容、`StateSo` の `_runtime`）、終わりの解除の結果と一覧の件数、段ごとの Error・Exception がある。または §2.5 の判定の表で答えが決まる所まである。合格の例: U2 を足した後に U2 の id から取った `StateSo` の `_runtime` が 0（既載と別の実体。状態は「分かれた」と読める）。不合格の例: U2 の登録の開始行が L0 の最初の load より前 → 未判定。
- **AC5（E3・N2）`LateDisjoint`:** 3 つの process の全てで、AC4 と同じ種類の行（K・U1d・U3 の登録、C0〜C2、L1 の各要求の結果、`SceneU1d` の 2 つ目の copy の class、K の root から引いた `StateSo` の `_runtime` と既載と同じか、終わりの解除）がある。合格の例: U3 を足した後に load した `SceneU1d` の 2 つ目の copy の `ProbeBaseOnly` が正しい（U3 の script の file が U1d の型を隠さない）。
- **AC6（E3・N2）`LateOverlay`:** 3 つの process の全てで、C0 で `EditTex` が U1 の id と O の id から O の版であり（`SceneU1` の 1 つ目の copy の `EditMat` の `mainTexture` の版も記録する）、C1・C2 の壊れた項目と、L1 の各 id の `EditTex` の版、`SceneU1` の 2 つ目の copy の `EditMat` の `mainTexture` の版、`SceneU2` の `EditMat` の `mainTexture` の版、各要求が L0 で保持する `EditTex` と同じ `EntityId` か、がある。C0 で O の版でない record は未判定（上書きの前提の不成立）。合格の読みの例: U2 を足した後に U1 の id から取った `EditTex` が S の版 → 答え O-B（後から足した単位が上書きを隠す）。
- **AC7（E3・N2）`LateOverlayRestack`:** 3 つの process の全てで、`LateOverlay` の C2 までの行（前段。U2 の root からの `EditTex` を含む）に加えて、O2 の登録の開始行（前段と後段の境）、O2 の登録の結果（例外とその message、一覧の件数）、C4・C5 の壊れた項目、L3 の各 root の `EditTex` の版、`SceneU1` の 3 つ目の copy の `EditMat` の `mainTexture` の版がある。
- **AC8（N2）判定の語の写像:** 補助の判定 code の単体 test（Unity を使わない合成の record）が、§2.5 の判定の表の全ての行に 1 件以上の record を持ち、判定の表と下の (r1)〜(r17) の期待どおりの答えを返す（突き合わせるのは B の単体 test で、record は B が自分で作る。§5 の判定 C の合成の場合 S-1〜S-48 は B に渡さず、判定 C が凍結版から照合を書いて突き合わせる）。欠けた値を既定値で埋めて肯定の答えにしないことを、問ごとに 1 件以上で固定する。加えて次の合成の record を必ず持つ（外部計画レビュー 1 巡目と 2 巡目の P1）: (r1) `LateOverlay` が全て正常で Q5 = O-B、`LateOverlayRestack` の前段も O-B、O2 の登録が例外 → 答え O は O-B、R は積めない。(r2) 同じ前段で、O2 の登録の後に Error が 1 件 → O-B、積めない。(r3) 同じ前段で、O2 の登録の後に落ちた → O-B、積めない。(r4) `LateOverlay` と前段の Q5 が全て O-A で、O2 の登録が例外 → O-A、R は読まない（O2 の失敗は添えるだけ。GO の条件に入れない）。(r5) `LateOverlay` の操作・class・log が正常で、U2 の root からの `EditTex` だけがどの版でもない → O-C。(r6) `LateOverlayRestack` の前段の Q5 が全て O-A で、`LateOverlay` は O-B → 答え O は O-B（6 中 3）、R は未判定（前段に O-B の record が無い）。(r7) Q6 の 1 つの要求の pixel が読めない → 積めない（戻るにしない）。(r8) `LateOverlay` が 3 つとも O-A で、前段の 1 つが O-B → 答え O は O-B（6 中 1）。(r9) `LateOverlay` が O-A で、前段の 1 つで U2 を足した後に Error が 1 件 → O-C（6 中 1）。(r10) `LateOverlay` が O-A で、前段の 1 つが U2 の登録の開始行の後に切れた → O-C（6 中 1）。(r11) 前段の 1 つで C1 の既載が壊れた → O-C。(r12) `LateU` の 1 つの process だけで足した後に Error が 1 件、他の 2 つは A1 の条件 → A3（3 中 1）。印を付けず、取り直しで消さない。(r13) `LateU` で U2 の root から引いた `StateSo` の型が `ProbeState` でなく `_runtime` が読めない → A3（T4。欠落の U2 にしない）。(r14) `LateU` の C2 の読みで例外が log に出て C2 の行が 1 つ無い → A3（T6。同じ record の U2 より T を先に読む）。(r15) 足した後に `Assert` だけが 1 件 → A3（T6）。(r16) `LateOverlayRestack` の後段の O2 の root からの `EditTex` の行だけが無く、他は全て `O` → R は未判定（U2。残りから戻るにしない）、答え O は前段のとおり。(r17) 前段の 1 つの record で U1 の root からの `EditTex` の行が無く、残りの項目に `S` がある → その record は答え O で U2（O-B にしない）、R の record にも数えない。この test は写像を守るだけで、判定 C の読みの代わりではない。
- **AC9（N2）Play の条件:** 全ての round の record の先頭に、Domain Reload 無効、Active Build Target が StandaloneWindows64 の Player、その process の Play の回数が 1、run id と head が第 1 process と同じ、round の開始時に取り直した単位の digest が第 1 process の値と同じ、が書かれている。違う record は未判定。
- **AC10（N3）残さない:** Phase B の commit が変える file が §3 の file だけである（`git diff --stat <implementation base> <implementation head>`。Phase A の commit が変えた本書と program は除いて読む）。測定の run の全ての case で、基盤の `after.*` の `git status --porcelain` が空で、基盤の台帳に終了を確かめていない Unity の process が無い。
- **AC11（N3）基盤の境界:** driver（`tools/s44b0-unit-append.ps1`）が `Scenario.psm1` だけを import し、`ScenarioDriver.Tests.ps1` の走査の列に足して `Get-DriverScanFindings` が 0 件、`-DryRun` が Unity を起動せずに case の列（`Builds`、24 の round（8 種 × 3）、`Verdict`）を順に通す。
- **AC12（全体）全 EditMode 回帰:** GO 候補 head で `pwsh tools/run-tests.ps1` の XML の failed 0 と root result `Passed`。S4-4a の AC10 と同じ除外（S5-0 の再試行の上限を超えた `ContentStagingMove.Move` の access denied で、呼び手が `BuildContentCoordinator` か `ContentTransportPublisher` の物だけ。test の名前と message を判定の記録に挙げる）。

### 2.5 各問の答え、スパイクの答え、判定定義

- **観測の値（全ての問で同じ）:** 版は `O` / `S` / `他`（O でも S でもない pixel）/ `読めない`（pixel を読めない）/ `失敗`（load が例外か null）のどれか。値「観測できなかった（どの操作の後か）」は、その前に操作の失敗の行がある時だけ許す。行が無いことと、前に失敗の行の無い「観測できなかった」は **欠落** で、U2 として読む（否定にも肯定にも数えない）。`_runtime` の読みで、返った物の型が `ProbeState` でない・script が null の時は Q4 の誤り（T4）、型が正しいのに reflection が失敗した時は欠落（U2）。
- **各問の答え（主の round の観測から機械的に決める）:**
  - **Q1 既載の無傷（主の round の、足した後の確認点。`LateOverlayRestack` は前段（O2 の登録の開始より前）と後段（後）を分けて読む）:** 無傷 / 壊れた（物・項目・確認点）。
  - **Q2 共通の物の実体（`LateU` の C2。`PreU` の C2 を対照として並べる）:** `SharedMat`・`EditTex`・`StateSo` ごとに、U1 の root と U2 の root から引いた 2 回の要求（P1 により渡す id の値は同じ。要求の id はどの単位から読んだかを示さない）を、次の順で読む。どちらかが失敗か版が `S` 以外の物（`EditTex`）なら (iv) **不成立**。どちらも既載と同じ `EntityId` なら (i) **既載に寄る**。どちらも同じで既載と別なら (ii) **新しい 1 つ**（既載を含めれば実体は 2 つ）。2 回が別の `EntityId` なら (iii) **揺れ**（U4）。Q2 は「既載を壊さずに足せるか」の材料で、「共通の物の実体が常に 1 つ」の保証として読まない。
  - **Q3 状態（`LateU` と `PreU` の C2・C3。経路ごと）:** `StateSo` の `_runtime` を、Loadable の経路（U1 の root、U2 の root、L2 の U2 の root）と直接参照の経路（`SceneU1` の 1 つ目と 2 つ目の copy の `_state`、`SceneU2` の `_state`）に分けて読む。`PreU` は U2 の登録を L0 の前に置く以外は `LateU` と同じ操作の列なので（§2.2）、経路は同じ名前どうしで対応する。対照の値は、`PreU` の 3 つの process で一致した経路だけに使い、揺れた経路は「対照が揺れる」と書いて足したことのせいにしない。対照が 41 で `LateU` が 0 の経路を **足したことで分かれた**（T7）とする。対照が 0 で `LateU` が 41 の経路は「足して 1 つになった」と書き、A2 にしない。対照が 0 の経路は「対照でも分かれる」と書く。
  - **Q3d 共通の単位の状態（`LateDisjoint` の C2）:** K の root から引いた `StateSo` が既載と同じ `EntityId` で `_runtime` が 41 なら **1 つ**、それ以外は **分かれた**。`KeyTex` の観測は記録だけで、答えに使わない。
  - **Q4 足した後の class（主の round で足した後に載せた全ての物。`LateOverlayRestack` は前段と後段を分けて読む）:** 正しい / 誤り（Scene、位置、型。足した単位の Scene か、足した後の先の単位の Scene かを分ける）。`StateSo` の要求は、返った物の型が `ProbeState`、script が null でなく、`_tag`・`_value` が §2.1.1 のとおりの時に正しい。
  - **Q5 上書きの版（`LateOverlay` の C2 と、`LateOverlayRestack` の前段の C2）:** 観る物は、U1・O・U2 の各 root から引いた `EditTex`（同じ id でも要求ごとに別の観測として読む）と、`SceneU1` の 2 つ目の copy の `EditMat` の `mainTexture`。ただし C0 で `SceneU1` の 1 つ目の copy の `mainTexture` が既に `S` の record では、Scene の copy の経路を Q5 から除き「直接参照は上書きの前から S」と添える（足したことのせいにしない）。観る物が全て `O` なら **O-A**、どれかが `S` で残りが `O` か `S` なら **O-B**（後から足した単位が上書きを隠す）、どれかが `他`・`読めない`・`失敗` なら **O-C**。各要求が L0 で保持している `EditTex` と同じ `EntityId` かを記録して添える（全てが同じなら、保持中の実体が返っただけで、足した時点で未 load の上書きの物が隠されるかは測っていない）。`SceneU2` の `EditMat` の版（直接参照は自分の単位の中で解決する見込みで S）は添える。
  - **Q6 積み直し（`LateOverlayRestack` の後段。C4・C5）:** 観る物は、U1・O・U2・O2 の各 root からの `EditTex` と `SceneU1` の 3 つ目の copy の `EditMat` の `mainTexture`（C0 で 1 つ目の copy が `S` なら Q5 と同じく除く）。全てが `O` なら **戻る**、どれかが `S` で残りが `O` か `S` なら **戻らない**、O2 の登録の失敗・後段の操作の失敗・後段の既載の破損（C4・C5）・後段の class の誤り・X-R が 1 件以上・後段で落ちた・どれかが `他`・`読めない`・`失敗`、のどれかなら **積めない**（どれに当たったかを添える。O2 の登録の例外の message を記録し、同じ `BuildIdentity` の二重を理由に拒まれた時はそれを添えて区別する）。保持中の実体と同じ `EntityId` かを Q5 と同じく添える。
  - **X 段の Error・Exception・Assert:** 足す登録の開始行から終了行までの件数（`LogType` の `Error`・`Exception`・`Assert`。`Warning` の件数は添える）。`LateOverlayRestack` は U2 の登録の開始行から O2 の登録の開始行の前まで（X。前段）と、その後（X-R。後段）に分ける。足す登録の開始行より前の件数は、その record の前提の外れ（U1）として読む。
- **スパイクの答え（4 つ。どれも Q と X と「描画は未測」を添える）:**
  - **答え A（同じ revision の複製の単位）:** `LateU` と対照 `PreU` から。A1 **既載を壊さずに足せる**（Q1 無傷、Q4 正しい、Q2 が不成立でない、Q3 で足したことで分かれた経路が無い、X が 0。Q2 の値と、対照でも分かれる経路を必ず添える）/ A2 **足せるが、足したことで状態が分かれる**（A1 の条件のうち Q3 だけが外れる。分かれた経路を添える）/ A3 **この fixture と順では足せない**（Q1 壊れた、Q4 誤り、Q2 不成立、X が 1 件以上、操作の失敗、落ちた、対照でも class が誤り）。
  - **答え D（共通の単位と、それと重ならない単位）:** `LateDisjoint` から。D1 **足せる** / D2 **足せるが共通の単位の状態が分かれる**（Q3d だけが外れる）/ D3 **この fixture と順では足せない**。D の答えには、AC1 の P6 が示した script の file の条件（U3 と U1d・K の script の file の native id が衝突して bytes が違う / 衝突しない）を必ず添える。衝突しない時の答えは、その範囲の結果として区別する。
  - **答え O（上書きの後に単位を足す）:** `LateOverlay` の 3 つの record と `LateOverlayRestack` の前段の 3 つの record、計 6 つから読む（前段は `LateOverlay` の C2 までと同じ操作なので、答え O の試料として数える）。
  - **答え R（積み直し）:** `LateOverlayRestack` の後段から、答え O と別に出す。前段の Q5 が O-B だった record の後段だけから Q6 を読む。前段の Q5 が O-B の record が 1 つも無ければ R は **未判定**（積み直しの前提が record に出なかった）。後段の事象は R だけに入り、答え O を変えない。答え O が O-A か O-C の時、R は読まない（後段の観測は添えるだけで、写しの表に使わない）。
- **前提の外れ（U1）が未判定にする範囲（外部の点検の F10、照合の試行）:**

| 前提 | 外れた時に未判定にする答え |
|---|---|
| build できる、P0、開始時の digest、どれかの record の AC9、AC10 の `git status`（第 1 process の record と `Builds` の case の基盤の記録） | 全て |
| P1、P2、P5 の U1・U2 の `EditTex` の一致、`AloneU1`・`AloneU2` の AC2 | A・O・R |
| P3 | O・R |
| P5 の O2 の一致 | R |
| P4、`AloneU3` の AC2 | D |
| `PreU` の AC3（class を除く） | A（T13 に当たる `PreU` の record があれば A3 を採る） |
| record の前提（開始行が無い、登録の順が round の定義と違う、最初の登録の失敗、L0 の操作の失敗、L0 と C0 の観測が fixture の定義と違う（`LateOverlay`・`LateOverlayRestack` の C0 は root からの `EditTex` が O の版。Scene の copy の `mainTexture` は記録だけで照合しない）、足す登録の開始行より前の X） | その record を採らずに 1 回だけ取り直す。取り直しも外れれば、その record を読む答え（`LateOverlayRestack` は O と R）を未判定にする。ただし同じ答えの他の record に T があればその値を採り、外れた record の数を添える（読み直しの m1） |

- **判定の表（record ごと、答えごとに、U1 → T → U2〜U4 の順に読む。T の「足せない」は、その record が読まれる答えの最も悪い値（A3・D3・O-C）を指す。外部の点検の F1 と、読み直しの B1）:**
  - Q の観る項目に欠落が 1 つでもあれば、その Q は値を持たない（欠けた項目を除いた残りで計算しない）。
  - 欠落に依らずに当たる T: T1〜T6、T10 のうち観測できた項目に `他`・`読めない`・`失敗` がある物、T11 のうち事象（O2 の登録の失敗、後段の操作の失敗・破損・class の誤り・X-R・落ちた）と観測できた項目の `他`・`読めない`・`失敗`、T13。これらは同じ答えの U2・U4 を抑える（その答えの最も悪い値なので、欠落が更に悪い値を隠すことが無い）。
  - その Q の項目が全て観測できた時だけ当たる T: T7・T8・T9・T12（と、上に入らない T10・T11）。これらは同じ答えの別の Q の U2 を抑えない（欠落が更に悪い値を隠しうる）。ただし T7 は Q2 と独立に観測でき、Q2 の揺れは不成立より良い値なので、同じ record の U4 だけを抑える。
  - T に当たらず、その答えが読む Q が値を持たない時は U2。抑えるのは同じ答えの中だけで、別の答え（`LateOverlayRestack` の O と R）には及ばない。

| 行 | record の状態 | 答え |
|---|---|---|
| U1 | 上の前提の表の外れ | 表の範囲のとおり |
| T1 | 操作の失敗（足す登録、足した後の load・unload・`Release`・`UnloadUnusedAssets`、終わりの解除、解除の後の一覧が 0 件でない）。`LateOverlayRestack` は前段の分 | 足せない（A3 / D3 / O-C） |
| T2 | 終了行が無く、最後の行が足す登録の開始行かそれより後（落ちた・止めた）。`LateOverlayRestack` は最後の行が前段にある時 | 足せない（止まった所を添える） |
| T3 | Q1 壊れた（`LateOverlayRestack` は前段） | 足せない |
| T4 | Q4 誤り（`LateOverlayRestack` は前段） | 足せない |
| T5 | Q2 不成立（`LateU`） | A3 |
| T6 | X が 1 件以上（`LateOverlayRestack` は前段の X） | 足せない |
| T7 | Q3 で足したことで分かれた経路がある（`LateU`） | A2 |
| T8 | Q3d が分かれた（`LateDisjoint`） | D2 |
| T9 | Q5 が O-B（`LateOverlay` と `LateOverlayRestack` の前段） | O-B |
| T10 | Q5 が O-C（`LateOverlay` と `LateOverlayRestack` の前段） | O-C |
| T11 | `LateOverlayRestack` の後段（前段の Q5 が O-B の record だけ）が、Q6 の積めないに当たる | R の積めない（当たった物を添える。答え O は変えない） |
| T12 | `LateOverlayRestack` の後段の Q6 が戻らない（前段の Q5 が O-B の record だけ） | R の戻らない |
| T13 | 対照 `PreU` で、`SceneU1` か `SceneU2` の class が誤り（外部の点検の F7） | A3（対照でも壊れる。足したことに依らないと添える） |
| U2 | 終了行があるのに必須の行（確認点、各操作の結果、各要求、class の列、計数、`_runtime`、一覧）が欠落・重複・順が逆・未知の値。`LateOverlayRestack` の後段だけの欠落は R だけを未判定にし、前段は O の試料として読む | 未判定 |
| U3 | 終了行が無く、最後の行が足す登録（`LateOverlayRestack` は U2 の登録）の開始行より前。`PreU` は終了行が無い時 | その試行を採らない（1 回だけ取り直し、取り直しも同じなら、`PreU` は AC3 の外れ（U1）、他は未判定として B へ戻す） |
| U4 | Q2 が揺れ | 未判定 |

- **record をまたぐ集約（外部計画レビュー 2 巡目の P1-1・P1-2）:** 各答えは、その答えが読む record（取り直しの前と後の record を含め、採った全ての record）のそれぞれを判定の表で読み、最も悪い物（A3 > A2 > A1、D3 > D2 > D1、O-C > O-B > O-A、積めない > 戻らない > 戻る）を採り、その値に当たった record の数と、数えた record の総数を添える（例: 「A3（3 中 1、T6）」）。総数に数えるのは判定の表で読めた record で、record の前提の外れ（取り直しも外れた物）と U3 の record は総数から外し、その数を別に添える。答え A が読む record は `LateU` と、T13 を読む `PreU` の record である。T1〜T13 は全て否定の観測として扱い、1 つの record でも出れば、他の record や取り直しが正常でもその否定を消さない。U2・U4 の record と T に当たる record が同じ答えにある時は T の値を採り、未判定の record の数を添える。T に当たる record が無く U2・U4 の record がある時は未判定。落ちた record（T2）は印の比較に入れず、取り直さない。U3 の取り直しも U3 だった時と、record の前提の外れの取り直しも外れた時は、同じ答えの他の record に T（T1〜T13 のどれでも）があればその値を採る。
- 操作の失敗か record の切れ目の後で観測できなかった物は「観測できなかった（どの操作の後か）」と書き、無傷・正しい・1 つ・戻るに数えない。証拠の不足（U の行）と、native の否定の結果（T の行）を混ぜない。
- **process の間の一致（基準・対照の AC2・AC3 と、印）:** 比べる観測は（`PreU` の L1・L2 の要求の `EntityId` と全ての `_runtime` を除き）、操作の成否、class の列と値、版、実体の数、Error・Exception・Assert の件数で、`EntityId` の値（record の中での同一性は比べる）・時刻・pid・直接参照の経路の `_runtime`・Q2 の値は比べない（`_runtime` と Q2 は記録し、対照の値は上の Q3 の規則で使う）。AC2・AC3 の一致が成り立たない時は、前提の表の範囲で U1。
- **印「process の間で観測が違う」と取り直し（外部計画レビュー 2 巡目の P1-2、照合の試行）:** 印は、同じ round の採った record のうち Q2 が値を持つ物（T に当たる record を含み、T2 を除く）の間で、Q2 の (i) と (ii) の値が一致しない時にだけ付け、値を並べる。印の付いた round だけを 3 つの process でもう 1 回取り直し、取り直しの 3 つの Q2 が一致すればその値で Q2 を読み、取り直しの前の値を添える。他の問は取り直しの前と後の全ての record で上の集約のとおり読む。取り直しにも印が付けば、答え A は未判定のまま owner へ返す（Unity の挙動の揺れで、語で読めない）。版・保持中の実体と同じか・操作の成否・壊れた項目・class・Error の件数・`_runtime` の違いは印にせず、集約で最も悪い値と回数として読む（取り直しで消さない）。
- **試行の採否・hang・終了の stall:** S4-4a の §2.5 の「試行の採否」「測定の途中の hang と終了の stall」と同じ規則（基盤の記録の値で読み、U3 の試行は 1 回だけ取り直す。hang は round の test の `Timeout` 30 分か、record の最後の書き込みから 10 分の無変化で停止規則に従って止める）を本書の規則として採る。止めた record は T2（足す登録の開始行の後）か U3（前）として読む。取り直しの決め方と手順は §5。
- **判定定義:** 合否は「答えが証拠付きで出たか」で決め、答えの向きは合否に使わない。**GO** は、答え A・D・O が未判定でなく一意に読めること（印の取り直しの後も印が残る答えは未判定）。答え R は、答え O が O-B の時だけ GO の条件に入る（O-A・O-C の時は読まない）。未判定の時は結論を出さず、harness・fixture の作りの誤り・環境の問題は B へ、fixture の定義（§2.1.1）のとおりに作って前提が偽の時、R の未判定、取り直しの後も残る印、Unity の挙動が定義した語で読めない時は owner へ返して Phase A へ戻す。CONDITIONAL ACCEPT と NO-GO は使わない。round の test が assert するのは harness の成立だけで、答えの向きは assert しない。
- **S4-4b と Stage II への写し（判定ではない。結論に添えて owner へ渡す）:** どの答えも、この fixture・この順・この PC の native の登録の答えで、製品の resolver・`AssetManagement` での identity・所有・lease の証明でも、Stage II 全体の可否の証明でもない。13 章の禁止は S4-4b が製品の口で確かめるまで残す。program §5.3 の既存の方針（開発では重複を許し、リリースでは重複させない。目的別 build 同士の混ぜ方は主にしない）は、どの答えでも自動では変わらない。本書が渡すのは「native で成立した候補」「この fixture と順で成立しなかった候補」「測っていない物」の 3 つで、どの形を採るか・配布の契約は owner と S4-4b の A1 が決める。答えに回数（「3 中 1」等）が添えてある時は、間欠的に起きた事として渡す。

| 答え | 渡す物 |
|---|---|
| A1 | 成立した候補: 同じ revision から共通の物を複製した単位を、既載を壊さずに Play の途中に足す形（開発の経路の重複は §5.3 の方針の範囲）。Q2 の値（共通の物の後の要求が既載に寄るか新しい実体か）と、対照でも分かれる・対照が揺れる直接参照の経路の状態を添える。共通の物の実体と状態が 1 つに保たれる保証ではない |
| A2 | 成立した候補（条件つき）: 足せるが、足したことで状態が分かれる経路がある（どの経路か）。状態を持つ共通の物の置き方を決める材料として渡す |
| A3 | この fixture と順で成立しなかった候補: 共通の物を複製した単位を途中に足す形。失敗した所と回数を添える。T13（対照でも壊れる）なら、途中に足すかに依らず、複製の単位を 2 つ登録する形が成立しなかった。Stage II の他の形の否定ではない |
| D1 | 成立した候補: 状態を持つ共通の物を共通の単位だけに置き、Scene の単位はそれを直接参照せず runtime の key で引く形（単一所有の形）。P6 の script の file の条件を添える。任意の共有依存を共通の単位に分けられることの証明ではない（Scene が直接参照する共通の物は各単位に複製される） |
| D2 | 成立した候補（条件つき）: 足せるが、共通の単位から引く状態が分かれる |
| D3 | この fixture と順で成立しなかった候補: 共通の単位の後に重ならない単位を途中に足す形 |
| O-A | 成立した候補: 上書きを重ねた Play で単位を足しても、上書きの版が返る。Q5 の要求が全て保持中の実体と同じ `EntityId` なら、足した時点で未 load の上書きの物が隠されるかは測っていない物として渡す |
| O-B と R | この fixture と順で、後から足した単位が上書きの版を隠した（回数を添える）。これが足した時点によるか、登録の順（上書きの後に単位がある）によるかは区別していない。R が戻るなら「単位を足すたびに上書きを積み直す」形が native で成立した候補（今の 13 章の「個数」の契約の外）、戻らない・積めないなら、その形は成立しなかった候補（同じ identity の拒否ならそれを添える） |
| O-C | この fixture と順で、上書きの後に単位を足す形が読める版を返さなかった |
| 測っていない物（どの答えでも渡す） | 共通の単位 K 自体を Play の途中に足す形。複製の単位と共通の単位を併用する形。2 つ以上の単位を続けて足す形と、後の単位を先の単位の上位集合にする形（累積）。「上書きにある id を持つ単位を上書きの Play の途中に足さない」形。load の前に U1 → O → U2 の順で登録した時の上書きの版。描画（shader の variant）。費用（所要・handle・メモリ）。Player。製品の口（resolver・`AssetManagement`・BuildSystem の宣言と install）。単位を途中で外す形は S4-4a が答えた |
| 未判定 | 証拠の不足として owner へ返す。native の否定の結果として扱わない |

### 2.6 停止規則、例外承認、決定記録

- 停止規則: 進める最低条件（N1〜N3、E1〜E3、AC1〜AC12）を満たし、問いに致命的な反証がなければ GO で終了する。最低条件未達（未判定を含む）のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし

### 2.7 ここでは答えない問いと所有する後続

| 入力 | 行き先 |
|---|---|
| 要求の時点の取得・install・登録、合流・取消・進捗・期限（G25、R2 の M-02）、要求をまたぐ pin と revision の一貫、`IContentProvider.Id` / `SourceKind` の getter の契約、片方の directory の file が disk から消えた時の読み先、load の途中の登録、Play を始めてから残りを取る先読み（S4-3c から） | S4-4b（本書の Phase D の後に A1 を始める） |
| 製品の build・publish の経路で 1 つの revision を単位に分けること（宣言の形、索引、共通の単位の置き方、複製の量） | 所有なし。本書の答えを見て owner が Stage II の BuildSystem の行を置くかを決める（program §5.3「Stage II が不成立なら owner に戻す」） |
| Play に入った直後の domain reload で、Content の reset（`ContentLoadManagerResetHandler`）が Scene の統合の途中に解除を呼んで crash する件（「Content Directory の登録の寿命を次に触る行」） | S4-4d（§2.8） |
| 単位を Play の途中に外すこと | 答え済み（S4-4a の答え 2。外すのは終わりだけ） |
| Player、Domain Reload 有効の Play での単位の足し方 | 所有なし（Player は要求時解決を配線しない。要る時に owner が行を置く） |
| 単位を足し続けて終わりまで登録を持ち続ける時の費用（登録の所要、handle、メモリ）と、描画（shader の variant） | S4-4b の A1（要るかを決める。本書は測らない。目的レビューが性能を問いの外とした） |
| UICommon と map を content から読んだ後の起動の失敗の後始末の境界（S4-1a の (5)） | S4-4b の入力のまま。本書は製品の session を使わない |

### 2.8 スライス分割の判断（S4-4b の A1 の終わり）

S4-4b の A1 は、program の行 S4-4b の前に本書（S4-4b-0）を置き、Play に入った直後の reload の crash を S4-4d に分ける。owner は 2026-12-03 に「単位の形のスパイクを先に置き、S4-4b をその上に作る」方針を承認した（優先の順を変えるので owner の判断。§2.11）。

| 行 | 答える問い | 開始条件 |
|---|---|---|
| S4-4b-0（本書。spike） | §2.2 | なし |
| S4-4b（製品） | 要求の時点の install と登録（起動の順序を含む）を、13 章の登録の契約を弱めずに持てるか（program の元の問い） | 本書の Phase D の後に A1 を始める（S4-4a・S4-4c・S4-3b〜d の Phase D は済んだ） |
| S4-4d（調査。HANDOFF 名は着手の時に決める） | Play に入った直後の domain reload で Content の reset が Scene の統合の途中に解除を呼ぶ crash の窓と、Framework が防げるか | なし（優先度は低い。S4-4b の前提にしない） |

- 契機 1（独立した変更理由の混在）: S4-4b の層の契約と、Stage II の単位の作り方は、どちらも「単位を足した時に Unity が何をするか」で分岐する。答えの前に製品の契約を凍結すると、複製の単位と共通の単位、上書きとの順の全ての組を設計することになる。spike を先に分ける（S4-4a → S4-4b と同じ形）。
- 契機 2（独立して失敗しうる未知が複数）: 本書の 4 つの答え（A・D・O・R）は互いに独立に失敗しうるが、harness・fixture・round の形が同じで、1 つの run で取れる。1 つが未判定でも他の round の record は残るので、分けない（判定は 4 つの答えを別々に出す）。crash の件は、失敗の仕方も harness（窓のある Editor の Play の直後の reload）も違い、本書の問いの判定に使わないので S4-4d に分けた。ただし、同じ native の stack だから複数の層・install と reload の競合と無関係だとは言えない。S4-4b の A1 の設計が新しい reload・終了の時の競合（複数の層の登録の途中の reload、install の途中の reload）を作る時は、S4-4d を S4-4b の前提に戻すかを S4-4b の A1 で評価し直す（外部計画レビューの非阻害の指摘。program の S4-4d の行にも書いた）。観測した crash の stack は登録をいつ行ったかに依らないので、今は S4-4b の設計の前提にしない（program §8 は「S4-4b の前提の調査」としていた）。
- 契機 3（別の問いの判定に使う受け入れ条件）: なし（初稿の記録だけの round `ManyU` は、目的レビューの指摘で外した。§5.1）。

### 2.9 他の行との境界と前提

- **前提にする他の行の契約:** なし。製品の口・取得・Play の入口を使わない。
- **Phase B が変える file:** §3 の file だけ。製品の code は 0 件。他の行と共有する file は `tools/Harness/tests/ScenarioDriver.Tests.ps1` の 1 つで、変えるのは driver の構文の走査の列に本書の driver を足すことと、`-DryRun` の case の順を確かめる test 1 つを足すことだけ。
- **基盤（§9.1）:** 使うのは (a) の操作だけで、基盤を変えない。§9.1 の利用者表に S4-4b-0 の行を足す（S4-4a と同じ構成）。
- **S4-4a の harness の再利用:** `329a0b1c` の 5 file と probe の asmdef と driver を写して直す。判定の写像は写さずに書き直す（問いと答えが違う）。

### 2.10 本文へ転記した実装制約

- 新規・編集する Unity 側の `.cs` は先頭に `#nullable enable` を置く。`record` を使わない。
- Editor の code（`UnityEditor`）は Editor の asmdef（`OneStarMaker.Tests.Editor`）に置く。probe の asmdef は `UnityEditor` を参照しない。
- 製品の公開 API を足さない（spike の型は internal か test の class。例外は build に入れるための probe の public な型 4 つで、spike の間だけある）。log の抽象を公開面に出さない。
- 破棄されうる `UnityEngine.Object` は `== null` / `!= null` で判定し、`?.`・`??`・`is null`・`ReferenceEquals` を使わない。
- test で `Task.Delay` / `Thread.Sleep` を使わない。待ちは Unity の操作の完了と frame で行う。
- asmdef の参照を足さない。probe の asmdef は参照 0 で、test の asmdef から参照しない（fixture は `.meta` の GUID から `MonoScript` を引いて component を付ける）。asmdef を 1 つ project に戻すことは S4-4a と同じ理由（§3）で、Phase D で消す。
- 参照 0 を削除理由にしない（Phase D の削除の理由は「spike の code を製品に残さない」）。
- path は `tools/path-budget.json` の予算（repo 相対で 150 文字）に従う。§3 の最長の path は 98 文字（probe の asmdef の `.meta`）。
- 依存は Game → Framework の一方向。spike の code は `OneStarMaker/Tests/` と `tools/` に置き、SampleGame を参照しない。
- driver は `tools/Harness/Scenario.psm1` だけを import し、process の起動と終了・checkout の確認と復元・証拠の退避を自分で書かない。
- Unity の終了 stall: process の自然な終了を合否に使わない。答えは XML と record で読み、stall の時は `tools/Harness/README.md` の停止規則に従う。

### 2.11 owner の裁定と、決定済みの項目

**owner の裁定**

| ID | 何を決めるか | 状態 |
|---|---|---|
| D-0 | S4-4b の前に単位の形のスパイク（本書）を置き、S4-4b をその上に作る（program の優先の順の変更） | 2026-12-03 に owner が承認した（会話） |
| D-1 | §1 の目的・利用者の 2 欄の文言を認めるか | 2026-12-03 に owner が凍結を指示し、推奨のとおり今の文言で認めた（会話。外部計画レビュー 1・2 巡目も文言に異議なし）。推奨の理由: 目的は「実装の前に S4-4b と Stage II の単位の形を決められるようにする」で、利用者の操作を足さない） |

**決定済みの項目（担当が決めた。理由つき）**

- 測るのは Editor の Play だけ。Player は要求時解決を配線しない。
- 単位の build は `BuildPipeline.BuildContentDirectory` を直接呼ぶ（S4-4a と同じ）。製品の build・publish の経路で作ると、宣言・索引・install の成否が Unity の登録の答えに混ざる。単位の作り方は本書の答えの後に決める物なので、製品の経路の都合を先に入れない。
- 単位を外す round は置かない（S4-4a が答えた）。
- 3 つの形（複製の単位、共通の単位と重ならない単位、上書きとの重ねと積み直し）を 1 つの run で測る。Stage II の単位の作り方の候補は「共通の物を各単位に複製する」と「共通の単位に分ける」の 2 つで、答え A・D はその材料、答え O・R は S4-4b の層の契約の材料になる（どれを採るかは owner と S4-4b の A1 が決める。§2.5 の写し）。1 つでも欠けると S4-4b の A1 がまた測ることになる。
- 各 round を 3 つの process で行う（S4-0・S4-4a と同じ）。
- 費用（単位を足し続けた時の所要・handle・メモリ）は測らない。目的の 4 つの問いに要らず（目的レビュー）、閾値は実の project の規模で決まる（program §5.3 の「SampleGame の規模や構成を設計の基準にしない」）。S4-4b の A1 が要るかを決める。
- 判定 C の照合は offline 実行（§5）。高コスト証拠は無い（測定の run は同じ head で取り直せる）。
- 全 EditMode 回帰を判定必須に含める（spike が test の制約の無い asmdef と、回帰に入る判定の単体 test を足すため）。

### 2.12 未決事項

- なし。

## 3. 責務マップ

新規の file は全て spike の code で、Phase D に消す（git 履歴に残し、実測の事実の「測り直し」から commit で指す）。既存の共有の file（`ScenarioDriver.Tests.ps1`）は消さず、本スライスが足した 1 項目と専用の test だけを取り除く。製品の file は 0 件。新しい型の namespace は `OneStarMaker.Tests.Editor.Spikes.UnitAppend`。

| file（`unity/Assets/OneStarMaker/` からの相対。tools は repo 相対） | 責務 | 変更理由 | 寿命・依存・テスト境界 | 予想行数 |
|---|---|---|---|---|
| `Tests/Spikes/OverlayProbes/`（asmdef と `ProbeBaseOnly`・`ProbeOverlayOnly`・`ProbeBoth`・`ProbeState` と `.meta`） | content に入れる probe の型 | build に入る component と ScriptableObject が test の制約の無い asmdef に要る（test の asmdef の型は build に入らない）。S4-4a と同じ path・GUID で戻し、`ProbeBoth` に `_state` を、`ProbeState` を足す | Phase D まで。参照 0。SampleGame の Scene から参照されない | 約 90 |
| `Tests/Editor/Spikes/UnitAppend/UnitFixture.cs` | fixture の作成・O の状態への書き換えと戻し・削除 | §2.1.1 | 第 1 process の中だけ。`LateFixture.cs`（304 行）を写す | 約 380 |
| `Tests/Editor/Spikes/UnitAppend/UnitBuilds.cs` | 単位の build、棚卸し、P0〜P6、run と log と後始末 | §2.1.1 の build の順 | `LateBuilds.cs`（493 行）を写す | 約 560 |
| `Tests/Editor/Spikes/UnitAppend/UnitRounds.cs` | 8 種の round（`[UnityTest][Explicit]`、1 process 1 round）と record | §2.2 | `LateRounds.cs`（714 行）を写す | 約 900 |
| `Tests/Editor/Spikes/UnitAppend/UnitVerdict.cs` | record から §2.5 の Q と答えを決める純粋な関数（補助） | §2.5 | Unity を使わない。書き直す | 約 1,100 |
| `Tests/Editor/Spikes/UnitAppend/UnitVerdictTests.cs` | AC8 | §2.5 の写像の固定 | 全 EditMode 回帰に入る | 約 800 |
| `tools/s44b0-unit-append.ps1` | driver（case の列 `Builds`、24 の round、`Verdict`） | §5 の検証経路 | `Scenario.psm1` だけを import。`tools/s44a-late-registration.ps1` を写す | 約 250 |
| `tools/Harness/tests/ScenarioDriver.Tests.ps1`（既存） | driver の構文の走査の列と `-DryRun` の順の test | AC11 | 1 項目と test 1 つを足す | +約 25 |

- 行数警報: `UnitVerdict.cs` と `UnitRounds.cs` は 500 行を超える。分けない理由: どちらも 1 つの判定の表・1 つの round の列の 1 責務で、spike の間だけある（S4-4a と同じ判断）。
- asmdef の参照を足さない。probe の asmdef を戻すのは設計判断だが、S4-4a・S2-1 で同じ形を owner が受け入れており、spike の間だけである。

## 4. 実装計画

- 順序:
  1. probe の asmdef と 4 型を戻す（`329a0b1c` の path と GUID。`ProbeBoth` に `_state`、`ProbeState` を足す）。
  2. `UnitFixture` と `UnitBuilds` を写して直し、第 1 process で P0〜P6 が record に出ることを確かめる。
  3. `UnitRounds` の 8 種の round を書く。
  4. `UnitVerdict` と `UnitVerdictTests` を書く（期待は AC8 の判定の表と (r1)〜(r17)。§5 の判定 C の合成の場合 S-1〜S-48 は B に渡さない。B は自分で record を作る）。
  5. driver と `ScenarioDriver.Tests.ps1` の変更。`-DryRun` を通す。
  6. 測定の run を 1 回通し（harness の成立の確認。B の session の record は判定の入力にしない）、全 EditMode 回帰を通して §6 を書く。
- Phase B から Phase A へ差し戻す条件: 製品の code・設定・asmdef の参照の変更が要る時。§2.1.1 の fixture の定義のとおりに作って P1〜P5 のどれかが偽の時（直すのは判定の正本の fixture の定義なので B では閉じない。B の code が定義どおりに作れていない時は B で直す）。`ProbeState` の `_runtime` を読む方法が batch で成り立たない時（Q3 の読みを変える）。
- 対象外を維持する方法: 製品の型は `UnityContentDirectoryBackend` と `BuildContentRoot` だけを呼び、変えない。単位を途中で外す操作を round に書かない。

## 5. テストとレビュー計画

- 単体テスト: `UnitVerdictTests`（AC8）。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.Editor.Spikes.UnitAppend`（C が根拠付きで変更可）。
- 判定必須テスト（GO 候補 head）: driver の測定の run 1 回（`Builds` と 24 の round）、`UnitVerdictTests`、`ScenarioDriver.Tests.ps1`、全 EditMode 回帰（AC12）。
- 全 EditMode 回帰の適用除外: なし。
- 統合・Unity テスト: 上の測定の run。
- 操作・実行時・目視条件の検証経路: 動作確認と判定 C の実行担当が、検証用の worktree で `pwsh -NoProfile -File tools/s44b0-unit-append.ps1 -Checkout <worktree> -Head <GO 候補 head>` を実行する（`-DryRun` で先に case の列を確かめる）。観測は run の root の record（JSONL）と XML と基盤の `before.*`・`after.*`・台帳。合否は §2.5 で record から読む（目視は無い）。証拠は run の root を `evidence stage` で固定し、取得案内を判定 C と C' に渡す（B の session の record は判定の入力にしない）。
- 取り直しの決め方と手順（外部の点検の F9）: 印・U3・`PreU` が切れた時・record の前提の外れの取り直しは、判定 C が record から決める（実行担当と B の `UnitVerdict` は決めない。(k)）。実行担当は driver を `-Only <round>` で同じ RunId のまま続け、前の試行は基盤が `base/<case>/<n>` に残し、判定 C は全ての試行を読む。R の未判定と、取り直しの後も残る印は owner へ返して Phase A で扱う（B では閉じない）。
- 未知の操作経路の疎通結果: なし（S4-4a の driver と同じ (a) の操作だけを使い、実機で通している）。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし。
- 判定 C の照合 script の方式: 判定 C の offline 実行。判定 C の担当が §2.1.1・§2.4・§2.5 から record の読みを自分で書き、補助の判定 code（`UnitVerdict`）の答えを使わない。合成の場合と期待する答えは次の S-1〜S-48 で、凍結の時に A3 の統合担当が機械向けの形にして Phase A snapshot に入れ、判定 C に渡す（B には渡さない）。record の形は Phase B の record の形に合わせて判定 C が作るが、期待する答えはここで凍結する。説明に無い所は S-1 と同じにし、外れは、説明に process の数が無ければその round の 3 つの process の全てに入れる。合成の record は実体と値の結び付きを保って作る（既載と別の実体の `StateSo` の `_runtime` は 0、版の違う要求は保持中と別の `EntityId`）。「6 中 n」は答え O の 6 つの record（§2.5）のうちの数。(S-1) 全て期待どおり: P6 は「衝突して bytes が違う」、`LateU` の Q2 は全て (i)、Q3 は Loadable が全て 41 で直接参照は `PreU` と同じ値、`LateDisjoint` の Q3d は 1 つ、`LateOverlay` と前段の Q5 は、U1・U2 の root と `SceneU1` の 2 つ目の copy が `S`、O の root が `O`（C0 の 1 つ目の copy は `O`）、後段の Q6 は全て `O` → A1、D1、O-B（6 中 6）、R 戻る。GO。(S-2) S-1 で `SharedMat` と `EditTex` の Q2 が (ii)（`StateSo` は (i)）→ A1（Q2 は新しい 1 つを添える）。(S-3) S-1 で `SceneU1` の 2 つ目の copy の `_state` の `_runtime` が `LateU` でも `PreU` でも 0 → A1（対照でも分かれる経路として添える）。(S-4) S-3 で `PreU` のその経路は 41 → A2（足したことで分かれた経路を添える）。(S-5) `LateU` の U2 の root から引いた `StateSo` が既載と別の実体で `_runtime` が 0（L1・L2 とも）、`PreU` では既載と同じ実体で 41 → A2（T7。Q2 の `StateSo` は揺れだが、同じ record の T を先に読む）。(S-6) `LateU` の U2 の登録が例外を投げ、以後の確認点と要求の行が値「観測できなかった（U2 の登録の後）」を持ち、終了行がある → A3（T1）。(S-7) `LateU` の 1 つの process だけで U2 の登録の開始行の後に切れた（終了行なし）、他の 2 つは S-1 → A3（3 中 1、T2。取り直さない）。(S-8) `LateU` の 1 つの process だけで足した後に Error が 1 件 → A3（3 中 1、T6。取り直さない）。(S-9) `LateU` の 2 つの process は Q2 が全て (i)、1 つは `SharedMat` だけ (ii) → 印、`LateU` を取り直し、取り直しの 3 つが全て (i) → A1（6 中 6。Q2 は (i)、取り直しの前の値を添える）。(S-10) S-9 で取り直しも (i) と (ii) が混ざる → 答え A は未判定。(S-11) `LateU` の 1 つの process で `SharedMat` の 2 回の要求が別の `EntityId`、他は S-1 → 答え A は未判定（U4）。(S-12) `LateU` の `EditTex` の U2 の root からの要求が失敗 → A3（T1 か T5。どちらでも A3）。(S-13) `LateDisjoint` の Q3d が分かれた（K の root から引いた `StateSo` が既載と別の実体で `_runtime` が 0）→ D2。(S-14) `LateDisjoint` の `SceneU3` の `ProbeBoth` の位置が Missing → D3（T4）。(S-15) S-1 で P6 が「衝突しない」→ D1（script の file が衝突しない範囲の結果として添える）。(S-16) `LateOverlay` と前段の Q5 が全て `O` で、各要求が L0 で保持する `EditTex` と同じ `EntityId`、後段の O2 の登録が例外 → O-A（6 中 6）、写しの表に「未 load の上書きの物は未測」、R は読まない（O2 の失敗は添えるだけ）。GO。(S-17) `LateOverlay` の 3 つと前段の 2 つは S-16 の Q5、前段の 1 つが S-1 の Q5、その record の後段の Q6 が全て `O` → O-B（6 中 1）、R 戻る（1 中 1）。(S-18) `LateOverlay` と前段は S-16 の Q5、前段の 1 つで U2 を足した後に Error が 1 件 → O-C（6 中 1、T6）、R は読まない。(S-19) S-16 の Q5 で、前段の 1 つが U2 の登録の開始行の後に切れた → O-C（6 中 1、T2）、R は読まない。(S-20) S-16 の Q5 で、前段の 1 つで C1 の既載が壊れた → O-C（6 中 1、T3）。(S-21) S-1 で O2 の登録が例外 → O-B、R 積めない（T11）。(S-22) S-1 で後段に Error が 1 件 → O-B、R 積めない。(S-23) S-1 で後段に切れた → O-B、R 積めない。(S-24) S-1 で後段の O2 の root からの `EditTex` の行が無い（終了行あり）→ O-B（6 中 6）、R は未判定（後段だけの U2）。(S-25) S-1 で後段の `SceneU1` の 3 つ目の copy の `mainTexture` が `S` → O-B、R 戻らない（T12）。(S-26) `LateOverlay` の U2 の root からの `EditTex` だけが `他`、操作・class・log は正常 → O-C（6 中 3、T10）、R は読まない。(S-27) `LateOverlay` は S-1 の Q5、前段は全て S-16 の Q5 → O-B（6 中 3）、R は未判定（前段に O-B の record が無い）。(S-28) `AloneU2` の `ProbeOverlayOnly` の位置が Missing → 答え A・O・R は未判定（U1）、D は D1。(S-29) `PreU` の C2 で U1 の id と U2 の id の `SharedMat` が別の `EntityId` → 答え A は未判定（U1）、他は S-1。(S-30) `LateOverlay` の C0 で O の root からの `EditTex` が `S`（1 回の取り直しも同じ）、`LateOverlayRestack` は S-1 → O-B（3 中 3。前提の外れた record 3 を添える）、R 戻る、A1、D1。(S-31) 終了行があり、`LateU` の C2 の行が欠けた（他に T に当たる物は無い）→ 答え A は未判定（U2）。(S-32) `LateU` の 1 つの process が U2 の登録の開始行の前で切れ、1 回の取り直しも同じ所で切れた → 答え A は未判定（U3）。(S-33) P4 が偽（U3 と U1d が script の file でない、fixture の asset を含む file を共有）→ 答え D は未判定（U1）、他は S-1。(S-34) `LateU` の 1 つの process で C2 の行が値「観測できなかった」を持ち、その前に失敗の行が無い（終了行あり）、別の 1 つの process で足した後に Error が 1 件 → A3（3 中 1、T6。未判定の record 1 を添える）。(S-35) `LateDisjoint` の 1 つの record の Play の回数が 2 → 全ての答えが未判定（U1）。(S-36) `PreU` の record の操作の列で、L2 の行が `LateU` と違う順 → 答え A は未判定（U1）。(S-37) `LateU` の 1 つの process で、U2 の root から引いた `StateSo` の型が `ProbeState` でなく script が null で、`_runtime` が「観測できなかった（読みの失敗）」→ A3（3 中 1、T4）。(S-38) `LateU` の C2 の読みで `MissingReferenceException` が 1 件 log に出て、C2 の 1 つの行が無い（終了行あり）→ A3（T6。同じ record の U2 より T を先に読む）。(S-39) `LateU` で足した後に `Assert` だけが 1 件 → A3（T6）。(S-40) `LateU` で L0 の load の後、U2 の登録の開始行より前に Error が 1 件、1 回の取り直しも同じ → 答え A は未判定（U1。record の前提）。(S-41) `PreU` と `LateU` の `SceneU1` の `ProbeBaseOnly` の位置が Missing（`LateU` は L0 の観測の外れで、1 回の取り直しも同じ）→ A3（3 中 3、T13。対照でも壊れると添え、`LateU` の前提の外れた record 3 を添える）。(S-42) `PreU` の `SceneU1` の 2 つ目の copy の `_state` の `_runtime` が process ごとに 41・41・0、`LateU` は 0 → A1（その経路は「対照が揺れる」と添える）。(S-43) `PreU` の `SceneU2` の `_state` の `_runtime` が 0、`LateU` は 41 → A1（「足して 1 つになった」と添える）。(S-44) `LateOverlay` と前段の C0 で `SceneU1` の 1 つ目の copy の `mainTexture` が `S`、Q5 で root の要求は全て `O`、2 つ目の copy は `S` → O-A（6 中 6。Scene の copy の経路を「直接参照は上書きの前から S」として除く）、R は読まない。(S-45) `AloneU3` の `ProbeBoth` の位置が Missing → 答え D は未判定（U1）、他は S-1。(S-46) S-1 で O2 の登録が、同じ `BuildIdentity` の二重を示す message の例外 → O-B、R 積めない（同じ identity の拒否と添える）。(S-47) 前段の 1 つの record で C2 の U1 の root からの `EditTex` の行が無い（終了行あり、他に T に当たる物は無い）、他は S-1 → O-B（6 中 5、未判定の record 1 を添える）、R 戻る（2 中 2）。(S-48) `LateU` の 1 つの process で U2 の登録の開始行より前に Error が 1 件（1 回の取り直しも同じ）、別の 1 つの process で足した後に Error が 1 件 → A3（2 中 1、T6。前提の外れた record 1 を添える）。B の `UnitVerdictTests` の fixture は判定 C の合成 fixture に使い回さない。凍結の前の照合の試行は 2 回行った（§5.1）。
- 機械検査: `pwsh tools/docs-audit.ps1`、path の予算（contract-audit の検査 9）。
- A0/A1 主担当・モデル・ベンダー: Claude（Anthropic）の本 session。
- C' 用に予約した担当・モデル・ベンダー: Codex CLI（OpenAI）。Phase A に関与させない。外部計画レビュー 1 巡目は web の ChatGPT（OpenAI）で、OpenAI の系列は Phase A に関与した。xAI は使えず、使える系列は Anthropic と OpenAI だけなので、C' は `独立性制約あり` とし、Phase A への関与が外部計画レビュー 1 回だけの OpenAI（Codex CLI。この計画を見ていない session）を予約のまま使う。使う前に最小のプローブで確かめ、使えなければ Phase A〜C に関与していない Anthropic の新しい session とし、`独立性制約あり` と記録する。
- 独立性の強化条件を満たせない場合の理由: 2026-12-05 以降は cursor-agent（xAI）が使えないので、使える系列は Anthropic と OpenAI の 2 つで、A2 を Anthropic に寄せて OpenAI を C' に残す。

### 5.1 A2 の独立レビューと A3 の採否

- A2 の入力版: 固定 base `fd4f84345bf2e0e9541ea1b635b1b7c83ab46e16` の clean な detached checkout と、checkout の外の HANDOFF の固定 copy（sha256 `f3e5abd150a0f35f662a5d4cb59ff2d58cc0e2676ea8e813101e8c58fc6750e0`）と program の差分の固定 copy（sha256 `27a05659451957fb9707ed6faa267508232a805a6d7f108409182b1b457a8664`）。3 件とも読む前に照合した。互いの指摘は渡していない。

| レビュー | 観点 | 担当・モデル・ベンダー | 入力 |
|---|---|---|---|
| R-P | 目的レビュー（問いは「何を保証すべきか」「何を作らないべきか」に固定） | 起草と同じ model の別の subagent（Anthropic）。`独立性制約あり` | §1 の目的・利用者の原文だけ（sha256 `e4bc63bece51e0593534a8a53995b7b0c949d390c402f841afc50175159544f9`） |
| R-G | アーキテクチャゲート、不変条件を破る順序、判定の読み違い、fixture | 同上（別の subagent）。`独立性制約あり` | 固定 base と HANDOFF・program の差分の copy |
| R-A | A0 だけから代替構成（高リスク） | 同上（別の subagent）。`独立性制約あり`。初稿を読んでいない | §1（目的・利用者・対象外・現況）の copy（sha256 `7a3535c797e760d13c01e78b61a8522009a63090743b0c99fb715cc953296944`）と固定 base |

- 独立性: A2 は Anthropic の 1 系列（起草と同じ model の別の subagent）に寄せた。2026-12-05 以降は xAI が使えず、使える OpenAI を C' に残すため（§5）。目的レビューのやり直しが要る時の未関与の担当は、Anthropic の新しい subagent を使う。
- A3 統合担当・モデル: A1 と同じ担当（Anthropic）。

**採否（主担当が決めた。目的・利用者の文言を問う指摘は無かった）**

| ID | 指摘（要約） | 採否 | 理由と反映先 |
|---|---|---|---|
| R-G F1（blocker） | U3 と M が `SharedShader` を使うので、variant の無い自作 shader の file を U1・U2 と共有し、P4 が作りの時点で偽になり `LateDisjoint` が常に未判定 | 採用 | U3 に別の固定 GUID の `U3Shader` を持たせた（§2.1.1）。M は下の R-P 1 で外した |
| R-G F2 | 状態の分かれに対照と単独の基準が無い。直接参照の経路の分かれは load の前の登録でも出る見込みで、足したことのせいにする読みを防げない。`_runtime` の誤読が A2 に落ちる | 採用 | `AloneU1`・`AloneU2`・`PreU` に `_runtime` の書き込みと読みを足し、AC2・AC3 に入れた。Q3 を Loadable と直接参照の経路に分け、直接参照は `PreU` と比べた（§2.2、§2.4、§2.5） |
| R-G F3 | `ProbeBoth` に `_state` を足すと、`JsonUtility` の値に実行時の instance の id が入り、全ての round が未判定になる | 採用 | 値の比較で参照を「null か、名前と `_tag`」に読み替え、`_runtime` を比較から外した（§2.1） |
| R-G F4 | `SceneU1` が `StateSo` を直接参照するので U1 が `StateSo` を持ち、K と重なる。`LateDisjoint` は共通の単位の形を作っていない | 採用 | `StateSo` を参照しない `SceneU1d` と単位 U1d を足し、`LateDisjoint` を K → U1d にして Q3d を足した（§2.1.1、§2.2、§2.5） |
| R-G F5 | 印「process の間で観測が違う」の時に GO を出せるかが曖昧 | 採用 | 印の付いた round は未判定にし、1 回だけ取り直す規則を置いた（§2.5） |
| R-G F6 | M1〜M8 の定義と build の順が無い | 不採用（対象が消えた） | `ManyU` を外した（R-P 1） |
| R-G F7 | P1 で id が等しいので、U1 の id と U2 の id の要求は同じ値。(iii) 分かれるは非決定の時にしか出ない | 採用 | Q2 を「同じ id への 2 回の要求」と言い直し、(iii) を揺れとして未判定にした（§2.5 の U4） |
| R-G F8 | `_runtime` の reflection の読み書きの方法と失敗の扱いが無い | 採用 | §2.1 に固定した |
| R-P 1 | 性能の計測は 4 つの問いのどれにも要らない | 採用 | 記録だけの round `ManyU` と AC7 を外し、費用は S4-4b の A1 が要るかを決める行き先にした（§2.7、§2.11） |
| R-P 2 | 否定の結果を、どちらの決定に効くかへ対応づける | 採用（既にある） | §2.5 の写しの表。A2 と D2 を分けて書き直した |
| R-P 3 | 2 案（複製・共通の単位）を同じ条件で比べられる証拠にする | 採用（既にある） | `LateU` と `LateDisjoint` は同じ fixture・同じ run・同じ読みで取る |
| R-P 4 | 2 案のどちらを採るかをスパイクの中で決めない | 採用 | §2.5 の写しの表の前に「本書は決めない」を足した |
| R-P 5 | 単位を作る機能を BuildSystem に入れない、利用者の操作・設定・引数を作らない | 採用（既にある） | §1 の対象外、§2.11 |
| R-A 1 | 上書きの後に単位を足して隠された時、上書きを積み直して戻るかを測らないと、S4-4b は積み直しを契約にできない | 採用 | `LateOverlayRestack`（O の bytes の写し O2 を足す）と Q6 を足した。同じ path の二重登録は製品の gate が拒むので、別の path の写しにした（§2.1.1、§2.2、§2.5） |
| R-A 2 | 上書きの編集を、足す単位も参照する共通の物にする | 採用（既にある） | O の `EditTex` は U2 の `SceneU2` も参照する。§2.2 の (a) に明記した |
| R-A 3 | 状態の比較を `UnloadUnusedAssets` の後の読み直しでしない（初期化で分かれたと誤読する） | 採用 | L2 は L1 の物だけを離し、L0 の物を保持したままにした。§2.2 の (e) に足した |
| R-A 4 | 答えを経路（直接参照と Loadable）ごとに分ける | 採用 | R-G F2 と同じ反映 |
| R-A 5 | 終わりの逆順の解除の各段で保持物の `== null` を記録し、帰属の手がかりにする | 採用（記録だけ） | 各 round の解除に足した。答えには使わない（§2.2） |
| R-A 6 | 自作 shader に `shader_feature` を置いて variant の違いを再現し、窓のある Editor で描画を読む | 不採用 | 目的の 4 つの問いは描画を含まない。`-nographics` で見えないことを (l) に書き、答えに「描画は未測」と添える。要るかは S4-4b の A1（§2.7） |
| R-A 7 | 後の単位を先の単位の上位集合にする形（累積）と、2 つ続けて足す形 | 不採用 | Stage II の候補（複製か共通の単位か）を決めるのに要らない。累積は「後勝ちで 1 つの directory に寄せる」形で、複製の単位の答え（Q2）から読める |

- 影響する A2 観点の再レビュー: 要らないと決めた。R-G の指摘は全て本文で閉じ、新しく足した round（`LateOverlayRestack`）と単位（U1d）は R-G が見た判定の表と同じ語で読む。外部計画レビュー（Draft PR）で全体を見る。
**外部計画レビュー 1 巡目（Draft PR の会話、commit `5bba23c6` に対して。判定は「修正後に凍結推奨」）。担当は web の ChatGPT（OpenAI。owner が依頼し、2026-12-03 に会話で伝えた）。採否は主担当が決めた**

| ID | 指摘（要約） | 採否 | 理由と反映先 |
|---|---|---|---|
| X1-1（P1） | 積み直しの失敗・Error・落ちたが、積み直しの前の答え O を消す。Q5 = O-A でも要らない積み直しの失敗で O-C に落ちる。Q5 = O-C に当たる T 行が無い。Q5 が U2 の root の要求を見ない | 採用 | 答え O（`LateOverlay`）と答え R（`LateOverlayRestack` の後段）を別の判定にした。前段の非再現は R だけの未判定（U5）、後段の失敗は全て R の積めない（T11）、O-A の時の R は参考。Q5 に U2 の root の要求を入れ、O-C を T10 に置き、欠測を明示した。具体例を AC8 の (r1)〜(r7) に固定した（§2.4、§2.5） |
| X1-2（P1） | `PreU` と `LateU` の直接参照の経路が同じ操作になっていない（`PreU` に書き込みの後の 2 つ目の copy が無い） | 採用 | `PreU` を、U2 の登録を L0 の前に置く以外は `LateU` と同じ操作の列にし、AC3 で行の種類と順を照合する。Q3 は経路の名前で対応させ、対照でも分かれる経路と足したことで変わった経路を分けた。Q2 の「新しい 1 つ」は既載を含めて実体 2 つで、共有の保証として読まないと書いた（§2.2、§2.4、§2.5） |
| X1-3（P1） | P4 は script の file を除くだけで、U3 と U1d・K の script の file の衝突を確かめない。D1 は runtime key で引く単一所有の形の候補で、任意の共有依存を分けられる証明ではない。写しの表が §5.3 の既存の方針を超えて結論する | 採用 | P6（script の file の衝突の値の記録）を足し、答え D に添える。写しの表を「native で成立した候補・この fixture と順で成立しなかった候補・測っていない物」を渡す形に書き直し、§5.3 の方針はどの答えでも自動では変わらないと書いた（§2.4、§2.5） |
| X1-4（非阻害） | S4-4d の分離は妥当だが、複数の層・install と reload の競合と無関係とは言えない。S4-4b の A1 で再評価の条件を保つ | 採用 | §2.8 と program の S4-4d の行に再評価の条件を書いた。reload の round は足さない |
| X1-5 | D-1 の文言は妥当 | 記録 | D-1 は owner の凍結の判断で裁定する（§2.11） |

- 影響する A2 観点の再レビュー: 要らないと決めた。変えたのは判定の表と答えの写し方と対照の操作の列で、目的・利用者・問い・不変条件は変えていない。判定の読みは凍結の前の照合の試行（下）で、新しい合成の record を含めて確かめる。
**外部計画レビュー 2 巡目（Draft PR の会話、commit `966f0370` に対して。判定は「修正後に凍結推奨」。担当は Claude（Anthropic）の別 session で `独立性制約あり`）。採否は主担当が決めた**

| ID | 指摘（要約） | 採否 | 理由と反映先 |
|---|---|---|---|
| X2-1（P1） | `LateOverlayRestack` の前段の否定（O-B、Error、落ちた、壊れた）が R の未判定に入り、答え O に届かない。O-A のまま GO になる | 採用 | 前段の 3 record を答え O の試料に入れ、答え O を 6 つの record から読む。U5 を消し、前段の T 行は答え O に入れた。R は前段が O-B の record の後段だけから読む。AC8 に (r8)〜(r11) を足し、(r4)・(r6) を新しい規則に合わせた（§2.4、§2.5） |
| X2-2（P1） | 印の取り直しが、1 つの process だけの Error・破損・操作の失敗・落ちたを消す | 採用 | 印と取り直しを順の無い観測（Q2 の (i)・(ii)、同じ `EntityId` か）に限り、他は採った全ての record から最も悪い値と回数で読む。落ちた record は T2 で印の比較に入れない。U2・U4 の record と T の否定が並ぶ時は否定を採る。AC8 に (r12) を足した（§2.5） |
| X2-3（P2） | O-A と「戻る」が保持中の実体の再利用と区別できない | 採用（軽い案） | Q5・Q6 の各要求に保持中の実体と同じ `EntityId` かを添え、全てが同じなら「未 load の上書きの物は未測」として渡す（AC6、§2.5）。fixture に texture を足す案は採らない: 目的の問いは「足しても上書きが残るか」で、S4-4a から O-B が見込みで、O-A が出た時も未測として S4-4b の A1 へ渡せる |
| X2-4（P2） | 「結論が決める」の強い言い方が §0・§2.11・program・PR 本文に残る | 採用 | 4 か所を「owner と S4-4b の A1 が決める材料」に揃えた |
| X2-5（P3） | AC8 と §4 の順序 4 の突き合わせの主体が不明 | 採用 | AC8 は B の単体 test が判定の表と (r1)〜(r12) に突き合わせ、§5 の S-1〜S-36 は判定 C が突き合わせると書いた。照合の試行で (r…) の分は盲検でないと記録する |
| X2-6（P3） | P2〜P5 が偽の時の B → A の差し戻しと、U1 の「fixture の問題は B へ」の関係 | 採用 | fixture の定義のとおりに作って前提が偽なら Phase A、作りの誤りなら B と分けた（§2.5 の判定定義、§4） |
| X2-7（P3） | 1 巡目の担当・モデル・ベンダーの記録が無い | 採用 | 記録が無いことを書き、Codex CLI を C' に使う前に owner に確かめる条件を §5 に足した |
| X2-8（P3） | 写しの表の「測っていない物」が O-B の 1 件だけ | 採用 | 測っていない形を写しの表に列挙した（§2.5） |

- 影響する A2 観点の再レビュー: 要らないと決めた。変えたのは判定の集約の規則と写しの言い方で、目的・利用者・問い・round・fixture・不変条件は変えていない。新しい規則は凍結の前の照合の試行と Phase C の観点の点検（下）が読む。
**凍結の前の点検 2 件（commit `ac87e03a` の HANDOFF の固定 copy、sha256 `09575a577b19218aa27ddca388cdc251bedb6f37255d88a372303853b2d0e623`。owner の依頼「Phase C で測りたい物が確かめられるか、失敗を成功としないか、Phase C で突っ込まれそうな点」を含む）**

- 判定 C の照合の試行（phase-a.md）: 担当は Claude Code の新しい subagent（Anthropic、Claude Opus 5.5。起草・統合をしていない。`独立性制約あり`）。入力は固定 copy の §2.1〜§2.5 と §5 の照合の方式の段落の抜粋（sha256 `2d18959291b772909215dff22568cd6fd34aa64e4bfe47520598bb10630f568b`）だけで、§5.1・会話・repo は渡していない。**盲検でない**（S-1〜S-36 の期待と AC8 の (r…) が本文にある。期待を隠すために本文を書き換えていない）。担当は規則から record の形（15 種の行）と照合を Python で書き、期待を code に書き込まずに S-1〜S-36 に当てた。
  - 結果: 担当の主の読みで、36 件の答えは全て期待と一致した（S-12 は T5 でなく T1 で読み、答えは同じ A3）。一致 36、不一致 0、未実施 0。読み方を選んだ所は 15 か所で、別の読みで答えが変わる所は次の 7 つ: U1 が未判定にする範囲（S-28・S-29・S-30・S-35・S-36）、合成の record の作り方（実体と `_runtime` を結び付けると S-2・S-5・S-9 が変わり、S-17・S-18 は印に当たる）、`LateOverlayRestack` の U2 を前段と後段で分けるか（S-24）、T9 を否定に数えるか、取り直しの record を回数に入れるか、Q2 の (iv) と (iii) の順、X の範囲（足す前の Error）。欠落（欠測）の扱いが T10・T11・(r7) と U2・S-24 で食い違うこと、S-14 が fixture に無い位置を指すこと、L0 の失敗・上書きでない round の C0・Q3 の読みの失敗・`PreU` が切れた時の読みが無いことも挙げた。
  - 反映: 答えを変える読みは全て本文で 1 つに決めた（§2.5 の前提の表、判定の表の順、観測の値と欠落の定義、集約、印、X の範囲、Q2 の順。§5 に合成の作り方と取り直しの手順）。影響する場合の期待は、S-2・S-5・S-9 の説明を実体の結び付きに合わせて書き直し（答えは S-2 が A1、S-5 が A2、S-9 が A1 のまま）、S-14 の位置を `ProbeBoth` に直し、S-24 は後段だけの U2 として R の未判定、S-33 は D だけの未判定、S-28 は D を D1 に直した。S-37〜S-48 を足した。記録した件数は試行した版の結果で、凍結版の検証ではない。試行の script と合成の record は捨て、git にも Phase A snapshot にも入れない。
- Phase C の観点の点検: 担当は Claude Code の別の新しい subagent（Anthropic、Claude Opus 5.5。`独立性制約あり`）。固定 copy の全文と program の差分を読み、実現性を `329a0b1c` の S4-4a の harness と `Scenario.psm1` で確かめた。harness で取れない観測は無い（`EntityId`、Scene の copy の特定、pixel、class の列、`_runtime` の reflection、`-Only` の取り直し）。所見は「今の版は凍結しない方がよい」。採否は主担当が決めた:

| ID | 指摘（要約） | 採否 | 反映先 |
|---|---|---|---|
| F1（阻害） | 同じ record の中で、U2（欠落）・U4 が T の否定（型の外れた `StateSo`、読みの例外）を隠す | 採用 | 判定の表を U1 → T → U2〜U4 の順にし、`StateSo` の正しい class と、型の外れを T4 にする規則を足した。AC8 (r13)・(r14)、S-37・S-38 |
| F2（阻害） | 「欠測」が T10・T11・(r7) と U2・S-24 で食い違い、B と C の照合が割れる | 採用 | 観測の値（`O`・`S`・`他`・`読めない`・`失敗`）と欠落を定義し、欠落は U2 だけにした。`LateOverlayRestack` の後段だけの欠落は R だけを未判定にする。(r7) を「読めない」に直した |
| F3 | Assert の log が X に入らない | 採用 | X を Error・Exception・Assert にし、Warning を添えた。(r15)、S-39 |
| F4 | Scene の直接参照の版に C0 の基準が無く、上書きの前から S の経路を足したことのせいにする | 採用 | C0 で 1 つ目の copy の版を記録し、既に S の record では Q5・Q6 から除く。O-B が時点か登録の順かを区別しないことと、load の前に U1 → O → U2 を登録する形を測っていない物に書いた。S-44 |
| F5 | U3 に単独の基準が無い | 採用 | `AloneU3` を足した（8 種、24 の process）。S-45 |
| F6 | 基準・対照の「process の間の一致」が未定義 | 採用 | 比べる観測の集合を定義し、対照の `_runtime` は 3 つが一致した経路だけを使い、揺れた経路は「対照が揺れる」にした。S-42 |
| F7 | 対照で class が誤る native の否定が未判定に落ちる | 採用 | AC3 の class を U1 から外し、T13（A3、対照でも壊れる）を置いた。S-41 |
| F8 | S-14 が無い位置を指す | 採用 | `ProbeBoth` に直した |
| F9 | 取り直しの主体・手順、GO に届かない時の戻り先が無い | 採用 | §5 に、判定 C が決め、`-Only` で同じ RunId を続け、R の未判定と残る印は Phase A へ、と書いた |
| F10 | 前提の外れが関係しない答えまで未判定にする。P4 が build の共通の file で偽になりうる | 採用 | 前提の表で答えごとの範囲を決め、P4 を fixture の asset を含む file で書き直した |
| F11 | Q3 の「変わった」に向きが無い | 採用 | 対照 41・`LateU` 0 だけを分かれたとし、逆は「足して 1 つになった」と添える。S-43 |
| F12 | X の範囲と場合の文言が合わない | 採用 | X を足す登録の開始行からにし、足す前の件数は record の前提（U1）にした。S-40 |
| F13 | O2 の登録が同じ identity で拒まれうる | 採用 | 例外の message を記録し、R の積めないの中で区別する。S-46 |
| F14 | program の行の「1 つに保たれるか」と `KeyTex` の扱い | 採用 | program と §2.2 の問いの文を直し、`KeyTex` は記録だけと書いた |

- 影響する A2 観点の再レビュー: 要らないと決めた。変えたのは判定の規則・基準の round 1 つ（`AloneU3`）・合成の場合で、目的・利用者・問い・不変条件は変えていない。直した後の版を Phase C の観点の点検の担当にもう一度読ませた結果は下に書く。

**読み直しと照合の試行 2 回目**

- Phase C の観点の読み直し（同じ担当、固定 copy sha256 `fa8eafc8d5ea90553129f08529c134615e6f4b98d565f07fcf75c4122527448b`）: F1〜F14 のうち F4〜F6・F8〜F14 は閉じ、F1・F2 の直しが阻害 B1 を作ったと返した。採否:
  - B1（阻害。「T が U2・U4 を抑える」が答えごとでなく、欠落を含む Q の値が無いので、S-24 で欠落が「戻る」に、S-47 で欠落が O-B に落ちる）: 採用。欠落を含む Q は値を持たず、抑えるのは同じ答えの中で、欠落に依らない T（答えの最も悪い値）だけにした。欠落に依る T は項目が全て観測できた時だけ当たり、別の Q の U2 を抑えない。T7 は U4 だけを抑える。AC8 に (r16)・(r17) を足した。
  - m1（record の前提の外れが他の record の否定と T13 を消す）: 採用。record の前提の外れは 1 回だけ取り直し、他の record の T と T13 を優先する。S-40 を直し、S-48 を足した。
  - m2（AC2・AC3 が Assert を数えない）: 採用。
  - m3（直した規則で照合の試行をしていない）: 採用。下の 2 回目を行った。
- 照合の試行 2 回目（1 回目と同じ担当、固定 copy sha256 `948d8d5f60b55b00d43d5a02cefa3c0f9b3eccdd29c528aeb9fdeb2d17697883` の §2.1〜§2.5 と §5 の 2 段落の抜粋 sha256 `5a4acf7c0a32460fa04f428221bf4701ad8a412b0746ce1a008830a2065c9734`。盲検でない）: S-1〜S-48 のうち一致 45、不一致 3、未実施 0。不一致は S-30（期待は O・R の未判定、出力は前段の T9 から O-B と R 戻る）、S-41（期待は T13 と T4、出力は T13 だけで `LateU` は前提の外れ）、S-48（期待は 3 中 1、出力は 2 中 1）。どれも規則に書いていなかった読みで、担当の読み（前提の外れより他の record の T を採る、外れた record を総数から外す）が意図に合うので、本文にその読みを書き、期待を出力に合わせて直した。他に答えを変える読みとして挙げた所（T の範囲、総数、答え A が読む record、取り直しの中身、欠落に依る T が別の Q の U2 を抑えるか、`PreU` の一致から外す物、上書きの round の L0 の照合、AC10 の読み場所、`AloneU3` の版の語、T の record が印の比較に入るか、U3 の取り直しも U3 の時）は全て本文で 1 つに決めた。欠落に依る T の抑えの範囲は、担当の読みと逆（抑えない）に決めたが、48 件の答えは変わらない（担当が両方の読みで走らせた）。記録した件数は試行した版の結果で、凍結版の検証ではない。試行の script と合成の record は捨てる。

## 6. Phase B 実装結果

- 実装: §3 の file を §4 の順で実装した。製品の code・設定・asmdef の参照は 0 件で、基盤（`Scenario.psm1`）は変えていない。
  - probe（`Tests/Spikes/OverlayProbes/`）: `329a0b1c` の path と GUID で asmdef と `ProbeBaseOnly`・`ProbeOverlayOnly`・`ProbeBoth` を戻し、`ProbeBoth` に `_state`（`ProbeState` への直接参照）を、新しく `ProbeState`（`_tag`・`_value` を serialize し、`_runtime` は serialize しない）を足した。
  - `UnitFixture.cs`（347 行）: fixture を `Assets/OsmSpikeUnit` に印の file 付きで作る。固定 GUID は `"osm-spike-unit/" + folder からの相対 path` の MD5。O の状態への書き換えと S への戻し、root の追加、残りの削除を持つ。`ProbeBoth` の `_state` は Scene を作る直前に StateSo を path から読み直して書き、書いた後の読み直しと保存した Scene の YAML（StateSo の固定 GUID）で確かめ、違えば投げる（下の「HANDOFF との差」）。
  - `UnitBuilds.cs`（531 行）: 第 1 process（`FirstProcess`）。U1・U1d・U2・U3・K を build し、O の状態で O を build して S に戻し、O を O2 へ写す。棚卸しと `ContentLayout.json` から P0〜P6 の生の値を外部 root の `first-facts.json` と record に書く（`digests` 7 つ、`scriptFile`（directory ごとの `found`・`id`・`name`・`sha`・`probes`）、`files`（§2.1.1 の asset ごとに directory ごとの `found`・`id`・`name`・`sha`）、`o2Matches`、`p4`（`observed`・`overlaps`・`sameName`）、`p6`（`observed`・`present`・組ごとの `collides`・`bytesDiffer`）、`problems`）。run・log・後始末・git の読みもこの file に置く。
  - `UnitRounds.cs`（801 行）: 8 種の round（`[UnityTest][Explicit]`、1 process 1 round）。S4-4a の session を写し、次を足した。
    - `write-runtime` の操作: `StateSo` の `_runtime` を reflection で 41 に書く。
    - `StateSo` の snapshot: `_runtime` を `{ok, value, reason}` で持つ。
    - Scene の物の snapshot: `stateRef`（`ProbeBoth` の `_state` の先）を持つ。class の列の `_state` は `{null, name, tag}` に読み替える。
    - 解除の結果: 解除で null になった保持を `droppedNull` に書く。
    - round の後始末: build 名が `unit-` で始まる登録を回収する。
    record は外部 root の `records/<case>.a<試行>.jsonl` で、行は `type`（`round-header`・`round-start`・`op-begin`/`op-end`（`key` は `op:<操作>:<label>`）・`loaded`・`checkpoint`・`counts`・`unity-log`・`round-end`・`round-cleanup`・`process-aftercare`・`process-end` 等）と `seq` を持つ。全ての行の先頭に run id・head・Unity の版・build target・Enter Play Mode の設定・process・round を書く。
  - `UnitVerdict.cs`（1,878 行）: record から §2.5 の Q と答えを決める純粋な関数（補助。判定 C は使わない）。`UnitVerdictReport.Judge`（`UnitVerdictTests.cs` の中）が外部 root の record から `verdict.json` を書く。
  - `UnitVerdictTests.cs`（1,161 行）: AC8 の 69 件。§2.5 の判定の表の全ての行、(r1)〜(r17)、問ごとの欠けた値、印の取り直しを、B が自分で作った合成の record で固定する（Phase A snapshot は受け取っていない）。
  - `tools/s44b0-unit-append.ps1`（130 行）: scenario `s44b0`、checkout X、case の列 `Builds` → 24 の round（`<round>-<1〜3>`）→ `Verdict`。`Scenario.psm1` だけを import する。各 case は試行の record（`Builds` は加えて `first-facts.json` と `layout-<d>.json` 7 つ、`Verdict` は `verdict.json`）を `evidence/<case>/<試行>/` へ退避し、無い物は `<名前>.missing.txt` を残す。引数は §5 の `-Checkout`・`-Head`（S4-4a の名前 `-XRoot`・`-Commit` を別名に残した）と `-RunId`・`-Only`・`-DryRun`。
  - `tools/Harness/tests/ScenarioDriver.Tests.ps1`: 走査の列に driver を 1 項目足し、`-DryRun` が Unity を起動せずに 26 の case を順に通す test を 1 つ足した。
- B の読み（§2 の文から 1 つに決めた所。判定 C は自分の読みで照合する）:
  - Q4 の class の列は component・値・`_state` を含み、material を含まない（material は版と `mainTexture` の版で別に読む）。
  - 後段の T11 の「既載」は L0 と L1 の組。
  - 新しい Scene の copy が複数になった時は U2（T1 にしない）。
  - 外した record（U3、前提の外れ 2 回）は case ごとに数える。「n 中 total」の total は未判定の record を含む。
  - 「StateHolder（下）」は `ProbeBoth` の `_state` の field と読む。
  - O が未判定の時、R は u1 で既に未判定でなければ未判定にする（読まないにしない）。
  - 印の取り直しは同じ case の後の試行と読む。
- 判定 C と owner に挙げる点（凍結版の文のとおりに実装し、B では閉じない）:
  - T6 の record と、取り直しの後も残る Q2 の印が同じ答え A にある時、凍結版の印の規則は字面のとおり答え A を未判定にする（T の record が答えを決める規則より先に印が効く）。`UnitVerdict` は字面のとおりに実装し、`Mark_PersistingWithT6_IsUndecidedByTheFrozenRule` で固定した。PR の計画レビュー（`05374c6b` への 3 巡目）が非ブロッキングとして挙げた点と同じ。意図が「T が勝つ」なら Phase A の文の修正になり、判定 C の照合の読みも同じ所で分かれる。
- HANDOFF との差（B 適応。契約と責務配置を変えない）:
  - **`ProbeBoth` の `_state` の書き方:** 最初の harness の確認（`7fd457e0`）で、build した全ての `SceneU1`・`SceneU2` の `_state` が null だった（layout で Scene の file が StateSo の file に依存していなかった。fixture を作る時点で既に null）。`CreateState` の後に持ち続けた参照を、Scene の作り直し（`NewScene` の Single）をまたいで書いていたのが原因と読み、直前の読み直し・書いた後の読み直し・保存した YAML の照合を足した（`f74a1665`）。直した後の build で `SceneU1`・`SceneU2` の file は StateSo の file に依存し、`SceneU1d`・`SceneU3` は依存しない。原因は推測で、確かめたのは直した後の結果だけ。
  - **Unity の終了 stall:** 下の 2 回とも、XML の完成の後に Unity が終わらない既知の stall だった。README の停止規則の条件（command line がその checkout の project、作成が run の開始より後、親がその run の `run-tests.ps1` の pwsh、thread 1 本で CPU 時間が増え続ける）を確かめて CIM で止め、`forced-termination-note.md` を同じ証拠に置いた。判定 C の測定の run でも起こりうる。
- harness の確認（§4 の手順 6。B の session の record で、判定の入力にしない）:
  - RunId `r20261203-010813`（`7fd457e0`）: 26 の case が全て最後まで走った。`Builds` の Unity が上の stall になり止めた（他の 25 の case は自然終了）。`_state` が null だったので、補助の `verdict.json` は答え A・O・R を U1（前提の外れ）にした。これで上の fixture の誤りが見つかった。
  - RunId `rB2`（`f74a1665`）: `-Only Builds` の後、同じ RunId で残りの 25 の case を続けた。26 の case 全てで `case-end` の `base` が `ok`、隔離なし、test は passed で、step に Unity の終了コードがあり、前後の `git status --porcelain` が同じ。強制終了なし。`first-facts.json` の `problems` は空。補助の `UnitVerdict` は record から全ての答えを、欠けた値や record の形の不一致による未判定なしに読めた（値は判定の入力にしないので書かない。この PC の run の root の `verdict.json` にある）。
  - Game の起動の log（`[AppInit]`、DebugStudio の接続）は数える区間の外。
- 機械検査（`f74a1665`）: `tools/contract-audit.ps1` は errors 0、warnings 0（検査 1〜9）。`tools/docs-audit.ps1` は検査 1・2 に違反なし（警告 3 件は本書を含む HANDOFF の §7・§8 の書式の警告）。`ScenarioDriver.Tests.ps1` は走査の test と本書の `-DryRun` の test が通過。`UnitVerdictTests` は Unity の batch で 69 件 Passed（failed 0）。
- 全 EditMode 回帰（AC12）: 主の checkout の `f74a1665` で `pwsh tools/run-tests.ps1`。XML の root result `Passed`、total 3178、passed 3108、failed 0、inconclusive 25、skipped 45（spike の `[Explicit]` の test は走っていない）。XML の完成の後に上の stall が出たので止めた。`step.json` は `status=failed`・`exitCode=1`（inconclusive による）。止めたので、この取得は自然終了の証拠ではない。AC12 の除外に当たる失敗は無い。
- 未実行: 動作確認（B 以外の実行担当の run）、判定 C の測定の run と照合（B は書かない）、Phase B result snapshot の作成。
- implementation head commit: `f74a1665`
- Phase B 担当・モデル・ベンダー: Claude Code の session（Anthropic）。

### 動作確認

- 対象 head: `f74a16653a942b6fa29722280874034988cc3699`（implementation head）。driver は引き継ぐ commit `931c920f` の worktree から呼んだ（implementation head との差は本書だけ）。検証用の checkout X は基盤の既定の置き場の既存の物で、run の前に HEAD が対象 head、detached、`git status --porcelain` が空、Unity の process は 0 だった。
- 実行担当: 動作確認の session（Claude Code、Anthropic。Phase B の session とは別）。
- 条件と手順: §5 の検証経路の操作 1 つ（driver の 1 回）。目視の条件は無い。
  1. `& ./tools/s44b0-unit-append.ps1 -RunId oc-dry-20261203 -Head f74a16653a942b6fa29722280874034988cc3699 -DryRun` → 26 の case が `Builds`、`AloneU1-1`〜`LateOverlayRestack-3`（8 種 × 3）、`Verdict` の順に出て exit 0。
  2. `& ./tools/s44b0-unit-append.ps1 -RunId oc-20261203-a -Head f74a16653a942b6fa29722280874034988cc3699` → 2026-12-03T03:22:16Z〜03:44:07Z、exit 0。
- 生の観測（run `oc-20261203-a`）:
  - `driver.jsonl`: `run-start` 1（`mode=run`、`commit` が対象 head、checkout X の `head` が対象 head、`unityVersion` 6000.6.9f1、`priorQuarantines` 空）、`case-start` 26、`test-run` 27、`restore` 26、`case-end` 26、scenario の行 26。`quarantine` 0、`process-exit` 0。`in-use` は各 case で `placed` と `cleared` の 2 行（52）。
  - 26 の `case-end` 全てで `base` が `ok`、試行は全て 1。27 の `test-run` 全てで `status=passed`、`unityExitCode` 0、`childExitCode` 0、`terminationConfirmed` 真。各 round と `Builds` の実行件数は 1、`Verdict` は `UnitVerdictTests` 69 件と `UnitVerdictReport.Judge` 1 件。scenario の行の `unityExitCodePresent` は全て真、`gitStatusSame` は全て真。run の後の checkout X は HEAD が対象 head で `git status --porcelain` が空。
  - Unity の終了 stall は出なかった（12 分を超えて生きた Unity の process は 0。強制終了なし）。
  - 証拠: `evidence/<case>/1/` が 26。`.missing.txt` は 0。`record.jsonl` は 25（`Builds` と 24 の round）、`Builds` に `first-facts.json` と `layout-<d>.json` 7 つ、`Verdict` に `verdict.json`。`first-facts.json` の `problems` は空。
  - record の行の種類（25 の record の合計）: `round-header`・`environment`・`round-start`・`round-end`・`round-cleanup` 各 24、`process-start`・`process-aftercare`・`process-end`・`scope` 各 25、`build-start`・`build-end` 各 6、`inventory`・`script-file` 各 7、`first-facts`・`preconditions`・`source-o`・`source-s` 各 1、ほかに `op-begin`・`op-end`・`loaded`・`checkpoint`・`counts`・`read-begin`・`native-begin`・`native-end`・`attribution`・`log-capture`・`unity-log`。
  - `unity-log` の `Log` 以外: `Builds` に `Warning` 6（各 build の `Pipeline: No RuntimePipelineConfig asset found ...`）。`LateOverlayRestack-1`〜`-3` の各 record に `Error` 1（phase `op:register:O2`、message `Failed to register manifest because another manifest with that name was already registered. Build name: 'unit-O'`）、同じ record の `op-end`（`op:register:O2`）の `error` は `System.InvalidOperationException: Failed to register content directory from manifest`（`ContentLoadManager.RegisterContentDirectory`）。U1・O・U2 の登録の `op-end` の `error` は空。他の round に `Log` 以外の行は無い。
  - 補助の `verdict.json` は書かれた（値は判定の入力にしないので書かない）。
- 検証経路の期待との差: なし。O2 の登録の拒否は、§2.1.1 の O2（O の bytes の写し）と §5.1 の F13・S-46 が想定し、AC7 が例外と message の記録を求める観測で、record にその形で残った。答えの読みは判定 C が行う。
- `未実施`: なし。
- 動作確認の担当・モデル・ベンダー: Claude Code の session（Anthropic）。

### 発見 C の差し戻し 1 巡目の修正

- 対象: §7 の F1・F2（どちらも B 適応。答えの読み・判定の表・round の操作の列・`UnitVerdict` は変えない）。変えた file は `UnitRounds.cs` だけ（801 行 → 826 行）。製品の code・設定・asmdef の参照は 0 件。implementation head は `5f82c515`。
  - **F1:** `Register` は製品の backend の登録の呼び出しの例外を受け、`handleValid`（false）・`rootsOfHandle`（空）・`identityMatched`（false）と、その直後の一覧（`listing`・`listingCount`）を `end` に入れてから、同じ例外を `ExceptionDispatchInfo` で投げ直す。`StepAsync` は今までどおり `error` と `exception` を書くので、拒まれた登録の `op-end` に例外と一覧の件数が両方残る。一覧の読みが失敗した時は、先の例外を失わないよう `listingError` に書く（`WriteListing`）。`Unregister` も同じ形にし、解除が例外を投げた物は台帳に残して後始末が解除を試みる。補助の `UnitVerdict` が登録の行から読むのは `identityMatched` が真か（無い時と false は同じ読み）と、最後の解除の `listingCount` だけなので、欄を足しても補助の読みは変わらない。
  - **F2:** Scene の root の選び方は、1 つ目の結果を変数に受け、`== null` で 2 つ目に落とす。`UnitAppend` の残りの `??` は左が C# の型（`string`・`List`・`Dir`・`Held`・`Loadable<Object>`）だけで、契約の対象外。
- 確かめた事（B の session の限定の run。判定の入力にしない）: RunId `rB3`、`-Head 5f82c515 -Only Builds,LateOverlayRestack-1`、2026-12-03 12:55〜13:02（ローカル）、driver は exit 0。2 つの `case-end` の `base` が `ok`、`test-run` は 2 つとも `status=passed`。run の後の checkout X は HEAD が `5f82c515` で `git status --porcelain` が空。
  - `LateOverlayRestack-1` の record の `op:register:O2` の `op-end`: `succeeded` false、`error` は `System.InvalidOperationException: Failed to register content directory from manifest`、`handleValid` false、`listingCount` 3（`listing` は `unit-U2`・`unit-O`・`unit-U1`）、`rootsOfHandle` 空、`identityMatched` false、`listingError` なし。同じ phase の `unity-log` に `Error` 1（`Failed to register manifest because another manifest with that name was already registered. Build name: 'unit-O'`）。U1・O・U2 の登録の `op-end` は前と同じ形（`listingCount` 1・2・3、`identityMatched` 真）。O2 の後の 4 つの解除は前と同じく「観測できなかった（O2 の登録の後）」で、`round-cleanup` は `remaining` 空、`errors` 空、`cleanedUp` 真。
  - `Builds` の `first-facts.json` の `problems` は空。
  - **Unity の終了 stall:** `Builds` の Unity（PID 35632）が XML の完成（12:58:04、Passed 1）の後に終わらなかった。README の停止規則の条件（command line が checkout X の project、作成 12:55:36 が run の開始の後、親がこの run の `run-tests.ps1` の pwsh、thread 1 本で 15 秒に CPU 時間 15.2 秒の増加）を確かめ、13:01:36 に CIM の `Terminate` で止め、`forced-termination-note.md` を run の root の `base/Builds/1/` に置いた。この case の `test-run` の `unityExitCode` 0・`terminationConfirmed` 真は自然終了の証拠ではない。`LateOverlayRestack-1` の Unity は自然終了した。
- 動作確認を取り直さない理由: 変わったのは登録・解除が例外を投げた時の record の欄と、root の選び方の 1 行の書き方だけで、検証経路の操作・case の列・driver は変わらない。例外の経路は上の限定の run の record で確かめた。検証経路の driver の全 case の run は判定 C が GO 候補 head で行う。
- 機械検査（`5f82c515`）: `tools/contract-audit.ps1` は errors 0、warnings 0（検査 1〜9）。Editor のコンパイルは上の run の batch の Unity が通した（test が走った）。
- 未実行: `UnitVerdictTests`（`UnitVerdict.cs` と test は変えていない）、全 EditMode 回帰、`ScenarioDriver.Tests.ps1`（driver は変えていない）。どれも判定必須で、判定 C が GO 候補 head で行う。
- 担当・モデル・ベンダー: Claude Code の session（Anthropic）。

## 7. Phase C

### 発見 C（1 回目）

- 種別: 発見 C。GO 判定はしない。C' は起動しない。
- 対象: implementation base `fd4f8434` から implementation head `f74a1665` までの差分（commit で固定。この PC の git で読んだ）。evidence bundle は未生成で、発見 C は commit の差分で始めた（phase-c の「固定の対象」）。加えて、動作確認の run `oc-20261203-a` の record（この PC の外部 root にある生の record。`evidence stage` していない）を、指摘の一次証拠を確かめるためだけに読んだ。Phase A snapshot は受け取っていない。
- 開始時の照合: HEAD が起動指示の `8aba3e15` で作業ツリーは clean。implementation head は HEAD の祖先で、implementation head から HEAD までの差は本書だけ。PR #236 の状態ブロックの `引き継ぐ commit`・implementation base / head が一致。
- 構造適合（§3 との照合）:
  - 変わった file は §3 の file と、その folder の `.meta`（`Tests/Spikes.meta`・`Tests/Editor/Spikes.meta` 等）だけ。製品の code・設定・asmdef の参照は 0 件。`ScenarioDriver.Tests.ps1` の変更は走査の列への 1 項目と `-DryRun` の test 1 つだけで、§2.9 の範囲。
  - probe の asmdef は参照 0、`autoReferenced` false、`UnityEditor` の参照なし。Editor の code は `OneStarMaker.Tests.Editor` の下だけ。
  - 行数: `UnitVerdict.cs` 1,878（予想 約 1,100、+71%）、`UnitVerdictTests.cs` 1,161（約 800、+45%）、`UnitRounds.cs` 801（約 900）、`UnitBuilds.cs` 531（約 560）、`UnitFixture.cs` 347（約 380）、driver 130（約 250）。`UnitVerdict.cs` の中は JSON の読み書き・期待値（`UnitExpected`、round の操作の列）・前提（`UnitPreconditions`）・判定の型の並びで、S4-4a の `LateVerdict.cs`（`329a0b1c`）と同じ構成。増えたのは判定の関数の部分（答えが 4 つ、record をまたぐ集約、印と取り直し、R の前段・後段）で、§3 の「1 つの判定の表の 1 責務、spike の間だけ」の判断の範囲と読む。分割を求めない。
  - round の操作の列（`UnitExpected.Script`）は §2.2 の表の 8 種の round と、順・物・root・確認点まで一致。`PreU` と `LateU` は U2 の登録の時点の他は同じ列を共有する。
  - P0〜P6 の取り方（`UnitBuilds.Attribute`）は AC1 と一致（P1 の 6 物、P2 の probe の顔ぶれ、P3、P4 の fixture の file の id の重なりと同じ名前の file の記録、P5、P6 の組ごとの `collides`・`bytesDiffer`）。build の出力に子の directory は無く、digest が file の一覧だけを数える作りで足りる。
  - log は `logMessageReceivedThreaded` で `LogType.Log` を含めて溜め、次の行を書く前に書き出すので、record の行の順が発生順を保つ（§2.2 の (j)、X の区間を行の順で読める）。
  - fixture の B 適応（`f74a1665`: StateSo を Scene を作る直前に読み直し、書いた後の読み直しと保存した YAML で確かめる）は、黙って null で build する道を fail-closed で塞ぐ変更で、契約と責務配置を変えない。
  - AC8: `UnitVerdictTests` は 69 件で、判定の表の行（U1・T1〜T13・U2〜U4）、(r1)〜(r17)、問ごと（Q1〜Q5、Q3d、Q6 は (r16)）の欠けた値の test の名前が揃う。中身の照合は判定 C が自分の読みで行う（(k)）。
- 常時契約: `pwsh tools/contract-audit.ps1` は errors 0、warnings 0（検査 1〜9）。新しい `.cs` 9 つは全て先頭が `#nullable enable`。`record`・`Task.Delay`・`Thread.Sleep` なし。偽 null は下の F2 の 1 箇所を除いて `== null` / `!= null` で読む（`StateOf` は `value == null ? null : value` で偽 null を本当の null に直している）。`entry.Object ??` の左は `Loadable<Object>`（C# の class）で対象外。
- **現在の問いを阻害する指摘（B へ差し戻す。どちらも B 適応）:**
  - **F1: 登録が例外を投げた時、登録の結果の行に一覧の件数が無い。** 違反する条件: AC7（「O2 の登録の結果（例外とその message、一覧の件数）」）。同じ経路が AC4（「U2 の登録の結果（例外、一覧の件数、handle ごとの root の `BuildIdentity`）」）にも当たる。一次証拠: `UnitRounds.Register`（`UnitRounds.cs:283-302`）は `d.Backend.Register` が例外を投げると `listing`・`listingCount`・`rootsOfHandle` を `end` に入れる前に抜け、`StepAsync` の catch が `error` と `exception` だけを書く。動作確認の run の `LateOverlayRestack-1`〜`-3` の 3 つの record の全てで、`op-end`（`op:register:O2`、`succeeded` false、`error` は `InvalidOperationException: Failed to register content directory from manifest`）に `listing`・`listingCount` が無い。その後の C4・C5 は「観測できなかった（O2 の登録の後）」で一覧を読まず、一覧を書く次の行は後始末の後の `round-cleanup` の `remaining` だけなので、拒まれた登録の直後の一覧の件数は record のどこにも無い。直し方の向き: 登録の呼び出しが例外を投げても一覧（と handle が有効なら root）を読んで `end` に入れてから例外を返す（`Unregister` も同じ形にしてよい）。答えの読みと判定の表は変えない。
  - **F2: 破棄されうる `GameObject` に `??` を使っている。** 違反する契約: AGENTS.md「Unity の偽 null を忘れない」（§2.10 に転記）。一次証拠: `UnitRounds.cs:362` の `held.Root = roots.FirstOrDefault(x => x != null && ...) ?? roots.FirstOrDefault(x => x != null);`。条件式が Unity の `!=` で絞るので今の経路で偽 null を取り違える順は挙げられないが、契約は字面で禁じている（静的な契約違反）。直し方の向き: 1 つ目の結果を変数に受け、`== null` で 2 つ目に落とす。
- **阻害しない指摘・読みの確認（差し戻しの理由にしない）:**
  - B が挙げた「T6 の record と、取り直しの後も残る Q2 の印が同じ答え A にある時」: 凍結版は印の比較に T の record を含めると明記し（§2.5 の印）、判定定義も「印の取り直しの後も印が残る答えは未判定」で、その時は owner へ返して Phase A へ戻すと定めている。字面どおりに読むと経路は 1 つに決まり、`UnitVerdict` はその字面のとおり。発見 C はこの読みを変えない（変えるなら合否が変わるので Phase A の revision になる）。測定の run でこの組が出た時だけ、判定 C が凍結済みの経路で owner へ返す。
  - Scene の load で新しい copy が 2 つ以上になった時、round は操作の失敗（`outcome` が `multiple-new-copies`）として以後を止め、B の補助の読みは U2 にしている。record は `outcome` と前後の Scene の一覧を生のまま持つので、判定 C は record から自分で読める。変更を求めない。
- 実行したコマンド: `pwsh tools/contract-audit.ps1`（上のとおり）、`git diff --stat`・`git merge-base --is-ancestor`・`grep` による契約の点検、動作確認の record の行の抜き出し（python で `op:register:O2` の前後の行の key を並べた）。
- Unity のテスト: 実行していない。明確な差し戻しが決まったので、判定用の検証は実行しない（phase-c の発見 C）。判定必須（測定の run、`UnitVerdictTests`、`ScenarioDriver.Tests.ps1`、全 EditMode 回帰）は全て未実行で、判定 C が GO 候補 head で行う。
- 巡の数: B と発見 C の差し戻し 1 巡目（上限 4。最初の動作確認は B へ戻していない）。
- 動作確認の証拠の扱い: 修正で implementation head が変わるので、run `oc-20261203-a` は GO 候補 head の判定の入力にならない（§0）。
- 発見 C の担当・モデル・ベンダー: Claude Code の session（Anthropic）。B と同じ model の別 session（commit の `Co-Authored-By` で照合した）なので、`独立性制約あり`（owner の受容の既定による）。

### 発見 C（2 回目。差し戻し 1 巡目の修正の再レビュー）

- 種別: 発見 C。GO 判定はしない。C' は起動しない。
- 対象: implementation base `fd4f8434` から implementation head `5f82c515` までの差分（commit で固定。この PC の git で読んだ）。中心は前の head `f74a1665` から `5f82c515` までの code の差（`UnitRounds.cs` の 1 file、+45 −22）。evidence bundle は未生成。加えて、B の限定の run `rB3`（`5f82c515`。この PC の B の worktree の run の root にある生の record。`evidence stage` していない）の `LateOverlayRestack-1` の record を、F1 の解消の一次証拠を確かめるためだけに読んだ。判定の入力にはしない。Phase A snapshot は受け取っていない。
- 開始時の照合: HEAD が起動指示の `85a86447` で作業ツリーは clean。implementation head `5f82c515` は HEAD の祖先で、`5f82c515` から HEAD までの差は本書だけ。PR #236 の状態ブロックの `引き継ぐ commit`（`85a86447`）・implementation base / head（`fd4f8434` / `5f82c515`）が一致。PR の timeline に前回の発見 C の後の新しいコメントは無い。
- **F1（登録が例外を投げた時の一覧の件数）: 解消。**
  - code: `Register`（`UnitRounds.cs:284-307`）は `d.Backend.Register` の例外を受け、`handleValid`（false）・`rootsOfHandle`（空）・`identityMatched`（false）を `end` に入れ、`WriteListing` で一覧を書いてから `ExceptionDispatchInfo` で投げ直す。`StepAsync`（`:214-267`）の catch は `error` と `exception` を `end` に足し、`op-end` は `end` の全ての欄を書くので、拒まれた登録の `op-end` に例外と一覧の件数が両方残る。一覧の読みの例外は、先の例外がある時だけ `listingError` に受け、無い時は今までどおり投げる。`Unregister` も同じ形で、解除が例外を投げた物は台帳 `_dirs` に残り、後始末が解除を試みる（例外の時に `droppedNull` を書かないのは前と同じ。帰属の手がかりで答えに使わない）。AC4 の「handle ごとの root の `BuildIdentity`」の取り方（`rootsOfHandle`）は変わっていない。
  - 一次証拠（`rB3` の `LateOverlayRestack-1`、`round-header` の head が `5f82c515`）: `op:register:O2` の `op-end` は `succeeded` false、`error` が `System.InvalidOperationException: Failed to register content directory from manifest`、`handleValid` false、`listingCount` 3（`listing` は `unit-U2`・`unit-O`・`unit-U1`）、`rootsOfHandle` 空、`identityMatched` false、`listingError` なし。同じ phase の `unity-log` に `Error` 1（`... Build name: 'unit-O'`）。U1・O・U2 の登録の `op-end` は `listingCount` 1・2・3、`identityMatched` 真。後の 4 つの解除は `observed` false・`unobservedAfter` が `op:register:O2`、`round-cleanup` は `remaining` 空・`errors` 空・`cleanedUp` 真。AC7 の「O2 の登録の結果（例外とその message、一覧の件数）」が 1 つの record に揃う。§6 の B の記述と一致した。
- **F2（`GameObject` への `??`）: 解消。** `UnitRounds.cs:385-387` は 1 つ目の結果を変数に受け、`== null` で 2 つ目に落とす。`UnitAppend` と probe の `.cs` の `??`・`?.`・`is null`・`ReferenceEquals` を grep で全て見た。左辺または受け手はどれも C# の型（`string`・`List`・`JsonObject`・`Dir`・`Held`・`Loadable<Object>`・`FieldInfo`・`MethodInfo`・`UnitLog`）で、破棄されうる `UnityEngine.Object` に使う箇所は無い。
- 修正の差の影響: 変わったのは登録・解除の例外の経路の record の欄と、root の選び方の書き方だけ。round の操作の列（`UnitExpected.Script`）、判定の表、`UnitVerdict` は変わらない。補助の `UnitVerdict` が登録・解除の行から読む欄（`identityMatched`、最後の解除の `listingCount`）の意味も変わらない。成功の経路では一覧を読む時点が root の読みの後に動いたが、どちらも登録の後の読みで、他の操作を挟まない。
- 構造適合と常時契約: 前回（発見 C 1 回目）の照合から変わった file は `UnitRounds.cs` だけで、§3 の file。`UnitRounds.cs` は 826 行（予想 約 900）。製品の code・設定・asmdef の参照は 0 件。`#nullable enable` は残っている。`pwsh tools/contract-audit.ps1` は errors 0、warnings 0（検査 1〜9）。
- **現在の問いを阻害する指摘: なし。** 新しい指摘も無い。前回の「阻害しない指摘・読みの確認」（T6 の record と残る Q2 の印、Scene の新しい copy が 2 つ以上）の扱いは変えない。
- 結論: B と発見 C の差し戻しは 1 巡で収束した。`5f82c515` を GO 候補 head として判定 C へ渡す。
- 実行したコマンド: `git merge-base --is-ancestor`・`git diff --stat`、`git diff f74a1665 5f82c515 -- unity/`、`grep`（null の書き方の点検）、`pwsh tools/contract-audit.ps1`、`rB3` の record の登録・解除・log・後始末の行の抜き出し（python）。
- Unity のテスト: 実行していない。判定必須（測定の run、`UnitVerdictTests`、`ScenarioDriver.Tests.ps1`、全 EditMode 回帰）は全て判定 C が GO 候補 head `5f82c515` で行う。
- 巡の数: B と発見 C の差し戻しは 1 巡（上限 4）。
- 発見 C の担当・モデル・ベンダー: Claude Code の session（Anthropic）。B と同じ系列の別 session なので `独立性制約あり`（owner の受容の既定による）。

### 判定 C（実行担当）

- 種別: 判定 C の実行担当。§5 の判定必須テストを実行し、生の結果を固定して判断担当へ渡す。答え・判定・取り直しの要否は書かない（判断担当が決める。§5、§2.2 の (k)）。
- 開始時の照合: HEAD が起動指示の `27ab3b50` で作業ツリーは clean。implementation head `5f82c515` は HEAD の祖先で、`5f82c515` から HEAD までの差は本書だけ。PR #236 の状態ブロックの `引き継ぐ commit`（`27ab3b50`）・implementation base / head（`fd4f8434` / `5f82c515`）が一致。
- 環境: 検証用の checkout X（基盤の既定の置き場の既存の物）は run の前に HEAD が `5f82c515`、detached、`git status --porcelain` が空。Unity の process は 0。driver と offline test はこの worktree（`27ab3b50`）から呼んだ。
- 実行したコマンドと生の結果:
  1. `& ./tools/s44b0-unit-append.ps1 -RunId jc-dry-20261203 -Head 5f82c515... -DryRun` → `Builds`、`AloneU1-1`〜`LateOverlayRestack-3`（8 種 × 3）、`Verdict` の 26 の case が順に出て exit 0。
  2. `& ./tools/s44b0-unit-append.ps1 -RunId jc-20261203-a -Head 5f82c515...`（sandbox 外）→ 2026-12-03T04:10:49Z〜04:36:47Z、exit 0。`driver.jsonl` は `run-start` 1（`mode=run`、`commit` と checkout X の `head` が `5f82c515`、X の `unityVersion` 6000.6.9f1、`priorQuarantines` 空）、`case-start`・`restore`・`case-end` 各 26、`test-run` 27、`in-use` 52、scenario の行 26。`quarantine` 0。26 の `case-end` 全てで `base` が `ok`、試行は全て 1。27 の `test-run` 全てで `status=passed`、`unityExitCode` 0、`childExitCode` 0、`terminationConfirmed` 真（実行件数は各 round と `Builds` が 1、`Verdict` は `UnitVerdictTests` 69 と `UnitVerdictReport.Judge` 1）。scenario の行の `unityExitCodePresent`・`gitStatusSame` は全て真。26 の case の `after.*` の `git status --porcelain` は全て空。run の後の checkout X は HEAD が `5f82c515` で `git status --porcelain` が空。証拠は `evidence/<case>/1/` が 26、`.missing.txt` は 0、record は 25（`Builds` と 24 の round）。
     - record の `unity-log` の `Log` 以外（観測の写しで、読みではない）: `Builds` に `Warning` 6（`Pipeline: No RuntimePipelineConfig asset found ...`）、`LateOverlayRestack-1`〜`-3` の各 record に `Error` 1（phase `op:register:O2`、`Failed to register manifest because another manifest with that name was already registered. Build name: 'unit-O'`）。他の record に `Log` 以外の行は無い。
     - **Unity の終了 stall:** `Builds` の Unity（PID 11636）が XML の完成（13:13:23 ローカル、Passed 1）の 4 分後も残り、step が無かった。README の停止規則の条件（command line が checkout X の project、作成 13:10:51 が run の開始 13:10:49 の後、親がこの run の `run-tests.ps1` の pwsh（PID 31984）、thread 1 本で 15 秒に CPU 時間 15.1 秒の増加）を確かめ、13:18:17 に CIM の `Terminate` で止め、`forced-termination-note.md` を run の root の `base/Builds/1/` に置いた。この case の `test-run` の `unityExitCode` 0・`terminationConfirmed` 真は自然終了の証拠ではない。他の 25 の case の Unity は自然に終了した。原因の調査はしていない（停止規則）。
  3. `pwsh -NoProfile -File tools/Harness/tests/ScenarioDriver.Tests.ps1 -ResultPath <scratch>` → exit 0、20 executed、0 failed（`PASS S4-4b-0 the unit append scenario dry-run passes Builds, 24 rounds and Verdict in order and starts no Unity` と走査の test を含む）。
  4. `pwsh tools/run-tests.ps1 -OutputRoot <TestResults/jc-ac12>`（空 filter、この worktree の project。code は `5f82c515` と同じ。sandbox 外）→ 2026-12-03T04:37:20Z〜05:04:50Z。XML の root result `Passed`、total 3178、passed 3108、failed 0、inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx`）、skipped 45。`UnitVerdictTests` は 69 件 Passed、spike の `[Explicit]` の test（`UnitRounds` 8・`UnitBuilds` 1・`UnitVerdictReport` 1）は Skipped。`step.json` は `status=failed`・`exitCode=1`（`failure` は `Inconclusive のテストがあります` と `Unity process が正常終了しませんでした: 2`）。Unity は自分で終了した（終了コード 2、stall なし）。AC12 の除外に当たる失敗は無い（failed 0）。
  5. `pwsh tools/contract-audit.ps1` → errors 0、warnings 0（検査 1〜9）。
- 証拠の固定: 上の 1〜5 の生の出力（run の root 全体は 0 byte の file を含むので zip 1 つにし、中の file ごとの bytes と sha256 の表を添えた）を `evidence stage` で固定し、別の process の `fetch` で 12 file の一致を確かめた。保護名に当たる file 名は無く、メールアドレス・秘密らしい文字列も無いことを grep で確かめた。取得案内の在処と状態は §0。
- 判定必須テストのうち未実行: なし。取り直し（印・U3・`PreU` が切れた時・record の前提の外れ）は判断担当が record から決め、要れば `-Only <round>` で同じ RunId `jc-20261203-a` の続きを実行担当に頼む。
- 判定 C の実行担当・モデル・ベンダー: Claude Code の session（Anthropic）。B・動作確認・発見 C とは別 session。

### 判定 C（判断担当）

- 種別: 判定 C の判断担当。実行担当の証拠を読み、答えと判定を決めた。補助の `UnitVerdict` の答え（`verdict.json`）は使っていない（§2.2 の (k)）。
- 開始時の照合: HEAD が起動指示の `2e8bfe08` で作業ツリーは clean。implementation head `5f82c515` は HEAD の祖先で、`5f82c515` から HEAD までの差は本書だけ。PR #236 の状態ブロックの `引き継ぐ commit`（`2e8bfe08`）・implementation base / head（`fd4f8434` / `5f82c515`）が一致。PR の timeline に凍結版の再確認の後の新しいコメントは無い。
- 入力: §0 の取得案内で Phase A snapshot（2 file）と判定 C の測定の run の証拠（12 file）を `fetch` した（どちらも期待 packageSha256 で `passed`）。run の root の zip は scratch に展開して読んだ。
- 照合 script（判定 C の offline 実行。§5）: 判断担当が §2.1.1・§2.2・§2.4・§2.5 から Python で書き、scratch の複製に当てた（資格情報・設定・通信に触れない）。原記録の前に、Phase A snapshot の S-1〜S-48 を合成の record（実の record の形を型にして、凍結版の条件で書き換えた物）で通した。最初の実行で 47 件が一致し、S-11 だけが違った（照合の誤り: Q2 の印を record ごとの値の組で比べていた。凍結版の印は (i)・(ii) の値どうしだけを比べる）。直した後は 48 件全てが凍結版の期待する答えと一致した。script・合成の生成器・両方の出力は判定 C の決定の bundle にある（§0）。
- 前提（§2.5 の前提の表）: 全て成立。
  - build・P0・開始時の digest・AC9（24 の record の全てで Domain Reload 無効、StandaloneWindows64 の Player、Play の回数 1、run id と head と digest が第 1 process と同じ）・AC10 の `git status`（26 の case の `before`・`after` の 52 file が全て空）。
  - P1（6 物の id と sha256 が U1・U2 で一致）・P2・P3・P4・P5（U1・U2 の `EditTex` の一致、O2 と O の全 file の一致）。P1〜P5 は判断担当が layout と棚卸しから読み直した。
  - P4 の同じ名前の file の記録: U3 と U1d に `Resources/unity_builtin_extra` の file とその `.resS` が同じ bytes であり、`BuildManifestHash.txt` は U3・U1d・K の間で bytes が違う。どちらも §2.1.1 の asset を含まない。
  - P6: U3・U1d・K の全てに script をまとめた file があり、3 つの組の全てで native id が衝突し、bytes が違う。
- 基準と対照:
  - AC2: `AloneU1`・`AloneU2`・`AloneU3` は各 3 process で成立し、process の間で一致した。`StateSo` の `_runtime` は Loadable の別の要求から 41、直接参照も 41 だった。
  - AC3: `PreU` は 3 process で成立し、process の間で一致した。C2 の Loadable の要求は U1 の id と U2 の id から同じ実体で、既載と同じ（Q2 は全て (i)）。T13 は無い。
  - 対照の経路の値（3 process で一致）: Loadable の U1 の root（C2）、U2 の root（C2）、L2 の U2 の root（C3）が 41。直接参照の `SceneU1` の 1 つ目（C2・C3）と 2 つ目（C2）が 0、`SceneU2`（C2）が 41。
- 取り直し: なし。U3・record の前提の外れ・印のどれも無い（Q2 は `LateU` の 3 つで全て (ii)）。`Builds` の終了 stall の停止（§7 の実行担当）は、XML と record（`process-end` まで）が揃っており、停止規則のとおり証拠として扱った。
- **答え A: A2（3 中 3、T7）。** 既載を壊さずに足せるが、足したことで状態が分かれる。
  - `LateU` の 3 つの record の全てで、Q1 は無傷（C1・C2・C3）、Q4 は正しく（`SceneU2`、`SceneU1` の 2 つ目の copy、`StateSo` の 2 要求、L2 の要求）、X は 0（Warning も 0）。
  - Q2 は `SharedMat`・`EditTex`・`StateSo` の全てで (ii) 新しい 1 つ。U1 の root と U2 の root からの 2 回の要求は同じ実体を返し、それは既載と別の実体だった（既載を含めれば実体は 2 つ）。
  - Q3: 足したことで分かれた経路は、Loadable の U1 の root（C2）、U2 の root（C2）、L2 の U2 の root（C3）、直接参照の `SceneU2`（C2）。どれも対照 41、`LateU` 0。
  - Q3 の「足して 1 つになった」経路は、直接参照の `SceneU1` の 1 つ目（C2・C3）と 2 つ目（C2）。どれも対照 0、`LateU` 41。
- **答え D: D1（3 中 3）。** 足せる。
  - `LateDisjoint` の 3 つの record の全てで、Q1 は無傷、Q4 は正しい（`SceneU3`、`SceneU1d` の 2 つ目の copy、`StateSo`）。X は 0。
  - Q3d は 1 つ。K の root から引いた `StateSo` は既載と同じ実体で、`_runtime` は 41。`KeyTex` も既載と同じ実体だった（記録だけ）。
  - P6 の条件: script をまとめた file の native id が U3 と U1d・K の間で衝突し、bytes が違う範囲での結果である。
- **答え O: O-B（6 中 6）。** 後から足した単位が上書きを隠す。
  - `LateOverlay` の 3 つと `LateOverlayRestack` の前段の 3 つの全てで、Q5 の観る物は次のとおり。
    - root の要求: U1・O・U2 の各 root から引いた `EditTex` が全て `S`。O の id から引いた要求も `S` だった。
    - Scene の copy: `SceneU1` の 2 つ目の copy の `EditMat` の `mainTexture` は `O`。
  - C0 の 1 つ目の copy は `O` で、Scene の copy の経路は除いていない。
  - root の 3 つの要求は、L0 で保持する `EditTex`（`O` の版）と別の実体を返した。保持中の実体が返っただけの読みには当たらない。
  - `SceneU2` の `EditMat` は `S`（添えるだけ）。Q1 は無傷、Q4 は正しく、X は 0。
- **答え R: 積めない（3 中 3、T11）。**
  - 前段が O-B の 3 つの record の全てで、O2 の登録が拒まれた。例外は `System.InvalidOperationException: Failed to register content directory from manifest`、Unity の `Error` は `Failed to register manifest because another manifest with that name was already registered. Build name: 'unit-O'`。拒まれた直後の一覧は 3 件だった。
  - O2 は O の bytes の写しなので、同じ build 名（同じ identity）の拒否と添える（§2.5 の Q6）。
  - X-R はこの `Error` の 1 件。後段の L3 の要求と C4・C5 は「観測できなかった（O2 の登録の後）」。
- **判定: GO。** 答え A・D・O は未判定でなく一意に読める。答え O が O-B で、答え R も未判定でない（§2.5 の判定定義）。進める最低条件は N1〜N3・E1〜E3・AC1〜AC12 の全てを満たす。
  - AC1: 上の前提と、`Builds` の `process-aftercare`（fixture の folder なし）。AC4〜AC7: 4 つの主の round の record に必須の行が揃い、欠落・重複・順の違いは無い。
  - AC8: `UnitVerdictTests` 69 件 Passed（写像の固定の test。判定には使わない）。AC9・AC10: 上の前提。
  - AC10 の差分: `git diff --name-only fd4f8434 5f82c515` は §3 の file、その folder の `.meta`、Phase A の本書と program だけ。
  - AC11: driver は `Scenario.psm1` だけを import する。`ScenarioDriver.Tests.ps1` は 20 executed・0 failed で、S4-4b-0 の `-DryRun` の test を含む。`-DryRun` の `driver.jsonl` は 26 の case を順に通し、`test-run` は 0。
  - AC12: XML の root result `Passed`、total 3178、passed 3108、failed 0、inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx`）、skipped 45。除外は使っていない。
  - `contract-audit.ps1` は errors 0・warnings 0。測定の run は 26 の `case-end` の全てで `base` が `ok`、27 の `test-run` の全てで `passed`。
- 操作・実行時の条件の証拠: GO 候補 head で、B 以外の実行担当が取った測定の run が揃った。`未実施` は無い。高コスト証拠は無いので、次の C' が最終 C'。
- B が挙げた点（T6 の record と、取り直しの後も残る Q2 の印が同じ答え A にある時）は、この run で起きていない。読みを決める必要は無かった。
- **現在の問いを阻害する指摘: なし。**
- 後続スライスの入力（S4-4b の A1 と owner へ。§2.5 の写しの表に添える）:
  - 答え R の積めないは、O の bytes の写しを同じ build 名のまま積もうとして拒まれた結果である。別に build した、identity の違う上書きを単位の後に積み直す形は測っていない。
  - 答え A2 は次の 2 点の材料になる。共通の物の後の要求は、既載ではなく足した単位の新しい実体に寄る（Q2 (ii)）。状態を持つ共通の物は、Loadable の経路と `SceneU2` の直接参照で、load の前に登録した時と違って分かれる。
- 証拠: 判定 C の決定の bundle（script、合成の S-1〜S-48 と原記録への出力、記録）と、C' の blind bundle を `evidence stage` で固定した。別の process の `fetch` で、全 file（7 と 21）の sha256 が送信元と一致した。取得案内の在処と状態は §0。
- 判定 C の判断担当・モデル・ベンダー: Claude Code の session（Anthropic）。B・動作確認・発見 C・判定 C の実行担当とは別 session。B と同じ系列なので `独立性制約あり`（owner の受容の既定による）。

## 8. Phase C'

- 巡: 1 巡目（最終 C'。高コスト証拠は無い）。対象は implementation base `fd4f8434`..head `5f82c515`。
- 担当・モデル・ベンダー: Codex CLI（OpenAI）、`gpt-5.6-luna`、effort medium（起動前に最小のプローブで使えることを確かめた）。§5 の予約のとおり。Phase A〜C に関与していない新しい session で、B・発見 C・判定 C（Anthropic）と別の系列。OpenAI は Phase A の外部計画レビュー 1 巡目（web の ChatGPT）に関与したので `独立性制約あり`（§5 の予約どおり）。
- 入力: §0 の「C' blind bundle」の取得案内で進行役が `fetch` した 21 file（加工していない。`fetch` の直後に発見 C・判定 C の所見の混入が無いことを確かめた）。bundle の外に、進行役が規則の写し（`AGENTS.md`、`phase-c-prime.md`、`phases-and-handoff.md`、`review-evidence.md`）、head `5f82c515` の diff に出る file と `tools/Harness/Scenario.psm1`・`tools/Harness/README.md`・`unity/Assets/README.md` の `git archive`、測定の run の zip を展開しただけの写しを置いた。本書・PR・発見 C と判定 C の記録は渡していない。
- 記録: C' は repo に書けない sandbox で動いたので、C' の最終メッセージの本文を進行役が下に写した（見出しの段を 1 つ下げ、末尾の担当の行を上の行に置き換えた以外は変えていない）。

### 監査した入力

- `bundle/` の 21 file を全文確認。
- `frozen-plan-A3.md`、Phase B result、`full.patch`、Phase A snapshot、raw README、driver 出力、offline audit、AC12 XML/step/log を確認。
- `run-extracted/` の全 25 `record.jsonl`、`first-facts.json`、7 layout、停止記録を確認。
- `source/` の diff 対象、Harness README/Scenario、rules 4 file を確認。
- `bundle/decision-record.md` は `None (first C' round)`。C/C' の所見・疑念候補の混入は確認されなかった。
- zip の SHA-256 は再計算していない。manifest 459 entries、展開済み record 25 件との対応は確認した。

### 自分で読んだ答え

- **A = A2**
  - `LateU-1..3` の `cp:C2` で、`SharedMat`・`EditTex`・`StateSo` は U1/U2 間で同一 `EntityId`。
  - いずれも L0 の保持物とは別実体。
  - L0 の保持物は `cp:C1`/`cp:C3` で壊れていない。
  - `StateSo` は L0/SceneU1 が `_runtime=41`、追加後の U2/SceneU2/L2 が `0`。
  - `PreU-1..3` は同じ登録を先に行った対照で、対応する Loadable と直接参照は `41`。したがって追加により状態が分かれる。

- **D = D1**
  - `LateDisjoint-1..3` の `cp:C2` で K の `StateSo` は同一実体・`_runtime=41`。
  - SceneU3 と追加後の SceneU1d の component 列・tag/value は正しく、Missing component はない。

- **O = O-B**
  - `LateOverlay-1..3` の `cp:C0` は O 版 pixel。
  - `cp:C2` では U1/O/U2 root の `EditTex` と SceneU1 2 個目の copy が S 版。
  - したがって、後から U2 を足すと起動時の上書き O が隠れる。
  - `LateOverlayRestack-1..3` は O2 登録が同一 manifest name で拒否され、`cp:C4/C5`・Q6 は未観測。凍結表どおり O-B と読む。

- **R = 積めない**
  - `LateOverlayRestack-1..3` の `op:register:O2` は `InvalidOperationException`。
  - 同じ箇所で各 record に `Error` が 1 件あり、後段の Q6 は実行されていない。

- **Q1〜Q6 / X**
  - Q1: LateU は無傷。Overlay の前段も無傷。Restack 後段は O2 拒否で未観測。
  - Q2: LateU の `SharedMat`・`EditTex`・`StateSo` は全て「新しい 1 つ」(ii)。
  - Q3: Loadable の追加後 StateSo は 0、既載の保持物は 41。PreU 対照では 41。直接参照の一部は対照でも分かれる。
  - Q3d: 共通単位 K の状態は 1 つ。
  - Q4: LateU、LateDisjoint、Overlay 前段の class/value は正しい。
  - Q5: 起動時 O → 追加後 S の混在なので O-B。
  - Q6: O2 登録拒否、後段未観測、X-R ありなので「積めない」。
  - X: LateU/LateDisjoint/LateOverlay 前段は Error/Exception/Assert 0。Restack の O2 登録後だけ Error 1 件。

### 受け入れ条件・不変条件・成立条件

- AC1/P1〜P6: `run-extracted/evidence/Builds/1/first-facts.json`
  - 共通 asset の id/sha、script file の id と異なる sha、O の EditTex 差分、U3/U1d/K の衝突、O/O2 byte 一致を確認。
- AC2: `AloneU1/2/3-1..3`。各 `round-start` の `p0=true`、playCount=1、checkpoint 正常、終了・cleanup あり。
- AC3: `PreU-1..3`。操作列、対照の実体、状態、終了を確認。
- AC4〜AC7: `LateU`、`LateDisjoint`、`LateOverlay`、`LateOverlayRestack` 各 3 record。追加順、checkpoint、class/value、実体、log、終了を確認。O2 拒否は AC7 の想定内。
- AC8: `bundle/raw/offline/scenario-driver-tests.log` は 20 executed / 0 failed。Verdict case の UnitVerdictTests は 69 件。
- AC9: 全 round header に Domain Reload 無効、StandaloneWindows64/Player、head/run/digest 一致、playCount=1。
- AC10: 26 case の driver record で復元・clean 状態を確認。Builds の強制終了は停止規則に従う証拠として扱い、自然終了とは扱わない。
- AC11: `bundle/raw/dryrun/driver.jsonl` は Builds → 24 rounds → Verdict の順。driver は `Scenario.psm1` のみ import。
- AC12: `bundle/raw/ac12/results.xml:2` は root `Passed`、total 3178、failed 0。`inconclusive=25`、step は exit 2 だが、凍結 AC12 は XML root Passed/failed 0 を判定対象としている。

§2.2 の (a)〜(l) は、P1〜P6、操作列、playCount、P0、非 serialize `_runtime`、Missing 検査、終了行、対照、log capture、取り直し規則、判定入力分離、Scene 前後差分の各 record で塞がれている。補助 `verdict.json` は答えに使用していない。

### 指摘

#### blocker

- **blocker なし**

#### 非 blocker / 後続入力

- 新規指摘なし。Player、製品登録口、Graphics/目視、性能、途中 unregister は凍結計画の対象外であり、今回の受け入れ条件を拡張しない。

### 残存リスクと監査できなかった範囲

- 実測範囲は Unity 6000.6.9f1、Editor Play、StandaloneWindows64 Player、Domain Reload 無効、同一 Library、合成 fixture、native 直接登録に限定される。
- Player 実機、Domain Reload 有効、製品の登録・install・publish 経路、描画品質、性能、途中 unregister は未判定。
- O2 登録拒否後の Q6 は実行されていないため、R は「積めない」と判定される。
- Builds は XML/record/forced-termination-note が揃っているため停止規則上の証拠として採用したが、Unity の自然終了証拠ではない。
- raw zip の SHA-256 は再計算していない。

### 判定

**PASS**

凍結された AC1〜AC12、N1〜N3、E1〜E3 を阻害する blocker は確認されなかった。生 record から独立に A2、D1、O-B、R「積めない」を再導出でき、残存範囲も凍結計画の対象外に収まっている。

### 進行役の原記録の照合（2026-12-03、owner の Phase D 前のレビュー P1 を受けて）

C' の上の本文は変えずに、ここに追記する。照合したのは、C' の packet の測定の run（`jc-20261203-a`、zip の sha256 `10be4c20…`）の record。版は `EditTex` の pixel の sha256 を §2.1.1 の色から計算して読んだ（S = (200, 40, 40, 255)、O = (40, 200, 200, 255)、8×8）。

- **`SceneU1` の 2 つ目の copy の版（答え O の Q5）:** §7 が正しく、上の C' の本文の「`SceneU1` 2 個目の copy が S 版」は誤り。`LateOverlay-1..3` と `LateOverlayRestack-1..3` の 6 つの record の全てで、次のとおりだった。
  - C0: `SceneU1` の 1 つ目の copy の `EditMat` の `mainTexture`、U1 の root と O の root からの `EditTex` は、全て `O` で同じ実体。
  - C2: U1・O・U2 の各 root からの `EditTex` は全て `S` で、3 つとも同じ実体。L0 で保持する `O` の実体とは別。
  - C2: `SceneU1` の 2 つ目の copy の `EditMat` の `mainTexture` は `O` で、L0 で保持する `EditTex` と同じ実体。`SceneU2` の `EditMat` は `S` で、root からの `S` と同じ実体。
  - つまり、足した後の root の要求は新しい `S` の実体に解決し、足した後に load した `SceneU1` の copy の直接参照は保持中の `O` の実体に解決した。Q5 の分類は「どれかが S、残りが O か S」なので、どちらの読みでも O-B で、C' の答えと判定は変わらない。harvest には §7 の経路ごとの値を使う。
- **答え A の対照の直接参照:** 上の C' の本文の「`PreU` の対応する Loadable と直接参照は 41」は経路によって違う。`PreU-1..3` の C2 では、Loadable の U1 の root・U2 の root と `SceneU2` の `_state` は 41 で同じ実体、`SceneU1` の 1 つ目と 2 つ目の copy の `_state` は 0 で、Loadable と別の実体だった。`LateU-1..3` では逆に、`SceneU1` の `_state` が L0 の Loadable と同じ実体で 41、足した後の Loadable と `SceneU2` の `_state` は 0 だった。§7 の Q3 の経路ごとの書き方（分かれた経路と「足して 1 つになった」経路）と一致する。分類 A2 は変わらない。harvest では経路ごとの値を残す。
- **AC12 の表記:** 上の C' の本文の「step は exit 2」は、§7 の実行担当の記録と区別して読む。`step.json` は `status=failed`・`exitCode=1`（inconclusive 25 と、Unity の終了コード 2 による）で、Unity は自分で終了した（終了コード 2、stall なし）。凍結の AC12 は XML の root result `Passed` と failed 0 で、成り立つ。`Builds` の case は停止規則に従った強制終了で、自然終了の証拠ではない。
- **AC8 の引用:** 上の C' の本文の AC8 の行が挙げる `scenario-driver-tests.log` の 20 executed / 0 failed は AC11 の証拠。AC8 の証拠は `UnitVerdictTests` の 69 件。
- この照合で C' の判定（PASS、blocker なし）を変える事実は見つからなかった。C' の本文に観測の読み違いが 2 か所あったことは、C' の確かさの制約として残す。

## 9. Phase D

### Evidence の保存・引渡し確認（2026-12-03）

- 担当: 動作確認から C' までを回した進行役の session（owner の指示「phaseD やってマージして後始末して」、2026-12-03。マージの判断と task の完了の指示を含む）。HEAD は C' の記録と照合の追記の commit `18c2bf69` で clean、implementation head `5f82c515` は HEAD の祖先で差分は本書だけ、PR の状態ブロックの `引き継ぐ commit` と implementation base / head が一致した。PR の timeline の C' の後の新着は owner の Phase D 前レビュー 1 件（下）だけだった。
- Phase A snapshot: 取得案内の reference と期待 packageSha256 で、非仮想化の pwsh から fetch して `passed`（2 file）。`expectations.json` の 48 件を読めた。状態: **確認済み**（ローカル固定、未昇格）。
- 判定 C の測定の run の証拠: 同じく fetch で `passed`（12 file）。全 EditMode 回帰の XML の root（`Passed`、total 3178、failed 0）と run の zip を読めた。状態: **確認済み**（ローカル固定、未昇格）。
- 判定 C の決定の bundle: 同じく fetch で `passed`（7 file）。照合の記録、合成の S-1〜S-48 と原記録への出力を読めた。状態: **確認済み**（ローカル固定、未昇格）。
- C' blind bundle: C' の起動の前に fetch で `passed`（21 file）、C' が読んだ（§8）。状態: **確認済み**（ローカル固定、未昇格）。
- C' の出力と原記録の照合: C' の最終メッセージ・指示書・Codex の stdout の log と、§8 の追記の元にした原記録の抜き出し（`reconcile-records.txt`）の 4 file を同じ task に `evidence stage` で固定し、別の process の fetch で `passed`、中身を読めた。取得案内は同じ置き場（C' の出力の案内）。状態: **確認済み**（ローカル固定、未昇格）。
- 昇格しない理由: 読み手は全て同じ PC・同じ Windows ユーザーの session と owner で、Cloud・別 host の読み手は無く、owner の昇格の指示も無い（review-evidence「保存先とリモートへの配布」の既定）。保持は Storage の条件（task の終了 + 30 日）に従う。
- 未保存分: 無い。発見 C・判定 C・C' の所見と AC の根拠は本書（git 履歴）にあり、結論は harvest 先と program §5.3 に移した。動作確認の run（`oc-20261203-a`、旧 head `f74a1665`）と B の限定の run（`rB3`）は判定の入力にしていないので保存しない。
- Evidence の日次清掃 job: `pwsh tools/artifacts.ps1 evidence schedule status` が `passed`（登録あり、次回 2026-12-04 03:00）。job 自身の前回の結果は `partial`（blocked 14）で、この確認の基準の外なので直していない。

### 判定 C と C' の突き合わせ

- 答え: 判定 C（§7）は GO・A2・D1・O-B・R「積めない」、C'（§8）も record から同じ答えを読み、PASS。阻害する指摘は両方とも無し。
- 観測の食い違い（owner の Phase D 前レビューの P1）: C' の本文は (1) `LateOverlay` の C2 の `SceneU1` の 2 つ目の copy の `EditMat` の `mainTexture` を `S`、(2) `PreU` の直接参照を一律に 41、と書いた。原記録では (1) は 6 つの record の全てで `O`（保持中の実体と同じ）、(2) は `SceneU1` の直接参照が 0、`SceneU2` の直接参照が 41 で、どちらも §7 が正しかった（§8 の「進行役の原記録の照合」）。どちらも答えの分類（O-B・A2）と判定を変えない。harvest には §7 の経路ごとの値を使った。C' の本文に観測の読み違いが 2 か所あったことは C' の確かさの制約として残し、C' のやり直しはしない（規則上の 2 巡目は修正差分を見る回で、差分が無い。owner と同日に確認した）。
- 表記の違い: AC12 は、`step.json` が `status=failed`・`exitCode=1`（inconclusive 25 と Unity の終了コード 2）、Unity は自分で終了（stall なし）、凍結の AC12（XML の root `Passed`・failed 0）は成立。`Builds` の case は停止規則に従った強制終了で、自然終了の証拠ではない。C' の「step は exit 2」はこの区別の誤記。

### PR のレビューへの対応

- owner の Phase D 前レビュー（2026-12-03、head `8dd434a5`。判定は「Phase D への移行を支持、マージ・harvest 前に P1 の照合」）: P1 は上の突き合わせと §8 の追記で扱った。非阻害の引継ぎ確認（AC12 の区別、A2 は共有実体の単一性を保証しない、D1 の範囲、R は同じ manifest 名の拒否、証拠の保存を先に）は harvest の文言と上の記録に入れた。S4-4b への提案（D1 の単一所有の形を第一候補に、program §5.3 と 13 章の契約は維持、状態の分離を resolver で隠さない、上書きの再登録を当然の前提にしない、スパイクだけから配布方式を確定しない）は、program §5.3 の「S4-4b と Stage II への入力」に owner の提案（決定ではない）として書いた。

### harvest と後始末

- harvest: [CONTENT_DIRECTORY_BUILD_FACTS.md](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md) に「同じ revision の単位を load の後に足す（Editor、6000.6.9f1）」の節と「測り直し」の harness（commit `5f82c515`、driver の起動）を足し、冒頭の範囲の段落に節を足した。[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「base と上書きの登録契約」の実測の在処と「時点」に実測を足した（**禁止は解いていない**）。program §5.3 に結論と S4-4b と Stage II への入力、§8 の S4-4b-0 の行を完了に、S4-4b の行の開始条件と入力を、§9.1 の利用者表の S4-4b の行を直した。
- 削除: spike の code（`Tests/Editor/Spikes/UnitAppend/`、`Tests/Spikes/OverlayProbes/` と folder の `.meta`）、driver の `tools/s44b0-unit-append.ps1`、`ScenarioDriver.Tests.ps1` の走査の列と `-DryRun` の test、本書を次の commit で消す。製品の file は変えていない。git 履歴の `5f82c515` に残る。
- task の終了（`workflow-task.ps1 end`）: マージの後に行う。
- 担当・モデル: Claude Code の session（Anthropic、Claude Opus 5.5）。
