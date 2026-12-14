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

- 問い・判定の規則・停止条件は commit `50a27859` で固定し、その後に run した。run の後に問いと規則は変えていない。snapshot の `head` は全件 `50a27859` で、run 中の道具の修正（下の (1)〜(2)）は run の後に `30bc3299` として commit した。
- snapshot の `git status` は Library・Logs・Temp を除く定義だが、空白を含む path は git が `"` で囲むので前方一致から漏れ、Library の ignored の行が残っている。file の SHA-256 の比較は `unity/` の 4 dir だけを歩くので影響しない。
- 調査基準 develop `190f265a`。Unity 6000.6.9f1（`8c45277fb9c5`、`D:\UnityEditor\6000.6.9f1`）を `-projectPath` と `-logFile` だけで窓ありで起動した（`-batchmode`・`-nographics` なし）。Windows 11、AMD Ryzen 7 3700X（16 thread）、NVIDIA GeForce RTX 2070 SUPER、Direct3D 11。Packages は基準の lock のまま（URP 17.6.0）。
- 隔離: 既存の Claude 用 worktree（Library は温まった状態、git 管理外の差分なし、LFS の実体あり）を develop に揃えて使った。main checkout と人間の Editor には触れていない。Editor は 2 回起動し、どちらも自分で起動したものを `EditorApplication.Exit(0)` で終え、process と `Temp/UnityLockfile` の消滅をその場で確かめた（終了 stall なし。この確認の出力は bundle に入っていない。exit の eval の応答は既知の「Invalid response format」）。
- 実効設定（`probe` の読み取り）: `Spring_Representative.lighting` は bakedGI on、realtimeGI off、autoGenerate off、Lightmapper ProgressiveCPU、Subtractive、解像度 0.5、最大 512、direct 32 / indirect 64 / environment 64、OpenImage denoiser、XAtlas packing。GraphicsSettings は `m_DefaultLightBaker: 0`、lightmap の stripping は既定。Editor log は設定の読込で `LightingSettings: switching bake backend from 2 to 1.` を出した（意味は調べていない）。
- GI cache（`%USERPROFILE%\AppData\LocalLow\Unity\Caches\GiCache`）は消していない。S0 で 180 file（最新 2026-09-24）、1 回目の後 182 file、2 回目の後も 182 file だが bytes と最新時刻が変わった（2 回目も書込みがあった）。**cache が当たったかは確かめていない**（hit を示す log は無い）。所要は marker の時刻差で 1 回目 17.1 秒、2 回目 13.5 秒、log の `LightBaker bake took` は 11682.83 ms と 9852.80 ms。cache を空にした Bake は測っていない。
- 再実行: 手順は §2。観測の道具は `tools/Research/BakeS1/`（`bake_s1_probe.py` の snapshot・diff・collect・scene-diff・deps・inspect-diff、`invoke-eval.ps1` と `eval/*.csx`）。
- run 中に直した不具合（判定の規則は変えていない）: (1) `tools/unity-editor.cmd` は cmd.exe の 8191 字の上限で長い eval を送れないので、同じ wrapper の `tools/unity-editor.ps1` を pwsh から直接呼ぶ形にした。(2) `inspect` が LightingData の path を基準の `O/` に固定していたので、今の LightingData から引く形にした（B1b を取り直した）。(3) 1 回目の待機の loop が完了 marker を別の dir で待ち続けたので止めた（Bake 自体は 17 秒で完了していた）。(4) PowerShell の変数名の衝突（大小文字の区別なし）で、2 回目の起動直後の snapshot を取り損ねた。Scene を開いた後の S1e は取れている（S1 → S1e は UserSettings の layout だけが変わった）。
- 生の証拠（snapshot 10 件、3 状態の対象 file の写し、eval の code と応答、Editor log 2 件、diff）は Artifact Storage の `evidence stage` で固定した（task `bake-s1-lighting`、231 file、base `190f265a`、head `30bc3299`、`locality: local`）。取得案内は owner の手元の取得案内の置き場（`handoff-guides/bake-s1-lighting`）に置いた（PR のコメントには置いていない）。別 process の fetch で manifest と全 entry の照合が通ることを確かめた。
- 終わった後、worktree の tracked な差分と新しい dir を消し、基準の状態に戻した。残るのは git 管理外の `unity/UserSettings/`（`EditorUserSettings.asset` と Editor の layout）と Library だけである。

## 5. 観測結果

### 5.1 書込みの範囲（Q1）

| 段 | 書かれた file（`unity/` の 4 dir の全 file の SHA-256 で比較） |
|---|---|
| Editor 起動（S0 → S0L） | `UserSettings/Layouts/default-6000.dwlt`（git 管理外） |
| 7 Scene を開く（S0L → S0e） | なし。ただし `ProjectSettings/QualitySettings.asset` が開いた直後から Dirty（2 回の起動とも）。Dirty は 2 回とも Bake の後に消えた（log に Bake 中の QualitySettings の再 import がある）。file は書かれていない（mtime も不変） |
| 1 回目の Bake（S0e → B1a） | **新しい dir `G/Cells/Spring_Cell_4_2/Spring_Cell_4_2/` に 20 file と dir の `.meta` を追加。基準の出力 `O/` の 20 file（LightingData・lightmap 8・ReflectionProbe と各 `.meta`）を全て削除。** `UserSettings/EditorUserSettings.asset`（git 管理外）。7 Scene は Dirty（file は未変更） |
| 保存（B1a → B1b） | 7 Scene だけ |
| Editor 終了（B1b → S1） | `UserSettings` の layout（と `HierarchyWindow.settings` の mtime）。どちらも git 管理外 |
| 2 回目の Bake（S1e → B2a） | 新しい dir の LightingData と lightmap 5 枚の bytes が変わった。残りの 14 file（`.meta` 10、dir の png 3、ReflectionProbe）も同じ bytes で書き直された（mtime が変化）。名前・数は不変。Scene は Dirty にならなかった |
| 保存（B2a → B2b） | なし。7 Scene は Dirty でなく、`SaveScene` は true を返したが file は書かれなかった（mtime 不変） |
| Editor 終了（B2b → S2） | `UserSettings` の layout だけ |

- **出力先は Bake 時の Active Scene（`Spring_Cell_4_2`）の `<dir>/<名前>/` と一致した。** 観測は Active Scene 1 通りの Bake 2 回だけで、他の Active Scene の場合は §7 の追試で確かめる。制作手順（S-4c HANDOFF B5 の 6）どおり `Spring_Cell_4_2` を Single で開いてから残りを足すと、Active Scene は `Spring_Cell_4_2` になり、出力は `<その Scene の dir>/<Scene 名>/` に作られた。基準の出力は `Spring_Lighting/Spring_Lighting/` にあるので、採用した 2026-09-24 の Bake は Active Scene を `Spring_Lighting` にして焼いたと推定する（実行はしていない）。**書かれた手順と、commit された出力の位置が食い違っている。** Active Scene は手順にも S2 の宣言にも現れない入力である。
- Unity は、Scene が参照していた古い LightingData の組を、新しい場所へ書いた時に**削除した**。古い dir 自体と dir の `.meta` は残った。git では 20 file の削除と 21 file の未追跡として現れる。
- SceneResource（`Spring_Cell_4_2.asset` 等）、Addressables、ProjectSettings、Packages、他の Scene への書込みは 2 回とも無かった。以上は `unity/` の Assets・ProjectSettings・Packages・UserSettings の中の観測で、Library・Logs・Temp・GI cache・`%APPDATA%` の Editor layout（log に保存の記録がある）は観測の外である。

### 5.2 Scene の serialized field（Q2）

| 比較 | 7 Scene の変化 |
|---|---|
| S0 → S1（1 回目） | 各 Scene で 1 欄だけ: `LightmapSettings.m_LightingDataAsset` の **guid** が `0f7e7f4f…`（旧 LightingData）→ `be4c58b9…`（新）。**fileID は同じ**（Scene ごとに `112000002`〜`112000014` の 7 値）。S2 の分類で 7 件とも「出力参照だけ」 |
| S1 → S2（2 回目） | 7 Scene とも差分 0（Bake 後に Dirty にもならなかった） |

- `sceneOutputKeys` の外の欄は変わらなかった。Renderer の `m_LightmapIndex` 等は Scene の file では変わらず、Bake の割当は LightingData の側に入る。今回の観測では `m_LightingDataAsset` 以外の key は使われていない（一覧が過剰かは判定できない）。
- 1 回目の Scene の変化は、出力の場所が変わって LightingData が作り直されたことによる。同じ場所に焼き直した 2 回目では Scene は変わらなかった。

### 5.3 生成物の再現性（Q3）

`O1 = G/Cells/Spring_Cell_4_2/Spring_Cell_4_2/`。S0 は基準の出力（6000.6.0f1 で焼いた）。

| file | S0 → S1 | S1 → S2 | S0 → S2 |
|---|---|---|---|
| LightingData.asset（24,753 bytes） | ≠（大きさ同じ） | ≠（大きさ同じ） | ≠ |
| Lightmap-{0..3}_comp_light.exr | ≠（数 bytes〜250 bytes の大きさの差） | ≠ | ≠ |
| Lightmap-0_comp_dir.png | ≠ | ≠ | **=** |
| Lightmap-{1,2,3}_comp_dir.png、ReflectionProbe-0.exr | = | = | = |
| 10 個の `.meta` | guid の行だけ ≠（他の行は同じ） | **=** | guid の行だけ ≠ |

- **同じ環境・同じ入力・GI cache が当たった状態でも、LightingData と color の lightmap の bytes は毎回変わった。** 2 回目の `Lightmap-0_comp_dir.png` は基準（旧版の Unity）と bytes が一致し、1 回目とは違う。したがって S0 と S1 の差を Unity の版の効果とは読めない（§1 のとおり）。生成物の hash の一致で「同じ Bake か」「焼き直しが要るか」は答えられない。
- 同じ場所への 2 回目では、名前・数・GUID・LightingData の sub-object（main 1、Scene ごとの `LightingDataAsset` 7、`LightProbes` 1 の計 9、localId 不変）・lightmap の割当は全て不変。
- 場所が変わった 1 回目では、GUID は全て新しくなり、sub-object の localId は同じだった。

### 5.4 保存 hook（Q4）

- `SceneVolumeSaveHook` による書込みは 2 回とも無かった。1 回目の保存で hook が呼ばれたかは log に無い。2 回目は Scene が書かれず、hook は発火していない可能性が高い。Q4 の「毎回書くか」に答える材料は 1 回分である。repo の Editor code で `sceneSaved` 等の保存 hook はこれ 1 つだった。
- code を読んだ範囲の事実（実行はしていない）: 体積が変わった時だけ SceneResource を書き、`AssetDatabase.SaveAssets()` を呼ぶ。これは project 全体の Dirty な asset を保存する。今回は起動直後から Bake までの間 `QualitySettings` が Dirty だったので、その間に体積の変わる保存（Renderer や Scene の配置を動かした後）をした場合に限り、宣言の外の書込みが起こりうる。

### 5.5 参照関係（Q5）

- 開き直した後（S1e）、7 Scene は全て新しい LightingData の自分の sub-object（`LightingData-0`〜`6`）を指し、各 sub-object の `m_Scene` は対応する Scene を指した（Scene ↔ LightingData の相互参照）。基準の LightingData（S0e、旧 `O/`）の `GetDependencies(…, false)` は lightmap 8 枚・ReflectionProbe・7 Scene を返した。新しい LightingData にはこの問い合わせをしていない（`deps.csx` が旧 path に固定していた）。7 Scene からの recursive の依存に新しい lightmap 8 枚と ReflectionProbe が出たので、同じ構造だと推定する。LightingData の main object は `SerializedObject` で中身を読めない（型 `Object`）。
- lightmap は Scene ごとに分かれた: `Lightmap-0` = `Spring_Cell_4_2`、`1` = `Spring_Environment_4_2`、`2` = `Spring_Environment_5_2`、`3` = `Spring_Cell_5_2`。Lighting 3 Scene は lightmap を持たない（Light だけ）。ReflectionProbe-0.exr は Scene に ReflectionProbe component が無く、環境の反射と推定する。Light probe は 0 個。
- ContributeGI の Renderer 17 件の `lightmapIndex` は全状態で lightmap の数（4）の範囲にあり、null の lightmap は無かった。`LightmapSettings.lightmaps` の全体の並びは Scene を読んだ順で変わる（Bake 直後と開き直した後で 2 と 3 が入れ替わる）が、各 Renderer が指す file 名と `scaleOffset` は S0e（旧版で焼いた基準）・B1b・S1e・B2b の全てで同じだった。**atlas の詰め方は 3 回の Bake で同じだった。**
- 交換の材料: 同じ場所に焼き直した 1 回目と 2 回目の組は、file 名・GUID・fileID・割当が同じなので、**出力 dir を丸ごと**入れ替えても Scene からの参照は解決すると推定する（入れ替えは試していない）。LightingData の構造の比較は、sub-object の型・名前・`m_Scene` と depth 3 以下の値に限る。一方 LightingData は 7 Scene 分を 1 file に持ち、中身の差（bytes の差の意味）は読めない。1 Scene 分だけ、あるいは LightingData と lightmap を別の Bake から組み合わせる交換は、file の単位で分けられず、安全とも言えない。§3 の例外の試行（`O/` の巻き戻し）は、材料が 2 回の観測で決まったので行っていない。

### 5.6 S2 の静的閉包（REF）と `GetDependencies`（Q6）

| 項目 | REF（S2、基準） | `GetDependencies(7 Scene, recursive)` |
|---|---|---|
| 件数 | repo 内 10 資産 + repo 外 guid 6 | 24 資産（所要 0.44 秒、2 回目以降 5〜6 ms） |
| repo 内の入力 | 7 Scene、設定、材質 | 同じ（S0e での比較で見逃し 0、REF にだけある物 0。B1b・B2b では LightingData が新しい path に移るので REF の旧 path は出ない） |
| 生成物 | LightingData だけ（binary の中は辿れない） | LightingData、lightmap 8、ReflectionProbe（LightingData の中の参照まで辿る） |
| repo 外 | guid だけ（6） | package の 5 件を path で: URP の `Lit.shader`・`UniversalAdditionalLightData.cs`・`AssetVersion.cs`、Core RP の `Volume.cs` と icon。built-in の 2 guid（`0000…e000…`、`0000…f000…`）は出ない |

- S2 で同定できなかった repo 外の 4 guid は、URP と Core RP の script と shader だった。
- **依存 API は入力と生成物を区別しない。** LightingData → Scene の逆参照もあるので閉包は循環する。区別には出力の役割の宣言（どの dir が出力か）が要る。出力の場所が Active Scene で動くので、宣言は固定の path でなく「LightingData の置き場」を指す必要がある。
- 依然として見えない計算依存: Unity の版、GraphicsSettings・QualitySettings（`m_DefaultLightBaker` 等）、built-in の mesh と Lightmap Parameters、Active Scene と開いている Scene の集合、GI cache、GPU・driver・CPU。どれも `GetDependencies` には出ない。

## 6. 判定と責務（Q7）

### 6.1 §3 の規則に当てた答え

| 問い | 該当した規則 | 答え |
|---|---|---|
| Q1 | 外に書込みがある | 出力の宣言を `O/` の固定 path にすると、Active Scene が違うだけで宣言の外へ書き、宣言の中を消す。今回の観測（`unity/` の 4 dir、Active Scene 1 通り、Bake 2 回）では、**書込みは「7 Scene + Active Scene の dir の出力 dir 1 個（+ dir の `.meta`）の作成」と「Scene が参照していた旧出力の組の削除」で、段は Bake。** 保存 hook と Editor の終了は git 管理の file へ書かなかった。git 管理外の `UserSettings` は毎回書かれる。Library・GI cache 等は観測の外 |
| Q2 | 1 回目の変化が全て `sceneOutputKeys`、2 回目の差分 0 | S2 の分類は今回の範囲で妥当。同じ場所への再 Bake では Scene は変わらない。Scene を省いた配布の可否は Q5 のとおり別の問い |
| Q3 | bytes が違う、GUID・fileID・名前・数は同じ場所なら不変 | 同じ入力でも bytes が変わるので、出力の hash から入力の同一性や再 Bake の要否（鮮度・意味の再現性）は判定できない。hash は file の bytes の同一（採用した出力から変わったか、転送で壊れていないか）を示す道具としては使える。構造（名前・GUID・fileID・割当・atlas）は同じ場所なら再現した。根拠は同じ機械・同じ版・cache を消さない 2 回の観測だけである |
| Q4 | 保存の段で宣言の外に書かない | 今回は副作用なし（材料は 1 回目の保存の 1 回分）。体積が変わる保存の `SaveAssets` は未確認（§6.5） |
| Q5 | 参照は整合、構造は 1 回目と 2 回目で同じ | 出力 dir を組で交換する材料はある（交換は実行していない。GUID 等の一致は参照の整合の材料に留まる）。1 Scene 分・file 単位の混在は、LightingData が 1 file に 7 Scene 分を持つので分けられない |
| Q6 | GetDependencies が生成物を返す、REF の見逃しの実例は無い | REF の repo 内の入力は全部一致した。API は生成物と package を足すが、入力と出力を区別せず、環境の計算依存は出ない |

### 6.2 委譲できる責務

| 責務 | 委譲先 | 根拠 |
|---|---|---|
| 生成物の配置・命名・GUID の維持・古い組の削除 | Unity（同じ Active Scene で焼く限り） | §5.1、§5.3 |
| Scene ↔ LightingData の相互参照、Renderer → lightmap の割当 | Unity（LightingData の中） | §5.5 |
| 入力と出力の版の比較、出力の欠落・移動・削除の検出 | Git（S2）。今回の Active Scene の違いも、20 file の削除と未追跡の追加として `git status` にそのまま出た | §5.1 |
| 入力の閉包の列挙（repo 内と package） | `AssetDatabase.GetDependencies`（安い）と S2 の REF（Unity なし） | §5.6 |
| Scene の変化の分類 | S2 の `sceneOutputKeys`（今回は `m_LightingDataAsset` だけが動いた） | §5.2 |
| 保存の副作用 | 既存 OSM の hook は、体積が変わらない限り書かない | §5.4 |

### 6.3 Bake Pipeline（または Game の手順）に残る責務

1. **出力の置き場を決める入力（Active Scene）を固定し、確かめること**（§5.1 の観測と §7 の追試に依存する）。 書かれた手順では再現しない。最小の形は「Bake の前に Active Scene を宣言どおりにする」か「Bake の後に、出力が宣言した dir にあり、git 上で宣言の外の削除・追加が無いことを見る」の 1 行の検査で、共通基盤は要らない。
2. **鮮度を入力の版で判定すること。** 出力の bytes が毎回変わるので、出力の hash を鮮度の判定に使う仕組みは役に立たない（完全性・転送の検証の hash は別）。鮮度は S2 の「採用 commit と入力の pathspec」で扱え、鮮度のための独自の digest 台帳は要らない。入力の版の一致は、依存と環境（§5.6 の見えない計算依存）を捉えた範囲での指標で、Bake の正しさの保証ではない。
3. **依存の結果に役割を付けること。** `GetDependencies` を使うなら、出力 dir の宣言で生成物を除く。
4. **出力の組を単位に扱うこと。** 交換・配布・巻き戻しは出力 dir 全体と 7 Scene の参照の組で行う。1 Scene 分を他の Bake と混ぜる機構は作らない（禁止で足りる）。
5. **見えない環境の方針。** Unity の版、ProjectSettings、GI cache、GPU は、Git の差か宣言でしか扱えない（S2 §6.3 と同じ）。

### 6.4 A0 の設計仮説

| A0 の事項 | 判断 | 根拠 |
|---|---|---|
| Scene は入力兼出力（A0 §8 の「入力にも出力にもなる Scene」） | **維持、ただし縮小。** 出力として動くのは `m_LightingDataAsset` の guid 1 欄だけで、それも出力の組が作り直された時だけ。A0 §8 の前後比較の仕組みは、S2 の key の分類で代えられる | §5.2 |
| 出力 folder 1 個の独立 file（第三レビューの S1 の表の 1 行目） | **条件付きで維持（§5.1 の推定と §7 の追試に依存）。** Active Scene を固定した時に限る。固定しないと宣言の外へ書き、宣言の中を消す（第三レビューの表の 4 行目「宣言の外に書込み」にも該当） | §5.1 |
| 出力の digest・hash の対応表で同一性や鮮度を扱う（A0 §8〜§9 の記録） | **縮小。** 鮮度と意味の再現性の判定には使えない（同じ入力でも bytes が変わる）。成果物の完全性・転送の検証・同じ bytes の識別に hash を使うことは否定しない。鮮度は入力の版で扱う。ただし入力の版の一致は、依存と環境を十分に捉えた時の鮮度の指標で、Bake の正しさの保証ではない | §5.3 |
| A0 §10.1「1 root を置換し残り 6 root を base」の照合案 | **縮小（照合ではなく禁止）。** LightingData が 1 file に 7 Scene 分を持ち、1 root 分を file 単位で分けられない。組の丸ごとの交換は、同じ場所への再 Bake なら参照を壊さない材料がある | §5.5 |
| `GetDependencies` を入力の台帳にする | **縮小。** repo 内の入力の列挙には使えるが、生成物と package を混ぜ、環境の依存を返さない。役割の宣言と併用する観測に留める | §5.6 |
| 保存 hook の書込みの波及（A0 §11.1） | **維持（未確認の範囲を縮小）。** Bake と保存だけなら波及なし。体積の変わる保存の `SaveAssets` は残る | §5.4 |
| 案 C（工程と成果物の管理の共通化） | 本 spike は採否を決めない。今回の残る責務（§6.3）は 1 行の検査と手順の固定で、共通基盤の需要の証拠にはならなかった | §6.3 |

### 6.5 未確認事項

| 事項 | 重要性 | 理由 |
|---|---|---|
| Active Scene を `Spring_Lighting` にした Bake が `O/` に書き、guid を保つか | 済（§7） | 1 回の Bake で確かめた。`O/` に書き、GUID と Scene の参照を保った |
| 体積が変わる保存で `SaveAssets` が宣言の外（QualitySettings 等）を書くか | 中 | 照明の作業で配置を動かすと起こりうる。今回の 2 回では体積が動かなかった |
| GI cache の無い Bake の bytes と所要 | 中 | 2 回とも cache が当たった。cache の有無で構造（atlas、割当）が変わるかは見ていない |
| LightingData の bytes の差の中身 | 中 | 組の交換の安全性の判断に要る。中身は `SerializedObject` で読めなかった |
| 組を丸ごと交換した後の Play・Player のロード | 中 | 参照の解決は Editor でだけ見た。Content Build と Overlay の経路は対象外 |
| 別の GPU・machine・Unity の版での構造の再現 | 中 | atlas は旧版の Bake と同じだったが、1 台の観測 |
| VFX・Events の Scene を開いたまま焼いた時 | 低 | 開いている Scene の集合が入力になるかの確認。S2 レビューの指示どおり追加しなかった |
| `EditorUserSettings.asset` が Bake で何を書いたか | 低 | git 管理外。中身を見ていない |
| 実 `transport.json` と S2 の `match-manifest` | 低 | 手元の有無を探していない。本 spike の問いには要らない |

### 6.6 未決事項

なし。

## 7. 追試 S1b: Active Scene を `Spring_Lighting` に固定した Bake

PR #295 のレビュー（issuecomment-7713905067）の指示で、§6.5 の 1 行目だけを追試する。§5〜§6 の 2 回の結果は変えない。

### 7.1 問い・判定・停止条件（run の前に固定）

| # | 問い |
|---|---|
| R1 | 7 Scene を §2 と同じ順で開いた後に `SceneManager.SetActiveScene(Spring_Lighting)` は成功するか。実効の Active Scene と実効の LightingSettings（`Lightmapping.TryGetLightingSettings`、Scene ごとの `GetLightingSettingsForScene`）は何か。Active が `Spring_Cell_4_2` の時（§4）と違うか |
| R2 | Bake は基準の出力 dir `O/` に書くか。他の dir に生成・削除するか |
| R3 | `O/` の 10 個の `.meta` の GUID と、7 Scene の `m_LightingDataAsset` の guid・fileID は保たれるか |
| R4 | 7 Scene のどの欄が変わるか。開き直した後、参照は解決するか（§5.5 と同じ読み取り） |

| 観測 | 答え |
|---|---|
| `O/` に書き、GUID と Scene の参照が保たれ、Scene の変化が出力参照だけか 0、`O/` と 7 Scene の外（git 管理）の書込みが無い | §5.1 の推定を確認。Active Scene の指定を、現行の代表 Bake の記述（Architecture §24 §9.1。S-4c HANDOFF は harvest 済みで現行の手順文書は無い）へ最小で足す |
| `O/` に書くが GUID か Scene の参照が変わる | 置き場は確認、GUID の維持は否定。手順の修正は置き場だけに限り、GUID が変わる事実を記録する |
| `O/` 以外に書く、`SetActiveScene` が失敗する、実効の設定が §4 と違う | 推定は未確定。事実を記録し、手順は直さない |

停止条件: Bake は 1 回だけ。期待と違っても、設定を変えた再試行や追加の Bake はしない。1 回 30 分で止める。自分で起動した Editor だけを操作する。開始は基準 `190f265a` の tracked な状態（旧 `O/` と `.meta` がある）で、git 管理外の `UserSettings` と Library、GI cache（S1 の 2 回の Bake の分が増えている）は S1 の後のまま。終わったら基準に戻し、生成物は commit しない。証拠は S1 と別の bundle として stage する。

### 7.2 実行条件

- 問い・判定・停止条件は `ffa108b0` で固定し、その後に run した。開始の tracked な状態は基準と同じ（S0 と比べて git 管理外の `UserSettings` 2 file だけが違う）。GI cache は S1 の後の 182 file のまま。
- Editor を自分で起動し（PID 8372）、§2 と同じ順で 7 Scene を開いてから `SetActiveScene(Spring_Lighting)` を呼んだ。Bake の直前に他の session の Unity の run が重なって OS の commit charge が尽き、Bake を送れなかった。他の Unity が 0 個で空きが 4 GB を超える状態が 3 分続くのを待ってから、同じ Editor・同じ開いた状態で Bake を 1 回だけ送った（待つ前と後の snapshot T0e・T0f は file の sha・size・mtime まで同じ）。Bake を送れなかったことと、メモリが尽きた状態は bundle に記録が無い（T0e から Bake の送信まで約 21 分空いている）。待機中に同じ worktree へ docs だけの commit（`0e35349a`）を入れたので、T0f 以降の snapshot の `head` は `0e35349a` である（`unity/` には影響しない）。
- 保存は §2 と同じ（7 Scene を 1 件ずつ）。Editor を終え、もう 1 回起動して 7 Scene を開き、Active を同じにして読み取り、終えた。2 回の終了とも process と `Temp/UnityLockfile` の消滅を確かめ、記録を bundle の `logs/exit-check.txt` に入れた。
- 証拠は S1 と別の bundle として `evidence stage` で固定した（task `bake-s1-lighting`、157 file、head `0e35349a`、`locality: local`、別 process の fetch が passed）。取得案内は `handoff-guides/bake-s1-lighting` の `evidence-s1b.json`。終わった後、tracked な差分を戻した。

### 7.3 結果

| 問い | 観測 |
|---|---|
| R1 | `SetActiveScene` は true。Active は `Spring_Lighting`。実効の LightingSettings は切替の後で全体・7 Scene のどれも `Spring_Representative.lighting`（ProgressiveCPU・bakedGI on・realtimeGI off・Subtractive・0.5・512・autoGenerate off）。切替の前（Active が `Spring_Cell_4_2`）の全体の実効値も同じだった（activate-3 の before）。Scene ごとの値は切替の後にだけ読んだ。§4 の S1 の probe は Scene を開く前に読んだ値で、これとも同じ。切替で Scene は Dirty にならなかった |
| R2 | Bake は `O/`（`Spring_Lighting/Spring_Lighting/`）に書いた。所要は marker の時刻差で 15.8 秒、log の `LightBaker bake took` は 10482.34 ms。`unity/` の 4 dir で、他の dir の生成・削除は無かった。git 管理の変化は `O/` の 6 file（LightingData と lightmap 5 枚の bytes）だけで、残りの `O/` の 14 file は同じ bytes で書き直された（mtime の変化）。保存と Editor の終了・再起動は git 管理の file を書かなかった |
| R3 | `O/` の 10 個の `.meta` は bytes まで基準と同じ（GUID 不変）。7 Scene の `m_LightingDataAsset` は guid・fileID とも基準のまま |
| R4 | 7 Scene は Bake の後に Dirty にならず、file の差分は 0。開き直した後（T1e）、各 Renderer が指す lightmap の名前と `scaleOffset`、LightingData の sub-object（9 個、localId 不変）、7 Scene の参照は基準（T0e）と同じで、範囲外の index・null は無かった。`LightmapSettings.lightmaps` の並びと LightingData の `m_Scene` の実行時の ID は Editor の session ごとに変わるので、比較から外した |

bytes の比較（基準 S0 の `O/` と、S1b の `O/`）: LightingData と `Lightmap-{0..3}_comp_light.exr` は 4 つの Bake（基準・S1 の 2 回・S1b）で全て違った。`Lightmap-0_comp_dir.png` は S1b と S1 の 1 回目が同じ bytes で、基準と S1 の 2 回目が同じ bytes だった。`Lightmap-{1,2,3}_comp_dir.png` と ReflectionProbe-0.exr は 4 回とも同じ。

### 7.4 判定

§7.1 の 1 行目に当たる。**Active Scene を `Spring_Lighting` にすると、Bake は commit 済みの `O/` に書き、GUID と 7 Scene の参照を保ち、Scene を変えない。** §5.1 の推定（採用した Bake は Active を `Spring_Lighting` にした）と矛盾しない。規則どおり、現行の代表 Bake の記述（Architecture §24 §9.1）に Active Scene と出力の置き場の 1 行を足した。S-4c HANDOFF（harvest 済み）の B5 は歴史の記録として書き換えない。

この結果で §6 のうち次が変わる。

- §6.3 の 1（Active Scene の固定と確認）は、手順として成立することが確かめられた。S1 の 1 例では置き場の誤りが git の削除と未追跡の追加として現れたので、「Bake の後に git の変化が `O/` の中だけか」を見る検査で検出できる見込みがある（git 管理外への書込みは見えない。今回の git の変化は `O/` の 6 file だけだった）。
- §6.4 の「出力 folder 1 個の独立 file」は、Active Scene を `Spring_Lighting` に固定すれば、この 1 例で成り立った。
- 観測は Active Scene 2 通り（`Spring_Cell_4_2` で 2 回、`Spring_Lighting` で 1 回）。他の Active Scene、他の Scene の組では確かめていない。

### 7.5 追試の独立監査

追試の bundle（157 entry）と S1 の bundle（231 entry）を、追試の結論を持たない担当が取得し、全 entry の hash、snapshot の差分、7 Scene の raw YAML、`.meta`、Renderer → lightmap の名前、4 回の Bake の bytes、§7.1 の固定の時刻（`ffa108b0` の commit は Editor の起動より前、§7.1 の本文は run の後も不変）を計算し直した。§7.3 の数値は全て一致した。指摘に従い、R1 の比較の出典、待機の記録の有無と snapshot の head、R4 の比較から外した値、§7.4 の検査の言い方、§24 の 1 行の範囲を直した。
