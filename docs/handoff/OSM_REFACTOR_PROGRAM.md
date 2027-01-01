# OSM のリファクタ計画

**新しく始めるなら、まず Content の公開可否の判定を共通化する。** 同じルールを 3 か所で揃える必要があり、失敗時も含めて既存のテストから着手できる。Runtime 側の最初の候補は Scene 定義の読み取り。両者は対象ファイルが重ならず、片方を待たずに計画できる。

## 0. 状態と引継ぎ

- type: `program` / status: `A0` revision 3（2026-12-31 に owner が全体計画として採用・凍結）。
- [計画レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/407#pullrequestreview-6570434138) と [再レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/407#pullrequestreview-6570512355) を反映。`06f295e3` の[最終レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/407#pullrequestreview-6570573007) で計画本文への指摘は解消した。各スライスの受け入れ条件は個別の A3 で凍結する。
- branch: `codex/osm-refactor-plan` / owner: root / risk: normal（文書）。寿命、非同期、起動を扱う後続は高リスクとして個別に検討する。
- implementation base commit: `9fee36b1414902e6c3f7938e3dd4804e21183139`
- implementation head commit: 未固定
- expires: 2027-02-28 または置換版・各スライスへの引継ぎ時。実装期限とは別に見直す。
- harvest to: 個別の判断とテストは着手時の HANDOFF へ。実装で確かめた契約は Architecture [04 起動](../../unity/Assets/Docs/Architecture/04-app-startup.md)・[05 Scene](../../unity/Assets/Docs/Architecture/05-scene.md)・[13 資源](../../unity/Assets/Docs/Architecture/13-resource-system.md)・[18 ビルド](../../unity/Assets/Docs/Architecture/18-asset-description.md) の該当箇所へ。解決・置換時は Phase D の保存・引渡し確認後に整理する。
- R1 の個別計画は [CONTENT_PUBLISH_POLICY.md](CONTENT_PUBLISH_POLICY.md)（2027-01-01 に作成。状態は同書 §0）。R2 は未着手。
- 次の担当は Phase A の計画担当。本書全体と R1 の両方の公開入口を読み、最新の `develop` で §2 の対照表を照合する。現行の挙動を固定するテストの追加を先に見込んで個別の A1 を作る。未決事項はなし。計画の確認に Unity 操作や追加権限は不要。各 snapshot・証拠・監査用の取得案内は未生成。証拠の取得はローカル担当。

## 1. 優先度と範囲

- 目的は、同じ仕様を複数箇所で合わせる負担を減らし、失敗や再試行で状態を誰が戻すかを一か所で追えるようにすること。
- 利用者は OSM でビルドを公開する人、ゲーム開発者、Framework 保守者。新しい設定や操作は追加しない。
- 問いは、既存の保証と公開 API を保ってどの重複・責務から取り除けるか。判断には現に複数箇所を同期させる必要性、誤った時の影響、独立に検証できる範囲、先行作業との重なりを使う。行数は調査の目印に留める。
- [フォルダ整理計画 #406](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/406) の F1〜F3 と並行できる。同じファイルの移動と編集は、先に着手した方を終えてから後続のパスを合わせる。R1 と F7 は Publisher 2 件と `ContentUnitRelease.cs`、R3 と #406 §4 の AssetManagement 整理は `Implements/` に移す `AssetManagement.ContentDirectory.cs` が重なる。`Internal/AssetRegistry.cs` は移動しない。

**完了済みの前提**　[UI の実証](UI_SYSTEM_SPIKE_1_ENTRY.md) で Scene 追加時に無関係な 454 件が書き換わった問題は、[#405](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/405) で修正され、`develop` にマージ済み（`5cd60302`）。変更分だけを保存する現行の動作を保つ。残った比較と転記の重複は R9 で扱う。

| 優先度 | 進め方 | 理由 |
|---|---|---|
| 高・早期 | R1 公開判定、R2 Scene 定義の読み取り | 変更理由が明確で、公開物・Scene の寿命を変えずに切り出せる。まず R1、並行できるなら R2 も進める。 |
| 高・既存 | [#404 計測・更新の依存分離](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/404)、[#402 独立化](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/402) の起動分離 | 計測の接続時期、起動の失敗・終了を扱う計画が既にある。§4 の依存先で進める。 |
| 中〜高・順番に | R3 Scene の表現の管理、R4 取消後の回収 | 同じ寿命を複数箇所で扱う。#404 と同じ経路に触れるので、差分を取り込んでから一つずつ検証する。 |
| 中以下・条件付き | R5〜R9 | 既存の挙動を変える可能性や実証中の設計との重複がある。§5 の条件に達したものだけを再評価する。 |

## 2. R1　Content の公開条件を揃える

[単一ディレクトリ](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/ContentTransportPublisher.cs) と [単位別](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/ContentUnitPublisher.cs) の Publish は、ほぼ同じ順に 2 本の報告ファイルを読み、公開を拒む。[ContentUnitRelease.Reject](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/ContentUnitRelease.cs) も build 前に判断できる部分を検査する。現状のコメントには条件変更時に 3 か所を揃えるよう明記されている。

**提案**　同じ Editor assembly 内の internal な `ContentPublishPolicy` に共通の判断を寄せる。報告は一つずつ読み、その都度、値を渡して判定する。preflight の検査に通った時だけ outcome の存在を調べて読み込む。2 本を先に読むと、preflight の不一致が outcome の欠落に隠れる。判定後の I/O は各 Publisher が持つ。

| 時点 | 何を信頼して判定するか | 残す違い |
|---|---|---|
| build 前 | request から分かる Full と部分選択の有無 | Release は Units の有無と作業領域内の出力先も検査し、拒否理由をまとめて返す。overlay は Units を持てない。 |
| build 後 | 入口固有の引数・結果の検査を通した上で、preflight の identity・target → outcome の存在・読み取り・identity → Full → overlay → preflight の除外理由の順に判定する | 単位別はさらに全 unit の成功、名前と identity の組を検査する。 |
| 公開時 | 従来の staging と公開先の検査 | 単一は公開先の検査後に `indexRecord` を解釈する。単位別はこの欄を参照せず `unit.roots` を使い、全 unit の確認後に最後に revision の索引を公開する。head の更新は Release のまま。 |

**旧形式と未知値の対照**　各入口に合う成功結果を使い、他の条件は全て正しいものとする。共通の判定だけを揃える。索引の扱いを統一する変更は R1 の対象外。

| outcome の状態 | 単一の Publish | 単位別の PublishUnits |
|---|---|---|
| `buildMode` がない | 拒否 | 拒否 |
| Full で `indexRecord` がない、または 0 | 許可。索引なしの版 0 | 許可。この欄は見ない |
| Full で `indexRecord` が 1 | 許可。`indexEntries` を使う | 許可。この欄は見ない |
| Full で `indexRecord` が 0・1 以外 | 未知値として拒否 | 許可。この欄は見ない |

**次に進める最低条件**

1. 共通条件の許可・拒否は両入口で一致し、固有条件は上表の差を保つ。build 前の検査を通っても、後から不正な報告が来れば公開を拒む。
2. 共通条件の拒否で出力先や staging を作らない。既存の例外型・診断文・拒否順を保つ。単位別で途中失敗したら新しい索引を出さず、既存 head を保つ。同じ内容の公開済み unit は再利用できる。

**共通化より先に固定するテスト**　A1 で次の追加分を見積もる。実装時はまず現行コードで期待どおりになることを確かめ、共通化後に同じケースを照合する。

- [BuildContentFullModeTests](../../unity/Assets/OneStarMaker/Tests/Editor/Build/BuildContentFullModeTests.cs) と [BuildContentUnitsTests](../../unity/Assets/OneStarMaker/Tests/Editor/Build/Units/BuildContentUnitsTests.cs) を起点にする。単位別の既存 overlay 例は `Units` がなく入口で止まる。正常な単位別 Full の `Units` と unit 報告を保ったまま、保存後の `outcome.overlay` だけを true にして再検査に届かせる。
- 両入口の成功例から、preflight と outcome それぞれの identity 違い、preflight の target 違い、outcome 欠落、Incremental、overlay、subset を個別に作る。subset は preflight の `excluded` に理由が `NotInSubset` の行を入れる。キーを `a|b` としても拒否し、行を `|` で分割したどの要素にも `NotInSubset` がなければこの検査を通す。上表の各行も検査し、版 0 の読み戻しは [ContentPurposeIndexPublishTests](../../unity/Assets/OneStarMaker/Tests/Editor/Build/ContentPurposeIndexPublishTests.cs) の `Publish_WithoutRecord_WritesVersionZero_ThatInstallsAndReadsAsNoIndex` を残す。
- 単独・複合の失敗について例外型と現行の診断文を照合する。preflight 不一致と outcome 欠落が重なれば前者、overlay と subset なら overlay が先。単一公開で公開先が既にあり `indexRecord` が未知なら、公開先の `IOException` が先になる。
- [ContentUnitReleaseTests](../../unity/Assets/OneStarMaker/Tests/Editor/Build/Units/ContentUnitReleaseTests.cs) の subset は build 前の検査。複数違反では該当する全理由を Units → Mode → Subset → OriginRoot の順に返し、build は 0 回。公開失敗時の head 保持も確認する。

## 3. R2　Scene の定義を読む処理を分ける

[SceneKernelHost](../../unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneKernelHost.cs) の `EnsureKernel` 付近には、全登録の循環検査、親優先の採番、子の LoadType の変換、中核の生成と保持が集まっている。定義の妥当性と実行中の寿命は失敗の仕方が違う。

- 読み取り側の候補は同じ KernelHost 内の internal な `SceneDefinitionReader`。登録済みの定義から名前の索引、資源の列、`KernelDefinitions` を一組で作る。Unity の参照を読める境界に留め、Kernel には持ち込まない。
- Host は中核の生成と保持を担当する。生成が完了するまでどの表も欄に置かない。失敗後に定義を修正すれば、同じ Host で次の要求からやり直せること。
- 最低条件は、登録ごとに親をたどり、**1 本の親の鎖の中で** identity が繰り返された時だけ循環と判定すること。登録をまたいで鎖を合成しない。親優先の番号、子の種類、親の一覧にない子の OnDemand、例外に出す循環の順を保つ。
  - 拒否例は `A → B → A′`。末尾が別 object でも A と A′ の identity が同じなら、無関係な Scene への Add も含めて拒む。
  - 受理例は、登録した A1 の親が未登録の B′、登録した B2 の親が未登録の A′ で、B′ と A′ に親がない場合。A1 と A′、B2 と B′ はそれぞれ同じ identity だが、各鎖では繰り返さない。

[SceneDefinitionCycleTests](../../unity/Assets/OneStarMaker/Tests/Scene/SceneDefinitionCycleTests.cs) に受理例を両方の登録順で追加する。`Visit` は同じ identity を二度目に見た時点で読み飛ばす。登録順ごとに空の表から始め、受理に加えて、資源の列に残る object の参照、名前の索引と親子関係を次のとおり照合する。括弧内は identity。

| 登録順 | 番号 0（親なし） | 番号 1（番号 0 の子） |
|---|---|---|
| A1 → B2 | B′（B） | A1（A） |
| B2 → A1 | A′（A） | B2（B） |

- 循環修正後の再試行と各 LoadType の対応も個別に照合する。
- R2 着手時に [Scene System 計画](SCENE_SYSTEM_PROGRAM.md) の SS-5「後続の入力」に分離の判断と個別 HANDOFF を記録する。別の鎖に現れる同一 identity を禁止するかは Generate 側の検討に残す。寿命判断は Kernel に保つ。

## 4. 先行作業と合わせて進める候補

**起動と計測は既存計画に集約する。** [#402 の分担](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/d2371e5c7d41d581acad95cbe490b4c4972f0619/docs/handoff/BUILDSYSTEM_STANDALONE_ENTRY.md#L130-L146) は既存の公開処理を利用する。[#403 の供給範囲と利用目的](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/e1925aafe2d6068d67b56dfcacfbee182129a9dd/docs/handoff/SHARED_BUILD_SUPPLY_AND_PLAY_SCOPE.md#L283-L295) は Play 側の判断を扱う。R1 ではこれらの条件を変更しない。

- [AbstractApplicationInitializer](../../unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs) の設定解決、導入、終了処理は [既存の起動計画](RUNTIME_REFACTOR_CONTENT_DIRECTORY_STARTUP.md) と #402 の C1 で扱う。同期区間での `SealAddressables`、登録と初回 Scene の順、失敗時の片付け、終了通知を保つ。C2 の登録や C3 の assembly 分離まで一括で進めない。
- AssetManagement から計測・更新への依存を外す作業は #404 が所有する。R3・R4 では、計測を接続した場合と外した場合で結果と回収回数が変わらないことを、先行版の API に合わせて再確認する。

### R3　読み込んだ Scene と表現を一緒に管理する

[Content Directory 経路](../../unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.ContentDirectory.cs) は、Scene の台帳と別の辞書に representation を記録する。unload 後も辞書に値が残り得るため、現状は token の種類も確認して誤った再利用を防いでいる。既知の誤返却とは扱わない。

[AssetRegistry.LoadedScene](../../unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Internal/AssetRegistry.cs) に任意の表現を持たせる案。既存の token と世代の検査は残す。再利用できるのは、有効な同じ directory 登録で読み込んだ同じ identity・同じ表現の Scene に限る。差し替え・解放に加え、`UninstallContentDirectoryIfCurrent` が現登録を外した時にも、その登録の表現を失効させる。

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
