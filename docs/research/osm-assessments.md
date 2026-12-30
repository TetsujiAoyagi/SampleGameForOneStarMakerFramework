# OSM のアーキテクチャ評価と台帳の検証

歴史記録（Assessment・Spike）。調査は 2026-12-12〜24。後続の照合は 2026-12-30 の [develop `a1f3d498`](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/commit/a1f3d498726f5464758ee4820bffaed011b82efc) が基準です。現行の製品契約は [Architecture](../../unity/Assets/Docs/Architecture/) と [UpdateSystem の現状仕様](../updater/UPDATER_CURRENT_SPEC.md) にあります。[研究索引](README.md)

## 当時の問いと観測

| 元の評価と対象版 | 問い・方法 | 残す知見 |
| --- | --- | --- |
| [#282](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/282)、2026-12-12、[`d6c991a4`](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/commit/d6c991a410b2d16723586ae15db056f13694a079) | 寿命の木、Ready、一方向依存で、複雑な Game を載せられるかをコードと文書から評価した。Unity・DebugStudio は未実行。 | Scene の操作の終端を公開契約で受け取れず、Game が独自に追跡していた。本文は `AddScene`／`UnloadScene` が操作と個体に結び付いた終端を返す口を提案した。Game の機能を一つ通して境界の負荷を測る問いも残した。 |
| [#327](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/327)、2026-12-23、[`86be49c9`](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/commit/86be49c9664f449b3e9977cbd10fdeef3e7bb2e8) | 外部事例を比較し、故障時に資産・UI・Update の台帳が閉じるかを調べた。資産の返却、層の二重実行、Update と Start の例外、半径の受理は .NET 8 で限定再現。UI の退場、Bind の破棄、終了通知は静読。 | 明示返却と scope の回収が同じ取得を二度減らした。Update 中に前順の層を新設すると、走査中の層が同一フレームに二度動いた。故障を入れた後に別の所有者・要素が生きていることまで観測する。 |
| [#329](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/329)、2026-12-23〜24、[`4bfbe8e6`](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/commit/4bfbe8e66b7722c5d5301355c0b716dfaf7fb375) と比較用 [#265](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/265) の `dcf53376` | 生成した操作列で資産と Update の実コードの一部を小さな期待モデルと照合し、反例を縮めた。Driver の順序は写し。Unity は未実行。 | 資産と Update の結果は下の表と反例を参照。取得と返却の対応、実行中の層の登録、失敗後も別の要素が動くかを個別に確かめた。 |

### #329 の操作群別の結果

`AssetRegistry` の違反列数。各操作群につき20,000列を実行した。

| 比較した実装 | scope 所有を先に明示返却 | 返却済みを再返却 | 両方 |
| --- | ---: | ---: | ---: |
| 当時の実装 | 592 | 3,041 | 2,879 |
| owner の有無だけを見る変更 | 0 | 459 | 553 |
| 取得1回に返却を結ぶ素描 | 0 | 0 | 0 |

当時の実装では、Bind で取得して明示返却し、同じ key を Manual で取得した後に Bind 先を破棄すると、後の取得が消えた。owner の有無を見る変更で残った反例は、Manual で取得して返却し、同じ key を Manual で再取得した後、最初の取得をもう一度返す順だった。

Update は各操作群につき10,000列。#265 の試作で Update・LateUpdate の例外による停止は2,860列から0列になった。`UpdateCoordinator` の層の新設による二重実行2,680列、Start 失敗による停止または登録残り5,446列は変わらなかった。件数は生成条件に依存し、0列の結果は今回の探索範囲を表す。

## 判断が変わったところ

- #282 の補足提言は、要求の進行と結果、個体の寿命、複数操作を束ねる遷移を独立した契約として扱い、Scene 操作に独立した Phase A を設ける案を出した。元の評価は操作の終端を既存計画で検討する案だった。改訂1では ContentResolution の参照を「3ファイルに using 5行」と訂正し、SceneDirector への downcast が終端購読と距離用 backend 生成の両方に使われると補った。操作の公開契約と、残る具象依存は別々に評価する。 [改訂1](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/227386f3dfc1b7db21b5edfd490f2272194313a3/docs/handoff/ARCHITECTURE_EVALUATION.md) ・ [補足提言](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/282#issuecomment-7645970083) ・ [反例と訂正](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/282#issuecomment-7661848897)
- #327 は資産と層の二重実行を先に挙げた。独立レビューは製品からの到達しやすさと常時契約を基準に、managed Tick の例外隔離を先に推した。再現の取り直しで、同じ順で ID が序数で前の層でも二重実行が起きること、資産の二重返却は公開 API の問題だが当時の SampleGame でその引き金を確認していないことを補った。 [評価本文](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/8fc515769646d2c9b42ad427b7b83eab47083fe9/docs/handoff/OSM_COMPARATIVE_REVIEW.md) ・ [独立レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/327#pullrequestreview-6480803234) ・ [再現コードと出力](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/327#issuecomment-7995728761)
- #329 は契約の負債を先に置き、無人 runner を費用と効果の観測が無い段階で後ろに移した。別セッションによる出力の照合は台帳の探索が対象。総合評価の集計は当時の版と調査範囲に限定される。 [総合評価](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/438bb47319222ae2e8584e8d35eb4ebfba860e97/docs/handoff/OSM_ASSESSMENT.md) ・ [台帳の研究 §4](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/438bb47319222ae2e8584e8d35eb4ebfba860e97/docs/handoff/OSM_LEDGER_GUARANTEES.md#L87) ・ [実行手順と出力](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/329#issuecomment-7997790431) ・ [再現コード](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/329#issuecomment-7997791540)

## 後続での扱い

| 観測・提案 | 照合した版での行き先 |
| --- | --- |
| Scene の要求・個体・撤去・遷移を分ける | #289 の program から [#293](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/293)・[#302](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/302)・[#306](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/306)・[#308](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/308) へ。旧入口は [#357](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/357) で削除。中核の比較は [Scene の寿命研究](scene-lifetime.md) を参照。 |
| `AssetRegistry` の二重返却、Bind の破棄後の取得 | [#330](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/330) は [#355](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/355) で取得単位に結び直した。Bind と遅い Scene ロードの寿命は [#359](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/359) が [#335](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/335)・[#338](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/338) を受けた。 |
| `UpdateCoordinator` の層の新設時の二重実行と callback の例外 | [#331](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/331) は [#352](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/352) で層の走査を修正。managed Tick の隔離は [#396](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/396) が継承（照合時は未マージ）。Start 後の登録残りと起動要求の喪失は [#332](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/332) と [#333](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/333)（照合時はいずれも Open）。 |
| `UICommon` の ViewOut 後始末、終了の Cancel、`StreamingPolicySettings` の NaN／無限大 | [#353](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/353)、[#354](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/354)、[#350](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/350) がそれぞれ修正。 [#334](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/334)・[#336](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/336)・[#337](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/337) に元の問題と再現範囲がある。#336・#337 は照合時 GitHub 上では Open。 |
| グラフを跨ぐ循環 | [#385](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/385) が Runtime の最初の Add で循環を拒否。Editor で Generate 時に診断し出力を保護する提案は [#264](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/264)（照合時は未マージの Draft）。 |

#265 の `UpdaterDriver` の `finally` は、native／apply の例外時にもフレーム末尾の処理を進める別案として残る。#396 の対象は managed callback の隔離。この案を再検討する時は、複数段で失敗した場合に第一原因を保てることと、未処理の apply がある時に構造変更を確定する条件を決める。 [#265 のレビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/265#issuecomment-7608435303)

評価の全体順位は未判断の提案として残す。Game の縦断実証を再検討する時は、初見の担当者が機能を一つ足し、親の撤去・遅れて届く応答・同名での再入を通して、Framework の迂回、別の所有者の生存、二重付与や残留登録を確認する。無人 runner や Runtime 分割の再評価は、検証費用や境界の維持費用に具体的な変化が出た時に行う。
