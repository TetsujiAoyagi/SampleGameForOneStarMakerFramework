# VerifyPlaySequenceTests を Variant profile の選択から切り離す

test だけの小さい修正なので、[テンプレート](../../.agents/skills/osm-workflow/references/handoff-template.md) の欄のうち該当する物だけを書く。

## 0. メタデータ

- type: `slice`
- status: `D`
- branch: `claude/verify-play-variant-isolation`
- implementation base commit: 05dbd63ac4546407623b629fdc1b973e21a10568
- implementation head commit: 252ebaeeb4d141e98c01c193032c9b0707ad06f1
- A3 凍結記録: 着手の根拠は owner の 2026-12-26 の依頼（現象・原因・やる事・製品を変えない事を指定）。別の凍結承認は取っていない
- risk: `normal`（test の 2 file だけ。独立レビューと証拠の監査は省略）
- harvest to: なし（理由は test の code のコメントに在る）
- 引継ぎ票: 次は Phase D。owner のマージの指示を待つ。指示の後に、この HANDOFF を削除してからマージする（`docs/` だけの変更なので全回帰は流し直さない）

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

B では未実行: 選択なしの限定 run と全回帰（§7 で実施）

## 7. Phase C

- 担当: 実装に関わっていない別の文脈（実装と同じモデル系列なので、共通の盲点はありうる）
- 発見 C: 阻害の指摘なし。選択の file へ保存する呼び手は設定画面だけで、test からの呼び出しは残っていない
- 判定 C: GO。対象の head は 6cb04513fd796b00153a953b53ef0ee2c5812255（code は implementation head と同じ）

| 条件 | 結果 |
|---|---|
| AC1 Production 選択 | 25 件すべて Passed、step `passed`・exit 0、自然終了 |
| AC2 選択なし | 25 件すべて Passed、step `passed`・exit 0、自然終了 |
| AC3 file へ書かない | 上の 2 本と全回帰の 3 本とも、前後で hash と最終書込み時刻が同じ |
| AC4 製品を変えない | 差分は test の 2 file とこの HANDOFF だけ |

- 確かめていない事: run を途中で強制停止する実験と、窓のある Editor の Test Runner からの実行。止まっても選択が変わらない事は、保存の呼び出しが無い事と、run の前後で file が不変な事からの判断

### 全回帰ゲート

- 状態: 通過（head 6cb04513fd796b00153a953b53ef0ee2c5812255）
- コマンド: `watch-unity-run.ps1` 越しに空 filter・`-WithGraphics`。Production を選択した状態
- 結果: step `passed`・exit 0。total 6021 / passed 5957 / failed 0 / skipped 64（すべて Explicit）/ inconclusive 0、root は Passed。自然終了
- 所要: 約 53 分（順番待ち約 1 分を含む）
- run の後に `develop` は PR #348（SceneKernel）で進んだ。触る file が重ならないので、統合した結果では流し直していない
- 原記録: 作業した worktree の `TestResults/vpv/`（git 管理外、未保存）

## 8. Phase C'

独立レビュー: 省略（risk: normal）。証拠の監査: 省略（risk: normal）
