# 単位で配る content と要求の時点の install — S4-4b の分割計画

> type: plan（複数スライス計画。[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4b の行を 2 つに分ける計画）
> ステータス: **未採用（外部計画レビュー待ち）。** 各スライスの A1〜A3 は、この計画の採用の後に、それぞれの `slice` の HANDOFF で行う。この計画の採用は、スライスの凍結と実装の許可を含まない。
> owner: root（依頼者）。created: 2026-12-04。期限: 2027-01-31、または両スライスの HANDOFF への取り込み。参照 base: `3eec668c`（2026-12-04 の `origin/develop`）。
> harvest 先: program §8 の S4-4b-1・S4-4b-2 の行と、両スライスの A0。両スライスの HANDOFF に取り込んだ時点で本書を `git rm` する。恒久の契約は各スライスが 13 章・18 章へ harvest する。
> Phase C / C' の欄は持たない（各スライスの HANDOFF が持つ）。
> 実測の方法: base `3eec668c` の文書と code を読み、`grep` で確かめた。Unity は起動していない。

文書にモデル・製品の担当割当を書かない。

## 1. なぜ分けるか

program の S4-4b の問いは「要求の時点の install と登録（起動の順序を含む）を、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)の登録の契約を弱めずに持てるか」である。この問いには、今の製品の中に **要求の時点に入れる物が無い**。

| 事実 | 出所 |
|---|---|
| BuildSystem が作るのは、宣言（目的）ごとに 1 つの directory（目的 build）で、1 つの revision を複数の directory に分けて出す機能は無い。Stage II（1 Scene の要求に必要な Scene と依存を含む配布単位を索引で取る形）は S2 を縮めた時に作らなかった | program §5.3「Stage II（目標）」、[18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md) §4「選択済み content の Content Directory build」 |
| 目的 build は、Play を押した時の取得が候補の無い時に revision 全体を取り（S4-3c）、起動が最初の load の前に base（と任意の上書き 1 つ）として登録する | program §8 の S4-3c の行、13 章「base と上書きの登録契約」の「時点」 |
| 別の目的 build を同時に登録する混ぜ方は主にしない（共通 asset の実体が目的の数だけ増え、解除の寿命を決められない） | program §5.3「当面の方針」 |
| 共通の物を複製した単位を load の後に足すと、状態を持つ共通の物が経路ごとに別の実体に分かれる（A2）。状態を持つ共通の物を共通の単位 K だけに置き、他の単位は key で引く形（D1）では 1 つに保たれた | program §5.3「同じ revision の単位を load の後に足す実測」（S4-4b-0）、[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「同じ revision の単位を load の後に足す（Editor、6000.6.9f1）」 |

したがって、今の出力のまま要求の時点の install を作ると、(a) 既に手元にあり登録も済んだ同じ目的 build を入れる（何もしないのと同じ）か、(b) 別の目的 build を途中に足す（A2 の形で、状態が分かれる）かのどちらかになる。(a) は使い道が無く、(b) は正しくない。Stage I（最初の miss で revision 全体を取る）も、起動が UICommon と SceneResourceMap を登録した content から読む（S4-1a）以上、Play に入った時点で revision 全体が手元にあるので、要求の時点に取る物が残らない。

要求の時点の install は、**1 つの revision を単位に分けて配る BuildSystem の出力があって初めて意味を持つ**。program §5.3 は、その BuildSystem の行を「所有なし。S4-4b-0 の答えを見て owner が置くかを決める」としていた。本書はその行を S4-4b の前に置く。

## 2. 理想の形

- **build:** 1 つの revision（1 つの宣言の選択）を、共通の単位 K と、K を key で引く単位の列に分けて build する。状態を持つ共通の物は K だけが持つ。どの単位にどの root と依存が入るかと、logical key から単位を引く索引を、BuildSystem が正規の directory と一緒に出す（索引は Runtime が成果物を走査して作らない。program §10 の U6）。
- **publish と取得:** 単位ごとに取得・検証・install できる。revision の identity（contentSet・revision・target）は単位の間で共通で、単位は revision の一部として検証される。
- **起動:** bootstrap に要る単位（K と、UICommon・SceneResourceMap を持つ単位）を最初の load の前に登録する。
- **要求:** Scene か asset の要求が、まだ登録していない単位にある時、resolver が索引でその単位を特定し、取得・install・検証・登録をしてから load する。同じ単位への同時の要求は 1 つの取得に合流し、取消は半端な install を公開しない（program §9 の G25）。
- **解除:** 単位は Play の終わりまで保持し、全て離してから登録の逆順に解除する（S4-4a の答え 2「外すのは終わりだけ」）。
- **上書き:** 開発者の上書きは常に単位より上にあり、後から足した単位に隠されない。

## 3. 理想からの距離

| 領域 | 今 | 理想との差 |
|---|---|---|
| 単位の計画（BuildSystem） | 1 宣言 = 1 directory | revision を K と単位の列に分ける規則、状態を持つ共通の物の扱い、単位をまたぐ直接参照の扱いが無い |
| 索引 | `transport.json` の `index` が要求した key を含む目的 build を選ぶ（S2-3） | key から単位（と依存する単位）を引く索引が無い |
| publish・install | revision 1 つに directory 1 つ | 1 つの revision の中の単位ごとの取得・検証・install、revision の一部だけが手元にある状態の cache の扱いが無い |
| 登録（Runtime） | session の層は登録の口の引数だけで決まり（base と上書き 0 か 1 つ）、load の後の登録は禁止 | 単位を後から足す層、個数の上限、上書きとの順の契約が無い（13 章「時点」「個数」） |
| 上書きとの順 | 上書きは起動の時に base の後に登録する | 後から足した単位が上書きの版を root の要求から隠す（S4-4b-0 の O-B）。同じ build 名の上書きの積み直しは Unity が拒む（R） |
| 要求の時点の取得 | 取得の合流は SampleGame の host の取得の操作だけにあり、Framework の調停は合流しない | Runtime の要求からの取得・合流・取消・進捗・期限が無い（13 章「まだ保証しないこと」） |
| cache | 取得の外で検証した revision を登録の前に消さないことは、同じ Editor の中で Play の入口の拒否が塞ぐだけ | Play の間に取得が走るので、入口の拒否では塞げない |
| reload | Play に入った直後の reload で登録の解除が native で crash する（S4-4d、今は S4-4b の前提にしない） | 複数の層を Play の途中に登録すると reload の窓が増えうる |

## 4. スライス列

| 行 | 答える問い | 種別・risk | 開始条件 |
|---|---|---|---|
| **S4-4b-1** 単位の build と install（HANDOFF 名は A1 で決める） | 1 つの revision を、状態を持つ共通の物を持つ共通の単位 K と、K を key で引く単位の列に分けて build・publish・索引し、取得元から単位ごとに install できるか。全ての単位を起動の時（最初の load の前）に登録した Editor の Play が、同じ宣言の目的 build の Play と同じ Scene と asset の値で動き、状態を持つ共通の物が 1 つに保たれるか | BuildSystem・DIST、high（生成器と配布の形を変える） | 本書の採用の後 |
| **S4-4b-2** 要求の時点の install と登録（元の S4-4b。HANDOFF 名は A1 で決める） | S4-4b-1 の単位を、要求の時点に取得・install・登録してから load することを、13 章の登録の契約（順序・寿命・照合・解除の順）を弱めずに製品の口で持てるか。「時点」の禁止を単位に限って解けるか | Runtime、high（並行処理・寿命・登録の契約） | A1 は S4-4b-1 の A3 の凍結の後（単位と索引の形が決まってから）。Phase B は S4-4b-1 の Phase D の後 |

分けた理由（A1 の分割の契機）:

- **独立した変更理由:** 単位の作り方（BuildSystem・配布）と、Play の途中の登録（Runtime の session・層・取得）は、別の部品で別の理由で変わる。S4-4b-1 は途中の登録を一切しないので、単位の形の正しさを途中の登録の未知から切り離して判定できる。
- **独立して失敗しうる未知:** 単位の分け方が目的 build と同じ値を出すか（S4-4b-1）と、途中に足しても層の契約が保てるか（S4-4b-2）は、どちらか片方だけが失敗しうる。
- **program の割り当て:** S4-4b-2 は program の元の S4-4b の問いのままで、保証も優先順も変えない。S4-4b-1 は program §5.3 が owner の判断に残していた Stage II の BuildSystem の行を置く物で、優先順を変えるので owner が採否を決める（§6）。

## 5. 各スライスの A1 への入力

### 5.1 S4-4b-1

- **単位をまたぐ直接参照（最大の未知）。** Unity の build は自己完結で、別の build の出力を参照先に渡す入力は無い（program §5.3）。Scene が直接参照する共通の物は、その Scene の単位に複製される。D1 は「状態を持つ共通の物を Scene が直接参照せず key で引く」形でだけ測った。実の content は Scene から material・prefab・ScriptableObject を直接参照する。A1 は、(1) 状態を持たない共通の物（texture・material・mesh 等）の単位の間の複製を受け入れるか、(2) 状態を持つ共通の物を単位をまたいで直接参照する content をどう扱うか（build で拒む・知らせる・K へ寄せて key で引く形を host に求める）を決める。**計画の推奨:** (1) は受け入れる（値は正しく、増えるのはメモリと配布の量。A2 の答え）。(2) は build で検出して拒み、どの asset かを示す（状態の分かれを resolver で隠さない、program §5.3 の owner の提案）。「状態を持つ」を静的に決める規則（例: ScriptableObject を状態ありと扱う）は A1 で決める。この推奨は program §5.3 の「リリースでは重複させない」と緊張するので、A1 はその方針との関係を書く。
- **単位の境界の決め方。** OSM の core は host のフォルダの構成も Season・Cell も知らない（program §6 の I7）。単位の境界を宣言から機械が導くか、host が宣言に書くかを A1 で決め、UC ごとの利用者の入力の表で正当化する。
- **索引と取得。** key → 単位と依存する単位の索引の置き場（`transport.json` の拡張か別の file か）、revision の一部だけが installed の状態の表し方と検証、単位の install と cache の容量の確保の関係。
- **起動の時の全単位の登録で 13 章「個数」（base 1 つと上書き 0 か 1 つ）を超える。** S4-4b-1 は「load の前に全単位を登録する」形で個数の禁止だけを解くか、解かずに単位を 1 つの登録の単位として束ねるかを A1 で決める。どちらでも「時点」の禁止は解かない。
- **上書きとの関係。** 上書きの build が単位に分けた base を前提にできるか（上書きの base の記録は revision の identity と manifest の SHA-256 を持つ。13 章「重ねてよい組み合わせ」）。
- **関係する延期中の文書:** `BUILDSYSTEM_STANDALONE_ENTRY.md`（BuildSystem の public な build の入力。再開は S4-4 の Phase D の後）と入力の形が重なりうる。A1 は重なりを確かめ、先にどちらが形を決めるかを書く。
- **範囲の外:** Play の途中の登録、要求の時点の取得、Player（Player は要求時解決を配線しない。program §10 の U10）。

### 5.2 S4-4b-2

- S4-4b の行に今ある入力（program §8）をそのまま受ける: S4-4a の答え 2、S4-4c の答え A（1 層・Scene なしの範囲）、S4-4b-0 の答え、G25 の合流・取消・進捗・期限、要求をまたぐ pin と revision の一貫、`IContentProvider.Id` / `SourceKind` の getter の契約、片方の directory の file が disk から消えた時の読み先、load の途中の登録、Play を始めてから残りを取る先読み（S4-3c から）、「S4-3b から移送した入力」の S4-4 の (1)〜(3)（破棄の待ちの thread、guard の 2 つの token、合流が Editor の host の操作にしか無いこと）。
- **上書きとの順（O-B・R）。** 後から足した単位は上書きを隠し、同じ build 名の積み直しは拒まれる。**計画の推奨:** 上書きを重ねた Play では単位を途中に足さず、上書きが要る単位を起動の時に全て登録する（上書きは開発者の手元の Play なので、取得の待ちは Play の前に払う）。撤去の条件は、build の identity の違う上書きの積み直しを測って成り立った時か、Unity が登録の順を指定する手段を持った時。A1 はこの推奨を理想（§2 の「上書きは常に単位より上」）からの妥協として書く。
- **S4-4d を前提に戻すかの評価。** Play の途中に層を足すと、登録の途中・install の途中の reload の窓が新しくできる。A1 は program §8 の S4-4d の行の条件どおり評価し直す。
- **cache の競り。** Play の間の取得が、別の取得や容量の確保と競る。同じ Editor の中の入口の拒否（S4-3b）では塞げない。

## 6. owner に返す判断

| 何を決めるか | 推奨 | 理由 | 認めない時 |
|---|---|---|---|
| program の S4-4b を S4-4b-1（BuildSystem の単位）と S4-4b-2（要求の時点の install と登録）に分け、S4-4b-1 を先に置く | 認める | 単位が無いと S4-4b-2 には入れる物が無い（§1）。BuildSystem の形を先に固めると、S4-4b-2 の層の契約を実際の単位で設計できる。主目的の BuildSystem の課題を後回しにしない | S4-4b を今の形で進めると、入れる単位は test の中で作る物だけになり、製品の利用経路が無い。Stage II の行を置かないなら、program §5.3 の「Stage II が不成立なら owner に戻す」に従い、大きな chunk と先読みか、revision 全体の取得への縮退かを決め直す |

§5 の「計画の推奨」は各スライスの A1 の初稿が最初に検討する案で、決定ではない。各 A1 が決めて、A3 の凍結で owner が見る。
