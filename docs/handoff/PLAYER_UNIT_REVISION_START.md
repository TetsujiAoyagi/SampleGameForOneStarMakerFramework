# S4-5a: 遊べる Windows Player で単位に分けた revision を起動する

## 0. メタデータ

- type: slice
- status: `D`（全回帰ゲートを通過。保存・引渡し確認へ）
- branch: `claude/s4-5a-player-unit-start` / PR base: `develop`
- implementation base commit: `f33be9c42c0aacea0ba4e5c25150561580a676bf`（凍結時の `develop` と一致）
- implementation head commit: `301b753caf18c35c60e7cc6d5ffa9a9713038da3`
- A3 凍結記録: 2026-12-24、owner（root）が revision 5（`b36ca36c57e00a140d7480d4ac8ac88994cf5f50`）を承認。会話で「コメント確認して対応あればしてから凍結」と指示を受け、[再レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/305#issuecomment-8017361909) で前回 3 件の解消と新規指摘なしを確認した。設計・受け入れ条件・検証方法は同版のまま凍結した。
- risk: `high`（Player の起動の契約のうち、baked の protected な値の扱いを 1 つ変える。Player の process の中で、単位の取得・検証・cache の lock・worker thread が初めて走る。合否に実機の Player の証拠が要る）
- owner: root
- created: 2026-12-17
- expires: 2027-02-28（親 program と同じ）または置換 revision。Phase D の保存・引渡し確認後に harvest する。
- harvest to: [Assets README](../../unity/Assets/README.md)（要求時解決を配線する起動の範囲）、[04 章](../../unity/Assets/Docs/Architecture/04-app-startup.md) §4.6・§4.7（Player の単位の起動、配線の条件、protected な値の照合）、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「単位に分けた revision の供給元」（Player でも loader の経路だけが取得する事）、[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（Windows の Player で単位を起動・取得した実測の節）、親 program §8 の S4-5 の行・「移送した入力」の S4-5 の項・§9.1 の表の行（付録 A の分け方もここへ移す）
- Phase A snapshot の取得案内・状態: 不要（Git 外の補助 file は無い。入力は base commit と本書だけ）
- Phase B result snapshot の取得案内・状態: 未保存（実装と検査要約は §6。固定レビュー入力の原本はローカル担当が保全）
- evidence bundle の取得案内・状態: 判定 C 相当の生記録、照合 script と fixture をローカル担当が保全。Artifact Storage の保存・取得確認は未完了
- C' blind bundle の取得案内・状態: 独立レビュー用原本とローカル相当の独立監査用の盲検入力・生証拠を保全。Artifact Storage への保存・取得確認は未完了。
- 引継ぎ票: 次は Phase D の担当。判定 C と証拠の監査は owner の承認したローカル相当で完了し、同じ SHA で全回帰ゲートが通過した。Evidence と削除前 HANDOFF の保管・独立取得確認を終えてから harvest と HANDOFF 削除を行う。最終 CI とブランチ保護を通してからマージする。

§1〜§5 は Phase A の凍結版。Phase B の結果は §6 に記す。
凍結時の差分は本書と `docs/README.md` の 1 段落だけで、Runtime、Editor、test、asset、`.meta`、asmdef を変えていない。
この計画は Unity も Player も実行せずに書いた。行番号と呼び出し元は base commit の source を読んで確かめた。

## 1. 目的と対象外

- 目的: 遊べる Windows Player（IL2CPP、ManagedStripping High、非 development）が、検証の case が起動の key で渡した、その Player と同じ checkout から publish した単位に分けた revision を、cache に索引と bootstrap の組だけがある状態から始め、bootstrap の外の単位を要求の時点に Player 自身の process で HTTP の取得元から取り、検証し、登録して、Title から InGame の `Player ready at Cell stream spawn` まで進める。取得元で壊れた単位は登録しない。端末の Player（S4-5 の残り）が前提にする取得・検証・登録のうち、Editor の無い IL2CPP の process で決まる部分を、端末と Android・iOS の toolchain 無しで事実にする。
- 利用者: なし（製品の入口を足さない。起動は検証の case が環境変数で行う。起動の key は Windows の検証の手段で、端末への設定の渡し方を決めない）
- 対象外:
  - target の固定（Framework の 3 つの定数と、SampleGame の Editor の入口が持つ同じ literal）を解く事、Android・iOS の build・転送・起動
  - Editor の入口（`unity/Assets/SampleGame/DependOnAll/Editor/Build/`）。S5-b（PR #301）で統合済みの host 登録、`PlayerOverlayLaunch`、記録・監視は変更しない。単位起動用の menu も追加しない
  - 遊べる Player で単位の base に上書きを重ねる事、Player の起動の後の先読み
  - content cache の根（保持の宣言）と回収を Player が持つ事。Player の native の hash
  - 単位でない Player の起動（遊べる Player の今の起動と上書き、動作確認の Player）の挙動と log
  - Player の観測を Editor の Play record に揃える事（U11 の (n)）
  - 取得が失敗した後に game が利用者へ見せる形と、待ちの時間の上限
- 現況（base commit で読んだ）:
  - Player は単位の key を拒む。`ContentUnitStartup.Decide` は `requiredPlayer` が真なら `A Player cannot start a revision divided into units`、Editor の Play でなければ `only available in Editor Play Mode` で `Rejected` を返し（`ContentUnitStartup.cs` 158〜159 行）、initializer が `InvalidConfiguration` にする（`AbstractApplicationInitializer.cs` 1295〜1297 行）。
  - Player は要求時解決を配線しない。配線の段は `_contentDirectorySession != null && !UseRequiredPlayerFileConfiguration` の時だけ走る（同 440 行）。`WireContentResolution` の中には Editor でない build の分岐が既に在り（同 950〜952 行。Editor では compile されない）、route・loader・供給元（`RegisteredDirectoryRoute`、`ContentRequestLoader`、`RegisteredUnitsProvider`）と供給（`ContentUnitSupply`）は `#if UNITY_EDITOR` の外にある（Editor 限定は snapshot の供給元と、load 済みの Scene の経路だけ）。単位の session では route の組み立ては成功するか例外で、`wired=false` にならない（`RegisteredDirectoryRoute.cs` 127〜163 行）。
  - 単位の session は loader を通らないと bootstrap の外の単位を取らない。直接の経路は未登録の単位の key に `EntryMissing` を返す（13 章「単位に分けた revision の供給元」の「直接の経路は取得しない」）。だから「単位の key を受ける事」と「配線する事」は切り離せない。
  - Player は自分の build の revision だけを遊べる。`PlayerContentConfiguration.Resolve` は baked の `content:buildIdentity` を含む 10 個の protected な値の override を拒み、installed の pair も baked の contentSet・buildIdentity で検証する（`PlayerContentConfiguration.cs` 22〜33 行）。単位に分けた revision は別に publish した物で、起動は `content:buildIdentity` が索引の revision である事を求める（`ContentUnitStartup.cs` 177〜179 行）。
  - initializer の単位の分岐（同 1306〜1311 行）は、Player の protected な値の照合（同 1312〜1321 行、1340 行）より前に return する。Player を通すだけだと、単位の起動は protected な値の照合を 1 つも受けない。
  - 起動は bootstrap の組を取得しない。cache に索引の写しと bootstrap の組が在る事を `InstalledRevisionUnits.VerifyBootstrap` が索引の digest で確かめ、無ければ `InvalidConfiguration` にする（`ContentUnitStartup.cs` 318〜325 行）。
  - 遊べる Player は、content を登録してから、配線の段より前に UICommon と SceneResourceMap を登録した content から直接の経路で読む（`BootstrapSourcePolicy.Plan` の content が先の順）。SampleGame の単位の分け方では、UICommon と SceneResourceMap は common に入り、起動の組（bootstrap の組）は common と `OutGameScene` の単位である（`SampleGameUnitLayout.cs` 15〜20 行）。だから配線の前の読み込みは bootstrap の組で足りる見込み（Player では未実行）。初回 Scene の load は配線の後なので、初回 Scene が bootstrap の外でも要求の時点の取得になる。
  - 遊べる Player の baked の contentSet は宣言の名前（`spring-full`。`SampleGamePlayerBuildCoordinator.cs` 242 行）で、SampleGame の単位の revision も同じ宣言から出す（`SampleGameUnitReleaseBatch`、`-osmPurpose spring-full`）。
  - Player の起動の case は既に在る。`PlayerKindEndToEndTests`（`unity/Assets/SampleGame/Tests/Editor/Build/`、475 行）が、写した Player を `SAMPLEGAME_` の環境変数つきで起動し、log と record を `TestResults/s41/<S41_RUN_ID>/` に残す。`LaunchPlayableHuman` は、実行担当が desktop の操作で「スタート」を 1 回 click して InGame まで進める形（S4-1 の AC6）。`LaunchPlayableKindOverride` は protected な値の override で Player が終了コード 1 で終わる事を見る形。
  - 検証の道具は在る。単位の publish は batch の Unity（`tools/s44b5-samplegame-units.ps1` の形。取得元の root は `unity/UserSettings/OSMContentOrigin.json` で渡す）、loopback の HTTP の取得元は模擬の LAN の server（`tools/s43b-lan-server.ps1`。path ごとに byte を反転する fault を持つ）。Editor の Play は `content:unitOriginHttp` で単位を取得済み（S4-3b-2）。
  - content cache の store は local の NTFS と Windows の target だけを受ける（`ContentLocalNtfs` は kernel32 を呼ぶ。lock は `FileShare.None`）。Windows の Player ではこの前提のまま動く見込みで、他の platform は S4-5 の残りが決める（[CONTENT_CACHE_STRATEGY.md](CONTENT_CACHE_STRATEGY.md) §9.2）。
- UC ごとの利用者の入力: なし

## 2. 意思決定と受け入れ境界

- このスライスが答える問い:
  - Q1: 遊べる Windows Player で、単位に分けた revision の bootstrap の組の検証と登録が通り、初回 Scene まで起動するか。
  - Q2: Player の process の中で、bootstrap の外の単位を要求の時点に HTTP の取得元から取り、検証し、登録できるか。壊れた単位を拒むか（managed の SHA-256、`HttpClient`、worker thread、cache の lock、NTFS の判定、JSON の型が IL2CPP・ManagedStripping High で動くか）。
  - Q3: それを足しても、単位でない Player の起動は今と同じか。
- 進める最低条件:
  - 不変条件:
    - I1: 単位の key の無い Player の起動は、起動の分岐、判定が読む log の行（登録の行、初回 Scene の行、配線の行が無い事、`[ContentUnits]` の行が無い事）、終了コードが今と同じである。動作確認の Player（smoke）と、Player でも Editor の Play でもない起動は、単位の key を今と同じ文の `InvalidConfiguration` で拒む。Editor の単位の Play は変わらない。崩しうる経路: `Decide` の Player の拒否を外す時に smoke まで通す事、配線の条件を全ての Player に広げる事。探索した境界: `Decide` を直接呼ぶのは initializer（1295 行）、`ContentUnitStartupDecideTests.cs` 43 行、`PlayEntryUnitTransactionTests.cs` 316 行の 3 か所。test の口 `DecideFromValues` の呼び手は 5 か所で、全て Player でない起動として呼ぶ。`BootstrapSourcePolicy.Plan` の呼び手は initializer（364 行）と `BootstrapSourcePolicyTests` だけ。未確認: 無い。
    - I2: 遊べる Player は、baked の値と食い違う単位の revision を始めない。保証は 3 つに分かれ、この slice が持つのは (a) と (b) である。拒否はどれも何も登録する前に起きる。単位の key がある Player の起動は、baked の content の directory へ落ちない。崩しうる経路: 単位の分岐が Player の照合より前に return する今の順序。未確認: 無い。
      - (a) 設定の一致と妥当性（この slice が足す照合）: baked の `content:schemaVersion`・`content:runtimeMode`・`content:contentSet`・`content:target`・`content:representation`・`content:firstScene`・`content:relativeDirectory`・`content:probeToken`・`content:playerKind` の override は今と同じく拒む。`content:unitContentSet` が baked の contentSet と違えば拒み、baked の contentSet が空の Player は単位の key を拒む。baked と重ねた config が同じ値でも、schemaVersion が対応する版（`PlayerContentConfiguration.SchemaVersion`）でない、baked の target が実行 file の target と違う、representation か初回 Scene が空、は拒む（単位でない Player では `PlayerContentConfiguration.Read` が同じ事を見ている。等しいかだけを見る照合では、両方が同じ不正な値の時に通ってしまう）。`content:relativeDirectory` は override の拒否だけを見る（単位の起動は baked の directory を読まないので、path の形は見ない）。
      - (b) 索引の同一性（既存の検証。変えない）: `content:buildIdentity` だけは、単位の key がある時に限り索引の revision を受ける。その revision は、cache の索引の写しと、contentSet・revision・`content:unitRevisionIndexSha256`・実行 file の target で照合される（`InstalledRevisionUnits.VerifyBootstrap`）。digest が示すのは、渡した値と cache の内容が合う事までで、発行者が誰かと、exe と content が合うかは示さない。
      - (c) 実際の content の互換（この slice は保証しない）: 単位の revision の中身の表現が baked の representation と合う事と、Player の script と content が合う事を、起動は確かめない。登録の後の `WarnOnDeclarationMismatch` は、どの起動でも Warning を 1 行出すだけである（`AbstractApplicationInitializer.cs` 870 行）。この slice の検証は、Player と revision を同じ checkout・同じ目的（`spring-full`）から出す事を制約にし、その run で宣言の食い違いの Warning が出ない事を AC5・AC6 で見る。食い違う content を登録の前に拒む契約は後続が持つ（owner 裁定に記した残りの危険）。
    - I3: 単位の session の Player で route の組み立てが失敗したら、起動の失敗にする（黙って直接の経路で続けない。今の `RegisteredDirectoryRoute` は単位の session で成功か例外しか返さない。この性質を変えない）。
    - I4: 遊べる Player は、単位の key と、単位の上書きの key（`editor:contentOverlayPath`・`editor:contentOverlayIdentity`・`content:unitOverlayBaseUnits`）の同時を拒む（Player で単位の base に上書きを重ねる経路を、この slice で黙って開けない。`editor:contentOverlayDigest` と単位の key の同時は、今も誰に対しても拒んでいる）。
    - I5: target を定める Framework の 3 つの定数、`unity/Assets/SampleGame/DependOnAll/Editor/Build/` の全 file、content cache の store・lock・根の記録の code を変えない。
  - 成立条件:
    - P1: 遊べる Player を単位の key で起動すると、単位の登録・配線・初回 Scene の 3 つの行がこの順で出て、起動したまま留まる。
    - P2: その Player で InGame に入ると、起動の時点で cache に無かった単位を Player 自身が HTTP の取得元から取り、`Player ready at Cell stream spawn` まで進む。
    - P3: 取得元で 1 byte 違う単位を、Player は cache に入れず、登録しない。
- 受け入れ条件:

| ID | 条件 | 守る物 | 検証する場所 |
|---|---|---|---|
| AC1 | `Decide` は、単位の key の無い config に Player でも `None` を返す。smoke の Player と単位の key は今の文で `Rejected`、Player でも Editor の Play でもない起動も今の文で `Rejected`。既存の `ContentUnitStartupDecideTests` の case は、引数の足し方を除いて変えずに通る | I1 | offline の EditMode |
| AC2 | 遊べる Player と単位の key で、I2 (a) の 9 つの値の 1 つずつの override、baked と違う `content:unitContentSet`、baked の contentSet が空、はそれぞれ `InvalidConfiguration`。baked と重ねた config が同じ値でも、対応しない schemaVersion、空の representation、空の初回 Scene は `InvalidConfiguration`、実行 file と違う target は `TargetMismatch`。`content:buildIdentity` が baked と違う索引の revision である config は通り、返る representation と初回 Scene は baked の値 | I2 (a) | offline の EditMode |
| AC3 | 遊べる Player と単位の key に、I4 の 3 つの key を Editor の Play で通る組（上書きの 2 key と `content:unitOverlayBaseUnits`）で足した config は `Rejected`。同じ config は Editor の Play では今と同じく `Units` | I4 | offline の EditMode |
| AC4 | `BootstrapSourcePolicy.Plan` の「配線するか」は、Player でない構成では真、遊べる Player では単位の起動の時だけ真、smoke の Player では偽。既存の 3 つの出力（登録の位置、UICommon の規則、map の読み口）は全ての組で今と同じ | I1・P1 | offline の EditMode |
| AC5 | `LaunchPlayableUnits`（click しない）: Player の log に、`[AppInit] Content directory registered: identity=<出した revision> from=units bootstrap=<取得元の索引の bootstrap の組>`、`[AppInit] Content resolution: wired=true provider=registered-content-units contentSet=spring-full revision=<出した revision> target=StandaloneWindows64-Player …`、`[AppInit] Player content first scene: … identity=<出した revision> kind=playable stable=True` がこの順で出る。その後 60 秒終わらず、閉じる要求から 120 秒以内に終わる。起動した Player の写しの `content` の directory は空である。log に宣言の食い違いの Warning（`[AppInit] Content directory declaration '…' differs from the startup configuration`）が無い | P1・I2 | 実機（Player） |
| AC6 | `LaunchPlayableUnitsHuman`（取得元は loopback の HTTP だけ）: 起動の前の cache の installed は bootstrap の組だけ（case の直前に一覧を取って確かめる）。実行担当が「スタート」を 1 回 click すると、game の log に `Player ready at Cell stream spawn` が出て、Error 以上の行が無く、Player の log に宣言の食い違いの Warning が無い。Player の log に `[ContentUnits] supply batch=… kind=Request … state=Succeeded` の行が 1 つ以上ある。新しく取った単位は、起動の前と終了の後の cache の installed の差で決める（`deliveredBytes` は組の全体で新しく入れた量で、単位ごとの量ではないので、単位の特定には使わない）。新しく取った単位は 1 つ以上あり、全て bootstrap の外で、それぞれが `kind=Request`・`state=Succeeded` の終わりの行の `units=` に在り、その行は `deliveredBytes` が 0 でなく、`verifyMs` と `sectionMs` が `-` でなく、`registerCalls` が 1 以上である。窓は、`Player ready` の後で、全ての `supply start batch=<n>` に同じ番号の終わりの行が出てから閉じる。終了の後の cache の installed は、起動の前の集合に、成功の行の単位を足した集合と一致し（成功の行の単位で、起動の前から installed だった物は差に出ない）、増えた単位の manifest の SHA-256（test が計算し直す）は取得元の索引の値と一致する。増えた単位のそれぞれに、server の request の記録で、その単位の file への GET（`status` 200、`event` completed、`rule` -1）が在る。期限切れと、ここに挙げた証拠の欠けは不合格 | P2 | 実機（Player と desktop の操作） |
| AC7 | `LaunchPlayableUnitsWrongDigest`（`content:unitRevisionIndexSha256` を 1 文字変える）: 終了コード 1、失敗の stage は `register-content-directory`、登録の行と初回 Scene の行は出ない。cache の installed は起動の前と同じ | I2 の失敗経路 | 実機（Player） |
| AC8 | `LaunchPlayableUnitsProtectedOverride`。起動入力を取得元の索引・baked 設定と突き合わせ、正しい単位の key（revision・digest を含む）に、baked と異なる空でない `content:firstScene` だけを上書きしたことを確認する。Player の log で `ContentDirectoryException` の拒否文 `Protected Player unit content configuration was overridden.` に続いて `[AppInit] BeforeSceneLoad が失敗したため AfterSceneLoad をスキップします。` が出る。`[AppInit] AfterSceneLoad failed at stage` と登録の行は出ない。終了コード 1、cache の installed は起動の前と同じ。証拠欠けは不合格 | I2（initializer が単位用の照合を呼ぶ事） | 実機（Player） |
| AC9 | `LaunchPlayableUnitsCorruptUnitHuman`: 壊す対象は、AC9 用の `AcquireBootstrap` が起動前に取得元の索引から選ぶ（「スタート」が load する Scene を持つ単位で、bootstrap の組の外。その単位の manifest が挙げる content の file のうち最も大きい 1 つ。Player の log からは選ばない）。server はその file の先頭の 1 byte を毎回反転する。合格は次の全て。(1) 起動の前の cache の installed に対象の単位が無い。(2) 「スタート」を click した後、server の request の記録に、対象の file への GET で `rule` が反転の規則の番号、`status` 200、`event` completed、`bytesSent` が 1 以上の行が在る（壊れた応答が実際に返った事）。(3) Player の log に、`units=` が対象の単位を含む組の終わりの行が 1 つ以上在り、その全てが `state=Failed`・`registerCalls=0`・`sectionMs=-` で、少なくとも 1 つに同じ番号の `[ContentUnits] Unit request failed (batch <n>: …): integrity` の行が在る（分類が取得元に届かない・見つからないではなく、検証の失敗である事）。(4) log の全体に、`units=` が対象の単位を含む `state=Succeeded` の行が無く、`units=` が対象の単位を含む `supply start` の行は全て同じ番号の終わりの行を持つ（登録の成功も、登録してから失敗した組も、終わっていない組も無い事。登録の呼び出しは区間の中だけで起き、区間に入ってから失敗した組は `state=Failed` で `sectionMs` と `registerCalls` が残るので、(3) を対象の単位を含む全ての組に掛ける）。(5) `Player ready at Cell stream spawn` が出ない。(6) 終了の後、対象の単位が cache の installed に無い（同じ組で先に取れた別の単位は installed に残ってよい。既存の契約）。case は有限の期限を持ち（click から失敗の行まで、閉じる要求から終了まで）、期限切れ、証拠の欠け、(2) の行が無い（壊す所まで届かなかった）は不合格。その後の game の画面と終了の形は合否に使わない | P3 | 実機（Player と desktop の操作） |
| AC10 | 同じ head で既存の `LaunchPlayable`・`LaunchSmoke` を流す。record は今の合格の形。`LaunchPlayable` の Player の log は、登録の行が今の形（`from=directory`）で、初回 Scene の行の identity が baked の値で、`[AppInit] Content resolution:` と `[ContentUnits]` の行が無い。`LaunchSmoke` の Player の log にもその 2 種の行が無い | I1 | 実機（Player） |
| AC11 | 差分の file の集合（`git diff --name-status <base>...<head>`）が、§3 の表の file、新規の test の `.meta`（`PlayerUnitEndToEndTests.cs.meta`）、本書、`docs/README.md`、§0 の harvest 先の文書の中に収まる。禁止する folder（`unity/Assets/SampleGame/DependOnAll/Editor/Build/` と `unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/Distribution/`）の path が集合に無い（SampleGame の Editor の入口が持つ同じ literal と、`ContentCacheDamage.cs` の定数は、folder ごと差分に無い事で守る）。target を定める 3 つの定数の宣言の行（`BuildContentCoordinator.cs` の `TargetName`、`ContentCacheDamage.cs` の `SupportedTarget`、`AbstractApplicationInitializer.cs` の `ContentDirectoryTarget`）を `git show <base>:<path>` と `git show <head>:<path>` から名前で取り出し、base と head で同じ行で、値が `"StandaloneWindows64-Player"` である | I5 | 機械検査（name-status と宣言の行の照合。`--stat` は補助） |

- ここでは答えない問いと所有する後続スライス: どれも [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-5 の行が持つ。分け方は付録 A。Windows の Player だけで確かめられる物: Player の起動の後の先読み、取得が失敗した後の game の形と待ちの上限、取得の途中で Player が終わった時に残る staging の扱い、directory の取得元からの Player の取得、別の PC の HTTP の取得元からの取得、Player の native の hash、Player の根の持ち主と回収の時点、Player が自分の code と revision の互換を確かめる事、遊べる Player で単位の base に上書きを重ねる事と Editor の menu の入口（S5-b の登録を使う後続）。端末か toolchain が要る物: target の固定を解いた後の Android・iOS の build、転送、cache の置き場と lock の手段、設定の渡し方、描画。単位でない Player の配線と record（U11 の (n)）と、起動の段の時間の上限（U11 の (a)）は U11 のまま動かさない。
- スライス分割の判断:
  - 「単位の key を受ける」と「配線する」を分けない。配線が無いと bootstrap の外の単位が `EntryMissing` になり、Title までは遊べて InGame で落ちる Player を、単位の起動の成功として残す事になる。
  - 取得元は HTTP で確かめる。directory の取得元は file の copy で、端末の Player が使う経路ではない。HTTP の成功だけでなく、壊れた応答を拒む事（AC9）まで入れる。目的の「検証し」は、拒む側を見ないと確かめた事にならない。directory の取得元の key は Player でも今の規則のまま受けるが、Player での取得はこの slice では確かめない（AC5・AC7・AC8 は取得が起きない case で、key を渡すだけ）。
  - スパイクにしない。変更は Editor の Play で実証済みの経路を Player に通すだけで、別 revision を認める範囲は §2 で裁定済みである。分からないのは実行時の事実で、判定 C の実機の case がそれに答える。動かなければ §4 の差し戻し条件で Phase A へ戻す。
  - 先読み、上書き、menu の入口は入れない。先読みは起動の後に取得を並行に走らせるので条件が増える。上書きと入口は S5-b の host 側の変更を伴い、I5 の範囲を超える。
- 判定定義: GO は AC1〜AC11 の全ての合格。NO-GO は 1 つでも不合格。CONDITIONAL ACCEPT は定義しない（スパイクではない）。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約:
  - `Decide` の文（`A Player cannot start a revision divided into units`、`only available in Editor Play Mode`）は、smoke と Player でない起動に対して字面を変えない（既存の test と判定の照合が読む）。
  - `Decide` へ Player の種類を渡す形は、`ContentOverlayStartup.Decide` と同じ（Player の構成かの真偽と、検証済みの baked の種類）にする。test の口 `DecideFromValues` の署名は変えない（呼び手は全て Player でない起動）。
  - Player の単位の起動で、representation と初回 Scene は baked の値を使う（重ねた後の config から読まない）。
  - I2 (a) の妥当性の条件（schemaVersion、target、representation と初回 Scene が空でない事）は、`PlayerContentConfiguration` の新しい照合の中に書く。失敗の code は `Read` と同じにする（target の違いは `TargetMismatch`、他は `InvalidConfiguration`）。共通の validator を新しく作らず、`Read` と `Resolve` は変えない。
  - 単位の分岐で `ContentDirectoryConfiguration.Path` は cache root になる。Player の分岐でこの値を content directory として読む箇所が無い事を、Phase B が `_contentDirectoryConfiguration` の全ての読み手（base commit で file の中の 23 か所の参照）で確かめる。
  - 検証の case は run ごとの cache root（local の NTFS、短い path）を使い、開発用の cache root を Player に渡さない。Player は根を書かないので、共有の cache root で Player の供給の容量の確保が何を追い出すかは、この slice では保証しない。
  - Player を起動する case は、case ごとに新しい cache root を bootstrap の組だけの状態にしてから始める（前の case の取得が次の case の開始の状態を変えない）。`content:unitDiskBudgetBytes` は取得元の revision の全体の 2 倍以上を渡す（installed の集合の比較が、容量の確保の追い出しと競合しない）。
  - 実機の case の待ちは全て有限の期限を持つ（検証の基盤の期限で、製品の timeout の設計ではない）。期限切れは record に残し、合格にしない。
  - 単位の case は、写した Player をもう 1 つ写して `content` の directory を空にした物で起動する（content が単位から来た事を、log に頼らずに示す）。
  - 互換の case や fallback、使わない引数、Player 用の新しい config の key、Player の起動の製品の口を足さない。
- 未決事項: なし。
- **owner 裁定（2026-12-24、revision 4 への回答）** 遊べる Windows Player が build 時の baked の revision と別の revision を使うことを、開発・検証で明示的に起動する場合に限って認める。
    - 認める範囲: 起動の key を明示して渡した時だけ。条件は I2 (a) と (b) のとおりで、baked の contentSet・target・representation と一致し、索引の digest が必須、smoke には認めない。この slice は製品の入口を足さないので、利用者の Player が別の checkout・別の build の revision へ更新される経路は開かない。それを開けるかは、Player が code と content の互換を確かめる契約（S4-5 の後続）で決める。この slice は互換の仕組みを作らない。
    - 理由: (1) 配信を受ける Player は、build より新しい revision を遊ぶのが目的で、これを認めないと S4-5 の先が無い。(2) 認めない形（単位の revision を Player の build と同じ identity で出す）は、Player の build を単位の publish に結び付けるので `SampleGamePlayerBuildCoordinator` を変える事になり、I5 の範囲を超える。
    - 今の上書きとの違い: digest が必須である点は同じ。ただし今の上書きは、Editor の入口が `player-compat.json` で exe と content の食い違いを止めている。この経路にはその門が無い。digest が示すのは、渡した値と内容が合う事までである。
    - 受け入れる残りの危険: I2 (c)。Player の script と revision の content の食い違い（古い exe に新しい content、stripping で落ちた型を content が参照する、表現の違う content）を、起動は検査しない。code は、revision が同じ checkout から出たかを確かめない（確かめる手段が、後続の互換の契約そのものである）。この slice の検証は Player と revision を同じ checkout・同じ目的から出す。

## 3. 責務マップ

| file（base の行数） | 責務と変更 | 所有・寿命・依存・公開面 | 予想増分と警報 |
|---|---|---|---|
| `unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/ContentUnitStartup.cs`（468） | 起動の key から単位の起動を決める。`Decide` に Player の種類を渡し、遊べる Player を通す。smoke と Player でない起動の拒否、遊べる Player と単位の上書きの key の同時の拒否 | 状態を持たない internal の static。依存と公開面は変えない | +25〜40。最大 508 行。既存の key 判定に種類別の拒否を足すだけで、状態や依存を増やさないため分けない |
| `unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/PlayerContentConfiguration.cs`（57） | Player の protected な値の照合。単位の起動のための照合の口を 1 つ足す（baked・重ねた config・単位の設定・実行 file の target を受け、I2 (a) の食い違いと不正な値を拒み、baked の representation と初回 Scene を返す）。単位用の照合で protected 値の上書きを拒む時は AC8 の文を持つ `ContentDirectoryException`（`InvalidConfiguration`）を投げる。既存の `Resolve` は変えない | 状態を持たない internal | +30〜45。50% 増の警報が出る。非分割妥当: 同じ責務（Player の protected な値の照合）、同じ変更理由、同じ test の class |
| `unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/BootstrapSourcePolicy.cs`（164） | 起動の構成から起動の形を 1 回で決める。入力に「単位の起動か」、出力に「配線するか」を足す | 状態を持たない internal の static。呼び手は initializer の 1 か所 | +10〜20。警報なし |
| `unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs`（1557） | (a) `Decide` の呼び出しに baked の種類を渡す。(b) 単位の分岐で、Player なら上の照合を呼んでから設定を返す。(c) 配線の条件を plan の出力で読む | 所有と寿命は今のまま。公開面は変えない | +15〜25。500 行の警報は既に出ている。非分割妥当: 起動の分割は `RUNTIME_REFACTOR_CONTENT_DIRECTORY_STARTUP.md` が持ち、この slice は判断を 2 つの static へ出すだけで段を足さない |
| `unity/Assets/OneStarMaker/Tests/Bootstrap/ContentUnitStartupDecideTests.cs`（331） | AC1・AC3 の case | test | +40〜60 |
| `unity/Assets/OneStarMaker/Tests/BuildContent/PlayerContentConfigurationTests.cs`（320） | AC2 の case | test | +80〜110 |
| `unity/Assets/OneStarMaker/Tests/Bootstrap/BootstrapSourcePolicyTests.cs`（112） | AC4 の表。既存の 5 つの呼び出しに引数を足す | test | +30〜40 |
| `unity/Assets/SampleGame/Tests/Editor/Build/PlayEntryUnitTransactionTests.cs`（343） | `Decide` の呼び出しの 1 行に引数を足すだけ（316 行） | test | +0 |
| `unity/Assets/SampleGame/Tests/Editor/Build/PlayerKindEndToEndTests.cs`（475） | private な足場（写した Player の場所、起動、record、環境変数の掃除）を新しい class から使えるようにする。既存の case の record の形と挙動を変えない移動・可視性の変更だけ | test | ±0〜20 |
| `unity/Assets/SampleGame/Tests/Editor/Build/PlayerUnitEndToEndTests.cs`（新規） | `[Explicit]` の case: 単位の bootstrap の組だけを、渡された cache root へ取る 1 つ（`AcquireBootstrap`。取得の後に store の handle と lease を全て返す。driver が Player の case ごとに呼ぶ）と、Player の起動 5 つ（AC5〜AC9）。AC9 用の `AcquireBootstrap` だけが、取得元の索引と manifest から壊す対象を選び、起動前の record に書く（§5 step 6）。起動 case は選び直さない。Player の process の扱いは既存の `PlayerProcessRun` を使う。環境変数の接頭辞は既存の case と同じ所から取る | test。SampleGame の Editor の test の asmdef（Runtime の internal を既に読める） | 380〜480 |
| `unity/Assets/SampleGame/Tests/Editor/Build/PlayerUnitEndToEndTests.cs.meta`（新規） | Unity が作る `.meta`。上の file と対で commit する | test | 2 |
| `tools/s45a-player-units.ps1`（新規） | 判定の process の列。`tools/s42-player-overlay.ps1` と同じく実機の検証の基盤（`tools/Harness/Scenario.psm1`）の上の scenario で、合否は判定しない。AC9 の準備 record を読んで server の規則を設定し、ready を確認してから起動 case を呼ぶ。模擬の server は `tools/s43b-lan-server.ps1` をそのまま使う | 検証の driver。基盤と server は変えない | 200〜260 |
| `unity/Assets/SampleGame/DependOnAll/link.xml` | 条件つき。Player で stripping により型が落ちる事実が判定 C で出た時だけ、落ちた型の保持を足す。事実が無ければ変えない | SampleGame の Player の build の入力 | 0〜数行 |

docs（`unity/Assets/README.md`、04 章、13 章、実測の事実、親 program）は Phase D の harvest で変える。親 program の §9.1 の表の S4-5a の行も Phase D で足す（基盤に要る操作は、S4-2 の行の操作、S4-4b-5 の行の batch の Unity の起動、S4-3b の行の補助の process で、基盤を変えない）。

## 4. 実装計画

- 変更対象: §3 の表の file。
- 順序: (1) AC1〜AC4 の test を先に書いて既存の拒否・未配線がどの assert に抵触するかを記す（B の Unity テストは未許可。実行は判定 C）。(2) `Decide` と protected な値の照合。(3) `Plan` の出力と配線の条件。(4) `PlayerUnitEndToEndTests` と driver。(5) XML doc と code の comment（04 章を指す記述と「Player の構成では配線せず」の comment を今の挙動に合わせる）。
- Phase B から Phase A へ差し戻す条件:
  - Player で単位の取得・検証・登録が動かず、直すのに `Runtime/BuildContent/Distribution/` の契約か lock の仕組み、または Player の build の設定（`link.xml` への型の保持を除く）を変える必要がある。
  - 単位の revision の contentSet・representation を、遊べる Player の baked の値と一致させられない。
  - 配線が、単位でない Player の log か挙動を変えると分かった。
  - 単位の起動が baked の `content` の directory を読む（空にした写しで起動しない）。
  - desktop の操作の経路（S4-1 の AC6 と同じ形）が今の環境で成り立たない。
  - 「スタート」が load する Scene を持つ単位が bootstrap の組の中にあり、AC6 と AC9 の対象（起動の時点で cache に無い単位）を取得元の索引から選べない。
  - AC9 の条件（失敗の分類、登録の区間に入らなかった事）を既存の log の欄で示せず、供給か `Distribution/` の code に観測点を足す必要がある。
- 対象外を維持する方法は AC11 の機械検査。S5-b の統合後も `ContentResolutionLogPrefix` の値は `[AppInit] Content resolution: `。保持観測の登録（initializer 458〜459 行）とこの接頭辞は変更しない。`Plan`（364 行）、配線（440 行）、単位の判定と return（1295〜1311 行）だけが initializer の変更点である。

## 5. テストとレビュー計画

- 単体テスト: AC1〜AC4（§3 の 3 つの test の class）。
- 差し戻し中の起点 `-Filter`: `ContentUnitStartupDecideTests|PlayerContentConfigurationTests|BootstrapSourcePolicyTests|PlayEntryUnitTransactionTests`
- 判定必須テスト: AC1〜AC4 は上の filter の限定 run。AC5〜AC10 は driver `tools/s45a-player-units.ps1` の 1 回の run（実機の証拠）。AC11 は `git diff --name-status <base>...<head>` と、3 つの定数の宣言の行の `git show` での照合（AC11 の行のとおり）。test の完全名は Phase B が §6 に表で書く（class は §3 のとおり）。
- 誤った実装の patch:

| patch | 言明 | 受け入れ条件 | 名指しの test |
|---|---|---|---|
| M1 | `Decide` が smoke の Player の単位の key も通す | AC1 | `ContentUnitStartupDecideTests` の smoke の case |
| M2 | initializer が Player の単位の起動で protected な値の照合を呼ばない | AC8 | `PlayerUnitEndToEndTests.LaunchPlayableUnitsProtectedOverride`（実機。offline の test はこの patch を落とせない。照合の関数だけを確かめる AC2 と分けて書く） |
| M3 | 照合が baked と違う `content:unitContentSet` を通す | AC2 | `PlayerContentConfigurationTests` の contentSet の case |
| M4 | `Plan` が smoke の Player か、単位でない遊べる Player で「配線する」を真にする | AC4 | `BootstrapSourcePolicyTests` の表のその 2 行 |
| M5 | `Plan` が遊べる Player の単位の起動で「配線する」を偽にする | AC4 | 同じ表の「遊べる Player、単位の起動」の行 |
| M6 | 照合が、baked と重ねた config の値が等しいかだけを見て、対応しない schemaVersion と実行 file と違う target を通す | AC2 | `PlayerContentConfigurationTests` の、同じ不正な値の 2 つの case |

- 全回帰ゲートの適用除外: なし（証拠の監査と外部実装レビューの後に最終の head で 1 回流す）。
- 全回帰ゲートの実行条件: `-WithGraphics` を付けて流す。
- 統合・Unity テスト: 上の判定必須テストのとおり。
- 操作・実行時・目視条件の検証経路（driver の step の列。1 つの検証用の checkout、run ごとの cache root と取得元の root。driver は `S41_RUN_ID` と新しい run の id に同じ値を置く。`tools/s42-player-overlay.ps1` と同じ）:
  1. `PlayerKindEndToEndTests.BuildPlayable`（既存）で遊べる Player を build し、写す。単位の case 用にもう 1 つ写し、`content` の directory を空にする。
  2. `unity/UserSettings/OSMContentOrigin.json` を run の取得元の root に置き換え（基盤の file の置き換えと復元。`tools/s44b5-samplegame-units.ps1` と同じ）、batch の Unity（`-executeMethod SampleGame.DependOnAll.Editor.Build.SampleGameUnitReleaseBatch.Run -osmPurpose spring-full`）で単位の revision を出す。revision と索引の digest は結果 file（`last-unit-result.json`）から、bootstrap の組と単位ごとの digest は取得元の索引の file から読む。
  3. AC5〜AC9 の各起動の直前に、driver が対象 case 名と run ID を環境変数で渡し、新しい cache root へ `PlayerUnitEndToEndTests.AcquireBootstrap` で bootstrap の組だけを取り、installed の一覧を記録する（一覧が取得元の索引の bootstrap の組と一致しなければ、その case を始めない）。
  4. directory の取得元の key で `LaunchPlayableUnits`（AC5）、`LaunchPlayableUnitsWrongDigest`（AC7）、`LaunchPlayableUnitsProtectedOverride`（AC8）。
  5. 模擬の server を取得元の root で loopback に起動し、`content:unitOriginHttp` だけで `LaunchPlayableUnitsHuman`（AC6。実行担当が Title の画面を保存し、「スタート」を 1 回 click し、InGame の画面を保存して窓を閉じる）。server の request の記録を残す。
  6. AC9 の step 3 では、準備用 Editor process の `AcquireBootstrap` が §5.4 の方法で対象を選び、run ID、case 名、revision、単位名、取得元 root 相対の file path、size を専用 record に書いて終了する。driver は `Invoke-ScenarioTests` の正常終了後に今回の record を読み、欠落・識別子の不一致・対象の曖昧さがあれば起動せず不成立とする。AC6 と別の空の StateDirectory に、対象 path だけの規則（`flipByteAt=0`、`times` 省略）を `program.json` に書く。別 file にも接頭辞で当たる場合は止める。新しい loopback server の `ready.json` を確認し、その URL を唯一の取得元にして別の Editor process で `LaunchPlayableUnitsCorruptUnitHuman` を呼ぶ。実行担当が「スタート」を押し、失敗の観測後に閉じる。準備 record、規則、ready と request の記録を残す。
  7. 既存の `LaunchPlayable`・`BuildSmoke`・`LaunchSmoke`（AC10）。
  - 観測と合否: 新しい case は Player の log、game の log、record、前後の cache の一覧、server の記録を `TestResults/s45a/<RunId>/` に残す。既存の case の record は今の場所（`TestResults/s41/<RunId>/`）に出る。判定の担当が両方を読む。driver と test は合否を判定しない（XML の合格は record を書き終えた事だけを示す）。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: 次は source から読んだだけで、Player では未確認。全て Unity の build または明示テストを要するため、B 後の軽い動作確認の対象外。初回確認は Phase C の実行担当が下記の条件を AC5〜AC10 の各 run で行い、不成立の時は §4 の差し戻し条件で止める。
  - Editor では compile されない配線の分岐（initializer 950〜952 行）。
  - JSON の型（`ContentRevisionIndex`、cache の store と staging の記録、取得元の head）が ManagedStripping High で読めるか。
  - Player の hash は managed の経路（native の CNG は Windows の Editor だけ）。Editor で測った時間は当てはまらない。
  - 供給が main thread の `SynchronizationContext` を捕まえ、worker を `Task.Run` で走らせる事。取得元の呼び出しと lock の待ちが thread を止める事。
  - `HttpClient` が IL2CPP の Player で動くか。
  - test の process（Editor）が bootstrap の組を取った後に、Player の process が同じ cache root の lock と lease を取れるか。
  - 終了は供給の worker を待たない。取得の途中で閉じると staging が残りうる（AC6 が閉じる時点を決めている理由。残った物の扱いは後続）。
  - desktop の操作で「スタート」を click する経路は S4-1 の AC6 で使った既存の形で、今の環境での成立は判定 C の AC6・AC9 で確かめる。
- 人間の判断が必要な条件と合意した担当・証拠の受け入れ方: なし（desktop の操作は実行担当が行い、合否は log と cache の一覧で読む。画像は補助の記録で、合否に使わない）。
- 高コスト証拠: Player の build と単位の publish（通常の run は playable と smoke の build 各 1 回、単位の publish 1 回。別途 M2 は patch を当てた checkout で playable を再 build し、同じ手順で単位を publish して AC8 だけを実行する。通常版の exe の流用は不可。XML の完了だけで赤とせず、正しい索引と override の下で AC8 の拒否条件が破れることを照合する）。期待値は実装から独立に導く: revision・digest・bootstrap の組は publish の結果 file と取得元の索引から、cache に増える単位は file system の前後の差と test が計算し直す SHA-256 から、取得が HTTP で起きた事と壊れた応答が返った事は server の request の記録（当たった規則の番号を持つ）から、壊す対象は取得元の索引から読み、Player の log の値を期待値にしない。
  - AC9 が Player の run で示す事と、示さない事: 示すのは、IL2CPP の process が HTTP で受けた壊れた file を検証で落とし、その組が登録の区間に入らず、対象の単位が cache に入らなかった事（server の記録、終わりの行の `registerCalls=0`・`sectionMs=-`、失敗の分類 `integrity`、終了の後の一覧）。検証が install と登録より前に在るという契約そのものは、既存の offline の test（`ContentUnitAcquisitionTests.TamperedUnitContent_IsNotInstalled`、`ContentAcquisitionTests.EveryOriginDeliversWrongBytes_EndsAsIntegrityFailureWithoutInstalling`）が持ち、全回帰ゲートで流れる。この slice は `Runtime/BuildContent/Distribution/` と供給の code に観測点を足さない。
- 判定 C の照合 script の方式: 判定 C の offline 実行。入力は case ごとの Player の log・game の log・record・cache の一覧・server の記録で、AC5〜AC10 の行の有無・順序・値の一致を照合する。合成 fixture の場合と期待は次のとおりで、ここで固定するのは人間が読む条件と期待だけである。試行で生成したものは破棄する。判定 C の担当が凍結版から新しく作る script と fixture は git に入れず、判定の evidence bundle に置く（AC11 の検査を script にする時も同じ置き場）。
  - AC5: 合格の組（合格）、3 つの行の順が違う（不合格）、宣言の食い違いの Warning が在る（不合格）、`content` の directory が空でない（不合格）。
  - AC6: 合格の組（合格）、増えた単位の GET が server の記録に無い（不合格）、成功の行の単位が cache の差に無い（不合格）、`registerCalls=0` の成功の行（不合格）、終わりの行の無い `supply start`（不合格）、期限切れの record（不合格）、cache の差が空（不合格）、差の単位が bootstrap の中（不合格）、`deliveredBytes` が 0 でない成功の行に起動の前から installed の単位が混ざる組（合格。単位は差で決める）、増えた単位の manifest の SHA-256 が索引と違う（不合格）。
  - AC9: 合格の組（合格）、反転の規則に当たった行が無い（不合格）、失敗の分類が `unreachable`（不合格）、対象の組の `registerCalls` が 1（不合格）、対象の単位を含む `state=Succeeded` の行が在る（不合格）、対象の単位を含む別の組が `state=Failed` で `registerCalls=1`・`sectionMs` が数値（不合格。登録してから失敗した組）、対象の単位を含む `supply start` に終わりの行が無い（不合格）、終了の後に対象の単位が installed に在る（不合格）、`Player ready` が在る（不合格）、起動の前から対象の単位が installed に在る（不合格）、期限切れの record（不合格）。
  - AC7・AC10: 各合格の組（合格）、AC7 は登録の行が在る組（不合格）、AC10 は `[AppInit] Content resolution:` の行が在る `LaunchPlayable` の log（不合格）。
  - AC8（記載順）: 正しい拒否（合格）、登録の行が在る（不合格）、終了コード 1 で未登録だが別の BeforeSceneLoad 例外で単位用の拒否文が無い（不合格）、正しい拒否の記録に AfterSceneLoad の stage 失敗行も混じる（不合格）、拒否文はあるがスキップ行が無い（不合格）、正しい拒否の記録でも起動入力の digest が索引と違う（不合格）。
- 機械検査: AC11 の name-status と宣言の行の照合、repo の offline の検査（`offline-checks`）。
- A0/A1 主担当・モデル・ベンダー: Claude（Anthropic）。モデルの版は記録しない。
- 独立レビュー・証拠の監査の担当・モデル・ベンダー: A2 は §5.1・§5.4 のとおり。C' は A2・照合試行・実装・判定に関与していない別 session の独立担当に割り当てる。独立レビューと証拠監査の各回で所見を隔離し、実際のモデルと独立性は §8 に記録する。
- 独立性の記録: 初回 A2 の 3 件は主担当と同じ系列（Claude）の別 session で、共通の盲点がありうる。別系列の外部計画レビュー（§5.2・§5.3）と §5.5 の指摘対応後の再レビューを完了した。

### 5.1 A2 の独立レビューと A3 の採否

A2 は 2026-12-17 に、主担当と文脈を共有しない Claude（Anthropic）の別 session 3 つで行った。入力は base commit `be0d2c8b` の作業 tree（初稿を外した状態）である。

- アーキテクチャゲート: 初稿の全文（sha256 `07876b26…`）を渡し、現況の主張と行番号を source と突き合わせ、起動の経路を追わせた。
- 目的のレビュー: 目的の 1 段落だけ（sha256 `5365a265…`）を渡した。計画は見せていない。
- 代案の構造: §1（目的・対象外・現況、sha256 `d898ff78…`）だけを渡し、計画を見せずに構造を作らせた。

| 指摘（出所） | 採否 | 反映 |
|---|---|---|
| initializer が protected な値の照合を呼ぶ事を、どの受け入れ条件も確かめていない（ゲート、阻害） | 採用 | AC8 と case を足し、M2 を実機の case に結び付けた |
| `Decide` の呼び手の一覧が誤り。署名を変えると §3 の外の file が変わる（ゲート、重要） | 採用 | I1 の境界を直し、`PlayEntryUnitTransactionTests.cs` を §3 に足し、`DecideFromValues` の署名を変えない制約を置いた |
| 既存の Player の回帰の条件が、不変条件の言う範囲を確かめていない（ゲート、重要） | 採用 | I1 を判定が読む行に絞り、AC10 に読む行を挙げた |
| 目的が端末について言い過ぎる。cache の store・lock・target・設定の渡し方は Windows で決まらない（目的、重要） | 採用 | 目的を「Editor の無い IL2CPP の process で決まる部分」に絞った |
| 目的が開始の状態（cache に bootstrap の組だけ）と revision の出所を言っていない（目的、重要 2 件） | 採用 | 目的に書き、AC6 の開始の状態と合わせた |
| directory の取得元だけでは端末が使う経路を確かめない（目的、重要）。HTTP の key を黙って開ける（ゲート、軽微） | 採用 | 取得の成功と拒否を loopback の HTTP で確かめる（AC6・AC9）。directory の取得元は受けるが未確認と明記した |
| 「検証し」に失敗の側が無い（目的、軽微）。取得元で壊れた単位の case（代案） | 採用 | P3 と AC9 を足した |
| 配線の判定は `BootstrapSourcePolicy.Plan` に置く（代案） | 採用 | 別の関数を作る案をやめ、起動の形を決める既存の 1 か所に足した（§3、AC4） |
| representation と初回 Scene は baked から取る。単位の起動は baked の directory を読まない。`content` を空にした写しで起動して示す（代案） | 採用 | I2、実装制約、AC5 |
| 証拠の置き場（既存の case は `s41` の下）、publish の取得元の渡し方、閉じる時点の競合、S5-b の差分の書き方（ゲート、軽微 4 件） | 採用 | §5 の経路、AC6、§4 |
| Player の process に固有の危険（JSON の型、hash、thread、終了、lock）（代案） | 採用 | §5 の未知の経路に挙げた |
| Player が code と content の互換を確かめる仕組み（代案） | 後続へ | owner 裁定の残りの危険に書き、S4-5 の後続の問いにした |
| 目的の言い換えの「Editor の入口が渡した」（目的） | 不採用 | この slice は Editor の入口を作らない。渡すのは検証の case |
| unit の revision を別の key で運ぶ構造（代案の B 案。提案者も不採用） | 不採用 | Editor と Player で key の意味が分かれる |

レビューが確かめていない事: Unity と Player の実行、asset の中身（初回 Scene がどの単位にあるか）、`PlayerProcessRun.cs` と `SceneDirector` の内部。

### 5.2 外部計画レビュー 1 巡目と採否

2026-12-17 に owner が PR 305 へ貼った外部レビュー（ChatGPT / OpenAI。対象は head `7439a2e8`）。判定は「方向性は GO、凍結は修正の後」。指摘は base commit の source で確かめてから採否を決めた。

| 指摘 | source で確かめた事 | 採否 | 反映 |
|---|---|---|---|
| I2 の保証の範囲が実際より広く読める（重要） | 登録の後の `WarnOnDeclarationMismatch` は Warning だけ（initializer 868 行）。`VerifyBootstrap` は contentSet・revision・digest・target を照合する。AC2 の一致の照合は、実際の content の表現を確かめない | 採用 | I2 を (a) 設定の一致と妥当性、(b) 索引の同一性、(c) 実際の content の互換、に分けた。(c) は保証せず、同じ checkout・同じ目的という検証の制約にした（レビューが挙げた 2 つの道のうち小さい方。登録の前に content の表現を拒む契約は、互換の契約と一緒に後続が持つ）。その run で食い違いが無かった事は、Warning の行が無い事で AC5・AC6 が見る |
| `Read` の妥当性の確認が新しい経路で消える（重要の一部） | `Read` は schemaVersion、空でない事、実行 file の target を見る。新しい照合が等しいかだけを見ると、baked と重ねた config が同じ不正な値の時に通る | 採用 | I2 (a)、AC2、実装制約、M6。`content:relativeDirectory` の path の形は持ち込まない（単位の起動は baked の directory を読まない） |
| owner の裁定の範囲と、「今の上書きと強さが同じ」の言い方 | 上書きの互換の門（`player-compat.json`）は Editor の入口に在り、この経路には無い | 採用 | 未決事項を、開発と検証の明示の起動までに絞り、上書きとの違いを書いた。裁定の数は 1 つのまま |
| AC9 の陰性の証拠が弱い（重要） | 終わりの行は `units`・`state`・`registerCalls`・`sectionMs`・`failure` を持ち、失敗の行は分類（`integrity`・`unreachable`・`not-found`）を持つ。登録の呼び出しは区間の中だけ（`ContentUnitSupply.cs` 518 行）。server の記録は当たった規則の番号を持つ。規則は反転の位置が file の長さ以上だと反転しない（`s43b-lan-server.ps1` 334 行） | 採用 | AC9 を 6 つの条件にした。対象は索引から選び、位置は先頭の 1 byte にした。登録が無い事は既存の観測点で示せるので、Runtime に観測点を足さない。offline の test との分担を §5 に書いた |
| AC6 も要求・GET・検証と登録の対応を確かめる | 同上 | 採用 | AC6 に、成功の行の欄と、単位ごとの GET の行を足した |
| 期限切れ・証拠の欠け・壊す所に届かない場合を合格にしない。合成 fixture に入れる | | 採用 | AC6・AC9、実装制約、§5 の合成 fixture の一覧（この revision で固定した） |
| AC11 の `--stat` は条件を証明しない（重要） | 3 つの定数は `TargetName`・`SupportedTarget`・`ContentDirectoryTarget`。initializer はこの slice が変える file なので、file が差分に無い事では守れない | 採用 | AC11 を name-status の集合と、宣言の行の base・head の照合にした。`.meta` を §3 に足し、文書の差分を許す範囲を書いた。script の置き場は evidence bundle |
| AC5 の後の AC6 の開始の状態、disk budget、AC9 の有限の期限（非阻害） | AC5 の Title が bootstrap の外の単位を要求するかは未確認 | 採用 | case ごとに新しい cache root にした（§5 の step 3）。budget と期限は実装制約 |

- 目的と利用者は変えていない。目的のレビューのやり直しは要らない。
- アーキテクチャゲートの再レビューは要らないと判断した。責務・file・依存は増えず（増えたのは `.meta` の 1 行）、変えたのは保証の言い方、照合に足す妥当性の条件（既存の `Read` と同じ条件）、判定の定義である。
- この巡で確かめていない事: Unity と Player の実行。AC9 の失敗の分類が HTTP の取得元で `integrity` になる事は、source と offline の test の名前から読んだ見込みで、Player では未実行。「スタート」が load する Scene の名前と、それを持つ単位は未確認（Phase B が source から固定し、bootstrap の組の中なら §4 の差し戻し条件で止める）。

### 5.3 外部計画レビュー 2 巡目と採否

2026-12-17 に owner が PR 305 へ貼った外部の再レビュー（ChatGPT / OpenAI。対象は head `6c6e901e`）。判定は「計画レビュー GO。1 巡目の重要な指摘 3 件は解消。owner の裁定と既定の凍結前の作業を経て凍結してよい」。阻害の指摘は無い。非阻害の注意 2 件は base commit の source で確かめてから採否を決めた。

| 指摘 | source で確かめた事 | 採否 | 反映 |
|---|---|---|---|
| `deliveredBytes` は組の全体で新しく入れた量で、単位ごとの量ではない。AC6 の新しい単位は installed の差で決める（非阻害） | `ContentUnitSupply.Count` は、組の中で `Acquired` だった単位の `ContentBytes` を足し、`AlreadyInstalled` の単位は数だけ数える（`ContentUnitSupply.cs` 395〜402 行）。`deliveredBytes` が 0 でない行に、既に installed の単位が混ざりうる | 採用 | AC6 の新しい単位の決め方を cache の差にし、成功の行・manifest の SHA-256・GET と突き合わせる形に直した。合成 fixture に 4 つ足した |
| AC9 は対象の単位を含む全ての組について、登録の区間に達した別の失敗の組や、終わっていない組が無い事も確かめる（非阻害） | 区間は登録の呼び出しの数を記録した後で失敗を受け取り、`Failed` で終わりうる（`ContentUnitSupply.cs` 513〜529 行）。その組は `sectionMs` が数値で残る。始まりの行は `units=` を持つ（`ContentUnitSupplyRecords.cs` 181 行） | 採用 | AC9 の (3) を対象の単位を含む全ての終わりの行に掛け、(4) に始まりの行と終わりの行の対応を足した。合成 fixture に 2 つ足した |

- 変えたのは AC6 と AC9 の判定の言い方と合成 fixture の一覧だけで、目的、責務、file、依存、run の数、Runtime の観測点は変えていない。目的のレビューとアーキテクチャゲートの再レビューは要らない（外部の再レビューも A1・A2 のやり直しを求めていない）。
- この巡で確かめていない事は §5.2 と同じ: Unity と Player の実行、Player での失敗の分類、「スタート」が load する Scene を持つ単位。合成 fixture の file はまだ作っていない（凍結の直前の照合の試行で作る）。この巡の反映は外部レビューを通していない。

### 5.4 revision 4 の統合と照合試行（2026-12-24）

主担当は Codex（GPT-6、OpenAI）。PR #305 の revision 3（`02739bab`）に `develop`（`f33be9c4`）を取り込み、§1・§3 の参照先と呼び手を再確認した。目的・利用者、I1〜I5、P1〜P3、AC1〜AC11、M1〜M6 の各行は維持する。

**検証手順の確認**

- S5-b 後の `SampleGameUnitReleaseBatch.Run` は `PlayHostAccess.RequireDefault()` から宣言と出力先を引く。`SampleGamePlayHost` の登録と `ContentOriginSettings.ResolveRoot` に従い、step 2 の JSON の `originRoot` を run 固有の値にする。`artifacts/bs2b/batch/last-unit-result.json` の `originRoot` が指定先と一致し、`revision` と `indexSha256` が取得元の head と索引の実バイトに合うことを確認する。`LaunchDefaults.EnvironmentVariablePrefix` は既存 case が掃除する `SAMPLEGAME_` と同じ。テストは完全名の末尾を `$` で固定し、各明示 case の XML は該当 1 件を確認する。
- 「スタート」直後の `HomeScene` は payload を持たない。`TitleScene` → `HomeScene.OnStabledImpl` → `SceneFlow.EnterInGameAfterArrival` → `InGameSession` と進み、到達点の log は `PlayerScene.cs` 181 行で出る。AC9 の「持つ単位」は、取得元の `revision.json` の `units[].roots` に Scene の `PlayerScene` を持つ単位とする。S4-4b-5 の E1 では `InGameScene`。今回も一意かつ bootstrap とその祖先の外であることを起動前に確かめ、選べなければ §4 で止める。単位の identity 配下の `transport.json` を索引の digest と照合し、最大 size の content file を選ぶ。同率は manifest の記載順で先頭。位置 0 が反転可能なことを確認し、AC9 用の server を新しく起動する。
- AC6・AC9 は case 別に、起動引数、渡した検証用 key、索引・manifest、起動直前と終了後の一覧、click と閉窓の UTC、時限と実測時刻、未抽出の両 log、server の規則と `requests.jsonl` を残す。server の記録に method 欄は無い。通常の file に対する 200 completed は GET に限る（`s43b-lan-server.ps1` 298〜354 行）。制御 URL を除き、対象 path と規則番号を照合する。AC9 は click 後の対象 GET と結び付けられなければ合格にしない。

**試行の結果と採否**

試行の入力は revision 3 の HANDOFF 固定 copy（UTF-8、LF、末尾改行あり、SHA-256 `a042a1b7ba9a87cf9e9641aed63c61c2d0f03355286ae449ee50fb0196440567`）。比較の正本は試行前の §5 の記載順で各 AC の 1 番から数える。AC7・8・10 はそれぞれ正常、異常の順。起草・統合に参加していない GPT-6（OpenAI）の別 session に AC5〜10、判定定義、実装制約の該当部分、照合方式と合成条件だけを渡した。本文に期待が含まれるため盲検ではない。同系列のため独立性制約あり。C' は別担当とする。通信・資格情報・本番設定から隔離した V8 上で合成 record と偽 transport だけを使った。

主担当が各出力を事前の期待と突き合わせた結果は **一致 31、不一致 0、未実施 0**。AC5 は 4 件、AC6 は 10 件、AC7・8 は各 2 件、AC9 は 11 件、AC10 は 2 件。合格は各先頭と AC6 の 9 番、残りは不合格。試行物は保存しない。これは revision 3 の合成例の結果であり、revision 4 の検証、判定 C、実機の合格を意味しない。

| 論点 | 採用する読みと理由 |
|---|---|
| 共通・AC5 | cache と空の写しは単位起動に適用し、AC10 は従来の写しを使う。AC5 は必須欄が一致する登録、配線、初回 Scene の初出順を読む。可変の付加欄を含む行全体の文字列一致は求めない。60 秒以上、120 秒以内は境界を含める。試行では重複行と境界値は未検証。 |
| AC6 | 前集合と成功行の単位の和集合が後集合。片方向なら 3 番の取りこぼしを見逃し、成功した全単位が新規とすると 9 番の既存単位を誤って落とす。差の各単位について条件を満たす Request 成功行とその単位の file への GET が各 1 件以上必要。全 file の GET を求めると 1・9 番が落ちる。量は正、時間は非負の数値、game の Error 以上には Critical も含む。8 番は開始時の組にも違反する。 |
| AC7・8 | 終了コードと前後集合を両方で照合する。AC7 は同長の digest の 1 文字差と失敗 stage、初回 Scene 不在も確認する。AC8 の正しい key は試行では前提。実機では起動入力を索引と baked 設定に照らす。 |
| AC9 | 対象単位の全終端を調べる。代表の失敗だけを見ると 5・6 番を見逃す。対象の全開始に同番号の後続終端が必要で、integrity は同番号の失敗が 1 組以上。ready の有無は両 log で確認する。終了形は不問だが期限切れは落とす。10 番は開始時の組にも違反する。 |
| AC10 | 試行は既存の合格形を入力値として受け、追加の log 条件を照合した。実機では同一 head の両 record から直接読む。両方とも timeout・kill なし。playable は初回 Scene まで 120 秒以内、60 秒生存、閉窓要求から 120 秒以内に終了し smoke receipt なし。smoke は 300 秒以内に自発終了、exit 0、schema 2 の receipt で succeeded が真、stage が completed、04 章の完了段階が揃う。 |

試行の時限・前後関係・反転は合成 record の申告を使った。判定 C では原記録で確かめる。以上の読みで §5 の全例の期待は変わらない。製品の責務、依存、所有・寿命、受け入れ境界に変更がないため、構造と代案の A2 の再実施は不要とした。

初回 A2 後に目的を改めたため、現行の目的原文だけ（SHA-256 `106a0ec774b2ec26124efd4d3e1100a1da8665ff2b567fac95da2adbe0931cbf`、利用者なし）で未関与の GPT-6（OpenAI）の別 session が目的を再レビューした。同一 checkout、代理取得や同梱への退避の排除、実際の進行と登録、壊れた応答の拒否を求める指摘を採用。§2 の制約と AC5〜9 に対応する。手動の選択 UI、代理登録、更新・復旧、端末対応を足さない点も §1・付録 A と一致する。目的の再変更はない。

この PC では Workflow の status が `store-not-migrated` を返した。固定入力は Git 内の本書と base のみ。後続の実行担当は Evidence の保存前に対応済み環境で task 状態と保存・取得経路を確認する。Unity・Player・desktop 操作は未実施。この時点では revision 4 の外部レビューと owner の凍結承認は未実施。

### 5.5 revision 5 のレビュー対応（2026-12-24）

PR #305 の revision 4（`ede10739577683e7d11d5fbe9725f1faa80ceb60`）へのレビュー 3 件を主担当（Codex、GPT-6、OpenAI）が確認し、全件採用した。owner は §2 の起動範囲を承認した。計画全体の凍結とは分けて記録する。

| 指摘 | 根拠と反映 |
|---|---|
| [公開文書と AC11](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/305#discussion_r5040975087) | `unity/Assets/README.md` 148 行は全 Player で配線しないと説明している。§0 と §3 の harvest 先に追加し、AC11 の許可集合にも含めた。Phase D で遊べる Player の単位起動だけを例外とし、通常起動・smoke・Addressables の説明を保つ。 |
| [AC8 の拒否理由](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/305#discussion_r5040975197) | initializer は設定を 275 行で読み、例外を 212 行で記録し、228 行で後段のスキップを記録する。登録段の失敗は 547 行の別の記録になる。既存の `Resolve` も buildIdentity の相違で拒否し得るため、単位用の照合に固有の例外文を使う。AC8 は起動入力、拒否理由、前後の段、未登録、終了コード、installed の全てを照合する。M2 は同じ正しい入力でこの拒否を迂回したことを確認し、証拠欠けや起動基盤の失敗を検出成功に数えない。 |
| [AC9 の準備順](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/305#discussion_r5040975288) | `Scenario.psm1` 677〜685 行の呼び出しは runner の終了結果を待つ。起動中の test から driver に規則の設定を頼むと間に合わない。§3 と §5 の step 3・6 で既存の準備 case に対象選定を置き、driver が規則を設定してから起動する。server は接頭辞にも一致するため対象の一意性を確認する。規則は 1 件で、対象の応答の `rule` は 0。 |

目的と利用者は変更していない。AC8 は I2 の拒否を識別する条件を強めた。AC9 の準備は既に計画した test と driver の責務内で順序を決めた。AC11 に追加したのは既存の公開文書 1 件だけである。公開 API、依存、所有、寿命、実機の起動数、責務の配置が変わらないため、目的・アーキテクチャ・代案の A2 再レビューは不要と判断した。

**照合試行**　§5 の合成条件を固定した revision 5 案（採否を追記する前の UTF-8、LF、末尾改行あり。SHA-256 `0de43980d7f74a96ad433cce1065de351d0535c4bb2c9f4d9159228f8d18ee3f`）を使用した。起草・統合に関与していない GPT-6（OpenAI）の別 session に、AC5〜10、判定定義、関連する実装制約・検証手順・照合規則、合成条件だけを渡した。本文に期待を含むので非盲検。同系列のため独立性制約あり。担当は本番設定・資格情報・通信から隔離した V8 で合成入力と偽 transport を使用した。

主担当が各 AC の記載順（1 始まり）で事前の期待と実出力を照合し、**一致 35、不一致 0、未実施 0**。AC5〜10 は順に 4、10、2、6、11、2 件。各 1 番と AC6 の 9 番が合格、他は不合格。試行物は保存しない。

- AC8 の 2〜6 番は順に登録、別例外、後段の失敗、スキップ行の欠落、digest 不一致で落ちた。それぞれの照合を省くと該当例が通るため、全てを必須とする。§5.4 の AC8 で前提とした digest も今回から照合した。
- 他の条件は §5.4 の読みを維持する。AC5 の順序・警告・空の写し、AC6 の差集合と成功行の双方向の対応・GET・登録・終端・digest、AC7 の未登録、AC9 の反転規則・分類・対象の全組・両 log・終了後の一覧、AC10 の配線行の禁止を省くと該当する反例が通る。AC6・9 の期限切れも不合格。AC6 の 8 番と AC9 の 10 番は開始集合にも違反する。
- 試行は正規化した記録で行った。生 log の抽出、実際の hash 再計算、AC9 の準備 record の識別子・接頭辞の衝突・server 起動、AC10 の既存の合格形の内部は試していない。これらは判定 C で原記録から確かめる。Unity・Player は未実行。

## 6. Phase B 実装結果

担当は Codex（GPT-6、OpenAI）。2026-12-24、§0 の凍結版から実装。implementation head は §0 のとおり。責務・受け入れ条件の変更なし。

- 遊べる Player の単位起動だけを追加した。`ResolveUnits` で保護する 9 値と contentSet、schema・target・representation・初回 Scene を照合する。buildIdentity は指定 revision として従来の bootstrap 検証に渡す。署名や配布元の信頼性は保証しない。
- `Plan` が要求時解決の配線を決める。既存の session、loader、保持観測と破棄経路を使い、単位起動は directory 選択前に戻る。通常の Player と smoke の経路を維持した。
- B 内の適応は既存の明示テストとの起動処理の共用、準備と起動の間のファイル受け渡し。AC9 は進行経路の `PlayerScene` を含む単位から反転対象を選ぶ。実際の所属・要求と拒否は実機で確認する。

### 外部実装レビューへの対応

2026-12-24T02:56:49Z、head `3f5d54ec9bdde7f740125e67f5a206c2cb90f739` への [owner 依頼のレビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/305#pullrequestreview-6490162180) を受領。製品の阻害指摘はなく、[AC6・AC9 の server 寿命の指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/305#discussion_r5041341891) を B 適応として採用した。`tools/s45a-player-units.ps1` の上限を 4,200 秒から 18,900 秒にした。順番待ち 240 分と起動テストの 60 分を含め、Editor の起動・終了と runner の後処理に 15 分の余裕を置いた。runner 自体に Editor 起動の上限はなく、この値は `stop` を受け取れない時の server の上限である。通常と例外時の `finally` の `stop`、helper の終了確認と `-KillOnTimeout` は従来どおり。修正済み実装の SHA は §0 の欄で特定する。

### 判定に使うテスト

§5 の限定 filter は既存 case も含めて実行する。表は追加・接続した case と driver が指定する完全名。引数の組は各 test の宣言による。

| 対象 | 完全名 |
|---|---|
| AC1 | `OneStarMaker.Tests.Bootstrap.ContentUnitStartupDecideTests.PlayerWithoutUnitKeys_KeepsOrdinaryStartup`<br>`OneStarMaker.Tests.Bootstrap.ContentUnitStartupDecideTests.PlayablePlayer_WithUnits_AcceptsTheRevision`<br>`OneStarMaker.Tests.Bootstrap.ContentUnitStartupDecideTests.SmokePlayer_WithUnits_KeepsRejection`<br>`OneStarMaker.Tests.Bootstrap.ContentUnitStartupDecideTests.OutsideEditorAndPlayer_KeepsRejection` |
| AC2 | `OneStarMaker.Tests.BuildContent.PlayerContentConfigurationTests.ResolveUnits_RejectsProtectedOverride`<br>`OneStarMaker.Tests.BuildContent.PlayerContentConfigurationTests.ResolveUnits_RejectsDifferentUnitContentSet`<br>`OneStarMaker.Tests.BuildContent.PlayerContentConfigurationTests.ResolveUnits_RejectsInvalidBakedAndMergedValues`<br>`OneStarMaker.Tests.BuildContent.PlayerContentConfigurationTests.ResolveUnits_RejectsWrongBakedAndMergedTarget`<br>`OneStarMaker.Tests.BuildContent.PlayerContentConfigurationTests.ResolveUnits_AllowsAnotherRevisionWithBakedStartup` |
| AC3 | `OneStarMaker.Tests.Bootstrap.ContentUnitStartupDecideTests.UnitOverlay_IsRestrictedToEditorPlay` |
| AC4 | `OneStarMaker.Tests.Bootstrap.BootstrapSourcePolicyTests.Plan_WiresOnlyNonPlayersAndPlayableUnits` |
| Editor 回帰 | `SampleGame.Tests.Editor.Build.PlayEntryUnitTransactionTests.ColdEntryValues_StartTheBootstrapSetWithTheSettingsOrigins` |
| AC5〜9 準備 | `SampleGame.Tests.Editor.Build.PlayerUnitEndToEndTests.AcquireBootstrap` |
| AC5 | `SampleGame.Tests.Editor.Build.PlayerUnitEndToEndTests.LaunchPlayableUnits` |
| AC6 | `SampleGame.Tests.Editor.Build.PlayerUnitEndToEndTests.LaunchPlayableUnitsHuman` |
| AC7 | `SampleGame.Tests.Editor.Build.PlayerUnitEndToEndTests.LaunchPlayableUnitsWrongDigest` |
| AC8 | `SampleGame.Tests.Editor.Build.PlayerUnitEndToEndTests.LaunchPlayableUnitsProtectedOverride` |
| AC9 | `SampleGame.Tests.Editor.Build.PlayerUnitEndToEndTests.LaunchPlayableUnitsCorruptUnitHuman` |
| build・AC10 | `OneStarMaker.Tests.Editor.Build.PlayerKindEndToEndTests.BuildPlayable`<br>`OneStarMaker.Tests.Editor.Build.PlayerKindEndToEndTests.LaunchPlayable`<br>`OneStarMaker.Tests.Editor.Build.PlayerKindEndToEndTests.BuildSmoke`<br>`OneStarMaker.Tests.Editor.Build.PlayerKindEndToEndTests.LaunchSmoke` |

base では遊べる Player も単位起動を拒否し、単位用の照合と配線の出力は無く、Player の配線は常に無効だった。AC3 は Editor の対照を含む。M1 は AC1 の smoke、M3 は AC2 の別 contentSet、M6 は両方に同じ不正値を置く schema・target、M4・M5 は AC4 の各行で調べる。M2 は AC8 を patch 版で再 build・再 publish して調べる。照合関数の単体テストだけでは呼び出しの迂回を検出できない。

### B で確認した範囲

- Unity 6000.6.9f1 の Editor 再コンパイルは completed、エラー 0。新規テスト型のロードを確認し、Editor を終了した。
- contract-audit はエラー・警告 0、docs-audit はエラー 0、他文書の警告 6。Harness 等の offline 10 suite と SceneKernel 以外の .NET 5 suite（118 件）は成功。SceneKernel は記録時点で実行中。固定 head の offline-checks は PR の CI を参照する。
- driver の構文と模擬入力で通常・M2 の呼び出し順、準備失敗・識別子不一致・接頭辞重複の停止を確認。製品の合否は未判定。
- レビュー修正後は driver の構文、寿命の算出、AC11 の変更集合と定数 3 件を照合した。AC6・AC9 の模擬実行では、正常終了、ready 欠落、runner の例外の計 6 件で `stop` を確認した。contract-audit はエラー・警告 0、docs-audit はエラー 0、他文書の警告 6。
- 動作確認は §5 により対象なし。Unity テスト、build、publish、Player 起動・実操作、M1〜M6 の実行、判定と証拠作成は未実施。
- レビュー修正後の関連 offline 7 suite は 161 件成功、失敗 0。Scenario、ScenarioDriver、ScenarioUnity、UnityTestRunner、WatchUnityRun、UnityRunSlot と LAN server を実行した。
- 後続の実行前に、検証用の短い checkout、Scenario から呼ぶ runner の Unity 既定探索先と実際の設置先、Workflow の task と証拠保存経路を確認する。B の環境では探索先が一致せず、store は `store-not-migrated`。環境設定の変更・移行はしていない。

判定時は `tools/s45a-player-units.ps1` の冒頭を参照。新しい RunId ごとに `TestResults/s45a/<RunId>/` の record、case ごとの準備・前後一覧・両 log・server 記録、既存の s41 の記録を使う。AC6・9 は操作担当が started.json の PID と Title を確認し、click を置いて直ちに「スタート」を 1 回押す。実時刻と画像を別に保存し、observed.json と §5 の閉窓条件を確認して close を置く。M2 は別 run で `-XRoot` とその checkout 内の ignore 済み相対 path `-M2Patch` を指定する。

## 7. Phase C

- 発見 C: 完了。Codex（GPT-6、OpenAI）の別セッションが固定 implementation head、凍結版と完全差分を確認した。阻害指摘 0 件。Publish 起動前の異常で設定の予約が残り得る運用上の所見は、既存の checkout 復旧手順で扱う。
- 判定 C: 正式判定は未完了。owner の指示で凍結条件のままローカル検証を実施した。同じ実装 SHA で、判断担当と実行担当を分離した。通常の Windows ユーザーセッションで Workflow と Artifact Storage は `store-not-migrated` のため、正規の保存・取得は初期設定を要する。
- 限定 EditMode は自然終了し、183 件成功、失敗・skip・Inconclusive は 0 件。AC1〜AC4 と AC11 の条件を照合した。M1・M3〜M6 は完全な XML で、凍結したテスト行の失敗を確認した。照合 script は凍結した合成 35 件に一致した。
- 通常版の AC5・AC7〜AC10 は実機の項目が一致した。AC6 の初回は画面取得の不成立でクリック待ち期限切れ。原本は保全した。同じ Player と publish 済みの単位を全ファイルのハッシュで照合して別 run へコピーし、新しい cache と server で AC6 の操作だけを取得し直した。InGame まで進み、InGameScene と Season_Spring の二つの HTTP 取得・検証・登録を照合した。AC9 は破損応答 524,280 byte の配信と integrity 拒否、登録 0 件、対象単位の未導入を照合した。操作時刻と生ログは原本に保存し、画面は操作の記録に残した。
- M2 は検出用 Player を別 run で再ビルド・再 publish した。正しい入力と同じ保護値の上書きで、検出用 Player が指定した単位を登録し、Title へ進んだ。通常版とは異なる GameAssembly と索引、新しい publish の自然終了を確認した。
- 取得の制約: 通常版と M2 の BuildPlayable は XML 完成の後に既知の native 終了 stall が起き、対象 Unity の所有を照合して停止した。二つの停止記録をそれぞれ保全した。実際の Player の観測は暫定の結果として保持する。BuildPlayable の取得は自然終了の合格に読み替えない。
- 全回帰ゲート: 通過（固定 implementation head `301b753caf18c35c60e7cc6d5ffa9a9713038da3`）。Unity 6000.6.9f1 を指定し、`pwsh tools/run-tests.ps1 -WithGraphics` を空 filter で 1 回実行した。検証側の別担当が起動と終了を監視した。step は `status=passed`、`exitCode=0`。XML root は `Passed`、total 5944・passed 5880・failed 0・skipped 64・Inconclusive 0。runner 所要 2982.2 秒、既知の失敗の受容 0 件。Unity・runner ともに自然終了。

## 8. Phase C'

- 独立レビュー: 完了（検証前の静的レビュー）。Codex（GPT-6、OpenAI）の新規セッションが、凍結入力・実装の完全差分・T0/T1 結果を持つ盲検原本をハッシュ照合して確認した。発見 C・外部レビューの所見や可変 HANDOFF・PR は入力から除外した。阻害指摘 0 件。両者の所見は記録後に突き合わせた。同系列のため共通の盲点があり得る。正式な Evidence 保存・取得確認は未完了。
- 証拠の監査: ローカル相当で独立確認を完了。Codex（GPT-6、OpenAI）の新規セッションが固定された盲検入力と生の証拠を照合した。AC1〜AC11 の挙動と M1〜M6 の検出を確認した。通常版 AC6 の期限切れと補足 run、両方の BuildPlayable の強制終了は原記録に残した。照合 script だけでは時系列と来歴の一部を確定できないため、実データの照合で補った。未解決の製品上の指摘と必須証拠の欠落は無い。正式な Storage の保存・取得は未実施。

## 付録 A: S4-5 の入力のうち、Windows の Player で確かめられる物

親 program の S4-5 の行と「移送した入力」、U11 のうち Player に関わる項を、確かめるのに要る物で分けた。行は親 program の §8 と「移送した入力」の項を指す。Phase D で親 program の S4-5 の行へ移す。

Windows の Player（同じ PC）だけで確かめられる物:

| 項 | 何を確かめるか | 触る code | この slice との関係 |
|---|---|---|---|
| 単位に分けた revision の起動 | Player が単位の key を受け、bootstrap の組を検証して登録する | `ContentUnitStartup.Decide`、`PlayerContentConfiguration`、initializer | **この slice** |
| Player の中の要求の時点の取得 | IL2CPP の process で取得・検証・登録が動き、壊れた単位を拒む | `BootstrapSourcePolicy`、配線の条件 | **この slice** |
| Player の起動の後の先読み | 初回 Scene の後に残りの単位を cache へ取る | initializer の遊べる Player の初回 Scene の経路（今は先読みを呼ばない） | 次。この slice の経路の上に 1 か所足す |
| 取得の失敗の形と待ちの上限 | 取得元が欠けた・切れた時に game が何を見せ、いつ諦めるか | `ContentUnitSupply`、SceneDirector の失敗の経路 | 次。AC9 は「登録しない」までで止めている |
| Player の native の hash | bcrypt の経路が Windows の IL2CPP で動くか | `ContentSha256`（今は Windows の Editor だけ） | 独立。いつでも進められる |
| cache の根の持ち主と回収 | Player が自分の保持を宣言し、回収の時点を持つ。途中で終わった時の staging | `ContentRetentionHost`（今は Editor だけが根を書く） | この slice の後。設計の判断を含む |
| 遊べる Player で単位の base に上書き | 単位の起動の上に上書きの層を重ねる | `PlayerOverlayLaunch`、`Decide` の上書きの組 | S5-b の登録を使う後続 |
| Editor の menu から単位で Player を起動する口 | 入口が key を渡し、`player-compat.json` で互換を止める | S5-b の host の継ぎ目 | S5-b の登録を使う後続 |
| 上書きの script の型、描画・variant・material の複製 | Player で、複数の単位に重複する asset と上書きの型がどう現れるか | 観測だけ（code は変えない見込み） | 単位の起動が通った後に測れる |
| 設定の渡し方（環境変数に頼らない形） | 専用の設定 file か asset で Player に単位の設定を渡す | 設定の層（U11 の (as) は Editor の Play の同じ問い） | 設計は Windows でできる。端末の制約を入力にする |
| target の固定を解く仕組み | 3 つの定数を 1 つの出所にし、食い違う target を拒む | `BuildContentCoordinator`、`ContentCacheDamage`、initializer | S4-5 の後続。所有の判断を本件に含めない |

別の PC が要る物: 別の PC の HTTP の取得元から Player が取る事（`tools/s43b2-lan-cross-machine.ps1` の形に Player を足す）。

Android・iOS の端末か toolchain が要る物:

| 項 | Windows で決まらない理由 |
|---|---|
| cache の置き場と lock・lease の手段 | store は NTFS と kernel32 を前提にし、lock は Windows の `FileShare.None` の意味に頼る |
| baked の設定の読み方 | Android では `StreamingAssets` が APK の中にあり、file の path で読めない |
| 設定の渡し方 | 端末には環境変数も command line も無い |
| 端末への転送と install | 手段そのものが端末に固有 |
| ARM64 の IL2CPP の build | SDK・NDK・Xcode が要る（content の build だけなら端末は要らず、module が要る） |
| 端末からの HTTP | cleartext の制限と ATS |
| 大文字小文字を区別する file system（U11 の (bj)） | NTFS では現れない |
| 描画（graphics API、shader の variant） | 端末の GPU と driver で決まる |
| app の寿命（suspend、取得の途中の kill）と容量の予算 | OS が決める |
