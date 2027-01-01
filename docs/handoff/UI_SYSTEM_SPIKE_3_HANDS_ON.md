# HC-3 の手順書: アイテムの一覧を自分の手で試す

[計画 3](UI_SYSTEM_SPIKE_3_ITEMS.md) §6 の確認で、owner が使う。計画 3 を閉じる時に、一緒に消す。

- 開く project: `osm-wt/uisp3/unity`（branch `spike/ui-sp-3-items`）
- 触る file の場所: `Assets/SampleGame/InGame/InGameSession/InGameMenu/ItemMenu/`

## 0. 準備

1. Game view の右上の「⋮」の menu で、**UI Toolkit Live Reload を切る。** 入ったまま Play 中に USS か UXML を保存すると、画面が全部消える（issue #417）。終わったら戻す。
2. `Title.unity` を開いて Play し、InGame に入る。M key でメニューを開き、「アイテム」を選ぶ。

Live Reload を切っても画面が消えたら、そう教えてほしい（menu から切った時の動きは、まだ確かめていない）。Play し直せば戻る。

## 1. 操作を試す

| する事 | 見る所 |
|---|---|
| 左の矢印で一覧へ入り、上下を端まで押し続ける | 選んだ行がいつも見えているか |
| **Tab と Shift+Tab** で、一覧と右のボタンを一周する。左右の矢印でも行き来する | 途中で focus が消えないか |
| Enter の連打。選択中の行の click。別の行の click | 名前が光る。別の行は、選ぶだけになる |
| 「追加」「選択中を削除」「作り直す」を、上の操作と混ぜて連打する | 選択の印が 1 つだけか。拡大や色が残らないか |
| 光っている途中で、削除する、「戻る」、Escape | 見た目が崩れないか |
| 末尾を選んで「追加」 | 足した行が見える範囲の下に入る。これで良いか |
| gamepad（在れば） | 同じ事ができるか |

## 2. code を触らずに変える

始めた時刻と終わった時刻を、だいたいで良いので控えてほしい。

| 変える物 | 触る所 | 反映 |
|---|---|---|
| 行の色、高さ、余白、文字の大きさ | `ItemMenu.uss` の `.item-row`、`.item-name`。選択中の色は、一覧を操作している間が `.item-list:focus .item-row--selected`、ボタンの側に居る間が `.item-row--selected` | 保存すると、開いたまま変わる見込み |
| 行の中の並び | `ItemRow.uxml`（普通の行）、`KeyItemRow.uxml`（大事な物）。`name` は変えない | 画面を開き直すか、Play し直す |
| 選択の拡大率と速さ | `ItemSelectEffect`（選んだ時）、`ItemDeselectEffect`（外れた時）の Inspector の、`Steps` の `Element 0` の中の `To` と `Duration` | Play 中でも、次に選んだ時から |
| 決定の光の色と速さ | `ItemDecideEffect` の `Flash Color` と `Duration` | 同上 |
| 決定の演出の**種類** | Play を止め、`ItemMenu.unity` を開く。`ItemMenuView` の `Decide Effect` の欄に `ItemDecideShakeEffect`（文字が揺れる）を入れて保存する | 次の Play から |

- Inspector で種類を直接選ぶ事はできない（「+」を押しても空の要素が増えるだけ）。別の種類を試したい時は、言ってくれれば asset を用意する。
- 今の拡大率 1.04 が、左右が切れないほぼ上限である。大きくする時は、`.item-row` の `margin` の 2 つ目の数字（左右）も増やす。
- Play 中に `ItemDeselectEffect` を変えると、既に外れている行は、次に動くまで前の大きさのままに見える。不具合ではなく、画面を開き直すと揃う見込み。
- asset の変更は、Play を止めても残る。

## 3. 教えてほしい事

1. 操作感と見た目はどうか。直したい所は在るか。
2. 2 で、迷った所と、掛かった時間。
3. 確認用の 3 つのボタンと、`ItemDecideShakeEffect` を `develop` に残すか。
