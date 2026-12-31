# AssetManagement から計測・更新への依存を外す（Phase A 統合案）

本文の印: **[確認]** は固定 base のコードで確かめた事実、**[試行]** はリポジトリ外の写しで試した結果、**[前提]** は PR 402 が未凍結なので変わり得る前提、**[推測]** は確かめていない見込み。

## 0. メタデータ

- type: `slice`
- status: `D`（判定 C が GO、証拠の監査が PASS）
- branch: `claude/project-thread-bcoctw`（Draft PR で共有）。PR base: `develop`
- implementation base commit: 7c2f6422ac0570d7c5b429b7337d430efc9fb53d（revision 2 までは `8ff9a8fe105f24da636689591a10b290bef15d7d`。§5.1 の A2 はその base で行った。間に `develop` へ入った変更は、§3 の変更対象のファイルと、§1 の X6a の 29 ファイルのどれにも触れない）
- implementation head commit: 24ec5c0dedbe150d1386ecfd9ef8ad6371d28244
- A3 凍結記録: owner が 2026-12-31 に revision 4 を凍結した。対象は commit `da33944de424e39101005ce4a0e8e28f40949c4b` の本文。根拠は、進行役の session での owner の明示の承認。承認は、§5 の実行（実機 2 本、限定 run、patch 7 本）の時間の上限の合計 90 分を含む
- risk: `high`（依存の向き、起動時の配線、計測の契約に触れる）
- owner: root（依頼者）
- created: 2026-12-31。expires: 2027-02-28 または置換 revision
- harvest to: Architecture 27（依存の境界）、28（計測の発行元）、04（起動の配線）、`unity/Assets/README.md`（フォルダ一覧）
- Phase A snapshot / Phase B result / evidence bundle / C' blind bundle: 未生成
- 上位計画: [独立化 program](ASSET_BUILDSYSTEM_INDEPENDENCE.md)。起点は [PR 402](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/402) の [BUILDSYSTEM_STANDALONE_ENTRY revision 6 §4 段 0](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/d2371e5c7d41d581acad95cbe490b4c4972f0619/docs/handoff/BUILDSYSTEM_STANDALONE_ENTRY.md)（以下「402 の計画」）
- 引継ぎ票: 次の担当は判定 C（新しい session）。発見 C と独立レビューは阻害の指摘 0 件で収束した（§7、§8）。動作確認は対象なし。対象は implementation head で、限定 run・patch 7 本・P 検査・実機 2 本を §5 のとおり取る。停止規則は、実機 2 本を判定 C より前に流さないこと、合計 90 分を超えるなら起動の前に owner の承認を取ること。引き渡さない物は、Phase B の T1 の生の結果（手元の `TestResults/`。判定の証拠にしない）
- 進行役の票（1 つの session が Phase C からマージの後始末までを取りまとめる場合）:
  - **順序:** 発見 C と独立レビュー（並行）→ 阻害の指摘は B へ戻し、指摘した担当が差分だけを確かめる → 判定 C → 証拠の監査 → Phase D。各担当は新しい session か subagent で、進行役は兼ねない。実装・判定・監査は互いに別の担当にする。
  - **独立レビューと証拠の監査の入力:** §7、PR、外部実装レビューの所見を渡さない。独立レビューには、凍結した本文（`da33944d`）、§6、base から implementation head までの差分を渡す。
  - **判定 C:** §5 の「実行」と「実機」のとおり。実機 2 本と patch の run は、他の Unity が動いていない時に 1 本ずつ流す。証拠の task ID は `am-telemetry-boundary`。取得案内は未生成で、判定 C の担当が作る。
  - **PR の状態ブロックと push:** 進行役だけが行う。記録 commit ごとに `引き継ぐ commit` を直す。
  - **マージの条件:** 2 つのレビューに未解決の阻害の指摘が無い、判定 C が GO、証拠の監査が PASS、最終 head の CI が緑（[工程](../../.agents/skills/osm-workflow/references/flow.md#全回帰ゲート) の定義）。全回帰は流さない。
  - **owner へ返す時:** 凍結した条件の意味か合否を変える必要がある、§3・§4 に無い依存・公開 API・asmdef・計測項目の変更が要る、実行の合計が 90 分を超える。凍結の範囲内の修正と取り直しは、返さずに進める。
  - **Phase D で本書を消す前に:** harvest 先は上の行。文書 4 つには B で反映済みなので、判定の結果で変わる所だけ直す。[独立化 program](ASSET_BUILDSYSTEM_INDEPENDENCE.md) の §2.3 は本書へリンクしているので、結論を本文に移してリンクを外す。PR 402 側の読み替え（§1「PR 402 との関係と順序」）は、402 の本文を変えずに owner への報告に入れる。
  - **後始末:** このスライスの作業 branch と worktree（B で作った 1 つと、判定・監査で作った物）、証拠の task の終了。証拠の保存と取得を確かめてから消す。他の worktree と branch には触れない。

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

- 保持数の sampler は `FrameworkServiceSet.RegisterAssetRetention` が作る。呼ぶのは `AbstractApplicationInitializer` の 483 行で、`SceneDirector` を結んだ後、`SceneDirector` が扱う最初の Scene より前。Content Directory の起動では、UICommon の Scene をこれより先（390 行）に読む。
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
- C の開始前に、両方を統合した base で、U-A と U-B の P、U-A の public 経路、併用時の非退行を再確認する。実施する担当は 402 の計画に書かれていない。本書では、本スライスと X6a のうち後から入る側が行う案とする。**[確認]** 公開 API だけで AssetManagement の load から解放までを通す既存 test は見つからない（`Tests/AssetManagement` は internal の constructor に偽の backend を渡し、Content Directory の test は internal の `InstallContentDirectory` を使う）。そこで C の開始前は、internal の口を通る既存 test で非退行を見る。公開 API だけの経路の証拠は、単独の test assembly を作る C3 で初めて取る。402 の計画は C の開始前に「U-A の public 経路」の再確認を求めているので、この読み替えを 402 側の本文にも反映する必要がある（未反映）。

**[確認]** 固定 base でも、X6a が触る 29 ファイル（Selection の `.cs` 全 23 件と、Materialization のうち `AssetDatabaseGateway`、`AssetDependencySnapshotBuilder`、`BuildDependencySnapshot`、`BuildMaterializationAbsence`、`BuildMaterializationIssue`、`BuildMaterializationSnapshot`）は `OneStarMaker.Runtime` の型を 1 つも参照せず、本スライスが変えるファイルとも重ならない。並行できるという判断と合う。

| [前提] | 変わった時の影響 |
|---|---|
| U-A の集合は上の 3 フォルダ | 検査の集合と AC1 を直す |
| 本スライスは X6a と並行し、C1 の前に完了する（402 の計画 §4） | 位置づけと統合後の再確認の時期が変わる。§2 の条件は不変 |
| C1 が起動処理を、C2 が AssetManagement と登録層の接続を作り直す | 受け取る側を渡す位置は C1 で、`LoadSceneAsync` の観測の引数は C2 で変わり得る。それぞれが AC4 の test ごと引き継ぐ |
| base は `7c2f6422` | 402 か他のスライスが先に入れば、base を更新して上の列挙をやり直す（PR 403 が入った時は、P 検査の失敗が同じ 4 ファイルであることで確かめた） |

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: AssetManagement を計測と更新の型から切り離し、OSM で使う時の計測を今と同じに保てるか。

### 進める最低条件

**不変条件**

- **I1 単独の集合は、計測・更新を含む OSM の他の部分を参照しない。** 崩れる経路: 条件付きコンパイルの中の参照。`using` なしでも親の namespace から解決される参照（文字列検索では漏れる）。検査に OSM 全体の DLL を渡すこと。集合からファイルを外して通すこと。
- **I2 OSM で使う時、計測が欠けず、意味も変わらない。** 崩れる経路: 起動での接続漏れ（未接続は正常な状態なので黙って欠ける）。UICommon の load より後に接続すること。`LoadSceneAsync` の引数の型を port だけ変え、`ContentDirectorySession` が古い型のまま残ること（port の既定実装が観測を捨て、native の区間だけが黙って欠ける）。終了時刻を gate の返却後に採ること。Off の間に時計や連番を使うこと。区間の途中で Off になった行の扱い。
- **I3 計測が load の結果と資源の寿命を変えない。** 崩れる経路: どの通知の例外も load の結果に届くこと。例えば native の成功後の通知が投げると、読み終えた Scene の token を返す所が無くなり、後の close が `ResourcesInUse` で失敗する。終了の通知が投げると、台帳に入った Scene の handle が呼出側に届かない。gate を返さないこと。sampler が AssetManagement の解放後に動くこと。

探索した境界は、U-A の 42 ファイル、その 4 ファイルの全呼出元、起動と終了の処理、関係する test。未確認は、Unity の実コンパイル、DebugStudio 側の読み手への影響（行の形は変えないので影響なしと **[推測]**）。

**成立条件**

- **S1** 計測を接続しない AssetManagement で、Content Directory の Scene を load・再取得・取消・close できる。
- **S2** OSM の起動で、Scene の load と保持数の両方の計測が自動で接続される。

### 受け入れ条件

| AC | 条件 | 検証する条件 |
|---|---|---|
| AC1 | U-A の 3 フォルダの全 `.cs` が、Unity 同梱のコンパイラで OSM の DLL なしに成功する。Editor、Player、幅の測定用 Player の 3 つの define で行う。検査の script は tracked にし、誰でも再実行できる。不合格例: OSM の型の参照を 1 つ `#if UNITY_EDITOR` 内に戻すと、Player は成功し Editor は失敗する | I1 |
| AC2 | Scene の load の 4 つの終わり方（Completed、AlreadyLoaded、Canceled、Failed）で、行の数・名前・stage・成否・待ちと native の区間が変更前の test の期待と一致する。Off では時計を読まず、連番も進めない。開始から終了までの観測点で 1 度でも Off なら、Summary に戻して終えても 0 行。Off で始めて途中で Summary にしても 0 行 | I2 |
| AC3 | 保持数の採取の間隔、Off からの復帰、再発行、明細の行が変更前の test の期待と一致し、Dispose の後は採らない | I2、I3 |
| AC4 | 起動処理が作った AssetManagement で Scene を load すると `ContentSceneLoad` が 1 行出る。サービス集合に登録した sampler から `AssetRetention` が出る。起動処理の差分は受け取る側を渡す生成の 1 箇所だけで、保持数の登録（482・483 行）とその位置は変えない。登録が起動で実際に通ることは AC7 が見る。不合格例: Scene の load の接続を消しても test が全て通る状態 | I2、S2 |
| AC5 | 計測を接続しない場合、計測が Summary でも `ContentSceneLoad` は 0 行で警告も出ず、load・AlreadyLoaded・取消・close の結果と native の呼出数が、接続した場合と同じ | S1、I3 |
| AC6 | (a) 終了の通知 `Ended` は gate を返す前、完了の通知 `Completed` と行の発行は返した後。所要は `Ended` の時点の値で、その後に時計が進んでも変わらない。(b) 6 つの呼出（開始、gate の取得、native の開始、native の終わり、`Ended`、`Completed`）のどれが例外を投げても、load の結果・元の例外・台帳・close の結果は、投げない場合と同じ。合格例: 投げても 1 本目は handle を返し、2 本目が始まり、close も成功する。不合格例: 2 本目は始まるが、1 本目が通知の例外で終わる | I2、I3 |
| AC7 | 実際の Editor Play で `ContentSceneLoad` と `AssetRetention` が保存され、起動処理からの接続が通しで動く。今回の session に `ContentSceneLoad` の Completed が 1 行以上あり、その**全行**に待ち・native の開始・native の所要がある（値の 0 は認める） | S2 |
| AC8 | asmdef と friend の差分が 0。公開 API の差分が 0。`Scripts/Runtime` の製品コードの中で `Runtime/AssetTelemetry` の型を参照するのは Bootstrap だけ（test の参照は数えない） | I1 |

### ここでは答えない問い

| 問い | 所有 |
|---|---|
| 単独の asmdef と、越える internal の扱い（本スライスの口が 1 件加わる）、公開 API だけを使う単独の test | asmdef 分割スライス（402 の計画の C3、**[前提]**） |
| 別プロジェクトで AssetManagement を単独で使えるか | program §5.2 段階 4 |
| BuildSystem の公開入力 | X6a |

### 分割・判定・停止

- **スライス分割: しない。** 保持数の移動と Scene の計測の切り離しは別に失敗し得るが、答える問いは同じで、片方だけでは AC1 が通らない。Phase B の commit は 2 つに分け、先に保持数、次に Scene の計測とする。
- 判定: AC1〜AC8 が全て成立すれば GO、1 つでも欠ければ NO-GO。
- 停止規則: 最低条件を満たし、致命的な反証がなければ終了する。計測の削除、呼出箇所の除外、検査の集合の縮小で通さない。
- A3 後の例外承認: `なし`。決定記録: `なし`。

### 依頼者の決定（2026-12-31）

**単独の利用者に、計測を受け取る口は公開しない。** 口の interface、結果の enum、受け取る側を渡す constructor は internal のままにする。402 の計画の「U-A 単独と併用時の観測を確認」は、単独では計測なしで動くこと、併用では今と同じ計測が出ることとして確かめる（AC5、AC2〜AC4）。公開が要るようになれば、公開 API と互換の契約を伴うので別スライスで扱う。

この決定の範囲では、単独の利用者は Scene の load の計測も保持数も見られない（`CaptureRetention` も internal のまま）。C3 で asmdef を分けると、口は `IContentDirectoryBackend` と同じく「越える internal」になる。

### 本スライスで言えること・残る危険

- 言えるのは、同じ asmdef の中のフォルダの集合が型として閉じることまで。「AssetManagement を単独で使える」とは言わない。それは C3 と program §5.2 段階 4 が示す。
- C3 までは Unity のコンパイルが I1 の退行を止めない。P 検査の script を tracked にし、同じファイルを触る C1・C2 の判定でも実行することで検出する。CI には Unity が無いので、次の P 検査までの間の退行は検出されない。

### 未決事項

なし。実機 2 本の実行と時間の上限（合計 90 分）は、凍結で承認された（§0）。

## 3. 責務マップ

パスは `unity/Assets/OneStarMaker/Scripts/Runtime/` から。行数は現在 → 見込みで、見込みは **[試行]** の値に説明の comment を足した幅。

| ファイル | 責務と変更理由 | 所有・依存 | 行数 |
|---|---|---|---|
| 新規 `AssetManagement/Internal/IContentSceneLoadObserver.cs` | 区間を外へ知らせる口。下の 2 つの interface と結果の enum。load の区間が変わる時だけ変わる | 依存なし。internal | 0 → 約 45 |
| 新規 `AssetManagement/Internal/GuardedContentSceneLoadObservation.cs` | 観測の例外を load に届かせない包み。例外を `Debug.LogException` で 1 度だけ出し、その load の観測をやめる | load 1 件。口だけに依存 | 0 → 約 60 |
| `AssetManagement/AssetManagement.cs` | 受け取る側を constructor で 1 度だけ受け、保持する | App。口だけに依存 | 598 → 約 610 |
| `AssetManagement/AssetManagement.ContentDirectory.cs` | 区間の各点で包みを呼ぶ。時刻・stage の文字列・計測の有無を知らない。test 用の時計の入口は消す | 同上 | 301 → 約 283 |
| `AssetManagement/Internal/IContentDirectoryBackend.cs` | 引数の型を probe から `IContentSceneLoadObservation?` へ替える | 同上 | 76（同じ） |
| 新規 `AssetTelemetry/ContentSceneLoadObserver.cs` | 計測が有効な時だけ load 1 件の計測を始める。時計を受け取れる | App。AssetManagement の口、Foundation、Runtime.Telemetry | 0 → 約 35 |
| 移動 `AssetTelemetry/ContentSceneLoadProbe.cs` | 1 件の区間を持ち、gate の返却後に行を発行する。結果を今の stage の文字列に写す | load 1 件 | 74 → 約 85 |
| 移動 `AssetTelemetry/AssetRetentionSampler.cs` | 採取の間隔と Update への登録。中身は変えない | `FrameworkServiceSet` が所有 | 95（同じ） |
| 移動 `AssetTelemetry/AssetRetentionTelemetry.cs` | 写しを計測の行にする。中身は変えない | 状態なし | 72（同じ） |
| `BuildContent/ContentDirectorySession.cs` | 引数の型の変更と、使っていない `using` の削除だけ | 連携部分 | 1 行減 |
| `Bootstrap/AbstractApplicationInitializer.cs` | 274 行の生成で受け取る側を渡す | 配線 | 1 行変更 |
| `Bootstrap/FrameworkServiceSet.cs` | 参照先の namespace だけ | 配線 | 同じ |
| 新規 `tools/unit-closure.ps1` | P 検査。集合・参照・define を固定し、結果を保存する。製品には入らない | 実行 1 回 | 0 → 約 120 |

test の変更（`unity/Assets/OneStarMaker/Tests/` から）:

| ファイル | 変更 | 行数 |
|---|---|---|
| `Scene/ContentDirectorySessionTests.SceneLoadProbe.cs` | 観測を渡す形へ変更。途中の Off の 1 件を追加 | 399 → 約 450 |
| `Scene/SceneTelemetryAssemblyBoundaryTests.cs` | 位置の表の更新 | 234 → 約 240 |
| `AssetManagement/AssetRetentionTests.cs` | `using` だけ | 292（同じ） |
| 新規 `AssetManagement/ContentSceneLoadObserverTests.cs` | AC5・AC6 | 0 → 約 260 |
| `Bootstrap/BeforeSceneLoadServiceStagingTests.cs` | 起動での Scene の接続の 1 件 | 585 → 約 625 |
| `Bootstrap/FrameworkServiceSetTests.cs` | 登録した sampler の発行の 1 件 | 36 → 約 75 |

### 口の形

```csharp
internal interface IContentSceneLoadObserver { IContentSceneLoadObservation? Begin(); }  // App に 1 つ。null は「この load は計測しない」
internal interface IContentSceneLoadObservation                                           // load 1 件ごと
{
    void GateAcquired();
    void NativeStarted();
    void NativeEnded();
    void Ended();                                                   // gate を返す前
    void Completed(string sceneIdentity, ContentSceneLoadOutcome outcome); // gate を返した後
}
internal enum ContentSceneLoadOutcome { Completed, AlreadyLoaded, Canceled, Failed }
```

- 複数の load が同時に gate を待つので、状態は必ず load 1 件の物が持つ。`Begin` は引数の拒否の後、gate を待つ前に呼ぶ。`LoadSceneAsync` へ渡すのは load 1 件の物（包み）で、受け取る側そのものは渡さない。
- 実装の `Begin` は load ごとに `AppTelemetry.IsEnabled` を読み、Off なら時計を読まずに `null` を返す。生成時には読まない（起動処理の 274 行は計測の水準を決める前なので）。
- 開始後に Off を 1 度でも見たら行を出さない規則、終了時の session・時刻の採り方、`LoadProbeTelemetry.Write` を通した採番は、今の `ContentSceneLoadProbe` のまま移す。
- constructor は internal の `AssetManagement(IAssetBackend backend, IAssetResidentCache? cache, IContentSceneLoadObserver? sceneLoadObserver)` を 1 つ足す。既存の 4 つは観測なしで、公開の 2 つの署名は変えない。起動処理は `new AddressableBackend()` と `null` の cache を明示して渡し、今の引数なしの constructor と同じ構成にする。

### 置き場所と接続の選択

- **新しいフォルダ `Runtime/AssetTelemetry/` に置く。** AssetManagement と計測・更新の両方を知る部分で、依存の向きが他のどのフォルダとも違う。`Runtime/Telemetry` に置くと、既に `Telemetry` を参照している `UpdateSystem` との間に循環ができる。`Bootstrap` に置くと、起動の順序と計測の変換という別の変更理由が混ざる。
- **受け取る側は constructor で渡す。** 後から差す setter は、load の途中の差替えや接続前の load という順序の問題を作る。static の登録は、複数の AssetManagement と Play の再開で持ち主が曖昧になる。
- **`ContentDirectorySession` から計測を渡す案は採らない。** 接続漏れは起きにくいが、gate の待ちは AssetManagement の区間であり、連携部分に OSM の計測への依存を固定してしまう。
- **口は load の事実だけを知らせる。** 開始、gate の取得、native の開始と終わり、gate を返す直前、返した後の結果。`null` は「計測しない」。
- **観測の例外は呼ぶ側で止める。** 口が差し替えられる境界になるので、「実装は投げない」という契約だけに頼らない。包みは `Begin` の例外も受け、その load は計測なしで続ける。連携部分にも包みを渡すので、`ContentDirectorySession` に try/catch を足さない。今の `finally` で gate を返す形は残す。
- 同じ型の partial method に実装を外から足す案は、変更は最小だが採らない。partial は assembly をまたげず、C3 で実装が外れると呼出ごと消え、コンパイルエラーなしで計測が欠ける。
- 500 行を超えるファイルは分割しない。`AssetManagement.cs` は field と constructor が増えるだけで新しい責務は無い。`ContentDirectorySession.cs`（805 行）は減る。`BeforeSceneLoadServiceStagingTests.cs` は同じ起動の fixture を使う 1 件を足すだけで、分けると fixture が重複する。
- 移動は `.meta` ごと行う。型は internal で、シリアライズされない。

**[試行]** 上の形をリポジトリ外の写しに作り、同じ解析をかけた。U-A から集合外の OSM の型への参照は 3 つの define で 0 件になり、`AssetTelemetry` を参照するのは `Bootstrap` の 2 ファイルだけだった。試行は revision 1 の形で、例外の包みは含まない。変更前と比べて、解析の誤りの種類は増えていない（Unity と UniTask が無いための誤りは前後とも残る）。test は動かしていない。

## 4. 実装計画

1. 保持数の 2 ファイルを移し、`FrameworkServiceSet` と test の参照を直す。
2. 口を加え、probe を移し、AssetManagement・連携・起動処理を切り替える。
3. test と、計測の位置を固定する表を直す。
4. `tools/unit-closure.ps1` を加える。
5. Architecture 04・27・28 と `unity/Assets/README.md` を直す。27 の AssetManagement の境界の段落には、`AssetTelemetry` を「AssetManagement と計測・更新の両方を知る部分」として足す。program の §2.3 と §3.2 は U-A の型の閉包を成立としているが、固定 base では 4 ファイルが外を参照するので、経緯と回復を記す。同書 §5.2 段階 2 の U-A の証拠にも、上の「公開 API だけの test は無い」を記す。

- Phase A へ戻す条件: 上の表に無い依存・公開 API・asmdef の変更が要る。計測の欄か stage を変えないと成り立たない。5 件目の集合外参照が見つかる。
- 対象外の維持: 触るのは §3 と §5 のファイルだけ。計測の改善は別に送る。

## 5. テストとレビュー計画

### 条件とテスト

| AC | 検査 |
|---|---|
| AC1 | P 検査（`tools/unit-closure.ps1`）。条件は表の下 |
| AC2 | `ContentDirectorySessionTests` の `SceneLoadProbeSeparatesQueueAppendAndNative`、`SceneLoadProbeReportsEachEndOnce`、`SceneLoadProbeFailureDoesNotHoldTheGate`、`SceneLoadProbeOffIsSilentAndSummaryNeedsNoVerbose` と、新規 `SceneLoadProbeInterruptedByOffWritesNothing`。変え方は表の下 |
| AC3 | `AssetRetentionTests` の 3 件。`using` だけを変える |
| AC4 | 新規 `BeforeSceneLoadServiceStagingTests.StartupConnectsSceneLoadTelemetry`（起動後に水準を Summary にし、最後に戻す）、`FrameworkServiceSetTests.RegisteredRetentionSamplerPublishes`。起動処理の差分が生成の 1 箇所だけであることは `git diff` で見る |
| AC5・6 | 新規 `Tests/AssetManagement/ContentSceneLoadObserverTests.cs` の `UnobservedLoadsMatchObservedLoads`、`EndIsObservedBeforeGateRelease`、`CompletionIsObservedAfterGateRelease`、`DurationIsFixedAtEnd`、`ObserverFailureDoesNotChangeTheLoad`（6 つの呼出 × 成功・取消・失敗） |
| AC7 | 下の実機 |
| AC8 | asmdef・friend・公開宣言は `git diff`。参照元は、`Scripts/Runtime` の全 `.cs` を namespace 名 `AssetTelemetry` と、そのフォルダの 4 つの型名で、**語の境界を付けて**検索し（`ContentSceneLoadObserver` は境界なしだと口の `IContentSceneLoadObserver` に当たり、正しい実装でも 0 件にならない）、`AssetTelemetry/` と `Bootstrap/` の外が 0 件であることを見る（同じ asmdef の中の参照なので、asmdef の差分には出ない）。計測の位置は `SceneTelemetryAssemblyBoundaryTests.AssemblyIsInsideGuardedBuilders` |

**P 検査の条件。**

- 対象は 3 フォルダの全 `.cs`。名指しの除外は設けず、実際の一覧と件数を保存する（固定 base では 42 件、口と包みの追加と 3 件の移動で 41 件）。
- コンパイラは Unity 6000.6.9f1 同梱の `csc`。`-target:library -nullable:enable`、`-langversion:9.0`、`-nostdlib+ /noconfig`。**[確認]** 9.0 は Unity 6000.6.9f1 が `OneStarMaker.Runtime` を実際にコンパイルする時の値。`unity/LangVersion.props` の 10.0 は IDE 用で、使うと Unity が拒む構文を通す。
- 参照は netstandard 2.1、`UnityEngine*.dll`、`UniTask.dll`、`UniTask.Addressables.dll`（`AddressableBackend` の `ToUniTask` が使う）、`Unity.Addressables.dll`、`Unity.ResourceManager.dll`。Editor の検査だけ `UnityEditor*.dll` を足す。`OneStarMaker.*` は渡さない（照合は DLL のファイル名で行う。checkout のフォルダ名にも同じ語が入る）。取得元は、netstandard が `Editor/Data/NetStandard/ref/2.1.0`、Unity が `Editor/Data/Managed/UnityEngine`（Player の検査も同じ）、package の 4 件が `unity/Library/ScriptAssemblies`。最後の物は Unity で一度開いた checkout にだけ在るので、無ければ script は検査せずに失敗する。
- define は Editor が `UNITY_EDITOR`、Player が無し、幅の測定用が `OSM_SCENE_LOAD_WIDTH_MEASUREMENT`。集合の中の `#if` はこの 2 つだけを見る **[確認]**。
- 全入力、コマンド、終了コード、診断を保存する。402 の計画 §5 の P と同じ条件にする **[前提]**。
- **凍結前の事前確認（2026-12-31 に実施。Windows、base は `7c2f6422` のコード）。** 使い捨ての写しで行い、写しは git に入れていない。
  - **[試行]** §3 の形（例外の包みを含む）は、3 つの define の全てで成功した。41 件、エラー 0。警告は 2 件で、どれも変更の無い `MemoryBudgetConfig.cs` の CS0649。
  - **[試行]** 負の対照として、変更前のコードは 3 つの define の全てで失敗し、エラーの出たファイルは §1 の 4 件とちょうど一致した。
  - **[試行]** 成功する形に OSM の参照を 1 つ戻すと検出する。`#if UNITY_EDITOR` の中に戻すと Editor だけが失敗し、Player は成功した（AC1 の不合格例のとおり）。`using` なしで親の namespace から解決される参照は、3 つの define の全てで失敗した。
  - **[試行]** §3 の形の `OneStarMaker.Runtime` の全体を、Unity が Editor 用に使う引数と参照でコンパイルし、エラー 0、変更前からの警告の増加 0。Player 用の引数では、変更前と同じ 1 件（`UpdateCoordinator.SetLogger`）だけが失敗した。手元に残る Foundation の参照 DLL が古いためで、Player 全体のコンパイルの証拠にはしない。test のコンパイルと実行はしていない。

**AC2 の test の変え方。** 計測は観測を渡した時だけ動くので、`new AssetManagement()` のままだと計測なしで緑になる。

- 4 件とも観測を渡して作る。行の期待値は変えない。
- `SceneLoadProbeOffIsSilent…` は 1 つの AssetManagement で load ごとに違う時計を使うので、中身を差し替えられる時計を渡す。Off の間に例外を投げる形は包みが飲み込むので使わず、読み取りの回数を数え、load の後に 0 回と確かめる。
- `SceneLoadProbeFailureDoesNotHoldTheGate` は sink が投げたことを今は確かめていない。sink の呼出が 2 回という assert を足す。
- 偽の `ProbeBackend` は時刻を渡す呼び方をしているので、引数なしの通知に変える。
- 新規の 1 件は次の 3 通りで 0 行を見る。どれも Off のまま観測点を通し、`Ended` より前に Summary へ戻す。Off のまま終える形は、印を落とした実装でも 0 行になるので使わない。
  - 待ち: gate の取得を Off で通し、偽の backend の `LoadSceneAsync` の中で Summary に戻す。
  - native: 偽の backend が Off で `NativeEnded` を呼び、直後に Summary へ戻す。
  - Off で `Begin` し、偽の backend の中で Summary にする。
- 対照として、待ちの途中で Off にし、gate の取得より前に Summary へ戻した load は、どの観測点も Off を見ないので 1 行出る（今と同じ）。

**AC6 の test の見方。** 通知の中の assert の失敗は包みが飲み込む。通知の中では値を記録するだけにし、assert は外で行い、通知が呼ばれた回数も確かめる。

- `EndIsObservedBeforeGateRelease`: `Ended` の中で**別の identity** の load を呼び、`Ended` から**戻る前に** native の開始が増えていないことを見る。1 本目の完了後に見る形は、誤った実装でも緑になるので使わない。通常の gate と、幅 1 の測定用の gate の両方で行う。
- `CompletionIsObservedAfterGateRelease`: `Completed` の中で呼んだ別の load の native が、戻る前に始まることを見る。
- `ObserverFailureDoesNotChangeTheLoad`: token の漏れを見るため、実物の `ContentDirectorySession` と偽の `IContentNativeDirectory` を使い、最後に close の成功まで見る。各組で投げた回数が 1 であることと、`LogAssert.Expect` で例外のログ 1 件を確かめる。通知に到達しない組（native の途中の取消での `NativeEnded` など）は表から外す。
- `DurationIsFixedAtEnd`: 実物の `ContentSceneLoadProbe` で、`Ended` の後に時計を進めてから `Completed` を呼び、所要が `Ended` の時点の値であることを見る。

`SceneTelemetryAssemblyBoundaryTests` は計測の呼出の位置と回数を手書きの表で固定している。`ContentSceneLoadProbe` の行を新しい member 名に直し、`ContentSceneLoadObserver` を走査の対象に加える。今は AssetManagement 本体にある計測の呼出が走査の外なので、範囲は広がる。行の削除で通さない。

### 実行

- 差し戻し中の起点 filter: `AssetRetentionTests|SceneLoadProbe|ContentSceneLoadObserverTests|SceneTelemetryAssemblyBoundaryTests|BeforeSceneLoadServiceStagingTests|FrameworkServiceSetTests`
- 判定必須テスト: 上に、変える型を使う `ContentSceneLoadWidthTests|ContentDirectorySessionTests|SealedAssetBackendTests|SceneVariantForwardingTests` を加えた限定 run。描画あり。XML に表の test が全て `Passed` で在ること。
- offline .NET の証拠: `なし`。
- 誤った実装の patch（限定 filter は名指しの test）:

| patch | AC | 赤になる test |
|---|---|---|
| 起動処理が受け取る側を渡さない | AC4 | `StartupConnectsSceneLoadTelemetry` |
| `Ended` を gate の返却後に移す | AC6 | `EndIsObservedBeforeGateRelease` |
| `Completed` を gate の返却前に移す | AC6 | `CompletionIsObservedAfterGateRelease` |
| 包みを外し、観測を直接渡す | AC6 | `ObserverFailureDoesNotChangeTheLoad` |
| 計測の有無を見ずに計測を始める | AC2 | `SceneLoadProbeOffIsSilentAndSummaryNeedsNoVerbose` |
| 途中で Off を見た印を落とす | AC2 | `SceneLoadProbeInterruptedByOffWritesNothing` |
| AlreadyLoaded を Completed として出す | AC2 | `SceneLoadProbeReportsEachEndOnce` |

- 全回帰ゲート: `流さない`。変える型は internal で、使う test を検索で列挙できる。
- 機械検査: `contract-audit`、`docs-audit`。

### 実機（AC7）

| 項目 | 内容 |
|---|---|
| 担当・環境 | Windows の実行担当。Unity 6000.6.9f1、描画あり、他の Unity が動いていない専用時間 |
| 事前条件 | 他の Unity が無い、port 5011・5012 が空いている、DebugStudio の Release build が通る、用途 `spring-planner-whitebox` の Built content が導入済み。どれも script が確かめ、欠ければ止まる |
| 操作 | 固定 head で各 1 回。`pwsh tools/Harness/scene-load-probes.ps1 -Commit <固定 head の SHA> -RunId <一意の名前>`、`pwsh tools/Harness/s94d-asset-retention.ps1 -Commit <同じ SHA> -RunId <別の名前> -SmokeOnly` |
| 観測と合否 | 前者は、保存された `scene-load-probes` の CLI の出力を読み、AC7 の `ContentSceneLoad` の条件を満たす。後者は `AssetRetention` の Summary が 1 件以上ある。両方とも Editor が正常終了 |
| 証拠 | scenario の出力一式。既存の Artifact Storage で渡す |
| 疎通 | 前者の経路は PR #345、後者は S-9-4d で使われた実績がある。今の head では未確認で、初回確認は Phase C |

**[確認]** 前者の script は `ContentSceneLoad` を取り出すが、その有無を合否に使わない（`s94a-streaming-stats.ps1` の `Wait-LoadProbeWindow` は別の 3 種類の行を待つ）。そのため、判定の担当が保存行を直接読む。

2 本は高コスト証拠なので、レビューが収束した後の判定 C で 1 回だけ取る。Phase B の後の動作確認は `対象なし`（offline の test で閉じない条件は AC7 だけで、高コスト証拠は動作確認の対象外）。

- 15 分以上の実行: 実機 2 本、限定 run、patch 7 本の計 10 回。上限は合計 90 分（実機 30 分、限定 run と patch 60 分）で、owner が A3 で承認した。根拠: PR 345 の Unity 12 回の合計約 72.6 分から全回帰の約 40.7 分を除くと、残る 11 回で約 32 分（本書は 10 回）。`scene-load-probes` の記録 2 回は、開始から最後の記録まで約 2 分と約 10 分。`s94d-asset-retention` の所要の記録は見つからず、同程度と **[推測]**。
- 高コスト証拠: 実機 2 本。期待値は Architecture 28 の契約から導き、実装の出力から作らない。
- 照合 script: `なし`。人間の判断が要る条件: `なし`。

### 担当と独立性

- A0/A1: Claude Code（Anthropic）。A2 は別 session で 3 件。独立レビューと証拠の監査は未関与の session を予約する。同じ系列を使う場合は共通の盲点があり得ると記録する。

### 5.1 A2 の独立レビューと A3 の採否

2026-12-31 に実施。入力は revision 1（commit `829424036f884f9ca38c2809e7e385f42f8f1ebe`）と当時の固定 base（`8ff9a8fe`）。3 件とも同じモデル系列の別の担当で、互いの指摘は見せていない。同じ系列なので共通の盲点があり得る。

| 担当 | 入力と sha256 |
|---|---|
| 目的 | §1 の目的と利用者の原文だけ。`47b3e0423e6a82fab95f576a58a3ad855e1d8aa1d7d8612a33c734258cfdb831` |
| 代替構成 | §1（A0）と固定 base。`51a188f40f5cae46e6e78610737eed92c75d1fa2eb50293a431986e5194a2caa` |
| アーキテクチャ | 本書の全文と固定 base。`ed133faf95c15f14311d3897e72c6c5e992377541baac60c1627d2af6a208e93` |

このほか、PR 404 に付いた通読レビュー（行コメント 5 件。正式な A2 ではない）も同じ基準で採否を決めた。目的と利用者の文言は変えていないので、目的レビューのやり直しは要らない。

**採用**

| 指摘 | 出所 | 反映 |
|---|---|---|
| 通知の例外が load の結果・台帳・close を壊す。gate の返却だけでは I3 を守れない | アーキテクチャ（凍結を阻害）、PR | I3、AC6(b)、例外の包み |
| 保持数の起動の接続を消しても test が全て緑 | アーキテクチャ（凍結を阻害） | revision 2 で IL の検査と patch を足し、revision 4 で外した（下の「revision 4」） |
| gate の返却と発行の順を見る test が無い、または assert の位置で空振りする | アーキテクチャ | AC6(a) と test の見方 |
| 途中で Off になった行の AC と test が無い | アーキテクチャ、代替構成 | AC2、新規 test、patch |
| 既存 test 1 件が計測なしで空振りし、時計も 1 度の受け渡しでは足りない | アーキテクチャ | AC2 の test の変え方 |
| P 検査の参照に `UniTask.Addressables` が無い。1 回きりで再実行できない | アーキテクチャ、PR | AC1、tracked の script、事前確認、残る危険 |
| 口の形、渡す型、Off の時の戻り値、constructor の署名が未定 | PR、アーキテクチャ | §3 口の形 |
| 実機の操作の引数・事前条件と、合否の「全行か 1 行か」が不明 | アーキテクチャ | AC7、§5 実機 |
| 責務マップに test と行数の理由、直す文書の漏れ | アーキテクチャ | §3、§4 |
| AC8 の参照元の範囲と照合の方法 | PR、アーキテクチャ | AC8 |
| UICommon の load は保持数の登録より先。引数の型の片側だけの変更で native の区間が黙って欠ける | 代替構成 | §1、I2。前者は constructor で渡すので起きず、後者は実物の `ContentDirectorySession` を使う AC2 が赤になる |
| 29 ファイルの内訳が無い | 代替構成、アーキテクチャ | §1 |
| 単独利用の完成とは言わず、残りを示す。口は C3 の internal に加わる | 目的、PR | §2 言えること・残る危険、決定の範囲 |

目的レビューの保証 10 件は、上の反映を含めて本書の条件で覆われる。作らない物 10 件のうち、本書が作る物は無い。

**不採用**

- 口を interface でなく抽象クラスと生成の delegate にする（代替構成の推奨案）。依存の向き、寿命、constructor で渡す点は本書と同じで、差は型の表し方だけ。例外の包みを同じ口の実装として挟めるので interface を保つ。
- 起動処理の生成を連携側の 1 つの関数にまとめる（代替構成）。`StartupConnectsSceneLoadTelemetry` が起動処理の実際の生成を通るので、関数を足さなくても接続漏れは赤になる。
- P 検査を `contract-audit` から呼ぶ（PR の案の片方）。CI に Unity が無い。`using` や名前の文字列検査で代える案も、親の namespace から解決される参照を見逃すので採らない。

**再レビュー。** 例外の包み、AC4・AC6、P 検査の条件はアーキテクチャの観点に影響するので、同じ担当が統合案の差分を再確認した（入力の sha256 `794aca2b102119a5568d4f4050fff246418a0a11923e9da254518bb90c71ea31`）。設計はこのままでよいとされ、test と検査の書き方に 7 件の指摘があった。**全件採用**し、本文に反映した。

| 再確認の指摘 | 反映 |
|---|---|
| 例外の包みが test の失敗も飲み込み、誤った実装で緑になる（凍結を阻害） | 読み取り回数を数える。assert は通知の外。ログは `Debug.LogException` |
| IL 検査が async の生成型を読まないと 0 件になる | `Expand` した全型・全 method を読む（IL の検査は revision 4 で外した） |
| 途中の Off の test が、戻す時点次第で逆の結果になる | 戻す時点と対照を明記 |
| 例外の test が token の漏れを見ない、到達しない組がある | 実物の session、投げた回数の確認 |
| P 検査の事前確認が参照の不足を見逃し得る | 使い捨ての写しでの成功を確認に足す |
| C の開始条件が C3 の test に依存する | C の開始前の確認を internal の口の test に限り、402 への反映が要ると明記 |
| AC8 の解析の道具が repo に無い | 型名と namespace の検索に替える |

この 7 件の反映は、設計・責務・受け入れ条件の意味を変えず、検査の書き方を定めるだけなので、同じ観点の再レビューは重ねない。revision 3 の変更（base の更新、P 検査の引数と取得元、AC8 の検索の境界、所要の見積り）も同じ理由で再レビューしない。

**revision 4（revision 3 に付いた PR の指摘 3 件の採否。2026-12-31、依頼者が了承）。** 基準は「このスライスが変える所の話か」。

| 指摘 | 採否 | 理由 |
|---|---|---|
| 高コストの AC7 を Phase B の後にも実行する計画で、費用の回数にも入っていない | **採用** | 規則では高コスト証拠は判定 C で原則 1 回。§5 実機を直した |
| 保持数の登録が `BindSceneDirector` の後、最初の Scene の前であることを検証する | **不採用** | 指摘のとおり今の検証では順序を区別できないので、「順序は AC7 が見る」という記述は消した。ただし本スライスは登録の行を変えない。起動の順序は、起動処理を作り直す C1 が扱う |
| 計測用 gate で、同じ identity の順番が返った後に `Completed` が呼ばれることも見る | **不採用** | 2 つの返却の間に通知を挟むには `MeasuredSceneLoadGate` の中を変える必要があり、本スライスはそのファイルを変えない。同 gate は 2027-02-28 までに消す測定用の物 |

あわせて、保持数の登録を起動処理の IL で数える test と、その patch 1 本を外した。守る行を本スライスが変えないため。登録が消えた時は、EditMode の test ではなく、`git diff` と AC7（`AssetRetention` の Summary が出ない）で分かる。検出が判定 C まで遅れる事は受け入れる。設計・責務・依存は変えないので、再レビューは重ねない。

## 6. Phase B 実装結果

2026-12-31。commit は計画どおり 2 つで、保持数の移動が `a1da4e09`、Scene の計測の切り離しが `cf723842`。その後の修正 1 つを足した物が implementation head。§3 の責務の配置、口の形、依存は計画のまま。

**計画との差（B 適応。契約と責務は変えない）**

- `ContentSceneLoadProbe` の時計を省く constructor は、呼ぶ所が無くなったので消した。既定の時計は `ContentSceneLoadObserver` が渡す。`SceneTelemetryAssemblyBoundaryTests` の表では、その 1 行が `ContentSceneLoadObserver` の行に替わった。
- probe の時刻を受け取る 3 つの overload も、使っていた偽の backend を引数なしの通知に変えたので消した。
- test の行数は見込みより多い（`ContentSceneLoadObserverTests` 423、`ContentDirectorySessionTests.SceneLoadProbe` 532、`BeforeSceneLoadServiceStagingTests` 642）。途中の Off の 3 通りと対照、例外の 17 組を、計画の見方で書いた分と、例外の報告自体が失敗する 5 組（`LogFailureDoesNotChangeTheLoad`。AC6(b) の範囲で足した）。

**検査（判定の証拠にはしない）**

| 検査 | 結果 |
|---|---|
| T1（§5 の判定必須テストの filter。描画あり） | implementation head の内容で 135 件が全て Passed。Unity は自然終了（終了コード 0）、起動の許可から終了まで約 1 分 11 秒。修正の前の `cf723842` の内容では 130 件が全て Passed |
| P 検査（`tools/unit-closure.ps1`） | implementation head の内容で、3 つの define とも成功。41 件、エラー 0、警告 2（変更の無い `MemoryBudgetConfig.cs` の CS0649） |
| P 検査の負の対照 | `#if UNITY_EDITOR` の中に OSM の参照を 1 つ戻すと、Editor だけが失敗し、Player の 2 つは成功した。package の DLL が無い時は検査せずに失敗した。戻した file は消した |
| AC8 の検索 | `AssetTelemetry/` と `Bootstrap/` の外で 0 件。asmdef と `AssemblyInfo.cs` の差分 0。公開の型の公開 member は、`LoadContentSceneAsync` に `async` が付いただけで署名は同じ |
| 起動処理の差分 | `AbstractApplicationInitializer.cs` は生成の 1 箇所だけ。保持数の登録とその位置は変えていない |
| `contract-audit` / `docs-audit` | 違反 0 / エラー 0（警告 7 件は既存の別文書） |

**未実行:** 誤った実装の patch 7 本、実機 2 本（どちらも判定 C）。全回帰は計画どおり流していない。

`develop` は `055f721b` まで進んだが、本スライスが変える file とは重ならない。base は変えていない。

### 動作確認

対象なし（§5 実機）

## 7. Phase C

### 判定 C

2026-12-31（UTC）。新しい担当（Claude Opus 5.6）、対象は implementation head。**GO。** AC1〜AC8 が全て成立。証拠はローカル固定済み（未昇格）で、別 process の取得と全 file の hash の照合を済ませた。

- 限定 run: 135 件が全て Passed、自然終了。P 検査は 3 つの define とも成功（41 件）で、不合格例は Editor だけが失敗。
- 誤った実装の patch 7 本: 全て、名指しの test（case が複数ある物は全 case）が狙った理由で赤。包みを外す patch の赤は「期待した log が出ない」なので、load の結果が変わる事は message から読めない。表の外の補足の run 1 本（包みが log に出してから投げ直す）で、17 case が全て load か close の側の理由で赤になる事を見た。
- 実機 1 本目（`scene-load-probes`）: `ContentSceneLoad` 12 行、全て Completed、3 つの欄の欠けは 0。Editor は正常終了。
- 実機 2 本目（`s94d-asset-retention`）: **2 回流した。** 1 回目は Summary 3 件が保存されたが、Editor が終了の要求の後に終わらず、起動した担当が止めた。証拠に使わない。原因は未確定で、base で同じ条件の run は取っていない。2 回目は checkout の Library だけを替え、Summary 3 件と Editor の正常終了を得た。driver は、Editor の終了の後の設定 file の照合で exit 1（package の項目が `EditorUserSettings` に増えた）。
- Unity の起動 12 回、合計約 26.4 分（上限 90 分）。計画の 10 回より多い 2 回は、補足の run と取り直し。

### 発見 C

2026-12-31（UTC）。実装に関わっていない新しい担当（Claude Opus 5.6。実装と同じ系列なので、共通の盲点がありうる）。対象は implementation base から head までの全差分。**阻害の指摘 0 件。**

- 責務・依存・配置は §3 のとおり。`ContentDirectorySessionTests.SceneLoadProbe.cs`（532 行）は §3 に非分割の理由が無いが、同じ fixture を使う同じ計測の test だけなので、分けない。
- 誤った実装の patch 7 行とも、名指しの test が赤になる経路を code で追えた。
- `contract-audit` は違反 0、`docs-audit` はエラー 0（警告 7 件は既存の別文書）。
- 後続の入力（本スライスでは直さない）:
  - C3 で越える internal は、口の 1 件より多い。`Bootstrap` が `AddressableBackend` と 3 引数の constructor を使い、`AssetTelemetry` が保持数の写しの型を使う。既定の backend の構成は、公開の constructor と起動処理の 2 箇所に在る。
  - `SceneTelemetryAssemblyBoundaryTests` の走査に、保持数の 2 ファイルは入っていない（以前から）。

### 外部実装レビュー

PR のコメント（2026-12-31T18:24:29Z、読んだ head は `7ac60fd0`、静的なレビュー）。指摘 1 件、**採用**。

- 指摘: 観測の例外の包みが、catch の中で `Debug.LogException` を直接呼ぶ。利用側が差し替えた `ILogHandler` が投げると外へ漏れ、`Ended` なら台帳に入った Scene の handle が呼出側へ届かない。取消と元の失敗も置き換わる。AC6(b)・I3 に反する。
- 確認: `LogFailureDoesNotChangeTheLoad` の 5 組を先に書き、直す前の code で 5 組とも失敗した（成功・取消・元の失敗の全部が、報告の例外に置き換わった）。
- 修正: 報告を 1 つの method にまとめ、報告の失敗はそこで止める。同じフォルダの `AssetManagement.PendingAssets.cs` と同じ形。5 組とも成功に変わった。
- 再レビュー（2026-12-31T18:33:10Z、読んだ head は `2e1dbe2b`、静的なレビュー）: 解消済み、追加の指摘なし。5 組の実行結果は判定 C の限定 run で確かめる。

### 全回帰ゲート

- 状態: 流さない

## 8. Phase C'

- 独立レビュー: 完了（2026-12-31 UTC、対象は implementation head）。**阻害の指摘 0 件。** 担当は別系列の Codex（`gpt-5.6-luna`）の新しい session。入力は、凍結した本文、§6、本書を除いた完全な差分、前後の source だけで、§7・PR・外部の所見は渡していない。Unity は使わない静的なレビュー。patch 7 行とも赤になると読んだ。後続の入力: port の新しい overload の既定実装は観測を捨てるので、将来の backend の実装を足す時に計測が欠けうる（§2 の I2 に書いた経路。今の製品の実装は対応済み）。
- 2 つのレビューの突き合わせ: 食い違いなし。後続の入力は重ならず、どれも C2・C3 で扱う。
- 証拠の監査: 完了（2027-01-01）。**PASS、阻害の指摘 0 件。** 担当は別系列の Codex（`gpt-5.6-luna`）の新しい session 2 つで、AC1〜AC6・AC8 と、AC7・実行の決まりを分けて見た。判定 C の結論は渡していない。
  - AC7 の 1 巡目は阻害 1 件（2 回目の run の driver が exit 1）。決定: 不採用。凍結した合否は Summary の件数と Editor の正常終了で、2 回目の run は両方を満たす。driver の失敗は Editor の終了の後の照合で、差は 1 本目の checkout に前から在る項目と同じ。新しい checkout で初回だけ書かれる物と見るが、書いた主体は確定していない。指摘した担当が原本で確かめ、取り下げた。
- 判定 C と証拠の監査の突き合わせ: 食い違いは上の 1 件だけで、解消した

## 9. Phase D

owner の指示（2026-12-31）のとおり、§0「マージの条件」が揃ったので、証拠の保存、harvest、本書の削除、`develop` へのマージへ進む。
