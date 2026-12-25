# VerifyPlaySequenceTests を Variant profile の選択から切り離す

test だけの小さい修正なので、[テンプレート](../../.agents/skills/osm-workflow/references/handoff-template.md) の欄のうち該当する物だけを書く。

## 0. メタデータ

- type: `slice`
- status: `B`
- branch: `claude/verify-play-variant-isolation`
- implementation base commit: 05dbd63ac4546407623b629fdc1b973e21a10568
- implementation head commit: 252ebaeeb4d141e98c01c193032c9b0707ad06f1
- A3 凍結記録: 着手の根拠は owner の 2026-12-26 の依頼（現象・原因・やる事・製品を変えない事を指定）。別の凍結承認は取っていない
- risk: `normal`（test の 2 file だけ。独立レビューと証拠の監査は省略）
- harvest to: なし（理由は test の code のコメントに在る）
- 引継ぎ票: 次は Phase C（新しい session）。差分を §2 と常時契約で読み、§5 の限定 run を取る。その後に全回帰ゲートを 1 回。Unity の実行の権限が要る。マージは owner の指示を待つ

## 1. 目的と対象外

- 目的: PC の Variant profile の選択が在っても無くても `VerifyPlaySequenceTests` の 4 件が通る。`BuildVariantProfileSceneVariantTests` が途中で止まっても、利用者の選択に test の値を残さない
- 利用者: なし
- 対象外: 製品の振る舞い、選択が在る時に検証 Play を拒否する規則、過去の run が既に残した選択の修復
- 現況:
  - 4 件は実物の開始検査 `PlayAsLauncher.CheckLaunchConflicts` を通り、`SceneVariantRuntimeBridge.EditorSceneVariantResolver` 経由で `DeveloperVariantSettings` の選択を読む
  - `Injector_DistinguishesNoProfileAndExplicitEmptyProfile` は `SetActiveProfileGuid` を呼ぶ。この method は `Save(true)` で `UserSettings` の file へ即座に保存する。保存する値は空、Production の順なので、TearDown の前に run が止まるとどちらかが残る

## 2. 受け入れ条件

| 条件 | 確かめ方 |
|---|---|
| AC1 Production を選択した状態で、`VerifyPlaySequenceTests` の全件が通る | 選択を Production にした限定 run。base では名指しの 4 件が赤 |
| AC2 選択が無い状態でも、同じ全件が通る | 選択を空にした限定 run |
| AC3 `BuildVariantProfileSceneVariantTests` は利用者の選択の file へ書かない | 限定 run の前後で file の hash と最終書込み時刻が同じ。base では最終書込み時刻が変わる |
| AC4 製品の code を変えない | 差分が test の 2 file と `docs/` だけ |

- 判定定義: AC1〜AC4 が全部成り立てば GO
- 未決事項: なし

## 3. 責務マップと決めた事

| file | 変更 |
|---|---|
| `VerifyPlaySequenceTests.cs` | SetUp で resolver を外し、TearDown で戻す。`PlayEntryDecisionTests` と同じ形。利用者の file に触らないので、途中で止まっても選択は変わらない |
| `BuildVariantProfileSceneVariantTests.cs` | 選択の差し替えを、既存の `SetField` でメモリ上の field だけに行う |

- 選択を退避して戻す形にしなかった理由: 途中で止まった run では戻す処理が走らず、AC3 と同じ穴を増やすため
- 保存しない setter を製品に足さなかった理由: 使うのが test だけのため

## 5. テスト

- 限定 run の filter: `SampleGame\.Tests\.Editor\.Build\.VerifyPlaySequenceTests\.|OneStarMaker\.Tests\.Editor\.Build\.BuildVariantProfileSceneVariantTests\.`
- 実装の担当が、同じ filter で base と head を Production 選択の状態で 1 回ずつ流す（赤と緑の確認）。判定の証拠にはしない
- 判定必須: head で、Production 選択と選択なしを 1 回ずつ
- 全回帰ゲート: `-WithGraphics`、空 filter。元の現象と同じく Production を選択した状態で流す

## 6. Phase B 実装結果

- 実装: §3 のとおり
- 限定 run: 下の表
- 機械検査: `contract-audit` エラー 0・警告 0、`docs-audit` エラー 0・既存の警告 6

| 版 | 選択 | 結果 | 選択の file |
|---|---|---|---|
| base | Production | 25 件中 4 件が赤（依頼の 4 件。文面も同じ） | 内容は戻るが、最終書込み時刻が変わる（test が保存している） |
| head | Production | 25 件すべて Passed、step `passed`・exit 0、自然終了 | hash も最終書込み時刻も不変 |

未実行: 選択なしの限定 run と全回帰（Phase C）

## 7. Phase C

未実施

## 8. Phase C'

独立レビュー: 省略（risk: normal）。証拠の監査: 省略（risk: normal）
