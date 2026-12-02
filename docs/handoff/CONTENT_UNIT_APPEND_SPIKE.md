# 同じ revision の単位を Play の途中に足した時の実測 — S4-4b-0

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。空欄を保存済み・引渡し済みと扱わない。

- type: `slice`（スパイク。[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4b の A1 が S4-4b の前に置いた行 S4-4b-0。分け方は §2.8）
- status: `A`（Phase A revision 0 の A3 統合案。A2 の 3 件と外部計画レビュー 1 巡目を反映。未凍結）
- branch: `claude/content-unit-append-spike`（PR の base は `develop`）
- implementation base commit: `fd4f84345bf2e0e9541ea1b635b1b7c83ab46e16`（`develop`、2026-12-03）
- implementation head commit: `未固定`
- A3 凍結記録: `未凍結`（owner は 2026-12-03 に、外部計画レビューの後に凍結を判断すると決めた）
- risk: `high`（製品 code は変えない。結論が S4-4b の層の契約と、Stage II の配布単位を BuildSystem がどう作るかを決める。Phase D まで test の制約の無い asmdef を 1 つ project に戻す。§3）
- owner: root（依頼者）
- created: 2026-12-03
- expires: 2027-01-31、または Phase D で harvest・削除した時点
- harvest to: [実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（新しい節「同じ revision の単位を load の後に足す（Editor、6000.6.9f1）」と「測り直し」）、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「base と上書きの登録契約」の「時点」「測った設定」（実測の在処を足す。**禁止は解かない**。解くのは製品の口で確かめる S4-4b）、[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §5.3 の配布粒度と §8 の S4-4b-0・S4-4b の行。実験の code は製品に残さず git 履歴に置く（S2-1・S4-4a と同じ）
- Phase A snapshot の取得案内・状態: 未生成（判定 C の合成の場合と期待は凍結の直前に固定する。§5）
- Phase B result snapshot / evidence bundle / C' blind bundle の取得案内・状態: 未生成
- 引継ぎ票:
  - 次の Phase・役割: Phase A（A3 の外部計画レビューの反映と、owner の凍結判断）。
  - 次の作業: Draft PR の外部計画レビューの指摘を §5.1 の基準で採否し、1 巡につき 1 commit で直す。凍結の前に §5 の照合の試行を 1 回行い、§2.11 の D 項目の owner の裁定を記録してから凍結版を commit する。
  - 読む範囲: 既定（SKILL.md の Phase A の行。全節）。
  - 引き継ぐ commit: この票を含む commit（SHA は PR の状態ブロックで渡す）。implementation head は `未固定`。
  - 必要な権限: なし（Phase A は Unity を起動しない）。
  - 停止規則: §2.11 の D 項目は owner の裁定まで凍結しない。
  - 引き渡さないもの: なし。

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

- このスライスが答える問い: 同じ source の状態から別々に build した単位を、最初の Scene と asset を load した後に足した Editor の Play で、既に載せた物は壊れず、足した後に載せた物は正しい class と値になり、id の重なる共通の物は 1 つの実体と状態に保たれるか。起動の時に重ねた上書きの版は、後から足した単位で隠されるか。
- 成果の範囲: 「この PC、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、Enter Play Mode は Domain Reload 無効、`run-tests.ps1` の batch（`-nographics`）、loose file、合成 fixture 1 つ、全ての単位を同じ `Library` で build、製品の口と検証を通さない native の登録」に限る。record の先頭に書く。仕組みの推測は事実と分けて書く。
- round の種類（どれも 3 つの process で 1 回ずつ。計 21 の process）:

| round | 登録と操作の列 |
|---|---|
| `AloneU1` | U1 を登録 → `SceneU1` を load、`SharedMat`・`EditTex`・`StateSo` を U1 の root から `Loadable` で load → `StateSo` の `_runtime` に 41 を書く → 確認点（`StateSo` を U1 の root からもう一度 `Loadable` で引いた物と、`SceneU1` の `_state` の `_runtime` を読む。単独の基準）→ 全て離して解除（解除の直後に保持物の `== null` を記録） |
| `AloneU2` | U2 で同じ（`SceneU2`） |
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
| E2 | 基準: `AloneU1`・`AloneU2`・`PreU` が 3 つの process ずつ record にあり、単独の基準と対照が成り立つ |
| E3 | 答え: `LateU`・`LateDisjoint`・`LateOverlay`・`LateOverlayRestack` が 3 つの process ずつ record にあり（終了行まで、または §2.5 の判定の表で答えが決まる所まで）、§2.5 の答え A・D・O（O-B の時は R も）が一意に読める |

### 2.4 受け入れ条件

- **AC1（E1・N1）準備:** 第 1 process が fixture を固定 GUID で作り、§2.1.1 の順で build し、棚卸しと `ContentLayout.json` から次を登録の前に record に書く。P1: U1 と U2 の両方にある `SharedMat`・`SharedTex`・`SharedShader`・`EditTex`・`EditMat`・`StateSo` の `ObjectId` が等しく、file の sha256 が等しい。P2: script をまとめた file が U1 と U2 にあり id が同じで sha256 が違い、`SourceAssets` の probe の型が §2.1.1 の顔ぶれと一致する。P3: O の `EditTex` の file の sha256 が U1 の `EditTex` と違い、`ObjectId` が等しい。P4: U3・U1d・K の file のうち、script をまとめた file を除いて互いに名前も sha256 も重ならず、U3 は U1・U2 とも重ならない。P5: U1 と U2 の `EditTex` の file の sha256 が等しく、O2 の全ての file が O と名前と sha256 で等しい。P6（値の記録。真偽の前提ではない）: script をまとめた file が U3・U1d・K のそれぞれにあるか、その native id が互いに衝突するか、衝突する組の sha256 が違うか、を layout と棚卸しから書く（答え D の範囲を決める。外部計画レビューの P1-3）。終わりに fixture の folder を消し、process の前後の `git status --porcelain` が同じ。判定は補助の判定 code の純粋な関数が record の生の値から決める。不合格の例: P1 で `StateSo` の id が U1 と U2 で違う → 未判定（共通の物の id が重なる前提が崩れ、問いが立たない）で Phase A へ戻す。
- **AC2（E2・N2）単独の基準:** `AloneU1` と `AloneU2` の 3 つの process の全てで、終了行があり、操作が全て成功し、段の Error・Exception が 0 件で、版・class の列と値・pixel・実体の数（載せた物ごとに 1）・`StateSo` の `_value` が fixture の定義と一致し、`StateSo` の `_runtime` が Loadable の別の要求から 41 と読め（読めない時は `_runtime` の読みが成り立たないので未判定）、`_state`（直接参照）の `_runtime` を記録し（0 でも AC2 は満たす。単独で既に分かれる事実として後の比較の基準にする）、process の間で観測の行が一致する。不合格の例: `AloneU2` で `ProbeOverlayOnly` の位置が Missing → 未判定。
- **AC3（E2・N2）対照:** `PreU` の 3 つの process の全てで、AC2 の終了行・操作の成功・Error 0・process の間の一致を引き継ぎ、record の操作の列が `LateU` と U2 の登録の時点の他は同じで（行の種類と順で照合する）、加えて C2 で、`Loadable` の `SharedMat`・`EditTex`・`StateSo` が U1 の id と U2 の id から同じ `EntityId`、`SceneU1` と `SceneU2` の class が正しい、を満たす（実測の事実「同じ file を持つ 2 つの directory の登録」の `Loadable` の実体 1 を再現する）。直接参照の実体の数（`SharedMat`・`SharedTex`・`SharedShader`・`EditMat`・`EditTex` が 2 以下）と `StateSo` の直接参照と `Loadable` が同じ実体か、`StateSo` の各経路（§2.5 の Q3 の経路の名前）の `_runtime` と Q2 の値は記録して `LateU` の対照にし、再現の条件にしない（直接参照の数は 6000.6.0f1 の実測で、`ScriptableObject` は測っていない）。不合格の例: U1 の id と U2 の id の `SharedMat` が別の `EntityId` → 未判定（6000.6.9f1 で対照の答えが変わった事実として owner へ返す）。
- **AC4（E3・N2）`LateU`:** 3 つの process の全てで、record に、登録の順（U1 の登録の結果の行が L0 の最初の load の開始行より前、U2 の登録の開始行が C0 の行より後）、L0 の各物の load の直後の値、U2 の登録の結果（例外、一覧の件数、handle ごとの root の `BuildIdentity`）、C1・C2・C3 の壊れた項目、L1・L2 の各要求の結果（版、`EntityId`、既載と同じか、class の列と値、参照の内容、`StateSo` の `_runtime`）、終わりの解除の結果と一覧の件数、段ごとの Error・Exception がある。または §2.5 の判定の表で答えが決まる所まである。合格の例: U2 を足した後に U2 の id から取った `StateSo` の `_runtime` が 0（既載と別の実体。状態は「分かれた」と読める）。不合格の例: U2 の登録の開始行が L0 の最初の load より前 → 未判定。
- **AC5（E3・N2）`LateDisjoint`:** 3 つの process の全てで、AC4 と同じ種類の行（K・U1d・U3 の登録、C0〜C2、L1 の各要求の結果、`SceneU1d` の 2 つ目の copy の class、K の root から引いた `StateSo` の `_runtime` と既載と同じか、終わりの解除）がある。合格の例: U3 を足した後に load した `SceneU1d` の 2 つ目の copy の `ProbeBaseOnly` が正しい（U3 の script の file が U1d の型を隠さない）。
- **AC6（E3・N2）`LateOverlay`:** 3 つの process の全てで、C0 で `EditTex` が U1 の id と O の id から O の版であり、C1・C2 の壊れた項目と、L1 の各 id の `EditTex` の版、`SceneU1` の 2 つ目の copy の `EditMat` の `mainTexture` の版、`SceneU2` の `EditMat` の `mainTexture` の版がある。C0 で O の版でない record は未判定（上書きの前提の不成立）。合格の読みの例: U2 を足した後に U1 の id から取った `EditTex` が S の版 → 答え O-B（後から足した単位が上書きを隠す）。
- **AC7（E3・N2）`LateOverlayRestack`:** 3 つの process の全てで、`LateOverlay` の C2 までの行（前段。U2 の root からの `EditTex` を含む）に加えて、O2 の登録の開始行（前段と後段の境）、O2 の登録の結果（例外、一覧の件数）、C4・C5 の壊れた項目、L3 の各 root の `EditTex` の版、`SceneU1` の 3 つ目の copy の `EditMat` の `mainTexture` の版がある。
- **AC8（N2）判定の語の写像:** 補助の判定 code の単体 test（Unity を使わない合成の record）が、§2.5 の判定の表の全ての行に 1 件以上の record を持ち、§5 の合成の場合と同じ答えを返す。欠けた値を既定値で埋めて肯定の答えにしないことを、問ごとに 1 件以上で固定する。加えて次の合成の record を必ず持つ（外部計画レビューの P1-1）: (r1) `LateOverlay` が全て正常で Q5 = O-B、`LateOverlayRestack` の前段も O-B、O2 の登録が例外 → 答え O は O-B、R は積めない。(r2) 同じ前段で、O2 の登録の後に Error が 1 件 → O-B、積めない。(r3) 同じ前段で、O2 の登録の後に落ちた → O-B、積めない。(r4) Q5 = O-A で、O2 の登録が例外 → O-A、R は参考の積めない（GO の条件に入れない）。(r5) `LateOverlay` の操作・class・log が正常で、U2 の root からの `EditTex` だけがどの版でもない → O-C。(r6) `LateOverlayRestack` の前段の Q5 が O-A で、`LateOverlay` は O-B → R は未判定、答え O は O-B のまま。(r7) Q6 の 1 つの要求が欠測 → 積めない（戻るにしない）。この test は写像を守るだけで、判定 C の読みの代わりではない。
- **AC9（N2）Play の条件:** 全ての round の record の先頭に、Domain Reload 無効、Active Build Target が StandaloneWindows64 の Player、その process の Play の回数が 1、run id と head が第 1 process と同じ、round の開始時に取り直した単位の digest が第 1 process の値と同じ、が書かれている。違う record は未判定。
- **AC10（N3）残さない:** Phase B の commit が変える file が §3 の file だけである（`git diff --stat <implementation base> <implementation head>`。Phase A の commit が変えた本書と program は除いて読む）。測定の run の全ての case で、基盤の `after.*` の `git status --porcelain` が空で、基盤の台帳に終了を確かめていない Unity の process が無い。
- **AC11（N3）基盤の境界:** driver（`tools/s44b0-unit-append.ps1`）が `Scenario.psm1` だけを import し、`ScenarioDriver.Tests.ps1` の走査の列に足して `Get-DriverScanFindings` が 0 件、`-DryRun` が Unity を起動せずに case の列（`Builds`、21 の round（7 種 × 3）、`Verdict`）を順に通す。
- **AC12（全体）全 EditMode 回帰:** GO 候補 head で `pwsh tools/run-tests.ps1` の XML の failed 0 と root result `Passed`。S4-4a の AC10 と同じ除外（S5-0 の再試行の上限を超えた `ContentStagingMove.Move` の access denied で、呼び手が `BuildContentCoordinator` か `ContentTransportPublisher` の物だけ。test の名前と message を判定の記録に挙げる）。

### 2.5 各問の答え、スパイクの答え、判定定義

- **各問の答え（主の round の観測から機械的に決める）:**
  - **Q1 既載の無傷（主の round の、足した後の確認点。`LateOverlayRestack` は O2 の登録の開始より前の確認点だけ。O2 の後は R が読む）:** 無傷 / 壊れた（物・項目・確認点）。
  - **Q2 共通の物の実体（`LateU` の C2。`PreU` の C2 を対照として並べる）:** `SharedMat`・`EditTex`・`StateSo` ごとに、U1 の root と U2 の root から引いた 2 回の要求（P1 により渡す id の値は同じ。要求の id はどの単位から読んだかを示さない）が (i) どちらも既載と同じ `EntityId`（**既載に寄る**）/ (ii) どちらも同じで既載と別（**新しい 1 つ**。既載を含めれば実体は 2 つ）/ (iv) 失敗かどの版でもない（**不成立**）。2 回の要求が別の `EntityId` の時は (iii) **揺れ**とし、未判定にする（U4）。Q2 は「既載を壊さずに足せるか」の材料で、「共通の物の実体が常に 1 つ」の保証として読まない。
  - **Q3 状態（`LateU` と `PreU` の C2・C3。経路ごと）:** `StateSo` の `_runtime` を、Loadable の経路（U1 の root、U2 の root、L2 の U2 の root）と直接参照の経路（`SceneU1` の 1 つ目と 2 つ目の copy の `_state`、`SceneU2` の `_state`）に分けて読む。`PreU` は U2 の登録を L0 の前に置く以外は `LateU` と同じ操作の列なので（§2.2）、経路は同じ名前どうしで対応する。経路ごとに `PreU` の値（**対照の状態**: 41 か 0）と `LateU` の値を並べ、`LateU` が `PreU` と違う経路を **足したことで変わった** とする。Loadable の経路が `LateU` で全て 41 なら **Loadable は 1 つ**。対照で既に 0 の経路は「対照でも分かれる」と書き、足したことのせいにしない。
  - **Q3d 共通の単位の状態（`LateDisjoint` の C2）:** K の root から引いた `StateSo` が既載と同じ `EntityId` で `_runtime` が 41 なら **1 つ**、それ以外は **分かれた**。
  - **Q4 足した後の class（主の round で足した後に載せた全ての物。`LateOverlayRestack` は O2 の登録の開始より前だけ）:** 正しい / 誤り（Scene、位置、型。足した単位の Scene か、足した後の先の単位の Scene かを分ける）。
  - **Q5 上書きの版（`LateOverlay` の C2 と、`LateOverlayRestack` の C2）:** 観る物は、U1・O・U2 の各 root から引いた `EditTex`（同じ id でも要求ごとに別の観測として読む）と、`SceneU1` の 2 つ目の copy の `EditMat` の `mainTexture`。全てが O の版なら **O-A**、どれかが S の版で残りが O か S の版なら **O-B**（後から足した単位が上書きを隠す）、どれかが load の失敗かどの版でもない（O でも S でもない pixel、欠測）なら **O-C**。`SceneU2` の `EditMat` の版（直接参照は自分の単位の中で解決する見込みで S）は添える。
  - **Q6 積み直し（`LateOverlayRestack` の O2 の登録の開始より後。C4・C5）:** 観る物は、U1・O・U2・O2 の各 root からの `EditTex` と `SceneU1` の 3 つ目の copy の `EditMat` の `mainTexture`。全てが O の版なら **戻る**、どれかが S の版で残りが O か S の版なら **戻らない**、O2 の登録の失敗・O2 の後の操作の失敗・O2 の後の既載の破損（C4・C5）・O2 の後の class の誤り・O2 の後の Error・Exception・O2 の後に落ちた・どれかが load の失敗かどの版でもない、のどれかなら **積めない**（どれに当たったかを添える）。
  - **X 段の Error・Exception:** 主の round の、最初の登録の開始行から終了行までの件数。`LateOverlayRestack` は O2 の登録の開始行の前（X）と後（X-R）に分ける。
- **スパイクの答え（4 つ。どれも Q と X と「描画は未測」を添える）:**
  - **答え A（同じ revision の複製の単位）:** `LateU` と対照 `PreU` から。A1 **既載を壊さずに足せる**（Q1 無傷、Q4 正しい、Q2 が不成立でない、Q3 で足したことで変わった経路が無い、X が 0。Q2 の値と、対照でも分かれる経路を必ず添える）/ A2 **足せるが、足したことで状態が変わる**（A1 の条件のうち Q3 だけが外れる。変わった経路を添える）/ A3 **この fixture と順では足せない**（Q1 壊れた、Q4 誤り、Q2 不成立、X が 1 件以上、操作の失敗、落ちた）。
  - **答え D（共通の単位と、それと重ならない単位）:** `LateDisjoint` から。D1 **足せる** / D2 **足せるが共通の単位の状態が分かれる**（Q3d だけが外れる）/ D3 **この fixture と順では足せない**。D の答えには、AC1 の P6 が示した script の file の条件（U3 と U1d・K の script の file の native id が衝突して bytes が違う / 衝突しない）を必ず添える。衝突しない時の答えは、その範囲の結果として区別する。
  - **答え O（上書きの後に単位を足す）:** `LateOverlay` の Q5 から（O-A / O-B / O-C）。`LateOverlay` で Q1 壊れた・Q4 誤り・X が 1 件以上・操作の失敗・落ちた時は O-C。
  - **答え R（積み直し）:** `LateOverlayRestack` から、答え O と別に出す。前段（O2 の登録の開始より前）の観測から Q5 を読み、`LateOverlay` の Q5 と同じでなければ R は未判定（前段の非再現。答え O は変えない）。同じなら、O2 の登録の開始より後の観測から Q6 を読んで R とする（戻る / 戻らない / 積めない）。O2 の後の失敗・破損・class の誤り・Error・落ちた、は R の「積めない」だけに入り、答え O を変えない。答え O が O-A の時、R は参考として添えるだけで、写しの表に使わない。答え O が O-C の時、R は読まない。
  - 各答えは round の 3 つの record のそれぞれを読み、どれかが未判定なら未判定、そうでなければ最も悪い物（A3 > A2 > A1、D3 > D2 > D1、O-C > O-B > O-A、積めない > 戻らない > 戻る）を採る。
- **判定の表（record ごと。上から U を見て当たれば、その round の答えを未判定にする。当たらなければ T を全て見て、round の答えごとに最も悪い物。T の「足せない」は、その round が出す答えの最も悪い値（A3・D3・O-C）を指す。`LateOverlayRestack` の行は、O2 の登録の開始より前の事象を「前段」、後の事象を「後段」と呼ぶ）:**

| 行 | record の状態 | 答え |
|---|---|---|
| U1 | 前提の外れ: build できない、P0〜P6 のどれかが偽（P6 は値の記録で、偽にはならない）、開始時の digest が違う、先頭が AC9 を満たさない、開始行が無い、登録の順が round の定義と違う、最初の登録が失敗した、単独の基準（AC2）か対照（AC3）が成り立たない、C0 の観測が fixture の定義（`LateOverlay`・`LateOverlayRestack` は O の版）と違う | 未判定 |
| U2 | 終了行があるのに必須の行（確認点、各操作の結果、各要求、class の列、計数、`_runtime`、一覧）が欠ける・重複・順が逆・未知の値（値「観測できなかった（どの操作の後か）」は、その前に操作の失敗の行がある時だけ許す） | 未判定 |
| U3 | 終了行が無く、最後の行が足す登録（`LateOverlayRestack` は U2 の登録）の開始行より前 | その試行を採らない（1 回だけ取り直し、取り直しも U3 なら未判定として B へ戻す） |
| U4 | Q2 が揺れ | 未判定 |
| U5 | `LateOverlayRestack` の前段の Q5 が、`LateOverlay` の答え O と違う | R だけ未判定（答え O は変えない） |
| T1 | 操作の失敗（足す登録、足した後の load・unload・`Release`・`UnloadUnusedAssets`、終わりの解除、解除の後の一覧が 0 件でない）。`LateOverlayRestack` は前段だけ | 足せない（A3 / D3 / O-C。`LateOverlayRestack` の前段の失敗は R の未判定（U5 と同じ扱い）） |
| T2 | 終了行が無く、最後の行が足す登録の開始行かそれより後（落ちた・止めた）。`LateOverlayRestack` は最後の行が前段にある時だけ | 足せない（止まった所を添える。`LateOverlayRestack` の前段なら R の未判定） |
| T3 | Q1 壊れた | 足せない |
| T4 | Q4 誤り | 足せない |
| T5 | Q2 不成立（`LateU`） | A3 |
| T6 | X が 1 件以上 | 足せない（`LateOverlayRestack` の X なら R の未判定） |
| T7 | Q3 で足したことで変わった経路がある（`LateU`） | A2 |
| T8 | Q3d が分かれた（`LateDisjoint`） | D2 |
| T9 | Q5 が O-B（`LateOverlay`） | O-B |
| T10 | Q5 が O-C（`LateOverlay`。操作・class・log が正常でも、どれかの要求がどの版でもない・欠測） | O-C |
| T11 | `LateOverlayRestack` の後段: O2 の登録の失敗、後段の操作の失敗、後段の既載の破損、後段の class の誤り、X-R が 1 件以上、最後の行が後段にある（落ちた・止めた）、Q6 のどれかの要求が失敗かどの版でもない | R の積めない（当たった物を添える。答え O は変えない） |
| T12 | `LateOverlayRestack` の後段の Q6 が戻らない | R の戻らない |

- 操作の失敗か record の切れ目の後で観測できなかった物は「観測できなかった（どの操作の後か）」と書き、無傷・正しい・1 つ・戻るに数えない。前段の非再現・証拠の不足（U の行）と、native の否定の結果（T の行）を混ぜない。
- **印「process の間で観測が違う」:** 主の round で、同じ round の 3 つの process の観測の行（版、既載と同じか、class、数、壊れた項目、操作の成否、`_runtime`、Error の件数）が一致しない時に付け、3 つの値を並べる。`EntityId` の値・時刻・pid は比べない。印の付いた round の答えは未判定とし、その round だけを 3 つの process でもう 1 回取り直す。取り直しにも印が付けば、その答えは未判定のまま owner へ返す（Unity の挙動の揺れで、語で読めない）。最も悪い答えを採る規則は、印の無い round にだけ使う。
- **試行の採否・hang・終了の stall:** S4-4a の §2.5 の「試行の採否」「測定の途中の hang と終了の stall」と同じ規則（基盤の記録の値で読み、U3 の試行は 1 回だけ取り直す。hang は round の test の `Timeout` 30 分か、record の最後の書き込みから 10 分の無変化で停止規則に従って止める）を本書の規則として採る。
- **判定定義:** 合否は「答えが証拠付きで出たか」で決め、答えの向きは合否に使わない。**GO** は、答え A・D・O が未判定でなく一意に読めること（印の取り直しの後も印が残る答えは未判定）。答え R は、答え O が O-B の時だけ GO の条件に入る（O-A・O-C の時は参考か読まない）。未判定の時は結論を出さず、harness・fixture・環境の問題は B へ、Unity の挙動が定義した語で読めない時は Phase A へ戻す。CONDITIONAL ACCEPT と NO-GO は使わない。round の test が assert するのは harness の成立だけで、答えの向きは assert しない。
- **S4-4b と Stage II への写し（判定ではない。結論に添えて owner へ渡す）:** どの答えも、この fixture・この順・この PC の native の登録の答えで、製品の resolver・`AssetManagement` での identity・所有・lease の証明でも、Stage II 全体の可否の証明でもない。13 章の禁止は S4-4b が製品の口で確かめるまで残す。program §5.3 の既存の方針（開発では重複を許し、リリースでは重複させない。目的別 build 同士の混ぜ方は主にしない）は、どの答えでも自動では変わらない。本書が渡すのは「native で成立した候補」「この fixture と順で成立しなかった候補」「測っていない物」の 3 つで、どの形を採るか・配布の契約は owner と S4-4b の A1 が決める。

| 答え | 渡す物 |
|---|---|
| A1 | 成立した候補: 同じ revision から共通の物を複製した単位を、既載を壊さずに Play の途中に足す形（開発の経路の重複は §5.3 の方針の範囲）。Q2 の値（共通の物の後の要求が既載に寄るか新しい実体か）と、対照でも分かれる直接参照の経路の状態を添える。共通の物の実体と状態が 1 つに保たれる保証ではない |
| A2 | 成立した候補（条件つき）: 足せるが、足したことで状態が変わる経路がある（どの経路か）。状態を持つ共通の物の置き方を決める材料として渡す |
| A3 | この fixture と順で成立しなかった候補: 共通の物を複製した単位を途中に足す形。失敗した所を添える。Stage II の他の形の否定ではない |
| D1 | 成立した候補: 状態を持つ共通の物を共通の単位だけに置き、Scene の単位はそれを直接参照せず runtime の key で引く形（単一所有の形）。P6 の script の file の条件を添える。任意の共有依存を共通の単位に分けられることの証明ではない（Scene が直接参照する共通の物は各単位に複製される） |
| D2 | 成立した候補（条件つき）: 足せるが、共通の単位から引く状態が分かれる |
| D3 | この fixture と順で成立しなかった候補: 共通の単位の後に重ならない単位を途中に足す形 |
| O-A | 成立した候補: 上書きを重ねた Play で単位を足しても上書きの版が残る。R は参考 |
| O-B と R | この fixture と順で、後から足した単位が上書きの版を隠した。R が戻るなら「単位を足すたびに上書きを積み直す」形が native で成立した候補（今の 13 章の「個数」の契約の外）、戻らない・積めないなら、その形は成立しなかった候補。どちらでも「上書きにある id を持つ単位を上書きの Play の途中に足さない」形は測っていない候補として残る |
| O-C | この fixture と順で、上書きの後に単位を足す形が読める版を返さなかった |
| 未判定 | 前段の非再現・証拠の不足として owner へ返す。native の否定の結果として扱わない |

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
| D-1 | §1 の目的・利用者の 2 欄の文言を認めるか | 未裁定（A3 の凍結の時に owner が判断する。推奨: 今の文言で認める。目的は「実装の前に S4-4b と Stage II の単位の形を決められるようにする」で、利用者の操作を足さない） |

**決定済みの項目（担当が決めた。理由つき）**

- 測るのは Editor の Play だけ。Player は要求時解決を配線しない。
- 単位の build は `BuildPipeline.BuildContentDirectory` を直接呼ぶ（S4-4a と同じ）。製品の build・publish の経路で作ると、宣言・索引・install の成否が Unity の登録の答えに混ざる。単位の作り方は本書の答えの後に決める物なので、製品の経路の都合を先に入れない。
- 単位を外す round は置かない（S4-4a が答えた）。
- 3 つの形（複製の単位、共通の単位と重ならない単位、上書きとの重ねと積み直し）を 1 つの run で測る。Stage II の単位の作り方の候補は「共通の物を各単位に複製する」と「共通の単位に分ける」の 2 つで、どちらを採るかは状態の共有（Q3・Q3d）と重ならない単位の可否（D）で決まり、上書きとの順と積み直し（O）は S4-4b の層の契約を決める。1 つでも欠けると S4-4b の A1 がまた測ることになる。
- 各 round を 3 つの process で行う（S4-0・S4-4a と同じ）。
- 費用（単位を足し続けた時の所要・handle・メモリ）は測らない。目的の 4 つの問いに要らず（目的レビュー）、閾値は実の project の規模で決まる（program §5.3 の「SampleGame の規模や構成を設計の基準にしない」）。S4-4b の A1 が要るかを決める。
- 判定 C の照合は offline 実行（§5）。高コスト証拠は無い（測定の run は同じ head で取り直せる）。
- 全 EditMode 回帰を判定必須に含める（spike が test の制約の無い asmdef と、回帰に入る判定の単体 test を足すため）。

### 2.12 未決事項

- D-1（§2.11）。

## 3. 責務マップ

新規の file は全て spike の code で、Phase D に消す（git 履歴に残し、実測の事実の「測り直し」から commit で指す）。既存の共有の file（`ScenarioDriver.Tests.ps1`）は消さず、本スライスが足した 1 項目と専用の test だけを取り除く。製品の file は 0 件。新しい型の namespace は `OneStarMaker.Tests.Editor.Spikes.UnitAppend`。

| file（`unity/Assets/OneStarMaker/` からの相対。tools は repo 相対） | 責務 | 変更理由 | 寿命・依存・テスト境界 | 予想行数 |
|---|---|---|---|---|
| `Tests/Spikes/OverlayProbes/`（asmdef と `ProbeBaseOnly`・`ProbeOverlayOnly`・`ProbeBoth`・`ProbeState` と `.meta`） | content に入れる probe の型 | build に入る component と ScriptableObject が test の制約の無い asmdef に要る（test の asmdef の型は build に入らない）。S4-4a と同じ path・GUID で戻し、`ProbeBoth` に `_state` を、`ProbeState` を足す | Phase D まで。参照 0。SampleGame の Scene から参照されない | 約 90 |
| `Tests/Editor/Spikes/UnitAppend/UnitFixture.cs` | fixture の作成・O の状態への書き換えと戻し・削除 | §2.1.1 | 第 1 process の中だけ。`LateFixture.cs`（304 行）を写す | 約 380 |
| `Tests/Editor/Spikes/UnitAppend/UnitBuilds.cs` | 単位の build、棚卸し、P0〜P6、run と log と後始末 | §2.1.1 の build の順 | `LateBuilds.cs`（493 行）を写す | 約 560 |
| `Tests/Editor/Spikes/UnitAppend/UnitRounds.cs` | 7 種の round（`[UnityTest][Explicit]`、1 process 1 round）と record | §2.2 | `LateRounds.cs`（714 行）を写す | 約 900 |
| `Tests/Editor/Spikes/UnitAppend/UnitVerdict.cs` | record から §2.5 の Q と答えを決める純粋な関数（補助） | §2.5 | Unity を使わない。書き直す | 約 1,100 |
| `Tests/Editor/Spikes/UnitAppend/UnitVerdictTests.cs` | AC8 | §2.5 の写像の固定 | 全 EditMode 回帰に入る | 約 800 |
| `tools/s44b0-unit-append.ps1` | driver（case の列 `Builds`、21 の round、`Verdict`） | §5 の検証経路 | `Scenario.psm1` だけを import。`tools/s44a-late-registration.ps1` を写す | 約 250 |
| `tools/Harness/tests/ScenarioDriver.Tests.ps1`（既存） | driver の構文の走査の列と `-DryRun` の順の test | AC11 | 1 項目と test 1 つを足す | +約 25 |

- 行数警報: `UnitVerdict.cs` と `UnitRounds.cs` は 500 行を超える。分けない理由: どちらも 1 つの判定の表・1 つの round の列の 1 責務で、spike の間だけある（S4-4a と同じ判断）。
- asmdef の参照を足さない。probe の asmdef を戻すのは設計判断だが、S4-4a・S2-1 で同じ形を owner が受け入れており、spike の間だけである。

## 4. 実装計画

- 順序:
  1. probe の asmdef と 4 型を戻す（`329a0b1c` の path と GUID。`ProbeBoth` に `_state`、`ProbeState` を足す）。
  2. `UnitFixture` と `UnitBuilds` を写して直し、第 1 process で P0〜P6 が record に出ることを確かめる。
  3. `UnitRounds` の 7 種の round を書く。
  4. `UnitVerdict` と `UnitVerdictTests` を書く（§5 の合成の場合は B に渡さない。B は自分で record を作る）。
  5. driver と `ScenarioDriver.Tests.ps1` の変更。`-DryRun` を通す。
  6. 測定の run を 1 回通し（harness の成立の確認。B の session の record は判定の入力にしない）、全 EditMode 回帰を通して §6 を書く。
- Phase B から Phase A へ差し戻す条件: 製品の code・設定・asmdef の参照の変更が要る時。P1（共通の物の id が単位の間で等しい）が成り立たない時（問いが立たない）。`ProbeState` の `_runtime` を読む方法が batch で成り立たない時（Q3 の読みを変える）。
- 対象外を維持する方法: 製品の型は `UnityContentDirectoryBackend` と `BuildContentRoot` だけを呼び、変えない。単位を途中で外す操作を round に書かない。

## 5. テストとレビュー計画

- 単体テスト: `UnitVerdictTests`（AC8）。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.Editor.Spikes.UnitAppend`（C が根拠付きで変更可）。
- 判定必須テスト（GO 候補 head）: driver の測定の run 1 回（`Builds` と 21 の round）、`UnitVerdictTests`、`ScenarioDriver.Tests.ps1`、全 EditMode 回帰（AC12）。
- 全 EditMode 回帰の適用除外: なし。
- 統合・Unity テスト: 上の測定の run。
- 操作・実行時・目視条件の検証経路: 動作確認と判定 C の実行担当が、検証用の worktree で `pwsh -NoProfile -File tools/s44b0-unit-append.ps1 -Checkout <worktree> -Head <GO 候補 head>` を実行する（`-DryRun` で先に case の列を確かめる）。観測は run の root の record（JSONL）と XML と基盤の `before.*`・`after.*`・台帳。合否は §2.5 で record から読む（目視は無い）。証拠は run の root を `evidence stage` で固定し、取得案内を判定 C と C' に渡す（B の session の record は判定の入力にしない）。
- 未知の操作経路の疎通結果: なし（S4-4a の driver と同じ (a) の操作だけを使い、実機で通している）。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし。
- 判定 C の照合 script の方式: 判定 C の offline 実行。判定 C の担当が §2.1.1・§2.4・§2.5 から record の読みを自分で書き、補助の判定 code（`UnitVerdict`）の答えを使わない。合成の場合（場合の ID、条件、期待する答え）は凍結の直前に A3 の統合担当が固定し、Phase A snapshot に入れて判定 C に渡す（B には渡さない）。凍結の前に照合の試行を 1 回行う（phase-a.md）。**未実施（本版は未凍結）。**
- 機械検査: `pwsh tools/docs-audit.ps1`、path の予算（contract-audit の検査 9）。
- A0/A1 主担当・モデル・ベンダー: Claude（Anthropic）の本 session。
- C' 用に予約した担当・モデル・ベンダー: Codex CLI（OpenAI）。Phase A に関与させない。使う前に最小のプローブで確かめ、使えなければ Phase A〜C に関与していない Anthropic の新しい session とし、`独立性制約あり` と記録する。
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
**外部計画レビュー 1 巡目（Draft PR の会話、commit `5bba23c6` に対して。判定は「修正後に凍結推奨」）。採否は主担当が決めた**

| ID | 指摘（要約） | 採否 | 理由と反映先 |
|---|---|---|---|
| X1-1（P1） | 積み直しの失敗・Error・落ちたが、積み直しの前の答え O を消す。Q5 = O-A でも要らない積み直しの失敗で O-C に落ちる。Q5 = O-C に当たる T 行が無い。Q5 が U2 の root の要求を見ない | 採用 | 答え O（`LateOverlay`）と答え R（`LateOverlayRestack` の後段）を別の判定にした。前段の非再現は R だけの未判定（U5）、後段の失敗は全て R の積めない（T11）、O-A の時の R は参考。Q5 に U2 の root の要求を入れ、O-C を T10 に置き、欠測を明示した。具体例を AC8 の (r1)〜(r7) に固定した（§2.4、§2.5） |
| X1-2（P1） | `PreU` と `LateU` の直接参照の経路が同じ操作になっていない（`PreU` に書き込みの後の 2 つ目の copy が無い） | 採用 | `PreU` を、U2 の登録を L0 の前に置く以外は `LateU` と同じ操作の列にし、AC3 で行の種類と順を照合する。Q3 は経路の名前で対応させ、対照でも分かれる経路と足したことで変わった経路を分けた。Q2 の「新しい 1 つ」は既載を含めて実体 2 つで、共有の保証として読まないと書いた（§2.2、§2.4、§2.5） |
| X1-3（P1） | P4 は script の file を除くだけで、U3 と U1d・K の script の file の衝突を確かめない。D1 は runtime key で引く単一所有の形の候補で、任意の共有依存を分けられる証明ではない。写しの表が §5.3 の既存の方針を超えて結論する | 採用 | P6（script の file の衝突の値の記録）を足し、答え D に添える。写しの表を「native で成立した候補・この fixture と順で成立しなかった候補・測っていない物」を渡す形に書き直し、§5.3 の方針はどの答えでも自動では変わらないと書いた（§2.4、§2.5） |
| X1-4（非阻害） | S4-4d の分離は妥当だが、複数の層・install と reload の競合と無関係とは言えない。S4-4b の A1 で再評価の条件を保つ | 採用 | §2.8 と program の S4-4d の行に再評価の条件を書いた。reload の round は足さない |
| X1-5 | D-1 の文言は妥当 | 記録 | D-1 は owner の凍結の判断で裁定する（§2.11） |

- 影響する A2 観点の再レビュー: 要らないと決めた。変えたのは判定の表と答えの写し方と対照の操作の列で、目的・利用者・問い・不変条件は変えていない。判定の読みは凍結の前の照合の試行（下）で、新しい合成の record を含めて確かめる。
- 照合の試行（phase-a.md）: 未実施。凍結の直前に行う。

## 6. Phase B 実装結果

（Phase B が書く）

### 動作確認

（動作確認の担当が書く）

## 7. Phase C

（Phase C が書く）

## 8. Phase C'

（Phase C' が書く）

## 9. Phase D

（Phase D が書く）
