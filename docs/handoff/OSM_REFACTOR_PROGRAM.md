# OSM のリファクタ計画

**R1（Content の公開判定の共通化、§2）と R2（Scene 定義の読み取りの分離、§3）は完了した。** いまは Scene の表現の管理（R3、§4）を計画している。

## 0. 状態と引継ぎ

- type: `program` / status: `A0` revision 3（2026-12-31 に owner が全体計画として採用・凍結）。
- [計画レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/407#pullrequestreview-6570434138) と [再レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/407#pullrequestreview-6570512355) を反映。`06f295e3` の[最終レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/407#pullrequestreview-6570573007) で計画本文への指摘は解消した。各スライスの受け入れ条件は個別の A3 で凍結する。
- branch: `codex/osm-refactor-plan` / owner: root / risk: normal（文書）。寿命、非同期、起動を扱う後続は高リスクとして個別に検討する。
- implementation base commit: `9fee36b1414902e6c3f7938e3dd4804e21183139`
- implementation head commit: 未固定
- expires: 2027-02-28 または置換版・各スライスへの引継ぎ時。実装期限とは別に見直す。
- harvest to: 個別の判断とテストは着手時の HANDOFF へ。実装で確かめた契約は Architecture [04 起動](../../unity/Assets/Docs/Architecture/04-app-startup.md)・[05 Scene](../../unity/Assets/Docs/Architecture/05-scene.md)・[13 資源](../../unity/Assets/Docs/Architecture/13-resource-system.md)・[18 ビルド](../../unity/Assets/Docs/Architecture/18-asset-description.md) の該当箇所へ。解決・置換時は Phase D の保存・引渡し確認後に整理する。
- R1 は [PR #421](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/421) で完了した（2027-01-01）。R2 は [PR #424](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/424) で完了した（2027-01-01）。
- R3 の個別計画は [CONTENT_SCENE_ROW_SOURCE.md](CONTENT_SCENE_ROW_SOURCE.md)（2027-01-01 に作成。状態は同書 §0）。次の担当と作業は同書に従う。R3 の後は、R4 の現況を最新の `develop` で照合してから個別の A1 を作る。未決事項はなし。計画の確認に Unity 操作や追加権限は不要。各 snapshot・証拠・監査用の取得案内は未生成。証拠の取得はローカル担当。

## 1. 優先度と範囲

- 目的は、同じ仕様を複数箇所で合わせる負担を減らし、失敗や再試行で状態を誰が戻すかを一か所で追えるようにすること。
- 利用者は OSM でビルドを公開する人、ゲーム開発者、Framework 保守者。新しい設定や操作は追加しない。
- 問いは、既存の保証と公開 API を保ってどの重複・責務から取り除けるか。判断には現に複数箇所を同期させる必要性、誤った時の影響、独立に検証できる範囲、先行作業との重なりを使う。行数は調査の目印に留める。
- [フォルダ整理計画 #406](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/406) の F1〜F3 と並行できる。同じファイルの移動と編集は、先に着手した方を終えてから後続のパスを合わせる。R3 と #406 §4 の AssetManagement 整理は `Implements/` に移す `AssetManagement.ContentDirectory.cs` が重なる。`Internal/AssetRegistry.cs` は移動しない。

**完了済みの前提**　[UI の実証](UI_SYSTEM_SPIKE_1_ENTRY.md) で Scene 追加時に無関係な 454 件が書き換わった問題は、[#405](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/405) で修正され、`develop` にマージ済み（`5cd60302`）。変更分だけを保存する現行の動作を保つ。残った比較と転記の重複は R9 で扱う。

| 優先度 | 進め方 | 理由 |
|---|---|---|
| 完了 | R1 公開判定、R2 Scene 定義の読み取り | §2、§3。 |
| 高・既存 | [#404 計測・更新の依存分離](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/404)、[#402 独立化](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/402) の起動分離 | 計測の接続時期、起動の失敗・終了を扱う計画が既にある。§4 の依存先で進める。 |
| 中〜高・順番に | R3 Scene の表現の管理、R4 取消後の回収 | 同じ寿命を複数箇所で扱う。#404 と同じ経路に触れるので、差分を取り込んでから一つずつ検証する。 |
| 中以下・条件付き | R5〜R9 | 既存の挙動を変える可能性や実証中の設計との重複がある。§5 の条件に達したものだけを再評価する。 |

## 2. R1　Content の公開条件を揃える（完了）

2027-01-01 に [PR #421](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/421) で完了した。公開してよい条件と拒否の文は `ContentPublishPolicy`、2 本の報告を読む順序は `ContentPublishReports` にだけあり、2 つの公開と build 前の受け付けがそれを使う。公開できる物、拒否の順序、例外の型、診断文は変えていない。契約は Architecture [18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「配信用 transport の公開境界」にある。

次の差は、統一せずに入口ごとに残した。変える時は別の計画にする。

| 段 | 残した違い |
|---|---|
| build 前の受け付け（`ContentUnitRelease`） | Full と部分選択だけを共通の条件に聞く。Units の有無と、取得元が作業領域の中にある事も検査し、拒否の理由をまとめて返す。除外された候補の key は渡さない（key が `NotInSubset` を含むだけの request は、build の後に公開の段が拒む） |
| 報告の検査の後 | 単位別だけが `units.json` の成功・identity・単位の名前を検査する |
| outcome の `indexRecord` | 単一は 0 か欄なしを索引の版 0、1 を版 1 として公開し、それ以外を拒む。単位別はこの欄を見ず、`unit.roots` から索引を作る |

回帰は `ContentPublishConditionTests`（両入口に同じ表を当てる）と `ContentUnitReleaseTests` が見る。

## 3. R2　Scene の定義を読む処理を分ける（完了）

2027-01-01 に [PR #424](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/424) で完了した。循環の検査、番号付け、`LoadType` と子の種類の対応は [SceneDefinitionReader](../../unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneDefinitionReader.cs) にだけあり、[SceneKernelHost](../../unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneKernelHost.cs) は読んだ結果と中核の生成・保持だけを持つ。受け入れる定義、拒む定義、例外の文、Scene の動きは変えていない。

直す時に壊しやすい所:

- 循環は、1 本の親の鎖の中で identity が繰り返された時だけを言う。登録をまたいで名前で親をたどらない。別々の鎖に同じ identity が現れる定義、親が登録に無い定義、破棄済みの親を持つ定義は受け入れる。
- 循環の検査は、全部の登録について表作りより先に済ませる。表作りは親へ再帰し、登録済みの名前を飛ばすので、混ぜると循環を見落とす。
- 読むのは最初の `Add` の時だけ。`Find` と名前での `Remove` は読まない。読み取りに失敗したら何も残さず、次の `Add` が読み直す。
- `SceneProjection` の逐次の子の失敗の log は、中核が持つ種類でなく、失敗した時点の `LoadType` を `SceneDefinitionReader.KindOfLoadType` に聞く。ロード中に `LoadType` が書き換わった時の log の有無を変えないためである。

回帰は `SceneDefinitionCycleTests`（何を循環とするか、いつ読むか）と `SceneDefinitionReadTests`（子の種類、順序、log）が見る。同じ identity の別の object を Generate の時に拒むかは、[Scene System 計画](SCENE_SYSTEM_PROGRAM.md) の SS-5「後続の入力」に残る。

## 4. 先行作業と合わせて進める候補

**起動と計測は既存計画に集約する。** [#402 の分担](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/d2371e5c7d41d581acad95cbe490b4c4972f0619/docs/handoff/BUILDSYSTEM_STANDALONE_ENTRY.md#L130-L146) は既存の公開処理を利用する。[#403 の供給範囲と利用目的](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/e1925aafe2d6068d67b56dfcacfbee182129a9dd/docs/handoff/SHARED_BUILD_SUPPLY_AND_PLAY_SCOPE.md#L283-L295) は Play 側の判断を扱う。

- [AbstractApplicationInitializer](../../unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs) の設定解決、導入、終了処理は [既存の起動計画](RUNTIME_REFACTOR_CONTENT_DIRECTORY_STARTUP.md) と #402 の C1 で扱う。同期区間での `SealAddressables`、登録と初回 Scene の順、失敗時の片付け、終了通知を保つ。C2 の登録や C3 の assembly 分離まで一括で進めない。
- AssetManagement から計測・更新への依存を外す作業は #404 が所有する。R3・R4 では、計測を接続した場合と外した場合で結果と回収回数が変わらないことを、先行版の API に合わせて再確認する。

### R3　読み込んだ Scene と表現を一緒に管理する

[Content Directory 経路](../../unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.ContentDirectory.cs) は、Scene の台帳と別の辞書に representation を記録する。unload 後も辞書に値が残り得るため、現状は token の種類も確認して誤った再利用を防いでいる。既知の誤返却とは扱わない。

[AssetRegistry.LoadedScene](../../unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Internal/AssetRegistry.cs) に任意の表現を持たせる案。既存の token と世代の検査は残す。再利用できるのは、有効な同じ directory 登録で読み込んだ同じ identity・同じ表現の Scene に限る。差し替え・解放に加え、`UninstallContentDirectoryIfCurrent` が現登録を外した時にも、その登録の表現を失効させる。

**個別計画で変えた事（2027-01-01）。** [個別計画](CONTENT_SCENE_ROW_SOURCE.md) は、行に表現だけでなく、読んだ登録も書く。登録を外す時に表現を失効させるだけでは、外した後に届いたロードの完了を防げず、今の code は前の登録の Scene を次の登録へ返す（製品の呼び出し順では起きない）。この 1 点は、上の再利用の条件を満たすために結果を変える。§6 の 4 の停止は、ほかの差に当てる。

- **追加する最低条件**　directory A で S/Full を読み込み、`ReleaseAll` を挟まず `CompleteContentDirectoryPlayStop` で A の登録だけを外す。未 unload の行を残して B を登録し、`LoadContentSceneAsync` で S/Full を再要求する。結果は `EntryAmbiguous`、B の load は 0 回。A の Scene を `AlreadyLoaded` で返さない。通常の終了は先に `ReleaseAll` を呼ぶため、これは登録解除の境界を確かめるためのケースである。
- [ContentRequestLoaderTests](../../unity/Assets/OneStarMaker/Tests/ContentResolution/ContentRequestLoaderTests.cs) と [Lifetime](../../unity/Assets/OneStarMaker/Tests/Editor/Build/ContentDirectorySessionTests.Lifetime.cs) を起点に、同じ登録での再利用、別表現や同じ identity の Addressables の拒否、古い登録の解除・unload・遅い完了が新登録を失効させないことも照合する。[#358](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/358) のハンドルや割当削減は含めない。

### R4　受け渡し後に取り消された結果の回収を揃える

[ContentDirectorySession](../../unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/ContentDirectorySession.cs) の asset、Scene、instance は受け渡し直後の取消で、回収・失敗時の再試行登録・生存数の減算を繰り返している。この部分だけを共通化する。受け渡し前は引き続き observer が native の完了を一度だけ待ち、`TrySetResult` の成否で所有者を決める。

減算は一度だけ。失敗した回収を再試行できるまで登録は保持する。Play 停止時は再試行も含めて Scene の unload を始めない。未引渡しの実体だけを破棄し、正常に引き渡した実体は呼出側に残す。[Cancellation](../../unity/Assets/OneStarMaker/Tests/Editor/Build/ContentDirectorySessionTests.Cancellation.cs) と上記 Lifetime を起点に、取消の前後、遅い成功・失敗、回収失敗後の close、停止を組み合わせて回数と終端を照合する。

## 5. 着手条件がそろうまで保留する候補

| 候補・推奨度 | 今の負担と検討の条件 | 保つこと |
|---|---|---|
| R5 Update の登録解除・中 | `InputManager` と `AssetRetentionSampler` は元の Coordinator を保持し、`UpdateBehaviourAdapter` は解除時点の [UpdateSystemRuntime](../../unity/Assets/OneStarMaker/Scripts/Runtime/UpdateSystem/Api/UpdateSystemRuntime.cs) を見る。#404 の後に、元の登録先と世代を保持する内部の登録ハンドルを検討する。 | 既存 bool API、登録失敗、二重解除、再登録、Host 交代を区別する。古い解除で新しい登録を消さない。交代時の挙動を変える必要があれば別の修正として扱う。 |
| R6 UI の表示と管理・中 | [UICommon](../../unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/UICommon.cs) の所有・順序と表示方式の違いを、[UI 実証計画](UI_SYSTEM_SPIKE_PROGRAM.md) の計画 2〜4 の結果から再評価する。 | 共通の登録台帳、解除順、パネル再生成時の再接続を維持し、uGUI と UI Toolkit ごとの表示責務を検討する。 |
| R7 音声の再生枠選択・低 | [UnitySoundBackend.Play](../../unity/Assets/OneStarMaker/Scripts/Runtime/SoundSystem/UnitySoundBackend.cs) が選んだ枠を [SoundMix.TryPlay](../../unity/Assets/OneStarMaker/Scripts/Runtime/SoundSystem/SoundMix.cs) が再選択する。次の音声変更時に、候補の選択と検査後の確定を分ける。 | 破棄済み機器で枠を消費せず、優先度・同順位の順・世代を保つ。SoundMixTests と UnitySoundMixBackendTests の両方で確認する。 |
| R8 Play の記録・低 | [PlayEntryRecord](../../unity/Assets/OneStarMaker/Scripts/Editor/Play/PlayEntryRecord.cs) のログ解析と記録更新を、次の形式追加時に分ける。 | 空白入りの値、確認できない状態、解釈できない記録を区別し、未確認の成功を表示しない。ログ形式の変更は別件。 |
| R9 SceneGraph の payload・中 | [SceneResourceGenerator](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/5cd60302cd470ef7574e73b2bdda22c41b868d1d/unity/Assets/OneStarMaker/Scripts/Editor/SceneGraph/SceneResourceGenerator.cs#L445-L505) が比較する `CopiedPayloadFields` と転記する `CopyPayloadsElementWise` に同じ一覧がある。次に項目を追加する前に共通の定義にまとめ、片側だけの更新を防ぐ。 | GUID・サブオブジェクト名・型・Variant を一つずつ変え、各変更が検出・転記され、再生成で差分が増えないことを確認する。値が同じ Map の再保存や無関係なファイルの削除も検出できるようにする。 |

## 6. 各候補を閉じる条件

1. 着手時に一つの変更理由ごとに HANDOFF を切る。現行の成功・失敗が分かるテストを先に固定し、既存テストの不足と新設する最小の検査を分ける。新しい挙動が要る場合はリファクタに含めず、その判断を別の計画に送る。
2. Game → Framework の依存と DependOnAll の配線、Runtime と Editor の分離を守る。asmdef 参照、公開 API、保存形式は変更しない。アセットは `IAssetManagement` と `AssetOwner` で寿命を宣言し、公開ログは `ILogger<T>` に保つ。SceneState の 14 値と順序、SceneLifecycleManager の状態変更の責務を維持する。
3. Update は UpdateSystemRuntime に登録し、ActivatePendingRegistrations → RunUpdate → RunLateUpdate → ApplyMainThreadChanges → ApplyStructuralChanges の順と、例外時にも他の Tick が続く性質を守る。Unity の破棄判定には `== null` を使い、テストはシグナルか注入した時刻で進める。
4. 各項の最低条件と対応する限定テストを個別計画で確定する。観測可能な結果に差があれば止め、その変更単位で戻せるようにする。条件が満たされたらその候補を閉じる。全回帰、SceneKernel の再設計、DI 基盤の置換、Streaming の性能変更は本計画の対象外。
