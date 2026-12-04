# 1 つの revision を単位に分けて build し、選んだ単位だけを取得して載せる — S4-4b-1

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。空欄を保存済み・引渡し済みと扱わない。

- type: `slice`（[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4b-1。分割の計画は [CONTENT_UNIT_DELIVERY_PLAN.md](CONTENT_UNIT_DELIVERY_PLAN.md) revision 1。分け方の判断は §2.5）
- status: `D`（C' の 2 巡目（最終 C'、implementation head `522b9abb`、OpenAI の Codex CLI）で阻害する findings なし（2026-12-04。§8 の「C' の 2 巡目」）。判定 C の 2 回目は GO（§7）。Phase D の前の外部レビューの 2 件はこのスライスで直した（§0 の「Phase D の前の外部レビューの採否」、§6）。次は Phase D（owner）。経緯は §5〜§8）
- branch: `claude/content-unit-build`（PR #237 の head `dcdc72e4` の上に切った。#237 は 2026-12-04 に `develop` へ merge 済み（merge commit `4917bd9c`）で、`dcdc72e4` は `develop` の祖先。PR の base は `develop`）
- implementation base commit: `4917bd9c`（`develop`、2026-12-04。#237 の merge で、`dcdc72e4` と code・文書の差は無い。A1・A2 の読みは `dcdc72e4` で行った）。Phase B は開始の時の `develop` に base を取り直す（§4）
- implementation head commit: `522b9abbbc6081812ceacbb00734af184987b5df`
- A3 凍結記録: owner（root）、2026-12-04、Phase A の revision 3（凍結版はこの記録を含む commit。凍結した内容は A3 の統合案 `201039781f3859bcea3fca9204b556603c318ff5` の本書に、§0 の status・凍結の記録・取得案内の状態・票、§5.1 の照合の試行の行、§5.2 の最終確認の記録を足した物）。根拠: owner の会話「あいよ、レビューされてBlockerなし 凍結しよ」（外部計画レビューの最終確認（2026-12-03T17:54Z、対象 `20103978`。阻害なし・修正の要求なし）の後）。revision 1・2 は凍結していない
- risk: `high`（生成器の出力の形、配布と install の形、Runtime の登録の個数を変える。公開 API を足す。並行処理と reload の窓は新しく作らない（§2.8）が、program の行の risk のまま）
- owner: root（依頼者）
- created: 2026-12-04
- expires: 2027-01-31、または Phase D で harvest・削除した時点
- harvest to: [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「base と上書きの登録契約」の個数と、「DIST transport と disk cache の境界」「目的 build の索引と選択」に並ぶ単位の索引の節、[18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md) §4「選択済み content の Content Directory build」「配信用 transport の公開境界」、[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §5.3 と §8 の S4-4b-1・S4-4b-2 の行、[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（製品の経路で単位を作って載せた実測）
- Phase A snapshot の取得案内・状態: ローカル固定済み（未昇格）。中身は §5 の合成の場合 C-1〜C-17 と期待の答え（A3 凍結 script は無い。判定 C の照合 script は offline 実行で、判定 C が凍結版から書く）。取得案内は owner の手元の取得案内の置き場にあり、別 process の取得で 2 file の一致を確かめた（2026-12-04）。読み手は判定 C。Phase B には渡さない
- Phase B result snapshot の取得案内・状態: 単独の snapshot は作っていない。Phase B の結果の文（§6 の B が書いた文。発見 C・判定 C の所見と記録を除いた物）は C' の blind bundle の中にある。
- 判定 evidence bundle の取得案内・状態: ローカル固定済み（未昇格）。判定 C の判断担当が作った（base `4917bd9c` / head `6fe395ef`。実行担当の run の証拠の写し、固定 diff、機械検査、照合 script と出力、Phase A snapshot の写し）。取得案内は owner の手元の取得案内の置き場と、判断担当の worktree の git 管理外の置き場にあり、判断担当が別 process の `fetch` で取得と閲覧を確かめた（2026-12-04）。読み手は Phase D（C と C' の突合）。C' には渡さない
- C' blind bundle の取得案内・状態: ローカル固定済み（未昇格）。判定 C の判断担当が判定と同じ入力から作った（base `4917bd9c` / head `6fe395ef`。凍結版の HANDOFF（A3 の commit）と Phase A snapshot、本書を除く固定 diff、Phase B の結果の文、機械検査、判定必須テストの生の証拠。発見 C・判定 C の所見・決定記録・照合 script は入れていない）。所見を含まない別の取得案内が、owner の手元の取得案内の置き場と、判断担当の worktree の git 管理外の置き場にあり、判断担当が別 process の `fetch` で取得と閲覧を確かめた（2026-12-04）。読み手は C'
- 動作確認の run の証拠の取得案内・状態: 未保存（RunId `b1-check3` の run の root と外部 root は、この PC の Phase B の worktree と基盤の外部 root にだけある。`evidence stage` していない）。Phase B の session が implementation head で取った（§5 の「担当: 動作確認は B の出口」）。判定 C は判定の入力にしなかった（B の session の観測のため。§7 の「判定 C の判断」）
- 発見 C の限定実行の証拠の取得案内・状態: 未保存（起点 filter の run 1 回。この PC の発見 C の worktree の `TestResults/` の下だけにある。差し戻しの入力で、判定の入力にはしない。§7）
- Phase B の差し戻しの修正の限定実行の証拠の取得案内・状態: 未保存（起点 filter の run 1 回。この PC の Phase B の worktree の `TestResults/` の下だけにある。発見 C の再レビューの入力で、判定の入力にはしない。§6 の「差し戻しの修正」）
- Phase B の差し戻しの修正（Phase D の前の外部レビューの後）の限定実行の証拠の取得案内・状態: 未保存（起点 filter の run 1 回、invocation `af6c75fd`。この PC の Phase B の worktree の `TestResults/` の下だけにある。発見 C の再レビューの入力で、判定の入力にはしない。§6 の「差し戻しの修正（Phase D の前の外部レビューの後）」）
- 発見 C の再レビューの限定実行の証拠の取得案内・状態: 未保存（起点 filter の run 1 回。この PC の発見 C の再レビューの worktree の `TestResults/` の下だけにある。判定の入力にはしない。§7 の「発見 C の再レビュー」）
- 発見 C の再レビュー（Phase D の前の外部レビューによる差し戻しの修正）の限定実行の証拠の取得案内・状態: 未保存（起点 filter の run 1 回、invocation `d0588174`。この PC の発見 C の worktree の `TestResults/` の下だけにある。判定の入力にはしない。§7 の同じ小節）
- 判定 C の実行担当の run の証拠の取得案内・状態: ローカル固定済み（未昇格）。run `cj1`（Play の検証の 4 case）と全 EditMode 回帰の生の証拠を 1 つの bundle にして `evidence stage` で固定した（base `4917bd9c` / head `6fe395ef`。所見・合否は含まない）。取得案内は owner の手元の取得案内の置き場と、実行担当の worktree の git 管理外の置き場にあり、実行担当が別 process の `fetch` で取得と閲覧を確かめた（2026-12-04）。読み手は判定 C の判断担当（判断担当が別 process の `fetch` で取得した。2026-12-04）。判定 evidence bundle と C' の blind bundle は判断担当が作った（上の欄）
- 判定 C の実行担当の run の証拠（2 回目、新しい implementation head）の取得案内・状態: ローカル固定済み（未昇格）。run `cj2`（Play の検証の 4 case。Build の case の終了 stall の note を含む）と全 EditMode 回帰の生の証拠を 1 つの bundle にして `evidence stage` で固定した（base `4917bd9c` / head `522b9abb`。所見・合否は含まない）。取得案内は owner の手元の取得案内の置き場と、実行担当の worktree の git 管理外の置き場にあり（1 回目の案内とは別の file）、実行担当が別 process の `fetch` で取得と閲覧を確かめた（2026-12-04）。読み手は判定 C の判断担当（2 回目。判断担当が別 process の `fetch` で取得した。2026-12-04）。上の欄の 1 回目の証拠・判定 evidence bundle・C' の blind bundle は旧 head `6fe395ef` の物で、新 head の証拠にしない
- 判定 evidence bundle（2 回目、新しい implementation head）の取得案内・状態: ローカル固定済み（未昇格）。判定 C の判断担当（2 回目）が作った（base `4917bd9c` / head `522b9abb`。実行担当の run `cj2` の証拠の写し、固定 diff（base から head と、前の head `6fe395ef` から head）、機械検査（contract-audit・docs-audit）、照合 script と出力、Phase A snapshot の写し）。取得案内は owner の手元の取得案内の置き場と、判断担当の worktree の git 管理外の置き場にあり（1 回目の案内とは別の file）、判断担当が別 process の `fetch` で取得と閲覧を確かめた（2026-12-04）。読み手は Phase D（C と C' の突合）。C' には渡さない
- C' blind bundle（2 巡目、新しい implementation head）の取得案内・状態: ローカル固定済み（未昇格）。判定 C の判断担当（2 回目）が判定と同じ入力から作った（base `4917bd9c` / head `522b9abb`。凍結版の HANDOFF（A3 の commit）と Phase A snapshot、本書を除く固定 diff（base から head と、前の head `6fe395ef` から head）、Phase B の結果の文、機械検査、判定必須テストの生の証拠（run `cj2` と全 EditMode）、C' の 1 巡目の C' 自身の出力と C' 用決定記録（版なし。1 巡目に阻害する指摘が無く決定が無い））。発見 C・判定 C の所見・決定記録・照合 script と、修正の契機の記録は入れていない。所見を含まない別の取得案内が、owner の手元の取得案内の置き場と、判断担当の worktree の git 管理外の置き場にあり（1 巡目の案内とは別の file）、判断担当が別 process の `fetch` で取得と閲覧を確かめた（2026-12-04）。読み手は C' の 2 巡目
- Phase D の前の外部レビューの採否（進行役、2026-12-04）: owner が web の GPT で行った外部レビュー（PR #238 のコメント、2026-12-04T03:13Z、対象 head `53a82fb4`・implementation `6fe395ef`）の修正要求 2 件を採用し、このスライスで直す。
  - 採用する 2 件（進行役が code で成立を確かめた）:
    1. `ContentUnitAcquisition.AcquireAsync` の `Finish` が、索引の写し（`ContentCacheStore.WriteRevisionIndex`）を予算の判定なしに書き、その例外と戻り値 `false` を理由の文だけにして `Acquired` を返す。D-6（写しは cache の使用量に数える）と D-7（成功は選んだ組が installed で読めること。写しが無ければ「索引が無い」で登録できない）に反する。
    2. `SceneResourceUnitLayoutInput` が空の host root の列を受け、`InHost` が常に偽になって持ち主の無い host の asset が通る。D-1（host の asset の root の folder は 1 つ以上）に反する。
  - このスライスで直す理由: どちらもこのスライスが足した code の、このスライスの凍結条件への違反で、B 適応で直せる（公開 API・asmdef・状態の追加は要らない見込み）。小さいスライスを分けると Phase A〜D を一式回すことになり、既知の欠陥を develop に入れる。後続の S4-4b-2 はこの取得の口の上に作る。
  - 往復の数え方: C' の後の差し戻しとして数える（上限 3 のうち 1 巡目）。
  - この後の順: B の修正 → 発見 C の再レビュー → 判定 C（実行担当 → 判断担当。新しい implementation head で判定必須テストをやり直し、bundle を作り直す）→ C' の 2 巡目（新しい blind bundle。前巡の C' の指摘への決定記録は無い（阻害なし）ので、修正の差分とその影響の経路を中心に監査する）。
  - 外部レビューの「その他」（C' の findings 4〜6 の決定記録、AC-N4a の読みの明記、外部レビューを blind C' の代わりにしない）は Phase D で扱う。
- 引継ぎ票:
  - 次の Phase・役割: Phase D の harvest の担当（進行役が起こす、非対話の CLI）。Phase D の保存・引渡し確認と突合は §9 に済んでいる。マージの判断は owner が済ませた（「blockerなし phaseDやってマージして後始末して」）。
  - 次の作業:
    1. **決定記録:** §8 の C' の findings のうち読み方の確定が要る物を、§9 の「決定記録と harvest」に決定記録として書く。対象は (a) 単位の workspace の置き場（実装は `work/<target>.units/<contentSet>/<unit>`。D-4・§2.10 の転記の値と違う。§6 の「B が直した物」の理由）、(b) 単位の report の置き場（D-12 の preflight の節ではなく report の directory の `units.json`）、(c) AC-N4a の 2 文目（専用のテストは足していない。既存のテストと変更の差分で裏付ける読みを採用する、と明記する。外部レビューの求め）。どれも凍結済み条件の合否を変えない読み方の確定として、担当が決めて理由を書く。
    2. **移送:** 追い出しの失敗の経路で索引の写しが孤立する件を S4-3c-2 の行へ、probe の asmdef が Player build に入る件を program の該当の行（S4-5 か harvest の文書の残存リスク）へ、理由つきで書く。
    3. **harvest:** §0 の harvest to のとおり、恒久的に残す知見だけを公開文書へ移す（[ドキュメント方針](../README.md) を先に全文読む）。13 章（base と上書きの登録契約の個数、DIST transport と disk cache の境界、目的 build の索引と選択の単位の索引）、18 章 §4、program §5.3 と §8 の S4-4b-1（完了に）・S4-4b-2（開始条件と入力）の行、`CONTENT_DIRECTORY_BUILD_FACTS.md`（製品の経路で単位を作って載せた実測と、測り直しの driver の起動）。決定記録の (a)(b) の実際の置き場を harvest の文書に書く。凍結済みの契約を緩める読みを残さない。
    4. `pwsh tools/docs-audit.ps1`（errors 0）と `pwsh tools/contract-audit.ps1` を通し、§9 の「決定記録と harvest」に何をどこへ移したかを書いて commit する。本書の削除・push・merge はしない（進行役が行う）。
  - 読む範囲: 本書の全節。harvest 先の文書は該当の節を全文。
  - 引き継ぐ commit: この票を含む commit（SHA は起動指示で渡す）。implementation head は §0 の欄の SHA で、そこから引き継ぐ commit までの差は本書だけ。harvest の commit は `docs/` と `unity/Assets/Docs/` の文書だけを変え、製品の code・テスト・asmdef を変えない（変えると implementation head の固定が壊れる）。
  - 必要な権限: repo の読み書き（自分の worktree で commit まで）。Unity は要らない。Artifact Storage・資格情報は要らない。
  - 停止規則: harvest で凍結済みの契約（§2）を変える必要が出たら書かずに止まる。製品の code の変更が要ると分かったら止まる。
  - 担当の運用（owner の指定、2026-12-04）: 担当は非対話の CLI で動く。owner は答えられない。確認を求めずに停止規則で止まる。他の担当を起こさない。push と PR の状態ブロックの更新は進行役が行い、担当は自分の worktree で commit までにする。止まった時と終えた時は、最終メッセージに結果・commit の SHA・次の担当に要る事を書く。

### 実測の方法

- base `dcdc72e4` の worktree（clean）で code と文書を読んだ。行数は `wc -l`。Unity は起動していない。
- 計画の入力は、上の計画書 revision 1 の §2・§4・§5・§7 と、program の §1・§4・§5.3・§6・§8（S4-4b-0・S4-4b-1・S4-4b-2・S4-4d の行）・§9・§10。実測の事実は [CONTENT_DIRECTORY_BUILD_FACTS.md](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「同じ revision の単位を load の後に足す（Editor、6000.6.9f1）」。

## 1. 目的と対象外（A0）

- 目的: 1 つの build の revision を、独立に配布・取得できる単位に分けて出し、選んだ単位だけを取得・検証・install して、取っていない単位の content なしに、選んだ単位の範囲の Scene と asset の要求が成り立つようにする。単位の具体的な配置は、host が宣言する論理的な分け方と「同じ実体を要する物」から BuildSystem が依存の閉包で導いて検証し、宣言と矛盾する分け方は build の前に理由を示して拒む。単位に分けない宣言の build・publish・install・登録と上書きは今のまま変えない。
- 利用者: (a) BuildSystem で content を作る host の開発者（SampleGame か、OSM を使う別の project）。単位の分け方と共有の意図を宣言する。(b) 取得した content で Editor の Play をする開発者・遊ぶだけの人。取っていない単位の content は手元に無くてよい。(c) OSM の BuildSystem を単独で使う利用者。resolver も SceneDirector も SceneResourceMap も無い。
- 目的・利用者の改訂の記録: A0 の文言のまま（改訂なし）。
- このスライスが答える問い: 同じ revision を、独立に配布・取得できる単位に分けられるか。共通の build の計画から複数の正規の directory と revision 全体の索引を作り、選んだ単位だけを取得・検証・install し、bootstrap と追加の単位 1 つ（と、要る時の共有の単位）だけを最初の load の前に登録した Editor の Play で、取っていない単位の content なしに必要な経路が成り立つか（計画書 §4 の S4-4b-1 の行。共有の単位は §2.2 の D-3）。
- 対象外（所有は §2.6）:
  - Play の途中の登録、要求の時点の取得、取得の合流・取消・進捗（S4-4b-2）。
  - 単位に分けた base に上書きを重ねること（S4-4b-2。§2.2 の D-10 で拒む）。
  - Play の入口（Play ボタン・`ContentAcquireLauncher`・pin の file・取得元の head）と起動の設定の key（`AbstractApplicationInitializer`）から単位を使うこと（S4-4b-2。D-9）。
  - 要求時解決（resolver・record・`SceneDirector`）を単位に分けた session に配線すること（S4-4b-2。D-9）。
  - SampleGame の宣言を単位に分けること（S4-4b-2 の A1 が決める。D-11）。
  - Player。リリースでの複製の扱い（program §5.3 の「リリースでは重複させない」は変えない）。複製の bytes を hash でまとめる配布と保存。
  - Windows 以外の target（S4-5）、出力先の固定を解くこと（X7）、`BuildMaterializationSnapshot` を public に作れるようにすること（X6、延期中）。
- 現況（base `dcdc72e4`。B は `unity/Assets/OneStarMaker/Scripts/Editor/Build`、R は `unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent` の略）:

| 事実 | 場所 | 本書に効く点 |
|---|---|---|
| 選択は宣言 1 つから平らな root の集合（`BuildPlan.SelectedContent`）を作る。単位や分割の概念は無い | `B/Selection/BuildPurposeResolver.cs`（278 行。`Resolve` :25）、`BuildTagSelector.cs`（387 行）、`Results/BuildPlan.cs`（74 行） | 単位は選択の後ろで root の集合を分けて作る。選択の規則は変えない |
| 依存の閉包は root ごとに `AssetDatabase.GetDependencies(path, true)` で取り、root ごとの閉包（`BuildDependencySnapshot`: root の GUID と entry の GUID・path）を snapshot に固定する。共有の file をまとめない | `B/Materialization/AssetDependencySnapshotBuilder.cs`（120 行。:16・:105）、`AssetDatabaseGateway.cs`（:22）、`BuildDependencySnapshot.cs`（32 行） | 単位の配置を導く材料（root ごとの閉包）は既にある。閉包の計算は変えない |
| `BuildMaterializationSnapshot` の constructor は全て internal で、public に作る道は `SceneResourceContentMaterializer`（SceneResourceMap を入力にする）だけ | `B/Materialization/BuildMaterializationSnapshot.cs`（100 行。:20-38）、`SceneResourceContentMaterializer.cs`（286 行） | BuildSystem を SceneResourceMap なしで使う公開の道は今も無い（X6、延期中）。本書は新しく SceneResourceMap への依存を足さないことだけを守る（§2.3 の N6） |
| coordinator は 1 つの request で 1 つの directory を作る: 1 つの projection、1 つの `_adapter.Build`、identity（UTC 時刻 + GUID）を revision と build 名にし、`work/<target>/<contentSet>` を workspace、`content/<identity>` を公開先にする | `B/Content/BuildContentCoordinator.cs`（271 行。`Build` :41、identity :57、path :58-63、adapter :100） | 単位ごとの build はここを回す。identity の作り方と出力先の許可 root は変えない |
| adapter は生成した `BuildContentRoot` 1 つを `rootAssetPaths` に渡し、`BuildPipeline.BuildContentDirectory` を 1 回呼ぶ。Unity は root から参照される物を集めて自己完結の directory にする | `B/Content/UnityContentDirectoryAdapter.cs`（261 行。:134・:146-152・:209） | 単位 = 生成 root 1 つの directory 1 つ。別の単位の出力を参照先に渡す入力は無い（program §5.3）ので、単位の root が直接参照する物はその単位に入る |
| SampleGame は UICommon の Scene と SceneResourceMap の root を、選択の後の同じ plan と snapshot に合成する（internal の constructor を IVT で呼ぶ） | `SampleGame/DependOnAll/Editor/Build/SampleGameBootstrapContentComposer.cs`（107 行。:67・:79） | 単位の計画は合成の後の plan と snapshot を入力にすれば、合成した root も分けられる |
| publish は 1 つの build を 1 つの公開先に、`transport.json`（v1。`revision` = build の identity）と `content/` で出す。`index`（目的 build の索引、版 1）と `sourceClosure` を任意の欄に書く。JsonUtility は入れ子の欄を省けないので、欄を足すと全ての manifest の bytes が変わる | `B/Content/ContentTransportPublisher.cs`（227 行。:118-133）、`R/Distribution/ContentTransportManifest.cs`（217 行）、[18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「配信用 transport の公開境界」の「manifest の大きさ」 | 単位ごとの manifest は今の v1 の形のまま出せる。manifest の DTO に欄を足すと、単位に分けない build の manifest の bytes も変わる（D-5 が足さない理由） |
| install は 1 つの manifest を `installed/<contentSet>/<revision>` に 1 つの staging から rename で公開し、receipt（manifest の digest・contentSet・revision・target）を書く。`VerifyTree` は `content/` の file の集合が manifest と完全に一致することを求める | `R/Distribution/ContentInstaller.cs`（186 行。:43-114）、`ContentCacheStore.cs`（443 行。`RevisionRoot` :96-101）、`ContentDeliveryFiles.cs`（155 行。receipt :14、`VerifyTree` :115） | 単位を「identity が単位の identity の installed revision」として入れれば、install・検証・追い出し・削除の lease をそのまま使える（D-6） |
| 取得元の bytes の口は相対の path で 1 file ずつ開く（`OpenReadAsync`）。install は manifest に載った file だけを開く | `R/Distribution/ContentArtifactSource.cs`（292 行。:13-35）、`ContentInstaller.cs`（:105） | 単位の公開物の location（`<単位の identity>/`）を渡せば、選んでいない単位の file を開かない（N1 の経路の 1 つを塞ぐ形が既にある） |
| 取得（`ContentAcquisition`）は 1 つの対象（pin か head の revision と digest）を 1 つの install で取り、対象を決めた後に別の revision へ進まない。head は contentSet・target ごとに 1 つの revision を指す | `R/Distribution/ContentAcquisition.cs`（356 行。:85-86・:101-239）、`ContentOriginHead.cs`（219 行）、`IndexedContentOrigin.cs`（252 行。:71） | 単位を公開先の直下に置けば、単位の identity の pin で今の取得をそのまま呼べる（D-5・D-7）。head と pin の file は変えない（D-9） |
| 層の列は base 1 つと任意の上書き 1 つだけを引数で受け、作った後に足す・外す member を持たない（「時点」の構造上の強制）。各層の directory は `BuildContentRoot` をちょうど 1 つ持ち、root の identity が層の identity と一致することを求める。上書きの記録を持つ root を base に登録すると `InvalidRoot` | `R/ContentDirectoryLayers.cs`（276 行。:16・:63-72・:94-135） | 個数の禁止を解く所。「時点」の構造（作った後に足せない）はそのまま使う |
| gate は層の列の予約で、層どうしの path か revision の重複を拒み、process に 1 つの登録だけを許す。層ごとに OS の read lease を取る | `R/ContentRevisionGate.cs`（303 行。`Reserve` :89-135） | 単位の identity を単位ごとに別にすれば、N 層の予約はそのまま使える |
| `AssetManagement` は session を 1 つだけ install する（2 件目を拒む）。content の読み口は logical key と表現で引く | `Runtime/AssetManagement/AssetManagement.ContentDirectory.cs`（178 行。:20-25・:75・:112） | 単位の session も 1 つの session として入る。load は既存の読み口を使う |
| session の `VerifiedRevision` は base の検証済みの revision 1 つで、要求時解決の route と provider の record はそれを読む | `R/ContentDirectorySession.cs`（501 行。:34・:47・:132-160）、`Runtime/ContentResolution/Directory/RegisteredDirectoryRoute.cs`（155 行。:112） | 単位の session を要求時解決に配線すると record の由来の形が変わる。本書は配線しない（D-9） |
| 13 章の登録の契約: 個数は base 1 つと上書き 0 か 1 つ、時点は最初の load の前、解除は全て離してから逆順 | [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「base と上書きの登録契約」（:130-132・:152-156） | 本書は「load の前の、同じ検証済み revision の複数の単位」の個数の禁止だけを解く。時点は解かない |
| S4-4b-0 の実測: 状態を持つ共通の物を共通の単位 K だけに置き、他の単位は key で引く形（D1）は、単位を足しても 1 つに保たれた。共通の物を複製した単位（A2）では、状態を持つ共通の物が経路ごとに分かれた。単位の間で script をまとめた file の native の id が衝突し bytes が違っても、class は正しかった。全て同じ `Library`・製品の口を通さない native の登録 | [実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「同じ revision の単位を load の後に足す」 | 同じ実体を要する物は 1 つの単位にだけ置く（D-2・D-3）。製品の口・install・検証を通した形は未測定で、本書の Play の検証が初めて通す |

- 制約（本書へ転記した常時契約と program の不変条件）:
  - 依存は Game → Framework。新しい asmdef の参照を足さない（§3。Selection・Content・Runtime の既存の参照の中に置く）。
  - Editor の API を Runtime の asmdef に入れない。Unity 側の C# で `record` を使わない。新規・編集する `.cs` は先頭に `#nullable enable`。破棄されうる `UnityEngine.Object` は `== null` / `!= null` で判定する。
  - テストで `Task.Delay` / `Thread.Sleep` を使わない。
  - path は `tools/path-budget.json`（repo 相対 150 字）に従う。fixture の asset の path を短くする。
  - program §6 の I2（検証を通るまで bytes を Unity に使わせない）、I6（Play の準備で全論理 Scene の download を必須にしない）、I7（OSM の契約に SampleGame の Scene 名・Season・Cell を入れない）、I8（BuildSystem 単独は resolver なしで動く）、I10（Player の保護を弱めない）。
  - program §5.3 の当面の方針「開発では重複を許し、リリースでは重複させない」。Unity の内部 content file を切り貼りしない（正規の directory の単位で扱う）。
  - 13 章の「時点」の禁止を解かない。
- 未決事項（A0 の時点）: 計画書 §5.2 の 5 つ（単位の境界と共有の意図、複製の扱い、観測の出し方、登録の個数、上書きとの関係）と §5.1 の接続面 1〜6。本書 §2.2 で決めた。
- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの（誰がいつ） | 目的からの正当化 |
|---|---|---|---|
| U1 単位の分け方を宣言する（利用者 (a)） | 単位の境界にする SceneGraph の node の集合と、bootstrap の node、host の asset の root の folder と Common の folder、Scene の payload を持たない境界の node の folder（持つ node は省略できる）。開発時の宣言。asset は 27 章の軸 B のとおり、使う Scene の folder（複数の子が使うなら最寄りの共通の親の folder、全体で使うなら Common の folder）に置く（今の規約で、新しい作業ではない） | 単位の木（SceneGraph の親子。Common の単位が一番上）、asset の持ち主の単位（置き場の folder から）、root の単位、単位ごとの閉包、複製の量、単位の directory の中身（SceneResourceMap 側の adapter と BuildSystem。build の時の自動導出）。宣言の無い build は単位に分けない（既定値） | 目的の「host が宣言する論理的な分け方」。どの Scene の部分木を 1 つの単位として配るかは host の遊び方の知識で、閉包からは導けない。asset の持ち主は作業者が既に守る置き場の規約から機械が読むので、asset ごとの宣言を求めない（owner 決定 2026-12-04） |
| U2 同じ実体を要する物を扱う（利用者 (a)） | 同じ実体を要する物（状態を持つ ScriptableObject 等）は、使う単位の祖先の単位の folder に置き、key で引く（作業者に求める規則はこの 1 つ）。宣言の欄は無い | 単位の閉包に兄弟の単位の asset が入っていないかの検査と、違反の時の理由つきの拒否（build の前。自動導出） | 目的の「同じ実体を要する物」。状態を持つかは型から決められない（計画書 §2）ので、意味を知る作業者が置き場と引き方で示す。置き場は今の規約のままで、宣言を増やさない |
| U3 build と publish をする（利用者 (a)・(c)） | 今の操作のまま（宣言を渡して build し、公開先を渡して publish する） | 単位ごとの identity、単位ごとの manifest、revision の索引（単位の digest・bytes・root の key・複製の量）（自動導出） | 入力を増やさない |
| U4 選んだ単位を取得する（利用者 (b)） | revision と索引の digest（publish の結果から写す。実行時の操作）、取る単位の名前（bootstrap の単位と追加の単位）。実行時の操作 | 選んだ単位の祖先の単位を足すこと（自動）、単位ごとの pin と検証と install、取得の間の追い出しの保護、cache の単位ごとの状態（自動） | 目的の「選んだ単位だけを取得」。どの単位が要るかは利用者の遊ぶ範囲で決まる。祖先の単位は子が key で引く物を持つので機械が足し、選ばせない。索引の digest は今の pin（revision と manifest の digest）と同じ種類の入力で、head と pin からの供給は S4-4b-2（D-9） |
| U5 Play で載せる（利用者 (b)） | 登録する installed の単位（U4 の結果）。実行時の操作（本スライスでは検証の driver が行う） | 単位の登録の順（単位の木の親 → 子、同じ深さは名前の ordinal 順。自動）、検証（索引の digest、単位の manifest の digest、単位の identity） | 目的の「選んだ単位の範囲の要求が成り立つ」。Play の入口からの供給は S4-4b-2 |
| U6 BuildSystem を単独で使う（利用者 (c)） | U1〜U3 と同じ | 同じ | 単位の宣言・計画・publish・索引の読み・取得は SceneResourceMap・resolver・SceneDirector を参照しない（N6） |

自己点検: 目的が求める利用者の入力は、単位の境界の node・bootstrap の node・host の root と Common の folder・payload の無い境界の node の folder（U1）、取得で選ぶ単位（U4）だけである。同じ実体を要する物（U2）と asset の持ち主は、今の置き場の規約（27 章の軸 B）から読み、宣言の欄を足さない。目的の「host が宣言する論理的な分け方と同じ実体を要する物」は、境界の node と置き場で宣言されると読む（2 欄の文言は変えていない。§5.3）。機械は同じ実体の意図を判別も保証もしない。作業者が置き場と「key で引く」規則を守り、機械は既知の閉包（`GetDependencies`）が単位の木の上にしか向かないことだけを検査する（§2.3 の 3 段）。配置・閉包・複製・索引・digest・登録の順は機械が決める。宣言の無い利用者の入力と動きは変わらない（N4）。U4 の索引の digest は、今の取得で pin を使う利用者が渡している種類の値と同じで、新しい種類の知識を求めない。

## 2. 意思決定と受け入れ境界

### 2.1 用語（計画書 §2 の 4 つの概念を本書の語に当てる）

- **root:** 選択が選んだ候補（logical key・表現・physical key の GUID）。(a)
- **閉包:** root ごとの依存の閉包（`BuildDependencySnapshot`）。(b)
- **単位:** 1 つの生成 root と、その root が参照する物を Unity が集めた正規の Content Directory 1 つ。配布・取得・install・登録の単位。(c)
- **単位の木:** 単位の親子。SceneGraph の木から、host が境界に選んだ node を残して作る。一番上は Common の単位（予約名 `common`）。
- **asset の持ち主:** asset を置いた folder から決まる単位（path を folder の区切りで比べて、含む単位の folder のうち最も深い物。Common の folder の下なら `common`）。host の asset の root の外（framework・package）の asset は持ち主なし。host の root の下で持ち主が無い asset は issue（D-1）。(d) 同じ実体を要する物は、持ち主の単位から key で引く。
- **単位の identity:** 単位の directory の build 名と root の identity と installed の identity。revision の identity と単位の名前から決まる（D-4）。
- **revision の索引:** 1 つの revision の単位の集合を結び付ける file（`revision.json`）。digest を利用者が pin する（D-5）。

### 2.2 設計の決定（担当が決めた物。理由つき）

- **D-0 前提: 27 章の軸 B を単位の分け方の前提にする（owner 決定、2026-12-04）。** OSM では、Scene 固有で使う asset はその Scene の folder の下へ、複数の子が使う物は最寄りの共通の親（LCA）の Scene の folder へ、全体で共有する物は Common の folder の下へ置き、SceneGraph の親子と folder の親子を揃える（[27 章](../../unity/Assets/Docs/Architecture/27-folder-structure.md) §3〜§5）。Content Directory 自体は folder を見ないが、この規約を単位の計画の入力と検査の根拠にする。作業者は置き場で何が共有かを既に知っているので、共有の意図の宣言の欄を作らない。Content Directory の制約で全てのエッジケースは防げないので、守る物を「機械が防ぐ」「検出して直せる」「保証しない」の 3 段に分ける（§2.3）。この前提で revision 1 の D-1・D-3（共有の意図の宣言、連結成分と共有の単位 K の導出）を置き換えた（Phase A の revision 2。§5.3）。
- **D-1 単位の宣言は、単位の木と持ち主の値で planner に渡す。folder を読むのは SceneResourceMap 側の adapter だけ。** 単位の宣言 `BuildUnitLayout`（public、`OneStarMaker.Build.Selection`）は、単位の木（単位の名前と親。一番上は `common`）、bootstrap の単位の名前、root（logical key と表現）→ 単位、asset の GUID → 持ち主の単位（持ち主のある asset だけ）を持つ値で、`BuildContentRequest` の任意の引数として渡す。core の planner は folder も SceneGraph も知らない（program §5.3「core は host の folder の構成を知らない」、I7）。SceneResourceMap を使う host は、`OneStarMaker.Build.Materialization` に足す adapter `SceneResourceUnitLayout`（Editor）に、単位の境界の node の集合、bootstrap の node、host の asset の root の folder（1 つ以上）、Common の folder、境界の node ごとの単位の folder（任意。省いた node は Full の Scene の payload の folder）を渡し、adapter が snapshot の graph と asset の path から宣言を作る（独自の graph の探索や閉包の取り直しはしない）。adapter の規則: (i) 単位の木は SceneGraph の木で、境界でない node は最寄りの境界の祖先の単位に入る。境界の祖先が無い node の root は `common` に入る（SampleGame の 2 つの root の木のため）。(ii) 単位の folder は、入力で明示した folder、無ければ境界の node の Full の Scene の payload の folder。payload も明示も無い境界の node は issue（27 章 §6 の Season のような論理 node は folder を明示して境界にできる。外部計画レビュー 3 巡目の訂正の A）。folder は path を `/` の区切りの segment の列として比べ、文字列の prefix で比べない。2 つの単位の folder は、片方の単位が他方の祖先である時だけ入れ子になってよい。同じ folder、祖先の関係に無い単位どうしの入れ子、子の単位の folder が祖先の単位の folder の外にある時の逆向きの入れ子は issue（2 巡目の 1）。Common の folder は論理の一番上で、host の物理的な親ではないので、一番上の境界の単位の folder が Common の folder の下にあることは求めず、Common の folder と単位の folder が重なる（同じか入れ子）のは issue。(iii) asset の持ち主は (ii) の比べ方でその path を含む最も深い単位の folder の単位、Common の folder の下なら `common`。host の root の外の asset は持ち主なし（写してよい）。host の root の下で、どの単位の folder にも Common の folder にも入らない asset が閉包にあれば、理由（asset の path、それを閉包に含む root）つきの issue（`UnownedHostAsset`。前提の「必ず folder に入っている」の違反。訂正の B を採り、2 巡目の 1 の「規約外の置き場は検査の外」は採らない）。(iv) root の単位は root の asset の持ち主。持ち主が無い root（host の root の外の asset）は、宣言した node の単位、宣言した node も無い root（host が選択の後に合成した root。SampleGame の UICommon の Scene と SceneResourceMap）は `common`。この `common` への fallback は合成した root のための規則で、host の root の下の持ち主の無い asset を直す規則ではない（それは (iii) の issue）。(v) 単位に選んだ root が 1 つも無い単位（`common` を含む）は issue（`EmptyUnit`。空の directory の build と、木の縮約を作らない。外部 2 巡目の 2）。宣言の無い build（引数なし）は今の 1 directory の経路をそのまま通る（N4）。BuildSystem を単独で使う利用者（c）は、`BuildUnitLayout` を自分で作って渡す。理由: 置き場の規約は SceneResourceMap と 27 章の側の知識で、閉包の検査は folder を知らずにできる。`BuildPurposeDeclaration` と resolver は変えない。
- **D-2 単位の配置の検査は純粋な planner が行う。** `BuildUnitPlanner`（public の static な関数 1 つ、`OneStarMaker.Build.Selection`、Unity の参照なし）は、root（logical key・kind・表現・physical GUID）、root ごとの閉包の GUID の集合、`BuildUnitLayout` を受け、単位ごとの root の集合、単位の閉包、各単位の祖先の列、複製の表（どの GUID が何個の単位の閉包に入るか）と issue を返す。coordinator が projection（`BuildContentProjection.Roots` の閉包）から入力を作る。理由: 中核の判断を Unity なしで単体テストでき、選択の core と同じ置き場の規則（noEngineReferences）に乗る。public にするのは、Selection の IVT が本番の assembly へ開かない方針（`Selection/AssemblyInfo.cs:5-11`）を変えずに Content から呼ぶためで、BuildSystem を単独で使う利用者が build の前に配置を確かめる口にもなる。
- **D-3 検査は「兄弟の asset を閉包に入れない」と「1 つの key の表現を 1 つの単位に置く」の 2 つ。** (a) 単位 X の root の閉包に、持ち主が X でも X の祖先でもない単位の asset（兄弟・従兄弟の物）があれば、build の前に拒む（`SiblingAssetInClosure`。理由に、単位 X、root の logical key、asset の path、持ち主の単位、直し方「X と持ち主の最寄りの共通の祖先の単位の folder へ移す」を書く。27 章 §5 の違反の機械検査）。持ち主が X の祖先（Common を含む）の asset を直接参照するのは許し、Unity はその asset を X の directory に写す（値は同じ、実体は別。D-14）。持ち主の無い asset も写してよい。(b) 同じ `(logicalKey, kind)` の root の表現が 2 つ以上の単位に分かれていれば拒む（`RepresentationSplit`。D-13 を単純にする）。(c) 宣言の形の違反（木の環・一番上が `common` でない・root の単位が木に無い・同じ GUID の root が 2 つの単位にある）は issue。検査は入力の並びに依らない。revision 1 の連結成分の計算と共有の単位 K の導出は外した（D-0）。同じ実体を要する物を作業者が子の単位から直接参照した時（状態が単位ごとに分かれる）は、型から状態を推し量らない以上機械には分からず、保証しない側に置く（§2.3 の (c)）。理由: 置き場の規約で持ち主が決まるので、配置は導くものではなく読むものになり、検査は単位の木の祖先の関係 1 つで書ける。
- **D-4 単位の identity は `<revision>.u.<unit>`。** 単位の名前は `ContentManifestValidation.Segment` の文字から `.` を除いた 1〜48 字（adapter は境界の node の identity を使い、使えない文字があれば issue）、`common` は Common の単位の予約名。単位の名前は大文字小文字を無視して一意（Windows の path と合わせる。大文字小文字だけ違う 2 つの名前は issue）。revision は今の identity（UTC 時刻 + GUID、52 字）のまま。単位の identity は 103 字以内で `ContentManifestValidation.Segment`（128 字、英数字と `-_.`）を満たす。`.u.` を含む identity は単位の identity として予約し、coordinator の今の identity（`.` を含まない）と重ならない。理由: (i) gate は層どうしで revision が同じ予約を拒み（`ContentRevisionGate.Reserve` :101-106）、Unity は同じ build 名の 2 つ目の登録を拒む（S4-4b-0 の R）ので、単位ごとに別の identity が要る。(ii) install の場所（`installed/<contentSet>/<identity>`）・receipt・追い出し・削除の lease が単位ごとにそのまま働く。(iii) 単位の identity から revision を取り出せるが、それを同じ revision の根拠にはしない（D-5）。build の workspace は単位ごとに `work/<target>/<contentSet>/<unit>` に分ける（同じ workspace だと単位どうしが上書きし合う。A2 の代替構成の指摘を採用）。
- **D-5 revision の同一性は索引の digest で結ぶ。transport manifest の DTO は変えない。** publish の出力は、単位ごとの `<公開先>/<単位の identity>/`（`transport.json` v1 と `content/`）と、`<公開先>/<revision>/revision.json`（revision の索引）である。単位は公開先の直下に今の 1 directory の公開物と同じ形で並ぶので、今の取得元の照会（`IndexedContentOrigin` が revision を指定した照会に `<revision>/transport.json` で答える。:71）で単位の identity を指定して見つかる（A2 の代替構成の配置を採用。後段が LAN の取得元と取得の調停をそのまま使える）。各単位の `transport.json` は今の v1 の形のままで、`revision` は単位の identity、`files`・`sourceFiles`・`index`・`sourceClosure` はその単位の root と閉包の範囲に絞り、`declaration` は全単位で同じ（A2 のアーキテクチャゲートの 7 を採用）。索引は contentSet・revision・target・Unity の版・root schema・bootstrap の単位の名前・計画の digest（宣言と単位ごとの root の key の正規化した列の SHA-256）と、単位ごとに名前・親の単位の名前（`common` だけ空）・単位の identity・manifest の SHA-256・content の bytes・build の所要（D-12）・root の key の一覧（今の `index` の entry と同じ `(logicalKey, kind, representation)`）、複製の表（2 つ以上の単位に入った source の asset の GUID の数と、`content/` の file の sha256 が単位の間で同じ file の数と bytes）を持ち、並びは値から決まる（同じ build の結果からは同じ bytes）。単位の木の正本は索引で、親の欄は digest に覆われる（外部 2 巡目の 2。revision 1 の「共有の単位の名前」の欄は外した）。索引の読み口は読む時に、木の成立（`common` がちょうど 1 つで親が無く、他の全ての単位の親が索引にあり、環が無い）、bootstrap の単位の存在、同じ `(logicalKey, kind)` の全表現が 1 つの単位にあること、単位の間で root の key が重ならないこと、大文字小文字だけ違う単位の名前が無いことを検査し、合わなければ検証の失敗にする。祖先の列は索引の読み口の 1 つの関数（`Ancestors`）だけが出し、取得（D-7）と登録（D-9）はその関数を使う（別に実装しない）。利用者が pin するのは索引の bytes の SHA-256。取得と登録は、各単位の manifest の digest が索引の entry と一致すること、各単位の identity が索引の revision と単位の名前から作った値と一致することを求める。理由: 名前が同じだけでは合わせない（計画書 §2・§5.1 の 1）。manifest の digest を索引に入れれば、単位の manifest から索引を指す欄は要らず（digest が衝突しない限り索引に載った bytes そのもの。生成 root の bytes も `content/` の file の sha256 で manifest に覆われる）、manifest の DTO と root の serialize の欄を足して単位に分けない build の bytes を変えることも無い（N4）。索引の読みは今の `ContentPurposeIndex` と同じ順（上限 4 MiB と digest、型、版）にする。**公開の完了の境界:** 全ての単位の公開物を staging から公開し、各単位の公開物の `transport.json` を読み直して digest を求めた後に、最後に索引を staging から公開する（索引の公開が revision の公開の commit point）。途中の失敗では索引を公開しないので、公開された索引は欠けた単位を指さない（先に公開した単位は索引から指されない公開物として残り、取得元の掃除は今の publish と同じく対象外）。同じ result の publish のやり直しで単位の公開物が既に在る時は、その `transport.json` の digest が今回の値と同じなら再利用し、違えば失敗にする（索引は公開しない）。publisher は索引の entry の一覧が各単位の manifest の `index` と、単位の root の entry（生成の時に記録した一覧）の和と一致することを公開の前に検査する（外部計画レビュー 1 巡目の 1・5）。
- **D-6 単位は単位の identity の installed revision として、今の install のまま入れる。索引は cache の別の場所に、信用しない写しとして置く。** 単位の install は今の `ContentInstaller` と receipt をそのまま通る（install 先は `installed/<contentSet>/<単位の identity>`）。検証済みの索引の bytes は、その取得で単位が 1 つ以上 installed になった後に、`<cache root>/indexes/<contentSet>/<revision>.json` へ cache の transaction の中で一時 file と rename で書く（単位が 1 つも入らなかった取得は写しを残さない。外部 2 巡目の申し送り）。読む側は、この写しを常に呼び手が pin した索引の digest で照合し直し、写しを根拠にしない（写しが無い・合わない時は「索引が無い」）。索引の写しは cache の使用量に数え、その revision の最後の単位を追い出し・削除する同じ transaction の中で消す（写しの数は installed の単位を 1 つ以上持つ revision の数を超えない）。今の掃除は `indexes/` を壊れた file として扱わない（外部計画レビュー 1 巡目の 5。初稿は予算に数えず掃除の対象外にしていて、revision の数に応じて溜まった）。理由: install の検証・staging・rename・予算・追い出し・削除の lease・tombstone を単位ごとに変えずに使え、receipt と root の bytes を変えない（初稿は索引を単位の directory に写して receipt に欄を足したが、A2 で単位の配置を代替構成の形に変えたので、単位の install に索引を混ぜずに済む）。追い出しは単位ごとで、K だけが追い出された状態も「一部だけ installed」として見える（D-7）。
- **D-7 選んだ単位の取得は、索引の digest を対象にした口で、単位ごとに今の取得を呼ぶ。** `ContentUnitAcquisition`（public、`R/Distribution/`）は、索引の bytes の口（呼び手が渡す `IContentArtifactSource`。root は取得元の root で、`<revision>/revision.json` を相対の path で開く）、今の取得元の列、contentSet・target・revision・索引の digest・選んだ単位の名前・予算を受ける。索引を取って digest を照合し、選んだ単位（bootstrap を含めなくてよい）にその祖先の単位を索引の `Ancestors` で全て足し（子は祖先の物を key で引きうる。どの key を引くかは静的に分からないので、祖先を欠いた組を作らない）、単位ごとに今の `ContentAcquisition.AcquireAsync` を pin（単位の identity と索引の manifest の digest）で呼ぶ。取得の間は、選んだ全ての単位の key を cache の追い出しの保護に入れる（今の `MakeRoom` は今回の 1 つの key しか守らない。`ContentCacheStore.cs:196-197`。取得の request に「守る key の集合」の任意の欄を足し、install の予約へ渡す）。全ての単位の後に、cache の読み口で選んだ組が全て installed で索引と一致することを読み直し、欠けがあれば失敗にする（A2 のアーキテクチャゲートの 3 を採用）。**保護の範囲（外部計画レビュー 1 巡目の 4）:** 保護の key の集合は 1 回の取得の呼び出しの間だけ、その取得自身の install の追い出しを止める（永続しない。取得が終われば、後の `Evict` や別の取得は単位を消しうる）。別の操作（別の取得、明示の `Evict`、掃除）が組の単位を消すことは止めず、検出して fail-closed にする: 取得の最後の読み直しと、登録の予約の中の再検証（D-9。今の `RegisterCore` と同じく予約の中で全単位を検証し直す）が欠けを見つけたら、取得も登録も失敗で、部分的な組を登録しない（N7）。登録した単位は gate の予約の read lease を持ち、追い出しと削除は `ContentRevisionGate.TryAcquireDelete`（`ContentCacheStore.cs:217`）で拒まれる（今の方式）ので、登録から Play の終わりまでは今の寿命で守られる。取得の終わりから登録までの間は守らない（本スライスでは検出だけ）。後段への接続: 取得の最後に単位ごとの read lease（`ContentRevisionGate.AcquireRead`、:17）を取り、それを登録の予約へ渡す（または予約の中で再取得・再検証する）形で、取得から登録までを今の lease と transaction の順を壊さずにつなげられる見込みで、cache 全体を通信の間 lock し続ける形は採らない。この受け渡しは S4-4b-2 の A1 が設計する。途中の単位で失敗したら残りを始めずに失敗を返す（install 済みの単位は cache に残り、半端な install は今の規則で公開しない）。選んでいない単位の照会・file は開かない。結果は単位ごとの今の取得の結果の列と、組の状態である。cache の読み口（`ContentCacheStore` の internal と public の包み）は、索引に対して単位ごとに installed（receipt の digest が索引と一致）か無いかを返し、revision として「全体」「一部」「無い」を返す。「取得の途中」は取得の口の状態（今の `ContentAcquisitionState` と同じ形の進行の値）で見分ける。理由: 1 つの単位の取得は今の取得の 1 回（照会・到着の観測・取得元の列の進み方・pin）と同じで、取得元・規則・LAN を作り直さずに使える。単位の集合の規則（索引、祖先を足す、組の保護と読み直し）だけを新しい口に置く。取得元の head と pin の file から単位の revision を見つけること、取得の合流・取消の粒度・進捗の集計は S4-4b-2（D-9、G25）。
- **D-8 単位の directory は単位の口でだけ登録できる。** 登録の今の口（installed の pair の `RegisterVerified`、管理下の path の `Register`、上書きの層）は、identity が単位の identity の形（`.u.` を含む）の directory を `InvalidConfiguration` で拒む（native の登録の前。identity は呼び手が渡す値と installed の receipt から得られる）。単位の口は、層ごとに identity が索引から作った値であることを求め、native の登録の後に root の identity が層の identity と一致することを今の `ContentDirectoryIndex.TryCreate`（:44）で確かめる。理由: 単位の directory は普通の installed revision の形をしているので、拒まないと今の installed の pair の口から単独で登録でき、索引との結び付き（N3）を迂回する。初稿は root に serialize の欄（単位の記録）を足す案だったが、単位に分けない build の root の bytes を変え（A2 のアーキテクチャゲートの 8）、root の検査は native の登録の後でしかできない（同 5）ので、identity の形の予約に変えた。予約の判定は名前で受け入れるのではなく名前で拒む側にだけ使い、受け入れの根拠は索引の digest（D-5）である。
- **D-9 登録の口は session の internal の 1 つの口に限り、Play の入口・起動の key・要求時解決への配線は S4-4b-2 にする。** `ContentDirectorySession.RegisterVerifiedUnits(VerifiedRevisionUnits)`（internal）を足し、層の列は「単位の列（単位の木の親 → 子、同じ深さは名前の ordinal 順）と任意の上書き」を引数で受ける形に広げる。単位の session の `VerifiedRevision` は null とし、組は別の property `VerifiedUnits`（索引の digest・revision・登録した単位と各単位の検証済みの値）で持つ（A2 のアーキテクチャゲートの 13 を採用）。**identity と役割（外部計画レビュー 1 巡目の 6）:** 層は役割（base・上書き・単位とその名前）を明示して持ち、上書きかどうかを層の数や位置で決めない（今の `Overlay` は `_layers.Length > 1` で決まる。`ContentDirectoryLayers.cs:50`）。単位の session の `BuildIdentity` は revision（単位の identity でも `common` の identity でもない）、`Declaration` は全単位で同じ宣言の値、session の cache の prefix は revision と索引の digest から作り、層ごとの cache の key は単位の identity を含む（今の上書きの層の prefix と同じ形）。session 全体の後始末・解除はどの層の token も同じ session の数え方で扱う（今の規則）。単位に分けない session の `BuildIdentity`・`Declaration`・cache の prefix と key・上書きの判定は今と同じ値になる（N4）。要求時解決（`RegisteredDirectoryRoute` / provider）は `VerifiedRevision` が null の session に route を作らない今の分岐をそのまま通り、route を作らない理由に「単位の session は要求時解決に未配線」を区別して出す。本スライスの Play は検証の driver がこの口を呼び、`AssetManagement.InstallContentDirectory` と content の読み口（`LoadContentSceneAsync` / `LoadContentAssetAsync`）で読む。起動の key（`content:*`）、Play ボタン、取得元の head、pin の file は変えない。理由: 本スライスの問いは単位の成立で、入口からの縦断は S4-4b-2 の最初の縦断（bootstrap だけで Play を始める）の一部である。Play の入口と起動の key は bootstrap だけの登録を前提に形を決める方が二度手間にならない。program の行の割り当ての移し替えで、提供する機能・保証・優先順位は変えない（S4-4b-2 の問いに元から含まれる）。program §8 の S4-4b-2 の行の入力を同じ変更で直す（§4）。
- **D-10 単位に分けた base に上書きを重ねる登録は拒む。** 単位の口に上書きを渡すと `InvalidConfiguration` で拒む（load の前、native の登録の前）。単位に分けない base と上書きの経路は変えない。理由: 上書きの計画（逆引き・作り直せない root の判断）は base の manifest の `sourceFiles` と `sourceClosure` を読み、単位に分けた base ではそれが単位に散る。計画書 §5.3 の推奨（上書きのある Play は上書きに要る base の単位を起動の時に揃える）は S4-4b-2 が持つ。§2.8 に、上書きの記録の 5 欄が索引の digest で成り立つ見込みを書く（接続面 4）。
- **D-11 SampleGame の宣言は単位に分けない。adapter は合成 fixture で示す。** 本スライスの Play の検証は、folder の木の形の合成 fixture（SceneResourceMap を持つ）で SceneResourceMap 側の adapter から行い、SampleGame の目的の宣言・batch・Play の入口は変えない。理由: SampleGame の規模と構成を設計の基準にしない（program §5.3）。単位を使う製品の利用経路は Framework の public の口（adapter・宣言・build・publish・索引・取得）で、その利用者（a）(c) は合成 fixture で再現できる。SampleGame の境界の node と bootstrap の node（季節・Title と Home の bootstrap 等）は host の policy で、S4-4b-2 の縦断で Play の入口から使う時に、その A1 が決める。SampleGame の今の置き場が軸 B に合っているか（兄弟の asset の参照の有無）は、その時に adapter の検査が示す。**後段への入力（外部 3 巡目とその訂正の集計。前提への反証ではなく、SampleGame を前提に合わせる時の作業の一覧）:** (1) Full の Scene の payload を持たない node が 8 つ（`InGameScene`・`InGameSession`・`HomeScene`・`OutGameSession`・`Season_Spring`〜`Winter`）。境界にするなら folder を明示する（D-1 の (ii)）。(2) 27 章 §3.3 の共有の置き場 `Seasons/Materials/` の asset が Scene の閉包の 455 件中 432 件で、今の境界の選び方ではどの単位の folder にも入らず `UnownedHostAsset` になりうる。`Seasons` の論理 node を境界にして folder を明示するか、置き場を直す。(3) Cell 系の Scene が兄弟の `Spring_Lighting/Spring_Lighting/LightingData.asset` を参照する 6 件。Cell と Lighting を別の単位にすると `SiblingAssetInClosure` になり、bake の置き場は Unity が決めるので「LCA へ移す」は作業者の操作で直せない（境界の選び方か bake の設定で扱う）。(4) `HpGauge` の folder が SceneGraph の親 `ConfirmDialog` の folder の下に無い（`OutGame/` の下で兄弟）。両方を境界にすると (ii) の issue。集計は外部レビューの YAML の近似で、Unity の `GetDependencies` ではない。
- **D-12 観測は索引と preflight に出す製品の能力にする。** 単位ごとの content の bytes（転送量）、単位ごとの build の所要（単位の数が build の時間を左右し、境界の粒度を決める材料になる。外部 3 巡目の申し送り）、単位の間の複製（同じ source の GUID が入った単位の数の表、同じ sha256 の file の数と bytes）、bootstrap の閉包の大きさ（bootstrap の単位とその祖先の bytes の和）を、索引（D-5）と preflight の `units` の節に書き、索引の public の読み口から読める。閾値は持たない（計画書 §2「閾値は SampleGame の規模で決めない」）。理由: 共通の単位の肥大と複製の量を、Stage II の成立を見直す材料にする（計画書 §2 の観測）。表示の UI は作らない（S5）。
- **D-13 要求の答えは、登録した単位の集合で変えない。** 1 つの `(logicalKey, kind)` の全ての表現は 1 つの単位にある（D-3 の (b)）ので、表現の fallback（今の exact → `Full`）はその単位の中で閉じ、単位をまたがない。単位の session の key の解決は、key の単位が登録されていればその層から今の規則で読み、登録されていなければ失敗する（今の `EntryMissing`。理由に索引から引いた単位の名前を書く）。単位の間で root の key は重ならない（AC-P2）ので、答えは登録した単位の順にも依らない。登録は native の登録の後に、各単位の root の entry の `(logicalKey, kind, representation)` の集合が索引のその単位の一覧と等しいことを検査し、違えば巻き戻して失敗にする（publish の検査は D-5）。理由: 「単位を足す順で要求の意味が変わらない」は、未取得の単位を含む同じ revision の論理的な解決の結果の契約である（#237 の外部計画レビュー再確認）。revision 1 は表現を単位に分けることを許し、索引全体で fallback を決める規則にしたが、表現を 1 つの単位に置く規則で同じ契約をより小さく満たす（revision 2）。後段（S4-4b-2）は「未登録なら失敗」を「その単位を取得して登録してから読む」に変えるだけで、答える entry は変わらない。単位に分けない session の解決は今のまま（N4）。
- **D-14 native の id の衝突と、複製の保証の範囲を分ける。** (i) 単位の root の entry（logical key で引く物）の native の id（Scene の id か `LoadableObjectId`。今の `SameNativeId`、`ContentDirectoryLayers.cs:146`）が別の単位の root の entry と同じなら、登録は native の登録の後に巻き戻して失敗にする（native の load は directory を指定せず id で読むので、論理的な entry と実体が食い違う。今の上書きの影と同じ理由）。planner は同じ GUID の root を 2 つの単位に置かないので（D-3 の (c)）、正しい build では起きない。(ii) root でない物（祖先・Common の持ち主の asset を子が直接参照した写し、持ち主の無い asset、script をまとめた file）の native の id は単位の間で衝突しうる（S4-4b-0）。この写しについて本スライスが示すのは、同じ source の状態から 1 回の build で作った単位の間で値が等しいことだけで、実体の同一性は保証しない（§2.3 の (c)）。根拠は S4-4b-0 の実測と本スライスの Play の検証（AC-N2c）の範囲（同じ `Library`・合成 fixture・Domain Reload 無効・`-nographics`）に限る。(iii) 順を変える製品の API は作らない。
### 2.3 このスライスの問いと、進める最低条件

問いは §1 のとおり。進める最低条件は、次の不変条件と成立条件の全てが、§2.4 の受け入れ条件で示されること。

#### 守る物の 3 段（owner と決めた落としどころ、2026-12-04）

Content Directory の制約（build は自己完結、id で読む、directory を指定して読めない）で、全てのエッジケースは防げない。現実的にでき、作業者の苦労が少なく、誤った操作を直せる所に線を引く。受け入れ条件は (a) と (b) に付け、(c) には付けない。

- **(a) 機械が防ぐ:** build の前の検査（兄弟の asset の閉包への混入、表現の単位への分割、SceneGraph と folder の親子のずれ、宣言の形。D-1・D-3）、索引の digest による revision の結び付き（D-5）、部分的な組を登録しない（N7）、publish の commit point（D-5）、単位の directory の単独の登録の拒否（D-8）、単位の root の native の id の衝突の拒否（D-14 の (i)）。
- **(b) 検出して直せる:** cache の単位の欠け・改ざん・別の publish の単位の混入、取得から登録までの間の他の操作による追い出しは、取得の読み直しか登録の予約の中の再検証で理由つきで止め、直す操作は「索引の digest で組を取り直す」1 つに揃える（D-7）。build の前の拒否は、理由に直し方（LCA の folder へ移す、表現を 1 つの単位に揃える）を書く。
- **(c) 保証しない:** `AssetDatabase.GetDependencies` の閉包と Unity の content build が実際に集める集合の違い、root でない写しの実体の同一性（同じ実体を要する物を作業者が子から直接参照した場合を含む）、合成 fixture の外（他の asset の種類、描画、別の `Library`、Domain Reload 有効）。見つかったら後続の入力にする。

#### 不変条件（起きてはいけないこと）

- **N1 選んでいない単位の bytes を取得・install しない。** 選んだ単位の取得・install・登録・load の途中で、選んでいない単位の file を取得元から開かず、cache に書かない。
  - 崩しうる経路: (i) 取得が単位でない location を install に渡し、manifest の外の file まで開く道（今の installer は manifest の file だけを開く。`ContentInstaller.cs:105`）。(ii) 単位の取得が失敗した時に、pin なしの今の取得（head の目的 build を取る）へ黙って切り替える道。(iii) 共有の単位を足す規則（D-7）が「全単位」に広がる道。(iv) Play の検証の driver の fixture の準備が全単位を cache に置く道（対照の round の準備と本番の round の準備の混同）。(v) 取得元の照会が単位の identity でなく revision や head で照会し、別の build を取る道（D-7 は単位ごとに pin で照会する）。
  - 探索した境界: `ContentInstaller`・`ContentArtifactSource`（Local・HTTP）・`IndexedContentOrigin` の location の解決。未確認: HTTP の取得元に単位の location を渡す形（本スライスの検証は Local の取得元。HTTP は同じ `OpenReadAsync` の相対 path なので経路は同じと読んだが、測らない）。
- **N2 単位 X の root の既知の閉包（`GetDependencies`）には、持ち主が X か X の祖先の asset と、host の root の外の asset しか無い。** directory の実際の中身は (c)（保証しない）で、機械が検査するのは既知の閉包である（外部 2 巡目の申し送り）。 兄弟の単位が持ち主の asset を X の閉包に入れる build は、directory を 1 つも作らずに拒む。持ち主の単位から key で引く物は、持ち主の単位の directory にだけ root として在る。
  - 崩しうる経路: (i) 単位 X の root（Scene・prefab）が兄弟の単位の folder の asset を直接参照し、Unity がそれを X に集める道（D-3 の (a) で塞ぐ）。(ii) host が選択の後に plan へ合成した root（SampleGame の bootstrap の合成のような）の閉包が planner の入力に入らない道（planner の入力は合成の後の projection から作る。§4）。(iii) `AssetDatabase.GetDependencies` の閉包と Unity の content build が実際に集める集合の違い（(c) の保証しない側。Play の検証の (b) で、key で引く物の実体が 1 つであることだけを見る）。(iv) 同じ GUID を別の logical key・表現の root として 2 つの単位に置く宣言（D-3 の (c)）。(v) SceneGraph と folder の親子がずれ、持ち主の読みが単位の木の祖先の関係と食い違う道（D-1 の adapter の (ii) で拒む）。(vi) 別の枝の単位の folder が同じか入れ子で、片方の物を他方の持ち物と読む道（D-1 の (ii)、segment の比較）。(vii) host の root の下で持ち主の無い asset が「持ち主なし」として素通りする道（D-1 の (iii) の `UnownedHostAsset`）。
  - 探索した境界: `AssetDependencySnapshotBuilder`（閉包の取り方）、`BuildContentProjection`（閉包の照合）、`UnityContentDirectoryAdapter`（root の生成と build の入力）、`SampleGameBootstrapContentComposer`（合成の root）。
- **N3 1 つの登録に入る単位は、検証した 1 つの索引に載った bytes だけにする。** 名前（revision・単位の名前・contentSet）が同じだけの別の build の単位、索引の無い単位、索引と digest の違う単位を混ぜない。
  - 崩しうる経路: (i) 同じ名前の単位を別の publish から写した directory（revision の文字列は GUID を含むが、手で写せば同じ名前になる）。(ii) 単位の directory を今の installed の pair の口（`RegisterVerified`。起動の `AbstractApplicationInitializer.cs:1291` から呼ばれる）や管理下の path の口で単独に登録する道（D-8 で塞ぐ）。(iii) 索引の digest を照合した後、登録の予約の前に installed の単位が入れ替わる道（今の `RegisterCore` は予約の中で base を検証し直す。単位も予約の中で全単位を検証し直す）。(iv) cache の索引の写し（D-6）を、呼び手の pin した digest と照合せずに根拠にする検証。
  - 探索した境界: `InstalledRevisionVerifier.Verify`（:47-98）、`ContentDirectorySession.RegisterCore`（:151-160）、`ContentDirectoryLayers.RegisterNative`（:94-135）、`ContentRevisionGate.Reserve`。
- **N4 単位の宣言の無い build・publish・install・登録・上書きの結果を変えない。** 宣言の無い build の生成 root の serialize の欄と entry、`transport.json` の欄の集合と `index`・`sourceClosure`・`declaration` の値（同じ入力の時）、install の結果・receipt・検証、起動の登録、上書きの登録、session の `BuildIdentity`・`Declaration`・cache の prefix と key・上書きの判定が今と同じ（`files` の sha256 は Unity の出力に依るので比べない）。
  - 崩しうる経路: (i) manifest の DTO に欄を足して全ての manifest の bytes が変わる道（D-5 で足さない）。(ii) 単位のための欄を receipt・root に足し、全ての build・install の bytes が変わる道（D-6・D-8 で足さない）。(iii) 層の列を単位の列に広げた時に、base 1 つ・上書き 1 つの照合・影・解除の順が変わる道。(iv) coordinator の単位の分岐が workspace・identity・outcome の書き方を宣言の無い build でも変える道。(v) D-8 の identity の形の拒否が、今の identity（UTC 時刻 + GUID）の directory を誤って拒む道。(vi) 層に役割を持たせた時に、上書きの判定・`BuildIdentity`・cache の prefix の今の値が変わる道（D-9）。
  - 探索した境界: 上の各 file の宣言の無い経路。既存のテスト（`ContentDirectorySessionTests`・`ContentOverlaySessionTests`・`BuildContentFullModeTests`・`ContentPurposeIndexPublishTests`・`ContentInstallerTests`・`ContentDeliveryFailureMatrixTests`・SampleGame の `OverlayRegistrationIntegrationTests`・`BuildContentDirectoryIntegrationTests`）が守る範囲。
- **N8 要求の答えは、登録した単位の集合と順で変わらない。** 単位の session で、ある key の要求は、その key の単位が登録されていればその単位の entry を返し、登録されていなければ失敗する。別の単位の entry（fallback の `Full`、native の id が同じ別の root）を返さない。
  - 崩しうる経路: (i) 1 つの key の表現が 2 つの単位に分かれ、今の `Resolve` の exact → `Full` の fallback が登録した単位の別の表現を返す道（D-3 の (b) で塞ぐ）。(ii) 索引の一覧と実際の root の entry が食い違う道（D-13 の登録の後の検査）。(iii) 別の単位の root の entry と native の id が同じで、native の load が後から登録した単位の物を返す道（D-14 の (i)）。
- **N5 最初の load の後に単位を登録しない（13 章の「時点」を解かない）。** 単位の層は登録の口の引数だけで決まり、作った session に単位を足す member を持たない。
  - 崩しうる経路: (i) 層の列や session に単位を足す member を足す道。(ii) 2 つ目の session を install して単位を足す道（`AssetManagement` の 2 件目の拒否、gate の process に 1 つの登録で塞がれている）。(iii) 検証の driver が load の後に別の単位を native で登録する道（製品の口ではないが、検証の結果を「時点」の外の観測で汚す）。
- **N6 単位の宣言・計画・build・publish・索引の読み・取得・cache の読み口は、SceneResourceMap・resolver・SceneDirector・SampleGame の型を参照しない。** 新しい asmdef の参照を足さない。
  - 崩しうる経路: (i) planner の入力に `SceneResourceMap` 由来の型（`SceneResource`）を取る道。(ii) 単位の取得を `ContentResolution` の型に置く道。(iii) 検証の都合で Content の asmdef から SampleGame を参照する道。
- **N7 選んだ単位の組の一部が欠けた・検証に落ちた時、その組を登録しない。** 一部の単位だけで登録して Play を進めない。
  - 崩しうる経路: (i) 単位の口が検証に落ちた単位を飛ばして残りを登録する道。(ii) 登録の途中（ある単位の native の登録の後）の失敗で、登録済みの単位を残す道（今の巻き戻し・保留の仕組みを単位の列に掛ける）。(iii) 祖先の単位が cache から追い出された後に、子の単位だけで単位の口を通る道（D-7 の祖先を足す規則を登録の口でも検査する）。(iv) 取得の途中で後の単位の install の追い出しが先に入れた単位を消し、取得が成功を返す道（A2 のアーキテクチャゲートの 3。D-7 の保護と読み直しで塞ぐ）。

#### 成立条件（起きなければならないこと）

- **P1 1 つの宣言から 1 回の build で単位ごとの正規の directory を作り、publish が索引と単位ごとの transport を出す。** 全ての単位の identity が同じ revision から作られ、索引が全単位の manifest の digest を持ち、各単位の root は自分の単位の root の entry だけを持つ。
- **P2 索引を登録せずに読み、key から単位を引ける。** 未取得の単位も索引から選べる（接続面 2）。
- **P3 選んだ単位とその祖先だけを、索引の木から自動で決めて取得・検証・install でき、cache の読み口が単位ごとの状態と revision の「一部」を返す。**
- **P4 payload の source が読めない Editor の Play で、選んだ単位とその祖先を最初の load の前に登録し、各単位の Scene と asset、祖先の root（Scene を持たない論理 node の付随 asset を含む）が読め、取っていない単位の key の要求は成功しない。** 祖先の root は、key で引いた物と子の単位の Scene が key で引いた物が同じ 1 つの実体で状態を共有する。製品の close で全て離して逆順に解除し、Play の中で登録が 0 件になる。
- **P5 観測の 3 つ（単位ごとの bytes、複製、bootstrap の閉包の大きさ）を索引の public の読み口から読める。**

### 2.4 受け入れ条件

各条件の後ろの括弧は検証する最低条件。「Play の検証」は §5 の round で、他は offline の EditMode テスト。

- **AC-P1a**（P1、N6）: planner の単体テストで、単位の木 `common` → `boot` → {`group` → `u1`, `u2`} の宣言から、単位ごとの root の集合と閉包、祖先の列、複製の表が期待どおりになる。adapter の単体テスト（fake の gateway で path を与える）で、folder の木から単位の木・持ち主・root の単位が D-1 の (i)〜(iv) どおりに導かれる。Scene の payload を持たない論理 node `group` は、明示した folder で境界になる（外部 3 巡目の訂正の A）。
- **AC-P1b**（P1、N4）: fake の adapter で、単位の宣言つきの build が単位の数だけ adapter を呼び、各呼び出しの identity が `<revision>.u.<unit>`、workspace が単位ごとに別、root の entry がその単位の root だけである。outcome は単位ごとの公開 path と index の entry を持つ。1 つの単位の build の失敗は全体の失敗で、result は成功の path を返さない（publish は失敗の result を拒む）。
  - 合格例: 3 つ目の単位の adapter が失敗し、先に公開した 2 つの単位の `content/<identity>` を消して outcome が失敗を記録する。消せなかった時は outcome が失敗と残った path を記録し、result は失敗である。`work/` の下の workspace は残ってよい（今の coordinator と同じ）。
  - 不合格例: result が成功の単位の一覧を返す、または残った `content/<identity>` が outcome に記録されない。
- **AC-P1c**（P1、N3）: publish の単体テストで、`revision.json` が D-5 の欄を持ち、各単位の `<単位の identity>/transport.json` の SHA-256 が索引の entry と一致し、各単位の manifest は今の v1 の検証（`ContentManifestValidation.Validate`、revision に単位の identity を渡す）を通り、`files`・`sourceFiles`・`index`・`sourceClosure` がその単位の範囲だけを持つ。同じ result を 2 回 publish した索引の bytes は等しい。Incremental の build・上書き・単位の宣言の無い result は単位の publish が拒む。
- **AC-P2**（P2、N8）: 索引の読み口の単体テストで、上限・digest・型・版の失敗の順と答え（`ContentPurposeIndex` と同じ規則）、key（logical key・kind・表現。表現の fallback は 13 章の `ContentEntryTable` と同じ）から単位の名前を返すこと、どの単位にも無い key は「見つからない」を返すこと、`Ancestors` が `u1` に `common`・`boot`・`group` を返すことを示す。木の成り立たない索引（親の無い単位が 2 つ、索引に無い親）、大文字小文字だけ違う単位の名前、単位の間で key が重なる索引、1 つの key の表現が 2 つの単位にある索引は、どれも検証の失敗にする。登録・content の file を開かない。
- **AC-P3a**（P3、N1）: fake の取得元（`ContentOriginTestSupport` の Local の root）で、`u1` だけを選んだ取得が `common`・`boot`・`group`・`u1` の 4 つだけを install し、取得元の照会と bytes の口が開いた相対 path の集合に `u2` の単位の identity が 1 つも無い（取得元の照会と open の記録で数える）。
- **AC-P3b**（P3、N3）: 索引の digest の不一致、単位の manifest の digest が索引と違う（別の publish の同じ名前の単位を置いた）、単位の `content/` の file の改ざんで、その単位を install せず理由を返し、後の単位の install を始めない。install 済みの単位は cache に残り、読み口は「一部」と答える。
- **AC-P3c**（P3、N7）: cache の読み口が、取得の前に「無い」、`common`・`boot`・`group`・`u1` の後に「一部」（単位ごとに installed / 無い）、全単位の後に「全体」、`common` だけを追い出した後に「一部」（`common` が無い）を返す。予算を 4 つの単位がちょうど入る大きさにした cache で、`u1` の install の追い出しが同じ取得で入れた祖先の単位を消さない（消せないなら取得は `BudgetUnsatisfied` 等の失敗で、成功を返さない）。
- **AC-N3a**（N3）: session の単体テスト（fake の native）で、(i) 単位の identity の形の directory を `RegisterVerified`・`Register`・上書きの層で登録すると、native の登録の前に `InvalidConfiguration`。(ii) 索引の digest と違う索引の写し、索引と manifest の digest が違う単位、索引に無い単位の名前、索引の revision と単位の名前から作った値と違う identity を、どれも native の登録の前に拒み、予約と lease を残さない。(iii) native の登録の後の root の検査（root の identity と層の identity、単位の間の key の重なり）に落ちた時は、登録済みの単位を逆順に巻き戻し、登録 0 件・予約なしで失敗する。(iv) 予約の中の再検証の前に単位の receipt を書き換えた場合も拒む。
- **AC-N4a**（N4）: 既存の build・publish・install・登録・上書きのテストが変更なしで通る（判定必須の全 EditMode 回帰に含まれる）。宣言の無い build の `transport.json` の欄の集合と `index`・`sourceClosure`・`declaration` の値、生成 root の serialize の欄の集合が、今の code の出力と同じ（単体テスト）。
- **AC-N4b**（N4）: 今の identity の installed revision を、今までどおり検証・登録できる（D-8 の拒否に掛からない）。receipt の欄は変わらない。
- **AC-N5**（N5）: 層の列と session に、作った後に単位を足す public・internal の member が無い（型の member の列挙のテスト）。単位の session を install した後の 2 つ目の session の install は今までどおり拒まれる。
- **AC-N6**（N6）: 製品の asmdef（`Scripts/` の下）の参照が変わらない（file の差分 0）。テストの側に足すのは §3 の probe の asmdef 1 つだけ。planner・索引・単位の取得の型が `SceneResourceMap`・`ContentResolution`・`SceneDirector`・`SampleGame` の名前空間を参照しない（判定 C が `using` と完全修飾を grep で読む）。
- **AC-N7**（N7）: session の単体テストで、(i) 祖先の `group` を欠いた単位の組（`common`・`boot`・`u1`）、(ii) 3 つ目の単位の native の登録が失敗する組で、登録の口が失敗を返し、登録済みの単位を逆順に解除し、予約を返す。部分的な session を返さない。
- **AC-N2a**（N2、(a)）: planner と adapter の単体テストで、代表例として次を確かめる。(i) `u1` の root の閉包に `u2` の folder の asset がある宣言を `SiblingAssetInClosure`（理由に単位・root・asset の path・持ち主・直し方の LCA の単位）で拒み、coordinator は adapter を 1 回も呼ばない。(ii) `u1` の root が `group`・`boot`・`common` の folder の asset と host の root の外の asset を直接参照する宣言は通り、複製の表に入る。(iii) 同じ key の表現を `u1` と `u2` に置く宣言を `RepresentationSplit` で拒む。(iv) 別の枝の単位（`u1` と `u2`）の folder が入れ子の入力、payload も明示も無い境界の node、host の root の下で単位の folder にも Common の folder にも入らない asset の閉包、root の無い境界の node を、adapter がそれぞれ理由つきの issue で拒む。
- **AC-N8a**（N8、接続面 3）: 層の列の単体テスト（fake の native）で、`common`・`boot` だけの session の `u1` の key の要求は `EntryMissing`（理由に `u1`）で失敗し、`common`・`boot`・`group`・`u1` の session は `u1` の entry を返す。`boot` の key の答えは両方の session で同じで、単位の層の順を並べ替えても答えが同じ。
- **AC-N8b**（N8、(a)）: session の単体テスト（fake の native）で、(i) ある単位の root の entry の集合が索引のその単位の一覧と違う、(ii) 2 つの単位の root の entry の native の id が同じ、のどちらも、native の登録の後の検査で巻き戻し、登録 0 件・予約なしで失敗する。
- **AC-P4・AC-N2b**（P4、N1、N2）: Play の検証の round R1（§5）で、`u1` だけを選んで取得した cache（`common`・`boot`・`group`・`u1` が在り、`u2` が無い）から、payload の source が読めない状態で単位の口で登録し、Play の中で次を観測する。(a) `boot` の Scene と `u1` の Scene と `u1` の asset が content の読み口で載り、class と値が期待どおり（Missing 0）。(b) `common` の root `ProbeState` と `group` の root `GroupData` を driver が key で引いた物と、`u1` の Scene の component が key で引いた物がそれぞれ同じ実体で、片方に書いた状態をもう片方で読める。(c) `u2` の Scene と asset の key の要求は `EntryMissing`（成功しない）。(d) EnterPlayMode の後から ExitPlayMode の完了までの Unity の Error・Exception 0 件。(e) 製品の close（`AssetManagement.CloseContentDirectoryAsync`）で全て離して解除した後、ExitPlayMode の前の Play の中で native の登録の一覧が 0 件。
- **AC-N2c**（N2、D-14、対照）: R1 と R2 の両方で、`SceneU1` の material が直接参照する `TexCommon`（単位の間の写し）の幅・高さ・pixel の hash が fixture の固定値と等しく（R1 と R2 で一致し、同じ誤った値を GO にしない）、R2 では `SceneU2` の `TexCommon` も同じ値で、`TexU1` と `TexU2` を key で引いた物がそれぞれ自分の固定値を持つ（root の取り違えが無い）。実体の同一性は合否に使わない（D-14 の (ii)）。fixture の texture は CPU で読める import の設定にする。
- **AC-P4c**（P4、対照）: Play の検証の round R2（全ての単位を取得して登録。source の遮断は R1 と同じ）で、R1 の (a)(b) の答えが同じで、`u2` の key も読める。比較の経路は test の側にだけ置く（計画書 §4）。
- **AC-P1d**（P1、D-5）: publish の単体テストで、(i) 2 つ目の単位の公開が失敗した publish は索引を公開しない。(ii) 同じ result の publish のやり直しは、在る単位の公開物の digest が同じなら再利用して索引を公開し、違えば失敗して索引を公開しない。(iii) 索引の entry の一覧が単位の manifest の `index` と root の entry の和と違う（検査の入力を壊した）時は公開しない。
- **AC-P3d**（P3、N7、(b)）: 取得の単体テストで、(i) 取得の後、登録の前に別の操作（`Evict`）が `group` を消すと、登録は予約の中の再検証で理由（欠けた単位）つきで失敗し、native の登録 0 件・予約なし。同じ索引の digest で取得をやり直すと、組が揃って登録できる。(ii) 保護の key の集合は取得の後に残らない（取得の後の予算 0 の `Evict` は、登録していない単位を消せる）。(iii) 単位が 1 つも入らなかった取得は索引の写しを残さない。
- **AC-P3e**（P3、D-6）: cache の単体テストで、索引の写しが cache の使用量に入り、その revision の最後の単位を追い出した transaction の後に写しが無い。単位が 1 つでも残る間は写しが残る。
- **AC-N9**（N4、D-9）: session の単体テストで、単位の session の `BuildIdentity` が revision、`Declaration` が宣言の値、cache の prefix が revision と索引の digest から作られ、上書きの判定が役割で決まる（bootstrap の層を上書きと扱わない）。単位に分けない session（base だけ、base と上書き）の `BuildIdentity`・`Declaration`・`CachePrefix`・層ごとの cache の key が今の code の値と同じ。
- **AC-P5**（P5）: build の索引の読み口が、単位ごとの bytes（`content/` の file の size の和と一致）、複製の表（fixture の共通の texture が `u1`・`u2` の 2 つの単位に入る）、bootstrap の閉包の大きさ（`boot` とその祖先の bytes の和）を返す。

時点・終了境界の読み違いを防ぐ例:

- AC-P4 の (e): 合格例は、close の後、ExitPlayMode の前に読んだ native の一覧が 0 件。不合格例は、ExitPlayMode の後に初めて 0 件になる（Unity が Play の終わりに消した物と、製品の close を見分けられない）。
- AC-N8a: 合格例は、`common`・`boot` だけの session の `u1` の key の要求が `EntryMissing` で失敗し、理由に `u1` が在る。不合格例は、`boot` の別の entry が返る、または理由が単なる「見つからない」で、どの単位を取れば直るかが分からない。

- AC-P3a の「開いた path に `u2` が無い」: 合格例は、照会と open の記録が `<revision>/revision.json` と、`common`・`boot`・`group`・`u1` の単位の identity の照会と `<単位の identity>/**` だけ。不合格例は、`u2` の単位の identity の照会か `<u2 の identity>/transport.json` の open が 1 回だけある（manifest だけでも開けば不合格）。
- AC-P4 の (c): 合格例は、要求が `EntryMissing` で失敗し、Play が続く。不合格例は、`u2` の key が別の単位の同じ logical key の物で成功する（索引の key の一意の違反）、または失敗せずに null の handle を返す。
- AC-N7 の「部分的な session を返さない」: 合格例は、例外が返り、`AssetManagement` に session が install されていない。不合格例は、bootstrap だけの session が返る、または例外の後に保留の記録が無いまま native の登録が残る。巻き戻しの解除が失敗して保留に入り、次の登録の前に再試行される場合は合格とする（今の規則と同じ）。

### 2.5 スライス分割の判断（A1 の終わり）

- 契機: 独立した変更理由の混在（BuildSystem の単位の build と publish、DIST の単位の取得と cache、Runtime の複数の単位の登録）と、高リスクで独立して失敗しうる未知（Unity の content build の集め方と閉包の違い、製品の口を通した複数の単位の登録）。
- **分けない。** 理由: (1) このスライスが答える問いは「独立に配布・取得できる単位か」で、build と publish だけでは「取っていない単位なしに成り立つ」を判定できず、登録だけでは製品の単位が無い。問いを分けると、前段は「単位の形の directory ができる」までの判定になり、後段の Play で形の誤りが見つかると前段の凍結をやり直す（計画書 §1 の、入れる物の無いスライスと同じ形）。(2) 3 つの変更は 1 つの入力（索引と単位の identity）で結ばれ、どれも既存の口の延長（新しい asmdef・状態の所有者・寿命を作らない）で、独立に公開する価値が無い（前段だけで使う利用者がいない）。(3) 独立して失敗しうる未知は、検証で別々に判定できる: 閉包の違いは AC-N2b の (b)、登録は AC-N3a・AC-N7 と R1 の (d)(e)。Phase B は offline で閉じる順（planner → build と publish → 索引と取得 → 登録 → Play の検証）で進め、各段の受け入れ条件を先に通す（§4）。
- 割り当ての移し替え（D-9・D-10・D-11）は program の S4-4b-2 の行の入力を直す。提供する機能・保証・優先順位は変えないので担当が決めた（§4 で program を同じ変更で直す）。

### 2.6 ここでは答えない問いと所有する後続

- Play の途中の単位の登録、要求の時点の取得・合流・取消・進捗・期限、先読み → S4-4b-2。
- Play の入口（Play ボタン、取得の操作、pin の file、取得元の head が単位の revision を指す形）と起動の key で単位を登録すること → S4-4b-2（D-9）。
- 単位の session への要求時解決（route・provider・record の由来に単位を出す形、`IContentProvider.Id` / `SourceKind`）→ S4-4b-2（D-9）。
- 単位に分けた base への上書き（上書きに要る base の単位を揃える、上書きの記録の base を索引の digest にする）→ S4-4b-2（D-10）。
- SampleGame の単位の分け方 → S4-4b-2 の A1（D-11）。
- harvest の時に、27 章の「共有は親へ上げる」が配布では共有にならない（祖先の単位に入るのは祖先の Scene と key で引く root だけで、直接参照で共有する物は使う単位の全てに写る）ことを 18 章と 27 章に添える（外部 3 巡目の申し送り）。
- 公開済みの単位の file の外部での削除・改ざんは、取得の時の検出と再公開で扱う（分散 transaction は作らない。外部 2 巡目の申し送り）。publisher の 1 directory の検証は単位の publish でも同じ関数を使う。
- 祖先の単位（特に `common`）の肥大で、子を取るたびにほぼ revision 全体を取るようになった時に分けること → 所有なし（program §10 の U11 に足す）。観測（D-12）が材料。
- 複製の bytes を hash でまとめる配布と保存、リリースで複製させない形 → program §5.3 の owner の方針のまま（所有なし）。
- Player での単位 → U10（対象外）と S4-5。
- 単位の宣言を public の build の入口（X6）に載せる形 → `BUILDSYSTEM_STANDALONE_ENTRY.md` の再開の時（§2.8 の接続面 6）。
- known-good・cache の掃除の入口が単位を扱う形、cache の索引の写しの掃除 → S4-3c-2。
- 単位の間で native の id が同じで bytes の違う file（script をまとめた file、URP の `Lit` の shader の file）を並べて登録した時の描画（shader の variant の欠け）。本スライスと S4-4b-0 の Play は `-nographics` で描画を見ない（A2 の代替構成の risk 1）→ S4-4b-2 の A1 が、SampleGame の縦断で描画を見るかを決める。所有が決まらなければ program §10 の U11。

### 2.7 判定定義と停止規則

- **GO:** §2.4 の全ての受け入れ条件が、GO 候補 head の判定必須テスト（§5）と Play の検証の record で満たされ、§2.3 の不変条件に違反する観測が無い。
- **NO-GO:** どれかの受け入れ条件が満たされない。または不変条件の違反が観測された。`common` の root を key で引いた物が `u1` の Scene から引いた物と別の実体になる（AC-N2b の (b)。key で引く物を持ち主の単位にだけ置く形が製品の経路で成り立たない）場合は NO-GO とし、Phase A を新しい revision で再開する。
- 成立の範囲: Play の検証は Domain Reload 無効の Play で行い、GO は Domain Reload 有効の Play・reload をまたぐ寿命の安全を示さない（§2.8 の 5）。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。スパイクではないので CONDITIONAL ACCEPT は無い。
- A3 後の例外承認: なし。
- 決定記録: なし（A3 の後に設ける）。

### 2.8 他の行との境界と、後段から逆算した接続面（計画書 §5.1 の 1〜6）

S4-4b-2 の最小の筋書き（`common` と bootstrap の単位だけで Play を始め、要求で `u1` を取って登録して載せる）を本書の形に逆向きに当てた見込み。新しい実測はしていない。

1. **revision の一意の識別:** 索引の digest が単位の集合を一意に決め、各単位は manifest の digest で索引に載る（D-5）。後段の要求の時点の取得も、Play の始めに pin した索引の digest の中から単位を選べば、別の build の同じ名前の単位を混ぜない。成り立つ見込み: あり。
2. **未取得の単位を登録せずに索引から選ぶ、状態の区別:** 索引の読み口（P2）と cache の読み口（P3）。取得の途中は取得の口の状態。後段が要るのは「この key はどの単位か」と「その単位は installed か」で、両方ある。成り立つ見込み: あり。
3. **足す順で要求の意味が変わらない、pin・lease・cache の寿命:** 1 つの key の表現は 1 つの単位にあり、root の key は単位の間で重ならないので、要求の答えは key の単位で決まり、登録した単位の集合と順に依らない（D-13、N8）。本スライスは key の単位が未登録なら失敗し、後段はそれを「その単位を取得して登録してから読む」に変えるだけで、答える entry は変わらない。root の entry の native の id の衝突は登録で拒む（D-14 の (i)）。同じ実体を要する物は持ち主の単位の root で、子は key で引く。子が直接参照した祖先の物の写しは、後から足した単位の新しい実体に寄りうる（S4-4b-0 の A2）が、値は同じで、実体の同一性は契約にしない（(c)）。単位は祖先と一緒に取る（D-7）ので、後段で子を足す時も祖先は登録済みである。lease は、登録した単位の read lease を gate の予約が持ち Play の終わりまで保持する（今の方式）。取得から登録までの間は本スライスでは検出だけで、後段は read lease の受け渡しで守る（D-7）。後段は、予約に単位を足す口（「時点」の禁止を単位に限って解く）をその A1 で持つ。成り立つ見込み: あり。
4. **上書きの意味:** 上書きの記録の 5 欄（base の contentSet・revision・target・manifest の digest・宣言の名前）は、revision を索引の revision、digest を索引の digest、宣言の名前を単位の root の宣言の名前（全単位で同じ）に読めば同じ形で照合できる。上書きの影（id による影）は base の全単位の entry に掛ける必要がある。上書きの計画の入力（`sourceFiles`・`sourceClosure`）は単位に散るので、索引か単位の manifest から和を作る必要がある。本書は D-10 で拒み、既存の目的 build 1 つと上書きの経路は変えない（N4）。成り立つ見込み: あり（形の変更は後段）。
5. **S4-4d の窓:** 本スライスは install を Play の前に終え、登録は今と同じ時点（最初の load の前の 1 回の口）で層の数が増えるだけで、Play の途中の登録・install の途中の reload の窓を作らない。起動の時の複数の登録は、今の base と上書きの 2 層と同じ種類の窓（初回 Scene の統合の間の reload）で、層の数が crash の起き方を変えるかは未確認。本スライスの Play の検証は Domain Reload 無効で、S4-4d の窓を通らない。S4-4d を本スライスの前提に戻さない。後段は Play の途中の登録で新しい窓を作るので、その A1 が評価し直す。
6. **BuildSystem の単独利用:** 単位の宣言・planner は Selection（Unity・SceneResourceMap を参照しない）、単位の build と publish は Content、索引と取得は Runtime の Distribution に置き、resolver を求めない（N6）。X6 が再開した時、public の build の入力（今は `BuildContentRequest` と internal の snapshot）に単位の宣言を同じ型（`BuildUnitLayout`）のまま載せ、読み口（生成物の root の検査）に単位の identity の形（D-8）と索引の読み口（P2）を含める。単位の規則を X6 で別に実装しない。

他の行との接し方:

- S4-3c-2（cache の保持と修理）: cache の読み口（D-7）は単位ごとの状態を足すが、known-good・掃除の入口は変えない。追い出しは単位ごと（D-6）。
- S4-3d-3・S5: pin の file と head は変えない。
- `BUILDSYSTEM_STANDALONE_ENTRY.md`（延期中）: 上の 6。

### 2.9 owner の裁定を待つ項目と、決定済みの項目

- 未決事項（人間の価値判断が要る物）: なし。
- 担当が決めた物: §2.2 の D-1〜D-12。program の割り当ての移し替え（D-9・D-10・D-11 を S4-4b-2 の入力へ）は、提供する機能・保証・優先順位を変えないので担当が決めた。

### 2.10 本文へ転記した実装制約

- 単位の identity は `<revision>.u.<unit>`、単位の名前は `.` を除く Segment の文字の 1〜48 字、`common` は Common の単位の予約名（D-4）。
- 単位の登録の順は単位の木の親 → 子、同じ深さは名前の ordinal 順。製品の口はこの順を固定し、順を変える test の口を作らない（D-9）。
- 単位の公開物は `<公開先>/<単位の identity>/`、索引は `<公開先>/<revision>/revision.json`、cache の索引の写しは `<cache root>/indexes/<contentSet>/<revision>.json`（D-5・D-6）。build の workspace は `work/<target>/<contentSet>/<unit>`（D-4）。
- `ContentTransportManifest` の DTO、`BuildContentRoot` の serialize の欄、install の receipt に欄を足さない（D-5・D-6・D-8）。
- 新しい asmdef・asmdef の参照を足さない（N6）。
- `Task.Delay` / `Thread.Sleep` をテストで使わない。新規・編集の `.cs` に `#nullable enable`。`record` を使わない。破棄されうる `UnityEngine.Object` は `== null`。
- Play の検証の round は製品の口（`ContentDirectorySession` の単位の口、`AssetManagement` の content の読み口）を通し、native の登録を直接呼ばない。

## 3. 責務マップ

| file（新規は ★） | 責務（一文） | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 現在行数 → 予想 |
|---|---|---|---|---|---|---|---|
| ★ `B/Selection/Units/BuildUnitLayout.cs` | 単位の宣言（単位の木、bootstrap、root → 単位、asset → 持ち主）を不変の値で持ち、形を検査する | 宣言の形の変更 | 呼び手（build の 1 回） | なし | public | 単体（Unity なし） | 0 → 140 |
| ★ `B/Selection/Units/BuildUnitPlanner.cs` | root と閉包と宣言から単位ごとの root・閉包・祖先・複製の表を出し、兄弟の asset と表現の分割を検査する（policy） | 検査の規則の変更 | 呼び手（build の 1 回） | Selection の値 | public の static な関数 1 つ（結果の型 `BuildUnitPlan` は public の読み取り専用） | 単体（Unity なし） | 0 → 200 |
| ★ `B/Materialization/SceneResourceUnitLayout.cs` | SceneResourceMap の graph・境界の node・単位の folder（明示か Scene の payload の folder）・host の root・Common の folder と asset の path から `BuildUnitLayout` を導き、folder の重なり・持ち主の無い host の asset・空の単位を拒む adapter（27 章の軸 B の読み） | 置き場の規約の読みの変更 | 呼び手（build の 1 回） | Materialization・Selection（今の参照の中） | public | fake の gateway の単体 | 0 → 180 |
| `B/Content/BuildContentReport.cs` | request・result・preflight と outcome の記録 | 単位の request の引数、result の単位の一覧、preflight の `units` 節 | 変えない | 変えない | `BuildContentRequest` の任意の引数と `BuildContentResult.Units`（public の読み取り専用） | 既存の単体 | 415 → 500 |
| `B/Content/BuildContentCoordinator.cs` | 1 つの request の build の orchestration | 単位の宣言があれば単位の build へ委ねる分岐 1 つ | 変えない | 変えない | 変えない | 既存＋単位の fake adapter | 271 → 290 |
| ★ `B/Content/BuildContentUnits.cs` | 単位ごとの workspace・identity・adapter の呼び出し・公開と、失敗時の全体の巻き戻し（orchestration） | 単位の build の手順の変更 | coordinator の 1 回の build | Content・Selection | internal | fake adapter の単体 | 0 → 220 |
| `B/Content/UnityContentDirectoryAdapter.cs` | Unity の content build の I/O | 変更なし（単位の identity と単位の projection を今の引数で渡す） | 変えない | 変えない | internal | 既存 | 261 → 261 |
| `B/Content/ContentTransportPublisher.cs` | 1 つの build の transport の publish | 1 directory の manifest を作る核を単位でも使えるように内側の関数へ分ける | 変えない | 変えない | `PublishUnits`（public）を足す | 既存＋単位 | 227 → 260 |
| ★ `B/Content/ContentUnitPublisher.cs` | 単位の result から `<単位の identity>/` と `<revision>/revision.json` を staging で作り、単位を全て公開して読み直した後に索引を最後に公開する（commit point。publish の I/O） | 索引の形の変更 | publish の 1 回 | Content・Runtime の DTO | internal | 単体（一時 root） | 0 → 220 |
| `R/Distribution/ContentAcquisitionTypes.cs`、`ContentAcquisition.cs`、`ContentInstaller.cs`、`ContentTransportManifest.cs` の install の request | 1 つの対象の取得と install | 取得と install の request に「追い出しから守る key の集合」の任意の欄を足し、`MakeRoom` の保護へ渡す（D-7） | 変えない | 変えない | 任意の欄（public） | 既存＋保護 | 162 → 170、356 → 362、186 → 190、217 → 222 |
| ★ `R/Distribution/ContentRevisionIndex.cs` | 索引の DTO と読み口（上限・digest・型・版、木・bootstrap・表現・名前の検査）、key → 単位の照合、祖先の列の唯一の関数 `Ancestors`、観測の値 | 索引の形の変更 | 呼び手 | Distribution の既存の型、`ContentEntryTable` | public（読み口と結果） | 単体 | 0 → 300 |
| ★ `R/Distribution/ContentUnitAcquisition.cs` | 索引を取り、選んだ単位とその祖先を install する取得の口（orchestration） | 単位の取得の手順の変更 | 1 回の取得 | `IContentArtifactSource`・`ContentInstaller`・`ContentCacheStore` | public | fake 取得元の単体 | 0 → 220 |
| `R/Distribution/ContentCacheStore.cs` | cache の transaction | 索引に対する単位ごとの状態の読み、索引の写しの書き込みと、最後の単位とともに消すこと、保護の key の集合 | 変えない | 変えない | internal ＋ public の包み（`ContentUnitAcquisition` 側） | 単体 | 443 → 490 |
| ★ `R/Distribution/InstalledRevisionUnits.cs` | installed の単位の組を索引で検証した値（`VerifiedRevisionUnits`）と検証 | 単位の検証の規則 | 登録の予約の間 | `InstalledRevisionVerifier`・索引 | internal（`VerifiedRevisionUnits` は session の `VerifiedUnits` で読む） | 単体（一時 root） | 0 → 180 |
| `R/ContentDirectoryLayers.cs` | 層の列の native の登録・照合・解決・逆順の解除 | base を単位の列に広げ、層に役割を持たせる（D-9）、key の単位が未登録の時の失敗の理由（D-13）、native の登録の後の root の identity・root の entry と索引の一致・単位の root の native の id の衝突の検査（巻き戻し。D-14）、単位の identity の形の拒否（D-8）、上書きとの組の拒否 | session（Play の終わりまで） | 変えない | internal | fake native の単体 | 276 → 400 |
| `R/ContentDirectorySession.cs` | session の登録の口と load と終了 | 単位の登録の口 1 つ、`VerifiedUnits`、revision の `BuildIdentity` と session の cache の prefix、今の口での単位の identity の拒否 | 変えない | 変えない | internal | fake native の単体 | 501 → 560 |
| `R/ContentRevisionGate.cs` | 削除・登録の予約 | 変更なし（N 層の予約は既にある）。単位の identity で重複を見ることをテストで固定する | 変えない | 変えない | 変えない | 既存＋単位 | 303 → 303 |
| `Runtime/ContentResolution/Directory/RegisteredDirectoryRoute.cs` | 登録した directory の route | `VerifiedRevision` が null の今の分岐の理由に、単位の session を区別して出す（D-9） | 変えない | 変えない | 変えない | 単体 | 155 → 162 |
| ★ `Tests/Editor/Build/Units/*`（planner・build・publish・索引・取得・session の単体） | offline の受け入れ条件 | — | — | Tests.Editor の既存の参照 | — | — | 0 → 約 1,600 |
| ★ `Tests/Editor/ContentUnits/`（`[Explicit]` の build・取得・round の case と合成 fixture の asset） | Play の検証（§5） | — | 検証の run | 同上 ＋ 下の probe の asmdef | — | Unity の batch | 0 → 約 600（code） |
| ★ `Tests/ContentUnitProbes/`（test 専用の Runtime の asmdef `OneStarMaker.Tests.ContentUnitProbes` と `ProbeState`・probe の component） | fixture の Scene と asset が参照する script を Player の target の content build に載せる | fixture の型の変更 | 検証の run | なし（製品の asmdef を参照せず、製品からも参照されない。`OneStarMaker.Tests.Editor` が参照する） | — | Play の検証 | 0 → 約 60 |
| ★ `tools/s44b1-content-units.ps1` | Play の検証の driver（build・取得・R1・R2 の case を基盤の上で順に呼ぶ） | 検証の case の列の変更 | 検証の run | 基盤（`tools/Harness/`） | — | 基盤の offline test が driver の列を走査する（今の形） | 0 → 約 200 |

- **行数警報:** `ContentDirectoryLayers.cs` は 276 → 約 400（+45%）で、責務は「層の列」のまま（単位の列は層の列の base の部分の一般化で、独立した変更理由ではない）。分けない。分けると照合と解除の順の規則が 2 か所に分かれる。`ContentCacheStore.cs` は 443 → 約 490 で 500 の手前。状態の読みは transaction の内側の読みと同じ変更理由なので分けない（超えたら B は読みの部分だけを別の file の partial に分けてよい。B 適応）。`BuildContentReport.cs` は 415 → 約 500。request と result の型と記録が同居する既存の形のままで、単位の追加は欄の追加だけ。分けない。
- **test 専用の asmdef:** `OneStarMaker.Tests.Editor` は Editor だけの assembly で、Player の target の content build に載る script を持てない（A2 のアーキテクチャゲートの 1。S4-4b-0 も probe 専用の asmdef を別に作った）。fixture の型のための Runtime の asmdef を `Tests/` の下に 1 つ足す。製品の asmdef と依存の向きは変えない（AC-N6）。
- **フォルダの選び方:** 単位の宣言と planner を `B/Selection/Units/` に置く（Selection の asmdef、noEngineReferences）。選択と同じ Unity なしの policy で、新しい asmdef も参照も要らない。folder を分けるのはドメインの語（配布の単位）が選択と違うため。単位の build と publish は Content（Unity の I/O と publish の I/O の既存の置き場）、索引・取得・検証は Runtime の Distribution（Player も読む DTO と install の既存の置き場）、登録は Runtime の BuildContent の既存の層と session。

## 4. 実装計画

- 変更対象: §3 の表。加えて同じ変更で、program §8 の S4-4b-1 の行（HANDOFF 名、gate）と S4-4b-2 の行の入力（D-9・D-10・D-11 で移した項目）、§9.1 の利用者表の行、§10 の U11（K を 2 つ以上・後から足す）を直す（Phase A の A3 の commit で直す。Phase B では直さない）。
- 順序（各段の offline の受け入れ条件を通してから次へ）:
  1. 開始の時の `develop` に base を取り直す（凍結の後に `develop` が進んでいれば、責務マップの file の差を確かめる）。
  2. 単位の宣言と planner（AC-P1a・AC-N2a）。
  3. 単位の build（`BuildContentUnits`、report）と publish（AC-P1b・AC-P1c・AC-N4a）。
  4. 索引の読み口、cache の索引の写しと読み、追い出しの保護、単位の取得（AC-P2・AC-P3a〜c・AC-N4b）。
  5. 単位の検証と登録（層の列、session の口、今の口での単位の identity の拒否、route の理由）（AC-N3a・AC-N8a・AC-N8b・AC-N9・AC-P3d・AC-N5・AC-N7・AC-N6）。
  6. probe の asmdef、合成 fixture と `[Explicit]` の case、Play の検証の driver（AC-P4・AC-N2b・AC-P4c・AC-P5）。B の出口で動作確認の手順を 1 回通す。
- Phase B から Phase A へ差し戻す条件: §3 に無い状態・依存（asmdef を含む）・所有者・寿命・公開 API が要る。D-3 の検査の規則・D-1 の adapter の読みか D-5 の結び付きの形を変える必要がある。Unity の content build が `GetDependencies` の閉包の外の物を単位に集めて N2 が成り立たない（§2.7 の NO-GO と同じ）。`ContentTransportManifest` の DTO・root・receipt に欄を足す必要が出る。今の取得を pin で呼ぶ形（D-7）で単位を取れない。
- 対象外を維持する方法: `SampleGame/` の file、`AbstractApplicationInitializer.cs`、`ContentAcquisition.cs` の調停の規則（変えるのは request の保護の欄を install へ渡すことだけ）、`ContentOrigin*.cs`・`IndexedContentOrigin.cs`、`ContentPinFile.cs`、`PlayEntry*.cs`、`ContentResolution/` の route 以外の file、`Scripts/` の下の `*.asmdef` は変えない。範囲の条件は「Phase B の commit が変える file」で数える（program §8 の S2-3 の教訓）。

## 5. テストとレビュー計画

- 単体テスト: §2.4 の offline の受け入れ条件（AC-P1a〜c、AC-P2、AC-P3a〜c、AC-N2a、AC-N3a、AC-N4a・b、AC-N5、AC-N6 の型の部分、AC-N7）を `Tests/Editor/Build/Units/`（Editor の asmdef）と `Tests/BuildContent/Distribution/`（既存の置き場）に置く。planner・索引の読み・install・session は Unity の content build なしで閉じる（fake adapter・fake native・一時の cache root）。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.Editor.Build.Units`、`OneStarMaker.Tests.BuildContent`、`OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests`、`OneStarMaker.Tests.Editor.Build.ContentOverlaySessionTests`、`OneStarMaker.Tests.Editor.Build.BuildContentFullModeTests`、`OneStarMaker.Tests.Editor.Build.ContentPurposeIndexPublishTests`（C が根拠付きで変えてよい。受け入れ条件の追加ではない）。
- 判定必須テスト（GO 候補 head）: (1) 全 EditMode 回帰（`pwsh tools/run-tests.ps1`。合格は XML の failed 0 と root result `Passed`。`-nographics` の VFX テスト 25 件の Inconclusive は `step.json` の `failed` の原因として既知で、XML の root result で読む。program §8 の S0-a の教訓）。(2) Play の検証の `[Explicit]` の case（下の build・source の遮断・取得・R1・R2）。
- 全 EditMode 回帰の適用除外: なし。
- 統合・Unity テスト: Play の検証（下）。SampleGame の統合テストは変えない（N4 の回帰として全 EditMode に含まれる）。
- 操作・実行時・目視条件の検証経路:
  - 担当: 動作確認は B の出口（B の session が実行できる。別の環境は要らない）。判定 C は判定 C の担当か、判定 C 用に新しく開いた実行担当。
  - 環境・初期状態: 1 つの検証用 worktree（[Harness README](../../tools/Harness/README.md)「実機の検証の scenario」の基盤の (a) の操作: worktree の用意と事前確認、`run-tests.ps1` の起動と実行件数の検査、run ごとの外部 root、証拠の退避、停止規則）。Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、Enter Play Mode は Domain Reload 無効（`ProjectSettings/EditorSettings.asset` の今の値）、`-nographics` の batch。基盤は変えない（program §9.1 の S4-4a・S4-4b-0 の行と同じ構成）。driver は `tools/s44b1-content-units.ps1`（基盤の上の case の列。process の起動と終了・worktree の確認・証拠の退避を自分で書かない）で、各 case を `run-tests.ps1 -Filter '^<case の完全名>$' -ExpectedTotal 1` で呼び、run の外部 root（取得元の root と cache root A・B と record の置き場）を `-Environment` で渡す。build の出力先は検証用 worktree の中の `TestResults/bs3-fixture/`（coordinator の許可 root。`BuildContentCoordinator.cs:47-55`）。
  - 合成 fixture（`Tests/Editor/ContentUnits/Fixture/` の asset と SceneResourceMap、`Tests/ContentUnitProbes/` の script。固定 GUID。folder の木は 27 章の軸 B の形。texture は CPU で読める import の設定で、幅・高さ・pixel を固定値にする）: `Fixture/Common/ProbeState.asset`（状態を serialize しない field に持つ `ScriptableObject`）、`Fixture/Boot/Boot.unity`、`Fixture/Boot/TexCommon.png`（`SceneU1` と `SceneU2` の material が直接参照する。2 つの子が使うので LCA の `Boot` の folder）、`Fixture/Boot/Group/GroupData.asset`（`ProbeState` と同じ型の別の asset）、`Fixture/Boot/Group/U1/SceneU1.unity` と `TexU1.png`、`Fixture/Boot/U2/SceneU2.unity` と `TexU2.png`。`ProbeState` と `GroupData` はどの Scene も直接参照せず、`SceneU1` の probe の component が content の読み口で key で引く。SceneResourceMap の graph は `Boot` → {`Group` → `U1`, `U2`}。`Group` は Scene の payload を持たない論理 node で、`GroupData` を付随 asset に持つ。`ProbeState` は `Boot` の付随 asset、`TexU1`・`TexU2` は `U1`・`U2` の付随 asset。adapter の入力は境界の node {`Boot`, `Group`, `U1`, `U2`}、bootstrap の node `Boot`、host の root `Fixture/`、Common の folder `Fixture/Common`、`Group` の folder `Fixture/Boot/Group`（明示）。導かれる単位の木は `common` → `Boot` → {`Group` → `U1`, `U2`}、`ProbeState` は `common` の root、`GroupData` は `Group` の root（以下、単位の名前を `boot`・`group`・`u1`・`u2` と略す）。
  - 操作（`[Explicit]` の case、それぞれ別の Unity process。driver が順に呼ぶ）:
    1. build の case: 製品の adapter（`SceneResourceUnitLayout`）で fixture の SceneResourceMap から宣言を作り、製品の coordinator で Full の build をし、`PublishUnits` で run の外部 root の取得元へ publish する。索引の digest・単位の identity と manifest の digest・観測の値（AC-P5）を record に書く。
    2'. source の遮断: driver は build の case の後に、基盤の固定 patch の適用（S4-V の (a) の操作）で、検証用 worktree から fixture の payload の source（`Fixture/` の Scene・texture・`ProbeState`・`GroupData`・SceneResourceMap と、その `.meta`）を消す。probe の script と test は残す。R2 の後に基盤が復元する。R1・R2 の case は、最初に fixture の GUID が `AssetDatabase` で読めないこと（path が空）と file が無いことを record に書く。遮断が Unity の import の都合で成り立たない時は、B は条件を変えずに Phase A へ返す（source の在る条件での成立に読み替えない）。
    2. 取得の case: Local の取得元（照会と bytes の口を記録する test の包みで、照会した identity と開いた相対 path を record に書く）から、build の record の索引の digest を pin にして、cache root A に `ContentUnitAcquisition` で `u1` だけを選んで取る（祖先は自動で足される）。cache root B には全単位を取る（R2 の準備。root A と別の root）。両方の cache の読み口の答えと、root A の `installed/` の下の directory 名の一覧を、索引の digest と一緒に record に書く。
    3. round R1（cache root A）・R2（cache root B）: source の遮断の確認を書いた後、登録の直前の cache の `installed/` の単位の集合と各単位の receipt の manifest の digest と索引の digest を record に書き、test の中で Play に入り、単位の口で登録し、`AssetManagement` に install し、AC-P4 の (a)〜(e) の観測（Scene・asset の class と値、`ProbeState` の参照の同一性と書いた状態の読み、`TexCommon`・`TexU1`・`TexU2` の値（AC-N2c）、`u2` の要求の結果の値、`GroupData` の参照の同一性と書いた状態の読み、EnterPlayMode の後から ExitPlayMode の完了までの Unity の log の Error・Exception の件数、`AssetManagement.CloseContentDirectoryAsync` の後・ExitPlayMode の前の native の一覧の件数）を record に書いて Play を出る。
  - 観測と合否: 構造・値の検査だけ（画像は使わない）。合否は §2.4 の AC-P3a・AC-P4・AC-N2b・AC-P4c・AC-P5 と、下の照合の方式。
  - 保存する証拠と受け渡し: run ごとの外部 root の record（JSON）、`run-tests.ps1` の XML と Unity の log。判定 C は evidence bundle（Artifact Storage、[レビュー証拠](../../.agents/skills/osm-workflow/references/review-evidence.md#保存先とリモートへの配布)）で受け、C' の blind bundle に同じ生の record を入れる。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: 新しい操作経路は無い（S4-4a・S4-4b-0 と同じ `run-tests.ps1` の batch の `[Explicit]` と test の中の Play。batch の test の中で Play に入る前例は `BuildContentDirectoryIntegrationTests.cs:305`）。製品の単位の build・取得・登録を通すことは未実装の機能そのもので、疎通の対象ではない。test 専用の Runtime の asmdef の script が Player の target の content build に載ることは S4-4b-0 の前例（probe 専用の asmdef）と同じ形で、未確認。初回確認は Phase B の動作確認（B が build の case を 1 回通す）。載らなければ B は Phase A へ返す（fixture の型の置き場の変更は asmdef の変更なので）。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし（Player・R2・人間の観察を使わない）。
- 判定 C の照合 script の方式: **判定 C の offline 実行。** 判定 C の担当が、record（build・取得・R1・R2 の JSON）を読み、§2.4 の受け入れ条件と下の導出の規則で期待を導いて照合する script を自分で書き、record の複製に対して資格情報・通信の無い環境で実行する。合成の場合（下）を A3 で固定するので、凍結の直前（外部計画レビューの反映の後）に照合の試行を 1 回行う（phase-a.md）。
  - 導出の規則（人間が読む規則。期待値の file は作らない）: (0) build・取得・R1・R2 の record の索引の digest が全て同じで、R1・R2 の登録の直前の各単位の manifest の digest が build の record のその単位の digest と同じ。(1) root A の取得の照会した identity は `common`・`boot`・`group`・`u1` の単位の identity だけで、開いた相対 path は全て `<revision>/revision.json` かその 4 つの `<単位の identity>/` の下。(2) R1 の登録の直前の cache root A の `installed/` の単位の名前の集合は `{common, boot, group, u1}`、読み口の答えは「一部」。R2 の cache root B は全 5 単位で「全体」。(3) R1・R2 の (a) の値は fixture の固定値（Scene の probe の値と texture の幅・高さ）と等しい。(4) R1・R2 の (b) は `ProbeState` と `GroupData` のそれぞれで「同じ実体」かつ「書いた値を読めた」。(5) R1 の `u2` の要求は `EntryMissing`、R2 は成功。(6) R1・R2 とも Error・Exception 0、close の後・ExitPlayMode の前の一覧 0。(7) 索引の単位の bytes は record の単位の `content/` の file の size の和、複製の表の `TexCommon` の GUID の単位の数は 2、bootstrap の閉包の大きさは `boot` と `common` の bytes の和。(8) 必要な record の file（build・取得・R1・R2）が全て在る。(9) R1 と R2 の `SceneU1` の `TexCommon`、R2 の `SceneU2` の `TexCommon` の幅・高さ・pixel の hash が全て fixture の固定値と等しく、R2 の `TexU1`・`TexU2` を key で引いた値はそれぞれの固定値。(10) R1・R2 の source の遮断の記録で、fixture の GUID が読めず file が無い。**値の出所:** 「fixture の固定値」は、判定 C の担当が fixture の source（Scene の probe の値、texture の import の設定と pixel）から導いて照合 script の側に持つ定数で、build・取得・R1・R2 の record の値から取らない（record から取ると、同じ誤った値が GO に落ちる）。(2) の installed の集合は R1・R2 の record の登録の直前の値、読み口の答え（「一部」「全体」）は取得の record の値で見る（§5.4 の照合の試行の読みの確定）。
  - 合成の場合（照合の試行に使う。A3 で固定する）: C-1 全て期待どおりの record（GO）。C-2 root A の照会か open に `u2` の単位の identity が 1 つある（NO-GO、AC-P3a）。C-3 R1 の (b) の `ProbeState` の参照の同一性が偽（NO-GO、AC-N2b）。C-4 R1 の `u2` の要求が成功（NO-GO、AC-P4 の (c)）。C-5 R2 の `u2` の要求が `EntryMissing`（R2 は対照なので NO-GO、AC-P4c）。C-6 複製の表の `TexCommon` の単位の数が 1（NO-GO、AC-P5）。C-7 R1 の (d) の Error が 1（NO-GO）。C-8 R1 の close の後・ExitPlayMode の前の一覧が 1（NO-GO、AC-P4 の (e)）。C-9 R1 の登録の直前の cache root A に `u2` がある（NO-GO、N1 の (iv)）。C-10 R2 の record の file が無い（NO-GO、必須の証拠の欠落）。C-11 R2 の `SceneU2` の `TexCommon` の pixel の hash が固定値と違う（NO-GO、AC-N2c）。C-12 R2 の `TexU1` を key で引いた値が `TexU2` の固定値（NO-GO、AC-N2c）。C-13 R1 の登録の直前の cache root A に祖先の `group` が無い（NO-GO、AC-P3a・AC-P4）。C-14 R2 の record の索引の digest が build の record と違う（NO-GO、(0)）。C-15 R1 と R2 の `TexCommon` の hash が違う（NO-GO、AC-N2c）。C-16 R1 と R2 の `TexCommon` の hash は同じだが、固定値と違う（NO-GO、AC-N2c。同じ誤った値を GO にしない）。C-17 R1 の source の遮断の記録で fixture の GUID が読める（NO-GO、(10)）。
- 機械検査: `pwsh tools/contract-audit.ps1`（path の予算の検査 9 を含む）、`pwsh tools/docs-audit.ps1`。
- A0/A1 主担当・モデル・ベンダー: Phase A の主担当（Anthropic の session）。
- C' 用に予約した担当・モデル・ベンダー: OpenAI（Codex CLI）。Phase A では使っていない（A2 は全て Anthropic）。C' の時点で使えなければ、Phase A〜C に関与していない Anthropic の新しい session とし `独立性制約あり` と記録する（2026-12-05 以降、xAI の経路は使えない）。
- 独立性の強化条件を満たせない場合の理由: A2 は全て Anthropic の別の担当（主担当の起草と同じ model の、会話を共有しない担当）で行う。xAI は 2026-12-05 以降使えず、OpenAI は C' に予約するので、Phase A の A2 の独立性は「同じ系列の別の担当」に留まる（`独立性制約あり`）。

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビュー（2026-12-04。3 件とも Anthropic の、起草と会話を共有しない別の担当。起草と同じ model なので `独立性制約あり`。互いの指摘は渡していない）:
  - **目的レビュー:** 入力は A1 終了時点の §1 の目的・利用者の 2 欄の原文だけ（sha256 `5366917bc786a1f4ba27c626b9fbb73340510127e6596fdd5da1edfe98eaba9c`）。問いは「何を保証すべきか」「何を作らないべきか」の 2 つ。
  - **アーキテクチャゲート:** 入力は固定 base `dcdc72e48b9fb1e4d9b772238b32da47705e6170` の clean な detached checkout と、本書の固定 copy（sha256 `e4a831756c1ce89907a5a2a3d8a9172bba7033eb23f6a1ff8a947914d3a72698`）。指摘 15 件（major 6、minor 9）。
  - **A0 だけからの代替構成（high risk）:** 入力は同じ固定 base と、本書の §1 から A0 の欄だけを抜き出した copy（UC の表と A1 の結論の列を除いた物。sha256 `000b2bc41296db8b231b175f0c822462497328bfb95e40010df3d45400e98b0a`）。初稿は読ませていない。
- A3 統合担当: Phase A の主担当。採否:

| 出所・# | 指摘（要約） | 採否 | 反映 |
|---|---|---|---|
| 目的 1 | 選んだ単位の範囲の要求は解決でき、取っていない単位への参照は要求の前に理由を示して失敗する | 一部採用 | 単位の directory の中の直接参照は Unity が単位に集めるので閉じる。key で引く参照は静的に分からず、取っていない単位の key の要求は要求の時点に `EntryMissing` で成功しない（AC-P4 の (c)）。「要求の前」と「どの単位に在るか」の診断は、索引で key から単位を引く要求時解決の仕事で S4-4b-2（§2.6）。本スライスは P2 で索引から単位を引ける所まで |
| 目的 2〜6 | 同じ実体を要する物は 1 つ、矛盾は build の前に原因つきで拒む、単位ごとの検証と別 revision の混在の拒否、分けない宣言は今と同じ、(c) が単独で使える | 採用（初稿に在る） | N2・D-3、N3・D-5、N4、N6 |
| 目的（作らない） | 物理配置の手指定、矛盾の自動修正、(b) 向けの単位の自動選択と実行中の取得、差分配布、分けない利用者への新しい入力、BuildSystem から resolver への依存 | 採用（初稿に在る） | D-1〜D-3（配置は導く・拒む）、D-9（実行中の取得は S4-4b-2）、§1 の対象外、N4・N6。K を自動で足す（D-7）のは不変条件を保つための規則で、利用者の範囲を選ぶ policy ではない |
| ゲート 1 | probe の型を Editor だけの test の asmdef に置くと、Player の target の content build に載らない | 採用 | test 専用の Runtime の asmdef を §3 に足し、AC-N6 を「製品の asmdef の差分 0」に直した。載るかは未確認として Phase B の動作確認で初回確認（§5） |
| ゲート 2 | internal の planner を Content から呼べない（Selection の IVT は本番の assembly に開かない） | 採用 | D-2 で planner を public の static な関数にした（IVT は足さない） |
| ゲート 3 | 取得の途中に後の単位の install の追い出しが先に入れた単位を消し、取得が成功を返す | 採用 | D-7 に保護の key の集合と読み直し、N7 の (iv)、AC-P3c の予算の場合 |
| ゲート 4 | K の root の閉包が別の単位の共有の意図を集め、N2 が破れる | 採用 | D-3 の数え方に K の閉包を含め、N2 の (v)、AC-N2a に場合を足した |
| ゲート 5 | root の記録の検査は native の登録の後にしかできない | 採用 | D-8 を identity の形の予約（登録の前に拒む）に変え、root の検査は登録の後の巻き戻しとして AC-N3a の (iii) に分けた |
| ゲート 6 | 複数の process の検証の driver が責務マップに無い | 採用 | §3 に `tools/s44b1-content-units.ps1`、§5 に `-Filter '^…$' -ExpectedTotal 1`・`-Environment`・出力先 |
| ゲート 7 | 単位の manifest の `index`・`sourceFiles`・`sourceClosure` の範囲が未定 | 採用 | D-5・AC-P1c で単位の範囲に絞る |
| ゲート 8 | root に serialize の欄を足すと宣言の無い build の root の bytes も変わり、N4 と食い違う | 採用 | D-8 で root の欄をやめ、N4 を欄の集合と値で書き直した |
| ゲート 9 | AC-N7 の例が矛盾する | 採用 | 「保留の記録が無いまま登録が残る」を不合格にした |
| ゲート 10 | AC-P4 (d) の窓が曖昧 | 採用 | 「EnterPlayMode の後から ExitPlayMode の完了まで」 |
| ゲート 11 | AC-P1b の失敗時の境界 | 採用 | 合格例・不合格例を足した |
| ゲート 12 | 判定 C の合成の場合が足りない | 採用 | C-7〜C-10 を足した |
| ゲート 13 | 単位の session の `VerifiedRevision` が未定 | 採用 | D-9 で null、組は `VerifiedUnits` |
| ゲート 14 | receipt の索引の digest で単位が固まる | 採用（形を変えて） | 代替構成の配置の採用で receipt に索引を入れなくなり、経路が消えた。索引の bytes が同じ build の結果で決まることは AC-P1c に残した |
| ゲート 15 | R3 の順を変える test の口が責務マップに無い | 採用（R3 を外す） | 製品の口に順の test の口を足さず、R3 を offline の層の並べ替えの検査に置き換えた（外部計画レビュー 1 巡目の 1 で AC-N8a の (v) に統合） |
| 代替 1 | 宣言は Selection、単位をまたぐ key の重なりを拒む、配置の違反は経路つきで拒む | 採用（初稿と同じ。key の重なりを AC-P2・AC-N3a に明記） | — |
| 代替 2 | 単位の identity `<revision>.u.<unit>`、索引の digest と manifest の digest で結ぶ | 採用（初稿と同じ） | — |
| 代替 2 | root schema を上げて revision・単位・計画の digest を root に持たせる | 不採用 | ゲート 8 のとおり宣言の無い build の bytes を変える。索引の manifest の digest が生成 root の bytes も覆うので、root の欄は結び付きに要らない（D-5・D-8） |
| 代替 3 | 単位を公開先の直下 `<単位の identity>/` に置き、今の取得を pin で単位ごとに呼ぶ。install は無改変、一部の状態は導く | 採用 | D-5・D-6・D-7 を書き直した（初稿は `<revision>/units/<unit>/` と専用の取得で、索引を単位の directory に写していた）。後段が取得元・規則・LAN をそのまま使える |
| 代替 3 | head が索引を指す（head の版を上げる） | 不採用（後続へ） | head と pin の file から単位の revision を見つけるのは Play の入口の縦断で S4-4b-2（D-9） |
| 代替 4 | `RegisteredDirectoryRoute` の由来を単位の集合に変える | 不採用（後続へ） | 要求時解決を単位の session に配線しない（D-9）。route を作らない今の分岐で、理由を区別して出す |
| 代替 5 | 配置の導出を Materialization に置く | 不採用 | planner の入力は GUID の集合の値で、Unity の型を要らない。Selection（noEngineReferences）の方が Unity なしの単体テストの境界と一致する（D-2） |
| 代替 5 | workspace を単位ごとに分ける | 採用 | D-4・§2.10 |
| 代替 7 | 単位に分けた base の上書きを別のスライスに分ける | 不採用（初稿の D-10 で拒み、S4-4b-2 へ） | 本スライスは上書きを単位の base に重ねない。分ける対象の作業が本スライスに無い |
| 代替 8 | 単位の間で id が同じで bytes の違う shader の file を並べた時の描画（`-nographics` では見えない） | 後続へ | §2.6（S4-4b-2 の A1 が SampleGame の縦断で描画を見るかを決める） |
| 代替 8 | load の前の登録でも複製した状態は経路ごとに分かれる | 採用（初稿に在る） | N2 を load の前の登録でも必須にしている。AC-N2a は Unity なし |
| 代替 8 | path の長さと 3 層での S4-4d の窓 | 一部採用 | identity の長さは D-4（80 字以内）。cache の path は repo の外で `tools/path-budget.json` の対象外。S4-4d は §2.8 の 5（窓の種類は増えない、層の数の影響は未確認） |

- A2 の観点の再レビューの要否: D-5〜D-8 の書き直しはアーキテクチャゲートと代替構成の指摘の取り込みで、責務の置き場（新しい asmdef は test 専用の 1 つ）を変えた。外部計画レビューで同じ観点を見てもらうので、A2 の再レビューは行わない。外部計画レビューの指摘で設計を変える時は、影響する観点の再レビューの要否をその採否に書く。
- 目的・利用者の 2 欄は変えていない（目的レビューのやり直しは要らない）。
- 照合の試行（phase-a.md）は、外部計画レビューの反映の後、凍結の直前に行った（§5.4）。

### 5.2 外部計画レビューの採否

- **1 巡目（2026-12-04、owner が PR #238 にコメント、対象 head `f9427f09`）。** 結論は「基本構成とスライス境界は支持。下記の契約を明確にしてから A3 凍結を推奨」。#237 の外部計画レビュー再確認（2026-12-03、PR #237 のコメント）の「単位を足す順で要求の意味が変わらない」の読み（登録済みの集合で key が重ならないことではなく、未取得の単位を含む同じ revision の論理的な解決の結果の契約）も同じ巡で閉じた。指摘 6 件を全て採用した。どれも目的・利用者・優先順・公開契約を変えず、owner に返す判断は増えない。

| # | 指摘（要約） | 採否 | 反映 |
|---|---|---|---|
| 1 [高] | 未取得の単位を含む論理的な解決と表現の fallback を同じ規則にする。exact が未取得・`Full` が登録済みの場合に登録済みの `Full` を返さない。索引と root の entry の意味の一致を検査する | 採用 | D-13（索引で論理的な entry を決め、未登録なら `EntryMissing`）、D-1（宣言の粒度は root、表現を別の単位に置いてよい）、D-5（publish の一致の検査）、N8、AC-P2・AC-N8a・AC-N8b、§2.8 の 3。初稿の AC-N3b（登録済みの層の並べ替え）は AC-N8a の (v) に統合した |
| 2 [高] | 共有の意図と配置の宣言の矛盾（共有の root の割り当て、共有の root どうしの参照、列挙の順）と GUID の alias | 採用 | D-1（共有の root は割り当ての対象外、割り当てたら issue）、D-3（GUID に掛け、連結成分と単位の集合の和で入力の順に依らず決め、拒否の条件を 3 つの場合に限る）、N2 の (vi)、AC-N2a の (ii)(iv)〜(viii) |
| 3 [高] | native の id と論理的な key の一意を区別し、複製の保証を値の同等に限る | 採用 | D-14（root の entry の native の id の衝突は登録で拒む、root でない複製は値の同等だけを本スライスの範囲で保証）、N8 の (iii)、AC-N8b の (ii)、AC-N2c（R2 で複製の値と root の取り違えの無さを製品の経路で見る）、判定 C の C-11・C-12。順を変える製品の API は作らない |
| 4 [高] | 取得の組の保護を実際の寿命へつなぐ（自分の追い出しと他の操作の区別、取得から登録までの欠け、登録の失敗の後の解放） | 採用 | D-7（保護は 1 回の取得の間の自分の追い出しだけ、他の操作は予約の中の再検証で fail-closed、登録の後は今の gate の lease、取得から登録までの受け渡しは後段の A1 が read lease で設計できる見込み）、AC-P3d |
| 5 [中] | revision の公開の完了の境界と、cache の索引の写しの有限の保持 | 採用 | D-5（索引の公開を commit point にし、やり直しの再利用と不一致の失敗）、D-6（写しを使用量に数え、最後の単位とともに消す）、AC-P1d・AC-P3e |
| 6 [中] | session と単位の identity を混ぜない（`BuildIdentity`・cache の prefix・上書きの判定が先頭の層と層の数に依る） | 採用 | D-9（層の役割を明示、`BuildIdentity` は revision、prefix は revision と索引の digest、単位に分けない session の値は今と同じ）、N4 の (vi)、AC-N9 |
| 総括 | Domain Reload 無効での検証を成立の範囲として明記する | 採用 | §2.7 の「成立の範囲」 |

- 影響する A2 観点の再レビューの要否: 変えたのは配置の規則（D-3）、解決の規則（D-13）、寿命の範囲（D-7）、identity（D-9）で、どれも外部計画レビューのアーキテクチャの指摘をそのまま契約にした物である。新しい状態・所有者・asmdef・公開の型は足していない（索引の読み口の解決の関数は既存の public の型の member）。A2 のアーキテクチャゲートを再び起こさず、owner が「#238 の具体的な配置・索引・寿命の契約に別途レビューを付ける」とした次の外部計画レビューで同じ観点を見てもらう。目的・利用者の 2 欄は変えていない（目的レビューのやり直しは要らない）。
- **2 巡目・3 巡目・3 巡目の訂正・Phase C の判定可能性の再確認（2026-12-03 の 17:06Z・17:12Z・17:24Z・17:29Z、owner が PR #238 にコメント、対象 head `75604487`。Phase A の revision 3 に反映）。** どれも owner の裁定・再分割を求めていない。2 巡目の総括は「採否と照合の試行を済ませれば、追加の外部レビューを機械的に必須にせず凍結して Phase B に進めてよい（構造・依存・寿命の新たな変更が出た場合を除く）」。

| 出所・# | 指摘（要約） | 採否 | 反映 |
|---|---|---|---|
| 2 巡目 1 | 別の枝の単位の folder が同じか入れ子なら拒む。folder の境界の単位で比べる。Common の扱い、合成 root の `common` への fallback の範囲を限る | 採用（「規約外の置き場は検査の外と明記」の部分だけは訂正の B を採って不採用） | D-1 の (ii)（segment の比較、祖先の関係の時だけ入れ子、Common の folder は重ならない）、(iv)（fallback は合成 root だけ）、N2 の (vi)、AC-N2a の (iv) |
| 2 巡目 2 | 索引を単位の木の正本にする（親の欄を digest に、読む時に木・bootstrap・表現・大文字小文字を検証、祖先は取得と登録で同じ規則、空の単位を決める、D-5 の旧 K を置き換える） | 採用 | D-5（親の欄、読みの検査、唯一の `Ancestors`）、D-4（大文字小文字）、D-1 の (v)（空の単位は issue）、D-7、AC-P2 |
| 2 巡目 申し送り | publisher の検証の再利用、索引だけ残る場合、§1 の目的の読み方の文言、N2 の範囲 | 採用（凍結を止めない） | §2.6、D-6（単位が 1 つも入らない取得は写しを残さない）、§1 の自己点検の文、N2 の見出し（既知の閉包） |
| 3 巡目 1・2 | folder を機械の入力から外し SceneGraph だけで決める、代わりの検査 | 対象外（訂正で reviewer が撤回） | revision 2 の方針（D-0、置き場から持ち主を読む）を保つ。集計（payload の無い node 8、`Seasons/Materials/` 432 件、`LightingData` の兄弟への参照 6 件、`HpGauge` と `ConfirmDialog` の folder）は D-11 の後段への入力に書いた |
| 3 巡目 3 | 単位ごとの build の所要を観測に足す、「共有は親へ上げる」が配布では共有にならないことを harvest で添える | 採用（凍結を止めない） | D-12・D-5 の索引の欄、§2.6 |
| 訂正 A | 単位の folder を Scene の payload 以外からも決める。Scene を持たない node を境界にした AC を 1 つ | 採用 | D-1 の (ii)（境界の node ごとの folder の明示）、AC-P1a、fixture の `group` |
| 訂正 B | host の root の下で持ち主の無い asset は理由つきの issue、「持ち主なし」は host の root の外に限る | 採用（2 巡目 1 の「規約外は検査の外」と逆向き。再確認のレビューも B を支持） | D-1 の (iii) の `UnownedHostAsset`、用語、N2 の (vii)、AC-N2a の (iv) |
| 再確認 1 | Phase C が答える 5 点（境界と所有の反映、祖先の自動の決定と他を取らない、配布物だけで製品の口で使える、key の共有と写しの値・root の取り違えの無さ、正しい順の解放と終了）に固定する | 採用 | P3・P4 の文、§2.7 の判定の範囲は変えない |
| 再確認 2 | fixture に Scene を持たず付随 asset を持つ論理 node `group` を `boot` と `u1` の間に入れ、R1 は `u1` だけを選ぶ | 採用 | §5 の fixture、取得の case、AC-P3a・AC-P3c・AC-P4・AC-N8a・AC-N7・AC-P3d |
| 再確認 3 | payload の source が読めない状態で R1・R2、record を索引と単位の digest に結ぶ、登録の直前の cache の物理的な単位の集合を記録 | 採用 | §5 の操作 2'（固定 patch で source を消し、R1・R2 が読めないことを記録。成り立たなければ Phase A へ返す）と 3、導出の規則 (0)(2)(10) |
| 再確認 4 | R1 と R2 の `TexCommon` の hash の一致と固定値、製品の close の後・ExitPlayMode の前に登録 0、合成の場合に `group` の欠けと digest・`TexCommon` の食い違い、§5 の round と AC の列挙を揃える | 採用 | AC-N2c、AC-P4 の (e) と例、導出の規則 (6)(9)、C-13〜C-17、判定必須の列挙（R3 を外した） |

- 影響する A2 観点の再レビューの要否（revision 3）: 変えたのは adapter の入力と規則（folder の明示、segment の比較、host の root、空の単位）、索引の欄と読みの検査、検証の手順（fixture・source の遮断・close）である。新しい状態・所有者・寿命・asmdef・公開の型は無く（adapter と索引の読み口は revision 2 の責務マップの同じ file の中の規則の追加）、構造・依存・寿命の新しい変更に当たらない。2 巡目の総括の条件に当たらないので、A2 の再レビューも追加の外部レビューも機械的には行わない。目的・利用者の 2 欄は変えていない。
- 照合の試行: §5.4。
- **最終確認（2026-12-03T17:54Z、owner が PR #238 にコメント、対象 head `20103978`）。** 結論は A3 凍結の推奨で、修正の要求・阻害の指摘は無い。採る指摘は無く、本書の条件は変えない。空の単位の拒否（`EmptyUnit`）はそのまま受け入れられた。A2 の再レビュー・追加の外部レビュー・owner の裁定・再分割はいずれも要らないとした。Phase B・C は停止規則を失敗の時にだけ適用し、LightingData 等は後続の入力のまま（§2.6）とした。どれも凍結済みの条件を変えないので、そのまま凍結した（§0 の A3 凍結記録）。

### 5.3 Phase A の revision 2（2026-12-04、owner との協議）

- **経緯:** 外部計画レビュー 1 巡目の反映（commit `2e40356e`）の後、owner と「エッジケースを考えるのはよいが、Content Directory の制約で全ては防げない。現実的にでき、作業者も多少の苦労で済み、誤った操作は解消できる落としどころにする」と協議した。owner の決定（2026-12-04、会話で承認「よいです」）: OSM では Scene 固有で使う asset は Scene 名以下の folder へ、共有は共有の folder 以下へ置く制約を前提にしてよい。作業者は何が共有かを知っている。規約の正本は [27 章](../../unity/Assets/Docs/Architecture/27-folder-structure.md) §3〜§5（軸 B）。
- **変えた物:**

| 項目 | revision 1（`2e40356e`） | revision 2 | 理由 |
|---|---|---|---|
| 共有の意図 | host が宣言の欄で同じ実体を要する root を挙げる | 置き場（folder）で決まる。宣言の欄は無い。同じ実体を要する物は祖先の単位の folder に置いて key で引く（作業者への規則はこの 1 つ） | owner 決定（D-0）。作業者の追加の宣言を無くす |
| 単位の形 | host が root を単位に割り当て、共有の単位 K を閉包から導く（K 1 つと残り） | SceneGraph の木（境界に選んだ node）。親の単位が子たちの共有の物を持ち、`common` が一番上 | 27 章の LCA の規約と単位の木が一致する |
| 配置の導出 | 連結成分と参照する単位の集合の和で K か 1 つの単位を導く（D-3） | 導かない。持ち主は置き場から読み、検査は「兄弟の asset を閉包に入れない」（直し方は LCA の folder へ移す） | 規約から持ち主が決まるので、導出は要らない。検査は 27 章 §5 の違反の機械検査になる |
| folder を読む所 | （無し） | SceneResourceMap 側の adapter（`OneStarMaker.Build.Materialization`）。core の planner は単位の木と持ち主の値だけを受ける | program §5.3「core は host の folder の構成を知らない」と I7 を保つ |
| 祖先・Common の直接参照 | （K は key で引く前提） | 許す。子の単位に写り、値は同じ・実体は別（保証しない側） | Content Directory は build をまたいで参照を共有できない（program §5.3）。受け入れて key の規則で同一性を保つ |
| 取得で足す単位 | K を常に足す | 選んだ単位の祖先を全て足す | 子は祖先から key で引く |
| 登録の順 | 共有 → bootstrap → 名前の順 | 単位の木の親 → 子、同じ深さは名前の順 | 単位の木に揃える |
| 表現と fallback | 索引全体で exact → `Full` を決め、単位をまたぐ fallback を扱う（D-13・N8・AC-N8a） | 1 つの key の表現を 1 つの単位に置く規則（違反は build の前の issue）で、fallback を単位の中に閉じる。N8・AC-N8a を小さくした | 同じ契約（未取得を含む revision の論理的な答えが変わらない）を、規則 1 つで満たす |
| 守る物の書き方 | エッジケースごとに受け入れ条件 | (a) 機械が防ぐ、(b) 検出して直せる（直す操作は索引の digest で組を取り直す）、(c) 保証しない、の 3 段。受け入れ条件は (a)(b) だけ | owner との落としどころ |

- **revision 1 の採否のうち変わった物:** §5.1 の A2 のゲート 4（K の閉包）と §5.2 の外部 1 巡目の 2（共有の root の割り当てと連結成分）は、K と連結成分を外したので対象が無くなった（採用の記録は経緯として残す）。外部 1 巡目の 1（論理的な解決）は D-13 の規則を「表現を 1 つの単位に置く」に替えて同じ契約を満たす。外部 1 巡目の 3〜6 の反映（D-14・D-7・D-5・D-6・D-9）は変えていない（D-7 の「K を足す」を「祖先を足す」に替えた）。
- **目的・利用者:** 2 欄の文言は変えていない。目的の「host が宣言する論理的な分け方と同じ実体を要する物」は、境界の node と置き場（27 章の軸 B）で宣言されると読む。利用者 (a) の「共有の意図を宣言する」も置き場で示すと読む。文言を変えないので、目的レビューのやり直しは要らない。
- **A2 観点の再レビューの要否:** 単位の形・検査の規則・folder を読む責務の置き場（Materialization の adapter を足した。asmdef の参照は今の範囲）を変えたので、アーキテクチャゲートの観点に影響する。ただし変更は owner が決めた前提から導いた単純化で、状態・寿命・登録の契約（D-5〜D-9・D-14）は revision 1 のままである。A2 のアーキテクチャゲートを起こし直さず、owner が予告した外部計画レビュー（配置・索引・寿命の契約）でこの revision を見てもらう。そのレビューで設計を変える時は、その採否に再レビューの要否を書く。
- **照合の試行:** revision 3 の §5.4 で行った。

### 5.4 照合の試行（phase-a.md。凍結の直前）

- **担当と入力:** 起草・統合をしていない新しい subagent（主担当と同じ model。`独立性制約あり`）。C' 用に予約した担当は使っていない。入力は revision 3 の HANDOFF の固定 copy（sha256 `fe8b64aa2cb314de4b929fe69783ec3e3562c805e3a77bd64ef72a3428405ca9`。commit 前の作業ツリーの写しで、照合の試行の後に下の 1 文だけを直した）から抜き出した §2.4、§2.7 の GO・NO-GO の定義と成立の範囲、§5 の検証経路と照合の方式の段落と導出の規則、合成の場合の条件だけ（答えの括弧を除いた。抜き出しの sha256 `cef2039a39cd8e4ae89d1f9603521641d4563b007214d710b86f012dc9b853df`）。レビューの記録・会話・他の file は渡していない。
- **盲検:** 合成の場合の答えは除いた。ただし C-1 の条件の文（「全て期待どおりの record」）は答えを含む。§2.4 と §2.7 の一般の規則（「同じ誤った値を GO にしない」等）は残した。
- **実行環境:** scratchpad の中で `python -I`、資格情報・通信なし。
- **比較の正本（主担当が試行の前に固定した期待）:** C-1 は GO、C-2〜C-17 は NO-GO（§5 の合成の場合の括弧の答え）。
- **結果:** 一致 17、不一致 0、未実施 0（試行した版の結果で、凍結版の検証ではない）。試行の担当の script は C-1 を GO、他を全て NO-GO と出した。
- **答えを変えうる読みと採否:**
  - C-16: 「fixture の固定値」を build や R1 の record から取る読みでは GO に落ちる。→ 採用して本文を直した（導出の規則の (10) の後の「値の出所」）。直した後も、C-16 の期待（NO-GO）と本文は整合し、期待の文言は変えていない。
  - C-12: (a) の観測と AC-N2c の `TexU1` の観測を 1 つの欄とみるかで、違反の規則が (3)(9) か (9) だけかに分かれる。答え（NO-GO）は変わらないので本文は直さない。
  - C-13: (0) を全単位の digest の在ることと読むかで違反の規則が増える。答えは変わらない。`group` が無ければ実際の登録は AC-N7 で失敗するので、この case は現実には出ない合成である。
  - その他（答えを変えない読み）: (1) は 4 つの部分集合の照会を合格とする、(2) の installed と読み口の値の出所（本文に「値の出所」として確定した）、R2 の record が無い時に他の規則を未評価にする、(7) の「祖先」を単位の木から導く。
- **捨てた物:** 試行の script・合成の record・固定値の定数は scratchpad に置いたまま、git にも Phase A snapshot にも入れない（判定 C は凍結版から書き直す）。record の欄の名前は試行の担当が決めた物で、凍結しない（B が record を作り、判定 C がそれに合わせて script を書く）。
- **A2 観点の再レビューの要否:** 本文の直しは導出の規則の値の出所の 1 文で、受け入れ条件と構造を変えないので要らない。

## 6. Phase B 実装結果

- 実装: §3 の file を §4 の順で実装した（base の取り直しは不要だった。開始の時の `develop` は `4917bd9c` で、branch の祖先）。製品の `Scripts/` の下の `*.asmdef` は変えていない。commit は `6a92d506`（製品と単体テスト）、`c4b0e163`（probe・fixture・case・driver）、`e2b21b98`（動作確認の 1 回目で見つけた fixture の直し）、`93c2ad1b`（単位の workspace の置き場の直し）。
  - 単位の宣言と planner（`Scripts/Editor/Build/Selection/Units/`）: `BuildUnitLayout`（単位の木・bootstrap・root の単位・asset の持ち主）、`BuildUnitIssue`、`BuildUnitPlanner`（祖先の列・閉包・複製の表。兄弟の asset は `SiblingAssetInClosure` で直し方の LCA の単位を付けて拒む。表現の分割・root の重複・持ち主の無い root・root の無い単位も拒む）。adapter は `Scripts/Editor/Build/Materialization/SceneResourceUnitLayout.cs`（folder を segment で大小文字を区別せずに比べ、D-1 の (i)〜(iv) と拒否の issue を返す）。
  - build と publish: `BuildContentUnits.cs`（単位ごとの identity `<revision>.u.<unit>`・workspace `work/<target>.units/<contentSet>/<unit>`・公開。失敗の時は公開済みの単位を消し、消せなかった物を `UnitContentLeftBehind` で outcome に残す）、`ContentUnitPublisher.cs`（全ての単位を公開してから索引 `revision.json` を最後に公開する。やり直しは digest の同じ単位を再利用し、違えば失敗。索引の entry を build の result の entry と照合する）。`ContentTransportPublisher.cs` は公開の芯を単位と共用する形に分け、単位の result を今の `Publish` で拒む。`BuildContentReport.cs`・`BuildContentProjection.cs`・`BuildContentCoordinator.cs` に単位の request・result・issue の code を足した。
  - 索引と取得（`Scripts/Runtime/BuildContent/Distribution/`）: `ContentRevisionIndex.cs`（読み口と検証、`Ancestors`・`WithAncestors`・`FindUnitOf`・`BootstrapClosureBytes`）、`ContentUnitAcquisition.cs`（`AcquireAsync` と読み口 `Inspect`）、`ContentCacheStore.Units.cs`（索引の写し `indexes/<contentSet>/<revision>.json`。最後の単位を消した transaction で写しを消す）。追い出しの保護の key は `ContentAcquisitionTypes.cs`・`ContentTransportManifest.cs`・`ContentAcquisition.cs`・`ContentInstaller.cs`・`ContentCacheStore.cs` で install へ渡す（調停の規則は変えていない）。
  - 登録: `InstalledRevisionUnits.cs`（索引の写しの pin・祖先の欠け・各単位の再検証）、`ContentDirectoryLayers.cs`（単位の層の列、今の口での単位の identity の拒否（D-8）、単位への上書きの拒否（D-10）、索引による key の単位の解決と `UnregisteredUnit`（D-13）、native の id の衝突の拒否（D-14））、`ContentDirectorySession.cs`（`RegisterVerifiedUnits`。`BuildIdentity` は revision、`VerifiedRevision` は null、`VerifiedUnits` を持つ）、`ContentDirectoryIndex.cs`、`RegisteredDirectoryRoute.cs`（単位の session の理由）。
  - 単体テスト: `Tests/Editor/Build/Units/`（planner・adapter・build と publish・session。fake の adapter と fake の native）、`Tests/BuildContent/Distribution/`（索引・取得。fake の取得元）。
  - Play の検証: probe の asmdef `Tests/ContentUnitProbes/`（`OneStarMaker.Tests.ContentUnitProbes`。`ProbeState` と Scene の probe `UnitProbe`。参照なし）。`Tests/Editor/ContentUnits/`（`ContentUnitCases` の `[Explicit]` の `Build`・`Acquire`・`R1`・`R2`、合成 fixture `Fixture/` と `ContentUnitFixture`、record の型、source の遮断の patch `source-cutoff.patch`）。driver `tools/s44b1-content-units.ps1`（scenario `s44b1`、checkout X、`Build` → `Acquire` → `R1` → `R2`。R1・R2 に遮断の patch を当てる）。`OneStarMaker.Tests.Editor` に probe の asmdef の参照を 1 つ足した（§3 の表のとおり）。record は外部 root の `rec/<case>.json`（`build`・`acquire`・`r1`・`r2`）で、観測の値だけを書き合否を書かない。fixture の固定値（probe の tag と値、texture の幅・高さ・pixel の式、GUID）は `ContentUnitFixture` の定数と fixture の asset が正。pixel の hash は `GetPixels32` の並びの r・g・b・a の bytes の SHA-256。
- HANDOFF との差（発見 C が採否を決める）:
  1. **単位の report の置き場:** D-12 の「preflight の units の節」ではなく、report の directory の `units.json` に書いた。宣言の無い build の preflight・outcome の bytes を変えないため（AC-N4a）。
  2. **fixture の texture の形式:** png ではなく Texture2D の `.asset`（CPU で読める、mip なし、RGBA32、Point）。`*.png` はこの repo で Git LFS の管理で、source の遮断の patch（`git apply`）が LFS の file を消せないため。名前（`TexCommon`・`TexU1`・`TexU2`）と置き場は §5 のまま。
  3. **SceneResourceMap を asset にしない:** build の case が memory に作る（`ContentUnitFixture.CreateMap`）。SceneGraph の Editor の機能（`SceneResourceGenerator`・`SceneVolumeSceneReader`）が `FindAssets("t:SceneResource")` で project の全ての SceneResource を走査するので、fixture の node を asset にすると製品の graph の作業に混ざるため。このため source の遮断の対象から SceneResourceMap が外れる（memory の物は build の process の終わりで無くなる）。Scene の payload を持たない `Group` は、payload の無い description を持たせた（description の無い node は materializer が `MissingDescription` で拒む。下の動作確認の 1 回目）。
  4. **単位の名前:** node の identity のまま `common`・`Boot`・`Group`・`U1`・`U2`。本書の `boot`・`group`・`u1`・`u2` は略記で、record もこの名前で書く。
  5. **source の遮断の確認の欄:** `AssetDatabase.GUIDToAssetPath` は、消した asset の GUID に元の path を返すことがある（動作確認の R1 では 8 件とも元の path を返し、続く R2 では 8 件とも空だった。3 回の run で同じ）。record には `GUIDToAssetPath` の値に加えて、在る asset だけを引く `AssetPathToGUID(path, OnlyExistingAssets)` の値と、path から load できたかを書く。§5 の (10) の「GUID が読めない」をどの欄で読むかは判定 C が決める（B では閉じない）。遮断そのもの（file と `.meta` が無い）は 3 回とも成り立った。
  6. **Play の時の Game の bootstrap:** Play に入ると project の Game の bootstrap が起動するので、round は process の環境変数で Game の content の mode を `addressables` にしてから Play に入る（S4-4b-0 の round と同じ。Game の名前は書かず、Framework の型から見つける）。§5 に書かれていない操作で、Content Directory の登録はさせない（登録の直前の native の一覧が 0 件）。
  7. **`.gitattributes` の 1 行:** 遮断の patch を LF で取り出す行を足した（§3 の表に無い file。前例は `PlayerOverlayEdits/*.patch` の行）。
- B が直した物（発見 C の前）: 単位の workspace を最初 `work/<target>/<contentSet>/<unit>` に置いていた。これは同じ contentSet の宣言の無い build の workspace の中で、宣言の無い Incremental の build が workspace を丸ごと写す時に単位の workspace まで自分の出力へ写す（code を読んで見つけた。実行では観測していない）。`work/<target>.units/<contentSet>/<unit>` へ移し、単体テストに「単位の workspace が宣言の無い build の workspace の外にある」検査を足した（`93c2ad1b`）。
- 未実行: offline の単体テスト（§5 の単体テストの全てと既存の回帰）と全 EditMode 回帰を Unity で走らせていない（B は Editor の compile の確認まで。判定必須テストは判定 C）。B が Unity で走らせたのは §5 の `[Explicit]` の 4 case（driver、下の動作確認）だけ。`pwsh tools/contract-audit.ps1`（errors 0、warnings 0）と `pwsh tools/docs-audit.ps1`（errors 0、warnings 3。検査 3 の「§7 と §8 が両方埋まっている」で、本書を含む 3 件）は通した。
- implementation head commit: `93c2ad1b0d95b1d9f1b191503c01eff6f0a9f4c2`（Phase B の 1 回目。差し戻しの修正の後の head は下の「差し戻しの修正」と §0）
- Phase B 担当・モデル・ベンダー: Phase B の主担当（Anthropic の session）。

### 動作確認

- 対象 head: `93c2ad1b0d95b1d9f1b191503c01eff6f0a9f4c2`（implementation head）。driver は同じ commit の Phase B の worktree から呼んだ。検証用の checkout X は基盤の既定の置き場（`<主の worktree の親>\osm-v\s44b1-X`）で、基盤が用意し、run の前に事前確認を通した。
- 実行担当・環境: Phase B の session（§5 の「担当: 動作確認は B の出口」）。同じ PC、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、`-nographics` の batch。
- 実行したコマンド: `pwsh -NoProfile -File tools/s44b1-content-units.ps1 -RunId b1-check3`（2026-12-03T20:26Z〜20:39Z、exit 0）。前の 2 回（`b1-check1`: head `c4b0e163`、`b1-check2`: head `e2b21b98`）は下の「期待と違う観測」。
- 生の観測（run `b1-check3`）:
  - `driver.jsonl`: `run-start` 1（`mode=run`、`commit` と checkout X の `head` が対象 head）、`case-start`・`test-run`・`restore`・`case-end`・scenario の行が各 4。4 つの `case-end` の `base` は全て `ok`、試行は全て 1。4 つの `test-run` は全て `status=passed`、実行件数 1、`unityExitCode` 0、`childExitCode` 0、`terminationConfirmed` 真。scenario の行の `gitStatusSame` は全て真。証拠は `evidence/<case>/1/` に record 1 つずつ（`.missing.txt` は 0）。
  - build の case の Unity が、results.xml（Passed、1 件）と record を書いた後に終わらなかった（1 thread、user の CPU 時間が増え続ける。README の既知の終了 stall）。README の条件（command line がその checkout の project、作成が case の開始より後、親がその run の `run-tests.ps1` の pwsh）を確かめ、CIM の `Terminate` で止めた。止めた時刻・PID・確かめた値の note を run の root の `notes/Build-forced-termination.txt` に置いた。Acquire・R1・R2 の Unity は自然に終わった。
  - `build.json`: `succeeded` 真、issue は全て空、build 87,477 ms。revision `20261203T202711523Z-767704faebf648d5a79bc1867121675d`、索引の digest `f639aeb2b0fae120e8a6326fee9b10746271a404ad9af1a87f07fa5382e3d967`、bootstrap `Boot`、bootstrap の閉包 656,286 bytes、同じ bytes の file 12 件・1,794,596 bytes。単位（名前・親・索引の bytes・`content/` の実測の bytes・file 数・root）: `common`・なし・9,160・9,160・5・`Object|Boot:ProbeState`、`Boot`・`common`・647,126・647,126・7・`Scene|Boot`、`Group`・`Boot`・9,155・9,155・5・`Object|Group:GroupData`、`U2`・`Boot`・664,401・664,401・9・`Scene|U2`と`Object|U2:TexU2`、`U1`・`Group`・664,376・664,376・9・`Scene|U1`と`Object|U1:TexU1`。複製の表は 1 行で、`TexCommon.asset`（GUID `de433dcdae2ebb048ab82b9b63976363`）の単位が `U1`・`U2`。
  - `acquire.json`: 索引の digest は build と同じ。root A（`U1` を要求）: 取得の前の読み口 `None`、`Acquired`、選んだ単位 `common`・`Boot`・`Group`・`U1`、取得の後の読み口 `Partial`（`U2=absent`）、`installed/` の directory は 4 つの単位の identity。照会は 4 つの単位の identity だけで、開いた相対 path（35 件）の先頭の segment は `<revision>`（`revision.json`）と 4 つの単位の identity だけ。root B（全単位）: `Acquired`、5 単位、読み口 `Whole`。
  - `r1.json`（cache root A）: 遮断の確認は 8 件とも file と `.meta` が無く、`OnlyExistingAssets` の GUID は空、load できない、`GUIDToAssetPath` は元の path。登録の直前の `installed/` は `Boot`・`Group`・`U1`・`common`、各 receipt の manifest の digest は build の record の同じ単位の値と同じ、索引の写しの digest は build と同じ。登録した単位 `common`・`Boot`・`Group`・`U1`、登録の直前の native の一覧 0。Scene: `Boot`（`UnitProbe`、`boot`、101、Missing 0）、`U1`（`UnitProbe`、`u1`、201、Missing 0）。asset: `Boot:ProbeState`（`ProbeState`、`common-state`、11）、`Group:GroupData`（`ProbeState`、`group-data`、22）。texture: `SceneU1` の material の `TexCommon` 8×4、hash `b5d3b5030a7f9e7a33609419a2a7c790c07806b3f7450a3908bec7d20b7c4a66`、`U1:TexU1` 4×4、hash `07b1aab0cae6d8d84015114d4ea2c00bc9317e7cef675d71d7534dc313195552`。同じ実体: `Boot:ProbeState` と `Group:GroupData` の両方で、driver と probe の参照が同じ実体、driver から書いた 7001・7002 を probe の参照から読めた。要求: `U2`（Scene）と `U2:TexU2`（Object）はどちらも `ContentDirectoryException`、`EntryMissing`、message `The entry is in unit U2, which is not registered; acquire and register that unit.`。log の Error 0・Exception 0。close の後・ExitPlayMode の前の native の一覧 0。
  - `r2.json`（cache root B）: 遮断の確認は 8 件とも file と `.meta` が無く、`OnlyExistingAssets` の GUID は空、load できない、`GUIDToAssetPath` も空。登録の直前の `installed/` は 5 単位、receipt と索引の写しの digest は build と同じ。登録した単位 `common`・`Boot`・`Group`・`U2`・`U1`。Scene・asset・同じ実体の値は R1 と同じで、加えて `U2`（`UnitProbe`、`u2`、301、Missing 0）。texture: `SceneU1` と `SceneU2` の material の `TexCommon` はどちらも 8×4 で R1 と同じ hash、`U1:TexU1` は R1 と同じ、`U2:TexU2` 4×8、hash `8c601dab41dc0dcd5388a0b2b3f979a9be8e6802f29f9593076dd55831bba2fd`。log の Error 0・Exception 0、close の後の native の一覧 0。
- 保存先・状態: run の root（Phase B の worktree の `TestResults/scenario/s44b1/b1-check3/`。`driver.jsonl`、step と results.xml と Unity の log、`evidence/`、`notes/`）と外部 root（`<drive>\ovr\s44b1\b1-check3\units\`。取得元 `o`、cache `a`・`b`、`rec/`）。未保存（`evidence stage` していない）。
- 検証経路の期待と違う観測と、B への差し戻し:
  - `b1-check1`（head `c4b0e163`）: build の case の materialize が `MissingDescription|Resource|Group` で止まった（`Group` に description が無かった）。後の case は build の record の値が空のまま走り、R1・R2 は登録の前で止まった。R1 の遮断の確認で、file と `.meta` が無いのに `GUIDToAssetPath` が元の path を返した。B が fixture と遮断の確認の欄を直した（`e2b21b98`。上の「HANDOFF との差」3・5）。
  - `b1-check2`（head `e2b21b98`）: 4 case とも最後まで走り、record の値は `b1-check3` と同じ形（revision と digest は別）。build の case の Unity が同じ終了 stall になり、同じ確かめ方で止めた（note は run の root の `notes/`）。その後、B が code を読んで単位の workspace の置き場の問題を見つけて直した（`93c2ad1b`。上の「B が直した物」）。
  - `b1-check3`: 期待との差はない。build の case の終了 stall は既知の事象で、record と results.xml は止める前に完成していた。
- `未実施` の条件と理由・担当: なし。

### 差し戻しの修正（発見 C の 1 回目の後、2026-12-04）

- 実装 commit: `6fe395ef19164a7ad2b2a040fcf369e61c87edbd`（親は `bde8b2f8`）。製品の code は `BuildUnitLayout.cs` の 1 file、他は単体テスト。`*.asmdef`・公開 API・`BuildUnitRootAssignment` の形は変えていない。
  1. 単体テストの fixture `UnitTopology` の GUID を 32 桁の小文字 16 進にした（`UnitTopology.G(n)`、`n` の 16 進を 32 桁に埋めた値）。GUID の値を比べる assertion（`BuildContentUnitsTests` の閉包の file・複製の表、`SceneResourceUnitLayoutTests` の持ち主・閉包の追加・path の差し替え）を同じ helper に置き換えた。比べる値の意味と順は変えていない。
  2. `BuildUnitLayout` の constructor で、値の同じ root の割り当て (logical key, 表現, 単位) を 1 つにまとめた（`Roots` は重複の無い列）。違う単位への同じ (logical key, 表現) は、今のまま `Validate` が `DuplicateRootAssignment` にする。`TheSameKeyInDifferentKinds_IsNotASplit` は変えていない。
  3. 単体テストを 2 つ足した。`SceneResourceUnitLayoutTests.SceneAndObjectWithTheSameKeyAndRepresentation_AreOneAssignment`（adapter の経路。U1 の Scene と同じ logical key・表現の Object の root を U1 の folder に置き、adapter の結果に issue が無い、`U1` の割り当てが 1 行、`Validate` が空、planner が valid）。`BuildUnitPlannerTests.TheSameKeyAssignedToDifferentUnits_IsADuplicateAssignment`（同じ (logical key, 表現) を違う単位へ置くと `DuplicateRootAssignment` が 1 つ。2 の正規化が違う単位の割り当てを消さないことを固定する）。
  - 任意の `ContentUnitCases` の `probe?.` は触っていない（同じ file を他に変えないため）。
- 実行したテストコマンド: `pwsh tools/run-tests.ps1 -Filter 'OneStarMaker\.Tests\.Editor\.Build\.Units\.|OneStarMaker\.Tests\.BuildContent\.|OneStarMaker\.Tests\.Editor\.Build\.(ContentDirectorySessionTests|ContentOverlaySessionTests|BuildContentFullModeTests|ContentPurposeIndexPublishTests)\.'`（§7 と同じ filter、sandbox の外、2026-12-03T23:17Z〜23:32Z）。実行した tree は実装 commit と同じ（run の後に変更なし）。
- テスト結果: XML は total 629、passed 629、failed 0、inconclusive 0、skipped 0、root result `Passed`。step は `status=passed`、exit 0、`failure` は空、compile error 0。Unity は XML の後に自然に終わった（step の process の終了コード 0。終了 stall は起きていない）。`Units` の class の内訳: `BuildContentUnitsTests` 12、`BuildUnitPlannerTests` 17、`ContentUnitSessionTests` 15、`SceneResourceUnitLayoutTests` 11（全て passed）。`PublishUnits_WritesTheIndexAndAUnitTransportPerUnit`・`TheSameKeyInDifferentKinds_IsNotASplit` と、足した 2 つは passed。保存先・状態: この PC の Phase B の worktree の `TestResults/` の下の invocation の directory（`results.xml`・`unity.log`・`step.json`）。未保存。
- Play の検証（動作確認）は取り直さない。理由: 製品の code の変更は `BuildUnitLayout` の割り当ての正規化だけで、値の同じ割り当てが無い宣言では `Roots` の値と順が変わらない。動作確認の fixture の root は `b1-check3` の build の record のとおり 7 つで、(logical key, 表現) が全て違う（`Boot:ProbeState`・`Boot`・`Group:GroupData`・`U1`・`U1:TexU1`・`U2`・`U2:TexU2`）ので、正規化は何も変えない。単体テストの fixture（`UnitTopology`）は Play の検証の case・fixture（`Tests/Editor/ContentUnits/`）から参照されていない（grep で 0 件）。
- `pwsh tools/contract-audit.ps1`: errors 0、warnings 0（検査 1〜9）。
- 未実行: 全 EditMode 回帰と Play の検証の `[Explicit]` の case（判定必須。判定 C）。
- 担当・モデル: Phase B の主担当（Anthropic の session）。

### 差し戻しの修正（Phase D の前の外部レビューの後、2026-12-04）

- 実装 commit: この節を含む commit（§0 の implementation head 欄）。製品の code は `ContentUnitAcquisition.cs`・`ContentCacheStore.Units.cs`・`SceneResourceUnitLayout.cs` の 3 file。`*.asmdef`・公開 API の型と member・`ContentUnitAcquisitionState` の値は変えていない（`ContentCacheStore.WriteRevisionIndex` は internal で、引数を足した）。
  1. 索引の写しの保存を予算と成功の判定に入れた（§0 の採否の 1）。`WriteRevisionIndex` は cache の transaction の中で、単位が 1 つも無ければ書かずに false、同じ bytes の写しが既に在れば書き直さずに true、それ以外は書く前に写しの bytes を `MakeRoom` で予約する（install と同じ規則: 予約するのは一時 file の bytes で、置き換えの間は旧い写しが既に使用量に入っているので、その瞬間の実使用量も予算に収まる。保護の key はこの取得の組の単位の identity で、追い出しはこの 1 回の確保の間だけ止める）。予算が足りなければ `BudgetUnsatisfied`、IO の失敗は `IoFailure` を投げる。`ContentUnitAcquisition` の `Finish` は、写しを置けなかった時（例外か false）に `Acquired` を `Incomplete` に替え、理由に失敗の code と「同じ索引の digest で取り直す」を書く。他の失敗の状態では理由に追記するだけ（今と同じ）。install 済みの単位は消さない。新しい寿命・lock は作っていない。
     - 状態の値の判断（B 適応）: 新しい値を足さず `Incomplete` で表した。`Incomplete` の doc comment を「全ての単位の取得の後に、組を登録に使える形で揃えられなかった」（読み直しの欠けか、写しを置けなかった）に書き直し、直し方（同じ索引の digest で取り直す）は今と同じ。写しは D-6 の cache の一部で、無ければ登録の検証が「索引が無い」で止める（D-7 の成功の条件を満たさない）ので、組が揃っていない状態と読んだ。`Acquired` の doc comment に「索引の写しを置いた」を足した。
     - 同じ bytes の写しを書き直さないのは、取り直し（単位が全て `AlreadyInstalled`）に写しの分の空きを余分に求めないため。
  2. `SceneResourceUnitLayoutInput` の constructor が空の host root の列を `ArgumentException`（`hostRoots`、理由つき）で拒む（§0 の採否の 2）。
  3. 任意の §8 の findings 3: `ContentUnitCases.cs` の `probe?.State`・`probe?.Group` を `probe != null ? ... : null` にした（生きた object では値が同じ）。
- 足した・直した単体テスト: `ContentUnitAcquisitionTests` に `BudgetHoldingTheUnitsAndTheIndexCopy_Acquires`（境界の正例。4 つの単位と写しがちょうど入る予算で `Acquired`、実使用量が予算以下、同じ予算の取り直しも `Acquired`）、`BudgetHoldingOnlyTheUnits_IsNotAcquired`（境界の負例。4 つの単位の bytes ちょうどの予算で、単位の取得は全て `Acquired` だが組は `Incomplete`・理由に `BudgetUnsatisfied`、4 つの単位は残り写しは無い。写しの入る予算で取り直すと `Acquired`）、`IndexCopyThatCannotBeWritten_IsNotAcquired`（写しの path を directory で塞ぎ、`Incomplete`・理由に `IoFailure`、単位は残る）を足した。`OwnInstalls_DoNotEvictUnitsOfTheSameSet` の予算を「4 つの単位の bytes ＋ 1」から「4 つの単位の bytes ＋ 写しの bytes」に直した（大きさは別の cache root で測る helper `TrialSizes`）。`NoUnitInstalled_LeavesNoIndexCopy` は `WriteRevisionIndex` の新しい引数に合わせただけ。`SceneResourceUnitLayoutTests.EmptyHostRoots_AreRejectedWithAReason` を足した。
- 実行したテストコマンド: `pwsh tools/run-tests.ps1 -Filter 'OneStarMaker\.Tests\.Editor\.Build\.Units\.|OneStarMaker\.Tests\.BuildContent\.|OneStarMaker\.Tests\.Editor\.Build\.(ContentDirectorySessionTests|ContentOverlaySessionTests|BuildContentFullModeTests|ContentPurposeIndexPublishTests)\.'`（§7 と同じ filter、sandbox の外、2026-12-04T03:21Z〜03:35Z、invocation `af6c75fd`）。実行した tree の code は実装 commit と同じ（run の後に変えたのは本書だけ）。
- テスト結果: XML は total 633、passed 633、failed 0、inconclusive 0、skipped 0、root result `Passed`。step は `status=passed`、exit 0、`failure` は空、compile error 0。Unity は XML の後に自然に終わった（終了 stall は起きていない）。class の内訳: `ContentUnitAcquisitionTests` 13、`SceneResourceUnitLayoutTests` 12、`BuildContentUnitsTests` 12、`BuildUnitPlannerTests` 17、`ContentUnitSessionTests` 15（全て passed。足した 4 件と直した 2 件を含む）。保存先・状態: この PC の Phase B の worktree の `TestResults/` の下の invocation の directory。未保存。
- Play の検証（動作確認）は取り直さない。理由: Play の検証の取得の case（`ContentUnitCases` の `Acquire`）の予算は `1L << 32`（4 GiB）で、`b1-check3` の単位の bytes の和（約 2 MB）と写し（数 KB）に対して十分大きく、写しの予約は追い出しも失敗も起こさない。写しは新しい cache root に初めて書くので、今と同じく書く。`probe?.` の置き換えは生きた object で値が同じ。空の host root の拒否は fixture の入力（host root 1 つ）に掛からない。判定 C が新しい head で Play の検証を取り直す。
- `pwsh tools/contract-audit.ps1`: errors 0、warnings 0（検査 1〜9）。
- 未実行: 全 EditMode 回帰と Play の検証の `[Explicit]` の case（判定必須。判定 C）。
- 担当・モデル: Phase B の主担当（Anthropic の session）。

## 7. Phase C

- 種別: 発見（1 回目、2026-12-04）。対象は implementation base `4917bd9c` から head `93c2ad1b0d95b1d9f1b191503c01eff6f0a9f4c2`。**結論: B へ差し戻す**（阻害する findings 2 件。下）。GO の判定はしていない（発見 C の役割の外）。
  - 巡: B と発見 C の往復の 2 巡目（上限 4）。1 巡目は動作確認の `b1-check1` の差し戻し（§6）。`93c2ad1b` の直しは B が code を読んで見つけたもので、観測による差し戻しではないので数えない。
- 使用したevidence bundle の取得案内・状態（§0と同じ案内）: 未生成。発見 C は、同じ PC の commit から固定の diff（stat・name-status・完全 diff）を直接読んだ。§0 の票のとおり Artifact Storage は使っていない。判定 C 用の bundle は、判定 C が GO 候補 head から作る。
- 構造適合:
  - 責務マップ（§3）と実際の file・メンバーは一致した。計画に無い file は `BuildUnitIssue.cs`（issue の型。planner の公開面の一部）と `ContentCacheStore.Units.cs`（§3 の行数警報で許した partial）、test 側の補助（`UnitTopology`・`UnitRegistrationFixture`・`UnitOriginFixture`・`ContentUnitRun`・`ContentUnitRecords`）、`.gitattributes` の 1 行。いずれも新しい責務ではない。
  - 依存: 製品の `Scripts/` の下の `*.asmdef` は差分 0。test 側は probe の asmdef 1 つと、`OneStarMaker.Tests.Editor` からその参照 1 つ（§3 のとおり）。AC-N6 の名前空間の grep（`SceneResource`・`ContentResolution`・`SceneDirector`・`SampleGame`）は、planner・索引・単位の取得・cache・検証・単位の build と publish の file で code の参照 0（コメントに 1 件）。
  - 配置: planner は Selection（Unity を参照しない）、folder の読みは Materialization の adapter だけ、索引・取得・検証は Distribution、登録は既存の層と session。D-1・D-2・D-6・D-9 の配置のとおり。
  - 行数: `ContentDirectoryLayers.cs` 276 → 410、`ContentDirectorySession.cs` 501 → 548、`ContentCacheStore.cs` 443 → 454（＋ partial 78）、`BuildContentReport.cs` 415 → 474。どれも §3 の非分割の判断の範囲で、`非分割妥当`。
  - 構造の劣化はこのスライスでは見つからなかった。`ContentTransportPublisher` は 1 directory の公開の芯を `StageDirectory` に分けて単位と共用する形にした（§3 のとおり）。宣言の無い publish の振る舞いは、DTO と `BuildContentRoot` が差分 0 で、既存の publish の test（下の run で `ContentPurposeIndexPublishTests` 6 件と `BuildContentFullModeTests` 25 件が Passed）が守る。
  - 機械検査: `pwsh tools/contract-audit.ps1` は errors 0、warnings 0（検査 1〜9）。編集・新規の `.cs` は全て `#nullable enable` で始まる。`record`・`Task.Delay`・`Thread.Sleep`・`ZLogger` の追加は 0。偽 null の flag は 2 件で、どちらも test の code（下の「後続」の 3 と、`ReferenceEquals` による実体の同一性の比較。後者は意図どおり）。
- 現在の問いを阻害する findings（違反する凍結済み条件 / 常時契約を併記）:
  1. **`BuildContentUnitsTests.PublishUnits_WritesTheIndexAndAUnitTransportPerUnit` が Failed。** 違反する条件: AC-P1c（publish の単体テストで、索引の欄・単位の manifest・`sourceFiles`・`sourceClosure` が単位の範囲だけを持つことを示す）と、§5 の判定必須 (1)（全 EditMode 回帰の failed 0）。一次証拠: 下の run の XML。`InvalidOperationException: Published source closure record is invalid: Root 0 has a malformed GUID.`（`ContentTransportPublisher.StageDirectory` の閉包の記録の読み直し、`ContentTransportPublisher.cs:201`）。原因: test の fixture `UnitTopology` の GUID（`g03`・`g05` 等）が 32 桁の小文字 16 進ではない。test は `MarkSourcesPresent` で閉包の記録（版 1）を書かせるので、読み口の検査（`ContentSourceClosureRecord.Read`）が拒む。製品の欠陥ではない（実 build の動作確認 `b1-check3` では publish が通った）。同じ fixture の他の publish の test が通るのは、source の hash が在ると印を付けず、閉包の記録が版 0 になるため。修正先: B 適応（test の fixture）。fixture の GUID を正規の形（32 桁の小文字 16 進）にし、GUID の値を比べている同じ class の assertion（`PublishUnits_ObservationsAreReadableFromTheIndex` の `g03:U1,U2` 等）と、`UnitTopology` を使う他の test を同じ変更で直す。
  2. **`BuildUnitPlannerTests.TheSameKeyInDifferentKinds_IsNotASplit` が Failed。** 違反する条件: AC-P1a・AC-N2a（planner の単体テスト）と、§5 の判定必須 (1)。一次証拠: XML の `DuplicateRootAssignment|u1|SceneU1|: The root SceneU1 (Full) is assigned more than once: u1, u1.`。原因: root の割り当ては D-1 のとおり (logical key, 表現) を key にする。test は既にある `("SceneU1", "Full", "u1")` をもう 1 行足していて、`BuildUnitLayout.Validate` が値の同じ 2 行も `DuplicateRootAssignment` にする。製品の経路でも起きる: adapter（`SceneResourceUnitLayout.Create` :207-216）は選んだ候補ごとに 1 行を出すので、同じ logical key・表現の Scene と Object を持つ host では、同じ単位への同じ値の割り当てが 2 行になり、正しい宣言を build の前に拒む（fail-closed で、不変条件は破らない）。修正先: B 適応。発見 C の決定: `BuildUnitLayout` で値の同じ割り当て (logical key, 表現, 単位) を 1 つにまとめる（constructor の正規化か `Validate` の重複の判定）。違う単位への同じ (logical key, 表現) の割り当ては、今のまま `DuplicateRootAssignment` にする。公開の型（`BuildUnitRootAssignment` に kind を足すこと）は変えない（D-1 の形のまま。kind ごとに別の単位へ置く必要は、凍結した条件に無い）。test は変えずに通ることを確かめる。adapter の経路は、同じ key の Scene と Object の候補を持つ fixture の単体テストを 1 つ足して固定する。
  - 再レビューの範囲: 上の 2 件の修正の diff と、起点 filter の再実行（下と同じ filter）。他の finding の再レビューは求めない。
- 決定記録（版 1、2026-12-04、発見 C。適用は implementation head `93c2ad1b` と、その後の差し戻しの head）: §6 の「HANDOFF との差」と「B が直した物」の採否。どれも凍結した条件の意味・合否を変えないので、発見 C が決めた。
  1. 単位の report の置き場（`units.json`）: **採用。** D-12 の目的（観測を索引の public の読み口から読む。P5）は索引で満たし、preflight に節を足すと宣言の無い build の preflight の bytes が変わる（N4）。preflight の節は観測の置き場の 1 つとして書いた物で、受け入れ条件（AC-P5）は索引の読み口だけを求める。
  2. fixture の texture を Texture2D の `.asset` にしたこと: **採用。** AC-N2c が求めるのは、CPU で読める固定の幅・高さ・pixel で、形式は求めていない。`*.png` が LFS で遮断の patch に乗らないのは検証経路の基盤の都合。
  3. SceneResourceMap を asset にしないこと: **採用。** asset にすると、製品の graph の作業（`FindAssets("t:SceneResource")`）に test の node が混ざる。遮断の対象から外れるのは、memory の値が build の process の終わりで無くなるためで、source が読めない条件は弱くならない。`Group` に payload の無い description を持たせたのは、payload を持たない論理 node のまま materializer の既存の規則（`MissingDescription`）を通すためで、D-1 の (ii) の「payload を持たない境界の node は folder を明示する」と同じ形。
  4. 単位の名前（`Boot`・`Group`・`U1`・`U2`）: **採用。** 本書の小文字は略記。照合 script は record の名前を使う。
  5. 遮断の確認の欄と、§5 の (10) の読み: **採用。** (10) の「fixture の GUID が読めない」は、`AssetPathToGUID(path, OnlyExistingAssets)` が空、path から load できない、file と `.meta` が無い、の 3 つが全て成り立つことで読む。`GUIDToAssetPath` は記録するが、在るかどうかの判定には使わない。理由: §5 の 2' の「（path が空）」は、`GUIDToAssetPath` が asset の有無を映すと見込んだ観測の方法の書き方である。動作確認では、file と `.meta` が無く load できないのに、消した asset の GUID に元の path を返した（R1 で 8 件とも。3 回の run で同じ）ので、この値は有無の判定に使えない。守る主張（AC-P4 の「payload の source が読めない状態」）は変えず、主張そのもの（在る asset として引けない、load できない、file が無い）を直接見る欄に変えた。合成の場合 C-17（「GUID が読める」で NO-GO）は、上の 3 つのどれかが崩れた record として作る。判定 C と C' は、この決定が凍結した条件の意味・合否を変えていると示せる時に限り、異議を出せる。
  6. Play の時の Game の bootstrap を環境変数で `addressables` にしたこと: **採用。** S4-4b-0 の round と同じ操作で、登録の直前の native の一覧 0 を record が示す。製品の口を迂回しない。
  7. `.gitattributes` の 1 行: **採用。** 遮断の patch を LF で取り出すための test 基盤の行で、前例と同じ形。
  8. 単位の workspace を `work/<target>.units/<contentSet>/<unit>` に移したこと（§2.10 の転記した制約 `work/<target>/<contentSet>/<unit>` と違う）: **採用。** 転記した path のままだと、宣言の無い Incremental の build が自分の workspace を写す時に単位の workspace まで出力へ写し、N4（宣言の無い build の結果を変えない）を破る（N4 の (iv) の経路）。workspace の path は状態・所有者・寿命・公開 API・fail-closed の契約のどれでもないので、B 適応。単体テストが「単位の workspace は宣言の無い build の workspace の外」を固定した。
  - 読み方の確定（合否を変えない）: (a) AC-N8a の「単位の層の順を並べ替えても答えが同じ」は、順を変える製品・test の口を作らない（§2.10、D-9）ので、構造（key の単位を索引で決め、その単位の層の中だけで引く。`ContentDirectoryLayers.Resolve`）と、登録した単位の集合を変えた 2 つの session で `Boot` の答えが同じ単体テストで読む。(b) AC-N4a の 2 文目（宣言の無い build の `transport.json` の欄の集合と値、root の serialize の欄の集合が今と同じ）は、manifest の DTO と `BuildContentRoot` の差分 0（欄の集合）と、変更していない既存の publish・root の test（値）で読む。どちらも全 EditMode 回帰で判定 C が確かめる。
- 後続スライスへ移送する findings（凍結した条件・常時契約への違反の根拠は無い）:
  1. 索引の読み口（`ContentRevisionIndex.IsValidUnitName`）は、planner の規則（`BuildUnitLayout.IsValidUnitName`）と違い、Windows の予約名（`CON` 等）を拒まない。planner を通った build の索引は常に通るので、今の経路では食い違わない。手で作った索引を読む口の規則を揃えるかは、索引の版を上げる時（所有なし。program §10 の U11）。
  2. probe の asmdef（`OneStarMaker.Tests.ContentUnitProbes`）は test の制約（`UNITY_INCLUDE_TESTS`）を持たない。Player の target の content build に script を載せるための凍結した設計（§3）で、その結果、project の Player の build にも 2 つの型が入る。Player の build から外す形（専用の define 等）は S4-4b-2 の A1（SampleGame の縦断）か、所有が決まらなければ program §10 の U11。
  3. `ContentUnitCases` の `probe?.State`・`probe?.Group`（`UnitProbe` は MonoBehaviour）は偽 null の形。probe は読み込んだ Scene の中で生きている間にだけ読むので、今の経路では破棄された物を読まない（常時契約の違反にはしない）。差し戻しで同じ file を触る時に `probe != null ? probe.State : null` にしてよい（任意）。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由: `pwsh tools/run-tests.ps1 -Filter 'OneStarMaker\.Tests\.Editor\.Build\.Units\.|OneStarMaker\.Tests\.BuildContent\.|OneStarMaker\.Tests\.Editor\.Build\.(ContentDirectorySessionTests|ContentOverlaySessionTests|BuildContentFullModeTests|ContentPurposeIndexPublishTests)\.'`（sandbox の外、2026-12-03T22:54Z〜23:09Z）。§5 の起点 filter をそのまま 1 つの正規表現にした。理由: §6 のとおり B は offline の単体テストを Unity で 1 度も走らせておらず、AC-P1a〜AC-N9 の単体テストの成否が判定 C で初めて分かると、失敗した時に差し戻しと全件回帰のやり直しが 1 回増える。`[Explicit]` の Play の case（`OneStarMaker.Tests.Editor.ContentUnits`）は filter に当たらない名前空間。
- テスト結果（XML 上の実行テスト名と件数）: total 627、passed 625、failed 2、inconclusive 0、skipped 0。root result `Failed(Child)`。step は `status=failed`、exit 1（失敗した test、root result、Unity の終了コード 2）。Unity は XML の後に自然に終わった（終了 stall は起きていない）。failed は上の阻害する findings の 2 件。新しい class の内訳: `Units.BuildContentUnitsTests` 11 passed・1 failed、`Units.BuildUnitPlannerTests` 15 passed・1 failed、`Units.ContentUnitSessionTests` 15 passed、`Units.SceneResourceUnitLayoutTests` 10 passed、`Distribution.ContentRevisionIndexTests` 12 passed、`Distribution.ContentUnitAcquisitionTests` 10 passed。既存の class（`ContentDirectorySessionTests` 21、`ContentOverlaySessionTests` 26、`BuildContentFullModeTests` 25、`ContentPurposeIndexPublishTests` 6、`OneStarMaker.Tests.BuildContent` の下の既存 class）は全て passed。保存先・状態: この PC の発見 C の worktree の `TestResults/` の下の invocation の directory（`results.xml`・`unity.log`・`step.json`）。未保存（差し戻しの入力で、判定の入力にはしない）。
- 判定必須のうち未実行: 全て（全 EditMode 回帰、Play の検証の `[Explicit]` の case）。差し戻しが決まったので実行しない（phase-c.md）。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし（PlayMode・Content Directory build・Player は実行していない。上の run は offline の単体テストだけ）。
- 未確認事項: (a) 動作確認の record（`b1-check3`）は B の session が取った観測で、判定の入力にしない（§6）。判定 C が GO 候補 head で取り直す。(b) HTTP の取得元に単位の location を渡す経路（N1 の未確認。§2.3）は今回も測っていない。
- 担当・モデル: 発見 C の担当（Anthropic の session）。Phase B と同じ model なので `独立性制約あり`（owner が受容した運用）。判断と実行は同じ担当。

### 発見 C の再レビュー（差し戻しの修正、2026-12-04）

- 種別: 発見（再レビュー。B と発見 C の往復の 2 巡目の続き、上限 4）。対象は差し戻しの修正の diff（implementation head `93c2ad1b` から `6fe395ef19164a7ad2b2a040fcf369e61c87edbd`。code は `BuildUnitLayout.cs` と `Tests/Editor/Build/Units/` の 4 file）。範囲は上の「再レビューの範囲」のとおりで、他の finding の再レビューはしていない。**結論: 差し戻し無し。** 阻害する findings 2 件はどちらも解消した。GO の判定はしていない（発見 C の役割の外）。2 巡目はこれで閉じ、往復は 2 巡で収束した。
- 使用した evidence bundle の取得案内・状態: 未生成（1 回目と同じく、同じ PC の commit から diff を直接読んだ）。
- finding 1（`PublishUnits_WritesTheIndexAndAUnitTransportPerUnit`）: **解消。** `UnitTopology.G(n)` は `n.ToString("x32")` で 32 桁の小文字 16 進になり、閉包の記録（版 1）の読み直しの GUID の検査に合う。GUID の値を比べる assertion は同じ helper に置き換わり、比べる値の意味と順は変わっていない（diff で全件を確かめた）。test は run で Passed。
- finding 2（`TheSameKeyInDifferentKinds_IsNotASplit`）: **解消。** `BuildUnitLayout` の constructor が `(LogicalKey, Representation, Unit)` の値の tuple（string は ordinal の等価）で `GroupBy` してから並べるので、`Roots` は値の同じ割り当てを持たない。`Validate` の `DuplicateRootAssignment` は `(LogicalKey, Representation)` で数えたまま残るので、違う単位への同じ割り当ては今までどおり拒む。planner は `Validate` が issue を返せば `Roots` の辞書を作る前に返る（`BuildUnitPlanner.cs:115-117`）ので、違う単位の重複で `ToDictionary` が例外を投げる道は無い。発見 C の 1 回目の決定（公開の型を変えない、kind を割り当てに足さない、test を変えずに通す）のとおりで、`TheSameKeyInDifferentKinds_IsNotASplit` の diff は 0。B 適応の範囲（状態・依存・所有者・寿命・公開 API・fail-closed の契約を変えない）。
- 追加した単体テスト 2 件の採否: **採用。** `SceneAndObjectWithTheSameKeyAndRepresentation_AreOneAssignment` は adapter の経路（`extraRoots` の候補を U1 の folder に置き、同じ logical key・表現の Scene と Object の候補を作る）で、修正の前なら `Roots` が 2 行になり `Validate` が `DuplicateRootAssignment` を返す形なので、発見 C の 1 回目が求めた「adapter の経路の固定」になっている。`TheSameKeyAssignedToDifferentUnits_IsADuplicateAssignment` は正規化が違う単位の割り当てを消さないことを固定する。どちらも AC-P1a・AC-N2a の範囲の検証で、受け入れ条件を足していない。
- §6 の「差し戻しの修正」の Play の検証を取り直さない判断: **採用。** 理由: (1) 製品の変更は値の同じ割り当てをまとめることだけで、`b1-check3` の build の record の root 7 つは (logical key, 表現) が全て違うので、正規化はその fixture の宣言の `Roots` の値と順を変えない。(2) `UnitTopology` は Play の検証の case・fixture（`Tests/Editor/ContentUnits/`）から参照されていない（発見 C も grep で 0 件を確かめた）。(3) 動作確認の record は B の session が取った観測で、どのみち判定の入力にしない（§6・§7 の未確認事項の (a)）。Play の検証の `[Explicit]` の case は判定必須として、判定 C が GO 候補 head で取る。
- 機械検査: `pwsh tools/contract-audit.ps1` は errors 0、warnings 0（検査 1〜9）。差分の `.cs` は全て `#nullable enable` のまま。
- 実行したテストコマンドと `-Filter`: 1 回目と同じ `pwsh tools/run-tests.ps1 -Filter 'OneStarMaker\.Tests\.Editor\.Build\.Units\.|OneStarMaker\.Tests\.BuildContent\.|OneStarMaker\.Tests\.Editor\.Build\.(ContentDirectorySessionTests|ContentOverlaySessionTests|BuildContentFullModeTests|ContentPurposeIndexPublishTests)\.'`（sandbox の外、2026-12-03T23:36Z〜23:51Z、HEAD `6efcb050`。implementation head との差は HANDOFF だけ）。理由: 修正箇所（planner・adapter・publish の単体テスト）と、影響しうる既存の経路（宣言の無い build・publish・session）を同じ集合で確かめるため。
- テスト結果: XML は total 629、passed 629、failed 0、inconclusive 0、skipped 0、root result `Passed`。step は `status=passed`、exit 0、`failure` は空、`unity.log` の `error CS` 0 件。Unity は XML の後に自然に終わった（step の process の終了コード 0、終了 stall は起きていない）。`Units` の class の内訳: `BuildContentUnitsTests` 12、`BuildUnitPlannerTests` 17、`ContentUnitSessionTests` 15、`SceneResourceUnitLayoutTests` 11（全て passed）。1 回目に Failed だった 2 件と、足した 2 件は Passed。保存先・状態: この PC の発見 C の worktree の `TestResults/` の下の invocation の directory（`results.xml`・`unity.log`・`step.json`）。未保存（再レビューの入力で、判定の入力にはしない）。
- 後続スライスへ移送する findings: 1 回目の 1〜3 のまま。3（`ContentUnitCases` の `probe?.`）は B が触らなかった（任意としたので差し戻しにしない）。新しい finding は無い。
- 判定必須のうち未実行: 全て（全 EditMode 回帰、Play の検証の `[Explicit]` の case）。判定 C が GO 候補 head で行う。
- 未確認事項: 1 回目の (a)(b) のまま。
- 担当・モデル: 発見 C の担当（Anthropic の session。1 回目とは別の session）。Phase B と同じ model なので `独立性制約あり`（owner が受容した運用）。判断と実行は同じ担当。

### 判定 C の実行（実行担当、2026-12-04）

- 種別: 判定 C の実行担当（進行役の決定（2026-12-04）で、判定 C を実行担当と判断担当の別の session に分け、実行担当が先に動いた。実行担当は合否・照合 script・Phase A snapshot を扱わない）。§5 の判定必須テスト (1)・(2) を実行し、生の観測と証拠の状態だけを書く。合否・GO の判定、照合 script、Phase A snapshot の閲覧はしていない。§7 の決定記録と発見 C の所見には依拠していない。
- 対象: GO 候補 head は implementation head `6fe395ef19164a7ad2b2a040fcf369e61c87edbd`。実行担当の worktree の HEAD は引き継いだ commit `723918a1`（implementation head からの差は本書だけ。`git diff --stat` で確かめた）。driver には `-Head` で implementation head を渡し、検証用の checkout X は基盤が implementation head へ切り替えた（`driver.jsonl` の `run-start` の `action=switch`、`head` が implementation head）。
- 環境: 同じ PC、Unity 6000.6.9f1、`-nographics` の batch、sandbox の外。開始時に Unity の process は 0。checkout X は基盤の既定の置き場（`<主の worktree の親>\osm-v\s44b1-X`。Phase B の動作確認と同じ checkout）。
- 実行したコマンド（順に 1 回ずつ。どちらも `Start-Process` で切り離して起動）:
  - (2) Play の検証: `pwsh -NoProfile -File tools/s44b1-content-units.ps1 -RunId cj1 -Head 6fe395ef19164a7ad2b2a040fcf369e61c87edbd`（2026-12-03T23:59:31Z 起動、最後の `case-end` は 2026-12-04T00:04:38Z、標準出力の最後の行は `done (run id cj1)`、標準エラーは空）。driver の process の終了コードは取っていない（切り離しの起動で保持しなかった）。
  - (1) 全 EditMode 回帰: `pwsh -NoProfile -File tools/run-tests.ps1 -OutputRoot <worktree>\TestResults\cj1-editmode`（空 filter。2026-12-04T00:04:51Z 起動、results.xml 00:34:49Z、runner の終了 00:35:04Z、marker `UNITY_TEST_RESULT` あり）。
- (1) の XML と step の生の値:
  - XML の root: `result="Passed"`、total 3180、passed 3116、failed 0、inconclusive 25、skipped 39。
  - Inconclusive の 25 件は全て `SampleGame.Tests.Rendering.Vfx` の名前空間（`VfxGraphBackendPlayTests` 18、`SeasonMajorEventPlayTests` 2、`LocalVfxEventPlayTests`・`VfxGraphRenderPlayTests`・`VfxScenePlayTests`（2）・`VfxSceneRenderPlayTests`）。Skipped の 39 件には `ContentUnitCases` の 4 件（`[Explicit]`）と `OverlayFromLocalEditsR8Tests.R8_PartialCheckout_PlansBuildsAndPlaysLikeR4` などが含まれる。
  - 収録の確認: `OneStarMaker.Tests.Editor.Build.Units.` の test case 55 件が XML にある。
  - step: `status=failed`、`exitCode` 1、`failure` は `Inconclusive のテストがあります` と `Unity process が正常終了しませんでした: 2` の 2 行。`process.exitCode` 2（Unity の log の末尾付近に `Test run completed. Exiting with code 2 (Failed). One or more tests failed.`）。`unity.log` の `error CS` 0 件。Unity は XML の約 7 秒後に自然に終わった（外から止めていない）。
- (2) の生の値（run `cj1`）:
  - `driver.jsonl` 29 行: `run-start` 1（`mode=run`、`commit` と checkout X の `head` が implementation head）、`case-start`・`in-use`（placed）・`test-run`・`restore`・`in-use`（cleared）・scenario の行・`case-end` が Build・Acquire・R1・R2 の各 1。4 つの `case-end` の `base` は全て `ok`、`failure` は空、試行は全て 1。4 つの `test-run` は全て `status=passed`、`total` 1、`stepIsCurrent` 真、`childExitCode` 0、`unityExitCode` 0、`terminationConfirmed` 真。4 つの `restore` は `gitStatusSame`・`headSame`・`indexClean` が全て真。R1・R2 の `patches` は `source-cutoff.patch`。証拠は `evidence/<case>/1/` に record 1 つずつ（`.missing.txt` は 0）。run の後の checkout X は clean で HEAD は implementation head。
  - 各 case の XML: 実行テスト名は `OneStarMaker.Tests.Editor.ContentUnits.ContentUnitCases.Build`・`.Acquire`・`.R1`・`.R2` が 1 件ずつ、どれも root `Passed`、total 1、failed 0。step は 4 つとも `status=passed`、exit 0、`process.exitCode` 0、`error CS` 0 件。4 つの Unity はどれも XML の後に自然に終わった（終了 stall は起きず、外から止めた process は無い。note は無い）。
  - `build.json`: `succeeded` 真、`problems`・`materializationIssues`・`selectionIssues`・`layoutIssues`・`buildIssues` は空、build 89,077 ms。revision `20261204T000038644Z-001470b01c7142fba8e035b912274f31`、索引の digest `9e3207c9a8ac6d9f87941905fa1916035b734773ebf3ce8328d33d3a256f468b`、bootstrap `Boot`、bootstrap の閉包 656,287 bytes、同じ bytes の file 12 件・1,794,596 bytes。単位（名前・親・索引の bytes・`content/` の実測の bytes・file 数・root）: `common`・なし・9,160・9,160・5・`Object|Boot:ProbeState|Full`、`Boot`・`common`・647,127・647,127・7・`Scene|Boot|Full`、`Group`・`Boot`・9,154・9,154・5・`Object|Group:GroupData|Full`、`U2`・`Boot`・664,402・664,402・9・`Scene|U2|Full` と `Object|U2:TexU2|Full`、`U1`・`Group`・664,376・664,376・9・`Scene|U1|Full` と `Object|U1:TexU1|Full`。複製の表は 1 行で、`Fixture/Boot/TexCommon.asset`（GUID `de433dcdae2ebb048ab82b9b63976363`）の単位が `U1`・`U2`。
  - `acquire.json`: 索引の digest は build の record と同じ値。root A（要求 `U1`）: 取得の前の読み口 `None`、`Acquired`、選んだ単位 `common`・`Boot`・`Group`・`U1`、取得の後の読み口 `Partial`（`U2=absent`）、`installed/` の directory は 4 つの単位の identity。照会は 4 つの単位の identity だけ。開いた相対 path は 35 件で、先頭の segment は `<revision>`（`revision.json` の 1 件）と 4 つの単位の identity だけ。root B（全 5 単位を要求）: `Acquired`、5 単位、取得の後の読み口 `Whole`、照会は 5 単位の identity。
  - `r1.json`（cache root A）: `completed` 真、`problems` 空。遮断の確認は 8 件とも `fileExists`・`metaExists` が偽、`existingAssetGuid` 空、`loadable` 偽、`assetPathFromGuid` は元の path。登録の直前の `installed/` は `Boot`・`Group`・`U1`・`common`、各 receipt の manifest の digest と索引の写しの digest は build の record の値と同じ文字列。登録した単位 `common`・`Boot`・`Group`・`U1`、登録の直前の native の一覧 0。Scene: `Boot`（`UnitProbe`、`boot`、101、Missing 0）、`U1`（`UnitProbe`、`u1`、201、Missing 0）。asset: `Boot:ProbeState`（`ProbeState`、`common-state`、11）、`Group:GroupData`（`ProbeState`、`group-data`、22）。texture: `SceneU1.material` の `TexCommon` 8×4・readable・pixel の hash `b5d3b5030a7f9e7a33609419a2a7c790c07806b3f7450a3908bec7d20b7c4a66`、`U1:TexU1` 4×4・hash `07b1aab0cae6d8d84015114d4ea2c00bc9317e7cef675d71d7534dc313195552`。同じ実体: `Boot:ProbeState`・`Group:GroupData` の両方で `sameInstance` 真、書いた 7001・7002 を probe の参照から読めた。要求: `U2`（Scene）と `U2:TexU2`（Object）はどちらも `succeeded` 偽、`ContentDirectoryException`、`EntryMissing`、message `The entry is in unit U2, which is not registered; acquire and register that unit.`。log の Error 0・Exception 0、`logMessages` 空。close の後の native の一覧 0。
  - `r2.json`（cache root B）: `completed` 真、`problems` 空。遮断の確認は 8 件とも file と `.meta` が無く、`existingAssetGuid` 空、`loadable` 偽、`assetPathFromGuid` は空。登録の直前の `installed/` は 5 単位、receipt と索引の写しの digest は build の record の値と同じ文字列。登録した単位 `common`・`Boot`・`Group`・`U2`・`U1`、登録の直前の native の一覧 0。Scene・asset・同じ実体の値は R1 と同じで、加えて Scene `U2`（`loaded` 真、`UnitProbe`、`u2`、301、Missing 0）。texture: `SceneU1.material` と `SceneU2.material` の `TexCommon` はどちらも 8×4 で R1 と同じ hash、`U1:TexU1` は R1 と同じ、`U2:TexU2` 4×8・hash `8c601dab41dc0dcd5388a0b2b3f979a9be8e6802f29f9593076dd55831bba2fd`。`requests` の欄は空の配列。log の Error 0・Exception 0、close の後の native の一覧 0。
  - 外部 root の `rec/` の 4 file は `evidence/` の写しと bytes が同じ（`cmp`）。外部 root（取得元 `o`、cache `a`・`b`、`rec/`）の file は 137 件。
- 保存した証拠と取得案内の状態: run の root（`driver.jsonl`・`scenario-run.json`・`base/`（step・results.xml・Unity の log・git の前後の原出力）・`evidence/`）、外部 root の `rec/` と全 file の一覧（相対 path・bytes・sha256）、全 EditMode の results.xml・step.json・unity.log と runner の標準出力、driver の標準出力・標準エラー、実行の note の 83 file を、1 つの bundle として `evidence stage` で固定した（task `s4-4b-1-content-unit-build`、base `4917bd9c` / head `6fe395ef`）。状態: ローカル固定済み（未昇格）。実行担当が別の process で `fetch` し、検証が通って 5 つの results.xml を読めることを確かめた。取得案内は owner の手元の取得案内の置き場と、実行担当の worktree の git 管理外の置き場にある。終了 stall の note は無い（止めた process が無いため）。原 file はこの worktree の `TestResults/` と外部 root にも残っている。
- 判定必須のうち未実行: なし（(1)・(2) とも GO 候補 head で 1 回ずつ実行した）。照合と判定は判断担当。
- 担当・モデル: 判定 C の実行担当（Anthropic の session。Phase B・発見 C とは別の session）。

### 判定 C の判断（判断担当、2026-12-04）

- 種別: 判定（判定 C の判断担当）。GO 候補 head は implementation head `6fe395ef19164a7ad2b2a040fcf369e61c87edbd`、base `4917bd9c`。判断担当の worktree の HEAD は引き継いだ commit `13b784a8`（implementation head からの差は本書だけ。`git diff --stat` で確かめた）。**結論: GO。判定 C 完了。** 高コスト証拠は無い（§5）ので、この head の C' が最終 C' になる。
- 使用した証拠の取得案内・状態: 実行担当の run の証拠（§0 の欄）と Phase A snapshot を、判断担当が別 process の `fetch` で取得した（どちらも passed、manifest と全 entry の検証つき）。取得した複製だけを読み、照合した。判定 evidence bundle と C' の blind bundle は、この 2 つから作って固定した（§0 の欄）。
- 構造適合: 構造の全体は発見 C の 1 回目（§7）が見ている。判断担当は、その後の差分（`BuildUnitLayout.cs` と単体テスト）を含めて次を自分で確かめた。`Scripts/` の下の `*.asmdef` の差分 0。asmdef の変更は probe の asmdef の追加と `OneStarMaker.Tests.Editor` の参照 1 つだけ（§3 のとおり）。`ContentTransportManifest.cs` の差分は install の request（`ContentInstallRequest`）に `ProtectedRevisions` を足しただけで、manifest の DTO の欄は変わらない。`BuildContentRoot.cs` と receipt（`ContentDeliveryFiles.cs`）の差分は 0。§4 で変えないとした file（`AbstractApplicationInitializer`・`ContentOrigin*`・`IndexedContentOrigin`・`ContentPinFile`・`PlayEntry*`・`SampleGame/`）の差分は 0。AC-N6 の grep（`SceneResource`・`ContentResolution`・`SceneDirector`・`SampleGame`）は、planner・索引・単位の取得・cache・検証・単位の build と publish の file でコメントの 1 件だけ（`BuildUnitLayout.cs:43`）。adapter（`SceneResourceUnitLayout.cs`）は SceneResourceMap を読む置き場（D-1）で、`ContentResolution`・`SceneDirector`・`SampleGame` の参照は 0。`pwsh tools/contract-audit.ps1` は errors 0、warnings 0（検査 1〜9。HEAD `13b784a8` で実行。code は implementation head と同じ）。
- 判定必須 (1) 全 EditMode 回帰（XML を判断担当が読み直した）: root `Passed`、total 3180、passed 3116、failed 0、inconclusive 25、skipped 39。Inconclusive は全て `SampleGame.Tests.Rendering.Vfx`（§5 の既知の 25 件。step の `failed` の原因もこれで、XML の root result で読む）。Skipped は全て `[Explicit]`（`ContentUnitCases` の 4 件、既存の `OverlayFromLocalEditsR8Tests` 2 件・`PlayerKindEndToEndTests` 13 件・`PlayerOverlayEndToEndTests` 20 件）。新しい単体テストは 77 件で全て Passed（`Units.BuildContentUnitsTests` 12、`BuildUnitPlannerTests` 17、`ContentUnitSessionTests` 15、`SceneResourceUnitLayoutTests` 11、`Distribution.ContentRevisionIndexTests` 12、`ContentUnitAcquisitionTests` 10）。既存の build・publish・install・登録・上書きの test は全て Passed（failed 0）。`unity.log` の `error CS` 0。
- 判定必須 (2) Play の検証の照合（§5 の照合 script の方式。判定 C の offline 実行）:
  - script は判断担当が凍結版の §2.4・§5 の導出の規則 (0)〜(10) から書き、`python -I`（資格情報・通信なし）で record の複製に対して実行した。script・合成の record・出力は判定 evidence bundle にだけ置く（git に入れない）。
  - fixture の固定値は implementation head の fixture の source から導いた: Scene の probe（`Boot` は `boot`・101、`SceneU1` は `u1`・201、`SceneU2` は `u2`・301）、asset（`ProbeState` は `common-state`・11、`GroupData` は `group-data`・22）、texture（`TexCommon` 8×4、`TexU1` 4×4、`TexU2` 4×8。pixel の hash は各 Texture2D の `_typelessdata`（RGBA32、mip 1）の bytes の SHA-256）、遮断の対象の 8 file の GUID（`.meta`）、`TexCommon` の GUID。record の値からは取っていない。
  - 合成の場合（Phase A snapshot の C-1〜C-17）: 合成の record は script の定数から作り、実の record からは作っていない。凍結した答えとの一致 17、不一致 0（C-1 は GO、C-2〜C-17 は NO-GO）。C-17 は決定記録（版 1）の 5 のとおり、在る asset として引けた（`existingAssetGuid` が空でない）record にした。
  - 実の record（run `cj1`、`rec/` の 4 file。`evidence/` の写しと bytes が同じことを `cmp` で確かめた）: 違反 0。規則ごとに、(0) 取得・R1・R2 の索引の digest と索引の写しの digest が build と同じで、R1・R2 の receipt の manifest の digest が build の単位の値と同じ。(1) root A の照会は `common`・`Boot`・`Group`・`U1` の単位の identity だけ、開いた 35 件は `<revision>/revision.json` とその 4 単位の下だけ。(2) R1 の installed と登録は `{common, Boot, Group, U1}`、取得の読み口は `None` → `Partial`（`U2=absent`）。R2 は全 5 単位で `Whole`。(3)(9) Scene・asset・texture の値は全て固定値と同じ（R1 と R2 の `TexCommon` も同じ固定値）。(4) `Boot:ProbeState`・`Group:GroupData` とも同じ実体で、書いた値を probe から読めた。(5) R1 の `U2` と `U2:TexU2` は `EntryMissing`（理由に `U2`）、R2 は `U2` の Scene と `TexU2` が読めた。(6) R1・R2 とも Error・Exception 0、登録の直前と close の後の native の一覧 0。(7) 単位ごとの索引の bytes は実測の bytes と同じ、複製の表の `TexCommon` は `U1`・`U2` の 2 単位、bootstrap の閉包 656,287 = `Boot` 647,127 + `common` 9,160。(8) 4 file が在る。(10) R1・R2 とも 8 件で `existingAssetGuid` が空、load できない、file と `.meta` が無い（R1 の `assetPathFromGuid` は元の path、R2 は空）。
  - record に依らない突き合わせ（外部 root の file 一覧 `listing.tsv` の bytes と sha256）: 取得元の `revision.json` の sha256 が build の索引の digest と同じ。各単位の `transport.json` の sha256 が build の manifest の digest と同じ。取得元の各単位の `content/` の file の size の和が索引の bytes と同じ。cache root A の `installed/` は 4 単位の identity だけで、cache root A のどこにも `U2` の identity の file は無い（N1）。cache root B は 5 単位。
  - Unity の log を直接読んだ結果（R1・R2 の case の `unity.log`）: `Exception` の語は 23 件とも Addressables の stack trace の引数の型名（`System.Exception`）で、Error・Exception の message は 0 件。warning はある（audio listener の重複など）が、(d) は Error・Exception だけを数える。
  - driver: 4 case とも試行 1、`test-run` は passed・total 1・終了コード 0・終了確認、`restore` は 3 項目とも真、`case-end` は `ok`。checkout X の HEAD は implementation head。R1・R2 に遮断の patch を当てた。
- 受け入れ条件の判定（全て満たす）: AC-P1a・AC-N2a（planner と adapter の単体テスト）、AC-P1b（`UnitBuild_CallsTheAdapterOncePerUnit…`・`ThirdUnitFailure_…`・`UnremovablePublishedUnit_…`）、AC-P1c（`PublishUnits_WritesTheIndex…`・`…TwiceFromTheSameResult…`・`…RejectsIncrementalOverlayAndSingleDirectoryResults`）、AC-P1d（`…DifferentUnitAlreadyPublished_FailsWithoutTheIndex` が 2 つ目の単位の公開の失敗で索引を公開しないこと、`…RetryIntoTheSameRoot…`、`…IndexEntriesThatDisagree…`）、AC-P2（`ContentRevisionIndexTests` 12 件）、AC-P3a〜e（`ContentUnitAcquisitionTests` 10 件と `EvictedAncestorAfterVerification_…`。索引の写しを使用量に数えることは `TreeBytes` が `indexes` を含めて確かめる）、AC-N3a（`UnitDirectories_CannotBeRegistered…`・`MismatchedIndexCopyOrReceipt_…`（予約の中の再検証の前に receipt を書き換える (iv) を含む）・`RootChecksAfterNativeRegistration_…`）、AC-N4a（既存の test が全て Passed、manifest の DTO と `BuildContentRoot` の欄の差分 0。決定記録（版 1）の読み方 (b)）、AC-N4b、AC-N5、AC-N6（上の構造適合）、AC-N7、AC-N8a（決定記録（版 1）の読み方 (a)）、AC-N8b、AC-N9 は全 EditMode 回帰の上の test が Passed。AC-P4・AC-N2b・AC-N2c・AC-P4c・AC-P5・AC-P3a の実行時の部分は上の照合で満たす。§2.3 の不変条件に違反する観測は無い。§2.7 の NO-GO の条件（`common` の root の実体が分かれる）は起きていない。
- 決定記録（版 1）の 5（§5 の (10) の読み）への異議: **なし。** 理由: (10) が守るのは AC-P4 の「payload の source が読めない状態」で、`existingAssetGuid` が空（在る asset として引けない）、load できない、file と `.meta` が無い、の 3 つはその状態を直接見る。`GUIDToAssetPath` は、この run でも R1 で元の path、R2 で空を返し、file の有無と関係なく変わるので、有無の判定に使えない。読み方は (10) を緩めておらず、source が読める record を合格にする道を作らない（C-17 は 3 つのどれが崩れても NO-GO）。決定記録（版 1）の他の項目と読み方 (a)(b) にも異議は無い。
- 動作確認の record（`b1-check3`）は B の session の観測なので、判定の入力にしていない。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings: 発見 C の 1〜3 のまま。判定 C の新しい finding は無い。
- 実行したテストコマンド: 判定 C の実行担当の (1)・(2)（上の「判定 C の実行」）。判断担当は Unity を起動していない。
- 判定必須のうち未実行: なし。
- 未確認事項: (a) HTTP の取得元に単位の location を渡す経路（N1 の未確認。§2.3）は測っていない（検証は Local の取得元）。(b) GO は Domain Reload 有効の Play と reload をまたぐ寿命の安全を示さない（§2.7 の成立の範囲）。(c) §2.3 の (c)（保証しない側）は判定の対象外。
- 担当・モデル: 判定 C の判断担当（Anthropic の session。Phase B・発見 C・実行担当とは別の session）。Phase B と同じ系列の model なので `独立性制約あり`（owner が受容した運用）。

### 発見 C の再レビュー（Phase D の前の外部レビューによる差し戻しの修正、2026-12-04）

- 種別: 発見（再レビュー。C' の後の差し戻しの 1 巡目、上限 3）。対象は前の implementation head `6fe395ef` から新しい implementation head `522b9abbbc6081812ceacbb00734af184987b5df` までの差分（製品の code は `ContentUnitAcquisition.cs`・`ContentCacheStore.Units.cs`・`SceneResourceUnitLayout.cs`、test は `ContentUnitAcquisitionTests.cs`・`SceneResourceUnitLayoutTests.cs`・`ContentUnitCases.cs`）。照らした物は §0 の「Phase D の前の外部レビューの採否」の 2 件と、PR #238 の 2026-12-04T03:13Z のコメント（外部レビューの本文）。worktree の HEAD は引き継いだ commit `522b9abb` で、§0 の票の SHA と一致した。**結論: 差し戻し無し。** 2 件はどちらも解消した。GO の判定はしていない（発見 C の役割の外）。
- 使用した evidence bundle の取得案内・状態: 未生成（同じ PC の commit から diff を直接読んだ）。
- 採否 1（索引の写しを予算と成功の判定に入れる）: **解消。**
  - 予算: `WriteRevisionIndex` は cache の transaction の中で、書く前に `MakeRoom(bytes, budget, null, 組の単位の key)` で写しの bytes を予約する。`MakeRoom` は `MeasureManagedBytes`（`installed`・`staging`・`tombstone`・`indexes`）に要求の bytes を足して予算と比べ、足りなければ保護の外の revision を追い出し、それでも足りなければ `BudgetUnsatisfied` を投げる。install の予約（`EnsureCapacityUnsafe`）と同じ関数・同じ規則で、外部レビューの「既存 installer の規則と合わせる」に合う。旧い写しを置き換える時は旧い写しが使用量に入ったまま新しい bytes を足して比べるので、置き換えの瞬間の実使用量も予算に収まる。保護の key は `set + "\n" + 単位の identity` で、install の保護（`EnsureCapacityUnsafe`）と同じ形。追い出しは組の単位を消さず、組の外の同じ revision の単位（例えば前に取った `U2`）は消しうるが、組の成否に関わらず、その revision の写しは単位が残る間は消えない（`RemoveRevisionIndexIfLastUnitUnsafe`）。新しい寿命・lock は無い（D-7 の保護の範囲のまま）。
  - 成功の判定: `Finish` は写しを置けなかった時（`ContentDeliveryException` か戻り値 false）に `Acquired` を `Incomplete` に替え、理由に失敗の code と「同じ索引の digest で取り直す」を書く。他の失敗の状態は理由への追記だけ。install 済みの単位は消さない（外部レビューの「部分取得の payload を消す必要はない」のとおり）。`Execute` が IO・権限の例外を `IoFailure` に包むので、写しの書き込みの失敗が `ContentDeliveryException` の外へ漏れて `Acquired` のまま返る道は無い。
  - 同じ bytes の写しを書き直さない分岐（取り直しで余分な空きを求めない）は、既に写しが使用量に入っているので予算の不変条件を崩さない。写しは読む側が常に pin した digest で照合し直す（D-6）ので、この分岐が写しを根拠にすることも無い。
  - test: 外部レビューが推奨した境界の正例（`BudgetHoldingTheUnitsAndTheIndexCopy_Acquires`。成功の後の実使用量 ≦ 予算と、取り直しの成功を含む）、境界の負例（`BudgetHoldingOnlyTheUnits_IsNotAcquired`。`Incomplete`・`BudgetUnsatisfied`、単位は残り写しは無い、写しの入る予算での取り直しで `Acquired`）、保存の失敗の負例（`IndexCopyThatCannotBeWritten_IsNotAcquired`。`IoFailure`）がある。`OwnInstalls_DoNotEvictUnitsOfTheSameSet` の予算は「単位 ＋ 1」から「単位 ＋ 写し」に直り、外部レビューの指摘した食い違いが消えた。大きさは別の cache root で測り（`TrialSizes`）、写しの大きさが索引の bytes と同じことも確かめている。
  - **`Incomplete` の意味を広げた判断: 採用。** 理由: (1) D-7 の成功は「選んだ組が installed で、登録に使える」ことで、D-6 は写しが無ければ登録の検証が「索引が無い」で止めると書くので、写しの無い組は D-7 の意味で揃っていない。既存の `Incomplete`（読み直しで組が欠けた）と同じ「単位の取得は全て通ったが組を登録に使える形で揃えられなかった」の部類で、直し方（同じ索引の digest で取り直す）も同じ。(2) 新しい値を足すと公開の enum に member が増える（公開 API の追加）が、呼び手の取る行動は変わらない。区別の要る呼び手は理由の文の失敗の code（`BudgetUnsatisfied`・`IoFailure`）で読める。(3) 製品の code に `ContentUnitAcquisitionState.Incomplete` で分岐する呼び手は無い（grep。`IsSuccess` は `Acquired` だけを真にするまま）。凍結した受け入れ条件は `Incomplete` の名前や意味を固定していない（AC-P3a〜e は成功を返さないことと、取り直しで揃うことを求める）。状態・所有者・寿命・fail-closed の契約を変えないので B 適応の範囲。
- 採否 2（空の host root の拒否）: **解消。** `SceneResourceUnitLayoutInput` の constructor が空の列を `ArgumentException`（`hostRoots`、理由つき）で拒む。D-1 の「host の asset の root の folder（1 つ以上）」のとおり。空でない列に不正な folder（空文字・`Assets/` の外・`..`）があれば、既存の `Folder` が `InvalidFolder` の issue にするので、有効な host root が 0 個のまま issue 無しで通る道は無い。test は `EmptyHostRoots_AreRejectedWithAReason` の 1 件で、外部レビューの「空入力の単体テスト 1 件」のとおり。C' の 1 巡目の findings 2（§8。移送としていた物）はこの修正で閉じる。
- 任意の §8 の findings 3（`ContentUnitCases` の `probe?.`）: `probe != null ? ... : null` に直った。偽 null の形が消え、生きた object では値が同じ。発見 C の 1 回目の後続 3 もこれで閉じる。
- §6 の「Play の検証を取り直さない」判断: **採用（B の動作確認として）。** 理由: Play の取得の case の予算は 4 GiB で、写しの予約は追い出しも失敗も起こさない。fixture の host root は 1 つ。どのみち判定 C が新しい head で Play の検証を取り直す。
- 構造適合: 製品の `Scripts/` の下の `*.asmdef` の差分 0。公開の型と member の追加・削除は無い（doc comment だけ）。`WriteRevisionIndex` は internal のまま引数を足した（呼び手は `ContentUnitAcquisition` の 1 箇所と test）。変更は 3 file に閉じ、責務の配置（取得は Distribution、予算は cache の transaction、folder の検査は adapter）は §3 のまま。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings: 発見 C の 1 回目の 1・2 のまま（3 は上で閉じた）。新しい finding は無い。
  - 観測（finding にしない）: `WriteRevisionIndex` は `protectedRevisions` の null を transaction の中で投げるので、`Execute` が `ArgumentException` として `IoFailure` に包む。呼び手は常に非 null を渡す internal の口で、振る舞いは fail-closed のまま。
- 機械検査: `pwsh tools/contract-audit.ps1` は errors 0、warnings 0（検査 1〜9）。差分の `.cs` 6 file は全て `#nullable enable` で始まる。`record`・`Task.Delay`・`Thread.Sleep`・`ZLogger` の追加は 0。
- 実行したテストコマンドと `-Filter`: §7 の 1 回目と同じ `pwsh tools/run-tests.ps1 -Filter 'OneStarMaker\.Tests\.Editor\.Build\.Units\.|OneStarMaker\.Tests\.BuildContent\.|OneStarMaker\.Tests\.Editor\.Build\.(ContentDirectorySessionTests|ContentOverlaySessionTests|BuildContentFullModeTests|ContentPurposeIndexPublishTests)\.'`（sandbox の外、2026-12-04T03:41Z〜03:56Z、HEAD `522b9abb`、invocation `d0588174`）。理由: 修正箇所（取得・cache・adapter の単体テスト）と、影響しうる既存の経路（install・追い出し・宣言の無い build・publish・session）を同じ集合で確かめるため。
- テスト結果: XML は total 633、passed 633、failed 0、inconclusive 0、skipped 0、root result `Passed`。step は `status=passed`、exit 0、`failure` は空、`process.exitCode` 0、`unity.log` の `error CS` 0 件。Unity は XML の後に自然に終わった（終了 stall は起きていない）。class の内訳: `ContentUnitAcquisitionTests` 13、`SceneResourceUnitLayoutTests` 12、`BuildContentUnitsTests` 12、`BuildUnitPlannerTests` 17、`ContentUnitSessionTests` 15（全て passed。足した 4 件と直した 2 件を含む）。保存先・状態: この PC の発見 C の worktree の `TestResults/` の下の invocation の directory（`results.xml`・`unity.log`・`step.json`）。未保存（判定の入力にはしない）。
- 判定必須のうち未実行: 全て（全 EditMode 回帰、Play の検証の `[Explicit]` の case）。判定 C が新しい GO 候補 head で行う。
- 未確認事項: 判定 C の判断（1 回目）の (a)〜(c) のまま。
- 担当・モデル: 発見 C の担当（Anthropic の session。前の発見 C・判定 C・C' とは別の session）。Phase B と同じ model なので `独立性制約あり`（owner が受容した運用）。判断と実行は同じ担当。

### 判定 C の実行（実行担当、2 回目、2026-12-04）

- 種別: 判定 C の実行担当（2 回目。§0 の票の担当の分け方のとおり）。§5 の判定必須テスト (1)・(2) を新しい GO 候補 head で実行し、生の観測と証拠の状態だけを書く。合否・GO の判定、照合 script、Phase A snapshot の閲覧はしていない。§7 の決定記録と発見 C の所見には依拠していない。旧 head `6fe395ef` の run `cj1` は使っていない。
- 対象: GO 候補 head は implementation head `522b9abbbc6081812ceacbb00734af184987b5df`。実行担当の worktree の HEAD は引き継いだ commit `f48a76d9`（起動指示の SHA と一致、clean。implementation head は祖先で、差は本書だけ（`git diff --stat`）。PR #238 の状態ブロックの `引き継ぐ commit`・implementation base / head も一致）。driver には `-Head` で implementation head を渡し、検証用の checkout X は基盤が implementation head へ切り替えた（`driver.jsonl` の `run-start` の `action=switch`、`commit` と `head` が implementation head）。
- 環境: 同じ PC、Unity 6000.6.9f1、`-nographics` の batch、sandbox の外。開始時に Unity の process は 0。checkout X は基盤の既定の置き場（1 回目と同じ checkout）。
- 実行したコマンド（順に 1 回ずつ。どちらも `Start-Process` で切り離して起動）:
  - (2) Play の検証: `pwsh -NoProfile -File tools/s44b1-content-units.ps1 -RunId cj2 -Head 522b9abbbc6081812ceacbb00734af184987b5df`（2026-12-04T04:01:14Z 起動、最後の `case-end` は 04:22:24Z、標準出力の最後の行は `done (run id cj2)`、標準エラーは空）。driver の process の終了コードは取っていない（切り離しの起動で保持しなかった）。
  - (1) 全 EditMode 回帰: `pwsh -NoProfile -File tools/run-tests.ps1 -OutputRoot <worktree>\TestResults\cj2-editmode`（空 filter。04:22:43Z 起動、results.xml 04:51:24Z、step の `endedAt` 04:51:27Z、runner の標準出力に marker `UNITY_TEST_RESULT` あり、標準エラーは空）。
- (1) の XML と step の生の値:
  - XML の root: `result="Passed"`、total 3184、passed 3120、failed 0、inconclusive 25、skipped 39。
  - Inconclusive の 25 件は全て `SampleGame.Tests.Rendering.Vfx` の名前空間（`VfxGraphBackendPlayTests` 18、`SeasonMajorEventPlayTests` 2、`VfxScenePlayTests` 2、`LocalVfxEventPlayTests`・`VfxGraphRenderPlayTests`・`VfxSceneRenderPlayTests` 各 1）。Skipped の 39 件は `PlayerOverlayEndToEndTests` 20、`PlayerKindEndToEndTests` 13、`ContentUnitCases` 4、`OverlayFromLocalEditsR8Tests` 2。
  - 収録の確認: `OneStarMaker.Tests.Editor.Build.Units.` の test case 56 件（`BuildUnitPlannerTests` 17、`ContentUnitSessionTests` 15、`BuildContentUnitsTests` 12、`SceneResourceUnitLayoutTests` 12）と、`Distribution.ContentUnitAcquisitionTests` 13・`Distribution.ContentRevisionIndexTests` 12 が XML にあり、この 81 件の result は全て `Passed`。
  - step: `status=failed`、`exitCode` 1、`failure` は `Inconclusive のテストがあります` と `Unity process が正常終了しませんでした: 2` の 2 行。`process.exitCode` 2（Unity の log に `Test run completed. Exiting with code 2 (Failed). One or more tests failed.`）。`unity.log` の `error CS` 0 件。Unity は XML の約 3 秒後に自然に終わった（外から止めていない）。
- (2) の生の値（run `cj2`）:
  - `driver.jsonl` 29 行: `run-start` 1、`case-start`・`in-use`（placed）・`test-run`・`restore`・`in-use`（cleared）・scenario の行・`case-end` が Build・Acquire・R1・R2 の各 1。4 つの `case-end` の `base` は全て `ok`、`failure` は空、試行は全て 1。4 つの `test-run` は全て `status=passed`、`total` 1、`stepIsCurrent` 真、`childExitCode` 0、`unityExitCode` 0、`terminationConfirmed` 真。4 つの `restore` は `gitStatusSame`・`headSame`・`indexClean` が全て真。R1・R2 の `patches` は `source-cutoff.patch`。証拠は `evidence/<case>/1/` に record 1 つずつ。run の後の checkout X は clean で HEAD は implementation head。
  - 各 case の XML: 実行テスト名は `OneStarMaker.Tests.Editor.ContentUnits.ContentUnitCases.Build`・`.Acquire`・`.R1`・`.R2` が 1 件ずつ、どれも root `Passed`、total 1、failed 0。step は 4 つとも `status=passed`、exit 0、`process.exitCode` 0、`error CS` 0 件。
  - **終了 stall（Build の case）:** Build の case の Unity（PID 36876）は results.xml（04:03:31Z、`Passed` 1/1）の後に終わらず、thread 数 1 で CPU 時間が増え続けた。`tools/Harness/README.md` の停止規則で所有（command line が checkout X の project、作成 04:01:18Z は driver の起動の後、親はこの run の `run-tests.ps1` の pwsh）を確かめ、04:19:59Z に CIM の `Terminate` で止めた。この case の step と `test-run` の exit 0 は外から止めた結果で、自然終了ではない（README のとおり）。note は run の証拠の `notes/exit-stall-Build.md`。原因の調査はしていない。Acquire・R1・R2 の Unity は XML の後に自然に終わった（外から止めた process は無い）。
  - `build.json`: `succeeded` 真、`problems`・`materializationIssues`・`selectionIssues`・`layoutIssues`・`buildIssues` は空、build 93,232 ms。revision `20261204T040157418Z-471e0ecb8dc444b4ad14557174b805b4`、索引の digest `b6eac85070d41a8664fd7be41c043b8b5cb788503f45ccdd4ceb71ed2c3262c5`、bootstrap `Boot`、bootstrap の閉包 656,287 bytes、同じ bytes の file 12 件・1,794,596 bytes。単位（名前・親・manifest の digest の先頭・索引の bytes・`content/` の実測の bytes・file 数・root）: `common`・なし・`4cf30e30`・9,160・9,160・5・`Object|Boot:ProbeState|Full`、`Boot`・`common`・`9941ff2a`・647,127・647,127・7・`Scene|Boot|Full`、`Group`・`Boot`・`f5e54380`・9,154・9,154・5・`Object|Group:GroupData|Full`、`U2`・`Boot`・`d3b51e9b`・664,401・664,401・9・`Scene|U2|Full` と `Object|U2:TexU2|Full`、`U1`・`Group`・`3d8d39e2`・664,375・664,375・9・`Scene|U1|Full` と `Object|U1:TexU1|Full`。複製の表は 1 行で、`Fixture/Boot/TexCommon.asset`（GUID `de433dcdae2ebb048ab82b9b63976363`）の単位が `U1`・`U2`。
  - `acquire.json`: 索引の digest は build の record と同じ文字列。root A（要求 `U1`）: 取得の前の読み口 `None`、`Acquired`（理由 `Acquired common, Boot, Group, U1.`）、選んだ単位 `common`・`Boot`・`Group`・`U1`、取得の後の読み口 `Partial`（`U2=absent`）、`installed/` の directory は 4 つの単位の identity。照会は 4 つの単位の identity だけ。開いた相対 path は 35 件で、先頭の segment は `<revision>`（`<revision>/revision.json` の 1 件）と 4 つの単位の identity だけ。root B（全 5 単位を要求）: `Acquired`、5 単位、取得の後の読み口 `Whole`、照会は 5 単位の identity、開いた相対 path は 46 件。
  - `r1.json`（cache root A）: `completed` 真、`problems` 空。遮断の確認は 8 件とも `fileExists`・`metaExists` が偽、`existingAssetGuid` 空、`loadable` 偽、`assetPathFromGuid` は元の path。登録の直前の `installed/` は `Boot`・`Group`・`U1`・`common`、各 receipt の manifest の digest は build の record のその単位の値と同じ文字列、索引の写しの digest は索引の digest と同じ文字列。登録した単位 `common`・`Boot`・`Group`・`U1`、登録の直前の native の一覧 0。Scene: `Boot`（`UnitProbe`、`boot`、101、Missing 0）、`U1`（`UnitProbe`、`u1`、201、Missing 0）。asset: `Boot:ProbeState`（`ProbeState`、`common-state`、11）、`Group:GroupData`（`ProbeState`、`group-data`、22）。texture: `SceneU1.material` の `TexCommon` 8×4・readable・pixel の hash `b5d3b5030a7f9e7a33609419a2a7c790c07806b3f7450a3908bec7d20b7c4a66`、`U1:TexU1` 4×4・hash `07b1aab0cae6d8d84015114d4ea2c00bc9317e7cef675d71d7534dc313195552`。同じ実体: `Boot:ProbeState`・`Group:GroupData` の両方で `sameInstance` 真、書いた 7001・7002 を probe の参照から読めた。要求: `U2`（Scene）と `U2:TexU2`（Object）はどちらも `succeeded` 偽、`ContentDirectoryException`、`EntryMissing`、message `The entry is in unit U2, which is not registered; acquire and register that unit.`。log の Error 0・Exception 0、`logMessages` 空。close の後の native の一覧 0。
  - `r2.json`（cache root B）: `completed` 真、`problems` 空。遮断の確認は 8 件とも file と `.meta` が無く、`existingAssetGuid` 空、`loadable` 偽、`assetPathFromGuid` は空。登録の直前の `installed/` は 5 単位、receipt と索引の写しの digest は build の record の値と同じ文字列。登録した単位 `common`・`Boot`・`Group`・`U2`・`U1`、登録の直前の native の一覧 0。Scene・asset・同じ実体の値は R1 と同じで、加えて Scene `U2`（`loaded` 真、`UnitProbe`、`u2`、301、Missing 0）。texture: `SceneU1.material` と `SceneU2.material` の `TexCommon` はどちらも 8×4 で R1 と同じ hash、`U1:TexU1` は R1 と同じ、`U2:TexU2` 4×8・hash `8c601dab41dc0dcd5388a0b2b3f979a9be8e6802f29f9593076dd55831bba2fd`。`requests` の欄は空の配列。log の Error 0・Exception 0、close の後の native の一覧 0。
  - 外部 root の `rec/` の 4 file は `evidence/` の写しと bytes が同じ（`cmp`）。外部 root（取得元 `o`、cache `a`・`b`、`rec/`）の file は 137 件。
- 保存した証拠と取得案内の状態: run の root（`driver.jsonl`・`scenario-run.json`・`base/`（step・results.xml・Unity の log・git の前後の原出力）・`evidence/`・`notes/`（終了 stall の note））、外部 root の `rec/` と全 file の一覧（相対 path・bytes・sha256）、全 EditMode の results.xml・step.json・unity.log と runner の標準出力・標準エラー、driver の標準出力・標準エラー、実行の note の 84 file を、1 つの bundle として `evidence stage` で固定した（task `s4-4b-1-content-unit-build`、base `4917bd9c` / head `522b9abb`）。状態: ローカル固定済み（未昇格）。実行担当が別の process で `fetch` し、検証が通って 84 file と 5 つの results.xml を読めることを確かめた。取得案内は owner の手元の取得案内の置き場と、実行担当の worktree の git 管理外の置き場にある（1 回目の案内とは別の file）。原 file はこの worktree の `TestResults/` と外部 root にも残っている。
- 判定必須のうち未実行: なし（(1)・(2) とも GO 候補 head で 1 回ずつ実行した）。照合と判定は判断担当。
- 担当・モデル: 判定 C の実行担当（Anthropic の session。Phase B・発見 C・1 回目の判定 C とは別の session）。

### 判定 C の判断（判断担当、2 回目、2026-12-04）

- 種別: 判定（判定 C の判断担当、2 回目）。GO 候補 head は implementation head `522b9abbbc6081812ceacbb00734af184987b5df`、base `4917bd9c`。判断担当の worktree の HEAD は引き継いだ commit `9d79dbaf`（起動指示の SHA と一致、clean。implementation head は祖先で、差は本書だけ（`git diff --stat`）。PR #238 の状態ブロックの `引き継ぐ commit`・implementation base / head も一致）。**結論: GO。判定 C 完了。** 高コスト証拠は無い（§5）ので、この head の C' が最終 C' になる。旧 head `6fe395ef` の run `cj1`・判定 evidence bundle・C' の blind bundle は使っていない。
- 使用した証拠の取得案内・状態: 実行担当の run の証拠（2 回目、§0 の欄）と Phase A snapshot を、判断担当が別 process の `fetch` で取得した（どちらも passed）。取得した複製だけを読み、照合した。判定 evidence bundle と C' の 2 巡目の blind bundle は、この 2 つと固定 diff から作って固定した（§0 の欄）。
- 構造適合: 前の head からの差分（製品の code は `ContentUnitAcquisition.cs`・`ContentCacheStore.Units.cs`・`SceneResourceUnitLayout.cs`）を判断担当が読んだ。
  - `Scripts/` の下の `*.asmdef` の差分 0。公開の型と member の追加・削除 0（`ContentUnitAcquisitionState` の値は同じで doc comment だけ。`WriteRevisionIndex` は internal のまま引数を足した）。
  - `Finish` は索引の写しを置けない時（例外か false）に `Acquired` を `Incomplete` に替え、install 済みの単位は消さない。`anyInstalled` は `AlreadyInstalled` でも真になるので、単位が全て在る取り直しでも写しを置く。`Acquired` を返す時に写しが無い道は無い。写しの予約は install と同じ `MakeRoom` で、組の単位を保護する。
  - 空の host root の列は constructor が `ArgumentException` で拒む（D-1 の「1 つ以上」）。
  - どれも D-1・D-6・D-7 の凍結の形のままで、状態・所有者・寿命・依存を足していない。base から head の差分の他の file は 1 回目の判断担当の確認（上の「判定 C の判断」）の時から変わっていない。
  - `pwsh tools/contract-audit.ps1` は errors 0、warnings 0（検査 1〜9）。`pwsh tools/docs-audit.ps1` は errors 0、warnings 3（検査 3 の「§7 と §8 が両方埋まっている」で、本書を含む 3 件）。どちらも HEAD `9d79dbaf` で実行した（code は implementation head と同じ）。
- 判定必須 (1) 全 EditMode 回帰（XML を判断担当が読み直した）: root `Passed`、total 3184、passed 3120、failed 0、inconclusive 25、skipped 39。
  - Inconclusive は全て `SampleGame.Tests.Rendering.Vfx`（§5 の既知の 25 件。step の `failed` と Unity の終了コード 2 の原因もこれで、§5 のとおり XML の root result で読む）。Skipped は全て `[Explicit]`（`ContentUnitCases` 4、`OverlayFromLocalEditsR8Tests` 2、`PlayerKindEndToEndTests` 13、`PlayerOverlayEndToEndTests` 20）。`unity.log` の `error CS` 0。
  - 単位の単体テストは 81 件で全て Passed（`Units.BuildContentUnitsTests` 12、`BuildUnitPlannerTests` 17、`ContentUnitSessionTests` 15、`SceneResourceUnitLayoutTests` 12、`Distribution.ContentRevisionIndexTests` 12、`ContentUnitAcquisitionTests` 13）。修正で足した・直した `BudgetHoldingTheUnitsAndTheIndexCopy_Acquires`・`BudgetHoldingOnlyTheUnits_IsNotAcquired`・`IndexCopyThatCannotBeWritten_IsNotAcquired`・`OwnInstalls_DoNotEvictUnitsOfTheSameSet`・`NoUnitInstalled_LeavesNoIndexCopy`・`EmptyHostRoots_AreRejectedWithAReason` を含む。既存の build・publish・install・登録・上書きの test は全て Passed。
- 判定必須 (2) Play の検証の照合（§5 の照合 script の方式。判定 C の offline 実行）:
  - script: 1 回目の判断担当の script を写して使った。凍結版の導出の規則 (0)〜(10) との対応は判断担当が block ごとに確かめた（(2) は installed の集合を R1・R2 の record から、読み口の答えを取得の record から読む（§5.4 の読みの確定）。(10) は決定記録（版 1）の 5 の 3 つの欄で読む）。変えたのは、外部 root の file 一覧の行の先頭の `./` を外すことだけ。`python -I`（資格情報・通信なし）で record の複製に対して実行した。script・合成の record・出力は判定 evidence bundle にだけ置く（git に入れない）。
  - fixture の固定値は implementation head の fixture の source から判断担当が導き直した（fixture は `6fe395ef` から変わっていない）: Scene の probe（`Boot` は `boot`・101、`SceneU1` は `u1`・201、`SceneU2` は `u2`・301）、asset（`ProbeState` は `common-state`・11、`GroupData` は `group-data`・22）、texture（`TexCommon` 8×4、`TexU1` 4×4、`TexU2` 4×8。形式 4（RGBA32）・mip 1 の `_typelessdata` の bytes の SHA-256）、遮断の対象の 8 file の GUID（`.meta`）、`TexCommon` の GUID。record の値からは取っていない。
  - 合成の場合（Phase A snapshot の C-1〜C-17）: 合成の record は script の定数から作った。凍結した答えとの一致 17、不一致 0（C-1 は GO、C-2〜C-17 は NO-GO）。
  - 実の record（run `cj2`、外部 root の `rec/` の 4 file。`evidence/` の写しと bytes が同じことを `cmp` で確かめた）: 違反 0。
    - (0) 取得・R1・R2 の索引の digest と、R1・R2 の索引の写しの digest が build と同じ。R1・R2 の receipt の manifest の digest が build の単位の値と同じ。
    - (1) root A の照会は `common`・`Boot`・`Group`・`U1` の単位の identity だけ。開いた 35 件は `<revision>/revision.json` とその 4 単位の下だけ。
    - (2) R1 の installed と登録は `{common, Boot, Group, U1}`、取得の読み口は `None` → `Partial`（`U2=absent`）。R2 は 5 単位で `Whole`。
    - (3)(9) Scene・asset・texture の値は全て固定値と同じ（R1 と R2 の `TexCommon` も同じ固定値）。
    - (4) `Boot:ProbeState`・`Group:GroupData` とも同じ実体で、書いた値を probe から読めた。
    - (5) R1 の `U2` と `U2:TexU2` は `EntryMissing`（理由に `U2`）。R2 は `U2` の Scene と `TexU2` が読めた。
    - (6) R1・R2 とも Error・Exception 0、登録の直前と close の後の native の一覧 0。
    - (7) 単位ごとの索引の bytes は実測の bytes と同じ。複製の表の `TexCommon` は `U1`・`U2` の 2 単位。bootstrap の閉包 656,287 = `Boot` 647,127 + `common` 9,160。
    - (8) 4 file が在る。(10) R1・R2 とも 8 件で `existingAssetGuid` が空、load できない、file と `.meta` が無い。
  - record に依らない突き合わせ（外部 root の file 一覧の bytes と sha256）: 取得元の `revision.json` の sha256 が build の索引の digest と同じ。各単位の `transport.json` の sha256 が build の manifest の digest と同じ。取得元の各単位の `content/` の size の和が索引の bytes と同じ。cache root A の `installed/` は 4 単位の identity だけで、cache root A のどこにも `U2` の identity の file は無い（N1）。cache root B は 5 単位。
  - Unity の log（Acquire・R1・R2 の case の `unity.log`）: Error・Exception の行 0、`error CS` 0。
  - driver: 4 case とも試行 1、`test-run` は passed・total 1・終了コード 0・終了確認、`restore` は 3 項目とも真、`case-end` は `ok`。checkout X の HEAD は implementation head。R1・R2 に遮断の patch を当てた。
  - **Build の case の終了 stall の扱い:** Unity は results.xml（`Passed` 1/1）と record を書いた後に終わらず、実行担当が Harness README の停止規則で止めた（note は run の証拠）。この case の step と `test-run` の exit 0 は合否に使っていない（README のとおり、自然終了の証拠にならない）。判定に使ったのは、止める前に完成した build の record と、取得元に公開された file である。後者は自然に終わった Acquire が索引の digest と単位の manifest の digest で検証して install し、R1・R2 がそれを登録して読んだ。上の file 一覧の突き合わせも build の record と一致した。§5 の (2) の合否は record の照合で決まり、process の自然終了を条件にしていない。
- 受け入れ条件の判定（全て満たす）:
  - 全 EditMode 回帰の上の test が Passed: AC-P1a〜d、AC-P2、AC-P3a〜e、AC-N2a、AC-N3a、AC-N4a（決定記録（版 1）の読み方 (b)）、AC-N4b、AC-N5、AC-N6（上の構造適合と 1 回目の確認）、AC-N7、AC-N8a（決定記録（版 1）の読み方 (a)）、AC-N8b、AC-N9。test 名と条件の対応は 1 回目の判断担当の対応のとおりで、その test は全て新しい XML に在り Passed。
  - 修正の後の AC-P3c・AC-P3e: `BudgetHoldingOnlyTheUnits_IsNotAcquired`（4 つの単位の bytes ちょうどの予算で成功を返さず、install 済みの単位を消さない）、`BudgetHoldingTheUnitsAndTheIndexCopy_Acquires`、`OwnInstalls_DoNotEvictUnitsOfTheSameSet` が、写しを使用量に数えた予算で示す。
  - AC-P4・AC-N2b・AC-N2c・AC-P4c・AC-P5・AC-P3a の実行時の部分は上の照合で満たす。
  - §2.3 の不変条件に違反する観測は無い。§2.7 の NO-GO の条件（`common` の root の実体が分かれる）は起きていない。
- 異議: なし。
  - 決定記録（版 1）と読み方 (a)(b) には、1 回目の判断担当と同じ理由で異議は無い。
  - 発見 C の再レビュー（Phase D の前の外部レビューによる差し戻しの修正）が採用した、`Incomplete` の意味を広げた判断にも異議は無い。AC-P3c が求めるのは、追い出しで祖先を消せない時に成功を返さないことで、状態の名前は固定していない。D-7 の成功（組が登録に使える）を写しの無い組に与えない形で、凍結条件の意味・合否を変えていない。
- 動作確認の record（`b1-check3`）と、B・発見 C の限定実行は判定の入力にしていない。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings: 発見 C の 1 回目の 1・2 のまま。判定 C の新しい finding は無い。
- 実行したテストコマンド: 判定 C の実行担当（2 回目）の (1)・(2)（上の「判定 C の実行（実行担当、2 回目）」）。判断担当は Unity を起動していない。
- 判定必須のうち未実行: なし。
- 未確認事項: 1 回目の判断担当の (a)〜(c) のまま。
- 担当・モデル: 判定 C の判断担当（2 回目。Anthropic の session。Phase B・発見 C・実行担当・1 回目の判定 C とは別の session）。Phase B と同じ系列の model なので `独立性制約あり`（owner が受容した運用）。

## 8. Phase C'

進行役の注記（転記の外。2026-12-04）: 以下は C' の担当（本書の worktree の外に進行役が作った packet で動いた、Opus の新しい session）の最終メッセージの §8 を、そのまま写した物。進行役は文を変えていない。

- 担当方式: AI
- 種別と巡: 最終 C'（高コスト証拠は無い。凍結版 §5）、1 巡目（全体を初見で監査）。
- 受け取った決定記録の版: なし（1 巡目）。
- 使用した blind audit bundle の取得案内・状態: C' blind bundle（`cjj-cprime-blind`、生成 2026-12-04T00:48:31Z、implementation base `4917bd9c` / head `6fe395ef`）。状態はローカル固定済み（未昇格）。進行役が `fetch` して加工せずに packet の `bundle/` に置いた物を使った。manifest の 93 件は bytes と sha256 が全て一致し、manifest に無い file は無かった。
- 確認範囲・方法:
  - **入力の照合:**
    - packet は git の worktree ではないので、HEAD の照合と implementation head の祖先の照合はできない。
    - 代わりに、diff に出る 96 file の head の blob hash を `source/` の file（`.gitattributes` の改行の正規化の後）から計算し、全て一致した。`source/` は implementation head `6fe395ef` の tree と読む。
    - `scenario-run.json`・`run-note.txt`・各 case の `before/after.head.txt` の commit も `6fe395ef` で揃っている。
  - **凍結条件:** 凍結 HANDOFF（`e14ad4ac`、revision 3）の §0〜§5 を全文読んだ（§6 以降の欄は凍結の時点で空）。
  - **差分の目視:**
    - 製品の code は全て読んだ: Selection/Units の 3 file、`SceneResourceUnitLayout`、`BuildContentUnits`、`ContentUnitPublisher`、`ContentTransportPublisher` の分割、coordinator・report・projection、`ContentDirectoryLayers`・`ContentDirectorySession`・`ContentDirectoryIndex`、`ContentRevisionIndex`・`ContentUnitAcquisition`・`InstalledRevisionUnits`・`ContentCacheStore(.Units)`、取得と install の保護の欄、`RegisteredDirectoryRoute`。
    - Play の検証の code（`ContentUnitCases` の round と前処理、driver `tools/s44b1-content-units.ps1`、probe の asmdef と script）を読んだ。
    - 単体テストは、名前と受け入れ条件の対応を全件見て、AC-N4・N9・N3a は本文も読んだ。
  - **機械の照合:**
    - **全 EditMode:** `results.xml` は total 3180、passed 3116、failed 0、inconclusive 25、skipped 39、root result `Passed`。
      - inconclusive の 25 件は `-nographics` の VFX と Render の test で、凍結版 §5 が既知とした物。
      - skipped には `[Explicit]` の 4 case が入る。
      - 単位の test は 77 件で全て passed（`BuildUnitPlannerTests` 17、`SceneResourceUnitLayoutTests` 11、`BuildContentUnitsTests` 12、`ContentUnitSessionTests` 15、`ContentRevisionIndexTests` 12、`ContentUnitAcquisitionTests` 10）。
      - step の `exitCode` 2 は Inconclusive が原因（unity.log「Exiting with code 2」）。
    - **driver:** `driver.jsonl` の 4 case は全て `passed`・実行件数 1・`unityExitCode` 0・`terminationConfirmed` 真・`gitStatusSame` 真。
    - **record:** build・acquire・r1・r2 の record を凍結版 §5 の導出の規則 (0)〜(10) で照合した。
      - (0) 索引の digest `9e3207c9…` が 4 つの record で同じ。R1・R2 の receipt の digest は build の単位ごとの値と同じ。
      - (1) root A の照会は 4 つの単位の identity だけ。開いた 35 path は全て `<revision>/revision.json` か 4 つの単位の下で、`U2` は 0 件。外部 root の listing でも cache A に `U2` は無い。
      - (2) R1 の installed は {common, Boot, Group, U1}。読み口は Partial、cache B は Whole。
      - (7) 単位の bytes は索引と実測で一致。bootstrap の閉包の大きさ 656,287 は Boot と common の和。複製の表の `TexCommon` の単位は 2。
      - (3)〜(6)、(8)、(9) も期待どおり。
    - **固定値:** 期待の値は record から取らず、fixture の source から自分で導いた。
      - probe の値: `boot`/101、`u1`/201、`u2`/301、`common-state`/11、`group-data`/22。
      - texture の幅・高さと、RGBA32 の生の bytes の SHA-256: TexCommon 8×4 `b5d3b503…`、TexU1 4×4 `07b1aab0…`、TexU2 4×8 `8c601dab…`。
      - これらが R1・R2 の record の値と一致した。
    - **範囲の検査:**
      - 製品の `Scripts/` の下の asmdef の差は 0。
      - test 側は probe の asmdef（参照なし）を 1 つ足し、`OneStarMaker.Tests.Editor` が参照を 1 つ足した（§3 のとおり）。
      - §4 で変えないとした file（`AbstractApplicationInitializer`、`ContentOrigin*`・`IndexedContentOrigin`、`ContentPinFile`、`PlayEntry*`、SampleGame）は差分に無い。
      - N6 の型（planner・索引・単位の取得と検証・cache・単位の build と publish）は、`SceneResource`・`ContentResolution`・`SceneDirector`・`SampleGame` を参照しない（grep。コメントの 1 件を除く）。
    - **機械検査:** `contract-audit.log` は errors 0、warnings 0。
  - Unity とテストは再実行していない（必須ではない）。
- 判定: 現在の問いを阻害する指摘なし（最終 C' として GO を妨げない）。ただし下の「独立性」の最低条件の確認が残っている。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings（どれも凍結済み条件・常時契約の違反には当たらない。根拠つき）:
  1. **[minor / semantic / 移送: S4-3c-2（§2.6「cache の索引の写しの掃除」）] 追い出しの失敗の経路で、索引の写しが孤立する。**
     - 場所: `ContentCacheStore.cs` の `MakeRoom`（:226-238）と `DeleteRevision`（:383-401）。
     - 順序: ある revision の最後の単位を追い出す時に、`MoveDirectory`（revision を tombstone へ移す）は通り、`DeleteTombstone` が例外（lock 等）を投げる。
     - すると catch に入り、`RemoveRevisionIndexIfLastUnitUnsafe` を呼ばない。後の `CleanupTombstones` は payload を消すが写しを消さないので、installed の単位が 0 の revision の写しが残る。
     - 写しは使用量に数え続ける。D-6 の「写しの数は installed の単位を持つ revision の数を超えない」が、失敗の経路では成り立たない。写しの削除自体が IO で失敗した時も同じで、こちらは結果に記録だけが残る。
     - AC-P3e は正常の経路だけを求めているので、阻害ではない。
  2. **[minor / semantic / 移送: S4-4b-2 の A1（SampleGame の宣言を作る時）] adapter が host の root 0 個を拒まない。**
     - 場所: `SceneResourceUnitLayout.cs:120-122`、`SceneResourceUnitLayoutInput` の constructor :58。
     - D-1 は「host の asset の root の folder（1 つ以上）」と書く。0 個を渡すと `UnownedHostAsset` が働かず、置き場の規約の違反が素通りする。
     - N2 の文言は字面上は保たれる（host の root が無ければ、全ての持ち主の無い asset は「root の外」になる）ので、阻害ではない。issue を足すことを推奨する。
  3. **[nit / obvious（偽 null の flag）/ 次に触る時に直す] `ContentUnitCases.cs:277-278` の `probe?.State` と `probe?.Group`。**
     - `UnitProbe`（MonoBehaviour）に `?.` を使っている。
     - 意味の判定: 読み込んだ Scene の probe は close の前で生きており、`SameStateAsync` の判定は `== null` で行うので、観測の値は変わらない。
     - test の code で、阻害ではない。`probe != null ? probe.State : null` へ直す。
  4. **[決定記録が要る / 非阻害] 単位の workspace の置き場が D-4・§2.10 の転記の値と違う。**
     - 実装は `work/<target>.units/<contentSet>/<unit>`（`BuildContentUnits.cs:120-121`）。
     - 凍結の値の置き場は、宣言の無い build の workspace（`work/<target>/<contentSet>`）の中になる。宣言の無い Incremental の build が workspace を写す時に単位の workspace まで写し、N4 の (iv) を破りうる。
     - 変えた後も D-4 の目的（単位どうしで上書きしない）と AC-P1b（単位ごとに別の workspace）は満たす。§2.10 は実装制約の転記で、受け入れ条件ではない。
     - 読み方を決定記録に残し、harvest の文書（13 章・18 章）には実際の置き場を書く。
  5. **[決定記録が要る / 非阻害] D-12 の「preflight の `units` 節」を、report の directory の `units.json` に置いた。**
     - AC-P5 は索引の public の読み口で満たされる（record で bytes・複製・bootstrap の閉包の大きさを確認した）。
     - B は理由に AC-N4a を挙げたが、preflight は N4 の列に無いので、その理由は必須ではない。置き場を変えても害は無い。harvest の文書に反映する。
  6. **[読み方の確定が要る / 非阻害] AC-N4a の 2 文目（宣言の無い build の `transport.json` の欄の集合と `index`・`sourceClosure`・`declaration` の値、生成 root の serialize の欄の集合が、今の code の出力と同じであることの単体テスト）に、このスライスで足した専用のテストが無い。**
     - 成立は次の一次証拠で読める:
       - `ContentTransportManifest` の DTO の本体、`BuildContentRoot`、`UnityContentDirectoryAdapter` は差分に無い。`ContentTransportManifest.cs` の差は `ContentInstallRequest` だけ。
       - `StageDirectory` の `rootFilter == null` の経路は、元の code をそのまま移しただけ。
       - 既存の `ContentPurposeIndexPublishTests`・`SourceClosurePublishTests`・上書きの test が、変更なしで全 EditMode で passed。
     - 私はこれで AC-N4a を満たすと読む。条件の合否を変えない読み方の確定として、決定記録に残す。
  7. **[residual / 移送: harvest か S4-5] probe の asmdef `OneStarMaker.Tests.ContentUnitProbes` に `defineConstraints` も platform の制限も無い。**
     - project の全ての Player build に、test の型（`ProbeState`、static な `Lookup` を持つ `UnitProbe`）が入る。
     - §3 が Player の target の content build のために要るとした物で、S4-4b-0 に前例がある。I10 を弱めるとは読まないが、リリースの Player に入ることを記録しておく。
- 残存リスク:
  - **(c) 保証しない側（凍結版 §2.3）:** `GetDependencies` の閉包と Unity が集める集合の違い、root でない写しの実体の同一性、合成 fixture の外（他の asset の種類、描画、別の `Library`、Domain Reload 有効）。
  - **Play の検証の条件:** Domain Reload 無効と `-nographics` の範囲だけで、HTTP の取得元は測っていない（N1 の未確認の経路）。
  - **AC-N2b の (b) の強さ:** driver と probe が同じ `AssetManagement` を同じ key で引いた handle の同一性を見ている。子の単位が祖先の asset を直接参照した場合の同一性は扱っていない（(c) の側）。
  - **R1 の遮断の記録:** `GUIDToAssetPath` が元の path を返している（Unity の GUID の表が古い）。私は (10) を、`OnlyExistingAssets` の GUID が空、load できない、file と `.meta` が無い、の 3 つで満たすと読んだ。どの欄で読むかは判定 C の読みと Phase D で突き合わせる。
  - **publish のやり直しの再利用:** `transport.json` の digest だけを比べ、`content/` の file の中身は見ない（凍結の D-5 のとおり。外部での改ざんは §2.6 の扱い）。
  - **全 EditMode の終了コード:** 2 は既知の Inconclusive による。合否は XML の root result で読む。
- 監査できなかった範囲:
  - **git の照合:** git の HEAD・祖先・作業ツリーの dirty は照合できない（packet の形式のため。blob の照合で代えた）。
  - **docs-audit:** 結果が bundle に無い（B result の申告だけがある）。
  - **Unity の出力:** `.cf` などの中身は解釈していない。
  - **テスト:** 単体テストの assertion の全てまでは読んでいない（対応表と主要な本文まで）。Unity とテストは再実行していない。
  - **判定 C の資料:** 照合 script と期待値の資料は、規則どおり受け取っていない。
- 独立性:
  - **担当:** Phase A〜C に関与していない、Anthropic の新規の session（非対話の CLI）。PR・§7・判定 C・発見 C の結論・会話の履歴は見ていない。blind bundle・`source/`・`rules/`・票の写しだけを入力にした。
  - **強化条件:** 予約した OpenAI（Codex CLI）ではなく、A と B と同じベンダーなので、強化条件は満たさない。凍結版 §5 の代わりの規定どおり、`独立性制約あり` とする。
  - **最低条件（B・C と別のモデル）:** blind 入力からは確かめられない。B の記録は「Anthropic の session」だけで、C のモデルは入力に無い。
  - **進行役への依頼:** B と C のモデルが `claude-opus-5-5` でないことを照合してほしい。同じなら、phases-and-handoff.md「モデル選定と独立性」の最低条件により、この記録を独立監査済みとせず未実施として owner へ返す。
- 発見 C / 判定 C 結論の事前閲覧・設計実装への関与: なし（packet の `out/`・`prompt.md` も開いていない）。
- 担当・モデル: C' の担当（Anthropic の Claude Code の session）、Claude Opus 5.5（`claude-opus-5-5`）。

### C' の 2 巡目（最終 C'、implementation head `522b9abb`）

進行役の注記（転記の外。2026-12-04）: 以下は C' の 2 巡目の担当（OpenAI の Codex CLI、`codex exec -m gpt-5.6-luna`、effort high。本書の worktree の外に進行役が作った packet で動いた新しい session）の最終メッセージの §8 を、そのまま写した物。進行役は文を変えていない。担当の最終メッセージの末尾の行は、implementation head を `522b9abbc6081812ceacbb00734af184987b5df` と書いていた（正しくは `522b9abbbc6081812ceacbb00734af184987b5df`。`b` が 1 つ欠けた写し違い。先頭 8 桁は同じ）。担当の model は log の `model: gpt-5.6-luna`（§8 の「GPT-5」はその系列の名）。B・発見 C・判定 C は全て `claude-opus-5-5` で、進行役が各担当の起動の log で照合した。よって C' の最低条件（B・C と別のモデル）と強化条件（Phase A〜C に関与していない系列）を満たす。

- 担当方式: AI
- 種別と巡: C'・2巡目（最終C'）
- 受け取った決定記録の版: なし（前巡の決定記録は未作成）
- 使用したblind audit bundle の取得案内・状態（§0と同じ案内）: C' blind bundle（2巡目）は進行役が fetch し、加工せず packet の `bundle/` に配置済み。`bundle/README.md` と `bundle/manifest.json` を確認した。manifest は97件、実ファイル97件、SHA-256不一致0件で、blind input は利用可能だった。
- 確認範囲・方法: `ticket.md`、`rules/AGENTS.md`、blind bundle の README・manifest・Phase A snapshot・frozen handoff・実装差分・前巡出力・machine logs・raw evidence・packet内 source を確認した。前巡 head `6fe395ef` から現 head `522b9abb` の差分を監査し、予算付き index copy、空 host roots 拒否、fake-null 修正を確認した。contract audit は errors 0 / warnings 0、docs audit は errors 0 / warnings 3。EditMode XML は `total=3184, passed=3120, failed=0, inconclusive=25, skipped=39, result=Passed`。Play の Build / Acquire / R1 / R2 は全て passed で、終了・復元状態も確認した。Unity の再実行は行っていない。
- 判定: GO。現在の問いを阻害する blocker はない。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings: 前巡指摘1の、last-unit eviction 後に `DeleteTombstone` が例外となった場合の revision index copy 孤児化。D-4 の workspace 表記、D-12 の preflight units 表現、AC-N4a の専用追加テスト不在、probe asmdef の defineConstraints/platform restriction 不在は、いずれも非blockingの決定記録・harvest対象として移送する。
- 残存リスク: Build case は XML 作成後の既知 Unity native stall により外部停止されており、自然終了ではない。EditMode の25件の inconclusive は frozen handoff で既知の `-nographics` 制約。HTTP未計測、synthetic fixture の適用範囲、probe test assembly の Player build 混入可能性、cache eviction 時の index 孤児化は残存する。packet の source には差分中の `docs/handoff/PLAY_CONTENT_RESOLUTION_PROGRAM.md` が含まれず、そのファイルだけ source blob の対応確認ができなかった。
- 監査できなかった範囲: HANDOFF の他節、PR、git history、packet外のファイル、判定 C の結論・指摘・実行証拠、Unity の新規高コスト再実行。packet は git worktree ではないため、commit の作成・push・PR更新も行っていない。
- 独立性: 本巡は owner 指定どおり OpenAI Codex CLI で実施し、Phase A〜C の設計・実装には関与していない。前巡 C' は `claude-opus-5-5` だった。C の担当モデル自体は packet に記載がないため、C とのモデル分離までは証明できないが、C の所見・証拠を読まず blind bundle のみで監査した。
- 発見 C / 判定 C 結論の事前閲覧・設計実装への関与: なし。発見 C・判定 C の結論、指摘、決定記録、照合 script は閲覧していない。今回の実装変更もない。
- 担当・モデル: AI・OpenAI Codex CLI（GPT-5）

## 9. Phase D

[レビュー証拠](../../.agents/skills/osm-workflow/references/review-evidence.md#phase-d-の保存引渡し確認) の「Phase D の保存・引渡し確認」に従う。以下は公開可能な要約だけを記録する。

### Evidence の保存・引渡し確認（2026-12-04）

- 担当: 発見 C から C' までを回した進行役の session（owner の指示「blockerなし phaseDやってマージして後始末して」、2026-12-04。マージの判断と task の完了の指示を含む）。HEAD は C' の 2 巡目の記録の commit `045e545f` で clean、implementation head `522b9abb` は HEAD の祖先で差分は本書だけ、PR の状態ブロックの `引き継ぐ commit` と implementation base / head が一致した。PR の timeline の C' の後の新着は無い（Phase D の前の外部レビュー（2026-12-04T03:13Z）は §0 の採否のとおり B で直した）。
- 判定の入力（新しい implementation head `522b9abb`）: Phase A snapshot、判定 C の実行担当の run の証拠（2 回目、run `cj2` と全 EditMode）、判定 evidence bundle（2 回目）、C' の 2 巡目の blind bundle。どれも作った担当が別の process の `fetch` で `passed` と中身の閲覧を確かめ、判断担当と C' が取得して読んだ（§7・§8）。同じ bundle の publish・取得・閲覧が確認済みなので、Phase D のためだけの再取得はしない。状態: **確認済み**（ローカル固定、未昇格）。
- C' の出力: 1 巡目と 2 巡目の最終メッセージ・指示・票の写し・log の 9 file を同じ task に `evidence stage` で固定し、別の process の `fetch` で `passed`、2 巡目の最終メッセージを読めた。取得案内は同じ置き場（C' の出力の案内）。状態: **確認済み**（ローカル固定、未昇格）。
- 旧 implementation head `6fe395ef` の判定 C の証拠・判定 evidence bundle・C' の 1 巡目の blind bundle: ローカル固定済み（未昇格）のまま経緯として残す。新 head の合格証拠にはしない。
- 昇格しない理由: 読み手は全て同じ PC・同じ Windows ユーザーの session と owner で、Cloud・別 host の読み手は無く、owner の昇格の指示も無い（review-evidence「保存先とリモートへの配布」の既定）。保持は Storage の条件（task の終了 + 30 日）に従う。
- 未保存分: 無い。発見 C・判定 C・C' の所見と AC の根拠は本書（git 履歴）にあり、結論は harvest 先と program に移す。動作確認の run（`b1-check3`、旧 head `93c2ad1b`）と B・発見 C の限定の run は判定の入力にしていないので保存しない。
- Evidence の日次清掃 job: `pwsh tools/artifacts.ps1 evidence schedule status` が `passed`（登録あり、次回 2026-12-05 03:00）。job 自身の前回の結果は `partial`（blocked 15）で、この確認の基準の外なので直していない。

### 判定 C と C' の突き合わせ

- 判定 C の 2 回目（§7）は GO・判定 C 完了、C' の 2 巡目（§8、Codex）も GO・阻害なし。全 EditMode 回帰の XML（root `Passed`、total 3184、passed 3120、failed 0、inconclusive 25、skipped 39）と Play の検証の 4 case の結果は両方で同じ値。Build の case の Unity が XML の後の終了 stall で外から止めた事実も両方が同じに書いている（判定 C は build の record と後の case の digest の検証で判定し、exit 0 を証拠にしていない）。
- C' の 1 巡目（Opus、旧 head、`独立性制約あり` を owner が受け入れた）の findings 2・3 は B の修正で閉じた（C' の 2 巡目と判定 C の 2 回目が確かめた）。残りは下の決定記録と移送。
- 外部レビュー（2026-12-04T03:13Z）は blind の C' の代わりにしない。

### 決定記録と harvest

- 担当: Phase D の harvest の担当（非対話の CLI の session）。worktree の HEAD は引き継いだ commit `3ed2900aa16a07f61d7c3b5409b1a7b6fd053595`（起動指示の SHA と一致、clean）。implementation head `522b9abb` は HEAD の祖先で、差は本書だけ。harvest の commit は `docs/` と `unity/Assets/Docs/` の文書だけを変え、製品の code・テスト・asmdef・tools は変えていない。
- **決定記録（版 2、2026-12-04、Phase D の harvest の担当。適用は implementation head `522b9abb`）:** §8 の C' の findings のうち読み方の確定が要る物と、Phase D の前の外部レビューの「その他」。どれも凍結した条件の意味・合否を変えない読み方の確定なので担当が決めた。
  - (a) **単位の workspace の置き場（C' の 1 巡目の 4）: 実装の `work/<target>.units/<contentSet>/<unit>` を正とする。** D-4 の守る物は「単位ごとに別の workspace（単位どうしで Unity の出力を上書きしない）」で、AC-P1b もそれだけを求める。§2.10 の `work/<target>/<contentSet>/<unit>` は実装制約の転記で受け入れ条件ではなく、その path のままだと同じ contentSet の宣言の無い Incremental の build が自分の workspace を写す時に単位の workspace まで出力へ写し、N4 の (iv) を破る。採否は決定記録（版 1）の 8 が既に決めていて、この版はその読みを harvest に写すことだけを足す。harvest の文書（18 章 §4「単位に分けた build」）には実際の置き場と理由を書いた。
  - (b) **単位の report の置き場（C' の 1 巡目の 5）: report の directory（outcome と同じ directory）の `units.json` を正とする。** D-12 が守るのは観測（単位ごとの bytes・所要・複製・bootstrap の閉包の大きさ）を製品の能力として読めることで、AC-P5 が求めるのは索引の public の読み口からの読みだけである（判定 C と C' が record で確かめた）。preflight の `units` の節は観測の置き場の 1 つとして書いた物で、受け入れ条件ではない。B が理由に挙げた AC-N4a は、C' のとおり preflight が N4 の列に無いので必須の理由ではないが、宣言の無い build の preflight の欄を変えずに済み、害は無い。採否は決定記録（版 1）の 1 のまま。harvest の文書（18 章 §4「単位に分けた build」の「記録」）に置き場を、13 章「単位の索引と取得」の「観測」に利用者の読み口を書いた。
  - (c) **AC-N4a の 2 文目（C' の 1 巡目の 6、外部レビューの求め）: 専用のテストは足していない。既存のテストと変更の差分で裏付ける読みを採用する。** 2 文目が守るのは、宣言の無い build の `transport.json` の欄の集合と `index`・`sourceClosure`・`declaration` の値、生成 root の serialize の欄の集合が今の出力と同じことである。欄の集合は型が決める: `ContentTransportManifest` の DTO の本体・`BuildContentRoot`・`UnityContentDirectoryAdapter` の差分は 0 で、`ContentTransportManifest.cs` の差は install の request（`ContentInstallRequest.ProtectedRevisions`）だけ。値は、`ContentTransportPublisher.StageDirectory` の `rootFilter == null` の経路が元の code をそのまま移した物で、変更の無い既存の publish・root・上書きの test（`ContentPurposeIndexPublishTests`・`SourceClosurePublishTests`・`BuildContentFullModeTests`・上書きの test）が全 EditMode 回帰（判定 C の 2 回目、run `cj2` の回帰。root `Passed`、failed 0）で通った。判定 C（決定記録（版 1）の読み方 (b)）と C' の 1 巡目は同じ読みで満たすとした。後続への移送はしない（欄の集合を変える変更は型の差分に出る）。
  - §5 の (10) の読み（C' の 1 巡目の残存リスク「どの欄で読むかを判定 C の読みと Phase D で突き合わせる」）: 判定 C（決定記録（版 1）の 5）と C' の 1 巡目は、どちらも `existingAssetGuid` が空・load できない・file と `.meta` が無い、の 3 つで読み、`GUIDToAssetPath` を有無の判定に使っていない。読みは一致し、新しい決定は要らない。`GUIDToAssetPath` の観測は実測の事実へ移した（下）。
  - 外部レビューの「その他」の 3 つ目（外部レビューを blind の C' の代わりにしない）は、上の「判定 C と C' の突き合わせ」に書いた。
- **移送（program へ書いた物）:**
  - C' の 1 巡目の findings 1（追い出しの失敗の経路で索引の写しが孤立する）→ program §8 の「S4-4b-1 から移送した入力」の S4-3c-2 の項 (1)。§2.6 の「cache の索引の写しの掃除」と同じ持ち主。13 章「単位の索引と取得」の「まだ保証しないこと」にも現況として書いた。
  - C' の 1 巡目の findings 7・発見 C の 1 回目の後続 2（probe の asmdef が Player の build に入る）→ program §10 の U11 の (ai)。§0 の票は S4-5 か harvest の文書の残存リスクを挙げていたが、S4-5 の問いは Android・iOS の Player に上書きを載せることで、この件は Windows を含む全ての Player の build の中身の件なので S4-5 に置かない。リリースの Player の中身を扱う行が program に無いので、発見 C の 1 回目の受け先のとおり所有なし（U11）にした。公開文書の残存リスクにしないのは、製品の契約ではなく repo の test 基盤の性質だからで、実測の事実の「測り直し」には probe の asmdef が test 制約を持たない理由だけを書いた。
  - 発見 C の 1 回目の後続 1（索引の読み口が Windows の予約名を拒まない）→ U11 の (aj)（発見 C の受け先のとおり）。
  - §2.6・§2.8 の後段の項（Play の入口と起動の key、要求時解決、上書き、SampleGame の境界、描画、時点、取得から登録までの lease の受け渡し、head と pin、HTTP の取得元）→ 「S4-4b-1 から移送した入力」の S4-4b-2 の項。§2.8 の接続面 6 → 同じ節の `BUILDSYSTEM_STANDALONE_ENTRY.md` の再開の項。§2.6 の祖先の単位の肥大（U11 の (ah)）と複製の bytes の扱い（§5.3 の当面の方針）は U11 の (ah) にまとめた。Player での単位（U10・S4-5）は program の今の行のまま。
- **harvest（恒久の知見の移し先）:**
  - [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md): 「base と上書きの登録契約」の「個数」に単位の組を足し、同じ節の末尾に「単位に分けた revision の登録」（組の検証、順序と時点、identity と役割、D-8 の拒否・D-10 の拒否、要求の答えと `EntryMissing`、登録の後の検査、要求時解決の未配線、保証しないこと、測った設定）を置いた。「DIST transport と disk cache の境界」の budget に索引の写しを足し、「目的 build の索引と選択」の後に「単位の索引と取得」（公開物と索引の配置、索引の読み、読み口、観測、取得と状態、保護の範囲、索引の写し、cache の読み口、まだ保証しないこと）を置いた。
  - [18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md) §4: 「選択済み content の Content Directory build」の後に「単位に分けた build」（宣言、planner の検査と issue、adapter の規則、identity と workspace の置き場（決定記録 (a)）、`units.json`（決定記録 (b)）、失敗の後始末、配布での共有の意味、確かめた範囲）を置き、「配信用 transport の公開境界」に `PublishUnits`（出力、公開の完了の境界、やり直し、head を書かないこと）を足した。
  - [27 章](../../unity/Assets/Docs/Architecture/27-folder-structure.md) §3.4: 単位に分けた build が軸 B から持ち主を決めることと、「親の folder へ上げる」が配布では共有にならないこと（§2.6 の申し送り）。更新履歴に 1 行。
  - [program](PLAY_CONTENT_RESOLUTION_PROGRAM.md): §5.3 に「単位に分けた build と取得の実証」、§8 の S4-4b-1 の行を完了に、S4-4b-2 の行の入力の参照を本書から「S4-4b-1 から移送した入力」へ（本書の削除の後もリンクが切れないように）、「S4-4b-1 から移送した入力」の節、U11 の (ah) の参照の差し替えと (ai)・(aj)。
  - [実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md): 「製品の経路で単位を作って載せる（Editor、6000.6.9f1）」（判定 C の 2 回目の run `cj2` の値。`GUIDToAssetPath` が消した asset の GUID に元の path を返した観測を含む）、冒頭の範囲の文、「測り直し」に driver `tools/s44b1-content-units.ps1` の起動と導出の規則の在りか（implementation head の commit の本書 §5）。
  - 移さなかった物: 判定 C・C' の照合の詳細、証拠の取得案内の状態、往復の経緯（本書の git 履歴と PR #238 に残る）。
- **本書の削除の後に残る参照:** 製品の test の comment（`ContentUnitCases.cs`・`ContentUnitFixture.cs`・`ContentUnitRecords.cs`・`ContentUnitRun.cs`・`ProbeState.cs`）と driver `tools/s44b1-content-units.ps1` の説明が `docs/handoff/CONTENT_UNIT_BUILD.md §5` を指している。implementation head の固定を壊さないため、この commit では変えていない（docs-audit の対象外で、本書は git 履歴に残る）。直すなら merge の後の別の小さな変更で、実測の事実の「測り直し」（導出の規則の在りか）を指す形にする。
- 検査（harvest の変更の後、この commit の tree）: `pwsh tools/docs-audit.ps1` は errors 0、warnings 3（検査 3 の「§7 と §8 が両方埋まっている」で、本書を含む 3 件。本書の削除で 1 件減る）。1 回目は実測の事実の「測り直し」に本書の path を書いて検査 2（公開面が HANDOFF に依存）の error になったので、commit の SHA と「S4-4b-1 の HANDOFF の §5」の書き方に直した。`pwsh tools/contract-audit.ps1` は errors 0、warnings 0（検査 1〜9）。

### 後始末

- task の終了（`workflow-task.ps1 end`）・worktree と packet の後始末: マージの後に行う。
- 担当・モデル: Claude Code の session（Anthropic、Claude Opus 5.5）。
