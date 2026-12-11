# Play の入口を Framework の公開契約にする（S5 の A0 planning packet、revision 2）

## 0. メタデータ

- type: `program`（複数スライスの計画。実装キューではない。各スライスは着手時に `slice` の HANDOFF を切る）
- status: `A`（A0 revision 2、**草案**。owner は採用していない。§6 の判断が返るまで、上位の program の S5 の行が正である）
- 版の経緯:
  - 2026-12-10 revision 1。上位の program の S5 の行を横断して、作者の環境の前提の棚卸し（18 行）を基準に 8 スライスへ並べ直した。
  - 2026-12-11 revision 2。owner のレビュー（Draft PR #261、判定「このまま採用しない」）を受けて作り直した。芯を否定形（前提を外す）から完成形（入口の公開契約）に改め、契約の素描と今の code からの距離を §2 に実測で書いた。BuildSystem の単独の入口（X6）を S5 の外から契約の設計の場へ戻した（§3）。初見の人の README と道具（E1）を本体から外した（§4.1）。問いを閉じる最小と入口の製品化を分けて見積もった（§4.2）。owner に返す判断を 6 件から 4 件に絞った（§6）。revision 1 の棚卸しと振り分けは付録 A・B に移し、外へ出す入力は原文を読み直した（付録 B）。
- レビューの状態: owner のレビュー 1 巡（revision 1 に対して）。外部の計画レビューは未実施。独立レビュー（A2）は各スライスで行う。§2 の契約は素描で、型の名前・欄・既存 test の変え方は S5-2 の A1 が書く
- branch: `claude/s5-editor-workflow-program`（計画ブランチ。PR の base は `develop`）
- 調査の base: `86dd4cb`（`develop` の head、2026-12-10。S4-3c-4 のマージの後）。code の事実は全てこの base で読んだ。S4-3c-5（PR #260、作業中）の変更は含まない
- implementation head commit: 該当なし（program）
- risk: スライスごとに決める。S5-2 と S5-3 は `high`（Framework の公開面を足し、入口の機構を host から Framework へ移す）
- owner: root（依頼者）
- created: 2026-12-10
- expires: 2027-02-28 を提案（§6 の D-4 で owner が決める）、または §5 の各スライスの HANDOFF へ取り込まれた時点
- harvest to: `unity/Assets/Docs/Architecture/35-declared-play-path.md`（「経路は全て SampleGame にある」の節を、Framework の入口と host の登録に書き換える）、`04-app-startup.md` §4.6〜§4.8（起動の key の送り手と受け手）、`13-resource-system.md`（状態の読み口と cache の明示の操作）、`18-asset-description.md`（host が渡す build の入力）、`unity/Assets/README.md`（依存図）、`README.md`「試す」「まだできないこと」
- 関連: [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md)（上位の program。§8 の S5 の行と「移送した入力」の S5 の項がこの文書の入力）、[ASSET_BUILDSYSTEM_INDEPENDENCE.md](ASSET_BUILDSYSTEM_INDEPENDENCE.md)（U-B・U-C、X6・X7）、[BUILDSYSTEM_STANDALONE_ENTRY.md](BUILDSYSTEM_STANDALONE_ENTRY.md)（X6 の slice。延期中）、[CONTENT_CACHE_STRATEGY.md](CONTENT_CACHE_STRATEGY.md) §9.3（cache の状態の読み口と明示の操作の契約）、`docs/GOALS_AND_STRENGTHS.md`（境界・寿命・依存の契約を実装と文書で公開する）
- owner の決定（この文書の前提）: **S5 の入口は Framework 側に置く**（2026-12-10、owner）。
- 引継ぎ票:
  - 次の Phase・役割: owner が §1 の問いと完成形、§6 の判断を確認する。
  - 次の作業: 採用なら、上位の program §8 の S5 の行をこの文書への pointer にし、`docs/README.md` の program の一覧に足し、上位の program に「S4 の片付け」の行を置く（付録 B の行き先。別の PR）。S5-7 と §4.1 の README の作業は採用を待たずに始められる（入口の置き場に依らない）。
  - 引き継ぐ commit: この文書を含む計画 PR の最終 commit。
  - 必要な権限: なし（文書だけを変える）。
  - 停止規則: S5-3（移設）は、PR #260（S4-3c-5）が触る `ContentAcquireLauncher.cs`・`ContentUnitAcquireStep.cs` とその test の Phase D の前に始めない。上位の program の残りの S4 の行（S4-3b-2、S4-4b-10、S4-4b-11、S4-4d）が同じ file を触るかは S5-3 の A1 が確かめる。
  - 引き渡さないもの: なし。

## 1. 問いと完成形

**問い:** Play の入口を、host が宣言と関数を渡すだけで成り立つ Framework の公開契約にできるか。その契約は何を約束し、host に何を求めるか。

上位の program の S5 の行の問い（Workset の無い利用者も Play できるか）は、この問いの中の「Play ボタンから説明可能に Play に入れる」の部分に当たる（§4.2 の「問いを閉じる最小」）。owner の決定（入口は Framework）と OSM の目標（境界・寿命・依存の契約を実装と文書で公開する）から、S5 の本体は入口の公開契約である。

**完成形（S5 が終わった時に在る物）:**

- Framework の Editor に Play の入口がある。Play ボタンの押下ごとに、宣言と経路から 1 回の Play を判定し、明示設定を書き換えずに Play に入り、record を 1 件残し、状態の読み口に今の由来を出す。取得・pin・取得元・選んだ base・cache の明示の操作も同じ入口の公開の口から呼べる。
- host は登録を 1 回して、§2.1 の H1〜H6 を渡す。SampleGame はその登録の呼び手の 1 つで、`SampleGame/DependOnAll/Editor/Build/` に残るのは宣言の中身・bootstrap の合成・Player の build・上書きの build の関数（今の host の知識の 9 file、約 1,490 行）になる。
- host が自分の content を build する入力は BuildSystem の公開の入口（X6）から組め、host は Framework の `InternalsVisibleTo` を要らない（§3）。
- 起動の key（`content:*`）の送り手（Editor の入口）と受け手（Runtime の `AbstractApplicationInitializer`）が、どちらも Framework にある。
- SampleGame を参照しない最小の host が、公開の入口だけで経路 Source と Built で Play に入り、同じ読み口で由来を読める（§6 D-1 の出口）。

## 2. 契約の素描と距離（base `86dd4cb`）

### 2.1 host が渡す物

入口の機構の file（`SampleGame/DependOnAll/Editor/Build/` のうち host の知識の 9 file を除く 33 file）が host の知識の型を呼ぶ箇所を grep で全て拾った。呼ぶのは 12 file・40 行で、呼ばれる型は 5 つ。残りの 21 file は host の型を 1 つも呼ばない。呼ばれている物を、host が渡す物として並べた。

| ID | host が渡す物 | 今の在り処 | 呼ぶ側（機構） |
|---|---|---|---|
| H1 | 宣言の一覧、既定の宣言、宣言ごとの初回 Scene | `SampleGameBuildPurposes.All`・`Find`・`SpringFull`・`FirstSceneOf`。宣言の型 `BuildPurposeDeclaration` は既に Framework の public | `PlayEntrySettings`、`PlayEntryWindow`、`PlayEntryInterceptor`、`ContentAcquireLauncher`、`ContentRetentionHost`、`PlayAsLauncher`、`VerifyPlayLauncher`、`PlayerOverlayLaunch` |
| H2 | bootstrap の置き場（SceneResourceMap の path、常に載る UI の Scene の path） | `SampleGameBootstrapContentComposer.SceneResourceMapPath`・`UiCommonPath` | `PlayEntryInterceptor` 136 行、`PlayEntryDecision` 352 行、`VerifyPlayLauncher` 257・265 行 |
| H3 | 上書きの build の関数（上書きの content set の名前、上書きの計画と build の port） | `SampleGameContentBuild.OverlayContentSetOf`・`OverlayPorts`・`PlayerOverlayContentSetOf`。中身は Framework の public（`SceneResourceContentMaterializer`、`ContentOverlayPlanner`）を呼ぶ。port の型 `PlayEntryOverlayPorts` は SampleGame にある | `PlayEntryInterceptor` 177〜190 行、`PlayerOverlayLaunch` 304 行 |
| H4 | 目的 build の関数（明示回復の Build）と、batch の結果の形 | `SampleGameContentBuild.BuildResult`、`SampleGameContentBatch.SuccessFile`・`ExitSuccess` | `VerifyPlayLauncher` |
| H5 | Player の置き場（成果物の root、Player の開始 Scene） | `SampleGamePlayerBuildCoordinator.ArtifactsRootOf`・`PlayableStartScene` | `PlayerOverlayLaunch`、`PlayerInputFiles`、`PlayerOverlayStartupObserver` |
| H6 | 起動の経路の接頭辞（環境変数） | `PurposeLaunchSettings.EnvironmentPrefix = "SAMPLEGAME_"`。同じ値を Runtime 側は `AppInitializer.GetEnvironmentVariablePrefix()` が返す（二重の定義） | `PurposeLaunchSettings`、`ContentDeliveryPlayBridge`、`PlayerOverlayLaunch` |

加えて、menu は宣言ごとに固定の `[MenuItem]`（`Play As` 6 個、`Content/Verify Play` 6 個、`Content/Build` 5 個）で、宣言の名前を compile 時に持つ。Framework の入口は宣言を compile 時に知らないので、宣言の選択は窓と toolbar の選択（今の `PlayEntryWindow` の dropdown）に寄せることになる。

### 2.2 Framework が返す物・約束する物

| ID | 返す物・約束 | 今の在り処 |
|---|---|---|
| F1 | 押下ごとの判定: 宣言 × 経路（Source / Built / Built + open scenes / Built + local edits）から 1 回の Play の ledger を置く。明示設定を書き換えない。拒む時は黙って Source にしない（上位の program §4.3 の 3 条件） | `PlayEntryInterceptor`、`PlayEntryDecision`、`PlayEntryTransaction`、`PlayEntryCandidates` |
| F2 | record 1 件（状態の列と、照合した事・しなかった事） | `PlayEntryRecord` |
| F3 | 状態の読み口: 経路、宣言、content の版、取得の出所、pin、選んだ base、cache の状態（CONTENT_CACHE_STRATEGY §9.3） | 無い（record、Console の 1 行、`PlayEntryWindow`、`ContentDeliveryWindow` に分かれる） |
| F4 | 取得の口: 依頼の file を書く・拾う、pin・取得元・選んだ base の読み書き、cache の明示の操作（`Trim`・`Clear`・`Verify`）の呼び手 | `ContentAcquireLauncher`、`ContentAcquireRequests`、`ContentPinFile`、`ContentOriginSettings`、`ContentBaseSelection`、`ContentRetentionHost`。依頼の file を書く外の口は `tools/content-acquire-request.ps1` |
| F5 | 起動の key の送り手: `content:*` の key を process の環境に置き、Play の後に戻す | `ContentDeliveryPlayBridge`、`PurposeLaunchSettings`。受け手は既に Framework（`AbstractApplicationInitializer` などが 18 個の key を読む。SampleGame の Editor 側はそのうち 10 個を文字列で複写している） |
| F6 | 既定の表示: Console の 1 行、窓、toolbar の選択。host は表示を足せる | `PlayEntryWindow`、`ContentDeliveryWindow` |

F4 を契約に入れるかは §6 の D-2。

### 2.3 今の code からの距離

- **host の型への依存は狭い。** 機構の 33 file・約 8,080 行のうち、host の型を呼ぶのは 12 file・40 行で、呼ばれる型は 5 つ（H1〜H5 の在り処）。取得の側（`ContentAcquireRequests`・`ContentAcquireContract`・`ContentAcquireOutcomes`・`ContentPinFile`・`ContentOriginSettings`・`ContentBaseSelection`）と record・transaction（`PlayEntryRecord`・`PlayEntryTransaction`）は host の型を 1 つも呼ばない。`ContentAcquireLauncher`（915 行）が呼ぶのは H1 の `Find` と `FirstSceneOf` の 2 箇所だけ。
- **剥がしにくいのは 3 か所。** `PlayEntryInterceptor`（H1・H2・H3 を全て呼ぶ。Play ボタンの hook そのもの）、`VerifyPlayLauncher`（H1・H2・H4 と batch の結果の形を呼ぶ。明示回復の Build の経路）、`PlayerOverlayLaunch`（H1・H3・H5 と、宣言を `SpringFull` に固定している 287 行）。この 3 つは host の関数を引数で受ける形への書き換えが要る。他の 9 file は呼ぶ箇所が 1〜3 で、登録から引く形に置き換えられる見込み。
- **Framework の internal を使うのは host の知識だけ。** `InternalsVisibleTo("SampleGame.DependOnAll.Editor")` は Framework の `Materialization` と `Selection` の 2 assembly にある。この 2 つの internal（`AssetDependencySnapshotBuilder`・`UnityAssetDatabaseGateway`・internal な `new BuildPlan(...)`）を使うのは、`SampleGameContentBuild`（bootstrap の合成）、`SampleGameBootstrapContentComposer`、`Bs4FixtureComposer` の 3 file で、全て host の知識の側。機構の 33 file は、この 2 assembly の internal の型・internal なコンストラクタの名前を grep で 1 つも含まない。機構を Framework へ移すこと自体は、この抜け道を要らない見込み。
- **SampleGame の Runtime の型を使うのも host の知識だけ。** `using SampleGame.*` を持つのは `SeasonSceneTagPolicy` と `SampleGameBootstrapContentComposer` だけ。
- **前例がある。** S4-4b-7 は単位に分けた build・publish・head の書き込みを Framework の Editor の公開の入口 `ContentUnitRelease.Run(request, originRoot)` に置き、host は request と取得元の root だけを渡す形にした（上位の program §5.3「単位に分けた revision を出す製品の入口」）。Play の入口は同じ形の 2 つ目になる。
- **移す量。** 機構の 33 file・約 8,080 行と、それを参照する SampleGame の Editor の test 28 file・約 10,300 行（`SampleGame/Tests/Editor/Build/`）。test を Framework の test assembly へ移すか、fixture の host で書き直すかは S5-3 の A1。
- **重なる作業。** PR #260（S4-3c-5）は `ContentAcquireLauncher.cs`・`ContentUnitAcquireStep.cs` とその test を変える。

## 3. BuildSystem の単独の入口（X6）との関係

「入口を Framework に置く」と「BuildSystem を host が単独で呼べる」は、Framework が SampleGame 以外の host に何を公開で約束するか、という同じ問いの 2 面として扱う。

- **利用者が同じ。** S5 が相手にする「OSM を自分の game に入れる人」は、[ASSET_BUILDSYSTEM_INDEPENDENCE.md](ASSET_BUILDSYSTEM_INDEPENDENCE.md) の U-C（OSM での併用）の利用者で、host が自分の content を build する所は U-B の利用者の問題（X6）と同じ。
- **host が internal を要る所が X6 の欠けそのもの。** §2.3 のとおり、host が Framework の internal を使うのは bootstrap の合成（SceneResourceMap の外の asset を build の入力に入れる）だけである。これは X6 の目的（自分で選んだ asset を、`InternalsVisibleTo` に頼らずに Content Directory の build の入力にする）の欠けと同じ箇所で、[BUILDSYSTEM_STANDALONE_ENTRY.md](BUILDSYSTEM_STANDALONE_ENTRY.md) §1 の現況も `Bs4FixtureComposer` と `SampleGameBootstrapContentComposer` の internal な `new BuildPlan(...)` と `AssetDependencySnapshotBuilder` を挙げている。
- **X6 が無いと出口の証拠が空洞になる。** SampleGame を参照しない host が経路 Built で Play に入る事を示すには、その host の content を誰かが build する。X6 が無ければ、その build は test の `InternalsVisibleTo` を使って作ることになり、「公開の入口だけで Play できる」の証拠にならない。bootstrap の asset を持たない host なら internal を避けられるが、それは SampleGame と同じ形の host を示さない。
- **延期の理由は 2 つとも消えかけている。** X6 の延期（owner、2026-11-27）の理由は、(1) 新しい public を使う物が無い、(2) S4-4 との衝突、だった。(1) は、Play の入口の host の登録（H3・H4 の build の関数）が X6 の入力の入口を使う最初の利用者になる。(2) は、S4-4 のうち a〜c と b-0〜b-9 が Phase D 済みで、残りは S4-4b-10（単位の並列の取得）・S4-4b-11（追加の待ちの短縮）・S4-4d（reset と Scene の統合の crash）で、どれも build の入力ではなく取得と起動の側である（行の問いを読んだ評価で、HANDOFF との非衝突は確かめていない）。延期の再開の条件（S4-4 の Phase D の後）は字面ではまだ満たしていない。
- **扱い:** X6 の A1（`BUILDSYSTEM_STANDALONE_ENTRY.md` の「再開時にやり直すこと」の 1〜7）を S5-2 の契約の設計と同じ場で行い、H3・H4 の build の関数が X6 の入力の型を受ける形を一緒に決める。どちらを先に Phase D へ入れるかは、S5-2 の A1 が両者の距離を測ってから決める。X7 の出力先の固定は S5-2 の H5 と同じ場で外し、X7 の target の固定は S4-5 が持つ（target の対応表を 2 か所で作らない。X6 の延期の記録の F-04 と同じ方針）。再開そのものは owner の判断（§6 D-1）。

## 4. 2 つの問題と大きさ

### 4.1 本体から外す物: 初見の人の README と道具

revision 1 は「作者でない人」に、別の機械で clone した初見の人（E1）と、別の host を書く人（E2）を入れていた。前者は README と道具の問題（PowerShell 7、`D:\UnityEditor` の既定、path の予算、新しい checkout で書き換わる URP の asset、Addressables の Play Mode Script と Variant profile、Title を開いてから Play）で、入口の契約に依らない。

これは S5 の本体から外し、README の小さい作業（§5 の R）にする。owner の新しい PC の用意で止まった所の記録を入力にするが、本体の gate にはしない（S5-2 の契約は E1 の実測に依らない）。

### 4.2 問いを閉じる最小と、入口の製品化

| 束 | 中身 | 入口の置き場に依るか | 大きさの目安 |
|---|---|---|---|
| 問いを閉じる最小 | record の照合の強化（S3-4b (1)・(2)）、状態の読み口と GameView の表示、menu の吸収（`Play As`・`Verify Play` の 12 個を入口へ。上位の program §4.3）、明示回復の Build（D3・D7・M-04）、VCS の例と pin を書く道具、README | 読み口の公開の形（F3）だけが依る。他は依らない | 既存の file への追加が主。high の行は無い見込み |
| 入口の製品化 | 公開の契約（H1〜H6・F1〜F6）、機構の移設、X6 の入力の入口、fixture の host での確かめ | 依る（これが本体） | 機構 33 file・約 8,080 行と test 28 file・約 10,300 行の移設、新しい public の型、X6 |

直列に並べる理由が有る物と無い物:

- **VCS の例と pin を書く道具（S5-7）** は、依頼の file と pin の file の形と `tools/content-acquire-request.ps1` だけに依り、C# の入口の置き場に依らない。今すぐ始められる。
- **状態の読み口（S5-4）** は、その形が host から読まれる公開の契約（F3）なので、形は S5-2 で決める。実装を移設の前に SampleGame で書くと、移設で同じ型を動かすだけでなく、公開の形を後から変えることになる。形を S5-2 で決めた後は、移設（S5-3）と並行に進められる（両方が `PlayEntryRecord` を触るので、先後は S5-3 の A1 が決める）。
- **表示と menu（S5-5）** は読み口の表示なので、読み口（S5-4）の後に置く理由がある。移設の後ろに置く理由は無い。
- **record の照合の強化** は今の file で直せる小さい修正で、移設の前に済ませれば移設が挙動を変えない事の確かめが楽になる。S5-4 の最初の段に置く。

## 5. スライス列

順序: S5-2 → S5-3 と S5-4（並行）→ S5-5 → S5-8。S5-7 と R は今から並行。S5-6 は S5-5 の後。HANDOFF 名は着手の時に決める（下の名は候補）。

| 順 | スライス | 答える問い | risk | 開始の条件 | gate（次へ進む最低条件） |
|---|---|---|---|---|---|
| S5-2 | 入口の公開契約と build の入力（候補 `PLAY_ENTRY_PUBLIC_CONTRACT`。X6 の A1 を同じ場で行う） | host が H1〜H6 だけを渡し、F1〜F6 が Framework の公開の型で成り立つか。host が自分の content の build の入力を `InternalsVisibleTo` 無しで組めるか | high | 採用の後すぐ（A1 は code を変えない）。X6 の再開は §6 D-1 | SampleGame を参照しない fixture の host が、公開の型だけで登録・判定・build の入力の組み立てを通す EditMode の test。SampleGame の登録が同じ口で書けると示す（移設は S5-3）。§2.3 の剥がしにくい 3 か所の書き換えの形と、`PlayerOverlayLaunch` の宣言の固定を外すかを決める。F3 の欄を決める。X6 と S5-2 の Phase D の先後を決める |
| S5-3 | 入口の移設（候補 `PLAY_ENTRY_RELOCATION`） | 機構を Framework へ移し、SampleGame が登録だけを渡す形で、今の経路の挙動が全て変わらないか | high | S5-2 の Phase D と PR #260 の Phase D | 今の判定必須の test（35 章の各経路と取得の test）が移した後も同じ答えで通り、SampleGame の Play（4 経路）と streaming の case が非退行。起動の key の文字列の複写と、取り込みの log の接頭辞の二重定義（付録 B）を、送り手と受け手が同じ所有者になる形で消す。test の置き場は A1 |
| S5-4 | 状態の読み口（候補 `PLAY_STATE_READER`） | F3 の読み口が、確かめた事だけを「一致」と言い、取得の出所・pin・base・cache の状態を 1 か所から返すか | normal（F3 の形が S5-2 で決まらなければ high） | S5-2 の Phase D。最初の段の record の照合の強化は S5-2 の Phase D を待たずに始めてよい | 付録 B の「S5-4」の入力が閉じる。record の照合が base の revision と path を見て、install の失敗で `matched` にならない。誤った実装の patch（照合を identity だけに戻す等）を名指しの test が検出する |
| S5-5 | 表示と menu（候補 `PLAY_ENTRY_VIEWS`） | Console・窓・GameView の表示が同じ読み口の表示で、menu の root が 1 つになり、宣言ごとの固定の menu が入口の選択に吸収されるか（U8） | normal | S5-4 の Phase D | 読み口の全ての欄が少なくとも 1 つの表示に出る事を機械で確かめる。GameView の中で版を読める。見た目・文言・配置は受け入れ条件にせず、owner が触って直す変更は小さい `risk: normal` の PR で重ねる |
| S5-6 | 供給の無い利用者の経路（候補 `NEWCOMER_PLAY_PATH`） | 供給の無い利用者が、入口の文だけで source-only Play か明示の Build に辿り着けるか。互換な候補が無い時だけ Build を 1 回促す（D3・D7・M-04、U9） | normal | S5-5 の Phase D（文が表示に出るため） | 拒む全ての理由に、入口の文の次の操作がある |
| S5-7 | VCS の例と pin を書く道具（候補 `VCS_ADAPTER_EXAMPLE`） | VCS を使う人と使わない人が同じ policy で動き、core が VCS を知らないままか（U7、D8） | normal | いつでも | hook から `tools/content-acquire-request.ps1` を呼ぶ例 1 本（VCS は §6 D-3）、pin の file を他の entry を失わずに書く道具、pin を書いてから依頼を書く順、未知の key の扱い。Runtime と Framework の core が VCS を参照しない事を contract-audit の検査にする |
| R | 初見の人の README（スライスにしない小さい作業。§4.1） | 別の機械で clone した人が README の「試す」だけで Play に入れるか | normal | いつでも。owner の新しい PC で止まった所の記録が入力 | 記録で止まった全ての所に README の次の操作がある |
| S5-8 | 出口の確かめ（判定。候補 `S5_EXIT_PROBE`） | §6 D-1 で決めた出口が成り立つか | research | S5-3〜S5-7 の Phase D | fixture の host で出口の経路を取り直す。成り立たない所は契約の行に戻す |

## 6. owner に返す判断

| ID | 判断 | 推奨 | 選ばない時に変わること |
|---|---|---|---|
| D-1 | S5 の出口に何を置くか（何を保証し、何を諦めるか）。X6 の延期を解いて S5-2 と同じ場に乗せるか | 出口は「SampleGame を参照しない host が、公開の入口だけで経路 Source・Built・Built + local edits で Play に入り、同じ読み口で由来を読める」。そのために X6 を再開し、S5-2 の A1 と同じ場で設計する。上書きの build（H3）は Framework の public だけを呼んでいるので（§2.1）、X6 の入力の入口が bootstrap の合成を覆えば local edits も出口に入る見込み。覆えないと S5-2 で分かれば local edits だけを既知の限界に戻す | 出口を問いを閉じる最小（§4.2）にするなら、S5-2・S5-3 と X6 は S5 から外れ、入口は SampleGame のまま（owner の決定「入口は Framework」は S5 の後へ）。X6 を再開しないなら、出口は経路 Source と、bootstrap の asset を持たない host の Built までになる |
| D-2 | 入口の公開面に取得の口（F4）を入れるか | 入れる。取得の側の 6 file は host の型を 1 つも呼ばず、`ContentAcquireLauncher` も H1 の 2 箇所だけなので（§2.3）、host の知識を持ち込まずに公開できる。入れないと、host ごとに取得・pin・取得元・選んだ base の規則を自分の code に書き直すことになる（X6 の「公開面の導き方」の問い方で欠け） | F1〜F3・F5・F6 だけなら公開面は小さくなり、取得は host の配線になる。E2 の経路 Built を host が自分で組む |
| D-3 | 上位の program の S5 の行の目的語から Workset を消すか。VCS の例をどれで作るか | Workset は消す（code に無く、手動の checkout と同じ policy で済む）。VCS は今使っている物を 1 つ教えてほしい（事実の確認） | Workset を残すなら、S5-7 に Workset の定義（何を checkout の単位にするか）の A1 が要る |
| D-4 | この文書の期限 | 2027-02-28 | 上位の program の期限（2026-12-31）の判断は、この文書の採用の可否と一緒に行うことになる |

担当が決めた事（異議があればその項目だけ指してほしい）:

- この文書を S5 の program として上位の program から分ける。上位の program の S5 の行は採用の後に pointer にする。
- 表示の行（S5-5）は見た目・文言・配置を受け入れ条件にしない。
- X7 は出力先を S5-2、target を S4-5 に分ける。
- 初見の人の README と道具（E1）は S5 の本体から外し、R にする。S5-1（前提の実測）は置かない。
- 付録 B で S5 の出口に入れない入力は、上位の program に「S4 の片付け」の行を 1 つ置いてそこへ移す（採用の後の PR）。

## 7. 未確認

- §2.1・§2.3 の依存は grep（型の名前と internal な member の名前）で数えた。compile して確かめていない。`using static`、反射、文字列による参照は拾えない。機構の file が他の Framework の assembly の internal を使っていないことは、`InternalsVisibleTo("SampleGame.DependOnAll.Editor")` を持つ Framework の assembly が `Materialization` と `Selection` の 2 つだけであることから推した。
- 剥がしにくい 3 か所の書き換えの形は読んでいない（呼ぶ箇所の数と種類だけを見た）。
- X6 の入力の入口が bootstrap の合成を覆えるかは、`BUILDSYSTEM_STANDALONE_ENTRY.md` §1 の現況の記述と、SampleGame の 3 file の internal の使い方から推した。覆えるかは S5-2 の A1 が確かめる。
- S4-4b-10・S4-4b-11・S4-4d が X6 と S5-3 の file に触れないことは、行の問いを読んだ評価で、HANDOFF と照合していない。
- Unity も Player も動かしていない。作成環境に `pwsh` が無く、`tools/docs-audit.ps1` は手元で未実行（CI の audit で確かめる）。

## 付録 A. 作者の前提の棚卸し（revision 1 から）

revision 1 で、作者の環境の前提を 18 行に分けた。重さが揃っていなかったので、revision 2 では §1 の完成形に照らして束ねた。所在と根拠は revision 1 の記述（この PR の履歴）を正とする。

| 束 | 前提 | 行き先 |
|---|---|---|
| 入口が Framework の製品ではなく SampleGame の実装である | P1 入口の機構が host の中にある、P2 host が Framework の internal を使う、P3 成果物の置き場所が `artifacts/` に固定、P5 既定の宣言と宣言の一覧が SampleGame の固定の列、P7 環境変数の接頭辞が `SAMPLEGAME_` | S5-2・S5-3（§2 の H1〜H6）、P2 は §3 |
| 読み口が確かめていない事を「一致」と言う | P17 record の照合が identity だけ | S5-4 |
| 表示の整理 | P15 menu の root が割れ、宣言ごとの固定の menu が残る、P16 GameView で版を読めない、P9 利用者の設定が手で書く JSON（読み口に出す） | S5-4・S5-5 |
| VCS と pin | P10 pin を書く道具が無い、P11 VCS の hook を利用者が足す（Workset と SVN は code に無い） | S5-7 |
| repo の onboarding | P6 Title を開いてから Play、P12 道具が作者の機械の形を前提にする、P13 新しい checkout の最初の起動、P14 前提条件（Play Mode Script、Variant profile） | R（§4.1）。P6 は S5-2 が初回 Scene を宣言から決めるなら閉じる |
| 限界として書く（S5 では直さない） | P4 target が Windows に固定（S4-5）、P8 検証済みの content の供給が作者の publish だけ（U9。供給が無い時の経路は S5-6）、P18 未保存の asset の検出の 0 件は証明ではない | — |

## 付録 B. 上位の program から S5 へ送られた入力の振り分け（revision 2 で原文を読み直した）

上位の program の S5 の行（§8）、「移送した入力」の S5 の項、§9.1 の S5 の行、§10 の U8・U9・U11 (u)、M-04 を振り分けた。中身は元の箇所を正とし、ここでは変えない。revision 1 で S5 の外へ出した項は全て原文を読み直し、2 件を S5-4 へ戻した（下の表の「戻した」）。

| 入力（元の箇所） | 行き先 |
|---|---|
| 入口の Framework への一般化、経路の統合と menu の整理、開いている Scene を載せずに上書きだけを重ねる Play（S3-4b から移送） | S5-2・S5-3（一般化）、S5-5（menu と経路の統合）。上書きだけの Play は S5-2 の A1 が F1 の経路に入れるか決める |
| record と起動の観測の突き合わせの強化（S5 の行の S3-4b (1)）、reload で途切れた押下の record の欄と入口の record の寿命（S4-3c (3)(4)）、Play の record に取得の出所（U11 (u)）、`Rejected` の expected identity が record に残らないこと・probe の理由 code（S0-a・S1・S3-1）、起動時の読み込み（UICommon の Scene、SceneResourceMap）の record（S3-1）、`BeginPlanned` の後に Play に入らない時に record が閉じず後の Error で `StartupFailed` に書き換わりうること、PlayMode テストが key を置かないと record が `StartupFailed` になること（S0-c） | S5-4 |
| **戻した:** 修理で隔離した後に容量の確保が失敗すると隔離が記録に残らない事（S4-3c-2 の M1）。原文は「隔離と回収の log の 1 行の形の整理と一緒に決める」で、CONTENT_CACHE_STRATEGY §9.3 の log の契約の一部 | S5-4 |
| **戻した:** 宣言が空・identity の重複が起動の配線の段の `ArgumentException` になる事（S3-3）。原文は「段と文の観測の時に見る」で、読み口と表示の時の確かめ | S5-4（文は S5-5） |
| cache の状態の読み口と `Trim`・`Clear`・`Verify`、`Busy`・`DeferredBusy`（§9.3）、`CapacityHolders` の公開面（S4-3c-3 (1)）、`Evict`・予算・根の解除の menu と `Inspect` の表示（S4-3c-3 (3)）、供給の組ごとの進捗の UI（S4-4b-6） | S5-4（読み口と公開面）、S5-5（menu と表示） |
| コメントの「3 key」（S5 の行の S3-4b (2)）、取り込みの log の接頭辞の二重定義（S0-d）、`ContentResolutionLogMarker` が Runtime の文字列の複写であること（S3-4b）、空白を含む Scene 名で log の token が切れる事（S0-d） | S5-3（移す時に同じ file を触り、送り手と受け手を同じ所有者にする） |
| pin を書く者が依頼を書く順、Editor を閉じたまま取得を済ませる batch の入口、VCS の adapter と hook の file、Workset（S4-3c (1)(2)）、pin を書く道具と未知の key（S4-3d）、削除と未 checkout の区別（S3） | S5-7（Workset は §6 D-3） |
| 供給が無い間の経路は source-only Play と明示回復（U9）、source-only Play は救済ではなく選択肢（M-04） | S5-6 |
| 未保存の asset の検出の境界の実 Editor の test（S5 の行の S3-4b (3)、§9.1 の S5 の行）、複製の保存に未保存の asset を書かせない事と検出の範囲を広げる事（S3-4b から移送。owner の裁定を経る） | S5 に残す。ただし出口の条件にしない（作者でない利用者にだけ起きる事ではなく、全ての利用者の Play の正しさの問題）。S5-4 の A1 が同じ行に入れるか別の行にするかを決める |
| Play の前の検査を正しさを失わずに軽くする事（S3-4b から移送。全量の検査をしない Play は owner が裁定する） | S5 の出口に入れない。上位の program の「S4 の片付け」の行へ |
| 判定の単体に欠けた場合（印の key が無い再入など。S0-d）、`EditorSnapshotSceneSource.cs` の I/O の分け方（S3-3。原文は「供給元を足す時に決める」）、利用の順を Play の外で進める事（S4-3c-3 (2)。原文は「観測で順が合わないと分かった時の入力」）、SampleGame の実データでの索引の大きさと Play の入口で索引を使う提案（S2-3） | 上位の program の「S4 の片付け」の行へ（作者でない利用者に起きる事を変えない。条件付きの項は条件が来た時に拾う） |
