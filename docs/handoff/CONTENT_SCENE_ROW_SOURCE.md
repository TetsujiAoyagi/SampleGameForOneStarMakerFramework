# 読み込んだ Scene と、それを読んだ登録・表現を一緒に記録する（R3）

`AssetManagement` は、Content Directory から読んだ Scene を台帳に、その表現を別の辞書に記録する。辞書は Scene を unload しても消えず、登録を外す時に別に消している。どの登録がどの表現で読んだかを台帳の行に持たせ、辞書を無くす。

## 0. メタデータ

- type: `slice`
- status: `C`（判定 C 完了。次は Phase D）
- branch: `claude/osm-refactor-r3-plan`
- 上位計画: [OSM のリファクタ計画](OSM_REFACTOR_PROGRAM.md) の §4（R3）と §6
- implementation base commit: `124b8d6712c26a64a0cfa8759ffa5a1bf6831e09`
- implementation head commit: `ec3d13adb508be05478abc4f9d90da702c2898eb`
- A3 凍結記録: 承認者 owner（root）、2027-01-01、対象 revision 2（`49ad532cee7981362800bb7f8fcff2be79fea522`）。根拠: PR #427 の 1 巡目のレビューに阻害の指摘が無く、owner が主担当の会話で「コメント来て阻害の指摘なし 対応したら凍結しよ」と指示した。revision 2 は、その 2 件の提案を反映した版である
- risk: `normal`。公開 API、asmdef、`SceneState`、gate、世代、unload と token の返却を変えない。Scene の行を作る人・消す人・消す時も変わらない。変わるのは、行に書く事実と、再利用してよいかを決める 1 つの条件だけである。
- owner: root
- created: 2027-01-01
- expires: 2027-02-28 または置換 revision
- harvest to: Architecture [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md) の「Shutdown をまたぐロード」と「record は新しく読んだか再利用かを言わない」。本文の修正は Phase B で同時に行う（§3）。
- Phase A snapshot の取得案内・状態: 未生成（Git 外の入力は無い）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 未保存（判定 C の原証拠は手元に在る。取得案内は、進行役が Evidence を保存する時に作る）
- C' blind bundle の取得案内・状態: 対象なし（独立レビューと証拠の監査を省く。§5）
- 引継ぎ票: 次は Phase D。独立レビューと証拠の監査は省略、全回帰ゲートは流さない（§5）。次の作業は、判定 C の原証拠と記録を Evidence として保存して別の文脈で取得を確かめ、PR の状態ブロックと本文を最終の head に合わせ、その head の CI が緑である事を見て、マージの判断へ進む事。その後に、上位計画 §4 の R3 を結果へ替え、後続の入力（§7 の L1・L2）を上位計画へ移し、この HANDOFF を削除して task を終える。13 章への harvest は Phase B で済んでいる。読む範囲は §0、§2 の判定と停止、§6、§7。必要な権限は、push、PR の更新、Evidence の保存、マージ。Unity の実行は要らない（H の後の差分が `docs/` だけである間は、取り直す物が無い）。task `osm-refactor-r3` は開始済み。H を指す tag `evidence/osm-refactor-r3/1` は手元だけに在り、push しない。引き渡さないものは無い

## 1. 目的と対象外

- 目的: 読み込み済みの Content の Scene を再利用してよいかの根拠を、その Scene の記録と一緒に管理し、片方だけが古くなる状態を無くす。要求した物と違う Content の Scene を、読み込み済みとして返さない。今の正しい再利用と拒否は変えない。
- 利用者: Scene の読み込み・再利用・解放か、Content の登録の寿命を変える Framework の保守者。
- 対象外: `LoadContentSceneAsync` 以外の入口が、同じ名前の Scene を返す条件。Addressables の入口（`LoadSceneAsync`）は、Content Directory の起動では封じてあり、台帳を見る前に拒む。Director が同名の読み込み済みの Scene を既存の実体として扱う経路は、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「Shutdown をまたぐロード」が保証の外と決めている。unload、token の返却、`ReleaseAll`、gate、世代の規則。asset と instance の台帳。取消後の回収（R4）。ハンドルと割り当ての削減（[#358](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/358)）。file の移動（[フォルダ整理計画](OSM_FOLDER_LAYOUT_PROGRAM.md) の F4 以降）。
- UC ごとの利用者の入力: `なし`。操作も設定も増えない。

### 現況（base の code で確かめた事実）

先行作業の #404（計測・更新の依存分離）は `develop` に入っている。#406 の `AssetManagement` の移動は BuildSystem の C3 を待つので、この計画が先に進む。open の PR に、§3 の製品 file を変える物は無い（#358 は計画文書だけ）。

- 表現の辞書 `_contentSceneRepresentations` を使うのは [AssetManagement.ContentDirectory.cs](../../unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.ContentDirectory.cs) だけである。`LoadContentSceneAsync` が書いて読み、`UninstallContentDirectoryIfCurrent` が全部消し、`FindContentSceneRepresentationForTests` がテストへ見せる。
- 再利用の条件は「行が unload 済みでない」「行の Scene が directory の token」「辞書の表現が要求と一致」の 3 つ。どれかが欠けると `EntryAmbiguous` で拒み、新しくは読まない。どの登録が読んだかは見ていない。
- 行は `ReleaseScene` と `ReleaseAll` が消し、同じ identity の `AddScene` が入れ替える。辞書はどれでも消えない。表現の記録が残ったまま Addressables の Scene が同じ identity の行に入ることがあるので、token の検査で区別している。
- 登録を外すのは、明示の close と `CompleteContentDirectoryPlayStop` の 2 つ。close は token の Scene を全部 unload してから外す。
- 製品で `CompleteContentDirectoryPlayStop` を呼ぶのは 2 か所。アプリの終了は先に `ReleaseAll` を呼ぶ。単位別の起動の失敗は、Scene を読む前に呼ぶ。どちらも、行が残ったまま登録だけが外れる事は無い。
- 実物の `ContentDirectorySession` は、一度止まると二度と受け付けない。同じ session を登録し直して使う事はできない。

**見つけた穴。** 上位計画は誤った返却を既知としていないが、次の順では今の code が別の登録の Scene を返す。

1. 登録 A で `S`/`Full` のロードを始める。
2. `ReleaseAll` を呼ばずに `CompleteContentDirectoryPlayStop` で A を外す。辞書はここで消える。
3. 登録 B を据え、`S`/`Full` を要求する。この要求は gate で待つ。
4. A のロードが成功する。世代は変わっていないので行が入り、辞書にも `Full` が書かれる。
5. B の要求は、A の Scene を `AlreadyLoaded` で返す。

`B` の要求が待たない順（2 の後に `A` が成功し、それから `B` を据えて要求する）でも同じになる。製品の呼び出し順では 2 が起きないので、今の利用者には見えない。辞書を「登録を外した時に消す」だけでは、消した後に届く完了を防げない。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: どの登録がどの表現で読んだかを行に持たせれば、辞書とその掃除を無くしても、正しい再利用を保ち、別の登録・別の表現の Scene を返さずに済むか。

### 進める最低条件

**不変条件（起きてはいけないこと）**

- **N1 `LoadContentSceneAsync` は、要求と違う Content の Scene を、読み込み済みとして返さない。** 「違う」は、別の登録（登録し直しは、build が同じでも別の登録と数える）、別の表現、Content の入口を通らずに読んだ Scene の 3 つを指す。登録だけが外れて残った Scene は、unload されるまで台帳に残り、再利用だけを拒む。拒む時は、2 つ目の Scene も読まない。
  - 崩しうる経路: `ReleaseAll` を挟まずに登録だけが外れて行が残る。外れた後に、前の登録のロードが成功する（上の穴）。Scene を unload した後に、同じ identity の Addressables の Scene が入る。Editor が預かった Scene が同じ identity で入る。
- **N2 前の登録の後始末が、今の登録で読んだ Scene の再利用を失わせない。**
  - 崩しうる経路: 前の登録の close が、次の登録を据えた後に終わる。Play 停止の途中で次の登録が据わり、外側の停止が後から続く。前の登録の Scene の unload が後から終わる。
- 探索した境界: `AssetManagement` の partial 5 file、`AssetRegistry`、`ContentDirectorySession` の Scene のロード・停止・返却、`InstallContentDirectory` と 2 つの登録解除の製品の呼び手。未確認: 別の thread から `AssetManagement` を呼ぶ場合（今も保証していない）。

**成立条件（起きなければならないこと）**

- **S1** 同じ登録・同じ表現の 2 回目の要求は、読み直さずに同じ Scene を返す。
- **S2** Scene を unload すれば、同じ identity を別の表現でも別の登録でも読める。その後の再利用は、新しく読んだ方の登録と表現で決まる。
- **S3** 読んだ登録と表現は、Scene の行にだけある。行を作る時に決まり、後から変わらない。登録を外す時に消す物は無い。

### 受け入れ条件

`A` と `B` は別々の登録、`S` は Scene の identity である。「拒む」は、`LoadContentSceneAsync` が `EntryAmbiguous` の `ContentDirectoryException` で終わり、その要求では directory のロードの回数が増えず、行の Scene も変わらない事を指す。

**AC1（N1）登録だけが外れて残った Scene を、次の登録の物として返さない。** `A` で `S`/`Full` を読み、`ReleaseAll` を挟まずに `CompleteContentDirectoryPlayStop` で `A` を外し、`B` を据える。`B` への `S`/`Full` を拒み、`B` のロードは 0 回である。その後、別の identity は `B` から読める。

**AC2（N1）外した後に届いた完了を、次の登録の物として返さない。** §1 の穴の 1〜4 を行う。`A` の呼び手には、今と同じく成功を返す。gate で待っていた `B` の要求を拒み、その後の `B` への `S`/`Full` も拒む。`B` のロードは 0 回である。

- **今と変わるのはこの 1 点だけである。** 今の code は `A` の Scene を返す。上位計画の「有効な同じ directory 登録で読み込んだ Scene に限る」を満たすために変える。上位計画 §6 の 4（結果に差があれば止める）は、この 1 点には当てず、ほかの差には当てる。

**AC3（N1）別の表現、Addressables の Scene、預かった Scene を返さない。** 既存のテストが見る。Addressables の例は、directory の Scene を unload した後に同じ identity で入った Scene である。表現は大文字と小文字を区別する。`S`/`Full` を読んだ後の `S`/`full` を拒む（新規のテスト）。

**AC4（N2・S1）前の登録の後始末の後も、今の登録の Scene を再利用する。** 次の 4 つの順のそれぞれで、`B` で読んだ `S` をもう一度同じ表現で要求すると、`B` のロードの回数は増えず、行の Scene も変わらない。

| 前の登録 `A` の後始末 | 順 |
|---|---|
| close の drain | `ReleaseAll` と Play 停止の後に `B` を据え、`A` の drain が終わる |
| close の最後の段 | `B` で `S` を読んだ後に、`A` の close が終わる |
| Play 停止の再入 | `A` の停止の中で `B` を据えて `S` を読み、外側の停止が続く |
| Scene の unload | `B` で `S` を読んだ後に、`A` の `S` の unload が終わる |

**AC5（S2）unload の後は、新しく読んだ物で決まる。**

- 同じ登録で `S`/`Full` を読み、`UnloadSceneAsync` した後に、`ReleaseScene` を呼ばずに同じ `S`/`Full` を要求すると、新しく読む。ロードの回数は 1 から 2 になり、行には 2 回目の Scene が入る。その次の `S`/`Full` は再利用し、回数は 2 のままである。
- 同じ登録で `S`/`Full` を読み、`UnloadSceneAsync` した後に `S`/`Whitebox` を要求すると、新しく読む。その後は `Whitebox` を再利用し、`Full` を拒む。`ReleaseScene` を呼んでから要求しても同じである。
- AC1 の後に `S` を `UnloadSceneAsync` と `ReleaseScene` で片付けると、`B` への `S`/`Full` は `B` から読み、2 回目は再利用する。

**AC6（S3）記録が行にだけある。** 差分を読んで次を確かめる。

- `_contentSceneRepresentations` と `FindContentSceneRepresentationForTests` が無く、代わりの辞書も無い。
- `AssetRegistry.LoadedScene` の、読んだ登録と表現は constructor だけが決める。書く値は、ロードを始めた時に掴んだ登録で、完了した時に据わっている登録ではない。
- 表現の比較は、今と同じ `StringComparison.Ordinal` である。
- `UninstallContentDirectoryIfCurrent` は、今の登録かを確かめて外すだけである。台帳に触れない。
- Addressables と預かった Scene の行は、今の `AddScene(identity, backend)` が作る。directory の Scene の行だけを、新しい口が作る。
- directory の token の検査、`ThrowIfSceneLoadExpired` と `IsSceneLoadCurrent` の位置、gate、観測の通知、例外の文は変わらない。
- 公開 API と asmdef に差分が無い。
- 13 章と code のコメントに、「表現の記録」を別に持つ前提の記述が残らない。

**AC7（全部）同じテストで、変更の前と後を比べる。** テストだけを変えた commit（以下 T）と、実装の head（以下 H）で、§5 の filter を流す。

- T では、AC2 のテスト 1 件だけが、`B` の要求が拒まれない事を理由に `Failed` になり、残りは全部 `Passed` になる。
- H では全部 `Passed` になる。T と H のテストの完全名の集合は同じである。
- T から H までの差分に `unity/Assets/OneStarMaker/Tests/` の file が無い。レビューでテストを直した時は、変える前の製品 code に直した後のテストを載せた commit を新しい T とし、両方を取り直す。

### 判定と停止

- 判定定義: AC1〜AC7 を全部満たせば GO。1 つでも満たさなければ NO-GO。
- 停止規則: 最低条件を満たし、問いに致命的な反証が無ければ終わる。最低条件が未達のまま終わらない。
- ここでは答えない問い: 取消後の回収（上位計画の R4）。登録が外れて残った Scene を誰が unload するか（製品では起きない。起きる使い方を作るスライスが決める）。
- スライス分割の判断: 分けない。AC2 の穴は、記録を行へ移す時に何を書くかで決まる。辞書のまま先に塞ぐと、その修正は捨てる事になる。
- A3 後の例外承認: なし
- 決定記録: なし
- 未決事項: なし

### 本文へ転記した実装制約

- 新しい member は `internal` の型の中に置く。公開 API と asmdef の参照を変えない。
- アセットは `IAssetManagement` と `AssetOwner` で寿命を宣言する。今の契約を変えない。
- 編集する `.cs` の先頭の `#nullable enable` を外さない。Unity 側の C# で `record` を使わない。
- 登録の比較は参照の同一で行う。`IContentDirectoryBackend` は `UnityEngine.Object` ではない。
- テストで `Task.Delay` / `Thread.Sleep` を使わない。path は `tools/path-budget.json` に従う。

## 3. 責務マップ

`R` = `unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement`、`T` = `unity/Assets/OneStarMaker/Tests`。

| file | 責務と変更理由 | 所有・依存・テスト境界 | 行数（今 → 予想） |
|---|---|---|---|
| `R/Internal/AssetRegistry.cs` | 読み込み済みの Scene の唯一の台帳。directory の Scene の行に、読んだ登録と表現を足す | 行の寿命は今と同じ。同じ folder の `IContentDirectoryBackend` を参照する（比べるだけで、呼ばない） | 270 → 295 |
| `R/AssetManagement.ContentDirectory.cs` | directory の登録と Content の入口。再利用の条件を行に聞き、辞書・掃除・テスト用の口を消す | 登録を持つのは今と同じ。再利用を拒む例外はここが作る | 281 → 275 |
| `T/Editor/Build/ContentDirectorySessionTests.SceneReuse.cs`（新規、`.meta` を含む） | AC1・AC2・AC5 と、AC3 の大文字と小文字 | 同じ partial class の `LifetimeDirectory` と `FakeScene` を使う。既存の Lifetime は停止と完了の順を見るので、再利用の条件は分ける | 0 → 180 |
| `T/Editor/Build/ContentDirectorySessionTests.Lifetime.cs` | AC4。表現の記録を覗く代わりに、もう一度要求して確かめる | 同上 | 447 → 450 |
| `T/ContentResolution/ContentRequestLoaderTests.cs` | 「表現の記録」を別に持つ前提のコメント 2 か所を直す。検査は変えない | — | 450 → 450 |
| `unity/Assets/Docs/Architecture/13-resource-system.md` | 「Shutdown をまたぐロード」の「表現記録」2 か所と、「record は新しく読んだか再利用かを言わない」の箇条を、行の事実に直す。後者は、再利用の条件に「今の登録が」を足し、最後の文（台帳の token の Scene は今の session が読んだ物だけ）を「close の後は」に限る | — | 3 段落 |
| `R/AssetManagement.AdoptedScene.cs` | 上書きの説明が `AddScene` だけを挙げるコメントを、2 つの口に合わせる。処理は変えない | — | 183 → 183 |
| [OSM のリファクタ計画](OSM_REFACTOR_PROGRAM.md) §4 | 手段を変えた判断とこの計画への参照。Phase A で記入済み。Phase D で結果へ替える | — | 2 行 |

- **登録を行に書く理由:** 表現だけを行へ移し、登録を外す時に行から消す案（上位計画の書き方）は、掃除する所が辞書から台帳へ変わるだけで、消した後に届く完了を防げない。読んだ登録を書けば、外した後の行は新しい登録と一致しないので、消す必要が無くなる。上位計画の §4 は「失効させる」と書くが、求める結果（外した登録の Scene を再利用しない）は同じなので、担当の判断で手段を変える。
- **登録の番号や専用の型を作らない理由:** 実物の session は一度止まると受け付けないので、同じ object の登録し直しを区別する必要が無い。
- **行が session を指しても寿命が延びない理由:** directory の token は、今も session へ返す delegate を持つ。行は token を持つので、session へ届く参照は既に在る。
- **token の検査を残す理由:** 上位計画が残すと決めている。unload と `ReleaseAll` も token で経路を分けており、そろえておく。
- **口の形:** 行は「この登録がこの表現で読んだか」に答える 1 つの method を持つ。今の `AddScene(identity, backend)` は Addressables と預かった Scene のために残し、登録と表現を必ず受け取る directory 用の口を 1 つ足す。片方だけを渡す書き方をできなくするためである。

## 4. 実装計画

1. **テストを先に変える（commit T）。** §5 の表のテストを足し、`FindContentSceneRepresentationForTests` を使う 3 か所を、もう一度要求する形に替える。`ContentRequestLoaderTests` のコメントと、新しい file の `.meta` もここに入れる。製品の code は触らない。§5 の filter を流し、AC2 の 1 件だけが落ちる事を確かめる。
2. **記録を移す（commit H）。** 台帳、入口、13 章と、製品の code のコメントを直す。テストは変えない。同じ filter を流し、全部通る事を確かめる。
3. T と H の SHA を §6 に書く。`pwsh tools/contract-audit.ps1` と `pwsh tools/docs-audit.ps1` を通し、PR へ push する。T と H は 2 つの commit のまま公開する。

テストの作り方:

- `LifetimeDirectory` のロードは、テストが完了させるまで終わらない。`A` のロードを始めた後に `A` を外して `B` を据え、`B` の要求が `Pending` で `B` のロードが 0 回の所で、`A` を完了させる。gate の続きは同期に走るとは限らないので、`ReinstalledDirectoryAcceptsNewSceneAfterPlayStop` と同じく `[UnityTest]` で `await` する。
- `AssertReplacement` は、もう一度の要求の前後で `fresh.Scenes.Count` が同じ事と、行の Scene が同じ事の両方を見る。`ImmediateScene` を使う順では読み直しても同じ token が返るので、行だけでは見分けられない。
- どの Scene の行かは、`FindLoadedSceneForTests` の `Backend` を `Is.SameAs` で見る。
- `AssertMissing` は、行が無い事だけを見る。行が無ければ再利用は起きない。

Phase A へ戻す条件:

- T で、AC2 の 1 件以外が落ちる。または AC2 の 1 件が通る。
- 公開 API、asmdef、unload・返却・世代・gate の変更か、計画に無い型が要る。
- H で、AC2 以外の観測できる結果が変わる。

## 5. テストとレビュー計画

- 起点 `-Filter`（T1 と判定 C で共通）:

  ```text
  OneStarMaker\.Tests\.(AssetManagement\.(AssetLoadLifetimeTests|AdoptedSceneTests|ContentSceneLoadObserverTests|ContentSceneLoadWidthTests|SealedAssetBackendTests)|ContentResolution\.ContentRequestLoaderTests|Editor\.Build\.ContentDirectorySessionTests)\.
  ```

- 判定必須テスト: 判定の担当が、T と H のそれぞれで上の filter を 1 回ずつ流す（計画の回数は 2 回）。実装の担当が §4 で流す 1 回ずつは、判定の証拠にしない。XML で、下の表に名前を挙げたテストが全部ある事と、T と H の結果が AC7 のとおりである事を見る。`ContentDirectorySessionTests` は同じ完全名の class が 2 つの assembly（`OneStarMaker.Tests.Editor` と `OneStarMaker.Tests`）に在り、filter は両方に当たるので、class ごとの件数では片方の欠けが分からない。

`D` = `ContentDirectorySessionTests`。

| 受け入れ条件 | テスト | これで落ちる誤り |
|---|---|---|
| AC1 | `D.SceneLeftByARemovedDirectory_IsNotReusedByTheNext`（新規） | 登録を見ずに表現だけで比べる。拒まずに読み直し、残った Scene を台帳から落とす |
| AC2 | `D.SceneFinishedAfterItsDirectoryIsRemoved_IsNotReusedByTheNext`（新規） | 登録を外す時に行を掃除するだけにする。完了した時に据わっている登録を書く |
| AC3 | `D.SceneIdentity_CannotAliasAnotherRepresentation`、`D.SceneRepresentation_IsComparedCaseSensitively`（新規）、`ContentRequestLoaderTests.AddressablesSceneWithSameIdentity_AfterDirectorySceneUnload_IsNotReturnedWithADirectoryRecord`、`AdoptedSceneTests.ReservedIdentity_IsRejectedByTheContentEntry_WithOrWithoutAnAdoptedScene` | 表現を比べない（1 つ目）。大文字と小文字を区別しない（2 つ目）。directory の Scene でない行を通す（3 つ目）。予約の検査を落とす（4 つ目） |
| AC4 | `D.StaleContentDrainKeepsReinstalledDirectory`、`D.StaleContentCloseKeepsReplacementRegistration`、`D.ReentrantPlayStopKeepsReplacementRegistration`、`D.StaleContentUnloadKeepsReplacementScene`、`ContentRequestLoaderTests.DirectorySceneStillLoaded_IsReusedForTheSameRepresentation` | 前の登録の後始末で、全部の行の記録を消す。今の登録かを確かめずに外す |
| AC5 | `D.UnloadedScene_IsReadAgain_AndReusedByItsNewSource`（新規。同じ表現、別の表現での `ReleaseScene` の有無、AC1 の後の片付け） | 登録と表現が一致すれば、unload 済みかを見ずに返す（同じ表現の場合だけが見つける）。表現を最初の 1 回だけ書く |
| AC6 | 差分のレビュー、`contract-audit`、`docs-audit` | 記録を 2 か所に残す |
| AC7 | T と H の XML の照合と、T から H までのテストの差分が空である事 | 期待値を新しい挙動に合わせる |

- 計測を接続した時と外した時で結果が同じ事（上位計画 §4）は、`ContentSceneLoadObserverTests.UnobservedLoadsMatchObservedLoads` が見る。再利用の 1 件を含む。
- 誤った実装の patch: 使わない。変わる条件は 1 つで、AC2 は変更の前の code で実際に落ちる事を確かめる。
- offline .NET の証拠の出所: なし
- 15 分以上の実行: なし。Unity の限定 run は、実装と判定の合計で 4 回。1 回は数分と見込む（未測定）。
- 全回帰ゲート: `流さない`
- Player・Play の確認: 行わない。製品の呼び出し順で結果が変わる経路は無い（§1）。
- 操作・実行時・目視条件の検証経路: 対象なし。動作確認も対象なし。
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし
- 判定 C の照合 script の方式: なし
- 機械検査: `contract-audit`、`docs-audit`、PR の CI
- A0/A1 主担当・モデル・ベンダー: Claude Opus 5.6（Anthropic）
- 独立レビュー・証拠の監査: `省略`（`risk: normal`）。発見 C と判定 C は、実装と別の session が行う。

### 5.1 A2 の独立レビューと A3 の採否

`risk: normal` の規則どおり 2 件を、互いの指摘を渡さずに行った。どちらも主担当と同じ系列のモデル（Claude Opus 5.6、Anthropic）の別の文脈なので、共通の盲点がありうる。

- **構造と実行可能性**（入力: base `124b8d6712c26a64a0cfa8759ffa5a1bf6831e09` の clean な checkout と、初稿の sha256 `bb6266b1c6a573540627d71371e2e1501405bb9b5ca94150dc3309ef040e6edc`）: 阻害の指摘は 2 件で、どちらも条件の文言。設計への阻害は無い。見つけた穴と、T で落ちるのが AC2 の 1 件だけという予想は、code を読んで同じ結論になった（テストは流していない）。
- **目的**（入力: §1 の目的と利用者の原文だけ。sha256 `ad5187ade914434b1f9e17fa52f54e845ed03709721df5f0a8b4237355ea7a57`）: 作らない物の一覧は初稿と食い違わない。目的の文言の曖昧さを 6 点挙げた。

| 指摘 | 採否 | 反映 |
|---|---|---|
| N1 に主語が無く、このスライスが触らない 2 つの入口で、字のうえでは破れる（構造、阻害） | 採用 | N1 を `LoadContentSceneAsync` に限り、2 つの入口を理由つきで対象外に書いた |
| 「拒む」の定義が「ロードが 0 回のまま」で、AC5 と両立しない（構造、阻害） | 採用 | §2 の定義。0 回は AC1・AC2 に個別に書いた |
| AC2 の差と、上位計画 §6 の停止の関係が無い（構造） | 採用 | AC2、上位計画 §4 |
| テストのコメントを T と H のどちらで直すか、足す口の名前、13 章で直す文が決まっていない（構造） | 採用 | AC6、§3、§4 |
| 同じ完全名の class が 2 つの assembly に在る。AC4 は回数も見ないと読み直しを見逃す。AC2 は `await` が要る（構造） | 採用 | §4、§5 |
| 穴は `B` が待たない順でも起きる。AC3 の表の誤りの対応が違う（構造） | 採用 | §1、§5 |
| 「違う Content」の単位、登録が先に消えた Scene の扱い、正しくない今の結果が書かれていない（目的） | 採用 | N1 に定義、AC2 に変える 1 点を書いた |
| 合流する要求にも同じ判定を使う。判定の場所を 1 つにする（目的） | 反映済み | 要求は gate の中で 1 件ずつ、同じ条件を通る（AC2、AC6） |
| 目的の文が手段（「一緒に管理し」）まで書いている。保守者の得る物を 1 文足す（目的） | 変えない。owner に案を示し、異議なく凍結の指示を受けた | 手段は上位計画の R3 が決めた範囲で、得る物は「片方だけが古くなる状態を無くす」に含まれる |

- A3 統合担当: 主担当。目的と利用者の文は変えていないので、目的レビューのやり直しは要らない。
- 構造の再レビューはしない。反映は条件の文言と手順の明確化で、設計、所有者、寿命、公開面は変わっていない。修正した版は外部計画レビューが読む。
- **外部計画レビュー 1 巡目**（[PR #427](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/427#pullrequestreview-6581518809)、読んだ head は `43a55c98c0fc4cc31364d1202f3ce0427f7a9be2`）: 阻害の指摘は無い。設計と `risk: normal` は妥当。提案 2 件は code で確かめて採用し、revision 2 に反映した。

| 指摘 | 採否 | 反映 |
|---|---|---|
| unload 済みかを見ずに返す誤りが、同じ表現で読み直す例が無いので全部のテストを通る | 採用 | AC5 の 1 つ目の例とテスト |
| 表現の比較を大文字と小文字を区別しない物に変えても、テストが見つけない | 採用 | AC3、AC6 |

- 2 件とも今の code で通る例の追加で、設計、T で落ちるのが AC2 の 1 件だけという予想、所要の見込みは変わらない。1 巡目に阻害の指摘が無いので、2 巡目と A2 の再レビューは行わない。

## 6. Phase B 実装結果

- 実装: `AssetRegistry.LoadedScene` に、読んだ登録と表現を constructor だけが書く欄と、「この登録がこの表現で読んだか」に答える `WasLoadedFrom` を足した。directory の Scene の行は新しい口 `AddContentScene` が作り、Addressables と預かった Scene は今の `AddScene` のままである。`LoadContentSceneAsync` は、ロードを始めた時に掴んだ登録を書き、再利用の条件を行に聞く。辞書、その掃除、テスト用の口は消した。13 章と、預かった Scene の code のコメントを合わせた。公開 API と asmdef は変えていない。
- T（テストだけの commit）: `efde8619d346272c75c3b50e9a04cbe7a589e71d`
- 実装の commit: `79769e39b305eefcceb690ab6f78466e2710facc`
- H（implementation head。実装の commit に、13 章の 1 文の修正だけを足した commit）: `ec3d13adb508be05478abc4f9d90da702c2898eb`
- T から H までの差分に `unity/Assets/OneStarMaker/Tests/` の file は無い。

| run（§5 の filter、描画なし） | 結果 |
|---|---|
| T | 161 件のうち 160 件が Passed、1 件が Failed。落ちたのは `D.SceneFinishedAfterItsDirectoryIsRemoved_IsNotReusedByTheNext` で、理由は「要求を拒む」の検査で例外が無かった事（`Expected: instance of ContentDirectoryException`、`But was: null`）。step は `failed`、exit 1。自然終了。約 1 分 26 秒 |
| 実装の commit | 161 件が Passed。step は `passed`、exit 0。自然終了。約 1 分 22 秒 |

- H では流し直していない。実装の commit との差は 13 章の文書だけで、テストの入力ではない。
- T と実装の commit のテストの完全名の集合は同じで、§5 の表に名前を挙げたテストは全部ある。
- class ごとの件数（2 つの run で同じ）: `AssetLoadLifetimeTests` 20、`AdoptedSceneTests` 14、`ContentSceneLoadObserverTests` 28、`ContentSceneLoadWidthTests` 19、`SealedAssetBackendTests` 9、`ContentRequestLoaderTests` 15、`ContentDirectorySessionTests` 56（2 つの assembly の合計）。
- 行数: `AssetRegistry.cs` 270 → 299、`AssetManagement.ContentDirectory.cs` 281 → 272、`AssetManagement.AdoptedScene.cs` 183 のまま、`SceneReuse.cs`（新規）180、`Lifetime.cs` 447 → 445、`ContentRequestLoaderTests.cs` 450 のまま。
- **外部実装レビュー:** head `9129ef56c2ea41034148a6c984bbb8b376719be9` を読み、実装への阻害の指摘は無い（[所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/427#issuecomment-8274961943)、2027-01-01T06:33:37Z）。Unity の再実行と XML の照合はしていない。文書への非阻害の指摘 1 件を code で確かめて採用した。`UnloadSceneAsync` の後に `ReleaseScene` を省くと、close は unload 済みの行を飛ばすので、token の行が次の登録まで残る。
- HANDOFF との差（B 適応。条件も責務の配置も変えない）: §3 は 13 章の最後の文を「close の後は」に限るとしたが、上の順では限っても成り立たない。「unload 済みの行が残っていても再利用の対象にせず、次の要求では新しく読む」に替えた。
- AC2 のテストの範囲: AC2 は §1 の、`B` の要求が gate で待つ順を通す。`B` が待たない順は別には通さず、その後の `B` への要求を拒む事で見る（行の状態は同じ）。
- 機械検査: `contract-audit` は違反なし。`docs-audit` はエラー 0 件、警告 8 件（どれも他の作業文書）。
- 未実行: 判定 C の run、全回帰（流さない計画）、Player・Play（行わない計画）。
- Phase B 担当・モデル・ベンダー: 新しい session、Claude Opus 5.6（Anthropic）。A の主担当と同じ系列なので、共通の盲点がありうる。

### 動作確認

対象なし（§5）。

## 7. Phase C

### 発見 C（2027-01-01）

- 種別: 発見。GO / NO-GO は判定していない。
- 使用した evidence bundle の取得案内・状態: 未生成。commit で固定した implementation base から H までの完全な差分を直接読んだ。
- 読んだ物: 上の差分、台帳・Content の入口・預かった Scene の全文、`AssetManagement` の Scene のロード・unload・解放、`ContentDirectorySession` の Scene のロード・停止・close、登録と解除の製品の呼び手、§5 の表のテスト。
- 構造適合: §3 の責務マップと一致。計画外の責務・状態・依存・公開面は無い。表に無い file は `docs/README.md` の索引 1 行だけ（Phase A の commit）。行数は §6 のとおりで、500 行・50% 増の警報に当たる既存の file は無い。§6 の B 適応（13 章の最後の文）は code と合い、条件も責務も変えない。
- 契約との照合: N1・N2、S1〜S3、AC1〜AC6、常時契約への違反は見つからない。AC7 は差分の部分（T から H までにテストの file が無い、T に製品の file が無い）だけを確かめた。新旧の再利用の条件を場合ごとに比べ、結果が変わるのは AC2 の 1 点だけと読んだ。§5 の「これで落ちる誤り」は、どれも落ちる検査までの経路が code で読めた。
- 現在の問いを阻害する findings: なし
- 後続スライスへ移送する findings（どちらも、登録だけが外れて Scene が残る使い方を作るスライスの入力。製品では起きない）:
  - L1: 登録が 1 つも無い間に、残った directory の Scene を `UnloadSceneAsync` すると、`AddressableBackend` が token を黙って無視し、実物が残ったまま unload 済みの印が付く。次の登録は同じ identity を新しく読むので、2 つの Scene が載る。base から在る挙動で、unload は対象外（§1）、誰が unload するかは §2 の「ここでは答えない問い」。次の登録から新しく読むので、N1 の違反ではない。
  - L2: 拒む例外の文は表現の違いだけを言い、登録が違う時は原因と合わない。文は AC6 が変えないと決めている。
- 実行したテスト: なし（Unity は起動していない）。重い検証の限定実行もなし。
- 機械検査: `contract-audit` は違反なし。`docs-audit` はエラー 0 件、警告 8 件（どれも他の作業文書）。
- 判定必須のうち未実行: T と H の run の全部。
- 未確認事項: compile とテストの合否。§6 の run の XML。filter が選ぶ既存のテストのうち §5 の表に無い物の全文。実物の `ContentDirectorySession` を 2 つ使った順（テストは代役を使う）。
- 担当・モデル: 計画にも実装にも関わっていない新しい文脈、Claude Opus 5.6（Anthropic）。計画・実装と同じ系列なので、共通の盲点がありうる。§5.1・§6 と PR の本文にある外部レビューの結論が目に入ったが、根拠には使っていない。

### 判定 C

**判定: GO**（2027-01-01）。AC1〜AC7 を全部満たす。現在の問いを阻害する指摘は無い。

- 種別: 判定。実行担当と判断担当を兼ねた。
- 開始時の照合: 引き継いだ commit、作業ツリー、implementation head からの差分（この HANDOFF だけ）、PR の状態ブロックは食い違わない。
- 使用した evidence bundle の取得案内・状態: 未保存（§0 と同じ）。2 つの run の原出力を直接読んだ。
- 実行したテスト: `tools/Harness/watch-unity-run.ps1` に §5 の filter をそのまま渡し、描画なしで、T と H に 1 回ずつ流した（計画の回数どおり。無効になった run は無い）。起動の前後とも作業ツリーは clean で、runner が記録した版は T と H の SHA と一致する。どちらも自然終了で、強制の停止は無い。

| run | step | XML | Unity の終了コード | runner の所要 |
|---|---|---|---|---|
| T（06:44:32Z 開始） | `failed`、exit 1 | 161 件。Passed 160、Failed 1、Inconclusive 0、Skipped 0 | 2（test の失敗による通常の終了） | 82 秒 |
| H（06:46:08Z 開始） | `passed`、exit 0 | 161 件。Passed 161 | 0 | 81 秒 |

- T で落ちた 1 件は `D.SceneFinishedAfterItsDirectoryIsRemoved_IsNotReusedByTheNext`。理由は「要求を拒む」の検査で `Expected: instance of ContentDirectoryException`、`But was: null`。gate で待っていた `B` の要求が拒まれない事を指し、AC7 の求める理由と一致する。compile error は両方とも無い。
- class ごとの件数（2 つの run で同じ）: `AssetLoadLifetimeTests` 20、`AdoptedSceneTests` 14、`ContentSceneLoadObserverTests` 28、`ContentSceneLoadWidthTests` 19、`SealedAssetBackendTests` 9、`ContentRequestLoaderTests` 15、`ContentDirectorySessionTests` は `OneStarMaker.Tests.Editor` に 51 と `OneStarMaker.Tests` に 5。filter の外の class は無い。

| 条件 | 結論 | 根拠 |
|---|---|---|
| AC1 | 満たす | 表のテストが H で Passed。拒否の code、`B` のロード 0 回、行の Scene、別の identity のロードを見ている |
| AC2 | 満たす | 表のテストが T で Failed、H で Passed。`A` の呼び手の成功、待っていた要求と後の要求の拒否、ロード 0 回を見ている |
| AC3 | 満たす | 表の 4 件が H で Passed。既存の 3 件は行の Scene が変わらない事を直接は見ないので、拒む経路が台帳へ書く前に例外を投げる事を code で確かめた |
| AC4 | 満たす | 表の 5 件が H で Passed。4 つの順のどれも、もう一度の要求の前後でロードの回数と行の Scene を見ている |
| AC5 | 満たす | 表のテストが H で Passed。3 つの例を全部通る |
| AC6 | 満たす | 差分と code を項目ごとに読んだ。辞書とテスト用の口は無く、代わりの辞書も無い。登録と表現は `readonly` で constructor だけが書き、値はロードを始めた時に掴んだ登録である。token の検査、世代の検査の位置、gate、通知、例外の文、公開 API、asmdef に差分は無い。「表現の記録」の記述は、この HANDOFF の外に残っていない |
| AC7 | 満たす | 上の 2 つの run。T と H の完全名の集合は assembly を区別しても同じで、結果の差は AC2 の 1 件だけ。T は製品の file を変えず、T から H までの差分に `unity/Assets/OneStarMaker/Tests/` の file は無い |

- §5 の表に名前のあるテストは、T と H の両方に全部在る。計測の有無を比べる `UnobservedLoadsMatchObservedLoads` も両方で Passed。
- 構造適合: §3 の責務マップと一致。§6 の B 適応（13 章の最後の文）は code と合う。
- 現在の問いを阻害する findings: なし
- 後続スライスへ移送する findings: 新しい物は無い。発見 C の L1 と L2 は code で確かめ、どちらも凍結した条件の違反ではないと判断した。
- 機械検査: `contract-audit` は違反なし。`docs-audit` はエラー 0 件、警告 8 件（どれも他の作業文書）。
- 判定必須のうち未実行: なし
- 検証の後に head が変わった場合の再利用: なし
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし
- 未確認事項: 全回帰と Player・Play（計画どおり行わない）。実物の `ContentDirectorySession` を 2 つ続けて使う順（後の登録は代役を使う）。別の thread からの呼び出し（今も保証していない）。この記録の commit の CI。
- 担当・モデル: 計画・実装・発見 C のどれにも関わっていない新しい文脈、Claude Opus 5.6（Anthropic）。同じ系列なので、共通の盲点がありうる。§6 と発見 C の欄、PR の本文は目に入ったが、判定の根拠には使っていない。

### 全回帰ゲート

- 状態: 流さない
