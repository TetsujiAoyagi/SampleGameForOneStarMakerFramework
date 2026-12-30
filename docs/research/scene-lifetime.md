# Scene の寿命研究と SceneKernel への継承

歴史記録（Research・Spike・Decision）。対象の研究は 2026-12-17〜22。後続の照合は 2026-12-30 の [develop `a1f3d498`](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/commit/a1f3d498726f5464758ee4820bffaed011b82efc) が基準です。現行の公開契約は [Architecture §05](../../unity/Assets/Docs/Architecture/05-scene.md) と [§21](../../unity/Assets/Docs/Architecture/21-scene-streaming.md) にあります。[研究索引](README.md)

## #309　保留を外す試作と判定の撤回

- **対象と問い。** 2026-12-17〜19。試行は17日、結果の記録と訂正は19日。旧 Director の対照は `0bca1e213e7f15749cafd49667732dcc39c4db91`。ロード中に撤去された個体を Ready まで進める保留を外すと、終端の停止を解消しながら既存の保証を保てるか。Unity EditMode の `SceneNoReadyHoldTests.EveryRemoval_Converges` で I/O の完了順を制御して比較した。
- **観測。** 対照の168組中、撤去要求の後に `OnStabled` が例外を投げる11組で停止した（新 `Remove` 6、旧 `UnloadScene` 5）。試作では同じ168組が終わった。Unity の実ロードや Player、深い必須の枝、逐次の子との待ち合わせをすべて通した比較ではない。
- **実行で確認した反証。** 保存された Unity の XML では、撤去要求の後に起きた生成例外が、取り下げていない別の要求に返らなかった。
- **コード読解による反証。** 追加レビューは逐次の子と親の取消掃除の循環待ち、深い必須の枝の3相の順、通知からの再入を指摘した。これらの追加順は Unity で再実行していない。合否判定は返却0回や例外の欠落も通し得た。
- **採否。** 当初の「成立」「保証を維持」は撤回され、試作コードは見送り。既知の停止11組の反例は後続に採用された。 [訂正版 §10](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/05fc8716b2b9060e6ba1bcd523093747c54ef8b6/docs/handoff/SCENE_SYSTEM_LIFETIME_ANALYSIS.md#L295) ・ [判定を反証したレビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/309#issuecomment-7864258834)

## #310　閉鎖と一つの戻しを旧 Director に入れる案

- **対象と問い。** 2026-12-19〜22、初期の対象 `0bca1e21`、改訂5の比較先 `3ff6c35904a1965fad68ecbd0d9ed724ca92ecc7`。閉鎖の事実を受け取って段を一つずつ戻し、止められないロードを名前ごとの枠で排他する案。まず当時の実装に戻しだけを入れる段を検討した。
- **反証と修正。** 初版のモデルで「停止・違反0」とした後、旧世代の Remove が次世代を待つ、同じ名前の3世代で PreLoad が重なる、最後の需要を取り下げた木が残る、借り手のない実体の撤去が3相を迂回するという反例が出た。改訂で条件を見直し、必須の孫が直親の撤去を待つ反例も追記した。#318 後の比較では、孫が根を待つ例は旧 Director が停止、既定 Kernel が進行。直親を待つ例は両方で停止した。Python の探索と旧生成 C# との継ぎ目は別に検証が必要だった。
- **採否。** 片付けを集約する方向は後続に継承。旧 Director に第1段を単独で実装する案は見送られた。名前の枠の置き場、遅延解放・再利用は別の利用条件での比較材料になった。 [改訂5の設計書](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/163928becabca127e859aaf6784faddc48e6517f/docs/handoff/SCENE_LIFETIME_DESIGN.md) ・ [初版へのレビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/310#issuecomment-7864244047) ・ [#318 後の比較](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/310#issuecomment-7932239538)

## #315　寿命判断を Unity から分けるモデル

- **対象と方法。** 2026-12-20〜21、比較基準 `d7278224`、記録の最終版 `159c1646e49e1765d21471512f165a06e97cb95a`。個体の段と事実を独立した中核が持ち、進行の効果を一つずつ配信する案を Python で探索した。最終記録では構成と撤去順の組み合わせ30件、hook の待ち15例、契約例11件、検出した変異32件。探索には世代・操作の上限がある。Unity と製品の C# 実行はこの記録の対象外。
- **初版の限界。** 規則どうしの整合性だけでは現行契約との不一致を検出できなかった。レビューの10指摘を受け、必須の子と走査順、途中で取り消した PreLoad の回収、生成と解放の二つの例外、親の個体を照合する合流、孫の PreLoad、同じ撤去に属する兄弟の相互待ちをモデルや契約例に加えた。別の反例として、状態通知中に `Dispose` しても未配信の段が始まる事象が [#316 の K1a の C# 試作](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/316#issuecomment-7887453013) で再現され、その後 [#315 の議論](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/315#issuecomment-7887457218) に報告された。固定版 `159c1646` のモデルは報告より前のため、この反例を収録していない。
- **見限りの訂正。** 戻らない hook の待ち手に結果を返す時点と、hook の完了後に資源を片付ける時点を分けた。動き続ける hook が触る祖先の資源を先に破棄する案は見送り。C# 中核への反映は後続の検証を参照する。 [設計書 §14](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/159c1646e49e1765d21471512f165a06e97cb95a/docs/handoff/SCENE_SYSTEM_ARCHITECTURE_STUDY.md#L917) ・ [モデル・実行手順・出力](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/tree/159c1646e49e1765d21471512f165a06e97cb95a/tools/Research/SceneKernelModel) ・ [初版レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/315#pullrequestreview-6429063204) ・ [見限り案の訂正](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/315#issuecomment-7899386324)

## 製品への継承と再検討条件

| 当時の問い | 後続で確認した範囲 |
| --- | --- |
| 既知の停止と他 Scene への波及 | [#312](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/312) が新 Remove の6組を修正し、旧入口の5組も同じ head で収束を観測した。[#311](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/311) は解放失敗が他 Scene の Update 活性化を止める経路を修正。 |
| 中核に寿命判断を集められるか | [#316](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/316)・[#318](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/318) で C# の試作と比較。[#321](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/321) で見限りを中核へ。[#325](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/325) の仮配線は部分判定で、唯一の寿命判断にできるかは未判定だった。[#367](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/367) の本配線で SceneKernel が製品の寿命判断を受け持ち、旧 Director の手順を撤去した。 |
| 解放の失敗と戻らない hook | [#382](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/382) の `RetryRelease` は実体解放の失敗をやり直す。戻らない hook の見限りの公開方法と遷移側の扱いは、別途判断する論点として残った。 |
| SS-5 の残りと実体の出し入れ | [#385](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/385) が Scene 実体の供給と返却を分け、Runtime で親定義の循環を検出するようにした。 |

本配線で採用した契約変更の範囲、保留した K4 と見限りの公開面は [照合時点の program §9](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/a1f3d498726f5464758ee4820bffaed011b82efc/docs/handoff/SCENE_SYSTEM_PROGRAM.md#L343) に記録されている。待ちの組み合わせ、同名の世代管理、後始末の順序を変える時は、最小反例ごとに元の例外、要求と撤去の決着、効果の開始順、実体の返却回数を分けて観測する。[C# 中核の検査](../../tools/SceneKernelOfflineTests/README.md) の探索結果と、製品の配線や Unity 実体の結果をそれぞれ確認する。
