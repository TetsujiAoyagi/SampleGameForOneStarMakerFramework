# Update Element の例外を、その Element の中に留める

## 0. メタデータ

- type: `slice`
- status: `D`
- branch: `claude/update-element-exception-isolation`
- implementation base commit: `b3e06893b7e6d1b278a457c05b4d99310f204c72`
- implementation head commit: `84556d8d7d8f0686563358b5ccb799cfe1cdabee`
- A3 凍結記録: owner（TetsujiAoyagi）が 2026-12-30 に revision 1 を凍結。対象は commit `4d6d74580dbc171e6acda9c6aeeed5a413a36c85` の本文。根拠は進行役の session での明示の承認と、PR #396 の再レビュー（同じ head を読み、追加の指摘なし）
- risk: `high`（全 Element が通る更新基盤の挙動を変え、公開 API を 1 つ足すため）
- owner: TetsujiAoyagi
- created: 2026-12-30
- expires: 2027-01-31
- harvest to: `docs/updater/UPDATER_CURRENT_SPEC.md`、`README.md`
- Phase A snapshot / Phase B result / evidence bundle / C' blind bundle の取得案内・状態: 未生成
- 引継ぎ票: Phase D の完了。次は進行役がマージと後始末をする。

## 1. 目的と対象外

- 目的: 1 つの Update Element の Update / LateUpdate が例外を投げても、同じフレームの他の Element の更新と、フレーム末尾の反映・構造変更の適用が止まらない。どの Element が投げたかを、開発者が後から特定できる。
- 利用者: OSM の上でゲームを作る開発者（Element を書いて `UpdateSystemRuntime` に登録する人）。
- 対象外（今の挙動を変えない）:
  - `OnElementStart`、native backend、main-thread apply、構造変更の適用の例外。どれも今までどおり伝播する。
  - `UpdaterDriver` への finally の追加。
  - 投げた Element の自動停止・登録解除、投げた Element の状態の巻き戻し。
  - Streaming のループなど、他の堅牢化。見つけた物は PR に書くだけにする。
- 現況:
  - `SequentialUpdateExecutionBackend.ExecuteManaged` に try/catch が無い。例外は `UpdateLayer.RunManagedPhase` → `UpdateCoordinator.RunUpdate` / `RunLateUpdate` → `UpdaterDriver` を抜けて Unity が Console と Player.log に 1 件出す。型も handle も layer も出ない（stack trace から読むしかない）。
  - `AGENTS.md` の常時契約「1つの `UpdateSystem` の例外で、他のシステムの `Tick` を止めない」に反する。`UpdateCoordinatorTests` の 2 件が逆の挙動を固定している。
  - managed Element を実行する backend は `SequentialUpdateExecutionBackend` だけ。`JobSystemUpdateProcessorBackend.ExecuteManaged` は `NotSupportedException` を投げるだけで Element を呼ばない。製品が作る `UpdateCoordinator` は `UpdateSystemHost` の 1 か所で、既定の backend を使う。
  - `AppLoggerFactory` は rolling file と DebugStudio への stream に出すが、Unity の Console / Player.log には出さない。逆に Unity のログは rolling file にも DebugStudio にも入らない。
- UC ごとの利用者の入力: なし（Element を登録する今の手順は変わらない。logger は Bootstrap が渡す）。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: managed Element の Tick の例外を、挙動の他の部分を変えずに Element の境界で止められるか。
- 不変条件:
  - **I1** managed Element の Update / LateUpdate の例外で、同じフレームの他の managed Element、後の Layer、フレーム末尾の処理が飛ばない。
    - 崩しうる経路: backend の loop、例外を記録する処理自身の失敗（`ILogger` の provider が投げる、例外の `ToString()` が投げる、識別のための handle の取得が範囲外になる）、`RunManagedPhase` の後の buffer の片付け。
  - **I2** 捕まえた例外が黙って消えない。
    - 崩しうる経路: logger が結ばれる前の例外、`ILogger` だけに出して Console と test から見えなくなる形。
  - **I3** start・native・apply・不正な phase の例外は今までどおり伝播する。
    - 崩しうる経路: loop 全体や `RunManagedPhase` を try で囲む形（不正な phase まで飲み込む）。
  - **I4** 例外が無いフレームの実行順と GC Alloc は変わらない。
    - 崩しうる経路: Element ごとの closure、毎フレームの文字列や report object の生成。
  - 探索した境界: `Foundation/UpdateSystem` の全 backend・Layer・Coordinator、`Runtime/UpdateSystem/Hosting`、Bootstrap の logger と host の生成順、`RunUpdate` / `RunLateUpdate` を呼ぶ全 test。`Assert.Throws` で managed の伝播に頼る test は、置き換える 2 件だけだった。
  - 未確認: Element の callback の中から同じ Coordinator の `RunUpdate` を入れ子で呼ぶ使い方（今も buffer が壊れるので対象にしない）。
- 成立条件: 投げた Element が、型・handle・phase・layer・frame で識別できる記録を残し、次の phase と次のフレームも呼ばれる。
- 受け入れ条件:

| AC | 条件 | 対応 | test（`OneStarMaker.Tests.UpdateSystem`。別の namespace は明記） |
|---|---|---|---|
| AC1 | Update で 1 つが投げても、同じ Layer の後続と後の Layer が同じフレームで走り、`RunUpdate` は投げずに戻る。LateUpdate も同じ | I1 | `UpdateCoordinatorTests.RunUpdate_update例外でも同じlayerの後続と後のlayerが同じフレームで走る`、`UpdateCoordinatorTests.RunLateUpdate_lateUpdate例外でも同じlayerの後続と後のlayerが同じフレームで走る` |
| AC2 | 先行の Element が `EnqueueMainThreadApply` で command を積み、後続の Element が LateUpdate で登録解除を要求してから投げる。同じフレームの `ApplyMainThreadChanges` で command がちょうど 1 回反映され、`ApplyStructuralChanges` で投げた Element が外れ、次のフレームは呼ばれない | I1 | `UpdateElementFailureTests.RunLateUpdate_解除を要求してから投げても同じフレームで反映と解除が済む` |
| AC3 | 投げた Element は同じフレームの LateUpdate も次のフレームも呼ばれる。例外 1 回につき Unity の Error ログ 1 件と `ILogger` の Error 1 件（logger が結ばれている時）が出る。どちらも型・handle・phase・layer・frame と例外を含み、同じ型の 2 つの Element を handle で見分けられる | I2、成立 | `UpdateElementFailureTests.投げ続けるElementは毎フレーム呼ばれ例外1回につき識別できる記録が1件ずつ出る` |
| AC4 | 記録の処理が投げても、後続の Element は走り、記録は消えない。`ILogger` が投げた時は、Unity の Error 1 件が普段どおり出る。例外の `ToString()` が投げた時は、識別の行と例外の型名を持つ Unity の Error 1 件が出る | I1、I2 | `UpdateElementFailureTests.RunUpdate_loggerが投げても後続が走りUnityログは残る`、`UpdateElementFailureTests.RunUpdate_例外のToStringが投げても後続が走り識別行は残る` |
| AC4b | 実物の `AppLoggerFactory` の rolling JSON に、型・handle・phase・layer・frame と例外を持つ行が 1 件出る（変換に失敗して行ごと捨てられない） | I2 | `UpdateElementFailureTests.RunUpdate_例外の記録が実物のrollingJSONに残る` |
| AC4c | handle の列が Element の列より短い batch（公開 ctor から直接作る。handles が空、elements が [投げる A, 正常な B]）でも、B が 1 回走り、`handle=unknown` と index、元の例外を持つ Unity の Error が 1 件だけ残る | I1、I2 | `UpdateElementFailureTests.ExecuteManaged_handleを取れない例外でも後続が走りindexつきの記録が残る` |
| AC5 | 例外が無いフレームの `RunUpdate` + `RunLateUpdate` の `GC.Alloc` は 0 件（`ProfilerRecorder`。同じ recorder が確保を検出できる事を、先に陽性対照で確かめる）。実行順の既存 test は変更なしで通る | I4 | `UpdateElementFailureTests.例外が無いフレームのUpdateとLateUpdateはGCAllocしない`、既存の順序の test |
| AC6 | 不正な phase は今までどおり `ArgumentOutOfRangeException` を投げ、Element を呼ばず、記録も出さない。start・native・apply の例外の既存 test は変更なしで通る | I3 | `UpdateElementFailureTests.ExecuteManaged_不正なphaseは記録せずに投げる`、既存の `ActivatePendingRegistrations_start例外は…`、`RunUpdate_nativeBackendが例外を…`、`RunUpdate_pipeline例外時も…`、`ApplyMainThreadChanges_command例外が…` |
| AC7 | 製品の起動経路（BeforeSceneLoad）で作られた Coordinator に、起動時の logger factory の logger が結ばれている | I2 | `OneStarMaker.Tests.Bootstrap.BeforeSceneLoadServiceStagingTests.UpdateElementFailure_IsWrittenToTheBootstrapLoggerFactory` |
| AC8 | 契約と逆を固定していた 2 件は、AC1 の 2 件に置き換わっている（削除・skip・`Ignore` にしない） | I1 | 差分で確認 |
| AC9 | README の「例外の捕捉は各 system が行う」と `UPDATER_CURRENT_SPEC.md`、伝播を前提にした code のコメント 2 か所が新しい挙動と一致する | — | 差分で確認、`docs-audit` |

- AC2 と `UpdaterDriver`: driver は変えない。`LateUpdate` は `RunLateUpdate` → `ApplyMainThreadChanges` → `ApplyStructuralChanges` を続けて呼ぶだけなので、`RunLateUpdate` が投げずに戻る事（AC1）で末尾に届く。test は同じ順に API を呼ぶ。
- ここでは答えない問い（所有する後続は無い。PR に書く）: start の 1 件の失敗で同じ回の残りの活性化が止まる事、native・apply の失敗時の終端の扱い、Streaming のループの catch の位置。
- スライス分割の判断: 分割しない。変更理由は 1 つで、記録と隔離は片方だけでは成り立たない（記録の無い隔離は例外を隠す）。
- 判定定義: GO = AC1〜AC9 が全部成立し、§5 の誤った実装の patch で名指しの test が赤になる。それ以外は NO-GO。
- 停止規則: 最低条件を満たし、致命的な反証が無ければ GO で終える。
- A3 後の例外承認: なし
- 決定記録: なし
- 未決事項: なし

### 決めた事と理由

1. **捕まえる場所は、backend の Element 1 件の呼び出しだけ。** `switch` の各 case の中で callback だけを `try` で囲む。不正な phase の `default` は `try` の外に残す（I3）。Element が 0 件の batch で不正な phase が投げない今の挙動も変わらない。
2. **捕まえる型は `Exception` の全部。** `OperationCanceledException` も分けない。同期の callback から抜けた例外は、種類によらず他の Element を止める理由にならない。
3. **記録は 2 か所へ 1 件ずつ出す。** `UnityEngine.Debug.LogError` と `ILogger<UpdateCoordinator>`。
   - `ILogger` はログの標準（Architecture 10.7）で、rolling file と DebugStudio に届く。ただし Console には出ない。
   - 今は伝播した例外を Unity が Console と Player.log に出している。`ILogger` だけにすると、開発者の手元で見えていた失敗が見えなくなり、Element の中の失敗を今は落としている test も緑になる（Unity の test runner は、期待していない Error ログで test を落とす）。だから Unity のログも残す。10.7 の「`Debug.LogError` を直接使わない」の例外になるので、理由を code のコメントと仕様書に書く。種別は Unity の `Exception` から `Error` に変わる（Play の起動記録は両方の合計で失敗を判定するので、判定は変わらない）。
   - logger factory は `UpdateSystemHost` より後に作られるので、後から結ぶ口が要る。結ぶ前と、logger factory の破棄の後の例外は、Unity のログだけを保証する。
4. **ログの量は、例外 1 回につき 1 件で、間引かない。** 毎フレーム投げる Element は毎フレーム出る。今の Unity のログの量と同じで、増えるのは `ILogger` の側の 1 件。間引きには Element ごとの状態と、解除・原因の変化での戻し方が要り、途中で原因が変わった事を隠す。`VfxSystem` の Tick の失敗も同じ扱いである。先頭の 1 行と識別の項目が毎回同じなので、Console の Collapse と DebugStudio の検索でまとめて見られる。
5. **保証の範囲は、既定の `SequentialUpdateExecutionBackend`。** managed Element を実行する backend はこれだけなので、製品の全 managed Element に当たる。`JobSystemUpdateProcessorBackend.ExecuteManaged` の `NotSupportedException` は配線の誤りなので伝播のままにする。`IUpdateExecutionBackend.ExecuteManaged` のコメントに「managed Element を実行する backend は、Element ごとに例外を隔離する責任を持つ。Coordinator は捕まえない」と書く。外の backend 向けの記録の公開 API は、使う実装が無いので作らない。
6. **継続は状態の整合の保証ではない。** 投げた Element は途中までの変更を持ったまま、次の phase と次のフレームも呼ばれる。仕様書に書く。

## 3. 責務マップ

`F` = `unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem`、`T` = `unity/Assets/OneStarMaker/Tests`

| file | 責務・変える理由 | 依存・公開面・寿命 | 行数（今 → 予想） |
|---|---|---|---|
| `F/Backends/SequentialUpdateExecutionBackend.cs` | Element ごとの隔離 | 公開面は不変 | 46 → 約 65 |
| `F/Batches/ManagedElementFailureLog.cs`（新規） | 捕まえた例外を、識別できる形で Unity ログと `ILogger` へ 1 件ずつ出す。自分は決して投げない | `internal sealed`。Coordinator が 1 つ所有し、`ILogger` の参照だけを持つ（破棄しない） | 約 75 |
| `F/Batches/ManagedExecutionBatch.cs` | layer と記録先を batch に載せ、`internal void ReportElementFailure(int index, Exception)` を足す | 公開 ctor は残し、件数の一致も今までどおり検査しない（layer は `unknown`、記録は Unity ログだけ）。handle の取得は、報告の保護の内側でする。`internal` ctor を足す | 35 → 約 70 |
| `F/Layers/UpdateLayer.cs` | batch に layer id と記録先を渡す | `internal` ctor を足し、公開 ctor はそこへつなぐ | 369 → 約 385 |
| `F/World/UpdateCoordinator.cs` | 記録先を所有し、logger を結ぶ口を持つ | **公開 API の追加はここだけ:** `void SetLogger(ILogger<UpdateCoordinator> logger)` | 516 → 約 535 |
| `F/Contracts/IUpdateExecutionBackend.cs` | 隔離の責任をコメントに書く | 署名は不変 | +5 |
| `unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs` | logger factory を作った直後に Coordinator へ logger を結ぶ（1 文） | host が null でも投げない形にする（既存の test が、hook の中の ReleaseAll の後に次の hook まで進む事を固定している） | +3 |
| `T/UpdateSystem/Core/UpdateCoordinatorTests.cs` | 2 件の置き換えと、class の説明の「例外伝播」の軸の書き直し | — | 1206 → 約 1230 |
| `T/UpdateSystem/Core/UpdateElementFailureTests.cs`（新規） | AC2〜AC6 | — | 約 260 |
| `T/Bootstrap/BeforeSceneLoadServiceStagingTests.cs` | AC7 | — | +45 |
| `ReferenceFlightDriver.cs`（SampleGame）、`VfxSystem.cs` | 「Update の実行は要素の例外を捕まえない」「他の要素の Tick を止めうる」というコメントを新しい挙動に合わせる | コメントだけ。code は変えない | ±0 |
| `README.md`、`docs/updater/UPDATER_CURRENT_SPEC.md` | 新しい挙動 | — | 小 |

- `UpdateCoordinator.cs` は 500 行を超えているが分割しない。足すのは記録先の所有と受け渡しだけで、記録の処理は新しい型に置く。
- 記録を backend でなく別の型に置く理由: backend は共有の singleton で状態を持てない。layer を知るのは Layer、logger を知るのは Coordinator である。
- asmdef の参照は足さない（Foundation は `Microsoft.Extensions.Logging` を既に参照している）。足りないと分かったら §4 で差し戻す。
- 編集する `.cs` の先頭に `#nullable enable` を置く。

## 4. 実装計画

- 順序: 記録の型 → batch・Layer・Coordinator の受け渡し → backend → Bootstrap → test → 文書 → `contract-audit` / `docs-audit` → T1。
- ログの文面（Unity 側）: 1 行目に `[UpdateSystem] Element の例外を捕まえました。type=<型の完全名> handle=<slot:generation> phase=<phase> layer=<id> frame=<n>`、2 行目以降に例外の全文。`ILogger` 側は同じ項目を構造化した property で渡し、例外は exception 引数で渡す。型名と handle は文字列にして渡す（`Type` のままだと JSON の変換が失敗し、行ごと捨てられうる）。
- 記録の型は、Unity 側と `ILogger` 側を別々に守る（片方が投げても、もう片方は出る）。例外の全文を作れない時は、識別の行と例外の型名だけを出す。
- 報告の入口（`ReportElementFailure`）は、handle・型名などの識別情報を集める所から保護する。handle を取れない時は `handle=unknown index=<i>` とし、元の例外は必ず残す。handle を取れる時は index を出さない。
- GC の計測は `InputManagerTests.Sample_DoesNotAllocate_OnTheStableOrNeutralPath` と同じ書き方にする。`GC.GetAllocatedBytesForCurrentThread` は Unity 同梱の Mono で確保を検出しないので使わない。
- 結線は `KeepServicesAttached` の後に置く。
- Phase A へ差し戻す条件: asmdef の参照の追加、`SetLogger` 以外の公開 API、`UpdaterDriver` の変更、既存の start・native・apply の test の変更のどれかが要ると分かった時。

## 5. テストとレビュー計画

- 起点 `-Filter`: `OneStarMaker\.Tests\.UpdateSystem\.|BeforeSceneLoadServiceStagingTests|SceneUpdateActivationGateTests|SceneEffectReentryTests|CameraSystemUpdateElementTests|ScriptUpdateElementTests|ScriptCommandRunnerTests|InputManagerTests|VfxRuntimeHostTests|AssetRetentionTests|ReferenceFlightWiringTests|HpGaugeScriptViewTests`（UpdateSystem の全 test と、Coordinator・host を通して Element を動かす test、Bootstrap の結線）
- 判定必須テスト: 上の filter の限定 run 1 本。§2 の表の test が XML に在って `Passed`。
- 誤った実装の patch:

| patch | 言明 | AC | 赤になるはずの test | filter |
|---|---|---|---|---|
| P1 | `SequentialUpdateExecutionBackend` の Update と LateUpdate の `try/catch` を外し、callback を直接呼ぶ | AC1、AC2 | AC1 の 2 件と AC2 の 1 件 | `UpdateCoordinatorTests|UpdateElementFailureTests` |
| P2 | 同じ loop で、Element ごとに managed の object を 1 つ確保する | AC5 | AC5 の 1 件（新規） | 同上 |

- 全回帰ゲート: 流さない。managed の伝播に頼る test は検索で 2 件に絞れた。
- 15 分以上の実行: なし（見込みは 1 本数分。固定 checkout の初回 import は別に掛かる）。
- offline .NET の証拠の出所: なし
- 操作・実行時・目視の条件: 対象なし。`UpdaterDriver` は変えず、起動の結線は AC7 の test が製品の起動経路で見る。
- 高コスト証拠 / 照合 script / 人間の判断が必要な条件: なし
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、CI
- A0/A1 主担当: Claude Opus 5.6
- 独立レビュー・証拠の監査: 実装と判定に関わらない新しい session（subagent）。同じモデル系列なので、共通の盲点がありうる。

### 5.1 A2 の独立レビューと A3 の採否

入力版: base `b3e06893`、HANDOFF copy の sha256 `ae8cbc7b…6267f7c`。目的レビューの原文の sha256 `bee1ab3f…9b6bc36`。担当は 3 件とも別の subagent、Claude Opus 5.6（同じ系列なので共通の盲点がありうる）。目的と利用者の欄は変えていない。

| 観点 | 指摘 | 採否 |
|---|---|---|
| 反例 | **凍結を止める:** 手本にした `GC.GetAllocatedBytesForCurrentThread` は Unity 同梱の Mono で確保を検出せず、AC5 が空振りする（同梱の実行 file で 4 MB の確保が差分 0） | 採用。`ProfilerRecorder` + 陽性対照に変え、P2 を足した |
| 反例・構造 | AC4 は、記録が消える実装を通す（例外の `ToString()` が投げる時） | 採用。AC4 に Unity ログ 1 件を足した |
| 反例 | `ILogger` に `Type` を渡すと JSON の行が捨てられ、偽の logger の test では気付けない | 採用。文字列で渡すと決め、AC4b を足した |
| 反例 | `ReferenceFlightDriver` のコメントが偽になる | 採用。`VfxSystem` の同種のコメントも足した |
| 反例 | P1 の filter の一部が 0 件に当たる | 採用。filter を class 名だけにした |
| 構造 | ログの種別が `Exception` から `Error` に変わる。破棄の後の logger。10.7 の例外の書き場所 | 採用。§2 の決定 3 と仕様書に書く |
| 目的 | 毎フレーム投げ続けても、他のログが埋もれない事 | 不採用。間引かない（§2 の決定 4） |
| 目的 | ほかの保証と「作らない物」 | 初稿と一致。変更なし。担当は、自分の文脈に依頼文と `AGENTS.md` が入っていたので完全な blind ではないと申告した |

外部計画レビュー（PR #396、head `37ee7ecf` を読んだ静的レビュー、2026-12-30）:

| 指摘 | 採否 |
|---|---|
| P2: 公開 ctor は handles と elements の件数を検査しないので、報告のための `Handles[index]` が範囲外例外になり、後続を止めうる | 採用。識別情報の取得まで保護に含め、AC4c を足した。件数の検査は足さない（公開 ctor の今の挙動を変えるため） |
| P3: AC2 は解除だけを見るので、保留中の apply command が失われても緑になる | 採用。AC2 に、同じフレームで 1 回だけ反映される事を足した |

外部の再レビュー（head `4d6d7458`、2026-12-30）: 2 件とも解消、追加の指摘なし。

A2 の再レビュー（A2・外部の両方の反映について）: 不要と判断した。直したのは test の測り方・記録の失敗時の出し方・コメントで、責務配置・公開面・目的は変えていない。

## 6. Phase B 実装結果

- 実装: §3 の責務マップの file を全部変えた。§4 の差し戻し条件（asmdef の参照、`SetLogger` 以外の公開 API、`UpdaterDriver`、既存の start・native・apply の test）には当たらなかった。
- HANDOFF との差: 挙動・公開面・責務配置の差は無い。
  - 行数が予想を超えた: `ManagedElementFailureLog.cs` は 107 行（予想 約 75）、`UpdateElementFailureTests.cs` は 437 行（予想 約 260）、`BeforeSceneLoadServiceStagingTests.cs` は +78 行（予想 +45）。前の 1 つは識別情報ごとの保護、後の 2 つは記録を集める偽の logger・provider と Element の分で、責務は増えていない。
  - 計画に名前の無い内部の実装: logger を持たない共有の記録先 `ManagedElementFailureLog.UnityOnly`（公開 ctor の batch と Layer が使う）。handle を取れない時、`ILogger` 側の `Handle` にも `unknown index=<i>` を 1 つの文字列で渡す。
- 機械検査: `contract-audit` は errors 0・warnings 0。`docs-audit` は errors 0・warnings 8（検査 3 の、作業台の文書の §7・§8 についての警告。この HANDOFF を含む）。
- T1: §5 の起点 filter で 1 本。total 201 / passed 201 / failed 0 / skipped 0 / inconclusive 0、step は `passed`・exit 0、compile error 0、自然終了。§2 の表の test は全部 XML に在って `Passed`。AC5 は陽性対照 1 件に対して 1000 フレームで 0 件。
  - 実装 commit の直前の作業ツリーで流した。その後に変えた file は無く、同じ内容を implementation head に commit した。
- 未実行: 誤った実装の patch の run（P1・P2）と判定必須の限定 run（判定 C）。全回帰は計画どおり流さない。
- implementation head commit: §0 の欄。
- Phase B 担当・モデル・ベンダー: Claude Opus 5.6（Anthropic）。Phase A の主担当と同じ系列。

### 差し戻し 1 巡目（外部実装レビューの P2・P3）

- 分類: どちらも B 適応。公開 API・asmdef・`UpdaterDriver`・logger の formatter・凍結した条件は変えていない。
- P2: `ManagedElementFailureLog` が、formatter の読む物（`InnerException` の連なりの `Message`・`StackTrace`、最後に `ToString()`）を渡す前に読んでみる。どれかが投げる時と、連なりが 32 段を超える時だけ、読める部分（型名・`Message`・`StackTrace`）を写した internal の代わりの例外を、Unity のログと `ILogger` の両方に使う。読める例外は元の object のまま渡す。
  - 根拠: ZLogger 2.5.10 の `SystemTextJsonZLoggerFormatter.WriteException`（package の DLL の IL）が読むのは `GetType().FullName`・`Message`・`StackTrace`・`InnerException`（再帰）だけ。`MessagePackZLoggerFormatter` は `ToString()` を読む。深さは `Utf8JsonWriter` の既定の上限 1000 段で失敗し、行が消える事を修正前の test で確かめた。
  - main thread では読めて worker では投げる例外を見分けられない事を限界として残したが、修正差分のレビューが AC4b の違反と判断し、2 巡目で直した。
- P3: `SequentialUpdateExecutionBackend` は `batch.Elements[i]` を `try` の外で取る。不正な phase の検査はその前のまま。
- 仕様書: 「例外の扱い」に代わりの例外を足し、DebugStudio に届かない見込みの項目を消した（代わりの例外の `ToString()` は写した文字列だけを読む。DebugStudio への stream は code の読みで、実測していない）。
- 行数: `ManagedElementFailureLog.cs` 107 → 171、`SequentialUpdateExecutionBackend.cs` 68 → 75、`UpdateElementFailureTests.cs` 437 → 586。
- 足した test（既存の test は変えていない）: `RunUpdate_読めない例外でも記録が実物のrollingJSONに残る`（5 case）、`ExecuteManaged_Elementの取得の例外は記録せずに伝播する`（2 case）。
- 修正前の code での run（filter `UpdateElementFailureTests`）: total 15 / passed 8 / failed 7。赤は足した 7 case だけ。
  - `Message`・`InnerException` の `Message`・`AggregateException` の 2 件目・深すぎる連なりの 4 case は、JSON の行が 1 件の期待に対して 0 件。
  - `ToString()` の case は、Unity のログに `Message` が残らない事で赤（JSON の行は修正前も残っていた）。
  - Element の取得の 2 case は、伝播する例外の期待に対して null。
- T1（§5 の起点 filter で 1 本）: total 208 / passed 208 / failed 0 / skipped 0 / inconclusive 0、step は `passed`・exit 0、compile error 0、自然終了、89 秒。AC5 は陽性対照 1 件に対して 0 件。流した作業ツリーと同じ内容を implementation head に commit した。
- 機械検査: `contract-audit` は errors 0・warnings 0。`docs-audit` は errors 0・warnings 8（前と同じ検査 3 の警告）。
- 担当・モデル: 新しい文脈の subagent、Claude Opus 5.6（前の実装と同じ系列）。

### 差し戻し 2 巡目（修正差分のレビューの阻害 1 件）

- 指摘: main thread では読めて logger の worker では投げる例外で、rolling JSON の行が消える（AC4b の違反）。分類は B 適応。製品の code は `ManagedElementFailureLog.cs` だけを変えた。
- 元の例外の object を `ILogger` へ渡すのは、`InnerException` の連なりのどれも `Message`・`StackTrace`・`ToString` を override しておらず、32 段以内の時だけ。他と、調べられない時は、Element を実行した thread で読んだ文字列だけを持つ代わりの例外を渡す。型の出所（BCL か）では分けない。
- Unity のログと代わりの例外の `ToString()` は、元の `ToString()` を読めればその全文にした（1 巡目で落ちた 33 段目以降と、`Message` だけが投げる例外の全文を戻した）。JSON の連なりを 32 段で切る時は、省いた印を `Message` に付ける。
- 結果として、`Message` を override する普通の例外（`ArgumentException` など）も、JSON の `Exception.Name` は代わりの例外の型になる。元の型名は `Exception.Message` の先頭に在る。
- `ToString()` が null を返す例外は、読めない時と同じ扱いになり、Unity のログに型名が出る。空の文字列を返す時の限界は残る（仕様書）。
- 行数: `ManagedElementFailureLog.cs` 171 → 193、`UpdateElementFailureTests.cs` 586 → 667（追加だけ）。
- 足した test: `RunUpdate_読めない例外でも記録が実物のrollingJSONに残る` に 3 case（`Message`、`InnerException` の `Message`、`ArgumentOutOfRangeException` の `ActualValue` が、別の thread で投げる）、`RunUpdate_代わりの例外を渡しても元の全文がUnityログとToStringに残る`（2 case。省いた印も見る）。override の無い例外が元の object のまま渡る事は、既存の AC3 の test が例外の型で見る。
- 修正前（`56d8ad6a` の製品 code）の run（filter `UpdateElementFailureTests`）: total 20 / passed 15 / failed 5。赤は足した 5 case だけ。別の thread の 3 case は JSON の行が 1 件の期待に対して 0 件、全文の 2 case は Unity のログに元の全文が無い。
- T1（§5 の起点 filter で 1 本）: total 213 / passed 213 / failed 0 / skipped 0 / inconclusive 0、step は `passed`・exit 0、compile error 0、自然終了、103 秒。AC5 は陽性対照 1 件に対して 0 件。流した作業ツリーと同じ内容を implementation head に commit した。
- 機械検査: `contract-audit` は errors 0・warnings 0。`docs-audit` は errors 0・warnings 8（前と同じ警告）。
- 担当・モデル: 1 巡目と同じ session、Claude Opus 5.6。

### 差し戻し 3 巡目（外部実装レビューの再レビューの 2 件と、P1 の run で落ちた test）

- 分類: どれも B 適応。公開 API・asmdef・凍結した条件は変えていない。
- 深い例外（I1・AC4）: 全文を読む前に、内側の例外を再帰なしで数える。256 件を超えたら、元の例外と内側の例外の `ToString()` を呼ばず、32 段で切った写しから Unity と `ILogger` の両方の記録を作る。
  - 256 の理由: 1,500 段で 0.1 秒を超えうるという実測に対して時間に余裕が在り、stack が溢れる 24,000 段の約 1/100 で、2 巡目の全文の test（41 段）より十分に大きい。
  - `AggregateException` の 2 件目以降も数える。全文と `Message` がそこも再帰で読むので、`InnerException` の連なりだけを数えると同じ形で溢れる。同じ理由で、256 件を超えた時は override された `Message`・`StackTrace` も読まず、省いた事を書く。
- null の要素（§2 の決定 1）: 要素の取得と null の検査を `try` の外の 1 つの method にまとめ、`NullReferenceException` を呼び出し元へ伝播させる。interface の参照の比較なので、破棄済みの Unity object が実装する Element は今までどおり呼ばれる（code の読み。test は無い）。
- P1 の run で Editor が落ちた件: 読むと投げる・溢れる例外を使う test は、`RunUpdate` から抜けた例外を test の中で捕まえ、型名だけで失敗させる helper を通す。計画の表の test では `RunUpdate_例外のToStringが投げても後続が走り識別行は残る` の呼び出し 1 行だけが変わり、検査は変えていない。
- 行数: `ManagedElementFailureLog.cs` 193 → 234、`SequentialUpdateExecutionBackend.cs` 75 → 84、`UpdateElementFailureTests.cs` 667 → 726。
- 足した test: `RunUpdate_読めない例外でも記録が実物のrollingJSONに残る` に 3 case（`InnerException` が 30,000 段、`AggregateException` が 30,000 段、`AggregateException` の 2 件目が 30,000 段）、`ExecuteManaged_nullの要素の例外は記録せずに伝播する`（2 case）。1,500 段の case は、省いた印も見る。
- 修正前（`ec5c9313` の製品 code に null の test だけを足した状態）の run（filter `UpdateElementFailureTests`）: total 22 / passed 20 / failed 2。赤は null の 2 case だけで、`NullReferenceException` の期待に対して null。30,000 段の case は、Editor ごと落ちるので修正前には流していない。
- P1 と同じ誤りを一時的に入れた run（filter `UpdateCoordinatorTests|UpdateElementFailureTests`。判定の証拠ではない）: `results.xml` が完成し、total 71 / passed 50 / failed 21。AC1 の 2 件と AC2 の 1 件は赤。読めない・深い例外の case も、型名だけの message で赤。誤りは戻し、file の hash の一致を確かめた。
- T1（§5 の起点 filter で 1 本）: total 218 / passed 218 / failed 0 / skipped 0 / inconclusive 0、step は `passed`・exit 0、compile error 0、自然終了、83 秒。30,000 段の 3 case は各 0.06 秒未満。AC5 は陽性対照 1 件に対して 0 件。流した作業ツリーと同じ内容を implementation head に commit した。
- 機械検査: `contract-audit` は errors 0・warnings 0。`docs-audit` は errors 0・warnings 8（前と同じ警告）。
- 担当・モデル: 1・2 巡目と同じ session、Claude Opus 5.6。

### 動作確認

- 対象なし（§5）

## 7. Phase C

### 発見 C

- 対象: base から implementation head までの完全 diff。担当は新しい文脈の subagent、Claude Opus 5.6（実装と同じ系列なので、共通の盲点がありうる）。
- 阻害の指摘: なし。責務マップ・公開面・差し戻し条件・失敗経路・test の観測の対象は、凍結した計画と一致する。
- P1・P2 の言明: 赤にならない理由は見つからなかった。P2 では、`Reset()` の後の 2 回目の計測でも確保を数える事を code からは確かめられないので、判定 C の P2 の run で見る。
- 機械検査: `contract-audit` は errors 0・warnings 0。`docs-audit` は errors 0・warnings 8（検査 3 の、作業台の文書についての警告）。

### 後続の入力（発見 C と独立レビューの突き合わせの後。どれも凍結条件・常時契約の違反ではない）

| 内容 | 出した担当 | 扱い |
|---|---|---|
| `VfxRuntimeHost.cs:232` のコメントの理由が古い（文は偽ではない） | 両方 | 直さない。AC9 が名指しする 2 か所の外 |
| `ToString()` が投げずに null か空を返す例外では、Unity ログに例外の型名が出ない | 両方 | 直さない。AC4 は投げた時だけを定める。識別の行は残る |
| `ToString()` が投げる例外は、`MessagePackZLoggerFormatter` の保護が無く DebugStudio に届かない見込み（code の読みだけ。未実測） | 独立レビュー | 直さない。formatter の既存の弱点で、Unity ログは残る |
| Unity 側の出力が投げた時に `ILogger` 側が残る事の test が無い。`UnityOnly` は共有の値だが `SetLogger` を持つ（呼ぶ code は無い） | 独立レビュー | 直さない |
| Architecture 10.7 から、`Debug.LogError` の例外へ辿る案内が無い | 発見 C | Phase D の公開文書の確認で見る |
| start の例外は今もそのフレームの `RunUpdate` を飛ばす | 発見 C | §1・§2 で対象外と凍結済み |

- `develop` は取り込まない。先行分は `tools/SourceAssets` の 4 file だけで、この変更の file にも Unity の入力にも重ならない。衝突が出たら決め直す。

### 判定 C

- 判定: **GO**。担当は実装にもレビューにも関わっていない subagent、Claude Opus 5.6（同じ系列なので、共通の盲点がありうる）。implementation head の clean な detached worktree で流した。T1 は証拠にしていない。

| run | total / passed / failed / skipped / inconclusive | step | 所要 |
|---|---|---|---|
| 限定 run（§5 の起点 filter、patch なし） | 201 / 201 / 0 / 0 / 0 | passed・exit 0 | 341 秒（初回 import を含む） |
| P1 | 54 / 46 / 8 / 0 / 0 | failed（test の失敗） | 47 秒 |
| P2 | 54 / 53 / 1 / 0 / 0 | failed（test の失敗） | 45 秒 |

- 3 本とも自然終了、compile error 0。filter に並ぶ名前で 0 件の物は無い。§2 の表の test は「既存」を含めて全部、限定 run の XML に在って `Passed`。
- P1: 名指しの 3 件が全部赤。test の例外が backend を抜けた事が理由。名指し以外の 5 件（AC3、AC4 の 2 件、AC4b、AC4c）も同じ伝播で赤。
- P2: 名指しの 1 件だけが赤。期待 0 件に対して 6000 件（3 Element × 2 phase × 1000 フレーム）。発見 C が残した「2 回目の計測でも数えるか」は、数えると確かめた。
- AC8・AC9 は差分で確かめた。`contract-audit` は errors 0・warnings 0、`docs-audit` は errors 0・warnings 8。
- 未確認: Player の実機と全回帰（計画の対象外）。

### 外部実装レビュー（2026-12-30 22:02 JST、読んだ head は `f517702d067a9eb07400d77467907da34a31b660`）

判定 C と証拠の監査の後、マージの前に届いた。上の判定 C の GO と §8 の監査の PASS は `f517702d` に対する物で、修正後の head では取り直す。

| 指摘 | 扱い |
|---|---|
| P2: 例外の `Message` の getter が投げると、ZLogger の worker 側の変換が失敗し、rolling JSON の行が丸ごと消える。`ManagedElementFailureLog` の `try/catch` には届かない | 採用（阻害）。AC4b の「変換に失敗して行ごと捨てられない」に反する。B 適応: 内部の記録の型だけで直る |
| P3: `batch.Elements[i]` の取得が `try` の中に在り、リストの indexer の例外を Element の失敗として記録して次へ進む | 採用。§2 の決定 1「callback だけを `try` で囲む」と違う。B 適応 |

### 修正差分のレビュー

- 1 巡目の修正（`56d8ad6a0fe700834b1ab7bbdb49753957a3b1be`）: 発見 C は阻害 1 件、独立レビューは阻害なし。判断が割れたので、凍結した文言に従って発見 C を採った。

| 指摘 | 出した担当 | 扱い |
|---|---|---|
| main thread では読めて logger の worker では投げる例外で、rolling JSON の行が消える（AC4b） | 発見 C（ZLogger 2.5.10 の DLL を使う小さな program で、行が 0 件になる事を確かめた） | 採用（阻害）。2 巡目で修正。AC4b の文言に例外の種類の限定は無い |
| 1 巡目の修正で、Unity のログから全文が落ちる例外が出た（33 段以上の連なり、`Message` だけが投げる例外） | 独立レビュー、発見 C | 採用。同じ所なので 2 巡目で修正 |

- 2 巡目の修正（`ec5c9313a49fc06a95b5fd9978c7d9820775ea0f`）: 発見 C・独立レビューとも阻害なし。外部実装レビュー（2026-12-30 22:24 JST、同じ head を読んだ）は、前回の P2・P3 の解消を確認し、新しく 2 件を挙げた。

| 指摘 | 出した担当 | 扱い |
|---|---|---|
| P2: 元の `ToString()` を深さの確認より先に呼ぶので、極端に深い例外で stack overflow になり、後続の Element が走らない（I1、AC4） | 外部、独立レビュー、発見 C（後の 2 者は阻害としなかった） | 採用（阻害）。3 巡目で修正。進行役は初め限界として残すと決めたが、1 MiB の stack で後続が走らない具体的な順序が示されたので取り消した |
| P3: null の要素で、callback の前の `NullReferenceException` を Element の失敗として記録する（§2 の決定 1） | 外部 | 採用。3 巡目で修正 |
| P1 の patch の run で、足した test の読めない例外が NUnit へ抜けて Unity が終了コード 3 で落ち、XML が残らない | 判定 C の担当（`ec5c9313` で始めて、head が変わるので確定せずに切り上げた run） | 採用。3 巡目で test だけを修正 |

- 3 巡目の修正（`84556d8d7d8f0686563358b5ccb799cfe1cdabee`）: 発見 C・独立レビューとも阻害なし。外部実装レビュー（2026-12-30 22:42 JST、同じ head を読んだ）は 2 件の解消を確認した。追加で挙げた `ArgumentOutOfRangeException.ActualValue` 経由の stack overflow は、レビューが自分で取り下げ、この PR での修正は求めないとした。

| 後続の入力（凍結条件の違反ではない） | 出した担当 | 扱い |
|---|---|---|
| 入れ子の `AggregateException` は、256 件の内側でも全文を作るのに長く掛かる（Unity 同梱の Mono 単体で 128 段が約 1 秒、200 段が 5 秒以上） | 発見 C | 直さない。有限で終わり、後続の Element は同じフレームで走る。仕様書の既知の限界に書いた |
| `ActualValue` や、自分で深く再帰する override は数えられない | 発見 C、独立レビュー、外部（取り下げ） | 直さない。仕様書の既知の限界に書いた |
| 件数の境目の書き方が、仕様書と code で 1 件ずれる | 発見 C、独立レビュー | 仕様書を直した |

### 判定 C の取り直し（`84556d8d7d8f0686563358b5ccb799cfe1cdabee`）

- 判定: **GO**。担当は前と同じ（実装にもレビューにも関わっていない subagent、Claude Opus 5.6）。前の head の run は証拠にしていない。

| run | total / passed / failed / skipped / inconclusive | step | 所要 |
|---|---|---|---|
| 限定 run（§5 の起点 filter、patch なし） | 218 / 218 / 0 / 0 / 0 | passed・exit 0 | 90 秒 |
| P1 | 71 / 50 / 21 / 0 / 0 | failed（test の失敗） | 45 秒 |
| P2 | 71 / 70 / 1 / 0 / 0 | failed（test の失敗） | 45 秒 |

- 3 本とも自然終了、compile error 0。§2 の表の test と、修正で足した 17 case は全部 `Passed`。
- 再利用の点検: P1・P2 が触る `SequentialUpdateExecutionBackend.cs` が変わったので、両方とも取り直し。P1 は同じ bytes が当たらず、言明を変えずに当て直した（Update / LateUpdate の `try/catch` を外して callback を直接呼ぶ。Element の取得の位置は変えない）。P2 は元の bytes のまま。
- P1: 名指しの 3 件が全部赤。名指し以外の 18 件も、Element の例外が backend を抜けた事が理由。P2: 名指しの 1 件だけが赤（期待 0 件に対して 6000 件）。
- `contract-audit` は errors 0・warnings 0、`docs-audit` は errors 0・warnings 8。
- 未確認: Player の実機と全回帰（計画の対象外）。破棄済みの Unity object が実装する Element が呼ばれる事は code の読みだけ。

### 全回帰ゲート

- 状態: 流さない

## 8. Phase C'

- 状態: 独立レビュー 完了、証拠の監査 完了（PASS）

### 独立レビュー

- 入力: 凍結した計画、完全 diff（計画の file を除く）、T0・T1 の生の結果。PR、§6、発見 C の所見は渡していない。取得案内は進行役が持つ（ローカル固定済み、未昇格）。
- 担当: 新しい文脈の subagent、Claude Opus 5.6（同じ系列なので、共通の盲点がありうる）。起動時の文脈に、進行役への依頼文と memory の索引が自動で入っていたと申告した（実装への所見は含まれない）。
- 阻害の指摘: なし。後続の入力は §7 の表。
- 見られなかった範囲: Unity の実行、Player の実機、ZLogger 本体。

### 証拠の監査

- 判定: **PASS**。阻害の指摘なし。担当は計画・実装・レビュー・判定のどれにも関わっていない subagent、Claude Opus 5.6（同じ系列）。固定した bundle を自分で取得し、hash と完全 diff の一致、run の素性、AC ごとの成立、patch の run を原本から計算し直した。
- 後続の入力: 記録だけを壊す patch と、AC6・AC7 を赤にする patch は計画に無い（AC3・AC4 群は P1 の巻き添えで赤になる）。
- 見られなかった範囲: Player の実機。限定 run の `unity.log` は起動・compile・終了の行だけを見た。

### 修正後の head の取り直し（`84556d8d7d8f0686563358b5ccb799cfe1cdabee`）

- 独立レビュー: 修正差分を巡ごとに同じ担当が盲検で読み、4 巡目まで阻害の指摘なし。
- 証拠の監査: **PASS**。阻害の指摘なし。担当は前と同じ。固定した bundle を自分で取得し、run の素性、AC ごとの成立、P1・P2 の赤の理由、再利用の表、P1 の当て直し、修正差分を原本から見直した。
- 後続の入力: 上限の境目（32/33 段、256/257 件）ちょうどの test は無い。記録だけを壊す patch と、AC6・AC7 を赤にする patch は計画に無い。
- 見られなかった範囲: Player（IL2CPP）での override の判定と AC5。判定に失敗すると、文字列の写しを渡す側に倒れる。

## 9. Phase D

- 突き合わせ: 発見 C・独立レビュー・外部実装レビュー・判定 C・証拠の監査の間に、未解決の指摘と矛盾は無い。
- Evidence: 独立レビューの入力、判定と監査の入力、最終の記録をローカル固定（未昇格）。監査の担当が別の文脈で取得と閲覧を確かめた。
- 恒久の知見は `UPDATER_CURRENT_SPEC.md` へ移した。
