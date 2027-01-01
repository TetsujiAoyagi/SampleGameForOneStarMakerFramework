# F1: 描画環境の 2 ファイルを既存の置き場へ移す

**`RenderEnvironmentValidator` を `Implements/` へ、`RenderEnvironmentState` を `Abstractions/` へ移し、空になる `internal/` を閉じる。** 中身・API・namespace・GUID は変えない。

## 0. 状態と引継ぎ

- type: `slice` / status: `A`（revision 1）
- 上位計画: [OSM のフォルダ整理計画](OSM_FOLDER_LAYOUT_PROGRAM.md) revision 1 の F1
- branch: `claude/osm-folder-f1`
- implementation base commit: `c2228619a7356484b6b6f9b771fb493ce1dd26be`
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: `normal`（同じ assembly の中の移動だけ。公開 API・依存・寿命を変えない）
- owner: root / created: 2027-01-01 / expires: 2027-02-28 または置換 revision
- harvest to: 上位計画（F1 の行を完了にし、§5 の手順へ、この試行で分かった 2 点（下の §1「試行の結果」）を足す）と [docs/README](../README.md) の「OSM のフォルダ整理」の行。Architecture 27 章への配置規則の反映は、上位計画の定めどおり計画の側に残す。
- Phase A snapshot: 不要（Git 外の入力なし）。Phase B result・evidence bundle・C' blind bundle: 未生成
- 引継ぎ票: 次は Phase B。凍結記録が無ければ始めない。作業は §4 の移動と §5 の B の確認。必要な権限は Unity のバッチテスト（sandbox 外）。停止規則は §2。

## 1. 目的と対象外

- 目的: 描画環境のコードを使う人と変える人が、外と共有する値と、実装だけが使う検証を、ほかの描画環境の契約・実装と同じ場所で見つけられるようにする
- 利用者: OSM の描画環境の契約を使うゲーム開発者と、その実装を変更する OSM の開発者
- 利用者の入力（UC）: なし。操作も設定も増えない。
- 対象外: `RenderEnvironmentLease` の移動、本文の変更、ほかの領域（F2 以降）、27 章の改訂。

**配置の基準。** 上位計画 §1 の規則を使う。`Abstractions/` には利用側と共有する契約と値、`Implements/` にはその具体実装と専用の補助型を置く。

- `RenderEnvironmentState` は値。公開の [IRenderEnvironmentSink.Apply](../../unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Environments/Abstractions/IRenderEnvironmentSink.cs) が受け取り、SampleGame の `SeasonLightingPresetTable` が作る。
- `RenderEnvironmentValidator` は `internal static`。呼ぶのは [RenderEnvironment](../../unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Environments/Implements/RenderEnvironment.cs) の `ApplyFromLease` だけ。
- `RenderEnvironmentLease` は直下に残す。公開の型だが、具象の `RenderEnvironment` を持って返却するので、どちらにも当てはまらない。

**現況**（base で確認）

| 項目 | 事実 |
|---|---|
| 所属 | 2 件とも `OneStarMaker.Runtime`。`Runtime/` 以下に別の asmdef・asmref は無い |
| namespace | 移動の前後とも `OneStarMaker.Runtime.Rendering.Environments`。フォルダ名を含まない |
| 型名を書く参照元 | 製品は `IRenderEnvironmentSink`、`RenderEnvironment`、`UnityRenderEnvironmentSink`、`RenderEnvironmentLease`、SampleGame の `SeasonLightingPresetTable`。テストは `FakeRenderEnvironmentSink` と §5 の 3 class。ほかに `SeasonLightingScene` が `out var` で値を受ける（path に依存しない） |
| GUID の利用者 | 2 件の `.cs.meta` と `internal.meta` の GUID を参照する asset は 0 件（`artifacts/` の過去の diff は除く） |
| 旧 path の利用者 | 生成設定、CI、監査、offline テストの Compile と選択規則のどれにも無い。文書では上位計画の移動元の記載だけ（`artifacts/` の過去の記録は除く。書き換えない） |
| nullable・path 長 | 2 件とも先頭に `#nullable enable`。移動先の最長は 110 文字（予算 150） |
| 名前の衝突 | 移動先に、大文字小文字を無視しても同名の file は無い |
| 並行の PR | base が `develop` の open な PR 6 件（#358・#387・#407・#414・#415・#416）は、この領域に触れていない（2027-01-01） |

**試行の結果**（2027-01-01、使い捨ての worktree で base から移動を commit した。Unity は起動していない。commit は捨てた）

- 差分は §2 の表の 5 行と一致した。contract-audit はエラー 0・警告 0、docs-audit はエラー 0・既存の警告 7。
- `offline-test-scope` が選んだ .NET の job は 0 / 14。Harness の job は選ばれるが、理由は base から在る digest の不一致で、この移動とは関係がない。
- 上位計画 §5 に無かった事が 2 点ある。(1) `internal.meta` の削除が `D` の行として 1 件出る。R100 の 4 件だけを数えると、消し忘れを見落とす。(2) `git mv` の後も空の `internal/` が disk に残る。残したまま Unity を開くと、Unity は空のフォルダにも `.meta` を作るので、新しい GUID の `internal.meta` が未追跡で現れうる。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 2 ファイルを、挙動と assembly を保ったまま基準どおりの場所へ移せるか。上位計画 §5 の手順は、このまま F2・F3 に使えるか。

**不変条件**

- I1. 2 つの型の中身、API、namespace、所属 assembly、GUID が変わらない。崩しうる経路: 移動のついでの編集、`.cs` だけの移動（Unity が GUID を振り直す）、別の asmdef の配下への移動。
- I2. ほかの製品 code・テスト・asset・設定に差分が出ない。崩しうる経路: 空の `internal/` を残した Unity の再取込、IDE の namespace の自動修正、Editor が書き戻す設定。

探索した境界は、tracked の全 file に対する型名・旧 path・GUID の検索。未確認は Unity での再取込とコンパイルで、AC3 で確かめる。

**成立条件**

- S1. 2 ファイルが基準どおりの場所に在り、`internal/` が無い。
- S2. Unity が再取込とコンパイルを終え、描画環境の取得・適用・返却のテストが通る。

**受け入れ条件**

| ID | 条件 | 確かめる物 |
|---|---|---|
| AC1 | `git diff --name-status --find-renames=100% <base> <head> -- . ':!docs'` が次の 5 行だけを返す | I1・I2・S1 |
| AC2 | contract-audit と docs-audit がエラー 0。CI が緑 | 常時契約 |
| AC3 | `<head>` の checkout（§5「run の前」を満たす）で §5 の filter を流した 1 回の run が自然終了し、`watch-summary.json` が `watchExit=0`・`forcedStop=false`、step が `status=passed`・`exitCode=0`。XML に 3 class の 22 件が全部在り、全部 `Passed`（15・2・5 件） | S2・I1 |
| AC4 | AC3 の run の後、同じ checkout の `git status --porcelain` が空で、`Environments/internal` も `Environments/internal.meta` も無い | I2・S1 |

AC1 の 5 行（path は `unity/Assets/OneStarMaker/Scripts/Runtime/Rendering/Environments/` から）:

| 状態 | 旧 | 新 | GUID | 当てはめた規則（上位計画 §1） |
|---|---|---|---|---|
| R100 | `RenderEnvironmentState.cs` | `Abstractions/RenderEnvironmentState.cs` | — | 利用側と共有する値 → `Abstractions/` |
| R100 | `RenderEnvironmentState.cs.meta` | `Abstractions/RenderEnvironmentState.cs.meta` | `9e82fd472be35e446a09adf67f6faf48` | 同上 |
| R100 | `internal/RenderEnvironmentValidator.cs` | `Implements/RenderEnvironmentValidator.cs` | — | 実装専用の補助型 → `Implements/` |
| R100 | `internal/RenderEnvironmentValidator.cs.meta` | `Implements/RenderEnvironmentValidator.cs.meta` | `75ef889c856c870429b32d630bcc19ff` | 同上 |
| D | `internal.meta` | — | `d88a7893de9e12744aaed72390e09207`（再発行しない） | 空になる置き場を閉じる |

- 不合格の例: `.meta` を置き忘れて R100 が 3 件（GUID が変わる）。本文を 1 文字直して R099。`internal.meta` の `D` が無い。5 行のほかに asset や `ProjectSettings` の差分が在る。
- GUID と所属 assembly は AC1 から決まる。`.meta` が R100 なら GUID は同じで、移動先に別の asmdef・asmref が無いので assembly も同じになる。別の検査は足さない。
- `develop` を取り込んだ時は、`<base>` を `git merge-base origin/develop <head>` に読み替える。
- ここでは答えない問い: F2 以降の移動と 27 章への反映（上位計画）。
- スライス分割の判断: しない。2 件とも同じ領域・同じ基準・同じテストで、`internal/` を閉じるには両方の確認が一度で済む。
- 判定定義: AC1〜AC4 を全部満たせば GO。1 つでも欠ければ NO-GO。
- 停止規則: 2 ファイルの本文、ほかの製品 code、asmdef を変えないと AC を満たせないと分かったら、移動を戻して Phase A へ返す。満たしたら終わり、隣の領域へ広げない。
- A3 後の例外承認: なし / 決定記録: なし / 未決事項: なし

## 3. 責務マップ

責務・所有者・寿命・依存・公開面・行数は、どのファイルも変わらない。配置だけを変える。

| ファイル | 責務 | 公開 |
|---|---|---|
| `RenderEnvironmentState`（43 行） | 見た目の値をまとめた struct。寿命なし | public |
| `RenderEnvironmentValidator`（44 行） | 負の値などを装置へ流さない検証。状態なし | internal |

行数の警報（500 行、3 責務、50% 増）に当たる物は無い。

## 4. 実装計画

Unity Editor を閉じた checkout で、リポジトリのルートから行う。

1. `git mv` で 2 組（`.cs` と `.cs.meta`）を移す。
2. `git rm` で `internal.meta` を消し、disk に残る空の `internal/` も消す。中に file が在れば消さずに止める。
3. 1 つの commit にし、AC1 を確かめる。製品の commit に文書を混ぜない。

本文、namespace、using は触らない。Editor の `move_asset` は使わない。対象は Scene や asset から参照されない script で、`.meta` を一緒に移せば GUID は保たれる。

## 5. テストとレビュー計画

- 起点 filter と判定必須テスト（同じ）: `RenderEnvironmentLeaseTests|UnityRenderEnvironmentSinkTests|SeasonLightingPresetTableTests`。2 つの型を参照するテストの class の全部。取得・適用・返却と検証の失敗は 1 つ目（15 件）、装置への書き込みと復元は 2 つ目（2 件）、ゲーム側が作る値は 3 つ目（5 件）が見る。
- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -Filter '<上の filter>' -OutputRoot <空の証拠出力先>`。描画は要らない。
- run の前: Library の在る checkout を使い、Editor を閉じ、`git status --porcelain` が空である事を確かめる。Library が無ければ先に 1 回起動して温め、既知の書き戻し（[実測の事実](../../.agents/skills/osm-unity-editor/references/editor-eval-facts.md)）の `UniversalRenderPipelineGlobalSettings.asset` だけを戻してから始める。
- 終了 stall: [停止規則](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) に従う。強制で止めた run は AC3 の証拠にせず、取り直す。判定 C の run は合計 3 回までとし、3 回とも自然終了しなければ owner に返す。
- B の確認: AC1、2 つの audit、上の filter を 1 回。その後に PR へ push する。
- C の確認: 発見 C は AC1 と §3 の照合。続けて判定 C が AC1〜AC4 を取る。B とは別の session が行い、発見 C と判定 C は同じ session でよい。
- 新しい単体テスト: なし。ロジックを足さない。
- 誤った実装の patch: なし。挙動を変えないので、誤りは AC1 の差分に出る。
- 全回帰ゲート: `流さない`
- offline .NET の証拠: なし（選ばれる job が 0）
- 15 分以上の実行: なし（見込み。超えたら `flow.md` の費用の規則に従う）
- 操作・実行時・目視の条件: なし。動作確認は `対象なし`
- 未知の操作経路・人間の判断が要る条件・高コスト証拠・照合 script: なし
- 独立レビュー・証拠の監査: `省略`（`risk: normal`）
- A0/A1 の担当: Claude Opus 5.6（Anthropic）

### 5.1 A2 の独立レビューと A3 の採否

2 件とも Claude Opus 5.6 の別 context。起草と同じモデルなので、共通の盲点がありうる。固定 base は `c2228619a7356484b6b6f9b771fb493ce1dd26be`。

| 観点 | 入力版（sha256） | 結果 |
|---|---|---|
| 目的レビュー（目的と利用者の原文だけ） | `8a820c2ac9782b505d2eb9b60c630aed3fc56c077a8e86e902c0f6e157527b8c` | 挙げられた保証と「作らない物」は、計画の I1・I2・S1・対象外に含まれていた |
| アーキテクチャゲート（base の checkout と本書の copy） | `61ecd3849ee3721d962549f16f20f2482f40b282f752c7ddea26cbd92973662b` | 設計の阻害なし。誤った移動が AC1〜AC4 を全部通る反例は作れなかった。文言の指摘 5 件 |

| 指摘 | 採否 |
|---|---|
| AC3 が、強制終了した run も合格にする | 採用。AC3 に自然終了と `forcedStop=false` を足し、stall の時の扱いを §5 に書いた |
| AC4 が、Library の無い checkout の既知の書き戻しで落ちる | 採用。除外は作らず、run の前の手順で防ぐ |
| 上位計画の規則が受け入れ条件に転記されていない | 採用。AC1 の表に列を足し、§3 の重複する列を消した |
| 旧 path の行に `artifacts/` の但し書きが無い | 採用 |
| 型の参照元に `out var` の利用者が無い | 採用 |
| 並行の PR、行数の警報、試行の audit の件数は削れる | 不採用。上位計画 §3 と手順が確認を求めるか、B が差を見分ける基準になる |
| 「外」と「同じ場所」の単位が原文だけでは決まらない（目的レビュー） | 目的は変えない。「外」は上位計画 §1 の「利用側」、「同じ場所」はフォルダを指す。namespace と assembly は変えない |

A3 の統合担当: Claude Opus 5.6。目的と利用者の文言は A1 から変えていないので、目的レビューのやり直しは無い。

## 6. Phase B 実装結果

未着手。

## 7. Phase C

未着手。全回帰ゲート: `流さない`

## 8. Phase C'

独立レビュー `省略（risk: normal）`、証拠の監査 `省略（risk: normal）`。

## 9. Phase D

未着手。
