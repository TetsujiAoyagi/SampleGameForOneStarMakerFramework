# Scene telemetry span の時間依存修正

## 0. メタデータ
- type: slice; status: 判定 C GO・証拠監査 PASS、owner のマージ判断待ち; revision: 1 凍結済み; risk: high（span の寿命・非同期と共有状態）
- branch: codex/scene-telemetry-clock
- implementation base commit: ab395dd6480bf239db6fd23f3ee712d542885cd4
- implementation head commit: 70f66268b5811552a0afa4b4f19799ac91e2675e
- A3 凍結記録: owner が 2026-12-05 の会話で「外部レビューblockerなし 凍結しよう」と明示承認。外部レビューの条件付き指摘を下記に統合した revision 1 を凍結; owner: repository owner; created: 2026-12-05; expires: 完了時; harvest to: telemetry 設計文書
- Phase A snapshot / Phase B result / evidence: Artifact Storage にローカル固定済み（未昇格）。発見 C と C' の各別 session が3件を fetch し package hash と収録内容を照合した。判定 raw と C' 用 blind evidence bundle もローカル固定・受取側 fetch 確認済み。取得案内は同一 PC の既存 git 管理外引継ぎ案内 `scene-telemetry-clock`。
- 引継ぎ票: 判定 C と blind 証拠監査は、同じ固定証拠と §2 の owner 限定受容を使い、それぞれ GO / PASS。次は owner のマージ判断。失敗・invalid を Passed / complete に変えず、無変更の全 EditMode を繰り返さない。C' は判定 C の結論を読んでいない。S-9-2 revision 4 NO-GO・元 failure の原因未確定・formal / 全 EditMode observation 欠測は維持する。

## 1. 目的と対象外
- 目的: SceneDirector の body failure と既存 span alert 購読者の例外が同時に起きる場合の例外優先順位と記録の有無を、実際の FinishSpan 経路と同一例外 instance により、実時計の進行に依存せず決定的に検証できるようにする。
- 利用者: なし
- 対象外: S-9-2 の実装・凍結条件の変更、元 failure の原因断定、汎用時計 API、threshold の意味変更、広範な telemetry 再設計。S-9-2 は revision 4 NO-GO を維持。
- 現況: 元全 EditMode XML は body failure のスタックを示すが elapsed と alert の観測は無く、根因未確定。取得操作は unconfirmed、残されたコピーの package hash と全8 entry hash を独立照合し XML を読んだが正式 fetch 成功とは扱わない。単独成功・別 run の値は根因証明ではない。
- UC ごとの入力: なし。

## 2. 判断と受入境界
- 問い: UTC の時計調整から span の duration を分離しつつ、既存 span lifecycle を決定的にテストできる最小の所有範囲は何か。
- 不変条件: `>` と負閾値無効は維持、公開 API / asmdef 依存は増やさない。alert が投げれば FinishSpan の sink 書込みは起きない。実 span に結びついた時間源を途中の変更や他 async flow が取り替えない。例外時も test の時間源・Level・Thresholds・購読・sink を復元。既存静的設定の並列変更は別の共有状態として隔離し、仮に Shutdown が購読を消すと復元で元購読を再現できないため同時実行しない。
- 成立条件: 同じ body exception と alert exception を準備し、ゼロ閾値より確実に大きい elapsed で alert が実際に発火、同一 alert instance が優先、対象 SceneLoad record は無い。elapsed 0 では alert 0 回、同一 body instance が伝播、Failed SceneLoad record が1件残る。先行 memory alert と混同しないよう memory 閾値を十分高く設定し、alert の種類・回数を検査。
- その他: UTC の start/end は記録時刻、elapsed は別の Stopwatch tick / Frequency から算出。UTC 逆行で elapsed が負にならないことをテスト可能な clock で確認するが、すべての Unity platform に Stopwatch の単調性を無条件に約束しない。0 差・精度・頻度、同一瞬間の alert 不発は正しい。
- 破りうる経路: StartSpan から await を跨ぐ FinishSpan、複数 root/child、span の copy、Level filter、先行 memory notification、Shutdown が threshold とイベントを reset、他 fixture の静的書換え。元 run の相互干渉は排除できない。
- 他の ZeroThresholdProvider: HideFailure / ShowFailure / HideInFinallyFailure は alert が起きない経路を試す。時計が進まないと誤って 0 回になり得るため対照でその経路に到達したときは超過する設定にする。対象 fixture の修正に含める。
- GO: 凍結後の全条件と必須証拠成立。NO-GO: 一つでも未達・欠測。元 failure は履歴を保持し、今回の成功から根因を推定しない。追加設計、未計画公開 API・依存・所有権が必要なら Phase A に戻す。
- 未決事項: なし。A3 後の例外承認: owner が 2026-12-05 の会話で初回 allocation 失敗 run の stdout 欠測を今回に限り受容した。対象は上書きにより回復できないその stdout のみ。失敗自体と欠測は維持し、残存 XML / step / observation / Unity log と、新規 run の独立照合済み証拠を使う。他の証拠欠測・失敗、graphics / VFX 検証を免除しない。
- A3 後の追加例外承認: owner が 2026-12-06 の会話で、全 EditMode の `SourceClosurePublishTests.RecordThatExceedsTheManifestLimit_IsDroppedToVersionZero_WithOneWarning` の失敗1件と、それに伴う observation `invalid` を未達のまま、この PR に限り受容した。別 Unity と並行した過去 run は同じ failure signature を示すが、実行条件が完全に同じとは断定できないことを説明した上での判断。失敗・exit 2・invalid は変更しない。他の失敗・欠測や graphics / VFX 検証は免除しない。

## 3. 設計比較と責務
- 既存 S-9-4b の Stopwatch は経過と UTC を分ける先行例だが injection 口はなく、直接使うだけではテストを決定化できない。SceneLifecycleManager の phase clock は所有範囲も異なる。
- UTC 局所供給案: 開始と終了の UTC を fake にする変更は小さいが、壁時計逆行や低精度を production の duration に残し、将来の telemetry の測定に不適切。
- 推奨: span ごとに捕捉した内部 elapsed source と開始 tick を保持し、既定実装は Stopwatch.GetTimestamp / Frequency。UTC は同じ source の別 member から独立して記録する。内部の thread-local override は StartSpan を同期的に呼ぶ間だけ有効とし、Start 時に source を span に捕捉する。scope を返す前に Dispose し、await を跨がせない。Finish は捕捉済み source のみを使い、UniTask の ExecutionContext 伝播に依存しない。未指定は immutable な実時計 singleton。thread-local はテスト専用の共有状態なので対象の短い同期区間に限定し、LIFO 復元と異スレッド分離を検証する。特定の実行文脈への明示注入では Foundation の internal を Runtime に見せる境界の拡大や SceneDirector 配線変更が必要なため、この最小の thread-local 状態を採用する。同じスレッドで scope 中に別 span を開始すれば同じ source を捕捉するため、scope 内では対象呼出し以外を行わず、この制約をテストする。source は同期安全、公開 API にはしない。
- Stopwatch に切替のみ: 実時計の時間進行待ちが残り不採用。全 process 共通の static mutable override: 他 fixture / 並行 span に漏れるため不採用。AsyncLocal override: UniTask の continuation は ExecutionContext を捕捉せず、await 後の scope 復元が成立しないため不採用。SceneDirector への明示注入: Foundation の internal を Runtime に公開する friend 境界または公開 API と SceneDirector の配線変更が必要で、汎用 span の測定と test fixture に過度な結合を生むため不採用。span ID をキーにした registry: 未完了 span の保持・同期・cleanup を増やすため不採用。
- 先行例: [Microsoft Stopwatch](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.stopwatch.gettimestamp) は高分解能 counter を使う場合と UTC fallback を区別する。[Unity Time](https://docs.unity3d.com/ScriptReference/Time-realtimeSinceStartupAsDouble.html) は frame と同時値・対象環境に依存するため汎用 async span の採用候補にしない。Unity の API compatibility と実装対象 platform の動作は B/C で確認する。`GetElapsedTime` の新しい API に依存せず Frequency で換算。
- `Foundation/Telemetry/AppTelemetry.cs` 603行: span lifecycle / sink / notifier を既に併置。clock の production 実装・scope の状態は別 internal file とし、span は時刻 source を保持。Foundation に配置、追加 asmdef 不要。TelemetrySpan は public struct のまま内部 fields 追加で値サイズ・binary compatibility に影響、予想増分 20〜40行。source 自体 60〜100行。public signature は維持するが struct の layout / binary compatibility は保証しない。Unity の source package として全利用アセンブリを再コンパイルする。事前コンパイル済み consumer の無再コンパイル互換は対象外。struct のコピーに source 参照が含まれることと増分を実測し、計測値を残す。既定経路は span ごとに新規 allocation を生じさせない。起動/Scene/Camera で span が使われ、使用中コピーとコストを確認。
- `Tests/Scene/SceneDirectorTelemetryTests.cs` 597行: 対象 assertion と同 fixture の不発対照を決定的にする。既に500行超、追加テストは既存の Scene テスト分割構造に従う。Foundation span tests に clock と scope の寿命テストを追加。予想増分 合計100〜180行。

## 4. 実装計画
1. 上記内部 clock の seam と span が時間源を捕捉する経路を実装。既定は UTC と Stopwatch を別々に取る。source と開始 tick は同一 source から得る。
2. Scene の正例・0 対照、既存不発試験の確実な超過条件、例外と sink を検証。clock scope の同期的復元と異スレッド分離、並行 span、parent/child・開始後の scope 終了、UTC 逆行を検証。
3. 予想外の実装制約・公開面・scope 伝播失敗・性能上の大きな変更は A に返す。Sleep、delay、retry、reflection、閾値演算変更や body からの alert 直接発行は禁止。

## 5. テストとレビュー
- T0: docs-audit、contract-audit と関連 DebugStudio offline テスト。T1 起点 filter は `SceneDirectorTelemetryTests`, `AppTelemetrySpanTests`, `TelemetryLogCorrelationTests`, `CameraSystemTelemetryTests`, `TelemetryEnvelopeRoundtripTests`, `ProtocolGoldenCrossContractTests`, `ProtocolBackwardCompatibilityTests`、および B で追加する clock test の fixture 名。それぞれ `pwsh tools/run-tests.ps1 -ObserveUnity -Filter <fixture fully-qualified name>` を使う。変更型・member 参照の既存 test を検索し必要な fixture を追加する。各 run の XML / step / observation と stdout を保存し、実施 head と実行数・未実行を報告する。B は限定実行のみ。
- T2: 独立 PR の最終全 EditMode を標準とする。S-9-2 統合後の最終固定 head の全 EditMode の扱いは、旧 failure と revision 4 の「1回だけ」の条件を維持して #239 の担当が判断し、必要なら workflow に従い owner に返す。旧 failure と欠測は履歴に残す。develop 取込み自体では A/B/C を取り直さない。正式 observation の欠落は別途 #239 で処理。
- VFX 25 件の Null Inconclusive は owner 受容済み、Passed に数えない。必要な graphics 検証は別途実施。
- C は実装 session と別 session。高 risk のため C' 独立レビューと証拠監査を省略しない。固定 diff と blind 入力を分離し、stage・別 fetch・全 entry 検証と取得案内を残す。T2 は観測を保存し未実施・失敗を成功扱いにしない。Unity 実行経路は既存 run-tests.ps1、未知の API compatibility は未確認で初回 B/C に確認。
- 高コスト証拠: 全 EditMode は読むレビュー完了後の C で原則1回。照合 script: なし、XML / step / observation を独立閲覧。Unity Test は変更時の T1 を除き無変更の反復をしない。
- A1 主担当: Codex / OpenAI 本 session。A2 は別 session の GPT-5.6 Luna / OpenAI 3件、同系列の共通盲点あり。architecture の阻害は差分再確認済み。目的レビュー入力 SHA256 a35c72abc68e7344fc8506b52f3160550fba6a83244368dd65f068a3b8e588c2。architecture は固定 base と A1 copy SHA256 3118f9842a1f1b34132a2568c1140558b80d595c71f6098b7b0f347ee3868f3c を照合。代替案担当は初稿を読まず base を調査。A3 外部レビューは PR #244 comment 7435400740（対象 e81b5e8a）で設計支持、下記条件の統合を推奨。指摘を全て採用し本書へ統合、目的・利用者と責務配置は変えない。A2 構造レビューは source 所有と実行経路を確認済みで、今回の変更は既存契約の対照・失敗時後始末・検証を明確化したものなので再レビュー不要と判断。owner が統合を前提に revision 1 凍結を承認。A2 所見の要約と採否は本文に記録し、固定 review 入力 copy は同一 PC の handoff-guides/scene-telemetry-clock に保管する。
- A2 目的: 実経路・同一 instance・待機なし・記録有無を採用。body 優先の提案は現行 finally 経路と既存の目的に反するため採用しない。優先順位を新設しないという指摘は採用。
- A2 代替案: UTC のみ制御する狭い案も成立するが逆行・経過時間の測定問題を残すため、span と同じ寿命の elapsed source を推奨。意味変更の影響、互換性の再レビューは採用。clock seam が真に必要な最小範囲か引き続き外部レビューする。
- A2 architecture: 前案の async scope の所有・UniTask 伝播・struct 互換・Shutdown の指摘を採用。固定 package `com.cysharp.unitask` 2.5.11 の `UniTaskCompletionSourceCore.OnCompleted` は ExecutionContext / SynchronizationContext を捕捉せず、method builder の Start は stateMachine.MoveNext を同期実行する。SceneDirector の AddScene は in-flight でない場合、最初の await の対象として AddSceneCore を呼び、その冒頭で StartSpan する。したがって scope は AddScene 呼出しが返る前の同期区間に閉じ、Finish に context 伝播を要求しない。これは source 上の根拠であり Unity 実行結果ではない。architecture 担当が改訂 copy SHA256 ef802261c6680147ddbfc008b45cd3a2bb08984f302352a614afc04643f8c95d の差分を再確認し、前巡阻害は計画上解消、新たな阻害なしと判定した。
- 具体的な test 手順: Setup 後、thread-local scope を開き、ゲート付き LoadedAction を持つ新規 identity の AddScene を開始。戻った直後、await せず finally で scope を同じ thread から閉じる。ゲート入口と fake source の開始読取を assertion し、偽 elapsed を超過値または0に設定してゲートを解放。後に UniTask を await し同一 exception、alert 回数と種類、SceneLoad record を検査する。別 test は復元された既定 source を観測する。fake は thread-safe とし、並行 span に source が保持されることを Foundation test で検証する。Shutdown や Level / 購読 / sink の共有変更を伴う test は並列に流さない。
- scope は同一 thread の LIFO Dispose、例外経路でも既存値を復元し、domain reload を跨ぐ scope は保証しない。Shutdown 後に既存 span を Finish すると捕捉した source で elapsed を計算し current を消す。Shutdown が閾値・購読・sink を消すので再登録がなければ alert と sink record は出ない（Level filter は従来どおり）。
- struct 対策: source package の全利用側再コンパイルを前提とし signature は維持、事前 compile binary の layout 互換は対象外と明示する。Unity の build が対象アセンブリを再コンパイルし既存の利用 test が成立すること、span 当たり新規 allocation が既定経路で増えないことを検証する。size とタイミングの測定値は比較記録し、影響が受容条件を破るか構造変更が必要なら A に戻す。Unity / backend / architecture ごとの size や Stopwatch の単調性は推測せず記録する。
- Foundation test: nested scope / 例外 / 異 thread / 同一 thread 他 span / span copy / scope 終了後 start・finish / Shutdown / UTC 逆行。Scene test: 実 UniTask ゲートと同一例外・record。既存の時間源と違い fake の UTC と経過 tick は独立に制御する。

### A3 外部レビュー統合（凍結条件）
- ゲート付き Scene test は scope 終了直後に対象 span の clock 捕捉だけを観測する。LoadedAction の gate 到達は scope 外で待ち、到達せず AddScene が失敗・完了した場合も検出する。assertion failure を含む全経路で gate を解放し、開始済み task の終端を観測してから購読・sink・閾値・Level を復元する。待機には signal / completion を使い Sleep / Delay は使わない。
- 正値・0 の両ケースで body が同一の準備済み exception を実際に throw したことを記録し、identity で対象 SceneLoad を絞る。正値は時間 alert 1回と同一 alert exception、対象 record 0 件。0 は alert 0 回・同一 body exception・対象 Failed record 1 件、IsSuccess=false、ElapsedMs=0。Foundation は非ゼロ開始 tick、差分、Frequency 換算、UTC 逆行時の start/end UTC と正の elapsed の期待値を個別に assert する。
- HideFailure / ShowFailure / HideInFinallyFailure は同期で終了し得るため、Start と Finish で常に確実に正の差になる fake を使い、Finish へ達した場合は alert が発火することを対照で証明する。到達しない契約を時計 0 の偽陰性で通さない。
- `default(TelemetrySpan)` を nullable の HasValue=true で Finish した既存動作を保つ。新しい source 参照が null の default では旧 UTC 差分経路を使い、新しい NullReferenceException を起こさない。null / Off、filtered level の elapsed と current cleanup、親子・copy の source 所有も test する。既存 trace AsyncLocal の設計は変えない。
- TelemetryRecord の契約に UTC start/end と elapsed の独立性を明記し、UTC 逆行で end < start を許容する。既存 wire schema は変更しない。T1 で envelope / contract roundtrip と関連 DebugStudio の offline test を行い、UTC 差分から duration を再計算する consumer を検索・調査し、影響と必要な修正をレビューに記録する。計画外の consumer 設計変更が必要なら A に戻す。
- 既定経路の allocation を同じ backend・条件の base/head で比較し、既存 AsyncLocal / record / sink 由来と clock 追加分を区別。scope / fake を計測対象から除く。span あたり clock 起因の新規 allocation は 0、サイズと所要時間は比較値を記録する。全 platform の性能保証や大規模 benchmark は求めない。
- 全 EditMode はこの PR の固定 head で読むレビュー後に C が原則1回。S-9-2 は revision 4 NO-GO のまま旧 failure・formal / 全 EditMode の observation 欠測を保持し、修正統合後の head の検証を別途その workflow で扱う。

## 6. Phase B / 動作確認
実装完了。span ごとに内部 clock と開始 tick を捕捉し、UTC と elapsed を独立させた。default span は旧 UTC 差分 fallback、public signature と asmdef は変更しない。実 SceneDirector → FinishSpan の正値・ゼロ対照で準備済み例外 instance、対象 identity、alert の種類と回数、Failed record を検証し、gate 解放・開始済み task の終端後に共有状態を復元する。clock、parent/child、copy、nested scope、異 thread、filter、Shutdown と UTC 逆行を確認。使用側の timestamp 差から duration を再計算する consumer は検索範囲では見つからず、instant record producer に elapsed から start UTC を作る経路はある。実装 session: Codex、モデル名は実行環境から確認できず。C / C'' とは別 session とする。

T1: 11 fixture、88 Passed・failed 0・inconclusive 0、各成功 run の観測 complete。Scene 21 件は `80bb0942143916046f4a76fa29fdcf73f4502e03`、他の fixture は `d42b257b562e8fc9db37432cc1360ac102603be1`、最終 AppTelemetrySpanTests 3 件は `df2559a6f8586a26b3ff5403b14aa3b94fb96c12`、clock 6 件は implementation head。後続の差分は計測用 test と clock fixture の Shutdown assertion、HANDOFF のみで、他 fixture の入力に届かないため再利用した。初回 clock は NUnit 属性の compile error で失敗・XML 欠測、修正後成功。allocation の初回 run は正の対照が 0 で失敗し、後続の profiler 測定へ変更。失敗 run の stdout は再実行時に同名上書きされ欠測、XML・step・observation・unity.log は保存。中間計測の profiler 値を byte と読んだ表記は誤りで採用しない。原結果と差分は固定 evidence に収録。

Unity 6000.6.9f1 Editor Mono / -nographics の base/head 比較（同一測定 code・各 1 万 span、scope/fake 除外）: struct 56 → 72 bytes、GC.Alloc current-thread event 数は filtered / full とも 70,000 → 70,000。新たな clock object の span ごとの allocation event は観測されず、既存 allocation は struct 拡大の影響を受け得る。filtered / full の Stopwatch ticks は base 317197 / 641571、head 409963 / 713139、frequency 10000000。並行 workload が異なるため所要時間差の因果・全 platform の保証は主張しない。UTC・elapsed 独立の record 契約を明記、wire schema は変更なし。

T0: contract-audit errors 0、docs-audit errors 0 / warnings 3。DebugStudio CLI 54、Export 31、App 47 Passed。初回並列 .NET build で共有出力の file lock が発生し、直列再実行は成功。Phase A snapshot・B result・生証拠はローカル固定し取得案内を用意。B 終了時点では受取側の別 fetch・全 entry 照合、全 EditMode、判定 C / C' は未実施（その後は §7〜§8）。既知の Null VFX 25 件は B では実行しておらず Passed に含めない。S-9-2 revision 4 NO-GO、元 failure 根因未確定、formal / 全 EditMode observation 欠測を維持する。
## 7. Phase C
発見 C: 別 session、Codex CLI / GPT-5.6 Luna。固定 base / implementation head を照合し、構造・契約と失敗経路をレビュー。実装上の blocker は確認されなかった。3 package を別 fetch し、外部 package hash と payload を確認。T0 / T1 の結果、旧 head からの再利用差分、allocation の event count と初回失敗を確認。初回 allocation 失敗 run の stdout は上書きされ回復できず、owner が今回に限り欠測を受容した（§2）。XML / step / observation / Unity log は残り、失敗の主要情報を示すが stdout の代替としない。`contract-audit` errors 0。テスト末尾空白2箇所は後続入力。判定 C・全 EditMode は未実施。
発見 C・判定 C・独立レビュー・証拠監査の所見は Artifact Storage にローカル固定済み（未昇格）。同一 PC の既存 git 管理外引継ぎ案内から別 session が最終所見を fetch し、全 entry と本文を確認した。所見入りのため blind 入力には使わない。発見 C session は `01a24638-3c78-7081-befc-066a348f15a4`、独立レビューは `01a2463a-1c3a-7531-aeb2-d056fd50d813`、限定 run 実行は `01a2466a-10d8-7730-ba4a-35a64faec225`。いずれも Codex CLI / GPT-5.6 Luna。全担当と取得状態の記録は同引継ぎ案内に保持する。
owner の再実行指示を受け、別 session の Codex CLI / GPT-5.6 Luna が `AppTelemetrySpanTests` を1回限定実行。checkout `4ca837266566899a9a5545a6ae9823e673ec6c68` は implementation head から HANDOFF のみ変更。3 Passed、failed / inconclusive 0、observation complete、Unity exit 0・自然終了。新規 run の XML / step / observation / stdout / Unity log と終了記録は Artifact Storage にローカル固定し、独立 session が別 fetch・照合済み。新規 stdout は旧失敗 run の stdout の復元ではなく、旧欠測は残る。
判定 C: 別 session `01a2467e-5cee-78e1-875d-e78a06151fac`、Codex CLI / GPT-5.6 Luna。checkout `73752ca5122c4b2fc1d73c9fde42425b98352c36` は implementation head から HANDOFF のみ変更。空 filter の全 EditMode を1回実施し自然終了。3266件中 3196 Passed、1 Failed、44 Skipped（全て Explicit）、25 Inconclusive。凍結済み必須 fixture に skipped はない。既知の Null VFX 25件は Passed に数えない。残る失敗は ContentStagingMove の移動再試行成功ログを SourceClosurePublishTests が想定せず受けたもの。Unity exit 2、runner exit 1、observation sealed / invalid。初回判定は NO-GO、§2 の限定受容を踏まえた最終判断は GO。失敗と invalid は未達のまま。過去にも同じ signature があるが条件は完全一致せず、最初の一時失敗の外部原因は未確定。graphics-enabled VFX は未実施・未証明で、本スライスでは必須化される条件を確認していない。原証拠はローカル固定し別 session で fetch・照合済み。固定 head はローカル tag `evidence/scene-telemetry-clock/1` に保持。保存・取得案内は既存の git 管理外引継ぎ案内にある。

## 8. Phase C'
独立レビュー: 別 session、Codex CLI / GPT-5.6 Luna。PR と発見 C 所見を読まず、凍結 Phase A snapshot、B result、T0 / T1 を別 fetch して完全 diff を確認。最初は固定 diff の HANDOFF patch を除外したが、実装 commit の固定 patch だけを同じ担当が追加確認した。そこで出た head 表記の指摘は、指摘担当が後続の HANDOFF 専用記録 commit と祖先関係を照合し撤回。凍結条件に対する実装 blocker は確認されなかった。初回 allocation 失敗 run の stdout 欠測は §5 の保存条件に対する指摘で、owner が今回に限り受容した（§2）。発見 C と同系列・同モデルの別 session であり共通盲点がありうる。最初の blind 起動は HANDOFF patch 本文を読んだため正式な C' に数えず、新規 session でやり直した。
独立担当は新規限定 run の package を別 fetch し、9 file と原結果を確認。checkout head 差異と `logHash` の指摘は、HANDOFF のみの差分および4ファイルの aggregate hash の再計算により本人が撤回した。新規 run 自体の未解決指摘はない。
証拠監査: 新規 session `01a24772-d6e3-7551-96b6-3817f1606e66`、Codex CLI / GPT-5.6 Luna。PR・可変 HANDOFF・判定 C 所見を読まず、同じ原証拠を含む blind bundle 158 entry を別 fetch し固定 diff と原記録を確認。初回監査は全 EditMode の失敗1件と observation invalid により NO-GO。graphics-enabled 検証未実施は本スライスの必須条件だとした指摘を、凍結条件・固定 diff の再確認後に撤回。§2 の owner 決定を別 fetch して再確認した最終監査は PASS。これは証拠と例外の監査結果であり、失敗・invalid・Inconclusive を成功に変換しない。発見 C / 判定 C と同系列・同モデルの別 session であり共通盲点がありうる。

## 9. Phase D
未実施。
