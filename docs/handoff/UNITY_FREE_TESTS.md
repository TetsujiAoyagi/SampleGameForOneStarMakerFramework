# UnityFreeTests: Unity 側の NUnit テストを Unity なしで流す入口（HANDOFF、Phase A revision 1、未凍結）

## 0. メタデータ

- type: `slice`
- status: `A`（A3 統合案。外部計画レビュー 2 巡で完了。owner の凍結判断待ち）
- branch: `claude/unity-tests-outside-unity`（PR #268。Phase の流れの外で出した PoC の 2 commit（`88fca162`・`c459c458`）の上に、`develop` を取り込んでこの HANDOFF を足す）
- implementation base commit: `a947317e`（`develop` の head。branch はこれを取り込んでいる。レビューの対象の差分は、この base から implementation head までのうち `docs/handoff/` 以外の全部で、PoC の 2 commit を含む。PoC は Phase のレビューを通っていないので、発見 C は PoC の分も読む）
- implementation head commit: `未固定`
- A3 凍結記録: `未凍結`
- risk: `normal`（公開 API・asmdef・所有者・寿命・`SceneState`・Addressables・並行処理の製品 code を変えない。Unity 側の変更は型の宣言の file の移動と test の変更だけ。理由は §2.6 の D-9）
- owner: root（依頼者）
- created: 2026-12-11
- expires: 2027-01-31（期限時は owner が更新・廃止を判断する）
- harvest to: `tools/UnityFreeTests/README.md`（位置づけ、runtime の差の一覧、§7 の再測定の値）、owner 判断 2 の結果によっては `.agents/skills/osm-workflow/references/flow.md`「テストの段」
- Phase A snapshot の取得案内・状態: 未生成（機械向けの期待値 file を A3 で凍結しない。§5）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 未生成
- C' blind bundle の取得案内・状態: 未生成（`risk: normal` で独立レビューと証拠の監査を省く。§5）
- 入力の証拠（スパイク）: Artifact Storage の task `pr268-uft-spike`、取得案内は repo の外の置き場の `evidence-guides/pr268/`。Unity 側の比較の元は task `s4-3c-5` の判定 C（取り直し 2）の 2 つの bundle（取得案内は同じ置き場の `evidence-guides/s4-3c-5/` の prep-3 と evidence-3）。task `s4-3c-5` は bundle の取得のために resume してあり active で、再終了は owner の指示を待つ（この slice は触らない）
- 引継ぎ票: 次は owner の凍結判断。凍結の後、次の担当は Phase B（実装）。読む範囲は既定どおり。必要な権限: Unity の EditMode の限定 run（§5 の起点 filter。T1 として B が流してよい）、`dotnet` SDK 8 と nuget.org からの restore、`subst`。停止規則は §2.2 と §4 の差し戻しの条件。引き渡さないもの: なし

## 1. 目的と対象外

- 目的: Unity 側の NUnit テストのうち、エンジンに触れない群を、Unity を起動せずに .NET 8 で同じ source のまま流せるようにする。実装の担当が Unity の run の前に速く赤を見られる事が価値である。緑が何も検査していない場合（runtime の差で test の前提が崩れた、名指しした test が流れなかった）を緑と言わず、製品 code の写しと test の二重管理を持たない。合否の正本は Unity のままとする。
- 利用者: OSM の実装の担当（AI と人間。Phase B の実装中と差し戻しの修正の後）と、CI。
- 対象外:
  - 判定 C・証拠の監査・全回帰ゲートの証拠に使うこと。判定 C の patch run の下見に使うこと（§2.4 の U1）。
  - suite を増やすこと（今の 3 suite: `ContentDistribution`・`ScriptSystem`・`StandIns`）。Linux・macOS を標準の実行環境にすること。
  - Unity の `-testFilter` の書き方の全部を受けること（今の `;` 区切りの正規表現だけ）。
  - `ScriptMachineTests.cs` など、suite から外した file の分の検査。
- 現況:
  - PR #268 の PoC（`88fca162`・`c459c458`）: runner `tools/unity-free-tests.ps1`、共通の設定と代役（`JsonUtility`・`Debug`・`LogAssert`・`SerializeField`）、3 suite、runner の契約の test `tools/unity-free-tests.tests.ps1`、CI の 2 job。外部レビュー（PR のコメント）の P1・P2 は `c459c458` で対応済み。
  - 製品 code の写し `tools/UnityFreeTests/ContentDistribution/ContentEntryTableCopy.cs` と、それを守る `ProductCopyDriftTests`（`[UnityFreePreflight]` で filter に依らず先に流す）がある。写しの元は `ContentDirectoryIndex.cs` の末尾の `ContentEntryMatch`・`ContentEntryTable<T>` と、`BuildContentRoot.cs` の `BuildContentKind`。どちらの file も `Unity.Loading` か `ScriptableObject` を使うので丸ごとは link できない。
  - `JsonUtilityConformanceTests.cs` は `tools/UnityFreeTests/StandIns/` にあり、代役に対する期待値だけで、Unity で流していない。
  - スパイク（2026-12-11、PR のコメント 7616318921 で規則を固定、結果はコメント 7616564281）: S4-3c-5 の判定 C の patch 39 本を head `63a18541` で比べ、38 本が一致、P08 が見逃し（Unity は赤、.NET は緑）、偽赤 0、filter の選ぶ集合は 39 本とも一致、所要は Unity の約 1/8。答えは「緑を信用できない。位置づけは Phase B の早期 feedback に限る」。P08 の原因の見立て: 製品が cache root を `Path.GetFullPath` で正規化し（`ContentCacheStore.cs:251`）、.NET はそこで 8.3 の短い名前を長い名前へ展開する（Mono は展開しない）。そのため AC12 の別名の test（`ContentCacheConcurrencyTests.AC12_*`）は .NET では別名を通らず、検査として空になる。基準の run（B0）では Unity の限定 run の 99 件のうち 7 件（`SampleGame.Tests.Editor.Build` の AC10）が suite に無く、runner は何も言わずに 92 件で `passed` を返した。
  - `63a18541` から `a947317e` までに `unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent` と `unity/Assets/OneStarMaker/Tests/BuildContent` は変わっていない（`git diff --stat` が空）。スパイクの patch と Unity の結果は、この base でもそのまま使える。
  - runner の今の数え方: trx の `passed`・`failed` 以外を全部 `skipped` にまとめ、`failed` が 0 なら `passed`（`Read-TrxSummary` と状態の決め方）。`Assert.Inconclusive`・`Assert.Ignore` の test が在っても `passed` になる。
- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの | 誰がいつ決めるか | 目的からの正当化 |
|---|---|---|---|---|
| UC1 suite を流す | `-Suite`（任意）、`-Filter`（任意。`-Suite` が要る）、`-UnityAssets`（任意） | 対象の source（suite の `.csproj` の glob）、define、timeout、出力先の掃除、状態と終了コード、対象外と未一致の一覧 | 実行時の操作（利用者）。suite の中身は開発時の宣言 | 速く赤を見るには、触った所の test だけを選べる事が要る。`-UnityAssets` は別の worktree を流すため（既存） |
| UC2 suite を足す | `<Name>/<Name>.csproj` に link する folder と、外す file とその理由 | 共通の設定（`Directory.Build.props`）、代役、runsettings | 開発時の宣言（suite を足す担当） | どの source がエンジンに触れないかは人が判断する。この slice は suite を足さない（UC2 の手順の文書だけを直す） |

## 2. 意思決定と受け入れ境界

### 2.1 このスライスが答える問い

UnityFreeTests を、Phase B の早期 feedback の入口として、写しと test の二重管理を持たず、緑が空の検査を隠さない形で `develop` に入れてよいか。

### 2.2 進める最低条件

用語: **UFT** はこの仕組み（`tools/unity-free-tests.ps1` と `tools/UnityFreeTests`）。**対象外** は、選ばれたのに実行して結果を出さなかった test（`Inconclusive`・`Ignore`、filter がある run の `[Explicit]`）。**結果の正本** は NUnit の結果 XML（D-5）。

**不変条件（起きてはいけないこと）:**

- **I1 空の検査を緑と言わない。** runner は、対象外が 1 件でも在る実行、`-Filter` のどれかの部分が 1 件も当たらなかった実行、testhost が途中で終わった実行を、`status=passed`・exit 0 と報告しない。filter の無い run で選ばれなかった `[Explicit]` の test（Unity も流さない）だけは数えない。
  - 崩しうる既存の経路: (a) 製品の `Path.GetFullPath` が .NET で 8.3 を展開し、AC12 の別名の test が別名を通らずに `Passed` になる（スパイクの P08。`ContentCacheStore.cs:251`）。fixture の root そのものが 8.3 の部分を含む環境（`windows-latest` の `%TEMP%` は `RUNNER~1` を含む）では、前提の確かめを長い名前の字面と比べると誤って 8.3 を選ぶ（A2 R2-#1）。(b) runner が `NotExecuted` を `skipped` にまとめて `passed` を返す（`tools/unity-free-tests.ps1` の `Read-TrxSummary` と状態の決め方）。trx では `Inconclusive`・`Ignore`・`Explicit` がどれも `NotExecuted` に見え、message で見分けると message の無い呼び出しを取りこぼす（A2 R1-F3・R2-#3）。(c) filter の部分が suite に無い test を名指し、他の部分だけが流れて `passed`（スパイクの B0 の 7 件）。filter に `[Explicit]` と通常の test を混ぜると、adapter は `[Explicit]` を流さない（`RunnerContractFixtureTests.cs` の comment。A2 R2-#2）。(d) define の違いで、Unity と別の `#if` の枝が compile される。(e) 他の BCL と NUnit の版（Unity は `com.unity.ext.nunit` 2.1.0、UFT は NUnit 3.14.0）の振る舞いの差で test の前提が崩れる。(f) testhost が background thread の未処理例外や `Environment.FailFast` で途中で終わり、結果が途中までになる（Mono では log に出るだけの例外がある。A2 R2-#4）。(g) 既存の `Assert.Ignore`（`ContentCacheFixture.cs:103` の symlink、`:113` の大文字小文字を区別する directory、`ContentSha256Tests.cs:64` の native SHA-256）は環境で発火する（A2 R1-F1）。
  - 探索した境界: 3 suite が link する製品 source と test source。(a)〜(c)・(f)・(g) は code とスパイクの記録で確かめた。(d) は今の link 先で `#if UNITY_EDITOR_WIN` の 2 箇所だけを見た。(e) は未確認で、B の M2（D-6）で洗い出して一覧にするが、一覧の全部を閉じる事は求めない（未確認の差は README に test 名つきで残す）。
  - 検出の限界（I1 に含めない）: 1 つの filter の部分が suite の中と外の両方の test に当たる時、外の分が流れない事は検出しない（A2 R2-#11）。README に書く。
- **I2 Unity 側の製品の意味を変えない。** 型を分けても、namespace（`OneStarMaker.Runtime.BuildContent`）・assembly（`OneStarMaker.Runtime`）・可視性・member・enum の値と並び・serialized data は変わらない。
  - 崩しうる経路: enum の並びを変えて serialized の整数がずれる（`BuildContentEntry._kind`）。別の asmdef の下の folder に置く。移した宣言の本文、または残る 2 file の本文を書き換える。`BuildContentRoot.cs` の class の名前と file の名前の対応（ScriptableObject の MonoScript）を崩す。
  - 探索した境界: `Scripts/Runtime/BuildContent/` の下に asmdef が無い事、`BuildContentKind` の参照元（Runtime・Editor・test の 20 file 余り。全て `OneStarMaker.Runtime` を参照する assembly）。
- **I3 写しと二重管理を持たない。** slice の後、`tools/UnityFreeTests` は Unity 側の製品 code の写しを持たず、`JsonUtilityConformanceTests` の source は repo に 1 つだけで、その中に環境で切り替わる期待値（`#if`）を持たず、Unity と .NET の両方がそれを compile する。
  - 崩しうる経路: 写しが残る。StandIns に conformance の別の写しが残る。1 つの file の中で `#if` により期待値を 2 組持つ（A2 R2-#9）。将来の suite が写しを足す（README の規則で塞ぐ。機械の検査は作らない）。
- **I4 Unity の AC12 の検査を弱めない。** 別名の test の前提の確かめを足しても、Unity（Mono）の上では今と同じ別名の種類（8.3 が作れれば 8.3）で流れ、`Inconclusive` にならない。
  - 崩しうる経路: 前提の判定を誤り、Mono でも 8.3 を捨てて `subst` に替わる、または `Inconclusive` になる。
- **I5 runner の既存の契約を弱めない。** `c459c458` の契約（引数の誤りは何も流さず exit 2、該当なしは `no-tests` で赤、timeout は赤で後続も流れる、build の失敗は `build-failed` で前回の結果を残さない、`-UnityAssets` で別の Assets を流せる、結果行）は残す。dotnet の終了コードが 0 でなければ `passed` にしない。写しの guard の preflight だけは写しと一緒に消す（D-4）。
- **I6 runner は自分が作っていない file を消さない。** `-OutputRoot` に何を渡しても、runner は実行の前から在った file・directory を削除しない。
  - 崩しうる既存の経路: 今の runner は `Join-Path $OutputRoot $name` を無条件に再帰削除する（`tools/unity-free-tests.ps1:157`）。`-OutputRoot tools/UnityFreeTests` を repo root から渡すと suite の source を消す（外部再レビュー 2026-12-11T12:39Z の P1）。

**成立条件（起きなければならないこと）:**

- **E1** 3 つの型がエンジンに依らない file に在り、`ContentDistribution` suite がそれを link して compile し、写しと guard が消えている。Unity で compile し、型を使う test が通る。
- **E2** `JsonUtilityConformanceTests` が Unity 側の test assembly に在り、Unity の実物の `JsonUtility` で全て通り、同じ file が .NET の代役でも全て通る。実物と合わなかった期待値は実物に合わせ（代役も直す）、合わせられない case は理由を書いて消す。
- **E3** runtime の差で空になる型の test が、.NET で「緑」でなく「本物の検査で緑」か「対象外」になる。少なくとも AC12 の別名の test で、owner の PC の UFT では本物の検査（`subst`）で緑になる。runner は対象外と未一致を名前つきで出し、`status=incomplete` にする。
- **E4** 同じ型の差を洗う方法（D-6 の M1・M2）を B が 3 suite に当て、結果を README の一覧に残す。
- **E5** スパイクの patch 39 本を最終の head で流し直し、見逃しが 0、偽赤が 0、対象外は宣言した集合の中だけ。
- **E6** 位置づけ（早期 feedback であり、判定 C・全回帰の証拠にしない）が README と、owner 判断 2 の結果に応じて `flow.md` に書かれている。
- **E7** CI の `unity-free-tests`・`unity-free-tests-runner` が B の head で success で、CI の UFT でも AC12 が 8.3 で空のまま緑になっていない。

### 2.3 受け入れ条件

表・XML・結果 XML に無い小項目と、`Passed` でない小項目（`Inconclusive`・`Skipped` を含む）は、その AC が許すと書いた場合を除き証拠不足とする。Unity の limited run は §5 の起点 filter と同じ filter で 1 回取る。UFT は Windows（owner の PC）で取る。**宣言した対象外の集合** は、AC12 の 2 件と、B が §6 に名前を書いた M2 の分類 b の test だけとする。

| AC | 条件 | 検証 | 紐付け |
|---|---|---|---|
| AC1 型の分割 | (a) `unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/ContentEntryMatch.cs` が `ContentEntryMatch` と `ContentEntryTable<T>` を、同じ folder の `BuildContentKind.cs` が `BuildContentKind` を宣言し、どちらも `UnityEngine`・`UnityEditor`・`Unity.*` を `using` しない。`#nullable enable` が先頭に在り、`.meta` が在る。(b) 移した宣言の本文が base の本文と一致する（`ContentDirectoryIndex.cs` の `internal static class ContentEntryMatch` の直前の comment から namespace の閉じの前まで、`BuildContentRoot.cs` の enum の comment と宣言の行）。head の `ContentDirectoryIndex.cs`・`BuildContentRoot.cs` は、base から移した範囲と `using` の行を除いた text と一致する。どちらも空白の行の差だけを許す。namespace は `OneStarMaker.Runtime.BuildContent` のまま。新しい asmdef は無い。(c) repo に `ContentEntryTableCopy.cs`・`ProductCopyDriftTests.cs`・`RepoPaths.cs` が無く、`UnityFreePreflight`・`OsmRepoRoot`・`OsmUnityAssets` の文字列が `tools/` と `.github/` に無い。`tools/` の `.cs` に `class ContentEntryMatch`・`class ContentEntryTable`・`enum BuildContentKind` の宣言が無い（file の名前を変えた写しを拒む。型の名前まで変えた手書きの同等物は機械では拒まず、発見 C が diff を読む。I3）。(d) `ContentDistribution.csproj` が (a) の 2 file を `$(UnityAssets)` から link する。(e) Unity の limited run で `ContentPurposeIndexTests`・`ContentRevisionIndexTests`・`OneStarMaker.Tests.Editor.Build.Units` の test が全て `Passed` | (a)(c)(d) は file と検索、(b) は判定 C が base と head の text を比べる（offline）、(e) は Unity の XML | E1、I2、I3 |
| AC2 conformance の共有 | (a) `JsonUtilityConformanceTests` を宣言する file が repo に 1 つだけで、`unity/Assets/OneStarMaker/Tests/BuildContent/Distribution/JsonUtilityConformanceTests.cs`（namespace `OneStarMaker.Tests.BuildContent.Distribution`、`#nullable enable`、`.meta`）に在り、`#if`・`#elif` を含まない。(b) Unity の limited run でその class の test case が全て `Passed`。(c) UFT の `ContentDistribution` の全件 run でも全て `Passed` で、test case の名前の集合が (b) と一致する。(d) 基準の集合は PoC の版の 10 method（`ToJson_WritesSerializedFieldsInDeclarationOrder`・`ToJson_NullStringArrayAndObject_AreWrittenAsEmptyValues`・`ToJson_PrettyPrint_UsesFourSpacesAndLineFeeds`・`ToJson_EscapesQuotesBackslashesAndControlCharacters`・`FromJson_MissingFieldsKeepInitializerValues_AndUnknownKeysAreIgnored`・`FromJson_ReadsOnlySerializedFields`・`FromJson_RoundTripsWhatToJsonWrote`・`FromJson_EmptyText_ReturnsNull`・`FromJson_BrokenText_ThrowsArgumentException` の 3 case・`FromJsonOverwrite_KeepsFieldsTheTextDoesNotMention`）。期待値の変更を消去より優先し、変えた期待値と消した case（method か case か assert）を §6 に列挙して、それぞれに Unity の T1 の観測（変える前の失敗の message）を添える。消してよいのは、Unity の実物の振る舞いが run ごとに定まらない、または代役をその振る舞いに合わせると製品が頼る他の振る舞いが崩れる、のどちらかを §6 に示した物だけ。method の半数以上を消す、または製品の配信の code が使う振る舞い（null の文字列と配列、欠けた field、壊れた入力の例外）の case を消す必要が出たら §4 の差し戻しの条件 | file・検索、Unity の XML、UFT の結果 XML、§6 | E2、I3 |
| AC3 別名の test の前提 | (a) Unity の limited run で `ContentCacheConcurrencyTests.AC12_ReadLeaseThroughTheLongName_ProtectsAgainstEvictionThroughTheAlias` と `.AC12_LiveReservationThroughTheLongName_SurvivesTheSweepThroughTheAlias` が `Passed` で、出力の別名の記述（D-5 の診断の行）の種類が `8.3`。(b) owner の PC の UFT の `ContentDistribution` の全件 run で、同じ 2 件が `Passed` で種類が `subst`。(a)(b)(c) のどれでも、`Passed` の診断の行の `GetFullPath(別名)` と `GetFullPath(長い名前)` は違う（前提が test の中で成り立っていた事。D-5 の helper の assert）。(c) CI の UFT の結果 XML（upload した artifact）で、同じ 2 件は「`Passed` で種類が `subst`」か「対象外で、診断の行が subst を試して作れなかった事を示す」のどちらか。どこでも `Passed` で種類が `8.3` は不合格。(d) スパイクの P08 の patch（bytes は S4-3c-5 の prep-3 の bundle のまま）を最終の head に当てた owner の PC の UFT の run で、`AC12_LiveReservation…` が `Failed` | Unity の XML の output、UFT の結果 XML の output と result | E3、E7、I1(a)、I4 |
| AC4 runner の対象外・未一致・出力先 | runner の test（`tools/unity-free-tests.tests.ps1`）に次の case が在って通る。(a) message の在る `Assert.Inconclusive` と、message の無い `Assert.Inconclusive()` の固定の test を、それぞれ選ぶと exit 1、`status=incomplete`、結果行の `notApplicable=1`、その full name を持つ `UNITY_FREE_TEST_NOT_APPLICABLE` の行。(b) `Assert.Ignore` の message の在る・無いの固定の test で同じ。(c) StandIns の filter の無い全件 run は `[Explicit]` の test を対象外に数えず `status=passed`。(d) 通常の test と `[Explicit]` の test を混ぜた filter は exit 1・`status=incomplete` で、`[Explicit]` の test が対象外の行に出る。(e) 2 つの部分の filter で一方が何にも当たらないと exit 1、`status=incomplete`、その部分を持つ `UNITY_FREE_TEST_UNMATCHED` の行が出て、他方の test は流れている。大文字小文字だけが違う部分も未一致になる。全部の部分が当たらない時は今のとおり `no-tests`。(f) `Environment.FailFast` の固定の test を選ぶと exit 1 で、`status` は `failed` か `no-results`（`passed`・`incomplete` でない）。(g) `Failed` と対象外が同じ run に在ると `status=failed`。(j) 一時の directory に置いた印の file と、`-OutputRoot` に渡した既存の directory（suite の名前の子を持つ物）が、runner の実行の後も残っている。同じ `-OutputRoot` で 2 回流すと、2 つの結果の directory が別に在る。(k) `[Explicit]` の test だけを選ぶ filter は `passed` にならない。(i) `Environment.Exit(0)` の固定の test を選ぶと exit 1 で、`status` は `no-results`（結果 XML が無いか、root の `test-run` の `total` が数えた `test-case` の数と合わない、または root の `result` が無い）。(h) PoC の既存の case（引数の誤り 8 件、選択と件数、timeout、build の失敗と古い結果、`-UnityAssets` に写した Assets での filter 付きの緑）が残って通る。(a)(b)(d)(f)(i) の固定の test は `[Explicit]` にして通常の全件 run に混ぜない | runner の test の出力 | E3、I1(b)(c)(f)、I5、I6 |
| AC5 同じ型の差の洗い出し | (a) M1: §5 の M1 の手順で得た symbol を全て、UFT（Windows）と Unity の EditMode（Windows）での値つきで §6 に表にし、違う symbol が無いか、在れば扱い（props で定義、file を外して理由、README の一覧）を書く。(b) M2: §5 の M2 の正規表現の各 hit を、file と行、その経路を通る test、分類（a: test の判定は差に依らない / b: test が前提を確かめて対象外か本物の検査になる / c: 未確認）つきで §6 に表にする。(c) README の「Unity と結果が違いうる点」に、分類 b と c の全行が test 名つきで在り、M1・M2 の手順と表を取った head が在る | 判定 C が §5 の手順を自分で head に当て、symbol と hit の集合が §6 の表と一致する事を確かめる | E4、I1(d)(e) |
| AC6 スパイクの patch の流し直し | 最終の head で、スパイクの 39 本を 1 本ずつ当てて owner の PC の UFT を流し、スパイクの規則（PR のコメント 7616318921）で照合する。変更は 2 つ: F が対象外の組は「対象外」に数え、それが宣言した対象外の集合の外なら NO-GO。(a) 39 本全てが最終の head で `git apply --check` を通り、どの run も `build-failed`・`no-results` でない（当たらない patch か不成立の run が 1 本でも在れば判定不能、半数以上なら「測れなかった」）。patch の run の状態の写し: `build-failed`・`no-results`・patch が当たらない → 判定不能（証拠が取れない）。`failed`・`passed` → 名指しの test の組の比較。`incomplete` → 対象外と未一致の名前を見て、宣言した集合の中なら組の比較（その組は対象外）、外なら NO-GO。`no-tests` → NO-GO（名指しの test が suite から消えた）。timeout の `Failed` はスパイクの規則の「一致（赤・timeout）」で、通常の一致（赤）と別に件数を出す。timeout が出た run では、結果 XML の開始時刻が timeout の test より後の組を比較に使わず判定不能にする（切られた test の処理が残りうる。README の規則）。U の再利用の条件（全部を満たす。満たさない patch は判定不能）: その patch が触る file が、base からこの slice が変えた file に無い（`git apply --numstat` と `git diff --name-only a947317e <head>` の突き合わせ）。この slice が変えた test の file の差分が `CacheRootAlias` の中と `JsonUtilityConformanceTests` の移動だけで、`CacheRootAlias` の source が製品の型（`OneStarMaker.Runtime` の名前空間の型）を参照しない（別名の選び方が製品に依らず、patch を当てても Unity の選ぶ種類が AC3 (a) と同じになる）。(b) 見逃しの組 0、偽赤の組 0。(c) 基準（B0、patch なし、限定 filter）は実行した test が全て `Passed`（宣言した集合の対象外は許す）で、`UNITY_FREE_TEST_UNMATCHED` の部分は suite に無い test（スパイクで欠けた `SampleGame.Tests.Editor.Build` の AC10 の 7 件）だけ | 判定 C の offline の照合（§5）。U はスパイクと同じ S4-3c-5 の判定 C の evidence-3 の XML | E5、I1 |
| AC7 位置づけの文書 | `tools/UnityFreeTests/README.md` の「位置づけ」に、早期 feedback である事、判定 C・証拠の監査・全回帰の証拠にしない事、`incomplete` の読み方（既存の `Assert.Ignore` の 3 箇所と、その環境の条件を test 名つきで）、検出の限界（I1）が在る。代役を変えたら `ContentDistribution` を流す事が在る。owner 判断 2 が推奨（§2.7）なら、`flow.md` の「テストの段」に §2.7 の 1 項が在る | 文書の検索 | E6 |
| AC8 CI | この slice が作る CI の job そのものが動く事の確かめで、他の slice の判定やマージの条件に UFT の CI を使う意味ではない（D-10）。判定する head の PR の CI で、`unity-free-tests`（3 suite）と `unity-free-tests-runner` が success | CI の run | E7 |

**合格例・不合格例（AC3・AC4）:** owner の PC の UFT で AC12 の 2 件が `Passed` で種類が `subst` なら AC3 (b) は合格。owner の PC で `subst` が作れず対象外なら、AC3 (b) は判定不能（§2.7）。CI で `subst` が作れず対象外なら、AC3 (c) は合格だが suite の `status=incomplete` で AC8 が落ちる（§4 の差し戻しの条件）。どこでも `Passed` かつ種類 `8.3` は、前提の確かめが効いていないので不合格。Unity で種類 `subst` は、前提の確かめが Mono でも発火したので不合格（I4）。ただし診断の行が「短い名前が作れなかった」を示す時は判定不能。

### 2.4 ここでは答えない問いと所有する後続スライス

- **U1 判定 C の patch run の下見へ広げるか。** この slice の E5 の値（対象外の扱いを入れた後の再測定）を材料に、owner が決める。所有: owner の判断の後に切る slice（名前は未定。program は無い）。
- **U2 suite を増やす。** README の「cache 以外へ広げる時の候補」（PR #268 本文の表）が入力。所有: 未定（必要になった slice が切る）。
- **U3 Unity の `-testFilter` の書き方の残り（`!` の否定、category など）と、実物との突き合わせ。** スパイクの Q2 で限定 filter の形は 39 本とも一致した。所有: 未定。
- **U4 M2 の分類 c（未確認の差）を確かめて閉じる。** Mono での probe が要る。所有: 未定（差が見逃しとして表に出た時に、その slice が扱う）。

### 2.5 担当が決めた設計（A1、A3 で A2 の指摘を反映）

- **D-1 PR。** PR #268 を更新する（新しい PR にしない）。PoC の commit・外部レビュー・スパイクの計画と結果が同じ PR に在り、Phase B は同じ tools を直すので、履歴を 1 つに保つ。`develop` は merge で取り込む（force push しない）。
- **D-2 型の置き場。** `ContentEntryMatch` と `ContentEntryTable<T>` は 1 つの file `ContentEntryMatch.cs`（表は規則を使う唯一の型で、規則を 2 箇所に書かない comment の意図とも合う）、`BuildContentKind` は `BuildContentKind.cs`。どちらも `Scripts/Runtime/BuildContent/`（今の宣言と同じ folder、同じ asmdef）。`ContentDirectoryIndex.cs` と `BuildContentRoot.cs` からは宣言を消すだけで、不要になった `using` だけを外す。
- **D-3 conformance の置き場。** `unity/Assets/OneStarMaker/Tests/BuildContent/Distribution/`。代役に頼る製品は配信の code（manifest・cache の記録）で、`ContentDistribution` suite の glob がそのまま拾うので、link の配線を足さない。StandIns からは消し、README に「代役を変えたら `ContentDistribution` を流す」と書く（StandIns から同じ file を link すると同じ test が 2 suite で走るので採らない）。期待値は B が Unity の T1 で実物に当てて決める（代役から期待値を作らない）。file に `#if` を置かない。
- **D-4 preflight を消す。** `[UnityFreePreflight]`・runner の preflight の段・`RepoPaths.cs`・props の `AssemblyMetadata`・runner の test の写しの負の対照は、写しを守るためだけに在った置き換えの残骸なので消す。runner の test の写した Assets の block は、写しの負の対照だけを消し、`-UnityAssets` での filter 付きの緑の case は残す。README の規則は「写しを置かない。型を分ける」にする。
- **D-5 runtime の差の扱い。** 理想は「test が自分の前提を、製品が使うのと同じ API と同じ比較で確かめ、前提が崩れたら別の本物の形か対象外になる」で、runner の除外の一覧（名前で外す）は採らない（一覧は腐り、Unity の側の test も強くならない）。
  - **AC12 の別名（`ContentCacheConcurrencyTests.CacheRootAlias`）:**
    - 前提の assert: 選んだ別名について、`Path.GetFullPath(別名).TrimEnd('\\')` と `Path.GetFullPath(長い名前).TrimEnd('\\')` が違う事を helper が `Create` の終わりで assert し（成り立たない別名は返さない）、test は返った別名をそのまま store に渡す。診断の行は補助の記録。
    - 8.3 を選ぶ条件: 短い名前が取れて、かつ `Path.GetFullPath(短い名前).TrimEnd('\\')` と `Path.GetFullPath(長い名前).TrimEnd('\\')` が `OrdinalIgnoreCase` で違う（製品の比較 `ContentCacheStore.cs:704-705` と同じ形）。違わなければ `subst` へ進む。
    - `subst` の形: drive を長い名前の親の folder に当て、別名を `<drive>:\long-named-cache-root` にする（8.3 の別名と同じく drive の root でない path にする）。別名を作った後、長い名前の側に置いた印の file が別名から見える事を確かめ、見えなければその drive を外して次の文字へ進む。
    - `subst` の掃除と寿命: drive は machine 全体の資源で、timeout や process の kill では `Dispose` が走らない。`Create` の冒頭で `subst` の一覧を読み、target が `long-named-cache-root` で終わり、かつ target の directory がもう無い割り当てだけを外す（利用者の他の割り当てに触れない）。所有者は `CacheRootAlias`、寿命は `Dispose` まで。
    - 診断: 記述の行（`Describe()`）と `Inconclusive` の message に、選んだ種類、`GetShortPathName` の結果、`GetFullPath(短い名前)` と `GetFullPath(長い名前)`、8.3 を選ばなかった理由、`subst` を試した文字ごとの終了コードを含める。`TestContext.WriteLine` の出力が Unity の XML と UFT の結果 XML に出る事を、B が T1 と UFT の最初の run で確かめて §6 に書く。どちらも作れなければ今のとおり `Inconclusive`。
    - Mono では 8.3 のまま（I4）、.NET では `subst` の本物の別名で流れる。
  - **runner の結果の正本:** runsettings の NUnit の節で adapter の `TestOutputXml` を有効にし、NUnit の結果 XML（`test-case` の `fullname`・`result`・`label`・`site`）から分類する。trx は CI の artifact として残すが、分類と件数には使わない。分類: `Passed`、`Failed`（`label` が `Error`・`Cancelled`・timeout を含む）、対象外（`Inconclusive`、`Skipped` の `Ignored`、filter がある run の `Skipped` の `Explicit`）、数えない（filter が無い run の `Skipped` の `Explicit`）。結果 XML が無い、testhost が途中で終わった（dotnet の終了コードが 0 でなく、`Failed` も無い）、または完了を確かめられない（root の `test-run` の `result` が無い、`total` が数えた `test-case` の数と合わない）時は `no-results`。
  - **状態の優先:** `build-failed` > `no-results` > `failed`（`Failed` が 1 件以上、または dotnet の終了コードが 0 でない）> `no-tests` > `incomplete`（対象外か未一致が 1 件以上）> `passed`。結果行に `notApplicable=` と `unmatched=` を足し、test ごとに `UNITY_FREE_TEST_NOT_APPLICABLE suite= test=<fullname> result= label= message=<最初の行>`、部分ごとに `UNITY_FREE_TEST_UNMATCHED suite= part=` を出す。
  - **filter の部分ごとの照合:** 部分ごとに、runner が NUnit に渡すのと同じ正規表現を、結果 XML の `fullname` に、大文字小文字を区別する `[regex]::IsMatch` で当てて件数を数える（PowerShell の `-match` は使わない）。0 件の部分が在れば `incomplete`。全部が 0 件なら `no-tests`。
  - **形:** 結果 XML を読んで分類と部分ごとの件数を返す処理を 1 つの関数にまとめ、状態の決め方から分ける。file は増やさない。
  - **出力先（I6）:** 実行ごとに `<OutputRoot>/<suite>/<UTC の時刻>-<短い guid>/` を新しく作ってそこへ書き、既に在る directory は削除しない（`New-Item` が既存の directory を返す時は別の名前で作り直す）。結果行の `results=` はその directory の結果 XML を指す。前回の結果と混同しない契約は、新しい directory で保つ。CI の upload の path（`TestResults/unity-free/<suite>/`）はその親なので変えない。
  - `passed` は `Passed` が 1 件以上の時だけ（0 件なら `no-tests`。全件が対象外なら `incomplete`）。
  - 終了コードは 0 / 1 / 2 のまま。`incomplete` は 1 に入れる（0 は「選んだ物が全て本当に緑」だけ）。
  - 結果 XML の `label` で見分けられない場合（adapter の版が値を出さない等）は、§4 の差し戻しの条件。
- **D-6 同じ型の差を洗う方法。** 3 段で、B が M1・M2、判定 C が M3 を行う。手順の正本は §5 で、A3 で固定する。
  - **M1（define）:** 3 suite が実際に compile する source の `#if`・`#elif` の symbol を全て抜き出し、UFT と Unity（EditMode・Windows）の値を比べる。Unity の値は、Unity が compile に使った引数から取る（§5）。
  - **M2（BCL と NUnit の振る舞い）:** §5 の正規表現で同じ source を検索し、hit ごとに分類する。正規表現は「.NET 8 と Mono、NUnit 3.14 と Unity の NUnit で振る舞いが違いうる」候補で、差の実在は確かめていない（8.3 の展開だけが確かめた事実）。NUnit の版の差そのものは分類 c の 1 行として README に書く。
  - **M3（実測）:** 判定 C がスパイクの patch 39 本を最終の head で流し直す（AC6）。Unity の結果はスパイクの物を使う。理由は、AC1 (b) で移した宣言と残る 2 file の意味が変わらない事を機械的に確かめ、AC3 (a) で最終の head でも Mono が 8.3 を選ぶ事を見て、AC6 (a) で 39 本が最終の head にそのまま当たる事を確かめるから。別名の選び方は BCL だけを見て製品に依らないので、patch を当てても Unity の選ぶ種類は変わらない。
  - 分類 b に入れるには、その test に D-5 の AC12 と同じ形の前提の確かめ（同じ API・同じ比較・診断の行）を入れ、§6 の宣言した対象外の集合に名前を書く。M2 で新しく b に入れる test が出たら、B 適応として入れてよい（test の側の変更だけで、製品を変えない）。製品を変える必要が出たら §4 の差し戻しの条件。
- **D-7 runner の test の固定の test。** 対象外の負の対照（message の在る・無い `Inconclusive` と `Ignore`）と `Environment.FailFast` の負の対照は StandIns の `RunnerNegativeControls`（`[Explicit]`）に足す。
- **D-8 NuGet。** PoC の 3 package（`Microsoft.NET.Test.Sdk` 17.11.1、`NUnit` 3.14.0、`NUnit3TestAdapter` 4.6.0）を版の固定で使う。restore に nuget.org が要る。restore の失敗は `build-failed` に入る（今のとおり）。既存の `tools/*OfflineTests` は移さない。許容は凍結の承認の中で owner が確かめる（§2.7）。
- **D-9 risk。** `normal`。製品の変更は宣言の file の移動だけで意味を変えず（AC1 (b) で機械的に確かめる）、Unity の test の変更は AC12 の別名の選び方と conformance の追加だけ。誤りの影響は test の側に留まり、Unity の run が見る（I4 は AC3 (a)）。
- **D-10 CI。** CI の UFT は非権威の検査で、branch protection の必須の check にせず、他の slice の判定 C・全回帰・マージの条件にしない（owner 判断 2 の A の「非権威」はこの意味）。この slice の AC8 は、この slice が作る job が動く事の確かめで、その意味とは別である。job の構成は PoC のまま（`windows-latest`、3 suite の matrix と runner の test、結果の upload）。upload する物に結果 XML を含める。`incomplete` は exit 1 なので CI は赤になる。CI で別名が作れず AC12 が対象外になった場合、または既存の `Assert.Ignore` が発火した場合は §4 の差し戻しの条件で扱う（CI の合否の規則を緩めて通さない）。

### 2.6 スライス分割の判断

契機: Unity 側の変更（型の分割、conformance の移動、AC12 の前提）と tools の変更が 1 つに在る。分割しない。型の分割と conformance の移動の変更理由は「UnityFreeTests が写しと二重管理なしに link できる事」だけで、別の slice にすると写しが `develop` に残る期間ができる。AC12 の変更は runtime の差の扱いそのもので、この slice の問いに属する。高リスクの初回実機の未知も無い。外部レビューは型の分割に「別の小さな Phase A」を提案したが、上の理由で同じ slice の受け入れ条件（AC1 (b) で意味を変えない事を機械的に確かめる）にした。

### 2.7 判定定義・停止規則・未決事項

- 判定定義: AC1〜AC8 の全てを満たせば GO。どれかが不成立、または証拠不足なら NO-GO。次は判定不能とし、owner に返す: AC3 (a) で Unity の種類が `subst` で、診断の行が「短い名前が作れなかった」を示す（判定機に 8.3 が無い）。AC3 (b) で owner の PC で `subst` が作れず対象外（診断の行が全ての文字の失敗を示す）。AC6 (a) で当たらない patch か不成立の run が在る（半数以上なら「測れなかった」）。診断の行が無く理由を区別できない対象外は判定不能でなく NO-GO（D-5 の診断の欠落）。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約: Unity 側の `.cs` は先頭に `#nullable enable`、`record` を使わない、Editor code を Runtime に置かない、asmdef の参照を足さない、path は `tools/path-budget.json`（repo 相対 150 文字）、テストで `Task.Delay`・`Thread.Sleep` を使わない、破棄されうる `UnityEngine.Object` に `?.`・`??` を使わない、新しい Unity の file には Unity が作る `.meta` を付ける。
- 未決事項（owner の価値判断）:

**owner 判断 2: `flow.md` での位置づけ。** スパイクの答えは「緑を信用できない。Phase B の早期 feedback に限る」だった。

| 選択肢 | 何が変わるか |
|---|---|
| **推奨: A. Phase B の任意の早期 feedback と、CI の非権威の検査** | `flow.md` の「テストの段」に 1 項を足す: 「**UnityFreeTests（任意）。** 実装中と差し戻しの修正の後に、T1 の Unity run の前の早期 feedback として `pwsh tools/unity-free-tests.ps1` を流してよい。結果は T1・判定 C・証拠の監査・全回帰の証拠にせず、緑を Unity の緑の代わりにしない。CI の `unity-free-tests` も同じ扱い。」判定 C の手順は変えない。Unity の実行回数は変わらず、変わるのは B の中で赤を見るまでの時間だけ |
| B. A に加えて、判定 C の patch run の下見 | 判定 C の手順に「patch ごとに UFT で先に流し、赤にならない patch を Unity の前に見つける」段を足す。下見の緑を信じて Unity の run を省くことはできない（スパイクの P08）。E5 の再測定の前に決めると、見逃しの型が残っているかを知らずに手順を足すことになる |
| C. CI だけ | `flow.md` を変えない。README と CI の job だけ。B の担当は手元で流してよいが、工程の上の位置が無い |

推奨の理由: スパイクの写しの規則が「見逃しが 1 件以上なら早期 feedback に限る」と run の前に決めていた。B は E5 の再測定の後に U1 として判断できる。C は、速く赤を見る価値（PoC の目的）を工程に載せない。

**凍結の承認の中で確かめる事:** 採否（owner 判断 1）は owner の「開発したい」で採る前提にした。NuGet の 3 package への依存（D-8）を許すかを、凍結の承認で確かめる。許さない場合は、この計画は成り立たない（Unity 側の test file をそのまま流すには NUnit が要る）。

## 3. 責務マップ

| file | 責務 | 変更理由・内容 | 所有者・寿命・依存 | 公開面 | テスト境界 | 行数（今 → 見込み） |
|---|---|---|---|---|---|---|
| `unity/.../Runtime/BuildContent/ContentEntryMatch.cs`（新規、`.meta`） | 要求と entry の表の一致の規則 | `ContentDirectoryIndex.cs` から移す | `OneStarMaker.Runtime`、BCL だけ | internal のまま | 既存の `ContentPurposeIndexTests` 等 | 0 → 約 50 |
| `unity/.../Runtime/BuildContent/BuildContentKind.cs`（新規、`.meta`） | entry の種別の enum | `BuildContentRoot.cs` から移す | 同上 | public のまま | 同上 | 0 → 約 8 |
| `unity/.../Runtime/BuildContent/ContentDirectoryIndex.cs` | 登録した directory の索引 | 末尾の 2 型の宣言と不要な `using` を消す | 変わらない | 変わらない | 変わらない | 199 → 約 152 |
| `unity/.../Runtime/BuildContent/BuildContentRoot.cs` | Content Directory の root の asset | enum の宣言を消す | 変わらない | 変わらない | 変わらない | 108 → 約 105 |
| `unity/.../Tests/BuildContent/Distribution/JsonUtilityConformanceTests.cs`（StandIns から移す、`.meta`） | 製品が頼る `JsonUtility` の振る舞いの期待値 | 移動、namespace、Unity の実物に合わせた期待値 | `OneStarMaker.Tests`（既存の参照だけ） | なし | Unity と UFT の両方 | 130 → 約 130 |
| `unity/.../Tests/BuildContent/Distribution/ContentCacheConcurrencyTests.cs` | cache の並行の test | `CacheRootAlias` の前提の確かめ・`subst` の形・掃除・診断（D-5）。所有者は `CacheRootAlias`、`subst` の drive の寿命は `Dispose` まで、残った割り当ては次の `Create` が外す | 変わらない | なし | AC12 の 2 件 | 1164 → 約 1210。500 行を超える既存の file。分けない（変更は helper の中だけで、file の責務は変わらない） |
| `tools/unity-free-tests.ps1` | runner | 結果 XML の分類、対象外・未一致・`incomplete`、状態の優先、実行ごとの出力先（I6）、preflight を消す | tools、`dotnet` | 結果行の欄と状態の値 | `unity-free-tests.tests.ps1` | 215 → 約 280 |
| `tools/unity-free-tests.tests.ps1` | runner の契約の test | AC4 の case を足し、写しの負の対照を消す | tools | なし | 自身 | 146 → 約 210 |
| `tools/UnityFreeTests/StandIns/RunnerContractFixtureTests.cs` | runner の test の固定の test | 対象外と FailFast の負の対照 5 件 | StandIns | なし | runner の test | 47 → 約 65 |
| `tools/UnityFreeTests/StandIns/StandIns.csproj` | suite の定義 | conformance が在る前提の comment を直す | tools | なし | suite | 14 → 約 13 |
| `tools/UnityFreeTests/ContentDistribution/ContentDistribution.csproj` | suite の定義 | 2 file を link、写しを消す、「Stand-ins and guards」の comment と `*.cs` の include の意味を直す（`NonWindows/` 以外の suite 固有の file が無くなる） | tools | なし | suite | 47 → 約 45 |
| `tools/UnityFreeTests/Directory.Build.props` | 共通の設定 | `AssemblyMetadata` を消す。M1 で要れば define を足す | tools | なし | 全 suite | 49 → 約 45 |
| `tools/UnityFreeTests/UnityFreeTests.runsettings` | 実行の設定 | `TestOutputXml` を足す（出力先は runner が実行ごとに渡す） | tools | なし | 全 suite | 13 → 約 15 |
| `.github/workflows/offline-checks.yml` | CI | upload する物に結果 XML を含める（出力先の directory が同じなら変更なし） | CI | なし | CI | 145 → 145〜147 |
| `tools/UnityFreeTests/README.md` | 使い方・位置づけ・違いうる点 | AC5 (c)・AC7、写しの段を消す、M1・M2 の手順 | 公開面（`tools/**/README.md`） | 文書 | docs-audit | 73 → 約 130 |
| 削除: `ContentEntryTableCopy.cs`・`ProductCopyDriftTests.cs`・`Shared/RepoPaths.cs`・`StandIns/JsonUtilityConformanceTests.cs` | | D-4・D-3 | | | | −289 |
| `.agents/skills/osm-workflow/references/flow.md` | 工程の規則 | owner 判断 2 が A の時だけ 1 項 | workflow | 文書 | docs-audit | 160 → 161 |

## 4. 実装計画

- 順序:
  1. 型を分ける（D-2）。suite の csproj を 2 file の link にし、写し・guard・preflight・`RepoPaths`・`AssemblyMetadata` を消す（D-4）。Unity で compile を確かめる。
  2. conformance を Unity 側へ移し（D-3）、Unity の T1（起点 filter）で流す。失敗した期待値は Unity の観測に合わせ、代役を直す。合わせられない case は理由を書いて消す。変えた期待値・消した case と Unity の観測を §6 に書く（AC2 (d)）。
  3. まず変更の前の helper のまま、UFT（net8 の testhost）で AC12 の 2 件を流し、別名の種類・入力の 2 つの path・2 つの store の `RootPath` を test の出力に出して、net8 で `GetFullPath` が 8.3 を展開する事（スパイクの見立て）を確かめ、Unity の記録（S4-3c-5 の evidence-3 の AC12 の output）と並べて §6 に書く。見立てと違えば、helper を変える前に §4 の差し戻しの条件で扱う。次に `CacheRootAlias` の前提の確かめ・`subst` の形・掃除・診断（D-5）。診断の行には 2 つの store の `RootPath` も含める。Unity の T1 で AC12 の 2 件の診断の行が `8.3`、UFT で `subst` を確かめる。`TestContext.WriteLine` の行き先（Unity の XML、UFT の結果 XML）を §6 に書く。
  4. runner の結果 XML の分類・対象外・未一致・状態の優先（D-5）と runner の test（D-7、AC4）。
  5. M1・M2（§5 の手順）を流し、§6 に表、README に一覧と手順と head。分類 b に入れる test が出たら 3 と同じ形で前提の確かめを入れ、§6 の宣言した対象外の集合に書く。
  6. README（位置づけ、`incomplete` の読み方、既存の `Assert.Ignore` の 3 箇所、検出の限界、写しの規則、代役を変えた時）。owner 判断 2 が A なら `flow.md` の 1 項。
  7. UFT の全 suite（Windows）、runner の test、`contract-audit`・`docs-audit` を流し、PR へ push して CI を見る。CI の結果 XML で AC12 の種類を見る。
- Phase B から Phase A へ差し戻す条件: 型の分割に宣言の本文の変更が要る（I2）。conformance で、製品が頼る振る舞い（manifest・cache の記録の読み書き）を代役が実物に合わせられない（代役の設計の変更か、製品の変更が要る）。結果 XML の `label` で `Explicit` と `Ignored` を見分けられない。CI（`windows-latest`）で別名が作れず AC12 が対象外になる、または既存の `Assert.Ignore` が発火して CI が赤になる（D-10。CI の合否の規則か AC8 を変える判断が要る）。M2 で製品の変更が要る差が見つかる。
- 対象外を維持する方法: suite を足さない。判定 C・全回帰の手順に UFT を入れない（owner 判断 2 が B でも、この slice は `flow.md` の文言だけを書き、判定 C の手順の変更は U1 の slice）。

## 5. テストとレビュー計画

- 単体テスト: runner は `tools/unity-free-tests.tests.ps1`（AC4）。製品の新しいロジックは無い。
- 差し戻し中の起点 `-Filter`（Unity、`tools/run-tests.ps1`）: `OneStarMaker\.Tests\.BuildContent\.Distribution\.ContentPurposeIndexTests;OneStarMaker\.Tests\.BuildContent\.Distribution\.ContentRevisionIndexTests;OneStarMaker\.Tests\.BuildContent\.Distribution\.JsonUtilityConformanceTests;OneStarMaker\.Tests\.BuildContent\.Distribution\.ContentCacheConcurrencyTests\.AC12_;OneStarMaker\.Tests\.Editor\.Build\.Units\.`（C が根拠付きで変えてよい）。UFT は `-Suite ContentDistribution`・`-Suite StandIns` の全件。
- 判定必須テスト（GO 候補 head）:
  - Unity の限定 run 1 回（filter は起点と同じ）。AC1 (e)、AC2 (b)、AC3 (a)。
  - owner の PC の UFT の全 suite の全件 run。AC2 (c)、AC3 (b)。
  - runner の test 1 回。AC4。
  - AC1 (b) の text の比較、AC1 (a)(c)(d)・AC2 (a)・AC7 の file と検索、AC5 の M1・M2 の流し直し（offline）。
  - AC3 (d)・AC6 の patch の流し直し（owner の PC の UFT だけ、39 本と基準）。
  - AC3 (c)・AC8 の CI の結果と artifact。
- **M1 の手順（A3 で固定）:**
  - 対象の file: suite ごとに `dotnet msbuild <suite>.csproj -getItem:Compile -p:Configuration=Release` が返す項目の全部（実際に compile される file）。
  - symbol: 各 file の行に `^\s*#\s*(if|elif)\b(.*)$` を当て、捕えた式から `[A-Za-z_][A-Za-z0-9_]*` を全て取り、`true`・`false`・`defined` を除く。
  - UFT の値: 同じ csproj の `dotnet msbuild -getProperty:DefineConstants -p:Configuration=Release`。
  - Unity の値: Unity が `OneStarMaker.Runtime` と `OneStarMaker.Tests` の compile に使った引数の `-define:`（`unity/Library/Bee/` の下の rsp のうち、`-out:` が `Library/ScriptAssemblies/OneStarMaker.Runtime.dll`（`OneStarMaker.Tests.dll`）の物で、T1 の run の開始より後に書かれた物。該当が 2 つ以上あれば全部を列挙し、define が全て同じ事を確かめる。違えば判定不能。B は使った file の path と書かれた時刻を §6 に書く）。許す差: `OSM_UNITY_FREE_TESTS`（UFT の印。link 先の source は使わない事を M1 で確かめる）。
- **M2 の手順（A3 で固定）:** 対象の file は M1 と同じ。各行に次の正規表現（大文字小文字を区別）を当て、hit を全て表にする。
  - path: `\bGetFullPath\s*\(`、`\bGet(Short|Long)PathName\b`、`\bPath\.Combine\s*\(`（長い path の観点。test の file だけ）
  - file と directory: `\bFileShare\.`、`\bFileOptions\.DeleteOnClose\b`、`\bFile\.(Replace|Move)\s*\(`、`\bDirectory\.(Delete|Move)\s*\(`、`\bFileAttributes\.ReparsePoint\b`
  - process と文字列: `\bProcessStartInfo\b`、`\bEncoding\.Default\b`、`\b[Ss]tring\.Compare\s*\(`、`\.(ToLower|ToUpper)\s*\(\s*\)`、`\.(StartsWith|EndsWith|IndexOf|LastIndexOf)\s*\(\s*"[^"]*"\s*\)`
  - 時刻と非同期: `\bDateTime\.(Now|UtcNow)\b`、`\bEnvironment\.TickCount`、`\bStopwatch\b`、`\bTask\.Delay\b`、`\bnew\s+(System\.Threading\.)?Timer\b`、`\bSynchronizationContext\b`、`\bConfigureAwait\b`、`\bTaskScheduler\b`
  - runtime: `\bGC\.`、`\bWeakReference\b`、`^\s*~[A-Z]\w*\s*\(\s*\)`、`\bMarshal\.`、`\bDllImport\b`
  - test の判定: `\.Message\b`（test の file だけ）、`\b(OneTimeSetUp|OneTimeTearDown)\b`
- 判定 C は M1・M2 を §6 の B のコマンドでなく、この節の手順から自分で組んで流し、結果を §6 の表と比べる（AC5）。
- 誤った実装の patch（patch の file は判定 C の担当が言明から書く。どれも UFT だけで流す）:

| patch | 言明 | 受け入れ条件 | 名指しの test | 限定 |
|---|---|---|---|---|
| P1 | runner が対象外を `skipped` にまとめ、`Failed` が 0 なら `passed` を返す（PoC の数え方に戻す） | AC4 (a)(b)(d) | runner の test の (a)(b)(d) の case | runner の test の全体 |
| P2 | runner が 0 件の filter の部分を数えない | AC4 (e) | runner の test の (e) の case | 同上 |
| P3 | 代役の `JsonUtility` の pretty print の字下げを 2 space にする | AC2 (c) | `JsonUtilityConformanceTests` の pretty print の test（名前は B が確定し §6 に書く） | `-Suite ContentDistribution -Filter JsonUtilityConformanceTests` |
| P4 | runner が状態を test の分類だけで決め、dotnet の終了コードを見ない | AC4 (f) | runner の test の (f) の case | runner の test の全体 |
| P5 | runner の部分ごとの照合を大文字小文字を区別しない照合にする | AC4 (e) | runner の test の (e) の大文字小文字の case | 同上 |
| P6 | runner が `<OutputRoot>/<suite>` を実行の前に再帰削除する（PoC の形に戻す） | AC4 (j) | runner の test の (j) の case | 同上 |

AC3 の前提の確かめの誤り（Mono でも捨てる / .NET でも捨てない / 長い名前の字面と比べる）は patch にしない。前者は AC3 (a)、後の 2 つは AC3 (b)(c)(d) と AC6 の P08 が直接見る（CI の `RUNNER~1` の環境は AC3 (c)）。AC1 の誤り（enum の並び・本文の変更）は AC1 (b) の text の比較が見る。

- 判定 C の照合 script の方式: 判定 C の offline 実行。AC6 はスパイクの規則（PR のコメント 7616318921 の「名指しの test の展開」と「判定の規則」）を、AC6 の 2 つの変更と (a) の判定不能の規則を加えて使う。F は UFT の結果 XML から読む。合成 fixture の期待は凍結しない（照合の試行は無い）。スパイクの script（task `pr268-uft-spike` の bundle）は参考にしてよいが、正本はこの節と上の規則。
- 全回帰ゲートの適用除外: なし（`unity/` を変える）。
- 全回帰ゲートの実行条件: `-WithGraphics` は付けない。描画を要する test の `Inconclusive` は、`step.json` の `failure` が Inconclusive だけであることを確かめて XML の failed 0 と root の result で読む（S4-3c-5 と同じ）。
- 統合・Unity テスト: 上の EditMode。PlayMode は使わない。
- 操作・実行時・目視条件の検証経路: なし（全て offline のテストと CI）。
- 未知の操作経路の疎通結果: 未確認。初回確認は Phase B（手順 3 と 7）。(1) `subst` が .NET の test から作れるか（owner の PC と `windows-latest`）。(2) 既存の `Assert.Ignore` の 3 箇所が owner の PC と `windows-latest` で発火するか（PoC の CI の 830 件の run は skipped 0 で、`windows-latest` では発火しなかった。owner の PC は未確認。symlink は Developer Mode か権限が要る）。(3) adapter の `TestOutputXml` が `label` の `Explicit`・`Ignored` を出すか。(1) が owner の PC で不成立なら AC3 (b) は判定不能、CI で不成立なら §4 の差し戻しの条件。(2) が owner の PC で発火するのは AC4 の契約どおりの `incomplete`（README に書く）で、UFT の全件 run の判定（AC2 (c)・AC3 (b)）は対象の test の結果で読む。CI で発火したら §4 の差し戻しの条件。(3) が不成立なら §4 の差し戻しの条件。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし。
- 機械検査: `contract-audit`（path 予算を含む）、`docs-audit`、`#nullable enable`。
- A0/A1 主担当・モデル・ベンダー: Anthropic（A0〜A3 の主担当は 1 つの session）。
- 独立レビュー・証拠の監査の担当: 省略（`risk: normal`）。
- 独立性の推奨を満たせない場合の記録: A2 は主担当と同じモデルの別 subagent（§5.1）。

### 5.1 A2 の独立レビューと A3 の採否

- A2 の入力版: 固定 base `84d4c04e`（clean な detached checkout。`develop` の `a947317e` を PoC の branch へ merge した commit で、push していない）、A1 初稿の HANDOFF copy の sha256 `d0a35469a7eeb02d47f64042728bccb51e4498072787c58fe57b998d64834bde`。目的レビューは §1 の「目的」と「利用者」の原文だけ（sha256 `8a70db570b37dd422ec923745e475263da2a540154758e7fa366d45642bbdfbd`）。3 件とも Anthropic、主担当と同じモデルの別 subagent で、互いの指摘を見ていない（独立性制約あり。共通の盲点がありうる）。
  - R1 アーキテクチャゲート: 初稿と code。阻害 0、要修正 4、提案 4。
  - R2 反証（不変条件を破る順序と、誤った実装が GO になる反例）: 初稿と code。計画の対象は実装済みと仮定する枠を prompt に固定した。阻害 0、要修正 9、提案 5。
  - R3 目的レビュー: 目的・利用者の原文だけ。
- A3 の採否（主担当。目的・利用者の 2 欄は変えていないので、目的レビューのやり直しは無い）:

| 指摘 | 採否 | 反映 |
|---|---|---|
| R1-F1: 既存の `Assert.Ignore` 3 箇所が D-5 の後は `incomplete` になる | 採用 | I1 (g)、§5 の未知の経路 (2)、D-10、§4、AC7（README に test 名つき） |
| R1-F2・R2-#12: `subst` の drive の所有者・寿命・掃除、drive の root の形、別の run の drive を掴む | 採用 | D-5 の `subst` の形・掃除と寿命・印の file、§3 の行 |
| R1-F3・R2-#3: `Explicit` の見分けを B へ預けている。trx では見分けが message 頼み | 採用 | D-5 の結果の正本を NUnit の結果 XML（`TestOutputXml`）に決めた。AC4 (a)(b) に message の無い case、§4 に見分けられない時の差し戻し |
| R1-F4: AC1 (b) が残る 2 file の書き換えを見ない | 採用 | AC1 (b) |
| R1-F5: 代役の所有と conformance の置き場のずれ | 採用（README） | D-3、AC7。StandIns から link する案は同じ test が 2 suite で走るので採らない |
| R1-F6: §3 の漏れ（`StandIns.csproj`・`ContentDistribution.csproj` の comment、`.meta`） | 採用 | §3 |
| R1-F7: `-UnityAssets` の正の検査が消える | 採用 | D-4、AC4 (h) |
| R1-F8: runner の膨らみ、M1・M2 の一覧の腐り | 採用 | D-5 の形（関数 1 つ）、§3 の見込み、AC5 (c)（README に手順と head） |
| R2-#1: 8.3 の条件を長い名前の字面と比べると、`RUNNER~1` の CI で 8.3 を選び空の緑になる | 採用 | D-5 の 8.3 の条件を製品と同じ比較に、AC3 (c) で CI の結果 XML も見る、E7 |
| R2-#2: filter に `[Explicit]` と通常の test を混ぜると流れないのに数えない | 採用 | I1、D-5 の分類、AC4 (d) |
| R2-#4: testhost の crash と終了コード | 採用 | I1 (f)、I5、D-5 の状態の優先、AC4 (f)、P4 |
| R2-#5: AC3 の判定不能と、対象外の原因を観測する口が無い | 採用 | D-5 の診断、§2.7 の判定不能の条件 |
| R2-#6: 対象外を合格に数えると E5 が空でも満たせる | 採用 | 宣言した対象外の集合（§2.3）、AC3 (b) を owner の PC では `subst` の `Passed` に限る、AC6 の変更 |
| R2-#7: AC6 に不成立と「測れなかった」の写しが無い、B0 の対象外 | 採用 | AC6 (a)(c)、§2.7 |
| R2-#8: M1・M2 の期待を B 自身の出力から作っている | 採用 | §5 の M1・M2 の手順を A3 で固定（`-getItem:Compile`、正規表現、Unity の rsp の `-define:`）。判定 C は自分で組む |
| R2-#9: 1 つの file の中で `#if` により期待値を 2 組持てる | 採用 | I3、AC2 (a)、D-3 |
| R2-#10: NUnit の版の差 | 採用 | I1 (e)、D-6 の M2（分類 c の 1 行） |
| R2-#11: 部分が suite の中と外の両方に当たる時の限界、大文字小文字 | 採用 | I1 の検出の限界、D-5 の照合、AC4 (e)、P5 |
| R2-#13: `failed` と `incomplete` の優先 | 採用 | D-5 の状態の優先、AC4 (g) |
| R2-#14: fixture 単位の失敗（`OneTimeTearDown`） | 採用（M2 の対象） | §5 の M2 の正規表現 |
| R2 の問い 4: U を流用する理由が「folder が変わらない」では足りない | 採用 | D-6 の M3 の理由を書き直した |
| R2 の観測の口: `TestContext.WriteLine` の行き先は未実測 | 採用 | D-5 の診断、§4 の手順 3 |
| R3: 同じ source、define を Unity に揃える、空の緑を緑と言わない、1 コマンド・意味のある終了コード、Unity が正本、retry・flaky の吸収を作らない、per-run の除外一覧を作らない、全 test に環境の包みを足さない | 照合済み | 初稿と矛盾しない。M1 で define を確かめ、前提の確かめは差を確かめた test（AC12）と M2 の分類 b だけに入れる |
| R3: 群の所属を宣言で決め、手書きの file の一覧を作らない | 照合済み | suite は folder の glob と、理由つきの除外だけ（PoC のまま） |
| R3: UnityEngine の stub（代役）を作らない | 不採用 | 代役が無いと `ContentDistribution` が compile できない（製品が `JsonUtility`・`Debug` を使う）。代役はエンジンの状態に依らない API に限り、`JsonUtility` は conformance を Unity と共有して実物と同じ期待値で確かめる（E2）。二重管理の懸念は I3・AC2 で閉じる |
| R3: Unity の結果との突き合わせの機構を作らない | 照合済み | AC6 は判定 C の 1 回の照合で、製品の機構ではない |
| R3: 実行件数が想定より少ない時も失敗 | 一部採用 | 名指しの部分の未一致（AC4 (e)）で受ける。想定の件数を宣言する仕組みは作らない（宣言の一覧が腐る） |

- 影響する A2 観点の再レビューの要否: 変更は全て指摘した担当の観点（R1・R2）の範囲で、指摘の内容をそのまま反映した物なので、A2 の再レビューは置かず、外部計画レビューの 1 巡目で全体を読んでもらう。
#### 外部計画レビュー 1 巡目（PR #268 のコメント、対象 `05a4400b`、2026-12-11）

担当は OpenAI（Codex、Luna、effort medium、read-only の sandbox）。計画の対象は実装済みと仮定する枠を prompt に固定した。P1 3 件・P2 5 件・P3 1 件。採否は主担当が A2 と同じ基準で決めた。目的・利用者の 2 欄は変えていない。

| 指摘 | 採否 | 反映 |
|---|---|---|
| X-1 (P1): AC6 で旧 head の Unity の patch の結果を再利用する根拠が AC3 (a) だけでは足りない | 採用（再利用の条件を明記。Unity の取り直しはしない） | AC6 に patch ごとの再利用の条件（触る file と slice の変更の突き合わせ、`CacheRootAlias` が製品の型を参照しない）を置き、満たさない patch は判定不能 |
| X-2 (P1): conformance の case の削除が過大に許される | 採用 | AC2 (d) に基準の集合（PoC の 10 method）、変更の優先、消してよい理由の 2 つ、半数以上か製品が使う振る舞いの削除は差し戻し |
| X-3 (P1): 推奨 A の「非権威の CI」と AC8 が矛盾 | 採用（意味の分離） | D-10 と AC8: 非権威は他の slice の判定・マージの条件にしない意味で、AC8 はこの slice が作る job が動く事の確かめ |
| X-4 (P2): 終了コード 0 の途中終了を検出できない | 採用 | D-5 の `no-results` に root の `result`・`total` の照合、AC4 (i) の `Environment.Exit(0)` の負の対照 |
| X-5 (P2): 写しの検査が既知の file 名に依る | 採用 | AC1 (c) に型の宣言の検索 |
| X-6 (P2): M1 の Unity の rsp の選び方が一意でない | 採用 | §5 の M1 に `-out:` と時刻の規則、複数の時の扱い、許す差 |
| X-7 (P2): 診断の文字列だけで別名の実体を保証している | 採用 | D-5 の helper の前提の assert、AC3 に `GetFullPath` の 2 値が違う事 |
| X-8 (P2): AC6 の状態ごとの判定不能と NO-GO の写しが足りない | 採用 | AC6 (a) に状態の写し |
| X-9 (P3): 分類 c は判定の経路に未到達と確かめた時だけ許す | 一部採用 | 分類 c の行に経路を通る test を書く事は AC5 (b) で既に求めている。到達する c を閉じる事を必須にするのは不採用: 閉じるには Mono での probe が要り（U4）、この slice の位置づけ（緑を信用しない早期 feedback）では未確認の差を名前つきで残せば足りる |
| 支持の点: `TestOutputXml` の出力形式・`label`・`TestContext` の行き先の疎通確認を必須の証拠に | 照合済み | §5 の未知の経路で Phase B の初回確認とし、§4 の差し戻しの条件にしている。観測が無ければ AC3・AC4 は証拠不足 |

- 影響する A2 観点の再レビューの要否: 変更は指摘の内容をそのまま反映した物で、R1・R2 の観点の範囲を出ないので、A2 の再レビューは置かない。外部計画レビューの 2 巡目で、1 巡目の指摘の解消と修正差分を読んでもらう。
#### 外部計画レビュー 2 巡目（PR #268 のコメント、対象 `007d4375`、2026-12-11）

担当は 1 巡目と同じ（Codex、Luna、effort medium）。1 巡目の指摘の解消と修正差分だけを読んだ。X-1〜X-4・X-6〜X-8 は解消、X-5 と X-9 は一部（X-9 の不採用は常時契約・不変条件に反しないと確認）。新しい P1 は無い。完了の条件（前巡の阻害の指摘が閉じ、修正差分に新しい阻害の指摘が無い）を満たした。

| 指摘 | 採否 | 反映 |
|---|---|---|
| Y-1 (P2): AC1 (c) の「名前を変えた写しも拒む」を固定名の検索では満たせない | 採用（文言を検査の範囲に合わせた） | AC1 (c) を「file の名前を変えた写しを拒む」に狭め、型の名前まで変えた同等物は発見 C が diff を読むと書いた。構造の fingerprint の検査は作らない（I3 の「将来の写しは README の規則で塞ぐ」と同じ判断） |

#### 外部再レビュー（PR #268 のコメント、2026-12-11T12:39Z、対象は PoC の head `c459c458` とスパイク）

統合案より前に届き、1 巡目の packet に入っていなかった。採否は主担当が同じ基準で決めた。

| 指摘 | 採否 | 反映 |
|---|---|---|
| P1: `-OutputRoot` の誤指定で suite の source を再帰削除できる | 採用 | I6、D-5 の出力先（実行ごとの新しい子 directory、既存を消さない）、AC4 (j)、P6 |
| P2: `passed` が `Passed` が 1 件以上を求めていない | 採用 | D-5（0 件は `no-tests`、全件が対象外は `incomplete`）、AC4 (k) |
| P2: timeout の赤一致を通常の赤一致と分け、timeout の後の結果を保証に使わない | 採用 | AC6 の timeout の扱い |
| P08 を net8 の testhost の中で観測し、Unity の記録と比べる。pwsh の .NET 11 では原因の確定にならない | 採用 | §4 の手順 3 の最初の段、診断の行に 2 つの store の `RootPath` |
| 別名・共有・lock など環境に依る test は、Unity 専用・対象外の小さな明示的な規則に留める。製品の `GetFullPath` を改造しない | 照合済み | D-5 の規則（test が前提を確かめ、崩れたら別の本物の形か `Inconclusive`）がその小さな規則に当たる。製品は変えない。同じ型の test は M2 の分類 b で同じ形にする |
| Phase B の任意の早期 feedback に限る | 照合済み | owner 判断 2 の推奨 A |
| 39 本の再走を正式採用の前提にしない | 不採用 | AC6 の再走は UFT だけで約 8 分（スパイクの 457 秒）で Unity を使わず、U1（下見へ広げるか）を owner が決める材料になる。対象外の扱いを入れた後に P08 が赤になり、新しい見逃しも偽赤も無い事を確かめる唯一の実測で、費用に比べて得る物が大きい。全領域への suite の拡大は計画に入っていない（対象外） |

- 2 巡目の後の変更（Y-1 と外部再レビューの反映）は外部計画レビューに読ませていない。どれも指摘の内容をそのまま反映した物で、A2 の R1・R2 の観点（runner の契約、反例）の範囲なので、3 巡目は置かない（`flow.md` の「3 巡目が要るなら、読むレビューを重ねず」）。
- 主担当の点検（A3 の前）: 判定不能は §2.7 に 3 つの場合を置き、診断の欠落は NO-GO にした（失敗を判定不能へ逃がさない）。期待を製品自身の出力から作っている所は M1・M2 を判定 C が自分で組む形にした。AC3 の Unity の種類は test の診断の行（製品でなく test の出力）で、製品の分類を期待に使っていない。失敗の注入が効いた事は、AC6 の P08 で名指しの test が `Failed` になる事で見る（`git apply --check` の全通過を前提に置いた）。

## 6. Phase B 実装結果

（未着手）

## 7. Phase C

（未着手）

## 8. Phase C'

（未着手）

## 9. Phase D

（未着手）
