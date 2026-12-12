# OSM アーキテクチャ評価（develop `d6c991a4` を読んだ外部評価の記録）

## 0. メタデータ

- type: research
- 位置づけ: 外部からの評価の記録である。**採用された計画でも規則でもなく、実装キューでもない。owner 未採否。** 本文の「こうすべき」「このままでよい」は評価者の立場で、決定ではない。本書を根拠に実装を始めない。採る項目は、その論点を扱う計画の Phase A で改めて扱う
- status: 2026-12-12 の初稿。owner の依頼（PR にならない大きさの、巨視的な評価）で書いた。owner の指示で、外部の読み手にも見せられるように作業台へ置く（2026-12-12）。改訂 1（2026-12-13）: PR #282 に付いたレビューの指摘を code と文書で確かめ、誤りと不足を 3 か所直した（4 章の ContentResolution の行と賭け 3 の条件: 初稿の「5 file」は誤りで、3 file・using 5 行である。13 章がこの辺を定めている事を足し、「ずれ」の断定を外した。賭け 1: downcast は距離用 backend の生成にも使われている事を足した）。総合判断と 3 つの立場は変えていない
- owner: root（依頼者）
- created: 2026-12-12
- expires: 2027-02-28、または下の harvest 先への取り込み。期限時は owner が更新・廃止を判断する
- harvest to: 採る項目だけを、その論点を扱う計画の A0 の入力へ移す（賭け 1 は次に SceneDirector を触る計画、賭け 2 は次の Game 側のスライスの選定、4 章のずれは該当の Architecture 文書を触るスライス）。評価そのものは公開面へ移さない。取り込んだ後、または採らないと決めた後に本書を `git rm` する
- 参照 base: `d6c991a410b2d16723586ae15db056f13694a079`（2026-12-12 の `origin/develop`）。行番号と行数は全てこの commit の値である
- 実測: code と文書の静的な読解だけ。Unity、DebugStudio、test は実行していない

文書にモデル・製品の担当割当を書かない。

## 要約

OSM の骨格は thesis に対して正しく建っていて、作り直しを要する欠陥は見つからなかった。ただし thesis の証明は建てた量に追い付いていない。寿命の木に初めて本物の負荷を掛けた Streaming では、寿命の知識が Game 側へ 2,750 行出ている。考える価値のある賭けは 3 つで、Scene の「操作の完了」を Framework の契約に入れる事、次の Game 側の一手を thesis の負荷試験として選ぶ事、Runtime の assembly 分割は今の順序のまま待つ事である。

対象は develop の `d6c991a4`（2026-12-12）。Unity は実行していない。PR にできる大きさの指摘はこの評価の範囲の外で、ここには書かない（付録 A）。

根拠の印は 4 つ使う。

- 〔コード〕評価者がコードで確かめた
- 〔文書〕文書の記述として読んだ
- 〔推論〕評価者の推論
- 〔調査〕補助の調査の報告に依り、評価者は抜き取りでしか確かめていない

## 1. thesis の読みと総合判断

**読み。** OSM は寿命を設計の主軸に置くフレームワークである。実行時の物は 1 本のスコープ木（Scene ツリー）のどこかに属し、Ready はスコープの性質で、依存は Game から Framework への一方向に限る。この 3 つを、守れる所は機械で守り、守れない所は「規約止まり」と自分で書く〔文書: GOALS_AND_STRENGTHS §1〜§3〕。その上に副題が 2 つ育った。source を一部しか持たない人が Play できる事（部分ワークスペース）と、主張を証拠で運ぶ検証の工程である。

**総合判断。**

- **骨格は持つ。** 依存方向はコンパイルで守られている。Game の 3 フォルダ（InGame・OutGame・Common）は reflection を 1 件も使わず、Framework から InternalsVisibleTo も受けていない〔コード〕。
- **重心は移った。** Runtime 42,500 行のうち BuildContent が 13,227 行（31%）で、SceneSystem は 3,797 行（9%）である〔コード〕。content に関わる製品 code は約 3.6 万行、寿命と更新に関わる製品 code は約 1.3 万行で、ほぼ 3 対 1 になる（内訳は付録 C）。
- **これは逸脱ではない。** 部分ワークスペースは thesis が挙げる 5 問の 1 つである。PLAY_CONTENT_RESOLUTION_PROGRAM §8 の 50 スライスのうち 42 が、2026-11-08 からの約 1 か月で完了している〔文書。数は評価者が数えた〕。
- **遅れているのは、残りの問い（寿命・Ready・依存方向）の、負荷の下での証明である。** InGame の製品 code 5,444 行のうち Streaming が 2,750 行、World が 1,475 行で、ゲームの規則に当たる部分は約 1,200 行しか無い〔コード〕。GOALS §3 も自分でそう書いている〔文書〕。

## 2. 強い所

壊してはいけない物として挙げる。

1. **限界を自分で書く文化。** GOALS §3 は「子から親への参照規律は規約のみ」「DependOnAll の置き場は人間の善意」と書く。Streaming は現状（21 章）と到着契約（34 章）を別の文書に分けている〔文書〕。文書が自分の状態を名乗るので、文書とコードのずれを見つけられる。4 章の表が短く済むのはこのためである。
2. **依存方向が実物で守られている。** Runtime の 19 モジュールを using で引いた依存グラフは、ほぼ DAG である。相互参照は 3 組だけで、どの組も片方の向きは 1〜2 file しか無い〔コード: 評価者の集計〕。単一の assembly の中でこの形を保てているのは規律の成果である。Build.Selection は engine を参照できない leaf の assembly になっている〔コード〕。
3. **政策と機構の分離。** WorldStreamingController は候補と体積と閾値だけを見る政策で、identity は不透明なキーである。移行の M-1〜M-4 は格子を一般化せず、主キーを座標から「identity と体積」へ替えた〔文書: STREAMING_CURRENT_VS_IDEAL〕。部分解を延長しなかった判断は正しい。
4. **手動 DI が実際に小さい。** GameSceneFactory は 148 行、生成の分岐は 23 個である〔コード〕。03-di.md が書く再評価の契機（Factory の配線が破綻し始める）は来ていない。
5. **計画の衛生。** program は「採らなかった物と戻す契機」を持ち、スパイクの実験 code を製品に残さず commit の番号だけを記録する〔文書〕。S-9 の組み直しの提言は、program の規則を program 自身に当て直している。
6. **プロトコルの出所が 1 つ。** DebugSocket の定義は `protocol/debugsocket` の YAML で、CI が生成物との一致を検査する〔コード: debugstudio.yml:49〕。

## 3. 支えている決定と、持つかどうか

| 決定 | 判断 | 根拠 |
| --- | --- | --- |
| 層と依存方向（Foundation ← Runtime ← Debug、Game → Framework） | 持つ | asmdef の一方向と、Game 3 フォルダの reflection 0 件〔コード〕 |
| Framework と Game の境界 | 型の向きは持つ。機構の置き場が 2 か所で Game 側に在る | Editor 側は DependOnAll/Editor/Build が 42 file・9,630 行〔コード〕で、S5 の計測では 33 file・約 8,080 行が機構〔文書〕。S5 が採用済み。Runtime 側は Streaming が Framework 720 行に対し Game 2,750 行〔コード〕で、計画が無い（賭け 1） |
| 合成と寿命（手動 DI とスコープ木） | 持つ。このままでよい | 2 章の 4。Game が生成する常駐物の寿命の持ち主は別の論点で、ここでは扱わない |
| Scene 管理（スコープ木、LoadType、グラフからの生成） | 木は持つ。操作の完了が契約に無い | 457 node のうち 448 が OnDemand、9 が NecessaryAlways、IncrementalAlways は 0〔コード: asset の値〕。木の 98% は親が引かず、政策か明示の Add が載せる。寿命の実務は「操作」の側に在る |
| Asset 管理（IAssetManagement） | 動く。供給元の選択が型でなく flag と downcast に在る | `IAssetManagement` は供給元ごとに 2 系統の API を持つ（`LoadAssetAsync` と `LoadContentAssetAsync` など）〔コード〕。flag と downcast は補助の読解に依る〔調査〕。facade の計画が延期中〔文書〕 |
| Content と build の経路 | 部品の純度は高い。置き場が名前と合っていない | Runtime の 31% が BuildContent。Player は単位に分けた revision を始められない（ContentUnitStartup.cs:158）〔コード〕。配信と cache の大半は Editor の Play からしか届かない〔調査〕 |
| UpdateSystem（フレーム順の権威） | 設計は良い。本番の利用者がほぼ居ない | 本番の登録元は 6 か所。Streaming の Tick は 0.2 秒の `UniTask.Delay` の loop、FlyController は MonoBehaviour の Update、InputManager と Sound は本番で生成されていない〔コード〕 |
| 検証の層 | 守りは固い。費用の構造は採用済みの program が正しく捉えている | test の assembly は Editor 限定で、CI は Unity を走らせない〔コード〕。全回帰は手元の Windows だけ〔文書〕 |
| Editor workflow | S5 の順序は正しい | 記録を正す、SampleGame の中で継ぎ目を作る、表示、最後に移設の順。`high` が 1 行に絞られている〔文書〕 |

## 4. 文書とコードのずれ

| 文書の主張 | コード | 扱い |
| --- | --- | --- |
| 05-scene.md:317「SceneBase は遷移 API に触れない」、:360「遷移は SceneTransitionPlan で宣言的に行う」 | SceneBase.cs:141 が `ISceneController` を protected で渡す。`CreateTransitionPlan` の override は test の外に 0 件〔コード〕 | 新規。文書が古い設計のまま。子が遷移を呼ぶ実態を正とするなら、「再入を防ぐ」という理由は別の仕組みで言い直す必要が在る |
| SceneVolumeRecalculator.cs:279「`_streamByDistance` は生成器が持つ決定」 | この flag を書く code は test の外に無い。216 asset が値を持ち、CellScene.cs:30 は false なら例外にする〔コード〕。34 章は生成器を撤去済みと書く〔文書〕 | 新規。距離の候補と R-3 を決める flag が、今は手で保つデータになっている |
| 27-folder-structure.md:82「ContentResolution は BuildSystem 本体を参照しない」 | `ContentResolution/Directory` の 3 file が `OneStarMaker.Runtime.BuildContent` を using する（using は 5 行）〔コード〕。13-resource-system.md:858 は Directory を「BuildContent の session・索引・定数を使う連携部分」と書き、向きを Directory からの一方向と定めている〔文書〕 | 13 章と code は合っている。27 章の 1 文は Directory の例外を書いておらず、広く読める。using だけでは「本体」への参照かを判定できない（27 章 :80 が自分でそう書く）ので、ずれとは断定しない。賭け 3 の前提に関わるので、27 章の文を 13 章に合わせる |
| 21-scene-streaming.md:102・:272「UpdateSystem 駆動」 | SessionWorldStreamingDriver.cs:162〜177 は `UniTask.Delay` の loop〔コード〕 | 文書は :428 で接続を T-07 へ送り、未了と書いている。賭け 2 の材料 |
| 27-folder-structure.md「DependOnAll は配線だけ」 | 3 章のとおり機構が多数 | S5 が採用済み |
| AGENTS.md:25「1 つの UpdateSystem の例外で他の Tick を止めない」 | SequentialUpdateExecutionBackend に try/catch が無い〔コード〕 | 既知（PR #265） |
| SceneGraphValidator の comment「全 Edge を結合して DFS」 | 自己参照だけを見る〔コード〕 | 既知（PR #264） |
| ARCHITECTURE.md の開発 phase の表、README の実装規模 | 2026-07 の計測のまま | 文書が自分で古いと書いている |

## 5. これから高くつく物、よく伸びる物

**高くつく物。**

- **Scene の操作の完了を待つ利用者が増えるたびに、同じ追跡を書く事になる**（賭け 1）。S-9 の L1 と S2、HLOD の「ready まで旧表示を保持」、34 章の「子は親 Stable 後の明示 Add」が並んでいる〔文書〕。
- **S5-d で入口が Framework に入ると、Editor から Runtime への受け渡しが全ての host との約束になる。** 今は環境変数、`content:*` の key、Player 用の JSON、static の bridge、file、log の文字列の 6 種類が在る〔調査。log の購読は PlayEntryInterceptor.cs:77 で確かめた〕。S5-b が key を gate にしているのは正しい。log の文字列を読む経路も、移設の前に型のある経路へ替える対象に入れるべきである〔推論〕。
- **検証の台本が slice ごとに増える。** `tools/s4*.ps1` は 16 file・6,051 行で〔コード〕、CI にも全回帰にも入っていない〔調査〕。S4-5 で target が増えると、この列がもう 1 本要る〔推論〕。
- **HLOD は identity の規約に当たる。** identity は Unity の Scene 名で、同じ identity の別の表現を同時に載せられない〔文書: HLOD_PROGRAM §1〕。HLOD の program が Gate 0 の観測から始めているのは正しく、このままでよい。

**よく伸びる物。**

- **Scene のグラフがデータである事。** 457 node を生成と検証で扱えている〔コード〕。
- **距離の政策の殻（候補、スカラー距離、ヒステリシス）。** グラフのホップや時間の先読みを同じ形で足せる〔文書: 34 章 §7〕。
- **観測を 1 つ足す経路。** 定義 1 か所から両側の code が生成される。
- **slice の工程そのもの。** 約 1 か月で 42 スライスを閉じ、スパイクを製品に残していない〔文書〕。

## 6. 考える価値のある 3 つの賭け

### 賭け 1. Scene の「操作の完了」を Framework の契約に入れる（こうすべき）

**事実。** `AddScene` と `UnloadScene` の戻りは、Stable への到達も寿命の終わりも意味しない。Framework は SceneDirectorStreamingBackend に「完了は Stable 到達を保証しない」と書き、Game の SessionSeasonController は「UnloadScene の戻りは寿命終了ではない。Add 完了 ≠ Stable」と書いている〔コード〕。

この穴を埋めるために、Game は発行した操作と捕捉した個体を終端まで追う仕組みを 587 行持つ（IssuedSceneOperationRegistry 265、SceneTerminalTracker 194、SceneDirectorTerminalEvents 93、interface 35）〔コード〕。終端の event は具象の SceneDirector にしか無い（SceneDirector.cs:115）。InGameSessionScene.cs:125 は `ISceneController` を SceneDirector へ downcast し、違えば例外にする。downcast した具象は、終端の event の購読と、距離用の SceneDirectorStreamingBackend の生成の両方に渡る〔コード〕。

**thesis の問題である理由。** OSM は寿命を公開の契約にすると言っている。状態は公開されている（SceneState 14 値）。操作は公開されていない。「自分が出したこの要求は、この個体について、いつ終わったか」に Framework は答えない。寿命の木に初めて重い利用者を載せたら、その利用者が自分で答えを作った。これは thesis 自身の試験が出した結果である〔推論〕。

**今である理由。** 同じ答えが要る利用者が 3 つ並んでいる。S-9 は L1 に「Stable 到達は phase の行だけでは判別できない」と書く〔文書: STREAMING_S9_PROGRAM:89〕。HLOD の program は後続の問いに「ready まで旧表示を保持」を挙げ、34 章は子を親の Stable の後に足す〔文書〕。Framework は Game を参照できないので、どれも Game の 587 行を使えない。docs と Architecture を検索した限り、この仕組みを Framework へ移す計画はどこにも無い〔コード: grep〕。

**形。** `AddScene` と `UnloadScene` が、発行した操作と捕捉した個体に結び付いた終端（Stable、Removed、失敗、取消）を返す口を `ISceneController` の側に持つ。Game の IssuedOperations は不要になる〔推論〕。downcast は距離用 backend の生成にも使われているので、終端の口を足すだけでは外れない〔コード〕。WorldStreamingController が完了を信じず `IsLoaded` で照合し直す設計（G-6）は正しいので変えない。完了が要るのは、枝の切り替えと Ready の順序を持つ側である。

**進め方。** 寿命の機構に触るので risk は high になる。単独のスライスを今立てるのではなく、次に SceneDirector を触る計画（S-9 の観測、または PR #281 の計画が扱う SceneDirector の test 用の入口）の A1 にこの問いを入れる。05-scene.md §5.7 が書く IncrementalAlways の既知の不具合（保留の unload を子のロードが消費しない）も、同じ「操作の終端」の穴である〔文書〕。

### 賭け 2. 次の Game 側の一手を、thesis の負荷試験として選ぶ（こうすべき）

**content への投資はこのままでよい。** 部分ワークスペースは thesis の 5 問の 1 つである。S5-d は SampleGame を参照しない host を作るので、content 側の契約は 2 人目の利用者で固まる所まで道が付いている〔文書〕。

**寿命側の契約には、重い 1 人目がまだ居ない。** 3 章の表のとおり、UpdateSystem の本番の登録元は 6 か所で、InputManager と Sound は本番で生成されない。26 章は「gameplay の asmdef では素の `UniTask.Delay` を使わず layer clock を await する」を残る規約に挙げている〔文書: :132〕。今の Streaming の loop は素の `UniTask.Delay` で回り、Layer の Pause と TimeScale の外に在る〔コード〕。

**放置すると起きる事。** 使われていない契約は、使われた日に形が変わる。Streaming で起きたのがそれである。Framework の政策 720 行は無変更で持ったが、周りに Game の 2,750 行が要った。「参照 0 を削除理由にしない」が守るのは存在で、形の正しさではない。作業が無い事は価値が無い事ではない。ただし証明が無い事ではある〔推論〕。

**こうすべき。** ゲームの規則を 1 つ、スコープをまたぐ形で載せる。たとえば被弾から HP、一時停止、Result までの 1 本で、Input、Pause、Sound、Update の順序、親子の Ready を同時に通る。目的はゲームを作る事ではなく、Framework を迂回した箇所を数える事である。迂回 1 件が Framework への所見 1 件になる。

GOALS §4 が既に掲げている目標なので、方針は変わらない。変えるのは順序である。S5 の a〜c の後、S4 の残りの拡張（別の PC からの取得、Android・iOS の Player）を深める前に置く。

### 賭け 3. Runtime の単一 assembly は、今の順序のまま待つ（このままでよい）

**事実。** AssetManagement も BuildContent も 1 つの `OneStarMaker.Runtime` に在る。所有境界の program（X1）と検証の層の program（V1）が、別の理由で同じ場所を切ろうとしている。owner は D4 の順（単独の入口、起動構成の分離、asmdef 分割）を決め、V1 を前へ出していない〔文書〕。

**このままでよい理由。**

1. 待っても型の辺は急に増えない。Runtime の中は既にほぼ DAG で、相互参照は 3 組しか無い〔コード〕。
2. 切る費用を決めるのは型の辺ではなく、internal の越境（InternalsVisibleTo 26 件〔コード〕、X4 の 13 件〔文書〕）と serialize の互換である。S5-d と facade が同じ場所を触るので、先に切ると 2 回切る事になる。VERIFICATION_LAYERS §7 が自分でこの危険を書いている〔文書〕。
3. 検証の層の program 自身が「今見えている列では、V1〜V4 が Unity の時間を減らすスライスは少ない」と見積もっている〔文書: §6.6〕。

**条件が 1 つ在る。** 「待てる」の前提は、待つ間に相互参照が増えない事である。4 章の `ContentResolution/Directory` から BuildContent への辺（3 file）は、13 章が一方向の連携部分と定めている。27 章の文をそれに合わせ、`Core/` と loader にこの依存を入れない事を守る。

## 付録 A. 既に手当てが在り、ここで繰り返さない物

- PR にできる大きさの指摘。SceneDirector の test 用の入口は PR #281 の計画が扱う。initializer の downcast、`content:*` の key、Scene payload の読み口、test の reflection は、別の読解で見たうえで単独の指摘にしていない。
- DependOnAll の機構の移設（S5）、検証の費用（VERIFICATION_LAYERS）、S-9 の組み直しの提言（D-1〜D-9 は未裁定）、例外の隔離（PR #265）、循環の検出（PR #264）。

## 付録 B. 読んでいない物

- **実行。** Unity と DebugStudio は実行していない。全ての判断は静的な読解である。
- **文書。** 04-app-startup、18-asset-description、24-rendering-system、35-declared-play-path は読んでいない。13-resource-system は ContentResolution の置き場の段落（:858）だけを、05・21・26 は該当の箇所だけを読んだ。program は PLAY_CONTENT_RESOLUTION の §3〜§7 と §9 以降、ASSET_BUILDSYSTEM_INDEPENDENCE の本文、STREAMING_S9_PROGRAM の本文、HLOD_RESIDENT_PILOT を読んでいない。
- **code。** CameraSystem、Rendering と Vfx、UISystem、DebugSocket、tools の PowerShell と DebugStudio、test の中身は通読していない。content の経路（配信、cache、受け渡しの 6 種類）は補助の調査の報告に依り、評価者が確かめたのは本文に file と行を書いた箇所だけである。
- **分類。** 「機構か Game 固有か」の行数の内訳（S5 の 33 file、Game 側 Streaming の内訳）は文書と file 名からの分類で、1 行ずつは確かめていない。

## 付録 C. 数の内訳

全て `d6c991a4` で、`.cs` の行数を数えた〔コード〕。

| 区分 | 内訳 | 行 |
| --- | --- | --- |
| content に関わる製品 code | Runtime/BuildContent 13,227、Runtime/ContentResolution 3,225、Editor/Build 9,865、SampleGame の DependOnAll/Editor/Build 9,630 | 35,947 |
| 寿命と更新に関わる製品 code | Runtime/SceneSystem 3,797、Runtime/Streaming 720、UpdateSystem（Foundation 3,202 と Runtime 402）、Editor/SceneGraph 4,500 | 12,621 |
| Framework 全体 | 774 file。test 64,138 行を含む | 131,532 |
| SampleGame 全体 | 235 file。test 28,146 行を含む | 49,246 |
