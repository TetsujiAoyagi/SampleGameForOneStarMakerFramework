# 記録の無い base の上書きの計画（S4-3d-3、`CONTENT_OVERLAY_NO_RECORD_BASE`）

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。空欄を保存済み・引渡し済みと扱わない。

- type: `slice`
- status: `D`（revision 2 の判定 C は GO、全回帰ゲートは通過（既知の失敗 9 件を受容。§7 の「全回帰ゲート（revision 2）」）。owner のマージ判断待ち。発見 C（修正差分・B 適応の修正差分）はどちらも阻害の指摘なし。revision 1 は判定 C の GO と全回帰ゲートの通過まで進んだが、外部実装レビューの P1 で凍結条件 I4・AC10 (d) の誤りが分かり、Phase A へ戻した。§5.1）
- branch: `claude/s4-3d-3-no-record-base-plan`（PR の base は `develop`）
- implementation base commit: `26f112ef`（`develop` の head、2026-12-12。本書の code の読みは全てこの base。revision 2 の読みは revision 1 の implementation head `90ceaced` の code）
- implementation head commit: `bbf8e36b1b5fb08e8f31679e530d6e1498145841`
- A3 凍結記録: revision 1 は owner（root）が 2026-12-12 に凍結した。根拠: 外部計画レビュー 2 巡目（PR #284 のコメント、修正差分 `43ef1731..16c8fdac`）が阻害なし・凍結可とし、owner が同日にこの session で「凍結しよ」と指示した。2 巡目の非阻害の文書整合の指摘 4 点（§5.1）は凍結版に反映した。revision 2 は owner（root）が 2026-12-13 に凍結した。根拠: 外部実装レビュー（PR #284、読んだ head `90ceaced`）の P1 を反映した A3 統合案（commit `7f0dec1f`、変えた凍結条件は §5.1 の「revision 2」）を、owner が同日にこの session で「凍結しよ」と指示した。次担当は Phase B（修正差分）
- risk: `normal`（public の enum に値を足さない。public の型・member を足さず、既存の member の値の意味を §2 の範囲で広げるだけ。§2「本文へ転記した実装制約」の 1。revision 2 も private の分類の確定の順と文だけで、この判断を変えない）
- owner: root（依頼者）
- created: 2026-12-12
- expires: 2027-02-28、または Phase D の harvest の時
- harvest to: `unity/Assets/Docs/Architecture/18-asset-description.md`「上書きの build と逆引き（現況）」の「検出に現れないもの」と「書く条件」の最後の文、`35-declared-play-path.md`「作り直せない root」と「既知の制約」の (1)、`docs/handoff/PLAY_CONTENT_RESOLUTION_PROGRAM.md` §8 の S4-3d-3 の行と「S4-3d から移送した入力」の S4-3d-3 の項
- Phase A snapshot の取得案内・状態: 該当なし（Git の外の補助 file を持たない。判定 C の照合 script も高コスト証拠も無い）
- Phase B result snapshot の取得案内・状態: 該当なし（Git の外の補助 file を持たない。T1 の XML・log・step は実装担当の手元にだけあり、判定 C は自分の限定 run を取る）
- evidence bundle の取得案内・状態: 以下は revision 1 の head の証拠で、revision 2 の最終 head へは再利用しない（§5「revision 2 の再検証」）。判定 C の evidence bundle 1（head `6eeece02` の限定 run と P1〜P11 の run、task `s4-3d-3`）は ローカル固定済み（未昇格）。取得案内は git 管理外の取得案内の置き場の `s4-3d-3/s43d3-judge-evidence-guide.md`（main checkout の置き場）。判定 C の判断担当が別 process の fetch と必須 file の閲覧を確かめた。別 session の取得の確認は未実施。revision 2 の判定 C の evidence bundle 2（head `1ecaada2` の限定 run と P1〜P18 の run、head `171eea7a` の P13 の取り直しの run、task `s4-3d-3-r2`）は ローカル固定済み（未昇格）で、取得案内は同じ置き場の `s4-3d-3/s43d3-judge-rev2-evidence-guide.md`。判断担当が別 process の fetch と必須 file の閲覧を確かめた。別 session の取得の確認は未実施。revision 2 の全回帰ゲートの Evidence（head `19995c55` のゲートの run と切り分けの run、task `s4-3d-3-r2`、判定 C の bundle とは別）は ローカル固定済み（未昇格）で、取得案内は同じ置き場の `s4-3d-3/s43d3-full-regression-gate-rev2-evidence-guide.md`。判断担当が別 process の fetch と必須 file の閲覧を確かめた。別 session の取得の確認は未実施。revision 1 の全回帰ゲートの Evidence（head `4d60106a` の run、判定 C の bundle とは別）も ローカル固定済み（未昇格）で、取得案内は同じ置き場の `s4-3d-3/s43d3-full-regression-gate-evidence-guide.md`。判断担当が別 process の fetch と必須 file の閲覧を確かめた。別 session の取得の確認は未実施
- C' blind bundle の取得案内・状態: 該当なし（`risk: normal` で独立レビューと証拠の監査を省く。§5）
- 引継ぎ票:
  - 次の Phase・役割: Phase D（owner のマージ判断）。revision 2 の判定 C は GO、全回帰ゲートは通過（既知の失敗 9 件を受容。§7 の「全回帰ゲート（revision 2）」）。`risk: normal` なので独立レビューと証拠の監査は省いた。
  - 次の作業: owner が §7 の revision 2 の判定 C と全回帰ゲートの記録（受容した失敗を含む）を読んでマージを判断する。マージの前に、`review-evidence.md` の「Phase D の保存・引渡し確認」（task `s4-3d-3` と `s4-3d-3-r2` の Evidence の取得案内の引渡しと、別 session の取得・閲覧の確認、Evidence の日次清掃 job の `schedule status`）、状態ブロックと本文の要約が最終 head と一致することの確認、harvest（§0 の harvest to に加え、受容した失敗の既知の課題を `docs/handoff/PLAY_CONTENT_RESOLUTION_PROGRAM.md` の未解決の入力に足す。§7）と HANDOFF の削除、task `s4-3d-3` と `s4-3d-3-r2` の通常の終了を行う。通過の後に head が変わったら、`flow.md` の「通過の後に head が変わった時」で流し直しの要否を決める（文書と HANDOFF だけなら流し直さない）。
  - 読む範囲: §0、§7（revision 2 の判定 C と全回帰ゲート）、§9。
  - 必要な権限: owner のマージ判断。Artifact Storage の通常操作（fetch・schedule status）。
  - 停止規則: マージは owner が決める。担当は owner の判断を待つ。
  - 引き渡さないもの: なし（C' は省いた）。
  - 夜間の進行（2026-12-12〜13、owner が寝ている間）: owner は答えられない。各担当は確認を求めず、各 Phase の停止規則で止まる。担当は他の担当を起こさない（起こすのは進行役）。push、PR の状態ブロック、外部実装レビューへの回答と依頼文は進行役が行う。工程は B（修正差分）→ 発見 C（修正差分）→ 判定 C（実行担当と判断担当を別の session）まで。owner は全回帰ゲートの前に外部実装レビューをもう一度頼むと決めた（2026-12-13）ので、判定 C の GO の後、進行役が依頼文を置いて owner に知らせ、所見が届いて未解決の阻害の指摘が無くなるまで全回帰ゲートを流さない（flow.md「全回帰ゲート」の外部実装レビューの条件）。

## 1. 目的と対象外

- 目的: 閉包の記録の無い base（`sourceClosure` の欄なし・版 0・未対応の版・壊れている）に手元の編集を重ねる Editor の Play で、手元の計画が base の root の一覧から「base にある root」と「base に無い root」を見分け、base に無い root を、source が揃っていれば編集が無くても上書きに入れ、source が欠けていれば「base にも上書きにも無い」と示す。base より古い checkout で手元に無い file がある時、その原因が部分 checkout だけではないことも示す。
- 利用者: Built + local edits の経路で Play する開発者のうち、閉包の記録の無い base を pin した人（manifest が上限を超えて記録が版 0 になった大きな base、記録を書く前の publish、知らない版の記録を持つ base）と、pin した base より古い checkout で作業する人。
- 対象外:
  - 閉包の記録が manifest の上限を超える規模の置き場（別の file）と実データでの大きさ。program の S4-3d-3 の行は「一緒にするかを owner が決める」と書くが、実データの集計が無く、置き場の形は計画の側の見分けと独立に変わる（下の「スライス分割の判断」）。program の「S4-0 の A1 が振り分けた入力」の S4 の項のまま残す。
  - 記録が「あり」の分岐で、要求の表現から `Full` への fallback で base から載る root（例: base に K/Full だけがあり、手元は K/Whitebox）を `NotInBase` と示すこと。記録の無い base の分岐はこのスライスで fallback を診断に使う（§2 の制約 3）が、記録が「あり」の分岐の比べ方は変えない（I3）。program §10 の U11 に足す。記録が「あり」の分岐で、手元で足した root（例: A/Full）が上書きに入り、同じ logical key の欠けた別の表現の root（A/Whitebox）が理由 `NotInBase` になる組（実行時は上書きの `Full` へ fallback して載る）も同じ性質で、同じく U11 に足す（revision 2 で記録の無い分岐だけ直す。外部実装レビューも記録が「あり」の分岐は求めていない）。
  - 記録の無い base で、logical key が同じまま別の既にある asset を指すようにした root（root の GUID の付け替え）の検出。manifest の `index` は GUID を持たず、`sourceFiles` は path と hash だけなので、記録が無いと見分ける材料が無い（今と同じく base の版で載る。§2 の不変条件 I2 の「探索した境界」）。所有する後続は無く、program §10 の U11 に足す。
  - 削除と未 checkout の区別、base より新しい file と未 checkout の file の区別（VCS の adapter。S5）。
  - 作り直せない root がある時に Play を止めるか（S3-4b が「止めずに Play に入り、毎回示す」と決めた。このスライスは変えない）。
  - `ContentOverlayUnbuildableReason` に値を足すこと（足すなら `risk: high`。下の「本文へ転記した実装制約」の 1）。
  - 記録が「あり」の base の分類、検出（`ContentOverlayEditDetection`）、再利用の鍵、起動の組（`ContentUnitOverlayRequirement`）の規則。
- 現況（base `26f112ef`、code から）:
  - 計画の芯（`ContentOverlayPlanner.Classify`）は、記録が「あり」なら、記録の root の集合に無い selected の root を `notInBase` にして、編集が無くても上書きに入れ、source が欠ければ理由 `NotInBase` にする。記録が「あり」でない（`Missing`・`Unsupported`・`Invalid`）と `notInBase` は常に偽で、次の 2 つが起きる。
    - (a) base に無い root でも、閉包の file が全て `sourceFiles` にあって hash が同じなら編集が 0 件で、上書きに入らない。Play ではその root の要求が解決の失敗になる（古い版は出ない）。例: 既にある prefab を root として宣言に足した。今の test `Plan_WithoutRecord_RootAddedLocally_EntersOnlyThroughItsNewFiles` は、新しい file を持つ root だけが `Added` の編集で上書きに入る（`NotInBase` は偽）ことを確かめている。
    - (b) base に無い root で source が欠けると、理由は `RecordMissing`・`RecordUnsupported`・`RecordInvalid`（記録が無いので見分けられない）になる。SampleGame の Console の組は `Undetermined`（「base の版で載るか、要求で失敗する」）で、実際は要求で失敗する。
  - base の root の一覧は、記録の状態と別に読める。目的 build の base は `transport.json` の欄 `index`（`ContentPurposeIndex.Read` が上限・digest・UTF-8 の JSON を確かめ、状態は `Indexed`・`NoIndex`（欄なしか版 0）・`UnsupportedIndex`・`Invalid`）。計画は `ReadBase` で既に `ContentPurposeIndex.Read` を呼び、`Invalid` なら計画ごと止める。entry は logical key・kind・表現の 3 つで、GUID を持たない。単位に分けた base は revision の索引（`revision.json`。索引の digest で照合済み）の単位ごとの `Roots` が常にある。`ContentUnitBaseRecord` の `index` の和は、索引の root の和と違えば記録を `Invalid` にするが、この検査は単位の記録の `Invalid`・`Unsupported`・`Missing` の早期の return の後にだけ走るので、記録の和が「あり」でない全ての状態で和の `index` は検証されていない（単位の記録は索引の digest で固定されるので、ずれるのは publisher の不具合の時だけ）。
  - 記録の書く条件（18 章「書く条件」）: 索引が版 1 の時だけ記録の版 1 を書く。上限を超えた manifest は記録を版 0 にして publish する。よって「記録が無く索引がある」base は、上限を超えた base、記録を書く前（2026-11-22 より前）の publish、記録が未対応・壊れている base で、「索引も無い」base は索引を記録しない古い outcome の publish だけである。
  - base より古い checkout（35 章「既知の制約」の (1)）: pin した base で root R が新しい asset X を参照すると、X の GUID は手元で解決せず、R は記録の閉包に解決しない asset を持つので、R が編集の影響を受ける時（古い checkout では R 自身の差が `Changed` に出る）は `SourceAbsent`（base の版で載る）になる（影響を受けなければどこにも出ない。既存の test `Plan_SourceAbsentRootWithoutEditsInItsRecordClosure_AppearsNowhere`）。Console の組は `LoadsFromBase` で、文は「編集が効くが checkout から作り直せない」だけを言い、手元に無い file の原因を部分 checkout に読ませる。計画は、X が checkout に無いのか、checkout より新しいのかを手元の情報だけで区別できない（VCS が要る）。
- UC ごとの利用者の入力:

  | UC | 利用者が選ぶ・入れるもの | 機械が決めるもの | 誰がいつ | 目的からの正当化 |
  |---|---|---|---|---|
  | Built + local edits の Play（記録の無い base） | 増やさない（経路の選択と pin は既存） | base の root の一覧（目的 build は manifest の `index`、単位の base は revision の索引）、root ごとの「base にある・無い」 | 自動導出（計画の時） | 目的は「計画が見分ける」で、開発者に root の所属を入れさせない |
  | 作り直せない root の確認 | 増やさない（読むだけ） | Console の組の文 | 既定値（host の文） | 手元に無い file の原因を誤って 1 つに読ませないため |

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 閉包の記録の無い base で、計画は base の root の一覧（目的 build は manifest の `index`、単位の base は revision の索引）から、selected の root ごとに「完全一致の entry がある」「`Full` への fallback でだけ解決できる」「どちらでもない」を見分け、完全一致の無い root を source が揃えば編集が無くても上書きに入れ、どちらでもなく今回の上書きに入る root にも実行時の規則で当たらない root を source が欠ければ理由 `NotInBase` にし、それ以外の欠けた root を記録の無いことによる理由に残せるか（他の供給元が届ける root は今の分類の順のまま）。
- 進める最低条件:
  - 不変条件:
    - **I1 base に無い root を「base から載るかもしれない」と示さない。** 記録の無い base で base の一覧が読め、一覧のどの entry にも実行時の解決の規則（実効の表現の完全一致と、`Full` への fallback）で当たらず、今回の上書きに入る root にも同じ規則で当たらない（I4）と分かった selected の root（他の供給元が届ける root を除く。I4 の後の注）は、作り直せない理由を `RecordMissing`・`RecordUnsupported`・`RecordInvalid`・`SourceAbsent` のどれにもせず、上書きに入らない限り理由 `NotInBase` で示す。（revision 2 で「今回の上書きに入る root にも」を足した。上書きの `Full` へ fallback して載る欠けた root は記録の無いことによる理由のままで、その組の文は E4 (ii) が上書きの版で載る場合も覆う。）
      - 崩しうる経路: `Classify` の `notInBase = present && root.Record == null`（記録が無いと偽）と `Reason(record.State, root.Record != null)`（記録が無いと状態だけで理由が決まる）。`affected` が `edits.Count != 0 || notInBase || (!present && sourceAbsent)` なので、source の揃った編集 0 件の root は分類に入らない。単位の overload が目的 build と違う一覧を渡す経路（`ContentUnitBaseRecord` の `index` の和を `Invalid` の記録でも使う）。kind が分からない root（root の GUID が手元で解決せず path が無い。記録も無いので kind は空）の一覧との突き合わせ。SampleGame の `PlayEntryOverlay.GroupOf` が理由の名前から組を決める経路（`NotInBase` は `FailsOnRequest`）。
      - 探索した境界: `ContentOverlayPlanner`（両方の overload と `Core`・`ReadBase`・`LocalRoots`・`Classify`・`Reason`）、`ContentOverlayEditDetection`、`ContentOverlayPlan`、`ContentSourceClosureRecord.Read`、`ContentUnitBaseRecord.Create`、`ContentUnitOverlayRequirement.Derive`、`ContentPurposeIndex` の状態、`PlayEntryOverlay` の組と Console の文。
      - 未確認の箇所: なし。Play の入口の窓（`PlayEntryWindow.cs`）は組の名前、`GroupMessage(group)`、理由の名前を出すだけなので（A2 で確かめた）、E4 の文の変更はそのまま窓にも出て、追加の変更は要らない。
    - **I2 一覧が使えない時と曖昧な時に、今の答えより楽観にしない。** 目的 build の base の `index` が `NoIndex`・`UnsupportedIndex` の時、計画の答え（上書きに入る root、作り直せない root と理由、状態）は base `26f112ef` と同じである。一覧と root の突き合わせが曖昧な時（下の受け入れ条件 AC7 の kind の分からない root で、同じ logical key と表現の entry がある時）は「base にある」と扱う。
      - 崩しうる経路: `NoIndex` の空の `Entries` を「一覧は空」と読み、全ての root を base に無いとする。`UnsupportedIndex` の entry を読む。kind が空の root を kind まで比べて「無い」とする。表現を生の値で比べ、旧 build の未タグの entry（表現 `""`）と手元の `Full` を別とする（実行時の解決は両方を `Full` として同じに扱う。A2 の中-1）。
      - 探索した境界: I1 と同じ。
      - 未確認の箇所: logical key が同じまま GUID を付け替えた root（§1 の対象外）。一覧では「ある」になり、今と同じ答え（編集が 0 件なら base の版で載る）になる。I2 はこれを変えないことを求め、直すことは求めない。
    - **I3 記録が「あり」の base と、base にある root の分類を変えない。** 記録が「あり」の base の計画は base と同じ答えを返す。記録の無い base で、一覧にある root の扱い（source が欠ければ編集が 0 件でも記録の無いことによる理由の作り直せない root、揃っていれば `sourceFiles` との path の比較）は今のまま。
      - 崩しうる経路: 一覧の見分けを記録が「あり」の分岐にも当てる（記録の root の集合と `index` は値の規則で等しいが、記録は GUID も比べる）。一覧にある欠けた root を「編集が 0 件だから」と外す。
      - 探索した境界: I1 と同じ。
      - 未確認の箇所: なし。
    - **I4 base か今回の上書きで解決できうる root を「要求で失敗する」と示さない。** 記録の無い base で、source の欠けた selected の root は、次のどちらかに当たれば理由 `NotInBase` にしない（記録の無いことによる理由のまま。Console の組は `Undetermined`）: (i) 一覧の entry に完全一致はしないが `Full` への fallback で当たる（例: 一覧に K/Object/Full だけがあり、手元は K/Object/Whitebox）、(ii) 今回の計画で上書きに入る root（`OverlayRoots`）のどれかに、同じ実行時の規則（完全一致と、欠けた root の実効の表現が `Full` でない時の `Full` への fallback）で当たる（例: 一覧に A が無く、A/Full は source が揃って上書きに入り、A/Whitebox が欠ける。実行時は上書きの A/Full へ fallback する）。上書きの root との突き合わせは、欠けた root の kind が分かれば kind まで比べ、分からなければ（root の file が無い等）logical key と実効の表現だけで比べる（保守的に「当たる」側へ倒す）。source が揃っていれば、base に完全一致の entry が無いので上書きに入れる（I1 と E1。Whitebox を作れるのに base の `Full` で済ませない。上書きに入れるかの判断は revision 2 でも変えない）。（revision 2 で (ii) を足した。revision 1 は (i) だけを書き、AC10 (d) が (ii) の root を `NotInBase` と固定していた。）
      - 崩しうる経路: 「完全一致の entry がある」（source が揃った時に上書きへ入れるかの判断）と「要求が base で解決できる」（欠けた時の診断）を 1 つの判断にまとめる。完全一致だけで診断すると fallback で載る root を `FailsOnRequest` と断定し、fallback の一致で上書きの判断もすると作れる Whitebox を上書きに入れない。kind が分からない root で fallback を kind まで比べる。欠けた root の理由を base の一覧だけで決め、今回の上書きに入る root を見ない（revision 1 の実装 `90ceaced` の `Classify` の `reason`）。上書きの集合の代わりに selected（宣言）の root を見る（source の欠けた `Full` の root は上書きに入らないので、その root に fallback できる事にはならない）。分類の loop の途中で、その時点までに上書きに入った root だけを見る（`LocalRoots` は stable key の ordinal 順なので、欠けた root が同じ logical key の `Full` より先に来ると見落とす）。
      - 探索した境界: I1 と同じ。実行時の規則は `ContentEntryTable.TryResolve`（要求の表現の entry が無い時だけ `Full` へ。表現を指定しない要求は `Full` だけに当たる）と `ContentPurposeIndex.Contains`（同じ規則）。上書きを重ねた登録の解決は `ContentDirectoryLayers` の `ResolveWithOverlay`（上書きの要求の表現 → base の要求の表現 → 要求が `Full` でなければ上書きの `Full` → base の `Full`）と `ResolveUnitsWithOverlay`（同じ順で、base を key の単位の層に置き換えた物）。どちらも上書きの `Full` を base の `Full` より先に引く。SampleGame の `SampleGameBuildPurposes.SpringFullWhitebox` は `Full` と `Whitebox` を同時に選ぶので、(ii) の組は現実に起きる。
      - 未確認の箇所: 他の供給元（開いている Scene の snapshot）が届ける `Full` の Scene に、欠けた別の表現の Scene の要求が fallback するか。AC11 (c) の凍結した答え（root の file の無い S は `NotInBase`）は変えず、U11 に足す。上書きの entry と native の id が同じ base の entry を影として除く規則（`ContentDirectoryLayers` の影。例: base の K/Full の prefab を手元で別の key K2/Full として宣言して上書きに入れると、欠けた K/Whitebox は一覧の fallback で `Undetermined` と示されるが、実行時は base の K/Full が影で除かれて失敗しうる）も計画は見ない。保守側（`Undetermined`）の誤りで E2 の字面を破らず、`Undetermined` の文の「どちらでもない root は要求で失敗する」に入るので、U11 に足す（A2 の F3）。上書きの build・登録が失敗した時は、計画の答え（理由）ではなく build の失敗として既存の経路で示される。
    - **他の供給元の注（I1・I4・E1・E2 に共通）:** root の file がある Scene で、他の供給元（開いている Scene の snapshot）が届ける logical key の root は、一覧に無くても今の分類の順のまま他の供給元（`Supplied`）に入れ、上書きにも作り直せない root にもしない（依存が欠けていても）。root の file が無い時は他の供給元に逃がさない（今の分類の順）。I1・I4・E1・E2 の保証の対象はこの root を除いた selected の root である。
  - 成立条件:
    - **E1** 記録の無い base（版 0・未対応・壊れている）で一覧が読める時、一覧に完全一致の entry が無く（`Full` への fallback で当たるかに依らず）source の揃った selected の root は、編集が 0 件でも上書きの root（`ContentOverlayPlannedRoot.NotInBase` が真）になる。
    - **E2** 同じ base で、一覧のどの entry にも、今回の上書きに入る root のどれにも（I4 の (ii) の比べ方で）完全一致でも `Full` への fallback でも当たらず source の欠けた selected の root（root の file が無い、または依存だけが手元に無く Unity がその path を返す）は、理由 `NotInBase` の作り直せない root になる。依存だけが欠けて Unity がその path を返さない root（6000.6.9f1 の既定の観測）は欠けが計画に現れず、上書きの root になる（記録が「あり」の base で手元で足した root と同じ既知の制約。harvest で 18 章「検出に現れないもの」に書く）。
    - **E3** 単位に分けた base で記録の和が「あり」でない時、E1・E2 の分類は、同じ root を持つ目的 build の記録の無い base と同じになる。単位の base の一覧は revision の索引の `Roots` の和から取る。
    - **E4** SampleGame の Console の作り直せない root の行は、(i) `LoadsFromBase` の組（理由 `SourceAbsent` と `NotInLocalSelection`）で、checkout から作り直せない理由として、未 checkout と「pin した base が checkout より新しい」の両方を覆い、`NotInLocalSelection`（手元の選択に無い）にも嘘にならない文にし、(ii) `Undetermined` の組で、一覧がある時の意味（base にある root で、編集が効くか分からないまま base の版で載る、または今回の上書きの `Full` へ fallback して上書きの版で載る）と一覧が無い時の意味（base の版で載るか、上書きの版で載るか、要求で失敗する）のどれにも嘘にならない文にする。（revision 2 で「上書きの版で載る」を足した。revision 1 の文「base に無い root は要求で失敗する」は I4 (ii) の root に嘘になる。）
- 受け入れ条件（test は §5 の判定必須の表。名前は Phase B が付け、§6 に記録する。既存の test を名指す行は名前を変えない）:
  - **AC1（E1、I1）** 目的 build の base を記録の版 0・2（未対応）・壊れた記録の 3 通りで、索引の版 1（root A・B・C）で publish し、手元で既にある asset だけを指す root D を宣言に足す（編集なし）。計画の上書きの root は D だけで `NotInBase` が真、`Edits` は空、状態は `BuildRequired`。
    - 不合格の例: D が上書きに無い（今の答え）。D が上書きにあって `NotInBase` が偽。
  - **AC2（E2、I1）** AC1 の base で、(a) D の root の file を消す、(b) D 専用の依存（A・B・C の閉包に無く、base の `sourceFiles` にも無い file。`Put` した後に `Remove` する）だけを消し、Unity がその path を返す（fixture の `ReportMissingDependencies`）。どちらも作り直せない root は D だけで理由 `NotInBase`、状態は `UnbuildableOnly`。
    - 不合格の例: 理由が `RecordMissing`・`RecordUnsupported`・`RecordInvalid`（今の答え）。
  - **AC3（I3）** 記録の無い base で一覧にある root の扱いは今のまま: 既存の `Plan_WithoutUsableRecord_EveryAbsentSelectedRootIsUnbuildable_EvenWithNoEdits`（3 case）と `Plan_WithoutRecord_RootWhoseDependencyUnityReportsMissing_IsUnbuildable` と `Plan_FullCheckout_SameAnswerWithOrWithoutUsableRecord`（4 case）が名前も assert も変えずに通る。
  - **AC4（I2）** 記録の版 0 の base を索引の版 0 と版 2 で publish する（fixture は今の索引を書く形に、版を変える口を足す）。(a) D の root の file を消すと理由は `RecordMissing`、(b) D の source が揃って編集が無いと D は上書きにも作り直せない root にも無い（今の答え。§1 の現況 (a) の既知の制約のまま）。
    - 不合格の例: (a) が `NotInBase`、(b) で D が上書きに入る（一覧が無いのに base に無いと決めた）。
  - **AC5（I3）** 記録が「あり」の base の計画は今のまま。(a) `ContentOverlayPlannerTests` の class の他の test が、AC1・AC2・AC4・AC7・AC9・AC10・AC11・AC5 (b) の新しい test（revision 2 で AC10・AC11 を書き足した。どちらも revision 1 で足した新しい test で、AC10 は revision 2 で直す）と、名前を変える `Plan_WithoutRecord_RootAddedLocally_EntersOnlyThroughItsNewFiles`（下の「本文へ転記した実装制約」の 3）を除き、名前も assert も変えずに通る。名指しの代表は `Plan_RootAddedLocally_GoesToOverlayWithoutEdits_OrIsNotInBaseWhenItsSourceIsAbsent`。加えて (b) 失敗経路の新しい test: 記録が「あり」の base で、記録の root と logical key・kind・表現が同じで GUID だけが違う root を宣言する（編集なし、source は揃う）と、その root は `NotInBase` が真の上書きの root になる（今の答え。一覧は GUID を持たないので、一覧で決めると「base にある」になって上書きから落ちる）。
  - **AC6（E3）** 単位の base（`ContentUnitOverlayPlannerTests` の fixture）で単位 U2 の記録を版 0 にし、既にある asset X（U1 の閉包の asset）を root として宣言に足す（編集なし）。計画の上書きは `X(NotInBase)` を含み、`AssertSameClassification` で記録の版 0 の目的 build の計画と同じ分類、`RequiredBaseUnits` は全ての単位（記録の和が「あり」でない時の今の規則のまま）。(b) 一覧の正本の取り違えを見分ける case: revision の索引の `Roots` は変えずに、単位の記録の `index` から実在する root K を除き、その単位の `sourceClosure` を版 0・版 2・壊れた記録の 3 通りにし、K の root の file を消す（単位の記録の digest は fixture が付け直す。今の fixture は変更の callback の後の `index` から `Roots` を作るので、`Roots` を変更の前の `index` から取る口を足す）。K は revision の索引にあるので理由は記録の無いことによる理由で、test は状態ごとの理由（版 0 は `RecordMissing`、版 2 は `RecordUnsupported`、壊れた記録は `RecordInvalid`）を assert する。`NotInBase` ではない。
  - **AC7（I1、I2）** 記録の版 0・索引の版 1 の base で、root の GUID が手元で解決しない root（kind が分からない）について: (a) 索引に同じ logical key と表現の entry があれば理由は `RecordMissing`、(b) どの kind でも同じ logical key と表現の entry が無ければ理由は `NotInBase`。
    - 不合格の例: (a) が `NotInBase`（kind の空と entry の kind を比べた）。
    - 注: 記録の無い base で root の file が無い root は kind が必ず空なので、AC2 (a) と AC3 の既存の test（B の root の file を消す）も 2 つの値の比較を通る。3 つの値の比較を使うのは root の file がある root だけ。
  - **AC9（I2）** 記録の版 0・索引の版 1 の base で、索引の entry の表現が `""`（旧 build の未タグ）の root K を、手元では表現 `Full` の root として宣言する。(a) K の root の file が無ければ理由は `RecordMissing`（base にある）、(b) source が揃い編集が無ければ K は上書きにも作り直せない root にも無い。
    - 不合格の例: (a) が `NotInBase`、(b) で K が `NotInBase` の上書きの root になる（生の表現を比べた）。
  - **AC10（I4、E1、E2）** 記録の版 0・索引の版 1 の base で、索引に K の entry は表現 `Full` のものだけがあり、手元は K を表現 `Whitebox` の root として宣言する（kind は同じ）。(a) source が揃い編集が無ければ、K は `NotInBase` が真の上書きの root。(b) K 専用の依存だけを消して Unity がその path を返す（kind が分かる）と、理由は `RecordMissing`。(c) K の root の file を消す（kind が分からない）と、理由は `RecordMissing`。(d)（revision 2 で直した）索引に K の entry が 1 つも無く、K/Full も宣言するがその root の file が無い（K/Full は上書きに入らない。base にも上書きにも K の `Full` が無い）同じ宣言で (b)(c) をすると、K/Whitebox の理由は `NotInBase`。上書きの root に K は無い（assert する）。(e)（revision 2 で足した）索引に K の entry が 1 つも無く、K/Full は source が揃い編集が無い（上書きに入る）宣言で、K の `Full` でない別の表現の root W の (b) 依存だけを消す（kind が分かる）、(c) root の file を消す（kind が分からない）。W の表現は `Whitebox` と、stable key が K/Full より ordinal で前に来る表現（例 `Blockout`。`LocalRoots` が W を K/Full より先に見る）の 2 通り（計 4 case）。どの case も上書きの root は K/Full だけで `NotInBase` が真、W は上書きに無く、W の理由は `RecordMissing`（`NotInBase` ではない）。加えて W=`Whitebox` の (b) を記録の版 2 と壊れた記録でも流し、理由は `RecordUnsupported`・`RecordInvalid`（計 6 case）。(f)（revision 2 で足した。A2 の F1）索引に K の entry が 1 つも無く、K/Whitebox の (b) 依存だけを消す（kind が分かる）宣言で、(f1) 上書きに入る同じ key の root が `Full` でない表現の K/Blockout だけ（source が揃い編集なし）、(f2) 上書きに入る同じ key の root が kind の違う K/Full（例: Scene の K/Whitebox に対し Object の K/Full）だけ。どちらも上書きの root はその root だけで、K/Whitebox の理由は `NotInBase`（実行時は上書きにも base にも要求の表現と kind の合う `Full` が無いので失敗する）。
    - 不合格の例: (b)(c) が `NotInBase`（完全一致だけで診断した）。(a) で K が上書きに無い（fallback の一致を上書きの判断にも使った）。(d) が `NotInBase` でない（上書きの集合の代わりに宣言を見た）。(e) が `NotInBase`（上書きを見ない、kind の分からない W を kind まで比べた、loop の途中の上書きだけを見た）。(e) で K/Full が上書きに無い（上書きに入れるかの判断を変えた）。(e) の版 2・壊れた記録が `RecordMissing`（理由を固定した）。(f) が `NotInBase` でない（上書きの root を logical key だけで比べた、kind の分かる root で kind を比べなかった）。
  - **AC11（他の供給元の注）** 記録の版 0・索引の版 1 の base で、索引に無い Scene の root S を宣言し、S の logical key を他の供給元の key に渡す。(a) root の file があり編集が無い、(b) root の file があり S 専用の依存だけが欠けて Unity がその path を返す、のどちらも S は `Supplied` にあり、上書きにも作り直せない root にも無い。(c) S の root の file を消すと、S は理由 `NotInBase` の作り直せない root で、`Supplied` に無い。
  - **AC8（E4）** `PlayEntryOverlay.GroupMessage(LoadsFromBase)` が、checkout から作り直せない理由として未 checkout と「pin した base が checkout より新しい」の両方を言い（手元の選択に無い root にも嘘にならない言い方で）、`GroupMessage(Undetermined)` が「base にある root は base の版で載り、上書きの `Full` へ fallback できる root は上書きの版で載り、どちらでもない root は要求で失敗する」の 3 つを言う（revision 2 で上書きの版を足した。E4 (ii)）。文の言い回しは Phase B が決め、test は 2 つの原因・3 つの結果の語の有無を見る（revision 1 の test `GroupMessages_NameBothCausesForBaseVersion_AndBothOutcomesForUndetermined` は名前と assert を直してよい）。既存の `PlayEntryOverlayTests` と `PlayEntryOverlayRecordTests` は `GroupMessage(...)` で前方一致するので、文を変えても通る。
- ここでは答えない問いと所有する後続:
  - 閉包の記録が上限を超える規模の置き場と実データでの大きさ: program「S4-0 の A1 が振り分けた入力」の S4 の項のまま（受け手の行は実データの集計の後に決める）。
  - 記録の無い base での root の GUID の付け替えの検出: program §10 の U11（所有する後続なし）に足す。
  - base より新しい file と未 checkout の file の区別、削除と未 checkout の区別: S5（VCS の adapter）。program「S4-0 から移送した入力」以降の S5 の項のまま。
  - 索引も無い base（索引を記録しない古い outcome の publish）で手元で足した root を拾うこと: 所有なし（U11）。古い outcome は作り直せば索引を持つ。
  - 記録が「あり」の分岐の `Full` への fallback の診断（base の `Full` と、上書きに入る `Full` の両方）: U11（上の対象外）。
  - 他の供給元（開いている Scene の snapshot）が届ける `Full` の Scene に、欠けた別の表現の Scene の要求が fallback するか、上書きの影で base の `Full` が除かれる組（どちらも I4 の未確認）: U11。
  - `MatchBaseList` の走査の費用（selected の root ごとに一覧の全 entry を走査する）: 実データの集計と一緒に、上の「閉包の記録が上限を超える規模の置き場と実データでの大きさ」の S4 の項で測る（§5.1 の revision 2）。
- スライス分割の判断: 検討の契機は「独立した変更理由の混在」の 1 つ（計画の分類と、SampleGame の Console の文）。分けない。どちらも「記録の無い base と古い checkout で、作り直せない root の原因と結果を正しく示す」1 つの問いの答えで、文の変更は分類の変更が意味を変える組（`Undetermined`）を嘘にしないために要る。program の S4-3d-3 の行が「一緒にするか」と書く上限を超える規模の置き場は、このスライスに入れない（上の対象外。置き場は publish の形式と取得の側の変更で、計画の見分けはどの置き場でも同じ一覧を読むだけで、実データの集計が無い）。program の割り当ての機能・保証・優先順位を変えないので、program の行の書き換えは主担当が同じ PR で行う。
- 判定定義: GO は、§5 の判定必須の表の test が判定 C の限定 run の XML に全て在って `Passed`、§5 の誤った実装の patch ごとに名指しの test が赤、全回帰ゲートの通過の 3 つを満たす時。それ以外は NO-GO。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約:
  1. `ContentOverlayUnbuildableReason` に値を足さない。理由 `NotInBase` の doc comment を「source の欠けた root で、記録が「あり」なら記録の root の集合に無い、記録の無い base では一覧のどの entry にも、今回の上書きに入る root のどれにも、完全一致でも `Full` への fallback でも当たらない（要求すると解決の失敗になる）」と読める文に直す（revision 2 で「今回の上書きに入る root のどれにも」を足した）。`ContentOverlayPlannedRoot.NotInBase` の doc comment は「記録が「あり」なら記録の root の集合に無い、記録の無い base では一覧に完全一致の entry が無い（fallback で base から解決できる場合を含む）」と読める文にし、2 つの `NotInBase` は判定が違うので混ぜて使わないことを書く。public の型・member・引数は足さない。
  2. 一覧の得方: 目的 build の overload は `ReadBase` が呼ぶ `ContentPurposeIndex.Read` の結果を捨てずに使い、`Indexed` の時だけ `Entries` を一覧にし、`NoIndex`・`UnsupportedIndex` では「一覧なし」にする（空の一覧と区別する）。単位の overload は revision の索引の `Units` の `Roots` の和を一覧にする（`ContentUnitBaseRecord` の `index` の和は使わない）。一覧は `Core` の引数で渡し、検出（`ContentOverlayEditDetection`）には渡さない。
  3. 突き合わせ: root の kind が分かれば（logical key、kind、表現）の 3 つで、分からなければ（logical key、表現）の 2 つで、一覧の entry と ordinal に比べる。表現は両側を Runtime の `ContentEntryMatch.EffectiveRepresentation`（`""` を `Full` に読む唯一の規則。`OneStarMaker.Build.Content` から internal が見える）に通してから比べる。root ごとの答えは 3 つ: 完全一致の entry がある（base にある）、完全一致は無いが手元の実効の表現が `Full` でなく同じ logical key（kind が分かれば同じ kind）の `Full` の entry がある（fallback で解決できる）、どちらでもない（base に無い）。上書きに入れるかの判断（`affected` と `ContentOverlayPlannedRoot.NotInBase`）は「完全一致が無い」で、欠けた時の理由 `NotInBase` は「base に無い」かつ「今回の上書きに入る root のどれにも当たらない」で決める（I4）。上書きの root との突き合わせは、一覧との突き合わせと同じ規則（実効の表現、kind は欠けた root の kind が分かる時だけ比べる、完全一致と、欠けた root の実効の表現が `Full` でない時の `Full` への fallback）を、上書きに入る root の（logical key、kind、表現）に当てる。上書きに入る root は手元に閉包があるので kind は必ず分かる。（revision 2 で上書きとの突き合わせを足した。上書きに入れるかの判断と、一覧との突き合わせの規則は revision 1 のまま。）見分けを使うのは記録が「あり」でない時だけで、記録が「あり」の分岐は今の `notInBase = present && root.Record == null` のまま。既存の test `Plan_WithoutRecord_RootAddedLocally_EntersOnlyThroughItsNewFiles` は D が一覧に無いので `NotInBase` が真になる。この test は AC1 の形に合わせて名前と assert を直してよい（AC5 の除外）。
  4. 記録の無い base で一覧に完全一致の entry が無いと分かった root は、`affected` を真にする（編集が 0 件でも分類に入れる）。分類の順（root の file が無い → 作り直せない、開いている Scene の供給元 → 他の供給元、依存の欠け → 作り直せない、それ以外 → 上書き）と、他の供給元の扱いは変えない。（revision 2）欠けた root の理由 `NotInBase` は、全ての selected の root の分類が済み、上書きに入る root の集合が決まった後に確定する（loop の中では「一覧で `Absent`」の印だけを持ち、loop の後に上書きの集合と突き合わせて、当たる root の理由を記録の無いことによる理由（`Reason(record.State, …)` が返す `RecordMissing`・`RecordUnsupported`・`RecordInvalid`）にする）。上書きの集合は理由に依らない（理由はどの root を上書きに入れるかに効かない）ので、1 回の確定で足り、繰り返しの計算は要らない。これで答えは `LocalRoots` の順に依らない。
  5. SampleGame の `PlayEntryUnbuildableGroup` の doc comment を、`Undetermined` が「記録が無く、編集が効くかを見分けられない root（一覧がある base では、完全一致か `Full` への fallback で base から解決できる root、または今回の上書きの `Full` へ fallback して上書きの版で載る root）」と読める文に直す（revision 2 で上書きの版を足した）。`FailsOnRequest` の doc comment と Console の文（「base にも上書きにも無く、要求すると失敗する」）は、記録の無い base では revision 2 の理由 `NotInBase` の意味と合うので変えない（記録が「あり」の分岐の `NotInBase` は fallback で載る root を今も含み、その不一致は U11。§1 の対象外）。`GroupOf` の対応は変えない。
  6. 常時契約: 編集・新規の `.cs` の先頭の `#nullable enable` を保つ。`record` を使わない。test で `Task.Delay`・`Thread.Sleep` を使わない。asmdef の参照を足さない。
- 未決事項: なし

## 3. 責務マップ

| file | 責務（変更後） | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 現在行数 → 予想 |
|---|---|---|---|---|---|---|---|
| `unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/ContentOverlayPlanner.cs` | base を読み、root を分類する計画の入口（変わらない）。base の root の一覧を得て `Core` に渡し、記録の無い base の分類に使う | 記録の無い base の見分け | Framework の Editor。計画 1 回の値 | `ContentPurposeIndex`、`ContentRevisionIndex`（既存） | 変わらない | `ContentOverlayPlannerTests`、`ContentUnitOverlayPlannerTests`（internal の overload を fake の手元で呼ぶ） | 301 → 約 335（revision 1 の実装で 343。revision 2 で約 +15） |
| `.../Content/ContentOverlayPlan.cs` | 計画の型（変わらない） | doc comment だけ（制約 1） | 同上 | なし | 文だけ | なし | 307 → 約 309 |
| `unity/Assets/SampleGame/DependOnAll/Editor/Build/PlayEntryOverlay.cs` | Play の入口の上書きの段の要約と Console の文（変わらない） | 組の文（E4）と doc comment（制約 5） | SampleGame の Editor | なし | internal | `PlayEntryOverlayTests` | 258 → 約 262 |
| `unity/Assets/OneStarMaker/Tests/Editor/Build/ContentOverlayPlannerTests.cs` | 計画の単体 test | AC1・AC2・AC4・AC5 (b)・AC7・AC9・AC10・AC11 と制約 3 の test の直し（revision 2 は AC10 (d) の直しと (e)(f)） | test | 既存 | — | — | 352 → 約 430 |
| `unity/Assets/OneStarMaker/Tests/Editor/Build/OverlayPlanWorld.cs` | 計画の fake の世界 | 索引の版を変える口（AC4） | test | 既存 | — | — | 230 → 約 240 |
| `unity/Assets/OneStarMaker/Tests/Editor/Build/Units/ContentUnitOverlayPlannerTests.cs` | 単位の base の計画の test | AC6 | test | 既存 | — | — | 既存 + 約 20 |
| `unity/Assets/SampleGame/Tests/Editor/Build/PlayEntryOverlayTests.cs` | 入口の上書きの段の test | AC8 | test | 既存 | — | — | 既存 + 約 15 |

- 行数警報: 該当なし（500 行・3 責務・50% 増のどれにも届かない。`ContentOverlayPlannerTests.cs` は約 22% 増）。
- revision 2 で変える file: `ContentOverlayPlanner.cs`（`Classify` の欠けた root の理由の確定）、`ContentOverlayPlan.cs`（理由 `NotInBase` の doc comment）、`PlayEntryOverlay.cs`（`GroupMessage(Undetermined)` の文と `Undetermined` の doc comment）、`ContentOverlayPlannerTests.cs`（AC10 (d) の直しと (e)）、`PlayEntryOverlayTests.cs`（AC8）。上の表の file の中だけで、責務・依存・公開面・行数警報の判断は変わらない（上書きとの突き合わせは `Classify` の分類の一部で、型を足さない）。
- 新しい責務を置く file: 無い。一覧の見分けは計画の分類の一部で、`Classify` が既に持つ「記録の root の集合に無い」の判断の、記録の無い base での材料を足すだけなので、別の型にしない（実装 1 つで層を作らない）。

## 4. 実装計画

- 変更対象: §3 の表の file だけ。docs（18 章・35 章・program）は Phase D の harvest で直す。
- 順序: (1) 計画の一覧の得方と分類（制約 2〜4）と doc comment（制約 1）、(2) fixture の索引の版の口と AC1・AC2・AC4・AC5 (b)・AC7・AC9・AC10・AC11 の test、制約 3 の test の直し、(3) fixture の revision の `Roots` を変更の前の `index` から取る口と AC6 の test、(4) SampleGame の文と doc comment（E4、制約 5）と AC8 の test、(5) T0 と T1。
- revision 2 の順序（`90ceaced` の上の修正差分）: (1) `Classify` で欠けた root の理由を上書きの集合が決まった後に確定する（制約 3・4）と、理由 `NotInBase` の doc comment（制約 1）、(2) AC10 (d) の fixture の直しと (e)(f) の test、(3) `GroupMessage(Undetermined)` の文と `Undetermined` の doc comment（E4 (ii)、制約 5）と AC8 の test の直し、(4) T0 と T1（§5 の起点 filter）。それ以外の code と test は変えない。
- Phase B から Phase A へ差し戻す条件: AC1〜AC11 を満たすのに、public の enum の値・型・member・引数の追加、asmdef の参照の追加、検出（`ContentOverlayEditDetection`）・再利用の鍵・起動の組の規則の変更のどれかが要ると分かった時。記録が「あり」の base の既存の test の assert を変えないと通らない時。
- 対象外を維持する方法: 記録が「あり」の分岐を触らない（制約 3）。publish の側（`ContentTransportPublisher`、`ContentSourceClosureRecord`）を触らない。

## 5. テストとレビュー計画

- 単体テスト: AC1・AC2・AC4・AC5 (b)・AC7・AC9・AC10・AC11 は `ContentOverlayPlannerTests`、AC6 は `ContentUnitOverlayPlannerTests`、AC8 は `PlayEntryOverlayTests`。どれも internal の overload を fake の手元（`OverlayPlanWorld`）で呼ぶか、文字列の関数を呼ぶ EditMode の test で、Unity の build を起こさない。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.Editor.Build.ContentOverlayPlannerTests|OneStarMaker.Tests.Editor.Build.Units.ContentUnitOverlayPlannerTests|SampleGame.Tests.Editor.Build.PlayEntryOverlayTests|SampleGame.Tests.Editor.Build.PlayEntryOverlayRecordTests|OneStarMaker.Tests.Editor.Build.ContentOverlayBuildAndReuseTests`（後ろ 2 つは、変えた型を参照する既存の test。C が根拠付きで変えてよい）。
- 判定必須テスト（GO 候補 head）: 下の表の test の限定 run。filter は `OneStarMaker.Tests.Editor.Build.ContentOverlayPlannerTests|OneStarMaker.Tests.Editor.Build.Units.ContentUnitOverlayPlannerTests|SampleGame.Tests.Editor.Build.PlayEntryOverlayTests`。実機の証拠は無い。

  | AC | test（新しい test の名前は Phase B が付けて §6 に書く） |
  |---|---|
  | AC1 | 新規（`ContentOverlayPlannerTests`、記録の版 0・2・壊れたの 3 case） |
  | AC2 | 新規（同、(a)(b) × 3 case） |
  | AC3 | `Plan_WithoutUsableRecord_EveryAbsentSelectedRootIsUnbuildable_EvenWithNoEdits`、`Plan_WithoutRecord_RootWhoseDependencyUnityReportsMissing_IsUnbuildable`、`Plan_FullCheckout_SameAnswerWithOrWithoutUsableRecord` |
  | AC4 | 新規（同、索引の版 0・2） |
  | AC5 | (a) `ContentOverlayPlannerTests` の class の他の全ての test（代表 `Plan_RootAddedLocally_GoesToOverlayWithoutEdits_OrIsNotInBaseWhenItsSourceIsAbsent`）、(b) 新規（同） |
  | AC6 | 新規（`ContentUnitOverlayPlannerTests`、(a) と (b) × 3 case） |
  | AC7 | 新規（`ContentOverlayPlannerTests`、(a)(b)） |
  | AC8 | 新規（`PlayEntryOverlayTests`） |
  | AC9 | 新規（`ContentOverlayPlannerTests`、(a)(b)） |
  | AC10 | 新規（同、(a)〜(f)。(d) は revision 2 で fixture を直し、(e)(f) は revision 2 で足す） |
  | AC11 | 新規（同、(a)〜(c)） |

- 誤った実装の patch（patch の file は判定 C の担当が言明から書き、名指しの test を含む上の限定 filter で流す）:

  | patch | 言明（製品の code に入れる誤り 1 つ） | AC | 名指しの test |
  |---|---|---|---|
  | P1 | 記録の無い base で一覧を見ない（一覧にある・無いに依らず今の分類） | AC1、AC2 | AC1・AC2 の新規 test |
  | P2 | 一覧に無い root の理由だけを `NotInBase` にし、source の揃った編集 0 件の root を分類に入れない（`affected` を変えない） | AC1 | AC1 の新規 test |
  | P3 | `NoIndex`・`UnsupportedIndex` の一覧を空の一覧として使う | AC4 | AC4 の新規 test |
  | P4 | 単位の overload が一覧を渡さない（一覧なしにする） | AC6 | AC6 の新規 test |
  | P5 | kind の分からない root も kind まで比べる | AC7 | AC7 の新規 test の (a)、`Plan_WithoutUsableRecord_EveryAbsentSelectedRootIsUnbuildable_EvenWithNoEdits` |
  | P6 | 一覧の見分けを記録が「あり」の分岐にも当て、`notInBase` を「一覧に無い」で置き換える（GUID を比べない） | AC5 | AC5 (b) の新規 test |
  | P7 | 表現を `EffectiveRepresentation` に通さず生の値で比べる | AC9 | AC9 の新規 test |
  | P8 | 欠けた root の理由を base の一覧との完全一致だけで決める（一覧の fallback で解決できる root も `NotInBase`） | AC10 | AC10 の新規 test の (b)(c) |
  | P9 | 上書きに入れるかも fallback の一致で決める（fallback で解決できる root を「base にある」と扱う） | AC10 | AC10 の新規 test の (a) |
  | P10 | 単位の overload が、revision の索引の `Roots` の代わりに単位の記録の `index` の和を一覧に使う | AC6 | AC6 (b) の新規 test |
  | P11 | 一覧に無い root を、分類の順より先に上書き・作り直せない root に振る（他の供給元の判定を飛ばす） | AC11 | AC11 の新規 test の (a)(b) |
  | P12（revision 2） | 欠けた root の理由を base の一覧だけで決め、今回の上書きに入る root を見ない（revision 1 の実装 `90ceaced` の形） | AC10 | AC10 の (e) の全 case |
  | P13（revision 2） | 上書きの集合の代わりに selected（宣言）の root に同じ logical key の `Full` があるかで決める | AC10 | AC10 の (d) の 2 case |
  | P14（revision 2） | kind の分からない欠けた root も、上書きの root と kind まで比べる | AC10 | AC10 の (e) の (c)（root の file が無い）の 2 case |
  | P15（revision 2） | 分類の loop の中で、その時点までに上書きに入った root だけを見て理由を決める | AC10 | AC10 の (e) の `Blockout`（W が K/Full より先に来る）の 2 case |
  | P16（revision 2） | 上書きの root を logical key だけで比べる（表現と `Full` の条件と kind を見ない） | AC10 | AC10 の (f1)(f2) |
  | P17（revision 2） | kind の分かる欠けた root でも、上書きの root と kind を比べない | AC10 | AC10 の (f2) |
  | P18（revision 2） | 上書きに当たった欠けた root の理由を、記録の状態に依らず `RecordMissing` にする | AC10 | AC10 の (e) の記録の版 2・壊れた記録の 2 case |

  - revision 2 の patch の言明は、修正の後の code に誤りを 1 つ入れる物として書く。P12 の誤りは revision 1 の implementation head の code そのもので、AC10 (e) が revision 1 の答えを赤にする事を確かめる。

- 全回帰ゲートの適用除外: なし（証拠の監査を省くので、判定 C の GO の後に最終の head で 1 回流す）。
- 全回帰ゲートの実行条件: `pwsh tools/run-tests.ps1 -WithGraphics`（空 filter）。
- revision 2 の再検証（差し戻しの事実: revision 1 の implementation head `90ceaced` は判定 C の GO（run の head `6eeece02`、evidence bundle 1、tag `evidence/s4-3d-3/1`）と全回帰ゲートの通過（head `4d60106a`）まで進んだが、外部実装レビューの P1 で凍結条件 I4・AC10 (d) の誤りが分かり、Phase A の revision 2 に戻した。§6・§7 の記録はその head の物として書き換えない）。範囲は `flow.md` の「取り直し」と「限定 run と patch の run の再利用」で決めた:
  - B: 修正差分を `90ceaced` の上に 1 commit で入れ、出口で上の起点 filter の T1 を流す（全回帰は流さない）。
  - レビュー: 発見 C は修正差分だけを読む（`flow.md` の工程の「差し戻しの後は修正差分だけ」）。P12〜P18 の言明の読みも見る。独立レビューは `risk: normal` で省く。外部実装レビューは、進行役が修正差分の head を PR に置いて回答し、owner が望めば頼む。
  - 判定 C: 新しい head と run を取った head（`6eeece02`）の差分 `D` に製品の file（`ContentOverlayPlanner.cs` ほか）が在るので、(1) 判定必須の表の限定 run（patch なし）を 1 run 取り直す。(2) P1〜P11 は全て `ContentOverlayPlanner.cs` を触り、その file が `D` に在るので点検 1 を満たさず、全て新しい head で取り直す（`git apply --check` が通れば同じ bytes、通らなければ言明を変えずに当て直す。P8 の言明は字面を「base の一覧との完全一致」に明確にしただけで、誤りは revision 1 と同じ）。名指しの test の定義の file（`ContentOverlayPlannerTests.cs`、`PlayEntryOverlayTests.cs`）も `D` に在る。(3) P12〜P18 は新規。再利用する判定 C の run は無い。evidence bundle は新しい番号（bundle 2）にし、run の head を `evidence/s4-3d-3/2` で保つ。bundle 1 は書き換えない。判定 C の記録に `flow.md` の形の再利用の表（全て `取り直し`・`当て直して取り直し`・`新規`）を書く。
  - 証拠の監査: `risk: normal` で省く。
  - 全回帰ゲート: `4d60106a` の通過は最終 head へ持ち越さない（`unity/` の製品の file が変わる）。判定 C の GO と、owner が頼んだ外部実装レビューの解決の後、最終の head で 1 回流す。
- 統合・Unity テスト: 上の限定 run だけ。上書きの build と登録は既存の経路のままで、計画の答え（上書きの root の集合）だけが変わるので、build を伴う統合の test を足さない。
- 操作・実行時・目視条件の検証経路: 対象なし（Console の文は AC8 の単体 test で閉じる）。
- 未知の操作経路の疎通結果: なし
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし
- 判定 C の照合 script の方式: なし（受け入れ条件は test の assert で閉じる）
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、offline の .NET テスト（CI）。
- A0/A1 主担当: Claude Code の session（同じ PC）。
- 独立レビュー・証拠の監査の担当: `省略`（`risk: normal`。発見 C、判定 C、全回帰ゲートは残す）。
- 独立性の推奨（別系列）を満たせない場合の記録: 該当なし（独立レビューを省く）。

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビュー（2026-12-12、同じ PC。どちらも Claude Code の subagent で、主担当と同じモデルの別 session。共通の盲点がありうる）:
  - アーキテクチャゲート＋不変条件の反証: 固定 base `26f112ef` の clean detached checkout と、revision 1 の A1 初稿の copy（sha256 `ac26e820cdb21ea3775ffa9c8d1dbc90e6024ba84bdaa5979d5f1106882c42d5`）を照合して読んだ。阻害なし、中 2、軽 5。
  - 目的レビュー: §1 の「目的」「利用者」の原文だけ（sha256 `5993968fed6006dae78b0bb6eece29dc43235c3b4ddd1c85f4fbf5ae5f40c65d`）。保証すべきこと 10 項、作らないもの 8 項。
- A3 統合担当: 主担当（Claude Code の session）。採否:
  - 中-1（表現の比べ方が実行時の解決と違う。旧 build の未タグの entry を `NotInBase` と示しうる）: 採用。制約 3 で両側を `ContentEntryMatch.EffectiveRepresentation` に通し、AC9 と P7 を足した。`Full` への fallback は記録が「あり」の分岐と同じ性質なので不採用とし、U11 へ送った。
  - 中-2（依存だけが欠けて Unity が path を返さない root が、壊れたまま上書きに入る）: 採用。E2 に条件を書き、既知の制約として harvest で 18 章に書く。I1 は破らない（「base から載る」とは示さない）。
  - 軽-3（単位の和の `index` を使う誤りを AC6・P4 で区別できない。現況の一文が不正確）: 現況の一文は採用して直した。test は足さない（和と索引の root がずれるのは publisher の不具合の時だけで、制約 2 を発見 C が code で見る）。→ 外部計画レビュー 1 巡目の P2 で覆し、AC6 (b) と P10 を足した。
  - 軽-4（AC2 (b) の fixture の条件）: 採用。D 専用の依存を書いた。
  - 軽-5（AC2 (a) と AC7 (b) は同じ比較を通る）: 採用。AC7 に注を書き、P5 の名指しに AC3 の既存の test を足した。
  - 軽-6（`LoadsFromBase` には `NotInLocalSelection` も入る）: 採用。E4 (i) と AC8 の文を直した。
  - 軽-7（窓は確かめられる。古い checkout の R は影響を受ける時だけ）: 採用。I1 の未確認と現況を直した。
  - 目的レビュー「一覧が読めない時ははっきり失敗させる」: 不採用。`Invalid` の索引は今も計画ごと止まる。`NoIndex`・`UnsupportedIndex` は索引を記録しない古い outcome と未来の版で、計画を止めると今動く Play を止める（作り直せない root で Play を止めない S3-4b の決定とも合わない）。今の答えのままにして（I2）、手元で足した root を拾えないことは既知の制約と U11 に残した。「全部 base にある」とは読まない（欠けた root は記録の無いことによる理由のまま出る）。
  - 目的レビュー「記録が無い理由（4 つ）を表示で見分けられる」: 一覧にある欠けた root は今も理由の名前（`RecordMissing`・`RecordUnsupported`・`RecordInvalid`）で見分けられる。一覧に無い root は記録があっても答えが変わらないので `NotInBase` にする。変更なし。
  - 目的レビューの他の項目（記録の 4 状態を同じ経路で扱う、記録に頼らない、base にある root を変えない、記録の「あり」を変えない、原因を断定しない、利用者の入力・modal・自動取得・記録の再計算・新しい形式を作らない）: 初稿と一致。変更なし。
  - 目的・利用者の 2 欄は変えていないので、目的レビューのやり直しは要らない。採用した変更は受け入れ条件の追加と文の精度で、アーキテクチャゲートの観点の再レビューは要らないと判断した（構造・責務・依存は変わらず、AC9 は指摘した担当の提案のとおり）。
- 外部計画レビュー 1 巡目（2026-12-12、PR #284 のコメント。対象 revision 1、commit `43ef1731`、固定 base `26f112ef`。結論は「凍結前に修正推奨（P1 1 件、P2 2 件）」）:
  - P1（完全一致の欠如と「要求で失敗する」を同じにしない。base に K/Full だけがあり手元が K/Whitebox で欠けると、制約 3 の完全一致では `NotInBase` → `FailsOnRequest` と断定するが、実行時は `Full` への fallback で base から載る。今は `Undetermined` なので、変更が新しい誤った断定を入れる）: 採用。指摘の正しさを `ContentEntryTable.TryResolve` で確かめた。上書きに入れるかは「完全一致が無い」、欠けた時の `NotInBase` は「完全一致でも fallback でも当たらない」で決める形に制約 3 を直し、不変条件 I4、AC10、P8・P9 を足した。fallback で解決できる欠けた root は記録の無いことによる理由（`Undetermined`）のまま。記録が「あり」の分岐の同じ性質は変えず U11 へ送る（I3）。public の enum は足さない。
  - P2（AC6・P4 では一覧の正本の取り違えを見分けられない）: 採用。A2 の軽-3 で test を足さないとした判断を覆した。計画が revision の索引を正本にすると決めた以上、その信頼境界を test で確かめる。AC6 (b)（3 つの記録の状態）と P10 を足した。
  - P2（開いている Scene の既存の供給の経路が E1・E2 の量化と矛盾する）: 採用。I1・I4・E1・E2 の対象から他の供給元が届ける root を除く注を書き、AC11 と P11 を足し、§4 の差し戻し条件の AC の範囲を AC1〜AC11 に直した。分類の順は変えない（制約 4 のまま）。
  - 再レビューの要否: 目的・利用者の 2 欄は変えていないので、目的レビューのやり直しは要らない。変更は分類の境界の精度と受け入れ条件・patch の追加で、構造・責務・依存・公開面は変わらないので、アーキテクチャゲートの再レビューは要らないと判断した。外部計画レビューの 2 巡目は、この修正差分と前巡の指摘の解消を読む。
- 外部計画レビュー 2 巡目（2026-12-12、PR #284 のコメント。修正差分 `43ef1731..16c8fdac`）: 阻害なし・凍結可。前巡の 3 件は解消と判断された。非阻害の文書整合の指摘 4 点は全て採用して凍結版に入れた: (1) §2 の問いと制約 1・4・5 の「base に無い／ある」を「完全一致が無い」「fallback でも解決できない／解決できる」に書き分け、2 つの `NotInBase`（上書きの root の印と作り直せない理由）の違いを doc comment に書くと制約 1 に足した、(2) §4 の順序に AC5 (b)・AC10・AC11 と AC6 の fixture の口を足した、(3) §5 の単体テストの列挙に AC5 (b)・AC10・AC11 を足した、(4) AC6 (b) で状態ごとの理由を assert すると書いた。どれも I4・制約 3・AC の表から答えが決まっていた事の書き分けで、条件の合否を変えない。
- 凍結: owner が 2026-12-12 に revision 1 を凍結した（§0 の A3 凍結記録）。
- revision 2（2026-12-13、A3 統合案。主担当は Claude Code の subagent で、進行役の session から起動した新しい文脈）:
  - 入力: 外部実装レビュー（PR #284 のコメント、2026-12-12T16:34:02Z、読んだ head `90ceaced`）。結論は P1 1 件と、非阻害の性能の観点 1 件。
  - 新しい事実の分類: **A 再開**。凍結した I4 は base の一覧の fallback だけを書き、AC10 (d) は「base に A が無く、A/Full は source が揃って上書きに入り、A/Whitebox が欠ける」組の A/Whitebox を `NotInBase`（Console の組は `FailsOnRequest`、「要求すると失敗する」）と固定していた。実行時（`ContentDirectoryLayers` の `ResolveWithOverlay`・`ResolveUnitsWithOverlay`）は要求の表現 → 上書きの `Full` → base の `Full` の順に引くので、この要求は上書きの A/Full へ fallback して失敗しない。主担当が code で確かめた: AC10 (d) の fixture（`indexHasFull=false`）は索引から A の entry を全て除き、`_a`（A/Full）は source が揃うので `MatchBaseList` が `Absent` → `notInBase` が真で上書きに入り、欠けた `aw` も `Absent` で理由が `NotInBase` になる。`SampleGameBuildPurposes.SpringFullWhitebox` が `Full` と `Whitebox` を同時に選ぶので現実の組。凍結条件（I4・AC10 (d)）の合否を変えないと直せないので B 適応ではない。目的（§1「base にも上書きにも無い」と示す）は変えず、凍結条件をこの目的の字面に合わせる。
  - 採否: P1 は採用。上書きに入れるかの判断（完全一致の欠如）は変えず、欠けた root の理由 `NotInBase` を「base の一覧にも、今回の上書きに入る root にも、実行時の規則で当たらない」時だけにした。変えた凍結条件は §2 の問い、I1、I4（(ii) と崩しうる経路・探索した境界・未確認の箇所）、E2、E4 (ii)、AC5 (a) の除外の列挙、AC8、AC10 (d)(e)(f)、制約 1・3・4・5、§3 の表と注、§4 の revision 2 の順序、§5 の AC10 の行・P8 の言明の字面・P12〜P18・revision 2 の再検証。
  - 決めた事と理由:
    - 見る供給の範囲は「今回の計画で上書きに入る root」（`OverlayRoots`）にする。selected の宣言ではない（source の欠けた `Full` は上書きに入らず、fallback 先にならない。P13 で区別する）。開いている Scene の snapshot（他の供給元）は見ない（AC11 (c) の凍結した答えを変えず、fallback するかは未確認なので U11 へ送る。外部レビューも「少なくとも上書きの Full」を求めた）。上書きの build・登録の失敗は計画の答えではなく、既存の build の失敗の経路で示される。
    - kind が分からない欠けた root（root の file が無い等）は、上書きの root と logical key と実効の表現だけで比べる。kind を比べられないので、同じ key の上書きの `Full` があれば「当たる」側へ倒し、`FailsOnRequest` と断定しない（I2 が曖昧な一致を「base にある」と扱うのと同じ向き。外部レビューの「未知は保守的に」）。P14 で区別する。
    - kind が分かる欠けた root は kind まで比べる（実行時の鍵が kind を含む）。統合案では kind の違う上書きの `Full` だけの case の test を足さないとしたが、A2 の F1 で覆した（その誤りは I4 を破らないが E2 の字面を破り、誤った実装が GO になる）。AC10 (f) と P16・P17 を足した。
    - 分類の順に依らない確定: `LocalRoots` は stable key の ordinal 順で、欠けた root が同じ key の `Full` より先に来ると loop の途中ではまだ上書きに入っていない。理由は上書きの集合が決まった後に 1 回で確定する（制約 4）。上書きの集合は理由に依らないので繰り返しは要らない。AC10 (e) の `Blockout` の case と P15 で区別する。
    - 記録が「あり」の分岐の同じ組（手元で足した A/Full が上書きに入り、A/Whitebox が欠ける）は直さない（I3。外部レビューも求めていない）。U11 へ足した（§1 の対象外）。
    - public の enum・型・member・引数は足さない（理由は既存の `RecordMissing` 等、組は既存の `Undetermined`）。`risk: normal` のままにする。`Undetermined` の文と doc comment を上書きの版で載る場合も覆う文に直す（E4 (ii)、制約 5）。`FailsOnRequest` の文は新しい理由の意味と合うので変えない。
  - 非阻害の性能の観点（`MatchBaseList` が selected の root ごとに一覧の全 entry を走査し配列を作る）: このスライスでは不採用（変えない）。計測が無く、外部レビューも阻害にしていない。一覧の大きさは manifest の上限の内で、実データの大きさは S4 の項（§1 の対象外の 1 つ目）の集計で分かるので、そこへ送った。revision 2 で足す上書きとの突き合わせは欠けた root × 上書きの root で、一覧の走査より小さい。
  - 再レビューの要否: 目的・利用者の 2 欄は変えていないので、目的レビューのやり直しは要らない。構造・責務・依存・公開面は変わらない（§3 の注）ので、アーキテクチャゲートの再レビューは要らない。不変条件 I4 の反証（今回の誤りと同じ種類の見落とし）は再レビューの対象にする（下の A2）。
  - A2（revision 2。`phase-a.md` の「影響する A2 観点の再レビューの要否」で、変えたのが不変条件と AC・patch なので不変条件の反証だけを要とした）: Claude Code の subagent（主担当と同じモデルの別 session、新しい文脈。共通の盲点がありうる）。入力版は固定 checkout `90ceaced`（clean detached）と統合案の HANDOFF copy（sha256 `a8718b8cb395ebcf458dbc5b9d99852e73fc94e66e677b5ea8657cdcdd815dbf`）。観点は I1・I4・E2・制約 3・4・AC10 (d)(e)・P8・P12〜P15 の反証と、§5 の再検証の範囲の flow.md との照合。結論: 「`NotInBase` と示すのに実行時は解決する」順序は目的 build・単位の両経路で作れなかった。§5 の再検証は flow.md と食い違わない。指摘は阻害 1・軽 4。
    - F1 阻害（上書きの root を logical key だけで比べる誤り、kind の分かる root で kind を比べない誤りが AC10 (d)(e) を全て通り、E2 を破ったまま GO になる）: 採用。AC10 (f1)(f2) と P16・P17 を足し、§5.1 の kind の判断を覆した。
    - F2 軽（上書きに当たった root の理由を `RecordMissing` に固定する誤りが通る）: 採用。制約 4 に `Reason(record.State, …)` で確定すると書き、AC10 (e) に記録の版 2・壊れた記録の case と P18 を足した。
    - F3 軽（上書きの影で base の `Full` が除かれる組を I4 が見ていない。保守側の誤り）: 採用。I4 の未確認の箇所と U11 に書いた。
    - F4 軽（`FailsOnRequest` の文が合うのは記録の無い分岐だけ）: 採用。制約 5 に範囲を書いた。
    - F5 軽（§3 の表の `ContentOverlayPlannerTests` の行と §0 の次の作業の条件の列挙）: 採用。直した。
    - 再レビュー: F1〜F5 の反映は AC・patch の追加と範囲の書き分けで、目的・構造は変わらないので A2 はやり直さない。外部計画レビューは owner が望めば修正差分（この commit）を読む。

## 6. Phase B 実装結果

- 担当: Claude Code の subagent（進行役の session から起動した新しい文脈）。開始時に引き継ぐ commit `6a8bc646` と HEAD・§0 の凍結記録・票の次担当 B を照合した。
- 実装 commit: `90ceaced`（§0 の implementation head）。変更は §3 の表の 7 file だけ。
  - `ContentOverlayPlanner.cs`: `ReadBase` が `ContentPurposeIndex.Read` の結果を返し、目的 build の overload は `Indexed` の時だけ `Entries` を、単位の overload は revision の索引の `Units` の `Roots` の和を、base の root の一覧として `Core` → `Classify` に渡す（検出には渡さない。制約 2）。`MatchBaseList` が root ごとに `Exact`・`FullFallbackOnly`・`Absent` を返し（kind は root の kind が分かる時だけ比べ、表現は両側を `ContentEntryMatch.EffectiveRepresentation` に通す。制約 3）、記録が「あり」でない時だけ、上書きの印 `notInBase` を「`Exact` でない」、欠けた root の理由 `NotInBase` を「`Absent`」で決める。`affected` に `notInBase` を足すのは今の式のままで、分類の順は変えていない（制約 4）。記録が「あり」の分岐は `present && root.Record == null` のまま。
  - `ContentOverlayPlan.cs`: 理由 `NotInBase`・`RecordMissing` と `ContentOverlayPlannedRoot.NotInBase` の doc comment（制約 1）。public の型・member・引数・enum の値は足していない。
  - `PlayEntryOverlay.cs`: `GroupMessage(LoadsFromBase)` に原因の例として未 checkout と「pin した base が checkout より新しい」を足し、`GroupMessage(Undetermined)` を「base にある root は base の版で載り、無い root は要求で失敗する」に直した（E4）。`PlayEntryUnbuildableGroup.Undetermined` の doc comment（制約 5）。`GroupOf` は変えていない。
  - test の fixture: `OverlayPlanWorld.Publish` に索引の版の引数（既定 1）、`ContentUnitOverlayPlannerTests.Units` に索引の `Roots` を変更の前の単位の記録の `index` から取る引数（既定は今のまま）。
- 新しい事実の分類: なし（差し戻し条件に当たる事実も、B 適応の事実も無かった）。
- 新しい test（12 の名前、27 case）と、制約 3 で名前と assert を直した test 1 つ:

  | AC | test（`ContentOverlayPlannerTests` は `OneStarMaker.Tests.Editor.Build.`、単位は `OneStarMaker.Tests.Editor.Build.Units.ContentUnitOverlayPlannerTests.`、AC8 は `SampleGame.Tests.Editor.Build.PlayEntryOverlayTests.`） | case |
  |---|---|---|
  | AC1 | `ContentOverlayPlannerTests.Plan_WithoutUsableRecord_RootNotInTheBaseIndex_EntersTheOverlayWithoutEdits`（記録の版 0・2・-1） | 3 |
  | AC2 | `ContentOverlayPlannerTests.Plan_WithoutUsableRecord_AbsentRootNotInTheBaseIndex_IsNotInBase`（(a) root の file・(b) D 専用の依存 × 記録の版 0・2・-1） | 6 |
  | AC4 | `ContentOverlayPlannerTests.Plan_WithoutRecordAndWithoutUsableIndex_GivesTheSameAnswerAsBefore`（索引の版 0・2。(b) の後に (a)） | 2 |
  | AC5 (b) | `ContentOverlayPlannerTests.Plan_WithRecord_RootWithTheSameEntryButAnotherGuid_IsStillNotInBase` | 1 |
  | AC6 (a) | `ContentUnitOverlayPlannerTests.U2RecordVersion0_ExistingAssetDeclaredAsRoot_IsNotInBase_LikeTheTargetBuild` | 1 |
  | AC6 (b) | `ContentUnitOverlayPlannerTests.UnitRecordIndexLacksARootOfTheRevisionIndex_TheRevisionIndexKeepsItInTheBase`（U2 の記録の版 0・2・-1、K は TexU2） | 3 |
  | AC7 | `ContentOverlayPlannerTests.Plan_WithoutRecord_RootWhoseKindIsUnknown_IsComparedByLogicalKeyAndRepresentation`（(a) の後に (b)） | 1 |
  | AC8 | `PlayEntryOverlayTests.GroupMessages_NameBothCausesForBaseVersion_AndBothOutcomesForUndetermined` | 1 |
  | AC9 | `ContentOverlayPlannerTests.Plan_WithoutRecord_UntaggedIndexEntry_IsTheSameRootAsLocalFull`（(b) の後に (a)） | 1 |
  | AC10 (a) | `ContentOverlayPlannerTests.Plan_WithoutRecord_RootResolvableOnlyByFullFallback_EntersTheOverlayWithoutEdits` | 1 |
  | AC10 (b)(c)(d) | `ContentOverlayPlannerTests.Plan_WithoutRecord_AbsentRoot_IsNotInBaseOnlyWithoutAFullFallbackEntry`（(b)・(c) と、索引に A の entry が無い (d) の (b)・(c)） | 4 |
  | AC11 | `ContentOverlayPlannerTests.Plan_WithoutRecord_SuppliedSceneNotInTheBaseIndex_KeepsTheClassificationOrder`（`NoEdits`・`OwnDependencyMissing`・`RootFileAbsent`） | 3 |
  | 制約 3 | `ContentOverlayPlannerTests.Plan_WithoutRecord_RootAddedLocally_IsNotInBase_AndKeepsItsNewFileEdit`（旧名 `Plan_WithoutRecord_RootAddedLocally_EntersOnlyThroughItsNewFiles`。`NotInBase` の assert を真に直した） | 1 |

  - AC3 と AC5 (a) は既存の test を名前も assert も変えていない。
- T0: `pwsh tools/contract-audit.ps1`（errors 0、warnings 0、検査 1〜9）と `pwsh tools/docs-audit.ps1`（違反なし。警告 6 件は既存の HANDOFF の検査 3）を implementation head の tree で流した。offline の .NET テストは CI が push の時に流す（変えた file は `tools/` の外の Unity の C# だけで、その入力に届かない）。
- T1: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -Filter '<§5 の差し戻し中の起点 -Filter>' -OutputRoot <空の directory>`（`-WithGraphics` なし）を implementation head `90ceaced` で 1 回。step `status=passed`・`exitCode=0`、Unity は自然終了（見張りの `forcedStop` 偽）、compile error 0、XML total 123 / passed 123 / failed 0 / skipped 0 / inconclusive 0。上の表の新しい test は全て XML にあって `Passed`。所要は Unity の process で約 1 分。
  - この前に、commit 前の作業 tree で同じ filter を 1 回流した（123 / 123 Passed、step passed・exit 0、自然終了、約 4 分。import と compile を含む）。その後に AC10 (b)(c)(d) の test の名前だけを直して commit し、上の run を取り直した。Unity の run は計 2 回。
- Editor のコンパイル確認: T1 の run の compile error 0 で代える（Editor は開いていない）。
- 動作確認: `対象なし`（§5 の操作・実行時・目視の検証経路が無い。Console の文は AC8 の単体 test で閉じる）。
- 未実行事項: 判定必須テストの判定 C の限定 run、誤った実装の patch の run（P1〜P11）、全回帰ゲート（どれも Phase C の担当）。

### revision 2 の実装結果（2026-12-13）

- 担当: Claude Code の subagent（進行役の session から起動した新しい文脈）。開始時に引き継ぐ commit `20b0d60a` と HEAD が一致し、作業ツリーが clean で、§0 の凍結記録（revision 2、owner が 2026-12-13 に凍結）と票の次担当 B（修正差分）を照合した。`90ceaced..20b0d60a` の差分は本書だけだった。
- 実装 commit: `c7f9a9c4`（§0 の implementation head）。修正差分 `90ceaced..c7f9a9c4` は §3 の「revision 2 で変える file」の 5 file だけ（`OverlayPlanWorld.cs`・`ContentUnitOverlayPlannerTests.cs` は変えていない）。
  - `ContentOverlayPlanner.cs`: `Classify` の loop では、記録の無い base の一覧で `Absent` の欠けた root に印（unbuildable の中の位置）だけを付け、理由は `Reason(record.State, …)` で入れる。loop の後、上書きに入る root の集合が決まってから、印の付いた root を上書きの root と突き合わせ、どれにも当たらない root だけを理由 `NotInBase` に置き換える（制約 4。答えは `LocalRoots` の順に依らず、上書きに当たる root の理由は記録の状態による理由のまま）。突き合わせの規則は `MatchBaseList` の本体を `Match`（(logical key、kind、表現) の組の列と root）に移して、一覧と上書きの root の両方に使う（制約 3。kind は欠けた root の kind が分かる時だけ比べ、表現は両側を `EffectiveRepresentation` に通し、完全一致と、欠けた root の実効の表現が `Full` でない時の `Full` への fallback）。上書きに入れるかの判断（`notInBase`・`affected`）、分類の順、記録が「あり」の分岐は変えていない。
  - `ContentOverlayPlan.cs`: 理由 `NotInBase` の doc comment に「今回の上書きに入る root のどれにも」を足した（制約 1）。public の型・member・引数・enum の値は足していない。
  - `PlayEntryOverlay.cs`: `GroupMessage(Undetermined)` を「base にある root は base の版で載り、上書きの `Full` へ fallback する root は上書きの版で載り、それ以外の root は要求で失敗する」に直し、`PlayEntryUnbuildableGroup.Undetermined` の doc comment に上書きの版で載る root を足した（E4 (ii)、制約 5）。`FailsOnRequest`・`LoadsFromBase` の文と `GroupOf` は変えていない。
- 新しい事実の分類: なし（差し戻し条件に当たる事実も、B 適応の事実も無かった）。
- test（`ContentOverlayPlannerTests` は `OneStarMaker.Tests.Editor.Build.`、AC8 は `SampleGame.Tests.Editor.Build.PlayEntryOverlayTests.`）:

  | AC | test | case | 変更 |
  |---|---|---|---|
  | AC10 (b)(c)(d) | `ContentOverlayPlannerTests.Plan_WithoutRecord_AbsentRoot_IsNotInBaseOnlyWithoutAFullFallbackEntry` | 4 | 名前は変えていない。(d)（索引に A の entry が無い 2 case）で A/Full の root の file も消し（A/Full は宣言にあるが上書きに入らない）、全 case で「上書きに A の root が無い」を assert に足した |
  | AC10 (e) | `ContentOverlayPlannerTests.Plan_WithoutRecord_AbsentRootThatFallsBackToAFullInTheOverlay_KeepsTheRecordReason`（W の表現 `Whitebox`・`Blockout` × (b) 依存だけが欠ける・(c) root の file が無い、記録の版 0 の 4 case と、W=`Whitebox` の (b) の記録の版 2・壊れた記録の 2 case） | 6 | 新規 |
  | AC10 (f) | `ContentOverlayPlannerTests.Plan_WithoutRecord_AbsentRoot_IsNotInBase_WhenTheOverlayHasNoFullOfItsKind`（(f1) `False`: 上書きの A は A/Blockout だけ、(f2) `True`: 上書きの A は kind の違う A/Object/Full だけ） | 2 | 新規 |
  | AC8 | `PlayEntryOverlayTests.GroupMessages_NameBothCausesForBaseVersion_AndAllThreeOutcomesForUndetermined`（旧名 `GroupMessages_NameBothCausesForBaseVersion_AndBothOutcomesForUndetermined`） | 1 | 名前と assert を直した（`Undetermined` の 3 つの結果の語を見る） |

  - 他の test は名前も assert も変えていない。AC10 (e)(f) の fixture は test の中の helper `BaseWithoutAnyAEntry`（索引から A の entry を全て落とす）で組み、`OverlayPlanWorld` は変えていない。
- T0: `pwsh tools/contract-audit.ps1`（errors 0、warnings 0、検査 1〜9）と `pwsh tools/docs-audit.ps1`（違反なし。警告 6 件は既存の HANDOFF の検査 3）を、実装 commit と同じ内容の作業 tree で流した。offline の .NET テストは CI が push の時に流す（変えた file は `tools/` の外の Unity の C# だけ）。
- T1: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -Filter '<§5 の差し戻し中の起点 -Filter>' -OutputRoot <空の directory>`（`-WithGraphics` なし。見張りは `Start-Process` で切り離して起動）を implementation head `c7f9a9c4` で 1 回。step `status=passed`・`exitCode=0`・`failure` 空、Unity は自然終了（見張りの `forcedStop` 偽、`watchExit` 0）、compile error 0、XML total 131 / passed 131 / failed 0 / skipped 0 / inconclusive 0。上の表の test は全て XML にあって `Passed`。所要は約 1 分。
  - この前に、commit 前の作業 tree（commit と同じ内容）で同じ filter を 1 回流した（131 / 131 Passed、step passed・exit 0、自然終了、約 2.5 分。import と compile を含む）。Unity の run は計 2 回。revision 1 の T1（123 件）からの増分 8 件は AC10 (e) の 6 case と (f) の 2 case。
- Editor のコンパイル確認: T1 の run の compile error 0 で代える（Editor は開いていない）。
- 動作確認: `対象なし`（§5）。
- 未実行事項: 発見 C（修正差分）、判定 C の限定 run と誤った実装の patch の run（P1〜P11 の取り直しと P12〜P18 の新規）、全回帰ゲート（どれも Phase C の担当）。
- B 適応（2026-12-13、発見 C（修正差分）の後。担当は Claude Code の subagent（進行役の session から起動した新しい文脈、上と同じ session）。開始時に引き継ぐ commit `256bf191` と HEAD が一致し、作業ツリーが clean で、`c7f9a9c4..256bf191` の差分は本書だけだった）:
  - 根拠: PR #284 の外部実装再レビュー（2026-12-12T23:29:49Z、読んだ head `c7f9a9c4`）と外部再計画レビュー（2026-12-12T23:15:07Z）の非阻害の指摘。`GroupMessage(Undetermined)` の「roots in the base load the base version」は、base に K/Full、上書きにも K/Full があり K/Whitebox が欠ける組で嘘になる（実行時は `ContentDirectoryLayers` が上書きの `Full` を base の `Full` より先に引く）。凍結した E4 (ii) は「どの意味にも嘘にならない文」を求めるので、凍結条件の変更ではなく E4 (ii) への適合として直した（分類: B 適応。再凍結は要らない）。
  - 実装 commit: `bbf8e36b`（§0 の implementation head）。修正差分 `c7f9a9c4..bbf8e36b` は 3 file。
    - `PlayEntryOverlay.cs`: `GroupMessage(Undetermined)` を断定しない可能性の文 "The base has no closure record, so it cannot tell whether your edits apply to these roots; requests may load the base version or the overlay version (including Full fallback), or fail when requested" にし、`PlayEntryUnbuildableGroup.Undetermined` の doc comment を同じ趣旨（どれかを断定しない。base にある root でも上書きの Full を先に引きうる）にした（制約 5）。
    - `ContentOverlayPlan.cs`: 理由 `NotInBase` の doc comment の冒頭で、記録が「あり」の分岐は記録の root の集合に無い root で実行時の失敗を保証しない（GUID まで比べ、`Full` への fallback を見ない）事を、記録の無い base の分岐（要求すると解決の失敗になる）と分けて書いた（制約 1）。
    - `PlayEntryOverlayTests.cs`: AC8 の `GroupMessages_NameBothCausesForBaseVersion_AndAllThreeOutcomesForUndetermined`（名前は変えていない）の assert を、3 つの可能性の語（`may load the base version`、`the overlay version (including Full fallback)`、`or fail when requested`）と、断定の文 `roots in the base load the base version` が無い事を見る形にした。
    - 分類・enum の値・`GroupOf`・他の文と振る舞いは変えていない。新しい test は無い。
  - T0: `pwsh tools/contract-audit.ps1`（errors 0、warnings 0、検査 1〜9）と `pwsh tools/docs-audit.ps1`（違反なし。警告 6 件は既存の HANDOFF の検査 3）を `bbf8e36b` で流した。
  - T1: 上と同じコマンド（§5 の差し戻し中の起点 filter、`-WithGraphics` なし、見張りは `Start-Process` で切り離して起動）を `bbf8e36b` で 1 回。step `status=passed`・`exitCode=0`・`failure` 空、Unity は自然終了（`forcedStop` 偽、`watchExit` 0）、compile error 0、XML total 131 / passed 131 / failed 0 / skipped 0 / inconclusive 0。所要は約 1 分。
  - 未実行事項: 発見 C（この修正差分だけ）、判定 C、全回帰ゲート（どれも Phase C の担当）。

## 7. Phase C

### 発見 C（2026-12-13）

- 担当: Claude Code の subagent（進行役の session から起動した新しい文脈。B と同じモデルの別 session で、共通の盲点がありうる）。
- 開始の照合: 渡された引き継ぐ commit `14404ff6` と HEAD が一致し、作業ツリーは clean。implementation head `90ceaced` は HEAD の祖先で、`90ceaced..HEAD` の差分は本書だけ。PR #284 の状態ブロックの `引き継ぐ commit`・implementation base / head も一致した。
- 入力: commit で固定した差分 `26f112ef..90ceaced`（製品 3 file・test 4 file。`docs/handoff/` は Phase A の記録）。evidence bundle は作っていない（`risk: normal` で C' が無く、発見 C は git の固定 commit を直接読んだ）。
- 機械検査: `pwsh tools/contract-audit.ps1` を HEAD の tree（製品と test は implementation head と同じ）で流し、errors 0・warnings 0（検査 1〜9）。
- 構造適合: 変更は §3 の 7 file だけで、責務・依存・公開面は責務マップのとおり。一覧の見分けは `ContentOverlayPlanner` の private の `MatchBaseList` と private の enum `BaseListMatch` で、新しい型・public の member・引数・enum の値・asmdef の参照は無い（制約 1・6）。`ContentEntryMatch` は Runtime の internal を既存の可視性で使う。行数は計画 301 → 343、test は約 +187 で、行数警報に届かない。全 `.cs` の先頭に `#nullable enable` があり、`record`・`Task.Delay`・`Thread.Sleep` は無い。
- 条件ごとの読み（implementation head の code）:
  - 制約 2: 目的 build は `ReadBase` が返す `ContentPurposeIndex` を `Indexed` の時だけ `Entries` にし、`NoIndex`・`UnsupportedIndex` は `null`（一覧なし）。`ContentPurposeIndex.Read` は版 0 と版 2 以上で空の `Entries` を返すので、`null` との区別が I2 を守る。単位は `index.Units.SelectMany(x => x.Roots)` で、単位の記録の `index` を使わない。一覧は `Core` → `Classify` だけに渡り、`ContentOverlayEditDetection.Detect` には渡らない。
  - 制約 3・I1・I2・I4: `MatchBaseList` は kind を root の kind が空でない時だけ比べ、表現は両側を `EffectiveRepresentation` に通す。`Exact` → `FullFallbackOnly`（手元の実効の表現が `Full` でなく、同じ key（と kind）の `Full` の entry がある）→ `Absent` の順で、実行時の `ContentEntryTable` の鍵（logical key・実効の表現・kind）と fallback の規則に合う。上書きの印は `Exact` 以外、理由 `NotInBase` は `Absent` だけで決まる。
  - I3: `listed` は記録が「あり」なら `null` で、`notInBase` は `present ? root.Record == null : ...`、理由は `Reason(...)` のまま。記録が「あり」の分岐の式は base と同じ。既存の test は改名した 1 つ（制約 3 の許可）を除き、名前も assert も変わっていない。
  - 制約 4・他の供給元の注: `affected` の式と分類の順（root の file が無い → 作り直せない、開いている Scene の供給元、依存の欠け、上書き）は base のまま。
  - E3: `ContentUnitOverlayRequirement.Derive` は記録の和が「あり」でない時に全ての単位を返すので、`RequiredBaseUnits` の規則は変わらない。
  - E4・制約 5: `GroupMessage` の 2 つの文と `Undetermined` の doc comment は E4 (i)(ii) の両方の意味に嘘にならない。`GroupOf` は変わっていない。古い文を参照する文書・code は無い。
  - 下流: `ContentOverlayPlannedRoot.NotInBase` を読む製品の code は計画の外に無く、印の意味が広がっても他の経路に届かない。
- 誤った実装の patch の言明（P1〜P11）の読み: 言明ごとに、限定 filter（§5 の判定必須の filter）に名指しの test が入る事、誤りを入れる所（`Plan` の `baseRoots`、単位の `baseRoots`、`Classify` の `listed`・`notInBase`・`affected`・`reason`、`MatchBaseList`）への到達、assert の観測を code で追った。どの言明も、名指しの test の assert が誤りの結果と食い違う経路があり、赤にならない理由は示せなかった。
  - P1・P2: D は編集 0 件・source が揃うので `affected` が偽になり、AC1 の `Overlay == [D/Full]` が落ちる（P1 は AC2 の理由 `NotInBase` も落ちる）。
  - P3: 索引の版 0・2 の `Entries` は空なので、A・B・C・D の全てが `Absent` で上書きに入り、AC4 (b) の `OverlayRoots` が空の assert が落ちる。
  - P4: AC6 (a) の X は編集 0 件で `affected` が偽になり、`Overlay == [X(NotInBase)]` が落ちる。
  - P5: AC7 (a) と AC3 の名指しの test の B は root の file が無く kind が空で、kind を比べると `Absent` → `NotInBase` になり、理由の assert が落ちる。
  - P6: AC5 (b) の B は索引と完全一致するので印が偽で上書きに入らず、`Overlay == [B/Full]` が落ちる。
  - P7: AC9 (b) の B は生の値で `""` と `Full` が一致せず、`Full` なので fallback も無く `Absent` で上書きに入り、`OverlayRoots` が空の assert が落ちる。
  - P8: AC10 (b)(c) の `indexHasFull` の case は `FullFallbackOnly` が `NotInBase` になり、`RecordMissing` の assert が落ちる。
  - P9: AC10 (a) の A/Whitebox は印が偽で `affected` が偽になり、`Overlay == [A/Whitebox]` が落ちる。
  - P10: AC6 (b) の TexU2 は単位の記録の `index` に無いので `Absent` → `NotInBase` になり、状態ごとの理由の assert が落ちる。
  - P11: AC11 (a)(b) の S が `Supplied` に入らず、`Supplied == [S/Full]` と `Unbuildable` が空の assert が落ちる。
  - 扱い: 赤にならない理由を示せた言明は無いので、阻害の指摘は無い。P1〜P11 は全て「確かめられない」（読みでは赤になる経路があるが、実際に赤になるかは run でしか確かめられない）として判定 C の patch の run に残す。Unity は使っていない。言明の読みに使った時間は約 15 分。
- 違反根拠を伴う現在の問いを阻害する指摘: なし
- 後続スライスへ移送する指摘: なし
- 実行したテスト: なし（読むだけ。T1 は Phase B の記録のとおり）
- 判定必須のうち未実行: 判定必須テストの限定 run、誤った実装の patch の run（P1〜P11）。どちらも判定 C。
- 未確認事項: なし

### 判定 C（2026-12-13）

- 担当: 判断担当は Claude Code の subagent（進行役の session から起動した新しい文脈。B と同じモデルの別 session で、共通の盲点がありうる）。実行担当は別の subagent の session で、§5 の凍結したコマンドだけを流し、解釈・判定をしていない。どちらも実装・発見 C の session とは別。
- 開始の照合: 渡された引き継ぐ commit `6eeece02` と HEAD が一致し、作業ツリーは clean。implementation head `90ceaced` は HEAD の祖先で、`90ceaced..HEAD` の差分は本書だけ（PR の状態ブロックとの照合は進行役が行う）。
- run の head: `6eeece02240ddce765ab274db606cb3864b1a039`（製品と test の tree は implementation head `90ceaced` と同じ）。
- コマンド（全 run 共通、repo root、sandbox 外）: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -Filter '<§5 の判定必須の filter>' -OutputRoot <run ごとの空の directory>`（見張りが `tools/run-tests.ps1` を起動する。`-WithGraphics` なし。§5 は限定 run の描画の条件を凍結していない）。filter は `OneStarMaker.Tests.Editor.Build.ContentOverlayPlannerTests|OneStarMaker.Tests.Editor.Build.Units.ContentUnitOverlayPlannerTests|SampleGame.Tests.Editor.Build.PlayEntryOverlayTests`。patch の run は run ごとに `git apply <patch>` → 上のコマンド → `git checkout -- .` で戻し、戻した後の `git status --porcelain` は全 run で空。
- patch の file の書き手と点検: 票は patch の file を判断担当が書くとしていたが、今回は実行担当が §5 の言明から書いた。判断担当は 11 本の本文を読み、どれも製品の file `ContentOverlayPlanner.cs` の 1 か所だけを変え（`git apply --numstat` で 1 file。test・fixture は変えていない）、`git apply --check` が head で通り、言明どおりの誤り 1 つを入れていることを確かめた。言明と合わない patch は無い（未判定にした条件は無い）。
  - P1: `Classify` の `listed` を常に `null`（一覧を見ない。`notInBase` は偽、理由は記録の状態のまま）。
  - P2: `affected` の `notInBase` の項だけを base の式 `present && root.Record == null` に戻す（理由 `NotInBase` は一覧で決まるまま）。上書きの印の値は今の式のままだが、編集 0 件の root は `affected` が偽で分類に入らないので、言明の誤り（分類に入れない）はそのまま入っている。
  - P3: 目的 build の `Plan` で `baseRoots = index.Entries`（状態を見ない。`NoIndex`・`UnsupportedIndex` の `Entries` は空）。
  - P4: 単位の `Plan` で `baseRoots = null`。
  - P5: `MatchBaseList` の `root.Kind.Length == 0 ||` を外し、常に kind を比べる。
  - P6: `notInBase` の記録が「あり」の側を、一覧があれば `MatchBaseList(...) != Exact` にする（GUID を比べない）。
  - P7: `MatchBaseList` の 3 か所の `EffectiveRepresentation` を外し、生の表現で比べる。
  - P8: 理由 `NotInBase` の条件を `Absent or FullFallbackOnly` にする。
  - P9: `notInBase` の記録の無い側を `Absent` だけにする（fallback で解決できる root を「base にある」と扱う）。
  - P10: 単位の `Plan` で `baseRoots = record.Manifest.index?.entries`（`ContentUnitBaseRecord` が作る単位の記録の `index` の和）。
  - P11: 分類の chain の先頭に「`listed` が `FullFallbackOnly`・`Absent` なら、source が欠ければ作り直せない、揃えば上書き」の分岐を足す（他の供給元の判定を飛ばす）。
- 限定 run（patch なし）: step `status=passed`・`exitCode=0`・`failure` 空、compile error 0、見張りの `forcedStop` 偽（Unity は自然終了）。XML total 91 / passed 91 / failed 0 / skipped 0 / inconclusive 0、root の result `Passed`。filter の 3 class の test method は source の数と XML の数が一致した（`ContentOverlayPlannerTests` 32、`ContentUnitOverlayPlannerTests` 17、`PlayEntryOverlayTests` 13。欠落なし）。§5 の表の test は全て XML に在って `Passed`:
  - AC1 `OneStarMaker.Tests.Editor.Build.ContentOverlayPlannerTests.Plan_WithoutUsableRecord_RootNotInTheBaseIndex_EntersTheOverlayWithoutEdits`（3 case）
  - AC2 `OneStarMaker.Tests.Editor.Build.ContentOverlayPlannerTests.Plan_WithoutUsableRecord_AbsentRootNotInTheBaseIndex_IsNotInBase`（6 case）
  - AC3 `OneStarMaker.Tests.Editor.Build.ContentOverlayPlannerTests.Plan_WithoutUsableRecord_EveryAbsentSelectedRootIsUnbuildable_EvenWithNoEdits`（3 case）、`OneStarMaker.Tests.Editor.Build.ContentOverlayPlannerTests.Plan_WithoutRecord_RootWhoseDependencyUnityReportsMissing_IsUnbuildable`（1）、`OneStarMaker.Tests.Editor.Build.ContentOverlayPlannerTests.Plan_FullCheckout_SameAnswerWithOrWithoutUsableRecord`（4 case）
  - AC4 `OneStarMaker.Tests.Editor.Build.ContentOverlayPlannerTests.Plan_WithoutRecordAndWithoutUsableIndex_GivesTheSameAnswerAsBefore`（2 case）
  - AC5 (a) `ContentOverlayPlannerTests` の class の他の全ての test（代表 `OneStarMaker.Tests.Editor.Build.ContentOverlayPlannerTests.Plan_RootAddedLocally_GoesToOverlayWithoutEdits_OrIsNotInBaseWhenItsSourceIsAbsent`。class の 32 method の全 case が `Passed`）、(b) `OneStarMaker.Tests.Editor.Build.ContentOverlayPlannerTests.Plan_WithRecord_RootWithTheSameEntryButAnotherGuid_IsStillNotInBase`（1）
  - AC6 (a) `OneStarMaker.Tests.Editor.Build.Units.ContentUnitOverlayPlannerTests.U2RecordVersion0_ExistingAssetDeclaredAsRoot_IsNotInBase_LikeTheTargetBuild`（1）、(b) `OneStarMaker.Tests.Editor.Build.Units.ContentUnitOverlayPlannerTests.UnitRecordIndexLacksARootOfTheRevisionIndex_TheRevisionIndexKeepsItInTheBase`（3 case）
  - AC7 `OneStarMaker.Tests.Editor.Build.ContentOverlayPlannerTests.Plan_WithoutRecord_RootWhoseKindIsUnknown_IsComparedByLogicalKeyAndRepresentation`（1）
  - AC8 `SampleGame.Tests.Editor.Build.PlayEntryOverlayTests.GroupMessages_NameBothCausesForBaseVersion_AndBothOutcomesForUndetermined`（1）
  - AC9 `OneStarMaker.Tests.Editor.Build.ContentOverlayPlannerTests.Plan_WithoutRecord_UntaggedIndexEntry_IsTheSameRootAsLocalFull`（1）
  - AC10 (a) `OneStarMaker.Tests.Editor.Build.ContentOverlayPlannerTests.Plan_WithoutRecord_RootResolvableOnlyByFullFallback_EntersTheOverlayWithoutEdits`（1）、(b)(c)(d) `OneStarMaker.Tests.Editor.Build.ContentOverlayPlannerTests.Plan_WithoutRecord_AbsentRoot_IsNotInBaseOnlyWithoutAFullFallbackEntry`（4 case）
  - AC11 `OneStarMaker.Tests.Editor.Build.ContentOverlayPlannerTests.Plan_WithoutRecord_SuppliedSceneNotInTheBaseIndex_KeepsTheClassificationOrder`（3 case）
  - 制約 3 で直した `OneStarMaker.Tests.Editor.Build.ContentOverlayPlannerTests.Plan_WithoutRecord_RootAddedLocally_IsNotInBase_AndKeepsItsNewFileEdit`（1）
- patch の run: どの run も compile error 0、XML total 91（限定 run と同じ集合）、inconclusive 0、見張りの `forcedStop` 偽で Unity は自然終了。step は `status=failed`・`exitCode=1`で、`failure` は test の失敗・root の result・失敗した test による Unity の終了コード 2 の 3 行だけ。名指しの test の結果（XML の case と失敗の message を判断担当が読んだ）:

  | patch | AC | 名指しの test | 結果 | run の failed / total |
  |---|---|---|---|---|
  | P1 | AC1、AC2 | AC1 の 3 case、AC2 の 6 case | 全て Failed | 17 / 91 |
  | P2 | AC1 | AC1 の 3 case | 全て Failed | 6 / 91 |
  | P3 | AC4 | AC4 の 2 case | 全て Failed（「一覧が無いので base に無いと決めない」） | 2 / 91 |
  | P4 | AC6 | AC6 (a) | Failed（AC6 (b) の 3 case は Passed。下の読み） | 1 / 91 |
  | P5 | AC7、AC3 | AC7 の test（最初の assert の (a) で落ちた）、`Plan_WithoutUsableRecord_EveryAbsentSelectedRootIsUnbuildable_EvenWithNoEdits` の 3 case | 全て Failed | 12 / 91 |
  | P6 | AC5 | AC5 (b) | Failed | 1 / 91 |
  | P7 | AC9 | AC9 の test（(b) の「B は base にあるので、編集が無ければ上書きに入らない」で落ちた） | Failed | 1 / 91 |
  | P8 | AC10 | AC10 (b) `(False,True,RecordMissing)`、(c) `(True,True,RecordMissing)` | 両方 Failed（(d) の 2 case は Passed） | 2 / 91 |
  | P9 | AC10 | AC10 (a) | Failed | 1 / 91 |
  | P10 | AC6 | AC6 (b) の 3 case | 全て Failed | 3 / 91 |
  | P11 | AC11 | AC11 (a) `"NoEdits"`、(b) `"OwnDependencyMissing"` | 両方 Failed（(c) は Passed） | 2 / 91 |

  - P4 の名指しの読み: §5 は P4 に「AC6 の新規 test」、P10 に「AC6 (b) の新規 test」と書く。AC6 (b) は revision の索引の `Roots` と単位の記録の `index` の取り違え（P10）を見分ける case で、期待する答え（記録の無いことによる理由）は一覧なしの答えと同じなので、一覧を渡さない P4 では設計上 `Passed` になる。P4 の誤りを観測するのは AC6 (a) で、それが赤なので P4 の名指しの test は赤と読む。この読みはどの条件の合否も変えない（AC6 (b) は P10 の名指しで赤を確かめた）。
- 照合: 限定 run の表の test が全て XML に在って `Passed`、P1〜P11 の全てで名指しの test が赤。実機の証拠（T3）・高コスト証拠・操作・目視の条件は §5 で対象なし。既知の失敗の受容は無い。
- 判定: **GO**（§2 の判定定義の 3 つのうち、判定 C の 2 つを満たす。全回帰ゲートの通過は未実施で、マージの条件として残る）。
- 違反根拠を伴う現在の問いを阻害する指摘: なし
- 後続スライスへ移送する指摘: なし
- evidence: 判定 C の evidence bundle 1（実行担当の生の記録 112 file。patch の file・XML・unity.log・step.json・見張りの summary・driver の記録を含む）を Artifact Storage に stage した（task `s4-3d-3`、locality `local`）。取得案内の所在と状態は §0。run を取った head はローカル tag `evidence/s4-3d-3/1`（push しない）で到達可能に保つ。
- 所要: Unity の run 12 回（限定 run 1、patch 11）、1 run 約 1 分、計約 13 分。

### 全回帰ゲート

- 状態: 通過（`4d60106a3dd31b2560b9acba3ec4068d1f83e0fd`。既知の終了 stall で XML の完成の後に止めた run を、`flow.md`「全回帰ゲート」の例外の条件で通過と読んだ）
- 担当: 実行担当は判定 C の実行担当とは別の subagent の session（検証の側。実装の session ではない）。合否の読みは判定 C の判断担当（Claude Code の subagent。B と同じモデルの別 session で、共通の盲点がありうる）が、生の記録を自分で読んで行った。
- head: `4d60106a`（引き継ぐ commit。製品と test の tree は implementation head `90ceaced` と同じで、差分は本書だけ）。
- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -Filter '' -WithGraphics -OutputRoot <空の directory>`（見張りが `tools/run-tests.ps1` を空 filter・`-WithGraphics` で起動する。Unity の command line に `-nographics` は無い）。
- step（今回の invocation。`invocationId` が run の directory と一致）: `status=passed`・`exitCode=0`・`failure` 空、`filter` 空、`withGraphics` 真、`platform` EditMode、compile error 0。
- XML: total 4099 / passed 4049 / failed 0 / skipped 50 / inconclusive 0、root の result `Passed`。skipped 50 は実 Player・実 build の end-to-end の case（`PlayerOverlayEndToEndTests`、`PlayerKindEndToEndTests`、`ContentUnit*Cases`、`OverlayFromLocalEditsR8Tests`）で、failed ではない。
- 終わり方と例外の照合（全部を満たした）:
  - 症状が既知の終了 stall と一致: XML の完成（見張りの `xmlCompletedAt` 2026-12-12T16:23:06Z、XML の end-time 16:22:45Z）の後、unity.log は Package Manager の shutdown と MemoryLeaks の行で止まり、Unity の process だけが残った（thread 1、30 秒で CPU 時間がわずかに増加）。他の理由で止めた run ではない。
  - XML の完成の後に止めた: 停止の要求は 16:25:36Z（完成から約 150 秒、grace 120 秒の後）。
  - 自分の run の Unity だけを止めた: `stall-note.json` の command line がこの checkout の project と今回の run の results.xml・unity.log を指し、作成時刻が run の開始の後、親が今回の runner（PID が見張りの `runnerPid` と一致）。
  - 止めた後に runner が終わり `step.json` が在る。見張りの summary は `forcedStop`・`stopConfirmed`・`runnerExitedAfterStop` が真、`watchExit` 0（2〜6 でない）、`watchReason` `runner-exited-after-forced-stop`。
  - `stall-note.json`（`kind` `forced-stop-after-xml-complete`）と見張りの summary を同じ Evidence に入れた。
  - 生の記録は書き換えていない。stall の原因が分かった事にはしない。
- 受容した失敗と結んだ既知の課題: なし。
- 所要: 約 52 分（見張りの開始 15:34:04Z から終了 16:25:38Z。test の実行は XML の duration で約 48 分）。
- Evidence: XML・log・`step.json`・`stall-note.json`・見張りの summary を、判定 C の bundle とは別に Artifact Storage に stage した（task `s4-3d-3`、locality `local`）。取得案内の所在と状態は §0。

### 発見 C（修正差分、2026-12-13）

- 担当: Claude Code の subagent（進行役の session から起動した新しい文脈。B と同じモデルの別 session で、共通の盲点がありうる）。revision 1 の発見 C・判定 C の session とも別。
- 開始の照合: 渡された引き継ぐ commit `c68387c7` と HEAD が一致し、作業ツリーは clean。implementation head `c7f9a9c4` は HEAD の祖先で、`c7f9a9c4..HEAD` の差分は本書だけ。PR #284 の状態ブロックの `引き継ぐ commit`（`c68387c7`）・implementation base / head（`26f112ef` / `c7f9a9c4`）も一致した。
- 入力: commit で固定した修正差分 `90ceaced..c7f9a9c4`（製品 3 file・test 2 file と本書）。evidence bundle は作っていない（`risk: normal` で C' が無く、git の固定 commit を直接読んだ）。外部実装レビュー（PR #284、2026-12-12T16:34:02Z、読んだ head `90ceaced`）と外部再計画レビュー（同 23:15:07Z、`7f0dec1f`）の本文を読んだ。
- 機械検査: `pwsh tools/contract-audit.ps1` を HEAD の tree（製品と test は implementation head と同じ）で流し、errors 0・warnings 0（検査 1〜9）。
- 構造適合: 変更は §3 の「revision 2 で変える file」の 5 file だけで、責務・依存・公開面は変わらない。上書きとの突き合わせは `Classify` の loop の後の確定と、`MatchBaseList` の本体を移した private の `Match` で、新しい型・public の member・引数・enum の値・asmdef の参照は無い（制約 1・6）。変えた `.cs` は全て先頭に `#nullable enable` があり、`record`・`Task.Delay`・`Thread.Sleep`、`UnityEngine.Object` への `?.`・`??` は足していない。
  - 行数: `ContentOverlayPlanner.cs` 301 → 343（revision 1）→ 372。`ContentOverlayPlannerTests.cs` は 352 → 535（revision 1）→ 595 で、500 行と 50% 増の警報に当たる（§3 の「該当なし（約 22% 増）」と revision 1 の発見 C の「行数警報に届かない」は誤りで、revision 1 の時点で既に当たっていた）。構造の判断: 1 つの計画の型（`ContentOverlayPlanner`）の分類の test の class 1 つで、変わる理由は計画の分類だけ、fixture（`OverlayPlanWorld`）は別 file にあるので、分けない。警報は分割命令ではない（`phases-and-handoff.md` の構造レビュー）ので阻害にしない。
- 条件ごとの読み（implementation head の code、修正差分に照らして）:
  - 制約 3・4・I1・I4・E2: loop では理由を常に `Reason(record.State, …)` で入れ、一覧で `Absent` の欠けた root（root の file が無い枝と、依存が欠けた枝の 2 か所）だけ unbuildable の位置を印にする。他の供給元の枝は印を付けないので、他の供給元の注の順は変わらない。loop の後、`overlay`（`ContentOverlayPlan` の `OverlayRoots` にそのまま渡る最終の集合。loop の後に root を足す・除く処理は無い）の identity と `Match` で突き合わせ、`Absent` の root だけを理由 `NotInBase` に置き換える。`Match` は一覧との突き合わせと同じ規則（kind は欠けた root の kind が空でない時だけ比べる、表現は両側を `EffectiveRepresentation` に通す、完全一致と、欠けた root の実効の表現が `Full` でない時の `Full` への fallback）。上書きの root は閉包を持つので kind は必ず分かる。上書きの集合は理由に依らず、印の位置は loop の後の `NotInLocalSelection` の追加（末尾へ足すだけ）で動かない。答えは `LocalRoots` の順に依らない。
  - 実行時の規則との照合: `ContentDirectoryLayers` の `ResolveWithOverlay`・`ResolveUnitsWithOverlay` は要求の表現（上書き → base）の次に上書きの `Full` → base の `Full` を引くので、「base の一覧にも今回の上書きにも完全一致・fallback で当たらない」が「要求で失敗する」の十分条件になる（I4 の未確認の箇所（影・他の供給元）は §2 のとおり U11）。単位の overload も同じ `Classify` を通るので E3 も同じ答え。
  - I2・I3: 一覧なし（`baseRoots == null`）と記録が「あり」の時は `listed` が `null` で印が付かず、理由は `Reason(...)` のまま。記録が「あり」の分岐の式は変わっていない。
  - 制約 1・5・E4 (ii)・AC8: 理由 `NotInBase` の doc comment は記録が「あり」と記録の無い base の判定を分けて書き、「今回の上書きに入る root のどれにも」を足した。`GroupMessage(Undetermined)` と `Undetermined` の doc comment は 3 つの結果（base の版、上書きの `Full` への fallback で上書きの版、それ以外は要求で失敗）を言い、AC8 の test は 3 つの語を見る。`FailsOnRequest`・`LoadsFromBase` の文と `GroupOf` は変わっていない。
  - AC10 (d)(e)(f) の test: (d) は A/Full の root の file も消し（A/Full は `RootUnresolved` で上書きに入らない）、上書きに A の root が無い事を assert する。(e) は `BaseWithoutAnyAEntry` で索引から A を全て落とし、A/Full が `NotInBase` 真・編集 0 件の唯一の上書きの root で、W の理由が状態ごとの理由である事を assert する。`Blockout` の stable key `sk-A-Blockout` は `sk-A-Full` より ordinal で前。(f) は上書きの A が A/Blockout だけ、または kind の違う A/Object/Full（root の file が `.mat`）だけで、A/Whitebox（kind Scene）が `NotInBase`。
- 外部実装レビューの P1（head `90ceaced`）: **閉じた**。指摘の要求を修正差分で 1 つずつ確かめた: 上書きに入れるかの判断（完全一致の欠如、`notInBase`・`affected`）は変わらない。欠けた root の `NotInBase` は上書きの集合が決まった後に、上書きの root も見て確定し、分類の順に依らない。kind の分かる root は kind まで比べ（AC10 (f2)）、分からない root は「当たる」側へ倒す（AC10 (e) の (c)）。AC10 (d) は base にも上書きにも `Full` が無い組に直り、上書きの `Full` へ fallback できる組（AC10 (e)）は記録の無いことによる理由（`Undetermined`）で、上書きの中身（`A/Full` だけ、`NotInBase` 真、編集なし）も assert する。`Undetermined` の文と doc comment、理由 `NotInBase` の doc comment も上書きの供給と矛盾しない。
- 誤った実装の patch の言明の読み（`phase-c.md` の定め。限定 filter に名指しの test が入る事、誤りを入れる所への到達、assert の観測を implementation head の code で追った）:
  - P8（字面だけ明確にした言明）: AC10 (b)(c) の `indexHasFull` 真の case は、索引に A/Full だけがあり、`_a` は `Exact` で編集が無いので上書きに入らず、上書きに A の root は無い。完全一致だけで理由を決めると `aw`（`FullFallbackOnly`）が印になり、loop の後の上書きとの突き合わせでも `Absent` のままなので `NotInBase` になり、`RecordMissing` の assert が落ちる。修正差分の上書きとの突き合わせは、この case では誤りを隠さない。
  - P12: AC10 (e) の 6 case は全て、索引に A が無く W が `Absent`。上書きを見ないと W は `NotInBase` になり、状態ごとの理由の assert が落ちる。
  - P13: AC10 (d) の 2 case は、宣言に A/Full（`_a`）があるが root の file が無く、上書きに A は無い。言明の字面（同じ logical key の `Full` が宣言にあるか）で決めると、両 case とも `aw` が `NotInBase` でなくなり落ちる。判定 C への注: `_a` は root の GUID が解決せず記録も無いので identity の kind が空。patch を `Match` に宣言の identity を渡す形で書くと、(b)（`aw` の kind が Scene）は kind が合わず `Absent` のままで `Passed` になりうるが、(c)（`aw` の kind が空）は `FullFallbackOnly` で落ちるので、名指しの test は赤になる。
  - P14: AC10 (e) の (c) の 2 case は W の root の file が無く kind が空。上書きの A/Full（kind Scene）と kind まで比べると当たらず `NotInBase` になり、`RecordMissing` の assert が落ちる。
  - P15: AC10 (e) の `Blockout` の 2 case は W が A/Full より先に loop に来るので、その時点の上書きに A/Full が無く `NotInBase` になり落ちる（`Whitebox` の case は A/Full の後なので `Passed` のまま）。
  - P16: AC10 (f1)(f2) とも上書きに A の root（A/Blockout、A/Object/Full）があるので、logical key だけで比べると当たって `RecordMissing` になり、`NotInBase` の assert が落ちる。
  - P17: AC10 (f2) は上書きの A/Object/Full と kind を比べないと `FullFallbackOnly` で当たり、`RecordMissing` になって落ちる。
  - P18: AC10 (e) の記録の版 2・壊れた記録の 2 case は `RecordUnsupported`・`RecordInvalid` を assert するので、`RecordMissing` に固定すると落ちる。
  - P1〜P11（修正差分が名指しの test への経路を変えたかだけ）: 変わったのは、欠けた root の理由の確定が loop の後に移り上書きの root も見る事と、比べ方の本体が `Match` に移った事。P1・P2・P3・P4・P6・P7・P9・P11 は、名指しの assert が上書きの集合・`affected`・他の供給元の分類で落ちる経路で、理由の確定の移動は届かない（P3 は (b) の `OverlayRoots` が空の assert で先に落ちる）。P5・P8・P10 は欠けた root の理由で落ちる経路で、名指しの test（AC7 (a)・AC3 の B、AC10 (b)(c)、AC6 (b) の TexU2）では上書きにその root と同じ logical key の root が無いので、上書きとの突き合わせは誤りを隠さない。P5・P7 の誤りを入れる所は `MatchBaseList` から共有の `Match` へ移ったので、判定 C は `git apply --check` が通らなければ言明を変えずに `Match` へ当て直す（§5 の revision 2 の再検証のとおり。`Match` に入れると上書きとの突き合わせにも誤りが入るが、上の理由で名指しの test の赤は変わらない）。
  - 扱い: 赤にならない理由を code で示せた言明は無い。P1〜P18 は全て「確かめられない」として判定 C の patch の run に残す。Unity は使っていない。言明の読みに使った時間は約 20 分。
- 違反根拠を伴う現在の問いを阻害する指摘: なし
- 後続スライスへ移送する指摘:
  - （閉じた。下の「発見 C（B 適応の修正差分、2026-12-13）」）外部再計画レビュー（`7f0dec1f`）の非阻害の文言の調整（`Undetermined` の文の「base にある root は base の版で載る」を断定しない言い方にする）。base に K/Full があり、上書きにも K/Full が入り、欠けた K/Whitebox が一覧の fallback で `Undetermined` になる組では、実行時は上書きの K/Full が先に引かれ、旧文と旧 doc comment はこの組で実行時と食い違う。この発見 C は当初、凍結した E4 (ii) と AC8 がこの意味を列挙しているので U11 へ送るとしたが、進行役が「E4 (ii) は『どの意味にも嘘にならない文』を求め、旧文はこの組で嘘になるので E4 (ii) への適合として B で直す」と判断し、B 適応の修正差分 `c7f9a9c4..bbf8e36b` で直した。この判断に異議は無い（E4 (ii) の主文は「どれにも嘘にならない文」で、列挙はその意味の例であり、AC8 は言い回しを Phase B に任せ test は結果の語の有無を見るので、可能性の文はどちらにも適合する）。
- 実行したテスト: なし（読むだけ。T1 は §6 の revision 2 の記録のとおり）
- 判定必須のうち未実行: 判定必須テストの限定 run（取り直し）、誤った実装の patch の run（P1〜P11 の取り直しと P12〜P18 の新規）。どちらも判定 C。
- 未確認事項: なし

### 発見 C（B 適応の修正差分、2026-12-13）

- 担当: Claude Code の subagent（進行役の session から起動した新しい文脈。上の「発見 C（修正差分）」と同じ session で、B と同じモデルの別 session。共通の盲点がありうる）。
- 開始の照合: 渡された引き継ぐ commit `5e0e80ac` と HEAD が一致し、作業ツリーは clean。implementation head `bbf8e36b` は HEAD の祖先で、`bbf8e36b..HEAD` の差分は本書だけ。
- 入力: commit で固定した修正差分 `c7f9a9c4..bbf8e36b` の 3 file（`ContentOverlayPlan.cs`、`PlayEntryOverlay.cs`、`PlayEntryOverlayTests.cs`）。
- 進行役の判断（E4 (ii) への適合として B で直す）への異議: なし。理由は上の「発見 C（修正差分）」の後続へ送る指摘の 1 に書いた。B 適応の分類（凍結条件の変更ではない）も妥当と読む: 変えたのは文と doc comment と AC8 の test の assert だけで、AC8 は「文の言い回しは Phase B が決め、test は結果の語の有無を見る」と凍結している。
- 振る舞い: 製品の code の変更は `GroupMessage(Undetermined)` の文字列 1 つと doc comment だけ。`Classify`・`ContentOverlayPlanner.cs`・enum の値・`GroupOf`・`FailsOnRequest`・`LoadsFromBase` の文は変わっていない。旧文の字句を参照する code・文書は、AC8 の test の否定の assert と本書の他に無い（`unity/Assets` と `docs/` を検索した）。`PlayEntryOverlayTests` と `PlayEntryOverlayRecordTests` の他の test は `GroupMessage(...)` で前方一致するので、文の変更は届かない。
- AC8 の test: 3 つの可能性の語（`may load the base version`、`the overlay version (including Full fallback)`、`or fail when requested`）の有無と、断定の文 `roots in the base load the base version` が無い事を見る。`LoadsFromBase` の 2 つの原因の assert は変わっていない。新しい文はこの 4 つの assert を満たす（文字列を読んで確かめた）。名前は変わっていないので、§5 の判定必須の表と限定 filter はそのまま。
- doc comment:
  - 制約 1・理由 `NotInBase`: 記録が「あり」の分岐（記録の root の集合に無い。実行時の失敗は保証しない）と、記録の無い base の分岐（一覧にも今回の上書きにも当たらない。要求すると解決の失敗になる）を分けて書き、`ContentOverlayPlannedRoot.NotInBase` と判定が違う事も残っている。制約 1 の文の意味に合い、記録が「あり」の不一致を U11 とした §1・制約 5 の範囲とも合う。
  - 制約 5・E4 (ii)・`Undetermined`: 記録が無く編集が効くか見分けられない root で、base の版・上書きの版（`Full` への fallback を含む）・要求の失敗のどれかを断定しないと書き、一覧がある base での中身（一覧の完全一致か fallback で base から解決できる root、または今回の上書きの root に同じ規則で当たる root）と、上書きの `Full` が base の `Full` より先に引かれる事を書く。一覧の有無のどの意味にも嘘にならない。`FailsOnRequest` の doc comment と文は変えていない（制約 5）。
- 誤った実装の patch: P1〜P18 は全て `ContentOverlayPlanner.cs` の 1 か所に誤りを入れ、名指しの test は `ContentOverlayPlannerTests` と `ContentUnitOverlayPlannerTests` にある。この修正差分はどちらの file も、その入力（`OverlayPlanWorld` 等）も変えないので、誤りを入れる所から名指しの assert までの経路を変えない。上の「発見 C（修正差分）」の言明の読みはそのまま使う（P1〜P18 は全て「確かめられない」として判定 C の patch の run に残す）。
- 機械検査: `pwsh tools/contract-audit.ps1` を HEAD の tree（製品と test は `bbf8e36b` と同じ）で流し、errors 0・warnings 0（検査 1〜9）。変えた `.cs` は先頭の `#nullable enable` を保つ。
- 違反根拠を伴う現在の問いを阻害する指摘: なし
- 後続スライスへ移送する指摘: なし（上の「発見 C（修正差分）」の後続へ送る指摘の 1 はこの修正で閉じた。2 の行数の判断は変わらない）
- 実行したテスト: なし（読むだけ。T1 は §6 の B 適応の記録のとおり）
- 判定必須のうち未実行: 判定必須テストの限定 run（取り直し）、誤った実装の patch の run（P1〜P11 の取り直しと P12〜P18 の新規）。どちらも判定 C。
- 未確認事項: なし

### 判定 C（revision 2、2026-12-13）

- 担当: 判断担当は Claude Code の subagent（進行役の session から起動した新しい文脈。revision 1 の判定 C の判断担当と同じ session で、B と同じモデルの別 session。共通の盲点がありうる）。実行担当は別の subagent の session で、凍結したコマンドだけを流し、解釈・判定をしていない。どちらも実装・発見 C の session とは別。
- 開始の照合: 渡された引き継ぐ commit `1ecaada2` と HEAD が一致し、作業ツリーは clean。implementation head `bbf8e36b` は HEAD の祖先で、`bbf8e36b..HEAD` の差分は本書だけ（PR の状態ブロックとの照合は進行役が行う）。
- run の head: `1ecaada2c3fb723129f701732fd4e1c1bde5eb28`（製品と test の tree は implementation head `bbf8e36b` と同じ）。`D`（revision 1 の run の head `6eeece02` からの差分、`docs` を除く）は `ContentOverlayPlanner.cs`・`ContentOverlayPlan.cs`・`PlayEntryOverlay.cs`・`ContentOverlayPlannerTests.cs`・`PlayEntryOverlayTests.cs`（と本書）。
- コマンド: revision 1 と同じ（`pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -Filter '<§5 の判定必須の filter>' -OutputRoot <run ごとの空の directory>`、`-WithGraphics` なし。patch は run ごとに `git apply` → run → `git checkout -- .`、戻した後の status は全 run で空）。19 run、各約 1〜2 分。
- 限定 run（patch なし）: step `status=passed`・`exitCode=0`・`failure` 空、compile error 0、見張りの `forcedStop` 偽・`watchExit` 0（自然終了）。XML total 99 / passed 99 / failed 0 / skipped 0 / inconclusive 0、root の result `Passed`。filter の 3 class の test method は source と XML で一致（`ContentOverlayPlannerTests` 34、`ContentUnitOverlayPlannerTests` 17、`PlayEntryOverlayTests` 13）。§5 の表の test は全て XML に在って `Passed`（revision 1 の判定 C の一覧の test に加え、AC10 (e) `OneStarMaker.Tests.Editor.Build.ContentOverlayPlannerTests.Plan_WithoutRecord_AbsentRootThatFallsBackToAFullInTheOverlay_KeepsTheRecordReason`（6 case）、AC10 (f) `OneStarMaker.Tests.Editor.Build.ContentOverlayPlannerTests.Plan_WithoutRecord_AbsentRoot_IsNotInBase_WhenTheOverlayHasNoFullOfItsKind`（2 case）、AC8 `SampleGame.Tests.Editor.Build.PlayEntryOverlayTests.GroupMessages_NameBothCausesForBaseVersion_AndAllThreeOutcomesForUndetermined`（1）、AC10 (b)(c)(d) は 4 case とも `Passed`）。
- patch の run: どの run も compile error 0、XML total 99（限定 run と同じ集合）、inconclusive 0、自然終了（`forcedStop` 偽、`watchExit` 0、Unity の終了コード 2）。step は `status=failed`・`exitCode=1`。P10 の step の `failure` には、runner が unity.log を他の process の使用中で読めなかった 2 行が足されている（XML は完成し、見張りの compile error 0、99 件を実行）。名指しの test は XML で読む。
- patch の点検（判断担当が本文を読んだ）: 18 本とも製品の file `ContentOverlayPlanner.cs` だけを変え（`git apply --numstat` で 1 file。test・fixture は変えていない）、head で `git apply --check` が通る。P1・P3・P4・P10 は revision 1 と同じ bytes（`cmp` で一致）。P2・P6・P9 は revision 1 と同じ `-`/`+` の行で、hunk の位置と文脈の comment だけが違う。
  - P5・P7: 誤りを入れる所（kind の比べ方、`EffectiveRepresentation`）が共有の `Match` へ移ったので `Match` に入れた。言明の誤りそのもので、上書きとの突き合わせにも同じ誤りが入るのは、凍結した制約 3 が 2 つの突き合わせに同じ規則を求めるため。名指しの test（AC7 (a)・AC3 の B、AC9 の B）は上書きに同じ logical key の root が無く、一覧との突き合わせの経路で赤になるので、言明と合う。
  - P8: loop の中の印（`absentFromBaseList`）の条件を `Absent or FullFallbackOnly` にした。今の head では理由 `NotInBase` は印と loop の後の上書きとの突き合わせで決まるので、「base の一覧との完全一致だけで決める」誤りはこの印の条件で、上書きとの突き合わせを残すのは言明の範囲どおり。言明と合う。
  - P11: revision 1 と同じ先頭の分岐に、head の作り直せない root の追加と同じ印の行を付けた。他の供給元の判定を飛ばす誤りだけで、印の行は今の理由の確定の形を保つ。言明と合う。
  - P12: loop の後の上書きとの突き合わせの行を消した（印の付いた root は全て `NotInBase`）。言明（revision 1 の形）と合う。
  - P13: **言明より弱い。** 言明は「上書きの集合の代わりに selected（宣言）の root に同じ logical key の `Full` があるかで決める」。patch は突き合わせの相手を selected の root（欠けた root 自身を除く。自身を含めると常に完全一致になるので除くのは妥当）にしたが、比べ方に `Match` を使い、欠けた root の kind が分かる時は宣言の root の identity の kind と比べる。AC10 (d) の宣言の A/Full（`_a`）は root の file が無く GUID が解決しないので identity の kind が空で、kind の分かる (b)（`aw` の kind Scene）では当たらず `Absent` のまま `NotInBase` になり、誤りが (b) に届かない。結果も AC10 (d) の名指しの 2 case のうち (c) `(True,False,NotInBase)` だけが Failed、(b) `(False,False,NotInBase)` は Passed。言明の字面（同じ logical key の `Full`、kind を見ない）なら (b) にも届く。よって P13 の run は言明の誤りを入れた run と読めず、AC10 の P13 の行は **未判定**。言明に合う patch の案（判断担当が書いた。head で `git apply --check` が通る。1 file、+3/-1）: loop の後の突き合わせの行を `if (roots.Any(x => !ReferenceEquals(x.Identity, missingRoot.Root) && string.Equals(x.Identity.LogicalKey, missingRoot.Root.LogicalKey, StringComparison.Ordinal) && string.Equals(ContentEntryMatch.EffectiveRepresentation(x.Identity.Representation), ContentEntryMatch.Full, StringComparison.Ordinal))) continue;` に置き換える。
  - P14: 上書きの root を欠けた root と kind が等しい物に絞った（kind の分かる root では `Match` が既に kind で絞るので、変わるのは kind の空の root だけ）。言明と合う。
  - P15: 印の条件に「その時点の `overlay` と `Match` して `Absent`」を足し、loop の後の突き合わせを消した。言明と合う。
  - P16: 上書きの root を logical key だけで比べる。言明と合う。
  - P17: `Match` に渡す上書きの root の kind を欠けた root の kind に置き換えた（kind を比べない）。言明と合う。
  - P18: 上書きに当たった欠けた root の理由を `RecordMissing` に置き換えて `continue`。言明と合う。
- 再利用の表（新しい head `1ecaada2`。revision 1 の run の head `6eeece02` から `D` に `ContentOverlayPlanner.cs` と名指しの test の定義の file が在るので、点検 1 を満たす patch は無く、再利用は無い）:

  | patch | 受け入れ条件 | 名指しの test | run を取った head | 扱い | 結果・理由 |
  |---|---|---|---|---|---|
  | P1 | AC1、AC2 | AC1 の 3 case、AC2 の 6 case | `1ecaada2` | 取り直し | 全て Failed（run 25 / 99 failed）。同じ bytes |
  | P2 | AC1 | AC1 の 3 case | `1ecaada2` | 当て直して取り直し | 全て Failed（14 / 99） |
  | P3 | AC4 | AC4 の 2 case | `1ecaada2` | 取り直し | 全て Failed（2 / 99）。同じ bytes |
  | P4 | AC6 | AC6 (a) | `1ecaada2` | 取り直し | Failed（1 / 99）。AC6 (b) は Passed（revision 1 の判定 C の P4 の名指しの読みのまま）。同じ bytes |
  | P5 | AC7、AC3 | AC7 の test、`Plan_WithoutUsableRecord_EveryAbsentSelectedRootIsUnbuildable_EvenWithNoEdits` の 3 case | `1ecaada2` | 当て直して取り直し | 全て Failed（14 / 99） |
  | P6 | AC5 | AC5 (b) | `1ecaada2` | 当て直して取り直し | Failed（1 / 99） |
  | P7 | AC9 | AC9 の test | `1ecaada2` | 当て直して取り直し | Failed（1 / 99。(b) の assert） |
  | P8 | AC10 | AC10 (b) `(False,True,RecordMissing)`、(c) `(True,True,RecordMissing)` | `1ecaada2` | 当て直して取り直し | 両方 Failed（2 / 99） |
  | P9 | AC10 | AC10 (a) | `1ecaada2` | 当て直して取り直し | Failed（1 / 99） |
  | P10 | AC6 | AC6 (b) の 3 case | `1ecaada2` | 取り直し | 全て Failed（3 / 99）。同じ bytes |
  | P11 | AC11 | AC11 (a) `"NoEdits"`、(b) `"OwnDependencyMissing"` | `1ecaada2` | 当て直して取り直し | 両方 Failed（2 / 99） |
  | P12 | AC10 | AC10 (e) の 6 case | `1ecaada2` | 新規 | 全て Failed（6 / 99） |
  | P13 | AC10 | AC10 (d) の 2 case | `171eea7a` | 新規（言明に合う patch で取り直し） | 両方 Failed（3 / 99）。最初の patch（head `1ecaada2`、(c) だけ Failed）は言明より弱く判定に使わない。判断担当が言明から書いた P13r で取り直した |
  | P14 | AC10 | AC10 (e) の (c) の 2 case `("Blockout",True,0,…)`・`("Whitebox",True,0,…)` | `1ecaada2` | 新規 | 両方 Failed（2 / 99） |
  | P15 | AC10 | AC10 (e) の `Blockout` の 2 case | `1ecaada2` | 新規 | 両方 Failed（2 / 99） |
  | P16 | AC10 | AC10 (f1)(f2) | `1ecaada2` | 新規 | 両方 Failed（2 / 99） |
  | P17 | AC10 | AC10 (f2) | `1ecaada2` | 新規 | Failed（1 / 99） |
  | P18 | AC10 | AC10 (e) の記録の版 2・壊れた記録の 2 case | `1ecaada2` | 新規 | 両方 Failed（2 / 99） |

- P13 の取り直し（P13r）: 判断担当が言明から書いた patch（上の P13 の案と同じ bytes。実行担当が確かめた）を、引き継ぐ commit `171eea7a`（製品と test の tree は `1ecaada2`・`bbf8e36b` と同じ。`1ecaada2..171eea7a` は本書だけ）で同じコマンド・filter で 1 run 流した（戻した後の status は空）。step `status=failed`・`exitCode=1`（`failure` は test の失敗・root の result・終了コード 2 の 3 行）、compile error 0、自然終了（`forcedStop` 偽、`watchExit` 0）、XML total 99 / passed 96 / failed 3、inconclusive 0。名指しの AC10 (d) の 2 case `Plan_WithoutRecord_AbsentRoot_IsNotInBaseOnlyWithoutAFullFallbackEntry(False,False,NotInBase)` と `(True,False,NotInBase)` は両方 Failed（3 件目は AC10 (f2) `Plan_WithoutRecord_AbsentRoot_IsNotInBase_WhenTheOverlayHasNoFullOfItsKind(True)`。kind の違う A/Object/Full が宣言にあるため）。
- 照合: 限定 run の表の test が全て XML に在って `Passed`、P1〜P18 の全てで名指しの test が赤（P13 は P13r の run）。実機の証拠・高コスト証拠・操作・目視の条件は §5 で対象なし。既知の失敗の受容は無い。
- 判定: **GO**（§2 の判定定義のうち判定 C の 2 つを満たす。全回帰ゲートの通過は未実施で、マージの条件として残る）。
- 違反根拠を伴う現在の問いを阻害する指摘: なし
- 後続スライスへ移送する指摘: なし
- evidence: 判定 C の evidence bundle 2（実行担当の生の記録 201 file。限定 run、P1〜P18、P13r）を Artifact Storage に stage した（task `s4-3d-3-r2`、locality `local`）。task `s4-3d-3` への stage は `unconfirmed` で失敗し、原因は、P10 の run の unity.log に別の session の Unity の process（P10 の run と同じ時刻に起動した他の task の全回帰ゲート）が handle を持ち続けていて読取共有で開けない事だった（P10 の step の「unity.log を読み取れません」と同じ原因と読む。他の session の process は止めていない）。そのため実行担当の置き場を写し、この log だけ ReadWrite 共有で読んだ bytes を写した物を収録元にし、別の task に置いた。取得案内の所在と状態は §0。run の head はローカル tag `evidence/s4-3d-3/2`（selection の head `171eea7a`。P13r 以外の run の head `1ecaada2` はその祖先）で到達可能に保つ。

### 全回帰ゲート（revision 2、2026-12-13）

- 状態: 通過（`19995c554d9240ab2317059638f6c6b7df81aa26`。既知の失敗 9 件を `flow.md`「既知の失敗の受容」で受容）。revision 1 の `4d60106a` の通過（上の「全回帰ゲート」）は持ち越していない。
- 担当: 実行担当は別の subagent の session（検証の側。実装の session ではない）。合否の読みと受容の判断は判定 C の判断担当（Claude Code の subagent。B と同じモデルの別 session で、共通の盲点がありうる）が、生の記録を自分で読んで行った。
- head: `19995c55`（引き継ぐ commit。製品と test の tree は implementation head `bbf8e36b` と同じで、差分は本書だけ）。
- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -Filter '' -WithGraphics -OutputRoot <空の directory>`（見張りが `tools/run-tests.ps1` を空 filter・`-WithGraphics` で起動する）。
- step（今回の invocation。`invocationId` が run の directory と一致）: `status=failed`・`exitCode=1`、`failure` は「失敗したテストがあります」「XML root result が Passed ではありません」「Unity process が正常終了しませんでした: 2」の 3 行（失敗した test による Unity の終了コード 2）。`filter` 空、`withGraphics` 真、compile error 0。Unity は自然終了（見張りの `forcedStop` 偽、`watchExit` 0、`watchReason` `runner-exited`）。
- XML: total 4107 / passed 4048 / failed 9 / skipped 50 / inconclusive 0、root の result `Failed`。skipped 50 は revision 1 のゲートと同じ実 Player・実 build の end-to-end の case。
- 失敗した 9 件（XML の message）:
  - `OneStarMaker.Tests.BuildContent.Distribution.ContentCacheConcurrencyTests` の `AC9_CancelAfterTheLastPublication_IsAcquiredAndKeepsEveryLease`、`AC9a_FirstUnitAcquiredNewly_IsLeasedWhileTheSecondPreReads`、`AC9b_FirstUnitAlreadyInstalled_IsLeasedWhileTheSecondPreReads`、`AC9_SecondUnitDoesNotSucceed_ReturnsEveryLease(Fails)`、`(Canceled)`（00:21Z。lease を返した後の削除が `DeferredBusy (RevisionBusy)`）
  - `OneStarMaker.Tests.BuildContent.Distribution.ContentUnitAcquisitionTests` の `ProtectionEndsWithTheAcquisition_AndTheIndexCopyLeavesWithTheLastUnit`（`BudgetUnsatisfied`）と `SetCheck_ReservesTheIndexLikeWriteRevisionIndex("g3-copy-swept-with-the-last-unit")`（片付けが単位を隔離しない）
  - `OneStarMaker.Tests.BuildContent.Distribution.ContentUnitLeasedAcquisitionTests.CacheState_IsReadAgainAfterTheIndexCopyEvictsUnchosenUnits`（`BudgetUnsatisfied`）
  - `OneStarMaker.Tests.BuildContent.Distribution.ContentUnitRecordCopyTests.EvictingTheLastUnit_RemovesTheCopies_AndTheirUsage`（`BudgetUnsatisfied`、00:30Z）
- 切り分けの run: 同じ head で、どの Unity も動いていない事を確かめてから（見張りの `unityAtStart` 空）、失敗した 4 class の filter（`ContentCacheConcurrencyTests|ContentUnitAcquisitionTests|ContentUnitLeasedAcquisitionTests|ContentUnitRecordCopyTests`）と `-WithGraphics` で 1 回。step `status=passed`・`exitCode=0`・`failure` 空、compile error 0、自然終了。XML total 130 / passed 130 / failed 0、root の result `Passed`。上の 9 件は全て `Passed`。
- 受容の照合（`flow.md`「既知の失敗の受容」。ゲートの run は自然終了で step が在り compile error 0 なので、実行基盤の不成立ではなく test の failed で、受容の対象になる）:
  1. 今回の受け入れ条件・常時契約そのものの不成立ではない: 9 件は Runtime の content cache の lease・削除・予算の test で、このスライスの変更（`26f112ef..19995c55` の `docs` を除く差分は Editor の上書きの計画の `ContentOverlayPlanner.cs`・`ContentOverlayPlan.cs`、SampleGame の `PlayEntryOverlay.cs` と、その test・fixture）はこれらの test の code にも、その製品の code（`BuildContent/Distribution`、`ContentRevisionGate`、`RevisionProcessLease`）にも届かない（`Tests/BuildContent` からの参照も無い）。
  2. 同じ原因で悪化していないと説明できる: 失敗の signature は全て「他の process が revision を使用中で削除が遅れる・予算を満たせない」で、`RevisionProcessLease` は同じ Windows user の process 間の lease を `%LOCALAPPDATA%\OneStarMaker\RevisionLocks\v1` の lock file（key は revision の identity と target、path から作る）で調停する。fixture の revision は固定の値（`20261204T000000000Z-0123…`）なので、同じ test を流す別の Unity の process と lock を共有する。ゲートの run の開始時に、別の worktree（`s92-gate-44206c`）で別 session の全回帰ゲートの Unity（PID 23324）が動いていて（見張りの `unityAtStart`）、その run も同じ 4 class を（00:03〜00:13Z、Passed）流し、失敗の時刻（00:21〜00:30Z）にもまだ動いていた（その results.xml の最終書込みは 00:49Z）。同じ head で他の Unity が居ない時の切り分けの run では 9 件とも通り、revision 1 の head `4d60106a` のゲート（他の Unity は居なかった）でも 9 件は通っていた。並行する別の process の lease が実行条件の違いで、この変更による悪化ではない。
  3. 単独では通る test の、順序・共有状態・並行処理へのこの変更の影響: 共有状態は user 単位の lock の directory と別の process で、この変更はそこに届かない（1 の経路）。全 EditMode の順序の中で通る事は revision 1 のゲートで確かめていて、revision 2 の差分は上書きの計画の分類と文だけで、Distribution の test の順序・状態に届かない。疑いは残らないので、追加の流し直しはしない。
  4. 既知の課題へ結ぶ: Phase D の harvest で、進行役が `docs/handoff/PLAY_CONTENT_RESOLUTION_PROGRAM.md` の未解決の入力に「並行する全回帰（同じ Windows user の別の Unity の process）の間で、Distribution の cache の test（固定の revision の lease を `RevisionLocks` で共有する）が `DeferredBusy`・`BudgetUnsatisfied` で落ちる」を足して結ぶ（未実施。Phase D の票に書いた）。
- 受容した失敗: 上の 9 件。結んだ既知の課題: 4 のとおり（Phase D で program に足す）。
- 所要: ゲートの run は約 51 分（見張りの開始 00:14:07Z から終了 01:05:25Z）、切り分けの run は約 3 分。
- Evidence: ゲートの run と切り分けの run の XML・log・`step.json`・見張りの summary を、判定 C の bundle とは別に Artifact Storage に stage した（task `s4-3d-3-r2`、locality `local`）。取得案内の所在と状態は §0。

## 8. Phase C'

- 状態（工程ごと）: 独立レビュー 省略（risk: normal）、証拠の監査 省略（risk: normal）

## 9. Phase D

未着手
