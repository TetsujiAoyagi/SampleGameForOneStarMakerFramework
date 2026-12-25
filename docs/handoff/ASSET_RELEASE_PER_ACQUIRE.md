# アセットの取得を一度だけ解放する（#330）

## 0. メタデータ

- type: `slice`
- status: B 完了（revision 1、凍結済み）
- branch: `claude/asset-release-per-acquire`（base は develop）
- implementation base commit: 5249e79ec44a696f792715bf833c4345dd6f2bb2
- implementation head commit: この票を含む commit
- A3 凍結記録: 2026-12-25、owner の各計画の Phase A・B 実施指示により revision 1（計画 62793c857ba60fa06bd4f320d38aa44adef8ace0）を凍結。§5 の限定経路・対象集合を含む。
- risk: `high`（共有資源の所有と寿命、全ロード経路に影響）
- owner: root
- created: 2026-12-25
- expires: 本件の Phase D または置換 revision
- harvest to: `unity/Assets/Docs/Architecture/13-resource-system.md` の IAssetManagement と解放手順
- A・B 担当の凍結原本・実装と検査の原本はローカルに保持。Artifact Storage 上の A・B snapshot は未保存、C への取得案内は引渡し未完了。判定 C から D への evidence bundle、所見を除く配布担当から C′ への blind bundle は未生成。
- Workflow の開始は store-not-migrated。環境復旧後に同一 task の開始と証拠保存・引渡しを確認する。
- 引継ぎ票: 次は実装の公開後、前巡の担当が bc912c85 からの修正差分を確認する。発見 C は §0〜§8、独立レビューには同じ実装の完全差分・凍結条件と T0・T1 の記録だけを分離して渡す。読み取りのみ。C′ へ他の所見と PR は渡さない。阻害は B へ戻し、両レビューの収束まで判定 C を始めない。取得案内は保存環境の復旧後に A・B 担当から引き渡す。

## 1. 目的と対象外

- 目的: 同じアセットを何度取得しても、一つの取得を早く返す操作や重複した返却で別の取得を失わず、最後の取得が終わるまで利用を続けられるようにする。
- 利用者: OSM でアセットを読み、ハンドルで個別に返すか、Scene の退場、GameObject の破棄、アプリの終了に回収を任せるゲーム開発者。

### 1.1 A0 の入力

**問い。** 確定済みの取得を明示解放と寿命の終わりがどちらの順で回収しても、各取得を一度だけ減らせるか。次に進む最低条件は、残りの取得の利用・所有者・参照数が各操作後に一致し、最後の分で初めて一度だけ返却先へ渡ること。新しい利用者入力と公開 API は不要。

**根拠。** [#330](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/330)、`8fc51576` の OSM_COMPARATIVE_REVIEW §4 A、`438bb473` の OSM_LEDGER_GUARANTEES §4.1。調査時の `f33be9c4` と本 base で Runtime/AssetManagement と Tests/AssetManagement に差分なし。

- `Internal/AssetRegistry.cs` の Acquire は owner を重複込みで追加し、Scene と Bind の逆引きに key を積む。Release は owner が外れなくても減算し、逆引きは残す。App と Title が K を取得 → Title を明示で返す → ReleaseScene で App 分が消える。Bind を明示で返す → Manual が同じ K を取る → 破棄通知でも後発分が消える。
- `AssetManagement.cs` の Release は内部 handle から key と owner の値だけを使う。Manual を返す → 同値で再取得 → 古い handle を返すと再取得分が消える。同値の二本が同じ項目を共有したままでも生じる。過去の各 20,000 列の台帳検査では通常 0、早期返却 592、二重返却 3,041、両方 2,879 列が違反。owner が無ければ減算しない案でも後二者で 459、553 列が違反した。
- 既存の `AssetOwnerLookupTests` は App・Scene の明示返却と同じ owner の部分解放を要求する。IAssetManagement の Manual だけを挙げたコメントを補う。GetOwners は取得本数分、GetOwnedAssets は元の key ごとに一件、CaptureRetention は所有数と参照数の不整合も検出する。これらと cache 経由の再取得・instance の直接返却を保つ。
- 先行の .NET 代替実験では既存期待の写し 22 件が通ったまま追加 10 件が現行で失敗。取得ごとの登録を用いた試作では 10 件とも通過。Unity の破棄通知や native の証明には使わない。本稿で Unity は未実行。

**制約と対象外。** Game → Framework、既存 asmdef、IAssetManagement と AssetOwner の四つの寿命を維持する。メインスレッドで確定した取得と、実際に届いた解放・破棄通知を扱う。I/O の待ち中に失効した Bind は ASSET_LATE_LOAD_COMMIT（#335）、ReleaseAll をまたぐ Scene 登録は SCENE_LATE_LOAD（#338）に分ける。共有ロードの取消・完了順と未登録 token の処分も #335 の調査入力とする。SceneDirector の閉鎖、複数 manager が同じ GameObject に通知を付ける方式、終了通知の不達、backend が投げた後の回復方針、cache の容量政策には手を入れない。未決事項はなし。

### 1.2 利用者の入力

| UC | 利用者が開発時に宣言し、実行時に渡すものと理由 | 既定・自動導出 |
|---|---|---|
| 取得 | 欲しい対象と型を key・型引数、Content なら論理 key・表現で指定。寿命に合う owner を選び、必要時だけ取消 token を渡す | 同期取得は既定の App、取消なしが既定。共有先・取得の区別・回数は内部で決まる |
| 早期返却・Manual の終了 | 返したい取得の handle だけを Release へ渡す | owner や取得番号の再指定なし。自動回収済みも判別する |
| 自動回収・生成 | Scene は identity、Bind は対象を所有宣言時に渡す。生成時は prefab と必要なら配置を指定 | SceneDirector がアンロード後に ReleaseScene、破棄通知は対象 ID、生成物は自身を Bind、終了処理は ReleaseAll を使う。重複を呼び手で記憶しない |

目的・利用者の改稿なし。新しい入力なし。

## 2. 意思決定と受け入れ境界

### 2.1 進める最低条件

| ID | 観測する主張 | 崩しうる既存経路と探索範囲 |
|---|---|---|
| I1 | 返していない取得の本数・owner・有効な参照先を他の返却で失わない。過去や他の台帳の取得で現在の項目を変えない | ReleaseKey、owner の値による除去、Scene・Bind 逆引き、ReleaseAllAssets のクリア、同じ key で再生成した項目。同じ項目のまま Scene 名を再利用する順も含む |
| I2 | 生存中の項目を cache・backend へ渡さず、確定した同じ項目を二度渡さない | 通常・同期・Content の台帳 hit、cache hit、初回取得、ReleaseOrStore、ReleaseBackend、cache の eviction と Clear、instance 用 suffix、停止時の直接返却 |
| I3 | 解放済みの取得を scope が保持し続けず、長い scope の逆引きが操作総数に比例して伸びない。通常の handle 発行に別の登録 object を足さない | TrackOwner が明示解放後も key を残す経路、登録を別 object に分けるときの割り当て。現行の逆引きは一つの Scene で取得・返却 10,000 回後も 10,000 件 |
| S1 | 明示・自動の先着で一件を回収し、最後の一件で一回だけ既定の返却先へ渡す。正常な再取得と owner 診断が続く | 各 API と台帳の単体検査、既存の共有・キャッシュ・終了テストで確認 |

探索は AssetManagement の全 Acquire 呼び出し、明示・自動解放、保持数と診断、既存 fixture、cache の出入口まで。実 Unity のコールバック配送、実配信、破棄後の native メモリ量は未確認。返却回数は管理境界で測る。

### 2.2 受け入れ条件

各操作後に、別に記録した生きた取得に対して GetOwners の多重集合、GetOwnedAssets の重複除去、残る handle の IsValid と同一 Value、台帳の項目数、CaptureRetention の所有数と RefCountMismatches=0、返却先の回数を該当する境界で照合する。消えた行は不整合数に現れないため、これだけで判定しない。特記のない順は同じ key、cache なし。共有中に早期返却した側にも値が見えること、最後の取得の終了時点と cache 再取得後に以前の handle で IsValid が偽・Value が null になることも AC1・AC4 で確かめる。検証名は §5。

| ID | 条件 | 成立例・失敗の検出 |
|---|---|---|
| AC1 | I1・I2・S1 | App と Title → Title を明示返却 → ReleaseScene。App は同じ値で有効、返却 0、最後に App を返し 1。逆順では自動回収後に同じ Title で再取得し、古い handle を返しても App と新 Title の二本を保つ |
| AC2 | I1・I2・S1 | Bind を返し Manual が再取得。元の対象の破棄通知で追加返却 0。別の列では同じ Bind を二本と App で共有し一部を返し、通知を二度、残った古い handle も返す。App の終了時だけ一回返す |
| AC3 | I1・I2・S1 | 同じ Manual 二本の片方を二度返す。生きた一本の終了で初めて一回返す。再取得後に旧 handle を返しても変化なし。App の同期・非同期混在でも試す。別 manager が受け取った内部 handle は双方を変えない。null は ArgumentNullException、外部実装は ArgumentException |
| AC4 | I1・I2・S1 | ReleaseAll で共有項目を一回返し、再度の ReleaseAll は追加なし。保持した旧 LoadedAsset の RefCount 0 と Owners が空であることを直接確認。返却後も有効な backend の対照で旧 handle の IsValid が false、Value が null と確認する。同じ manager で新たに確定した同値の取得に旧 handle が効かない。cache ありでは最後の一件でだけ格納、再取得で同じ backend を再利用、旧 handle で再格納せず最終 Clear で一回だけ返す |
| AC5 | I1・I2・S1 | Content の最初のロードを保留し二人目を gate で待たせる。成功後に一方を二度返し scope も閉じる。後者の終了前は返却 0、終了後は directory へ一回。cache ありでは再取得・型不一致時の処分・close での返却を区別する。失敗・取消で Acquire を増やさない |
| AC6 | I1・I2・S1 | 同じ scope で複数 key と同じ key を混ぜて中間の登録だけ明示返却。残りを取得順で回収し最後の分だけ返す。instance は元 prefab の診断を保ち、通知で cache を経ず一回返す。未 unload の Scene での ReleaseScene 拒否は所有を変えない |
| AC7 | I3・S1 | 長寿命の Scene と Bind を各一つ残し、同じ scope で 10,000 回取得・明示返却。逆引きに閉じた登録なし、使用枠数は §4 の上限内。温めた同期の共有取得・解放では一回につき登録を兼ねる handle 一個分だけを割り当てる |

### 2.3 判断と分割

明示返却・scope 回収・再取得・診断は同じ取得の終わりを判定するため同時に変える。未確定の読み込みは §1.1 の二件へ分割する。#343 の供給、#344 の Director 観測、#348 の中核評価に直接変更なし。#345 の計画は同じ ContentDirectory partial の Scene ロードを触る。統合時は Asset 側の差分と分け、gate・観測を再点検する。

判定 C は I1〜I3 と S1 を AC1〜7 と §5 の必須証拠で確かめ、反証がなければ GO として本件の調査を終える。条件違反は NO-GO、欠測・基盤不成立は判定完了にしない。違反条件と一次証拠、実行時なら順序を記録する。その他は後続の入力へ送る。A3 後の例外承認・決定記録・未決事項はなし。

## 3. 責務マップ

起点は `unity/Assets/OneStarMaker/`。R は `Scripts/Runtime/AssetManagement/`、T は `Tests/AssetManagement/`。Runtime は OneStarMaker.Runtime の既存 namespace、T は OneStarMaker.Tests、Editor の既存試験だけ OneStarMaker.Tests.Editor。配置と依存方向を維持し、公開署名は変えない。行数は base の行数と増減の概算。

| ファイル | 行数・増減 | 責務・所有・検証境界 |
|---|---|---|
| R/Internal/AssetRegistry.cs | 252、+65 | 各 manager の唯一の台帳。取得と項目の対応、閉鎖と最後の分の引き渡しを決める。backend 呼び出しなし。単体で照合 |
| R/Internal/AssetAcquisition.cs（新規） | 0、+90 | 同じ Internal に登録と scope の順序付き一覧を置く。登録は取得一回、一覧は Scene または Bind 一回。台帳の内部データ構造に限り、Unity の I/O を持たない |
| R/AssetManagement.cs | 507、±15 | 既存の API と backend・cache の仲介。取得を発行する private helper と typed handle、Release の接続だけを替える。Scene 管理等は既存責務。500 行超のため台帳の判断をここへ足さず、新しい一覧を分離する |
| R/AssetManagement.ContentDirectory.cs | 181、±5 | directory の gate 内で型検査後に同じ発行経路を使う。token の所有は既存 session。保留できる fake で検査 |
| R/Abstractions/IAssetHandle.cs、R/IAssetManagement.cs | 39、−10 / 75、+5 | owner 値を返す内部契約を取得そのものに置換。公開面には明示返却の対象と有効性をコメントで明記 |
| T/AssetRetentionTests.cs | 290、+4 | 台帳を直接呼ぶ既存試験を移行。集計と不一致の検出は維持 |
| T/AssetAcquisitionTests.cs（新規） | 0、+180 | 取得と逆引き、繰り返し、割り当てを個別に検査。台帳には Unity I/O 不要のダミーを渡す |
| T/AssetReleaseTests.cs（新規） | 0、+260 | 各 test だけの manager と FakeAssetBackend、cache を使い公開 API と通知口を検査。Unity Object は各 test で片付ける |
| Tests/Editor/Build/ContentDirectorySessionTests.cs | 881、+85 | 同じ private FakeDirectoryPort と Texture2D の所有・終了を共用。既存 500 行超だが同じ port 経由の契約のみを足し、新しい session や共通 fixture は作らない |

新規 .cs の .meta も同じ場所に置く。取得と scope の一覧は一つのアルゴリズムで、本数・順序だけを管理する。同じ登録を使用する単体試験と公開経路の試験は依存が異なるため分けた。

## 4. 実装計画

1. **登録を一度だけ結ぶ。** 内部の `AssetAcquisition` は不変の Owner、初回だけ設定する LoadedAsset、閉じた印、scope 内の位置（未所属は −1）を持つ。private な AssetHandle&lt;T&gt; がこれを継承する。今の IOwnedAssetHandle と key・owner 指定の ReleaseKey / Registry.Release を置換し、古い解放経路を残さない。台帳の Acquire は新しい登録を受け、再使用は変更前に拒否。初回で RefCount=1、共有なら +1、Owners に一件追加。既存の 6 引数 Acquire は instance と直接試験用に一件の内部登録を生成し、同じ処理を通して LoadedAsset を返す。AssetRetentionTests の SamplerSkipsOffAndStopsOnDispose は初回の a・b だけ登録を受ける版で記録し、従来どおり b → a の順でその二件を返す。意図的な RefCount の破損を検出する試験は維持する。
2. **順序を保つ逆引き。** Scene identity と GameObject ID ごとに内部の一覧を持つ。App と Manual に一覧を作らない。追加時に末尾位置を登録へ記録。明示解放では位置と登録の同一性を検査してその枠を null にし、位置を戻し、生存数を減らす。使用枠数（List.Count）が生存数の二倍を超えたら生存分を前へ順番に詰め、位置を書き直し末尾を落とす。生存 0 なら Count=0。空の一覧の容量は scope 終了まで再利用し、終了時に辞書から外す。履歴や閉じた登録を保持しない。scope 終了は一覧を取り外して生存分を一巡し、途中で詰め直さない。末尾交換による残りの返却順の変更は cache の追い出しに影響するため避ける。Owners は既存の重複を許す一覧で、値の除去の費用は残る。
3. **共通の解放判定。** 登録が未結合・閉鎖済み、または key に対応する現在の LoadedAsset と登録先が同一参照でなければ何もしない。別 manager の内部 handle も相手側の印を立てない。登録と項目は純 managed。明示と scope 終了が同じ閉鎖処理で印を立て、owner 一件と参照一件を対で減らす。owner 不在なら減算せず内部の不整合として検出する。0 で項目を外したときだけ外側へ渡す。先に台帳の変更を終え、外側から既存の ReleaseOrStore へ渡す。返却先が例外を投げても同じ handle の再解放で他の取得を消費しない。
4. **終了と有効性。** ReleaseAllAssets は列挙した各項目を一度だけ返却し、台帳と逆引きを空にする。項目の RefCount を 0 にし Owners を空にして、backend の IsValid が true のままの fake でも旧項目の有効性は戻らない。個々の解放権は登録先の不一致でも失効する。通常の IsValid は従来の「共有項目に参照があり backend が有効」を保つ。早期返却した handle にも共有中は値が見えるが、再度返せない。最後の返却後は旧 handle の Value は null、同じ backend を cache から再取得しても旧項目を再利用しない。この読み方を XML コメントに含める。
5. **発行経路。** LoadAssetAsync、LoadAppAssetSync、LoadContentAssetAsync の登録済み・cache・新しい backend の全分岐から同じ発行 helper へ渡す。成功した一回ごとに登録を兼ねる handle を一個作る。Bind の破棄通知の取り付け位置、封鎖の先行判定、await と in-flight の分担、Content の gate と finally、cache の型不一致時だけの token 返却は維持する。InstantiateAsync と InstantiateContentAsync は handle を公開しないので内部登録一個の増加を許す。instance の辞書 key と診断用 SourceKey の区別を保つ。
6. **費用。** 先行の CoreCLR 代替実験では共有中の同期一往復は現行 56 B、取得に印と位置を持つ試作 64 B。instance の台帳操作では 440 → 504 B。逆引きの削除は試作の末尾交換から手順 2 に替える。数値は Unity 上の予算でも本案の実測でもない。AC7 は Unity の同一環境で割当イベント数と保持を検査する。

**実装制約。** Unity 6000.6.9f1。編集する .cs は先頭に `#nullable enable`、record 不使用、UnityEngine.Object の生存は `== null` / `!= null`。編集対象の InstantiateAsync の instance 取得に残る `??` もローカル変数の偽 null 検査に合わせる。公開 ILogger&lt;T&gt;、asmdef、Game → Framework、一元配線、Editor 隔離、SceneState と状態変更の所有、Update の順・例外隔離を維持。path は tools/path-budget.json。テストに Task.Delay・Thread.Sleep を使わない。未参照だけを理由に削除しない。計画外の寿命・公開 API・状態・依存、返却失敗時の新契約が必要なら A に戻し、原因不明なら該当条件だけ調査する。

## 5. テストとレビュー計画

**T0 と発見用 T1。** `git diff --check`、`pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`。B の起点 filter は `AssetManagement|SceneBaseAttachedAssetTests|SceneDirectorSceneScopedAssetLoadTests|ContentDirectorySessionTests|ContentRequestLoaderTests|AttachedAssetDirectory|SeasonMajorEventPlayTests|LocalVfxEventPlayTests`。差し戻しでは変更 member の参照検索から影響範囲を足す。B の限定実行は A3 でこの経路を凍結した場合のみ。発見 C と別の独立レビューは同じ実装 head を先に読む。

**判定 C の必須 T1。** 下表の新規と既存を同じ GO 候補 head で一回流す。行の完全名は各欄の接頭辞にクラス名と method 名を連結する。A は `OneStarMaker.Tests.AssetManagement.`、E は `OneStarMaker.Tests.Editor.Build.`、S は `OneStarMaker.Tests.SceneSystem.`。filter は `AssetAcquisitionTests|AssetReleaseTests|AssetManagementTests|AssetOwnerLookupTests|AssetRetentionTests|SealedAssetBackendTests|AssetManagementCacheTests|ContentDirectorySessionTests|SceneBaseAttachedAssetTests`。

| AC | 新規の必須 test | 既存の必須 test |
|---|---|---|
| 1 | A `AssetReleaseTests.SceneEndKeepsAppAndLaterScene` | A `AssetOwnerLookupTests.ReleaseHandle_NonManualOwner_RemovesThatOwner`、S `SceneBaseAttachedAssetTests.SharedAsset_ReleasingOneSeason_KeepsTheOtherHandleValid` |
| 2 | A `AssetReleaseTests.BindEndKeepsOtherAcquisitions` | A `AssetOwnerLookupTests.GameObjectOwner_GetOwnersAndDestroyRelease` |
| 3 | A `AssetReleaseTests.ReplayKeepsSameOwner`、A `AssetReleaseTests.ForeignAndInvalidHandles` | A `AssetOwnerLookupTests.ReleaseHandle_AppSyncLoad_RemovesAppOwner`、A `SealedAssetBackendTests.PublicSurface_AfterSeal_RejectsAcquisition_AndAllowsReleaseOfEarlierHandles` |
| 4 | A `AssetReleaseTests.ReleaseAllAndCacheReuse` | A `AssetManagementCacheTests.ReleaseAll_ReleasesCachedAssetsViaClear`、A `AssetManagementTests.Scene_ReleaseAll_SkipsBackendUnload_AndReleasesAssets` |
| 5 | E `ContentDirectorySessionTests.ReplayKeepsWaitingCallerAndCache`、E `ContentDirectorySessionTests.FailedLoadDoesNotAcquire` | E `ContentDirectorySessionTests.ConcurrentCallers_ShareOneAssetAndOneSceneToken`、E `ContentDirectorySessionTests.ResidentCache_ReleasesDirectoryTokenAtClose` |
| 6 | A `AssetAcquisitionTests.MixedKeysCloseInOrder`、A `AssetAcquisitionTests.GeneratedSequencesMatchLiveAcquisitions` | A `AssetManagementCacheTests.InstantiateAsync_ReleasesImmediatelyWithoutCaching`、A `AssetOwnerLookupTests.InstantiatedAsset_GetOwnedAssets_ReturnsSourcePrefabKey`、A `AssetManagementTests.Scene_ReleaseScene_WhileStillLoaded_Throws`、A `AssetRetentionTests.SnapshotCountsSharedAndReleasedOwners`、A `AssetRetentionTests.SamplerSkipsOffAndStopsOnDispose` |
| 7 | A `AssetAcquisitionTests.ScopeStorageTracksLiveCount`、A `AssetAcquisitionTests.SyncHitAllocatesOneHandle` | 上の保持数試験も使う |

- 台帳単体で操作ごとに検査する。独立のモデルは通し番号・key・owner・生存だけを持つ。固定 seed 20261223、二つの key、四種の owner、取得・古い番号を含む明示解放・Scene 終了・Bind 終了・全終了を各 32 手、256 列。終了後も番号を再利用しない。各 key の有無・RefCount・所有者と返却項目を照合し、失敗時に列と操作順を出す。先行実験の再現本数は合否に使わない。
- AC1 と AC3 の公開 API で書ける経路は新型を導入する前に旧挙動の赤を取る。AC4 は返却だけで無効になる既存 FakeAssetBackend に依存せず、旧項目の直接検査と常に有効な backend の組を使う。
- AC2 は実 GameObject の Bind と ID を使い、既存 EditMode と同じ NotifyGameObjectDestroyed を直接呼ぶ。DestroyImmediate だけで通知が届くと仮定しない。AC5 は既存 FakeDirectoryPort、成功・失敗ごとに新しい完了源を使い、ロード保留中は登録 0、二人目が未完了、発行 1 を確認。片方を Scene、片方を Manual にする。型違いの台帳 hit は他の取得を保つ。cache の型違いは取り出した一件だけを directory へ返す。失敗は backend の例外と gate 待ちの取消を分ける。後者は先頭だけ成功する。管理側の cleanup と Unity Object の破棄は finally に置く。
- AC7 は内部一覧の使用枠数・生存数・位置を単体で確認する。同期は App の同一 key を一本保持し、同じ key と owner を使う取得・明示返却を128回温める。`ScriptUpdateElementTests` と同じく Unity の ProfilerRecorder を Internal の GC.Alloc、容量1、SumAllSamplesInFrame と CollectOnlyOnCurrentThread で使う。Valid を確認し、同一 thread・同一 frame で区間ごとに Start、finally で Stop、`recorder.Count == 0 ? 0L : recorder.GetSample(0).Count` を読み Reset する。測るのは割当イベント数で、byte 数を推定しない。
- 各区間1,024回。空ループ0件、既知の `new byte[4096]` を1個ずつ生成して GC.KeepAlive する対照で1,024件、同じ生成に既知の byte 配列1個ずつを追加する対照で2,048件を必須とする。同期 hit と返却の反復は1,024件。各区間の外で件数と取得・返却回数を報告し、assert、ログ、初回確保、await を区間に入れない。型と逆引きの照合でも登録と handle が同一 object であることを調べる。対照が通らない、観測できない場合は判定未了として止め、A に戻す。

**誤実装の検出。** 判定 C が一つずつ製品だけに当て、各行の完全名（上表と同じ接頭辞）を filter に使う。正常版が通り、当該 assert が意図した理由で落ちること。compile error、別の失敗や欠測では代替しない。

| patch | AC | 一つの誤り | 名指しの test と検出点 |
|---|---|---|---|
| M1 | 1 | Scene 終了時に生存登録を一件飛ばす | A `AssetReleaseTests.SceneEndKeepsAppAndLaterScene` の自動回収直後、再取得前にも Title が残る |
| M2 | 2 | Bind の終了で最後の生存登録を飛ばす | A `AssetReleaseTests.BindEndKeepsOtherAcquisitions` の通知直後に Bind が残る |
| M3 | 3 | Manual の明示返却で閉鎖印を無視する | A `AssetReleaseTests.ReplayKeepsSameOwner` の二本目が消える |
| M4 | 3 | 別の台帳から受け取った取得で、同じ key の現在の項目を閉じる | A `AssetReleaseTests.ForeignAndInvalidHandles` で別 manager の生存分が減る |
| M5 | 4 | 参照が一件残る時点で cache に渡す | A `AssetReleaseTests.ReleaseAllAndCacheReuse` の CacheEntries が早く増える |
| M6 | 5 | Content の台帳 hit で最初の owner を後続にも使う | E `ContentDirectorySessionTests.ReplayKeepsWaitingCallerAndCache` で二人目の Manual がない |
| M7 | 7 | 枠を詰めた後の位置更新を省く | A `AssetAcquisitionTests.ScopeStorageTracksLiveCount` で移動した生存登録の位置が合わない |

AC6 の未 unload の拒否は SceneEndKeepsAppAndLaterScene にも Scene と所有アセットを同時に持つ対照を入れ、拒否直後の owner と handle も見る。AC6 の複数 key は途中と先頭を明示解放して詰め直しを起こし、残る三つ以上の key の返却順を照合する。AC7 は同じ順で各位置も読む。

**実行と停止。** ローカル Windows、指定版、対象 checkout の Editor を閉じて実行。リポジトリの `pwsh tools/run-tests.ps1 -WithGraphics -Filter '<上記の式>'` を使う。見張り経由なら `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -WithGraphics -Filter '<上記の式>' -OutputRoot '<各回別の空の出力先>'` のみを起動する。開始前に osm-unity-editor と Harness README の既知 native stall の停止規則を読む。自然終了、今回の step.json が passed・exitCode 0、XML root Passed、1 件以上、failed・Inconclusive 0、表の各 leaf が存在し Passed を照合。見張りの exit 0 だけでは判定しない。patch は自然終了と期待した失敗を step・XML・log で照合。未終了、強制終了、見張り異常、コンパイル失敗は限定 run の証拠にしない。人間所有の Unity は止めず、同じ終了 stall の調査を反復しない。

- 版・filter・原 XML・log・step・終了記録・各 patch の差分を保全。判定担当と実装担当を分ける。C' へは固定 base/head、完全 diff、所見を除いた凍結条件、原証拠だけを分離して渡す。検証後に head が動けば flow.md の累積差分と patch ごとの再利用条件を適用する。
- 操作・目視、未知の操作経路、高コスト証拠、追加の照合 script、判定用実機、人間の観察はなし。既存の EditMode 経路で管理境界を測れる。実装後の動作確認は対象なし。
- 全回帰ゲートの適用除外なし。GO、証拠監査、依頼した外部実装レビュー、所見突合後に検証側が最終 head で `pwsh tools/run-tests.ps1 -WithGraphics`（空 filter、Inconclusive 0）を一回。flow.md に従い判定 C の証拠と分離する。
- A0/A1 起草は OpenAI GPT-6（Codex）。C' は未関与の新規 session を残す。同じ系列では共通の見落としがあり得る。実績は各工程で記入する。

### 5.1 A2 の独立レビューと A3 の採否

- A3 統合担当は OpenAI GPT-6（Codex）。A2 は観点ごとに別の新規セッションで実施。互いの所見は回答の記録まで隔離した。同系列のため共通の見落としはあり得る。
- 目的レビュー（OpenAI GPT-6）は目的と利用者の原文のみ。SHA-256 `0950F271460A43EAF52ADAF3221D10A0B62DEF69B5507AF2C643E084B0B0F371`。
- 構造・責務・寿命・検証経路（OpenAI GPT-6）と別担当の契約・検査レビュー（OpenAI GPT-6）は §0 の固定 base の clean detached checkout と A1 全文の固定 copy。SHA-256 `C2248B3EE9ED06171E8DD7852402EEEAC56568D4C5472E83C2C4E9DB23CB66E8`。
- 代替構成（OpenAI GPT-6）は同じ固定 base と A0 限定の原文。限定 copy の SHA-256 `9FA5F8A347D7AC558D5ED43A42AD41F893DA8D9708B89025D6A400AB161F3A8E`。A1 を渡していない。
- 目的レビューの、同一 owner の複数回取得、古い handle と再取得の分離、最後の返却だけで解放する条件を採用。利用者に回数や返却順の管理を求めない。
- 代替案の取得ごとの同一性を typed handle と逆引きで共有する構成を採用。owner 値だけで解放する案は同値の新しい取得を区別できないため不採用。
- 構造・契約の両レビューの反例を採用。AC4 は backend 自体の失効で隠れる旧項目を検査する。M1 は印だけを外しても位置の照合で止まり得るため、生存分を飛ばす誤りに変更。割当量の正の対照、先頭と途中を外す順の検査も明示した。
- 目的と利用者の変更なし。外部計画レビューは下記。凍結は §0 に記録した。

- Draft PR #355 外部計画レビュー1巡目（OpenAI GPT-6、起草・A2 と別の新規セッション）。同系列のため共通の見落としは残る。固定 head `5a9b4fea8f8a1bfe8a911201a217309e2b2261cd` と base の実装を静的に照合。同版 Editor Mono で既知の割当にも0を返した byte カウンターへの依存を指摘され、採用した（STREAMING_CURRENT_SPEC の S-9-2-byte の記録）。一回一個の条件を保ち、既存の GC.Alloc イベント数と正負の対照で検査する。目的・利用者は不変。
- A2 検証担当（OpenAI GPT-6）が修正差分を再確認。空サンプルの扱いを明記し、非公開型の生成や reflection による測定汚染を避けるため個数既知の配列で対照を取る。ここでの保証は1取得1個であり、サイズの比較はしない。取得経路の構造と寿命は不変。

## 6. Phase B 実装結果

- 実装・検査担当は OpenAI GPT-6（Codex）、対象は §0 の implementation head。同期・非同期・Content の各取得でハンドル自体を台帳に登録し、明示返却と Scene・Bind の終了で同じ登録を閉じる。登録時の項目と現在の項目を照合し、別の台帳や再取得への誤返却を防ぐ。一括返却は旧項目の参照数と所有者を消す。
- 順序を保って空き枠を詰める一覧を Internal に分離した。新規項目を登録する前に取得の再使用を検出するため、旧 AddAsset の生成・挿入を Acquire に移した。逆引きがハンドル自身を指すことを確認するため、既存のテスト用プロパティの隣に internal メソッドを追加した。公開署名と依存は不変。Content の成功・失敗・取消と cache の検査は、既存のテストクラス内で FakeDirectoryPort と token 型を再利用する。
- §5 の起点 filter を指定し、Unity 6000.6.9f1 の EditMode を見張り経由で -WithGraphics 付きで実行。修正前は 144 件中 141 成功、追加した Scene 終了・同一 owner の二重返却・別 manager の返却の 3 件だけで生存するはずの所有者が消えた（step failed、exit 1、Unity は自然終了 2）。修正後は 154 件すべて成功、失敗・skip・Inconclusive は 0。step passed・exit 0、XML root Passed、Unity は自然終了 0。表の 25 件すべてを XML で確認した。同期 1,024 往復の GC.Alloc は 1,024 件、空・配列一個・二個の対照は 0・1,024・2,048 件。
- B 適応（I2・AC4）。キャッシュの返却先から同じ管理インスタンスの ReleaseAll に再入すると、処理中の項目がまだ辞書に残り、二度返される。AssetResidentCache.Clear は非空時だけ対象を配列に退避し、辞書・常駐量・アクセス履歴を消してから元の列挙順で返す。取得時の割り当て、所有者、返却先、公開署名は不変。
- 同じ起点 filter に含まれる AssetReleaseTests.ReentrantReleaseAllReturnsEachCachedAssetOnce で確認。修正前は 155 件中この 1 件だけが失敗し、再入時に 2 件が残り、先頭を 2 回返して列挙で例外が発生した。修正後の初回は XML 完成後に Unity の終了が停滞し、見張りが停止したため証拠から除外した。終了記録も含めて原本を保全。同条件で限定検査を再取得し、同じ 155 件がすべて成功した（step passed・exit 0、XML root Passed、Unity は自然終了 0）。最初の返却時点の残存は 0 件、各項目の返却は順に 1 回ずつ。
- git diff --check、契約監査、文書監査は通過。文書監査の警告 6 件はいずれも他の既存 HANDOFF。動作確認は対象なし。修正差分の確認、判定 C と誤実装の検出、証拠監査、全回帰は未実施。原 XML・ログ・終了記録は B 担当が保持し、保存・引渡しは §0 のとおり未完了。

### 動作確認

対象なし。Unity の限定 run は §5 のテストに含める。

## 7. Phase C

発見・判定とも未実施。構造、阻害・移送、実行・証拠、未確認、再利用、担当とモデルは未記録。

### 全回帰ゲート

未実施。head・コマンド・step・XML・終了・失敗の扱い・時間・担当は未記録。

## 8. Phase C'

- 独立レビュー: 未実施
- 証拠の監査: 未実施
- blind 入力・独立性・範囲・指摘・残存リスク・判定・担当とモデル: 未記入

## 9. Phase D

未実施。突合・マージ判断・Evidence 保存と閲覧・取得案内の引渡し、harvest、削除、task 終了・後始末は未確認。
