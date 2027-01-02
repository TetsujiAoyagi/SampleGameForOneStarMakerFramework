# OSM のリファクタ計画

**R1（Content の公開判定の共通化、§2）、R2（Scene 定義の読み取りの分離、§3）、R3（読み込んだ Scene の登録と表現の記録、§4）、R4（取消後の回収の共通化、§4）は完了した。** 残りは、着手の条件を待つ候補（§5）である。

## 0. 状態と引継ぎ

- type: `program` / status: `A0` revision 3（2026-12-31 に owner が全体計画として採用・凍結）。
- [計画レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/407#pullrequestreview-6570434138) と [再レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/407#pullrequestreview-6570512355) を反映。`06f295e3` の[最終レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/407#pullrequestreview-6570573007) で計画本文への指摘は解消した。各スライスの受け入れ条件は個別の A3 で凍結する。
- branch: `codex/osm-refactor-plan` / owner: root / risk: normal（文書）。寿命、非同期、起動を扱う後続は高リスクとして個別に検討する。
- implementation base commit: `9fee36b1414902e6c3f7938e3dd4804e21183139`
- implementation head commit: 未固定
- expires: 2027-02-28 または置換版・各スライスへの引継ぎ時。実装期限とは別に見直す。
- harvest to: 個別の判断とテストは着手時の HANDOFF へ。実装で確かめた契約は Architecture [04 起動](../../unity/Assets/Docs/Architecture/04-app-startup.md)・[05 Scene](../../unity/Assets/Docs/Architecture/05-scene.md)・[13 資源](../../unity/Assets/Docs/Architecture/13-resource-system.md)・[18 ビルド](../../unity/Assets/Docs/Architecture/18-asset-description.md) の該当箇所へ。解決・置換時は Phase D の保存・引渡し確認後に整理する。
- R1 は [PR #421](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/421) で完了した（2027-01-01）。R2 は [PR #424](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/424) で完了した（2027-01-01）。R3 は [PR #427](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/427) で完了した（2027-01-01）。R4 は [PR #429](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/429) で完了した（2027-01-01）。
- 次の担当は Phase A の計画担当。§5 の候補は、条件に達した物だけを最新の `develop` で照合し、着手を判断してから個別の A1 を作る。R5 が待っていた #404 は `develop` に入っている。未決事項はなし。計画の確認に Unity 操作や追加権限は不要。各 snapshot・証拠・監査用の取得案内は未生成。証拠の取得はローカル担当。

## 1. 優先度と範囲

- 目的は、同じ仕様を複数箇所で合わせる負担を減らし、失敗や再試行で状態を誰が戻すかを一か所で追えるようにすること。
- 利用者は OSM でビルドを公開する人、ゲーム開発者、Framework 保守者。新しい設定や操作は追加しない。
- 問いは、既存の保証と公開 API を保ってどの重複・責務から取り除けるか。判断には現に複数箇所を同期させる必要性、誤った時の影響、独立に検証できる範囲、先行作業との重なりを使う。行数は調査の目印に留める。
- [フォルダ整理計画 #406](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/406) の F1〜F3 と並行できる。同じファイルの移動と編集は、先に着手した方を終えてから後続のパスを合わせる。#406 §4 の AssetManagement 整理が `Implements/` に移す `AssetManagement.ContentDirectory.cs` は、R3 での編集を終えている。`Internal/AssetRegistry.cs` は移動しない。

**完了済みの前提**　[UI の実証](UI_SYSTEM_SPIKE_1_ENTRY.md) で Scene 追加時に無関係な 454 件が書き換わった問題は、[#405](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/405) で修正され、`develop` にマージ済み（`5cd60302`）。変更分だけを保存する現行の動作を保つ。残った比較と転記の重複は R9 で扱う。

| 優先度 | 進め方 | 理由 |
|---|---|---|
| 完了 | R1 公開判定、R2 Scene 定義の読み取り、R3 Scene の登録と表現の記録、R4 取消後の回収 | §2、§3、§4。 |
| 高・既存 | [#404 計測・更新の依存分離](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/404)、[#402 独立化](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/402) の起動分離 | 計測の接続時期、起動の失敗・終了を扱う計画が既にある。§4 の依存先で進める。 |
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

- [AbstractApplicationInitializer](../../unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs) の設定解決、導入、終了処理のうち、Content Directory の分は BuildSystem 独立化の C1（[PR #433](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/433)、完了）が `ContentDirectoryStartup` に集めた。封じ、登録と初回 Scene の順、失敗時の片付け、終了の契約は [04 章](../../unity/Assets/Docs/Architecture/04-app-startup.md) §4.2・§4.3・§4.7 にある。C2 の登録や C3 の assembly 分離は [独立化の計画](BUILDSYSTEM_STANDALONE_ENTRY.md) が所有する。
- AssetManagement から計測・更新への依存を外す作業は #404 が所有する。R4 で、計測を接続した場合と外した場合で結果と回収回数が変わらないことを確かめた。

### R3　読み込んだ Scene と表現を一緒に管理する（完了）

2027-01-01 に [PR #427](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/427) で完了した。どの登録がどの表現で読んだかは、台帳の行（[AssetRegistry.LoadedScene](../../unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Internal/AssetRegistry.cs)）にだけある。行を作る時に決まり、後から変わらない。表現の辞書と、登録を外す時の掃除は無くした。契約は Architecture [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「Shutdown をまたぐロード」と「record は新しく読んだか再利用かを言わない」にある。

結果が変わったのは 1 点だけで、製品の呼び出し順では起きない。`ReleaseAll` を挟まずに登録だけを外した後で前の登録のロードが成功すると、前は次の登録の要求へその Scene を返していた。今は `EntryAmbiguous` で拒む。

直す時に壊しやすい所:

- 行に書くのは、ロードを始めた時に掴んだ登録である。完了した時に据わっている登録を書くと、前の登録の Scene が次の登録の物になる。
- 登録を外す時に行を掃除しても、外した後に届く完了は防げない。再利用してよいかは、今の登録と行の登録を参照で比べて決める。

残した事（どちらも、登録だけが外れて Scene が残る使い方を作るスライスが決める）:

- 登録が 1 つも無い間に、残った directory の Scene を `UnloadSceneAsync` すると、`AddressableBackend` が token を黙って無視し、実物が残ったまま unload 済みの印が付く。次の登録が同じ identity を読むと、Scene が 2 つ載る。残った Scene を誰が unload するかも決めていない。
- 拒む例外の文は表現の違いだけを言い、登録が違う時の原因と合わない。

回帰は `ContentDirectorySessionTests` の `SceneReuse`（再利用の条件）と `Lifetime`（前の登録の後始末）、`ContentRequestLoaderTests` が見る。

### R4　受け渡し後に取り消された結果の回収を揃える（完了）

2027-01-01 に [PR #429](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/429) で完了した。[ContentDirectorySession](../../unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/ContentDirectorySession.cs) が結果を受け渡した後、呼び手が受け取る前に取り消された時の後始末（回収し、失敗を登録し、生存数を 1 減らす）は、private な `ReclaimAfterHandoffAsync` にだけある。アセット・Scene・実体の入口は、回収の方法を 1 回だけ書き、受け渡し前の取消を扱う observer と同じ物を使う。観測できる結果は変えていない。

直す時に壊しやすい所:

- 生存数を減らす順は、observer と逆である。observer は回収の前に減らし、受け渡しの後は回収が終わってから減らす。揃えると、回収の途中に `CaptureRetention` が返す生存数が変わる。
- Scene が Play の停止中かは、回収が呼ばれるたびに見る。先に読んでおくと、停止の後の再試行が unload を始める。
- Scene の `NativeEnded` は、取消を見る前に 1 回だけ出る。回収を受け渡しの待ちの中へ畳むと、この通知が消えるか、unload の後にずれる。

残した事:

- `CloseAsync` を重ねて呼ぶと、2 つの close が同じ失敗した回収を同時に再試行しうる。先の close が登録を外した時に、後の close の回収が終わっていない事があり、後の close は台帳の範囲外で失敗する。前から在る制限で、今の製品の呼び手に重ねて呼ぶ所は見つかっていない。close を重ねて呼ぶ使い方を作るスライスが決める。
- 受け渡しの後に取消を見なければ、回収は observer の 1 か所だけになる。ただし、取り消した呼び手が回収の終わりを待たずに戻り、Scene では unload の途中で次の読み込みが始まり、`NativeEnded` が出ず、別の thread の取消が受け渡しに負けると成功が返る。結果が変わるので、要る時に別の計画にする。

回帰は `ContentDirectorySessionTests` の `Reclaim`（受け渡しの後の取消）、`Cancellation`（受け渡しの前の取消）、`Lifetime`（停止と close）が見る。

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
