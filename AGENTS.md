# AGENTS.md

Unity フレームワーク **OneStarMaker (OSM)** と、その検証用サンプルゲームのリポジトリ。

OSM は、複雑なゲームを載せても Scene / 寿命 / UI / Service / ロードまで一緒に複雑化しないための、境界・寿命・依存の契約を実装とドキュメントの両方で公開する。詳細は `docs/GOALS_AND_STRENGTHS.md`。

**このファイルは常時必要な地図と事故防止の契約だけを置く。** 作業手順は末尾の「作業別の追加指示」から共通 Skill を読むこと。解釈に迷った場合、この常時契約を `unity/Assets/Docs/Architecture/` の個別文書より優先する。

## 構成

- `unity/Assets/OneStarMaker/`: フレームワーク本体
- `unity/Assets/SampleGame/`: 検証用ゲーム
- `tools/DebugStudio/`: 外部デバッグツール（.NET 8）
- `unity/Assets/Docs/Architecture/`、`docs/`: 公開設計ドキュメント

Unity の正しいバージョンは `unity/ProjectSettings/ProjectVersion.txt` にある（現在は 6000.6.9f1）。

## 常時守る契約

- **依存は Game → Framework の一方向。** フレームワーク内と SampleGame 内に循環を作らず、全体配線は `DependOnAll` に集約する。正確な依存図は `unity/Assets/README.md`。asmdef 参照の追加は設計判断なので勝手に行わない。
- **アセットは `IAssetManagement` 経由。** `AssetOwner`（`App` / `Manual` / `Scene(id)` / `Bind(go)`）で寿命スコープを宣言する。
- **`SceneState` は既存の14値を減らさず、並べ替えない。** enum 順序は整数比較のガードに使われる。追加するなら、既存14値のどれが不足するかを先に HANDOFF に書く。状態変更は `SceneLifecycleManager` が所有する。
- **公開 API のログ抽象は `ILogger<T>`。** `ZLogger*` 型を公開面へ出さず、実装詳細に留める。
- **Update は `UpdateSystemRuntime` に登録する。** 1 フレームの順序は `ActivatePendingRegistrations` → `RunUpdate` → `RunLateUpdate` → `ApplyMainThreadChanges` → `ApplyStructuralChanges`。
- **1つの `UpdateSystem` の例外で、他のシステムの `Tick` を止めない。**
- **Editor コードを Runtime アセンブリに置かない。** `UnityEditor` 依存は Editor 用 asmdef に隔離する。
- **Unity側のC#で `record` を使わない。** `OneStarMaker.Runtime` にだけ `internal` な `IsExternalInit` polyfill があるが、他の asmdef からは利用できない。Unity側では一律に禁止し、`tools/DebugStudio` の .NET 8 コードには適用しない。
- **新規または編集する Unity側の `.cs` は先頭に `#nullable enable` を置く。** 既存ファイルからも外さない。未対応の既存ファイルは残っており、一括整備は別スライスとする。
- **path は `tools/path-budget.json` の予算に従う。** Unity 同梱の Mono は長い path を開けないので、repo 相対 path の長さと checkout のルートの長さを予算で制限する。数値と vendor の例外はその file だけにあり、contract-audit の検査 9 と `run-tests.ps1` の起動前検査が判定する。置き場所は指定しない。詳細は `tools/Harness/README.md`。
- **Unity の偽 null を忘れない。** 破棄されうる `UnityEngine.Object` に `?.` / `??` / `is null` / `ReferenceEquals` を使わず、`== null` / `!= null` で判定する。
- **Unity Editor の運用:** Editor 操作やUnityテスト・Buildを計画・実行する作業では、着手前に [osm-unity-editor](.agents/skills/osm-unity-editor/SKILL.md) を読む。
- **テストで `Task.Delay` / `Thread.Sleep` を使わない。** 待機はシグナル等へのリアクティブな待機にするか、時間を注入して進める。
- **既知の VFX Inconclusive:** owner は `-nographics` の `GraphicsDeviceType.Null` による既知の VFX 25 件の Inconclusive をスライスを跨いで受容済み。同じ結果の再承認を求めない。実結果は Inconclusive と記録し、他の失敗・欠測・異なる結果は別に判定する。VFX の検証を免除するものではなく、作業や凍結条件で VFX の検証が必要なら graphics を有効にした環境で必要なテストを実行し、結果を記録する。古い HANDOFF の個別確認指示より、この owner 決定を優先する。
- **既知のUnity native終了stall:** Unityテスト実行前、または終了stallの調査前に [Harness READMEの停止規則](tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) を読む。
- **参照 0 を削除理由にしない。** 未使用 API は意図的な先行宣言やフェーズ外の場合があり、置き換え残骸と確認できたものだけが削除候補になる。
- **ツールの往復を減らす。** 前の結果を見て次を決める必要が無い操作は、失敗したらそこで止まる 1 本のコマンドかスクリプトにまとめる。互いの結果に依存しない読み取り・検索は 1 回にまとめて並列で出す。必要な検証・承認・変わりうる状態の再確認は省かない。根拠は [導入理由の実測記録](.agents/skills/osm-workflow/references/workflow-rationale.md#セッションを切る理由--コストはここで決まる)。
- **Artifact Storageの通常操作:** 対象作業では [事前承認](tools/Artifacts/README.md#エージェント操作の事前承認) と [レビュー証拠の保存・配布](.agents/skills/osm-workflow/references/review-evidence.md#保存先とリモートへの配布) を必読とする。
- **PR の base は `develop`。** `main` は既定ブランチとして使わない。
- **`cursor-agent` CLI は Grok 系モデルでのみ使う。** 他系列（Claude / GPT / Gemini / Composer など）を `--model` に指定しない。既定モデルは変わりうるので、推論起動では必ず Grok 系を明示する。Grok が不適な用途では cursor-agent を使わず別の経路を取る。この契約を機械で強制する仕組みは、各自のエージェント設定（git 管理外）へ置く。

## 作業別の追加指示

以下に該当する作業では、着手前に対応する `SKILL.md` を全文読む。

- 計画、HANDOFF、実装、レビュー、独立監査、テスト、ドキュメント、ブランチ、PR:
  `.agents/skills/osm-workflow/SKILL.md`
- Unity Scene、Prefab、SceneResource、Addressables、AuthoredRoot、WorldCell を Editor 経由で操作:
  `.agents/skills/osm-unity-editor/SKILL.md`
- Unity CLI 自体の一般操作:
  `.agents/skills/unity-cli/SKILL.md`
  - このリポジトリでは `osm-unity-editor` の制約を優先する。

Skill を自動検出しないエージェントも、上記パスを直接読んで同じ指示に従う。
