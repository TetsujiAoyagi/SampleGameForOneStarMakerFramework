# 04　テストで保証できる範囲と追加案

[概要](00_SUMMARY.md) · [契約](01_CONTRACT_MATRIX.md) · [対応順序](07_RECOMMENDED_BACKLOG.md)

すべて未実施の検証案。P0 は最初に反例を固定または棄却するもの、P1 は影響するモジュールを次に扱う時点、P2 は公開契約の選択や説明更新と一緒に進めるもの。重大度とは独立に設定した。T01〜T19 は同番号の指摘に対応する。期待値が未採用の提案である場合は現状の記録を先に行う。

## 誤った実装でも通り得る理由

- 各層の代役には意図した限界がある。偽 null、破棄メッセージ、実際の View 所有検査、操作ハンドルの返却は、その境界の外側から確認する。
- 順序は明示的な gate と完了通知で制御する。フレームや時間を推測して眠らせない（[AGENTS.md L32](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/AGENTS.md#L32)）。古い世代と新しい世代には識別可能な別の値を与える。判定時点を同一 Tick、フレーム末、終了完了、次回起動のいずれかで明記する。
- private なリスト長だけに頼ると表現変更に弱い。結果、順序、発行元の返却回数、次の公開操作の成否を第一の観測値にする。テストの後始末で Shutdown を呼んでから数えると局所的な残存が消える。
- [README.md L1–42](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/tools/SceneKernelOfflineTests/README.md#L1-L42) と [README.md L1–18](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/KernelComparison/README.md#L1-L18) の比較は、同じ入力に対して実装間の差が出る時に強い。一致する誤りには別の期待値が要る。T01 の同期継続や T02 の遷移履歴は、単純な Kernel 入出力比較だけでは確定しない。

## 追加候補

<a id="t01"></a>

### T01　閉鎖をまたいだ未完了の WaitService が破棄済み SceneBase を返す

**P0 · EditMode・実 Director と UniTask**　[F01](02_FINDINGS.md#f01) · C03 C04

- **既存範囲**　[SceneBoundChildTests.cs L228–278](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneBoundChildTests.cs#L228-L278) は公開後の照会、[SceneEffectReentryTests.cs L202–225](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneEffectReentryTests.cs#L202-L225) は公開前の Remove。配信途中の W2 はない。
- **入力**　Loaded を止め W1、W2 の順に登録。W1 の継続で W2 が Pending と記録した後に同期 Dispose。W2 の状態を観測するために W2 を二回 await しない。
- **判定**　W1 は成功済み。Scope の破棄一回、公開終了、W2 は利用不可。W1 が一旦処理を譲り W2 完了後に閉じる対照では両方成功。
- **検出対象**　配信先一覧を退避したまま、破棄をまたいで最初の値を配る実装。すべての待ちを後から失敗にする修正も落とす。

<a id="t02"></a>

### T02　遷移先を祖先待ち中に外しても Switch が成功し履歴に積む

**P0 · EditMode・実 Director と遷移**　[F02](02_FINDINGS.md#f02) · C02 C05

- **既存範囲**　[SceneRequestLifetimeTests.cs L375–404](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneRequestLifetimeTests.cs#L375-L404) が子先着を支える。[SceneTransitionsTests.cs L1012–1080](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneTransitionsTests.cs#L1012-L1080) は祖先失敗と子 Loading 中の撤去。[SceneTransitionsTests.cs L915–939](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneTransitionsTests.cs#L915-L939) の Ready 後 Director 閉鎖は別仕様。
- **入力**　独立需要のある P の Stabled を止める。A から P の OnDemand 子 C へ Switch。C の Ready 後に個体指定で撤去し、終了を見てから P を進める。同名 C2 を先に作る変種も置く。
- **判定**　元の ToOutcome は Ready のまま、遷移は AddTo 失敗、履歴不変。Hide 一回、Busy 解除。正常対照は一件積む。
- **検出対象**　祖先の成功だけで確定する処理、名前検索で新世代を代用する処理。閉鎖時の特殊結果は既存例に合わせる。

<a id="t03"></a>

### T03　同じ層の Start から未処理の要素を二重登録できる

**P0 · EditMode・Coordinator、将来は登録ロジックを Offline へ**　[F03](02_FINDINGS.md#f03) · C12 C13

- **既存範囲**　[UpdateCoordinatorLayerScanTests.cs L179–213](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UpdateSystem/Core/UpdateCoordinatorLayerScanTests.cs#L179-L213) と [UpdateCoordinatorLayerScanTests.cs L261–298](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UpdateSystem/Core/UpdateCoordinatorLayerScanTests.cs#L261-L298) は層走査。[UpdateCoordinatorTests.cs L172–217](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UpdateSystem/Core/UpdateCoordinatorTests.cs#L172-L217) は Update 中の新規登録と自己解除。
- **入力**　同層の A、B を順に積む。A.Start から B を再登録するケースと、解除するケースを分ける。二回の activation と各フレームを駆動。
- **判定**　再登録は拒否。B の Start は通算一回、Update と Late は各フレーム一回。開始前の解除に成功した B は起動しない。別の新規 D は許可時点まで待つ。
- **検出対象**　処理中配列の未処理行だけ所属から消す実装。Tick の重複だけを隠して Start を二重にする実装。

<a id="t04"></a>

### T04　Start 失敗後に登録が残り、残りの要素に次の開始機会が届かない

**P0 · EditMode・通常 Host を含める**　[F04](02_FINDINGS.md#f04) · C12 C14

- **既存範囲**　[UpdateCoordinatorTests.cs L342–362](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UpdateSystem/Core/UpdateCoordinatorTests.cs#L342-L362) はテストが自ら Coordinator を再度呼び、A が Update されないことを確認。Host の要求と登録残留を見ない。
- **入力**　A.Start だけが例外。残り B を戻した後、Scene 変化や追加登録を挟まず次の Update を迎える。別ケースで A の中から別要素を開始後に投げる。
- **判定**　Start 例外は伝播。管理専用の失敗行は登録を残さず、自動再試行しない。B は次の安全な機会に一回だけ Start。内側の成功行も生存。
- **検出対象**　テストが明示的に再走査を起動してしまう偽陰性、無関係な末尾削除、孤立した registry。

<a id="t05"></a>

### T05　前の起動の Map 取得が次の初期化へ書き戻せる

**P1 · EditMode で遅延注入 → 連続 Play で成立性確認**　[F05](02_FINDINGS.md#f05) · C08 C09

- **既存範囲**　[BeforeSceneLoadServiceStagingTests.cs L337–401](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Bootstrap/BeforeSceneLoadServiceStagingTests.cs#L337-L401) は停止した UICommon の遅い失敗と次の起動。Map の遅い成功ではない。
- **入力**　同じ initializer で A の Map が成功する直前を保留。停止し B の Before 後に A を開放。A 失敗、B 先着、Domain Reload 有効も対照にする。
- **判定**　B の map、CTS、サービス、起動 hook の引数に A が混じらない。A の取得分は元の発行者へ一回返る。実際に旧継続が走らなければその構成では未再現とする。
- **検出対象**　catch だけに停止判定を置く実装、共通 field の null 検査だけで旧成功を採用する実装。

<a id="t06"></a>

### T06　一度も有効にならない生成物の Bind が回収されない

**P0 · PlayMode・実 GO と Content session**　[F06](02_FINDINGS.md#f06) · C07 C10

- **既存範囲**　[AssetReleaseTests.cs L177–221](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/AssetManagement/AssetReleaseTests.cs#L177-L221) [AssetReleaseTests.cs L411–428](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/AssetManagement/AssetReleaseTests.cs#L411-L428) は通知を直接呼ぶ。[ContentDirectorySessionTests.cs L297–328](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Editor/Build/ContentDirectorySessionTests.cs#L297-L328) は明示返却。[AssetLoadLifetimeTests.cs L46–66](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/AssetManagement/AssetLoadLifetimeTests.cs#L46-L66) は確定前。
- **入力**　同一 prefab の未活性、活性化してから無効化、一時的な無効化だけを比較。Destroy 反映後まで待つ。通知メソッドの直呼びはしない。
- **判定**　破棄した二群の Bind 件数は基準値へ戻り、各 token 返却一回。無効化だけでは返さない。最後の個体を破棄後、他の所有者なしで Close が成功。Shutdown 前に測る。
- **検出対象**　通知なしの取り残し、OnDisable での早すぎる解放、通常通知との二重返却。ここでは先に現象を確かめる。

<a id="t07"></a>

### T07　物理 unload の再試行成功後も Player のカメラが残る

**P1 · EditMode・Player と実際の再試行経路**　[F07](02_FINDINGS.md#f07) · C06 C15

- **既存範囲**　[SceneReleaseRetryTests.cs L46–85](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneReleaseRetryTests.cs#L46-L85) は After 省略と Dispose を明示検査。[CameraViewTests.cs L238–269](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Camera/CameraViewTests.cs#L238-L269) は追加 View の解放。実際の Player 所有物を組み合わせていない。
- **入力**　通常の camera 登録を通し、物理 unload の一回目だけ失敗させる。RetryRelease 成功後、同名再追加と通常撤去を行う。
- **判定**　失敗中の隔離、再試行で After が呼ばれないことを維持。再試行後は stack 深さ、managed 数、勝者が入場前と同じ。各登録の返却一回。
- **検出対象**　After のみの清掃と、Kernel を変更して After を再生してしまう修正。

<a id="t08"></a>

### T08　Player 単独撤去で親の飛行モデル参照が残り得る

**P1 · PlayMode・実体を持つ親子 Scene**　[F08](02_FINDINGS.md#f08) · C04 C16

- **既存範囲**　[PlayerWorldReadySequenceTests.cs L15–62](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/Tests/Streaming/PlayerWorldReadySequenceTests.cs#L15-L62) は登録側の非 Unity 代役。[ReferenceFlightWiringTests.cs L114–126](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/Tests/App/ReferenceFlightWiringTests.cs#L114-L126) は rig。実体破棄後の親からの読みを見ない。
- **入力**　親の飛行登録を観測後、子だけを外す。親の距離更新を一回以上進め、別の子を再登録。親ごと閉じる対照も置く。
- **判定**　親の Flight と Focus に旧参照なし。読み出し例外なし、新しい子の位置で更新が進む。実体の破棄時点と解除時点を記録。
- **検出対象**　非 Unity の代役で見えない偽 null 分岐、親終了が隠す取り残し、旧終了が次世代を外す実装。

<a id="t09"></a>

### T09　別 View のカメラを Push すると戻せない登録が残る

**P1 · EditMode・二つの View と実 backend**　[F09](02_FINDINGS.md#f09) · C15

- **既存範囲**　[FakeCameraBackend.cs L115–118](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Camera/FakeCameraBackend.cs#L115-L118) は記録のみ。[CinemachineBackendTests.cs L121–145](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Camera/CinemachineBackendTests.cs#L121-L145) は正しい組。[CameraViewTests.cs L42–77](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Camera/CameraViewTests.cs#L42-L77) は通常の勝者変更。
- **入力**　B 所有の camera を A で勝つ層に Push。別ケースで通知先だけ投げさせる。次に正常な組を Push、Pop。
- **判定**　拒否前後で A の深さ、勝者、blend が同一。B も維持。正常な組の返却後も元の状態。
- **検出対象**　失敗だけを assert して新しい行や backend の変更を残す処理。

<a id="t10"></a>

### T10　古い Modifier ハンドルで次の登録を消せる

**P1 · EditMode・登録単位の検査は Offline 候補**　[F10](02_FINDINGS.md#f10) · C17

- **既存範囲**　[CameraModifierTests.cs L54–110](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Camera/CameraModifierTests.cs#L54-L110) は自動除去と手動解除を分離。[CameraModifierTests.cs L187–196](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Camera/CameraModifierTests.cs#L187-L196) の SingleUseModifier を同一参照で使えば差が出る。
- **入力**　M が false で自動終了 → 同じ M を再登録 → 古い h1 を二回 Dispose。別に Apply 中の自己解除と false を重ね、後続 N を置く。
- **判定**　新しい M は次回一度呼ばれ、新しい h2 だけで外れる。自己解除時にも N が一度呼ばれる。
- **検出対象**　オブジェクトの等価性だけでの解除、コールバック後に古い index を使う削除。

<a id="t11"></a>

### T11　非同期 Rewind の重なりで表示と遷移中の印が収束しない

**P1 · EditMode・非同期 Behavior**　[F11](02_FINDINGS.md#f11) · C18

- **既存範囲**　[BehaviorRunnerConvergenceTests.cs L84–118](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UISystem/BehaviorRunnerConvergenceTests.cs#L84-L118) [BehaviorRunnerRewindTests.cs L21–55](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UISystem/BehaviorRunnerRewindTests.cs#L21-L55) は [ManualBehavior.cs L88–93](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UISystem/TestDoubles/ManualBehavior.cs#L88-L93) の同期逆再生で待ち順が逆転しない。
- **入力**　A に遅延 Rewind を与え、B の割込後さらに C。二つ目が開始できる実装では R2 → C → R1、直列なら旧終了を先に許可。逆再生が表示を書かない対照も置く。
- **判定**　最後は C の表示、IsTransitioning が false、次の D が正常に完了。途中で古い SnapToEnd が新しい表示を書かない。
- **検出対象**　同期完了で隠れる二重逆再生、世代検査があっても深さだけが残る実装。

<a id="t12"></a>

### T12　VFX の失敗ログが投げると当該個体や終了時の回収が飛ぶ

**P1 · EditMode・既存の二つの故障注入を拡張**　[F12](02_FINDINGS.md#f12) · C19 C23

- **既存範囲**　[VfxSystemTickAllocationTests.cs L127–154](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Rendering/Vfx/VfxSystemTickAllocationTests.cs#L127-L154) [VfxSystemTickAllocationTests.cs L182–208](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Rendering/Vfx/VfxSystemTickAllocationTests.cs#L182-L208) は同じ二重失敗を注入し二件目だけを検査。[VfxSystemSceneLifecycleFaultTests.cs L82–106](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Rendering/Vfx/VfxSystemSceneLifecycleFaultTests.cs#L82-L106) は解除の例外だけ。
- **入力**　先頭の backend 照会と最初の Log を失敗させ、同じ Tick 内を観測。別に購読解除と Log の二重失敗後、Dispose を再実行。
- **判定**　先頭・後続双方の Destroy が各一回。対象の LiveInstanceCount は終了時ゼロ。再 Dispose で件数不変。
- **検出対象**　外側 catch が後続だけ守り先頭の回収を落とす処理、disposed フラグだけが先に立つ処理。

<a id="t13"></a>

### T13　Flush 中の自己解除で Shutdown が中断する

**P1 · EditMode・static を分離。登録簿は Offline 候補**　[F13](02_FINDINGS.md#f13) · C20

- **既存範囲**　[BeforeSceneLoadServiceStagingTests.cs L195–209](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Bootstrap/BeforeSceneLoadServiceStagingTests.cs#L195-L209) の FlushSink は観測用。[TelemetryClockTests.cs L114–135](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Foundation/TelemetryClockTests.cs#L114-L135) は時計の切替。自己解除を合成していない。
- **入力**　sink A の Flush から自己解除。B はカウンタ。単純 throw、Flush 中の追加、二回目の Shutdown を別に試す。
- **判定**　B も一度 flush。旧登録への次回配送なし、旧 alert が残らない。追加分の扱いは事前決定。各テストの finally で状態を復元。
- **検出対象**　ユーザー処理の例外だけを捕まえ、次の列挙で中断する実装。

<a id="t14"></a>

### T14　撤回した Add の途中通知が合流者の成否を左右する

**P2 · EditMode・同一 thread の IProgress**　[F14](02_FINDINGS.md#f14) · C02 C21

- **既存範囲**　[SceneDirectorMiscTests.cs L195–205](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneDirectorMiscTests.cs#L195-L205) [SceneDirectorMiscTests.cs L281–315](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneDirectorMiscTests.cs#L281-L315) は同じ合流と撤回だが、作成者について Completed の件数を確認する。途中で投げない。
- **入力**　作成者 A の PreLoad 中に B 合流 → A 撤回 → A の通知先を閉じて次の Report が投げる。非送出と未撤回を対照にする。
- **判定**　まず撤回後の phase、A の Completed 件数、B の失敗段を記録。通知停止を採る場合は A への以後の配送ゼロかつ B が Ready。従来契約維持なら通知先の生存条件を仕様例で固定。
- **検出対象**　Completed だけを止める処理と全途中通知を止める処理を区別。現行の明示された段失敗を一律に欠陥としない。

<a id="t15"></a>

### T15　SceneContext の受け渡しが公開例より遅い

**P2 · EditMode・公開例に沿った入力**　[F15](02_FINDINGS.md#f15) · C22

- **既存範囲**　[SceneEffectReentryTests.cs L228–267](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneEffectReentryTests.cs#L228-L267) は Loaded で値を照合するため、PreLoad の例とは観測点が違う。
- **入力**　StageId 3 を新規 Add で渡す。Pre と Loaded で非破壊取得を記録し、指定段で Consume を二度試す。合流者からは別の値を渡す。
- **判定**　現行の注入順を維持する場合、Pre は未設定で Loaded が 3。消費に成功するのは一度、合流で上書きしない。公開例にも同じ値を使う。
- **検出対象**　既定値 1 だけで通る例、Loaded だけを検査して段の食い違いを隠す例。

<a id="t16"></a>

### T16　メニュー終了時に入力マップの復元が失敗すると再試行へ進めない

**P1 · EditMode で例外注入 → PlayMode で native 確認**　[F16](02_FINDINGS.md#f16) · C24

- **既存範囲**　[InputManagerTests.cs L258–283](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/InputSystem/InputManagerTests.cs#L258-L283) は手動で再指定。[InGameMenuInputTests.cs L37–117](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/Tests/App/InGameMenuInputTests.cs#L37-L117) [InGameMenuInputTests.cs L183–215](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/Tests/App/InGameMenuInputTests.cs#L183-L215) [InGameMenuInputTests.cs L390–398](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/Tests/App/InGameMenuInputTests.cs#L390-L398) は map 代役が成功する。
- **入力**　メニューを閉じる時の Player 適用だけを一回失敗させる。押下を保持し、離上して再押下。親が終了する変種も置く。
- **判定**　失敗中は中立。親が生存し再選択成功後は押し直しで一度だけ開く。終了中に map や飛行を戻さない。失敗が連続しても無限再試行しない。
- **検出対象**　テスト自身が map を再設定して自力復旧を仮定する実装。実 provider で失敗が可能かを分けて観測。

<a id="t17"></a>

### T17　Addressables の単体ロード失敗で操作ハンドルを返す経路がない

**P1 · 実 Addressables provider を用いた Unity 検証**　[F17](02_FINDINGS.md#f17) · C07 C11

- **既存範囲**　[AssetLoadLifetimeTests.cs L245–261](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/AssetManagement/AssetLoadLifetimeTests.cs#L245-L261) は待ち手の失敗配送を確認。backend 内の Addressables ハンドルは代役の外側。
- **入力**　有効な操作を返してから失敗させる。同期、非同期の単体、失敗後再試行、複数待ち、成功後の返却、全待ち取消を区別。
- **判定**　発行した操作ごとに移譲と返却を台帳化。未移譲の有効な操作も一回返す。各待ちは元の結果を保ち、成功分を早期返却しない。
- **検出対象**　各待ちに失敗が届けば完了とするテスト、失敗要求数だけ共有操作を返す処理。メモリ総量だけでは判定しない。

<a id="t18"></a>

### T18　背面の入力遮断についてキーボードまで保証する記載が広すぎる

**P2 · EditMode → PlayMode・実パネル**　[F18](02_FINDINGS.md#f18) · C25

- **既存範囲**　[UICommonUIToolkitTests.cs L78–124](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UISystem/UICommonUIToolkitTests.cs#L78-L124) と [UICommonUIToolkitTests.cs L162–209](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UISystem/UICommonUIToolkitTests.cs#L162-L209) は Blocker の形と一画面の初期位置を確認。二画面の逆順完了は別。
- **入力**　A の ViewIn を止めて上位 B を先に表示し、A を解放。背面を有効に保つ条件と Game が背面を止める条件で、Tab、方向、決定、ポインタを別々に送る。
- **判定**　Focus 要求の順序と実際の選択先を分けて記録。最前面への限定を契約化する場合、B のみ反応し、終了後は A の元の使用可否と選択が復元。
- **検出対象**　Blocker の存在だけで全入力を遮断したとする判定、初期位置だけを見て後のキー入力を見落とす判定。

<a id="t19"></a>

### T19　TestObservation のテスト側にある Runtime 参照が依存図から欠落

**P2 · Offline・asmdef と文書**　[F19](02_FINDINGS.md#f19) · C01 C26

- **既存範囲**　[contract-audit.ps1 L14–27](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/tools/contract-audit.ps1#L14-L27) の Editor 境界と friend 検査は依存図の否定文を照合しない。独立に全 asmdef から辺を復元した。
- **入力**　名前と GUID を解決し、観測器本体とテストを別々に照合。条件付きテスト assembly も対象に含める。
- **判定**　観測器本体に Runtime 辺なし、テストにはあり。後者を図にも明記。静的な辺と Editor 内の型探索は別に表示。
- **検出対象**　フォルダ名だけで独立と決める照合、テスト側を除外して否定文を検証する処理。

## 指摘に昇格させなかった保証の空白

| 優先 | 契約と検証場所 | 入力と判定 | 検出対象 |
|---|---|---|---|
| P1 | C07・C11・C27、EditMode | 旧 A と B の同一キーで取消先着と取得先着を反転。A の同期継続で即返却し B が利用可能、最後の一返却だけで cache または backend に移る | 二段階確定を一件ずつの通知に変える退行。X01 の維持 |
| P1 | C12・C29、EditMode | Late 直前で撤去し、dirty と structural を順に処理。同じ slot に別個体を入れ次フレームへ | 旧 dirty が新個体へ届く変更。任意の closure は独自に生存判定する |
| P1 | C12・C14・C29、EditMode | 解除を要求したフレームで command A、B 例外、C を投入。次の正常末尾で C だけ一回、解除反映を観測。dirty 要素側の例外と分けて現行挙動を記録 | 末尾例外しか試さず未処理行の寿命を見落とす試験。X05 参照。再送の要件を追加するなら別途判断 |
| P2 | C28、Offline と実 session | 候補選択後に revision を交換し、旧保持中の同一キーを再要求。選択結果、旧 token の返却先、別 backend へ流れないことを検査 | 文字列キーだけで異なる表現を流用する退行。live 更新の許否を先に確定 |
| P2 | C31、研究用 PlayMode | 行 X を A から B へ再 bind、A の遅延反映とクリックを一度ずつ送る。B のみ一度通知、破棄後ゼロを候補とする | 行単位の解除忘れ。UI-SP-3 の採否に従い、現行の合否に含めない |

Offline 化は純粋な判定部を既存ソースのまま共有できる場合を優先する。Unity 型や UniTask の模倣を増やすと今回の反例が失われる。実行環境と順序を固定する作業は後続の検証に属する。
