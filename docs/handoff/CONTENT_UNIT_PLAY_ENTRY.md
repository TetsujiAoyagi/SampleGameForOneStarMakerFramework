# 単位に分けた revision を、Play の入口と起動で使う — S4-4b-3

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。空欄を保存済み・引渡し済みと扱わない。

- type: `slice`（[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4b-3。分け方の判断は §2.5）
- status: `D`（判定 C GO・C' PASS（`49b4664b`）。Phase D の Evidence の確認と突合、移送と harvest は §9 に済んだ。次は進行役が本書の削除・push・merge）
- branch: `claude/content-unit-play-entry`（`develop` の `ab395dd6` から切った。PR の base は `develop`）
- implementation base commit: `ab395dd6`（`develop`、2026-12-05。S4-4b-2 の merge（PR #240）と workflow V2（PR #241・#242）の後）。Phase B は開始の時の `develop` に base を取り直す（§4）
- implementation head commit: `49b4664b`
- A3 凍結記録: owner（root）が 2026-12-05 に revision 3.4 で凍結した（根拠: 再確認の外部計画レビューの反映の後に凍結するよう owner が会話で指示した。対象の本文は commit `8e73682f` の本書。凍結の記録だけを足したこの commit で Phase A を終える）。経緯: revision 3.2 を一度凍結した（commit `d1e35d9a`）後、owner の追加のコメントで 3.3 として再開し、再確認のレビューを 3.4 で反映した
- risk: `high`（program の行は `normal`。A1 が上げた。公開の型と意味を変える（取得元の head の版 2、`ContentOriginEntry` と取得の結果の種類、pin の digest の読み、`ContentUnitAcquisition` の `Incomplete` の意味と進捗と索引の探し方）、起動の設定の契約（新しい key と排他）を足す、起動の登録の経路を足す）
- owner: root（依頼者）
- created: 2026-12-05
- expires: 2027-01-31、または Phase D で harvest・削除した時点
- harvest to: 新しい章 `unity/Assets/Docs/Architecture/35-declared-play-path.md`（18 章の「宣言からの Play 経路」の節を Phase B の最初の commit で移した先。§2.2 の D-12）の単位の入口の箇条、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「DIST transport と disk cache の境界」「単位の索引と取得」「単位に分けた revision の登録」「まだ保証しないこと」、[04 章](../../unity/Assets/Docs/Architecture/04-app-startup.md) §4.7（起動の設定の key）、[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4b-3・後続の行と「S4-4b-3 から移送した入力」、[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（入口から起動までを製品の経路で通した実測）
- Phase A snapshot の取得案内・状態: 不要（A3 凍結 script・機械向けの期待値 file は無い。合成の場合と期待の答え、誤った実装の patch の検査の M-1〜M-10 は本文 §5 にあり、判定 C の照合 script と patch は判定 C が凍結版の本文から書く）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: ローカル固定済み（未昇格）。判定 C の実行担当の生の証拠の bundle と、判断担当の照合 script と出力の bundle の 2 つ（task `s4-4b-3-content-unit-play-entry`）。取得案内は main checkout の git 管理外の取得案内の置き場
- C' blind bundle の取得案内・状態: ローカル固定済み（未昇格）。証拠の監査 1 巡目の blind bundle（172 file。規則の写し、凍結版の本書、所見を含まない Phase B の結果、完全 diff、判定 C の実行担当の生の証拠の bundle の全 file。head の tree は bundle に入れず commit `49b4664b` から作った）。取得案内は main checkout の git 管理外の取得案内の置き場にあり、進行役が別 process の `fetch` で取得と閲覧を確かめた（2026-12-06）。独立レビューの blind 入力は固定していない（scratchpad の packet を Codex に渡した）
- 引継ぎ票:
  - 次の Phase・役割: 進行役（本書の削除・push・PR 本文の Phase D の要約・merge・後始末）。harvest は §9「決定記録と harvest」に済んだ（下の 1〜3 は記録として残す）。Phase D の保存・引渡し確認と突合は §9 に済んでいる。マージの判断は owner が済ませた（「事前の外部レビューで成立後はPhaseDすすめてよい」「PhaseDに進めて、問題なければマージして後始末して」、2026-12-06）。
  - 次の作業:
    1. **移送:** 後続の入力を program（`docs/handoff/PLAY_CONTENT_RESOLUTION_PROGRAM.md`）の「S4-4b-3 から移送した入力」へ理由つきで書く。対象: §7 の F-1・F-2、DR-1 の後続の入力（外部レビューの助言どおり「既存の二重障害の時の所有・再試行の契約」と「新しい経路の一次例外の保持」を分けて書く）、§8 の IR-F1・CP-F1〜CP-F5、§2.6 の後続の入力。今回の GO は合成 fixture での Framework の起動・供給と host の offline の接続についてで、実際の Play ボタン → 製品の initializer → UICommon / SceneResourceMap の通しは証明していない（S4-4b-5 へ引き継ぐ）ことも、後続の行に書く。§2.11 の公開面の欠けと S4-4b-7 → S4-4b-5 → S4-4b-6 の順を保つ。
    2. **harvest:** §0 の harvest to のとおり、恒久的に残す知見だけを公開文書へ移す（[ドキュメント方針](../../.agents/skills/osm-workflow/references/docs-policy.md) を先に全文読む）。35 章の単位の入口の箇条、13 章「DIST transport と disk cache の境界」「単位の索引と取得」「単位に分けた revision の登録」「まだ保証しないこと」、04 章 §4.7（起動の設定の key）、program §8 の S4-4b-3（完了に）・後続の行、`docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`（入口から起動までを製品の経路で通した実測と、測り直しの driver `tools/s44b3-content-unit-entry.ps1` の起動）。凍結済みの契約を緩める読みを残さない。code の comment が本書を指していれば、harvest 先を指すように直してよい（comment だけ。製品の振る舞いを変えない）。
    3. `pwsh tools/docs-audit.ps1`（errors 0）と `pwsh tools/contract-audit.ps1` を通し、§9 の「決定記録と harvest」に何をどこへ移したかを書いて commit する。本書の削除・push・merge はしない（進行役が行う）。
  - 読む範囲: 本書の全節。harvest 先の文書は該当の節を全文。
  - 引き継ぐ commit: この票を含む commit（SHA は起動指示で渡す）。implementation head は `49b4664b` で、そこから引き継ぐ commit までの差は本書だけ。harvest の commit は `docs/` と `unity/Assets/Docs/` の文書と code の comment だけを変え、製品の振る舞い・テスト・asmdef を変えない。
  - 必要な権限: repo の読み書き（自分の worktree で commit まで）。Unity は要らない。Artifact Storage・資格情報は要らない。
  - 非対話の前提: owner は答えられない。確認を求めず、停止規則で止まる。他の担当を起こさない。push・PR へのコメント・PR 本文の編集をしない。
  - 停止規則: harvest で凍結済みの契約（§2）を変える必要が出たら書かずに止まる。製品の code の変更が要ると分かったら止まる。止める時は理由を最終メッセージに書く。
  - 引き渡さないもの: なし。
  - push と PR: 進行役が行う（本書の削除・push・PR 本文の Phase D の要約・merge）。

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
- **D-2 head の版 2。** 単位の revision の head は版 2 で書く: `{version:2, contentSet, target, revision, form:"units", manifestSha256, path}`。`manifestSha256` は revision の入口の file（`revision.json`）の digest、`path` は revision の名前と等しい相対の directory に限る（canonical。読み手は違えば「壊れている」、書き手は revision を書く。索引は常に `<revision>/revision.json` から読み、head の宣言から別の所在を引き継がない）。版 1 は今のまま目的 build の head。新しい読み手は版 1 と、`form` が `"units"` の版 2 を読み、`ContentOriginHeadRead` と `ContentOriginEntry` に形（`ContentRevisionForm.Whole` / `Units`）を持たせる。版 2 で `form` が無ければ「壊れている」、知らない値なら「未対応」、版 3 以上は「未対応」（今の規則）。理由: 欄の名前と意味を版 1 と揃えると、head から digest を写す外部の道具が形を知らずに済む。版を上げると、今の読み手は版 2 を「未対応」で使わず、規則（`ContentAcquisitionRules`）に従って次の取得元へ進む（古い Editor は下位の取得元の版 1 の head を取りうる。これは今の「読めない head」の扱いで、本スライスは変えない）。
- **D-3 head の調停は 1 か所。** 取得元の順・信頼・head の読みは `ContentAcquisition` の Target の段にだけある。調停で選んだ head が読めた版 2 なら、`ContentAcquisition.AcquireAsync` は install せずに新しい結果の種類 `UnitRevision`（取得元の id、revision、索引の digest）を返し、下位の取得元の head へ移らない。`IndexedContentOrigin.FindAsync` は revision を指定しない照会で版 2 の head を形つきの entry で返す。revision を指定した照会では head を版 1 の時だけ使い、版 2 の時は今の「head が使えない時」と同じく `<revision>/transport.json` の所在を見る（答えは base と同じ）。理由: launcher が head を別に読むと、取得元の順と信頼の規則が 2 つになる。revision 指定の照会に版 2 の entry を返すと、目的 build の取得が単位の digest を transport の digest として照合して失敗の理由が変わる（A2 のゲート 6）。
- **D-4 pin と記録の digest は「revision の入口の file の digest」。** pin の file の版・欄は今のまま（`revision`・`manifestSha256`）。`manifestSha256` の意味を「その revision の入口の file の SHA-256」に広げ、`ContentPin`（公開）の文書を直す（型は変えない）。digest が `<revision>/revision.json` の bytes の SHA-256 と等しい時だけ単位、そうでなければ今の目的 build（SHA-256 の衝突は無いと置くので、1 つの digest は 1 つの形にだけ当たる）。選んだ base の記録の entry に任意の `form`（`"units"`、無ければ目的 build）を足し、単位の entry の `manifestSha256` は索引の digest にする。理由: 目的レビューと A0 の代替構成が求めたとおり、外部の道具（CI・hook）の書式と操作を変えない。欄を分けると、道具が revision の形を知って書き分けることになる。
- **D-5 索引の探し方は Runtime に 1 つ。** 新しい公開の `ContentUnitAcquisition.FindIndexAsync(IReadOnlyList<IContentArtifactSource> sources, string contentSet, string target, string revision, string digest, CancellationToken)` が、source を渡された順に `<revision>/revision.json` を読む。無い・読めない（不在・不通・例外・上限（`MaxManifestBytes`）を超える大きさ）は次の source、bytes の digest が違えば次の source（目的 build の pin か別の bytes）。digest が合った bytes は以後の source を見ずに確定し、索引の構造の検証に落ちれば `IndexInvalid`、索引の contentSet・revision・target が要求と違えば `IdentityMismatch` で止まる（同じ digest の bytes はどの source でも同じなので、次の source で直らない）。取消は `Canceled` で止まる。見つかれば検証済みの索引とその source を返す。どこにも無ければ `NotFound`。索引の構造の検証（`ContentRevisionIndex.Read`）と要求の文脈との照合は別の段で、取得（`AcquireAsync` の contentSet・revision・target の照合）・候補と起動（`InstalledRevisionUnits.Verify` の contentSet・revision・target・digest・祖先・receipt の照合）でもそれぞれの段が照合を持ち続ける（本スライスは省かない）。source は呼び手が引数で渡す（code の中で `LocalContentArtifactSource` を作らない。test が記録の包みを渡せる）。理由: digest で照合するので、どの source の bytes でも同じ索引である。digest の違いを次へ進めるのは、目的 build の取得の `DigestMismatch` を次の取得元へ進める規則に揃える（A2 のゲート 10）。
- **D-6 launcher の単位の段。** 取得の操作は 1 つのまま、きっかけ（Manual・PlayEntry・Request）の全てで同じ段を通る。source の列は取得元の設定（`ContentOriginSettings`）と同じ順で、公開の `LocalContentArtifactSource`・`HttpContentArtifactSource` から作る。(a) pin があれば、まず `FindIndexAsync` を pin の revision と digest で呼ぶ。見つかれば単位の段、`NotFound` なら今の目的 build の取得（`ContentAcquisition.AcquireAsync` と pin）、`IndexInvalid`・`IdentityMismatch`・`Canceled` なら取得の失敗（全体の取得を呼ばない）。(b) pin が無ければ今の `ContentAcquisition.AcquireAsync` を呼び、`UnitRevision` が返れば、その revision と digest で `FindIndexAsync` を呼んで単位の段へ進む。単位の段は bootstrap の組を `ContentUnitAcquisition.AcquireAsync`（索引の source は見つけた source、選ぶ単位は `{BootstrapUnit}`。祖先は取得が足す）で取り、`Acquired` の時だけ選んだ base の記録に単位の entry を書く。単位の段に入った後（単位の pin の `FindIndexAsync` が見つけた後、または調停が `UnitRevision` を返した後）の失敗（`NotFound`・`IndexInvalid`・`IdentityMismatch`・`Canceled`・組の取得の非成功）は取得の失敗で終わり、目的 build の取得や下位の取得元の head へ移らない（digest が確定した後に同じ bytes を別の source から読むのは妨げない）。launcher の `ContentAcquirePorts` に 2 つの port を足す: 索引の source の列を作る `artifactSources`（既定は設定の順の `LocalContentArtifactSource`・`HttpContentArtifactSource`）と、組の取得 `acquireUnits`（既定は `ContentUnitAcquisition.AcquireAsync` の進捗つきの overload）。単位の段は launcher の新しい file（`ContentUnitAcquireStep`）に置く（launcher は 800 行で、単位の判断を足すと 2 つの変更理由が混ざる）。合流の key は今のまま（pin の digest が形の区別を含む）。
- **D-7 進捗の集計。** `ContentUnitAcquisition.AcquireAsync` に `IProgress<ContentUnitAcquisitionProgress>?` を受ける overload を足す（既存の口は残す）。`ContentUnitAcquisitionProgress` は単位の名前、組の中の番号と数、その単位の delivered / total、組の delivered / total を持つ。組の total は取得を始める時に installed でない単位の索引の content の bytes の和、組の delivered は終わった単位の和と今の単位の delivered の和。取得元の切り替えで今の単位の delivered が戻ることがある（単調を約束しない）。組が全て installed（total 0）なら報告しなくてよい。launcher の進捗の view（最新の 1 件）は単位の段では組の値を入れ、単位の欄を足す。UI は作らない。
- **D-8 `Incomplete` の意味を直す。** `AcquireAsync` は写しを置いた後の読み直しで選んだ組の一部が欠けていたら `Incomplete` を返す（13 章の `Acquired` の定義どおり）。公開の結果の意味の変更で、今の文書が「まだ保証しないこと」に置いた欠陥の修正。読み直し（`Inspect`）が cache の lock の失敗（Busy・LockUnavailable）で投げた時は、組の完全さを確かめられないので `Incomplete`（理由つき）を返し、例外を `AcquireAsync` の外へ漏らさない。組の完全さの判定は、写しを保存した後の 1 回の読み直しだけで決め、保存の前の `Inspect` を状態の判定に使わない（今は保存の前の `Inspect` が状態を決め、保存の後の読み直しは結果の cache の状態にしか効かない。`ContentUnitAcquisition.cs:261-266`・`:187`）。写しの保存と読み直しの間に、test だけが渡す internal の hook（`ContentAcquisitionHooks` と同じく internal の overload の引数。static にしない）を 1 回呼び、欠けと lock の失敗を決定的に注入できるようにする（製品の口は hook を渡さない）。理由: 入口は `Acquired` を見て記録を書き Play に進むので、欠けた組を成功と報告させない（A0 の代替構成の反例 2）。
- **D-9 候補。** (a) Built の候補の列の目的 build は「目的 build の installed」（§2.1。単位の install を除く）だけにする。launcher の installed の一覧も同じ規則にする。(b) pin があれば、digest が pin の revision の目的 build の install の receipt と合えば今の目的 build の候補、cache の索引の写し（`indexes/<set>/<revision>.json`）の SHA-256 と合えば単位の候補で、その 1 つだけを検証し、他へ切り替えない（どちらにも合わなければ候補なしで、拒否の理由に pin の行を載せる）。単位の候補の検証は新しい公開の `ContentUnitAcquisition.VerifyInstalledSet(store, contentSet, target, revision, indexSha256, units)`（internal の `InstalledRevisionUnits.Verify` を包み、成否・理由・bootstrap の単位の installed の manifest の path を返す。検証の規則を SampleGame に写さない）で行い、宣言の照合（`CompareDeclaration`）と representation・runtime 既定値は目的 build と同じく bootstrap の単位の manifest から取る。どちらでもなければ候補なしで「Play を押した時の取得」へ進む。入口の候補の判定は、cache root に加えて launcher と同じ設定（`ContentAcquireSettings`、同じ `LoadSettings`）を受け、予算・取得元の root・LAN の URI を key の値に使う（入口と launcher で設定の読みを 2 つにしない）。(c) pin が無ければ、目的 build の installed（install の時刻）に選んだ base の記録の単位の entry（選んだ時刻）を加えて新しい順に並べ、最初に検証を通った物を使う。時刻が等しい時は目的 build を先にする（今の記録の entry の比較が厳密な `>` であることに揃える）。単位の候補が検証に落ちたら（bootstrap の単位の追い出しなど）理由を Warning に出し、Play の record に残して次へ進む。(d) cache の索引の写しを列挙して候補を作らない（写しは digest の根拠にならない。digest の出所は pin・記録・head だけ）。(e) 単位の候補で経路が Built + open scenes・Built + local edits なら、`PlayEntryDecision.Decide`（`DecideSnapshot`）の中で理由つきで拒む。複製・保存・上書きの準備は `Proceed` の中で `Intervene` の後にだけ走るので、`Decide` の拒否は構造上副作用を持たない。新しい拒否の rule の値は判定の順（enum の並び）どおり `NoVerifiedCandidate` より後に置く。取得の後の再判定でも、`NoVerifiedCandidate` より後の Reject の rule は rule と理由を保ったまま Blocked になる（`PlayEntryTransaction.cs:336`。前に置くと「state changed」の理由に書き換わる）。
- **D-10 起動の key。** 単位の候補は次の key で起動へ渡す: 今の `content:runtimeMode=directory`・`content:buildIdentity=<revision>`・`content:representation`・`content:firstScene` と、新しい `content:unitCacheRoot`（絶対 path）・`content:unitContentSet`・`content:unitRevisionIndexSha256`・`content:unitDiskBudgetBytes`（正の整数）・`content:unitOriginDirectory`（絶対 path）・`content:unitOriginHttp`（http/https の絶対 URI）。cache root・contentSet・digest・予算の 4 つと、今の `content:buildIdentity`（索引の revision と等しいことは `Install` が索引を読んだ後に確かめる）・`content:representation` は必須、取得元の 2 つは少なくとも 1 つ必須（`content:firstScene` は今の directory の Play と同じ扱い）（供給の無い単位の起動を許さない。bootstrap だけで遊べて残りの要求が失敗する形を成功に見せない。A0 の代替構成の反例 1）。単位の key のどれか 1 つでもあれば単位の設定とし、次は全て `InvalidConfiguration`: 必須の欠け、取得元が 0、値の形の違い、`content:runtimeMode` が `directory` でない（`addressables` を含む）、`content:installedRevisionPath`・`content:manifestSha256`・`content:directoryPath`・上書きの 3 key のどれかとの同時、Player の起動。入口の明示設定の判定（`PlayEntryDecision.ModeKeys` と `ExplicitSettingKeys`）に単位の 6 key を全て足す。bootstrap の組は key で渡さず、起動が索引から導く。理由: 入口と起動で bootstrap の組の導き方を 2 つにしない。取得元は Framework の型（`ContentOrigins.Directory/Http`、`AcceptDeclared`）で表せる値だけにし、host の設定 file を Runtime に読ませない。
- **D-11 起動の単位の経路。** 新しい internal の `ContentUnitStartup`（`Runtime/Bootstrap/`）が 2 つの口を持つ。(1) `Decide(AppConfig config, bool isEditorPlay, bool requiredPlayer)`: config をそのまま受け、key の名前・「単位の key のどれかがあるか」の集合・mode と installed の pair・directory path・上書きの key の有無の抽出を自分の中に持つ純関数で、`None` / `Units`（読んだ設定）/ `Rejected`（理由）を返す。initializer は config を加工せずに渡す（抽出を initializer に残すと、key の名前の誤りや集合の欠けが test に現れない。A2 の後の軸 B のレビュー 3）。`ReadContentDirectoryConfiguration` は上書きの判定の直後、`addressables` の早い return と Player の分岐より前に呼び、`Rejected` を起動の失敗にする。(2) `Install(units, assetManagement)`: 索引の写しを key の digest で読み、bootstrap の組を `InstalledRevisionUnits.Verify` → `ContentDirectorySession.RegisterVerifiedUnits` で登録し、`InstallContentDirectory`、`ContentUnitSupply` の作成と `AttachUnitSupply` までを行う。途中の失敗は、install の前なら `session.CloseAsync()`、install の後なら `assetManagement.CloseContentDirectoryAsync()`（AM が閉じた session を握り続けない）で閉じてから投げる。test のために internal の overload が native の backend（`Func<string, IContentNativeDirectory> backendFor`）と供給の作り方（`Func<ContentDirectorySession, IReadOnlyList<ContentAcquisitionOrigin>, ContentCacheStore, string, long, ContentUnitSupply> createSupply`。取得元の列・store・索引の digest・予算は製品が key から作った物を渡す）を受ける（製品の口は既定値を渡す）。`ReadContentDirectoryConfiguration` は `Units` の決定を `ContentDirectoryConfiguration` の新しい欄に載せて返し（config が非 null なので Addressables の封じと起動の計画は今のまま働く）、`InstallConfiguredContentDirectoryAsync` は上書き・installed の 3 項の分岐より前に単位の分岐を置いて `Install` を呼ぶ（呼び手の 2 か所の段を両方通る）。単位の session での `WarnOnDeclarationMismatch` の答えは B が確かめて §6 に書く。route は今の `WireContentResolution` が組む。ただし今の `WireContentResolution` は route を組んだ後に `route.Provider.Id`・`Identity` を log に出し（`AbstractApplicationInitializer.cs:926-927`）、単位の route では `Provider` が例外を投げる（`RegisteredDirectoryRoute.cs:61-63`）ので、log の行を作る部分を internal の static（`FormatWired(route)`）に切り出し、単位の route では単位の供給元の id と identity を出す。登録の印の 1 行（`from=units bootstrap=<名前の列>`）も internal の static で作る。理由: 起動の file は 1494 行で、単位の key の読みと登録を足すと別の変更理由になる。判定と登録を test から同じ口で呼べる（A2 のゲート 4・7）。供給は session の寿命（Play の終わりの停止）に乗る。
- **D-12 文書の分割。** 18 章の「宣言からの Play 経路」の節（約 7 万字、章の約半分）を、Phase B の最初の commit で中身を変えずに新しい章 `35-declared-play-path.md` へ移し、18 章には要約とリンクだけを残す。移す前後の文の集合が一致することを script で確かめて Phase B の実装結果に書く。単位の入口の契約は Phase D の harvest で新しい章に書く。理由: 節は asset の記述という章の主題から外れた入口の手順書で、スライスごとに伸び、読むたびに担当の文脈を大きく使う。移動を機能の commit と分けると、レビューは移動だけかと機能を別々に読める。
- **D-13 移送された小項目。** 「S4-4b-2 から移送した入力」の S4-4b-3 の (4)（`ContentUnitCases.cs` の `ReferenceEquals` を Unity の `==` に）は、本スライスが同じ folder に case を足すので直す。(1) は D-11、(3) は D-8 で受ける。(2) は S4-4b-6 へ移す（§2.5）。
- **D-14 起動の時に読む entry の規約。** 起動が directory から直接読む物（UICommon・SceneResourceMap・初回 Scene）は bootstrap の組にある前提で、無ければ今の `EntryMissing`（理由に単位の名前）で起動の失敗になる（route を組む前の読みは供給を通らない）。この規約は 13 章「単位に分けた revision の供給元」の (a) と同じで、本スライスは起動の検査を足さない。SampleGame の境界で満たすのは S4-4b-5。

### 2.3 このスライスの問いと、進める最低条件

- **このスライスが答える問い:** 単位の revision を、今の Play の入口（Play ボタン・取得の依頼・pin・head）から選び、bootstrap の組だけを取って起動し、残りを Play の途中の要求で足す経路の製品の部品（配信基盤・Runtime の起動・Editor の入口）が、それぞれの保証を独立に満たし、互いに接続できるか。GO が示すのは「各部品の保証と、部品の間の接続（入口が書いた key で起動の口が登録する）」までで、`PlayEntryTransaction` の実際の Play ボタンから `AbstractApplicationInitializer` の本番の呼び出し・UICommon と SceneResourceMap の初回の読みまでの一気通貫ではない（その接続点は offline の test と構造レビューで閉じ、本番の経路は S4-4b-5 が閉じる）。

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

受け入れ条件は軸（§5 の判定 C の単位）ごとに置く。各行は「製品が誤っていても今の観測が GO になる反例」を殺すように書き、観測と期待を同じ製品の method で算出しない。

**軸 A 配信基盤**（D-2・D-3・D-5・D-7・D-8・head の書き手。offline の test）

| AC | 内容（正例と、殺す反例） | 検証する条件 |
|---|---|---|
| AC-A1 | head の版 2: test が字面で書いた版 2 の JSON を読むと形が `Units` で revision・digest・path が戻る（製品の `CreateUnits` を正例の生成に使わない）。殺す反例: `form` が無い（壊れている）・知らない値（未対応）、path が revision と違う（非既定の path。例 `other/<revision>`。壊れている）、hash の形が違う版 2 を読める物にする。版 3 は未対応。版 1 は base と同じ（`ContentOriginHeadTests` の既存の case が通る。`Version("2")` の期待は「未対応」から「版 2 の形の検査」に変わるので、版 3 の case に置き換える） | P1、N2 |
| AC-A2 | 調停: 取得元の列を [先頭に PinnedOnly の取得元（head は別の revision の版 1。`MemoryOrigin`）, 次に製品の `ContentOrigins.Directory` を `RecordingOrigin` で包んだ版 2 の取得元, 後段に AcceptDeclared の有効な版 1（別の revision）] にすると、結果の State が `UnitRevision`、revision・digest・取得元の id が 2 番目の物で、attempt の列が `Target:PinRequired` → `Target:UnitRevision` の 2 件で止まり、先頭の `FindCalls` が 0、後段の照会が 0、install が 0。殺す反例: 版 2 を飛ばして後段の版 1 を取る、PinnedOnly の head を使う、版 2 を見た後に後段を照会する。先頭の版 2 が壊れていれば今の規則で次へ進む（attempt が残る） | N1、N2、P1 |
| AC-A3 | `IndexedContentOrigin.FindAsync`: revision を指定しない照会で版 2 の head から、`Form=Units`・revision・申告の digest（索引の digest）・`Location`（revision と等しい）の entry を返す（製品の `ContentOrigins.Directory` で確かめる）。revision 指定: head が版 2 で同じ revision でも、答えは head が無い時と同じ（`<revision>/transport.json` の所在で決まる）。既存の `IndexedContentOriginTests.UnsupportedOrBrokenHead_IsUnavailable` は版 3 と壊れた版 2 の case に置き換え、`RevisionQuery_HeadRevisionCarriesTheDigest_OthersUseTheDirectoryConvention` は通る | N2 |
| AC-A4 | `FindIndexAsync`: source の列を [不在, 別の digest の bytes, 正しい bytes] にすると 3 番目で見つかり、記録の包みが 3 つの source の `<revision>/revision.json` の open を順に見る。[例外を投げる source, 正しい bytes, 正しい bytes] では 2 番目で見つかり 3 番目を開かない。上限を超える大きさの bytes は次へ進む。殺す反例（どれも後段に成功しうる source を置く）: digest が合って構造が壊れた bytes の後に正しい形の別の bytes を置いても `IndexInvalid` で止まり後段を開かない。digest が合って contentSet・revision・target のどれかが違えば `IdentityMismatch` で止まる。取消で `Canceled`、後段を開かない。どこにも無ければ `NotFound` | N1、P2 |
| AC-A5 | 組の取得: publish した索引の bytes から test が独立に導いた祖先の閉包を期待にする。空の cache で `{boot}` を選ぶと `common`・`boot` だけが install され（cache の receipt で観測）、組の外の単位の照会と open が 0。部分の cache（`common` だけ在る）では `boot` だけを取る。部分の cache の観測は、`common` の照会と open が 0 で `common` の receipt の bytes が変わらないこと。hook で `boot` を消すと `Incomplete` で、disk の `boot` の receipt が無く、結果の cache の状態が欠けを示す。hook の中で `control/transaction.lock` を共有なしで開いておくと `Incomplete`（例外を漏らさない）。hook は 1 回だけ呼ばれ、呼ばれた時点で索引の写しが disk に在る（保存の後の証拠）。完全さの判定が保存の後の読み直し 1 か所だけであることは判定 C の構造レビューで確かめる。殺す反例: 欠けても `Acquired`、組の外を取る、install 済みを取り直す、保存の前の判定を残して hook だけを足す | P5、N3 |
| AC-A6 | 進捗: fixture の単位の payload の大きさを単位ごとに変え（例 64・128・256 bytes）、期待は各単位の `content/` の file の size から test が独立に出す。報告は同期で記録する `IProgress`（`Progress<T>` を使わない）で受け、各報告で単位の total がその単位の size、組の delivered が終わった単位の size の和と今の単位の delivered の和、番号と数が組と合う。最後の報告の組の delivered = total = 組の和。部分の cache では total に install 済みの単位が入らない。全て install 済みなら報告 0 件か組の total が 0 の報告だけ（別の case）。時刻・待ちで競合を作らない | P4 |
| AC-A7 | 目的 build の対照: 上の新しい case が通っても、既存の `ContentAcquisitionTests`（`Pin_AcquiresThePinnedPairAndIgnoresTheHead`、`HeadRevisionUnreachable_DoesNotFallBackToAnOlderRevision`、`OnlyPinnedOriginsWithoutAPin_EndNotFoundWithoutAnyQuery`、`ManifestRewrittenWithAnotherUnityVersion_IsAnIntegrityFailureNotIncompatible` ほか全件）、`HttpContentOriginTests`、`ContentOriginHeadWriterTests` が通らなければ軸 A は NO-GO | N2 |
| AC-A8 | head の書き手: `WriteUnits` が書いた bytes を test 自身が JSON として読み、`version` 2・`form` `units`・`path` が revision・`manifestSha256` が取得元の `<revision>/revision.json` を test が SHA-256 した値と等しい。既存の版 1 の head を版 2 に、版 2 を版 1（`Write`）に置き換えられる（書き手は新しい読み手で既存の head を読む）。壊れた既存の head は今のまま書かない | P1、N2 |

**軸 B Runtime 起動**（D-10・D-11・D-14。offline の test は fake の native、Play は Start）

| AC | 内容 | 検証する条件 |
|---|---|---|
| AC-B1 | `Decide(AppConfig, …)` の表（config を test が key と値で作る）: 有効な単位の設定、単位の key が無い（`None`、base と同じ分岐）、単位の 6 key の各々を単独で置く（どれも `Rejected`。`None` にならない）、`content:buildIdentity` の欠け・空・形の違い（索引の revision との一致は `Decide` が索引を読まないので見ない。AC-B2）・`content:representation` が無い、各必須の key の欠け・空文字・形の違い（予算 0・負・非数、http でない URI、相対 path）、取得元 0、mode が `addressables` / 無し / `directory` 以外、installed の pair・directory path・上書きの 3 key の各々との同時、required の Player、Editor の Play でない、の各行で `Rejected` と理由を固定する | N2、N4、N5 |
| AC-B2 | 拒否の時の副作用 0: `Install` の中・native の登録の前に止まる拒否（写しの digest の違い、索引の contentSet・revision・target の違い、`content:buildIdentity` が索引の revision と違う、組の単位の欠け）で、fake の native の register が 0、`InstallContentDirectory` が 0、供給の作成が 0、gate の予約が残らない（`NoReservation`） | N3 |
| AC-B3 | 有効な組: (i) cache に bootstrap の組だけ、(ii) cache に全単位（`group`・`u1`・`u2` を含む）の 2 つの case で、どちらも fake の native の記録が `common register` → `boot register` の順だけ、供給の組の記録 0。`AssetManagement.IsInstalledContentDirectory(session)` が真、`session.Supply` が作った供給と同じ、`createSupply` に渡った取得元の列が key と一致（Directory の root・Http の URI・順・`AcceptDeclared`・id）、予算と cache root が key と一致。route が単位の供給元を持ち、`FormatWired(route)` が例外を投げずに単位の供給元の id と identity を出す。登録の印の行（internal の static）が bootstrap の組の名前を出す | N3、P1 |
| AC-B4 | 登録の後の失敗: (i) install の失敗（先に別の port を install した AM を渡す）で session が close され gate の予約が残らない。(ii) `createSupply` が投げる・attach の失敗（2 回目の attach になる supply を渡す）で、`IsInstalledContentDirectory` が偽、content の load が `DirectoryNotRegistered`、`session.IsClosed`、gate の予約が残らない。殺す反例: install の後に `session.CloseAsync()` だけで閉じて AM が閉じた session を握る。正常の close（Play の終わり）とは別の case | N3 |
| AC-B5 | Start（Play）の 3 つの時点（増えた組の記録はどれも状態が成功）: (t0) 起動の後: 登録の列（`RecordingNative` の通し番号つきの register）が `common`→`boot`、供給の組の記録 0、cache の読み口で組の外が無い。(t1) `SceneU2` の要求の後: 組の記録が 1 件増え、その組の単位が `{u2}` だけ、登録の列に `u2` だけが加わり、要求の候補の identity が `<revision>.u.u2`・digest が索引の `u2` の manifest の digest。(t2) `TexU1` の要求の後: 組の記録が 1 件増え、単位が `{group, u1}`、登録の列に `group`→`u1` の順で加わり、候補の identity が `<revision>.u.u1`。要求は順に出し、組と要求の対応は要求の前後の組の記録の件数の差で取る。各時点で、未要求の単位（t1 で `group`・`u1`）の登録・取得元の open が無い。供給の取得元の包み（`DemandOrigin` と同じ形）の open の列を時点ごとに区切って記録する。cache の file の open と native が読む file は観測しない（主張は登録・供給の組・取得元の open に限る） | P1、N1、N3 |
| AC-B6 | 接続点の構造: `ReadContentDirectoryConfiguration` で `Decide` が上書きの判定の直後・`addressables` の早い return と Player の分岐より前にあり、`InstallConfiguredContentDirectoryAsync` で単位の分岐が 3 項の分岐より前にあり、`WireContentResolution` が単位の session でも呼ばれ単位の route で `route.Provider` を読まないこと、initializer が `Decide` に config を加工せずに渡すこと、入口の候補の判定と launcher が同じ設定の関数（`LoadSettings`）を使うこと、`ContentUnitAcquisition` の完全さの判定が保存の後の読み直し 1 か所だけであることを、判定 C が diff と code で確かめる（構造レビュー。offline の test にしない） | N4、N5、P1 |

**軸 C Editor 入口**（D-4・D-6・D-9・D-10。offline の test）

| AC | 内容 | 検証する条件 |
|---|---|---|
| AC-C1 | 候補（時刻は固定値。単位の fixture は SampleGame の test が temp の取得元に手で作り（公開の索引の DTO と transport の manifest）、公開の `AcquireAsync` で install する）: (i) 単位の pin で組が installed なら単位の候補、組が欠ければ候補なし（同じ cache に installed の目的 build があっても移らない）、pin の digest がどちらにも合わなければ候補なしで拒否の理由に pin の行。(ii) pin なしで記録の単位の entry（t=10）と目的 build の install（t=5）なら単位、t=10 と t=15 なら目的 build、t=10 と t=10 なら目的 build（revision の名前の順が両方向になる 2 つの fixture で）。(vi) 単位の候補の宣言（bootstrap の単位の manifest）が選んだ宣言と違えば、目的 build と同じ理由の形で候補にならない。(vii) 単位の候補の Play の record に形・digest・出所・bootstrap の組の欄が在る。(iii) 記録の単位の entry の組が欠ければ Warning（`Skipped while selecting content:` の行が plan の warnings と Play の record に在る）の後に次の候補。(iv) 記録より新しい単位の install（`<rev>.u.u2`、t=20）だけがある時、それは目的 build の候補にならない。(v) 目的 build の pin・記録の既存の case（`PlayEntryCandidatesTests` の全件）が通る | N1、N2、P2、P3 |
| AC-C2 | 重ねる経路の拒否: 単位の候補で経路が open scenes・local edits の時、`Decide` が新しい rule で拒み、transaction の `Effects`（Apply・Enter・Prepare・Enumerate・Confirm・Save・Imports・Overlay）が 0。取得の後に同じ状況になった時も Blocked で、Blocked の rule が新しい rule のまま、理由に「state changed」が無い | N6 |
| AC-C3 | transaction の cold / warm / 失敗（`PlayEntryAcquisitionTransactionTests` と同じ port の形。ただし `CollectFacts` は temp の cache に対する製品の候補の判定と bridge の関数を呼び、取得の port は終わる時に temp の取得元から bootstrap の組を公開の `AcquireAsync` で install する。World が候補と値を自作しない）: cold は候補なし → `StartAcquisition` 1 回 → install の後の再判定で、`ApplyForOnePlay` が捕まえた環境の値が単位の key（値は temp の cache・設定と等しい）で、`EnterPlaymode` 1 回。warm（組が既に installed）は `StartAcquisition` 0 回で同じ値を渡して入る。他の候補の無い失敗・取消では `EnterPlaymode` 0。取消で installed の目的 build がある時は base どおり Warning つきで入る。殺す反例: 候補の判定だけを 2 回呼んで「取得 0」と言う、World の固定値を写す | P1、P2 |
| AC-C4 | launcher（`ContentAcquirePorts` に記録の包みと固定の時刻を注入し、`await ContentAcquireLauncher.Running` で待つ）: (i) pin なしで調停が `UnitRevision` なら単位の段へ進み、`acquireUnits` に渡る索引の digest・選ぶ単位が head の物で、成功で記録の entry（`form: units`、digest、時刻）が保存される。(ii) 単位の pin（cold、空の cache）なら、revision を指定しない照会が 0、索引の source の包みに `<revision>/revision.json` の raw の open が在り、payload の open が bootstrap の組の単位だけ、取得の後の cache の installed の単位の集合が組と等しく、`acquireUnits` に pin の digest が渡る（warm の取得 0 は AC-C3）。(iii) 目的 build の pin なら `FindIndexAsync` の `NotFound` の後に今の取得をする。(iv) 単位の段の失敗（`Incomplete`・`UnitFailed`・`IndexUnavailable`、`UnitRevision` の後の `NotFound`、pin の `IndexInvalid`・`IdentityMismatch`、`Canceled`）では保存の呼び出しが 0 で、既存の記録の file の bytes が変わらない。(v) 単位の段に入った後の同じ失敗で全体の取得（`acquire` の port）を呼ばない。(vi) きっかけ Manual・PlayEntry・Request の 3 つが同じ `Start(ports, trigger)` を通り、同じ port の呼び出しの列になる。(vii) source が 2 つで 2 番目でだけ digest が合う時、`acquireUnits` に渡る索引の source が 2 番目で、open の順が 1 番目 → 2 番目。(viii) 最後の進捗の view の組の値が組の和。(ix) launcher の installed の一覧が単位の install を目的 build に数えない。(x) pin なし・空の cache で版 2 の head の取得元（製品の `ContentOrigins.Directory` を包む）から取ると、結果が単位の取得の `Acquired`、revision を指定しない照会が 1 件以上、索引の source の包みに `<revision>/revision.json` の raw の open が在り、payload の open が bootstrap の組の単位だけ、取得の後の cache の installed の単位の集合が組と等しい | N1、N2、P1、P2、P4 |
| AC-C5 | bridge の key: 設定（取得元の root・LAN の URI・予算を固定値で置いた `ContentAcquireSettings`）→ 製品の候補の判定 → `DirectoryPlay` / `ContentValues` の戻り値で、全ての key の値が設定と cache の入力（revision、contentSet、cache root、予算、取得元の root と URI、representation、firstScene）と等しく、`content:installedRevisionPath`・`content:manifestSha256`・`content:directoryPath` が無い。明示の単位の key（6 つの各々と空文字、`PlayEntryConfigLayer.From` を通した層）がある時、入口は介入せず `ApplyForOnePlay` 0 | N5、P1 |
| AC-C6 | offline の接続: AC-C3 の cold の case の続きで、`ApplyForOnePlay` が捕まえた値から `AppConfig` を作り、製品の `ContentUnitStartup.Decide` と `Install`（fake の native）を呼ぶと、`Decide` が `Units`、register が `common`→`boot` だけ、`createSupply` に渡った取得元の列が設定（取得元の root・LAN の URI・順・`AcceptDeclared`・id）と一致し、予算と cache root が設定と一致する。bridge が返した key の集合が D-10 の単位の Play の key の集合と等しく、`content:installedRevisionPath`・`content:manifestSha256`・`content:directoryPath`・上書きの 3 key が無い（差し戻しのたびに T1 で流れる接続の test） | P1、N1、N5 |

**接続**（Play。合成 fixture）

| AC | 内容 | 検証する条件 |
|---|---|---|
| AC-P1 | Start（Framework の起動の実証）: Build が publish した単位の revision と版 2 の head（複製した bytes が canonical）に対し、D-10 の形の key（test が Build の record の値で作る）で、製品の `ContentUnitStartup`（`Decide` と `Install`）と route を通した Play が AC-B5 の 3 つの時点を満たす。入口が返す key がこの形であることは AC-C6 | P1、N1、N3 |
| AC-D1 | 文書: 18 章の節の文の集合と新しい章の文の集合が一致（script の出力）、`docs-audit` が通る | P6 |

### 2.5 スライス分割の判断（A1 の終わり）

- 契機: 独立した変更理由の混在（入口・起動の配線と、先読みの policy・並列の取得の実測）。
- 判断: **分ける。** program の行の「要求の時点の先読みの policy と入口」と「S4-4b-2 から移送した入力」の (2)（別の単位の並列の取得と追加の待ちの短縮を要求の待ちの実測で決める）を、新しい行 **S4-4b-6**（S4-4b-5 の Phase D の後）へ移す。理由: どの単位をいつ先に取るか、並列が効くかは、単位の大きさと要求の列に依る。合成 fixture の単位は小さく、測った数値で policy を決めると実データで外れる。SampleGame の単位（S4-4b-5）ができてから同じ入口に policy を載せる方が、作り直しが無い。外部計画レビューの追加 2（2026-12-05）を受けて、単位の build・publish・head の製品の入口（menu）を S4-4b-5 から新しい行 **S4-4b-7** に分けた（menu は Framework の成果で、題材の作業の S4-4b-5 と S4-4b-6 の実データの確認の前提になる）。提供する機能・保証・優先順は変えない移し替えなので主担当が決め、program の行を同じ変更で直した。
- 分けない物: 入口（pin・記録・head・候補・launcher）と起動の配線は、片方だけでは製品の経路が閉じない（入口が key を書いても起動が読まなければ遊べない）ので 1 つの問いに置く。D-12 の文書の移動は同じ入口の文書の整理で、harvest の置き場を決めるので本スライスに置く（移動だけの commit に分ける）。

### 2.6 ここでは答えない問いと所有する後続

- 先読みの policy と入口、別の単位の並列の取得、追加の待ちの短縮: **S4-4b-6**（新設。§2.5）。
- 単位の revision への上書きと開いている Scene の複製: **S4-4b-4**（Built + open scenes の受領を足す）。
- SampleGame の単位の宣言、起動の時に読む entry を bootstrap の組に置くこと（D-14）、SampleGame の Play ボタンから単位で遊ぶ通しの確認: **S4-4b-5**（S4-4b-7 の後）。本スライスは合成 fixture で入口と起動を通し、`AbstractApplicationInitializer` の呼び出しの箇所と実際の Play ボタンの UI は offline の test と構造レビューで閉じる（§5 の「検証で閉じない範囲」）。
- HTTP の取得元から単位と版 2 の head を取る実測: **S4-3b-2**。
- Player で単位の revision を起動すること: **S4-5**（Player の要求時解決は program §10 の U10）。
- 単位の取得の途中の domain reload: **S4-4d**。
- 単位の cache の保持・修理: **S4-3c-2**。
- Play の途中の供給の組ごとの log と観測の UI: **S5**。
- 単位の build・publish・版 2 の head を書く製品の入口（menu。置き場が Framework の Editor か host かを含む）: **S4-4b-7**（新設。2026-12-05、外部計画レビューの追加 2。§2.5）。
- 入口（候補・launcher の単位の段・bridge・入口の rule・記録）を Framework の Editor adapter へ移すか: 所有する行は無い。asmdef の参照を伴う設計判断で、本スライスでは決めない。Phase D の harvest で「S4-4b-3 から移送した入力」に 1 項として書く（今の入口の code は `SampleGame/DependOnAll/Editor/Build/` に約 4300 行あり、本スライスで約 300 行増える。SampleGame 固有の名前を参照するのは粗い検索で 4 file。§2.11 の公開の経路が、移さない間に別の host が書く物の範囲を示す）。

### 2.7 判定定義と停止規則

- 判定 C は軸ごとに GO / NO-GO / 証拠不足を出す: 配信基盤（AC-A*）、Runtime 起動（AC-B*）、Editor 入口（AC-C1〜C5）、接続（AC-P1・AC-C6）、文書（AC-D1）。最終の GO は、全ての軸の GO と全 EditMode 回帰（§5）が揃った時だけ。
- NO-GO: どれかの AC の不成立、上限つきの待ちの上限への到達。証拠不足: 必須の観測が record に無い（必須の欄の欠け・null・型の違い、run id・head の commit・索引の digest の case の間の食い違い、遮断の未確認、観測の包みが何も記録していない）。証拠不足を GO に読み替えない。総合は、1 つでも NO-GO があれば NO-GO、無ければ証拠不足が 1 つでもあれば証拠不足、残りが GO。接続の軸は AC-P1 と AC-C6 で判定し、どちらかが NO-GO・証拠不足なら接続の軸も GO にしない（AC-C6 は Editor 入口の test と同じ run の XML で読み、二重に走らせない）。AC-P1 は AC-B5 の 3 つの時点を含むので、AC-B5 の判定がそのまま AC-P1 にも及ぶ。AC-B6（構造レビュー）は判定 C の所見、AC-D1 は機械検査（script の出力と `docs-audit`）で判定し、XML の Passed を求めない。offline の軸は、B が §6 に書く「AC の小項目 → test の完全名」の表で読む: 対応する test が表に無い・XML に無い・結果が `Passed` 以外（Skipped・Inconclusive・Ignored）の小項目は証拠不足、`Failed` は NO-GO。§5 の誤った実装の patch の検査で、名指した AC の test が赤にならなかった物も証拠不足（「test が誤りを捕まえる」を示せていない）。
- 途中の checkpoint（§4）で B が流す限定の test は正式の判定ではない。判定は最終の GO 候補 head で 1 回行う。判定の後に head が変わった時の取り直しは、変更が届く軸と証拠の入力で決め、届かないと説明できない証拠は取り直す（軸が違うだけでは証拠を有効にしない。[取り直し](../../.agents/skills/osm-workflow/references/flow.md#取り直しと既知の失敗の受容)）。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。

### 2.8 後段から逆算した接続面

- S4-4b-4 は、単位の候補の拒否（D-9 の (e)）の位置で上書きの段に単位の base を渡す。拒否は `Decide` の 1 か所の判定にしておく。
- S4-4b-5 は、単位の publish の後に版 2 の head を書く製品の入口を足し、SampleGame の Play ボタンから通しで確かめる。本スライスの head の書き手（`ContentOriginHeadWriter.WriteUnits`）をそのまま呼べる形にする。
- S4-4b-6 は、`ContentUnitStartup.Install` が供給を付けた後に先読みを始める口を足す。供給の参照は session が持ち、本スライスは口を作らない。

### 2.9 owner の裁定を待つ項目と、決定済みの項目

- 未決事項: なし。
- 決定済み（担当）: D-1〜D-14、risk を `high` に上げたこと、S4-4b-6 の新設と移し替え（§2.5）、A2 の採否（§5.1）、外部計画レビューの 1 巡目の採否（§5.2）。

### 2.11 SampleGame の無い素の project の公開の経路（program §4.4）

本スライスの成果は、Framework に入る物（版 2 の head と書き手、`FindIndexAsync`・進捗・`VerifyInstalledSet`・`Incomplete` の修正、起動の key と `ContentUnitStartup`）と、host（SampleGame）に入る物（launcher の単位の段、候補、bridge、入口の rule、記録）に分かれる。素の project（`AbstractApplicationInitializer` を継いだ自分の初期化だけを持ち、SampleGame の Editor の code を持たない）が単位の revision で Play するまでの公開の経路は次のとおり: (1) 単位に分けた build の結果を公開の `ContentTransportPublisher.PublishUnits` で取得元へ publish し、公開の `ContentOriginHeadWriter.WriteUnits` で版 2 の head を書く。(2) 公開の `ContentAcquisition.AcquireAsync` を pin なしで呼んで `UnitRevision` を受け、公開の `ContentUnitAcquisition.FindIndexAsync` と `AcquireAsync` で bootstrap の組を cache に取る（pin で固定するなら `FindIndexAsync` を pin の revision と digest で直接呼ぶ）。(3) D-10 の key（[04 章](../../unity/Assets/Docs/Architecture/04-app-startup.md) §4.7 に harvest する）を config の層（JSON・環境変数・コマンドライン）に置いて Play に入る。起動が bootstrap の組を登録して供給を付け、残りは要求の時点で足す。**今の公開面の欠け:** (a) 単位に分けた build を作る公開の入口は無い（build の結果を作るのは今 test だけ。[`BUILDSYSTEM_STANDALONE_ENTRY.md`](BUILDSYSTEM_STANDALONE_ENTRY.md) の再開と S4-4b-7 が受ける）。(b) 候補の選び方（pin → 記録 → head）と「取得して入り直す」流れは host の code にしか無く、別の host は書き直す（Framework の Editor adapter へ移すかは §2.6 のとおり後続の判断）。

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
| `.../Distribution/ContentUnitAcquisition.cs` | 単位の組の取得と索引の探し方 | `Incomplete` の修正、進捗、`FindIndexAsync` | 1 回の取得 | 取得 | 進捗の overload、`ContentUnitAcquisitionProgress`、`FindIndexAsync` と結果、`VerifyInstalledSet`。internal の overload の test 用の hook（保存の後・読み直しの前） | offline | 346 → 約 500（500 行の警報。索引の探し・組の取得・組の検証は同じ「単位の組の取得」の変更理由で非分割。B が 500 を超えたら探し方を別の file に分ける判断を §6 に書く） |
| `.../Distribution/ContentAcquisitionTypes.cs` の `ContentPin` | pin の値 | digest の意味の文書 | 値 | なし | 文書だけ | — | — |
| `OneStarMaker/Scripts/Runtime/Bootstrap/ContentUnitStartup.cs`（新） | 単位の起動の key の判定（純関数）と bootstrap の組の検証・登録・供給の付け方 | 単位の起動の契約 | 起動の 1 回 | Distribution、`ContentDirectorySession`、`AssetManagement` | internal（test 用の overload が `backendFor` と `createSupply` を受ける） | offline（fake の native） | 0 → 約 260 |
| `.../Bootstrap/AbstractApplicationInitializer.cs` | 起動の順 | 判定と登録の呼び出し | App | 上 | なし | 構造レビュー（AC-B6）と AC-B1〜B4・AC-C6 | 1494 → 約 1525（`FormatWired` と登録の印の static を含む。500 行の警報は既存。単位の判断は新しい file に置き、呼び出しだけを足すので非分割） |
| `OneStarMaker/Scripts/Editor/Build/Content/ContentOriginHeadWriter.cs` | head の書き手 | 版 2 を書く（`WriteUnits(ContentUnitPublishResult)`） | 呼び出し | `ContentOriginHead` | public static | Editor test | 193 → 約 235 |
| `SampleGame/DependOnAll/Editor/Build/ContentPinFile.cs` | pin の file の読み | digest の意味の文書（読みは変えない） | 呼び出しごと | なし | internal | 既存 test | 210 → 約 212 |
| `.../ContentBaseSelection.cs` | 選んだ base の記録 | `form` の欄 | file | なし | internal | SampleGame test | 135 → 約 150 |
| `.../ContentUnitAcquireStep.cs`（新） | launcher の単位の段（source の列、索引の探し、組の取得、記録、進捗の写し） | 単位の取得の判断 | 1 回の操作 | 公開の Distribution | internal | SampleGame test（fake の取得元） | 0 → 約 170 |
| `.../ContentAcquireLauncher.cs` | 取得の操作 | 単位の段への分岐、installed の一覧の規則、`ContentAcquirePorts` の `artifactSources`・`acquireUnits` | 操作 | 上 | internal | 既存 test | 800 → 約 840（非分割。分岐と結果の写しだけで、単位の判断は新しい file） |
| `.../PlayEntryCandidates.cs` | Play の候補 | 単位の候補、単位の install の除外 | 判定の 1 回 | 公開の Distribution | internal | SampleGame test | 241 → 約 310 |
| `.../ContentDeliveryPlayBridge.cs`・`PurposeLaunchSettings.cs` | 起動の key | 単位の key | 1 回の Play | なし | internal | SampleGame test | 234・137 → 約 265・155 |
| `.../PlayEntryDecision.cs` | 入口の規則 | `ModeKeys`・`ExplicitSettingKeys`、重ねる経路の拒否 | static | なし | internal | 既存 test | 468 → 約 490 |
| `.../PlayEntryTransaction.cs` | 入口の順 | 単位の候補を判定へ渡す | 1 回の Play | 上 | internal | 既存 test | 445 → 約 460 |
| `.../PlayEntryRecord.cs` | Play の record | 単位の欄（形・digest・出所・bootstrap の組・飛ばした単位の候補の理由） | 1 回の Play | なし | internal | 既存 test | 521 → 約 545（警報は既存。宣言的な DTO で非分割） |
| `unity/Assets/Docs/Architecture/35-declared-play-path.md`（新）と 18 章 | Play の入口の文書 | D-12 | 文書 | なし | 文書 | docs-audit | 18 章 685 → 約 600、新 約 90 |
| test（OneStarMaker）: `Tests/BuildContent/Distribution/`（AC-A1〜A7）、`Tests/Editor/Build/ContentOriginHeadWriterTests.cs`（AC-A8）、`Tests/Editor/ContentOverlay/` と同じ形の `Decide` の表の test（AC-B1）、`Tests/Editor/Build/Units/`（AC-B2〜B4）、`Tests/Editor/ContentUnits/`（Play の検証の Build・Start と D-13） | AC の検証 | — | — | — | — | — | — |
| test（SampleGame）: `SampleGame/Tests/Editor/Build/`（AC-C1〜C6） | AC の検証 | — | — | — | — | — | — |

## 4. 実装計画

- 順序（3 つの checkpoint。同じ HANDOFF・PR の中の commit で、途中ごとに A・C・C' や全 EditMode 回帰を置かない）:
  - (0) D-12 の文書の移動だけの commit。
  - **checkpoint 1 配信基盤:** D-2・D-3・D-5・D-7・D-8、head の書き手（`WriteUnits`）。AC-A1〜A8 の offline の test と、起点 filter の限定の test で、単位の revision を解決・取得でき、目的 build の挙動が変わらないことを確かめる。
  - **checkpoint 2 Runtime 起動:** D-10・D-11 の受け側（`Decide`・`Install`・起動の呼び出し）。AC-B1〜B4 の offline の test。
  - **checkpoint 3 Editor 入口と接続:** D-4・D-6・D-9・D-10 の送り側（記録・launcher の単位の段・候補・bridge・入口の rule）と進捗の view。AC-C1〜C6 の offline の test（AC-C6 は入口から `Decide`・`Install` までの接続）、Play の検証の case と driver（§5）、D-13。最後に機械検査と T1。
- 基盤か起動の側が独立に大きく膨らみ、残りを安全に進められないと分かった時だけ、正式の分割を A の新しい revision で評価し直す。
- Phase B は開始の時の `develop` に base を取り直す。
- Phase B から Phase A へ差し戻す条件: 凍結した条件を満たすために、計画外の公開 API（§3 の公開面の欄の外）、asmdef の参照、状態、所有者・寿命の変更が要る時。`ContentAcquisition` の調停に `UnitRevision` を足すと取得元の順・信頼の規則の答えが変わる時。起動の単位の判定を上書きの判定の直後に置けない時。
- 対象外を維持する方法: Player の起動の分岐（単位の key の拒否だけを足す）、上書きの段、SampleGame の宣言と content、HTTP の取得元の code、供給（`ContentUnitSupply`）の中身は変えない。program §8 の行の移し替え（§2.5）は本書の A3 の統合案の commit で program に書いた。

## 5. テストとレビュー計画

- 単体テスト: AC-A1〜A8・AC-B1〜B4・AC-C1〜C6 を §3 の test の置き場に置く。Unity の content build を使わない。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.BuildContent`、`OneStarMaker.Tests.Editor.Build.Units`、`OneStarMaker.Tests.Editor.Build.ContentOriginHeadWriterTests`、`OneStarMaker.Tests.Editor.ContentOverlay`（`Decide` の表の test を同じ形で置く場所。B が置き場を変えたら実在の名前を §6 に書く）、`SampleGame.Tests.Editor.Build`（C が根拠付きで変えてよい。受け入れ条件の追加ではない）。
- 判定必須テスト（GO 候補 head）: (1) 全 EditMode 回帰（`pwsh tools/run-tests.ps1`。合格は XML の failed 0 と root result `Passed`。`-nographics` の VFX テストの Inconclusive は既知で、XML の root result で読む）。(2) Play の検証の `[Explicit]` の case（下の Build・Start）。(3) AC-B6 の構造レビュー。(4) 誤った実装の patch の検査（下）。
- 全 EditMode 回帰の適用除外: なし。
- 統合・Unity テスト: Play の検証（下）。
- 軸ごとの判定の対応（判定 C はこの表で軸を読む。全ての組み合わせは列挙しない）:

| 軸 | 主な保証 | 観測元 | 独立の期待の出所 | NO-GO の例 |
|---|---|---|---|---|
| 配信基盤 | 正しい revision の選択、組の完全な取得、目的 build の不変 | `ContentAcquisitionResult.Attempts`・取得元の包み（`RecordingOrigin` の `Queries`・`Opened`、`MemoryOrigin` の `FindCalls`）・cache の receipt・進捗の列 | publish した `revision.json` の bytes（祖先・単位の bytes）、fixture の file の size | 版 2 の後に後段を照会、欠けても `Acquired`、digest の合った壊れた索引の後に次の source |
| Runtime 起動 | 検証済みの組だけの登録、供給の所有、失敗の後に使える session を残さない | fake の native の `Log`・`RecordingNative` の通し番号、`IsInstalledContentDirectory`、`supply.Session`、`NoReservation`、供給の組の記録 | Build の record の索引から導いた bootstrap の組と単位の木、要求した key の単位 | 拒否で register 1 回、attach の失敗で AM が session を握る、t1 で `group` が登録 |
| Editor 入口 | 候補の規則、cold / warm、記録の保存の条件、key の値、明示設定と重ねる経路 | transaction の port の呼び出しの列と `ApplyForOnePlay` の引数、launcher の port の呼び出し、記録の file の bytes、plan の warnings | test が固定した時刻・cache・pin・設定の値 | 候補の判定だけで warm を主張、失敗で記録を上書き、key の取得元が設定と違う |
| 接続 | 入口が返した key で起動の口が登録し、その形の key で実の native の上で登録と供給が働く | AC-C6 の offline の test と Start の record | Build の record の raw の索引と head の bytes | 入口の key で起動が組の外を登録、t1 で未要求の単位を足す |

- 操作・実行時・目視条件の検証経路:
  - 担当: 動作確認は B の出口。判定 C は判定 C の担当か、判定 C 用に新しく開いた実行担当。
  - 環境・初期状態: S4-4b-2 と同じ。1 つの検証用 worktree（[Harness README](../../tools/Harness/README.md)「実機の検証の scenario」の基盤）、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64、Enter Play Mode は Domain Reload 無効、`-nographics` の batch。driver は `tools/s44b3-content-unit-entry.ps1`（基盤の上の case の列）。合成 fixture は S4-4b-1 の `Tests/Editor/ContentUnits/Fixture/` をそのまま使う（単位の木は `common` → `boot` → `group` → `u1`、`boot` → `u2`。bootstrap は `boot`）。
  - case の置き場: Build と Start は `OneStarMaker/Tests/Editor/ContentUnits/`（Framework の起動の実証なので Framework の test の置き場に置く。host の test assembly に依らない）。入口 → `Decide` → `Install` の接続は、入口が host の code なので `SampleGame/Tests/Editor/Build/` の offline の test（AC-C6）で閉じ、Play の process を使わない。2 つの case は Build の record（取得元の root の path と生の bytes。入力だけ）でつなぎ、asmdef の参照を足さない。driver は run id を 1 つ作り、2 つの record に run id・head の commit・fixture の path・取得元の root・cache root を書かせる。
  - 操作（2 つの Unity process。driver が順に呼ぶ）:
    1. Build（OneStarMaker）: S4-4b-1 と同じ製品の経路で単位に分けて build し、取得元 `o` へ publish し、`ContentOriginHeadWriter.WriteUnits` で版 2 の head を書く。record に索引の digest・単位の identity と manifest の digest・取得元の root を書き、publish した `revision.json` と head の file の生の bytes を record の隣に複製する（判定 C が digest・親の関係・bootstrap の組を製品の code を使わずに計算し直す入力）。
    2. 遮断: S4-4b-2 と同じ固定 patch で fixture の payload の source を消す（以後は遮断した状態）。
    3. Start（OneStarMaker、cache root A）: test が Build の record から公開の `ContentUnitAcquisition.AcquireAsync` で bootstrap の組 B を cache root A に取得し（取得の検証は軸 A の offline の test が持つ。ここでは準備）、Play の前の cache の読み口を record に書く。遮断の確認を record に書いた後、test の中で Play に入り、D-10 の key の集合（値は Build の record の取得元の root・索引の digest・revision と cache root A・固定の予算）を test が作って `AppConfig` にし、製品の `ContentUnitStartup.Decide` と `Install` を通す（key の形が製品の bridge の出力と合うことは AC-C6 が示す）。`Install` の internal の overload には、実の native を `RecordingNative` で包む `backendFor` と、製品が key から作った取得元の列を `DemandOrigin` と同じ形の包みで包んでから実の `ContentUnitSupply` の constructor に渡す `createSupply` を渡す（供給の作り方そのものは製品の物）。route を組み、`SceneU2`、`TexU1` の順に loader で要求し、AC-B5 の 3 つの時点ごとに、登録の列（通し番号つき）・供給の組の記録の全件・要求の候補の identity と digest・供給の取得元の open の列・cache の読み口を record に書き、明示 close で終える。
  - 観測と合否: 構造・値の検査だけ（画像は使わない）。合否は AC-P1（AC-B5 を含む）と下の照合の方式。
  - record の値の出所: 製品の状態の観測か、test の包みが見た事実だけを合否の材料にし、test が自分の意図を書き写した値と、製品の method で算出した期待（例: `WithAncestors` の答えを期待に使う）を使わない。
  - 陽性の対照: Start の t0 の register の件数 2 と t2 の後の 5、t1・t2 の供給の取得元の open が 1 件以上（包みが供給の経路を見ている証拠）、Play の窓の始めと終わりの印の行の捕捉。
  - 判定できない形を残さない: 必須の欄が無い・null・型が違う record、run id・head の commit が case の間で食い違う record はその欄を使う条件の証拠不足、上限つきの待ちの上限に達した record は NO-GO とする（どちらも GO に読み替えない。§2.7）。test は途中で失敗しても、それまでの record を Play を出る前に書き出す。Unity の終了の stall は [Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) の規則で扱う。
  - 保存する証拠と受け渡し: run ごとの外部 root の 2 つの record（Build・Start の JSON）と複製した `revision.json`・head の bytes、`run-tests.ps1` の XML と Unity の log。判定 C は evidence bundle（Artifact Storage）で受け、C' の blind bundle に同じ生の record を入れる。
  - **検証で閉じない範囲:** `AbstractApplicationInitializer` の単位の分岐の呼び出しの箇所（Start は同じ `ContentUnitStartup` の口を test から呼び、入口が返した key で起動する接続は AC-C6 の offline の test で閉じる。AC-B6 の構造レビュー。製品の `Install` の既定の口が渡す `backendFor`（実の backend）と `createSupply`（実の constructor）も AC-B6 で確かめる）、起動の時に読む entry を bootstrap の組から読む形（D-14。合成 fixture は UICommon と SceneResourceMap を持たない）、実際の Play ボタンの UI（`ExitingEditMode` の取り消しと入り直し。AC-C3 は transaction の port で閉じる）。SampleGame の Play ボタンから単位で遊ぶ通しは S4-4b-5 が最初に確かめる。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: (1) launcher を offline の test から走らせて `await ContentAcquireLauncher.Running` で待つ形は、既存の `ContentAcquireLauncherTests` と `PlayEntryAcquisitionTransactionTests.Pin_MissingAtTheOrigin_*` が同じ形で通っている（code で確認）。launcher を Play の process で走らせる case は無い。(2) raw の source の open の観測は、`FindIndexAsync` と `acquireUnits` が source を引数で受け、launcher の `artifactSources` の port で包みを差せる設計にしたので成り立つ（既存の `RecordingOrigin.IndexSource` と同じ形）。初回確認は checkpoint 3 の T1（AC-C4 の (x) の 2 つの面の陽性の対照が通ること）。(3) Start の Play の中の供給の取得元の包みは S4-4b-2 の Play の case と同じ形で、初回確認は checkpoint 2 の後の動作確認（B の session が Build と Start を 1 回走らせる）。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし（Player・人間の観察を使わない）。
- 判定 C の照合 script の方式: **判定 C の offline 実行。** 判定 C の担当が、record（Build・Start の JSON と複製した bytes）を読み、§2.4 の受け入れ条件と下の導出の規則で期待を導いて照合する script を自分で書き、record の複製に対して資格情報・通信の無い環境で実行する。出力は軸（配信基盤・Runtime 起動・Editor 入口・接続・文書）ごとの GO / NO-GO / 証拠不足と、対応する AC。offline の test の軸（AC-A*・AC-B1〜B4・AC-C*）は B の §6 の対応表と XML の test 名と結果で読み（§2.7）、Play の record は下の規則で読む。
  - 導出の規則（人間が読む規則。期待値の file は作らない）: (0) Build と Start の record の run id と head の commit が同じ。複製した `revision.json` の SHA-256 が全ての record の索引の digest と同じ。Start の遮断の確認が真。(0) を満たさなければ全ての軸を証拠不足にする。(1) 判定 C は複製した `revision.json` の JSON を自分で読み、単位の親の関係から bootstrap の組 B（bootstrap とその祖先）と、`u2` の閉包から B を引いた組 {u2}、`u1` の閉包から B ∪ {u2} を引いた組 {group, u1} を導く（製品の `WithAncestors` を使わない）。複製した head の bytes を JSON として読み、`version` が 2、`form` が `units`、`manifestSha256` が複製した `revision.json` の SHA-256、`path` が revision の名前と等しい（canonical。D-2）ことを確かめる（違えば AC-P1 の NO-GO）。Build の record の単位の manifest の digest は複製した `revision.json` の値と等しい（食い違えば規則 (0) と同じく証拠不足。照合の正は複製した `revision.json`）。(2) Start: t0 の cache の読み口の installed の単位の集合が B と等しく、register の列が B の単位だけを親 → 子（親を辿った深さの順）で持ち、組の記録 0。時点ごとの register の差分は前の時点の列の後ろに足された分。t1 で `SceneU2` の要求が成功（loader の結果が成功で Scene が読めた。製品の loader の結果の record から取る）、組の記録が 1 件増えて状態が成功、その単位が {u2}、register の差分が {u2}、候補の identity が `<revision>.u.u2`・digest が複製した `revision.json` の `u2` の manifest の digest。t2 で `TexU1` の要求が成功（loader の結果が成功で asset が非 null）、組の記録が 1 件増えて状態が成功、単位が {group, u1}、register の差分が `group`→`u1`、候補の identity が `<revision>.u.u1`・digest が複製した `revision.json` の `u1` の manifest の digest。t1 の時点で `group`・`u1` の register と取得元の open が無い。陽性の対照（t1・t2 の供給の取得元の open が各 1 件以上、Play の窓の始めと終わりの印の行の捕捉）が無ければ証拠不足（空の trace を正常として通さない）。要求の失敗・候補の identity や digest の違いは NO-GO（観測の不足と実際の失敗を分ける）。
  - 合成の場合（照合の試行に使う。A3 で固定する）: C-1 全て期待どおり（GO）。C-4 Start の t0 の register に `u2`（NO-GO、AC-B5）。C-6 Start の t1 の組の記録の欄が欠ける（証拠不足）。C-7 Start の t0 の cache の読み口に `u2`（NO-GO、AC-B5）。C-9 Start の t0・t2 は正しいが t1 の register の差分が {u2, group}（NO-GO、AC-B5。最初の要求で未要求の単位を足す）。C-10 Start の t1 の組の記録は 1 件増えたが単位が {u1}（NO-GO、AC-B5。組が要求と対応しない）。C-13 Build の record と Start の record の run id が違う（証拠不足）。C-14 Start の t0 の register が 5 件（NO-GO、AC-B5。cache の全単位を登録する誤り）。C-15 複製した head の `path` が revision と違う（NO-GO、AC-P1）。 C-16 Start の t2 の候補の digest が `u2` の manifest の digest（NO-GO、AC-B5）。C-17 Start の t1 の `SceneU2` の要求が失敗（NO-GO、AC-B5）。C-18 Start の t1 の供給の取得元の open が 0 件（証拠不足、AC-B5）。revision 3.2 の C-2・C-3・C-8・C-11・C-12（head の節の誤り）は、head の節を offline の AC-C4 の (x) と AC-C6 へ移したので消した（同じ誤りは offline の test と M-7・M-9 の patch の検査が捕まえる）。
- 誤った実装の patch の検査（offline の軸の「失敗を失敗と言えるか」の証拠。道具は作らず 1 回の手順）: 判定 C の担当（実装していない担当）が、GO 候補 head から捨てる worktree を作り、下の誤った実装を 1 件ずつ小さな patch（製品の code だけを変える）として当て、§6 の対応表で名指した AC の test（または必要な最小の class）だけを `-Filter` で流す。各回は元の head から独立に当て、流した後に戻したことを `git status` と diff で確かめる。検出の成功は「無変更の GO 候補 head で同じ test が Passed で、patch を当てた版が compile と起動を通り、対象の test が該当する保証の違反（assert の失敗の理由）で Failed」のときだけ。compile error・無関係な test の失敗・timeout・対象の test の未実行は検出の成功ではなく、patch を作り直すか、その AC を証拠不足にする。対象の test が Passed のままの AC も証拠不足（§2.7）。各 M の patch・diff と対象の XML（失敗の理由を含む）を evidence に残す。patch の本文は判定 C が凍結版の本文から書く（製品の履歴・Phase A snapshot に入れない）。全回帰や新しい mutation の基盤は作らない。A3 で固定する誤った実装: M-1 調停で版 2 を見た後も後段の取得元を照会する（AC-A2）。M-2 完全さの判定を写しの保存の前の `Inspect` に残す（AC-A5）。M-3 `Install` が cache の全単位を登録する（AC-B3 の (ii)）。M-4 install の後の失敗で `session.CloseAsync()` だけで閉じる（AC-B4）。M-5 `Decide` の単位の key の集合から `content:unitOriginHttp` を落とす（AC-B1）。M-6 単位の install を目的 build の候補から除かない（AC-C1 の (iv)）。M-7 単位の段の失敗の後に全体の取得を呼ぶ（AC-C4 の (v)）。M-8 新しい拒否の rule を `NoVerifiedCandidate` の前に置く（AC-C2）。M-9 key の予算を launcher の設定でなく固定の既定値から作る（AC-C5・AC-C6）。M-10 単位の route の log で `route.Provider` を読む（AC-B3）。
- 機械検査: `pwsh tools/contract-audit.ps1`（path の予算の検査 9 を含む）、`pwsh tools/docs-audit.ps1`。
- A0/A1 主担当・モデル・ベンダー: Phase A の主担当（Anthropic の session）。
- 独立レビュー・証拠の監査の担当・モデル・ベンダー: OpenAI（Codex CLI）を優先し、使えなければ Phase A〜C に関与していない Anthropic の新しい session とし `独立性制約あり` と記録する（2026-12-05 以降、xAI の経路は使えない）。
- 独立性の推奨（別系列）を満たせない場合の記録: A2 と §5.4 の軸ごとの計画レビューは Anthropic の、起草と会話を共有しない別の担当で行った。OpenAI は独立レビュー・証拠の監査に回すので、Phase A の独立性は「同じ系列の別の担当」に留まる（`独立性制約あり`、共通の盲点がありうる）。

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビュー（2026-12-05。全て Anthropic の、起草と会話を共有しない別の担当。起草と同じ系列なので `独立性制約あり`。互いの指摘は渡していない）:
  - **目的レビュー:** 入力は A1 終了時点の §1 の目的・利用者の 2 欄の原文だけ（sha256 `b47ff4e95be9724141c81a01b011e444e17367a35b11edb08c1916297b3334db`）。問いは「何を保証すべきか」「何を作らないべきか」の 2 つ。
  - **A0 だけからの代替構成（high risk）:** 目的レビューの回答を記録した後に同じ担当へ渡した。入力は固定 base `ab395dd6480b` の clean な detached checkout と、目的・利用者、現況の表の第 1・2 列、program の S4-4b-3 の行、移送された入力 3 項だけの抜き出し（sha256 `d80357d8f3bbc00d6f1a524c06fcc66424a274bb1972e4ff2318cd5e9137f99a`）。初稿は読ませていない。やり直しが要る時の目的レビューの担当は、未関与の別の担当を使う。
  - **アーキテクチャゲート:** 入力は同じ固定 base の clean な detached checkout と、本書 A1 初稿の固定 copy（sha256 `35c641e9cfde89f0f1ac61554e2dc83a985817a023939cd6c242ede5ac8ad89f`）。計画の対象は実装済みと仮定する枠を指示した。指摘 11 件（blocker 3、major 5、minor 3）。不変条件 N3・N6 は破れず、N1・N5 に順序つきの破れ、N2・N4 に条件つきの破れを示した。
- A3 統合担当: Phase A の主担当。採否（下の表の AC の番号は revision 2 の物。revision 3 で軸ごとに付け直した）:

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

- 1 巡目（owner、PR #243 の 2 件のコメント、2026-12-05。対象 revision 2 / `a6a1c452`。計画と関連の base code の静的レビューで、Unity の実行は無い）。主担当が採否を決めた。目的・利用者の 2 欄は変えていない。

| # | 指摘（要約） | 採否 | 反映 |
|---|---|---|---|
| R1-1 | S4-4b-6 への移送を支持。追加の正式の分割は勧めず、Phase B の中の 3 つの checkpoint（基盤・起動・入口と統合）を明示する。途中で A・C・C' や全回帰を足さない。D-12 は別 commit で足りる | 採用 | §4 の 3 つの checkpoint、§2.7 の「途中の限定の test は正式の判定ではない」 |
| R1-2（major） | head の path と索引の所在を一致させる | 採用（canonical に限る） | D-2（版 2 の path は revision と等しい物だけ。読み手は違えば壊れている、書き手は revision を書く。宣言の所在を引き継がない）、AC-A1 の非既定の path の case |
| R1-3（major） | 索引の構造の検証と要求の文脈の照合を混同しない。取得・候補・起動でも照合が残ることを書く。digest の合った壊れた索引・取消・選んだ版 2 の索引や組が取れない時に、目的 build や下位の head へ移らない | 採用 | D-5（`IdentityMismatch`・`Canceled` で止まる、各段の照合の所在）、D-6（単位の段に入った後の失敗は取得の失敗で終わる）、AC-A4・AC-C4 の (v) |
| R1-4 | 検証の主張を合わせる。一気通貫の実証ではない。AC-P2 を別の Play の証明に使わない | 採用 | §2.3 の問いの文、§5 の「検証で閉じない範囲」、AC-P2 の文 |
| R2-A | 配信基盤: 調停（PinnedOnly・版 2 の後に移らない）と digest の確定後の取得の区別、競合の入力、照会の列と到達しない下位の head の観測、pin の形の判別の各失敗、組の期待を索引の bytes から独立に導く、空・部分の cache、読み直しの欠けの決定的な注入、進捗の独立の算出、目的 build の不変を独立の対照に | 採用 | AC-A1〜A8。読み直しの前の注入に internal の hook（D-8。既存の seam が無いことを code で確かめた）、読み直しの lock の失敗を `Incomplete` に（`Inspect` の例外が外へ漏れることを code で確かめた） |
| R2-B | Runtime 起動: 拒否の表と拒否の時の native・install・attach 0、有効な組の identity と順・install した session と供給の session の同一、登録の後の失敗の注入と close・lease、Start の 3 つの時点、未要求の単位の早い登録・取得の反例、供給の側の open の観測の可否、接続点の構造レビュー | 採用 | AC-B1〜B6。fake の native を差す `backendFor` と、attach の失敗を注入する `createSupply` の internal の overload（製品に seam が無いことを code で確かめた）。install の後の失敗は `CloseContentDirectoryAsync` で閉じる（D-11）。供給の側の open は `DemandOrigin` と同じ形の包みで取得元の open まで観測でき、cache の file と native の読みは観測しないので、主張を登録・組・取得元の open に限った（AC-B5） |
| R2-C | Editor 入口: 候補の各規則を固定の時刻で別々に、失敗・取消で記録を上書きしない、きっかけの到達、AC-P2 の自明さを transaction の port で置き換える、raw の source と `Find` の 2 つの観測面、key の全ての値、明示の key と重ねる経路の副作用 0 | 採用 | AC-C1〜C5、AC-P2 を cold の取得の観測に限った。raw の open を見るため `FindIndexAsync` と `acquireUnits` が source を引数で受け、launcher に `artifactSources` の port を足した（code の中で `LocalContentArtifactSource` を作ると包みに写らないことを code で確かめた）。Head・Pin の陽性の対照に 2 つの面の open を置いた |
| R2-D | 判定 C の計画: 軸・保証・反例・観測元・独立の期待・NO-GO・test の対応、raw の索引と head の bytes を証拠に、run id で関連づけ、合成の反例 (a)〜(e)、軸ごとの判定の出力、取り直しの範囲、未知の観測経路を先に調べる | 採用 | §5 の軸の表、Build の record に `revision.json` と head の bytes の複製、run id と head の commit、合成の場合 C-8〜C-13（(a)→C-8、(b)→C-9、(c)→C-10、(d)→C-11、(e)→C-12）、§2.7、§5 の未知の操作経路（既存 test の形で疎通を確かめた範囲と、checkpoint 3 の動作確認で確かめる範囲を分けた） |

- 2 巡目（owner、PR #243 のコメント、2026-12-05。対象 revision 3.1 / `e695c505`。静的レビュー）。結論は「分けなくてよい。1 巡目の指摘は解消。答え分けが成り立っていない所が 2 つ。flow.md の 2 巡目の阻害の基準に当たる指摘は無い」。主担当が全て採用した。

| # | 指摘（要約） | 採否 | 反映 |
|---|---|---|---|
| R2-1（major） | 接続の検証の前提が誤り（`SampleGame.Tests.Editor` は Runtime の internal も見える）。key を test が JSON に書いて別の process が読むと、受け渡しの誤りが製品の誤りと区別できず、入口が渡した値そのものも見えない | 採用（ゲート 1 の採否で置き場を分けた時の読みが誤っていた） | HeadStart を 1 つの case・1 つの process に（key は process も file もまたがない）、offline の接続の test AC-C6、Pin の cold を offline の AC-C4 の (ii) へ移した。Unity の process は 4 から 2 に。合成の場合と導出の規則の Head・Pin の部分を直し、影響する場合の照合の試行をやり直した（§5.3） |
| R2-2a（major） | offline の軸に証拠不足の規則が無く、test を書き忘れた AC の小項目が GO に読める | 採用 | §2.7（B の §6 の「AC の小項目 → test の完全名」の表、表・XML に無い・`Passed` 以外は証拠不足、`Failed` は NO-GO）、§6 の指示 |
| R2-2b（major） | offline の test が誤りを捕まえることを示す証拠が無い | 採用 | §5 の誤った実装の patch の検査（M-1〜M-10 を A3 で固定。判定 C が捨てる worktree で当てて起点 filter を流し、名指した AC の test が赤でなければ証拠不足） |
| 小 1 | 製品の `Install` の既定の口が 1 回も走らない | 採用 | HeadStart の `createSupply` は製品が作った取得元を包んで実の constructor に渡すだけ、既定の `backendFor`・`createSupply` を AC-B6 の構造レビューの項目に |
| 小 2・3 | §3 の古い AC の番号、§0 の票の照合の試行の文 | 採用 | §3、§0 |

- 2 巡目への訂正と追加（owner、PR #243 のコメント、2026-12-05。revision 3.2 の凍結の後。物差しは「Framework と開発体験」で SampleGame は題材。2 巡目の基準で止める指摘ではない）。主担当が全て採用し、検証の経路と受け入れ条件が変わるので revision 3.3 として Phase A を再開した。

| # | 指摘（要約） | 採否 | 反映 |
|---|---|---|---|
| 訂正 | R2-1 の 2（Head と Start を SampleGame の test にまとめる）を取り下げる。Start は Framework の起動の実証で、host の test assembly に依らせない。接続は offline の test で閉じ、Start は test が作った key で通す。Head の Play の process は要らない | 採用 | Build と Start を `OneStarMaker/Tests/Editor/ContentUnits/` に戻した（§5）。AC-P1 を Start の実証に、head の節の観測を offline の AC-C4 の (x) へ、key の集合の照合を AC-C6 へ移した。合成の場合の C-2・C-3・C-8・C-11・C-12 を消した |
| 追加 1 | SampleGame の無い素の project の公開の経路が無い（program §4.4）。入口を Framework の Editor adapter へ移すかは program の入力に残す | 採用 | §2.11（公開の経路と、今の公開面の欠け 2 つ）、§2.6（移すかの判断を harvest で移送した入力に書く） |
| 追加 2 | 単位の build・publish の製品の入口（menu）を S4-4b-5 から独立の行にする | 採用 | program の新しい行 S4-4b-7、S4-4b-5 の開始の条件に S4-4b-7 を足した（§2.5・§2.6） |

- 再確認（owner、PR #243 のコメント、2026-12-05。対象 revision 3.3 / `076a23d5`。静的レビュー）。結論は「分割・Framework と host の検証境界・後続への移送を支持。再設計は不要。局所的な判定条件の整合を取って凍結を推奨」。主担当が全て採用し revision 3.4 にした。

| # | 指摘（要約） | 採否 | 反映 |
|---|---|---|---|
| RC-1 | 純関数の `Decide` は索引を読まないので「buildIdentity が索引の revision と違う」を判定できない | 採用 | AC-B1 は欠け・空・形の違いだけ、索引の revision との不一致は AC-B2（`Install` の中・native の登録の前）、D-10 の文 |
| RC-2 | 照合の規則に、t2 の候補の identity・digest の raw の索引との照合、loader の要求そのものの成功、陽性の対照の必須が無い。空の trace を正常として通さない | 採用 | 導出の規則 (2)、合成の場合 C-16〜C-18、影響する場合の照合の試行（§5.3） |
| RC-3 | 接続の軸の判定に AC-C6 が入っていない。AC-B6・AC-D1 を XML の Passed で読まない | 採用 | §2.7、§4 の checkpoint 3、§5 の単体テストの範囲 |
| RC-4 | patch の検査の「赤」の意味と費用を固定する（名指した test だけ、無変更の head で Passed、compile error・無関係な失敗・timeout・未実行は検出に数えない、独立に当てて戻す、patch と XML を evidence に） | 採用 | §5 の誤った実装の patch の検査 |

- 照合の試行のやり直し（revision 3.3 の時）: しない。revision 3.3 は合成の場合を消しただけで、残る場合（C-1・C-4・C-6・C-7・C-9・C-10・C-13・C-14・C-15）が読む導出の規則（(0) と Start の規則）の文言は revision 3.2 の試行の時と同じで、期待も変えていない。
- 影響する A2 観点の再レビュー: 要らない（置き場を Framework の test に戻し、観測を offline へ移しただけで、構成・責務・公開面を変えていない）。

- 影響する A2 観点の再レビュー（1 巡目の反映の時）: アーキテクチャゲートの観点（責務の置き場・公開面・test の境界）は、test 用の internal の口（hook・overload・port）と判定の構造を足したので、§5.4 の軸ごとの計画レビューが兼ねる。目的レビューのやり直しは要らない（2 欄を変えていない）。

### 5.3 照合の試行（phase-a.md。凍結の直前）

- 2026-12-05、revision 3.1 の本文（固定 copy の sha256 `de6fd21c6d04c27a9df5c5a33994cc3b841a3738a639d2a45fd85c0d9074fc0d`）に対して行った。担当は起草・統合をしていない新しい担当（同じ系列。`独立性制約あり`）。渡したのは期待の導出に要る節の抜き出し（AC-B5・接続の AC、§2.7、§5 の操作と照合の方式・導出の規則・合成の場合。sha256 `d3e070587016f95b86789282ab19e6d39f2234658de8baf36dafa76a9ec5413e`）だけで、レビューの記録・会話・他の file は渡していない。合成の場合の文に期待の答えが書いてあるので **盲検ではない**。
- 比較の正本: 主担当は試行の前に場合ごとの期待（C-1 は GO、C-6・C-12a・C-13 は証拠不足、他の 12 件は NO-GO）を固定した。担当は規則から record の形と照合の script を自分で書き（期待の答えを code に書かず、bootstrap の組と閉包を複製した `revision.json` の親の関係から自分で導いた）、GO の合成 record に各場合の条件を当てて走らせた。
- 結果（試行した版の結果で、凍結版の検証ではない）: 一致 16、不一致 0、未実施 0。引いた AC は 2 か所で期待とずれた（AC-B5 の場合に AC-P1 を併記した。C-11 で AC-C5 を引かなかった）。
- 答えを変える読みの分かれと採否:
  1. 欄の欠けは NO-GO か証拠不足か（§2.7 は NO-GO、C-6 は証拠不足で、本文が食い違っていた。NO-GO と読むと C-6 が変わる）→ 証拠不足に揃えた（§2.7、§5 の「判定できない形を残さない」）。期待の文言は変えていない。
  2. Head・Pin の取得の後の cache は「B の外が無い」か「B と等しい」か（部分集合で読むと C-8 が GO になる）→「B と等しい」にした（導出の規則 (2)(3)(4)）。期待は変えていない。
  3. raw の面の open が 0 件の時に、先に証拠不足にするか、revision.json の open の不在で NO-GO にするか（逆の順だと C-12a が NO-GO）→ 0 件なら先に証拠不足（規則 (2)(4)）。期待は変えていない。
  4. AC-P1 が AC-B5 を含むか（含まないと読むと接続の軸だけが GO になる場合がある。総合は変わらない）→ 含む（§2.7）。C-11 の引く AC を AC-P1 だけにした（AC-C5 は offline の軸）。
  - 答えを変えない読み（規則 (0) の扱い、key の一覧、register の順の読み、総合の決め方、照会の件数の数え方ほか 9 件）は、規則 (0) の扱い・register の順・総合の決め方・照会の件数を本文に書き足し、他は判定 C の書き手の裁量に残した。
- 影響する場合の期待と凍結版の本文の整合: 上の 4 件の修正の後、16 件の期待（文言を変えたのは C-11 の引く AC だけ）が本文の規則と合うことを主担当が読み直して確かめた。試行の script・合成の record は凍結版に対して作った物ではないので、git にも Phase A snapshot にも入れない（判定 C は凍結版から書き直す）。
- **revision 3.2 でのやり直し**（外部計画レビューの 2 巡目の R2-1 で Head と Start を 1 つの record にし、Pin を offline へ移したので、影響する場合だけ）: 本文の固定 copy の sha256 `c4915a527ab28e9165ec350ad3fa0548df46d739a763ed8fbab2301e858a1c25`、渡した抜き出しの sha256 `dff4a73e8656faec1bfd90c5e100d93214bd0680d07cb4a5f3fddd55c936d23b`。担当は前回と別の新しい担当（同じ系列、`独立性制約あり`、盲検ではない）。主担当が先に固定した期待（C-1 は GO、C-6・C-12・C-13 は証拠不足、他の 10 件は NO-GO。C-5 は offline へ移して消し、C-12a・C-12b は C-12 にまとめた）に対し、一致 14、不一致 0、未実施 0。答えを変える読みの分かれと採否: (1) 期待する key の集合が規則に無く、実際の key の名前によっては C-1 が NO-GO に落ちうる → 導出の規則 (2) に D-10 の key の集合と各値の出所、禁止の key を書いた。(2) raw の面の open が 0 件の時の証拠不足を record 全体に掛けるか → 接続の軸だけに掛け、start の節は判定を続ける（規則 (2)）。(3) head の節の結果の種類を照合しない → 単位の取得の `Acquired` を規則 (2) に足した。期待の文言はどれも変えていない。答えを変えない読み（規則 (0) の優先、軸の中の優先、register の順の読み、時点ごとの open の厳しさ、成功の状態の文字列ほか）は判定 C の書き手の裁量に残した。
- 影響する A2 観点の再レビューの要否: 要らない（判定の読みの確定で、構成・責務・公開面を変えていない）。

- **revision 3.4 での追加の試行**（再確認のレビューの RC-2 で導出の規則 (2) に要求の成功・t2 の候補の照合・陽性の対照を足し、C-16〜C-18 を足したので、影響する場合だけ）: 本文の固定 copy の sha256 `af8d2e43c26d72f41cc0c8afa0cc380866728fb63b44d9268cf7a675869b7285`、渡した抜き出しの sha256 `18fd8d36298797f7194be220d267df69db7823eb384d6817854e6114465de868`。担当は前の 2 回と別の新しい担当（同じ系列、`独立性制約あり`、盲検ではない）。主担当が先に固定した期待（C-1 は GO、C-16・C-17 は NO-GO、C-18 は証拠不足）に対し、一致 4、不一致 0、未実施 0。答えを変えうる読みと採否: (1) 版 2 の head の canonical の定義が規則に無く、担当が別の path の形を仮定した（定義しだいで C-1 が NO-GO になりうる）→ 規則 (1) に `version`・`form`・`manifestSha256`・`path` の各値を書いた。(2) Build の record の単位の digest と複製した `revision.json` が食い違う時の正 → 複製した `revision.json` を正とし、食い違いは証拠不足（規則 (1)）。期待の文言は変えていない。答えを変えない読み（合成の欄の連動、要求の成功の 2 つの欄、規則 (0) の優先）は判定 C の書き手の裁量に残した。

### 5.4 軸ごとの独立の計画レビュー（owner の追加方針）

- 2026-12-05。owner の 2 件目のコメントの「各軸について、今の計画で誤った実装を GO にしないかを独立に検討する」に従い、revision 3 の固定 copy（sha256 `9965da524db274720d12fecfc2d4b3d1e5c0b8fb46b14dcab1529c86764c9449`）と固定 base `ab395dd6` の clean な detached checkout を、軸ごとに別の担当 3 件に渡した（全て Anthropic の、起草と会話を共有しない別の担当。`独立性制約あり`。互いの指摘は渡していない。計画の対象は実装済みと仮定する枠を指示した）。問いは「誤った実装の候補ごとに、それを殺す AC・観測・導出の規則があるか」。
- 結果: 軸 A は blocker 1・major 3・minor 6、軸 B は blocker 2・major 2・minor 4、軸 C は blocker 1・major 4・minor 6。3 軸とも「このままでは凍結できない」で、全ての指摘を採用して revision 3.1 にした（不採用 0）。主な物:

| 軸・# | 誤った実装が GO になる経路（要約） | 反映 |
|---|---|---|
| A-1（blocker） | 完全さの判定を保存の前の `Inspect` に残したまま hook を足しても AC-A5 が通る | D-8（判定は保存の後の読み直し 1 か所、hook は overload の引数で 1 回）、AC-A5（hook の時点で写しが在る、1 回だけ）、AC-B6 の構造レビュー |
| A-2 | 本番の `IndexedContentOrigin` が版 2 を `Whole` として返しても軸 A で通る（`MemoryOrigin` は test の写し） | AC-A2 の 2 番目を製品の Directory の取得元、AC-A3 に revision を指定しない照会 |
| A-3 | 作成と読みが同じ誤りを持つ、書き手が別の digest を書く | AC-A1 の正例を字面の JSON、AC-A8 で test が自分で SHA-256 した値と比べる、合成 C-15 |
| A-4 | 単位の大きさが同じ fixture では進捗の誤った集計が通る | AC-A6（大きさを変える、各報告を照合、同期の `IProgress`） |
| A-5〜10 | 例外を投げる source・上限・attempt の文字列・`form` の状態・total 0・部分の cache の観測・C-12 の二択 | D-2・D-5、AC-A2・A4・A5・A6、C-12a・C-12b |
| B-1（blocker） | 起動の log が単位の route で `route.Provider` を読んで必ず例外になるのに、Start も AC-B3 も route を自分で組むので踏まない | D-11（`FormatWired` を static に切り出し単位の供給元を出す）、AC-B3、AC-B6 |
| B-2（blocker） | cache の全単位を登録する誤りが、cache に組しか無い case だけでは通る | AC-B3 の (ii)（cache に全単位）、合成 C-14 |
| B-3 | initializer が key の名前や「どれかの key」の集合を誤っても test が写し直すので通る | D-11 の `Decide(AppConfig, …)`、AC-B1（6 key の各々を単独で） |
| B-4 | 供給の取得元が key と違っても観測できない、attach の失敗を注入できない | D-11 の `createSupply` の形、AC-B3 の取得元・予算・cache root の照合 |
| B-5〜8 | 付け忘れ、既存の key の必須、登録の前の拒否の書き方、増えた組の状態 | AC-B2・B3・B5、D-10、導出の規則 (3) |
| C-1（blocker） | 入口が key の予算・取得元を launcher の設定と違う所から作っても、bridge の純関数の test では通る | D-9（入口と launcher が同じ設定の関数）、AC-C5（設定 → 候補 → key）、AC-B6 |
| C-2 | 新しい rule を `NoVerifiedCandidate` より前に置くと理由が「state changed」に書き換わるのに Blocked だけ見て通る | D-9 の (e)（判定の順どおり後に置く）、AC-C2、§4 の差し戻し条件から外した |
| C-3 | 時刻が等しい時、名前の順で偶然通る | AC-C1 の (ii)（名前の順が両方向の 2 つの fixture） |
| C-4 | AC-C3 が World の固定値を写すだけで自明。取消の時の base の契約と食い違う | AC-C3（製品の候補の判定と bridge を `CollectFacts` に、取得の port が実際に install）、取消と installed の目的 build の case |
| C-5 | 単位の候補の検証の公開の口と宣言の照合が未定 | D-9（公開の `VerifyInstalledSet`、宣言は bootstrap の単位の manifest）、AC-C1 の (vi) |
| C-6〜11 | SampleGame の test の fixture の作り方、pin の失敗の列挙、source の渡し方、進捗の view と record の欄、pin の digest がどちらにも合わない・空文字・installed の一覧 | AC-C1・C4・C5 |

- 影響する観点の再レビュー: 行わない。変更は各担当の修正案を採った物で、構成（入口・起動・head の調停の位置・責務の置き場）は revision 2 から変えていない。外部計画レビューの 2 巡目が修正差分を読む。

## 6. Phase B 実装結果

- 実装 commit: `872b8a2c`（(0) D-12 の文書の移動）→ `a7c5d555`（checkpoint 1 配信基盤）→ `37156f0f`（checkpoint 2 Runtime 起動）→ `49b4664b`（checkpoint 3 Editor 入口と接続、Play の検証の case と driver、D-13）。base は `ab395dd6`（開始の時の `develop` から動いていない。rebase なし）。
- D-12: 18 章の節の文の集合と 35 章の文の集合を比べる script の出力は `old 418 new 418 equal True`。
- B 適応（設計の意味を変えない実装の選択。発見 C はここを読む）:
  1. 起動の記録の行 `FormatRegistered` は `ContentUnitStartup` に置き、`AbstractApplicationInitializer.FormatWired` と対にした（route の行は既存の initializer の側）。
  2. 単位の route の供給元の identity を読むため `RegisteredUnitsProvider.Identity` を足した（internal）。
  3. 起動が作る取得元の id は `content-units-directory`・`content-units-http`（`ContentUnitStartup.Origins`）。設定の順（directory → HTTP）が当たる順。
  4. 単位の session の `Declaration` は `common` の単位の宣言を使う（bootstrap の組のうち全単位が共有する祖先）。
  5. launcher の installed の一覧は、目的 build の候補の判定と同じ `PlayEntryCandidates.Select` から作る（単位の install を目的 build に数えない。AC-C4 (ix)）。
  6. `ContentUnitAcquisition` の索引の探し方（`FindIndexAsync`・`VerifyInstalledSet`）を `ContentUnitIndexSearch.cs` に分けた（file が 500 行を超えたため。partial、公開面は §3 のまま）。
  7. AC-B1 の `Decide` の表の test は `OneStarMaker.Tests.Bootstrap.ContentUnitStartupDecideTests`（`Tests/Bootstrap/`）に置いた。`AppConfig`・`IConfigProvider` は `OneStarMaker.Foundation` にあり、`OneStarMaker.Tests.Editor` の asmdef はそれを参照しない（参照は足さない）。起点 filter には `OneStarMaker.Tests.Bootstrap.ContentUnitStartupDecideTests` を足す。
  8. 同じ理由で、`OneStarMaker.Tests.Editor` の test（AC-B2〜B4 と Play の case）が key と値から `Decide` を通すための internal の seam `ContentUnitStartup.DecideFromValues(values, isEditorPlay, requiredPlayer)` を足した。中で固定の値の `IConfigProvider` から本物の `AppConfig` を作り、同じ `Decide` を呼ぶ（判定は複製しない）。
  9. `PlayEntryCandidates` の単位の pin の照合は、`DependOnAll.Editor` から Runtime の internal（`ContentManifestValidation`・`ContentDeliveryFiles`）に届かないので、索引の写し（`indexes/<set>/<rev>.json`）の bytes の SHA-256 を自分で計算して digest と比べる。大きさの上限の検査はしない（写しは取得の口が digest で検証して置いた物）。
  10. Play の case の Start は D-10 の key のうち取得元を directory だけ置く（fixture に HTTP の取得元が無い）。HTTP の取得元の列と id は AC-B3・AC-C6 の offline の test が確かめる。
- T1 の途中の修正（記録）: checkpoint 2・3 の 1 回目の T1 は compile error（上の 7〜9 の asmdef の到達）。2 回目は `ContentUnitStartupInstallTests` の `Assert.CatchAsync` が async の test の中で `Install` を同期で待ち、main thread へ戻る継続が詰まって止まった（XML 無し。Unity を止めた）。await する補助に替えた。3 回目は AC-B4 (i) の test が「先に install した別の port」を process の登録（`ContentDirectorySession.Register`）で作っていて、install の前に「already registered」で落ち、その登録が残って後の 3 件も落ちた。process の登録を持たない fake の port に替え、片付けを `finally` に入れた。どれも test の側の不具合で、製品の code は変えていない。
- 起点 filter（T1）の結果:
  - checkpoint 1: `OneStarMaker.Tests.BuildContent|OneStarMaker.Tests.Editor.Build.ContentOriginHeadWriterTests|OneStarMaker.Tests.Editor.Build.Units` 640 件全て成功。
  - checkpoint 2・3: `OneStarMaker.Tests.Bootstrap.ContentUnitStartupDecideTests|OneStarMaker.Tests.Editor.ContentOverlay|OneStarMaker.Tests.Editor.Build.Units|SampleGame.Tests.Editor.Build` 787 件中 763 件成功。失敗 24 件のうち 20 件は `PlayerOverlayEndToEndTests` の `[Explicit]` の driver の case（名前空間の filter が選び、`S42_RUN_ID` が無いので失敗。この slice は触っていない）、4 件は上の AC-B4 (i) の test とその巻き込み。修正の後、`OneStarMaker.Tests.Editor.Build.Units|SampleGame.Tests.Editor.Build.PlayEntryUnitTransactionTests` 109 件全て成功。
  - 終了の stall: checkpoint 2・3 の 787 件の run は XML の完成（21:48）の後に Unity が残り（1 thread、CPU が増え続ける）、CIM で確かめて止めた。成功の証拠にしない（[Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則)）。109 件の run は自然終了。
- 機械検査: `pwsh tools/contract-audit.ps1` errors 0・warnings 0。`pwsh tools/docs-audit.ps1` errors 0（警告 2 件は別の HANDOFF の既存の物）。
- 流していない物: 全 EditMode 回帰と判定必須の Play の検証（判定 C が 1 回取る）。誤った実装の patch の検査（M-1〜M-10。判定 C）。

#### AC の小項目 → test の完全名

| AC | test（完全名。parameterized は method 名まで） |
|---|---|
| AC-A1 | `OneStarMaker.Tests.BuildContent.Distribution.ContentOriginHeadTests.UnitsHead_WrittenAsText_IsPresentWithTheUnitsFormAndItsValues`、`…ContentOriginHeadTests.UnitsHead_RejectedShapes` |
| AC-A2 | `OneStarMaker.Tests.BuildContent.Distribution.ContentUnitRevisionArbitrationTests.UnitsHeadAfterAPinnedOnlyOrigin_EndsAsUnitRevisionWithoutTouchingTheOthers`、`….BrokenUnitsHead_MovesToTheNextOriginByTheCurrentRules`、`….Pin_NeverReadsTheUnitsHead` |
| AC-A3 | `OneStarMaker.Tests.BuildContent.Distribution.IndexedContentOriginTests.UnitsHead_HeadQueryIsAUnitsEntry_RevisionQueryIgnoresTheHead` |
| AC-A4 | `OneStarMaker.Tests.BuildContent.Distribution.ContentUnitIndexSearchTests.AbsentThenAnotherDigestThenTheRightBytes_FoundInTheThirdAfterOpeningEachInOrder`、`….ThrowingSourceThenTwoRightSources_FoundInTheSecondAndTheThirdIsNeverOpened`、`….BytesOverTheLimit_MoveToTheNextSource`、`….MatchingDigestWithABrokenStructure_StopsAsIndexInvalidBeforeAWellFormedLaterSource`、`….MatchingDigestForAnotherIdentity_StopsAsIdentityMismatch`、`….CanceledWhileReading_EndsCanceledAndNeverOpensTheLaterSource`、`….NowhereToBeFound_IsNotFound` |
| AC-A5 | `OneStarMaker.Tests.BuildContent.Distribution.ContentUnitSetAcquisitionTests.EmptyCache_ChoosingBoot_InstallsOnlyItsClosureAndTouchesNothingElse`、`….CacheWithCommonOnly_TakesOnlyBootAndLeavesCommonUntouched`、`….UnitRemovedAfterTheIndexCopyWasSaved_IsIncomplete`、`….CacheLockHeldWhileConfirming_IsIncompleteWithoutThrowing` |
| AC-A6 | `…ContentUnitSetAcquisitionTests.Progress_EmptyCache_SumsTheSetAndEndsAtTheTotal`、`….Progress_PartialCache_LeavesTheInstalledUnitOutOfTheTotal`、`….Progress_AllInstalled_ReportsNothing` |
| AC-A7 | 既存の `OneStarMaker.Tests.BuildContent.Distribution.ContentAcquisitionTests` の全件（64 件。名指しの 4 件を含む）、`OneStarMaker.Tests.BuildContent.Distribution.HttpContentOriginTests` の全件（27 件）、`OneStarMaker.Tests.Editor.Build.ContentOriginHeadWriterTests` の既存の全件。checkpoint 1 の T1 で全て成功 |
| AC-A8 | `OneStarMaker.Tests.Editor.Build.ContentOriginHeadWriterTests.WriteUnits_WritesVersionTwoWhoseDigestIsTheIndexBytes`、`….WriteUnits_ReplacesAVersionOneHeadAndWriteReplacesItBack`、`….WriteUnits_LeavesABrokenExistingHeadUnchanged`、`….WriteUnits_IndexChangedSinceThePublish_IsNotWritten` |
| AC-B1 | `OneStarMaker.Tests.Bootstrap.ContentUnitStartupDecideTests` の全件（`ValidUnitSettings_AreUnitsWithEveryValue`、`OneOriginIsEnough`、`NoUnitKey_IsNone`、`EachUnitKeyAlone_IsRejectedNotNone`、`MissingEmptyOrMalformedValue_IsRejectedNamingTheKey`、`NoOrigin_IsRejected`、`ModeOtherThanDirectory_IsRejected`、`CombinedWithAnotherStartupKey_IsRejected`、`RequiredPlayer_IsRejected`、`NotEditorPlay_IsRejected`、`TheUnitKeySetIsTheSixNames`。49 件） |
| AC-B2 | `OneStarMaker.Tests.Editor.Build.Units.ContentUnitStartupInstallTests.RejectionBeforeRegistration_HasNoSideEffect` |
| AC-B3 | `…ContentUnitStartupInstallTests.ValidSet_RegistersOnlyTheBootstrapSetAndAttachesTheSupply`（(i) `False`・(ii) `True`） |
| AC-B4 | (i) `…ContentUnitStartupInstallTests.InstallFailure_ClosesTheSessionAndLeavesNoReservation`、(ii) `….FailureAfterInstall_ClosesTheAssetManagementDirectory` |
| AC-B5 | Play の case `OneStarMaker.Tests.Editor.ContentUnits.ContentUnitEntryCases.Start`（`[Explicit]`。driver `tools/s44b3-content-unit-entry.ps1`）の record の `points`（t0・t1・t2） |
| AC-B6 | 構造レビュー（判定 C。test にしない） |
| AC-C1 | (i) `SampleGame.Tests.Editor.Build.PlayEntryUnitCandidatesTests.UnitPin_WithTheSetInstalled_IsTheUnitCandidate`、`….UnitPin_WithTheSetIncomplete_HasNoCandidateEvenWithAWholeBuildInstalled`、`….PinDigestMatchingNeither_HasNoCandidateAndTheFailureNamesThePin`。(ii) `….RecordedUnitEntryAgainstAWholeInstall_TheNewerWinsAndATieIsTheWholeBuild`。(iii) `….RecordedUnitSetMissing_IsSkippedWithAWarningInThePlanAndThePlayRecord`。(iv) `….NewerUnitInstallAlone_IsNotAWholeBuildCandidate`。(v) 既存の `SampleGame.Tests.Editor.Build.PlayEntryCandidatesTests` の全件（26 件）。(vi) `….UnitCandidateWithAnotherDeclaration_IsNotACandidate`。(vii) `….UnitCandidatePlay_RecordsTheFormDigestSourceAndBootstrapSet` |
| AC-C2 | 判定の行 `SampleGame.Tests.Editor.Build.PlayEntryUnitCandidatesTests.UnitCandidateOnAnOverlayRoute_IsRejectedByTheNewRule`。transaction の行 `SampleGame.Tests.Editor.Build.PlayEntryUnitTransactionTests.OverlayRouteWithAUnitCandidate_IsBlockedWithoutAnyEffect`、`….OverlayRouteBecomingAUnitCandidateAfterTheAcquisition_IsBlockedWithTheNewRule`。既存の行の不変は `SampleGame.Tests.Editor.Build.PlayEntryDecisionTests` の全件（`ModeKeys_AreTheThreeModeKeysAndTheSixUnitKeys` を含む） |
| AC-C3 | `SampleGame.Tests.Editor.Build.PlayEntryUnitTransactionTests.Cold_AcquiresOnceThenEntersWithTheUnitValues`、`….Warm_EntersWithoutAcquiringWithTheSameValues`、`….FailedOrCanceledWithoutAnyCandidate_DoesNotEnter`、`….CanceledWithAnInstalledWholeBuild_EntersWithTheWarningAsBefore` |
| AC-C4 | (i)(viii)(ix)(x) `SampleGame.Tests.Editor.Build.ContentUnitAcquireStepTests.NoPin_UnitsHead_AcquiresTheBootstrapSetAndRecordsIt`。(ii) `….UnitPin_Cold_UsesOnlyThePinnedIndexWithoutTheHead`。(iii) `….WholePin_LooksForTheIndexThenAcquiresTheWholeBuild`。(iv)(v) `….UnitStepFailure_SavesNothingAndNeverCallsTheWholeAcquisition`。(vi) `….EveryTrigger_GoesThroughTheSamePortSequence`。(vii) `….SecondSourceMatches_TheUnitAcquisitionReadsTheIndexFromIt` |
| AC-C5 | `SampleGame.Tests.Editor.Build.PlayEntryUnitCandidatesTests.UnitCandidateValues_AreTheSettingsAndTheCache_WithoutThePairOrDirectoryKeys`、`….ExplicitUnitKey_TheEntryDoesNotIntervene` |
| AC-C6 | `SampleGame.Tests.Editor.Build.PlayEntryUnitTransactionTests.ColdEntryValues_StartTheBootstrapSetWithTheSettingsOrigins` |
| AC-P1 | Play の case `OneStarMaker.Tests.Editor.ContentUnits.ContentUnitEntryCases.Build` → `….Start`（driver `tools/s44b3-content-unit-entry.ps1`） |
| AC-D1 | 上の D-12 の script の出力と `docs-audit`（test にしない） |

### 動作確認

run id `r20261205-131847`（commit `49b4664b`、2026-12-05、driver `pwsh tools/s44b3-content-unit-entry.ps1`、checkout X `osm-v\s44b3-X`）。Build・Start の 2 case が XML で Passed 1/1、driver の終了 0。合否は書かない。下は生の観測。

- **初回確認の問い（§5「未知の操作経路」）:** (1) launcher を offline の test から走らせて `ContentAcquireLauncher.Running` で待つ形は、`ContentUnitAcquireStepTests` が通った。(2) raw の source の open の観測は、AC-C4 (x) の陽性の対照（`NoPin_UnitsHead_AcquiresTheBootstrapSetAndRecordsIt`。索引の source の包みに `<revision>/revision.json` の raw の open が在る）が T1 で通った。(3) Start の Play の中の供給の取得元の包み（`DemandOrigin`）は、t1・t2 の open の列が記録できた。Phase A へ返す条件には当たらなかった。
- **Build:** 終了の stall。XML は 22:29:58 に完成（Passed 1/1）。その後 Unity（1 thread、CPU が 5 秒で 801.5→806.6 秒）が約 9 分残り、CIM で command line・作成時刻（case の開始の 1 秒後）・親（その case の `run-tests.ps1` の pwsh）を確かめてから止めた。停止の note は `base/Build/1/runner-1/<guid>/forced-stop-note.txt`。record: publish は成功、問題 0、単位 5、bootstrap の単位 `Boot`、revision `20261205T132653666Z-5fda15d0ccfd4694bfef58f6b0a9e109`、索引の digest `268279c6…43c2e0`。複製した head は `version` 2・`form` `units`・`path` = revision・`manifestSha256` = 索引の digest。複製した `revision.json` の SHA-256 は `manifestSha256` と一致（B の手元で計算）。
- **Start:** 自然終了（下の `<R>` は revision）。遮断の確認は 8 つの asset の全てで読めない（file・meta 無し、load 不可）。Play の前の取得は `Acquired`（「Acquired common, Boot.」）、installed は {Boot, common}。渡した key は D-10 の形の 8 個（`runtimeMode=directory`・`buildIdentity`・`representation=Full`・単位の 5 key。取得元は directory だけ。B 適応 10）。`Decide` は `Units`。記録の行 `[AppInit] Content directory registered: identity=20261205T132653666Z-5fda15d0ccfd4694bfef58f6b0a9e109 from=units bootstrap=common,Boot`、route の行 `[AppInit] Content resolution: wired=true provider=registered-content-units contentSet=s44b1 revision=20261205T132653666Z-5fda15d0ccfd4694bfef58f6b0a9e109 target=StandaloneWindows64-Player manifestSha256=268279c6…`。供給の取得元の id は `content-units-directory`。
  - t0: 登録の列は `1 common register`・`2 Boot register`、取得元の open 0、組の記録 0、installed {Boot, common}。
  - t1（`SceneU2`、seq 3〜17、成功）: 登録に `16 U2 register` だけが加わった。組の記録 1 件（{U2}、成功、区間 1、登録 1）。取得元の open 11 件は全て `<R>.u.U2`（`transport.json` が 2 回、続いて content の file）。照会は `<R>.u.U2` の 1 件。候補 `<R>.u.U2`・digest `c10d7f70…68273`、供給元 `registered-content-units`。installed {Boot, U2, common}。
  - t2（`TexU1`、seq 18〜41、成功）: 登録に `39 Group register`・`40 U1 register` の順で加わった。組の記録は 2 件目（{Group, U1}、成功、区間 1、登録 2）。この区間の open は `Group`・`U1` だけ（累計 29 件）。照会は `<R>.u.Group`（seq 19）・`<R>.u.U1`（seq 27）。候補 `<R>.u.U1`・digest `bb8f84dd…6dae0`。installed は全 5 単位。
  - 窓の Error・Exception は 0/0、印の行は始め・終わりとも 1。close の後 `closed` は真。
- **期待との差（判定 C が読む）:** 各単位の `transport.json` は供給の中で 2 回開かれる（照会と取得で 1 回ずつ。S4-4b-2 の R1 と同じ観測）。AC-B5 は open の回数を主張しない。
- 証拠の場所（B の手元。上げていない）: `TestResults/scenario/s44b3/r20261205-131847/`（XML・Unity の log・driver の jsonl・Build の停止の note・`evidence/Build/1/`（build.json・head.json・revision.json）・`evidence/Start/1/start.json`）。外部 root は `D:\ovr\s44b3\r20261205-131847\units\`。

## 7. Phase C

### 発見 C（レビューの工程）

- 対象: implementation head `49b4664b`（引き継ぐ commit `bf2f8c31`。照合は一致）。担当は Anthropic（Opus）の新しい session（B と同じ model。`独立性制約あり`、共通の盲点がありうる）。独立レビューの所見を見ていない。
- 結果: 阻害の指摘なし。Phase A へ返す条件に当たる物なし。§6 の B 適応 1〜10 は全て B 適応（公開面・asmdef の参照・状態・所有者・寿命を変えない）。`pwsh tools/contract-audit.ps1` errors 0・warnings 0。Unity は流していない（再現が要る欠陥が無かった）。AC-B6 の確認点は code で下読みした（判定 C の構造レビューの代わりにしない）。M-1〜M-10 の各 test が誤りを捕まえる形かを読んだ（実行していない）。
- 後続の入力（Phase D の harvest で program の「S4-4b-3 から移送した入力」へ）:
  - F-1（low）: 入口の pin の判別（`PlayEntryCandidates.PinNamesUnitRevision`）が cache の索引の写しの配置（`indexes/<set>/<rev>.json`）を host に持つ。正本は internal の `ContentCacheStore.RevisionIndexPath`。食い違っても取得へ進むだけで、誤った登録にはならない（N1・N3 は保たれる）。§2.6 の「入口を Framework の Editor adapter へ移すか」と同じ項にまとめる。
  - F-2（nit）: 目的 build の pin で索引を探す最中に取り消すと、launcher の結果の欄の `form` が `units` になる（振る舞いは D-6 (a) どおり。表示の欄だけ）。
- 見ていない範囲: AC-A1・A3・A4・A8・B1・C4 の一部の test の全行、driver の基盤の部分。

### 独立レビューとの突き合わせ（両方の記録の後）

- 独立レビュー（§8）の阻害の指摘 IR-1 は、決定記録 DR-1（下）で後続の入力へ移し、指摘した担当が判定を更新した。発見 C と独立レビューで重なる指摘は無い。
- **決定記録 DR-1（版 1、2026-12-05、head `49b4664b`）:** IR-1「起動の失敗の後の close が失敗すると、登録と予約が残る」は阻害にしない。close の失敗で登録を保持するのは `ContentDirectorySession.CloseAsync` の既存の設計（このスライスで変更なし）で、base の目的 build の起動の経路も同じ二重の失敗で同じ状態になる。違いは、単位の経路（`ContentUnitStartup.Install`）では close の例外が元の例外を置き換え、close の失敗が log されないこと（base は `Debug.LogError` してから元の例外を投げ直す）。AC-B4 は単一の失敗を求め、二重の失敗は条件に無い。N3 は保たれる。後続の入力: 「単位の起動の rollback で close の失敗が元の例外を置き換える。二重の失敗を注入する test が無い」。
- 未解決の阻害の指摘: なし。判定 C へ進む。

### 判定 C

- 対象: implementation head `49b4664b`（引き継ぐ commit `a8e04638`。実行担当・判断担当とも照合は一致）。担当は Anthropic（Opus）の別々の新しい session 2 つ（実行担当・判断担当。B と同じ model。`独立性制約あり`、共通の盲点がありうる）。HANDOFF の編集・commit・push はしていない。
- **総合: GO。** 軸ごと: 配信基盤（AC-A1〜A8）GO、Runtime 起動（AC-B1〜B6）GO、Editor 入口（AC-C1〜C5）GO、接続（AC-P1・AC-C6）GO、文書（AC-D1）GO。NO-GO・証拠不足なし。取り直しなし。
- 実行担当（1 回ずつ。Unity は 1 つずつ）:
  - 全 EditMode 回帰: total 3399・passed 3328・failed 0・Inconclusive 25・skipped 46、root result `Passed`。step は Inconclusive のため exit 1。XML の完成の後に既知の終了の stall が起き、Harness README の手順で止めた（停止の note あり。自然終了の証拠ではない）。
  - Play の検証の driver（run id `jc-20261205-a`、`-Head 49b4664b`）: 終了 0。Build・Start とも XML で Passed 1/1。Build は終了の stall を同じ手順で止めた。Start は自然に終了。
  - M-1〜M-10: 凍結版 §5 の文から patch を書き、製品の code だけを変え、1 件ずつ当てて §6 の対応表の test だけを流した。10 件とも assert の失敗で Failed、compile error 0、当てる前と戻した後の `git status`・diff は空。M の検査は新しい worktree ではなく実行担当の worktree（製品の tree は `49b4664b` と同じ）で流した。
- 判断担当:
  - 全回帰: Inconclusive 25 件は全て `SampleGame.Tests.Rendering.Vfx.*` の「No graphics device」（§5 の `-nographics` の既知の物）、skipped 46 件は全て `[Explicit]`。§5 の規則どおり root result で読んだ。
  - M-1〜M-10: 10 件とも凍結版の M の文どおりの誤りで、無変更の head で Passed・patch で assert の失敗で Failed（検出の成功）。M-8 は enum の中で rule の値の位置を動かす形で書かれた。D-9 (e)（rule の値は enum の並びどおり）と `PlayEntryTransaction.cs` の `plan.Rule < NoVerifiedCandidate` の読みから、凍結版の誤りを正しく再現していると判断した。
  - 照合 script（判断担当が書いた。期待は複製した `revision.json`・`head.json` の bytes だけから導き、製品の code を使わない）: §5 の導出の規則 (0)〜(2) を実装。実の record で `GO`（B=[common, Boot]、t1 の組 [U2]、t2 の組 [Group, U1]）。合成の場合 12 件（C-1・4・6・7・9・10・13・14・15・16・17・18）は全て期待どおり（C-1 GO、C-6・C-13・C-18 証拠不足、他は NO-GO）。script・合成の場合・出力は Artifact Storage でローカル固定（取得案内は git 管理外の置き場）。
  - AC-B6 の構造レビュー: 6 点とも成立（`Decide` の位置と config の素通し、単位の分岐の位置と 2 か所の呼び手、`WireContentResolution` と `FormatWired`、入口と launcher の同じ `LoadSettings`、保存の後の読み直し 1 か所の状態の決定、製品の `Install` の既定の口が実の backend と実の `ContentUnitSupply`）。
  - AC-D1: 18 章の元の節の 418 文が 35 章に全て在り、元の節にだけ在る文は 0。`docs-audit` errors 0（警告 3 件は harvest の頃合いの通知）。`contract-audit` errors 0・warnings 0。
- 未解決の阻害の指摘: なし。Phase A へ差し戻す条件に当たる物なし。
- 参考（判定は変わらない）: driver.jsonl の Build の `terminationConfirmed` と `unityExitCode 0` は外からの停止を区別しない（Harness README の既知の事実。停止の note が別にある）。実行担当が所在 task を探すために呼んだ `workflow-task.ps1 status` で、Artifact Storage の task の置き場に空の directory（`content-unit-play-entry`・`s4-4b-3`）ができた（開始の記録はない）。

## 8. Phase C'

- 独立レビュー: 完了（1 巡目と DR-1 の確認）。証拠の監査: 完了（1 巡目、PASS）。

### 独立レビュー（検証の前）

- 担当: OpenAI（Codex CLI、`gpt-5.6-luna`、effort medium）の新しい session。B・発見 C（どちらも Anthropic）と別の系列。プローブは通り、本番の log に上限の行は無かった。
- 入力（blind）: 凍結した Phase A（commit `dd6fc082` の本書）、`bf2f8c31` の本書の §6 だけ、`ab395dd6..49b4664b` の完全 diff（`docs/handoff/` を除く）、`49b4664b` の tree（`docs/handoff/` は program だけ、`unity/Assets/Packages` を除く）、規則の写し（AGENTS.md、phase-c-prime.md、flow.md、phases-and-handoff.md、review-evidence.md）。発見 C の所見、§7、PR は渡していない。静的なレビューで、テストは流していない。
- 1 巡目: 阻害の指摘 1 件（IR-1。AC-B4 と §3 の寿命を根拠に挙げた）、後続の入力 1 件。DR-1（IR-1 への決定だけを渡した）の確認で、IR-1 を「後続の入力」に更新し、阻害の指摘の残りは 0 件。
- 後続の入力: IR-1（DR-1 の後続の入力）。IR-F1: Start の case は複製した版 2 の head の bytes を自分で検査し直さない（head の canonical の検査は判定 C の照合 script（§5 の導出の規則 (1)）と AC-C4 (x) が持つ）。Build → head → Start の証拠を 1 本に結ぶなら、Start の record に head の検査の結果を結び付ける余地がある。

### 証拠の監査（1 巡目）

- 対象: implementation head `49b4664b`。入力は C' blind bundle 1 巡目（§0）と、`49b4664b` の tree（独立レビューと同じ写し）。§7・§8 の所見、判定 C の判断担当の照合 script・出力・判定、HANDOFF、PR は渡していない。Unity は実行していない。
- 担当: Anthropic（Claude Code CLI、Opus）の新しい session。§5 が優先する OpenAI（Codex CLI、`gpt-5.6-luna`）は、起動の前のプローブで利用の上限（「try again at 3:19 AM」）に当たり使えなかったので、§5 の代わりの担当にした。実装・計画・レビュー・判定の会話を持たないが、Phase A・B・発見 C・判定 C と同じ系列なので `独立性制約あり`（共通の盲点がありうる）。
- 結果: **PASS**（阻害の指摘 0 件）。自分で書いた script で照合した: 全回帰の XML（root `Passed`、failed 0、Inconclusive 25 は `-nographics` の VFX、skipped 46 は `[Explicit]`）、§6 の AC → test の対応表（名指しの test は全て XML に在り Passed）、Play の record（§5 の導出の規則 (0)〜(2) の 48 項目が全て OK）、M-1〜M-10（凍結版の M の文どおりの誤り、`error CS` 0、無変更の head で Passed・patch で assert の失敗で Failed）、D-12（消えた文 416 のうち 35 章に無い物 0）。
- 後続の入力:
  - CP-F1: M の検査を、凍結版 §5 の「捨てる worktree」でなく実行担当の worktree（`a8e04638`）で流した。前後の status・diff が空、patch は `49b4664b` の tree に当たる、無変更の head の Passed は同じ worktree の全回帰、で手順の狙いは確かめられる。`a8e04638` と `49b4664b` の差が HANDOFF だけであることの `git diff --stat` を evidence に入れると、packet の中で閉じる。
  - CP-F2: Build の case と全回帰を外から止めた（Terminate）ことを、driver.jsonl・step.json の欄が区別しない（停止の note にだけ残る）。どちらも XML の完成の後の停止で、合否は XML で読める。
  - CP-F3: Start の record に、遮断の確認を 1 つの真偽値で持つ欄が無い（`cutoff` の 8 件から照合する側が導く）。
  - CP-F4: M-8 の片方の test の失敗は enum の順序の assert。振る舞いの検出は `OverlayRouteBecomingAUnitCandidateAfterTheAcquisition_…` の失敗が示す。M-8 の検出の根拠は振る舞いの test の側に置くとよい。
  - CP-F5: AC-B6（構造レビュー）と AC-D1（機械検査）の生の出力は evidence bundle に無い（凍結版 §2.7 では判定 C が自分で判定する物）。監査の担当は AC-B6 の 3 点と D-12 の文の集合を自分で確かめた。
- 見られなかった範囲: AC-B6 の構造レビューの全体、`docs-audit`・`contract-audit` の実行、各 test の assert の全数の精読、Harness README の原文（packet の外）。

## 9. Phase D

### Evidence の保存・引渡し確認（2026-12-06）

- 担当: 発見 C から C' までを回した進行役の session（owner の指示「事前の外部レビューで成立後はPhaseDすすめてよい」「PhaseDに進めて、問題なければマージして後始末して」、2026-12-06。マージの判断と task の完了の指示を含む）。HEAD は `f89c2806`（push 済み）で clean、implementation head `49b4664b` は HEAD の祖先で差分は本書だけ。`develop` は base `ab395dd6` から進んでいない。
- 判定の入力（implementation head `49b4664b`）: 判定 C の実行担当の evidence bundle（判断担当と進行役が別 process の `fetch` で `passed`、中身を読めた）、判断担当の照合 script と出力の bundle（判断担当が取り直して読めた）、C' 証拠の監査 1 巡目の blind bundle（進行役が別 process の `fetch` で `passed`・172 file）。状態: **確認済み**（ローカル固定、未昇格）。取得案内は main checkout の git 管理外の取得案内の置き場にある。
- レビューの出力: 発見 C の記録、独立レビューの指示書・DR-1・最終メッセージ 2 つ・Codex の log 2 つ、証拠の監査の指示書・CP1.md・最終メッセージの 10 file を同じ task に `evidence stage` で固定し、別 process の `fetch` で `passed`、証拠の監査の最終メッセージを読めた。状態: **確認済み**（ローカル固定、未昇格）。
- 昇格しない理由: 読み手は全て同じ PC・同じ Windows ユーザーの session と owner で、Cloud・別 host の読み手は無く、owner の昇格の指示も無い（review-evidence「保存先とリモートへの配布」の既定）。保持は Storage の条件（task の終了 + 30 日）に従う。
- 未保存分: 無い。所見と決定は本書（git 履歴）と PR #243 のコメントにあり、結論は harvest 先と program に移す。B の動作確認の run と T1 の限定の run は判定の入力にしていないので保存しない。
- Evidence の日次清掃 job: `pwsh tools/artifacts.ps1 evidence schedule status` が `passed`（登録あり、次回 2026-12-07 03:00）。job 自身の前回の結果は `partial`（blocked 19）で、この確認の基準の外なので直していない。

### 判定 C と C' の突き合わせ

- 判定 C（§7、`49b4664b`）は総合 GO、C' 証拠の監査 1 巡目（§8、Opus の新しい session、`独立性制約あり`）は PASS・阻害なし。全回帰の値（3399 件、failed 0、Inconclusive 25 は `-nographics` の VFX、skipped 46 は `[Explicit]`）、Play の record の照合（判定 C は導出の規則 (0)〜(2) で GO、C' は同じ規則の 48 項目が OK）、M-1〜M-10 の検出、D-12 の文の集合（欠け 0）は両方で同じ値と扱い。M の検査を実行担当の worktree で流したこと（判定 C の実行担当の申告、C' の CP-F1）、M-8 の書き方（判定 C は D-9 (e) から妥当、C' の CP-F4 は振る舞いの test の失敗で検出が成り立つ）、全回帰と Build の case の外からの停止（両方とも XML の完成の後、受容）も食い違わない。
- 外部レビュー（PR #243 のコメント、2026-12-05T17:54Z、対象 `100d31b8`）は阻害の指摘なしで、C' に 3 点の確認（AC の小項目の case が XML に在ること、M の各回の独立と M-8 の振る舞いの検出、record の独立の照合）を求めた。C'（blind。外部レビューは渡していない）は、parameterized の case（AC-A1 の版と hash の形、AC-B1 の 49 case、AC-B2 の 5 つの拒否、AC-C1 (ii) の 2 fixture × 3 時刻、AC-C5 の 6 key）、M の前後の status・diff と元の head への当たり（CP-F1）、M-8 の振る舞いの test（CP-F4）、record の 48 項目を自分で照合しており、3 点とも答えている。外部レビューは blind の C' の代わりにしない。
- 独立性: Phase A〜C' の担当は、独立レビュー（OpenAI の Codex）を除き全て Anthropic（Opus）の別々の session。証拠の監査は Codex の利用の上限のため §5 の代わりの担当にした（`独立性制約あり`）。

### 決定記録と harvest

- 担当: Phase D の harvest の担当（Anthropic の Claude Code、Opus。進行役が起こした新しい session）。引き継ぐ commit `d5f11e1f` と worktree の HEAD が一致し、implementation head `49b4664b` は祖先で差は本書だけ、を確かめてから始めた。Unity は起動していない。
- 移送（program `PLAY_CONTENT_RESOLUTION_PROGRAM.md`）: 「S4-4b-3 から移送した入力」を新設した。閉じた入力、今回の GO の範囲（合成 fixture での Framework の起動・供給と host の offline の接続まで。Play ボタン → 製品の initializer → UICommon / SceneResourceMap の通しは S4-4b-5）、§2.11 の素の project の公開の経路の欠け 2 つ（順序は S4-4b-7 → S4-4b-5 → S4-4b-6 のまま）を書き、後続を次へ振った。S4-4b-7: 欠け (a) と `WriteUnits` の呼び方。S4-4b-5: (1) 製品の initializer の通し（D-14）、(2) DR-1 のうち「新しい経路の一次例外の保持」、(3) IR-F1・CP-F3（Start の record の head の検査と遮断の真偽値）。次に判定 C を行う行（S4-4b-7 か S4-4b-5 の A1）: CP-F1・CP-F4・CP-F5（M の検査の場所の diff、M-8 型の検出の根拠、AC-B6・AC-D1 の生の出力）。S4-4b-4: 拒否の 1 か所（D-9 (e)・§2.8）。S4-3b-2: HTTP の取得元と HTTP の key（B 適応 10）。S4-5: Player の拒否。U11: (an) 入口を Framework の Editor adapter へ移すか（§2.6、F-1 を同じ項に）、(ao) DR-1 のうち「既存の二重障害の時の所有・再試行の契約」、(ap) F-2。CP-F2 は U11 の既存の (ae) と同じなので足していない。外部レビューの助言どおり DR-1 の 2 つの面を別の受領先に分けた（一次例外の保持は単位の経路の小さな修正で、製品の initializer の単位の分岐を初めて通す S4-4b-5 が受ける。所有・再試行の契約は目的 build の経路と共有で、所有する行が無い）。§8 の S4-4b-3 の行を完了にし、§5.3 に結論を足し、S4-4b-4・S4-4b-5・S4-4b-7・S4-3b-2 の行の中身に新しい項を結んだ（S4-4b-7 の行は本書 §2.11 を指していたので移送した入力へ付け替えた）。program の harvest to に 35 章を足した。
- harvest（公開面）:
  - 35 章: 新しい箇条「単位に分けた revision の入口」（取得の操作の単位の段 D-6、進捗の view D-7、候補 D-9、置く値 D-10、重ねる経路の拒否 D-9 (e)、record の欄、確かめた範囲と §2.11 の公開の口）。既存の箇条のうち単位で偽になる文を直した（明示設定の行 4 に単位の 6 key、経路 Built の候補から単位の install を除く、Built + open scenes・local edits の拒否、取得の操作と結果、選んだ base の記録の `form`、pin の digest の意味 D-4 と単位の pin の候補）。冒頭の「中身を変えずに独立させた」の文は今は偽なので直した。
  - 13 章: 「取得元と取得」の head（版 2・canonical の path・形・revision 指定の照会 D-2・D-3）、digest の出所（`ContentPin` の digest の意味 D-4）、調停の段 1（`UnitRevision`）。「単位の索引と取得」の取得（`Incomplete` の意味の修正 D-8）、進捗・索引の探し方・installed の組の検証の 3 項（D-7・D-5・D-9 の `VerifyInstalledSet`）と「まだ保証しないこと」（直った欠陥と、確かめた head・pin・進捗を消し、HTTP を残した）。「単位に分けた revision の登録」と供給と「まだ保証しないこと」の「呼び手は driver だけ」の文を起動の配線に直し、起動の時に読む entry の規約（D-14）に起動の失敗の形を足した。「18 章「宣言からの Play 経路」」へのリンクは 35 章へ付け替えた。
  - 04 章 §4.7: 新しい段落「単位に分けた revision の起動の設定」（D-10・D-11、B 適応 1・3・4、DR-1 の現況の振る舞い）。同じく 18 章へのリンクを 35 章へ付け替えた。
  - 18 章 §4 の単位の publish の「head は書かない（見つける形は無い）」の文は偽になったので、`WriteUnits` と 35 章へのリンクに直した（harvest to に無いが、同じ事実の 2 か所目）。
  - 実測の事実: 新しい節「起動の key から単位の revision を始める（Editor、6000.6.9f1）」（§6 の動作確認の観測。判定の run は同じ導出の規則で一致）と、「測り直し」に driver `tools/s44b3-content-unit-entry.ps1` の起動と導出の規則の所在（commit `49b4664b` の本書 §5）。冒頭の範囲の段落に 1 文。
  - `docs/README.md`（S4-4b-3 の完了の段落、program の harvest 先に §35）と `unity/Assets/ARCHITECTURE.md` の §35 の行。
  - code の comment: `tools/s44b3-content-unit-entry.ps1` の冒頭の本書への参照 2 か所を、実測の事実の節と commit `49b4664b` の本書 §5 へ付け替えた（comment だけ）。製品の振る舞い・テスト・asmdef は変えていない。
- harvest しなかった物: §5.1〜§5.4 の計画レビューの経過、§6 の T1 の経過と AC → test の対応表、§7・§8 の判定と監査の記録（git 履歴と PR #243 にある）。凍結済みの契約（§2）を緩める読みは書いていない（停止規則に当たる物は無かった）。
- 機械検査: `pwsh tools/docs-audit.ps1` errors 0（警告 3 件は検査 3 の harvest の頃合いの通知で、本書・`DEBUG_COMMAND_VISION.md`・program の既存の物）。`pwsh tools/contract-audit.ps1` errors 0・warnings 0。
- 未決事項: なし。
