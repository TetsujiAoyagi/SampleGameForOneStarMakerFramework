# DebugStudio に Viewer を追加できる構造へ移す

次の Viewer が既存のデータとドック領域を使う場合、**新しい機能のプロジェクトと App の登録だけ**で追加できるようにする。例えば保存ログの時間軸を開くために LogViewer の終了処理やレイアウト復元を書き換える必要があれば、まだ分割は終わっていない。

## 0. この計画の扱い

- type: program
- status: A0 revision 4（構成案）。DS-R0 は [PR #411](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/411)、DS-R1 の初回（TelemetryStore とスナップショット 2 型の Core への移設）は [PR #416](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/416)、DS-R3（MVVM・共通 Style・ドック登録の値型の Wpf.Foundation への移設）は [PR #420](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/420)、DS-R4 の第1段階（表示通知の隔離と終了）は [PR #426](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426)、第2段階（一覧登録と保存配置の復元）は [PR #430](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/430)、第3段階（ウィンドウとドック配置の Wpf.Shell への移設）は [PR #437](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/437) で完了し、DS-R4 は終わった。DS-R1 の残り（共有 Store・検索・セッションの状態遷移・受信の振分けの Core への移設）は [PR #439](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/439) で完了し、DS-R1 も終わった。後続は個別の計画と着手判断を要する。
- branch: `develop` に保管。後続の作業ブランチは着手時に作る。
- implementation base commit: 未固定（後続）。DS-R0 の照合に使った基準版は b1a69bc42ad951b4ab057ea510b261486b9b90b9
- implementation head commit: 未固定
- owner: root（依頼者）。2026-12-31 作成。期限は 2027-03-31 または置換時。期限に残りの必要性を再評価する。
- harvest to: 成立した構造と追加手順を `tools/DebugStudio/README.md`、CLI の挙動を [CLI README](../../tools/DebugStudio/src/DebugStudio.Cli/README.md) へ。各段階で現況だけを更新し、完了・置換時に保存と引渡しを確かめて閉じる。閉じる時は、作業台の索引を経由して本書へ導く `tools/DebugStudio/README.md` の冒頭の文も直す。
- risk: 計画は normal。assembly 参照、共有物の所有、非同期終了のどれかを変える実装は high として設計を再審査する。

## 1. 今、何が一緒に変わるか

[ソリューション](../../tools/DebugStudio/DebugStudio.sln) には本体 10、テスト 7 のプロジェクトがある。WPF の実行ファイルは [App](../../tools/DebugStudio/src/DebugStudio.App/DebugStudio.App.csproj) だけ。通信、契約、出力、CLI、共有データの保持・検索と受信の振分け（Core）、WPF の共通部品（Wpf.Foundation）、ウィンドウとドック配置（Wpf.Shell）は既に分かれている。残る問題は App の内部にある。

| 変更したいこと | 現在たどる場所（App 配下） | そのまま移すと起きること |
|---|---|---|
| ツールを一つ追加 | `Core/Composition/AppCompositionRoot` の登録一覧に 1 件（DS-R4 第2段階で一箇所になった）。Shell は変更しない（第3段階） | 各機能の View と VM がまだ App の中にあり、機能だけを単独でビルド・検査できない |
| 受信したデータを別の画面で利用 | `SessionService` → `SessionMessageRouter` → Store、保存サービス、各 VM | Viewer ごとに Store を作ると購読、履歴、保存の基準がずれる |
| 接続を閉じる | `Core/Composition/AppShutdown`（Wpf.Shell の `MainWindow` が App から渡された callback で始める）→ 受信の締切 → writer の書き出し → `SessionService` と共有資源の解放 | Session パネルの破棄を通常のパネル解放に混ぜると、残りの購読解除より早く通信を破棄し得る |
| 保存済みログを調べる | `DebugStudio.Cli/Offline` の読取り・判定・出力 | WPF から CLI の実行ファイルや引数を参照するか、同じ規則を書くことになる |

## 2. 到達点と参照方向（提案）

以下では `DebugStudio.` を省略。右欄は製品コードから許す直接の参照先の上限。使わない参照を一括追加しない。App が実装を組み合わせ、データを持つ側から表示へはイベントとスナップショットを渡す。

| プロジェクト | 所有する判断 | 参照してよい先 |
|---|---|---|
| App（Windows） | 起動、構築、登録順、サービスの終了、実行ファイルの入口。通信アダプタと CLI 受付を組み立て、表示向け通知を Dispatcher に渡す | Shell、各機能、Foundation、Core、必要な既存ライブラリ、利用時のみ Analysis |
| Wpf.Shell | ウィンドウ、ドック、配置の保存・復元。AvalonDock の API と XAML を使う唯一の場所 | Wpf.Foundation |
| Wpf.Foundation | MVVM、表示用の共通リソース、ツール定義と配置の値。接続状態を持たない | .NET / WPF のみ |
| Wpf.LogViewer、Wpf.Telemetry、Wpf.Inspection、Wpf.Commands、Wpf.Session | View、VM、テンプレート、UI スレッド、選択・表示状態。Inspection は連動する Hierarchy と Inspector の 2 枠を提供 | Wpf.Foundation、Core、必要な Contracts / Export の型、Session で Client の接続型、解析を使う機能のみ Analysis |
| Core（net8.0） | 共有データと検索、セッションの状態遷移、受信の振分け。接続は `ISessionTransport` 越し | Contracts、必要な Client の公開型 |
| Analysis（net8.0） | 保存ログの解釈と比較。画面、ライブ接続、CLI の表示形式を知らない | Export、必要な Contracts |
| Cli（net8.0） | 引数、標準入出力、終了コード、ライブ操作 | 現行の Client / Contracts / Export、共有後に Analysis |

- Shell と機能、機能同士はどちら向きにも参照しない。XAML の型解決、リソース URI、暗黙の DataContext、リンクしたソース、内部型の公開先も確認する。Foundation に業務固有の型を集めない。
- Core / Analysis に WPF、App、CLI、互いの参照を入れない。既存の Client、Contracts、Server、Export、ElasticArtifactGen に上位への参照を足さない。通信や保存形式、Unity 側には手を入れない。
- 表示向け通知の契約型は、利用する型に応じて R4 で Core か Wpf.Foundation に置く。Core に置く契約は WPF の型を公開面に出さない。Wpf.Foundation に置く契約は業務固有の記録型やスナップショット型を持たない汎用型に限る。Dispatcher への引渡しは App が実装し、機能へ渡す。
- 実際の移動単位は責務ごとに決める。例えば `LogRecord` は `DebugStudioTextFormatter` を呼び、同じ formatter が `LogRecord` を読む。両方を純粋な .NET のまま同じ側へ移し、逆参照を作らない。`Core/Composition`、具象 transport、ファイル・HTTP の準備や永続化の開始は App 側に残す。
- `DebugStudioServerSessionTransport` は Client が App に許した internal 型を使用する。App に実装を残し、Core 側の契約に渡す。friend assembly の拡大や public 化は移動の手段にしない。表示側が使う出力・問い合わせは必要な操作と結果だけを公開し、具象 I/O を App から渡す。新しい境界の型は該当スライスで実際の呼出元を根拠に決める。

### 段階を分ける理由

最初の 3 型に `TelemetrySessionAttributesStore` を含めない。これは Welcome の属性を SessionId 別に保持し、接続前のリセットをまたいで自動保存・明示出力・Elastic が読む。型は Export.Models を使う。`SessionMessageRouter` がこれを直接更新するため、router を先に動かすと App への逆参照か Core → Export が必要になる。DS-R1 の残りでは、属性の保存先を App に残し、Core の router が App から渡された callback で Welcome の属性を反映する形にした。[現行の順序](../../tools/DebugStudio/README.md#受信cli自動保存)を基準に、交渉状態の更新、属性の更新、`CapabilityWelcomeReceived` の発行の順は変えていない。

## 3. 追加と終了の契約

### 1 回の登録で表示と解放を結ぶ

1. App が共有サービスを 1 組作る。各機能の登録は、安定した ID、表示名、既存グループ・種別・順序、テンプレート辞書と VM の生成方法を一緒に渡す。動的 DLL 探索や DI 基盤の導入は不要。
2. App は生成前に空・重複 ID と未対応の配置を拒否する。生成した VM の購読解除をその場で引き受ける。途中の失敗でも取得済みの所有物を解放する。Shell には定義と生成済み VM の順序付き一覧を渡し、復元時に VM を作り直さない。
3. `MainWindow.xaml` の接続バーとステータス表示は Session 機能が提供する内容を Shell の表示枠へ渡す。パネルと同じ Session VM を使う。Hierarchy からの取得要求は共有サービスを通し、Inspector の VM を直接呼ばない。
4. 隠す・再配置・XML の復元は VM と Session の寿命を終えない。現行では Commands の VM が CLI と共有する期限判定を駆動する。R6 で定期処理を App 側の寿命に移し、Commands の表示を登録するかにかかわらず共有の期限判定を動かす。LogViewer の View が DataContext に合わせて張り替える購読は別に扱う。
5. App が終了処理を 1 回だけ進め、レイアウトを保存し、待受・購読・通信を解放する。受信を締め切り、受け入れ済みの自動保存対象をキューへ渡し終えてから保存の購読を解除する（DS-R4 第1段階で成立）。writer は正常時にキューをファイルへ書き終えてから解放を完了する。レイアウトのシリアライズが失敗した場合も残りの解放を試みる。Session の最終解放を委譲している間は App からの二重解放を禁止する。委譲を外すなら旧経路の除去と新経路の確認を同じ段階で行う。

### 互換性を何で測るか

- 現在の 6 ID、配置、`--listen`、CLI の接続先・入出力、NDJSON の意味、既存レイアウトの再利用を維持する。旧 6 枠の XML を同じ 6 枠で復元し、既定配置への無言の初期化を成功と数えない。
- R4 の一覧登録と復元を扱う段階で、有効な旧 6 枠の XML を 7 枠の登録で読み、保存済みの枠をそれぞれの VM に再接続する。新規枠は登録上の既定グループを手掛かりに、下記の規則で補う。テスト登録で確かめる。
- 追加が理由の欠落と、旧配置に必要な ID が欠けている状況は共通の復元規則で判別する。旧 6 枠の欠落、未知 ID、壊れた XML は従来どおり既定配置への復帰を確かめる。正常系には、同じ既定グループの枠をすべて移動した旧 XML、移動先が複数に分かれた場合、候補の枠がフロート中にしかない場合を含める。既存枠の位置・サイズ・選択を保ち、規則どおりに追加できることと、保存・再起動の後も新規枠が 1 つであることを確かめる。
- 「登録だけ」の範囲は、同じデータ源・配置・寿命で足りる場合。表示は共有値を変更せず、常時更新する場合は R4 が提供する表示向け通知を使う。プロジェクト参照、solution、テスト、CI の登録は付随する。新しいプロトコル、ドック種別、共有データの追加は別の設計判断。

旧 XML に `DefaultGroupKey` と pane の対応は記録されない。`DefaultGroupKey` は既定配置の組み立てで使い、作成時に pane の名前を付けていない。R4 の復元計画では、保存された `ContentId` と登録のグループ・ドック種別を突き合わせ、新規枠の追加先を一意に決める。候補は、同じグループと種別のドック済みの枠がいる pane を使い、複数なら登録上の `DefaultOrder` と同順位の扱いで選び、使える pane がなければ既定側に作る規則。既存枠の再配置を伴わないことを条件に、R4 で具体化する。

### 表示向け通知の隔離（R4）

R4 は App 内で Store と SessionService の両方から表示へ渡る経路を切り替え、R5 までに §2 の契約型を使って機能を組み立てる。受信・リセット・CLI 送信を進めるスレッドで描画の完了を待たず、1 つの表示の例外を後続の購読先や受信、再接続、自動保存へ戻さない。交渉状態の更新、記録の受付、CLI 応答など、表示以外の処理は引き続きそれぞれの所有者が行う。R4 の検査では、描画を保留して受信・保存・再接続が進むことを確認する。別の検査で表示処理に例外を起こし、Dispatcher が稼働したまま他の表示と自動保存が進むことも確認する。

UI への引渡しで必要な値の写しを作り、表示が使う順序と取りこぼしの扱いを入力ごとに定める。最新状態への集約と、順に残す必要がある履歴を区別する。購読解除だけではすでに Dispatcher に渡った仕事は消えないため、リセット・再接続前の通知や解放済み VM の処理が後から画面を更新しないことも R4 で確かめる。後続の機能はこの境界を使う。

## 4. 進める順と各段階の出口

| 段階 | 入口と変更 | 進める根拠 | 主な検証環境 |
|---|---|---|---|
| DS-R0（完了） | 現況、禁止依存、最初の移動単位を照合し、ツール直下の現況案内を書く | 6 枠と非表示の呼出元、終了経路、反例を追え、最初の切り出し範囲を決められる | Cloud で静的確認 |
| DS-R1（完了） | 初回は TelemetryStore とスナップショット 2 型、対応テストとビルド配線を Core へ移した。残りの Store・モデル・検索、セッションの状態遷移、受信の振分けは [PR #439](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/439) で移した | Core 単独で検査でき、受信・リセット・保持・保存を既存 App から同じインスタンスで使える | .NET と Windows 結合 |
| DS-R2 | 保存ログをもう 1 箇所から使う時に、CLI の解釈だけ Analysis へ移す。R1 と独立 | 同じ入力で件数、未知・欠測、診断元、出力と終了コードが一致。利用先が無ければ保留 | .NET |
| DS-R3（完了） | 共通 MVVM と Style、登録の値型を Foundation に移した | 個別機能と AvalonDock への参照がなく、既存のリソースを解決できる | Windows |
| DS-R4（完了） | 下記の 3 段階を順に個別計画で進めた | 旧 XML を 6 枠で復元し、7 枠の登録では旧配置を保って §3 の規則で追加枠を補う。通知隔離・終了・登録の検査が Shell の移設後も成立する | Windows |
| DS-R5 | R1 のログ経路と R4 の出口を満たした後、LogViewer を最初に独立させる | 検索、選択、追尾、出力、再表示、終了を維持。Shell への特例が要れば R4 の設計へ戻す | Windows |
| DS-R6 | R5 の手順で Telemetry、Inspection、Commands、Session を順次移す。各機能のデータ境界を先に用意し、定期的な期限判定を App の寿命に結び直す | 1 機能ごとに単独で戻せる。GUI と CLI の期限と遅延応答、Commands の表示登録がなくても進む定期処理を照合し、手動接続と自動待受、CLI 読取り、終了を通す | Windows |
| DS-R7 | 初回の移設から各差分で見た参照規則を自動検査にまとめる | 禁止参照を入れた例で失敗。常時更新する 7 枠目を登録し、旧配置の復元と表示隔離を再確認する。Core・Shell・既存 Viewer の製品コード差分ゼロ | 静的検査と Windows |

### DS-R4 内の順序

1. **通知と終了（完了、[PR #426](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426)）。** App 内の 6 枠で通知を隔離し、終了時の競合を解消した。契約型は App 内に置いたまま（`UiNotificationSubscription`）で、公開の置き場は §2 に従って後の段階で決める。現在の動きは [現況案内](../../tools/DebugStudio/README.md) の「起動、接続、終了」と「受信、CLI、自動保存」にある。
2. **一覧登録と復元（完了、[PR #430](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/430)）。** 6 枠の定義・VM factory・テンプレート辞書・表示の停止を App の一覧にまとめ、接続バーと Session パネルを同じ VM に結んだ。旧 6 枠の XML を復元し、足りない登録だけを §3 の規則で補う。最初の `Show` までの失敗は、取得した資源を回収して終わる。検証中に見つけた通信の停止は [PR #434](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/434) で直した。現在の動きは [現況案内](../../tools/DebugStudio/README.md) の「起動、接続、終了」と「ドックの 6 枠」にある。
3. **Shell の移設（完了、[PR #437](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/437)）。** ウィンドウ、ドック配置の保存・復元、枠の在庫を `DebugStudio.Wpf.Shell` へ移した。Shell は Foundation だけを参照し、必須の 6 ID・テンプレート辞書・配置の保存先・終了の開始は App が渡す。寸法も既定から変えた固定基準版の配置を対照に、第2段階までの挙動が変わらない事を確かめた。現在の動きは [現況案内](../../tools/DebugStudio/README.md) の「起動、接続、終了」と「ドックの 6 枠」にある。

### 各移設で残す確認

| 影響する経路 | 既存の起点と、次の設計で確かめる差分 |
|---|---|
| 表示・出力（R1、R5、R6） | 同じ入力を使い、表示順、選択、保持、明示出力、保存ファイルへの記録を移設前後で比較する。Telemetry は `TelemetryWindowViewModelTests`、`TelemetryExportServiceTests`、`TelemetryPersistenceServiceTests` から始める。保存は画面の選択に依存させない |
| 起動・終了（R4〜R6） | `AutoListenTests`、`CliReadServiceTests`、`ControlLifetimeTests` から始める。通常起動と自動待受、再接続、保存中の終了、購読解除に失敗した場合を分ける。利用者に接続先の再指定や保存の再開を求めない |
| ドックと表示資源（R3〜R6） | `ToolWindowRegistrationTests`、`ShellLayoutRestoreTests`、`AppStartupFailureTests` の保証を App の組合せに残す。Shell 単体の検査は `ShellInventoryLayoutTests`（枠の件数を変える）にある。Windows で別 assembly の辞書とテンプレートが実際に解決できるかも見る |

**R6 で再確認する終了時の競合。** DS-R4 第1段階は、次の 3 つの経路を App 内で解消した。機能を別 assembly へ移す時に、同じ検査が移設後も成り立つ事を見る。

1. 送信開始と Close: 表示への通知は非同期なので、CLI の送信開始は UI の描画を待たない。
2. 送信中の取消しと Close: 試行の失効で送信を取り消し、停止は上限を過ぎると socket を中断して進む。
3. Log・Telemetry の受信中の Close: 締切前に受理した記録が保存のキューに届くまで購読を残し、writer の書き出しを待ってから閉じる。

検査は `ShutdownOverlapTests`（手動と自動待受の Close、強制終了の子 process、レイアウト保存と writer の失敗）と `NotificationIsolationTests`（描画の停止と例外、試行の遅着）、`DisplayedViewTests`（実際の View を表示した時の描画）にある。

これらは検査の起点。実行した結果と未確認の範囲は各スライスに記録する。R7 はプロジェクト定義と実際の参照から依存を取得し、開発者に同じ機能一覧を別途入力させない。

## 5. 並行作業と撤退の線

- [#409](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/409) の CLI 変更は、DS-R0 の基準版より後に `develop` へ入った。R2 の着手時に統合先で実在するコマンドとテストを採り直す（§6）。R1 と R3 は設計を並行できるが、App の参照、solution、テスト移設、CI の変更は先に入った差分を取り込んでから行う。
- 各移設で `DebugStudio.sln`、`DebugStudio.Linux.slnf`、テストの所属、内部型へのアクセスと [Windows CI](../../.github/workflows/debugstudio.yml) の TRX 本数・実行件数の下限を照合する。テストを移しても検査が消えないことをテスト名単位で確かめる。CI の緑だけで判定を代替しない。
- Windows での実行や証拠の受け渡しを要するかは各計画で決める。Linux でのビルドは XAML の解決、Dispatcher、終了動作の証明には使わない。承認済みの保存・取得経路を使えない段階で正式な判定を宣言しない。
- 1 回の移設で旧実装と新実装を両方起動しない。互換性が崩れたらその移設を単位に戻し、所有・依存・外部動作の変更が必要なら該当段階の設計を開き直す。新しい Viewer の開発、データの追加、性能改善、Unity の変更はこの計画から切り離す。

## 6. 完了した段階から引き継ぐ入力

現在の構造、通知の順序、検査の有無は [DebugStudio の現況案内](../../tools/DebugStudio/README.md) を起点にする。次の表は、各段階の計画を作る時に使う。

| 渡す先 | 分かったこと | 計画で行うこと |
|---|---|---|
| 容量か属性の保存先を変える時 | 保持容量 256 が、Core の `TelemetryStore` の既定値、App の `ElasticTelemetryPushService.RetainedTelemetryCapacityHint` と `TelemetrySessionAttributesStore.MaxSessions` に別々に書かれている。初回の移設で assembly をまたぐ対応になった | 容量を変えるか属性の保存先を動かす時は、3 箇所の対応を保つ。1 箇所から導けるかを検討する |
| DS-R2 | #409 は `DebugStudio.Cli/Offline` に `AssetRetentionSnapshotReader`、`SceneRetentionReport` と `telemetry --scene-retention` を加えた。App と Client は変えていない。[保存ログの診断計画](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/055f721b3f45a3c666253b344f6427ef220e05fe/docs/handoff/DEBUGSTUDIO_TELEMETRY_ANALYSIS_PROGRAM.md) は、同じ場所に診断を順に足す候補を持ち、共通の判定基盤を先に作らない | 移設する対象と順序を、その時点の診断計画と照合する。現況案内の CLI の説明も統合先に合わせる |
| DS-R5・R6 | `AppResourceAssertions` は、`App.xaml` の共通辞書、機能別の辞書、6 枠のテンプレートを固定で照合する | 機能別の辞書やテンプレートを移す時は、この期待値の更新を責務マップに入れる |
| DS-R5 以降 | 表示の更新を `Background` 優先度の非同期にすると、描画が次の更新を呼ぶ経路は終わらなくなるか、他の枠を待たせる。第1段階では、Hierarchy の一覧の作り直しが選択の書き戻しを起こす経路と、LogViewer の追尾が 1 行ごとに scroll を投入する経路で実際に起きた。同期の基準版では見えなかった | 枠を足す・移す時は、実際の View を表示した状態で、選択・追尾・連続受信を基準版と比べる。表示を開かない VM のテストだけで代えない |
| DS-R5 以降 | 観測用の口で試行を止める検査は、口の待ちが取消しで先に抜けると、後ろにある製品の確認に届かないまま成功する | 締切の後に続きを実行させる時は、締切を通してから完了済みの待ちを返す。製品の確認を消して失敗する事を 1 度確かめる |
| DS-R5 以降 | 旧配置の対照は、固定した基準版の製品が保存した XML を、同じ基準版の新しい Window で読み直して採る。環境変数 `DEBUGSTUDIO_R4_BASELINE_LAYOUT` と `DEBUGSTUDIO_R4_BASELINE_OBSERVATION` で渡すと、`ShellLayoutRestoreTests` が候補版と比べる。省くと試験が作った 6 枠で往復だけを見る。1 つの原本では全項目を観測できない。左右の枠をすべて退避すると幅が観測から消え、Inspector を浮動にすると右の枠が XML から消える | 配置に触る時は原本を 2 つ採る。「退避」は LogViewer を浮動、Hierarchy を非表示、Session を auto-hide にし、Inspector は動かさない。「選択」は左の 2 枠を残して既定でない Hierarchy を選ぶ。どちらも左右の幅と下部の高さを既定から変え、3 値が観測に残る事を確かめてから使う |
| DS-R5 以降 | `ShellLayoutObservation` は auto-hide の辺の左右を区別しない。`ShellLayoutRestoreTests` が最初の XML の辺と直接比べている。`ShellInventoryLayoutTests` の位置の比較は途中の入れ物の型も含むので、見た目の位置を保ったまま入れ物を畳む変更でも失敗する | 配置の構造を変える時は、失敗が位置のずれか、表現の違いかを分けて読む |
| DS-R5・R6 | 既定の配置グループの名前（`left-stack` など）は、App の登録一覧と Shell の規則の両方に文字列で在る。誤った名前は起動時に拒否される。必須 ID の登録漏れが複数あっても、診断に出るのは最初の 1 件 | 機能を別プロジェクトへ移す時に、グループ名の公開元を決める |
| DS-R5 以降 | `startup-error.log` の既定パスを通る自動テストは無く、配置の既定パスのテストも LocalAppData とファイル名だけを見る。強制終了の試験は、保存の直前の口が 1 回呼ばれた事を見るが、配置ファイルの書込みの完了は見ない | 保存先か終了の順序に触る時に、完全なパスと書かれたファイルの検査を足す |
| CI を変える時 | Windows CI は、全 TRX の本数と成功件数が揃えば testhost の異常終了を成功と扱う。既知の停止は App.Tests だけだが、対象を App.Tests に限っていない | 例外を App.Tests に限るかを決める |
| DS-R5 以降 | 辞書のキーの競合は、解決した URI で同じ file かを見分ける。`Source` を持たない入れ子の辞書へ 2 経路で届くと、同じ内容でも競合として起動を拒否する。結合した辞書のキーを親が上書きする形も拒否する。今の登録にはどちらも無い | 辞書を別 assembly へ移す時は、機能の辞書を `Source` で結合し、上書きに頼らない |
| DS-R5 以降 | 復元の途中で VM factory を呼ばない事は、`Content` が一覧の VM と同一参照である事と、serializer が factory を受け取らない構造で確かめた。呼出し回数は数えていない | 復元の入口に factory を渡す変更をするなら、回数の検査を足す |
| DS-R6 | CLI の要求を Unity へ送信している最中に期限が来ると、送信の取消しで接続全体が切れる。手動待受の画面は Stopped になるだけで、CLI の期限が原因だと読めない。受信側の終了が先に届くと、応答も時間切れでなく切断の失敗になりうる（コード上の競合で、再現はしていない。#434 より前からある） | Commands と期限判定を移す時に、1 つの送信の期限で接続を切るか、理由をどう見せるかを決める |
| DS-R6 | 通信の停止の 3 秒の上限は、socket の `Abort` が戻る事に依存する。`HttpListener` の実物で元の停止を再現する恒久の試験は無い。再現には .NET の非公開の lock が要り、#434 の検証では commit しない試験で確かめた | 通信の包みか .NET の版を変える時は、同じ再現を取り直す |
| DS-R6 | `ShutdownOverlapTests` の `ManualCloseStopsWithGuiSendInFlight` は、socket の中断を包みの外側だけで見ており、コメントの言う範囲より狭い。`TelemetryWindowViewModelTests` には、規則で禁じている `Task.Delay` が 2 箇所残る | 該当する機能を移す時に、コメントと待ち方を直す |
| DS-R5 | LogViewer は更新のたびに全行を組み直す。第1段階は投入と scroll をまとめただけで、組み直しは変えていない | 移す時に、行の差分更新にするかを決める |
| DS-R6 | 次は第1段階で見つかり、変えていない。Hierarchy は選択のたびに一覧を作り直すので、矢印キーで先頭へ戻る（基準版から）。Export と Elastic の完了表示は `Dispatcher.Invoke` のまま。未接続で CLI の command を送った時の失敗の文言。表示の callback の中で入れ子の Dispatcher を回す場合の描画順は決めていない | 各機能を移す計画で、直すか残すかを決める |
| DS-R6 | 強制終了（`Application.Shutdown()`）の Close は、受理済みの配送を期限なしで待つ。また、試行の取消しだけで保留中の command の期限掃除を始めない事は、code で確かめ、専用の検査は無い | 定期的な期限判定を App の寿命に結び直す時に、待ちの上限と、この検査を足すかを決める |
| DS-R5・R6 | 1 つの解除の失敗で残りが飛ばない事を見る検査は、private の field 名と、購読の closure の形に依存する。解放の検査が数えるのは App の assembly の handler だけで、LogViewer と Telemetry の VM が内部に持つ状態 object の購読は対象外 | 画面を別 assembly へ移す時は、数える対象を移した先へ広げ、解除を 1 つ外すと失敗する事を確かめる |
| DS-R5・R6 | 解除の失敗に専用の検査が無い所は、LogViewer の View の切離し（`_scroll.Abort()` が投げると同じ呼出しの解除 3 件を飛ばす）、CLI の要求ごとの後始末（失敗は受付の loop が記録なしに捨てる）、通常の組立で使わない `DebugStudioClientSessionTransport`（内側の切断通知の別の購読者が投げると解放まで進まない） | その所有者を移すか変える時に検査を足す。使わない transport は、残すかを先に決める |
| DS-R6 | CLI の接続では、同じ WebSocket の `Dispose` が接続の処理と listener の両方から呼ばれる。今の .NET 8 の実装では 2 回目は何もしない。また、Windows の `HttpListener` の握手は呼出しの中で終わるので、握手の待ちだけが取り消される経路は起きない | .NET か通信の実装を変える時は、この 2 つを確かめ直す。握手が非同期になるなら、遅れて成立した接続を閉じる処理を足す |
| DS-R6 | listener の解放と重なる検査 2 件は、10 秒の上限を超えた時の扱いが粗い。握手の検査は時間切れと製品の失敗を型で分けず、待受の検査は失敗した後に thread の終了を待たない。製品の誤りを隠す順序は見つかっていない | このテストに触る時に、時間切れを分け、回収の前に thread を待つ |
| DS-R6 | App 側の Hello の完了が古い試行に届かない事は、Core の検査と code で確かめ、App の配線だけを外した時に落ちる検査は無い。受理した記録の保存の完了を直接待てる同期点も無い | Session を移す時に足すかを決める |
| 保存を変える時 | Export の writer は、Debug 構成で保存の失敗と trace listener の失敗が重なると、書き出しの loop が止まりうる | writer に触る時に、診断の失敗を loop の外へ出さない |
| CI を変える時 | テストの終了値が 0 の時、CI は TRX の本数と件数を見ない。`src/DebugStudio.ElasticArtifactGen` はテストのコマンドでは build されない。`tools/DebugStudio/TestJsonSerialization.cs` はどのプロジェクトにも入っていない | 終了値 0 でも件数を見るか、生成ツールの build を足すか、残った file を消すかを決める |
