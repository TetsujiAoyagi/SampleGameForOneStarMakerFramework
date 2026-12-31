# AssetManagement から計測・更新への依存を外す（Phase A 初稿）

本文の印: **[確認]** は固定 base のコードで確かめた事実、**[試行]** はリポジトリ外の写しで試した結果、**[前提]** は PR 402 が未凍結なので変わり得る前提、**[推測]** は確かめていない見込み。

## 0. メタデータ

- type: `slice`
- status: `A`（A0/A1 初稿。A2 未実施、未凍結）
- branch: `claude/project-thread-bcoctw`（Draft PR で共有）。PR base: `develop`
- implementation base commit: 8ff9a8fe105f24da636689591a10b290bef15d7d
- implementation head commit: 未固定
- A3 凍結記録: `未凍結`
- risk: `high`（依存の向き、起動時の配線、計測の契約に触れる）
- owner: root（依頼者）
- created: 2026-12-31。expires: 2027-02-28 または置換 revision
- harvest to: Architecture 27（依存の境界）、28（計測の発行元）、04（起動の配線）、`unity/Assets/README.md`（フォルダ一覧）
- Phase A snapshot / Phase B result / evidence bundle / C' blind bundle: 未生成
- 上位計画: [独立化 program](ASSET_BUILDSYSTEM_INDEPENDENCE.md)。起点は [PR 402](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/402) の [BUILDSYSTEM_STANDALONE_ENTRY revision 6 §4 段 0](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/d2371e5c7d41d581acad95cbe490b4c4972f0619/docs/handoff/BUILDSYSTEM_STANDALONE_ENTRY.md)（以下「402 の計画」）
- 引継ぎ票: 次は Phase A の A2（目的、代替構成、アーキテクチャの 3 件）。全節を読む。Unity の権限は不要。停止規則は、A2・A3 と owner の凍結の前に Phase B に入らないこと。目的レビューには §1 の目的と利用者の原文だけを渡す

## 1. 目的と対象外（A0）

- 目的: AssetManagement を OneStarMaker の他の部分なしで使えるようにする妨げのうち、計測と更新への依存を取り除く。OneStarMaker で使う時に今取れている計測は失わない。
- 利用者: AssetManagement だけを自分の Unity プロジェクトに入れたい開発者と、OneStarMaker の計測を読んでロードや保持の問題を調べる開発者

### 現況

「U-A」は AssetManagement を単独で使う形。ソース集合は `Runtime/AssetManagement`、`Runtime/AssetDescriptions`、`Runtime/AssetBuildContracts` の `.cs` 42 件。

**[確認]** 集合の中の全ての名前を C# の構文・意味解析（Roslyn）で解決し、宣言が集合の外の OSM のソースにある物を列挙した。該当は次の 4 件だけで、`UNITY_EDITOR` と `OSM_SCENE_LOAD_WIDTH_MEASUREMENT` の有無で変わらない。Unity と UniTask の DLL は渡していないので、これはコンパイル合格の証拠ではない。

| ファイル（`Runtime/AssetManagement/` 以下） | 参照する集合外の型 | 用途 |
|---|---|---|
| `AssetManagement.ContentDirectory.cs`（186・191・200・202・255 行） | `AppTelemetry`、`LoadProbeTelemetry` と `Point` | 計測の有無の判断、開始・終了時刻、test 用の時計 |
| `Internal/ContentSceneLoadProbe.cs`（全体） | 上の 3 つ、`LoadProbeFields`、`TelemetryStartType`、`UnitySessionCorrelationContext` | Scene の load 1 件の区間を測り、行を発行する |
| `AssetRetentionTelemetry.cs`（全体） | `AppTelemetry`、`AssetRetentionFields`、`TelemetryRecord` ほか計 7 型 | 保持数の写しを計測の行にする |
| `AssetRetentionSampler.cs`（全体） | `IUpdateElement`、`UpdateFrameContext`、`UpdateCoordinator`、`UpdateSystemRuntime`、`TelemetryLevel` | LateUpdate で保持数を採る |

**[確認]** 接続する側の現状。

- 保持数の sampler は `FrameworkServiceSet.RegisterAssetRetention` が作る。呼ぶのは `AbstractApplicationInitializer` の 483 行で、`SceneDirector` を結んだ後、最初の Scene より前。
- Scene の load の計測は、AssetManagement が自分で `AppTelemetry` を読んで始める。区間の途中の印は `IContentDirectoryBackend.LoadSceneAsync` の引数で `ContentDirectorySession`（連携部分）へ渡す。
- 製品で `AssetManagement` を作るのは `AbstractApplicationInitializer` の 274 行だけ。
- `ContentDirectorySession` の `using OneStarMaker.Runtime.Telemetry` は、型を使っていない。
- 保持数の写し（`AssetRetentionSnapshot`、`DirectoryRetention`、`CaptureRetention`）は集合の外を参照しない。

### 制約と対象外

制約は、Game → Framework の一方向、asmdef 参照を足さない、`SceneState` と Update の順序を変えない、既存の計測の名前・欄・stage の文字列を変えない、であること。

対象外: asmdef の分割、AssetManagement 単独プロジェクトでの実証、BuildSystem の公開入力（X6a）、登録層の分離、計測項目の追加や改善、Addressables の load の計測。

- UC ごとの利用者の入力: `なし`。単独では計測の設定が要らず、OSM では起動処理が今の `telemetry:level` に従って自動で接続する。

### PR 402 との関係と順序

402 の計画は revision 6 で順序を改めた（未凍結なので **[前提]**）。

- X6a は入力と逆引きだけを扱い、U-A を使わない。本スライスは X6a と**並行できる**。U-A の P 検査（Unity 同梱のコンパイラで集合だけをコンパイルする検査）は本スライスが担当する。
- 手順 C（C1 起動、C2 登録、C3 asmdef）の**開始前に本スライスを完了する**。
- C の開始前に、両方を統合した base で、U-A と U-B の P、U-A の public 経路、併用時の非退行を再確認する。実施する担当は 402 の計画に書かれていない。本書では、本スライスと X6a のうち後から入る側が行う案とする。U-A の public 経路の証拠に使う既存 test（公開 API だけを使う物）の列挙は未実施で、A3 までに行う。

**[確認]** 固定 base でも、X6a が触る Materialization の一般部分と Selection の 29 ファイルは `OneStarMaker.Runtime` の型を 1 つも参照せず、本スライスが変えるファイルとも重ならない。並行できるという判断と合う。

| [前提] | 変わった時の影響 |
|---|---|
| U-A の集合は上の 3 フォルダ | 検査の集合と AC1 を直す |
| 本スライスは X6a と並行し、C1 の前に完了する（402 の計画 §4） | 位置づけと統合後の再確認の時期が変わる。§2 の条件は不変 |
| C1 が起動処理を、C2 が AssetManagement と登録層の接続を作り直す | 受け取る側を渡す位置は C1 で、`LoadSceneAsync` の観測の引数は C2 で変わり得る。それぞれが AC4 の test ごと引き継ぐ |
| base は `8ff9a8fe` | 402 か他のスライスが先に入れば、base を更新して上の列挙をやり直す |

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: AssetManagement を計測と更新の型から切り離し、OSM で使う時の計測を今と同じに保てるか。

### 進める最低条件

**不変条件**

- **I1 単独の集合は、計測・更新を含む OSM の他の部分を参照しない。** 崩れる経路: 条件付きコンパイルの中の参照。`using` なしでも親の namespace から解決される参照（文字列検索では漏れる）。検査に OSM 全体の DLL を渡すこと。集合からファイルを外して通すこと。
- **I2 OSM で使う時、計測が欠けず、意味も変わらない。** 崩れる経路: 起動での接続漏れ（未接続は正常な状態なので黙って欠ける）。終了時刻を gate の返却後に採ること。Off の間に時計や連番を使うこと。区間の途中で Off になった行の扱い。
- **I3 計測が load の結果と資源の寿命を変えない。** 崩れる経路: 終了時の計測の例外で gate を返さないこと。sampler が AssetManagement の解放後に動くこと。

探索した境界は、U-A の 42 ファイル、その 4 ファイルの全呼出元、起動と終了の処理、関係する test。未確認は、Unity の実コンパイル、DebugStudio 側の読み手への影響（行の形は変えないので影響なしと **[推測]**）。

**成立条件**

- **S1** 計測を接続しない AssetManagement で、Content Directory の Scene を load・再取得・取消・close できる。
- **S2** OSM の起動で、Scene の load と保持数の両方の計測が自動で接続される。

### 受け入れ条件

| AC | 条件 | 検証する条件 |
|---|---|---|
| AC1 | U-A の全ファイルが、Unity 同梱のコンパイラで OSM の DLL なしに成功する。Editor、Player、幅の測定用 Player の 3 つの define で行う。不合格例: OSM の型の参照を 1 つ `#if UNITY_EDITOR` 内に戻すと Editor の検査が失敗する | I1 |
| AC2 | Scene の load の 4 つの終わり方（Completed、AlreadyLoaded、Canceled、Failed）で、行の数・名前・stage・成否・待ちと native の区間が変更前の test の期待と一致する。Off では時計を読まず、連番も進めない | I2 |
| AC3 | 保持数の採取の間隔、Off からの復帰、再発行、明細の行が変更前の test の期待と一致し、Dispose の後は採らない | I2、I3 |
| AC4 | 起動処理が作った AssetManagement で Scene を load すると `ContentSceneLoad` が 1 行出る。サービス集合に登録した sampler から `AssetRetention` が出る。不合格例: 接続を 1 行消しても他の test が全て通る状態 | I2、S2 |
| AC5 | 計測を接続しない場合、計測が Summary でも `ContentSceneLoad` は 0 行で、load・AlreadyLoaded・取消・close の結果と native の呼出数が、接続した場合と同じ | S1、I3 |
| AC6 | 終了の通知は gate を返す前、行の発行は返した後。終了の通知が例外を投げても gate は返り、次の load が始まる | I2、I3 |
| AC7 | 実際の Editor Play で `ContentSceneLoad` と `AssetRetention` が保存され、起動処理からの接続が通しで動く | S2 |
| AC8 | asmdef と friend の差分が 0。公開 API の差分が 0。`Runtime/AssetTelemetry` を参照するのは Bootstrap だけ | I1 |

### ここでは答えない問い

| 問い | 所有 |
|---|---|
| 単独の asmdef と、越える internal の扱い | asmdef 分割スライス（402 の計画の C3、**[前提]**） |
| 別プロジェクトで AssetManagement を単独で使えるか | program §5.2 段階 4 |
| BuildSystem の公開入力 | X6a |

### 分割・判定・停止

- **スライス分割: しない。** 保持数の移動と Scene の計測の切り離しは別に失敗し得るが、答える問いは同じで、片方だけでは AC1 が通らない。Phase B の commit は 2 つに分け、先に保持数、次に Scene の計測とする。
- 判定: AC1〜AC8 が全て成立すれば GO、1 つでも欠ければ NO-GO。
- 停止規則: 最低条件を満たし、致命的な反証がなければ終了する。計測の削除、呼出箇所の除外、検査の集合の縮小で通さない。
- A3 後の例外承認: `なし`。決定記録: `なし`。

### 依頼者の決定（2026-12-31）

**単独の利用者に、計測を受け取る口は公開しない。** 口の interface、結果の enum、受け取る側を渡す constructor は internal のままにする。402 の計画の「U-A 単独と併用時の観測を確認」は、単独では計測なしで動くこと、併用では今と同じ計測が出ることとして確かめる（AC5、AC2〜AC4）。公開が要るようになれば、公開 API と互換の契約を伴うので別スライスで扱う。

### 未決事項（凍結前に依頼者が決める）

- **AC7 の実機 2 本の実行と時間の上限。** §5 の費用の欄。

## 3. 責務マップ

パスは `unity/Assets/OneStarMaker/Scripts/Runtime/` から。行数は現在 → 見込みで、見込みは **[試行]** の値に説明の comment を足した幅。

| ファイル | 責務と変更理由 | 所有・依存 | 行数 |
|---|---|---|---|
| 新規 `AssetManagement/Internal/IContentSceneLoadObserver.cs` | Scene の load の区間を外へ知らせる口。結果の enum を含む。load の区間が変わる時だけ変わる | 依存なし。internal | 0 → 約 40 |
| `AssetManagement/AssetManagement.cs` | 受け取る側を constructor で 1 度だけ受け、保持する | App。口だけに依存 | 598 → 約 607 |
| `AssetManagement/AssetManagement.ContentDirectory.cs` | 区間の各点で口を呼ぶ。時刻・stage の文字列・計測の有無を知らない。test 用の時計の入口は消す | 同上 | 301 → 約 283 |
| `AssetManagement/Internal/IContentDirectoryBackend.cs` | 引数の型を probe から口へ替える | 同上 | 76（同じ） |
| 新規 `AssetTelemetry/ContentSceneLoadObserver.cs` | 計測が有効な時だけ load 1 件の計測を始める。時計を受け取れる | App。AssetManagement の口、Foundation、Runtime.Telemetry | 0 → 約 35 |
| 移動 `AssetTelemetry/ContentSceneLoadProbe.cs` | 1 件の区間を持ち、gate の返却後に行を発行する。結果を今の stage の文字列に写す | load 1 件 | 74 → 約 85 |
| 移動 `AssetTelemetry/AssetRetentionSampler.cs` | 採取の間隔と Update への登録。中身は変えない | `FrameworkServiceSet` が所有 | 95（同じ） |
| 移動 `AssetTelemetry/AssetRetentionTelemetry.cs` | 写しを計測の行にする。中身は変えない | 状態なし | 72（同じ） |
| `BuildContent/ContentDirectorySession.cs` | 引数の型の変更と、使っていない `using` の削除だけ | 連携部分 | 1 行減 |
| `Bootstrap/AbstractApplicationInitializer.cs` | 274 行の生成で受け取る側を渡す | 配線 | 1 行変更 |
| `Bootstrap/FrameworkServiceSet.cs` | 参照先の namespace だけ | 配線 | 同じ |

### 置き場所と接続の選択

- **新しいフォルダ `Runtime/AssetTelemetry/` に置く。** AssetManagement と計測・更新の両方を知る部分で、依存の向きが他のどのフォルダとも違う。`Runtime/Telemetry` に置くと、既に `Telemetry` を参照している `UpdateSystem` との間に循環ができる。`Bootstrap` に置くと、起動の順序と計測の変換という別の変更理由が混ざる。
- **受け取る側は constructor で渡す。** 後から差す setter は、load の途中の差替えや接続前の load という順序の問題を作る。static の登録は、複数の AssetManagement と Play の再開で持ち主が曖昧になる。
- **`ContentDirectorySession` から計測を渡す案は採らない。** 接続漏れは起きにくいが、gate の待ちは AssetManagement の区間であり、連携部分に OSM の計測への依存を固定してしまう。
- **口は load の事実だけを知らせる。** 開始、gate の取得、native の開始と終わり、gate を返す直前、返した後の結果。`null` は「計測しない」。
- 口の実装は例外を投げない契約とする。現行の実装も発行の例外を中で止めている。今の `finally` で gate を返す形は残す。
- `AssetManagement.cs` は 500 行を超えているが、増えるのは field と constructor だけで新しい責務は無いので分割しない。
- 移動は `.meta` ごと行う。型は internal で、シリアライズされない。

**[試行]** 上の形をリポジトリ外の写しに作り、同じ解析をかけた。U-A から集合外の OSM の型への参照は 3 つの define で 0 件になり、`AssetTelemetry` を参照するのは `Bootstrap` の 2 ファイルだけだった。変更前と比べて、解析の誤りの種類は増えていない（Unity と UniTask が無いための誤りは前後とも残る）。test は動かしていない。

## 4. 実装計画

1. 保持数の 2 ファイルを移し、`FrameworkServiceSet` と test の参照を直す。
2. 口を加え、probe を移し、AssetManagement・連携・起動処理を切り替える。
3. test と、計測の位置を固定する表を直す。
4. Architecture 04・27・28 と `unity/Assets/README.md` の該当箇所を直す。

- Phase A へ戻す条件: 上の表に無い依存・公開 API・asmdef の変更が要る。計測の欄か stage を変えないと成り立たない。5 件目の集合外参照が見つかる。
- 対象外の維持: 触るのは §3 と §5 のファイルだけ。計測の改善は別に送る。

## 5. テストとレビュー計画

### 条件とテスト

| AC | 検査 |
|---|---|
| AC1 | P 検査。Unity 6000.6.9f1 同梱の `csc` に U-A の全 `.cs` と、Unity・UniTask・Addressables・ResourceManager だけを渡す。集合の全ファイル、参照、define、終了コード、診断を保存する。402 の計画 §5 の P と同じ条件にする **[前提]** |
| AC2 | `ContentDirectorySessionTests` の `SceneLoadProbeSeparatesQueueAppendAndNative`、`SceneLoadProbeReportsEachEndOnce`、`SceneLoadProbeFailureDoesNotHoldTheGate`、`SceneLoadProbeOffIsSilentAndSummaryNeedsNoVerbose`。時計の渡し方だけを constructor 経由に変え、assert は変えない |
| AC3 | `AssetRetentionTests` の 3 件。`using` だけを変える |
| AC4 | 新規 `BeforeSceneLoadServiceStagingTests.StartupConnectsSceneLoadTelemetry` と `FrameworkServiceSetTests.RegisteredRetentionSamplerPublishes` |
| AC5・6 | 新規 `Tests/AssetManagement/ContentSceneLoadObserverTests.cs`（約 200 行）。`UnobservedLoadsMatchObservedLoads`、`EndIsObservedBeforeGateRelease`、`EndFailureReleasesGate`。gate の空きは、通知の中から次の load を始めて native が始まるかで見る |
| AC7 | 下の実機 |
| AC8 | `git diff` と asmdef・friend・公開宣言の照合。`SceneTelemetryAssemblyBoundaryTests.AssemblyIsInsideGuardedBuilders` |

`SceneTelemetryAssemblyBoundaryTests` は計測の呼出の位置と回数を手書きの表で固定している。`ContentSceneLoadProbe` の行を新しい member 名に直し、`ContentSceneLoadObserver` を走査の対象に加える。今は AssetManagement 本体にある計測の呼出が走査の外なので、範囲は広がる。行の削除で通さない。

### 実行

- 差し戻し中の起点 filter: `AssetRetentionTests|SceneLoadProbe|ContentSceneLoadObserverTests|SceneTelemetryAssemblyBoundaryTests|BeforeSceneLoadServiceStagingTests|FrameworkServiceSetTests`
- 判定必須テスト: 上に、変える型を使う `ContentSceneLoadWidthTests|ContentDirectorySessionTests|SealedAssetBackendTests|SceneVariantForwardingTests` を加えた限定 run。描画あり。XML に表の test が全て `Passed` で在ること。
- offline .NET の証拠: `なし`。
- 誤った実装の patch（限定 filter は名指しの test）:

| patch | AC | 赤になる test |
|---|---|---|
| 起動処理が受け取る側を渡さない | AC4 | `StartupConnectsSceneLoadTelemetry` |
| 終了の通知を gate の返却後に移す | AC6 | `EndIsObservedBeforeGateRelease` |
| 計測の有無を見ずに計測を始める | AC2 | `SceneLoadProbeOffIsSilentAndSummaryNeedsNoVerbose` |
| AlreadyLoaded を Completed として出す | AC2 | `SceneLoadProbeReportsEachEndOnce` |

- 全回帰ゲート: `流さない`。変える型は internal で、使う test を検索で列挙できる。
- 機械検査: `contract-audit`、`docs-audit`。

### 実機（AC7）

| 項目 | 内容 |
|---|---|
| 担当・環境 | Windows の実行担当。Unity 6000.6.9f1、描画あり、他の Unity が動いていない専用時間 |
| 操作 | `tools/Harness/scene-load-probes.ps1` と `tools/Harness/s94d-asset-retention.ps1 -SmokeOnly` を固定 head で各 1 回 |
| 観測と合否 | 前者は保存行に今回の session の `ContentSceneLoad` があり、Completed の行に待ちと native の区間がある。後者は `AssetRetention` の Summary が 1 件以上ある。両方とも Editor が正常終了 |
| 証拠 | scenario の出力一式。既存の Artifact Storage で渡す |
| 疎通 | 前者の経路は PR #345、後者は S-9-4d で使われた実績がある。今の head では未確認で、初回確認は Phase C |

**[確認]** 前者の script は `ContentSceneLoad` を取り出すが、その有無を合否に使わない（`s94a-streaming-stats.ps1` の `Wait-LoadProbeWindow` は別の 3 種類の行を待つ）。そのため、判定の担当が保存行を直接読む。

Phase B の後の動作確認も同じ 2 本で行う。実行担当を使えなければ `未実施` と記録し、判定 C で取る。

- 15 分以上の実行: 実機 2 本、限定 run、patch 4 本。所要の実績を未取得なので上限は書けない。A3 までに Windows 担当の実績から上限を入れ、owner の承認を得る。
- 高コスト証拠: 実機 2 本。期待値は Architecture 28 の契約から導き、実装の出力から作らない。
- 照合 script: `なし`。人間の判断が要る条件: `なし`。

### 担当と独立性

- A0/A1: Claude Code（Anthropic）。A2 は別 session で 3 件。独立レビューと証拠の監査は未関与の session を予約する。同じ系列を使う場合は共通の盲点があり得ると記録する。

### 5.1 A2 の独立レビューと A3 の採否

未実施。A2 で特に確かめる点: I1〜I3 を破る別の経路、constructor で渡す選択、`AssetTelemetry` という置き場所、402 の計画の C1・C2 で口が二度手間にならないか、統合後の再確認を後から入る側が行う案。

## 6. Phase B 実装結果

未着手

### 動作確認

未着手

## 7. Phase C

未着手

### 全回帰ゲート

- 状態: 流さない

## 8. Phase C'

- 状態: 独立レビュー 未実施、証拠の監査 未実施

## 9. Phase D

未着手
