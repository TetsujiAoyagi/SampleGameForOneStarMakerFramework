# 検証の層: 証明の場所を assembly の境界で決める（A0 planning packet、revision 1）

## 0. メタデータ

- type: `program`（複数スライスの計画。実装キューではない。各スライスは着手時に `slice` の HANDOFF を切る）
- status: `A`（A0 revision 1、草案。owner は 2026-12-11 に §3 の方向を会話で承認し、計画を Draft PR にする事を指示した。§10 の確認と外部の計画レビューは未実施）
- レビューの状態: 外部の計画レビューは Draft PR で受ける（採否は §13）。独立レビュー（A2）は各スライスで行う。§6 はスライスの単位の仮の計画で、設計の詳細（型と assembly の名前、変える test の一覧、受け入れ条件）は各スライスの A1 が決める
- branch: `claude/verification-layers-program`（計画だけの branch。PR の base は `develop`。各スライスは自分の branch を `develop` から切る）
- 調査の base: `a947317e`（`develop` の head、2026-12-11）。code の事実は全てこの base で読んだ。PR #268 の head `953e6dfe` は `unity/` の下が base と同じで、`tools/UnityFreeTests/` を足している。各スライスの着手時に head を取り直す
- implementation head commit: 該当なし（program）
- risk: スライスごとに決める。V1 は `high`（asmdef の追加、公開の型が属する assembly の移動、record の読み書きの置き換え）
- owner: root（依頼者）
- created: 2026-12-11
- expires: 2027-02-28、または §6 の各スライスの HANDOFF へ取り込まれた時点。期限時は owner が更新・廃止を判断する
- harvest to: `unity/Assets/README.md`（依存図と層）、`unity/Assets/Docs/Architecture/`（層の契約。章は V1 の A1 が決める）、`tools/Harness/README.md`（.NET の run の機械結果の読み方）、`.agents/skills/osm-workflow/references/flow.md`（V4 の規則）、`AGENTS.md`（V5 の既定）
- 関連: [PR #268](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/268)（Unity 側の test を .NET で流す道具。凍結は owner が 2026-12-11 に保留した。この program では V2 に当たる。§6.4）、[CONTENT_CACHE_STRATEGY.md](CONTENT_CACHE_STRATEGY.md)（§2 の実測の出どころである S4-3c-2〜S4-3c-5 の program）、[flow.md](../../.agents/skills/osm-workflow/references/flow.md)（今の工程。V4 まで変えない）
- 引継ぎ票:
  - 次の Phase・役割: owner が §10 を確認する。確認の後、V1 の A1 の担当が V1 の HANDOFF を `slice` として切る。
  - 次の作業: §6.2 を A0 の入力にして V1 の A1 初稿を書く。新しく A1 を始めるので、[Phase と HANDOFF](../../.agents/skills/osm-workflow/references/phases-and-handoff.md#phase-a-の内部フロー) の利用者の入力の表、目的レビュー、分割の検討、不変条件と成立条件を適用する。V1 は `high` なので、A0 だけを読んで代替の構成を出すレビューを A2 に足す。
  - 引き継ぐ commit: この文書を含む計画 PR の最終 commit（tree の外で渡す）。
  - 必要な権限: なし（文書だけ）。
  - 停止規則: V4 が owner に採用されるまで、合否の正本は今のまま全部 Unity である（§3.4）。この文書を根拠に、.NET の結果を判定 C の証拠にしない。
  - 引き渡さないもの: なし。

### 実測の方法

- file 数・行数・名前付きの参照は `grep` と `wc -l`（base `a947317e`）。「エンジンに触れる file」は、`UnityEngine`・`UnityEditor`・`Unity.` で始まる namespace・`Cysharp`・`UniTask` のどれかを名前で含む file の数である。compile はしていない。
- 費用の値は、PR #260（S4-3c-5）の本文の効果の測定と、判定 C の 3 回目・全回帰ゲートの生の記録（Unity の log と XML、`step.json`）から数えた。
- Mono と .NET 8 の `Path.GetFullPath` の差は、Unity 同梱の Mono（6000.6.9f1）と .NET 8 で同じ 10 行の program を実行して確かめた。
- Unity の test と Build は、この文書のためには実行していない。`pwsh tools/docs-audit.ps1` は通した。

## 1. 目的と利用者

- **目的:** OSM の規模と品質保証の要求が増えても、現実的な時間と費用で開発を続けられる検証の構造を作る（owner、2026-12-11）。道具（PR #268 の UnityFreeTests）の導入は目的ではない。「Unity を全ての合否の正本にする」も、確定した前提として扱わない（同）。
- **利用者:** (a) OSM を変更する担当（人と AI）。変更の証拠を取り、差し戻しのたびに取り直す。(b) owner。凍結とマージを、証拠が何を保証しているかを読んで判断する。
- **この program が答える上位の問い:** 「受け入れ条件ごとの証明の場所を、製品の構造から機械的に決められるか。その決め方で、誤った実装の検出・検証の独立性・A3 の凍結・証拠の追跡を保ったまま、Unity の固定費を払う変更を、エンジンと統合に触る物だけにできるか。」
- **保つ事（owner の指定）:** A3 の凍結、検証の独立性、受け入れ条件に対する誤った実装の検出、証拠の追跡。
- **避ける事（owner の指定）:** 製品 code の全面的な再設計、test のためだけの抽象化、Unity の模倣環境の肥大化。

## 2. 現況（base `a947317e`）

### 2.1 費用はどこに在るか（S4-3c-5、PR #260）

| 区分 | Unity の run | 時間 |
|---|---|---|
| 実装と差し戻しの修正 | 16 | 約 155 分 |
| 判定 C の 3 回（patch 120 本と限定 run 3） | 123 | 約 181 分 |
| 全回帰ゲート 3 回 | 3 | 約 147 分 |
| 計 | 142 | 約 483 分 |

- **patch の run は、時間の 97% が test の実行以外である。** 判定 C の 3 回目の patch 39 本は合計 3,611 秒で、内訳は起動と compile 1,376 秒（38%）、既定 180 秒の timeout の待ち 7 件 1,260 秒（35%）、終了 439 秒（12%）、見張りの確認の間隔など 428 秒（12%）、test の実行 約 108 秒（3%）。
- **同じ 39 本を PR #268 の道具で流すと 457 秒だった**（うち 210 秒は 30 秒の timeout 7 件）。
- **全回帰（4,043 件、test 時間 2,742 秒）の 48% は配信・cache、34% は Editor の Build である。** `OneStarMaker.Tests.BuildContent.Distribution` が 844 件 1,313 秒、`OneStarMaker.Tests.Editor.Build` が 707 件 934 秒、残りの 2,492 件が 495 秒。
- 誤った実装の patch を表で凍結したスライスは直近の 4 本（S4-3c-2〜S4-3c-5、計 142 本）で、全部が配信・cache の領域である。

### 2.2 境界は tools の側に手書きされ、製品の側にはほとんど無い

- `tools/` に、Unity 側の source を csproj に並べて .NET 8 で compile する project が 5 本在る（`ContentResolutionOfflineTests`・`InputSystemOfflineTests`・`SoundSystemOfflineTests`・`ScriptCommandOfflineTests`・`DebugCommandOfflineTests`。2026-10〜11 に追加。file の指定は 24・15・9・17・2 行）。PR #268 が 2 本足す（配信・cache は directory の glob、ScriptSystem）。
- 製品の側でエンジンを参照しない事を assembly が保証しているのは `OneStarMaker.Build.Selection` だけである（`noEngineReferences: true`、参照 0、23 file）。`unity/Assets/README.md` の依存図は、これを「pure leaf」と呼んでいる。
- `OneStarMaker.Runtime` は 1 つの assembly で、UniTask・Addressables・ResourceManager・LitMotion・InputSystem・Cinemachine を参照する。その中に、エンジンに触れない領域が混ざっている（§2.3）。
- 境界が tools の file の一覧である間は、「この test は .NET の結果を信じてよいか」を、スライスごとに人が判断して監査する事になる。PR #268 の計画が位置づけ（早期の feedback だけか、正式な証拠か）で止まったのは、ここが理由である。

### 2.3 重い所ほど、エンジンから遠い

| 領域 | file | 行 | エンジンに触れる file |
|---|---|---|---|
| Runtime `BuildContent/Distribution`（配信・cache） | 34 | 9,541 | 8 |
| Runtime `BuildContent` 直下 | 15 | 3,686 | 7 |
| Runtime `ContentResolution` | 34 | 3,225 | 7（主に UniTask） |
| Runtime `ScriptSystem` | 14 | 951 | 0 |
| Runtime `SoundSystem` | 10 | 1,129 | 1 |
| Runtime `InputSystem` | 15 | 941 | 2 |
| Editor `Build/Selection` | 23 | 2,083 | 0（assembly が保証） |
| Editor `Build/Materialization` | 10 | 1,022 | 2 |
| Editor `Build/Content` | 19 | 3,934 | 10 |
| Editor `Build/Variants` | 15 | 2,293 | 15 |

配信・cache が外へ出す依存は次だけである。

- `using` は `System.*` と、`UnityEngine`（7 file）、`OneStarMaker.Runtime.BuildContent`（1 file）。Foundation・UniTask・logger は使っていない。
- Unity の API は、`JsonUtility` の 13 箇所（6 file。DTO は `[Serializable]` の 30 型で、`[SerializeField]` は 0）と、`UnityEngine.Debug.Log` の 1 箇所（`ContentStagingMove.cs`。既に delegate の既定値として渡している）。
- 条件 compile が 2 箇所在る（`ContentSha256.cs` の `#if UNITY_EDITOR_WIN`。Windows の Editor だけが hash に OS の native 実装を使い、他は managed を使う）。
- test は 40 file・約 520 件で、エンジンへの依存は `JsonUtility` だけである（18 file・48 箇所。record を作る・読むために使う）。`LogAssert`・`UnityEditor`・`[UnityTest]` は 0。
- PR #268 は、この 34 file と、それが使う 3 file（`ContentRevisionGate.cs`・`RevisionProcessLease.cs`・`ContentDirectoryException.cs`）と 2 型（`ContentDirectoryIndex.cs` の末尾。file の残りが `Unity.Loading` を使うので、PR #268 は写しで代用している）を、.NET 8 で compile できている。製品の側が要る代役は `JsonUtility` と `Debug` だけである（Windows の外では `ContentLocalNtfs` も代役に替える）。

### 2.4 今の正本の Unity は、製品が動く環境と同じではない

- test が流れるのは Editor で、runtime は Mono である。Player は IL2CPP である（`README.md` の手順 5）。
- 製品は、この差に既に当たっている。`ContentLocalNtfs.cs` は「Windows IL2CPP は DriveInfo.DriveFormat の icall を持たない」ので kernel32 を直接呼ぶ。`ContentSha256.cs` は Editor と Player で違う実装を選ぶ（§2.3）。
- PR #268 のスパイクは、patch 39 本のうち 38 本で Unity と .NET の赤緑が合い、1 本（P08）で外れた（Unity は赤、.NET は緑）。原因は `Path.GetFullPath` で、.NET 8 は 8.3 の短い名前を長い名前へ展開し、Unity 同梱の Mono は展開しない。製品は cache の根をこの関数で正規化している（`ContentCacheStore.cs`）。これは .NET の結果が信用できないという事ではなく、製品が runtime ごとに違う振る舞いに寄りかかっているという事である。
- 配信・cache が使う file と同期の API は約 40 種である（`Path.Combine`・`Directory.Exists`・`File.Exists`・`Path.GetFullPath`・`new FileStream`・`FileShare.None`・`File.Replace`・`File.Move`・`Directory.Move`・`FileOptions.DeleteOnClose`・`Interlocked`・`Volatile` など）。列挙できる量である。
- Player の上での確認は、T3 の scenario としてスライスごとに在る（`tools/s4*.ps1` のうち、Player を名前で含む物が 10 本）。Player の上で test を流す入口は無い。

### 2.5 patch 39 本の依存の分類（赤緑の一致を根拠にしない読み）

S4-3c-5 の patch 39 本を、変える行から名指しの test の assert までの経路で読んだ結果である（担当 1 本の報告。主担当が code で確かめたのは P08・P09・P30 の 3 行）。

| 分類 | 赤を決める物 | 本数 |
|---|---|---|
| 純粋なロジック | 製品の判断だけ | 32 |
| OS の file 共有の振る舞い | 両方の環境で同じ kernel | 5 |
| Mono と .NET で違いうる振る舞い | runtime の library | 2（P08 は実測の外れ、P09 は GC に依る潜在） |
| Unity の API の振る舞い | 代役の忠実さ | 0 |

この分類は P08 を知った後に作った。未使用の patch で外れを予測できるかは測っていない（§12）。

## 3. あるべき姿

### 3.1 層

**「どこで証明するか」を契約の属性にして、assembly の境界で機械的に決める。** Game → Framework の向きを asmdef が保証しているのと同じ仕組みで、「この code はエンジンを知らない」を asmdef が保証する。

| 層 | 中身 | assembly の条件 | 証明の場所 |
|---|---|---|---|
| Core | エンジンにも OS にも触れない判断 | `noEngineReferences: true`。file・process・network の API を使わない | .NET |
| Platform | file・lock・並行 | `noEngineReferences: true`。使ってよい OS と runtime の API を一覧で持つ | .NET でロジック。前提の適合検査を対象の環境ごとに流す |
| Engine | Unity 固有の振る舞い | `UnityEngine` か `UnityEditor` を参照する | Unity |
| 統合 | 層を組み合わせた製品の動き | — | Unity（Editor と Player） |

### 3.2 原則

1. **層を決めるのは assembly で、人は宣言しない。** Core と Platform の assembly がエンジンを参照したら、compile が通らない。A3 は受け入れ条件の層を、その code が在る assembly から引いて書く。
2. **切るのは「エンジン」と「それ以外」だけである。ロジックと I/O は切らない。** lock・rename・共有違反は、OS の振る舞いが契約そのものなので、抽象の層（`IFileSystem` の類）で隠さない。配信・cache は丸ごと Platform に入る。
3. **対象の環境での証明は、前提の適合検査で行う。** 全部の test を環境ごとに流すのではなく、Platform の assembly が寄りかかる振る舞い（共有違反の code、`File.Replace`、`GetFullPath` の展開、大小文字の扱い）だけを、環境ごとに確かめる。ロジックは .NET で 1 回確かめる。
4. **代役は増やさず、減らす。** エンジンを参照しない assembly には、模倣する物が無い。PR #268 の代役（`JsonUtility`・`Debug` など 5 型）と製品の写しは、行き先までの残りの距離の目盛りである。
5. **同じ source は、どの環境でも同じ code になる。** Core と Platform には `UNITY_*` の条件 compile を置かない。環境で実装を変える所は、実行時に選ぶか、Engine の側から渡す。
6. **patch は、変える code の層に従う。** patch ごとの依存の宣言と、その監査は要らなくなる。

### 3.3 行き着いた時の、主張と環境

| 主張 | Core・Platform の条件 | Engine の条件 |
|---|---|---|
| 適合（受け入れ条件の test が通る） | .NET | Unity |
| 識別力（誤った実装の patch で赤になる） | .NET | Unity |
| Platform の前提 | 適合検査を .NET・Editor・Player で | — |
| 統合（製品としての動き） | T3（今のまま） | T3（今のまま） |
| 無回帰 | .NET の全件と、Unity の全回帰。Unity の側を Engine・統合・適合検査に絞る条件は V4 が決める | Unity の全回帰 |

費用の形は、「どの変更も Unity の固定費を払う」から「Engine と統合に触る変更だけが払う」へ変わる。

### 3.4 移行の間の規則

V4 が owner に採用されるまで、合否の正本は今のまま全部 Unity である。V1〜V3 は今の [flow.md](../../.agents/skills/osm-workflow/references/flow.md) の規則で判定する。.NET の run は T0（offline の .NET テスト）で、証拠には数えない。保証の形を変えるのは V4 の 1 か所だけにする。

## 4. 現況から理想までの距離

| 項目 | 今 | 理想までに要る事 | 持つスライス |
|---|---|---|---|
| 配信・cache の assembly | `OneStarMaker.Runtime` の中 | `JsonUtility` 13 箇所（test は 48 箇所）の置き換え、`Debug.Log` 1 箇所、条件 compile 2 箇所、公開 99 型・internal 67 型の移動、参照する側の asmdef の更新 | V1 |
| 配信・cache を名前で使う file | Runtime 11、Editor 10、Tests 67、SampleGame 44 | namespace を変えなければ、source の変更は要らない見込み（未確認）。asmdef の参照と `InternalsVisibleTo` の付け替えは要る | V1 |
| .NET の run | PR #268 に在る（代役 5 型、製品の写し 1 つ） | 代役なしの compile、機械結果、Unity の結果との test ごとの照合 | V2 |
| Platform の前提 | どこにも書いていない | API の一覧、前提ごとの検査、3 つの環境で流す入口 | V3 |
| 工程の規則 | 合否は全部 Unity | 層ごとの環境、A3 の書き方、全回帰ゲートの対象 | V4 |
| 他の領域の境界 | tools の csproj 5 本 | 領域ごとに assembly にする。UniTask を使う所の扱い | V5 |
| Unity の run の固定費 | 起動 約 35 秒、timeout 180 秒 | timeout と見張りの見直し | R1 |

## 5. 設計案の比較

| 案 | 評価 |
|---|---|
| .NET を早期の feedback に限る（PR #268 の計画の位置づけ A） | 実装中の待ちは減るが、正式な Unity の run は 1 回も減らない。境界は tools の一覧のまま残る |
| patch ごとに依存を宣言して、.NET の赤だけを採る | 今の構造のまま始められる。ただし宣言を人が書き、監査が読む。領域が増えるたびに同じ判断が要る |
| ロジックと I/O を分けて、ロジックだけを .NET で確かめる | 採らない。lock や rename は OS の振る舞いが契約で、抽象化すると証拠が弱くなる。test のためだけの層になる |
| Unity 同梱の Mono を Editor の外で動かす | 採らない。同梱の `mono.exe` は 32-bit で、Editor が埋め込む runtime と一致しない。差の疑いを数秒で確かめる道具としては使える |
| Editor を開いたまま patch を流す、全部の変異を 1 回の compile に入れる | process ごとの分離を失う。他の案の後でも patch の段が最大の時だけ考える |
| **層を assembly で決める（この program）** | 境界を製品の契約にするので、判断が 1 回で済み、compile が守る。製品の変更は、エンジンから既に遠い領域の移設に限る |

Unity の run の固定費を削る事（R1）は、どの案とも両立する。

## 6. スライスと範囲

### 6.1 列

| 順 | スライス | 答える問い | risk | 開始の条件 |
|---|---|---|---|---|
| 1 | **V1 最初の境界: 配信・cache を Platform の assembly にする** | 配信・cache を、エンジンを参照できない assembly へ移しても、製品の振る舞いと record の bytes が変わらないか | high | owner が §10 を確認した |
| 2 | **V2 .NET の run を、照合できる証拠の形にする**（PR #268 の計画の書き直し） | 同じ source から compile した .NET の run が、Unity の run と test ごとに同じ結果を返し、その記録を機械で照合して保存できるか | normal（PR #268 の計画の値。A1 が決め直す） | V1 がマージされた |
| 3 | **V3 Platform の前提の一覧と適合検査** | Platform の assembly が寄りかかる OS と runtime の振る舞いを列挙し、.NET・Editor・Player で同じ検査を流して、差を製品の側で解消できるか | A1 が決める（製品を直す差が出れば high） | V2 がマージされた |
| 4 | **V4 工程が層を読む** | Core と Platform の受け入れ条件と patch を .NET で判定する規則へ変えても、誤った実装の検出と証拠の追跡が保たれるか | high（保証の形を変える） | V2 の照合の記録と V3 の適合検査が在る |
| 5 | **V5 次の境界と、新しい code の既定** | 次の領域を同じ形で移せるか。新しい code の置き場所の既定を常時契約にできるか | 領域ごと | V1 の形が成り立った（境界）、V4 が採用された（既定） |
| — | **R1 Unity の run の固定費** | patch の run と限定 run の、test 以外の時間を、証拠の規則を変えずに減らせるか | normal | いつでも（他の行と独立） |

V1 を先に置く理由: V1 だけは今の規則（全部 Unity）で判定できて、他の行の前提になる。V2 を先にすると、V1 で要らなくなる代役とその適合の仕組みを作って捨てる事になる。

### 6.2 V1 の範囲（A1 への入力。凍結した条件ではない）

- **移す物:** `BuildContent/Distribution` の 34 file と、それが使う 3 file と 2 型（§2.3。2 型は自分の file に分けてから移す）。namespace は変えない。assembly の名前と folder は A1 が決める。新しい assembly は Framework の中の何も参照しない leaf にする（配信・cache は今も Foundation を使っていない）。
- **不変条件の素材（起きてはいけない事）:**
  - 同じ入力から書く record の file が、移す前と byte 単位で違う。
  - 移す前の code が書いた record を読めない。壊れた record の扱い（欠けた field、知らない field、型の違い、空の file）が変わる。
  - 既存の test を弱める（配信・cache の test 約 520 件は、`JsonUtility` を置き換える以外の変更なしで通る）。
  - 公開の型の名前・namespace・member が変わる。internal を public に上げる。
  - Framework の中に循環ができる。Game → Framework の向きが崩れる。
- **成立条件の素材（起きなければならない事）:**
  - 新しい assembly が `noEngineReferences: true` で、Editor と Player（IL2CPP）の両方で compile が通る。
  - その assembly の source に、`UnityEngine`・`UnityEditor` の参照と `UNITY_*` の条件 compile が無い事を、`contract-audit` が検査する。
  - hash の native 実装の選び方（今は `#if UNITY_EDITOR_WIN`）が、同じ source で同じ code になる形に替わる。
- **誤った実装が GO になる例（A1 は、これを落とす受け入れ条件から書く）:**
  1. 新しい codec が `JsonUtility` と違う bytes を書くが、test は自分で書いて自分で読むので通る。→ 移す前の head の Unity で `JsonUtility` に書かせた bytes を fixture に固定して突き合わせる。
  2. assembly はエンジンを参照しないが、判断の一部が Engine の側の薄い包みへ逃げる。→ 移す file と、Engine の側に残す物の一覧を A3 で凍結する。
  3. `noEngineReferences` は付いているが、条件 compile で Unity の時だけ違う code を通る。→ 上の `contract-audit` の検査。
  4. Editor の test は通るが、Player（IL2CPP）で codec が stripping か AOT の制約で壊れる。→ Player を使う既存の T3 の scenario（取得と修理）を判定必須に入れる。
  5. 参照する側を通すために internal を public に上げて、公開面が広がる。→ 公開の型と member の一覧の差分が 0 である事を検査する。
- **判定の環境:** 全部 Unity（§3.4）。
- **A1 が決める事（未知）:** `JsonUtility` の代わり（OSM が持つ codec か、エンジンを参照しない library か。PR #268 の代役 `JsonUtility` とその適合 test は材料になる）。internal 67 型を使う assembly と、`InternalsVisibleTo` の付け替え。test の置き場所（今は全部が `OneStarMaker.Tests`）。assembly が 1 つ増える事の compile と domain reload の時間。
- **対象外:** `BuildContent` 直下の他の file（UniTask と Addressables を使う）、ContentResolution、.NET の run の整備（V2）、適合検査（V3）、工程の規則（V4）。P08 が見つけた `GetFullPath` への寄りかかりは V3 が持つ。

### 6.3 V2〜V5 と R1 の範囲（各 A1 への入力）

- **V2:** V1 の assembly とその test を、代役なしで .NET で compile する。PR #268 の runner の契約（機械結果、0 件を成功にしない、timeout、出力先）を引き継ぐ。製品の写しと、要らなくなった代役を消す。Unity の限定 run と全回帰ゲートの XML を、.NET の結果と test の名前で突き合わせて、差を記録する照合を足す。差は 0 か、V3 の項目に結ばれているかのどちらかにする。判定は Unity と .NET の両方で行う。
- **V3:** Platform の assembly が使ってよい API の一覧を作り、一覧に無い API の使用を機械で落とす。前提ごとの検査を書き、.NET・Editor・Player で流す。差が出た前提は、製品が寄りかからない形に直すか、その前提に依る test を「Unity が正本」と印を付けて残す。P08 が最初の項目である（差が在ると分かっている）。Player の上で検査を流す入口は無いので、A1 で [検証経路の成立](../../.agents/skills/osm-workflow/references/phases-and-handoff.md#検証経路の成立) を小さく確かめる。検査を流すのは、一覧・Unity の版・scripting backend が変わった時で、スライスごとではない。
- **V4:** `flow.md` のテストの段・検証・全回帰ゲート、`phase-a.md` の A3 の書き方、HANDOFF のテンプレート、Harness の README を変える。入力は、V2 の照合の記録（マージしたスライスの本数分）、V3 の適合検査、PR #268 のスパイクの記録である。過去 3 スライスの未使用の patch 90 本を .NET で流して保存済みの Unity の結果と突き合わせる再生は、A1 が要ると判断した時の材料にできる。保証の形が変わるので、A3 の凍結で owner が決める（§10）。
- **V5:** 境界は領域ごとに 1 スライスにして、その領域を次に触る前に行う。候補は Editor の `Build/Materialization`、`ContentResolution`、tools の 5 本が file を並べている領域である。移した領域の csproj の file の一覧は、directory の指定に替えて消す。UniTask は `UnityEngine` を参照するので、Core と Platform からは使えない見込みである（未確認）。`ContentResolution` はここが設計の論点になる。新しい code の既定（エンジンに触る理由を言えなければ Core か Platform に置く）は、V4 の後に `AGENTS.md` とアーキテクチャゲートへ足す。
- **R1:** patch の run の timeout（既定 180 秒）と、見張りの確認の間隔を見直す。§2.1 の 39 本では、timeout の待ちが 1,260 秒、見張りが 428 秒だった。Engine の層に残る run に効く。

### 6.4 PR #268 の扱い

- PR #268 の凍結は保留のままにする。V1 がマージされた後に、V2 として revision 2 を書く。
- 引き継ぐ物: runner の契約とその test、CI、スパイクの記録、代役 `JsonUtility` とその適合 test（V1 の材料）。
- 置き換える物: 位置づけ（owner 判断 2 の A「早期の feedback だけ」）は、V2 で「照合できる証拠の形にする」、V4 で「Core と Platform の正本にする」に分ける。合否の条件のうち「見逃し 0」は、V2 の照合と V3 の項目へ移す。
- PR #268 の branch を使うか、新しい branch へ道具だけを移すかは、V2 の A1 が決める。

## 7. リスク

| リスク | 手当て |
|---|---|
| 移設で製品の振る舞いが変わる（特に record の読み書き） | V1 の不変条件（byte の一致、壊れた record の扱い）と、Unity の全回帰・Player の T3 |
| .NET と Unity の差を見落とす（P08 の型） | V4 まで正本は Unity。V2 の照合が差を毎回記録し、V3 が差を項目にする |
| エンジンを参照しない縛りが設計を歪める（UniTask を使えない等） | 層に入れるのは、既にエンジンから遠い領域だけにする。遠くない領域を Core へ寄せる事を目的にしない |
| assembly が増えて、compile と domain reload が遅くなる | V1 の A1 で測る |
| Unity の runtime が替わる（CoreCLR。§11） | Platform の前提の一覧が、その差の一覧になる。V3 の検査を新しい版で流す |
| 並行のスライスと asmdef が衝突する | V1 の Phase B を、asmdef を変える他のスライスの Phase B と同時に走らせない |
| tools の csproj と製品の境界の二重の維持が続く | V2 と V5 で、移した領域から file の一覧を消す |

## 8. 成立の判断

- **測る値:** 各スライスのマージの時に、`flow.md` の「効果の測定」の値（Unity の実行回数と時間、検証の回数、全回帰の回数、session の数）を PR に書く。基準は §2.1 の S4-3c-5 である。
- **見込み（未測定）:** S4-3c-5 と同じ形のスライス（変更が全部 Platform）を V4 の後に行うと、Unity の起動は全回帰ゲートと適合検査の回数だけになる。S4-3c-5 に当てはめると 142 run が 3〜4 run に、約 483 分が約 150 分になる。.NET の側は、patch 120 本で 20〜30 分である。全回帰ゲートを絞れば、さらに test 時間の 48%（配信・cache の分）が Unity から外れる。
- **効かない所:** Engine に触るスライスでは、この program で Unity の時間は減らない。そこに効くのは R1 だけである。
- **program が閉じる時:** V4 が採用され、Platform の領域を変えるスライスが新しい規則で 1 本マージされ、その PR の効果の測定が §2.1 と比べられる。V5 の境界は、閉じた後も領域ごとに続けてよい。

## 9. 責務

| 事 | 決める所 |
|---|---|
| ある code がどの層か | その code が在る assembly（人は宣言しない） |
| 新しい assembly を作る・層を移す | そのスライスの A3（asmdef の追加は設計判断） |
| Platform が使ってよい API | V3 が作る一覧。足す時は、前提の検査を一緒に足す |
| 受け入れ条件の証明の場所 | A3 が、層から引いて書く。判定 C は凍結どおりに流す |
| .NET と Unity の結果の差 | V2 の照合が記録する。差を前提の項目にするか、製品を直すかは、差を見つけたスライスの担当が決める |
| 保証の形を変える（Unity を全ての合否の正本にする前提を外す） | owner（V4 の A3） |

## 10. owner に返す判断

担当が決めた事は §3〜§9 に理由と一緒に書いた。owner に求めるのは次である。

- **D-1 この program の採用。** 方向は 2026-12-11 に承認済みである。この文書のマージを採用とする。
- **D-2 順序。** V1 を、進行中の他の program（Play の入口など）とどの順で始めるか。担当の推奨: V1 は配信・cache の移設だけで、他の program と file がほぼ重ならないので、次に始める。asmdef を変える他のスライスとは Phase B を重ねない。
- **D-3 PR #268。** owner 判断 2（位置づけ A）を、§6.4 のとおり V2 と V4 に分けて置き換える。担当の推奨: 置き換える。PR #268 は V1 のマージまで保留する。
- **D-4 期限。** 担当の推奨: 2027-02-28。

今は決めない事: Core と Platform の合否を .NET で判定する事（V4 の A3 で、記録を見て決める）。

## 11. 類似事例（2026-12-11 調査。比較の材料で、採用の決定ではない）

調査の担当 1 本が Web で確かめた。主担当は URL を開いていない。

- **Unity の runtime の予定。** 6000.6 の Editor は Mono である。公式の更新（2026-03、2026-10）では、6.7 LTS が Mono で作る最後の版で、CoreCLR の Editor は Unity 7.0 の alpha として出ている。CoreCLR 版の library が素の .NET と同じ振る舞いかは未確認である。[scripting backend](https://docs.unity.com/en-us/engine/6000.7/manual/programming-environment/scripting-backends/intro)、[2026-03](https://discussions.unity.com/t/coreclr-scripting-and-ecs-status-update-march-2026/1711852)、[2026-10](https://discussions.unity.com/t/coreclr-scripting-and-net-update-october-2026/1738338)
- **Unity 向けの library の構成。** VContainer と UniTask は、`dotnet test` と Unity の両方を CI で流す。R3 は `dotnet test` だけである。どちらを正とするかを明文で決めている例は見つからなかった。この repo は R3・MessagePack・ZLogger・`Microsoft.Extensions.Logging` を、エンジンを参照しない DLL として既に使っている（asmdef の `precompiledReferences`）。[R3](https://github.com/Cysharp/R3/blob/main/.github/workflows/build-debug.yaml)、[UniTask](https://github.com/Cysharp/UniTask/blob/master/.github/workflows/build-debug.yaml)、[VContainer](https://github.com/hadashiA/VContainer/blob/master/.github/workflows/test.yaml)
- **対象と違う環境の証拠を認める規格。** DO-178C の 6.4.1 は、host の上の test にも credit を与えうるとし、対象との適合は対象の環境で確かめる事を求める（二次情報が引用する条文）。§3.2 の 3 と同じ分け方である。[AdaCore の解説](https://learn.adacore.com/booklets/adacore-technologies-for-airborne-software/chapters/analysis.html)
- **mutation testing の費用の技法。** mutant schemata は、全部の変異を 1 回の compile に入れて実行時に 1 つずつ有効にする。§5 で採らなかった案の出どころである。[Stryker.NET](https://stryker-mutator.io/docs/stryker-net/technical-reference/mutant-schemata/)
- **Unity Test Framework。** 既定の timeout は 180 秒で、`[Timeout]` で変えられる（R1 の材料）。[command line](https://docs.unity.com/en-us/engine/6000.6/manual/programming-environment/test-framework-introduction/reference-command-line)

## 12. 未確認

- `noEngineReferences: true` の assembly を Runtime に置いて、precompiled の DLL を参照し、IL2CPP の Player で build できるか。今の実例（`Build.Selection`）は Editor だけで、参照も 0 である。
- namespace を変えずに assembly を分けた時に、参照する側の source の変更が本当に 0 か。§2.3 と §4 の数は名前の grep で、compile していない。
- `JsonUtility` の癖のうち、製品が寄りかかっている物の全件。
- §2.5 の分類が、未使用の patch で外れを予測できるか。
- §8 の見込み。1 スライスの値からの計算である。
- 次の program が、エンジンに触れない受け入れ条件をどれだけ持つか。
- §11 の一次情報。

## 13. 外部の計画レビューの採否

未実施（revision 1）。Draft PR で受けたら、ここに巡ごとの採否を書く。
