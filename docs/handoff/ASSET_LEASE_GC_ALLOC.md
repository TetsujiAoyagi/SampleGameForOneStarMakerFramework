# ロード済みアセットを割り当てなしで取得・返却する

## 0. メタデータ

- type: `slice`
- status: Phase A（未凍結）
- branch: `codex/asset-lease-gc-alloc`
- implementation base commit: 053813b82fe448d4e90a7ed8ba75bc559064fceb
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: `high`（共有 asset の取得識別と所有の終了に触れる）
- owner: root
- created: 2026-12-26
- expires: Phase D または置換 revision
- harvest to: Architecture 13 章「アセットの取得と返却」
- 引継ぎ票: 次は Phase A の外部計画レビュー。受け入れ条件の凍結後に実装を開始する。実装と Unity の検証証拠は未生成。

## 1. 目的と対象外

- 目的は、ゲームが既にロード済みのアセットを繰り返し借りる際に、取得・読み取り・返却で毎回 GC Alloc を出さず、PR #355 の取得ごとの返却保証を保つこと。
- 利用者は、頻繁な取得で割り当てを避けたい OSM のゲーム開発者。既存の `AssetKey` と `AssetOwner` を渡し、得られた値型ハンドルを保持する。未ロードの場合は既存ロード API を選べる。返却時の入力はそのハンドルだけ。

| 操作 | 開発時の選択 | 実行時の入力と自動導出 |
|---|---|---|
| 台帳ヒットの取得 | 既存ロードまたは値型の入口を選ぶ | key・型・寿命を渡す。管理元が取得番号を発行し、miss を `false` で返す |
| 明示返却 | 取得した変数を型付きの返却へ渡す | 通番や owner の再指定は不要 |
| 自動回収 | Scene または Bind の寿命を選ぶ | 既存の Scene 解放・GameObject 破棄通知から取得を回収する |
- [PR #355](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/355) の Unity 6000.6.9f1 EditMode では、ロード済みの同じアセットの同期取得・返却 1,024 回に対して `GC.Alloc` が 1,024 件。変更前も取得ごとに参照型ハンドルを生成していた。値型トークンの単独 CoreCLR 試作では、同じ枠を再利用しても古い値を拒否でき、型付きの 10,000 往復で 0 B、インターフェースを経由すると 40 B/回だった。
- 対象は通常の AssetKey で台帳に登録済みのアセットと四種類の owner。初回ロード、容量の拡張、キーや owner の生成、Bind の初回フック、最後の返却に伴う cache/backend 処理、async・Content Directory・Prefab 生成の割り当て保証は対象外。Prefab 生成に #355 で増えた登録オブジェクトは、下記の台帳へ統合する場合に個別生成を除けるが、Prefab 生成全体の費用は別に測る。

## 2. 意思決定と受け入れ境界

**不変条件 I1。** 複製した値型ハンドルの二重返却、同じ項目での再取得、別管理元の同一キー・同一通番、全回収や cache 再利用の後に旧ハンドルを渡しても、生存中の別取得は減らない。探索範囲は `AssetRegistry.Acquire/Release/ReleaseScope/ReleaseAllAssets` と後段の cache/backend。非同期の遅延確定の契約は既存のまま。

**不変条件 I2。** Scene と Bind の自動回収、旧 API と値型 API の混在、診断の owner 多重集合・参照数、最後の返却先と返却順、旧ハンドルの読み取り可否は #355 と同じ。型違い・未ロード・無効な asset・Content Directory の台帳項目で新規取得は増えない。生成インスタンス行と、破棄済みの Bind 対象または別 manager に通知する Bind 対象を拒否する。封鎖済み Addressables のキー拒否を保つ。

**成立条件 S1。** 温めた台帳ヒットで、取得・値の読み取り・型付き返却の管理コードが GC Alloc イベントを追加しない。App・Manual・Scene・Bind は個別に測る。初期化や容量拡張を測定区間の外に置き、成功回数と割り当て数を同時に確かめる。

| ID | 検証する条件 | 観測 |
|---|---|---|
| AC1 | I1 | 残る取得を一本保持して、複製による返却、同一行の再取得、別 manager の同じキーと通番への返却を試す。生存数と返却回数を各操作後に照合する。返却済みの値型ハンドルとその複製は、別の取得が同じ行を保持する間は同じ Value と IsValid を返し、最後の取得が終了すると無効になる |
| AC2 | I1・I2 | 旧 API と値型を同じキーで混ぜ、Scene・Bind の終了と明示返却を両順序で試す。複数キーの回収順、旧ハンドルからの読み取り、最後に backend/cache へ一度だけ引き渡すことを検証する。最初のアセット返却コールバックでは、終了する scope の取得がすべて返却済みになっていることを確かめる。その scope が最後の所有者だった別の行は既に無効で、別 scope にも所有者が残る行は読み取れる。旧リースを再度返しても外側の回収順は変わらない。二つの非同期ロードは完了源で開始と逆順に確定させ、回収順が予約番号順でなく確定順になることを測る。新入口で初めて Bind したアクティブな GameObject の実破棄は Play で別に確かめる |
| AC3 | I1・I2 | ReleaseAll と同じ backend を再利用する cache 再取得を通し、旧行の IsValid と Value、現在行の参照数、既存の診断を照合する |
| AC4 | I2 | 未ロード・resident cache にだけあるキー・型違い・無効 backend・破棄済み Object・Directory 由来・生成インスタンスのキーを拒否し、ロード、cache 取り出し、所有の増減を起こさない。破棄済み・非アクティブ・通知先が別 manager の Bind は引数エラーで、所有やフックは変わらない。Addressables 封鎖中の禁止キーは既存例外を返し、許可されたロード済みキーは取得できる |
| AC5 | S1 | 各 owner で空区間 0 件、正の対照 1,024 件、旧同期経路 1,024 件を確認し、値型ハンドルで成功した 1,024 往復は 0 件とする。試験終了後に最後の旧取得を返すまで backend 返却は 0 回 |

同期ロードを含めた値型 API や非同期・Content の費用は、必要な呼び出しを観測した後で別の検討に送る。ここでは、取得を試すだけの入口一つで成立条件を直接検証する。AC1〜5 のいずれかが破れれば NO-GO。Profiler の正の対照が成立しない実行は判定未了。

## 3. 責務マップ

配置は既存の OneStarMaker.Runtime とその EditMode テスト。asmdef と Game → Framework の依存はそのまま。

| 範囲 | 責務・寿命・検証境界 |
|---|---|
| AssetManagement 公開面（新規 `IAssetLeaseManagement`、`AssetLease<T>` の計約 70 行） | 既存の `IAssetManagement` 実装から提供する任意の能力。値型の発行と型付きの返却。ハンドルは発行時の LoadedAsset 行と通番を持つ |
| AssetManagement 本体と Content Directory partial（既存計約 650 行、約 10〜20 行増） | 既存のロードと生成の取得予約を同じ台帳へつなぐ |
| AssetManagement の取得専用 partial と AssetReleaseOnDestroy（新規約 55 行、既存約 20 行に数行増） | 台帳ヒットの入口、封鎖と型の検査、Bind フックと ReleaseOrStore の接続。既に約 500 行の本体から新入口の責務を分ける |
| AssetRegistry（既存約 240 行、約 30〜50 行増） | manager ごとの取得表、公開と内部経路に共通する登録・返却、および参照数を管理する |
| AssetAcquisition（既存約 76 行、約 0〜15 行増） | 取得表の値と順序付きの逆引きを持つ。Unity に依存せず台帳の回収順と容量を検査できる |
| Tests/AssetManagement（約 200〜280 行増） | 既存の fake backend と ProfilerRecorder を再利用。台帳、混在、拒否、割り当てを既存 EditMode の環境で検証する |

## 4. 実装計画

1. `IAssetLeaseManagement` に `TryAcquireLoaded<T>(AssetKey key, AssetOwner owner, out AssetLease<T> lease)` と型付きの `Release<T>` を置く。既存の `IAssetManagement` や `IAssetHandle<T>` を変更せず、同じ管理インスタンスが実装する。値型ハンドルからインターフェースへ変換する API は設けない。`IAssetManagement` を受け取った呼び出し元は `is IAssetLeaseManagement` で同じインスタンスの能力を取得し、miss の場合は従来のロード経路に進める。miss は `false` と default を返す。default の IsValid は false、Value と Key は null、返却は何も変更しない。
2. 入口は Unity メインスレッド用とする。通常の封鎖チェックと、台帳にある行・有効な backend・生存中の型が合う Unity オブジェクトを検査する。`IsInstance` または `IContentDirectoryToken` の行を除外し、生成インスタンスの suffix と同じ文字列から作った公開キーも拒否する。miss はロードや cache 取り出しを起こさない。Bind は対象が生きていてアクティブで、既存フックがあれば当該 manager に通知することを、miss の判定より先に確認する。違反は引数エラーとして、既存ロードへ切り替えるための miss と区別する。フックが無い場合は、通番の予約に成功してから当該 manager 向けに取り付け、取り付けに失敗したら登録を作らない。アクティブの判定には activeInHierarchy を使う。
3. manager ごとに単調増加する通番を使い、到達可能な取得だけを値型の登録として表に保持する。返却済みの使用枠は再利用し、通番は ReleaseAll 後も維持する。通番を使い切った場合は発行前に拒否する。旧ロード・生成経路も台帳への書き込み前に通番を予約する。cache の取り出しや非同期 backend の取得より先に予約して、予約失敗で token を取り残さない。予約番号の順と scope への登録順は独立とし、scope の順序は確定時に付ける。Scene/Bind の一覧は通番を取得順に持ち、削除・圧縮時に残る登録の位置を更新する。旧クラスハンドルも同じ行と通番を持つ。
4. 返却は通番と行の参照が一致する時だけ台帳を変更する。行を外す前に owner と登録の整合を確認し、参照数と所有数を更新し、外部コールバックより前に返却権を消す。scope 回収と全アセット回収は、対象アセット全体の台帳変更を終えてから、そのバッチの最初の asset/cache/backend 返却先を呼ぶ。ReleaseAll で先に行う Directory Scene token の終了処理と預かり Scene の順序は維持する。値型ハンドルの IsValid と Value は発行時の行を参照し、別の取得がその行を保持している間は従来の読み方を保つ。全返却は旧行を無効にし、同じ backend でも再取得は別の行を使う。

新たな寿命、依存や公開経路が必要になった場合は Phase A へ戻す。既存の C#、Editor 隔離、偽 null、テスト待機、path 予算の常時契約に従う。

## 5. テストとレビュー計画

- T1 起点は #355 の AssetManagement、Content Directory、Scene 添付 asset の既存テストと新しい `AssetLeaseTests`、`AssetLeaseBindPlayTests`。台帳の現行テストを移し、逆引きの圧縮と位置更新、操作列の独立モデル、既存の公開経路によるアサーションを維持する。番号上限近くの台帳を単体で固定し、旧ロードを含めて backend・cache・Bind フックに手を付ける前に発行が拒否されることも検査する。
- 判定対象は `OneStarMaker.Tests.AssetManagement.AssetLeaseTests` の `CopiedAndForeignLeasesDoNotReleaseAnotherAcquisition`（AC1）、`MixedHandlesCloseInScopeOrder`（AC2）、`OldLeaseStaysInvalidAfterCacheReuseAndReleaseAll`（AC3）、`RejectedHitsDoNotAcquireOrLoad`（AC4）、`WarmedHitsAllocateNothing`（AC5、owner ごとのケース）。
- 検出用の誤実装は、行の照合を除いて別 manager の通番で解放する（AC1）、scope を予約番号順に回収する（AC2）、cache 再取得で旧行を再有効化する（AC3）、Content 行を通す（AC4）、値型発行を一度ボックス化して保持する（AC5）。対応する判定テストを一件ずつ失敗させる。AC4 の Directory 対照は封鎖前に実際の正規化キーを渡す。生成インスタンス、実際に破棄済みの Object と Bind、resident cache にだけあるキーをそれぞれ作る。
- Unity 6000.6.9f1、描画あり EditMode。#355 の `SyncHitAllocatesOneHandle` と同じ ProfilerRecorder の設定で、同じスレッド・同じフレームの `GC.Alloc` イベントを数える。キー・owner・Bind の既存フックと台帳容量を温め、各区間 1,024 回。空ループ、1 個・2 個の既知割り当て、旧同期 App、新規の順で同じ環境で測定する。区間内で新規取得の成功回数と期待した Value の参照同一性の回数を数え、アサーション、残存所有と backend load/return の照合、ログは区間外で行う。
- AC2 の実破棄には Editor 側の `OneStarMaker.Tests.Editor.Build.AssetLeaseBindPlayTests.FirstLeaseInstallsDestroyRelease` を同じ限定 run に含める。既存 fixture の `EnterPlayMode(false)` と `ExitPlayMode` を使い、Play の RuntimeMode 設定を終了時に復元する。Editor 側にある fake を使い、Editor から通常テスト asmdef への参照を加えない。新 fixture の混在実行、Game bootstrap を含む設定、失敗時の ExitPlayMode と復元は未確認。外部計画レビューまでに、混在 run と分ける必要があるかを確認し、凍結前に run と担当を固定する。T0 は `git diff --check`、契約監査、文書監査。Player 実機や人間の目視は対象外。Unity ゲートはリポジトリの見張りと停止規則に従う。全回帰はレビュー・証拠監査の後、最終 head で描画ありの空 filter を一回実行する。
- A0/A1 は OpenAI GPT-6。C' は設計・実装・判定に未関与の別セッションへ固定入力を渡す。

### 5.1 A2 の独立レビューと A3 の採否

- 目的は原文の SHA-256 `469B34E51796971DF5D10EE2EDA4EE57E9BA29CD72336D9E6D9A4514F8806560` を別セッションが確認。通常の miss を戻り値で明示する指摘を採用。
- 固定 base `0e9dc0f2e3e7d1f23d517e08a5c0f6942e7a11d4` と初稿 SHA-256 `09E532F22EF6F922AE2ACEEBECE90DE889F8C58AF2D7C86AEB3F4C91FE8043B4` を、構造・寿命と契約・テストの別セッションがそれぞれ確認。代替構成の担当は A0 のみを参照し、公開ハンドルの再利用、世代付きの内部枠、再利用しない番号による台帳を比較した。
- 生成インスタンスとのキー衝突、Bind の通知先と無効化、返却コールバック前の台帳変更、型付き実測の対照、予約番号の枯渇時の資源を計画に反映した。両担当が修正差分 SHA-256 `1CF6C47B4178912B0557D3DF87EB11910D7DD821833DABCD221E1163C530CE56` を確認した。Scene token の終了とアセット返却の順序を明記し、Play 経路の未確認箇所を §5 に記録した。
- 起草・レビューは OpenAI GPT-6 の別セッション。同系列に共通する見落としはあり得る。外部レビューと A3 凍結は未実施。