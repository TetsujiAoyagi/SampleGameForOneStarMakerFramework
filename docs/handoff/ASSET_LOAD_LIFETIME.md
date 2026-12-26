# 所有者の破棄と終了処理をまたぐ資産ロード

## 0. メタデータ

- type: slice
- status: `D`（revision 1、発見 C・独立レビュー、判定 C、証拠の監査、全回帰ゲートが完了。保存・引渡し確認へ）
- branch: `codex/asset-load-lifetime`
- implementation base commit: `086608e5009052c99a1595fd391d6ed7b3101ae9`
- implementation head commit: `b14af4c94e45bb492a66d5af06912edcd733867a`
- A3 凍結記録: 2026-12-26、owner が「#359 のA3はこの内容で凍結で」と指示。対象は revision 1、承認時の Draft PR head `67f66fa5037095cec65ab282538a9d0fb384469d`。最終外部計画レビューは同じ head を確認し、追加指摘なしで完了。§1 の実 Scene 残留の受容を含む既存の受け入れ境界を凍結する。[最終外部計画レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/359#pullrequestreview-6511626218)
- risk: `high`（所有権・寿命と await の順序）
- owner: TetsujiAoyagi
- created: 2026-12-26
- expires: マージまたは取り下げ時
- harvest to: `unity/Assets/Docs/Architecture/13-resource-system.md` の取得・Shutdown 契約と `unity/Assets/Docs/Architecture/05-scene.md` §5.14 への参照
- Phase A の固定入力: この票を含む Draft PR #359 の凍結コミットにある HANDOFF。Git 外の補助 file と機械向けの期待値 file は不要。
- Phase B result snapshot / 独立レビュー入力: Windows ローカル担当の発見 C 用と独立レビュー用の取得案内から、双方が元の固定 bundle を取得・閲覧確認済み。統合差分も同じ Windows で固定した入力を使う。判定 C と証拠の監査の bundle は後続で生成する。
- 引継ぎ票: Phase D 担当が、統合 head の判定と全回帰の原証拠、最終レビュー所見、削除前の作業記録を保存・引き渡す。日次清掃の登録と直近状態、`develop`、実装 SHA と PR の head、最終チェックを照合する。

## 1. 目的と対象外

- 目的: ロードの待ちの間に Bind の対象が破棄された資産の取得と、ReleaseAll をまたいで戻った Scene のロードを台帳に残さず、同じ資産を待つ有効な要求と既存の終了処理を守る。
- 利用者: Unity ゲームで AssetOwner.Bind を使って資産をロードする開発者と、Scene のロードを使う開発者。
- 現況: [#335](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/335) と [#338](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/338) は open。関連 [#355](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/355) はコミット済み取得の返却単位と再入時の cache 解放を修正した。両 Issue のロード完了後の確定経路は base に残る。[#358](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/358) は同期取得の GC Alloc 計画。[#325](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/325) の O12f では Addressables 側を握った backend で観測済み。現 base の両欠陥は静読で確認し、今回の環境では未再現。
- 対象外: SceneKernel の配線、通常の Scene unload や明示 Content close の方式の変更、終了時の native I/O の強制中断、App/Manual/Scene 所有アセットや Instantiate をまたぐ一般的な Shutdown 改修、GC Alloc 対策、既存の Addressables 取消の拡張、cache の返却 callback から停止と再 install に再入する場合の保護。起動側の追加対象はPlayer ファイルを必須としない起動で UICommon の await から例外を受けた時点で、その起動の token が取消済みの場合。先に起動失敗処理へ入ってからその非同期 cleanup で停止をまたぐ経路と、smoke 終了の initializer 固有の後処理は後続の起動寿命の課題とする。
- 残存範囲: `ReleaseAll` は同期の Shutdown API。Editor で通常どおり Play を停止すると、Unity が Play 中の Scene と GameObject を解体する。Unity が動き続ける起動失敗や管理インスタンス再利用の場合は、たとえば Additive ロード中に `ReleaseAll` が先に済み、その後に native ロードが成功すると、Unity の Hierarchy に旧 Scene と GameObject がロード済みで残りうる。OSM はその旧結果を台帳に登録せず、管理ハンドルを返さない。Addressables 側でロード時の native handle が残る場合がある。後の Director は同じ名前のロード済み Scene を Unity で見つけると、その root を取得して既存 Scene と扱う経路がある。AC6 は管理側の台帳・ハンドル・directory 登録の整合を検証する。実 Scene の回収と同名再利用は今回の保証範囲外とし、Phase B で設計 13 章の Shutdown 契約と `IAssetManagement.ReleaseAll` の説明にも記載する。実 Scene の残り方はコード読解からの見立てで、Unity 上では未確認。 owner はこの範囲を 2026-12-26 に受容した。経緯は §5.1。
- 制約: Unity 実行は正しい版を持つ Windows 側で行う。Cloud では Unity 未実行。通常 task の開始記録は Cloud Linux で `store-root-unavailable` となった。Windows 側で Workflow store が利用できる時点で作業 ID `asset-load-lifetime` を開始する。
- UC の入力:

| UC | 既存の利用者入力と理由 | フレームワークが決めるもの |
|---|---|---|
| Bind の資産ロード | 開発者がロード時に key/表現、型と owner を宣言する。対象資産と寿命を選ぶために必要。 | Unity の破棄判定、後続要求への引渡し、解放先と回数を実行時に決める。 |
| Scene のロードと終了 | 開発者が Scene identity と必要な表現・オプションを既存 API で指定する。ロード対象と方式を示すために必要。 | bootstrap は既存の終了順を使用し、管理側が要求開始時点と ReleaseAll の境界を照合する。 |

## 2. 意思決定と受け入れ境界

**問い:** 同じ AssetManagement の通常入口で、待機前の寿命条件が完了時に失効しても有効な要求と資源を守り、失効した要求だけを止められるか。

- 不変条件 I1: 破棄済み Bind に acquire を付けない。既存の突破経路は `LoadAssetAsync` の共有 backend 待ちと `LoadContentAssetAsync` の gate/backend 待ち。どちらも `AcquireHandle` が先、destroy フックが後で、フックは偽 null で戻る。registry/cache ヒットと待機開始前に破棄済みの入力も確認する。
- 不変条件 I2: 無効な要求から、別の取得の参照数を減らしたり、生きている取得の token を返したりしない。共有ロード完了時に先頭だけが破棄された場合、全員が破棄された場合、既存 registry に合流する場合、Content で gate を待つ場合が境界。真の Addressables 通信や Native の終了は未観測。
- 不変条件 I3: ReleaseAll をまたぐ旧 Scene の成功は、Scene 台帳・Content 表現記録に書き戻らず、成功ハンドルを渡さない。突破経路は Addressables backend 待ち、Content の gate・backend 待ち、同じ gate を使う Editor Snapshot の `AdoptSceneAsync` と預け元の I/O 待ち。Play 停止をまたいで戻った旧 directory の明示 close や同期 Play 停止は、新 directory の登録・台帳・表現を変えない。個別の `UnloadSceneAsync` が完了しても、待機前に捕捉した行が置換されていれば新しい行へ unload 済みの印を付けない。既登録 Scene に対する同期停止の native unload 禁止は維持する。停止時と進行中だった native unload の成功が重なっても、旧 session の Scene token の返却は一度。
- 不変条件 I4: 通常起動で終了による取消が済んだ UICommon の await が失敗として戻っても、例外の型にかかわらず起動失敗の処理を開始せず、同じ initializer で始まった次の Play の service、AssetManagement、session を解放しない。UICommon の直接ロードは Director を経由しない。Player ファイル必須構成の起動失敗と通知は従来どおり扱う。
- 成立条件: 生きている App 等に読める取得が届き、その最後の返却が資源の返却を一度だけ起こす。Content の後続 App が成功する。ReleaseAll 後の明示的な新しい Scene ロードは、利用可能な backend に対し同じ identity でも新しく確定する。失効した Content Scene token は発行元へ一度返る。

| AC | 順序と合格基準 |
|---|---|
| AC1 | 空の Addressables key を Bind が開始し App が同じ pending を待つ。両方 pending、backend 呼出し 1、台帳なしを見て DestroyImmediate → backend 成功を起こす。Bind は `OperationCanceledException`、App は同じ token の値を読み取れ、owner は App のみ、返却 0。App を返した後だけ token 返却 1。Binder が先に失敗しても App が異なる backend 結果を再取得する形は不合格。 |
| AC2 | Addressables の共有ロードの Bind が全て失効した時、各要求が取消で終わり、registry/cache・所有一覧は空、発行元への返却は一度。取消を受け取った最初の継続が同じ key をその場で要求しても、新規ロードとして決着する。生きている取得が先に台帳を使っている対照では、破棄済み owner を cache/registry/backend に触れる前に拒否する。生存する共有要求の最初の継続が直ちに明示返却しても、後続の取得と token は有効。同期ロードと保留中の非同期ロードが別々に同じ key の token を受ける場合、同期・非同期のどちらが先に登録しても、その台帳項目を共有し、未採用の token だけをその場で一度返す。最後の明示返却で採用 token も一度返す。 余分な token の返却が投げる対照では、確定済みの各取得を読み取り・返却でき、返却試行と失敗ログはそれぞれ 1 回。 |
| AC3 | Content の先頭 Bind を backend で保留し、同じ key の App が gate を待つ。Bind 破棄→成功で Bind は取消、先頭 token は元 directory に一度返却。App は gate から進んで新しい token を確定し、App が手放すまでその token の返却は 0。別の対照で、生きている App の後ろで gate 待ちしている Bind を破棄し、App 成功後の台帳ヒット経路でも App だけを所有者として保つ。backend 返却は token 別に数える。 |
| AC4 | Addressables の Scene を backend 内で保留。Director.Dispose → ReleaseAll 直後と、backend の成功を受けた実 `AssetManagement.LoadSceneAsync` の終端後に、対象 identity の未登録を直接見る。管理側の要求は `ObjectDisposedException`、Director の後続 hook は走らず、停止中の native unload は 0。Director の要求が閉鎖時に終わっても、それを管理側の終端合図に使わない。 |
| AC5 | Content Scene の先頭を backend で保留し、第二の Scene を gate で待たせる。ReleaseAll と CompleteContentDirectoryPlayStop の後で先頭に成功を返す。両要求は `ObjectDisposedException`、二番目の backend 呼出しは 0、旧 token の発行元への `ReleaseSceneTokenAfterPlayStop` 1、`ReleaseSceneAfterUnityShutdown` と native unload は 0。両時点で台帳と表現記録に旧 identity の追加なし。実 session で caller 取消と native 成功が競合する場合、Play 停止開始後は旧 Scene の native unload を新しく開始しない。取消による初回の unload が失敗していた場合も停止開始後は再試行しない。待ちと live token は 0 に収束する。通常の取消、正常に登録済みだった Scene の Shutdown、停止と競合しない明示 close は従来の契約を保つ。 |
| AC6 | ReleaseAll をまたいだ旧 Addressables 要求の成功は、同じ identity で確定済みの新台帳行・ハンドルを置き換えない。個別 Addressables unload も保留させ、ReleaseAll 後に同じ identity の新 Scene を登録する。旧 unload 完了後も新行の `IsUnloaded` は偽で、新 Scene の native unload 呼出しは 0、`ReleaseScene` は未 unload 検査で拒否する。続けて新 Scene を unload すると、新 token の native unload が一度だけ実行され、`ReleaseScene` が成功する。Content では旧 backend が保留中に Play 停止を完了し、新 directory に同一 identity・別表現を要求する。共有 gate のため旧要求が戻るまで新 backend 呼出しは 0。旧 token は旧 directory に一度返り、新 token と新表現だけで確定する。旧明示 close の drain、個別 Scene unload、session close の各中断点と、同期 Play 停止に再入した場合を別々に確認する。旧処理の復帰で新登録・同じ identity の台帳行・新表現が消えない。drain が gate を持つ場合は、それを解放してから新 Scene を確定する。明示 close の drain 中に ReleaseAll だけを呼ぶ対照では、旧 Scene 行への更新を止めつつ、捕捉した同じ directory の close と登録解除を終え、次の install が成功する。旧明示 close の個別 unload は実 session と保留できる native fake で通す。ReleaseAll 直後の旧 live token は 0。開始済み unload が成功してからも旧 live / pending は 0 で、native unload は開始済みの 1 回だけ。実 Unity Scene の残留と同名再利用は §1 の制約に従う。 |
| AC7 | Editor Snapshot の `AdoptSceneAsync` が預け元の取得を待ってから ReleaseAll → 成功を返す。旧 Scene は登録されず要求は `ObjectDisposedException`、預け元への unload は 0。既存の明示取消と通常 unload の回帰も T1 で確認する。 |
| AC8 | 外側の ReleaseAll の backend のアセット返却 callback が ReleaseAll に再入し、その戻りで同期完了する Scene ロードを要求しても、外側の終了までは `ObjectDisposedException` で拒否し、backend への呼び出しと登録が起きない。外側が戻ってから同じ identity の新要求は成功。 |
| AC9 | 通常起動で UICommon の直接ロードを保留し、旧起動 token を終了処理で取り消す。同じ initializer に次の Play の service・AssetManagement・session を用意してから、旧ロードを `ObjectDisposedException` と `ContentDirectoryException`（`OperationFailed`）でそれぞれ終える。いずれも旧起動からの失敗ログ・失敗時 cleanup・追加 ReleaseAll は 0 で、新 Play の所有物は有効。通常起動で token が有効な場合は従来どおり失敗を処理する。Player ファイル必須構成では、取消済みでも失敗処理と失敗通知を選ぶ既存方針を確認する。 |

- 分割判断: #335 の共有資産と #338 の個別 Scene は独立に赤くできる。両方の受け入れ条件は同じ管理境界の「await の後、まだ所有できる場合にだけ確定する」という問いに答え、同じ Addressables/Content の fixture と退出契約に触れるので、1 スライス、1 PR とする。実装と検証は Issue 別に追える順序にする。 製品の起動は毎回新しい AssetManagement を作り、常駐 cache を有効にする constructor を使わない。cache 返却から停止と再 install に同期で再入する製品経路も確認できていないため、cache の内部や ReleaseAll の資産返却ループまで広がる対策は後続に分ける。
- 後続の問い: SceneKernel 本配線、実 Scene 回収を含む一般のロード/Instantiate と停止の関係は各所有領域へ残す。一度も active にならない GameObject の OnDestroy 通知と Bind 回収は別経路で、外部レビューの静読に基づく未再現の候補。GC Alloc は #358。 停止・再 install を起こす cache 返却再入、旧資産返却中の発行元の固定は AssetManagement の再入対策へ送る。
- 判定: §5 の指定テストが全て自然終了した限定 run で Passed、共通の不変条件を破る反証なしなら GO。観測不成立、旧要求の成功、二重返却、必要 leaf の欠落は NO-GO。全回帰は別ゲート。
- Phase B 停止規則: 新しい公開 API・asmdef・製品依存・別の shutdown 方針が必要、または実装が既存所有/返却契約を維持できないと判明した時は、観測と該当条件を示して A に戻す。
- 実装制約: Unity 偽 null は `== null`、Unity 側 C# は `#nullable enable` と record 禁止、Game → Framework、Runtime に Editor 依存を入れない。既存のメインスレッド規約下で順序を扱う。テストは完了シグナルを使い、固定時間待ちを使わない。private の診断はテスト用内部入口に限る。
- 未決事項: なし。

## 3. 責務マップ

| 配置・現在行数・概算 | 責務、所有、依存、公開面、テスト境界 |
|---|---|
| Runtime/AssetManagement の `AssetManagement.cs`（490、差し引き約 10～30 行）と同 namespace/asmdef の専用 partial `AssetManagement.PendingAssets.cs`（新規、約 95～145 行） | AssetManagement が同一 key の Addressables 結果と未確定の要求を短期所有し、registry は確定した App/Manual/Scene/Bind の所有だけを持つ。同じ AssetManagement、backend と UniTask への依存だけで完了を調停する。共有 pending を partial に分ける。500 行・責務の警報に対し、Scene 停止の世代・ガードは ReleaseAll と同じ管理インスタンスに留める。停止状態を別クラスに移して同期させる必要がなく、AssetManagement の寿命と等しい。台帳・表現のテスト用観測を加える場合は、既存の friend asmdef から参照できる管理側 internal 読み取りに限る。偽 null は Unity EditMode、共有順序は手動完了する fake で検証。 |
| 同じ Runtime partial の `AssetManagement.ContentDirectory.cs`（180、+20～35 行） | directory gate の取得から確定、棄却の返却までを調停。Scene 行の更新は対象行と世代、明示 close と同期停止の登録解除は開始時の directory に結び付ける。既存の `ReleaseScene` と cache の経路を使う。既存 fake port と実 session / fake native で検証。 |
| 同じ Runtime partial の `AssetManagement.AdoptedScene.cs`（172、+5～10 行） | Editor 専用の預かり経路で同じ Scene 台帳の確定条件を使う。預け元と Scene の既存寿命を保ち、`UNITY_EDITOR` 内に閉じる。握った既存の fake source で検証。 |
| Runtime/BuildContent の `ContentDirectorySession.cs`（783、+10～25 行） | session が caller 取消で渡らなかった Scene の native 終端と片付けを所有する。AM の世代や台帳は受け取らず、同じ session の Play 停止開始を参照する。既に発行した Scene token の返却権は `SessionScene` が持ち、進行中 unload の成功と同期停止が同じ一度の返却処理を使う。既存の 500 行超の警報に対し、観測者、pending/live 数、Play 停止の間の判断を本体から分けると状態を共有するため今回はこの場所に留める。公開面・asmdef は既存。実 session と制御可能な native fake で検証。 |
| Runtime/Bootstrap の `AbstractApplicationInitializer.cs`（1565、+5～15 行） | 起動時の UICommon の直接ロードで返る例外を、その起動の token と開始時に取得した Player 必須構成で判定する。initializer が起動 token・service・管理インスタンスを所有する。既存の起動失敗と終了の分岐に置き、500 行超の本体から token と回収の責務を移さない。公開面・asmdef は既存。bootstrap の staging fixture で検証。 |
| Runtime/Bootstrap の `BootstrapSourcePolicy.cs`（168、+3～8 行） | UICommon の例外を起動済みの構成・取消状態から分類する小さな判定を、既存の起動方針に置く。Player 必須構成と通常起動の分岐を既存の policy fixture で検証する。 |
| Runtime の `IAssetManagement.cs`、設計 13/05 | 既存署名の契約に寿命で結果が返らない場合を記載。メンバー追加なし。 |
| `Tests/AssetManagement` と `Tests/Editor/Build`、Director fixture は `Tests/Scene`、起動 fixture は `Tests/Bootstrap` | 既存 namespace / test asmdef 内でシグナル付き fake と fixture を利用。Content の既存 fixture は 1,016 行なので、新規の寿命ケースは既存 partial 方式を使って別ファイルに置く。約 320～470 行、各 test に独立した teardown。新規 Runtime 依存なし。 |

## 4. 実装計画

1. #335 の Bind 生存条件を入口と、待機後の取得確定直前に適用する。失効は `OperationCanceledException`。backend の失敗・取消は従来の経路で返し、成功した token を受けた場合だけ棄却の解放をする。
2. Addressables の cold path は、key ごとの pending に backend 操作と各要求を保持する。先頭を登録してから backend を開始し、成功・失敗・同期 throw のいずれでも対象の pending だけを合流先から外し、caller の継続や返却 callback が再入できる前に全要求の結果を確定する。成功では Bind 生存を判定し、フックを用意してから有効な取得を台帳へ確定する。確定後に起きる利用者側の破棄・ReleaseAll は既存の解放契約に従う。同期・非同期の cold path が backend から新規 token を受ける場合、両入口ともその時点の台帳を照合する。既存項目に取得を追加した時は、新規未採用 token を元の backend に一度返す。同期ロードの待ちが非同期側を再開する順序も含める。全員失効の場合も未採用 token を返し、cache へ残さない。未採用 token の返却が投げても、確定した取得を保留や巻き戻しにせず、`UnityEngine.Debug.LogException` で元の例外を一度記録する。返却も診断も再試行しない。成功済みの取得やその待ち手の決着は維持する。取得と返却の照合は #355 の registry/handle を再利用する。seal の in-flight 検査と、共有 backend に渡す既存の先頭 caller の取消規則を保つ。
3. Content は gate 内の台帳/キャッシュ/新規 token の違いを保つ。入口、gate 通過直後、token を await した直後に Bind を確かめる。失効時、registry から借りた token の参照には触れず、この要求が単独で持つ新規または cache から取り出した token だけを既存の発行元へ一度返す。先頭が棄却された時、gate 後続は自身の通常ロード経路へ進む。台帳と cache が空なら I/O が一回増え、新しい backend 結果に従う。有効な先頭の結果は既存どおり台帳から共有する。型照合と cache の所有移転も維持する。
4. #338 は管理インスタンスの ReleaseAll 世代を、ReleaseAll の最初で進める。各 Scene 要求が gate 待ちより前に世代を取る。Content と預かり経路は gate 通過直後（`directory.EnsureAccepting()` の前）と結果を受けた後、Addressables は backend 完了後に照合する。旧世代を `ObjectDisposedException` で終え、`AddScene` と表現更新を行わない。Addressables と預かり経路は既存の同期 Shutdown 契約に従い、失効結果の native unload を起こさない。Unity が動き続ける場面は §1 の残存範囲に従う。Content は await 前に確保した directory の `ReleaseSceneTokenAfterPlayStop` を一度呼ぶ。外側の ReleaseAll の開始から終了まで新規 Scene ロードを `ObjectDisposedException` で拒否する。再入した ReleaseAll が戻っても外側のガードを保ち、例外でも `finally` で終了を確定する。完了後のインスタンス再利用は世代比較で許す。既存の Content 明示 close は受付停止・gate・drain 後の通常 unload を保つ。預かり経路では、結果を受けた時に停止が既に成立していれば停止処理を、同じ世代で caller 取消だけが立っていれば既存の預け元による unload を使う。
   台帳の登録停止は AssetManagement の ReleaseAll 開始が境界。session 自身が所有する取消の後始末は `CompletePlayStop` 開始が境界。ContentDirectorySession は Play 停止専用の状態を冒頭でセットしてから供給停止と unregister に進む。取消が引き渡しに先行した経路と、受け渡し直後に取消を検知した経路は、同じ Scene 専用の後始末を使う。native unload を開始する直前に初回と再試行の両方で停止状態を照合する。Play 停止開始後は新しい unload を起こさず既存の pending/live の計数を解消する。停止開始よりも先に unload を開始できる場合は、従来の unload と drain/retry の処理を使う。開始済みの native unload は既存の終端処理に任せる。Object/Instance の取消と `BeginSynchronousShutdown` は対象外。停止と競合しない明示 close は従来の手順を使う。
5. `CloseContentDirectoryAsync` は開始時の directory 参照と ReleaseAll 世代を捕捉する。`BeginStop` の復帰後に登録を照合してから gate を待つ。gate 取得後の drain と `directory.CloseAsync` を始める条件も、捕捉した directory が今も登録中であること。Scene unload を開始する条件はそれに加えて世代が同じこととし、復帰直後に登録・世代・同じ台帳行を照合してから印を倒し `ReleaseScene` へ渡す。ReleaseAll だけで世代が進んだ場合は Scene 行の処理を終え、捕捉した directory が残っていれば close を完了する。`directory.CloseAsync` 復帰後の登録解除と表現の消去も directory の同一性で判断する。旧 directory が既に外れた場合は、開始済みの旧 drain / unload / close の結果を観測して終える。gate は既存の `finally` で解放する。install 時に渡す cache eviction callback は、捕捉した directory が今も登録中の場合にだけ既存の eviction を呼ぶ。開始済みの eviction 内部、cache 退避、`ReleaseScene` の方針は既存の経路を使う。 公開の `UnloadSceneAsync` も待機前に取った `LoadedScene` を使い、既存の backend ルートから成功が戻った直後に `TryGetScene` で同じ行の参照を照合する。同じ行にだけ unload 済みの印を付ける。行が消滅または置換されていれば、旧要求の成功を返し、台帳を更新しない。backend の失敗・取消と既存の unload 経路は保持する。
6. `CompleteContentDirectoryPlayStop` は呼び出す前に directory の登録を捕捉する。`CompletePlayStop` の callback から復帰した時点で、その登録が今も同じ場合にだけ `_contentDirectory` と表現記録を外す。新しい登録と表現は新 session に残す。個別 Scene unload が開始済みなら終了時の await は追加せず、`SessionScene` の unload 成功と `ReleaseAfterShutdown` の双方が同じ一度限りの返却処理を使う。返却権を消してから `_release` を呼び、既に停止側が返した時は後から来た成功で再度引かない。開始済み unload の待ち手は元の成功または失敗を受け取る。停止と競合しない unload の失敗時は既存の再試行を保つ。
7. `InitializeAfterSceneLoad` は起動開始時の token と Player ファイル必須構成を捕捉する。通常起動で `load-ui-common` の await が例外で終わり、その時点で捕捉した token が取消済みなら、例外型を問わず終了扱いで後続の起動段階へ進まない。失敗ログ、cleanup、ReleaseAll には進まない。Player ファイル必須構成では取消済みでも従来の失敗経路へ進み、起動時に捕捉した必須構成を、その起動の cleanup と Player の失敗通知の選択にも使う。有効な token の失敗および他の段階の例外処理は従来どおり。既存の起動方針で分類をテストし、UICommon に新たな caller 取消伝播は加えない。
8. 二つの再現を別々にテストし、通常系と資源回収を照合する。既存の設計文書の該当箇所に契約と §1 の残存範囲を反映する。

## 5. テストとレビュー計画

- 単体・統合テスト: 偽 null は実 GameObject の `DestroyImmediate`。backend の開始と完了は fake の UniTaskCompletionSource。状態比較は返ったハンドル、直接の Scene 台帳と IsUnloaded、表現、所有一覧、参照数、backend token ごとの load/release/unload 回数を使用する。Scene 台帳の照合は診断の同一性を読み、`UnloadSceneAsync` の no-op だけで代用しない。
- B と差し戻し中の T1 起点: `OneStarMaker\.Tests\.(AssetManagement\.|Bootstrap\.(?:BeforeSceneLoadServiceStagingTests|BootstrapSourcePolicyTests)\.|SceneSystem\.SceneDirector.*Tests\.|Editor\.Build\.ContentDirectorySessionTests\.)`。変更メンバーを参照する既存テストは検索して追加する。
- 判定 C の必須 leaf（下記の名前で実装）:

| AC | 完全名 |
|---|---|
| AC1 | `OneStarMaker.Tests.AssetManagement.AssetLoadLifetimeTests.DestroyedBindDoesNotConsumeSharedAddressableLoad` |
| AC2 | `OneStarMaker.Tests.AssetManagement.AssetLoadLifetimeTests.ReturnsAbandonedAddressableTokenOnce`、`OneStarMaker.Tests.AssetManagement.AssetLoadLifetimeTests.DestroyedBindDoesNotChangeExistingOwnership`、`OneStarMaker.Tests.AssetManagement.AssetLoadLifetimeTests.SharedAcquisitionsPrecedeCallerContinuations`、`OneStarMaker.Tests.AssetManagement.AssetLoadLifetimeTests.SyncWinnerKeepsItsToken`、`OneStarMaker.Tests.AssetManagement.AssetLoadLifetimeTests.AsyncWinnerKeepsItsTokenDuringSyncLoad`、`OneStarMaker.Tests.AssetManagement.AssetLoadLifetimeTests.LosingTokenReleaseFailureKeepsAcquisitions` |
| AC3 | `OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.DestroyedBindAtContentBackendLeavesAppWaiting`、`OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.DestroyedBindAtContentGateLeavesAppOwned` |
| AC4 | `OneStarMaker.Tests.SceneSystem.SceneDirectorLateAssetLoadTests.ClosedDirectorDoesNotRegisterLateAddressableScene` |
| AC5 | `OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.ReleaseAllRejectsLateAndQueuedContentScenes`、`OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.PlayStopDoesNotStartUnloadForCanceledNativeScene`、`OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.PlayStopDoesNotRetryCanceledSceneUnload`、`OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.CancelledSceneLoad_DrainsNativeCompletionBeforeUnregister`、`OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.PlayStop_ReleaseAllThenComplete_SkipsUnloadAndCloses`、`OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.NormalUnloadAndClose_JoinOneNativeUnloadBeforeUnregister` |
| AC6 | `OneStarMaker.Tests.AssetManagement.AssetLoadLifetimeTests.ReleaseAllPreservesNewAddressableSceneLoad`、`OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.ReinstalledDirectoryAcceptsNewSceneAfterPlayStop`、`OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.StaleContentDrainKeepsReinstalledDirectory`、`OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.StaleContentUnloadKeepsReplacementScene`、`OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.StaleContentCloseKeepsReplacementRegistration`、`OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.ReentrantPlayStopKeepsReplacementRegistration`、`OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.ReleaseAllWithoutPlayStopAllowsExplicitClose`、`OneStarMaker.Tests.AssetManagement.AssetLoadLifetimeTests.StaleAddressableUnloadKeepsReplacementScene` |
| AC7 | `OneStarMaker.Tests.AssetManagement.AdoptedSceneTests.ReleaseAllRejectsLateAdoption` |
| AC8 | `OneStarMaker.Tests.AssetManagement.AssetLoadLifetimeTests.NestedReleaseAllKeepsOuterSceneGuard` |
| AC9 | `OneStarMaker.Tests.Bootstrap.BeforeSceneLoadServiceStagingTests.StoppedUiCommonLoadKeepsNextStartupAlive`、`OneStarMaker.Tests.Bootstrap.BeforeSceneLoadServiceStagingTests.StoppedUiCommonBackendFailureKeepsNextStartupAlive`、`OneStarMaker.Tests.Bootstrap.BeforeSceneLoadServiceStagingTests.CurrentUiCommonDisposalIsStartupFailure`、`OneStarMaker.Tests.Bootstrap.BootstrapSourcePolicyTests.RequiredPlayerUiCommonCancellationKeepsFailureRoute` |

- 判定 filter は表の完全名を正規表現のリテラルに escape し、`^(?:<各完全名を | で連結>)$` とする。各 leaf は引数なしの固有テストとする。判定 C の誤実装 patch はなし。Phase B の red は、製品差分を入れていない base に再現 test と観測口を置き、AC1〜AC9 の欠陥を再現する leaf を一つの限定 run に含める。AC2 は同期先着・非同期先着の両方、AC6 は Addressables の旧 load と旧 unload による上書き、旧 Content close の各中断点、同期停止の再入と旧 session の二重返却、AC9 は取消済み旧 UICommon が終了拒否と backend 失敗で戻る両ケースを含める。各 red は到達シグナルと狙った assertion で判別し、既に通るべき通常系の対照とは分けて記録する。drain 中の ReleaseAll 単独は base でも close が完了するため、既存動作を守る green 対照とする。
- fixture: AC2 の同期・非同期の先着対照は resident cache 無効とし、後着の確定まで先着の取得を保持する。返却失敗の対照は `LogAssert.Expect(LogType.Exception, ...)` と例外を投げる fake で、実行した返却試行と該当ログが一度だけであることを確かめる。AC4 は実 `SceneDirector`、未ロードの固有 identity、非空の Scene payload、backend 開始と管理側終端の観測を使う。O12f の配置を参照し、仮配線を取り込まない。必要なら既存の test 側 port と同じ形式の転送で管理側 UniTask の終端を捕捉する。AC3/5/6 の fake は token を個別に返して識別し、2 種の shutdown 返却と native unload の回数を別々に数える。AC5 は実 session で、(a) 保留中の引き渡しを取消し、取消の前後に Play 停止を置いてから native 成功を返す、(b) native 呼び出しの中で停止と取消を行って同期成功を返し、引き渡し側の source 成功後に caller 取消を検知する、(c) 最初の unload が失敗した後、別の保留操作で明示 close の drain を止め、Play 停止後に drain を終わらせる、という順序を作る。retention で保留と終端後の pending/live 0、unregister 1 を照合する。native unload 回数は (a)(b) が 0、(c) が停止前の初回 1 のまま。observer の終端を確認してから比較する。AC6 の公開 unload は同じ identity の旧・新 token を区別する Addressables fake を使い、旧 token の native unload だけを保留する。ReleaseAll 後の新行を確定してから旧成功を返し、行の参照と `IsUnloaded`、新・旧 token 別の unload 回数、後続 `ReleaseScene` の結果を照合する。AC6 は旧 drain、旧 unload、旧 session close の保留を別 leaf で検証する。旧 unload の leaf は旧実 session の retention を、load 完了・ReleaseAll 直後・native unload 終端の三点で照合する（live 1 → 0 → 0、終端 pending 0）。同期停止の対照では fake port の停止 callback から再入し、新 Scene と表現を確定した後で外側の停止を戻す。drain 中の ReleaseAll 単独の対照は fake port の `StopAndDrainAsync` の開始を合図に保留し、同期 Play 停止を呼ばず、drain 完了後の旧 session の close 一回と登録解除、新しい install を観測する。AC9 は実 bootstrap 入口で既存 UICommon を借りない初期状態から始める。旧要求を終了拒否または native 相当の失敗で決着させ、旧起動の終端を待ち、同じ initializer に設定した新 service・manager・session の参照と dispose/close 回数を比較する。失敗 hook は最終 ReleaseAll より前なので終端信号に使わない。Player 必須構成は実 bootstrap と policy fixture が使う同じ分類で失敗側を選び、同じ構成値が既存の Player 失敗通知の選択にも渡ることを照合する。実 Player の起動を追加しない。
- 経路: Unity 6000.6.9f1 が利用できる Windows ローカルの担当が、短い checkout（path 予算準拠）と対象 SHA、既存 Editor を確認し、描画あり EditMode を `pwsh tools/run-tests.ps1 -WithGraphics -Filter <regex>` で流す。長い無人 run は既存の `tools/Harness/watch-unity-run.ps1` を同じ `-WithGraphics` と空の新規 `-OutputRoot` で使用。Phase B は凍結後に限定 T1、C は別セッションでレビュー収束後に必須全 leaf を一度取る。独立した操作・目視確認は対象なし。判定は同一 invocation の `step.json` の passed/0、Unity の自然終了、XML の全必須 leaf Passed と failed 0、ログと対象 SHA を照合。強制停止は限定 run の成功証拠にしない。
- 全回帰ゲート: 適用。証拠の監査と外部実装レビューの処理後に最終 head で `pwsh tools/run-tests.ps1 -WithGraphics`（空 filter）を別に 1 回。
- 経路確認: #355 で同版 Windows の AssetManagement EditMode と全回帰が成立。#338 の O12f が握った backend で成立。今回加える世代・gate の再現は未確認。Cloud には Unity Editor がない。初回確認は Windows 側の B 限定確認と Phase C の既存 runner。fixture の到達・台帳の観測が成立しなければ、同じ test asmdef の内部 seam を確認し、公開面を変える必要が出た時点で A に返す。
- 証拠: コマンド、SHA、`step.json`・XML・Unity log・見張り summary を実行側で固定し、C と C' に個別の取得案内を渡す。C' 側に C の所見を渡さない。Windows store の可否は実行側が確認し、未成立なら原本保持と引渡し未完了を記録する。
- 高コスト証拠・人間の目視・専用照合 script: なし。既存 runner と NUnit の assertion／XML で閉じる。
- T0: `git diff --check`、`pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1 -BaseRef <base>`。
- A0/A1: OpenAI Codex。C' の独立レビューと証拠監査は未割当。A で使っていない系列または別セッションを割り当てる。

### 5.1 A2 の独立レビューと A3 の採否

- A2 目的レビュー（OpenAI Codex、独立コンテキスト）: 目的・利用者の原文 SHA-256 `e6c0e64765326839ef914c2f4ede01bfa8b81f5f509ad661ff5ae951b95c5b86`。死んだ要求を成功させず、それによって共有待ち手を失効させない。旧 Scene が新規登録に影響しない。有効 token の早期解放・二重解放・解放漏れを防ぐ。呼出側の確認や必須入力は増やさない。採用し AC1〜AC8 に対応。目的・利用者の原文は維持した。
- A2 アーキテクチャゲート（OpenAI Codex、独立コンテキスト）: 固定 base `053813b82fe448d4e90a7ed8ba75bc559064fceb`、A1 の HANDOFF SHA-256 `756fccecbde22834caec605f87401e213e3c75f89cea86ca161aeb2ac4f342ad`。Editor Snapshot の預かり経路（AC7）、共有完了の通知前の確定と再入試験（AC2）、最外の ReleaseAll までのガード（AC8）、実 Director・管理側終端の観測と明示 close の対照（AC4/5）、責務マップと B の T1 の修正を採用。改訂版の再確認で前回の阻害指摘は解消した（HANDOFF SHA-256 `2f03ed40eb1ec9394b2405bbb62181e415cbfd907d7b64a44638139bac038000`）。
- 高リスクの A0 代替案（OpenAI Codex、別の独立コンテキスト）: A2 と同じ固定 base。A1 と他所見を見ず、同一 PR で取得確定と Scene の世代を独立に検証する案を確認。Addressables の結果所有、Content の別 token、旧 session への返却は採用。caller 取消の個別化は先頭 caller による既存の共有契約を変えるため不採用。Scene を二つの public 入口に限定する案は、Editor Snapshot が同じ台帳へ書き戻る同じ欠陥を残すため不採用。判定 C の故障注入は追加せず、製品差分を入れる前に既知の欠陥を red で確認する。両 Issue の実装と検証はそれぞれ追跡できる単位にする。
- A3 外部計画レビュー第1巡（起草・A2 と別の OpenAI Codex コンテキスト、Draft PR の `e531aed6386cda7f006a0638754b120fa7a40152`）: 同期 backend 中に非同期が先に台帳を作る場合の token の返却漏れを AC2 に追加。Play 停止後に取消済みの Content Scene の成功を session が受ける順序を AC5 に追加し、管理側の ReleaseAll と session の CompletePlayStop の境界を明記した。Content の後続 App の再読込は Issue #335 が求める gate 後の有効な要求を維持できる。追加 I/O と後続要求が新しい結果に従うことを §4 に記録した。
- A3 統合担当: OpenAI Codex。所見を共有しない別コンテキストを使用。同系列に共通する見落としはありうる。実装 base に [Scene テレメトリの統合](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/344) を取り込んだ。AssetManagement、Content Directory、既存の該当 fixture は同じで、Director の変更は観測の配線に限られる。AC2/5 の追加設計は A2 アーキテクチャ担当も再確認した（HANDOFF SHA-256 `fe45a8858b3107339da3899379284b3589b1146debb2e8916bf87b5f892d78e5`）。指摘を採用し、未開始の unload とその再試行の境界、取消の両側の検証、AC2 の cache 条件を明記した。目的・利用者の原文は維持した。

- owner 経由の外部計画レビュー（Claude Code、対象 `830607cb7c1b66c2704d65103c73ae66f8a4706d`、[レビュー原文](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/359#pullrequestreview-6511398319)）: UICommon の旧起動から新 Play を解放しうる指摘を AC9 に採用。旧 close が新 directory を外す指摘は、台帳・表現・cache も含め AC6 に採用。実 Scene の残留は現行 Shutdown を保つ案を採用し、AC6 の観測範囲と §1 の残存範囲を限定して owner に提示する。red 対象、AC8 の例外と gate 後の判定順、返却失敗の記録先と leaf を採用。一度も active にならない Bind の回収は後続候補とする。目的・利用者の原文は維持した。
- 外部所見反映後の A2 アーキテクチャ再確認（OpenAI Codex、同一担当、別コンテキスト）: base は §0、初回の固定 copy SHA-256 は `9d29a96a16f92677a88b80dbe39a551220ff887c8f8fad16c1a64ac4f12c4c52`。旧 cache eviction と旧 Scene 所有資産の返却における同期再入の反例を採用。格納ごとの識別、返却先の固定、再入を再現する leaf、旧起動の終端観測で対応した。追補の固定 copy（SHA-256 `73769da013ade8bc37acc12b5806403c8767d56b9f98d3e9e61de1312cacff7f`）では二つの反例の解消を確認した。追補への指摘も踏まえ、明示 close で取り除いた Scene 所有の token は発行元へ直接返す。cache の置換内で返却 callback が再入しても新規に書き込む経路を閉じる。

- owner 経由の外部レビュー修正差分の確認（対象 `faedadd39008659d3a058c6020f445edcb36f8a2`）: 前回の6件が反映済みであることを確認。追加3件を採用し、AC6 に同期 Play 停止の復帰時の登録照合、`SessionScene` の一回返却、通常の明示 close における Addressables の常駐維持を加えた。前回は明示 close で取り除いた全 token を直接返す案だったが、直接返す範囲を Content token と退避時点で失効した旧 Addressables token に限定した。目的・利用者の原文は維持した。 [レビュー原文](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/359#pullrequestreview-6511467241)

- 追加3件の A2 アーキテクチャ再確認（OpenAI Codex、同一担当）: 固定 base は §0、計画の SHA-256 は `a7ce2b6717a4b93ecad39612af9d3c28f8effca944a53d148cb4e6a2e694884f`。同期停止後の登録照合、進行中 unload の待ち手を保つ一回返却、通常 cache を保つ条件付き退避に阻害指摘なし。real session と native fake での観測と、同期取得を先に cache に置く再入 fixture を確認した。後者の組み立て順を §5 に追記した。
- 同期停止の再入、停止後の unload 成功、旧 cache 退避の再開、通常 cache の再利用を小さな順序モデルで照合した。前の3件はガードなしで不変条件が破れ、ガードありで4件すべての期待と一致した。モデルは管理側の書き込みと返却数の比較で、Unity 実行の証拠は未取得。

- owner 経由の外部差分レビュー（対象 `9a17725339c6fbb4211e849711c224f6cf42f88b`）: 3件を採用。製品起動で同一 manager の再 install と cache callback への再入が確認できないため、`AssetResidentCache` の変更・条件付き退避・cache 専用 leaf 4 件を後続へ移す。先に採用した同期停止の登録照合と `SessionScene` の一回返却は維持する。明示 close は Scene 行の世代と directory 登録の照合を分け、ReleaseAll 単独でも閉じ切る対照を追加した。UICommon の終了判定は通常起動で例外型を問わず、Player ファイル必須構成は既存の失敗経路を保つ。§1 の実 Scene 残留については説明を具体化し、受容の判断は owner に残す。 [レビュー原文](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/359#pullrequestreview-6511554603)

- 追加差分の A2 アーキテクチャ再確認（OpenAI Codex、同一担当）: 固定 base は §0、固定 copy の SHA-256 は `a178f07e4c81d616888fbf5e8596157308488b1a194d712bdeb186bcea9ca5cc`。Scene 世代と登録照合の分離、通常起動の終了判定、既存 fixture での到達を確認した。指摘を反映し、ReleaseAll 単独の close は base も通る green 対照に移し、Player mode の起動時の値を失敗通知まで使うことを明記した。目的・利用者の原文は維持した。
- ReleaseAll 単独、directory 差し替え、通常 close と、UICommon の通常起動・Player 必須構成・他 stage の例外分類を小さな順序モデルで照合した。8件の期待と一致した。管理側の状態更新と分類を確認するモデルで、Unity 実行の証拠は未取得。

- owner の受容（2026-12-26）: §1 の実 Scene 残留を今回の範囲として受け入れる。Unity が動き続ける場面での旧 Scene の回収と、同名の Scene を後で再利用する場合の挙動は今回の保証から外す。A3 凍結は別の承認。 [owner 判断](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/359#discussion_r5058171072)
- 最新の外部差分レビュー（対象 `1ff20c12dd427d13554868ec3b71b27995d74e46`）は前回3件の解消を確認し、残る所見は個別 unload の台帳更新だった。新しく確定した行を保つという既存の I3 / AC6 に直接対応し、backend や公開 API を変えずに同じ行の照合で閉じるため採用した。AC6 に赤の再現と新 token の通常 unload の対照を加えた。既に A2 で確認した明示 close の行照合を同じ台帳の個別 unload に適用する。責務・依存・公開契約と目的・利用者は維持するため、A2 は再開しない。 [差分レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/359#pullrequestreview-6511600325)

## 6. Phase B 実装結果

- #335。Addressables の共有ロードでは、破棄済み Bind を除き、呼び手を再開する前に有効な取得を全て確定する。同期・非同期で発行した未採用 token は発行元に一度返し、返却例外は元の例外を一度記録する。Content Directory は入口、gate 通過後、確定前に Bind の生存を照合する。内部の ID だけの診断用 owner を維持するため、Unity に破棄された GameObject の参照がある場合を検出する。
- #338。Addressables、Content Directory、Editor Snapshot の Scene 確定を ReleaseAll の世代で保護する。旧 unload・close・Play 停止は捕捉した台帳行と登録だけを更新する。停止との競合で発行済み Scene token を一度返し、停止後の取消の後始末から native unload を開始・再試行しない。通常起動で取消済みの旧 UICommon が失敗で戻った場合は、その起動を終了扱いにする。§1 の残存範囲を公開 API の説明と設計 13 章に記載した。
- 修正前。Windows の Unity 6000.6.9f1 で `watch-unity-run.ps1 -WithGraphics -Filter <§5 の完全名 30 件>` を実行。機能変更前の入力 `984f46ac89fce470231eecdddc8c5599cd022e12` は再現テストと観測口、起動の終端を待つための private 戻り値の調整を含む。run `e3faf129-766a-4a4b-81ea-d44620c01f6d` は 24 Failed、6 Passed、Unity が自然終了して exit 2。失敗は §5 の欠陥ケースで、6 件は通常系の対照。先行試行はテストの型指定のコンパイルエラーで、再現件数に含めない。
- 初回 T1 は `c7dcd17947ab47225aeffc34875430a3c68ba423`、run `4e3b3d93-d22e-4937-9189-89839ee0d558`。XML は 1,210 Passed、1 Failed。失敗した `ReinstalledDirectoryAcceptsNewSceneAfterPlayStop` は、gate の後の backend 開始を 120 フレーム以内に検出する assertion で止まった（leaf 全体で約 35 ms）。同じ head の起動補足 4 件は自然終了で Passed。主 run 自体は XML 完成後に終了が停滞し、見張りで強制停止した。
- B の適応。Content Directory の fixture は、旧処理を解放するまで後続 backend が未開始であることを確認し、後続 token を返す fake と実際のロードの完了で順序を照合する。変更はこの fixture に限る。再取得では通常とネイティブ統合を別 process に分け、実装 head で初回 T1 と起動補足のテスト名集合（1,215 件、差分 0）を照合した。
- 通常 T1 は run `b3e6c386-c8b6-4678-9b3e-a6cd71e0af46`。描画ありで 1,208 Passed、Failed / Skipped / Inconclusive 0、必須 30 leaf 全件 Passed。Unity は自然終了で exit 0、step は passed / 0。
- ネイティブ統合 T1 は run `79deb4cb-720a-45e6-9638-527ff89cb188`。描画ありの XML で 7 Passed、Failed / Skipped / Inconclusive 0。XML 完成後の終了停滞を見張りの停止規則で扱い、`forcedStop=true`。step passed / 0 と Unity exit 0 は強制停止後の値であり、統合 T1 の自然終了条件は不成立。分離した再取得でも終了停滞が続いたため、この段の調査を終える。XML、step、Unity log、watch summary、stall note を保全した。
- T0 は `git diff --check`、`pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1 -BaseRef 055dd383c54abd4d1d1a3e55c20a6265f6c35411` が通過した。文書検査は他の HANDOFF に関する既存警告 6 件、エラー 0。契約検査はエラー・警告 0。
- Phase B の取得案内は発見 C 用と独立レビュー用を Windows ローカル担当の手元に固定した。送信側の fetch は成功。次担当が取得と閲覧を確認する。判定 C と全回帰は後続セッションの作業。

## 7. Phase C

- 発見: `7982b6f4f5a37d330df92580380f8c77220b6295`（元の base `055dd383c54abd4d1d1a3e55c20a6265f6c35411`）で責務配置、依存、AC1〜AC9 の失敗経路をレビューし、阻害指摘 0。通常 T1 は必須 30 leaf を含む 1,208 Passed、統合 T1 は XML 上 7 Passed・自然終了不成立。Player 必須構成の leaf は方針の選択を確認し、初期化から失敗通知への構成値の配線は静読で照合した。修正前の AC6 の一件は、狙った最後の assertion より前に旧 close が `ResourcesInUse` を返して失敗した。B の証拠は manifest が run と SHA を結び付け、runner の原記録には SHA がない。
- 統合: `develop` に入った #343・#360・#353 は起動クラス、UICommon、テストにも変更を含む。元のレビュー終了後に統合し、凍結 revision と受け入れ条件を維持した。両担当は統合差分を取得し、阻害指摘 0。ContentReadiness の生成と初回 Scene 後の先読みは AC9 の UICommon 待ちより後にある。UICommon の View 回収の差分は直接ロードや台帳に触れない。判定 C と全回帰は統合 head で取得する。元の通常 T1 の filter に含まれなかった実 AssetManagement の InputManager / SceneTreeClosure の経路は全回帰で扱う。
- 判定: GO。`b14af4c94e45bb492a66d5af06912edcd733867a` を Windows / Unity 6000.6.9f1 の標準 runner で描画あり EditMode 検証（見張り経由、凍結 §5 の完全名 30 件を escape した正規表現）。XML は 30 Passed、Failed / Skipped / Inconclusive 0。完全名集合に過不足なく、root Passed。step `passed` / 0、Unity 自然終了 / 0、見張り exit 0、約 9 分 46 秒。起動前と終了後の checkout SHA を照合した。UTF-8 の事前検査を修正してから最初の Unity run を行った。誤実装 patch と実機 T3 は凍結対象外。
- 全回帰ゲート: 通過（`b14af4c94e45bb492a66d5af06912edcd733867a`）。証拠の監査との突き合わせ後、Windows / Unity 6000.6.9f1 の `pwsh tools/run-tests.ps1 -WithGraphics` を見張り経由で空 filter のまま 1 回実行。XML は total 6,152、Passed 6,085、Failed 0、Skipped 67（全て Explicit）、Inconclusive 0、root Passed。step `passed` / 0、Unity 自然終了 / 0、見張り exit 0、約 42 分 31 秒。外部実装レビューは owner の依頼・実装所見とも未着を確認した。
- Evidence: 元の実装 head の B 原証拠と統合差分を発見 C の受取側で取得・閲覧確認済み。判定 C の原証拠をローカル固定し、判定担当と監査担当がそれぞれ取得・閲覧済み。

## 8. Phase C'

- 独立レビュー: 元の実装 head `7982b6f4f5a37d330df92580380f8c77220b6295` と統合差分 `b14af4c94e45bb492a66d5af06912edcd733867a` に阻害指摘 0。発見 C と独立レビューは `claude-opus-5-5` の別セッション、所見を隔離して実施した。同系列の共通の盲点はありうる。各巡で両者の所見が揃った後に突き合わせた。
- 証拠の監査: PASS。`b14af4c94e45bb492a66d5af06912edcd733867a` の凍結 30 leaf と原記録を照合し、30 Passed、Unity 自然終了を独立確認。実装にも判定にも関わっていない `claude-opus-5-5` の新しいセッションで、所見を渡さず実施。同系列の共通の盲点はありうる。監査と判定で必須結果の差なし。B の修正前では AC6 の 2 leaf が、後続 backend 到達の検査と旧 close の `ResourcesInUse` で終了し、予定した後段 assertion まで到達した証明はない。判定 C では該当 leaf を含む全件が最終 head で Passed。Player 必須構成の実起動と旧実 Scene の回収は検証範囲外。
- blind bundle: 元の独立レビュー入力、統合差分、判定 C の原証拠は Windows ローカルの受取側で取得・閲覧確認済み。受取の機械処理で期待 package hash と収録 file を照合した。

## 9. Phase D

判定入力、最終レビュー所見、全回帰ゲートの原証拠、削除前のこの記録と取得案内を Windows ローカルで保存した。別セッションの受取側で取得・閲覧し、全回帰の原証拠と最終所見の内容を照合した。日次清掃の登録照合は `passed`、直近の job は `partial`。対象 task の Evidence 照会は成功した。恒久契約は設計 13 章と 05 章へ反映する。作業完了の記録と後始末はマージ確認後に行う。
