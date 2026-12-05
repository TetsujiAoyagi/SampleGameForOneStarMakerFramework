# Scene telemetry span の時間依存修正

## 0. メタデータ
- type: slice; status: A1; revision: 1 未凍結; risk: high（span の寿命・非同期と共有状態）
- branch: codex/scene-telemetry-clock
- implementation base commit: ab395dd6480bf239db6fd23f3ee712d542885cd4
- implementation head commit: 未固定
- A3 凍結記録: 未凍結; owner: repository owner; created: 2026-12-05; expires: 完了時; harvest to: telemetry 設計文書
- Phase A snapshot / Phase B result / evidence / C' blind bundle: 未生成。取得案内の引渡し未完了。
- 引継ぎ票: A2 の目的・architecture 独立レビューと A3 統合。凍結前に B を開始しない。固定入力と取得案内は作成後に渡す。

## 1. 目的と対象外
- 目的: SceneDirector の body failure と既存 span alert 購読者の例外が同時に起きる場合の例外優先順位と記録の有無を、実際の FinishSpan 経路と同一例外 instance により、実時計の進行に依存せず決定的に検証できるようにする。
- 利用者: なし
- 対象外: S-9-2 の実装・凍結条件の変更、元 failure の原因断定、汎用時計 API、threshold の意味変更、広範な telemetry 再設計。S-9-2 は revision 4 NO-GO を維持。
- 現況: 元全 EditMode XML は body failure のスタックを示すが elapsed と alert の観測は無く、根因未確定。取得操作は unconfirmed、残されたコピーの package hash と全8 entry hash を独立照合し XML を読んだが正式 fetch 成功とは扱わない。単独成功・別 run の値は根因証明ではない。
- UC ごとの入力: なし。

## 2. 判断と受入境界
- 問い: UTC の時計調整から span の duration を分離しつつ、既存 span lifecycle を決定的にテストできる最小の所有範囲は何か。
- 不変条件: `>` と負閾値無効は維持、公開 API / asmdef 依存は増やさない。alert が投げれば FinishSpan の sink 書込みは起きない。実 span に結びついた時間源を途中の変更や他 async flow が取り替えない。例外時も test の時間源・Level・Thresholds・購読・sink を復元。既存静的設定の並列変更は別の共有状態として隔離し、仮に Shutdown が購読を消すと復元で元購読を再現できないため同時実行しない。
- 成立条件: 同じ body exception と alert exception を準備し、ゼロ閾値より確実に大きい elapsed で alert が実際に発火、同一 alert instance が優先、対象 SceneLoad record は無い。elapsed 0 では alert 0 回、同一 body instance が伝播、Failed SceneLoad record が1件残る。先行 memory alert と混同しないよう alert の種類・回数を検査。
- その他: UTC の start/end は記録時刻、elapsed は別の Stopwatch tick / Frequency から算出。UTC 逆行で elapsed が負にならないことをテスト可能な clock で確認するが、すべての Unity platform に Stopwatch の単調性を無条件に約束しない。0 差・精度・頻度、同一瞬間の alert 不発は正しい。
- 破りうる経路: StartSpan から await を跨ぐ FinishSpan、複数 root/child、span の copy、Level filter、先行 memory notification、Shutdown が threshold とイベントを reset、他 fixture の静的書換え。元 run の相互干渉は排除できない。
- 他の ZeroThresholdProvider: HideFailure / ShowFailure / HideInFinallyFailure は alert が起きない経路を試す。時計が進まないと誤って 0 回になり得るため対照でその経路に到達したときは超過する設定にする。対象 fixture の修正に含める。
- GO: 凍結後の全条件と必須証拠成立。NO-GO: 一つでも未達・欠測。元 failure は履歴を保持し、今回の成功から根因を推定しない。追加設計、未計画公開 API・依存・所有権が必要なら Phase A に戻す。
- 未決事項: なし。A3 後の例外承認・決定記録: なし。

## 3. 設計比較と責務
- 既存 S-9-4b の Stopwatch は経過と UTC を分ける先行例だが injection 口はなく、直接使うだけではテストを決定化できない。SceneLifecycleManager の phase clock は所有範囲も異なる。
- UTC 局所供給案: 開始と終了の UTC を fake にする変更は小さいが、壁時計逆行や低精度を production の duration に残し、将来の telemetry の測定に不適切。
- 推奨: span ごとに捕捉した内部 elapsed source と開始 tick を保持し、既定実装は Stopwatch.GetTimestamp / Frequency。UTC は現状どおり独立して記録する。テストでは async context に限定した内部 override を scoped に設定し、Start 時に source を span に捕捉して Dispose 後も finish まで保持。nested scope の復元、別 async flow・並行 span、例外による終了を検証。これは内部テスト seam であり公開 API ではないが AsyncLocal の状態とコストが増える。source が mutable の場合は concurrent span に共有され得るため test source は同期安全か独立にする。実装で seam の isolation が成立しなければ A に戻す。
- Stopwatch に切替のみ: 実時計の時間進行待ちが残り不採用。static mutable override: 他 fixture / 並行 span に漏れるため不採用。各 SceneDirector に注入: 公開配線・依存波及が大きく、共通 span 以外も変えるため不採用。
- 先行例: [Microsoft Stopwatch](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.stopwatch.gettimestamp) は高分解能 counter を使う場合と UTC fallback を区別する。[Unity Time](https://docs.unity3d.com/ScriptReference/Time-realtimeSinceStartupAsDouble.html) は frame と同時値・対象環境に依存するため汎用 async span の採用候補にしない。Unity の API compatibility と実装対象 platform の動作は B/C で確認する。`GetElapsedTime` の新しい API に依存せず Frequency で換算。
- `Foundation/Telemetry/AppTelemetry.cs` 603行: span lifecycle / sink / notifier を既に併置。clock の production 実装・scope の状態は別 internal file とし、span は時刻 source を保持。Foundation に配置、追加 asmdef 不要。TelemetrySpan は public struct のまま内部 fields 追加で値サイズ・binary compatibility に影響、予想増分 20〜40行。source 自体 60〜100行。API 利用者に再コンパイルを要求しうることをレビューする。起動/Scene/Camera で span が使われ、使用中コピーとコストを確認。
- `Tests/Scene/SceneDirectorTelemetryTests.cs` 597行: 対象 assertion と同 fixture の不発対照を決定的にする。既に500行超、追加テストは既存の Scene テスト分割構造に従う。Foundation span tests に clock と scope の寿命テストを追加。予想増分 合計100〜180行。

## 4. 実装計画
1. 上記内部 clock の seam と span が時間源を捕捉する経路を実装。既定は UTC と Stopwatch を別々に取る。source と開始 tick は同一 source から得る。
2. Scene の正例・0 対照、既存不発試験の確実な超過条件、例外と sink を検証。clock scope と独立 flow、parent/child・開始後の scope 終了、UTC 逆行を検証。
3. 予想外の実装制約・公開面・scope 伝播失敗・性能上の大きな変更は A に返す。Sleep、delay、retry、reflection、閾値演算変更や body からの alert 直接発行は禁止。

## 5. テストとレビュー
- T0: docs-audit、contract-audit と該当 offline 検査。T1: `SceneDirectorTelemetryTests`, `AppTelemetrySpanTests`, `TelemetryLogCorrelationTests`, `CameraSystemTelemetryTests` と StartSpan / FinishSpan 参照テストを検索して起点 filter に追加。Unity batch は A3 で filter と経路を凍結後、B で限定実施。
- T2: 独立 PR の最終全 EditMode を標準とする。S-9-2 統合後の最終固定 head の全 EditMode の扱いは、旧 failure と revision 4 の「1回だけ」の条件を維持して #239 の担当が判断し、必要なら workflow に従い owner に返す。旧 failure と欠測は履歴に残す。develop 取込み自体では A/B/C を取り直さない。正式 observation の欠落は別途 #239 で処理。
- VFX 25 件の Null Inconclusive は owner 受容済み、Passed に数えない。必要な graphics 検証は別途実施。
- C は実装 session と別 session。高 risk のため C' 独立レビューと証拠監査を省略しない。固定 diff と blind 入力を分離し、stage・別 fetch・全 entry 検証と取得案内を残す。T2 は観測を保存し未実施・失敗を成功扱いにしない。Unity 実行経路は既存 run-tests.ps1、未知の API compatibility は未確認で初回 B/C に確認。
- 高コスト証拠: 全 EditMode は読むレビュー完了後の C で原則1回。照合 script: なし、XML / step / observation を独立閲覧。Unity Test は変更時の T1 を除き無変更の反復をしない。
- A1 主担当: Codex / OpenAI 本 session。A2 は別 session の GPT-5.6 Luna / OpenAI 3件、同系列の共通盲点あり。目的レビュー入力 SHA256 a35c72abc68e7344fc8506b52f3160550fba6a83244368dd65f068a3b8e588c2。architecture は固定 base と A1 copy SHA256 3118f9842a1f1b34132a2568c1140558b80d595c71f6098b7b0f347ee3868f3c を照合。代替案担当は初稿を読まず base を調査。A3 外部レビュー・凍結未実施。
- A2 目的: 実経路・同一 instance・待機なし・記録有無を採用。body 優先の提案は現行 finally 経路と既存の目的に反するため採用しない。優先順位を新設しないという指摘は採用。
- A2 代替案: UTC のみ制御する狭い案も成立するが逆行・経過時間の測定問題を残すため、span と同じ寿命の elapsed source を推奨。意味変更の影響、互換性の再レビューは採用。clock seam が真に必要な最小範囲か引き続き外部レビューする。
- A2 architecture: source の所有・非同期伝播・scope 復元・Shutdown と public struct 互換性の設計未確定を blocker として採用。差分再確認（同 session、copy SHA256 79bdd075af4fbac4fce030639f92ab570e4149a263ba9b89e8e90ddc24f9da53）では曖昧さの一部解消を確認したが、UniTask 伝播の実証、struct 互換・費用の評価、Shutdown 後 Finish の期待明記を残件と指摘。以下は暫定具体化であり A2 完了・凍結可能とは扱わない。
- scope 暫定仕様: AsyncLocal 値は scope 開始時に保存し LIFO Dispose で復元。終了後の新 span は直前 source、開始済み span は捕捉済み source で終了する。子 ExecutionContext は通常親値を継承するため「全別 flow に無条件で漏れない」とは主張せず、独立 context と意図的に継承した子を分けて検証。UniTask の ExecutionContext 伝播は未確認、伝播しなければ A に戻す。source は thread-safe、scope 中に source を変更しない。Shutdown は既存通り購読・sink・threshold のみ reset し、active span と test scope は終了しない。scope 所有者が finally で dispose、domain reload は static 再初期化であり跨ぐ span の保証は設けない。Shutdown 後に既存 span を Finish する場合、捕捉した source で elapsed を計算し current を消すが、Shutdown が閾値・購読・sink を消した結果、再登録がなければ alert も sink record も発生しない（Level filter は従来どおり）。
- public struct: field 追加による size/layout と再コンパイル時の互換を計測・確認し、binary compatibility は保証済みとしない。互換性が受入可能と示せない、または source 保持の割当と性能影響が大きい場合は A に戻す。base/head の span allocation と size を比較する限定 test を計画し、production override 未使用時の async local 読取りもコストに含める。
- clock test ownership: Foundation に scoped nested / exception / independent context / inherited child / span copy / scope 終了後 start・finish / Shutdown を配置、Scene に実際の UniTask 経路と対象例外・record を配置する。UTC 逆行の検査を行うため内部 source は UTC 読取りも供給し、duration 用 tick と UTC を別 member として固定する。scope の変更中に先行 span を finish する test も必要。

## 6. Phase B / 動作確認
未実施。

## 7. Phase C
未実施。

## 8. Phase C'
独立レビュー / 証拠の監査: 未実施 / 未実施。

## 9. Phase D
未実施。
