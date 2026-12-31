# OSM 横断契約監査に対する修正計画

**最初に直すのは、公開途中で閉じたサービスの引渡し、到着直前に消えた行き先の確定、活性化中の登録の重複。** それぞれ現在の所有者が判断できる最後の地点で防ぐ。物理解放や入力の実機依存は先に成立条件を確認する。19件を一括実装する変更にはしない。

## 0. 位置付け

- type: program
- status: A0 全体計画案、revision 1、未採用。個別スライスの凍結・実装の許可は含まない。
- branch: `plan/osm-contract-fixes`
- implementation base commit: `b1a69bc42ad951b4ab057ea510b261486b9b90b9`（調査と提案の基準）
- implementation head commit: 未固定
- risk: この提案は文書のみ。寿命・並行・公開契約を動かす実装は high を想定し、各スライスで判定する。
- owner: リポジトリ所有者
- created: 2026-12-31
- expires: 2027-03-31 に残件と前提を再確認、または先に方針が置換・完了した時点。実装納期を定めない。
- harvest to: 採用した要件は各スライスの HANDOFF へ、実証後の仕様を Architecture の担当章と Updater 現行仕様へ移す。 引渡しを確認後にこの文書を閉じる。
- 引継ぎ: 次は選んだ項目の計画担当。最新 develop との差と反例の成立を確認して個別の Phase A を開く。 実装・検証の証拠は未生成。対象製品の変更、Unity 実行、全回帰の依頼は含まない。

[監査 #410](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/410) の[固定版の指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md)と[追加試験の入力](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md)を用いる。F と T は同番号。マージ前も読めるように監査の commit を固定した。静的な反例と Unity 上の実測を区別する。

## 1. 進め方と分け方

目的は、利用側が通常の API を組み合わせた時にも、終了済みの個体が初めて渡されたり、同じ登録に二度の実行権が生まれたりしないこと。対象は OSM と SampleGame の既存利用箇所。ゲーム開発者に新しい世代番号、追加の解除手順、独自のフレーム管理を要求しない。

| 着手順 | 独立に進められる作業 | 同時編集・依存 |
|---|---|---|
| 先行 | F01 サービス、F02 遷移、F03 登録を別々に計画。Unity が使える枠では F06 の観測だけ先行 | F01 と F02 は別クラス。F03 の所属の決め方が F04 の前提 |
| 次 | F04 の巻戻し、F07 と F08 の Player 終了、F12 と F13 の故障隔離 | F07 と F08 は同じ PlayerScene なので順に進める。F12 と F13 は独立 |
| 並行候補 | F09、F10、F11、F17。F05 と F16 はまず再現性を調査 | F09 と F10 の主対象は別。UI-SP の進行とはファイル単位で調整 |
| 契約整理 | F14、F15、F18、F19 は説明と利用例が先。F19 はいつでも独立可能 | 説明だけの作業と、外から見える意味を変える作業を別に扱う |

- **実装候補11件**　F01〜04、F07、F09〜13、F17。実装前に同じテストが不具合を検出する観測点と正常対照を確認する。
- **成立条件を調べる4件**　F05・06・08・16。再現不能、未観測、構造的に到達不能を区別する。実体・版・起動設定を記録し、代役だけでの再現を製品の再現に読み替えない。解消済みなら差と反証を記録して閉じる。
- **仕様と例の4件**　F14 の現行挙動には設計判断がある。F15・18・19 は文書の不整合。ここで公開 API の意味を追加しない。
- [棄却済みの候補](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/06_REJECTED_FINDINGS.md) は新しい根拠が出た時だけ再開する。SceneKernel の他領域への適用、全 API の改訂、監査ツールの新設を前提にしない。

## 2. 最初の四つの修正

### [F01](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f01)　未決の待ち手に公開終了を反映する

**責任は SceneInstance。** [SceneLifetime.cs L197–235](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneLifetime.cs#L197-L235) では配信中に列を退避する。最初の待ち手の継続が Director を同期閉鎖すると、終了側が残りの待ち手を見られない。

- 各待ち手を完了させる直前に、その個体の `IsServicePublished` を再評価する。公開を終えたら残りには null を渡し、既存の `WaitServiceCore` で利用不可へ変換する。ループを打ち切って未完了者を残さない。既に成功した結果、型不一致、当人の取消の扱いは保つ。
- [SceneLifetime.cs L71–97](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneLifetime.cs#L71-L97) の通り公開開始は Ready より早いため、ここで `IsAvailable` を使うと正当な待ちまで落とす。提案では通常 Remove でも閉じ始めた後の未配信者は利用不可。全員を一括で成功扱いする解釈との違いを [ISceneInstance.cs L56–65](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/ISceneInstance.cs#L56-L65) に反映する。
- **合格条件**　[T01](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t01)。W1 の継続に入った時、W2 は未決。同期 Dispose 後に W2 だけ利用不可、W1 は成功のまま、Dispose は一回。通常 Remove、先行取消、両待ち完了後の閉鎖を対照にする。既存の SceneBoundChildTests と SceneEffectReentryTests を入口にする。

### [F02](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f02)　履歴の確定直前に到着した個体を確認する

**責任は SceneTransitions。** [SceneTransitions.cs L280–331](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Transitions/SceneTransitions.cs#L280-L331) の祖先待ちが成功した直後、履歴を書き込む前に、最初の Outcome が指した同じ個体の `IsAvailable` を読む。Director の通常稼働中に失効していれば `Failed / AddTo`、例外なし。過去の ToOutcome は Ready のまま保持する。

- 名前から同名の後継を引き直さない。祖先失敗時の元の例外、履歴消去時の版の扱い、既存の Director 閉鎖時の特例、確定後の Hide 失敗は変えない。履歴を一度変えてから戻す方式は、通知中に見える誤りを残す。
- **合格条件**　[T02](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t02)。親に独立需要を持たせ Stabled を保留し、OnDemand 子の Ready → 個体指定撤去 → 親の Ready の順にする。同名再入も別に試す。Switch は積まず GoBack は取り除かず、Hide 一回、終了時に Busy は解除。成功対照、祖先失敗、[SceneTransitionsTests.cs L915–939](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneTransitionsTests.cs#L915-L939) の同期閉鎖も維持する。Kernel 内部の参照は不要。

### [F03](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f03)　開始待ちの所属を途切れさせない

**責任は UpdateLayer。** [UpdateLayer.cs L61–141](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Layers/UpdateLayer.cs#L61-L141) の pending から開始用配列へ移す時に未処理行を所属の検査対象に残す。処理中の各回の未開始部分を追える形にし、同じ handle を active へ二度入れない。調べるのは通常の Tick ではなく登録・解除・開始の時点。

- 外側と入れ子の処理中の行を区別する。未開始の B を解除したらその行は開始も例外時の復元もしない。再登録があれば旧行と別に管理する。既に active の行の解除取消と順序変更は維持する。
- **合格条件**　[T03](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t03)。A.Start 内で同じ層の未開始 B を再登録すると false。二回活性化しても B.Start は通算一回、各 Tick は一フレーム一回。解除のみなら B はゼロ。解除後の再登録、別層への追加、明示的な入れ子を [UPDATER_CURRENT_SPEC.md L151–170](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/docs/updater/UPDATER_CURRENT_SPEC.md#L151-L170) と UpdateCoordinatorLayerScanTests に照合する。全層の開始を一律に次フレームに送る変更は除く。

### [F04](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f04)　Start が失敗しても成功済みの行と次の開始機会を残す

**責任は三か所に分かれる。** 例外を呼び出し元へ返す契約は維持する。[UpdateLayer.cs L139–163](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Layers/UpdateLayer.cs#L139-L163) の末尾削除と [UpdateSystemHost.cs L60–106](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UpdateSystem/Hosting/UpdateSystemHost.cs#L60-L106) の要求消費を一緒に見る。

1. Layer は失敗した登録を正確に外し、失敗行の保留解除を整え、未処理かつ有効な残りを戻す。末尾の位置も旧い sequence 番号だけも信用しない。
2. Coordinator は当該層の復元後、[UpdateCoordinator.cs L434–457](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/World/UpdateCoordinator.cs#L434-L457) の他層と native の所属検査を経て管理専用の孤立 handle を回収する。外部から渡された registry を Layer が独断で消さない。native まで外す UnregisterElement の流用を避ける。
3. Host は失敗後の次の安全な機会に全層を再評価できるようにする。後続の層だけに B がいる場合も対象。再入で立った Explicit を保ち、必要なら None から Reevaluate へ戻す。元の例外、失敗の計測、Scene 遷移中の抑止は保つ。失敗した A 自身を自動再試行しない。

**追加で確認した順序**　X（順序0）が成功し、A（10）の Start が自分を解除して順序 −1 で再登録すると、[UpdateLayer.cs L305–320](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Layers/UpdateLayer.cs#L305-L320) で順番が A、X になる。続けて A が投げると従来の末尾削除は X を消す。入れ子なしでも成立する。同じ原因として F04 に含める。

**合格条件**　[T04](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t04)。外部から再登録しない次の安定フレームで B が一度開始し、管理専用 A の handle が消える。並べ替え例では X だけが Tick される。入れ子成功行・native 共有・失敗のみで未処理なしの対照も置く。[SceneUpdateActivationGateTests.cs L409–453](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneUpdateActivationGateTests.cs#L409-L453) は失敗計測を直接見ているが、次に新規登録を起こすので無刺激の復帰は追加する。

## 3. 実機で成立を確かめてから判断する四件

| 指摘・入口 | 先に観測する境界 | 再現時の最小案と終了条件 |
|---|---|---|
| [F06](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f06)・[T06](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t06)　Content の Bind | [AssetManagement.ContentDirectory.cs L270–289](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.ContentDirectory.cs#L270-L289)。未活性のまま破棄、活性化後に破棄、無効化のみを比較。親の非活性により hierarchy 上で無効な場合も含む。通知直呼び・全体 Shutdown 前に記録 | 台帳で通知が来ない可能性のある GO だけを追い、主スレッドで破棄を確認。列挙と返却を分離して既存の所有者単位の回収へ渡す。通常通知と競合しても取得ごとに一回、無効化だけならゼロ。最後の取得を返せば Close が成功。全 GO の常時走査と強制活性化は避ける |
| [F08](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f08)・[T08](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t08)　親と Player | [PlayerScene.cs L100–145](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.cs#L100-L145)。飛行開始後、親を残して子だけを通常撤去。実体消滅、登録解除、親の位置読出しの順を記録 | 登録した interface の参照を保持し、終了の印を立て継続を止めた後、実体消失前に同じ登録だけを外す。Dispose と冪等に共有。閉鎖後の遅い登録を抑え、親の Flight、Focus が空になり、子の再入後に更新が続く。偽 null を理由に解除を飛ばさない |
| [F05](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f05)・[T05](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t05)　起動時 Map | [AbstractApplicationInitializer.cs L404–428](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs#L404-L428)。互換経路の A を止めて B の Before 後に A の成功を返す。代役と Domain Reload 無効の連続 Play を区別 | 起動時の CTS と管理を捕捉し、取得開始・公開直前に同一回を照合。Map の handle は移譲までローカルに保つ。取消先着なら未取得、確定後の失効なら発行元に一回返す。B の field、サービス、派生 hook に A が一切届かない。登録解除済み Directory の返却は別の調査 |
| [F16](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f16)・[T16](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t16)　メニュー終了 | [InGameMenuInput.cs L226–259](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/InGameMenuInput.cs#L226-L259)。Player へ戻す時だけ Apply が投げる代役と、実 map での発生可否を区別。成功後と親終了も試す | Game 側で復元失敗の対象を保持し、入力の成功に依存しない次の更新から同一の生きた組に限り一度再選択。再失敗は中立を保ち記録。飛行・カーソルは二重に戻さず、親終了と別の開き手で破棄。押し直すまで開かない |

F06 では破棄後の GO が読めるかと、元の prefab の取得を返せるかを切り分ける。[UnityContentDirectoryBackend.cs L104–118](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/UnityContentDirectoryBackend.cs#L104-L118) と [AddressableBackend.cs L90–100](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Internal/AddressableBackend.cs#L90-L100) は返却条件が違う。実装案を共通化する前に、実際の token 返却先を確認する。Close 前にも未回収分を調べるが、ゲーム継続中の累積を Close だけで解決したとは扱わない。

## 4. 失敗時の所有権と UI 表示の修正

| 指摘 | 変更の中心と守る契約 | 確認する反例、正常対照、止める条件 |
|---|---|---|
| [F07](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f07)・[T07](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t07) | PlayerScene が camera の Pop と managed 実体の返却を一つの冪等な処理にし、After と Dispose で共有。先に field を切り離し片方の失敗でも他方の回収に進む | 物理 unload の一回失敗 → RetryRelease 成功 → 同名再入。stack 深さ、勝者、managed 数が戻る。通常成功・同期終了・host 終了済みを対照にする。Kernel で After を再実行しない |
| [F12](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f12)・[T12](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t12) | [VfxHandle.cs L378–394](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Vfx/Implements/VfxHandle.cs#L378-L394) と [VfxSystem.cs L616–647](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Vfx/Implements/VfxSystem.cs#L616-L647) で失敗の記録と回収を独立させる。診断を非送出にし、対象の返却と一括回収が必ず走るようにする | 既存の ThrowOnceLogger で照会＋記録、購読解除＋記録の二重失敗。先頭と後続の Destroy が各一回。再 Dispose 後ゼロ。ログの失敗で backend を再実行しない |
| [F13](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f13)・[T13](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t13) | [AppTelemetry.cs L508–535](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/Telemetry/AppTelemetry.cs#L508-L535)。登録集合を lock 内で切り離し、外で元の各 sink を一度だけ flush。alert の初期化を保証。途中追加は現在の対象に入れず次の登録として扱う案 | 自己解除・追加・単発例外・再 Shutdown を分ける。旧 B の flush 一回、次の Write は旧登録に届かない。追加時の仕様が決まらなければ公開動作を変える前に止める。勝手に sink を Dispose しない |
| [F09](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f09)・[T09](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t09) | 所有 View を副作用の前に照合。[CameraStack.cs L74–105](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Stacking/CameraStack.cs#L74-L105) の通知で失敗した時はその追加 ID のみ取り消し、現存する勝者を再計算。backend の反映と旧 blend の扱いを分ける | 実 backend の不一致では深さ・勝者・blend が不変。通知中に別 Push が成功した場合はその行を残す。外部購読者が既に起こした任意の副作用の巻戻しは対象外。backend 自体も再同期を拒む場合は別扱い |
| [F10](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f10)・[T10](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t10) | [CameraModifierStack.cs L25–67](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/CameraSystem/Modifiers/CameraModifierStack.cs#L25-L67) でオブジェクトと登録を区別。handle は登録単位を指す。自己解除と false を同じ失効として扱い、走査中の削除は後続を飛ばさない | 自動終了後に同じ M を再登録して旧 handle を破棄しても現行 M は動く。自己解除＋false の直後に N が一度動く。追加行を当回から適用するかは既存の走査と比較。定常フレームでの割当を増やさない |
| [F11](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f11)・[T11](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t11) | [BehaviorRunner.cs L169–246](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/BehaviorRunner.cs#L169-L246)。逆再生も一人の書き手として管理。実行中 A、逆再生中に未実行の B を C が置換する時、A の逆再生を二重に始めない。対象は同一 Runner 内の置換可能な表示に限定 | 旧逆再生を最後に解放。全待ちが契約どおりに決着し、表示と安定値は C、遷移中フラグは false、次の D は動く。取消・例外・Dispose も対照。表示の全フレーム一致、操作の間引き、非協力で永久に書き続ける表示の強制停止を求めない |
| [F17](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f17)・[T17](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t17) | [AddressableBackend.cs L20–39](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Internal/AddressableBackend.cs#L20-L39)。単体の非同期・同期それぞれで操作発行から成功 wrapper への移譲までを囲う。移譲前の操作失敗で有効なら一回返し、元の失敗を保持 | 発行後失敗、発行前 throw、再試行、全待ち取消後の成功、成功の通常返却を比較。待ち手数と操作数を分ける。取消時に共有操作を先に返さず、共通 AwaitHandle や自動解放される別操作を変えない |

## 5. 変更しない挙動を決めてから説明を揃える

| 指摘 | 先に採る案 | 意味を変える場合だけ再計画すること |
|---|---|---|
| [F14](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f14)・[T14](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t14) | 途中通知は作成者に属し、要求を撤回した後も個体の生成が続く間は通知先を維持し、同期 Report の例外は段失敗になると明記。作成者撤回後の Completed はゼロ | 撤回後の途中通知停止を別の API 判断にする。採用時は B の需要だけ残る時に A へ届かず B が Ready。合流者への通知先の付替えはしない |
| [F15](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f15)・[T15](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t15) | [SceneStageRunner.cs L219–243](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneStageRunner.cs#L219-L243) の順に合わせ、SceneBase の XML と §05 の例を Loaded での読取りに揃える。StageId 3、既定 1 を区別 | PreLoad への前倒しは既存の消費や失敗時の扱いを変える。新規・合流・自動生成の条件が必要になった時に別件化 |
| [F18](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f18)・[T18](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t18) | §06 でポインタ遮断、初期 focus の要求、継続キーの権限を分ける。UI-SP-2 の背面無効化は Game が維持 | Framework が全入力を保証するなら、逆順入場、実パネルの決定・Tab、親の元の無効状態、読み上げを実証してから判断 |
| [F19](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f19)・[T19](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md#t19) | Assets README で観測器本体とそのテストを別記。テストだけが Runtime を参照することを名前・GUID の両方で確認 | 図に合わせて製品の依存や asmdef を変更しない。型探索と静的な辺は別に示す |

## 6. 次のセッションへの渡し方

1. **一つの問いを選ぶ。** 初手の推奨は F01。「最初の受信者が同期閉鎖しても、後続が破棄後に初めて成功しないか」。同じサービスを返す正常系と通常 Remove の仕様も一緒に固定する。他の指摘の採否を先行条件にしない。
2. **差分を確認する。** 監査版以降の対象型、既存テスト、公開仕様を読み直す。[#407](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/407) の Host 分割、[#358](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/358) の取得・返却、[#404](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/404) の依存整理、[#387](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/387) と UI 研究は着手時に状態を確認する。変更理由が重なれば一方へ集約し、ファイル名だけの重なりで依存を作らない。
3. **個別の Phase A を用意する。** F と T を一組にして、元の挙動を崩せる操作、対照、変えない契約、担当型、試験名、検証手段を記す。公開 API、通常時のコスト、所有者を変える必要が判明したらその項目で止める。無関係な仕組みを増やさない。
4. **実装に先立ってテストの検出力を確認する。** 後続要素や最後の画面だけを見る試験を避け、故障した本人、次の利用者、二回目の終了を観測。同期と保留を明示的なシグナルで切り替え、実時間待ちを入れない。純粋部の試験は既存ソースを共有できる場合だけ Offline 候補。実体破棄、ネイティブ、フォーカスは Unity で扱う。
5. **終了条件。** 当該反例の解消または反証、正常対照、次回利用の確認を揃えて項目単位で閉じる。仕様だけを直す場合は実装を変えず説明と例を照合する。各実装の対象テストと判断環境は個別計画で固定する。全回帰を既定にしない。

この文書に対するレビューの焦点は、F01 の未配信者の扱い、F03 と F04 の順序、Probable を実証前に修正対象としていないか、UI の表示に操作順の制約を広げていないか。採用は各スライスの実装開始やマージを意味しない。
