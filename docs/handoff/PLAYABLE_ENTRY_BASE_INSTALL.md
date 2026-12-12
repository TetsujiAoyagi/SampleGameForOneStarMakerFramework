# S4-3d-2 遊べる Player の入口の欠陥 2 件と base の代わりの install（HANDOFF、Phase A revision 3、凍結済み）

## 0. メタデータ

- type: `slice`
- status: `D`（判定 C は `5d2cff2f` で GO（§7 の「判定 C（判断担当、取り直し）」）。全回帰ゲートは `5d2cff2f` で通過（§7 の「全回帰ゲート」）。owner がマージを決めた。Phase D の保存・引渡し確認と harvest は済み（§9）。本書は次の commit で削除する）
- branch: `claude/s4-3d-2-playable-entry-install`
- implementation base commit: `1005965f`（`develop`、PR #272 の merge）
- implementation head commit: `5d2cff2f`
- A3 凍結記録（承認者・日付・対象 revision・承認の根拠。凍結前は `未凍結`）: owner（root）、2026-12-12、revision 1。根拠: 外部計画レビュー 2 巡目（PR #273、対象 `3a41858b`）の「A3 凍結可、新しい阻害なし」の後に、owner が chat で凍結を指示した（「そのあと凍結しよか」）。revision 1 の凍結版は `a4cfbeff`。revision 2: owner（root）、2026-12-12。Phase B の差し戻し（§6）に対し、`tools/Harness/tests/ScenarioDriver.Tests.ps1` を §3 に加える（AC9 の範囲がこの file だけ広がる）案を owner が chat で承認した（「推奨でええす」）。revision 2 の変更は §2.5 の D-7、§3 の 1 行、§5 の機械検査だけで、他の条件は revision 1 のまま。凍結版は `689bb904`。revision 3: owner（root）、2026-12-12。判定 C の実行の後に、owner が chat で全回帰ゲートを `-WithGraphics` 付きに凍結し直すよう指示した（付けない全回帰は 2026-12-10〜11 の 3 回とも Unity の終了コード 2 が付き、自然終了の条件を満たせないため）。変更は §5 の「全回帰ゲートの実行条件」の 1 行だけで、判定 C の入力ではない。owner の判断（「凍結を覆したというだけでやり直しは不可」）により、この変更を理由に取得済みの判定 C の証拠や前の工程を取り直さない。凍結版はこの変更を含む commit で、SHA は tree の外（起動指示と PR の状態ブロック）で渡す。
- risk: `normal`（上位の program の行のとおり。公開 API・asmdef・Framework・`SceneState` を変えない。並行処理は D-3 の形で新しく持ち込まない）
- owner: root（依頼者）
- created: 2026-12-12
- expires: 2027-01-31（上位の program [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md) と同じ。期限時は owner が更新・廃止を判断する）
- harvest to: [35 章](../../unity/Assets/Docs/Architecture/35-declared-play-path.md)「遊べる Player に上書きを重ねて起動する」、repo の README の「試す」6、上位の program の S4-3d-2 の行と後続の入力
- Phase A snapshot の取得案内・状態: 不要（機械向けの期待値・照合 script を持たない。§5 の照合の方式）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 判定 C の evidence bundle 1（head `8212a9e4` の run）と bundle 2（`5d2cff2f` の取り直し）は どちらも ローカル固定済み（未昇格）。取得案内は git 管理外の取得案内の置き場の `s4-3d-2/s43d2-judge-run-evidence-guide.md` と `s4-3d-2/s43d2-judge-run2-evidence-guide.md`（実行担当の worktree に置いた。進行役が main checkout へ写す）
- C' blind bundle の取得案内・状態: 不要（`risk: normal` で独立レビューと証拠の監査を省く。§5）
- 引継ぎ票:
  - 次の Phase・役割: Phase D（owner のマージ判断と、保存・引渡しと後始末）。判定 C は GO、全回帰ゲートは `5d2cff2f` で通過。外部実装レビューは頼んでいない。
  - 読む範囲: §0、§7（判定 C と全回帰ゲート）。
  - implementation base / head: 上の欄が正（最終の head は `5d2cff2f`）。
  - evidence bundle: 判定 C の bundle 1・2 と全回帰ゲートの Evidence（task `s4-3d-2-jc`、取得案内は owner の手元の置き場）。
  - 必要な権限: マージと Phase D の後始末は owner の判断。
  - 引き渡さないもの: なし（`risk: normal` で C' を省く）。

## 1. 目的と対象外

- 目的: 遊べる Player の入口を選ぶだけで、その Player と同じ build の base が手元に install されていなくても、入口がその Player に付いて来た transport から base を検証して install してから起動する。そのとき入口と起動の観測は、別の Player の記録や、Player の終了を確かめる前の log の写しから、誤った結論を出さない。
- 利用者: 遊べる Player を自分で build するか、別の checkout・CI から `artifacts/playable/players/<identity>/` と `artifacts/playable/transport/<identity>/` を受け取って、手元の編集を Player で確かめる開発者（S4-2 の UC2 の利用者）。
- 対象外:
  - 取得元（手元の publish 済みの directory・LAN・HTTP）からの取得と pin。Player の base は Player と同じ build の revision だけで、Player に付いて来た transport から入れる（S4-3d の D-11。Player の入口は pin を読まない）。
  - Player の build そのものの自動化（Player が無い・compat が無い時は今どおり build の案内を出して止める）。
  - cache の保持・掃除・予算の方針（S4-3c-2〜S4-3c-5 の物を使うだけ）。
  - Editor の Play の入口と `ContentAcquireLauncher`（触らない）。
  - 「S4-2 から移送した入力」の「行き先を決めていない入力」の (3)〜(5)（`SaveRestoredSettings` の全体の保存、AC12 の patch の入力の遮り、Editor の入口の未保存の確認の経路の通し直し）。
  - 2 台の PC・実の LAN（S4-3b-2）、受け入れ版と改行（S4-3b-3）、Player の入口を Framework へ移すこと（S5-d）。
- 現況（base `1005965f`、code を読んで確かめた）:
  - 入口 `PlayerOverlayLaunch.Run`（`unity/Assets/SampleGame/DependOnAll/Editor/Build/PlayerOverlayLaunch.cs`、350 行）の順は、Player を決める → base を決める（`PlayEntryCandidates.ResolvePlayerBase`）→ 未保存の物の確認と保存 → `player-compat.json` を読んで手元の指紋と比べる → 上書きの段 → digest の取り直し → 起動 → 観測の開始。
  - base が無ければ `BaseNotInstalled` で止まり、`detail` は「`<transport の directory>` を Content Delivery の窓で install せよ」。利用者は Delivery の窓に source の root・digest・revision を手で入れて install する（README の「試す」6 の「Player ごとに 1 回」）。
  - 欠陥 (1): 入口は compat の `identity` を選んだ Player の identity と比べない。`PlayerCompatibility.FromJson` は schema の版と記録の digest の自己照合だけを見るので、手元の設定と同じ別の Player の compat を写した folder は通る（PR #212 の owner の review、2026-11-25）。
  - 欠陥 (2): `PlayerOverlayStartupObserver.ObserveOnce` は `ReadLog` で Player の log を読んでから `IsAlive` で process の終了を確かめる。その間に Player が初回 Scene の行を書いて終わると、古い写し（初回 Scene の行が無い）と「終わった」の組で `Failed` に決まる。`ReadLog` は `IOException` を空の文字列にするので、読めなかった log が「初回 Scene の行が無い log」として同じ道を通る。
  - Player の base の transport は、Player の build が `artifacts/playable/transport/<identity>/` に置き、その `transport.json` の SHA-256 を Player の `build-receipt.json` の `transportManifestSha256` に書く（`PlayablePlayerLocator` が読み、`PlayablePlayerChoice.TransportManifestSha256`）。
  - Framework の `ContentInstaller.InstallAsync`（Runtime）は、期待 digest と照合して検証してから install し、同じ revision の有効な install は再利用（`AlreadyInstalled`）、壊れた install は要求の取得なら修理（`Repaired`）、それ以外の食い違いは失敗にする。lock と lease は installer が持つ。
- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの（誰がいつ） | 目的からの正当化 |
|---|---|---|---|
| UC1 遊べる Player を手元の編集つきで起動する | menu `Tools/OSM/Content/Play Playable Player With Local Edits` を選ぶ（実行時の操作）。未保存の物があれば保存の確認に答える（実行時の操作。既存）。install が長ければ取り消してよい（実行時の操作。任意） | Player（最新の 1 つ。自動導出、既存）。base の revision と期待 digest（Player の receipt から自動導出、既存）。transport の場所（`transport/<identity>`。自動導出）。install するか（base が解決できない時。自動導出、**新規**）。cache root と disk の予算（Delivery の窓の設定。既定値、既存） | menu を選ぶのは起動の意思で、除けない。保存の確認は上書きを disk から作るために要る（S4-2）。取消は長い install を止める手段で、選ばなくても進む。**base の install のための手入力（Delivery の窓の source の root・digest・revision）は無くなる**（目的の「選ぶだけで」） |
| UC2 Player を受け取る | `players/<identity>/` と `transport/<identity>/` を自分の checkout の `artifacts/playable/` に写す（開発時の操作。既存、CI の取得の代わり） | なし | 受け取りの経路は S4-2 のまま。このスライスは変えない |

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 遊べる Player の入口が、選んだ Player と食い違う compat で止まり、起動の観測を process の終了を確かめた後の log で決め、Player 自身の base が無い時に Player に付いて来た transport から検証して install してから起動できて、S4-2 の driver を走らせ直しても遊べる Player の入口が退行しないと言えるか。

### 2.1 進める最低条件

**不変条件（起きてはいけないこと）**

- **I1 別の Player の記録で照合を通さない。** 入口は、compat の `identity` が選んだ Player の identity と ordinal で一致しない時、保存・指紋の照合・install・上書き・起動のどれにも進まない。compat は入口の 1 回で 1 回だけ読み、identity の照合と指紋の照合に同じ record を使う（保存の確認の間の差し替えで、identity を見ていない record が指紋の照合に入らない。A2 の F8）。
  - 崩しうる既存の経路: `PlayerOverlayLaunch.Run` の compat の読み（`ReadPlayerCompatibility(player.Directory)`）の後に `PlayerCompatibility.Compare` が file の一覧だけを比べる経路。`FromJson` の自己照合（記録の digest と記録の file の一覧の一致）は、別の Player の compat でも通る。`PlayablePlayerLocator.Choose` は receipt の identity と folder の名前を比べるが、compat は見ない。
  - 探索した境界: 入口が compat を読む全ての箇所（`PlayerOverlayLaunch` だけ。`PlayerCompatibility` の呼び手を検索した）。未確認: なし。
- **I2 終了を確かめる前の写しで起動の結果を決めない。** 起動の観測は、process の終了を確かめた後に読んだ log で `Observed`・`Failed` を決める。読めなかった log（`IOException`・`UnauthorizedAccessException`）を「初回 Scene の行が無い log」として扱わない（読めない間は決めず、制限を超えたら `TimedOut`）。process の生存は 3 値（生きている / 終わった / 不明）で読む。「終わった」は、process が終わっていること、pid の process が無いこと、または pid の process の開始時刻が記録と違うことを確かめた時だけで、記録に開始時刻が無い時と、process の情報を取れない時（`Win32Exception`・`InvalidOperationException` 等）は「不明」とする（A2 の F5、外部計画レビュー 1 巡目の P2-b）。「不明」の間は、終了を根拠にした `Failed` を決めない。初回 Scene の行があって上書きの登録の行が無い時の `Failed` は、終了と無関係な明示の失敗の証拠なので、生存の値に依らず残す（優先は「初回 Scene の行の有無」→「生存」の順）。log の不在と読めないことは事前の `File.Exists` で決めず、実際に開いて区別し、どちらも「読めない」（決めない）として扱う（外部計画レビュー 1 巡目の P2-a。`File.Exists` は権限の不足でも偽を返す）。
  - 崩しうる既存の経路: `ObserveOnce` の `ReadLog` → `IsAlive` の順。`ReadLog` の `catch (IOException) { return string.Empty; }` と、catch しない `UnauthorizedAccessException`（`Pump` の catch が pump を外し、記録が `Pending` のまま残る）。`IsAlive` が開始時刻の空（入口が `StartTime` の Win32Exception で空を書く）と、process の情報の取得の失敗（`Win32Exception`・`InvalidOperationException`）を「生きていない」と返すこと。`ReadLog` の先頭の `File.Exists`（権限の不足でも偽を返し、空の文字列にする）。Editor の起動と domain reload の後の読み直し（static constructor → `Begin` → `Pump` → `ObserveOnce`）も同じ口を通る。判定の test の待ちの loop（`PlayerOverlayEndToEndTests` が `ObserveOnce` を呼ぶ）も同じ口を通る。
  - 探索した境界: `PlayerOverlayStartupObserver` の全体と、`ObserveOnce`・`Step`・`ReadLog` の呼び手。未確認: Unity の Player が `-logFile` を閉じる時点と process の終了の前後（観測しない。順を変えれば前後に依らない）。
- **I3 検証していない base・別の revision の base で起動しない。** 入口が Player に渡す installed の pair は、install の後でも `ResolvePlayerBase`（Player の identity と receipt の digest に合う install だけを `Validate` で検証して返す）の結果だけから作る。install に渡す期待 digest は Player の receipt の `transportManifestSha256` で、transport の file から計算し直さない。install の失敗・取消・transport の欠けでは process を作らず、base だけの起動や別の revision へ縮退しない。
  - 崩しうる既存の経路: install の結果（`ContentInstallResult.RevisionRoot`）をそのまま環境に置く経路（`Validate` を通らない）。期待 digest を `transport.json` から計算する経路（書き換えられた transport を自分で正にする）。`ResolvePlayerBase` が返す「同じ revision で digest が違う」install を install で上書きしようとする経路（installer が食い違いとして拒む）。
  - 探索した境界: `PlayerOverlayLaunch.Run` の base の段、`PlayEntryCandidates.ResolvePlayerBase`、`ContentInstaller.InstallAsync` の公開の結果（再利用・修理・食い違いの扱いは installer の既存の契約で、このスライスは変えない）。未確認: なし。
- **I4 入口が書き換えるのは、Player 自身の revision の install と上書きの artifacts と入口の記録だけ。** 入口は transport・Player の出力・source・既存の上書きの directory・Delivery の ledger・Editor の process の環境を書き換えない。install は Framework の installer を通し、cache の中の他の revision への影響は installer の既存の容量の確保（予算を超える分の追い出し）だけにする。
  - 崩しうる既存の経路: 入口の保存（`SaveAssets`。既存、利用者の確認の後）。installer の容量の確保（既存の cache の方針。Delivery の窓の install と同じ）。
  - 探索した境界: 入口が呼ぶ port の全て（`PlayerOverlayLaunch.ProductPorts`）と、新しく足す install の port。未確認: なし。
- **I5 Player の入口は pin を読まず、Editor の Play の入口の状態を変えない。** install の入力は Player の receipt・transport の場所・Delivery の窓の cache の設定だけで、pin の file・選んだ base の記録・`ContentAcquireLauncher` を読まない・呼ばない。読んでよい他の状態は、同じ Editor の中で main thread の上で await する install（Delivery の窓の操作、検証 Play の列）が走っているかどうかの印だけ（D-9）。
  - 崩しうる既存の経路: `ResolvePlayerBase` は pin を読まない（S4-3d の D-11）。新しい install の port が `PlayEntryCandidates` の pin つきの口や launcher を呼ぶ経路。
  - 探索した境界: 新しい port の依存（§3）。未確認: なし。

**成立条件（起きなければならないこと）**

- **E1 選ぶだけで起動する。** base が install されていない状態（cache に Player の revision が無い）で入口を 1 回選ぶと、入口が Player の transport から base を install し、上書きなし（content の編集なし）で Player を起動し、`startup` が `Observed` になる。
- **E2 食い違う compat を名指しで止める。** compat の `identity` だけが違う時、入口は専用の `outcome` で止まり、`detail` に両方の identity と build し直す案内を出す。
- **E3 終了の直前に書いた行で決める。** Player が初回 Scene の行を書いた直後に終わっても、観測は `Observed` に決まる。
- **E4 S4-2 の driver で退行しない。** S4-2 の driver（`tools/s42-player-overlay.ps1`）を GO 候補 head で走らせ直し、§2.2 の R の表のとおり S4-2 の受け入れ条件の機械で読める項目を満たす。

### 2.2 受け入れ条件

時点の定義: 「入口の 1 回」は `PlayerOverlayLaunch.Run` の呼び出しの始まりから戻りまで。install はその中の同期の区間で終わる（D-3）。

| AC | 内容 | 検証する条件 |
|---|---|---|
| AC1 | compat の `identity` だけが違う（file の一覧と digest は手元の指紋と一致する）時、入口は `outcome` が `PlayerCompatibilityMismatch`、`startup` が `NotStarted`、`detail` に Player の identity と compat の identity の両方を含み、保存の確認・保存・指紋の収集・install・上書きの port・process の起動の port をどれも呼ばない（port の test）。`ReadPlayerCompatibility` は入口の 1 回で 1 回だけ、`ConfirmSaveScenes` より前に呼ばれる（identity が一致する正常の経路で数える）。合格例: compat の identity が `20261201T000000Z-a`、Player が `20261202T000000Z-b` → 上の結果。不合格例: 指紋の照合が通ったので `Launched`。不合格例: `PlayerInputDiffers`・`NoPlayablePlayer` で止まる（理由を他の outcome に混ぜない）。 | I1、E2 |
| AC2 | 観測の 1 回は process の終了を確かめてから log を読む: 「終了の確認の後に読めば初回 Scene の行がある、前に読めば無い」fake で `Observed`。log が読めない（`ReadLog` が `IOException` を受ける）時は、process が終わっていても制限の内では `Pending` のままで記録を書き換えず、制限を超えたら `TimedOut`（理由に log を読めないこと）。`ReadLog` は他が共有なしで開いている file に対して null を返す（実 file の test）。記録の開始時刻が空で log に初回 Scene の行が無い時は `Failed` にせず `Pending`（制限で `TimedOut`）。有効な開始時刻を持つ記録で process の照会が `Win32Exception` を投げると、生存の確認は「不明」を返す（照会の口の fake）。開く口が `UnauthorizedAccessException` を投げると、disk に file が無い path でも `ReadLog` は null を返す（事前の `File.Exists` で空にしない）。「不明」で初回 Scene の行があり上書きの登録の行が無い時は `Failed`（明示の失敗の証拠は残る）。これらは全て `ObserveOnce` の port つきの overload を一時 file の記録で呼んで確かめる。不合格例: 読めない log と終了の組で `Failed`。 | I2、E3 |
| AC3 | base が解決できない時（`ResolvePlayerBase` の `Install` が null）、入口は指紋の照合を通った後に、Player の install の port を 1 回だけ呼び、その後 `ResolvePlayerBase` をもう 1 回呼んで、その結果の pair で起動する。`attempt.baseInstall` に install の結果の種類（`Installed` / `AlreadyInstalled`）を書く。base が最初から解決できる時は install の port を呼ばず、`baseInstall` は空。指紋が違う時（`PlayerInputDiffers`）と compat の identity が違う時は install の port を呼ばない（port の test）。 | E1、I3、I4 |
| AC4 | install の port が失敗を返すと `outcome` が `BaseInstallFailed`（`detail` に installer の理由）、取消を返すと `Cancelled`、transport が無い（port が `TransportMissing`）と `BaseNotInstalled`（`detail` に transport の path と、Player と一緒に transport を写すか build し直す案内。「Delivery の窓」を含まない）、取消の前に成功していた取消は `Cancelled` で `baseInstall` に種類、同じ Editor の中の main thread の install が走っている時（D-9）は install の port を呼ばずに `BaseInstallFailed` で、どれも process の起動の port を呼ばない。install の後も解決できなければ `BaseInvalid`（`detail` に 2 回目の解決の理由）で止まり、install の port を 2 回目は呼ばない。install の結果の `RevisionRoot` と 2 回目の解決の `RevisionRoot` が違う fake では、環境の `content:installedRevisionPath` は 2 回目の解決の値（port の test）。 | I3 |
| AC5 | Player の install の要求は、期待 digest が Player の receipt の `transportManifestSha256`、revision が Player の identity、content set が宣言（`spring-full`）の名前、target が `VerifyPlayLauncher.Target`、Unity の version が引数の値、root の schema の版が `VerifyPlayLauncher.RootSchemaVersion`、予算が Delivery の窓の設定の `budget`、`Intent` が要求（Demand。修理の条件）、`ProtectedRevisions` が空、取得元が `artifacts/playable/transport/<identity>/` の手元の directory で、transport の file を読まずに作る（要求を作る関数の test。transport の directory が無くても同じ要求になる）。実 installer の test: 合成の transport と、その `transport.json` の SHA-256 を receipt の digest にした Player で install すると、その revision が cache に入り `ResolvePlayerBase` が解決する。receipt の digest が transport と違う時は install が失敗し、cache にその revision が無い。transport が無い時は `TransportMissing` で cache の root を作らない。製品の install の口を main thread（同期 context の上）から呼ぶ: 同期 context がある thread で呼ばれたら faulted の Task を同期で返す fake の取得元で `Installed` になる（`Task.Run` が無ければ例外が同期で伝わり即座に赤。A2 の F2）。 | I3、I4、I5、E1 |
| AC6 | install の待ちの取消: 待ちの間に取消の問い合わせが真を返すと、install に渡した token が取り消され、install の終わりを待ってから `Cancelled` を返す（install が token の取消で終わる fake。待ちは token への反応だけで、時間の待ちを test に置かない。取消が伝わらない誤りで止まり続けないよう、fake の取消の問い合わせは 1,000 回を超えて呼ばれたら AssertionException を投げて赤にする）。取消の後に install が成功で終わる fake では `Cancelled` と結果の種類を返す。進捗の表示の fake が投げても、token が取り消され、install の終わりを待ち、表示を消す口が呼ばれてから例外が `Failed` に写る。 | I3 |
| AC7 | 実機（driver の新しい `Y01_EntryInstallsBase`）: X の Player と transport を Y へ写した直後（Y の run の cache に Player の revision が無い）に、編集の無い Y で製品の port の入口を 1 回実行 → `outcome` が `LaunchedWithoutOverlay`、`baseInstall` が `Installed`、`startup` が `Observed`、Player の log に `Content directory registered:` の行（`from=installed`、identity が Player の identity）、窓を閉じて exit 0。入口の前の cache に Player の revision が無く、後に有り、その install の manifest の SHA-256 が、test が transport の `transport.json` の bytes から計算した値と一致する（期待値を製品の値から作らない）。入口の前後で `players/<identity>/`（`OneStarMakerLocal/` を除く）と `transport/<identity>/` の file の一覧と hash が変わらない。続く `Y03_EntryWithoutEdits` では `baseInstall` が空（2 回目は install しない）。 | E1、I3、I4 |
| AC8 | S4-2 の退行: §2.2 の R の表。 | E4 |
| AC10 | D-9 の数え手の寿命（製品の口）: 終わっていない Task（`TaskCompletionSource`）を渡すと数は 1 で、その Task に紐づく token を取り消しても（窓を閉じた時の `Cancel` に当たる）Task が終わるまで 1 のまま。その間、数え手を読む製品の印の port を使った入口は install の port を呼ばずに `BaseInstallFailed`。Task を終わらせた後は 0（継続は同期で走らせ、待ちは Task への反応だけ）。2 つの操作を重ねると、片方が終わっても 1 で、両方が終わって 0。失敗・取消で終わった Task でも 1 回だけ減る。構造: `ContentDeliveryWindow` の `OnDisable` は数え手を呼ばず、`Prepare`・`ReceivePublished`・`VerifyPlaySequence.RunAsync` は本体を数え手に渡す（AC9 の検索）。 | I5、I3 |
| AC9 | 構造: このスライスの差分は §3 の責務マップの file だけを変える。`OneStarMaker` の下・asmdef・`Packages/`・`ProjectSettings/` を変えない。新しい install の port の実装は `PlayEntryCandidates` の pin つきの口・`ContentPinFile`・`ContentBaseSelection`・`ContentAcquireLauncher` を参照しない。`PlayerOverlayStartupObserver.ObserveOnce()`（引数なし）の本体は `ReadLog`・`IsAlive` を直接呼ばず、port つきの overload へ渡すだけ。`ContentDeliveryWindow` の `OnDisable` は `MainThreadInstallTracker` を呼ばず、`Prepare`・`ReceivePublished`・`VerifyPlaySequence.RunAsync` は本体の Task を `MainThreadInstallTracker` に渡す（`git diff --stat` と検索）。 | I5、I4 |

**R の表（AC8。S4-2 の driver の再実行で見る項目）**

正本は S4-2 の HANDOFF の §2.2（`git show 7460ff44~1:docs/handoff/PLAYER_CONTENT_OVERLAY.md`。harvest の前の最後の版で、変わらない）。各 case の record・log・`last-attempt.json` で、下の S4-2 の AC の文言を、次の除外と置き換えのとおりに当てる。

- **除外（このスライスの判定に使わない）:** 画像で判定する項目（AC1 の 2 つの token、AC12 の token）と、判定の実行担当が「スタート」を押して見る項目（AC1 の `OnStabledImpl HomeScene`）。理由: このスライスは Player・Runtime・上書きの build と登録の経路を変えず、入口の順と base の段と観測だけを変える。上書きが Player に登録されたことは AC1・AC12 の残りの機械の項目（`RegisteredLogMarker` の行、上書きの root、`Bootstrap ... source=content`）で読める。
- **置き換え:** S4-2 の AC8 (d)（install の前の入口は `BaseNotInstalled`）は、このスライスの AC7 に置き換える（入口が install するので、S4-2 の期待はこのスライスの成立条件と矛盾する）。S4-2 の AC10 は、AC1 と AC8 (a) の case だけで測る（AC8 (d) の case は AC7 の前後の比較に置き換えた）。
- 初期状態の読み: S4-2 の AC1 の初期状態の「Y で transport を install した状態」は、AC7 の case が入口で install した状態で満たす。

| driver の case | 当てる S4-2 の AC |
|---|---|
| X1、X2 | AC17 |
| X-LaunchPlayable | AC14 |
| X-BuildSmoke、X-LaunchSmoke、X3 | AC2 |
| Y01（新） | このスライスの AC7 |
| Y03 | AC8 (a)(e)、AC10、加えて AC7 の後半（`baseInstall` が空） |
| Y04 | AC1（除外を除く）、AC10、AC11 |
| Y05 | AC18 |
| Y06、Y07、Y08 | AC4 (e) |
| Y09 | AC4 (b)(c)(d) |
| Y10 | AC13 |
| Y11 | AC12（除外を除く）、AC16 |
| Y12 | AC15 |
| Y13 | AC5 |
| Y14 | AC3 |
| Y15 | AC7 |
| Y16 | AC8 (b) |
| Y17 | AC8 (c) |

S4-2 の AC4 (a) と AC9 は offline の test で、S4-2 の test の名前のまま限定 run に含める（§5）。

### 2.3 ここでは答えない問いと所有する後続

- Player の base を取得元（LAN・HTTP・手元の publish 済みの directory）から取ること、CI の Player の取得: S4-3b-2（別の PC）と、上位の program の「S4-2 から移送した入力」の S4-3 の項の CI の取得（行は無い。§10 の U11 へ）。
- install の進捗の表示（installer は進捗を返さない。今は経過の秒だけを出す）: 行は無い。Player の base の install が長いと分かった時に、installer の進捗の口と一緒に決める（U11 へ）。
- 入口が Player の build まで代わりに行うこと: 行は無い（対象外。Player の build は高コストで、明示の操作のまま）。
- install の間の他の操作との競合の網羅（同じ cache root への別の Editor の取得）: installer の lock と lease の既存の契約で扱い、このスライスは確かめない（S4-3c-5 の範囲）。
- 「S4-2 から移送した入力」の (3)〜(5): 上位の program の §10 の U11 のまま。

### 2.4 スライス分割の判断

- 契機: 独立した変更理由が混ざる（欠陥の修正 2 件と、install の機能の追加）。
- 判断: 分けない。理由: (1) 3 件とも同じ入口の 1 回の順の中の段で、触る file が重なる（`PlayerOverlayLaunch.cs` と record）。(2) 判定に要る高コスト証拠（遊べる Player の build と S4-2 の driver の再実行）は 3 件で共通で、分ければ 2 回取ることになる。(3) 上位の program は (1)(2) を先に切り出して「よい」としたが、必須にしていない。

### 2.5 担当が決めた設計（A1）

- **D-1 入口の順。** Player を決める → compat を読み identity を比べる（新） → 未保存の物の確認と保存 → 指紋を比べる → base を決める（解決できなければ install して、もう 1 回決める。新） → 上書きの段 → digest の取り直し → 起動 → 観測の開始。base の段を指紋の照合の後へ移す（今は保存の前）。理由: install は cache を書く高い段なので、Player を受け入れると決めた後に置く。compat の identity の照合は保存に依らないので先頭に置き、別の Player の記録で保存の確認すら出さない。今の順で base が無い時に保存の確認より前に止まっていた場合は、保存の確認に答えた後で install する順に変わる（保存は上書きを作るのに要るので、利用者の操作は増えない）。
- **D-2 install の範囲。** `ResolvePlayerBase` が `Install` を返さない時（未 install も検証の失敗も）に、Player 自身の transport から 1 回だけ install を試みる。再利用・修理・食い違いの判断は installer に任せる（入口に第 2 の判断を置かない）。install の後にもう 1 回 `ResolvePlayerBase` を呼び、その結果だけで起動する（I3）。transport の有無は install の port が確かめ（入口は確かめない。A2 の F9）、無ければ port は `TransportMissing` を返し、入口は `BaseNotInstalled` で止まる。2 回目の解決の後の `detail` は入口が組み立て、「Delivery の窓で install せよ」の文（`ResolvePlayerBase` の案内）を出さない（A2 の F11 (a)）。cache root と予算は Delivery の窓の設定を入口の 1 回で 1 回だけ読み、1 回目と 2 回目の解決と install に同じ値を渡す（A2 の F7）。
- **D-3 install の待ち方は、main thread の modal な待ち。** installer は thread pool で走らせ、入口（main thread）は取消のできる進捗の表示（`EditorUtility.DisplayCancelableProgressBar`。batch では表示しない）を出して終わりを待つ。取消は token に伝え、installer が終わるのを待ってから `Cancelled` を返す。理由（理想から測った）: 理想は「1 回選ぶと、その Player の検証済みの base で起動し、途中で止められ、検証していない bytes を使わない」で、入口は Play mode への移行ではなく 1 回の command である。main thread が待つ間は script の reload・Play への移行・入口の 2 回目の実行が起きないので、S4-3c が Editor の Play の入口のために持った再入・reload の直前の取消・依頼の取り直しの仕組みが要らない。採らない案: (A) async の menu と `ContentAcquireLauncher` の共用。launcher は取得元から目的の base を選ぶ操作で、Player は自分の固定の revision を自分の transport から入れるだけなので目的が違い、合流・reload の扱いを入口に持ち込む。(B) async の menu で独自に待つ。reload の間に installer が走り続ける場合の扱いを新しく決める必要があり、得る物（Editor を待たずに使えること）は Player の起動の前の 1 回の install には要らない。**待ちの寿命（A2 の F4・F10）:** 待ちの関数は `finally` で、終わっていなければ token を取り消して installer の終わりを待ち、進捗の表示を消す（`ClearProgressBar`）。installer の例外は `ContentDeliveryException` を `Failed`（理由つき）、`OperationCanceledException` を `Cancelled`、それ以外の例外も `Failed`（例外の型と message を理由に）に写す。取消を求めた後は install の結果に依らず `Cancelled` を返し（installer は公開の段を取消なしで走らせるので、取消の後に成功が返りうる）、成功していれば結果の種類も一緒に返す（入口は `baseInstall` に書き、process は作らない）。**main thread を要しないことの保証（A2 の F2）:** installer の内部の await は `ConfigureAwait(false)` を持たないので、install は `Task.Run` の中で始め（同期 context なし）、main thread の待ちは polling だけにする。撤去の条件: install が利用者の待てない長さになると分かり（実データの測定）、待ちの間も Editor を使いたい需要が出た時に、Editor の入口と同じ非同期の操作へ寄せる（U11 へ書く）。
- **D-9 同じ Editor の中の main thread の install と合流しない（A2 の F1）。** installer は同じ revision の生きた予約に上限なしで合流して待つ（`ContentInstaller.InstallCore` → `ContentCacheStore.WaitForReleaseAsync`、`bounded: false`）。予約の持ち主が main thread の同期 context の上で await する install（`ContentDeliveryWindow.Prepare`、`VerifyPlayLauncher` の列。`new ContentInstaller` の呼び手を検索して 3 か所、残りの `SampleGameUnitPlayProbe` は thread pool で走り main thread に戻らない）だと、main thread を塞ぐ D-3 の待ちとで永久に待つ。入口は install が要る時に限り、install の port を呼ぶ前に「同じ Editor の中で main thread の install が走っているか」の port を読み、走っていれば install せずに `BaseInstallFailed`（`detail` にどの操作かと、終わってから選び直す案内）で止まる。印は install の寿命に結び付ける（UI の所有権に結び付けない。外部計画レビュー 1 巡目の P1）: 新しい static の数え手 `MainThreadInstallTracker` が、main thread を要する install の操作の始まりから終わり（成功・失敗・取消の後片付けの後）までを数える。数え手は「操作の Task を受け取り、受け取った時に 1 増やし、その Task が終わった時に 1 回だけ減らす」口だけを持つ（Interlocked）。Delivery の窓の `Prepare` と `ReceivePublished` は操作の本体の Task をこの口に渡し、`OnDisable`・`Cancel`・`_cts` の差し替えでは数を変えない（窓を閉じて取り消しても、旧 installer の継続が予約を返すまで数は残る）。検証 Play の列（`VerifyPlaySequence.RunAsync`）も本体を同じ口に渡す（今の `_running` は既に finally で下ろすので寿命は同じだが、入口が読む印を 1 つにする）。入口は数が 0 でない時に止まる。**Phase B への注意（外部計画レビュー 2 巡目、非阻害）:** 数え手への登録は操作の開始と一体にする（`Func<Task>` を受け、数を増やしてから本体を起動する形。同期の部分から modal UI などで再入しても、未登録の操作が残らない）。減らす口は成功・失敗・取消・同期の例外のどれでも数が漏れない。`detail` は単一の数からは個別の操作を特定できないので、「Content Delivery の窓か Verify Play の操作が終わってから選び直す」と分かる範囲で案内する（上の「どの操作か」はこの読みで満たす）。別の process（別の Editor）や thread pool の取得（`ContentAcquireLauncher`）の予約は main thread に依らずに終わるので見ない。
- **risk の再判定（外部計画レビュー 1 巡目の P1）:** `normal` のまま。足す並行の状態は、main thread の外からも減りうる 1 つの数（Interlocked）だけで、公開 API・寿命の所有・Framework を変えない。D-9 の数え手の寿命は AC10 の test で製品の口を通して確かめる。独立レビューと証拠の監査の省略も変えない（外部計画レビューが同じ観点を見ている）。
- **D-4 新しい outcome と記録の欄。** `PlayerOverlayOutcome` に `PlayerCompatibilityMismatch` と `BaseInstallFailed` を足す（末尾に足し、既存の値を並べ替えない）。`PlayerOverlayAttempt` に `baseInstall`（空 / `Installed` / `AlreadyInstalled`）を足す。install の port の結果は `Installed` / `AlreadyInstalled` / `Failed(reason)` / `Cancelled(取消の前に成功していれば種類)` / `TransportMissing` の 5 つで、`baseInstall` は install が成功した時だけ値を持つ（A2 の F9）。`Installed` は installer が新しく公開した時（修理して公開した時を含む。修理の印 `ContentInstallResult.Repaired` は Framework の internal で SampleGame から読めないので分けない）、`AlreadyInstalled` は公開の `ContentInstallResult.AlreadyInstalled` が真の時。取消は既存の `Cancelled`。理由: 判定と利用者が診断の文字列でなく値で区別できるように（S4-3c の方針と同じ）。
- **D-5 観測の順と読めない log。** 観測の 1 回は「pid と開始時刻の process が生きているか」を先に読み、その後に log を読む。`ReadLog` は事前の `File.Exists` を使わずに開き、不在（`FileNotFoundException`・`DirectoryNotFoundException`）と `IOException`・`UnauthorizedAccessException` で null を返す（開く口は test のために引数で差し替えられる）。生存の確認は、process の照会の口を引数に取る関数で 3 値を返す。`Step` は null の log からは `Observed`・`Failed` を決めない（制限を超えたら `TimedOut`、理由に「log を読めない」）。順を固定するため、`ObserveOnce` に port（記録の path、生存の確認（生きている / 終わった / 不明）、log の読み、経過時間）を取る overload を作り、製品の `ObserveOnce()` はその overload に製品の口を渡すだけにする。test はその overload を一時 file の記録と fake で呼ぶ（A2 の F3。分けた関数だけを test すると、製品の `ObserveOnce` が古い順のまま残っても緑になる）。
- **D-6 install の port の置き場。** 新しい file `PlayerBaseInstall.cs`（§3）に、要求を作る純粋な関数（policy。Unity の version・予算・cache root を引数に取る）、製品の install（`Task.Run` の installer。取得元は factory を引数に取る。I/O）、待ちの関数（取消の問い合わせと進捗の表示を引数に取る。Editor UI は注入）を置く。transport の path（`artifacts/playable/transport/<identity>`）を作る式はこの file の 1 か所にし、入口の製品の port もそれを使う（A2 の F12）。入口には `PlayerOverlayLaunchPorts.InstallBase` の port を 1 つ足し、製品の port がこの file を呼ぶ。
- **D-7 driver の case。** `Y01_EntryBeforeInstall` を `Y01_EntryInstallsBase`（AC7）に置き換え、`Y02_InstallTransport`（Delivery の口で手で install する case）を消す（入口が install するので置き換えの残骸。driver の列からも消す）。driver の列の写しを持つ offline test `tools/Harness/tests/ScenarioDriver.Tests.ps1` の fixture `$script:s42Cases` も同じに直す（revision 2）。他の case と patch は変えない。
- **D-8 文書。** `PlayerOverlayLaunch` の型の summary の comment（順と「installed cache を書き換えず」）、35 章の「遊べる Player に上書きを重ねて起動する」の順と「入口は base・installed cache…を書き換えず」の文、repo の README の「試す」6 の「Delivery の窓で install します（Player ごとに 1 回）」を、Phase B が新しい順と install に合わせて直す（契約の記述で、判定の結果に依らない）。

- 判定定義: GO は AC1〜AC10 を全て満たし、判定必須の test（§5）が XML に在って `Passed` で、誤った実装の patch の全てで名指しの test が赤になる時。それ以外は NO-GO。証拠が欠けて判断できない AC は NO-GO（証拠不足と書く）。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約:
  - 新規・編集する `.cs` の先頭に `#nullable enable`。`record` を使わない。破棄されうる `UnityEngine.Object` は `== null` / `!= null` で判定する。
  - test で `Task.Delay` / `Thread.Sleep` を使わない（AC6 の待ちは token への反応で書く）。
  - `PlayerOverlayOutcome` の既存の値を減らさず並べ替えない（記録の文字列と互換）。
  - Editor の code は `SampleGame.DependOnAll.Editor` の asmdef に置く（既存）。asmdef の参照を足さない。
- 未決事項: なし

## 3. 責務マップ

行数は base `1005965f` の `@(Get-Content).Count` の値。

| file | 責務 | 変更理由 | 所有・寿命 | 依存 | 公開面 | テスト境界 | 行数（今 → 見込み） |
|---|---|---|---|---|---|---|---|
| `unity/Assets/SampleGame/DependOnAll/Editor/Build/PlayerOverlayLaunch.cs` | 入口の 1 回の順（orchestration） | D-1 の順、compat の identity の照合、base の段の install、新しい outcome | static、状態なし | 既存 + `PlayerBaseInstall` | internal（変えない） | port の test（`PlayerOverlayLaunchTests`） | 350 → 約 400。500 未満、責務は「順」の 1 つのまま |
| `unity/Assets/SampleGame/DependOnAll/Editor/Build/PlayerBaseInstall.cs`（新） | Player 自身の base の install の要求・実行・待ち | 新規（D-2・D-3・D-6） | 1 回の install の間だけ（token と task を呼び出しの中で持つ） | Framework の `ContentInstaller`・`ContentCacheStore`・`LocalContentArtifactSource`・`ContentInstallRequest`、`VerifyPlayLauncher` の `Target`・`RootSchemaVersion`（internal にする）・`ResolveCacheRoot`、`ContentDeliveryWindow.LoadSettings`、`UnityEditor.EditorUtility` | internal | 要求の関数（policy）: 純粋で Unity なし。待ちの関数（Editor UI を注入）: fake で test。製品の install（I/O、取得元の factory を注入）: 合成の transport の実 installer で test | 0 → 約 150 |
| `unity/Assets/SampleGame/DependOnAll/Editor/Build/VerifyPlayLauncher.cs` | 検証 Play の入口（既存） | (1) `RootSchemaVersion`（今は `private const int = 2`）を `internal` にして、Player の install の要求が同じ値を使う（Player の入口が別の literal を持たない。Delivery の窓の literal `2` は対象外）。(2) D-9: `VerifyPlaySequence.RunAsync` の本体を `MainThreadInstallTracker` に渡す | 既存 | 既存 + 数え手 | internal の定数 1 つ | 既存 | 510 → 約 515 |
| `unity/Assets/SampleGame/DependOnAll/Editor/Build/ContentDeliveryWindow.cs` | Delivery の窓（既存） | D-9: `Prepare` と `ReceivePublished` の操作の本体の Task を `MainThreadInstallTracker` に渡す（`OnDisable` と `_cts` は変えない） | 既存 | 既存 + 数え手 | なし | 数え手の test（AC10）と AC9 の検索 | 約 210 → +6 |
| `unity/Assets/SampleGame/DependOnAll/Editor/Build/MainThreadInstallTracker.cs`（新） | 同じ Editor の中で main thread を要する install の操作の数（D-9） | 新規 | static の数（domain reload で 0 に戻る。reload は走っている async の継続を捨てるので、数と実際が一致する） | なし（`System.Threading` だけ） | internal | Unity なしで test（AC10） | 0 → 約 50 |
| `unity/Assets/SampleGame/DependOnAll/Editor/Build/PlayerOverlayAttemptRecord.cs` | 入口の記録の型 | outcome 2 つと `baseInstall` の欄 | 既存 | 既存 | internal | 既存の記録の test | 139 → 約 150 |
| `unity/Assets/SampleGame/DependOnAll/Editor/Build/PlayerOverlayStartupObserver.cs` | 起動の後の観測 | D-5（順と読めない log） | 既存（記録の file） | 既存 | internal | `PlayerOverlayStartupObserverTests` | 200 → 約 225 |
| `unity/Assets/SampleGame/Tests/Editor/Build/PlayerOverlayLaunchTests.cs` | 入口の port の test | AC1・AC3・AC4。既存の `Stops_ForNoPlayer_NoBase_...` を新しい順に合わせる | test | 既存 | — | — | 260 → 約 400 |
| `unity/Assets/SampleGame/Tests/Editor/Build/MainThreadInstallTrackerTests.cs`（新） | 数え手の test | AC10 | test | なし | — | — | 0 → 約 90 |
| `unity/Assets/SampleGame/Tests/Editor/Build/PlayerBaseInstallTests.cs`（新） | install の port の test | AC5・AC6 | test | `PlayEntryCandidatesTests` と同じ形の合成の transport | — | — | 0 → 約 220 |
| `unity/Assets/SampleGame/Tests/Editor/Build/PlayerOverlayStartupObserverTests.cs` | 観測の test | AC2 | test | 既存 | — | — | 83 → 約 150 |
| `unity/Assets/SampleGame/Tests/Editor/Build/PlayerOverlayEndToEndTests.cs` | S4-2 の判定の case | D-7（Y01 の置き換え、Y02 の削除） | test | 既存 | — | — | 1041 → 約 1040（既存の大きな file。判定の case の宣言的な列で、変更は 1 case の置き換えなので分割しない） |
| `tools/Harness/tests/ScenarioDriver.Tests.ps1` | driver の offline test（CI の `offline-checks.yml` が流す） | D-7 の driver の列の写し（fixture `$script:s42Cases` の Y01 の名前と Y02 の削除。revision 2） | test | 既存 | — | offline の pwsh test | 2 行の変更 |
| `tools/s42-player-overlay.ps1` | S4-2 の driver | D-7（列の Y01 の名前と Y02 の削除） | — | 既存 | — | `-DryRun` | 154 → 約 153 |
| `unity/Assets/Docs/Architecture/35-declared-play-path.md`、`README.md` | 公開の記述 | D-8 | — | — | — | `docs-audit` | 小 |
| `docs/handoff/PLAY_CONTENT_RESOLUTION_PROGRAM.md`、この HANDOFF | 計画 | A3 で行の HANDOFF 名と状態を書く | — | — | — | `docs-audit` | 小 |

`.meta`（新しい 2 file の分）は Unity が作る物を含める。配置の理由: Player の入口の部品は全て `DependOnAll/Editor/Build/` にあり（S4-2）、install の port もその入口だけが使う。Framework に置かないのは、Player の成果物の layout（`artifacts/playable/transport/<identity>`）と宣言が host の知識だから（S5-b が棚卸しする host の値に含まれる）。

## 4. 実装計画

- 順序: (1) 観測の D-5 と test（AC2）。(2) record の型（D-4）。(3) `PlayerBaseInstall`（D-2・D-3・D-6）と test（AC5・AC6）。(4) 入口の順・identity の照合・base の段（D-1）と port の test（AC1・AC3・AC4）。(5) E2E の Y01・Y02 と driver（D-7）。(6) 文書（D-8）。
- Phase B から Phase A へ差し戻す条件: §3 に無い file・依存・公開面・asmdef の参照が要る。installer の公開の結果（`AlreadyInstalled`）で `Installed` と `AlreadyInstalled` を区別できない。main thread の待ちの間に installer が main thread を要する（待ちが終わらない）。
- 対象外を維持する方法: AC9 の検索。`ContentAcquireLauncher` と pin の型を新しい file から参照しない。

## 5. テストとレビュー計画

- 単体テスト: AC1〜AC6 の test（下の表）。
- 差し戻し中の起点 `-Filter`（C が根拠付きで変更可）: `^SampleGame\.Tests\.Editor\.Build\.(PlayerOverlayLaunchTests|PlayerBaseInstallTests|MainThreadInstallTrackerTests|PlayerOverlayStartupObserverTests|PlayEntryCandidatesTests|PlayablePlayerLocatorTests|PlayerCompatibilityTests|PlayerInputFilesTests)\.`（`PlayerInputFilesTests` が無ければ、指紋の収集の test の class の名前に読み替える）。
- 判定必須テスト（GO 候補 head）:

| AC | test の完全名（`SampleGame.Tests.Editor.Build.` を省く） |
|---|---|
| AC1 | `PlayerOverlayLaunchTests.CompatibilityForAnotherIdentity_StopsBeforeSavingCollectingInstallingAndLaunching` |
| AC2 | `PlayerOverlayStartupObserverTests.ExitAfterTheLastLine_IsDecidedFromTheLogReadAfterTheExitCheck`、`PlayerOverlayStartupObserverTests.UnreadableLog_DecidesNothingUntilTheLimit_ThenTimesOut`、`PlayerOverlayStartupObserverTests.ReadLog_ReturnsNull_ForAFileOpenedWithoutSharing`、`PlayerOverlayStartupObserverTests.UnknownExit_IsNeverFailed`、`PlayerOverlayStartupObserverTests.ProcessQueryFailure_IsUnknown_NotExited`、`PlayerOverlayStartupObserverTests.ReadLog_ReturnsNull_WhenOpeningIsDenied_EvenIfTheFileDoesNotExist`、`PlayerOverlayStartupObserverTests.FirstSceneWithoutRegistration_FailsEvenWhenTheExitIsUnknown` |
| AC10 | `MainThreadInstallTrackerTests.UnfinishedOperation_StaysCounted_AfterItsTokenIsCancelled`、`MainThreadInstallTrackerTests.OverlappingOperations_CountUntilBothEnd`、`MainThreadInstallTrackerTests.FailedOrCancelledOperation_IsUncountedOnce`、`PlayerOverlayLaunchTests.TrackedUnfinishedInstall_StopsTheEntryBeforeInstalling` |
| AC3 | `PlayerOverlayLaunchTests.UnresolvedBase_InstallsOnceAfterTheInputCheck_ThenResolvesAgainAndLaunches`、`PlayerOverlayLaunchTests.ResolvedBase_DoesNotInstall`、`PlayerOverlayLaunchTests.PlayerInputDiffers_StopsBeforeInstalling` |
| AC4 | `PlayerOverlayLaunchTests.InstallFailureCancelOrMissingTransport_StopsWithoutAProcess`、`PlayerOverlayLaunchTests.StillUnresolvedAfterInstall_StopsAsBaseInvalid_WithoutASecondInstall`、`PlayerOverlayLaunchTests.LaunchUsesTheSecondResolution_NotTheInstallResult`、`PlayerOverlayLaunchTests.MainThreadInstallRunning_StopsBeforeInstalling`、`PlayerOverlayLaunchTests.CancelAfterASuccessfulInstall_StopsAsCancelled_AndRecordsTheInstall` |
| AC5 | `PlayerBaseInstallTests.Request_UsesTheReceiptDigestTheIdentityAndTheDeclaration_WithoutReadingTheTransport`、`PlayerBaseInstallTests.Install_FromTheTransportNextToThePlayer_IsResolvedAfterwards`、`PlayerBaseInstallTests.Install_WhenTheTransportDiffersFromTheReceiptDigest_FailsAndInstallsNothing`、`PlayerBaseInstallTests.MissingTransport_IsNotInstalled_WithoutCreatingTheCacheRoot`、`PlayerBaseInstallTests.Install_FromTheMainThread_DoesNotNeedTheMainThread` |
| AC6 | `PlayerBaseInstallTests.CancelDuringTheWait_CancelsTheToken_AndReportsCancelledAfterTheInstallEnds`、`PlayerBaseInstallTests.CancelAfterTheInstallSucceeded_ReportsCancelledWithTheResult`、`PlayerBaseInstallTests.ProgressThatThrows_StillCancelsWaitsAndClears` |
| AC8 の offline 分（S4-2 の AC4 (a)・AC9） | `PlayerOverlayLaunchTests` と `PlayerOverlayStartupObserverTests` と `PlayerCompatibilityTests` と `PlayablePlayerLocatorTests` と `PlayEntryCandidatesTests` の全ての test（上の起点 filter と同じ範囲） |

  限定 run の filter は上の起点 `-Filter` と同じ。表の test が XML に無い・`Passed` でない AC は証拠不足（NO-GO）。名前は B が変えてよいが、変えたら B の実装結果に対応を書き、判定 C はその対応で読む。
- 誤った実装の patch（patch の file は判定 C の担当が言明から書く。限定 filter は名指しの test の class）:

| patch | 言明（製品の code に入れる誤り 1 つ） | AC | 名指しの test |
|---|---|---|---|
| P1 | compat の identity を比べない | AC1 | `CompatibilityForAnotherIdentity_...` |
| P2 | identity の比較を指紋の収集の後へ置く | AC1 | `CompatibilityForAnotherIdentity_...` |
| P3 | 製品の `ObserveOnce()` の中で、log を読んでから終了を確かめる | AC2 | `ExitAfterTheLastLine_...` |
| P4 | `ReadLog` が `IOException` で空の文字列を返す | AC2 | `ReadLog_ReturnsNull_...`、`UnreadableLog_...` |
| P5 | base が解決できない時に install せず `BaseNotInstalled` で止まる | AC3 | `UnresolvedBase_InstallsOnce...` |
| P6 | install を指紋の照合の前に置く | AC3 | `PlayerInputDiffers_StopsBeforeInstalling` |
| P7 | install の結果の pair で起動する（2 回目の解決をしない） | AC4 | `LaunchUsesTheSecondResolution_...` |
| P8 | install の後も解決できない時にもう 1 回 install する | AC4 | `StillUnresolvedAfterInstall_...` |
| P9 | 期待 digest を transport の `transport.json` から計算する | AC5 | `Request_UsesTheReceiptDigest...`、`Install_WhenTheTransportDiffers...` |
| P10 | 待ちの間の取消を token に伝えない | AC6 | `CancelDuringTheWait_...`（fake の取消の問い合わせの回数の上限で赤。時間の Timeout に頼らない） |
| P11 | `Task.Run` を外し、main thread で `InstallAsync` を呼んで polling で待つ | AC5 | `Install_FromTheMainThread_DoesNotNeedTheMainThread` |
| P12 | D-9 の印を読まずに install へ進む | AC4 | `MainThreadInstallRunning_StopsBeforeInstalling` |
| P13 | 開始時刻の無い記録を「終わった」と読む | AC2 | `UnknownExit_IsNeverFailed` |
| P14 | process の照会の失敗を「終わった」と読む | AC2 | `ProcessQueryFailure_IsUnknown_NotExited` |
| P15 | `ReadLog` が開く前に `File.Exists` で空の文字列を返す | AC2 | `ReadLog_ReturnsNull_WhenOpeningIsDenied_...` |
| P16 | 数え手が取消の時点で数を減らす（token の取消に紐づける） | AC10 | `UnfinishedOperation_StaysCounted_...` |
| P17 | 数え手が失敗・取消で終わった Task で減らさない、または 2 回減らす | AC10 | `FailedOrCancelledOperation_IsUncountedOnce` |

- 全回帰ゲートの適用除外: なし（証拠の監査を省くので、判定 C の GO と外部実装レビューの後に最終の head で 1 回流す）。
- 全回帰ゲートの実行条件（revision 3）: `-WithGraphics` 付きで流し、Inconclusive 0 を取る（`flow.md` の「描画の条件は A3 で凍結する」の前者）。`-WithGraphics` で今の全 EditMode（約 4,000 件）が通るかは未確認で、このゲートがその 1 回目になる。既知の `Directory.Move` の access denied（`<failure><message>` に `Directory.Move`・`Access to the path`・`is denied` を含む）は `flow.md` の既知の失敗の受容の条件で受容してよい。既知の終了 stall で止めた run は `flow.md` の例外のとおり読む。
- 統合・Unity テスト: 上の限定 run（EditMode）と、S4-2 の driver（実機）。
- 操作・実行時・目視条件の検証経路:
  - 担当: 動作確認は Phase B の後の実行担当（B の session でない）。判定 C は判定の実行担当。
  - 環境・初期状態: この PC。`tools/s42-player-overlay.ps1 -RunId <id>`（検証用の checkout X・Y は基盤が用意する。`-Commit` に GO 候補 head）。X で遊べる Player と smoke の Player を build し、`CopyToY` が Y へ写し、Y の run ごとの cache（空）を設定する。
  - 操作: driver が §2.2 の R の表の case を順に 1 case 1 Unity process で走らせる。Y04 の「スタート」の押下は行わなくてよい（除外の項目）。
  - 観測と合否: `TestResults/s42/<RunId>/` の各 case の `record.json`・Player の log・game の log・`last-attempt.json` と `driver.jsonl`。AC7 は Y01 の record の `cacheBefore`・`cacheAfter`（Player の revision の有無と manifest の SHA-256）・transport の `transport.json` の bytes から test が計算した SHA-256・`players` と `transport` の前後の一覧と hash。R の表は S4-2 の AC の機械の項目。
  - 保存証拠と受け渡し: 判定 C は `TestResults/s42/<RunId>/` と driver の出力を evidence bundle に入れ、`evidence stage` で固定する。
  - 動作確認の範囲: driver の `-Only Y01,Y03`（X1・X2・CopyToY の後）で AC7 の経路を 1 回。Player の build を伴うので、動作確認でも X1 は要る（S4-2 と同じ）。
- 未知の操作経路の疎通結果: なし（S4-2 の driver は S4-2 と S4-V で通っている。Y01 の新しい case は既存の Y03 と同じ操作の組み合わせで、新しい操作は無い）。
- 人間の判断が必要な条件: なし（画像と押下の項目は除外した）。
- 高コスト証拠: 遊べる Player と smoke の Player の build（driver の X1・X-BuildSmoke）と、Player の起動を伴う driver の全 case。取得の手順は上の検証経路。期待値は S4-2 の AC の文言と AC7 で、AC7 の digest は transport の bytes から test が計算する（製品の値から作らない）。判定 C で 1 回取る。
- 判定 C の照合 script の方式: なし（判定 C は XML と record を読む。script を書くなら「判定 C の offline 実行」で、bundle に入れる）。
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、`pwsh -NoProfile -File tools/Harness/tests/ScenarioDriver.Tests.ps1`（revision 2）、`pwsh tools/s42-player-overlay.ps1 -DryRun -RunId <id>`。
- A0/A1 主担当・モデル・ベンダー: Anthropic の Claude（この session）。
- 独立レビュー・証拠の監査の担当: 省略（`risk: normal`）。
- 独立性の推奨（別系列）を満たせない場合の記録: 対象外（省略）。

### 5.1 A2 の独立レビューと A3 の採否

- A2 の入力版: 固定 base `1005965f`（clean な detached checkout）と、A1 の HANDOFF の copy（sha256 `e43003d9ccc603b3e6dfa322f5be64f5d4b9bdc4114aeb309591a194afd7de5d`）。
- **アーキテクチャゲート**（`architecture-gates.md` の責務マップの 7 項目と、不変条件を破る順序）: Anthropic の Claude の subagent（起草と同じ model の別 session。独立性制約あり: 共通の盲点がありうる）。入力は上の固定版と、指定した code の範囲だけ。結果は blocker 0、major 4、minor 8。
- **目的レビュー**: Anthropic の Claude の subagent（同じ model の別 session）。入力は §1 の目的と利用者の欄の原文だけ（sha256 `15cee3827c9470987f21ff190f85d5d3dcc06a96fe0c32be73505662d0cbfff5`）。
- 高リスクの代替構成のレビュー: 置かない（`risk: normal`）。
- A3 統合担当: Anthropic の Claude（この session）。

| ID | 重大度 | 指摘 | 採否 | 反映 |
|---|---|---|---|---|
| F1 | major | 同じ Editor の中で main thread の上で await する install（Delivery の窓・検証 Play）と installer が合流すると、D-3 の modal な待ちと互いに待って永久に止まる | 採用 | D-9、I5、AC4、P12、§3 に 2 file |
| F2 | major | main thread の deadlock（`Task.Run` の欠け）と取消の不伝達を offline で検出できない。`[Timeout]` に頼る patch は run を止めうる | 採用 | D-3、AC5 の main thread の test、AC6 の回数の上限、P10・P11 |
| F3 | major | 分けた関数だけを test すると、製品の `ObserveOnce` が古い順のまま緑になる | 採用 | D-5（port つきの overload）、AC2、AC9 の検索、P3 |
| F4 | major | 待ちの途中の例外で installer が呼び出しの外で走り続け、進捗の表示が残る | 採用 | D-3 の待ちの寿命、AC6 |
| F5 | minor | 開始時刻が無い記録を「終わった」と読み `Failed` にしうる | 採用 | I2、AC2、P13 |
| F6 | minor | `UnauthorizedAccessException` が pump を止める | 採用 | I2、D-5 |
| F7 | minor | 要求の予算・Intent・ProtectedRevisions・Unity の version を縛っていない。設定の読みが複数回 | 採用 | D-2、AC5 |
| F8 | minor | compat を 2 回読む実装を禁じていない | 採用 | I1、AC1 |
| F9 | minor | install の port の結果の型と `baseInstall` の値が未定 | 採用 | D-2、D-4 |
| F10 | minor | 取消の後に install が成功した時の扱いが未定 | 採用 | D-3、AC4、AC6 |
| F11 | minor | `ResolvePlayerBase` の案内の文、型の comment、literal の重複の記述 | 採用 | D-2（detail は入口が組む）、D-8、§3 の `VerifyPlayLauncher` の行 |
| F12 | minor | `PlayerBaseInstall.cs` の関数ごとの役割と test の方式が §3 から読めない | 採用 | D-6、§3 |
| PR-1 | 目的レビュー | 「別の identity で install 済みの base を壊したり上書きしたりしない」 | 不採用 | installer の容量の確保（予算を超える分の追い出し）は Delivery の窓の install と同じ既存の cache の方針で、保持の規則は S4-3c-3 が持つ。このスライスで変えると、Player の入口だけ別の保持の規則を持つことになる。上書き（同じ revision で digest が違う install を置き換える）は installer が `InstallConflict` で拒むので起きない（I3） |
| PR-2 | 目的レビュー | その他の保証（同じ identity・付いて来た transport だけ・検証してから・全部か無し・2 回目は再利用・段ごとに分けた失敗・時間切れを成功にも失敗にもしない）と作らない物（手入力・確認の dialog・取得元・fallback・再試行・観測の集約） | 初稿に在る | 差なし。取消の操作は任意で、選ばなくても進む（UC1） |

- 目的・利用者の欄は変えていない（目的レビューのやり直しは不要）。
- 影響する A2 観点の再レビューの要否: 不要。F1〜F12 は全てアーキテクチャゲート自身の指摘への反映で、修正案の範囲から外れる設計の変更は無い。外部計画レビュー（Draft PR）で修正差分を読む。
- 照合の試行: 対象外（判定 C の照合 script を持たない）。

**外部計画レビュー 1 巡目（PR #273 のコメント、2026-12-12、対象 `c8a6a211`。owner の account から投稿）**

| ID | 指摘 | 採否 | 反映 |
|---|---|---|---|
| P1 | D-9 の印を「`_cts` を持つ間」にすると、窓を閉じた時に取消だけで印が消え、旧 installer の予約が残ったまま入口が合流して D-9 の目的を破る | 採用 | D-9（`MainThreadInstallTracker` で install の寿命を数える）、risk の再判定、AC9、AC10、§3、P16・P17 |
| P2-a | `ReadLog` の事前の `File.Exists` が権限の不足を不在（空の log）にし、終了の確認と組んで `Failed` に決まる | 採用 | I2、D-5（開いて区別し、不在も読めないとして決めない）、AC2、P15 |
| P2-b | process の情報の取得の失敗を終了とみなす。「不明」と明示の失敗（登録の行が無い初回 Scene）の優先が未定 | 採用 | I2（3 値と優先の順）、D-5、AC2、P14 |

**外部計画レビュー 2 巡目（PR #273 のコメント、2026-12-12、対象 `3a41858b`）:** 「A3 凍結可。前回の 3 件は解消、新しい凍結の阻害なし」。非阻害の Phase B の注意点 2 つ（数え手の登録を開始と一体にし数を漏らさない、`detail` は分かる範囲で案内する）は採用して D-9 に書いた（合否を変えない読みの確定）。risk `normal` の維持は妥当と判断された。

- 影響する A2 観点の再レビューの要否: 不要。3 件ともアーキテクチャゲートの観点（I2・I5 の破れる順序）で、外部計画レビューの 2 巡目が修正差分を読む。目的・利用者の欄は変えていない。



## 6. Phase B 実装結果

- **JC-1 の修正（判定 C の NO-GO の差し戻し、B 適応。実装 commit `5d2cff2f`、親は `b245eee3`。implementation head を `5d2cff2f` に固定）:**
  - 分類: B 適応。§3 の `MainThreadInstallTrackerTests.cs` だけで書け、製品の code・AC10 の文言・P16 の言明・test の名前は変えていない（§5 の表の対応は変わらない）。`VerifyPlaySequenceTests.cs` 等の §3 の外の file は要らなかった。
  - 変更: `unity/Assets/SampleGame/Tests/Editor/Build/MainThreadInstallTrackerTests.cs` だけ（116 行の追加・1 行の削除）。名指しの test `UnfinishedOperation_StaysCounted_AfterItsTokenIsCancelled` の本体を 3 段にした。(1) 今までの数え手を直接使った操作（変えていない）。(2) token を持つ製品の呼び手 `VerifyPlaySequence.RunAsync`（From published directory もこの列を通る）に、install の段が token の取消を受けても後片付け（`TaskCompletionSource`）が終わるまで終わらない fake の段を渡し、列の token を取り消した時点で数が残り（`baseline + 1`）、後片付けを終わらせた後に列が `Cancelled` で終わって数が戻ることを見る。(3) reflection で数え手の口の形を縛る: どの member も `CancellationToken`・`CancellationTokenSource`（型引数・要素型の中も含む）を引数・field に持たず、private でない member は `Count`・`get_Count`・`IsBusy`・`Track`・``Track`1`` だけ（数を減らす口・取消を登録する口を外に出せない）。待ちは `TaskCompletionSource` と token の登録への反応だけで、`Task.Delay`・`Thread.Sleep`・`[Timeout]` は無い。(2) の途中の assert で落ちても操作を終わらせる finally を置いた（数を残して後の test の基準を乱さない）。
  - B が決めた読み（JC-1 の修正先の「どの呼び手で結び付けても赤になるか、口そのものを持てないことを縛るか」）: 両方を取った。取消を数え手に結び付ける誤りは、数え手の口を足す形か、token を持つ製品の呼び手でつなぐ形にしかならない。(3) は口を足す形の全て（`Track` の token、取消の登録の口、数を手で減らす口）を、(2) は呼び手 `VerifyPlaySequence.RunAsync` でつなぐ形（口を変えずに操作の Task を取消で終わらせる包みを含む）を赤にする。Delivery の窓の `Prepare`・`ReceivePublished` は token（`_cts`）を数え手に操作を渡した後に作るので、窓が取消を結び付けるには (3) の口が要る（窓の `ReceivePublished` の install は `VerifyPlayLauncher.ReceiveAsync` を通って (2) の列にも入る）。
  - T1（変更の確認）: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -Filter 'SampleGame.Tests.Editor.Build.MainThreadInstallTrackerTests' -OutputRoot <worktree>\TestResults\b-jc1-t1-1`（worktree `osm-d2b`、ignore される置き場、`5d2cff2f` と同じ tree）。`watchExit=0`・`forcedStop=false`、runner の終了コード 0、step `status=passed`・`exitCode=0`、compile error 0、XML total 3・passed 3・failed 0・skipped 0・inconclusive 0。
  - P16 の patch を当てた run（B の範囲の確かめ。判定の証拠ではない）: 判定 C の `jc/patches/src/P16.patch`（今の bytes、sha256 `d056f4cd…9c21`）を同じ tree に当てた（`git apply --check` が通らなかったのは、この worktree の `MainThreadInstallTracker.cs` の改行が LF で patch の hunk が CRLF だったためで、file の改行を CRLF にしてから同じ bytes を当てた。当てた後の差分は patch の 2 file だけ）。同じ filter で `watchExit=0`・`forcedStop=false`、step `status=failed`・`exitCode=1`、compile error 0、XML total 3・passed 2・failed 1。`Failed` は名指しの test だけで、message は (2) の「列の token の取消の時点では減らさない / Expected: 1 / But was: 0」。run の後に patch を戻した（`git checkout`。差分は無い）。
  - 機械検査: `pwsh tools/contract-audit.ps1` errors 0・warnings 0。`pwsh tools/docs-audit.ps1`（この HANDOFF の更新の後）は検査 1・2 の違反なし（警告 5 件は既存の program の文書の検査 3）。
  - AC9 の構造: `git diff --name-only 1005965f 5d2cff2f` の `docs/` 以外の file は 8212a9e4 と同じ集合で、全て §3 の file。
  - 次の判定 C への入力（取り直しの範囲は判定 C が `flow.md` の点検で決める。B が言える事）: `D`（`8212a9e4` から `5d2cff2f`、`docs` を除く）は `MainThreadInstallTrackerTests.cs` だけで、test の側の file。P16 は名指しの test が変わったので取り直し。P17 の名指しの test `FailedOrCancelledOperation_IsUncountedOnce` の method は変えていないが、同じ class に private の helper（`UnfinishedVerifyPlaySequenceBody`・`AssertTheTrackerTakesNoCancellation`・`MentionsCancellation`・入れ子の fake の段）と using を足したので、点検 2 の読み（追加が新しい test method とそれだけが使う member だけか）を判定 C が当てる。足した member は名指しの P16 の test だけが使う。`WhenCancelled` は既存の helper で変えていない。driver の入力（製品・E2E の test・driver）には届かない。
  - 未実行: 判定必須の限定 run・patch の run（判定 C の範囲）、driver の実機の case（Y14 の取り直しを含む）、全 EditMode 回帰（最終ゲートで 1 回）。
  - 使った担当とモデル: Anthropic の Claude（B・動作確認・発見 C・判定 C と別の session）。subagent は使っていない。
- **DC-1 の修正（発見 C の差し戻し、B 適応。実装 commit `8212a9e4`、親は `446c3706`。implementation head を `8212a9e4` に固定）:**
  - 変更: `unity/Assets/SampleGame/Tests/Editor/Build/PlayerBaseInstallTests.cs` だけ（25 行の追加・3 行の削除）。待ちの loop の回数の上限 `MaxProgressCalls = 1000` と、`ShowProgress` の fake の呼び出しを数えて超えたら `AssertionException` を投げる補助 `BoundedWait()` を足し、AC6 の待ちの test 2 件（`CancelDuringTheWait_CancelsTheToken_AndReportsCancelledAfterTheInstallEnds`・`CancelAfterTheInstallSucceeded_ReportsCancelledWithTheResult`）の ports をこれにした。取消の問い合わせの上限（`MaxCancelQueries`）は `CancelDuringTheWait_...` に残し、`CancelAfterTheInstallSucceeded_...` にも同じ上限を足した（今まで無かった。AC6 の「fake の取消の問い合わせは 1,000 回を超えたら赤」を同じ fake の形の 2 件にそろえた）。製品の code・AC の文言・test の名前は変えていない。
  - P10 の読み: 169 行の `cancellation.Cancel();` を消す patch では、問い合わせが 1 回で止まった後も loop が `ShowProgress` を呼び続け、1,001 回目で投げた例外を `Wait` の catch が受け、finally の取消で fake が終わり、結果は `Failed` になる。2 件とも `Cancelled` の assert で赤になり、run は止まらない（code を読んで確かめた。patch の run は判定 C の範囲で、B では流していない）。
  - T1: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -Filter 'SampleGame.Tests.Editor.Build.PlayerBaseInstallTests' -OutputRoot <worktree>\TestResults\b-dc1-t1-1`（worktree `osm-d2b`、ignore される置き場）。見張りの `watchExit=0`・`forcedStop=false`、runner の終了コード 0、step `status=passed`・`exitCode=0`、XML total 9・passed 9・failed 0・skipped 0・inconclusive 0、root の result `Passed`。上の 2 件を含む class の 9 件が全て XML に在って `Passed`。
  - 機械検査: `pwsh tools/contract-audit.ps1` exit 0（違反なし）。`pwsh tools/docs-audit.ps1` 検査 1・2 の違反なし（警告 5 件は既存の program の文書の検査 3）。
  - AC9 の構造: `git diff --name-only 1005965f 8212a9e4` に増えた file は無い（`PlayerBaseInstallTests.cs` は §3 の file）。
  - 未実行: patch の run・判定必須の限定 run・driver の実機の case（判定 C の範囲）。全 EditMode 回帰（最終ゲートで 1 回）。
  - 使った担当とモデル: Anthropic の Claude（B・動作確認・発見 C と別の session）。subagent は使っていない。
- **状態（revision 2 の再開まで）: 完了（revision 2 の再開で implementation head `5c53381c` を固定）。** revision 2 の Phase B は、`74357858` の上で D-7 の fixture の 2 行だけを直した（下の「revision 2 の再開」）。以下の「差し戻しの理由」から「未実行」までは revision 1 の Phase B の記録で、そのまま残す。
- **revision 2 の再開（実装 commit `5c53381c`、親は `689bb904`）:**
  - 変更: `tools/Harness/tests/ScenarioDriver.Tests.ps1` の fixture `$script:s42Cases` の Y01 の test 名を `PlayerOverlayEndToEndTests.Y01_EntryInstallsBase` にし、Y02 の行を消した（1 行の追加・2 行の削除）。他の file は変えていない。
  - `pwsh -NoProfile -File tools/Harness/tests/ScenarioDriver.Tests.ps1`: 「19 executed, 0 failed」（revision 1 で落ちた 3 件を含め全件 PASS）。
  - `pwsh tools/contract-audit.ps1`: errors 0・warnings 0。`pwsh tools/docs-audit.ps1`: errors 0、警告 5 件は revision 1 と同じ既存の program の文書の検査 3 で、このスライスと無関係。
  - AC9 の構造: `git diff --name-only 1005965f 5c53381c` の file は全て §3 の責務マップの file（`.meta` は §3 の新しい `.cs` の分、HANDOFF と program は §3 の計画の行）。`OneStarMaker` の下・asmdef・`Packages/`・`ProjectSettings/` は無い。
  - T1: 取り直していない。変えた file は offline の pwsh test だけで Unity の実行の入力ではないので、revision 1 の T1 の 2 回目（`74357858` と同じ製品と Unity の test の tree）を使う（§0 の票のとおり）。
  - 未実行: `tools/s42-player-overlay.ps1 -DryRun` は revision 1 と同じ理由（検証用の checkout がこの PC に無い）で流していない。Player の build と driver の実機の case は動作確認と判定 C の範囲。全 EditMode 回帰は流していない（最終ゲートで 1 回）。
  - 使った担当とモデル: Anthropic の Claude（revision 1 の B と別の session）。subagent は使っていない。
- **差し戻しの理由（新しい事実の分類: A 再開。§3 の責務配置と AC9 の合否に関わる）:** `tools/Harness/tests/ScenarioDriver.Tests.ps1`（CI の `offline-checks.yml` が流す driver の offline test）は、`tools/s42-player-overlay.ps1` の case の列を fixture `$script:s42Cases` に写して、driver の step の順と runner の呼び出しを厳密に比べる。D-7 で driver の列を変えると、この fixture の写しが古いままなので 3 件が落ちる（`74357858` の worktree で実行: 19 件中 3 件 failed。`AC8 S4-2 driver runs every case with the fake runner...`・`... continues after a failed test with one result`・`... dry-run applies and restores patches...` で、どれも step の順の不一致）。直すには fixture の 2 行（Y01 の test 名を `PlayerOverlayEndToEndTests.Y01_EntryInstallsBase` にし、Y02 の行を消す）を変える必要があるが、この file は §3 に無く、AC9（差分は §3 の file だけ）の合否を変えるので B では決めない。
  - **Phase A に要る決定:** §3 に `tools/Harness/tests/ScenarioDriver.Tests.ps1`（変更理由: D-7 の driver の列の写し。テスト境界: offline の pwsh test）を足すか、別の扱いにするか。足すなら、次の B は上の 2 行を変えて `pwsh -NoProfile -File tools/Harness/tests/ScenarioDriver.Tests.ps1` が全件通ることを確かめ、implementation head を固定する。製品の code と Unity の test は変えないので、下の T1 は取り直さなくてよい（変える file は Unity の実行の入力ではない）。
- **実装（`74357858`、§4 の順）:** (1) `PlayerOverlayStartupObserver`（D-5）。(2) `PlayerOverlayAttemptRecord`（D-4。outcome 2 つを末尾に、`baseInstall`）。(3) `PlayerBaseInstall`（新、D-2・D-3・D-6）と `MainThreadInstallTracker`（新、D-9）、`VerifyPlayLauncher`（`RootSchemaVersion` を internal、`VerifyPlaySequence.RunAsync` の本体を数え手に渡す）、`ContentDeliveryWindow`（`Prepare`・`ReceivePublished` を数え手に渡す。`OnDisable`・`_cts` は不変）。(4) `PlayerOverlayLaunch`（D-1 の順、identity の照合、base の段）。(5) E2E の Y01 の置き換えと Y02 の削除、driver の列（D-7）。(6) 35 章と README の「試す」6（D-8）。新しい `.cs` 4 つの `.meta` は Unity が作った物を含めた。
- **B が確定した実装の読み（どの条件の合否も変えない）:**
  - 観測の port つきの overload は、D-5 の 4 つの口に加えて結果を知らせる口（`report`）を取る。製品は今の `Report`（Console と、batch でなければ dialog）を渡す。test が Error の log と dialog を出さずに同じ順を通すため。
  - 生存の確認は `Liveness(attempt, query)` で、照会の口は `PlayerProcessSnapshot?`（null は pid の process が無い）を返す。記録の pid か開始時刻が無い時、照会が `Win32Exception`・`InvalidOperationException`・`NotSupportedException` を投げた時は「不明」。
  - install の port の結果 `PlayerBaseInstallResult` は installer の結果（`Installed`）も持つ（AC4 の「install の結果の `RevisionRoot` と 2 回目の解決の `RevisionRoot` が違う fake」を表すため）。入口はこれで起動せず、2 回目の解決の結果だけを使う。
  - Delivery の窓の設定は `ProductPorts()` の中で最初に要った時に 1 回だけ読み、その port の組の 1 回目・2 回目の解決と install が同じ値を使う（`ProductPorts()` は入口の 1 回ごとに作る。menu も E2E も同じ）。
  - 2 回目の解決の理由と、1 回目の解決の理由の Console の行からは、`ResolvePlayerBase` の「Install ... with the Content Delivery window.」の文を入口が除く（`PlayEntryCandidates.cs` は §3 に無いので変えない）。
  - 数え手は token を受け取らない（取消に結び付ける口を持たない）。P16 の patch は、製品の口に取消を結び付ける形（例: `Track` に token を足して取消で減らす）で書ける。
  - D-9 の止める `detail` は「Content Delivery の窓か Verify Play の操作が終わってから選び直す」（数からは個別の操作を特定しない。D-9 の注意のとおり）。
- **test の名前:** §5 の判定必須テストの名前は全てそのまま。加えた test: `PlayerOverlayStartupObserverTests.UnreadableOrUnknown_StepDecidesNothingWithinTheLimit`、`PlayerBaseInstallTests.InstallerExceptions_AreMappedToFailedOrCancelled`。既存の `PlayerOverlayStartupObserverTests` の表は `Step` の生存の引数を 3 値に読み替え、`PlayerOverlayLaunchTests.Stops_ForNoPlayer_NoBase_InvalidBase_CancelAndPlanFailure` は新しい順（未 install は install の port の `TransportMissing`、検証の失敗は install の後の `BaseInvalid`）に合わせ、`BuiltOverlay_...` の呼び出しの列に `Compat` を足して base を指紋の後へ移した。
- **T1（起点 filter に、変えた `VerifyPlaySequence.RunAsync` を参照する `VerifyPlaySequenceTests` を足した）:** `watch-unity-run.ps1` 越しの `run-tests.ps1 -Filter`。
  - 1 回目（起点 filter のまま、Library の無い worktree の初回 import を含む）: 96 件中 95 passed・1 failed（`MainThreadInstallTrackerTests.UnfinishedOperation_StaysCounted_AfterItsTokenIsCancelled`。test の thread の Editor の同期 context が在ると `ConfigureAwait(false)` の継続も inline されず thread pool へ送られ、`SetResult` の直後に操作の終わりを読めなかった。test の間だけ同期 context を外して直した。製品の code は変えていない）。Unity の終了コード 2（既知の観測）。
  - 2 回目（起点 filter + `VerifyPlaySequenceTests`、`74357858` と同じ tree）: step `status=passed`・`exitCode=0`、109 件 passed・failed 0・skipped 0・inconclusive 0、強制の停止なし。§5 の判定必須テストの 28 件が全て XML に在って `Passed`。
- **機械検査:** `pwsh tools/contract-audit.ps1` errors 0・warnings 0。`pwsh tools/docs-audit.ps1` 検査 1・2 の違反なし（警告 5 件は既存の program の文書の検査 3 で、このスライスと無関係）。`tools/Harness/tests/ScenarioDriver.Tests.ps1` は上の 3 件が failed（差し戻しの理由）。
- **未実行:** `tools/s42-player-overlay.ps1 -DryRun -RunId b-dry-1` は「`-DryRun` は checkout を作らない。先に本番で `scenario-checkout.ps1` で用意する: `D:\repositories\unity\osm-v\s42-X`」で止まった（検証用の checkout がこの PC に無い。driver の dry-run の経路そのものは上の offline test が fixture で走らせている）。Player の build と driver の実機の case（動作確認・判定 C の範囲）は B の範囲外で行っていない。全 EditMode 回帰は流していない（最終ゲートで 1 回）。
- 使った担当とモデル: Anthropic の Claude（この session）。subagent は使っていない。

### 動作確認

- 対象 head: implementation head `5c53381c`（driver の `-Commit`。X・Y の checkout の HEAD も `5c53381c`）。引き継いだ commit は `b35a4817`（`5c53381c` との差分は HANDOFF だけ）。
- 実行担当・環境・コマンド: Anthropic の Claude（B と別の session。worktree `osm-d2o`）、この PC、Unity 6000.6.9f1。`pwsh -NoProfile -Command "& ./tools/s42-player-overlay.ps1 -RunId d2o-oc-1 -Commit 5c53381c -Only @('X1','X2','CopyToY','Y01','Y03','CleanupCache')"`。X・Y の checkout（`D:\repositories\unity\osm-v\s42-X`・`s42-Y`）は基盤が新しく作った（`run-start` の `action=create`、Library の無い初回の import を含む）。`CleanupCache` は §5 の範囲に無いが、run の cache と Y の設定 file を戻して Y の予約を残さないために足した（判定 C の run が Y を使えるように）。最初の起動（`pwsh -File` に `-Only X1,X2,...` を渡した）は配列にならず「`-Only` に case の列に無い名前」で何も書かずに止まったので、同じ RunId で上のコマンドに直した。
- 生の観測（driver の exit 0。run の root は `D:\repositories\unity\osm-v\s42-Y\TestResults\s42\d2o-oc-1`、検証用の checkout の ignore される置き場で、tag・stage はしていない）:
  - X1: step `status=failed`・`exitCode=1`、XML total 1・failed 1（`X1_BuildPlayableAndCompareInputs`、523 秒）、Unity の終了コード 2、process 02:28:03〜02:47:53 UTC。failure の message は Player の build 中の `Unhandled log message: '[Error] Shader error in 'Universal Render Pipeline/Lit': Compilation failed (other error) 'out of memory during compilation' at line 113 (on dx11)`（unity.log の 61462 行）。step の `compileErrors` は 57 件で、全て `-langversion:9.0` の `SampleGame.InGame` 等の compile の `error CS8773: Feature 'interpolated string handlers' is not available in C# 9.0`（unity.log の 82288 行以降。XML の終わり 02:41:25 の後）。Player は出来ていた（identity `20261212T023243354Z-99d2aa0539e345d6b897e41f5b1dc78c`、`players` の file 300・`transport` の file 254 を CopyToY が写した）。原因は調べていない（動作確認の規則）。
  - X2: step `passed`・`exitCode=0`、total 1・passed 1、Unity の終了コード 0。
  - CopyToY: 上の identity を Y へ写し、cache root を `D:\ovr\s42\d2o-oc-1\cache` にした。
  - Y01（AC7）: step `passed`・`exitCode=0`、total 1・passed 1、Unity の終了コード 0。record: `outcome=LaunchedWithoutOverlay`、`baseInstall=Installed`、`startup=Observed`、`detail` 空、Player の exit 0（`closeMessageSent=true`、`killed=false`、`timeout=false`）。notes: `cacheBefore=absent`、`cacheAfter=present manifestSha256=edfdbaa4…6ab6`、`transportManifestSha256=edfdbaa4…6ab6`、`players.fileCount=300->300`・`playersUnchanged=True`、`transport.fileCount=254->254`・`transportUnchanged=True`、入口の行「The Player's base is not ready (No content is installed for the Player …). Installing it from the Player's transport.」→「The Player's base install: Installed.」。Player の log の 40 行に `[AppInit] Content directory registered: identity=20261212T023243354Z-99d2aa0539e345d6b897e41f5b1dc78c from=installed`、236 行に初回 Scene `Title`。`snapshotsUnchanged=false`。この担当が Y の `transport.json` の bytes を `sha256sum` で計算した値も `edfdbaa463942023ee05dbc13bdc019d4f30b5f3953cf6ce234798249bfe6ab6`。
  - Y03: step `passed`・`exitCode=0`、total 1・passed 1。record: `outcome=LaunchedWithoutOverlay`、`baseInstall` 空、`startup=Observed`、`snapshotsUnchanged=true`、`ac10.baseUnchanged`・`playerUnchanged`・`existingOverlaysUnchanged`・`ledgerUnchanged`・`editorSampleGameEnvironmentUnchanged` が全て True、Player の log に `from=installed` の行。
  - CleanupCache: cache root を消し、Y の `OSMContentDelivery.json` を戻した。run の後、X・Y の `git status --short` は空、`s42-` の project を指す Unity の process は無い。
- 検証経路の期待と違う観測と、B への差し戻し: AC7 の経路（Y01 と、Y03 の `baseInstall` 空）には期待との差が無い。B へは戻さない。前提の X1 の step は `Failed`（上の shader の compile の out of memory の Error の log と、XML の後の C# 9.0 の compile error）で、§5 の「動作確認の範囲」の期待の外だが、判定 C の R の表の X1（S4-2 の AC17）に当たる。このスライスは Player の build の経路を変えていない（§1 の対象外、§2.2 の R の表の除外の理由）ので、実装の差としては扱わず、判定 C の X1 の取得で同じ症状が出るかを見る入力として残す。判定 C がこの run を入力にするなら、Y01・Y03 だけで、X1 は使えない。
- `未実施` の条件と理由・担当: なし。

## 7. Phase C

### 発見 C（1 回目、implementation head `5c53381c`）

- 種別: 発見 C（GO 判定はしない）。入力: commit 固定（引き継いだ commit `6a898bc0`、implementation base `1005965f` / head `5c53381c`）。evidence bundle は作っていない（stage を使わず commit で固定。§0）。開始の照合（HEAD・dirty・implementation head の祖先と差分が HANDOFF だけ・PR #273 の状態ブロック）は一致。
- 担当とモデル: Anthropic の Claude（B・動作確認と別の session）。subagent は使っていない。
- 機械検査（head `5c53381c` の tree）: `pwsh tools/contract-audit.ps1` errors 0・warnings 0。`pwsh tools/docs-audit.ps1` 検査 1・2 の違反なし（警告 5 件は既存の program の文書の検査 3）。`pwsh -NoProfile -File tools/Harness/tests/ScenarioDriver.Tests.ps1`「19 executed, 0 failed」。Unity の test は流していない（指摘は静的に決まり、再現に Unity の実行が要らない）。
- 構造適合: 変更 file は全て §3 の責務マップの file（`.meta` は新しい `.cs` の分）。`OneStarMaker` の下・asmdef・`Packages/`・`ProjectSettings/` は無い。新しい file は `DependOnAll/Editor/Build/` と `Tests/Editor/Build/`、namespace は既存のまま、Runtime に Editor の code は無い。行数: `PlayerOverlayLaunch.cs` 350 → 450（見込み約 400。500 未満、責務は順の 1 つで、増分は base の段の private 関数 `ResolveOrInstallBase` と文の除去 1 つ）、`PlayerOverlayStartupObserver.cs` 200 → 270（+35%）、`PlayerBaseInstall.cs` 0 → 227（見込み約 150。結果の型・待ちの口・要求・install・待ちの 5 つで、§3 の D-6 の 3 役割と、その結果・口の型）。どれも 500 行・50% の警報に当たらず、非分割で妥当。要求の関数は純粋、待ちは口の注入、製品の install は取得元の factory の注入で、Unity なしの単位で test できる配置。AC9 の検索: 新しい 2 file は `PlayEntryCandidates`・`ContentPinFile`・`ContentBaseSelection`・`ContentAcquireLauncher` を code で参照しない（comment だけ）。`ObserveOnce()` は overload へ渡すだけ。`ContentDeliveryWindow.OnDisable` は数え手を呼ばず、`Prepare`・`ReceivePublished`・`VerifyPlaySequence.RunAsync` は本体を `MainThreadInstallTracker.Track` に渡す。`new ContentInstaller` の呼び手は D-9 の 3 か所（窓・検証 Play の列・`SampleGameUnitPlayProbe` の thread pool）と新しい install だけ。
- 失敗経路の読み（AC1〜AC6・AC10 と P1〜P17）: P10 を除く patch は、名指しの test が今の製品の形で赤になる道を code で確かめた（例: P2 は `_calls` の完全一致、P4 は null と `""` の違い、P9 は transport の無い directory の読みの例外、P11 は同期 context の取得元、P15 は不在の path の null）。P10 は下の DC-1。
- **現在の問いを阻害する指摘**

| ID | 違反する条件 | 一次証拠と順序 | 修正先 |
|---|---|---|---|
| DC-1 | §2.2 の判定定義（誤った実装の patch の全てで名指しの test が赤）、AC6（「取消が伝わらない誤りで止まり続けないよう、fake の取消の問い合わせは 1,000 回を超えて呼ばれたら AssertionException を投げて赤にする」）、§5 の P10 の行（問い合わせの回数の上限で赤。時間の Timeout に頼らない） | `PlayerBaseInstall.Wait`（`PlayerBaseInstall.cs` 166 行）は `if (!cancelRequested && ports.CancelRequested())` で、問い合わせが 1 回真を返した後は二度と問い合わせない。P10 の言明「待ちの間の取消を token に伝えない」を最も直接に入れる patch（169 行の `cancellation.Cancel();` を消す）を当てると: `CancelDuringTheWait_...` の fake の install は token の取消でしか終わらない → 問い合わせは 1 回目で真 → `cancelRequested = true` → 以後 loop は `ShowProgress`（fake は何もしない）と `settled.Wait(TimeSpan.Zero)` だけを回し、問い合わせの回数は 1 のまま → 上限の AssertionException に届かず、test は終わらない（class に `[Timeout]` も無い）。P10 の限定 filter（名指しの test の class）では `CancelAfterTheInstallSucceeded_...` も同じ fake の形で終わらない。名指しの test が赤にならず run が止まるので、判定 C の P10 は NO-GO か run の停止になる。言明を「旗も立てない」形で書けば赤になるが、patch の書き方に合否を預ける形で、AC6 の上限の目的（止まり続けない）を製品の問い合わせの方針が潰している | B 適応（§3 の `PlayerBaseInstallTests.cs` だけ。製品と AC の文言は変えない）: AC6 の待ちの test（`CancelDuringTheWait_...`・`CancelAfterTheInstallSucceeded_...`）で、loop の 1 回ごとに必ず呼ばれる `ShowProgress` の fake にも 1,000 回の上限を置き、超えたら AssertionException を投げる（取消の問い合わせの上限は AC6 のまま残す）。投げた例外は `Wait` の catch → finally の取消 → fake の終わり → `Failed` になり、`Cancelled` の assert で赤になる。製品が問い合わせを続けるかに依らず、P10 のどの書き方でも run が止まらない。直した後は `PlayerBaseInstallTests` の限定 run（T1）で、全件 `Passed` を確かめる |

- **後続スライスの入力:** なし。
- 確かめたが指摘にしないもの（凍結条件・常時契約の違反根拠が無い）: (1) `PlayerBaseInstall.Install` の transport の有無の `File.Exists` は、権限の不足でも `TransportMissing`（`BaseNotInstalled`）に寄る。process は作らず I3 を破らない。(2) `ResolveBase` の例外は入口で catch しない（base `1005965f` と同じ。process は作らない）。(3) `WithoutDeliveryGuidance` は `PlayEntryCandidates.ResolvePlayerBase` の文の形に依る。形は同じ file の `installGuidance` 1 か所で、comment に依存を書いてある（D-2・F11 (a) の B の読み、§6）。
- 動作確認の X1 の `Failed`（§6）は判定 C の入力で、発見 C は扱っていない。
- 巡の数え: B と発見 C の差し戻しの 1 巡目（最初の動作確認は数えない）。
- 判定必須のうち未実行: 全部（判定 C の範囲）。全回帰ゲート: 未実施。

### 発見 C（2 回目、修正差分の確認、implementation head `8212a9e4`）

- 入力: 引き継いだ commit `9018d55c`。読んだのは修正差分 `git diff 5c53381c 8212a9e4 -- unity/`（`PlayerBaseInstallTests.cs` だけ）と §6 の「DC-1 の修正」。開始の照合（HEAD・dirty・`8212a9e4` が HEAD の祖先で差分が HANDOFF だけ・PR #273 の状態ブロック）は一致。担当とモデル: Anthropic の Claude（1 回目の発見 C と同じ担当。B・動作確認とは別の session）。Unity は流していない（B の T1 の記録を読んだ）。
- DC-1: **閉じた。** `BoundedWait()` の `ShowProgress` の fake は loop の 1 回ごとに呼ばれ、1,001 回目で AssertionException を投げる。P10 の書き方ごとの読み: (a) 169 行の `cancellation.Cancel();` を消す → 問い合わせは 1 回で止まるが表示の上限で投げ、`Wait` の catch → finally の取消で fake が終わる（`CancelDuringTheWait_...` は取消済み、`CancelAfterTheInstallSucceeded_...` は成功）→ `waitFailure` が先に立つので `Failed` → どちらも `Cancelled` の assert で赤。(b) 旗も立てず取消を伝えない → 問い合わせの上限か表示の上限の先に届いた方で投げ、同じ道で赤。(c) 問い合わせ自体をしない → 表示の上限で赤。どれも run は止まらない（finally の取消は言明の「待ちの間」の外で、patch は触らない）。製品の正しい形では 1 回目の loop で問い合わせが真になり、取消で fake が同期で終わるので、表示の回数は 1 で上限に届かない（T1 の 9 件 `Passed` と合う）。
- 修正差分の新しい阻害の指摘: なし。`#nullable enable` は残り、`Task.Delay`・`Thread.Sleep`・`[Timeout]` は無い。test の名前・製品の code・AC の文言は変わっていない。`CancelAfterTheInstallSucceeded_...` に足した問い合わせの上限は AC6 の fake の形をそろえるだけで、合否の読みを変えない。
- 結論: 現在の問いを阻害する未解決の指摘は無い。判定 C へ渡す。判定必須のうち未実行: 全部。全回帰ゲート: 未実施。

### 判定 C（実行担当、implementation head `8212a9e4`）

- 種別: 判定 C の実行担当（GO / NO-GO と既知の失敗の受容は判断しない。判断は別 session の判断担当）。入力: 引き継いだ commit `879c43a7`（worktree `osm-d2j`、detached）。開始の照合（HEAD・clean・`8212a9e4` が HEAD の祖先で差分が HANDOFF だけ・PR #273 の状態ブロックの引き継ぐ commit と base / head）は一致。task `s4-3d-2-jc` を `workflow-task start` で始めた。
- 担当とモデル: Anthropic の Claude（B・動作確認・発見 C と別の session）。subagent は使っていない。
- evidence: 判定 C の evidence bundle 1（`evidence stage`、242 file、ローカル固定済み（未昇格））。取得案内の所在は §0。別 process の fetch で 7 file の hash が原 file と一致した。以下の path は bundle の中の path。
- 時刻はすべて 2026-12-12（UTC）。Unity は 6000.6.9f1。Unity の run は全て直列（同時に 2 つの Unity を走らせていない）。

**機械検査（`8212a9e4` と同じ tree）**

- `pwsh tools/contract-audit.ps1`: exit 0（`jc/contract-audit.txt`）。`pwsh tools/docs-audit.ps1`: exit 0、警告 5 件は既存の program の文書の検査 3（`jc/docs-audit.txt`）。`pwsh -NoProfile -File tools/Harness/tests/ScenarioDriver.Tests.ps1`: 「19 executed, 0 failed」、exit 0（`jc/scenario-driver-tests.txt`）。
- `pwsh tools/s42-player-overlay.ps1 -DryRun -RunId jc-dry-1`（凍結の形、`-Commit` なし）: exit 1。出力は「`-DryRun` は checkout を作らず、HEAD を切り替えません。先に本番で `scenario-checkout.ps1` で用意します: `D:\repositories\unity\osm-v\s42-X`」（X の HEAD が `5c53381c` で、対象の commit（この checkout の HEAD `879c43a7`）と違った。`jc/s42-dryrun-1.txt`）。本番の driver の run の後に `-DryRun -RunId jc-dry-2 -Commit 8212a9e4` を流した: exit 0、24 case の `case-end` が全て `base=ok`（`s42-jc-dry-2.zip`、`jc/s42-dryrun-2.txt`）。

**判定必須の限定 run（起点 filter）**

- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -Filter '^SampleGame\.Tests\.Editor\.Build\.(PlayerOverlayLaunchTests|PlayerBaseInstallTests|MainThreadInstallTrackerTests|PlayerOverlayStartupObserverTests|PlayEntryCandidatesTests|PlayablePlayerLocatorTests|PlayerCompatibilityTests|PlayerInputFilesTests)\.' -OutputRoot <worktree>\TestResults\jc\limited`（03:14:37〜03:20:51）。
- 見張り `watchExit=0`・`forcedStop=false`、runner の終了コード 0、step `status=passed`・`exitCode=0`、compile error 0、XML total 96・passed 96・failed 0・skipped 0・inconclusive 0、root の result `Passed`。class ごと: `PlayEntryCandidatesTests` 40、`PlayerOverlayLaunchTests` 20、`PlayerOverlayStartupObserverTests` 14、`PlayerBaseInstallTests` 9、`PlayablePlayerLocatorTests` 5、`PlayerCompatibilityTests` 4、`MainThreadInstallTrackerTests` 3、`PlayerInputFilesTests` 1、全て `Passed`。
- §5 の判定必須テストの表の 28 件は全て XML に在って `Passed`（`jc/limited-required.txt`）。

**誤った実装の patch の run**

- patch の file: 実行担当が §5 の言明から書いた（`jc/tools/mkpatch.py` が生成、`jc/patches/src/P<n>.patch`）。書いた形: P1 identity の比較の行を消す。P2 同じ比較を指紋の照合の try の後へ移す。P3 port つきの `ObserveOnce` の `liveness` と `readLog` の呼び出しの順を逆にする。P4 `ReadLog` の catch を `IOException` → `string.Empty`、`UnauthorizedAccessException` → null に分ける。P5 1 回目の解決が null なら `BaseNotInstalled`（`first.Failure`）で止める。P6 base の段（`ResolveOrInstallBase`）を指紋の照合の前へ移す。P7 install の成功の後に `installed.Installed` を返す（2 回目の解決の前）。P8 2 回目の解決が null なら `InstallBase` をもう 1 回呼んで 3 回目の解決をする。P9 要求の関数が Player の folder の 2 つ上（`artifacts/playable`）の `transport/<identity>/transport.json` を読んで SHA-256 を期待 digest にする。P10 `Wait` の `cancellation.Cancel();`（取消の問い合わせが真の時の 1 行）を消す。P11 `Task.Run` を外し、呼んだ thread で async の関数を直接始める。P12 `MainThreadInstallRunning` の確認の block を消す。P13 開始時刻が無い記録を `Exited`（pid が無い時は `Unknown` のまま）。P14 照会の例外を `Exited`。P15 `ReadLog` の開く前に `if (!File.Exists(path)) return string.Empty;`。P16 `Track` に省略できる `CancellationToken` を足し、その取消か Task の終わりの先に来た方で 1 回減らす。token を持つ製品の呼び手（`VerifyPlaySequence.RunAsync` の `Track`）は token を渡す。P17 減らす継続を `OnlyOnRanToCompletion` にする（失敗・取消で減らさない）。
- 手順: patch ごとに `git apply` → `watch-unity-run.ps1 -Filter '^SampleGame\.Tests\.Editor\.Build\.<名指しの test の class>\.' -MaxMinutes 60`（P11 は 25）→ `git apply -R` → `git status --porcelain` が空（`jc/tools/run-patches.ps1`、`jc/patches/series.jsonl`）。全 patch で戻した後の tree は clean、HEAD は不変。
- P1〜P10・P12〜P17: 見張り `watchExit=0`・`forcedStop=false`、compile error 0。名指しの test の結果（`jc/patches-named.txt`。message は失敗の 1 行目）:

| patch | class の total / failed | 名指しの test | 結果 | message の要旨 |
|---|---|---|---|---|
| P1 | 20 / 1 | `CompatibilityForAnotherIdentity_...` | Failed | 「The overlay could not be planned or built: overlay must not be reached」 |
| P2 | 20 / 1 | `CompatibilityForAnotherIdentity_...` | Failed | 「保存の確認・保存・指紋の収集・base・install・上書き・起動のどれにも進まない」 |
| P3 | 14 / 1 | `ExitAfterTheLastLine_...` | Failed | 「The Player exited before its first scene ...」 |
| P4 | 14 / 3 | `ReadLog_ReturnsNull_ForAFileOpenedWithoutSharing`・`UnreadableLog_...` | Failed・Failed | 「Expected: null」・「読めない log と終了の組で Failed にしない」（他に `ReadLog_ReturnsNull_WhenOpeningIsDenied_...` も Failed） |
| P5 | 20 / 9 | `UnresolvedBase_InstallsOnce...` | Failed | `BaseNotInstalled` の detail（「... Install ... with the Content Delivery window.」） |
| P6 | 20 / 3 | `PlayerInputDiffers_StopsBeforeInstalling` | Failed | 「Expected: not collection containing "Install" ...」 |
| P7 | 20 / 4 | `LaunchUsesTheSecondResolution_...` | Failed | 「Expected string length 45 but was 42 ...」 |
| P8 | 20 / 1 | `StillUnresolvedAfterInstall_...` | Failed | 「Expected: 1」 |
| P9 | 9 / 5 | `Request_UsesTheReceiptDigest...`・`Install_WhenTheTransportDiffers...` | Failed・Failed | どちらも `DirectoryNotFoundException`（`D:\transport\<identity>\transport.json`。test の Player の folder は `D:\players\<identity>`） |
| P10 | 9 / 2 | `CancelDuringTheWait_...` | Failed | 「Waiting for the install failed: AssertionException: The wait kept looping; ...」（`CancelAfterTheInstallSucceeded_...` も Failed）。run は止まらず終わった |
| P12 | 20 / 2 | `MainThreadInstallRunning_StopsBeforeInstalling` | Failed | 「Expected: BaseInstallFailed」 |
| P13 | 14 / 1 | `UnknownExit_IsNeverFailed` | Failed | 「Expected: Unknown」 |
| P14 | 14 / 1 | `ProcessQueryFailure_IsUnknown_NotExited` | Failed | 「Expected: Unknown」 |
| P15 | 14 / 2 | `ReadLog_ReturnsNull_WhenOpeningIsDenied_...` | Failed | 「Expected: null」 |
| P16 | 3 / 0 | `UnfinishedOperation_StaysCounted_AfterItsTokenIsCancelled` | **Passed** | step `status=passed`・`exitCode=0`。この test は `Track` に token を渡さない（test の token は操作の lambda の中だけにある） |
| P17 | 3 / 1 | `FailedOrCancelledOperation_IsUncountedOnce` | Failed | 「Expected: 2」 |

- P11（凍結した class filter `^SampleGame\.Tests\.Editor\.Build\.PlayerBaseInstallTests\.`、04:41:01 開始）: 見張りは `watchExit=4`（`max-minutes-exceeded (nothing stopped)`、25 分）で、`results.xml` は無い。Unity（pid 39868、親は runner の pwsh 20652、command line はこの worktree の project と今回の `-testResults`、作成は run の開始の後、thread 81、30 秒で CPU 時間が増えた）を CIM の `Terminate` で止めた（05:07:03、戻り値 0、居なくなったことを CIM で確かめた。`jc/P11-stop-note.txt`）。既知の終了 stall ではない（XML の完成の前）。止めた後、runner は step を書いて終わった: `status=failed`・`exitCode=1`、failure は「results.xml がありません」と unity.log の読み取りの失敗、`process.exitCode=0`（`Terminate` の値）。unity.log は `Executing IPrebuildSetup` の後に test の行が無い。patch を戻して tree は clean。
- P11 の追加の run（凍結の外。上の run が名指しの test の結果を残さなかったため、名指しの test 1 件だけを同じ patch で流した）: `-Filter '^SampleGame\.Tests\.Editor\.Build\.PlayerBaseInstallTests\.Install_FromTheMainThread_DoesNotNeedTheMainThread$'`（05:07:30〜05:08:15）。見張り `watchExit=0`、step `failed`・`exitCode=1`、XML total 1・failed 1、Unity の終了コード 2。`Install_FromTheMainThread_DoesNotNeedTheMainThread` は Failed、message「InvalidOperationException: The install read transport.json on a thread with a synchronization context. Expected: Installed But was: Failed」（`jc/P11-named/`、`jc/patches/P11-named/`）。patch を戻して tree は clean。

**S4-2 の driver の全 case（高コスト証拠）**

- コマンド: `pwsh -NoProfile -File tools/s42-player-overlay.ps1 -RunId jc-1 -Commit 8212a9e4`（03:21:50〜04:26:44）。X・Y は既存の検証用の checkout（`osm-v\s42-X`・`s42-Y`、`5c53381c` から基盤が `8212a9e4` へ合わせた）。driver の exit 0、`quarantine` なし、24 case の `case-end` が全て `base=ok`。run の後、X・Y の `git status --short` は空。原記録は `s42-jc-1.zip`、case ごとの要約は `jc/s42-jc-1-summary.txt`。
- 既知の終了 stall で止めた case（XML の完成の後に Unity の終了だけが進まず、thread 1〜数本で CPU 時間が増えた。自分の run の Unity だと確かめて CIM の `Terminate`、戻り値 0、居なくなったことを確かめた。止めた case の step の `process.exitCode=0` は `Terminate` の値）: X1（XML 03:30、停止 03:34:30、`jc/x1-stall-note.txt`）、Y04（XML 03:56:25、停止 04:01:07）、Y06（XML 04:02:58、停止 04:07:36）、Y11（XML 04:12:48、停止 04:17:32）（`jc/stall-notes/`）。X1 は手で、残りは `jc/tools/stall-stopper.ps1`（XML の完成から 240 秒、log の更新なし、30 秒の CPU の増加と identity の再確認）が止めた。
- case ごとの step と XML:

| case | step（status / exitCode） | Unity の終了コード | XML | 補足 |
|---|---|---|---|---|
| X1 | failed / 1 | 0（停止） | total 1・passed 1、`Passed` | step の failure は「C# のコンパイルエラーを検出しました」のみ。`error CS8773` × 57（下の「X1 と X-BuildSmoke の CS8773」） |
| X2 | passed / 0 | 0 | passed 1 | |
| X-LaunchPlayable | passed / 0 | 0 | passed 1 | |
| X-BuildSmoke | failed / 1 | 0 | total 1・passed 1、`Passed` | X1 と同じ 57 件の CS8773 で step が failed。停止はしていない |
| X-LaunchSmoke・X3 | passed / 0 | 0 | passed 1 | |
| CopyToY | — | — | — | identity `20261212T032228190Z-ba72d00d59be430b8b251c4c4ecc1840` を Y へ写した |
| Y01 | passed / 0 | 0 | passed 1 | 下の AC7 の観測 |
| Y03 | passed / 0 | 0 | passed 1 | |
| Y04 | passed / 0 | 0（停止） | passed 1 | record の `timeout=true`・`timeoutPhase=home`（除外の「スタート」の押下の段） |
| Y05 | passed / 0 | 0 | passed 1 | |
| Y06 | passed / 0 | 0（停止） | passed 1 | |
| Y07〜Y10 | passed / 0 | 0 | passed 1 | |
| Y11 | passed / 0 | 0（停止） | passed 1 | |
| Y12・Y13 | passed / 0 | 0 | passed 1 | |
| Y14 | failed / 1 | 2 | total 1・failed 1、`Failed(Child)` | `Y14_OverlayForAnotherBase` が Failed（254 秒）。message「Unhandled log message: '[Error] Shader error in 'Universal Render Pipeline/Lit': Compilation failed (other error) 'out of memory during compilation' at line 113 (on dx11)」。compile error 0。step の failure は「失敗したテストがあります」「XML root result が Passed ではありません」「Unity process が正常終了しませんでした: 2」等。record の notes に `otherBaseIdentity=20261212T042004481Z-...`、`overlayState=Built`、Player の log の probe に「[AppInit] AfterSceneLoad failed at stage 'register-content-directory': OneStarMaker.Runtime.BuildContent.ContentDirectoryException: The overlay base record does not match the registered base (revision).」 |
| Y15〜Y17 | passed / 0 | 0 | passed 1 | |
| CleanupCache | — | — | — | |

- AC7（Y01）: record の `outcome=LaunchedWithoutOverlay`、`baseInstall=Installed`、`startup=Observed`、`detail` 空、Player の `exitCode=0`・`closeMessageSent=true`・`killed=false`・`timeout=false`。notes: `cacheBefore=absent`、`cacheAfter=present manifestSha256=30d95af0da49eeacbc419e66615c0524dc95eba23bd08f9649524e3350015350`、`transportManifestSha256=30d95af0…5350`、`players.fileCount=300->300`・`playersUnchanged=True`、`transport.fileCount=254->254`・`transportUnchanged=True`、入口の行「The Player's base is not ready (No content is installed for the Player ….). Installing it from the Player's transport.」→「The Player's base install: Installed.」。Player の log の 40 行「[AppInit] Content directory registered: identity=20261212T032228190Z-ba72d00d59be430b8b251c4c4ecc1840 from=installed」、236 行に初回 Scene `Title`。実行担当が Y の `transport/<identity>/transport.json` を `sha256sum` で計算した値も `30d95af0da49eeacbc419e66615c0524dc95eba23bd08f9649524e3350015350`（`jc/y01-transport-json-sha256.txt`）。
- Y03: `outcome=LaunchedWithoutOverlay`、`baseInstall` 空、`startup=Observed`、`snapshotsUnchanged=true`、`ac10.baseUnchanged`・`playerUnchanged`・`existingOverlaysUnchanged`・`ledgerUnchanged`・`editorSampleGameEnvironmentUnchanged` が True、Player の log に `from=installed` の行。他の Y の case の record の欄は `jc/s42-jc-1-summary.txt` と zip の `record.json`。

**X1 と X-BuildSmoke の CS8773（既知の失敗の受容の入力。受容の判断はしていない）**

- head（`jc-1`）の X1: unity.log の 55555〜56146 行に `error CS8773: Feature 'interpolated string handlers' is not available in C# 9.0` が 57 件（distinct 57、20 file。`Assets\SampleGame\InGame\...` と `Assets\SampleGame\OutGame\...` の Scene の class など。例 `SeasonScene.cs(40,37)`）。`BeeAssemblyBuilder` の `19AB.dag` の compile（`-langversion:9.0` の行が 2 件）の出力で、`Saving results to` の行（63673）より前。X-BuildSmoke の step の `compileErrors` も同じ 57 件。動作確認（§6）の X1 の XML の失敗（shader の out of memory）は、今回の X1 には無い（unity.log に `out of memory` の行 0）。
- 進行役の追加の指示（owner の指示）による base の X1: `pwsh -NoProfile -Command "& ./tools/s42-player-overlay.ps1 -RunId jc-base-x1 -Commit 1005965f -Only @('X1')"`（05:08:59 開始。先に SHA を打ち違えた起動 `-Commit 1005965f6` は「git rev-parse --verify … に失敗」で何も書かずに exit 1、`jc/s42-jc-base-x1-typo-attempt-stdout.txt`）。driver の exit 0、X1 の `case-end` は `base=ok`。step `failed`・`exitCode=1`、failure は「C# のコンパイルエラーを検出しました」のみ、XML total 1・passed 1、`Passed`。既知の終了 stall で止めた（XML 05:18:04、停止 05:22:56、`jc/stall-notes-base/`。`process.exitCode=0` は `Terminate` の値）。unity.log の 55637〜56228 行に CS8773 が 57 件（distinct 57、20 file、`-langversion:9.0` の行 2 件、`out of memory` 0）。
- signature の照合（`jc/tools/cs-signature.py`、`jc/x1-cs-signature-head-vs-base.txt`）: head と base の (code, file, 行, 列, message) の集合は一致（head だけ・base だけ: なし）。行番号の位置は base が 82 行後ろ。`git diff 1005965f 8212a9e4 -- unity/Assets/SampleGame/InGame unity/Assets/SampleGame/OutGame` は空。
- 検証用の checkout X は、この run の後 HEAD が `1005965f` のまま（clean）。次に使う run は基盤が対象の commit へ合わせる。

**判定必須のうち未実行・未確認**

- 未実行: なし（限定 run・patch 17 本・driver の全 case を取った。P11 の凍結した class filter の run は XML が無い）。
- 判断していないもの: GO / NO-GO、X1・X-BuildSmoke・Y14 の失敗の受容、P11・P16 の読み、R の表の S4-2 の AC の照合（判断担当が record と log で読む）。
- 全回帰ゲート: 未実施（判定 C の GO の後、最終の head で 1 回）。

### 判定 C（判断担当、implementation head `8212a9e4`）

- 種別: 判定 C の判断担当。入力: 引き継いだ commit `4a771233`（worktree `osm-d2k`、detached）。開始の照合: HEAD は `4a771233`、clean、§0 の implementation head `8212a9e4` は HEAD の祖先で、`8212a9e4..4a771233` の差分は HANDOFF だけ（引継ぎ票の手順）。evidence bundle 1 を `artifacts fetch` で取った（status passed、期待 packageSha256 と一致。最初の fetch はこの worktree に Artifacts の 3 project の Release build が無く `unconfirmed` で、README の「理由を返さない失敗の原因」の 1 行目のとおり build してから取り直した。git の差分は出ない）。Unity は流していない（判断に追加の実行は要らなかった）。
- 担当とモデル: Anthropic の Claude（B・動作確認・発見 C・判定 C の実行担当と別の session）。subagent は使っていない。
- **判定: NO-GO。** §2.2 の判定定義「誤った実装の patch の全てで名指しの test が赤」を P16 が満たさない（JC-1）。加えて Y14 は失敗を受容せず、AC8 の Y14 の行は今の証拠では満たせない（下の「既知の失敗の受容」）。

**読みの結果（AC ごと）**

| AC | 読み | 根拠（bundle の中の path） |
|---|---|---|
| AC1〜AC6 | 満たす | 限定 run の 96 件 `Passed`、§5 の 28 件が全て在って `Passed`（`jc/limited-required.txt`）。patch P1〜P10・P12〜P15 の名指しの test が全て `Failed`（`jc/patches-named.txt`）。P11 は下の読みで赤 |
| AC7 | 満たす | Y01 の record: `outcome=LaunchedWithoutOverlay`・`baseInstall=Installed`・`startup=Observed`、Player の exit 0・`closeMessageSent=true`。`cacheBefore=absent`、`cacheAfter` の manifest の SHA-256 `30d95af0…5350` は test が transport の bytes から計算した値と、実行担当が `sha256sum` で計算した値（`jc/y01-transport-json-sha256.txt`）の両方と一致。`playersUnchanged`・`transportUnchanged` が True。Player の log に `from=installed` と初回 Scene `Title`。Y03 の `baseInstall` は空 |
| AC8 | **満たさない（Y14 の証拠不足）** | Y14 以外の case は XML が `Passed` で、record の欄は R の表の S4-2 の AC と合う（Y03 の `ac10.*` が True、Y11 の map の token と `UICommon: source=content`、Y12 の `PlayerInputDiffers`、Y16・Y17 の `LaunchedWithoutOverlay` と警告など。`jc/s42-jc-1-summary.txt`）。Y04 の `timeout=true`・`timeoutPhase=home` は除外の「スタート」の押下の段。X1・X-BuildSmoke の step の `failed` は下のとおり受容した。Y14 は受容しない |
| AC9 | 満たす | `diff-name-status.txt` の file は全て §3 の file（発見 C の構造適合と同じ）。contract-audit・docs-audit・`ScenarioDriver.Tests.ps1` は exit 0 |
| AC10 | **満たさない（JC-1）** | 数え手の 3 件と `TrackedUnfinishedInstall_...` は限定 run で `Passed`。P17 は赤。P16 は名指しの test が `Passed` |

**現在の問いを阻害する指摘**

| ID | 違反する条件 | 一次証拠と順序 | 修正先 |
|---|---|---|---|
| JC-1 | §2.2 の判定定義（patch の全てで名指しの test が赤）、AC10（「その Task に紐づく token を取り消しても（窓を閉じた時の `Cancel` に当たる）Task が終わるまで 1 のまま」を製品の口で確かめる）、§5 の P16 の行 | `jc/P16/` の XML は `MainThreadInstallTrackerTests` の 3 件が全て `Passed`（failed 0）。P16 の patch（`jc/patches/src/P16.patch`。`src` と run に当てた物は同じ bytes）は、`Track` に省略できる `CancellationToken` を足してその取消でも 1 回減らし、token を持つ製品の呼び手 `VerifyPlaySequence.RunAsync` がそれを渡す。言明「数え手が取消の時点で数を減らす（token の取消に紐づける）」をそのまま入れた形で、B も §6 で「P16 の patch は、製品の口に取消を結び付ける形（例: `Track` に token を足して取消で減らす）で書ける」と予告した形である。名指しの test `UnfinishedOperation_StaysCounted_AfterItsTokenIsCancelled` は `Track` を token なしで呼び、取り消す token は操作の lambda の中だけにあるので、数え手が取消を知る道が test に無い。製品の数え手は token を受け取らないので、token の取消に紐づける誤りは必ず数え手の口か呼び手を変える形になり、今の test はそのどれも通らない。よって AC10 の取消の項は、名指しの test では守られていない（`flow.md`「名指しの test が赤にならない patch が在る受け入れ条件は、守られていない」）。patch の書き方を変えて赤にするのは、合否を patch の書き方に預けることになるので採らない（DC-1 と同じ理由） | B（test の側。製品の code・AC の文言・P16 の言明は変えない）: P16 の名指しの test（名前を変えるなら §6 に対応を書く）が、token を持つ製品の呼び手（`VerifyPlaySequence.RunAsync` の `token`、Delivery の窓の `_cts`）の取消を通って、操作の Task が終わるまで数が残ることを確かめる形にする。どの呼び手で取消を結び付けても赤になるか、結び付ける口そのものを持てないことを test で縛るかは B が決める。§3 の file の中で書けなければ（例: `VerifyPlaySequenceTests.cs` が要る）、B は決めずに Phase A へ戻す。直した後は `MainThreadInstallTrackerTests` の限定 run（T1）で全件 `Passed` と、P16 の patch（今の bytes）を当てた run で名指しの test が赤になることを B の範囲で確かめてよい（判定の証拠は次の判定 C が取る） |

- **後続スライスの入力:** なし。

**P11 の読み（担当が確定。合否の条件は変えない）**

- 赤と読む。判定定義の条件は「名指しの test が赤」で、§5 の「限定 filter は名指しの test の class」はその観測の手順である。凍結した class filter の run（`jc/P11/`）は XML を作らずに止まった（25 分、unity.log は `Executing IPrebuildSetup` の後に test の行が無い）。同じ patch（`jc/patches/P11/applied.diff` と `jc/patches/P11-named/applied.diff` は comment の行の文字化けの表示を除いて同じ。`src` と run の `P11.patch` は同じ bytes）、同じ head で名指しの test 1 件だけを流した run（`jc/P11-named/`）で、`Install_FromTheMainThread_DoesNotNeedTheMainThread` が `Failed`、message は「The install read transport.json on a thread with a synchronization context」で、言明の誤り（同期 context の上で install を始める）をその test の仕組みどおりに捉えている。class の run が止まったのは、同じ class の実 installer の test が、`Task.Run` の無い install を main thread の同期 context の上で始めて polling で待ち、installer の継続が main thread へ戻れずに待ち合ったからと読む（言明の誤りそのものの結果で、検出の欠けではない。どの test で止まったかは log に無く、確かめていない）。filter を名指しの test に絞ったのは観測の手順の変更で、赤の条件を緩めていない。
- 観測（阻害ではない）: この種の誤りが実際に入ると、class の run と全回帰は赤ではなく止まる。凍結条件は他の test が止まらないことを求めていないので、指摘にしない。

**既知の失敗の受容（`flow.md` の 4 条件）**

- **X1・X-BuildSmoke の step の `failed`（CS8773 × 57）: 受容する。** (1) XML は両方 `Passed` で、S4-2 の AC17・AC2 の機械の項目は test の assert が見ている。step の failure は「C# のコンパイルエラーを検出しました」だけで、Player の build は成功し X-LaunchPlayable・X-LaunchSmoke・X3 と Y の全 case がその Player で走った。製品の compile の失敗ではない。(2) base `1005965f` の X1（`s42-jc-base-x1.zip`、同じ driver・同じ PC・同じ Unity）と head の (code, file, 行, 列, message) の集合が一致（`jc/x1-cs-signature-head-vs-base.txt`、head だけ・base だけ 0）。`git diff 1005965f 8212a9e4 -- unity/Assets/SampleGame/InGame unity/Assets/SampleGame/OutGame` は空。(3) base の X1 は単独の case の run で同じ signature なので、順序・共有状態の影響ではない。(4) 既知の課題: [Content Directory build の実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md) の「test の中の Player の build と Project Auditor」（Project Auditor の post-build の監査が assembly を C# 9 で compile し直して `SampleGame.InGame`・`SampleGame.OutGame` で CS8773 を出し、step が `failed`・XML は `Passed`・Player の build は成功）。
- **Y14 の `Failed`（shader の compile の out of memory）: 受容しない。** (1) は満たすと読む: XML の failure は Unity の test framework の「Unhandled log message」（stack trace が空で、test の assert の失敗ではない）、test の output は別の base の Content Directory の build と install、上書きの build、record の保存まで進んでいる。record は `exitCode=1`、Player の log に `The overlay base record does not match the registered base (revision)`、probe に `Bootstrap UICommon:` の行が無い（S4-2 の AC3 の項目と合う）。しかし (2) を満たせない: Y14 の base の run も直前の検証の run も無く、同じ message は動作確認の X1（`5c53381c`、別の test）にしか無い。signature は test 名を含むので照合にならず、「このスライスは shader と build の経路を変えていない」だけでは `flow.md` の「base でも落ちる だけでは足りない」に当たる。よって Y14 は取り直す（下）。

**次の判定 C への入力（取り直しの範囲は次の判定 C の担当が `flow.md` の点検で決める。ここは今の証拠から言える事）**

- 限定 run: `D` が空でなければ取り直す（`flow.md` の手順 2）。
- patch: JC-1 の修正が `MainThreadInstallTrackerTests.cs` だけなら、P16 は名指しの test が変わるので取り直し（新しい名指しの test なら新規）。P17 は同じ file の既存の method・helper が変われば取り直し（点検 2）。それ以外の patch は点検 1〜4 を当てる（P11 は上の読みで `jc/P11-named/` を元の run とする）。
- driver: Y14 を取り直す（受容しなかったため。shader の compile の out of memory が環境の一時の要因なら、取り直しで `Passed` になりうる）。Y14 は Y の Player と X の build に依るので、`-Only` で要る前段を含めるかは次の判定 C の実行担当が driver で決める。他の case は、修正が driver の入力（E2E の test・driver・製品）に届かなければ再利用できる。
- 全回帰ゲート: 未実施（GO の後、最終の head で 1 回。§5 の revision 3 の実行条件）。

### 発見 C（3 回目、JC-1 の修正差分の確認、implementation head `5d2cff2f`）

- 入力: 引き継いだ commit `65dbfcfa`。読んだのは修正差分 `git diff 8212a9e4 5d2cff2f -- unity/`（`MainThreadInstallTrackerTests.cs` だけ）、§6 の「JC-1 の修正」、§7 の「判定 C（判断担当）」。開始の照合（HEAD・dirty・`5d2cff2f` が HEAD の祖先で差分が HANDOFF だけ・PR #273 の状態ブロック）は一致。`8212a9e4..5d2cff2f` の `docs` を除く差分はこの 1 file だけで、製品の code・AC の文言・§5 の patch の言明・test の名前は変わっていない。担当とモデル: Anthropic の Claude（1・2 回目の発見 C と同じ担当。B・判定 C とは別の session）。Unity は流していない（B の T1 と P16 を当てた run の記録を読んだ）。
- JC-1: **修正の形は指摘に応えている（P16 の赤の証拠は次の判定 C が取る）。** 名指しの test は 3 段になった。(2) は token を持つ製品の呼び手 `VerifyPlaySequence.RunAsync` に、token の取消の後も後片付けが終わるまで終わらない install の段を渡し、取消の時点で `baseline + 1`、後片付けの後に `Cancelled` と `baseline` を見る。判定 C の P16 の patch（`Track` に token を足し、`RunAsync` がそれを渡す）はここで「取消の時点では減らさない」が赤になる（B の P16 の run の記録と合う）。(3) は reflection で、数え手のどの member も `CancellationToken`・`CancellationTokenSource`（型引数・要素型の中も含む）を引数・field に持たず、private でない member が `Count`・`get_Count`・`IsBusy`・`Track`・``Track`1`` だけであることを縛る。これは凍結した D-9（数え手は「操作の Task を受け取り…終わった時に 1 回だけ減らす口だけを持つ」）と同じ形で、条件を足していない。口を変えずに Delivery の窓の側で `_cts` の取消で終わる包みを `Track` に渡す形は、P16 の言明（数え手の誤り）の外で、AC9・AC10 の構造の検索（`Prepare`・`ReceivePublished` は本体を数え手に渡す）が見る。
- 修正差分の新しい阻害の指摘: なし。待ちは `TaskCompletionSource` と token の登録への反応だけで、`Task.Delay`・`Thread.Sleep`・`[Timeout]` は無い。`#nullable enable` は残る。(2) の同期の読み（`RunAsync` の直後に install の段に居る、`SetResult` の直後に終わっている）は、同期 context を外した区間の中で `ConfigureAwait(false)` の継続が inline で走ることに依り、B の T1（3 件 `Passed`）と合う。(2) の finally は assert で落ちても操作を終わらせ、数を残さない。足した helper・入れ子の段は名指しの P16 の test だけが使い、P17 の名指しの test の method と既存の helper（`WhenCancelled`）は変わっていない（点検 2 の読みは次の判定 C が当てる）。
- 結論: 現在の問いを阻害する未解決の指摘は無い。判定 C へ渡す。取り直しの範囲は次の判定 C が `flow.md` の「限定 run と patch の run の再利用」の点検で決める（§7 の「次の判定 C への入力」と §6 の「JC-1 の修正」の同じ欄。Y14 の取り直しを含む）。全回帰ゲート: 未実施（§5 の revision 3 の実行条件）。

### 判定 C（実行担当、取り直し、implementation head `5d2cff2f`）

- 種別: 判定 C の実行担当（GO / NO-GO・受容・再利用の可否は判断しない）。入力: 引き継いだ commit `9e9bcfc9`（worktree `osm-d2j`、detached、clean）。開始の照合（HEAD が `9e9bcfc9`・clean・`5d2cff2f` が HEAD の祖先で `5d2cff2f..HEAD` の差分が HANDOFF だけ）は一致。担当とモデル: Anthropic の Claude（前の判定 C の実行担当と同じ session。B・発見 C・判断担当とは別）。subagent は使っていない。
- evidence: 判定 C の evidence bundle 2（`evidence stage`、48 file、task `s4-3d-2-jc`、ローカル固定済み（未昇格））。取得案内の所在は §0。別 process の fetch で 5 file の hash が原 file と一致した。再利用の候補の run は evidence bundle 1 のまま（写していない）。時刻は 2026-12-12（UTC）、Unity の run は全て直列。

**再利用の点検の事実（`flow.md` の「限定 run と patch の run の再利用」。扱いの決定は判断担当）**

- 元の head: 前の判定 C の run は全て worktree の HEAD `879c43a7` で取った（tree は `8212a9e4` と HANDOFF だけが違う。`git diff --name-only 879c43a7 5d2cff2f -- . ':!docs'` と `git diff --name-only 8212a9e4 5d2cff2f -- . ':!docs'` は同じ）。
- `D` = `git diff --name-only 8212a9e4 5d2cff2f -- . ':!docs'` = `unity/Assets/SampleGame/Tests/Editor/Build/MainThreadInstallTrackerTests.cs` の 1 file（numstat 116 追加・1 削除。`jc2/D.txt`）。製品の file は `D` に無い。
- 削除の 1 行は `UnfinishedOperation_StaysCounted_AfterItsTokenIsCancelled` の method の中の `try { UnfinishedOperationBody(); }`。追加は using 4 行（`System.Collections.Generic`・`System.Linq`・`System.Reflection`・`System.Runtime.CompilerServices`）、同じ method の中の行と doc comment、新しい private の member（`UnfinishedVerifyPlaySequenceBody`・`AssertTheTrackerTakesNoCancellation`・`MentionsCancellation`・入れ子の `CleanupAfterCancelStages`）。`FailedOrCancelledOperation_IsUncountedOnce` の method と既存の helper `WhenCancelled` の行は差分に無い（`diff-8212a9e4-5d2cff2f-nodocs.patch`）。他の test の file から、足した member と `MainThreadInstallTrackerTests` への参照は無い（`grep`）。
- 17 の patch はどれも `5d2cff2f` の tree に `git apply --check` が通った（同じ bytes）。patch が触る file（製品の 5 file）は `D` に無い。
- 修正の元の阻害の指摘 JC-1 の違反根拠は AC10（§7「判定 C（判断担当）」）で、AC10 の patch は P16・P17。

| patch | 受け入れ条件 | 名指しの test | run を取った head | 点検の事実 | この実行担当が取ったもの |
|---|---|---|---|---|---|
| P1・P2 | AC1 | `CompatibilityForAnotherIdentity_...` | `879c43a7`（tree = `8212a9e4`） | 1〜4 とも該当なし（名指しの test の file・入力は `D` に無い、違反根拠は AC10） | 取っていない（bundle 1 の `jc/P1/`・`jc/P2/`） |
| P3・P4・P13・P14・P15 | AC2 | §5 の表のとおり | 同上 | 同上 | 取っていない（bundle 1） |
| P5・P6 | AC3 | 同上 | 同上 | 同上 | 取っていない（bundle 1） |
| P7・P8・P12 | AC4 | 同上 | 同上 | 同上 | 取っていない（bundle 1） |
| P9・P10 | AC5・AC6 | 同上 | 同上 | 同上 | 取っていない（bundle 1） |
| P11 | AC5 | `Install_FromTheMainThread_DoesNotNeedTheMainThread` | 同上（元の run は判断担当の読みで `jc/P11-named/`） | 同上 | 取っていない（bundle 1） |
| P16 | AC10 | `UnfinishedOperation_StaysCounted_AfterItsTokenIsCancelled` | `9e9bcfc9`（tree = `5d2cff2f`） | 点検 2（名指しの test の method が変わった）・点検 4（AC10） | 取り直した（下） |
| P17 | AC10 | `FailedOrCancelledOperation_IsUncountedOnce` | `9e9bcfc9`（tree = `5d2cff2f`） | 点検 4（AC10）。点検 2 は上の差分の事実 | 取り直した（下） |

**機械検査（`5d2cff2f` と同じ tree）**: `pwsh tools/contract-audit.ps1` exit 0（`jc2/contract-audit.txt`）。

**判定必須の限定 run（取り直し、起点 filter）**: 前と同じコマンドで `-OutputRoot <worktree>\TestResults\jc2\limited`（09:45:47〜09:48:18）。見張り `watchExit=0`・`forcedStop=false`、step `status=passed`・`exitCode=0`、compile error 0、XML total 96・passed 96・failed 0・skipped 0・inconclusive 0、root `Passed`。§5 の 28 件は全て XML に在って `Passed`（`jc2/limited-required.txt`）。

**patch の run（取り直し）**: 同じ patch の file（bundle 1 の `jc/patches/src/P16.patch`・`P17.patch` と同じ bytes）、手順は前と同じ（`jc2/tools/run-patches.ps1`、class filter `^SampleGame\.Tests\.Editor\.Build\.MainThreadInstallTrackerTests\.`）。どちらも見張り `watchExit=0`・`forcedStop=false`、compile error 0、戻した後の tree は clean、HEAD 不変（`jc2/patches/series.jsonl`）。

| patch | class の total / failed | 名指しの test | 結果 | message |
|---|---|---|---|---|
| P16 | 3 / 1 | `UnfinishedOperation_StaysCounted_AfterItsTokenIsCancelled` | Failed | 「列の token の取消の時点では減らさない / Expected: 1 / But was: 0」 |
| P17 | 3 / 1 | `FailedOrCancelledOperation_IsUncountedOnce` | Failed | 「Expected: 2 / But was: 3」 |

**driver（Y14 の取り直し）**

- コマンド: `pwsh -NoProfile -Command "& ./tools/s42-player-overlay.ps1 -RunId jc2-y14 -Commit 5d2cff2f -Only @('X1','CopyToY','Y01','Y14','CleanupCache')"`（09:50:36〜10:14:06）。前段を含めた理由: Y14 は Y の最新の Player と、Y の run の cache に install された Player の base（`PlayerAndBase()`）を使い、前の run の cache は `CleanupCache` で消え、Y の既存の Player は CopyToY で写し直せない（同じ identity の写しを拒む）ので、X1（新しい Player）・CopyToY・Y01（install）を前に置いた。driver の exit 0、`quarantine` なし、5 case とも `base=ok`。run の後、X・Y の `git status --short` は空。原記録は `s42-jc2-y14.zip`、要約は `jc2/s42-jc2-y14-summary.txt`。
- X1: step `failed`・`exitCode=1`（failure は compile error だけ）、XML total 1・passed 1、`Passed`。CS8773 × 57 で、base `1005965f` の X1（bundle 1 の `s42-jc-base-x1.zip`）と (code, file, 行, 列, message) の集合が一致（`jc2/x1-cs-signature-jc2-vs-base.txt`）。既知の終了 stall で止めた（XML 10:03:52、停止 10:08:32、`jc2/stall-notes/`。`process.exitCode=0` は `Terminate` の値）。
- CopyToY: identity `20261212T095313856Z-b16f06cbe76f4359bc394a41e4bc25b9`。
- Y01: step `passed`・`exitCode=0`、XML passed 1。record `outcome=LaunchedWithoutOverlay`、`baseInstall=Installed`、`startup=Observed`、`cacheBefore=absent`、`cacheAfter=present manifestSha256=676ef4d5…dfc8`、`transportManifestSha256=676ef4d5…dfc8`、players 300→300・transport 254→254 で不変。Y の `transport.json` の `sha256sum` も `676ef4d51dd432a7d719995982adc29434734df8b4e3635698e68811c5b5dfc8`（`jc2/y01-transport-json-sha256.txt`）。
- **Y14: step `passed`・`exitCode=0`、Unity の終了コード 0、XML total 1・passed 1、`Y14_OverlayForAnotherBase` が `Passed`。** unity.log に `out of memory` の行は 0。停止はしていない。record: `exitCode=1`（Player）、notes `otherBaseIdentity=20261212T101205042Z-482251a2dfca4b97b93a3a9accd8a969`・`appliedPatch=ac12-uicommon.patch`・`overlayState=Built`・`directEnvironment=` に installed の pair と上書きの 3 key、Player の log に「[AppInit] AfterSceneLoad failed at stage 'register-content-directory': OneStarMaker.Runtime.BuildContent.ContentDirectoryException: The overlay base record does not match the registered base (revision」、`Bootstrap UICommon:` の probe は無い。
- driver の他の case（X2・X-LaunchPlayable・X-BuildSmoke・X-LaunchSmoke・X3・Y03〜Y13・Y15〜Y17）は取り直していない（bundle 1 の `s42-jc-1.zip`。`D` は driver の入力（製品・E2E の test・driver）に無い）。

**未実行・判断していないもの**: 再利用の扱いの決定、GO / NO-GO、受容。全回帰ゲート: 未実施（GO の後、最終の head で 1 回、§5 の revision 3 の実行条件）。

### 判定 C（判断担当、取り直し、implementation head `5d2cff2f`）

- 種別: 判定 C の判断担当。入力: 引き継いだ commit `1ae06ded`（worktree `osm-d2k`、detached、clean）。開始の照合: HEAD は `1ae06ded`、`5d2cff2f` は HEAD の祖先で `5d2cff2f..HEAD` の差分は HANDOFF だけ、§0 の implementation head と一致。evidence bundle 2 を fetch した（status passed、期待 packageSha256 と一致）。bundle 1 は前の判断で取得済みの物を読んだ。Unity は流していない。
- 担当とモデル: Anthropic の Claude（前の判定 C の判断担当と同じ session。B・発見 C・判定 C の実行担当とは別）。subagent は使っていない。
- **判定: GO。** AC1〜AC10 を全て満たし、判定必須の test は `5d2cff2f` の限定 run の XML に在って `Passed`、誤った実装の patch の全てで名指しの test が赤（P1〜P15 は再利用、P16・P17 は取り直し）。JC-1 は閉じた。

**再利用の扱い（`flow.md` の「限定 run と patch の run の再利用」）**

- `D` = `git diff --name-only 8212a9e4 5d2cff2f -- . ':!docs'` = `unity/Assets/SampleGame/Tests/Editor/Build/MainThreadInstallTrackerTests.cs` だけ（自分でも git で確かめた。numstat 116 追加・1 削除）。test の側の file だけなので、手順 4 は「4 点を満たした patch を再利用する」。元の run の head は `879c43a7`（tree は `8212a9e4` と HANDOFF だけが違う）で、`879c43a7` を起点にしても `D` は同じ。
- 点検 2 の読み: 削除の 1 行と、method の中の追加の行は `UnfinishedOperation_StaysCounted_AfterItsTokenIsCancelled`（P16 の名指しの test）の中に在り、この test は変わった。他の追加は file の先頭の using 4 行、P16 の test の doc comment、新しい private の member（`UnfinishedVerifyPlaySequenceBody`・`AssertTheTrackerTakesNoCancellation`・`MentionsCancellation`・入れ子の `CleanupAfterCancelStages`）で、どれも P16 の test だけが使う（他の file からの参照は無い。`grep` で確かめた）。`FailedOrCancelledOperation_IsUncountedOnce` の method と既存の helper は差分に無いので P17 の名指しの test は変わっていない。ただし点検 4（JC-1 の違反根拠が AC10）で P17 は取り直しに当たる。
- 限定 run は手順 2 のとおり取り直した物（bundle 2 の `jc2/limited/`）を使う。

| patch | 受け入れ条件 | 名指しの test | run を取った head | 扱い | 理由 |
|---|---|---|---|---|---|
| P1・P2 | AC1 | `PlayerOverlayLaunchTests.CompatibilityForAnotherIdentity_...` | `879c43a7`（tree = `8212a9e4`） | 再利用 | 点検 1: patch の file（製品）は `D` に無い。点検 2: 名指しの test の file は `D` に無い。点検 3: `D` の file は名指しの test の基底・SetUp・共有の helper・data・asmdef でなく、runner・`Packages/`・`ProjectSettings/` も無い。点検 4: 違反根拠は AC10。手順 4: `D` は test の側だけ |
| P3・P4・P13・P14・P15 | AC2 | `PlayerOverlayStartupObserverTests` の §5 の test | 同上 | 再利用 | 同上 |
| P5・P6 | AC3 | `PlayerOverlayLaunchTests` の §5 の test | 同上 | 再利用 | 同上 |
| P7・P8・P12 | AC4 | `PlayerOverlayLaunchTests` の §5 の test | 同上 | 再利用 | 同上 |
| P9・P11 | AC5 | `PlayerBaseInstallTests` の §5 の test | 同上（P11 は前の判断の読みで `jc/P11-named/`） | 再利用 | 同上 |
| P10 | AC6 | `PlayerBaseInstallTests.CancelDuringTheWait_...` | 同上 | 再利用 | 同上 |
| P16 | AC10 | `MainThreadInstallTrackerTests.UnfinishedOperation_StaysCounted_AfterItsTokenIsCancelled` | `9e9bcfc9`（tree = `5d2cff2f`） | 取り直し | 点検 2（名指しの test が変わった）・点検 4（AC10）。同じ bytes の patch で、class 3 件中、名指しの test だけ `Failed`（「列の token の取消の時点では減らさない / Expected: 1 / But was: 0」）。`jc2/P16/` |
| P17 | AC10 | `MainThreadInstallTrackerTests.FailedOrCancelledOperation_IsUncountedOnce` | `9e9bcfc9`（tree = `5d2cff2f`） | 取り直し | 点検 4（AC10）。同じ bytes の patch で、class 3 件中、名指しの test だけ `Failed`（「Expected: 2 / But was: 3」）。`jc2/P17/` |

**AC ごとの読み（前の判断からの変化だけ）**

- AC1〜AC6・AC9: 前の判断のとおり満たす。限定 run（`jc2/limited/`）は step `status=passed`・`exitCode=0`、XML total 96・passed 96・failed 0・inconclusive 0、root `Passed`、§5 の 28 件は全て在って `Passed`（`jc2/limited-required.txt`）。`D` は §3 の file だけ。
- AC10: 満たす。限定 run で数え手の 3 件と `TrackedUnfinishedInstall_...` が `Passed`、P16・P17 の名指しの test が赤。test の (3)（reflection で数え手の口が token・取消を受け取らず、private でない member が `Count`・`IsBusy`・`Track` だけ）は凍結した D-9 の「口だけを持つ」と同じ形で、条件を足していない（発見 C の 3 回目の読みと同じ）。
- AC7: 満たす。前の run（`s42-jc-1.zip`）の Y01 に加え、取り直しの Y01（`s42-jc2-y14.zip`、新しい Player `20261212T095313856Z-...`）でも `baseInstall=Installed`・`startup=Observed`・`cacheBefore=absent`、`cacheAfter` の manifest の SHA-256 と transport の `transport.json` の `sha256sum`（`jc2/y01-transport-json-sha256.txt`）が `676ef4d5…dfc8` で一致、players・transport は不変。
- AC8: 満たす。Y14 は取り直しで step `passed`・`exitCode=0`、Unity の終了コード 0、XML `Passed`、unity.log に `out of memory` 0。record は Player の `exitCode=1`、Player の log に `The overlay base record does not match the registered base (revision)`、`Bootstrap UICommon:` の probe が無い（S4-2 の AC3）。前の Y14 の失敗は受容していないので、受容は無い。他の case は `s42-jc-1.zip` を再利用する（`D` は driver の入力（製品・E2E の test・driver・Player の build）に届かない）。取り直しの X1 の step の `failed` は CS8773 × 57 だけで、base の X1 と signature の集合が一致する（`jc2/x1-cs-signature-jc2-vs-base.txt`）。前の判断の受容（4 条件、既知の課題は CONTENT_DIRECTORY_BUILD_FACTS.md の Project Auditor の項）をこの run にも当てる。X1 の既知の終了 stall の停止は `jc2/stall-notes/` に在る。
- 受容した失敗: X1・X-BuildSmoke の CS8773（前の判断）と、取り直しの X1 の同じ CS8773。それ以外は無い。
- 阻害する指摘: なし。後続スライスの入力: なし（前の判断の P11 の観測は阻害でなく、入力にしない）。
- 全回帰ゲート: 通過（`5d2cff2f`。下の「全回帰ゲート」）。

### 全回帰ゲート

- 状態: 実行担当の記録（通過かどうかの読みは判断担当・進行役。実行担当は失敗の受容を判断しない。今回は受容が要る失敗は無い）。
- 担当とモデル: Anthropic の Claude（判定 C の実行担当と同じ session。実装の session ではない）。引き継いだ commit `bd78344c`（worktree `osm-d2j`、detached、clean。`5d2cff2f..bd78344c` の差分は HANDOFF だけ）。開始の前に、この checkout の project を開いている Unity（Editor・batch）が無いことと `unity/Temp/UnityLockfile` が無いことを確かめた。外部実装レビューは頼んでおらず、PR #273 に 02:33 以降の新しいコメント・レビューは無い（進行役が確かめた）。
- 流した head: `5d2cff2f`（最終の head）。
- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -WithGraphics -OutputRoot <worktree>\TestResults\gate`（`-Filter` なし。sandbox 外）。
- 所要時間: 見張りの 2026-12-12 10:21:10〜11:10:58（UTC、約 49 分 47 秒）。step の `durationMs` 2974632（約 49 分 35 秒）、Unity の process 10:21:12〜11:10:45、XML の `duration` 2931.7 秒（10:21:45〜11:10:37）。
- step（今回の invocation `9011a358-9505-4587-a948-38320cf67988`）: `status=passed`・`exitCode=0`、`failure` 空、`filter` 空、`withGraphics=true`、`process.exitCode=0`、compile error 0。Unity 6000.6.9f1。
- XML: total 4072・passed 4022・failed 0・inconclusive 0・skipped 50、root の result `Passed`。skipped 50 の内訳の先頭は `OneStarMaker.Tests.Editor.ContentUnits.*Cases`・`OverlayFromLocalEditsR8Tests` 等（見張りの summary の `nonPassedCases`）。
- 終了: 自然終了。見張り `watchExit=0`・`watchReason=runner-exited`、`forcedStop=false`、`stallNote` なし、runner の終了コード 0（XML の完成 11:10:42 の 15 秒後に見張りが終わった）。止めていないので stall-note は無い。
- 受容した失敗と結んだ既知の課題: なし（failed 0・inconclusive 0）。
- 原記録: XML・unity.log・step.json と見張りの summary・launcher.json・標準出力は、判定 C の bundle とは別の evidence（task `s4-3d-2-jc`、`evidence stage`、9 file、ローカル固定済み（未昇格））。取得案内は git 管理外の取得案内の置き場の `s4-3d-2/s43d2-gate-evidence-guide.md`。

## 8. Phase C'

未着手

## 9. Phase D

リポジトリルートの `.agents/skills/osm-workflow/references/review-evidence.md` の「Phase D の保存・引渡し確認」に従う。以下は公開可能な要約だけを記録し、内部台帳や機微な path をこの tracked 文書へ転記しない。実際の取得案内は次の担当が利用できる既存の引渡し先に残す。

- 担当: Anthropic の Claude。進行役が起こした subagent（worktree `osm-d2j`、detached）。開始時に、渡された引き継ぐ commit `2e4ac76d` と HEAD の一致、作業ツリーが clean、implementation head 欄の `5d2cff2f` が HEAD の祖先である事を確かめた。読んだ範囲は §0・§5 の検証経路・§6 の動作確認・§7。
- C / C' の突き合わせ: 対象外（`risk: normal` で C' を省いた。§5）。
- 外部実装レビュー: 頼んでいない（§0）。owner は「外部レビュー blocker なし」とした（下のマージ判断）。
- 全回帰ゲート: `5d2cff2f` で通過（§7）。この Phase D の差分は本書と文書（`docs/`、`unity/Assets/Docs/`）だけで、全 EditMode の実行の入力に届かない。次の削除の commit は本書を削除するだけである。ゲートは流し直さない。
- マージ判断: owner がマージを決めた（2026-12-12、会話の指示「外部レビュー blocker なし。Phase D blocker なし。マージして後始末して」）。マージと task の終了は進行役が行う。
- 必要な Evidence の保存・取得・必須内容の閲覧確認: 確認済み（2026-12-12、Phase D の担当）。どれも task `s4-3d-2-jc`、ローカル固定（未昇格）。非仮想化の pwsh の `evidence inspect` で 3 artifact が全て `staged`・`locality` `local` で、各取得案内の期待 packageSha256 と一致する事を確かめた。Unity の再テストはしていない。
  - 再利用した確認（同じ bundle の確認結果。Phase D の規則）: 判定 C の evidence bundle 1（`8212a9e4`、242 file）と bundle 2（`5d2cff2f`、48 file）、全回帰ゲートの原記録（`5d2cff2f`、9 file）。どれも作成した担当が別 process の fetch で status passed と必須の file の hash の一致を取得案内に記録済みで、bundle 1・2 は判定 C の判断担当も fetch して期待 packageSha256 の一致を確かめた（§7）。
  - この Phase D で固定した物: なし。判定の入力は全て上の bundle に在り、判定 C の判断（再利用の扱いの表、AC ごとの読み、P11 の読み、既知の失敗の受容）と発見 C の所見は本書の §7（git 履歴）と PR #273 に在る。発見 C は bundle を作らず commit で固定した（§7）。
  - 採用していない生の run（保存しない）: Phase B の T1 等の run（B の worktree の ignore される置き場）と動作確認の run（検証用の checkout Y の ignore される置き場、`d2o-oc-1`）。判定 C はどちらも入力にしておらず、値は §6 に在る。
  - 昇格しない理由: 読み手は同じ PC・同じ Windows ユーザーの session と owner で、Cloud・別 host の読み手も owner の昇格の指示も無い。保持は Storage の条件（task の終了 + 30 日）。
  - Evidence の日次清掃 job: 非仮想化の pwsh で `evidence schedule status` を流し、`failed`・`scheduler-identity-mismatch` だった。この確認では直さない（下の未完了事項）。task の状態は `active/end-not-recorded`（version 1、配送待ち 0）。
- 取得案内の引渡し確認（削除予定 worktree だけに残さない）: 確認済み。取得案内 3 個（判定 C の bundle 1・2、全回帰ゲート）が、repo の外の取得案内の置き場（この slice の worktree の外で、worktree の削除で消えない）に在る。どれも reference・期待 packageSha256・base / head・用途・task・保持条件・locality `local`・取得の手順・読み戻しの結果を持つ。reference と hash の実値は案内だけに置き、本書へ写さない。
- harvest: 済み（2026-12-12、この commit）。35 章の契約と README の「試す」6 は Phase B が実装と一緒に書いたので、判定の実測と観測だけを足した。契約を緩める読みは足していない。
  - 35 章「遊べる Player に上書きを重ねて起動する」: 「実測（S4-3d-2 の判定）」を足した（Y01 の base の install と digest の一致、Y03 の不変、Y14 の拒否、誤った実装 17 件の検出、P11 の型の誤りで class の run が止まる観測、shader の compile の `out of memory` の観測、確かめていない事）。
  - README の「試す」6: Phase B の記述（base の install、取消、Player と transport を一緒に写す事）が 35 章と合う事を確かめ、変えていない。
  - program: §8 の S4-3d-2 の行を完了に替えて本書への link を外し、§5.3 に「遊べる Player の入口の欠陥 2 件と base の install」、「S4-2 から移送した入力」の (1)(2) と「S4-3c から移送した入力」の S4-3d の (4) に S4-3d-2 が閉じた事、「S4-3c-5 から移送した入力」の全回帰ゲートの行に `-WithGraphics` のゲートの観測、「S4-3d-2 から移送した入力」（閉じた入力と観測 3 項。後続スライスの入力は無い）を足した。
  - 移さなかった物: §2.5 の設計の判断・§5 の誤った実装の表・§7 の再利用の表と AC ごとの読みは判定と経緯の記録で、git 履歴と bundle に在る。判定 C の patch・連続 run の script は repo に足しておらず、bundle に収録済み。
- 削除確認: 本書は次の commit で削除する（harvest の後）。tracked の文書から本書への link は program の §8 の S4-3d-2 の行の 1 か所だけで、この commit で外した（grep で残りが無い事を確かめた）。
- 通常の task 終了・後始末の状態と未完了事項: Phase D の担当は push・PR の更新・マージ・`workflow-task.ps1 end`・後始末をしていない（進行役が行う）。未完了事項（実装・マージの状態と分けて書く）:
  - 進行役: push、PR #273 の状態ブロックと本文の更新、マージ、task `s4-3d-2-jc` の通常の終了（owner の指示を Decision とする）、依頼範囲の作業領域の後始末（この worktree の `TestResults/`、B・動作確認・判定 C の worktree と検証用の checkout の run。判定の入力は bundle に収録済み）。
  - owner: Evidence の日次清掃 job の `scheduler-identity-mismatch` の処置（Artifacts README「自動清掃」の切替手順）。処置するまで、日次清掃が期待どおり走っている事は確かめられていない。
  - Evidence: bundle は全てローカル固定・未昇格。保持は task の終了 + 30 日。
