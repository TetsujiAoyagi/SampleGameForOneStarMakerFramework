# 起動トークンの取消通知が失敗しても初回の終了処理を続ける（#336）

## 0. メタデータ

- type: slice
- status: revision 1、判定 C・証拠監査・全回帰ゲート完了、owner のマージ判断待ち
- branch: claude/shutdown-cancel-isolation
- implementation base commit: 194fe7873fe549f0e4b81c8222961e34cbbf3a54
- implementation head commit: 59e29c3b89b6fe775806e0c01216448c782c8a6c
- A3 凍結記録: 2026-12-25、owner の各計画の Phase A・B 実施指示により revision 1（計画 ff2503d4ad48bb725b55d5a71fa56ca68702f163）を凍結。§5 の限定経路・対象集合を含む。
- risk: high
- owner: root
- created: 2026-12-25
- expires: 2027-02-28 または当該スライスの終了時
- harvest to: Architecture §04 の終了処理とサービスの解放契約
- 取得案内: 凍結原本は commit `c29584017c72882060599d3a079a7284caed1c4f`（当時の base `5249e79ec44a696f792715bf833c4345dd6f2bb2`）。統合後の固定レビュー入力、T1、判定 C、全回帰の原本を同一 PC 向けにローカル固定し、各取得案内から別セッションで取得・照合済み。
- 引継ぎ票: 次は owner のマージ判断。対象実装は §0 の固定 head、全回帰を実行した checkout は §7。採用する証拠と取得案内を Phase D で確認してから、harvest、task 終了、後始末へ進む。

## 1. 目的と対象外

- 目的: アプリの停止時に起動トークンの取消通知で例外が起きても、ほかの通知と初回の終了処理を最後まで進め、通知の失敗を診断できるようにする。
- 利用者: 起動時にサービスを組み立て、停止時の後始末を登録するゲーム開発者。
- 現況: #336、#327 §4 E、#329 §3。起動トークンは `OnServicesInitializing` などに渡る。`AbstractApplicationInitializer.ReleaseAll` は `Application.quitting` から購読を外した直後、後段の解放より前に `_cts?.Cancel()` を実行する。登録先が投げると残りの通知の後で AggregateException が伝播し、その呼び出しではサービス・Director・資産・UI・テレメトリまで届かない。次回の Cancel で同じ通知は起きず、二度目の後に調べると漏れが隠れる。
- 根拠: 起動、起動失敗、終了、SubsystemRegistration の経路を静読。前任の b5633d9a のメソッド抽出実験で、正常2件・失敗1件の通知後、初回は解放6段に到達せず、次回は全段到達。依存は代替であり Unity 上では未確認。対象メソッドは現 base と同じ。開発中の #343（7baaa6e8）は同じファイルの起動側に追加があるが終了側と該当 fixture に変更はない。実装前に再照合し、終了順・サービス所有が重なる場合は統合先確定まで保留する。
- 要求・制約: 初回の取消を省かず、失敗を隠さず、同期終了順、購読・静的参照・アセット所有と閉鎖の境界を維持する。公開面を増やさない。
- 対象外: 後続の Dispose 自体が投げた場合の再設計、再入終了の新しい規則、起動の非同期手順（S4-5b）、遅れて完了した Scene（#338）。閉鎖済みの Scene をもう一度 unload しない。
- 問い: 取消通知だけが失敗した場合も最初の終了で資源を解放できるか。次に進むには失敗通知の診断と後段の実行の両方が必要。未決事項なし。

| UC | 利用者が決めるもの | 自動決定 |
|---|---|---|
| 停止を購読する | 開発時に自分の処理を停止する callback を起動 token に登録 | 実行時にフレームワークが既存の終了契機で通知、記録、解放。追加操作なし |

## 2. 意思決定と受け入れ境界

- I1 一件の失敗で通知先や後段を失わない。quitting は直接、SubsystemRegistration と起動失敗は外側で例外処理するが中断後には戻らない。起動途中で一部しか作られていない経路もあり、サービスの logger は常時利用できない。
- I2 診断を失わず、同じ停止を再度呼んでも通知・実体解放・登録済み sink の Flush を重複させない。既存の TearDown は再度終了を呼ぶため、その前に観測する。通知中の任意の再入やログ機構自身の故障は未確認。
- S1 正常時の通知順と同期の解放順を維持する。通知中にはサービスが使え、終了後には静的な所有が残らない。
- AC1（I1,I2,S1）正常・失敗・正常の登録で全て1回呼ばれ、初回直後に §5 の解放を確認。失敗した callback の例外が1回だけ記録される。2回目の終了後も各回数は同じ。
- AC2（I1,I2）別々の識別子を持つ2件の例外を挟んだ複数通知でも両方の失敗を個別に観測し、初回で解放。通知0件、正常通知だけの対照では余分なログなし。
- 境界は通知失敗1つ。終了全体の再設計には分割・拡張しない。全 AC と §5 の判定証拠を満たし反証なしで GO、欠落は NO-GO。成立時に終了。例外承認・決定記録なし。

## 3. 責務マップ

起点は `unity/Assets/OneStarMaker/`。既存 namespace・asmdef・Game → Framework の向きを維持する。

| ファイル | 行数と増分 | 所有・依存・試験 |
|---|---|---|
| Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs | 1565 +14 | 起動 CTS と終了順を持つ既存の所有者が通知だけを隔離。500行超だが当該 try 以外の寿命を動かさず、サービスや汎用例外処理を新設しない |
| Tests/Bootstrap/BeforeSceneLoadServiceStagingTests.cs | 245 +105 | StagingInitializer による起動と終了。テストが所有する CTS 登録、Scene、sink、fake backend の後始末も同居。50%を超えても既存の起動準備を共有 |

## 4. 実装計画

1. §5 の試験を先に置く。旧実装で例外の出力形式だけでなく、初回に残るサービスと資産を確認する。
2. `ReleaseAll` の `Cancel()` だけを try で囲う。`SceneDirector.Dispose` と同じく AggregateException の直接の InnerExceptions を各1件、その他はその例外を `Debug.LogException` に渡す。入れ子を平坦化しない。`Cancel(true)`、通知の遅延・再実行、解放全体を覆う catch は使わない。正常時の追加割当なし。診断に起動途中の logger を要求せず、既存の Unity のログ経路を使う。
3. 通知後の既存順（サービス、CTS、Director、資産と Directory、UI、Telemetry）を変えない。例外時も同期で続ける。Editor 依存なし、`#nullable enable`、record 禁止、破棄可能な Unity Object は `== null` で確認。新しい公開 API・依存や所有者・寿命変更が要れば A に戻す。

## 5. テストとレビュー計画

完全名の接頭辞は `OneStarMaker.Tests.Bootstrap.BeforeSceneLoadServiceStagingTests.`。

| 条件 | テスト |
|---|---|
| AC1 | `CancelFailure_FirstCleanupReleasesResources`。RunBefore 後、非公開 _cts を同 fixture の置換手法で読み、初回 RunCleanup の前後を比較。各正常通知中はサービス生存と未 Flush を確認し、正常対照でも通知から Flush まで同じ順を観測する。直後に token の取消済み、_cts・各サービス参照・ActiveVfxRuntimeHost・UpdateSystemRuntime.Coordinator の解消、Director 閉鎖、backend 返却1回、Scene の unload 要求0回、アセット台帳0、sink の Flush 1回。二度目も同じ回数 |
| AC2 | `CancelFailure_ReportsEachAndContinues` と `CancelSuccess_NoExtraNotifications`。例外2件と正常対照で同じ終了観測。各例外は型と固有文言を先頭から照合し、外側の AggregateException だけのログでは通さない。複数時は順序を契約に加えない |
| 既存の部分起動 | `HookFailureAfterAllServices_ReleasesEveryServiceAndTheVfxStatic` と `ReleaseAllInsideUpdateSystemHostHook_TheReturnedHostIsStillReleased` を含む既存 fixture を維持 |

- `ReplaceAssetManagement` で本物の管理クラスと FakeAssetBackend に差し替え、App 所有で1件取得。さらに同じ管理クラスに既存の `Scene_ReleaseAll_SkipsBackendUnload_AndReleasesAssets` と同じ方法で未 unload の Scene を1件ロードし、LoadSceneCallCount が1、UnloadSceneCallCount が0であることを事前確認する。FakeSceneFactory、FakeLoadingDisplay、テスト用 UICommon と SceneResourceMap を使い空の実 Director を同じ手法で置く。閉鎖は保持した Director の `_closedToken` を事前取得し取消前後を比較する。`AppTelemetry.AddSink` の試験用 sink で Flush を数える。通知と Flush の中では観測値と順を記録するだけにし、例外が捕捉されないよう終了後に assert。生存の事前確認は fixture で生成したサービスに限り、常に null の DebugSocket は除く。後始末は finally で自分のオブジェクトを回収し、TearDown へ渡す。待機に Delay や Sleep は使わない。ログは LogAssert とテスト中だけの収集で件数と内容を照合し、無関係なエラーを許容しない。
- P1 は通知を元の無保護呼び出しに戻し AC1 の初回解放を落とす。P2 は集約例外だけを記録して AC2 の `CancelFailure_ReportsEachAndContinues` を落とす。

- T0 は `pwsh tools/contract-audit.ps1 -BaseRef origin/develop` と `pwsh tools/docs-audit.ps1`、差分検査。T1 の起点は `OneStarMaker.Tests.Bootstrap|OneStarMaker.Tests.AssetManagement.AssetManagementTests`。B はこの範囲と参照検索で見つけた影響先に絞り、テストを先に追加して旧実装で指定した失敗、その後で修正を確認する。
- Unity 6000.6.9f1、対象 checkout の Editor を閉じた状態で `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -WithGraphics -Filter '<上記の正規表現>' -OutputRoot <毎回新しい空ディレクトリ>`。標準 runner の PC 全体の順番待ちに従う。終了時の停止は Harness README の既知 stall 規則に限る。終了コードだけで通過としない。
- B と別の新規セッションで発見 C、独立レビューの収束後、判定 C が GO 候補で同 filter の限定 run を取り直す。表の各テストと全ケースが XML で Passed、失敗・不確定 0、自然終了と step の成功を照合する。誤実装の patch は判定 C が本節で指定した誤りを1つずつ戻し、同じ範囲で名指しした失敗を確認する。コンパイル失敗は検出の証明にならない。
- head・引数、XML、ログ、step、監視 summary、patch と結果を保存し、所見を除いた固定入力を独立の C′ に渡す。独立レビューと証拠監査には設計・実装・判定に未関与の別セッションを予約。別系列を優先し、同系列の場合は共通の盲点が残ることを記録する。証拠監査と依頼分の外部実装レビュー後、最終 head で同じコマンドから `-Filter` と値を外して全 EditMode 回帰を1回行う。適用除外なし。
- Unity は未実行。既存 EditMode 経路で閉じる。追加の操作・目視・高コスト証拠・人による判定・専用照合スクリプトはなし。初回の試験が成立しなければ環境と製品を切り分け、観測条件を変える場合は A に戻す。
- A0/A1 は OpenAI GPT-6（Codex）。前回の計測を補助資料とし、正式な判定は当該 head で行う。

### 5.1 A2 の独立レビューと A3 の採否

- A3 統合担当は OpenAI GPT-6（Codex）。A2 は観点ごとに別の新規セッションで実施。互いの所見は回答の記録まで隔離した。同系列のため共通の見落としはあり得る。
- 目的レビュー（OpenAI GPT-6）は目的と利用者の原文のみ。SHA-256 `FC9222585F4C35AAD5CBE26DA23B6475F3E4EF3714D503878C4452EC69E34D54`。
- 構造・責務・寿命・検証経路（OpenAI GPT-6）は §0 の固定 base の clean detached checkout と A1 全文の固定 copy。SHA-256 `766198FD1AEC97CF68C0CD4341424745C88529DAA8FA35D0110B63F3D9026EB7`。
- 代替構成（OpenAI GPT-6）は同じ固定 base と A0 限定の原文。限定 copy の SHA-256 `9386ABD138C9BF503B5EE4C65F643EAC3452AF1D08269EB39CEE15291DC53315`。A1 を渡していない。
- 目的レビューの初回での解放、複数失敗の診断、再実行不要を採用。代替案の Cancel(false) と同じ全通知を、既存の引数なし Cancel で実現する。診断自体の障害を隔離するために例外を黙殺する案は採らず、Director と同じログ経路を使う。
- 構造レビューの正常対照での順序観測を採用。外側の catch と TearDown に隠れるため、1回目の直後に実体解放と静的状態を直接見る。Scene の二重 unload も検査する。
- 目的と利用者の変更なし。外部計画レビューは下記。凍結は §0 に記録した。

- Draft PR #354 外部計画レビュー1巡目（OpenAI GPT-6、起草・A2 と別の新規セッション）。同系列のため共通の見落としは残る。固定 head `253cc70b1ca0822b62fc62fcb308cc6119e3909d` と base の実装を静的に照合。阻害なし。Scene なしでも成功してしまう対照、生成しないサービスと Flush 内の検査が失敗を隠す危険の指摘を採用した。目的・利用者は不変。既定の責務・方式と受け入れ条件を変えず観測を具体化したため、A2 は再実施しない。

## 6. Phase B 実装結果

- 実装担当は OpenAI GPT-6（Codex）。凍結 c2958401 の revision 1 を照合。起動トークンの Cancel だけを例外処理の対象にしました。失敗した各通知を個別に記録し、サービス、Director、資産とテレメトリの解放を初回の終了処理で続けます。
- Unity 6000.6.9f1 EditMode（Windows、描画あり）。修正前は通知失敗の2件で、初回終了後にトークン源が残り、通知ごとの例外記録も不足。通知なしと正常通知の両ケースを含む159件が成功。修正後は Bootstrap と AssetManagementTests の161件が成功し失敗・不確定0件。自然終了、step passed、exitCode 0。
- B 適応。正常通知それぞれの識別子と失敗・Flush の順を記録し、Flush 内でもサービスの解放・Director の閉鎖・資産の返却を観測。すべての検査は終了後に行う。製品差分なし。同じ Unity の161件を再実行し全件成功、自然終了、step passed、exitCode 0。
- B 出口の git diff --check、契約・文書監査はエラーなし。動作確認は対象なし。
- 2026-12-29、公開 head `3e3be6406e27b454471996df2ff3c88b904c86d1` へ `develop` をマージ。`BeforeSceneLoadServiceStagingTests` の競合では、取消通知のテストと develop 側の UICommon 起動寿命のテストを保持した。
- 統合後の T0 は契約・文書監査と差分検査が成功。T1 は §5 の filter、Unity 6000.6.9f1、Direct3D 11 で 173 Passed、失敗・スキップ・不確定 0。XML に AC1・AC2 の4ケース、既存の部分起動2件、競合解消で保持した UICommon テスト3件を確認。Unity は自然終了、watch・runner・step は exit 0、step は `passed`。

## 7. Phase C

- 発見: Codex（OpenAI GPT-6）が統合後の差分を静的レビュー。`ReleaseAll` 内の `Cancel()` だけが例外隔離され、通知後のサービス、Director、資産、UI、Telemetry の順を維持する。公開 API・依存・所有境界の追加はなく、既存の起動 fixture がログ、初回の解放と二度目の呼び出しを観測する。Phase A revision 1 で進められる。差し戻しを要する指摘なし。
- 判定: GO。2026-12-29、OpenAI GPT-6（Codex）の別実行セッションで、統合後の実装 `59e29c3b89b6fe775806e0c01216448c782c8a6c` と HANDOFF だけが異なる checkout `8a7f0c165a0e1702a1e6ed10b154b49b7847b0dd` を使用。統合前の判定原本は取得できなかったため、統合後に通常版と P1/P2 を実行して証拠を取得した。3本とも §5 の filter、Unity 6000.6.9f1、Direct3D 11、同じ173ケースで自然終了。コンパイル失敗・不確定・スキップは0件。

| 実行 | Passed | Failed | 観測 |
|---|---:|---:|---|
| 通常版 | 173 | 0 | AC1・AC2 の4ケースと既存の部分起動2ケースが Passed。watch・runner・step・Unity の exit は0。 |
| P1 | 171 | 2 | `CancelFailure_FirstCleanupReleasesResources` が初回終了後の `_cts` 残存で失敗し、AC2 も個別例外ログの欠落で失敗。 |
| P2 | 172 | 1 | `CancelFailure_ReportsEachAndContinues` のみ、集約例外が1件のログにまとまり、名指しの個別例外ログが揃わず失敗。 |

- P1・P2 は watch exit 0、runner・step exit 1、Unity exit 2。生ログのテスト失敗による終了を照合した。2本とも対象の製品ファイルだけを変更し、各実行後の復元と元のバイト列の一致を確認した。
- 全回帰ゲート: 通過（checkout `8a7f0c165a0e1702a1e6ed10b154b49b7847b0dd`）。凍結済みの `watch-unity-run.ps1 -WithGraphics` を空 filter で1回実行。Unity 6000.6.9f1、Direct3D 11、XML `Passed`、全5,640件のうち5,572 Passed、68 Skipped（`Explicit`）、Failed・Inconclusive は0。描画 VFX の対象名前空間にある222件はすべて Passed。所要46分20秒（XML の test duration 42分28秒）。
- 全回帰の終了: XML 完成後に既知の終了停滞が発生。watcher が project/XML 引数、親 runner、作成時刻で今回の Unity を照合し、XML 完成の約150秒後に対象プロセスを停止した。`forcedStop`、`stopConfirmed`、`runnerExitedAfterStop` を確認し、watch・runner・step は exit 0、step は `passed`。停止記録を含む原本9ファイルを別セッションで取得して元のバイト列と照合し、[全回帰ゲートの既知 stall 例外](../../.agents/skills/osm-workflow/references/flow.md#全回帰ゲート)を適用した。

## 8. Phase C'

- 独立レビュー: 完了。統合後の固定 head で、凍結計画、完全差分、検査原本から終了順と AC1・AC2 の失敗経路を照合。阻害指摘なし。T1 の原本は同一 PC の取得経路で検証した。
- 証拠の監査: 完了（PASS）。固定入力、T1、判定 C の3パッケージを別セッションで取得し、固定 Git 入力、実行対象、パッチの差分と復元、指定の失敗理由、XML・ログ・step・終了を照合。通常版 watcher の配布用複製は無関係なプロセスの引数4件を伏せた。原本のハッシュ、複製の時刻値と終了判定が一致することを監査側で確認した。
- 独立レビューと証拠監査は、所見を受け取らない個別の新規セッション（OpenAI GPT-6、Codex）で実施。同系列の共通の見落としはあり得る。

## 9. Phase D

実装・判定・監査の所見を突き合わせ、全回帰を通過した。owner のマージ判断待ち。ローカル Evidence の取得照合は済み、日次清掃ジョブの現況（直近 `partial`）の確認、harvest、task 終了と後始末は Phase D に残る。
