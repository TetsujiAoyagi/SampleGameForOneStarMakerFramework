# UI System 実証スパイク 計画 2（階層）: 画面から画面へ進む、戻る、まとめて閉じる

## 0. メタデータ

- type: `research`（スパイクの計画と、その結果の記録。**実装キューではない。** Phase C / C' の欄は持たない）
- status: 下書き。計画 1 の結果で改稿してから着手する（§5）。問いは初稿の時点の見込みで、判定の規則はまだ書いていない。
- 親: [地図](UI_SYSTEM_SPIKE_PROGRAM.md)（分け方、題材、仮説、全体の構成の候補、共通の規則）。事実の根拠は [調査記録](UI_SYSTEM_SPIKE_INVENTORY.md)。本文の「地図 §n」「調査記録 §n」は、この 2 つの節を指す。「計画 n §m」は、地図 §0 の表に在る各計画の文書の節を指す。
- 略記: path の略記（`SG/`、`T/` など）と、証拠の印（〔確認〕〔調査〕〔推論〕）の意味は、調査記録 §2.1 に在る。
- スライス: UI-SP-2
- 先行: 計画 1（Scene を足す手順、開いた側の形）。計画 3 とは互いに依存しない（地図 §2.3）。
- branch: 計画は `claude/trusting-dirac-rlxouq`。実行は統合 branch（地図 §6.1）。
- 調査の base: `c5bed560`（`develop` の head、2026-12-30）
- risk: `research`
- owner: root。created: 2026-12-30。expires: 2027-03-31、または結果を owner が受け取った時点
- harvest to: 結果は、地図 §7.1 の答えの材料と、地図 §7.4（Navigation の決め方）の入力になる。確定した規約は Architecture の 06 章・05 章へ（地図 §0）。その後に本書を `git rm` する。
- 文書にモデル・製品の担当割当を書かない。
- 引継ぎ票:
  - 次の Phase・役割: HC-1 で owner がこの計画へ進むと決めた後、実行の担当が §5 の改稿を行う。
  - 必要な権限: Unity Editor に届く環境。
  - 停止規則: 改稿で書く停止条件と、地図 §6.3 の G-1〜G-9。
  - 引き渡さないもの: 着手。汎用の Navigation を作る許可。Framework を変える許可。

## 1. この計画が答える事

- **答える判断:** (1) 画面の遷移（進む、戻る、切り替える、全体を閉じる）は、Scene の親子と規約で足りるか。独立した Navigation の概念が Framework に要るか。(2) どの単位を Scene にし、どの単位を View の中の要素にするか。
- **目的:** 根から子メニューへ進む、戻る、切り替える、全体を閉じる、を作り、Navigation の責務を Scene の親子でどこまで表せるかを見る。
- **仮説（地図 §4）:** H-1、H-2、H-5（親メニュー）、H-10（場面 3、4、5）、H-11（メニューの追加、遷移先の変更）。
- **依頼の対応:** 3.2（階層のあるメニュー）、5.1（Scene と UI の寿命）、5.2（Navigation）、5.6 の場面 3・4・5、依頼 §6 の「メニューを足す」「遷移先を変える」。
- **作る物:** 地図 §5.2 の構成のうち、ItemMenu（枠だけ）、EquipmentMenu（Scene の形）、StatusMenu（panel の形）。詳細の画面は計画 4 が作る。
- **この計画だけで残る物:** Scene の形と panel の形の、手数と振る舞いの比較。Game が書いた guard、復元、「覆われている」の管理の数（地図 §7.4 の判断の材料）。

## 2. 論点と代替案: Navigation

**状態の区別（依頼 5.2）と、今ある読み口。**

| 状態 | 今ある読み口 | 無い物 |
|---|---|---|
| 存在している | 個体が生きている（`IScenes.Find`、`ISceneInstance.WhenEnded`） | — |
| 表示されている | `UICommon` に登録されている（`GetUIView`）。隠す口が無いので、Framework の上では「存在 = 表示」になる | 隠している状態 |
| 操作できる | 個体の `IsAvailable`（Ready に達していて、閉じ始めていない）まで | 一番上に居るか、focus を持っているか |
| 遷移中 | 個体の `HasReachedReady`・`IsClosing`、Runner の `IsTransitioning`、`Transitions.IsBusy`（`Switch` と `GoBack` だけ） | 素の `Add` / `Remove` をまたぐ、1 つの「遷移中」の印 |
| 戻り先 | 重ねる形では親（`ISceneInstance.Parent`）。置換の形では `History`（Director に 1 本） | メニューの中だけの履歴 |
| 破棄予定 | `IsClosing` | — |

```mermaid
stateDiagram-v2
    state "開いている途中" as Opening
    state "操作できる" as Active
    state "覆われている（子が上に居る）" as Covered
    state "閉じている途中" as Closing
    [*] --> Opening: AddChild
    Opening --> Active: ViewIn が済み Stable
    Active --> Covered: 子を開いた
    Covered --> Active: 子が終わった
    Active --> Closing: Remove
    Covered --> Closing: 自分か祖先の Remove
    Opening --> Closing: Remove
    Closing --> [*]: 終わった
```

「覆われている」は、Framework に読み口が無い状態である。Game が自分で持つ事になる。

**作り方の代替案。**

| | NV-1: 重ねる（出発点） | NV-2: 置き換える | NV-3: View の中の stack |
|---|---|---|---|
| 口 | `AddChild` / `Remove(Self)` | `Transitions.Switch` / `GoBack` | Game の code（FE-3 の向き） |
| 進む・戻る | 子を開く・子が自分を閉じる。親は生きたまま | 前の画面を外して次を出す。戻るは名前への復帰で、状態は戻らない | panel の表示の切り替え |
| 全体を閉じる | 根の `Remove` 1 回 | 根の `Remove` 1 回 | 根の `Remove` 1 回 |
| 履歴 | 木そのもの（持たない） | Director に 1 本、最大 8 件。**アプリの遷移（Title → Home → InGame）と共有になる** | Game が持つ |
| 重なった要求 | 調停が無い。Game が落とす | `Rejected(Busy)` | Game が落とす |
| 状態の復元 | 親が生きているので残る | Game が保存して戻す | 残る |
| 見込み | 依頼 3.2 と 3.5 に合う | メニューの中の遷移には合わない見込み（履歴の共有と、状態が消える事）。UI-SP-2 が読みを 1 回確かめて、記録する | S-C の panel の部分で使う |

**責務の置き場（出発点）。**

| 責務 | 出発点 | 比べる相手 |
|---|---|---|
| Open / Close（根） | InGame の側が `AddChild`。根が `Remove(Self)` | — |
| Push（進む） | 親の Scene が `AddChild(Self, 子)` | 根が全部を開く形。`AddChild` は直接の子しか受けないので、木を平らにする事になり、詳細の寿命が一覧に結ばれなくなる |
| Pop / Back | 子が `Remove(Self)`（ConfirmDialog と同じ） | 親が `Remove(子)` |
| CloseAll | 根の service（例: `CloseMenu()`）を、子が祖先からたどって呼ぶ | 子が根の個体を直接 `Remove` する |
| 遷移の履歴 | 持たない（木が履歴） | 根が list を持つ |
| 選択の復元、focus | 各 View が「最後に focus した要素」を覚え、子の `WhenEnded` で戻す。回避の code として数える（N-4） | Framework が退場の時に戻す |
| 入力の排他 | ゲームと UI の間は開いた側。UI の上下は Blocker（pointer）と Game（focus） | `InputManager` の map の切替（計画 1 §2） |
| 遷移中の要求 | 各 Scene が handler の入口で落とす（`IsAvailable` と、自分が出した子の要求が進行中かどうか） | 根の 1 か所が落とす |

**汎用の Navigation System を作る事は、このスパイクでは決めない。** NV-1 で作り、Game が書いた guard・復元・「覆われている」の管理が、何か所に、どれだけ同じ形で現れたかを数える。独立した Navigation の概念が要るかどうかは、その数から UI-SP-6 が判断する（基準は 地図 §7.4）。

## 3. スライス UI-SP-2 階層のあるメニューの遷移

- **目的:** 根から子メニューへ進む、戻る、切り替える、全体を閉じる、を作り、Navigation の責務を Scene の親子でどこまで表せるかを見る。
- **検証仮説:** H-1、H-2、H-5（親メニュー）、H-10（場面 3、4、5）、H-11（メニューの追加、遷移先の変更）。
- **問い:**
  1. 子メニュー 3 つ（Scene の形 2 つ、panel の形 1 つ）へ進み、戻れるか。
  2. 子が開いている間、親は見えるか、pointer で押せるか（調査記録 §2.2 の推論の確認）。tab 型は作れるか。
  3. keyboard の focus は、親メニューや HUD へ移るか。
  4. 戻った時に、根の選択を元の項目へ戻せるか。Game は何を書いたか。
  5. 同じ階層の切り替えを、どの順で書く事になるか。
  6. 子から、メニュー全体を閉じられるか。
  7. 遷移中に戻る、決定の連打、同時の要求で、最終状態は期待どおりか。guard を何か所に書いたか。
  8. 子メニューの Slide を、3 つの作り方（USS の transition、既存の Fade で代える、Library への追加の試作）で作った時の手数と見た目。
  9. `Switch` と `GoBack` をメニューの中で使うと何が起きるか（履歴の共有）。読みと小さな test だけで答える。
- **実装範囲:** ItemMenu（枠だけ。list は UI-SP-3a）、EquipmentMenu（Scene）、StatusMenu（panel）、根の項目の list、「戻る」の入力、遷移中の要求を落とす判定、選択の復元。
- **対象外:** list、詳細、汎用の Navigation、履歴の仕組み。
- **先行依存:** UI-SP-1。
- **変更対象候補:** `InGameMenu/` の下の子の folder。SceneGraph と生成物。factory。根の Scene・View・ViewModel。
- **Framework 変更の必要性:** 無い見込み。出うる不足は N-2、N-3、N-4、N-8、N-11。どれも回避を先に作り、台帳に書く。Slide の試作だけは、Framework の Library に file を 1 つ足す形になる（統合 branch の上だけ。地図 §2.5 の既定）。
- **完了条件:** 問い 1〜9 に判定と証拠が在る。手数の表（メニューの追加 3 回、遷移先の変更 1 回）。「覆われている」と「遷移中」を Game が持った場所の数。
- **自動テスト:** Navigation の状態の遷移（進む → 戻る → 切り替える → 全体を閉じる）を Scene の木の test で。親子の終了の順。多重の Open / Close。遷移中の要求を落とす判定の単体。根の ViewModel（選択の保持）。
- **Unity Editor 上での確認事項:** keyboard と mouse で全部の道を通る。focus の見え方。Slide の 3 案の見え方。
- **人間による確認が必要な事項:** HC-2。
- **想定リスク:** tab 型が作れない。focus が背面へ移る。画面を開くたびのロードの待ちが体感に出る。
- **相対的な作業規模:** 中〜大（メニュー 3 つと、Slide の比較を含む）。
- **次スライスへの引き継ぎ:** 子メニューを足す手順。Navigation の責務の置き場。focus の扱い。Scene の形と panel の形の比較の表。
- **計画を変える条件:** H-2 が不成立（同じ形の code が 2 つ以上の画面に現れた）時は、UI-SP-4 の前に、SampleGame の中で根へ寄せる整理を 1 回だけ試す。Framework に Navigation を作る事はしない。H-1 が不成立（Scene の形が重すぎるか、作れない）時は、ItemDetail を panel の形で作るように UI-SP-4 を変える。tab 型が要ると owner が判断した時は、子メニューを panel の形へ移すかを owner に返す。

## 4. 実行条件と人間の確認

- **環境、test の置き場、限定の run、証拠、記録の確認:** 計画 1 §5 と同じ。規則は地図 §6.4。filter は、改稿の時にこの節に書く。
- **Editor での手順（見込み）:** 根から 3 つの子へ進んで戻る。子の間を切り替える。子から全体を閉じる。進んでいる途中で戻る。決定を連打する。keyboard だけで全部の道を通り、focus の位置を見る。Slide の 3 案を見比べる。

**人間の確認 HC-2（計画の終わり）。** owner が Editor で、全部の道を keyboard と mouse で通る。

| 判断する事 | 材料 | この判断で決まる事 |
|---|---|---|
| 構成の向き（Scene の形と panel の形） | メニューを足した手数の表（3 回）、2 つの形の振る舞いの比較 | 計画 4 の詳細の画面の形。地図 §5 の候補の更新 |
| drill-down で足りるか、tab 型が要るか | 問い 2 の結果、自分の操作 | tab 型が要るなら、子メニューを panel の形へ移すか |
| 画面の遷移の自然さ、focus の違和感、演出の連続性 | 自分の操作、Slide の 3 案 | 演出の作り方の出発点（N-8） |
| Navigation の code の量をどう見るか | guard、復元、「覆われている」の管理を書いた場所の数 | 規約で済ませるか、小さな追加か、独立した概念か（地図 §7.4） |

## 5. 着手の前に改稿する事

- 計画 1 の結果（Scene を足す手順と手数、開いた側の形、入力の route）で、§3 の実装範囲と規模を書き直す。
- 計画 1 で「Scene の形が重い」と出た時は、Scene の形のメニューを 1 つに減らすか（EquipmentMenu を panel の形にする）を書く。
- 計画 3 が先に済んでいる時は、一覧を根の View から ItemMenu の View へ移す作業を実装範囲に足し、移す手数を記録の対象にする。
- 問いごとの判定の規則（成立、不成立、記録する物）、期待する最終状態（場面 3、4、5。地図 §6.5）、停止条件を書く。形は計画 1 §3 に合わせる。
- 書いた物を commit してから、実装を始める（地図 §6.1）。

## 6. 結果

未記入。実行の後に、問いごとの観測と判定、残った事、台帳の行（地図 §6.2）、HC-2 の決定を書く。
