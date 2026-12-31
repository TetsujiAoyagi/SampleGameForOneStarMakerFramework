# UI System 実証スパイク 計画 2（階層）: 画面から画面へ進む、戻る、まとめて閉じる

## 0. メタデータ

- type: `research`（スパイクの計画と、その結果の記録。**実装キューではない。** Phase C / C' の欄は持たない）
- status: 完了（2026-12-31 に owner が着手を承認し、同じ日に HC-2 を決めた。§5、§6.10）。残す code は、この文書と同じ PR で `develop` へ入れる（owner が 2026-12-31 に承認。条件は CI が通る事）。計画 1 の結果で書き直し、この版の commit を run の前の固定とする。
- 親: [地図](UI_SYSTEM_SPIKE_PROGRAM.md)（分け方、題材、仮説、全体の構成の候補、共通の規則）。事実の根拠は [調査記録](UI_SYSTEM_SPIKE_INVENTORY.md)。本文の「地図 §n」「調査記録 §n」は、この 2 つの節を指す。「計画 n §m」は、地図 §0 の表に在る各計画の文書の節を指す。
- 略記: path の略記（`SG/`、`T/` など）と、証拠の印（〔確認〕〔調査〕〔推論〕）の意味は、調査記録 §2.1 に在る。engine の source は UnityCsReference `6000.6.9f1` の `Modules/UIElements/Core/` を `UITK/` と書く。
- スライス: UI-SP-2
- 先行: 計画 1（完了。残す code は PR #399 で `develop` に入った）。計画 3 は行っていない。
- branch: `spike/ui-sp-2-navigation`。base は `9fee36b1`（`origin/develop` の head、2026-12-31）
- implementation head commit: `637dc752`（段 A〜C、レビューの反映、試作の撤去、`develop` の取り込み。以後は文書だけ）。段 D の試作 `c1c99fe4`・`02b74a66` は `0d3b1e40` で外した
- risk: 問いの判定は `research`。`develop` に入れる code は `normal`（地図 §7.6）
- owner: root。created: 2026-12-30。expires: 2027-03-31、または結果を owner が受け取った時点
- harvest to: 結果は、地図 §7.1 の答えの材料と、地図 §7.4（Navigation の決め方）の入力になる。確定した規約は Architecture の 06 章・05 章へ（地図 §0）。その後に本書を `git rm` する。
- 文書にモデル・製品の担当割当を書かない。
- 引継ぎ票:
  - 次の Phase・役割: 実行の担当。
  - 引き継ぐ commit: run の前の固定の commit（この改稿を commit した物）。
  - 読む範囲: `AGENTS.md`、osm-workflow の Phase B・動作確認の指定文書、osm-unity-editor、Harness README の停止規則、本文の全部、地図 §4・§5.4・§6・§7.3〜§7.6、計画 1 §3.4・§7。
  - 次の作業: §4.1 の段 A から。
  - 必要な権限: Unity Editor に届く環境。
  - 停止規則: §3.4 と、地図 §6.3 の G-1〜G-9。
  - 引き渡さないもの: 汎用の Navigation を作る許可。Framework を `develop` で変える許可。owner の承認の無いマージ。

## 1. この計画が答える事

- **答える判断:** (1) 画面の遷移（進む、戻る、切り替える、全体を閉じる）は、Scene の親子と規約で足りるか。独立した Navigation の概念が Framework に要るか。(2) どの単位を Scene にし、どの単位を View の中の要素にするか。
- **仮説（地図 §4）:** H-1、H-2、H-5（ここで判定する）、H-10（場面 3、4、5）、H-11（メニューの追加、遷移先の変更）。H-12 は、focus と覆いの分の材料を出す。
- **作る物:** 根に項目の list を足し、そこから 3 つの子へ進む。`EquipmentMenu`（Scene の形）、`ItemMenu`（Scene の形。枠だけ）、`StatusMenu`（根の View の中の panel の形）。子は、見出し、「戻る」、「メニューを閉じる」、隣の子へ移るボタンだけを持つ。詳細の画面は計画 4 が作る。
- **この計画だけで残る物:** Scene の形と panel の形の、手数と振る舞いの比較。Game が書いた guard、復元、「覆われている」の管理の数。

### 1.1 計画 1 の結果で変えた事

| 計画 1 で分かった事 | この計画での扱い |
|---|---|
| Scene を足す手数と規模は、owner が受容した | Scene の形を 2 つのまま作る。1 つに減らさない |
| Editor の既定の経路 Source なら、Scene を足しても content の build は要らない（計画 1 §7.1） | 観測は Source で行う。Full build は行わない |
| 生成が、無関係の約 454 file に空の `_attachedAssets: []` を付ける | 直す PR は待たない（owner の決定。§5 の 3）。Scene を足すたびに、差分がその 1 行だけの file を機械で選んで戻す |
| 入場の途中の Escape は無視する仕様になった。成り立つ理由は「その間はどこにも focus が無い」事である | 階層では、この理由が成り立たない。子の入場の途中は、親のボタンに focus が残る。何もしないと、**Escape は親に届いてメニュー全体が閉じ、Enter はもう一度進む**〔推論〕。親を覆う処理（§2.2）で、同じ仕様に揃える |
| 余白の click で focus が外れると、Escape が効かない | 同じ事が、子を閉じた後にも起きる。focus の在った要素が消え、戻す口は Framework に無い（調査記録 §2.2）。戻す処理を作り、Q4 で見る。子の画面にも `menu-backdrop` が要る |
| 余白の click の後、Tab ではボタンへ移らなかった | **観測の方法の問題だった見込み。** §2.3。OS の key で測り直してから、直すかを決める（Q11） |
| 入力の停止は、開いた側が根の `WhenEnded` まで持つ | 子の開閉では戻らないはずである。Q4 で必ず確かめる |

## 2. 論点と設計の出発点

### 2.1 Navigation の作り方

| | NV-1: 重ねる（出発点） | NV-2: 置き換える | NV-3: View の中の stack |
|---|---|---|---|
| 口 | `AddChild` / `Remove(Self)` | `Transitions.Switch` / `GoBack` | Game の code |
| 進む・戻る | 子を開く・子が自分を閉じる。親は生きたまま | 前の画面を外して次を出す。戻るは名前への復帰で、状態は戻らない | panel の表示の切り替え |
| 履歴 | 木そのもの | Director に 1 本、最大 8 件。アプリの遷移（Title → Home → InGame）と共有になる | Game が持つ |
| 重なった要求 | 調停が無い。Game が落とす | `Rejected(Busy)` | Game が落とす |
| 使う所 | `EquipmentMenu`、`ItemMenu` | 作らない。Q9 で読みと小さな test だけ | `StatusMenu` |

**責務の置き場（出発点）。** 根に寄せ、子には「自分を閉じる」と「根に頼む」しか持たせない。

| 責務 | 置き場 |
|---|---|
| 根を開く、ゲームの入力を止めて戻す | `InGameMenuInput`（計画 1 のまま。変えない見込み） |
| 進む（Scene の形） | 根の Scene が `AddChild(Self, 子)` |
| 戻る | 子が `Remove(Self)`。1 つの個体につき 1 回まで（計画 1 の `InGameMenuViewModel` と同じ形） |
| 切り替える、全体を閉じる | 子が、`ParentScene` の service（根の Scene が実装する小さな interface）に頼む。根が実行する |
| 遷移中の要求を落とす | 根の 1 か所。「今の子」が在る間は、新しい要求を通さない |
| 「今の子」 | 根が 1 つだけ持つ。Scene の形なら個体の参照で、`WhenEnded` で消す。panel の形なら、開いている印を持つ |
| 選択 | 根の ViewModel。最後に開いた子の項目 |

汎用の Navigation System は作らない。上の責務が何か所に、どれだけ同じ形で現れたかを数え、要るかどうかは UI-SP-6 が地図 §7.4 で判断する。

### 2.2 親を「覆う」

**engine の読み（〔確認〕は source の行、繋げた結論は〔推論〕）。**

- Tab の順は、panel の全体の要素から作る（`UITK/VisualElementFocusRing.cs:250-302`）。矢印の移動も、panel の全体を探す（`UITK/GameObjects/NavigateFocusRing.cs:75-91`、`:127-135`）。Modal ごとの区切りは無い。Blocker は pointer しか遮らない。だから、何もしなければ focus は親のボタンへ移る。
- 要素を `SetEnabled(false)` にすると、その下の focus は外れ（`UITK/VisualElement.cs:1559-1571`）、Tab と矢印の候補から外れ（同 `:351`、`NavigateFocusRing.cs:196-208`）、決定と取り消しも届かない（`UITK/Events/NavigationEvents.cs:188-189`）。pointer も効かない。

**出発点。** 根は、子を開く要求を出す時に、自分の `menu-panel` と `menu-backdrop` を無効にする。子の `WhenEnded` で有効に戻し、選択の項目へ focus を置く。1 つの操作で、二重の決定、Escape の誤配、focus の移動を全部止める。形は、計画 1 の入力の停止と同じ「開いた側が持ち、相手の `WhenEnded` で戻す」である（H-12 の材料）。

- 無効にすると、既定の style で薄く見える見込みである。その見え方でよいかは HC-2 で見る。
- 要求が拒否・例外・ロードの失敗で終わった時も、同じ所で戻す。
- 閉じ始めた根では戻さない。

### 2.3 余白の click の後の Tab

計画 1 の試行は、Input System に key の状態を積む方法だった。Escape・Enter・矢印は `InputSystemUIInputModule` を通るので届く。**Tab だけは経路が違い、OS から来る key の event を `PanelEventHandler` が読んで作る**（`com.unity.ugui` の `Runtime/UGUI/EventSystem/UIElements/PanelEventHandler.cs:323-363`〔確認〕）。合成では、この event ができない。余白を押す前の Tab を試した対照も無い。だから、計画 1 の「Tab ではボタンへ移らない」は、製品の振る舞いの証拠になっていない。

source の読みでは、余白（`tabindex = -1`）からの Tab は、木の順で次のボタンへ移る（`VisualElementFocusRing.cs:415-424`、`:476-496`）。

そこで、先に直さず、OS の key で測り直す。判定と、その後の扱いは Q11 に書いた。

### 2.4 メニューの間、時間を止めるか（owner の決定: 止めない。T-1）

今は、飛行の入力だけが止まり、player はその場で止まる。後ろでは、世界の streaming、VFX、カメラの追従、HUD の更新が続く。

| 案 | 起きる事 | 要る事 | この計画への影響 |
|---|---|---|---|
| **T-1: 止めない（今のまま。推奨）** | 上のとおり。敵や制限時間が無いので、開いている間に player が損をする事は、今は無い | 無し | 無し |
| T-2: VFX だけ止める（`Gameplay` Layer の pause） | VFX は止まるが、streaming、カメラ、HUD は動く。半分だけ止まった絵になる | 開いた側に、止める・戻すの対を 1 つ足す（小さい） | 確認が 1 項目増える |
| T-3: 世界をまとめて止める | メニューだけが動く。ゲームとしていちばん自然 | 止める仕組みが無い。UI と世界の時計を分ける設計が先に要る（地図 §7.3 の分類 6。Framework の別の `slice`） | 待つなら、この計画は止まる。待たずに T-1 で進めても、後で足す場所は開いた側の 1 か所なので、階層の作り直しは要らない見込み〔推論〕 |
| `Time.timeScale = 0` | メニューの入場も退場も終わらず、閉じられなくなる | — | 選べない（計画 1 §3.5） |

推奨は T-1 で進め、敵や制限時間など「止まらないと困る物」を足す時に T-3 を始める事である。

## 3. 問いと判定の規則（run の前に固定）

### 3.1 問い

| # | 問い | 成立 | 不成立 | 記録する物（合否にしない） |
|---|---|---|---|---|
| Q1 | 3 つの子へ進み、戻れるか | 3 つとも、keyboard だけと mouse だけの両方で、進む → 子が操作できる → 戻る → 根が操作できる、に達する。Scene の形は、`osm.scenes` の木で根の子として現れて消える。戻った後に子の View と Blocker が残らない | どれか 1 つが達しない。残った物が在る | 所要。メニューを足す手数（Scene の形 2 回、panel の形 1 回。地図 §6.6） |
| Q2 | 子が開いている間、親は見えるか、pointer で押せるか。tab 型を Scene の形で作れるか | 合否にしない（事実の確認） | — | 親のボタンの位置の click を誰が受けたか。tab 型に要る物の読み |
| Q3 | 背面の遮断。**(a)** 親を覆う処理なしで、Blocker と初期 focus だけで足りるか（H-5 の判定）。**(b)** §2.2 の覆いで足りるか | 先に、子が無い時に、親のボタンが keyboard で操作できる事を確かめる。そのうえで、子が開いている間に矢印 4 方向・Tab・Enter・Escape を与え、focus が親へ移らず、決定と取り消しが親に届かない。子の入場の途中も同じ。(a) と (b) を別々に判定する | 1 つでも親へ移るか届く | 移った時の key と順。(a) は観測の後に残さない |
| Q4 | 子を閉じて親に戻った時、元のとおりに続けられるか | 子の終わり方（ボタン、Escape）× 子の形（Scene、panel）の全部で、次が成り立つ。**飛行の入力がまだ止まっている**（W と mouse の横の移動で、位置も向きも変わらない。`InputEnabled` は偽、Action Map は UI）。focus が、開いた項目に在る。mouse に触らずに、次の Escape で根が閉じ、その後に飛行の入力と元の lock が 1 回だけ戻る | どれか 1 つが成り立たない | 復元のために Game が書いた物。子の消滅から focus が戻るまでの時間 |
| Q5 | 子の間を切り替えられるか | Scene → Scene、Scene → panel、panel → Scene の 3 通りで、前の子が終わった後に次が開く。子が同時に 2 つ在る時間が無い。戻ると、最後に開いた項目に focus が在る | 2 つが同時に在る。次が開かない。根が覆われたまま残る | 切り替えの間に根だけが見える時間。順の code の行数 |
| Q6 | 子から、メニュー全体を閉じられるか | Scene の形と panel の形の両方で、子 → 根の順に終わり、View・Blocker が残らず、飛行の入力と lock が 1 回だけ戻る。次の `M` で開ける | 残る物が在る。戻らない。途中で親が操作できる時間が在る | 退場の合計の時間 |
| Q7 | 遷移中の要求で、最終状態は §3.2 のとおりか | 全部の場面が期待に収束する（test）。連打は Play でも見る | 1 つでも収束しない | guard を書いた場所の数。落とさなかった時に Scene System がする事 |
| Q8 | 子の Slide を、3 つの作り方で作った時の手数と見た目 | 合否にしない（比較） | — | 作り方ごとの file と行、終わりを待つ方法、途中で閉じた時に見た目が跳ぶか、どの時計で動くか、test で時間を進められるか |
| Q9 | `Switch` / `GoBack` をメニューの中で使うと何が起きるか | 合否にしない（読みと test 1 本） | — | 履歴の共有、親子の制約 |
| Q10 | 規則を 1 回変える。遷移中の要求を「捨てる」から「最後の 1 つを通す」へ | 合否にしない。変えて、記録し、元に戻す | — | 触った場所。変えるために知っている必要が在った事 |
| Q11 | 余白を click した後も、keyboard で続けられるか | 根、Scene の形の子、panel の形の子のそれぞれで、余白・枠・見出しを click した後に、Escape が **1 段だけ** 戻し、矢印と Enter でボタンを決定できる。Tab は下の表 | Escape が効かないか、2 段戻る。ボタンへ移れない | click の後の focus の要素。画面ごとに書いた物の数 |

**Q11 の Tab。** OS の key で、余白を押す前（対照）と押した後を試す。

| 押す前 | 押した後 | 判定と扱い |
|---|---|---|
| 移る | 移る | 成立。何も直さない。計画 1 §7.9 の記述を直す |
| 移る | 移らない | 不成立。余白が focus を受けた時に、最後に focus の在ったボタンへ返す処理を足し、もう一度試す |
| 移らない | — | 余白の問題ではない。判定不能とし、Tab がこの project で効かない事を owner に知らせる。矢印は効くので、作業は止めない |

担当が OS の key を送れない時は、HC-2 で owner が 1 回押す。それまで Tab は判定不能のままにする。

- **観測の上限**は、計画 1 §3.1 と同じ実時間 10 秒（要求ごと。切り替えと全体を閉じるは、1 つの要求と数える）。
- 観測に失敗した時は `判定不能` とし、理由と、答えを得るのに要る物を書く。
- Q3 (b)、Q4、Q6、Q7、Q11 の Escape が不成立のまま残る code は、`develop` に入れない。

### 3.2 期待する最終状態（Q7）

規則は「最初の 1 つを通し、終わるまで残りを捨てる」。望まない画面が後から出ない側が安全だからで、計画 1 の場面 2 と同じ向きである。

| 場面 | 期待 |
|---|---|
| 子の入場の途中の Escape | 無視する（計画 1 の仕様）。子は開き、次の Escape で 1 段戻る。親もメニュー全体も閉じない |
| 子の入場の途中に、子の「戻る」を click（地図 §6.5 の場面 3） | 子は終わり、根が操作できる。focus は開いた項目 |
| 根の項目の連打（場面 4） | 子は 1 つだけ開く |
| 根の違う項目を続けて決定（場面 5） | 最初の 1 つだけが開く |
| 子の「戻る」の連打、「戻る」の直後に「メニューを閉じる」か切り替え | 最初の 1 つだけが効く |
| 切り替えの途中の Escape・決定 | 捨てる。頼んだ子が開く |
| 子を開く途中の失敗（ロードの失敗、拒否、例外） | 根が操作できる。focus は開いた項目。飛行の入力は止まったまま。もう一度開ける |
| 子が開いている間に、根か InGame が終わる | 全部が終わる。根を操作できる状態に戻さない。InGame が終わる時は、入力も戻さない |

### 3.3 計画を変える条件

- H-2 が不成立（同じ形の code が 2 つ以上の画面に現れた）: 計画 4 の前に、SampleGame の中で根へ寄せる整理を 1 回だけ試す。Framework に Navigation を作らない。
- H-1 が不成立（Scene の形が作れない）: 計画 4 の詳細の画面を panel の形へ変える。
- owner が HC-2 で tab 型が要ると判断した: 子メニューを panel の形へ移すかを owner に返す。

### 3.4 停止条件

- 生成の副作用の差分に、`_attachedAssets: []` の 1 行の追加ではない物が混じった。→ その file は戻さず、中身を見てから決める（§5）。
- 覆いか focus の復元が、Framework を変えないと作れない。→ 止めて、台帳に理由と最小の範囲を書く。
- 製品の code が 1,500 行を超える見込みになった（§4.2 の見込みの約 2 倍。地図 §6.3 の G-7）。→ 止めて owner に返す。
- 既存の不具合と確かめた物を見つけた。→ owner に知らせる。直すのは別の `slice` にする。
- Unity の終了の stall に当たった。→ `tools/Harness/README.md` の停止規則に従う。

## 4. 実行

### 4.1 段と順

| 段 | する事 | 答える問い |
|---|---|---|
| A（Scene を足さない） | 根の項目の list、`StatusMenu`（panel）、覆い、focus の復元、余白 | Q1・Q4・Q6・Q7・Q11 の panel の分 |
| B | `EquipmentMenu`（Scene）。先に覆いを外した状態で Q3 (a) を観測し、覆いを入れて (b) を見る | Q1〜Q4、Q6、Q7、Q11 |
| C | `ItemMenu`（Scene、枠だけ）と切り替え。2 回目の手数を数える | Q1、Q5、Q7 |
| D | Slide の比較、規則を 1 回変える、`Switch` / `GoBack` | Q8〜Q10 |
| E | 記録、照合、HC-2、`develop` に入れる版の整理 | — |

段 D の Slide の 3 案は、USS の transition、既存の Fade + Scale で代える、Library への追加の試作、である。**Library の試作は Framework に公開の型を 1 つ足すので、この計画の branch の上だけに置き、記録の後に外す**（地図 §6.3 の G-1、G-2。この計画の確認を、G-2 の「足す前に知らせる」とする）。`develop` に入れる版の演出は、HC-2 で別の物が選ばれない限り、既存の Fade + Scale にする。USS の案は、transition の終わりの event が来ない時に `ViewOut` が戻らず、メニューを撤去できなくなる恐れが在る。取り消しと要素の取り外しでも終わる形にしてから Play する。

### 4.2 実装の範囲

| 触る物 | 中身 | 見込みの行数 |
|---|---|---|
| `SG/InGame/InGameSession/InGameMenu/`（既存 4 file） | 項目の list、panel、覆い、復元、根の service | 300 |
| `InGameMenu/EquipmentMenu/`、`InGameMenu/ItemMenu/`（新規、各 4 file と Scene） | 計画 1 の画面と同じ構成 | 各 200〜240 |
| Scene の定義と生成物、Addressables の group、`SG/DependOnAll/GameSceneFactory.cs` | 計画 1 §6 の表の 3〜8 行目と同じ場所 | 2 行と asset |
| `SG/Tests/` | §4.3 | — |

- 製品の code の見込みは約 750 行（根拠は、計画 1 の画面 1 つ 237 行）。
- `InGameMenuInput.cs`・`FlyController.cs`・`PlayerScene.cs`・`.inputactions` は変えない見込みである。変える必要が出たら、理由を記録する。
- 触らない物は、HUD、`IInGameSessionServices`、asmdef の参照（地図 §6.3 の G-8、G-9）。
- 対象外は、Item の list、詳細、汎用の Navigation、履歴、gamepad の対応の完成。
- 回避の code には印（`UI-SP 回避 N-2`、`N-4`、`N-11`）を付け、台帳に「作用の形」（保持者、対象、寿命）と合わせて書く。

### 4.3 自動の test と限定の run

| class（`SG/Tests/App/`、namespace は `OneStarMaker.Tests.SampleGame`） | 確かめる事 |
|---|---|
| `InGameMenuNavigationTests`（新） | 実物の `UICommon` と Scene の木の上で、Q1・Q4〜Q7 の道と §3.2 の全部の場面。親子の終わりの順。子の開閉の間、飛行の入力が止まったままで、根の終わりで 1 回だけ戻る事。覆いの間に、親のボタンが focus の候補に無い事 |
| `InGameMenuViewModelTests`（既存に足す） | 選択の保持、要求を落とす判定、破棄の後 |
| `InGameMenuSceneTests`、`InGameMenuInputTests`（既存） | 計画 1 の約束が残っている事。初期 focus の期待は、根の項目の list に合わせて変わりうる |
| `GameSceneFactoryTests`（既存に足す） | factory の 2 行 |

Scene を 2 つ足すと、`SampleGameBuildPurposesTests`（`spring-planner-whitebox` の 71 件 → 73 件の見込み）と `SampleGameUnitLayoutTests`（`InGameScene` に 2 項目の見込み）の期待が動く。差を確かめてから直す。

```powershell
pwsh -NoProfile -File tools/run-tests.ps1 -Platform EditMode -WithGraphics -Filter '^(OneStarMaker\.Tests\.SampleGame\.(InGameMenu(Scene|Input|ViewModel|Navigation)Tests|GameSceneFactoryTests|ReferenceFlightWiringTests)|SampleGame\.Tests\.Editor\.Build\.SampleGame(UnitLayout|BuildPurposes)Tests)\.' -OutputRoot "$runRoot/editmode"
```

全回帰は流さない。`.inputactions` と Input System の code を変えないので、入力の offline test も流さない。push の時に `contract-audit` と `docs-audit` を流す。

### 4.4 Editor での確認

経路 Source で Play し、実際の入口（Title → Home → InGame）から入る。入力は、特に書かない限り Input System への合成でよい。Tab だけは OS の key を使う。

1. keyboard だけ、mouse だけで、3 つの子へ進んで戻る（Q1）。戻るたびに、W と mouse の横の移動を与え、位置・向き・`InputEnabled`・Action Map・lock・focus の要素を記録する（Q4）。
2. 子が開いている間に、矢印 4 方向・Tab・Enter・Escape と、親のボタンの位置の click を与える（Q2、Q3）。
3. 根・Equipment・Status のそれぞれで、余白・枠・見出しを click し、Escape、矢印と Enter を試す（Q11）。
4. 切り替えの 3 通りと、子から全体を閉じる 2 通り（Q5、Q6）。開く前の lock が有・無の両方で行う。
5. 進む・戻る・Escape の連打（Q7）。Slide の 3 案（Q8）。

**証拠。** Git 管理外の `artifacts/ui-sp-2/<run-id>/`（run-id の形、保存と取得の規則は計画 1 §5 と同じ。task は `ui-sp-2`）。`run.md`（SHA、経路、時刻、試行と file の対応）、`steps.md`（手数）、問いごとの観測の log、`editmode/`、Slide の録画か連続の画像。実装した担当とは別の担当が、§6 の結果と証拠を 1 回照合する。

### 4.5 人間の確認 HC-2

owner が Editor で、全部の道を自分の keyboard と mouse で通る。計画 1 から残っている「人の手の key での確認」と、Tab も、ここで見る。

| 判断する事 | 材料 | この判断で決まる事 |
|---|---|---|
| 構成の向き（Scene の形と panel の形） | 手数の表（3 回）、振る舞いの比較 | 計画 4 の詳細の画面の形 |
| 進んで戻る形で足りるか、tab 型が要るか | Q2、自分の操作 | 子メニューを panel の形へ移すか |
| 遷移の自然さ、focus、覆った親の見え方、演出 | 自分の操作、Slide の 3 案 | 演出の出発点（N-8） |
| Navigation の code の量をどう見るか | guard・復元・覆いを書いた場所の数、Q10 の記録 | 規約で済ませるか、小さな追加か、独立した概念か（地図 §7.4） |

その後、地図 §7.6 の 4 つ（観測用の code と Framework の試作を外す、限定の test と主な道のやり直し、別の担当のコードレビュー、CI）を行い、**マージは owner が決める。**

## 5. 着手の前に owner に聞いた事と、答え（2026-12-31）

1. この計画で実装に進んでよいか。→ **よい。`StatusMenu`（段 A）から始める。**
2. メニューの間、時間を止めるか（§2.4）。→ **止めない（T-1）。**
3. 生成の副作用を直す PR が、段 B の時点で入っていない時に、待つか、計画 1 と同じ後始末（差分がその 1 行だけの file を機械で選んで戻す）で進むか。→ 初めは「待つ」だった。該当する PR と remote の branch が見つからず、同じ日に owner が **「待たずに、変更を戻す運用で進める」** へ変えた。

## 6. 結果

段 A〜D の観測、手数、台帳の行、仮説の判定、HC-2 の決定を書く。

### 6.1 段 A（`StatusMenu` の panel。2026-12-31）

証拠は `artifacts/ui-sp-2/20261231T040847Z-065d6c1c/`（中の `run.md` に対応を書いた）。Source の経路の Play と、限定の EditMode 94 件（全部 Passed）。別の担当の照合はまだである。

| # | panel の分の結果 | 根拠 |
|---|---|---|
| Q1 | 成立 | keyboard だけと mouse だけの両方で、進む → 戻る → 根が操作できる、に達した。戻った後、`status-backdrop` は表示されない |
| Q3 (b) | panel では成立（Scene の形は段 B） | ステータスを開いている間、矢印 4 方向と Tab で focus は子の 2 つのボタンの間だけを動いた。根の「閉じる」の位置の click は、子の余白が受けた |
| Q4 | 成立 | 戻った後も、W と mouse の横の移動で位置と向きは変わらず、`InputEnabled` は偽、map は UI。focus は「ステータス」に在り、次の Escape で根が閉じ、入力と元の lock が 1 回だけ戻った（lock の有・無の両方） |
| Q6 | 成立 | 「メニューを閉じる」で、子 → 根の順に終わった。その間、根は一度も有効に戻らない（test が毎 frame 見る）。次の `M` で開けた |
| Q7 | panel で起こせる場面は成立 | 入場の途中の Escape と「戻る」、項目と「戻る」の連打、「戻る」の後の「メニューを閉じる」、開いたままの InGame の終了。ロードの失敗と切り替えは段 B・C |
| Q11 | §6.2 にまとめた | 段 A の「ステータスの枠」の click は、script が HUD の同じ名前の要素（`status-panel`）を拾い、実際には余白を押していた。最終の code で測り直した |

- **Tab は、余白を押す前も後も移った。** ただし、key は Editor の Game view の event の queue に入れた物で、OS の key ではない。§3.1 の規則により、**Tab は HC-2 まで判定不能のまま**にする。計画 1 と違い、`PanelEventHandler` が読む所は通っている。
- **根の余白を入場の途中に click した時の Escape は、計画 1 のまま通りうる。** 子では、入場が終わるまで ViewModel が取り消しを捨てるので、余白が focus を持っていても効かない（test が見る）。
- `W`・`S` でも focus が上下に動く（既定の UI の action が WASD を含む）。
- 触った製品の file は 3 つ（UXML、View、ViewModel）。Scene、生成、Addressables、factory は触っていない。要求を落とす判定は ViewModel の 1 か所、覆いと focus の復元は View の 1 か所ずつである。
- 確かめていない事: 人の手の key と mouse、Player（実行物）、gamepad。

### 6.2 段 B・C（`EquipmentMenu`・`ItemMenu` の Scene と切り替え。2026-12-31）

判定の証拠は、レビューの指摘を直した最終の code（`8759bc89`。段 D の試作を含み、演出は既存のまま）で取り直した `artifacts/ui-sp-2/20261231T044830Z-8759bc89/` である（`final-main.txt`・`final-margin.txt`・`final-gaps.txt`・`final-item.txt`。どれも NG 0）。先に取った `20261231T042621Z-3211143e-b/` の `b-1`・`b-2` は共通化の前の code（どの commit にも無い）で、参考に留める。限定の EditMode は `33763140` で 115 件が全部 Passed。別の担当が、コードレビューと、記録と証拠の照合を 1 回ずつ行い、指摘を反映した。

| # | 結果 | 根拠 |
|---|---|---|
| Q1 | 成立 | 装備・アイテムとも、keyboard だけと mouse だけの両方で、進む → 戻る → 根が操作できる、に達した。閉じた後の Modal の要素は 0。`osm.scenes` の写しに、開いた子が `Stable` で在る事を見た（写しに親の名前は無い。親子は `AddChild(Self, …)` の code と、終わりの順の test による） |
| Q2 | 事実の記録 | 子が開いている間、根の panel は後ろに薄く見える。根の「装備」の位置を click すると、子の余白が受け、根には届かない。**tab 型は、今の Scene の形では作れない**（子の Blocker と余白が画面全体を覆う）。要るなら、子を panel の形にする |
| Q3 (a) | **不成立** | 覆いを外すと、矢印でも Tab でも focus が根のボタンへ移った（下の 1 回目で `status-button`）。Blocker と初期 focus だけでは足りない |
| Q3 (b) | 成立（Tab は Editor の event queue） | 根を `SetEnabled(false)` にすると、3 つの子とも、入場の途中（矢印 4 方向と Tab。どれも操作を受ける前に与えた）と開いた後の両方で、focus は根へ移らなかった |
| Q4 | 成立 | 戻った後も、W と mouse の横の移動で位置と向きが変わらず、`InputEnabled` は偽、map は UI。focus は開いた項目に在り、mouse に触らずに次の Escape で根が閉じた（途中で script が focus を戻さない道は `final-gaps`・`final-margin`）。focus は、子が終わったのと同じ frame で戻る。lock の有・無の両方。ただし、向きが変わらない事の証拠は lock 有だけ（無では飛行中も mouse で向きが変わらない）。戻る回数が 1 回である事は test が数える（lock 有だけ） |
| Q5 | 成立 | Scene → Scene、Scene → panel、panel → Scene とも、子が同時に 2 つ在る時間と、根が有効に戻る時間は無い。合計は 0.51〜0.53 秒で、うち 0.05〜0.07 秒は、どちらの子もほぼ見えない（透明度 0.1 未満）。切り替えの途中に Enter を連打しても、頼んだ子が開く |
| Q6 | 成立 | ステータス・装備・アイテムから全体が閉じ、入力と元の lock が戻った（合計 0.53 秒）。子 → 根の順は、ステータスと装備の test が見る（アイテムは装備と同じ code） |
| Q7 | 成立 | §3.2 の全部の場面を test が見る。拒否・例外、根だけの終了、「戻る」の後の切り替え、入場・退場・切り替えの途中の InGame の終了は、レビューと照合の指摘で足した。連打は Play でも見た |
| Q11 | Escape と矢印と Enter は成立。**Tab は判定不能（HC-2）** | 装備・アイテム・ステータスの余白・枠・見出しの click の後、focus は余白の要素に在り、Escape は 1 段だけ戻った。根・装備・ステータスで、余白の click → 下 → Enter でボタンを決定できた。Tab は Editor の event queue では移る。画面ごとに書いた物は、UXML の余白の要素 1 つ |

- **Q3 (a) の観測の限界。** 覆いは script で外した。その状態で根に focus が在る時の Escape は、根の ViewModel が「子が在る」ので捨て、メニューは閉じなかった。つまり、誤配を止める guard は覆いと ViewModel の 2 重に在る。
- **連打の注意。** 画面が開いた直後の focus は「戻る」に在る。Enter を連打していると、開いた瞬間の Enter が「戻る」を決定し、すぐ戻る。規則どおりの動きだが、最初の focus を「戻る」に置く事の是非は HC-2 で見る。
- 前の Play で出ていなかった VFX の粒は、今回は出ていた（証拠の `vfx.txt`）。前回に出ていなかった理由は分からない。
- 生成の副作用は、Scene を 1 つ足すたびに同じ 454 file だった。差分が 1 行の追加だけの file を機械で選んで戻し、混じり物は無かった（実行の担当が作業中に数えた値で、記録は証拠に残していない）。

### 6.3 手数と、Navigation の code の量

| 足した画面 | 手で書いた物 | Editor と生成 | 期待が動いた test |
|---|---|---|---|
| ステータス（panel） | 根の UXML・View・ViewModel | 無し | 無し |
| 装備（Scene、1 回目） | Scene・View・ViewModel の 3 class（221 行）、UXML、factory の 1 行、根の項目と identity | Scene、node、edge、Addressables、生成。無関係の 454 file を戻す | 2 class（件数と配置） |
| アイテム（Scene、2 回目。共通化の後） | View 11 行、UXML 10 行、factory の 1 語、根の項目と identity | 同上 | 同上 |

- **2 つ目を写すと、221 行のうち、変わるのは画面の名前が入る 20 行だけだった。** H-2 の「同じ形が 2 つ以上の画面に現れた」に当たるので、§3.3 のとおり SampleGame の中で 1 回だけまとめた（`InGameMenuChildScene`・`InGameMenuChildView`・`InGameMenuChildViewModel`・`InGameMenuTransition`）。地図 §6.2 の「3 回目が無ければ共通化しない」より、この計画の規則を優先した。
- 製品の code の増分は、cs と UXML で 661 行の追加（試作を除く。見込み約 750 行、停止条件 1,500 行）。`InGameMenuInput`・`FlyController`・`PlayerScene`・`.inputactions`・HUD は変えていない。
- 書いた場所の数: 遷移中の要求を落とす判定は 2 class（根の ViewModel と、子の共通の ViewModel）。覆い 1、focus の復元 1、子の終わりの監視は形ごとに 1（Scene の形は根の Scene、panel の形は根の View）。

### 6.4 段 D（Slide の比較。Q8）

試作は commit `c1c99fe4`（`develop` に入れない）。観測は `20261231T042621Z-3211143e-b/` の `d-1.txt` と `slide-1.png`〜`slide-3.png`。この時の割り込みは、逆再生してから消す形（`Rewind`）だった。レビューの後、製品も試作も「今の値から消す」（`FromCurrent`）に変え、下の表の「見えなくなった後の待ち」は無くなった（ステータスで、入場の途中に閉じて 252 ms、1 frame の変化は最大 0.005）。

| | 既存の Fade + Scale | USS の transition | Library の `SlideBehavior`（試作） |
|---|---|---|---|
| 書いた物 | 49 行（既に在る） | USS 10 行 + 待つ code 約 35 行 | Framework 70 行 + 呼ぶ側 約 10 行 |
| 終わりを待つ方法 | `BehaviorRunner.Run` の戻り | 終わり・取り消し・取り外しの event と、時間の打ち切りを自分で書く | `BehaviorRunner.Run` の戻り |
| 途中で閉じる | 跳ばない。ただし、見えなくなった後も約 0.25 秒待つ | **跳ぶ。**透明度 0.30 から 21 ms で消えた（入場の取り消しの event を、退場の終わりと取り違える〔推論〕） | 跳ばない。見えなくなった後の待ちは同じ |
| 出た直後に閉じる | 見えないまま終わる | **閉じている間に画面が入ってくる**（後から走った入場の処理が、退場の class を外す〔推論〕） | 見えないまま終わる |
| `Time.timeScale = 0` | 進まない | 進む（255 ms で終わった） | 進まない |
| test で時間を進められるか | できない（実時間で待つ） | できない（panel の時計） | できない（実時間で待つ） |
| 見た目の値を変える所 | C# の定数 | USS だけ | C# の定数 |

USS の 2 つの不具合は、`BehaviorRunner` が持つ「前の演出を止め、終わりを待ってから次を始める」を自分で書いていない事から来る。直せるが、画面の側に Runner と同じ物を書く事になる。

### 6.5 `Switch` / `GoBack` をメニューの中で使うと（Q9）

実物のメニューの木の上で、test 1 本を流した（証拠の `scripts/InGameMenuTransitionsTrialTests.cs`。`develop` には入れない）。

| した事 | 結果 | 根 |
|---|---|---|
| 装備から `Switch(装備の個体, "ItemMenu")` | `Completed`。履歴に `EquipmentMenu -> ItemMenu` が 1 件 | **覆いが外れた。**アイテムが開いているのに、根を操作できる |
| `GoBack()` | `Completed`。装備が新しい個体で開く。履歴は 0 件 | 覆いは外れたまま |
| `Switch(装備の個体, 定義に無い名前)`（panel の代わり） | `Failed`。**装備だけが消え、focus はどこにも無い** | 覆いは外れたまま |

- 今の code は、根が開いた個体の終わりで覆いを外す。`Switch` は根を通らずに次を開くので、根は新しい子を知らない。使うなら、根が遷移の結果も見る必要が在る。
- 行き先が panel の形の時は使えない（Scene の名前しか取れない）。
- 履歴は Director に 1 本なので、Title → Home → InGame の履歴と混ざる（Play の `scenes-equipment.json` に、メニューを開いた状態で `Title→HomeScene` などの履歴が在る）。この test は結果を log に出すだけで、assert はしていない。メニューを閉じても、`EquipmentMenu` を指す履歴が残りうる〔推論〕。
- **結論の材料:** 今の題材では、`AddChild` / `Remove` と根の「今の子」の方が合う。

### 6.6 規則を 1 回変えた記録（Q10）

「最初の 1 つを通し、残りを捨てる」を「最後の 1 つを通す」へ変え、test を流し、元に戻した（差分は証拠の `q10-last-wins.patch`）。変えたのは、**子を離れる要求と、入場の途中の Escape だけ**である。根の項目の連続の決定は、覆いで届かないので変えていない。だから、下の数は下限である。新しい規則が正しく働く事の test は書いていない。

- **触った所は 3 file、25 行の追加と 16 行の削除。** 根の ViewModel、子の共通の ViewModel、子の共通の Scene。View・UXML・factory・Framework は触っていない。
- **変えるために知っている必要が在った事は 3 つ。** (1) 要求を落とす判定が、根と子の 2 か所に在る。(2) Scene の形の子の「戻る」は、根に知らせずに自分を外す。後から来た要求で上書きするには、「戻る」も根を通す必要が在った。(3) 入場の途中の Escape は、捨てずに覚えて、入場の終わりに通す必要が在った。
- 期待どおり、最初の 1 つを固定している test が 5 件落ちた（Navigation 3、ViewModel 2）。うち 1 件は、起きない事を待ち続けて 180 秒の時間切れになった。残りの 24 件は通った（同じ run のもう 1 件の失敗は、Q9 の test の待ち方の誤り）。
- **読み取り。** 規則は 1 か所には無い。Scene の形の子を使う限り、「誰が先に終わりを決めるか」が子と根に分かれる。(2) を先に直しておけば、変える所は 2 file になる。

### 6.7 台帳（地図 §6.2）

| 番号 | 足りなかった事 | 回避の code | 分類の候補 | 作用の形（保持者 / 対象 / 寿命） |
|---|---|---|---|---|
| N-1 | Scene を足すと、生成が無関係の 454 file を書き換える（2 回とも同じ数） | 無し（差分を機械で戻す） | 2 か 4 | — |
| N-2 | Modal の Blocker は pointer しか遮らない。keyboard の focus は、下の画面へ移る（Q3 (a)） | `InGameMenuView.cs` の `HandleOpenRequested` / `HandleReturned`。同じ形が現れた数は 1（根の 1 か所で、3 つの子に効く） | 4 | 根の View / 根の `menu-backdrop` / 開く要求から子の終わりまで。切り替えと全体を閉じる時は戻さない |
| N-4 | 画面が消えても、focus は前の要素へ戻らない | `InGameMenuView.cs` の `HandleReturned`。同じ形が現れた数は 1 | 4 | 根の View / 開いた項目の focus / 子の終わりの 1 回 |
| N-11 | 遷移の途中の要求の調停が無い | `InGameMenuViewModel.cs` と `InGameMenuChildViewModel.cs`（印は付けていない。Game の規則そのものなので、回避とは呼ばない）。同じ形が現れた数は 2 | 4 | 根と子の ViewModel / 後から来た要求 / 1 つの要求が通ってから、子が終わるまで |
| N-8 | Slide の Behavior が無い | 無し（既存の Fade + Scale を使う） | 5 | — |
| 計画 1 の新規 | 入場の途中は focus が無く、取り消しが届かない。階層では、余白の click で届く道も在る | 子の ViewModel が入場の終わりまで捨てる（2 か所） | 2 か 4 | — |

- **H-12（作用の形）の材料。** 入力の停止（計画 1）、覆い、focus の復元の 3 つとも、「開いた側が持ち、相手の終わりで戻す」の同じ形で書けた。ただし、覆いには「切り替えの間は戻さない」という例外が要る。
- Framework の試作は `SlideBehavior`（1 file、70 行）だけで、branch の上に在る。

### 6.8 確かめていない事

- 人の手の key と mouse（Tab を含む）、gamepad、Player（実行物）。HC-2 で見るのは、このうち人の手の key と mouse である。
- lock 無しで開いた時に、入力が戻る回数（最後の状態だけを見た）。
- 落とす判定が無い時に、Scene System がする事（Q7 の記録の欄）。

### 6.9 仮説の判定（この計画の分）

| 仮説 | 判定 | 根拠 |
|---|---|---|
| H-1（子 Scene と View の要素の分け方で作れる） | この計画の範囲では成立 | Q1〜Q7。ただし、tab 型は Scene の形では作れない（Q2） |
| H-2（進む・戻る・全体を閉じるは Scene の親子で表せる） | 成立。ただし、同じ形の code が 2 つの画面に現れたので、SampleGame の中で 1 回まとめた | §6.3 |
| H-5（Blocker と初期 focus で、keyboard でも背面を操作できない） | **不成立** | Q3 (a) |

### 6.10 HC-2 の決定（owner、2026-12-31）

**「全部今の形で」。** 担当が並べた 5 つの確認に、まとめて答えた物である。

| 判断する事 | 決定 |
|---|---|
| 進んで戻る形か、tab 型か | 進んで戻る形のまま。tab 型は作らない |
| 構成（Scene の形と panel の形） | 今の形のまま。計画 4 の詳細の画面の形は、ここでは決めていない |
| 最初の focus と、覆った親の見え方 | 今のまま（「戻る」に置く。後ろに薄く見える） |
| 演出 | 今の Fade + Scale のまま。演出を足すのは、このスパイクの範囲の外 |

- Tab について、個別の報告は受けていない。人の手の Tab は、記録の上では未確認のまま残す。
- UI の部品も、足すのは基本は範囲の外。ただし **確認に必要なら Framework の側に足してもよい**（計画 3 の一覧への申し送り。計画 3 §0）。
- 試作（`c1c99fe4`、`02b74a66`）は `0d3b1e40` で外した。Framework の差分は無い。
- 外した code で主な道をもう一度 Play し、4 本とも NG 0（`artifacts/ui-sp-2/20261231T050906Z-0d3b1e40/`）。
- 生成の副作用は、この計画の途中で `develop` に入った PR #405 で直った。取り込んだ後に生成し直し、変わった file は 0 だった。
- 限定の EditMode は、`develop` を取り込んだ `637dc752` で 115 件が全部 Passed。Play は取り込む前の `0d3b1e40` で行った（取り込んだ差分は SceneGraph の生成の Editor の code、その test、文書だけ）。
