# DS-R5　LogViewer を独立してビルドできるようにする

## 0. メタデータ

- type: slice
- status: A（A3 統合案 r1、外部計画レビュー前）
- branch: codex/ds-r5-logviewer
- implementation base commit: 65106f65c854038f51108160f015455be4371654
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: high（assembly 参照、通知と購読の寿命）
- owner: root
- created: 2027-01-02
- expires: 2027-03-31 またはマージ・置換時
- harvest to: tools/DebugStudio/README.md と [全体計画](DEBUGSTUDIO_REFACTOR_PROGRAM.md) §0・§6、docs/README.md の進捗
- Phase A snapshot は A→C、Phase B result snapshot は B→C、evidence bundle は判定 C→監査、C' blind bundle は準備担当→C'。取得案内とも全て未生成。所見を blind 入力に混ぜない。
- 引継ぎ票: 次は Phase A 主担当が Draft PR で外部計画レビューを受け、指摘を反映し、対象 revision の owner 凍結判断を受ける。Windows 担当は台帳 ds-r5 の status と必要な start を確認する（Linux では start が store-root-unavailable）。凍結前に B へ渡さない。

## 1. 目的と対象外

- 目的: LogViewer を App や Shell から独立してビルドできる最初の表示機能にし、既存のログ調査・出力と再表示・終了の動作を保って、後続の Viewer を分けられるか判断する。
- 利用者: DebugStudio で受信ログを調べる人と、表示機能を追加・保守する開発者。
- 現況: develop で R4 の Shell 分離まで（#437）、R1 の共有 Store・検索・受信経路まで（#439）完了。App の Features/Logcat に画面と状態があり、中央の logviewer は登録一覧から生成される。App が接続、保存、Dispatcher への通知と終了を組み立てる。
- 問い: Shell に特例を足さず、この画面を一つ移しても同じログを調査できるか。
- 最低条件: App への逆依存や別の履歴を作らず、検索・選択・追尾・明示出力・自動保存・再表示・終了を Windows で維持する。起動失敗や古い表示の通知で購読を残さない。
- 制約: AGENTS.md と全体計画 §2〜6 を適用。6 ID、配置、起動引数、CLI、保存形式を維持。機能間・Shell と機能間は相互に参照禁止。テストは時間待ちに頼らない。
- 対象外と後続: 他画面と期限処理は DS-R6、7 枠目と常設の依存検査は DS-R7、解析は DS-R2。差分描画等の高速化は全体計画外の別提案。Unity、通信、保存形式は変更しない。
- 未決事項: なし。

| UC | 人の入力と理由 | 機械の担当 |
|---|---|---|
| 調べる | 実行時に対象を絞るため種類・カテゴリ・文字列・正規表現等を選び、行と追尾、詳細・密度を切り替える | 既定の追尾、受信順、保持上限、候補と詳細を導出 |
| 出力 | 実行時に用途に合う形式と必要なら保存先を選んで出力 | 既定 NDJSON、日時入りパス、拡張子、検索条件の再利用。自動保存は独立 |
| 再表示・終了 | 実行時に枠を移す、再表示する、閉じる | 配置復元、再購読と停止。接続や保存の再設定不要 |
| 組込み | 開発時に機能の参照と登録を宣言し表示場所と生成方法を指定 | 登録から辞書、VM、終了処理を結ぶ。利用者の追加設定なし |

## 2. 意思決定と受け入れ境界

§1 の問いを次で判定する。調査範囲は固定 base の App の登録、Logcat、通知、出力、App.Tests と CI。Windows 上の実動と変更後の XAML 解決は未確認。

- I1 画面が App・Shell・他画面の実装を必要とせず、共有履歴を複製しない。抜け道は辞書 URI、内部型、出力の具象型、別 Store の生成。
- I2 画面の停止・例外・検索失敗で受信や保存を止めず、無効な表示仕事で新しい選択や停止後の画面を変えない。Store.Changed、リセット中の Clear と ListBox の書戻し、保留 scroll、遅い出力完了を調べた。
- I3 起動失敗・終了・View 交換時に所有外を破棄せず、解除の一件の失敗で残りを飛ばさない。初回 Refresh の例外、辞書読込み失敗、Abort と複数の DisplayStopped 購読が経路。
- S1 既存の 6 枠で検索、選択、追尾、再表示が成立する。S2 同じ保持ログを明示出力でき、保存中の終了も完了する。

| AC | 観測と合否 | 必須の検査（Tests 接尾辞のクラス全件） |
|---|---|---|
| 1 I1 S1 | §3 の直接・推移参照、XAML、リンク元、friend、生成物と単独 build を照合。App なしで解決。登録順と URI、型、実 View、復元後の VM 同一性を確認。欠落辞書・衝突は起動失敗と回収。既定配置への無言の復帰は失敗 | 静的差分、ToolWindowRegistrationTests、ShellLayoutRestoreTests、AppStartupFailureTests、ShellCompositionTests |
| 2 I2 S1 | 同一入力で古→新、保持から消えたカテゴリは All、無効 regex は直前の行を保ちエラーかつ出力不可、解除で復帰。追尾中は末尾、停止中は同じ sequence が残れば維持、無ければ末尾、空なら null。選択の詳細と構造化値も比較 | LogViewerViewModelTests、DisplayedViewTests |
| 3 I2 S1 | 実 View で連続投入し、再構築中の再接続、DataContext 交換、再 Load を通す。1 回の再構築で保留 scroll は最大 1、追加受信なしでも追尾復帰（再 Load では手動選択が一覧にあればその行、なければ末尾へ scroll）。2 回以上再表示して各回 View の購読は各 1、切離し後は各 0。描画保留中も受信・保存・再接続が進み、描画例外後に他枠も更新。古い callback が表示を変更したら失敗 | DisplayedViewTests、NotificationIsolationTests、UiNotificationSubscriptionTests、後述の LogViewLifetimeTests |
| 4 I1 I2 S2 | 再接続前後のログから同じ条件で NDJSON・CSV・Elastic Bulk に出す。選択行だけに縮めず一致行の順・値、パス・拡張子を比較。失敗は状態に通知し再実行可能。未完のまま停止したら書込みの完了は妨げず状態を更新しない。自動保存は非一致行も受理順に一度ずつ | SharedStoreTests、LogViewerViewModelTests、LogViewerExportTests（新設）、LogExportServiceTests、LogExportPathPolicyTests、LogPersistenceServiceTests、ShutdownOverlapTests |
| 5 I2 I3 S2 | 通常・自動待受、受信中の Close と強制終了、起動失敗を区別。受理済みの保存完了と停止後の描画ゼロを確認。正常時の残存購読ゼロ、故障注入では失敗した解除だけ残る。Abort 失敗後も View の 3 購読を外し、別 View も停止 | AutoListenTests、CliReadServiceTests、ControlLifetimeTests、ShutdownOverlapTests、AppStartupFailureTests、LogViewLifetimeTests |

全 AC の一次証拠が揃い反証がなければ GO で停止。欠落・違反は NO-GO。Shell の特例が必要なら R4 設計へ、公開面・所有・寿命・失敗契約の追加変更は A へ戻す。移設単位で戻せるよう二重起動しない。分割検討の結果、View、通知口、辞書と出力口は一つでも残すと単独化が成立しないため一括。全行再構築を維持し、別の性能変更を混ぜない。A3 後の例外承認・決定記録はなし。

## 3. 責務マップ

tools/DebugStudio 基準。括弧は現行行数と増分の目安。移動元は削除し、移動先は同名、namespace は DebugStudio.Wpf.LogViewer に統一する。

| 場所 | 変更、所有と検査境界 |
|---|---|
| DebugStudio.sln (280 +16)、src/DebugStudio.App の csproj (19 +1)、tests/DebugStudio.App.Tests の csproj (34 +1) | 新規 src/DebugStudio.Wpf.LogViewer の同名 csproj (0→18、net8.0-windows、UseWPF) を登録。直接参照は Wpf.Foundation、Core、Contracts、Export のみ。App と App.Tests から参照。Linux.slnf は変更なし |
| App/Features/Logcat → 新プロジェクト直下 | Templates.xaml (8 ±0)、LogViewerView.xaml (432 ±0) の型解決を更新。LogViewerView.xaml.cs (81 +25) は接続単位で scroll を無効化。VM を所有しない |
| 同上 | LogViewerViewModel (525 +15) は表示の調停を維持。検索・選択・出力・追尾の状態は既に分割済み。LogFilterState (228)、LogSelectionState (211)、LogTailState (54)、LogViewerListItemViewModel (115)、LogCategoryFilterOption (20)、LogKindFilterOption (22)、LogDetailFieldViewModel (23)、LogExportFormatOption (25) は移設（§4 の世代検査を除く）。LogExportState (105 ±5) はパス関数を受ける |
| Wpf.Foundation/Notifications/IDisplaySubscription.cs (0→12)、App/Core/Infrastructure/UiNotificationSubscription (137 +6) | 汎用 IDisposable と `Post(Action<Func<bool>>)`、Reset、`Capture()→Func<bool>` のみ公開。App の internal 実装が満たす。App で Dispatcher に結び容量 1、Background、世代失効・例外隔離を保つ |
| 新プロジェクト LogExportActions.cs (0→25)、DisplayRelease.cs (0→20) | 出力操作とパス規則だけを束ねる公開値。別の internal helper が同期解除を全件試し最後に AggregateException。App の非同期解放機構を引き込まない |
| App/Core/Composition/AppCompositionRoot (375 +12)、ToolWindowRegistration (25 +6) | For に Uri 版を足し既存の文字列版から委譲。既存 2 番目 logviewer、LogViewer、Center/Document、center-documents、順 0 を維持。グループの指定元は App のまま。辞書 Source は /DebugStudio.Wpf.LogViewer;component/Templates.xaml、キー上書きなし |
| App.Tests | AppResourceAssertions (55 +4) で URI と実型、ConflictingTemplates.xaml (7)、NestedTemplates/A.xaml (9) で assembly、HarnessViewModels (25)、ToolWindowRegistrationTests (344)、DisplayedViewTests (408) で型参照を更新。ShellCompositionTests (373 +4)、Features/Logcat/LogViewerViewModelTests (467 +4) は生成引数を更新 |
| 同上 | SharedStoreTests (177 +10) は具象 field 取得をやめ実コマンドで出力。DebugStudioWindowHarness (640 +8) は App と移設先の両方の handler を数える。ShutdownOverlapTests (951 ±5) は停止観測を差替え。大きい既存 2 本は既存の観測だけ直し、状態別の解除検査と出力検査は新規 LogViewLifetimeTests、LogViewerExportTests (各 0→180) に分ける。リポジトリ直下 .github/workflows/debugstudio.yml (152 +1) は件数下限更新 |
| README.md (90 +5) | B で旧 View と code-behind のリンクを移設先に直し構成表を更新。D で、同じ Store・既存配置・同じ寿命で再利用できる点と、固有の I/O や期限処理を別途設計すべき点を全体計画に残す |

## 4. 実装計画

1. 単独プロジェクトと通知口を用意。VM の public constructor は Dispatcher、既存 LogStore、IDisplaySubscription、LogExportActions を受ける。ResetDisplay のみ App 用に public 化。状態型と停止イベントは internal のまま。friend を増やさない。
2. App は同じ容量 2048 の Store を共有。VM は LogStore.QueryLogs で検索し、LogQueryService は App の出力サービスにのみ渡す。LogExportActions に (string, LogFilterCriteria, LogExportFormat)→Task、(string)→string、(string,string)→string を渡す。LogExportService.ExportAsync、LogExportPathPolicy.CreateDefaultPath と UpdateExtension をラムダで呼ぶ。具体 writer、CLI、自動保存は App に残す。出力開始時に条件・形式・パスを固定し、完了時は UI 上で停止済みなら状態反映を捨てる。
3. App の factory が購読を作り VM が成功時に所有。初期更新失敗時は、失敗した constructor 内で通知口の処分を除く解除を全件試し（元の例外も保持）、Store と内部購読を解除し、factory が未移譲の通知口を破棄する。成功後は App の既存 Release/Reset に結ぶ。停止フラグを先に立て、通知、Store、4 状態の計 7 購読、DisplayStopped の各 delegate を個別に解除・通知。View は旧参照を先に切り、接続ごとの識別子を停止 delegate と scroll の両方に閉じ込め、旧接続からの呼出しは現在の参照に触れる前に拒否してから Abort と 3 解除を全件試す。
4. 通知経由は渡された世代判定を使う。初回とフィルタ変更の同期 Refresh も開始時に Capture し、無効なら中断する。通知を起こす操作の前後、特にカテゴリ更新、Clear、各 Add、選択と詳細、エラー表示の途中で再確認し、失効後の次の変更をしない。再入中の途中選択を次の更新へ残す。状態クラス内で複数の通知を送る場合も同じ判定を渡す（LogFilterState、LogSelectionState は各 +15 行程度までを見込む）。
5. 自動保存には既存の drain を要求する。明示出力は終了時に新たに完了待ちや取消しを導入せず、プロセス終了後の完遂は保証しない。停止後は CanExport を false にする。writer の成否を先に確定し、UI への反映は一度だけ。UI 外からは終了開始・終了済みを確認し InvokeAsync で渡し、実行時にも停止を確認。終了競合で取り消された場合は捨て、例外を再度 Invoke しない。禁止するのは停止後の VM のプロパティ・行・選択の変更。既存 AsyncRelayCommand の finally が発する実行終了の CanExecuteChanged は許すが再実行はできない。
6. 登録・検査を一緒に切替。停止イベントの直接参照はテスト側の reflection で補う。新規検査は実 STA と完了シグナルを使い、VM 内部状態の購読と View の購読を前後で数える。Abort の例外は非公開の差替え口で注入。Task.Delay、Thread.Sleep 禁止。

## 5. テストとレビュー計画

- Windows は対話可能な STA、loopback、同じ SDK 8・culture、試験専用の空ディレクトリを使い直列実行する。実表示は既存の PausedLogSelectionSurvivesAReconnectDuringARebuild、LogRedrawQueuesOneScrollAndEndsAtTheLatestRow、ReplacedLogViewCannotApplyQueuedScroll、LogViewResumesFollowingOnReloadWithoutAnotherMessage を両版で比較。登録の検査と既存の自己往復に加え、基準版の実 Window で LogViewer を浮動、Hierarchy を非表示、Session を auto-hide、Inspector は既定のまま保存する。もう一つは左 2 枠を残し Hierarchy を選択。共に左右幅と下の高さを変え、同じ版の新しい Window で再読込して ObserveLayout の JSON に 3 値が残ることを確認する。基準版だけに SaveSixAsync と ObserveLayout を使う試験補助を当て、差分・XML と JSON を保存。各組を DEBUGSTUDIO_R4_BASELINE_LAYOUT と DEBUGSTUDIO_R4_BASELINE_OBSERVATION に指定して候補の BaselineLayoutRebindsExistingWindowsWithoutLosingPlacement を 1 回ずつ実行し、位置・辺・同一 VM と原本不変を確認。他の run では両変数を外す。配置規則を触る必要が出たら R4 へ戻す。
- AC4 の比較用に、両版の公開 VM 操作で走る同じ試験を B で App.Tests に置く。base には検証用の別 checkout で試験だけを適用し、型名変更を避けるため既存 harness の vm.LogViewer を使う。変更差分も保存する。接続 1 で keep-A、drop-B、再接続で keep-C を投入。自動保存への到達と画面反映を待ち、keep を検索、追尾を止め A を選択し、追加受信を止めて各形式に出す。明示は A,C の順、自動は A,B,C。CSV の見出しと Bulk の操作行をデータ件数に含めず、同じ入力の message・カテゴリ・種類を照合。日時入りパスは同じ時刻を指定した policy 試験で比較する。失敗・遅着は候補の制御可能な Task で別に検査。
- LogViewLifetimeTests で次を分けて検査する。同期検索の先頭 Add で ResetDisplay または Dispose を起こし、旧更新から 2 行目や選択が書かれないことを確認。先に登録した停止 handler で別 VM へ張替え、呼出し一覧に残った旧停止 delegate では新しい 3 購読が外れないことを確認する。LogViewerExportTests では出力中に停止し成功・失敗を返す。UI 稼働中と終了競合を分け、未処理例外、状態変更、再実行がないことを見る。
- AC5 は購読直後の初期更新失敗（テストの通知口が初回 Capture で投げる）、旧通知を保留したまま停止して次の VM を表示後に配送、解除中の例外を個別に再現。失敗した旧 VM が残らず、新 VM の選択・表示・受信数に影響がないことを確認する。

- T0 は docs-audit、contract-audit、Windows .NET 8 で tools/DebugStudio から dotnet build src/DebugStudio.Wpf.LogViewer -c Release と dotnet build DebugStudio.sln -c Release。T1 起点は App.Tests の LogViewerViewModelTests、DisplayedViewTests、SharedStoreTests と新設 3 クラス（比較試験を含む）。変更型の利用先を足す。
- 判定 C は B と別の Windows 担当が clean な base と候補を別々に同じ環境で実行。dotnet test tests/DebugStudio.App.Tests -c Release --filter "FullyQualifiedName~DisplayedViewTests|FullyQualifiedName~SharedStoreTests" --logger trx を例に §2 のクラスを OR で全て指定。base は既存だけ。比較試験は LogViewerComparisonTests（App.Tests 新規 0→150、共通の実出力比較専用）として両版で別に実行し、限定から除く。各 run は空の別の結果先を --results-directory で指定。共通の固定入力と期待を両版に当て、順・選択・出力・保存を比較。実 Window の既存経路を使う。画像評価なし。新規の失敗注入は B の T1 で到達を確認し、未到達なら修正。動作確認は suite 外の対象なし。
- 解除の誤り P1（AC5）は候補 VM の Store.Changed 解除だけを削り、LogViewLifetimeTests.ReleasesStoreAndStateSubscriptions が残存 1 で失敗することを判定 C が別 checkout で確認。正常版は 0。filter は FullyQualifiedName~LogViewLifetimeTests.ReleasesStoreAndStateSubscriptions。候補の実配線で同じ harness の残存一覧を使い、Store 以外の故障やコンパイル失敗を赤に数えない。
- Linux は dotnet test DebugStudio.Linux.slnf -c Release を B の T0 とし、Windows 専用機能が混入しないことを確認する。CI は Windows で TRX 7 本、792 + 追加ケース以上、既存名とパラメータの欠落なしを照合する。CI で判定を代替しない。判定は手元必須。初回見積上限は build 各版 4 分（機能単独は候補のみ）、限定各版 8 分、比較試験各版 3 分、旧配置の作成と比較計 6 分、P1 3 分、計 39 分、各 1 回。実測・累計と取り直しは flow.md に従う。高コスト証拠なし、照合 script なし（名前、TRX、出力原本を直接照合）。全回帰ゲートは流さない。
- 実行 SHA、環境、コマンド、終了値、全 TRX、出力・保存ファイル、P1 差分と失敗、静的照合を Windows の承認済み Evidence 経路で固定し、判定と独立監査に渡す。終了異常・欠落は成功扱いしない。Windows の担当と保存経路を凍結前に確認する。独立レビューと監査には未関与の別 session を確保する。

### 5.1 A2 の独立レビューと A3 の採否

固定 base は §0。Codex（GPT-6）の主担当と独立した同系列 3 session を使用。会話・所見を共有せず、共通の盲点は残る。目的・利用者は変更していない。

- 目的（原文だけ、SHA-256 76218253dc5e5628ec3ddad4b9596c3c7a4d8ff50c6afbd13b31b1a062666967）。単独 build、従来操作、再表示の重複防止、後続の判断材料を採用。特に回数と残存数を AC3、再利用条件を harvest に追加した。追加設定、専用アプリ、plugin 基盤、他機能の先行移行は目的に不要で作らない。
- 代替構成（A0 のみ、SHA-256 f33e0be1098670f4d189a59dc143f2f3b4a629dae98b0204032dde9c75bb23ac）。表示ごとに所有し、App から共有サービスを注入する構成を採用。隠すだけで VM は破棄しない。単独 build、購読直後の失敗、再表示後の旧通知、Windows 比較の順を採用。旧通知が新表示に及ぼす影響を独立に観測できるため。
- アーキテクチャ（A1 固定 copy、SHA-256 4a98046f60a869e3506d53bcd6a2e7092f6b177edc2c506a5cc81cc0af9e7410）。依存方向を確認し、次の指摘を採用した。同期検索は通知経由と違い世代検査を抜けるため Capture を加えた。出力完了時の再 Invoke とコマンド通知、古い停止 delegate の再入、初期更新失敗の作り方を §4・§5 で明確にした。検索サービスは VM に代入するだけなので注入を外す。実コマンドの比較と基準版 XML の入手も具体化した。いずれも I1〜I3 の経路を塞ぐため。目的の変更なし。保留・不採用なし。

## 6. Phase B 実装結果

未着手。動作確認未実施。

## 7. Phase C

発見・判定未実施。全回帰ゲートは流さない。

## 8. Phase C'

- 独立レビュー: 未実施
- 証拠の監査: 未実施

## 9. Phase D

保存・引渡し、harvest、終了処理は未実施。
