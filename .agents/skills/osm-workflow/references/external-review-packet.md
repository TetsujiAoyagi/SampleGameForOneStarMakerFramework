# 外部実装レビューの依頼文

実装を PR へ push する担当が、push した head で下の依頼文を埋め、PR のコメントに 1 件で置く。owner は、コードブロックの中身をそのまま外部のレビュー担当（web の対話型 AI など）へ貼り、返った所見の全文を PR のコメントに置く。頼む時期、状態、待つ間と遅れる時の規則は [工程](flow.md#工程) の「外部実装レビュー」を正とする。

## 埋める時の規則

- **GitHub に在る物だけを指す。** 外部のレビュー担当が読めるのは、公開の repo に push 済みの物だけである。値は PR、push 済みの commit、その commit の tracked な file から取る。ローカルの path、取得案内の reference・packageSha256 の実値、判定 C 用の期待値と照合 script、秘密を書かない（[公開点](publish-and-history.md) の push 前の点検と同じ範囲）。
- **SHA で固定する。** URL は branch 名ではなく SHA で書く。差分は implementation base から implementation head まで、HANDOFF は push した commit（引き継ぐ commit）の物を指す。push した commit の HANDOFF には、まだどのレビューの所見も無い。head が進んでも、置いた依頼文は書き換えない。
- **所見と誘導を入れない。** 動作確認・発見 C・独立レビューの結果、担当の疑い、「ここが怪しい」という説明を書かない。概要は HANDOFF から写した事実だけにする。
- **重点は 3 つまで、凍結した計画から取る。** HANDOFF の不変条件・受け入れ条件・設計の決定のうち、test で確かめにくい物（失敗経路、取消、並行、境界の値、後始末）を条件の番号で指す。計画に無い観点を足さない。無ければ `なし` と書く。
- **置いた後。** PR の状態ブロックと HANDOFF §7 の外部実装レビューを `依頼済み（head の SHA）` にし、置いた時刻を §7 に書く。
- 外部のレビュー担当に使う model・service は固定しない。owner が所見に添えた範囲で、使った物を記録する。

## 依頼文（1 巡目）

`<...>` を全部埋める。埋められない行は消さずに `なし` と書く。

```text
# 外部実装レビューの依頼（<スライスの名前>、PR #<番号>、head <implementation head の先頭 8 桁>）

あなたは、この変更の計画・実装・検証のどれにも関わっていない外部のレビュー担当です。
下の GitHub の公開 repo を読み、実装の静的なレビューをしてください。code の実行は求めません。

## 読む物（この順で）

1. 凍結した計画（HANDOFF の §0〜§5。§6 は実装の担当が書いた結果で、参考として読んでよい）:
   https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/<push した commit の SHA>/docs/handoff/<HANDOFF の file 名>
2. 常時守る契約:
   https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/<push した commit の SHA>/AGENTS.md
3. 実装の差分（<implementation base の SHA> から <implementation head の SHA> まで）:
   https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/compare/<implementation base の SHA>...<implementation head の SHA>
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

1. 判定の要約（1〜2 行）: 阻害の指摘 <N> 件。
2. 阻害の指摘（1 件ずつ）
   - ID（EX-1 から）
   - 違反する条件・契約（計画の条件の番号、または AGENTS.md の項目）
   - 一次証拠（file の path と行。head <implementation head の先頭 8 桁> の行番号で）
   - 違反に至る具体的な順序（不変条件を実行時に破る指摘では必須。入力・状態・操作の列）
   - 直し方の案（任意。1〜2 行）
3. 後続の入力（阻害ではない気付き。1 件 1 行）
4. 読んだ範囲と、読めなかった範囲（開けなかった URL、途中で切れた差分を含む）
5. 確かめていない事（実行していない、検証の証拠は見ていない、など）

code で確かめた事と推測を分けて書いてください。確かめられなかった指摘は、阻害にせず 3 に「確認待ち」と書いてください。
```

## 再依頼文（修正差分、Phase D の前のもう 1 回）

owner が外部へもう 1 回頼む時にだけ使う。置くのは進行役で、規則は上と同じ。

```text
# 外部実装レビューの再依頼（<スライスの名前>、PR #<番号>、修正差分 <前に読んだ head の先頭 8 桁>..<今の implementation head の先頭 8 桁>）

前回の所見（PR #<番号> の <日時> のコメント）の後の修正差分だけを読んでください。全体の読み直しは求めません。

- 修正差分:
  https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/compare/<前に読んだ head の SHA>...<今の implementation head の SHA>
- 前回の指摘と扱い:
  - <ID>: <採用（修正 commit の SHA） / 不採用（理由を 1 行） / 後続へ送った>

## 返し方

1. 前回の指摘ごとに、解消 / 未解消 と根拠（file の path と行）。
2. 修正差分が入れた所・変えた所の、新しい阻害の指摘（形は前回と同じ）。無ければ「なし」。
3. 読んだ範囲と、確かめていない事。
```
