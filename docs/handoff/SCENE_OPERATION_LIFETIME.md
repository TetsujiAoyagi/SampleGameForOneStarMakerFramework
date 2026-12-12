# SceneSystem が距離セルの要求と個体の終了を対応付ける

## 0. メタデータ

- type: `slice`
- status: `A`（revision 1、A3 統合案。外部計画レビュー待ち、未凍結）
- task: `scene-operation-lifetime`
- branch: `codex/scene-operation-lifetime`（base は `develop`）
- implementation base commit: 7e674e6e9f209d0e224cce6855aa5c37b58d5ff7
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: `high`（寿命、非同期の合流、公開面）
- owner: root
- created: 2026-12-13
- expires: 2027-02-28 または Phase D の取り込み。期限時は owner が更新・廃止を判断する。
- harvest to: Architecture [05 章](../../unity/Assets/Docs/Architecture/05-scene.md) の要求と個体、親子の準備順、[21 章](../../unity/Assets/Docs/Architecture/21-scene-streaming.md) と [Streaming 現況](../streaming/STREAMING_CURRENT_SPEC.md) の距離セルの切替。未解決の経路を残し、保存・引渡し確認後にこの文書と索引を削除する。
- Phase A snapshot の取得案内・状態: A → B・C・C′、未生成。凍結時に担当へ個別に渡す。
- Phase B result snapshot の取得案内・状態: B → C、未生成。
- evidence bundle の取得案内・状態: 判定 C → 証拠の監査・D、未生成。全回帰は監査から分ける。
- C′ blind bundle の取得案内・状態: 進行担当 → 独立レビュー・証拠の監査、各未生成。PR と他担当の所見を渡さない。
- 引継ぎ票: 次は外部計画レビュー。対象はこの票を含む commit と §0 の base。所見を A3 で照合し、採否を記録して owner の凍結判断へ渡す。必要な権限はリポジトリの読み取りと計画文書の更新・公開だけ。凍結承認前に B を始めない。

## 1. 目的と対象外

- 目的: 距離で読み込むセルについて、ロード中の離脱や同名セルへの再入があっても、発行した要求とその対象の寿命を正しく追え、終了済みのセルが次の季節への切替を妨げないようにする。
- 利用者: SceneSystem を使ってセルの出入りと季節の切替を組み合わせるゲーム開発者。
- 出発点は [#282 の再評価](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/282#issuecomment-7661848897)。owner が依頼したのは計画と Draft PR。今回の設計を採用済みとは扱わない。

**方針**　要求の完了とセルの終了は別々に起きる。SceneDirector が Add / Remove と実際の個体を結び、Game が旧シーズンのどの要求と個体を待つかを決める。終わったものは距離側の台帳から外す。

### 現況と再現する順序

1. `WorldStreamingController.cs:114–137` は Load 半径の中で発行した Add が未完了でも、次の Tick で保持半径を出ると Remove を出す。`SceneDirector.Unloading.cs:57–72` は PreLoad 中なら取消を要求し、その窓を過ぎると保留して戻る。保留は `SceneDirector.Loading.cs:264–281` が Add の戻りより前に消費する。
2. `SessionSeasonController.cs:534–578` は Add 復帰後に初めて個体を捕捉する。既に消えた個体の Removed は `SceneTerminalTracker.cs:149–157` が登録前なので捨てる。`TryCaptureAndBind` は null で戻る。未完了 Add があるため Remove も閉じない。
3. 旧枝を閉じると `WaitAllIncomplete` に残る。先に同名へ戻ると `IssuedSceneOperationRegistry.cs:85–98` が未登録の旧要求も次の個体へ結ぶ。逆に Stable 後のフックが投げると Add が失敗しても個体は残る（`SceneDirector.FailedLoadCleanup.cs:116–120`）。
4. 評価時の .NET 実験（`d6c991a4`、上記実装は base と同じ）では Director と Scene の代役を使い、通常順で未完了 0、逆順で 2、同名再入で旧 2 件と新 Add が同じ世代になった。通常 1,000 往復後の操作と個体の辞書はそれぞれ 2,000、1,000 件。Unity 実行、実機の停止、メモリ量の実測ではない。製品コードの `RequestSeasonAsync` 呼び出しは初回 Spring のみ。テストは既存の内部入口から季節を切り替える。

先例は [#48 の個体世代への紐付け](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/commit/8a013763501201908cd938e852a6077acc06fe76) と #149 の major Event の await 前の捕捉。距離セルでは発行時に前回の個体がまだ撤去中の場合もあり、発行側から名前で照会するだけでは今回の相手を決められない。

### 利用者の入力

| UC | 利用者が決めることと理由 | 自動で決まること |
| --- | --- | --- |
| セルに近づき離れる | 開発者が既存の SceneResource の identity、親、OnDemand、距離対象、体積を宣言し、プレイヤーが移動する。配置と視点が需要を決める | 既存の距離・優先度・同時数、要求の相手、終了時点。世代の入力や登録順の指定は増えない |
| 旧枝を閉じて次に入る | 開発者が既存の季節と開始セル、取消トークンを渡す。行き先と待ちをやめる時を決めるため | 旧枝が待つ要求と個体、再入時の分離。季節切替 UI は作らない |

### 対象外と後続の問い

ここで保証するのは、稼働中の Director に対し、既存の季節の下で距離政策が発行した OnDemand セルの要求。各候補の発行元は同じセッションの一つの距離ドライバとする。初回の源流セルを既存経路で足して距離で外す組合せも含む。任意の親の破棄中に新規の子を受理してよいかは別の問題である。

| 問い | 所有先（未作成は候補名。着手の決定を含まない） |
| --- | --- |
| companion・major Event・源流の Add 自体の移行、既存台帳全体の履歴、親の unload 中の子追加 | `SCENE_BRANCH_ADMISSION`（候補）。[24 章の既知事項](../../unity/Assets/Docs/Architecture/24-rendering-system.md) は残す |
| IncrementalAlways 子が保留を消費しない問題、任意の重複遷移・SwitchScene・GoBack の完了、全利用者への公開、具象型の配線解消 | `SCENE_INCREMENTAL_UNLOAD` と `SCENE_TRANSITION_COMPLETION`（候補）。今回の終端は Ready、可視化、遷移全体の成功を意味しない |
| S-9 の精密な時刻、VFX 用テスト入口、Content Build の再編や LAN | [S-9](STREAMING_S9_PROGRAM.md)、#281、[S5](EDITOR_WORKFLOW_PROGRAM.md)・[Content 計画](PLAY_CONTENT_RESOLUTION_PROGRAM.md)。この計画から順序・採否を変えない |

## 2. 意思決定と受け入れ境界

**問い**　距離で発行した Add / Remove がどの個体に作用したかを SceneSystem の責任で確定し、戻りと終了の順が逆でも旧枝を正しく閉じられるか。

### 進める最低条件

| 不変条件 | 崩しうる経路 |
| --- | --- |
| I1 旧個体の要求を別の個体の終了で閉じず、その逆も起こさない | 登録前の Removed、CancelCleanedUp、名前での一括結合、合流、通知からの同期再入、旧個体の unload 中に発行した Add |
| I2 生きた対象や実行中の要求が残る間に、旧枝の終了を成功させない | Unload の早期復帰、Stable 後の例外、親からの回収、待機者の取消、Dispose、通知の直後も Add が復帰中の順序 |
| I3 従来の要求の戻り・例外・同じ個体への合流・親子のロード順、距離再照合、同期の停止を変えない | 寿命終了まで Tick 側を塞ぐ変更、例外の成功変換、親子の待ち合わせ、Stop で未完了を消す変更 |
| I4 片付いた距離往復の個体と要求を中央の追跡から手放す | 完了済みの辞書要素、同じ保留に対する毎 Tick の Remove、終了通知の購読や継続が残る経路 |

探索は Director の Add 合流・PreLoad・保留・通常回収・失敗回収・解体、距離 backend、季節・源流・companion・Event の発行と終了の読み手、既存テストまで。全プラットフォームや外部の独自 backend、解体と重なる別の新規ロード、資源解放自体が投げた後の回復可能性は未確認。

- S1 対象が消え要求も終われば、再入や別の Tick を要さず旧枝の待ちが解ける。個体が成立しなかった要求も宙に浮かない。
- S2 次の季節と同名セルの新しい個体が独立に動き、正常な距離往復を繰り返しても終了済みの分が積み上がらない。

### 受け入れ条件

| 条件 | 観測する合格境界。各行の対照を外せば不合格 |
| --- | --- |
| AC1（I1・I2・S1） | 実 Director のロードを止め、近 → 遠 → 保留 → 解放。Remove は先に戻り、対象はまだ未終了。Removed が Add の正常復帰に先行しても両要求が閉じ、旧セルへの再入なしで Summer の源流まで進む。逆に終端だけを先に渡し要求の復帰を止めた対照では進まない |
| AC2（I1・I3・S2） | 同じ in-flight Add の先発・後発、既存個体への Add、重複 Remove は同じ個体の終了を一度ずつ受ける。撤去開始後の別 Add は新個体に結び、その Ended は新個体の終了まで未完了。旧通知の同期継続で再発行しても新個体の撤去や保留を妨げない。対象なしの Remove は後発に結び付かない |
| AC3（I1・I2・I3・S1） | PreLoad 取消では CancelCleanedUp、生成前の失敗では対象なしと元例外。Stable 後のフック例外は同じ例外を要求へ返し、対象終了は後の実撤去まで待つ。保留を繰り返しても取消・保留を実撤去と扱わない。Director の解体を Removed と報告しない。解体を観測済みの枝は再待機でも切替に成功しない |
| AC4（I2・I3・S1） | 距離 Add 中に季節を切り替えると、親が先に外れても該当の子が消えるまで次の Season は未発行。待機の取消後、同じ季節へ戻る要求も旧枝の残件を待つ。Stop / Dispose は待機せず、新規 Add を拒否。Lighting と既存 companion の待ち、G-6、優先度とテレメトリを維持する |
| AC5（I1・I4・S2） | 同じ非源流セルで通常順・逆順を交互に計 100 往復。各回、全要求と対象の終了後に距離専用の残件と終端待ちが 0、共有する旧台帳と個体表の要素数は往復前と同じ。ロードを止めたまま保持圏外で 100 Tick。保留中は未復帰の Add が 1、対象が 1、実際の終端待ちが 1。解放後はすべて 0。再入した個体の生存中はその待ちが残る |

判定 C は上記全件の成立と不変条件への反証なしで GO、未達・必須証拠欠落は NO-GO。証拠の監査、全回帰、マージは別。後続の問いで現在の条件を増やさない。A3 後の例外承認・決定記録・技術以外の未決事項はなし。凍結は owner が別途判断する。

## 3. 責務マップ

パスは Framework の `unity/Assets/OneStarMaker/Scripts/Runtime`、Game の `unity/Assets/SampleGame/InGame/InGameSession/Streaming/Runtime` を起点とする。行数は base の現行 → 増減見込み。新規 C# には隣の .meta も付ける。

| ファイル | 責務、変更理由、所有と依存、検証境界 | 行 |
| --- | --- | ---: |
| Framework `SceneSystem/SceneLifetime.cs` 新規 | 個体の終端を後から待てる公開 interface と終了理由、internal 実装。実個体は Director だけが確定。呼び手から SceneBase・Unity 物へ逆参照させない。UniTask のみで単体確認 | 0 → +55 |
| `SceneSystem/SceneDirector.Operations.cs` 新規 | `public partial class SceneDirector` の internal 入口と private な保持型。要求への対象の割り当て、合流の共有、未成立の確定と解体時の切離し。実 Director の合成テスト | 0 → +130 |
| `SceneSystem/SceneDirector.cs` | 個体と合流中の操作の格納、Release。寿命は ScenePair または一回の in-flight。コンストラクタは不変 | 337 → +20 |
| `SceneSystem/SceneDirector.Loading.cs` | 既存の一つの Add 経路で対象を確定し、従来と追跡付きの呼び手を合流させる | 764 → +70 |
| `SceneSystem/SceneDirector.Unloading.cs` | 要求が見た相手の捕捉と実除去の 2 経路からの通知。失敗回収の再開も同じ出口を通る | 493 → +35 |
| `SceneSystem/SceneDirector.FailedLoadCleanup.cs` | 発生時に捕捉した組で失敗回収の対象を絞り、合流・保留解除を次の個体へ漏らさない | 349 → +25 |
| `Streaming/ITrackedSceneStreamingBackend.cs` 新規 | 既存 backend の任意の拡張と要求の値型。距離単位の発行・照会を同じ供給元から取る。Game もテストも使う | 0 → +45 |
| `Streaming/SceneDirectorStreamingBackend.cs` | 上記と Director の内部入口を接続。従来の priority・Verbose・表示なしの指定は一元化 | 68 → +20 |
| Game `Distance/DistanceSceneOperations.cs` 新規 | 距離ドライバへ渡す internal な ISceneStreamingBackend。旧枝の発行停止と待ちを所有し、Framework の要求と個体だけを知る。時刻・空間計算なし。実待機数を internal で観測。信号を制御した単体確認 | 0 → +160 |
| `Season/SessionSeasonController.cs` | 距離分の内側の decorator を上記に置き換え、切替の待ちと再試行に接続。既存の非距離操作と Game 固有の切替順を保持 | 675 → −20 |
| `unity/Assets/OneStarMaker/Tests/Scene/SceneOperationTests.cs` 新規 | Director の要求と対象をテストごとの合成木で対照。既存の TestableSceneDirector を使う | 0 → +280 |
| `unity/Assets/SampleGame/Tests/Streaming/DistanceSceneOperationsTests.cs` 新規 | 要求と終了を別々に進めるテスト用 backend で距離追跡を検証。要求と終了の逆転、再入、残件の境界 | 0 → +200 |
| 同 `DistanceSeasonIntegrationTests.cs` 新規 | 実 Director の状態機械と Game の切替を同じイベント列で検証 | 0 → +260 |
| 同 `SessionSeasonControllerTests.cs` | 既存テストの注入元だけを新しい契約に適合させる。既存 assert は弱めない | 804 → +45 |

500 行を越える Director の部分型は個体の選択・照合・除去の位置に限定して接続し、合流の状態は Operations へ分ける。Season は既に発行・切替・購読を持つので距離側の未完了管理を独立させる。既存 804 行の fixture に実 Director の構築を混ぜない。製品の新規型は既存の `OneStarMaker.Runtime.SceneSystem`、`OneStarMaker.Runtime.Streaming`、`SampleGame.InGame.Streaming` と各 asmdef に置き、個体、要求、Game の枝という寿命の差で分ける。§5 の数の観測は既存のテスト専用可視性から internal の読み取りだけを使う。必要なら `IssuedOperations/IssuedSceneOperationRegistry.cs`（265 行）と `IssuedOperations/SceneTerminalTracker.cs`（194 行）に各 1 行、`_ops.Count` と `_byInstance.Count` のみを足す。

## 4. 実装計画

### 4.1 公開する最小の契約

- `SceneSystem.ISceneLifetime` は同じ参照が同じ個体を表す。公開するのは多重・事後待機できる `UniTask<SceneLifetimeEnd> Ended`。終了理由は `Removed / CancelCleanedUp / DirectorClosed`。実装の `SceneLifetime` は internal sealed。外部 backend も自身の読取専用の参照を供給できる。永続 ID、参照カウント、所有権や解放権を渡さない。`DirectorClosed` は追跡打切りであり資源解放でも正常な切替許可でもない。
- `Streaming.ITrackedSceneStreamingBackend : ISceneStreamingBackend` が `BeginAdd(string cellId, int priority)` と `BeginRemove(string cellId)` で `SceneStreamingOperation` を同期で返す。公開 readonly struct のコンストラクタ引数と読み口は `UniTask Request` と `UniTask<ISceneLifetime?> Target`。それぞれ一度だけ消費する。Request は従来と同じ戻り、取消・例外を伝える。Target は要求に対応した個体、成立しなければ null。Request の成否を問わず、遅くとも Request 完了時には Target を正常に読める。どちらの完了も Ended を待たない。null を撤去通知に変換しない。発行した操作ごとにこの組を渡す。別の要求で同じ対象を共有できる。
- 既存 `ISceneController`、`ISceneStreamingBackend`、SceneDirector の公開メソッドと constructor、SceneEvent、SceneState は不変。`SceneDirectorStreamingBackend` が追加の interface を実装する。Game の内部コンストラクタではこの能力を型で要求する。既存の具象 backend を渡す配線はそのまま。別 backend に無言で旧動作へ落ちない。任意の Add の全引数に対応する第 2 API や利用者の手動登録は増やさない。

### 4.2 Director が確定する時点

1. 通常 API と追跡付きの入口は同じ本体を通す。`_inFlightAddScenes` の先発に従来の完了源と一度だけ決まる対象を持たせ、後発はその両方を共有する。合流時の priority 無視、例外の観測と Joined の記録順は維持する。
2. 既存 IsActive への早期復帰ではその組、旧個体の unload / cancel 通過待ちでは未確定。対象自身の `LoadSceneBase` に要求を明示的に渡し、既存なら選択時、新規なら `_currentScenes.Add` 直後、ユーザーコードやイベントの前に組を記録する。PreLoad 合流では先発の選んだ組を共有する。先行する祖先や他の子を対象にしない。要求が例外や取消で終わっても、選択済みの対象を保持する。内部の記録と外部への通知は分け、要求を返す段階で Target を確定する。未成立なら null。同期 throw は発行前だけとする。
3. Remove は内部入口の最初の辞書照合で捕捉する。対象なし、既に撤去中、保留済み、`LoadCts.Cancel` の同期再入も含む。実際の通常撤去と取消後の掃除では、当該組とその保留を辞書から外し、既存イベント送出の finally でその組の終了を一度だけ確定する。イベントの例外は隠さない。除去前の失敗を終端にしない。Release は現在の組を退避し、辞書の片付け後に未終了分を DirectorClosed で閉じる。資源解放は従来の ReleaseAll が担う。

**同名への再入**　A の終了通知の中で B の Add と Remove が両方走り得る。このとき旧 A のスタックはまだ戻っていない。

- 同じ Add に合流できるのは、先発がまだ対象を選んでいないか、選んだ組が現在も同じで `IsUnloadStarted` と `IsLoadCanceled` のどちらでもない場合。保留登録だけでは個体を交代しない。撤去が始まったら後発は別要求として従来の通過待ちへ進む。同じ新要求への追加の後発はそこへ合流する。
- Add、PreLoad、UnityLoad、Unload の合流は各先発の対象と照合し、finally は辞書の値が自分の先発の時だけ外す。すでに合流した待ち手には元の完了源を渡し続ける。Unload の Joined 判定も同じ比較を使う。異なる個体の合流を切る以外に既存の合流を変えない。
- 作成した組を登録時からローカルに保持する。保留の消費と解除、CTS の切離し、遷移計画、取消と失敗の回収でも、await 後に現在の組と照合する。`RecoverFailedLoadAsync` は当初の組を受け取り、別個体のロードを待ったり後から同名で捕捉し直したりしない。古い finally が新しい保留を消す経路を閉じる。中央に完了履歴を増やさない。

### 4.3 Game が決める切替順

1. 季節の枝を作るたびに `DistanceSceneOperations` を作り、`IssuedStreamingBackend` を置き換える。距離の Add / Remove は両方ともここだけに通す。`BindIncompleteForIdentity`、`RememberAddOp` と SceneTerminalTracker に距離分の履歴を積まない。源流の初回 Add を距離 Remove で外す場合、既存通知で源流分、新しい対象で距離分が閉じる。`IsLoaded` は従来の Stable 再照合を委譲する。
2. 発行前に処理中の数を増やす。内側の Request を一度 await し、成功・例外・取消のどの場合も finally で Target を取得する。参照単位で重複を除き、終了済みならその理由を読み、生存中なら集合に加えてから処理中の数を戻す。発行前の同期 throw でも数を戻して再送出する。距離政策には元の結果を返す。ここでいう要求の終了は内側の Request を観測し対象の引継ぎを終えた時点。外側の呼び手の継続や次の Tick は待たない。
3. 生存する個体ごとに一つの待ちで Ended を観測し、その参照だけを除く。重複 Remove や同期再入でも一時的な空を公開しない。終了待ちの開始と finally で実際の待ち数も数える。`DirectorClosed` は事後観測でも枝に失敗として保持する。検知時には枝専用の取消信号で親終端・台帳・個体表を含む待ち手を起こし、切替を失敗させる。再待機でも成功させない。Director 自体の異常終了や戻らない I/O からの復旧は保証しない。
4. 切替開始時に旧枝を終了処理中として保持し、旧ドライバを止めて距離発行を閉じる。親 Unload を先に発行する。既存の発行済み操作と観測個体に加え、距離分の要求と対象が空になるまで待ってから旧枝を手放す。切替の待ちだけが取消された場合、同一季節の no-op は使わず、再要求で旧枝の未完了分を再び待つ。排他と通常の同一季節 no-op は維持する。待機は呼び手とセッションの停止にも連動させる。Stop / Dispose は同期で発行を止め、既存の回収を妨げず、残件を完了に偽装しない。
5. 既存の単体テスト用 backend は新契約を満たすテスト用の供給元で包む。実個体と終端の対応は実 backend の統合テストで確認する。テスト専用の公開 constructor や本番用の分岐は作らない。

### 4.4 変更順と制約

- B は失敗順序の fixture → 個体の終了と要求の対応 → backend → 距離の待ち → 統合と反復の順。変更前の再現は現行 API だけで構成した切替テストを先に置き、有限のフレーム上限と未完了の観測で反例を示す。A の部分実験で代用しない。
- Game → Framework の一方向。asmdef、InternalsVisibleTo、アセット、配線の新規依存、既存 14 状態と遷移所有者 SceneLifecycleManager を変えない。NecessaryAlways は親が子を待ち、距離セルは親 Stable 後の明示 Add。LoadType 共通の親先行待ちは作らない。Asset は IAssetManagement と既存所有者で管理。Editor 依存、record、Task.Delay、Thread.Sleep を入れない。Unity 側の編集・新規 C# は先頭に `#nullable enable`、Unity オブジェクトは `== null`。公開ログは ILogger<T>。path 予算を守る。
- 予定外の公開面・寿命・依存・失敗契約が必要なら A を新 revision で再開。既知の別経路の修正を混ぜない。#281 の constructor 計画、#239 の距離政策検証とファイルが接する場合は着手前に差分を再照合する。
- 分割の判断。個体との対応を確定する側とその待ち手を別々に出しても逆順の問題は閉じないため、一つの縦断スライスとする。別の発行元の移行と遷移全体は §1 へ分ける。Game で await 前に一度だけ Query する案は、旧個体の撤去待ちと生成前の合流で対象を確定できず、単純な null 完了は生存中の見落としを隠すので採らない。

## 5. テストとレビュー計画

Windows、Unity 6000.6.9f1、Editor を閉じた専用 checkout で `pwsh tools/run-tests.ps1 -WithGraphics -Filter '<対象>'`。実行前にプロジェクト・版・path 予算・既存 Editor を確認し、Harness README の停止規則を読む。発見用の起点は `OneStarMaker.Tests.SceneSystem;OneStarMaker.Tests.Streaming`。B はこの T1 と変更型の既存の参照テストだけ、全回帰なし。変更前の反例は次表の AC1 の Game 側を単独指定し、終了したセルと先へ進めない切替を記録する。コンパイル失敗や停止だけを再現としない。

### 判定 C で必須のテスト

下表で F は `OneStarMaker.Tests.SceneSystem.`、G は `OneStarMaker.Tests.Streaming.`。完全名は接頭辞、クラス名、ドット、メソッド名の連結。新規は非パラメーター化。GO 候補の限定 filter は下の全クラスの完全名を重複なくセミコロンで連結する。

| 条件 | テスト（最初の 12 件は新規） |
| --- | --- |
| AC1 | G `DistanceSeasonIntegrationTests.DeferredRemove_SwitchesWithoutReentry` |
| AC1・4 | G `DistanceSceneOperationsTests.EndBeforeReturn_KeepsRequestPending` |
| AC2 | F `SceneOperationTests.JoinAndRepeat_ShareOnlyOneLifetime` |
| AC2 | F `SceneOperationTests.Reentry_DoesNotAdoptOldTarget` |
| AC2 | F `SceneOperationTests.ReentrantRemoval_KeepsSuccessorPendingUnload` |
| AC3 | F `SceneOperationTests.CancelAndMissing_DistinguishTarget` |
| AC3 | F `SceneOperationTests.StabledFault_RetainsTargetUntilRemoval` |
| AC4 | G `DistanceSeasonIntegrationTests.ParentExit_WaitsForLoadingCell` |
| AC4 | G `DistanceSceneOperationsTests.CancelWaitAndStop_DoNotCompleteLiveTarget` |
| AC3・4 | G `DistanceSceneOperationsTests.DirectorClosed_FailsCurrentAndLaterWaiters` |
| AC4 | G `DistanceSeasonIntegrationTests.CanceledSwitch_ReentryWaitsForOldBranch` |
| AC5 | G `DistanceSeasonIntegrationTests.RepeatedVisits_KeepOnlyLiveTargets` |
| AC2・3 | F `SceneDirectorConcurrentAddSceneTests.Concurrent_AddSameCellTwice_SecondAwaiterCompletesOnlyAfterStable`、F `SceneDirectorTelemetryTests.DeferredUnloadAndRepeat_AreSeparateRequests` |
| AC3 | F `SceneDirectorCancellationTests.UnloadScene_DuringPreLoadWindow_CancelsViaLoadCts`、F `SceneDirectorFailedLoadCleanupTests.AddScene_StabledException_KeepsStableScene_WithoutPending` |
| AC4 | G `StreamingIntegrationTests.Backend_RequestAdd_PropagatesPriorityAndVerboseTelemetry`、G `StreamingIntegrationTests.PendingUnload_CellStabilizes_ThenAutoUnloads`、G `SessionSeasonControllerTests.SeasonSwitch_WithEnvironmentCompanionAndDistanceRemove_CompletesBoundOps`、G `SessionSeasonControllerTests.DelayedLightingTerminal_BlocksSameSeasonReentryUntilObservedInstanceEnds` |

- 実 Director は既存 `SceneDirectorTestBase` と `TestableSceneDirector`。本番の辞書・状態遷移・合流・通知を通し、Unity Scene の I/O は差し替える。`SceneLoadGates`、PreLoadAction、StabledAction と UnitySceneUnloadAction で前後を固定する。生成前の失敗は未登録名、対象なし Remove は同じ名前で別に試す。Closed は生存中の個体を持つ Director を Dispose して確認。加入・既存・撤去中は参照同一性と終了の回数を assert する。
- Game 側も同じ基底と既存の friend assembly で合成する。`SessionSeasonControllerTests` の木に Spring の非源流 Cell を 1 個追加。源流との中心距離を 250、体積は非ゼロ。両方の中心から 550 超の遠点を置く。`SceneDirectorTerminalEvents`、実 backend、実 controller、focus を null に保つ既存 driver factory を使う。初期 WorldReady 後、driver の Controller.Tick を直接進める。非源流セルだけのロードを止め、Loading を確認して遠点へ移し、保留・通知・要求復帰を記録。切替は `RequestSeasonAsync("Summer", 0, 4, ct)`。AC4 は遠点を経ず親を外す。新旧の Factory 生成、辞書、対象参照、終了理由、要求の結果と残数を照合する。待ちにはシグナルと失敗用の有限上限を使い、finally でゲート解放・待機取消・後片付けを行う。
- AC1 は源流の既存台帳も閉じることを確認。追跡付き経路も既存テストと同じ `LastLoadPriorities` と Verbose 受信で照合する。AC2 は通常 API 先発・追跡付き先発の両方を使う。旧 A の Ended から同期で同名 B を Add し、直ちに Remove して B の実撤去を確認する。さらに旧 A の保留消費・取消・失敗回収時は事前に購読した Removed / CancelCleanedUp から再入し、B を Loading に止めて Remove し、A 復帰後も B の保留が残り、解放後に B が消えることを確認する。
- AC3 は PreLoad 中の距離 Remove による取消（Add 正常復帰）と、外部トークンで取り消した先発への合流（OperationCanceledException）を区別する。AC4 は親終了・距離子未終了で Summer への待ちを取り消し、Spring 再要求が子の終了を待ち新しい Spring を生成するところまで見る。Stop 後の新規発行も試す。単体では旧要求の結果と対象終了を独立に解放し、旧結果が新個体の残数を変えないこと、解体が要求復帰の前後どちらでも枝に失敗が残ることを確認する。`DirectorClosed_FailsCurrentAndLaterWaiters` では controller にテスト用 backend を渡し、旧台帳が待機中でも解体を観測した場合は切替失敗を確認する。
- AC5 は源流を原点とした XZ 平面で、対象と近点を X = +250、遠点を X = −350 とし、Z は共通。源流まで 350、対象まで 600 なので源流を保持したまま対象だけを出し入れできる。実際の終了待ち数を集合の要素数と別に測る。GC の時刻やログの沈黙を成功条件にしない。
- 停止を見つけるテストはゲート前後で切替タスクの状態と次の Add の有無を対にして assert する。成功を待つ箇所は解放後 120 フレームを失敗上限とし、超過時は残った対象・要求と最後の通知を報告する。単なる時間切れで原因を断定しない。
- 変更前の Game 統合 fixture を B の T1 で初めて確認し、成立しなければテスト配線と製品の失敗を区別し、必要な公開面が変わるなら A へ戻す。正式な判定は C が行う。独立した動作確認・手操作・目視・高コスト証拠・判定 C の照合 script はなし。既存 runner の step と XML を直接照合する。

### 誤った実装の patch と判定

判定 C が各 1 件を別々に製品へ入れ、右のメソッドを含むクラスを完全名で単独指定して表のメソッドが当該違反で失敗することを確認する。テスト改変、compile error、無関係な失敗や runner の停止は反証にならない。

| patch | 条件と誤り | 名指しのメソッド（完全名は上表） |
| --- | --- | --- |
| P1 | AC1　要求が戻る前に終了した対象を待ちの集合に残す | DeferredRemove_SwitchesWithoutReentry |
| P2 | AC2　unload 通過待ちで旧個体を Add の対象とする | Reentry_DoesNotAdoptOldTarget |
| P2b | AC2　旧 A の取消後に同名 B の保留も外す | ReentrantRemoval_KeepsSuccessorPendingUnload |
| P3 | AC3　Stable 後の例外で対象を null へ落とす | StabledFault_RetainsTargetUntilRemoval |
| P4 | AC4　旧枝の待ちから距離分を外す | ParentExit_WaitsForLoadingCell |
| P5 | AC5　同一個体への保留 Remove ごとに別の終了待ちを積む | RepeatedVisits_KeepOnlyLiveTargets |

- `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、`git diff --check`。発見 C と独立レビューが同じ実装 head を別々に読んだ後、別 session の判定 C が限定 run と patch の run を取る。通常 run は今回の step 成功・exitCode 0、XML の上表全件 Passed、欠落・失敗・Inconclusive なしを確認。元の head とコマンド、XML、ログ、step、patch、終了の原記録を渡す。監査には所見を含めない。各段の取得案内は §0、同一 PC の Artifact Storage で固定・別 session が取得を確認する。
- 独立レビュー・証拠の監査は必須。実装・判定と別 session で所見を隔離する。証拠監査・外部実装レビューの扱いと突合を終えてから、検証側が最終 head で `pwsh tools/run-tests.ps1 -WithGraphics`（空 filter、Inconclusive 0）を 1 回。全回帰ゲートの適用除外なし。結果と証拠は判定 C から分ける。
- A0・A1・A3 は OpenAI Codex。独立レビュー・証拠の監査の実績は実施時に記録する。

### 5.1 A2 の独立レビューと A3 の採否

3 件は OpenAI Codex の別セッション。同系列による独立性制約あり。会話履歴と互いの所見は渡さず、同一 PC で確認した。目的・利用者の文言は変更していない。

| 観点と固定入力 | 指摘と採否 |
| --- | --- |
| 目的。原文のみ SHA-256 `F27E4A66CA0A27185FA2366082EAA0992B69C7F6654093E62A5E1A17C6F81930` | 採用。旧要求の結果と後始末が新個体を変えないことを AC2 に具体化。手動の番号発行・取消・履歴掃除、再入禁止、全ロード待ち、物理的な即時中断は不要。待つ範囲は切替に関わる旧枝に絞る |
| 代替構成。§0 の base と A0 のみ SHA-256 `CE0935FF8C4C0EFDDA91325C250569D88AEEB9E6B2F2AC82D06D0402A023DD86` | 枝単位の発行停止、要求数と参照集合、合流元との一致を個別に検証する案を採用。枝の待ち全体を Framework の backend に持たせる案は不採用。源流・Lighting・季節の再要求を含む待ちの範囲と順序は Game が決める。Framework は個々の対応を保証する |
| アーキテクチャ。§0 の base と A1 の固定 copy SHA-256 `FE5243744CC67F99432756EAB28EEC480427DD0309AB19FBF0ADFC22BD94B751` | 採用。終了通知中に後発が旧 Unload に合流する経路と、旧処理が後発の保留を消す経路を §4.2 で対処する。閉鎖失敗の保持、切替取消後の同一季節の扱い、要求を観測する時点は §4.3。§5 で取消の 2 経路、源流を保つ遠点、実待機数、priority と Verbose を区別した |

公開する寿命は他の backend も供給できる読取専用 interface とした。対象の決定権、依存方向、枝の所有者は初稿を維持する。上記は指摘された経路の具体化で、A2 の再実施は不要と判断。保留の技術判断はない。外部計画レビューは未実施。

## 6. Phase B 実装結果

未着手。動作確認は単独の対象なし。実装・検証を実施済みと扱わない。

## 7. Phase C

未実施

## 8. Phase C′

未実施

## 9. Phase D

未実施。保存・引渡し、マージ判断、harvest、終了と後始末は未完了。
