# K2 配信・cache の HTTP テスト時間（A1 初稿）

## 0. メタデータ

- type: `slice`
- status: `A`（入口の測定前の A1 初稿、未凍結）
- branch: 未割り当て
- implementation base / head: 未固定
- A2: 未実施。A3: 未凍結
- owner: root
- expires: 2027-02-28、または K2 の改稿で置き換えた時点
- harvest to: [検証の層 program §8](VERIFICATION_LAYERS_PROGRAM.md#8-成立の判断)。原因が製品の HTTP 経路なら配信・cache の所有 program にも渡す。
- 引継ぎ票: K2 の次の担当は、別途着手指示を受けたら §4 の入口の測定から始める。K5 の Phase D は §2〜§5 の A1 初稿を移管した。入口の測定、実装、A2、凍結は未実施。
- 出典: [K5 の削除前 HANDOFF](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/4d65c9d1c2ed9f53c873c714a81c57073fb81e06/docs/handoff/UNITY_TEST_TIME_REDUCTION.md) §2.2・§2.6・§3〜§5。外部計画レビュー 2 巡の修正を反映済み。

## 1. 目的と利用者

配信・cache の HTTP テストが全回帰に占める時間を、テスト集合と検出力を保って短縮できるか調べる。利用者は OSM の検証を行う担当と、凍結・マージを判断する owner。合否の正本を .NET へ移す判断は検証の層 program V1〜V4 が扱う。

## 2. 全回帰の基準（2026-12-22、描画あり、5,823 件、3,045 秒、Passed）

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

## 3. 受け入れ境界（初稿）

- **このスライスが答える問い:** 配信・cache の HTTP 系 67 件の時間（797 秒）は、leaf・assert・製品 code を変えずに減らせるか。減らせない分は、Unity（Mono）の上でだけ掛かる時間か。
- **K5 の次に置く理由:** 測れた中で、1 か所に固まった最大の塊である（全回帰の test 時間の 26%。K3 と K5 は全体の 4% 以下で、K4 は原因が未確認、K6 は hang する patch を持つスライスに限る）。全スライスの全回帰に効く。入口の測定（.NET で同じ test を流す）が、根（K1）の回収の見立て（program §8 が V1 の前に求めている比較）の実測にもなる。どちらの答えでも無駄にならない。
- **実際に減る物:** 全回帰 1 回あたり最大 797 秒（約 13 分。約 53 分のうち）と、配信・cache の限定 run の同じ test の分。減る幅は入口の測定で決まる（下）。
- **見送る結果:** (1) 入口の測定で、原因が test の support でも test の構成でもない（製品の HTTP の経路、OS、不明）。(2) 直すのに、対象の test の method の本体・期待値・timeout の値か、製品 code を変える必要が在る。(3) C1 が成り立たない（固定した 67 件の合計の短縮が 300 秒に届かない。300 秒は全回帰の test 時間の約 10%）。見送る時は変更を入れず、測った値を program §8 へ移す。
- **進める最低条件（入口の測定の結果で確定する。下は初稿）:**
  - 不変条件
    - **I1 test を減らさない。** 基準の XML（§2 の 2026-12-22 の全回帰）から抜いた対象の class の全 leaf の完全名の集合と、判定 C の限定 run の XML の同じ class の全 leaf の完全名の集合が一致する。変更前の限定 run は足さない（追加・削除・改名 0。`Ignore`・`Explicit` にした物 0）。主張を崩しうる経路: `[TestCase]` の行の統合、遅い行の削除、条件付きの skip。
    - **I2 test の言明を弱めない。** 差分は test の support の file に限り、対象の test の method の本体（assert、期待値、timeout と待ちの値）の差分が 0、`unity/Assets/OneStarMaker/Scripts/` の差分が 0。主張を崩しうる経路: support の側で fault の注入を軽くして失敗の経路を通らなくする、接続の閉じ方の記録（`ClientClosed`）を取らなくする、server を共有して test の間の独立を失う。探索した境界は `ContentOriginTestSupport.cs` の `LoopbackHttpServer` までで、`HttpFault` の使われ方と製品の HTTP の経路は未確認。support の変更が通る障害の経路ごとに、「注入が起きなかった時に赤になる既存の assert（test の完全名と行）か、I3 の patch」を表で対応付ける（入口の測定の後、A3 の前）。例: `HttpContentOriginTests` の `NetworkFailure_…` は、`withSecondOrigin=true` の行では最初の取得元の失敗の理由を assert しないので、その行だけでは注入の漏れを拾えない（`false` の行が拾う）。対応付けられない経路は変更の対象から外し、外すと 300 秒に届かないなら見送る。
    - **I3 検出力を保つ。** 対象の class に名指しの test を持つ既存の誤実装の patch（S4-3c-2〜5 の表から、support の変更が通る経路の物を最大 3 本。A1 の残りで選び A3 で凍結）が、変更後の head でも名指しの test を赤にする。
  - 成立条件
    - **C1** 比べる leaf を、基準の XML（§2 の 2026-12-22 の全回帰）で名前に `Http` を含む 67 件の完全名に固定する（A3 で一覧を凍結）。変更後の限定 run の XML から同じ 67 件だけを集計し、その duration の合計が基準の合計（797 秒）より 300 秒以上短い。同じ class の他の leaf は C1 に入れない（I1 と C2 は class の全件で見る）。変更前の run は足さない。
    - **C2** 対象の class の全 leaf が `Passed`。
- **受け入れ条件:** I1〜I3 と C1・C2 の観測を、§5 の限定 run と patch の run の XML で読む。条件の表（leaf の集合の照合、差分の file の一覧、patch と名指しの test）は入口の測定の後に書く。
- **ここでは答えない問い:** 配信・cache を Unity の外で判定する事（program の V1〜V4）。製品の HTTP の経路が Mono の上で遅い場合の製品の直し（見つかったら、配信・cache の所有 program の入力にする）。K4・K3・K6（[検証の層 program §6.3](VERIFICATION_LAYERS_PROGRAM.md)）。
- **スライス分割の判断:** 分ける。K2 の実装と、根（K1）の着手の判断は別の問いである。K3・K4・K6 は変更理由が独立なので、それぞれ別のスライスにする。入口の測定は K2 の A1 の一部として行い、別のスライスにしない（Unity を起動せず、結果で K2 の設計が決まるため）。
- **判定定義:** 判定 C の GO は I1〜I3 と C1・C2 が全部成り立った時。NO-GO はそれ以外で、変更を入れない。全回帰ゲートの通過は判定 C の条件ではなく、GO の後のマージの条件である（[flow.md](../../.agents/skills/osm-workflow/references/flow.md#全回帰ゲート)）。
- **停止規則:** 入口の測定で「見送る結果」の (1) か (2) に当たれば、A3 へ進まず閉じる。Unity の起動は §5 の上限まで。
- **A3 後の例外承認・決定記録:** なし（未凍結）
- **本文へ転記した実装制約:** 新規または編集する Unity 側の `.cs` は先頭に `#nullable enable`。test で `Task.Delay` / `Thread.Sleep` を使わない。asmdef の参照を足さない。`record` を使わない。
- **未決事項:** 根（K1。program の V0〜V4）にいつ着手するか。program の既定（D-2・D-3）は「R1 を先に、V1 は owner が別に指示するまで始めない」である。担当の推奨は、既定を変えず、K2 の入口の測定の値（配信・cache の 886 件が .NET で何秒か）を見てから owner が決める事である。この判断は K2 の作業を止めない。

## 4. 入口の測定と実装案

変更候補は `unity/Assets/OneStarMaker/Tests/BuildContent/Distribution/ContentOriginTestSupport.cs`。test assembly 内で `LoopbackHttpServer` と `HttpFault` を共有する。入口の測定で原因が test support または構成にある場合に、変更範囲を確定する。HTTP 系 test の本体と製品コードは差分の対象外（I2）。

### 入口の測定（A1 の残り、Unity 起動 0 回）

1. **.NET での時間。** `claude/unity-tests-outside-unity`（`953e6dfe`）の道具で配信・cache の test を .NET で流し、leaf ごとの時間を §2 の Unity の XML と完全名で突き合わせる。道具が今の source で build できなければ、その branch の head の source のまま流す（時間の桁を見るのが目的で、合否の証拠にしない）。記録: 突き合わせた leaf の数、Unity と .NET の合計と上位 20 件、片方にしか無い leaf。
2. **実時間の出どころ。** 遅い 3 件（`NetworkFailure_IsAnOriginSideFailure…` の 1 行、`EachQuery_ClosesItsConnectionFromTheClientSide`、`Progress_CountsDeliveredContentBytesPerOrigin_FromZero(Http)`）について、1 件が行う接続と request の数、実時間で待つ所（接続の確立と切断、timeout、再試行）を code で数える。
3. **原因の分類と答え。**

| 測定の結果 | 分類 | 次 |
|---|---|---|
| .NET でも同じ桁で遅く、待ちが support か test の構成に在る | (a) test の側 | K2 を確定して A2 へ |
| .NET では速く、Unity でだけ遅い。support の設定（接続の使い方など）で Unity でも速くできる | (a) test の側 | 同上 |
| .NET では速く、Unity でだけ遅い。原因が製品の HTTP の経路に在る | (b) 製品 | K2 は見送り。値を program §8 と配信・cache の所有 program へ渡す |
| どちらでも遅く、原因が OS の TCP の振る舞いか、特定できない | (c)(d) | K2 は見送り。次は [検証の層 program の K4](VERIFICATION_LAYERS_PROGRAM.md) |

どの行でも、「配信・cache の 886 件が .NET で合計何秒か」を program §8 の比較の材料として記録する。

### 実装（入口の測定と A3 の後）

- 変更対象は `ContentOriginTestSupport.cs` だけ（上記の責務）。順序: support の直し → 対象の class の限定 run（B の T1）→ push。
- Phase B から Phase A へ差し戻す条件: 対象の test の method の本体か製品 code を変えないと I1〜I3 を保てない。短縮が 300 秒に届かない。
- 対象外を維持する方法: 差分の file の一覧を I2 の照合に使う（`git diff --name-only <base> <head> -- unity/ tools/`）。

## 5. テストとレビュー計画（初稿）

- **限定 run（A3 の後。1 本）。** 変更後（GO 候補の head）を、`-WithGraphics`、見張り経由で、対象の class だけの filter で流す。他の Unity が動いていない時に流す（`watch-summary.json` の `unityAtStart` が空）。判定 C の実行担当が流す。B が push の前に流す T1 は同じ filter の別の run で、判定の入力にしない。変更前の値は §2 の全回帰の XML（2026-12-22）の同じ leaf を使い、変更前の run は足さない。
  - 計時する物: `step.durationMs`、`run-slot.json` の `waitedSeconds`（別欄。引かない）、読込（`ProjectInfo` の時刻）、開始待ち、XML の root の duration、対象の class の leaf の duration の合計と leaf ごとの値、終了（`process.endedAt` − `xmlEndedAt`）、見張りの集計までの差。
  - 採用: C1（固定した 67 件の合計の短縮が 300 秒以上）と、class の全件で見る I1・C2。leaf の duration は XML の値をそのまま使い、順番待ち・読込・終了は判定に入れない（support の変更が届かない区間のため）。
  - 不成立の読み: run が自然終了でない、step が無い、`unityAtStart` に他の Unity が在る時は、その run を比較に使わず 1 回だけ流し直す。2 回目も成り立たなければ、判定は未了として owner に返す。
- **差し戻し中の起点 `-Filter`:** 対象の class の完全名（`OneStarMaker.Tests.BuildContent.Distribution.` の HTTP 系。A1 の残りで列挙）。
- **判定必須テスト:** 上の変更後の限定 run。全 EditMode 回帰は含めない。
- **誤った実装の patch:** I3 の最大 3 本。patch ごとの言明・名指しの test は既存の表（S4-3c-2〜5 の HANDOFF と evidence）から引き、A3 で凍結する。当たらない patch は言明を変えずに当て直す。
- **全回帰ゲート:** 適用する（共有の support を変えるため）。最終の head で `pwsh tools/run-tests.ps1 -WithGraphics` を 1 回。この run の XML で、対象の class の合計を §2 と並べて記録する（判定には使わない）。
- **Unity の起動の上限:** 最大 11 回。内訳は、B の T1 が初回 1 と差し戻し 4 巡まで、判定 C の限定 run 1 とその流し直し 1（上の不成立の読みに当たった時だけ）、patch 3、全回帰 1。差し戻しが無く流し直しも無ければ 6 回。
- **単体テスト・統合テスト:** 新しい test は足さない（既存の leaf が対象）。
- **操作・実行時・目視条件の検証経路:** 対象なし（全部が EditMode の test と XML で閉じる）。
- **高コスト証拠・判定 C の照合 script:** なし。leaf の集合と duration の照合は判定 C の担当が XML から行う。
- **機械検査:** `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`。
- A0/A1 主担当: Claude（Anthropic）。K2 は A2・A3 とも未実施。
