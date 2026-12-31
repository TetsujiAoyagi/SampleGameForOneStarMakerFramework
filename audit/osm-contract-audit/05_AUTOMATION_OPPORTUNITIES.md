# 05　機械検査と API による再発防止

[概要](00_SUMMARY.md) · [テスト案](04_TEST_GAPS.md) · [着手順](07_RECOMMENDED_BACKLOG.md)

最初に投資するのは **既存の試験に、失敗した本人と次の利用者を調べる判定を足すこと**。F04、F12 では既に故障を作れる。F01〜F03 は既存の gate と同期コールバックを組み合わせればよい。状態遷移を正規表現で再実装する価値は低い。

## 現在の分担

- [contract-audit.ps1 L14–27](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/tools/contract-audit.ps1#L14-L27) の 1〜3 は差分の nullable、record、テストの実時間待ち。4 は [contract-audit.ps1 L341–375](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/tools/contract-audit.ps1#L341-L375) で読み取れた先頭 14 項目の名前・数値・順を検査し、末尾追加を警告する。数値比較を使う側の意味や状態の到達性までは見ない。
- 5 は [contract-audit.ps1 L168–204](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/tools/contract-audit.ps1#L168-L204) の assembly 所属と Editor 依存、6 は GetInstanceID、7 はログ実装型の露出の警告。[contract-audit.ps1 L291–329](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/tools/contract-audit.ps1#L291-L329) の 7 は単一行と特定の adapter 除外に依存し、別名や複数行の公開シグネチャに限界がある。8 は適用 task の証拠、9 は path、10 は特定 Build assembly の friend、11 は core への VCS 混入を対象とする（[contract-audit.ps1 L484–499](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/tools/contract-audit.ps1#L484-L499) [contract-audit.ps1 L563–566](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/tools/contract-audit.ps1#L563-L566)）。
- [contract-audit.ps1 L56–59](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/tools/contract-audit.ps1#L56-L59) は偽 null を別の検査に分ける。[README.md L1–16](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/tools/UnityNullAnalyzer/README.md#L1-L16) の OSMFN001 は条件付きアクセス、002 は null 合体と代入、003 は直接の null パターンと否定、004 は null 定数との Object.ReferenceEquals。[SourceScope.cs L11–42](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/tools/UnityNullAnalyzer/SourceScope.cs#L11-L42) [FakeNullAnalyzer.cs L63–80](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/tools/UnityNullAnalyzer/FakeNullAnalyzer.cs#L63-L80) [FakeNullAnalyzer.cs L147–154](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/tools/UnityNullAnalyzer/FakeNullAnalyzer.cs#L147-L154) [UnityObjectType.cs L30–57](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/tools/UnityNullAnalyzer/UnityObjectType.cs#L30-L57) の通りソース範囲と静的型が必要。interface に変換済みの値、登録先との二重の寿命、通知の順序は検出範囲外。
- 具体例として [AbstractApplicationInitializer.cs L1160–1164](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs#L1160-L1164) の `handle.Value ?? throw` と [SceneResourceMap.cs L9–13](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneResourceMap.cs#L9-L13) は OSMFN002 の照合候補。[AssetManagement.cs L573–576](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.cs#L573-L576) [AddressableBackend.cs L122–124](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Internal/AddressableBackend.cs#L122-L124) に Unity 比較がある。規約の点検対象と、偽 null の通過を立証した不具合を分けた。診断は未実行。F08 側の `!= null` は規約に沿っており、解放の条件に使ったことが問題候補となる。

## 推奨単位

費用は相対値。低は既存 fixture・検査への追加、中はテスト用の差替えやモジュール内の境界追加、高は新しい意味解析、実環境・複数構成の維持を含む。導入と維持を別に示す。

| 順 | 仕組み・関連 | 検出または防止すること | 既存との重複・誤検出の抑え方 | 導入 | 維持 |
|---|---|---|---|---|---|
| 1 | EditMode T01〜04、T11 | コールバックの内側で閉鎖、別個体の撤去、未処理行の操作、逆順完了を発火。結果・回数と次の操作を確認 | 同期と遅延の両方を固定。実装が直列化した場合に二重開始を必須としない | 中 | 低 |
| 2 | 既存の障害注入 T12、T13 | 診断の二重失敗と列挙中の自己解除。先頭の返却と終了後の再使用を検査 | 既存の後続保護は残す。static が他ケースから残ると誤判定するので隔離 | 低 | 低 |
| 3 | PlayMode T06、T08、T16、T18 | 偽 null になる瞬間、通知の有無、実 map、パネルの選択を観測 | mock で成功したものを重複して流さず境界を少数指定。アクティブ履歴と破棄反映の区別が必要 | 中 | 中 |
| 4 | Unity の構成別検証 T05、T17 | 連続 Play の起動世代と互換 provider の操作返却 | Director の世代試験や共有要求だけでは不足。パッケージ内部の参照総数は判定に使わず発行元の受け渡しを記録 | 高 | 高 |
| 5 | API 内部の登録 ID と取り消し、F03・F07・F09・F10 | 追加前の所属確認、取得ごとの返却権、例外時にその行だけを戻す。正常終了と再試行を同一の冪等な清掃へ集める | 既存の handle や scope がある所は再利用。同じオブジェクトを複数回使う設計を禁止しない | 中 | 低 |
| 6 | Offline の順序表、F03・F04・F10・F13 | 登録・適用・解除・自己解除・例外の短い操作列で一登録一回、最終件数を照合 | 既存の本体ソースを共有できる箇所に絞る。同じバグの複製を避け期待値は手書きの不変条件にする | 中 | 中 |
| 7 | 契約例の試験 T14、T15 | 作成者の通知先寿命と Context の最初の可読段を記録 | 仕様を決めるまでは観測のみ。文字列検索で hook 名を強制しない | 低 | 低 |
| 8 | contract-audit の asmdef 収集を利用、C01・F19 | 名前と GUID を内部名へ正規化し、Framework → Game、InGame ↔ OutGame、内部循環を検査。図は差分候補を表示 | 5、10、11 の所属検査を再利用。Editor・テスト・外部を区別。条件の両立を判定できない経路は警告 | 中 | 低 |
| 9 | Roslyn のシンボル照合、C23 | 外部可視な引数・戻り・基底・型引数に ZLogger 実装型が出た時に候補表示 | 検査 7 と比較してから置換を判断。adapter、公開型の中の非公開メンバー、標準 ILoggerFactory を除外 | 中 | 中 |
| 10 | 寿命に関する限定的なレビュー抽出、F06〜08・F17 | Bind 生成、After だけにある解除、単体操作発行箇所を変更時に一覧化 | 登録先や責務移譲は関数をまたぐ。自動エラーにすると正常な所有権移譲を多数拾う。まず差分の参考情報に留める | 低 | 中 |

## 適用を避けるもの

1. すべての await 後に同じガードを強制すること。確定済みの取得を取消に変えると、取得だけ残る危険がある。検査対象は外部へ値を書き戻す直前の所有者・世代と、失効時の返却先。
2. すべての ReferenceEquals を禁止すること。対象の生存判定と、どの登録を解除するかの同一性は別の問いである。
3. すべての catch に追加のログを要求すること。F12 ではロガーも例外源。回収が終わったかを観測する方が直接的。
4. UI-SP-3 の行再利用規約を強制すること。C31 は研究結果待ち。Public API の保証が決まる前に静的規則へ固定しない。

新しい検査は初めに対象例・対照例・既存コードに対する差分を同時に記録し、誤検出が区別できるものだけをエラー候補とする。この監査では検査の導入も実行も行っていない。
