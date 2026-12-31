# OSM のリファクタ計画

**新しく始めるなら、まず Content の公開可否の判定を共通化する。** 同じルールを 3 か所で揃える必要があり、失敗時も含めて既存のテストから着手できる。Runtime 側の最初の候補は Scene 定義の読み取り。両者は対象ファイルが重ならず、片方を待たずに計画できる。

## 0. 状態と引継ぎ

- type: `program` / status: `A0` revision 1（未採用、未凍結）。2026-12-31。計画のみ。
- branch: `codex/osm-refactor-plan` / owner: root / risk: normal（文書）。寿命、非同期、起動を扱う後続は高リスクとして個別に検討する。
- implementation base commit: `9fee36b1414902e6c3f7938e3dd4804e21183139`
- implementation head commit: 未固定
- expires: 2027-02-28 または置換版・各スライスへの引継ぎ時。実装期限とは別に見直す。
- harvest to: 個別の判断とテストは着手時の HANDOFF へ。実装で確かめた契約は Architecture [04 起動](../../unity/Assets/Docs/Architecture/04-app-startup.md)・[05 Scene](../../unity/Assets/Docs/Architecture/05-scene.md)・[13 資源](../../unity/Assets/Docs/Architecture/13-resource-system.md)・[18 ビルド](../../unity/Assets/Docs/Architecture/18-asset-description.md) の該当箇所へ。解決・置換時は Phase D の保存・引渡し確認後に整理する。
- 次の担当は Phase A の計画担当。本書全体と R1 の両方の公開入口を読み、最新の `develop` で拒否条件を対照して個別の A1 を作る。未決事項はなし。計画の確認に Unity 操作や追加権限は不要。各 snapshot・証拠・監査用の取得案内は未生成。証拠の取得はローカル担当。

## 1. 優先度と範囲

- 目的は、同じ仕様を複数箇所で合わせる負担を減らし、失敗や再試行で状態を誰が戻すかを一か所で追えるようにすること。
- 利用者は OSM でビルドを公開する人、ゲーム開発者、Framework 保守者。新しい設定や操作は追加しない。
- 問いは、既存の保証と公開 API を保ってどの重複・責務から取り除けるか。判断には現に複数箇所を同期させる必要性、誤った時の影響、独立に検証できる範囲、先行作業との重なりを使う。行数は調査の目印に留める。
- [フォルダ整理計画 #406](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/406) とは独立。ここで既存ファイルは移動しない。R1 と同じ公開処理を動かす F7 だけ、先に着手した方を終えてからもう一方のパスを合わせる。F1〜F3 の完了を待つ必要はない。

| 優先度 | 進め方 | 理由 |
|---|---|---|
| 最優先・既存 | [#405 SceneGraph](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/405) に一本化 | Scene 追加時の無関係な 454 件の書き換えが [UI の実証記録](UI_SYSTEM_SPIKE_1_ENTRY.md) にある。変更分だけを保存する修正と複数追加のテストは既に同 PR にある。再実装も一括再保存もしない。 |
| 高・早期 | R1 公開判定、R2 Scene 定義の読み取り | 変更理由が明確で、公開物・Scene の寿命を変えずに切り出せる。まず R1、並行できるなら R2 も進める。 |
| 高・既存 | [#404 計測・更新の依存分離](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/404)、[#402 独立化](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/402) の起動分離 | 計測の接続時期、起動の失敗・終了を扱う計画が既にある。§4 の依存先で進める。 |
| 中〜高・順番に | R3 Scene の表現の管理、R4 取消後の回収 | 同じ寿命を複数箇所で扱う。#404 と同じ経路に触れるので、差分を取り込んでから一つずつ検証する。 |
| 中以下・条件付き | R5〜R8 | 既存の挙動を変える可能性や実証中の設計との重複がある。§5 の条件に達したものだけを再評価する。 |

## 2. R1　Content の公開条件を揃える

[単一ディレクトリ](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/ContentTransportPublisher.cs) と [単位別](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/ContentUnitPublisher.cs) の Publish は、ほぼ同じ順に 2 本の報告ファイルを読み、公開を拒む。[ContentUnitRelease.Reject](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/ContentUnitRelease.cs) も build 前に判断できる部分を検査する。現状のコメントには条件変更時に 3 か所を揃えるよう明記されている。

**提案**　同じ Editor assembly 内の internal な `ContentPublishPolicy` に共通の判断を寄せる。報告の読み取りは 2 つの Publisher が使う読み口に集め、値から可否を決める部分はファイルなしで試せるようにする。読み取りの順と失敗の優先順位を保つ。判定後の I/O は各 Publisher が持つ。

| 時点 | 何を信頼して判定するか | 残す違い |
|---|---|---|
| build 前 | request から分かる Full と部分選択の有無 | Release は Units の有無と作業領域内の出力先も検査し、拒否理由をまとめて返す。overlay は Units を持てない。 |
| build 後 | preflight の identity・target・除外理由、outcome の identity・Full・overlay。書き出した報告を必ず読み直す | 単一と単位別の入力形式・引数の失敗を保つ。単位別はさらに全 unit の成功、名前と identity の組を検査する。 |
| 公開時 | 従来の staging と公開先の検査 | 単一はディレクトリ単位、単位別は全 unit の確認後に最後に索引を公開する。head の更新は Release のまま。 |

**次に進める最低条件**

1. 同等の入力では両入口の許可・拒否が一致する。Full 成功、report 欠落・旧形式、別 identity、target 不一致、Incremental、overlay、印のない subset、キーに `|` を含む除外行を対にする。build 前に通っても、後から不正な報告が来れば公開を拒む。
2. 共通条件の拒否で出力先や staging を作らない。既存の例外型・診断・拒否順を保つ。単位別で途中失敗したら新しい索引を出さず、既存 head を保つ。既に公開済みの unit は同じ内容なら再利用できる。
3. 起点は [BuildContentFullModeTests](../../unity/Assets/OneStarMaker/Tests/Editor/Build/BuildContentFullModeTests.cs) と [BuildContentUnitsTests](../../unity/Assets/OneStarMaker/Tests/Editor/Build/Units/BuildContentUnitsTests.cs)。両入口の対照で不足するケースと [ContentUnitReleaseTests](../../unity/Assets/OneStarMaker/Tests/Editor/Build/Units/ContentUnitReleaseTests.cs) の build 前拒否・失敗時の head 保持を判定に含める。新しい配布形式、共有範囲の変更、公開 API の追加は扱わない。

## 3. R2　Scene の定義を読む処理を分ける

[SceneKernelHost](../../unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneKernelHost.cs) の `EnsureKernel` 付近には、全登録の循環検査、親優先の採番、子の LoadType の変換、中核の生成と保持が集まっている。定義の妥当性と実行中の寿命は失敗の仕方が違う。

- 読み取り側の候補は同じ KernelHost 内の internal な `SceneDefinitionReader`。登録済みの定義から名前の索引、資源の列、`KernelDefinitions` を一組で作る。Unity の参照を読める境界に留め、Kernel には持ち込まない。
- Host は中核の生成と保持を担当する。生成が完了するまでどの表も欄に置かない。失敗後に定義を修正すれば、同じ Host で次の要求からやり直せること。
- 最低条件は、別 object に同じ identity がある循環も全登録から検出し、無関係な要求も拒否すること。同一 identity が重なっても非循環なら受理すること。親優先の番号、子の種類、親の一覧にない子の OnDemand、例外に出す循環の順を保つこと。
- 起点は [SceneDefinitionCycleTests](../../unity/Assets/OneStarMaker/Tests/Scene/SceneDefinitionCycleTests.cs)。登録順の入れ替え、循環修正後の再試行、親子の番号と各 LoadType の対応を個別に照合する。既存の [Scene System 計画](SCENE_SYSTEM_PROGRAM.md) が扱った寿命判断を Host に戻さない。

## 4. 先行作業と合わせて進める候補

**起動と計測は既存計画に集約する。** [#402 の分担](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/d2371e5c7d41d581acad95cbe490b4c4972f0619/docs/handoff/BUILDSYSTEM_STANDALONE_ENTRY.md#L130-L146) は既存の公開処理を利用する。[#403 の供給範囲と利用目的](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/e1925aafe2d6068d67b56dfcacfbee182129a9dd/docs/handoff/SHARED_BUILD_SUPPLY_AND_PLAY_SCOPE.md#L283-L295) は Play 側の判断を扱う。R1 ではこれらの条件を変更しない。

- [AbstractApplicationInitializer](../../unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs) の設定解決、導入、終了処理は [既存の起動計画](RUNTIME_REFACTOR_CONTENT_DIRECTORY_STARTUP.md) と #402 の C1 で扱う。同期区間での `SealAddressables`、登録と初回 Scene の順、失敗時の片付け、終了通知を保つ。C2 の登録や C3 の assembly 分離まで一括で進めない。
- AssetManagement から計測・更新への依存を外す作業は #404 が所有する。R3・R4 では、計測を接続した場合と外した場合で結果と回収回数が変わらないことを、先行版の API に合わせて再確認する。

### R3　読み込んだ Scene と表現を一緒に管理する

[Content Directory 経路](../../unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.ContentDirectory.cs) は、Scene の台帳と別の辞書に representation を記録する。unload 後も辞書に値が残り得るため、現状は token の種類も確認して誤った再利用を防いでいる。既知の誤返却とは扱わない。

[AssetRegistry.LoadedScene](../../unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Internal/AssetRegistry.cs) の登録単位に任意の表現を持たせ、差し替え・解放時に一緒に失効させる案。既存の token と世代の検査は残す。同じ表現だけを再利用し、別表現や同じ identity の Addressables は `EntryAmbiguous` で拒む。古い unload や Play 停止前の完了が新しい登録を消さないことを [ContentRequestLoaderTests](../../unity/Assets/OneStarMaker/Tests/ContentResolution/ContentRequestLoaderTests.cs) と [Lifetime](../../unity/Assets/OneStarMaker/Tests/Editor/Build/ContentDirectorySessionTests.Lifetime.cs) で照合する。[#358](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/358) のハンドルや割当削減は含めない。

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

## 6. 各候補を閉じる条件

1. 着手時に一つの変更理由ごとに HANDOFF を切る。現行の成功・失敗が分かるテストを先に固定し、既存テストの不足と新設する最小の検査を分ける。新しい挙動が要る場合はリファクタに含めず、その判断を別の計画に送る。
2. Game → Framework の依存と DependOnAll の配線、Runtime と Editor の分離を守る。asmdef 参照、公開 API、保存形式は変更しない。アセットは `IAssetManagement` と `AssetOwner` で寿命を宣言し、公開ログは `ILogger<T>` に保つ。SceneState の 14 値と順序、SceneLifecycleManager の状態変更の責務を維持する。
3. Update は UpdateSystemRuntime に登録し、ActivatePendingRegistrations → RunUpdate → RunLateUpdate → ApplyMainThreadChanges → ApplyStructuralChanges の順と、例外時にも他の Tick が続く性質を守る。Unity の破棄判定には `== null` を使い、テストはシグナルか注入した時刻で進める。
4. 各項の最低条件と対応する限定テストを個別計画で確定する。観測可能な結果に差があれば止め、その変更単位で戻せるようにする。条件が満たされたらその候補を閉じる。全回帰、SceneKernel の再設計、DI 基盤の置換、Streaming の性能変更は本計画の対象外。
