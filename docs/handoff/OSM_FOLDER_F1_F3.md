# F1〜F3: 規則から外れた 3 か所の置き場所を揃える

**描画環境の 2 ファイル、Update の共有定数 1 ファイル、DebugSocket の生成物 24 ファイルを、1 つの PR・3 つの commit で移す。** C# の中身・API・namespace・既存の GUID は変えない。

## 0. 状態と引継ぎ

- type: `slice` / status: `C` 完了（判定 C は GO。`A3` は revision 2 で凍結済み。revision 1 は F1 だけの計画で、凍結せずに置き換えた）
- 上位計画: [OSM のフォルダ整理計画](OSM_FOLDER_LAYOUT_PROGRAM.md) の F1・F2・F3
- branch: `claude/osm-folder-f1`
- implementation base commit: `9a20c9b05895903ec4baac15b3432af12a57ef67`
- implementation head commit: `80633c9e9ef69bd8a2ff4a11383d62b9b6de84b8`
- A3 凍結記録: 承認者 owner（root）、2027-01-01、対象 revision 2（レビュー対象 `3e44ccd59501f6b0309932f9a928008ab45bdc53`）。根拠: PR #418 の再レビューが追加の阻害なしとした後、owner が主担当の会話で「コメントきて指摘無し、凍結しよ」と指示した。§5 の、B で filter を 1 回流す事（経路と対象の集合）も含む
- risk: `normal`（同じ assembly の中の移動と、生成器の出力先 1 行・テストの Compile path 1 行だけ。公開 API・依存・寿命を変えない）
- owner: root / created: 2027-01-01 / expires: 2027-02-28 または置換 revision
- harvest to: 上位計画の F1〜F3 の行（完了）と [docs/README](../README.md) の「OSM のフォルダ整理」の行。配置の規則は §4 の 4 で、Phase B の間に Architecture 27 章へ書く。
- Phase A snapshot: 不要（Git 外の入力なし）。Phase B result の snapshot と C' blind bundle: 作らない（独立レビューと監査は省略）。判定 C の evidence bundle: ローカル固定済み（未昇格）、取得案内は git 管理外の既存の置き場の `osm-folder-f1-f3-judgement-c-1`、引渡し先は Phase D の担当で、別の session による取得の確認は未実施
- 引継ぎ票: 次は Phase D（進行役の照合、owner のマージ判断）。読む範囲は §0・§2・§7。進行役は、取得案内だけで証拠を fetch して §7 と照合し、push 後の最終 head の CI が緑である事を見る。harvest は上の harvest to のとおりで、上位計画 §0 の「次の担当は Phase B」も同じ時に直す。全回帰は流さない。必要な権限は非仮想化の pwsh（fetch）だけで、Unity は要らない。停止規則: `docs/` の外に差分が出たら、判定 C の証拠を使い続けずに止める（§2、`flow.md` の取り直し）。

## 1. 目的と対象外

- 目的: OSM のコードを使う人と変える人が、ファイルの置き場所から役割（外と共有する物、実装だけが使う物、自動生成の物）を見分けられるように、規則から外れて置かれている 3 か所を揃える
- 利用者: OSM の機能を使うゲーム開発者と、OSM 本体・生成器・検査を変更する開発者
- 利用者の入力（UC）: なし。操作も設定も増えない。生成のコマンドも変わらない。
- 対象外: 本文の変更、型や namespace の改名、DebugStudio 側の生成物の移動、ほかの領域。規則から外れた場所はこの 3 か所で全部ではなく、残りと扱いは上位計画 §3・§4 に在る。
- 「外と共有する物」の外は、ゲーム側と OSM のほかの機能の両方を指す。

**経緯。** 上位計画は F1〜F3 を別の PR にし、F1 で手順を試す予定だった。試行は使い捨ての worktree で済んだ。owner は 2027-01-01 に、置き場所の統一を価値として認め、3 件をまとめて行うと決めた。

**現況と移動先**（base で確認）

| | 今 | 移動先 | 当てはめた規則（上位計画 §1） |
|---|---|---|---|
| F1 | `Runtime/Rendering/Environments/RenderEnvironmentState` | 同 `Abstractions/` | 利用側と共有する値。公開の `IRenderEnvironmentSink.Apply` が受け取り、SampleGame が作る |
| F1 | 同 `internal/RenderEnvironmentValidator` | 同 `Implements/` | 実装専用の補助型。製品 code で呼ぶのは `RenderEnvironment.ApplyFromLease` だけ（ほかは単体テスト） |
| F2 | `Runtime/UpdateSystem/Layers/UpdateLayerIds` | 同 `Api/` | 既存の `Api/` に置く共有の定数。namespace は既に `OneStarMaker.Runtime.UpdateSystem.Api` |
| F3 | `Foundation/DebugSocket/` 直下の生成物 24 件 | 同 `Generated/`（新設） | 生成物と手書きでは、変更者も検査も違う。今は 30 件の中に手書き 6 件が混ざる |

- `RenderEnvironmentLease` は直下に残す。具象の `RenderEnvironment` を持って返却するので、`Abstractions/` にも `Implements/` にも当てはまらない。
- F3 で直下に残す手書きは、`DebugSocketOptions`、`DebugSocketProtocol`、`DebugTelemetryEnvelopeV1.Mapping`、`DebugTelemetryPayloadV1.Mapping`、`UnitySessionAttributes`、`UnitySessionCorrelationContext` の 6 件。Mapping の 2 件は生成物の partial で、同じ assembly なのでフォルダが分かれてもよい。
- DebugStudio 側の `Protocol/` は、生成物 31 件と手書き 2 件が同居したまま残る。手書きが少なく、上位計画も維持と決めている。
- 所属 assembly は F1・F2 が `OneStarMaker.Runtime`、F3 が `OneStarMaker.Foundation`。どちらの配下にも別の asmdef・asmref は無い。
- 移動する `.cs.meta` 27 件とフォルダの `.meta` 2 件の GUID を参照する file は無い（`artifacts/` の過去の記録を除く）。
- 旧 path を書いている現行の物は 2 つ。F2 は [InputSystemOfflineTests.csproj](../../tools/InputSystemOfflineTests/InputSystemOfflineTests.csproj) の Compile、F3 は [meta.yaml](../../protocol/debugsocket/meta.yaml) の Unity 向け `output_dir`。DebugStudio の CI の起動条件は `DebugSocket/**` なので、移動先も含む。[UI の調査記録](UI_SYSTEM_SPIKE_INVENTORY.md) §2 の `US/Layers/…` は、固定した base で読んだ記録なので書き換えない。
- base が `develop` の open な PR は、対象の file に触れていない（2027-01-01）。

**試行の結果**（2027-01-01、使い捨ての worktree で 3 つの commit を作って確かめ、捨てた。Unity は起動していない）

- 差分は §2 の 59 行と一致した。contract-audit はエラー・警告とも 0、docs-audit はエラー 0・既存の警告 7。path は最長 111 文字（予算 150）。
- 生成器の `--check` は 56 件一致。`--check` なしの再生成でも `git diff` は 0。ただし `git status` には改行だけの変更が出る（生成器は LF で書く）。再生成の有無は `git status` で判定しない。
- 旧フォルダに生成物を 1 件残すと、`--check` は通った。生成器は新しい出力先しか見ない。旧フォルダの残りは AC1 の差分に出る。
- `InputSystemOfflineTests` は 13 件合格。移動の後に `Api/UpdateLayerIds.cs` だけを変えた commit でも、CI の選別はこのテストを選んだ。
- `git mv` の後も空の `internal/` と `Layers/` が disk に残った。残したまま Unity を開くと、空のフォルダに新しい GUID の `.meta` が作られうる。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 挙動と assembly を保ったまま、3 か所を規則どおりの場所へ移せるか。

**不変条件**

- I1. 移した型の中身、API、namespace、所属 assembly、GUID が変わらない。崩しうる経路: 移動のついでの編集、`.cs` だけの移動（Unity が GUID を振り直す）、別の asmdef の配下への移動、再生成による本文の変化。
- I2. 表に無い製品 code・テスト・asset・設定に差分が出ない。崩しうる経路: 空のフォルダを残した Unity の再取込、IDE の namespace の自動修正、Editor が書き戻す設定。
- I3. 生成物が 2 か所に在る状態を作らない。崩しうる経路: 旧フォルダへの残し、出力先を直さないままの再生成（旧フォルダへ書き戻る）。

探索した境界は、tracked の全 file に対する型名・旧 path・GUID の検索と、生成器と CI の選別の code。未確認は Unity での再取込とコンパイルで、AC5 で確かめる。

**成立条件**

- S1. 27 件が移動先に在り、`internal/` と `Layers/` が無い。
- S2. YAML からの再生成が、新しい出力先の生成物と一致する。
- S3. Unity が再取込とコンパイルを終え、3 か所に対応するテストが通る。

**受け入れ条件**（`<base>` は上の implementation base。`develop` を取り込んだら `git merge-base origin/develop <head>`）

| ID | 条件 | 確かめる物 |
|---|---|---|
| AC1 | (a) `git diff --name-status --find-renames=100% <base> <head> -- . ':!docs' ':!unity/Assets/Docs'` が、下の 59 行だけを返す。(b) 対象の行のうち `M` の全件（通常は 2 件）は、`git diff --numstat` がどれも `1 1` で、変わった行が下の表の path だけである。(c) `Generated.meta` の `guid:` の値を持つ tracked の `*.meta` が、`<head>` に `Generated.meta` の 1 件だけである（下のコマンド） | I1・I2・I3・S1 |
| AC2 | `pwsh -NoProfile -File tools/contract-audit.ps1 -BaseRef <base>` と `pwsh -NoProfile -File tools/docs-audit.ps1` がエラー 0。CI が緑 | 常時契約 |
| AC3 | `<head>` の clean な checkout で、最初に `./tools/protocol-codegen/generate.sh --check` を流して exit 0 | S2・I3 |
| AC4 | `dotnet run --project tools/InputSystemOfflineTests/InputSystemOfflineTests.csproj -c Release` が 13 件合格・exit 0 | I1（F2） |
| AC5 | `<head>` の checkout（§5「run の前」を満たす）で §5 の filter を流した 1 回の run が自然終了し、`watch-summary.json` が `watchExit=0`・`forcedStop=false`、step が `status=passed`・`exitCode=0`。XML に §5 の 8 class の 57 件が全部在り、全部 `Passed` | S3・I1 |
| AC6 | AC5 の run の後、同じ checkout の `git status --porcelain` が空で、フォルダ `Environments/internal`・`UpdateSystem/Layers` が無い | I2・S1 |

AC1 の 59 行（`Scripts/` は `unity/Assets/OneStarMaker/Scripts/`）:

| commit | 状態 | 対象 |
|---|---|---|
| F1 | R100 × 4 | 上の表の F1 の 2 件の `.cs` と `.cs.meta` |
| F1 | D × 1 | `Scripts/Runtime/Rendering/Environments/internal.meta` |
| F2 | R100 × 2 | `UpdateLayerIds.cs` と `.cs.meta` |
| F2 | D × 1 | `Scripts/Runtime/UpdateSystem/Layers.meta` |
| F2 | M × 1 | `tools/InputSystemOfflineTests/InputSystemOfflineTests.csproj`。Compile の path 1 行だけ |
| F3 | R100 × 48 | 下の 24 件の `.cs` と `.cs.meta` |
| F3 | A × 1 | `Scripts/Foundation/DebugSocket/Generated.meta`。新しい GUID（重複は (c) で見る） |
| F3 | M × 1 | `protocol/debugsocket/meta.yaml`。`unity` の `output_dir` 1 行だけ |

F3 の 24 件（base で先頭に `// <auto-generated` が在る物の全部）:

- `CapabilityHandshakeHelloEnvelopeV1`、`CapabilityHandshakeWelcomeEnvelopeV1`
- `DebugCommandEnvelopeV1`、`DebugCommandResultEnvelopeV1`
- `DebugSocketEnvelopeV1`、`DebugSocketMessageType`、`DebugSocketServiceStatusEnvelopeV1`、`DebugStudioCapability`
- `DebugTelemetryEnvelopeV1`、`DebugTelemetryPayloadV1`
- `HierarchyChangeKind`、`HierarchyDeltaEnvelopeV1`、`HierarchyNodeChangeDtoV1`、`HierarchyNodeDtoV1`、`HierarchyNodeFlags`、`HierarchySnapshotEnvelopeV1`
- `InspectorDetailEnvelopeV1`、`InspectorDetailState`、`InspectorPropertyDtoV1`、`InspectorPropertyFlags`、`InspectorQueryEnvelopeV1`、`InspectorQueryFlags`、`InspectorSectionDtoV1`、`InspectorSectionKind`

AC1 (c) のコマンド（Bash。出力が `Generated.meta` の 1 行だけなら合格）:

```bash
M=unity/Assets/OneStarMaker/Scripts/Foundation/DebugSocket/Generated.meta
G=$(git show <head>:$M | tr -d '\r' | sed -n 's/^guid: //p')
git grep -l "^guid: $G" <head> -- '*.meta'
```

- 不合格の例: `.meta` の置き忘れで R100 が足りない。本文を 1 文字直して R099。`internal.meta` の `D` が無い。Mapping の partial まで `Generated/` へ移した。csproj の `Nullable` も変えた（(a) の 59 行は同じなので (b) で見る）。既存のフォルダの `.meta` を写して `Generated.meta` にした（(a) と (b) は通るので (c) で見る）。
- 移した file の GUID と所属 assembly は AC1 (a) から決まる。`.meta` が R100 なら GUID は同じで、移動先に別の asmdef・asmref が無いので assembly も同じになる。別の検査は足さない。
- ここでは答えない問い: F4 以降の配置（上位計画）。
- スライス分割の判断: 1 つにまとめる。3 件とも変更の理由は「配置の規則に合わせる」で、レビュー・Unity の確認・マージを 1 回で済ませられる。F3 だけ生成器の出力先を変えるので、commit を分けて外せるようにする。
- 判定定義: AC1〜AC6 を全部満たせば GO。1 つでも欠ければ NO-GO。
- 停止規則: 移す C# の本文、ほかの製品 code、asmdef、生成器の code を変えないと AC を満たせないと分かったら、そこで止めて Phase A へ返す。満たしたら終わり、隣の領域へ広げない。
- **F3 だけを外してよい。** NO-GO の時、F3 の commit と 27 章の `Generated/` の記述を外した head が次を全部満たせば、F1・F2 を GO にする。F1・F2 のどちらかが満たせない時は、全体を NO-GO にする。
  - AC1 の (a) は F1 の 5 行と F2 の 4 行の計 9 行。(b) の `M` は csproj の 1 件。(c) は対象外。AC2・AC4・AC6 は同じ。AC3 は対象外。
  - AC5 は F1・F2 の 4 class・34 件。F3 の 4 class は filter から外す。
  - head が変わるので、全部をその head で取り直す。run の回数も 0 から数える。
  - F3 は、理由を書いて上位計画 §2 の F3 の行へ「未着手」として戻す。
- A3 後の例外承認: なし / 決定記録: なし / 未決事項: なし

## 3. 責務マップ

責務・所有者・寿命・依存・公開面・行数は、どのファイルも変わらない。配置だけを変える。新しいフォルダは `Generated/` の 1 つで、境界は「生成器が書く物か、人が書く物か」。行数の警報に当たる変更は無い。

## 4. 実装計画

Unity Editor を閉じた checkout で、リポジトリのルートから行う。1 つの移動を 1 つの commit にし、文書は別の commit にする。

1. **F1**: 2 組を `git mv` で移し、`internal.meta` を `git rm` で消す。
2. **F2**: 1 組を `git mv` で移し、`Layers.meta` を消し、csproj の Compile の path を直す。`Link` は変えない。
3. **F3**: `Generated/` と `.meta` を作り、24 組を `git mv` で移し、`output_dir` の末尾に `/Generated` を足す。生成器は流さず `--check` だけを流す（流すと改行だけの変更が `git status` に出る）。
4. **文書**: [Architecture 27 章](../../unity/Assets/Docs/Architecture/27-folder-structure.md) の §2 に、機能フォルダの中の置き場（上位計画 §1 の `Abstractions/`・`Implements/`・`Api/` と、生成物の `Generated/`）を短く足す。判定 C の前に入れる（後から足すと、`docs/` の外の差分なので AC5 の run を取り直す事になる）。
5. Unity を開く前に、disk に残る空の `internal/` と `Layers/` を消す。中に file が在れば消さずに止める。

本文、namespace、using は触らない。対象は Scene や asset から参照されない script なので、Editor の `move_asset` は要らない。

## 5. テストとレビュー計画

- 起点 filter と判定必須テスト（同じ）: `RenderEnvironmentLeaseTests|UnityRenderEnvironmentSinkTests|SeasonLightingPresetTableTests|InputManagerTests|DebugSocketProtocolRoundtripTests|ProtocolGoldenCrossContractTests|ProtocolBackwardCompatibilityTests|TelemetryEnvelopeRoundtripTests`

| | class（件数） | 見る物 |
|---|---|---|
| F1 | `RenderEnvironmentLeaseTests`（15）、`UnityRenderEnvironmentSinkTests`（2）、`SeasonLightingPresetTableTests`（5） | 取得・適用・返却、検証の失敗、装置の復元、ゲーム側が作る値 |
| F2 | `InputManagerTests`（12） | 入力の Layer の順序 |
| F3 | `DebugSocketProtocolRoundtripTests`（5）、`ProtocolGoldenCrossContractTests`（8）、`ProtocolBackwardCompatibilityTests`（2）、`TelemetryEnvelopeRoundtripTests`（8） | 生成物の直列化と、手書きの Mapping との結合 |

- 型名を参照するほかのテスト（VFX の時間、Debug command など）は足さない。中身が同じ移動で壊れうるのはコンパイルと再取込で、それは上の run が全 assembly で確かめる。
- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -Filter '<上の filter>' -OutputRoot <空の証拠出力先>`。描画は要らない。
- run の前: Library の在る checkout を使い、Editor を閉じ、`git status --porcelain` が空である事を確かめる。Library が無ければ先に 1 回起動して温め、既知の書き戻し（[実測の事実](../../.agents/skills/osm-unity-editor/references/editor-eval-facts.md)）の `UniversalRenderPipelineGlobalSettings.asset` だけを戻してから始める。
- 終了 stall: [停止規則](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) に従う。強制で止めた run は AC5 の証拠にせず、取り直す。判定 C の run は 1 つの head につき合計 3 回までとし、3 回とも自然終了しなければ owner に返す。
- B の確認: AC1〜AC4 と、上の filter を 1 回。その後に PR へ push する。
- C の確認: 発見 C は AC1 と §1・§3 の照合。続けて判定 C が AC1〜AC6 を取る。B とは別の session が行い、発見 C と判定 C は同じ session でよい。
- offline .NET の証拠の出所（AC3・AC4）: `手元の実行が必須`（どちらも数秒で終わり、CI の結果を照合する方が手間になる）
- 新しい単体テスト: なし。ロジックを足さない。
- 誤った実装の patch: なし。挙動を変えないので、誤りは AC1 の差分に出る。
- 全回帰ゲート: `流さない`
- 15 分以上の実行: なし（見込み。超えたら `flow.md` の費用の規則に従う）
- 操作・実行時・目視の条件: なし。動作確認は `対象なし`
- 未知の操作経路・人間の判断が要る条件・高コスト証拠・照合 script: なし
- 独立レビュー・証拠の監査: `省略`（`risk: normal`）
- A0/A1 の担当: Claude Opus 5.6（Anthropic）

### 5.1 A2 の独立レビューと A3 の採否

- 固定入力: base は `c2228619a7356484b6b6f9b771fb493ce1dd26be`（計画の時の base。`develop` を取り込む前の値）。初稿の sha256 は `38af11bd33f06e1c72bf711a84e40b8652dc7e38eaa166b04973597d04b3dd1c`、上位計画の改訂案は `499abb50014f8ebe05b9c6d36eef9988797761db72989d042a66004e3f8f8835`。目的と利用者の 2 行（改行でつないだ UTF-8）は `03ebc2594a7ce4f8c15de56fc5055e447d8337ebec7396dddb72497c6470941e`。
- 担当: どちらも Claude Opus 5.6（Anthropic）の、初稿を書いた会話を持たない別の context。revision 1 の A2 は範囲が違うので、ここの根拠にしない。
- 目的レビュー: 保証すべき物は本書と一致した。採用は 2 点で、規則から外れた場所がほかにも在る事と、「外」の範囲を §1 に書いた。
- アーキテクチャゲート: 移動先・依存・寿命・公開面に反対なし。次の指摘を全部採用した。

| 指摘 | 反映 |
|---|---|
| `--name-status` だけでは、csproj と meta.yaml に別の変更が混ざっても通る | AC1 の (b) |
| F3 だけを外す時の、期待値・run の数え方・F3 の行き先が無い | §2 の「F3 だけを外してよい」 |
| 27 章への反映を判定の後に行うと、AC1 と run の再利用に当たる | §4 の 4 と AC1 の除外 |
| AC2 のコマンドが無い、Validator の呼び手の記述が不正確 | AC2、§1 |
| 旧フォルダの検索と、`.meta` が無い事の確認は AC1 と重なる | 削った（AC3、AC6） |
| 上位計画: F7 を待たせる根拠が引用先と合わない、マージ済みの PR を調整相手として書いている | 上位計画 §2〜§5 |

- PR #418 のレビュー（2027-01-01、対象は `e765cb98`）: 配置の方針と commit の分け方は妥当。AC1 の 2 点を両方採用した。

| 指摘 | 反映 |
|---|---|
| F3 を外すと `M` は 1 件になり、(b) の「2 件」が成り立たない | (b) を「対象の行のうち `M` の全件」にし、F3 を外す時の件数を書いた |
| 新しい `Generated.meta` の GUID の重複は、R100 でも (b) でも分からない | (c) を足した。既存のフォルダの `.meta` を写した tree で、(a)・(b) が通り (c) が 2 件を返すことを確かめた |

- 再レビュー（同日、対象は `3e44ccd5`）: 2 件とも解消、追加の阻害なし。凍結に進めてよいと判断された。

## 6. Phase B 実装結果

- 実装: §4 のとおり、移動ごとに commit を分けた。

| commit | 中身 |
|---|---|
| `cfa57e27` | F1。2 組を移し、`internal.meta` を消した |
| `e94368b0` | F2。1 組を移し、`Layers.meta` を消し、csproj の Compile の path を直した |
| `ad1d9789` | F3。24 組を `Generated/` へ移し、`output_dir` を直した |
| `6a1fbbea` | 27 章 §2.1 に、機能フォルダの中の置き場の表を足した |

- HANDOFF との差: なし。27 章には、フォルダを分けても依存の境界にはならない事と、全部の機能フォルダが揃っているわけではない事も書いた。
- 手元の確認（2027-01-01、対象は `develop` を取り込む前の `6a1fbbea`。B の確認で、判定 C の証拠ではない）:

| ID | 結果 |
|---|---|
| AC1 | (a) 59 行（R100 54、`A` 1、`D` 2、`M` 2）。(b) 2 件とも `1 1` で、path だけ。(c) `Generated.meta` の 1 件だけ |
| AC2 | contract-audit はエラー・警告 0、docs-audit はエラー 0・既存の警告 7。CI は push の後に見る |
| AC3 | 56 件一致、exit 0 |
| AC4 | 13 件合格、exit 0 |
| AC5 | §5 の filter を 1 回。自然終了（`watchExit=0`、`forcedStop=false`）、step は `passed`・`exitCode=0`。8 class の 57 件が全部 `Passed` で、class ごとの件数も §5 の表と一致。compile error 0、所要は約 4 分 |
| AC6 | run の後の `git status --porcelain` は空。`Environments/internal` と `UpdateSystem/Layers` は無い |

- **`develop` の取り込み:** Phase C の前に、#416（DebugStudio の Telemetry 保持の移設）までを含む `develop` を `80633c9e` で取り込んだ。衝突は無い。§2 のとおり base は `git merge-base origin/develop <head>` の値に替えた。取り込んだ head で AC1〜AC4 を確かめ直し、AC1 の 59 行は取り込み前と同じで、`--check` は 56 件一致、offline は 13 件合格、検査はエラー 0 だった。AC5 の run は流し直していない（取り込んだ変更は対象の file に重ならず、判定 C がこの head で流す）。
- 未実行: 取り込み後の head での AC5・AC6 と、AC2 の CI（この記録の時点では push の前）。全回帰は計画どおり流さない。
- Phase B 担当・モデル・ベンダー: Claude Opus 5.6（Anthropic）

### 動作確認

対象なし（§5）

## 7. Phase C

- 引継ぎの照合（2027-01-01）: 渡された SHA、HEAD、PR の状態ブロックが一致し、作業ツリーは clean。implementation head から HEAD までの差分はこの HANDOFF だけ。

### 発見 C

- 対象: `80633c9e`。base からの完全 diff を、AC1 と §1・§3 に照らして読んだ。
- 構造適合: 合う。差分は計画の 59 行と集合で一致した（期待の 59 行は §2 の表から独立に作った）。base の `DebugSocket/` 直下で自動生成の印が在る file は 24 件で、§2 の一覧とも `Generated/` の中身とも一致し、手書きの 6 件は直下に残る。移動先の配下に別の asmdef・asmref は無い。`RenderEnvironmentValidator` の製品 code の呼び手は `RenderEnvironment` だけ。27 章の追記は上位計画 §1 の規則と合う。責務・公開面・依存・行数の変化は無い。
- 旧 path の残り: 現行の code・設定・文書に無い（過去の記録と固定 URL を除く）。
- 現在の問いを阻害する findings: なし
- 後続へ送る findings: なし

### 判定 C

**判定: GO。** AC1〜AC6 を全部満たした。F3 を外す必要は無い。

| ID | 結果（2027-01-01） |
|---|---|
| AC1 | 合格。(a) 59 行（R100 54、`A` 1、`D` 2、`M` 2）で、欠け・余分・重複なし。(b) `M` の 2 件とも `1 1` で、変わったのは path だけ。(c) `Generated.meta` の 1 件だけ |
| AC2 | 合格。contract-audit はエラー・警告 0、docs-audit はエラー 0・既存の警告 7。CI は `5143ebdf` で全部 `success`（`unity-null-analyzer` だけは入力の選別で対象外の `skipped`） |
| AC3 | 合格。`80633c9e` を新しく checkout した clone で最初に流し、56 件一致、exit 0 |
| AC4 | 合格。同じ clone で 13 件合格、exit 0 |
| AC5 | 合格。1 回目の run が自然終了（`watchExit=0`、`forcedStop=false`）、step は `passed`・`exitCode=0`。XML は 57 件で全部 `Passed`、class ごとの件数は §5 の表と、test 名は head の source と一致。compile error 0、所要は約 1 分 20 秒 |
| AC6 | 合格。run の後の `git status --porcelain` は空で、`Environments/internal` と `UpdateSystem/Layers` は無い |

- 対象の checkout: AC2・AC5・AC6 は `5143ebdf` の作業ツリーで取った。head との差はこの HANDOFF だけで、読む検査は docs-audit だけ。この記録を書いた後に流し直し、エラー 0・警告 8 だった（増えた 1 件は、この HANDOFF を harvest する時期だという案内）。
- AC5 の補足: Library は Phase B の run で温まっていた物を使った（§5 の「run の前」のとおり）。`OneStarMaker.Runtime` と `OneStarMaker.Foundation` はこの run では再コンパイルされず、Phase B の run の時に作られた assembly が使われた。その compiler の入力は新しい path の 3 件と 24 件で、旧 path は無い。2 つの assembly の source は、その後の取り込みで変わっていない。
- 実行したコマンド: §2 と §5 のとおり。filter は §5 の物をそのまま使った。Unity の run は 1 回（上限 3 回）。
- 使用した evidence bundle: §0 の取得案内。stage とは別の process が fetch し、manifest の 34 file の hash が一致した。
- 判定必須のうち未実行: なし / 検証の後の head の変更と再利用: なし / 発見段階で限定実行した重い検証: なし
- 未確認事項: この記録を push した後の最終 head の CI（Phase D が見る）
- 担当・モデル: Claude Opus 5.6（Anthropic）。発見 C と判定 C は同じ session で、Phase B とは別の session。Phase A・B と同じ系列なので、共通の盲点がありうる。

### 全回帰ゲート

- 状態: 流さない

## 8. Phase C'

- 独立レビュー: 省略（risk: normal） / 証拠の監査: 省略（risk: normal）

## 9. Phase D

未着手
