# S-9-4b: Scene の phase と要求の結末を DebugStudio まで通す

## 0. メタデータ

- type: `slice`
- status: `C′ 完了`（revision 1、Phase D 待ち）
- branch: `codex/streaming-s9-4b`
- implementation base commit: `cde54c45`（2026-12-02 の `origin/develop`。PR #233 の merge commit）
- implementation head commit: f9c194713c092dffdc18ebe6e8213d3fc1e9b1fc
- revision 0 implementation head commit（履歴）: 34521db397dbc969c2f97f6a441f38a0fd516ea0
- A3 凍結記録: revision 1 を凍結。2026-12-04、owner が外部レビュー後の確認・必要な修正と凍結を指示した。revision 0 の記録は §5.1 に残す。凍結版の commit SHA は PR 状態ブロックと起動指示で渡す。
- risk: `high`（Telemetry Contract v3 の name と payload 形の追加、DebugSocket の wire に載る値、SceneDirector と `SceneLifecycleManager` の経路への計装、起動時の既定値の変更）
- owner: root
- created: 2026-12-02
- expires: 2027-01-31
- harvest to: `unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md`（name、形、欠測）、`12-telemetry.md`（Level の設定）、`05-scene.md` §5.12（要求の結末）、`tools/DebugStudio/src/DebugStudio.Cli/README.md`（読む口）、`docs/handoff/STREAMING_S9_PROGRAM.md` §3.1 と §12（観測を足す経路の実測、L1・L2 の行）
- Phase A snapshot の取得案内・状態: revision 1 の先行版は動作確認・発見 C が取得照合済みだが、§5.1 が抜けていた。凍結 commit `90144f8e5dd7bdbafe7a1bd263ac19f0cff1513e` から §1〜§5.1 を収録し直した版を、同一 PC の `phase-a-revision1-complete.md` にローカル固定済み（未昇格）、判定 C 実行担当が取得照合済み。判定 C / C′ は同内容を共通 bundle でも取得照合済み。Git 外の補助 file は無い（判定 C の照合 script なし）。
- Phase B result snapshot の取得案内・状態: revision 1 は同一 PC の取得案内 `phase-b-revision1.md` にローカル固定済み（未昇格）、動作確認担当が取得・内容照合済み。revision 0 は発見 C 向けにローカル固定・取得確認済み。
- evidence bundle の取得案内・状態: revision 1 の判定 C / C′ 共通の固定生証拠を同一 PC の `final-judgment-revision1.md` にローカル固定済み（未昇格）、判定担当が取得・59 file hash と内容を照合済み。先行の判定用 `judgment-c-r1-guide.md` と AC11 `ac11-revision1-recovered-run.md` は進行担当が取得照合済み。発見用は `discovery-revision1.md`、発見 C が取得照合済み。revision 0 の証拠とは区別する。
- C' blind bundle の取得案内・状態: revision 1 の共通生証拠と同じ bundle の blind 用案内は同一 PC の `final-blind-revision1.md` にローカル固定済み（未昇格）、C′ 担当が取得・59 file hash を照合済み。C の所見は含めない。revision 0 の blind 入力とは区別する。
- revision 1 引継ぎ票: 次は人間の指示による Phase D 担当。判定 C / C′ の所見と固定生証拠を同一 PC の取得案内から取得・照合し、保存・引渡し確認と最終判断へ引き継ぐ。対象 base / head は §0、結果と限界は §6〜§8。既定全 EditMode の非 0 / inconclusive を成功に書き換えない。C′ は blind 入力・別モデル指定・新規 session、未関与系列の強化条件は未充足で owner が制約を受容。C′ 担当から実モデルの API 自己照合はできなかったと報告あり。マージ・Phase D は本セッションで行わない。
- 旧 revision 0 の引継ぎ票（履歴。revision 1 には適用しない）: 次の担当は判定 C。凍結した Phase A は revision 0、base と head は上の欄が正である。発見 C と判定用の実行状況は §7、AC11 の観測と未完了の証拠は §6 を参照する。全 EditMode の未完了 run は §7 の原記録を確認し、原因と再検証を扱う。AC11 の既存原記録を収録し、判定担当側で取得・閲覧する。Unity と sandbox 外実行、DebugStudio と証拠へのアクセスが必要。判定 C / C' の bundle は同一 head から生成し、C' に C の所見を渡さない。高リスクの C' に必要な未関与系列の担当は現時点で利用できず、確保するか owner の判断が必要。停止規則は §2 と §4。

文書にモデル・製品の担当割当を書かない。


### Revision 1 — 例外出口の記録保証の見直し

- **背景（なぜ revision 1 か）:** revision 0 の I4 は、base で記録に届かない例外出口（`AddScene` の `Show` の失敗・取消、`AddSceneCore` の finally の `Hide` の例外、Add / Unload の `NotifyBottleneck` の例外）にも結末を 1 件出すことを求め、§3 はそのために例外を捕まえて `FinishSpan` へ進める包みを置いた。2026-12-03、PR #234 の外部レビュー（公開 head `34521db3`、コメント #7370107678）が P1 として、これが I1 / I2 と両立しないと指摘した。`FinishSpan` は閾値を超えると Bottleneck を付けて alert の購読者を呼ぶので、base では alert が 0 回だった失敗経路で新しく alert が鳴る（例: `SceneLoadMs=0` で `Show` が失敗）。購読者の例外を握っても通知と副作用は消えない。加えて finally の包みは `Hide` の例外の後も CTS の切り離しと dispose へ進み、base の後始末の順序を変える。凍結した計画 §3 自体に残っていた矛盾で、C / C′ は GO だったが反証になっていない（同レビューの再確認、head `e2edc9fc`）。
- **選んだ解き方:** レビューの推奨は「今回初めて記録する失敗出口だけ、閾値の通知を通さずに記録する」だった。owner はこれを採らず、これらの出口では記録を出さない（base の順序に戻す）ことにした。owner の理由（2026-12-03）: Scene 遷移の失敗に対処するのはアプリとフレームワークで、telemetry が何かをする必要はない。telemetry を解釈する側は telemetry だけで判断しなくてよく、ログと突き合わせられるので、全要求の結末を telemetry が保証する必要はない。読解で確かめた事実: これらの例外は呼び出し元へそのまま伝わり、`SceneDirector` 自身はログに書かない（`AddScene` の catch は in-flight の通知と再送出だけ）。ログに残るかは例外を受けた呼び出し側の扱いによる。例外出口の全記録を保証する仕組みは後続の問いへ送る（下の「スライス分割」）。欠けるのはロード画面の表示・非表示と alert の購読者の例外という異常経路だけで、通常・取消・普通の失敗の記録は revision 0 のまま。
- owner は revision 0 の凍結契約を変更し、base で `FinishSpan` に到達しなかった例外終了は telemetry を必須としないことを許可した。欠測方針との整合のため目的を §1 で改訂した。利用者は変更しない。§2〜§5 は revision 1、§5.1〜§8 の旧判断・証拠は revision 0 の履歴である。
- 比較基準: implementation base `cde54c45`。差し戻し前の実装とレビュー記録は `e2edc9fc99e8293454acece7f035cc461cc89b63`。既存 C/C′ の GO は旧契約・旧 head についての履歴であり、新 revision の合格を意味しない。
- **改訂 I4 / S2:** Level により出力され、呼び出しが戻り、base の既存 span 経路で alert が投げない場合、通常終了と base で `FinishSpan` に到達する例外終了は、引き続き要求ごとに結末をちょうど 1 件出す。新しい合流・早期 return の記録も従来どおり。base で `FinishSpan` に到達しない例外出口は記録なしを許す（以下の具体例は 0 件を期待する）。既存 span 到達後の alert による欠落、Level による filtering、戻らない呼び出しは従来どおり対象外。base で記録できた経路の種別・既存欄・通知は維持する。`LoadCts.Cancel()` callback の例外は現行の `Failed` / `WriteRecord` を維持し、`CancelRequested` と誤記しない。
- **base の制御順序を回復:** `AddSceneCore` の `Show` の失敗・取消では、その場で元の例外を伝搬し、追加の `FinishSpan` / alert / memory 計測を行わない。base と同様にその後の `try` / `finally` と cleanup は実行しない。`AddSceneCore` の `finally` 内 `Hide` が投げると、以降の CTS 切断・dispose、memory 判定、`NotifyBottleneck`、`FinishSpan` に進まず、その例外が出る。`NotifyBottleneck` が投げた場合も `FinishSpan` に進まず、その例外が出る。`UnloadScene` の `finally` 内の `NotifyBottleneck` が投げた場合も同じ。いずれも新しい alert や cleanup を実行せず、base の例外優先順位を維持する。base の既存 `FinishSpan` に到達する経路では、body が既に例外を投げていても、`FinishSpan` の alert 例外がそれを置き換える既存動作を維持する。
- **改訂 AC3 / AC4 / AC5:** §2 の AC3 の `Show` 取消・`Hide` 例外時に 1 件必須という文と不合格例を削除し、当該要求の記録 0 件と base と同じ例外・処理順を検証する。`Show` の非取消例外も同様。`Hide` が投げる時は新たに `FinishSpan` の alert を呼ばず `Hide` の例外が出る。Add / Unload の `NotifyBottleneck` が投げる時は各要求の span 記録 0 件・元の通知例外を確認する。base で到達する `FinishSpan` の alert と body 例外の競合では base と同じ優先順位を確認する。AC4 の `Cancel()` callback の `Failed` 1 件、既存の他の結末、AC5 の通常時・filter・sink・合流と早期 return の要件は維持する。§2 の `Canceled` / `Failed` の定義中の `Show` に関する記録保証、および「記録が出ない呼び出し」に関する列挙もこの例外を反映する。
- **実装範囲:** §3 の Loading 行にある `Show` の記録用 catch、`Hide` / `NotifyBottleneck` の例外を保持して `FinishSpan` に進める包み、Unloading の通知例外を保持する包みを除き、base の順序に戻す。既存経路の stage、合流、早期 return、phase は保持する。§4 の停止規則のうちこれらの包みを必須とする記述を撤回し、他の制御変更が必要なら Phase A へ戻す。公開 Architecture §28・program の L2 と本 HANDOFF の記録保証の文言を合わせ、例外出口の欠落条件と、欠測した要求を記録だけでは識別できない限界を明示する。
- **検証:** base と新 head の比較を基準に、`Show` の取消・非取消、finally の `Hide`、Add / Unload の memory alert の例外、body 例外と既存 `FinishSpan` alert の競合を個別に再現する。例外の型・可能なら同一 instance、呼び出し列、CTS 切断・dispose の到達有無、alert 回数、対象要求の記録件数を比較する。特に `Hide` 例外後に CTS cleanup が進まない base の挙動を確認する。通常完了・取消・失敗、合流、早期 return、`Cancel()` callback 例外の既存記録テストを維持する。差し戻し中は §5 の Scene / Foundation filter、GO 候補では新 head の全 EditMode と既存の必須検証を §5 に従って実施し、再利用する旧 head 証拠と新 head で取得した証拠を区別する。Unity 実行前に `osm-unity-editor` と Harness 停止規則を読む。
- **検証と独立性:** モデル制約は Astra / SOL / Grok 禁止。C′ は B / C と異なるモデル、新規 session、blind 入力を守る。未関与系列を使えない強化独立性の不足は owner が受容済み。照合 script は従来どおり使用しない。AC11 の既存証拠の再利用可否は変更の影響と head を明記して判定する。実操作・高コスト証拠の扱いは §5 を維持する。
- **スライス分割:** しない。例外出口の修正は同じ I1 / I4 の矛盾を解くために必要で、単独で元のスライスの利用者価値を完結できない。例外の全記録を改めて保証する仕組みは後続の問いとし、この revision に含めない。


## 1. 目的と対象外

- 目的: OSM を使うゲームで、Scene のロードとアンロードについて「どの Scene のどの段が何 ms かかったか」と「出した要求の記録された結末」を、ゲーム側の計装なしに、DebugStudio が保存した記録から読めるようにする。base で記録に到達しない一部の例外終了などは欠測し、記録だけから全要求の結末や欠測した要求を識別することは保証しない。あわせて、ゲームが記録の粒度（全部 / 要約 / 無し）を設定で選べるようにする。
- 目的変更の記録: 旧文は「出した要求が結局どうなったか」。owner は base で `FinishSpan` に到達しない例外終了の欠測を許可したため、その範囲を目的に明示した。owner は欠測方針を承認し、2026-12-03 に改稿後の文言自体も明示承認した（A3 統合時）。改訂した目的・利用者だけを入力とする目的レビューのやり直しは §5.1 revision 1 のとおり実施済み。
- 利用者: OSM を使うゲームの開発者（動いているゲームへ DebugStudio をつないで値を読む）。OSM の開発者（変更の前後で同じ記録を比べる）。検証の driver と判定の担当（保存された記録を CLI で機械的に読む）。
- 対象外:
  - 政策の観測（`StreamingStats`。S-9-4a）、frame の度数と capture、Off の時の費用の測定（S-9-4c）、asset の保持数（S-9-4d）、参照フライト（S-9-5）、Player での確認（S-9-6）。
  - Scene の今の状態の push、WPF の保持と時系列の表示、専用の画面（`DEBUG_COMMAND_VISION.md` の段 A）。
  - 公開の C# API としての観測モデル。`SceneEvent` と `OnSceneEvent` の意味の変更。`SceneState` の変更。
  - span の memory の測り方、並行ロード時の帰属の修正。
  - Elastic の template の変更、共通の ID 基盤、汎用の payload の仕組み。
- 現況（`b26d2bf5` の静的な照合。base の `cde54c45` との間で `OneStarMaker/Scripts`、`tools/DebugStudio/src`、`protocol` に差分は無い。実行していない）:
  - **phase:** 状態の変更は `SceneLifecycleManager.TransitionTo` の 1 箇所を通り、そこで前の状態に居た時間を `Stopwatch` で測っている（`ElapsedMilliseconds`、整数 ms）。値は `SceneEvent.ElapsedMs` に載って公開の Observable に流れるが、telemetry にも rolling log にも出ない。`OnSceneEvent` の通知は実際の遷移とずれる所がある（`PreLoading` / `PreUnloading` が遷移の前に出る、`Removed` に `AfterUnloading` が載る、等。`DEBUG_COMMAND_VISION.md` §4 の段 A）。
  - **要求:** `AddScene` と `UnloadScene` の公開の入口は `SceneDirector.Loading.cs` と `SceneDirector.Unloading.cs` にある。span（`SceneLoad` / `SceneUnload`）が出るのは次の経路だけである。
    - `AddScene`: 既に Stable（短い span、Verbose）、実際にロードした、取消された、例外で失敗した。進行中の同じ identity への合流（`_inFlightAddScenes` を待って返る）は span を出さない。
    - `UnloadScene`: 実際にアンロードした、失敗した。管理集合に無い、既にアンロード中か保留済み、ロードの取消に変えた（`LoadCts.Cancel()`）、保留に回した（`_pendingUnloads`）は span を出さずに返る。
    - span の payload は `TimingMemory`（`targetIdentity` と memory の前後）で、`stage` の欄は Scene の span では空である。
  - **同じ identity の世代:** 管理集合（`_currentScenes`）は identity を key に 1 件だけ持ち、アンロード中の identity への `AddScene` は除去を待つ。同じ identity の寿命は時間の上で重ならない（読解）。
  - **Level:** `AppTelemetry.Level` の既定は `Verbose` で、production の code に設定箇所が無い。`TelemetryLevel` の文書コメントは「Verbose は DEBUG ビルドのみ推奨、Summary は Release ビルドのデフォルト」と書いている。`AppConfig` から読む既存の口は `telemetry:thresholds:*`（`TelemetryThresholds`）。`ProfilerSummary` と `CameraSystemSnapshot` は Verbose で出る。
  - **wire と保存:** envelope の `Name` は文字列。payload は `Shape`（u8）と optional の欄 20 個で、`TargetIdentity`（id 1）と `Stage`（id 2）は文字列。payload 形の名前を持つのは DebugStudio の `TelemetryRecordExportMapper` だけ（1〜4 以外は `Unknown`）。`protocol/debugsocket/` の yaml と Elastic の template に形の名前は無い。`JsonFileTelemetrySink` は形に関係なく `payloadTargetIdentity` と `payloadStage` を書く。
  - **DebugStudio:** 受けた telemetry は `LocalAppData/DebugStudio/telemetry` の rolling NDJSON に自動で保存される。書き手は `FileShare.Read` で開いている。Telemetry パネルの 1 行（`DebugStudioTextFormatter.FormatTelemetry`）は name、所要、成否、trace / span、tag を出し、`targetIdentity` と `stage` を出さない。CLI の offline の入口は `compare` だけで、`TelemetryNdjsonReader` は `File.ReadAllBytes` で読み、2 つの session の指定を前提にする。`compare` は `SceneLoad` の全行（既に Stable の短い span を含む）を所要の集計に入れる。
  - **Player の配線（PR #233 の外部レビューの申し送り、2026-12-02 の読解）:** DebugSocket は `AppConfig` の `debugSocket:enabled`（既定 false）で作られ、`debugSocket:sendTelemetry`（既定 true）の時に telemetry の sink が登録される。この条件に Editor と Player の分岐は無い。Editor 専用なのはコマンドの登録（`FrameworkDebugCommands.Compose(Application.isEditor, …)`）で、telemetry の経路と分かれている。Player で実際に流れるかは未実行で、確認は S-9-6 が持つ。
  - **成立の基準（同じ申し送り）:** このスライスの能力は、OSM が実際に出した値が wire、保存、CLI まで通った時に成立とする（AC11）。要求の相関は SceneDirector の要求を正本にし、SampleGame の識別に依存しない。
  - **呼び出し側:** `SceneDirectorStreamingBackend` は `UnloadScene` を `TelemetryLevel.Verbose` で呼ぶ。`SwitchScene` と transition plan は公開の `AddScene` / `UnloadScene` を通る。子と祖先のロードは要求の内側の再帰で、別の要求ではない。
  - **A2 で確かめた事実（base の読解。実行していない）:**
    - `RuntimeTelemetryMetadataFactory.CreateTimingMemoryTelemetry` は `stage` の引数を既に持つ（Scene の呼び出しが渡していないだけ）。
    - `AddSceneCore` は span を開いた後、`try` の外で `_loadingDisplay.Show` を待つ。そこで取消か例外になると、span を閉じずに抜ける（今は記録が 0 件）。`finally` の中では `Hide` と `NotifyBottleneck` が `FinishSpan` より前にあり、どちらかが投げると記録が出ない。`UnloadScene` の `finally` も `NotifyBottleneck` が先にある。
    - `UnloadScene` がロードを取り消した時、`AddSceneCore` は `OperationCanceledException` を握って正常に戻る（呼び出し元の token が取り消されていない時）。合流者も正常に戻り、今の `_inFlightAddScenes`（結果を運ばない completion）では、先発が完了したのか取り消されたのかを区別できない。
    - 「既に Stable」の判定は `Lifecycle.IsActive` で、Initializing を含む。Initializing の間に unload が勝つと、`AddSceneCore` は Stable に達しないまま成功として戻る。
    - `FinishSpan` は `SceneLoad` / `SceneUnload` の所要が閾値（`telemetry:thresholds` の `SceneLoadMs`）を超えると Bottleneck の tag を付け、`TelemetryAlertStream` の購読者を呼ぶ。購読者の例外を握る所は無い。sink の例外は `TelemetrySinkRegistry.Write` が全て握る。`StartSpan` は ambient の current span（AsyncLocal）を書き換える。
    - 子を持つ Scene のアンロードでは、子孫の phase の間、自分は Stable のままでいる。その間の 2 回目の `UnloadScene` は早い return を抜け、`RemoveScene` の中で `_inFlightUnloads` に合流して待つ。
    - 保留（`_pendingUnloads`）を消費するのは、その identity を対象にした `AddSceneCore` だけである。祖先や子として作られた Scene への保留は消費されずに残る経路があり、その identity への以後の `UnloadScene` は早い return で返り続ける（読解。既存の振る舞いで、このスライスでは直さない）。
    - `RemoveUIView`（ViewOut）は `PreUnloading` への遷移より前に走る。最後の状態（`AfterUnloading`）から先の遷移は無く、管理集合から除く所は `DisposeUnloadedScene` と `CleanupCanceledScene` の 2 つである。`SceneDirector.Release()` は遷移せずに集合を空にする。
    - Foundation の `InternalsVisibleTo` は test の assembly だけで、Runtime は Foundation の internal を呼べない。
    - DebugStudio の書き手は、その日の既存の file が上限未満なら追記で開く（run ごとに新しい file にならない）。1 行ごとに書いて flush する。`TelemetryNdjsonReader.Read` は読み込みの検査と同じ loop で、指定した 2 つの session 以外を捨て、両方に行が無いと exit 2 にする。`compare` は name を問わず全行の Bottleneck の tag を数える。
- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの | 誰がいつ | 目的からの正当化 |
|---|---|---|---|---|
| UC1 記録の粒度を選ぶ | `AppConfig` の `telemetry:level`（`verbose` / `summary` / `off`）。省略できる | 省略時の既定（Editor と Development Build は `verbose`、それ以外は `summary`） | ゲームの開発者が開発時に宣言。省略時は自動導出 | 目的の「粒度を設定で選べる」。省略時に何も書かなくてよい |
| UC2 Scene の phase と結末を読む | DebugStudio を `--listen` で起動する（既存）。CLI の `telemetry` に保存された file と、絞る name・対象・stage・session を渡す | 保存先と file 名（既存の policy）、記録の発行、name、stage の語彙 | 実行時の操作 | 「保存した記録から読める」。file を明示させるのは既存の `compare` と同じ規則で、暗黙の探索を足さない。絞る条件は読む側の関心である |
| UC3 パネルで読む | なし（Telemetry パネルを開く。既存） | 1 行に `target` と `stage` を足す | 自動 | 「どの Scene のどの段か」が 1 行で分かる |

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: program §4 の L1（どの Scene のどの phase が長いか）と L2（出した要求の記録された結末は何か）に、DebugStudio が保存した記録と CLI だけで答えられるか。あわせて、観測を 1 つ足す時の経路（触る file と手順）を後続の 4a・4c・4d が同じ形で使えるか、Level を production から設定できるか。
- 進める最低条件:
  - 不変条件:
    - **I1 観測は Scene の振る舞いを変えない。** alert の購読者が例外を投げない限り、記録の有無、Level、sink の有無と失敗で、`SceneState` の遷移の列、`OnSceneEvent` の列（種類、identity、状態）、`AddScene` / `UnloadScene` の戻り方（正常、例外の型）が変わらない。崩しうる経路: `TransitionTo` に足す通知が例外を投げて遷移を止める / 早い return の経路に足した記録が `await` を挟んで順序を変える / 合流の待ちに足した `try` が例外の伝搬を変える / 新しく足す記録を `FinishSpan` で出すと、閾値の通知（`TelemetryAlertStream` の購読者）の例外が合流者と早い return へ新しく出る / 新しく足す記録を `StartSpan` で開くと ambient の current span を書き換え、外側の span の log の相関が変わる。探索した境界: `SceneDirector.Loading.cs`・`Unloading.cs`・`SceneDirector.cs`・`SceneLifecycleManager.cs`・`AppTelemetry.cs`。sink の例外は `TelemetrySinkRegistry.Write` が握るので要求へ出ない（A2 で確認）。**保証の対象外（既存の振る舞い。このスライスは直さない）:** 既存の span の経路（`FinishSpan` の閾値の通知と `NotifyBottleneck`）は、alert の購読者の例外を呼び出し元へ出す。`FinishSpan` は Level で落とす時に閾値の判定より前で戻るので、購読者が投げる時は Level で例外の有無が変わる。このスライスが保証するのは、(1) 新しく足す記録がこの通知を通らない事、(2) 新たな計装が例外の優先順位や cleanup の到達を base から変えない事、(3) 購読者が投げる時の例外の出方が、今と同じである事である。未確認: `SceneDirector.Transitions.cs` の全文。
    - **I2 既存の記録の意味を変えない。** 今も記録が出る経路の record は、kind、形、既存の欄の意味、Bottleneck の付き方が変わらない。追加は name、形、空だった `stage` への値、今は記録が出ない経路の新しい行だけである。崩しうる経路: 合流の行が `compare` の `SceneLoad` の件数と中央値を変える / 待ちを含む合流の行に Bottleneck が付き、`compare` の Bottleneck の件数（name を問わず全行を数える）と警告が合流者の数だけ増える / 新しい形を古い DebugStudio が `Unknown` と書く。探索した境界: Unity の Telemetry、`DebugTelemetryPayloadV1.Mapping`、DebugStudio の mapper と `compare`。`TelemetryLogCorrelationTests` は Scene を動かさず、影響しない（A2 で確認）。未確認: Elastic の ingest pipeline が `payload.stage` をどう扱うか。
    - **I3 欠測を 0 と書かない。** 測っていない値を NDJSON の key として出さない。memory を測らない記録（`ScenePhase` と、今は記録が出ない経路の結末）は `Lifecycle` の形で出す。rolling log（`JsonFileTelemetrySink`）は固定の列なので 0 が入るが、`payloadShape` で判別できる事を契約に書く。崩しうる経路: mapping が memory の欄を 0 で埋める / 合流の待ちの間の memory を測らずに前後に同じ値を入れる / record の旧 flat の欄（`sceneFrom`、camera 等）を既定値の 0 で作り、mapper が負の値しか省かないので `sceneFrom: 0` が出る。早い結末の `elapsedMs` は受付から戻るまでを測った値（ほぼ 0）で、欠測ではない。
    - **I4 対象の要求を 2 回数えず、記録を落とさない。** Level が出力を許し、呼び出しが戻り、既存 span 経路の alert が投げない場合、通常終了と base で `FinishSpan` に到達する例外終了、新たな合流・早期 return は要求ごとに結末 1 件を出す。base で `FinishSpan` に到達しない例外出口は欠測を許す。`AddScene` の `Show` 失敗・取消、`AddSceneCore` の finally の `Hide` と Add / Unload の `NotifyBottleneck` の例外では対象要求の記録は 0 件（`UnloadScene` の `Show` / `Hide` は base でも `try` の内側にあり、例外は `Failed` 1 件のまま）。Level filtering、戻らない呼び出し、既存 span の alert 例外による書き込み前の中断も対象外。`Cancel()` callback 例外は `Failed` を 1 件出す。合流、先発、取消要求を混ぜず、重複しない。
  - 成立条件:
    - **S1** Scene が状態を 1 つ進むたびに、前の状態に居た時間が `ScenePhase` の記録として出る（対象は下の表）。
    - **S2** I4 の対象となる `AddScene` と `UnloadScene` の結末を、`stage` を持つ `SceneLoad` / `SceneUnload` として読む。I4 の例外出口では記録が欠け、記録だけでは欠測した要求を識別できない。
    - **S3** `telemetry:level` で `AppTelemetry.Level` が起動時に決まり、省略時の既定が build の種類で決まる。
    - **S4** DebugStudio が受けて保存した NDJSON の行に、`ScenePhase` と結末の `stage` が欠けずに入る。
    - **S5** CLI の `telemetry` が、保存された file から name・対象・stage・session で絞った行を機械可読で返す。書き込み中の file も読める。
    - **S6** Telemetry パネルの 1 行で、対象と stage が読める。
    - **S7** 観測を 1 つ足す時に触った file の一覧と手順が、program §3.1 に実測として残る。
- 記録の定義（受け入れ条件が参照する）:

| name | kind | 形 | `targetIdentity` | `stage` | `elapsedMs` | Level |
|---|---|---|---|---|---|---|
| `ScenePhase`（新、10） | span | `Lifecycle`（新、5。欄は `targetIdentity` と `stage` だけ） | Scene の identity | 終わった phase の状態名（`SceneState` の名前。例: `PreLoading` は PreLoading に居た時間） | その状態に居た時間。`Stopwatch` の tick から求めた小数の ms | Verbose |
| `SceneLoad`（今も記録が出る経路: `Completed`、`AlreadyActive`、`Canceled`、`Failed`） | span | `TimingMemory`（既存） | 要求の identity | 結末（下） | 受付から戻るまで（既存の span の時計） | 呼び出しの `telemetryLevel`。`AlreadyActive` は Verbose（既存） |
| `SceneLoad`（今は記録が出ない経路: `Joined`） | span | `Lifecycle` | 要求の identity | `Joined` | 受付から、先発を待って戻るまで | 呼び出しの `telemetryLevel` |
| `SceneUnload`（今も記録が出る経路: `Completed`、`Joined`、`Failed`） | span | `TimingMemory`（既存） | 要求の identity | 結末（下） | 受付から戻るまで（既存の span の時計） | 呼び出しの `telemetryLevel` |
| `SceneUnload`（今は記録が出ない経路: `NotManaged`、`AlreadyUnloading`、`AlreadyDeferred`、`CancelRequested`、`Deferred`） | span | `Lifecycle` | 要求の identity | 結末（下） | 受付から戻るまで（測った値。ほぼ 0） | `CancelRequested` と `Deferred` は呼び出しの `telemetryLevel`。他の 3 つは Verbose |

  - `ScenePhase` を出す遷移: 前の状態が `None` と `Stable` 以外の全ての `TransitionTo`。`Stable` に居た時間（常駐の時間）は phase の所要として出さない。最後の phase（`AfterUnloading`）は、管理集合から除く直前に、`SceneLifecycleManager` の「今の phase を閉じる」口で出す（`DisposeUnloadedScene` と `CleanupCanceledScene` の 2 箇所）。`SceneDirector.Release()` で消える Scene の最後の phase は出ない（欠測）。
  - **phase の読み方:** phase は状態に居た時間で、hook の時間ではない。`RemoveUIView`（ViewOut）は `PreUnloading` への遷移の前に走るので、どの `ScenePhase` にも入らず、`SceneUnload` の所要にだけ入る。`OnLoaded` と子のロードは `WaitLoadChildScene` に入る。Initializing の間に unload が勝った寿命は、`Initializing` の次が `PreUnloading` になる。契約に書く。
  - `SceneLoad` の結末（どの出口から抜けたかで決める）:
    - `Completed`: 例外も取消もなく最後まで進んだ。Stable の後の保留 unload と transition plan を含むので、戻った時にその Scene が残っているとは限らない。Initializing の間に unload が勝った場合も含む。
    - `AlreadyActive`: 既に Initializing か Stable で、何もせずに戻った。
    - `Joined`: 進行中の同じ identity の要求を待って戻った。`isSuccess` は先発の結末が `Completed` の時だけ true。先発が例外で抜けた時は合流者も同じ例外で抜け、`isSuccess` は false。
    - `Canceled`: `OperationCanceledException` でロードが中断された。呼び出し元の token による取消も、`UnloadScene` による取消も含む（後者は `AddScene` が正常に戻るが、`isSuccess` は false）。`Show` の待ちの中の取消は記録しない。取消の後始末が例外を投げて抜けた時も `Canceled` のままである。
    - `Failed`: それ以外の例外で抜けた。`Show` の例外は記録しない。Stable の後の処理（`afterOnLoadedTask`、保留 unload、transition plan）の例外も含むので、Scene が Stable のまま残っている事がある。
  - `SceneUnload` の結末:
    - `Completed`: アンロードの処理を呼び、例外なく戻った。呼び出しが正常に終わった事だけを表す。`Show` を待つ間に別の要求が除去を終えていると、この呼び出しは何もせずに戻るが、結末は `Completed` である。実際にアンロードされたかは、その identity の `ScenePhase` で読む。
    - `Joined`: 進行中の同じ identity のアンロードを待って戻った（子孫の phase の間に来た 2 回目の要求）。`isSuccess` は待った結果。
    - `NotManaged`: 管理集合に無い。`AlreadyUnloading`: PreUnloading 以降に居る。`AlreadyDeferred`: 既に保留済み。
    - `CancelRequested`: ロードの取消を頼み、`LoadCts.Cancel()` が正常に戻った。取消は PreLoad の hook が token を見る事で効くので、効かない事がある（その時はロードが `Completed` になり、この unload は実行されない）。
    - `Deferred`: Stable の後へ保留した。
    - `Failed`: 例外で抜けた。`Show` / `Hide`（`try` の内側）の例外を含む。取消の後始末中（`LoadCanceled`）の Scene への要求と、`LoadCts.Cancel()` の同期の callback が投げた場合を含む。
  - **出し方:** 今も記録が出る経路は、既存の `StartSpan` / `FinishSpan` のまま `stage` を足す。今は記録が出ない経路（`SceneLoad` の `Joined`、`SceneUnload` の早い 5 つ）と `ScenePhase` は、span を開かずに `AppTelemetry.WriteRecord` で 1 件書く。kind は span、`traceId` と `spanId` は `GenerateId()`、親なし、memory を読まない、旧 flat の欄は欠測の値で作る。閾値の判定と alert を通らず、Bottleneck が付かず、ambient の span を変えない。`CancelRequested` の記録は `LoadCts.Cancel()` が正常に戻った後に書く。`Cancel()` が投げた時は `Failed` を書いて、同じ例外を投げ直す。この `Failed` も今は記録が出ない経路なので、`WriteRecord`、形は `Lifecycle`、Level は呼び出しの `telemetryLevel` で書く（早い結末と同じ表とテストに入れる）。取消の後始末が同期で走ると、`SceneLoad` の `Canceled` が `SceneUnload` の `CancelRequested` より先に書かれる事がある。`UnloadScene` の `Joined` は、`RemoveScene` を呼ぶ直前に `_inFlightUnloads` に同じ identity があるかで決める。
  - **記録が出ない呼び出し:** 戻らない呼び出し、Level で落ちた記録、base で `FinishSpan` に到達しない例外出口（`AddScene` の `Show`、`AddSceneCore` の finally の `Hide`、または Add / Unload の `NotifyBottleneck` の例外）と、既存 `FinishSpan` の alert が書き込み前に投げた場合。記録だけではその欠測の発生や対象要求は分からない。
  - **Summary の時に残る物:** `ScenePhase` と、Verbose の結末（`AlreadyActive`、`NotManaged`、`AlreadyUnloading`、`AlreadyDeferred`）は出ない。残るのは、呼び出しが Summary 以上を指定した要求の結末である（引数の既定は Summary。`SceneDirectorStreamingBackend` はロードもアンロードも Verbose を指定するので、streaming のセルの要求は Summary では出ない）。保留した unload が実行された事は `ScenePhase` で読むので、Summary では読めない。契約に書く。
  - **相関:** 新しい ID を足さない。要求と phase を `traceId` で結ばない。保証するのは寿命の区切りだけである: 同じ session の同じ `targetIdentity` の `ScenePhase` を `producerSequence` の順に並べると、`PreLoading` の行から `AfterUnloading` の行までが 1 つの寿命で、寿命は重ならない（管理集合は identity ごとに 1 件で、除去を待ってから次を作る）。要求の行の位置は保証しない。span の終わりに書かれるので、`SceneLoad` の `Completed` はロード側の phase の行より後に来る。Stable の後の保留 unload と transition plan が同じ要求の内側で走れば、アンロード側の phase の行も先に来る。`UnloadScene` に `loadingDisplay` を渡すと、`Hide` を待つ間に次の寿命が始まりうる。祖先や子として再帰でロードされた Scene と、親の unload で落ちた子孫には、自分の要求の行が無い。**phase の寿命と要求の結末は、別々に読む。** 要求の行を、行の順から特定の寿命に対応させない（旧い寿命の unload の行が、次の寿命の phase の後に書かれる事がある）。契約に書く。
  - **L1 と S2 に対して、このスライスで読める範囲:** 「どの phase が長いか」は `ScenePhase` で読める。I4 の対象外の例外出口では結末の記録がなく、記録だけから欠測要求やその結果は判定できない。「受付から Stable まで」は 1 つの値としては出ない。`SceneLoad` の `Completed` の所要は API の呼び出しが戻るまでで、`afterOnLoadedTask`、保留 unload、transition plan を含む。Stable までの時間は、その寿命のロード側の phase の和（待ちを含まない）で読む。この和を Stable までの時間として読めるのは、Stable に達した事を別に確かめられる寿命だけである。`Stable` の行は出ず、Initializing の間に unload が勝った寿命にも `Initializing` の行は出るので、`ScenePhase` の行だけでは Stable に達したと言えない。`ScenePhase` で実際のアンロードは読めるが、どの API の呼び出しがそれを行ったかは保証しない。受付から Stable までの厳密な計測は、このスライスでは未提供である。program §3.1 の L1 の行と、S2 の後半の記述に、この範囲を書く（AC12）。
  - **時計:** phase の所要は `Stopwatch`、span の所要は既存の時計で、phase の和と span の所要は一致しない（待ちと 2 つの時計）。一致を条件にしない。契約に書く。
- 受け入れ条件:

| # | 条件 | 検証する物 | 合格例 / 不合格例 |
|---|---|---|---|
| AC1 | Level が Verbose の時、1 枚の Scene（子なし、祖先はロード済み）をロードし、Stable の後にアンロードすると、その identity の `ScenePhase` が状態の順に出る。ロード側は `PreLoading`、`PreLoaded`、`Loading`、`Loaded`、`WaitLoadChildScene`、`Initializing`。アンロード側は `PreUnloading`、`PreUnloaded`、`Unloading`、`Unloaded`、`AfterUnloading`。各行に identity と 0 以上の `elapsedMs` がある | S1 | 不合格: `Stable` の行がある。`AfterUnloading` の行が無い |
| AC2 | 取消が PreLoad の hook の中で効いた時、対象の identity の `ScenePhase` は、通った状態の行、`LoadCanceled`、`AfterUnloading` の順で終わる。Initializing の間に unload が勝った寿命は、`Initializing` の次が `PreUnloading` で、`Stable` の行が無い | S1 | — |
| AC3 | I4 の対象の `AddScene` の各結末について `SceneLoad` が定義した `stage` / `isSuccess` で要求ごとに 1 件出る。合流は先発 1 件と合流者ごとに 1 件。`Show` の取消・非取消例外、finally の `Hide` 例外は base の例外・処理順で抜けて先発の対象要求の記録 0 件。待機中の合流者自身の `Joined` / false は I4 の対象として残る。`Hide` 例外後に追加の alert や CTS cleanup を実行しない | S2、I4 | 合格: 同時 3 件で `Completed` 1 件と `Joined` 2 件。先発の unload による取消は I4 の範囲で `Canceled`、合流者は `Joined`、ともに false。不合格: 合流が 0 件、先発が 2 件、または `Show` 例外で先発の span 記録が出る |
| AC4 | I4 の対象となる `UnloadScene` の 8 つの結末のそれぞれで、`SceneUnload` がちょうど 1 件出る。`CancelRequested` の時、その Scene を作っていた `AddScene` の結末は I4 の範囲内で別の 1 件として出る（取消が効けば `Canceled`、hook が token を見なければ `Completed`）。2 件の identity は違う事がある（祖先や子として作られた Scene への unload）。子を持つ Scene のアンロード中の 2 回目の要求は `Joined`、保留済みへの再要求は `AlreadyDeferred`。`LoadCts.Cancel()` の同期の callback が投げる時は `Failed` が 1 件出て、`UnloadScene` は今までどおりその例外で抜ける。finally の `NotifyBottleneck` が投げる時は base の例外で抜け、対象要求の span 記録は 0 件 | S2、I4 | 不合格: 子孫の phase の間の 2 回目の要求が `Completed` になる |
| AC5 | 観測の失敗経路: (a) phase の通知先が例外を投げる（`SceneLifecycleManager` の単体）、(b) sink が例外を投げる、(c) Level が `off`、(d) sink が無い、(e) alert の購読者が例外を投げ、`SceneLoadMs` の閾値を 0 にして合流と早い return を通す。どれでも、`SceneState` の列、`OnSceneEvent` の（種類、identity、状態）の列、戻り方（正常か、例外の型）が、観測が通常の時と同じである。(e) では合流者と早い return から、新しく足した計装が原因の例外が出ず、新しく足した行に Bottleneck の tag が無い。先発の要求の既存の `FinishSpan` が投げた例外が合流者へ伝わる事と、既存の `AlreadyActive` の span が投げる事は今までどおりで、この条件の対象外である。既存の span の経路で購読者が投げる時の例外の出方（型と、どの呼び出しから出るか）は、このスライスの前と同じである。Add / Unload の `NotifyBottleneck` 例外では追加の `FinishSpan` を呼ばず対象 span 記録 0 件。body 例外と既存 `FinishSpan` alert 例外の競合でも base と同じ優先順位にする | I1、I2 | 不合格: (e) で新規計装が原因となり合流者の `AddScene` が例外で抜ける |
| AC6 | 今も記録が出る経路の record は、このスライスの前後で kind、形、`stage` 以外の欄が同じである。`compare` は `SceneLoad` の所要の集計から `stage` が `Joined` の行だけを外し、他は今までどおり数える（`stage` の無い古い capture は全行）。Bottleneck の件数の数え方は変えない | I2 | 不合格: `Joined` の行が中央値に入る。`AlreadyActive` の行が集計から消える |
| AC7 | `Lifecycle` の形の行は、NDJSON の `payload` に `shape`、`targetIdentity`、`stage` だけを持ち、memory と frame の key を持たない。旧 flat の memory、cpu / gpu、`sceneFrom` / `sceneTo`、camera の key も持たない。mapper は形 5 を `Lifecycle` と書く | I3、S4 | 不合格: `managedDeltaBytes: 0` がある。`sceneFrom: 0` がある。`shape: "Unknown"` |
| AC8 | `telemetry:level` が `verbose` / `summary` / `off`（大小文字を区別しない）の時、`AppTelemetry.Level` がその値になる。省略と空文字は既定を使う。既定は `Debug.isDebugBuild` が true（Editor と Development Build）なら `Verbose`、false なら `Summary`（U1）。読めない値は既定を使い、logger ができた後に warning を 1 回出す | S3 | — |
| AC9 | CLI の `telemetry --input <file>...` が、`--name`・`--target`・`--stage`・`--session`（どれも省略可、繰り返し可、完全一致）で絞った行を、入力の行の順に、保存された行のまま stdout へ出す。入力の検査（UTF-8、schema、同じ行の重複の除去、食い違う重複は exit `2`）と exit（`0` 読めた、`2` 使い方か入力の不正、`1` file を開けない）は `compare` と同じ。違う所は 4 つ: `--session` を省くと全 session を対象にする（`sessionId` の無い行も出す）。該当 0 件は exit `0` で出力が空。`serviceStatus` の行は出さない。改行で終わらない最後の行は書きかけとして飛ばし、stderr に 1 行出す。書き手が開いている file も読める | S5 | 不合格: DebugStudio の起動中に保存中の file を渡すと exit 1。書きかけの最後の行で exit 2 |
| AC10 | Telemetry パネルの 1 行に、payload に `targetIdentity` / `stage` がある時だけ `target=` / `stage=` が付く | S6 | — |
| AC11 | 実経路の確認: Editor の Play で DebugStudio をつなぎ、Title から InGame へ進めた後、保存された file をその run の session で絞って CLI で読むと、`Spring_Cell_0_4` の `ScenePhase` のロード側の 6 行が状態の順に、`producerSequence` が増える並びで返り、同じ identity の `SceneLoad`（`Completed`）が 1 件以上ある | S4、S5、問いの全体 | 不合格: file に `ScenePhase` が無い。`stage` が欠ける。別の run の行で合格になる |
| AC12 | program §3.1 の「観測を 1 つ足す時に触る所」が、このスライスで実際に触った file と手順（既存の欄で足りる時 / 欄を足す時）に書き換わり、L1・L2 の行が更新される。L1 と S2 に対して読める範囲（§2）が書かれ、受付から Stable までの厳密な計測は未提供と書かれる。Architecture §28 に、結末の語彙、phase の読み方、Summary の時に残る物、相関で保証する範囲、I4 の欠測条件と、記録だけでは欠測要求を識別できない旨、alert の購読者が投げる時に記録が出ない場合の説明がある | S7 | — |

- ここでは答えない問いと所有する後続スライス:
  - 政策の待ち（desired に入ってから発行まで）と S1〜S3・S5: S-9-4a（`STREAMING_S9_PROGRAM.md` §9）。
  - Off の時の費用が 0 か、記録の欠落の数: S-9-4c。このスライスは設定の口だけを作る。
  - 数値の欄が要る形の足し方の実測: S-9-4a（最初に数値の欄を足すスライス）。このスライスは既存の欄だけで足りる場合を実測する。
  - Player で同じ記録が取れるか: S-9-6。
  - span の時計と memory の帰属の修正: 所有者なし（program §12 の未検証に残す）。
  - 保留された unload が実行された事を 1 件の記録で読む口: 後続の入力。このスライスでは、その identity の `PreUnloading` 以降の `ScenePhase` で読む。
  - 要求と phase を `traceId` / `parentSpanId` で結ぶ事（A2 の代替構成の案）: 後続の入力。このスライスは寿命の区切りだけを保証する。戻す契機は、S-9-4a の S2（desired から Stable まで）か実経路の読み手が、要求と phase の正確な対応を要する時。
  - alert の購読者の例外を `AppTelemetry` が握るか、閾値の通知を sink への書き込みの後に動かすか: 所有者なし。program §12 の未検証に残す。このスライスは既存の出方を変えない（I1 の保証の対象外）。
  - `UnloadScene` の `Completed` が実際のアンロードを表すようにする事（`RemoveScene` の側で観測した結果を運ぶ）: 後続の入力。このスライスでは `ScenePhase` で読む。
  - 祖先や子として作られた Scene への保留が消費されずに残る経路（§1 の A2 の事実）: 所有者なし。program §12 の未検証に、読解の結果として残す。このスライスの記録は、その identity への要求が `AlreadyDeferred` を返し続ける形で、これを読めるようにする。
- スライス分割の判断: 契機は「独立した変更理由の混在」（OSM の発行、Level の設定、DebugStudio の読む口）。**分割しない。** program §4 の規則 5 は、観測を DebugStudio で読める所まで通して 1 つと数える。OSM の発行だけのスライスは、問い（DebugStudio で答えられるか）に答えない。Level の設定は 40 行前後で、別のスライスにする費用の方が大きい。実装の順は §4 で OSM、DebugStudio の順に分け、実装の変更が 1,800 行を超える見込みになったら A へ戻して DebugStudio の読む口を分ける。
- 判定定義: GO は、AC1〜AC12 の全部が判定必須テストと検証経路の証拠で確認でき、不変条件 I1〜I4 への違反が無い事。NO-GO はそれ以外。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約:
  - `SceneState` の 14 値を減らさず、並べ替えない。状態の変更は `SceneLifecycleManager` が所有する。
  - 公開 API のログ抽象は `ILogger<T>`。`ZLogger*` 型を公開面へ出さない。
  - asmdef の参照を足さない。Editor の code を Runtime に置かない。
  - Unity 側の C# で `record` を使わない。新規と編集する `.cs` は先頭に `#nullable enable`。
  - 破棄されうる `UnityEngine.Object` の null 判定は `== null` / `!= null`。
  - テストで `Task.Delay` / `Thread.Sleep` を使わない。
  - Contract v3 の kind を増やさない。欠測は key を省く。
  - path は `tools/path-budget.json` の予算に従う。
  - `TelemetryStartType` は連番で、値が名前の配列の添字になる。足すのは末尾の 10 だけである。
  - 参照 0 を削除理由にしない。
- owner が A3 で決めた項目:
  - **U1 省略時の Level の既定を build の種類で変えるか。** 裁定: 推奨案（変える）。owner は別の裁定を示さずに凍結を指示したので、統合担当が推奨案の採用と読んで凍結した（2026-12-02）。
    - 推奨: 変える（AC8 のとおり。debug build は `Verbose`、それ以外は `Summary`）。
    - 理由: `TelemetryLevel` の文書コメントが意図として書いている既定で、今は設定する code が無いだけである。Release の Player が何も設定せずに Verbose の記録（`ProfilerSummary`、`CameraSystemSnapshot`、このスライスの `ScenePhase`）を出し続けるのは、その意図に反する。戻すのは設定の 1 行（`telemetry:level=verbose`）で済む。
    - 影響: Release の Player は、設定しない限り `ProfilerSummary`、`CameraSystemSnapshot`、`ScenePhase`、Verbose の結末を出さなくなる。streaming のセルの要求も Summary では出ないので、診断用の capture は `telemetry:level=verbose` を明示して取る（S-9-6 の Player での確認も同じ）。常時の要約に要る観測は後続で整える。既定を変える事で費用が減ったという主張は、S-9-4c が測るまでしない。
    - 認めない時: 既定は全ての build で `Verbose` のままにし、AC8 の既定の文を「`Verbose`」に変え、`TelemetryLevel` の文書コメントを実装に合わせて直す。Release の既定は、S-9-4c が Summary と Off の費用を測った後に決める。
- A3 で主担当が決めた項目（初稿の未決）:
  - U2 `Stable` に居た時間は記録に出さない。常駐の時間で、ロードとアンロードの段ではない。
  - U3 早い結末の Level を 2 つに分ける。何かを頼んだ結末（`Joined`、`CancelRequested`、`Deferred`）は呼び出しの `telemetryLevel` に従い、Summary でも L2 に答えられる。何もしなかった結末（`AlreadyActive`、`NotManaged`、`AlreadyUnloading`、`AlreadyDeferred`）は Verbose に固定して量を抑える。

## 3. 責務マップ

行数は base の現在値と、読解からの見込みである。

| file | 責務とこのスライスの変更 | 所有者・寿命 | 公開面 | テスト境界 | 現在 → 増分 |
|---|---|---|---|---|---|
| `OneStarMaker/Scripts/Foundation/Telemetry/TelemetryEnums.cs` | name の列挙。`ScenePhase = 10` を足す。編集の時に先頭へ `#nullable enable` を足す | static | public（追加） | `TelemetryContractV3Tests` | 158 → +5 |
| `…/Foundation/Telemetry/TelemetryPayload.cs` | payload の形。`Lifecycle = 5` と `ForLifecycle(targetIdentity, stage)`。constructor が private で、呼ぶ側の Runtime は Foundation の internal を見られないので、factory は public にする | 値型 | public（追加） | 同上 | 268 → +30 |
| `…/Foundation/DebugSocket/DebugTelemetryPayloadV1.Mapping.cs` | wire への写し。`Lifecycle` の case（id 1・2 だけ） | — | public（既存の型） | `TelemetryEnvelopeRoundtripTests` | 70 → +10 |
| `…/Runtime/Telemetry/TelemetryLevelResolver.cs`（新） | 設定の文字列と「debug build か」から、Level と「読めない値だったか」を返す純関数。呼ぶのは Runtime の initializer の 1 箇所で、Foundation の internal は Runtime から呼べないので Runtime に置く | static | internal | 新しい単体テスト（Runtime の `InternalsVisibleTo`） | 0 → 45 |
| `…/Runtime/Bootstrap/AbstractApplicationInitializer.cs` | 起動時に Level を設定する 1 箇所（Thresholds の隣）。`Debug.isDebugBuild` を読んで resolver に渡す。読めない値の warning は、同じ method で LoggerFactory を作った後に 1 回出す | 既存 | 変更なし | 既存の起動のテスト | 1,486 → +12 |
| `…/Runtime/SceneSystem/SceneLifecycleManager.cs` | 任意の通知先（internal の interface 1 つ）へ、状態を書き換えた後に、終わった状態と居た時間（tick）を渡す。今の phase を閉じて同じ通知先へ渡す口（2 回呼んでも 1 回しか渡さない。状態は変えない）。通知の例外は握って遷移を止めない。既存の `_lastPhaseElapsedMs` の行は変えない | Scene ごと | internal | `SceneLifecycleManagerTests` | 113 → +40 |
| `…/Runtime/SceneSystem/Diagnostics/SceneTelemetry.cs`（新） | 観測モデル（結末の列挙、phase の値）と、それを `TelemetryRecord` に写す薄い adapter。identity を持つ phase の通知先（Scene ごとに 1 個）。SceneDirector の状態を持たない。namespace は `OneStarMaker.Runtime.SceneSystem` | static と、Scene の寿命の通知先 | internal | 新しい単体テスト | 0 → 160 |
| `…/Runtime/SceneSystem/SceneDirector.cs` | `_inFlightAddScenes` の completion が先発の結末を運ぶ型になる（field の型だけ） | SceneDirector | 変更なし | Scene のテスト群 | B が着手時に現在値を記録 → +5 |
| `…/Runtime/SceneSystem/SceneDirector.Loading.cs` | `AddSceneCore` が結末を返し合流者は `Joined` を書く。`Show`、finally の `Hide` と `NotifyBottleneck` の例外は base の順序のまま伝搬し、その後の cleanup / `FinishSpan` を追加実行しない。既存 `FinishSpan` に到達する経路には `stage` を付け、alert の例外優先順位を維持する。Scene 生成時に通知先を付ける | SceneDirector | 変更なし | 同上 | 747 → +70 |
| `…/Runtime/SceneSystem/SceneDirector.Unloading.cs` | 早い return の 5 経路で記録を書く。`LoadCts.Cancel()` の周りに、`Failed` を書いて投げ直すだけの `try` / `catch` を置く。`Joined` を判定する。通常の結末に `stage` を付ける。`finally` の通知例外時は base と同様に `FinishSpan` に進まない。除去の 2 箇所で最後の phase を閉じる | SceneDirector | 変更なし | 同上 | 478 → +65 |
| `tools/DebugStudio/src/DebugStudio.App/Core/Services/TelemetryRecordExportMapper.cs` | 形 5 の名前 | — | — | `DebugStudio.App.Tests` | 187 → +1 |
| `…/DebugStudio.App/Core/Formatting/DebugStudioTextFormatter.cs` | 1 行に `target=` / `stage=` | — | — | 同上 | 227 → +10 |
| `…/DebugStudio.Cli/Offline/TelemetryNdjsonReader.cs` | 読み込みの検査（UTF-8、schema、重複）の loop は 1 つのままにし、session を選ぶ条件、file の開き方（共有）、書きかけの最後の行の扱いを呼ぶ側が渡す。`LocatedTelemetry` が元の行を持つ。「両方の session に行が要る」検査は `compare` の側へ移す | — | internal | `DebugStudio.Cli.Tests` | 276 → +50 |
| `…/DebugStudio.Cli/Offline/CompareCommand.cs`、`CompareArguments.cs`、`CliArgumentParser.cs` | reader から移した検査を持つ。`--input` の検査を `telemetry` と共有する（複製しない）。usage の文言 | — | internal | 同上 | B が着手時に現在値を記録 → 合わせて +30 |
| `…/DebugStudio.Cli/Offline/TelemetryQueryCommand.cs`（新）と `TelemetryQueryArguments.cs`（新） | `telemetry` の引数と、絞り込みと出力（元の行をそのまま出す） | — | CLI | 同上 | 0 → 190 |
| `…/DebugStudio.Cli/Offline/RunComparison.cs` | `SceneLoad` の所要の集計から `stage` が `Joined` の行を外す。`SceneDescription` の文言に、合流の呼び出しを含まない事を足す。report の版は変えない | — | — | 同上 | 115 → +8 |
| `…/DebugStudio.Cli/Program.cs`、`README.md` | 入口の分岐と、読む口・`stage` の語彙の説明 | — | CLI | — | 71 → +4、147 → +45 |
| `unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md`、`12-telemetry.md` | name、形、結末の語彙、phase の読み方、Summary の時に残る物、相関で保証する範囲、時計、Level の設定 | — | 公開文書 | docs-audit | — |

- 製品 code の増分は 730 行前後、test は 700 行前後の見込み。
- **行数の警報と非分割の判断:** 新規の 4 file はどれも 200 行未満。`SceneDirector.Unloading.cs`（478 → 約 545）は 500 を超える。`SceneDirector.Loading.cs`（747）と `AbstractApplicationInitializer.cs`（1,486）は既に超えていて、変更が入る。3 つとも分割しない。`SceneDirector` の 2 つは既存の partial の切り方（ロード / アンロード）に沿った計装で、足すのは「どの結末か」を `SceneTelemetry` へ渡す行と、既存経路の結果を合流者へ伝える変更である。base で `FinishSpan` に到達しない例外出口へ記録を届かせる包みは除く。記録の組み立ては `SceneTelemetry` に出すので、要求の制御と別の変更理由は同じ file に増えない。initializer は既存の Thresholds の設定の隣の数行で、決め方は resolver にある。
- **`RuntimeTelemetryMetadataFactory` は変えない。** `CreateTimingMemoryTelemetry` は `stage` の引数を既に持つ（初稿はこれを足す計画だった）。
- **既存の閾値 `TelemetryThresholds.ScenePhaseMs`（利用者なし）は使わない。** phase に Bottleneck を付ける判断はこのスライスの問いに無い。参照が無い事を理由に消さない。
- **配置の理由:** 結末と phase の語彙は SceneDirector の知識なので `SceneSystem/Diagnostics/` に置く（既存の `SceneDirectorDebugSnapshot` と同じ場所）。`TelemetryRecord` への写しを同じ file に置くのは、利用者が telemetry の 1 つだけだからで、pull の写しや test 用の読み口が要る時に分ける。`SceneDirector` の partial に結末の分岐を直接書かず、「どの結末か」を 1 行で渡す形にして、要求の制御と記録の組み立てを分ける。
- **`SceneLifecycleManager` に通知を置く理由:** 状態の変更が必ず通る 1 箇所で、`OnSceneEvent` の通知のずれに影響されない。`SceneBase` の中で進む遷移（`PreLoading` → `PreLoaded` 等）も同じ所を通る。通知先は SceneDirector が Scene の生成時に付け、Scene の寿命で消える。
- **依存:** 新しい asmdef の参照は無い（`OneStarMaker.Runtime` は既に Foundation の Telemetry を参照している。B が着手時に確かめ、足りなければ A へ戻す）。

## 4. 実装計画

- 変更対象: §3 の表。
- 順序:
  1. Foundation: name、形、mapping と、その単体テスト。
  2. SceneSystem: lifecycle の通知、`SceneTelemetry`、要求の結末、phase。Scene のテスト。
  3. Runtime: Level の決め方（`TelemetryLevelResolver`）と単体テスト、起動時の Level の設定。
  4. DebugStudio: mapper、formatter、reader、`telemetry`、`compare` の絞り込み。`dotnet test`。
  5. 文書: Architecture §28・§12、CLI の README、program §3.1。
- Phase B から Phase A へ差し戻す条件:
  - asmdef の参照、§3 に無い公開の型、`SceneState`、`SceneEvent` の変更が要ると分かった。
  - 「同じ identity の寿命は重ならない」が成り立たない経路が見つかった（相関の前提が崩れる）。要求の行の位置が前後する事は、これに当たらない（§2 の相関）。
  - yaml の欄、Contracts の生成物、Elastic の template の変更が要ると分かった。
  - I4 の対象に結末を 1 件出すために、§3 に書いた範囲（`LoadCts.Cancel()` の記録して投げ直す catch、in-flight completion が結末を運ぶ事、`AddSceneCore` が結末を返す事、`_inFlightUnloads` を読む判定）を超えて要求の制御を変える必要が出た。base で `FinishSpan` に届かない例外に記録を足す包みは設けない。
  - 実装の変更が 1,800 行を超える見込みになった。
- 対象外を維持する方法: `Streaming/`、`AssetManagement/`、`Debug/Profiler/`、SampleGame、`tools/Harness/` を変更しない。`protocol/debugsocket/` と `DebugStudio.Contracts` と `elastic/` を変更しない。変更が要る時は差し戻す。

## 5. テストとレビュー計画

- 単体テスト:
  - `TelemetryLevelResolver`: 3 つの値、大小文字、省略、空文字、読めない値、debug build かどうか。
  - `SceneTelemetry`: 結末と phase から作る record の name、kind、形、`stage`、Level、旧 flat の欄が欠測の値である事。
  - `SceneLifecycleManager`: 通知の順と値、通知が状態の書き換えの後に来る事、`None` と `Stable` からの遷移で出さない、今の phase を閉じる口が 2 回目に何も渡さない、通知先の例外で遷移が止まらない、通知先が無くても動く。
  - envelope の往復: 形 5 が id 1・2 だけを持つ。
  - DebugStudio: mapper の形名、formatter、`telemetry` の引数と絞り込みと exit、書き手が開いた file の読み、書きかけの最後の行、`sessionId` の無い行、`compare` が `Joined` だけを外す事と既存の `compare` の test。
- 差し戻し中の起点 `-Filter`: `pwsh tools/run-tests.ps1 -Filter 'OneStarMaker\.Tests\.(Scene|Foundation)\.'`（名前空間は B が実際の物に合わせる）。DebugStudio は `dotnet test tools/DebugStudio/DebugStudio.sln --filter "FullyQualifiedName~Telemetry|FullyQualifiedName~Cli"`。
- 判定必須テスト（GO 候補 head）: 全 EditMode 回帰（`pwsh tools/run-tests.ps1`）、`dotnet test tools/DebugStudio/DebugStudio.sln` の全件、`pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`。
- 全 EditMode 回帰の適用除外: なし
- 統合・Unity テスト: AC1〜AC5 は既存の `TestableSceneDirector` と `FakeTelemetrySink` の上の EditMode テストで閉じる（合流は `SceneDirectorConcurrentAddSceneTests`、取消は `SceneDirectorCancellationTests`、失敗は `SceneDirectorFailedLoadCleanupTests` の形に足す）。待ちは既存の gate（`UniTaskCompletionSource`、`SceneLoadGates` 等）で作り、新しい `Deferred` の test は `UniTask.Yield()` の回数に頼らない。足す test double: 例外を投げる sink、例外を投げる alert の購読者、`Show` で token を待つ `ILoadingDisplay`、`Hide` で例外を投げる `ILoadingDisplay`、`Show` を gate で止められる `ILoadingDisplay`（待つ間に別の要求が除去を終える場合）、取消の callback で例外を投げる PreLoad の hook。 revision 1 では base と新 head で `Show` の取消・非取消、finally の `Hide`、Add / Unload の `NotifyBottleneck`、body と `FinishSpan` alert の競合を比較し、例外、呼び出し列、CTS 切断・dispose の到達有無、alert 回数、対象要求の件数を検証する。既存記録経路と `Cancel()` callback 例外の 1 件も回帰確認する。
- revision 1 の失敗経路テストでは、非 throw の alert 購読者でも新しい alert の不在を確認する。先発の欠測と合流者ごとの `Joined` / false を区別し、同じ identity の全行を 0 件と扱わない。Unload の `Show` / `Hide` の既存 `Failed` も確認する。AC5(e) の不合格は新規計装に起因する例外であり、先発の既存 `FinishSpan` に由来する伝搬は除く。
- 操作・実行時・目視条件の検証経路:
  - **AC11（実経路）。** 担当: 動作確認の実行担当（B と別の session が望ましい。判定の入力にするなら B 以外）。環境: 対象 head の検証用の checkout、Windows、Editor。手順は `tools/Harness/README.md` の「実機の検証の scenario」の基盤の上に case を 1 つ書く（`scenario-editor-smoke.ps1` の形）。
    1. `Start-ScenarioHelper` で DebugStudio を `--listen` で起動し、起動の直前の時刻を控える。保存先は既定の `LocalAppData/DebugStudio/telemetry` である（起動時に変える口は無い）。
    2. `Start-ScenarioEditor` で Editor を起動し、installed の `spring-planner-whitebox` の Built Play を始める（[STREAMING_REFERENCE_FLIGHT_SPIKE.md](STREAMING_REFERENCE_FLIGHT_SPIKE.md) §2.1 の経路）。
    3. `Send-ScenarioEditor` で `UICommon` の `start-button` へ `NavigationSubmitEvent` を送り、`Wait-ScenarioEditor` で InGameSession と `Spring_Cell_0_4` の Stable を待つ。
    4. 保存先の file のうち、最終更新が 1 で控えた時刻より後の物を全て `--input` に渡す（書き手はその日の既存の file へ追記するので、run ごとの新しい file は無い）。`Invoke-ScenarioCommand` で `debugstudio-cli telemetry --input <file>... --target Spring_Cell_0_4 --name ScenePhase` を実行し、`timestampUnixTimeMilliseconds` が 1 の時刻以後の行の `sessionId` を取る。1 種類でなければ、基盤の不備（下の (a)）として止める。同じ `--input` に `--session <その sessionId> --target Spring_Cell_0_4` を付けて実行し、出力を `Save-ScenarioArtifact` で保存する。
    5. Editor を止める。
    - 観測と合否: 4 の 2 回目の出力に、`ScenePhase` のロード側の 6 行が状態の順で `producerSequence` が増える並びであり、`SceneLoad` の `Completed` が 1 件以上ある事（値の検査。画像は使わない）。
    - 保存する証拠: CLI の出力、保存された NDJSON、`driver.jsonl`。C / C' へは evidence bundle で渡す。
  - **AC10（パネルの表示）。** formatter の単体テストで閉じる。目視は求めない。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点:
  - Built Play と `--listen` の接続、`start-button` での入場は 2026-12-01 に 1 回確かめた（spike §2.1・§2.5）。
  - 読解で確かめた（2026-12-02）: DebugStudio の telemetry の保存先を起動時に変える口は無い（`AppCompositionRoot` が引数なしの `TelemetryPersistencePathPolicy` を作る）。case は既定の保存先の、run の開始より後に作られた file を読む。保存先を変える口はこのスライスで足さない。
  - **未確認。初回確認は Phase C:** (a) 既定の保存先に別の DebugStudio の run の file が同時に増える環境で、対象の file を取り違えないか（`--session` で絞って確かめる）。(b) Harness の helper として起動した DebugStudio を止める公開の口が無い（spike §2.5）。case の終わりの `-KillOnTimeout` で止め、`forced` と記録されるのを受け入れる。保存の flush が足りず行が欠ける時は、基盤の不備として分けて報告し、helper の終了口を足すかを A へ戻して決める。(c) 書き手が開いている file を CLI が読めるか（`File.ReadAllBytes` は書き手の handle と競合する読み。B が共有で開く実装と単体テストを足す）。
- 人間の判断が必要な条件と合意した担当・証拠の受け入れ方: なし
- 高コスト証拠: なし（AC11 は Editor の Play 1 回で、取り直せる）
- 判定 C の照合 script の方式: なし（AC11 の照合は CLI の出力の行の有無で、判定 C が目で読める量である）
- 機械検査: `contract-audit.ps1`、`docs-audit.ps1`、path 予算。
- A0/A1 主担当・モデル・ベンダー: A3 の統合担当は初稿の起草に関与しておらず、起草の担当を確認できていない。凍結の時点でも確認できていない。
- revision 0 の C' 用担当の記録（revision 1 の割当ではない）: A2 と A3 の統合は Anthropic 系だけを使った（§5.1）。A2 で使っていない系列は OpenAI 系と xAI 系である（初稿の起草が使った系列を除く）。外部計画レビューは OpenAI 系（web の GPT）が行ったので、OpenAI 系は Phase A に関与済みである。cursor[bot] のレビューは届かなかったので、xAI 系は関与していない。C' の担当は開始時に、その時点で使える未関与の系列から選ぶ。
- 独立性の強化条件を満たせない場合の理由: 未関与の系列がその時点で使えなければ、Phase A〜C に関与していない新しい session で行い、`独立性制約あり` と記録して owner が採否を判断する。

### 5.1 revision 1 の A2 所見と採否

- アーキテクチャレビュー: 固定 HANDOFF copy SHA-256 `46A9126A75205E2545757705CCB568B4A552BA24E160EAFD6858C0DF282D3FB3`。旧 AC と改訂 overlay の矛盾を blocker と指摘。採用し、§2〜§5 の本文を改訂した。再レビューは copy SHA-256 `D8D4D46902DCCEA2DF9533F85EA90C943C27CBA03B85007532BADEBAAC2DB9E3` と base `cde54c45` の clean な checkout を入力とし、主要な矛盾の解消を確認。残る旧「包み」の行数判断と引継ぎ票の不足を指摘し、採用して修正した。いずれも静的レビューでテスト未実施。
- 目的レビュー: 旧目的・利用者の原文 hash `CE603703A0AEFF1F129724E69E5ADE35A8B4FFE3110390928717DB759AB8FF02` は全要求の結果対応を提案。owner の欠測許容方針と抵触するため今回採用しないが、欠測した要求は記録だけでは判定できない未知を目的と公開契約に残す。改訂した目的・利用者の原文 hash `C635FA90FF07C7568A2AE36EF9E198E631BC47AAC368AEA4C2DC33B22FF60C86` に対する再レビューは、記録欠落を成功・未要求と扱わないこと、記録済みの語彙・粒度・CLI が読めることを提案。採用し、欠測の限界と既存の読み取り条件を維持する。目的改稿の文言は 2026-12-03 に owner が明示承認した。
- 代替案: 新 ID / 専用 recorder 等は変更範囲が大きいため今回採用しない。欠測した要求を識別できる仕組みは本 revision の保証に含めない。
- 担当モデルと独立性: revision 1 の A1 草案は GPT-6.1-Terra、アーキテクチャ初回・再レビューは GPT-6-Luna、目的レビュー初回と代替案は GPT-5.6-Luna、目的再レビューは GPT-6.1-Terra。別担当のレビューだが全て OpenAI 系列であり、目的再レビューは起草と同じモデルであるため独立性に制約がある。revision 0 の担当履歴と分けて扱う。

- **A3 統合（統合案、未凍結）:** 統合担当は Claude Opus 5.5 / Anthropic の新しい session（revision 1 の起草と A2 に関与していない）。採否を左右する根拠は base `cde54c45` の code で確かめた: `AddSceneCore` の `Show` は `try` の外、`finally` は `Hide` → CTS の切り離しと dispose → memory 判定と `NotifyBottleneck` → `FinishSpan` の順で、`Hide` / `NotifyBottleneck` が投げると以降へ進まない。`UnloadScene` の `finally` も `NotifyBottleneck` が `FinishSpan` より先。現 head `e2edc9fc` の実装が base の順序を変えている箇所（`Show` の記録用 catch、`Hide` / `NotifyBottleneck` の例外を保持して cleanup と `FinishSpan` へ進める包み）が、§3 / §4 の撤回対象と一致することも確かめた。
  - A2 の採否は上の各項のまま確定した（アーキテクチャの 2 件は採用、目的レビュー初回の全要求の結果対応と代替案の新 ID / 専用 recorder は不採用）。
  - 統合で閉じた読みの分かれ（採用）: base の `UnloadScene` は `Show` と `Hide` を `try` の内側で待つので、その例外は今も `Failed` が 1 件出る。「`Show` の例外は記録しない」が Unload にも及ぶと読むと AC4 の期待が変わるため、I4 と「記録が出ない呼び出し」を `AddScene` の `Show` と `AddSceneCore` の finally の `Hide` に限定し、`SceneUnload` の `Failed` に `Show` / `Hide` の例外を含むと書いた。base の挙動を書き下しただけで、合否の向きと配置・依存・所有・寿命は変えないので、A2 観点の再レビューは行わない。
  - 目的レビューのやり直しの担当は起草と同じモデルの別担当で、`独立性制約あり`。上の記録には改訂後の 2 欄の原文の hash がある。入力がその原文だけだった事は、統合担当は記録の外で確かめていない。
  - 目的改稿の文言: owner が 2026-12-03 に明示承認（統合担当の確認への回答）。
  - 統合案の時点では Draft PR の外部計画レビューと owner の凍結判断が残っていた。

- **外部計画レビュー（PR #234、head `7e24d63f`、コメント #7383174566）:** revision 1 の方針を支持、P1 は計画上解消、追加 blocker なし。実装は未修正。指摘された既存テストの更新、非 throw 購読者での alert 回数、CTS cleanup 順、Unload の Show / Hide の Failed、先発欠測時の合流者 `Joined` / false、AC4 と AC5(e) の読み、公開文書と旧証拠の扱いを採用した。AC3–5 と §5 に読みを明示し、草案時点の記述を現状へ更新した。受け入れ条件の意味・合否を変えず、配置・依存・所有・寿命も変えないため A2 観点の再レビューは行わない。外部担当は Unity / DebugStudio と生証拠を実行・独立照合していない。
- **A3 凍結（2026-12-04）:** owner が当該レビューを確認し、必要な修正を行った上での凍結を指示した。revision 1 を凍結し、次担当は新規 session の Phase B。旧 C/C′ は revision 1 の合格ではない。

### 5.1 revision 0 の A2 と A3（履歴。§8 まで同様）

- **A2 の入力版:** 固定 base `cde54c4543c760127cc06059146fa00adfa225d1` の clean な detached checkout と、HANDOFF の固定 copy（sha256 `2215fced747eff9cd6d7eb565a97d64f12da0bf1636104e7ca27d8bee16efffa`）。アーキテクチャゲートと不変条件の担当は、HEAD、clean、hash を自分で照合してから読んだ。同一 PC なので commit は切っていない。4 件は互いの指摘を見ていない。担当は 4 件とも新しい subagent（Claude Opus / Anthropic）で、起草にも統合にも関与していない。
- **目的レビュー。** 入力は §1 の目的と利用者の原文だけ（sha256 `ce603703a0aeff1f129724e69e5ade35a8b4ffe3110390928717db759ab8ff02`）。tool を使わずに回答した。
  - 保証すべき事 9 件のうち、段ごとの所要と Scene の特定、要求ごとに結末が 1 つ、ゲーム側の計装なし、保存した記録だけで読める、機械が読める固定の語彙、変更の前後で同じ形、接続中の値を読める、の 7 件は初稿が既に持つ（I4、S1〜S6、AC9、AC10）。
  - 採用: 「要約で何が残るかを明示する」。§2 に「Summary の時に残る物」を足し、U3 の Level の分け方を決めた。
  - 不採用: 「どの粒度で記録したかを記録自体から分かるようにする」「記録が空の時に、設定か事故かを区別する」。`off` は何も出さない設定なので、記録からは区別できない。設定した値は `AppConfig` の側で確かめる。「`off` の負荷をほぼ無くす」は S-9-4c が測る（初稿のまま）。
  - 作らない物 8 件は、初稿の対象外と食い違わない。「比較・回帰判定の機能を足さない」に合わせ、`compare` の変更は、新しい行が既存の集計を変えないための除外だけにした（AC6）。
  - 目的と利用者の文言は変えていないので、やり直しは要らない。
- **アーキテクチャゲート。** 7 項目のうち、Policy と I/O の分離、単体テストの可能性は問題なし。指摘は 8 件。
  - 採用（設計が成り立たない）: F1 internal の `TelemetryLevelResolver` を Foundation に置くと Runtime から呼べない。Runtime へ移した。
  - 採用: F2 `Joined` の `isSuccess` を先発の成否にするには in-flight の completion が結末を運ぶ必要がある。§3 と §4 の差し戻し条件に書いた。F3 最後の phase の時間の所有が 2 か所に割れる。`SceneLifecycleManager` に閉じる口を置いた。F4 `RuntimeTelemetryMetadataFactory` の `stage` の引数は既にある。変更から外した。F5 reader に `compare` の session の選び方が入っている。検査を `compare` の側へ移し、出力は元の行、書きかけの最後の行は飛ばすと決めた。F6 `Joined` の行が閾値の判定で Bottleneck と警告に入る。新しい行は `WriteRecord` で出す。F7 行数の警報の判定が事実と合わない。§3 に非分割の根拠を書いた。
  - F8 の提案: (a) `--input` の検査の共有、(d) 旧 flat の欄の 0、(e) `#nullable enable`・namespace・file 名は採用。(c) 既存の `ScenePhaseMs` は使わないと決めた。(b) の report の版の更新と、外した行の数の報告は不採用（外すのは新しく出る `Joined` の行だけで、既存の集計の意味は変わらない。文言だけ直す）。
- **不変条件を破る順序と、受け入れ条件の読み違い（引継ぎ票の 3 役に足した 1 件）。** 計画の変更は実装済みと仮定して問うた。
  - I1: 新しい行を `FinishSpan` で出すと、alert の購読者の例外が合流者へ新しく出る。AC5 の「sink が例外を投げる」は registry が握るので失敗経路を検証しない。採用（出し方を `WriteRecord` に決め、AC5 に (a) と (e) を足した）。`StartSpan` が ambient の span を書き換える件（推測を含む）も、span を開かない事で避けた。
  - I2: `compare` の Bottleneck の件数が増える。採用（同上。AC6）。古い capture と新しい capture を比べた時の診断の追加は不採用（`Joined` だけを外すので、既存の経路の行は今までと同じ集団である）。
  - I3: `Joined` の待ちの間の memory を測らずに delta 0 と書く事になる。採用（memory を測らない記録は `Lifecycle` の形にした）。
  - I4: `Show` の待ちの中の取消で記録が 0 件。`finally` の `Hide` と `NotifyBottleneck` の例外で記録が出ない。採用（§3 の包み、AC3）。
  - 現況: 状態の変更が `TransitionTo` の 1 箇所を通る事と、寿命が重ならない事は成り立つ。「`producerSequence` の順に、ロードの要求、phase の列、アンロードの要求が連続する」は成り立たない。採用（相関を寿命の区切りだけの保証に書き直した）。
  - 戻り方の漏れ: `AddScene` 9 件、`UnloadScene` 6 件。結末の定義を出口で決める形に直し、`AlreadyActive` を「Initializing か Stable」に、`_inFlightUnloads` への合流を `Joined` に、保留済みを `AlreadyDeferred` に分けた。戻らない呼び出しは記録が出ない物として書いた。保留が消費されない既存の経路は直さず、後続へ送った。取消の後始末が例外を投げた時は `Canceled` のままと決めた（出口で分けるための `try` を足さない）。
  - 受け入れ条件: AC1（Level と対象の Scene）、AC2（identity）、AC3（`isSuccess` の読み）、AC4（取消が効かない時と identity）、AC5（比べ方）、AC8（空文字、debug build の判定、warning の出し先）、AC9（書きかけの行、0 件、重複）、AC11（追記される file と session）を採用して直した。AC6 の「行ごとか capture ごとか」は、外す規則を行の `stage` だけにして解消した。
  - 検証経路: 既存の test の基盤は実在し、gate で閉じられる。足す test double を §5 に書いた。
- **A0 だけからの代替構成（高リスク）。** A0 の抜き出し（sha256 `854c94a6b50ca91f477e81273bf3e996eedc08565da8b846d36aead822bb56f3`。§1 の目的・利用者・対象外・現況、§2 の問い、後続へ送る問いのうち初稿の設計に触れない 4 件、実装制約。UC の表と未決事項は渡していない。「足すのは末尾の 10 だけ」「AC11」の語は残った）と固定 base だけを読んだ。
  - 初稿と同じ結論: 段は独立した記録にして `SceneLifecycleManager` で取る、結末は既存の `SceneLoad` / `SceneUnload` の `stage` に入れる、欄は足さず name と形を 1 つずつ足す、`OnSceneEvent` は使わない、寿命の ID は足さない。
  - 採用: 今は記録が出ない経路を `WriteRecord` で出す。`Show` の失敗を拾う。通知は状態の書き換えの後。最後の phase を閉じる口。保留済みを別の結末にする。何かを頼んだ結末は呼び出しの Level に従う。書きかけの最後の行を飛ばす。`compare` から外すのは `Joined` だけ。phase は状態に居た時間で hook の時間ではない、という読み方を契約に書く。
  - 不採用（後続の入力）: 要求と phase を `traceId` / `parentSpanId` で結ぶ案。`ScenePair` と保留の集合に要求の link を持たせ、6 箇所の追加と削除を揃える必要があり、SceneDirector の状態が増える。L1 と L2 は寿命の区切りと要求ごとの結末で答えられるので、正確な対応が要ると分かった時に足す（§2 の後続）。
  - 不採用: 保留の実行を 1 件の記録にする（初稿のとおり phase で読む）。結末を導く `scenes` の CLI（`telemetry` で絞った行で足りる）。`Stable` の滞在の記録（U2）。読めない値で起動を止める（初稿のとおり warning と既定）。
  - owner の項目へ: Level の既定を全ての build で `Verbose` のままにする案は、U1 の「認めない時」として書いた。
- **A3 統合担当・モデル・採否:** Claude Fable 5.2 / Anthropic（owner の指定）。A2 の指摘の根拠のうち、採否を左右する物は base の code を自分で読んで確かめた（`SceneDirector.Loading.cs` の `AddScene` と `AddSceneCore`、`SceneDirector.Unloading.cs` の `UnloadScene` と除去の 2 箇所、`SceneLifecycleManager.cs`、`AppTelemetry.cs` の `FinishSpan`・`WriteRecord`・registry・alert、Foundation の `AssemblyInfo.cs`、`RuntimeTelemetryMetadataFactory.cs`、DebugStudio の writer・reader・`RunComparison`・mapper）。採否は上の各項のとおり。統合案は A2 の後に変えた設計（出し方、結末の語彙、相関、reader の分け方）を含むが、変更後の独立した再レビューは、外部計画レビューの 2 巡（下）だけである。
- **外部計画レビュー 1 巡目（PR #234、対象は head `5c577374`）。** owner のアカウントから投稿されたレビュー。担当は web の GPT（OpenAI）で、owner が伝えた。モデルの版は確認できていない。結論は「目的と構成は支持。凍結前に P1 の 2 件を解消」。2 件とも統合担当が base の code で確かめ、採用した。採否は owner の凍結の指示で確定した。
  - P1「I1 と I4 を今の `FinishSpan` のままでは同時に満たせない」: `FinishSpan` は閾値の通知を sink への書き込みより前に呼ぶので、購読者が投げると記録が出ない。足した `finally` の中で購読者が投げると、先に出ていた例外が置き換わる。Level で落とす時は通知より前で戻るので、Level で例外の有無が変わる。`LoadCts.Cancel()` の同期の callback が投げると、`CancelRequested` と書いた後に例外で抜ける。採用: alert の購読者が投げる既存の経路を I1 と I4 の保証の対象外と明記し、包みは先の例外を置き換えない形にした。`CancelRequested` は `Cancel()` が戻った後に書き、投げた時は `Failed` にした。AC3〜AC5 に場合を足した。既存の alert の出方の修正は後続へ送った。
  - P1「寿命の区切りと要求の対応を混同しない」: 「要求の行を直前に始まった寿命に対応させる」は、直前に書いた反例で誤って結ぶ。`Show` を待つ間に別の要求が除去を終えると、後発の `UnloadScene` は何もせずに戻り、「実際にアンロードした」を満たさない。L1 の「受付から Stable まで」は span の所要と同じ値ではない。採用: 対応の規則を削除して別々に読む契約にした。`SceneUnload` の `Completed` を「例外なく戻った呼び出し」に限定した。L1 と S2 に対して読める範囲を §2 と AC12 に書いた。
  - U1（非ブロッカー）: build の種類で既定を変える案に賛成。診断用の capture は明示の Verbose で取る事と、費用の主張を S-9-4c までしない事を U1 に足した。
  - 影響する A2 の観点の再レビュー: 行わない。変更は、保証の範囲を狭めて明記した事、結末の定義を code の出口に合わせた事、誤った読み方の規則の削除で、配置・依存・所有・寿命は変えていない。包みが 1 つ増えた（`Cancel()` の周り）が、§3 の他の包みと同じ「記録して投げ直す」形である。
  - cursor[bot] のレビューは依頼したが、届かなかった（「Taking a look!」の返信だけで、本文もインラインも 0 件）。owner が待たない事にした（2026-12-02）。
- **外部計画レビュー 2 巡目（PR #234、対象は head `fb69c0d7`）。** 1 巡目と同じ担当の再レビュー。結論は「前回の P1 の 2 件は解消。追加のブロッカーなし。U1 は推奨どおり。凍結と Phase B への移行を支持」。新しい裁定と A2 の再レビューは求めず、B と C で揃える読み方を 3 件挙げた。凍結の前なので、3 件とも本文に書いた（採用）。
  - AC5 (e) の「例外が出ず」は、新しい計装が自分で例外を出さないという意味である。先発の既存の `FinishSpan` の例外が合流者へ伝わる事と、既存の `AlreadyActive` の span は対象外。§3 の先の例外の保護は、今は `FinishSpan` に届かない `Hide` / `NotifyBottleneck` の経路に限る。AC5 と §3 の文を直した。
  - `Cancel()` の同期の callback の例外による `Failed` は、`WriteRecord`、`Lifecycle`、呼び出しの `telemetryLevel` の経路である。§2 の「出し方」に書いた。
  - L1 の phase の和は、Stable に達した事を別に確かめられる寿命での和である。`ScenePhase` は、どの API の呼び出しがアンロードしたかを保証しない。受付から Stable までの厳密な計測は未提供として harvest する。§2 と AC12 に書いた。
  - 影響する A2 の観点の再レビュー: 行わない。3 件とも既にある条件の読み方を狭く確定しただけで、配置・依存・所有・寿命と、条件の合否の向きを変えていない。
- **A3 の凍結（2026-12-02）。** owner が 2 巡目の後に凍結を指示した。対象は revision 0（この commit の本文）。U1 は推奨案。次の担当は Phase B。凍結の後に設計判断を変える時は、Phase A を revision 1 として再開する。

## 6. Phase B 実装結果

### Revision 1

- P1 の記録用 catch と finally の例外保持を除き、base の Show / Hide / memory alert / FinishSpan の順序を復元。Architecture §28 と program L2 に欠測と読解限界を追加した。既存の Show 取消・Hide 失敗テストを改訂し、Show 非取消、合流、Unload Show / Hide、メモリ alert、body と span alert の競合、finally Hide 後の linked CTS の挙動を検査するテストを追加した。Cancel callback の既存テストは維持した。
- `pwsh tools/contract-audit.ps1`: errors 0 / warnings 0。`pwsh tools/docs-audit.ps1`: errors 0 / 既存 harvest warnings 3。`dotnet test tools/DebugStudio/DebugStudio.sln --nologo --filter "FullyQualifiedName~Telemetry|FullyQualifiedName~Cli"`: 226 passed、exit 0。
- Unity Editor のコンパイル、Unity batch tests、base / 新 head の例外順序の実行比較、追加テストの実行、AC11 は未実施。静的な base 照合とテスト追加は実測の代替ではない。特に CTS の切断・dispose の到達と alert 回数を Phase C で比較確認する。revision 1 の Phase B snapshot はローカル固定済み、受取未確認。

### Revision 0（履歴）

- 実装担当: Codex / OpenAI。Scene の phase と要求の結末、Level 設定、DebugStudio の表示と保存 file の CLI を追加した。`SceneDirectorTelemetryTests` に phase、通常と合流、保留・再要求、Off・Summary、sink と表示の失敗を追加し、取消の test と wire roundtrip を拡張した。
- `dotnet test tools/DebugStudio/DebugStudio.sln --nologo`: 全件成功。`pwsh tools/contract-audit.ps1`: errors 0、warnings 0。`pwsh tools/docs-audit.ps1`: errors 0、既存の harvest 警告 3 件。Unity 6000.6.9f1 Editor のコンパイルは成功。
- Unity EditMode テストと AC11 の実経路は未実行。Phase C の判定必須テストと動作確認へ渡す。全出口・例外順序の実行結果はまだ得ていない。
- §3 の既存 `SceneDirector.Loading.cs` / `Unloading.cs` と initializer は既存責務内の計装に留め、記録の作成は SceneTelemetry に置いた。追加テストは既存 fixture の肥大を避け別 file にした。

### 動作確認

- **Revision 1 AC11 再取得（2026-12-04）:** 別 session の実行担当（GPT-6-Luna / OpenAI）。前回の timeout は成否不明のまま保持し、終了した旧 process とは別の run `s94b-ac11/rev1op2` で再観測。attempt 1 は Play 要求に至らず終了。attempt 2 は既存 Pipeline の `editor_play` を 1 回実行し、Play・Title start・InGameSession と Spring_Cell_0_4 の Stable を観測した。CLI 2 回とも exit 0、run 開始後の session は 1 種、6 phase は順に sequence 137、138、139、140、142、143、同 identity の SceneLoad Completed 1 件。case-end は ok、Editor exit 0 / forced false、helper exit -1 / forced true、checkout 復元を確認。生証拠は同一 PC の `ac11-revision1-recovered-run.md` にローカル固定済み（未昇格）、別 session の進行担当が fetch、38 file の hash・run/head・CLI と session を照合した。判定担当の受取・判定は未完了。

- **Revision 1（2026-12-04）:** 別 session の実行担当（GPT-6-Luna / OpenAI）が対象 head `f9c194713c092dffdc18ebe6e8213d3fc1e9b1fc` で Phase A / B snapshot を fetch し、Phase A manifest と Phase B の 3 file の hash・版・内容を照合した。専用 checkout で DebugStudio Release build は exit 0。Unity 6000.6.9f1 の Editor は ready に到達した。
- AC11 の Built Play 開始 eval は Pipeline の `Main thread operation timed out after 5000ms`、応答 exit 6、処理の成否不明。期待値との差は観測できず、Play 到達・CLI 出力・NDJSON は未取得。`editor-eval-facts.md` に従い同じ処理を再送していない。**未実施: AC11 の実操作・値の観測と判定用証拠。** run の driver は case failure を記録し、Editor は exit 0 / forced false、helper は exit -1 / forced true、checkout は復元を確認した。新 head の compile 成功は確定していない。失敗 run の原記録はローカル固定済み（未昇格）、取得案内は同一 PC の `ac11-revision1-incomplete-run.md`。保存担当による fetch 済み、別 session の受取未確認。

- 対象 head `34521db397dbc969c2f97f6a441f38a0fd516ea0`、Windows、Unity 6000.6.9f1。scenario `s94b-ac11` / `op1` で installed の Built Play を起動し、開始ボタンへ送信後、InGameSession と Spring_Cell_0_4 の Stable を観測した。CLI 2 回はいずれも exit 0、開始後の session は 1 種類。対象 Scene の `ScenePhase` は PreLoading、PreLoaded、Loading、Loaded、WaitLoadChildScene、Initializing の順で sequence 171、172、173、174、176、177、`SceneLoad` の Completed は sequence 179。観測値と AC11 の期待との差はなし。
- **証拠未完了:** CLI 出力の後、scenario の `Save-ScenarioArtifact -Path` は書き込み中の NDJSON を `ReadAllBytes` で開けず共有違反となり、driver exit 1。CLI は同じ open file を読めた。生の CLI 出力と driver 記録は run に残り、NDJSON は別途共有読み取りで固定したが、bundle 化と別 session での取得・閲覧は未実施。判定入力としての受け渡しは未完了。再観測と再梱包を区別し、まず原記録の収録可能性を確認する。
- 取得確認（2026-12-03）: 発見用 bundle を別 session で fetch し、driver・両 CLI 出力・NDJSON・manifest の閲覧、全収録 file の hash と base / head、run / session の整合を確認した。NDJSON は scenario の保存失敗後に共有読み取りで固定した copy で、case-end は共有違反のままである。取得確認の記録は同一 PC の取得案内にローカル固定済み（未昇格）、判定担当による受取と判定用 bundle は未完了。
- helper は指定 timeout の後に forced、exit -1。Editor は handle signal・exit 0・forced false、checkout の HEAD・状態・index は復元された。観測中に別作業の Unity テストが並行し、資源への影響は不明。性能評価には使わない。動作確認の未実施: AC11 の証拠収録と引渡し。

## 7. Phase C

- **Revision 1 発見 C（2026-12-04）:** GPT-6-Luna / OpenAI、新規 session。Phase A / B と発見用 bundle を取得し manifest・全 file hash、base / head と固定差分を照合。Phase A の先行 snapshot は §5.1 が抜けており、凍結 commit の固定内容を別途読んだ。構造・凍結条件・失敗経路に、現在の問いを阻害する実装欠陥を確認せず。GO 判定ではない。`contract-audit.ps1` は exit 0、errors 0 / warnings 0。Unity のテスト・実行比較、AC11 と判定必須テストは未実施。所見は別に保持し、C′ の入力には含めない。
- **Revision 1 判定 C の実行（2026-12-04）:** 別 session（GPT-6-Luna / OpenAI）が凍結済み `pwsh tools/run-tests.ps1` を空 filter で実行。Unity 6000.6.9f1 は自然終了 exit 2、runner exit 1、step failed。XML は total 3030 / passed 2970 / failed 0 / skipped 35 / inconclusive 25。25 件は描画なしの VFX PlayTests。XML の root Passed を凍結コマンド成功に読み替えない。新 head の `SceneDirectorTelemetryTests` 20 件は全て Passed。`dotnet test tools/DebugStudio/DebugStudio.sln` は 559 passed / failed 0 / skipped 0、exit 0。contract audit は errors 0 / warnings 0、docs audit は errors 0 / 既存 warnings 3、いずれも exit 0。
- **base / head の例外順序比較:** 既存 test asmdef の共有 API だけを使う同一の一時 fixture で、base と head の両方で同じ 5 件を実行し、各 5/5 Passed、Unity / runner exit 0。Show 失敗・取消（閾値 0、非 throw alert 購読者）、finally Hide、Add / Unload memory alert、body と FinishSpan alert の競合の観測は一致。Hide 失敗後の linked token が外側の取消に応答する事は確認したが、CTS dispose 自体を直接観測していない。全出口の同等性を証明するものではない。fixture と両 run の XML・ログ・step は上記判定用生証拠に収録。判定 evidence を取った implementation head の local tag は `evidence/streaming-s9-4b/2`。
- **Revision 1 判定 C（2026-12-04）:** GPT-6-Luna / OpenAI、新規 session。共通 bundle の 59 file を取得し、manifest・hash・base/head・AC11 run/session/CLI/NDJSON、全件 XML と exit、base/head 比較、DebugStudio・監査と I3 を照合。判定 C は GO、現在の問いを阻害する欠陥なし。既定全 EditMode の runner exit 1 / Unity exit 2 と VFX 25 件 inconclusive は、同じ Scene telemetry 判定についての §7 の owner 受容を今回も適用し、成功終了に書き換えない。AC11 の先行 attempt の期限切れと helper 強制終了、run-end 不在、CTS dispose の直接観測なし、全例外経路未網羅は限界として残す。判定所見は `judgment-findings-revision1.md` にローカル固定済み（未昇格）、別 session の進行担当が取得・hash と内容を照合済み。blind bundle には含めない。
- **後続への入力:** Architecture §12 の SceneLifecycleManager に「滞在時間計測なし」とある記述は実装と矛盾し、base 時点でも誤り。今回の凍結条件の個別要件には含まれず、現在の問いを阻害する欠陥には分類しない。公開文書の修正候補として後続へ送る。

- 発見 C: Claude Opus 4.6 / Anthropic、新規 session。固定 bundle を取得し base / head と manifest を照合。構造、凍結条件、失敗経路をレビューし、現在の問いを阻害する指摘なし。GO 判定はしていない。contract audit は errors 0、warnings 0。未確認は Unity 全 EditMode、DebugStudio 全件、docs audit、AC11 の判定用証拠引渡しと、I3 の公開文書の詳細照合。所見は同一 PC の取得案内に分離して保持し、C' 入力へ含めない。
- 判定 C の実行途中（2026-12-03）: `dotnet test tools/DebugStudio/DebugStudio.sln --nologo` は 559 passed、failed 0、skipped 0、exit 0。`contract-audit.ps1` は errors 0 / warnings 0、`docs-audit.ps1` は errors 0 / harvest 警告 3、いずれも exit 0。生ログと発見 C 所見はそれぞれ同一 PC の取得案内に分離し、ローカル固定済み（未昇格）・判定担当の取得未確認。全 EditMode は別作業の Unity のテストおよび後続 Editor が稼働しているため未実行。判定用 bundle と C' blind bundle は未生成、判定 C / C' とも未完了。
- 全 EditMode の取得（2026-12-03）: 別 Unity が終了した後、対象 head で filter なし、Unity 6000.6.9f1 の `pwsh tools/run-tests.ps1` を実行。license 接続後にテストへ進んだが、ログが 07:12:28 以降 6 分以上更新されず、最後の記録は EditMode テスト中の後始末付近だった。対象 checkout・実行時刻・親 runner を照合した自分の Unity を CIM で強制停止した。runner exit 1、XML 欠落、件数不明。process exit 0 は強制停止に伴う値で、自然終了の証拠ではない。原因は未確定で、既知の native 終了 stall との同一性も未確認。原ログ・step・停止記録は同一 PC の取得案内にローカル固定済み（未昇格）、受取未確認。到達可能性維持の local tag は `evidence/streaming-s9-4b/1`。
- owner の再試行指示による全 EditMode 再取得（2026-12-03）: 同じ head・filter なし・Unity 6000.6.9f1。license 接続後、前回と同じテストの後始末付近までログが進んだが、07:41:27 以降 6 分以上更新されなかった。CPU 時間は増加しており、実際に同一の原因で停滞したとは断定できない。再起動前に対象 checkout・親 runner・起動時刻を照合した自分の Unity を CIM で強制停止。runner exit 1、XML 欠落、件数不明、process exit 0 は強制停止後の値。原ログ・step・停止記録は同一 PC の取得案内にローカル固定済み（未昇格）、受取未確認。次は既存の 2 run の原記録を用いて原因を切り分け、無変更の全件再試行を繰り返さない。
- 調査（2026-12-03）: 両 run の最後のログに現れた `BeforeSceneLoadServiceStagingTests.UiCommonRootWithoutComponent_FailsAtLoadUiCommonAndDestroysTheOwnedRoot` を対象 head で単独・Unity 内観測付き実行したところ、1/1 passed、観測 complete、runner / Unity とも exit 0 で自然終了した。このテストが単独で停止する仮説は支持されない。
- 全件の診断 run を Unity 内観測付きで実行し、ログ更新なし 15 分後に誤って強制停止した。停止後の progress 原記録には、停止約 1 秒前まで callback が進み、715 件終了・716 件開始と記録されていた。最後に開始したのは `AppLoggerFactoryJsonTests.BothProviders_LargeNormalEntriesSurviveColdAndWarmBuffers(1200000)`。**ログが更新されなくてもテストは進行していた。** この診断 run の停止は担当の誤判断で、runner exit 1、XML / 最終 seal 欠落、全件の合否は不明。先行 2 run もログだけから停滞と断定できない。単独と全件診断の原記録は同一 PC の取得案内にローカル固定済み（未昇格）・受取未確認。以後、ログ無更新を理由に正常進行中の全件 run を停止しない。
- 全件再取得（2026-12-03）: 同一 head、空 filter、`-ObserveUnity`、既定の `-nographics` で約 44 分後に Unity が自然終了（exit 2）。XML は total 3024、passed 2964、failed 0、skipped 35、inconclusive 25。25 件は全て VFX の描画デバイス不在による Inconclusive。runner exit 1、観測は root と leaf の結果矛盾により invalid、EditorSettings は復元を確認。判定必須の成功ではない。原記録は同一 PC の取得案内にローカル固定済み（未昇格）・受取未確認。
- 描画ありの実行可能性を確認するため、Inconclusive だった VFX の代表 1 件を `-WithGraphics -ObserveUnity` で実行し、1/1 passed、観測 complete、runner / Unity とも exit 0、Direct3D 11 を確認。単独結果は全件の代替ではない。原記録は同一 PC の取得案内にローカル固定済み（未昇格）・受取未確認。描画ありの全件は追加証拠として取得中であり、凍結された既定コマンドの失敗を上書きしない。
- 描画あり全件の追加取得（2026-12-03）: 同一 head、空 filter、`-WithGraphics -ObserveUnity`。XML total 3024、passed 2989、failed 0、inconclusive 0、skipped 35（いずれも NUnit Explicit）。観測 complete、runner / Unity とも自然終了 exit 0、EditorSettings の復元を確認。既定と描画ありの XML test 名は全件一致し、Scene / telemetry 関連の代表 65 件は全て passed。共通の判定用生証拠としてローカル固定済み（未昇格）、判定担当の取得・閲覧と、凍結した既定コマンドの失敗の扱いは未判断。
- C' の担当確保: 未関与系列の候補について二つの明示モデルで最小応答を試したが、いずれも利用枠不足で起動できなかった。C' は未起動。強化された独立性を満たす担当を使えるようにするか、制約付き監査の採否を owner が決める。所見を blind 入力へ渡さない。
- 同日の再確認でも未関与系列の別の明示モデルは利用枠不足だった。C' の状況は変わらない。
- 判定 C（2026-12-03）: Claude Sonnet 4.6 / Anthropic、新規 session。judgment-raw.md の取得案内から bundle を fetch し、manifest 全 file hash・base/head を照合して閲覧確認。引継ぎ票の照合に食い違いなし。確認事項: nographics XML（total 3024、passed 2964、failed 0、skipped 35 NUnit Explicit、inconclusive 25 VFX）、graphics XML（total 3024、passed 2989、failed 0、skipped 35 NUnit Explicit、inconclusive 0）、DebugStudio 559 passed exit 0、contract-audit errors 0 exit 0、docs-audit errors 0 warnings 3 exit 0、AC11 cli-query-output.txt にロード側 6 行順序確認・SceneLoad Completed 1 件確認。現在の問いを阻害する欠陥なし。**未完了（判定 C 未完了）:** (1) nographics 凍結コマンドが harness status failed（process exit 2、runner exit 1）。25 件 VFX inconclusive（環境依存、このスライスと無関係）。nographics "failed"（0 test failures）を受理するか、nographics exit 0 を再要求するか、凍結コマンドを `--WithGraphics` に変更するか、owner の判断が必要。(2) C' 未起動（xAI 利用枠不足）。35 件 skipped は NUnit Explicit で Build/Launch 統合テスト、設計どおり。所見は同一 PC の取得案内に保持し、C' 入力に含めない。

- owner 判断（2026-12-03）: 「今回は描画必要ない」「独立性制約ありで受容」「やり切って」。今回の Scene telemetry の判定では、既定の描画なし全件の VFX 25 件 inconclusive と非 0 終了を記録したまま、描画を要しない本件の検証証拠として受け入れる。描画あり全件は取得済みの追加証拠であり、既定実行の exit や outcome は変更しない。Grok は利用不可。C′ は B/C と異なるモデル・新規 session・blind 入力の最低条件を守り、未関与系列を使えない強化条件の不足を独立性制約ありとして owner が受容した。
- owner 判断後の判定 C（Claude Sonnet 4.6）: 判定 C は GO。描画なし実行の 25 件 inconclusive・runner 非 0 は owner の受容を根拠とし、成功に書き換えない。AC11、DebugStudio 全件、機械検査、対象テストを確認し、現在の問いを阻害する指摘なし。I3 の公開文書の詳細照合は未確認として残した。所見は C′ 入力から隔離し、ローカル固定・別 session の取得未確認。C′ の担当は所見内の推測によらず、B/C と異なる実モデルを選ぶ。
## 8. Phase C'

- **Revision 1 最終 C′（2026-12-04）:** GPT-5.6-Luna を指定した新規 session。Phase B は GPT-6.1-Terra、C は GPT-6-Luna であり、指定上は両方と異なる。C′ 担当は API 上で実モデル名の自己照合はできなかったと報告した。blind bundle を取得し、manifest の 59 file の bytes / hash・base / head を照合。PR、可変 HANDOFF、C 所見は読まず、構造・契約・失敗経路・AC11 の raw driver / CLI / NDJSON・テスト結果を監査。現在の問いを阻害する欠陥は確認しなかった。
- 既定全 EditMode は clean pass ではないという C′ 自身の観測に対し、owner の同スライス向けの既存決定だけを渡して再評価した。25 件が全て VFX 描画テストで、非 VFX の inconclusive・failed・compile error が無いことを確認し、受容は今回も適用可能と判断。step failed、Unity exit 2、25 inconclusive はそのまま残す。AC11 helper の forced 終了、CTS dispose 直接観測なし、全例外経路・Player / Elastic 未検証を限界とする。
- **独立性:** B / C と異なるモデルの指定・新規 session・blind 入力の最低条件を適用。モデル名の独立した API 自己照合は未確認。高リスクの未関与系列という強化条件は、OpenAI 系が A / B / C に関与しているため未充足で、owner は独立性制約ありを受容済み。C′ 所見は `cprime-findings-revision1.md` にローカル固定済み（未昇格）、別 session の進行担当が取得・hash と内容を照合済み。

- 最終 C′: GPT-6-Luna / OpenAI、新規 session。B は GPT-6.1-Terra / OpenAI、判定 C は Claude Sonnet 4.6 / Anthropic であり、モデルは B/C と異なる。所見を含まない共通 blind bundle を fetch し、base/head と収録 29 file の hash を照合。PR、可変 HANDOFF、C 所見は入力にしていない。高リスクの未関与系列という強化条件は OpenAI が B に関与済みのため未充足。owner は独立性制約ありを受容した。
- 初回所見: 凍結された描画なし全 EditMode は runner exit 1 / Unity exit 2、25 inconclusive で判定必須検証を阻害すると指摘。AC11 は CLI 2 回の成功と出力を確認した一方、保存処理の sharing violation による case failure と run-end 不在の扱いを保留した。実装上の別の blocker は確認されなかった。
- 同担当による再評価: 描画なし全件の非 0・inconclusive を owner が本件の証拠として受容したため、初回の全件回帰の blocker 分類を撤回。AC11 は凍結合否が CLI の出力値であり case exit-success そのものではないこと、固定された driver / CLI / capture / receipt の整合と 7 行の一致を確認し、AC11 の blocker も撤回。case-end failure と run-end 不在は実際の結果として残す。テスト再実行なし。再評価後、現在の問いを阻害する指摘なし。
- 監査限界: Unity 実機の全例外順序・early return を網羅していない。Player 実経路、Off の費用、要求との相関は対象外または後続。判定 C の I3 公開文書の詳細照合は未確認。所見は共通生証拠と分離してローカル固定済み（未昇格）、別 session の取得・閲覧は未確認。Phase D は未着手。

## 9. Phase D

未着手。
