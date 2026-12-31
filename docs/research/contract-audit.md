# 契約の横断監査で見つかった反例

歴史記録（Assessment）。調査とレビューは 2026-12-31。対象は [develop `b1a69bc4`](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/commit/b1a69bc42ad951b4ab057ea510b261486b9b90b9)（[#408](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/408) の統合時点）。現行の契約は [Architecture](../../unity/Assets/Docs/Architecture/) と [UpdateSystem の現状仕様](../updater/UPDATER_CURRENT_SPEC.md) にあります。[研究索引](README.md)

## 問いと方法

[#410](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/410) は、公開契約が、外部コードの割り込み・途中の失敗・利用側の後始末を挟んでも保たれるかを調べた。Framework と SampleGame の 34 契約を code・文書・既存テストで照合し、反例 19 件を残し、23 候補を反証で取り下げた。すべて静読で、Unity の起動・ビルド・テストはしていない。

全文は固定版にある: [概要](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/00_SUMMARY.md) ・ [契約の表](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/01_CONTRACT_MATRIX.md) ・ [指摘と根拠](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md) ・ [検証案](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md) ・ [取り下げた候補](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/06_REJECTED_FINDINGS.md) ・ [調査範囲](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/08_COVERAGE.md)

## 観測

代表的な形は、**外部コードを呼んだ後に、同じ個体や登録がまだ有効かを見直さない**ことである（F01〜F03 など）。この 3 件は並列や高負荷が要らず、1 つの thread の上の順序だけで起きる。

監査後のレビューで、Confirmed の 15 件は書かれた経路が対象版の code と合うことを読み直した。右の列はそのレビューで足した。対象版の `OneStarMaker/Scripts` と `SampleGame`（テストを除く）の呼び出し元を検索した結果で、そこに無い使い方の安全は示さない。

### 静読で経路を確認した 15 件

| ID | 反例 | 対象版の製品 code での引き金 |
| --- | --- | --- |
| [F01](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f01) | 1 人目の `WaitService` の同期継続で Director を閉じると、2 人目が破棄済みの SceneBase を成功として受け取る | 無い。呼び出しは `PlayerScene` の 1 か所で、2 人目の待ち手がいない |
| [F02](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f02) | 遷移先が Ready になり祖先を待つ間に、その遷移先を外しても、遷移が Completed になり履歴に積まれる。§05 の契約に反する | 祖先待ちの間に遷移先を外す呼び出しは見つからない |
| [F03](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f03) | 同じ層の要素の Start から、まだ始まっていない要素を再登録できる。次の活性化から二重に実行される。二重登録を禁じる仕様に反する | Start の中で登録する実装は無い |
| [F04](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f04) | Start が投げた要素が登録表に残り、後ろの要素の起動の要求が失われる | 投げる Start の実装は見つからない。既知の [#332](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/332)・[#333](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/333) と同じ問題 |
| [F07](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f07) | 実体の unload に失敗し `RetryRelease` で成功した時、`PlayerScene` のカメラが返らない。返却が After の hook にしか無い | `PlayerScene` に `RetryRelease` を呼ぶ code は無い |
| [F09](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f09) | 別の View のカメラを Push すると、例外の後に外せない登録が残る | `PlayerScene` は同じ View を使う |
| [F10](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f10) | 自動終了した補正を再登録した後、古いハンドルの Dispose が新しい登録を消す | 補正を足す入口は、毎回新しい補正を作る |
| [F11](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f11) | 非同期の Rewind が重なると、全部終わっても `IsTransitioning` が true のまま残る | Rewind は Title と ConfirmDialog が使う。3 つの Run が重なる操作は未確認 |
| [F12](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f12) | VFX の失敗の記録で logger も投げると、その個体や終了時の回収が飛ぶ | logger が投げる条件は未確認 |
| [F13](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f13) | sink が Flush の中で自分を外すと、終了処理が途中で止まる | 自分を外す Flush の実装は見つからない |
| [F14](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f14) | 撤回した要求の進捗の通知先が投げると、合流した別の要求も失敗する | `Progress` を渡す呼び出しは無い |
| [F15](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f15) | `SceneContext` は PreLoad の hook の後に渡る。§05 と XML の例のとおり `OnPreLoadedImpl` で読むと、値が無く既定値になる | 今の利用者は `OnStabled` で読むので当たらない。例に従う新しい code は当たる |
| [F17](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f17) | Addressables の単体ロードが失敗すると、操作ハンドルを返す経路が無い | 互換経路だけ。通常経路は Content Directory |
| [F18](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f18) | §06 は背面の入力を遮断すると書くが、Blocker が止めるのはポインタだけである | 文書の不整合。キー操作への影響は未実証 |
| [F19](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f19) | TestObservation のテスト側は Runtime を参照するが、`unity/Assets/README.md` は参照しないと書く | 文書の不整合 |

### 実環境の前提が残る 4 件

| ID | 反例 | 先に確かめること |
| --- | --- | --- |
| [F05](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f05) | 前の起動の Map 取得が、次の起動の初期化へ書き戻る | 旧い継続が次の Play で実行されるか。Addressables の互換経路だけ |
| [F06](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f06) | 一度も active にならない生成物を破棄すると、Bind の取得が返らず Close を妨げうる | 実の GameObject と Content session での破棄通知。製品 code に `InstantiateContentAsync` の呼び出しは無い |
| [F08](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f08) | Player だけを外すと、親 Session に破棄済みの飛行モデルが残りうる | 実体の破棄後の親からの読み。Player だけを外す呼び出しは見つからない |
| [F16](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/02_FINDINGS.md#f16) | メニューを閉じる時の入力 map の復元が失敗すると、次にメニューを開けない | native の切替が実際に失敗しうるか |

### 取り下げた主な候補

循環定義、旧世代の終端による新個体の破壊、共有ロードの遅着による別の取得の無効化、dirty の旧世代の適用は、対象版に防御とテストがある。asmdef 20 個・内部の参照 64 本に、逆依存と循環は無かった。asset・reflection・実行時の登録による依存は数えていない。

## レビューで直した読み

- **F04 の範囲。** 監査は、Start の例外でその frame の Update が走らないことを「仕様」として外した。現状仕様にはそう書かれているが、[#333](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/333) は `AGENTS.md` の「1つの `UpdateSystem` の例外で、他のシステムの `Tick` を止めない」に合わないとしている。どちらを取るかは未判断で、[#333](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/333) で扱う。
- **優先順位。** 監査の重大度は成立した時の影響だけを表し、起きやすさを含まない。先頭の F01 には、対象版の製品 code に引き金が無い。レビューの提案は、F15 の文書の修正、同じ層を触る F03 と F04、F02、同じ file の F07 と F08、F06 の実測の順である。
- **互換経路。** F17 と F05 は Addressables の経路だけに出る。通常経路の問題と同じ列に並べず、懸念の記録に留めることを提案する。

## 採否と行き先

| 対象 | 状態（2026-12-31） |
| --- | --- |
| F04 | [#332](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/332)・[#333](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/333) が Open |
| 19 件の修正の順序と終了条件 | 未判断。[計画案](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/f664e141e2152513936cf06f4bfdb58425b13129/docs/handoff/OSM_CONTRACT_FIX_PROGRAM.md)（[#412](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/412)、Draft）が扱う。上の読みは、この版の計画案に入っていない |

## 限界と使い方

全 code の逐行の確認、全ての実行順、発生頻度、実機の挙動は調べていない。Editor の生成・Build・外部ツールの内部は対象外である。修正に使う時は、先に対象の関数の差分を見て、[検証案](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b831446023adf2be9cfe9019832bc1ec140b21f5/audit/osm-contract-audit/04_TEST_GAPS.md) の反例が今も成り立つことを test で確かめる。
