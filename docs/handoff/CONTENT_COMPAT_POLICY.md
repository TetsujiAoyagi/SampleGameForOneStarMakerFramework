# Unity の版の違いを拒まずに知らせ、改行の違いで Player の入力の指紋を食い違わせない（S4-3b-3、Phase A）

program [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-3b-3 の行のスライス HANDOFF。中身は program の「Unity 6000.6.9f1 への更新から移送した入力」の S4 の項目（受け入れ版の literal）と、「S4-2 から移送した入力」の S4-3 の項目のうち Player の入力の指紋と改行を正とする。

## 0. メタデータ

- type: `slice`
- status: `C`（判定 C が GO。2026-12-15。§7「判定 C」。次は証拠の監査（`risk: high`）。A3 凍結版は revision 3）
- branch: `claude/s4-3b-3-compat-policy`
- implementation base commit: `51489807`（develop。A1 を始めた時点。PR #288 のマージ）
- implementation head commit: `1f607335`
- A3 凍結記録（承認者・日付・対象 revision・承認の根拠）: TetsujiAoyagi、2026-12-15、revision 3。根拠: PR #292 の外部計画再レビュー（2026-12-14、revision 2 に GO）と、DR-6 の絞り込みと凍結の owner の承認（2026-12-15）
- risk: `high`（program の行の `normal` から上げた。理由: 公開 API の引数を消す（`ContentInstallRequest`・`ContentAcquisitionRequest`・`ContentUnitAcquisitionRequest`・`ContentCompatibilityEnvelope` の Unity の版）こと、失敗時に拒む契約（fail-closed）を緩めること、`ContentCompatibilityRule` の判定の結果を変えること）
- owner: TetsujiAoyagi
- created: 2026-12-15
- expires: 2027-01-31
- harvest to: [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)（互換の判定の順と事実、登録の Warning、まだ保証しないこと）、[18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md) §4「配信用 transport の公開境界」、[35 章](../../unity/Assets/Docs/Architecture/35-declared-play-path.md)「Player の入力の指紋」、[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（改行の実測）、program §8 の行と「移送した入力」の該当の項目
- Phase A snapshot の取得案内・状態（必要な場合）: 不要（Git 外の補助 file を A2 に渡さない）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 判定 C の evidence bundle 1（task `s4-3b-3-compat-policy`、127 file。判定 C の読みを含む）はローカル固定済み（未昇格）。取得案内は git 管理外の取得案内の置き場の `s4-3b-3-compat-policy/s43b3-judge-evidence-guide.md`（main checkout の置き場）。判定 C の判断担当が別 process の fetch と必須 file の閲覧を確かめた。別 session の取得の確認は未実施
- C' blind bundle の取得案内・状態: 独立レビュー用（固定差分 `1de8d7d7..62430368`、T0・T1）はローカル固定済み（未昇格）。取得案内は独立レビューの起動指示にある（task `s4-3b-3-compat-policy`）。証拠の監査用（判定 C の evidence bundle 1 から判定 C の読みを除いた物、125 file）はローカル固定済み（未昇格）。取得案内は同じ置き場の `s4-3b-3-compat-policy/s43b3-cprime-audit-guide.md`（所見を含まない）。判定 C の判断担当が別 process の fetch を確かめた
- 引継ぎ票（2026-12-15、判定 C の GO の出口）: 次は証拠の監査（C' の後半。[phase-c-prime.md](../../.agents/skills/osm-workflow/references/phase-c-prime.md)）。担当は実装・発見 C・判定 C・独立レビューに関わっていない新しい session。入力は所定の blind 入力だけ: 凍結した Phase A、所見を含まない Phase B の結果、§8 の C' 用決定記録（版 1）、独立レビュー（1 巡目・2 巡目）の入力と同じ固定差分と T0・T1、証拠の監査用 blind bundle（§0 の C' blind bundle の欄。判定 C の run の原出力・patch・T3 の記録・`1de8d7d7..1f607335` の完全 diff）。読む範囲: HANDOFF は読まない（C' の規則）。必要な権限: Artifact Storage の fetch（sandbox 外の非仮想化の pwsh）。Unity の再実行は必須にしない。停止規則: 阻害の指摘は B へ戻す。証拠の監査が PASS なら、進行役が判定 C と証拠の監査の所見を突き合わせ、全回帰ゲート（最終の head で `-WithGraphics` の空 filter を 1 回）へ進む。引き渡さないもの: 発見 C・判定 C の所見と結論（§7、判定 C の evidence bundle 1、PR のコメント）を証拠の監査に渡さない。

## 1. 目的と対象外（A0）

- 目的: OSM の利用者が Unity を上げても、別の Unity で作った content を、OSM が独自の互換の判定で止めずに使えるようにし、版が違うことは必ず知らせる。OSM が保証できるのは自分の形式の解釈と bytes の一致だけなので、解釈できない形式と一致しない bytes は今のまま拒む。また、同じ commit の project なら、checkout の改行の設定が違っても、遊べる Player の入力の指紋が食い違わないようにする。
- 利用者: (a) OSM で content を build・publish・取得・登録する host の開発者（Unity を上げる人を含む）。(b) 手元の編集を上書きにして遊べる Player で確かめる開発者（CI など別の checkout で build した Player を使う人を含む）。
- owner の方針（2026-12-15、前の session で合意。補正 3 点を含む）:
  - Unity の版の違いは受け入れる。OSM が独自に Unity の互換性を制限しない。実際に使えるかは Unity に委ね、使えずにエラーになるのは利用者の責任。「互換性を保証しないことと、使うのを禁止することは別」。
  - 版の違いは記録し、通知する。Unity の版の違いは native crash や黙った誤読みとして出ることがある（例: UUM-150973 は最初の content load で Player が落ちる）。manifest に記録するだけでなく、登録の時に版が違えば、build と実行の版を Warning で log に出す。拒否はしない。
  - Unity の Content の登録・ロードの失敗は、そのまま失敗として通知する。
  - OSM の transport の形式は、解釈できるものだけ受け入れる。`version`・`rootSchemaVersion`・`playerConfigSchemaVersion` は拒否する側に置く。前方互換は、既存の index の欄と同じく「任意の欄を足す、版の番号が変われば拒否」とする。
  - Content のハッシュが一致しなければ拒否する（`IntegrityMismatch`）。
  - Git の改行の違いは互換の判定に影響させない。対象は Player の入力の指紋（bytes の SHA-256）。OSM は framework で、利用者の repo の `.gitattributes` を当てにできないので、正規化は指紋の側で行い（text の file は CRLF を LF にしてから hash する）、自 repo の `.gitattributes` は補助に留める。
  - 保証の範囲（2026-12-15、外部計画レビューへの決定。DR-1〜DR-5）: このスライスは、ほとんど保証しない。test は「誤った実装が GO になる」反例を落とす分だけにし、判定 C で軸ごとに答えが出せる範囲に絞る。保証しない事は §2.5 に列挙する。
- 対象外:
  - 別の Unity で作った content が実際に読めるかの保証と、その実機の確かめ（Unity の責任。owner の方針）。
  - Editor の上書きの build の再利用の鍵（`ContentOverlayReuse.ComputeKey`）に Unity の版が入っていること。これは build の再利用で、受け入れの判定ではない（版を上げれば上書きを作り直すのは正しい）。
  - 自 repo の `.gitattributes` に `*.json` などの `eol=lf` を足すこと（補助に留めるという方針。足すと既存の file の再正規化が要り、指紋の正規化だけで問いに答えられる）。
  - Player の入力の指紋を SampleGame から OSM へ移すこと（下の現況のとおり、指紋は SampleGame の Editor にある）。
  - CI で Player を build して取得する経路そのもの（program の S4-3 の入力。このスライスは指紋が改行で食い違わないことだけを答える）。
  - `ContentCacheDamage` の Foreign の判定の規則（receipt の版・未知の target）。
  - SampleGame の遊べる Player の入口が、Editor の Unity と Player を build した Unity の違いで止まること。`ProjectSettings/ProjectVersion.txt` が Player の入力の指紋に入る（`PlayerInputFiles.cs:28`）ので、版が違えば `PlayerInputDiffers` で止まる（`PlayerOverlayLaunch.cs:154-158`）。これは「Player の exe に焼き込んだ入力と手元が同じか」という SampleGame の入口の判定で、OSM の content の互換の判定ではない（A2 の F8）。
  - 署名の無い directory の登録（`ContentDirectorySession.Register`、`AbstractApplicationInitializer.cs:885`）。版を記録していないので Warning の対象にならない（A2）。
  - 版の違いの通知を build・publish・取得の段で出すこと（owner の方針は登録の時。使われる時に 1 回知らせれば足りる）、通知のための UI・DebugStudio の表示・Telemetry の経路。
- 現況（develop `51489807`。読んだ code の行は同じ commit）:
  - **受け入れ版の literal:** `ContentManifestValidation.SupportedUnityVersion = "6000.6.9f1"`（`ContentManifestValidation.cs:15`）。`Validate` は版を 2 段で照合する: literal との照合（`:134`。`rootSchemaVersion != SupportedRootSchemaVersion` と同じ `if` で、同じ文 `Manifest is not compatible with this runtime.`）と、要求の `request.UnityVersion` との照合（`:142`。`rootSchemaVersion` と同じ `if`）。どちらも `CompatibilityMismatch`。
  - **要求の Unity の版の出どころ:** Editor の host（`ContentAcquireLauncher`・`ContentDeliveryWindow`・`VerifyPlayLauncher`・`PlayerOverlayLaunch`・`SampleGameUnitPlayProbe`）は `Application.unityVersion` を渡す。単位の取得（`ContentUnitSupply.cs:346,406`、`ContentUnitAcquisition.cs:388`）は索引の `index.UnityVersion` を渡すので、`:142` は単位の manifest と索引の一致だけを見る。`InstalledRevisionVerifier.ReadVerifiedManifest`（`:126-127`）は要求に literal を入れて `Validate` を呼ぶ。要求の Unity の版を照合以外に使う所は無い（`ContentUnitAcquireStep.cs:141` は受け渡しだけ）。空白の版を落としているのは literal との照合と、要求の型の constructor の `IsNullOrWhiteSpace`（`ContentAcquisitionTypes.cs:56`、`ContentUnitAcquisition.cs:21`）だけで、`ValidateRequiredFields`（`:26-31`）と索引の検証は欄が文字列であることしか見ない（A2 の F2）。
  - **候補の選択（要求時解決）:** 使われている（登録済みの route は host の述語なしで規則を作る。`RegisteredDirectoryRoute.cs:159,180`。述語を足す口は `ContentCompatibilityRule` の constructor だけ）。`RegisteredDirectoryProvider`（`:79` は検証で読んだ manifest の版、`:96` は上書きの root の記録の版）と `RegisteredUnitsProvider`（`:123` は索引の版）が `ContentCompatibilityFactKeys.EngineVersion` の事実を候補に入れ、`RegisteredDirectoryRoute`（`:152,173`）が互換の基準 `ContentCompatibilityEnvelope` の `EngineVersion` に literal を入れる。`ContentCompatibilityRule.EvaluateEngineAndSchema`（`:213-242`）は事実が無ければ `EngineVersionMissing`、基準と ordinal で違えば `EngineVersionMismatch` で採らない。よって `Validate` の 2 段だけを外しても、版の違う候補は解決で拒まれる。上書きの候補の版は、上書きを build した Editor の版（`BuildContentOverlayBase.UnityVersion`）である。
  - **登録:** 検証済みの content の native の登録は `ContentDirectorySession` の `RegisterVerified`・`RegisterVerifiedWithOverlay`・`RegisterVerifiedUnits` を通る（呼び手は `AbstractApplicationInitializer.cs:882-884` と `ContentUnitStartup.cs:341`）。単位の session に上書きの層を後から足す口 `AppendOverlayInSection`（`ContentDirectorySession.cs:317-336`、呼び手は `ContentUnitStartup.cs:385`。native の失敗は例外でなく結果で返す）と、同じ索引の単位を足す `AppendUnitsInSection` もある。登録の時に Unity の版を見る所は無く、log も無い（上書きの登録の時だけ `Debug.Log` の行がある）。BuildContent の warning は `UnityEngine.Debug.LogWarning` を直接使う（`ContentUnitSupply.cs:569`）。
  - **cache:** `CompatibilityMismatch` で拒まれた installed revision は `ContentCacheDamage` で `Foreign`（消さず、使わず、次の機会に判定し直す。`ContentCacheDamage.cs:22,87`）。よって 6000.6.0f1 で作った installed revision は消えずに残っていて、版の照合を外すと再び検証を通る。これは意図した結果（owner）。
  - **形式の版:** `version != 1`・`product != "OneStarMaker"`・`playerConfigSchemaVersion != 1` は `Unsupported transport protocol.`（`:132-133`）。必須の欄は `ValidateRequiredFields` が見て、知らない欄は拒まない（`RequireFields` は在るかだけを見る。索引の欄の注記 `:34-35`）。単位の索引は `version != 1` を `UnsupportedVersion` で拒み、`unityVersion` は必須の欄で照合しない（`ContentRevisionIndex.cs:252-262`）。
  - **Player の入力の指紋:** SampleGame の Editor の `PlayerInputFiles.Collect`（集めて file ごとに bytes の SHA-256、`PlayerInputFiles.cs:111-116`）と `PlayerCompatibility`（規則・指紋・比較）にある。OSM の framework には無い。遊べる Player の build が `player-compat.json`（`schemaVersion` 1）を書き、上書きの入口 `PlayerOverlayLaunch` の (4)（`:150-162`）が手元の指紋と比べ、違えば `PlayerInputDiffers` で止める（上書きを作らない）。**指紋の食い違いは記録ではなく拒否である。** 記録の `schemaVersion` が 1 でなければ `FromJson` が投げ、入口は `NoPlayablePlayer`（Player を build し直す案内つき）で止める（`PlayerCompatibility.cs:115-125`、`PlayerOverlayLaunch.cs:124-129`）。
  - **改行の実測（2026-12-15、A1、この PC）:** commit `51489807` を `git clone --shared` で 2 つ作り、片方を `core.autocrlf=false`、片方を `true` で `unity/ProjectSettings`・`unity/Packages`・`unity/Assets` を checkout した（LFS は取らない）。tracked の 7537 file のうち 171 file の bytes が違った。指紋の集合に入りうる file（`ProjectSettings/`、`Packages/manifest.json`・`packages-lock.json`、`Resources`、`StreamingAssets`）で違ったのは `Packages/manifest.json`・`Packages/packages-lock.json`・`ProjectSettings/ProjectVersion.txt`（指紋に入る）と `ProjectSettings/SceneTemplateSettings.json`（Editor の設定で指紋から除く）の 4 つ。`ProjectSettings/*.asset` と `.meta` は `.gitattributes` の `unity-yaml`（`eol=lf`）で両方とも LF だった（program の「`ProjectSettings/*.asset` などの改行を固定していない」は今の `.gitattributes` と合わない。違うのは `.json` と `.txt`）。render pipeline の閉包は Unity が要るので集めていないが、`unity/Assets` の全 tracked file を比べたので、閉包に入る file もこの 171 の中にしか無い。「NUL を含まない file だけ CRLF を LF にしてから SHA-256」の規則を python で当てると、7537 file 全てで 2 つの checkout の hash が一致した（違いは 0）。今の PC の repo は `core.autocrlf=true`。
  - **1 つの checkout の改行を変える手順の実測:** `autocrlf=true` の checkout で上の 3 file を消し、`git -c core.autocrlf=false checkout -- <3 file>` で取り出すと LF になり、`git status --porcelain` は空だった（判定 C の T3 の手順の素材。§5.3。消さずに `checkout -- <file>` だけでは、stat の一致する file は書き直されない）。
  - **並行の S4-3b-4（branch `claude/s4-3b-4-lan-reconnect`、Phase B を終えた時点 `87d22626`）:** `ContentAcquisition.cs`・`ContentAcquisitionTypes.cs`・`ContentUnitAcquisition.cs`・`ContentUnitSupply.cs` と、その test を変えている。program §8 では S4-3b-3 の行（349 行目）の直後に S4-3b-4 の行を足すので、Phase A では S4-3b-3 の行を編集しない（同じ hunk になる）。
- 未決事項（A0）: なし（owner の方針で大筋が決まっている）。

## 2. 意思決定と受け入れ境界（A1）

### 2.1 理想の形と、そこからの距離

| 持ち手 | 理想の形 | 距離 |
|---|---|---|
| transport の検証（`ContentManifestValidation`） | 形式の版・product・欄の型・path・digest を拒む。Unity の版は記録として読むだけ | literal と要求の版で拒む（2 段） |
| install の要求の型（公開） | 呼び手は、何を取るか（digest・set・revision・target）と形式の版だけを渡す | 照合にしか使わない Unity の版を必須の引数にしている |
| 要求時解決の互換の規則（公開） | 形式（root schema）と identity を判定する。Unity の版の事実は候補に記録として残り、制限したい host は自分の述語で行える | 基準の版と違えば `EngineVersionMismatch` で採らない |
| 登録（`ContentDirectorySession`） | 版が違えば build の版と実行の版を Warning で出す。native の登録の前に分かる版は前に出す（native の crash でも残る）。拒まない。native の失敗はそのまま投げる | 版を見ない。知らせない |
| Player の入力の指紋（SampleGame） | 同じ commit なら checkout の改行の設定に依らず同じ指紋。実際の入力の変更は今のまま検出する | bytes の SHA-256 なので、`.json`・`.txt` の改行で食い違い、入口が止まる |

理想からの残りの距離（このスライスで詰めない。§2.5）: 通知は索引の版だけで、単位の manifest の版は見ない（DR-1）。上書きの root の版は native の登録の後にしか分からない（DR-2）。text と binary を NUL の有無で分けるので、NUL を含まない binary の CRLF と LF の違いを見逃す（DR-3）。

### 2.2 このスライスが答える問い

OSM が Unity の版の違いを理由に content の install・検証・解決・登録のどれも拒まず、版が違う登録では（native の登録が失敗しても）build と実行の版を Warning で知らせ、解釈できない形式と一致しない bytes は今のまま拒み、同じ commit の project なら `core.autocrlf` の違う checkout でも遊べる Player の入力の指紋が一致するか。

### 2.3 進める最低条件

#### 不変条件

- **I-1 一致しない bytes は使わない。** transport・receipt・content の file の digest が一致しない物は、install も登録もしない（`IntegrityMismatch`）。
  - 崩しうる経路: `Validate` の `:144-145`（manifest の digest）、`InstalledRevisionVerifier.ReadVerifiedManifest` の `:111-121`（receipt と transport の digest）と `VerifyTree`（content の file）。版の照合を外す編集が、同じ `if` や順序を崩して digest の照合を飛ばす。探索した境界: `ContentManifestValidation.Validate` の全体、`InstalledRevisionVerifier` の全体。未確認: なし（このスライスは digest の経路を変えない）。
- **I-2 解釈できない OSM の形式は受け入れない。** transport manifest の `version`・`product`・`playerConfigSchemaVersion`・`rootSchemaVersion`、単位の索引の `version`、`player-compat.json` の `schemaVersion` が、読み手の知る値でなければ拒む。知らない欄が足されていても、版の番号が同じなら受け入れる。manifest と索引の `unityVersion` は記録として必須の欄で、空・空白は形式の不備として拒む（`InvalidManifest`・`InvalidIndex`）。
  - 崩しうる経路: 版の照合と要求の constructor の検査を消すと、空の `unityVersion` が install と検証を通り、登録の後の解決で `EngineVersionMissing` になって全ての要求が拒まれる（A2 の F2）。 `Validate` の `:134` は Unity の版と `rootSchemaVersion` を同じ `if` に持つので、Unity の版だけを消すつもりで `rootSchemaVersion` の照合ごと消せる。`:142` も同じ（要求の `RootSchemaVersion` との照合）。`ContentCompatibilityRule.EvaluateEngineAndSchema` は engine と schema を 1 つの method で判定するので、engine の比較を消す編集が schema の判定を巻き込める。`player-compat.json` の規則を変えるのに版を上げないと、古い規則の記録を新しい規則で比べて黙って食い違う（または黙って一致させる）。探索した境界: `ContentManifestValidation.cs`、`ContentRevisionIndex.Read`、`ContentCompatibilityRule.cs`、`PlayerCompatibility.cs`。未確認: なし。
- **I-3 Unity の登録・ロードの失敗を隠さない。** native の登録・ロードの失敗は、今と同じ例外・失敗の code で呼び手に届く。Warning を出す処理が失敗を飲み込んだり、成功に変えたり、別の例外に替えたりしない。
  - 崩しうる経路: Warning を native の登録の前に出す所（予約の中の再検証の callback。`ContentDirectoryLayers.cs:118-122`・`:141-148`）で Warning の処理が投げると、native の登録をせずに Warning の例外が呼び手に届く。登録を `try` で包んで native の失敗を Warning に替える。上書きの root の Warning（native の登録の後）が session の生成の前に投げると、native の登録が残ったまま session が返らず、後始末する所有者がいなくなる（A2 の F6）。探索した境界: `ContentDirectorySession` の `Register*` 4 つと `AppendOverlayInSection`、`ContentDirectoryLayers.Register`・`RegisterUnits`。未確認: Unity の native（`ContentLoadManager`）が版の違う content を拒むか・落ちるか（Unity の範囲。対象外）。
- **I-4 指紋は、NUL を含む file の bytes の違いと、NUL を含まない file の CRLF と LF の違い以外の bytes の違いを見逃さない。** 改行の正規化は「NUL を含まない file の CRLF の組を LF にする」ことだけ。NUL を含む file は bytes のまま hash する。text と binary の判定は NUL の有無で行う（DR-3。owner が仕様として採用した規則）。
  - 見逃す場合（保証の範囲の外。DR-3）: NUL を含まない binary で、違いが CRLF と LF だけの変更（例: bytes `01 0D 0A 02` と `01 0A 02`）は同じ指紋になる。`PlayerInputFiles` は `Resources` と `StreamingAssets` を再帰で集めるので、入力には任意の binary が入りうる。逆に NUL を含む text（UTF-16 など）は bytes のまま hash するので、その改行の違いは指紋を変える（食い違いの側に倒れる）。
  - 崩しうる経路: 全ての file を正規化する（NUL を含む file の 0x0D 0x0A を消す）、正規化しない、集める file の集合を変える。探索した境界: `PlayerInputFiles.cs`、`PlayerCompatibility.cs`。未確認: なし。

#### 成立条件

- **S-1 Unity の版の違いだけでは拒まない。** 実行中の Unity と違う版（前の版も後の版も）で build した manifest・索引・上書きの root が、install（`ContentInstaller` の `Validate`）、installed revision の検証（`InstalledRevisionVerifier`）、単位の取得、要求時解決（`ContentCompatibilityRule`）、登録のどれでも、版を理由に拒まれない。
- **S-2 版が違えば登録の時に知らせる。** 検証済みの content の登録で、base の manifest の版か単位の索引の版が `Application.unityVersion` と ordinal で違えば、予約の中の再検証の後・native の登録の前に Warning が log に出る。native の登録が失敗しても Warning は出ていて、呼び手に届く例外は native の失敗の物である。上書きの root の版（上書きつきの登録と `AppendOverlayInSection`）は native の登録の後にしか分からないので、登録が成功した後に出す。同じ版なら出ない。拒まない。通知の網羅（root ごとの数・重複しないこと）と書式は保証しない（§2.5）。
- **S-3 Unity を上げても OSM の literal を直さない。** 今まで Unity の版で拒んでいた口（`Validate`・`ContentCompatibilityRule`・単位の取得の索引との照合）が、版の違う fixture を通す。`InstalledRevisionVerifier` は要求の版と literal を消すと版を比べる入力が構造として残らない（照合が残りうるのは `Validate` の中だけ。DR-6）。受け入れる版の literal（`SupportedUnityVersion`）を消す。将来の無関係な Unity の版の文字列を禁じる設計規則にはしない（外部計画レビューの非阻害の指摘）。
- **S-4 改行の違いで指紋が食い違わない。** 同じ commit の project で、`core.autocrlf=true` と `false` の checkout の `PlayerInputFiles.Collect` の指紋が一致し、`PlayerCompatibility.Compare` が違いを返さない。ただし I-4 の「見逃す場合」の分だけ、指紋は実際の変更を見逃しうる（DR-3）。

### 2.4 受け入れ条件（A3 revision 2。test の名前は仮で、完全名は Phase B の最初の commit で固定する）

範囲（DR-4）: test は、誤った実装が GO になる反例を落とす分だけにする。保証しない事は §2.5 に書く。

版の軸:

| AC | 検証する条件 | 観測 | test（仮） |
|---|---|---|---|
| AC1 | S-1、S-3 | manifest の `unityVersion` が実行中と違う（`"6000.6.0f1"`）transport を `ContentManifestValidation.Validate` が通し、`ContentInstaller` で install できる | `ContentManifestValidationTests.AcceptsAnotherUnityVersion`（今まで版で拒んでいた口: `Validate`） |
| AC2 | — | 外した（DR-6。`InstalledRevisionVerifier` には版を比べる入力が構造として残らず、残りうる照合は `Validate` の中で AC1 が見る） | — |
| AC3 | S-1、S-3 | `ContentCompatibilityRule` は事実 `EngineVersion` が実行中と違う値でも `Compatible` を返す | offline の `tools/ContentResolutionOfflineTests` の `Compat_EngineVersion_IsRecordedNotCompared`（口: 互換の規則）。engine の版の不一致を期待する既存の行（`CompatibilityTests.cs` の `:80-84`・`:201-202`・`:484-485`、`OverlayTests.cs` の `:119`）は版の違いを `Compatible` と期待する形に置き換え、`:453` の基準の engine の読みは基準の版を消すのに合わせて消す。`Compat_MissingFacts_AreRejected` と `OverlayTests.cs:118` の事実の欠けは今のまま |
| AC4 | S-1、S-3 | 索引の版と単位の manifest の版が互いに違い、どちらも実行中と違う revision を、単位の取得で取得できる | `ContentUnitAcquisitionTests.AcquiresUnitWhoseManifestUnityDiffersFromIndex`（口: 単位の取得の索引との照合。今は要求の版に `index.UnityVersion` を入れて `Validate` の `:142` で拒む） |
| AC5 | I-2 | 空・空白の `unityVersion` の manifest は `Validate` が `InvalidManifest`、索引は `InvalidIndex` で拒む | `ContentManifestValidationTests.RejectsBlankUnityVersion`、`ContentRevisionIndexTests.RejectsBlankUnityVersion` |
| AC6 | S-2、I-3 | 版の違う content の登録で、既存の fixture の fake の native の登録が失敗を返す時: fake の native の呼び出しの時点で、`Application.logMessageReceived` が `[ContentCompat]` で始まる Warning を既に 1 行以上受けている（fake が呼ばれた時の行数を記録して見る。例外の後に出す実装は通らない）。呼び手に届く例外は native の失敗の物（今と同じ型と code）で、session は作られない。case は単一の revision（base の manifest の版）と単位（索引の版）の 2 つ | `OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.WarnsBeforeNativeRegistrationFailure`（2 つの TestCase。既存の `FakeNativeDirectory` を使う） |
| AC7 | S-2 | 版の同じ（fixture の版を `Application.unityVersion` にした）単一の revision の登録で、`[ContentCompat]` の Warning が 0 行 | `ContentDirectorySessionTests.NoCompatWarningWhenBuildUnityMatches` |
| AC8 | I-1、I-2 | 形式と digest の拒否は今のまま。既存の test が拒む case を保つ。版の照合を消すと期待が変わる既存の `ContentDeliveryFailureMatrixTests.ManifestMismatch_ReturnsStructuredFailure` の Unity の版の case（`"other"`）は、`rootSchemaVersion` の case 2 つ（manifest 2・要求 3 は `:142`、manifest 3・要求 3 は `:134` に当たる。どちらも `CompatibilityMismatch`）に置き換える。`player-compat.json` の版を 2 に上げるので、`PlayerCompatibilityTests.Record_RoundTrips_AndRejectsATamperedFileList` の版の違う記録の case は 1 を拒む形に直す | 既存の `ContentDeliveryFailureMatrixTests`（置き換えた case を含む）・`ContentInstallerTests` の digest の case・`ContentRevisionIndex` の版の test・`PlayerCompatibilityTests`、offline の `Compat_OlderRootSchema_IsRejected`・`Compat_MalformedSchema_IsRejected` |

改行の軸:

| AC | 検証する条件 | 観測 | test（仮） |
|---|---|---|---|
| AC9 | S-4 | NUL を含まない file の CRLF の版と LF の版の hash が同じ | `PlayerInputFilesTests.NormalizesCrLfWhenFileHasNoNul` |
| AC10 | I-4 | NUL を含み CRLF の組を含む file は bytes のまま hash し、その LF に変えた版と hash が違う | `PlayerInputFilesTests.HashesFileWithNulAsBytes` |
| AC11 | S-4 | 同じ head の 2 つの checkout（X は `core.autocrlf=true` の取り出し、Y は §5.3 の手順で 3 file を LF にした物）で、batch の probe が file ごとに書いた生の bytes の SHA-256 で 3 file が X と Y で違い（batch の後の値で見る）、正規化した指紋の digest が X と Y で一致し、X の記録と Y の手元の entry の `Compare` が空 | T3（§5.3。今のまま） |

合格例・不合格例（AC6・AC7）: 合格は「native の登録が失敗しても Warning が先に出ていて、例外は native の物」「同じ版で 0 行」。不合格は「Warning を出さない」「native の登録の後（session の生成の時）に出すので、失敗の時に 0 行」「Warning の処理が投げて、native の失敗と違う例外が届く」「native の失敗を catch して session を返す」「同じ版でも出す」。行は `LogAssert.Expect`（在るかだけを見る）ではなく `Application.logMessageReceived` の数で読む。

### 2.5 ここでは答えない問いと所有する後続、スライス分割の判断

- 別の Unity で作った content が実際に読めるか・落ちないか: 所有なし（owner の方針で Unity と利用者の責任）。Warning が知らせる。
- Player の入力の指紋を OSM の framework に移すか: program §10 の U11 へ（所有の行なし）。今の指紋は SampleGame の遊べる Player の入口の物で、framework の契約ではない。
- CI で build した Player の取得: program の S4-3 の入力のまま（このスライスは指紋の一致だけ）。
- 自 repo の `.gitattributes` の補強: 対象外（§1）。
- **保証しない（DR-4。test を足さず、文書の限界として書く）:**
  - 別の版の Unity で作った content を実際にロードできること。
  - Warning の網羅: 版の違う root ごとの行の数、上書きの追加・単位の追加での通知、同じ行を重複させないこと。
  - Warning の書式（§2.6 の文は目安で、test で固定しない）。
  - 形式の拒否を、Unity の版が同じ場合と違う場合の両方で確かめること（形式の照合は既存の test のまま。AC8）。
  - 以前 `Foreign` だった別の版の installed revision が再び `Valid` になること、空の版の installed revision が `Confirmed` になることを、別の test で確かめること（口ごとの test（AC1・AC2・AC5）と、変えない `ContentCacheDamage` の規則から導ける）。
  - NUL の探索の範囲（file の全体か先頭か）と、拡張子で判定しないこと、単独の CR の扱い、NUL を含まない binary の CRLF と LF の違い（I-4 の見逃す場合）。
  - transport の知らない任意の欄を受け入れること（このスライスで変えない既存の挙動）。
  - 要求の型の引数を消したこと（compile が漏れを示す）。
  - `InstalledRevisionVerifier` が版の違う revision を通すことを、別の test で確かめること（DR-6。照合が残りうるのは `Validate` の中で、AC1 が見る）。
  - schema 1 の `player-compat.json` を読まないこと（DR-6。読んでも誤った `PlayerInputDiffers` が出て作り直しの案内になるだけ。schema 2 への変更と既存の test の直しは行う）。
  - schema 1 の `player-compat.json` の入口が Player を build し直す案内で止まること（既存の `FromJson` の拒否と入口の扱いのまま。AC8 の記録の拒否だけを保つ）。
- **通知の限界（DR-1・DR-2。§2.6 と、Phase D で 13 章の登録の Warning の記述に書く）:** 通知するのは base の manifest の版、単位の索引の版、上書きの root の版だけ。索引の中に版の違う単位があっても知らせず、単位の追加（`AppendUnitsInSection`）でも出さない。上書きの root の版は native の登録が成功した後にしか出ないので、上書きの native の登録の中の crash では残らない。
- **スライス分割の判断:** 契機は「独立した変更理由の混在」（Unity の版の方針は OSM の Runtime、改行は SampleGame の Editor で、触る file も失敗の仕方も別）。分けない。理由: program の行が 1 つの問い（互換の方針）として持ち、Phase B は S4-3b-4 の merge を待つので、改行の側だけ先に進める利益が小さい。分けると Phase A・判定 C・全回帰ゲートが 2 回ずつになる。受け入れ条件と誤った実装の patch は軸ごとに分け（AC1・AC3〜AC8 と AC9〜AC11）、判定 C は軸ごとに答えを出す。

### 2.6 担当が決めた事（A1）

- **2 段の照合は両方とも外す。** `:134` は `rootSchemaVersion` の照合だけを残し、`:142` は `RootSchemaVersion` の照合だけを残す。文は Unity の版を含まない物に変える。
- **要求の型の `UnityVersion` は消す（記録用に残さない）。** 照合以外に使う所が無く、記録もしない。残すと、host は効かない値を必須の引数として渡し続け、OSM が版を照合していると読める（このスライスが変える契約と食い違う）。消すのは `ContentInstallRequest`・`ContentAcquisitionRequest`・`ContentUnitAcquisitionRequest` の引数と property、`ContentUnitAcquisition` の内部の引数。`VerifiedInstalledRevision.UnityVersion`・manifest と索引の `unityVersion`・上書きの root の記録の版は、記録と Warning に使うので残す。引数を消すと呼び手が 40 file ある（多くは test）。compile が全件を示すので、漏れは build で分かる。
- **`SupportedUnityVersion` の定数を消す。** 使う所が無くなる（`InstalledRevisionVerifier` の要求と `RegisteredDirectoryRoute` の基準）。
- **互換の規則は engine の版を比べない。** `ContentCompatibilityEnvelope` の `EngineVersion`（引数と property）を消し、`ContentCompatibilityRule` は事実の有無だけを見る（無ければ `EngineVersionMissing`。版は記録の事実として必須で、OSM の供給元は manifest・索引・上書きの root の空でない値を必ず入れる）。`ContentCompatibilityMismatch.EngineVersionMismatch = 9` は値を残し（番号を詰めない）、規則が返さなくなったことを doc に書く。版で制限したい host は、自分で `ResolutionPolicy` を組めば host の述語で候補の事実を読んで行える。登録済みの route（`RegisteredDirectoryRoute`）には述語を足す口が無い（今のまま。要る時は後続で扱う。A2 の F7）。
- **空白の `unityVersion` は形式の不備として拒む。** `Validate` は `InvalidManifest`、索引の検証は `InvalidIndex`（A2 の F2。要求の constructor の検査を消す代わり。AC5）。cache の判定はこれで変わる: 空の版の installed revision は、今は literal との照合の `CompatibilityMismatch` で `Foreign`（残す）だが、`InvalidManifest` になると `ContentCacheDamage.cs:83-87` で `Confirmed`（自動で消してよい）になる。形式の不備なので消えてよい（意図した結果。別の test では確かめない。§2.5）。`ContentCacheDamage` の規則そのものは変えない。
- **Warning は `ContentDirectorySession` の検証済みの登録の口で出す（DR-1・DR-2）。** 口は `RegisterVerified`・`RegisterVerifiedWithOverlay`・`RegisterVerifiedUnits` と、単位の session に上書きを足す `AppendOverlayInSection`。
  - base の manifest と単位の索引の版: `ContentDirectorySession` が `ContentDirectoryLayers` に渡す予約の中の再検証の callback（`RegisterCore` の `:373-375`、`RegisterVerifiedUnits` の `:212-213`）で、再検証の値を返す前に出す。callback は native の登録の前に呼ばれる（`ContentDirectoryLayers.cs:118-122`・`:141-148`）ので、native の登録が失敗・crash しても log に残る。Warning は成功の通知ではないので、失敗の時に出ていてよい。単位は索引の版だけを見る（単位の manifest の版は見ない。DR-1）。
  - 上書きの root の版: native の登録の後にしか読めない（root の記録は native の登録で読む）ので、登録が成功した後に出す（`RegisterVerifiedWithOverlay` は session を作った後、`AppendOverlayInSection` は結果が成功の時）。上書きの native の登録の中の crash では残らない（DR-2 の限界）。
  - `AppendUnitsInSection` で足す単位では出さない（DR-1 の限界）。
  - Warning の処理は例外を投げない（書式の失敗も飲む総関数。I-3、A2 の F6）。版の比較は `Application.unityVersion` と ordinal。log は `UnityEngine.Debug.LogWarning`（BuildContent の既存の書き方。`ContentDirectorySession` は logger を持たず、`ILogger<T>` を受けるには internal の登録の口に引数を足す必要がある。公開 API に log の型を出さない契約にも合う）。行は `[ContentCompat]` で始める（AC6・AC7 が数える印）。文の目安は `[ContentCompat] Unity version differs: <identity> was built with <build>, running <runtime>. OSM does not restrict Unity versions; if loading fails, rebuild the content with this Unity.`（書式は保証しない。§2.5）。
- **指紋の正規化:** file の bytes に NUL が無ければ、CRLF の組を LF にしてから SHA-256。NUL があれば bytes のまま。判定は file の全体で行い、名前や拡張子を見ない。`PlayerCompatibility.cs:12` の doc（「bytes の SHA-256」）と `PlayerCompatibility` の class の doc も同じ変更で直す（同じ事実が 2 か所にある。A2 の F9）。`player-compat.json` の `schemaVersion` を 2 に上げ、1 は読まない（I-2。1 回だけ Player の build し直しが要る）。NUL で text と binary を分ける規則は owner が仕様として採用した（DR-3）。見逃す場合は I-4 に書いた。
- **program の行（349 行目）は Phase A で編集しない。** S4-3b-4 の行の追加と同じ hunk になる。HANDOFF の名前、risk の変更、改行の実測（`.asset` は固定済み）は Phase D の harvest で program に書く。

### 2.7 判定定義と停止規則

- GO: AC1・AC3〜AC11 を満たし、不変条件を破る反例が無い。判定 C は軸ごとに答える（版の方針: AC1・AC3〜AC8、改行: AC9〜AC11）。§2.5 の「保証しない」事は判定の対象にしない。
- NO-GO: どれかの AC を満たさない、または誤った実装の patch の名指しの test が赤にならない。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録（外部計画レビュー（PR #292、2026-12-14）への owner の決定、2026-12-15）:
  - DR-1 通知するのは索引の版だけ。索引の中に版の違う単位があっても知らせない。単位の追加でも出さない。限界として §2.5・§2.6 と 13 章に書く。AC に索引 A・manifest B の通知の case は足さない（取得で通ることは AC4 で見る）。
  - DR-2 base と単位（索引）の版は、予約の中の再検証の後・native の登録の前に、例外を投げない診断として出す。上書きの root の版は native の呼び出しの後にしか取れないので成功の後に出すままにし、限界として書く。
  - DR-3 text と binary を NUL の有無で分ける規則を仕様として採用する。見逃す場合（NUL を含まない binary で、違いが CRLF と LF だけ）を I-4・S-4 に書き、保証の範囲をそこで限る。
  - DR-4 test は誤った実装が GO になる反例を落とす分だけにし、判定 C で軸ごとに答えが出せる範囲に絞る。外した事は §2.5 の「保証しない」に書く。
  - DR-5 AC9（revision 1）の静的検査を一律の禁止にしない（受け入れ版の literal を消すことが主旨で、口ごとの test で落とす）。S4-3b-4 の後の rebase で、取得・再接続の経路に残った古い照合を照合する（§4）。
  - DR-6（外部計画再レビュー（2026-12-14、GO）の申し送りへの owner の決定、2026-12-15）: test と patch を代表例に絞る。AC2・P1b を外す（`InstalledRevisionVerifier` には版を比べる入力が構造として残らない）。AC4・P2b は残す（単位の経路は S4-3b-4 の rebase で照合が残りうる所で、再レビューの R1 の受け入れは AC4 を根拠にしている）。patch は契約ごとに代表を 1 つにする: P4・P4e・P6 は P4d に代表させて run せず、「例外が native の物」の assert は AC6 の test に残す。P3 と P3b の case は AC8 に両方残し、run は P3b だけ。P10 を外す（schema 1 の記録を読んでも、壊れるのは CRLF の checkout で誤った `PlayerInputDiffers` が出ることだけで、それは作り直しの案内になる。schema を 2 に上げることと既存の test を直すことは残す）。patch の run は P1・P2・P2b・P3b・P4d・P5・P6b・P7・P8 の 9 件。T3（AC11）は判定 C で 1 回確かめるだけにし、検証のための恒久の汎用の仕組みは作らない（probe は最小、scenario の新しい基盤を足さない）。AC6 は fake の native の呼び出しの時点で Warning が既に出ていることを既存の fixture の中で見る。独立した Unity の起動は増やさない。
- 本文へ転記した実装制約: 新規・編集の Unity 側の `.cs` は先頭に `#nullable enable`、`record` を使わない、Editor の code を Runtime に置かない、テストで `Task.Delay`・`Thread.Sleep` を使わない、asmdef の参照を足さない、公開 API の log の型は `ILogger<T>`（このスライスは公開 API に log を出さない）、Unity の偽 null に `?.`・`??` を使わない。
- 未決事項: なし

## 3. 責務マップ（A1 初稿）

| file | 責務と変更 | 現在行数 | 予想増分 |
|---|---|---|---|
| `Runtime/BuildContent/Distribution/ContentManifestValidation.cs` | transport の検証。literal と 2 段の Unity の版の照合を消し、`rootSchemaVersion` の照合を残す | 355 | -3 |
| `Runtime/BuildContent/Distribution/ContentTransportManifest.cs` | `ContentInstallRequest` の `UnityVersion` を消す | 238 | -6 |
| `Runtime/BuildContent/Distribution/ContentAcquisitionTypes.cs` | `ContentAcquisitionRequest` の `UnityVersion` を消す（S4-3b-4 も変える file） | 258 | -4 |
| `Runtime/BuildContent/Distribution/ContentAcquisition.cs` | install の要求へ版を渡さない（S4-3b-4 も変える） | 453 | -1 |
| `Runtime/BuildContent/Distribution/ContentUnitAcquisition.cs` | 要求の型と内部の引数から版を消す（S4-3b-4 も変える） | 728 | -10 |
| `Runtime/BuildContent/ContentUnitSupply.cs` | 単位の取得の呼び出しから版を消す（S4-3b-4 も変える） | 685 | -2 |
| `Runtime/BuildContent/Distribution/InstalledRevisionVerifier.cs` | 要求に literal を入れない | 169 | -1 |
| `Runtime/BuildContent/ContentDirectorySession.cs` | 検証済みの登録の 3 つの口と `AppendOverlayInSection` で版の違いの Warning を出す（判定と書式の小さな static の関数を同じ file に置く） | 724 | +40 |
| `Runtime/BuildContent/Distribution/ContentRevisionIndex.cs` | 空白の `unityVersion` を `InvalidIndex` で拒む | 344 | +2 |
| `Runtime/ContentResolution/Core/ContentCompatibilityEnvelope.cs` | `EngineVersion` を消す | 77 | -10 |
| `Runtime/ContentResolution/Core/ContentCompatibilityRule.cs` | engine の版は事実の有無だけ。schema の判定は今のまま | 297 | -5 |
| `Runtime/ContentResolution/Core/ContentCompatibilityMismatch.cs` | `EngineVersionMismatch` の doc を「返さない」に | 61 | 0 |
| `Runtime/ContentResolution/Directory/RegisteredDirectoryRoute.cs` | 基準に literal を入れない | 201 | -2 |
| SampleGame `DependOnAll/Editor/Build/` の `ContentAcquireLauncher`・`ContentDeliveryWindow`・`ContentUnitAcquireStep`・`PlayerBaseInstall`・`VerifyPlayLauncher`・`PlayerOverlayLaunch`、`Editor/Verification/SampleGameUnitPlayProbe` | 要求の版の引数を消す | 934・221・186・227・517・450・783 | 各 -1〜-3 |
| SampleGame `DependOnAll/Editor/Build/PlayerInputFiles.cs` | file の hash に改行の正規化を入れる（hash の関数を test から呼べる internal にする） | 117 | +20 |
| SampleGame `DependOnAll/Editor/Build/PlayerCompatibility.cs` | 記録の `schemaVersion` を 2 に | 151 | +2 |
| SampleGame `DependOnAll/Editor/Verification/PlayerInputFingerprintProbe.cs`（新規） | T3 の batch の probe（`-executeMethod`。file ごとの生の SHA-256 と正規化した SHA-256、指紋の digest を引数の path に書く） | 0 | +50 |
| `tools/s43b3-eol-fingerprint.ps1`（新規） | T3 の driver（Harness の scenario の上の case） | 0 | +120 |
| `tools/Harness/tests/ScenarioDriver.Tests.ps1` | 新しい driver を driver の走査の一覧（`:283-286`）に足し、`-DryRun` の offline test を付ける（A2 の F4） | — | +15 |
| test（OSM の BuildContent・ContentResolution・Editor/Build、SampleGame の Editor/Build、offline の `tools/ContentResolutionOfflineTests`） | 要求の引数・基準の版の削除への追従と、§2.4 の test | — | — |

`Runtime/` は `unity/Assets/OneStarMaker/Scripts/Runtime/` の略。行数警報: 500 行を超える file（`ContentDirectorySession`・`ContentUnitAcquisition`・`ContentUnitSupply`・`ContentAcquireLauncher`・`VerifyPlayLauncher`・`SampleGameUnitPlayProbe`）は引数の削除だけで、責務を足すのは `ContentDirectorySession` の Warning の 40 行だけ（登録の口が持つ責務の範囲）。分割しない。依存は変えない（asmdef の参照を足さない。`ContentDirectorySession` は既に `UnityEngine` を使う）。

## 4. 実装計画

- 開始の条件: S4-3b-4（`claude/s4-3b-4-lan-reconnect`）が develop に merge された後、その develop に rebase してから始める（§1 の現況の衝突）。
- rebase の後の照合（DR-5）: A3 の base `51489807` から rebase した develop までの差分（S4-3b-4 の取得・再接続の経路を含む）で、`UnityVersion`・`unityVersion`・`EngineVersion` を読む所を全て読み、Unity の版で拒む口が増えていれば §2.6 の対象に足し、AC1〜AC4 と同じ形の test を口ごとに 1 件足す（版の比較を消すだけで済む場合。それ以上の設計の変更が要るなら A へ戻す）。照合の結果（読んだ所と判断）を §6 に書く。
- 順序: (1) 改行の軸（SampleGame の 2 file と test。S4-3b-4 と重ならない）。(2) `ContentManifestValidation`・`InstalledRevisionVerifier`・`RegisteredDirectoryRoute`・互換の規則と基準。(3) 要求の型の引数の削除と呼び手の追従（compile で全件）。(4) 登録の Warning。(5) T3 の probe と driver。
- Phase B から Phase A へ差し戻す条件: `rootSchemaVersion` などの形式の照合を変えないと版の照合を外せない、Warning を出すのに asmdef の参照か公開 API の log の型が要る、要求の引数を消すと host の挙動が変わる（照合以外に使う所が見つかった）。
- 対象外を維持する方法: `ContentOverlayReuse`・`ContentCacheDamage`・`.gitattributes` を差分に入れない。

## 5. テストとレビュー計画

### 5.1 テストの段

- 単体テスト: §2.4 の test。Warning は `Application.logMessageReceived` で数える。native の登録は `ContentDirectorySessionTests` の既存の `FakeNativeDirectory`。互換の規則は offline の .NET の test（`tools/ContentResolutionOfflineTests`、T0。CI の `offline-checks.yml` が流す）。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.BuildContent.Distribution|OneStarMaker.Tests.ContentResolution|OneStarMaker.Tests.Editor.Build.(RegisteredDirectoryProviderTests|OverlayDirectoryProviderTests|ContentDirectorySessionTests|Units)|SampleGame.Tests.Editor.Build.(PlayerCompatibilityTests|PlayerInputFilesTests|PlayerBaseInstallTests|PlayerOverlayLaunchTests)`（仮。A3 で namespace を確かめて固定）。
- 判定必須テスト: §2.4 の Unity の test の限定 run（完全名は Phase B の最初の commit で固定）、offline の `ContentResolutionOfflineTests` の実行（`PASS <名前>` の行で読む）、§5.2 の patch の run（9 件）、T3（AC11。判定 C で 1 回）。独立した Unity の起動は足さない（Unity の test は同じ限定 run と patch の run の中で流す。DR-6）。受け入れ版の literal の静的検査は判定に入れない（DR-5。口ごとの test で落とす）。全 EditMode 回帰は含めない。
- 全回帰ゲートの適用除外: なし（実装変更を伴う）。
- 全回帰ゲートの実行条件: `-WithGraphics` を付けて流す。
- 判定 C の照合 script の方式: なし（AC は test の XML と T3 の記録で読む）。
- 高コスト証拠: なし。

### 5.2 誤った実装の patch（凍結版 revision 3。ID は revision 1 から引き継ぐ。run するのは「run」の欄が「する」の 9 件だけ。DR-6）

| patch | 言明（入れる誤り） | AC | 名指しの test（仮） | run |
|---|---|---|---|---|
| P1 | `Validate` が `value.unityVersion` を `Application.unityVersion` と比べて拒む | AC1 | `ContentManifestValidationTests.AcceptsAnotherUnityVersion` | する |
| P2 | `ContentCompatibilityRule` が事実の版を固定の版と比べて `EngineVersionMismatch` を返す | AC3 | offline の `Compat_EngineVersion_IsRecordedNotCompared` | する |
| P2b | 単位の取得が要求に索引の版を残し、単位の manifest の版と比べて拒む | AC4 | `ContentUnitAcquisitionTests.AcquiresUnitWhoseManifestUnityDiffersFromIndex` | する |
| P3 | `:134` の `if` ごと消し、manifest の `rootSchemaVersion` 3 を受け入れる | AC8 | `ContentDeliveryFailureMatrixTests.ManifestMismatch_ReturnsStructuredFailure`（manifest 3・要求 3 の case） | しない（P3b に代表させる。case は残す） |
| P3b | `:142` の `if` ごと消し、要求と違う `rootSchemaVersion` を受け入れる | AC8 | 同上（manifest 2・要求 3 の case） | する |
| P4d | base と単位の Warning を native の登録の後（native の呼び出しより後）に出す | AC6 | `ContentDirectorySessionTests.WarnsBeforeNativeRegistrationFailure`（fake の native の呼び出しの時点で Warning が 0 行になる） | する（P4・P4e・P6 を代表する） |
| P5 | 版が同じでも Warning を出す | AC7 | `ContentDirectorySessionTests.NoCompatWarningWhenBuildUnityMatches` | する |
| P6b | 空白の `unityVersion` を受け入れる | AC5 | `ContentManifestValidationTests.RejectsBlankUnityVersion`、`ContentRevisionIndexTests.RejectsBlankUnityVersion` | する |
| P7 | NUL を含む file も正規化する | AC10 | `PlayerInputFilesTests.HashesFileWithNulAsBytes` | する |
| P8 | 正規化しない（bytes のまま） | AC9 | `PlayerInputFilesTests.NormalizesCrLfWhenFileHasNoNul` | する |

P4d に代表させた誤り（run しない。AC6 の test の assert で見る）: P4（Warning を出さない）、P4e（Warning の処理が投げる。届く例外が native の物かの assert）、P6（native の失敗を catch して session を返す。例外と session の assert）。外した patch: P1b（AC2 と一緒に外した）、P10（schema 1 の記録を読む。DR-6）。

### 5.3 操作・実行時の検証経路（T3、AC11）

- 担当: 判定 C の実行担当。判定 C で 1 回だけ流す（DR-6）。probe は最小にし、Harness の scenario の新しい基盤を足さない（driver は既存の基盤の上の case だけ）。環境: この PC、Harness の scenario（[実機の検証の scenario](../../tools/Harness/README.md#実機の検証の-scenario)）。checkout は X・Y（`osm-v/s43b3-X`・`s43b3-Y`）、どちらも対象の head。
- 手順: case `eol-x`（X）: `Invoke-ScenarioBatch -Method SampleGame.DependOnAll.Editor.Verification.PlayerInputFingerprintProbe.Write` で、file ごとの生の SHA-256・正規化した SHA-256・指紋の digest を evidence に書く。case `eol-y`（Y）: `Invoke-ScenarioCommand` の外部 command 1 本（`pwsh -NoProfile -Command` で、3 file を消してから `git -c core.autocrlf=false checkout -- <3 file>`。driver の走査が driver の中の削除と git の直接実行を拒むので、外部 command に閉じる。消さないと stat の一致する file は書き直されない）で 3 file を LF にし、同じ probe を流す。最後の case で 2 つの記録を比べ、X の記録と Y の entry の違いの一覧（`Compare` と同じ規則）を evidence に書く。
- 観測と合否: batch の後の probe の記録で、3 file の生の SHA-256 が X と Y で違い、正規化した指紋の digest が一致し、違いの一覧が空なら AC11 を満たす。生の hash が同じなら（Unity が import で書き直したなど）前提不成立で、合格にしない（正規化しない誤った実装でも通るため。A2 の F3）。値の検査で、画像は使わない。
- 保存する証拠: 2 つの probe の記録の JSON、`driver.jsonl`。判定 C の evidence bundle に入れる。
- 未知の操作経路: 未確認。初回確認は Phase C（動作確認）。`Invoke-ScenarioCommand` で tracked の file を書き直した checkout を基盤の後の確認（戻す前・戻した後の status）が通すか、batch の Unity の import が指紋に入る file（URP の global settings など）を書き換えないかを、まだ通していない。A1 の実測で、書き直した後の `git status --porcelain` は空だった。不成立の時: 基盤が書き直しを拒むなら、Y を実行担当が `git -c core.autocrlf=false worktree add --detach` で作って `scenario-checkout.ps1 register` で登録する形に替える（case の前提の検査はそのまま）。import が file を書き換えたら、書き換えた file と内容を記録し、改行と別の原因として B ではなく A へ返す（指紋の集合の問題）。
- 人間の判断が必要な条件: なし

### 5.4 担当と独立性

- A0/A1 主担当: AI（この session）。
- 独立レビュー・証拠の監査: `risk: high` なので両方行う。担当は Phase B・C に関わらない新しい session。
- 独立性の推奨（別系列）を満たせない場合の記録: A2 で記録する。

### 5.5 A2 の独立レビューと A3 の採否

- 入力版: 固定 base `51489807` の clean な clone（checkout の外、LFS なし）と、HANDOFF の A1 初稿の固定 copy（sha256 `87370b9fcdd1242b366253ce0b8964843a9cb8b86c48c3a337657cb6c8120fa7`）。例外 commit なし。
- A2-1 目的レビュー: 新しい subagent（主担当と同じ model の別の文脈。`独立性制約あり`）。入力は §1 の目的と利用者の原文だけ（sha256 `80c65cdf76ca4f08c756c1af7a44693a47abe700a46b4677ee58b102703b9910`）。問いは固定の 2 つ。
- A2-2 代替構成（高リスク）: A2-1 と同じ担当が、目的レビューの回答を記録した後に §1（A0）の copy（sha256 `3f21fe2c5aa3ee2caf6bc06bc00455add1c97e3ef29c9cab7e13ec94010aa217`）だけを読んで出した。目的レビューのやり直し用の未関与の担当は残している。
- A2-3 アーキテクチャゲート: 新しい subagent（同じ model の別の文脈。`独立性制約あり`）。入力は固定 base と HANDOFF の copy。枠は「計画は実装済みと仮定」「owner の方針は反対の対象外」。
- 3 件とも主担当と同じ model の別の文脈で、別系列ではない。共通の盲点がありうる。
- A3 統合担当: 主担当（この session）。

採否（A2-3 の所見。この表と次の 2 つの表の AC・patch の番号は revision 1 の物。revision 2 で番号を振り直し、一部を外した。下の外部計画レビューの節）:

| ID | 重さ | 所見 | 採否と理由 |
|---|---|---|---|
| F1 | major | `AppendOverlayInSection` で足す上書きに Warning が出ない | 採用。口に足し、AC4・P4c を足した。`AppendUnitsInSection` で出さない理由を §2.6 に書いた |
| F2 | major | 空の `unityVersion` が install・検証を通り、解決で全て拒まれる | 採用。空白を `InvalidManifest`・`InvalidIndex` で拒む（§2.6、I-2、AC6、P6b） |
| F3 | major | T3 は Unity の書き直しで、正規化しない実装でも通りうる | 採用。probe が生と正規化の hash を file ごとに書き、batch の後の生の hash が違う事を前提にした（§5.3、AC12） |
| F4 | minor | driver の走査が driver の中の削除と git を拒む | 採用。外部 command 1 本に閉じ、走査の一覧と `-DryRun` の test を責務マップに足した |
| F5 | major | `LogAssert.Expect` では base だけ見る実装・2 回出す実装を落とせない | 採用。行を数え、root ごとの case にした（AC4、P4b・P5b） |
| F6 | minor | native の登録と session の生成の間で Warning が投げると後始末の所有者がいなくなる | 採用。session の後に出し、投げない（§2.6、I-3） |
| F7 | minor | 登録済みの route には host の述語の口が無い | 採用。§2.6 の記述を直した |
| F8 | minor | `ProjectVersion.txt` の指紋で SampleGame の入口が Unity の違いで止まる | 採用。§1 の対象外に書いた（入口の判定で、OSM の互換の判定ではない） |
| F9 | minor | 先頭だけ・拡張子で判定する実装を AC10 が落とせない。doc の重複 | 採用。AC10 に case を、P7b・P7c を足し、git の推定の記述を消し、doc の直しを §2.6 に書いた |
| F10 | minor | offline test の追従の漏れ | 採用。AC3 に行を列挙した |

採否（A2-2 の代替構成と A2-1 の目的レビュー。初稿と違う所だけ）:

- 事実の版が無い候補も採る（`EngineVersionMissing` も外す）: 不採用。版は記録として必須の事実で、無い候補は OSM の供給元の不備（F2 と同じ考え。空を形式の不備として拒むのと揃える）。
- Warning を `ILogger<T>` で出す: 不採用。`ContentDirectorySession` は logger を持たず、受けるには登録の口に引数を足す。`ILogger<T>` は公開 API の log の抽象の契約で、internal の行は BuildContent の既存の `Debug.LogWarning` に揃える。
- 以前 `Foreign` だった revision が通る事を確かめる: 採用（AC13、P11）。
- 形式の版の拒否を、Unity の版が同じ・違うの両方で確かめる: 採用（AC6）。
- 単位の manifest と索引の版の違いを通知に回す: 不採用。単位の manifest は索引の digest で同じ publish に結ばれ、別の通知の仕組みは要らない（session の Warning は索引の版で出す）。
- 通知を build・publish・取得のどこを通っても出す（目的レビュー）: 不採用。owner の方針は「登録の時」で、使われる時に 1 回知らせれば足りる。§1 の対象外に書いた。目的レビューの他の項目（互換の表・設定・承認の操作・自動の作り直し・`.gitattributes` を合わせさせる手順・BOM 等の先回りの正規化・新旧の指紋の並存・通知の UI を作らない、定義が変わった時の食い違いを黙って通さない）は初稿と一致した。
- スライスは 1 つで軸ごとに判定する: 初稿と一致した。

再レビューの要否: 設計の変更は F1〜F10 と AC13 の追加で、どれも A2-3 の観点（アーキテクチャゲート）の範囲。目的・利用者の 2 欄は変えていないので、目的レビューはやり直さない。A2-3 の担当に、所見の解消と修正の差分だけを確かめさせた（2 巡目）。

2 巡目（入力: 修正後の copy sha256 `4015bd4f3dcd18c2eb057683d56b792c2d8fcca5578e9c440c7698cc07d5573e` と前巡からの差分 sha256 `a510775c1698efdda84c2bbd2d2a5be8bd4f3b1229eb8fcd27e8b068d01b7dc3`、同じ固定 base）: F1〜F10 は全て解消。新しい指摘は minor の 3 件で、常時契約の違反と不変条件を破る順序は無かった。

| ID | 所見 | 採否と理由 |
|---|---|---|
| N1 | F2 の修正で、空の版の installed revision が `Foreign`（残す）から `Confirmed`（消す）に変わるのが書かれていない | 採用。§2.6 に事実として書き、AC13 に case を足した（形式の不備なので消えてよい） |
| N2 | AC4 の「実行の版を引数で渡した登録」が §2.6 の設計と食い違う | 採用。登録の口に引数を足さず、fixture の版を `Application.unityVersion` に合わせる形に固定し、static の関数は単体で test する（AC4） |
| N3 | AC4 の新しい test の置き場が無い | 採用。AC4 に完全名の置き場を書いた |

A2 はこれで閉じる。3 巡目は要らない（[計画の外部レビュー](../../.agents/skills/osm-workflow/references/flow.md#計画の外部レビュー) と同じ基準で、修正の差分は minor の記述の確定だけ）。

#### 外部計画レビュー（PR #292 の owner のコメント、2026-12-14、対象 revision 1 `d63a484c`）と A3 revision 2 の採否

判定は「方針 GO、指摘を反映してから凍結」。採否は owner が決めた（2026-12-15。DR-1〜DR-5）。目的・利用者の 2 欄は変えていない。

| ID | 重さ | 所見 | 採否と理由 |
|---|---|---|---|
| R1 | major | 単位の manifest の版と索引の版を同一視できない。索引 A・manifest B で B を一度も通知しない | 不採用（通知の対象を増やさない。DR-1）。通知は索引の版だけとし、限界として §2.5・§2.6 と 13 章に書く。AC に索引 A・manifest B の通知の case は足さない。取得で拒まないことは AC4 で見る |
| R2 | major | native の登録の前に分かる版は前に通知する | 採用（DR-2）。base と索引の版は予約の中の再検証の後・native の登録の前に、投げない診断として出す（§2.6、S-2、I-3、AC6、P4d・P4e）。上書きの root の版は native の呼び出しの後にしか取れないので成功の後のまま、限界として書いた |
| R3 | major | NUL の有無は text と binary の保証にならない | NUL の規則を仕様として採用（DR-3）。見逃す場合（NUL を含まない binary で、違いが CRLF と LF だけ）を I-4・S-4 に書き、保証の範囲を限った |
| R4 | 非阻害 | AC9 を将来の無関係な版の文字列まで一律に禁じる規則にしない | 採用（DR-5）。静的検査を判定から外し、literal が残る誤りは口ごとの test（AC1〜AC4）で落とす（S-3） |
| R5 | 非阻害 | S4-3b-4 の後の rebase で、取得・再接続の経路に古い照合が残らないか照合する | 採用（DR-5）。§4 に手順を書いた |
| R6 | 非阻害 | §5.3 の probe・前提の確認、schema 1 の Player を build し直しへ導く方式を支持 | 変更なし |

owner の範囲の決定（DR-4）で外した物（revision 1 からの差分）: AC4（Warning の root ごとの数・上書きの追加・単位の追加）、AC6 の「Unity の版が同じ・違うの両方」の形式の case、AC7（知らない任意の欄）、AC9（literal の静的検査）、AC10 の NUL の探索の範囲・`.asset`・16 KiB・単独の CR・実際の変更の case、AC11 の入口の案内の test、AC13（`Foreign` だった revision と空の版の revision の cache の判定）。patch は P4b・P4c・P5b・P7b・P7c・P9・P11 を外し、P1b・P2b・P3b・P4d・P4e を足した。revision 1 の AC6・AC13 の空の版の case は revision 2 の AC5、T3 は AC11。保証しない事の一覧は §2.5。

再レビューの要否: 範囲の変更と DR は owner の決定で、追加の設計は R2 の Warning の位置だけ（§2.6 の 1 項目と AC6）。A2-3 のやり直しはしない。凍結の判断の材料はこの節と DR。

#### 外部計画再レビュー（PR #292 の owner のコメント、2026-12-14、対象 revision 2 `374f4cf0`）と凍結版 revision 3 の採否

判定は GO（A3 凍結可、追加の計画レビューは不要）。申し送り（非阻害）への採否は owner が決めた（2026-12-15。DR-6）。目的・利用者の 2 欄は変えていない。

| 申し送り | 採否と理由 |
|---|---|
| 同じ契約を狙う patch は代表反例に集約し、独立した Unity の起動を増やさない | 採用。patch の run を 15 件から 9 件にした（§5.2）。AC2・P1b・P10 を外した（DR-6 の理由） |
| AC6 は fake の native の呼び出しの時点で Warning が既に出ていることを既存の fixture の中で見る | 採用。AC6 の観測を fake の呼び出しの時の行数にした |
| AC9 は既存の実入力の変更の検出の test を残せば十分で、大きな case の表は要らない | 採用（revision 2 で既に 2 件。既存の `Compare` の test は今のまま） |
| T3 は一度確かめれば十分で、検証専用の恒久の汎用の仕組みは作らない | 採用。判定 C で 1 回、probe は最小、scenario の基盤を足さない（§5.3） |
| 全回帰はマージ前のゲートを維持し、差し戻し中は関連テストを中心にする | 変更なし（§5.1） |
| S4-3b-4 の merge の後の rebase で旧照合の残りを確かめる | 変更なし（§4、DR-5）。AC4・P2b はこの経路のために残した |

再レビューの要否: DR-6 は test と patch の数を減らすだけで、設計・不変条件・成立条件は変えない。再レビューはしない（再レビューが「追加の計画レビューは不要」とした）。

## 6. Phase B 実装結果

担当: AI（Claude Code、Anthropic）。§4 の順序で実装した。Phase A へ差し戻す条件（形式の照合を変えないと版の照合を外せない、asmdef の参照か公開 API の log の型が要る、要求の版を照合以外に使う所がある）には当たらなかった。

### develop の取り込みと DR-5 の照合

S4-3b-4 は develop に merge 済みで、develop は `1de8d7d7` で merge した（§4 の rebase をこの merge で済ませた。owner の指示）。A3 の base `51489807` から `1de8d7d7` までの差分の製品の code（`Runtime/`、SampleGame）に、`UnityVersion`・`unityVersion`・`EngineVersion` を足した・消した行は無い。merge の後の製品の code で版を読む所を全て grep で読んだ（`Runtime/` と SampleGame の test 以外）。Unity の版で拒む口は §1 の現況と同じ物だけで、行が動いた（`ContentUnitSupply.cs:357,417`、`ContentUnitAcquisition.cs:391`）だけだった。S4-3b-4 が足した取得・再接続の経路（`ContentAcquisitionRules`、`ContentUnitSupplyRecords`）は版を読まない。§2.6 の対象に足す口と、足す test は無い。

### 実装（§3 の file ごと）

- **版の照合の削除:** `ContentManifestValidation.Validate` の 2 段の照合から Unity の版を外し、`rootSchemaVersion` の照合だけを残した（`SupportedUnityVersion` は消した）。空・空白の `unityVersion` は `InvalidManifest`（形式の照合の後、identity の前）。索引は `ContentRevisionIndex.Validate` で `InvalidIndex`。`InstalledRevisionVerifier` は要求に literal を入れない。
- **要求の型:** `ContentInstallRequest`・`ContentAcquisitionRequest`・`ContentUnitAcquisitionRequest` の引数と property、`ContentUnitAcquisition.AcquireLeasedAsync` と内部の `AcquireUnitsAsync` の引数から Unity の版を消した。SampleGame の `PlayerBaseInstall.Request` の引数も消した。呼び手（製品 8、test 約 40 file）は引数の位置で機械的に消し、compile で漏れが無いことを確かめた。
- **互換の規則:** `ContentCompatibilityEnvelope` の `EngineVersion` を消し、`ContentCompatibilityRule` は engine の事実の有無だけを見る（無ければ `EngineVersionMissing`）。`EngineVersionMismatch = 9` は値を残し、返さない事を doc に書いた。`RegisteredDirectoryRoute` は基準に literal を入れない。
- **登録の Warning:** `ContentDirectorySession.WarnIfBuiltWithAnotherUnity`（internal static、全ての例外を飲む）。行は `[ContentCompat] Unity version differs: <what> was built with <build>, running <runtime>. OSM does not restrict Unity versions; if loading fails, rebuild the content with this Unity.`。base の版は `RegisterCore` の予約の中の再検証の callback、索引の版は `RegisterVerifiedUnits` の callback で、再検証の値を返す前（native の登録の前）に出す。上書きの root の版は `RegisterVerifiedWithOverlay` が session を作った後と、`AppendOverlayInSection` の結果の `Failure` が null の時に出す。`AppendUnitsInSection` では出さない（DR-1）。
- **指紋:** `PlayerInputFiles.Sha256(Stream)`（internal）。file の全体に NUL が無ければ CRLF の組を LF にしてから SHA-256、あれば bytes のまま。固定の buffer で 1 回読み、bytes のままの hash と正規化した hash を並べて計算して、NUL の有無で選ぶ（境界をまたぐ CRLF は CR を持ち越す）。`Collect` は `FileStream` を渡す。`Sha256(byte[])` は `MemoryStream` を包む。`player-compat.json` は schema 2（1 は読まない）。`PlayerCompatibility` の doc 2 か所を同じ変更で直した。
- **T3:** probe `SampleGame.DependOnAll.Editor.Verification.PlayerInputFingerprintProbe.Write`（`-osmFingerprintOut <path>`。file ごとの `rawSha256`・`sha256` と `digest` を書き、`EditorApplication.Exit` で終わる）と driver `tools/s43b3-eol-fingerprint.ps1`（scenario `s43b3`、case `eol-x`・`eol-y`・`compare`。§5.3 のとおり）。`ScenarioDriver.Tests.ps1` の走査の一覧と dry-run の test に足した。

### 判定必須テストの完全名（§2.4 の仮の名前を固定した）

| AC | test |
|---|---|
| AC1 | `OneStarMaker.Tests.BuildContent.Distribution.ContentManifestValidationTests.AcceptsAnotherUnityVersion`（`"6000.6.0f1"`・`"6000.7.0a1"`。`Validate` と `ContentInstaller` の install） |
| AC3 | offline の `Compat_EngineVersion_IsRecordedNotCompared`（`tools/ContentResolutionOfflineTests`） |
| AC4 | `OneStarMaker.Tests.BuildContent.Distribution.ContentUnitAcquisitionTests.AcquiresUnitWhoseManifestUnityDiffersFromIndex`（索引 `6000.5.0f1`・単位の manifest `6000.7.0a1`。公開の組の取得と、供給が使う lease の取得の両方） |
| AC5 | `OneStarMaker.Tests.BuildContent.Distribution.ContentManifestValidationTests.RejectsBlankUnityVersion`（`""`・`" "`）、`OneStarMaker.Tests.BuildContent.Distribution.ContentRevisionIndexTests.RejectsBlankUnityVersion` |
| AC6 | `OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.WarnsBeforeNativeRegistrationFailure`（`"revision"`・`"units"`） |
| AC7 | `OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.NoCompatWarningWhenBuildUnityMatches` |
| AC8 | `OneStarMaker.Tests.BuildContent.Distribution.ContentDeliveryFailureMatrixTests.ManifestMismatch_ReturnsStructuredFailure`（4 case。版の case を `rootSchemaVersion` の manifest 2・要求 3 と manifest 3・要求 3 に置き換えた）、`ContentInstallerTests` の digest の case、`OneStarMaker.Tests.BuildContent.Distribution.ContentRevisionIndexTests.FailureOrder_IsSizeThenDigestThenFormatThenVersion`、`SampleGame.Tests.Editor.Build.PlayerCompatibilityTests.Record_RoundTrips_AndRejectsATamperedFileList`、offline の `Compat_OlderRootSchema_IsRejected`・`Compat_MalformedSchema_IsRejected` |
| AC9 | `SampleGame.Tests.Editor.Build.PlayerInputFilesTests.NormalizesCrLfWhenFileHasNoNul` |
| AC10 | `SampleGame.Tests.Editor.Build.PlayerInputFilesTests.HashesFileWithNulAsBytes` |
| AC11 | T3（`tools/s43b3-eol-fingerprint.ps1`。§5.3） |

### B 適応（契約と責務配置を変えない実装の詳細。Phase A は再開しない）

1. offline test の追従は AC3 の列挙に加えて 3 か所: `Compat_RejectionReason_CarriesMismatchCode`（C21）の engine-2 の行は、表の全ての行を `RuleRejected` と読むので、`Compatible` に変えずに行を消した。`Compat_AllIncompatible_IsNoCompatibleCandidate`（C22）の D の候補は、engine-2 が採られるようになるので schema 3 に替えた（全て採らない形を保つ）。`OverlayTests.cs:137`（判定の順の行）は engine-2 + schema 1 が `SchemaVersionMismatch` になるので期待を直し、事実の欠け + schema 1 が `EngineVersionMissing` になる行を足した（engine の判定が schema より先である事を保つ）。
2. Unity の test の追従: `RegisteredDirectoryProviderTests` の基準の engine の assert と `"engine"` の TestCase を消した（基準に版が無い）。`OverlayDirectoryProviderTests` の別の版の事実の期待を `Compatible` にした。
3. `ContentCacheSweepTests.ForeignReceipt_KeepsTheEntryUntilClear` は、別の `unityVersion` の manifest の entry（`ruv`）が `Foreign`・`ArrivalFailure` である事を期待していた。§1 の現況「版の照合を外すと再び検証を通る。これは意図した結果」のとおり、pin の取得を `AlreadyInstalled`、検証を `Valid` と期待する形に直した（他の 2 つの entry は `Foreign` のまま）。fixture の `MakeForeignManifest` の doc も直した。§2.5 が「別の test では確かめない」とした事を、既存の test の追従で読むようになった。
4. test の fixture: `UnitRegistrationFixture.CreateAsync` に索引の版の引数（既定は今の値）、`UnitOriginFixture.Publish` に単位の manifest の版の引数（既定は今の値）、`ContentDirectorySessionTests` の `FakeNativeDirectory` に `FailRegister`・`OnRegister`、`CreateRoot` に target の引数を足した。既存の test の挙動は変えない。
5. AC6・AC7 の単一の revision は、cache の形（receipt・transport.json・content）を test の中で書いて `InstalledRevisionVerifier.Verify` で作る。target は cache が知る `StandaloneWindows64-Player`（知らない target の receipt は `Foreign` で拒まれる）。
6. T3 の driver の `compare` は、違いが無い時も `differences` を空の配列で書く（`null` にしない）。動作確認の run の後に直した（下の動作確認の記録）。

### 外部実装レビュー（PR #292 の comment、2026-12-15、読んだ head `de057598`・HANDOFF `abf35f15`）の採否

判定は「互換の方針・登録の実装は GO、指紋の I/O に 1 点の修正を推奨（Phase C の前）」。凍結の範囲は変えない。

| 指摘 | 採否と変更 |
|---|---|
| Major: 指紋の I/O が stream から file の全体の配列（`File.ReadAllBytes` と同じ大きさの正規化の配列）に退行した。Resources・StreamingAssets の大きな file で memory が file の大きさに比例し、2GB 級では読みが失敗しうる | 採用（B 適応。規則と契約は変えない）。`PlayerInputFiles.Sha256(Stream)` が固定の buffer（81920 bytes）で 1 回読み、bytes のままの hash と正規化した hash を `IncrementalHash` で並べて計算し、最後まで NUL が無ければ正規化した方を返す。境界をまたぐ CRLF は直前の CR を持ち越す。`Collect` は `FileStream` を渡す。`Sha256(byte[])` は `MemoryStream` を包むだけで残した（AC9・AC10 の test）。test `SampleGame.Tests.Editor.Build.PlayerInputFilesTests.HandlesCrLfAndNulAcrossBufferBoundaries`（buffer 1〜5・64 の境界をまたぐ CRLF、末尾の CR、後の buffer の NUL）を足した。probe の生の hash も stream に戻した。`PlayerCompatibility` の doc の cref は `Sha256(System.IO.Stream)` にした |

直した後: `SampleGame\.Tests\.Editor\.Build\.(PlayerInputFilesTests|PlayerCompatibilityTests|PlayerOverlayLaunchTests|PlayerBaseInstallTests)\.` で total 37・passed 37・failed 0、step `passed`・exit 0、自然終了。`contract-audit` errors 0・warnings 0。動作確認は流し直していない（driver・基盤・checkout の操作の経路は変わらず、指紋の値の比較は判定 C の T3 が最終の head で取る）。

再レビュー（PR #292 の comment、2026-12-15、読んだ head `62430368`・HANDOFF `05ccc250`）: GO。前回の Major は解消、追加の阻害の指摘なし。T3 を動作確認として流し直さず、判定 C の最終の head で 1 回取る扱いを支持。

### 差し戻し 1 巡目（発見 C の D1 と独立レビューの B-1。修正 `1f607335`）

- 阻害の指摘（発見 C の D1、独立レビューの B-1。同じ 2 行）: `ContentDirectorySession` の上書きの root の版の読みが `BuildContentRoot`（`ScriptableObject`）に `?.` を使っていた。private static の `OverlayUnityVersion(Layer?)` を足し、`Root` を変数に取って `!= null` で確かめてから `OverlayBase?.UnityVersion`（`BuildContentOverlayBase` は C# の class）を読む。Warning の位置と投げない契約（§2.6）は変えていない。
- 同じ巡で直した非阻害の指摘: `ContentCompatibilityFactKeys.EngineVersion` の doc を値を比べない規則に合わせた（発見 C の N1）。`ContentCompatibilityEnvelope` の `<remarks>` を 1 つにした（発見 C の N2）。`ContentAcquireLauncher.cs:479` の「版の読み」の古い注記を消した（独立レビューの後続の入力 1）。`PlayerCompatibilityTests.Record_RoundTrips_AndRejectsATamperedFileList` に、後の版（3）の記録を読まない assert を足した（独立レビューの後続の入力 3。拒否の実装は前から在る）。
- T1: `OneStarMaker\.Tests\.Editor\.Build\.(ContentDirectorySessionTests|ContentOverlaySessionTests|OverlayDirectoryProviderTests|OverlayRootRecordTests|Units\.ContentUnitOverlaySessionTests|Units\.ContentUnitOverlayStartupTests)\.` で total 101・passed 101・failed 0、step `passed`・exit 0、自然終了。`SampleGame\.Tests\.Editor\.Build\.(PlayerCompatibilityTests|ContentAcquireLauncherTests)\.` で total 57・passed 57・failed 0、step `passed`・exit 0、自然終了（前の run の import の間に入れた 2 file の直しを compile に確実に含めるため、別に流した）。offline の `ContentResolutionOfflineTests` 72 passed。`contract-audit` errors 0・warnings 0。どれも修正の後の tree（`1f607335` と同じ）で取った。
- T1 の各 run を取った head（独立レビューの後続の入力 5）: 1 回目（1771 件）と 2 回目（77 件）は `e1f54816` の前の作業ツリー（commit の整理の前。implementation head `de057598` と同じ製品の code）、3 回目（37 件。外部実装レビューの修正の後）は `62430368` と同じ tree、この巡の 2 回（101 件・57 件）は `1f607335` と同じ tree。

### 後続へ送る事（現在の問いを阻害しない）

- `ContentCacheDamage.cs:86` の注記は `CompatibilityMismatch` の原因に「Unity の版」を挙げているが、Unity の版はもう原因にならない。§4 が `ContentCacheDamage` を差分に入れないと決めているので直していない。Phase D で直すか、後続へ送る。
- `.agents/skills/osm-unity-editor/references/editor-eval-facts.md`「新しい worktree の Content の候補」の「installed の候補は manifest の `unityVersion` を照合する」は、このスライスで事実でなくなる。Phase D の harvest で直す。
- Architecture 13 章の互換の基準の engine の版を `ContentManifestValidation` の定数とする記述（独立レビューの後続の入力 2）。Phase D の harvest で 13 章を直す時に一緒に直す。
- 単位の上書きの base の記録（`ContentUnitBaseRecord.cs:75`）は、最初の単位の manifest の Unity の版を記録する。単位ごとに版が違いうるようになったので、この記録の版の意味が定まらない（独立レビューの後続の入力 4。照合には使わない）。後続のスライスへ送る（program の「S4-3b-3 から移送した入力」）。

### テスト（T0・T1）

- `contract-audit`: errors 0・warnings 0。offline の `ContentResolutionOfflineTests`: 72 passed、0 failed。`tools/Harness/tests/ScenarioDriver.Tests.ps1`: 22 executed、0 failed（driver の直しの後にも流した）。
- 起点 filter（§5.1 の仮の filter に、変えた型を使う test の class を足した。`OneStarMaker\.Tests\.(BuildContent\.Distribution|ContentResolution|Editor\.Build)\.|SampleGame\.Tests\.Editor\.Build\.(PlayerCompatibilityTests|PlayerInputFilesTests|PlayerBaseInstallTests|PlayerOverlayLaunchTests|BuildContentDirectoryIntegrationTests|EditorSnapshotCandidateIntegrationTests|OverlayFromLocalEditsIntegrationTests|OverlayRegistrationIntegrationTests|PublishedOriginAcquireIntegrationTests|PurposeBuildIndexIntegrationTests|RegisteredDirectoryRouteIntegrationTests|ContentInstallTestOperationTests|ContentUnitAcquireStepTests|PlayEntryUnitCandidatesTests|PlayEntryUnitTransactionTests)\.`、`-WithGraphics` なし、`watch-unity-run.ps1` 越し）: compile error 0。total 1771・passed 1754・failed 17。XML の完成の後に既知の終了 stall で見張りが止めた（`forcedStop`。T1 なので成功証拠にしない）。failed の内訳: (a) `OneStarMaker.Tests.Editor.Build.PlayerKindEndToEndTests` の 13 件は `[Explicit]` の E2E で、namespace が filter に当たって走った（`S41_RUN_ID` が無いと止まる。filter の誤りで、この変更の失敗ではない。判定 C の filter では外す）。(b) AC6・AC7 の 3 件は test の fixture の誤り（B 適応 5 の target、単位の case の祖先）。(c) `ContentCacheSweepTests` の 1 件（B 適応 3）。
- 直した後の 2 回目（`OneStarMaker\.Tests\.(BuildContent\.Distribution\.ContentCacheSweepTests|Editor\.Build\.ContentDirectorySessionTests)\.`）: total 77・passed 77・failed 0、step `passed`・exit 0、自然終了（強制の停止なし）。
- 判定必須テストのうち、1 回目で Passed だった物: AC1・AC4・AC5・AC8 の Unity の test、AC9・AC10。AC6・AC7 は 2 回目で Passed。

### 未実行

- 全 EditMode 回帰（全回帰ゲートで流す）、誤った実装の patch の run（判定 C）、T3 の判定の run（判定 C）。
- 1 回目の filter のうち、2 回目で流し直していない class は、2 回目の後に code を変えていない（変えたのは T3 の driver だけ）。

### 動作確認

- 対象 head: `e1f54816`（実装の commit を整理する前の head。implementation head `de057598` との tree の差は、上の B 適応 6 の driver の `compare` の書き方だけ）。
- 実行担当・環境: B の session（AI）、この PC。`pwsh -NoProfile -File tools/s43b3-eol-fingerprint.ps1 -RunId oc1 -Head e1f54816`。X・Y は基盤が新しく作った（`<主の worktree の親>\osm-v\s43b3-X`・`s43b3-Y`）。原記録は driver のある checkout の `TestResults/scenario/s43b3/oc1/`（Git 外）。
- 生の観測: driver の exit 0。`eol-x`・`eol-y`・`compare` の `case-end` は全て `base` が `ok`。batch は 2 回とも `exited`・終了コード 0・`forced` 偽（process の handle の signal あり）。`eol-y` の外部 command は終了コード 0。X・Y の `before`・`restore-before`・`after` の `git status --porcelain` は全て空で、`restore` の `gitStatusSame` は真（隔離なし）。`compare`: 3 file（`Packages/manifest.json`・`Packages/packages-lock.json`・`ProjectSettings/ProjectVersion.txt`）とも生の SHA-256 が X と Y で違い、正規化した SHA-256 は X と Y で同じ。指紋の digest は X・Y とも `275c499f…`（同じ）。違いの一覧は空（記録は `null` と書いた。上の B 適応 6 で空の配列に直した）。X の記録の 40 file のうち、生の hash と正規化した hash が違うのは 3 file。
- 検証経路の期待と違う観測と、B への差し戻し: なし。§5.3 の未知の 2 点（書き直した Y の checkout を基盤が通すか、batch の import が指紋に入る file を書き換えるか）は、通した・書き換えなかった（status が空）。
- `未実施` の条件と理由・担当: なし。

## 7. Phase C

### 発見 C（1 巡目、2026-12-15）

- 種別: 発見
- 使用した evidence bundle の取得案内・状態: 未生成（発見 C は commit で固定した差分 `1de8d7d7..62430368` を git で読んだ。引き継いだ commit は `ed843d58`）
- 構造適合: §3 の責務マップと一致する。変えた file は §3 の表の file と test だけで、`ContentOverlayReuse`・`ContentCacheDamage`・`.gitattributes` は差分に無い（§4）。asmdef の参照・公開 API の log の型は足していない。Warning は `ContentDirectorySession` の internal static に置き、base と索引の版は予約の中の再検証の callback（`ContentDirectoryLayers.Register`・`RegisterUnits` が native の登録の前に呼ぶ）、上書きの root の版は登録の成功の後で、§2.6 の位置と一致する。公開の要求の型の引数の削除は、型の違い（string と int）で旧い呼び方が compile で止まり、黙って別の引数に束縛されない。`ContentDirectorySession` は 500 行を超えるが、足した責務は登録の口の通知だけで §3 の判断のとおり。
- 誤った実装の patch の言明の読み（9 件、Unity を使わない）: P1・P2・P2b・P3b・P4d・P5・P6b・P7・P8 とも、限定 filter に入り、誤りを入れる所に test が到達し、assert が結果を観測する経路を code で確かめた。赤にならない理由を示せる言明は無い。判定 C の patch の run にそのまま残す。
- 現在の問いを阻害する findings:
  - **D1 Unity の偽 null に `?.` を使っている（常時契約「Unity の偽 null を忘れない」と、§2.7 の本文へ転記した実装制約に違反）。** `ContentDirectorySession.cs:183` の `session.OverlayLayer?.Root?.OverlayBase?.UnityVersion` と `:346` の `_layers.Overlay?.Root?.OverlayBase?.UnityVersion`。`Layer.Root` は `BuildContentRoot`（`ScriptableObject`。`BuildContentRoot.cs:61`）で、native の登録の解除で破棄されうる `UnityEngine.Object` である。既存の code は同じ値を `Root!.`（`ContentDirectoryLayers.cs:219`、`RegisteredDirectoryProvider.cs:88`）で読み、`?.` を使っていない。contract-audit は偽 null を検査しない（errors 0 は根拠にならない）。今の経路では登録の直後なので実害は出にくいが、静的な契約違反である。直し方の例: `Layer` は C# の class なので `layer?.Root` までは使ってよく、`Root` は `== null` で判定する（`var root = layer?.Root; return root == null ? null : root.OverlayBase?.UnityVersion;`。`BuildContentOverlayBase` は `UnityEngine.Object` でない）。B 適応で直す（§2.6 の位置と投げない契約は変えない）。
- 後続スライスへ移送する findings（現在の問いを阻害しない。B が D1 と同じ巡で直してよい）:
  - N1 `ContentCompatibilityFactKeys.cs:21` の `EngineVersion` の doc が「互換の基準の値と ordinal で完全一致させる」のままで、このスライスの規則（値を比べない）と食い違う。公開の定数の doc なので、D1 の修正と一緒に直すか、Phase D の harvest で直す。
  - N2 `ContentCompatibilityEnvelope` の class の doc に `<remarks>` が 2 つある（このスライスが 1 つ足した）。1 つにまとめる。
  - N3 §6 の「後続へ送る事」の 2 件（`ContentCacheDamage.cs:86` の注記、`editor-eval-facts.md`）は今のまま。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由: `pwsh tools/contract-audit.ps1`（`ed843d58` の worktree。errors 0・warnings 0）。Unity のテストは流していない（発見 C は読むだけ。D1 は静的な違反で、再現に実行は要らない）。
- テスト結果: なし（Unity の実行なし）
- 判定必須のうち未実行: 全て（判定 C で流す）
- 検証の後に head が変わった場合の再利用: なし（検証の前）
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし
- 未確認事項: なし
- 担当・モデル: AI（Claude Code、Anthropic）、Phase B・動作確認と別の新しい session。巡ごとの経過は PR のコメントにある。

### 発見 C（2 巡目、2026-12-15）

- 読んだ物: 修正差分 `62430368..1f607335`（引き継いだ commit `6f2e355f`。`1f607335..6f2e355f` は HANDOFF だけ）と、その影響の経路。
- 結果: **阻害の指摘なし。** D1 は解消した: `OverlayUnityVersion` は `Layer`（C# の class）を `== null`、`Root`（`BuildContentRoot`、`ScriptableObject`）を `!=` で確かめ、`?.` は `OverlayBase`（`UnityEngine.Object` でない C# の class）にだけ使う。null の確かめ方を変えただけで、Warning の処理の外へ投げる道は足していない。Warning の位置（session の生成の後・`Failure == null` の時）は §2.6 のまま。`1de8d7d7..1f607335` の足した行に、他に `UnityEngine.Object` への `?.`・`??`・`is null` は無い。N1・N2 は解消（`EngineVersionMismatch` の doc を含め、engine の版を比べる記述は Runtime に残っていない）。足した assert（schema 3 を読まない）は既存の `FromJson` の拒否（`PlayerCompatibility.cs:130`）を見る。
- patch の言明: 修正差分は上書きの root の版の読み（2 か所と helper）と doc・test の assert だけで、9 件の誤りから名指しの test の assert までの経路（P4d・P5 は base・索引の callback、AC8 の P3b は `ContentDeliveryFailureMatrixTests`）に届かない。1 巡目の読みのまま判定 C に残す。
- テスト: `pwsh tools/contract-audit.ps1`（`6f2e355f` の worktree）errors 0・warnings 0。Unity は流していない（読むだけ）。
- 担当・モデル: AI（Claude Code、Anthropic）、1 巡目・B と別の新しい session。

### 判定 C（2026-12-15）

- 種別: 判定。implementation head `1f607335`、run を取った head `7813303e`（head との差分は HANDOFF だけ。ローカル tag `evidence/s4-3b-3-compat-policy/1`）。担当: AI（Claude Code、Anthropic）、B・発見 C・独立レビューと別の新しい session。判断担当が Unity・T3 も流した（実行担当は分けていない）。
- 固定の確かめ: 起動指示の SHA `7813303e` と HEAD が一致、作業ツリーは clean、implementation head `1f607335` から HEAD の差分は HANDOFF だけ、PR #292 の head も `7813303e`。PR の新着は発見 C（2 巡目）の後に無かった。
- T0: `contract-audit` errors 0・warnings 0。offline の `ContentResolutionOfflineTests` 72 passed・0 failed（AC3 の `Compat_EngineVersion_IsRecordedNotCompared`、AC8 の `Compat_OlderRootSchema_IsRejected`・`Compat_MalformedSchema_IsRejected` を含む）。
- 限定 run（patch なし。filter は §6 の判定必須テストの class: `ContentManifestValidationTests`・`ContentRevisionIndexTests`・`ContentDeliveryFailureMatrixTests`・`ContentInstallerTests`・`ContentDirectorySessionTests`・`PlayerCompatibilityTests`・`PlayerInputFilesTests` の全体と `ContentUnitAcquisitionTests.AcquiresUnitWhoseManifestUnityDiffersFromIndex`。`-WithGraphics` なし、`watch-unity-run.ps1` 越し）: total 94・passed 94・failed 0、step `passed`・exit 0、見張りの `forcedStop` 偽（自然終了）、compile error 0。§6 の判定必須の 11 method が期待の件数（AC1 2・AC4 1・AC5 2+1・AC6 2・AC7 1・AC8 4+1+1・AC9 1・AC10 1）で全て `Passed`。
  - 1 回目の限定 run は、新しい worktree の初回の import の途中で Unity が `crnlib_malloc: out of memory`（texture の圧縮）で落ちた（終了コード 256、XML なし、test は走っていない）。同じ時刻に T3 の X・Y の batch の import と、別の担当の Editor が動いていた。実行環境の資源の不足で、判定の入力にしない（原記録は bundle に残す）。他の Unity の run が無い時に同じ filter で取り直した物が上の run。
- 誤った実装の patch の run（§5.2 の 9 件。patch の file は判定 C の担当が言明から書いた）: 9 件とも名指しの test が赤。Unity の 8 run は全て XML 完成・94 件実行・compile error 0・見張りの `forcedStop` 偽。

  | patch | Failed | 名指しの test の赤の理由（XML の message） | 名指しの外の赤 |
  |---|---|---|---|
  | P1 | 4/94 | `AcceptsAnotherUnityVersion` の 2 case: `Manifest Unity version is not this Unity.` | AC4、AC6 の `revision`（同じ照合で取得・install が拒まれる） |
  | P2（offline） | 24/72 | `Compat_EngineVersion_IsRecordedNotCompared`: 期待 `Compatible`、実際 `EngineVersionMismatch` | 固定の版と違う engine の事実を使う他の互換の test |
  | P2b | 2/94 | `AcquiresUnitWhoseManifestUnityDiffersFromIndex`: `UnitFailed`（`CompatibilityMismatch: Manifest Unity version does not match the request.`） | AC6 の `units` |
  | P3b | 1/94 | `ManifestMismatch_ReturnsStructuredFailure` の manifest 2・要求 3 の case: 例外が期待で null | なし |
  | P4d | 2/94 | `WarnsBeforeNativeRegistrationFailure` の 2 case: native の呼び出しの時点の Warning が 0 行 | なし |
  | P5 | 1/94 | `NoCompatWarningWhenBuildUnityMatches`: 期待 0 行、実際 1 行 | なし |
  | P6b | 3/94 | `ContentManifestValidationTests.RejectsBlankUnityVersion` の 2 case（例外が null）、`ContentRevisionIndexTests.RejectsBlankUnityVersion`（期待 `InvalidIndex`、実際 `None`） | なし |
  | P7 | 2/94 | `HashesFileWithNulAsBytes`: hash の不一致 | `HandlesCrLfAndNulAcrossBufferBoundaries` |
  | P8 | 2/94 | `NormalizesCrLfWhenFileHasNoNul`: hash の不一致 | `HandlesCrLfAndNulAcrossBufferBoundaries` |

  patch の run の後、製品の file は HEAD と同じ内容に戻った（内容の比較）。Unity が書き換えた tracked の file は無い。
- T3（AC11、run `judge-c1`、commit `7813303e`、X・Y は `osm-v/s43b3-X`・`s43b3-Y`）: 合格。driver の exit 0、`eol-x`・`eol-y`・`compare` の `case-end` は全て `base` が `ok`、batch は 2 回とも signal あり・終了コード 0・強制なし（判断担当は止めていない）、外部 command は終了コード 0。X・Y の `before`・`restore-before`・`after` の `git status --porcelain` は全て空、`restore` の `gitStatusSame` 真。2 つの probe の記録（各 40 file）を判断担当が直接読んだ: 3 file（`Packages/manifest.json`・`Packages/packages-lock.json`・`ProjectSettings/ProjectVersion.txt`）とも生の SHA-256 は X と Y で違い（前提が成り立つ）、正規化した SHA-256 は一致、3 file の外に生の hash の違いは無い、指紋の digest は X・Y とも `275c499f…`、`Compare` と同じ規則の違いの一覧は空。
- **判定 C の結論: GO。** 版の方針の軸（AC1・AC3〜AC8）: GO。AC1・AC4・AC5・AC6・AC7・AC8 は限定 run、AC3・AC8 の offline の行は offline の run で成り立ち、P1・P2・P2b・P3b・P4d・P5・P6b が赤。改行の軸（AC9〜AC11）: GO。AC9・AC10 は限定 run、AC11 は T3 で成り立ち、P7・P8 が赤。§2.3 の不変条件 I-1〜I-4 を破る反例は見つかっていない。§2.7 の停止規則により GO で終える。
  - 現在の問いを阻害する指摘: なし。後続へ移送する指摘: なし。
  - 検証の後に head が変わった場合の再利用: なし（判定の後に製品は変わっていない）。
  - evidence bundle: 判定 C の evidence bundle 1 と、証拠の監査用の blind bundle を Artifact Storage に stage した（取得案内の所在と状態は §0）。
  - 全回帰ゲート: `未実施`（証拠の監査の PASS と所見の突き合わせの後）。

## 8. Phase C'

### 独立レビュー（1 巡目、2026-12-15）

- 種別: 独立レビュー（検証の前）。入力: 独立レビュー用の blind bundle（固定差分 `1de8d7d7..62430368`、凍結した Phase A、所見を含まない Phase B の結果、T0・T1。ローカル固定、取得と package hash の照合は通った）と、`62430368` の source（`docs/handoff/` を除く）。PR・HANDOFF・他の担当の所見は読んでいない。
- 現在の問いを阻害する指摘: B-1 `ContentDirectorySession.cs:183`・`:346` が `BuildContentRoot`（`ScriptableObject`）に `?.` を使う（常時契約「Unity の偽 null」と §2.7 の転記した制約）。I-3 を破る順序は組めなかった。→ §6 の差し戻し 1 巡目で修正。
- 後続の入力: (1) `ContentAcquireLauncher.cs:479` の古い注記、(2) 13 章の基準の engine の版の古い記述、(3) `player-compat.json` の後の版を拒む test が無くなった、(4) `ContentUnitBaseRecord.cs:75` の版の意味、(5) T1 の run3 と各 run の head が Phase B の結果に無い、動作確認が固定の buffer の前の hash 関数で取られた。
- 見られなかった範囲: Harness の scenario 基盤の内部、`ContentDirectoryLayers` の巻き戻しの全体、`docs-audit`、18 章と 35 章。
- 独立性: Claude Opus 5.5 の新しい session（Phase B と同じ系列の可能性があり、共通の盲点がありうる。`独立性制約あり`）。新しい session・固定入力・所見の隔離は満たした。報告の原本は repo の外（独立レビューの担当の置き場）。
- 証拠の監査: 未実施

### 独立レビュー（2 巡目、2026-12-15）

- 入力: 修正差分 `62430368..1f607335`、§8 の C' 用決定記録（版 1）、修正の後の T1 の bundle（`1f607335` の detached worktree で取得し、package hash の照合は通った）。PR・HANDOFF・他の担当の所見は読んでいない。
- 現在の問いを阻害する指摘: なし。B-1 は解消（`OverlayUnityVersion` が `Root` を `!= null` で判定し、`?.` は `UnityEngine.Object` でない `OverlayBase` にだけ。例外の経路は無く、I-3 を破る順序は組めなかった）。
- C' 用決定記録（版 1）への異議: なし（後続の入力 1・3 は解消を確かめた。2・4 の送りは凍結条件の意味・合否を変えない。5 は HANDOFF が入力に無いので確かめていない）。
- 見られなかった範囲: 修正の後の T1 を取った head（step.json に head が無い）、HANDOFF §6 の追記、1 巡目で見られなかった範囲（修正差分は届かない）。
- 独立性: Claude Opus 5.5 の 1 巡目と同じ session の続き（Phase B と同じ系列の可能性。`独立性制約あり`）。報告の原本は repo の外（独立レビューの担当の置き場）。

#### C' 用決定記録（版 1、独立レビューの 1 巡目の指摘への決定）

- B-1: 採用。`1f607335` で、`Root` を `!= null` で確かめる形に直した（`OverlayUnityVersion`）。
- 後続の入力 1: 採用。注記を消した（`1f607335`）。
- 後続の入力 2: Phase D の harvest で 13 章と一緒に直す。
- 後続の入力 3: 採用。後の版（3）の記録を読まない assert を足した（`1f607335`）。
- 後続の入力 4: 後続のスライスへ送る（照合に使わない記録の意味の問題で、このスライスの問いを阻害しない）。
- 後続の入力 5: §6 に T1 の各 run の head を書き足した。動作確認は経路の確認で、指紋の値は判定 C の T3 が最終の head で取る。

## 9. Phase D

（未着手）
