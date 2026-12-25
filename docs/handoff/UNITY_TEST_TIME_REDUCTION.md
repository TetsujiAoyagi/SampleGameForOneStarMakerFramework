# Unity テストの時間を実際に減らす: 候補の比較と最初のスライス（K5 凍結版・K2 初稿）

## 0. メタデータ

- type: `slice`（§1〜§2.4 は候補の比較を含む A0。§2.5 が凍結した最初のスライス K5、§2.6 が次のスライス K2 の A1 初稿）
- status: `D`（判定 C は GO。Phase D の削除前 HANDOFF を保存・引渡し後、harvest と最終 head 固定へ。K2 は未凍結の A1 初稿）
- branch: `claude/unity-test-shortening-a0`（PR #349、base は `develop`。Workflow task は `unity-test-shortening-a0`）
- implementation base commit: `5249e79ec44a696f792715bf833c4345dd6f2bb2`（`develop`、#347 のマージ commit）
- implementation head commit: `3df33c66aa610b268924052c71de0a96df8176a3`
- A3 凍結記録: owner（root）、2026-12-25、**revision 3 の K5 だけ**（対象 `e560b6f84ca05d59568f0c2019093ac4d07b789e` の §2.5、§3〜§5 の K5 分。全回帰ゲートの適用除外を含む）。同版 §0 の owner 指示どおり外部計画レビュー 2 巡目を反映し、A2 の 2 件で範囲・不変条件・適用除外に変更がないことを確認した（§5.1）。K2 以下は未凍結。
- A3 後の例外承認・決定記録: 例外承認なし。2026-12-25 の外部実装レビューの所見、適用版と処置は §7。
- risk: `normal`（K5 は既存の launcher を待つ 3 行と offline test 1 件に限る。並行数・停止手順・製品は変えない）
- owner: root
- created: 2026-12-25
- expires: 2027-02-28、または K5 の Phase D で K2 初稿を後続に引き継いだ時点
- harvest to: [検証の層 program](VERIFICATION_LAYERS_PROGRAM.md) の §2.1・§8・R1（時間の内訳と回収の見立て）、[Harness README](../../tools/Harness/README.md)（内訳の読み方を恒久にする場合）
- Phase A snapshot の取得案内・状態: 同一 PC の引渡し案内 `unity-test-shortening-a0 / k5-a3-r3`（A → B・C）。B と発見 C の別 session で取得・閲覧確認済み。package hash、manifest の内容 hash、凍結 commit `64b2714992feeb855cda26038135a27ac8e90319` の本書と照合した。Git 外の期待値・照合 script はない。
- Phase B result の取得案内・状態: 同一 PC の引渡し案内 `unity-test-shortening-a0 / k5-b-r3`（B → 発見 C・判定 C）。ローカル固定済み（未昇格）。B の読戻しに加え、発見 C の別 session で収録 19 ファイルの取得・閲覧、manifest と固定差分を確認済み。
- 判定 C evidence bundle（判定 C → D）: 同一 PC の引渡し案内 `unity-test-shortening-a0 / k5-c-r3`。ローカル固定（未昇格）。Phase D の別 session で期待 package SHA-256、manifest と必須 16 ファイルの取得・閲覧を確認済み。独立レビュー・証拠の監査はそれぞれ省略（`risk: normal`、§5）。C' blind bundle は対象なし。
- 引継ぎ票:
  - 次の Phase・役割: **Phase D の進行担当**。A・B・C の取得確認を再利用し、最終所見とこの HANDOFF の保存・引渡しを確かめてから恒久知見と K2 初稿を移す。
  - 読む範囲: §0、§1、§2.5、§3〜§7 の K5 分。§5.1 は採否の記録。
  - 必要な権限: 同一 PC の Artifact Storage、Git、PR 更新。マージには最終 head に対する owner の承認、通常の task 終了には信頼済みの完了指示が必要。
  - 停止規則: 必須内容を引き渡してから HANDOFF を削除する。新しい Unity run は足さない。未引渡しの原証拠と他の作業領域は保全する。
  - 対象は K5 のみ。K2 の入口の測定・実装・凍結は別途扱う。

### 実測の方法（この文書の数値の出どころ）

- **対象。** この PC の checkout に残っていた `run-tests.ps1` の invocation directory（`step.json`・`unity.log`・`results.xml`・`run-slot.json`）。`step.json` と `unity.log` の両方が読めた 379 run（重複を除いた数。2026-10-18〜12-24、主 checkout と、検証用・作業用の worktree）。Unity の追加起動は 0 回。
- **区間の切り方。** `step.json` の `process.startedAt` → `unity.log` の `##utp:{"type":"ProjectInfo"}` の `time`（project の読込の完了。初回 import・再コンパイル・domain reload を含む）→ `timing.xmlStartedAt`（test の run の開始）→ `timing.xmlEndedAt` → `process.endedAt`。以下、順に「読込」「開始待ち」「test 本体」「終了」と呼ぶ。読込の内訳は同じ log の `Asset Database refresh time` と `compile time=` の行で読む。順番待ちは `run-slot.json` の `waitedSeconds`（古い run には無い）で、上の区間に入らない。
- **限界。** 保存されていた run だけで、全数ではない（Scenario の run の root と、削除済みの worktree の分は無い）。同じ時刻に他の Unity が動いていたかは区別していない。強制停止した run と自然終了した run を、終了の秒数だけでは区別していない（`watch-summary.json` と照合していない）。「開始待ち」の中身は log の行に時刻が無く、これ以上切れない。集計の script は scratch で、git に入れていない。379 run の集計は候補選定の参考で、K5 の判定には使わないため凍結対象から外した。
- **#346 の 3 case。** 原記録は今回も取得していない。671・61・52 秒は提示の概数のままで、下の区間の値は別の run からの類推である。この session の非仮想化の process からは `pwsh tools/workflow-task.ps1 status -Task unity-fake-null` が `ended`・version 2 を返した（#347 の `store-not-migrated` は実行した process の条件による）。取得には task の `resume`（信頼済みの Decision）と取得案内が要り、今回は行っていない。

## 1. 目的と対象外

- 目的: OneStarMaker の Unity テストに掛かる時間を、受け入れ条件の証拠と全回帰ゲートを保ったまま、実際に減らす。根は「Unity が要らない test を Unity で流さない」事で、そこまでの距離を実測で示し、今すぐ減らせる所から減らす。
- 利用者: OSM を変更して証拠を取る担当（人と AI）と、凍結とマージを判断する owner。
- 対象外: #346 の凍結済みの条件と判定の変更。全回帰ゲートの規則（[flow.md](../../.agents/skills/osm-workflow/references/flow.md#全回帰ゲート)）の変更。合否の正本を Unity から .NET へ移す事（検証の層 program の V4。owner が保証の形を決める）。Phase A での実装と Unity の起動。
- UC ごとの利用者の入力: なし（利用者の操作を増やさない。担当が流すコマンドは今のまま）。

### 現況

- [#347](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/347) は調査だけで、時間は減っていない。結果は [UNITY_TEST_TIMING_STUDY.md](UNITY_TEST_TIMING_STUDY.md) §6（AC1 不成立、短縮上限不明、compiler action は観測不足、AC4 未判定）。
- 検証の層 program の R1 は「patch の run と限定 run の、test 以外の時間を減らせるか」で、材料は timeout（180 秒）と見張りの確認の間隔だった。根（Unity が要らない test を外す）は同じ program の V0〜V4 で、V4 の採用まで Unity の run は 1 回も減らない。
- [PR #268](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/268)（Unity 側の test を .NET で流す道具）は Draft のまま閉じている。branch `claude/unity-tests-outside-unity`（`953e6dfe`）は残っている。
- `tools/` の offline の .NET project は 6 本と `ContentDeliveryProbe`。Unity 側の test の source をそのまま .NET でも流しているのは `SceneKernelOfflineTests`（`Tests/Scene/KernelComparison/Core/*.cs` を link）だけである。

## 2. 意思決定と受け入れ境界

### 2.1 時間はどこに在るか（379 run、約 41.5 時間）

| 区間 | 全期間（379 run） | 2026-12-10 以降（232 run） | 1 起動の下限（再コンパイルなし 124 run の中央値） |
|---|---:|---:|---:|
| 読込（起動・import・再コンパイル・domain reload） | 18,296 秒（12%） | 10,283 秒（15%） | 20.7 秒（最小 19.5） |
| 開始待ち（読込の完了 → test の開始） | 13,170 秒（9%） | 9,169 秒（13%） | 7.3 秒 |
| test 本体 | 91,909 秒（62%） | 41,751 秒（61%） | — |
| 終了 | 25,995 秒（17%） | 7,090 秒（10%） | 6.8 秒 |

- **1 起動の固定費は約 35 秒**（読込 20.7 + 開始待ち 7.3 + 終了 6.8）。script を変えていなくても、読込には毎回 Asset Database の refresh 13.6 秒（うち domain reload 約 5 秒、Bee の評価 約 4 秒）が入る。
- **再コンパイルは読込を中央値で 28.4 秒にする**（241 run、`compile time` の中央値 9.8 秒）。他の Unity と重なった run では 80 秒を超える（2026-12-22 の `osm-s94c`: compile 82.6 秒、refresh 161 秒）。
- **初回 import と大きな再 import は 14 run・5,198 秒（全体の 3.5%）。** 読込 213〜766 秒、中央値 252 秒。新しく作った worktree の最初の 2 run はどちらも 766 秒前後だった（2026-11-23、2 本を同時に起動）。#346 の通常版の約 671 秒はこの型である。
- **終了が 100 秒以上の run は 36 本・20,572 秒（全体の 14%）。** 2026-12-10 以降は 14 本で、1 本を除き 134〜183 秒である（除いた 1 本は 564 秒）。
- **開始待ちが 60 秒を超える run は 42 本。** filter ごとに値が揃う（例: 2026-12-24 の `osm-kut` の同じ 86 件の filter 26 run は 107〜128 秒、終了も 57〜67 秒）。この 26 run の合計 7,016 秒のうち test 本体は 1,402 秒（20%）で、そのうち 5 run は既定の timeout 180 秒を 1 回待っている。原因は未確認である。
- **全回帰（2,000 件以上）は 31 run で、test 本体が 52,215 秒（全体の 35%）。** 読込と開始待ちは 1 run あたり約 26 秒で、全回帰では固定費は無視できる。

### 2.2 全回帰の test 本体の中身（2026-12-22 の run、描画あり、5,823 件、3,045 秒、passed）

| 領域 | 件数 | 秒 | 比率 | エンジンへの依存（検証の層 program §2.3） |
|---|---:|---:|---:|---|
| `OneStarMaker.Tests.BuildContent.Distribution`（配信・cache） | 886 | 1,323 | 43.5% | `JsonUtility` だけ。.NET で compile できる（PR #268） |
| `OneStarMaker.Tests.Editor.Build` | 768 | 1,103 | 36.2% | Editor の Build。Unity が要る |
| `OneStarMaker.Tests.Editor.WorldAuthoring` | 91 | 246 | 8.1% | Editor |
| `SampleGame.Tests.Editor` / `SampleGame.Tests.Rendering` | 886 | 277 | 9.1% | Editor・描画 |
| `OneStarMaker.Tests.SceneSystem.KernelComparison` | 1,230 | 43 | 1.4% | 同じ source を CI の .NET でも流している |
| その他 | 約 1,960 | 約 53 | 1.7% | — |

- 上位 100 件で 1,631 秒（53.6%）、上位 300 件で 2,358 秒（77.5%）。時間は少数の test に集まっている。
- **配信・cache の中では、名前に `Http` を含む 67 件が 797 秒（全回帰の test 時間の 26%）を占める。** `HttpContentOriginTests` は 27 件で 366 秒（1 件 13.6 秒、最小でも 1.2 秒）。`ContentAcquisitionTests` は `Http` の 15 件が 319 秒、残りの 59 件が 33 秒である。配信・cache の 886 件の中央値は 0.19 秒で、5 秒以上の 56 件が 852 秒を占める。
- この test は loopback（`127.0.0.1`）の TCP の server と、注入した待ち（`wait` の関数）を使っている。1 件が 13〜40 秒掛かる原因は未確認である（test の support、製品の HTTP の経路の Mono の上の振る舞い、OS の TCP のどれかは、code を読んだだけでは決まらなかった）。

### 2.3 候補の比較

| 候補 | 維持する保証 | 削れる区間 | 効果の根拠 | 適用できる案件 | 実装の費用 |
|---|---|---|---|---|---|
| **K1 Unity が要らない test を Unity で流さない**（根。program の V0〜V4） | V4 で owner が保証の形を決めるまで、合否の正本は Unity のまま | 全回帰の test 本体の配信・cache の分（1,323 秒、43.5%）と、その領域の限定 run・patch の run の全部 | 上の表。patch 39 本は Unity 3,611 秒に対し .NET 457 秒（program §2.1） | 全回帰は全スライス。限定 run と patch は配信・cache を変えるスライス（program §6.6 では今後 3 本） | 大。4 スライス（V1 は `high`）と owner の裁定 2 つ（順序 D-3、保証 V4）。V4 まで短縮は 0 秒 |
| **K2 配信・cache の HTTP 系 67 件の実時間を減らす** | 同じ leaf、同じ assert、同じ製品 code。全回帰ゲートは今のまま | test 本体。最大 797 秒 / 全回帰 1 回（26%） | §2.2。原因は未確認なので、減る幅は入口の測定で決まる | 全スライスの全回帰と、配信・cache の限定 run | 原因が test の support なら小（1〜2 file）。製品の経路なら別の問い |
| K3 検証用 checkout の `Library` を使い回す | 対象の commit、clean、lease は今の基盤のまま。`Library` の無い状態が受け入れ条件の案件（#346 の通常版）は対象外 | 読込。1 回あたり 213〜766 秒 → 再コンパイル相当（約 28〜80 秒） | 14 run・5,198 秒（3.5%） | 新しい検証用 checkout を作る判定 C | 手順の文書と、必要なら `scenario-checkout.ps1` の操作 1 つ。古い `Library` が結果を変えない事の比較 run が要る |
| K4 開始待ちの原因を特定して減らす | 同じ test、同じ runner の成功契約 | 開始待ち。60 秒超の 42 run（特定の filter で 107〜443 秒） | §2.1。原因は未確認 | 該当する filter の限定 run・patch の run | 未定（まず log に時刻を出す手段が要る） |
| K5 見張りの確認の間隔（15 秒）を、runner の終了の待ちに替える | 見張りの判定（XML の完成、停止規則、summary の欄）は同じ | Unity の終了 → 見張りの集計。#344 で 9.0 秒、期待値は 7.5 秒 / run | [#279](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/279) の推定と #344 の 1 run | 見張りを通す全 run。232 run の全部が見張り経由なら約 30 分 / 15 日 | 小（`watch-unity-run.ps1` と offline test）。原則は全回帰ゲートの対象、今回の適用除外は §2.5 |
| K6 hang する誤実装の patch の timeout 待ち（180 秒）を縮める | 名指しの test が赤になる事。timeout そのものが条件の test は変えない | test 本体。S4-3c-5 で 1,260 秒 / 39 本、`osm-kut` で 900 秒 / 26 run | program §2.1 と §2.1 | hang を起こす patch を持つスライス | 中。偽の赤を作らない設計と、A3 での patch ごとの凍結が要る |
| K7 終了 stall の待ち（XML の完成から 120 秒 + 確認）を縮める | 止めた run を成功の証拠にしない規則は同じ | 終了。1 本 134〜183 秒 | 12-10 以降 14 本 | 全 run の約 6% | 縮めると自然終了（57〜67 秒の filter が在る）を止める恐れが在り、止めた run は判定 C で取り直しになる。**採らない** |
| K8 通常版 VFX 1 回 + 診断の compile だけ 2 回（#347 の候補） | 陽性 8 件・修正後 0 件と稼働確認 2 件・自然終了・復元。「patch の下でも test が発見・ロードされ VFX が通る」は失う | 陽性・修正後の、開始待ちと test 本体だけ。類推で 1 case 7〜15 秒（約 52〜61 秒のうち）、2 case で 14〜30 秒 | 類推（再コンパイルなしの下限と、描画ありの VFX 1 件の run）。原記録は未取得 | analyzer を配る型のスライス（これまで #346 の 1 件） | 中〜大。`step.json`・順番待ち・自然終了の観測を持たない batch の経路に証拠の形を作り、Bee の action の記録も要る。**見送り** |

**起動そのものを省ける重複。**

| 重複 | 省ける起動 | 判断 |
|---|---|---|
| #346 の陽性と修正後。違反の形（8 件）・直した形（0 件）・陰性の行・稼働確認の行を 1 つの patch に並べれば、1 回の compile で全部読める | 1 起動（約 52 秒 / 784 秒） | 記録だけ。#346 は完了していて条件を変えない。次に analyzer 型のスライスが出た時の A1 の入力にする |
| 実装の出口の T1 と、判定 C の限定 run（patch なし）。同じ head・同じ filter | 1 起動 / スライス（1〜5 分） | B の session の観測を判定に使わない規則の帰結で、独立性のために払っている。変えるなら工程の規則の変更で、このスライスでは扱わない |
| `KernelComparison` の 1,230 件。CI の .NET と Unity の全回帰の両方で流れる | 0 起動（全回帰の 43 秒） | 小さい。K1 の V2 が照合の形にする時の最初の材料になる |
| 同じ filter を繰り返す測定（`osm-kut` の 26 run） | 繰り返しを 1 起動の中で回せば 25 起動 | スパイクの設計の話。該当するスパイクの A1 で決める |

### 2.4 #346 の 3 case が立証する内容（driver と patch を `develop` で読んだ結果）

| case | その case でしか取れない事 | 他の case・経路と重なる事 |
|---|---|---|
| 通常版（約 671 秒） | `Library` の無い checkout の初回 import で、LFS の実体と `RoslynAnalyzer` の importer が効き、Bee が analyzer の入力として DLL を受け取る事。driver は `Library` が在れば止まる | VFX の挙動そのものは、最終の head の全回帰でも流れる |
| 陽性（約 61 秒） | 実 Unity の compile で 4 ID × 2 assembly の 8 件が出る事。同じ patch の陰性の 2 行に診断が出ない事 | analyzer の判定の正しさは CI の .NET の 64 件が持つ |
| 修正後（約 52 秒） | 直した形に診断が出ない事と、残した `x?.name` の 1 行で再コンパイルと稼働を示す事 | 判定の正しさは同上。陽性の patch と 1 つにできる（上の表） |

- どちらの patch も、どこからも呼ばれない class を `AssemblyInfo.cs` の 2 file に足すだけで、VFX の test の入力に届かない。陽性・修正後の VFX の成功が示すのは、「patch の下で compile が通り、test assembly がロードされ、runner の経路（`step.json`、順番待ち、自然終了の確認）で終わりまで走った」事である。VFX に固有の保証ではないが、runner の経路の証拠を得る手段になっている。
- K8 が削るのはこの手段の部分だけで、再コンパイル（`OneStarMaker.Runtime` を変えるので下流の全部）と起動・終了は残る。削れる上限は 1 case あたり「開始待ち + test 本体」で、再コンパイルなしの下限（開始待ち 7.3 秒）と描画ありの VFX 1 件の run（test 本体 6.5 秒、2026-12-03、別の test）から、7〜15 秒、2 case で 14〜30 秒と見る。#347 が置いた目安（warm 対照の 10%、約 11.3 秒 / 2 case）は超えうる。それでも見送るのは、減るのが analyzer 型のスライス 1 本あたり 30 秒以下で、その型がこれまで 1 件しか無く、証拠の形を新しく作る費用の方が大きいからである。類推の値なので「目安未満」とは判定しない。原記録で確かめるのは、次に analyzer 型のスライスが出た時でよい。

### 2.5 最初のスライス: K5（測定を足さずに実装する）

owner の指示（2026-12-25）: 減ると分かっている物は、減らすための測定に費用を掛けずに実装する。候補のうち、原因と直し方が code で確かめられているのは K5 だけなので、これを最初にする。K2 は原因が未確認なので、次に置く（§2.6）。

- **このスライスが答える問い:** 見張りが、runner の終了を確認の間隔（15 秒）を待たずに拾えるか。
- **減る物:** 見張りを通す run 1 本あたり、Unity の終了から見張りの集計までの待ち。今は loop の末尾と 2 か所の `Start-Sleep -Seconds $PollSeconds` が終了の後も最大 15 秒眠る（期待値 7.5 秒、#344 の実測 9.0 秒）。patch の run を 40〜120 本流すスライスで 5〜15 分。
- **変更:** `tools/Harness/watch-unity-run.ps1` の 3 か所の `Start-Sleep -Seconds $PollSeconds` を、保持している launcher の `[void]$launcher.WaitForExit($PollSeconds * 1000)` に替える。launcher が終われば直ちに loop の先頭の `HasExited` で抜ける。戻り値の Boolean は標準出力に流さない。2 か所の `continue`、確認の間隔、XML の完成の判定、`-GraceSeconds`、停止の手順、summary の欄、終了コードは変えない。
- **不変条件:**
  - **I-a 見張りの判定を変えない。** 既存の `tools/Harness/tests/WatchUnityRun.Tests.ps1` が、test を変えずに全部通る。主張を崩しうる経路: 待ちが早く戻る事で、停止の手順（XML の完成から 120 秒）に早く入る。`WaitForExit` が早く戻るのは launcher が終わった時だけで、その時は次の周回の先頭で抜けるので、停止の手順には入らない。
  - **I-b runner と Unity の実行に届かない。** 差分は `watch-unity-run.ps1` と、その offline test だけ。`run-tests.ps1`、`WatchUnityRun.psm1` の停止の手順、`UnityRunSlot*.psm1` の差分は 0。
- **成立条件:** offline test を 1 件足す。fake の runner が終わった後、`-PollSeconds` を大きく（例: 600）した見張りが、その間隔を待たずに summary を出して exit 0 で終わる。今の実装はこの test で赤になる。
- **見送る結果:** 既存の offline test が、test を変えないと通らない（判定が変わっている）。その時は変更を入れない。
- **判定定義:** 判定 C の GO は、I-a・I-b と成立条件が成り立ち、下の限定 run が代替証拠の値になった時。
- **全回帰ゲートの適用除外（K5 限定、owner 承認済み）:** 見張りには自分の run の Unity を止める経路が在るので、「Unity に届かない」は理由にしない。理由は差分の性質である: 替えるのは待ち方の 3 か所だけで、`WaitForExit` が間隔より早く戻るのは launcher が終わった時に限られ、その時は次の周回の先頭の `HasExited` で、停止の手順より先に loop を抜ける。launcher が生きている間の周回の間隔と、停止の手順に入る条件（XML の完成から `-GraceSeconds`）は今と同じになる。runner の引数と `run-tests.ps1` は変えない（I-b）。約 53 分の全回帰は、この差分について何も確かめない。代替証拠は、既存の停止系を含む offline test の全通過、足す offline test が変更前に赤・変更後に緑になる事、見張り経由の限定 run 1 本（既存の小さい filter、`-WithGraphics`）が自然終了して `watch-summary.json` の `watchExit=0`・`forcedStop=false`・`stepStatus=passed` になる事である。
- **Unity の起動の上限:** 1 回。上の限定 run で、判定 C の実行担当が流す。B は offline test までで、Unity を起動しない。効果の測定のための run は足さない。採否は offline test の変更前の赤・変更後の緑で決め、短縮の値は、その 1 本と以後の実 run の `watch-summary.json`（`endedAt` と step の `process.endedAt` の差）で読むだけにする。この差には runner の後処理と launcher・集計の時間も入るので、差の全量を削減実績にしない。
- **未決事項:** なし。K1 は検証の層 program の V0〜V4、K2 は §2.6、ほかの改善は §2.7 で別に扱う。

### 2.6 次のスライス: K2（入口の測定の後に確定する）

- **このスライスが答える問い:** 配信・cache の HTTP 系 67 件の時間（797 秒）は、leaf・assert・製品 code を変えずに減らせるか。減らせない分は、Unity（Mono）の上でだけ掛かる時間か。
- **K5 の次に置く理由:** 測れた中で、1 か所に固まった最大の塊である（全回帰の test 時間の 26%。K3 と K5 は全体の 4% 以下で、K4 は原因が未確認、K6 は hang する patch を持つスライスに限る）。全スライスの全回帰に効く。入口の測定（.NET で同じ test を流す）が、根（K1）の回収の見立て（program §8 が V1 の前に求めている比較）の実測にもなる。どちらの答えでも無駄にならない。
- **実際に減る物:** 全回帰 1 回あたり最大 797 秒（約 13 分。約 53 分のうち）と、配信・cache の限定 run の同じ test の分。減る幅は入口の測定で決まる（下）。
- **見送る結果:** (1) 入口の測定で、原因が test の support でも test の構成でもない（製品の HTTP の経路、OS、不明）。(2) 直すのに、対象の test の method の本体・期待値・timeout の値か、製品 code を変える必要が在る。(3) C1 が成り立たない（固定した 67 件の合計の短縮が 300 秒に届かない。300 秒は全回帰の test 時間の約 10%）。見送る時は変更を入れず、測った値を program §8 へ移す。
- **進める最低条件（入口の測定の結果で確定する。下は初稿）:**
  - 不変条件
    - **I1 test を減らさない。** 基準の XML（§2.2 の 2026-12-22 の全回帰）から抜いた対象の class の全 leaf の完全名の集合と、判定 C の限定 run の XML の同じ class の全 leaf の完全名の集合が一致する。変更前の限定 run は足さない（追加・削除・改名 0。`Ignore`・`Explicit` にした物 0）。主張を崩しうる経路: `[TestCase]` の行の統合、遅い行の削除、条件付きの skip。
    - **I2 test の言明を弱めない。** 差分は test の support の file に限り、対象の test の method の本体（assert、期待値、timeout と待ちの値）の差分が 0、`unity/Assets/OneStarMaker/Scripts/` の差分が 0。主張を崩しうる経路: support の側で fault の注入を軽くして失敗の経路を通らなくする、接続の閉じ方の記録（`ClientClosed`）を取らなくする、server を共有して test の間の独立を失う。探索した境界は `ContentOriginTestSupport.cs` の `LoopbackHttpServer` までで、`HttpFault` の使われ方と製品の HTTP の経路は未確認。support の変更が通る障害の経路ごとに、「注入が起きなかった時に赤になる既存の assert（test の完全名と行）か、I3 の patch」を表で対応付ける（入口の測定の後、A3 の前）。例: `HttpContentOriginTests` の `NetworkFailure_…` は、`withSecondOrigin=true` の行では最初の取得元の失敗の理由を assert しないので、その行だけでは注入の漏れを拾えない（`false` の行が拾う）。対応付けられない経路は変更の対象から外し、外すと 300 秒に届かないなら見送る。
    - **I3 検出力を保つ。** 対象の class に名指しの test を持つ既存の誤実装の patch（S4-3c-2〜5 の表から、support の変更が通る経路の物を最大 3 本。A1 の残りで選び A3 で凍結）が、変更後の head でも名指しの test を赤にする。
  - 成立条件
    - **C1** 比べる leaf を、基準の XML（§2.2 の 2026-12-22 の全回帰）で名前に `Http` を含む 67 件の完全名に固定する（A3 で一覧を凍結）。変更後の限定 run の XML から同じ 67 件だけを集計し、その duration の合計が基準の合計（797 秒）より 300 秒以上短い。同じ class の他の leaf は C1 に入れない（I1 と C2 は class の全件で見る）。変更前の run は足さない。
    - **C2** 対象の class の全 leaf が `Passed`。
- **受け入れ条件:** I1〜I3 と C1・C2 の観測を、§5 の限定 run と patch の run の XML で読む。条件の表（leaf の集合の照合、差分の file の一覧、patch と名指しの test）は入口の測定の後に書く。
- **ここでは答えない問い:** 配信・cache を Unity の外で判定する事（program の V1〜V4）。製品の HTTP の経路が Mono の上で遅い場合の製品の直し（見つかったら、配信・cache の所有 program の入力にする）。K3〜K6（下の順）。
- **スライス分割の判断:** 分ける。K2 の実装と、根（K1）の着手の判断は別の問いである。K3〜K6 は変更理由が独立なので、それぞれ別のスライスにする。入口の測定は K2 の A1 の一部として行い、別のスライスにしない（Unity を起動せず、結果で K2 の設計が決まるため）。
- **判定定義:** 判定 C の GO は I1〜I3 と C1・C2 が全部成り立った時。NO-GO はそれ以外で、変更を入れない。全回帰ゲートの通過は判定 C の条件ではなく、GO の後のマージの条件である（[flow.md](../../.agents/skills/osm-workflow/references/flow.md#全回帰ゲート)）。
- **停止規則:** 入口の測定で「見送る結果」の (1) か (2) に当たれば、A3 へ進まず閉じる。Unity の起動は §5 の上限まで。
- **A3 後の例外承認・決定記録:** なし（未凍結）
- **本文へ転記した実装制約:** 新規または編集する Unity 側の `.cs` は先頭に `#nullable enable`。test で `Task.Delay` / `Thread.Sleep` を使わない。asmdef の参照を足さない。`record` を使わない。
- **未決事項:** 根（K1。program の V0〜V4）にいつ着手するか。program の既定（D-2・D-3）は「R1 を先に、V1 は owner が別に指示するまで始めない」である。担当の推奨は、既定を変えず、K2 の入口の測定の値（配信・cache の 886 件が .NET で何秒か）を見てから owner が決める事である。この判断は K2 の作業を止めない。

### 2.7 K2 の後の順（担当の決定。変える時は program の R1 に理由を書く）

1. K4（開始待ち）。次に流す実際の run に時刻の観測を相乗りさせて原因を切る。専用の起動は足さない。
2. K3（`Library` の使い回し）。次に新しい検証用 checkout が要るスライスで、比較を相乗りさせる。
3. K6（timeout 待ち）。hang する patch を持つスライスが出た時に、その A1 で扱う。

K5 の A3 と同じ変更で [検証の層 program](VERIFICATION_LAYERS_PROGRAM.md) の §2.1・§6.3 の R1・§8 にこの順と K5 の採否を反映した。専用の前後測定を足さず、待ちを検出する offline test の変更前の赤・変更後の緑を使う。

## 3. 責務マップ（K2 の行は入口の測定で確定する）

| 配置 | 責務・所有 | 変更 | 現在行数 |
|---|---|---|---:|
| `tools/Harness/watch-unity-run.ps1`（K5） | run の見張り（起動、XML の完成の確認、停止規則、summary）。Harness が所有 | 待ち方の 3 行だけ | 294 |
| `tools/Harness/tests/WatchUnityRun.Tests.ps1`（K5） | 見張りの offline test | 既存 15 件を維持し 1 件追加（約 25〜45 行増） | 316 |
| `unity/Assets/OneStarMaker/Tests/BuildContent/Distribution/ContentOriginTestSupport.cs`（K2） | HTTP 系 test の共有の support（`LoopbackHttpServer`、`HttpFault`）。test assembly の中だけ | 原因が support に在る時だけ直す。対象の候補 | A1 の残りで数える |
| 同じ directory の HTTP 系 test（`HttpContentOriginTests.cs` ほか） | test の言明 | 変えない（I2） | — |
| `unity/Assets/OneStarMaker/Scripts/` | 製品 | 変えない（I2） | — |
| `tools/run-tests.ps1`・他の Harness の module・工程の文書 | runner・順番待ち・停止の手順・規則 | 変えない | — |

## 4. 実装計画

### K5 の実装（凍結済み）

- 見張りの起動・監視・要約は 1 回の実行を管理する既存の処理で、launcher の handle はその見張りが保持する。停止の判断と本人確認は既存 module のまま。待機 3 行の置換（増減 0 行）と同じ実行境界を使う test は既存の 2 file に収める。新しい状態・依存・公開引数・別の責務がないため分割しない。

- 順序: offline test を足して赤を見る → `watch-unity-run.ps1` の 3 行を替える → `WatchUnityRun.Tests.ps1` の全通過 → push。見張り経由の限定 run 1 本は、レビューの後に判定 C が流す。
- Phase A へ差し戻す条件: 既存の offline test を変えないと通らない。見張りの 3 行の外（停止の手順、summary 等）を変える必要が出た。新しい依存や状態、公開引数が必要になった。

### K2 の入口の測定（A1 の残り。Unity の起動 0 回。A3 の前に行う）

1. **.NET での時間。** `claude/unity-tests-outside-unity`（`953e6dfe`）の道具で配信・cache の test を .NET で流し、leaf ごとの時間を §2.2 の Unity の XML と完全名で突き合わせる。道具が今の source で build できなければ、その branch の head の source のまま流す（時間の桁を見るのが目的で、合否の証拠にしない）。記録: 突き合わせた leaf の数、Unity と .NET の合計と上位 20 件、片方にしか無い leaf。
2. **実時間の出どころ。** 遅い 3 件（`NetworkFailure_IsAnOriginSideFailure…` の 1 行、`EachQuery_ClosesItsConnectionFromTheClientSide`、`Progress_CountsDeliveredContentBytesPerOrigin_FromZero(Http)`）について、1 件が行う接続と request の数、実時間で待つ所（接続の確立と切断、timeout、再試行）を code で数える。
3. **原因の分類と答え。**

| 測定の結果 | 分類 | 次 |
|---|---|---|
| .NET でも同じ桁で遅く、待ちが support か test の構成に在る | (a) test の側 | K2 を確定して A2 へ |
| .NET では速く、Unity でだけ遅い。support の設定（接続の使い方など）で Unity でも速くできる | (a) test の側 | 同上 |
| .NET では速く、Unity でだけ遅い。原因が製品の HTTP の経路に在る | (b) 製品 | K2 は見送り。値を program §8 と配信・cache の所有 program へ渡す |
| どちらでも遅く、原因が OS の TCP の振る舞いか、特定できない | (c)(d) | K2 は見送り。次は §2.7 の 1 |

どの行でも、「配信・cache の 886 件が .NET で合計何秒か」を program §8 の比較の材料として記録する。

### K2 の実装（入口の測定と A3 の後）

- 変更対象は `ContentOriginTestSupport.cs` だけ（§3 の K2 の行）。順序: support の直し → 対象の class の限定 run（B の T1）→ push。
- Phase B から Phase A へ差し戻す条件: 対象の test の method の本体か製品 code を変えないと I1〜I3 を保てない。短縮が 300 秒に届かない。
- 対象外を維持する方法: 差分の file の一覧を I2 の照合に使う（`git diff --name-only <base> <head> -- unity/ tools/`）。

## 5. テストとレビュー計画

**K5（凍結済み）。**

- **B と差し戻し時は offline のみ。** Windows で `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1` と次の T0 を行う。Unity の起点 filter はなし。動作確認の別枠・高コスト証拠・照合 script・誤実装の patch はなし。既存の待ちが新規 test を落とすことで検出力を見る。
- **成立条件。** 新規 1 件の名前に `launcher-exit-wakes-watcher` を含め、見張りの変更前後に `pwsh -NoProfile -File tools/Harness/tests/WatchUnityRun.Tests.ps1 -Filter launcher-exit-wakes-watcher` でその 1 件を流す。既存の fake の `natural` を使い、新規 test 内だけで argv の既存の `-PollSeconds` の値を 600 に替える。重複指定しない。watcher の process 終了を上限 120 秒で待つ。固定時間の sleep、`Task.Delay`、`Thread.Sleep` を使わない。
  - 赤は `launcher.json` で fake の終了（`exited`、runner exit 1）を確認でき、watcher が上限内に終わらず失敗した場合。起動失敗や引数エラーを数えない。期限切れ時はこの test が起動した watcher だけを handle で回収する。
  - 緑は上限内に watcher が exit 0、`forcedStop=false`、標準出力が `WATCH_SUMMARY` 1 行だけで、保存した summary も fake の失敗（runner exit 1、step は `failed`）を保つ場合。watcher の成功と test の成功を区別する。
- **I-a・I-b。** 変更後に `pwsh -NoProfile -File tools/Harness/tests/WatchUnityRun.Tests.ps1` が 16 件全通過する。停止拒否・確認失敗・step 欠落等を含む既存 15 件は変更しない。レビューで `git diff <base> <head> -- tools/ unity/` と全変更 file を照合し、実装は §3 の K5 の 2 file だけ、見張りは §2.5 の 3 行だけと確認する。runner 引数、停止分岐、summary への変更も I-b の照合で検出する。B は赤・緑と全件のコマンド、対象版、出力・終了コードを保存する。
- **判定 C の必須 run は次の 1 本だけ。** レビューが収束した GO 候補 head で、対象 checkout の Editor が閉じていることを確認し、新規の空の出力先で実行する。既存の小さい EditMode test で実際の runner の起動から集計までを通す。

```powershell
pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -WithGraphics -Filter 'OneStarMaker.Tests.Editor.Build.Units.BuildUnitPlannerTests.ValidTree_PlansUnitsAncestorsClosuresAndDuplications' -OutputRoot (Join-Path 'TestResults' ([guid]::NewGuid().ToString('N')))
```

- 判定 C は offline の赤・緑、既存全件と差分を照合し、限定 run は §2.5 の 3 値に加えて、同じ invocation の `step.json`（passed、exitCode 0、process exit 0）、自然終了、XML の対象 leaf と root が Passed、failed 0 を照合する。コマンド、head、見張りの出力と summary、launcher 記録、step、XML、log を保存する。上限 1 回。強制停止・欠測は未成立で、全回帰の stall 例外を使わず再起動しない。条件違反は NO-GO、証拠不足なら判定未了のまま返す。全回帰ゲートは §2.5 の理由と代替証拠による適用除外。
- K5 は `risk: normal` で、実装後の独立レビューと証拠の監査は省略する。変更を 3 行に限定し、上の失敗経路と正常終了を確かめられるため。発見 C と判定 C は行い、B と判定 C の session は分離する。

**K2。**

- **限定 run（A3 の後。1 本）。** 変更後（GO 候補の head）を、`-WithGraphics`、見張り経由で、対象の class だけの filter で流す。他の Unity が動いていない時に流す（`watch-summary.json` の `unityAtStart` が空）。判定 C の実行担当が流す。B が push の前に流す T1 は同じ filter の別の run で、判定の入力にしない。変更前の値は §2.2 の全回帰の XML（2026-12-22）の同じ leaf を使い、変更前の run は足さない。
  - 計時する物: `step.durationMs`、`run-slot.json` の `waitedSeconds`（別欄。引かない）、読込（`ProjectInfo` の時刻）、開始待ち、XML の root の duration、対象の class の leaf の duration の合計と leaf ごとの値、終了（`process.endedAt` − `xmlEndedAt`）、見張りの集計までの差。
  - 採用: C1（固定した 67 件の合計の短縮が 300 秒以上）と、class の全件で見る I1・C2。leaf の duration は XML の値をそのまま使い、順番待ち・読込・終了は判定に入れない（support の変更が届かない区間のため）。
  - 不成立の読み: run が自然終了でない、step が無い、`unityAtStart` に他の Unity が在る時は、その run を比較に使わず 1 回だけ流し直す。2 回目も成り立たなければ、判定は未了として owner に返す。
- **差し戻し中の起点 `-Filter`:** 対象の class の完全名（`OneStarMaker.Tests.BuildContent.Distribution.` の HTTP 系。A1 の残りで列挙）。
- **判定必須テスト:** 上の変更後の限定 run。全 EditMode 回帰は含めない。
- **誤った実装の patch:** I3 の最大 3 本。patch ごとの言明・名指しの test は既存の表（S4-3c-2〜5 の HANDOFF と evidence）から引き、A3 で凍結する。当たらない patch は言明を変えずに当て直す。
- **全回帰ゲート:** 適用する（共有の support を変えるため）。最終の head で `pwsh tools/run-tests.ps1 -WithGraphics` を 1 回。この run の XML で、対象の class の合計を §2.2 と並べて記録する（判定には使わない）。
- **Unity の起動の上限:** 最大 11 回。内訳は、B の T1 が初回 1 と差し戻し 4 巡まで、判定 C の限定 run 1 とその流し直し 1（上の不成立の読みに当たった時だけ）、patch 3、全回帰 1。差し戻しが無く流し直しも無ければ 6 回。
- **単体テスト・統合テスト:** 新しい test は足さない（既存の leaf が対象）。
- **操作・実行時・目視条件の検証経路:** 対象なし（全部が EditMode の test と XML で閉じる）。
- **高コスト証拠・判定 C の照合 script:** なし。leaf の集合と duration の照合は判定 C の担当が XML から行う。
- **機械検査:** `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`。
- A0/A1 主担当: Claude（Anthropic）。K2 は A2・A3 とも未実施。

### 5.1 A2 の独立レビューと A3 の採否

- owner の指示で A2 より先に Draft PR で外部計画レビューを受けた。初稿全体を読んだ外部レビューと、目的・利用者だけを渡した A2 目的レビューは別に行った。
- 外部の計画レビュー 1 巡目（対象 `89cc19f20d0d1f937d814c7ed7ea4e7dba614569`。PR #349 のコメント）。全件を採用した。

| 指摘 | 採否 | 反映 |
|---|---|---|
| P1 C1 の比較対象を同じ 67 件に固定する | 採用 | §2.6 の C1 と §5 の採用の行。I1・C2 は class の全件 |
| P1 判定 C の GO とマージの条件を分ける | 採用 | §2.6 と §2.5 の判定定義。全回帰は GO の後のマージの条件 |
| P2 B の T1 と判定 C の限定 run を別に数える | 採用 | K2 は最大 11 回（内訳を §5 に書いた）。K5 は B を offline までにし、限定 run 1 本を判定 C へ移した |
| P2 support を変えた後も、意図した障害が起きる事を確かめる | 採用 | §2.6 の I2 に、障害の経路ごとの対応付けと、対応付けられない経路を対象から外す規則を足した |
| P2 K5 の A2 を省ける根拠 | 採用（省かない） | §0 の次の作業と、この節 |
| 全体: K5 の適用除外の理由を差分の性質に絞る。R1 へ順と採否の決め方を反映する。§4 の参照を file 名にする | 採用 | §2.5 の適用除外、§2.7 の最後の段落、§4 |

設計と受け入れ条件の変更は、判定の読みの明確化（C1 の対象、GO の定義、起動の数え方）と、I2 の確かめ方の追加である。当時は A2 前で、今回の K5 の A2 は 2 巡目の反映後に行った。

- 外部の計画レビュー 2 巡目（対象 `face837f05a5314ffcb2e2bff274f97cddd33a66`。PR #349 のコメント）。K5 の A2 の着手を妨げる指摘は無し。K2 の 2 件を採用した: 見送る結果の (3) を C1 と同じ 67 件に揃えた（P1）。I1 の変更前の照合元を、基準の全回帰の XML の対象の class の全 leaf にした（P2）。どちらも §2.6。

#### K5 の A2 と A3（2026-12-25）

統合は Codex（GPT-6）。A2 は同じ系列の別 session 2 件で、会話と相互の所見を渡さず、両回答を受け取ってから突き合わせた。同系列に共通する盲点はあり得る。どちらも計画レビューであり、実行結果の確認は B・C に残る。

- アーキテクチャゲートは clean な detached base `5249e79ec44a696f792715bf833c4345dd6f2bb2` と外部固定 copy の SHA-256 `713a09c7cccbdbd6836e6a0efd35f038b2d3104739901c44268864815eb54d5d` を照合した。launcher 生存時は元の間隔で周回し、終了時は期限・XML・停止の判定より先に抜ける。I-a・I-b を破る順序、責務や所有の変更、適用除外を妨げる指摘はない。
- 目的レビューは §1 の目的・利用者の原文だけを渡した。入力 SHA-256 は `89f6b56bd51a5070d06459b3c6736ee49b4fcf6c8e43c52190c4871b297e28df`。

| 観点と所見 | 採否と理由 |
|---|---|
| 構造・出力の契約 | 採用。Boolean が標準出力に混ざると 1 行の契約を破る。§2.5 に戻り値の破棄を明記し、§3・§4 に行数と非分割の理由を補った。 |
| 赤の原因、自然終了、適用除外の確認 | 採用。§5 で fake の失敗と見張りの成否を分け、既存の引数の重複を避け、限定 run の filter と照合先を特定した。§2.3 に例外への参照を付けた。 |
| 目的・最初の改善の実時間と起動回数 | 採用。各工程の回数・所要時間、実 run の差とばらつきは §2.5 と program §8 で追う。K5 専用の前後 run は不採用。既知の待ちを offline で再現でき、owner の計測費用と起動回数の指示を守れる。7.5 秒は推定。 |
| 条件ごとの証拠、未取得と成功の区別、全回帰の維持 | 採用。§5 と §2.5 の代替証拠は今回の差分だけに適用し、他のスライスのゲートを変えない。 |
| Unity 依存の分類、移行時の検出力と残る実環境の保証 | K1（検証の層 program V0〜V4）へ保留。K5 は test を移さない。K2 の入口の測定は比較材料に限る。 |
| 不要な手入力・都度の owner 判断・製品の複製・模倣基盤・台帳・常設の二重実行を避ける | 採用。運用の引数はそのまま、テスト用の既存の差し替え口を使う。追加機構は不要。 |

**A3 採否。** 外部 2 巡の阻害指摘は解消済み。今回の補足は既存契約の読みと検証手順を具体化した。目的・利用者、K5 の変更範囲、不変条件、成立条件、適用除外、起動上限に変更がないため A2 の再レビューは不要とした。§0 の owner 指示に基づき revision 3 の K5 だけを凍結し、B に渡す。K5 の未決事項はなし。

## 6. Phase B 実装結果

- 実装: `watch-unity-run.ps1` の待機 3 行を `[void]$launcher.WaitForExit($PollSeconds * 1000)` に置換した。`WatchUnityRun.Tests.ps1` に `launcher-exit-wakes-watcher` を追加した。実装 2 ファイルの差分は見張りが 3 行の置換、test が 34 行の追加のみ。既存 15 件は変更していない。
- 変更前の赤: A3 commit の見張りに新規 test だけを足し、§5 の filter を実行した。launcher 記録は `exited`、runner exit 1。見張りが 120 秒以内に終了せず、1 件失敗、test exit 1 を確認した。
- 変更後の緑: 同じ filter は 1 件通過、exit 0。見張り exit 0、`WATCH_SUMMARY` が標準出力に 1 行、保存 summary は `forcedStop=false`、runner exit 1、`stepStatus=failed`。全件実行は 16 件通過、失敗 0、exit 0。
- 機械検査: `docs-audit` は exit 0（エラー 0、既存の整理警告 6）、`contract-audit` は exit 0（エラー・警告 0）。`git diff --check` も通過。
- 証拠: §0 の B result に、各コマンド、版、標準出力・標準エラー、終了コード、完全差分、stat、変更ファイル一覧を固定した。変更前後で test の blob は同一。緑と全件の watcher・test の blob は implementation head と一致する。
- HANDOFF との差: なし。A3 後の例外承認・決定はなし。
- 未実行: Unity 起動 0 回。Editor コンパイル未確認。描画ありの限定 run はレビュー収束後の判定 C に引き継ぐ。全回帰ゲートは適用除外（§2.5）。K2 の入口の測定・実装は未実施。
- implementation head commit: `3df33c66aa610b268924052c71de0a96df8176a3`
- Phase B 担当・モデル・ベンダー: Codex（GPT-6、OpenAI）。

### 動作確認

- 対象なし。判定 C の限定 run は §5 に従う。

## 7. Phase C

### 発見 C

- 固定版は base `5249e79ec44a696f792715bf833c4345dd6f2bb2`、implementation head `3df33c66aa610b268924052c71de0a96df8176a3`、開始時の引継ぎ `338d2b06eefb2b4a75e5c46fd6826d7ef298d378`。clean な HEAD、HANDOFF §0、PR 状態ブロックを照合した。
- §0 の案内から同一 PC の別 session で A snapshot 2 ファイルと B result 19 ファイルを取得した。案内の期待 package SHA-256、manifest、必須ファイルの閲覧を確認した。A の凍結版は Git と一致し、B は内側 manifest の 18 ハッシュ、完全差分、stat、変更一覧が一致した。
- 構造は §3 と一致する。凍結 commit からの実装は待機 3 行の置換と新規 offline test 34 行。launcher 生存時の確認間隔を保ち、終了時は次の `HasExited` で停止処理より先に抜ける。runner、停止手順、summary、既存 15 件の差分は 0。
- 固定した B の出力と入力版を照合した。赤は fake の `exited`・runner exit 1 の後の 120 秒 timeout で 1 件失敗、緑は新規 1 件と全 16 件が通過。緑の watcher の出力契約は成功した test の assert で確認した。発見 C の `contract-audit` はエラー・警告 0。既存の offline run は再実行していない。
- 発見 C の阻害指摘・後続へ移送する指摘はなし。担当は Codex GPT-6（OpenAI）の新規 session。B との会話は継承していない。同系列のため共通の盲点はあり得る。
### 外部実装レビュー（2026-12-25）

- [レビュー所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/349#pullrequestreview-6503228547) は Claude Opus 5.6 によるもの。読んだ head `3df33c66aa610b268924052c71de0a96df8176a3` と base `5249e79ec44a696f792715bf833c4345dd6f2bb2` が一致した。受領は 02:23 UTC。阻害指摘なし。外部担当も offline の赤・緑と全 16 件の通過を報告した。
- [P3 の検出範囲](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/349#discussion_r5051875687) を採用。新規 test の赤・緑が検出するのは loop 末尾の 227 行目。187・190 行目は同じ待機式で、launcher の handle、先頭の `HasExited`、各 `continue` を完全差分から照合した。test の追加と凍結条件の変更は不要。
- [P3 の手動中断](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/349#discussion_r5051875692) は残存リスクとして採用。待機中に PowerShell pipeline を止めた時、反応は最大 `-PollSeconds` 遅れうる。レビューの測定は `PowerShell.Stop()` を使った。実 console の Ctrl+C は未測定。この所見は runner の判定・summary・Unity の停止には影響せず、凍結した条件に違反する経路は示されていない。現実装で判定 C へ進む。

### 判定 C

- **GO**。実行の Git HEAD はレビューした `3df33c66aa610b268924052c71de0a96df8176a3`。対象 Editor が閉じていることを確認し、§5 のコマンドを `-WithGraphics`、凍結済み filter、空の新規出力先で 1 回だけ実行した。Direct3D 11 をログで確認した。
- 同じ invocation で標準出力の `WATCH_SUMMARY` 1 行、`watchExit=0`、`forcedStop=false`、`stepStatus=passed` を確認した。launcher は `exited`、見張り・launcher・runner・step・Unity の終了コードは全て 0。slot の解放理由は `unity-exited`。Unity は自然終了した。
- XML root と leaf `OneStarMaker.Tests.Editor.Build.Units.BuildUnitPlannerTests.ValidTree_PlansUnitsAncestorsClosuresAndDuplications` は `Passed`。total 1、passed 1、failed 0、skipped 0、Inconclusive 0。コンパイルエラー 0。未実施の判定必須 test はなし。
- 2026-12-25 02:30:55〜02:35:49 UTC、見張り 293.989 秒、Unity 280.992 秒、step 284.639 秒、XML 0.667 秒。順番待ち 0.515 秒。`watch-summary.endedAt - step.process.endedAt` は 0.2708892 秒で、runner の後処理・launcher・集計を含む。短縮幅の前後測定は追加していない。
- I-a・I-b と成立条件は固定済み B の赤（fake 終了後の 120 秒 timeout）、緑、全 16 件と完全差分で照合した。赤・緑が直接検出したのは末尾 227 行目で、187・190 行目は差分で確認した。手動中断の所見と未測定範囲は上記に記録した。
- 担当は Codex GPT-6（OpenAI）の判定専用 session。B・発見 C と別 session で、B と同系列の共通の盲点はあり得る。同一 PC 案内 `unity-test-shortening-a0 / k5-c-r3` に原証拠と所見を保存した。検証後の実装差分なし。

### 全回帰ゲート

- 適用除外（K5 限定、§2.5）。代替証拠の offline、固定差分、描画あり限定 run 1 本の自然終了を確認済み。全回帰の起動は 0 回。

## 8. Phase C'

- 独立レビューは省略（risk: normal）。
- 証拠の監査は省略（risk: normal）。

## 9. Phase D

- A・B は発見 C の別 session、C は D の別 session による期待 SHA-256・manifest・必須内容の取得・閲覧を確認済み。同一 bundle の確認を再利用する。独立レビュー・証拠の監査は §8 のとおり省略。
- Evidence の日次清掃 job は非仮想化の登録済み PowerShell で `schedule status: passed`。2026-12-25 の定期実行は `partial`（Scheduler の終了結果 2）。登録の変更なし。
- 削除前 HANDOFF と最終所見を `unity-test-shortening-a0 / k5-d-r3` に固定し、別 session で閲覧確認した後に harvest と削除へ進む。
- owner のマージ判断、通常の完了記録、依頼範囲の後始末は未実施。
