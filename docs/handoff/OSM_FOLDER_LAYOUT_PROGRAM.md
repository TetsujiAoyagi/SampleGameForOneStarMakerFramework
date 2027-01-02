# OSM のフォルダ整理計画

**描画環境の 2 ファイル、Update の共有定数、DebugSocket の生成物の 3 か所（F1〜F3）は揃え終えた（PR #418）。** 残りのうち BuildSystem と重なる領域は、BuildSystem の各段の中で、形を決めた直後に動かす（§3）。

## 0. 状態と引継ぎ

- type: `program` / status: `A0` revision 3。revision 1 は 2026-12-31 に owner が全体計画として採用・凍結した。revision 2 は 2027-01-01 の owner の方針（F1〜F3 をまとめる、F4 は BuildSystem の計画を待つ）を反映した版で、同じ日に F1〜F3 の個別計画と一緒に owner が凍結した（PR #418）。revision 3 は 2027-01-02 の owner の相談を受けて、F4・F5・F7 と AssetManagement を BuildSystem の各段の中へ入れる版（§3）で、同じ日に BuildSystem の C1 の計画と一緒に owner が凍結した（PR #433）。
- PR #406 の計画レビューで受けた 5 件を反映し、`1a8d92df` で未解決の指摘がないことを確認した。各スライスの受け入れ条件は個別の A3 で凍結する。
- branch: `codex/osm-folder-plan` / owner: root / risk: normal（文書）。実装のリスクは各スライスで判定する。
- implementation base commit: `9fee36b1414902e6c3f7938e3dd4804e21183139`
- implementation head commit: 未固定
- expires: 2027-02-28 または置換版・各スライスへの引継ぎ時。実装期限とは別に見直す。
- harvest to: 実施後の配置規則は [Architecture 27 章](../../unity/Assets/Docs/Architecture/27-folder-structure.md)、依存図は [Assets README](../../unity/Assets/README.md)。個別の移動表は着手時の HANDOFF へ。解決・置換時は Phase D の保存・引渡し確認後に整理する。
- F1〜F3 は [PR #418](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/418) で完了し、個別の HANDOFF は harvest の後に削除した。BuildSystem の C1 に割り当てた 5 file も [PR #433](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/433) で移し終えた（§3）。F4 以降は未着手。F4・F5・F7 と AssetManagement は BuildSystem の各段の計画担当が §3 の割り当てで受け、F6 だけが単独のスライスとして残る。未決事項はなし。計画の確認に Unity 操作や追加権限は不要。証拠の取得はローカル担当。

## 1. 何を探しやすくするか

- 目的は、公開契約の利用者と実装の保守者が、変更する場所と一緒に確認する範囲を予測できるようにすること。
- 利用者は OSM の機能を使うゲーム開発者と、OSM 本体・生成器・検査を変更する開発者。ゲーム側の操作や設定の追加はない。
- 問いは、現行の assembly と挙動を保ち、どの移動から独立にレビューできるか。調査対象は [OneStarMaker/Scripts](../../unity/Assets/OneStarMaker/Scripts) 配下の追跡済み C# 630 ファイル。以下のパスは同ディレクトリからの相対。ファイル名は表では原則 `.cs` を省く。
- 判断軸は変更理由、依存、所有者・寿命、テスト方法、公開範囲。例えば生成物と手書きでは、変更者も検査方法も違う。件数は調査のきっかけに限る。
- `Abstractions/` には利用側と共有する契約と値、`Implements/` にはその具体実装と専用の補助型を置く。既存の `Api/` はそのまま使う。機能の違いが大きい所は機能名で分ける。型名の先頭が I でも実装専用なら実装のそばに残す。

## 2. 揃え終えた 3 か所（F1〜F3）

F1〜F3 は 1 つの PR（#418）にまとめ、移動ごとに commit を分けた。変更の理由が同じ（配置の規則に合わせる）で、レビュー・Unity の確認・マージを 1 回で済ませるためである。配置の規則は [27 章 §2.1](../../unity/Assets/Docs/Architecture/27-folder-structure.md) に書いた。

| 順・状態 | 起点 | 移動したもの | 判断の理由と同時に直した所 |
|---|---|---|---|
| F1 完了 | `Runtime/Rendering/Environments/` | `internal/RenderEnvironmentValidator` → `Implements/`、直下の `RenderEnvironmentState` → `Abstractions/` | 検証は [RenderEnvironment](../../unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Environments/Implements/RenderEnvironment.cs) が呼び、値は [IRenderEnvironmentSink.Apply](../../unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Environments/Abstractions/IRenderEnvironmentSink.cs) が受け取る。空になった小文字の `internal/` を閉じた。具象への返却を持つ `RenderEnvironmentLease` は直下に残した。 |
| F2 完了 | `Runtime/UpdateSystem/` | `Layers/UpdateLayerIds` → `Api/` | 共有定数の namespace は既に `UpdateSystem.Api`。単独の `Layers/` を閉じ、[InputSystemOfflineTests.csproj](../../tools/InputSystemOfflineTests/InputSystemOfflineTests.csproj) の Compile パスも更新した。Foundation 側の Layers、登録用 Adapters、実行側 Hosting は別責務。 |
| F3 完了 | `Foundation/DebugSocket/` | 自動生成の印が付く 24 件だけを新設の `Generated/` へ | 直下 30 件のうち手書きの Mapping 2 件、Options、Protocol、UnitySessionAttributes、UnitySessionCorrelationContext は残した。生成設定の変更とファイル移動を同じ commit にした。 |

F3 は [meta.yaml](../../protocol/debugsocket/meta.yaml) の Unity 向け `output_dir` だけを変更し、namespace とスキーマは変えていない。[ログ用の個別出力](../../protocol/debugsocket/envelopes/log_envelope_v1.yaml) と DebugStudio 側の出力先は維持した。生成物を移す時は、次の 2 点を別々に確認する。

- コミット漏れを再生成で補わないよう、移動後の commit を clean checkout し、最初に `./tools/protocol-codegen/generate.sh --check` を通す。`--check` は本文の一致、不足、新しい出力先の余剰を見るので、`--check` なしの再生成は条件にしない（生成器は LF で書き、`git status` に改行だけの変更が出る）。移動前の 24 件との一致は §5 の差分（R100）で見る。
- 旧出力先の直下に生成物が残っていないこと。生成器の余剰ファイル検査は設定した出力先の直下だけを見るので、`--check` では分からない。§5 の 3 の差分で、24 組が全て R100 であることから確かめる。

## 3. 新設するなら責務ごとに

**F4・F5・F7 と §4 の AssetManagement は、BuildSystem の各段の中に入れる**（2027-01-02 に改めた。それまでは「段が終わった後に別に行う」だった）。先に動かすと動かし直しになるので、形を決める段より前には動かさない。後に回すと、同じ file のレビュー・Unity の確認・マージをもう 1 回行う事になる。段の中では、形を決める commit の後の、移動だけの commit にする。§5 の条件はそのまま使う。

| 段（[BuildSystem の計画](BUILDSYSTEM_STANDALONE_ENTRY.md) §4） | 一緒に動かす物 | この段に入れる理由 |
|---|---|---|
| C1（完了、PR #433） | OSM 固有の起動構成 5 file を `Runtime/Bootstrap/ContentDirectory/` へ（規則は [27 章 §2.2](../../unity/Assets/Docs/Architecture/27-folder-structure.md#22-依存の向き参照してよい方向--下向き)） | 起動の持ち主を作る場所と同じ。`BuildContent` に OSM の設定を読む型が残らなくなった |
| C3 | F4、`Runtime/AssetManagement`、F7 の `Overlay/` | どの assembly に入れるかを決める段。`Overlay/` は B が終わって形が決まった |
| D | F5 | Play との接続を作る段。`PlayEntryHost` の扱いが決まる |
| E の後 | F7 の `Publishing/` | E が `ContentUnitRelease` の経路を扱う |

下の配置案は、その段の計画を作る時の構成で作り直す。移動で段の判定が遅れるなら、移動の commit だけを外して後に回せる。相手の計画が置換・中止された時は、この割り当てを見直す。F6 はこの割り当てに入らない。直下の全ファイルを一度に分類せず、表の左から一群ずつ扱う。既存 PR の変更範囲は各着手時に確認し、同じファイルだけ順番をずらす。

| 候補・推奨度 | 起点と配置案 | 理由・着手条件 |
|---|---|---|
| F4 高 | `Runtime/BuildContent/Distribution/` 直下 41 件から、まず `Cache/`、次に `Acquisition/`、`Origins/`、`Installation/` | 容量・保持方針、取得の試行、供給元、設置と検証では失敗時の確認先が異なる。C3 の中。 |
| F5 高 | `Editor/Play/` 直下 48 件から、まず `UI/` と `Cache/`、次に `Acquisition/` と `Hosting/` | 表示、保持、取得、ゲーム側との接点を個別に追える。既存の `Player/` と入口 `PlayEntry` を保つ。D の中。 |
| F6 中 | `Runtime/InputSystem/` の入口 `InputManager` は直下。値・設定は `Abstractions/`、デバイス読取は `Devices/`、フレーム確定は `Publication/` | 入力機器と公開時点を別々に検証できる。上記 csproj の 13 件と [offline-test-matrix.json](../../tools/offline-test-matrix.json) の直下指定を同時に見直し、配下の変更がテスト選択から漏れないことを確認する。 |
| F7 中 | `Editor/Build/Content/` の `ContentTransportPublisher`、`ContentUnitPublisher`、`ContentPublishPolicy`、`ContentPublishReports`、`ContentUnitRelease`、`ContentOriginHeadWriter` は `Publishing/`、`ContentOverlay*` は `Overlay/` | 配布先への公開と部分上書きの選択を分ける。公開判定の共通化は PR #421 で済んだ。`Overlay/` は C3 の中、`Publishing/` は E の後。 |

**F4 の最初の単位** は `ContentCache*.cs` 14 件と `ContentEvictionPolicy`、`ContentRetentionRecords`、`ContentRetentionTypes` の計 17 件。`ContentCacheStore` の partial をまとめて動かす。取得には `ContentAcquisition`、`ContentAcquisitionRules`、`ContentAcquisitionTypes` と、同じ型を分担する `ContentUnitAcquisition`、`ContentUnitIndexSearch` を含める。供給元には `ContentOrigin`、`IndexedContentOrigin`、`ContentArtifactSource` など、設置には `ContentInstaller`、`ContentStaging*`、`InstalledRevision*` を置く。複数が読む manifest や索引はひとまず直下に残す。

**F5 の最初の単位** は `PlayEntryWindow`、`PlayStateGameView`、`PlayStateReader`、`PlayStateRows`、`PlayStateView`。Cache は `CacheWindowController`、`CacheWindowPanel`、`PlayEntryCacheSession`、`ContentRetentionHost` を一緒に扱う。続いて `ContentAcquire*` と `ContentUnitAcquireStep`、`PlayEntryHost*` と `PlayEntryPlayerDefinition`、`PlayHostAccess` をそれぞれまとめる。入口の制御や Overlay は、残りの責務を確認した上で再判定する。

## 4. Implements を足す所と、これ以上分けない所

| 場所・推奨度 | 提案と理由 |
|---|---|
| `Runtime/AssetManagement` 高・調整後 | C3 の中（§3）。`IAssetManagement` を既存の `Abstractions/` へ。`AssetManagement` 本体と 4 つの partial を `Implements/` へ。差し替えの口と実装（`IAssetBackend`、`IContentDirectoryBackend`、`IAdoptedSceneSource`、`AddressableBackend`、`SealedAssetBackend`）は `Internal/Backends/` に寄せ、Registry と Acquisition は Internal に残す。起動用 bridge は動かさない。 |
| `Runtime/SceneSystem` 中・調整後 | `IScenes`、問い合わせ・生成の interface、`SceneEvent`、`SceneLoadProgress` 等は `Abstractions/`、`SceneDirector` の 4 ファイルは `Implements/` が候補。`Kernel/`、`KernelHost/`、`Transitions/`、`Diagnostics/` は維持。`SceneLifetime.cs` と中の型 `SceneInstance` の名前合わせは別件。検査が位置を固定する `SceneState.cs` と状態変更を所有する `SceneLifecycleManager` は動かさない。 |
| `Runtime/DebugSocketServices` 中 | ゲーム側と共有する `IDebugCommandDispatcher` は新設の `Abstractions/` へ、実装 4 件（Catalog、FrameworkFirst、MainThread、Null）は既存の `Commands/` へ。純粋な `Runtime/DebugCommands` とは分ける。 |
| `Editor/SceneGraph` 中 | `Service/SceneGraphPasteService` と `ViewModel/SceneGraphClipboard` は変更理由が貼り付け操作で一致するので新設の `Clipboard/` への集約候補。 |
| 追加分割・低 | `CameraSystem/Cinemachine` は専用依存を隔離できるので 1 ファイルでも残す。`Rendering/Vfx/Implements/IVfxTimeSource` は内部の差し替え口。`SoundSystem`、`UISystem/Behaviors`、`ContentResolution/Core` は今のまとまりを維持する。横断的な Helpers や全機能共通の Implements は作らない。 |

## 5. 個別の移動を終えてよい条件

1. **移動前**に旧→新の表、所属 asmdef・asmref、GUID、参照元、対象のテストを記録する。大文字小文字を無視しても衝突せず、フォルダと `.cs.meta` を含め [path 予算](../../tools/path-budget.json) 内に収める。未対応の nullable など本文変更が要るファイルは切り離す。
2. **移動の単位**は `.cs` と元の `.cs.meta` の組。新設フォルダには固有の `.meta` を付け、空になるフォルダの `.meta` は参照がないと確認して一緒に消す。`git mv` の後も disk に残る空のフォルダは、Unity を開く前に消す（残すと新しい GUID の `.meta` が作られうる）。既存 GUID の再発行、名前空間・可視性・API・依存の変更、Editor と Runtime 間の移動、ゲーム側の変更は対象外。Game → Framework と DependOnAll の配線を保つ。
3. **差分**は `git diff --name-status --find-renames=100%` で移動前後の commit を比較する。対象の C# とその meta が全て R100、元 GUID が移動先に一つだけ、所属 assembly が同一であることを照合する。R100 の件数だけでなく、空になるフォルダの `.meta` の `D`、新設フォルダの `.meta` の `A`、path を直した設定の `M` まで、出る行を全部列挙する。Scene、Prefab、既存の設定 asset に差分が出たら止める。
4. **パス利用者**を `git grep` で調べる。現行の文書、生成設定、テストの Compile・選択規則、CI、監査に旧パスを残さない。過去の記録は書き換えない。移動先だけを変更した場合も対象テストが選ばれることを確かめる。
5. **検証**は docs-audit、contract-audit、対象の offline テストと Unity での再取込・コンパイル、対象領域の限定テストを各計画で具体化する。F1 は描画環境の取得・適用・返却、F2 は入力順序、F3 は `--check` による生成物と YAML の一致を重点にする。全回帰は本計画では指定しない。
6. **停止と復旧**。本文や assembly を変える必要が出たらその群を止め、別の設計課題に送る。参照欠落・GUID 不一致・テスト選択漏れがあれば未完了。戻す時は当該群の移動・meta・参照更新を一緒に戻す。条件を満たした群はそこで閉じ、隣の領域へ広げない。
