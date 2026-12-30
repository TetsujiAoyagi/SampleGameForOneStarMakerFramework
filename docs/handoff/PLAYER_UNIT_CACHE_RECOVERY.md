# S4-5c — Windows Player の起動成功の保持と cache 回収

## 0. メタデータ

- type: `slice`
- status: `A`（A3 統合案 revision 1、外部計画レビュー・owner の凍結待ち）
- task: `s4-5c`
- branch: `codex/s4-5c-player-cache`
- implementation base commit: `c5bed5600d58bd177303e154fa95c8738988e0f1`
- implementation head commit: `未固定`
- A3 凍結記録: `未凍結`
- risk: `high`（永続する保持の所有者、別 process と並行する回収、アプリ起動の寿命）
- owner: root
- created: 2026-12-30
- expires: 2027-02-28 または Phase D の harvest
- harvest to: [起動契約 §4.7](../../unity/Assets/Docs/Architecture/04-app-startup.md#47-設定の読み込みappconfig)、[cache 契約](../../unity/Assets/Docs/Architecture/13-resource-system.md)、[Windows Player 実測](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)、親 program §8
- Phase A snapshot: 未生成。A2 は固定 base と HANDOFF copy（目的レビューは目的・利用者の原文）。凍結時は tracked HANDOFF を固定し、Git 外の補助入力の有無を記録する。
- Phase B result snapshot / 判定 evidence bundle / C' blind bundle: 未生成。C/C' 用の受け渡しは §5。
- 引継ぎ票: 外部計画レビューと owner の凍結判断。対象は A3 統合案 revision 1。高コスト証拠の実行上限も §5 で確認する。B 開始の入力は owner の凍結を記録した HANDOFF の固定 SHA。

## 1. 目的と対象外

- 目的: 単位に分けた revision を明示起動する Windows Player で、前回起動できた内容を保持しながら別の revision を試せるようにする。取得中に終了した後も同じ置き場から起動し直せ、共有中のデータを守りながら残骸を回収し、容量が不足した理由が分かること。
- 利用者: Windows 上で遊べる Player を使って content の revision を検証する開発者。
- 現況と根拠: [親 program §8](PLAY_CONTENT_RESOLUTION_PROGRAM.md#8-スライス列) と [S4-5 の残りの進め方](PLAY_CONTENT_RESOLUTION_PROGRAM.md#s4-5-の残りの進め方) の c、および [cache 戦略 §9.2](CONTENT_CACHE_STRATEGY.md#92-editor-と-player)。S4-5b は PR #343、S5-c2 は PR #368 で完了。S5-d2 の移設も PR #383 で完了。c は U10 の拡張承認を開始・凍結の前提に持たない。現行の Player は単位の組を検証・登録して初回 Scene の後に先読みする。Player 用の起動成功の根・明示の起動時回収の接続は無い。登録済み単位は既存の session の lease が守り、store には `MarkLaunched` と `Trim` がある。
- 対象外: Player overlay（d/e）、別 PC や実回線（f/g/m）、他 OS と設定搬送（h・h-A・h-I）、端末の install・更新・撤去（s-A・s-I）、hash 性能（k）、Editor の選択根/操作変更、配信と自動フォールバック。

| UC | 開発者の入力・操作 | 機械が決めること |
|---|---|---|
| 遊べる Player の明示起動 | 起動時に現行の revision・索引 digest・取得元と、ローカル NTFS の cache root・正の予算を渡す。対象の選択と開発用 disk の利用上限の指定に使う | 起動側が同じ Windows Player 配置から持ち主を導出して store へ明示。起動成功に対応する根と使用単位、共有予算の実効値、回収候補を既存の規則で決める |
| 終了・再起動・容量不足後の再試行 | 同じ置き場と Player の配置で、検証したい revision を指定して起動し直す | 残骸の判定、再取得、根の更新、回収は自動。取得する revision はその起動の明示指定で決まる |

Windows の持ち主は `Application.dataPath` の `Path.GetFullPath` を基に、区切りを `/` に揃えて末尾の区切りを除いた配置名へ `player-windows:` を付けた値。配置名の実際の大文字小文字を保持する。同じ綴りの配置での再起動を結び、異なる `_Data` 配置を区別する。別綴り・別名経由・移設をまたぐ同一性や install ID の発行は s 系の仕事。設定入力は現行 key を使う。新しい起動ログには持ち主の full path を含めない。

## 2. 意思決定と受け入れ境界

**問い。** 同じ Windows Player 配置と明示の cache root で、最後に起動できた revision を保護しながら、別の起動試行、容量不足からの再試行、取得途中の終了からの再起動が成立するか。

### 最低条件

| ID | 不変条件と、それを崩しうる既存経路 |
|---|---|
| I1 | 失敗した起動が同じ持ち主・contentSet の成功根を書き換えず、根が起動の選択を変更しない。調査境界は `ContentUnitStartup.Decide/Install`、initializer の Playable 分岐、`StartupSceneRequests.Add` と `MarkLaunched`。Add の正常 return には自己取消・撤去も含まれ、名前で引いた Stable は同じ個体の証明にならない。 |
| I2 | 回収は起動の組、有効な保持根が保護する正常な単位、使用中の lease、生きた取得予約と staging を守る。生存や同一性が不明な対象も保持する。確定した破損は、lease と同一性の再確認を経て既存の隔離契約を適用する。調査境界は `RegisterVerifiedUnits` の再検証と layer lease、`Trim` の分割 transaction、`CheckDemandFits` と sweep の所有判定。登録前の trim と、判定結果を保存して後から直接削除する順序を避ける。 |
| I3 | 未検証の単位が installed に公開・登録されない。調査境界は `ContentUnitSupply` → `ContentUnitAcquisition` → lease 付き公開と再検証。body の受信と installed の公開を同義にしない。 |
| I4 | 通常の同梱起動、smoke、Editor Play は Player 用の根と起動時回収を起動しない。調査境界は baked の種類・明示の単位決定と初回 Scene の分岐。Player 判定だけ、または cache の path だけの条件では他経路へ漏れる。 |

- S1: 同じ Player 配置・contentSet で初回 Scene の個体が Stable に達して使える起動だけが、検証済み索引とその時点で同じ session に登録済みの単位を成功根へ記録する。
- S2: 起動時の回収と要求側の予算判定が store の実効予算・保護規則を使い、容量を満たせない時は保持要因と使用量・上限が分かる。解放して同じ要求を再試行できる。
- S3: 閉窓・強制終了それぞれで、残骸のある場合は次の回収で片付き、同じ cache で再取得し、さらに 1 回再起動して有効な単位を失わない。
- 未観測: Player の新しい起動時回収の到達と、強制終了時の staging の実際の残り方。§5 の T3 で確認する。

### 受け入れ条件

| AC | 判定例と失敗対照 | 条件・証拠 |
|---|---|---|
| AC1 | 同じ exe と置き場で A を起動し、成功根を確認。明示した B の bootstrap を試行用 cache で不足させて起動を失敗させる。A の根の revision/digest/単位と活動時刻を保ち、B の失敗が記録される。A や同梱への切替えは 0 件。取得元を止めた状態で A を明示して初回 Scene へ再到達できることを確認する。B の組を正規の取得で揃えて再起動し、B の初回 Scene の個体で Stable/Ready に達した時だけ B に置換。別の持ち主・別 contentSet の有効な根を保つ。同名の別世代が利用可能でも、返された初回個体が閉じていれば根の更新は 0 件。起動 token が取消済みの対照も 0 件。 | I1・S1。T1 と T3 LaunchRoots。 |
| AC2 | 起動済みの bootstrap と初回 Scene までに登録した追加単位を session が保持した状態で回収。他の持ち主の根、別 process の read lease、body 停止中の予約/staging、判定不能な残骸を候補と区別する。圧力の対照で候補のみ回収される。保護された量で予算に届かない場合は startup trim の状態・cache の論理上の指定先・処理段、使用量、実効上限、保護の種別と理由を得る。既存の要求で不足する時は既存の failure report を照合し、その単位の登録を 0 件とする。使用量や上限を測れない時は測定不能として扱う。試験側が保持していた lease と予約を終了して再試行し、同じ revision の要求が成立する。共有の記録済み予算がある場合はそれを使い、Player の入力値で書き換えない。 | I2・S2。T1 と T3 Pressure。 |
| AC3 | 有効な取得が body 1 byte を送り、予約と staging の実在を確認してから、取得中の Player に閉窓を送る系と自分の process だけを強制終了する系をそれぞれ実行。閉窓系は `WM_CLOSE` の送信成功と自然終了を、強制終了系は body 停止を確認して行う意図した kill と終了を必須にする。timeout 後の後片付けの kill はどちらの証拠にも使えない。終了を確認し、停止対象の installed/登録は 0。強制終了系では終了直後に残った予約/staging の少なくとも 1 組を識別し、次の起動の回収前後で消失を確認。閉窓系は終了時に消えていてもよい。両系で一度目の再起動後は同じ単位の取得と登録に成功し、二度目は同じ cache に検証済み単位を残し、GET 本体を繰り返さない。 | I2・I3・S3。T3 RecoverClose と RecoverKill、T1 の既存 sweep 対照。 |
| AC4 | Player の保持処理は単位の Playable に限る。既存起動の経路選択、明示 key の拒否、同梱・smoke の到達判定、Editor Play の根と overlay の扱いを契約どおりに保つ。単位 session が無い場合に Player の持ち主名や記録が作られると失敗。 | I4。既存 T1 と同一 Playable の通常起動・smoke の既存入口を使う T3 対照。 |

成功時点は、初回 Scene の `StartupSceneRequests.Add` で受けた同一個体の `IsAvailable` と `IsServicePublished` が真で、同じ session が `IsAccepting`、起動の token が未取消の時点とする。名前だけの `IsSceneStable`、native 登録成功、先読み成功、Title の入場成功は代用しない。根の正本は store の transaction での成功書き込みで、同じ持ち主の並行した更新は transaction の確定順に決まる。失敗した試行には永続 Selection 根を作らない。根は store 既定の活動期限内で記録が読める時の保証。記録の書き込み失敗は状態付きで知らせ、既存の起動結果を変更せず、今回の根が保存されたとは記録しない。終了時に成功根を解除しない。

回収は最初の Scene が上の条件を満たした後、取得中に使う session の lease が有効な間に実施する。要求で初回 Scene に追加単位が要れば既存の要求・予算処理で揃える。回収で予算に到達しない時に、既に成立した初回 Scene は維持する。追加取得が必要な時は既存の予算不足と再試行に従う。通常の回収結果と書き込み結果を個別に記録し、`Busy`・`Unavailable`・`LimitNotReached`・取消を完了扱いにしない。

- 分割判断: 永続の成功根と回収は起動の同じ所有者・lease 境界を通す一スライス。Scene/Content の互換性、設定の搬送、配信・端末の独立した未知は上記の所有スライスに置く。
- 判定: 全 AC の指定証拠が現行 head から揃い、反証が無ければ GO。最低条件違反または証拠未成立は NO-GO／未完了。C' は独立して監査する。
- 停止規則: 選択や根の意味、許可する回収対象、公開 API・依存・所有者・寿命を変更する必要が生じた場合は Phase A へ戻す。別の問いの証拠を追加取得しない。
- A3 後の例外承認・決定記録: なし。
- 未決事項: なし。統合案と T3 の実行上限は凍結時に owner の承認を受ける。

## 3. 責務マップ

| ファイル（base 行数 → 増分見込み） | 責務・所有者・配置とテスト境界 |
|---|---|
| `Runtime/Bootstrap/AbstractApplicationInitializer.cs`（1695 → +12〜25） | App の起動順。Playable 分岐だけで、初回の結果と検証済み単位を cache 配線へ渡す。Unity の path と main thread の判断はここで得る。既に 500 行を超えるため本体は呼び出し順に限定し、保持 policy と store I/O を移す名目の既存クラス再編は別の BOOTSTRAP 作業に属する。 |
| `Runtime/Bootstrap/PlayerUnitCacheStartup.cs`（0 → +65〜110） | Runtime 内部の起動用 adapter。持ち主の導出、起動成功時点の入力から根を渡すことと、既存 store の結果を起動報告へ写すこと。同じ App 起動に閉じ、永続記録の所有は store、lease は session。Unity/Editor 型や asset の API に依存しない。実際の起動判定を合成 Scene 個体と session の入力で通し、記録と回収は実 store fixture で検証。 |
| `Runtime/Bootstrap/ContentUnitStartup.cs`（472 → 0）、`Runtime/BuildContent/ContentDirectorySession.cs`（805 → 0）、`Distribution/ContentCacheStore.Reclaim.cs`（261 → 0） | 既存の索引照合・登録の lease、取得・取消・公開、保持記録、予算と回収。正常系で得た `VerifiedUnits` から根を導出し、回収には `Trim` を使用。新しい policy や transaction を分散させず、API と永続形式を再利用。 |
| `Tests/Editor/Build/Units/PlayerUnitCacheStartupTests.cs`（0 → +130〜200） | Framework 層の App 起動 adapter と store の結果を専用 cache・試験 clock で照合。既存の単位 fixture を再利用し、fake は Scene 結果と必要な故障注入の境界に限る。 |
| `SampleGame/Tests/Editor/Build/PlayerUnitEndToEndTests.Cache.cs`（0 → +180〜280）、`tools/s45c-player-cache.ps1`（0 → +110〜180） | 既存 `PlayerUnitEndToEndTests`、`PlayerProcessRun`、Scenario、loopback HTTP を使って Player 実経路を駆動し生の観測を残す。Title 操作の Win32 入力と PID 照合は test assembly 内に置く。事前取得・事前検査は S4-5c 専用 fixture で試行ごとの想定 installed 集合を扱い、既存の空 cache 制約を他の case から外す修正は要らない。Player は配布用の通常コードで起動する。ケースが肥大化する時は fixture の準備と Player の観測を独立した変更理由に従って分ける。 |

パス接頭辞は Framework が `unity/Assets/OneStarMaker/Scripts`（テストは同階層の `Tests`）、SampleGame のテストは `unity/Assets/SampleGame/Tests`。asmdef edge、公開 API、serialized data の追加なし。同時進行の open PR の差分と照合した。#276 は親 program にも変更があるため、この計画の tracked 差分は独立した HANDOFF に置く。

## 4. 実装計画

1. 現行の単位起動が検証済み bootstrap を登録して取得元を接続する順を使用する。起動用の adapter は最初の Scene の個体の生存と session の受入可否を同じ main-thread 継続上で確認する。起動の cancel/close と非単位の分岐はここで抜ける。
2. Stable/Ready の log を既存の形式で出し、同じ main-thread 継続で `ISceneInstance`・起動 token・session の条件を照合する。最新の `VerifiedUnits` の contentSet・revision・index digest・登録済みの単位名を取り、`MarkLaunched` を同期で 1 回呼ぶ。現行 API に取消境界を足さず、終了開始と成功記録の離れた継続を作らない。根の一度の transaction 待ち（現行の既定上限 10 秒）と記録 I/O は main thread に載る。回収の走査や再試行はこの継続に置かない。先読みは待機する。
3. 今回の cache 設定の予算を `Trim` の fallback として渡し、store の記録済み予算、残骸の生存判定と削除結果を尊重する。根・選択・予算の規則は現在の store と起動入力に従い、削除は store が行う。回収の file I/O は main thread の外で行い、起動 token を渡す。main thread に戻ってまだ同じ session が受付中かつ起動 token が未取消なら既存の先読みへ進む。回収の cancel 後の未処理分は次回の通常回収に委ねる。終了・取消は既存の session と取得の停止経路に預ける。
4. 同じ起動の根の書き込み状態と `Trim` の戻り値（回収状態・使用量・実効上限・record の書き込み状態・保護種別、各対象の管理領域・相対キー・結果・件数）を、回収完了行と関連付ける。識別子と既存の型付きの値を使い、`Holders.Reason` の全文や例外に含まれうる owner 名・絶対 path は新しいログへ転記しない。共有 `last-sweep.json` は別操作で置換されるため補助観測に使う。契約の変更と実測は harvest 先の既存文書へ反映する。

実装制約: Game → Framework、Editor 依存と新しい公開面を増やさない。asset は既存の `IAssetManagement` と `AssetOwner` の寿命に従う。SceneState を増減・並べ替えず、SceneLifecycleManager の状態を直接変更しない。Unity C# は先頭 `#nullable enable`、`record` 禁止、UnityEngine.Object は `== null` / `!= null`、ログの公開抽象は `ILogger<T>`。Unity の tests は `Task.Delay` / `Thread.Sleep` を使わず、通知・同期境界・注入時間で進める。新しい Update は要らない。追跡可能な I/O を、既存 store の transaction と検証を経ずに実装しない。

## 5. テストとレビュー計画

### 限定テスト

起点 filter は次の完全 class 名の集合（各名を正規表現で escape し、class の後ろを `\.` で区切る）。影響 member 参照を追加確認する。Phase B の確認はこの起点までとし、test の起動可否は凍結時に確定。Phase C の限定 run は `tools/Harness/watch-unity-run.ps1 -Filter <集合> -WithGraphics -OutputRoot <空の出力先>`。最新 invocation の step・Unity の自然終了・XML の leaf 名と件数を照合する。

| AC | 判定必須の test（test 名は新規分の予定） |
|---|---|
| AC1 | `OneStarMaker.Tests.Editor.Build.Units.PlayerUnitCacheStartupTests.StablePlayer_RecordsRegisteredUnitsForTheSameOwner`、`FailedClosingOrCanceledScene_KeepsPriorLaunch`、`UnreadableRoot_ReportsFailureWithoutReplacingTheRecord`（後 2 行は同じ class）。 |
| AC2 | 同 class `StartupTrim_KeepsEffectiveBudgetAndReportsProtectedCapacity` と `StartupTrim_KeepsUndeterminedStagingAndReportsIt`。後者は生存判定不能な staging を専用 cache に置き、本番 adapter から実 `Trim` を通し、同一予約と実体が残り、判定不能として報告されることを照合する。既存の `OneStarMaker.Tests.BuildContent.Distribution.ContentCacheBudgetTests.RecordedBudget_OverridesTheCallValue` と `OneStarMaker.Tests.BuildContent.Distribution.ContentStagingReservationTests.LiveReservationWithoutReadableRecord_MakesUsageUnknown` も対象。 |
| AC3 | `OneStarMaker.Tests.BuildContent.Distribution.ContentCacheSweepTests.CrashCut_IsConvergedByNextSweep`、`HeldByAnotherProcess_IsReportedAndCountedThenSwept`（同じ class）。強制終了・再起動の判定は T3。 |
| AC4 | 同新規 class `NonUnitOrNonPlayable_DoesNotRunPlayerCacheMaintenance`、既存 `OneStarMaker.Tests.Bootstrap.ContentUnitStartupDecideTests`、`OneStarMaker.Tests.BuildContent.PlayerContentConfigurationTests` と `OneStarMaker.Tests.Editor.Build.Units.ContentUnitStartupInstallTests` の非 Explicit leaf。 |

- 誤実装 patch: P1 は「初回 Scene の要求が正常 return しただけで成功根を置換する」を入れて `FailedClosingOrCanceledScene_KeepsPriorLaunch` が失敗する（AC1）。P2 は「記録済み予算を無視して Player の指定で Evict する」を入れ、`StartupTrim_KeepsEffectiveBudgetAndReportsProtectedCapacity` が失敗する（AC2）。各 patch の filter は名指しの 1 メソッドとその引数展開に限る。判定 C が別 checkout で作る。
- offline .NET の判定必須証拠: なし。T0 は docs-audit、contract-audit、CI の変更対象選択。全回帰ゲートは流さない。変更範囲の影響確認は上記の T1 と T3 に置く。

### Windows Player（T3、高コスト証拠）

判定 C の Windows 実行担当が実施。短い path の Harness 専用 detached worktree を GO 候補 head に固定。案の起動口は `pwsh tools/s45c-player-cache.ps1 -RunId <新しいID> -Commit <head> -XRoot <登録済みcheckout>`。driver は `Scenario.psm1` の case だけを定義する。 `-DryRun`、`-Only` を備え、事前準備失敗・期限超過の後に後続を実行しない。S4-5b と同じ `6000.6.9f1`、`StandaloneWindows64-Player`、IL2CPP/High/非 development。通常経路で Playable の exe を 1 回 build、元を残して写しの同梱 content を空にする。 `spring-full` を 2 回 publish して互いに異なる revision A/B と索引 digest を得る。各ケースを固有の cache + loopback origin で隔離する。case 内で再起動を指示した時だけ同一 cache を再利用する。通常同梱は元の写し、smoke は既存方式の別出力。

| Case | 初期状態・操作・合否の観測 |
|---|---|
| LaunchRoots | 同じ Playable path と cache で A 成功 → B bootstrap が欠ける失敗 → 取得元を止めて A を明示起動 → B の組を取得して B の明示起動に成功。初期配置は既存の取得の口を使い、A が残る cache へ B の索引・bootstrap を段階的に準備する。S4-5c fixture は B の欠けを期待値として起動できること。A を再起動する前に、B が A の根を変えなかったことを照合する。A/B は同じ contentSet。毎回 Player の実 PID・起動時刻・選択と初回 Scene/登録ログ、`MarkLaunched` 結果、終了後の根と installed を採る。B 失敗中に別 revision の登録や Stable 行があれば不合格。 |
| Pressure | 試行専用 cache に A/B、内容が特定できる回収候補と別所有者の根を準備。別 process の read lease は [S5-c2 の probe](../../tools/s5c2-cache-lease.ps1) の保持・解放方式、予約は Player の要求と別の identity の取得を body 途中で止めて作る。大きい予算で準備し、lease と予約の ready 後に既存の予算操作で実効上限 L を設定してから Player を起動する。Player に渡す fallback は別値とし、L が効くことを立証する。候補を除いた保持・予約・管理データの使用量が L を超え、lease／予約を解放して回収した後の使用量と要求の追加分の合計が L 以下になる fixture を見積もり、原本で不等式を照合する。索引・manifest・receipt・marker の実際の管理量と当該要求の予約量も数える。生存不明の対照は予算測定を不成立にしうるため T1 の専用 case で観測する。回収の limit/used/holder、削除結果、lease と staging の前後、Title の開始要求が不足で失敗し、解放後の同じ画面の再試行で登録・入場する順を採る。 |
| RecoverClose / RecoverKill | 取得中の body 停止と残骸の記録を待ち、自分の Player の保持済み handle で閉窓／強制終了。各試行で終了を確認してから cache を観測。正常応答へ戻して同じ cache/Player のまま再起動 → 正規の要求で登録 → 終了 → 2 度目の再起動と要求で warm 再利用。比較は起動直前、起動時 `Trim` の完了を観測してから試験側が追加の応答を許す前、取得・登録後、最後の終了後。旧 process の予約・staging の識別子を同じ起動の `Trim` の削除結果行と照合し、新しい予約を旧残骸と取り違えない。 |
| 通常起動・smoke | S4-5b の LaunchPlayable / LaunchSmoke の起動口で、最初の Scene/receipt と、Player 用の cache 回収・根更新が出ないことを確認。既存の Editor Play は T1 で分岐の対照を取る。 |

Title の開始は C の実行担当が同じ Windows desktop の当該 Player だけを対象に自動操作する。試験用に固定した窓サイズで Title と Start の位置を確認し、保持した process の PID・主窓と foreground、クリック位置のウィンドウの所有 PID を照合して Win32 入力を 1 回送る。`Start requested.` の新規行と、その後の失敗／到達を操作の成否に使う。再押下は前の `Start blocked` と lease／予約の解放確認後に行う。対象を照合できない時は入力を送らず停止する。

既存実績は [S4-5b の Windows Player 実測](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md#遊べる-windows-player-の先読みと入場待ち600069f1) と S5-c2。既存 `PlayerProcessRun.RequestClose` は PID に対応する主窓へ `WM_CLOSE` を post する。正常閉窓に Mono の `Process.CloseMainWindow` は使わない。強制終了は `PlayerUnitEndToEndTests` の既存の保持 process の `Kill` と終了待ちを、故障を入れる操作として使う。未確認。初回確認は Phase C。対象版の Player build 後、正式ケース前に同じ窓で 1 回だけ Title 入力と新規の start 行を確認する。同じ cache の複数 process、body 停止の staging 観測、旧 process の終了と回収結果の採取を実機 case で照合する。B は driver の DryRun と compile まで。ルート・実行権限・観測の疎通が成立しなければ、該当 AC は未実施または不成立とし、消費した実行時間と原記録を残して B の検証支援または Phase A に戻す。人間の操作・目視を受け入れ条件にしない。

実行上限の提案。T1 は限定集合を 1 回 15 分、patch は 2 件各 10 分、T3 は 1 巡 90 分（Playable と smoke の build に計 55 分、publish 2 回に計 15 分、起動・疎通・回復ケースの集合に計 20 分）。合計 125 分。これらは上限の提案で、新経路の実測値ではない。起動前に最新の同条件実行と比較して長い方を適用する。S4-5b の c26c の build 終了 stall は当該 run 限定の判断で、今回の build は保持 process handle の signal と自然終了を確認する。60 分以上の単位は owner が凍結時に一巡の範囲と上限を承認する。直前に `Win32_Process` を確認し、他の Unity・Player・build、順番待ちや重い process と重ねず終了を確認して枠を解放。詳細は [Harness の scenario](../../tools/Harness/README.md#実機の検証の-scenario) と [既知の Unity 終了 stall](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則)。

### 判定と引渡し

- 期待は A/B の input と索引、起動・終了・server 操作、事前に計量した bytes、fixture の所有と lease の一覧から導出する。製品の出力だけから選択、候補、合否を逆算しない。原本は Runtime/Unity/server の log、時系列、決定に使った index/receipt、cache の状態・サイズ・digest、根と削除の記録、限定 test の XML と step。
- 判定 C の照合 script: なし。driver は取得と構造上の前提検査だけ行う。判定 C は AC ごとに原本と上記の期待を照合し、C' は所見を含まない固定入力で別に判定する。
- 判定・C' に必要な非秘密ファイルを manifest で固定し、同一 PC の Artifact Storage で stage し、案内を private の引継ぎ先へ渡して別 session で fetch・内容を確認する。実値、ローカル path、証拠の全体を tracked 文書や PR に入れない。C' の独立実装レビューと証拠監査は Phase A に未参加の担当を予約する。
- 機械検査: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`。製品の code に着手するのは凍結後。
- A0/A1 主担当: Codex（GPT-6 系、OpenAI）。

### 5.1 A2 の独立レビューと A3 の採否

A2 は互いの所見を渡さず、新規 Codex session 3 件（GPT-6 系、OpenAI）で実施。同じ系列の共通の盲点はありうる。主担当は A0/A1 と同じ Codex。レビューは静的確認。アーキテクチャの同担当は統合差分を再確認し、初回の阻害 4 件の解消を確認した。再確認で受けた T1 の証拠不足は下表に反映した。

| 観点・入力 | 所見 | A3 の採否 |
|---|---|---|
| 目的。原文 SHA-256 `4db2b965f62a68f67a47f9e1caca6bc2469e1047f089cc3147bcbe33564f7ff8` | 旧版を残す事は旧版を指定して再起動できて初めて利用者の役に立つ。手動の確定・修復・別版への自動切替えは不要。容量の不足がどこで起きたかを知りたい。 | 採用。AC1 に取得元を止めた A の明示再起動を加え、容量の診断を処理段と実効上限で明記した。既存入力と自動回収は維持。目的・利用者欄の文言は同一。 |
| アーキテクチャ。base `c5bed5600d58bd177303e154fa95c8738988e0f1`、固定 A1 SHA-256 `356dde07ce372ddc74bedf5a7c84d5a53693546c27599e93fbc98efc721f4f48` | 有効な根があっても `Trim` は確定破損を隔離しうる。 | 採用。I2 を正常な保護対象、使用中、生存不明と既存の確定破損の隔離に合わせた。store の削除 policy 変更を要しない。 |
| 同上 | 既存 E2E の空 cache 前提と手動 Start、通常の後始末 kill では失敗・再起動の条件を識別できない。 | 採用。専用 fixture と PID 照合付きの Title 操作を検証支援に含め、閉窓と強制終了の操作と証拠を分けた。 |
| 同上 | 同一 identity の取得に合流すれば容量拒否にならず、予算の大小関係だけでは試験結果を決められない。 | 採用。別 identity の実予約と fixture の実効予算 L、解放前後の不等式を AC2 の証拠手順に入れた。 |
| 同上 | `last-sweep.json` は並行操作で上書きされる。根の更新は個体を照合できる継続に置く必要がある。 | 採用。実行した `Trim` の戻り値に結ぶ起動側の記録を一次証拠にした。root の同期確定と回収の worker を分け、P1 に同名別個体の対照を含める。 |
| アーキテクチャ再確認。統合案 copy SHA-256 `3b5840c4c1e5d211ddea24181874d19380ff94f8d300f15c538540eee0d2eed0` | 既存 T1 は staging census の測定不能を示すが、起動時の回収を通る残存と診断を示さない。 | 採用。AC2 に本番 adapter と実 `Trim` を使った T1 の対照を追加した。 |
| 高リスク代替構成。A0 と同じ固定 base を提示、A1 は未提示 | Scene 個体、lease、成功書き込みの境界を分け、Selection は作らない案。保持不能と容量拒否を診断する。 | 採用。AC1・AC2 と寿命に反映。将来、既存の要求側レポートで他段の容量主体を落とす経路があれば、今回の AC を阻害する時だけ A へ戻す。 |
| 同上 | Player が未準備の bootstrap を自分で初回取得する案。閉窓と kill を同じ回復系列に連ねる案。 | 不採用。既存の明示起動は検証済み bootstrap の事前配置を契約として持つ。両方を個別の新規 cache で観測し、それぞれ終了後に同じ cache で 2 回再起動する方が、終了方式ごとの回収と冪等性を判定できる。 |

## 6. Phase B 実装結果・動作確認

未到達。

## 7. Phase C

未実施

## 8. Phase C'

- 独立レビュー: 未実施
- 証拠の監査: 未実施

## 9. Phase D

未到達。
