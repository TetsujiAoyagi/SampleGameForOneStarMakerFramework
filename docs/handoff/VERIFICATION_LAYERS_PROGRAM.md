# 検証の層: 証明の場所を assembly の境界で決める（A0 planning packet、revision 4）

## 0. メタデータ

- type: `program`（複数スライスの計画。実装キューではない。各スライスは着手時に `slice` の HANDOFF を切る）
- status: `A`（A0 revision 4。A0 は閉じた。外部の計画レビュー 3 巡を反映した（PR #269 のコメント。対象は `1821050e`・`aa8112c9`・`4dde7880`）。3 巡目の判定は「program として採用可、新規の P1 なし」である。owner は 2026-12-11 に §3 の方向を承認し、2026-12-12 にこの PR のマージを指示した（§10 の D-1 の採用）。D-2〜D-5 は担当の推奨を既定として置いていて、owner が個別に裁定した物ではない。採用は、V1 の着手と V4 の保証の変更の承認ではない。**実装キューではない**）
- レビューの状態: 外部の計画レビュー 3 巡目までを反映した（採否は §13）。独立レビュー（A2）は各スライスで行う。§6 はスライスの単位の仮の計画で、設計の詳細（型と assembly の名前、変える test の一覧、受け入れ条件）は各スライスの A1 が決める
- branch: `claude/verification-layers-program`（計画だけの branch。PR の base は `develop`。各スライスは自分の branch を `develop` から切る）
- 調査の base: `a947317e`（`develop` の head、2026-12-11）。code の事実は全てこの base で読んだ。PR #268 の head `953e6dfe` は `unity/` の下が base と同じで、`tools/UnityFreeTests/` を足している。各スライスの着手時に head を取り直す
- implementation head commit: 該当なし（program）
- risk: スライスごとに決める。V1 は `high`（asmdef の追加、公開の型が属する assembly の移動、record の読み書きの置き換え）
- owner: root（依頼者）
- created: 2026-12-11
- expires: 2027-02-28、または §6 の各スライスの HANDOFF へ取り込まれた時点。期限時は owner が更新・廃止を判断する
- harvest to: `unity/Assets/README.md`（依存図と層）、`unity/Assets/Docs/Architecture/`（層の契約。章は V1 の A1 が決める）、`tools/Harness/README.md`（.NET の run の機械結果の読み方）、`.agents/skills/osm-workflow/references/flow.md`（V4 の規則）、`AGENTS.md`（V5 の既定）
- 関連: [PR #268](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/268)（Unity 側の test を .NET で流す道具。凍結は owner が 2026-12-11 に保留した。この program では V2 に当たる。§6.4）、[CONTENT_CACHE_STRATEGY.md](CONTENT_CACHE_STRATEGY.md)（§2 の実測の出どころである S4-3c-2〜S4-3c-5 の program）、[ASSET_BUILDSYSTEM_INDEPENDENCE.md](ASSET_BUILDSYSTEM_INDEPENDENCE.md)（所有境界の正本。V1 は、あちらの asmdef 分割スライスと同じ境界を変える。§6.5）、[flow.md](../../.agents/skills/osm-workflow/references/flow.md)（今の工程。V4 まで変えない）
- 引継ぎ票:
  - 次の Phase・役割: owner が §10 を確認する。始められるのは R1 で、着手の時期は owner が決める。V0 は、所有境界の asmdef 分割に着手する時期が見えた時に行う。V1 は owner の着手の指示まで始めない。
  - 次の作業: V0 はスパイクの規則（問いと、失敗を答えに写す判定の規則を run の前に固定する）で行う。V1 を始める時は、§6.2 を A0 の入力にして V1 の A1 初稿を書く。新しく A1 を始めるので、[Phase と HANDOFF](../../.agents/skills/osm-workflow/references/phases-and-handoff.md#phase-a-の内部フロー) の利用者の入力の表、目的レビュー、分割の検討、不変条件と成立条件を適用する。V1 は `high` なので、A0 だけを読んで代替の構成を出すレビューを A2 に足す。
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

**R1 の追加調査（2026-12-25、[PR #349](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/349)）。** 保存されていた 379 run（約 41.5 時間）は、読込 12%、開始待ち 9%、test 本体 62%、終了 17%。見張りが終了を拾うまでの待ちはこの集計の外にある。既定の 15 秒間隔なら平均 7.5 秒の待ちを見込む（終了時点が間隔内で一様とした推定）。一方、開始待ちが 60 秒を超えた run は 42 本あり、12 月 22 日の描画あり全回帰では test 本体 3,045 秒のうち配信・cache の HTTP 系 67 件が 797 秒を占めた。時間の集中は分かったが、原因と短縮幅は未確認。

### 2.2 境界は tools の側に手書きされ、製品の側にはほとんど無い

- `tools/` に、Unity 側の source を csproj に並べて .NET 8 で compile する project が 6 本在る（`ContentResolutionOfflineTests`・`InputSystemOfflineTests`・`SoundSystemOfflineTests`・`ScriptCommandOfflineTests`・`DebugCommandOfflineTests`。2026-10〜11 に追加。file の指定は 24・15・9・17・2 行。もう 1 本は `ContentDeliveryProbe` で、配信の 2 file を並べる）。PR #268 が 2 本足す（配信・cache は directory の glob、ScriptSystem）。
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
- test は 40 file で、エンジンへの依存は `JsonUtility` だけである（18 file・48 箇所。record を作る・読むために使う）。source の属性は `[Test]` 298・`[TestCase]` 222 で、`[Values]` と `TestCaseSource` の展開を足した全回帰の XML では 844 件である（§2.1）。`LogAssert`・`UnityEditor`・`[UnityTest]` は 0。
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
| Core | エンジンにも OS にも触れない判断 | `noEngineReferences: true`。file・process・network の API を使わない | .NET。runtime の library の前提（文字列の hash、culture、sort など）は適合検査に入れる |
| Platform | file・lock・並行 | `noEngineReferences: true`。使ってよい OS と runtime の API を一覧で持つ | .NET でロジック。前提の適合検査を対象の環境ごとに流す |
| Engine | Unity 固有の振る舞い | `UnityEngine` か `UnityEditor` を参照する | Unity |
| 統合 | 層を組み合わせた製品の動き | — | Unity（Editor と Player） |

### 3.2 原則

1. **層を決めるのは assembly で、人は宣言しない。ただし assembly が決めるのは、証明の場所の下限である。** Core と Platform の assembly がエンジンを参照したら、compile が通らない。A3 は受け入れ条件の層を、その code が在る assembly から引いて書き、§3.5 の規則で上げる。`noEngineReferences` が縛るのは Unity への直接の参照だけで、runtime の library・OS・AOT・GC・外部の DLL の振る舞いと、呼び出し側との統合の契約までは保証しない。
2. **切るのは「エンジン」と「それ以外」だけである。ロジックと I/O は切らない。** lock・rename・共有違反は、OS の振る舞いが契約そのものなので、抽象の層（`IFileSystem` の類）で隠さない。配信・cache は丸ごと Platform に入る。
3. **対象の環境での証明は、前提の適合検査で行う。** 全部の test を環境ごとに流すのではなく、Platform の assembly が寄りかかる振る舞い（共有違反の code、`File.Replace`、`GetFullPath` の展開、大小文字の扱い）だけを、環境ごとに確かめる。ロジックは .NET で 1 回確かめる。
4. **代役は増やさず、減らす。** エンジンを参照しない assembly には、模倣する物が無い。PR #268 の代役（`JsonUtility`・`Debug` など 5 型）と製品の写しは、行き先までの残りの距離の目盛りである。
5. **同じ source は、どの環境でも同じ code になる。** Core と Platform には `UNITY_*` の条件 compile を置かない。環境で実装を変える所は、実行時に選ぶか、Engine の側から渡す。
6. **patch の環境は、変える code の層と、名指しの test が在る assembly の層の、高い方である。** Platform の code を変えた結果、Engine の側の所有や終了の契約だけが破れる誤りは、Engine の test でしか赤にならない。patch ごとの依存を人が書く事は要らなくなるが、A3 の受け入れ条件と証明の対応の監査は残す。

### 3.3 行き着いた時の、主張と環境

| 主張 | Core・Platform の条件 | Engine の条件 |
|---|---|---|
| 適合（受け入れ条件の test が通る） | .NET | Unity |
| 識別力（誤った実装の patch で赤になる） | .NET | Unity |
| Platform の前提 | 適合検査を .NET・Editor・Player で | — |
| 統合（製品としての動き） | T3（今のまま） | T3（今のまま） |
| 無回帰 | .NET の全件。Unity の回帰は既定では流さず、計画が理由と範囲を書いた時だけ流す（[全回帰ゲート](../../.agents/skills/osm-workflow/references/flow.md#全回帰ゲート)） | Unity の回帰（既定と、流す時の決め方は左と同じ） |

費用の形は、「どの変更も Unity の固定費を払う」から「Engine と統合に触る変更だけが払う」へ変わる。

### 3.4 移行の間の規則

V4 が owner に採用されるまで、合否の正本は今のまま全部 Unity である。V1〜V3 は今の [flow.md](../../.agents/skills/osm-workflow/references/flow.md) の規則で判定する。.NET の run は T0（offline の .NET テスト）で、証拠には数えない。保証の形を変えるのは V4 の 1 か所だけにする。

### 3.5 上げる規則（分からない時は Unity）

.NET の結果を正本にできるのは、次の全部が成り立つ時だけである。1 つでも欠ければ、その受け入れ条件と patch は Unity（統合の主張なら Player）で判定する。

- 変える code と名指しの test が、どちらも Core か Platform の assembly に在る。
- 製品と test の依存の閉包（参照先の共通契約、共有の helper、compile 済みの DLL、入力・設定・生成物）と実行の条件に、Engine を通る物が無い。今の [flow.md](../../.agents/skills/osm-workflow/references/flow.md) の「取り直しの範囲」と同じく、asmdef の参照だけでは決めない。確かめ方は V2〜V4 の A1 が決める。依存を追跡する仕組みを作る事は、この program の前提にしない。
- 受け入れ条件の主張が、製品としての動き（統合）ではない。
- その assembly が使う API が一覧の中に在り、外部の DLL と条件 compile の差が無い。
- 名指しの test が、V2 の照合で Unity の結果と対応している（欠落・重複・skip・timeout・基盤の失敗が無い）。
- 関係する前提の適合検査が、今の Unity の版・scripting backend・OS・依存の版で取れている。版が変われば失効する。

## 4. 現況から理想までの距離

| 項目 | 今 | 理想までに要る事 | 持つスライス |
|---|---|---|---|
| 配信・cache の assembly | `OneStarMaker.Runtime` の中 | `JsonUtility` 13 箇所（test は 48 箇所）の置き換え、`Debug.Log` 1 箇所、条件 compile 2 箇所、公開 99 型・internal 67 型の移動、参照する側の asmdef の更新 | V1 |
| 配信・cache を名前で使う file | Runtime 11、Editor 10、Tests 67、SampleGame 44 | namespace を変えなければ、source の変更は要らない見込み（未確認）。asmdef の参照と `InternalsVisibleTo` の付け替えは要る | V1 |
| .NET の run | PR #268 に在る（代役 5 型、製品の写し 1 つ） | 代役なしの compile、機械結果、Unity の結果との test ごとの照合 | V2 |
| Platform の前提 | どこにも書いていない | API の一覧、前提ごとの検査、3 つの環境で流す入口 | V3 |
| 工程の規則 | 合否は全部 Unity | 層ごとの環境、A3 の書き方、全回帰ゲートの対象 | V4 |
| 他の領域の境界 | tools の csproj 6 本 | 領域ごとに assembly にする。UniTask を使う所の扱い | V5 |
| Unity の run に掛かる時間 | 起動等 約 35 秒の固定費に加え、§2.1 の偏りがある | 見張りから着手し、実測に沿って個別に見直す（§6.3） | R1 |

## 5. 設計案の比較

| 案 | 評価 |
|---|---|
| .NET を早期の feedback に限る（PR #268 の計画の位置づけ A） | 実装中の待ちは減るが、正式な Unity の run は 1 回も減らない。境界は tools の一覧のまま残る |
| patch ごとに依存を宣言して、.NET の赤だけを採る | 今の構造のまま始められる。ただし宣言を人が書き、監査が読む。領域が増えるたびに同じ判断が要る |
| ロジックと I/O を分けて、ロジックだけを .NET で確かめる | 採らない。lock や rename は OS の振る舞いが契約で、抽象化すると証拠が弱くなる。test のためだけの層になる |
| Unity 同梱の Mono を Editor の外で動かす | 採らない。同梱の `mono.exe` は 32-bit で、Editor が埋め込む runtime と一致しない。差の疑いを数秒で確かめる道具としては使える |
| Editor を開いたまま patch を流す、全部の変異を 1 回の compile に入れる | process ごとの分離を失う。他の案の後でも patch の段が最大の時だけ考える |
| **層を assembly で決める（この program）** | 境界を製品の契約にするので、判断が 1 回で済み、compile が守る。製品の変更は、エンジンから既に遠い領域の移設に限る |

Unity の run に掛かる時間を減らす事（R1）は、どの案とも両立する。

## 6. スライスと範囲

### 6.1 列

| 順 | スライス | 答える問い | risk | 開始の条件 |
|---|---|---|---|---|
| 1 | **R1 Unity の run に掛かる時間** | 証拠の規則を保って、見張りの待ちと実測で時間の集中した区間を減らせるか | normal | いつでも（他の行と独立。Engine のスライスにも効く） |
| 2 | **V0 最初の境界の成立確認**（捨てるスパイク） | エンジンを参照できない assembly を Runtime に置いて record の読み書きを置き換えた物が、IL2CPP の Player で動き、今の record と互換か | スパイク | 所有境界の asmdef 分割に着手する時期が見えた時（製品の branch へ入れない。先に行うと、Unity の版と候補が変わって答えが古くなる） |
| 3 | **V1 最初の境界: 配信・cache を Platform の assembly にする** | 配信・cache を、エンジンを参照できない assembly へ移しても、製品の振る舞いと record の bytes が変わらないか | high | V0 の答えと §8 の比較が出て、owner が着手を指示した。所有境界の program の asmdef 分割との関係は §6.5 |
| 4 | **V2 .NET の run を、照合できる証拠の形にする**（PR #268 の計画の書き直し） | 同じ source から compile した .NET の run が、Unity の run と test ごとに同じ結果を返し、その記録を機械で照合して保存できるか | normal（PR #268 の計画の値。A1 が決め直す） | V1 がマージされた |
| 5 | **V3 Platform の前提の一覧と適合検査** | Platform の assembly が寄りかかる OS と runtime の振る舞いを列挙し、.NET・Editor・Player で同じ検査を流して、差を製品の側で解消できるか | A1 が決める（製品を直す差が出れば high） | V2 がマージされた |
| 6 | **V4 工程が層を読む** | Core と Platform の受け入れ条件と patch を .NET で判定する規則へ変えても、誤った実装の検出と証拠の追跡が保たれるか | high（保証の形を変える） | V2 の照合の記録と V3 の適合検査が在り、§6.3 の gate の材料が凍結されている |
| 7 | **V5 次の境界と、新しい code の既定** | 次の領域を同じ形で移せるか。新しい code の置き場所の既定を常時契約にできるか | 領域ごと | V1 の形が成り立った（境界）、V4 が採用された（既定） |

R1 を先頭に置く理由: 層に関係なく全部のスライスに効く。V0 は V1 の最大の危険（IL2CPP、record の互換）を、製品を変える前に小さく落とす。V0 は V1 の直前の段で、単独で先に行う物ではない。V1〜V4 は、V4 まで正式な Unity の run を減らさないので、始める時期は今後の Platform の仕事量（§6.6）を見て owner が決める。V2 の時点で、実装中の確認（T1 の一部）は .NET で速く回せるが、証拠には数えない。V2 を V1 より先にしないのは、V1 で要らなくなる代役とその適合の仕組みを作って捨てる事になるからである。

### 6.2 V0 と V1 の範囲（A1 への入力。凍結した条件ではない）

**V0（成立確認）が先に答える事。** 製品の branch へ入れない捨てる試作で、次を確かめる。判定の規則は run の前に固定する。

| 確かめる事 | 成り立たない時の答え |
|---|---|
| (a) `noEngineReferences: true` の assembly を Runtime に置き、候補の codec と依存の DLL を入れて、IL2CPP の実 Player が build でき、record の読み書きが動く（stripping と AOT） | 候補を替える。どの候補でも成り立たないか、assembly の形そのものが成り立たなければ、V1 をこの形で始めない。代わりの形（compile 済みの DLL にする等）と一緒に owner に返す |
| (b) 今の実装が書いた record を独立の fixture にして、候補の codec が同じ bytes を書き、同じ値を読む。欠けた field・知らない field・型の違い・空の file の扱いが同じ | その候補を落とす。残る候補が無ければ、byte の一致を守れない record を列挙して owner に返す |
| (c) 型が属する assembly が変わる事に依る利用（asmdef の参照、`InternalsVisibleTo`、assembly 名つきの型の名前、serialize された参照、tools の csproj）の実数 | 数と直し方を V1 の A1 の入力にする。数だけでは V1 を止めない |
| (d) `ContentSha256.cs` の条件 compile（Windows の Editor だけ native の hash を選ぶ）を、実行時に選ぶか Engine の側から渡す形に替えた候補が、Windows の Editor・Player・.NET で、今の実装の選択・digest・失敗と取消の契約を保つ（全部は移植しない。選ぶ所だけを試す） | 既定は例外なし（§3.2 の 5 と V1 の成立条件は変えない）。V1 を保留するか、その file を境界の外に置いて境界を見直すか、owner が条件を裁定して A3 で凍結する。例外を A1 へ渡すだけでは V1 を GO にしない。例外を置く時、.NET で判定できない範囲は直接の参照ではなく依存の閉包で決め、監査と V2・V4 に引き継ぐ |

(c) は base で一部を名前の grep で確かめた。`link.xml` に OSM の型の指定は無い。配信・cache の型を assembly 名つきで引く code と、compile 済みの DLL を名前で読む tool は見つかっていない。

**V1 の範囲。**

- **移す物:** `BuildContent/Distribution` の 34 file と、それが使う 3 file と 2 型（§2.3。2 型は自分の file に分けてから移す）。namespace は変えない。assembly の数・名前・folder は、所有境界の program の asmdef 分割と一緒に A1 が決める（§6.5）。配信・cache は Foundation を使っていないが、共通契約（`Runtime/AssetBuildContracts` の `ContentDirectoryException` と失敗の code）を使う。共通契約は AssetManagement も使うので、配信・cache の assembly だけの持ち物にできない。
- **不変条件の素材（起きてはいけない事）:**
  - 同じ入力から書く record の file が、移す前と byte 単位で違う。record を書く所は 5 箇所である（`ContentDeliveryFiles.cs` の共通の書き手、`ContentInstaller.cs` の receipt と marker の byte 数の計算、`ContentOriginHead.cs` の 2 箇所）。A1 は、bytes が digest・容量・互換に意味を持つ record を列挙する。条件を緩める必要が出たら、担当が決めずに owner に返す。
  - 移す前の code が書いた record を読めない。壊れた record の扱い（欠けた field、知らない field、型の違い、空の file）が変わる。
  - 既存の test を弱める。移す前の head の全回帰の XML に在る配信・cache の 844 件（完全名の一覧で固定する）が、移した後も全部在って `Passed` である。test の source の変更は `JsonUtility` の置き換えだけにする。
  - 公開の型の名前・namespace・member が変わる。internal を public に上げる。assembly の名前に依る利用（V0 の (c)）が壊れる。名前と member の一致だけを、公開面が変わっていない根拠にしない。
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
- **A1 が決める事（未知）:** `JsonUtility` の代わり。自作を既定にしない。候補は、エンジンを参照しない既存の library と、PR #268 の代役の実装で、V0 の結果で選ぶ。internal 67 型を使う assembly と、`InternalsVisibleTo` の付け替え。test の置き場所（今は全部が `OneStarMaker.Tests`）。assembly が 1 つ増える事の compile と domain reload の時間。
- **対象外:** `BuildContent` 直下の他の file（UniTask と Addressables を使う）、ContentResolution、.NET の run の整備（V2）、適合検査（V3）、工程の規則（V4）。P08 が見つけた `GetFullPath` への寄りかかりは V3 が持つ。

### 6.3 V2〜V5 と R1 の範囲（各 A1 への入力）

- **V2:** V1 の assembly とその test を、代役なしで .NET で compile する。PR #268 の runner の契約（機械結果、0 件を成功にしない、timeout、出力先）を引き継ぐ。製品の写しと、要らなくなった代役を消す。Unity の限定 run と全回帰ゲートの XML を、.NET の結果と test の名前で突き合わせて、差を記録する照合を足す。差は 0 か、V3 の項目に結ばれているかのどちらかにする。製品の合否の正本は Unity である。.NET の run は、このスライスでは照合の機能そのものを確かめる対象で、製品の合否の証拠ではない。照合は test の名前だけでなく、parameterized の case の一意の ID、欠落と重複、skip・timeout・基盤の失敗、baseline・patch・復元の区別、対象の source・build・設定を見る。
- **V3:** Platform の assembly が使ってよい API の一覧を作り、一覧に無い API の使用を機械で落とす。前提ごとの検査を書き、.NET・Editor・Player で流す。差が出た前提は、製品が寄りかからない形に直すか、その前提に依る test を「Unity が正本」と印を付けて残す。P08 が最初の項目である（差が在ると分かっている）。Player の上で検査を流す入口は無いので、A1 で [検証経路の成立](../../.agents/skills/osm-workflow/references/phases-and-handoff.md#検証経路の成立) を小さく確かめる。検査を流すのは、一覧・Unity の版・scripting backend が変わった時で、スライスごとではない。検査は API の単体だけでなく、製品が使う組合せ（共有・rename・lock・取消）を含め、適用範囲（OS・file system・backend・architecture・SDK・runtime・依存の版）と、取り直す条件を書く。Core の runtime の library の前提も、ここに入れる。
- **V4:** `flow.md` のテストの段・検証・全回帰ゲート、`phase-a.md` の A3 の書き方、HANDOFF のテンプレート、Harness の README を変える。入力は、V2 の照合の記録（マージしたスライスの本数分）、V3 の適合検査、PR #268 のスパイクの記録である。採否の gate として、独立に凍結した代表と反例（過去 3 スライスの未使用の patch 90 本、P08 の型、統合へ逃げる変異）で、§3.5 の規則を通した .NET の判定が Unity の判定と食い違わない事を示す。食い違いが 1 件でも在れば、規則を直すまで採用しない。全部を Unity へ上げれば食い違いは 0 になるので、材料は (a) .NET に残る物、(b) Unity か Player へ上がる物、(c) 未知・失効・欠落で証拠にできない物を含め、期待する振り分け・判定の結果・件数を別々に検査する。未使用の patch 90 本は配信・cache に偏るので、Core と Platform の全部をまとめて承認しない。適用するのは、適合検査が成り立った assembly と受け入れ条件の範囲だけで、新しい境界は同じ条件を満たしてから足す。.NET に残る件数が少ない、または上がる分の費用が大きい時は、保証としての GO と運用としての採用を分けて owner に返す。採用は、全部を .NET へ移す義務ではない。保証の形が変わるので、A3 の凍結で owner が決める（§10）。
- **V5:** 境界は領域ごとに 1 スライスにして、その領域を次に触る前に行う。候補は Editor の `Build/Materialization`、`ContentResolution`、tools の 5 本が file を並べている領域である。移した領域の csproj の file の一覧は、directory の指定に替えて消す。UniTask は `UnityEngine` を参照するので、Core と Platform からは使えない見込みである（未確認）。`ContentResolution` はここが設計の論点になる。新しい code の既定（エンジンに触る理由を言えなければ Core か Platform に置く）は、V4 の後に `AGENTS.md` とアーキテクチャゲートへ足す。
- **R1（PR #349、§2.1 の追加調査を反映）。** 順は **K5 → K2 → K4 → K3 → K6**。今回凍結したのは K5 だけ。K1 は引き続き V0〜V4 で扱う。
  1. K5 は見張りが launcher の終了後も次の確認まで待つ時間を省く。原因と直す箇所が分かっているため先に行う。採否と検証結果は §8 にある。
  2. K2 は配信・cache HTTP 系の loopback テスト支援を変更した（[PR #360](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/360)）。限定比較、検出力、全回帰の計測は §8。
  3. K4 は特定の filter の開始待ちを次の実 run で調べる。K3 は検証用 checkout が次に必要な時に `Library` の再利用を比較する。
  4. K6 は hang する誤実装の patch がある時に、そのスライスの A1 で扱う。timeout（既定 180 秒）を一律に短くせず、timeout 自体が条件の test や基盤の失敗を偽の赤にしない。

  通常の全回帰は [全回帰ゲートの時間分析](../../tools/Harness/README.md#全回帰ゲートの時間分析) に従い、原本と計時 JSON を同じ Evidence に残す。計時は slot 待ち、起動からテスト開始、テスト群、終了のどこを調べるかの入力にする。正常終了の同条件記録が不足する時は、各施策の Phase A で前後の取得条件を決める。

  [PR #364](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/364) の初回の正式計測は Unity 6000.6.9f1、描画あり、6,170 件で、watcher 2,780.305 秒、XML root 2,378.310 秒、slot 待ち 0.266 秒だった。終了分類は `known-stall`。この回の原本と個別計時は調査対象の選定に使い、正常終了の全体比較には同条件で採った別の記録を使う。

### 6.4 PR #268 の扱い

- PR #268 の凍結は保留のままにする。V1 がマージされた後に、V2 として revision 2 を書く。
- 引き継ぐ物: runner の契約とその test、CI、スパイクの記録、代役 `JsonUtility` とその適合 test（V1 の材料）。
- 置き換える物: 位置づけ（owner 判断 2 の A「早期の feedback だけ」）は、V2 で「照合できる証拠の形にする」、V4 で「Core と Platform の正本にする」に分ける。合否の条件のうち「見逃し 0」は、V2 の照合と V3 の項目へ移す。
- PR #268 の branch を使うか、新しい branch へ道具だけを移すかは、V2 の A1 が決める。

### 6.5 既存の program との関係

- **所有境界の正本は [ASSET_BUILDSYSTEM_INDEPENDENCE.md](ASSET_BUILDSYSTEM_INDEPENDENCE.md) である。** 配信・cache は「BuildSystem 本体」に属する。assembly の構成（AssetManagement・BuildSystem 本体・共通契約・連携・OSM 固有をどの assembly に入れるか）と、連携部分が越える internal の扱いは、あちらの asmdef 分割スライス（未作成）が決める。V1 は同じ境界を変える。既定の提案は 1 つのスライスにする事だが、V0 と A1 が費用・依存・不変条件を比べて、所有境界を先に完成させ、エンジンを参照しない形にする事だけを後に残す道を選んでよい。codec の置き換えが成り立たない事を理由に、単独利用の設計を止めない。その道でこの program が asmdef 分割に求めるのは、配信・cache と共通契約を入れる assembly に、エンジンに触れる code を混ぜない事だけである（後で `noEngineReferences` を付ける時に、型を動かし直さずに済む）。
- **順序は owner が決めている。** あちらの D4 は「共通契約の切り出し（済み）→ 単独の入口（X6・X7）→ 起動構成の分離 → asmdef 分割 → 別 project での実証」で、X6 以降は 2026-11-27 に延期されている。既定は D4 の順のままで、owner が裁定し直すまで V1 を前へ出さない（§10）。
- **あちらの閉包の検査は、UnityEngine を参照に入れている。** 配信・cache がエンジンを参照せずに compile できるかは、あちらの検査からは分からない。V0 の (a) が答える。
- **S5 の草案（PR #266）の S5-d** は、Editor の側の asmdef と `InternalsVisibleTo` を変える。配信・cache には触れない。Editor の `Build/Content` を触る可能性が在るので、V5 で Editor の Build を移す時は S5-d の後にする。

### 6.6 今後のスライスの層（2026-12-11、文書からの見積もり）

完了していないスライスを、既存の program と草案の記述だけで分けた（調査の担当 1 本。code は読んでいない）。

| 主な層 | 本数 | 例 |
|---|---|---|
| Core・Platform | 3 | 単位の並列の取得（S4-4b-10。cache の lock）、pin を書く道具（S5-e）、出力先の固定を解く（X7） |
| Engine・統合 | 14 | Play の入口（S5-b〜d）、native の load、domain reload の crash、Player の入口、参照フライト |
| 文書からは決められない | 9 | S5-a、S-9 の政策と観測、互換の方針 |

今見えている列では、V1〜V4 が Unity の時間を減らすスライスは少ない。配信・cache の連続した作業（S4-3c-2〜5）は終わっている。Windows 以外の Player（S4-5）は、配信・cache が寄りかかる OS の前提を対象の環境で確かめ直す事になる。その確認は、今の規則（Unity が正本）のまま、S4-5 の A1・A3・T3 が対象の環境ごとに凍結して実証できる。V3 は S4-5 の前提にしない（S4-5 の開始の条件は上位の program のとおり、S4-2 の後で owner が時期を決める）。S4-5 が作った検査は、後で V3 が引き取れる。対象の OS に対応する事と、.NET を証拠にするための適合の仕組みは別の仕事である。

## 7. リスク

| リスク | 手当て |
|---|---|
| 移設で製品の振る舞いが変わる（特に record の読み書き） | V1 の不変条件（byte の一致、壊れた record の扱い）と、Unity の全回帰・Player の T3 |
| .NET と Unity の差を見落とす（P08 の型） | V4 まで正本は Unity。V2 の照合が差を毎回記録し、V3 が差を項目にする |
| エンジンを参照しない縛りが設計を歪める（UniTask を使えない等） | 層に入れるのは、既にエンジンから遠い領域だけにする。遠くない領域を Core へ寄せる事を目的にしない |
| assembly が増えて、compile と domain reload が遅くなる | V1 の A1 で測る |
| Unity の runtime が替わる（CoreCLR。§11） | Platform の前提の一覧が、その差の一覧になる。V3 の検査を新しい版で流す |
| 同じ境界を 2 回変える | asmdef 分割が、配信・cache と共通契約の assembly にエンジンに触れる code を混ぜない（§6.5）。1 つのスライスにするかは A1 が比べて決める。Phase B を、asmdef を変える他のスライスと重ねない |
| tools の csproj と製品の境界の二重の維持が続く | V2 と V5 で、移した領域から file の一覧を消す |

## 8. 成立の判断

- **測る値:** 各スライスのマージの時に、`flow.md` の「効果の測定」の値（Unity の実行回数と時間、検証の回数、全回帰の回数、session の数）を PR に書く。基準は §2.1 の S4-3c-5 である。
- **K5 の結果（PR #349、revision 3）。** 既存 launcher の handle を待つ 3 か所は、launcher が終了すると次の周期を待たずに復帰する。ループ先頭で終了を確認し、Unity の停止判定より前に抜ける。offline の赤・緑は末尾の待機を直接検出し、他の 2 か所は固定差分で確認した。既存 15 件を含む全 16 件が通過し、描画あり限定 run 1 本は自然終了して 1 件 Passed。全回帰ゲートの適用除外は K5 限定。
- **K5 の時間の読み方。** 判定 C の 1 本で Unity 終了から見張りの集計まで 0.271 秒（`watch-summary.endedAt - step.process.endedAt`）。runner の後処理と launcher・集計を含む。専用の前後測定は行わず、従来の平均 7.5 秒は終了時点が確認間隔内で一様とした推定として扱う。待機中に PowerShell pipeline を手動で中断した時は応答が最大 `-PollSeconds` 遅れうる。実 console の Ctrl+C は未測定。
- **K2 の結果（PR #360、revision 3）。** Loopback HTTP のテスト支援で listener の受理を ThreadPool に移し、site の解除と、同期ファイル読み・callback・書き込みの開始を同じ site のロックで直列化した。基準 `055dd383` と実装 `943676e6` を、同じ Windows host、Unity 6000.6.9f1、描画あり、fresh checkout の限定 run で比較した。両側で 118 leaf の完全名が一致し、全件 Passed、自然終了、再取得 0。計時対象 59 leaf は **668.747531 秒短縮**し、300 秒の条件を満たした。

| 計時対象 | 件数 | 基準の秒 | 候補の秒 | 短縮秒 | 全回帰での同じ leaf の秒 |
|---|---:|---:|---:|---:|---:|
| `ContentAcquisitionTests` | 15 | 319.737275 | 10.336734 | 309.400541 | 10.341435 |
| `ContentHttpArtifactSourceTests` | 17 | 59.249025 | 2.917999 | 56.331026 | 2.930586 |
| `HttpContentOriginTests` | 27 | 365.505402 | 62.489438 | 303.015964 | 62.364248 |
| 合計 | 59 | 744.491702 | 75.744171 | 668.747531 | 75.636269 |

- **K2 の計測内訳。** 限定 run の基準 → 候補は、slot 待ち 0.181 → 0.173 秒、Unity 起動から XML 開始まで 331.938233 → 322.134169 秒、XML root 778.8287993 → 109.9864217 秒、XML 終了から Unity 終了まで 6.077625 → 5.923505 秒、Unity 終了から見張り完了まで 0.318783 → 0.290130 秒。Unity process は 1,117.011 → 438.052 秒、runner は 1,118.232 → 439.229 秒。候補の origin 27 件の 62.489438 秒には、着手見込みから除いた通信障害 6 件の 17.851892 秒を含む。配信・cache 側で残時間を扱う時の入力とする。製品経路だけの時間は未計測。
- **K2 の検出力。** P1 は候補・基準とも緑で、追加の offline C が client 起点と server 起点の切断を区別し、誤分類の対照を検出した。P2 は無通信期限の理由を変えると名指し leaf が赤になった。offline A/B で解除後の継続、同期区間、非 HTTP fixture の破棄を確認した。独立監査の指摘で offline A の完了同期を修正して再取得し、監査は第2巡で通過した。
- **K2 の全回帰。** `96c0fa78` の描画あり・空フィルターの EditMode は 6,048 件、5,984 Passed、64 Skipped、Failed と Inconclusive は各 0。3 クラスの全 118 leaf が通過し、合計 109.417034 秒（74 件 44.122200 秒、17 件 2.930586 秒、27 件 62.364248 秒）。XML root は 2,222.1878327 秒、Unity process は 2,429.569 秒、runner は 2,432.064 秒。XML 完成後の既知終了 stall を Harness の規則どおり停止し、step と runner の終了を確認した。全回帰全体の前後差は未計測。
- **K2 の入口測定。** 旧版の .NET 計測は配信 830 件で leaf 合計 171.723 秒、HTTP 52 件で 15.838 秒。現行 Assets をバージョン値の代役付きで計測すると配信 871 件で 170.005 秒、HTTP 59 件で 15.956 秒。いずれも Windows、net8.0 target を .NET 10 で実行し、後始末の失敗が 1 件あった。過去の別の全回帰で報告された配信 886 件・HTTP 67 件の原 XML は未照合。
- **見込みの内訳（未測定。S4-3c-5 の 1 本に当てはめた値で、一般化しない）:**

| 区分 | 今（実測） | R1 の後 | V4 の後 |
|---|---|---|---|
| 実装と差し戻し（16 run・約 155 分） | Unity | Unity（起動の固定費は残る） | .NET（未測定）。§3.5 で上がる分は Unity に残る |
| 判定 C の patch と限定 run（123 run・約 181 分） | Unity | K5 は見張り経由で 1 本あたり平均 7.5 秒の待ちが対象。従来の約 4 割減は K6 も含む推定 | .NET で 20〜30 分（patch 120 本。PR #268 の 39 本 457 秒から）。§3.5 で Unity へ上がる分は別に掛かる |
| 全回帰ゲート（3 run・約 147 分。このスライスの実測。2026-12-29 から既定では流さない。流すと決めたスライスで比べる時は 1 回・約 45 分を基準にする） | Unity | K5 で test 本体は変わらない。K2 の限定比較と全回帰 1 本の測定は上記 | 流す範囲は、各スライスの計画が理由と一緒に決める |
| 適合検査 | 無い | 無い | 版が変わった時に Editor と Player で流す（未測定） |

- **回収の見立て:** S4-3c-5 は Platform だけを変える重い 1 本である。§6.6 の列では、同じ形のスライスは少ない。V1〜V4 の費用（V0、asmdef 分割に足す record の読み書きの置き換え、PR #268 の残り、適合検査と Player の入口、工程の文書と gate）を、今見えている列だけで回収できるとは言えない。R1 は層に関係なく効く。
- **V1 に着手する前に比べる事:** R1 の後の実測、直近の複数のスライスの受け入れ条件と patch の負荷、所有境界のために元々払う費用（asmdef 分割）と、この program が足す分（codec、runner、適合検査、gate）の費用、その後の維持の費用。「Platform が主のスライスが 3 本」だけで決めない。精密な見積もりは今は作らない。
- **段ごとの答え:** V0 は §6.2 の表。V2 は照合の機能を確かめる段で、.NET の結果を製品の合否の証拠にしない（証拠にできるのは V4 の後）。照合の差が 0 か V3 の項目に結ばれるまで、V4 の入力にもしない。V3 は、差が出た前提を製品が寄りかからない形に直せなければ、その前提に依る test を Unity が正本のまま残す。V4 は §6.3 の gate。
- **効かない所:** Engine に触るスライスでは、この program で Unity の時間は減らない。そこに効くのは R1 だけである。
- **program が閉じる時:** V4 が採用され、Platform の領域を変えるスライスが新しい規則で 1 本マージされ、その PR の効果の測定が §2.1 と比べられる。期限までに Platform を変えるスライスが無ければ、実証の無いまま保留するか閉じるかを owner が決める。V5 の境界は、閉じた後も領域ごとに続けてよい。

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

担当が決めた事は §3〜§9 に理由と一緒に書いた。owner に求めるのは次である。revision 1 の推奨は、外部の計画レビューを受けて変えた（§13）。

- **D-1 この program の採用。** 方向は 2026-12-11 に承認済みである。この文書のマージを採用とする。採用は V1 の着手の指示ではない。owner は 2026-12-12 にこの PR のマージを指示した。
- **D-2 順序。** 担当の推奨: R1 の限定した調査と改善を先に行う。製品の側は進行中の program（Play の入口など）を優先する。V0 は、所有境界の asmdef 分割に着手する時期が見えた時に行う。V1〜V4 は、V0 の答えと §8 の比較（R1 の後の実測、直近のスライスの負荷、足す分の費用と維持の費用）を見て、owner が別に指示する。revision 1 の「V1 を次に始める」は取り下げる（file が重ならない事は、始める理由にならない）。
- **D-3 V1 と、所有境界の program の順序（D4）。** V1 は asmdef 分割と同じ境界を変える（§6.5）。担当の推奨: D4 の順を既定にして、owner が裁定し直すまで前へ出さない。1 つのスライスにするか、所有境界を先に完成させてエンジンを参照しない形だけを後にするかは、V0 と A1 が比べて決める。
- **既存の program の順序は変えない。** V3 を S4-5 の前提にしない（§6.6）。
- **D-4 PR #268。** 担当の推奨: 位置づけ A を、§6.4 のとおり V2 と V4 に分けて置き換える。V1 がマージされるまで保留する。保留が長くなる時に、今の試作を早期の feedback に限って使う（証拠にしない、代役を増やさない、V1 で消す）かは owner が決める。
- **D-5 期限。** 担当の推奨: 2027-02-28 を見直しの期限にする。全部の実装の締切ではない。期限を理由に、着手や保証の変更を進めない。

今は決めない事: Core と Platform の合否を .NET で判定する事（V4 の A3 で、gate の結果を見て決める。この文書の採用は、保証の形を変える事の承認ではない）。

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
- §6.6 の層の見積もり。文書の記述だけで分けていて、code は読んでいない。
- 共通契約を別の assembly へ移した時の互換（所有境界の program が、検討し直すと書いている）。

## 13. 外部の計画レビューの採否

### 1 巡目（PR #269 のコメント、対象 `1821050e`、2026-12-12 に反映）

| 指摘 | 採否 | 反映 |
|---|---|---|
| P1-1 assembly は証明の場所の候補を決めるが、決め切れない | 採用 | §3.2 の 1 と 6 を直し、§3.5（上げる規則）を足した。Core の runtime の前提を §3.1 と V3 に入れた。V2 の照合の項目、V3 の組合せ・適用範囲・失効、V4 の gate を §6.3 に書いた |
| P1-2 V1 の最大の危険を先に安く落とす | 採用 | V0 を足した（§6.1、§6.2）。byte の一致の対象、test の同じ集合（844 件の完全名）、assembly の名前に依る利用、codec の自作を既定にしない事を §6.2 に書いた |
| P1-3 着手の順序と回収 | 採用 | 今後のスライスの層を数えた（§6.6）。§8 を区分ごとの内訳と段ごとの答えに直した。順序の推奨を変えた（§10 の D-2） |
| P2-1 既存の program との順序 | 採用 | 所有境界の program と S5-d を読み、§6.5 を足した。V1 の「何も参照しない leaf」は誤りだったので直した（共通契約を使う） |
| P2-2 R1 を先に評価 | 採用 | R1 を列の先頭にし、timeout を一律に短くしない事と前後の実測を §6.3 に書いた。変異をまとめて流す案は、§5 のとおり今は採らない |
| owner への提言（D-1〜D-4） | owner の判断 | 担当の推奨を §10 に書き直した |

### 2 巡目（PR #269 のコメント、対象 `aa8112c9`、2026-12-12 に反映）

| 指摘 | 採否 | 反映 |
|---|---|---|
| P1-1 S4-5 が V1〜V3 の着手を強いる | 採用 | V3 を S4-5 の前提から外した（§6.1、§6.6、§10）。revision 2 が既存の program の順序を変えていた |
| P1-2 証明の場所の選び方と、V4 の gate が空で成り立つ事 | 採用 | §3.5 に依存の閉包と実行の条件を足した（仕組みは作らない）。V4 の gate に、振り分けの 3 種類・適用の範囲・保証と運用の分離を書いた（§6.3） |
| P2-1 V0 と V1 の移行の費用 | 採用 | V0 に (d)（hash の実装の選び方）を足した。1 つのスライスを既定の提案に留め、所有境界を先に完成させる道を残した（§6.5） |
| P2-2 採用の経済の条件と用語 | 採用 | 着手の前に比べる事を §8 と D-2 に書いた。V2 の「正本は Unity、.NET は照合の機能の対象」、§8 の表の注記（上がる分は Unity、全回帰は 1 回が基準）を直した |
| owner への推奨 | owner の判断 | D-2 と D-3 の担当の推奨を合わせた。V0 を「いつでも」から「asmdef 分割の時期が見えた時」に変えた |

### 3 巡目（PR #269 のコメント、対象 `4dde7880`、2026-12-12 に反映）

判定は「program として採用可。新規の P1 なし」。2 巡目の 4 件の反映は確認された。

| 指摘 | 採否 | 反映 |
|---|---|---|
| P2（非阻害）V0 の (d) が成り立たない時に、例外を A1 へ渡すだけで V1 が GO になると読める | 採用 | §6.2 の (d) の答えを直した。既定は例外なしで、保留・境界の見直し・owner の裁定のどれかにする。hash の選び方の設計は V0 と V1 の A1 に渡す |

レビューは「これ以上 program の段で設計の詳細を増やすより、各スライスの A1・A2 に渡す方がよい」と結んでいる。この文書の改稿はここで止める。

revision 1 から変えた設計は、証明の場所の決め方（下限と上げる規則）と、V1 の assembly の形（共通契約）である。revision 3 は設計を変えず、既存の program との依存と、gate・着手の条件を直した。この文書は A2 を持たないので、影響する観点は各スライスの A2 が見る。
