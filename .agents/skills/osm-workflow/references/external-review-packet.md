# 外部実装レビューの依頼文

実装を PR へ push する担当が、push した head で下の依頼文を埋め、PR のコメントに 1 件で置く。手で運ぶ時は、owner がコードブロックの中身をそのまま外部のレビュー担当（web の対話型 AI など）の新しい会話へ貼り、返った所見の全文を PR のコメントに置く。外部のレビュー担当が直接 PR へ投稿してもよい。頼む時期、状態、待つ間と遅れる時の規則は [工程](flow.md#工程) の「外部実装レビュー」を正とする。

## 埋める時の規則

- **GitHub に在る物だけを指す。** 外部のレビュー担当が読めるのは、公開の repo に push 済みの物だけである。値は PR、push 済みの commit、その commit の tracked な file から取る。ローカルの path、取得案内の reference・packageSha256 の実値、判定 C 用の期待値と照合 script、秘密を書かない（[公開点](publish-and-history.md) の push 前の点検と同じ範囲）。
- **SHA で固定する。** URL は branch 名ではなく SHA で書く。差分は implementation base から implementation head まで、HANDOFF は push した commit（引き継ぐ commit）の物を指す。push した commit の HANDOFF には、まだどのレビューの所見も無い。head が進んでも、置いた依頼文は書き換えない。
- **所見と誘導を入れない。** 動作確認・発見 C・独立レビューの結果、担当の疑い、「ここが怪しい」という説明を書かない。概要は HANDOFF から写した事実だけにする。
- **重点は 3 つまで、凍結した計画から取る。** HANDOFF の不変条件・受け入れ条件・設計の決定のうち、test で確かめにくい物（失敗経路、取消、並行、境界の値、後始末）を条件の番号で指す。計画に無い観点を足さない。無ければ `なし` と書く。
- **必須の値に `なし` を書かない。** 先頭の marker の行、PR の番号、完全な SHA、「読む物」の 1〜3 の URL は必須である。埋められなければ依頼文を置かず、進行役に返す。`なし` と書けるのは、対象外と重点の行だけである。
- **marker の行を変えない。** 依頼の先頭の行と、所見の先頭の 2 行は、依頼と所見を対に結ぶための固定の形である。所見として数えるのは、結果の marker を持ち、巡・PR・head の SHA が依頼と合うコメントだけで、古い巡の返答と重複は数えない。指摘の ID は、1 巡目は `EX-1` から、再依頼は `EX-R<巡>-1` からにし、findings ledger には読んだ SHA を添える。
- **置いた後。** PR の状態ブロックと HANDOFF §7 の外部実装レビューを `依頼済み（head の SHA）` にし、置いた時刻とコメントの URL を §7 に書く。
- **届いた後。** 所見を分ける担当が、[工程](flow.md#工程) の「所見の成立」を先に確かめる。`成立: INCOMPLETE` の返答、SHA が合わない返答、必須の入力が「読んだ範囲」に揃っていない返答は、指摘が 0 件でも `受領` にしない。
- 外部のレビュー担当に使う model・service は固定しない。owner が所見に添えた範囲で、使った物を記録する。

## 依頼文（1 巡目）

`<...>` を全部埋める。対象外と重点の行は、無ければ消さずに `なし` と書く。

```text
OSM-EXTERNAL-IMPL-REVIEW-REQUEST 巡=1 PR=#<番号> base=<implementation base の完全な SHA> head=<implementation head の完全な SHA> handoff=<push した commit の完全な SHA>

# 外部実装レビューの依頼（<スライスの名前>、PR #<番号>、head <implementation head の先頭 8 桁>）

あなたは、この変更の計画・実装・検証のどれにも関わっていない外部のレビュー担当です。
下の GitHub の公開 repo を読み、実装の静的なレビューをしてください。code の実行は求めません。

## 読む物（この順で。1〜3 は必須）

1. 凍結した計画（HANDOFF の §0〜§5。§6 は実装の担当が書いた結果で、参考として読んでよい）:
   https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/<push した commit の SHA>/docs/handoff/<HANDOFF の file 名>
2. 常時守る契約:
   https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/<push した commit の SHA>/AGENTS.md
3. 実装の差分（<implementation base の SHA> から <implementation head の SHA> まで）:
   https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/compare/<implementation base の SHA>...<implementation head の SHA>
   開けない時、途中で切れる時は、同じ差分の text を読んでください:
   https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/compare/<implementation base の SHA>...<implementation head の SHA>.diff
4. 差分だけで判断できない時は、触った file の全文と呼び出し元:
   https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/tree/<implementation head の SHA>

PR #<番号> の本文とコメント、branch の最新の HANDOFF は、所見を書き終えるまで読まないでください。
他のレビューの結果に引きずられない読みが欲しいためです。

## 変更の概要（計画から写した事実）

- 目的: <HANDOFF §1 の目的を 1〜2 文>
- 対象外: <HANDOFF §1 の対象外>
- 触った範囲: <HANDOFF §3 の責務マップの file・型>

## 探してほしい物

凍結した計画の条件（不変条件、受け入れ条件、設計の決定）か、AGENTS.md の常時契約に違反する実装の欠陥です。
次を重点にしてください（`なし` なら全体を同じ重さで）。

- <条件の番号>: <その条件のうち、test で確かめにくい所>
- <条件の番号>: <同上>
- <条件の番号>: <同上>

次は阻害の指摘にせず、気付いたら「後続の入力」に 1 行で書いてください。

- 計画の条件にも常時契約にも違反しない改善、好みの違い、受け入れ条件の文言の隙間
- スライスの分割、受け入れ条件の追加、設計の選び直し、test や全回帰の追加の要求

## 返し方（この形で、所見を先に）

先頭に、次の 2 行をこのまま書いてください。

OSM-EXTERNAL-IMPL-REVIEW-RESULT 巡=1 PR=#<番号> head=<implementation head の完全な SHA>
成立: COMPLETE（または INCOMPLETE）

COMPLETE と書けるのは、読む物の 1〜3 を全部、途中で切れずに読め、読んだ物の SHA が上の SHA と一致する時だけです。
1 つでも読めなかった、途中で切れた、SHA を確かめられなかった時は INCOMPLETE と書き、どれがなぜ読めなかったかを 4 に書いてください。
INCOMPLETE でも、読めた範囲で見つけた指摘は書いてください。指摘が 0 件である事は、COMPLETE の理由になりません。

1. 判定の要約（1〜2 行）: 阻害の指摘 <N> 件。
2. 阻害の指摘（1 件ずつ）
   - ID（EX-1 から）
   - 違反する条件・契約（計画の条件の番号、または AGENTS.md の項目）
   - 一次証拠（file の path と行。head <implementation head の先頭 8 桁> の行番号で）
   - 違反に至る具体的な順序（不変条件を実行時に破る指摘では必須。入力・状態・操作の列）
   - 直し方の案（任意。1〜2 行）
3. 後続の入力（阻害ではない気付き。1 件 1 行）
4. 読んだ範囲（読む物の 1〜4 ごとに、全部読めた / 一部だけ / 読めなかった、と読んだ SHA）と、読めなかった範囲（開けなかった URL、途中で切れた差分を含む）
5. 確かめていない事（実行していない、検証の証拠は見ていない、など）

code で確かめた事と推測を分けて書いてください。確かめられなかった指摘は、阻害にせず 3 に「確認待ち」と書いてください。
```

## 差分が開けない時

返答が未成立（INCOMPLETE、SHA の不一致、必須の入力の不足）の時は、同じ巡・同じ SHA のまま、取得の方法だけを変えて頼み直す。どれを使うかは owner が決める。頼み直さずに `後受け`・`見送り` にしてもよい。

- 依頼文に在る `.diff` の URL を、外部のレビュー担当に直接開かせる。
- 進行役が、`git diff --name-only <implementation base> <implementation head>` の file ごとに、head の SHA で固定した blob の URL を並べた追記を PR に置く。
- owner が、`git diff <implementation base>...<implementation head>` の出力を file にして会話に添える。push 済みの commit の差分だけを渡し、SHA は依頼文の物から変えない。

頼み直した事と使った方法は、HANDOFF §7 に書く。

## 再依頼文（修正差分）

外部が読んだ head の後の差分を読ませる時（[工程](flow.md#工程) の「読んだ head と候補の head が違う時」）と、owner が Phase D の前にもう 1 回頼む時に使う。置くのは進行役で、規則は上と同じ。

```text
OSM-EXTERNAL-IMPL-REVIEW-REQUEST 巡=<2 以上の番号> PR=#<番号> base=<前に外部が読んだ head の完全な SHA> head=<今の implementation head の完全な SHA>

# 外部実装レビューの再依頼（<スライスの名前>、PR #<番号>、修正差分 <前に読んだ head の先頭 8 桁>..<今の implementation head の先頭 8 桁>）

前回の所見の後の修正差分だけを読んでください。全体の読み直しは求めません。

- 前回の依頼のコメント: <URL>
- 前回の所見のコメント: <URL>
- 修正差分（必須。開けない時は、同じ URL の末尾に .diff を付けた物）:
  https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/compare/<前に読んだ head の SHA>...<今の implementation head の SHA>
- 前回の指摘と扱い:
  - <ID>: <採用（修正 commit の SHA） / 不採用（理由を 1 行） / 後続へ送った>

## 返し方

先頭に、次の 2 行をこのまま書いてください。

OSM-EXTERNAL-IMPL-REVIEW-RESULT 巡=<上と同じ番号> PR=#<番号> head=<今の implementation head の完全な SHA>
成立: COMPLETE（または INCOMPLETE）

COMPLETE と書けるのは、修正差分を全部、途中で切れずに読め、SHA が上の SHA と一致する時だけです。

1. 前回の指摘ごとに、解消 / 未解消 と根拠（file の path と行）。
2. 修正差分が入れた所・変えた所の、新しい阻害の指摘（形は前回と同じ。ID は EX-R<巡>-1 から）。無ければ「なし」。
3. 読んだ範囲と読めなかった範囲、確かめていない事。
```
