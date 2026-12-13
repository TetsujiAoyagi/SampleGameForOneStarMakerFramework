# SceneSystem の追加・撤去要求と個体の寿命を対応付ける

## 0. メタデータ

- type: `slice`
- status: `D`（判定 C は GO（develop を取り込んだ head で再利用の点検済み）、証拠の監査は PASS（3 巡目）、全回帰ゲートは通過（`b1fd6498`）。owner がマージを指示済み。Phase D の保存・引渡し確認と harvest は済み（§9）。本書は次の commit で削除する）
- task: `scene-operation-lifetime`
- branch: `codex/scene-operation-lifetime`（base は `develop`）
- implementation base commit: 7e674e6e9f209d0e224cce6855aa5c37b58d5ff7
- implementation head commit: b1fd6498075b3befaa38437f656935bee89d8836
- A3 凍結記録: 2026-12-13、owner が最新コメントへの対応完了を条件に凍結を指示。§5.2 の 2 件を反映・公開し、保留なし。revision 3（改訂 commit `239a9084f775c9877c37ae05af443266539ac381`）の §1〜5 の計画と受け入れ境界を凍結した。§5.1・5.2 は採否の履歴。
- risk: `high`（寿命、非同期の合流、公開面）
- owner: root
- created: 2026-12-13
- expires: 2027-02-28 または Phase D の取り込み。期限時は owner が更新・廃止を判断する。
- harvest to: Architecture [05 章](../../unity/Assets/Docs/Architecture/05-scene.md) の要求と個体、親子の準備順、[21 章](../../unity/Assets/Docs/Architecture/21-scene-streaming.md) と [Streaming 現況](../streaming/STREAMING_CURRENT_SPEC.md) の距離セルの切替。未解決の経路を残し、保存・引渡し確認後にこの文書と索引を削除する。
- Phase A snapshot の取得案内・状態: A → B・C・C′、確認済み。同一 PC のこの task の個別取得案内（Phase A revision 3）に固定した。ローカル固定済み（未昇格）。別セッションで取得・検証・閲覧済み。対象は改訂 commit の §1〜5 の計画本文。§1 のレビュー経緯と §5.1 以降の所見は含めない。
- Phase B result snapshot の取得案内・状態: B → 発見 C・独立レビュー・判定 C、ローカル固定済み（未昇格）。同一 PC のこの task の個別取得案内（Phase B）に固定した。外部実装レビューと再レビューの P1 対応、追加テストの呼び名の整理、発見 C の差し戻しの修正の後の head で固定し直した（以前の head の案内は置き換え済み）。以前の head（`b815855f`）の案内は、発見 C の別セッションが取得し、manifest の全件の hash と、収録した変更集合が base..head の差分と一致することを確認済み（2026-12-13）。今の head（`db08ecbb`）の案内も、発見 C の別セッションが取得し、manifest の全件の hash、変更集合と base..head の差分、§6 の本文と記録 commit `03b28054` の §6 の一致を確認済み（2026-12-14）。対象は implementation base から head までの完全な変更集合、§6 の本文、T0・T1 の原記録。発見 C の所見は含めない。
- evidence bundle の取得案内・状態: 判定 C → 証拠の監査・D。同一 PC のこの task の個別取得案内（判定 C）に固定した。ローカル固定済み（未昇格）。判定 C の判断担当が別 session で取得し、全 194 file の検証と、変更集合が base..head と一致することを確認済み（2026-12-14）。P2 の取り直し分（P2r）は追加の取得案内（判定 C、P2 の取り直し）に固定した。ローカル固定済み（未昇格）。判定 C の判断担当（取り直し後）が別 session で取得し、fetch が manifest と全 11 file を検証した（2026-12-14）。元の bundle は置き換えていない。証拠の監査の 2 巡目の指摘で P1 を同じ bytes で取り直した分（P1r）も追加の取得案内（判定 C、P1 の取り直し）に固定し、進行役が別 session で取得した（fetch が manifest と全 12 file を検証）。証拠の監査は 3 つの案内を入力にした。develop を取り込んだ head（`b1fd6498`）の限定 run は追加の取得案内（判定 C、develop 取り込み後の限定 run）に固定した。ローカル固定済み（未昇格）。判定 C の判断担当（再利用の点検）が別 session で取得し、fetch が manifest と全 10 file を検証した（2026-12-14）。全回帰ゲートの run は判定 C の bundle と分けて、同一 PC のこの task の個別取得案内（全回帰ゲート `b1fd6498`）に固定した。ローカル固定済み（未昇格）。同じ判断担当が別 session で取得し、fetch が manifest と全 10 file を検証した。
- C′ blind bundle の取得案内・状態: 進行担当 → 独立レビュー・証拠の監査。独立レビューの入力は同一 PC のこの task の個別取得案内（C′ blind）に固定し、今の head で固定し直した。ローカル固定済み（未昇格）、別セッションでの取得確認は未実施。対象は base..head から `docs/handoff/` を除いた変更集合、§6 の blind 版（外部の所見・発見 C の所見と、それらへの対応の記述を除いたもの）、T0・T1 と追加テストの効きの run、変更前の反例の原記録。固定後に所見の語を grep し、残りは無関係の語だけと確かめた。独立レビューの進行担当が別セッションで取得し、manifest の全件 hash と、patch が base..head（`docs/handoff/` を除く）と一致することを確かめた。証拠の監査の blind 入力は未生成。PR と他担当の所見を渡さない。
- 引継ぎ票: 次は Phase D（進行役が起こす）。保存・引渡し、マージ、harvest、終了と後始末。owner は Phase C の完了後の Phase D・マージ・後始末を指示済み（2026-12-13T15:31:21Z、§9 に記録する）。Phase C は完了した: 判定 C は GO で、develop を取り込んだ head `b1fd6498` で限定 run を取り直し 22 件の patch の run を全部再利用した（§7）。証拠の監査は PASS（§8、3 巡目）、全回帰ゲートは通過（`b1fd6498`、§7）。implementation head 欄は develop の merge commit `b1fd6498` に進めた（スライスの差分は `db08ecbb` と同じで、merge は develop の変更だけを足した。§7）。マージする head までの差分が HANDOFF・文書だけなら全回帰を流し直さない（flow の「通過の後に head が変わった時」）。読む範囲は §0、§7 の「判定 C の再利用の点検」と「全回帰ゲート」、§8、§9、harvest to の文書。
- 必要な環境と停止点: 専用 checkout、リポジトリの読み書き、同一 PC の取得案内、Unity 6000.6.9f1 とグラフィックス環境が必要。手動操作や外部資格情報は不要。Editor と Harness の規則に従い、B は限定確認と実装結果の固定・引渡しまで（完了）。発見 C と独立レビューは実装・判定と別 session で、Unity を走らせない。凍結条件を変える場合は A を新 revision で再開する。C・C′ と全回帰は別担当。独立レビュー・証拠の監査に他の所見を渡さない。

## 1. 目的と対象外

- 目的: Scene の追加・撤去で、要求がどう終わったか、どの個体に作用し、その個体がいつ終了したかを区別できるようにする。同名への再入や処理中の終了でも、古い要求が次の個体を変えず、距離セルの撤去後に季節を切り替えられるようにする。
- 利用者: SceneSystem で OnDemand の Scene を出し入れするゲーム開発者。最初の利用例は距離セルと季節切替を組み合わせる開発者。

**方針**　SceneSystem が要求ごとの対象と終了を確定する。通常の OnDemand 子だけでこの契約を検証し、最初の製品側の利用例として距離セルに適用する。Game はどの季節のどの要求と個体を待つかを決める。

[発端の評価](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/282#issuecomment-7661848897) と [revision 1 への計画レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/285#issuecomment-7662391433) を受け、owner が共通契約への変更と push を指示した。追加・撤去の時点のずれは [通常の OnDemand 子](../../unity/Assets/Docs/Architecture/05-scene.md#57-loadtype) にも起こるため、目的と利用者を改めた。この時点の指示は改稿・公開まで。元の目的は「距離で読み込むセルについて、ロード中の離脱や同名セルへの再入があっても、発行した要求とその対象の寿命を正しく追え、終了済みのセルが次の季節への切替を妨げないようにする。」、利用者は「SceneSystem を使ってセルの出入りと季節の切替を組み合わせるゲーム開発者。」。

### 現況と再現する順序

- **通常の要求**　`ISceneController` の AddScene / UnloadScene は UniTask だけを返す。`SceneDirector.Unloading.cs:44–94` は最初の組を見て表示を待ち、復帰後に名前で RemoveScene を呼ぶ。表示を待つ間に別要求が個体 A を撤去し同名 B を追加すると、古い要求が B を撤去し得る。
- **Director の解体**　`SceneDirector.Loading.cs:160–164` の旧個体待ちは辞書から消えると進む。`SceneDirector.cs:309–319` の Release も辞書を空にする。未選択の要求には終了を通知する個体がなく、選択済みでも Request が戻るまで対象を読めない利用者がいる。
- **距離セル**　次の順序が、通常の要求の完了と個体の終了を別々に扱う理由になる。

1. `WorldStreamingController.cs:114–137` は Load 半径の中で発行した Add が未完了でも、次の Tick で保持半径を出ると Remove を出す。`SceneDirector.Unloading.cs:57–72` は PreLoad 中なら取消を要求し、その窓を過ぎると保留して戻る。保留は `SceneDirector.Loading.cs:264–281` が Add の戻りより前に消費する。
2. `SessionSeasonController.cs:534–578` は Add 復帰後に初めて個体を捕捉する。既に消えた個体の Removed は `SceneTerminalTracker.cs:149–157` が登録前なので捨てる。`TryCaptureAndBind` は null で戻る。未完了 Add があるため Remove も閉じない。
3. 旧枝を閉じると未完了の要求が `WaitAllIncomplete` に残る。先に同名へ戻ると `IssuedSceneOperationRegistry.cs:85–98` が未登録の旧要求も次の個体へ結ぶ。逆に Stable 後のフックが投げると Add が失敗しても個体は残る（`SceneDirector.FailedLoadCleanup.cs:116–120`）。
4. 評価時の .NET 実験（`d6c991a4`、上記実装は base と同じ）では Director と Scene の代役を使い、通常順で未完了 0、逆順で 2、同名再入で旧 2 件と新 Add が同じ世代になった。通常 1,000 往復後の操作と個体の辞書はそれぞれ 2,000、1,000 件。Unity 実行、実機の停止、メモリ量の実測ではない。製品コードの `RequestSeasonAsync` 呼び出しは初回 Spring のみ。テストは既存の内部入口から季節を切り替える。

先例は [#48 の個体世代への紐付け](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/commit/8a013763501201908cd938e852a6077acc06fe76) と #149 の major Event の await 前の捕捉。距離セルでは発行時に前回の個体がまだ撤去中の場合もあり、発行側から名前で照会するだけでは今回の相手を決められない。

### 利用者の入力

| UC | 利用者が決めることと理由 | 自動で決まること |
| --- | --- | --- |
| 通常の OnDemand 子を開閉する | 開発時に既存の identity と親・LoadType を定義し、実行時にどの Scene をいつ追加・撤去するか決める。追跡が必要な呼び手は共通入口を選ぶ | 対象個体、先発への合流、終了理由、Director の閉鎖。通常の優先度・表示・計測は既定値。世代管理は不要 |
| セルに近づき離れる | 開発者が既存の SceneResource の identity、親、OnDemand、距離対象、体積を宣言し、プレイヤーが移動する。配置と視点が需要を決める | 既存の距離・優先度・同時数、要求の相手、終了時点。世代の入力や登録順の指定は増えない |
| 旧枝を閉じて次に入る | 開発者が既存の季節と開始セル、取消トークンを渡す。行き先と待ちをやめる時を決めるため | 旧枝が待つ要求と個体、再入時の分離。季節切替 UI は作らない |

### 対象外と後続の問い

共通契約の対象は Director の Add / Unload と同一対象への合流。非距離の OnDemand 子と距離セルで実証する。Game では既存の季節の下の OnDemand セルを、一つの距離ドライバが発行する。初回の源流セルを既存経路で足して距離で外す組合せも含む。親の撤去開始前に受理済みの距離 Add は、まだ子が見えていなくても今回扱う。

| 問い | 所有先（未作成は候補名。着手の決定を含まない） |
| --- | --- |
| companion・major Event・源流の Add 自体の移行、既存台帳全体の履歴、親の撤去開始後に新しく子の要求を受ける一般規則 | `SCENE_BRANCH_ADMISSION`（候補）。[24 章の既知事項](../../unity/Assets/Docs/Architecture/24-rendering-system.md) は残す |
| IncrementalAlways 子が保留を消費しない問題、任意の重複遷移・SwitchScene・GoBack の完了、全呼び手の移行、具象型の配線解消 | `SCENE_INCREMENTAL_UNLOAD` と `SCENE_TRANSITION_COMPLETION`（候補）。今回の終端は Ready、可視化、遷移全体の成功を意味しない |
| S-9 の精密な時刻、VFX 用テスト入口、Content Build の再編や LAN | [S-9](STREAMING_S9_PROGRAM.md)、#281、[S5](EDITOR_WORKFLOW_PROGRAM.md)・[Content 計画](PLAY_CONTENT_RESOLUTION_PROGRAM.md)。この計画から順序・採否を変えない |

## 2. 意思決定と受け入れ境界

**問い**　同名の Scene が入れ替わっても、要求の結果、対象個体、その終了を共通の入口で区別でき、距離セルで旧枝を正しく閉じられるか。

### 進める最低条件

| 不変条件 | 崩しうる経路 |
| --- | --- |
| I1 旧個体の要求を別の個体の終了で閉じず、その逆も起こさない | 登録前の Removed、CancelCleanedUp、名前での一括結合、合流、通知からの同期再入、親と子の撤去の競合、旧個体の unload 中に発行した Add |
| I2 生きた対象や実行中の要求が残る間に、旧枝の終了を成功させない | Unload の早期復帰、Stable 後の例外、親からの回収、待機者の取消、Dispose、通知の直後も Add が復帰中の順序 |
| I3 同一個体への通常処理で従来の戻り・例外・合流を守る。親子のロード順、距離再照合、同期の停止を変えない | 寿命終了まで Tick 側を塞ぐ変更、例外の成功変換、親子の待ち合わせ、Stop で未完了を消す変更 |
| I4 片付いた距離往復の個体と要求を中央の追跡から手放す | 完了済みの辞書要素、同じ保留に対する毎 Tick の Remove、終了通知の購読や継続が残る経路 |
| I5 Director の閉鎖後に生成・登録・切替成功を許さない。閉鎖を知るために Request を待たない | 対象未選択、選択後の I/O、辞書 Clear で進む継続、同期再入、合流者、表示中の解体、同名の早期成功 |
| I6 親が回収する子から受理済みの距離要求が漏れても旧枝を復活させない | Factory 内、登録直後で状態が None の通知、撤去待ち中に親が交代した場合 |

探索は Director の Add 合流・PreLoad・保留・通常回収・失敗回収・解体、距離 backend、季節・源流・companion・Event の発行と終了の読み手、既存テストまで。全プラットフォームや外部の独自 backend、資源解放自体が投げた後の回復可能性は未確認。

- S1 対象が消え要求も終われば、再入や別の Tick を要さず旧枝の待ちが解ける。個体が成立しなかった要求も宙に浮かない。
- S2 次の季節と同名セルの新しい個体が独立に動き、正常な距離往復を繰り返しても終了済みの分が積み上がらない。
- S3 距離政策を使わずに共通契約だけで同じ保証を観測できる。解体の際も、有限の停止点を解放した後に要求と追跡が片付く。

### 受け入れ条件

| 条件 | 観測する合格境界。各行の対照を外せば不合格 |
| --- | --- |
| AC1（I1・I2・S1） | 実 Director のロードを止め、近 → 遠 → 保留 → 解放。Remove は先に戻り、対象はまだ未終了。Removed が Add の正常復帰に先行しても両要求が閉じ、旧セルへの再入なしで Summer の源流まで進む。逆に終端だけを先に渡し要求の復帰を止めた対照では進まない |
| AC2（I1・I3・S2） | 同じ in-flight Add の先発・後発、既存個体への Add、重複 Remove は同じ個体の終了を一度ずつ受ける。PreUnloading 通知から同期的に発行した場合も、撤去開始後の別 Add は新個体に結び、その Ended は新個体の終了まで未完了。旧通知の同期継続で再発行しても新個体の撤去や保留を妨げない。親が選んだ通常の OnDemand 子への再入 Unload は先発に合流し、フック・実撤去・終端は各 1 回。親の失敗時は自分の未進行分を解放し、別の先発を壊さず、待機中の Add が再判定できる。対象なしの Remove は後発に結び付かない |
| AC3（I1・I2・I3・S1） | PreLoad 取消では CancelCleanedUp、生成前の失敗では対象なしと元例外。Stable 後のフック例外は同じ例外を要求へ返し、対象終了は後の実撤去まで Game 側でも待つ。保留を繰り返しても取消・保留を実撤去と扱わない。Director の解体を Removed と報告しない。解体を観測済みの枝は再待機でも切替に成功しない |
| AC4（I2・I3・S1） | 距離 Add 中に季節を切り替えると、親が先に外れても該当の子が消えるまで次の Season は未発行。待機の取消後、同じ季節へ戻る要求も旧枝の残件を待つ。Stop / Dispose は待機せず、距離の新規 Add を失敗タスクで拒否し、Tick に同期例外を漏らさない。Lighting と既存 companion の待ち、G-6、優先度とテレメトリを維持する |
| AC5（I1・I4・S2） | 同じ非源流セルで通常順・逆順を交互に計 100 往復。各回、全要求と対象の終了後に距離専用の残件と終端待ちが 0、共有する旧台帳と個体表の要素数は往復前と同じ。Director が保持する進行中の操作と撤去の所有記録も往復前の 0 に戻る。ロードを止めたまま保持圏外で 100 Tick。保留中は未復帰の Add が 1、対象が 1、実際の終端待ちが 1。解放後はすべて 0。再入した個体の生存中はその待ちが残る。別に源流 A を距離で外して同名 B を距離で戻す。A の旧記録を B に結ばず、B の実撤去後に限り Summer を一度発行する |
| AC6（I1・I3・S3） | 距離情報を持たない通常の OnDemand 子を共通入口で操作する。先発と合流者は同じ対象を受け、終了が Add 復帰に先行しても後から同じ理由を読める。同じ名前の次回は異なる参照で生き続ける |
| AC7（I2・I5・S3） | 唯一の距離 Add が対象選択後・要求復帰前の場合と、共通入口で旧個体の通過待ち中で未選択の場合を分けて Dispose。両方で閉鎖は即時に観測できる。距離側の切替はゲートを解放する前に失敗し、次の季節を発行しない。解放後は §4.3 のとおり全要求・合流者が決着し、追加生成、再登録、Director の進行中操作と距離の残件がすべて 0。稼働中の同名 no-op は維持し、閉鎖後は切替前の active と切替中の同名要求も失敗する |
| AC8（I1・I3・S3） | 通常の表示付き Unload と共通入口の両方で Show 中に A を B へ入れ替える。旧要求は正常復帰し、B を触らず Hide は 1 回。共通入口の対象は A のまま。交代なしでは A を一度だけ撤去し、表示の例外は元どおり伝わる。Add から始まった遷移計画の表示中に A が交代しても、B・遷移先・履歴を変更しない |
| AC9（I2・I3・I6・S1） | 受理済みの距離 Add が Factory 内、登録直後の None、PreLoaded 通知中の各時点で季節切替。旧親を再生成せず、登録前は対象なし、登録後は取消が効かなくても元の対象を終了させる。旧枝の要求・個体が 0 になってから次の季節が一度だけ始まる。親の列挙で選択した子を二重に撤去しない（AC2 と共通） |

判定 C は上記全件の成立と不変条件への反証なしで GO、未達・必須証拠欠落は NO-GO。§5 の patch が未判定なら判定を完了せず、GO にしない。証拠の監査、全回帰、マージは別。後続の問いで現在の条件を増やさない。例外承認・決定記録・技術以外の未決事項はなし。凍結判断は §0 に記録する。

## 3. 責務マップ

パスは Framework の `unity/Assets/OneStarMaker/Scripts/Runtime`、Game の `unity/Assets/SampleGame/InGame/InGameSession/Streaming/Runtime` を起点とする。行数は base の現行 → 増減見込み。新規 C# には隣の .meta も付ける。

| ファイル | 責務、変更理由、所有と依存、検証境界 | 行 |
| --- | --- | ---: |
| Framework `SceneSystem/SceneLifetime.cs` 新規 | 個体の終端を後から待てる公開 interface と終了理由、internal 実装。実個体は Director だけが確定。呼び手から SceneBase・Unity 物へ逆参照させない。UniTask のみで単体確認 | 0 → +55 |
| `SceneSystem/ISceneOperations.cs` 新規 | 通常の Scene と距離 backend が共有する任意の操作入口、閉鎖の読取、要求の値型。Streaming 参照なし | 0 → +60 |
| `SceneSystem/SceneDirector.Operations.cs` 新規 | `public partial class SceneDirector` の `ISceneOperations` 実装と private な保持型。要求への対象の割り当て、合流の共有と撤去の所有記録、未成立の確定と解体時の切離し。実 Director の合成テスト | 0 → +230 |
| `SceneSystem/SceneDirector.cs` | ScenePair と進行中の操作の格納、Release と閉鎖信号。操作数を internal で観測。コンストラクタは不変 | 337 → +30 |
| `SceneSystem/SceneBase.cs` | PreLoad / PreUnload フック復帰時に解体済み個体を遷移させない。内部で渡した閉鎖信号を確認し、遷移の所有者は変えない | 398 → +10 |
| `SceneSystem/SceneDirector.Loading.cs` | 既存の一つの Add 経路で対象を確定し、従来と追跡付きの呼び手を合流させる | 764 → +95 |
| `SceneSystem/SceneDirector.Unloading.cs` | 撤去対象の捕捉、子孫を含む先発の取得・解放と実除去の 2 経路からの通知。失敗回収の再開も同じ出口を通る | 493 → +95 |
| `SceneSystem/SceneDirector.FailedLoadCleanup.cs` | 作成時の組で失敗回収の対象を絞り、合流・保留解除を次の個体へ漏らさない。親による回収予約も確認する | 349 → +35 |
| `SceneSystem/SceneDirector.Transitions.cs` | Add が起動した遷移計画に元の組を渡し、表示後の個体交代と解体後の履歴書込を防ぐ。一般の遷移結果の契約は変えない | 256 → +20 |
| `Streaming/ITrackedSceneStreamingBackend.cs` 新規 | 既存 backend への追加能力。共通の操作値と閉鎖信号を転送する | 0 → +25 |
| `Streaming/SceneDirectorStreamingBackend.cs` | 上記と 共通入口を接続。従来の priority・Verbose・表示なしの指定は一元化 | 68 → +20 |
| Game `Distance/DistanceSceneOperations.cs` 新規 | 距離ドライバへ渡す internal な ISceneStreamingBackend。旧枝の発行停止と待ちを所有し、Framework の要求と個体だけを知る。時刻・空間計算なし。実待機数を internal で観測。信号を制御した単体確認 | 0 → +160 |
| `Season/SessionSeasonController.cs` | 距離分の内側の decorator を上記に置き換え、切替の待ちと再試行に接続。既存の非距離操作と Game 固有の切替順を保持 | 675 → −20 |
| `unity/Assets/OneStarMaker/Tests/Scene/SceneOperationTests.cs` 新規 | Director の要求と対象をテストごとの合成木で対照。既存の TestableSceneDirector を使う | 0 → +400 |
| 同 `SceneOperationBoundaryTests.cs` 新規 | 非距離の子、表示と Director の解体。SceneOperationTests と同じ基底を使用 | 0 → +340 |
| 同 `SceneDirectorTransitionTests.cs` | 既存の計画用 Factory と表示ゲートを使い、計画を発行した個体の交代を検証 | 371 → +70 |
| `unity/Assets/SampleGame/Tests/Streaming/DistanceSceneOperationsTests.cs` 新規 | 要求と終了を別々に進めるテスト用 backend で距離追跡を検証。要求と終了の逆転、再入、残件の境界 | 0 → +235 |
| 同 `DistanceSeasonIntegrationTests.cs` 新規 | 実 Director の状態機械と Game の切替を同じイベント列で検証 | 0 → +345 |
| 同 `DistanceBranchClosureTests.cs` 新規 | 実 Director、発行済み Add と親回収の順、解体と切替を検証。共通の木と組立は DistanceSeasonIntegrationTests と同じファイルの internal helper に集約 | 0 → +240 |
| 同 `SessionSeasonControllerTests.cs` | 既存テストの注入元だけを新しい契約に適合させる。既存 assert は弱めない | 804 → +45 |

500 行を越える Director の部分型は個体の選択・照合・除去の位置に限定して接続し、合流の状態は Operations へ分ける。Season は既に発行・切替・購読を持つので距離側の未完了管理を独立させる。既存 804 行の fixture に実 Director の構築を混ぜない。製品の新規型は既存の `OneStarMaker.Runtime.SceneSystem`、`OneStarMaker.Runtime.Streaming`、`SampleGame.InGame.Streaming` と各 asmdef に置き、個体、要求、Game の枝という寿命の差で分ける。§5 の数の観測は既存のテスト専用可視性から internal の読み取りだけを使う。必要なら `IssuedOperations/IssuedSceneOperationRegistry.cs`（265 行）と `IssuedOperations/SceneTerminalTracker.cs`（194 行）に履歴総数と未完了数、観測中の個体数を読む internal プロパティだけを足す。Director の操作数には合流・実行中の保持だけを数え、現役の Scene 自体は含めない。撤去の所有記録数は別に読めるようにする。

## 4. 実装計画

### 4.1 SceneSystem が提供する共通契約

**入口の選択。** `SceneDirector` が既存の `ISceneController` と並べて任意の `ISceneOperations` を実装する。既存 interface への必須追加は実装者を一斉に変える。別の facade が既存 API の外で名前から復元しても先発の対象を特定できない。Director 自身が両方の入口を同じ処理へ渡せば既存の呼び手、コンストラクタ、SceneEvent、SceneState を維持できる。追跡が必要な箇所だけ新能力を型で要求する。ここでいう「組」は Director が一つの Scene 個体とそのロード状態を保持する `ScenePair` を指す。

| SceneSystem の公開面 | 意味 |
| --- | --- |
| `ISceneOperations.BeginAdd(string identity, int priority = 100, TelemetryLevel telemetryLevel = TelemetryLevel.Summary)` | 表示なし、外部取消なしで発行し `SceneOperation` を返す。既存の全引数を複製しない。既存 API が先発ならその条件を継承する |
| `ISceneOperations.BeginUnload(string identity, LoadingDisplayType loadingDisplay = LoadingDisplayType.None, TelemetryLevel telemetryLevel = TelemetryLevel.Summary)` | 同じ操作型を返す。表示待ちより前に相手を選ぶ |
| `ISceneOperations.Closed` | Director ごとの読取専用 CancellationToken。発行時点から個体の有無にかかわらず閉鎖を観測できる。閉鎖後も取消済みとして読める |
| `SceneOperation` | public readonly struct。コンストラクタと読取口は `string Identity`、`UniTask Request`、`UniTask<ISceneLifetime?> Target`。Identity は再利用可能な要求名。Request は従来の成否・例外・取消、Target は個体参照または未成立の null。各要求分を一度ずつ消費する。Target は例外・取消も含め遅くとも Request 完了時に正常に読める。どちらも Ended を待たない |

`SceneSystem.ISceneLifetime` は同じ参照が同じ個体を表す。公開するのは多重・事後待機できる `UniTask<SceneLifetimeEnd> Ended`。終了理由は `Removed / CancelCleanedUp / DirectorClosed`。実装の `SceneLifetime` は internal sealed。外部 backend も自身の読取専用の参照を供給できる。永続 ID、参照カウント、所有権や解放権を渡さない。`DirectorClosed` は追跡打切りであり資源解放でも正常な切替許可でもない。

Streaming の `ITrackedSceneStreamingBackend : ISceneStreamingBackend` は `BeginAdd(cellId, priority)`、`BeginRemove(cellId)` から上記の操作をそのまま返し、Closed も転送する。`SceneDirectorStreamingBackend` は既存と同じ priority・Verbose・表示なしを設定する。独自の操作型や寿命表を持たない。既存 backend の interface と既存呼び出しは維持する。Game 内のコンストラクタは新能力を要求し、既存の具象型の配線は変えない。

### 4.2 Director が確定する時点

1. 既存の `AddScene / UnloadScene` と追跡付きの入口は同じ本体を通す。`_inFlightAddScenes` の先発に従来の完了源と一度だけ決まる対象を持たせ、後発はその両方を共有する。合流時の priority 無視、例外の観測と Joined の記録順は維持する。
2. 既存 IsActive への早期復帰ではその組、旧個体の unload / cancel 通過待ちでは未確定。対象自身の `LoadSceneBase` に要求を明示的に渡し、既存なら選択時、新規なら `_currentScenes.Add` 直後、ユーザーコードやイベントの前に組を記録する。PreLoad 合流では先発の選んだ組を共有する。先行する祖先や他の子を対象にしない。要求が例外や取消で終わっても、選択済みの対象を保持する。内部の記録と外部への通知は分け、要求を返す段階で Target を確定する。未成立なら null。同期 throw は発行前だけとする。
3. Unload は最初の照合で対象を固定する。対象なし、既に撤去中、保留済み、`LoadCts.Cancel` の同期再入も含む。Show 成功後に現在の組と比較する。同じ組の撤去が進行中なら従来どおり合流し、同じ組が現役ならその組だけを撤去する。別要求で既に消えたら撤去は不要。B や B の先発には触れず、旧要求は A を対象として Hide を一度終えて正常復帰する。既存の Show / Hide の失敗は成功扱いにしない。Show 自体が失敗したら Hide は呼ばない。
4. 通常撤去と取消後の掃除は、当該組とその保留を辞書から外し、通知前にその組の終了理由を固定する。既存イベント送出の finally で Ended の待ち手に一度だけ知らせる。イベント例外を隠さず、除去前の失敗を終端にしない。子孫の 3 フェーズも列挙時の組を保持し、各再開点で照合する。

**Add が起動した遷移計画**　`CreateTransitionPlan` の呼び出し前後で元の組を照合する。次の Scene がある計画では、`ExecuteTransitionPlan` から `SwitchSceneCore` に元の組を渡す。Show 復帰時、履歴を積む前にその組が消失・交代していれば、稼働中の Director は Hide を一度行い、履歴・後発個体・遷移先を変えずに計画を終了する。元の Add は正常復帰し、対象は元の組のまま。撤去のみの計画でも同じ組を照合する。解体時は §4.3 に従い、履歴への書込と後続ロードを止める。距離対象への遷移を拒否する R-3 と通常の SwitchScene / GoBack の契約は維持する。

**同名への再入**　A の終了通知の中で B の Add と Remove が両方走り得る。このとき旧 A のスタックはまだ戻っていない。

- 同じ Add に合流できるのは、先発がまだ同じ親の下で対象を選んでいないか、選んだ組が現在も同じで撤去・取消が始まっていない場合。保留登録だけでは個体を交代しない。撤去開始後の別 Add は旧組の通過を待ち、さらに後発の Add は新しい先発に合流する。
- `PreUnloading` 通知と ViewOut は実状態の遷移より先に来る（`Unloading.cs:247–254`）。Add の合流・IsActive 早期復帰・通過待ちは全て、次の所有記録と `IsUnloadStarted / IsLoadCanceled` を見る。未進行のまま所有が解けたら、同じ組が辞書に残っていても再評価する。
- Add、PreLoad、UnityLoad、Unload の合流は各先発の対象と照合し、finally は辞書の値が自分の先発の時だけ外す。すでに合流した待ち手には元の完了源を渡し続ける。Unload の Joined 判定も同じ比較を使う。異なる個体の合流を切る以外に既存の合流を変えない。
- 作成した組を登録時からローカルに保持する。保留の消費と解除、CTS の切離し、遷移計画、取消と失敗の回収でも、await 後に現在の組と照合する。`RecoverFailedLoadAsync` は当初の組を受け取り、別個体のロードを待ったり後から同名で捕捉し直したりしない。古い finally が新しい保留を消す経路を閉じる。中央に完了履歴を増やさない。

**誰が撤去を進めるか**　実状態だけでは、通知から戻るまでの二重開始を防げない。撤去開始の記録に、対象の組・先発を識別する参照・その組の合流用完了源を持たせる。既存の `_inFlightUnloads` と別々に先発を選ばない。

1. 直接の撤去は表示からの復帰と照合後、子孫を列挙する前に自身 P を取得する。列挙中に現役の子 C を選んだ時点で、再帰・再入可能な処理・通知・ViewOut より先に P の先発が C も取得する。実行順は従来どおり葉からの 3 相。別の先発が取得済みの枝を重ねて処理せず、その先発と終了観測に任せる。ロード中の回収予約（§4.4）は実撤去の所有とは区別する。
2. 通知や ViewOut 中の C への後発 Unload は同じ組の完了源に合流し、C の処理を始めない。通知内では発行だけ行い、合流をその場で待たない。C の実撤去が完了したら C の結果を一度返し、P 自身の後続フックを待たせない。実状態が既に撤去中の入口は従来の AlreadyUnloading、保留中は AlreadyDeferred、状態遷移前の合流は Joined。分類を排他の根拠にしない。
3. 列挙も例外処理の内側に置く。失敗時は同じ相で開始済みの処理がすべて決着するまで所有を手放さず（既存の `AwaitAllSettled` を利用）、失敗を観測して元例外を伝える。未進行の P と子孫は組と先発の両方が一致した記録だけを外し、未決の合流者を失敗で起こす。通過待ちの Add は再判定する。別の先発・交代後の組・回収予約を一括解除しない。実状態が進んだ組は状態を巻き戻さず失敗回収に従い、完了済みの子の結果は変えない。失敗だけで Ended を発行しない。

### 4.3 Director を閉じる時

Target を早く知らせるだけでは未選択の要求に届かない。個体を選ぶ前から利用できる Closed を採用する。Director の解体、Game の枝の終了、呼び手の待機取消を区別する。

1. Release の最初に一度だけ閉鎖状態を確定し、辞書を空にする前に Closed を通知する。同期継続からの新規要求も含め、以後の Add / Unload は `ObjectDisposedException` で拒否する。通常 API は失敗タスク、追跡付きは失敗した Request と null の Target を返す。解体中は新規のユーザー処理を呼ばない。Closed の購読者が投げても他の購読者に通知し、例外を Director 内で記録・隔離して解体を完了する。通知例外で Dispose 後の `AbstractApplicationInitializer.cs:1160–1175` の資源解放を飛ばさない。閉鎖の判定は再入可能な通知より先に固定し、再度の Dispose は何もしない。
2. 入口、旧個体待ちを抜けた直後、表示・I/O・子やフック待ちからの再開、Factory 呼び出しの前後と登録直前に閉鎖を検査する。祖先ロード、再帰、回収も同じ扱い。通知から同期で戻った時も同じ検査をする。`SceneBase` 内でフックを待ってから状態を進める 2 箇所（278、313 行）にも内部で渡した読取専用の閉鎖トークンで検査を置く。`ISceneQuery` への依存を維持し、`SceneDirector` へのキャストや具象型の参照を追加しない。閉鎖後は新たな状態遷移・登録・再検索による書込・次のロードを行わない。開始済みの利用者コードの内部まで停止させる保証はない。作成中で未登録のインスタンスは復帰側が一度 Dispose。登録済みは Release が破棄して台帳を空にし、未終了の寿命だけ DirectorClosed で閉じる。実資源の解放は従来の ReleaseAll に残す。
3. 閉鎖で処理続行不能になった要求と合流者には、有限の待ちを抜け次第、`ObjectDisposedException` を伝える。対象未選択なら null、選択済みなら元の参照と終了理由を保持する。先に確定した通常の終了や元例外は上書きしない。旧個体の通過待ちは Closed でも抜ける。各先発は成功・例外のいずれでも待ちを解き、finally で自分の記録だけを外す。Release から処理の復帰を待たない。物理 I/O の強制中断や、決して戻らない I/O の解決は保証しない。
4. Game は距離の発行開始前から Closed を監視する。枝の閉鎖失敗を保持し、親の要求自体も含め旧台帳・個体表・距離の待ちを中断し、次の Add の直前でも確認する。解体時の待機解除と内側の要求の観測は別に行い、元の UniTask は一度だけ最後まで観測する。待機だけの取消、Stop による取消と Director の閉鎖失敗を分ける。枝を手放す時に購読を解除し、要求ごとの購読は蓄積しない。

### 4.4 親が受理済みの子を見落とす場合

**到達条件**　通常の距離 Tick は同名の Add / Remove が進行中なら再 Add しない（`WorldStreamingController.cs:157–172`）。ただし一つの Add でも、`CreateSceneClass` 中に切替が同期で始まると、`_currentScenes.Add` より先に親が子を列挙する。登録後でも PreLoading 通知が実状態の None → PreLoading より先に届く（`Loading.cs:430–456`、`SceneBase.cs:274–278`）。`Unloading.cs:317–351` は未登録と None のどちらも拾わない。他の子の撤去を止めれば、列挙後も親は Stable で、漏れた子がロードを続け得る。実際の製品で切替がこの順で起きたという主張ではない。

**凍結前の経路確認（2026-12-13）**　base 7e674e6 に一時テストだけを置き、Unity 6000.6.9f1 の EditMode（`-WithGraphics`）で実 Director・距離 Tick・季節切替を通した。Scene の I/O はテスト用。非源流セルの OnCreated で一度だけ Summer を要求すると、子が未登録のまま列挙後の Spring_Lighting の実撤去に到達した。旧 driver は停止し、Tick の続きで無関係な例外は出ず、親を止めている間に子が Stable に到達した。兄弟のゲート解放後、親が辞書から消えても子は Stable、旧 Add は台帳上未完了、Summer 未生成、切替は Pending。子だけを明示撤去すると Summer の源流まで進んだ。初回は XML 1 件 Passed でもログの排他で runner が失敗。再実行は同じ順序で XML 1/1 Passed、step・runner とも exit 0、強制停止なし。AC9 の Factory 経路の成立を確認した。残る通知経路と修正後の合否は §5 で検証する。

- OnDemand 子の Add 受理時に、稼働中の直接の親がいればその組を記録する。親の撤去開始は §4.2 の記録を使う。旧個体の通過待ち後と祖先の再取得前、Factory の前後、登録直前に同一の親で撤去未開始であることを確認する。満たせないときは親を作り直さず、未登録分を破棄し、対象なし・要求取消で終える。閉鎖済みなら §4.3 を優先する。親が初めから存在しない通常 Add の祖先自動ロードは維持する。
- 登録済みで None の組を親が見た時は、その組に撤去を予約し、通常の保留消費と同じ出口で回収する。PreLoad 中にも **Cancel より先に親の回収予約を組に残す**。PreLoaded 通知の段階で Cancel しても、フックが既に戻り、以後取消を検査しない経路がある（`Loading.cs:220–248,457–459`）。取消が効けばその掃除で予約を消費し、効かなければ Stable 到達時に保留と合わせて一度だけ撤去する。Stable 後のフック例外では、親が回収を予約した組だけを回収し、元例外を伝える。親の回収予定がない個体は従来どおり残る。これらの分岐で親と子の Stable 順を変えない。

### 4.5 Game が決める切替順

1. 季節の枝を作るたびに `DistanceSceneOperations` を作り、`IssuedStreamingBackend` を置き換える。距離の Add / Remove は両方ともここだけに通す。`BindIncompleteForIdentity`、`RememberAddOp` と SceneTerminalTracker に距離分の履歴を積まない。源流の初回 Add を距離 Remove で外す場合、既存通知で源流分、新しい対象で距離分が閉じる。`IsLoaded` は従来の Stable 再照合を委譲する。
2. 発行前に処理中の数を増やす。内側の Request を一度 await し、成功・例外・取消のどの場合も finally で Target を取得する。参照単位で重複を除き、終了済みならその理由を読み、生存中なら集合に加えてから処理中の数を戻す。発行前の同期 throw でも数を戻して再送出する。距離政策には元の結果を返す。ここでいう要求の終了は内側の Request を観測し対象の引継ぎを終えた時点。外側の呼び手の継続や次の Tick は待たない。
3. 生存する個体ごとに一つの待ちで Ended を観測し、その参照だけを除く。重複 Remove や同期再入でも一時的な空を公開しない。終了待ちの開始と finally で実際の待ち数も数える。DirectorClosed は事後観測でも §4.3 と同じ失敗として保持する。
4. `RequestSeasonAsync` の入口は Director の Closed → セッション停止 → 旧枝の終了処理中か → 通常の同名判定の順。Closed は `ObjectDisposedException`、停止は `InvalidOperationException` の失敗タスク。稼働中の active 同名・処理中の同名の no-op と別要求の排他を維持する。ただし終了処理中は旧 active の一致で成功させない。実行中の切替があればその排他に従い、待機取消で切替が抜けた後は、旧季節への再要求でも残件を再び待ち、新たに作り直す。
5. 切替開始時に旧枝を終了処理中として保持し、ドライバを止めて距離発行を閉じる。親 Unload を先に発行する。既存の発行済み操作と観測個体に加え、距離分の要求と対象が空になるまで待ってから旧枝を手放す。待機は呼び手とセッションの停止にも連動させる。Stop / Dispose は同期で発行を止め、既存の回収を妨げず、残件を完了に偽装しない。停止済みの距離 backend への新規 Add は内側に渡さず、`InvalidOperationException`（Director も閉鎖済みなら `ObjectDisposedException`）の失敗した UniTask を返す。Tick の同期スタックへ throw しない。
6. 既存の単体テスト用 backend は新契約を満たすテスト用の供給元で包む。実個体と終端の対応は実 backend の統合テストで確認する。テスト専用の公開 constructor や本番用の分岐は作らない。

### 4.6 変更順と制約

- B は失敗順序の fixture → 個体の終了と要求の対応 → backend → 距離の待ち → 統合と反復の順。変更前の再現は現行 API だけで構成した切替テストを先に置き、有限のフレーム上限と未完了の観測で反例を示す。A の部分実験で代用しない。
- Game → Framework の一方向。asmdef、InternalsVisibleTo、アセット、配線の新規依存、既存 14 状態と遷移所有者 SceneLifecycleManager を変えない。NecessaryAlways は親が子を待ち、距離セルは親 Stable 後の明示 Add。LoadType 共通の親先行待ちは作らない。Asset は IAssetManagement と既存所有者で管理。Editor 依存、record、Task.Delay、Thread.Sleep を入れない。Unity 側の編集・新規 C# は先頭に `#nullable enable`、Unity オブジェクトは `== null`。公開ログは ILogger<T>。path 予算を守る。
- 予定外の公開面・寿命・依存・失敗契約が必要なら A を新 revision で再開。既知の別経路の修正を混ぜない。#281 の constructor 計画と、#239 で追加された距離政策の検証は着手前に差分を再照合する。
- 分割の判断。個体との対応を確定する側とその待ち手を別々に出しても逆順の問題は閉じないため、一つの縦断スライスとする。別の発行元の移行と遷移全体は §1 へ分ける。Game で await 前に一度だけ Query する案は、旧個体の撤去待ちと生成前の合流で対象を確定できず、単純な null 完了は生存中の見落としを隠すので採らない。

## 5. テストとレビュー計画

Windows、Unity 6000.6.9f1、Editor を閉じた専用 checkout で `pwsh tools/run-tests.ps1 -WithGraphics -Filter '<対象>'`。実行前にプロジェクト・版・path 予算・既存 Editor を確認し、Harness README の停止規則を読む。発見用の起点は `OneStarMaker.Tests.SceneSystem;OneStarMaker.Tests.Streaming`。B はこの T1 と変更型の既存の参照テストだけ、全回帰なし。変更前の反例は次表の `DistanceSeasonIntegrationTests.DeferredRemove_SwitchesWithoutReentry` を単独指定し、終了したセルと先へ進めない切替を記録する。コンパイル失敗や停止だけを再現としない。

### 判定 C で必須のテスト

下表で F は `OneStarMaker.Tests.SceneSystem.`、G は `OneStarMaker.Tests.Streaming.`。完全名は接頭辞、クラス名、ドット、メソッド名の連結。新規は非パラメーター化。GO 候補の限定 filter は下の全クラスの完全名を重複なくセミコロンで連結する。

| 条件 | テスト（最初の 26 件は新規） |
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
| AC6 | F `SceneOperationBoundaryTests.OnDemandChild_JoinsEndsAndReenters` |
| AC7 | F `SceneOperationBoundaryTests.DisposeDuringOldUnload_DoesNotCreateSuccessor` |
| AC7 | G `DistanceBranchClosureTests.DisposeBeforeRequestReturns_FailsSwitch` |
| AC8 | F `SceneOperationBoundaryTests.DisplayWait_DoesNotUnloadReplacement` |
| AC9 | G `DistanceBranchClosureTests.CloseDuringFactory_RejectsLateRegistration` |
| AC9 | G `DistanceBranchClosureTests.CloseDuringPreLoadingEvent_ReclaimsOnlySelectedChild` |
| AC7 | F `SceneOperationBoundaryTests.DisposeDuringHooks_BlocksFurtherTransitions` |
| AC8 | F `SceneDirectorTransitionTests.PlanDisplayWait_DoesNotSwitchReplacement` |
| AC9 | G `DistanceBranchClosureTests.CloseAtPreLoaded_ReclaimsDespiteIgnoredCancel` |
| AC2・9 | F `SceneOperationTests.ParentOwnsChild_DuplicateUnloadJoins` |
| AC2・9 | F `SceneOperationTests.FailedParent_ReleasesOnlyUnstartedClaims` |
| AC3 | G `DistanceSceneOperationsTests.FaultedRequest_StillTracksLiveTarget` |
| AC5 | G `DistanceSeasonIntegrationTests.OriginReturnsAsDistanceCell_WaitsForSecondLifetime` |
| AC7 | G `DistanceBranchClosureTests.Closed_RejectsSameSeasonBeforeNoOp` |
| AC2・3 | F `SceneDirectorConcurrentAddSceneTests.Concurrent_AddSameCellTwice_SecondAwaiterCompletesOnlyAfterStable`、F `SceneDirectorTelemetryTests.DeferredUnloadAndRepeat_AreSeparateRequests` |
| AC3 | F `SceneDirectorCancellationTests.UnloadScene_DuringPreLoadWindow_CancelsViaLoadCts`、F `SceneDirectorFailedLoadCleanupTests.AddScene_StabledException_KeepsStableScene_WithoutPending` |
| AC4 | G `StreamingIntegrationTests.Backend_RequestAdd_PropagatesPriorityAndVerboseTelemetry`、G `StreamingIntegrationTests.PendingUnload_CellStabilizes_ThenAutoUnloads`、G `SessionSeasonControllerTests.SeasonSwitch_WithEnvironmentCompanionAndDistanceRemove_CompletesBoundOps`、G `SessionSeasonControllerTests.DelayedLightingTerminal_BlocksSameSeasonReentryUntilObservedInstanceEnds` |
| AC8 | F `SceneDirectorTransitionTests.ExecuteTransitionPlan_StreamByDistanceCandidate_UsesCommonGuard`、F `SceneDirectorTransitionTests.SwitchScene_ReplacesScene_AndRecordsHistory`、F `SceneDirectorTransitionTests.GoBack_RestoresPreviousScene_AndConsumesHistory` |
| AC8 | F `SceneDirectorTelemetryTests.UnloadDisplayFailures_RecordFailed`、F `SceneDirectorTelemetryTests.ParentUnloadWhileChildUnloads_RecordsJoined`、F `SceneDirectorTelemetryTests.RepeatDuringUnload_RecordsAlreadyUnloading` |

- 実 Director は既存 `SceneDirectorTestBase` と `TestableSceneDirector`。本番の辞書・状態遷移・合流・通知を通し、Unity Scene の I/O は差し替える。`SceneLoadGates`、PreLoadAction、StabledAction と UnitySceneUnloadAction で前後を固定する。生成前の失敗は未登録名、対象なし Remove は同じ名前で別に試す。Closed は生存中の個体を持つ Director を Dispose して確認。合流・既存・撤去中は参照同一性と終了の回数を assert する。
- Game 側も同じ基底と既存の friend assembly で合成する。`SessionSeasonControllerTests` の木に Spring の非源流 Cell を 1 個追加。源流との中心距離を 250、体積は非ゼロ。両方の中心から 550 超の遠点を置く。`SceneDirectorTerminalEvents`、実 backend、実 controller、focus を null に保つ既存 driver factory を使う。初期 WorldReady 後、driver の Controller.Tick を直接進める。非源流セルだけのロードを止め、Loading を確認して遠点へ移し、保留・通知・要求復帰を記録。切替は `RequestSeasonAsync("Summer", 0, 4, ct)`。AC4 は遠点を経ず親を外す。新旧の Factory 生成、辞書、対象参照、終了理由、要求の結果と残数を照合する。待ちにはシグナルと失敗用の有限上限を使い、finally でゲート解放・待機取消・後片付けを行う。
- AC1 は源流の既存台帳も閉じることを確認。追跡付き経路も既存テストと同じ `LastLoadPriorities` と Verbose 受信で照合する。AC2 は通常 API 先発・追跡付き先発の両方を使う。`Reentry_DoesNotAdoptOldTarget` では PreUnloading 通知中に Add を発行し、その場では待たず、旧対象の終了後に別の参照を得ることを確認する。旧 A の Ended から同期で同名 B を Add し、直ちに Remove して B の実撤去を確認する。さらに旧 A の保留消費・取消・失敗回収時は事前に購読した Removed / CancelCleanedUp から再入し、B を Loading に止めて Remove し、A 復帰後も B の保留が残り、解放後に B が消えることを確認する。
- AC2・9 は P の通常の OnDemand 子 C の PreUnloading 通知で一度だけ C に Unload を発行する。コールバックを抜けてから C の PreUnLoadAction を止め、後発が未完了であることを確かめる。解放後に親と後発が正常終了し、C の通知・フック・実撤去・Removed・Ended が各 1 回であることを数える。既存の `ParentUnloadWhileChildUnloads_RecordsJoined` は親を二度呼ぶため、この対照を代替しない。
- 失敗側は P の子を C、X、D の順に置く。先に X を別の先発で UnitySceneUnloadAction に止め、D は PreLoadAction に渡ったトークンの Cancel コールバックで例外を投げるようにして待たせる。P が C を取得し、D を取り消す同期コールバックから C への合流 Unload とルート P への通過待ち Add を発行し、その場で待たずに例外を投げる。列挙失敗と合流者への伝搬、P・C の未進行と所有解除、P の Add が元の組を再評価して完了、C を改めて撤去できることを確認。X は自分の解放まで所有を保持し、二重実行なし。D の取消と後始末も別に観測する。
- `FailedParent_ReleasesOnlyUnstartedClaims` の別の木では同じ相の兄弟の一方を PreUnLoadAction で失敗させ、もう一方を同じフックで止める。失敗の発生と兄弟のフック到達を確認してから、親の要求が Pending で、兄弟の所有も残ることを確認。解放して初めて親が元例外を返す。列挙中の失敗と別の場面として記録する。
- AC3 は PreLoad 中の距離 Remove による取消（Add 正常復帰）と、外部トークンで取り消した先発への合流（OperationCanceledException）を区別する。AC4 は親終了・距離子未終了で Summer への待ちを取り消し、Spring 再要求が子の終了を待ち新しい Spring を生成するところまで見る。Stop と Dispose の直後は新規距離 Add の呼出しが同期で投げず、返ったタスクが §4.5 の例外で終了して内側の発行回数が増えないことを確認する。単体では旧要求の結果と対象終了を独立に解放し、旧結果が新個体の残数を変えないこと、解体が要求復帰の前後どちらでも枝に失敗が残ることを確認する。`DirectorClosed_FailsCurrentAndLaterWaiters` では controller にテスト用 backend を渡し、旧台帳が待機中でも解体を観測した場合は切替失敗を確認する。
- AC3 の Game 単体では生存中の Target を渡し Request だけを例外で閉じる。元例外が距離側に届き、Stop 後に要求 0・対象 1・終了待ち 1 のまま枝が待つこと、Ended を渡すと残件 0 で進むことを確認する。
- AC5 は源流を原点とした XZ 平面で、対象と近点を X = +250、遠点を X = −350 とし、Z は共通。源流まで 350、対象まで 600 なので源流を保持したまま対象だけを出し入れできる。実際の終了待ち数を集合の要素数と別に測る。GC の時刻やログの沈黙を成功条件にしない。
- AC5 の源流は Spring の距離候補を源流だけにする。初回の A を保持圏外への Tick で外し、Removed と距離 Remove の復帰、A の旧操作の完了と生存数 0 を確認。近点に戻し、距離 Add による B が A と別参照で Stable、旧台帳に未完了の源流 0、距離の対象と実待ちが各 1 であることを確認する。再び遠点で B の距離 Remove を発行し、実状態が撤去中になった B だけを UnitySceneUnloadAction に止めて Summer を要求する。親の撤去を先に完了させ、B の解放前は Summer 未発行、解放後は B の終了と Remove 復帰、旧枝の両台帳の残件 0、Summer の生成 1 回を確認する。
- AC6 は `SetupParentChild("Parent", "Detail", LoadType.OnDemand)` を使う。格子名・距離属性・Streaming の参照を使わず `ISceneOperations` だけで操作する。ロードを止めて後発を合流させ、BeginUnload、保留、解放の順で終端先行を確認し、同名で再入する。旧寿命の複数回の読出しと、新しい寿命が次の撤去まで未完了であることを確認する。
- AC7 の未選択側は `Parent → Detail` の子の実撤去を `UnitySceneUnloadAction` で保留。後続 Add と合流者が通過待ちに入ったら Dispose し、辞書が空になっても Factory 回数が増えないこと、ゲート解放後の対象・終了理由、要求例外、合流記録の残数を確認する。選択済み側は実 Game で非源流の距離 Add 一件を Loading に止め、距離 Remove を出さずに切替・親の撤去・Dispose の順に進める。Closed の観測と切替失敗が Add の復帰より早いこと、再要求も失敗することを確認する。双方で解体後の発行拒否と、解放後に全件が §4.3 の結果で片付くことを確認する。
- AC7 では別に `PreLoadAction` と `PreUnLoadAction` をそれぞれ止めて Dispose した後に解放する。PreLoading 通知内で同期的に Dispose する場合も試し、次のフック、状態遷移、辞書への書込がなく、要求も閉鎖例外で終わることを確認する。Closed の購読者の一つを意図的に失敗させ、例外の記録、他の購読者への通知、Dispose の正常復帰、直後の解放処理への到達を確認する。
- AC7 の入口は初回 Spring が稼働中、切替を一度も始めていない状態で同名要求の成功と生成回数不変を確認。Director だけを Dispose して同名再要求が `ObjectDisposedException` で失敗することを確認する。別の木で切替中の Closed 通知から同じ行き先を再要求しても失敗することを確認する。
- AC8 は `FakeLoadingDisplay.ShowGate` を使う。表示あり Unload を止め、表示なしの別要求で A を外し、同名 B を Stable にしてから Show を解放。元要求の結果、Show / Hide の回数、表示残りなし、B の参照・状態・撤去回数 0 を照合する。交代なしと組み合わせ両入口で試す。さらに自動遷移では最初の Planner だけが表示ありの計画を返すようにし、表示中に同名個体へ交代させる。遷移先未生成、履歴不変、表示終了、後発の生存と元要求の対象を確認する。別の木で Show 中に Dispose し、履歴と遷移先を作らないことも調べる。
- AC9 は距離 Tick で非源流セルを一つ発行し、`FakeSceneFactory.OnCreated` または当該子の最初の PreLoading 通知から切替を一度だけ開始する。その場で切替を await せず、他の子の UnitySceneUnloadAction を止めて親の列挙が先に終わる順を固定する。Factory と辞書登録の回数、親と子の個体、旧要求の結果、残数、次の季節の発行順を対照する。通知側は正常復帰と StabledAction 例外を別の木で試す。さらに実状態が PreLoaded の通知内から切り替え、取消の要求だけでは子が止まらないことを対照にし、対象終了・実撤去 1 回を確認する。

### 待ちと早すぎる成功を見分ける条件

試したい阻害要因が一つだけ残ったことを、次表の到達点で正に確認する。到達時と、その後に Update を **3 フレーム** 進めた各回（EditMode は `UniTask.Yield(PlayerLoopTiming.Update)` で最初の Update にそろえ、その次から 3 回）に、状態・回数・参照を併せて assert する。切替なら Pending と次の Add 発行 0 を対で見る。発行を数える箇所は実 Director への転送直前、生成は Factory、終了は対象の通知で区別する。解放後の成功・失敗も観測し、1 回だけの条件は完了後さらに同じ 3 フレーム維持する。旧台帳の残件は未完了操作数と観測中の生存個体数。履歴を含む総数や新しい季節の件数と混ぜない。次の Add の直前にも旧枝の残件を記録する。

| 条件 | 到達点と見るもの |
| --- | --- |
| AC1 | 保留 Remove 正常復帰・Add だけ未復帰。単体では同じ対象の終了を Remove 経由で先に観測し、Stop 後に要求 1・対象 0 で待つ。実 Director では解放後に旧枝が空になり Summer が一度始まる |
| AC2・6 | A の終端と旧要求の復帰後、B が Stable で自身の撤去は未発行。B の Ended は未完了。競合では C のフック到達後に合流者、列挙失敗後は P・C の解放と X の所有、同じ相の失敗では兄弟の解放前に親の未決着を照合 |
| AC3・4 | 例外を返した要求は復帰済みで対象だけ生存。切替では親が Removed、旧台帳の未完了 0・生存 0、残るのは止めた距離子のみ。取消後は元の待機の取消を確認してから Spring を要求し、新規 Spring の発行も待つ |
| AC5 | 各往復で要求・終端の観測と Director の保持 0 を確認。再入後の Add 復帰と旧個体の終了後も新個体の待ち 1。源流では親 Removed、旧台帳の未完了 0・生存 0、B の距離 Remove と対象だけが残る |
| AC7 | Closed 通知済み、ゲート未解放のまま切替の失敗を確認。旧組待ちでは Dispose 復帰と辞書の消失後も追加生成 0。フック側は解放・要求決着後に遷移数が増えない |
| AC8 | 交代後の B が Stable、Show 解放・Hide 完了・元要求決着後に B の撤去 0。計画側は履歴増分 0、遷移先生成 0 |
| AC9 | 兄弟の撤去ゲート到達と対象子の未登録破棄または回収完了後、ゲートだけが親を止める。解放後は親 Removed・旧枝の残件 0・切替成功を確認し、次の発行・生成とも 1 回のまま |

各到達点と解放後の決着は、起動または解放から 120 フレームを失敗上限とする。超過時は場面・最後の通知・親子の状態・各要求と対象の残数・次の発行数を出す。時間切れだけで原因を断定しない。

- AC1 の変更前の Game 統合 fixture は B の T1 で確認し、成立しなければテスト配線と製品の失敗を区別し、必要な公開面が変わるなら A へ戻す。正式な判定は C が行う。独立した動作確認・手操作・目視・高コスト証拠・判定 C の照合 script はなし。既存 runner の step と XML を直接照合する。

### 誤った実装の patch と判定

判定 C が各 1 件を別々に製品へ入れ、名指しのメソッドを含むクラスを完全名で単独指定して表のメソッドが当該違反で失敗することを確認する。テスト改変、compile error、無関係な失敗や runner の停止は反証にならない。各場面に識別子を付け、到達点と下表の観測値を失敗出力に含める。指定した誤りが有効なのに名指しのテストが緑なら NO-GO。別の場面や別の assert で赤、期待値のない上限超過、前提不成立は **未判定**。patch の切り分けを直して再実行するか、新事実として判断する。

| patch | 条件と誤り | 名指しのメソッド（完全名は上表） | 期待する失敗の観測 |
| --- | --- | --- | --- |
| P1 | AC1　要求が戻る前に終了した対象を待ちの集合に残す | DeferredRemove_SwitchesWithoutReentry | 非源流セル 1 件だけに適用。親 Removed 後の上限で終了済み対象 1・要求 0、Summer 発行 0 |
| P1b | AC1　対象だけで閉じ、要求数を無視する | EndBeforeReturn_KeepsRequestPending | Stop 後、対象 0・要求 1 で待機が成功する |
| P2 | AC2　unload 通過待ちで旧個体を Add の対象とする | Reentry_DoesNotAdoptOldTarget | PreUnloading からの再 Add の Target が旧 A と同じ参照 |
| P2b | AC2　旧 A の取消後に同名 B の保留も外す | ReentrantRemoval_KeepsSuccessorPendingUnload | 取消掃除から再入した B の保留が A の復帰時に消え、解放後の実撤去 0 |
| P2c | AC2　親の取得した C を通知中の後発が再び処理する | ParentOwnsChild_DuplicateUnloadJoins | 同じ C の PreUnloading 通知が 2 回届く |
| P2d | AC2　列挙の失敗時に未進行の C の所有だけを残す | FailedParent_ReleasesOnlyUnstartedClaims | P の失敗後も X に加え C の所有記録が 1 件残る |
| P3 | AC3　Stable 後の例外で対象を null へ落とす | StabledFault_RetainsTargetUntilRemoval | 元例外を受け取っても Stable な対象が存在し、Target だけが null |
| P3b | AC3　距離側で例外時に Target を引き継がない | FaultedRequest_StillTracksLiveTarget | 要求の元例外を観測後、実際には生存中の対象の追跡数が 0 |
| P4 | AC4　旧枝の待ちから距離分を外す | ParentExit_WaitsForLoadingCell | 親 Removed・旧台帳の残件 0、距離子を止めている間に Summer の Add が 1 |
| P4b | AC4　待機取消後の旧季節を同名 no-op にする | CanceledSwitch_ReentryWaitsForOldBranch | 旧子の解放前に Spring 再要求が成功し、新規 Spring の発行 0 |
| P5 | AC5　同一個体への保留 Remove ごとに別の終了待ちを積む | RepeatedVisits_KeepOnlyLiveTargets | 同じ対象 1 のまま、保留 Remove の反復中に実待ちが 2 以上 |
| P5b | AC5　初回と同じ名前の距離 Add だけを追跡から外す | OriginReturnsAsDistanceCell_WaitsForSecondLifetime | A 終了後に別参照 B が Stable、Add 復帰済みなのに距離の対象数 0 |
| P6 | AC6　共通入口の後発だけが先発の対象を受け取らない | OnDemandChild_JoinsEndsAndReenters | 先発の Target が成立しているのに同時に発行した後発の Target が null |
| P7 | AC7　対象が渡るまで Game が Closed を監視しない | DisposeBeforeRequestReturns_FailsSwitch | Closed 通知済み、距離 Add だけ未復帰のまま上限で切替が Pending |
| P7b | AC7　旧個体の消滅後、閉鎖済みでも Factory まで進める | DisposeDuringOldUnload_DoesNotCreateSuccessor | 通過待ち中の Dispose 後に後続の Factory 呼び出しが 1 増える |
| P7c | AC7　PreLoad フックが解体後に戻っても PreLoaded へ進める | DisposeDuringHooks_BlocksFurtherTransitions | 閉鎖後に PreLoad ゲートを解放すると PreLoaded 遷移が 1 増える |
| P7d | AC7　閉鎖の検査より先に active 同名を成功させる | Closed_RejectsSameSeasonBeforeNoOp | 切替開始前に Director を Dispose した後の Spring 再要求が正常復帰 |
| P8 | AC8　Show 復帰後に旧 A を照合せず名前だけで B を撤去する | DisplayWait_DoesNotUnloadReplacement | 表示付きの共通入口で Show 解放後に B の実撤去が 1 |
| P8b | AC8　Add からの計画で Show 後に元の組を照合せず履歴を積む | PlanDisplayWait_DoesNotSwitchReplacement | 自動遷移の Show 解放後に旧個体の履歴が 1 増える |
| P9 | AC9　Factory 復帰から辞書登録まで親の終了を見落とす | CloseDuringFactory_RejectsLateRegistration | 兄弟のゲート到達後に、未登録だった旧親の子の辞書登録が 1 |
| P9b | AC9　列挙中に None の子を読み飛ばす | CloseDuringPreLoadingEvent_ReclaimsOnlySelectedChild | 正常ロード側で列挙後に子が Stable のまま上限、対象 1・実撤去 0 |
| P9c | AC9　PreLoaded の子で親の回収予約を省いて Cancel だけ出す | CloseAtPreLoaded_ReclaimsDespiteIgnoredCancel | PreLoaded で取消要求済み、子が Stable のまま上限、対象 1・実撤去 0 |

- `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、`git diff --check`。発見 C と独立レビューが同じ実装 head を別々に読んだ後、別 session の判定 C が限定 run と patch の run を取る。通常 run は今回の step 成功・exitCode 0、XML の上表全件 Passed、欠落・失敗・Inconclusive なしを確認。元の head とコマンド、XML、ログ、step、patch、終了の原記録を渡す。監査には所見を含めない。各段の取得案内は §0、同一 PC の Artifact Storage で固定・別 session が取得を確認する。
- 独立レビュー・証拠の監査は必須。実装・判定と別 session で所見を隔離する。証拠監査・外部実装レビューの扱いと突合を終えてから、検証側が最終 head で `pwsh tools/run-tests.ps1 -WithGraphics`（空 filter、Inconclusive 0）を 1 回。全回帰ゲートの適用除外なし。結果と証拠は判定 C から分ける。
- A0・A1・A3 は OpenAI Codex。独立レビュー・証拠の監査の実績は実施時に記録する。

### 5.1 A2 の独立レビューと A3 の採否

#### 外部計画レビューの反映

[revision 1（3565daf3）への指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/285#issuecomment-7662391433) を次のとおり採用した。初回の A2 と採否は [revision 1 の §5.1](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/3565daf387eb2464e368a27c4fbad98691dacd75/docs/handoff/SCENE_OPERATION_LIFETIME.md#L196-L206) に残す。

| 指摘 | revision 2 の判断と理由 |
| --- | --- |
| P1-1 共通化 | 採用。操作結果を Streaming に置くと他の OnDemand 子で同じ問題を解き直す。SceneSystem の任意の入口と共通の操作型を §4.1、距離に依存しない対照を AC6 に追加した |
| P1-2 閉鎖 | 採用。Target を読める時点を早めても未選択の要求は救えない。独立した閉鎖信号と再開時の検査を §4.3、選択前後の反証を AC7 に追加した |
| P2 表示中の交代 | 採用。通常 API でも旧要求が後発に作用し得る。元の組との再照合と表示の後始末を §4.2 と AC8 で確認する |
| 親の回収から漏れる子 | 採用。単一ドライバでも同期再入で列挙に間に合わない。受理済みの子を §4.4 と AC9 に含め、撤去開始後の新規受理の一般化は §1 の後続に残した |

#### 改訂版の独立レビュー

目的・利用者と公開面、閉鎖・回収の条件が変わったため 3 観点とも再実施した。OpenAI Codex の別セッションを使い、会話・他の所見は渡していない。同系列のため独立性制約あり。目的以外は §0 の base を clean な detached checkout で照合し、以下の固定入力を使用した。

| 観点と入力 SHA-256 | 指摘と採否 |
| --- | --- |
| 目的と利用者の原文のみ `B7EB1E5B0681B807FDB7FE04BF40F50FDE6FC6A415889ED7012A600E048B06BE` | 採用。要求と対象なしの区別、終了後の観測、旧要求の不干渉、関係する全対象の待機を確認する。利用者の世代管理・事前購読・履歴掃除は不要。以前の要求が別個体に振り替わらないことは保証し、個体を指定する別の撤去 API は今回必要ない |
| 代替構成。A0 のみ `20485E257CC711B55B6DEE98EF9FCD870A154234EAACE189222B75ADC06C667E` | 先発と個体の分離、通知前の終了事実の固定、親の列挙前の閉鎖と登録直前の照合を採用。Game から要求ごとに個別の失効を指示する仕組みは設けない。Director が親の組と撤去開始を直接知るため |
| アーキテクチャ。A1 `7262C2F159B7D93DCBE2B8E7695DC34AADE56A408F67504C6A10E5D9FFBDDBEB` | 5 件とも採用。フック復帰と閉鎖通知例外は §4.3・AC7、PreLoaded で取消が効かない場合は §4.4・AC9、Add 由来の遷移は §4.2・AC8、PreUnloading 通知内の再入は §4.2・AC2 に反映した |

独立レビュー後の修正はこの 5 経路と既存条件の具体化であり、目的・利用者、公開する能力、責務の分担を維持する。追加の A2 は不要と判断した。技術判断の保留はない。ここまでが revision 2 公開時の判断。

### 5.2 revision 2 への外部計画レビューと採否

対象は `4b415843`。[撤去の所有と閉鎖のレビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/285#issuecomment-7666130042) と [判定 C の検出力のレビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/285#issuecomment-7666339747) を revision 3 に反映した。

| 指摘 | 採否と理由 |
| --- | --- |
| 設計 P1 | 採用。通知時の実状態では子が未進行のため、親も子も取得単位を組にそろえ、合流・失敗時の解除を §4.2 に定めた。AC2・9 で通知内の再入、列挙失敗と別の所有者を分けて検証する |
| 設計 P2 | 採用。切替前にも解体は起こる。§4.3・4.5 で具象依存を増やさず、同名判定より前に閉鎖を確認する。切替前と切替中の両方を AC7 に追加した |
| 検証 P1-1 | 採用。ほかの処理が止まっているだけでも Pending になる。§5 で到達点、連続 3 フレームの対照、解放後の観測を固定した |
| 検証 P1-2 | 採用。要求だけ残る時、待機を取り消した後、失敗した要求の対象が残る時の早期成功を P1b・P4b・P3b で検出する |
| 検証 P1-3 | 統合テストと反証を採用。例示の A の Remove だけを除外する patch は、Remove 復帰時に既に A が終了し差が出ない場合がある。P5b では距離で戻った B の追跡を落とし、生存中の残数で検出する |
| 検証 P2-1 | 採用。§5 の各 patch に場面と期待する失敗を固定し、別の失敗は未判定とした |
| 検証 P2-2 | 採用。§4.4 の基準版で Factory 経路を再現した。製品の変更、B の反例、修正後の判定には数えない |
| 検証 P3 | 採用。AC5 で Director 側の操作と所有の残数も測る。§4.5 と AC4 で Tick 中の発行拒否の形を定めた |

目的・利用者の原文、公開面、SceneSystem と Game の責務分担は同じ。目的と代替構成の A2 は §5.1 の結果を維持する。先発の取得と解放は既存経路の合流に影響するため、アーキテクチャの観点を再確認した。OpenAI Codex の別セッション（同系列のため独立性制約あり）が clean な base と固定案（SHA-256 `875D68600C7D54862337596998D2ABC7F8069B2FFD217393BAD1CEB2BBD16779`）を照合した。凍結を阻む指摘はなし。同じ相の兄弟が失敗したときの早期解除リスクは採用し、既存の `AwaitAllSettled` と AC2 の失敗対照に反映した。既定の「開始済みの処理がすべて決着するまで所有を手放さない」の検証を具体化したため追加の A2 は不要。保留なし。

## 6. Phase B 実装結果

実装 head は §0 の欄（implementation head commit）を正とする。base からの差分は製品 16 file（新規 5）と test 8 file（新規 5）、それぞれの新規 .meta。動作確認の単独の対象はなし。

### 変更前の反例

§4.6 のとおり、製品を変える前に現行 API だけで `DistanceSeasonIntegrationTests.DeferredRemove_SwitchesWithoutReentry` を置き、base と同じ製品で単独に流した（test だけの commit `ea91fac5`）。保留 Remove の正常復帰と Add の未復帰、Removed が Add の復帰に先行する到達点までは通り、切替が 120 フレームの上限で Pending のまま失敗した。セルは辞書から消え、旧台帳に未完了が残り、Summer の生成は 0。runner は自然終了（step failed・exit 1、XML 1 件 Failed、強制停止なし）。直前の 1 回は test の compile error で不成立で、反例に数えない。

### 実装の要約

| 責務 | 変更 |
| --- | --- |
| 個体の寿命 | `SceneLifetime`（internal）と公開の `ISceneLifetime`・`SceneLifetimeEnd`。組（ScenePair）ごとに 1 つ作り、辞書から外す時に理由を通知の前に固定し、通知の finally で一度だけ知らせる。解体では未終了の分だけ DirectorClosed |
| 共通の入口 | `ISceneOperations`（BeginAdd / BeginUnload / Closed）と `SceneOperation`。SceneDirector が実装し、通常 API と同じ本体（`AddSceneRequest` / `UnloadSceneRequest`）を通す |
| 対象の確定と合流 | Add の先発（AddFlight）が作用した組を一度だけ記録し、後発と共有する。選んだ組が撤去・取消へ進んだ後は合流させず新しい先発にする。PreLoad・Unity ロードの合流も作業中の個体と照合する。Unload は最初の照合で組を固定し、表示から戻った時に同じ組だけを撤去する |
| 撤去の所有 | `UnloadClaim`。先発は自分の組と、列挙で選んだ現役の子孫を通知より前に取る。別の先発の枝は重ねない。後発はその組の完了源に合流し、組を外した時に返る。失敗時は相の処理を全部決着させてから、自分の取った記録だけを外して合流者を失敗で起こす |
| 保留と回収予約 | 保留を名前の集合から組の印（PendingUnload）へ移した。親の列挙はロード中（登録直後の None を含む）の子に回収を予約してから取り消し、取消が効かなくても Stable で一度だけ撤去する。Stable 後のフック例外では予約した組だけを回収する |
| 閉鎖 | Release の最初に一度だけ閉鎖を固定し、辞書を空にする前に Closed を知らせる。購読者の例外は記録して隔離する。入口・各再開点・Factory の前後・登録直前・状態遷移で閉鎖を検査し、SceneBase はフック復帰後の 2 箇所で受け取った閉鎖トークンを見る |
| 遷移計画 | Add 由来の計画に元の組を渡し、表示の間に消失・交代していれば履歴・遷移先を変えずに終える |
| Streaming | `ITrackedSceneStreamingBackend` を足し、`SceneDirectorStreamingBackend` が実装する。従来の RequestAdd / RequestRemove も同じ指定（priority・Verbose・表示なし）で同じ本体を通す |
| Game | `DistanceSceneOperations` を季節の枝ごとに作り、距離の Add / Remove を全部通す。要求の終わり（Request の観測と Target の引継ぎ）と個体の終わり（生存個体ごとに 1 つの Ended の待ち）を別に数え、閉鎖を発行前から監視する。`SessionSeasonController` は距離分の decorator を外してこれに置き換え、入口を閉鎖 → 停止 → 旧枝の終了処理中 → 同名判定の順にし、旧枝の待ちを呼び手・停止・閉鎖に連動させた |

### 計画との差と新しい事実の分類

- **B 適応:** `SceneDirectorDebugSnapshotTests` が独立の読み方として private の `_pendingUnloads` を reflection で読んでいた。保留を組の印へ移したので、管理集合（reflection）とテスト用 accessor `HasPendingUnload` で読むよう変えた。写しを通らない独立の読み方は保っている。責務マップに無い test file の変更で、公開面・寿命・依存は変えていない。
- **B 適応:** 旧枝の待ちのうち、親の Unload 要求そのものの待ちも閉鎖で抜ける（§4.3.4「親の要求自体も含め」）。`UnloadCapturedAsync` で Director の Unload を `AttachExternalCancellation(Closed)` で待つ。元の要求は内部で最後まで観測される。
- **B 適応:** 子孫の 3 相を `UniTask.WhenAll` から既存の `AwaitAllSettled` へ替えた（§4.2「同じ相で開始済みの処理がすべて決着するまで所有を手放さず」）。一人の失敗は兄弟の決着の後に呼び手へ届く。
- **観測の口:** §3 が許す範囲で、`IssuedSceneOperationRegistry` に未完了数（名前を除く版を含む）と総数、`SceneTerminalTracker` に生存数と表の要素数、`SessionSeasonController` に `Tracker` と今の枝の `Distance` を読む internal の読取を足した。Director には `InFlightOperationCount`・`UnloadClaimCount`・`HasUnloadClaim`・`GetCurrentLifetime` を internal で足した。
- **行数:** `SceneDirector.Loading.cs`（+339/−129）、`Unloading.cs`（+275/−124）、`SceneDirector.cs`（+91/−10）は、名前での照合を組単位へ置き換えたため見込み（+95、+95、+30）を超えた。新しい公開面・寿命・依存は計画の範囲内。
- **test の fixture の事実:** 同じ取消トークンに `UniTask.Never(ct)` と自前のコールバックを並べると、後から登録した Never の側が先に走り、継続が自前の登録を外す。`FailedParent_ReleasesOnlyUnstartedClaims` は取消コールバックだけを登録し、PreLoad をゲートで止める形にした（製品の挙動ではない）。
- A 再開・スパイク・後続スライスに当たる事実はなし。

### 外部実装レビューへの対応

最初の実装 head `edb750c6` への外部実装レビューの P1 2 件と、`416c1f7e` への外部再レビューの P1 1 件を、凍結した §4.3・§4.4（AC7・AC9、§4.3-3）の実装漏れと分類し、A を再開せず B で直した（commit `a7026068` と `b815855f`）。その後の `af453570`（今の実装 head）は test の呼び名だけを変えた。発見 C はこの節と commit を照合する。

- **B 変更（P1-1、§4.3・AC7）:** 状態遷移は通知の前だけで閉鎖を見ていたため、通知の購読者が同期で Dispose すると、Loading の後の Unity ロード、Unloading の後の Unity アンロード、子の無い時の Initialize・ExecuteLoaded へ進んでいた。`TransitionSceneState` で通知の後にも閉鎖を確かめ、同期に戻るフック（`Initialize`、`ExecuteLoaded`）の後にも確かめるようにした。Stable の通知の後は Added の通知と Stable 後のフックへ進まない。
- **B 変更（P1-2、§4.4・AC9）:** 取消（OperationCanceledException）の経路では Stable の組を回収から外していたため、親の回収予約を持つ子が Stable 後のフックで取消を投げると撤去されなかった。取消の経路でも、作成した組のうち現役で親の回収予約を持つ Stable の組だけを撤去する。取消の分類（呼び手の取消か親の離脱なら再送出、それ以外の取消は正常復帰）は変えていない。
- **B 変更（再レビュー P1、§4.3-3）:** 撤去の各相と解放（`PhasePreUnload`・`PhaseUnityUnload`・`PhaseAfterUnloadAndDispose`・`DisposeUnloadedScene`）は組の照合を閉鎖の検査より先に行っていた。解体は辞書を空にするので、AfterUnload のフック待ちの間に解体されると「既に無い」と読んで早期に戻り、先発の要求が正常に戻っていた。await の後の再開点では閉鎖を先に確かめる照合（`IsCurrentOrThrowIfClosed`）に揃え、同じ並びだった取消の掃除（`CleanupCanceledScene` の入口と再開点）、失敗回収の再開（`ResumeUnloadFromCurrentState`・分類・回収の各ループ）、取消経路の掃除のループと正常復帰の前にも当てた。既に撤去を終えた組の結果（Removed）と、撤去中の組への合流の早期復帰（AlreadyUnloading）は変えていない。失敗回収の二次例外のうち、解体による中断（閉鎖の例外）は回収の失敗として記録しない（元の Add の例外は従来どおり呼び手へ届く）。
- **追加テスト（凍結した §5 の必須表の外）:** `SceneOperationBoundaryTests.DisposeFromStateEvents_StopsFurtherWork`（Loading・WaitLoadChildScene・Initializing・Stable・Unloading の通知からの解体で、Unity のロード・アンロード、Loaded・Stable 後のフック、Added、それ以降の遷移が起きず、要求は閉鎖の例外、選択済みの対象は DirectorClosed、作業中は 0）と、`DistanceBranchClosureTests.CloseAtPreLoaded_StabledCancel_ReclaimsChild`（AC9 の取消版。子は一度だけ撤去され、元の Add は正常に戻り、Summer の前の残りは 0、Summer は一度）。再レビュー分として `SceneOperationBoundaryTests.DisposeDuringAfterUnload_FailsLeader`（AfterUnload のフックに到達してから解体し、フックを解放する。先発の要求は閉鎖の例外、個体は DirectorClosed、Removed の通知なし、作業中と撤去の所有は 0）。判定 C の必須表は変えない。
- **test の呼び名（`af453570`）:** 追加テストの注記と表示名からレビュー固有の呼び名を外した（挙動の変更なし）。
- **追加テストの効き:** 製品の SceneSystem の 5 file だけを修正前（`edb750c6`）に戻し、テストは今の head のまま、追加テスト 3 件だけを `watch-unity-run.ps1 -WithGraphics` で流した。3 件とも修正に対応する assertion で Failed（Loading の通知からの解体の後の Unity ロード、AfterUnload 中の解体で先発が閉鎖の例外にならない、取消版 AC9 で子の撤去が 120 フレームで未到達）、compile error 0、自然終了。run の後に製品を head へ戻した（この run は証拠の補足で、T1 ではない）。呼び名の整理の後、テストを `fd85a1d5` にして同じ 3 件を同じ手順で流し直し、同じ assertion で 3 件とも Failed、compile error 0、自然終了だった。

### 発見 C の差し戻しへの対応

§7 の阻害の指摘 2 件を、test の側の欠陥として B 適応で直した（commit `db08ecbb`、今の実装 head。製品の code は変えていない。A は再開しない）。

- **C-1:** `EndBeforeReturn_KeepsRequestPending` の最初に再入なしの場面を置いた。Remove 経由で対象の終了を先に観測し、Add の要求は未復帰のまま `Stop` と `WaitDrainedAsync` を呼び、待ちが Pending・要求 1・対象 0 を保つことを保持で見る。要求が戻った後に空になる。再入の場面（旧要求の結果が新しい個体の残数を変えない）は別の追跡でそのまま続ける。
- **C-2:** `ParentOwnsChild_DuplicateUnloadJoins` の通知ハンドラは、発行済みの印を `BeginUnload` の前に立てる。フック到達の待ちを「1 回以上」にし、その直後の最初の assert を PreUnloading:C の通知の回数とフックの回数（各 1）にした。
- **確かめ方:** 今の head の test のまま、製品に一時的な patch を当てて名指しの test だけを `tools/Harness/watch-unity-run.ps1 -WithGraphics` で流し、run の後に patch を戻した（commit していない）。P1b は `DistanceSceneOperations.WaitDrainedAsync` の空の判定から未復帰の要求数を外し、最初の assert「solo request pending without targets: at arrival」で Failed。P2c は `SceneDirector.RemoveScene` の撤去の所有への合流を外して後発が C を再び処理するようにし、最初の assert「AC2: notification once at the hook」で Failed（runner は止まらず自然終了）。どちらも compile error 0、step failed・exit 1。

### 機械検査と T1

- `pwsh tools/contract-audit.ps1`: errors 0、warnings 0（実装 head と同じ内容の working tree）。`git diff --check`: 指摘なし。`pwsh tools/docs-audit.ps1`（この §6 を書いた後）: 検査 1・2 に違反なし、警告は別文書の既存 5 件。
- T1（発見 C の差し戻しの修正後）: 実装 head `db08ecbb` の clean な tree（別の専用 checkout）で、変えた 2 class `OneStarMaker.Tests.SceneSystem.SceneOperationTests;OneStarMaker.Tests.Streaming.DistanceSceneOperationsTests` だけを同じ見張り越しに 1 回流した。step `passed`・exitCode 0、XML 11 件（passed 11、failed 0、skipped 0、inconclusive 0）、compile error 0、強制停止なしの自然終了。
- T1（呼び名の整理後）: commit `fd85a1d5` の clean な tree（別の専用 checkout）で、変えた 2 class `OneStarMaker.Tests.SceneSystem.SceneOperationBoundaryTests;OneStarMaker.Tests.Streaming.DistanceBranchClosureTests` だけを同じ見張り越しに 1 回流した。step `passed`・exitCode 0、XML 12 件（passed 12、failed 0、skipped 0、inconclusive 0）、compile error 0、強制停止なしの自然終了。`fd85a1d5` は発見 C の記録 commit の上へ載せ直す前の同じ変更で、`af453570` と `unity/` の tree が同一（`git diff fd85a1d5 af453570 -- unity` が空）。
- T1（再レビュー P1 対応後）: 実装 head `b815855f` の clean な tree で、触った範囲の起点 filter `OneStarMaker.Tests.SceneSystem;OneStarMaker.Tests.Streaming` を同じ見張り越しに 1 回流した。step `passed`・exitCode 0、XML 444 件（passed 444、failed 0、skipped 0、inconclusive 0）、compile error 0、強制停止なしの自然終了。追加テスト 3 件はこの集合で Passed。
- T1（最初の P1 対応後）: 実装 head `a7026068` の clean な tree で、触った範囲の起点 filter `OneStarMaker.Tests.SceneSystem;OneStarMaker.Tests.Streaming` を `tools/Harness/watch-unity-run.ps1 -WithGraphics` 越しに 1 回流した。step `passed`・exitCode 0、XML 443 件（passed 443、failed 0、skipped 0、inconclusive 0）、compile error 0、強制停止なしの自然終了。その時点の追加テスト 2 件はこの集合で Passed。参照テストの class は（再レビュー分も）、変更が `SceneDirector` の内部だけで公開面を変えていないため、流し直していない。
- T1（最初の head）: 実装 head `edb750c6` の clean な tree で、起点 filter `OneStarMaker.Tests.SceneSystem;OneStarMaker.Tests.Streaming` と下記の参照テストの class を 1 つの filter にまとめ、`tools/Harness/watch-unity-run.ps1 -WithGraphics` 越しに 1 回流した。step `passed`・exitCode 0、XML 554 件（passed 554、failed 0、skipped 0、inconclusive 0）、compile error 0、強制停止なしの自然終了。§5 の判定必須テスト（新規 26 件・既存 14 件）は全てこの集合に入っている。
- 実装中の途中の run（head 固定前の working tree）は 4 回。最後の 2 回で起点 filter 441 件中 440 Passed（失敗は上記の fixture の事実の 1 件）と、修正後の 1 件＋参照テスト 114 件 Passed（XML 完成後に既知の終了 stall で見張りが止めた）。どちらも証拠には使わない。

参照テストは、変えた型（SceneDirector、SessionSeasonController、SceneDirectorStreamingBackend、IssuedSceneOperationRegistry、SceneTerminalTracker、InGameSessionScene）を参照する test file を `unity/Assets/OneStarMaker/Tests` と `unity/Assets/SampleGame/Tests` から検索し、起点の名前空間の外にあるクラスを足した（Bootstrap の FrameworkDebugCommandsTests・InvalidCompanionConfigStartupTests、InputManagerTests、Vfx の VfxSystemOwnerTests・VfxSystemSceneDirectorTests、UpdateSystemHostTests、GameSceneLoggingTests、Editor Build の BuildContentDirectoryIntegrationTests・EditorSnapshotCandidateIntegrationTests、HpGaugeVisibleFlowProbe、SampleGame の Vfx Play 5 クラス、FlyControllerTeleportTests）。

### 未実行

判定 C の限定 run と誤った実装の patch の run、全回帰ゲート、独立レビューと証拠の監査は担当外で未実行。Unity Editor を開いたコンパイル確認はしていないが、上の run の compile error は 0。

## 7. Phase C

### 発見 C（implementation head `b815855f`）

- 入力: 引き継ぐ commit `04e79889`（HEAD・PR 状態ブロックと一致し、implementation head からの差分は HANDOFF だけ）。Phase B result snapshot は取得案内から取得し、manifest の 24 file の hash と、収録した変更集合が base..head の差分と一致することを確かめた。担当は B と同じモデルの別 session（独立性制約あり、owner 受容）。
- 機械検査: `contract-audit` errors 0・warnings 0、`docs-audit` 検査 1・2 に違反なし（警告は別文書の既存 5 件）、`git diff --check` 指摘なし。Unity は走らせていない。B の T1（444 件）の XML で、§5 の判定必須 40 件が全部 Passed であることを照合した。
- 構造: 公開面（`ISceneOperations`・`SceneOperation`・`ISceneLifetime`・`SceneLifetimeEnd`・`ITrackedSceneStreamingBackend`）、置き場所と namespace、asmdef（変更なし）、Game → Framework の向き、`#nullable enable`、偽 null の判定、record・`Task.Delay` の不使用は §3・§4 と常時契約に合う。
- 結論: 現在の問いを阻害する指摘 2 件。どちらも test の側の欠陥で、B へ戻す（B と発見 C の 1 巡目）。

#### 阻害の指摘（B へ戻す）

| ID | 違反根拠 | 内容 |
| --- | --- | --- |
| C-1 | §5 の到達点の表 AC1（単体では Stop 後に要求 1・対象 0 で待つ）、patch P1b | `EndBeforeReturn_KeepsRequestPending` は、旧個体の終了の後に再入した新しい個体を追跡させてから `Stop` と `WaitDrainedAsync` を呼ぶ。待ちの間は対象が常に 1 残るので、要求の数を無視して対象だけで閉じる誤りでも 2 つの保持が成り立ち、新しい個体を終えると待ちが成功する。名指しの test が緑のままで、判定 C は P1b を検出できない。要求 1・対象 0 のまま待ちが Pending を保つ到達点を、再入した個体が数に入らない形で置く |
| C-2 | patch P2c（期待する失敗は同じ C の PreUnloading 通知が 2 回）、§5（runner の停止は反証にならない） | `ParentOwnsChild_DuplicateUnloadJoins` の通知ハンドラは `late == null` で 1 回だけ発行するが、`late` は `BeginUnload` が戻った後に代入される。後発が親の取った C を再び処理する誤りでは、後発が `BeginUnload` の中で同期に PreUnloading:C を送り直し（`RemoveUIView` の await より前で状態は Stable のまま）、ハンドラが再入して次の Unload を出し、これが際限なく続く。stack overflow で runner が止まり、未判定になる。発行済みの印を発行の前に立て、二重処理の観測（PreUnloading:C とフックの回数）が最初に失敗する assert に出るようにする |

#### 判定 C への読みの注意（阻害ではない）

- P7: Game は閉鎖を `DistanceSceneOperations` の購読と、`TearDownActiveBranchAsync` の待ちの linked token（と `UnloadCapturedAsync` の `AttachExternalCancellation`）の 2 系統で観測する。`DistanceSceneOperations` だけに誤りを入れると、もう一方が切替を閉鎖の例外で終わらせ、名指しの test は緑になる。言明「対象が渡るまで Game が Closed を監視しない」の patch は両方から閉鎖の観測を外す。
- P8: `DisplayWait_DoesNotUnloadReplacement` は通常 API の場面を先に流す。誤りを共通の本体（`UnloadSceneCore`）に入れると、最初の赤は「AC8 plain: B untouched」で、言明の場面（表示付きの共通入口）とも assert（実撤去の回数）とも違う。patch を追跡付きの経路に限るか、plain の赤を同じ誤りの観測と読むかを run の前に決める。
- P8b: assert は遷移先の生成、履歴の順。照合を丸ごと外すと遷移先の生成が先に赤になる。言明どおり履歴が 1 増える赤を取るなら、照合の前に履歴を積む形で入れる。
- P2d: 誤りは所有記録を残すだけにし、合流者は従来どおり失敗で起こす。合流者の完了まで残すと `CaptureAsync(cJoin)` がフレーム上限なしで待ち続ける。
- 上記と C-1・C-2 以外の言明（P1・P2・P2b・P3・P3b・P4・P4b・P5・P5b・P6・P7b・P7c・P7d・P9・P9b・P9c）は、限定 filter に入ること、誤りへの到達、期待する観測の assert を head の code で辿れた。

#### 後続スライスの入力

- `SceneDirector.Loading.cs` は 996 行（base 764）、`Unloading.cs` は 641 行（493）。理由は §6 にある。受理の判定（`CanJoinAdd`・`FindAdmittingParent`・`ThrowIfAdmittingParentLeft`・`IsAdmittingParentGone`）と撤去の所有の操作（`TakeClaim`・`DetachClaim`・`ReleaseClaims`）は Loading・Unloading にあり、Operations には保持型だけがある。凍結条件の違反ではない。Director の部分型を整理する時の入力。
- `BeginAdd`・`BeginUnload` は null の名前を同期で投げる。`SceneDirectorStreamingBackend.RequestAdd`・`RequestRemove` も同じ入口を通るので、null の cellId は失敗したタスクではなく同期の例外になった。距離ドライバは null を渡さず、どの受け入れ条件にも当たらない。

#### 未実行・未確認

- 判定必須の限定 run と patch の run、全回帰ゲートは担当外で未実行。patch の読みは code だけで、Unity は使っていない。

### 発見 C の 2 巡目（implementation head `db08ecbb`）

- 入力: 引き継ぐ commit `03b28054`（HEAD・PR 状態ブロックと一致し、implementation head からの差分は HANDOFF だけ）。修正差分 `b815855f..db08ecbb` は test の 4 file だけで、製品の code は変わっていない。今の head の Phase B result snapshot を取得し、manifest の 44 file の hash、変更集合と base..head の差分、§6 の本文と記録 commit の §6 の一致を確かめた。Unity は走らせていない。
- `af453570`: 追加テストの注記、assert の message、場面の文字列からレビュー固有の呼び名を外しただけである。assert の条件、期待値、test の手順、test 名は変わっていない。
- C-1 は解消: `EndBeforeReturn_KeepsRequestPending` の最初の場面は、再入なしで `Stop` の後に待ちが Pending・要求 1・対象 0 を保つことを保持で見る。要求数を空の判定から外す誤りでは、この保持の到達時に待ちが完了するので赤になる。snapshot の一時 patch（P1b の言明どおり `WaitDrainedAsync` の空の判定から未復帰の要求数を外す）の run は、その assert「solo request pending without targets: at arrival」で Failed。強制停止はなく、compile error は 0。
- C-2 は解消: 発行済みの印を `BeginUnload` の前に立てるので、後発が通知を送り直しても再入しない。フック到達の直後の最初の assert が PreUnloading:C の通知とフックの回数を見る。snapshot の一時 patch（`RemoveScene` の所有への合流を外す。1 巡目で際限なく再入すると指摘した形）の run は「AC2: notification once at the hook」（期待 1、実際 2）で Failed。runner は自然終了し、強制停止はなく、compile error は 0。
- 2 つの一時 patch は今の head に当たる（`git apply --check`）。判定 C の patch の run の参考になるが、判定 C の証拠ではない。
- T1: `db08ecbb` の変えた 2 class（11 件）と、呼び名を整理した 2 class（`fd85a1d5`、`af453570` と `unity/` が同一。12 件）が Passed、自然終了。修正は名指しの test と同じ file の追加・置換だけで、他の test に届く共有の helper や基底は変えていない。
- 結論: 阻害の指摘なし。発見 C は収束した。1 巡目の「判定 C への読みの注意」（P7・P8・P8b・P2d）と後続スライスへの入力はそのまま残す。
- 阻害ではない指摘: §6「外部実装レビューへの対応」の冒頭は `af453570` を「今の実装 head」と書いているが、今の実装 head は `db08ecbb`（§0）である。次に §6 を触る担当が直す。

### 判定 C（implementation head `db08ecbb`、1 回目）

- 結論: **判定未完了**（GO / NO-GO なし）。P2 が §5 の規則で未判定のため。P2 だけを、切り分けを直した patch で取り直す（下の「取り直し」）。他の証拠は条件を満たす。
- 担当: 実行担当（run と bundle の固定）と判断担当は別 session。判断担当は Unity を走らせていない。
- 入力: 引き継ぐ commit `875f80c7`（HEAD と一致し、implementation head からの差分は HANDOFF だけ）。evidence bundle を取得案内（`evidence-c.json`）から別 session で取得した。fetch が manifest と全 194 file を検証し、`changes.patch` は `git diff --binary base head` と byte で一致した。
- 機械検査: `contract-audit` errors 0・warnings 0、`docs-audit` 検査 1・2 に違反なし（警告 6 件は検査 3 の harvest の頃合いで、この文書を含む）、`git diff --check` 出力なし。
- 限定 run: §5 の必須表の 12 class を 1 run（`-WithGraphics`）。step `passed`・exitCode 0、XML 111 件すべて Passed（failed・skipped・inconclusive 0）、compile error 0、強制停止なしの自然終了。必須表の 40 件（新規 26・既存 14）は全部 XML にあり Passed。
- patch の run: 22 件を各 1 run。名指しのメソッドを含むクラスを単独指定し、全部 step `failed`・exit 1、compile error 0、強制停止なしの自然終了、run の後に作業ツリーは clean（P1 は `git apply -R` の改行だけの差を checkout で戻した。run は patch を当てた状態で取った）。

| patch | 名指しの test の最初の赤 | 判断 |
| --- | --- | --- |
| P1 | 「AC1 switch」の 120 フレーム上限。終了済み対象 1・要求 0・Summer 生成 0 | 検出（期待の観測が上限そのもの） |
| P1b・P2b・P3b・P4・P4b・P7b・P7c | 各到達点の assert（at arrival）。期待の観測の値 | 検出 |
| P2c・P2d・P3・P5・P5b・P6・P7d・P8b・P9 | 期待の観測を見る assert（通知 2 回、C の所有が残る、Target null、終了待ち 2、距離の対象 0、後発の Target null、閉鎖後の同名が正常復帰、履歴 +1、子の登録） | 検出 |
| P7 | 「AC7 switch failed」の上限。距離 Add 1 件だけが未復帰、Summer 生成 0 | 検出（期待の観測が上限そのもの） |
| P8 | 「AC8 tracked: B untouched」 | 検出（下記） |
| P9b・P9c | 「child reclaimed」の上限 | 検出（下記） |
| P2 | 製品の `InvalidOperationException`（AfterUnloading → Loading）で Error | **未判定**（下記） |

- P8: 場面は表示付きの共通入口（`AC8 tracked`）。通常 API の場面と、Hide 1 回・表示の終了の assert は通った。最初の赤は「B untouched」（B が Stable）で、期待の観測の assert（B の実撤去の回数）の 2 つ前にある。どちらも「表示から戻った旧要求が B を撤去した」という同じ事実を見る。言明どおり B を撤去する patch なら必ずこの assert が先に赤になり、切り分けで順序を変えられない。そのため期待の観測で赤と判断した。
- P9b・P9c: §5 の期待の観測が「子が Stable のまま上限、対象 1・実撤去 0」そのものである。どちらも到達点「sibling gate」（親が列挙を終えて兄弟の実撤去で止まった）を通った後、「child reclaimed」の 120 フレーム上限で赤になった。診断は子が Stable、距離の対象 1、Add 1 回で、実撤去は無い。P9c は PreLoaded の通知の場面で、patch が出すのは取消だけである。P9c では表外の追加 test `CloseAtPreLoaded_StabledCancel_ReclaimsChild` も同じ上限で赤になったが、判定には使わない。
- P2: `await reentry.Request` が Error になり、期待の assert（Target が旧 A と別の参照）に届いていない。patch は旧個体の通過待ちで `flight.Select(existing)` を呼ぶ。`AddFlight.Selected` は Target の報告に加えて作業の組（`AddSceneCore` の `targetPair`）にも使われるので、旧 A の上でロードが進み、状態機械の検査が投げた。Target だけを旧 A にする切り分けは作れる。§5 の規則（別の assert で赤は未判定）により取り直す。

#### 取り直し（判定 C の実行担当へ）

- 対象: P2 だけ。新しい patch `P2r` を書く。言明（unload 通過待ちで旧個体を Add の対象とする）、名指しの test、期待の観測は変えない。元の `P2.patch` と run は元の bundle に残す。
- `P2r` の中身: `AddFlight`（`SceneDirector.Operations.cs`）に、一度だけ決まる別の記録（例 `AdoptedOld`）を足す。`AddSceneCore`（`SceneDirector.Loading.cs`）の `IsLeaving(existing)` の周回で、その記録に旧個体を入れる。`flight.Select` は呼ばず、ロードの組は変えない。`AddSceneRequest` の finally の `target?.TrySetResult(...)` で、記録があれば旧個体の寿命を報告する。製品の 2 file だけを変え、test は変えない。
- 実行: unity/ の tree が `db08ecbb` と同じ commit（この記録 commit でよい）で、`git apply --check` の後、`tools/Harness/watch-unity-run.ps1 -WithGraphics -Filter 'OneStarMaker.Tests.SceneSystem.SceneOperationTests'` を 1 run。終わったら `git apply -R` で戻し、元の bytes と clean を確かめる。
- 期待: `Reentry_DoesNotAdoptOldTarget` が「AC2: reentry must not adopt the old instance」で Failed（実際の値が旧 A の寿命）。
- 固定: `P2r.patch`、書いた手順の説明、run の directory と jsonl の 1 行を、追加の evidence bundle として stage する。取得案内は `%USERPROFILE%\OneStarMaker\handoff-guides\scene-operation-lifetime\evidence-c-p2r.json`。元の bundle は置き換えない。
- 再利用: head は変わらない（`D` は空）。限定 run、P2 以外の 21 件の patch の run、機械検査は元の bundle のまま使う。
- その後: 新しい判断担当 session が、P2r と上の判断で GO / NO-GO を決める。P2r も別の assert か別の場面で赤になれば、その時点で新事実として判断する。名指しの test が緑なら NO-GO。

### 判定 C（implementation head `db08ecbb`、P2 の取り直し後）

- 結論: **GO**。P2r は §5 の P2 の言明に合う patch で、名指しの test が期待の assert で赤になった。P2 以外の証拠は 1 回目の記録のまま条件を満たす。
- 担当: 判断担当の新しい session。実行担当（P2r の作成・run・固定）とは別 session で、Unity を走らせていない。
- 入力: 引き継ぐ commit `62871d74`（HEAD と一致し、implementation head からの差分は HANDOFF だけ）。追加の evidence bundle を取得案内（`evidence-c-p2r.json`）から取得し、fetch が manifest と全 11 file を検証した。`P2r.patch` の sha256 は `patch-runs.jsonl` の `9b83376d…` と一致し、`git apply --check` は今の head に通る。
- P2r の中身（patch を読んで確かめた）: 製品の 2 file だけを変え、test は変えていない。`AddFlight` に一度だけ決まる `AdoptedOld` を足し、`AddSceneCore` の `IsLeaving(existing)` の周回（unload の通過待ち）で旧個体を記録する。`flight.Select` は呼ばないのでロードの組は変わらない。`AddSceneRequest` の finally は記録があれば旧個体の寿命を Target として報告する。言明「unload 通過待ちで旧個体を Add の対象とする」をそのまま入れており、1 回目の P2 のように状態機械を壊さない。
- run: `SceneOperationTests` を単独指定して 1 run（`-WithGraphics`、head `62871d74`）。step `failed`・exitCode 1、XML 7 件（passed 6・failed 1・inconclusive 0）、compile error 0。見張りは `runner-exited`・強制停止なし・XML 完成。Unity の終了コード 2 は test の失敗による。run の後に `git apply -R` で戻し、作業ツリーは clean（`dirtyAfterRevert` 0）。
- 名指しの test の赤: `Reentry_DoesNotAdoptOldTarget` が `SceneOperationTests.cs:126` の「AC2: reentry must not adopt the old instance」で Failed。実際の値は `SceneLifetime(Solo)` で、NUnit が「旧 A と別の参照」に反すると報告した。PreUnloading から発行した再 Add は `Request` が正常に復帰し、その Target が旧 A と同じ参照である。§5 の期待の観測そのもので、手前の assert（再 Add の発行、要求の復帰）は通っている。他の 6 件は Passed。
- 再利用: head は 1 回目と同じ（`D` は空）。限定 run（必須表の 40 件 Passed）、P2 以外の 21 件の patch の run、機械検査は 1 回目の記録と元の bundle をそのまま使う（flow の再利用の手順 1）。元の P2 の run は未判定の記録として残し、判定には P2r を使う。
- 未実行: 証拠の監査、全回帰ゲート（`未実施`）。

### 判定 C の再利用の点検（develop を取り込んだ head `b1fd6498`）

- 結論: **GO を維持**。限定 run を新しい head で取り直して条件を満たし、22 件の patch の run は全部再利用する（取り直しなし）。
- 担当: 判断担当の新しい session。実行担当（限定 run と全回帰ゲートの run、bundle の固定）とは別 session で、Unity を走らせていない。
- 入力: 引き継ぐ commit `b1fd6498075b3befaa38437f656935bee89d8836`（HEAD と一致、clean）。`79f39291` に develop（`6471f103`、PR #284 のマージ）を merge した commit。merge は衝突の編集なし: `79f39291..b1fd6498` の file は `7e674e6e..6471f103`（develop 側の変更）と一致し、`7e674e6e..79f39291` と `6471f103..b1fd6498` の patch-id が同じ（スライスの差分は変わらない）。限定 run の bundle は取得案内（`evidence-c-limited-b1fd6498.json`）から取得し、fetch が manifest と全 10 file を検証した。patch の file は元の bundle の写し（`evidence-c-875f80c7/patches`、P2r・P1r の bundle）を使い、sha256 が各 `patch-runs.jsonl` の値と一致することを確かめた。
- `D`: run を取った head は `875f80c7`（限定 run と P1・P2 以外の 20 件）、`62871d74`（P2r）、`fe34b77c`（P1r）。どれも `db08ecbb` からの差分は HANDOFF だけで、3 つの head から `b1fd6498` への `git diff --name-only <元の head> b1fd6498 -- . ':!docs'` は同じ 18 file だった。製品: `OneStarMaker/Scripts/Editor/Build/Content/ContentOverlayPlan.cs`・`ContentOverlayPlanner.cs`（`OneStarMaker.Build.Content`、Editor）、`SampleGame/DependOnAll/Editor/Build/PlayEntryOverlay.cs`（`SampleGame.DependOnAll.Editor`）。test: `OneStarMaker/Tests/Editor/Build/` の 3 file（`OneStarMaker.Tests.Editor`）、`OneStarMaker/Tests/Streaming/Benchmark/` の 6 file と 3 つの `.meta`（`OneStarMaker.Tests`）、`SampleGame/Tests/Editor/Build/PlayEntryOverlayTests.cs`（`SampleGame.Tests.Editor`）。文書: `unity/Assets/Docs/Architecture/` の 2 file。`tools/`・`Packages/`・`ProjectSettings/`・asmdef は無い。
- 限定 run（手順 2）: 最初の限定 run と同じ 12 class を `b1fd6498` で 1 run（`watch-unity-run.ps1 -WithGraphics`）。step `passed`・exitCode 0・failure なし、XML 111 件すべて Passed（failed・skipped・inconclusive 0）、root `Passed`、compile error 0、見張りは `runner-exited`・強制停止なしの自然終了。必須表の 40 件は全部 XML に在って Passed。
- 4 点検（手順 3、全 patch 共通の確かめ）:
  1. 22 件（P1 は P1r の bytes、P2 は P2r）の patch が触る file は SceneSystem の Runtime（`SceneDirector.Loading`・`Unloading`・`Operations`・`Transitions`、`SceneBase`）と SampleGame の `DistanceSceneOperations`・`SessionSeasonController` だけで、`D` に無い。全部 `b1fd6498` で `git apply --check` が通る。
  2. 名指しの test の file（`OneStarMaker/Tests/Scene/` の 3 file、`SampleGame/Tests/Streaming/` の 3 file）は `D` に無い。
  3. `D` の test の file は名指しの test の入力でない。Benchmark の 6 file は名指しの test と同じ `OneStarMaker.Tests` にあるが、namespace は `OneStarMaker.Tests.Streaming.Benchmark` で、`[SetUpFixture]`・`[OneTimeSetUp]`・assembly 属性・初期化の属性を持たず、その型は Benchmark の外から参照されない。Editor の test 3 file と `PlayEntryOverlayTests.cs` は別の test assembly。asmdef と runner とその入力は `D` に無い。
  4. この head の変化は develop の取り込みで、阻害の指摘による修正ではない。どの受け入れ条件も違反根拠に挙がっていない。
- 手順 4（`D` に製品の file がある）: 変わった製品の 3 file は Editor の asmdef（`OneStarMaker.Build.Content`、`SampleGame.DependOnAll.Editor`）にあり、Runtime の SceneSystem・SampleGame の InGameSession からは参照できない。名指しの test の asmdef（`OneStarMaker.Tests`、`SampleGame.Tests`）もこの 2 つを参照しない（`SampleGame.Tests` が参照するのは Runtime の `SampleGame.DependOnAll`）。差分は Content の上書きの計画の判定・注記と Play 入口の文言で、初期化の属性を足していない。どの patch でも、誤りを入れる所から名指しの assert までの経路（Director の状態遷移・合流・撤去と距離の追跡・季節の切替）に届かない。

| patch | 受け入れ条件 | 名指しの test | run を取った head | 扱い | 理由 |
|---|---|---|---|---|---|
| P1（P1r） | AC1 | G `DistanceSeasonIntegrationTests.DeferredRemove_SwitchesWithoutReentry` | `fe34b77c` | 再利用 | 点検 1〜4 を満たす。`D` の製品は Editor の build だけで、経路に無い（上の手順 4） |
| P1b | AC1 | G `DistanceSceneOperationsTests.EndBeforeReturn_KeepsRequestPending` | `875f80c7` | 再利用 | 同上 |
| P2（P2r） | AC2 | F `SceneOperationTests.Reentry_DoesNotAdoptOldTarget` | `62871d74` | 再利用 | 同上 |
| P2b | AC2 | F `SceneOperationTests.ReentrantRemoval_KeepsSuccessorPendingUnload` | `875f80c7` | 再利用 | 同上 |
| P2c | AC2 | F `SceneOperationTests.ParentOwnsChild_DuplicateUnloadJoins` | `875f80c7` | 再利用 | 同上 |
| P2d | AC2 | F `SceneOperationTests.FailedParent_ReleasesOnlyUnstartedClaims` | `875f80c7` | 再利用 | 同上 |
| P3 | AC3 | F `SceneOperationTests.StabledFault_RetainsTargetUntilRemoval` | `875f80c7` | 再利用 | 同上 |
| P3b | AC3 | G `DistanceSceneOperationsTests.FaultedRequest_StillTracksLiveTarget` | `875f80c7` | 再利用 | 同上 |
| P4 | AC4 | G `DistanceSeasonIntegrationTests.ParentExit_WaitsForLoadingCell` | `875f80c7` | 再利用 | 同上 |
| P4b | AC4 | G `DistanceSeasonIntegrationTests.CanceledSwitch_ReentryWaitsForOldBranch` | `875f80c7` | 再利用 | 同上 |
| P5 | AC5 | G `DistanceSeasonIntegrationTests.RepeatedVisits_KeepOnlyLiveTargets` | `875f80c7` | 再利用 | 同上 |
| P5b | AC5 | G `DistanceSeasonIntegrationTests.OriginReturnsAsDistanceCell_WaitsForSecondLifetime` | `875f80c7` | 再利用 | 同上 |
| P6 | AC6 | F `SceneOperationBoundaryTests.OnDemandChild_JoinsEndsAndReenters` | `875f80c7` | 再利用 | 同上 |
| P7 | AC7 | G `DistanceBranchClosureTests.DisposeBeforeRequestReturns_FailsSwitch` | `875f80c7` | 再利用 | 同上 |
| P7b | AC7 | F `SceneOperationBoundaryTests.DisposeDuringOldUnload_DoesNotCreateSuccessor` | `875f80c7` | 再利用 | 同上 |
| P7c | AC7 | F `SceneOperationBoundaryTests.DisposeDuringHooks_BlocksFurtherTransitions` | `875f80c7` | 再利用 | 同上 |
| P7d | AC7 | G `DistanceBranchClosureTests.Closed_RejectsSameSeasonBeforeNoOp` | `875f80c7` | 再利用 | 同上 |
| P8 | AC8 | F `SceneOperationBoundaryTests.DisplayWait_DoesNotUnloadReplacement` | `875f80c7` | 再利用 | 同上 |
| P8b | AC8 | F `SceneDirectorTransitionTests.PlanDisplayWait_DoesNotSwitchReplacement` | `875f80c7` | 再利用 | 同上 |
| P9 | AC9 | G `DistanceBranchClosureTests.CloseDuringFactory_RejectsLateRegistration` | `875f80c7` | 再利用 | 同上 |
| P9b | AC9 | G `DistanceBranchClosureTests.CloseDuringPreLoadingEvent_ReclaimsOnlySelectedChild` | `875f80c7` | 再利用 | 同上 |
| P9c | AC9 | G `DistanceBranchClosureTests.CloseAtPreLoaded_ReclaimsDespiteIgnoredCancel` | `875f80c7` | 再利用 | 同上 |

- F は `OneStarMaker.Tests.SceneSystem.`、G は `OneStarMaker.Tests.Streaming.`。再利用した run は元の bundle（`evidence-c.json`・`evidence-c-p2r.json`・`evidence-c-p1r.json`）のまま参照する。元の P1（`875f80c7`）と P2 の run は、取り直し前の記録として元の bundle に残す。修正で足した名指しの test は無い。

### 全回帰ゲート

- 状態: **通過（`b1fd6498075b3befaa38437f656935bee89d8836`）**。既知の終了 stall で止めた run を、flow の全回帰ゲートの例外で自然終了と同じに読んだ。
- 担当: 実行担当（判定 C の側、別 session）が 1 回流して bundle に固定し、判断担当（この session）が取得案内（`full-regression-b1fd6498.json`）から取得して読んだ。fetch が manifest と全 10 file を検証した。判定 C の evidence bundle と C′ blind bundle には入れていない。
- 前提: 判定 C の GO（上の再利用の点検を含む）、証拠の監査の PASS（§8、3 巡目）、所見の突き合わせ（§8）は済み。外部実装レビューは `db08ecbb` への再レビュー（PR #285 のコメント、2026-12-13T15:30:14Z）で阻害の指摘なし。
- コマンド: 空 filter の `pwsh tools/run-tests.ps1 -WithGraphics` を `tools/Harness/watch-unity-run.ps1 -WithGraphics` 越しに 1 回（step の argv に `-testFilter` と `-nographics` は無く、`withGraphics` 真）。起動前の Unity 0、HEAD `b1fd6498`、dirty 0（preflight）。
- step（invocation `82f9ec86-35e8-407f-9502-7bdd2c60b375`、run directory と同じ）: `status=passed`・exitCode 0・failure なし・compile error 0。
- XML: total 4156 / passed 4099 / failed 0 / skipped 57 / inconclusive 0、root の result `Passed`。skipped 57 件は、reason の message が無い 55 件（Streaming の計測 7 件、ContentUnits の Cases など）と、R8 の手動の手順を注記した 2 件で、合否の条件（failed 0）の外にある。受容した失敗は無く、結んだ既知の課題も無い。
- 終了 stall の例外の条件（原記録で確かめた）: XML の完成は 17:16:31Z、停止の要求は 17:19:02Z（grace 120 秒の後）で、XML の完成の後に止めた。症状は既知の終了 stall と一致する（unity.log はテストの後の終了時のメモリ統計で止まり、thread 1 のまま 30 秒で CPU 時間が約 30 秒増えた）。止めた Unity（PID 17096）は、command line がこの checkout の project とこの run の results.xml を指し、作成時刻が run の開始の後で、親がこの run の runner（PID 3420）。CIM の Terminate で止めた（`stall-note.json`、`kind=forced-stop-after-xml-complete`）。見張りの summary は `watchExit` 0・`watchReason=runner-exited-after-forced-stop`・`stopConfirmed` 真・`runnerExitedAfterStop` 真、止めた後に runner が終わり `step.json` が在る。`stall-note.json` と見張りの summary は同じ bundle に在る。
- 所要: 見張りの開始から終了まで約 50 分 19 秒（16:28:44Z〜17:19:03Z）。XML の test の時間は約 47 分 4 秒。
- 通過の後の head: この記録 commit は HANDOFF だけを変えるので、flow の「通過の後に head が変わった時」により流し直さない。

## 8. Phase C′

### 独立レビュー（検証の前、1 巡目）

- 判定: **PASS**（阻害の指摘なし）。対象は implementation head `db08ecbb1273202a04172958ef22e39d4bba6d37`（base `7e674e6`）。
- 担当: OpenAI Codex CLI、`gpt-5.6-luna`（effort medium）、新しいセッション、read-only の静的レビュー。2026-12-14 に約 5 分。**独立性制約あり**: Phase A の A0・A1・A3 と同じ系列（Phase B・発見 C とは別の系列）。
- 入力: C′ blind の取得案内から取得した bundle（加工なし）、Phase A snapshot（revision 3）、head の該当ソースの `git archive`（SceneSystem・Streaming・Bootstrap の Runtime、Scene と Streaming のテスト、SampleGame の InGameSession と Streaming テスト、AGENTS.md、Architecture 05・21 章。`docs/handoff/` は含まない）、規則の写し（phase-c-prime、flow、blocker の基準）、指示書。PR・発見 C と外部レビューの所見・HANDOFF 全文は渡していない。
- 確認した事（担当の報告の要約）: 公開面は §4.1 と一致。Add の合流対象・Unload の対象・表示待ち後の照合は組の参照で行う。寿命の終了理由は通知前に固定。親の回収予約は個体単位で同名の後続へ漏れない。Dispose 後の再入・フック復帰・状態遷移・Factory 登録に閉鎖の検査がある。距離側は要求と個体を別に追跡し参照で重複を除く。変更した Unity 側の `.cs` に常時契約の違反（`#nullable enable`、record、Task.Delay、Thread.Sleep、Editor 依存、公開ログ抽象）なし。SceneState の 14 値と遷移の所有者は不変。
- 見られなかった範囲・残存リスク: Unity の実行なし（静的）。判定 C の限定 run・patch の run、全回帰、証拠の監査は未実施。外部 backend、全プラットフォーム、資源解放が投げた後の回復は未確認。
- 担当は VFX の既知の Inconclusive にも触れたが、今回の入力の外の事項で、この判定には使わない。

### 証拠の監査（検証の後）

- 判定: **PASS**（3 巡目）。対象は implementation head `db08ecbb`。担当: OpenAI Codex CLI、`gpt-5.6-luna`（effort medium）、各巡とも新しいセッション、read-only。実装にも判定にも関わっていない。Phase A と同じ系列のため **独立性制約あり**。
- 入力（進行役が組んだ packet。bundle の file は加工していない）: 判定 C の evidence bundle（`evidence-c.json`）、P2 の取り直し（`evidence-c-p2r.json`）、3 巡目は P1 の取り直し（`evidence-c-p1r.json`）、C′ blind bundle、Phase A snapshot、head の該当ソースの `git archive`（`docs/handoff/` を除く）、規則の写し（phase-c-prime、phase-c、flow、blocker の基準、Harness README）。判定 C の結論・§7・発見 C と独立レビューと外部レビューの所見は渡していない。bundle 内の記録が P2 の取り直しの事実と、P1b・P2c が Phase B の一時 patch と同じ bytes である事に触れるのは、そのまま渡した。
- 1 巡目 FAIL の指摘と決定:
  - run を取った checkout（`875f80c7`・`62871d74`）が implementation head と違う → **不採用**。差は `docs/handoff/` の HANDOFF だけで（進行役が `git diff --name-only` で確認）、flow の「`docs/` と HANDOFF だけの変更は何も取り直さない」と再利用の手順 1 に当たる。2 巡目で監査担当が同意。
  - P2r の `step.json` が step の原記録でない → **不採用（事実の誤り）**。`recordKind: unity-test-step`、`exitCode` 1 の原記録で、watch summary は別 file。2 巡目で同意。
  - P1 の `dirtyAfterRevert` が 1 → 2 巡目で監査担当が blocker として維持した（revert 後の clean が手順の条件）。**採用**し、判定 C の実行担当が同じ bytes の P1.patch（sha256 `1b27a888…`）で 1 run を取り直した（`git checkout -- <files>` で戻し、適用前・戻した後とも clean を `patch-runs.jsonl` に記録）。名指しの `DeferredRemove_SwitchesWithoutReentry` は §5 の P1 の観測（距離の対象 1・要求 0・Summer 生成 0、120 フレームで未到達）で赤、強制停止・compile error なし。3 巡目で監査担当が解消を確認して PASS。
- 監査担当の確認表: 22 件の patch（P2 は P2r、P1 は P1r で確認）とも、名指しの test が言明の場面と観測で赤。限定 run は 111/111 Passed、必須 40 件が XML に在って Passed、Inconclusive 0、自然終了。
- 判定 C との突き合わせ（進行役）: 判定 C の GO と監査の PASS は、限定 run・22 件の patch の読み（P8 は同じ事実を見る手前の assert で赤、P9b・P9c は言明どおり上限で赤）で食い違いなし。監査の 2 巡目の指摘で増えたのは P1 の取り直しだけで、P1r は判定 C の 1 回目の P1 の読みと同じ観測で赤。GO を変えない。
- 見られなかった範囲・残存リスク: 監査は原記録の静的な照合で、Unity を走らせていない。全回帰ゲートは監査の入力にしていない（flow）。

## 9. Phase D

リポジトリルートの `.agents/skills/osm-workflow/references/review-evidence.md` の「Phase D の保存・引渡し確認」に従う。以下は公開可能な要約だけを記録し、内部台帳や機微な path をこの tracked 文書へ転記しない。実際の取得案内は次の担当が利用できる既存の引渡し先に残す。

- 担当: Anthropic の Claude（Opus 5.5）。進行役が非対話で起こした session（専用 checkout、detached）。開始時に、渡された引き継ぐ commit `ac038a9a` と HEAD の一致、作業ツリーが clean、implementation head 欄の `b1fd6498` が HEAD の祖先で、`b1fd6498..ac038a9a` が本書だけである事を確かめた。読んだ範囲は §0、§4、§6〜§8、harvest to の文書。Unity は走らせていない。
- C / C′ の突き合わせ: 済み（§8 の「判定 C との突き合わせ」、進行役）。食い違いなし。
- 外部実装レビュー: 所見は届いた。最後は `db08ecbb` への再レビュー（PR #285 のコメント、2026-12-13T15:30:14Z）で阻害の指摘なし。
- 全回帰ゲート: `b1fd6498` で通過（§7）。この Phase D の差分は本書、`docs/README.md`、`docs/streaming/`、`unity/Assets/Docs/Architecture/` の文書だけで、全 EditMode の実行の入力に届かない。次の削除の commit も本書を削除するだけである。flow の「通過の後に head が変わった時」により流し直さない。
- マージ判断: owner が指示済み（2026-12-13T15:31:21Z、会話の指示「PhaseC関連が問題なく終わったらPhaseDやってマージして後始末して」）。Phase C は判定 C の GO、証拠の監査の PASS、全回帰ゲートの通過で終わった。マージと task の終了は進行役が行う。
- 必要な Evidence の保存・取得・必須内容の閲覧確認: 確認済み（2026-12-14、Phase D の担当）。どれも task `scene-operation-lifetime`、ローカル固定（未昇格）。非仮想化の pwsh の `evidence inspect` で、task の 15 artifact が全て `staged`・`locality` `local` であり、判定と監査が入力にした 8 つの取得案内（Phase A revision 3、Phase B result（`db08ecbb`）、C′ blind（`db08ecbb`）、判定 C の evidence bundle、P2r、P1r、develop 取り込み後の限定 run、全回帰ゲート）の reference と期待 packageSha256 が、それぞれ 1 つの artifact と一致する事を確かめた。Unity の再テストはしていない。
  - 再利用した確認（同じ bundle の確認結果。Phase D の規則）: 上の 8 つは、どれも次の担当の別 session が fetch して manifest の全件を検証済み（§0 の各欄と §7・§8）。
  - この Phase D で固定した物: なし。判定の入力は上の bundle に在る。発見 C・判定 C・C′ の所見と決定は本書の §6〜§8（git 履歴）に、外部レビューと発見 C の巡ごとの記録は PR #285 のコメントに在る。
  - 固定していない物: 独立レビューと証拠の監査（各巡）の担当の生の出力は Storage に固定していない（blind の担当は PR に書かない）。採否に使った所見と決定は §8 に在る。
  - 置き換え済みの snapshot: Phase B result と C′ blind の以前の head（`edb750c6`・`a7026068`・`b815855f`・`fd85a1d5`・`af453570`）の分も staged のまま残る。今の案内は `db08ecbb` の分で、以前の分は Storage の保持条件で消える。
  - 昇格しない理由: 読み手は同じ PC・同じ Windows ユーザーの session と owner で、Cloud・別 host の読み手も owner の昇格の指示も無い。保持は Storage の条件（task の終了 + 30 日）。
  - Evidence の日次清掃 job: 非仮想化の pwsh で `evidence schedule status` を流し、`failed`・`scheduler-identity-mismatch` だった。この確認では直さない（下の未完了事項）。task の状態は `active/end-not-recorded`（version 1、配送待ち 0、pending-finalization なし）。
- 取得案内の引渡し確認（削除予定 worktree だけに残さない）: 確認済み。上の 8 つの取得案内は、repo の外の取得案内の置き場（どの worktree の削除でも消えない）に在る。どれも reference・期待 packageSha256・base / head・用途・task・保持条件・locality `local`・取得の手順・状態を持つ。reference と hash の実値は案内だけに置き、本書へ写さない。
- harvest: 済み（2026-12-14、この commit）。Phase B は公開文書を変えていなかったので、実装と判定で確かめた契約と、扱っていない経路を移した。既存の契約を緩める読みは足していない。
  - [05 章](../../unity/Assets/Docs/Architecture/05-scene.md): §5.14「要求と個体の寿命（`ISceneOperations`）」を新設した（公開面、対象を決める時点、親子の撤去の所有と回収予約と受理した親、閉鎖、確かめている test、扱っていない経路）。§5.1 の部分型の一覧に `SceneDirector.Operations.cs`、§5.7 の `IncrementalAlways` の既知の不具合を保留の印の今の置き場（組ごと）に、§5.8 の表の PoNR 通過後の行を組ごとの保留に合わせた。`IncrementalAlways` の不具合は今の code でも残る事を確かめ、未修正のまま書いた。
  - [21 章](../../unity/Assets/Docs/Architecture/21-scene-streaming.md): 「シーンツリー構成」の季節切替の段落を、距離分の要求と個体を枝ごとに数えて待つ順に改め、§8 に `ITrackedSceneStreamingBackend` を足した。
  - [Streaming 現況](../streaming/STREAMING_CURRENT_SPEC.md) §3: `ITrackedSceneStreamingBackend` と `DistanceSceneOperations` の行を足し、`SessionSeasonController` の行に切替の待ちと入口の順を足した。
  - 移さなかった物: §1 の再現の順序と評価時の実験、§2 の受け入れ条件、§5 の誤った実装の表、§6 の B 適応、§7 の再利用の表は判定と経緯の記録で、git 履歴と bundle に在る。§1 の後続の問いの候補名（未作成の HANDOFF）は公開文書に書かず、問いの中身を 05 章 §5.14 の「扱っていない経路」に移した。発見 C の後続スライスの入力（Director の部分型の大きさ、null の identity の同期の例外）は、後者を §5.14 に書き、前者は §7 と PR #285 の本文に残す。
- 削除確認: 本書は次の commit で削除する（harvest の後）。tracked の文書から本書への link は `docs/README.md` の索引の 1 か所だけで、この commit で外した（grep で残りが無い事を確かめた）。
- 通常の task 終了・後始末の状態と未完了事項: Phase D の担当はマージ・`workflow-task.ps1 end`・worktree と branch の後始末をしていない（進行役が行う）。PR #285 の状態ブロックと本文は最終 head に合わせて更新し、Ready にする。未完了事項（実装・マージの状態と分けて書く）:
  - 進行役: マージ、task `scene-operation-lifetime` の通常の終了（owner の指示を Decision とする）、依頼範囲の作業領域の後始末（B・発見 C・判定 C・全回帰ゲートの checkout と run。判定の入力は bundle に収録済み）。独立レビューと証拠の監査の生の出力を残すかの判断（上）。
  - owner: Evidence の日次清掃 job の `scheduler-identity-mismatch` の処置（Artifacts README「自動清掃」の切替手順）。処置するまで、日次清掃が期待どおり走っている事は確かめられていない。
  - Evidence: bundle は全てローカル固定・未昇格。保持は task の終了 + 30 日。
