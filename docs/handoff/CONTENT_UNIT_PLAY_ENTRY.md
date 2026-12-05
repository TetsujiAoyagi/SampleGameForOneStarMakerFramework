# 単位に分けた revision を、Play の入口と起動で使う — S4-4b-3

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。空欄を保存済み・引渡し済みと扱わない。

- type: `slice`（[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4b-3。分け方の判断は §2.5）
- status: `A`（A3 の統合案。外部計画レビュー待ち）
- branch: `claude/content-unit-play-entry`（`develop` の `ab395dd6` から切った。PR の base は `develop`）
- implementation base commit: `ab395dd6`（`develop`、2026-12-05。S4-4b-2 の merge（PR #240）と workflow V2（PR #241・#242）の後）。Phase B は開始の時の `develop` に base を取り直す（§4）
- implementation head commit: `未固定`
- A3 凍結記録: `未凍結`
- risk: `high`（program の行は `normal`。A1 が上げた。公開の型と意味を変える（取得元の head の版 2、`ContentOriginEntry` と取得の結果の種類、pin の digest の読み、`ContentUnitAcquisition` の `Incomplete` の意味と進捗と索引の探し方）、起動の設定の契約（新しい key と排他）を足す、起動の登録の経路を足す）
- owner: root（依頼者）
- created: 2026-12-05
- expires: 2027-01-31、または Phase D で harvest・削除した時点
- harvest to: 新しい章 `unity/Assets/Docs/Architecture/35-declared-play-path.md`（18 章の「宣言からの Play 経路」の節を Phase B の最初の commit で移した先。§2.2 の D-12）の単位の入口の箇条、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「DIST transport と disk cache の境界」「単位の索引と取得」「単位に分けた revision の登録」「まだ保証しないこと」、[04 章](../../unity/Assets/Docs/Architecture/04-app-startup.md) §4.7（起動の設定の key）、[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4b-3・後続の行と「S4-4b-3 から移送した入力」、[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（入口から起動までを製品の経路で通した実測）
- Phase A snapshot の取得案内・状態: 未生成（§5 の合成の場合と期待の答えは A3 の凍結の時に固定する。A3 凍結 script は無い。判定 C の照合 script は offline 実行で、判定 C が凍結版から書く）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 未生成
- C' blind bundle の取得案内・状態: 未生成
- 引継ぎ票:
  - 次の Phase・役割: Phase A の外部計画レビュー（owner が Draft PR で行う）と、その反映・照合の試行・凍結（Phase A の主担当）。
  - 次の作業: 外部計画レビューの指摘を §5.2 に採否つきで記録して本書に反映する。目的・利用者の 2 欄を変えたら目的レビューをやり直す（§5.1）。反映の後、凍結の直前に照合の試行を行い（phase-a.md、§5.3）、owner の凍結の判断と対象 revision を §0 に記録して凍結版を commit する。
  - 読む範囲: 本書の全節。
  - 引き継ぐ commit: この票を含む commit（SHA は起動指示と PR の状態ブロックで渡す）。
  - 必要な権限: repo の読み書き。Unity は要らない。
  - 停止規則: 外部計画レビューの指摘が目的・利用者・優先順の変更を求める時は、推奨案と理由をつけて owner に返す（§2.9）。
  - 引き渡さないもの: なし（Phase A の内部）。

### 実測の方法

- base `ab395dd6` の main checkout（clean）で code と文書を読んだ。行数は `wc -l`。Unity は起動していない。A2 の各担当は同じ base の clean な detached checkout を読んだ（§5.1）。
- 計画の入力は、program の §4.2・§6・§7・§8（S4-4b-3・S4-4b-4・S4-4b-5・S4-4d・S4-5・S5 の行）、「S4-4b-1 から移送した入力」の S4-4b-2 の (5)、「S4-4b-2 から移送した入力」の S4-4b-3 の (1)〜(4)、「S4-3c から移送した入力」の S4-4b の項。13 章「DIST transport と disk cache の境界」「単位の索引と取得」「単位に分けた revision の登録」「単位の追加」「まだ保証しないこと」、18 章「宣言からの Play 経路」の Built の行と pin の file・選んだ base の記録・Play を押した時の取得。

## 1. 目的と対象外（A0）

- 目的: 単位に分けて publish した revision を、Play ボタン・取得の依頼・pin の file・取得元の head という今の入口のまま選んで遊べるようにする。Play の前に取るのは bootstrap の組だけで、残りの単位は Play の途中の要求で取る（S4-4b-2 の供給）。どの入口でも、選ぶ規則・拒否・記録は単位に分けない revision と同じ形で、利用者は revision が単位に分かれているかを意識して操作を変えない。
- 利用者: SampleGame の開発者（Editor で Play ボタンを押す人）と、pin の file・取得の依頼を書く外部の道具（CI・VCS の adapter・checkout hook）。
- 対象外:
  - Player（遊べる Player・動作確認の Player）で単位の revision を起動すること（S4-5 と、Player の要求時解決（program §10 の U10）。Player の起動は単位の key を拒む。§2.3 の N4）。
  - 単位の revision に上書き（Built + local edits）や開いている Scene の複製（Built + open scenes）を重ねること（S4-4b-4。入口は理由つきで拒む。§2.3 の N6）。
  - Play の途中の先読みの policy（何をいつ先に取るか）と、別の単位の並列の取得・追加の待ちの短縮の実測（新しい行 S4-4b-6。§2.5）。
  - SampleGame を単位に分けて build すること（境界の node と bootstrap の node。S4-4b-5）と、単位の build と publish の製品の入口（menu）。本スライスの単位の revision は合成 fixture だけで作る。
  - HTTP の取得元から単位を取る経路の実測（S4-3b-2）。経路は同じ相対 path の読みで、本スライスは手元の directory の取得元だけを測る。
  - Domain Reload 有効の Play と、Play の中の reload での単位の寿命（S4-4d）。
  - cache の保持と修理（S4-3c-2）。Play の途中の供給の組ごとの log と観測の UI（S5）。
- 現況（base `ab395dd6`）:

| 部品 | 今あるもの | 単位の revision で足りないもの |
|---|---|---|
| 取得元の head（`ContentOriginHead`、`.origin/<set>/<target>.json`、版 1） | 1 つの目的 build の manifest の digest と path | 単位の revision を指す形が無い。単位の publish（`ContentTransportPublisher.PublishUnits`）は head を書かない（呼び手は test だけ） |
| pin の file（`UserSettings/OSMContentPin.json`、版 1） | `revision` と `manifestSha256` | 単位の revision の digest（索引の digest）を pin として読まない |
| 選んだ base の記録（`UserSettings/OSMContentBaseSelection.json`） | 取得した目的 build の manifest の digest と時刻 | 単位の revision を記録しない |
| 取得の操作（`ContentAcquireLauncher`。きっかけは Manual・PlayEntry・Request） | `ContentAcquisition.AcquireAsync` で 1 つの目的 build を取る。進捗は最新の 1 件 | 単位の組を取らない。単位の取得（`ContentUnitAcquisition.AcquireAsync`）に進捗の口が無い。索引を取得元の列から探す口が無い |
| Play の候補（`PlayEntryCandidates`） | installed の目的 build を新しい順に検証。pin があれば pin の組だけ | 単位の組を候補にしない。単位の install（`installed/<set>/<revision>.u.<unit>`）を除かずに目的 build として並べる |
| 起動の key（`ContentDeliveryPlayBridge`・`PurposeLaunchSettings.DirectoryPlay`） | `content:installedRevisionPath`・`content:manifestSha256` ほか | 単位の組を渡す key が無い |
| 起動（`AbstractApplicationInitializer`、1494 行） | installed の pair・path・上書きの 3 通りの登録と `WireContentResolution` | `RegisterVerifiedUnits`・`AttachUnitSupply` を呼ばない（呼ぶのは Play の検証の driver だけ） |
| 単位の取得の結果 | `Acquired`・`Incomplete` ほか | 写しを置いた後の読み直しで欠けても `Acquired` を返しうる（13 章「まだ保証しないこと」） |

- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの | 誰がいつ | 目的からの正当化 |
|---|---|---|---|---|
| U1: Play ボタン（Built） | RunPurpose と経路（今のまま） | 候補の形（単位か否か）、索引の digest、bootstrap の組、起動の key | 利用者: 実行時の操作。機械: 自動導出（pin → 選んだ base の記録・installed → head） | 今の入口のまま遊ぶ。単位かどうかの選択を足さない |
| U2: pin を置く | 今のまま（`revision` と `manifestSha256`。単位の revision なら publish の結果か head が示す digest をそのまま写す） | digest が指す file の形（`transport.json` か `revision.json`） | 外部の道具か利用者: 開発時の宣言 | 外部の道具の書式を変えない。道具は revision の形を知らずに digest を写す |
| U3: 取得の依頼（checkout hook・Manual） | 今のまま | head の形から単位の組を取るか決める | 機械: 自動導出 | 今の入口のまま |
| U4: 単位の revision を取得元に置く | なし（合成 fixture の publish の後に head を書く道具の呼び出し。製品の menu は S4-4b-5） | head の版 2 の中身 | 開発時の操作 | head が単位の revision を指せないと U1・U3 が単位を選べない |

自己点検: 目的は「操作を変えない」。利用者の新しい入力は 0。起動の key は入口が書き、利用者は書かない（明示設定として書いた時は今の規則どおり入口が介入しない。N5）。

## 2. 意思決定と受け入れ境界

### 2.1 用語

- **単位の revision:** 索引（`<revision>/revision.json`）を持つ、単位に分けて publish した revision。同一性は索引の bytes の SHA-256（索引の digest）。
- **目的 build:** 単位に分けない今の 1 つの build（`<revision>/transport.json` 1 つ）。
- **revision の入口の file:** 目的 build なら `transport.json`、単位の revision なら `revision.json`。pin・head・記録の digest はこの file の SHA-256 である（D-4）。
- **bootstrap の組:** `index.WithAncestors({index.BootstrapUnit})`。起動の時に登録する単位。
- **単位の候補:** Play の候補のうち、索引の digest で決まる単位の revision。検証は「cache の索引の写しが digest と合い、bootstrap の組の全単位が installed で索引と一致する」（`InstalledRevisionUnits.Verify` と同じ規則）。
- **目的 build の installed:** `installed/<set>/` の entry のうち identity が単位の形（`ContentRevisionIndex.IsUnitIdentity`）でない物。

### 2.2 設計の決定（担当が決めた物。理由つき）

- **D-1 単位かどうかは content が名乗る。** 宣言（RunPurpose）に単位の印を足さない。pin の digest が指す file・選んだ base の記録・取得元の head の中身が単位の revision を指す時だけ単位の経路になる。理由: 単位に分けるかは build の側の判断で、宣言に写すと 2 箇所で食い違う。SampleGame の宣言は S4-4b-5 まで単位を持たない。
- **D-2 head の版 2。** 単位の revision の head は版 2 で書く: `{version:2, contentSet, target, revision, form:"units", manifestSha256, path}`。`manifestSha256` は revision の入口の file（`revision.json`）の digest、`path` は root からの相対の revision の directory（版 1 と同じ意味。その下に `revision.json`）。版 1 は今のまま目的 build の head。新しい読み手は版 1 と、`form` が `"units"` の版 2 を読み、`ContentOriginHeadRead` と `ContentOriginEntry` に形（`ContentRevisionForm.Whole` / `Units`）を持たせる。版 2 で `form` が無い・違う、版 3 以上は今の規則（未対応・壊れている）。理由: 欄の名前と意味を版 1 と揃えると、head から digest を写す外部の道具が形を知らずに済む。版を上げると、今の読み手は版 2 を「未対応」で使わず、規則（`ContentAcquisitionRules`）に従って次の取得元へ進む（古い Editor は下位の取得元の版 1 の head を取りうる。これは今の「読めない head」の扱いで、本スライスは変えない）。
- **D-3 head の調停は 1 か所。** 取得元の順・信頼・head の読みは `ContentAcquisition` の Target の段にだけある。調停で選んだ head が読めた版 2 なら、`ContentAcquisition.AcquireAsync` は install せずに新しい結果の種類 `UnitRevision`（取得元の id、revision、索引の digest）を返し、下位の取得元の head へ移らない。`IndexedContentOrigin.FindAsync` は revision を指定しない照会で版 2 の head を形つきの entry で返す。revision を指定した照会では head を版 1 の時だけ使い、版 2 の時は今の「head が使えない時」と同じく `<revision>/transport.json` の所在を見る（答えは base と同じ）。理由: launcher が head を別に読むと、取得元の順と信頼の規則が 2 つになる。revision 指定の照会に版 2 の entry を返すと、目的 build の取得が単位の digest を transport の digest として照合して失敗の理由が変わる（A2 のゲート 6）。
- **D-4 pin と記録の digest は「revision の入口の file の digest」。** pin の file の版・欄は今のまま（`revision`・`manifestSha256`）。`manifestSha256` の意味を「その revision の入口の file の SHA-256」に広げ、`ContentPin`（公開）の文書を直す（型は変えない）。digest が `<revision>/revision.json` の bytes の SHA-256 と等しい時だけ単位、そうでなければ今の目的 build（SHA-256 の衝突は無いと置くので、1 つの digest は 1 つの形にだけ当たる）。選んだ base の記録の entry に任意の `form`（`"units"`、無ければ目的 build）を足し、単位の entry の `manifestSha256` は索引の digest にする。理由: 目的レビューと A0 の代替構成が求めたとおり、外部の道具（CI・hook）の書式と操作を変えない。欄を分けると、道具が revision の形を知って書き分けることになる。
- **D-5 索引の探し方は Runtime に 1 つ。** 新しい公開の `ContentUnitAcquisition.FindIndexAsync(IReadOnlyList<IContentArtifactSource> sources, string revision, string digest, CancellationToken)` が、source を渡された順に `<revision>/revision.json` を読む。無い・読めない（不在・不通）は次の source、bytes の digest が違えば次の source（目的 build の pin か別の bytes）、digest が合って索引の検証に落ちれば止まって `IndexInvalid`。見つかれば検証済みの索引とその source を返す。どこにも無ければ `NotFound`。理由: digest で照合するので、どの source の bytes でも同じ索引である。digest の違いを次へ進めるのは、目的 build の取得の `DigestMismatch` を次の取得元へ進める規則に揃える（A2 のゲート 10）。
- **D-6 launcher の単位の段。** 取得の操作は 1 つのまま、きっかけ（Manual・PlayEntry・Request）の全てで同じ段を通る。source の列は取得元の設定（`ContentOriginSettings`）と同じ順で、公開の `LocalContentArtifactSource`・`HttpContentArtifactSource` から作る。(a) pin があれば、まず `FindIndexAsync` を pin の revision と digest で呼ぶ。見つかれば単位の段、`NotFound` なら今の目的 build の取得（`ContentAcquisition.AcquireAsync` と pin）、`IndexInvalid` なら取得の失敗。(b) pin が無ければ今の `ContentAcquisition.AcquireAsync` を呼び、`UnitRevision` が返れば、その revision と digest で `FindIndexAsync` を呼んで単位の段へ進む。単位の段は bootstrap の組を `ContentUnitAcquisition.AcquireAsync`（索引の source は見つけた source、選ぶ単位は `{BootstrapUnit}`。祖先は取得が足す）で取り、`Acquired` の時だけ選んだ base の記録に単位の entry を書く。単位の段は launcher の新しい file（`ContentUnitAcquireStep`）に置く（launcher は 800 行で、単位の判断を足すと 2 つの変更理由が混ざる）。合流の key は今のまま（pin の digest が形の区別を含む）。
- **D-7 進捗の集計。** `ContentUnitAcquisition.AcquireAsync` に `IProgress<ContentUnitAcquisitionProgress>?` を受ける overload を足す（既存の口は残す）。`ContentUnitAcquisitionProgress` は単位の名前、組の中の番号と数、その単位の delivered / total、組の delivered / total を持つ。組の total は取得を始める時に installed でない単位の索引の content の bytes の和、組の delivered は終わった単位の和と今の単位の delivered の和。取得元の切り替えで今の単位の delivered が戻ることがある（単調を約束しない）。組が全て installed（total 0）なら報告しなくてよい。launcher の進捗の view（最新の 1 件）は単位の段では組の値を入れ、単位の欄を足す。UI は作らない。
- **D-8 `Incomplete` の意味を直す。** `AcquireAsync` は写しを置いた後の読み直しで選んだ組の一部が欠けていたら `Incomplete` を返す（13 章の `Acquired` の定義どおり）。公開の結果の意味の変更で、今の文書が「まだ保証しないこと」に置いた欠陥の修正。理由: 入口は `Acquired` を見て記録を書き Play に進むので、欠けた組を成功と報告させない（A0 の代替構成の反例 2）。
- **D-9 候補。** (a) Built の候補の列の目的 build は「目的 build の installed」（§2.1。単位の install を除く）だけにする。launcher の installed の一覧も同じ規則にする。(b) pin があれば、digest が pin の revision の目的 build の install の receipt と合えば今の目的 build の候補、cache の索引の写し（`indexes/<set>/<revision>.json`）の SHA-256 と合えば単位の候補で、その 1 つだけを検証し、他へ切り替えない。どちらでもなければ候補なしで「Play を押した時の取得」へ進む。(c) pin が無ければ、目的 build の installed（install の時刻）に選んだ base の記録の単位の entry（選んだ時刻）を加えて新しい順に並べ、最初に検証を通った物を使う。時刻が等しい時は目的 build を先にする（今の記録の entry の比較が厳密な `>` であることに揃える）。単位の候補が検証に落ちたら（bootstrap の単位の追い出しなど）理由を Warning に出し、Play の record に残して次へ進む。(d) cache の索引の写しを列挙して候補を作らない（写しは digest の根拠にならない。digest の出所は pin・記録・head だけ）。(e) 単位の候補で経路が Built + open scenes・Built + local edits なら、`PlayEntryDecision.Decide` の中で、複製・保存・上書きの段と、上書きの段の事実の収集より前に、理由つきで拒む。
- **D-10 起動の key。** 単位の候補は次の key で起動へ渡す: 今の `content:runtimeMode=directory`・`content:buildIdentity=<revision>`・`content:representation`・`content:firstScene` と、新しい `content:unitCacheRoot`（絶対 path）・`content:unitContentSet`・`content:unitRevisionIndexSha256`・`content:unitDiskBudgetBytes`（正の整数）・`content:unitOriginDirectory`（絶対 path）・`content:unitOriginHttp`（http/https の絶対 URI）。cache root・contentSet・digest・予算の 4 つは必須、取得元の 2 つは少なくとも 1 つ必須（供給の無い単位の起動を許さない。bootstrap だけで遊べて残りの要求が失敗する形を成功に見せない。A0 の代替構成の反例 1）。単位の key のどれか 1 つでもあれば単位の設定とし、次は全て `InvalidConfiguration`: 必須の欠け、取得元が 0、値の形の違い、`content:runtimeMode` が `directory` でない（`addressables` を含む）、`content:installedRevisionPath`・`content:manifestSha256`・`content:directoryPath`・上書きの 3 key のどれかとの同時、Player の起動。入口の明示設定の判定（`PlayEntryDecision.ModeKeys` と `ExplicitSettingKeys`）に単位の 6 key を全て足す。bootstrap の組は key で渡さず、起動が索引から導く。理由: 入口と起動で bootstrap の組の導き方を 2 つにしない。取得元は Framework の型（`ContentOrigins.Directory/Http`、`AcceptDeclared`）で表せる値だけにし、host の設定 file を Runtime に読ませない。
- **D-11 起動の単位の経路。** 新しい internal の `ContentUnitStartup`（`Runtime/Bootstrap/`）が 2 つの口を持つ。(1) `Decide`: key の有無と値、Editor の Play か、required の Player か、mode、installed の pair・directory path・上書きの key の有無を受ける純関数で、`None` / `Units`（読んだ設定）/ `Rejected`（理由）を返す（`ContentOverlayStartup.Decide` と同じ形）。`ReadContentDirectoryConfiguration` は上書きの判定の直後、`addressables` の早い return と Player の分岐より前に呼び、`Rejected` を起動の失敗にする。(2) `Install(units, assetManagement)`: 索引の写しを key の digest で読み、bootstrap の組を `InstalledRevisionUnits.Verify` → `ContentDirectorySession.RegisterVerifiedUnits` で登録し、`InstallContentDirectory`、`ContentUnitSupply` の作成と `AttachUnitSupply` までを行い、途中の失敗では session を close してから投げる。`InstallConfiguredContentDirectoryAsync` は単位の設定の時にこの 1 行を呼ぶ。route は今の `WireContentResolution` がそのまま組む。登録の印の 1 行は `from=units bootstrap=<名前の列>` にする。理由: 起動の file は 1494 行で、単位の key の読みと登録を足すと別の変更理由になる。判定と登録を test から同じ口で呼べる（A2 のゲート 4・7）。供給は session の寿命（Play の終わりの停止）に乗る。
- **D-12 文書の分割。** 18 章の「宣言からの Play 経路」の節（約 7 万字、章の約半分）を、Phase B の最初の commit で中身を変えずに新しい章 `35-declared-play-path.md` へ移し、18 章には要約とリンクだけを残す。移す前後の文の集合が一致することを script で確かめて Phase B の実装結果に書く。単位の入口の契約は Phase D の harvest で新しい章に書く。理由: 節は asset の記述という章の主題から外れた入口の手順書で、スライスごとに伸び、読むたびに担当の文脈を大きく使う。移動を機能の commit と分けると、レビューは移動だけかと機能を別々に読める。
- **D-13 移送された小項目。** 「S4-4b-2 から移送した入力」の S4-4b-3 の (4)（`ContentUnitCases.cs` の `ReferenceEquals` を Unity の `==` に）は、本スライスが同じ folder に case を足すので直す。(1) は D-11、(3) は D-8 で受ける。(2) は S4-4b-6 へ移す（§2.5）。
- **D-14 起動の時に読む entry の規約。** 起動が directory から直接読む物（UICommon・SceneResourceMap・初回 Scene）は bootstrap の組にある前提で、無ければ今の `EntryMissing`（理由に単位の名前）で起動の失敗になる（route を組む前の読みは供給を通らない）。この規約は 13 章「単位に分けた revision の供給元」の (a) と同じで、本スライスは起動の検査を足さない。SampleGame の境界で満たすのは S4-4b-5。

### 2.3 このスライスの問いと、進める最低条件

- **このスライスが答える問い:** 単位の revision を、今の Play の入口（Play ボタン・取得の依頼・pin・head）から選び、bootstrap の組だけを取って起動し、残りを Play の途中の要求で足す経路が、製品の code だけで（検証の driver の配線なしに）成り立つか。

**不変条件**（起きてはいけないこと）:

- **N1: 指された revision だけを使う。** 単位の revision を指す入口（pin・記録・読めた版 2 の head）の Play は、その索引の digest の単位だけを登録する。別の revision・別の digest・目的 build の install・単位の 1 つを目的 build と見た install・下位の取得元の head へ黙って切り替えない。単位の候補が検証に落ちて pin の無い Play が次の候補へ進む時は、理由を Warning と Play の record に残す（残れば「黙って」ではない）。崩しうる経路: `PlayEntryCandidates.Select` の新しい順の列（単位の install の混入、A2 のゲート 3）、`IndexedContentOrigin.FindAsync` の revision 指定の照会、`ContentAcquisition` の Target の段の次の取得元への移り、起動の key の組み合わせ、供給の取得元（供給は単位の pin で照合する）。読めない版 2・版 3 の head は今の規則で次の取得元へ進み、N1 の対象ではない。探索の境界: 上の型と launcher・候補・bridge・HTTP の取得元（同じ `ContentOriginHead.Read` を使う）の code を読んだ。
- **N2: 目的 build の経路は変わらない。** 単位を指さない入口の候補・head の読み・pin・記録・起動の key・起動の答えと失敗の理由は base と同じ。pin のある目的 build の取得の前に `FindIndexAsync` が `<revision>/revision.json` を探す照会が増えるのは許す（答えと失敗の理由は変えない）。崩しうる経路: head の読みの版の分岐、revision 指定の照会の版 2 の扱い、pin の digest の読み、`ModeKeys` の追加、`ReadContentDirectoryConfiguration` の分岐の順、`ContentAcquisition` の結果の種類の追加（呼び手の switch の default）。
- **N3: 検証していない単位で起動しない。** 起動は bootstrap の組の全単位を索引の digest と単位の manifest の digest で検証してから native に登録する。組の一部・写しの無い・digest の違う cache では登録しない。崩しうる経路: 入口の候補の検証と起動の検証の間の追い出し（起動が検証し直す）、`AcquireAsync` の `Acquired` の誤り（D-8）、`ContentUnitStartup` が key の digest でなく写しの中身を根拠にする書き方。
- **N4: Player の起動は変わらない。** Player の protected config と起動の fail-closed を弱めない。単位の key のある Player の起動は `InvalidConfiguration` で、黙って無視しない。崩しうる経路: `PlayerContentConfiguration.Resolve`（知らない key を見ない）、`addressables` の早い return（A2 のゲート 4）、Player の分岐の位置。
- **N5: 明示設定を壊さない。** 単位の key のどれかを利用者が明示した Play に入口は介入せず、値を書かない。起動は明示の単位の key を `addressables` の時も黙って捨てない。崩しうる経路: `ModeKeys`・`ExplicitSettingKeys` に足し忘れた key（A2 のゲート 5）、空文字の扱い、`addressables` の早い return。
- **N6: 重ねる経路に黙って載らない。** 単位の候補を選んだ Built + open scenes・Built + local edits は、理由（単位の revision には重ねられない）つきで拒み、目的 build の候補や Source へ移らない。崩しうる経路: 上書きの段と複製の準備と事実の収集が候補を選ぶ前に走る順。

**成立条件**（起きなければならないこと）:

- **P1:** head が版 2 の取得元と pin の無い checkout で取得の操作を走らせると、bootstrap の組だけを取り（組の外の単位の照会と file を開かない）、記録に単位の entry を書き、その後の起動が bootstrap の組を登録して供給を付け、bootstrap の外の単位の要求が供給で足される。
- **P2:** 単位の pin（digest が索引の digest）がある checkout では、head を使わずにその digest の組だけを使う（cache に在れば取得せず、無ければ pin の digest で取る）。
- **P3:** 記録の単位の entry が目的 build の installed より新しい時、取得なしに単位の候補で起動する。古いか等しい時は目的 build を使う。
- **P4:** 取得の進捗が組について集計され、最後の報告で組の delivered が組の total に等しい。
- **P5:** `AcquireAsync` は、写しを置いた後の読み直しで欠けを見たら `Incomplete` を返す。
- **P6:** 18 章の節が新しい章へ文を欠かさず移り、リンク切れが無い。

### 2.4 受け入れ条件

| AC | 内容 | 検証する条件 | 置き場 |
|---|---|---|---|
| AC-1 | head の版 2 の作成と読み: 作った bytes を読むと形が `Units` で、revision・digest・path が戻る。版 1 の読みは base と同じ答え（既存の `ContentOriginHeadTests` が通る）。版 3 は未対応。版 2 で `form` が無い・違う、hash の形が違う、path が相対でないは壊れている | P1、N2 | offline |
| AC-2 | `ContentAcquisition` の調停: 先の取得元の head が読めた版 2 なら `UnitRevision`（その取得元の id と digest）を返し、install せず、下位の取得元の版 1 の head を使わない（失敗経路）。全て版 1 なら base と同じ答え。先の取得元の head が壊れた版 2 なら今の規則で次の取得元へ進む | N1、N2、P1 | offline |
| AC-3 | `IndexedContentOrigin.FindAsync` の revision 指定: head が版 2 で同じ revision でも、答えは head が無い時と同じ（`<revision>/transport.json` の所在で決まる） | N2 | offline |
| AC-4 | `FindIndexAsync`: 先の source に無い・digest の違う bytes なら次の source、digest が合って索引の検証に落ちれば止まって `IndexInvalid`（失敗経路）、どこにも無ければ `NotFound` | N1、P2 | offline |
| AC-5 | 候補: (i) 単位の pin で組が installed なら単位の候補、組が欠ければ候補なしで取得へ（目的 build へ移らない。失敗経路）。(ii) pin なしで記録の単位の entry が目的 build より新しければ単位、古いか等しければ目的 build。(iii) 単位の候補の検証の失敗は Warning と Play の record に残して次へ。(iv) 単位の候補で経路が open scenes / local edits なら理由つきで拒む（失敗経路）。(v) 記録より新しい単位の install（Play の途中の供給が足した単位）は目的 build の候補にならない（失敗経路）。(vi) 今の目的 build の pin の判定は base と同じ | N1、N6、N2、P2、P3 | offline（fake の cache） |
| AC-6 | launcher: (i) pin なしで調停が `UnitRevision` なら同じ操作で bootstrap の組を取り、記録に単位の entry を書く。(ii) 単位の pin なら revision を指定しない照会をせずに pin の digest で取る。(iii) 目的 build の pin なら `FindIndexAsync` が `NotFound` の後に今の取得をする。(iv) 組の取得が `Acquired` でなければ記録を書かない（失敗経路）。(v) 進捗の view が組の値と単位の欄を持つ。(vi) きっかけ Manual・Request でも同じ段を通る | N1、N2、P1、P2、P4 | offline（fake の取得元） |
| AC-7 | 起動の key: 単位の候補の Play の環境変数が D-10 の key を持ち、installed の pair と directory の path を持たない。単位の 6 key のどれかの明示は入口が介入しない | N5、P1 | offline |
| AC-8 | `ContentUnitStartup.Decide`: 単位の key の一部だけ、取得元 0、予算の形の違い、http でない URI、mode が `addressables`、installed の pair・directory path・上書きの key との同時、Player は `Rejected`（失敗経路）。単位の key が無ければ `None` で base と同じ分岐。揃った key は `Units` | N2、N4、N5 | offline |
| AC-9 | `ContentUnitStartup.Install`（fake の native）: bootstrap の組を親 → 子で登録し、install し、供給を付ける。写しの digest が key と違う・組の単位が欠ける時は native の登録の前に失敗する（失敗経路）。供給の作成・付けの失敗では session を close してから投げる（失敗経路） | N3、P1 | offline |
| AC-10 | `ContentUnitAcquisition`: 写しを置いた後に選んだ単位が消えると `Incomplete`。進捗の最後の報告で組の delivered = total、installed の単位は total に入らない | P4、P5 | offline |
| AC-11 | 文書: 18 章の節の文の集合と新しい章の文の集合が一致（script の出力）、`docs-audit` が通る | P6 | 機械検査 |
| AC-P1 | Play の検証（合成 fixture、§5）: 版 2 の head を置いた取得元から、製品の launcher（きっかけ PlayEntry）が bootstrap の組だけを取り（組の外の単位の照会と open が 0、取得の後の cache の読み口で組の外が無い）、製品の候補の判定と bridge が書いた key の値で、製品の `ContentUnitStartup`（`Decide` と `Install`）と route を通した Play が bootstrap の組を登録し、bootstrap の外の単位の Scene と asset の要求が供給で足されて読める（供給の組の記録が 1 件以上） | P1、N1、N3 | Play（`[Explicit]`） |
| AC-P2 | Play の検証: 単位の pin で同じ取得を通すと revision を指定しない照会が 0 件で pin の digest の組を使い、2 回目の候補の判定は取得の呼び出しなしに単位の候補を返す | P2 | Play（`[Explicit]`） |

### 2.5 スライス分割の判断（A1 の終わり）

- 契機: 独立した変更理由の混在（入口・起動の配線と、先読みの policy・並列の取得の実測）。
- 判断: **分ける。** program の行の「要求の時点の先読みの policy と入口」と「S4-4b-2 から移送した入力」の (2)（別の単位の並列の取得と追加の待ちの短縮を要求の待ちの実測で決める）を、新しい行 **S4-4b-6**（S4-4b-5 の Phase D の後）へ移す。理由: どの単位をいつ先に取るか、並列が効くかは、単位の大きさと要求の列に依る。合成 fixture の単位は小さく、測った数値で policy を決めると実データで外れる。SampleGame の単位（S4-4b-5）ができてから同じ入口に policy を載せる方が、作り直しが無い。提供する機能・保証・優先順は変えない移し替えなので主担当が決め、program の行を同じ変更で直した。
- 分けない物: 入口（pin・記録・head・候補・launcher）と起動の配線は、片方だけでは製品の経路が閉じない（入口が key を書いても起動が読まなければ遊べない）ので 1 つの問いに置く。D-12 の文書の移動は同じ入口の文書の整理で、harvest の置き場を決めるので本スライスに置く（移動だけの commit に分ける）。

### 2.6 ここでは答えない問いと所有する後続

- 先読みの policy と入口、別の単位の並列の取得、追加の待ちの短縮: **S4-4b-6**（新設。§2.5）。
- 単位の revision への上書きと開いている Scene の複製: **S4-4b-4**（Built + open scenes の受領を足す）。
- SampleGame の単位の宣言、単位の build・publish・head を書く製品の入口（menu）、起動の時に読む entry を bootstrap の組に置くこと（D-14）、SampleGame の Play ボタンから単位で遊ぶ通しの確認: **S4-4b-5**。本スライスは合成 fixture で入口と起動を通し、`AbstractApplicationInitializer` の呼び出しの箇所と実際の Play ボタンの UI は offline の test と構造レビューで閉じる（§5 の「検証で閉じない範囲」）。
- HTTP の取得元から単位と版 2 の head を取る実測: **S4-3b-2**。
- Player で単位の revision を起動すること: **S4-5**（Player の要求時解決は program §10 の U10）。
- 単位の取得の途中の domain reload: **S4-4d**。
- 単位の cache の保持・修理: **S4-3c-2**。
- Play の途中の供給の組ごとの log と観測の UI: **S5**。

### 2.7 判定定義と停止規則

- GO: §2.3 の不変条件 N1〜N6 に反する観測が無く、成立条件 P1〜P6 を AC-1〜AC-11・AC-P1・AC-P2 と全 EditMode 回帰（§5）で満たす。
- NO-GO: どれかの AC の不成立、必須の record の欄の欠け、上限つきの待ちの上限への到達。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。

### 2.8 後段から逆算した接続面

- S4-4b-4 は、単位の候補の拒否（D-9 の (e)）の位置で上書きの段に単位の base を渡す。拒否は `Decide` の 1 か所の判定にしておく。
- S4-4b-5 は、単位の publish の後に版 2 の head を書く製品の入口を足し、SampleGame の Play ボタンから通しで確かめる。本スライスの head の書き手（`ContentOriginHeadWriter.WriteUnits`）をそのまま呼べる形にする。
- S4-4b-6 は、`ContentUnitStartup.Install` が供給を付けた後に先読みを始める口を足す。供給の参照は session が持ち、本スライスは口を作らない。

### 2.9 owner の裁定を待つ項目と、決定済みの項目

- 未決事項: なし。
- 決定済み（担当）: D-1〜D-14、risk を `high` に上げたこと、S4-4b-6 の新設と移し替え（§2.5）、A2 の採否（§5.1）。

### 2.10 本文へ転記した実装制約

- 依存は Game → Framework の一方向。`SampleGame.DependOnAll.Editor` は Runtime の internal を見ない（`InternalsVisibleTo` に無い）。入口は公開の `ContentRevisionIndex`・`ContentUnitAcquisition`・`ContentCacheStore`・`ContentAcquisition`・artifact source だけを使い、登録と供給は Runtime の起動が持つ。asmdef の参照を足さない（test の置き場は §5 のとおり 2 つに分ける）。
- 新規・編集する Unity 側の `.cs` は先頭に `#nullable enable`。`record` を使わない。破棄されうる `UnityEngine.Object` は `== null` / `!= null` で判定する。
- テストで `Task.Delay` / `Thread.Sleep` を使わない。
- path は `tools/path-budget.json` の予算に従う（新しい file の path の長さを contract-audit の検査 9 で確かめる）。
- 公開 API のログの抽象は `ILogger<T>`（Runtime の新しい型は今の `Debug.Log` の 1 行の形に揃え、`ZLogger*` を公開面に出さない）。

## 3. 責務マップ

| file | 責務 | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 現在行数 → 予想 |
|---|---|---|---|---|---|---|---|
| `OneStarMaker/Scripts/Runtime/BuildContent/Distribution/ContentOriginHead.cs` | head の形（版 1・2）の作成と読み | head の形 | static | manifest・索引の検証 | 版 2 の作成（`CreateUnits`）、`ContentOriginHeadRead.Form`、`ContentOriginHeadFile.form`、`ContentRevisionForm` | offline | 219 → 約 290 |
| `.../Distribution/ContentOrigin.cs` | 取得元の entry | 形 | 値 | なし | `ContentOriginEntry.Form` | offline | 既存 → +15 |
| `.../Distribution/IndexedContentOrigin.cs` | head と revision の所在の照会 | 版 2 の照会 | 取得元の寿命 | head | なし（内部） | offline | 252 → 約 270 |
| `.../Distribution/ContentAcquisition.cs`・`ContentAcquisitionTypes.cs` | 調停と結果 | `UnitRevision` の結果 | 1 回の取得 | 取得元 | `ContentAcquisitionState.UnitRevision`、結果の索引の digest | offline | 356・172 → 約 380・190 |
| `.../Distribution/ContentUnitAcquisition.cs` | 単位の組の取得と索引の探し方 | `Incomplete` の修正、進捗、`FindIndexAsync` | 1 回の取得 | 取得 | 進捗の overload、`ContentUnitAcquisitionProgress`、`FindIndexAsync` と結果 | offline | 346 → 約 450 |
| `.../Distribution/ContentAcquisitionTypes.cs` の `ContentPin` | pin の値 | digest の意味の文書 | 値 | なし | 文書だけ | — | — |
| `OneStarMaker/Scripts/Runtime/Bootstrap/ContentUnitStartup.cs`（新） | 単位の起動の key の判定（純関数）と bootstrap の組の検証・登録・供給の付け方 | 単位の起動の契約 | 起動の 1 回 | Distribution、`ContentDirectorySession`、`AssetManagement` | internal | offline（fake の native） | 0 → 約 220 |
| `.../Bootstrap/AbstractApplicationInitializer.cs` | 起動の順 | 判定と登録の呼び出し | App | 上 | なし | 構造レビューと AC-8・AC-9 | 1494 → 約 1515（500 行の警報は既存。単位の判断は新しい file に置き、呼び出しだけを足すので非分割） |
| `OneStarMaker/Scripts/Editor/Build/Content/ContentOriginHeadWriter.cs` | head の書き手 | 版 2 を書く（`WriteUnits(ContentUnitPublishResult)`） | 呼び出し | `ContentOriginHead` | public static | Editor test | 193 → 約 235 |
| `SampleGame/DependOnAll/Editor/Build/ContentPinFile.cs` | pin の file の読み | digest の意味の文書（読みは変えない） | 呼び出しごと | なし | internal | 既存 test | 210 → 約 212 |
| `.../ContentBaseSelection.cs` | 選んだ base の記録 | `form` の欄 | file | なし | internal | SampleGame test | 135 → 約 150 |
| `.../ContentUnitAcquireStep.cs`（新） | launcher の単位の段（source の列、索引の探し、組の取得、記録、進捗の写し） | 単位の取得の判断 | 1 回の操作 | 公開の Distribution | internal | SampleGame test（fake の取得元） | 0 → 約 170 |
| `.../ContentAcquireLauncher.cs` | 取得の操作 | 単位の段への分岐、installed の一覧の規則 | 操作 | 上 | internal | 既存 test | 800 → 約 840（非分割。分岐と結果の写しだけで、単位の判断は新しい file） |
| `.../PlayEntryCandidates.cs` | Play の候補 | 単位の候補、単位の install の除外 | 判定の 1 回 | 公開の Distribution | internal | SampleGame test | 241 → 約 310 |
| `.../ContentDeliveryPlayBridge.cs`・`PurposeLaunchSettings.cs` | 起動の key | 単位の key | 1 回の Play | なし | internal | SampleGame test | 234・137 → 約 265・155 |
| `.../PlayEntryDecision.cs` | 入口の規則 | `ModeKeys`・`ExplicitSettingKeys`、重ねる経路の拒否 | static | なし | internal | 既存 test | 468 → 約 490 |
| `.../PlayEntryTransaction.cs` | 入口の順 | 単位の候補を判定へ渡す | 1 回の Play | 上 | internal | 既存 test | 445 → 約 460 |
| `.../PlayEntryRecord.cs` | Play の record | 単位の欄（形・digest・出所・bootstrap の組・飛ばした単位の候補の理由） | 1 回の Play | なし | internal | 既存 test | 521 → 約 545（警報は既存。宣言的な DTO で非分割） |
| `unity/Assets/Docs/Architecture/35-declared-play-path.md`（新）と 18 章 | Play の入口の文書 | D-12 | 文書 | なし | 文書 | docs-audit | 18 章 685 → 約 600、新 約 90 |
| test（OneStarMaker）: `Tests/BuildContent/Distribution/`（AC-1〜AC-4・AC-10）、`Tests/Editor/Build/Units/`（AC-9）、起動の判定の test（AC-8。B が置き場を決める）、`Tests/Editor/Build/ContentOriginHeadWriterTests.cs`、`Tests/Editor/ContentUnits/`（Play の検証の Build・Start と D-13） | AC の検証 | — | — | — | — | — | — |
| test（SampleGame）: `SampleGame/Tests/Editor/Build/`（AC-5〜AC-7 と Play の検証の Head・Pin） | AC の検証 | — | — | — | — | — | — |

## 4. 実装計画

- 順序: (0) D-12 の文書の移動だけの commit。(1) head の版 2・entry の形・調停の `UnitRevision`・`IndexedContentOrigin`（D-2・D-3）と offline の test。(2) `ContentUnitAcquisition` の `Incomplete`・進捗・`FindIndexAsync`（D-5・D-7・D-8）と test。(3) 起動の単位の経路（D-10・D-11）と test。(4) head の書き手（`WriteUnits`）。(5) 記録・launcher の単位の段・候補・bridge・入口（D-4・D-6・D-9・D-10）と test。(6) Play の検証の case と driver（§5）と D-13。(7) 機械検査と T1。
- Phase B は開始の時の `develop` に base を取り直す。
- Phase B から Phase A へ差し戻す条件: 凍結した条件を満たすために、計画外の公開 API（§3 の公開面の欄の外）、asmdef の参照、状態、所有者・寿命の変更が要る時。`ContentAcquisition` の調停に `UnitRevision` を足すと取得元の順・信頼の規則の答えが変わる時。起動の単位の判定を上書きの判定の直後に置けない時。上書きの段の事実の収集が `Decide` より前に走り、D-9 の (e) を判定の中に置けない時。
- 対象外を維持する方法: Player の起動の分岐（単位の key の拒否だけを足す）、上書きの段、SampleGame の宣言と content、HTTP の取得元の code、供給（`ContentUnitSupply`）の中身は変えない。program §8 の行の移し替え（§2.5）は本書の A3 の統合案の commit で program に書いた。

## 5. テストとレビュー計画

- 単体テスト: AC-1〜AC-10 を §3 の test の置き場に置く。Unity の content build を使わない。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.BuildContent`、`OneStarMaker.Tests.Editor.Build.Units`、`OneStarMaker.Tests.Editor.Build.ContentOriginHeadWriterTests`、起動の判定の test の class（B が実在の名前で §6 に書く）、`SampleGame.Tests.Editor.Build`（C が根拠付きで変えてよい。受け入れ条件の追加ではない）。
- 判定必須テスト（GO 候補 head）: (1) 全 EditMode 回帰（`pwsh tools/run-tests.ps1`。合格は XML の failed 0 と root result `Passed`。`-nographics` の VFX テストの Inconclusive は既知で、XML の root result で読む）。(2) Play の検証の `[Explicit]` の case（下の Build・Head・Start・Pin）。
- 全 EditMode 回帰の適用除外: なし。
- 統合・Unity テスト: Play の検証（下）。
- 操作・実行時・目視条件の検証経路:
  - 担当: 動作確認は B の出口。判定 C は判定 C の担当か、判定 C 用に新しく開いた実行担当。
  - 環境・初期状態: S4-4b-2 と同じ。1 つの検証用 worktree（[Harness README](../../tools/Harness/README.md)「実機の検証の scenario」の基盤）、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64、Enter Play Mode は Domain Reload 無効、`-nographics` の batch。driver は `tools/s44b3-content-unit-entry.ps1`（基盤の上の case の列）。合成 fixture は S4-4b-1 の `Tests/Editor/ContentUnits/Fixture/` をそのまま使う（単位の木は `common` → `boot` → `group` → `u1`、`boot` → `u2`。bootstrap は `boot`）。
  - case の置き場: Build と Start は `OneStarMaker/Tests/Editor/ContentUnits/`（fixture と単位の起動の internal が見える）、Head と Pin は `SampleGame/Tests/Editor/Build/`（入口の internal が見える）。2 つの置き場は record の file（path と値）だけでつなぎ、asmdef の参照を足さない。
  - 操作（それぞれ別の Unity process。driver が順に呼ぶ）:
    1. Build（OneStarMaker）: S4-4b-1 と同じ製品の経路で単位に分けて build し、取得元 `o` へ publish し、`ContentOriginHeadWriter.WriteUnits` で版 2 の head を書く。索引の digest・単位の identity と manifest の digest・head の bytes の sha256・取得元の root を record に書く。
    2. 遮断: S4-4b-2 と同じ固定 patch で fixture の payload の source を消す（以後の case は全て遮断した状態）。
    3. Head（SampleGame、pin なし、cache root A は空）: Build の record から取得元 `o` の root を読み、照会と open を記録する取得元の包み（revision の有無ごとの照会の件数と、開いた相対 path の列）と cache root A を設定して、製品の launcher をきっかけ PlayEntry で 1 回走らせ、結果の種類・記録の file の entry・進捗の列・照会と open の列・取得の後の cache の読み口（`Inspect`）の答えを record に書く。続けて製品の候補の判定と bridge の key の作成を同じ設定で呼び、得た key と値を record に書く。
    4. Start（OneStarMaker、cache root A）: 遮断の確認を record に書いた後、test の中で Play に入り、Head の record の key の値を `AppConfig` にして製品の `ContentUnitStartup.Decide` と `ContentUnitStartup.Install` を通し、route を組み、`SceneU2` と `TexU1` を loader で要求する。Play の前の cache の読み口（bootstrap の組の外が無いこと）・登録の列（起動の時と各要求の後）・供給の組の記録・要求ごとの候補の digest と由来・session の層の列を record に書き、明示 close で終える。
    5. Pin（SampleGame、cache root B は空）: pin の file に `revision` と索引の digest の entry を置いて 3 と同じ launcher の呼び出しを走らせ、照会の件数（revision を指定しない照会）・open の列・記録の entry を record に書き、続けて候補の判定を 2 回呼び、2 回目に launcher の取得の呼び出しが無いことを record に書く。
  - 観測と合否: 構造・値の検査だけ（画像は使わない）。合否は AC-P1・AC-P2 と下の照合の方式。
  - record の値の出所: 製品の状態の観測（launcher の結果と記録の file、候補の判定の答え、bridge の key、session の層の列、供給の組の記録、cache の読み口）か、test の取得元の包みが見た事実だけを合否の材料にし、test が自分の意図を書き写した値を使わない。
  - 陽性の対照: Head の open の列に bootstrap の組の単位の file が在ること、Start の起動の時の native の登録の一覧の件数が bootstrap の組の単位の数（この fixture では `common`・`boot` の 2。判定 C は Build の record の索引から独立に導く）で、要求の後に 5 になること、Pin の照会の件数のうち revision を指定した照会が 1 件以上あること、Play の窓の始めと終わりの印の行の捕捉。
  - 判定できない形を残さない: 必須の欄が無い・null・型が違う record、上限つきの待ちの上限に達した record は、その欄を使う条件の NO-GO とする。test は途中で失敗しても、それまでの record を Play を出る前に書き出す。Unity の終了の stall は [Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) の規則で扱う。
  - 保存する証拠と受け渡し: run ごとの外部 root の record（JSON）、`run-tests.ps1` の XML と Unity の log。判定 C は evidence bundle（Artifact Storage）で受け、C' の blind bundle に同じ生の record を入れる。
  - **検証で閉じない範囲:** `AbstractApplicationInitializer` の単位の分岐の呼び出しの箇所（Start は同じ `ContentUnitStartup` の口を test から呼ぶ）、起動の時に読む entry を bootstrap の組から読む形（D-14。合成 fixture は UICommon と SceneResourceMap を持たない）、実際の Play ボタンの UI（`ExitingEditMode` の取り消しと入り直し）は、AC-7〜AC-9 の offline の test と構造レビューで閉じる。SampleGame の Play ボタンから単位で遊ぶ通しは S4-4b-5 が最初に確かめる（SampleGame の content が単位に分かれるのは S4-4b-5 から）。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: 新しい操作経路は Head・Pin の case の launcher の呼び方（batch の test から launcher の操作を走らせて結果を待つ）だけ。launcher の worker は thread pool で走り、結果は Editor の update で拾う形なので、batch の test の中で待てるかは未確認。初回確認は Phase B の動作確認（B の session が Head の case を 1 回走らせる）。成り立たなければ、launcher の操作の本体（取得と記録を行う関数）を同じ置き場の test から直接呼ぶ形に変える（製品の code の経路は同じで、きっかけの受付だけを通さない）。この変更は B 適応として実装結果に書く。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし（Player・人間の観察を使わない）。
- 判定 C の照合 script の方式: **判定 C の offline 実行。** 判定 C の担当が、record（Build・Head・Start・Pin の JSON）を読み、§2.4 の受け入れ条件と下の導出の規則で期待を導いて照合する script を自分で書き、record の複製に対して資格情報・通信の無い環境で実行する。
  - 導出の規則（人間が読む規則。期待値の file は作らない）: (0) 全ての record の索引の digest が Build の record と同じ。Start の遮断の確認が真。(1) Build の索引から bootstrap の組 B = `WithAncestors({bootstrap})` を導く。Head の open の列に B の外の単位の file が 0 件、B の各単位の file が在り、取得の後の cache の読み口で B の外の単位が無い。Head の結果は単位の取得の `Acquired`、記録の entry は `form` が `units` で digest が索引の digest。(2) Head の key に `content:unitRevisionIndexSha256` = 索引の digest、`content:installedRevisionPath`・`content:manifestSha256`・`content:directoryPath` が無い。(3) Start の Play の前の cache の読み口で B の外が無く、起動の時の登録の列が B の単位を親 → 子の順で持つ。`SceneU2` と `TexU1` の要求の後、登録の列に `u2`・`group`・`u1` が加わり、各要求の候補の由来がその単位の identity、供給の組の記録が 1 件以上。(4) Pin の revision を指定しない照会が 0 件、記録の entry の digest が索引の digest、2 回目の候補の判定は取得の呼び出しなしに単位の候補。
  - 合成の場合（照合の試行に使う。A3 で固定する）: C-1 全て期待どおり（GO）。C-2 Head の open の列に `u1` の file（NO-GO、AC-P1）。C-3 Head の key に `content:manifestSha256` がある（NO-GO、AC-P1・N1）。C-4 Start の起動の時の登録に `u2` がある（NO-GO、AC-P1）。C-5 Pin の revision を指定しない照会が 1 件（NO-GO、AC-P2）。C-6 Start の record の供給の組の記録の欄が欠ける（NO-GO、判定できない形）。C-7 Start の Play の前の cache の読み口に `u2` がある（NO-GO、AC-P1）。
- 機械検査: `pwsh tools/contract-audit.ps1`（path の予算の検査 9 を含む）、`pwsh tools/docs-audit.ps1`。
- A0/A1 主担当・モデル・ベンダー: Phase A の主担当（Anthropic の session）。
- 独立レビュー・証拠の監査の担当・モデル・ベンダー: OpenAI（Codex CLI）を優先し、使えなければ Phase A〜C に関与していない Anthropic の新しい session とし `独立性制約あり` と記録する（2026-12-05 以降、xAI の経路は使えない）。
- 独立性の推奨（別系列）を満たせない場合の記録: A2 は Anthropic の、起草と会話を共有しない別の担当で行った（§5.1）。OpenAI は独立レビュー・証拠の監査に回すので、A2 の独立性は「同じ系列の別の担当」に留まる（`独立性制約あり`、共通の盲点がありうる）。

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビュー（2026-12-05。全て Anthropic の、起草と会話を共有しない別の担当。起草と同じ系列なので `独立性制約あり`。互いの指摘は渡していない）:
  - **目的レビュー:** 入力は A1 終了時点の §1 の目的・利用者の 2 欄の原文だけ（sha256 `b47ff4e95be9724141c81a01b011e444e17367a35b11edb08c1916297b3334db`）。問いは「何を保証すべきか」「何を作らないべきか」の 2 つ。
  - **A0 だけからの代替構成（high risk）:** 目的レビューの回答を記録した後に同じ担当へ渡した。入力は固定 base `ab395dd6480b` の clean な detached checkout と、目的・利用者、現況の表の第 1・2 列、program の S4-4b-3 の行、移送された入力 3 項だけの抜き出し（sha256 `d80357d8f3bbc00d6f1a524c06fcc66424a274bb1972e4ff2318cd5e9137f99a`）。初稿は読ませていない。やり直しが要る時の目的レビューの担当は、未関与の別の担当を使う。
  - **アーキテクチャゲート:** 入力は同じ固定 base の clean な detached checkout と、本書 A1 初稿の固定 copy（sha256 `35c641e9cfde89f0f1ac61554e2dc83a985817a023939cd6c242ede5ac8ad89f`）。計画の対象は実装済みと仮定する枠を指示した。指摘 11 件（blocker 3、major 5、minor 3）。不変条件 N3・N6 は破れず、N1・N5 に順序つきの破れ、N2・N4 に条件つきの破れを示した。
- A3 統合担当: Phase A の主担当。採否:

| 出所・# | 指摘（要約） | 採否 | 反映 |
|---|---|---|---|
| 目的（保証） | 4 つの入口で利用者が足す項目 0。外部の道具の pin・依頼の書式は今のままで通る | 採用（初稿は pin に新しい欄を足していた） | D-4 を「revision の入口の file の digest」に替え、pin の書式を変えない。U2 の行、AC-4 |
| 目的（保証） | Play の前の取得は bootstrap の組だけで、他の単位は通信の記録にも出ない。残りは要求の時点で同じ revision | 採用（初稿に在る） | P1、AC-P1 に取得の後と Play の前の cache の読み口を足した |
| 目的（保証） | 選ぶ規則・拒否・記録が同じ形 | 一部採用 | 選ぶ規則と記録は同じ形（記録は `form` を足すだけ）。重ねる経路（open scenes・local edits）の単位の候補の拒否は単位だけの理由になる。単位の base への重ね方が未実装の間の拒否で、S4-4b-4 が受けて消す（黙って目的 build へ移るより明示の拒否の方が N1 を守る） |
| 目的（保証） | 途中の取得の失敗は revision と単位が分かる形で観測でき、別の revision へ移らない | 採用（S4-4b-2 の契約） | 供給の失敗の形（`CandidatePreparationFailed`、理由に単位）は S4-4b-2 のままで、本スライスは変えない。D-10 で供給の取得元を key に限り、供給は単位の pin で照合する |
| 目的（作らない） | 単位の有無の指定、単位の一覧・bootstrap の組を pin や依頼に書かせる、単位専用の入口、単位ごとの revision の選択、Play の前に全単位を取る設定、途中の失敗で別の revision へ移る仕組み、供給の作り直し、進捗の UI | 採用 | 初稿の pin の新しい欄を撤回（D-4）。bootstrap の組は起動が索引から導く（D-10）。進捗は今の launcher の view に集計を入れるだけで UI を作らない（D-7）。先読みの設定は作らない（S4-4b-6 も「全単位を取る」任意設定ではなく policy を実測で決める行） |
| 代替 A-1 | pin の欄は 1 本で、意味を revision の入口の file の digest に広げる | 採用 | D-4、D-6 の (a)、D-9 の (b) |
| 代替 A-2 | head の版 2 は版 1 に `form` を足し、path は revision の directory | 採用 | D-2（初稿の `revisionIndexSha256` の欄と file の path を撤回） |
| 代替 A-3 | 記録に `form` | 採用 | D-4 |
| 代替 A-4 | Runtime の `AcquireBootstrapAsync` が pin か head で索引を探して取る | 一部採用 | 索引の探し方は Runtime の `FindIndexAsync` に置く（D-5）。head の調停は `ContentAcquisition` の 1 か所に残し（D-3）、組の取得は既存の `AcquireAsync` を使う。1 つの口に head の調停を写すと規則が 2 つになる |
| 代替 A-5 | 取得元は初期化の protected の hook で host が作る | 不採用 | 取得元の順と信頼は host の入口が key を書く時に決まる（launcher の設定と同じ値）。hook にすると SampleGame の runtime が Editor の設定を読み直す code が要り、同じ値の出所が 2 つになる。Framework の型で表せる値の key に限る（D-10） |
| 代替 A-6 | 取得元が空なら起動を失敗にする | 採用 | D-10（取得元は少なくとも 1 つ必須）、AC-8 |
| 代替 A-7 | Play の途中の供給の組ごとの log | 不採用（移送） | 供給の中身を変えない範囲（§4）の外。観測は S5 へ（§2.6） |
| 代替 反例 1〜3 | 供給なしで通る、`Acquired` のまま欠ける、cache が揃っていて通信なしで通る・入口 1 つだけで試す | 採用 | 反例 1: D-10・AC-P1 の供給の組の記録。反例 2: D-8。反例 3: AC-P1 の Play の前の cache の読み口、Head・Pin の 2 つの入口と AC-6 の (vi) |
| ゲート 1（blocker） | Play の case の置き場から製品の入口を呼べない | 採用 | §5 の case の置き場を 2 つに分け、record の file でつなぐ |
| ゲート 2（blocker） | 「`.origin/` の open が 0」は GO でも満たせない | 採用 | AC-P2 と合成 C-5 を「revision を指定しない照会が 0 件」に替えた |
| ゲート 3（blocker） | 単位の install が目的 build の候補に数えられる | 採用 | §2.1 の「目的 build の installed」、D-9 の (a)、AC-5 の (v) |
| ゲート 4（major） | `addressables` の早い return が単位の key を捨てる。判定が private で offline にならない | 採用 | D-11 の `Decide`（純関数、上書きの判定の直後）、D-10 の排他に mode を足した |
| ゲート 5（major） | 任意の単位の key が明示設定に数えられない | 採用 | D-10（6 key 全てを明示設定に、1 つでもあれば単位の設定として検査） |
| ゲート 6（major） | revision 指定の照会で版 2 の entry を返すと意味が二重になる。索引の取得口が未定 | 採用 | D-3（revision 指定では版 2 を使わない）、AC-3 を「答えは head が無い時と同じ」に替えた。索引は D-5・D-6 の source の列から読む |
| ゲート 7（major） | 供給の付け方が initializer の private に入り、test が同じ口を呼べない。attach の失敗で session が残る | 採用 | D-11 の `Install`（登録・install・付け・失敗時の close）、AC-9 |
| ゲート 8（major） | 起動の時に読む entry が bootstrap の組に無いと起動で `EntryMissing` | 採用 | D-14、§5 の「検証で閉じない範囲」、S4-4b-5 への送り（§2.6） |
| ゲート 9（minor） | D-2 の理由が事実と違う。N1 の範囲が曖昧 | 採用 | D-2 の理由を直し、N1 を「読めた版 2」に限った。AC-2 に壊れた版 2 の場合を足した |
| ゲート 10（minor） | AC-5(ii) の時刻が等しい時、AC-6(iii) の digest の違いの扱い、N1 の「黙って」、P4 の total 0 | 採用 | D-9 の (c)（等しければ目的 build）、D-5（digest の違いは次へ、形の壊れは停止）、N1（Warning と record に残す）、D-7（total 0 は報告しなくてよい） |
| ゲート 11（minor） | HTTP の取得元の head の読みの未確認は閉じられる | 採用 | N1 の探索の境界 |

- 目的・利用者の 2 欄は変えていない（目的レビューのやり直しは要らない）。
- 影響する A2 観点の再レビュー: 行わない。変更はゲートと代替構成の担当自身の修正案を採った物で、初稿の構成（入口・起動・head の調停の位置・責務の置き場）は変えていない。pin の読み（D-4）と索引の探し方（D-5）は新しい判断なので、外部計画レビューの 1 巡目（全体を読む）が見る。

### 5.2 外部計画レビューの採否

未着手

### 5.3 照合の試行（phase-a.md。凍結の直前）

未着手

## 6. Phase B 実装結果

未着手

### 動作確認

未着手

## 7. Phase C

未着手

## 8. Phase C'

未着手

## 9. Phase D

未着手
