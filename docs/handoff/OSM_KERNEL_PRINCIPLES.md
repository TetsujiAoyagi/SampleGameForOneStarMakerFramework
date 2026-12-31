# SceneKernel の設計と検証を、どこまで他の仕組みに使うか

**提案は、処理ごとに「後から正せる表示」と「一度外に出たら取り消せない動作」を分けること。** HP の補間に全フレームの再現性は求めない。メニューの切替中に背面へ一度だけ決定入力が届けば、最終画面が正しくても失敗になる。まず現行の所有者と短い順序試験で守り、SceneKernel と同じ規模の新しい中核は今回どの領域にも作らない。

## 0. 位置付け

- type: research
- status: 適用範囲の検討案、revision 1、未採用。個別スライスの凍結・実装の許可は含まない。
- branch: `research/osm-kernel-principles`
- implementation base commit: `b1a69bc42ad951b4ab057ea510b261486b9b90b9`（調査と提案の基準）
- implementation head commit: 未固定
- risk: 研究文書のみ。製品への採用は未決定。
- owner: リポジトリ所有者
- created: 2026-12-31
- expires: 2027-03-31 に残件と前提を再確認、または先に方針が置換・完了した時点。実装納期を定めない。
- harvest to: 判断の記録は研究索引と対応する研究記録へ、実証された保証だけを各モジュールの仕様へ移す。 引渡しを確認後にこの文書を閉じる。
- 引継ぎ: 次は設計レビュー担当。適用表と反例を照合し、必要なものだけ個別計画へ渡す。 実装・検証の証拠は未生成。対象製品の変更、Unity 実行、全回帰の依頼は含まない。

[監査 #410](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/410) の[固定版の指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md)と[追加試験の入力](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md)を用いる。F と T は同番号。マージ前も読めるように監査の commit を固定した。静的な反例と Unity 上の実測を区別する。

[監査後の修正計画 #412](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/412) は個別の故障を扱う。本書は、その修正のたびにどこまで共通の仕組みを導入すべきかを比較する。二つは独立に判断できる。

## 1. SceneKernel のどの点が効いているか

[SceneKernel.cs L8–25](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs#L8-L25) の狙いは、親子・同名世代・共有需要・撤去・遅着が同時に存在しても、守るべき結果を決められることである。すべての入力順で同じ結果を出すという保証でもない。

| 現行の工夫 | 解いている問題 | 他所で使う最小単位 |
|---|---|---|
| 事実を書き終えてから外部に効果を渡す。配信位置も先に進める。[SceneKernel.cs L1032–1065](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs#L1032-L1065) | 同期コールバック中の二重処理、閉鎖後の新規開始 | 呼ぶ前に今の登録や処理中の印を確定。戻った後に持ち主を再確認する |
| 通常の pump に再帰せず、即時の完了も処理待ちを通す。[SceneKernel.cs L878–930](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs#L878-L930) | 呼出しの深さや I/O の速さで、中途半端な状態が見える | 同期完了と保留完了を同じ試験の変種にする。常にキューを導入する必要はない |
| 閉鎖を先に処理し、同じ時点の閉鎖理由をまとめて決める。[SceneKernel.cs L1067–1074](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs#L1067-L1074) | 兄弟の走査順で終了理由が変わる | 複数の所有者の決着が互いを変える場合に限り検討。ラベル一つには不要 |
| 同期 Dispose では残った scope と決着をその場で渡す。[SceneKernel.cs L403–432](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs#L403-L432) | 後続フレームを期待できない終了 | 「すべて後で通知」に統一しない。同期閉鎖から戻った時点で何を終えるかを各 API で決める |
| Unity 非依存の規則を直接検査し、実際の配線とも比較。[README.md L1–15](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/tools/SceneKernelOfflineTests/README.md#L1-L15) [README.md L1–18](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/KernelComparison/README.md#L1-L18) | 規則そのものの欠陥と、配線で落とした結果の切分け | まず独立した期待値と少数の順序試験を借りる。比較対象が同じ誤りを共有する場合は一致だけでは不十分 |

今の SceneKernel の内側が正しくても、外側で新たに公開・待機・再入するなら別の判定が必要になる。[F01](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f01) はサービスの配信中、[F02](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f02) は遷移の履歴確定時に生じる。Kernel に画面や待ち手の知識を加えるより、それぞれが外に約束した結果を返す時点で判断する方が責任が明確になる。

## 2. 比較の単位は、外部から何を観測できるか

同じ UI の中にも、以下の三つが混在する。モジュール名だけから保証の強さを決めない。

| 問い | 守る条件 | 同一でなくてよいもの | 失敗になる例 |
|---|---|---|---|
| 最後に何を表示するか | 対象が生きていて更新が止まり、演出が終了した時、表示が現在の安定状態から導く値と一致する。古い書込みが残らない | 途中で表示した値の列、補間のフレーム数、置換可能な装飾の実行回数 | 数字が正しくても旧 Tween が後で上書きする。遷移中の印だけが残る |
| 何を受け付け、何を外へ伝えたか | 受理規則・許された前後関係・通知回数。禁じた作用は途中でもゼロ | 独立した装飾の相対順や無関係な内部処理 | 画面は正しいが二度購入した。子の切替中に親が一度だけ決定を受けた |
| 誰が使え、誰が返すか | 同じ取得・登録・個体への有効な権利だけで操作し、終了時は自分の分を一度返す | 独立した資源の完了時刻、内部の表現 | 古い完了で新画面の購読を外す。破棄済みのサービスを初めて配る |

例えば HP の最終表示が両方とも 85 でも、100 → 70 → 85 には Damage と Heal が含まれ得る。表示の更新をまとめても、ゲーム処理、獲得物、効果音や読み上げの要否まで値の同一性で決められない。それらが必要なら、発行側が何を何回届けるかを別に定義する。

### UI の現行コードに当てる

- **数値表示。** [HpGaugeView.cs L66–81](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/OutGame/HpGauge/HpGaugeView.cs#L66-L81) は初期値を直接表示し、バーは購読で更新、ラベルは FromCurrent の数値補間と装飾を合成する。最後の値、色・位置の復帰、遷移終了を確認する。70 が何フレーム出たかは仕様にしない。Damage と Heal を Runner 内で再発行しない。
- **入退場。** [InGameMenuTransition.cs L20–42](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/InGameMenu/InGameMenuTransition.cs#L20-L42) は FromCurrent で現在値からの退場を扱う。入場途中に閉じた場合も、最終的に退場側の表示に落ち着き、残った入場完了が操作権を戻さなければよい。これは Rewind の不具合をこの画面で再現したという主張ではない。
- **操作。** [InGameMenuViewModel.cs L59–82](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/InGameMenu/InGameMenuViewModel.cs#L59-L82) [InGameMenuViewModel.cs L145–190](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/InGameMenu/InGameMenuViewModel.cs#L145-L190) は先着一件を受け、子の切替と全体終了では Returned を出さない。[InGameMenuInput.cs L226–259](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/InGameMenuInput.cs#L226-L259) は同じ開き手で両者が生きている時だけ入力を戻す。途中で背面に操作権を与える実装は失敗とする。[UI-SP-2 の比較](UI_SYSTEM_SPIKE_2_NAVIGATION.md) §6.6 では後着を優先する実験を戻している。表示の上書きを理由に、この採用済みの操作規則を変えない。
- **動的な行。** [UI-SP-3 の下書き](UI_SYSTEM_SPIKE_3_ITEMS.md) への提案。行を A から B に再利用した時、B のラベルは最新値に収束すればよい。A の画像完了が B に書くことや、B の決定で A の購読も一度動くことは許さない。キーの再利用があるなら bind の回を識別する。現行の全 UI への実装要求には含めない。

## 3. どの実装規模を選ぶか

| 案 | 適用の根拠 | 費用と失うもの | 今回の判断 |
|---|---|---|---|
| 所有者の中に判定を置き、既存の通知・解除を使う | 失効を決められる個体または登録が一つ。副作用の直前に照合できる | 規則が複数の呼出し先に散ると修正漏れ | F01・02、Camera の登録、イベント、起動の第一候補 |
| 対象ごとに実行中の仕事と保留中の要求を区別する | 同じ対象を非同期に書き換える処理が重なる。前の書込みがいつ終わるかを観測できる | 停止が遅いと次の表示も遅れる。外部取消と置換を区別する必要がある | F11 の Runner 内。入力や別の View まで待たせない |
| 純粋な判断部分を取り出して少数の操作列を探索する | 一件ずつのガードでは順序違いを網羅しづらい。入力と観測結果が小さく、Unity を持ち込まない | 実物と別に規則を複製すると両者がずれる。実行経路を移すとテスト規模も増える | F03・04 の層内登録を候補とし、既存の EditMode で不足する時に限定 |
| 複数個体の決着をまとめる独立した中核と効果の配信を持つ | 所有者間の相互待ちや同時閉鎖で、どの局所判断から始めても別の対象の結論を壊す反例がある | 状態と効果の対応、順序探索、実配線の比較、例外と終了の追加契約が必要 | 既存 Scene の範囲を維持。他の対象への新設を支持する反例は今回得ていない |

**次の段階へ上げる条件。** 小さい案に対する具体的な失敗列、その案では取得できない判断材料、追加する状態の所有者、実際の入出力を比較する方法を示す。分岐数やファイルの長さだけでは判断しない。テストで順序を入れ替えるために製品にも汎用のイベント列やリプレイ機構を持たせる必要はない。

## 4. 最小の比較例　BehaviorRunner の逆再生

### 何が足りないか

[06-ui.md L492–521](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/Docs/Architecture/06-ui.md#L492-L521) は Restart、FromCurrent、Rewind の違いと、静止時の収束を別々に指定する。現在の [F11](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f11) の反例は次の通り。

| 順 | 操作 | 現行で起きること |
|---|---|---|
| 1 | A を実行。B が割り込み、A の本体が終了 | B は A の逆再生 R1 を開始して待つ |
| 2 | R1 を保留したまま C を要求 | C も A の完了情報を見て R2 に入れる |
| 3 | R2 を解放し C を同期完了 | 外の割込がまだあり、C の完了情報を残す |
| 4 | R1 を最後に解放 | B 自身の実行は世代検査で抑止されるが、R1 の書込みを撤回できない。旧 A の完了情報と C の完了情報が異なり、遷移中の印も残り得る |

[BehaviorRunner.cs L169–246](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/BehaviorRunner.cs#L169-L246) [BehaviorRunner.cs L263–293](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/BehaviorRunner.cs#L263-L293) [BehaviorRunner.cs L315–345](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/BehaviorRunner.cs#L315-L345)。世代を確認してから新しい実行を始めるだけでは、それ以前に走り始めた演出の書込みを止められない。[T11](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t11) は最終 style とフラグの両方を観測する。

### 比較した対策

- **終端でフラグだけ下げる。** R1 が C の後に書ける。別の正当な実行中にも false を流す恐れがあるので見送り。
- **世代が古ければ await 後の処理だけを捨てる。** 既に [UIBehaviorContext.cs L21–44](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/UIBehaviorContext.cs#L21-L44) が生の Target を渡し、[FadeBehavior.cs L70–91](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/Library/FadeBehavior.cs#L70-L91) はその要素を捕捉して補間ごとに書く。古い書込みは Runner に戻るより前に起きる。単独対策として見送り。
- **Runner ごとに前の書込みの終わりを待つ。** 推奨候補。現在の演出とその逆再生を含む一回の所有期間を区別する。無関係な Runner の進行順は縛らない。並列演出の内部の子を一本ずつ直列化する必要もない。
- **書込みを全て仲介する。** 協力しない演出まで古い書込みを無効化できる可能性がある。既存の生要素・独自 Behavior・Services の副作用までは覆えず、API 変更も大きい。有限に終われない実例が出た時に、対象の隔離と比較して再検討。

### 推奨候補の動作と未決の境界

1. 同じ Runner に対して、書込み中の演出または逆再生と、これから反映したい置換可能な表示一件を区別する。受付時に対象・完了先を記録してから外部の取消や演出を呼ぶ。同期で再入できるので、戻った後は持ち主を読み直す。
2. A の終了を確認してから逆再生 R1 を一度だけ開始する。R1 を実行中として登録してから外部へ渡す。途中で C が来たら未実行 B が置換できる条件を確認する。R1 を二度開始せず、R1 の書込み終了後に C を始める。新しい C の終了を R1 の完了条件にしない。
3. [BehaviorRunner.cs L77–105](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/BehaviorRunner.cs#L77-L105) は各 Run の完了を返す。置換された未実行 B の待ちも一回解決する。置換は現行の世代違いの正常復帰を基準とし、呼び手の取消や演出失敗と分ける。A と B の一部がサービス実行を表す場合は、そもそも捨てられる表示として扱わない。[TransitionBinder.cs L48–55](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/TransitionBinder.cs#L48-L55) の Forget 利用例だけから全呼出しが待たないと仮定しない。
4. 有効な最後の要求が C の場合、C の終了後は C の値が見え、遷移中の印が落ち、次の D が動く。旧い取消の catch から C に対して Snap しない。外部取消と Dispose の有効な Snap、Restart のフォールバック、FromCurrent の起点は維持。Dispose は受付を閉じ、購読者が false を観測できるようにする。
5. **実装前に詰める点。** 逆再生中に C が待っている状態で Dispose または外部取消された時、誰の payload と Behavior が最後の安定値を表すかを既存の規約と対照試験で決める。共有 context を演出中に次の要求で上書きしない。「最後に開始したもの」と「最後に受け取った安定値」の取り違えを独立に試す。公開済みの収束条件を弱めるなら、この局所案の範囲を超える。

**保証の限界。** 取消を無視しても有限で書き終える演出は待てる。完了を返した後にも独自の処理で要素を触る演出、永久に戻らない演出、同期 Dispose 後に古い要素へ書く演出について、世代番号や時間制限だけでは進行と表示の両方を保証できない。既存の標準 Behavior と合成が「完了後に書かず、終了時に書込みを停止できる」ことを確認する。再利用前の隔離が必要なら別計画へ送る。ここで利用者に新しい義務を追加したことにはしない。

## 5. 他のモジュールで何を借りるか

| 対象 | 今回使う考え方 | 見送るものと理由 |
|---|---|---|
| Service・遷移（F01・02） | 渡す直前に公開中か、祖先待ち後に同じ行き先が有効かを照合。既決結果と現在の可用性を分ける | 履歴や全待ち手を Kernel に移さない。サービスは Ready 前にも正当に公開される |
| Update（[F03](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f03)・[F04](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f04)） | 処理中の未開始行も所属に含める。失敗した登録だけ外し、安定時に残りの再評価を許す | [UPDATER_CURRENT_SPEC.md L151–170](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/docs/updater/UPDATER_CURRENT_SPEC.md#L151-L170) は層単位の順序を持つ。全再入を翌フレームへ回す方式は新しい層や入れ子の契約を変える |
| Asset・起動（F05・06・17） | 起動回と発行者を照合。個別の取得を一度返す。[AssetManagement.PendingAssets.cs L93–156](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.PendingAssets.cs#L93-L156) の全件確定後の通知は既存の好例 | 最後の要求だけを残せない。前の取得が正当に利用中なら別の消費者の権利がある。GO の破棄通知の有無は順序モデルだけで判定できない |
| Camera・Player（F07〜10） | 取得と登録の区別、解除の一回性、通知失敗時の本人だけの回収 | 同じオブジェクトへの再登録や別 View をまとめない。物理解放の再試行で全 hook を再生しない |
| VFX・Telemetry（F12・13） | 記録失敗と回収を分け、外部コードを呼ぶ前に対象を確定。自己解除中も残りを処理 | UI のように最後の一件だけを残すと、先頭の資源や後続の Flush を失う |
| 進捗・Context・入力・文書（F14〜16、F18・19） | 公開段、操作権、通知先の寿命を明示。受理の規則と現在の利用可否を別に試す | 文書の不整合には状態機械を足さない。入力の障害復帰はメニューの所有者の範囲に置く |

## 6. 小さく確かめて打ち切る条件

**最初の提案は、製品側に共通部品を追加せずに試験の考え方を借りること。** 実施する場合も各担当の試験へ分ける。この検討では未実施。

| 検証の場所 | 比較する操作 | 観測と失敗条件 |
|---|---|---|
| EditMode・UI | [ManualBehavior.cs L88–93](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UISystem/TestDoubles/ManualBehavior.cs#L88-L93) の同期逆再生と、手動で保留できる逆再生を比較。A → B → R1 保留 → C。もし R2 が起動すれば先に完了し、R1 は最後に旧値を書いて戻る | R2 起動を待つこと自体を条件にしない。C の表示と該当する保持値、全待ちの決着、遷移中の印が最終的に false、D の再開を確認。書かない R1 でもフラグ残留を検出 |
| EditMode・終了 | R1 の失敗、外部取消、Dispose、同期完了中の再入を分ける | 旧要求の Snap で現行値を消さない。生きた要求の外部取消・破棄時の終端処理を失わない。[BehaviorRunnerConvergenceTests.cs L42–85](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UISystem/BehaviorRunnerConvergenceTests.cs#L42-L85) と比較 |
| Game の ViewModel と実パネル | 子 A から B への直行と、A から親へ戻り B を開く操作を比較 | 最後は両方とも B。直行なら途中の Returned はゼロ、親に戻った場合だけ一回。実入力が背面に通らないことはパネルで別途観測 |
| EditMode・登録 | 同じ層の未開始 B への二重登録、解除、解除再登録、順序変更後の Start 失敗。異なる層も対照 | 回数、対象 ID、次の安定フレームの生存を比較。純粋な判定だけ共有できる場合は Offline 化を検討 |
| EditMode・サービスと遷移 | 同期閉鎖を二人の受領の間と両者の後に置く。子撤去を親 Ready の前と到着後に置く | 同じ最終空状態でも、初回に渡った参照と確定した履歴が違えば区別する。正常な先行成功を取り消さない |

取り得る順序を総当たりする前に、完了、取消、閉鎖、再入が **同じ所有物を変更する境目** を一つ選ぶ。合法な前後二通りを作り、同じでよい観測と違うべき観測を別々に書く。局所修正で反例と対照を両立し、既存の順序・コストを保てればそこで終了する。複数の相手が同時に閉じ、局所判断どうしが矛盾する具体例が残った時だけ、独立した中核を検討し直す。

**レビューで決める範囲**　表示の収束、受理した操作の回数、登録した資源の寿命を別の条件で見る方針と、F11 の比較例を個別計画へ渡す価値。汎用 Kernel、共通 Runner 基底、新しい公開ポリシー、UI-SP-3 の設計採用をまとめて承認する提案ではない。
