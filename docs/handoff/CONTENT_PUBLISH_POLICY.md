# Content を公開できる条件を 1 か所にまとめる（R1）

Content の build を公開してよいかの条件は、いま 3 つの file に同じ内容で書かれている。これを 1 か所にまとめる。公開の結果、拒否の順序、例外の型、診断文は変えない。

## 0. メタデータ

- type: `slice`
- status: `C`（判定 C 完了、GO。次は Phase D）
- branch: `claude/osm-refactor-r1-plan`
- 上位計画: [OSM のリファクタ計画](OSM_REFACTOR_PROGRAM.md) の §2（R1）と §6
- implementation base commit: `0f754968f927cfcc495e018b7204e6ab45b34bf3`
- implementation head commit: `64ed9673d4805ca22028828eaa830e6dc413289b`
- A3 凍結記録: 承認者 owner（root）、2027-01-01、対象 revision 2（レビュー対象 `ff17e562e3be023279d00f97fdbb903a28cc316d`）。根拠: PR #421 の再レビューが「凍結を止める新たな指摘はありません」とした後、owner が主担当の会話で「外部レビューきて指摘無し」「Develop更新されたから取り込んで そのあと凍結しよ」と指示した。§4 の、B で filter を T と H に 1 回ずつ流す事（経路と対象の集合）も含む
- risk: `normal`。公開 API、asmdef、所有者・寿命、並行処理、保存形式を変えない。同じ assembly の中で判定の置き場所を移すだけである。
- owner: root
- created: 2027-01-01
- expires: 2027-02-28 または置換 revision
- harvest to: Architecture [18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「配信用 transport の公開境界」。本文の修正は Phase B で同時に行う（§3）。
- Phase A snapshot の取得案内・状態: 未生成（Git 外の入力は無い）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 判定 C の生の証拠は生成済み。保存と取得案内は Phase D が行う
- C' blind bundle の取得案内・状態: 対象なし（独立レビューと証拠の監査を省く。§5）
- 引継ぎ票: 次は Phase D。次の作業は、Evidence の保存と引渡し、日次清掃 job の状態を確かめ、恒久の知見と参照を移してこの HANDOFF を削除し、最終 head の CI の緑を確かめてマージすること。判定の証拠を取った commit は §6 の T と H（H はローカルの tag `evidence/osm-refactor-r1/1`）。停止規則は §2。引き渡さないものは無い。

## 1. 目的と対象外

- 目的: Content の build を公開してよいかの条件を 1 か所で直せるようにし、単一ディレクトリの公開と単位別の公開で判定が食い違わないようにする。公開できる物と、拒まれた時に見える結果は今と変えない。
- 利用者: OSM で Content を公開する人と、公開の条件を変える Framework の保守者。
- 対象外: 公開の条件そのものの変更。索引（`indexRecord`）の扱いの統一。staging・manifest・索引・head の書き込み。Play 側の利用条件。`Publishing/` への file の移動（[フォルダ整理](OSM_FOLDER_LAYOUT_PROGRAM.md) の F7。BuildSystem の B と E の後に行う）。
- UC ごとの利用者の入力: `なし`。操作も設定も増えない。

### 現況（base の code で確かめた事実）

[上位計画 §2](OSM_REFACTOR_PROGRAM.md#2-r1content-の公開条件を揃える) の対照表は base の code と一致した。対象の 3 file は、上位計画の base から変わっていない。

- [ContentTransportPublisher.Publish](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/ContentTransportPublisher.cs)（31〜54 行）と [ContentUnitPublisher.Publish](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/ContentUnitPublisher.cs)（56〜73 行）は、2 本の報告の読み取りと 8 つの拒否を、同じ順・同じ文で持つ。
- [ContentUnitRelease.Reject](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/ContentUnitRelease.cs)（123〜139 行）は、Full と部分選択の 2 条件を request から判定する。
- 3 か所のコメントは「変える時は 3 か所を揃える」と書き、18 章も「3 か所に写り、互いを指す comment がある」と書く。
- 既存のテストは例外の型だけを見て、診断文と順序を見ない。単位別の上書きの例は `Units` が無いので入口で止まり、報告の再検査に届いていない。
- 診断文を読む code・tool も、公開の条件の写しも、上の 3 file の外には無い（`unity/Assets`、`tools`、`docs` の tracked file を検索した）。[ContentOverlayReuse](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/ContentOverlayReuse.cs) の似た検査は、上書きの build を再利用してよいかの判定で、`overlay` が true であることを求める。公開の条件ではないので触らない。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 公開の条件を 1 か所にまとめても、2 つの公開と build 前の受け付けは、今と同じ物を許し、同じ物を同じ順・同じ文で拒むか。

### 進める最低条件

**不変条件（起きてはいけないこと）**

- **N1 配ってはいけない build を公開しない。** 報告が別の build の物、target が違う、Full でない、上書き、部分選択のどれかなら、公開先にも staging にも何も作らない。build 前の受け付けを通った後に報告が不正になった場合も含む。
  - 崩しうる経路: `Publish` と `PublishUnits` はどちらも公開 API で、`ContentUnitRelease` を通らずに呼ばれる（SampleGame の batch・Player build、検証 Play）。build 前の受け付けだけに寄せると、この経路が素通りになる。`buildMode` を enum へ解釈して比べると、今は拒む `full` や `1` を許す。`excluded` の行は key に `|` が入りうるので、区切りの位置で理由を読むと見落とす。
- **N2 拒否や途中の失敗で、すでに公開した物を壊さない。** 前の head、前の公開物、既存の公開先をそのまま残す。
  - 崩しうる経路: 単位別は、共通の判定と `units.json` の検査の後に公開先の root を作る。どちらかより先に作ると、拒否でも directory が残る。共通化で `units.json` の検査を一緒に消すと、別の build の単位を公開しうる。
- 探索した境界: `Scripts/Editor/Build/Content/` の上記 3 file と報告の書き手（`BuildContentReport`）、`unity/Assets` の中の 2 つの公開と release の全呼び手。未確認: 報告 file を公開の途中で他の process が書き換える場合（今も保証していない）。

**成立条件（起きなければならないこと）**

- **S1** 今公開できる build は、同じ内容で公開できる。索引の記録が無い旧い報告も含み、`indexRecord` の扱いの差は残る。
- **S2** 拒否の理由が重なった時も、利用者が見る例外の型と文は今と同じである。
- **S3** 共通の条件は 1 か所にだけあり、保守者が条件を変える時に直す判定は 1 つで済む。

### 受け入れ条件

「両入口」は `ContentTransportPublisher.Publish` と `ContentTransportPublisher.PublishUnits` を指す。特に書かない限り、例外は `InvalidOperationException` で、文は完全一致で照合する。

**AC1（N1・S2）共通の条件は、両入口で同じ文で拒み、何も作らない。** 各入口の成功する結果から、次の 1 つだけを変える。拒否の後に、公開先の親の directory が無いことを見る。

| 変える物 | 例外と文 |
|---|---|
| preflight の file が無い | `FileNotFoundException`（文は見ない） |
| preflight が空の file | `Preflight report is invalid.` |
| preflight / outcome が構文の壊れた JSON | `JsonUtility.FromJson` が同じ文字列に対して投げる例外と、同じ型・同じ文。別の例外に包まない |
| preflight の identity が違う / target が違う | `Build result and preflight identity do not match.` |
| outcome の file が無い | `Outcome report is missing; only a Full build can be published.` |
| outcome が空の file | `Outcome report is invalid.` |
| outcome の identity が違う | `Build result and outcome identity do not match.` |
| `buildMode` の欄が無い / `Incremental` / `full` / `1` | `Only a Full build can be published (buildMode='<値>').`（欄が無ければ空） |
| outcome の `overlay` だけが true | `An overlay build cannot be published.` |
| `excluded` に理由 `NotInSubset` の行がある（key が `a` / `a\|b`） | `A build of a selected subset cannot be published.` |

構文の壊れた JSON の期待は、テストの中で同じ文字列を `JsonUtility.FromJson` に直接渡して得る。T で観測した型と文を §6 に記録する。

**AC2（S2）理由が重なった時は、先の条件の文が出る。** 両入口で、隣り合う条件の組を見る。

| 重ねる 2 つ | 出る文 |
|---|---|
| preflight の identity 違い + outcome の file なし | preflight の不一致 |
| preflight の identity 違い + outcome が空 | preflight の不一致 |
| outcome の identity 違い + `Incremental` | outcome の identity の不一致 |
| `Incremental` + 上書き | Full でない |
| 上書き + 部分選択 | 上書き |
| 部分選択 + 入口に固有の失敗（単一は公開先が既にある、単位別は `units.json` の state が `Failed`） | 部分選択 |
| 入口に合わない結果（単一に単位別の結果、単位別に単一の結果）+ preflight の file なし | 入口の文。単一は `A build divided into units is published with PublishUnits.`、単位別は `Only a successful build divided into units can be published with PublishUnits.` |

**AC3（S1）許す物と、入口ごとの差は変わらない。**

- `excluded` の行の、`|` で分けたどの要素も `NotInSubset` と等しくなければ許す。例: `NotInSubsetX|Unreachable|LogicalKey|NotInSubsetX`（部分一致では拒まない）。
- Full の outcome の `indexRecord` は次のとおり。

| `indexRecord` | 単一 | 単位別 |
|---|---|---|
| 欄なし / 0 | 公開する。manifest の索引は版 0 | 公開する。各単位の索引は版 1 |
| 1 | 公開する。索引は版 1 | 同上 |
| 2 | `Outcome index record is unknown: 2` で拒み、何も作らない | 同上 |

- 単位別に固有の検査が残る。共通の条件は全部正しいまま `units.json` だけを変えると、次の文で拒み、公開先の root を作らない。

| `units.json` で変える物 | 文 |
|---|---|
| `state` が `Failed` / `revision` が違う | `The unit report does not record a successful build of this revision.` |
| 単位の名前が違う | `The unit report and the build result name different units.` |

- 単一で、公開先が既にあり、`indexRecord` が 2 なら、`IOException`（`Publish destination already exists.`）が先に出て、既存の公開先の中身は変わらない。

**AC4（N1・N2・S2）release の受け付けと、build 後の再検査が両方残る。**

- Units なし・`Incremental`・部分選択・取得元が作業領域の中、の 4 つを同時に満たす request は、今と同じ 4 つの文を Units → Mode → Subset → OriginRoot の順に返す。build は 0 回で、取得元の root を作らない。
- 部分選択に見えるだけの key は、build の前には拒まない。除外された候補の stable key が `extra|NotInSubset` で、理由が `Unreachable` の request は、build を 1 回呼び、公開の段で `PublishFailed` になる。`Failure` の文は `A build of a selected subset cannot be published.` で、head は書かない。
- 受け付けを通る request で build した後、報告だけを `Incremental` / 上書き / 部分選択に変えると、`PublishFailed` になり、`Failure` は AC1 の文を持つ。前の head の bytes と更新時刻、取得元の root の全 file は変わらない。
- 途中の失敗で新しい索引を出さない、同じ単位を再利用する、head を残す、の 3 つは、既存の `PublishUnits_DifferentUnitAlreadyPublished_FailsWithoutTheIndex`、`PublishUnits_RetryIntoTheSameRoot_ReusesTheUnitsAndPublishesTheIndex`、`Run_PublishFailure_LeavesTheHead` が引き続き通ることで示す。R1 はこの経路の code を変えない。

**AC5（S3）条件の重複が残らない。** 差分を読んで次を確かめる。

- Full・上書き・部分選択・identity・target の共通の判定と、その文は `ContentPublishPolicy` にだけある。2 本の報告を読む順序と、報告が無い・空の時の文は `ContentPublishReports` にだけある。両入口と `Reject` はそれを呼ぶ。`Reject` の文と、理由をまとめて返す形は `Reject` に残る。
- 「3 か所を揃える」という趣旨のコメントと、18 章の「3 か所に写り」の文が無くなり、今の置き場所を指す文になっている。
- 入口に固有の検査（結果の種類、`units.json`、公開先と build の出力の重なり、公開先の有無、`indexRecord`）は、順序も内容も変わらない。
- 公開 API、asmdef、報告と manifest の形に差分が無い。

**AC6（S1・S2）同じテストが、変更の前と後の両方で通る。** テストだけを足した commit（以下 T）と、実装の head（以下 H）で、§5 の filter が全部 `Passed` になる。T から H までの差分に、次の **照合対象** の file が無い（新しい file は `.meta` を含む）。

| 照合対象（`unity/Assets/OneStarMaker/Tests/Editor/` の下） | 理由 |
|---|---|
| `Build/` の `BuildContentFullModeTests.cs`、`ContentPurposeIndexPublishTests.cs`、`SourceClosurePublishTests.cs`、`ContentPublishConditionTests.cs`、`Units/BuildContentUnitsTests.cs`、`Units/ContentUnitReleaseTests.cs` | filter が選ぶ 6 class。`UnitAdapter` は `BuildContentUnitsTests.cs` にある |
| `Build/` の `ContentOverlaySelectionTests.cs`、`OverlayPlanWorld.cs`、`Units/UnitTopology.cs` | 6 class が使う共有の fixture と偽の adapter |
| `OneStarMaker.Tests.Editor.asmdef` | テストの assembly の参照と条件 |

- 不合格の例: H で文が変わり、テストの期待値を H に合わせて直した。T では赤になるので、変更しないことの証拠にならない。
- レビューでテストを直した時は、共通化の前の製品 code に直した後のテストを載せた commit を新しい T とし、T と H の run を取り直す。`develop` の取り込みで照合対象が変わった時も同じにする。照合対象の外のテストが変わっただけなら、取り直さない。

### 判定と停止

- 判定定義: AC1〜AC6 を全部満たせば GO。1 つでも満たさなければ NO-GO。
- 停止規則: 最低条件を満たし、問いに致命的な反証が無ければ終わる。最低条件が未達のまま終わらない。
- ここでは答えない問い: Scene 定義の読み取り（上位計画の R2）、`Publishing/` への移動（フォルダ整理の F7）、別プロジェクトからの共有版の公開（[BuildSystem の独立化](BUILDSYSTEM_STANDALONE_ENTRY.md) の B 以降）。
- スライス分割の判断: 分けない。変更の理由は「公開の条件を変える」の 1 つで、別の問いの判定に使う条件は無い。テストの追加は commit を分けるだけで足りる。
- A3 後の例外承認: なし
- 決定記録: 2027-01-01、Phase B の担当。AC2 の組に「preflight の identity 違い + outcome が構文の壊れた JSON → preflight の不一致」を足した（外部実装レビューの指摘）。S2 と AC2 の意味は変えず、表の例を 1 つ増やしただけである。`Publish_ReportsTheFirstFailure` は 6 組 × 2 入口になった。
- 未決事項: なし

### 本文へ転記した実装制約

- 新しい型は `internal`。公開 API と asmdef の参照を変えない。Editor の assembly の外へ出さない。
- 新規・編集する `.cs` は先頭に `#nullable enable` を置く。Unity 側の C# で `record` を使わない。
- path は repo 相対 150 文字まで。テストで `Task.Delay` / `Thread.Sleep` を使わない。

## 3. 責務マップ

`C` = `unity/Assets/OneStarMaker/Scripts/Editor/Build/Content`、`T` = `unity/Assets/OneStarMaker/Tests/Editor/Build`。どの型も static で状態を持たず、依存の向きと asmdef は今と同じである。

| file | 責務と変更理由 | 依存・テスト境界 | 行数（今 → 予想） |
|---|---|---|---|
| `C/ContentPublishPolicy.cs`（新規） | 公開してよい条件と拒否の文。条件を変える時だけ直す | 値だけを受け取り、file も Unity の API も使わない。受け取るのは identity、target、mode の名前、上書きの印、除外の理由の名前 | 0 → 60 |
| `C/ContentPublishReports.cs`（新規） | preflight と outcome を順に読み、読むたびに Policy へ渡す。通れば 2 本の内容を返し、拒まれたら例外を投げる。報告の読み方を変える時に直す | `File`、`JsonUtility`、Policy。2 つの読み取り用の型（`PreflightRecord`、`OutcomeRecord`）を `ContentTransportPublisher` から移す | 0 → 75 |
| `C/ContentTransportPublisher.cs` | 単一の公開の I/O。入口に固有の検査、公開先の検査、`indexRecord` の解釈は残す | 共通の判定を `ContentPublishReports` の呼び出しに替える | 267 → 225 |
| `C/ContentUnitPublisher.cs` | 単位別の公開の I/O。入口に固有の検査と `units.json` の検査は残す | 同上 | 228 → 212 |
| `C/ContentUnitRelease.cs` | 段の順と、build 前の受け付け。文と集約は残す | Full と部分選択の判定だけを Policy に聞く | 164 → 163 |
| `T/ContentPublishConditionTests.cs`（新規） | AC1〜AC3。1 つの表を両入口に当てる | 実の coordinator と偽の adapter。Unity の Content Directory build は起動しない | 0 → 330 |
| `T/Units/ContentUnitReleaseTests.cs` | AC4 を足す | 既存の段の差し替えと head の照合を使う | 499 → 605 |
| `unity/Assets/Docs/Architecture/18-asset-description.md` | 「3 か所に写り」の文を、今の置き場所に直す | — | 1 文 |

- **Policy と読み取りを分ける理由:** 変更の理由（条件か、報告の形か）、依存（値だけか、file か）、テストの方法が違う。Policy だけなら release の build 前の受け付けからも、報告を読まずに使える。
- **release が Policy に渡す物:** `Mode` と `ReasonCode` の名前だけを渡し、候補の key は渡さない。`excluded` の行を `|` で分けるのは `ContentPublishReports` が行う。release が行を組み立てて渡すと、key に `NotInSubset` を含むだけの request を、今と違って build の前に拒んでしまう（AC4 で固定する）。
- **Policy が返す物:** 拒否の文（通れば null）。例外にするのは `ContentPublishReports` で、release は自分の文を使う。
- **2 つの読み取り用の型を移す理由:** 残すと、読み取りが単一の公開の型に依存し、互いに参照し合う。中身は変えない。
- **`ContentUnitReleaseTests.cs` が 500 行を超える件:** 分けない。足す 3 つは同じ入口のテストで、同じ private の道具を使う。分けると道具の写しが要る。
- **新しいテストの置き場所:** 両入口に同じ表を当てるので、どちらか一方の既存の class に置かない。既存の 2 class の例は消さない。
- **Policy だけの単体テストは足さない。** AC1〜AC3 が、偽の adapter だけで全部の条件を入口から通す。同じ条件を 2 か所のテストに書くと、片方だけが古くなる。

## 4. 実装計画

1. **テストを先に足す（commit T）。** `ContentPublishConditionTests` と、`ContentUnitReleaseTests` の 3 つを足す。製品の code は触らない。§5 の filter を流し、全部通ることを確かめる。
2. **共通化する（commit H）。** Policy と Reports を足し、3 つの呼び手を替え、コメントと 18 章を直す。テストは変えない。同じ filter を流す。
3. T と H の SHA を §6 に書く。`pwsh tools/contract-audit.ps1` と `pwsh tools/docs-audit.ps1` を通し、PR へ push する。T と H は 2 つの commit のまま公開する（AC6 の照合に使う）。

テストの作り方:

- 結果は `UnitTopology` と `UnitAdapter` で、両入口とも実の coordinator に Full で build させて作る。単一は `Units` を持たない request を使う。
- 報告の変更は build の後に file へ行う。欄の欠落は、outcome を必要な欄だけの JSON で書き直して作る。
- 報告の読み書きは `ContentReportFile`・`ContentUnitReportFile` か直書きの JSON で行う。H で移す `PreflightRecord` と `OutcomeRecord` は使わない（使うと H で compile できず、テストを変えることになる）。
- 新しいテストの `.meta` は T に入れる。
- 部分選択に見える key の例は、`UnitTopology.Create` の `extraRoots` に key `NotInSubset` を足し、その候補だけを `Unreachable` で除外した plan で作る。単位の配置は、足す前の `UnitTopology` の物を使う。fixture の file は変えない。
- 成功の例を同じ道具で通し、拒否が道具の誤りで起きていないことを示す。

Phase A へ戻す条件:

- T の時点で、AC1〜AC4 の期待と今の挙動が違う。期待を黙って直さず、差を記録して戻す。
- 公開 API、asmdef、報告の形の変更か、計画に無い型が要る。
- 共通化で、例外の型・文・順序のどれかを保てない。

## 5. テストとレビュー計画

- 起点 `-Filter`（T1 と判定 C で共通）:

  ```text
  OneStarMaker\.Tests\.Editor\.Build\.(BuildContentFullModeTests|ContentPurposeIndexPublishTests|SourceClosurePublishTests|ContentPublishConditionTests|Units\.BuildContentUnitsTests|Units\.ContentUnitReleaseTests)\.
  ```

- 判定必須テスト: 判定の担当が、T と H のそれぞれで上の filter を 1 回ずつ流す（計画の回数は 2 回）。実装の担当が §4 で流す T と H の 1 回ずつは、判定の証拠にしない。XML で 6 つの class が全部あること、T と H のテストの完全名の集合が同じこと、全部 `Passed` であることを見る。

| 受け入れ条件 | テスト | これで落ちる誤り |
|---|---|---|
| AC1 | `ContentPublishConditionTests.Publish_RejectsCommonCondition_WithoutOutput`（16 条件 × 2 入口） | 片方の入口だけ検査を落とす。`buildMode` を enum へ解釈する。区切りの位置で理由を読む。判定の前に公開先を作る。JSON の構文の例外を別の例外に包む |
| AC2 | `…Publish_ReportsTheFirstFailure`（5 組 × 2 入口）、`…Publish_SubsetWinsOverTheEntrySpecificFailure`（2 入口）、`…Publish_WrongResultKindIsReportedBeforeReadingReports`（2 入口） | 2 本の報告を先に読む。条件の順を入れ替える |
| AC3 | `…Publish_AcceptsExclusionsOtherThanSubset`（2 入口）、`…Publish_IndexRecord`（4 値 × 2 入口）、`…Publish_Units_RejectsAMismatchedUnitReport`（3 条件）、`…Publish_ExistingDestinationWinsOverUnknownIndexRecord`、既存の `ContentPurposeIndexPublishTests` | 部分一致で拒む。索引の検査を共通の判定に入れる。`units.json` の検査を落とすか、公開先を作った後へ動かす |
| AC4 | `ContentUnitReleaseTests.Run_AllRejections_AreReturnedInOrder`、`…Run_KeyThatLooksLikeASubset_IsBuiltAndRejectedAtPublish`、`…Run_ReportChangedAfterBuild_IsNotPublishedAndKeepsTheHead`（3 条件）、AC4 に挙げた既存の 3 つ | 最初の理由だけを返す。build 後の再検査を外す。受け付けに、報告の行を分ける判定を使う |
| AC5 | 差分のレビュー、`contract-audit`、`docs-audit` | 条件の写しを残す |
| AC6 | T と H の限定 run の XML の照合と、T から H までの差分に AC6 の照合対象が無いこと | 期待値を新しい挙動に合わせる |

- 誤った実装の patch: 使わない。判定の文は条件ごとに違い、完全一致で照合し、同じテストを変更の前の code でも通すので、赤にならない誤りが残る余地は小さい。
- offline .NET の証拠の出所: なし
- 15 分以上の実行: なし。Unity の限定 run は、実装と判定の合計で 4 回になる。1 回は数分と見込む（実の Content Directory build を含まない。未測定）。実装の 2 回で、4 回の合計が 15 分以上になると分かったら、判定の担当が見込みを記録し、上の 2 回の範囲で流す。
- 全回帰ゲート: `流さない`
- 実の Content Directory build・Player・Play の確認: 行わない。報告の書き手と公開後の I/O を変えず、偽の adapter でも実の coordinator が本物の報告を書く。
- 操作・実行時・目視条件の検証経路: 対象なし。動作確認も対象なし。
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし
- 判定 C の照合 script の方式: なし
- 機械検査: `contract-audit`、`docs-audit`、PR の CI
- A0/A1 主担当・モデル・ベンダー: Claude Opus 5.6（Anthropic）
- 独立レビュー・証拠の監査: `省略`（`risk: normal`）。発見 C と判定 C は、実装と別の session が行う。

### 5.1 A2 の独立レビューと A3 の採否

`risk: normal` の規則どおり 2 件を、互いの指摘を渡さずに行った。どちらも主担当と同じ系列のモデル（Claude Opus 5.6、Anthropic）の別の文脈なので、共通の盲点がありうる。

- **構造と実行可能性**（入力: base `bd19e911c966ad54583bb2012d92419efc0b03e1` の clean な checkout と、初稿の sha256 `88b07d0eec141062847720389a8c6c32bcff0a2e2e18a5dc9ccd28e696aa5e9e`）: 阻害の指摘は無い。AC1〜AC4 の期待は今の code と全部一致した（読んで確かめた。テストは流していない）。
- **目的**（入力: §1 の目的と利用者の原文だけ。sha256 `cdc7cbf35d4b2773ae7adacbacd880438b26ca40098de14a2a1629b69e03f4d7`）: 初稿に無い保証は、写しが他に無いことの確認だけだった。

| 指摘 | 採否 | 反映 |
|---|---|---|
| 単位別に固有の検査を落としても、受け入れ条件が全部通る | 採用 | N2、AC3 の `units.json` の表、AC5 |
| T と H のテストの差分が空、という条件は、`develop` の取り込みやレビューの修正で満たせなくなる | 採用 | AC6 の照合対象と、T の取り直し |
| T のテストが、H で移す型を使うと compile できない | 採用 | §4 のテストの作り方 |
| release が Policy に渡す物が決まっておらず、受け付けの結果が変わりうる | 採用 | §3、AC4 |
| Unity の実行回数の担当が読み取れない / 報告が無い・空の文の置き場所が無い | 採用 | §5、AC5 |
| 3 file の外に条件の写しが無いかを確かめる（目的） | 採用 | §1 の現況。写しは無かった |
| 共通の判定を 1 つ壊し、両入口のテストが赤になることを見る（目的） | 不採用 | 写しが残らないことは AC5 の差分で直接分かる。Unity の run を足さない |

- A3 統合担当: 主担当。目的と利用者の文は変えていないので、目的レビューのやり直しは要らない。反映は指摘どおりの条件の追加と曖昧さの解消で、設計を変えていないので、構造の再レビューもしない。
- **外部計画レビュー 1 巡目**（[PR #421](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/421#pullrequestreview-6580727326)、読んだ head は `871b417b4ec14b284f5726175df1c3a3424b7387`）: 3 件とも code で確かめて採用し、revision 2 に反映した。

| 指摘 | 採否 | 反映 |
|---|---|---|
| T と H の差分の照合範囲が §2 と §5 で違い、4 file では残りの class の assert の変更を見落とす | 採用 | AC6 の照合対象を 6 class と共有 fixture に広げ、§5 はそれを指すだけにした |
| 空の file だけでは、構文の壊れた JSON の例外を包む実装が通る | 採用 | AC1 に両方の報告の構文不正を足した |
| 部分選択の診断が、build の前に出る実装を検出できない | 採用 | AC4 に、build を呼んだ後に公開の段で拒む例を足した |

- **外部計画レビュー 2 巡目**（[PR #421](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/421#pullrequestreview-6580741446)、読んだ head は `ff17e562e3be023279d00f97fdbb903a28cc316d`）: 1 巡目の 3 件は解消し、新しい指摘は無い。
- **凍結の前の `develop` の取り込み**（`0f754968f927cfcc495e018b7204e6ab45b34bf3`、フォルダ整理の F1〜F3）: §3 の対象 file と AC6 の照合対象は変わっていないので、A0〜A2 で `bd19e911c966ad54583bb2012d92419efc0b03e1` を読んで確かめた事実はそのまま使える。implementation base は取り込んだ commit に改めた。合わせて直したのは、§1 の F7 の時期（フォルダ整理の計画が BuildSystem の B と E の後に改めた）だけである。
- revision 2 は検証の条件を足しただけで、責務の分け方と公開の条件は変えていない。目的と利用者の文も同じなので、A2 の再レビューはしない。

## 6. Phase B 実装結果

- 実装: 公開してよい条件と拒否の文を `ContentPublishPolicy` に、2 本の報告を読む順序を `ContentPublishReports` に置き、両入口と `Reject` がそれを呼ぶ形にした。3 file のコメントと 18 章の文を直した。公開 API、asmdef、報告と manifest の形は変えていない。
- **T（照合の基点）: `498b68749303a3d982cc85a16badf211aac4ae31`**。共通化の前の製品 code に、テストだけを載せた commit（`2e27ffb3d4030c271fe1668a173703ba4e6052d6` の子）。
- **H（implementation head）: `64ed9673d4805ca22028828eaa830e6dc413289b`**。共通化の commit `93c198c136d24df030eb2e3faf020f121d1c6a17` に、T を merge した commit。
- T を別の枝から merge した理由: レビューでテストを直した時は、共通化の前の code に載せ直した T が要る（AC6）。公開済みの履歴を書き換えずに、T と H の両方を PR から到達できるようにした。
- T から H までの差分に、AC6 の照合対象の file は無い。

| run（§5 の filter、描画なし） | 結果 |
|---|---|
| T | 139 件が Passed。step は `passed`、exit 0（1 回だけ流した） |
| H | 139 件が Passed。step は `passed`、exit 0（1 回だけ流した） |

テストを足す前の組（`2e27ffb3` と `93c198c1`、137 件）も 2 回ずつ流した。どちらも 1 回目は下の既知の 1 件だけが Failed、2 回目は全部 Passed だった。

- 6 つの class の件数は T と H で同じ（`BuildContentFullModeTests` 25、`ContentPublishConditionTests` 64、`ContentPurposeIndexPublishTests` 6、`SourceClosurePublishTests` 8、`BuildContentUnitsTests` 12、`ContentUnitReleaseTests` 24）。完全名の集合も同じ。1 回の所要は 1〜3 分だった。
- **既知の非決定のテスト:** 落ちたのは `SourceClosurePublishTests.RecordThatExceedsTheManifestLimit_IsDroppedToVersionZero_WithOneWarning` で、原因は [Play の Content 解決の program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) の U11 (am) に記録済みである。他の process が staging の file を開いた瞬間に移動が重なると、`ContentStagingMove` が移し直して log を 1 行出し、このテストの `LogAssert.NoUnexpectedReceived()` がそれを拾う。出た log は build の移動の物で、R1 が変えた code を通らない。製品の code を変える前の commit でも落ちた。このテストの file は AC6 の照合対象なので直していない。判定の run でも出うる。
- 構文の壊れた JSON（`{ malformed`）で観測した例外: `System.ArgumentException`、文は `JSON parse error: Missing a name for object member.`。両方の報告と両入口で同じだった。
- HANDOFF との差（B 適応。条件も責務の配置も変えない）:
  - §5 の表に無いテスト `Publish_RewrittenButUnchangedReports_Publishes`（2 入口）を足した。§4 の「成功の例を同じ道具で通す」を 1 つの名前で示すため。
  - `docs/README.md` の「実装は未着手」を外した。事実でなくなるため。
- **外部実装レビュー 1 巡目**（[PR #421](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/421#pullrequestreview-6580858439)、読んだ head は `8d9ce49ed3f9438627bb32d2c6529ce58dcc6a93`）: 阻害の指摘は無い。テストの補強が 1 件。

| 指摘 | 採否 | 反映 |
|---|---|---|
| outcome を先に読む実装でも、空の outcome の例は通る。構文の壊れた outcome なら preflight の不一致が隠れる | 採用 | AC2 の組を 1 つ足した（2 入口）。製品の code は変えていない |

- 機械検査: `contract-audit` は違反なし。`docs-audit` はエラー 0 件、警告 7 件（既存の作業文書）。
- 未実行: 判定 C の run、全回帰（流さない計画）、実の Content Directory build・Player・Play（行わない計画）。
- Phase B 担当・モデル・ベンダー: 新しい session、Claude Opus 5.6（Anthropic）。A の主担当と同じ系列なので、共通の盲点がありうる。

### 動作確認

対象なし（§5）。

## 7. Phase C

### 発見 C（2027-01-01）

- 読んだ物: implementation base から H までの完全な差分、T、両入口と `Reject` の全呼び手。Unity は起動していない。
- 構造適合: §3 の責務マップと一致。新しい型は `internal` で、公開 API と asmdef に差分は無い。
- 現在の問いを阻害する指摘: なし。検査の順、例外の型、文、公開先を作る時点は、両入口と `Reject` で base と同じ。AC1〜AC4 の表の行は全部テストにあり、§5 の「これで落ちる誤り」は、どれも赤になる assert があると code で読めた。AC6 は静的な部分（base から T までに製品 code の差分が無い、T から H までに照合対象の差分が無い）だけを確かめた。
- 後続の入力: 1 件（low）。18 章の `PublishUnits` が拒む物の列挙に、部分選択が無い。base からの記述で、受け入れ条件の違反ではない。文書だけの直しなので、Phase D の harvest で一緒に直す。
- 機械検査: `contract-audit` は違反なし、`docs-audit` はエラー 0 件・警告 7 件（R1 が触っていない作業文書）。
- 未確認: compile とテストの合否（判定 C で見る）。構文の壊れた JSON の例外の文が、読む型が違っても同じ事（テストの実行で見る）。
- 担当・モデル: 計画にも実装にも関わっていない新しい文脈、Claude Opus 5.6（Anthropic）。計画・実装と同じ系列なので、共通の盲点がありうる。

### 判定 C（2027-01-01）: GO

- AC1〜AC6、N1・N2、S1〜S3 を全部満たす。現在の問いを阻害する指摘は無い。新しい後続の入力も無い。
- コマンド: `watch-unity-run.ps1` に §5 の filter（描画なし）。同じ checkout で T → H の順に 1 回ずつ。落ちた run も流し直しも無い。

| | T | H |
|---|---|---|
| step | `passed`、exitCode 0 | `passed`、exitCode 0 |
| XML | root `Passed`、139 件中 139 件 Passed | 同じ |
| 終了 | 自然終了 | 自然終了 |
| 所要 | 86 秒 | 86 秒 |

- 6 class の件数は T と H で同じ（§6 の値と一致）。完全名の集合の差は 0。§5 の表のテストと AC4 の既存の 3 つは全部 XML にあり Passed。
- AC6: テストの tree は T と H で同じ object、製品 code の tree は base と T で同じ object。H の run で `OneStarMaker.Build.Content.dll` が作り直され、新しい 2 file が入っている事を確かめた。
- §6 の既知の非決定の 1 件は、2 回とも Passed。無くなった事を示すものではない。
- 判定必須のうち未実行: なし。検証の後に head が変わった場合の再利用: なし。
- 未確認: 実の Content Directory build・Player・Play と全回帰（計画が行わない範囲）。
- 担当・モデル: 計画・実装・発見 C に関わっていない新しい文脈が、実行と判断を兼ねた。Claude Opus 5.6（Anthropic）。同じ系列なので、共通の盲点がありうる。

### 全回帰ゲート

- 状態: 流さない

## 8. Phase C'

独立レビュー、証拠の監査とも `省略（risk: normal）`。

## 9. Phase D

未着手
