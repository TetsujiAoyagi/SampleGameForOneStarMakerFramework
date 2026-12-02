# 「自分の base」の選び方と pin の経路 — S4-3d

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。空欄を保存済み・引渡し済みと扱わない。

- type: `slice`（[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-3d。分け方は §2.5）
- status: `C`（判定 C の実行担当（5 回目）を 2026-12-03 に終えた（GO 候補 head `5985852e`）。§5 の判定必須（全 EditMode 回帰に起点 filter を含めた 1 回、基盤の offline test、機械検査、E 系列 run `s43d-jc5`）を走らせ、生の結果と所在を §7「判定 C（実行担当、5 回目）」に書いた。照合・判定はしていない。E3 の窓のある Editor は終了の要求の後に止まらず、基盤が `-KillOnTimeout` で止めた（`forced` 真。実行担当は外から止めていない）。次は判定 C の判断担当（別の session）→ 同じ head の 2 つの bundle → C' の 3 巡目 → Phase D。その前は `C`（発見 C（6 回目）を 2026-12-03 に終え、差し戻しの B（5 巡目）の Q1 の修正（値の `GetString` と key の名前の比較 `NameEquals` の `InvalidOperationException` だけを理由つきの読めない pin にする）が直し方の要件と追加の点の範囲に収まり、現在の問いを阻害する指摘は無かった。後続へ移送する指摘が 2 件（C6-1: `NameEquals` が投げる条件は runtime でなく名前の長さに依る、C6-2: 最上位の key の理由の後ろの添え書き。どちらも Phase D の harvest）。§7「発見 C（6 回目）」。次は判定 C（新しい head `5985852e` で §5 の判定必須を全件。実行担当と判断担当は別の session）→ bundle → C' の 3 巡目 → Phase D。その前は `C`（差し戻しの B（5 巡目）を 2026-12-03 に終え、Q1 を直した: `ContentPinFile` の値の `GetString()` と、Unity の Mono で同じ原因で投げると分かった key の名前の比較 `NameEquals` の `InvalidOperationException` だけを理由つきの `Unreadable` にした（`ContentPinFile` の 2 file）。§6「差し戻しの B（5 巡目）」。次は発見 C（6 回目）→ 判定 C → bundle → C' の 3 巡目 → Phase D。その前は `B`（2026-12-02 に owner が会話で、上限を超えて Q1 を直す差し戻しの B（5 巡目）を認め、最後まで進めるよう指示した（同日 14:41Z の PR #222 のレビューも同じ点を挙げ、再現したら必要な例外だけを Unreadable にする局所修正で足りるとした）。下の引継ぎ票。その前は C' の 2 巡目で停止し owner の判断を待った。C' の 2 巡目（最終 C'、head `3d969abb`）を 2026-12-02 に終え、現在の問いを阻害する指摘 Q1（pin の file の値の対にならない surrogate の escape で `ContentPinFile` の読みが `InvalidOperationException` を漏らし、N4・AC4・S3・D-3 の文言に反する。fail-closed は保たれる）を記録した。後続へ移送する指摘が 2 件（Q2・Q3）。前巡の P1 は解消。独立性制約あり（owner 受容）。§8「2 巡目」。B と C の差し戻しは 4 巡で上限に達しているので B へ戻さず owner に返す。下の引継ぎ票。その前は head `3d969abb` の判定 C の evidence bundle と C' の blind audit bundle（C' の 2 巡目）を 2026-12-02 に Artifact Storage に固定した（task `s43d-content-base-selection`。下の欄）。次は C'（2 巡目、最終 C'）、その後 Phase D。その前は 判定 C を 2026-12-02 に GO で終えた（head `3d969abb`）。判定 C の判断担当（4 回目）が実行担当（4 回目）の生の結果を §5 の照合規則で照合し、AC1〜AC11 を全て満たした。阻害する指摘・後続へ移送する指摘は無い。§7「判定 C（判断担当、4 回目）」。次は新しい head の判定 C の evidence bundle と C' の blind audit bundle の生成、その後 C'（2 巡目、最終 C'）、Phase D。その前は 判定 C の判断担当を待つ（head `3d969abb`）。判定 C（4 回目）の実行担当が 2026-12-02 に head `3d969abb` で判定必須テストと E 系列を走らせ、生の結果と所在を記録した（照合・判定はしていない。P2 の batch の Unity を終了 stall の停止規則で外から止めた）。§7「判定 C（実行担当、4 回目）」。その前は 判定 C を待つ（新しい head `3d969abb`。実行担当と判断担当は別の session）。発見 C（5 回目）を 2026-12-02 に終え、差し戻しの B（4 巡目）の O3 の修正が直し方の要件 (1)〜(6) を満たし、現在の問いを阻害する指摘は無かった。後続へ移送する指摘は無い（発見 C（4 回目）の C4-1 はこの修正で閉じた。移送の取り下げの採否は owner）。§7「発見 C（5 回目）」。その前に差し戻しの B（4 巡目、上限の最後）を 2026-12-02 に終え、O3 を直した: `ContentPinFile` の独自の字句走査と `JsonUtility` を消し、pin の file の本文を `System.Text.Json` の `JsonDocument` 1 つで読む（`ContentPinFile` の 2 file、asmdef・package の変更なし）。§6「差し戻しの B（4 巡目）」。その前に 2026-12-02T13:10Z に owner が PR #222 に修正差分レビュー（implementation `c94bd209`）を投稿し、O2 の修正は受け入れ可能としたうえで、`ContentPinFile` の独自の字句走査（`PinsArrayProblem`・`ReadString`・`SkipValue` 等）が `JsonUtility` との二重解釈になる保守性の指摘 P2 と、owner の意向「独自走査処理は消して欲しい」を追記した。進行役はこれを B 適応 O3 として差し戻しの B（4 巡目、上限 4 巡の最後）へ戻し、走っていた判定 C（3 回目）の実行担当は古い head の物なので途中で止めた（結果は使わない）。Phase A は再開しない。下の引継ぎ票。その前は 判定 C（新しい head `c94bd209`。実行担当と判断担当は別の session）を待つ。発見 C（4 回目）を 2026-12-02 に終え、差し戻しの B（3 巡目）の O2 の修正が直し方の要件 (1)〜(5) を満たし、現在の問いを阻害する指摘は無かった。後続へ移送する指摘が 1 件（C4-1。S5）。§7「発見 C（4 回目）」。その前に差し戻しの B（3 巡目）を 2026-12-02 に終え、O2 を fail-closed で直した（`ContentPinFile` の 2 file）。§6「差し戻しの B（3 巡目）」。その前に 2026-12-02 に owner が PR #222 に再レビュー（head `0cf39de6`）を投稿し、`ContentPinFile.Parse` が版 1 で `pins` の key が無い・`null` の文書を pin なしと読みうる点（§8 の P1 と同じ所）を指摘した。進行役は owner の指示（「そのまま直して Phase C 関連も終わらせて」）を受け、これを fail-closed の B 適応 O2 として差し戻しの B（3 巡目、上限 4 巡）へ戻した。Phase A は再開しない。下の引継ぎ票。その前は C' の 1 巡目（最終 C'）を 2026-12-02 に終えた。現在の問いを阻害する指摘は無く、後続へ移送する指摘が 4 件（P1〜P4）。独立性制約あり（owner 受容）。§8。次は Phase D（C / C' の突合とマージ判断）。その前に判定 C の evidence bundle と C' の blind audit bundle を 2026-12-02 に Artifact Storage に固定した（task `s43d-content-base-selection`。下の欄）。その前に判定 C を 2026-12-02 に GO で終えた。判断担当（2 回目）が GO 候補 head `9cf79bd2` で実行担当の生の結果を §5 の照合規則で照合し、AC1〜AC11 を全て満たし、J1 は解消した。§7「判定 C（判断担当、2 回目）」。次は判定 C の evidence bundle と C' の blind audit bundle の生成、その後 C'（1 巡目、最終 C'）。その前に判定 C（2 回目）の実行担当が 2026-12-02 に GO 候補 head `9cf79bd2` で判定必須テストと E 系列を走らせ、生の結果と所在を記録した。§7「判定 C（実行担当、2 回目）」。その前に発見 C の 3 回目を 2026-12-02 に終え、差し戻しの B（2 巡目）の修正が J1 の直し方の要件を満たし、現在の問いを阻害する指摘は無かった。§7「発見 C（3 回目）」。その前に差し戻しの B（2 巡目）を 2026-12-02 に終え、J1 を検証の fixture の B 適応で直した（製品の code は変えていない）。§6「差し戻しの B（2 巡目）」。その前に判定 C の判断担当が 2026-12-02 に実行担当の生の結果を §5 の照合規則で照合し、E 系列の E3 の Play が凍結した期待と違う（成立条件 S4・AC6 の不成立）ことを阻害する指摘 J1 とし、検証の fixture の B 適応として B へ戻した。他の AC と判定必須の結果は照合で食い違いが無かった。§7「判定 C（判断担当）」。その前に判定 C の実行担当が 2026-12-02 に GO 候補 head で判定必須テストと E 系列を走らせ、生の結果と所在を記録した。§7「判定 C（実行担当）」。その前に発見 C の 2 回目を 2026-12-02 に終え、差し戻しの B の修正が C1 を満たし、現在の問いを阻害する指摘は無かった。§7「発見 C（2 回目）」。その前に差し戻しの B（1 巡目）を 2026-12-02 に終え、C1 を直した。§6「差し戻しの B（1 巡目）」。その前に発見 C を 2026-12-02 に終え、現在の問いを阻害する指摘 C1（owner の Phase B 実装レビューの P1。`ContentPinFile.Read` の `File.Exists` が存在を確かめられない pin を pin なしに変える）を B 適応として B へ戻した。§7「発見 C（1 回目）」。その前に Phase A は 2026-12-02 に A3 凍結。revision 0。Phase B は 2026-12-02 に完了。動作確認は対象なし）
- branch: `claude/content-base-selection`（PR の base は `develop`）
- implementation base commit: `cde54c4543c760127cc06059146fa00adfa225d1`（`develop`、2026-12-02。S4-3b・S4-3c の merge を含む。凍結から Phase B の着手までに `develop` が §3 の file を変えたら取り直す。§4）
- implementation head commit: `5985852e1e20569ca8c789a74c0cb77446bb699b`
- A3 凍結記録: 2026-12-02、owner（root）が会話で凍結を指示した。対象は Phase A の revision 0（統合案の改訂 2、commit `df267272` の本文。凍結版はそれに凍結の記録だけを足す）。§2.9 の O-1〜O-3 は推奨案のとおり承認。同日に owner が PR #222 に投稿した改訂 2 のレビュー（凍結を推奨、阻害なし。§5.2）を受けた。次の担当は Phase B。
- risk: `normal`（変えるのは SampleGame の Editor の internal の型だけで、Framework の public の面・asmdef の参照・`Scripts/Runtime/`・`Scripts/Editor/`・所有者と寿命・並行処理を変えない。program の行の risk のまま）
- owner: root（依頼者）
- created: 2026-11-28
- expires: 2026-12-31、または Phase D で harvest・削除した時点
- harvest to: [18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「宣言からの Play 経路」（取得の操作の pin、Play の候補の pin の拘束）、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「取得元と取得」の digest の出所（host が pin を運ぶ例）と「まだ保証しないこと」、[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-3d の行と後続へ送る入力
- Phase A snapshot の取得案内・状態: 該当なし（機械向けの期待値・照合 script は無い。§5。レビューの入力は本書と base の code だけ）
- Phase B result snapshot の取得案内・状態: 単独の snapshot は作っていない。所見を含まない Phase B の実装結果を C' の blind audit bundle に収録した（下の欄）。2 巡目（head `3d969abb`）は記録 commit `37db8411` の本書の §6（差し戻しの B の 4 節を含む）、1 巡目は記録 commit `9fd9c88a` の §6（差し戻しの B の 2 節を含む）
- evidence bundle の取得案内・状態: head `3d969abb` の物: ローカル固定済み（未昇格）。bundle の生成の担当（2 回目）が 2026-12-02 に task `s43d-content-base-selection` へ `evidence stage` した（base / head は implementation base / head の欄。判定 C の実行担当（4 回目）の原記録・base..head の完全 diff（本書を含む）・stat・name-status・判断担当（4 回目）の照合 script と合成 fixture と出力。中の README が一覧と実行したコマンドを示す。E 系列の run の root `s43d-jc4` の 740 file（空の `scenario-run.lease` を除く）と照合の 356 file はそれぞれ 1 つの zip にまとめ、中の全 file の SHA-256 の表を同じ bundle に入れた。外から止めた note は P2 の 1 つ。31 file）。取得案内は 既存の引渡し先 `handoff-guides`（git 管理外。task 名の folder） の `judgment-c-evidence-r2.md`（前の head の `judgment-c-evidence.md` は上書きしていない）。送信側の別 process の fetch で 31 file とも元と SHA-256・MANIFEST が一致し、取得した写しで `results.xml`・zip の全 entry（表と照合）・patch を開けた。受け手の session での取得確認は未了（Phase D）。前の head `9cf79bd2` の物は新しい head の判定には使わない: ローカル固定済み（未昇格）。bundle の生成の担当が 2026-12-02 に task `s43d-content-base-selection` へ `evidence stage` した（base / head は implementation base / head の欄。判定 C の実行担当（2 回目）の原記録・base..head の完全 diff（本書を含む）・stat・name-status・判断担当（2 回目）の照合 script と合成 fixture と出力。中の README が一覧と実行したコマンドを示す。E 系列の run の root `s43d-jc2` の 721 file（空の `scenario-run.lease` を除く）と照合の 348 file はそれぞれ 1 つの zip にまとめ、中の全 file の SHA-256 の表を同じ bundle に入れた。32 file）。取得案内は 既存の引渡し先 `handoff-guides`（git 管理外。task 名の folder） の `judgment-c-evidence.md`。送信側の別 process の fetch で 32 file とも元と SHA-256 が一致し、取得した写しで `results.xml`・zip の全 entry（表と照合）・照合 script・patch を開けた。受け手の session での取得確認は未了（Phase D）
- C' blind bundle の取得案内・状態: C' の 2 巡目（head `3d969abb`）の物: ローカル固定済み（未昇格）。bundle の生成の担当（2 回目）が 2026-12-02 に同じ task へ `evidence stage` した（凍結した Phase A＝A3 凍結版 `0eea63f1` の本書の全体（blob の bytes のまま。1 巡目と同じ bytes）、所見を含まない Phase B の実装結果＝記録 commit `37db8411` の本書の §6 を bytes を変えずに切り出した物（§7 以降を含めない）、base..head の完全 diff・stat・name-status と、前巡の head からの差分 `9cf79bd2..3d969abb` の diff・stat・name-status（どちらも本書を除いた。後者は `ContentPinFile` の 2 file。README にその旨を書いた）、判定必須の生証拠と機械検査の原出力（判定 C の evidence bundle と同じ file と同じ zip）。判断担当の照合 script と出力、§7、§8、PR の会話は入れていない。C' 用決定記録は無い（1 巡目の C' の指摘への人間の裁定の記録が無い）。34 file）。§6 の差し戻しの B の 4 節は、直した対象の名前と B が書いた直し方の根拠を含む。進行役の指定どおり加工せずに入れた。取得案内は 既存の引渡し先 `handoff-guides`（git 管理外。task 名の folder） の `cprime-blind-r2.md`（所見を含まない独立の案内。1 巡目の `cprime-blind.md` は上書きしていない）。送信側の別 process の fetch で 34 file とも元と SHA-256・MANIFEST が一致し、取得した写しで凍結版の本書・§6・2 つの patch・`results.xml`・zip の全 entry を開けた。受け手（C'）の session での取得: 2026-12-02 に確認済み（`fetch` は `passed`、MANIFEST が一致し、必須の内容を開けた。§8「2 巡目」）。Phase D の保存・引渡し確認は未了。C' の 1 巡目（head `9cf79bd2`）の物: ローカル固定済み（未昇格）。bundle の生成の担当が 2026-12-02 に同じ task へ `evidence stage` した（凍結した Phase A＝A3 凍結版 `0eea63f1` の本書の全体（blob の bytes のまま）、所見を含まない Phase B の実装結果＝記録 commit `9fd9c88a` の本書の §6 を bytes を変えずに切り出した物（§7 以降を含めない。§6 は `7abd383c` でも同じ bytes）、base..head の完全 diff・stat・name-status（本書を除いた。head の本書は §7 に Phase C の記録を含むため）、判定必須の生証拠と機械検査の原出力（判定 C の evidence bundle と同じ file と同じ zip）。判断担当の照合 script と出力、§7、PR の会話は入れていない。C' 用決定記録は無い（1 巡目）。32 file）。§6 の差し戻しの B の 2 節は、直した対象として C1・J1 の名前と B が書いた直し方の根拠を含む。引継ぎ票の指定（差し戻しの B の 2 つの節を含む）のとおり、加工せずに入れた。取得案内は 既存の引渡し先 `handoff-guides`（git 管理外。task 名の folder） の `cprime-blind.md`（所見を含まない独立の案内）。送信側の別 process の fetch で 32 file とも元と SHA-256 が一致し、取得した写しで凍結版の本書（blob と同じ大きさ）・§6・`results.xml`・zip の全 entry・patch を開けた。受け手（C'）の session での取得: 2026-12-02 に確認済み（MANIFEST の 31 file と zip の 721 entry が一致し、必須の内容を開けた。§8）。Phase D の保存・引渡し確認は未了
- 引継ぎ票:
  - 次の作業（判定 C の判断担当、5 回目。実行担当（5 回目）の後、2026-12-03）: 判断担当が別の session で、§7「判定 C（実行担当、5 回目）」の生の結果を §5 の照合規則（照合 script の方式、全 EditMode 回帰の判定の手順、合成 fixture の先の確認）で照合し、AC1〜AC11 の合否と判定を §7 に書く。原記録はこの実行の worktree（`osm-s43d`）の `TestResults/` の下（下の「原記録の所在」の 5 回目の物）。前の head の判定 C の結果は流用しない。E3 の Editor を基盤が強制で止めた事実（§7）の扱いも判断担当が §5 と Harness README で決める。その後は同じ head の 2 つの bundle → C' の 3 巡目 → Phase D。この後の C・C' で阻害する指摘が出たら B へ戻さず本票に書いて owner に返す。
  - 次の作業（判定 C、5 回目。発見 C（6 回目）の後、2026-12-03。実行担当の分は済み）: 実行担当が implementation head 欄の commit（`5985852e`）で §5 の判定必須テストを全件走らせ（起点 filter、全 EditMode 回帰、基盤の offline test、E 系列）、生の結果と所在を記録する。判断担当は別の session で §5 の照合規則で照合する。その後は同じ head の 2 つの bundle → C' の 3 巡目（Q1 の解消と修正差分を中心に）→ Phase D。発見 C（6 回目）の移送 C6-1・C6-2 は Phase D の harvest の入力で、C' に渡さない（C' は blind 入力だけ）。この後の C・C' で阻害する指摘が出たら B へ戻さず本票に書いて owner に返す。
  - 次の作業（発見 C、6 回目。差し戻しの B（5 巡目）の後、2026-12-03。済み）: implementation head 欄の commit（修正 commit）の、前の head `3d969abb` からの差分（`ContentPinFile.cs`・`ContentPinFileTests.cs` の 2 file）を、§8「2 巡目」の Q1 の直し方の要件と下の追加の点で照合する。追加の点: 票の要件は値の `GetString()` だけを挙げたが、B が Unity の上の test で key の名前の比較 `NameEquals` も同じ例外を投げることを観測し（C' は .NET 8 の上で投げないと記録していた）、同じ狭い捕まえ方で直した。そのため、名前を比べられない key は未知の key として無視せず読めない pin にした（契約を読めない側へ狭めた。owner の 2026-12-02T14:41Z のレビューが `GetString/NameEquals` を挙げ、局所修正でよいとした範囲）。これが要件の範囲に収まるかを発見 C が見る。§6「差し戻しの B（5 巡目）」。その後は上の行のとおり（判定 C は新しい head で §5 の判定必須テストを全件、実行担当と判断担当は別の session。同じ head の 2 つの bundle。C' の 3 巡目）。この後の C・C' で阻害する指摘が出たら B へ戻さず本票に書いて owner に返す。
  - 次の Phase・役割（owner の承認の後、2026-12-02）: 差し戻しの Phase B（5 巡目。owner が上限を超えて認めた。これより後の巡は無いので、この後の C・C' で阻害する指摘が出たら B へ戻さず本票に書いて owner に返す）→ 発見 C → 判定 C（新しい head で §5 の判定必須テストを全件。実行担当と判断担当は別の session）→ 同じ head の 2 つの bundle → C' の 3 巡目（Q1 の解消と修正差分を中心に）→ Phase D。差し戻しの B の作業: §8「2 巡目」の Q1 の「直し方の要件」のとおり直す（`EntryString` の `GetString()` の `InvalidOperationException` だけを理由つきの `Unreadable` にし、`Parse` 全体を広い catch で包まない。宣言の entry と他の contentSet の entry の値の `\ud800`・`\udc00` の case を足す）。進行役の追加: 同じ file を触るので Q3 の前半（`ContentPinFileTests` の注釈が「§8 の P1」と本書の節を指す所）も、本書に依らない文に直す（Phase D で本書が消えても切れないように）。変えるのは `ContentPinFile.cs` と `ContentPinFileTests.cs` だけ。起点 filter を走らせ、§6 に「差し戻しの B（5 巡目）」の節を足す。C' の受け取る裁定（C' 用決定記録）: Q1 は owner が差し戻しを認め、上の要件で直す。Q2 は Phase D の harvest、Q3 の後半は workflow の文書へ移送することを受け入れる。
  - 次の Phase・役割（C' の 2 巡目の前）: C'（2 巡目、最終 C'）→ Phase D。2 つの bundle（head `3d969abb`）は 2026-12-02 に生成した（下の「bundle の生成（2 回目）」）。C' の 2 巡目は `cprime-blind-r2.md` の案内だけで取得する（1 巡目の `cprime-blind.md` と他の案内は読まない）。判定 C は 4 回目で GO（§7「判定 C（判断担当、4 回目）」）。各担当は 1 つの役割だけを行い、他の担当を起こさない。
  - 次の作業（bundle の生成。2026-12-02 に済み）: implementation head 欄の commit から、判定 C の evidence bundle と C' の blind audit bundle を同じ head で作り直す（前の head `9cf79bd2` の 2 つの bundle は流用しない。構成は上の 2 つの欄と [レビュー証拠](../../.agents/skills/osm-workflow/references/review-evidence.md) に従う）。判定 C の原記録は下の「原記録の所在」の 4 回目の物、照合は `TestResults/s43d-judgment-c4/judge-20261202-4/`。C' の bundle には判定 C・発見 C の所見を入れない。
  - 次の作業（判定 C）: 実行担当が implementation head 欄の commit で §5 の判定必須テストを全て走らせ直し（起点 filter、全 EditMode 回帰、基盤の offline test、E 系列）、生の結果と所在を §7 に書く。判断担当は別の session で §5 の照合規則で照合する。前の head の判定 C・bundle の結果は流用しない。発見 C（5 回目）は O3 の修正を要件 (1)〜(6) で照合し、阻害する指摘は無かった（§7）。B と C の差し戻しは 4 巡目で上限に達したので、判定 C で阻害する指摘が出たら B へ戻さず、本票に書いて owner に返す。
  - O3 の直し方の要件（差し戻しの B（4 巡目）が直した。発見 C の入力）: 指摘 O3 = owner の修正差分レビュー P2 と owner の意向（2026-12-02T13:10Z・13:10:59Z、PR #222 の会話）。進行役の決定（3 巡目の票は「新しい asmdef 参照や package を足さない」とだけ決め、使える既存の parser を確かめずに方法を B に任せたため独自走査になった。その反省で、方法をここで決める）: (1) 独自の字句走査（`PinsArrayProblem`・`ReadString`・`SkipValue` とそれだけが使う補助）を全て消す。(2) pin の file の本文は `System.Text.Json` の `JsonDocument` 1 つで解釈し、`JsonUtility` を pin の file の読みから外す（二重解釈をなくす）。進行役の確認: `SampleGame.DependOnAll.Editor` は `overrideReferences: false` で、生成された csproj は Unity の BCL の `System.Text.Json` を参照しており、Framework の `OneStarMaker.Foundation` も同じ名前空間を使っている。asmdef・package・`packages.config` の変更は要らない見込み。足さないと compile できない時は、その事実と要る変更を §6 と本票に書いて止まる。(3) 契約は 3 巡目の物を保つ: 最上位が object、`version` が整数の 1、`pins` の名前（大文字小文字を区別）の property がちょうど 1 つで値が配列（無い・`null`・配列でない・2 つ以上は `Unreadable`）、`"pins": []` だけは pin なし、entry の値の検査・重複の拒否は今までどおり。加えて、配列の要素が object でない（§7 の C4-1、例 `"pins":[1]`）と、要素の 4 つの値が文字列でない物も `Unreadable` にする。最上位の未知の key は今までどおり無視する（契約を広げない）。(4) malformed な JSON（末尾のカンマ、閉じ括弧の種類の違い、root の後の余分な文字、comment、空の本文）は `JsonDocument` の既定の options（`AllowTrailingCommas` false、`CommentHandling` Disallow）で `JsonException` になり、理由つきの `Unreadable` になる。代表例を test に足す。(5) `ContentPinFileTests` の 3 巡目までの case の期待（読めるか・読めないか）は変えない（理由の文言の変更は可）。E 系列の driver が書く pin の file が従来どおり読めることを確かめる。(6) 変えるのは `ContentPinFile.cs` と `ContentPinFileTests.cs` だけ。汎用の JSON parser を自作しない。起点 filter を走らせ、§6 に「差し戻しの B（4 巡目）」の節を足し、3 巡目の節の「独自走査」が O3 で消えたことを書く。 その後の発見 C・判定 C・bundle・C' は §5 と既存の取り決めに従う。判定 C は新しい head で §5 の判定必須テストを全て走らせ直す（起点 filter、全 EditMode 回帰、基盤の offline test、E 系列）。C'（2 巡目）は前巡の記録の後の修正差分（O2・O3）を中心にする。
  - O2 の直し方の要件（差し戻しの B（3 巡目）が直した。発見 C の入力）: 指摘 O2 = owner の再レビュー（2026-12-02T08:27Z、PR #222 の会話）。`ContentPinFile.Parse` の `document.pins ?? Array.Empty<Entry>()` は、版 1 で `pins` の key が無い・`null`・配列でない文書を pin なしとして head を取りうる。進行役の決定: fail-closed にする（許容して書き手の契約に書く案は採らない。理由: 壊れた pin の file を黙って head に切り替えない、という D-3 と C1 の修正の契約に揃える）。直し方の要件: (1) 版 1 で `pins` の key が無い・`null`・配列でない文書は、理由と path を持つ読めない pin（`Unreadable`）にする。(2) `"pins": []`（明示の空配列）だけは今までどおり pin なし。(3) `JsonUtility` はこれらを区別しないので、本文の JSON の最上位に `pins` の配列があることを別に確かめる（方法は B が決める。新しい asmdef 参照や package を足さない）。(4) `ContentPinFileTests` に key が無い・`null`・配列でない（object・文字列・数）・空配列の case を足す。(5) 変えるのは `ContentPinFile.cs` と `ContentPinFileTests.cs` だけで、pin の file の置き場所・形の他の部分・拒否の形・責務配置・公開面は変えない。§8 の P1（key の書き違い・配列でない）はこの修正で同時に閉じるので、§6 の記録に P1 との関係を書く。起点 filter を走らせ、§6 に「差し戻しの B（3 巡目）」の節を足す。§2.7・§4 に当たる（Framework の変更が要る等）なら本票に書いて止まる。その後の発見 C・判定 C・bundle・C' は §5 と既存の取り決め（判定 C の実行担当と判断担当の分離、bundle は同じ head から、C' は blind）に従う。C'（2 巡目）は全体の初見監査ではなく、前巡の記録の後の修正差分と O2 の解消を中心にし、C' の受け取る裁定は無い（1 巡目は阻害なし）。
  - 原記録の所在（この票を書いた worktree `osm-s43d` の `TestResults/` の下。git 管理外、ローカルだけ）: head `5985852e` の判定 C（実行担当、5 回目）の原記録は、全 EditMode 回帰 `1efcc139-ae6c-459f-be0d-aa2121014bb9/`、offline と audit `s43d-judgment-c5/offline-20261202T152019/`、E 系列 `scenario/s43d/s43d-jc5/`、driver と runner の起動の出力と PID `s43d-judgment-c5/`（判断担当の照合はまだ無い）。head `3d969abb` の判定 C の原記録は、全 EditMode 回帰 `b9c96efa-9145-4b85-9587-8c1d63f8bd13/`、offline と audit `s43d-judgment-c4/offline-20261202T133138/`、E 系列 `scenario/s43d/s43d-jc4/`、外から止めた note と driver の出力 `s43d-judgment-c4/`、判断担当の照合 `s43d-judgment-c4/judge-20261202-4/`。前の head `9cf79bd2` の判定 C の原記録は前の票のとおり（全 EditMode 回帰 `60e8bb0e-a752-4700-9075-6723e4dd2f32/`、offline と audit `s43d-judgment-c2/offline-20261202T060728/`、E 系列 `scenario/s43d/s43d-jc2/`、外から止めた note と driver の出力 `s43d-judgment-c2/`、判断担当の照合 `s43d-judgment-c2/judge-20261202-2/`）。stage した 2 つの bundle の元（selection の root）と selection・stage の出力は `s43d-bundles/`。固定した写しは上の 2 つの bundle。
  - 読む範囲: owner は §0 と §8「2 巡目」の Q1。差し戻しの B（5 巡目を認めた時）は §0、§2.7、§3、§4、§5、§6、§8「2 巡目」の Q1。発見 C・判定 C は `SKILL.md` の表と §0。C' は blind 入力だけ。Phase D は §0、§2.7、§6、§7、§8、§9。
  - 引き継ぐ commit: この票を含む commit（SHA は PR の状態ブロックと起動指示で渡す）。implementation head は上の欄で、そこから引き継ぐ commit までの差は本書だけ。
  - 必要な権限: Artifact Storage の `fetch`（通常操作。network と資格情報を使わない。新しい worktree では Artifacts の 3 project の Release build が先に要る）。task の終了には owner の決定の record が要る。push と PR の状態ブロック・本文の更新（C / C' の結果の要約は Phase D で初めて本文に書く）は進行役。`evidence promote` は owner の指示がある時だけ。Unity は判定 C が使う（sandbox 外の実行。新しい worktree では起動の前に `git lfs checkout` を走らせ、`run-tests.ps1` の前に Harness README の終了 stall の停止規則を読む。E 系列は検証用の checkout X・Y、batch の publish、窓のある Editor）。bundle の生成は Artifact Storage の `stage`（AGENTS.md の事前承認の節に従う）。
  - 停止規則: §2.7。O3 の直し方が上の (6) の範囲に収まらない・asmdef か package の変更が要る・§4 の「Phase A へ差し戻す条件」に当たる時は本票に書いて止まる。B と C の差し戻しはこの 4 巡目が上限なので、この後の C で阻害する指摘が出たら B へ戻さず、本票に書いて owner に返す。マージの判断と §8 の移送先の採否は owner が決める。
  - 担当の運用（owner の条件、2026-12-02。Phase C 一式と C'、その間の B の修正の担当に当てはまる）: 担当は CLI の非対話の session で動く。owner はリモートで答えられない。担当は確認を求めず、§2.7 の停止規則で止まる（owner に返す指摘・資格情報が要る所は本票に書いて止まる）。担当は他の担当を起こさない。push と PR の状態ブロックの更新は進行役が行い、担当は記録の commit までで終える。各 Phase の記録の担当欄に「独立性制約あり（owner 受容）」と書く（担当は全員 Anthropic の Opus でよいと owner が決めた）。cursor-agent（Grok）は使わない。Codex を使う時は `gpt-5.6-luna`・effort medium だけで、最小のプローブで動くのを確かめてから使う（astra・sol は使わない）。
  - PR の timeline（判定 C の実行担当（5 回目）の着手時、2026-12-03）: 2026-12-02T14:41:39Z より後の新着は commit だけだった。
  - PR の timeline: bundle の生成の担当の着手時（2026-12-02）も 2026-12-02T01:34Z より後の新着は無かった。その後の新着は owner の再レビュー（2026-12-02T08:27Z、O2）だけで、差し戻しの B（3 巡目）の着手時（2026-12-02）にそれより後の新着は無かった。その後の新着は owner の修正差分レビューと意向の追記（2026-12-02T13:10:09Z・13:10:59Z、O3）だけで、差し戻しの B（4 巡目）の着手時（2026-12-02）にそれより後の新着は無かった。発見 C（5 回目）・判定 C（4 回目）・bundle の生成（2 回目）の着手時（2026-12-02）も 13:10:59Z より後の新着は無かった。次の担当も着手の前に timeline の新着を見る。C' は PR を読んでいない（Phase D の起動の前の確認は進行役）。
  - 引き渡さないもの: C'（2 巡目）に、新しい head の発見 C・判定 C の結論と疑念候補を渡さない（blind 入力は新しい head から作る）。B result（§6）へ発見 C の所見を転載しない（§6 には修正の事実だけを書く）。1 巡目の C / C' の結論と指摘は Phase D の突合の入力になる。
  - 判定 C（実行担当、5 回目、2026-12-03）: 引き継いだ commit `f912a577`。HEAD が一致・clean、implementation head（`5985852e`）が HEAD の祖先で差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致し、timeline に 2026-12-02T14:41:39Z より後の commit でない新着が無いことを確かめて始めた。§5 の判定必須を走らせ、生の結果と所在を §7 に書いた。照合・判定はしていない。実行担当は Unity の process を外から止めていない（E3 の Editor は基盤が `-KillOnTimeout` で止めた）。この worktree は detached HEAD だったので local の branch `s43d-jc5` で commit した（push は進行役）。担当・モデル: 判定 C の実行担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。独立性制約あり（owner 受容））。次の一手: 判定 C の判断担当を起こす（進行役。判断担当は上の原記録をこの worktree で読む）。
  - 発見 C（6 回目、2026-12-03）: 引き継いだ commit `13492fba`。HEAD が一致・clean、implementation head（`5985852e`）が HEAD の祖先で差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致し、timeline に 2026-12-02T14:41:39Z より後の新着が無いことを確かめて始めた。修正の差分を Q1 の要件と追加の点（`NameEquals`）で照合し §7 に記録した。Unity は起動していない。この worktree は detached HEAD だったので local の branch `s43d-c6` で commit した（push は進行役）。担当・モデル: 発見 C の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。独立性制約あり（owner 受容））。次の一手: 判定 C の実行担当を起こす（進行役）。
  - 差し戻しの B（5 巡目、2026-12-03）: 引き継いだ commit `5d893f50`。HEAD が一致・clean、implementation head（`3d969abb`）が HEAD の祖先で差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致し、timeline の 2026-12-02T13:10:59Z より後の新着が owner の修正差分レビュー（14:41:39Z。status に記録済み）だけであることを確かめて始めた。branch `claude/content-base-selection` は別の worktree が checkout しているので、この worktree では local の branch `s43d-b5-q1` で commit した（push は進行役）。修正 commit `5985852e`（2 file）、起点 filter は 2 回目で全件 Passed（結果は `TestResults/e808ebc9-da8a-4886-a189-e0c4c30ba7dd/`。1 回目は `807b2086-2718-46df-bda3-7067904a75ee/` で key の case が 1 件 Failed）、contract-audit は exit 0（§6）。担当・モデル: 差し戻しの B の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。独立性制約あり（owner 受容））。次の一手: 発見 C を起こす（進行役）。
  - C' の 2 巡目（2026-12-02）: 引き継いだ commit `c3c76e15`。HEAD が一致・clean で、blind bundle の README の base / head が `cde54c45`・`3d969abb` で、`3d969abb` が HEAD の祖先、`3d969abb..c3c76e15` の差が本書だけであることを確かめた（票は監査の後に読み、implementation head の欄が `3d969abb` であることを確かめた）。`cprime-blind-r2.md` の案内だけで取得し、blind bundle だけで監査して §8「2 巡目」に記録した。PR は読んでいない。Unity は起動していない。Q1 の確認に .NET 8 の console を scratchpad に作って走らせた（repo の差分は出ない）。この worktree は detached HEAD で記録の commit を切った（push と PR の状態ブロックの更新は進行役）。担当・モデル: C' の 2 巡目の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。独立性制約あり（owner 受容））。次の一手: owner に返す（進行役が Q1 と上の「次の Phase・役割」の判断を owner に渡す）。他の担当は起こしていない。
  - bundle の生成（2 回目、2026-12-02）: 引き継いだ commit `37db8411`。HEAD が一致・clean、implementation head（`3d969abb`）が HEAD の祖先で差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致し、timeline に 2026-12-02T13:10:59Z より後の新着が無いことを確かめて始めた。task `s43d-content-base-selection` は active（version 1）のままで、Artifacts の 3 project の Release build は既にあった。上の 2 つの bundle を head `3d969abb` から作って stage し、取得案内 `judgment-c-evidence-r2.md`・`cprime-blind-r2.md` を `handoff-guides` に置いた（前の案内 2 つは変えていない）。file 名は保護名の規則（`PackagePolicy`）で点検し、当たる物は無かった（zip の中も同じ）。C' は起動していない。Unity は起動していない。この worktree は detached HEAD で記録の commit を切った（push は進行役）。担当・モデル: bundle の生成の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。Phase A・B・C の結論に関与していないが、Phase B と同じ model なので独立性制約あり（owner 受容））。次の一手: C' の 2 巡目を起こす（進行役）。
  - 判定 C（判断担当、4 回目、2026-12-02）: 引き継いだ commit `db0d886b`。HEAD が一致・clean、implementation head（`3d969abb`）が HEAD の祖先で差分が本書だけ、PR #222 の状態ブロックが §0 と一致し、timeline に 2026-12-02T13:10:59Z より後の新着が無いことを確かめて始めた。実行担当（4 回目）の生の結果を §5 の照合規則で照合し、AC1〜AC11 を全て満たして **GO**（§7）。照合 script・合成 fixture・出力は この worktree の `TestResults/s43d-judgment-c4/judge-20261202-4/`（git 管理外、`SHA256SUMS` つき）。Unity は起動していない。この worktree は detached HEAD で記録の commit を切った（push は進行役）。担当・モデル: 判定 C の判断担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。独立性制約あり（owner 受容））。次の一手: bundle の生成の担当を起こす（進行役）。
  - 判定 C（実行担当、4 回目、2026-12-02）: 引き継いだ commit `84f81335`。HEAD が一致・clean、implementation head（`3d969abb`）が HEAD の祖先で差分が本書だけ、PR #222 の状態ブロックが §0 と一致し、timeline に 2026-12-02T13:10:59Z より後の新着が無いことを確かめて始めた。§5 の判定必須テスト（全 EditMode 回帰に起点 filter を含めた 1 回、基盤の offline test、機械検査、E 系列 run `s43d-jc4`）を走らせ、生の結果と所在を §7 に書いた。結果は全てこの worktree の `TestResults/` の下（`b9c96efa-…/`、`s43d-judgment-c4/`、`scenario/s43d/s43d-jc4/`）。P2 の batch の Unity を終了 stall の停止規則で外から止めた（note あり）。照合・判定はしていない。この worktree は detached HEAD で記録の commit を切った（push は進行役）。担当・モデル: 判定 C の実行担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。独立性制約あり（owner 受容））。次の一手: 判定 C の判断担当を起こす（進行役。判断担当は上の原記録をこの worktree で読む）。
  - 発見 C（5 回目、2026-12-02）: 引き継いだ commit `dc274c19`。HEAD が一致・clean、implementation head（`3d969abb`）が HEAD の祖先で差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致し、timeline に 2026-12-02T13:10:59Z より後の新着が無いことを確かめて始めた。修正の差分を O3 の要件で照合し §7 に記録した。Unity は起動していない。担当・モデル: 発見 C の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。独立性制約あり（owner 受容））。次の一手: 判定 C の実行担当を起こす（進行役）。
  - 差し戻しの B（4 巡目、2026-12-02）: 引き継いだ commit `5c381ce6`。HEAD が一致・clean、implementation head（`c94bd209`）が HEAD の祖先で差分が本書だけ、remote の branch の head が `5c381ce6` で、PR #222 の timeline に 2026-12-02T13:10:59Z より後の新着が無いことを確かめて始めた。branch `claude/content-base-selection` は別の worktree が checkout しているので、この worktree では local の branch `s43d-b4-o3` で commit した（push は進行役）。修正 commit `3d969abb`（2 file）、起点 filter は全件 Passed（結果は `TestResults/31809379-2bb8-4adb-b7c3-57ab047fb8a0/`）、contract-audit は exit 0（§6）。担当・モデル: 差し戻しの B の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。独立性制約あり（owner 受容））。次の一手: 発見 C を起こす（進行役）。
  - 発見 C（4 回目、2026-12-02）: 引き継いだ commit `e291fda7`。HEAD が一致・clean、implementation head（`c94bd209`）が HEAD の祖先で差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致し、timeline に 2026-12-02T08:27Z より後の新着が無いことを確かめて始めた。修正の差分を O2 の要件で照合し §7 に記録した。Unity は起動していない。担当・モデル: 発見 C の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。独立性制約あり（owner 受容））。次の一手: 判定 C の実行担当を起こす（進行役）。
  - 差し戻しの B（3 巡目、2026-12-02）: 引き継いだ commit `05d44496`。HEAD が一致・clean、implementation head（`9cf79bd2`）が HEAD の祖先で差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致することを確かめて始めた。修正 commit `c94bd209`（2 file）、起点 filter は全件 Passed、contract-audit は違反なし（§6）。担当・モデル: 差し戻しの B の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。独立性制約あり（owner 受容））。次の一手: 発見 C を起こす（進行役）。
  - C' の 1 巡目（2026-12-02）: 引き継いだ commit `3fae1f13`。HEAD が一致・clean で、blind bundle の README の base / head が §0 の implementation base / head と一致し、`9cf79bd2..3fae1f13` の差が本書だけであることを確かめた（票は監査の後に読み、implementation head の欄が SHA で HEAD の祖先であることを確かめた）。blind bundle だけで監査し、§8 に記録した。Unity は起動していない。Artifacts の 3 project を Release で build した（git の差分は出ない）。担当・モデル: C' の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。独立性制約あり（owner 受容））。次の一手: Phase D を起こす（進行役）。
  - bundle の生成（2026-12-02）: 引き継いだ commit `7abd383c`。HEAD が一致・clean、implementation head（`9cf79bd2`）が HEAD の祖先で、そこから HEAD までの差分が本書だけであることを確かめて始めた。task `s43d-content-base-selection` を `workflow-task.ps1 start` で始め（version 1）、Artifacts の 3 project を Release で build し（git の差分は出ない）、上の 2 つの bundle を stage して取得案内 `judgment-c-evidence.md`・`cprime-blind.md` を `handoff-guides` に置いた。file 名は保護名の規則（`PackagePolicy`）で点検し、当たる物は無かった（zip の中も同じ）。Unity は起動していない。担当・モデル: bundle の生成の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。Phase A・B・C の結論に関与していないが、Phase B と同じ model なので独立性制約あり（owner 受容））。次の一手: C' の 1 巡目を起こす（進行役。Codex は起動の前のプローブで確かめる）。

### 実測の方法

- 改訂 2（2026-12-02）: `develop` `cde54c45`（本書の branch に merge した clean な tree）で code と文書を読んだ。行数は file の行の数。Unity は起動していない。S4-3c の最終の形は code と、[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-3c の行と「S4-3c から移送した入力」、18 章「宣言からの Play 経路」から読んだ。§1 の現況の表は取り直し、場所は file と member の名前で書く（行番号は書かない）。
- 改訂 1（base `3b79733b`、2026-11-28〜30）の実測と、S4-3b・S4-3c の案を読んだ範囲は §5.1 の各巡の記録に残る。

## 1. 目的と対象外

- 目的: 自分の checkout に対応する base（同じ目的の目的 build のうちの 1 つの revision）を、取得元の head（最後に publish された物）ではなく、bytes と別の経路で届く pin で選んで取得し、Editor の Play（経路 Built と Built + local edits）の base に使えるようにする。pin を書く者（CI、VCS の adapter、人）を後から足せるよう、pin を受け取る側の形（置き場所、形、読む時点、読めない時の扱い）をここで決める。pin が読めない・取得元に無い・digest が合わない時は、head や別の revision に黙って切り替えずに理由を示し、pin の無い利用者の動きは今のまま変えない。
- 利用者: (a) 部分 checkout で編集し、上書きの Play で確かめる開発者（自分の変更から作られた base や、自分の checkout と同じ時点の base を使いたい人）。(b) pin を書く道具の作り手（CI の publish、VCS の adapter、checkout hook。program の外か後続の行）。
- 目的・利用者の改訂の記録: A0 の文言のまま（改訂なし）。
- 対象外（所有は §2.6）:
  - pin を書く仕組み: CI の publish（program §10 の U9）、VCS の adapter と「作業中の変更を CI に渡す手順」（S5）、checkout hook と Play を押した時の取得（S4-3c）。本書は pin を受け取る側だけを持つ。
  - 取得の走り方（LAN の取得元、期限、進捗、合流。S4-3b）と始め方（S4-3c）。`ContentAcquisition` と取得元の型は変えない。
  - 遊べる Player の入口: S4-2 から来た欠陥 (1)(2) と S4-2 の driver の再実行（S4-3d-2 の案）、複数の Player から選ぶ UI（作らないと決めた。§2.2 の D-11）。
  - 上書きの計画の側の「記録の無い base」の 2 件と、manifest の `index` からの見分け（S4-3d-3 の案）。
  - 取得元が持つ revision の一覧、目的をまたぐ catalog、互換でない head の下の古い互換な revision へ進むこと（要らない・進まないと決めた。D-5・D-6）。`ContentPurposeIndex.Select` の製品の呼び手（D-7）。
  - 選んだ base の記録の file が壊れている時の上書き（program §10 の U11 の (x)。所有なしのまま）。

- 現況（`develop` `cde54c45`。改訂 2 で取り直した）:

| 事実 | 場所 | 本書に効く点 |
|---|---|---|
| 取得の要求は任意の pin（`ContentPin`: revision と小文字 64 字の digest。生成の時に形を検査する）を持ち、調停は pin があれば head と申告を使わず pin の組を対象にする。`PinnedOnly` の取得元は pin が無ければ「pin が要る」と残して飛ばす | `Runtime/BuildContent/Distribution/ContentAcquisitionTypes.cs`（`ContentPin`、`ContentAcquisitionRequest.Pin`）、`ContentAcquisition.cs`（対象を決める段）、test `ContentAcquisitionTests` | pin を運ぶ口は Framework に既にある。本書は Framework を変えずに、host が pin を入れる |
| 製品で `ContentPin` を作る code は無い（`new ContentPin(` は test だけ）。製品で取得の要求を作るのは `ContentAcquireLauncher.TakeSnapshot` の 1 か所、`ContentAcquisition.AcquireAsync` を呼ぶのは `ContentAcquireLauncher.DefaultPorts` の 1 か所。取得を始める入口は 3 つ（窓のボタン `PlayEntryWindow` → `Start()`、Play の入口 `PlayEntryInterceptor` → `Start(PlayEntry)`、依頼の処理 `ContentAcquireRequests` → `Start(Request)`）で、全て `Start(ContentAcquirePorts, string trigger)` → `TakeSnapshot` を通る | `unity/Assets/SampleGame` と `unity/Assets/OneStarMaker/Scripts` を `new ContentAcquisitionRequest`・`AcquireAsync(`・`ContentAcquireLauncher.Start`・`new ContentPin(` で grep | pin を `TakeSnapshot` で要求と key に入れれば 3 つの入口の全てに届く。改訂 1 の AC9（Phase B の base で開始の経路を列挙する）は、この事実で閉じた（§5.2） |
| `Start(ports, trigger)` は main thread の同期の区間で設定を 1 回読み（`TakeSnapshot` → `ports.LoadSettings`）、要求と合流の key `ContentAcquireKey`（RunPurpose・cache root・budget・取得元の root・LAN の URL）を作る。読みが投げれば `Refused`（番号を使わず直近の結果を変えない）で、public の `Start()` の wrapper はそれを新しい番号の `Failed` にする。合流は `Admit`（key の等しさ）だけが決め、key が違えば走っている操作の id を持つ `Deferred`（wrapper では新しい番号の `Rejected`） | `ContentAcquireLauncher.cs` の `Start`・`TakeSnapshot`・`Admit`・`Unstarted` | 読めない pin を設定の読みの失敗（`TakeSnapshot` が投げる）にすれば、今の `Refused`・`Failed` の道に新しい枝なしで乗る。pin の読みの結果を key に足せば、合流の判断は `Admit` のまま |
| `SameInputsAsNow(operationId)` は、走っている操作なら snapshot の key、終わった操作なら id ごとの結果（`ContentAcquireOutcome` の `keyRunPurpose` など 5 つの欄。`ContentAcquireOutcomes` が JSON で `SessionState` に保存）から key を作り直し、今の設定の key と `Admit` で比べる。Play の入口は、待った取得の後にまだ候補が無い時（先行の待ちでない時。自分の取得が取り消された時も呼ぶ）にこれを呼び、偽なら「取得の間に設定が変わった」で止める | `ContentAcquireLauncher.SameInputsAsNow`・`Finish`、`ContentAcquireOutcome`、`PlayEntryTransaction`（待ちの後の判定の ⑤） | key に pin を足すなら、結果にも pin の欄を足して作り直しに入れる。入れないと、pin の取得が終わった後に作り直した key に pin が無く、pin を変えていなくても偽になる（pin の revision が取得元に無い時、取得の `NotFound` ではなく「設定が変わった」で止まる。E6 (a) の理由が `Canceled` になるのも、この比較が真を返すことに依る） |
| 取得が `Acquired` か `AlreadyInstalled` で終わると、選んだ base の記録（`UserSettings/OSMContentBaseSelection.json`、cache root・contentSet・target ごと）を書き（失敗は Warning）、`PlayEntryCandidates.Select` で Play が使う revision（`playRevision`）を確かめる。Play の入口の `CollectFacts` は、取得が走っていなければ `Select` に記録の読みを渡す。`Select` は記録の組と同じ install を「選んだ時刻より後の新しい install が無い限り先頭」に並べて検証し、記録が使えない時は Warning で Play を拒まない。installed の directory が無い時は候補なし・理由なしを返す | `ContentAcquireLauncher.Complete`、`ContentBaseSelection.cs`（135 行）、`PlayEntryInterceptor.CollectFacts`・`SelectUnlessAcquiring`、`PlayEntryCandidates.Select`（209 行） | pin の組の拘束を `Select` の 1 か所に置けば、Play の入口と取得の `playRevision` の両方に効く |
| S4-3c の Play を押した時の取得: 判定が `NoVerifiedCandidate` の時だけ `Start(PlayEntry)` を呼び、`Started`・`Joined` は終わりを待ち、`Deferred`（id あり）は先行の終わりを待ってから 1 回だけ自分で始め、`Refused` は理由を足して `Blocked` にする。待ちの後は判定をやり直し、候補があれば Play に入り、まだ無ければ「設定が変わった」か取得の理由で止まる。依頼の処理は `Deferred` を戻し、`Refused` を Warning を出して消す | `PlayEntryTransaction.cs`（445 行）、`ContentAcquireRequests.cs`（377 行）、18 章「宣言からの Play 経路」の「Play を押した時の取得」「取得の依頼」 | 候補を pin の組だけにすれば、pin と違う install しか無い時に Play を押すと pin の組の取得が始まる。入口と依頼の処理の file は変えずに済む |
| `ContentAcquireLauncher.cs` は 901 行で、結果の DTO・中断の理由・口・設定・合流の key・合流の答え・きっかけの名前・始まり方の 2 つの型・進捗の view の 10 個の型（約 280 行）と、launcher 本体（約 620 行）を 1 file に持つ。S4-3c は「1 回の操作の始め方と終わり方」の 1 責務として分けず、次に launcher に責務を足す行が型の file を分けるかを決めると送った | `ContentAcquireLauncher.cs`、program「S4-3c から移送した入力」の launcher の項 (3) | 本書が変える型（設定・key・結果）は全て前半の型の側にある。前半には launcher を使う側が読む契約と、launcher 自身の入力・規則が混ざる（D-14） |
| 取得元は revision を指定した照会に、head の revision と違えば root の直下の `<revision>/transport.json` を開けた時に申告の digest の無い `Found` で答える（手元の取得元も LAN の取得元も `IndexedContentOrigin`）。publish の公開先は `artifacts/bs2b/transport/<identity>/` で、manifest の `revision` は build の identity と同じ | `IndexedContentOrigin.cs`（`FindAsync`、`ContentOrigins.Http`）、`Editor/Build/Content/ContentTransportPublisher.cs`、`SampleGameContentBatch.cs` | 手元・LAN の publish 済みの directory から、pin の revision を Runtime を変えずに取れる |
| batch は publish の後に結果 file `last-result.json`（`identity`・`manifestSha256`・`declaration` などの欄）を確定し、その後に取得元の head を今回の publish に書き換える。head は「最後に成功した publish」で、同じ取得元の root に publish する全ての checkout が動かす | `SampleGameContentBatch.cs`（`BuildAndPublish`） | 別の checkout や後の publish が head を動かすと、head の取得は自分の checkout と違う時点の base を取る。結果 file の 2 欄は pin の値そのもの |
| 経路 Built + local edits の上書きの base は、入口が選んだ候補の install である。計画は base の manifest の `sourceFiles` と閉包の記録を手元の file と比べて編集を出すので、base が checkout と違う時点の物なら、開発者が触っていない差も編集として出る（18 章は「base より古い checkout は編集として計画に出る」と既知の制約に書く） | `PlayEntryCandidates.Select`、`Editor/Build/Content/ContentOverlayPlanner.cs`（225 行）、[18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「上書きの build と逆引き」の「検出に現れないもの」 | 「自分の base」を取れば、計画に出るのは自分の差だけになる。逆に違う時点の base では要らない上書きが作られる |
| 取得元の差込口は照会（`FindAsync`）と bytes を開くこと（`OpenArtifacts`）だけで、revision の一覧を返す口は無い。調停は digest が対象と同じで互換でない時 `TargetUnusable` で終わり、別の revision へ進まない。13 章は一覧と古い互換な revision へ進むことを「まだ保証しないこと」に書く | `ContentOrigin.cs`（`IContentOrigin`）、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「取得元と取得」の段 3 と「まだ保証しないこと」 | 一覧が無いと「古い互換な物へ進む」は作れない（D-5・D-6） |
| `ContentPurposeIndex.Select` の製品の呼び手は無い（grep で test だけ）。13 章は「選んだ build は install と登録の検証を省かずに通す」と書く | `ContentPurposeIndex.cs`、13 章「目的 build の索引と選択」 | 本書が呼び手を足さなければ、検証に通す項目の対象が生じない（D-7） |
| 遊べる Player の入口は、`players/` の下の ordinal で最大の identity の Player だけを選び、使えなければ古い Player へ戻らない。base は Player 自身の build の revision と digest の install だけに決める。入口は `player-compat.json` の `identity` を選んだ Player の identity と比べず、観測の 1 回分は Player の log を読んでから process の生死を見る | `PlayablePlayerLocator.cs`、`PlayEntryCandidates.ResolvePlayerBase`、`PlayerOverlayLaunch.cs`、`PlayerCompatibility.cs`、`PlayerOverlayStartupObserver.cs`、18 章「遊べる Player に上書きを重ねて起動する」 | Player の base は pin と別の規則で既に固定されている（D-11）。欠陥 (1)(2) は本書で変えない（S4-3d-2 の案） |
| 計画は記録の有無と root の状態から「作り直せない」理由を決め、`NotInBase` は記録が「あり」で集合に無い root の source が欠けた時に付く。Play は理由を 3 つの組に分けて毎回示し、止めない | `ContentOverlayPlanner.cs`、`PlayEntryOverlay.cs`、18 章「宣言からの Play 経路」の 9 の「作り直せない root」 | 「NotInBase で止めるか」は S3-4b の owner の裁定（止めずに示す、黙らせる設定は無い）と同じ答えにする（D-10） |
| S4-3a〜3c の検証の driver は基盤の上で、X の batch の publish、Y の管理する file（Delivery の設定・取得元の場所）、窓のある Editor での取得と Play、固定 patch（`PlayerOverlayEdits/ac01-title.patch`）、模擬の LAN の server（`tools/s43b-lan-server.ps1`、`Start-ScenarioHelper`）、依頼の公開入口（`tools/content-acquire-request.ps1`）、取得の途中で止める barrier（`ContentAcquirePorts.WithAcquire` で取得の関数だけを包み、reflection で internal の `Start(ContentAcquirePorts, string)` を呼ぶ）を使う。基盤の offline test は 3 つの driver の列を構文木で走査する | `tools/s43a-local-origin.ps1`（507 行）、`tools/s43b-lan-origin.ps1`（604 行）、`tools/s43c-acquire-triggers.ps1`（974 行）、`tools/Harness/Tests/ScenarioDriver.Tests.ps1`（走査の列）、[Harness README](../../tools/Harness/README.md)「実機の検証の scenario」 | 本書の E 系列は同じ形で書け、基盤に足す操作は無い |

- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの（誰がいつ） | 目的からの正当化 |
|---|---|---|---|
| U1 pin を置く・変える | checkout の `UserSettings/OSMContentPin.json` の entry 1 件（contentSet・target・revision・manifestSha256）。実行時の操作。CI・VCS の adapter・hook が書くまでの間は人か外部の道具が書く（値は batch の結果 file の `identity` と `manifestSha256` を写す） | pin を読む時点（取得の開始のたびと Play の入口の判定のたび。自動）。pin が head より優先すること（規則。既定値） | 目的の「bytes と別の経路で届く pin で選ぶ」。どの revision が自分の checkout に対応するかは、pin を書く者だけが知る事実で、program の中に機械が導ける出所が無い（U9・S5） |
| U2 取得する（今ある操作） | 「Acquire content」のボタン（変えない） | pin があれば pin の組、無ければ head（自動）。結果の digest の出所 `Pinned`（自動） | 入力を増やさない |
| U3 Play を押す（今ある操作） | なし（変えない） | pin がある時は pin の組の install だけで Play し、無ければ取得（S4-3c）して入り、取れない時と pin が読めない時は理由を示して止まる（自動。D-4） | 目的の「自分の base を使う」「黙って切り替えずに理由を示す」 |
| U4 pin を外す | entry か file を消す（実行時の操作） | 外した後は head の規則（既定値） | pin の無い利用者と同じ動きに戻れる |
| U5 pin を書く道具を作る（利用者 (b)） | file の形に従って書く（開発時の宣言） | 読む側の検査と規則（host。変えない） | 目的の「pin を書く者を後から足せる」。読む側の形を決めれば、書く側は API なしで足せる |

自己点検: 目的が求める入力は pin そのもの（U1）だけで、U2・U3 の操作は今と同じ。pin を置かない利用者に入力は無く、動きも変わらない（§2.3 の N2）。target は host の固定値だが entry に持たせる（D-2 の理由）。

## 2. 意思決定と受け入れ境界

### 2.1 用語（S4-3a の用語に足す物）

- **自分の base:** 開発者の checkout に対応する目的 build の revision。対応を決めるのは pin を書く者で、本書の code は対応の正しさを判定しない。
- **pin の file:** checkout ごとの `UserSettings/OSMContentPin.json`（git 管理外）。host（SampleGame）の形で、Framework は知らない。
- **pin の経路:** pin の file → 取得の要求の `Pin` と合流の key → 選んだ base の記録 → Play の候補（pin がある時は pin の組の install だけ。D-4）。

### 2.2 設計の決定（担当が決めた物。理由つき）

- **D-1 規則:** 取得の対象は、(1) この checkout の pin の file にその contentSet と target の entry があれば、その組、(2) 無ければ申告を認める取得元の head（今のまま）、(3) どちらも無ければ `NotFound`。revision の名前の大小、install の時刻、publish の新しさでは選ばない。理由: 「自分の」を決める事実は checkout の側にあり、取得元の head は全ての checkout が動かす共有の値なので、head を規則の主にすると後の publish に引きずられる（§1 の現況の 5 行目）。
- **D-2 pin の置き場所と形:** checkout の `UserSettings/OSMContentPin.json`。形は `{"version":1,"pins":[{"contentSet","target","revision","manifestSha256"}]}`。取得の開始のたびに読み、Editor の中に写しを持たない（取得元の場所の file と同じ扱い）。製品の code は pin の file を書かない。理由と退けた代替:
  - git 管理外の checkout ごとの file にするのは、pin が「この checkout の」事実で、書く者（hook・VCS の adapter・人）が checkout の操作と一緒に書けるからである。
  - 退けた: (i) tracked の file（VCS が checkout と一緒に運ぶ）。CI が build の後に commit する仕組み（U9）が要り、build と commit の順で pin が 1 つ遅れ、commit が増える。(ii) 取得元の側で source の revision から build を引く対応表。checkout の source の revision を知る口（VCS の adapter、S5）が要る。どちらも後から書く側として足せる（書いた結果を同じ file に置けばよい）。
  - target を entry に持たせるのは、head と選んだ base の記録が (contentSet, target) の key なので、target の無い pin が後で足す target に黙って当たらないようにするためである。
- **D-3 読めない pin:** file はあるが読めない・版が 1 でない・その contentSet と target の entry が 2 件以上・entry の値が `ContentPin` の検査に落ちる時は、取得を始めずに拒む（理由に pin の file の path と読めない理由。cache と選んだ base の記録に触れない）。head に戻らない。理由: 利用者は pin を置いた時点で head を使わない意思を示しているので、読めない pin を「pin なし」と読むと別の base へ黙って切り替わる（program §4.1）。他の contentSet の entry だけが壊れていても、その entry だけを無視しない（file 全体を読めないとして扱う）。理由: 1 つの file の一部だけを信じる規則を作らない。**拒否の形（改訂 2 で今の code に合わせた）:** 読めない pin は設定の読みの失敗とし、`TakeSnapshot` が理由（path と読めない理由）を持つ例外を投げる。今の道のまま、きっかけの `Start(trigger)` は `Refused`（番号を使わず直近の結果を変えない。Play の入口は `Blocked`、依頼の処理は Warning を出して依頼を消す）、public の `Start()` の wrapper は新しい番号の `Failed`（`reason` に path）になる。`Start` に新しい枝を作らず、`reason` の文字列で制御を分けない。`ContentAcquireOutcome.state` の doc の文に、`Failed` の理由に pin の file が読めないことを含むと足す。
- **D-3a 合流の判断に pin を入れる（外部計画レビュー X-1・Y-1・P1-2。改訂 2 で終わった操作の key を足した）:** pin の file の path は設定が持ち（製品は `LoadSettings` が既定の path を入れ、constructor の既定は「読まない」）、`TakeSnapshot` が同じ同期の区間で file を 1 回読んで宣言の (contentSet, target) の読みの結果（pin なし、または revision と digest）を取り出して、要求の `Pin` と合流の key `ContentAcquireKey` の欄に入れる。合流・待ち・始めるかは今のまま `Admit` が key の等しさで決めるので、pin が違えば `Admit` は `Reject` を返し、きっかけでは走っている操作の id を持つ `Deferred`、wrapper では新しい番号の `Rejected` になる。新しい比較の関数は並べず、3 つの入口は pin を自分で読まない。worker は pin を読み直さない。**終わった操作の key:** 結果の DTO `ContentAcquireOutcome` に key の pin の欄（revision と digest。pin なしは空）を足し、`Finish` が書き、`SameInputsAsNow` が作り直す key に入れる。理由: Play の入口は待った取得が終わった後に `SameInputsAsNow` を呼ぶ（§1 の現況の 4 行目）ので、欄が無いと pin を変えていなくても「設定が変わった」で止まり、取得の本当の理由（`NotFound` など）が出ない。読めない pin の今の設定は `TakeSnapshot` が投げるので、`SameInputsAsNow` は今のまま偽と理由を返す。理由: 合流の判断は `Start` の main thread の同期の区間で決まり、規則は key の 1 か所だけになる。払う物: 走っている取得と pin が違う時、窓のボタンは終わるまで待ってもう一度押す。Play の入口は待ってから自分で始める。
  - **待ちの間に pin が変わった時（横断計画レビュー P1-2 の後半）:** pin A で始まった取得を Play が待っている間に pin を B に書き換えると、取得は A を取って記録を書く（A の取得を頼んだので切り替えではない）。待ちの後の再判定は D-4 で A を候補にしない。B が install 済みでなければ `NoVerifiedCandidate` になり（B が install 済みなら待ちの後の判定の ③ で B の Play に入り、これも pin の revision での Play である）、待ちの後の判定の ⑤（`SameInputsAsNow` が偽）で「取得の間に設定が変わった。もう一度 Play を押す」の `Blocked` になる。もう一度押すと B を取って B で Play する。A で Play に入ることは無い。合流しない（N1a）ことと、最後に pin の revision で Play する（N4）ことを別の主張として持ち、両方を単体（AC10）と実経路（E6）で確かめる。
- **D-4 Play の扱い（横断計画レビュー P1-1 を採用。改訂 2 で owner の裁定の項から担当の決定に移した。§5.2）:** Play ボタンの入口は pin の file を読み、その宣言と target の pin がある時は、pin の組（revision と digest）の install だけを Play の候補にし、他の install を候補にしない。pin の組の install が無い・検証に通らない時（installed の directory が無い時を含む）は、候補が無いとして `Failure` に pin の行（pin の revision と file の path）を足す。pin の file が読めない時も候補を作らず、`Failure` に読めない理由と file の path を足す。判定（`PlayEntryDecision`）は今のまま `NoVerifiedCandidate` になり、S4-3c の Play を押した時の取得が pin の組を取って Play するか、理由を示して止まる（読めない pin は `Refused`、取れない pin は取得の理由）。pin が無い時の並び・`Warnings`・`Failure` は今のまま（N2）。`NoVerifiedCandidate` より前の判定の行（明示の Play の設定を含む）は今のまま pin より先に当たる。経路: `Select` に任意の pin の読みの結果の引数を足し、`CollectFacts` は pin の読みを渡すだけで、`Failure` は今の経路（`PlayEntryDecision` の候補なしの行）で拒否の理由に載る。`PlayEntryDecision` は変えない。取得の操作の `playRevision`（`RunAsync` が `Select` で示す Play の revision）も同じ pin で選ぶ。理由: 「自分の base を使う」目的は、pin を置いた利用者が別の revision で Play に入らないことで満たされる。Warning だけでは、checkout B・pin B・install 済み A・B が未取得の時に A で Play に入る（横断計画レビュー P1-1）。拘束しても S4-3c の取得のきっかけ（判定が `NoVerifiedCandidate` の時だけ）と待ちの後の順は変わらない。
- **D-5 取得元の revision の一覧と目的をまたぐ catalog:** 作らない。理由: 選ぶ規則は pin（revision を名指す）と head（1 件）で閉じ、一覧から選ぶ利用者の操作は目的に無い（入力を増やす）。catalog は索引の欄の上に後から作れる（program「S2-3 から移送した入力」）。
- **D-6 互換でない head の下の古い互換な revision へ進むか:** 進まない（今のまま `TargetUnusable` で止まる）。理由: 進むには一覧が要り（D-5）、古い base は checkout と時点がずれて要らない上書きを作る（現況の 7 行目）。古い revision が要る人は pin で名指す。program §3.1 の 10 は進むことを禁じていないが、要るのは pin で足りる。
- **D-7 索引:** `ContentPurposeIndex.Select` の製品の呼び手を足さず、上書きの base の選択に索引をつながない。理由: 本書の base は RunPurpose で目的が決まった後の revision の選択で、「どの目的 build が Scene X を含むか」（索引の問い）を問わない。「索引で選んだ build を install と登録の検証に通すこと」は、最初に `Select` を製品で呼ぶ行（S5 の「Play の入口で索引を使う提案」）の入力のまま残す。
- **D-8 作業中の変更から CI が作った「自分の base」の模擬:** この PC の別の checkout X に固定 patch（作業中の変更の代わり）を当てて batch で publish し、それを CI の build とみなす。手元の checkout Y に同じ patch を当て、pin でその revision を選ぶ。模擬できないもの: CI の machine の差（改行・`Library`。S4-3b・S4-3b-3）、作業中の変更を CI に渡す手順（S5）。この模擬が示すのは pin の受け渡しと上書きの計画の確かめで、異なる machine・改行・`Library` の互換の実証ではない（S4-3b-2・S4-3b-3 の証拠と区別する。横断計画レビュー P2 の 2 つ目）。
- **D-9 base より古い checkout:** 本書の答えは「pin を checkout と一緒に動かす」ことで、checkout の時点を検出しない。理由: 「開発者が触った差」と「checkout が base と違う時点にある差」は、VCS の時点を知らないと見分けられない（S5）。E 系列で、新しい base を pin すると触っていない差が上書きに入り、checkout と同じ時点の base を pin すると入らないことを記録する（§2.3 の S4）。
- **D-10 `NotInBase` の root がある時に Play の前に止めるか:** 止めない。今の入口のとおり、要求すると失敗する組として毎回示す。理由: S3-4b で owner が「作り直せない root があっても止めずに示し、黙らせる設定は作らない」と決め、`NotInBase` はその 3 つの組の 1 つである。code は変えない。
- **D-11 複数の Player から選ぶ UI:** 作らない。遊べる Player の入口は今のまま最新の Player を使い、pin を読まない。理由: Player の base は Player 自身の build に固定されている（S4-1・S4-2 の契約）ので、content の build を名指す pin は Player に当たらない。UI は入力を増やし、目的に要る場面がまだ無い。
- **D-12・D-13（分割）:** §2.5。
- **D-14 launcher の型の file を分ける（S4-3c から移送した launcher の項 (3)。改訂 2 で足し、再レビュー R2-3 で線を引き直した）:** `ContentAcquireLauncher.cs` の前半の型のうち、launcher を使う側との契約の 6 つ（`ContentAcquireOutcome`・`ContentAcquireInterruptions`・`ContentAcquireTriggers`・`ContentAcquireStartKind`・`ContentAcquireStart`・`ContentAcquireProgressView`）を、同じ directory・namespace・asmdef の新しい file `ContentAcquireContract.cs` へ移す。launcher 自身の入力と規則（`ContentAcquirePorts`・`ContentAcquireSettings`・`ContentAcquireKey`・`ContentAcquireAdmission`）と launcher 本体は元の file に残す。移すだけの commit を Phase B の最初に置き、型の名前・可視性・member・doc の文を変えない。理由: 移す 6 つは launcher の外（Play の入口の transaction と record、依頼の処理、窓、検証の driver）が読む結果と始まり方の形で、使う側が新しい事実を要る時に変わる。残す 4 つは口（振る舞いを持つ）・設定・合流の規則（`Equals` の正規化と `Admit`）で、launcher の手順と一緒に変わる（S4-3c は reload の取消の手順のために口に `WaitForWorker` を足した）。launcher 本体を分けない理由: 始め方・終わり方・reload の直前の取消は 1 つの操作の状態（走っている操作・直近の結果・受け付けの閉じ）を共有し、分けると状態を file の間で渡す口が要る。本書の pin は両方の file を変える（契約の側は結果の key の欄、launcher の側は設定・key・手順）。分けなくても本書の変更は成り立つが、900 行の file に変わる理由の違う型を置いたままにしない。払う物: 移動の差分（約 135 行）の commit が 1 つ増える。
- **D-15 S4-3c から移送した残りの項（改訂 2 で足した）:** launcher の項 (1)（reload の直前の取消の後、上限を超えた時と callback の例外の道が利用者の取消でも `interruption` を `CodeUnload` と書く）と (2)（`StartWorker` が投げた時に worker の無い操作が走っているまま残る）は、本書では直さない。理由: 本書の変更は設定の読み・key・要求・結果の欄・候補の選択で、`BeforeAssemblyReload`・`InterruptedOutcome`・`Start` の操作を置く順に触らない。どちらも reload と開始の頑健さという本書と独立した変更理由を持ち、program は受領先を取消の粒度の行か lifecycle API への移行の gate と決めている。(1) の直し方は「上限を超えた worker を利用者の取消と読むか」（依頼が取り直されるかが変わる）の決めと reload の実機の検証を伴い、本書の risk `normal` の範囲を超える。S4-3d の項 (3)（選んだ base の記録の保存の `File.Replace` の失敗。S4-3c のスパイクで 1 回、原因未確認）と U11 の (x)（記録の file が壊れている時の書き直し）も直さない。理由: D-4 で pin がある時の Play の候補は pin だけで決まり、記録は pin の無い利用者の並びにだけ効く。調べるのは記録の書き方の変更理由で、本書と独立する。本書は `ContentBaseSelection.cs` を変えない。

### 2.3 このスライスの問いと、進める最低条件

- このスライスが答える問い: 「自分の base」を checkout ごとの pin の規則で選び、pin を取得の要求と選んだ base の記録を通して Editor の Play の base まで運べるか。pin が無い・読めない・使えない時に、head や別の revision に黙って切り替えないと言えるか。

#### 不変条件（起きてはいけないこと）

| ID | 守る主張 | 主張を崩しうる既存の経路と、探索した境界 |
|---|---|---|
| N1 | pin がある取得（`Start` の中の設定の読みで pin を得た操作）の対象の組は pin の組だけで、head・申告・別の revision の物を結果にしない（pin の revision が取得元に無い・bytes が pin の digest と違う・到着点の同じ revision が違う digest の時も）。合流した `Start` が返すのは走っている操作の結果で、その操作の pin の扱いは N1a が決める | 調停は pin を先に見る（`ContentAcquisition` の対象を決める段、test あり）。崩れうるのは host の側: pin の読みの失敗を「pin なし」と読む経路（D-3）、取得の要求を `TakeSnapshot` の外で作る経路（今は無い。§1 の現況の 2 行目。AC9 で head でも確かめる）、合流で pin の無い操作に乗る経路（外部計画レビュー X-1。N1a と D-3a で塞ぐ）。探索した境界: `unity/Assets/SampleGame` と `unity/Assets/OneStarMaker/Scripts` の要求の生成と取得の呼び出し、3 つのきっかけの入口 |
| N1a | 合流を判断するどの入口（3 つのきっかけの `Start`、Play の入口の待ちの後の `SameInputsAsNow`）も、その時に読んだ pin の読みの結果（pin なし、または revision と digest）と違う pin で始まった操作に合流しない（新しく始めるか、同じ pin の操作に合流するか、拒む）。同じ pin で始まった操作を、終わった後に違う入力と読まない | `Admit` の key の比較と、`SameInputsAsNow` が終わった操作の結果から key を作り直す経路。比較か作り直しが pin を持たないと崩れる。D-3a で塞ぐ |
| N2 | pin の file が無い利用者と、他の contentSet の pin だけがある利用者の、取得・Play・選んだ base の記録は今と同じ | `ContentAcquireSettings` の constructor（test が位置引数で作る。`ContentAcquireLauncherTests`）、`PlayEntryCandidates.Select` の Warning（入口の判定の test は回復の値を完全一致で見る。`PlayEntryDecisionTests.cs`）。pin の file の読みが例外を漏らすと、pin を使わない利用者の Play も壊れる |
| N3 | 読めない pin の取得（`Refused`。wrapper では `Failed`）は、cache root の下に何も作らず、選んだ base の記録を変えない | `StartWorker` は取得の呼び出しの引数の中で `new ContentCacheStore(...)` を作る。constructor は何も作らず、`control/` と `transaction.lock` は操作（`Inspect` などの transaction）の時に作られる（`ContentCacheStore`）。拒否は `TakeSnapshot`（D-3）で、worker を始める前に決まる。記録は `Acquired`・`AlreadyInstalled` の時だけ書く（`Complete`） |
| N3a | 使えない pin の取得（`NotFound`、manifest の digest が pin と違う時の `IntegrityFailure`）は、install を足さず・消さず、選んだ base の記録を変えない。`control/transaction.lock` はできうる（段 2 の `Inspect` が作る） | 調停の段 2 の `Inspect`（`ContentAcquisition`）。段 3 は installer の前に manifest を読んで digest を照合し、違えば installer を呼ばない。installer（容量の確保で古い install を消しうる。13 章）を呼ぶのは、manifest が pin の digest と合い中の file が違う時だけで、その場合は 13 章のまま |
| N4 | pin がある時、Play の入口が自動で候補を選ぶ所（`PlayEntryDecision` の `NoVerifiedCandidate` 以降の行。経路 Built と Built + local edits）では、pin の組の install でだけ入り、他の install・head に黙って切り替えない。利用者が明示した選択（`NoVerifiedCandidate` より前の行。明示の Play の設定と一回の ledger）は今のまま pin より先に当たり、N4 の対象外とする。pin の読みは例外を漏らさない。pin が無い時の候補の並びと判定の規則（`PlayEntryDecision`）は変えない | `PlayEntryCandidates.Select` の並び、`PlayEntryDecision` の行と回復の値（前の行が pin より先に当たる順を含む。再レビュー R2-4）、`CollectFacts`。待ちの後の再判定（取得した revision と今の pin が違う時。D-3a）。pin の読みの例外が漏れると、pin を使わない利用者の Play も壊れる（D-3 の読み口を共有） |
| N5 | 変更は SampleGame の Editor と test と検証の driver に限り、Framework（`unity/Assets/OneStarMaker/`）、遊べる Player の入口（`PlayerOverlay*.cs`・`PlayerCompatibility.cs`・`PlayablePlayerLocator.cs`）、上書きの計画（`PlayEntryOverlay.cs`）に差分が無い。製品の code は pin の file を書かない | 責務マップの外の file への波及。pin の file を書く関数を足すと、壊れた file の上書き（U11 の (x) と同じ性質）が生じる |

#### 成立条件（起きなければならないこと）

| ID | 条件 |
|---|---|
| S1 | pin を置くと、取得元の head が別の revision を指していても、取得は pin の組を `Pinned` で取り（対象を決めた取得元は空）、選んだ base の記録がその組になり、Play（経路 Built）がその revision を使う |
| S2 | X で作業中の変更（固定 patch）を当てて publish した revision を、同じ patch を当てた Y で pin すると、Y の経路 Built + local edits の Play は上書きに入れる root が 0 で build しない。同じ Y で pin を外すと head（X の後の publish）を取り、その変更が上書きに入る |
| S3 | pin と違う install しか無い時は、Play を押すと取得（S4-3c）が pin の組を取り、その revision で Play に入る。pin の組が取得元に無い時と pin の file が読めない時は、Play に入らず、record の拒否の理由に pin の revision か読めない理由と file の path が出る |
| S4 | base より古い checkout（patch の無い Y）で、patch つきの revision を pin すると触っていない差が上書きに入り、patch の無い revision を pin すると上書きに入れる root が 0 になる |

### 2.4 受け入れ条件

| AC | 検証する条件 | 内容（検証の方法） |
|---|---|---|
| AC1 | N1、S1 | 単体（`ContentAcquireLauncherTests`。temp の取得元と cache、実の `ContentAcquisition`）: rev-1 と rev-2 を publish し head が rev-2 の時、pin rev-1 の取得は `Acquired`・revision rev-1・`Pinned`・`targetOrigin` 空で、記録が rev-1/`Pinned`、`playRevision` が rev-1。失敗経路（N3a）: (a) pin の revision が取得元に無い → `NotFound`、cache に rev-2 が無い、install 済みの revision の receipt の集合が前後で同じ、記録は前のまま。(b) pin の digest が rev-1 の `transport.json` と違う → `IntegrityFailure`、cache に rev-1 が無い、receipt の集合が前後で同じ、記録は前のまま。どちらも `control/transaction.lock` の有無は問わない。不合格例: (a) で head の rev-2 を取る |
| AC10 | N1a、N4（D-3a） | 単体（`ContentAcquireLauncherTests`。pin の file は settings が持つ temp の path。取得の port は signal で終わりを止める偽）: pin なしで始めた取得が止まっている間に pin rev-1 を書いて internal の `Start(trigger)` → 走っている操作の id を持つ `Deferred`（合流しない）、public の `Start()` → 新しい番号の `Rejected`（他の取得が走っている）で走っている操作の番号を返さない。pin を変えずに `Start` → `Joined`。pin rev-1 で始めた取得の間に他の contentSet の entry だけを書き換えて `Start` → `Joined`（比べるのはその (contentSet, target) の読みの結果だけ）。pin rev-1 の取得の間に pin の file を壊して internal の `Start(trigger)` → `Refused`（番号を使わず直近の結果を変えない）、public の `Start()` → 新しい番号の `Failed`（`reason` に path）。`SameInputsAsNow` は、走っている操作でも終わった操作（結果から key を作り直す道）でも、pin を変えずに呼ぶと真、pin を書き換えた後・pin の file を消した後・壊した後は偽（読めない pin は設定の読みの失敗として偽と理由を返す。5 巡目の V5-5）。終わった操作の結果の JSON に key の pin の欄がある（改訂 2 で足した）。設定の読みの port が投げる → internal は `Refused`、public はその番号の `Failed` の結果が `_last` に置かれ、例外を出さない。入口の単体（`PlayEntryAcquisitionTransactionTests` に case を足す。偽の facts と偽の合流の答えで、始まり方と待ちの後の ⑤ の分岐を確かめる物で、N1a の pin の比較そのものは launcher の case と E5 (c)・E6 (b) が持つ。再レビュー R2-5）: (i) pin なしの取得が止まっている間に pin rev-1 で Play → 先行の待ち（`Deferred`）→ 終わった後に rev-1 の取得を自分で始め、rev-1 で Play。(ii) pin rev-1 の取得を Play が待つ間に pin を rev-2 にする → 取得の終わりの後に「設定が変わった」の `Blocked`、rev-1 で Play に入らない。(iii) 読めない pin で Play → `Refused` の `Blocked`（理由に path）。(iv) 取得元に無い revision の pin で Play → 取得が `NotFound` で終わり、`Blocked` の理由が取得の `NotFound`（「設定が変わった」でない。改訂 2 で足した）。(iv) だけは合流の答えに、temp の pin の file を読む実の `ContentAcquireLauncher.SameInputsAsNow(ports, id, …)` をつなぐ。不合格例: pin を置いた後の `Start` が pin なしの操作の id を返す。(ii) で rev-1 の Play に入る。(iv) で「設定が変わった」で止まる |
| AC2 | N1、N3、D-3 | 単体: pin の file の読み口（`ContentPinFileTests`）: 無い → pin なし・理由なし。正しい entry → pin。他の contentSet だけ → pin なし。壊れた JSON・版が 1 でない・同じ key の 2 件・digest の形の違い・revision の形の違い → 理由つきで読めない（例外を漏らさない）。取得: 読めない pin → internal は `Refused`、wrapper は `Failed`（`reason` に path）、取得の port が 1 回も呼ばれない。cache は 2 つの初期状態で見る: (i) cache root が無い時は、拒否の後も cache root が無い。(ii) install 済みの revision を持つ cache の時は、拒否の前後で cache root の下の全 file の相対 path と SHA-256 の集合が同じ（`control/` の lock の file を含め、新しい file が無い）。選んだ base の記録は、無ければ無いまま、あれば前後の SHA-256 が同じ。合格例: 他の contentSet の entry だけが壊れている file → `Failed`（wrapper）。不合格例: 同じ file で head を取る |
| AC3 | N2 | S4-3a〜3c の `ContentAcquireLauncherTests`・`ContentAcquireOutcomesTests`・`ContentAcquireRequestsTests`・`ContentBaseSelectionTests`・`PlayEntryCandidatesTests`・`PlayEntryDecisionTests`・`PlayEntryAcquisitionTransactionTests` の既存の case が期待を変えずに通る。加えて、他の contentSet の pin だけがある時の取得が head（`Declared`）を取る |
| AC4 | N4、S3 | 単体（`PlayEntryCandidatesTests`）: pin が候補と違う（install は rev-2 だけ、pin rev-1）→ 候補なし、`Failure` に pin の revision と file の path。pin と同じ install がある → その install が候補（選んだ base の記録が別の revision を指していても）。pin と同じ revision で digest が違う install → 候補なし。pin の file が読めない → 候補なし、`Failure` に理由と path。他の contentSet の pin だけ → pin なしと同じ。pin の file の読みが例外を投げる状況（読めない file）でも、`ContentPinFile` の読みは例外を漏らさず読めない理由を返し、`CollectFacts` と `Select` は例外を出さない（`ContentPinFileTests` と、読めない file を渡した `Select` で見る）。pin が無い時の候補・`Warnings`・`Failure` は今と同じ（AC3）。不合格例: pin rev-1 で rev-2 の install が候補になる |
| AC11 | S3、N4（D-4 の record への経路） | 単体: pin の行を足した `CandidateFailure` の facts を `PlayEntryDecision.Decide` に渡し、rule が `NoVerifiedCandidate` で拒否の理由に pin の行が出る（既存の `PlayEntryDecisionTests` の期待は変えず case を足す）。取得の結果の `playRevision` が pin の revision になる（`ContentAcquireLauncherTests`）。不合格例: 候補が無い時の拒否の理由が「候補が無い」だけで pin の行が無い |
| AC5 | N5 | Phase B の commit が変える file が、§3 の責務マップの file・その新しい file の `.meta`・本書（§6 以降の記録）だけで（再レビュー R2-2）、`git diff --stat <base> <head> -- unity/Assets/OneStarMaker` が空（`<base>` は §0 の implementation base commit）、`PlayerOverlay*.cs`・`PlayerCompatibility.cs`・`PlayablePlayerLocator.cs`・`PlayEntryOverlay.cs` に差分が無い。`ContentPinFile` に file を書く関数が無い（grep で `File.Write`・`File.Replace`・`File.Move` が無い）。D-14 の移動の commit は、`ContentAcquireContract.cs` の namespace の `{` の次の行から対応する `}` の前の行までが、`ContentAcquireLauncher.cs` から消えた行を元の順に連ねた物と byte で一致する（型の間の空行の数の違いは除く。比べた結果を §6 に記録する） |
| AC6 | S1、S2、S4、N1、N1a、N3、N4、S3 | 実 Editor の E 系列（§5 の検証経路）の観測が、X の publish の結果 file から導いた期待（§5 の照合の規則）と全て一致する |
| AC7 | 常時契約 | 全 EditMode 回帰: XML の failed 0 と root result `Passed`（既知の受容は §5） |
| AC8 | N5、基盤の境界 | 基盤の offline test（`tools/Harness/Tests/ScenarioDriver.Tests.ps1` を含む）が通り、走査の列に本書の driver が入る |
| AC9 | N1（開始の経路） | 静的: implementation head で `unity/Assets/SampleGame` と `unity/Assets/OneStarMaker/Scripts` を `new ContentAcquisitionRequest`・`ContentAcquisition.AcquireAsync(`・`new ContentPin(` で grep し（Framework の `ContentAcquisition` の定義と overload の間の呼び出し、test を除く）、製品の箇所が許す一覧（要求: `TakeSnapshot`。取得の呼び出し: `DefaultPorts`。`ContentPin` の生成: `ContentPinFile` の読み口。S4-3d-2 が先に merge していれば、その Player の入口の install の箇所）の外に無いことを §6 に記録する（改訂 2 の時点の列挙は §1 の現況の 2 行目。再レビュー R2-1）。単体（`ContentAcquireLauncherTests`）: 3 つのきっかけの名前（`Manual`・`PlayEntry`・`Request`）で `Start(ports, trigger)` を呼び、pin rev-1・head rev-2 で rev-1 を取る。S4-3d-2 の箇所があれば、pin の file を読まず Player の identity と digest を pin として渡すことを確かめる（D-11・D-12）。不合格例: 一覧の外に箇所があり、その要求が pin を受けない。pin を通すのに新しい公開の入口か状態が要るなら Phase A へ戻す（§4） |

### 2.5 スライス分割の判断（A1 の終わり）

- **契機 1（独立した変更理由の混在）:** program の行に送られた入力には、5 つの変更理由がある。(i) 選ぶ規則と pin の経路（SampleGame の取得と Play の入口）、(ii) 取得元の revision の一覧と catalog、(iii) 上書きの計画の側（base より古い checkout、記録の無い base、`NotInBase`）、(iv) 遊べる Player の入口の欠陥 (1)(2)、(v) 複数の Player から選ぶ UI。
  - (ii)・(v) は「作らない」と決め（D-5・D-11）、code を持たない。(iii) のうち base より古い checkout は (i) の規則で答え（D-9）、`NotInBase` は止めないと決めた（D-10）。
  - **D-12: (iv) を S4-3d-2 に分ける。** S4-3d-2 には、S4-3c の案の O-2 が送る「遊べる Player の入口が base の install を代わりに行うこと」も受ける（外部計画レビュー X-6。S4-3c の O-2 と一緒に owner が裁定する）。S4-3d-2 は遊べる Player の入口の file と、install に使う既存の取得の口の呼び出しを触り、(i) の file（`ContentPinFile`・`ContentAcquireLauncher` の pin の member・`PlayEntryCandidates.Select`）を変えない。テストの方法（Player の build と S4-2 の driver の再実行）も (i) と違う。Player の入口の install は pin を読まない（D-11）ことを S4-3d-2 への入力にする。取得の口を使うなら、その時点の `ContentAcquireLauncher` の pin の読みを通さない呼び方（Player の identity と digest を pin として渡す等）を S4-3d-2 の A1 が決める。本書に残すと、Editor の中だけで閉じる (i) の判定に Player の build（高コスト証拠）が入り、最終証拠ラウンドと暫定 C' が要る。S4-3a の HANDOFF も「S4-3d より先に直す必要が出たら owner が単独の修正として切り出してよい」と書いている。S4-3d-2 は S4-3d と並行してよい。
  - **D-13: (iii) の「記録の無い base」の 2 件（既にある asset だけを指す root の宣言を手元で足した場合、記録に無い root の依存だけが手元に無い場合）と、記録の無い base の欠けた root を manifest の `index` から見分けることを S4-3d-3 に分ける。** 変えるのは Framework の Editor の計画（`ContentOverlayPlanner`）で、所有者・層・テストが (i) と違い、作り直せない理由の値を足すなら public の enum の変更（高リスクの例）になる。base の選び方（どの revision か）と、選んだ base の記録が無い時の計画（その revision をどう読むか）は独立に変わる。
  - (iv) と (iii) の 2 件は program の行の gate（「記録の無い base」「S4-2 の driver の再実行を含む」）にある項目なので、分けることは owner が 2026-12-02 に承認した（§2.9）。
- **契機 2（別の問いの判定に使う受け入れ条件）:** S4（base より古い checkout の観測）は、pin の規則の帰結の確認で、計画の側の改善を判定しない。本書の問いの中に置く。
- **契機 3（高リスクの初回実機で独立して失敗しうる未知）:** 本書は risk `normal`。実機の未知は S2 の 1 つ（§5 の未知の経路）。

### 2.6 ここでは答えない問いと所有する後続

program §8 の「S4-3a から移送した入力」が S4-3d に振り分けた項目と、行の gate の項目の行き先。中身は元の箇所を正とする。

| 入力 | 行き先 |
|---|---|
| 「自分の base」を選ぶ規則、同じ目的の複数 revision から 1 つを選ぶ規則、pin を運ぶ経路、作業中の変更から CI が作った base（模擬）、base より古い checkout（規則で答え、検出はしない） | **本書** |
| 取得元が持つ revision の一覧、目的をまたぐ catalog、互換でない head の下の古い互換な物へ進むか | **本書**（作らない・進まないと決めた。D-5・D-6）。要る時は一覧から選ぶ利用者の操作を持つ行が改めて足す |
| `ContentPurposeIndex.Select` で選んだ build を install と登録の検証に通すこと、上書きの base の選択に索引を使う接続 | S5（「Play の入口で索引を使う提案」。最初の製品の呼び手の行）。本書は呼び手を足さない（D-7） |
| `NotInBase` の root がある時に Play の前に止めるか | **本書**（止めない。D-10） |
| 記録の無い base で root の宣言を手元で足した場合、記録に無い root の依存だけが手元に無い場合、記録の無い base の欠けた root を manifest の `index` から見分けること | S4-3d-3（owner が 2026-12-02 に承認） |
| S4-2 の「行き先を決めていない入力」の (1)(2)、S4-2 の driver の再実行、遊べる Player の入口が base の install を代わりに行うこと（S4-3c の案の O-2 が送る） | S4-3d-2（owner が 2026-12-02 に承認。install の項目は S4-3c の O-2 として 2026-11-30 に承認済み） |
| 複数の Player から選ぶ UI | **本書**（作らない。D-11） |
| base より古い checkout の検出、作業中の変更を CI に渡す手順、pin を checkout の操作で書くこと | S5（VCS の adapter）。hook から書く入口は S4-3c の公開入口の使い方として S5 が決める |
| CI が pin を書く仕組み | program の外（U9） |
| expected identity の無い要求での同名異内容の検出 | S4-3a の振り分けは S4-3d だったが、本書の問い（取得の対象の選び方）でなく、要求時解決の候補の採否の問いである。S4-4 の分け方の案（S4-4a は実測の spike、S4-4c は登録の寿命の spike、S4-4b が製品の行）での S4-4b へ送る案とし、分け方が owner に認められなければ元の S4-4 の行とする。owner が 2026-12-02 に S4-4b へ送ることを承認した（§2.9） |
| 選んだ base の記録の file が壊れている時の上書き（U11 の (x)）、記録の保存の `File.Replace` の失敗（S4-3c から移送した S4-3d の項 (3)。1 回の観測、原因未確認） | 所有なしのまま（U11）。本書は記録の file の書き方を変えない（D-15） |
| reload の直前の取消の後の `interruption` の書き方、`StartWorker` が投げた時に残る操作（S4-3c から移送した launcher の項 (1)(2)） | program の受領先のまま（取消の粒度の行か lifecycle API への移行の gate）。本書は該当の手順に触れない（D-15） |
| launcher の型の file を分けるか（S4-3c から移送した launcher の項 (3)） | **本書**（分ける。D-14） |
| S4-3b・S4-3c・S4-3d の通しの scenario（S4-3c から移送した S4-3d の項 (1)） | **本書**（E6・E7。Phase B と判定 C） |
| pin を書く者が pin の更新を終えてから依頼（S4-3c の公開入口）を書く順 | S5（VCS の adapter。S4-3c も同じ順を S5 へ送った）。本書は依頼が処理の時点の pin を使うことだけを前提にする（§2.8） |

### 2.7 判定定義と停止規則

- GO: N1〜N5（N1a・N3a を含む）と S1〜S4 を AC1〜AC11 が全て満たす。
- NO-GO: AC のどれかが満たされない、または N のどれかを破る順序が示された。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし。
- 決定記録: なし。

### 2.8 他の行との境界と前提

**前提にする他の行の契約:**

- S4-3a の差込口・調停・選んだ base の記録・Play の並び（13 章・18 章）。本書は調停と記録の書き方を変えない。
- S4-3b（merge 済み。PR #221）: pin は `ContentAcquisitionRequest.Pin` のまま、LAN（HTTP）の取得元も revision を指定した照会に答える。取得元の信頼の既定（申告を認める）は、pin がある時は使われない。`Start` は main thread で設定を 1 回読み、合流の key と `Admit` で合流を決める。
- S4-3c（merge 済み。PR #223）: 3 つのきっかけは全て `Start(ports, trigger)` を通り、pin を渡さない。始まり方は `Started`・`Joined`・`Deferred`・`Refused` で、設定の読みの失敗は `Refused`（wrapper は `Failed`）。Play を押した時の取得は判定が `NoVerifiedCandidate` の時だけ始まり、待ちの後の判定で `SameInputsAsNow` を使う。依頼は処理の時点の設定で取得する通知で、書いた時点の revision を固定しない。script の reload の直前に走っている取得を取り消し、自動で再開しない。本書はこれらの契約を変えない（§1 の現況の 2〜6 行目）。
- 実機の検証の基盤（S4-V）。足す操作は無い。

**本書の後の行が使う契約（本書が決める）:**

- S5（VCS の adapter）・checkout hook: pin の file の置き場所と形（D-2）。この file を書けば、取得の始め方に依らず pin が使われる。pin の file を書く入口を製品に足す時は、壊れた file を書き直して他の entry を失わない形を、足す行が決める。pin を書く者は pin の更新を終えてから依頼を書く（依頼は処理の時点の pin を使うので、順が逆だと古い pin で取る。順は S5 へ申し送る。§2.6）。
- S4-3d-2: 本書は遊べる Player の入口の file を変えない。Player の入口の install は pin の file を読まず、自分で要求を作る時は Player の identity と digest を pin に入れて head を取らない（D-11・D-12。AC9）。
- 次に launcher を触る行: 合流の比較は `Admit` と key だけで、key は pin の読みの結果を持ち、結果の DTO の key の欄と揃える（D-3a）。読めない pin は設定の読みの失敗で、`reason` の文字列で見分けない（D-3）。使う側が読む結果と始まり方の型は `ContentAcquireContract.cs`、launcher の入力・規則・手順は `ContentAcquireLauncher.cs` に置く（D-14）。

**Phase B が変える file・member（共有の file は member で書く）:**

- `ContentAcquireContract.cs`（新規。D-14 の移動の先）: 移動の後に、`ContentAcquireOutcome`（key の pin の欄 2 つ、`state` の doc の文。D-3）。
- `ContentAcquireLauncher.cs`: 契約の型を移す。移動の後に `ContentAcquireSettings`（pin の file の path。constructor の末尾の任意の引数で、既定は「pin の file を読まない」（空の path）。製品の `LoadSettings` は既定の path を入れ、test は temp の path を渡す）、`ContentAcquireKey`（pin の revision と digest の欄。等しさに含め、doc の文に pin を足す）、`TakeSnapshot`（`settings` の path から pin の file を 1 回読み、宣言の pin を取り出し、読めなければ投げ、要求の `Pin` と key に入れる）、`Finish`（key の pin の欄を書く）、`SameInputsAsNow`（結果の欄から key を作る）、`Complete`（`Select` に pin を渡す）、`Start` の `Deferred` の理由の文（入力の列に pin を足す。診断の文だけで制御は変えない）。`Admit`・`StartWorker`・`RunAndStore`・`BeforeAssemblyReload`・`InterruptedOutcome`・`Cancel`・`Describe`・`LastResultJson`・始まり方の意味は変えない。pin の読みと検査、key と要求に入れる値の組み立ては `ContentPinFile` に置き、launcher は呼ぶだけにする。
- `ContentPinFile.cs`（新規）: pin の file の形・読み口・読みの結果の型。
- `PlayEntryCandidates.cs`: `Select` に任意の pin の読みの結果の引数を足し、pin がある時は pin の組の install だけを候補にし、無い・読めない理由を `Failure` に足す（D-4）。`ResolvePlayerBase` は変えない。
- `PlayEntryInterceptor.cs`: `CollectFacts` の候補の段で、pin の file を読んで `Select` に渡すことだけ。`Transaction` の port・static constructor・`IsEntryIdle`・`AbandonWait` には触れない。
- test: `ContentPinFileTests.cs`（新規）、`ContentAcquireLauncherTests.cs`、`PlayEntryCandidatesTests.cs`、`PlayEntryDecisionTests.cs`、`PlayEntryAcquisitionTransactionTests.cs`（どれも case の追加だけ）。
- 検証: `tools/s43d-base-selection.ps1`（新規）、`tools/Harness/Tests/ScenarioDriver.Tests.ps1` の走査の列。
- 変えない: 取得元の型（`ContentOrigin.cs`・`IndexedContentOrigin.cs`・`ContentOriginHead.cs`）、`ContentAcquisition*.cs`、`ContentOriginSettings.cs`、`ContentBaseSelection.cs`、`ContentAcquireOutcomes.cs`、`ContentAcquireRequests.cs`、`PlayEntryDecision.cs`・`PlayEntryTransaction.cs`・`PlayEntryOverlay.cs`・`PlayEntryRecord.cs`、遊べる Player の入口の file。

**Phase B の順:** S4-3b・S4-3c は merge 済み。S4-3d-2 は触る file が重ならないので並行してよい。S4-3d-3 は上書きの計画だけを触るので、owner が置く時期に依る。

### 2.9 owner の裁定の項目と、決定済みの項目

**owner の裁定の項目（2026-12-02 に owner が 3 件とも推奨案のとおり承認した）:**

| ID | 何を決めるか | 推奨案 | 理由 | 認めない時にどうなるか |
|---|---|---|---|---|
| O-1 | 行の gate の「S4-2 の driver の再実行を含む」と S4-2 から来た Player の入口の欠陥 (1)(2) を S4-3d-2 へ送り、S4-3c の O-2 が送る「遊べる Player の入口が base の install を代わりに行うこと」も S4-3d-2 が受けるか（S4-3c の O-2 は 2026-11-30 に承認済み） | 送る・受ける。S4-3d と並行してよい | 3 つとも遊べる Player の入口の file と Player の build で確かめる物で、本書の pin の file・member と重ならない。本書に残すと、Editor だけで閉じる判定に Player の build（高コスト証拠）と最終証拠ラウンドが加わる | 本書が持つ。Phase B と判定に Player の build と S4-2 の driver の再実行が加わり、暫定 C' と最終 C' の 2 段になる。install は S4-3c の側の行き先に従う |
| O-2 | 行の gate の「記録の無い base」のうち、上書きの計画の側の 2 件（手元で足した root、記録に無い root の依存の欠け）と manifest の `index` からの見分けを S4-3d-3 へ送るか | 送る。置く時期は owner が決める（閉包の記録の上限の扱いと一緒にするかを含む） | 変えるのは Framework の Editor の計画で、本書の「どの revision を選ぶか」とは独立に変わる。理由の値を足すなら public の enum の変更（高リスク）になる | 本書が持つ。risk が high になりうり、Framework の計画の test と、記録の無い base の fixture が加わる |
| O-3 | expected identity の無い要求での同名異内容の検出の行き先 | S4-4 の分け方の案での S4-4b（分け方が認められなければ元の S4-4） | 要求時解決の候補の採否の問いで、本書の問い（取得の対象の選び方）ではない。要求をまたぐ pin と revision の一貫を持つ行が同じ場所を触る | 本書が持つ。要求時解決の core（`Runtime/ContentResolution/`）の変更が加わり、risk と範囲が変わる |

**改訂 2 で owner の項から外した物（§5.2）:** 改訂 1 の O-0（目的・利用者の文言の確認）は、文言を変えていないので凍結の判断そのものに含まれる。O-4（pin が Play の自動の選択を拘束するか）は、目的の文言（自分の base を Play の base に使う、head や別の revision に黙って切り替えない）から導ける担当の決定として D-4 に置き、認めない時の戻し先の段落を消した。

**決定済みの項目（担当が決めた。理由は §2.2）:** D-1〜D-15。

### 2.10 その他の欄

- 本文へ転記した実装制約（AGENTS.md）:
  - 新規・編集する Unity 側の `.cs` は先頭に `#nullable enable` を置き、既存の file から外さない。`record` を使わない。
  - Editor の code を Runtime の asmdef に置かない（本書の code は全て `SampleGame.DependOnAll.Editor`）。
  - 公開 API の log の抽象は `ILogger<T>`（本書は public の API を足さない。Editor の通知は既存の `Debug.Log*`）。
  - 破棄されうる `UnityEngine.Object` は `== null` / `!= null` で判定する（本書の code は扱わない）。
  - test で `Task.Delay` / `Thread.Sleep` を使わない（待ちは `ContentAcquireLauncher.Running` の await）。
  - asmdef の参照の追加は設計判断（本書は足さない）。参照 0 を削除理由にしない。
  - path は `tools/path-budget.json` の予算（repo 相対 150 字）に従う。最長の新しい path は `unity/Assets/SampleGame/DependOnAll/Editor/Build/ContentAcquireContract.cs.meta`（79 字）。
  - 依存は Game → Framework の一方向（本書は SampleGame の中だけ）。
  - 検証の driver は `tools/Harness/Scenario.psm1` だけを import し、process・checkout・削除・Editor の接続の code を書かない。
- 未決事項: なし（§2.9 の O-1〜O-3 は 2026-12-02 に推奨案で承認）。

## 3. 責務マップ

| file | 責務（1 文） | 担う物 | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 配置の理由 | 行数（今 → 予想） |
|---|---|---|---|---|---|---|---|---|---|
| `SampleGame/DependOnAll/Editor/Build/ContentPinFile.cs`（新規） | checkout の pin の file を読み、宣言と target の pin 1 件か、読めない理由を返す | Policy（形・版・重複・値の検査）と Editor I/O（1 つの file の読み）。永続化の書き込みは無い | pin の file の形の変更 | 状態なし（呼ばれるたびに読む）。file の所有者は利用者と書く道具で、製品は書かない | `ContentPin`（Framework の public）、`JsonUtility`、`System.IO` | internal | EditMode test（temp の file）で全ての分岐を見る。Play・`AssetDatabase`・Editor の窓は要らない。Unity の外の .NET の test は無い（隣の `ContentBaseSelection`・`ContentOriginSettings` と同じ境界） | 取得元の場所の読み（`ContentOriginSettings`）と同じ host の設定の読みだが、「どこから」と「何を」は独立に変わり、`ContentOriginSettings` は S4-3b が変える。新しい file にする | 0 → 約 90 |
| `ContentAcquireLauncher.cs` | 1 回の取得を始め、結果と Play が使う revision を示す（今のまま） | orchestration と表示の文、launcher の入力（口・設定）と合流の規則（key・`Admit`） | 契約の型を `ContentAcquireContract.cs` へ移す（D-14）。pin を設定の path から読んで要求と key に入れ、終わった操作の key に pin を入れる | 今のまま（static の操作と直近の結果。操作が始めに読んだ pin を持つ） | 足すのは `ContentPinFile` だけ | 変えない（public の `Start`・`Cancel`・`LastResultJson` などの契約は同じ） | 今の port の test に pin と合流の case を足す | 取得の開始と合流の判断の唯一の場所 | 901 → 移動の後に約 765 → 約 795 |
| `SampleGame/DependOnAll/Editor/Build/ContentAcquireContract.cs`（新規） | launcher を使う側が読む結果と始まり方の形（結果の DTO・中断の理由・きっかけの名前・始まり方・進捗の view） | 値の型（DTO） | 使う側が要る事実の追加（本書は結果の key の pin の欄） | 状態なし | 今のまま | 今のまま（全て internal） | 結果の欄は launcher の test で見る | launcher と同じ directory・namespace・asmdef。D-14 | 0 → 約 135 → 約 140 |
| `PlayEntryCandidates.cs` | installed cache から Play の候補を選んで検証する（今のまま） | Policy（並びと Warning）と cache の読み（今のまま） | pin がある時は pin の組の install だけを候補にし、無い・読めない理由を `Failure` に足す（pin が無い時は変えない） | 状態なし | `ContentPinFile` の読みの結果 | internal | temp の cache の test に pin の case を足す | 候補を選ぶ唯一の場所 | 209 → 約 225 |
| `PlayEntryInterceptor.cs` | Play ボタンの入口（今のまま） | orchestration（Editor の事実を集めて規則へ渡す） | pin の file を読んで `Select` に渡す | 今のまま | `ContentPinFile` | 変えない | 判定の規則は変えない。AC11 は既存の `CandidateFailure` の経路で見る | 入口の facts を集める唯一の場所 | 357 → 約 363 |
| `SampleGame/Tests/Editor/Build/ContentPinFileTests.cs`（新規） | pin の file の読みの全ての分岐 | test | 同上 | test | NUnit | — | EditMode | 隣の `ContentBaseSelectionTests` と同じ置き場 | 0 → 約 110 |
| `ContentAcquireLauncherTests.cs` | 取得の操作の test（今のまま） | test | pin と合流の case（AC1・AC2・AC3・AC9・AC10・AC11） | test | 今のまま | — | EditMode（temp の取得元と cache と pin の file） | 今の置き場 | 774 → 約 910 |
| `PlayEntryAcquisitionTransactionTests.cs` | Play を押した時の取得の test（今のまま） | test | AC10 の入口の case (i)〜(iv) | test | 今のまま | — | EditMode（偽の port） | 今の置き場 | 642 → 約 710 |
| `PlayEntryDecisionTests.cs` | 入口の判定の test（今のまま） | test | AC11 の case（`CandidateFailure` に pin の行を持つ facts を直接作る） | test | 今のまま | — | EditMode | 今の置き場 | 578 → 約 610（既存の期待は変えない） |
| `PlayEntryCandidatesTests.cs` | 候補の test（今のまま） | test | pin の拘束の case（AC4） | test | 今のまま | — | EditMode | 今の置き場 | 325 → 約 380 |
| `tools/s43d-base-selection.ps1`（新規） | E 系列の case の列・fixture（publish の結果の写し）・保存する証拠（cache root の全 file の相対 path と SHA-256 の一覧を含む） | 検証の case | 本書の検証 | run ごと（基盤が持つ） | `Scenario.psm1` だけ | — | 基盤の offline test の走査 | 前例の `tools/s43a-local-origin.ps1` と同じ置き場と形 | 0 → 約 480 |
| `tools/Harness/Tests/ScenarioDriver.Tests.ps1` | 基盤の上の driver の offline test（今のまま） | test | 走査の列に本書の driver を足す | test | 今のまま | — | offline | 今の列 | 459 → 約 461 |

- `ContentPinFile` を形の検査（Policy）と file の読み（I/O）に分けない理由: 読む file は 1 つで path は呼び手が渡し、形が変わる時は読み方も同じ変更で変わる（同じ変更理由）。依存（`JsonUtility`）・寿命（状態なし）・テストの方法（temp の file の EditMode test）も同じで、分けると約 90 行のために型が 2 つになる。検査の関数を bytes か文字列から読む internal の関数として持ち、file の読みはその前の 1 段にする（test は両方を同じ file で見る）。

- 新しい公開 API: なし。asmdef の参照: なし。状態: なし（pin の file は利用者の file で、製品の状態ではない）。
- 500 行・3 責務・50% 増: `ContentAcquireLauncher.cs` は今 901 行で、D-14 の移動の後に約 765 行、本書の後に約 795 行（500 行の警報）。残る本体は 1 つの操作の始め方・終わり方・reload の直前の取消で、状態を共有するので分けない（D-14）。本書が本体に足すのは、設定の読み・要求と key への pin の受け渡し・結果の欄の書き込みと作り直し・`Select` への受け渡しで、責務は増えない。`ContentAcquireContract.cs` は約 140 行で、型ごとに小さい。他は警報に当たらない。driver は E6・E7 を足して約 480 行の見込みで、前例（`tools/s43c-acquire-triggers.ps1` の 974 行）より小さい。

## 4. 実装計画

- 変更対象: §3 の表。
- 順序: (1) §0 の implementation base commit（`cde54c45`）から始める。凍結から着手までに `develop` が §3 の file を変えていたら base を取り直し、§0 と §6 に書く（AC5 の `<base>` はその値）。(2) D-14 の移動だけの commit（型の名前・可視性・member・doc を変えない。起点 filter を通す）。(3) `ContentPinFile` と test。(4) 取得の操作（設定・key・結果の欄、`LoadSettings`・`TakeSnapshot`・`Finish`・`SameInputsAsNow`・`Complete`）と test（AC1〜AC3、AC9、AC10 の launcher の case）。(5) Play の候補の pin の拘束と test（AC4・AC11、AC10 の入口の case）。(6) driver と走査の列、`-DryRun` で基盤の操作を通す。(7) 起点 filter、全 EditMode 回帰。
- Phase B から Phase A へ差し戻す条件: Framework（`unity/Assets/OneStarMaker/`）の変更が要る。取得の要求を作る箇所が `TakeSnapshot` の外に増えていて、pin を通すのに新しい公開の入口か状態が要る。pin の組だけを候補にすると `PlayEntryTransaction` の待ちの後の順と食い違い、入口の transaction の file を変える必要が出る。D-14 の移動で型の名前・可視性を変える必要が出る。pin の file を tracked にする必要が出た。§5 の未知の経路（S2）が、計画の側の理由（同じ bytes なのに編集が出る）で成り立たない（fixture の側の理由なら B の適応で patch の対象を替える）。
- 対象外を維持する方法: AC5 の差分の検査。遊べる Player の入口・上書きの計画・取得元の型・`ContentAcquisition` の file は開いても書かない。

## 5. テストとレビュー計画

- 単体テスト: AC1〜AC4・AC10・AC11 の case（`ContentPinFileTests`、`ContentAcquireLauncherTests`、`PlayEntryCandidatesTests`、`PlayEntryDecisionTests`、`PlayEntryAcquisitionTransactionTests`）。
- 差し戻し中の起点 `-Filter`: `SampleGame.Tests.Editor.Build.ContentPinFileTests|SampleGame.Tests.Editor.Build.ContentAcquireLauncherTests|SampleGame.Tests.Editor.Build.PlayEntryCandidatesTests|SampleGame.Tests.Editor.Build.PlayEntryDecisionTests|SampleGame.Tests.Editor.Build.PlayEntryAcquisitionTransactionTests|SampleGame.Tests.Editor.Build.ContentAcquireOutcomesTests|SampleGame.Tests.Editor.Build.ContentAcquireRequestsTests|SampleGame.Tests.Editor.Build.ContentBaseSelectionTests|OneStarMaker.Tests.BuildContent.Distribution.ContentAcquisitionTests`。
- 判定必須テスト（GO 候補 head）: 上の起点 filter の全件、全 EditMode 回帰（AC7）、基盤の offline test（AC8。`pwsh -NoProfile -File tools/Harness/Tests/ScenarioDriver.Tests.ps1` ほか `tools/Harness/Tests/` の Scenario 系。引数は file の先頭の `param` のとおり）、E 系列（AC6）。
- 全 EditMode 回帰の書き方と既知の受容: 「XML の failed 0 と root result `Passed`」。受容する既知の事象: (1) content build の staging の `Directory.Move` の access denied（`<failure><message>` に `Directory.Move`・`Access to the path`・`is denied`。落ちる test は run ごとに変わる）、(2) `-nographics` の VFX の Inconclusive で `step.json` が `failed` になること、(3) XML の完成の後の Unity の終了 stall（[Harness README](../../tools/Harness/README.md) の停止規則）。判定の手順: 1 回目の XML が failed 0 かつ root `Passed` なら合格。1 回目の失敗が全て (1) の signature の時だけ未判定とし、同じ head で全件をもう 1 回走らせ、その XML が failed 0 かつ root `Passed` なら合格。(1) でない失敗が 1 件でもある、2 回目にも失敗がある、XML か root result を読めない時は AC7 不合格。(3) の終了 stall は XML の完成の後の別の事象で、合否に数えない。
- 全 EditMode 回帰の適用除外: なし。
- 統合・Unity テスト: E 系列（下）。
- 操作・実行時・目視条件の検証経路（AC6。目視の条件は無く、全て構造と値の観測）:
  - 担当: 判定 C の実行担当（Phase C）。E 系列は batch の content の build と Editor の中の上書きの build を含むので、動作確認では走らせない（動作確認は `対象なし`）。
  - 環境・初期状態: この PC 1 台。基盤が用意する検証用の checkout X と Y（同じ対象の commit、別の `Library`）。Y の `UserSettings/` に Variant profile の選択が無い（前例の driver と同じく、あれば何も書かずに止まる）。
  - 起動: `pwsh -NoProfile -File tools/s43d-base-selection.ps1 -RunId <id> -Commit <implementation head>`（止まった run は `-Only` で続ける）。
  - case の列（scenario `s43d`）:
    1. S0（Y）: 管理する file に、run の外部 root の cache（Delivery の設定）と、取得元の場所 = X の `artifacts/bs2b/transport` を書く。入口の RunPurpose を `spring-full` にする（前例と同じ setter の reflection）。Y の選んだ base の記録があれば証拠に写す。
    2. P1（X、固定 patch `PlayerOverlayEdits/ac01-title.patch`）: `SampleGameContentBatch.BuildAndPublish -osmPurpose spring-full`。`last-result.json` と head を証拠に保存し、`last-result.json` を run の外部 root（`Get-ScenarioDirectory -Purpose publish-p1`）にも写す（R1・D1）。
    3. P2（X、patch なし）: 同じ publish（R2・D2。head は R2 になる）。結果 file を `publish-p2` に写す。E 系列は R1・D1・R2・D2 をこの 2 つの写しからだけ読み、X の今の `last-result.json` は読まない。写しが無ければ case を止める（`-Only` で E 系列から続けた時も同じ。外部計画レビュー X-10）。
    4. E1（Y、patch ac01）: pin の file に (spring-full, StandaloneWindows64-Player, R1, D1) を書く。窓のある Editor で取得 → 結果を読む → `OutGameScene.unity` を開き、未保存の asset の確認に `cancel` を先置きし、経路 Built + local edits で Play → record と `Title` の load の記録を読む。
    5. E2（Y、patch ac01）: pin の file を `{"version":1,"pins":[]}` にする。E1 と同じ操作。
    6. E3（Y、patch なし）: pin を (R1, D1) にする。E1 と同じ操作。
    7. E4（Y、patch なし）: pin を (R2, D2) にする。E1 と同じ操作。
    8. E5（Y）: (a) pin の file を壊れた JSON にして取得 → 結果と、前後の cache の一覧と記録の bytes。(b) pin を (`r-missing`, D1) にして取得 → 同じ観測。`r-missing` は `ContentManifestValidation.Segment` を通る revision の形で（`ContentPin` が作れる）、driver は取得の前に X の取得元の root に `r-missing` の directory が無いことを確かめて証拠に残す（あれば case を止める）。(c) (b) の pin のまま空の Scene を開いて経路 Built で Play → record、`isPlaying`、取得の結果（きっかけ `PlayEntry`）。(d) pin の file を (a) の壊れた JSON に戻して同じ Play → record、`isPlaying`、前後の cache の一覧。
    9. E6（Y、patch なし。待ちの間の取消と pin の変更。横断計画レビュー P1-2・P2 の 3 つ目）: 管理する file の Delivery の設定を run の外部 root の新しい cache（`Get-ScenarioDirectory -Purpose cache-e6`）にし、pin を (R1, D1) にする。取得は S4-3c の E-C6 と同じ barrier（S4-3c の AC8。reflection で internal の `Start(ContentAcquirePorts, string trigger)` を、取得の関数だけを包んだ製品の既定の port と trigger `Manual` で呼ぶ。S4-3c の AC8 と同じ口）の上で始め、入ったの印を読んでから空の Scene で経路 Built の Play を押し、record が `Acquiring`（始まり方 `Joined`）になるまで読む。(a) 送る `eval` で `ContentAcquireLauncher.Cancel()` を呼んでから barrier を放す → record・`isPlaying`・取得の結果・cache の一覧を読む。(b) 同じ始め方の後、pin の file を (R2, D2) に書き換えてから barrier を放す → record・`isPlaying`・取得の結果を読む → もう一度 Play → record・取得の結果・load の記録を読む。
    10. E7（Y、patch なし。S4-3b・S4-3c・本書の通しの scenario。S4-3c の §2.8 が本書へ送った行）: Delivery の設定を新しい cache（`cache-e7`）にし、S4-3b の模擬の LAN の server（`tools/s43b-lan-server.ps1`。`Start-ScenarioHelper` で起動し、ready の file で port を受け取る。配る root は X の `artifacts/bs2b/transport` で head は R2）を起動し、取得元の場所の file を LAN の URL にする（S4-3b の driver と同じ書き方）。pin を (R1, D1) にする → `Invoke-ScenarioCommand` で Y の `pwsh tools/content-acquire-request.ps1`（S4-3c の依頼）→ 読む `eval` で、取得が走っている（`IsRunning` が真）か、`LastResultJson` がきっかけ `Request` の終わった結果になっているかのどちらかを見たら、経路 Built で Play を押し、どちらだったかを記録する → 取得の結果・record・load の記録・依頼の file の有無（2 つの名前）を読む → server を止める。
    11. Cleanup: Y の管理する file を戻し、LAN の server が止まったことを確かめ、run の外部 root を消す。
  - 観測の読み方（前例 `tools/s43a-local-origin.ps1` と同じ）: 取得の結果は `ContentAcquireLauncher.LastResultJson`（欄 `state`・`revision`・`manifestSha256`・`digestAuthority`・`targetOrigin`・`bytesOrigin`・`attempts[].stage`・`attempts[].outcome`）。Play の record は `SessionState` の `OSM.PlayEntry.Record.v1` の JSON（`PlayEntryRecord.cs`、445 行）で、欄は `record.state`、`record.revision`、`policy.warnings`、`policy.overlay.state`（`NotRequired`・`UnbuildableOnly`・`Reused`・`Built`）、`policy.overlay.overlayRoots`、`policy.overlay.buildSeconds`（行わなければ `not-run`）、`policy.overlay.identity`。`Title` の load の記録は前例の reflection（`SceneDirector.GetContentLoadRecord`）で読む revision・digest・由来・受け入れ根拠。欄が無い・読めない時は、その行を観測できなかったとして不合格にする（合格に読み替えない）。
  - 観測と合否（期待は X の結果 file だけから導く。製品の code から導かない）:

| case | 取得の結果（`LastResultJson`） | Play の観測 |
|---|---|---|
| E1 | `Acquired`、revision R1、digest D1、`Pinned`、`targetOrigin` 空、`bytesOrigin` `samplegame-local-publish`。記録の file の entry が R1/D1/`Pinned` | `record.state` `EnteredPlay`、`record.revision` R1、`policy.overlay.state` `NotRequired`、`overlayRoots` 0、`buildSeconds` `not-run`、`identity` 空。`Title` の load の記録が R1・D1・`ContentDirectory`・`VerifiedDigest` |
| E2 | `Acquired`、R2、D2、`Declared`、`targetOrigin` `samplegame-local-publish` | `EnteredPlay`、`record.revision` R2、`policy.overlay.state` `Built` か `Reused`、`overlayRoots` 1 以上、`identity` 空でない |
| E3 | `AlreadyInstalled`、R1、D1、`Pinned` | `EnteredPlay`、`record.revision` R1、`policy.overlay.state` `Built` か `Reused`、`overlayRoots` 1 以上（patch の無い Y の Title が R1 と違う） |
| E4 | `AlreadyInstalled`、R2、D2、`Pinned` | `EnteredPlay`、`record.revision` R2、`policy.overlay.state` `NotRequired`、`overlayRoots` 0、`buildSeconds` `not-run` |
| E5 (a) | `Failed`、`reason` に pin の file の path。前後の cache の全 file の相対 path と SHA-256 の集合と、記録の SHA-256 が同じ | — |
| E5 (b) | `NotFound`、`attempts` に `stage` が `Target` の物が無く、`Fetch` の試行の `outcome` が `NotFound`。前後の cache の全 file の相対 path と SHA-256 の集合が、`control/transaction.lock` を除いて同じ（N3a）。記録の SHA-256 が同じ | — |
| E5 (c) | `NotFound`（きっかけ `PlayEntry`、pin `r-missing`） | `Blocked`、rule `NoVerifiedCandidate`、拒否の理由に `r-missing`・pin の file の path・`NotFound`、`isPlaying` 偽（R2 が install 済みでも R2 で入らない） |
| E5 (d) | 直近の結果は (c) のまま（internal の `Refused` は番号を使わず直近の結果を変えない） | `Blocked`、拒否の理由に pin の file の path と読めない理由、`isPlaying` 偽。前後の cache の全 file の相対 path と SHA-256 の集合が同じ |
| E6 (a) | `Canceled`（きっかけ `Manual`） | record の取得の欄に始まり方 `Joined`、`Blocked`（理由に `Canceled`）、`isPlaying` 偽、cache に `installed/` の revision が無い |
| E6 (b) | 1 つ目: `Acquired`、R1、D1、`Pinned`（きっかけ `Manual`）。2 つ目: `Acquired`、R2、D2、`Pinned`（きっかけ `PlayEntry`） | 1 回目の Play: 取得の欄に `Joined`、`Blocked`（理由に「設定が変わった」）、`isPlaying` 偽。2 回目の Play: `EnteredPlay`、`record.revision` R2、`Title` の load の記録が R2・D2。R1 で Play に入った record が無い |
| E7 | `Acquired`、R1、D1、`Pinned`、きっかけ `Request`、`bytesOrigin` が LAN の取得元（期待の値は driver が書いた取得元の場所の file から導く。X の結果 file からは導かない） | `EnteredPlay`、`record.revision` R1、`Title` の load の記録が R1・D1。依頼の file が 2 つの名前とも無い。Play を押した時に取得が走っていて、取得の欄に始まり方 `Joined` があれば合流を観測した。終わった後に押した時は取得の欄が空で、合流は未観測と記録し、revision の項目だけで合否を持つ |

  - 保存する証拠: 各 case の `*-result.json`、記録の file の前後、cache root の下の全 file の相対 path と SHA-256 の一覧（前後。前例の `Get-CacheListing` の installed と staging の一覧に足す）、Play の record、load の記録、X の `last-result.json` と head、pin の file の写し、Editor の log、基盤の `driver.jsonl` と `base/`。判定 C と C' は run の root の写しを evidence bundle で読む。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: S2（E1 の上書きに入れた root の数 0）は、X と Y の同じ patch の file の bytes が等しく、Y の Unity が import で Title と閉包の file を書き換えないことに依る。**未確認。初回確認は Phase C。** 理由: Unity の起動が要る。担当は判定 C の実行担当で、確認地点は E1。不成立の時は、E1 の証拠で上書きに入った root と編集の path を見て、Unity が書き換えた file なら fixture の側（B の適応で patch の対象を替える）、同じ bytes なのに編集が出るなら計画の側として Phase A へ戻す（§4）。他の操作（publish、取得、経路 Built + local edits の Play、load の記録の読み）は S4-3a の判定で通った経路である。
- §9.1 の利用者表の自分の行: 確かめ直し、program §9.1 の S4-3d の行を直した（S4-3a の行の操作で足り、基盤に足す操作は無い。複数の Player と S4-2 の driver の再実行は S4-3d-2 の行へ移す案）。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし。E 系列は Player の build・実の R2・人の観察を使わず、この PC の検証用の checkout と run の外部 root の中だけで繰り返せる（不可逆の操作が無い）。差し戻しの head ごとに判定 C が同じ driver を走らせ直す（所要は batch の content の build 2 回と Editor の中の上書きの build 2 回、E6・E7 の取得 4 回）。
- 判定 C の照合 script の方式: 判定 C の offline 実行。判定 C の担当が、run の root の写しに対して script を書いて実行する（資格情報・network を使わない）。期待値の導出の規則: R1・D1・R2・D2 は P1・P2 の `last-result.json` の `identity` と `manifestSha256` から取り、上の表の各行を照合する。cache の前後の同一性は、cache root の下の全 file の相対 path と SHA-256 の集合で比べる（E5 (b) だけ `control/transaction.lock` を除く）。合成 fixture: 判定 C が上の表から、合格の写し 1 つと、E5 (b) の試行に `Target` の段の物がある写し（不合格）1 つを作り、script が後者を不合格と答えることを先に確かめる。
- 機械検査: `pwsh -NoProfile -File tools/docs-audit.ps1`、`pwsh -NoProfile -File tools/contract-audit.ps1`、AC5 の `git diff --stat`。
- A0/A1 主担当・モデル・ベンダー: Claude Code の subagent（Anthropic、Claude Opus 5.5）。行の境界と制約の決定・A3 の統合の確認は進行役の session（Anthropic、Claude Fable 5.2）。改訂 2 の見直しと統合は Claude Code の進行役の session（Anthropic、Claude Opus 5.5）。
- C' 用に予約した担当・モデル・ベンダー: OpenAI の Codex CLI の、Phase A に関与していない新しい session（使える時）。使えない時は Anthropic の Claude の、Phase A・B・C に関与していない新しい session（独立性制約あり）。xAI の Grok は 2026-12-05 以降は使えない（Cursor の契約の終了）ので予約しない（2026-11-30 に予約を改めた）。Google の系列は使えない。
- 独立性の強化条件を満たせない場合の理由: risk `normal` なので強化条件は当たらない。

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビューごとの観点・担当・モデル・ベンダー（3 件とも OpenAI の Codex CLI の新しい session で、互いの指摘を見せていない）:
  - 目的レビュー（P）: model `gpt-5.6-luna`、effort `medium`、空の作業 directory。入力は §1 の目的と利用者の原文だけで、sha256 `73c8bcf00be601d721d625d363cc0df6435cb8168a6d5d0bfda27acef6a85f92`。
  - アーキテクチャゲート（G）: model `gpt-5.6-luna`、effort `medium`（risk `normal`）。
  - 不変条件・受け入れ条件・検証経路（V）: model `gpt-5.6-luna`、effort `medium`。
  - G と V の入力版: 固定 base `3b79733b5c43ac0a9ef71393d6df831b5c1fe415` の clean な detached checkout と、A1 の本書の固定 copy（sha256 `a798b1314904addc714c40e08921bc59512251bae8ff8ba4b5c716d2aba3ad68`）。G は base の一致を確かめたと答えた。
- A3 統合担当・モデル・採否: Claude Code の subagent（Anthropic、Claude Opus 5.5）が統合案を作り、進行役の session（Anthropic、Claude Fable 5.2）が確かめる。最終の採否は owner の凍結で決まる。

| 指摘 | 重さ（レビューの申告） | 要旨 | 採否 | 理由と反映 |
|---|---|---|---|---|
| P（問い 1） | — | 保証すべき物: pin で選ぶ、両経路で使える、受け取る側の形、書き手を後から足せる、黙って切り替えない、理由を示す、pin の無い利用者を変えない | 採用（反映済み） | 全て初稿の不変条件・成立条件にある（N1〜N4、S1〜S3、D-2）。初稿に無い保証は無かった |
| P（問い 2） | — | 作らない物: 黙った fallback、bytes から pin を推す機構、pin の無い利用者への新しい入力、pin の書き手、置き場所を都度指定する UI、Built と Built + local edits の外への拡大 | 採用（反映済み） | 初稿はどれも作らない（D-1〜D-3、対象外、UC の表）。初稿が作る要らない物は無かった |
| G-1 | 阻害 | `ContentPinFile` が `JsonUtility` と Editor の asmdef に依るので「Unity なしで test」にならない。Unity に依らない parser に分けよ | 不採用（文言は直した） | 計画の意図は「Play・`AssetDatabase`・窓なしの EditMode test」で、Unity の外の .NET の test 境界を求めていない。隣の `ContentBaseSelection`・`ContentOriginSettings` も同じ境界である。約 90 行のために Unity に依らない層と asmdef を足すのは要る分を超える。§3 のテスト境界の文を「EditMode test。Unity の外の test は無い」に直した |
| G-2 | 要修正 | file の読みと pin の policy が同じ型にある。分けるか、分けない理由を書け | 採用（分けない理由を §3 に足した） | 同じ変更理由・依存・寿命・テストの方法で、分けると型が増えるだけ。検査を bytes か文字列から読む internal の関数にし、file の読みをその前の 1 段にすると書いた |
| G-3 | 要修正 | 責務マップに Policy / orchestration / I/O / 永続化 / 表示の欄が無い | 採用 | §3 に「担う物」の列を足した |
| V-1 | 阻害 | S4-3c の開始の経路が未確認で、pin を通らない経路が残りうる | 採用（受け入れ条件にした） | S4-3c は並行して起草中で、今は読めない。Phase B の base で要求を作る全ての箇所を列挙し、箇所ごとに pin を通す単体 test を AC9 に足した。通せないなら Phase A へ戻す（§4 のまま） |
| V-2 | 阻害 | record と load の記録の欄の名前が未確認で、AC6 を実行できない | 採用 | `PlayEntryRecord.cs` を読み、欄の path（`record.state`・`record.revision`・`policy.warnings`・`policy.overlay.*`）と取得の結果の欄を §5 に書き、表をその欄で書き直した。欄が読めない時は不合格と書いた |
| V-3 | 要修正 | E 系列を高コスト証拠に分類せよ | 不採用 | 高コスト証拠は不可逆か高コストの証拠（Player の build、実の R2、人の観察）で、E 系列は 1 台の PC の検証用の checkout の中で繰り返せる。分類すると暫定 C' と最終証拠ラウンドが加わるが、判定の質は上がらない。理由を §5 の高コスト証拠の欄に足した |
| V-4 | 要修正 | 全 EditMode 回帰の既知の失敗の走らせ直しの規則が曖昧 | 採用 | 1 回目・2 回目の判定と、不合格になる場合（既知でない失敗、2 回目の失敗、XML を読めない）を §5 に書いた |
| V-5 | 要修正 | 拒否の時の「cache に何も作らない」が、空の cache と既存の cache で曖昧 | 採用 | AC2 と E5 の観測を、cache root が無い時と install 済みの時に分け、全 file の相対 path と SHA-256 の集合と記録の SHA-256 で比べる形にした |
| V-6 | 要修正 | `r-missing` が正しい revision の形であることと、取得元に無いことを事前条件にせよ | 採用 | E5 (b) に、形を満たすことと、driver が X の取得元に directory が無いことを確かめて証拠に残すこと、`attempts` の段の照合を書いた |

- 外部計画レビュー（1 件目）: 担当は Anthropic の Claude Opus 5.5 の新しい session（起草と同じ model の別 session なので独立性制約あり。OpenAI の Codex CLI が利用上限で実行できなかったため）。入力版は Draft PR #222 の commit `bf3d6505` の統合案、base `3b79733b` の checkout、S4-3b・S4-3c・S4-4a の HANDOFF の「他の行との境界と前提」の節。採否は全 11 件採用（統合: Claude Code の subagent（Anthropic、Claude Opus 5.5）、確認: 進行役の session）。

| 指摘 | 重さ | 要旨 | 採否 | 反映 |
|---|---|---|---|---|
| X-1 | 阻害 | S4-3b の合流で、pin を置いた後の `Start` が pin を読む前の head の操作に黙って乗る | 採用 | (a) を決定にした（D-3a。理由は `Start` の契約を 2 つの行で決めないため）。N1 の経路に合流を書き、N1a と AC10 を足した |
| X-2 | 要修正 | 候補が無い時 `Select` は Warning を捨て、pin の理由が Play に出ない | 採用 | D-4 に `PinNotes` の欄で返して record に足すことを書き、AC4 に候補の無い 2 つの場面を足した |
| X-3 | 要修正 | cache root が無い時、使えない pin の取得でも `transaction.lock` ができ、N3 と食い違う | 採用 | N3 を `Rejected`（何も作らない）と N3a（install を足さず消さない。lock はできうる）に分け、根拠の文を直した |
| X-4 | 要修正 | cache の比べ方が AC・表と、証拠・照合 script で食い違う | 採用 | 証拠・照合 script・driver の行を全 file の相対 path と SHA-256 にそろえ、E5 (b) だけ lock を除いた |
| X-5 | 要修正 | AC5 の `<base>` が取り直す前の base と読める | 採用 | §4 の (1) に §0 への書き直しを書き、AC5 の `<base>` を明記した |
| X-6 | 要修正 | S4-3c の O-2 が S4-3d-2 へ送る install を受けていない | 採用 | D-12・§2.6・O-1・program の S4-3d-2 の行に足し、S4-3c の O-2 と一緒に裁定すると書いた |
| X-7 | 要修正 | O-3 の S4-4 が 3 行に分かれる案と合わない | 採用 | §2.6・O-3 を S4-4b（分け方が認められなければ元の S4-4）にした |
| X-8 | 提案 | `PlayEntryInterceptor.cs` が共有の file と書かれていない | 採用 | §2.8 に共有と、触る block を書いた |
| X-9 | 提案 | `Rejected` が 2 つの意味を持つ | 採用 | D-3 に見分け方（`reason` の頭と `Start` の番号）と doc の文の改めを書き、§2.8 に S4-3c への入力を書いた |
| X-10 | 提案 | R1・D1 を後の case へ渡す方法が無い | 採用 | P1・P2 の結果 file を run の外部 root に写し、E 系列はそこからだけ読むと書いた |
| X-11 | 提案 | N3 の digest の但し書きが code の順と合わない | 採用 | N3a に「manifest が合い中の file が違う時だけ installer を呼ぶ」と書き、AC1 に receipt の集合の不変を足した |

- 外部計画レビュー 1 件目の後の再レビューの要否: X-1（N1a・AC10・D-3a）と X-2（D-4・AC4）は不変条件と受け入れ条件を足したので、V の観点（不変条件・受け入れ条件・検証経路）の再レビューの対象になる。担当の案は、X-1・X-2・X-3 の差分だけを V の観点で 1 回見る（N1a と N3a を破る順序が他にあるか）。G の観点は、新しい欄 `PinNotes` が internal で層を増やさないので不要。目的・利用者の 2 欄は変えていないので、目的レビューのやり直しは要らない。行うかは owner が凍結の時に決める。
- 外部計画レビュー（2 巡目）: 担当は Anthropic の Claude Opus 5.5 の新しい session（独立性制約あり。理由は 1 件目と同じ）。入力版は修正差分 `bf3d6505..70fa246f` と修正後の本書、S4-3b・S4-3c の HANDOFF の境界の節。範囲は修正差分。採否は 8 件とも採用（統合と確認の担当は 1 件目と同じ）。1 件目の X-1 で採った (a)（記録の前の読み直し）は Y-1 で (b)（合流の比較に pin）に改め、1 件目の表の X-1 の反映の文は記録として残す。

| 指摘 | 重さ | 要旨 | 採否 | 反映 |
|---|---|---|---|---|
| Y-1 | 阻害 | (a) の読み直しの後、走っていない状態になるまでの区間に合流が入れる | 採用 | D-3a を (b) に改めた。pin は `Start` で 1 回読み、合流の比較（S4-3b の `Start`、S4-3c の入口）に入れる。判断が `Start` の同期の区間で決まるので窓が無い。N1a・AC10・§2.8・§3 を書き直した |
| Y-2 | 要修正 | N1 の「pin がある取得」が未定義。D-3a の Play への効果の文が code と合わない | 採用 | N1 に定義を書いた。(a) の文は (b) に置き換えて消えた |
| Y-3 | 要修正 | 合流の比較に pin を足すかが S4-3c と逆 | 採用 | (b) で S4-3c の文と同じ向きになった。S4-3c の比較が本書の関数を呼ぶと §2.8 に書き、S4-3c の前提の行を読んだ範囲で書き直した。S4-3c の文の言い回しをそろえる依頼を §2.8 に残した |
| Y-4 | 要修正 | 「番号を返したか」では拒否を見分けられず、S4-3c の id の文と合わない | 採用 | D-3 を、`Start` の中の拒否は id を返さない（S4-3c の案）、pin の拒否は `reason` の頭で見分ける、に直した。`RunAsync` の `Rejected` は (b) で無くなった |
| Y-5 | 要修正 | `PinNotes` を record に載せる経路が code と合わず、候補が無い時の record を見る AC が無い | 採用 | D-4 に経路を決定として書き（候補があれば `CandidateWarnings`、無ければ `CandidateFailure` の後ろ。`PlayEntryDecision` は変えない。取得の結果にも足す）、AC4 を `PinNotes` にそろえ、AC11 を足し、§3 の行を直した |
| Y-6 | 要修正 | 読み直しの path が注入できず、test が実の file を書きうる | 採用 | `ContentAcquireSettings` に pin の file の path を足し、AC10 は temp の path を使うと書いた（(b) で読み直しは無くなったが、`Start` の読みに同じ注入が要る） |
| Y-7 | 要修正 | S4-3d-2 に許した取得の呼び方が AC9 の不合格例に当たる | 採用 | AC9 に遊べる Player の入口の install の例外を書き、§2.8 の S4-3d-2 への入力に Player の組を pin に入れることを書いた |
| Y-8 | 提案 | pin が違うの比べ方が未定 | 採用 | D-3a に「(contentSet, target) の読みの結果で比べる」と書き、AC10 に他の contentSet の entry だけを書き換えた case を足した |

- 2 巡目の後の再レビューの要否: Y-1 で合流の規則を (b) に変え、N1a・AC10・AC11 を書き直したので、V の観点で D-3a・N1a・AC9〜AC11 の差分を 1 回見る案（1 件目の後の案をこの差分に置き換える）。G の観点は、`ContentAcquireLauncher` に internal の比較の関数を 1 つ足すだけで層を増やさないので不要。目的・利用者の 2 欄は変えていない。行うかは owner が凍結の時に決める。
- 外部計画レビュー（3 巡目。最終の確かめ）: 担当は Anthropic の Claude Opus 5.5 の新しい session（起草とこれまでのレビューと別の session。同じ model なので独立性制約あり）。入力版は commit `70fa246f..ab6d1b55` の差分と、それが触れた節。結論は「指摘の解消の後に凍結」で、Y-1 は `Start` の窓が閉じ、Y-2〜Y-8 は解消とされた。採否は 4 件とも採用。

| 指摘 | 重さ | 要旨 | 採否 | 反映 |
|---|---|---|---|---|
| Z-1 | 要修正 | S4-3c の入口の合流に入れる pin の読みの出所が決まらず、N1a と AC がその入口を見ない | 採用 | D-3a に「合流を判断する入口は pin を自分で読まず、1 つの入口の関数が同じ同期の区間で読んで比べる」と書いた。N1a を全ての合流の入口に広げ、AC9・AC10 に S4-3c の入口の case を足した |
| Z-2 | 要修正 | 合流の比較が S4-3b の関数と本書の関数の 2 か所になりうる | 採用 | S4-3b の純粋な関数に pin の引数を足し、新しい比較の関数を並べないと D-3a・§2.8 に書き、AC9 に「pin の無い比較の関数が残らない」を足した |
| Z-3 | 要修正 | 設定の読みを `Start` へ移すと、例外が結果に残らない | 採用 | D-3a・§2.8 に例外を `Failed` の結果として `_last` に置くと書き、AC10 に case を足した |
| Z-4 | 提案 | §4 の順が `Start` と比較に追いついていない | 採用（1 行） | §4 の (3) を直した |

- この反映の後の確かめは未実施（3 巡目が最後の巡で、直した後の再レビューはしない）。
- 再レビューの要否（A2 の後）: G-3・V-2・V-4〜V-6 は書き方を具体にした変更で、設計と問いを変えない。AC9（V-1）は開始の経路を確かめる条件の追加で、N1 の主張を変えない。目的・利用者の 2 欄は変えていないので、目的レビューのやり直しは要らない。A2 の観点の再レビューを行うかは owner が凍結の時に決める（担当の案は不要）。

- 外部計画レビュー（4 巡目。owner が投稿した横断計画レビュー、対象 head `67ba3237`、2026-11-29。S4-3b・S4-3c・S4-4a と照合した静的なレビューで、実行の検証はしていない）: 判定は「pin の意味の owner の裁定と #223 との契約の整合の後に A3 凍結を推奨」。反映は 2026-11-30 で、その間に S4-3b が merge し（PR #221）、S4-3c が A3 で凍結した（`a0401187`）ので、整合は凍結版に対して行った。採否は 5 件とも採用。

| 指摘 | 重さ | 要旨 | 採否 | 反映 |
|---|---|---|---|---|
| P1-1 | 阻害 | pin と違う install でも Warning だけで Play に入るので、「自分の base を使う」を満たさない場面がある（pin B・install 済み A・B が未取得） | 採用（owner の裁定は O-4） | D-4 を「pin がある時は pin の組の install だけを候補にする」に改め、取れなければ S4-3c の取得が pin の組を取り、取れない・読めない時は理由で止まる。N4・S3・U3・AC4・AC11・E5 (c)(d) を直した。認めない時の形（前の版）を O-4 に書いた |
| P1-2 | 阻害 | 読めない pin を `reason` の頭で見分けさせるのは S4-3c の依頼の処理と食い違う。待ちの間に pin が変わった時の結果が書かれていない | 採用 | D-3: 読めない pin は S4-3c の始まり方の `Refused`。wrapper は今のまま `Rejected`。D-3a: pin の読みの結果を merge 済みの `ContentAcquireKey` に足し、`Admit` と S4-3c の `SameInputsAsNow` が同じ規則で見る。pin の違いは S4-3c の `Deferred`。待ちの間の pin の変更は「設定が変わった」の `Blocked` の後に pin の revision で Play する順を書いた。AC10 に launcher と入口の case、実経路に E6 |
| P2-1 | 提案 | pin の更新の後に依頼を書く順を S5 へ送り、依頼が処理の時点の状態を使うことを S4-3c と揃える | 採用 | §2.6 に S5 への行、§2.8 に順と依頼の意味（S4-3c の D-6） |
| P2-2 | 提案 | 同じ PC の別の checkout での CI の模擬は、機械の互換の実証ではない | 採用 | D-8 に示す範囲を限った |
| P2-3 | 提案 | S4-3b・S4-3c・S4-3d の通しの scenario を Phase C に置き、pin の変更・破損・取消を別 case で見る | 採用 | E7（LAN・pin・依頼・Play の通し。S4-3c の §2.8 が本書へ送った行）、E6（取消と待ちの間の pin の変更）、E5 (d)（破損した pin の Play） |

- 同じ巡で直した事実: S4-3c の O-2 の承認（2026-11-30）を O-1 と §2.6 に写した。C' の予約を改めた（xAI の Grok は 2026-12-05 以降は使えない）。`ContentAcquireLauncher.cs` の 500 行の警報への扱いを §3 に書いた（S4-3c の後に約 510 行）。§1 の現況の行と行番号は base `3b79733b` のままで、Phase B が取り直す。
- 再レビューの要否: P1-1 は Play の候補の規則（N4・S3）を変え、P1-2 は合流と拒否の形を S4-3c に揃え、E 系列に 2 つの case を足した。A2 の V の観点（不変条件・受け入れ条件・検証経路）に当たる。G の観点は、変える file と member が前の版と同じで（`PlayEntryInterceptor` の足し込みの関数が要らなくなった）、層を増やさないので不要。目的・利用者の 2 欄は変えていないが、P1-1 は「自分の base」の意味の裁定なので O-4 に置いた。V の観点の確かめを 1 巡、この巡の修正差分に対して行う（5 巡目。下）。

- 外部計画レビュー（5 巡目。4 巡目の修正の V の確かめ、2026-11-30）: 担当は Anthropic の Claude Opus 5.5 の新しい subagent（起草と同じ model の別 session で、独立性制約あり。OpenAI の Codex CLI は 2026-11-29 から利用上限で、回復を確かめていない）。入力版: 本書の commit `6ae54ef7` の固定 copy（sha256 `047316326bb5aab293a2a3cd35ea7fd136f46e0aa88907b9d2579228e86ff25e`）、4 巡目の修正差分（`67ba3237..6ae54ef7` の本書、sha256 `9217e97806c05457bd57a17ccc47a3822be1c7a59b91b935e218318724b61299`）、横断計画レビューの原文、S4-3c の凍結版（`a0401187` の HANDOFF）、`develop` `f0bad7c0` の code。計画の変更は実装済みと仮定し、code は既存の契約と行番号の照合にだけ使う枠で依頼した。E1〜E4 は新しい D-4 の下でも成り立ち、E6 (b) の順は S4-3c の D-3 から導けると確かめられた。結論は「阻害なし。V5-1〜V5-4 の後に凍結してよい」。
- 採否: 6 件中 6 件を採用（要修正 4、提案 2）。

| 指摘 | 重さ | 要旨 | 採否 | 反映 |
|---|---|---|---|---|
| V5-1 | 要修正 | S4-3c の `Refused` は設定の例外と読めない pin の 2 つを含み、wrapper が片方だけを `Rejected` にする見分けの手段が無い | 採用（案の (ii)） | 読めない pin も wrapper では今の設定の読みの失敗と同じ `Failed`（D-3・N3・AC2・AC10・E5 (a)）。wrapper の契約は変わらない |
| V5-2 | 要修正 | O-4 を認めない時の戻し先が、その版に無い期待と漏れた節を持つ | 採用 | 戻す範囲を D-4 の系列に限り、節を列挙し、その版に無い期待（AC10 の (ii)・E6 (b)・E5 (c)(d)）を書いた |
| V5-3 | 要修正 | E7 で依頼の取得が読みの前に終わると driver が待ち続ける。`bytesOrigin` の期待の出所が無い | 採用 | 「走っている」か「`Request` で終わっている」で Play を押し、どちらかを記録する。期待は driver が書いた取得元の場所の file から導く |
| V5-4 | 要修正 | §3 の `PlayEntryDecisionTests` の行に、要らなくなった足し込みの関数が残る | 採用 | facts を直接作る形に直した |
| V5-5 | 提案 | 待ちの項は B が install 済みでない時だけ成り立つ。読めない pin の `SameInputsAsNow` が未定義 | 採用 | 条件と、install 済みなら ③ で B の Play に入ることを書いた。AC10 に「壊した後も偽」 |
| V5-6 | 提案 | E6 の barrier の trigger が期待の `Manual` と揃わない。`Select` は例外の出所ではなくなった | 採用 | E6 は trigger `Manual` で呼ぶ。AC4 の例外の項を `ContentPinFile`・`CollectFacts` で見る形にした |

- 再レビューの要否: 5 巡目の修正は wrapper の結果の名前（`Rejected` → `Failed`）と期待・戻し先の文の補いで、新しい file・状態・利用者の操作を足していない。担当の結論に従い、新しい巡は行わない。V5-1 の直した文は、進行役が S4-3c の凍結版の wrapper の決め（AC4c。番号と直近の結果は今と同じ）と `develop` の `Start(ContentAcquirePorts)` の例外の扱い（`ContentAcquireLauncher.cs:241-250`）に照らして確かめた。

### 5.2 改訂 2（2026-12-02）: S4-3c の後の `develop` に合わせた見直し

- 理由: 改訂 1 は base `3b79733b` と、未 merge・未凍結だった S4-3b・S4-3c の案を前提に書いた。その後 S4-3b・S4-3c が merge し、launcher は 286 行から 901 行になり、program は S4-3c から本書への申し送り（launcher の 3 項、選んだ base の記録、通しの scenario）を置いた。担当は `develop` `cde54c45` の code で前提を確かめ直し、現在の code に対して自然な形を選んだ。変更点を作ることは目的にしていない。
- 変えていない物: 目的・利用者（§1）、問い・不変条件・成立条件（§2.3。N1・N1a の経路の欄は書き直した）、D-1・D-2・D-5〜D-13 の決め、E 系列と照合の規則（§5）、分割の判断（§2.5）。
- 前提の照合:

| 改訂 1 の前提 | 今の code（`cde54c45`） | 扱い |
|---|---|---|
| 開始の経路は Phase B の base で列挙する（AC9） | 要求を作るのは `TakeSnapshot` だけで、3 つの入口は全て `Start` を通る | 事実として §1 に書き、AC9 を head の静的な確かめと 3 つのきっかけの単体に縮めた |
| 読めない pin は S4-3c が作る `Refused` の枝に条件を足す | `TakeSnapshot` が投げれば `Refused`・wrapper の `Failed` になる道が既にある | D-3 を「設定の読みの失敗として投げる」に直した。新しい枝は作らない |
| `SameInputsAsNow` は key を比べるので、pin の変化を同じ規則で見る | 終わった操作の key は結果の 5 つの欄から作り直す | 結果に key の pin の欄を足す（D-3a）。足さないと、取得元に無い pin の Play が取得の `NotFound` ではなく「設定が変わった」で止まる。AC10 に case を足した |
| launcher は S4-3c の後に約 510 行、550 行を超えたら key と `Admit` を別 file に移す | 901 行、型 10 個 | D-14: 使う側との契約の 6 つの型を `ContentAcquireContract.cs` へ移す（移動だけの commit。key と `Admit` は launcher に残す） |
| Phase B の前に base を取り直す | 取り直した | §0 の base を `cde54c45` にした |
| pin が Play を拘束するかは owner の O-4 | — | 目的から導ける担当の決定として D-4 に置き、認めない時の戻し先の段落を消した。O-0 も外した（§2.9） |
| 通しの scenario（E6・E7）と待ちの間の pin の変更 | S4-3c の barrier（`WithAcquire`）と driver は merge 済み | 変えない |

- S4-3c からの申し送りの採否:

| 申し送り | 採否 | 理由 |
|---|---|---|
| `ContentAcquireLauncher` の構造と責務（型の file） | 採る（D-14） | 本書が変える型は全て前半の側で、同じ箇所を変える。前半には使う側との契約と launcher 自身の入力・規則が混ざるので、契約の 6 つの型だけを移す。移動だけの commit にして、振る舞いの差分と分ける |
| worker の起動時の例外で操作が残る | 採らない（D-15） | 本書は `Start` の操作を置く順に触らない。開始の頑健さは独立した変更理由で、program の受領先のまま |
| reload 時の中断理由と利用者の取消の区別 | 採らない（D-15） | 本書は `BeforeAssemblyReload`・`InterruptedOutcome` に触らない。直し方は「上限を超えた worker を利用者の取消と読むか」（依頼の取り直しが変わる）の決めと reload の実機の検証を伴う。受領先は同上 |
| base の選択記録の保存失敗 | 採らない（D-15） | D-4 で pin がある時の Play は記録に依らない。観測は原因未確認の 1 回で、記録の書き方の変更理由は本書と独立。U11 のまま |
| S4-3b・3c・3d を通した統合検証 | 採る（E6・E7。改訂 1 のまま） | program が後に merge する行の Phase B と判定 C に置いた |

- 再レビュー: 影響する A2 の観点は G（D-14 の file の分け方）と V（D-3a の結果の欄、AC9・AC10 の書き換え）。目的・利用者の 2 欄は変えていないので、目的レビューはやり直さない。結果は下。
- 再レビュー（G と V、1 件）: 担当は Claude Code の新しい subagent（Anthropic、Claude Opus 5.5。起草と同じ model の別 session で、独立性制約あり。Codex は 2026-12-01 時点で利用制限中と owner から聞いており、回復を確かめていない）。入力版: 固定 base `cde54c45` の clean な detached checkout と、本書の 改訂 2 の固定 copy（sha256 `1907d702196da0b13c9c3c4092fdcbe623e351a83feb10c066e50edbd824e58b`）と 改訂 1 からの差分（sha256 `28d5dce88b83dc382955479001a012946c82e837b3c73ad6576faef200331e4d`）。担当は照合が一致したと答えた。計画の変更は実装済みと仮定し、code は現況の主張・変えない契約・振る舞いの推論にだけ使う枠で依頼した。結論は「阻害なし」。N1・N1a・N3 を破る順序は見つからず（3 つのきっかけ、合流、待ちの後の ①〜⑤、reload の直前の取消、結果の保存の上限、reload の前に保存した結果の読み）、§5.2 の申し送りの採否の理由に code の反証は無かった。採否: 9 件中 9 件を採用（要修正 4、提案 5）。統合: 進行役の session。

| 指摘 | 重さ | 要旨 | 採否 | 反映 |
|---|---|---|---|---|
| R2-1 | 要修正 | AC9 の grep の条件は、正しい実装でも満たせない（`new ContentPin(` は `ContentPinFile` に現れ、`AcquireAsync(` は別の API にも当たり、S4-3d-2 の例外と両立しない） | 採用 | 許す箇所の一覧（要求・取得の呼び出し・`ContentPin` の生成・S4-3d-2）と、pattern と除く物を書き、「一覧の外に無い」を合格にした |
| R2-2 | 要修正 | AC5 の file の集合に `.meta` と本書が無い（S4-3c の AC15 と同じ形）。移動の一致の判定が字面で落ちる | 採用 | 許す集合に `.meta` と本書を足し、移動の一致を「namespace の中の行と消えた行の byte の一致」で定義した |
| R2-3 | 要修正 | D-14 の「値の形と手順」の線が、口（振る舞いを持つ）と key（合流の規則）に当たらない。「2 つの file に分かれて読める」は変わる理由ではない | 採用（案の (i)） | 線を「使う側が読む契約」と「launcher 自身の入力・規則・手順」に引き直し、契約の 6 つの型だけを `ContentAcquireContract.cs` へ移す。口・設定・key・`Admit` は launcher に残す。§2.8・§3 を直した |
| R2-4 | 要修正 | N4（pin の install でだけ入る）と D-4（明示の選択は pin より先に当たる）が矛盾する | 採用 | N4 の対象を、入口が自動で候補を選ぶ行（`NoVerifiedCandidate` 以降）に限り、明示の選択を対象外と書いた |
| R2-5 | 提案 | 入口の test は偽の合流の答えを使うので、D-3a の退行を見られない | 採用 | 入口の case の役割（分岐の確かめ）と、N1a を持つ case（launcher・E5 (c)・E6 (b)）を書き、(iv) は実の `SameInputsAsNow` をつなぐとした |
| R2-6 | 提案 | pin を読む場所と constructor の既定が曖昧で、既定の path だと既存の test が開発機の pin を読む | 採用 | 設定は path を持ち（既定は読まない）、`TakeSnapshot` が 1 回読むとした（D-3a・§2.8） |
| R2-7 | 提案 | ⑤ は自分の取得が取り消された時も呼ばれる | 採用 | §1 の現況の 4 行目を直し、E6 (a) がこの比較に依ることを書いた |
| R2-8 | 提案 | `Deferred` の理由の文が pin の違いを指さない | 採用 | 診断の文に pin を足すこと（制御は変えない）と key の doc の文を §2.8 に許可として書いた |
| R2-9 | 提案 | 最長の新しい path が古い | 採用 | §2.10 を `ContentAcquireContract.cs.meta`（79 字）に直した |

- この反映の後の再レビューの要否: R2-3 は移す型の集合を変えたが、新しい公開面・asmdef・状態・利用者の操作を足していない。他は条件の文言を判定できる形に直した物で、設計と問いを変えない。新しい巡は行わない。

- 外部計画レビュー（改訂 2 の確認。owner が PR #222 に投稿、2026-12-02。対象 head `df267272`、implementation base `cde54c45`。計画と base の code の静的な読みで、Unity の起動・テストはしていない）: 判定は「A3 凍結を推奨。O-1〜O-3 は推奨案に賛成。新たな阻害指摘なし」。横断計画レビューの P1-1・P1-2 は D-4・N4・D-3・D-3a・AC10・E5〜E7 で解消と判断され、結果の DTO からの key の作り直しは必要な修正、D-14 は挙動を変えない独立の commit とする限り許容とされた。本文の変更は無い。同じレビューは「目的・利用者体験・公開契約・予算・優先順位の変更と、担当が根拠を持って決められる分割を区別し、後者は推奨案をまとめて承認できる形にする」ことを今後の A3 への提案として書いた（workflow の変更は求めていない）。
- A3 凍結: 2026-12-02、owner が凍結を指示した（§0）。
## 6. Phase B 実装結果

- implementation base: `cde54c45` のまま（凍結から着手まで `develop` は動いていない。`git log cde54c45..origin/develop` が空、2026-12-02）。
- 実装（commit 2 つ）:
  - `4121cb7c`（D-14 の移動だけ）: `ContentAcquireOutcome`・`ContentAcquireInterruptions`・`ContentAcquireTriggers`・`ContentAcquireStartKind`・`ContentAcquireStart`・`ContentAcquireProgressView` を `ContentAcquireContract.cs` へ移した。型の名前・可視性・member・doc の文は変えていない。新しい file の先頭は `#nullable enable`・`using System;`・doc の cref を解決する `using OneStarMaker.Runtime.BuildContent.Distribution;`。AC5 の比べ方の結果: `ContentAcquireLauncher.cs` から消えた行は 129 行、`ContentAcquireContract.cs` の namespace の中は 128 行で、空行を除くと元の順のまま全行が一致した（違いは型の間の空行 1 行だけ）。
  - `17739ada`（pin の経路）:
    - `ContentPinFile.cs`（新規、133 行）: pin の file の読み口と読みの結果 `ContentPinRead`（`KeyRevision`・`KeyManifestSha256`・読めない時に投げる `RequirePin`・pin の 1 行 `Describe`）。製品の code は file を書かない（`File.Write`・`File.Replace`・`File.Move` は無い）。例外は漏らさず、理由に file の path を入れる。
    - `ContentAcquireLauncher.cs`（772 → 800 行）: `ContentAcquireSettings` の末尾に任意の `pinPath`（既定は空 = 読まない。製品の `LoadSettings` は `ContentPinFile.DefaultPath`）、`ContentAcquireKey` に pin の revision と digest（任意の引数。等しさに含める）、`TakeSnapshot` が pin を 1 回読んで要求の `Pin` と key に入れ（読めなければ `RequirePin` が投げて今の `Refused`／`Failed` の道）、`Snapshot` に操作の pin、`Finish` が結果に key の pin の欄を書き、`SameInputsAsNow` が結果から作り直す key に入れ、`Complete` が `Select` に操作の pin を渡す。`Deferred` の理由の文に pin を足した。`Admit`・`StartWorker`・`RunAndStore`・`BeforeAssemblyReload`・`InterruptedOutcome`・`Cancel`・`Describe`・`LastResultJson` は変えていない。
    - `ContentAcquireContract.cs`: `ContentAcquireOutcome` に `keyPinRevision`・`keyPinManifestSha256`、`state` の doc に「`Failed` の理由に pin の file が読めないことを含む」。
    - `PlayEntryCandidates.cs`（209 → 241 行）: `Select` に任意の `ContentPinRead`。読めない pin は候補なしで理由、pin がある時は pin の組の install だけを検証し、無い・digest が違う・検証に通らない（installed の directory が無い時を含む）時は候補なしで pin の行を先頭にした理由。pin が無い時の並び・Warning・`Failure` は変えていない。`ResolvePlayerBase` は変えていない。
    - `PlayEntryInterceptor.cs`（357 → 359 行）: `CollectFacts` の候補の段で pin の file を読んで `Select` に渡すだけ。
    - test: `ContentPinFileTests.cs`（新規）、`ContentAcquireLauncherTests.cs`（AC1・AC2・AC3・AC9・AC10・AC11 の launcher の case）、`PlayEntryCandidatesTests.cs`（AC4）、`PlayEntryDecisionTests.cs`（AC11）、`PlayEntryAcquisitionTransactionTests.cs`（AC10 の入口の (i)〜(iv)）。既存の case の期待は変えていない。
    - 検証: `tools/s43d-base-selection.ps1`（新規、scenario `s43d`、case は S0・P1・P2・E1〜E7・Cleanup）、`tools/Harness/Tests/ScenarioDriver.Tests.ps1`（走査の列と dry-run の case）。
- AC5 の記録: Phase B の 2 commit（`0eea63f1..17739ada`）が変えた file は §3 の責務マップの file とその新しい file の `.meta` だけ。`git diff --stat cde54c45 17739ada -- unity/Assets/OneStarMaker` は空、`PlayerOverlay*.cs`・`PlayerCompatibility.cs`・`PlayablePlayerLocator.cs`・`PlayEntryOverlay.cs` に差分は無い。
- AC9 の記録（`17739ada` で `unity/Assets/SampleGame` と `unity/Assets/OneStarMaker/Scripts` を grep。test を除く）: `new ContentAcquisitionRequest` は `ContentAcquireLauncher.TakeSnapshot` の 1 か所、`ContentAcquisition.AcquireAsync(` は `ContentAcquireLauncher.DefaultPorts` の 1 か所、`new ContentPin(` は `ContentPinFile.Parse` の 1 か所。許す一覧の外は無い（S4-3d-2 は未 merge）。
- HANDOFF との差（どれも凍結の範囲の B 適応と判断した。契約・責務配置・公開面は変えていない）:
  1. pin の file の「同じ key の entry が 2 件以上」は、聞かれた宣言と target に限らず、どの key の重複も読めないとした。D-3 の「他の contentSet の entry だけが壊れていても file 全体を読めないとする」の規則に揃えた。
  2. pin の候補は `HasMultiple` を立てず（判定の「最新を使う」の Warning は pin の候補に当たらない）、他の install がある時は候補の Warning に「pin の revision を使い、他の install を使わない」を足した。取得の結果の `playReason` も pin の時は pin の revision だと書く。`PlayEntryDecision` は変えていない。
  3. `PlayEntryAcquisitionTransactionTests` の fixture に、置いた時だけ使う合流の答えの口（`SameInputsPort`）を足し、`SetUp` の `SameAcquisitionInputs` の 1 行をそれに向けた。(iv) で実の `ContentAcquireLauncher.SameInputsAsNow(ports, id, …)` をつなぐため（AC10）。既存の case の期待と挙動は変えていない。
  4. §4 の (6)「`-DryRun` で基盤の操作を通す」を、検証用の checkout を用意せずに確かめるため、`ScenarioDriver.Tests.ps1` に S4-3c と同じ形の dry-run の case を足した（走査の列だけの見込みより 1 case 多い）。
  5. 行数は見込みより多い: `ContentAcquireLauncher.cs` 800 行（見込み約 795）、driver 676 行（見込み約 480。S4-3c の 974 行より小さい）、`ContentAcquireLauncherTests.cs` 1098 行（見込み約 910）。責務は増えていない。
- テストの実行（A3 が凍結した Phase B の実行経路。`pwsh tools/run-tests.ps1`、この PC、6000.6.9f1、`-nographics`）:
  - 起点 filter（§5 の値のまま。`17739ada` の commit 前の同じ tree）: step `status=passed`・`exitCode=0`。XML の root `Passed`、total 315、passed 315、failed 0、inconclusive 0、skipped 0。新しい case（`ContentPinFileTests` 18、launcher の pin の case、`Pin_` の case、`Row7_PinLine_ReachesTheRejectionReason`、入口の (i)〜(iv)）が XML にある。
  - 全 EditMode 回帰（`17739ada`）: XML の root `Passed`、total 3043、passed 2983、failed 0、inconclusive 25、skipped 35。Inconclusive は全て `SampleGame.Tests.Rendering.Vfx` の PlayTests（§5 の既知の受容 (2)）。step は `failed`（理由は Inconclusive と Unity の終了コード 2。process は自然に終わった。終了 stall は起きていない）。§5 の判定の手順では 1 回目の XML が failed 0・root `Passed` なので AC7 の条件に当たる（合否は判定 C が持つ）。
  - 基盤の offline test（`tools/Harness/Tests/` の Scenario 系）: `Scenario.Tests.ps1` 25 executed 0 failed、`ScenarioDriver.Tests.ps1` 19 executed 0 failed、`ScenarioUnity.Tests.ps1` 29 executed 0 failed。
  - `pwsh tools/contract-audit.ps1`: errors 0、warnings 0。
- 実装中に見た環境の事実: この worktree は Git LFS の file（`unity/Assets/Packages` の NuGet の DLL など 161 件）が pointer のままで、Library の無い最初の 2 回の batch は `ZLogger`・`MessagePack` などが見つからない compile error で止まった（本書の file の error は無かった）。`git lfs checkout` の後の 3 回目から compile が通った。結果は `TestResults/` の別の GUID の directory に残る（git 管理外）。
- 未実行: E 系列（AC6。判定 C の実行担当。§5）、`tools/s43d-base-selection.ps1` の実機での実行（dry-run の offline test だけ通した）。Editor の窓での compile 確認は行っていない（batch の compile で代えた）。
- implementation head commit: `17739adab1f1a3a34005a0b9ad4107f39831c325`
- Phase B 担当・モデル・ベンダー: Claude Code の session（Anthropic、Claude Opus 5.5）。

### 差し戻しの B（1 巡目、2026-12-02）

- 引き継いだ commit `f1119356`。HEAD が一致・clean、implementation head（`17739ada`）が HEAD の祖先で差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致することを確かめて始めた。
- 直した物（§7 の C1。B 適応、凍結の範囲。pin の file の形・置き場所・拒否の形・責務配置・公開面は変えていない）: 修正 commit `d834b1a5`（2 file）。
  - `ContentPinFile.cs`: `Read` の `File.Exists` の分岐を除き、file を直に読む。`FileNotFoundException`・`DirectoryNotFoundException` だけを pin なし（理由なし）にし、それ以外の読みの失敗（`UnauthorizedAccessException`、他の `IOException`、`ArgumentException`・`NotSupportedException` など今の catch の列）は今のまま理由と path を持つ読めない pin にする。空の path の「読まない」は今のまま。例外は漏らさない。`File.Exists` で分けない理由を `Read` の doc の文に書いた。
  - `ContentPinFileTests.cs`: `PathThatIsADirectory_IsUnreadable_NotNoPin`（pin の path に directory を作る → 読めない、理由に path、`Read` が例外を出さない）と `MissingParentDirectory_IsNoPin_WithoutAReason`（親の directory が無い path → pin なし・理由なし）を足した。既存の case の期待は変えていない。
- 新しい implementation head: `d834b1a532d5c2b68834ac36a4a2bfd46295d4db`。AC5 の範囲: 変えた file は §3 の責務マップの 2 file だけで、Framework・Player の入口・上書きの計画の file に差分は無い。
- テストの実行（`pwsh tools/run-tests.ps1`、§5 の起点 filter のまま、この PC、6000.6.9f1、`-nographics`、`d834b1a5` と同じ tree）: step `status=passed`・`exitCode=0`（process は自然に終わった。終了 stall は起きていない）。XML の root `Passed`、total 317、passed 317、failed 0、inconclusive 0、skipped 0（前回の 315 に新しい 2 case）。`ContentPinFileTests` の 20 case は全て `Passed`（新しい 2 case と、`MissingFile_IsNoPin_WithoutAReason`・`EmptyPath_IsNotRead`・`LockedFile_IsUnreadable_WithoutThrowing` を含む）。結果は `TestResults/` の GUID の directory に残る（git 管理外）。
- `pwsh tools/contract-audit.ps1`: errors 0、warnings 0（checks 1〜9）。
- 未実行: 全 EditMode 回帰（AC7）、基盤の offline test（AC8。`tools/` は変えていない）、E 系列（AC6）。どれも判定 C の判定必須。Editor の窓での compile 確認は行っていない（batch の compile で代えた）。
- 担当・モデル: 差し戻しの B の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。独立性制約あり（owner 受容））。

### 差し戻しの B（2 巡目、2026-12-02）

- 引き継いだ commit `a996b0c8`。HEAD が一致・clean、implementation head（`d834b1a5`）が HEAD の祖先、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致することを確かめて始めた。PR の timeline に 2026-12-02T01:34Z より後の新着は無い。
- 直した物（§7 の J1。B 適応、検証の fixture の修正。製品の code・契約・責務配置・公開面・受け入れ条件の文言は変えていない）: 修正 commit `9cf79bd2`（§3 の 2 file。新しい patch の file を repo に足していない）。
  - `tools/s43d-base-selection.ps1`: S0 が固定 patch `PlayerOverlayEdits/ac01-title.patch` から `Title.uxml` の節（`diff --git` から次の `diff --git` の前まで）だけを切り出し（`Get-TitleEditPatch`。節が 1 つでない時と、節が file を足すか消す時は止まる）、X と Y の管理する file `unity/UserSettings/OSMS43dTitleEdit.patch` に同じ bytes で書く。P1・E1・E2 はその file を基盤の `-Patches` に渡す。Cleanup は X と Y の管理する file を戻す（X を足した）。当てた編集は run の証拠に残る: S0 の scenario の行 `step=title-edit`（元の patch の SHA-256・節の見出しの列・切り出した物の SHA-256・path）、S0 の証拠 `title-edit.patch`、基盤の `case-start` の `patches` と `base/` の復元の前の差分。`-DryRun` では管理する file を書かないので、P1・E1・E2 は patch を当てない。
  - `tools/Harness/tests/ScenarioDriver.Tests.ps1`: S4-3d の dry-run の case の fixture の patch を、`Title.uxml` の節・他の tracked の file の節・新しい file の節の 3 つにし、S0 の行の切り出した物の SHA-256 が `Title.uxml` の節と一致すること、節の見出しが 3 つ、patch を当てた case が無いこと、X・Y に管理する file を書いていないこと、復元を確かめる。
- §5 の case の列の「固定 patch `ac01-title.patch`」（P1・E1・E2）の読み替え: その patch の `Title.uxml` の節だけを当てる。根拠は J1 の原因（R1 の記録の `Title` の閉包に、patch が足す `TitleS42Token.uxml` が入り、patch の無い Y では計画が `SourceAbsent` にする）。`Title.uxml` は `Title.unity` が今の guid で参照する既存の file で、節は新しい file も guid の変更も持たない。X と Y に同じ bytes を当てること（S2）は変わらない。
- J1 の例（driver の body で `git apply --include`）と違う直し方にした理由: 基盤の契約（`tools/Harness/README.md`「実機の検証の scenario」）は編集の適用と復元を基盤に置き、driver に git の code を書かせない。AC8 の offline test（`ScenarioDriver.Tests.ps1` の `drivers hold only cases and declared evidence`）が構文木で走査して拒む（例のとおり書いた版はこの test で落ちた）。基盤に hunk の選択を足すのは §3 の外の file なので、基盤の公開の関数（`Set-ScenarioFile` と `-Patches`）だけで同じ編集を当てた。
- 確かめたこと: この worktree の tree に、切り出した節を `git apply --check` で当てられ、変わるのは `Title.uxml` の 1 file・1 行（scratchpad に切り出して確かめた。tree は変えていない）。切り出す path を別の file に替えた写しでは、dry-run の case が落ちた（戻した）。
- テストの実行: 基盤の offline test（AC8。`tools/Harness/Tests/` の Scenario 系）は `ScenarioDriver` 19 executed 0 failed、`Scenario` 25 executed 0 failed、`ScenarioUnity` 29 executed 0 failed。`pwsh tools/contract-audit.ps1` は exit 0（違反なし）。
- 新しい implementation head: `9cf79bd26b752d016953a55f4f325e4d11d01ce2`。AC5 の範囲: 変えた file は §3 の責務マップの 2 file だけで、`unity/` に差分は無い。
- 未実行: Unity のテスト（製品の code と test は変えていない）、E 系列（AC6。判定 C の実行担当）。E3 が `Built` か `Reused` になることは、まだ確かめていない（判定 C の E 系列で確かめる）。
- 担当・モデル: 差し戻しの B の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。独立性制約あり（owner 受容））。

### 差し戻しの B（3 巡目、2026-12-02）

- 引き継いだ commit `05d44496`。HEAD が一致・clean、implementation head（`9cf79bd2`）が HEAD の祖先で差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致することを確かめて始めた。PR の timeline に owner の再レビュー（2026-12-02T08:27Z）より後の新着は無い。
- 直した物（O2。fail-closed の B 適応。pin の file の置き場所・`"pins": []` を含む正しい形・拒否の形（`Unreadable` → `RequirePin` が投げる）・責務配置・公開面・asmdef の参照は変えていない）: 修正 commit `c94bd209`（`ContentPinFile.cs` と `ContentPinFileTests.cs` の 2 file）。
  - `ContentPinFile.cs`（145 → 254 行）: `Parse` が版の検査の後に、本文の字面の最上位の object を 1 段だけ走査する `PinsArrayProblem` を呼び、`pins` の key がちょうど 1 つあり値が `[` で始まることを確かめる。key が無い・値が `null`・object・文字列・数・真偽値・`pins` が 2 つある・走査できない字面は、理由（`it has no "pins" array`・`"pins" is not an array`・`more than one "pins"`・`it is not valid JSON`）と path を持つ読めない pin にする。`"pins": []` だけは今までどおり pin なし。`document.pins ?? Array.Empty` の黙った代わりを除き、走査の後でも `JsonUtility` が配列を作らなかった時は読めない pin にした。key の比較は大小文字を区別する（`JsonUtility` の欄の対応と同じ）。key の escape（`\uXXXX` など）は戻してから比べ、入れ子の object・配列・文字列の中の `pins` は数えない。新しい asmdef の参照・package は足していない（`System.Text` の `StringBuilder` と `System.Globalization` だけ）。class の doc の読めない場合の列に「最上位に `pins` の配列が 1 つだけ無い」を足した。
  - `ContentPinFileTests.cs`: 明示の空配列の 3 case（空白つき・`version` の前・入れ子の値の後）を pin なし、版 1 で最上位に `pins` の配列が 1 つだけ無い 12 case（key が無い・`null`・空の object・entry 1 件の object・文字列・数・真偽値・key の大小文字違い・key の書き違い・入れ子の object の中だけ・文字列の中だけ・2 つ）を読めない pin（理由に path、`RequirePin` が投げる）とし、§8 の P1 の例（正しい entry を持つが key を書き違えた file）と `null` の理由の文の case を足した。既存の case の期待は変えていない。
- §8 の P1 との関係: P1（版 1 で `pins` の key を書き違えた file・`pins` が配列でない file が pin なしと読まれて head を取りうる）は、この修正で同時に閉じた（`PinsKeyInOtherCase`・`PinsKeyMisspelled`・`MisspelledPinsKey_WithAnEntryForTheDeclaration_IsUnreadable_NotNoPin`・`PinsString` などが不合格の例を読めない pin と答える）。P1 が移送先（S5）に残した問いのうち「未知の key を読めない pin にするか」は、この修正では決めていない（最上位の未知の key は今までどおり無視する。O2 の要件 (5) の「形の他の部分を変えない」）。
- 行数: `ContentPinFile.cs` は 145 → 254 行（75% の増加で §3 の 50% の警報に当たる）。分けない理由: 足したのは pin の file の形の検査（§3 の「Policy（形・版・重複・値の検査）」の責務）の 1 段で、変更理由（pin の file の形）・依存・寿命（状態なし）・テストの境界（`ContentPinFileTests`）が同じ。O2 の要件 (5) も変える file をこの 2 つに限る。
- テストの実行（`pwsh tools/run-tests.ps1`、§5 の起点 filter のまま、この PC、6000.6.9f1、`-nographics`、`c94bd209` と同じ tree）: step `status=passed`・`exitCode=0`（process は自然に終わった。終了 stall は起きていない）。XML の root `Passed`、total 334、passed 334、failed 0、inconclusive 0、skipped 0（前回の 317 に新しい 17 case）。`ContentPinFileTests` の 37 case は全て `Passed`。結果は `TestResults/` の GUID `46701373-26f9-401f-811d-09dba5f7331b` の directory に残る（git 管理外）。
- `pwsh tools/contract-audit.ps1`: errors 0、warnings 0（checks 1〜9）。
- 新しい implementation head: `c94bd2093842096d2d78cf594a252b67625a0265`。AC5 の範囲: 変えた file は §3 の責務マップの 2 file だけで、Framework・Player の入口・上書きの計画・`tools/` に差分は無い。
- 票との食い違い: 引き継いだ票の「必要な権限」の行は「Unity を起動しない」と書いていたが、同じ票の次の作業が「起点 filter を走らせ」と指示し、1 巡目の差し戻しの B も同じ経路で走らせたので、次の作業に従って batch のテストを走らせた（Editor の窓は開いていない）。票の行は次の担当の権限に書き直した。
- 未実行: 全 EditMode 回帰（AC7）、基盤の offline test（AC8。`tools/` は変えていない）、E 系列（AC6）。どれも判定 C の判定必須。Editor の窓での compile 確認は行っていない（batch の compile で代えた）。`JsonUtility` が `pins` の型の違う文書を投げるか黙って読むかは個別に確かめていない（どちらでも読めない pin になることを test が確かめる）。
- 担当・モデル: 差し戻しの B の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。独立性制約あり（owner 受容））。
- O3 の後の状態（4 巡目が追記）: この節の `PinsArrayProblem` による字面の走査と `JsonUtility` の読みは、差し戻しの B（4 巡目）が O3 で全て消した。O2 の契約（最上位に `pins` の配列がちょうど 1 つ、`"pins": []` だけが pin なし）は `JsonDocument` の読みで保ち、上の test の case は期待のまま残る。

### 差し戻しの B（4 巡目、2026-12-02）

- 引き継いだ commit `5c381ce6`。HEAD が一致・clean、implementation head（`c94bd209`）が HEAD の祖先で差分が本書だけ、PR #222 の timeline に owner の修正差分レビューと意向の追記（2026-12-02T13:10:09Z・13:10:59Z）より後の新着は無い。
- 直した物（O3。保守性の B 適応で、進行役が票で方法を決めた。pin の file の置き場所・`Read` の分け方・拒否の形（`Unreadable` → `RequirePin` が投げる）・理由の文の形（path と `cannot be read`）・責務配置・公開面・asmdef の参照・package は変えていない）: 修正 commit `3d969abb`（`ContentPinFile.cs` と `ContentPinFileTests.cs` の 2 file）。
  - `ContentPinFile.cs`（254 → 191 行）: `PinsArrayProblem`・`SkipSpace`・`ReadString`・`SkipValue`、`JsonUtility` の `Document`・`Entry` の型と `using UnityEngine` を消した。`Parse` は本文を `JsonDocument.Parse`（既定の options）で 1 回だけ読み、`JsonException` を `it is not valid JSON (…)` の読めない pin にする。最上位が object でない → `it is not a JSON object`。`version` は同じ名前の property がちょうど 1 つで、`Number` かつ `TryGetInt32` が 1 の時だけ通す（無い・2 つ・文字列・小数・`null` は読めない）。`pins` は同じ名前（大文字小文字を区別、`NameEquals` で escape を戻した名前で比べる）の property がちょうど 1 つで `Array` の時だけ通す（無い → `it has no "pins"`、2 つ → `it has more than one "pins"`、`null` を含む配列でない値 → `"pins" is not an array`。どれも `(write "pins": [] for no pins)` を添える）。配列の要素は `Object` でなければ `pins[i] is not an object`。entry の 4 つの値は、key が無ければ空（今までどおり後の検査 `has no contentSet or target`・`ContentPin` の検査で読めない）、文字列でなければ `pins[i].<name> is not a string`、同じ key が 2 つなら `pins[i] has more than one "<name>"`。重複の拒否と `ContentPin` の検査は今までどおり。最上位と entry の未知の key は無視する。class と `Parse` の doc に、1 つの解釈だけで読む理由と読めない場合の列を書いた。
  - `ContentPinFileTests.cs`（211 → 293 行）: 3 巡目までの case は期待を変えていない（`JsonUtility` に触れた注釈の 1 行だけ直した）。足した case: malformed な JSON 13（末尾のカンマ 2・閉じ括弧の種類の違い 2・root の後の文字と 2 つ目の root・block と line の comment・閉じない・single quote・空白だけ・root が配列・root が `null`。正しい entry を持たせた上で読めない）、`version` が整数の 1 でない 4（文字列・小数・`null`・2 つ）、要素が entry でない 10（数・文字列・`null`・配列・正しい entry の後の数（§7 の C4-1）・revision が数・contentSet が `null`・target が真偽値・digest が object・entry の key が 2 つ）、理由の文 `pins[0] is not an object`、E 系列の driver が `ConvertTo-Json` で書く形（CRLF・字下げ）が pin として読めること、未知の key の無視、escape した `pins` の key（`pins`）が `pins` として読めること。
- 票の (3) の契約より狭めた所（どれも読めない側への変化で、D-3 の「壊れた file は head に切り替えない」と同じ向き）: `version` の property が 2 つある file と、entry の中の同じ key が 2 つある file を読めない pin にした。`JsonDocument` は重複した key を受け入れるので、どちらを信じるかの規則を作らないため（`pins` の重複と同じ扱い）。
- 票の (2) の確認: `SampleGame.DependOnAll.Editor` の asmdef は変えずに compile が通った（batch の compile。生成された csproj の参照は Unity の BCL の `System.Text.Json.dll`）。`git diff --stat c94bd209 3d969abb` は上の 2 file だけで、asmdef・`.meta`・`unity/Packages`・`packages.config` の差分は無い。
- 票の (5) の確認: E 系列の driver（`tools/s43d-base-selection.ps1`）が書く pin の file は、`New-PinJson`（`ConvertTo-Json -Depth 4`。Windows の pwsh では CRLF と 2 空白の字下げ）・`{"version":1,"pins":[]}`・壊れた JSON `{ not json` の 3 種。1 つ目は `FileAsTheScenarioDriverWritesIt_IsThePin`（同じ pwsh で出した字面を写した）、2 つ目は `EmptyPins_IsNoPin`、3 つ目は `BrokenJson` が同じ期待で通る。
- 行数: `ContentPinFile.cs` は 254 → 191 行（3 巡目の 50% の警報は解けた。base からは 145 → 191 行）。
- テストの実行（`pwsh tools/run-tests.ps1`、§5 の起点 filter のまま、この PC、6000.6.9f1、`-nographics`、`3d969abb` と同じ tree）: 1 回目は compile error（`out var` の `??` の連鎖が CS0165）で止まり、直して 2 回目。2 回目は step `status=passed`・`exitCode=0`（process は自然に終わった。終了 stall は起きていない）。XML の root `Passed`、total 365、passed 365、failed 0、inconclusive 0、skipped 0（前回の 334 に新しい 31 case）。`ContentPinFileTests` の 68 case は全て `Passed`。結果は `TestResults/` の GUID `31809379-2bb8-4adb-b7c3-57ab047fb8a0` の directory に残る（git 管理外。1 回目は `14d9d194-9594-4165-ab3b-ba1172510a3c`）。
- `pwsh tools/contract-audit.ps1`: exit 0（違反なし）。
- 新しい implementation head: `3d969abbd9d02bbf4d1d356699ca025bb2c1f319`。AC5 の範囲: 変えた file は §3 の責務マップの 2 file だけで、Framework・Player の入口・上書きの計画・`tools/` に差分は無い。§3 の表の `ContentPinFile` の依存の欄（`JsonUtility`）は凍結の本文なので書き換えず、ここに `System.Text.Json` へ替えたことを記録する。
- 未実行: 全 EditMode 回帰（AC7）、基盤の offline test（AC8。`tools/` は変えていない）、E 系列（AC6）。どれも判定 C の判定必須。Editor の窓での compile 確認は行っていない（batch の compile で代えた）。
- 担当・モデル: 差し戻しの B の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。独立性制約あり（owner 受容））。

### 差し戻しの B（5 巡目、2026-12-03）

- 引き継いだ commit `5d893f50`。HEAD が一致・clean、implementation head（`3d969abb`）が HEAD の祖先で差分が本書だけ、PR #222 の状態ブロックが §0 と一致し、timeline の 2026-12-02T13:10:59Z より後の新着は owner の修正差分レビュー（14:41:39Z。孤立した surrogate の escape で `GetString`/`NameEquals` が投げうる、再現したら必要な例外だけを `Unreadable` にする局所修正で足りる）だけ。
- 直した物（Q1。owner が上限を超えて認めた差し戻し。pin の file の置き場所・形・拒否の形（`Unreadable` → `RequirePin` が投げる）・理由の文の形（path と `cannot be read`）・責務配置・公開面・asmdef・package は変えていない）: 修正 commit `5985852e`（`ContentPinFile.cs` と `ContentPinFileTests.cs` の 2 file）。
  - `ContentPinFile.cs`（191 → 210 行）: `EntryString` の `GetString()` の `InvalidOperationException` だけを `pins[i].<name> is not a valid string (<例外の文>)` の理由にした。`Parse` の全体は広い catch で包んでいない。
  - 同じ原因の key の側: 足した test の 1 回目の run で、Unity（6000.6.9f1）の上では key の名前の比較 `JsonProperty.NameEquals` も、対にならない surrogate の escape を持つ名前で同じ `InvalidOperationException`（`JsonReaderHelper.TryUnescape` から）を投げ、`Single` から `Read` の外へ漏れることを観測した（§8 の C' は .NET 8 の上で偽を返すと記録していた）。`Single` の数え方を `Find` に分け、`NameEquals` の `InvalidOperationException` だけを `<owner> has a property name that is not a valid string (…)` の理由にした。`EntryString` は `TryGetProperty`（同じ比較の経路）をやめて `Find` を使う。最上位と entry の両方に当たる。
  - 契約の変化（読めない側への狭め。D-3 の「壊れた file は head に切り替えない」と同じ向き）: 名前を比べられない key は、それが `version`・`pins`・entry の 4 つの key のどれかを決められないので、未知の key として無視せず読めない pin にした。他の未知の key は今までどおり無視する。class の doc の読めない場合の列に 2 つ（値と key の名前の対にならない surrogate の escape）を足した。
  - `ContentPinFileTests.cs`（293 → 326 行）: 宣言の entry と他の contentSet の entry の `revision` に `\ud800`・`\udc00` を持つ 4 case（読めない、理由に path と `pins[i].revision is not a valid string`、`Read` が例外を出さない）と、最上位の key・entry の key に対にならない surrogate の escape を持つ 2 case（読めない、理由に `has a property name that is not a valid string`）を足した。既存の case の期待は変えていない。進行役の追加の指示のとおり、注釈の「§8 の P1 の例」と class の doc の「S4-3d の AC2」を本書に依らない文に直した（§8 の Q3 の前半）。
- テストの実行（`pwsh tools/run-tests.ps1`、§5 の起点 filter のまま、この PC、6000.6.9f1、`-nographics`）: 1 回目（`GetString` だけを直した tree。key の case は無視を期待した）は XML の root `Failed`、total 370、passed 369、failed 1（`UnpairedSurrogateEscapeInAnUnknownKey_IsIgnored_WithoutThrowing` が上の `NameEquals` の例外）。process は自然に終わった。結果は `TestResults/807b2086-2718-46df-bda3-7067904a75ee/`。2 回目（`5985852e` と同じ tree）は step `status=passed`・`exitCode=0`（process は自然に終わった。終了 stall は起きていない）。XML の root `Passed`、total 371、passed 371、failed 0、inconclusive 0、skipped 0（前回の 365 に新しい 6 case）。`ContentPinFileTests` の 74 case は全て `Passed`。結果は `TestResults/e808ebc9-da8a-4886-a189-e0c4c30ba7dd/`（git 管理外）。
- `pwsh tools/contract-audit.ps1`: exit 0（errors 0、warnings 0、checks 1〜9）。
- 新しい implementation head: `5985852e1e20569ca8c789a74c0cb77446bb699b`。AC5 の範囲: 変えた file は §3 の責務マップの 2 file だけで、Framework・Player の入口・上書きの計画・`tools/`・asmdef・`.meta` に差分は無い（`git diff --stat 3d969abb 5985852e`）。
- 未実行: 全 EditMode 回帰（AC7）、基盤の offline test（AC8。`tools/` は変えていない）、E 系列（AC6）。どれも判定 C の判定必須。Editor の窓での compile 確認は行っていない（batch の compile で代えた）。`System.Text.Json` の残りの API（`GetRawText`・`TryGetInt32`・`EnumerateObject`・`EnumerateArray`）は escape を戻さないので個別の case を足していない。
- 担当・モデル: 差し戻しの B の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。独立性制約あり（owner 受容））。

### 動作確認

- 対象 head: なし（`対象なし`）
- 条件ごとの実行担当・環境・実行したコマンド: なし
- 生の観測（出力、事前・事後の観測。合否は書かない）と保存先・状態: なし
- 検証経路の期待と違う観測と、B への差し戻し: なし
- `未実施` の条件と理由・担当: `対象なし`（§5: E 系列は batch の content の build と Editor の中の上書きの build を含むので、判定 C の実行担当が走らせる）

## 7. Phase C

### 発見 C（1 回目、2026-12-02）

- 種別: 発見 C（GO 判定はしない。C' は起こさない）。引き継いだ commit `19609254`。HEAD が一致・clean、implementation head（`17739ada`）が HEAD の祖先で、そこから HEAD までの差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致することを確かめて始めた。PR の timeline の新着は、2026-12-02T01:34Z の owner の「Phase B 実装レビュー」の後に無い。
- 使用したevidence bundle の取得案内・状態: 未生成（発見 C は bundle を作らない）。固定した入力は commit（`cde54c45..17739ada`。Phase B の 2 commit は `0eea63f1..17739ada`）の完全 diff と下の機械検査。Artifact Storage は使っていない。
- 読んだ範囲: §0〜§8（§5.1 は決めの理由を確かめる所だけ）。code は Phase B の差分の全体（`ContentPinFile.cs` の全体、`ContentAcquireLauncher.cs`・`ContentAcquireContract.cs`・`PlayEntryCandidates.cs`・`PlayEntryInterceptor.cs` の diff と `SameInputsAsNow`・`Start` の例外の道、test の追加の case の名前と AC10 の launcher の case・`LockedFile` の case の本文）、driver の case の本体（S0〜Cleanup）と補助の関数（pin・cache の一覧・状態の保存）。
- 構造適合:
  - 変更の file（AC5）: Phase B の 2 commit が変えた file は §3 の責務マップの file と新しい file の `.meta` だけ（`git diff --name-only 0eea63f1 17739ada`）。`git diff --stat cde54c45 17739ada -- unity/Assets/OneStarMaker` は空。`PlayerOverlay*.cs`・`PlayerCompatibility.cs`・`PlayablePlayerLocator.cs`・`PlayEntryOverlay.cs` に差分は無い。`ContentPinFile.cs` に `File.Write`・`File.Replace`・`File.Move` は無い。新しい公開面・asmdef の参照・状態は無い。
  - D-14 の移動（AC5）: `4121cb7c` で `ContentAcquireLauncher.cs` から消えた 129 行と、`ContentAcquireContract.cs` の namespace の `{` の次の行から対応する `}` の前の行までの 128 行は、空行を除くと元の順のまま一致した（§6 の記録と同じ）。移動の commit は 3 file（2 つの `.cs` と新しい `.meta`）だけ。
  - AC9: `17739ada` で `unity/Assets/SampleGame` と `unity/Assets/OneStarMaker/Scripts` を `new ContentAcquisitionRequest`・`ContentAcquisition.AcquireAsync(`・`new ContentPin(` で `git grep`（test を除く）した結果は、`ContentAcquireLauncher.TakeSnapshot`（`ContentAcquireLauncher.cs:444`）、`DefaultPorts`（`:788`）、`ContentPinFile.Parse`（`ContentPinFile.cs:120`）の 3 か所で、許す一覧の外は無い。
  - 責務の照合: pin の読みと検査、key と要求に入れる値（`KeyRevision`・`KeyManifestSha256`・`RequirePin`）は `ContentPinFile` にあり、launcher は `TakeSnapshot` で 1 回読んで呼ぶだけ（`ContentAcquireLauncher.cs:436-449`）。読めない pin は `RequirePin` が投げて `Start` の今の `Refused`（`:336-337`）と wrapper の `Failed` に乗り、新しい枝は無い（D-3）。key の等しさに pin の 2 欄が入り（`:129-136`）、`Admit` は変わっていない（D-3a）。`Finish` が結果に key の pin の欄を書き（`:593-594`）、`SameInputsAsNow` が作り直す key に入れる（`:394-395`）。今の設定の読みが投げれば偽と理由（`:402-407`）。`Complete` は操作が始めに読んだ pin を `Select` に渡し、読み直さない（`:546-550`）。`PlayEntryCandidates.Select` は読めない pin を候補なしの理由で返し、pin がある時は pin の組の install だけを検証する（`SelectPinned`）。installed の directory が無い時も pin の行を理由にする。pin が無い時の道は変わっていない（N2）。`PlayEntryInterceptor` の差分は `CollectFacts` の 1 か所で pin を読んで渡すだけ。§3 の各行の「担う物」と member の対応に差を見つけていない。
  - §6 の「HANDOFF との差」1〜5: 1（どの key の重複も読めない）は D-3 の「他の contentSet の entry だけが壊れていても file 全体を読めない」の規則の中にあり、拒否の対象を広げる向きで、pin の無い利用者（file が無い）を変えない。2（pin の候補は `HasMultiple` を立てず、他の install を使わない Warning を足す）は D-4 の「pin の組の install だけを候補にする」の中で、`PlayEntryDecision` を変えていない。3・4 は test と driver の offline test の足し方、5 は行数の説明。どれも凍結の範囲の B 適応と読んだ。
  - 行数の警報: `ContentAcquireLauncher.cs` 800 行は §3 が 500 行の警報への扱いを先に書いた範囲（見込み約 795）。`ContentAcquireLauncherTests.cs` 1098 行・driver 676 行は見込みより多いが、足した物は §2.4 の AC の case と §5 の E 系列で、責務は増えていない。どれも阻害しない。
  - 常時契約: 変えた・新しい `.cs` は全て先頭が `#nullable enable`。追加の行に `record` の型・`Task.Delay`・`Thread.Sleep` は無い（`record` の字は変数名と doc の文だけ）。破棄されうる `UnityEngine.Object` は扱わない（`?.`・`??` は `ContentPin` と `ContentPinRead` の C# の型だけ）。Editor の code は `SampleGame.DependOnAll.Editor` の中。
  - 検証の driver（AC6 の形）: `tools/s43d-base-selection.ps1` の case の列・pin の書き方・R1/D1/R2/D2 の出所（`publish-p1`・`publish-p2` の写しだけ。無ければ止める）・E5 の `r-missing` の事前確認・E6 の barrier と取消・pin の書き換えの順・E7 の「走っている」か「`Request` で終わっている」の見分け・cache の全 file の相対 path と SHA-256 の一覧は、§5 の case の列と照合の規則のとおりだった。実機では走らせていない（判定 C の実行担当）。
- 現在の問いを阻害する findings:
  - **C1（owner の Phase B 実装レビューの P1 を確かめた物。severity 高、category semantic、owner の指摘と duplicate、accepted）:** `ContentPinFile.Read` の冒頭（`ContentPinFile.cs:91`）は `!File.Exists(path)` を pin なし（理由なし）に変える。`File.Exists` は file が無い時だけでなく、権限が足りない・path の形が不正・path が directory などで存在を確かめられない時も偽を返す（.NET の API の契約）ので、実在するが読めない pin の file が「pin なし」になる。
    - 違反する凍結済み条件: D-3（file はあるが読めない時は取得を始めずに拒み、head に戻らない）、N1（崩れうる経路として「pin の読みの失敗を pin なしと読む経路」を名指して塞ぐ）、N4（pin がある時は pin の組の install でだけ入り、他の install に黙って切り替えない）、AC2・AC4（読めない file は理由つきで読めない）。
    - 違反に至る順序: (1) checkout Y の `UserSettings/OSMContentPin.json` に (spring-full, StandaloneWindows64-Player, R1, D1) の pin があり、取得元の head は R2。(2) その file に利用者の属性の読み（RA）と読み（R）の拒否、`UserSettings` に一覧（RD）の拒否がかかっている（ACL の継承・別の利用者が書いた file など）。(3) 窓のボタンで取得 → `TakeSnapshot` → `ContentPinFile.Read` で `File.Exists` が偽 → pin なし → 要求に pin が無く、key の pin も空 → 取得は head の R2 を `Declared` で取る（N1・D-3 の違反）。(4) Play を押す → `CollectFacts` の `Select` も pin なしの今の並びで、install 済みの R2（か記録の revision）で Play に入る（N4・D-4 の違反）。`SameInputsAsNow` も同じ読み口なので、待ちの後の比較も pin なしで真になりうる。
    - 一次証拠: `ContentPinFile.cs:91`。この PC の PowerShell 7.7（.NET）で scratchpad の file に上の (2) の ACL をかけると、`[IO.File]::Exists` は `False`、`[IO.File]::ReadAllText` は `System.UnauthorizedAccessException`（Access to the path … is denied）、ACL を戻すと `Exists` は `True` だった（file は確かめた後に消した）。Unity の Mono の BCL の `File.Exists` も、存在を確かめられない時は偽を返す同じ API の契約で、Unity の中では走らせていない。既存の `LockedFile_IsUnreadable_WithoutThrowing` は `File.Exists` が真になる排他の開きだけを見るので、この道を見ていない。
    - 修正先の分類: B 適応（`ContentPinFile.Read` の中の実装の修正。pin の file の形・置き場所・拒否の形（D-3 の設定の読みの失敗）・責務配置・公開面を変えない）。Phase A は再開しない。
    - 直し方の要件: 空の path の「読まない」（pin なし）は今のまま。`File.Exists` で先に分けず、直に読んで、不存在（`FileNotFoundException`・`DirectoryNotFoundException`）だけを pin なしにし、それ以外の読みの失敗（`UnauthorizedAccessException`、他の `IOException`、path の形の例外など）は理由と path を持つ読めない pin にする。例外は今のまま漏らさない。
    - 直した後に確かめること（AC2・AC4 の case の足し方。環境に依る ACL の test は求めない）: (i) pin の path に directory がある（存在を確かめられないが不存在ではない、決定的に作れる例）→ 読めない（理由に path）で、`Read` が例外を出さない。(ii) path の親の directory が無い → pin なし・理由なし。(iii) 既存の `MissingFile_IsNoPin_WithoutAReason`・`EmptyPath_IsNotRead`・`LockedFile_IsUnreadable_WithoutThrowing` が期待を変えずに通る。§5 の起点 filter の XML で failed 0。
- 判定 C への確認事項（阻害しない）:
  1. docs-audit の warning 2 件（`DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md` の §7・§8 が両方埋まっている）は本書と関係しない既知の状態。
- 後続スライスへ移送する findings: なし。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由:
  - Unity: 走らせていない。理由: 差し戻し（C1）が決まり、修正で implementation head が変わる。Phase B は `17739ada` の commit の前の同じ tree で §5 の起点 filter（315 件 failed 0）と全 EditMode 回帰を走らせている（§6。B の記録で、判定の入力にしない）。修正の後の起点 filter は差し戻しの B が走らせ、次の発見 C が修正の head で確かめる。
  - pwsh: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、`tools/Harness/tests/` の `ScenarioDriver.Tests.ps1`・`Scenario.Tests.ps1`・`ScenarioUnity.Tests.ps1`（AC8 の走査の列と dry-run の case を含む）。
  - 機械検査（`git diff`・`git grep`）: AC5（変えた file、Framework の差分、Player の入口・上書きの計画の file の差分、`ContentPinFile` の書き込みの関数、D-14 の移動の一致）、AC9（上の構造適合）、hard gate（変えた `.cs` の `#nullable enable`、追加の行の `record`・`Task.Delay`・`Thread.Sleep`）。
  - C1 の確かめ: 上の一次証拠の PowerShell の試行（scratchpad の file。repo と Unity に触れていない）。
- テスト結果:
  - pwsh: contract-audit は errors 0・warnings 0（checks 1〜9）。docs-audit は errors 0・warnings 2（上の確認事項 1）。ScenarioDriver 19 executed 0 failed、Scenario 25 executed 0 failed、ScenarioUnity 29 executed 0 failed。
  - 機械検査: 違反なし（上の構造適合のとおり）。
- 判定必須のうち未実行: 全て（起点 filter の全件、全 EditMode 回帰（AC7）、基盤の offline test の判定の run（AC8）、E 系列（AC6））。GO 候補 head がまだ無い。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし。
- 未確認事項: C1 の順序は Unity の Mono の中では作っていない（.NET の試行と API の契約で確かめた）。driver の実機での走り（判定 C の実行担当）。
- 担当・モデル: 発見 C の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。Phase A・B の session ではないが、Phase B と同じ model なので独立性制約あり（owner 受容））。差し戻しの巡: B と発見 C の間の 1 巡目（上限 4 巡）。

### 発見 C（2 回目、2026-12-02）

- 種別: 発見 C（差し戻しの B（1 巡目）の修正の後の head の再レビュー。GO 判定はしない。C' は起こさない）。引き継いだ commit `080c16c5`。HEAD が一致・clean、implementation head（`d834b1a5`）が HEAD の祖先で、そこから HEAD までの差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致することを確かめて始めた。PR の timeline に 2026-12-02T01:34Z より後の新着は無い。
- 使用したevidence bundle の取得案内・状態: 未生成（発見 C は bundle を作らない）。固定した入力は commit の完全 diff（`cde54c45..d834b1a5`。修正は `17739ada..d834b1a5`）と下の機械検査。Artifact Storage は使っていない。
- 読んだ範囲: §0〜§8（§5.1 は読んでいない）。code は修正の差分の全体（`ContentPinFile.cs` の全体と `ContentPinFileTests.cs` の追加）、Phase B の product の差分の全体（`ContentAcquireLauncher.cs`・`ContentAcquireContract.cs`・`PlayEntryCandidates.cs`・`PlayEntryInterceptor.cs`）と `Start`・`SameInputsAsNow` の例外の道、`PlayEntryAcquisitionTransactionTests.cs` の差分。driver（`tools/`）は 1 回目の後に変わっていないので読み直していない。
- C1 の修正の照合（§7「発見 C（1 回目）」の「直し方の要件」と「直した後に確かめること」）:
  - 要件: `Read`（`ContentPinFile.cs:97-112`）は空の path だけを読まずに pin なしにし（`:99`）、`File.Exists` で先に分けず直に `File.ReadAllText` で読む。`FileNotFoundException`・`DirectoryNotFoundException` だけを pin なし・理由なしにし（`:102-105`。どちらも `IOException` の派生で、先の catch が先に当たる）、`IOException`・`UnauthorizedAccessException`・`ArgumentException`・`NotSupportedException`・`DecoderFallbackException`・`SecurityException` は理由と path を持つ読めない pin にする（`:106-110`）。例外は漏らさない。`File.Exists` で分けない理由が `Read` の doc の文にある（`:88-96`）。pin の file の形・置き場所・拒否の形（D-3。`RequirePin` が投げて `Start` の `Refused`／wrapper の `Failed`）・責務配置・公開面は変わっていない。満たす。
  - pin の file を読む製品の箇所は `TakeSnapshot`（`ContentAcquireLauncher.cs:442`。`SameInputsAsNow` もここを通る）と `CollectFacts`（`PlayEntryInterceptor.cs:314`）の 2 か所で、どちらも `ContentPinFile.Read` を通る。`File.Exists` の字は `ContentPinFile.cs` の doc の文だけに残る（`git grep`）。C1 の順序の (3)（取得が head を取る）と (4)（Play が別の install で入る）は、同じ読み口なので両方塞がった。
  - 確かめること: (i) `PathThatIsADirectory_IsUnreadable_NotNoPin`（pin の path に directory → `AssertUnreadable`: `Pin` が null、`Problem` に path と `cannot be read`、`RequirePin` が path を持つ例外。`Read` は `DoesNotThrow`）。(ii) `MissingParentDirectory_IsNoPin_WithoutAReason`。(iii) 既存の `ContentPinFileTests` の case は差分が追加だけで期待を変えていない。起点 filter の XML: 差し戻しの B が残した `TestResults/` の結果（run の開始は `d834b1a5` の commit の 4 分後、filter は §5 の値のまま）を読んだ。root `Passed`、total 317、passed 317、failed 0。`ContentPinFileTests` の 21 の test case（`TestCase` の展開を含む）は全て `Passed` で、(i)(ii) と `MissingFile_IsNoPin_WithoutAReason`・`EmptyPath_IsNotRead`・`LockedFile_IsUnreadable_WithoutThrowing` を含む。B の session の結果なので判定の入力にしない（判定 C が GO 候補 head で走らせ直す）。満たす。
- 構造適合（Phase B の全体を見直した）:
  - 変更の file（AC5）: `cde54c45..d834b1a5` が変えた file は §3 の責務マップの file・新しい file の `.meta`・本書だけ（`git diff --name-only 0eea63f1 d834b1a5`）。`git diff --stat cde54c45 d834b1a5 -- unity/Assets/OneStarMaker` は空。`PlayerOverlay*.cs`・`PlayerCompatibility.cs`・`PlayablePlayerLocator.cs`・`PlayEntryOverlay.cs` に差分は無い。修正の commit は §3 の 2 file だけを変えた。
  - 責務: 1 回目の照合（D-3・D-3a・D-4 の member の対応）を修正の後の code で読み直し、差は無かった。`SameInputsAsNow` は今の設定の読み（pin を含む）が投げれば偽と理由（`ContentAcquireLauncher.cs:402-407`）、終わった操作は結果の key の pin の欄から key を作り直す（`:394-395`）。`SelectPinned` は pin の組（revision と digest）の install だけを検証し、無い・digest が違う・検証に通らない時は `Describe`（path・revision・digest）を先頭にした理由で候補なし。`PlayEntryAcquisitionTransactionTests` の fixture の変更（`SameInputsPort`）は置いた時だけ使う口で、既存の case の道を変えない（§6 の HANDOFF との差 3）。
  - 常時契約: 変えた・新しい `.cs` は全て先頭が `#nullable enable`。追加の行に `record` の型・`Task.Delay`・`Thread.Sleep` は無い（`record` の字は変数名と doc の文だけ）。破棄されうる `UnityEngine.Object` は扱わない。Editor の code は `SampleGame.DependOnAll.Editor` の中。
  - 重要な判断の復元: C1 の直し方の理由（`File.Exists` で分けない）は `Read` の doc の文から復元できる。
- 現在の問いを阻害する findings: なし。
- 判定 C への確認事項（阻害しない）:
  1. docs-audit の warning 2 件（`DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md` の §7・§8 が両方埋まっている）は本書と関係しない既知の状態（1 回目と同じ）。
- 後続スライスへ移送する findings: なし。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由:
  - Unity: 走らせていない。理由: 修正の確認に要る §5 の起点 filter は、差し戻しの B が修正の commit と同じ tree で走らせた結果の XML が残っており、それを読んで「直した後に確かめること」の (i)〜(iii) を確かめた。判定必須の全件は判定 C が GO 候補 head で走らせる。
  - pwsh: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`。基盤の offline test は、`tools/` が 1 回目の後に変わっていないので走らせていない（判定 C の判定必須）。
  - 機械検査（`git diff`・`git grep`）: AC5（変えた file、Framework の差分、Player の入口・上書きの計画の file の差分）、pin の file を読む製品の箇所と `File.Exists` の残り、hard gate（変えた `.cs` の `#nullable enable`、追加の行の `record`・`Task.Delay`・`Thread.Sleep`）。
- テスト結果:
  - pwsh: contract-audit は errors 0・warnings 0（checks 1〜9）。docs-audit は errors 0・warnings 2（上の確認事項 1）。
  - 機械検査: 違反なし（上の構造適合のとおり）。
- 判定必須のうち未実行: 全て（起点 filter の全件、全 EditMode 回帰（AC7）、基盤の offline test の判定の run（AC8）、E 系列（AC6））。GO 候補 head は implementation head 欄の commit。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし。
- 未確認事項: ACL で読みを拒まれた pin の file の道は Unity の Mono の中で作っていない（環境に依る test は C1 の要件で求めていない。directory の case が Unity の中で読めない pin になることは上の XML で確かめた）。driver の実機での走り（判定 C の実行担当）。
- 担当・モデル: 発見 C の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。Phase A・B・差し戻しの B の session ではないが、Phase B と同じ model なので独立性制約あり（owner 受容））。差し戻しの巡: B と発見 C の間の 1 巡目の再レビュー（上限 4 巡）。

### 判定 C（実行担当、2026-12-02）

- 種別: 判定 C の実行担当（凍結済みのコマンドを走らせ、生の結果と所在だけを書く。照合・合否・判定はしない。判断担当は別の session）。引き継いだ commit `ff364e7f`。HEAD が一致・clean、implementation head（`d834b1a5`）が HEAD の祖先、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致することを確かめて始めた。PR の timeline に 2026-12-02T01:34Z より後の新着は無い。Git LFS の file は 161 件とも実体（`git lfs ls-files`）。
- 対象: GO 候補 head `d834b1a532d5c2b68834ac36a4a2bfd46295d4db`（implementation head 欄）。Unity のテストは引き継いだ commit の tree（head からの差分は本書だけ）、E 系列は `-Commit` に head を渡し、基盤が用意した X・Y の HEAD が `d834b1a5` だった。
- 結果の所在: 全てこの実行の worktree（`osm-s43d`）の `TestResults/` の下（git 管理外）。evidence bundle は未生成（Artifact Storage は使っていない）。
  - 全 EditMode 回帰: `TestResults/c05cffd9-0375-4094-98f9-a9f03b81bc30/`（`results.xml`・`unity.log`・`step.json`）。起動の標準出力と PID は `TestResults/s43d-judgment-c/full-editmode-*`。
  - 基盤の offline test と機械検査: `TestResults/s43d-judgment-c/offline-20261202T130345/`（各 test の標準出力と `-ResultPath` の JSON、`contract-audit.txt`、`docs-audit.txt`、AC5 の `git diff --stat` 2 つ、`head.txt`）。
  - E 系列: run の root `TestResults/scenario/s43d/s43d-jc1/`（`driver.jsonl`・`base/`・`evidence/`・`managed/`・`scenario-run.json`）。driver の標準出力は `TestResults/s43d-judgment-c/e-series-s43d-jc1.out.txt`（標準エラーは空）。
- 実行したコマンドと生の結果:
  - 全 EditMode 回帰（AC7）: `pwsh -NoProfile -File tools/run-tests.ps1`（filter なし、`-nographics`、6000.6.9f1、sandbox 外、`Start-Process` で切り離し）。step: `status=failed`・`exitCode=1`、`failure` は「Inconclusive のテストがあります」と「Unity process が正常終了しませんでした: 2」の 2 行、`compileErrors` は空、process は 04:09:49Z〜04:37:35Z で終了コード 2。XML の root `Passed`、total 3045、passed 2985、failed 0、inconclusive 25、skipped 35（leaf も同じ数）。Inconclusive の 25 件は全て `SampleGame.Tests.Rendering.Vfx` の下。`unity.log` に `error CS` は 0 件。runner の pwsh と Unity は外から止めずに終わり、終了の後に Unity の process は残っていない（終了 stall は起きていない）。
  - 起点 filter の全件: 別の process では走らせていない。§5 の起点 filter の 9 class は同じ platform・graphics の条件の全 EditMode に含まれるので、Phase C の「同じ条件でまとめられるテストは 1 プロセスに集約する」に従い上の 1 回にまとめた。上の XML の中の 9 class の leaf は 317 件で全て `Passed`（`ContentAcquisitionTests` 64、`ContentAcquireLauncherTests` 49、`ContentAcquireOutcomesTests` 5、`ContentAcquireRequestsTests` 43、`ContentBaseSelectionTests` 8、`ContentPinFileTests` 20、`PlayEntryAcquisitionTransactionTests` 53、`PlayEntryCandidatesTests` 26、`PlayEntryDecisionTests` 49。完全名の前方一致で数えた）。
  - 基盤の offline test（AC8）: `pwsh -NoProfile -File tools/Harness/Tests/<名前>.Tests.ps1 -ResultPath <JSON>`。`Scenario` 25 executed 0 failed、`ScenarioDriver` 19 executed 0 failed、`ScenarioUnity` 29 executed 0 failed（3 つとも exit 0）。`ScenarioDriver` の出力に `[s43d]` の case の行がある。
  - 機械検査: `pwsh -NoProfile -File tools/contract-audit.ps1` は exit 0（違反なし。検査 1 の差分 10 file、基点 `cde54c4`）。`pwsh -NoProfile -File tools/docs-audit.ps1` は exit 0、errors 0、warnings 2（`DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md` の §7・§8）。`git diff --stat cde54c45 d834b1a5 -- unity/Assets/OneStarMaker` の出力は空、全体は 17 files changed。
  - E 系列（AC6）: `pwsh -NoProfile -File tools/s43d-base-selection.ps1 -RunId s43d-jc1 -Commit d834b1a532d5c2b68834ac36a4a2bfd46295d4db`（sandbox 外、`Start-Process` で切り離し、04:38:10Z 起動、`-Only` の続きなし）。driver は `[s43d] done` を出して終わった。`driver.jsonl` は 310 行で、`case-end` は S0・P1・P2・E1〜E7・Cleanup の 11 件とも attempt 1・`base` `ok`・`failure` 空。`process-exit` は 12 件（Editor 8、batch 2（P1・P2）、command 1、helper 1）で、全て終了コード 0・`forced` 偽。`quarantine` の行は無い。実行担当は process を外から止めていない（P1・P2 の batch を含む）。`evidence/` は 10 case の directory に 176 file。走った後の X・Y は `git status --short` が空、HEAD は `d834b1a5`。Unity の process は残っていない。
- 照合・判定: していない（判断担当が §5 の照合 script の方式と全 EditMode 回帰の判定の手順で行う）。S2 の確認地点（E1 の上書きの root の数）の値も読んでいない。
- 担当・モデル: 判定 C の実行担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。Phase A・B・差し戻しの B・発見 C の session ではないが、Phase B と同じ model なので独立性制約あり（owner 受容））。

### 判定 C（判断担当、2026-12-02）

- 種別: 判定 C の判断担当（実行担当と別の session）。引き継いだ commit `e8ba826d`。HEAD が一致・clean、implementation head（`d834b1a5`）が HEAD の祖先で、そこから HEAD までの差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致することを確かめて始めた。PR の timeline に 2026-12-02T01:34Z より後の新着は無い。
- 使用したevidence bundle の取得案内・状態: 未生成。照合の入力は実行の worktree の `TestResults/` の下の生の結果（§7「判定 C（実行担当）」の所在）で、E 系列は run の root を scratchpad に写した物に script を当てた。J1 で head が変わり、この結果は次の判定の入力にならないので、bundle は作らない（次の判定 C が新しい head で作る）。Artifact Storage は使っていない。
- 照合 script（§5 の「判定 C の offline 実行」）: 判断担当が Python で書き、network・資格情報を使わずに実行した。期待の R1・D1・R2・D2 は `evidence/P1|P2/1/last-result.json` の `identity` と `manifestSha256` だけから取り、§5 の表の各行を照合する（欄が無い・読めない時はその行を不合格にする）。cache の同一性は全 file の相対 path と SHA-256 の集合（E5 (b) だけ `control/transaction.lock` を除く）。E7 の `bytesOrigin` は、driver が書いた取得元の場所の file が LAN の URL を持ち（場所の root は空の directory）、`bytesOrigin` が空でも `samplegame-local-publish` でもなく、LAN の server の要求の記録が R1 の path に 200 を返したことで LAN の取得元と読んだ。script・合成 fixture・照合の結果は `TestResults/s43d-judgment-c/judge-20261202/`（git 管理外、`SHA256SUMS` つき）。
  - 合成 fixture（§5 の表から作り、実の run から作らない）を先に通した: 合格の写しは全行合格。E5 (b) の試行に `Target` の段の物がある写し（凍結した不合格例）は E5 (b) が不合格。足した不合格の写し 3 つ（E1 の上書きが `Built`・root 1、E7 の `title` の欄が無い、E6 (b) の 1 回目の Play が R1 で入る）も、それぞれの行が不合格。
- 照合の結果（GO 候補 head `d834b1a5`）:
  - AC6（E 系列 `s43d-jc1`）: 期待の R1 `20261202T044804780Z-…`・R2 `20261202T045140561Z-…`（digest も別）。15 行のうち 14 行が合格し、**E3 の Play が不合格**（J1）。E1（S2 の確認地点）は `NotRequired`・`overlayRoots` 0・`buildSeconds` `not-run`・`identity` 空・`Title` が R1・D1・`ContentDirectory`・`VerifiedDigest` で、§5 の未知の経路 S2 は成立した。E3 の取得（`AlreadyInstalled`・R1・D1・`Pinned`）、E1・E2・E4 の全行、E5 (a)〜(d)、E6 (a)(b)、E7 は表のとおり。E7 は依頼の後の読みで `IsRunning` が真だった（`whenPressed` `running`）が、Editor の log では取得の終わりが Play の開始より前にあり、record の取得の欄は空だった。§5 の表の「終わった後に押した時」の扱いで合流は未観測と記録し、revision の項目（R1・D1・`Pinned`・`Request`・LAN の取得元、`EnteredPlay` R1、`Title` R1・D1、依頼の file 2 つとも無い）で合格とした。取得は 1 回だけで、Play が別の取得を始めた記録は無い。
  - AC7（全 EditMode 回帰、`c05cffd9-…` の 1 回目の XML）: root `Passed`、total 3045、passed 2985、failed 0、inconclusive 25、skipped 35（leaf も同じ）。Inconclusive の 25 件は全て `SampleGame.Tests.Rendering.Vfx`（§5 の既知の受容 (2)）。step の `failed`・終了コード 2 は既知の受容 (2) の形で、`unity.log` に `error CS` は無い。§5 の判定の手順で合格。
  - 起点 filter の全件: 同じ XML の中の 9 class の leaf 317 件が全て `Passed`（class ごとの件数は実行担当の記録と一致）。差し戻しの B の 2 case（`PathThatIsADirectory_IsUnreadable_NotNoPin`・`MissingParentDirectory_IsNoPin_WithoutAReason`）、`Row7_PinLine_ReachesTheRejectionReason`、名前に `Pin` を含む Build の case 49 件、`SameInputs` の 3 件を含む。AC1〜AC4・AC10・AC11 の単体の case はこの集合にあり全て通った。
  - AC8: `Scenario` 25・`ScenarioDriver` 19・`ScenarioUnity` 29 の各 executed で failed 0（`-ResultPath` の JSON）。`ScenarioDriver` の出力に `[s43d]` の case の行がある。合格。
  - AC5: `git diff --stat cde54c45 d834b1a5 -- unity/Assets/OneStarMaker` が空（実行担当の出力と、判断担当の読み直し）。変えた file の照合は発見 C（2 回目）のとおりで、その後 implementation head は動いていない。合格。
  - AC9: `d834b1a5` の `git grep`（test を除く）は `ContentAcquireLauncher.cs:444`（`TakeSnapshot`）・`:788`（`DefaultPorts`）・`ContentPinFile.cs:132`（読み口）の 3 か所で、許す一覧の外は無い。合格。
  - 機械検査: contract-audit は errors 0・warnings 0、docs-audit は errors 0・warnings 2（既知の 2 件。本書と関係しない）。
- 現在の問いを阻害する findings:
  - **J1（severity 高、category acceptance。AC6 の E3 の行の不成立）:** E3（patch の無い Y、pin R1・D1）の Play は `EnteredPlay`・`record.revision` R1 だったが、`policy.overlay.state` が `UnbuildableOnly`・`overlayRoots` 0・`buildSeconds` `not-run` で、`unbuildable` は `Title`（Scene、Full、`SourceAbsent`、組 `LoadsFromBase`）。Warning は「Your edits affect these roots, but they cannot be rebuilt from your checkout; they load the base version (1): Title (Scene, Full, SourceAbsent)」。表の期待は `Built` か `Reused`・`overlayRoots` 1 以上。
    - 違反する凍結済み条件: 成立条件 S4 の前半（patch の無い Y で patch つきの revision を pin すると触っていない差が上書きに入る）と、それを検証する AC6 の E3 の行。不変条件（N1〜N5）は破っていない: 取得は R1 の pin で `AlreadyInstalled`・`Pinned`、Warning は「pin の revision を使い他の install を使わない」、`Title` の load の記録は R1・D1・`ContentDirectory`・`VerifiedDigest` だった。
    - 一次証拠: `s43d-jc1` の `evidence/E3/1/play.json`（record と log）と `acquire-result.json`。X の `artifacts/bs2b/transport/<R1>/transport.json` が `Assets/SampleGame/OutGame/Title/TitleS42Token.uxml` を記録に持ち、Y の `Assets/SampleGame/OutGame/Title/` にその file が無い（Cleanup の後の Y で確かめた）。
    - 原因（確かめた。スパイクは要らない）: 固定 patch `PlayerOverlayEdits/ac01-title.patch` は `Title.uxml` を変えるだけでなく、新しい file `TitleS42Token.uxml`（と `.meta`）を足し、`Title.unity` の参照をその guid に替える。R1 の記録の `Title` の閉包にはその新しい file が入り、patch の無い Y には無い。計画（`ContentOverlayPlanner.Reason`）は記録の閉包の asset が手元に無い root を `SourceAbsent` にし、`Title` は base の版で載る。これは Framework の既存の契約（18 章「作り直せない root の理由」の `SourceAbsent`、`ContentOverlayPlannerTests` の `Plan_RecordAssetUnresolvedLocally_MakesTheRootSourceAbsent_EvenThoughUnityReturnsASmallerClosure`）どおりで、本書の code は関わらない。凍結した E3 の期待は、patch が新しい file を足す時のこの規則を見落としていた。
    - 修正先の分類: B 適応（検証の fixture の修正。§4 が S2 について「fixture の側の理由なら B の適応で patch の対象を替える」とした扱いと同じ性質で、計画の側の理由（同じ bytes なのに編集が出る）ではない）。製品の code・契約・責務配置・公開面・受け入れ条件の文言を変えない。Phase A は再開しない。
    - 直し方の要件: P1（X）と、E1・E2（Y）で当てる patch を、`Title` の閉包にある既存の file だけを変え、新しい file を足さず、新しい guid を参照しない物にする（例: `ac01-title.patch` の `Title.uxml` の hunk だけを `git apply --include` で当てる）。X と Y に同じ bytes を当てることは変えない（S2）。変えるのは §3 の `tools/s43d-base-selection.ps1`（と、必要なら dry-run の case の `ScenarioDriver.Tests.ps1`）だけで、新しい patch の file を repo に足さない（AC5 の範囲）。どの patch・hunk を当てたかを run の証拠に残す。§5 の case の列の「固定 patch `ac01-title.patch`」の読み替えとして §6 に B 適応の根拠と変更を書く。
    - 直した後に確かめること: 基盤の offline test（`ScenarioDriver` の dry-run を含む）と contract-audit。判定 C の E 系列で、E1 が `overlayRoots` 0（S2）、E2 と E3 が `Built` か `Reused`・`overlayRoots` 1 以上、R1 と R2 の digest が違うこと（表の他の行も全て）。E3 がまだ `UnbuildableOnly` か他の作り直せない理由になる時は、fixture で満たせないので owner に返す（§0 の停止規則）。
- 判定: GO にしない（§2.7 の NO-GO の条件「AC のどれかが満たされない」に当たる。AC6 の E3 の行）。J1 を B 適応として B へ戻す（2 巡目）。C' は起こさない。head が変わるので、上の AC6 の他の行・AC7・AC8・起点 filter・AC5・AC9 の合格は次の判定の証拠にしない。
- 判定 C への確認事項（次の判定 C へ。阻害しない）:
  1. E7 で合流を観測するには、依頼の後の読みから Play を押すまでの間に取得が終わらないことが要る。今回は読みで走っていたが Play の時点で終わっていた。§5 は合流を未観測でも revision の項目で合否を持つと決めているので、追加の検証は求めない。
  2. docs-audit の warning 2 件は本書と関係しない既知の状態。
- 後続スライスへ移送する findings: なし（`SourceAbsent` の扱いは 18 章に既にある Framework の契約で、本書の問いの外）。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由: Unity は走らせていない（判定必須の実行は実行担当が済ませた）。照合 script（`python -I check_s43d.py <run root の写し>`、合成 fixture は `gen_fixtures.py`）、全 EditMode の XML の集計（Python の `xml.etree`）、AC9 の `git grep`、X の `transport.json` と Y の file の有無の確かめ。
- テスト結果: 上の照合の結果のとおり。
- 判定必須のうち未実行: なし（実行担当が全て走らせた）。ただし J1 で head が変わるので、次の GO 候補 head で全て走らせ直す。
- 未確認事項: patch を減らした fixture で E3 が `Built` か `Reused` になること（次の判定 C の E 系列で確かめる）。
- 担当・モデル: 判定 C の判断担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。Phase A・B・差し戻しの B・発見 C・判定 C の実行担当の session ではないが、Phase B と同じ model なので独立性制約あり（owner 受容））。差し戻しの巡: B と C の間の 2 巡目（上限 4 巡）。

### 発見 C（3 回目、2026-12-02）

- 種別: 発見 C（差し戻しの B（2 巡目）の修正の後の head の再レビュー。GO 判定はしない。C' は起こさない）。引き継いだ commit `9fd9c88a`。HEAD が一致・clean、implementation head（`9cf79bd2`）が HEAD の祖先で、そこから HEAD までの差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致することを確かめて始めた。PR の timeline に 2026-12-02T01:34Z より後の新着は無い。
- 使用したevidence bundle の取得案内・状態: 未生成（発見 C は bundle を作らない）。固定した入力は commit の完全 diff（修正は `d834b1a5..9cf79bd2`。`tools/` の 2 file と本書）と下の機械検査。Artifact Storage は使っていない。
- 読んだ範囲: §0〜§8（§5.1 は読んでいない）。code は修正の差分の全体（`tools/s43d-base-selection.ps1`・`tools/Harness/tests/ScenarioDriver.Tests.ps1`）、固定 patch `ac01-title.patch` の全節、基盤の `Add-ScenarioCase` の `-Patches`・case の開始と復元（`Invoke-ScenarioCaseInternal`）・`Set-ScenarioFile`・`Reset-ScenarioFiles`（`Scenario.psm1`）、`Invoke-ScenarioCheckoutPatch`・`Restore-ScenarioCheckout`・`Test-ScenarioPathIgnored`・予約の検査（`ScenarioCheckout.psm1`）、Harness README の管理する file と `-Only` の規則。製品の code は前回の後に変わっていないので読み直していない（`git diff --name-only d834b1a5 9cf79bd2 -- unity` は空）。
- J1 の修正の照合（§7「判定 C（判断担当）」の「直し方の要件」）:
  - 当てる patch: S0 が X の固定 patch から `Title.uxml` の節だけを切り出す（`Get-TitleEditPatch`）。節が 1 つでない時と、節が `new file mode`／`deleted file mode` を持つ時は止まる。driver の関数を AST で取り出してそのまま実の固定 patch に当てた結果（scratchpad。tree は変えていない）、固定 patch の節の見出しは 4 つ（`Title.uxml`・`Title.unity`・`TitleS42Token.uxml`・`.meta`）で、切り出した物は `diff --git` が 1 つ、`new file`・`guid` の字は無く、この worktree に `git apply --check` で当たり、変わるのは `Title.uxml` の 1 file・1 行（`pulse-button` の `text`）。`Title.uxml` の guid（`.meta`）は `Title.unity` が今参照する guid と同じで、`Title` の閉包にある既存の file。要件の「既存の file だけを変え、新しい file を足さず、新しい guid を参照しない」を満たす。
  - X と Y に同じ bytes（S2）: S0 が同じ bytes を X と Y の `unity/UserSettings/OSMS43dTitleEdit.patch` に `Set-ScenarioFile` で書き、P1（X）・E1・E2（Y）はその同じ相対 path を `-Patches` に渡す。基盤は checkout の root からの path を `git apply --check` の後に `git apply` で当てる。満たす。
  - repo に新しい patch の file を足さない（AC5）: 書く先は `.gitignore` の `UserSettings/` に当たる ignore される file で（`git check-ignore` で確かめた。`Set-ScenarioFile` も ignore されない path を拒む）、case の後の復元（`git reset --hard`・`git clean -fd`。`-x` なし）は消さず、Cleanup の `Reset-ScenarioFiles`（X を足した）が書く前へ戻す。`git diff --stat cde54c45 9cf79bd2 -- unity/Assets/OneStarMaker` は空、修正が変えた file は §3 の責務マップの 2 file だけ。満たす。
  - 当てた物を run の証拠に残す: S0 の scenario の行 `step=title-edit`（元の patch の path と SHA-256、節の見出しの列、切り出した物の SHA-256 と置き場所、対象の file）、S0 の証拠 `title-edit.patch`、基盤の `case-start` の `patches` と `restore-before` の差分、`managed-file` の event の SHA-256。満たす。
  - §6 の読み替えの記録と、基盤の契約（driver に git の code を書かない。`drivers hold only cases and declared evidence` の走査）に沿うために `git apply --include` の例と違う形にした理由は §6 にある。J1 の要件は例を「例」としており、要件の各項は上のとおり満たすので、形の違いは凍結の範囲の B 適応と読んだ。
  - 直した後に確かめることのうち、この段で確かめられる物: 基盤の offline test（`ScenarioDriver` の S4-3d の dry-run の case を含む）と contract-audit は下の結果のとおり通った。E1 の `overlayRoots` 0、E2・E3 の `Built` か `Reused`・`overlayRoots` 1 以上、R1 と R2 の digest の違いは判定 C の E 系列で確かめる（発見 C は Unity を走らせない）。
- 構造適合: 修正は driver の S4-3d に固有の物（case の列・管理する file・証拠）の中に収まり、基盤の公開の関数（`Set-ScenarioFile`・`-Patches`・`Reset-ScenarioFiles`・`Save-ScenarioArtifact` 系）だけを使う。driver に git・process の起動・削除の code は増えていない（AC8 の走査が通る）。§3 の driver の行の「担う物」を超えない。製品の code・契約・責務配置・公開面は変わっていない。
- 現在の問いを阻害する findings: なし。
- 判定 C への確認事項（阻害しない）:
  1. `-DryRun` では S0 が管理する file を書かないので、P1・E1・E2 は patch を当てない。修正の前の dry-run の case は patch の適用と復元を通していたが、今は通さない（§4 の (6) は実装の順の記述で、AC8 は offline test が通ることで満たす）。実の run で patch が当たったことは、E 系列の証拠（P1・E1・E2 の `case-start` の `patches` が `unity/UserSettings/OSMS43dTitleEdit.patch`、`restore-before` の差分が `Title.uxml` の 1 file、S0 の `title-edit` の行の `sha256` が証拠 `title-edit.patch` と `managed-file` の event の SHA-256 と一致）で読める。
  2. 管理する file は run の寿命で `-Only` の続きをまたいで残り、Cleanup が戻す。Cleanup の後に P1・E1・E2 を `-Only` で続けると patch の file が無く、基盤の `patch` の失敗として記録される（成功にはならない）。
  3. docs-audit の warning 2 件（`DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md` の §7・§8 が両方埋まっている）は本書と関係しない既知の状態。
- 後続スライスへ移送する findings: なし。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由:
  - Unity: 走らせていない。理由: 修正は `tools/` の 2 file だけで、製品の code と Unity の test は前回の発見 C・判定 C の後に変わっていない。E 系列は判定必須で、判定 C の実行担当が GO 候補 head で走らせる。
  - pwsh: `tools/Harness/tests/` の `ScenarioDriver.Tests.ps1`・`Scenario.Tests.ps1`・`ScenarioUnity.Tests.ps1`、`pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`。
  - 切り出しの確かめ: driver の `Get-TitleEditPatch` を AST で取り出して実の固定 patch に当て、出力を `git apply --check --stat` にかけた（scratchpad。repo の tree と Unity に触れていない）。
  - 機械検査（`git diff`・`git grep`・`git check-ignore`）: AC5（修正が変えた file、`unity/` と Framework の差分）、管理する file の path が ignore されること、`Title.uxml` の guid の参照。
- テスト結果:
  - pwsh: ScenarioDriver 19 executed 0 failed（`[s43d]` の S0〜Cleanup の行と `PASS S4-3d the base selection scenario dry-run …`）、Scenario 25 executed 0 failed、ScenarioUnity 29 executed 0 failed。contract-audit は exit 0（違反なし）。docs-audit は errors 0・warnings 2（上の確認事項 3）。
  - 切り出し: 節 1 つ、`Title.uxml` の 1 file・1 insertion・1 deletion、`git apply --check` が通った。
  - 機械検査: 違反なし（上のとおり）。
- 判定必須のうち未実行: 全て（起点 filter の全件、全 EditMode 回帰（AC7）、基盤の offline test の判定の run（AC8）、E 系列（AC6））。GO 候補 head は implementation head 欄の commit。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし。
- 未確認事項: 検証用の checkout X・Y（`core.autocrlf` の下）で切り出した節が当たること（同じ bytes の節を含む固定 patch の全体が前回の `s43d-jc1` の P1・E1・E2 で当たっているが、この head では未実行）。E3 が `Built` か `Reused` になること（判定 C の E 系列）。
- 担当・モデル: 発見 C の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。Phase A・B・差し戻しの B・これまでの発見 C・判定 C の session ではないが、Phase B と同じ model なので独立性制約あり（owner 受容））。差し戻しの巡: B と C の間の 2 巡目の再レビュー（上限 4 巡）。

### 判定 C（実行担当、2 回目、2026-12-02）

- 種別: 判定 C の実行担当（凍結済みのコマンドを走らせ、生の結果と所在だけを書く。照合・合否・判定はしない。判断担当は別の session）。引き継いだ commit `20e25b3b`。HEAD が一致・clean、implementation head（`9cf79bd2`）が HEAD の祖先で、そこから HEAD までの差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致することを確かめて始めた。PR の timeline に 2026-12-02T01:34Z より後の新着は無い。`git lfs checkout` の後、Git LFS の file は 161 件とも実体。開始時に Unity の process は無かった。
- 対象: GO 候補 head `9cf79bd26b752d016953a55f4f325e4d11d01ce2`（implementation head 欄）。Unity のテストは引き継いだ commit の tree（head からの差分は本書だけ）、E 系列は `-Commit` に head を渡し、走った後の X・Y の HEAD は `9cf79bd2`。
- 結果の所在: 全てこの実行の worktree（`osm-s43d`）の `TestResults/` の下（git 管理外）。evidence bundle は未生成（Artifact Storage は使っていない）。前回（`d834b1a5`）の結果の `TestResults/c05cffd9-…/`・`TestResults/s43d-judgment-c/`・`TestResults/scenario/s43d/s43d-jc1/` も残っているが、今回の結果ではない。
  - 全 EditMode 回帰: `TestResults/60e8bb0e-a752-4700-9075-6723e4dd2f32/`（`results.xml`・`unity.log`・`step.json`）。起動の標準出力と PID は `TestResults/s43d-judgment-c2/full-editmode-20261202T060718Z.*`。
  - 基盤の offline test と機械検査: `TestResults/s43d-judgment-c2/offline-20261202T060728/`（各 test の標準出力と `-ResultPath` の JSON、`exits.txt`、`contract-audit.txt`、`docs-audit.txt`、AC5 の `git diff --stat` 2 つ、`head.txt`）。
  - E 系列: run の root `TestResults/scenario/s43d/s43d-jc2/`（`driver.jsonl`・`base/`・`evidence/`・`managed/`・`scenario-run.json`、下の外から止めた note 2 つの写し）。driver の標準出力は `TestResults/s43d-judgment-c2/e-series-s43d-jc2.out.txt`（標準エラーは空）、PID は `e-series-s43d-jc2.pid.txt`。外から止めた note の原本は `TestResults/s43d-judgment-c2/P1-batch-terminate-note.txt`・`P2-batch-terminate-note.txt`。
- 実行したコマンドと生の結果:
  - 全 EditMode 回帰（AC7）: `pwsh -NoProfile -File tools/run-tests.ps1`（filter なし、`-nographics`、6000.6.9f1、sandbox 外、`Start-Process` で切り離し）。ライセンスは `LicenseClient-void` に接続した。step: `status=failed`・`exitCode=1`、`failure` は「Inconclusive のテストがあります」と「Unity process が正常終了しませんでした: 2」の 2 行、`compileErrors` は空、process は 06:07:19Z〜06:34:45Z で終了コード 2。XML の root `Passed`、total 3045、passed 2985、failed 0、inconclusive 25、skipped 35（leaf も同じ数）。Inconclusive の 25 件は全て `SampleGame.Tests.Rendering.Vfx` の下。`unity.log` に `error CS` は 0 件。runner の pwsh と Unity は外から止めずに終わり、終了の後に Unity の process は残っていない。
  - 起点 filter の全件: 別の process では走らせていない（前回の実行担当と同じく、同じ platform・graphics の条件の全 EditMode に含まれるので 1 回にまとめた）。上の XML の中の 9 class の leaf は 317 件で全て `Passed`（`ContentAcquisitionTests` 64、`ContentAcquireLauncherTests` 49、`ContentAcquireOutcomesTests` 5、`ContentAcquireRequestsTests` 43、`ContentBaseSelectionTests` 8、`ContentPinFileTests` 20、`PlayEntryAcquisitionTransactionTests` 53、`PlayEntryCandidatesTests` 26、`PlayEntryDecisionTests` 49。完全名の前方一致で数えた）。
  - 基盤の offline test（AC8）: `pwsh -NoProfile -File tools/Harness/Tests/<名前>.Tests.ps1 -ResultPath <JSON>`。`Scenario` 25 executed 0 failed、`ScenarioDriver` 19 executed 0 failed、`ScenarioUnity` 29 executed 0 failed（3 つとも exit 0）。`ScenarioDriver` の出力に `[s43d]` の行が 11 行ある。
  - 機械検査: `pwsh -NoProfile -File tools/contract-audit.ps1` は exit 0（errors 0・warnings 0、検査 1 の差分 10 file、基点 `cde54c4`）。`pwsh -NoProfile -File tools/docs-audit.ps1` は exit 0、errors 0、warnings 2（`DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md` の §7・§8）。`git diff --stat cde54c45 9cf79bd2 -- unity/Assets/OneStarMaker` の出力は空、全体は 17 files changed。
  - E 系列（AC6）: `pwsh -NoProfile -File tools/s43d-base-selection.ps1 -RunId s43d-jc2 -Commit 9cf79bd26b752d016953a55f4f325e4d11d01ce2`（sandbox 外、`Start-Process` で切り離し、06:35:21Z 起動、`-Only` の続きなし）。driver は `[s43d] done` を出して 07:21Z までに終わった。`driver.jsonl` は 312 行で、`case-end` は S0・P1・P2・E1〜E7・Cleanup の 11 件とも attempt 1・`base` `ok`・`failure` 空。`process-exit` は 12 件（Editor 8、batch 2（P1・P2）、command 1、helper 1）で、記録の上では全て終了コード 0・`forced` 偽。`quarantine` の行は無い。P1・E1・E2 の `case-start` の `patches` は `unity/UserSettings/OSMS43dTitleEdit.patch`、S0 に `step=title-edit` の行がある。`evidence/` は 10 case の directory に 179 file。走った後の X・Y は `git status --short` が空、HEAD は `9cf79bd2`。Unity の process は残っていない。
  - **P1・P2 の batch の Unity を外から止めた**（Harness README の終了 stall の停止規則の手順。原因は調べていない）: どちらも log に `[SampleGameContentBatch] published …` があり、X の `artifacts/bs2b/batch/last-result.json` が書かれた後、log が終了の行（`MemoryLeaks`・`StackAllocator`）で止まり、thread 1 つで CPU 時間だけが増えていた。P1 は PID 6880（log の最後の書き込み 06:37:20Z、06:55:36Z に止めた）、P2 は PID 23928（同 06:56:34Z、07:05:26Z に止めた）。止める前に、command line が X の project とその case の `batch-1.log` を指すこと、作成時刻が run の開始より後であること、親が run の driver の pwsh（PID 7252）であることを CIM で確かめ、`Invoke-CimMethod Terminate` で止めた（ReturnValue 0）。README のとおり、`driver.jsonl` の P1・P2 の `process-exit` の終了コード 0・`forced` 偽は、外から止めた終了を区別していない。値は上の note 2 つにある。E 系列の Editor・command・helper は外から止めていない。
- 照合・判定: していない（判断担当が §5 の照合 script の方式と全 EditMode 回帰の判定の手順で行う）。E1（S2）・E3 の上書きの値も読んでいない。
- 担当・モデル: 判定 C の実行担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。Phase A・B・差し戻しの B・発見 C・これまでの判定 C の session ではないが、Phase B と同じ model なので独立性制約あり（owner 受容））。

### 判定 C（判断担当、2 回目、2026-12-02）

- 種別: 判定 C の判断担当（実行担当と別の session）。引き継いだ commit `c842b6c8`。HEAD が一致・clean、implementation head（`9cf79bd2`）が HEAD の祖先で、そこから HEAD までの差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致することを確かめて始めた。PR の timeline に 2026-12-02T01:34Z より後の新着は無い。
- 使用したevidence bundle の取得案内・状態: 未生成。照合の入力は実行の worktree の `TestResults/` の下の生の結果（§7「判定 C（実行担当、2 回目）」の所在）で、E 系列は run の root の `evidence/` を scratchpad に写し（179 file、全 file の SHA-256 が元と一致）、写しに script を当てた。Artifact Storage は使っていない。bundle は次の担当が同じ head から作る（§0 の引継ぎ票）。
- 照合 script（§5 の「判定 C の offline 実行」）: 前回の判断担当の `check_s43d.py`・`gen_fixtures.py`（`TestResults/s43d-judgment-c/judge-20261202/`。`SHA256SUMS` で改変の無いことを確かめた）を読み、§5 の表の各行と期待の導出（R1・D1・R2・D2 は `evidence/P1|P2/1/last-result.json` の `identity` と `manifestSha256` だけ、欄が無い・読めない行は不合格、cache は全 file の相対 path と SHA-256 の集合、E5 (b) だけ `control/transaction.lock` を除く）が対応することを確かめてから写して使った。Python、network・資格情報なし。置き場所は `TestResults/s43d-judgment-c2/judge-20261202-2/`（git 管理外、`SHA256SUMS` つき）。
  - 適応 1 つ（根拠つき）: E1 の取得の行の「記録の file の entry が R1/D1/`Pinned`」を、前回の script は「contentSet が spring-full の entry がちょうど 1 件」と読んでいて、実の run で不合格になった。Y の記録の file に前回の run（`s43d-jc1`）の 3 つの cache root の entry が S0 の前から残っていた（S0 の証拠 `S0-selection-before.json`）。記録は (cache root, contentSet, target) を key にする（`ContentBaseSelection.Read`、`ContentBaseSelection.cs:68-93`）ので、表の「記録の file の entry」はこの取得の cache root（`acquire-result.json` の `cacheRoot`）の entry と読み、照合をその key に直し、他の cache root の entry が取得の前後で変わらないことを足した。表の期待・合否の規則は変えていない。
  - 合成 fixture（§5 の表から作り、実の run から作らない）を適応の後に作り直して先に通した: 合格の写しは全行合格。凍結した不合格例（E5 (b) の試行に `Target` の段の物がある）は E5 (b) が不合格。前回の不合格の写し 3 つ（E1 の上書きが `Built`、E7 の `title` の欄が無い、E6 (b) の 1 回目の Play が R1 で入る）と、足した 3 つ（J1 の形の E3 が `UnbuildableOnly`・root 0、R1 と R2 の digest が同じ、この cache root の entry が R2 で他の cache root の entry が R1）も、それぞれの行が不合格。
- 照合の結果（GO 候補 head `9cf79bd2`）:
  - AC6（E 系列 `s43d-jc2`）: 期待の R1 `20261202T063646327Z-…`（D1 `3b1ee365…`）、R2 `20261202T065600043Z-…`（D2 `6e995ba9…`）で、R1 と R2、D1 と D2 はそれぞれ違う。16 行（期待の導出と E1〜E7 の 15 行）が全て合格。E1（S2）は `NotRequired`・`overlayRoots` 0・`buildSeconds` `not-run`・`identity` 空・`Title` が R1・D1・`ContentDirectory`・`VerifiedDigest`。E2 は `Built`・`overlayRoots` 1・`identity` 空でない。**E3 は `Built`・`overlayRoots` 1・`unbuildable` 空**（Warning は「pin の revision を使い他の install を使わない」）。E4 は `NotRequired`・root 0。E5 (a)〜(d)、E6 (a)(b) は表のとおり。E7 は R1・D1・`Pinned`・`Request`・`bytesOrigin` `samplegame-lan`（取得元の場所の file が LAN の URL、LAN の server の要求の記録が R1 の path に 200）、`EnteredPlay` R1、`Title` R1・D1、依頼の file は 2 つの名前とも無い。依頼の後の読みは `running` で、record の取得の欄の始まり方が `Joined` なので、今回は合流を観測した。
  - J1 の「直した後に確かめること」: E1 の `overlayRoots` 0（S2）、E2・E3 の `Built`・`overlayRoots` 1 以上、R1 と R2 の digest の違い、表の他の行の全ての合格を確かめた。当てた編集は run の証拠で読める: S0 の `title-edit` の行（元の patch の節の見出し 4 つ、切り出した物の SHA-256 `46352837…`）が S0 の証拠 `title-edit.patch` の SHA-256 と、X・Y の `managed-file` の event の `writtenSha256` の 2 つと一致する。P1（X）・E1・E2（Y）の `case-start` の `patches` が `unity/UserSettings/OSMS43dTitleEdit.patch`、E3・E4 は空。E1 の `restore-before.work.diff` は `Title.uxml` の 1 file・1 行（`pulse-button` の `text`）。復元の行は各 case で `gitStatusSame`・`headSame`・`indexClean` が真。
  - P1・P2 の batch を外から止めたこと（§7「判定 C（実行担当、2 回目）」）の読み: Harness README の「強制終了した取得は成功証拠にしない」は、止めた process の終了を自然終了や成功の証拠にしない規則である。§5 の AC6 の判定は batch の終了コードを使わず、P1・P2 の結果 file の写しと E 系列の観測で行う。止める前に log に `published` の行と結果 file があり（note）、R1・R2 の bytes は E1・E2 の取得と E7 の LAN の取得で manifest の digest D1・D2 と照合され、`Title` の load が `VerifiedDigest` だった。S4-3c の判定 C も publish の後の同じ終了 stall を同じ読みで扱った（基盤の記録の区別は program §10 の U11 (ae)）。合否に数えない。
  - AC7（全 EditMode 回帰、`60e8bb0e-…` の 1 回目の XML）: root `Passed`、total 3045、passed 2985、failed 0、inconclusive 25、skipped 35。Inconclusive の 25 件は全て `SampleGame.Tests.Rendering.Vfx`（§5 の既知の受容 (2)）。step の `failed`・終了コード 2 は既知の受容 (2) の形で、`compileErrors` は空、`unity.log` に `error CS` は無い。Unity は外から止めずに終わった。§5 の判定の手順で合格。
  - 起点 filter の全件: 同じ XML の中の 9 class の leaf 317 件が全て `Passed`（`ContentAcquisitionTests` 64、`ContentAcquireLauncherTests` 49、`ContentAcquireOutcomesTests` 5、`ContentAcquireRequestsTests` 43、`ContentBaseSelectionTests` 8、`ContentPinFileTests` 20、`PlayEntryAcquisitionTransactionTests` 53、`PlayEntryCandidatesTests` 26、`PlayEntryDecisionTests` 49）。C1 の case（`PathThatIsADirectory_IsUnreadable_NotNoPin`・`MissingParentDirectory_IsNoPin_WithoutAReason`）と既存の `MissingFile_IsNoPin_WithoutAReason`・`LockedFile_IsUnreadable_WithoutThrowing`、`Row7_PinLine_ReachesTheRejectionReason` を含む。AC1〜AC4・AC10・AC11 の単体の case はこの集合にあり全て通った。
  - AC8: `-ResultPath` の JSON で `Scenario` 25・`ScenarioDriver` 19・`ScenarioUnity` 29 が registered・selected・executed とも同数で failed 0、3 つとも exit 0。`ScenarioDriver` の出力に `[s43d]` の行が 11 行ある。合格。
  - AC5: `git diff --stat cde54c45 9cf79bd2 -- unity/Assets/OneStarMaker` が空。Phase B の範囲（`0eea63f1..9cf79bd2`）が変えた file は本書の外に 15 file で、§3 の責務マップの file と新しい file の `.meta` だけ。`PlayerOverlay*.cs`・`PlayerCompatibility.cs`・`PlayablePlayerLocator.cs`・`PlayEntryOverlay.cs` に差分は無い。`ContentPinFile.cs` に `File.Write`・`File.Replace`・`File.Move` は無い。D-14 の移動の一致は発見 C（1 回目）の記録のとおりで、その後 `ContentAcquireContract.cs` は C1 の修正でも変わっていない。合格。
  - AC9: `9cf79bd2` の `git grep`（test を除く）は `ContentAcquireLauncher.cs:444`（`TakeSnapshot`）・`:788`（`DefaultPorts`）・`ContentPinFile.cs:132`（読み口）の 3 か所で、許す一覧の外は無い（S4-3d-2 は未 merge）。合格。
  - 機械検査: contract-audit は exit 0（違反なし、検査 1 の差分 10 file）、docs-audit は errors 0・warnings 2（既知の 2 件。本書と関係しない）。
  - 動作確認: `対象なし`（§6）で、判定 C のゲートに当たる `未実施` は無い。高コスト証拠: なし（§5）。
- 現在の問いを阻害する findings: なし。J1 は解消した（上の E3）。
- 判定: **GO**（§2.7。N1〜N5（N1a・N3a を含む）と S1〜S4 を AC1〜AC11 が全て満たす。高コスト証拠を分類していないので、この head の C' が最終 C'）。
- 判定 C への確認事項の処理: 発見 C（3 回目）の 1（dry-run は patch を当てない。実の run の証拠で当たったことを読む）は上の J1 の確かめで読んだ。2（Cleanup の後の `-Only`）は今回の run が `-Only` を使っていないので当たらない。3（docs-audit の warning）は既知。
- 後続スライスへ移送する findings: なし。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由: Unity は走らせていない（判定必須の実行は実行担当が済ませた）。照合 script（`python -I check_s43d.py <run root の写し> real.verdict.json`、合成 fixture は `python -I gen_fixtures.py fixtures`）、全 EditMode の XML の集計（Python の `xml.etree`）、AC5・AC9 の `git diff`・`git grep`、`driver.jsonl` と `base/` の patch の当たり方の読み、offline test の JSON と audit の出力の読み。
- テスト結果: 上の照合の結果のとおり。
- 判定必須のうち未実行: なし。
- 未確認事項: なし（判定に要る物は全て読んだ）。
- 担当・モデル: 判定 C の判断担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。Phase A・B・差し戻しの B・発見 C・これまでの判定 C の session ではないが、Phase B と同じ model なので独立性制約あり（owner 受容））。差し戻しの巡: B と C の間の 2 巡目の判定（上限 4 巡）。

### 発見 C（4 回目、2026-12-02）

- 種別: 発見 C（差し戻しの B（3 巡目）の修正の後の head の再レビュー。GO 判定はしない。C' は起こさない）。引き継いだ commit `e291fda7`。HEAD が一致・clean、implementation head（`c94bd209`）が HEAD の祖先で、そこから HEAD までの差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致することを確かめて始めた。PR の timeline（会話・review・inline）に 2026-12-02T08:27Z（O2）より後の新着は無い。
- 使用したevidence bundle の取得案内・状態: 未生成（発見 C は bundle を作らない）。固定した入力は commit の完全 diff（修正は `9cf79bd2..c94bd209`。`ContentPinFile.cs`・`ContentPinFileTests.cs` と本書）と下の機械検査。Artifact Storage は使っていない。
- 読んだ範囲: §0、§2.7、§6「差し戻しの B（3 巡目）」、§7 の前回の発見 C、§8（P1）、PR の O2 の原文。code は修正の差分の全体、`ContentPinFile.cs` の `Document`・`Read`・`Parse`、test の `Read`・`AssertUnreadable`・`AssertNoPin`、製品の呼び手 2 か所（`ContentAcquireLauncher`・`PlayEntryInterceptor` の `ContentPinFile.Read`）、E 系列の driver が書く pin の file（`New-PinJson`・`{"version":1,"pins":[]}`・`$brokenPin`）。
- O2 の直し方の要件の照合:
  - (1) 版 1 で `pins` の key が無い・`null`・配列でない文書: `Parse` は版の検査の後に `PinsArrayProblem` を呼び、最上位に `pins` の key が無ければ `it has no "pins" array`、値が `[` で始まらなければ `"pins" is not an array` を返し、`Unreadable` が path を入れた理由にする。`document.pins ?? Array.Empty` の代わりは除かれ、走査を通っても `JsonUtility` が配列を作らなければ読めない pin。満たす。
  - (2) `"pins": []`: 走査は値の先頭の `[` だけを見るので、空白つき・key の順の違い・他の key の後でも pin なしのまま。既存の `EmptyPins_IsNoPin` と新しい 3 case。満たす。
  - (3) 最上位の `pins` の配列の別の確認: 本文の字面を最上位の 1 段だけ走査する（入れ子の object・配列・文字列は括弧の深さと文字列の読み飛ばしで越える）。使うのは `System.Text`・`System.Globalization` だけで、asmdef・package の差分は無い（`git diff --stat 9cf79bd2 c94bd209 -- '*.asmdef' '*.meta' unity/Packages` は空）。満たす。走査の添字は全て長さで守られ、`Parse` の外へ例外を漏らす経路は読んだ範囲に無い（`Parse` は `ArgumentException` しか捕まえないので、ここを確かめた）。
  - (4) test: key が無い・`null`・object（空・entry 1 件）・文字列・数・真偽値・空配列の case がある。大小文字違い・書き違い・入れ子だけ・文字列の中だけ・2 つ、P1 の例、理由の文の case も足された。期待は `AssertUnreadable`（理由に path と `cannot be read`、`RequirePin` が投げる）。満たす。
  - (5) 変えた file は 2 つだけ。足した関数は全て `private`、`Unreadable` の文の形・pin の file の path・`Read` の分け方・`ContentPinRead` の面は変わっていない。満たす。最上位の `pins` が 2 つある file と、`JsonUtility` が読むが走査が読めない非標準の字面（例: 注釈）も読めない pin になった。どちらも読めない側への変化で、D-3 の「壊れた file は head に切り替えない」と同じ向き。E 系列の driver が書く file（`ConvertTo-Json` の `pins` の配列・`{"version":1,"pins":[]}`・`{ not json`）は走査を通るか、前と同じ所（`JsonUtility`）で落ちる。
  - §8 の P1 との関係: key の書き違い・配列でない `pins` は読めない pin になり（`PinsKeyInOtherCase`・`PinsKeyMisspelled`・`MisspelledPinsKey_WithAnEntryForTheDeclaration_IsUnreadable_NotNoPin`）、P1 のこの部分は閉じた。未知の key の扱いは決めていないという §6 の記録のとおり。
- 構造適合: 足した物は §3 の `ContentPinFile` の「Policy（形・版・重複・値の検査）」の 1 段で、変更理由・依存・寿命（状態なし）・テストの境界（`ContentPinFileTests`）が同じ。行数は 145 → 254（75%）で 50% の警報に当たるが、§6 の分けない理由（同じ責務の 1 段で O2 の要件 (5) が file を限る）を採る。`#nullable enable` は両 file の先頭にあり、`record`・`UnityEditor`・偽 null に当たる物は無い。
- 現在の問いを阻害する findings: なし。
- 判定 C への確認事項（阻害しない）:
  1. 走査は key の escape（`\uXXXX` など）を戻してから `pins` と比べる。`JsonUtility` が key の escape を戻さないなら、`"pins":[…]` の file で走査は通り、`JsonUtility` は `pins` を初期値の空配列のままにして pin なしと読みうる。人が書く file では起きにくく、O2 の要件の外の字面なので阻害にしない。判定 C で調べる必要は無い（記録だけ）。
  2. 起点 filter は差し戻しの B が `c94bd209` と同じ tree で走らせた（334 Passed）。この発見 C は走らせていない。判定 C は新しい head で判定必須を全て走らせる（§0 の票）。
- 後続スライスへ移送する findings:
  - C4-1（`pins` の要素が object でない）: 版 1 で `"pins":[1]`・`["rev-1"]` のように配列の要素が object でない file を `JsonUtility` がどう読むか（要素を作らず pin なしになるか、既定値の entry を作って `has no contentSet or target` で読めない pin になるか）は確かめていない。修正の前からある経路で、O2 の要件（key が無い・`null`・配列でない）の外。D-3 の読めない場合は「entry の値が検査に落ちる」で、要素が entry にならない場合を書いていないので、凍結の条件・常時契約への違反の根拠を示せない。移送先: S5（§8 の P1 が残した「未知の key を読めない pin にするか」と同じ、pin の file の形の検査の行）。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由:
  - Unity: 走らせていない。理由: 修正の差分は 2 file で、差し戻しの B が起点 filter を同じ tree で走らせている。判定必須は判定 C の実行担当が GO 候補 head で走らせる。
  - `pwsh tools/contract-audit.ps1`。
  - 機械検査（`git diff --stat`・`git grep`）: 修正が変えた file、asmdef・`.meta`・package の差分、`ContentPinFile.Read`・`Parse` の呼び手、E 系列の driver の pin の書き方。
- テスト結果: contract-audit は errors 0・warnings 0（checks 1〜9）。機械検査は違反なし（上のとおり）。
- 判定必須のうち未実行: 全て（起点 filter の全件、全 EditMode 回帰（AC7）、基盤の offline test（AC8）、E 系列（AC6））。GO 候補 head は implementation head 欄の commit。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし。
- 未確認事項: `JsonUtility` の key の escape と object でない要素の扱い（上の確認事項 1・C4-1）。新しい head での Unity の結果（判定 C）。
- 担当・モデル: 発見 C の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。Phase A・B・差し戻しの B・これまでの発見 C・判定 C・C' の session ではないが、Phase B と同じ model なので独立性制約あり（owner 受容））。差し戻しの巡: B と C の間の 3 巡目の再レビュー（上限 4 巡）。cursor-agent と Codex は使っていない。

### 発見 C（5 回目、2026-12-02）

- 種別: 発見 C（差し戻しの B（4 巡目）の修正の後の head の再レビュー。GO 判定はしない。C' は起こさない）。引き継いだ commit `dc274c19`。HEAD が一致・clean、implementation head（`3d969abb`）が HEAD の祖先で、そこから HEAD までの差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致することを確かめて始めた。PR の timeline（会話・review・inline）に 2026-12-02T13:10:59Z（O3 の意向の追記）より後の新着は無い。
- 使用したevidence bundle の取得案内・状態: 未生成（発見 C は bundle を作らない）。固定した入力は commit の完全 diff（修正は `c94bd209..3d969abb`。`ContentPinFile.cs`・`ContentPinFileTests.cs` と本書）と下の機械検査。Artifact Storage は使っていない。
- 読んだ範囲: §0、§2.3・§2.4・§2.7、§3〜§5、§6「差し戻しの B（3 巡目）」「差し戻しの B（4 巡目）」、§7 の発見 C（4 回目）、PR の O3 の原文（修正差分レビューと意向の追記）。code は修正の差分の全体と `ContentPinFile.Read`、test の追加と変更の行、E 系列の driver が書く pin の file（`New-PinJson`・`Set-Pin`・`{"version":1,"pins":[]}`・`$brokenPin`）と基盤の `Set-ScenarioFile` の書き方（BOM なしの UTF-8）。
- O3 の直し方の要件の照合:
  - (1) 独自の字句走査の削除: `PinsArrayProblem`・`SkipSpace`・`ReadString`・`SkipValue` は file に無い（grep）。`StringBuilder`・`System.Globalization` の使用も消え、残る `using System.Text` は `Read` の `UTF8Encoding`・`DecoderFallbackException` が使う。満たす。
  - (2) `JsonDocument` 1 つの解釈: `Parse` は `JsonDocument.Parse(json)`（既定の options）を 1 回だけ呼び、`JsonUtility` の `Document`・`Entry` の型と `using UnityEngine` は消えた（file の `JsonUtility` は doc の 2 行の説明だけ）。asmdef・`.meta`・`unity/Packages` に差分は無く（`git diff --stat c94bd209 3d969abb` は 2 file と本書、`cde54c45..3d969abb` の `unity/Assets/OneStarMaker`・`*.asmdef`・`unity/Packages` は空）、batch の compile が通った（下の XML）。満たす。
  - (3) 契約: 最上位が object でなければ `it is not a JSON object`。`version` は同名の property がちょうど 1 つで `Number` かつ `TryGetInt32` が 1。`pins` は `NameEquals`（大文字小文字を区別、escape を戻した名前）で数えてちょうど 1 つで `Array`。無い・2 つ・`null` を含む配列でない値は理由に `(write "pins": [] for no pins)` を添えた読めない pin、`"pins": []` だけは pin なし。要素が `Object` でなければ `pins[i] is not an object`、4 つの値が文字列でなければ `pins[i].<name> is not a string`。entry の key が無い時の空の値・`has no contentSet or target`・`ContentPin` の検査・重複の拒否は前のまま。最上位と entry の未知の key は無視する。満たす。§6 が記録した狭め（`version` が 2 つ・entry の同じ key が 2 つを読めない pin にする）は読めない側への変化で、D-3 の「壊れた file は head に切り替えない」と同じ向きであり、凍結の条件・常時契約に反しない。`Parse` の外へ例外が漏れる経路は読んだ範囲に無い（`JsonDocument.Parse` は不正な字面と深すぎる入れ子を `JsonException` にし、`GetString` は `String` を確かめた後だけ呼ぶ。`ContentPin` の `ArgumentException` は捕まえる）。`Read` は BOM を落として読むので、本文の先頭の BOM が `JsonDocument` に届く経路も無い。
  - (4) malformed な JSON の代表例: 末尾のカンマ 2・閉じ括弧の種類の違い 2・root の後の文字と 2 つ目の root・block と line の comment・閉じない・single quote・空白だけ・root が配列・root が `null`（`MalformedJson_IsUnreadable`。正しい entry を持たせた上で読めない）。空の本文は既存の `EmptyText` が持つ。満たす。
  - (5) 3 巡目までの case: test の差分で消えた行は注釈の 1 行だけで、既存の `TestCase` と期待は変わっていない。E 系列の driver が書く 3 種（`ConvertTo-Json -Depth 4` の CRLF と字下げの pin、`{"version":1,"pins":[]}`、`{ not json`）は `FileAsTheScenarioDriverWritesIt_IsThePin`・`EmptyPins_IsNoPin`・`BrokenJson` が同じ期待で持つ。満たす。
  - (6) 変えた file は 2 つだけで、足した補助は `Single`・`EntryString`（`JsonElement` の property を数えて取り出すだけ）で汎用の parser ではない。§6 の 3 巡目の節に「O3 の後の状態」の行がある。満たす。
  - 前回の記録との関係: 発見 C（4 回目）の確認事項 1（走査と `JsonUtility` の key の escape の食い違い）は、解釈が 1 つになって起きなくなった（`EscapedPinsKey_IsReadAsPins`）。後続へ移送した C4-1（`pins` の要素が object でない）は、票の (3) がこのスライスで扱うと決め、`ElementNumber`・`ElementString`・`ElementNull`・`ElementArray`・`ElementNumberAfterAValidEntry` が読めない pin と答えるので閉じた。S5 への移送を取り下げるかの採否は owner（§0 の停止規則）。
- 構造適合: 変えた物は §3 の `ContentPinFile` の「Policy（形・版・重複・値の検査）」の中で、変更理由・寿命（状態なし）・テストの境界（`ContentPinFileTests`）は同じ。依存は `JsonUtility` から BCL の `System.Text.Json` に替わり、§3 の凍結の欄は書き換えず §6 に記録がある。行数は 254 → 191（base からは 145 → 191、32% で 50% の警報に当たらない）。`#nullable enable` は両 file の先頭にあり、`record`・`UnityEditor`・偽 null に当たる物は無い。半年後の担当は class と `Parse` の doc から、1 つの解釈だけで読む理由と読めない場合の列を復元できる。
- 現在の問いを阻害する findings: なし。
- 判定 C への確認事項（阻害しない）: 起点 filter は差し戻しの B が走らせた（下）。この発見 C は Unity を起動していない。判定 C は新しい head で §5 の判定必須を全て走らせる（§0 の票）。
- 後続スライスへ移送する findings: なし（C4-1 は上のとおりこのスライスで閉じた）。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由:
  - Unity: 走らせていない。理由: 修正の差分は 2 file で、差し戻しの B が起点 filter を走らせた XML（`TestResults/31809379-2bb8-4adb-b7c3-57ab047fb8a0/results.xml`、git 管理外）を自分で開いて確かめた: root `Passed`、total 365、passed 365、failed 0、`ContentPinFileTests` の 68 case が全て `Passed`（`TrailingCommaInTheObject`・`ElementNumberAfterAValidEntry`・`FileAsTheScenarioDriverWritesIt_IsThePin`・`EscapedPinsKey_IsReadAsPins`・`EmptyText`・`BrokenJson` を名前で見た）。run の終わり（13:24:02Z）は `3d969abb` の commit（13:24:58Z）の直前で、§6 の「同じ tree」の記録と矛盾しない（XML から tree は確かめられない）。
  - `pwsh tools/contract-audit.ps1`。
  - 機械検査（`git diff --stat`・grep）: 修正が変えた file、asmdef・`.meta`・package の差分、消した補助と `JsonUtility` の残り、E 系列の driver の pin の書き方。
- テスト結果: contract-audit は errors 0・warnings 0（checks 1〜9）。機械検査は違反なし（上のとおり）。
- 判定必須のうち未実行: 全て（起点 filter の全件、全 EditMode 回帰（AC7）、基盤の offline test（AC8）、E 系列（AC6））。GO 候補 head は implementation head 欄の commit。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし。
- 未確認事項: 新しい head での Unity の結果（判定 C）。
- 担当・モデル: 発見 C の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。Phase A・B・差し戻しの B・これまでの発見 C・判定 C・C' の session ではないが、Phase B と同じ model なので独立性制約あり（owner 受容））。差し戻しの巡: B と C の間の 4 巡目の再レビュー（上限 4 巡）。cursor-agent と Codex は使っていない。

### 判定 C（実行担当、4 回目、2026-12-02）

- 種別: 判定 C の実行担当（凍結済みのコマンドを走らせ、生の結果と所在だけを書く。照合・合否・判定はしない。判断担当は別の session）。3 回目（古い head `c94bd209`）は進行役が途中で止めたので、これを 4 回目と呼ぶ（3 回目の結果 `TestResults/s43d-judgment-c3/` は使わない）。引き継いだ commit `84f81335`。HEAD が一致・clean、implementation head（`3d969abb`）が HEAD の祖先で、そこから HEAD までの差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致することを確かめて始めた。PR の timeline に 2026-12-02T13:10:59Z より後の新着は無い。Git LFS の file は 161 件とも実体。開始時に Unity の process は無かった。branch `claude/content-base-selection` は別の worktree が checkout しているので、この worktree は detached HEAD のまま記録の commit を切った（push は進行役）。
- 対象: GO 候補 head `3d969abbd9d02bbf4d1d356699ca025bb2c1f319`（implementation head 欄）。Unity のテストは引き継いだ commit の tree（head からの差分は本書だけ）、E 系列は `-Commit` に head を渡し、走った後の X・Y の HEAD は `3d969abb`。
- 結果の所在: 全てこの実行の worktree（`osm-s43d`）の `TestResults/` の下（git 管理外）。evidence bundle は未生成（Artifact Storage は使っていない）。前回までの結果（`s43d-judgment-c`・`-c2`・`-c3`、`scenario/s43d/s43d-jc1`・`s43d-jc2` ほか）も残っているが、今回の結果ではない。
  - 全 EditMode 回帰: `TestResults/b9c96efa-9145-4b85-9587-8c1d63f8bd13/`（`results.xml`・`unity.log`・`step.json`）。起動の標準出力と PID は `TestResults/s43d-judgment-c4/full-editmode-20261202T133131Z.*`。
  - 基盤の offline test と機械検査: `TestResults/s43d-judgment-c4/offline-20261202T133138/`（各 test の標準出力と `-ResultPath` の JSON、`exits.txt`、`contract-audit.txt`、`docs-audit.txt`、AC5 の `git diff --stat` 2 つ、`head.txt`）。
  - E 系列: run の root `TestResults/scenario/s43d/s43d-jc4/`（`driver.jsonl`・`base/`・`evidence/`・`managed/`・`scenario-run.json`・`scenario-external-removed.json`、下の外から止めた note の写し）。driver の標準出力は `TestResults/s43d-judgment-c4/e-series-s43d-jc4.out.txt`（標準エラーは空）、PID は `e-series-s43d-jc4.pid.txt`。外から止めた note の原本は `TestResults/s43d-judgment-c4/P2-batch-terminate-note.txt`。
- 実行したコマンドと生の結果:
  - 全 EditMode 回帰（AC7）: `pwsh -NoProfile -File tools/run-tests.ps1`（filter なし、`-nographics`、6000.6.9f1、sandbox 外、`Start-Process` で切り離し）。ライセンスは `LicenseClient-void` に接続した。step: `status=failed`・`exitCode=1`、`failure` は「Inconclusive のテストがあります」と「Unity process が正常終了しませんでした: 2」の 2 行、`compileErrors` は空、process は 13:31:32Z〜13:58:48Z で終了コード 2。XML の root `Passed`、total 3093、passed 3033、failed 0、inconclusive 25、skipped 35（leaf も同じ数）。Inconclusive の 25 件は全て `SampleGame.Tests.Rendering.Vfx` の下。`unity.log` に `error CS` は 0 件。runner の pwsh と Unity は外から止めずに終わり、終了の後にこの run の Unity の process は残っていない。
  - 起点 filter の全件: 別の process では走らせていない（前回までの実行担当と同じく、同じ platform・graphics の条件の全 EditMode に含まれるので 1 回にまとめた）。上の XML の中の 9 class の leaf は 365 件で全て `Passed`（`ContentAcquisitionTests` 64、`ContentAcquireLauncherTests` 49、`ContentAcquireOutcomesTests` 5、`ContentAcquireRequestsTests` 43、`ContentBaseSelectionTests` 8、`ContentPinFileTests` 68、`PlayEntryAcquisitionTransactionTests` 53、`PlayEntryCandidatesTests` 26、`PlayEntryDecisionTests` 49。完全名の前方一致で数えた）。
  - 基盤の offline test（AC8）: `pwsh -NoProfile -File tools/Harness/Tests/<名前>.Tests.ps1 -ResultPath <JSON>`。`Scenario` 25 executed 0 failed、`ScenarioDriver` 19 executed 0 failed、`ScenarioUnity` 29 executed 0 failed（3 つとも exit 0）。`ScenarioDriver` の出力に `[s43d]` の行が 11 行ある。
  - 機械検査: `pwsh -NoProfile -File tools/contract-audit.ps1` は exit 0（errors 0・warnings 0、検査 1 の差分 10 file、基点 `cde54c4`）。`pwsh -NoProfile -File tools/docs-audit.ps1` は exit 0、errors 0、warnings 3（本書・`DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md` の §7・§8）。`git diff --stat cde54c45 3d969abb -- unity/Assets/OneStarMaker` の出力は空、全体は 17 files changed。
  - E 系列（AC6）: `pwsh -NoProfile -File tools/s43d-base-selection.ps1 -RunId s43d-jc4 -Commit 3d969abbd9d02bbf4d1d356699ca025bb2c1f319`（sandbox 外、`Start-Process` で切り離し、13:59:06Z 起動、`-Only` の続きなし）。driver は `[s43d] done` を出して 14:24:38Z に exit 0 で終わった。`driver.jsonl` は 319 行で、`case-end` は S0・P1・P2・E1〜E7・Cleanup の 11 件とも attempt 1・`base` `ok`・`failure` 空。`process-exit` は 12 件（Editor 8、batch 2（P1・P2）、command 1、helper 1）で、記録の上では全て終了コード 0・`forced` 偽・`signaled` 真。`quarantine` の行は無い。P1・E1・E2 の `case-start` の `patches` は `unity/UserSettings/OSMS43dTitleEdit.patch`、`step=title-edit` の scenario の行が 1 つある。`evidence/` は 10 case の directory に 179 file。走った後の X・Y は `git status --short` が空、HEAD は `3d969abb`。この run の Unity の process は残っていない（残っている Unity は別の checkout `SampleGameForOneStarMakerFramework` の Editor とその子で、この run の物ではない）。
  - P1 の batch の Unity（PID 37424）は外から止めずに終わった（log の `published`・`origin head written` の後、14:01:08Z に終了）。
  - **P2 の batch の Unity を外から止めた**（Harness README の終了 stall の停止規則の手順。原因は調べていない）: log に `[SampleGameContentBatch] published …` と `origin head written` があり、X の `last-result.json`（14:02:03Z）と head の file が書かれた後、log が終了の行（`MemoryLeaks`・`~StackAllocator`）で止まり（最後の書き込み 14:02:05Z）、thread 1 つで CPU 時間だけが増えていた。PID 15960。止める前に、command line が X の project とその case の `batch-1.log` を指すこと、作成時刻（14:01:09Z）が run の開始より後であること、親が run の driver の pwsh（PID 44360）であることを CIM で確かめ、14:06:44Z に `Invoke-CimMethod Terminate` で止めた（ReturnValue 0、その後 CIM で process が無いことを確かめた）。README のとおり、`driver.jsonl` の P2 の `process-exit` の終了コード 0・`forced` 偽は、外から止めた終了を区別していない。値は上の note にある。P1 の batch・E 系列の Editor・command・helper は外から止めていない。
- 照合・判定: していない（判断担当が §5 の照合 script の方式と全 EditMode 回帰の判定の手順で行う）。E1（S2）・E3 の上書きの値も読んでいない。
- 担当・モデル: 判定 C の実行担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。Phase A・B・差し戻しの B・発見 C・これまでの判定 C の session ではないが、Phase B と同じ model なので独立性制約あり（owner 受容））。

### 判定 C（判断担当、4 回目、2026-12-02）

- 種別: 判定 C の判断担当（実行担当（4 回目）と別の session）。引き継いだ commit `db0d886b`。HEAD が一致・clean、implementation head（`3d969abb`）が HEAD の祖先で、そこから HEAD までの差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致することを確かめて始めた。PR の timeline（会話・review・inline）に 2026-12-02T13:10:59Z より後の新着は無い。
- 使用したevidence bundle の取得案内・状態: 未生成（新しい head の bundle はこの後に作る）。照合の入力は実行の worktree の `TestResults/` の下の生の結果（§7「判定 C（実行担当、4 回目）」の所在）。E 系列は run の root `s43d-jc4` の `evidence/` を scratchpad に写し（179 file、全 file の SHA-256 が元と一致）、写しに script を当てた。Artifact Storage は使っていない。前の head の判定・bundle の結果は流用していない。
- 照合 script（§5 の「判定 C の offline 実行」）: 前回の判断担当の `check_s43d.py`・`gen_fixtures.py`（`TestResults/s43d-judgment-c2/judge-20261202-2/`。`SHA256SUMS` の 347 file が一致し改変は無い）を全文読み、§5 の表の各行・期待の導出（R1・D1・R2・D2 は `evidence/P1|P2/1/last-result.json` の `identity` と `manifestSha256` だけ）・欄が無い・読めない行を不合格にすること・cache の集合の比べ方（E5 (b) だけ `control/transaction.lock` を除く）・前回の適応（E1 の記録の entry をこの取得の cache root の key で読む）が対応することを確かめ、変えずに写して使った。Python、network・資格情報なし。置き場所は `TestResults/s43d-judgment-c4/judge-20261202-4/`（git 管理外、`SHA256SUMS` つき）。
  - 合成 fixture（§5 の表から作り、実の run から作らない）を先に通した: 合格の写しは全行合格（exit 0）。凍結した不合格例（E5 (b) の試行に `Target` の段の物がある）は E5 (b) だけが不合格。他の不合格の写し（E1 の上書きが `Built`、E1 の記録の entry の取り違え、E3 が `UnbuildableOnly`・root 0、R1 と R2 の digest が同じ、E6 (b) の 1 回目の Play が R1 で入る、E7 の `title` の欄が無い）も、それぞれの行が不合格。
- 照合の結果（GO 候補 head `3d969abb`）:
  - AC6（E 系列 `s43d-jc4`）: 期待の R1 `20261202T140033503Z-da09…`（D1 `f1d921b5…`）、R2 `20261202T140131989Z-2de8…`（D2 `dec27bcf…`）で、R1 と R2、D1 と D2 はそれぞれ違う。16 行（期待の導出と E1〜E7 の 15 行）が全て合格。E1（S2）は `NotRequired`・`overlayRoots` 0・`buildSeconds` `not-run`・`identity` 空・`Title` が R1・D1・`ContentDirectory`・`VerifiedDigest`、記録の entry が R1/D1/`Pinned`。E2 は `Declared`・`Built`・`overlayRoots` 1・`identity` 空でない。E3 は `AlreadyInstalled` R1・`Built`・`overlayRoots` 1。E4 は `AlreadyInstalled` R2・`NotRequired`・root 0。E5 (a)〜(d)、E6 (a)(b) は表のとおり（E5 (d) の拒否の理由に pin の file の path と `cannot be read`）。E7 は R1・D1・`Pinned`・`Request`・`bytesOrigin` `samplegame-lan`（取得元の場所の file が LAN の URL、LAN の server の要求の記録に R1 の path の 200）、`EnteredPlay` R1、`Title` R1・D1、依頼の file は 2 つの名前とも無い。
  - E7 の合流の観測: 依頼の後の読み（14:22:46.50Z に送った）は `running` だったが、Play の record の取得の欄は空（rule `BuiltRoute`、Warning なし）。取得（操作 1、きっかけ `Request`）は 14:22:47.16Z に始まり 14:22:52.44Z に終わっており、Play の判定が取得の終わった後に行われたと読める。§5 の表のとおり、取得の欄が空なので合流は未観測と記録し、revision の項目だけで合否を持つ（合格）。前回（`s43d-jc2`）は合流を観測している。
  - 当てた編集（S2・S4 の前提）: S0 の `title-edit` の行（元の patch の節の見出しから切り出し）と、X・Y の `managed-file` の event の `writtenSha256` の 2 つが、S0 の証拠 `title-edit.patch` の SHA-256 `46352837…` と一致する。P1・E1・E2 の `case-start` の `patches` が `unity/UserSettings/OSMS43dTitleEdit.patch`、P2・E3〜E7 は空。E1 の `restore-before.work.diff` は `Title.uxml` の 1 file・1 行（`pulse-button` の `text`）。復元の行は S0〜E7 の各 case で `gitStatusSame`・`headSame`・`indexClean` が真。`case-end` は 11 件とも attempt 1・`base` `ok`・`failure` 空、`quarantine` の行は無い。
  - P2 の batch を外から止めたこと（§7「判定 C（実行担当、4 回目）」）の読み: 判定 C（判断担当、2 回目）と同じ読み。AC6 の判定は batch の終了コードを使わず、P2 の結果 file の写しと E 系列の観測で行う。止める前に log に `published` と `origin head written`（revision R2・digest D2）の行があり、R2 の bytes は E2 の取得と E6 (b) の 2 つ目の取得で D2 と照合され、`Title` の load が `VerifiedDigest` だった。合否に数えない。note の最後の行は `process gone after: False` だが、`driver.jsonl` の P2 の `process-exit` は止めた 0.1 秒後（14:06:44.19Z）にあり、その後の case は進んでいる。判定に影響しない記録の食い違いとして残す。
  - AC7（全 EditMode 回帰、`b9c96efa-…` の 1 回目の XML）: root `Passed`、total 3093、passed 3033、failed 0、inconclusive 25、skipped 35（leaf も同じ）。Inconclusive の 25 件は全て `SampleGame.Tests.Rendering.Vfx`（§5 の既知の受容 (2)）。step の `failed`・終了コード 2 は既知の受容 (2) の形で、`compileErrors` は空、`unity.log` に `error CS` は無い。Unity は外から止めずに終わった。§5 の判定の手順で合格。
  - 起点 filter の全件: 同じ XML の中の 9 class の leaf 365 件が全て `Passed`（`ContentAcquisitionTests` 64、`ContentAcquireLauncherTests` 49、`ContentAcquireOutcomesTests` 5、`ContentAcquireRequestsTests` 43、`ContentBaseSelectionTests` 8、`ContentPinFileTests` 68、`PlayEntryAcquisitionTransactionTests` 53、`PlayEntryCandidatesTests` 26、`PlayEntryDecisionTests` 49）。O3 の case（`TrailingCommaInTheObject`・`TrailingCommaInTheArray`・`ElementNumberAfterAValidEntry`・`FileAsTheScenarioDriverWritesIt_IsThePin`・`EscapedPinsKey_IsReadAsPins`）と既存の `EmptyPins_IsNoPin`・`BrokenJson`・`PathThatIsADirectory_IsUnreadable_NotNoPin`・`Row7_PinLine_ReachesTheRejectionReason` を名前で見た。AC1〜AC4・AC10・AC11 の単体の case はこの集合にあり全て通った。
  - AC8: `-ResultPath` の JSON で `Scenario` 25・`ScenarioDriver` 19・`ScenarioUnity` 29 が registered・selected・executed とも同数で failed 0、3 つとも exit 0。`ScenarioDriver` の出力に `[s43d]` の行が 11 行ある。合格。
  - AC5: `git diff --stat cde54c45 3d969abb -- unity/Assets/OneStarMaker` が空。Phase B の範囲（`0eea63f1..3d969abb`）が変えた file は本書の外に 15 file で、§3 の責務マップの file と新しい file の `.meta` だけ（前回の判定と同じ集合。`9cf79bd2..3d969abb` は `ContentPinFile.cs`・`ContentPinFileTests.cs` と本書だけ）。`PlayerOverlay*.cs`・`PlayerCompatibility.cs`・`PlayablePlayerLocator.cs`・`PlayEntryOverlay.cs`・asmdef・`unity/Packages` に差分は無い。`ContentPinFile.cs` に `File.Write`・`File.Replace`・`File.Move` は無い。D-14 の移動の一致は発見 C（1 回目）の記録のとおりで、`ContentAcquireContract.cs` はその後変わっていない。合格。
  - AC9: `3d969abb` の `git grep`（test を除く）は `ContentAcquireLauncher.cs:444`（`TakeSnapshot`）・`:788`（`DefaultPorts`）・`ContentPinFile.cs:144`（読み口）の 3 か所で、許す一覧の外は無い（S4-3d-2 は未 merge）。合格。
  - 機械検査: contract-audit は exit 0（errors 0・warnings 0、checks 1〜9、検査 1 の差分 10 file）。docs-audit は exit 0・errors 0・warnings 3（本書・`DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md` の「§7・§8 が両方埋まっている」。本書の分は Phase D の harvest の合図で、違反ではない）。
  - 動作確認: `対象なし`（§6）で、判定 C のゲートに当たる `未実施` は無い。高コスト証拠: なし（§5）。
- 現在の問いを阻害する findings: なし。
- 判定: **GO**（§2.7。N1〜N5（N1a・N3a を含む）と S1〜S4 を AC1〜AC11 が全て満たす。高コスト証拠を分類していないので、この head の C'（2 巡目）が最終 C'）。
- 後続スライスへ移送する findings: なし。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由: Unity は走らせていない（判定必須の実行は実行担当が済ませた）。照合 script（`python -I check_s43d.py <run root の写し> real.verdict.json`、合成 fixture は `python -I gen_fixtures.py fixtures` の後に各写しへ同じ script）、全 EditMode の XML の集計（Python の `xml.etree`）、AC5・AC9 の `git diff`・`git grep`、`driver.jsonl` と `base/` の patch の当たり方と復元の読み、offline test の JSON と audit の出力の読み。
- テスト結果: 上の照合の結果のとおり。
- 判定必須のうち未実行: なし。
- 未確認事項: なし（判定に要る物は全て読んだ）。
- 担当・モデル: 判定 C の判断担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。Phase A・B・差し戻しの B・発見 C・これまでの判定 C の session ではないが、Phase B と同じ model なので独立性制約あり（owner 受容））。差し戻しの巡: B と C の間の 4 巡目の判定（上限 4 巡）。cursor-agent と Codex は使っていない。

### 発見 C（6 回目、2026-12-03）

- 種別: 発見 C（差し戻しの B（5 巡目。owner が上限を超えて認めた巡）の修正の後の head の再レビュー。GO 判定はしない。C' は起こさない）。引き継いだ commit `13492fba`。HEAD が一致・clean、implementation head（`5985852e`）が HEAD の祖先で、そこから HEAD までの差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致することを確かめて始めた。PR の timeline（会話・review・inline）に 2026-12-02T14:41:39Z（owner の修正差分レビュー。status に記録済み）より後の新着は無い。
- 使用したevidence bundle の取得案内・状態: 未生成（発見 C は bundle を作らない）。固定した入力は commit の完全 diff（修正は `3d969abb..5985852e`。`ContentPinFile.cs`・`ContentPinFileTests.cs` と本書）と下の機械検査。Artifact Storage は使っていない。
- 読んだ範囲: §0、§6「差し戻しの B（5 巡目）」、§7 の発見 C（5 回目）、§8「2 巡目」の Q1 の全文と Q3、凍結版（`0eea63f1`）の本書の未知の key の扱い（grep）。code は修正の差分の全体と head の `ContentPinFile.cs` の `Read`〜`Unreadable`、test の補助 `AssertUnreadable`。
- Q1 の直し方の要件の照合:
  - 値の `GetString()`: `EntryString` が `element.GetString()` の `InvalidOperationException` だけを捕まえ、`pins[i].<name> is not a valid string (<例外の文>)` の理由で返し、`Parse` がそれを `Unreadable`（path と `cannot be read` を載せる既存の形）にする。`Parse` の全体を広い catch で包んでいない（`Parse` の catch は前のまま `JsonException` だけ）。満たす。
  - test: 宣言の entry の `revision` に `\ud800`・`\udc00`、他の contentSet の entry の `revision` に `\ud800`・`\udc00x` の 4 case。どれも `Assert.DoesNotThrow` で `Read` を呼び、`AssertUnreadable`（`Pin` が null、`Problem` に path と `cannot be read`、`RequirePin` が path を持つ `InvalidOperationException`）と、理由の `pins[0]`／`pins[1].revision is not a valid string` を確かめる。他の contentSet の側の low surrogate は単独の `\udc00` でなく後ろに文字のある `\udc00x` だが、どちらも対にならない low surrogate で同じ `TryUnescape` の経路に当たり、C' が Q1 の一次証拠で確かめた 2 つの字面（`\ud800`・`\udc00x`）と同じなので、要件を満たすと読む。満たす。
  - 変えた file: `git diff --stat 3d969abb 5985852e` は 2 file だけ（本書は記録の commit）。asmdef・`.meta`・package・Framework に差分は無い。満たす。
  - 進行役の追加（Q3 の前半）: test の注釈「§8 の P1 の例」と class の doc の「S4-3d の AC2」は本書に依らない文に直り、head の `ContentPinFileTests.cs` に `§`・`S4-3`・`HANDOFF`・`AC<数字>` の参照は残っていない（grep）。満たす。
- 追加の点（key の名前の比較 `NameEquals`）の照合:
  - 観測の確認: B の 1 回目の run の XML（`TestResults/807b2086-2718-46df-bda3-7067904a75ee/results.xml`）で、`UnpairedSurrogateEscapeInAnUnknownKey_IsIgnored_WithoutThrowing` が `ThrowHelper.ThrowInvalidOperationException_ReadIncompleteUTF16` ← `JsonReaderHelper.TryUnescape` ← `UnescapeAndCompare` ← `JsonDocument.TextEquals` の stack で落ちたことを自分で開いて確かめた。
  - 食い違いの原因（この session の観測）: C' は「.NET 8 の上では `NameEquals` が投げず偽を返す」と記録し、§6 と head の `Find` の doc は投げるのを「Unity の Mono の上で確かめた」と書く。この session で .NET 8 の console（in-box の `System.Text.Json`）に名前 `\ud800`（escape の字面で 6 byte）と `\udc00x`（7 byte）の key を持つ object を読ませ、`NameEquals` を 6 つの名前で呼んだ: 探す名前が escape の字面より長い時（`\ud800` に対する `version`、両方に対する `contentSet`・`revision`・`manifestSha256`）は偽、短いか同じ長さの時（両方に対する `pins`・`target`、`\udc00x` に対する `version`）は `InvalidOperationException`。投げるかどうかは runtime でなく、`TextEquals` が unescape の前に長さで偽を返す前置きに依る（C' が偽を見たのは長い名前と比べた時と読める）。
  - 結果として網羅的で決定的: 対にならない surrogate の escape を持つ名前は escape の字面だけで 6 byte 以上ある。最上位は `Single(root, …, "pins", …)`（4 字）が全ての property を比べ、entry は 4 つの `EntryString` のうち `target`（6 字）が全ての property を比べるので、そうした名前は位置や他の key に依らず必ず `Find` の catch に当たり、読めない pin になる（最上位では `version` の比較で先に当たることもあるが、どちらでも読めない）。宣言の entry だけでなく他の entry の key でも同じ。未知の key の値の中の入れ子の object の名前は比べないので投げず、無視のまま。
  - 要件の範囲か: 範囲に収まると判断する。理由: (1) owner の 2026-12-02T14:41:39Z のレビューが `GetString/NameEquals` を挙げ、必要な例外だけを `Unreadable` にする局所修正でよいとした。(2) 捕まえるのは `NameEquals` の `InvalidOperationException` だけで、`Parse` の全体を包んでいない。(3) 契約の変化は「名前を比べられない key を無視せず読めない pin にする」だけで、読めない側への狭め（D-3 の「壊れた file は head に切り替えない」と同じ向き）。凍結版の本書は未知の key の無視を条件にしておらず（無視は class の doc の規則）、N・S・AC のどれも破らない。(4) 変えた file は 2 つのまま。
- 例外が漏れる残りの経路: `Parse` の中で escape を戻す API は `GetString` と `NameEquals`（`TryGetProperty` を含む）だけで、どちらも上で捕まえる。`EnumerateObject`・`EnumerateArray`・`property.Value`・`TryGetInt32`・`GetRawText` は escape を戻さない。読んだ範囲に `Parse` と `Read` の外へ例外が漏れる経路は無い。
- 構造適合: 変えた物は §3 の `ContentPinFile` の「Policy（形・版・重複・値の検査）」の中で、変更理由・寿命（状態なし）・テストの境界（`ContentPinFileTests`）は同じ。`Single` を `Find`（数えるだけ）と `Single`（1 つを要る）に分けた形で、汎用の parser ではない。行数は 191 → 210（base の 145 からは 45%、50% の警報に当たらない）。`#nullable enable` は両 file の先頭にあり、`record`・`UnityEditor`・偽 null・`Task.Delay`・`Thread.Sleep` に当たる物は無い。半年後の担当は `EntryString` の注釈と `Find` の doc から、捕まえる例外を狭くした理由を復元できる（ただし下の C6-1）。
- 現在の問いを阻害する findings: なし。
- 判定 C への確認事項（阻害しない）: 起点 filter は差し戻しの B が走らせた（下）。この発見 C は Unity を起動していない。判定 C は新しい head で §5 の判定必須を全て走らせる（§0 の票）。Q1 の (2)(3) の順（Play の入口と「Acquire content」）が、今は `Read` の `Unreadable` の既存の経路（理由に path、`RequirePin` が投げる）に乗ることは、`ContentPinFile` の単体と既存の読めない pin の呼び手の case で持つ（新しい呼び手の case は足していない）。
- 後続スライスへ移送する findings（凍結済みの条件・常時契約に違反しない）:
  - C6-1（`NameEquals` が投げる条件の説明）: head の `Find` の doc は投げることを「Unity の Mono の `System.Text.Json` で確かめた」と書き、§6 は C' の「.NET 8 の上では偽」との違いとして記録するが、上の観測のとおり投げるかどうかは runtime でなく名前の長さに依る。code の動きは正しく（どの runtime でも、上の理由で必ず捕まえる）、凍結の条件にも常時契約にも当たらない。半年後の担当が「Mono だけの問題」と読み違える余地がある。移送先: Phase D の harvest（18 章に、escape を戻す 2 つの API の例外を読めない pin にすることを書く時に、条件を長さの前置きとして書く）。code の doc を直すかの採否は owner。
  - C6-2（最上位の key の理由の後ろの添え書き）: 最上位の名前を比べられない時、`Find` の理由に `Parse` が `version` の側では ` (expected 1)`、`pins` の側では ` (write "pins": [] for no pins)` を足す（例: `it has a property name that is not a valid string (…) (write "pins": [] for no pins)`）。理由には path と `cannot be read` があり、AC4・S3・D-3 の文言は満たすが、添え書きは原因と関係が無い。移送先: Phase D の harvest の時の任意の整え（このスライスの条件ではない）。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由:
  - Unity: 走らせていない。理由: 修正の差分は 2 file で、差し戻しの B が起点 filter を走らせた XML（`TestResults/e808ebc9-da8a-4886-a189-e0c4c30ba7dd/results.xml`、git 管理外）を自分で開いて確かめた: root `Passed`、total 371、passed 371、failed 0、inconclusive 0、skipped 0。足した 6 case（`UnpairedHighSurrogateInTheDeclaredEntry`・`UnpairedLowSurrogateInTheDeclaredEntry`・`UnpairedHighSurrogateInAnotherContentSet`・`UnpairedLowSurrogateInAnotherContentSet`・`UnpairedSurrogateInATopLevelKey`・`UnpairedSurrogateInAnEntryKey`）を名前で見て、全て `Passed`。XML から tree は確かめられない（§6 の「`5985852e` と同じ tree」の記録と矛盾する物は無い）。
  - .NET 8 の console の `NameEquals` のプローブ（session の scratchpad。repo の外で、記録用の写しは残していない）: 上の「食い違いの原因」の観測のため。
  - `pwsh tools/contract-audit.ps1`。
  - 機械検査（`git diff --stat`・grep）: 修正が変えた file、asmdef・`.meta`・package の差分、test の注釈の本書への参照。
- テスト結果: contract-audit は errors 0・warnings 0（checks 1〜9）。機械検査は違反なし（上のとおり）。
- 判定必須のうち未実行: 全て（起点 filter の全件、全 EditMode 回帰（AC7）、基盤の offline test（AC8）、E 系列（AC6））。GO 候補 head は implementation head 欄の commit（`5985852e`）。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし。
- 未確認事項: 新しい head での Unity の結果（判定 C）。Unity の Mono の上で `NameEquals` の長さの前置きを直に確かめてはいない（B の 1 回目の stack と .NET 8 の観測が同じ経路を示す）。
- 担当・モデル: 発見 C の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。Phase A・B・差し戻しの B・これまでの発見 C・判定 C・C' の session ではないが、Phase B と同じ model なので独立性制約あり（owner 受容））。差し戻しの巡: owner が上限を超えて認めた B（5 巡目）の後の再レビュー。cursor-agent と Codex は使っていない。他の担当は起こしていない。

### 判定 C（実行担当、5 回目、2026-12-03）

- 種別: 判定 C の実行担当（凍結済みのコマンドを走らせ、生の結果と所在だけを書く。照合・合否・判定はしない。判断担当は別の session）。引き継いだ commit `f912a577`。HEAD が一致・clean、implementation head（`5985852e`）が HEAD の祖先で、そこから HEAD までの差分が本書だけ、PR #222 の状態ブロック（引き継ぐ commit、base / head）が §0 と一致することを確かめて始めた。PR の timeline の 2026-12-02T14:41:39Z より後は commit の行だけだった。Git LFS の file は 161 件とも実体。開始時に Unity の process は無かった。この worktree は detached HEAD だったので local の branch `s43d-jc5` で記録の commit を切った（push は進行役）。
- 対象: GO 候補 head `5985852e1e20569ca8c789a74c0cb77446bb699b`（implementation head 欄）。Unity のテストは引き継いだ commit の tree（head からの差分は本書だけ）、E 系列は `-Commit` に head を渡し、走った後の X・Y の HEAD は `5985852e`。
- 結果の所在: 全てこの実行の worktree（`osm-s43d`）の `TestResults/` の下（git 管理外）。evidence bundle は未生成（Artifact Storage は使っていない）。前回までの結果（`s43d-judgment-c`〜`-c4`、`scenario/s43d/s43d-jc1`〜`s43d-jc4` ほか）も残っているが、今回の結果ではない。
  - 全 EditMode 回帰: `TestResults/1efcc139-ae6c-459f-be0d-aa2121014bb9/`（`results.xml`・`unity.log`・`step.json`）。起動の標準出力・標準エラーと PID は `TestResults/s43d-judgment-c5/full-editmode-20261202T152007Z.*`。
  - 基盤の offline test と機械検査: `TestResults/s43d-judgment-c5/offline-20261202T152019/`（各 test の標準出力と `-ResultPath` の JSON、`exits.txt`、`contract-audit.txt`、`docs-audit.txt`、AC5 の `git diff --stat` 2 つ、`head.txt`）。
  - E 系列: run の root `TestResults/scenario/s43d/s43d-jc5/`（`driver.jsonl`・`base/`・`evidence/`・`managed/`・`scenario-run.json`・`scenario-external-removed.json`）。driver の標準出力は `TestResults/s43d-judgment-c5/e-series-s43d-jc5.out.txt`（標準エラーの file は空）、PID と起動時刻は `e-series-s43d-jc5.pid.txt`。
- 実行したコマンドと生の結果:
  - 全 EditMode 回帰（AC7）: `pwsh -NoProfile -File tools/run-tests.ps1`（filter なし、`-nographics`、6000.6.9f1、sandbox 外、`Start-Process` で切り離し）。ライセンスは `LicenseClient-void` に接続した（log に `Successfully resolved entitlement details`）。step: `status=failed`・`exitCode=1`、`failure` は「Inconclusive のテストがあります」と「Unity process が正常終了しませんでした: 2」の 2 行、`compileErrors` は空、process は 15:20:08Z〜15:48:47Z で終了コード 2。XML の root `Passed`、total 3099、passed 3039、failed 0、inconclusive 25、skipped 35（leaf も同じ数）。Inconclusive の 25 件は全て `SampleGame.Tests.Rendering.Vfx` の下。`unity.log` に `error CS` は 0 件。runner の pwsh と Unity は外から止めずに終わり、終了の後に Unity の process は残っていない。
  - 起点 filter の全件: 別の process では走らせていない（前回までの実行担当と同じく、同じ platform・graphics の条件の全 EditMode に含まれるので 1 回にまとめた）。上の XML の中の 9 class の leaf は 371 件で全て `Passed`（`ContentAcquisitionTests` 64、`ContentAcquireLauncherTests` 49、`ContentAcquireOutcomesTests` 5、`ContentAcquireRequestsTests` 43、`ContentBaseSelectionTests` 8、`ContentPinFileTests` 74、`PlayEntryAcquisitionTransactionTests` 53、`PlayEntryCandidatesTests` 26、`PlayEntryDecisionTests` 49。完全名の前方一致（class 名と `.`）で数えた）。
  - 基盤の offline test（AC8）: `pwsh -NoProfile -File tools/Harness/Tests/<名前>.Tests.ps1 -ResultPath <JSON>`。`Scenario` 25 executed 0 failed、`ScenarioDriver` 19 executed 0 failed、`ScenarioUnity` 29 executed 0 failed（3 つとも exit 0。全 EditMode の実行中に走らせた）。`ScenarioDriver` の出力に `[s43d]` の行が 11 行ある。
  - 機械検査: `pwsh -NoProfile -File tools/contract-audit.ps1` は exit 0（errors 0・warnings 0、checks 1〜9、検査 1 の差分 10 file、基点 `cde54c4`）。`pwsh -NoProfile -File tools/docs-audit.ps1` は exit 0、errors 0、warnings 3（本書・`DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md` の §7・§8）。`git diff --stat cde54c45 5985852e -- unity/Assets/OneStarMaker` の出力は空、全体は 17 files changed（3025 insertions、154 deletions）。
  - E 系列（AC6）: `pwsh -NoProfile -File tools/s43d-base-selection.ps1 -RunId s43d-jc5 -Commit 5985852e1e20569ca8c789a74c0cb77446bb699b`（sandbox 外、`Start-Process` で切り離し、15:49:16Z 起動、`-Only` の続きなし）。driver は標準出力の最後に `[s43d] done: …driver.jsonl` を出して終わった（16:14:54Z までに process が無くなった。`Start-Process` の handle を保持しなかったので driver の終了コードは取っていない）。`driver.jsonl` は 334 行（15:49:19Z〜16:14:47Z）で、`case-end` は S0・P1・P2・E1〜E7・Cleanup の 11 件とも attempt 1・`base` `ok`・`failure` 空。`process-exit` は 12 件（Editor 8、batch 2（P1・P2）、command 1、helper 1）で、E3 の Editor の 1 件（下）を除き、記録の上では終了コード 0・`forced` 偽・`signaled` 真。`quarantine` の行は無い。P1・E1・E2 の `case-start` の `patches` は `unity/UserSettings/OSMS43dTitleEdit.patch`、`step=title-edit` の scenario の行が 1 つある。`evidence/` は 10 case の directory に 179 file（S0 6、P1 3、P2 3、E1〜E4 各 18、E5 44、E6 32、E7 19）。走った後の X・Y は `git status --short` が空、HEAD は `5985852e`。走った後に Unity の process は 1 つも無い。
  - P1（PID 13992、15:55:46Z）と P2（PID 14236、15:56:43Z）の batch の Unity は外から止めずに終わった（`process-exit` の終了コード 0）。前回の P2 のような終了 stall は今回は起きず、実行担当は batch を止めていない。
  - **E3 の窓のある Editor（PID 27320）は基盤が強制で止めた**（実行担当は止めていない。原因は調べていない）: driver は `Start-ScenarioEditor -KillOnTimeout` で起動している（`tools/s43d-base-selection.ps1` の 284 行）。case の観測の `eval`（005〜025）は全て応答があり、16:04:07Z の終了の要求（`editor-1-eval-026-exit`、`EditorApplication.Exit(0)`）の応答は exit 6 の `Invalid response format from Pipeline server`、その後の 027〜047 の終了の要求（16:04:13Z〜16:06:06Z、026 を含めて計 22 回）も `answered` 偽で、後半は `No Pipeline instance found for project`。`base/E3/1/editor-1.log` は 16:04:12Z の書き込みが最後で、`[AppInit] Application quitting.` の後、`##utp:{"type":"MemoryLeaks",…,"processId":27320,…}` の行で止まっている。16:06:11Z に `process-exit` が `exitCode` -1・`forced` 真・`signaled` 真で記録され、その後の `restore` は `gitStatusSame`・`headSame`・`indexClean` が真、E3 の `case-end` は `base` `ok`。E3 の body（record・取得の結果・load の記録）は終了の要求の前の観測で、`evidence/E3/1/` に 18 file ある。
- 照合・判定: していない（判断担当が §5 の照合 script の方式と全 EditMode 回帰の判定の手順で行う）。E1（S2）・E3 の上書きの値も読んでいない。
- 担当・モデル: 判定 C の実行担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。Phase A・B・差し戻しの B・発見 C・これまでの判定 C の session ではないが、Phase B と同じ model なので独立性制約あり（owner 受容））。

## 8. Phase C'

- 担当方式（人間 / AI）: AI。
- 種別と巡: 最終 C'、1 巡目（高コスト証拠が無いので暫定 C' は無い）。2026-12-02。
- 受け取った決定記録の版: なし（1 巡目。C' 用決定記録は無い）。
- 使用したblind audit bundle の取得案内・状態（§0と同じ案内）: `handoff-guides` の task 名の folder の `cprime-blind.md`（他の案内は読んでいない）。base `cde54c45`・head `9cf79bd2` は起動指示の commit `3fae1f13` の §0 の implementation base / head と一致し、`9cf79bd2..3fae1f13` の差は本書だけ。C' の session で fetch した: 最初の fetch は `unconfirmed` で、新しい worktree に Artifacts の 3 project の Release build が無かった（[Artifacts README](../../tools/Artifacts/README.md)「理由を返さない失敗の原因」の 1 行目）。3 行の `dotnet build` の後（git の差分は出ない）の fetch は `passed`。MANIFEST の 31 file は SHA-256 が全て一致し、zip の 721 entry は表と全て一致した。受け手の session での取得と閲覧を確かめた（README・凍結版の本書・§6・patch・`results.xml`・`step.json`・offline の出力・zip の全体）。
- 確認範囲・方法:
  - 入力: blind bundle の中身だけ（凍結版の本書の全文、§6 の全文、完全 diff の全文 2324 行、raw の全 file）。PR、可変の本書、§7、他の取得案内、`TestResults/` は監査を終えるまで読んでいない。repo の code は head の `PlayEntryCandidates.Select` と AC9 の grep にだけ使った。テストと E 系列は再実行していない（必須でない）。
  - 構造（§3・AC5）: Phase B の 4 commit（`4121cb7c`・`17739ada`・`d834b1a5`・`9cf79bd2`）が変えた file は責務マップの file と新しい file の `.meta` だけ（本書以外の文書の差分 `PLAY_CONTENT_RESOLUTION_PROGRAM.md` は凍結までの Phase A の commit）。`unity/Assets/OneStarMaker`、Player の入口、`PlayEntryOverlay.cs`、`ContentBaseSelection.cs`、`PlayEntryDecision.cs`、`PlayEntryTransaction.cs` に差分なし。D-14 の移動の commit `4121cb7c` は、launcher から消えた 129 行と `ContentAcquireContract.cs` の namespace の中の 128 行が空行を除いて元の順に一致することを自分で比べた。`ContentPinFile` に file を書く API なし。変えた `.cs` は全て先頭が `#nullable enable`、`record` なし、asmdef の変更なし。`bundle` の patch は `git diff --binary --no-renames cde54c45 9cf79bd2`（本書を除く）と SHA-256 が一致。
  - 意味（D-1〜D-4・D-3a・N1〜N5）: `TakeSnapshot` が設定と同じ同期の区間で pin を 1 回読み、要求の `Pin` と key に入れ、読めない pin は `RequirePin` が投げて既存の `Refused`／`Failed` に乗る。key の等しさと結果の 2 欄と `SameInputsAsNow` の作り直しに pin が入る。`Complete` と Play の入口は同じ `Select` の pin の分岐を使い、pin がある時は pin の組の install だけを検証して他へ落ちない。AC9 の grep は head で許す一覧の 3 か所だけ。N1・N1a・N3・N3a・N4 を破る順序は、合流・待ちの後の比べ直し・読めない pin の拒否・pin の取得の失敗・待ちの間の pin の変更の経路で見つけられなかった。
  - 単体（AC1〜AC4・AC9〜AC11）: 追加の case を全て読み、凍結の AC の項目と不合格例に対応することを確かめた。全 EditMode の XML でそれらが全て `Passed`。
  - AC7: `results.xml` の root `Passed`・total 3045・failed 0・inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx`。§5 の既知の受容 (2)）・skipped 35。`step.json` の `failed` は Inconclusive による。tree は `20e25b3b`（head からの差は本書だけ）。
  - AC8: offline の 3 suite は exit 0（Scenario 25・ScenarioDriver 19・ScenarioUnity 29、failed 0）。走査の列に本書の driver があり、S4-3d の dry-run の case が PASS。contract-audit は errors 0、docs-audit は errors 0（warning 2 は他の HANDOFF）。
  - AC6（E 系列）: zip の run の root（commit・X・Y の head が `9cf79bd2`、全 case の `base=ok`）に対し、§5 の表の全行を照合する script を自分で書いて実行した。期待は P1・P2 の `last-result.json` の `identity`・`manifestSha256` だけから導いた。39 項目すべて一致（E1〜E4 の取得・記録・record・overlay・Title の load、E5 (a)〜(d) の拒否と cache・記録の前後の一致、E6 (a)(b) の `Joined`・`Canceled`・「設定が変わった」・2 回目の R2 の Play・R1 で入った record が無いこと、E7 の `Request`・`Joined`（Play を押した時に取得が走っていた。合流を観測）・R1 の Play・依頼の file の消去）。S2 の未知の経路（E1 の overlay root 0）は成立。E3 の overlay root 1 は `Title.uxml` の編集だけから来る。P1・P2 の batch の外からの停止は note に、publish の完了の行と結果 file の書き込みが停止の前にあると記録されている。
- 判定: 現在の問いを阻害する指摘なし。§2.7 の GO の条件（AC1〜AC11）に反する証拠と、N を破る順序を見つけられなかった。
- 現在の問いを阻害する findings（違反する凍結済み条件 / 常時契約を併記）: なし。
- 後続スライスへ移送する findings（どれも凍結済みの条件・常時契約に違反しない。根拠を併記）:
  - P1（pin の file の形の検査の緩さ）: `ContentPinFile.Parse` は `JsonUtility` で読み、検査は `version` と各 entry の値だけなので、版 1 で `pins` の key を書き違えた file や `pins` が配列でない file は、entry が無い（pin なし）と読まれて head を取りうる（`JsonUtility` の型の食い違いの扱いは Unity で確かめていない）。D-3 が列挙した読めない場合（壊れた JSON・版・重複・値の検査）には当たらず、D-1 (2) の「entry が無ければ head」の読みなので阻害ではない。移送先: S5（pin の file を書く道具と、その形を使う行。§2.8）で、未知の key や `pins` の欠けを読めない pin にするかを決める。
  - P2（cache が読めない時の pin の行）: pin がある時に cache の `Inspect` が失敗すると（install の lock など）、`Select` は今の「The content cache cannot be read」だけを返し、pin の行を足さない。候補は無いので別の revision で入らず（N4 は保たれる）、D-4 が pin の行を求めるのは「pin の組の install が無い・検証に通らない時」なので阻害ではない。移送先: S4-3c-2（cache の保持と修理）。理由の文に pin の行を足すかを決める。
  - P3（base より古い checkout で、base が新しい file を持つ時）: E 系列の P1・E1・E2 は、差し戻しの B（2 巡目）で固定 patch の `Title.uxml` の節だけを当てる形にした（§4 が許す fixture の B 適応）。そのため D-9・S4 の「触っていない差が上書きに入る」は既存の file の変更についてだけ確かめた。base が新しい asset と参照の guid の変更を持つ時は、古い checkout の計画がその root を作り直せない root（`SourceAbsent`）にして base の版で載せる（§6 の差し戻しの B（2 巡目）が書く理由）。凍結の S4 は「触っていない差が上書きに入る」で、新しい file の場合を問わないので阻害ではない。移送先: Phase D の harvest（18 章の既知の制約に、この場合は上書きではなく base の版になると書く）と S4-3d-3（記録の無い・欠けた root の見分け）。
  - P4（B result の盲検性）: blind bundle の §6 は、差し戻しの B の節に発見 C・判定 C の指摘の名前（C1・J1）と、J1 の原因の文（判定 C の所見の中身）を持つ。[レビュー証拠](../../.agents/skills/osm-workflow/references/review-evidence.md#phase-c-の-blind-audit-bundle) の「Phase B result へ転載した発見 C の所見」を含めない規則に触れうる。凍結済み条件・`AGENTS.md` の常時契約ではないので阻害ではない。本監査は §6 を読んだうえで、P3 のとおりその直し方を凍結の §4 と照らして独立に確かめた。移送先: workflow の文書（差し戻しの B が直した物を、指摘の中身を転載せずに記録する書き方）。
- 残存リスク:
  - E 系列は同じ PC の 1 台・各 case 1 回、LAN は loopback の模擬の server。E7 の合流は時刻に依る観測で、今回は 1 回だけ。D-8 のとおり、別の machine・改行・`Library` の互換は示さない。
  - P1 の形の検査の緩さで、pin を書く道具の誤りが head の取得として現れうる（取得の結果の `digestAuthority` が `Declared`、`keyPinRevision` が空になるので後から見分けられる）。
  - P1・P2 の batch は publish の後の既知の終了 stall で外から止めた。driver の記録はその 2 つを exit 0・forced なしと書く（note が正）。
  - D-15 で直さないと決めた項目（reload の直前の取消の後の `interruption`、`StartWorker` が投げた時に残る操作、選んだ base の記録の `File.Replace` の失敗）は今のまま。
  - pin の file の既定の path は相対（`UserSettings/OSMContentPin.json`）で、Editor の作業 directory が project の root であることに依る（選んだ base の記録と同じ前提）。
- 監査できなかった範囲:
  - Unity のテストと E 系列を自分で走らせていない（再実行は必須でない）。全 EditMode の tree が head と本書だけ違うことは、bundle の `head.txt` と git の差分でだけ確かめた。
  - `JsonUtility` が型の違う `pins` や未知の key をどう読むか（P1）は確かめていない。
  - `unity.log`（約 12 MB）と Editor の log は全文を読まず、crash の行と照合に要る行を検索で見た。crash の行は見つからなかった。
  - diff の外の code（`PlayEntryTransaction`・`ContentAcquireRequests`・Framework の `ContentAcquisition`）は読んでいない。それらの契約は凍結版の本書の §1・§2.8 の記述と、変えていないことと、既存の test が通ることに依った。
- 独立性: 独立性制約あり（owner 受容）。AI 担当の C' は B・C と異なる model を最低条件とするが、担当は Phase B と同じ model（Anthropic の Claude Opus 5.5）で、この条件を満たさない（§5 の予約の「Anthropic の Claude の未関与の新しい session（独立性制約あり）」、§0 の担当の運用の owner の決定に当たる）。新しい session で、入力は blind bundle だけ。強化条件は risk `normal` なので当たらない。
- 発見 C / 判定 C 結論の事前閲覧・設計実装への関与: 監査を終えるまで、PR・可変の本書・§7・判定 C の evidence bundle とその案内を読んでいない。blind bundle の §6 には差し戻しの B が書いた C1・J1 の名前と直し方の根拠があった（P4）。監査の後、この記録を書くために本書の §0・§2.7・§8 を読んだ（§0 の status は判定 C の結論を含む）。設計・実装には関与していない。
- 担当・モデル: C' の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。Phase A・B・差し戻しの B・発見 C・判定 C の session ではないが、Phase B と同じ model なので独立性制約あり（owner 受容））。cursor-agent と Codex は使っていない。

### 2 巡目（最終 C'、2026-12-02）

- 担当方式（人間 / AI）: AI。
- 種別と巡: 最終 C'、2 巡目（高コスト証拠が無いので暫定 C' は無い）。前巡の head `9cf79bd2` から head `3d969abb` への修正差分を中心に監査した。
- 受け取った決定記録の版: なし（bundle の README のとおり、1 巡目の C' の指摘への人間の裁定の記録は無い）。
- 使用した blind audit bundle の取得案内・状態（§0 と同じ案内）: `handoff-guides` の task 名の folder の `cprime-blind-r2.md`（同じ folder の他の案内は読んでいない）。C' の session で `fetch` した: `passed`。MANIFEST の file は SHA-256 が全て一致し、34 file を受け取った。README の base `cde54c45`・head `3d969abb` は、起動指示の commit `c3c76e15`（HEAD と一致、clean）の祖先で、`3d969abb..c3c76e15` の差は本書だけ。bundle の `fixed/base-head.patch`・`fixed/prev-head.patch` は repo の `git diff --binary --no-renames` の出力と byte で一致し、`phase-a/` の本書は `0eea63f1` の blob と byte で一致した。受け手の session での取得と閲覧を確かめた（README・凍結版の本書・§6・2 つの patch・`results.xml`・offline の出力・zip の全体）。
- 確認範囲・方法:
  - 入力: blind bundle の中身だけ（凍結版の本書の §0〜§5、§6 の差し戻しの B（4 巡目）の節、`prev-head.patch` の全文、raw の file）。PR、可変の本書、§7、他の取得案内、`TestResults/` は監査を終えるまで読んでいない。repo の code は head の `ContentPinFile.cs` の全体と、その呼び手（`ContentAcquireLauncher.TakeSnapshot`・`Start`、`PlayEntryInterceptor.CollectFacts`、`PlayEntryTransaction.TryCollect`、`PlayEntryDecision.EntryFailed`）、asmdef と生成された csproj の `System.Text.Json` の参照を読んだ。テストと E 系列は再実行していない（必須でない）。
  - 修正差分（`ContentPinFile.cs`・`ContentPinFileTests.cs` の 2 file）: `JsonUtility` と独自の走査を消し、本文を `JsonDocument` の 1 回の解釈で読む。最上位が object、`version` がちょうど 1 つで整数の 1、`pins` がちょうど 1 つで配列、要素が object、4 つの値が文字列、の検査を読み、D-2 の形・D-3 の拒否（`Unreadable` → `RequirePin` が投げて既存の `Refused`／`Failed`）・責務配置・公開面を変えていないことを確かめた。asmdef の差分は無い（`overrideReferences: false`。compile の参照は Unity の `BCLExtensions` の `System.Text.Json`）。変えた `.cs` は先頭が `#nullable enable`、`record`・`Task.Delay`・`Thread.Sleep` は無く、`ContentPinFile` に file を書く API は無い。
  - 前巡の指摘の解消: P1（`pins` の key の書き違い・配列でない file を pin なしと読む）は解消した。head の `ContentPinFileTests` の `PinsKeyMissing`・`PinsNull`・`PinsKeyInOtherCase`・`PinsKeyMisspelled`・`MisspelledPinsKey_WithAnEntryForTheDeclaration_IsUnreadable_NotNoPin` などが読めない pin を期待し、全 EditMode の XML で全て `Passed`。P2・P3 は修正差分の外で、今のまま（移送のまま）。P4 は下の Q3 のとおり、この巡の §6 にも同じ性質の記述がある。
  - AC7: `results.xml` の root `Passed`・total 3093・passed 3033・failed 0・inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx`。§5 の既知の受容 (2)）・skipped 35。`ContentPinFileTests` 68 case・`ContentAcquireLauncherTests` 49・`PlayEntryCandidatesTests` 26・`PlayEntryAcquisitionTransactionTests` 53・`PlayEntryDecisionTests` 49 は全て `Passed`。`unity.log` に `error CS` の行は無い。tree は `84f81335`（head からの差は本書だけ）。
  - AC8・機械検査: offline の 3 suite は exit 0（Scenario 25・ScenarioDriver 19・ScenarioUnity 29、failed 0）。contract-audit は errors 0、docs-audit は errors 0（warning 3 は HANDOFF の harvest の催促）。AC5 の `unity/Assets/OneStarMaker` の diffstat は空。
  - AC6（E 系列）: zip の run の root `s43d-jc4` に対し、§5 の表の全行を照合する script を自分で書いて実行した。期待は P1・P2 の `last-result.json` の `identity`・`manifestSha256` だけから導いた（R1 と R2、D1 と D2 は別の値）。41 項目すべて一致（E1〜E4 の取得・記録・record・overlay・Title の load、E5 (a)〜(d) の拒否と理由の path、cache と記録の前後の一致、`r-missing` の不在、E6 (a)(b) の `Joined`・`Canceled`・「設定が変わった」・2 回目の R2 の Play・R1 で入った record が無いこと、E7 の `Request`・R1・LAN の `bytesOrigin`・Play・依頼の file の消去）。S2（E1 の overlay root 0）と S4（E3 の root 1 以上、E4 の 0）は成立。E7 の Play の record の取得の欄は空で、合流は観測していない（§5 の表の規定どおり revision の項目だけで合否を持つ）。
- 判定: **現在の問いを阻害する指摘が 1 件（Q1）。** §2.7 の NO-GO の条件（N のどれかを破る順序が示された）に当たる。B と C の差し戻しは 4 巡で上限に達しているので、B へ戻さず owner に返す（§0 の停止規則）。
- 現在の問いを阻害する findings（違反する凍結済み条件 / 常時契約を併記）:
  - **Q1（pin の file の値の不正な surrogate の escape で、pin の読みが例外を漏らす）:** 違反する条件: N4 の「pin の読みは例外を漏らさない」、AC4 の「`ContentPinFile` の読みは例外を漏らさず読めない理由を返し、`CollectFacts` と `Select` は例外を出さない」、S3・D-3 の「pin の file が読めない時は、record の拒否の理由に読めない理由と file の path が出る」。修正差分（O3）が入れた経路で、`Parse` は `JsonDocument.Parse` の `JsonException` だけを捕まえるが、`JsonElement.GetString()` は対にならない surrogate の escape（例 `"\ud800"`、`"\udc00"`）の文字列で `InvalidOperationException` を投げ、`Parse` と `Read` の外へ漏れる。`JsonDocument.Parse` はこの escape を構文として受け入れる（RFC 8259 も構文としては許す）。file は ASCII なので `Read` の UTF-8 の厳格な decode も通る。
    - 違反に至る順序: (1) Y の `UserSettings/OSMContentPin.json` を `{"version":1,"pins":[{"contentSet":"spring-full","target":"StandaloneWindows64-Player","revision":"\ud800","manifestSha256":"<小文字 64 字の hex>"}]}` にする（`\ud800` は 6 文字の escape のまま。他の contentSet の entry の値でも同じ）。(2) 経路 Built で Play を押す → `CollectFacts` の `ContentPinFile.Read` が投げる → `PlayEntryTransaction.TryCollect` が捕まえて rule `EntryFailed`、理由は `Could not read the Editor state: Cannot read incomplete UTF-16 JSON text as string with missing low surrogate.` で、pin の file の path が無く、rule は `NoVerifiedCandidate` でない。(3) 「Acquire content」を押す → `TakeSnapshot` が投げ、public の `Start()` は `Failed` になるが、`reason` は同じ例外の文で pin の file の path が無い（AC2・E5 (a) が求める path を欠く）。どちらも Play に入らず head も取らない（fail-closed は保たれる）が、上の 3 つの条件の文言に反する。
    - 一次証拠: head の `ContentPinFile.cs` の `Parse`（`catch (JsonException …)` だけ）と `EntryString` の `element.GetString()`。この session で、head の `ContentPinFile.cs` を .NET 8 の console に写して `Parse` を呼び（`ContentPin` は stub）、値に `\ud800` を持つ entry で `InvalidOperationException` が漏れることを確かめた。Unity が読みうる 2 つの実装の DLL（`D:\UnityEditor\6000.6.9f1\Editor\Data\BCLExtensions\runtime\netstandard2.1\System.Text.Json.dll`（8.0.18）と、`unity/Assets/Packages/System.Text.Json.8.0.5/lib/netstandard2.0/System.Text.Json.dll`（8.0.10））を別の AssemblyLoadContext に読み、`{"revision":"\ud800"}` と `{"revision":"\udc00x"}` の `GetString()` が両方とも `InvalidOperationException` を投げることを確かめた（escape した key の `NameEquals` はこの 2 つの DLL では投げず、偽を返す）。Unity の Mono の上では走らせていない。
    - 直し方の要件（担当の決定。owner が差し戻しを認めた時の B の入力）: `Parse` の中で値の文字列を取り出す所（`EntryString` の `GetString()`）の `InvalidOperationException` を、`at + "." + name + " is not a valid string"` のような理由つきの `Unreadable` にする（path は既存の `Unreadable` が載せる）。`Parse` の全体を `catch (Exception)` で包む書き方は採らない（他の欠陥を隠す）。`ContentPinFileTests` に、宣言の entry と他の contentSet の entry の値に `\ud800` と `\udc00` を持つ case（読めない pin、理由に path、例外を漏らさない）を足す。変えるのは `ContentPinFile.cs` と `ContentPinFileTests.cs` だけ。その後は §5 と既存の取り決めのとおり（発見 C、判定 C の判定必須テストの全件、同じ head の 2 つの bundle、C' の 3 巡目）。
- 後続スライスへ移送する findings（どれも凍結済みの条件・常時契約に違反しない。根拠を併記）:
  - Q2（pin の file の読みの依存の記録）: §3 の責務マップは `ContentPinFile` の依存を `JsonUtility` と書く（凍結の本文）が、head は `System.Text.Json` を使う。compile の参照は Unity の `BCLExtensions` の targeting pack で、`unity/Assets/Packages` にも NuGet の `System.Text.Json`（8.0.5、実体の版は 8.0.10）があり、実行時にどちらが読まれるかは確かめていない。asmdef の参照は変えておらず（`overrideReferences: false`）、AGENTS.md の「asmdef 参照の追加は設計判断」に当たらないので阻害ではない。移送先: Phase D の harvest（18 章の pin の file の節に、読み手が `System.Text.Json` の既定の options の 1 回の解釈であることを書く）。
  - Q3（test の注釈が HANDOFF の節を指す。前巡の P4 と同じ性質）: head の `ContentPinFileTests.MisspelledPinsKey_WithAnEntryForTheDeclaration_IsUnreadable_NotNoPin` の注釈は「§8 の P1 の例」と本書の節を指し、本書は Phase D で削除されるので参照が切れる。また、この巡の blind bundle の §6 は、差し戻しの B（3・4 巡目）の節に owner のレビューの指摘の名前（O2・O3）と発見 C の指摘の名前（C4-1）を持つ。凍結済み条件・常時契約ではないので阻害ではない。移送先: Phase D の harvest（注釈を本書に依らない文にする）と workflow の文書（前巡の P4 と同じ）。
- 残存リスク:
  - Q1 は fail-closed のまま（Play に入らない、head を取らない、cache と記録に触れない）で、利用者に見える害は理由の文の path の欠落と rule の違いに留まる。対にならない surrogate の escape を書く pin の書き手は稀だが、他の contentSet の entry に 1 つあるだけで当たる。
  - E 系列は同じ PC の 1 台・各 case 1 回、LAN は loopback の模擬の server。今回の E7 は Play を押した時に取得が走っていたと記録されたが、Play の record の取得の欄は空で、合流は観測していない（1 巡目の run では観測した）。D-8 のとおり、別の machine・改行・`Library` の互換は示さない。
  - P2 の batch の Unity は publish と head の書き込みの後に外から止めた（note。note の `process gone after: False` は停止の直後の観測で、その後の消滅は note に書かれていない）。P1 の batch は外から止めていない。
  - 前巡の P2・P3 と、D-15 で直さないと決めた項目は今のまま。
- 監査できなかった範囲:
  - Unity のテストと E 系列を自分で走らせていない（再実行は必須でない）。Q1 は Unity の Mono の上で走らせておらず、同じ library の 2 つの DLL を .NET 8 の上で読んで確かめた。
  - 実行時に Unity が `System.Text.Json` のどちらの DLL を読むかは確かめていない（どちらでも Q1 は同じ）。
  - 修正差分の外の code（base..head の他の 14 file）は 1 巡目が全体を監査した範囲として、今回は Q1 の呼び手の経路の外を読み直していない。`unity.log`（約 12 MB）と Editor の log は全文を読まず、検索で見た。
- 独立性: 独立性制約あり（owner 受容）。AI 担当の C' は B・C と異なる model を最低条件とするが、担当は Phase B と同じ model（Anthropic の Claude Opus 5.5）で、この条件を満たさない（§0 の担当の運用の owner の決定に当たる）。新しい session で、入力は blind bundle だけ。強化条件は risk `normal` なので当たらない。
- 発見 C / 判定 C 結論の事前閲覧・設計実装への関与: 監査を終えるまで、PR・可変の本書・§7・判定 C の evidence bundle とその案内を読んでいない。blind bundle の §6 と head の test の注釈には O2・O3・C4-1・「§8 の P1」の名前があった（Q3）。監査の後、この記録を書くために本書の §0・§2.7・§8 を読んだ（§0 の status は判定 C の結論を含む）。設計・実装には関与していない。
- 担当・モデル: C' の 2 巡目の担当（Claude Code の CLI の非対話 session。Anthropic、Claude Opus 5.5。Phase A・B・差し戻しの B・発見 C・判定 C・C' の 1 巡目の session ではないが、Phase B と同じ model なので独立性制約あり（owner 受容））。cursor-agent と Codex は使っていない。他の担当は起こしていない。

## 9. Phase D

リポジトリルートの `.agents/skills/osm-workflow/references/review-evidence.md` の「Phase D の保存・引渡し確認」に従う。以下は公開可能な要約だけを記録し、内部台帳や機微なpathをこのtracked文書へ転記しない。実際の取得案内は次の担当が利用できる既存の引渡し先に残す。

- C / C' の突合:
- マージ判断:
- 必要なEvidenceの保存・取得・必須内容の閲覧確認（同一bundleの確認済み結果は再利用）:
- 取得案内の引渡し確認（削除予定worktreeだけに残さない）:
- harvest:
- 削除確認:
- 通常のtask終了・後始末の状態と未完了事項:
