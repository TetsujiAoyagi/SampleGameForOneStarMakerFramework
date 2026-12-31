# 02　発見事項

[概要](00_SUMMARY.md) · [契約](01_CONTRACT_MATRIX.md) · [検証案](04_TEST_GAPS.md) · [棄却](06_REJECTED_FINDINGS.md)

対象は `b1a69bc42ad951b4ab057ea510b261486b9b90b9`。各行のリンクはこの版の行範囲に固定した。F 番号と検証案の T 番号は対応する。Confirmed は記載した入力での静的な到達性を指す。利用例にない入力、代役による例外注入、実機の頻度は区別した。期待値のうち規約に書かれていないものは改善案である。

| ID | 重大度 | 確度 | 種類 | 観測する事象 |
|---|---|---|---|---|
| [F01](#f01) | S1 | Confirmed | 実装不具合 | 閉鎖をまたいだ未完了の WaitService が破棄済み SceneBase を返す |
| [F02](#f02) | S1 | Confirmed | 明文化された契約の違反 | 遷移先を祖先待ち中に外しても Switch が成功し履歴に積む |
| [F03](#f03) | S1 | Confirmed | 明文化された契約の違反 | 同じ層の Start から未処理の要素を二重登録できる |
| [F04](#f04) | S2 | Confirmed | 実装不具合 | Start 失敗後に登録が残り、残りの要素に次の開始機会が届かない |
| [F05](#f05) | S2 | Probable | 暗黙の契約への依存 | 前の起動の Map 取得が次の初期化へ書き戻せる |
| [F06](#f06) | S1 | Probable | 実装不具合 | 一度も有効にならない生成物の Bind が回収されない |
| [F07](#f07) | S2 | Confirmed | 実装不具合 | 物理 unload の再試行成功後も Player のカメラが残る |
| [F08](#f08) | S2 | Probable | 実装不具合 | Player 単独撤去で親の飛行モデル参照が残り得る |
| [F09](#f09) | S2 | Confirmed | 実装不具合 | 別 View のカメラを Push すると戻せない登録が残る |
| [F10](#f10) | S2 | Confirmed | 実装不具合 | 古い Modifier ハンドルで次の登録を消せる |
| [F11](#f11) | S2 | Confirmed | 明文化された契約の違反 | 非同期 Rewind の重なりで表示と遷移中の印が収束しない |
| [F12](#f12) | S2 | Confirmed | 実装不具合 | VFX の失敗ログが投げると当該個体や終了時の回収が飛ぶ |
| [F13](#f13) | S2 | Confirmed | 実装不具合 | Flush 中の自己解除で Shutdown が中断する |
| [F14](#f14) | S2 | Confirmed | 設計上の弱点 | 撤回した Add の途中通知が合流者の成否を左右する |
| [F15](#f15) | S2 | Confirmed | ドキュメントの不整合 | SceneContext の受け渡しが公開例より遅い |
| [F16](#f16) | S2 | Probable | 実装不具合 | メニュー終了時に入力マップの復元が失敗すると再試行へ進めない |
| [F17](#f17) | S2 | Confirmed | 実装不具合 | Addressables の単体ロード失敗で操作ハンドルを返す経路がない |
| [F18](#f18) | S3 | Confirmed | ドキュメントの不整合 | 背面の入力遮断についてキーボードまで保証する記載が広すぎる |
| [F19](#f19) | S3 | Confirmed | ドキュメントの不整合 | TestObservation のテスト側にある Runtime 参照が依存図から欠落 |

<a id="f01"></a>

## F01　閉鎖をまたいだ未完了の WaitService が破棄済み SceneBase を返す

**S1 · Confirmed · 実装不具合**　関連 C03 C04　[T01](04_TEST_GAPS.md#t01)

**関係する型とメソッド**　`SceneInstance.WaitService<T> / WakeServiceWaiters / EndService / WaitServiceCore<T>`、`SceneDirector.Dispose`、`SceneKernelHost.Close`

**発生条件**　Scene S の `OnLoadedImpl` を保留し、既定 token の `WaitService<SceneBase>` を W1、W2 の順に登録し、それぞれ独立の継続で待つ。W1 の同期継続で Director を閉じる。

**実行順序**　保留解除 → SceneProjection.Apply(Added) → SceneInstance.PublishService → WakeServiceWaiters が列を退避 → W1.TrySetResult → W1 継続が SceneDirector.Dispose → Close が ScopeLeftBehind で S を破棄し PublishEnd → EndService → 復帰した外側ループが W2 に S を渡す。

**期待・現状・影響**　公開終了時点で未完の待ちは利用不可を返すのが安全。実際には W2 が破棄後に初めて成功する。同時点の TryGetService は false。初回アクセスから利用者が破棄済み参照を持つ。

**根本原因**　EndService は退避済みの列を見られず、WaitServiceCore は null と型だけを検査する。

**防御と反証**　通常 Remove は pump 内で破棄まで再帰しない。Dispose は残りの破棄と配信を同期で終える。公開時に全員の受領権が決まる解釈もあるが、XML が保護する既完了者と違い、W1 内で W2.Status は Pending。静的に確定できるのは破棄後の初回引渡し。同期性は下記 UniTask 固定版参照。

**既存テストの検出力**　[SceneBoundChildTests.cs L228–278](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneBoundChildTests.cs#L228-L278) は公開後の照会、[SceneEffectReentryTests.cs L202–225](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneEffectReentryTests.cs#L202-L225) は公開前の Remove。配信途中の W2 はない。

**最小案と副作用**　各 TrySetResult の直前に公開状態を再判定し、終了済みなら残りへ null を返す。既完了者は維持。通常 Remove で同時待ちの結果が分かれるため例外条件を XML に明記する。

**再発防止と動的検証**　EditMode で W1 内の W2.Status、Dispose 復帰時の破棄回数、W2 の SceneServiceUnavailableException を同時に検査。通常 Remove と token 取消を対照にする。

**実装・契約の根拠**

- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneStageRunner.cs L293–319](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneStageRunner.cs#L293-L319)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/ISceneInstance.cs L41–65](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/ISceneInstance.cs#L41-L65)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneProjection.cs L97–110](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneProjection.cs#L97-L110)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneLifetime.cs L185–235](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneLifetime.cs#L185-L235)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneLifetime.cs L249–288](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneLifetime.cs#L249-L288)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneDirector.cs L158–171](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneDirector.cs#L158-L171)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneKernelHost.cs L197–209](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneKernelHost.cs#L197-L209)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneKernelHost.cs L311–318](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneKernelHost.cs#L311-L318)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs L373–432](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs#L373-L432)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs L718–731](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs#L718-L731)

<a id="f02"></a>

## F02　遷移先を祖先待ち中に外しても Switch が成功し履歴に積む

**S1 · Confirmed · 明文化された契約の違反**　関連 C02 C05　[T02](04_TEST_GAPS.md#t02)

**関係する型とメソッド**　`SceneTransitions.Switch / RunAsync / AwaitAncestorsReady / CommitHistory`、`KernelGuards.CanTakeSlot`

**発生条件**　独立根 A は Ready。別の根 P は自身の Add があり、Active 公開後に OnStabled を保留。C は P の OnDemand 子。Director は開いたままで履歴の外部変更と表示失敗はない。

**実行順序**　Switch(A,C) → A 撤去 → C を Add → C が Ready → AwaitAncestorsReady が P.WhenReady 待ち → 外部で C の個体を Remove し終了まで待つ → P の保留解除 → P が Ready → CommitHistory → Completed。

**期待・現状・影響**　§5.5 なら Failed / AddTo、例外なし、履歴不変。実際は C の ToOutcome は Ready のまま、存在しない行き先への履歴が Pushed になる。遷移後の処理と戻り先が実体に合わない。

**根本原因**　要求の過去の成功と、祖先を含めた到着確定時の可用性を同一視している。通常の子撤去で履歴の版は変わらない。

**防御と反証**　Busy は遷移間だけ。必須の子の Remove 保留は OnDemand に及ばない。P の独立需要を残す。[SceneFlow.cs L47–64](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/Common/Scripts/SceneFlow/SceneFlow.cs#L47-L64) は次の遷移を抑止できるが履歴は戻せない。SampleGame の通常操作での同時撤去は未確認。

**既存テストの検出力**　[SceneRequestLifetimeTests.cs L375–404](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneRequestLifetimeTests.cs#L375-L404) が子先着を支える。[SceneTransitionsTests.cs L1012–1080](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneTransitionsTests.cs#L1012-L1080) は祖先失敗と子 Loading 中の撤去。[SceneTransitionsTests.cs L915–939](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneTransitionsTests.cs#L915-L939) の Ready 後 Director 閉鎖は別仕様。

**最小案と副作用**　祖先待ちを経た到着確定前に、要求が指す元の個体を再検査する。通常撤去なら AddTo 失敗、過去の ToOutcome は維持。名前で再検索すると新世代を誤採用する。閉鎖と Hide の既存仕様を保つ。

**再発防止と動的検証**　EditMode で P の Stabled を手動解放。C 終了と同名再入の両方で結果、履歴、Hide 1 回、Busy 解除を確認。

**実装・契約の根拠**

- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Transitions/SceneTransitions.cs L106–136](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Transitions/SceneTransitions.cs#L106-L136)
- [unity/Assets/Docs/Architecture/05-scene.md L264–278](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/Docs/Architecture/05-scene.md#L264-L278)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Transitions/SceneTransitions.cs L261–331](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Transitions/SceneTransitions.cs#L261-L331)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Transitions/SceneTransitions.cs L334–384](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Transitions/SceneTransitions.cs#L334-L384)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/KernelDefinitions.cs L150–157](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/KernelDefinitions.cs#L150-L157)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/KernelGuards.cs L28–52](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/KernelGuards.cs#L28-L52)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/KernelGuards.cs L358–365](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/KernelGuards.cs#L358-L365)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs L224–262](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs#L224-L262)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs L777–794](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs#L777-L794)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneLifetime.cs L71–100](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneLifetime.cs#L71-L100)

<a id="f03"></a>

## F03　同じ層の Start から未処理の要素を二重登録できる

**S1 · Confirmed · 明文化された契約の違反**　関連 C12 C13　[T03](04_TEST_GAPS.md#t03)

**関係する型とメソッド**　`UpdateCoordinator.RegisterElement`、`UpdateLayer.ActivatePendingRegistrations / Register / Contains / Unregister`

**発生条件**　同じ層の managed A、B をこの順に開始する。A.OnElementStart から一度だけ同一参照 B を同じ層へ直接登録する。

**実行順序**　pending を配列へ移し元を Clear → A を active にして Start → RegisterElement(B) が既存 handle を得る → 同層なので層間ガードを通過 → Contains は B を発見できず true で再登録 → 元の配列から B を開始 → 次回活性化でも B を追加 → 各 phase で二度実行。

**期待・現状・影響**　重複は false、Start と各 phase は一登録分が契約。現在は同じ handle の active 行が二つ残る。A から未処理 B を解除する変形では false が返り B が開始する。

**根本原因**　活性化中の未処理行が pending と active の両方から一時的に消える。registry の一意性は実行行の一意性を保証しない。

**防御と反証**　直接登録は仕様内。UpdateSystemRuntime が成功時に次の活性化を要求する。別層への重複拒否、実行バッファと構造変更の遅延はこの時点に効かない。再帰や別スレッドは不要。現行ゲームでの同一操作は未確認。

**既存テストの検出力**　[UpdateCoordinatorLayerScanTests.cs L179–213](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UpdateSystem/Core/UpdateCoordinatorLayerScanTests.cs#L179-L213) と [UpdateCoordinatorLayerScanTests.cs L261–298](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UpdateSystem/Core/UpdateCoordinatorLayerScanTests.cs#L261-L298) は層走査。[UpdateCoordinatorTests.cs L172–217](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UpdateSystem/Core/UpdateCoordinatorTests.cs#L172-L217) は Update 中の新規登録と自己解除。

**最小案と副作用**　活性化中の未処理 handle を層の所属検査と解除対象に含める。入れ子時に外側の記録を失わないこと。解除再登録時の順番と pending 数が変わり得る。

**再発防止と動的検証**　同層 A→B の再登録と解除を別ケースにし、二度活性化して Start、Update、LateUpdate を回数と順で検査。

**実装・契約の根拠**

- [docs/updater/UPDATER_CURRENT_SPEC.md L151–170](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/docs/updater/UPDATER_CURRENT_SPEC.md#L151-L170)
- [unity/Assets/OneStarMaker/Scripts/Runtime/UpdateSystem/Api/UpdateSystemRuntime.cs L37–59](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UpdateSystem/Api/UpdateSystemRuntime.cs#L37-L59)
- [unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/World/UpdateCoordinator.cs L128–165](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/World/UpdateCoordinator.cs#L128-L165)
- [unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/World/UpdateCoordinator.cs L250–275](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/World/UpdateCoordinator.cs#L250-L275)
- [unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Layers/UpdateLayer.cs L60–141](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Layers/UpdateLayer.cs#L60-L141)
- [unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Layers/UpdateLayer.cs L235–254](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Layers/UpdateLayer.cs#L235-L254)
- [unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Layers/UpdateLayer.cs L278–302](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Layers/UpdateLayer.cs#L278-L302)
- [unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Elements/UpdateElementRegistry.cs L13–59](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Elements/UpdateElementRegistry.cs#L13-L59)

<a id="f04"></a>

## F04　Start 失敗後に登録が残り、残りの要素に次の開始機会が届かない

**S2 · Confirmed · 実装不具合**　関連 C12 C14　[T04](04_TEST_GAPS.md#t04)

**関係する型とメソッド**　`UpdateSystemHost.TryConsumeActivationRequest`、`UpdateLayer.ActivatePendingRegistrations / RestoreActivationRemainder`、`UpdateCoordinator.UnregisterElement / ApplyStructuralChanges`

**発生条件**　安定した Director と通常の Host。native と共用しない A、B を同じ層に登録。A.OnElementStart が投げ、その後は新規登録も Scene Added もない。

**実行順序**　Host が要求を消費 → A を active に追加 → Start 例外 → 末尾を除去し B だけ pending に復元 → 例外伝播 → A の UnregisterElement は除去対象なしで false → 次フレームは要求なしで活性化を通らない。

**期待・現状・影響**　Start の例外伝播と当該フレーム中断は仕様。失敗した A の handle と強参照が残り、B は無関係な登録まで始まらない。A の TryGetHandle も成功する。

**根本原因**　層内の巻戻しに Coordinator の登録表と Host の要求が参加しない。入れ子で別要素を活性化した後に外側が投げると、末尾も本人とは限らない。

**防御と反証**　Tick 隔離は Start の外。構造変更で掃除するのは pendingRemovals にある行。Host 破棄、明示的な再登録、別の Added で状況は変わるため永久停止とはしない。

**既存テストの検出力**　[UpdateCoordinatorTests.cs L342–362](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UpdateSystem/Core/UpdateCoordinatorTests.cs#L342-L362) はテストが自ら Coordinator を再度呼び、A が Update されないことを確認。Host の要求と登録残留を見ない。

**最小案と副作用**　失敗行を handle で外し、未所属なら登録を回収。残りがあれば Host が再評価を要求する。失敗した A は自動再実行せず native 共有を維持する。

**再発防止と動的検証**　EditMode の Host で外部刺激のない次フレームに A の handle 不在と B の Start 1 回を検査。入れ子成功後の外側例外も加える。

**実装・契約の根拠**

- [unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Layers/UpdateLayer.cs L326–335](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Layers/UpdateLayer.cs#L326-L335)
- [docs/updater/UPDATER_CURRENT_SPEC.md L106–109](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/docs/updater/UPDATER_CURRENT_SPEC.md#L106-L109)
- [unity/Assets/OneStarMaker/Scripts/Runtime/UpdateSystem/Hosting/UpdateSystemHost.cs L60–106](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UpdateSystem/Hosting/UpdateSystemHost.cs#L60-L106)
- [unity/Assets/OneStarMaker/Scripts/Runtime/UpdateSystem/Hosting/UpdaterDriver.cs L23–47](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UpdateSystem/Hosting/UpdaterDriver.cs#L23-L47)
- [unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Layers/UpdateLayer.cs L111–163](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Layers/UpdateLayer.cs#L111-L163)
- [unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/World/UpdateCoordinator.cs L250–275](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/World/UpdateCoordinator.cs#L250-L275)
- [unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/World/UpdateCoordinator.cs L404–457](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/World/UpdateCoordinator.cs#L404-L457)
- [unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Elements/UpdateElementRegistry.cs L50–111](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Elements/UpdateElementRegistry.cs#L50-L111)

<a id="f05"></a>

## F05　前の起動の Map 取得が次の初期化へ書き戻せる

**S2 · Probable · 暗黙の契約への依存**　関連 C08 C09　[T05](04_TEST_GAPS.md#t05)

**関係する型とメソッド**　`AbstractApplicationInitializer.InitializeAfterSceneLoad / LoadSceneResourceMapAsync / ReleaseAll`、`FrameworkServiceSet.StartAsync`

**発生条件**　Editor の Addressables 互換経路。同じ static initializer を再利用し、停止前の Map 取得が次の Before 後に成功して継続を実行できることが前提。

**実行順序**　A の InitializeAfterSceneLoad が panel 待ちを終え Map を要求 → ReleaseAll が A の CTS を取消し field を消去 → B の Before が別の管理と CTS を置く → A の LoadSceneResourceMapAsync が成功 → 共通 field に代入 → null 検査を通り B のサービスへ A の token を渡す。

**期待・現状・影響**　B の Map とサービスは B の起動のみが公開すべき。A の成功値を書ける。DebugSocket 無効なら StartAsync は同期復帰し、少なくとも派生 hook へ進み得る。後続の初期化全体の成否は未確定。

**根本原因**　Map は AssetOwner.App で token を渡さず取得し、await 式を共有 field に直接代入する。管理と CTS の有無では起動回を識別できない。

**防御と反証**　[AbstractApplicationInitializer.cs L576–594](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs#L576-L594) の停止判定は例外経路。[13-resource-system.md L866–872](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/Docs/Architecture/13-resource-system.md#L866-L872) の旧世代拒否は Scene ロード対象。同期 PlayerResources は対象外。Content では先に登録解除されることもあり成功を仮定しない。旧計画でも一般アセットの停止は対象外だった。

**既存テストの検出力**　[BeforeSceneLoadServiceStagingTests.cs L337–401](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Bootstrap/BeforeSceneLoadServiceStagingTests.cs#L337-L401) は停止した UICommon の遅い失敗と次の起動。Map の遅い成功ではない。

**最小案と副作用**　起動時の CTS と管理を捕捉し、Map はローカルで受けて現行回だけ公開する。待ちへ token を渡し、確定後の失効なら元の発行元へ個別返却。次回の管理に ReleaseAll してはならない。

**再発防止と動的検証**　EditMode の同一 initializer で成功を遅延。次に Domain Reload 無効の連続 Play で旧成功が復帰可能か観測する。再現しなければ実運用の優先度を下げる。

**実装・契約の根拠**

- [unity/Assets/SampleGame/DependOnAll/AppInitializer.cs L36–91](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/DependOnAll/AppInitializer.cs#L36-L91)
- [unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs L181–191](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs#L181-L191)
- [unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs L268–275](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs#L268-L275)
- [unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs L369–428](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs#L369-L428)
- [unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs L1141–1165](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs#L1141-L1165)
- [unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs L1245–1317](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs#L1245-L1317)
- [unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.PendingAssets.cs L35–61](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.PendingAssets.cs#L35-L61)
- [unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/FrameworkServiceSet.cs L60–83](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/FrameworkServiceSet.cs#L60-L83)
- [unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/BootstrapSourcePolicy.cs L94–127](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/BootstrapSourcePolicy.cs#L94-L127)

<a id="f06"></a>

## F06　一度も有効にならない生成物の Bind が回収されない

**S1 · Probable · 実装不具合**　関連 C07 C10　[T06](04_TEST_GAPS.md#t06)

**関係する型とメソッド**　`AssetManagement.InstantiateContentAsync / NotifyGameObjectDestroyed`、`AssetReleaseOnDestroy.OnDestroy`、`ContentDirectorySession.CloseAsync`

**発生条件**　Content の非アクティブな prefab を InstantiateContentAsync で生成し、一度も active にせず破棄。ほかの live token はない。

**実行順序**　Prefab の loadable を DirectoryInstance が保持 → SessionInstance を発行 → Bind(instance) を台帳へ計上 → 通知 component を追加し GO だけ返す → Destroy → OnDestroy がなければ NotifyGameObjectDestroyed へ届かない → CloseAsync が live token を検出。

**期待・現状・影響**　破棄済みなら取得を一度返し close できるべき。現経路では ResourcesInUse が残り得る。手元に個別返却用 handle がなく、Scene の自動回収も別の辞書。

**根本原因**　未活性のまま破棄できる API で、確定後の回収を MonoBehaviour.OnDestroy のみに委ねる。Unity 6000.6 の仕様は下記参照。

**防御と反証**　待機中の Bind 偽 null 防御は取得確定前だけ。[AssetManagement.cs L398–414](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.cs#L398-L414) の全終了で回収され得る。[24-rendering-system.md L415](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/Docs/Architecture/24-rendering-system.md#L415) の VFX 側補完は別台帳。通常の disable だけでは寿命終了でない。既知の未実証候補で、SampleGame の通常導線では未確認。

**既存テストの検出力**　[AssetReleaseTests.cs L177–221](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/AssetManagement/AssetReleaseTests.cs#L177-L221) [AssetReleaseTests.cs L411–428](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/AssetManagement/AssetReleaseTests.cs#L411-L428) は通知を直接呼ぶ。[ContentDirectorySessionTests.cs L297–328](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Editor/Build/ContentDirectorySessionTests.cs#L297-L328) は明示返却。[AssetLoadLifetimeTests.cs L46–66](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/AssetManagement/AssetLoadLifetimeTests.cs#L46-L66) は確定前。

**最小案と副作用**　GO 所有の生存確認を台帳側にも置き、偽 null になった ID のみ既存の冪等な返却に合流させる。常時全走査の費用と通知競合に注意。非活性での生成自体を禁じる変更は互換性に影響する。

**再発防止と動的検証**　PlayMode で未活性、過去に有効、一時 disable の三条件を比較。破棄反映後の Bind 件数、発行元返却回数、close 成否を同時に観測する。

**実装・契約の根拠**

- [unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Abstractions/AssetOwner.cs L46–56](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Abstractions/AssetOwner.cs#L46-L56)
- [unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/IAssetManagement.cs L57–63](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/IAssetManagement.cs#L57-L63)
- [unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/UnityContentDirectoryBackend.cs L66–78](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/UnityContentDirectoryBackend.cs#L66-L78)
- [unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/UnityContentDirectoryBackend.cs L104–118](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/UnityContentDirectoryBackend.cs#L104-L118)
- [unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/ContentDirectorySession.cs L531–570](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/ContentDirectorySession.cs#L531-L570)
- [unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.ContentDirectory.cs L270–289](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.ContentDirectory.cs#L270-L289)
- [unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.cs L553–565](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.cs#L553-L565)
- [unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Components/AssetReleaseOnDestroy.cs L10–19](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Components/AssetReleaseOnDestroy.cs#L10-L19)
- [unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.cs L421–428](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.cs#L421-L428)
- [unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Internal/AssetRegistry.cs L150–155](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Internal/AssetRegistry.cs#L150-L155)
- [unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Internal/AssetRegistry.cs L181–197](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Internal/AssetRegistry.cs#L181-L197)

<a id="f07"></a>

## F07　物理 unload の再試行成功後も Player のカメラが残る

**S2 · Confirmed · 実装不具合**　関連 C06 C15　[T07](04_TEST_GAPS.md#t07)

**関係する型とメソッド**　`PlayerScene.BindGameplayCamera / OnAfterUnLoadedImpl / Dispose(bool)`、`SceneReleaseHolds.Release`、`ICameraSystem.ReleaseManagedCamera`

**発生条件**　PlayerScene が MainView に Gameplay 用カメラを積んだ後、実体の unload が一度失敗し、アプリを継続したまま RetryRelease が成功する。

**実行順序**　BindGameplayCamera → CreateManagedCamera と Push → PreUnLoad → PhysicalUnload 失敗 → 名前を隔離 → RetryRelease が実体を再度 unload → ScopeRelease → Dispose(bool) → 同名を受理可能にする。

**期待・現状・影響**　次の個体を作る前に旧エントリと managed camera を返したい。Pop と ReleaseManagedCamera は OnAfterUnLoadedImpl だけ。再試行の成功後も旧登録が MainView に残り、新規 Player の Pop 時に再選出される余地がある。

**根本原因**　Game が実体 unload の成功後にしか通らない hook を、App 常駐サービスの唯一の返却点にした。

**防御と反証**　RetryRelease で After を呼ばないのは仕様。Dispose は入力と rig を外すがカメラを返さない。App 終了時の全解体はゲーム中の再入に間に合わない。通常成功時は返せる。F09 と異なり Push は成功している。

**既存テストの検出力**　[SceneReleaseRetryTests.cs L46–85](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneReleaseRetryTests.cs#L46-L85) は After 省略と Dispose を明示検査。[CameraViewTests.cs L238–269](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Camera/CameraViewTests.cs#L238-L269) は追加 View の解放。実際の Player 所有物を組み合わせていない。

**最小案と副作用**　PlayerScene のカメラ返却を冪等な関数にし After と Dispose から呼ぶ。先に field を切り離し Pop と backend 返却の片方の例外で他方を飛ばさない。終了中に既に camera host が消えた経路も区別する。

**再発防止と動的検証**　EditMode で unload を一度失敗させ、再試行後の深さと managed 数が入場前に戻ること、再入退場で旧カメラが勝たないことを検査。

**実装・契約の根拠**

- [unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.cs L75–86](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.cs#L75-L86)
- [unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.cs L100–146](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.cs#L100-L146)
- [unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.cs L216–233](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.cs#L216-L233)
- [unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Abstractions/ICameraSystem.cs L15–30](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Abstractions/ICameraSystem.cs#L15-L30)
- [unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Abstractions/ICameraSystem.cs L49–53](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Abstractions/ICameraSystem.cs#L49-L53)
- [unity/Assets/Docs/Architecture/05-scene.md L792–793](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/Docs/Architecture/05-scene.md#L792-L793)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs L1484–1494](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs#L1484-L1494)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneReleaseHolds.cs L167–205](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneReleaseHolds.cs#L167-L205)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneStageRunner.cs L90–104](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneStageRunner.cs#L90-L104)
- [unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Stacking/CameraStack.cs L90–105](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Stacking/CameraStack.cs#L90-L105)
- [unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Cinemachine/CinemachineCameraBackend.cs L93–113](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Cinemachine/CinemachineCameraBackend.cs#L93-L113)

<a id="f08"></a>

## F08　Player 単独撤去で親の飛行モデル参照が残り得る

**S2 · Probable · 実装不具合**　関連 C04 C16　[T08](04_TEST_GAPS.md#t08)

**関係する型とメソッド**　`PlayerScene.BootstrapAsync / OnAfterUnLoadedImpl`、`InGameSession.RegisterFlight / UnregisterFlight`、`SessionWorldStreamingDriver.RunLoopAsync`

**発生条件**　親 InGameSession が Ready で飛行登録・距離更新済み。PlayerScene だけ通常撤去し、親と距離更新を残す。実体 unload で _flyer が Unity の偽 null になる場合。

**実行順序**　BootstrapAsync → PlayerWorldReadySequence.Run が RegisterFlight → Pre で入力・rig を外し取消 → 実体 unload → After で _flyer != null が偽 → UnregisterFlight を通らない → 親が IFlightReadModel 経由で Position を読む。

**期待・現状・影響**　親の Focus は未登録へ戻るべき。古い interface 参照が残ると transform 参照が失敗し得る。RunLoopAsync は例外を記録して抜け、_loopCts が残れば Start は再開を拒む。

**根本原因**　参照同一性による登録解除に、Unity 実体の生存条件を課している。F07 と違い After 自体は呼ばれる。

**防御と反証**　[SceneFailureReclaimTests.cs L334–364](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneFailureReclaimTests.cs#L334-L364) に Ready 親を残す必須子の往復がある。[PlayerScene.cs L202–209](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.cs#L202-L209) の通常の Title 移動と [InGameSessionScene.cs L144–157](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/InGameSessionScene.cs#L144-L157) の親終了は緩和。単独撤去の標準操作と実際の例外は未確認。親の ReferenceEquals は旧登録が新登録を消さないために妥当。

**既存テストの検出力**　[PlayerWorldReadySequenceTests.cs L15–62](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/Tests/Streaming/PlayerWorldReadySequenceTests.cs#L15-L62) は登録側の非 Unity 代役。[ReferenceFlightWiringTests.cs L114–126](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/Tests/App/ReferenceFlightWiringTests.cs#L114-L126) は rig。実体破棄後の親からの読みを見ない。

**最小案と副作用**　登録時の interface 参照を保持し、Pre の取消後かつ実体消失前に同一の登録だけを外す。Dispose も同じ処理を通す。準備中の再登録と新世代の誤解除に注意。

**再発防止と動的検証**　PlayMode で子単独撤去後に親の Flight・Focus が空になることを確認し、再追加後に実際の Tick が再開するまで観測する。

**実装・契約の根拠**

- [unity/Assets/OneStarMakerCommon/SceneMap/PlayerScene.asset L15–28](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMakerCommon/SceneMap/PlayerScene.asset#L15-L28)
- [unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.cs L100–145](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.cs#L100-L145)
- [unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.cs L236–264](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.cs#L236-L264)
- [unity/Assets/SampleGame/InGame/InGameSession/Streaming/Runtime/PlayerReady/PlayerWorldReadySequence.cs L33–46](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/Streaming/Runtime/PlayerReady/PlayerWorldReadySequence.cs#L33-L46)
- [unity/Assets/SampleGame/InGame/InGameSession/IInGameSessionServices.cs L66–70](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/IInGameSessionServices.cs#L66-L70)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneStageRunner.cs L159–174](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneStageRunner.cs#L159-L174)
- [unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/FlyController.cs L32–39](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/FlyController.cs#L32-L39)
- [unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/FlyController.cs L131–142](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/FlyController.cs#L131-L142)
- [unity/Assets/SampleGame/InGame/InGameSession/InGameSessionScene.cs L33–39](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/InGameSessionScene.cs#L33-L39)
- [unity/Assets/SampleGame/InGame/InGameSession/InGameSessionScene.cs L93–108](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/InGameSessionScene.cs#L93-L108)
- [unity/Assets/SampleGame/InGame/InGameSession/Streaming/Runtime/Distance/SessionWorldStreamingDriver.cs L119–198](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/Streaming/Runtime/Distance/SessionWorldStreamingDriver.cs#L119-L198)

<a id="f09"></a>

## F09　別 View のカメラを Push すると戻せない登録が残る

**S2 · Confirmed · 実装不具合**　関連 C15　[T09](04_TEST_GAPS.md#t09)

**関係する型とメソッド**　`CameraStack.Push`、`CameraView.OnActiveCameraChanged`、`CinemachineCameraBackend.SetActiveCamera / EnsureCameraBelongsToView`

**発生条件**　同じ CameraSystem の追加 View B で生成した有効なカメラ X を、誤って MainView A の勝者となる層に Push する。B は維持。

**実行順序**　CameraStack.Push が行を追加 → 勝者を X に更新 → ActiveCameraChanged を同期発行 → CameraView.OnActiveCameraChanged → SetActiveCamera が DefaultBlend を変更 → EnsureCameraBelongsToView が例外 → ハンドル返却へ届かない。

**期待・現状・影響**　不正入力なら拒否し旧状態を維持するべき。現状は論理勝者 X と backend の勝者がずれ、呼び手は Pop 不能。正常なカメラを重ねて外しても X を再選択し得る。

**根本原因**　所有権を示すハンドルの返却前に、失敗し得る外部通知を確定済み状態で行う。公開 CameraStack に投げる購読者を付けても成立。

**防御と反証**　誤配自体は呼び手のミス。欠陥は拒否後の残留。MainView は解放不可。[CinemachineCameraBackend.cs L138–174](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Cinemachine/CinemachineCameraBackend.cs#L138-L174) の managed camera 解放はスタックに作用しない。[PlayerScene.cs L216–233](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.cs#L216-L233) の通常配線は同じ View。

**既存テストの検出力**　[FakeCameraBackend.cs L115–118](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Camera/FakeCameraBackend.cs#L115-L118) は記録のみ。[CinemachineBackendTests.cs L121–145](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Camera/CinemachineBackendTests.cs#L121-L145) は正しい組。[CameraViewTests.cs L42–77](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Camera/CameraViewTests.cs#L42-L77) は通常の勝者変更。

**最小案と副作用**　所有 View を追加前に検査し、通知失敗時は新しい登録 ID だけ戻し、必要なら旧勝者を再同期する。再入で作られた別の行を消さず、二次例外で最初の失敗を隠さない。

**再発防止と動的検証**　EditMode の実 Backend で 2 View を交差。例外後の深さ、勝者、blend、次の正常な Push/Pop を確認。投げる購読者の小テストも置く。

**実装・契約の根拠**

- [unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Abstractions/ICameraView.cs L19–21](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Abstractions/ICameraView.cs#L19-L21)
- [unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Core/CameraSystem.cs L52–79](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Core/CameraSystem.cs#L52-L79)
- [unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Core/CameraSystem.cs L162–201](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Core/CameraSystem.cs#L162-L201)
- [unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Core/CameraView.cs L46–51](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Core/CameraView.cs#L46-L51)
- [unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Core/CameraView.cs L67–71](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Core/CameraView.cs#L67-L71)
- [unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Core/CameraView.cs L139–143](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Core/CameraView.cs#L139-L143)
- [unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Stacking/CameraStack.cs L68–105](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Stacking/CameraStack.cs#L68-L105)
- [unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Stacking/CameraStack.cs L145–163](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Stacking/CameraStack.cs#L145-L163)
- [unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Cinemachine/CinemachineCameraBackend.cs L230–256](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Cinemachine/CinemachineCameraBackend.cs#L230-L256)
- [unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Cinemachine/CinemachineCameraBackend.cs L475–481](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Cinemachine/CinemachineCameraBackend.cs#L475-L481)

<a id="f10"></a>

## F10　古い Modifier ハンドルで次の登録を消せる

**S2 · Confirmed · 実装不具合**　関連 C17　[T10](04_TEST_GAPS.md#t10)

**関係する型とメソッド**　`CameraModifierStack.AddModifier / Apply / RemoveModifier`、`CameraModifierHandle.Dispose`

**発生条件**　同一の補正 M を自動終了後に再利用し、旧ハンドルを後で Dispose する。重複した同時登録は不要。

**実行順序**　h1 = AddModifier(M) → Apply で false、M を除去 → h2 = AddModifier(M) → h1.Dispose → RemoveModifier が List.Remove(M) → 次の Apply。

**期待・現状・影響**　h1 は既に終了した自身の登録だけに作用するべき。現在は h2 が消え、M の通算呼出しは 2 回のはずが 1 回。別の変形として M が Apply 中に自己 Dispose して false を返すと、RemoveAt(i) は後続を消すか範囲外になる。

**根本原因**　登録の識別子を補正オブジェクトと現在位置で代用し、自動終了と明示解除を一回分の登録へ集約していない。

**防御と反証**　ハンドルの二重 Dispose 防止は旧 h1 の初回には効かない。View 全体解放前に成立。[CameraStack.cs L82–105](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Stacking/CameraStack.cs#L82-L105) の通常カメラの ID は別機構。

**既存テストの検出力**　[CameraModifierTests.cs L54–110](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Camera/CameraModifierTests.cs#L54-L110) は自動除去と手動解除を分離。[CameraModifierTests.cs L187–196](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Camera/CameraModifierTests.cs#L187-L196) の SingleUseModifier を同一参照で使えば差が出る。

**最小案と副作用**　登録 ID 単位で無効化し、Apply 中は失効行を飛ばし、末尾で回収する。追加要素の初回適用時点とフレームごとの割当増に注意。

**再発防止と動的検証**　EditMode で同一参照の再登録、自己解除し false、後続 B の 1 回適用、古いハンドルの再 Dispose を検査。

**実装・契約の根拠**

- [unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Modifiers/CameraModifierStack.cs L16–74](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Modifiers/CameraModifierStack.cs#L16-L74)
- [unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Modifiers/CameraModifierHandle.cs L15–44](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Modifiers/CameraModifierHandle.cs#L15-L44)
- [unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Modifiers/ICameraPoseModifier.cs L16–21](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Modifiers/ICameraPoseModifier.cs#L16-L21)
- [unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Core/CameraView.cs L74–103](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Core/CameraView.cs#L74-L103)
- [unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Hosting/CameraSystemUpdateElement.cs L65–74](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Hosting/CameraSystemUpdateElement.cs#L65-L74)

<a id="f11"></a>

## F11　非同期 Rewind の重なりで表示と遷移中の印が収束しない

**S2 · Confirmed · 明文化された契約の違反**　関連 C18　[T11](04_TEST_GAPS.md#t11)

**関係する型とメソッド**　`BehaviorRunner.RunInternalAsync / ApplyInterruptPolicyAsync / RewindAsync / SetTransitioningFalseIfIdle`

**発生条件**　同じ Runner の InterruptPolicy.Rewind。A は非同期逆再生を持つ。メインスレッドだけで、B と C の外部 token は有効。

**実行順序**　A 実行中 → B が A を取消し Done を待つ → A の finally は割込中で A の情報を残す → B が逆再生 R1 を待つ → C が同じ A の R2 を開始 → R2 完了、C を登録して同期完了 → 最後に R1 を完了。

**期待・現状・影響**　最後の安定値に収束し IsTransitioning が false になるべき。C の完了時は深さ 1 で C が残る。B は世代違いで戻り、C.Done と A.Done が違うため消せない。全 Run 完了後も true。R1 が最後に style を書けば表示も巻き戻る。

**根本原因**　世代比較は後続 Execute を止めるが、逆再生の CTS はローカルで次回から止められず、割込深さと active の所有者がずれる。

**防御と反証**　通常の UniTaskCompletionSource は完了後に再度待てる。同期限定の明文はない。[ConfirmDialogView.cs L63–98](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/OutGame/ConfirmDialog/ConfirmDialogView.cs#L63-L98) は Rewind 使用例だが、この画面で同じ三連操作を再現したとは扱わない。UI-SP の通常動作との混同を避けた。

**既存テストの検出力**　[BehaviorRunnerConvergenceTests.cs L84–118](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UISystem/BehaviorRunnerConvergenceTests.cs#L84-L118) [BehaviorRunnerRewindTests.cs L21–55](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UISystem/BehaviorRunnerRewindTests.cs#L21-L55) は [ManualBehavior.cs L88–93](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UISystem/TestDoubles/ManualBehavior.cs#L88-L93) の同期逆再生で待ち順が逆転しない。

**最小案と副作用**　逆再生にも所有者と完了を持たせ、旧書込みの取消・終了を待って次を開始。古い取消 catch の SnapToEnd にも世代検査。中断非協力的な演出で待ちが延びる。

**再発防止と動的検証**　独立した R1、R2 のゲートと可視値を用意。修正後の直列実装でも待ち合わせが止まらないよう、同時逆再生の禁止または旧書込み無効化と最終値・false・次要求を観測。

**実装・契約の根拠**

- [unity/Assets/Docs/Architecture/06-ui.md L492–502](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/Docs/Architecture/06-ui.md#L492-L502)
- [unity/Assets/Docs/Architecture/06-ui.md L510–521](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/Docs/Architecture/06-ui.md#L510-L521)
- [unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/IRewindableBehavior.cs L9–19](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/IRewindableBehavior.cs#L9-L19)
- [unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/BehaviorRunner.cs L77–102](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/BehaviorRunner.cs#L77-L102)
- [unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/BehaviorRunner.cs L143–246](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/BehaviorRunner.cs#L143-L246)
- [unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/BehaviorRunner.cs L249–293](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/BehaviorRunner.cs#L249-L293)
- [unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/BehaviorRunner.cs L315–345](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/BehaviorRunner.cs#L315-L345)
- [unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/BehaviorRunner.cs L372–401](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/BehaviorRunner.cs#L372-L401)
- [unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/TransitionBinder.cs L48–55](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/TransitionBinder.cs#L48-L55)

<a id="f12"></a>

## F12　VFX の失敗ログが投げると当該個体や終了時の回収が飛ぶ

**S2 · Confirmed · 実装不具合**　関連 C19 C23　[T12](04_TEST_GAPS.md#t12)

**関係する型とメソッド**　`VfxHandle.AdvanceStopping / Fail / ReportFailure / Release`、`VfxSystem.Tick / LogHandleFailure / DisposeSceneSubscription / Dispose`

**発生条件**　停止待ちの二個体。先頭の HasAliveParticles と、そこで使う `ILogger<VfxSystem>` の一回目の Log が順に投げる。または Dispose 時に購読解除と診断がともに投げる。

**実行順序**　Tick → ApplyFrame → AdvanceStopping → Fail → ReportFailure → LogHandleFailure が投げ Release 前に脱出 → 外側が捕捉し二件目へ。終了経路では _disposed 設定 → DisposeSceneSubscription の catch 内で LogError が投げ ReleaseAll に届かない。

**期待・現状・影響**　失敗個体をその場で回収し残りを処理すべき。Tick の先頭は Stopping に残る。終了時は全件回収に入れず、二回目の Dispose も早期 return。

**根本原因**　失敗記録を資源返却より先に置き、診断自体の失敗を全経路で隔離していない。

**防御と反証**　LogTickFailure は後続を救う。次 Tick や [VfxRuntimeHost.cs L185–209](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Vfx/Implements/VfxRuntimeHost.cs#L185-L209) の backend 破棄で緩和し得るが、当該 handle の個別返却は補えない。標準 logger の発生頻度や恒久的 native 漏れは断定しない。

**既存テストの検出力**　[VfxSystemTickAllocationTests.cs L127–154](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Rendering/Vfx/VfxSystemTickAllocationTests.cs#L127-L154) [VfxSystemTickAllocationTests.cs L182–208](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Rendering/Vfx/VfxSystemTickAllocationTests.cs#L182-L208) は同じ二重失敗を注入し二件目だけを検査。[VfxSystemSceneLifecycleFaultTests.cs L82–106](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Rendering/Vfx/VfxSystemSceneLifecycleFaultTests.cs#L82-L106) は解除の例外だけ。

**最小案と副作用**　診断を非送出に統一し finally で当該個体を返す。解除と一括回収を独立に進める。失敗ログの二重記録や backend Destroy の再試行を増やさない。

**再発防止と動的検証**　既存の ThrowOnceLogger を両経路に使用し、同じ Tick 内の両者の Destroy 数、再 Dispose 後の LiveInstanceCount を検査。

**実装・契約の根拠**

- [unity/Assets/Docs/Architecture/24-rendering-system.md L397–405](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/Docs/Architecture/24-rendering-system.md#L397-L405)
- [unity/Assets/Docs/Architecture/24-rendering-system.md L427–434](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/Docs/Architecture/24-rendering-system.md#L427-L434)
- [unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Vfx/Implements/VfxHandle.cs L217–231](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Vfx/Implements/VfxHandle.cs#L217-L231)
- [unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Vfx/Implements/VfxHandle.cs L273–297](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Vfx/Implements/VfxHandle.cs#L273-L297)
- [unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Vfx/Implements/VfxHandle.cs L378–394](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Vfx/Implements/VfxHandle.cs#L378-L394)
- [unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Vfx/Implements/VfxSystem.cs L331–355](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Vfx/Implements/VfxSystem.cs#L331-L355)
- [unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Vfx/Implements/VfxSystem.cs L393–408](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Vfx/Implements/VfxSystem.cs#L393-L408)
- [unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Vfx/Implements/VfxSystem.cs L616–647](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Vfx/Implements/VfxSystem.cs#L616-L647)
- [unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Vfx/Implements/VfxSystem.cs L674–680](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Vfx/Implements/VfxSystem.cs#L674-L680)

<a id="f13"></a>

## F13　Flush 中の自己解除で Shutdown が中断する

**S2 · Confirmed · 実装不具合**　関連 C20　[T13](04_TEST_GAPS.md#t13)

**関係する型とメソッド**　`AppTelemetry.Shutdown / RemoveSink`、`TelemetrySinkRegistry.FlushAndClear`、`ITelemetrySink.Flush`

**発生条件**　公開 AddSink で A、B を登録。A.Flush が同じスレッドで RemoveSink(this) を呼ぶ。外部実装に自己解除禁止の記載はない。

**実行順序**　ReleaseAll → AppTelemetry.Shutdown → TelemetrySinkRegistry.FlushAndClear が lock 内で List を列挙 → A が自己解除 → 同じ lock に再入しリスト更新 → 次の MoveNext が InvalidOperationException。

**期待・現状・影響**　全登録を flush して解除し alert をリセットしたい。B の flush、Clear、snapshot の空化、AlertStream.Reset に到達できない。残った B と購読者が同じドメインの次回へ残り得る。

**根本原因**　Write は snapshot を使うが Shutdown は可変リストを列挙する。catch は Flush 本体のみで列挙子の例外を含まない。

**防御と反証**　通常の Flush 例外は捕捉済み。[JsonFileTelemetrySink.cs L223–233](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/Telemetry/JsonFileTelemetrySink.cs#L223-L233) の標準 sink は自己解除しない。停止処理の末尾なので先行する Scene・Asset 回収を阻害したとはいえない。再度 Shutdown すれば残りを回収できる場合がある。

**既存テストの検出力**　[BeforeSceneLoadServiceStagingTests.cs L195–209](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Bootstrap/BeforeSceneLoadServiceStagingTests.cs#L195-L209) の FlushSink は観測用。[TelemetryClockTests.cs L114–135](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Foundation/TelemetryClockTests.cs#L114-L135) は時計の切替。自己解除を合成していない。

**最小案と副作用**　lock 内では対象を退避して登録を切り離し、外で個別に flush。alert reset を保証する。Flush 中の新規追加を次の寿命に残すか拒否するかを決める。所有権未定の sink の一律 Dispose は避ける。

**再発防止と動的検証**　自己解除、単純例外、追加、再 shutdown を分け、B の回数、次の Write、旧 alert 通知ゼロを確認。静的状態はテストごとに復元。

**実装・契約の根拠**

- [unity/Assets/OneStarMaker/Scripts/Foundation/Telemetry/AppTelemetry.cs L184–209](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/Telemetry/AppTelemetry.cs#L184-L209)
- [unity/Assets/OneStarMaker/Scripts/Foundation/Telemetry/AppTelemetry.cs L480–537](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/Telemetry/AppTelemetry.cs#L480-L537)
- [unity/Assets/OneStarMaker/Scripts/Foundation/Telemetry/AppTelemetry.cs L601–613](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/Telemetry/AppTelemetry.cs#L601-L613)
- [unity/Assets/OneStarMaker/Scripts/Foundation/Telemetry/ITelemetrySink.cs L11–23](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/Telemetry/ITelemetrySink.cs#L11-L23)
- [unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs L1315–1321](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs#L1315-L1321)

<a id="f14"></a>

## F14　撤回した Add の途中通知が合流者の成否を左右する

**S2 · Confirmed · 設計上の弱点**　関連 C02 C21　[T14](04_TEST_GAPS.md#t14)

**関係する型とメソッド**　`SceneKernel.Withdraw / FailForward`、`SceneStageRunner.PreLoad / ReportLoadStart / Run`

**発生条件**　A が同期 IProgress を指定し PreLoad で待つ。B が合流。A の撤回結果を受けて A 側が通知先を閉じ、以後の Report が ObjectDisposedException を投げる。

**実行順序**　A だけ Withdrawn → B の需要で生成継続 → PreLoad 解放 → ReportLoadStart が作成者の PreLoadCompleted を発行 → 例外を Run が段失敗へ変換 → FailForward で個体が失敗し B も Ready になれない。

**期待・現状・影響**　撤回済みの待ち手と独立して B の需要を継続できる方が安全。現状は A 側の通知先の寿命が、B の成功に必要になる。通知が投げなければ B は成功可能。

**根本原因**　要求の取消登録は破棄する一方、SceneAddCall.Progress は生成の側に残る。途中通知には作成要求の決着状態を使わない。

**防御と反証**　作成者だけに通知し、途中例外を失敗にするのは現行仕様。Completed を抑止する規則も守っている。撤回後の全通知禁止は明文化されていないので設計上の弱点。非同期配送型の Progress には同じ例外伝播を仮定しない。

**既存テストの検出力**　[SceneDirectorMiscTests.cs L195–205](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneDirectorMiscTests.cs#L195-L205) [SceneDirectorMiscTests.cs L281–315](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneDirectorMiscTests.cs#L281-L315) は同じ合流と撤回だが、作成者について Completed の件数を確認する。途中で投げない。

**最小案と副作用**　最小案は作成者の通知先を生成完了まで生かす必要を XML で明示すること。独立性を強めるなら撤回確定後の途中通知を切る。後者は観測件数が変わる。合流者への振替えはしない。

**再発防止と動的検証**　InlineProgress で全 phase と発生時の要求状態を記録。現行の段失敗をまず固定し、選択した保証に対して B の結果と未撤回対照を検査。

**実装・契約の根拠**

- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneRequest.cs L346–364](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneRequest.cs#L346-L364)
- [unity/Assets/Docs/Architecture/05-scene.md L762–770](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/Docs/Architecture/05-scene.md#L762-L770)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneNode.cs L12–33](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneNode.cs#L12-L33)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneNode.cs L56–60](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneNode.cs#L56-L60)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs L315–328](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs#L315-L328)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneProjection.cs L305–322](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneProjection.cs#L305-L322)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneStageRunner.cs L63–80](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneStageRunner.cs#L63-L80)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneStageRunner.cs L256–270](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneStageRunner.cs#L256-L270)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneKernelHost.cs L169–185](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneKernelHost.cs#L169-L185)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs L1463–1481](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs#L1463-L1481)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs L1510–1518](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs#L1510-L1518)

<a id="f15"></a>

## F15　SceneContext の受け渡しが公開例より遅い

**S2 · Confirmed · ドキュメントの不整合**　関連 C22　[T15](04_TEST_GAPS.md#t15)

**関係する型とメソッド**　`SceneStageRunner.PreLoad`、`SceneBase.ExecutePreLoad / OnPreLoadedImpl / SetContext`

**発生条件**　新規の InGame に StageId 3 を持つ Context を Add で渡し、公開例どおり OnPreLoadedImpl で Consume する。既存個体への合流は不要。

**実行順序**　SceneAddCall が保持 → PreLoad → ExecutePreLoad → OnPreLoadedImpl が未設定の Context を読む → hook 復帰後に SetContext。

**期待・現状・影響**　公開例では 3 を読む想定だが、実際は null から既定の 1 が選ばれる。資源の選択を PreLoad で行う利用者は誤った設定で進む。

**根本原因**　XML と利用例が、現在の注入点より早い利用を案内している。

**防御と反証**　同期完了でも hook の中の読みが先。[SeasonMajorEventScene.cs L139–150](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/World/SeasonMajorEventScene.cs#L139-L150) の後段利用は別。研究記録にも既出で、注入を早める仕様採用とは扱わない。

**既存テストの検出力**　[SceneEffectReentryTests.cs L228–267](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneEffectReentryTests.cs#L228-L267) は Loaded で値を照合するため、PreLoad の例とは観測点が違う。

**最小案と副作用**　互換性を優先し例と XML を OnLoadedImpl に合わせる案。PreLoad が要件なら別判断として hook 前に注入し、失敗時の消費と初期状態の変化を検討する。

**再発防止と動的検証**　新規、合流、祖先自動生成で Pre と Loaded の Get を比較し、後で Consume が一回だけ成立するか確認。

**実装・契約の根拠**

- [unity/Assets/Docs/Architecture/05-scene.md L554–570](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/Docs/Architecture/05-scene.md#L554-L570)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneContext.cs L14–22](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneContext.cs#L14-L22)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneBase.cs L301–308](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneBase.cs#L301-L308)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneBase.cs L349](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneBase.cs#L349)
- [unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneStageRunner.cs L219–243](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneStageRunner.cs#L219-L243)
- [UI_SYSTEM_SPIKE_INVENTORY.md L188（b1a69bc4 資料一覧）](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/tree/b1a69bc42ad951b4ab057ea510b261486b9b90b9/docs/handoff)

<a id="f16"></a>

## F16　メニュー終了時に入力マップの復元が失敗すると再試行へ進めない

**S2 · Probable · 実装不具合**　関連 C24　[T16](04_TEST_GAPS.md#t16)

**関係する型とメソッド**　`InGameMenuInput.WatchAsync / Restore / OnElementUpdate`、`InputManager.TrySetMap / Sample`

**発生条件**　SampleGame のメニューを通常に開き、両 Scene が生存した状態で閉じる。UI から Player へ戻す native Apply が一回だけ投げると仮定する。

**実行順序**　WatchAsync が WhenEnded から復帰 → Restore が保持を解除 → TrySetMap で中立化後に失敗 → _mapFaulted が立つ → finally で飛行と lock だけ復帰 → 次の Sample は早期 return。

**期待・現状・影響**　一過性障害の後に復旧する入口が必要。次のメニュー入力も停止した manager から読むため、Open にある次の切替へ進めない。飛行全体が止まるとはいえない。

**根本原因**　manager が明示的再選択まで停止する設計に対し、利用側は再選択の契機を正常な入力に依存させている。

**防御と反証**　Manager の停止は仕様。開く時の失敗は Restore を通る。今回の条件は戻す時の失敗であり、Dispose や Scene 再生成は別の出口。スパイクで native 障害からの自動復旧は約束されていない。実機の発生条件は未確定。

**既存テストの検出力**　[InputManagerTests.cs L258–283](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/InputSystem/InputManagerTests.cs#L258-L283) は手動で再指定。[InGameMenuInputTests.cs L37–117](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/Tests/App/InGameMenuInputTests.cs#L37-L117) [InGameMenuInputTests.cs L183–215](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/Tests/App/InGameMenuInputTests.cs#L183-L215) [InGameMenuInputTests.cs L390–398](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/Tests/App/InGameMenuInputTests.cs#L390-L398) は map 代役が成功する。

**最小案と副作用**　利用側で復元失敗を保持し、生存中の独立した更新で再選択を限定的に試す。連続失敗時は記録して停止。飛行の二重復帰と保持キーの即時再消費に注意。

**再発防止と動的検証**　EditMode で復元時だけ投げる代役を使い、再選択成功、入力の離上後の再 Open、親終了時の中止を観測。実機で native 失敗可否を確認。

**実装・契約の根拠**

- [unity/Assets/Docs/Architecture/07-09-services.md L45–59](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/Docs/Architecture/07-09-services.md#L45-L59)
- [unity/Assets/OneStarMaker/Scripts/Runtime/InputSystem/InputManager.cs L128–162](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/InputSystem/InputManager.cs#L128-L162)
- [unity/Assets/OneStarMaker/Scripts/Runtime/InputSystem/InputManager.cs L183–188](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/InputSystem/InputManager.cs#L183-L188)
- [unity/Assets/OneStarMaker/Scripts/Runtime/InputSystem/InputActionAssetReader.cs L69–87](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/InputSystem/InputActionAssetReader.cs#L69-L87)
- [unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/InGameMenuInput.cs L106–137](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/InGameMenuInput.cs#L106-L137)
- [unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/InGameMenuInput.cs L168–212](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/InGameMenuInput.cs#L168-L212)
- [unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/InGameMenuInput.cs L222–259](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/InGameMenuInput.cs#L222-L259)
- [unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.cs L152–194](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.cs#L152-L194)

<a id="f17"></a>

## F17　Addressables の単体ロード失敗で操作ハンドルを返す経路がない

**S2 · Confirmed · 実装不具合**　関連 C07 C11　[T17](04_TEST_GAPS.md#t17)

**関係する型とメソッド**　`AddressableBackend.LoadAssetAsync / LoadAssetSync / AwaitHandle / Release`、`AssetManagement.CompletePendingAssetLoad`

**発生条件**　Addressables 互換口で単体 LoadAssetAsync が有効な操作ハンドルを返し、その操作が Failed で完了する。取得前の同期例外は除外。

**実行順序**　AddressableBackend が handle を取得 → AwaitHandle の ToUniTask が失敗 → AddressableAsset を返す前に離脱 → CompletePendingAssetLoad が要求群を失敗にして表から削除 → 再試行は新規操作。同期版も失敗判定の後で wrapper を返さない。

**期待・現状・影響**　失敗した有効な操作にも返却責任がある。OSM は成功時の wrapper にしか Release 経路を持たず、失敗時の操作を返さない。保持バイト数やアセット本体の漏れは未確定。

**根本原因**　backend から台帳へ所有権を移す前の失敗に、発行側の後始末がない。

**防御と反証**　固定版 UniTask の Failed 分岐は例外の確定まで。全員取消後に成功 token を返す処理は token を受領した場合だけ。Unity は失敗時にロード済み資産を解放するが操作データは別。自動解放のある unload 操作には一般化しない。Directory 通常利用と分離する。

**既存テストの検出力**　[AssetLoadLifetimeTests.cs L245–261](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/AssetManagement/AssetLoadLifetimeTests.cs#L245-L261) は待ち手の失敗配送を確認。backend 内の Addressables ハンドルは代役の外側。

**最小案と副作用**　単体操作の wrapper への移譲を明示し、それより前の失敗時に有効な handle のみ一度返す。返却例外で元の失敗を上書きしない。成功済みの二重解放に注意。

**再発防止と動的検証**　実 provider で失敗→再試行を繰り返し操作生成と返却を観測する。成功と全待ち取消も対照にする。

**実装・契約の根拠**

- [unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Internal/AddressableBackend.cs L20–39](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Internal/AddressableBackend.cs#L20-L39)
- [unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Internal/AddressableBackend.cs L90–110](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Internal/AddressableBackend.cs#L90-L110)
- [unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.cs L119–158](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.cs#L119-L158)
- [unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.PendingAssets.cs L35–61](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.PendingAssets.cs#L35-L61)
- [unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.cs L398–414](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.cs#L398-L414)
- [unity/Packages/packages-lock.json L50–55](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Packages/packages-lock.json#L50-L55)

<a id="f18"></a>

## F18　背面の入力遮断についてキーボードまで保証する記載が広すぎる

**S3 · Confirmed · ドキュメントの不整合**　関連 C25　[T18](04_TEST_GAPS.md#t18)

**関係する型とメソッド**　`UICommon.AddUIToolkitView`、`UIToolkitView.ApplyInitialFocus`、`UIToolkitInitialFocus.TryApply`

**発生条件**　同一パネル上の Modal A と上位 Dialog B に有効なボタンがある。A の ViewIn を遅延し B が先に入場する。

**実行順序**　AddUIToolkitView(A) が登録して待つ → B が先に Focus → A が復帰 → 自ノードの所属だけを検査 → A の ApplyInitialFocus → TryApply で背面要素にも Focus を要求。

**期待・現状・影響**　最前面だけ入力可能と読めるが、Blocker が提供するのはポインタ遮断。背面への Focus 要求を抑止しない。実キーが背面操作を成立させるかはこの順序では未実証。

**根本原因**　ヒットテスト、初期フォーカス、継続的なキーボード入力の権限を一つの保証として説明している。

**防御と反証**　UI-SP-2 が覆いなしでの問題を既に記録。残した Game のコードは親を無効化している。スパイク自体の不具合として数えない。ViewOut のフォーカス復帰は明示対象外。

**既存テストの検出力**　[UICommonUIToolkitTests.cs L78–124](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UISystem/UICommonUIToolkitTests.cs#L78-L124) と [UICommonUIToolkitTests.cs L162–209](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UISystem/UICommonUIToolkitTests.cs#L162-L209) は Blocker の形と一画面の初期位置を確認。二画面の逆順完了は別。

**最小案と副作用**　まず §06 の保証をポインタ・初期位置・継続入力に分ける。必要なら上位遮断中の初期 Focus を抑制。背景を一律無効化すると元の無効状態や読み上げ対象も変わる。

**再発防止と動的検証**　EditMode で Focus 呼出し順、PlayMode で実パネルの選択先、Tab・方向キー・決定と親の復元を確認。

**実装・契約の根拠**

- [unity/Assets/Docs/Architecture/06-ui.md L182–190](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/Docs/Architecture/06-ui.md#L182-L190)
- [unity/Assets/Docs/Architecture/06-ui.md L309–326](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/Docs/Architecture/06-ui.md#L309-L326)
- [unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/UICommon.cs L389–430](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/UICommon.cs#L389-L430)
- [unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/UIToolkitView.cs L85–96](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/UIToolkitView.cs#L85-L96)
- [unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/UIToolkitInitialFocus.cs L39–42](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/UIToolkitInitialFocus.cs#L39-L42)
- [unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/UIToolkitInitialFocus.cs L79–111](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/UIToolkitInitialFocus.cs#L79-L111)
- [UI_SYSTEM_SPIKE_2_NAVIGATION.md L344–345（b1a69bc4 資料一覧）](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/tree/b1a69bc42ad951b4ab057ea510b261486b9b90b9/docs/handoff)
- [UI_SYSTEM_SPIKE_2_NAVIGATION.md L365（b1a69bc4 資料一覧）](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/tree/b1a69bc42ad951b4ab057ea510b261486b9b90b9/docs/handoff)
- [unity/Assets/SampleGame/InGame/InGameSession/InGameMenu/InGameMenuView.cs L142–162](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/InGameMenu/InGameMenuView.cs#L142-L162)

<a id="f19"></a>

## F19　TestObservation のテスト側にある Runtime 参照が依存図から欠落

**S3 · Confirmed · ドキュメントの不整合**　関連 C01 C26　[T19](04_TEST_GAPS.md#t19)

**関係する型とメソッド**　`ObservationReloadTests.RealDomainReloadRoundTrip`、`GameContentMode.FindGamePrefix`

**発生条件**　Editor、テスト組込み、OSM_TEST_FRAMEWORK の制約を満たす構成。図を根拠に Runtime 変更の影響から両 assembly を除外する場合。

**実行順序**　テスト asmdef の references を解決 → OneStarMaker.Runtime を参照 → ObservationReloadTests が Runtime 名前空間を使う。観測器そのものの references にはこの辺がない。 GameContentMode.FindGamePrefix は派生型を通じてゲームの設定に接続する。

**期待・現状・影響**　README は両者とも Runtime 非参照とする。実際はテスト側だけに直接依存がある。変更影響や検証対象の選定が狭くなる恐れ。

**根本原因**　観測器とそのテストの依存を同じ範囲として説明している。

**防御と反証**　両方 Editor 限定で Game への逆参照もない。Runtime に Editor が混入した事例ではない。テスト参照の削除は推奨しない。

**既存テストの検出力**　[contract-audit.ps1 L14–27](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/tools/contract-audit.ps1#L14-L27) の Editor 境界と friend 検査は依存図の否定文を照合しない。独立に全 asmdef から辺を復元した。

**最小案と副作用**　README のテスト側に Runtime 参照と利用目的を記し、観測器本体の独立性を別に記す。図の自動生成を全面導入する費用は見合わない。

**再発防止と動的検証**　静的な asmdef 照合で確認可能。条件付きコンパイル時の実際の assembly ロード順を主張する場合だけ Editor が必要。

**実装・契約の根拠**

- [unity/Assets/README.md L94–114](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/README.md#L94-L114)
- [unity/Assets/OneStarMaker/Scripts/Editor/TestObservation/OneStarMaker.Editor.TestObservation.asmdef L1–12](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Editor/TestObservation/OneStarMaker.Editor.TestObservation.asmdef#L1-L12)
- [unity/Assets/OneStarMaker/Tests/Editor/TestObservation/OneStarMaker.Tests.TestObservation.Editor.asmdef L1–12](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Editor/TestObservation/OneStarMaker.Tests.TestObservation.Editor.asmdef#L1-L12)
- [unity/Assets/OneStarMaker/Tests/Editor/TestObservation/ObservationReloadTests.cs L1–108](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Editor/TestObservation/ObservationReloadTests.cs#L1-L108)

## 外部仕様と過去の扱い

- F01・F11　[packages-lock.json L21–26](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Packages/packages-lock.json#L21-L26) で固定した UniTask の [型付き通知](https://github.com/Cysharp/UniTask/blob/e5acc106ee196bc5a32fb14cdf2987b0f96d11e0/src/UniTask/Assets/Plugins/UniTask/Runtime/UniTaskCompletionSource.cs#L896-L928)、[完了時の継続](https://github.com/Cysharp/UniTask/blob/e5acc106ee196bc5a32fb14cdf2987b0f96d11e0/src/UniTask/Assets/Plugins/UniTask/Runtime/UniTaskCompletionSource.cs#L125-L143)、[非ジェネリックの再待機](https://github.com/Cysharp/UniTask/blob/e5acc106ee196bc5a32fb14cdf2987b0f96d11e0/src/UniTask/Assets/Plugins/UniTask/Runtime/UniTaskCompletionSource.cs#L590-L740)、[状態機械の完了](https://github.com/Cysharp/UniTask/blob/e5acc106ee196bc5a32fb14cdf2987b0f96d11e0/src/UniTask/Assets/Plugins/UniTask/Runtime/CompilerServices/StateMachineRunner.cs#L318-L330) を確認。すべての await が非同期で再開する前提は置けない。
- F05・F06　[過去の対象外と残課題・ASSET_LOAD_LIFETIME.md L25–26（7982b6f4 資料一覧）](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/tree/7982b6f4f5a37d330df92580380f8c77220b6295/docs/handoff) と [未活性 Bind の記録・ASSET_LOAD_LIFETIME.md L125（7982b6f4 資料一覧）](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/tree/7982b6f4f5a37d330df92580380f8c77220b6295/docs/handoff) を確認。過去の完了条件に遡って不合格を付けていない。
- F06　Unity 6000.6 の [Instantiate](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Object.Instantiate.html) は元の active 状態を複製し、[OnDestroy](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/MonoBehaviour.OnDestroy.html) は過去に active だった GO が対象。実プロジェクトの破棄・解放完了は未観測。
- F13　[Microsoft の `List<T>.Enumerator.MoveNext` の仕様](https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.list-1.enumerator.movenext) が列挙中の変更後の例外の根拠。
- F17　[Addressables 2.11 のハンドル寿命](https://docs.unity3d.com/Packages/com.unity.addressables@2.11/manual/AddressableAssetsAsyncOperationHandle.html) は失敗後も操作データ解放のための返却を推奨する。固定した [UniTask の変換](https://github.com/Cysharp/UniTask/blob/e5acc106ee196bc5a32fb14cdf2987b0f96d11e0/src/UniTask/Assets/Plugins/UniTask/Runtime/External/Addressables/AddressablesAsyncExtensions.cs#L282-L300) と [失敗時の処理](https://github.com/Cysharp/UniTask/blob/e5acc106ee196bc5a32fb14cdf2987b0f96d11e0/src/UniTask/Assets/Plugins/UniTask/Runtime/External/Addressables/AddressablesAsyncExtensions.cs#L380-L401) を照合した。Confirmed の対象は OSM に返却処理がない点まで。
