# OneStarMaker の研究記録

OSM の調査で再利用する価値がある評価、反例、実験結果、設計判断を主題ごとにたどるための索引です。現行の契約は [Architecture](../../unity/Assets/Docs/Architecture/) と各領域の現状仕様で確認してください。文書の位置づけは [文書方針](../README.md) にあります。

| 主題 | 種類と時期 | 元の調査 | 何をたどれるか |
| --- | --- | --- | --- |
| [OSM のアーキテクチャ評価と台帳の検証](osm-assessments.md) | Assessment・Spike、2026年12月 | #282、#327、#329 | Scene の要求と個体の寿命、資産と Update の再現、評価者間の優先順位の違い、修正と未解決事項の行き先 |
| [Scene の寿命研究と SceneKernel への継承](scene-lifetime.md) | Research・Spike・Decision、2026-12-17〜22 | #309、#310、#315 | 保留を外す試作の反証、一つの後始末への設計の変遷、Python から製品の C# 中核への継承 |
| [契約の横断監査で見つかった反例](contract-audit.md) | Assessment、2026-12-31 | #410 | 再入・途中の失敗・後始末で公開契約が破れる 19 件、製品 code での引き金の有無、既知の Issue と計画案への行き先 |
| [AI が開発を引き継ぐための記録と独立検証](ai-development-comparison.md) | Research・Assessment、2027-01-02 | #309、#367、#411、#422 と外部 3 事例 | Omniweft の検証原本、Trace2D の不採用理由、NeverEndingQuest の盲検レビューと、OSM で第三者が確かめられる範囲 |

## 探し方

型名、症状、元 PR 番号でこのディレクトリを検索できます。各記録は当時の対象版・観測と、その後どこへ継承されたかを示します。昔の結果を新しい判断に使うときは、比較先の commit と後続の修正を確認してください。

~~~powershell
rg -n 'OnStabled|AssetRegistry|#309' docs/research
~~~

## 記録を追加するとき

一つの問いは既存の主題に追記するか、短い記録にして索引へ一行足します。Assessment は対象版の評価、Research は技術調査、Spike は試作や実験、Decision は採否と判断理由です。複数の種類を含む場合は観測と採否を別々に記録します。

研究日、対象 commit、問い、方法、結果、反例と限界を、判断に必要な範囲で記録します。採否は採用・部分採用・見送り・未判断を区別し、決定や後続の PR／Issue にリンクします。生データと手順は元の PR のコメントや固定 commit を優先し、結論が訂正された場合は理由と経緯を残します。
