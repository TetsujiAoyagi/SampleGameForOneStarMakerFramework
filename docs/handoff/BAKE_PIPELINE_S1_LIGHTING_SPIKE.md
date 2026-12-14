# Bake Pipeline S1: 代表 Lighting Bake の入出力と副作用の実測

## 0. メタデータ

- type: `research`（調査スパイクの記録。**実装指示ではない。** Phase C / C' の欄は持たない）
- 由来: PR #287 の第三レビュー（issuecomment-7681614677）が提案し、S2（PR #288、`docs/handoff/BAKE_PIPELINE_S2_GIT_SPIKE.md`）の §7 と S2 レビュー（issuecomment-7683643122）が範囲を絞った S1
- 調査基準: develop `190f265a495a44d8be35df66de0dfd94a92287ab`。代表 Lighting の採用 commit は `1241c8e7`（2026-09-24）で、基準まで 38 path に差は無い（S2 §5.3）
- owner: root。created: 2026-12-15。expires: 2027-03-31、または Bake Pipeline の次の A0 改稿 / A1 への取り込み
- harvest to: Bake Pipeline の次の A0 改稿または A1。取り込んだ後に本書と `tools/Research/BakeS1/` を `git rm` する。公開面へは移さない
- 範囲: 既存の代表 Lighting Bake を、既存の手順と Unity の既存の Bake 機能で 2 回焼き、file・Scene の欄・参照・保存 hook・依存 API を観測するだけ。製品コードの変更、共通 Bake API・実行器・UI・独自 cache、Build の gate、A3 凍結、既存 program の優先順位の変更、HLOD 等の着手、案 C の採否の決定はしない
- 文書にモデル・製品の担当割当を書かない

## 1. 問い（run の前に固定）

| # | 問い |
|---|---|
| Q1 | Bake と、制作手順どおりの保存（7 Scene を 1 件ずつ）と Editor の終了は、どの file を追加・変更・削除するか。想定した書込み範囲（7 Scene と出力 dir `O/`）の外に書くか。書いたなら、どの段（Editor 起動・Scene を開く・Bake・保存・終了）か |
| Q2 | 1 回目と 2 回目で、7 Scene のどの serialized field が変わるか。S2 の `sceneOutputKeys` で全部を「出力参照」に分類できるか。2 回目の Scene 差分は 0 か |
| Q3 | 同じ入力で 2 回目を焼いた時、生成物の bytes、`.meta` の GUID、LightingData の sub-object の fileID、生成物の名前・数は変わるか |
| Q4 | 保存 hook（`SceneVolumeSaveHook` ほか）は宣言の外へ書くか。毎回書くか |
| Q5 | Bake 後に Scene を開き直した時、Scene → LightingData、LightingData → lightmap・reflection probe、Renderer → lightmap の割当は整合するか。1 回目と 2 回目の生成物を個別に（file 単位で）交換できるかの材料は何か |
| Q6 | `AssetDatabase.GetDependencies`（7 Scene）は S2 の静的閉包 REF と比べて何を足し、何を欠くか。入力と生成物の参照を区別できるか |
| Q7 | Q1〜Q6 から、Git・Unity・既存 OSM に委譲できる責務、Bake Pipeline 側に残る責務、A0 の仮説の維持・縮小・撤回は何か |

**この調査が答えないこと。** 2 回目の Scene 差分 0 は、Scene を省いて生成物だけを配れることの証明ではない。生成物の hash の違いは Bake の不正を意味しない。GUID・fileID の一致は、異なる Bake 結果を混ぜてよいことの証明ではない。`GetDependencies` は Bake の全計算依存ではない。1 回目と基準（6000.6.0f1 で焼いた出力）の差は、Unity の版と Bake の非決定性を分けられないので、環境差の効果の測定には使わない（S2 レビューの指摘）。

## 2. 対象と状態（run の前に固定）

`S = unity/Assets/SampleGame/InGame/InGameSession/Seasons`、`G = S/Spring`、`O = G/Spring_Lighting/Spring_Lighting`。役割と 38 path は S2 の [declarations.json](../../tools/Research/BakeS2/declarations.json) をそのまま使う（7 io Scene、入力 2、出力 10、各 .meta）。

**状態の区切り。** snapshot は `unity/` の Assets・ProjectSettings・Packages・UserSettings の全 file の SHA-256 と、`git status --ignored`（Library・Logs・Temp・csproj を除く）である。

| 状態 | いつ |
|---|---|
| S0 | Editor を起動する前（基準の checkout） |
| S0e | Editor 起動・7 Scene を開いた後、Bake の前 |
| B1a / B2a | Bake 完了の直後、保存の前 |
| B1b / B2b | 7 Scene を 1 件ずつ保存した後（Editor は開いたまま） |
| S1 / S2 | Editor を終えた後（1 回目 / 2 回目の完了状態） |

比較は、Q1 は S0→S1 と各段の間、Q2・Q3 は S0→S1・S1→S2・S0→S2、Q4 は Ba→Bb。2 回目は S1 の状態から Editor を起動し直し、同じ手順で焼く。入力・設定は触らない。

**手順（S-4c HANDOFF の B5 の 6〜8 を eval で行う）。** 窓ありの Editor（`-batchmode`・`-nographics` なし）を自分で起動する。`Spring_Cell_4_2` を Single で開き、残りの 6 Scene を Additive で開く（Active Scene は `Spring_Cell_4_2`）。`Lightmapping.BakeAsync()`（Lighting window の Generate Lighting と同じ非同期 Bake）で焼き、`bakeCompleted` で完了を記録する。開いている 7 Scene を `EditorSceneManager.SaveScene` で 1 件ずつ保存する（Save All・`SaveAssets` はしない）。未保存の Scene が無いことを確かめて `EditorApplication.Exit(0)` で終える。

## 3. 判定の規則（run の前に固定）

| 問い | 観測 | 答え |
|---|---|---|
| Q1 | 書込みが 7 Scene と `O/` の中だけ | 出力の宣言は `O/` 1 個と io Scene で足りる |
| Q1 | `O/` の外・7 Scene 以外に書込みがある | その path と書いた段を一覧にする。Bake Pipeline か Game に「許す書込み」の宣言が要る。段を特定できない書込みは「不明」と書き、宣言が要る側に数える |
| Q2 | 1 回目の Scene の変化が全て `sceneOutputKeys` | S2 の分類は妥当 |
| Q2 | `sceneOutputKeys` の外の欄が Bake で変わる | 分類の一覧が不足。欄名を足す候補にする（入力の変更と区別できない欄なら、その旨） |
| Q2 | 2 回目に Scene が変わる | Scene は毎回出力を含む。io の扱いは必須 |
| Q2 | 2 回目の Scene 差分が 0 | 「同じ入力の再 Bake で Scene は変わらない」とだけ言う。Scene を省いた配布の可否は Q5 で別に判定する |
| Q3 | 2 回目の生成物の bytes が 1 回目と同じ | この環境では再 Bake が bytes で再現する。hash の比較で「再 Bake の要否」を答えられる候補 |
| Q3 | bytes が違う | hash の一致で生成物の同一性を判定できない。違いの場所（どの file、大きさ）を記録し、Bake の不正とは扱わない |
| Q3 | GUID・fileID・名前・数が 1 回でも変わる | 参照の割当が Bake ごとに変わる。file 単位の差替えは参照を壊しうる |
| Q4 | 保存の段で宣言の外に書く | hook の副作用。書く path と、2 回目も書くかを記録する |
| Q5 | 開き直した後、全 Renderer の lightmapIndex が lightmap の数の範囲にあり、参照が全て解決する | 参照は整合 |
| Q5 | 欠落・範囲外・null がある | 不整合として path を記録する |
| Q5 | 1 回目と 2 回目で Renderer ごとの lightmapIndex・scaleOffset と LightingData の構造が同じ | file 単位の交換で参照は壊れない「材料」。内容の混在が安全とは言わない |
| Q5 | それらが違う | LightingData と lightmap は組でしか交換できない |
| Q6 | GetDependencies が REF に無い repo 内の資産を返す | S2 の REF の見逃しの実例として記録する |
| Q6 | GetDependencies が生成物（LightingData・lightmap）を返す | 依存 API は入力と生成物を区別しない。区別には役割の宣言が要る |

**停止条件**

- 1 回の Bake が 30 分を超えたら止めて記録する。同じ原因の失敗は調べて 1 回だけ再試行する。
- 入力・設定・製品コードを変える必要が出たら、変えずに記録して止める。
- Editor の終了 stall は [Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) に従う。自分で起動した Unity だけを、確かめてから止める。
- 追加の実験（VFX・Events を開いた Bake、旧版の Unity、Content Build、他の工程、全回帰）はしない。例外として、Q5 の材料が 2 回の観測で決まらない時に限り、Editor を閉じた状態で `O/` の中身を 1 回目の物に戻して開き直す試行を 1 回だけ行ってよい。
- 終わったら worktree を基準の状態へ戻す。生成物は commit しない。生の証拠は Artifact Storage の `evidence stage` で固定する。

## 4. 実行条件

（run の後に記録する）
