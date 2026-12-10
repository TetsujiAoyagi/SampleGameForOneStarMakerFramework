# S4-3c-4 検証と集計の費用（HANDOFF、Phase A revision 1）

## 0. メタデータ

- type: `slice`
- status: `D`（全回帰ゲート通過（`93898d47`）。owner がマージを指示済み。Phase D の保存・引渡し確認と harvest は §9 に済んだ。本書の削除は次の commit）
- branch: `claude/s4-3c-4-verify-cost`
- implementation base commit: `4e2bcfbf`（`develop` の head、2026-12-10。PR #257 のマージ）
- implementation head commit: `93898d47fadb4fefde84c186fccf51af66852059`
- A3 凍結記録: owner（root）が 2026-12-10 に凍結した。対象は revision 1（外部計画レビュー 2 巡目を反映した commit `b1240966` の本文。この凍結の記録だけを足した commit が凍結版）。根拠: 外部計画レビュー 2 巡目（PR #259）の「残る P1 1 件を閉じた後の A3 凍結を推奨」と、その対応の後に凍結するという owner の会話での指示（「その対応終わったら凍結しよ」）。§2.7 の D-4 には owner の個別の答えが無いまま凍結した。計画はどちらの答えでも変わらず、既定（使うたびの全 hash のまま）で進む。D-4 は owner の答えを待つ事項として残す（このスライスを止めない）
- risk: `high`（検証していない bytes を使わない、という契約の実装そのもの（hash の計算）と、置き場の外を辿らない・使用量を物理の bytes で数える、という削除の安全の実装（木の走査）を書き換える。公開 API を 1 つ足す）
- owner: root（依頼者）
- created: 2026-12-10
- expires: 2027-01-31、または Phase D の harvest
- harvest to: `unity/Assets/Docs/Architecture/13-resource-system.md`「DIST transport と disk cache の境界」の「まだ保証しないこと」（取消を見ない区間の長さ。契約の文は Phase B が実装と一緒に書き換える）、`docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`（§1 の実測と判定 C の実測）、`docs/handoff/CONTENT_CACHE_STRATEGY.md` §6.1 の S4-3c-4 の行と `PLAY_CONTENT_RESOLUTION_PROGRAM.md` §8（結論の pointer）
- 上位の計画: [CONTENT_CACHE_STRATEGY.md](CONTENT_CACHE_STRATEGY.md)（A0。§2.3 の G7、§2.4 の (1)(2)、§3.1 の原則 6、§3.5、§6.1 の 3 行目、§8 の S4-3c-4、§10 の「後で owner に返す判断」、§12）と、[PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md) の「S4-3c-3 から移送した入力」の S4-3c-4 の項
- Phase A snapshot の取得案内・状態: 不要（機械向けの期待値 file と照合 script は作らない。§5）
- Phase B result snapshot の取得案内・状態: 不要（§5 は照合 script を使わない。T1 の生の結果はこの PC の `TestResults/s4-3c-4-b-t1/`。判定 C の証拠ではない）
- evidence bundle の取得案内・状態: ローカル固定済み（未昇格）。task `content-cache-verify-cost` に判定 C の生の結果の bundle を 2 つ、`evidence stage` で置き、どちらも別 process の fetch で確かめた。judge-1（限定 run・patch の run 23・T3。P1〜P9・P11・P14〜P23 と T3 はここから再利用）と judge-2（取り直しの限定 run・P10・P12・P13 と、再利用の表・`D`）。取得案内は main checkout の git 管理外の取得案内の置き場にある（引渡し先: 進行役・Phase D の owner。file 名は判断担当の最終メッセージで渡す）
- C' blind bundle の取得案内・状態: ローカル固定済み（未昇格）。証拠の監査の 1 巡目の入力を `evidence stage` で置き、別 process の fetch で確かめた。所見を含まない取得案内が上と同じ置き場にある（引渡し先: C' の担当・進行役。file 名は判断担当の最終メッセージで渡す）
- 引継ぎ票:
  - 次の Phase・役割: Phase D（保存・引渡し確認、harvest、HANDOFF の削除）の担当。全回帰ゲートは implementation head `93898d47` で通過した（§7 の「全回帰ゲート」）。
  - owner の決定（2026-12-10、会話で。進行役が受けた）: (1) 全回帰ゲートを通ったら Phase D を行い、マージして後始末する（マージの判断。task 終了の Decision は `chat:20261210T0337Z:content-cache-verify-cost:completed`）。(2) D-4 の答え: 使うたびの全 hash のままにする（指紋の照合などの検証を省く形は今は採らない）。待ちが実際に困る所まで来たら改めて検討する（PR #259 の issuecomment-7574364144）。
  - 次の作業: osm-workflow の SKILL の Phase D と `review-evidence.md` の「Phase D の保存・引渡し確認」に従う。(a) 採用した Evidence（judge-1・judge-2・C' の blind bundle の stage と別 process の fetch の確認済みの結果、全回帰ゲートの `TestResults/s4-3c-4-gate/`、T1・動作確認の生の記録）の保存・引渡しの確認と、`evidence schedule status` の確認（`passed` 以外は直さず記録する）。(b) §9 に、C と C' の突き合わせ（§8 の進行役の記録）、上の owner の決定、D-4 の答え、外部実装レビュー（PR #259 の 2026-12-10T03:29 のコメント、対象 `3bb32e86`。新しい阻害なし）、全回帰ゲートの読み（step の exit 2 と Inconclusive）を書く。§2.7 の D-4 と「未決事項」を owner の答えで閉じる。(c) harvest（§0 の harvest to）: 13 章の「まだ保証しないこと」ほかの恒久の知見、`CONTENT_DIRECTORY_BUILD_FACTS.md` に §1 と判定 C の実測、`CONTENT_CACHE_STRATEGY.md` §6.1 の S4-3c-4 の行を済みにして D-4 の答えを記録する（指紋の行は足さない）、`PLAY_CONTENT_RESOLUTION_PROGRAM.md` に結論の pointer と「S4-3c-4 から移送した入力」（§7 の発見 C の後続の入力: 大小文字を区別する directory で disk の名前だけが違う entry が判定できないのまま残る。§2.4 の後続の問い。全回帰ゲートで分かった Inconclusive の run の終了コード 2 の観測）。(d) harvest の記録 commit を切り、続けて HANDOFF を削除する commit を切る（S4-3c-3 の `5b6b98db`・`2baf4630` と同じ形）。
  - 読む範囲: 全文（harvest のため）。
  - 必要な権限: Artifact Storage の通常操作（`evidence schedule status`、必要なら fetch。`tools/Artifacts/README.md` の事前承認の範囲）。push・PR の本文・マージ・task の終了・後始末は進行役が行う。
  - 停止規則: 製品の code・test・`tools/` を変えない（文書と HANDOFF だけ）。保存・引渡しに未完了が在れば、その事実を §9 に書き、HANDOFF の削除はせずに終える。
  - 引き渡さないもの: なし。
- 進行役の運用（Phase B から全回帰ゲートまで、全ての担当に当てる）:
  - owner は途中で答えられない。担当は確認や承認を求めて待たない。止まるのは停止規則と、人間に返す判断（osm-workflow の SKILL の「人間に返す判断」）に当たった時だけで、その時は理由を最終メッセージに書いて終える。
  - 担当は他の担当・session を起こさない（担当の中の subagent は使ってよい）。
  - 担当は commit までを行い、push と PR の状態ブロックの更新は進行役が行う。担当は PR の本文を編集しない。
  - Unity の test の run は `tools/Harness/watch-unity-run.ps1` 越しに起こし、その process の終了を待つ。終了 stall は `tools/Harness/README.md` の停止規則に従う。

## 1. 目的と対象外

- 目的: OSM を使う開発者が、content の検証の信頼（Unity に渡す bytes は全て、使う時に manifest と照合し直してある）を保ったまま、cache の大きさと Play の回数に比例して増える検証と集計の待ちを減らす。
- 利用者: (a) 編集する開発者（1 台の PC に複数の checkout を持ち、1 つの cache root を分け合う）。(b) 遊ぶだけの人（source を持たず、content だけで Play する）。(c) host application を作る人（cache root・予算・根を扱う code を書く）。

（2 欄は A0（上位の計画の §1・§3.1 の原則 6・§3.5）から、このスライスが答える部分を切り出して書いた。A0 の文言そのものは変えていないので、A2 の前の人間の承認は要らない。）

- 対象外（所有は §2.4）: 使うたびの全 hash を指紋の照合に置き換えること（検証を省く形）、同じ Play の中の全 hash の回数を減らすこと（候補の選択・起動・登録の 3 回）、entry の bytes を記録から足して木を歩かないこと、cache root の lock の範囲、合間の回収を background へ移すこと、Editor の側（publish・上書き・snapshot）の hash、Player の実装、UI。
- 現況（base `4e2bcfbf` で読み、2026-12-10 にこの PC の Editor で測った）:
  - **全 hash の回数（code を読んで数えた。実行して数えた値ではない）。** 以下「H」は 1 つの entry の全 file を 1 回 hash すること（`ContentDeliveryFiles.VerifyTree` の 1 回）。installed の entry の H は全て `InstalledRevisionVerifier.ReadVerifiedManifest`（`InstalledRevisionVerifier.cs:128`）を通り、他は staging の検証（`ContentInstaller.cs:125`）だけである。S4-3c-2 が再利用の検証の重複を除いた後の値:

| 経路（1 つの entry あたり） | 上位の計画 §2.4（`e693748b`） | 今 |
|---|---|---|
| 単位の revision の Editor Play。cache に在り、候補が見つかる | 3H | 3H（候補の選択 `ContentUnitIndexSearch.cs:132`、起動 `ContentUnitStartup.cs:319`、登録の予約 `ContentDirectorySession.cs:213`） |
| 同。候補が無く、取得が `AlreadyInstalled` | 6H | 5H |
| 同。空の cache から取得 | 5H | 5H（1 つは staging） |
| Play の途中の要求。cache に無い | 2H | 2H（1 つは staging） |
| 同。cache に在って未登録 | 3H | 2H |
| 先読みの後の要求 | 5H | 4H |
| 単位に分けない目的 build の Play。候補が見つかる | 4H | 3H |
| 同。取得を経る | 7〜8H | 5H |

  同じ entry の 2 つの H の間では、どの経路でも lease か transaction lock を 1 度返している（同じ lease の中の重複は無い）。例外は Play の外の `ContentSourceAdvisor.InspectInstalled`（`ContentSourceAdvisor.cs:20`、`:27`〜`29`。source の hash の公開の口 `Inspect`（`:46`）とは別）で、`Verify`（1H）の直後に `ReadValidatedManifestInsideLease`（1H）を呼ぶ。`VerifyWithManifest` で同じ結果を 1H で得られる（S4-3c-2 が再利用の検証に使った口）。
  - **木の走査の回数。** `Inspect`（`InspectCore`、`ContentCacheStore.cs:297`）は entry ごとの `Measure`（`:328`）と `MeasureManagedUsage`（`:347`。installed・staging・tombstone・indexes を歩く）で、installed をおよそ 2 回歩く。Editor の Play の押下 1 回（単位の revision、候補が見つかる）で `Inspect` が 2 回走る: host の予算の照合（`ContentRetentionHost.cs:48` の `RecordedBudget` が `Store.Inspect()` を丸ごと呼ぶ。S4-3c-3 の発見 C の後続の入力）と、候補の選択（`PlayEntryCandidates.cs:75`）。cache に無い単位の要求の取得 1 回で `InspectCore` 4 回・`MeasureManagedUsage` 6 回（追い出し 1 件ごとに +1）・`SweepUnsafe(All)` 2 回が走る（`CheckDemandFits`、`ObserveArrival`、installer の `MakeRoom`、`Finish`）。
  - **実測 1（1H の内訳）。** SampleGame の installed の revision 1 つ（`spring-full`、253 file、6,671,508 bytes、最大の file 1,029,880 bytes、中央値 17,484 bytes）を、Editor（6000.6.9f1、Mono 6.13.0、16 論理 CPU）の background thread で 5 回測った（warm。2 回目以降の値の範囲）:

| 段 | ms |
|---|---|
| `InstalledRevisionVerifier.VerifyInsideLease`（製品の 1H。receipt・manifest の読みと検証を含む） | 809〜862 |
| うち file ごとの `ContentDeliveryFiles.Sha256(path)`（製品の hash の部分） | 604〜607 |
| 参考: 同じ file を 4 KiB ずつ読むだけ（hash なし） | 102〜109 |
| 参考: 同じ file の open と close だけ | 92〜147 |
| 参考: 木の列挙と属性（`GetFileSystemEntries` + `File.GetAttributes`） | 25〜27 |
| 参考: file ごとの `FileInfo.Length` | 25〜28 |

  - **実測 2（hash の実装）。** `SHA256.Create()` が返すのは `SHA256Managed`（managed の実装）で、memory の上の 8 MiB の hash に 598〜617 ms かかった（約 13 MiB/s）。`SHA256CryptoServiceProvider`・`SHA256Cng` も 597・594 ms で同じだった（Mono ではどれも managed）。Windows の CNG（`bcrypt.dll` の `BCryptHash`、SHA-256 の pseudo handle）を P/Invoke で呼ぶと、同じ 8 MiB が 4.0 ms（初回 44.6 ms）で、digest は一致した。上の entry の全 file を `File.ReadAllBytes` + `BCryptHash` で hash すると 114〜154 ms だった（製品の hash の部分 604〜607 ms に対して）。**1H の待ちの約 7 割は、hash の algorithm ではなく、その実装（managed）である。**
  - **実測 3（木の走査）。** 一時 directory に cache root を作り、installed の entry（1 entry = 256 file × 1 KiB、正しい receipt）を増やして、製品の `ContentCacheStore.Inspect()` と `Evict(long.MaxValue)`（片付けと走査だけで、何も消さない）を測った（3 回の範囲）:

| entry 数（file 数） | `Inspect` ms | `Evict(long.MaxValue)` ms |
|---|---|---|
| 1（256） | 96〜167 | 161〜165 |
| 8（2,048） | 740〜786 | 1,108〜1,138 |
| 32（8,192） | 2,930〜2,959 | 4,444〜4,505 |
| 128（32,768） | 13,776〜15,649 | 21,987〜24,796 |

  file 1 つあたり約 0.45 ms で、entry の数ではなく file の数に比例する。同じ 128 entry の installed（33,024 file）を、製品の歩き方（`Directory.GetFileSystemEntries` の後に item ごとに `File.GetAttributes`、file ごとに `new FileInfo(path).Length`）で歩くと 6,567〜7,147 ms、`DirectoryInfo.GetFileSystemInfos()` が返す item の `Attributes` と `Length`（列挙の時に OS が返す値）を使うと 258〜281 ms で、file 数と bytes の合計は一致した。名前だけの列挙は 165〜180 ms。**走査の待ちのほぼ全ては、item ごとに属性と大きさを OS に問い直す呼び出しである。**
  - **実測 4（cold と置き場）。** OS の file cache を空にする手段（管理者権限か再起動）を使っていないので、cold は測っていない。1 回だけ、まだ読まれていなかった D:（SATA の HDD）の上の entry を 4 KiB ずつ読むのに 3,731 ms かかった（2 回目以降は約 105 ms）。cache root の既定の置き場の在る C:（NVMe の SSD）に同じ entry を写した warm の値は、open と close 69〜103 ms、読むだけ 81〜89 ms、製品の hash 582〜597 ms で、D: の warm と変わらなかった。
  - **上位の計画の読みとの差。** 上位の計画 §2.4 の (2) は「1H が 5 MB で 645 ms かかる理由は未測定」とし、§3.5 は費用を回数（同じ entry を何度 hash するか）の問題として、余地を指紋の照合（検証を省く形）に置いた。実測では、warm の 1H の待ちの大半は hash の実装の定数で、木の走査の待ちのほぼ全ては属性の問い直しである。どちらも保証を変えずに減らせる。指紋の照合が保証を変えずには得られない利得は、cold で file の bytes を disk から読む時間（実測 4 の HDD の 1 回）だけになる。
  - **実測 5（列挙の値の時点）。** Editor の Mono で、directory を `DirectoryInfo.GetFileSystemInfos()` で列挙した後、値を読む前に file を 1 つ消し、別の file に 50 bytes 足した。消した file の item は `Attributes = Archive`・`Length = 100`（列挙の時の値）、足した file は `Length = 100`（足す前の値）を返した。**列挙の値は列挙の時点の写しで、読む時に OS へ問い直さない**（遅延で読む実装の `(FileAttributes)(-1)` は現れない）。
  - **測っていない事。** 実の Play の経路での全 hash の回数と bytes（上の回数は code を読んで数えた値）、確保 1 回と Play 1 回の lock を握る区間の内訳、cold の値（実測 4）。このスライスの判断はこれらに依らない（回数も lock も変えない）。後続の判断（§2.7 の D-4、§2.4）にこれらを使うなら、その時に測る。
- UC ごとの利用者の入力: なし（このスライスは利用者の入力を増やさず、変えない。公開の口 `ReadBudget` は host の作者が呼べるが、呼ぶ必要は無い（今の `Inspect().BudgetBytes` と同じ値を返す））。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 使うたびの全 hash と、使用量を物理の bytes で数える走査を残したまま（検証の信頼と削除の安全を変えずに）、検証と集計の待ちを測定の値に対して減らせるか。

### 2.1 用語

- **H**: §1 の定義（1 つの entry の全 file の 1 回の hash）。
- **native の hash**: Windows の CNG（`bcrypt.dll`）の SHA-256。同じ algorithm で、同じ入力に同じ digest を返す。
- **列挙の値**: directory の列挙が item ごとに返す属性（reparse point・directory）と大きさ。item ごとに `File.GetAttributes` / `FileInfo` で問い直した値ではない物。

### 2.2 進める最低条件

**不変条件（起きてはいけないこと）:**

- **I1 検証していない bytes が検証を通らない。** manifest の file の集合・size・SHA-256 と一致しない content は、どの経路（staging の検証、再利用・候補・起動・登録の検証、取得元からの受信の照合）でも検証を通らない。hash の計算が失敗した時は、検証を通さない。
  - 崩しうる既存の経路: `ContentDeliveryFiles.Sha256(string)` / `Sha256(byte[])`（`ContentDeliveryFiles.cs:36`〜`47`）を呼ぶ全ての所（`VerifyTree` の file ごとの照合 `:171`、`InstalledRevisionVerifier.ReadVerifiedManifest` の manifest の digest `InstalledRevisionVerifier.cs:120`、`ContentCacheStore.ClassifyInstalledUnsafe` の transport の digest `ContentCacheStore.Sweep.cs:277`、`ContentOriginGuard` の受信した bytes の digest `:133`）と、`ContentOriginGuard.GuardStream` の受信の途中の hash（`IncrementalHash`、`ContentOriginGuard.cs:246`）。native の呼び出しの失敗の状態（NTSTATUS）を見落とす、file の途中までしか hash しない（短い読み、`int` / `uint` の長さの桁あふれ）、hex の大小文字の違いで比較を外す、失敗を「一致した」と返す。
  - hash の口の呼び手（4e2bcfbf。A2 のアーキテクチャゲートが補った）: 上の 4 つのほかに `ContentOverlayDigest.cs:43`〜`44`（Player の上書きの照合）、`ContentUnitIndexSearch.cs:95`、`ContentUnitAcquisition.cs:556`、`ContentCacheStore.Units.cs:148`、`ContentRevisionIndex.cs:245`、`ContentPurposeIndex.cs:112`、`ContentOriginHead.cs:139`・`:157`、`ContentInstaller.cs:47`、`ContentSourceAdvisor.cs:69`。これらは呼び手を変えず、hash の失敗の時の扱いも今のまま（I2 の表）。
  - 探索した境界: `unity/Assets/OneStarMaker/Scripts/Runtime` の `SHA256` と `IncrementalHash` の全ての出現（`ContentDeliveryFiles.cs`、`ContentOriginGuard.cs`、`RevisionProcessLease.cs`）。`RevisionProcessLease.cs:117` の hash は lock の file の名前を作るだけで、bytes の検証ではないので対象外。Editor の側（`ContentTransportPublisher`、`ContentOverlayLocalSource`、`SceneSnapshotWriter` ほか）は検証の側ではない（作る側）ので対象外（§2.4）。
  - Player: `PlayerContentConfiguration.cs:32` が Player で installed の revision を検証するので、Player も同じ hash の口を通る。Player（IL2CPP）で `bcrypt.dll` を呼ぶ経路は確かめていないので、このスライスは native を Windows の Editor に限り、Player は今の managed のままにする（A1-2）。
- **I2 hash の失敗を破損と読まない。** native の hash が使えない・失敗した時、有効な entry を確定した破損として隔離しない（上位の計画 §3.3 の「判定できない」。S4-3c-2 の不変条件 8 と同じ主張）。
  - 崩しうる経路: `ContentCacheDamage.ClassifyFailure`（`ContentCacheDamage.cs:50`）は例外の型で判定できない／確定した破損を分ける（`IOException` は判定できない。`:69`〜`70`）。hash の失敗を `ContentDeliveryException(IntegrityMismatch)` や `FormatException` で投げると、確定した破損になる。hash の object を thread の間で共有すると、並行の hash が誤った digest を返し、`IntegrityMismatch` から確定した破損に落ちる。列挙の値を path で引く時に大小文字を区別すると、manifest が大小文字だけ違う directory の区切りを持つ entry（`Data/a.bin` と `data/b.bin`。`ContentManifestValidation.cs:150`〜`163` は file の path 全体の重複しか見ず、disk の上は同じ directory になる）で引き当てが外れ、`MissingFile`（確定した破損。`ContentCacheDamage.cs:84`〜`85`）になって、要求の取得が隔離と取り直しを繰り返す。
  - hash の失敗の時の呼び手ごとの扱い（今のまま。このスライスで変えない）: 検証の経路（`VerifyTree`、`ReadVerifiedManifest`、`ClassifyInstalledUnsafe`）は判定できないの失敗。`ContentCacheStore.Units.cs:151` は「記録なし」として飲み込む。`ContentUnitIndexSearch.cs:95` は try の外で、検索から例外がそのまま出る。`ContentOriginGuard` は受信の失敗。
- **I3 置き場の外を辿らない。** 木の走査（`VerifyTree` の列挙、`Measure`）は、今どおり reparse point の先へ進まない。`VerifyTree` は content の中の reparse point を見つけたら失敗し、`Measure` はその link 自身を 0 と数えて先を数えない。
  - 崩しうる経路: 列挙の値の属性に reparse point の印が入らない runtime（Mono の `FileSystemInfo` が列挙の値を持たず、後で問い直す・問い直さずに既定の値を返す）。directory の junction と file の symlink の両方。`SearchOption.AllDirectories` や `EnumerateFileSystemInfos` の再帰の指定で、junction の先へ進む。
- **I4 使用量は物理の bytes で数え、測れない部分を 0 と数えない。** `Measure` と `MeasureManagedUsage` は今どおりの bytes を返し、列挙・属性・大きさの読みが失敗した部分木は数えずに `Complete` を偽にする（S4-3c-3 の I6 の前提。13 章「使用量」）。
  - **測る時点の境界（外部計画レビュー 1 巡目の P1-1 で明示した）。** 値は directory の列挙の時点の写しである（実測 5）。列挙の後の変更（消えた file、伸びた file）は、その回の値に入らない。今の歩き方も item ごとの読みの時点の写しで、読みの後の変更は入らない（今との違いは、列挙と読みの間の窓が無くなること。その窓で消えた item を今は `Complete` の偽にしていたが、これは競りの結果で、13 章の契約が約束する検出ではない）。cache の中を書く製品の操作は全て transaction lock の中で走り、走査も同じ lock の中で走るので、協調する書き手との間でこの窓は生じない。lock の外の書き手（別の製品でない process、手の操作）との競りは、13 章が今も保証していない範囲（「まだ保証しないこと」の別の process との競り）のままで、このスライスは広げも狭めもしない。この境界を 13 章の「使用量」に書く。
  - 崩しうる経路: 今は item ごとの `GetAttributes` の失敗を item ごとに捕まえる（`ContentCacheStore.Sweep.cs:468`・`:473`）。列挙の値に移ると失敗する単位が directory の列挙になる。列挙の値の `Length` が古い（列挙の後に書き換わった file）。directory の `Length` を足す。
- **I5 予算の照合の答えを変えない。** host の予算の照合（`ContentRetentionHost` の `RecordedBudget`）は、今の `Inspect().BudgetBytes` と同じ値（記録が無い・読めない・別の版・確定した破損なら null、正常なら値）を返し、lock が取れない時は今どおり投げる（`Busy` を null にしない。null は host が設定の値で記録を作る合図になる。`ContentRetentionHost.cs:135`）。
- **I6 検証の回数・位置と lock を変えない。** 全 hash は今の全ての経路で今の回数だけ、今の lease・lock の中で走る（`ContentSourceAdvisor` の重複だけが 2H から 1H になる）。digest を path・更新時刻で覚えて使い回さない。lock を握る区間を延ばさず、新しい lock を取らない。
  - 崩しうる経路: 差し替えのついでの digest の memo、hash を lease の外へ移すこと。

**成立条件（起きなければならないこと）:**

- **S1 1H の待ちが減る。** §1 の実測 1 と同じ entry・同じ PC・同じ測り方（Editor の background thread、warm、5 回）で、`VerifyInsideLease` の中央値が base の測定値（809〜862 ms の中央値 814 ms）の 50% 以下になる。
- **S2 走査の待ちが減る。** §1 の実測 3 と同じ形の cache（128 entry × 256 file）で、`Inspect()` の 3 回の中央値が base の測定値（15,207 ms）の 25% 以下になる。
- **S3 Play の押下ごとの走査が 1 回減る。** host の予算の照合が木を歩かない。
- **S4 Play の外の重複した H が消える。** `ContentSourceAdvisor.InspectInstalled` が 1 つの installed の revision あたり 1H になる。

### 2.3 受け入れ条件

| AC | 検証する条件 | 中身 |
|---|---|---|
| AC1 | I1・I2 | native の hash の口は、既知の値（空の入力、`"abc"`、1 回の読みの buffer の境界をまたぐ大きさ（buffer − 1・buffer・buffer + 1 bytes）、0 byte の file、乱数の 3 MiB）で `SHA256Managed` と同じ小文字 hex を返す。file の口と bytes の口と、受信の途中の口（`GuardStream` の書き方。分けて渡した bytes の合計。終えた後に同じ口で次の file を hash して、前の file の bytes が混ざらない（reset の意味））の 3 つで確かめる。8 つの thread で別々の入力を同時に hash して、全て `SHA256Managed` と一致する。Windows の Editor では選んだ実装が native である（常に managed に落ちる実装を落とす）。差し替えの口で native の関数が `DllNotFoundException` か `EntryPointNotFoundException` を投げる形にして最初に選ばせると managed が選ばれ、digest が一致する（選択と差し替えの状態は test ごとに元へ戻し、並行の test を汚さない） |
| AC2 | I1・I6（失敗経路） | installed の entry を `VerifyInsideLease` で 1 回通した後、content の 1 file の 1 byte を変え、size と更新時刻を元に戻すと、2 回目の `VerifyInsideLease` が `IntegrityMismatch` で失敗する。file の最後の 1 byte を変えた場合と、1 回の読みの buffer の境界の直後の 1 byte を変えた場合の両方（途中までしか hash しない実装と、digest を覚えて使い回す実装を落とす）。manifest が宣言する size だけが違い digest は正しい file（宣言を 1 大きくした manifest）で、検証が `IntegrityMismatch` で失敗する（size の照合を抜いた実装を落とす） |
| AC3 | I1・I2（失敗経路） | native の呼び出しが失敗の状態を返すように差し替えた（test の口。全ての呼び出し・file の口だけ・N 回目以降だけ、を選べる）時、(a) `ContentDeliveryFiles.Sha256` は値を返さずに投げる、(b) `ClassifyInstalledUnsafe(verifyContent: true)` はその entry を判定できないにする（確定した破損にしない）、(c) 要求の取得の自動の修理がその entry を隔離しない（S4-3c-2 の取得の中の修理の経路。file の口だけを失敗させ、manifest と transport の digest は通す。test は `VerifyTreeObserved` が鳴った後に失敗した事も assert する）、(d) 受信の照合（`ContentOriginGuard`）で、増分の hash の作成・追加・完了のそれぞれを失敗させた時、本物の guard と scope を通して、呼び手の取消なしで有限の時間で失敗し、stream と取得口がこの順に 1 回ずつ閉じ（作成の失敗では stream を開かない）、その file を一致として受けず、取得元の bytes の不一致として記録しない。成功の時には受信の途中の口の native の呼び出しが観測される（`IncrementalHash` のままの実装を落とす）。(e) 公開の取得（`ContentAcquisition.AcquireAsync`）で、manifest の先読みの hash を native の層で失敗させると、例外ではなく `ArrivalFailure` の結果を返し、次の取得元へ進まず、何も公開せず（installed の entry が無い）、attempt に先読みの失敗が残り、stream と取得口が閉じる（既存の取得の fixture の 1 case） |
| AC4 | I3・I2（失敗経路） | content の中に directory の junction と file の symlink を置いた entry で、`VerifyTree` が `ContentReparsePointException` を内に持つ失敗を投げる（今の test の期待のまま）。cache の 4 つの置き場の中に junction を置いた時、`Measure` は先の bytes を数えない（junction の先に 1 MiB の file を置き、`UsedBytes` が増えない）。manifest が大小文字だけ違う directory の区切り（`Data/a.bin` と `data/b.bin`）を持つ entry を install した後、`VerifyInsideLease` が通る |
| AC5 | I4（失敗経路） | 列挙できない directory（access denied を注入できない時は、列挙の途中に消える directory）を含む cache で、`Inspect().UsageComplete` が偽になり、新しい bytes を予約する確保が `UsageUnknown` で何も追い出さずに失敗する（今の test の期待のまま）。列挙の時点の境界（I4）: 列挙の後・値を使う前に file を 1 つ消す（`Measure` の列挙と値の使用の間の test の口。本物の file system の上で消す）と、`Measure` は投げず、その file を列挙の時の大きさで数える（境界の通りの値で、`Complete` を偽にしない）。正常な cache（入れ子・空の directory を含む）では `UsedBytes` が base の歩き方の合計と bytes まで一致する（同じ fixture を両方の歩き方で数える test） |
| AC6 | I5・S3 | `ContentCacheStore.ReadBudget()` は、予算の記録が無い・壊れた・別の版・正常の 4 つで `Inspect().BudgetBytes` と同じ値を返す。lock を別の store が握っている時は `Inspect` と同じ例外の code で投げる（null を返さない）。走査の観測の口（`Measure` が 1 回走るごとに鳴る internal の通知。`VerifyTreeObserved` と同じ扱い）が、`ReadBudget` の 1 回で 0 回鳴る（`Inspect` の 1 回では 1 回以上鳴る事を同じ test で対照に取る）。SampleGame の host の port（`CacheStorePort`。test から触れるよう internal にする）の `RecordedBudget` を実の store で呼ぶと、観測の口が 0 回鳴り、値が `Inspect().BudgetBytes` と同じ |
| AC7 | S4・I6 | `ContentSourceAdvisor.InspectInstalled` が installed の revision 1 つあたり `VerifyTreeObserved` を 1 回だけ鳴らす |
| AC8 | S1 | §5 の T3 の測定 1 の値 |
| AC9 | S2 | §5 の T3 の測定 2 の値（同じ run で `Evict(long.MaxValue)` の値も記録する。合否には使わない。上位の program の「S4-3c-3 から移送した入力」の (2)（合間の回収の所要）への観測） |

- 合格例・不合格例（AC8・AC9）: base の値は §1 の実測の中央値（AC8 は 814 ms、AC9 は 15,207 ms）で固定し、判定 C で測り直さない。head の 3〜5 回の中央値が閾値（407 ms、3,801 ms）以下なら合格。1 回でも閾値を超えた run が在っても、中央値が閾値以下なら合格。測定が background thread で終わらない（例外、`DONE` が出ない）なら不成立で、値を推定しない。

### 2.4 ここでは答えない問いと所有する後続スライス

| 問い | 所有 |
|---|---|
| 使うたびの全 hash を指紋の照合に置き換えるか（cold の読みを省く。保証の変更） | owner の判断（§2.7 の D-4）。採るなら CONTENT_CACHE_STRATEGY.md §6.1 に行を足す |
| 同じ Play の中の 3H（候補の選択・起動・登録）を、登録の予約の中の 1H に寄せるか | 同上の行（「どこで払うか」の問いなので、指紋と一緒に決める）。採らないなら上位の program の U11 |
| entry の bytes を記録から足し、installed を歩かないこと（`Inspect` が installed を 2 回歩くことを含む） | 上位の計画 §3.5 の (ii)。このスライスの後の値で要否を決める（上位の program の U11） |
| 合間の回収と確保を background へ移すこと | lock を狭める行（上位の program の「S4-3c-3 から移送した入力」の (3)） |
| 利用の記録の行が receipt の `installedUtc` で entry と照合するので、同じ値での取り直しを見分けられないこと（S4-3c-3 から移送した (3)） | 指紋を採る時の receipt の欄の検討と一緒に決める（指紋を採らないなら上位の program の U11） |
| Editor の側（publish、上書きの digest、snapshot、Scene の resource の生成）の SHA-256 も managed の実装で遅いこと | 上位の program の U11（作る側の待ち。検証の信頼とは関係しない） |
| Player（Windows の IL2CPP を含む）の native の hash の口 | S4-5（Player を証拠にする次のスライスが、Player の起動 1 回で確かめてから入れる） |

### 2.5 担当が決めた設計（A1）

- **A1-1 hash の口を 1 つにする。** `Distribution` に internal の `ContentSha256` を置き、bytes・file・増分（受信の途中）の 3 つの口を持たせる。Windows の Editor では CNG の増分の API（`BCryptCreateHash` / `BCryptHashData` / `BCryptFinishHash` / `BCryptDestroyHash`）を、SHA-256 の pseudo handle（`BCRYPT_SHA256_ALG_HANDLE`。Windows 10 以降。Unity 6 の Editor の動く範囲）で使う（algorithm の handle を開かないので、domain reload で handle が漏れない）。hash の object の buffer は CNG に任せる（`pbHashObject = IntPtr.Zero`・`cbHashObject = 0`。managed の `byte[]` を渡すと、呼び出しの後に GC が動かして memory を壊す）。hash の handle は `SafeHandle` の派生で持ち、呼び出しごと・増分の口ごとに作り、static に共有しない（並行の hash の競合を作らない）。増分の口の「終えて値を得る」は handle を閉じ、次の file のために新しい handle を作る（`GuardStream.CheckEndOfFile` が `IncrementalHash.GetHashAndReset` の意味で使う。`ContentOriginGuard.cs:311`）。file は固定の大きさの buffer（1 MiB 前後。値は B が決めて記録する）で `Read` の戻り値を見て EOF まで読み、1 回の `BCryptHashData` に渡す長さは buffer の大きさ以下（`ULONG` の桁あふれを作らない）。
  - **`GuardStream` の所有（外部計画レビュー 1 巡目の P1-2）。** 今の `ContentOriginGuard.OpenReadAsync` は scope から stream を開いた後に `GuardStream` を作る。`OpenStreamAsync` は開いた stream を数え（`ContentOriginCallScope.cs:107` の `_streams++`）、`CloseStream`・`ReleaseStream` を通らない限り取得口を閉じない（`:196`）。増分の hash の初期化を `GuardStream` の field の初期化子に置いたまま、その失敗で投げると、stream が呼び手に返らず誰も閉じず、取消の無い取得口の close が終わらない。だから増分の hash は stream を開く**前に**作り、stream を開くのに失敗したらその hash を閉じる。`GuardStream` の `Dispose` は、hash の handle の破棄が失敗しても stream を `finally` で閉じ、元の失敗を上書きしない。hash の追加（`BCryptHashData`）・完了（`BCryptFinishHash`）の失敗は読みの失敗として投げ、取得元の bytes の不一致（digest の違い）として記録しない。
  - **選択の観測（同 P2）。** `ContentSha256` は、選んだ実装（native か managed か）を internal の値で示す。native の呼び出しは internal の差し替えの口（P/Invoke の関数を表す delegate の組。test が状態の値を返す偽物に替える）を通し、失敗の注入は製品の native の呼び出しの層で行う（managed で計算した後に人工的に投げる形にしない）。差し替えの口は呼び出しの数も数えられ、AC3 (d) が受信の途中の口の native の呼び出しを観測する。`ContentDeliveryFiles.Sha256` の 2 つの口と `ContentOriginGuard.GuardStream` は `ContentSha256` を呼ぶ。理由: 実測 2 で、1H の待ちの約 7 割が managed の実装だった。同じ algorithm なので、保証は変わらない。
- **A1-2 native は Windows の Editor に限る。native が無い時は managed へ落とす。失敗した時は落とさずに投げる。** native の経路は `UNITY_EDITOR_WIN` の時だけ compile し、Player と他の platform は今の managed（`SHA256.Create()`）のままにする（理由: Player（IL2CPP）の `bcrypt.dll` の経路を確かめていない。`DllNotFoundException` 以外の形で失敗すると Player の起動が全て `IoFailure` になる。Player の native は S4-5 か、Player を証拠にする次のスライスの入力にする）。Editor で `bcrypt.dll` が読めない（`DllNotFoundException`・`EntryPointNotFoundException`）時だけ、process の中で 1 回だけ（最初の hash の時に）判定して managed を使う。選んだ後の呼び出しの失敗では managed へ落とさない。hash の計算の失敗は、`IOException` の派生の専用の型（internal。例 `ContentHashUnavailableException`）で投げる（判定できないに分類され、他の I/O の失敗と区別できる）。
- **A1-2b 取得の先読みの hash の失敗を結果に直す（外部計画レビュー 2 巡目の P1）。** `ContentAcquisition` の manifest の先読み（`ContentAcquisition.cs:194` の `guard.PreReadManifestAsync`）は installer の try/catch（`:215`〜`220`）の前に在り、先読み（`ContentOriginGuard.cs:115`〜`145`）は `TransportFailure` だけを捕まえる。先読みの中の hash の失敗（先読みの `GuardStream` の増分の口と、最後の `ContentDeliveryFiles.Sha256(bytes)`）をそのままにすると、公開の取得（`AcquireAsync`、`:69`〜`74` は呼び手の取消だけを捕まえる）から例外が漏れる。先読みは上の専用の型を捕まえて、新しい先読みの結果（例 `ContentPreReadOutcome.HashUnavailable`）を返し、`ContentAcquisitionRules.ForPreRead` はそれを `End(ArrivalFailure)` に写す（取得元の不一致でも取得元の失敗でもない、到着点の側の失敗。次の取得元へ進まない）。attempt と診断は他の先読みの結果と同じく残す。§4 の「`ContentAcquisition` の流れを変えない」の例外として、この失敗の正規化だけを許す。installer の中の hash の失敗は、今の `ForInstallFailure`（取得元の証拠が無ければ `ArrivalFailure`）のまま。呼び出しが失敗の状態を返した時は、managed で計算し直さずに `IOException` の派生（判定できないに分類される型。I2）で投げる。理由: 読めない環境で動けなくなる理由は無いが、呼び出しの途中の失敗を黙って別の実装で埋めると、失敗の原因を隠す。test は失敗の状態を返す差し替えの口（internal の static。`VerifyTreeObserved` と同じ扱い）で I2 を確かめる。
- **A1-3 走査は列挙の値を使う。** `VerifyTree` の列挙と `Measure` は、`DirectoryInfo.GetFileSystemInfos()`（または `EnumerateFileSystemInfos()`）が返す item の `Attributes` と `Length` を使い、item ごとの `File.GetAttributes` と `new FileInfo(path)` をやめる。reparse point の判定・directory の判定・大きさは列挙の値から取る。directory の列挙が失敗した時の扱いは今と同じ（`Measure` はその部分木を数えずに `Complete` を偽、`VerifyTree` は投げる）。`VerifyTree` の file ごとの `new FileInfo(path).Exists` / `Length` も、列挙で得た値を path で引いて使う。path の引き当ては大小文字を区別しない（`StringComparer.OrdinalIgnoreCase`。今の集合の比較 `ContentDeliveryFiles.cs:159`〜`162` と、大小文字を区別しない NTFS の上の `FileInfo` の今の動きに合わせる）。列挙の値は列挙の時点の写しとして使い（実測 5）、`Refresh()`・`Exists` で問い直さない（I4 の境界）。`VerifyTree` の size の照合は列挙の値の `Length` ではなく、hash の口が実際に読んだ bytes の数で行う（file の口は digest と読んだ bytes の数を返す。size と digest が同じ読みの bytes を対象にする。I1）。再帰は今どおり自前の stack で行い、`SearchOption.AllDirectories` と再帰の指定を使わない（前例: Runtime の `ContentOverlayDigest.Collect` の `EnumerateFileSystemInfos`）。理由: 実測 3 で、走査の待ちのほぼ全てが item ごとの問い直しだった。列挙の値が reparse point の印を持つことは AC4 で確かめる（I3 の未確認を test で閉じる）。
- **A1-4 予算だけを読む公開の口。** `ContentCacheStore` に `public long? ReadBudget()` を足す。transaction の中で `control/budget.json` だけを読み、`Inspect().BudgetBytes` と同じ規則（記録が無い・判定できない・別の版・確定した破損なら null）で返す。SampleGame の `ContentRetentionHost` の port（`CacheStorePort.RecordedBudget`）がこれを呼ぶ。理由: S4-3c-3 の発見 C の後続の入力（Play の押下ごとに 1 回増えた走査）。host の側の答えは変えない。`Inspect` の観測値（`BudgetBytes`）は残す。「確定した破損と記録なしの両方が null」という今の `Inspect` の読みを公開の口として固定するので、13 章にそう書く。test のために、走査の観測の口（internal の static の通知。`Measure` の 1 回ごとに鳴る）を足し、SampleGame の `CacheStorePort` を internal にする。
- **A1-5 `ContentSourceAdvisor` の重複を除く。** `Verify` と `ReadValidatedManifestInsideLease` の組を `VerifyWithManifest` に置き換える（同じ lease の中の 1H で、検証と manifest を得る）。
- **A1-6 変えない物。** H の回数（Play の 3H ほか。§2.4）、lock と lease の取り方・範囲、`Inspect` の返す値の意味（`Entries` は receipt の構造が読めた entry、`UsedBytes` は物理の bytes）、`ContentCacheDamage` の分類、取消を見ない区間の位置（長さだけが短くなる）。削除の前の安全の確認の走査（`SafeToDelete`、`ContentCacheStore.Sweep.cs:394`）は、追い出す entry ごとにだけ走り Play の経路に無いので、今の歩き方のまま残す（削除の安全の判定を、測っていない利得のために変えない）。

### 2.6 異常の検出と正常の識別（答え分け）

各不変条件を破る誤った実装を、どの AC が赤にするか（§5 の誤った実装の patch の元）。

| 誤った実装 | 赤にする AC |
|---|---|
| native の NTSTATUS を見ずに出力の buffer（0 埋め）の hex を返す | AC3 (a)（AC1 は状態が成功なので通る。だから AC3 が要る） |
| file を最初の buffer 1 回分だけ hash する | AC1（buffer + 1）、AC2（境界の直後） |
| 大文字の hex を返す | AC1 |
| native の失敗で managed へ落として値を返す | AC3 (a) |
| native の失敗を `IntegrityMismatch` で投げる | AC3 (b)(c) |
| 受信の途中の hash だけ古い実装のまま、または最後の部分を足し忘れる | AC1 の増分の口、AC3 (d) |
| 列挙の値の reparse point の印を見ない | AC4 |
| directory の列挙の失敗を握り潰して 0 と数える | AC5 |
| `ReadBudget` が確定した破損の記録の値を返す、記録が無い時に呼び手の値を返す、`Busy` を null にする | AC6 |
| `ReadBudget` を `Inspect().BudgetBytes` で書く | AC6（観測の口が鳴る） |
| host の port が `ReadBudget` ではなく今のまま `Inspect` を呼ぶ | AC6（実の store の port の test） |
| hash の object を static に共有する | AC1（並行の hash） |
| 列挙の値を大小文字を区別する辞書で引く | AC4（大小文字だけ違う区切り） |
| 再帰の指定（`SearchOption.AllDirectories`）で junction の先へ進む | AC4 |
| 増分の hash の初期化の失敗で、開いた stream を閉じない | AC3 (d) |
| 増分の hash の失敗を取得元の bytes の不一致と記録する | AC3 (d) |
| 常に managed を選ぶ | AC1（選んだ実装） |
| `GuardStream` が `IncrementalHash` のまま | AC3 (d)（native の呼び出しの観測） |
| 先読みの hash の失敗を捕まえず、公開の取得から例外が漏れる | AC3 (e) |
| 先読みの hash の失敗を次の取得元へ進む失敗に写す | AC3 (e) |
| size の照合を抜き、digest だけを見る | AC2（宣言の size だけが違う file） |
| digest を path・更新時刻で覚えて使い回す | AC2（2 回目の検証） |

速くなったことだけで合格にしない: AC8・AC9 は待ちの値で、AC1〜AC7 が赤なら値に依らず NO-GO である。

### 2.7 owner に返す判断

**D-4（上位の計画 §10 の「後で owner に返す判断」）: 使うたびの全 hash を、`control/` の検証の印（file ごとの size と更新時刻の指紋）の照合に置き換えるか。**

- 測った事（§1）: warm の 1H の待ち（814 ms）の約 7 割は hash の実装で、native に替えると同じ entry の read + hash は約 120 ms になる（保証は変わらない。このスライスの A1-1）。残る warm の費用は file の open と読み（253 file で約 100〜200 ms）。指紋の照合が保証を変えずには得られない利得は、cold で bytes を disk から読む時間で、HDD の 1 回の観測では 6.7 MB に 3.7 秒だった（SSD の cold は測っていない）。
- 失う物: size と更新時刻を保った書き換え・劣化は、次の全 hash まで見つからない（上位の計画 §3.5）。
- **owner の答え（2026-12-10、会話で。PR #259 のコメント）: 採らない。** 使うたびの全 hash のままにする。待ちが実際に困る所まで来たら改めて検討する。CONTENT_CACHE_STRATEGY.md §6.1 に行は足さない。改めて検討する時の入力は上位の program の U11 の (bk)・(bg)・(bh)。
- **推奨（答えの前）: 今は採らない。** このスライスの後の値で、warm の Play の検証の待ちは SampleGame の規模で 1 押下あたり数百 ms になる見込みで、残る cold の読みは実 project の規模と置き場（SSD か HDD か）で大きく変わる。実 project の cold の値を測ってから決め直す（その時は上の 3H を 1H に寄せる問いも一緒に）。決めるまでの既定は全 hash のまま（上位の計画 §10）で、このスライスの計画はどちらの答えでも変わらない。
- 選ばない時（採る時）に変わる事: CONTENT_CACHE_STRATEGY.md §6.1 に指紋の行を足し、その A1 が印の置き場（`control/`）、印を無効にする条件、明示の `Verify` との関係、receipt の識別子（§2.4 の 5 行目）を決める。このスライスの範囲は変わらない。

- 担当が決めた事（異議があればその項目だけ指してほしい）: 検証の回数ではなく実装の定数を先に直す（A1-1〜A1-3）。予算だけを読む公開の口を足す（A1-4）。§2.4 の 3 行目（記録から bytes を足す）は、このスライスの後の値で要否を決める。

- スライス分割の判断: 検討の契機のうち「独立した変更理由の混在」を検討した。hash の実装（A1-1・A1-2）、走査の実装（A1-3）、予算の読み（A1-4）、重複の除去（A1-5）は、どれも「同じ保証のまま待ちを減らす」という 1 つの問いに答え、確かめ方（同じ fixture・同じ測定）も共有するので、分けない。高リスクの未知は 2 つ（Mono の列挙の値が reparse point の印を持つか、Player の `bcrypt.dll`）で、前者は AC4 が test で、後者は §5 の動作確認の対象外（§2.4 の S4-5 と §5 の未知の経路）として扱う。
- 判定定義: GO は、AC1〜AC9 が全て成り立ち、§2.2 の不変条件を破る順序を示す阻害の指摘が無い時。NO-GO はそれ以外。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約:
  - Unity 側の C# で `record` を使わない。新規・編集する `.cs` の先頭に `#nullable enable`。
  - 破棄されうる `UnityEngine.Object` に `?.` / `??` / `is null` を使わない（この変更は `UnityEngine.Object` を扱わない）。
  - Editor の code を Runtime の asmdef に置かない。asmdef の参照を足さない（`System.Runtime.InteropServices` は既に `ContentLocalNtfs` が使っている）。
  - 公開 API のログの抽象は `ILogger<T>`（この変更は log を足さない）。
  - テストで `Task.Delay` / `Thread.Sleep` を使わない。
  - `allowUnsafeCode` は偽のまま。P/Invoke の入力は呼び出しの間だけ使う `byte[]`（`BCryptHashData` の入力と `BCryptFinishHash` の出力）と `IntPtr` で書き、CNG が呼び出しの後も使う memory（hash の object）に managed の配列を渡さない（A1-1）。
- 未決事項: なし（D-4 は owner が 2026-12-10 に答えた。上の D-4）。

## 3. 責務マップ

| file | 責務 | 変更 | 現在行数 → 予想 |
|---|---|---|---|
| `unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/Distribution/ContentSha256.cs`（新規） | SHA-256 の 3 つの口（bytes・file・増分）、CNG の P/Invoke、native が無い時の managed、test の差し替えの口 | 新規 | 0 → 150 |
| `.../Distribution/ContentDeliveryFiles.cs` | 既存: hash の口、path の解決、reparse の検査、JSON、`VerifyTree` | `Sha256` 2 つを `ContentSha256` へ委ねる。`VerifyTree` の列挙を列挙の値にする | 177 → 185 |
| `.../Distribution/ContentOriginGuard.cs` | 既存: 取得元の bytes の照合 | `GuardStream` の `IncrementalHash` を `ContentSha256` の増分の口へ（`Dispose` で handle を閉じる） | 359 → 365 |
| `.../Distribution/ContentCacheStore.Sweep.cs` | 既存: sweep、判定、隔離、`Measure` | `Measure` の列挙を列挙の値にする。走査の観測の口（test 用の通知） | 590 → 600 |
| `.../Distribution/ContentCacheStore.Retention.cs` | 既存: 保持の記録 | `ReadBudget()` を足す（予算の記録の読みは既にこの file に在る） | 451 → 465 |
| `.../Distribution/ContentSourceAdvisor.cs` | 既存: 入れた revision の助言 | `VerifyWithManifest` へ | 77 → 75 |
| `unity/Assets/SampleGame/DependOnAll/Editor/Build/ContentRetentionHost.cs` | 既存: host の根と予算 | port の `RecordedBudget` を `ReadBudget` へ。`CacheStorePort` を internal に | 254 → 254 |
| `unity/Assets/OneStarMaker/Tests/BuildContent/Distribution/ContentSha256Tests.cs`（新規） | AC1〜AC3 | 新規 | 0 → 200 |
| `.../Tests/BuildContent/Distribution/` の既存の test の file（`ContentCacheSweepTests`、`ContentCachePlaceTests`、`ContentCacheBudgetTests` ほか。B が置き場を決める） | AC4〜AC7 | 足す | — |
| `unity/Assets/Docs/Architecture/13-resource-system.md` | 契約 | 「まだ保証しないこと」の取消を見ない区間の長さ、hash の実装の注記、`ReadBudget` | — |

- 行数の警報: `ContentCacheStore.Sweep.cs`（590）は既に 500 行を超えている。この変更は数行で責務を足さないので分割しない（既存由来）。`ContentSha256` を `ContentDeliveryFiles` に入れずに分けるのは、P/Invoke と fallback の判定と test の口が独立して変わる理由を持つため。
- 配置・依存・所有者・寿命: `ContentSha256` は `OneStarMaker.Runtime` の `Distribution`（今の hash の口と同じ asmdef、同じ namespace。参照を足さない）。algorithm の handle は開かない（SHA-256 の pseudo handle。A1-1）。hash の handle は呼び出しごと（bytes・file の口）か `GuardStream` ごと（増分の口）に作り、`SafeHandle` で閉じる。実装の選択（native か managed か）は process の中の static の値で、domain reload で作り直される。
- テスト境界: `ContentSha256` は file system と Unity に依らず test できる（AC1・AC3）。走査の変更は既存の fixture（`ContentCacheFixture` の `Junction` ほか）の上で test する。
- file ごとの依存・種別・公開の境界・単体 test の範囲（アーキテクチャゲートの欄）:

| file | 入出力の依存 | Policy / I/O | 公開と内部 | 単体 test の範囲 |
|---|---|---|---|---|
| `ContentSha256` | `bcrypt.dll`（Editor）、`System.Security.Cryptography`（fallback）、file の読み | I/O（hash の計算） | internal | 既知の値、境界、並行、失敗の注入 |
| `ContentDeliveryFiles` | `ContentSha256`、file system | I/O（検証の手順は Policy） | internal | 既存の検証の test と AC2・AC4 |
| `ContentOriginGuard` | `ContentSha256`、取得元の stream | I/O | internal | 既存の受信の test と AC3 (d) |
| `ContentCacheStore`（`Measure`・`ReadBudget`） | file system、`control/budget.json` | I/O（数え方は Policy） | `ReadBudget` は public、他は private / internal | AC5・AC6 |
| `ContentSourceAdvisor` | `InstalledRevisionVerifier` | I/O | internal | AC7 |
| `ContentRetentionHost` | `ContentCacheStore` の公開の口 | Policy（host の判断） | internal（SampleGame の Editor） | 既存の host の test と AC6 |

## 4. 実装計画

- 順序: (1) `ContentSha256` と AC1〜AC3 の test。(2) `ContentDeliveryFiles.Sha256` と `GuardStream` の置き換え。(3) 列挙の値の走査（`VerifyTree`、`Measure`）と AC4・AC5。(4) `ReadBudget` と host、AC6。(5) `ContentSourceAdvisor` と AC7。(6) 13 章。
- Phase B から Phase A へ差し戻す条件: 列挙の値が reparse point の印を持たない（AC4 が列挙の値だけでは通らない）と分かった時（I3 を保つ走査の形を A で決め直す）。native の hash を Editor の Mono で呼べない時。H の回数・lock・lease の変更が要ると分かった時。
- 対象外を維持する方法: `InstalledRevisionVerifier` の呼び手の数と順、`ContentAcquisition` / `ContentUnitAcquisition` の流れを変えない（diff に現れたら発見 C の阻害の候補）。例外は A1-2b の先読みの hash の失敗の正規化（新しい先読みの結果 1 つと、その写し 1 行）だけ。

## 5. テストとレビュー計画

- 単体テスト: `ContentSha256Tests`（AC1・AC3 (a)）。既知の値は外部の基準（FIPS 180-2 の `"abc"` と空の入力の digest）と、同じ入力の `SHA256Managed` の値。
- AC と test の完全名（Phase B が書く。名前は担当が変えてよいが、表を同じ commit で更新する。`D` = `OneStarMaker.Tests.BuildContent.Distribution`、`S` = `SampleGame.Tests.Editor.Build`）:

| AC | test |
|---|---|
| AC1 | `D.ContentSha256Tests.Bytes_MatchManagedForKnownInputs`、`D.ContentSha256Tests.File_MatchesManagedAcrossBufferBoundaries`（両方とも 0・3（`"abc"`）・buffer − 1・buffer・buffer + 1・3 MiB の値。buffer は 1 MiB）、`D.ContentSha256Tests.Incremental_MatchesOneShot`、`D.ContentSha256Tests.Incremental_ResetsBetweenFiles`、`D.ContentSha256Tests.ConcurrentHashes_MatchManaged`、`D.ContentSha256Tests.WindowsEditor_SelectsNative`、`D.ContentSha256Tests.MissingNativeLibrary_FallsBackToManaged`（`DllNotFoundException` と `EntryPointNotFoundException` の TestCase） |
| AC2 | `D.ContentSha256Tests.ChangedByteAfterTheFirstBuffer_FailsVerification`（`last` と `afterTheFirstBuffer` の TestCase。size と更新時刻を戻した 2 回目の検証）、`D.ContentSha256Tests.DeclaredSizeDiffers_FailsVerification` |
| AC3 | `D.ContentSha256Tests.NativeFailure_ThrowsInsteadOfReturning`（(a)。作成・追加・完了・選んだ後の `DllNotFoundException` × bytes・file の口）、`D.ContentCacheRepairTests.HashFailure_IsUndeterminedAndNotQuarantined`（(b)(c)）、`D.ContentSha256Tests.GuardHashFailure_ClosesStreamAndSourceOnce`（(d)。`create`・`append`・`finish` の値）、`D.ContentSha256Tests.Guard_UsesTheNativeIncrementalHash`（(d) の成功の側）、`D.ContentAcquisitionTests.PreReadHashFailure_EndsAsArrivalFailure`（(e)）、`D.ContentAcquisitionRulesTests.PreRead`（`HashUnavailable` の TestCase。(e) の写し）、`D.ContentOriginGuardTests.MultiChunkDelivery_IsAcceptedAsMatched`（P6。既存の guard の test に、複数の chunk の正しい bytes を一致と受ける物は無かったので足した） |
| AC4 | `D.ContentCachePlaceTests.ReparseInsideContent_FailsVerifyTree`（`directoryJunction`・`fileSymlink` の値。`VerifyTree` の reparse を直接見る既存の test は無かったので足した。file の symlink は Developer Mode か権限が無ければ Ignore）、既存の `D.ContentCacheSweepTests.ReparsePoint_KeepsTheEntry`、`D.ContentCachePlaceTests.JunctionInsideTheCache_IsNotCounted`、`D.ContentCachePlaceTests.CaseOnlyDifferentDirectories_Verify`、`D.ContentCachePlaceTests.CaseOnlyDuplicateFile_FailsVerifyTree`（発見 C の B-1 の直し。I1 の確認の例: 大小文字を区別する directory の上で manifest の file の隣に大小文字だけ違う file を置くと `IntegrityMismatch`。その directory を作れない環境では Ignore） |
| AC5 | 既存の `D.ContentCacheSweepTests.OtherEntryUnlistable_UsageUnknownBlocksOnlyNewReservations`、`D.ContentCacheSweepTests.FailedSweepStage_DoesNotStopTheLaterStages`、`D.ContentCachePlaceTests.HiddenManagedArea_IsNotCountedAsEmpty`、`D.ContentCachePlaceTests.Measure_EqualsTheItemByItemWalk`、`D.ContentCachePlaceTests.FileVanishingAfterEnumeration_IsCountedAtTheListingSize` |
| AC6 | `D.ContentCacheBudgetTests.ReadBudget_EqualsInspectBudgetInEveryRecordState`（無い・壊れた（JSON として読めない、値を持つ `bytes:0`、値を持つ `version:0` の 3 つ。後の 2 つは判定 C の J-1 の直しで足した）・別の版・読めない・正常の 7 case）、`D.ContentCacheBudgetTests.ReadBudget_DoesNotWalkInstalled`、`D.ContentCacheBudgetTests.ReadBudget_ThrowsBusyLikeInspect`、`S.ContentRetentionHostTests.RecordedBudget_ReadsWithoutWalking`、`S.ContentRetentionHostTests` の予算の既存の test（`Budget_IsSeededWhenAbsentAndOnlyWarnedWhenDifferent`、`WindowSave_SetsTheRootBudget`、`IdleReclaim_SkipsBatchMode_DeclaresFirst_AndNeverThrows`） |
| AC7 | `D.ContentSourceAdvisorTests.Inspect_HashesEachRevisionOnce`（新しい file） |

- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.BuildContent.Distribution` と `SampleGame.Tests.Editor.Build.ContentRetentionHostTests`、および変えた member（`ContentDeliveryFiles.Sha256`・`VerifyTree`・`Measure`・`GuardStream`・`ContentSourceAdvisor`）を参照する test を検索で足した範囲（T1）。
- 判定必須テスト（GO 候補 head）: 上の表の test の限定 run、下の誤った実装の patch の run、T3 の測定 1・2。全 EditMode 回帰は含めない。
- 誤った実装の patch（patch の file は判定 C の担当が言明から書く）:

| patch | 言明 | AC | 名指しの test |
|---|---|---|---|
| P1 | native の hash の NTSTATUS を見ずに、出力の buffer の hex を返す | AC3 | `NativeFailure_ThrowsInsteadOfReturning` |
| P2 | file の hash が最初の buffer 1 回分だけを渡す | AC1・AC2 | `File_MatchesManagedAcrossBufferBoundaries`、`ChangedByteAfterTheFirstBuffer_FailsVerification` |
| P3 | 小文字ではなく大文字の hex を返す | AC1 | `Bytes_MatchManagedForKnownInputs` |
| P4 | native の失敗の時に managed で計算し直して値を返す | AC3 | `NativeFailure_ThrowsInsteadOfReturning` |
| P5 | native の失敗を `ContentDeliveryException(IntegrityMismatch)` で投げる | AC3 | `HashFailure_IsUndeterminedAndNotQuarantined` |
| P6 | `GuardStream` の増分の hash が最後の chunk を渡さずに終える | AC1・AC3 | `D.ContentOriginGuardTests.MultiChunkDelivery_IsAcceptedAsMatched`（正しい bytes が複数の chunk で届き、一致として受けられる。native の呼び出しの数だけでは正しい bytes が渡った証拠にしない） |
| P7 | `VerifyTree` の列挙が列挙の値の reparse point の印を見ない | AC4 | `D.ContentCachePlaceTests.ReparseInsideContent_FailsVerifyTree`（B が名指した。link の先は同じ bytes なので、印を見ない実装は検証を通す） |
| P8 | `Measure` が列挙の値の reparse point の印を見ない | AC4 | `JunctionInsideTheCache_IsNotCounted` |
| P9 | `Measure` が directory の列挙の失敗を握り潰し、`Complete` を真のまま返す | AC5 | `D.ContentCacheSweepTests.OtherEntryUnlistable_UsageUnknownBlocksOnlyNewReservations`（B が名指した既存の test。別の entry の `content` の列挙を拒む） |
| P10 | `ReadBudget` が確定した破損の記録の値を返す | AC6 | `ReadBudget_EqualsInspectBudgetInEveryRecordState` |
| P11 | `ContentSourceAdvisor` が `Verify` の後に `ReadValidatedManifestInsideLease` を呼ぶ（今の形） | AC7 | `Inspect_HashesEachRevisionOnce` |
| P12 | `ReadBudget` を `Inspect().BudgetBytes` で書く | AC6 | `ReadBudget_DoesNotWalkInstalled` |
| P13 | host の port の `RecordedBudget` が `Store.Inspect().BudgetBytes` を呼ぶ（今の形） | AC6 | `S.ContentRetentionHostTests.RecordedBudget_ReadsWithoutWalking` |
| P14 | hash の handle を static に 1 つ持ち、呼び出しの間で共有する | AC1 | `D.ContentSha256Tests.ConcurrentHashes_MatchManaged` |
| P15 | `VerifyTree` の列挙の値の引き当てを大小文字を区別する辞書にする | AC4 | `D.ContentCachePlaceTests.CaseOnlyDifferentDirectories_Verify` |
| P16 | `Measure` の再帰を `DirectoryInfo.GetFileSystemInfos("*", SearchOption.AllDirectories)` にする | AC4 | `D.ContentCachePlaceTests.JunctionInsideTheCache_IsNotCounted` |
| P17 | 増分の hash を stream を開いた後に作り、その失敗の時に stream を閉じない | AC3 | `D.ContentSha256Tests.GuardHashFailure_ClosesStreamAndSourceOnce`（作成の TestCase） |
| P18 | 増分の hash の完了の失敗を取得元の digest の不一致として記録する | AC3 | `D.ContentSha256Tests.GuardHashFailure_ClosesStreamAndSourceOnce`（完了の TestCase） |
| P19 | 実装の選択が常に managed を返す | AC1 | `D.ContentSha256Tests.WindowsEditor_SelectsNative` |
| P20 | `GuardStream` が `IncrementalHash` のまま | AC3 | `D.ContentSha256Tests.Guard_UsesTheNativeIncrementalHash` |
| P21 | 先読みの hash の失敗を捕まえない（今の形のまま専用の型を投げる） | AC3 | `D.ContentAcquisitionTests.PreReadHashFailure_EndsAsArrivalFailure` |
| P22 | `VerifyTree` の size の照合を抜く | AC2 | `D.ContentSha256Tests.DeclaredSizeDiffers_FailsVerification` |
| P23 | `VerifyTree` が列挙の重複（大小文字を区別しない同じ path）を集合に潰して通す（`files.Add` の戻り値を見ない。発見 C の B-1 の前の形） | AC4 | `D.ContentCachePlaceTests.CaseOnlyDuplicateFile_FailsVerifyTree` |

  限定 filter は名指しの test の完全名。P7・P9 の名指しは B が既存の test から選び、§6 に書く（名指しが無ければ発見 C の阻害）。
- 全回帰ゲートの適用除外: なし
- 全回帰ゲートの実行条件: `-WithGraphics` を付けない。XML の failed 0 と root result を見て、step の `failed` の理由が描画を要する test の Inconclusive だけである事を確かめる（上位の program §8 の S0-a の教訓。VFX の 25 件）。
- 統合・Unity テスト: T1 は実装の担当が流してよい（起点 filter を凍結するので）。
- 操作・実行時・目視条件の検証経路:
  - **T3 測定 1（AC8）と測定 2（AC9）。** 担当: 判定 C の実行担当（B の session でない）。環境: この PC、GO 候補 head の checkout、窓のある Editor（`tools/unity-editor.cmd status` が `ready`。閉じていれば `unity open` で起動し、自分で起動した Editor だけを測定の後に閉じる）。操作: `tools/unity-editor.cmd eval <UTF-8 Base64>` で、background thread を起こして結果を file に書き、すぐに `"started"` を返す C# を送る（main thread の 5 秒の上限を避けるため。`.agents/skills/osm-unity-editor/references/editor-eval-facts.md`）。結果の file に `DONE` か `ERR` が出るまで待つ。
    - 測定 1: `artifacts/bs4/players/installed/spring-full/20261124T012454079Z-acf9b18d0b714e9b8ab84e2eefad2c0d`（253 file、6,671,508 bytes。無い時は、別の revision に置き換えて固定の閾値と比べない。置き換えるなら、base `4e2bcfbf` の detached な checkout（窓のある Editor）と GO 候補 head で、同じ置き換えの revision・同じ手順を 1 回ずつ測り、閾値の代わりに「head の中央値 ≤ その run の base の中央値の 50%」で読む。使った revision の file 数・bytes・大きさの分布を記録する）に対して、reflection で internal の `InstalledRevisionVerifier.VerifyInsideLease(root, digest, contentSet, revision, target)`（値は `receipt.json` から読む）を 5 回呼び、Stopwatch の ms を記録する。1 回目の前に同じ entry の全 file を 1 回読む（warm にする）。
    - 測定 2: 一時 directory に cache root を作り、`installed/spring-full/<revision>` を 128 個（各 8 directory × 32 file × 1 KiB、`receipt.json` は上の entry の receipt の `revision` を directory の名前に置き換えた物、`transport.json` は上の entry の写し）作り、`new ContentCacheStore(root).Inspect()` を 3 回呼んで ms を記録する。`Entries.Count` が 128 である事も記録する。続けて同じ store の `Evict(long.MaxValue)` を 3 回呼んで ms を記録する（観測。合否に使わない）。
    - 観測と合否: §2.3 の合格例・不合格例。保存する証拠: 送った C# の全文、結果の file、head の SHA、Editor の版、`git status --short` の前後。証拠の bundle に入れる。
  - 動作確認（Phase B の後）: T3 と同じ手順を 1 回、実装の担当以外が軽く流す（値の合否は見ず、`DONE` まで走る事と `Entries.Count` を見る）。
- 未知の操作経路の疎通結果: 測定 1・2 の経路は 2026-12-10 に base で通した（§1 の実測。同じ eval・background thread・結果の file の形）。Player（IL2CPP）で `bcrypt.dll` を呼ぶ経路は使わない（A1-2。Player は managed のまま）。
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし（T3 は Editor の eval で、不可逆の操作も Build も無い）
- 判定 C の照合 script の方式: なし（AC は test の XML と T3 の値で読む）
- 機械検査: `contract-audit`、`docs-audit`（push の時の CI）。
- A0/A1 主担当: AI（Claude Code の session）。§1 の測定もこの session が行った。
- 独立レビュー・証拠の監査の担当: 未定（Phase C の開始時に選ぶ。risk `high` なので両方行う）。
- 独立性の推奨（別系列）を満たせない場合の記録: Phase C の開始時に書く。

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビュー（2026-12-10。3 件とも、起草した session が起こした同じモデルの subagent（新しい文脈）。互いの所見を渡していない。同じ系列なので共通の盲点がありうる。`独立性制約あり`）:
  - **アーキテクチャゲート**（`architecture-gates.md` に従う）。入力版: 固定 base `4e2bcfbf`（code は `git show 4e2bcfbf:` だけで読む）と HANDOFF の固定 copy（A1 初稿、sha256 `be8832dfe47e78ad279f96e300b5e33d1658c50c1bfc3854468bdc5f0323a65f`）。結論: 阻害なし、should-fix 6 件で条件付き GO。
  - **目的レビュー**。入力: §1 の目的と利用者の欄の原文だけ（sha256 `e7861f12e915a92903d07fc6fb9b37cf1d42be74adebc5b5f0d5f7d5c1582aa7`）。
  - **代替構成**（高リスクのため）。入力: A0（上位の計画の §1・§2・§3.1・§3.5・§6.1・§8・§10・§12、上位の program の移送の項）と §1 の実測の事実の要約（初稿の設計を含まない）、base `4e2bcfbf` の code。初稿を読んでいない。結論: 初稿と同じ方向（実装の定数を下げ、回数は変えない。指紋は今は採らない）。
- A3 統合担当: 起草した主担当。採否:

| # | 出所 | 指摘 | 採否 | 反映先・理由 |
|---|---|---|---|---|
| G1 | アーキ | AC6 の test は `ReadBudget => Inspect().BudgetBytes` と host の port の `Inspect` を赤にできない | 採用 | AC6 を走査の観測の口（0 回）と実の store の port の test にした。P12・P13。`CacheStorePort` を internal に |
| G2 | アーキ | 失敗の差し替えを全ての呼び出しに当てると、AC3 (c) は manifest の hash（`ContentInstaller.cs:47`）で止まり content の経路を通らない | 採用 | AC3 の差し替えを選択式にし、(c) は file の口だけを失敗させ、`VerifyTreeObserved` の後の失敗を assert する |
| G3 | アーキ | 列挙の値を大小文字を区別して引くと、大小文字だけ違う区切りの entry が `MissingFile`（確定した破損）になり、隔離と取り直しを繰り返す | 採用 | A1-3 に `OrdinalIgnoreCase` を明記。I2 の経路、AC4 の fixture、P15 |
| G4 | アーキ | 遅延の属性 `(FileAttributes)(-1)` を reparse point と読み、消えた item を 0 と数えて完全と返しうる | 採用の後に置き換えた | 一度 A1-3・AC5・P16 に `-1` の扱いを入れたが、外部計画レビュー 1 巡目の P1-1 と実測 5 で、Mono の列挙の値は列挙の時点の写しで `-1` は現れないと分かった。`-1` の扱いは外し、I4 の測る時点の境界に置き換えた（下の E1） |
| G5 | アーキ | native の handle の所有: hash の object に managed の配列を渡さない、`SafeHandle`、`BCryptOpenAlgorithmProvider` の漏れ、reset の意味、static の共有 | 採用 | A1-1 を pseudo handle・`pbHashObject = IntPtr.Zero`・`SafeHandle`・呼び出しごとの handle・終えたら作り直す形にした。AC1 に reset と並行、P14 |
| G6 | アーキ | Windows の IL2CPP の Player が確かめていない native の経路に乗る | 採用 | 担当が「Editor に限る」を選んだ（A1-2。Player の起動を判定必須に足すより、問いを広げない）。§2.4 の行を Player 全体にした |
| G7 | アーキ | I1 の「探索した境界」に `Sha256` の他の呼び手が抜けている | 採用 | I1 に呼び手を列挙し、I2 に呼び手ごとの失敗の扱い（今のまま）を書いた |
| G8 | アーキ | `ContentSourceAdvisor.Inspect` は `InspectInstalled`。行番号と行数の誤り | 採用 | 本文を直した |
| G9 | アーキ | 責務マップに入出力の依存・Policy / I/O・公開の境界・単体 test の範囲の列が無い | 採用 | §3 に表を足した |
| G10 | アーキ | `ReadBudget` は「確定した破損と記録なしが両方 null」を公開の口に固定する | 採用 | A1-4 に 13 章へ書く事を足した |
| P1 | 目的 | 使う時の照合を省かない。test で確かめる | 既に在る | I1、AC2 |
| P2 | 目的 | 待ちが cache 全体の大きさに比例しない | 保留（後続） | このスライスは走査の定数を約 27 分の 1 にするが、`Inspect` は今も cache の file の数に比例する（128 entry で約 0.5 秒の見込み）。比例を断つのは記録から bytes を足す形（§2.4 の 3 行目）で、このスライスの後の値で要否を決める。測る値（AC9）はその判断の入力になる |
| P3 | 目的 | 待ちが Play の回数に比例しない（記録が伸びない） | 既に在る | このスライスは記録を足さない |
| P4 | 目的 | 共有の cache root の安全 | 既に在る | I6（lock を変えない）。S4-3c-2・S4-3c-3 の契約のまま |
| P5 | 目的 | 遊ぶだけの人にも同じ保証 | 一部 | 保証（I1〜I6）は Player にも同じ。速さは Editor だけ（G6）。Player の速さは §2.4 の Player の行 |
| P6 | 目的 | host の code を変えずに済む・新しく必須の呼び出しが無い | 既に在る | `ReadBudget` は任意。SampleGame の host は自分の port だけを替える |
| P7 | 目的 | 照合の件数・bytes・待ちを Play ごとに観測できる | 不採用 | 観測の記録を足すために制御の経路へ包みを足さない（telemetry は土台。既存の要求の組の log の `verifyMs`・`acquireMs` が待ちを示す）。このスライスの値は T3 で測る |
| P8 | 目的 | 作らない物（照合を省く仕組み、検証の設定、knob、保守の操作、常駐、UI、先回りの層） | 既に在る | どれも作らない。buffer の大きさは内部の定数で、設定にしない |
| A1 | 代替 | 同じ size・更新時刻のまま 1 byte を変えて検証が落ちる事。digest の memo を落とす | 採用 | AC2 を「1 回通した後に変え、size と更新時刻を戻して 2 回目が落ちる」にした。I6 |
| A2 | 代替 | 経路ごとの H の回数が今の表と一致する事を `VerifyTreeObserved` で数える（I5） | 一部 | 回数の不変は I6 に書き、memo・省略は AC2 が落とす。全ての経路の回数の test は、回数を変えないスライスで新しい fixture（Play の全経路）を作る費用に見合わない（変えないことは発見 C が diff で見る: §4 の「対象外を維持する方法」） |
| A3 | 代替 | `SafeToDelete` の走査も列挙の値にする | 不採用 | 追い出す entry ごとにだけ走り Play の経路に無い。削除の安全の判定を、測っていない利得のために変えない（A1-6） |
| A4 | 代替 | `ContentOriginGuard` の hash は lock を狭める行へ送る | 不採用 | 受信の hash は lock の範囲を変えずに実装だけを替えられる。同じ hash の口に揃えないと、受信だけが managed の遅さを残す |
| A5 | 代替 | 合間の回収の所要を非空の cache で記録する（移送の (2)） | 採用 | T3 の測定 2 で `Evict(long.MaxValue)` を観測として記録する（AC9） |
| A6 | 代替 | 閾値を 30%・15% にする | 不採用 | 測定のばらつき（実測 3 の 128 entry で 13.8〜15.6 秒）に対して余裕を残す。見込み（約 30%・約 4%）は閾値より十分小さい |
| A7 | 代替 | 2 GiB を超える長さの模擬 | 不採用 | 1 回の `BCryptHashData` に渡す長さを buffer 以下にする（A1-1）ので、長さの桁あふれは file の大きさに依らない。2 GiB の fixture の費用に見合わない |
| A8 | 代替 | 指紋は今は採らない。返す時の入力は cold の読みで、部分案（登録の前だけ全 hash）も選択肢に | 採用 | §2.7 の推奨と同じ。部分案は §2.4 の 2 行目に在る |

- 目的・利用者の欄は変えていないので、目的レビューのやり直しは要らない。採った変更（G1〜G6・A1・A5）は受け入れ条件と設計を変えたが、影響する A2 の観点（アーキテクチャゲート）の再レビューは、外部計画レビューの 1 巡目がこの統合案の全体を読むので、別に行わない。
- 照合の試行: 対象外（照合 script を使わない。§5）。

### 外部計画レビュー 1 巡目（PR #259 のコメント、対象 `79bc8a0c`、2026-12-10 に反映）

結論は「指摘の反映の後の GO を推奨。今の A3 の凍結には阻害 2 件」。D-4 の推奨（今は採らない）に賛成（owner の決定の代行ではない、とレビューが明記）。

| # | 指摘 | 採否 | 反映先・理由 |
|---|---|---|---|
| E1（P1-1） | 列挙の時点の値を使う設計と、列挙の後の消失を検出する AC5 が両立しない。P16 は遅延の実装だけの反例。測る時点の境界を既存の契約と照合して明示するか、再確認を残すか | 採用（境界を明示する側） | 先に Editor の Mono で再現した（§1 の実測 5: 列挙の後に消した file も列挙の時の値を返し、`-1` は現れない）。13 章「使用量」の契約は「読みが失敗した部分木は不明」で、読みの後の変更の検出は約束していないので、境界の明示は保証の変更ではない（owner に返さない）。I4 に境界と理由（協調する書き手は lock の中、lock の外の書き手は今も保証の外）を書き、AC5 を本物の file system で消す境界の test にし、P16 を再帰の指定の誤りに替えた。`VerifyTree` の size は hash の口が読んだ bytes の数で照合する（A1-3。size と digest が同じ読みを対象にする） |
| E2（P1-2） | `GuardStream` の増分の hash の初期化の失敗で stream の所有を失い、取得口の close が終わらない | 採用 | code で確かめた（`ContentOriginCallScope.cs:107` の数え上げと `:196`）。A1-1 に「hash を stream の前に作る、`Dispose` は stream を `finally` で閉じ元の失敗を上書きしない、追加・完了の失敗を取得元の不一致と記録しない」を書いた。AC3 (d) を作成・追加・完了の 3 つの失敗で、本物の guard と scope を通す形にし、P17・P18 を足した |
| E3（P2） | §3 の handle の寿命が A1-1 の pseudo handle と矛盾 | 採用 | §3 を直した |
| E4（P2） | digest の一致だけでは常に managed に落ちる実装を落とせない。fallback の選択と、選択の後の失敗で落とさない事を識別する。失敗の注入を製品の native の層で行う。`GuardStream` の native の呼び出しを観測する | 採用 | A1-1 に選んだ実装の観測と native の呼び出しの差し替えの口、A1-2 に「最初の hash の時に 1 回だけ選ぶ」。AC1・AC3 (d)、P19・P20 |
| E5（P2） | T3 の測定 1 の置き換えの revision は bytes と大きさの分布も揃えるか、同じ fixture の base と head で比べる | 採用 | 置き換える時は base と head を同じ run の同じ fixture で測り、比で読む（§5 の T3） |
| E6（P2） | 上位の計画が求めた Play の実経路の回数・bytes、lock の内訳の未測定を明記する | 採用 | §1 の「測っていない事」 |

- 前巡の阻害（E1・E2）は本文で閉じた。目的・利用者の欄は変えていない。採った変更は受け入れ条件と設計を変えたので、影響する A2 の観点（アーキテクチャゲート）の再レビューの代わりに、外部計画レビュー 2 巡目（前巡の指摘の解消と修正差分）で確かめる。

### 外部計画レビュー 2 巡目（PR #259 のコメント、対象 `a0c3e1af`、2026-12-10 に反映）

結論は「残る P1 1 件を閉じた後の A3 凍結を推奨」。前巡の E1・E2 は設計として解消、と確認された。D-4 は引き続き「今は採らない」を推奨（owner の決定の代行ではない）。

| # | 指摘 | 採否 | 反映先・理由 |
|---|---|---|---|
| F1（P1） | installer の前の manifest の先読みで native の hash が失敗すると、取得の結果の規則から漏れ、公開の取得から例外が出る | 採用 | code で確かめた（`ContentAcquisition.cs:194` は installer の try/catch の前、先読みは `TransportFailure` だけを捕まえる）。A1-2b（専用の型、新しい先読みの結果、`ArrivalFailure` への写し、§4 の例外）、AC3 (e)、P21 |
| F2（P2） | P6 の名指しが `ContentSha256` の増分の口だけで、`GuardStream` の変異が生き残る | 採用 | P6 を guard の複数の chunk の成功の test に名指し替えた |
| F3（P2） | 宣言の size だけが違う fixture で size の照合を確かめる | 採用 | AC2 に足した。P22 |
| F4（P2） | `EntryPointNotFoundException` の TestCase、選択と注入の状態の復元、PR の概要の patch の範囲 | 採用 | AC1 と §5 の表。PR の概要は P1〜P22 に揃えた |

- 前巡の阻害（F1）は本文で閉じた。変更は失敗の経路の 1 つの正規化と test の追加で、目的・利用者・他の受け入れ条件の意味は変えていない。

## 6. Phase B 実装結果

- 実装（§4 の順）: `ContentSha256`（新規。bytes・file・増分の 3 つの口、`UNITY_EDITOR_WIN` の時だけ CNG の P/Invoke、選択の観測 `Selected`、test の差し替えの口 `OverrideNativeForTests` と `ContentSha256NativeCalls`、失敗の型 `ContentHashUnavailableException : IOException`）。`ContentDeliveryFiles.Sha256` の 2 つの口は委ねるだけ。`VerifyTree` と `Measure` は `DirectoryInfo.GetFileSystemInfos()` の列挙の値。`GuardStream` は増分の口（stream を開く前に作る）。先読みは専用の型を捕まえて `ContentPreReadOutcome.HashUnavailable` を返し、`ForPreRead` は `End(ArrivalFailure)` に写す（`ContentAcquisition.cs` は変えていない。A1-2b の例外は enum の値 1 つと写しの 1 行と guard の catch だけ）。`ContentCacheStore.ReadBudget()`、test の通知 `MeasureObserved`・`MeasureListed`。`ContentSourceAdvisor` は `VerifyWithManifest`。SampleGame の `CacheStorePort` を internal にし `RecordedBudget` を `ReadBudget` へ。13 章（hash の実装と失敗の扱い、`ReadBudget`、使用量の測る時点の境界、取消を見ない区間の長さ）。
- B が決めた値: file を読む buffer と 1 回の `BCryptHashData` に渡す長さの上限は 1 MiB（`ContentSha256.ChunkBytes`）。file の読みの buffer は thread ごとに 1 つを使い回す（呼び出しの間だけ CNG へ渡す入力なので、A1-1 の制約に触れない）。
- B 適応（設計を変えない読み方の確定。発見 C が見る所）:
  - 増分の口の「終えて値を得る」は handle を閉じ、次の handle は次に使う時に作る（A1-1 の「新しい handle を作る」を遅らせた形。reset の意味は同じで `Incremental_ResetsBetweenFiles` が見る。作成の失敗は、guard では stream を開く前の作成で出る）。
  - `VerifyTree` の file の不在は、列挙の集合での引き当て（大小文字を区別しない）で `MissingFile` にする。列挙の後・hash の前に file が消えた競りは、今は `FileNotFoundException`（判定できない）になる。base では `FileInfo.Exists` の偽で `MissingFile`（確定した破損）になっていた窓で、確定した破損を減らす側の変化（I2 と同じ向き）。lock の中の協調する書き手との間では起きない（I4 の境界と同じ）。
  - `ContentAcquisitionRulesTests` の enum の数の assert を 9 から 10 にし、`PreRead` に `HashUnavailable` の TestCase を足した（新しい値を足した事の写し）。
  - test の補助: `ContentCacheFixture` に `PublishFiles`（複数・入れ子・大小文字だけ違う区切りの revision）・`VerifyEntry`・`FileSymlink` を足した。取得口と stream の open・close の順を記録する取得元は、既存の `RecordingOrigin`（`UnitOriginFixture.cs`）と名前が当たったので `CloseOrderOrigin` にした。native の失敗の注入は `NativeFaults`（本物の CNG を包み、口と段を選んで失敗の状態を返す）。`GuardHashFailure_ClosesStreamAndSourceOnce` は、閉じない実装で test が止まり続けないよう、呼び手の token に 60 秒の上限を付けた（成功の経路では待たず、鳴れば assert が落ちる）。
- 機械検査: `pwsh tools/contract-audit.ps1` は errors 0・warnings 0（検査 1〜9）。`pwsh tools/docs-audit.ps1` は errors 0（警告 4 件は作業台の HANDOFF の §7・§8 の見出しで、この変更と無関係）。
- Editor の compile: 2026-12-10 にこの PC の窓のある Editor（6000.6.9f1）で refresh・recompile し、compile error 0（1 回目は test の型の名前の衝突で失敗し、上の改名で直した）。変えた file から出る warning は無かった。
- T1（起点 filter の限定 run。`tools/Harness/watch-unity-run.ps1` 越し、2026-12-10、作業中の tree（この commit と同じ内容））: filter は `OneStarMaker\.Tests\.BuildContent\.Distribution\.|SampleGame\.Tests\.Editor\.Build\.ContentRetentionHostTests|OneStarMaker\.Tests\.Editor\.Build\.(ContentOriginHeadWriterTests|ContentPurposeIndexPublishTests|RegisteredDirectoryProviderTests|Units\.BuildContentUnitsTests|EditorSnapshotCandidateIntegrationTests|OverlayFromLocalEditsIntegrationTests|OverlayFromLocalEditsR8Tests|OverlayRegistrationIntegrationTests|PurposeBuildIndexIntegrationTests|RegisteredDirectoryRouteIntegrationTests)|OneStarMaker\.Tests\.Editor\.ContentUnits\.`（`ContentDeliveryFiles.Sha256` を参照する他の assembly の test を検索で足した）。結果: total 852、passed 835、failed 1、skipped 16、inconclusive 0、compile error 0、所要 約 26 分。§5 の表の test と P7・P9 の名指しの test は 73 case が全て `Passed`（file の symlink の case も Ignore にならずに走った）。
  - failed の 1 件は `OneStarMaker.Tests.Editor.Build.OverlayFromLocalEditsR8Tests.R8_PartialCheckout_PlansBuildsAndPlaysLikeR4`（`[Explicit]`。2 つの checkout にまたがる手の手順の (3)）。filter が class を名指したので `[Explicit]` の test が走り、(1) の package（`TestResults/s34a-r8-package/base.json`）が無いまま `OverlayFromLocalEditsR8Tests.cs:96` の `File.ReadAllText` で `DirectoryNotFoundException`。Distribution の code に届く前で、この変更と関係しない（切り分けは subagent。以前の run ではこの test は全て Skipped）。同じ run で (1) の `R8_ProduceBaseAndSourcesForACleanCheckout` も走って package を作ったので、それは消した。**判定 C の限定 filter と全回帰で、`OverlayFromLocalEditsR8Tests` を filter で名指さない**（全回帰の空 filter では `[Explicit]` は走らない）。
  - Unity は XML の完成の後に既知の終了 stall になり、見張りが停止規則のとおり止めた（`forcedStop` 真、`stopConfirmed` 真、`runnerExitedAfterStop` 真、`stall-note.json` あり）。強制で止めた run なので、この T1 は成功の証拠にしない（判定 C の限定 run が受け入れ条件の証拠）。証拠はこの PC の `TestResults/s4-3c-4-b-t1/`（git の外。push しない）。
- 実行していない物: T3（判定 C の担当）、誤った実装の patch の run（判定 C）、全回帰（全回帰ゲート）、Player（A1-2 で対象外）。
- 未解決の指摘: なし。

### 差し戻し 1 巡目の修正（2026-12-10、修正の commit `55d28ce7`）

- 対象: §7 の発見 C の阻害の指摘 B-1（大小文字を区別する directory の上で、manifest に無い大小文字だけ違う file が `VerifyTree` を通る）。B 適応として直した（I1・I2 の意味と A1-3 の大小文字を区別しない引き当ては変えていない。Phase A へは返さない）。
- 修正: `ContentDeliveryFiles.VerifyTree` の列挙で、`files.Add` が偽を返した（大小文字を区別しない同じ path を 2 度見た）ら、今の集合の不一致と同じ `ContentDeliveryException(IntegrityMismatch, "Installed file set differs from the manifest.")` で投げる。大小文字を区別しない volume では列挙が同じ path を 2 度返さないので、`CaseOnlyDifferentDirectories_Verify`（G3）の答えは変わらない。
- test: `D.ContentCachePlaceTests.CaseOnlyDuplicateFile_FailsVerifyTree` を足した。1 file の entry を製品の取得で入れ、`content` を大小文字を区別する directory に置き換え（空の directory に `fsutil file setCaseSensitiveInfo` で属性を付けてから file を移し、名前を戻す。fixture の `ContentCacheFixture.CaseSensitive`。属性を付けられない環境では Ignore）、manifest どおりなら検証を通る事を前提として確かめた後、`PAYLOAD.BIN`（別の bytes）を隣に置くと `IntegrityMismatch` で落ちる事を見る。§5 の AC4 の行と P23 を同じ commit で足した（受け入れ条件の意味は変えていない）。
- 機械検査: `pwsh tools/contract-audit.ps1` は errors 0・warnings 0（検査 1〜9）。
- T1（`tools/Harness/watch-unity-run.ps1` 越し、2026-12-10、修正の commit と同じ内容の tree）: filter は `OneStarMaker\.Tests\.BuildContent\.Distribution\.(ContentCachePlaceTests|ContentCacheSweepTests|ContentCacheRepairTests)\.`。結果: step `passed`・exit 0、total 97、passed 97、failed 0、skipped 0、inconclusive 0、compile error 0、Unity は自然終了（`forcedStop` 偽）、test の実行は約 2 分。足した test は Ignore にならずに走り `Passed`（この PC では属性を付けられた）。証拠はこの PC の `TestResults/s4-3c-4-b2-t1/`（git の外。push しない）。判定 C の証拠ではない。
- 誤った実装の patch（P23）の run は取っていない（判定 C）。動作確認は流し直していない（直しは列挙の 1 か所の分岐で、T3 の操作・観測の経路と値を変えない）。
- 未解決の指摘: なし。§7 の後続スライスの入力（manifest が `a.bin`、disk が `A.bin` だけの entry）は実装していない。

### 差し戻し 2 巡目の修正（2026-12-10、修正の commit `93898d47`）

- 対象: §7 の判定 C の阻害の指摘 J-1（AC6 の test が、確定した破損の記録の値を返す実装（P10）を赤にしない）。B 適応として直した（AC6 と I5 の意味は変えていない。Phase A へは返さない）。
- 修正: test だけ。`D.ContentCacheBudgetTests.ReadBudget_EqualsInspectBudgetInEveryRecordState` に、値を持つ確定した破損の記録の case を 2 つ足した（期待値 null）。`brokenZeroBytes` は `{"version":1,"bytes":0}`（`ContentRetentionRecords.BudgetContentValid` の偽）、`brokenVersionZero` は `{"version":0,"bytes":5}`（`ContentCacheDamage.ClassifyRecord` の版が 1 未満）。既存の `broken`（JSON として読めない）は残した。§5 の AC6 の行の case の説明を同じ commit で書き換えた（test の名前は変えていない）。
- 製品の code は変えていない: `ReadBudget` は `ReadBudgetFile().Value?.bytes` で、`ReadControlRecord` は分類が `Valid` でない時に値を null にする（`ContentCacheStore.Retention.cs:376`〜`377`）。足した 2 case は head で `Passed`（下の T1）。
- P10 との対応（読みで確かめた。patch の run は取っていない）: 判定 C の P10 は確定した破損の時に記録を読み直して `bytes` を返すので、足した 2 case では 0 と 5 を返し、期待値 null と食い違う。
- 機械検査: `pwsh tools/contract-audit.ps1` は errors 0・warnings 0（検査 1〜9）。
- T1（`tools/Harness/watch-unity-run.ps1` 越し、2026-12-10、修正の commit と同じ内容の tree）: filter は `OneStarMaker\.Tests\.BuildContent\.Distribution\.ContentCacheBudgetTests\.|SampleGame\.Tests\.Editor\.Build\.ContentRetentionHostTests\.`。結果: step `passed`・exit 0、total 37、passed 37、failed 0、skipped 0、inconclusive 0、compile error 0、Unity は自然終了（`forcedStop` 偽）、所要 約 1 分 15 秒。`ReadBudget_EqualsInspectBudgetInEveryRecordState` の 7 case が全て `Passed`。証拠はこの PC の `TestResults/s4-3c-4-b3-t1/`（git の外。push しない）。判定 C の証拠ではない。
- 実行していない物: 誤った実装の patch の run（P10 ほか。判定 C）、T3（製品の code を変えていないので入力に届かない。判断は判定 C）、動作確認（同じ理由で流し直していない）。
- 未解決の指摘: なし。

### 動作確認（Phase B の後）

- 実行: 2026-12-10、B の session とは別の新しい session（実装の担当以外）。対象 head `fac5107e`（main checkout、branch `claude/s4-3c-4-verify-cost`）。Editor 6000.6.9f1（閉じていたので `unity open` で起動し、測定の後に未保存の変更（Dirty の Scene・`Assets/` の asset）が 0 である事を確かめて `EditorApplication.Exit(0)` で閉じた。process と `unity/Temp/UnityLockfile` の消滅を確かめた）。`git status --short` は前後とも空。
- 手順: §5 の T3 と同じ。`tools/unity-editor.cmd eval` で background thread を起こす C# を送り、`"started"` が返った。結果の file に `DONE` が出た（`ERR` なし）。測定 2 の一時 directory（`%TEMP%` の下）は削除した（`cleanup ok`）。
- 生の観測:
  - 実装の選択の観測 `ContentSha256.Selected` は、測定の前（この Editor の起動の後で、まだ hash していない時点）に `Unselected`。
  - 測定 1: 指定の revision（`spring-full/20261124T012454079Z-acf9b18d0b714e9b8ab84e2eefad2c0d`、`content` の下 253 file、6,671,508 bytes）が在った。warm の後、`InstalledRevisionVerifier.VerifyInsideLease` 5 回の ms は 282、235、226、240、272。
  - 測定 2: 128 entry（各 8 directory × 32 file × 1 KiB）の `Inspect()` 3 回は 769、723、722 ms で、3 回とも `Entries.Count` 128、`UsageComplete` 真、`CorruptPaths` 0 件。`Evict(long.MaxValue)` 3 回は 1,239、1,203、1,201 ms で、結果は 3 回とも 0 件。
- 検証経路の期待との差: なし（`DONE` まで走り、`Entries.Count` は 128）。値の合否は見ていない（判定 C）。
- 未実施: なし。
- 証拠: 送った C# の全文と結果の file はこの PC の `TestResults/s4-3c-4-opcheck/`（git の外。push しない）。

## 7. Phase C

### 発見 C（2026-12-10、差し戻し）

- 種別・入力: 発見 C。implementation base `4e2bcfbf` / head `fac5107e` の commit で固定した完全な差分（引き継ぐ commit `322edb75`。`fac5107e` からの差分が HANDOFF だけである事を確かめた）。evidence bundle・stage は使っていない（未生成）。
- 開始の照合: 渡された SHA と HEAD は一致し、作業ツリーは clean。PR #259 の head も `322edb75`。PR の状態ブロックの `引き継ぐ commit` は `fac5107e`（動作確認の記録の前の値）のままで、渡された SHA と食い違っていた。状態ブロックの他の行も「動作確認（作業中）」で、動作確認の記録 commit の後に更新されていないだけと読み、引き継いだ（HEAD・票・PR の head が揃っており、照合が防ぐ「別の commit を引き継ぐ」には当たらない）。状態ブロックの更新は進行役が行う。PR の timeline に、`fac5107e` の後のレビュー・コメントは無かった。
- 担当: Anthropic の Claude Opus 5.5。新しい session で、Phase A・B・動作確認の session とは別（subagent は使っていない）。実装と同じ系列なので、共通の盲点がありうる。
- 読んだ範囲: §0〜§6（§2.6・§5.1 を含む）、製品の差分の全て（`ContentSha256` の全文、`ContentDeliveryFiles`、`ContentOriginGuard` の先読みと `GuardStream`、`ContentCacheStore` の `Measure`・`ReadBudget`・`Execute`・記録の読み、`ContentAcquisitionRules`、`ContentSourceAdvisor`、SampleGame の host）、13 章と上位の計画の差分、`ContentSha256Tests` の選択・失敗の注入・並行の test。他の test は名前と §5 の表の対応だけを見た。
- 実行した確認（Unity は流していない）:
  - `pwsh tools/contract-audit.ps1`: errors=0 warnings=0（検査 1〜9）。
  - §5 の表の test 名 29 個（AC1〜AC7。P7・P9 の名指しを含む）が head の code に 1 つずつ在る。
  - 新規・変更の Unity 側の `.cs` は全て先頭が `#nullable enable` で、追加の行に `record`・`Task.Delay`・`Thread.Sleep` は無い。
  - §4 が「diff に出れば阻害の候補」とした `ContentAcquisition.cs`・`ContentUnitAcquisition.cs`・`InstalledRevisionVerifier.cs` と asmdef は差分に無い。A1-2b の例外は、enum の値 1 つ（`HashUnavailable`）、`ForPreRead` の写し 1 行、先読みの catch 1 つだけで、計画の範囲に収まる。`ContentSourceAdvisor` は `VerifyWithManifest`（同じ lease の 1H）に替わっただけ。
  - `ReadBudget` は `Inspect` と同じ `Execute`（同じ transaction lock、同じ例外の写し）の中で、`ReadRetentionUnsafe` と同じ `ReadBudgetFile().Value?.bytes` を返す（I5 の値と `Busy` の扱いが `Inspect` と一致する）。
  - 大小文字を区別する directory の観測（B-1 の根拠）: この PC の C:（NTFS）の scratchpad で、管理者権限なしに `fsutil file setCaseSensitiveInfo <dir> enable` が通り、その下に作った directory も同じ属性を継いだ。そこに `a.bin` と `A.bin` を置くと、`DirectoryInfo.GetFileSystemInfos()` は 2 つとも返し、`StringComparer.OrdinalIgnoreCase` の `HashSet<string>` への 2 つ目の `Add` は偽を返した。
- B 適応の 2 点（§6）の確認:
  - 増分の handle の作り直しを遅らせた形: 受け入れる。`GuardStream` は 1 つの file に 1 つで、stream を開く前に作った handle を最初の `Finish` まで使う。遅れて作るのは `Finish` の後に再び使われた時だけで、その作成の失敗は追加・完了の段の失敗として読みの失敗で投げ、不一致として記録しない。reset の意味（終えた後は空の状態から）は `IncrementalHash.GetHashAndReset` と同じ。
  - `VerifyTree` の列挙の後の消失が判定できない（`FileNotFoundException`）になる窓: 受け入れる。確定した破損を減らす側の変化（I2 の向き）で、lock の中の協調する書き手との間では起きない（I4 の境界と同じ）。
- 構造適合: 責務マップと合う。依存の向き・asmdef・Runtime と Editor の境界（native は `UNITY_EDITOR_WIN` の時だけ compile）は計画どおり。公開 API は `ReadBudget` の 1 つだけ。行数の説明（分割の命令ではない）:
  - `ContentSha256.cs` は 369 行（見込みは 150）。差は、test の差し替えの口（`ContentSha256NativeCalls`、`OverrideNativeForTests`）、`SafeHandle` の派生、managed の状態、選択の規則の説明の comment で、変更の理由は「SHA-256 の計算」の 1 つのまま。非分割が妥当。
  - `ContentCacheStore.Sweep.cs` は 608 行（既存由来の超過。この変更は test の通知 2 つと `Measure` の歩き方だけで責務を足していない）。非分割が妥当。
  - `ContentSha256Tests.cs` は 493 行（見込みは 200）。AC1〜AC3 の case と、失敗の注入（`NativeFaults`）・閉じる順を記録する取得元（`CloseOrderOrigin`）の fixture の分。
- 阻害の指摘（B へ戻す。B 適応で直せると読む）:
  - **B-1 大小文字を区別する directory の上で、manifest に無い file が `VerifyTree` を通る。** 違反根拠: I1（「manifest の file の集合・size・SHA-256 と一致しない content は、どの経路でも検証を通らない」）。一次証拠: `ContentDeliveryFiles.cs` の `VerifyTree` は、列挙した file の相対 path を `HashSet<string>(StringComparer.OrdinalIgnoreCase)` に入れ（`files.Add(...)` の戻り値を見ない）、その集合を manifest の path の列と `SequenceEqual` で比べる。base は列挙した file を `List<string>` に入れていたので、数の違いで不一致になっていた。順序: cache root を大小文字を区別する NTFS の directory の下に置く（WSL から作った directory、または `fsutil file setCaseSensitiveInfo`。この PC では管理者権限なしで作れ、子の directory が属性を継ぐ）→ installed の entry の manifest は `content/a.bin` だけ → `a.bin` の隣に `A.bin`（manifest に無い bytes）が置かれる → `VerifyInsideLease` → 列挙は 2 つを返すが集合は `a.bin` か `A.bin` の 1 つになり、manifest の列と大小文字を区別せずに一致する → `files.Contains("a.bin")` は真で、`Resolve` の path（正しい大小文字の `a.bin`）の hash と size は一致する → 検証が通る。base では同じ順序で `IntegrityMismatch` だった（この変更が入れた退行）。`ContentLocalNtfs.Require` は volume が NTFS かだけを見るので、この directory を拒まない。staging の検証・再利用・候補・起動・登録の全ての検証が `VerifyTree` を通るので、全ての経路に当たる。直しの方向（B 適応の範囲と読む。違えば A へ返す）: `files.Add` が偽を返したら、今の集合の不一致と同じ `IntegrityMismatch` で投げる。A1-3 の大小文字を区別しない引き当て（G3 の `Data/a.bin` と `data/b.bin`）は変えない（大小文字を区別しない volume では、列挙が同じ path を 2 度返す事は無い）。
- 後続スライスの入力（現スライスでは実装しない）:
  - 大小文字を区別する directory の上で、manifest が `a.bin`、disk が `A.bin` だけの entry: base は `FileInfo.Exists` の偽で `MissingFile`（確定した破損。取得の中の修理が直す）、head は集合の引き当てが通った後の hash の open が `FileNotFoundException`（判定できない）になり、自動では直らない（壊れた entry を判定できないのまま残す）。I2 は逆向き（失敗を破損と読む事）を禁じる条件で、こちらはどの凍結条件にも違反しない。B 適応の 2 点目の窓と同じ分類の変化。直すなら、引き当てで得た列挙の実の名前と manifest の path を大小文字を区別して比べる形が要り、大小文字を区別する directory の扱いを決める事になる。Phase D の harvest で上位の program の「S4-3c-4 から移送した入力」に書く。
  - PR #259 の状態ブロックの `引き継ぐ commit` と「次の担当」が、動作確認の記録 commit `322edb75` の後に更新されていない（上の開始の照合）。進行役が直す。
- 判定 C への読みの注意（凍結条件の合否を変えない）: AC1〜AC3 の native を使う test は、`ContentSha256.DefaultNativeCalls` が null の時に `Assert.Ignore` になる。Windows の Editor で native の口が誤って null を返す実装は、これらの test を落とさずに Skipped にする。判定 C は表の test が全て `Passed` である事を見る（flow.md の規則のまま）ので、Skipped を通過と読まない。
- 判定必須のうち未実行: 全て（判定 C が GO 候補 head で取る）。
- B と発見 C の差し戻しの巡: これを受けた修正が 1 巡目（上限 4 巡）。

### 発見 C の修正差分の確認（2026-12-10、差し戻し 1 巡目、head `55d28ce7`）

- 種別・入力: 発見 C（B-1 を挙げた担当の工程）。前の implementation head `fac5107e` から `55d28ce7` までの修正差分（引き継ぐ commit `a759d52c`）。evidence bundle・stage は使っていない（未生成）。
- 開始の照合: 渡された SHA と HEAD は一致し、作業ツリーは clean。implementation head `55d28ce7` は HEAD の祖先で、そこから HEAD までの差分は HANDOFF だけ。PR #259 の head と状態ブロックの `引き継ぐ commit`（`a759d52c`）・implementation base / head（`4e2bcfbf` / `55d28ce7`）も一致した。PR の timeline に、独立レビューの全文の後の新しいレビュー・コメントは無かった。
- 担当: Anthropic の Claude Opus 5.5。新しい session（B-1 を挙げた発見 C の session とも、B の session とも別。subagent は使っていない）。実装と同じ系列なので、共通の盲点がありうる。
- 読んだ範囲: §0、§2.2 の I1・I2、§2.5 の A1-3、§5 の AC4 の行と P15・P23、§6、§7。修正差分の全て（`ContentDeliveryFiles.VerifyTree` の 1 か所、`ContentCacheFixture.CaseSensitive`、`ContentCachePlaceTests.CaseOnlyDuplicateFile_FailsVerifyTree`）。重複の判断のために、修正の周りの `VerifyTree` の全体、`Resolve`、`ContentManifestValidation` の path の集合の検査を読んだ。
- 実行した確認（Unity は流していない）: `pwsh tools/contract-audit.ps1` は違反なし（検査 1〜9）。
- B-1: **閉じた。** 列挙が大小文字を区別しない同じ path を 2 度返すと、`files.Add` の偽で `IntegrityMismatch` を投げる。file の名前の重複（`a.bin` と `A.bin`）も、directory の名前の重複から生じる重複（`Data/a.bin` と `data/a.bin`）も同じ分岐に当たる。
- 修正が有効な entry を落とさない事: `ContentManifestValidation` は manifest の path を `OrdinalIgnoreCase` の集合に入れて重複を `InvalidManifest` で拒むので、検証を通った manifest には大小文字だけ違う 2 つの path が無い。大小文字を区別する directory に有効な entry を入れても（G3 の `Data/a.bin` と `data/b.bin` は別の directory になる）、列挙の path は大小文字を区別せずに互いに異なり、新しい分岐に当たらない。大小文字を区別しない volume では、列挙が同じ path を 2 度返さない。I2（hash の失敗を破損と読まない）の経路は変わらない。
- test と P23: 誤った実装（`files.Add` の戻り値を見ない）では、集合は 2 つの片方になり、集合の比較と `files.Contains` が大小文字を区別せずに通り、`Resolve` の path（manifest の大小文字の `payload.bin`）の hash と size が一致して検証が通るので、`Assert.Throws` が落ちる。前提の 2 つの assert（manifest どおりなら通る、file が 2 つ並ぶ）が、directory が大小文字を区別しない時に誤って通る事を防ぐ（区別しなければ `PAYLOAD.BIN` の書き込みが上書きになり、file の数の前提で落ちる）。`fsutil` が失敗する環境だけが Ignore になる。
- 新しい阻害の指摘: なし。
- 後続スライスの入力: 前回の 2 件のまま（足す物なし）。
- 判定 C への読みの注意（凍結条件の合否を変えない）: `CaseOnlyDuplicateFile_FailsVerifyTree` は大小文字を区別する directory を作れない環境で Ignore になる。前回の注意と同じく、表の test が `Passed` である事を見て、Skipped を通過と読まない。`ContentCacheFixture` に足したのは method 1 つ（既存の member は変えていない）。
- 結論: 差し戻しの修正は収束した。発見 C に未解決の阻害の指摘は無い。独立レビューは阻害の指摘を出していない（§8）ので、レビューの工程を出て判定 C へ進む。

### 判定 C（実行）（2026-12-10）

- 担当: Anthropic の Claude Opus 5.5。新しい session（Phase A・B・動作確認・発見 C の session とは別。subagent は使っていない）。合否・GO / NO-GO は書かない（判断担当）。
- 開始の照合: 渡された SHA `f0dbb341` と HEAD は一致し、作業ツリーは clean。implementation head `55d28ce7` は HEAD の祖先で、そこから HEAD までの差分は HANDOFF だけ。PR #259 の head と状態ブロックの `引き継ぐ commit`・implementation base / head も一致した。PR の timeline に、独立レビューの全文の後の新しいレビュー・コメントは無かった。
- 対象: 全 run を HEAD `f0dbb3418ba7aaac62d493ca2f30754db8725d3a`（製品の code は implementation head `55d28ce7` と同じ）の main checkout で取った。Unity 6000.6.9f1。batch の run は `tools/Harness/watch-unity-run.ps1` 越し（sandbox 外）で、1 本ずつ順に流した。batch の run と T3 の Editor は重ねていない。
- 生の結果の置き場: この PC の `TestResults/s4-3c-4-judge/`（git の外。push しない）。`COMMANDS.md`（使ったコマンド）、`commands.log`（run ごとの filter・head・当てた patch・見張りの終了コード・外した後の clean）、`make_patches.py` と `patches/P1.patch`〜`P23.patch`、`runs/<name>/`（`watch-summary.json`・`launcher.json`・runner の標準出力と標準エラー・`<guid>/results.xml`・`unity.log`・`step.json`）、`t3/`（送った C#・結果の file・`git status` の前後）。
- patch の書き方の事実（言明どおりかの確認は判断担当）: 各 patch は製品の 1 file（P4・P14・P20 は同じ file の複数の hunk）だけを変える。P1 は完了（`BCryptFinishHash`）の状態だけを見ない形。P10 は、記録の判定が確定した破損の時に記録を読み直して値を返し、読めなければ null を返す形。P14 は、最初に作った handle を static に持って共有し、終えた後も使えるよう CNG の再利用の flag（`BCRYPT_HASH_REUSABLE_FLAG`）で作る形。P19 は選択の値も managed にする形。全ての patch は HEAD で `git apply --check` が通り、run ごとに当てて流し、`git apply -R` で外して `git status --short` が空に戻った（commit していない）。

| run | filter（名指しの test。`D.` = `OneStarMaker.Tests.BuildContent.Distribution.`） | step の status / exit | total / passed / failed / skipped / inconclusive | Unity の終了 | 名指しの test の結果 |
|---|---|---|---|---|---|
| 限定 run（patch なし） | §5 の表の AC1〜AC7 の test 全て（34 method） | passed / 0 | 74 / 74 / 0 / 0 / 0 | 自然終了 | 表の test 34 method が全て XML に在り、全 case が `Passed` |
| P1 | `D.ContentSha256Tests.NativeFailure_ThrowsInsteadOfReturning` | failed / 1 | 8 / 6 / 2 / 0 / 0 | 自然終了（Unity の終了コード 2） | `("finish","bytes")`・`("finish","file")` が Failed |
| P2 | `D.ContentSha256Tests.File_MatchesManagedAcrossBufferBoundaries`、`ChangedByteAfterTheFirstBuffer_FailsVerification` | failed / 1 | 8 / 4 / 4 / 0 / 0 | 同上 | `File_…(1048577)`・`(3145728)`、`ChangedByte…("last")`・`("afterTheFirstBuffer")` が Failed |
| P3 | `D.ContentSha256Tests.Bytes_MatchManagedForKnownInputs` | failed / 1 | 6 / 0 / 6 / 0 / 0 | 同上 | 6 case 全て Failed |
| P4 | `D.ContentSha256Tests.NativeFailure_ThrowsInsteadOfReturning` | failed / 1 | 8 / 0 / 8 / 0 / 0 | 同上 | 8 case 全て Failed |
| P5 | `D.ContentCacheRepairTests.HashFailure_IsUndeterminedAndNotQuarantined` | failed / 1 | 1 / 0 / 1 / 0 / 0 | 同上 | Failed |
| P6 | `D.ContentOriginGuardTests.MultiChunkDelivery_IsAcceptedAsMatched` | failed / 1 | 2 / 0 / 2 / 0 / 0 | 同上 | 2 case 全て Failed |
| P7 | `D.ContentCachePlaceTests.ReparseInsideContent_FailsVerifyTree` | failed / 1 | 2 / 0 / 2 / 0 / 0 | 同上 | 2 case 全て Failed |
| P8 | `D.ContentCachePlaceTests.JunctionInsideTheCache_IsNotCounted` | failed / 1 | 4 / 0 / 4 / 0 / 0 | 同上 | 4 case 全て Failed |
| P9 | `D.ContentCacheSweepTests.OtherEntryUnlistable_UsageUnknownBlocksOnlyNewReservations` | failed / 1 | 1 / 0 / 1 / 0 / 0 | 同上 | Failed |
| P10 | `D.ContentCacheBudgetTests.ReadBudget_EqualsInspectBudgetInEveryRecordState` | passed / 0 | 5 / 5 / 0 / 0 / 0 | 自然終了 | 5 case 全て `Passed`（patch の file の変更は compile された: `unity.log` に `OneStarMaker.Runtime.dll` の Csc） |
| P11 | `D.ContentSourceAdvisorTests.Inspect_HashesEachRevisionOnce` | failed / 1 | 1 / 0 / 1 / 0 / 0 | 自然終了（Unity の終了コード 2） | Failed |
| P12 | `D.ContentCacheBudgetTests.ReadBudget_DoesNotWalkInstalled` | failed / 1 | 1 / 0 / 1 / 0 / 0 | 同上 | Failed |
| P13 | `SampleGame.Tests.Editor.Build.ContentRetentionHostTests.RecordedBudget_ReadsWithoutWalking` | failed / 1 | 1 / 0 / 1 / 0 / 0 | 同上 | Failed |
| P14 | `D.ContentSha256Tests.ConcurrentHashes_MatchManaged` | failed / 1 | 1 / 0 / 1 / 0 / 0 | 同上 | Failed |
| P15 | `D.ContentCachePlaceTests.CaseOnlyDifferentDirectories_Verify` | failed / 1 | 1 / 0 / 1 / 0 / 0 | 同上 | Failed |
| P16 | `D.ContentCachePlaceTests.JunctionInsideTheCache_IsNotCounted` | failed / 1 | 4 / 0 / 4 / 0 / 0 | 同上 | 4 case 全て Failed |
| P17 | `D.ContentSha256Tests.GuardHashFailure_ClosesStreamAndSourceOnce` | failed / 1 | 3 / 2 / 1 / 0 / 0 | 同上 | `("create")` が Failed（run は約 2 分） |
| P18 | `D.ContentSha256Tests.GuardHashFailure_ClosesStreamAndSourceOnce` | failed / 1 | 3 / 2 / 1 / 0 / 0 | 同上 | `("finish")` が Failed |
| P19 | `D.ContentSha256Tests.WindowsEditor_SelectsNative` | failed / 1 | 1 / 0 / 1 / 0 / 0 | 同上 | Failed |
| P20 | `D.ContentSha256Tests.Guard_UsesTheNativeIncrementalHash` | failed / 1 | 1 / 0 / 1 / 0 / 0 | 同上 | Failed |
| P21 | `D.ContentAcquisitionTests.PreReadHashFailure_EndsAsArrivalFailure` | failed / 1 | 1 / 0 / 1 / 0 / 0 | 同上 | Failed |
| P22 | `D.ContentSha256Tests.DeclaredSizeDiffers_FailsVerification` | failed / 1 | 1 / 0 / 1 / 0 / 0 | 同上 | Failed |
| P23 | `D.ContentCachePlaceTests.CaseOnlyDuplicateFile_FailsVerifyTree` | failed / 1 | 1 / 0 / 1 / 0 / 0 | 同上 | Failed（Ignore ではない） |

- 全 24 run で、見張りの終了コードは 0（`runner-exited`）、`forcedStop` は偽（終了 stall は起きず、止めた run は無い）、compile error 0、`stall-note.json` なし。filter の形は `<class>\.(<method>|…)(\(|$)` で、実際の文字列は `commands.log` の `COMMAND` 行。所要は限定 run が約 3 分、patch の run が各約 1 分（P17 は約 2 分）。step が `failed` の run の `failure` は「失敗したテストがあります」「XML root result が Passed ではありません」「Unity process が正常終了しませんでした: 2」の 3 行。
- T3（`t3/t3-result.txt`）: 窓のある Editor は閉じていたので自分で `unity open` で起動し、`ready` の後に eval で background thread を起こす C# を送った（`"started"` が返り、結果の file に `DONE` と `cleanup ok`。`ERR` なし）。測定の前の `ContentSha256.Selected` は `Unselected`、測定 1 の後は `Native`。
  - 測定 1: 指定の revision（`spring-full/20261124T012454079Z-acf9b18d0b714e9b8ab84e2eefad2c0d`、`content` の下 253 file、6,671,508 bytes）が在った（置き換えていない）。warm の後、`InstalledRevisionVerifier.VerifyInsideLease` 5 回の ms は 275、246、242、241、251。
  - 測定 2: 128 entry（各 8 directory × 32 file × 1 KiB）の `Inspect()` 3 回は 784、770、801 ms で、3 回とも `Entries.Count` 128、`UsageComplete` 真、`CorruptPaths` 0 件。`Evict(long.MaxValue)` 3 回は 1,246、1,283、1,274 ms で、結果は 3 回とも 0 件。一時 directory は削除した。
  - 送った C# は動作確認の C# と同じ手順（`t3/t3.cs`）。cmd の 1 行の上限を超えたので、行頭の空白・空行を除き、reflection の BindingFlags の組を同じ値の整数に替えた形（`t3/t3-sent.cs`）を送った。
  - 測定の後、Dirty の Scene 0・`Assets/` の Dirty の asset 0 を確かめて `EditorApplication.Exit(0)` で閉じ、process と `unity/Temp/UnityLockfile` の消滅を確かめた。`git status --short` は前後とも空。
- 実行していない物: 全回帰（全回帰ゲート）。取り直し・追加の run は無い。

### 判定 C（2026-12-10、NO-GO）

- 担当: Anthropic の Claude Opus 5.5。新しい session（Phase A・B・動作確認・発見 C・判定 C の実行の session とは別。subagent は使っていない）。実装と同じ系列なので、共通の盲点がありうる。Unity は流していない。
- 開始の照合: 渡された SHA `d07a6306` と HEAD は一致し、作業ツリーは clean。implementation head `55d28ce7` から HEAD までの差分は HANDOFF だけ。
- 入力: 上の「判定 C（実行）」の生の結果（`TestResults/s4-3c-4-judge/`）。XML・`step.json`・patch の file・T3 の結果 file を直接読んだ。evidence bundle は下の §0 の取得案内（judge-1）。
- **結論: NO-GO。** P10 の run で、名指しの test が赤にならなかった（AC6 の答え分けが立たない）。他の AC は成り立つ。製品の code の欠陥ではなく、AC6 の test の fixture が足りない。
- patch が言明どおりか（patch の file を読んだ）: P1〜P23 は全て、製品の 1 file に言明の誤りを 1 つだけ入れている。読み方を決めた所:
  - P14 は static の共有に加えて CNG の再利用の flag で handle を作る。flag は、共有した handle が終えた後も次の呼び出しで使えるための付随の変更で、逐次の呼び出しの答えは変えない（誤りは並行の共有だけ）。言明どおりと読む。
  - P10 は、記録の判定が確定した破損の時に、記録を読み直して `bytes` を返す（JSON として読めなければ null）。言明（確定した破損の記録の値を返す）どおり。
- 照合:

| AC | 証拠 | 判定 |
|---|---|---|
| AC1〜AC5、AC7 | 限定 run（patch なし）: §5 の表の 34 method が全て XML に在り、74 case が全て `Passed`（step `passed`・exit 0、自然終了、Skipped 0。native を使う test と `CaseOnlyDuplicateFile_FailsVerifyTree` も Ignore になっていない）。patch の run: P1〜P9、P11、P14〜P23 で名指しの test が赤（failed の case と message は XML で読んだ。compile error 0。P2 の `ChangedByteAfterTheFirstBuffer_FailsVerification` は 2 回目の検証の前の install の段で落ちたが、patch の誤りによる赤で、同じ patch で `File_MatchesManagedAcrossBufferBoundaries` の buffer + 1 と 3 MiB も赤） | 成立 |
| AC6 | 限定 run の AC6 の test は全て `Passed`。P12・P13 は名指しの test が赤（観測の口が 7 回鳴った）。**P10 は名指しの `ReadBudget_EqualsInspectBudgetInEveryRecordState` の 5 case が全て `Passed`**（step `passed`・exit 0。`unity.log` に `OneStarMaker.Runtime.dll` の compile が在り、patch は compile された） | **不成立**（答え分けが立たない） |
| AC8 | T3 の測定 1（指定の revision。置き換えていない）: 275、246、242、241、251 ms。中央値 246 ms ≤ 閾値 407 ms。測定の後の `ContentSha256.Selected` は `Native` | 成立 |
| AC9 | T3 の測定 2: `Inspect()` 784、770、801 ms。中央値 784 ms ≤ 閾値 3,801 ms。3 回とも `Entries.Count` 128、`UsageComplete` 真。`Evict(long.MaxValue)` 1,246〜1,283 ms（観測。合否に使わない） | 成立 |

- **阻害の指摘（B へ戻す。B 適応で直せると読む）:**
  - **J-1 AC6 の test が、確定した破損の記録の値を返す実装（P10）を赤にしない。** 違反根拠: AC6（「予算の記録が無い・壊れた・別の版・正常の 4 つで `Inspect().BudgetBytes` と同じ値を返す」）と I5（確定した破損なら null）の、§2.6 の答え分け（「`ReadBudget` が確定した破損の記録の値を返す」→ AC6）と §5 の P10。flow.md の「名指しの test が赤にならない patch が在る受け入れ条件は、守られていない」。一次証拠: test の `"broken"` の case は記録に `{ broken`（JSON として読めない）を書く。確定した破損の記録のうち、値を持たない物だけを使っているので、「値を返す」誤りは値が無くて null を返し、正しい実装と同じ答えになる。確定した破損のうち値を持つ記録（`ContentCacheDamage.ClassifyRecord` の `version < 1` か、`ContentRetentionRecords.BudgetContentValid` の偽（`bytes <= 0`）。例 `{"version":1,"bytes":0}`、`{"version":0,"bytes":5}`）が fixture に無い。製品の code（`ReadBudget` → `ReadBudgetFile().Value?.bytes`。`ReadControlRecord` は確定した破損の時に値を null にする）はこの記録で null を返すと読める（実行では確かめていない）。直しの方向（B 適応の範囲と読む。受け入れ条件の意味を変えない「壊れた」の fixture の追加）: `ReadBudget_EqualsInspectBudgetInEveryRecordState` に、値を持つ確定した破損の記録の case（上の例。期待値 null）を足し、head で `Passed`、P10 で赤になる事を確かめられる形にする。製品の code が null を返さないと分かったら、それは製品の欠陥として同じ巡で直す。
- 後続スライスの入力: なし（発見 C の 2 件のまま）。
- 差し戻しの後の判定 C の取り直しの見込み（次の判断担当が [限定 run と patch の run の再利用](../../.agents/skills/osm-workflow/references/flow.md#限定-run-と-patch-の-run-の再利用) の点検で決める。ここでは決めない）: 直しが `ContentCacheBudgetTests.cs` の test だけなら、限定 run 1 回、AC6 の行の patch（点検 4。P10・P12・P13）の取り直し、他の patch は点検 1〜3 を見て再利用、T3 は製品の code が変わらなければ入力に届かない。
- evidence bundle: 判定 C の生の結果（限定 run・patch の run 23・T3。206 file と、0 byte の 26 file を載せた file の一覧、base..implementation head の差分）を `evidence stage` で置き、別 process の fetch で読み戻した（judge-1。§0 の取得案内）。差し戻しの後の判定 C が再利用する run の「元の evidence bundle」になる。C' の blind bundle は作っていない（NO-GO なので証拠の監査はこの head で始めない。最終の判定 C の入力から作る）。
- B と発見 C の差し戻しの巡: これを受けた修正は判定 C の NO-GO による差し戻しで、B-1 の 1 巡目に続く 2 巡目に数える（上限 4 巡）。

### 発見 C の修正差分の確認（2026-12-10、差し戻し 2 巡目、head `93898d47`）

- 種別・入力: 発見 C（修正差分の確認。J-1 を受けた差し戻し 2 巡目）。前の implementation head `55d28ce7` から `93898d47` までの修正差分（引き継ぐ commit `7d279ef3`）。evidence bundle・stage は使っていない（judge-1 の patch の file だけを、取り直しの点検のために読んだ）。
- 開始の照合: 渡された SHA と HEAD は一致し、作業ツリーは clean。implementation head `93898d47` は HEAD の祖先で、そこから HEAD までの差分は HANDOFF だけ。PR #259 の状態ブロックの `引き継ぐ commit`（`7d279ef3`）・implementation base / head（`4e2bcfbf` / `93898d47`）も一致した。PR の timeline に、独立レビューの全文の後の新しいレビュー・コメントは無かった。
- 担当: Anthropic の Claude Opus 5.5。新しい session（B・判定 C の実行と判断・前の発見 C の session とは別。subagent は使っていない）。J-1 を挙げたのは判定 C の判断担当で、修正差分の確認は票のとおり発見 C の工程で行った。実装と同じ系列なので、共通の盲点がありうる。
- 読んだ範囲: §0、§2.2 の I5、§2.3 の AC6、§2.5 の A1-4、§5 の AC6 の行と P10・P12・P13、§6 の「差し戻し 2 巡目の修正」、§7 の判定 C。修正差分の全て（`ContentCacheBudgetTests.cs` の +6 行、§5 の AC6 の行）。答え分けの判断のために、`ReadBudget`・`ReadRetentionUnsafe`・`ReadControlRecord`・`ContentCacheDamage.ClassifyRecord`・`ContentRetentionRecords.BudgetContentValid`・`ContentDeliveryFiles.ReadJson` の予算の記録の欄の検査と、judge-1 の `P10.patch` を読んだ。
- 実行した確認（Unity は流していない）: `pwsh tools/contract-audit.ps1` は違反なし。
- J-1: **閉じた（読みで確かめた。P10 の run は判定 C が取る）。**
  - 足した 2 case は、どちらも `ReadJson` の欄の検査（`version` と `bytes` が在る）を通って値に読める確定した破損の記録である。`{"version":1,"bytes":0}` は `BudgetContentValid` の偽（`bytes > 0` でない）、`{"version":0,"bytes":5}` は `ClassifyRecord` の版 1 未満で、どちらも `Confirmed`。`ReadControlRecord` は `Valid` でない時に値を null にするので、head の `ReadBudget` と `Inspect().BudgetBytes` はどちらも null（期待値と一致。§6 の T1 で 7 case が `Passed`）。
  - P10（judge-1 の `P10.patch`）は判定が `Confirmed` の時に記録を読み直して `bytes` を返すので、2 case で 0 と 5 を返し、`Is.EqualTo(null)` が落ちる。読み直しの `ReadJson` は欄が揃っているので投げず、patch の catch の null に逃げない。
- AC6 の意味を変えていない事: 足したのは「壊れた」（確定した破損）の fixture 2 つで、期待値は I5 のとおり null、`Inspect().BudgetBytes` との一致の assert もそのまま。既存の 5 case（JSON として読めない `broken` を含む）は残っている。test の名前と他の AC6 の test は変わらない。
- 新しい阻害の指摘: なし。
- 後続スライスの入力: 前回の 2 件のまま（足す物なし）。
- 判定 C の取り直しの点検（[限定 run と patch の run の再利用](../../.agents/skills/osm-workflow/references/flow.md#限定-run-と-patch-の-run-の再利用) の 4 点。機械で決まる所を確かめた。表の確定と記録は判定 C の判断担当）:
  - `D` = `git diff --name-only f0dbb341 HEAD -- . ':!docs'`（judge-1 の全 run を取った head から）は `unity/Assets/OneStarMaker/Tests/BuildContent/Distribution/ContentCacheBudgetTests.cs` の 1 file だけ（numstat 6 / 0）。製品の file は無い（手順 4 は「test の側の file だけ」の場合）。
  - 点検 1: P1〜P23 の patch が触る file はどれも `D` に無い。23 の patch は全て HEAD で `git apply --check` が通る（同じ bytes のまま流せる）。
  - 点検 2: `D` の file が定義する名指しの test は P10（`ReadBudget_EqualsInspectBudgetInEveryRecordState`）と P12（`ReadBudget_DoesNotWalkInstalled`）。削除 0 で、追加の行は全て P10 の test の method（属性と switch）の中なので、変わったのは P10 の名指しの test だけ。
  - 点検 3: `D` の file が宣言する型は test class の `ContentCacheBudgetTests` だけで、他の test の基底・SetUp・共有の helper ではない。runner とその入力、`Packages/`、`ProjectSettings/` は `D` に無い。
  - 点検 4: J-1 は AC6 を違反根拠に挙げるので、AC6 の行の patch（P10・P12・P13）は取り直す。
  - したがって取り直すのは、限定 run（§5 の表の全 test、patch なし）1 run と、P10・P12・P13 の patch の run。他の 20 の patch（P1〜P9、P11、P14〜P23）は点検 1〜4 を満たし、`D` が test の側だけなので再利用（元の head `f0dbb341`、judge-1）。T3 は、製品の code も T3 の C#・手順も変わっていないので入力に届かず、再利用（judge-1）。
- 結論: 差し戻しの修正は収束した。発見 C に未解決の阻害の指摘は無い。独立レビューは阻害の指摘を出していない（§8）ので、判定 C の取り直しへ進む。

### 判定 C（実行）（取り直し）（2026-12-10）

- 担当: Anthropic の Claude Opus 5.5。新しい session（Phase A・B・動作確認・発見 C・判定 C の実行と判断・修正差分の確認の session とは別。subagent は使っていない）。合否・GO / NO-GO は書かない（判断担当）。
- 開始の照合: 渡された SHA `299fc88a` と HEAD は一致し、作業ツリーは clean。implementation head `93898d47` は HEAD の祖先で、そこから HEAD までの差分は HANDOFF だけ。PR #259 の head（`299fc88a`）と状態ブロックの `引き継ぐ commit`・implementation base / head（`4e2bcfbf` / `93898d47`）も一致した。PR の timeline の最後は独立レビューの全文のコメントで、その後のレビュー・コメントは無かった。開始の時に Unity.exe は動いていなかった。
- 対象: 4 run を HEAD `299fc88a8b5faf2054f80e6f8a355e827c63613a`（製品と test の code は implementation head `93898d47` と同じ）の main checkout で、1 本ずつ順に取った。Unity 6000.6.9f1。batch の run は `tools/Harness/watch-unity-run.ps1` 越し（sandbox 外）。T3 と他の 20 の patch の run は流していない（票のとおり）。
- 生の結果の置き場: この PC の `TestResults/s4-3c-4-judge-2/`（git の外。push しない）。`COMMANDS.md`（使ったコマンド）、`commands.log`（run ごとの filter・head・当てた patch・見張りの終了コード・外した後の clean）、`runs.ps1`（judge-1 の `runs.ps1` の写しで、変えたのは出力先と先頭の comment だけ。filter の文字列は judge-1 と同じ）、`patches/P10.patch`・`P12.patch`・`P13.patch`（judge-1 の同じ bytes。`cmp` で確かめた）、`runs/<name>/`（`watch-summary.json`・`launcher.json`・runner の標準出力と標準エラー・`<guid>/results.xml`・`unity.log`・`step.json`）。
- patch: 3 つとも HEAD で `git apply --check` が通り、同じ bytes のまま当てた。P10・P12 は `ContentCacheStore.Retention.cs`、P13 は `ContentRetentionHost.cs` の 1 file だけを変え、run の後に `git apply -R` で外して `git status --short` が空に戻った（commit していない）。

| run | filter（名指しの test。`D.` = `OneStarMaker.Tests.BuildContent.Distribution.`） | step の status / exit | total / passed / failed / skipped / inconclusive | Unity の終了 | 名指しの test の結果 |
|---|---|---|---|---|---|
| 限定 run（patch なし） | §5 の表の AC1〜AC7 の test 全て（34 method。judge-1 の限定 run と同じ filter） | passed / 0 | 76 / 76 / 0 / 0 / 0 | 自然終了（Unity の終了コード 0） | 表の test 34 method が全て XML に在り、全 case が `Passed`（`ReadBudget_EqualsInspectBudgetInEveryRecordState` は 7 case。judge-1 の 74 case との差はこの 2 case） |
| P10 | `D.ContentCacheBudgetTests.ReadBudget_EqualsInspectBudgetInEveryRecordState` | failed / 1 | 7 / 5 / 2 / 0 / 0 | 自然終了（Unity の終了コード 2） | `("brokenZeroBytes",null)` が Failed（`Expected: null But was: 0`）、`("brokenVersionZero",null)` が Failed（`Expected: null But was: 5`）。他の 5 case は `Passed` |
| P12 | `D.ContentCacheBudgetTests.ReadBudget_DoesNotWalkInstalled` | failed / 1 | 1 / 0 / 1 / 0 / 0 | 同上 | Failed（`Expected: 0 But was: 7`） |
| P13 | `SampleGame.Tests.Editor.Build.ContentRetentionHostTests.RecordedBudget_ReadsWithoutWalking` | failed / 1 | 1 / 0 / 1 / 0 / 0 | 同上 | Failed（`Expected: 0 But was: 7`） |

- 4 run とも、見張りの終了コードは 0（`runner-exited`）、`forcedStop` は偽（終了 stall は起きず、止めた run は無い）、`xmlComplete` は真、`stall-note.json` なし、step の `compileErrors` は空、`unityAtStart` は空。patch の run の `unity.log` には、patch を当てた file の assembly の compile（P10・P12 は `OneStarMaker.Runtime.dll`、P13 は `SampleGame.DependOnAll.Editor.dll` の `Csc`）が在る。filter の形は `<class>\.(<method>|…)(\(|$)` で、実際の文字列は `commands.log` の `COMMAND` 行。所要は限定 run が約 3 分、patch の run が各約 1 分。step が `failed` の run の `failure` は、P10 が 3 行、P12・P13 が 4 行で、judge-1 の同じ run の形と同じ（`step.json` の中の文字列は文字化けして保存されている。judge-1 も同じ）。
- 実行していない物: T3、P1〜P9・P11・P14〜P23 の patch の run（票のとおり judge-1 を再利用の候補にした。可否は判断担当）、全回帰（全回帰ゲート）。取り直し・追加の run は無い。

### 判定 C（取り直し）（2026-12-10、GO）

- 担当: Anthropic の Claude Opus 5.5。新しい session（Phase A・B・動作確認・発見 C・判定 C の実行と判断・修正差分の確認・取り直しの実行の session とは別。subagent は使っていない）。実装と同じ系列なので、共通の盲点がありうる。Unity は流していない。
- 開始の照合: 渡された SHA `abb240c9` と HEAD は一致し、作業ツリーは clean。implementation head `93898d47` は HEAD の祖先で、そこから HEAD までの差分は HANDOFF だけ。PR #259 の状態ブロックの `引き継ぐ commit`（`abb240c9`）・implementation base / head（`4e2bcfbf` / `93898d47`）も一致した。PR の timeline の最後は独立レビューの全文のコメントで、その後のレビュー・コメントは無かった。
- 入力: judge-2 の生の結果（`TestResults/s4-3c-4-judge-2/`）の XML・`step.json`・見張りの summary・`commands.log`・patch の file を直接読んだ。再利用した run は judge-1 の生の結果（`TestResults/s4-3c-4-judge/`）の XML・見張りの summary・`commands.log`・`t3/t3-result.txt` を読み直した。
- 新しい head: `93898d47`。judge-1 の 24 run は全て `f0dbb341`、judge-2 の 4 run は全て `299fc88a`（`commands.log` の `START` 行）で取った。どちらも製品と test の code は、その時の implementation head と同じ。
- **結論: GO。** AC1〜AC9 が全て成り立ち、P1〜P23 の全ての patch で名指しの test が赤になる。凍結した操作・実行時の条件（T3）の証拠が揃っている。判定 C の側に未解決の阻害の指摘は無い。

**再利用の点検**（[限定 run と patch の run の再利用](../../.agents/skills/osm-workflow/references/flow.md#限定-run-と-patch-の-run-の再利用)）:

- `D` = `git diff --name-only f0dbb341 93898d47 -- . ':!docs'` = `unity/Assets/OneStarMaker/Tests/BuildContent/Distribution/ContentCacheBudgetTests.cs` の 1 file（numstat 6 / 0）。製品の file は無いので、手順 4 は「`D` が test の側の file だけ」の場合に当たる。
- 手順 2: `D` が空でないので、限定 run を新しい head で取り直した（judge-2 の baseline）。
- 点検 1: 23 の patch が触る file（`git apply --numstat`）はどれも `D` に無い。23 とも `93898d47` の tree で `git apply --check` が通る（この session で確かめた）。judge-2 の P10・P12・P13 の patch は judge-1 と同じ bytes（`cmp` で確かめた）。
- 点検 2: `D` の file の差分は削除 0 で、追加の 6 行は全て `ReadBudget_EqualsInspectBudgetInEveryRecordState`（P10 の名指し）の属性と switch の中にある。同じ file の `ReadBudget_DoesNotWalkInstalled`（P12 の名指し）は変わっていない。
- 点検 3: `D` の file が宣言する型は test class `ContentCacheBudgetTests` だけで、他の名指しの test の基底・SetUp・共有の helper・data ではない。runner とその入力、`Packages/`、`ProjectSettings/` は `D` に無い。
- 点検 4: 修正の元になった阻害の指摘 J-1 の違反根拠は AC6 なので、AC6 の行の patch（P10・P12・P13）は取り直す。

| patch | 受け入れ条件 | 名指しの test（`D.` = `OneStarMaker.Tests.BuildContent.Distribution.`） | run を取った head | 扱い | 理由 |
|---|---|---|---|---|---|
| P1 | AC3 | `D.ContentSha256Tests.NativeFailure_ThrowsInsteadOfReturning` | `f0dbb341` | 再利用 | 点検 1〜4 を満たす。`D` は test の側の file だけ |
| P2 | AC1・AC2 | `D.ContentSha256Tests.File_MatchesManagedAcrossBufferBoundaries`、`D.ContentSha256Tests.ChangedByteAfterTheFirstBuffer_FailsVerification` | `f0dbb341` | 再利用 | 同上 |
| P3 | AC1 | `D.ContentSha256Tests.Bytes_MatchManagedForKnownInputs` | `f0dbb341` | 再利用 | 同上 |
| P4 | AC3 | `D.ContentSha256Tests.NativeFailure_ThrowsInsteadOfReturning` | `f0dbb341` | 再利用 | 同上 |
| P5 | AC3 | `D.ContentCacheRepairTests.HashFailure_IsUndeterminedAndNotQuarantined` | `f0dbb341` | 再利用 | 同上 |
| P6 | AC1・AC3 | `D.ContentOriginGuardTests.MultiChunkDelivery_IsAcceptedAsMatched` | `f0dbb341` | 再利用 | 同上 |
| P7 | AC4 | `D.ContentCachePlaceTests.ReparseInsideContent_FailsVerifyTree` | `f0dbb341` | 再利用 | 同上 |
| P8 | AC4 | `D.ContentCachePlaceTests.JunctionInsideTheCache_IsNotCounted` | `f0dbb341` | 再利用 | 同上 |
| P9 | AC5 | `D.ContentCacheSweepTests.OtherEntryUnlistable_UsageUnknownBlocksOnlyNewReservations` | `f0dbb341` | 再利用 | 同上 |
| P10 | AC6 | `D.ContentCacheBudgetTests.ReadBudget_EqualsInspectBudgetInEveryRecordState` | `299fc88a` | 取り直し | 点検 2（名指しの test が `D` で変わった）と点検 4（AC6）。同じ bytes の patch が当たった |
| P11 | AC7 | `D.ContentSourceAdvisorTests.Inspect_HashesEachRevisionOnce` | `f0dbb341` | 再利用 | 点検 1〜4 を満たす。`D` は test の側の file だけ |
| P12 | AC6 | `D.ContentCacheBudgetTests.ReadBudget_DoesNotWalkInstalled` | `299fc88a` | 取り直し | 点検 4（AC6）。同じ bytes の patch が当たった |
| P13 | AC6 | `SampleGame.Tests.Editor.Build.ContentRetentionHostTests.RecordedBudget_ReadsWithoutWalking` | `299fc88a` | 取り直し | 同上 |
| P14 | AC1 | `D.ContentSha256Tests.ConcurrentHashes_MatchManaged` | `f0dbb341` | 再利用 | 点検 1〜4 を満たす。`D` は test の側の file だけ |
| P15 | AC4 | `D.ContentCachePlaceTests.CaseOnlyDifferentDirectories_Verify` | `f0dbb341` | 再利用 | 同上 |
| P16 | AC4 | `D.ContentCachePlaceTests.JunctionInsideTheCache_IsNotCounted` | `f0dbb341` | 再利用 | 同上 |
| P17 | AC3 | `D.ContentSha256Tests.GuardHashFailure_ClosesStreamAndSourceOnce`（`create`） | `f0dbb341` | 再利用 | 同上 |
| P18 | AC3 | `D.ContentSha256Tests.GuardHashFailure_ClosesStreamAndSourceOnce`（`finish`） | `f0dbb341` | 再利用 | 同上 |
| P19 | AC1 | `D.ContentSha256Tests.WindowsEditor_SelectsNative` | `f0dbb341` | 再利用 | 同上 |
| P20 | AC3 | `D.ContentSha256Tests.Guard_UsesTheNativeIncrementalHash` | `f0dbb341` | 再利用 | 同上 |
| P21 | AC3 | `D.ContentAcquisitionTests.PreReadHashFailure_EndsAsArrivalFailure` | `f0dbb341` | 再利用 | 同上 |
| P22 | AC2 | `D.ContentSha256Tests.DeclaredSizeDiffers_FailsVerification` | `f0dbb341` | 再利用 | 同上 |
| P23 | AC4 | `D.ContentCachePlaceTests.CaseOnlyDuplicateFile_FailsVerifyTree` | `f0dbb341` | 再利用 | 同上 |

- **T3 の再利用（judge-1 の `t3/`、`f0dbb341`）。** T3 の入力は、Runtime の製品の code（`InstalledRevisionVerifier`、`ContentSha256`、`ContentCacheStore` ほか）、送った C#（`t3/t3.cs`・`t3-sent.cs`）、disk の上の測定 1 の revision、測定 2 が作る一時の cache、この PC と Editor の版である。`D` の file は test assembly の test class で、T3 の C# は test assembly の型を使わないので、変更は T3 の入力に届かない。
- 再利用した run は judge-1 の evidence bundle のまま参照し、judge-2 の bundle へ写していない（表と `D` は judge-2 の bundle の meta と C' の blind bundle に事実の記録として入れた）。

**照合:**

| AC | 証拠 | 判定 |
|---|---|---|
| AC1〜AC5、AC7 | 限定 run（judge-2、patch なし）: §5 の表の 34 method が全て XML に在り、76 case が全て `Passed`（step `passed`・exit 0、runner・launcher の終了コード 0、見張りは `runner-exited`、`forcedStop` 偽、Skipped 0・Inconclusive 0。native を使う test と `CaseOnlyDuplicateFile_FailsVerifyTree` も Ignore になっていない）。patch の run（judge-1、再利用）: P1〜P9、P11、P14〜P23 の 20 run で名指しの test が `Failed`（全 run で `runner-exited`、`forcedStop` 偽、compile error 0。P17 は `("create")`、P18 は `("finish")` の case が赤） | 成立 |
| AC6 | 限定 run（judge-2）: AC6 の test は全て `Passed`（`ReadBudget_EqualsInspectBudgetInEveryRecordState` は 7 case）。P10（judge-2）: `("brokenZeroBytes",null)` が `Expected: null But was: 0`、`("brokenVersionZero",null)` が `Expected: null But was: 5` で Failed。P12（judge-2）: `ReadBudget_DoesNotWalkInstalled` が `Expected: 0 But was: 7` で Failed。P13（judge-2）: `RecordedBudget_ReadsWithoutWalking` が `Expected: 0 But was: 7` で Failed。3 run とも compile error 0 で、patch を当てた file の assembly の `Csc` が `unity.log` に在る。step の `failure` の追加の 1 行（P12・P13）は `UnityTestResult.psm1` の「成功したテストがありません」（passed 0）で、異常の印ではない | 成立 |
| AC8 | T3 の測定 1（judge-1、再利用。指定の revision、置き換えていない）: 275、246、242、241、251 ms。中央値 246 ms ≤ 閾値 407 ms。測定の後の `ContentSha256.Selected` は `Native` | 成立 |
| AC9 | T3 の測定 2（judge-1、再利用）: `Inspect()` 784、770、801 ms。中央値 784 ms ≤ 閾値 3,801 ms。3 回とも `Entries.Count` 128、`UsageComplete` 真、`CorruptPaths` 0 件。`Evict(long.MaxValue)` 1,246〜1,283 ms（観測。合否に使わない） | 成立 |

- 既知の失敗の受容: なし（受容した失敗は無い）。
- 阻害の指摘: なし。J-1 は閉じた（P10 の名指しの test が、値を持つ確定した破損の記録の 2 case で赤になった）。
- 後続スライスの入力: なし（発見 C の 2 件のまま）。
- evidence bundle: judge-2 の生の結果（45 file。0 byte の 5 file は file の一覧にだけ載る）と meta（base..implementation head の差分、`D`、再利用の表）を `evidence stage` で置き、別 process の fetch で 45 file の SHA-256 が送信元と一致する事を確かめた（judge-2。§0 の取得案内）。再利用した run は judge-1 の bundle のまま。
- C' の blind bundle: 証拠の監査の 1 巡目の入力（256 file）を作り、`evidence stage` で置き、別 process の fetch で 256 file の SHA-256 が送信元と一致する事を確かめた（§0 の取得案内）。中身は、規則の写し、凍結版 `ca70dac7` の本書、head の §5 の表と §6 の実装結果・動作確認、base..head と独立レビューの head `fac5107e`..head の差分（`docs/handoff/` を除く）、再利用の表と `D`、judge-1・judge-2 の実行担当の生の記録の全 file。発見 C・判定 C の所見と結論、§7・§8 は入れていない。§5 の写しからは所見を引く 3 つの句を除き、除いた事を bundle の `derived-files.md` に書いた。
- B と発見 C の差し戻しの巡: 2 巡（上限 4 巡）で収束した。

### 全回帰ゲート（2026-12-10）

- 状態: 通過（93898d47）
- 担当: Anthropic の Claude Opus 5.5。新しい session（実装の session ではない。subagent は使っていない）。
- 流した head: 引き継ぐ commit `b9e656a5` の checkout。implementation head `93898d47` からの差分は `docs/handoff/CONTENT_CACHE_VERIFY_COST.md` だけである事を `git diff --name-only` で確かめた。作業ツリーは clean。開始の時に Unity は動いていなかった。
- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -OutputRoot D:\repositories\unity\SampleGameForOneStarMakerFramework\TestResults\s4-3c-4-gate`（`-Filter` なし、`-WithGraphics` なし）。1 回だけ流した。
- 見張り: 終了コード 0（`runner-exited`）、`xmlComplete` 真、`forcedStop` 偽（終了 stall は起きず、止めていない。`stall-note.json` なし）、compile error 0。
- step（invocation `eddc92a4-c14b-4a24-ac85-2a884042fe0a`）: `status=failed`・`exitCode=1`、`filter` 空、`withGraphics` 偽、Unity 6000.6.9f1、`process.exitCode` 2。`failure` は「Inconclusive のテストがあります」と「Unity process が正常終了しませんでした: 2」の 2 行。
- XML: total 3944 / passed 3868 / failed 0 / skipped 51 / inconclusive 25、root の result は `Passed`。
  - Inconclusive 25 件は全て `SampleGame.Tests.Rendering.Vfx` で、理由は全て「この環境では VFX Graph を有効化しない: No graphics device (GraphicsDeviceType.Null)」。§5 の実行条件（描画を要する test の Inconclusive を許す）に当たる。
  - Skipped 51 件は、理由の無い 49 件と、`OverlayFromLocalEditsR8Tests` の `[Explicit]` の 2 件（空 filter なので走っていない。T1 の注記のとおり）。
- 読み（担当の決定）: `failure` の 2 行目は 1 行目と同じ原因で、描画を要する test の Inconclusive だけが step を `failed` にしたと読む。根拠: (1) `unity.log` は「Test run completed. Exiting with code 2 (Failed). One or more tests failed.」を出し、`OnError`・`RunError` の記録は無い。(2) この project の test-framework（`Library/PackageCache/com.unity.test-framework@01a8b42f9cf6`）の `CommandLineTest/RunStateCallbacks.cs` の `TestFinished` は、suite でない test の `Failed` **または `Inconclusive`** で状態を `OneOrMoreTestsExecutedWithOneOrMoreFailed` にし、`Executer.cs` はその状態を `ReturnCodes.Failed = 2` に写す（`RunError` は 3）。XML の failed は 0 なので、終了コード 2 を立てたのは Inconclusive の 25 件である。(3) Unity は自然終了した（見張りは止めていない）。flow.md が Inconclusive と一緒に免除しないとする「Unity の process の異常終了」（強制終了・crash・`RunError`）には当たらない。この読みは §5 の条件を広げない。Inconclusive の無い run で終了コード 2 が出れば、それは test の失敗であり、通過にはならない。
  - 観測: `tools/Harness/README.md` の「読み違えやすい結果」は、同じ結果の集合で終了コードの 0 と 2 の両方を観測したと書き、原因を調べていない。上の source からは、自然終了した Inconclusive ありの run は 2 になる。前の S4-3c-3 のゲートの run は `Terminate` で止めた run で、`failure` は Inconclusive の 1 行だけだった（README の停止規則の「Terminate で止めた process は終了コードが 0 になりうる」）。README の観測を直すかは、このスライスの範囲の外とする（直すなら文書だけの変更）。
- 受容した失敗: なし（test の failed は 0）。結んだ既知の課題: なし。
- 所要: 見張りの全体 約 45 分 30 秒（12:31:35〜13:17:07 JST）。step の `durationMs` 2724549、XML の duration 2686 秒。
- 停止の記録: なし（止めていない）。
- 証拠の置き場: この PC の `TestResults/s4-3c-4-gate/`（`results.xml`・`unity.log`・`step.json`・`watch-summary.json`・`launcher.json`・runner の標準出力。git の外。判定 C と C' の bundle には入れていない）。

## 8. Phase C'

- 状態（工程ごと）: 独立レビュー 完了（head `fac5107e`）、証拠の監査 完了（PASS、head `93898d47`）

### 独立レビュー（2026-12-10、head `fac5107e`）

- 担当: OpenAI の Codex CLI（`gpt-5.6-luna`、effort medium、`--sandbox read-only`）。新しい session。Phase A〜C に関与していない系列。静的レビュー（test・Unity は実行していない）。
- blind の充足: 入力は worktree の外の packet だけ。凍結版の HANDOFF（`ca70dac7` の blob）、Phase B の結果（head の §6 だけ）、base `4e2bcfbf`..`fac5107e` の完全な差分（HANDOFF を除く）、head の関係する code（`git archive`）、T1 の結果（XML・`step.json`・見張りの summary・`stall-note.json`）、規則（`AGENTS.md`、`phase-c-prime.md`、`flow.md`、blocker の基準）。発見 C の所見・PR は渡していない（発見 C の記録 commit `cfe554d1` の前に起動し、所見は互いに記録の後まで隔離した）。全文は PR #259 のコメント。
- 結論: 阻害の指摘なし。
- 指摘: IR-01（should-fix）T1 の filter が `OverlayFromLocalEditsR8Tests` を名指して `[Explicit]` の test が走り、T1 の step は `failed`。Distribution の失敗ではない。→ 既に §0 の停止規則（判定 C・全回帰で名指さない）が扱っている。追加の対応は要らない。
- 残存リスク・見られなかった範囲（レビューの記述）: T3・patch の run・全回帰・Player は未実施。AC8・AC9 の成立は静的には確かめられない。Player の `bcrypt.dll` の経路は計画どおり未検証。
- 発見 C との突き合わせ（両方の記録の後、進行役）: 発見 C の B-1（大小文字を区別する directory の上で、列挙の重複が集合に潰れる）を独立レビューは挙げていない。独立レビューの IR-01 は発見 C の §7 にも T1 の読みとして在る。差し戻しの修正差分は B-1 を挙げた発見 C が確かめる。独立レビューは阻害の指摘を出していないので、修正差分の再レビューは行わない（修正差分と取り直した証拠は証拠の監査が見る）。

### 証拠の監査（2026-12-10、1 巡目、head `93898d47`）

- 担当: OpenAI の Codex CLI（`gpt-5.6-luna`、effort medium、`--sandbox read-only`）。新しい session。実装・判定に関わっていない系列。Unity・test は再実行していない。
- blind の充足: 入力は worktree の外の packet だけ。判定 C の判断担当が stage した blind bundle（`content-cache-verify-cost-cprime-audit-1`、256 file）を進行役が fetch し、書き換えずに `bundle/` に置いた（fetch は passed、期待の packageSha256 と一致）。code は head `93898d47` の `git archive`。HANDOFF・PR・発見 C・判定 C・独立レビューの所見は渡していない。進行役が fetch の後に、bundle の Phase B の写しと再利用の表に所見の混入が無い事を確かめた（再利用の表の点検 4 の「修正の元の指摘の違反根拠は AC6」は、flow.md が監査の入力に定める事実の記録）。全文は PR #259 のコメント。
- 結論: PASS。阻害の指摘なし。
- 確かめた事（監査の記述）: base / head、限定 run（judge-1 で 74/74、judge-2 で 76/76）、P1〜P23 の全てで名指しの test が赤（P10・P12・P13 は head の変更の後に取り直し）、再利用の表（`D` は test の 1 file で製品の code を含まず、T3 と 20 の patch の再利用の理由が成り立つ）、T3（測定 1 の中央値 246 ms ≤ 407 ms、測定 2 の中央値 784 ms ≤ 3,801 ms、`Entries.Count` 128、`UsageComplete` 真、`DONE`）、限定 run に描画を要する test の Inconclusive が無い事。
- 後続の入力（監査の記述。どれも計画の §1・§2.4 に既に在る）: 実の Play の経路の全 hash の回数・bytes と lock の区間は未測定、Player（IL2CPP）の native の hash は対象外、全回帰ゲートは未実施（後の工程）。
- 見られなかった範囲: PR・HANDOFF・packet の外、全回帰ゲート、Player、実の Play の性能、Unity・test の再実行。
- 同じ系列の盲点: 独立レビューと同じ系列（OpenAI）で、実装・判定（Anthropic）とは別。

### 判定 C と証拠の監査の所見の突き合わせ（2026-12-10、進行役）

- 判定 C（取り直し）の結論 GO と、証拠の監査の PASS は一致する。判定 C の側の未解決の阻害は無く、証拠の監査も阻害の指摘を出していない。
- 判定 C の J-1（AC6 の fixture が P10 を赤にしない。差し戻し 2 巡目で直した）は、証拠の監査が judge-2 の P10 の赤（足した 2 case）と再利用の表で独立に確かめた。
- 証拠の監査の後続の入力 3 件は、計画の §1「測っていない事」と §2.4、§5 の工程に既に在り、新しい入力ではない。発見 C の後続の入力（大小文字を区別する directory で disk の名前だけが違う entry が判定できないのまま残る）は、証拠の監査の範囲の外で、Phase D の harvest で上位の program へ移す。
- 食い違い: なし。全回帰ゲートへ進む。

## 9. Phase D

リポジトリルートの `.agents/skills/osm-workflow/references/review-evidence.md` の「Phase D の保存・引渡し確認」に従う。以下は公開可能な要約だけを記録し、内部台帳や機微なpathをこのtracked文書へ転記しない。実際の取得案内は次の担当が利用できる既存の引渡し先に残す。

- 担当: Anthropic の Claude Opus 5.5。進行役が起こした新しい session（subagent は使っていない）。開始時に、渡された引き継ぐ commit `ea19638a` と HEAD の一致、作業ツリーが clean、implementation head 欄の `93898d47` が HEAD の祖先で `93898d47..ea19638a` が本書だけである事を確かめた。PR #259 の head も `ea19638a` で、timeline の最後は D-4 の owner の答えのコメント（その後のレビュー・コメントは無い）。
- C / C' の突き合わせ: 済み（§8 の「所見の突き合わせ」、2026-12-10、進行役）。判定 C（取り直し）の GO と証拠の監査 1 巡目の PASS は一致し、食い違いは無い。J-1 は証拠の監査が judge-2 の P10 の赤と再利用の表で独立に確かめた。証拠の監査の後続の入力 3 件は計画の §1・§2.4 に既に在った。発見 C の後続の入力（大小文字を区別する directory）は下の harvest で上位の program へ移した。
- 外部実装レビュー: PR #259 の 2026-12-10T03:29 のコメント（対象 `3bb32e86`、implementation head `93898d47`）。結論は「新しい阻害なし。判定 C の GO を支持」。非阻害の 2 点のうち、大小文字を区別する directory の後続の入力は下の harvest で移した。PR の概要（「P1〜P22」ほか）の同期は進行役が行う（下の未完了事項）。
- 全回帰ゲートの読み: `93898d47` で通過（§7 の「全回帰ゲート」。step `failed`・exit 1、XML total 3944・failed 0・inconclusive 25・root `Passed`）。step の `failure` の 2 行（Inconclusive、Unity の終了コード 2）は、§5 の実行条件が許す描画を要する test（VFX）の Inconclusive だけが原因と、ゲートの担当が test-framework の source と `unity.log` で読んだ。Unity は自然終了で、止めていない。この読みは §5 の条件を広げない。終了コード 2 の観測は上位の program の「S4-3c-4 から移送した入力」へ移した（`tools/Harness/README.md` は runner の入力なので、この Phase D では直さない）。
  - ゲートの後の差分: `93898d47` からこの記録の commit までは本書と `docs/` の文書と `unity/Assets/Docs/` の文書（13 章）だけで、全 EditMode の実行の入力に届かない（flow.md「通過の後に head が変わった時」）。次の削除の commit は本書を削除するだけである。ゲートは流し直さない。
- マージ判断: owner がマージを指示済み（2026-12-10、会話で。進行役が受けた。task 終了の Decision は `chat:20261210T0337Z:content-cache-verify-cost:completed`）。マージは進行役が行う。
- D-4: owner の答え（2026-12-10）は「使うたびの全 hash のまま。待ちが実際に困る所まで来たら改めて検討する」。§2.7 と「未決事項」を閉じ、CONTENT_CACHE_STRATEGY.md §10 に記録した（§6.1 に指紋の行は足さない）。
- 必要なEvidenceの保存・取得・必須内容の閲覧確認: 確認済み（2026-12-10、Phase D の担当）。どれも task `content-cache-verify-cost`、ローカル固定（未昇格）。Phase D の担当が受け取り側として、取得案内の reference と期待 packageSha256 で別 process の fetch を行い（status passed）、各 bundle の file の一覧（bytes と SHA-256）の 0 byte でない全 file の hash が一致する事を確かめた。Unity の再テストはしていない。
  - 判定の入力: judge-1（206 file。限定 run・patch の run 23・T3。0 byte の 26 file は一覧にだけ載る）と judge-2（45 file。取り直しの限定 run・P10・P12・P13、再利用の表と `D`）。
  - 証拠の監査の入力: C' の blind bundle（256 file）。進行役が fetch して監査の担当へ渡したもの（§8）と同じ bundle。
  - 全回帰ゲートと Phase B 側の生の記録: 未保存だったので、この Phase D で 1 つの bundle（29 file）として `evidence stage` で置き、別 process の fetch で 0 byte でない 27 file の hash の一致と、ゲートの XML の root（total 3944、failed 0、inconclusive 25、`Passed`）を確かめた。中身はゲートの XML・`step.json`・log・見張りの summary、B と差し戻し 2 巡の T1 の run 3 つ（B の T1 は終了 stall で止めた run で `stall-note.json` を含む）、動作確認の送った C# と結果、各 directory の説明と file の一覧。判定 C・C' の入力ではない。
  - 最終のレビュー所見: 発見 C 3 回、独立レビュー、判定 C 2 回（NO-GO と取り直しの GO）、証拠の監査、外部実装レビュー、所見の突き合わせの全文は、git 履歴（本書の §6〜§8）と PR #259 のコメント。blind の入力と所見は別の bundle で分けたまま。
  - 昇格しない理由: 読み手は同じ PC・同じ Windows ユーザーの session と owner で、Cloud・別 host の読み手も owner の昇格の指示も無い。保持は Storage の条件（task の終了 + 30 日）。
  - Evidence の日次清掃 job: 非仮想化の pwsh で `pwsh tools/artifacts.ps1 evidence schedule status --profile osm --config <v2-config>` を流し、`failed`・`scheduler-identity-mismatch` だった。この確認では直さない（下の未完了事項）。task の状態は `active/end-not-recorded`（version 1、配送待ち 0）。
- 取得案内の引渡し確認（削除予定worktreeだけに残さない）: 確認済み。取得案内 4 つ（judge-1、judge-2、C' の 1 巡目、全回帰ゲートと Phase B 側）が、main checkout の git 管理外の取得案内の置き場（この slice の branch の worktree ではなく、worktree の削除で消えない）に在る。どれも reference・期待 packageSha256・base / head・用途・task・保持条件・locality `local`・取得の手順・読み戻しの結果を持つ。C' の案内は発見 C・判定 C の結論と所見を含まない。reference と hash の実値は案内だけに在り、本書と PR には書いていない。
- harvest: 済み（2026-12-10、この commit）。13 章の契約は Phase B が実装と一緒に書いたので、足したのは測った設定・保証しない事の 1 項・pointer だけ。契約を緩める読みは足していない。
  - 13 章「DIST transport と disk cache の境界」: 検証の SHA-256 の段落の後に「測った設定」（offline の EditMode の fixture の作り方、誤った実装 23 件がどれも名指しの test で落ちた事、warm の待ちの前後と実測の節への pointer、hash の回数・位置・lock を変えていない事、測っていないもの）。「まだ保証しないこと」に、大小文字を区別する directory の上の cache の扱いを決めていない事（disk の名前だけが違う entry が判定できないのまま残る。発見 C の後続の入力）を 1 項足した。
  - `CONTENT_DIRECTORY_BUILD_FACTS.md`: 節「検証と集計の費用（Editor、6000.6.9f1）」。§1 の実測 1〜5（1H の内訳、hash の実装、木の走査、列挙の値の時点、cold の 1 回の観測）と判定 C の T3 の値（動作確認の run も同じ形）、測っていないもの。revision の識別子・digest と checkout の path は書いていない。
  - CONTENT_CACHE_STRATEGY: §0 の status に完了と D-4 の答え、§6.1 の 3 行目を完了にして結論・契約・実測・後続への pointer を足し、§10 の「後で owner に返す判断」に D-4 の答えと改めて検討する時の入力の置き場、§12 の未確認の 2 項（1H の内訳、実 project の規模）に S4-3c-4 の答えと残り。§6.1 の 3 行が全て済んだので、引継ぎ票をこの文書の終了（harvest と削除）の担当に書き換えた（残る 2 行は上位の program の S4-4b-10・S5 の行が持つ）。
  - program: §5.3 に「検証と集計の費用」、§8 に「S4-3c-4 から移送した入力」（閉じた入力、今回の GO の範囲、S4-5 の Player の native の hash、全回帰ゲートの終了コード 2 の観測と Harness README の直し方、U11 の (bf)〜(bk)、未確認のまま残した事項）。「S4-3c-3 から移送した入力」の S4-3c-4 の項に、S4-3c-4 が閉じた事を書いた。U11 に (bf)（記録から bytes を足す）・(bg)（3H を 1H に寄せる）・(bh)（receipt の識別子）・(bi)（Editor の側の hash）・(bj)（大小文字を区別する directory）・(bk)（指紋を改めて検討する時の入力）を足した。§8 の表には S4-3c-4 の行が無く（CONTENT_CACHE_STRATEGY §6 が持つ）、足していない。§9.1 には足す行が無い（実機の case の driver を作っていない。T3 は Editor の eval）。
  - `docs/README.md`: 「S4-3c-4（完了）」の段落と、戦略の段落に完了の 1 句。
  - 対応不要で閉じた物: 発見 C の B-1 と判定 C の J-1 は差し戻しの修正で閉じた（§6・§7）。独立レビューの IR-01 は §0 の停止規則が扱っていた（§8）。§2.4 の各行は、上の program・U11・S4-5 の行に所有を移した（lock を狭める行の合間の回収の background は「S4-3c-3 から移送した入力」に既に在る）。
  - slice 用の一時の道具: repo に足した物は無い。判定 C の patch の生成と連続 run の script と誤った実装の patch は判定の checkout の git 管理外に在り、bundle に収録済みなので、repo には入れない。T3 の C# も bundle に在る。
- 削除確認: 本書は次の commit で削除する（harvest の後）。tracked の文書・道具から本書への link は `docs/handoff/CONTENT_CACHE_STRATEGY.md` の 2 か所（§0 の引継ぎ票と §6.1）だけで、どちらもこの commit で外した（grep で残りが無い事を確かめた）。他の文書は本書を名前でだけ指す（`docs/README.md` と program §5.3）。
- 通常のtask終了・後始末の状態と未完了事項: Phase D の担当は push・PR の更新・マージ・`workflow-task.ps1 end`・後始末をしていない（進行役が行う）。未完了事項（実装・マージの状態と分けて書く）:
  - 進行役: push、PR #259 の状態ブロック（`引き継ぐ commit` を削除の commit に）と本文の要約（「A3 案・実装なし」「P1〜P22」を実態の P1〜P23 と実装へ）・効果の測定の値の更新、マージ、task `content-cache-verify-cost` の通常の終了（Decision は上のマージ判断の行）、依頼範囲の作業領域（main checkout の `TestResults/` の S4-3c-4 の run の原 source は bundle に収録済み）の後始末。
  - owner: Evidence の日次清掃 job の `scheduler-identity-mismatch` の処置（Artifacts README「自動清掃」の切替手順）。処置するまで、日次清掃が期待どおり走っている事は確かめられていない（S4-3c-3 の Phase D と同じ状態のまま）。
  - Evidence: bundle は全てローカル固定・未昇格。保持は task の終了 + 30 日。
