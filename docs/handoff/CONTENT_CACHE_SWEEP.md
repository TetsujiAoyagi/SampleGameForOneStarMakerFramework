# S4-3c-2 収束する掃除と自動の修理（HANDOFF、Phase A revision 1）

## 0. メタデータ

- type: `slice`
- status: `D`（判定 C（3 回目、`04edc1a5`）GO、証拠の監査 2 巡目 阻害なし・軽微なし。owner が 2026-12-09 に Phase D とマージを指示した。Phase D の保存・引渡し確認と harvest は §9 に済んだ。本書の削除は次の commit）
- branch: `claude/s4-3c-2-cache-sweep`
- implementation base commit: `1c4a4c86`（`develop` の head、2026-12-09。PR #254 のマージ）
- implementation head commit: `04edc1a5`
- A3 凍結記録: owner（root）が 2026-12-09 に凍結した。対象は revision 1（外部計画レビュー 2 巡目を反映した commit `b0e0f670` の本文。この凍結の記録だけを足した commit が凍結版）。根拠: 外部計画レビュー 2 巡目（PR #255）の「2 点を反映すれば A3 を凍結して Phase B へ進めてよい」と、その反映の後に凍結するという owner の会話での指示。未決事項はなし
- risk: `high`（自動の削除の範囲と、失敗の時に拒否する契約（13 章の「破損 receipt は削除を止める」）を変える。公開 API を足す）
- owner: root（依頼者）
- created: 2026-12-09
- expires: 2027-01-31、または Phase D の harvest
- harvest to: `unity/Assets/Docs/Architecture/13-resource-system.md`「DIST transport と disk cache の境界」「単位の索引と取得」「取得元と取得」の到着点の段と「まだ保証しないこと」（契約は Phase B が実装と一緒に書き換える。harvest で足すのは結論と実測だけ）、`docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`（実機の case E の観測）、`docs/handoff/CONTENT_CACHE_STRATEGY.md` §6.1 の S4-3c-2 の行と `PLAY_CONTENT_RESOLUTION_PROGRAM.md` §8 の S4-3c-2 の行（結論の pointer）
- 上位の計画: [CONTENT_CACHE_STRATEGY.md](CONTENT_CACHE_STRATEGY.md)（A0。§3.3・§6.2・§6.3・§8 の S4-3c-2・§13 の「S4-3c-2 の A1 へ渡す入力」）。owner が 2026-12-09 に §10 の D-1〜D-3 を推奨どおり採用した。この HANDOFF は D-1 の形（§3.3 の破損の区別を含む）を前提にする
- Phase A snapshot の取得案内・状態: 不要（機械向けの期待値 file と照合 script は作らない。§5 の「判定 C の照合 script の方式」）
- Phase B result snapshot の取得案内・状態: 不要（実装は commit で固定した。T1 と動作確認の原記録は B の worktree の `TestResults/`（git 管理外）にあり、B の観測なので判定の入力にしない）
- evidence bundle の取得案内・状態: bundle 1（`d230385a` の判定 C の実行担当、evidence stage・local。判断担当が別 session の fetch（status passed、326 file）で必須の内容を閲覧できることを確かめた）の取得案内は main checkout の git 管理外の取得案内の置き場の `evidence-guides/s4-3c-2/s43c2-judge-run-evidence-guide.md`。bundle 2（`e35aad4a` の判定 C（2 回目）の実行担当、取り直しの 3 run、evidence stage・local。作成した session の別 process の fetch で読み戻した。判定 C（2 回目）の判断担当が別 session の fetch（status passed、31 file）で必須の内容を閲覧できることを確かめた）の取得案内は同じ置き場の `evidence-guides/s4-3c-2/s43c2-judge-run2-evidence-guide.md`。bundle 3（`04edc1a5` の判定 C（3 回目）の実行担当、全 EditMode 回帰・P1〜P22・case E・`contract-audit`、evidence stage・local、task `s4-3c-2-r3`、391 file。作成した session の別 process の fetch（status passed、391 file）で読み戻した。判定 C（3 回目）の判断担当が別 session の fetch（status passed、391 file）で必須の内容を閲覧できることを確かめた）の取得案内は同じ置き場の `evidence-guides/s4-3c-2/s43c2-judge-run3-evidence-guide.md`
- C' blind bundle の取得案内・状態: implementation head `04edc1a5` の証拠の監査の bundle を判定 C（3 回目）の判断担当が生成した（evidence stage・local、task `s4-3c-2-r3-cprime`、466 file。作成した session の別 process の fetch（status passed、466 file）で読み戻した）。所見を含まない取得案内は同じ置き場の `evidence-guides/s4-3c-2/s43c2-cprime-audit-r3-guide.md`。前の head `e35aad4a` の bundle（下）は前の証拠の監査の入力で、今回の監査の入力ではない。前の bundle: 証拠の監査の bundle を判定 C（2 回目）の判断担当が生成した（evidence stage・local、399 file。作成した session の別 process の fetch（status passed）で読み戻した。証拠の監査の進行役が取得した。CLI の fetch は task の catalog の上限（`record-limit`）で `unconfirmed` になったが、fetch が残した ZIP の SHA-256 が取得案内の packageSha256 と一致し、展開した 399 file が manifest の hash と全件一致したので、その展開を監査の入力にした）。所見を含まない取得案内は main checkout の git 管理外の取得案内の置き場の `evidence-guides/s4-3c-2/s43c2-cprime-audit-guide.md`
- 引継ぎ票:
  - 次の Phase・役割: Phase D の harvest の担当（マージ・task の終了・worktree の後始末は進行役が行う）。
  - 次の作業: §9 の「必要な Evidence の保存・取得・必須内容の閲覧確認」と「取得案内の引渡し確認」を埋める（採用した bundle は §0 の取得案内の欄。Phase D のためだけに再 publish・再取得・Unity の再テストはしない。`evidence schedule status` を非仮想化の pwsh で流し `passed` を確かめる）。その後、§0 の harvest to の各文書へ結論と実測を反映し（13 章の契約は Phase B が書いたので、足すのは結論と実測だけ）、slice 用の一時の道具（case E の driver など）の扱いを決めて §9 の harvest に書く。最後に HANDOFF を削除する。commit は 2 つ（「Phase D の証拠の確認と harvest」と「HANDOFF の削除」）。
  - 読む範囲: §0〜§9。
  - 必要な権限: 文書の編集、Artifact Storage の通常操作（`schedule status`・fetch）。push・マージ・`workflow-task.ps1 end` はしない（進行役が行う）。
  - 停止規則: 製品の code と test を変えない。harvest で契約を緩める読みを書かない。
  - 引き渡さないもの: なし。
  - 申し送り: bundle は task `s4-3c-2`（bundle 1・2、前の C' の bundle。catalog が上限）、`s4-3c-2-r3`（bundle 3）、`s4-3c-2-r3-cprime`（今回の C' の bundle）に在る。

## 1. 目的と対象外

- 目的: OSM を使う開発者が、content の cache が壊れた・半端な状態になっても、cache を操作せずに作業を続けられる。壊れと片付けの失敗が関係の無い取得を止めず、壊れた revision は次の取得の中で自動で取り直され、残った物は次の片付けで回収される。その間も、検証していない bytes を Unity に渡さず、使用中の物を消さない。
- 利用者: (a) 編集する開発者（1 台の PC に複数の checkout を持ち、1 つの cache root を分け合う）。(b) 遊ぶだけの人（source を持たず、content だけで Play する）。(c) host application を作る人（cache root を決め、明示の操作を呼ぶ code を書く）。(d) 観測の UI と明示の操作の menu を作る S5 の担当。

（2 欄は A0（上位の計画の §1）の目的と利用者から、このスライスが答える部分を切り出して書いた。A0 の文言そのものは変えていないので、A2 の前の人間の承認は要らない。）

- 対象外（所有は §2 の「ここでは答えない問い」）: 追い出しの順の規則（`installedUtc` の順は今のまま）、保持の根と最終利用と投機の印（`known-good.json` の作り替えを含む）、予算の置き場、合間の回収（`Trim`）、検証の省略（指紋）、cache root の lock の範囲、別の process との競りの保証、取得の途中の domain reload、UI と menu、同じ名前で digest の違う entry の置き換え、先読みの経路での installed の修理。
- 現況（base `1c4a4c86` で読んだ。上位の計画の §2 は `e693748b` で読んだ物で、その後の差分は計画の文書だけなので code の事実は同じ）:
  - **壊れた receipt で全ての確保が止まる。** `ContentCacheStore.MakeRoom`（`ContentCacheStore.cs:210`）は staging と tombstone の掃除の後に `InspectUnsafe` を呼び、`CorruptPaths` が 1 件でもあれば `InstallConflict` を投げる（`:225`）。`MakeRoom` は install・索引の写し・単位の記録の写しの全ての書き込みの前に走るので、関係の無い revision の取得も止まる。先読み（`evict: false`）も同じ。
  - **一時的な読みの失敗と破損を区別しない。** `ContentDeliveryFiles.ReadJson`（`ContentDeliveryFiles.cs:91`）は `IOException`・`UnauthorizedAccessException`（共有違反・access denied・file が無い）を、構文の誤りと同じ `InvalidManifest` に包む。`InspectUnsafe` はこれを `CorruptPaths` に入れる。`InstalledRevisionVerifier.NormalizeFailures`（`InstalledRevisionVerifier.cs:102`）は I/O を `IoFailure` に、`FormatException`・`ArgumentException` を `InvalidManifest` に写すが、`File.ReadAllBytes` の「file が無い」も `IoFailure` になる。
  - **壊れた entry は取り直せない。** 取得の調停の到着点の観測（`ContentAcquisition.ObserveArrival`、`ContentAcquisition.cs:267`）は、receipt が読めない entry と再検証に落ちた entry をまとめて `CorruptOrUnverified` と観測し、`ContentAcquisitionRules.ForArrival`（`ContentAcquisitionRules.cs:80`）がそれを `ArrivalFailure` で終える（コメントに「壊れた install を直す操作はこのスライスの外」）。installer の `Directory.Exists(final)` の枝（`ContentInstaller.cs:63`）も再検証が投げて終わる。
  - **印の無い staging と、印の読めない tombstone は消えない。** `CleanupStaging`（`:344`）・`CleanupTombstones`（`:360`）は印を検証できない directory を `DeleteFailed` にするだけで、使用量（`MeasureManagedBytes`）に数え続ける。staging は install の transaction の中でだけ作られる（`ContentInstaller.cs:43` の `AcquireTransaction` の区間）。
  - **残った tombstone は同じ identity の取り直しを拒む。** `RejectRequestedTombstone`（`:276`）は、要求の identity の tombstone が残る間（印が読めない tombstone が 1 つでもある時も）`InstallConflict` を投げる。
  - **壊れた `known-good.json` で全ての確保が止まる。** `ReadPinFile`（`:389`）は不正な中身で `InstallConflict` を投げ、`MakeRoom` の最初で呼ばれる。製品の書き手は無い（test だけ）。
  - **写しの残り。** 索引の写しと単位の記録の写しは、最後の単位の追い出しの同じ transaction の中で消すが、tombstone の削除か写しの削除が失敗すると残り、使用量に数え続ける（`:255` の catch）。写しの書き込み（`WriteRevisionIndex`・`WriteUnitRecords`・`MarkKnownGood`）が途中で落ちると、`*.tmp` が `indexes/`・`control/` に残り、消す経路が無い。
  - **再利用の検証は 1 回の呼び出しで 2 回の全 hash。** `ValidateInstalledUnsafe`（`:86`）は `InstalledRevisionVerifier.Verify` と `ReadValidatedManifestInsideLease` を続けて呼び、どちらも `ReadVerifiedManifest` の最後で `VerifyTree` を走らせる。
  - **削除の lease の key。** `RevisionProcessLease`（`RevisionProcessLease.cs:44`）の OS の lease は、identity と target の key と、content の path の key（`Path.GetFullPath(path).ToUpperInvariant()` の SHA-256）の 2 つを取る。削除は両方を排他で取る。store が受ける target は `StandaloneWindows64-Player` の 1 つだけで、`ValidateReceipt` は他の target を拒む。
  - **先読みの経路。** 先読み（`ContentUnitSupply.RunPrefetchAsync`、`ContentUnitSupply.cs:347`）は `ContentUnitAcquisition.AcquireLeasedAsync(evict: false)` を呼び、単位ごとに `ContentAcquisition`（`Evict = false`）→ installer → `EnsureCapacityUnsafe(evict: false)` を通る。索引の写しと単位の記録の写しは書かない（`AcquireLeasedAsync` は写しを書かない。`WriteRevisionIndex` は `AcquireAsync` だけ、`WriteUnitRecords` は `StoreUnitRecordsAsync` だけが呼ぶ）。
  - **明示の口と観測。** `Inspect`・`Evict`・`MarkKnownGood` は public。`Evict` と `MarkKnownGood` の製品の呼び手は 0 件。`Inspect` の製品の呼び手は取得の調停（`ContentAcquisition.cs:270`・`:355`）と SampleGame の候補の選択（`PlayEntryCandidates.cs:75`・`:294`）。SampleGame は `Inspect` が失敗した時に「The content cache cannot be read」だけを返し、pin がある時も pin の行を足さない（`PlayEntryCandidates.cs:79`）。
- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの | 誰がいつ決めるか | 目的からの正当化 |
|---|---|---|---|---|
| UC1 壊れた・半端な cache で Play・取得をする | なし | 何が壊れか（確定した破損・判定できない・identity の衝突）、何を消すか、取り直すか | 自動導出（取得と容量の確保の中） | 目的が「cache を操作せずに続けられる」なので、入力を置かない |
| UC2 cache を空にする（`Clear`） | 呼ぶ時点 | 消す物（使用中を除く全て）、使用中で見送った物 | 実行時の操作（host の code、後に S5 の menu） | 根と保持を越えて消すのは利用者の意思でしか起きてはいけない（上位の計画 §3.3 の「自動と明示の境界」）。容量を返したい時の手段 |
| UC3 cache を全て検証する（`Verify`） | 呼ぶ時点 | 全 entry の全 hash、確定した破損の隔離 | 実行時の操作（同） | 全 hash は時間を大きく使うので、自動では走らせず、疑わしい時の手段に残す（同） |
| UC4 cache の状態を読む（`Inspect`） | 呼ぶ時点 | 使用量、ごみの量、壊れ・判定できない物の一覧、最後の片付けの結果 | 実行時の操作 | 何が容量を持ち、なぜ消えたかを利用者（d）が示せること。観測で、削除の許可ではない |

予算・cache root・pin の入力は今のまま（このスライスで増やさない）。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: cache が壊れた・半端な状態から、利用者の操作なしに、関係の無い取得を止めず、次の取得と次の片付けで一貫した状態へ戻るか。その時、使用中の物を消さず、検証していない bytes を使わず、一時的な読みの失敗で有効な cache を失わないか。

### 2.1 用語

- **ごみ:** `staging/` と `tombstone/` の下の全て、`indexes/` の下の `*.tmp` と installed の単位が 0 の revision の写し（索引の写しと `<revision>.units` の directory）、`control/` の下の `*.tmp`、installed の下で破損が確定した entry。
- **確定した破損**（自動で隔離してよい物）: bytes を読めた上で、receipt の構文か必須の欄が不正、receipt の `version` が 1 未満、receipt の `contentSet`・`revision` が置き場の path と合わない、`transport.json` の digest が receipt と違う、manifest が不正、file の集合・size・hash が manifest と違う、または file・directory が無い。「無い」と確定するのは、親の directory の列挙に成功し、その結果に名前が無い時だけである（`FileNotFoundException`・`DirectoryNotFoundException` の例外だけでは確定しない。列挙で確かめ直す）。
- **判定できない**（隔離せず、結果で返し、次の機会に判定し直す物）: open・read・列挙が一時的な理由で失敗した（共有違反、access denied、その他の `IOException`、取消、transaction・lease が取れない）、reparse point を含む、上のどれにも当たらない例外と失敗の code（**分類できない物は判定できないに倒す**）。例外は inner を辿って分類し、包んだ側の code だけで確定しない。
- **別の版:** receipt の `version` が 2 以上か `target` が `StandaloneWindows64-Player` でない、または manifest の検証が `CompatibilityMismatch`・`TargetMismatch`（transport の版、Unity の版、root schema の非互換。別の checkout では有効でありうる）で落ちた（別の版の OSM が書いた物かもしれない。cache root は checkout をまたいで共有する）。判定できない物と同じく自動では消さず、`Clear` でだけ消す。`control/` の下の、この版が知らない file（`*.tmp` を除く）も同じく消さない。
- **identity の衝突:** 同じ revision の名前で digest が違い、receipt がそれ自身として正しい entry（取得の調停の `DifferentDigest`）。破損ではない。判定の順は「receipt の構文と置き場 → receipt の digest と `transport.json` の自己一致 → 期待の digest との比較 → 木と manifest」で固定する。自己一致まで通った entry が期待と違えば、木を見ずに衝突として止める（payload が壊れていても衝突で、取得は置き換えず `ArrivalDigestConflict`。その entry は `Verify`（それ自身の digest で全 hash）が破損として隔離するか、`Clear` で消える。上位の計画 §3.3 の「同じ名前で digest の違う entry は置き換えない」と同じ）。自己一致より前で落ちれば破損。
- **正常:** `Valid` は、上の順の全てを通り、木の全 file の size と hash が manifest と一致した時だけである（期待の digest があればそれと同じ時）。「確定した破損ではない」は正常ではない。sweep の構造の判定（hash しない）を通った entry と、`Inspect` の `Entries`（receipt が読めた entry）は、正常と確かめた物ではなく「構造が読めた」物として扱い、その意味で文書と結果の文に書く。再利用・登録・`Verify` の `Valid` だけが正常を示す。
- **測れない使用量:** 数えるのは cache root の下に物理に在る bytes で、reparse point は辿らず、その link 自身を 0 bytes と数える（先の bytes は cache の置き場の外にある）。列挙・属性・大きさの読みが失敗した部分木は「使用量が不明」で、0 と数えない。不明が 1 つでもあれば、`Inspect` は投げずに `UsageComplete = false` と、測れた分を下限として `UsedBytes` に返す。容量の確保は、新しい bytes を予約する時（install・写しの書き込み）に使用量が不明なら、何も消さずに新しい失敗の code `UsageUnknown` で失敗する（未知の量を 0 として予約しない）。sweep の他の段と、予約の要らない操作（`AlreadyInstalled` の再利用、`Inspect`、登録の前の検証）は続ける。
- **計測と削除の安全の確認は別の契約:** 計測の walk（投げない。reparse point を辿らず 0 と数え、読めない部分木を不明にする）は、削除してよいことを示さない。削除の前の安全の確認（削除の lease の下で、reparse point を含まないこと、root の包含、名前が `Segment` を通ること）は別の関数で、隔離の 3 つの mode に加えて、**正しい receipt を持つ通常の追い出しの候補**と、staging・tombstone の物理の削除も通す。reparse point を含む・同定できない entry は、通常の追い出しでも消さずに飛ばし（結果は `Undetermined`）、次の候補へ進む。計測で 0 と数えた link を削除の許可にしない（今の `MeasureTree` が削除の前の安全の確認を兼ねている（`ContentCacheStore.cs:353`・`:380`・`:411`）のを分ける）。
- **容量の対象:** `UsedBytes`・`GarbageBytes`・予算は今どおり `installed`・`staging`・`tombstone`・`indexes` の実 bytes を数える。`control/` の下（`transaction.lock`・`known-good.json`・`last-sweep.json`・`*.tmp`）は容量の契約の外で、`control/` の消せなかった物は結果（`Area = Control`）にだけ残る。
- **sweep:** 次の段を順に行う冪等な片付け。transaction の中でだけ走る。(1) `staging/` の下を全て消す。(2) `tombstone/` の下を全て消す。(3) installed の下で破損が確定した entry を、削除の lease が取れた時だけ隔離する。(4) `indexes/` の下のごみを消す。(5) `control/` の下の `known-good.json`・`last-sweep.json` が確定した破損なら消し、`*.tmp` を消す。消せなかった物は結果に残して次の sweep が続ける。**先読みの確保では (1)(2) だけを行う。** sweep は file を hash しない（content の破損は取得の修理と `Verify` が見つける）。
- **隔離:** 削除の lease を取り、lease の下で判定をやり直し、tombstone へ rename し、物理に消す（今の `DeleteRevision` と同じ列）。削除の許可は 3 つの mode で、lease の下でやり直す内容が違う。`Structural`（sweep の (3)）: 構造の判定をやり直し、まだ確定した破損の時だけ消す。`Verified`（`Verify` と取得の修理）: 全 hash を含む判定をやり直し、まだ確定した破損の時だけ消す（古い判定の結果や reason の文字列を削除の許可にしない）。`Explicit`（`Clear`）: 破損の判定はしないが、lease、root の包含、reparse point を含まないこと、名前が `Segment` を通ることは確かめ、どれかが成り立たなければ消さずに `Undetermined` で返す。どの mode でも、同じ process の読みの lease（installer の再利用の検証が取る物）は、削除の lease を取る前に返す（同じ process の読みの台帳が自分の削除を拒むため）。lease の identity は、receipt に依らず置き場の path から作る（revision は directory の名前、target は `StandaloneWindows64-Player`、path は `<entry>/content`）。
- **cache root の path:** lease の path の key は文字列で作るので、I1 の process をまたぐ保証は、同じ cache root を同じ path の文字列（`Path.GetFullPath` の後、大小文字を除く）で開いた process の間で成り立つ。8.3 の短い名前や別の alias で同じ実体を開いた process の間の排他は、今の追い出しと同じく保証しない（§2.5 の A1-15）。

### 2.2 進める最低条件

**不変条件**（起きてはいけないこと）:

- **I1 使用中の entry を消さない。** 登録・読み・取得の lease を持つ entry（別の process の lease を含む）は、sweep・取得の中の修理・`Clear`・`Verify` のどれでも installed から消えない。結果は `DeferredBusy`。
  - 崩しうる既存の経路: (a) 隔離の lease を receipt の値で作ると、壊れた receipt の自己申告で別の identity の lease を取り、登録中の entry を消しうる（今の `DeleteRevision` は receipt の値で lease を取る）。(b) 隔離の lease の identity（directory の名前）と、登録が使った identity の大小文字が違うと identity の key が別になる。path の key（大文字にした絶対 path）が同じなので排他は効く、と読んだ（`RevisionProcessLease.cs:56`）。(c) `staging/` を印に依らず消すと、別の process の install の途中の staging を消しうる。install は staging を transaction の区間の中でだけ作り（`ContentInstaller.cs:43`〜`:130`）、sweep も transaction の中で走るので、同時には在りえない、と読んだ。(d) `tombstone/` を lease 無しで消すと、tombstone の中の file を誰かが使っていれば壊す。tombstone の path は登録できない（`InstalledRevisionVerifier.IsPublishedRoot` は `installed/<set>/<revision>` の形だけを通す）ので、登録・読みの lease の対象にならない、と読んだ。(e) 取得の修理が lease の取れない entry を、lease 無しで消す・別の場所へ動かす。
  - 探索した境界: `ContentRevisionGate`（`AcquireRead`・`TryAcquireDelete`・`Reserve`）、`RevisionProcessLease` の key、`ContentInstaller` の transaction の区間、`InstalledRevisionVerifier.IsPublishedRoot`、`ContentCacheStore` の削除の経路（`MakeRoom`・`DeleteRevision`・`CleanupStaging`・`CleanupTombstones`）。
  - 範囲の外（§2.1 の「cache root の path」）: 同じ実体を 8.3 の短い名前と長い名前の別々の cache root として開いた 2 つの process（A2 の反証レビューが順序を示した）。`Path.GetFullPath` は短い名前を展開しないので path の key が別になる。今の追い出し（`MakeRoom`）も同じ key で lease を取るので、このスライスが作る穴ではない。
  - 未確認: 1 つの process の中で、登録の経路と cache の経路が同じ root を違う文字列で組み立てる経路（どちらも host が渡す cache root の絶対 path から組み立てる、と読んだが網羅していない）。
- **I2 検証していない bytes を登録に渡さない。** 隔離と取り直しの間に書き換えられた entry を、登録は今どおり拒む。
  - 崩しうる既存の経路: (a) 修理の後の取得の結果（`Acquired`）を、登録が再検証の代わりに使う。今の登録は予約の中で再検証する（`ContentDirectorySession`・`ContentUnitStartup`）。このスライスはその経路を変えない。(b) 再利用の検証の 2 回の hash を 1 回にする時に、0 回にする（検証の結果を返さずに manifest だけを読む）。
  - 探索した境界: `ContentCacheStore.ValidateInstalled`、`InstalledRevisionVerifier`、`ContentUnitAcquisition.VerifyInstalledSet`（登録の前の検証の入口として名前だけ確かめた）。
  - 未確認: 登録の予約の中の再検証の全ての呼び手（このスライスは変えないので、名前の確認に留めた）。
- **I3 一時的な読みの失敗と、別の版の OSM が書いた物で、有効な entry を消さない。** 有効な entry の receipt・manifest・content の読みが一時的に失敗しても（共有違反、access denied、取消）、receipt の `version` が 2 以上・`target` が今の値でなくても、その entry は sweep・修理・`Verify` で消えない。
  - 崩しうる既存の経路: (a) `ReadJson` が I/O を `InvalidManifest` に包む（`ContentDeliveryFiles.cs:108`）ので、包みを見て破損とすると共有違反で消える。(b) `InspectUnsafe` が `ContentDeliveryException` を全て `CorruptPaths` に入れる（`ContentCacheStore.cs:157`）。(c) `NormalizeFailures` が「file が無い」と「共有違反」を同じ `IoFailure` にする。(d) `ValidateReceipt` が `version != 1` と未知の target を `InvalidManifest` にする（`:440`）。(e) `VerifyTree` の列挙・hash の open の失敗が `IOException` のまま上がる。(f) `MeasureTree` の reparse point の検出が `InstallConflict` を、`VerifyTree` の検出が `IntegrityMismatch` を投げる（どちらも包んだ code だけを見ると破損に読める）。(g) `OperationCanceledException`・`UnauthorizedAccessException` が `ContentDeliveryException` の inner に包まれて上がる（`Execute`・`NormalizeFailures`・installer の catch）。(h) 「file が無い」の例外が、別の process の途中の操作による一時的な消失である。(i) 後で足された `ContentDeliveryFailureCode` の値。
  - 探索した境界: `ContentDeliveryFiles.ReadJson`・`VerifyTree`・`Sha256`、`InstalledRevisionVerifier.ReadVerifiedManifest`・`NormalizeFailures`、`ContentCacheStore.InspectUnsafe`・`ValidateReceipt`・`ReadPinFile`・`MeasureTree`。
  - 未確認: 取消（`OperationCanceledException`）が `VerifyTree` の中から上がる経路（今の `VerifyTree` は token を受けない）。
- **I4 identity の衝突を置き換えない。** 同じ revision の名前で digest が違い、receipt がそれ自身として正しい entry は、取得の修理で消えず、取得は今どおり `ArrivalDigestConflict` で終わる。
  - 崩しうる既存の経路: (a) installer の `Directory.Exists(final)` の枝は、要求の digest で `Verify` を呼ぶ。receipt の digest が違えば `IntegrityMismatch` を投げる（`InstalledRevisionVerifier.cs:78`〜`:83`。同じ code に `version` と target の不一致もまとまる）。これを「確定した破損」と読むと、別の checkout の有効な pin を消す。(b) 到着点の観測で、receipt の digest を読む前に再検証を走らせる。(c) sweep (3) が receipt の digest を期待の値と比べる。
  - 探索した境界: `ContentAcquisition.ObserveArrival`、`ContentInstaller.InstallCore`、sweep の (3) の判定（receipt の構文と置き場だけを見る）。
  - 未確認: なし。
- **I5 先読みの確保は installed を消さない。** 先読みの取得（`Evict = false`）は、壊れた entry を含めて installed の content を 1 つも消さず、隔離もしない。壊れた対象に当たった先読みは諦める（S4-4b-6 の契約が文字どおり成り立つ）。
  - 崩しうる既存の経路: (a) `MakeRoom(evict: false)` が sweep の (3)(4)(5) を走らせる。(b) 取得の調停が `Evict` を見ずに修理へ進む。(c) installer の修理の枝が `Evict` を見ない。(d) 先読みが写し（`WriteRevisionIndex`・`WriteUnitRecords`）を書けば、その `MakeRoom` は既定の `evict: true` で走る。今の先読みは写しを書かない、と読んだ（現況の「先読みの経路」）。
  - 探索した境界: `ContentUnitSupply.RunPrefetchAsync` → `ContentUnitAcquisition.AcquireLeasedAsync` → `ContentAcquisition` → `ContentInstaller` → `EnsureCapacityUnsafe`。写しを書く 2 つの関数の呼び手。
  - 未確認: なし。
- **I6 返した容量に、物理に消えていない bytes を数えない。** 消せなかった物（tombstone へ rename しただけの物を含む）は使用量に数え続ける。確保の判定は、削除の後に実の bytes を数え直した値で行う。
  - 主張の続き: 使用量が測れない時に、測れない部分を 0 と数えて予約しない。
  - 崩しうる既存の経路: (a) 削除の結果の件数や entry の `Bytes` から空きを足し算する。(d) `MeasureTree`・`Directories`（`ContentCacheStore.cs:307`〜`:342`）は 1 件の junction・列挙の失敗で全体を投げる。投げを外す時に、その部分を 0 と数える。(e) 調停の到着点の観測（`ContentAcquisition.cs:270`）の `Inspect` が、別の entry の測れない部分木で全体を失敗させ、正常な再利用まで止める。今は削除のたびに `MeasureManagedBytes` を数え直す（`:264`）。(b) 修理で隔離した後の予約を、隔離の前に数えた使用量で行う。(c) sweep の結果を「消した」と数えて `GarbageBytes` を 0 と報告する。
  - 探索した境界: `MakeRoom`、`MeasureManagedBytes`、installer の予約の順。
  - 未確認: なし。
- **I8 保護の意思が読めない時に、保護されうる entry を消さない。** `known-good.json` が判定できない・別の版の時、その回の確保は正常な entry を 1 つも追い出さない（ごみの片付けと、空き容量の中の取得は続ける。追い出しが要れば `BudgetUnsatisfied` で失敗する）。`MarkKnownGood` は判定できない・別の版の `known-good.json` を上書きしない（確定した破損の file だけを置き換えてよい）。
  - 崩しうる既存の経路: (a) `MakeRoom` が `ReadPinFile` の結果を保護の集合に使う（`ContentCacheStore.cs:216`）。読めない時を空の集合にすると、共有違反の一瞬に保護対象が通常の追い出しで消える。(b) `MarkKnownGood`（`:162`〜`:184`）が同じ読み手を使い、空の map に自分の 1 件を足して書くと、他の set の記録や別の版の記録を消す。
  - 探索した境界: `ReadPinFile` の 2 つの呼び手。
  - 未確認: なし。
- **I7 どこで落ちても、次の sweep が一貫した状態へ寄せる。** install・削除・隔離・sweep・写しの書き込みの列のどの切れ目で process が落ちても、障害が無ければ次の sweep の後に S1〜S3 が成り立つ（一貫した状態とは、この 3 つの観測値が成り立つことを指す）。sweep の 1 つの段の失敗は、後の段を止めない。
  - 崩しうる既存の経路（切れ目ごと）: install（staging の directory を作った後・印の前、印の後・file の途中、receipt の後・rename の前）、削除（tombstone の directory を作った後・印の前、印の後・rename の前、rename の後・payload の削除の途中、payload の削除の後・印の削除の前）、写しの書き込み（`*.tmp` を書いた後・Replace の前）、`known-good.json` の書き込み（同じ）、最後の単位の追い出しの後・写しの削除の前。
  - 探索した境界: `ContentInstaller.InstallCore`、`ContentCacheStore.DeleteRevision`・`DeleteTombstone`・`MarkKnownGood`、`ContentCacheStore.Units.cs` の `WriteRevisionIndex`・`WriteUnitRecords`・`RemoveRevisionIndexIfLastUnitUnsafe`。
  - 未確認: NTFS の rename の途中の電源断（rename は 1 点と仮定する）。

**成立条件**（起きなければならないこと）。壊れの種類（以下 T）は次の 12 個: T1 印の在る staging、T2 印の無い staging、T3 印の読める tombstone、T4 印の読めない tombstone、T5 receipt の無い entry、T6 構文の壊れた receipt、T7 別の identity を指す receipt、T8 content の file が消えた entry、T9 content の file が変わった entry、T10 installed の単位が 0 の revision の索引の写しと単位の記録の写し、T11 中身の壊れた `known-good.json`、T12 `indexes/`・`control/` に残った `*.tmp`。「障害が無い時」は、取得元に届き、実の容量が足り、lease と OS が削除を拒まない時を指す。

- **S1 関係の無い取得を止めない。** どの T を入れた cache でも、使用量が測れて（`UsageComplete`）、関係の無い revision が残りの予算に入る限り、その取得が `Acquired` になる。使用量が測れない時は、新しい予約が `UsageUnknown` で失敗し、既に在る正常な entry の再利用は `AlreadyInstalled` になる。
- **S2 壊れた revision 自身が 1 回の取得で直る。** 障害が無い時、T5〜T9 の entry の revision の取得が、利用者の操作なしに 1 回の呼び出しで `Acquired` になり、その結果の entry が登録の前の検証（`ValidateInstalled`）を通る。T3・T4 の tombstone が元にした revision と、T10 の写しの revision の取得も 1 回で `Acquired` になる（残った tombstone が取り直しを拒まない）。
- **S3 1 回の片付けでごみが残らない。** 障害が無い時、T1〜T7・T10〜T12 は 1 回の sweep の後、T8・T9 は 1 回の `Verify` の後（sweep は hash しないので content の破損を見つけない。取得の中で見つかれば S2 が直す）、`Inspect` の `GarbageBytes` が 0 で、`UsedBytes` が有効な entry の bytes と、installed の単位を持つ revision の写しの bytes の和に等しい。
- **S4 障害の時は残りを報告し、障害が去れば片付く。** 削除の lease を別の process が持つ時・物理の削除が失敗する時は、消せなかった物を結果（`DeferredBusy`・`DeleteFailed`）に残し、その bytes を `UsedBytes`・`GarbageBytes` に数え続ける。障害を取り除いた後の次の sweep で S3 が成り立つ。
- **S5 明示の操作。** `Clear` は使用中の entry を除いて installed・staging・tombstone・写しを全て消し、使用中の entry と、その revision の写しを残して `DeferredBusy` を返す。`Verify` は全ての installed の entry をそれ自身の receipt の digest で全 hash し、確定した破損を隔離し、entry ごとに `Valid`・`Quarantined`・`DeferredBusy`・`Undetermined`・`Foreign`・`DeleteFailed` を返す。どちらも取消を受け、取消の後に手を付けていない entry は消さず `Undetermined` で返す。片付けを走らせた操作（容量の確保・`Clear`・`Verify`）の後、`Inspect` の `LastSweep` がその時刻と結果を返す。
- **S6 実機。** SampleGame の単位の revision（`spring-full`）で、cache に入った `Season_Spring` の単位の content の file を 1 つ消してから Play ボタンを押し、操作なしに季節に入る。その要求の取得が `Season_Spring` の単位を取り直す。

### 2.3 受け入れ条件

AC の「test」は Phase B が書く EditMode の test（完全名は §5 の表）。期待は製品の method で算出せず、fixture が書いた bytes と、fixture が知る大きさから決める。

| AC | 条件 | 検証する条件 | 合格例 / 不合格例 |
|---|---|---|---|
| AC1 | T1〜T12 のそれぞれを入れた cache（どの case にも、壊れていない・lease の無い・今回の取得と関係の無い正常な entry を 1 つ置く）で、関係の無い revision の取得が `Acquired`。T6・T7・T11 で `InstallConflict` を投げない。取得の前後で正常な entry の receipt と content の bytes が同じ | S1 | 不合格: 壊れた receipt で今どおり `InstallConflict`（今の `CorruptReceipt_StopsEviction…` の期待）。関係の無い正常な entry まで消す |
| AC2 | 壊れを入れた後、その revision への最初の取得の呼び出し（`ContentAcquisition.AcquireAsync` の 1 回。間に他の取得・sweep を挟まない。内部の取り直しは 1 回まで）で、T5〜T9 は `Acquired`、結果の entry が `ValidateInstalled` を通り、content の bytes が取得元の bytes と同じ。結果の `Repaired` が真で、`Diagnostics` に隔離の 1 行がある。T3・T4・T10 の revision の最初の取得も `Acquired`。加えて、同じ identity の tombstone（印の読める物と読めない物）の物理の削除を失敗させ（read-only の file。AC4 (b) の fixture を使う）、残量を含めても予算に入る cache で、その identity の取得が `Acquired` になり、tombstone が実在し続け、新しい installed の entry が `ValidateInstalled` を通り、`UsedBytes` が tombstone の残量を含む | S2 | 不合格: 2 回目の取得で初めて直る。`AlreadyInstalled` を返す（壊れを見ない） |
| AC3 | T1〜T7・T10〜T12 で 1 回の sweep（`Evict(long.MaxValue)` の 1 回）の後、T8・T9 で 1 回の `Verify` の後、`GarbageBytes == 0`・`UsageComplete` が真で、`UsedBytes` が fixture の数えた有効な bytes（AC1 の正常な entry を含む）に等しい。加えて製品の値に依らず、test が file system を直接見て、`staging/`・`tombstone/` の下が空、`indexes/`・`control/` に `*.tmp` と孤立した写しが無く、T5〜T9 の directory が無いことを確かめる。正常な entry の receipt と content の bytes が sweep の前と同じ。T11・T12 の `control/` の物は file が無くなる | S3 | 不合格: rename した tombstone の分を引いて 0 と報告する（AC4 が殺す）。正常な entry も隔離して `UsedBytes` を合わせる |
| AC4 | (a) 削除の lease を別の process が持つ（test は `ContentRevisionGate` の process の中の台帳を通さずに `RevisionProcessLease.AcquireRead` を直接取り、OS の lease だけを持つ別の process と同じ状態を作る。前例は `ContentRevisionGateTests`） T5〜T7 の entry と、(b) 物理の削除が失敗する（read-only の file）T3・T5 で、sweep の結果に `DeferredBusy` / `DeleteFailed` があり、`UsedBytes`・`GarbageBytes` がその bytes を含む。(c) read-only の `control/*.tmp` は `Area = Control` の `DeleteFailed` で返り、取得は失敗しない。障害を外した後の次の sweep で AC3 の値になる。(d) sweep の 1 つの段の失敗（(b)）の後も、後の段（staging・写し・control）が片付く | S4、I6、I7 | 不合格: tombstone へ rename した時点で `GarbageBytes` から引く。1 つの段の失敗で後の段を止める |
| AC5 | (a) 登録の lease（`ContentRevisionGate.Reserve`）・読みの lease・別の process の lease（AC4 と同じ作り方）を持つ entry を、壊れ（T6・T7・T8）を入れて sweep・取得・`Clear`・`Verify` に当てても、directory が installed に残る。T7 は receipt が別の revision の名前を申告する entry で、lease はその path の entry に掛ける（申告された名前の側ではない）。`Clear` と `Verify` の結果は `DeferredBusy`。(b) 隔離の削除の lease を取った直後（test の hook）に receipt を正しい物に書き戻すと、lease の下の判定のやり直しで隔離されず、entry が残る。(c) 取得の修理の経路で、installer の再利用の検証の読みの lease を返してから削除の lease を取る（読みの lease を持ったままでは自分の削除が拒まれ `DeferredBusy` になることを、同じ fixture の `Repaired` が真になることで確かめる） | I1、S5 | 不合格: 壊れた receipt の自己申告（別の revision の名前）で lease を取って消す。lease の前の判定の結果だけで消す |
| AC6 | 修理で取り直した entry の content を 1 byte 変えると、`ValidateInstalled` が拒み、その entry の登録（予約の中の再検証）も拒まれて native の登録が始まらない（既存の `ContentUnitSessionTests.MismatchedIndexCopyOrReceipt_IsRejectedBeforeNativeRegistration` は receipt の書き換えだけを見るので、content の bytes の限定 test を足す）。正常な entry の `ValidateInstalled` は通り、1 回の呼び出しで `VerifyTree` を 1 回だけ走らせる（test だけが使う internal の通知 `ContentDeliveryFiles` の `VerifyTreeObserved` で数える） | I2 | 不合格: 0 回（検証を飛ばす）か 2 回。変えた byte を通す |
| AC7 | (a) 有効な entry の receipt・`transport.json`・content の file を `FileShare.None` で開いたまま sweep・取得・`Verify` を走らせても、その entry は残り、結果は `Undetermined`（取得は `ArrivalFailure`）。(b) content の下に junction（reparse point）を置いた entry も残り `Undetermined`。(c) receipt の `version` を 2 にした entry、`target` を別の値にした entry、manifest の `unityVersion` を別の値にした entry（receipt と digest は自己一致させる）、`control/` の未知の file も、sweep・取得・`Verify` で残る（entry は `Foreign`。`Clear` では消える）。(d) **別の** entry の content の下に junction がある cache で、`Inspect` は投げずに `UsageComplete` が真（junction を辿らず 0 と数える）、関係の無い取得が `Acquired`。同じ cache で、通常の追い出しが要る予算の取得を当てると、junction を含む entry と、junction の先に置いた sentinel の file が残り、他に安全な候補があればそれが回収されて `Acquired`、無ければ何も消さずに `BudgetUnsatisfied`（2 つの case）。**別の** entry の directory の列挙を拒む（現在の user に ListDirectory の Deny の ACL を付ける）cache で、`Inspect` は投げずに `UsageComplete` が偽、既に在る正常な entry の取得が `AlreadyInstalled`、新しい revision の取得が `UsageUnknown` の失敗（`ArrivalFailure`、何も消さない）、先読みの取得も何も消さずに失敗する。(e) `ContentCacheDamage` の単体 test で、inner に `OperationCanceledException`・`UnauthorizedAccessException`・共有違反の `IOException` を持つ `ContentDeliveryException`（code は `IntegrityMismatch`・`InvalidManifest`）が `Undetermined`、表に無い code と例外型が `Undetermined`、`FileNotFoundException` だけ（親の列挙で確かめていない）が `Undetermined` | I3 | 不合格: 共有違反の読みを破損として消す。新しい版の receipt を消す。包んだ側の code だけで確定する |
| AC8 | 同じ revision の名前で digest の違う entry が在る時、(a) その entry が正しい場合と、(b) receipt と `transport.json` は自己一致するが content の file が壊れている場合の両方で、その名前の取得は `ArrivalDigestConflict` で終わり、entry の receipt と bytes が変わらない。installer を直接呼んでも（到着点の観測を経ない）entry は残り `InstallConflict`。(b) の entry は `Verify` で `Quarantined` になる | I4 | 不合格: installer の再検証の `IntegrityMismatch` を破損と読んで消す。payload の壊れた別 digest の entry を取得が置き換える |
| AC9 | 先読みの取得（`Evict = false`）を T5〜T9 の対象と、T6 の別の entry の在る cache に当てても、installed の directory の集合が変わらない。先読みは失敗し、続く要求の取得が対象を直す（`ContentUnitSupply` の経路で） | I5 | 不合格: 先読みが壊れた対象を隔離する |
| AC10 | §2.2 の I7 の切れ目ごとに、その時点の disk の状態を fixture で明示して作る（install: staging の directory だけ・印だけ・印と file の一部・receipt まで。削除: tombstone の directory だけ・印だけ・印と rename 済みの payload・payload の一部・印だけ残った物。写し: `*.tmp` だけ・`*.tmp` と旧い写し。最後の単位の追い出しの後に写しが残った物。`known-good.json.*.tmp`）。rename の失敗は `MoveDirectory` の差し替えで作る。各 case で、次の sweep の後に AC3 の値になり、関係の無い取得が `Acquired` になる | I7 | 不合格: 印を書く前の staging が残る。receipt まで書いた staging を完成した entry と読む |
| AC11 | `Clear` の後、使用中でない entry（`Foreign` を含む）・staging・tombstone・写しが 0 件、使用中の entry と、その revision の写しが残る。`Verify` は T8・T9 を `Quarantined`、有効な entry を `Valid` にする。取消の済んだ token を渡した `Verify`・`Clear` は entry を 1 つも消さず、全て `Undetermined` で返す。途中の取消（test の hook で 1 つ目の entry を処理した後に token を取り消す）では、処理した entry の結果は実際の結果、未着手の entry とその写しは残り `Undetermined`。全ての entry が正常な cache の `Verify` は全て `Valid` で、1 つも消さない。`Clear` は名前が `Segment` を通らない directory と reparse point を含む entry を消さずに `Undetermined` で返す | S5 | 不合格: `Clear` が使用中の entry の写しまで消し、登録中の revision の索引が読めなくなる |
| AC12 | 実機の case E（§5 の検証経路）で、`Season_Spring` の単位の file を 1 つ消した cache から Play を押し、操作なしに季節の Stable に入る。E3 の時点で記録した Editor log の長さより後の行だけを読み、(1) `kind=Request` で `Season_Spring` を含む supply の行が `repaired=1` で、`deliveredBytes` が取得元の索引の `Season_Spring` の content の bytes に等しく、(2) `kind=Prefetch` で `Season_Spring` の行は無いか、`state=Failed` か `repaired=0`。Play の後、消した file が取得元と同じ SHA-256 で在る | S6、I5 | 不合格: 季節に入れない（今の `ArrivalFailure`）。先読みが直して要求の `repaired=0`。E2 の行を E4 の証拠に使う |
| AC13 | SampleGame の候補の選択で、pin がある時に `Inspect` が失敗すると、理由の文に pin の行（`ContentPinRead.Describe()`）が入る | 上位の計画 §6.3 の移送の入力 | 不合格: 今どおり「cannot be read」だけ |
| AC15 | (a) 有効な `known-good.json`（正常な entry を 1 つ守る）を `FileShare.None` で開いたまま、予算を超える取得を当てると、正常な entry は 1 つも消えず `BudgetUnsatisfied`（ごみは片付く）。(b) 同じ状態で、空き容量に入る取得は `Acquired`。(c) 同じ状態と、`version` 2 の `known-good.json` で、`MarkKnownGood` は失敗し、`known-good.json` の bytes が変わらない。(d) 確定した破損の `known-good.json` は sweep の (5) が消し、`MarkKnownGood` は書ける | I8 | 不合格: 読めない記録を空の保護として通常の追い出しへ渡す。`MarkKnownGood` が読めない記録を上書きする |
| AC14 | sweep を走らせた操作の後、`Inspect().LastSweep` の UTC がその操作の前後の時刻の間にあり、結果の件数がその操作の返した結果の件数に等しい。中身の壊れた `last-sweep.json`（確定した破損）は次の sweep が消して書き直し、書けない（read-only の）`last-sweep.json` でも sweep と取得は失敗しない | S5、I7 | 不合格: 記録が書けないと取得が失敗する。`LastSweep` が前の操作の値のまま |

誤った実装が GO になる反例と、それを殺す AC: 壊れた entry を見ないで S1 を通す（AC2・AC3）。使用中を含めて全部消して S3 を通す（AC5）。読めなかった物を全て破損として消して S2 を通す（AC7）。rename の時点で容量を返したと数える（AC4）。修理を installer の再検証の失敗全般に掛ける（AC8）。先読みにも修理を掛ける（AC9）。再利用の検証の重複を除く時に検証を消す（AC6）。新しい版の OSM の receipt を壊れとして消す（AC7）。隔離の lease を壊れた receipt の値で作る（AC5）。今回の取得と関係の無い正常な entry を消す（AC1・AC3）。測れない使用量を 0 と数える（AC7 (e)）。読めない保護の記録を空として扱う（AC15）。`Clear` が lease を取らない（AC5）。payload の壊れた別 digest の entry を取得が置き換える（AC8）。reparse point・取消・包んだ例外を破損と読む（AC7）。sweep の 1 つの段の失敗で残りの段を止める（AC4）。実機で先読みが直す・前の Play の log を拾う（AC12）。

### 2.4 ここでは答えない問いと所有する後続スライス

- 追い出しの順（根・最終利用・投機の印）、`known-good.json` を根に作り替えること、予算の置き場、合間の回収（`Trim`）、先読みの保証の置き換え（S4-4b-6 の I2）と組の途中の失敗の片付け: S4-3c-3（`CONTENT_CACHE_STRATEGY.md` §6.1）。
- 検証の省略（指紋）と費用の測定: S4-3c-4（同）。
- cache root の lock を狭めること、取得の途中でも読める観測の読み、別の process との競りの保証、`Verify` の全 hash の間も他の取得を止めない形（entry ごとの区間）: lock を狭める行（S4-4b-10 の前提。同 §6.1）。
- 同じ cache root を別の path の文字列（8.3 の短い名前、alias）で開いた process の間の lease の同一（cache root の実体を一意に表す path を求め、lease の key に使うこと）: 同じく lock を狭める行（別の process との競りの入力。A2 の反証レビューが示した順序を渡す。今の追い出しにも同じ穴がある）。
- UI と明示の操作の menu、隔離と回収の log の 1 行の形の整理: S5（同 §9.3）。
- 索引の写しの path の規則の重複（U11 の (ay)・(an)）: 今の受領先のまま（同 §6.3）。

### 2.5 担当が決めた設計（A1）

上位の計画 §13 の「S4-3c-2 の A1 へ渡す入力」と §12 の未確認に答える。どれも D-1 の採用の範囲の中の技術的判断である。

- **A1-1 破損の判定を 1 か所の policy にする。** internal の `ContentCacheDamage`（新しい file）が、(a) 例外（inner を辿る）を `Confirmed`・`Undetermined` に分け、(b) receipt の値を置き場の path と任意の期待の digest に照らして `Valid`・`Confirmed`・`Foreign`・`IdentityCollision` に分け、(c) `control/` の記録の読みを `Valid`・`Confirmed`・`Undetermined`・`Foreign` に分ける。今 receipt を判定している `ContentCacheStore.ValidateReceipt`・verifier の receipt の照合（`InstalledRevisionVerifier.cs:78`〜`:83`）・`ReadPinFile` は、この分類を使う形に変える（verifier は receipt の不一致を `IntegrityMismatch` にまとめず、衝突・別の版・破損を分けて投げる。§5 の表の `IntegrityMismatch → Confirmed` は content の検証の段の失敗に限る）。判定の材料にするため、`ContentDeliveryFiles.ReadJson` は I/O の失敗を `IoFailure`（inner に元の例外）で、構文と欄の誤りを `InvalidManifest` で投げ分ける。`NormalizeFailures` も inner を保つ。「無い」の確定は親の列挙で確かめる（§2.1）。今の code との対応: `CorruptOrUnverified` を `ConfirmedCorrupt` と `Unverified` に分ける。`CacheUnreadable` は `Undetermined` のまま。`DifferentDigest` は identity の衝突のまま。
- **A1-2 削除の lease は path から同定する。** 隔離は lease の identity を置き場の path から作る（§2.1）。store が受ける target は 1 つだけなので、有効な entry の lease と同じ key になる。directory の名前が `ContentManifestValidation.Segment` を通らない entry と、`installed/<set>` の直下の file など、同定できない物は消さずに `Undetermined` で返す（`GarbageBytes` に数える）。
- **A1-3 判定と隔離は store の 2 つの internal の関数に置き、どちらも transaction の中で呼ぶ。** `ClassifyInstalledUnsafe(set, revision, expectedDigest?)` が 1 つの entry を `Valid`（検証済みの manifest を返す）・`Confirmed`・`Undetermined`・`Foreign`・`IdentityCollision` に分け、`QuarantineUnsafe(entryPath, mode, expectedDigest?)` が §2.1 の 3 つの mode（`Structural`・`Verified`・`Explicit`）で、lease の下で判定をやり直して隔離する。呼び手は 4 つ: sweep の (3)（`Structural`。期待の digest なし。hash しない構造の判定だけ）、`Verify`（`Verified`。期待なし。それ自身の receipt の digest で全 hash）、`Clear`（`Explicit`）、installer の `Directory.Exists(final)` の枝（`Verified`。期待の digest あり）。installer は orchestration だけを持つ: `Valid` なら今どおり `AlreadyInstalled`、`Confirmed` かつ `request.Evict` が真なら隔離して同じ transaction の中で install へ進み、`IdentityCollision` なら今どおり `InstallConflict`（I4）、それ以外は今どおり失敗。調停の到着点の観測も `ValidateInstalled` を通して同じ判定を使い、`ConfirmedCorrupt` かつ `Evict` が真の時だけ段 3 へ進む（`ForArrival` が観測と `Evict` を受ける）。観測は隔離しない（観測と隔離の間の lock の無い窓で判定を使わない）。修理は 1 回の取得に 1 回で、取り直しの失敗は今の段 3 の規則で終える。S4-3c-4 が検証を省く時に触るのは `ClassifyInstalledUnsafe` の 1 か所になる。
- **A1-4 `Evict` を「installed を変えてよいか」の 1 つの switch にする。** internal の `Evict` が偽の取得（先読み）は、追い出し・sweep の (3)(4)(5)・修理のどれもしない。`known-good.json` も読まない（何も消さないので要らない）。壊れた receipt でも投げない。
- **A1-5 staging と tombstone は置き場の所有で消す。** root の包含と reparse point の検査を通れば、印の有無で分けない。印の読める tombstone は今どおり元の path の削除の lease を取ってから消し、印の読めない tombstone は lease 無しで消す（I1 の (d)）。tombstone の印の検証から digest の必須を外す（隔離した entry の digest は分からないことがある）。撤去の条件: lock を狭める行が install の transaction を外す時に、staging の生存の lock に置き換える（上位の計画 §6.2）。
- **A1-6 `RejectRequestedTombstone` を外す。** 残った tombstone は `tombstone/<guid>` に在り、元の `installed/` の path とは別の置き場なので、同じ identity を取り直しても bytes が混ざらない。tombstone の片付けが取る lease は元の path なので、取り直した entry が登録中なら片付けが `DeferredBusy` で待つ（tombstone の中だけを消すので、取り直した entry には触れない）。規則を残すと、物理の削除が失敗した 1 つの tombstone がその identity の取り直しを止め続ける（G3）。
- **A1-7 再利用の検証は 1 回の hash。** `InstalledRevisionVerifier` に、検証の結果と読んだ manifest の組を返す internal の overload を足し、`ClassifyInstalledUnsafe`（と `ValidateInstalledUnsafe`）はそれを使う。`VerifiedInstalledRevision` の形は変えない（起動と session が保持する値に file の一覧を乗せない）。`ReadValidatedManifestInsideLease` の他の呼び手は変えない。
- **A1-8 `known-good.json` の読みで止めないが、読めない保護を空にしない。** 読み手（`ReadPinFile`）は A1-1 (c) の分類を返し、sweep の (5) はそれを使うだけにする（判定を 2 か所に書かない）。確定した破損は sweep の (5) が消し（壊れた記録は保護の意思を表さない）、保護は空になる。判定できない・別の版の時は消さず、その回の確保は「全ての正常な entry が保護されている」として扱う（I8。ごみの片付けと空き容量の中の取得は続き、追い出しが要れば `BudgetUnsatisfied`）。`MarkKnownGood` は判定できない・別の版の記録の時に `InstallConflict` で失敗し、記録を書き換えない。これは S4-3c-3 の根の新設ではなく、今の保護の退行を防ぐ扱いである。S4-3c-3 が `control/` に記録を足す時も、読み手が分類を返す同じ形にする。
- **A1-9 写しのごみ。** sweep の (4) は `indexes/<set>/` の下で、installed の単位が 0 の revision の `<revision>.json` と `<revision>.units`、と全ての `*.tmp` を消す。単位でない revision（目的 build）の写しは今は無いので対象外の形は作らない。
- **A1-10 公開の口**（型と欄の全て。§3 の公開面と同じ）:
  - `ContentCacheStore.Clear(CancellationToken)` → `IReadOnlyList<ContentDeleteResult>`、`ContentCacheStore.Verify(CancellationToken)` → `IReadOnlyList<ContentVerifyResult>`。どちらも transaction を操作の全体で持つ（その間の他の取得は `Busy`。13 章に S5 の制約として書く）。取消は entry の間で見る。
  - `ContentDeleteStatus` の末尾に `Undetermined`・`Foreign` を足す（既存の値の順を変えない）。
  - `ContentDeleteResult` に `Area`（新しい public の enum `ContentCacheArea`: `Installed`・`Staging`・`Tombstone`・`Index`・`Control`）、`ContentSet`（無ければ空）、`Path`（root からの相対 path）を足す。`Key` は今の意味（revision の名前か directory）のまま残す。
  - 新しい public の型 `ContentVerifyResult`（`ContentSet`・`Revision`・`Path`・`Status`・`Reason`）と enum `ContentVerifyStatus`（`Valid`・`Quarantined`・`DeferredBusy`・`Undetermined`・`Foreign`・`DeleteFailed`）。
  - `ContentCacheSnapshot` に `UnverifiedPaths`（判定できない）、`ForeignPaths`（別の版）、`UsedBytes`、`GarbageBytes`、`LastSweep`（新しい public の型 `ContentCacheSweepRecord`: `Utc` と `Results`（`IReadOnlyList<ContentDeleteResult>`）。記録が無い・読めない時は null）を足し、`CorruptPaths` は確定した破損だけにする。
  - `ContentAcquisitionResult` に `Repaired`（bool）を足す。
  - `ContentCacheSnapshot` に `UsageComplete`（bool）を足す（§2.1 の「測れない使用量」）。`ContentDeliveryFailureCode` の末尾に `UsageUnknown` を足す（既存の値の順を変えない。取得の調停は install の失敗の code で振り分けないので、段の規則は変わらず到着点の側の失敗になる）。
  - test だけが使う internal の通知: `ContentDeliveryFiles.VerifyTreeObserved`（`VerifyTree` の 1 回ごと）、隔離の削除の lease を取った直後の通知、`Verify`・`Clear` の entry を 1 つ処理した後の通知。製品の口は渡さない。
  - `Evict`・`MarkKnownGood`・`Inspect` の形は変えない（`Evict` は sweep を含む）。sweep を単独で呼ぶ public の口は作らない（呼び手が無い。合間の回収は S4-3c-3 の `Trim`）。
- **A1-11 最後の sweep の結果は `control/last-sweep.json` に置く。** 失っても作り直せる写しで、書けなくても sweep と取得を失敗にしない。`Inspect` が読み、確定した破損なら sweep の (5) が消す。
- **A1-12 取得の途中でも読める観測の読みは足さない。** lock を取らずに読む値の一貫性は、lock を狭める行が install の区間を変える時に一緒に決める方が、2 度作らずに済む。それまで `Inspect` が取得の間に `Busy` になりうることを S5 の制約として 13 章に書く。
- **A1-13 log。** Runtime の store は logger を持たないので、隔離は結果（`ContentDeleteResult`、取得の `Diagnostics` の 1 行と `Repaired`）で返す。単位の供給の終わりの log の 1 行（`[ContentUnits] supply …`）に `repaired=<組の中の修理した単位の数>` を足す（既存の log の行に欄を 1 つ足すだけで、新しい log を作らない）。
- **A1-14 SampleGame の理由の文。** `PlayEntryCandidates.Select` の `Inspect` の失敗の文に、pin がある時は `pinned.Describe()` を前に付ける。`ResolvePlayerBase` は pin を受けないので変えない。`CorruptPaths` に加えて、set の下の `UnverifiedPaths` を「Unreadable receipt: …」、`ForeignPaths` を「Receipt from another OSM version: …」の行として理由に足す。
- **A1-15 cache root の path の alias は扱わない。** 8.3 の短い名前などで同じ実体を別の cache root として開いた process の間の lease の同一は、今の追い出しにも在る穴で、このスライスの変更が作る物ではない。直すには cache root の実体の path（`GetFinalPathNameByHandle` など）を lease の key に使う変更が要り、登録・読み・削除の全ての lease の key を変える（lock と process の調停の設計）。lock を狭める行の「別の process との競り」の入力へ送り、I1 の範囲を §2.1 の「cache root の path」と書く。保証を今より弱めるものではない（今も同じ key で追い出す）。
- **A1-16 file の分け方。** 自動の片付け（sweep・判定・隔離・`last-sweep.json`）は `ContentCacheStore.Sweep.cs`、明示の操作（`Clear`・`Verify`）は `ContentCacheStore.Maintenance.cs` の partial に置く。前者は S4-3c-3 の `Trim` と保持の規則で、後者は S5 の menu・取消・進捗で変わる。

### 2.6 異常の検出と正常の識別（答え分け）

製品と判定 C の両方が、正常を正常、異常を異常、分からない物を分からないと答え分けられるかを、軸ごとに書く。観測の口は base の code で在ることを確かめた物か、§2.5 で足すと決めた物だけを書く。

| 軸 | 正常と答える根拠 | 異常と答える根拠 | 分からないの扱い | 観測の口 |
|---|---|---|---|---|
| 製品: 1 つの entry の判定 | `Valid` は全 hash を含む全ての段を通った時だけ（§2.1「正常」）。sweep の構造の判定を通っただけの entry は正常と言わない | `Confirmed` は bytes を読み切った上の不一致か、列挙で確かめた不在だけ | `Undetermined`・`Foreign` に倒す。消さず、使わない（使う時は再利用の検証が `Valid` を要る） | `ClassifyInstalledUnsafe` の戻り値、`Verify` の結果、`Inspect` の 3 つの path の一覧 |
| 製品: 使用量 | `UsageComplete` が真の時だけ `UsedBytes` を正確な値と言う | — | `UsageComplete` が偽。新しい予約は `UsageUnknown`、0 と数えない | `Inspect` の 2 つの欄 |
| 製品: 保護の意思 | `known-good.json` が `Valid` の時だけ、その集合で保護する | 確定した破損は保護の意思を表さない（消す） | 判定できない・別の版は全ての正常な entry を保護する（I8） | `ReadPinFile` の分類 |
| 判定 C: offline の AC | §5 の表の test が XML に在り `Passed`。かつ正常の対照（AC1・AC3 の正常な entry、AC11 の全て正常な `Verify`、AC15 (b)）が通る（正常を消す実装を落とす） | §5 の誤った実装の patch（P1〜P17）を当てると名指しの test が赤になる（異常を見逃す実装を落とす） | 表・XML に無い test、`Passed` でない test、patch で赤にならない test は「示されていない」で NO-GO（GO と読まない） | XML の test 名と result、patch ごとの限定 run の XML |
| 判定 C: 実機の case E | E4 の範囲（E3 の log の長さより後）に `kind=Request` の `repaired=1` の行、季節の Stable の記録、E5 の SHA-256 の一致の全て | `repaired=0`（先読みが直した、または壊れを見なかった）、Stable が無い（今の code では `ArrivalFailure` で入れない）、SHA-256 の不一致 | 行・記録・file が無い、時刻の境界が取れない、driver の case が最後まで走らない時は「分からない」で NO-GO（再実行の判断は判定 C の規則） | driver の `driver.jsonl`、`base/` の Editor log、`evidence/` の probe の JSON |

- 「示されていない」と「誤っている」を混ぜない。前者は証拠の不足で、判定 C は取り直すか NO-GO にする。不合格の証拠（異常）が無いことを合格の証拠（正常）と読まない。
- 正常の対照は、誤った実装が「消しすぎ」で異常の検出を通す道を塞ぐ（例: 全部消せば AC3 の「ごみが 0」は通るが、AC1・AC3 の正常な entry の bytes の照合が落ちる）。異常の検出は、誤った実装が「見ない」で正常の対照を通す道を塞ぐ（例: 何も消さなければ AC1 は通るが、AC2・AC3 が落ちる）。どの AC もこの 2 つの組で読む。

- スライス分割の判断: 検討の契機は「独立した変更理由の混在」。片付け（sweep）・取得の修理・明示の口（`Clear`・`Verify`・状態）・再利用の検証の重複の除去・SampleGame の理由の文が入る。片付けと修理と明示の口は「何を消してよいか」の 1 つの判断（§2.1 の破損の区別）を共有し、分けると同じ判断を 2 つのスライスが別々に凍結する。重複の除去は修理と同じ枝（`ValidateInstalled`）を書き換えるので、上位の計画が同じスライスに置いた。SampleGame の文は 1 行で、cache が読めない時の利用者への説明という同じ変更理由。高リスクで独立に失敗しうる未知は、実機の case E の 1 つ（既存の S4-4b-6 の driver の写しで、操作の経路は既知）。**分割しない。**

- 判定定義: GO は、§2.2 の I1〜I8・S1〜S6 の全てが §2.3 の AC で示され（§5 の表の test が XML に在って `Passed`）、判定必須テストが通り、実機の case E の観測が AC12 の値に合う時。表の test が XML に無い・`Passed` でない AC は証拠不足で NO-GO。§5 の誤った実装の patch を当てた時に名指しの test が赤にならなければ、その AC は示されていない（NO-GO）。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録（Phase B の差し戻しの修正 1 巡目で記録。どれも合否を変えない読みの確定）:
  - R1（発見 C の §7）: AC14 の「結果の件数がその操作の返した結果の件数に等しい」は、`ContentDeleteResult` を返す操作（容量の確保・`Evict`・`Clear`）に当てる。`Verify` の `LastSweep.Results` は隔離と片付けの削除の結果（A1-10 が `Results` の型を `ContentDeleteResult` に固定したため。§6 の B 適応と同じ読み）。
  - R2（独立レビューの IR1-2 と §7 の未確認）: §2.1 の「分類できない物は判定できないに倒す」を、包まれていない例外にも当てる。`ContentCacheDamage.ClassifyFailure` が確定した破損にするのは、列挙で確かめた不在と、`ContentDeliveryException` の code（content の検証の段の不一致）だけで、包まれていない `FormatException`・`ArgumentException`・`InvalidDataException` は判定できない（構文の誤りを読んだ所は `InvalidManifest` に包んで投げるので、包みの無い物はどこで起きたか分からない）。1 つの entry の判定（`ClassifyInstalledUnsafe`）は型で選ばずに例外を捕まえてこの分類に渡す。
  - R3（独立レビューの IR1-1）: `control/` の記録が「無い」と読むのは、§2.1 の「無い」の確定と同じく親の列挙に名前が無い時だけ。`File.Exists` の偽（権限が足りない、属性が読めない、directory）は不在の根拠にしない。列挙できない時は判定できない（`known-good.json` は I8 のとおり全ての正常な entry を保護する）。 同じ読みを使用量の計測（§2.1 の「測れない使用量」）の置き場と部分木にも当てる（Phase D 前の外部レビューの EX-1。§6）。
  - R4（Phase D 前の外部レビューの EX-2 の補足）: 最後の単位の追い出しが同じ transaction で消す写し（`RemoveRevisionIndexIfLastUnitUnsafe`）も、§2.1 の「削除の前の安全の確認」を通す（後続の課題へ送らず、同じ境界に揃える）。理由: 片付けの (4) が同じ写しを `DeleteLeftover`（`SafeToDelete`）で消すので、同じ物の削除の規則を 2 つ持たない。変更は局所で、成り立たない写しは残り、次の片付けの (4) が `Undetermined` で報告する（§2.1 の「reparse point を含む物は自動では消さない」）。合否は変わらない。
- 本文へ転記した実装制約:
  - Unity 側の C# で `record` を使わない。新規・編集する `.cs` の先頭に `#nullable enable` を置く。
  - 破棄されうる `UnityEngine.Object` に `?.`・`??`・`is null` を使わない（このスライスの code は Unity の object を扱わない見込み）。
  - test で `Task.Delay`・`Thread.Sleep` を使わない。順序は hook と signal で作る。
  - 依存は Game → Framework の一方向。asmdef の参照を足さない（このスライスの変更は既存の asmdef の中で閉じる）。公開 API のログは `ILogger<T>` だが、このスライスは log の抽象を足さない（A1-13）。
  - `SceneState` に触れない。Update の登録に触れない。
  - path は `tools/path-budget.json`（repo 相対 150 文字）に従う。新しい file の path は既存の `Distribution/` の中に置く。
  - `Editor` の code を Runtime の asmdef に置かない（SampleGame の probe は `DependOnAll/Editor` の中）。
- 未決事項: なし

## 3. 責務マップ

| file | 責務 | 変更理由 | 所有・寿命 | 依存 | 公開面 | テスト境界 | 現在行数 → 予想 |
|---|---|---|---|---|---|---|---|
| `Runtime/BuildContent/Distribution/ContentCacheDamage.cs`（新規） | 例外（inner を辿る）・receipt の値・`control/` の記録の読みを分類する policy（A1-1） | 何を壊れと確定してよいか | 状態なし（static） | `ContentDeliveryException`、`ContentInstallReceipt`、`System.IO` の例外型 | internal | Unity なしの純粋な単体 test（例外と receipt の表） | 0 → 130 |
| `Runtime/BuildContent/Distribution/ContentCacheStore.Sweep.cs`（新規、partial） | sweep の (1)〜(5)、`ClassifyInstalledUnsafe`、`QuarantineUnsafe`（path から同定する隔離）、`last-sweep.json` | 自動で何を片付けてよいか・どう片付けるか | cache root（store の `_root`）。transaction の中だけ | `ContentCacheDamage`、`ContentRevisionGate`、`InstalledRevisionVerifier` | internal | 一時 directory の EditMode test | 0 → 280 |
| `Runtime/BuildContent/Distribution/ContentCacheStore.Maintenance.cs`（新規、partial） | `Clear`・`Verify`（取消を受ける） | 明示の操作の形（S5 の menu・取消・進捗） | 同上 | Sweep の internal の関数 | public: `Clear(CancellationToken)`・`Verify(CancellationToken)` | 同上 | 0 → 120 |
| `Runtime/BuildContent/Distribution/ContentCacheStore.cs` | 容量の確保（`MakeRoom`）、観測（`Inspect`）、`MarkKnownGood`、結果の型 | 容量の確保の規則と、観測の値 | 同上 | 上と同じ | A1-10 の型と欄の全て: `ContentDeleteStatus`（`Undetermined`・`Foreign`）、`ContentDeleteResult`（`Area`・`ContentSet`・`Path`）、`ContentCacheArea`、`ContentVerifyResult`、`ContentVerifyStatus`、`ContentCacheSweepRecord`、`ContentCacheSnapshot`（`UnverifiedPaths`・`ForeignPaths`・`UsedBytes`・`GarbageBytes`・`LastSweep`） | 同上 | 476 → 470（掃除の code を Sweep へ移し、型を足す） |
| `Runtime/BuildContent/Distribution/ContentCacheStore.Units.cs` | 写しの読み書き | 変えない（sweep の (4) が写しの置き場の関数を使うだけ） | — | — | — | — | 173 → 173 |
| `Runtime/BuildContent/Distribution/ContentInstaller.cs` | 1 回の install。`Directory.Exists(final)` の枝は判定の結果で分ける orchestration だけ（A1-3） | install の公開 | 1 回の呼び出し | store の `ClassifyInstalledUnsafe`・`QuarantineUnsafe` | 変えない | 既存の `ContentInstallerTests` | 187 → 200 |
| `Runtime/BuildContent/Distribution/InstalledRevisionVerifier.cs` | installed の検証。検証の結果と manifest の組を返す internal の overload（A1-7）。receipt の不一致を分類で投げ分ける | 再利用の検証の重複の除去、失敗の inner を保つ | 状態なし | `ContentCacheDamage` | internal（`VerifiedInstalledRevision` は変えない） | 既存の test | 139 → 155 |
| `Runtime/BuildContent/Distribution/ContentDeliveryFiles.cs` | JSON の読みの失敗の code を分ける | 判定の材料 | 状態なし | — | internal。影響先: Distribution の外の呼び手（`AbstractApplicationInitializer.cs:1354`、`ContentDirectorySession.cs:148`）の例外の code が変わる（今は code で分岐しない。既存の test の期待を確かめる） | `ContentCacheDamageTests` | 155 → 160 |
| `Runtime/BuildContent/Distribution/ContentAcquisition.cs` | 到着点の観測の分類、`Repaired` と診断 | 修理へ進む条件 | 1 回の取得 | `ContentCacheDamage` | `ContentAcquisitionResult.Repaired` | 既存の `ContentAcquisitionTests` | 372 → 395 |
| `Runtime/BuildContent/Distribution/ContentAcquisitionRules.cs` | `ForArrival(observation, evict)` | 段の規則 | 状態なし | — | internal | `ContentAcquisitionRulesTests` | 125 → 135 |
| `Runtime/BuildContent/Distribution/ContentTransportManifest.cs` | `ContentDeliveryFailureCode` の末尾に `UsageUnknown` | 失敗の code | — | — | public（値の追加だけ） | — | 235 → 236 |
| `Runtime/BuildContent/Distribution/ContentAcquisitionTypes.cs` | `Repaired` の欄 | 結果の形 | — | — | public | — | 207 → 212 |
| `Runtime/BuildContent/ContentUnitSupply.cs`・`ContentUnitSupplyRecords.cs` | 組の記録に修理の数、log の欄 | 観測の欄 | 供給の寿命 | — | internal | 既存の供給の test | 711 → 714、137 → 142 |
| `SampleGame/DependOnAll/Editor/Build/PlayEntryCandidates.cs` | 理由の文 | 利用者への説明 | — | — | internal | `PlayEntryCandidatesTests` | 333 → 340 |
| `SampleGame/DependOnAll/Editor/Verification/SampleGameUnitPlayProbe.cs` | 実機の case E の、cache の単位の file を 1 つ消す操作（故障の注入。class の doc に 1 文足す）と、file の SHA-256 の読み | 検証の観測と操作 | Editor の検証の間 | — | internal（eval から呼ぶ） | 実機の case だけ | 539 → 570 |
| `tools/s43c2-cache-repair.ps1`（新規） | 実機の case E の driver | 検証の手順 | run | `tools/Harness/Scenario.psm1` | — | `-DryRun` | 0 → 380（`tools/s44b6-samplegame-prefetch.ps1` の写し） |
| `unity/Assets/Docs/Architecture/13-resource-system.md` | 契約の文 | 契約の変更（実装と一緒に） | — | — | 公開文書 | `docs-audit` | 1083 → 1100 |

- 行数の警報: `ContentCacheStore.cs` は掃除を足すと 500 を超えるので、自動の片付けを `ContentCacheStore.Sweep.cs`、明示の操作を `ContentCacheStore.Maintenance.cs` の partial に分ける。分ける理由は行数ではなく変更理由（容量の確保の規則、自動の片付けの規則、明示の操作の形は、S4-3c-3 と S5 で別々に変わる。A1-16）。同じ `_root`・transaction・lease を使い、所有と寿命が同じなので、別の class にはせず partial にする（`ContentCacheStore.Units.cs` の前例）。判定の policy（`ContentCacheDamage`）は状態を持たず、Unity なしで表で test できるので別の file にする。`ContentUnitSupply.cs`（711）と `SampleGameUnitPlayProbe.cs`（539）は既に閾値を超えているが、足すのは数行の欄と probe の 1 操作で、変更理由（供給の記録、Play の検証の観測）が既存と同じなので分けない。
- 新しい中核ロジックの単体テスト: `ContentCacheDamage` は例外の表で、sweep は一時 directory の fixture で、Unity の Player も AssetDatabase も使わずに test できる。

## 4. 実装計画

- 変更対象: §3 の表の file と、test（§5）。
- 順序:
  1. `ContentCacheDamage` と `ReadJson`・`NormalizeFailures` の失敗の分け方、その単体 test。
  2. `ContentCacheStore.Sweep.cs`（sweep、判定、隔離、`last-sweep.json`）と `ContentCacheStore.Maintenance.cs`（`Clear`・`Verify`）と、`MakeRoom` の前段の置き換え（`CorruptPaths` の throw と `RejectRequestedTombstone` を外し、`evict` が偽なら (1)(2) だけ）、`ReadPinFile` の扱い、`Inspect` の欄。
  3. `InstalledRevisionVerifier.Verify` が manifest を返す形と `ValidateInstalled` の 1 回の hash。
  4. installer の修理の枝、調停の到着点の分類と `ForArrival`、`Repaired` と診断。
  5. 供給の記録と log の `repaired`、SampleGame の理由の文。
  6. 既存の test の期待の更新（下の表）と新しい test。
  7. 13 章の契約の書き換え（「破損 receipt や pin は… 削除を停止する」を新しい区別に、「tombstone は再登録できず」の後の取り直しの扱い、到着点の段（`:470` 付近）、「まだ保証しないこと」の staging・壊れた install・写しの掃除の項（`:396`・`:727`）を閉じ、`Inspect` が取得の間に `Busy` になりうることを S5 の制約として書く）。
  8. 実機の case E の probe の操作と driver（`tools/s44b6-samplegame-prefetch.ps1` を写し、E2 の後に Play を止め、probe で単位の file を消し、E3 で Play を押し直す）。
- 期待が変わる既存の test（上位の計画 §7 の K3）:

| test | 今の期待 | 新しい期待 |
|---|---|---|
| `OneStarMaker.Tests.BuildContent.Distribution.ContentDeliveryFailureMatrixTests.CorruptReceipt_StopsEvictionInsteadOfBecomingADeleteCandidate` | `Evict(0)` が `InstallConflict` | 壊れた entry を隔離して `Deleted`（名前と期待を変える。AC1・AC3） |
| `OneStarMaker.Tests.BuildContent.Distribution.ContentAcquisitionRulesTests`（`CorruptOrUnverified` → `ArrivalFailure` の case） | `End/ArrivalFailure` | `ConfirmedCorrupt` は `Evict` 真で `Proceed`・偽で `End/ArrivalFailure`、`Unverified` は `End/ArrivalFailure` |
| `OneStarMaker.Tests.BuildContent.Distribution.ContentAcquisitionTests.CorruptReceiptOfTheTarget_IsTheCacheSide` | `ArrivalFailure` | `Acquired` と `Repaired`（AC2） |
| `OneStarMaker.Tests.BuildContent.Distribution.ContentAcquisitionTests.CorruptKnownGood_IsTheCacheSideAndOtherOriginsAreNotTried` | `ArrivalFailure` | sweep の (5) が消して `Acquired`（AC1） |

  他の既存の test が新しい規則で赤になったら、Phase B はそれが上の 4 件と同じ規則の変更（§2.1・§2.5 の決定の直接の帰結）かを確かめ、そうなら期待を直して §6 に列挙する。そうでなければ Phase A へ戻す。
- Phase B から Phase A へ差し戻す条件: §3 に無い公開 API・状態・asmdef の参照が要る。§2.1 の区別で決まらない失敗の分類が要る（例: `ContentCacheDamage` の表に無い例外型が、隔離するか否かの答えを変える）。先読みの経路が写しを書く・修理へ進む経路が見つかる（I5 の前提が崩れる）。登録の予約の中の再検証を変えないと AC6 が成り立たない。
- 対象外を維持する方法: `ContentEvictionPolicy` を変えない（diff に出れば違反）。`known-good.json` の形と `MarkKnownGood` を変えない。`ContentUnitSupply` の `_speculative`・`_acquireOrder` を変えない。lock の取り方（`AcquireTransaction` の区間）を変えない。

## 5. テストとレビュー計画

- 単体テスト: `ContentCacheDamage` の表。例外: 親の列挙で確かめた不在 → `Confirmed`、例外だけの `FileNotFoundException`・`DirectoryNotFoundException` → `Undetermined`、HResult 32・33 の `IOException`・`UnauthorizedAccessException`・その他の `IOException`・`OperationCanceledException` → `Undetermined`（`ContentDeliveryException` の inner に在っても同じ）、content の検証の段の `InvalidManifest`・`IntegrityMismatch`・`MissingFile`（inner が I/O でない） → `Confirmed`、reparse point → `Undetermined`、`Busy`・`LockUnavailable`・表に無い code と例外型 → `Undetermined`。receipt: `version` 2・未知の target → `Foreign`、manifest の `CompatibilityMismatch`・`TargetMismatch` → `Foreign`、`version` 0・欄の欠け・置き場の不一致 → `Confirmed`、自己一致を通り期待の digest と違う → `IdentityCollision`。`control/` の記録: 同じ規則と、未知の file 名 → `Foreign`。
- AC と test の完全名（Phase B が書く。名前は担当が変えてよいが、表を同じ commit で更新する。表・XML に無い・`Passed` でない小項目は証拠不足）:

| AC | test |
|---|---|
| AC1 | `OneStarMaker.Tests.BuildContent.Distribution.ContentCacheSweepTests.UnrelatedAcquisition_Succeeds`（T1〜T12 の TestCase） |
| AC2 | `…ContentCacheRepairTests.DamagedRevision_IsAcquiredInOneCall`（T5〜T9）、`…ContentCacheRepairTests.RevisionOfLeftover_IsAcquiredInOneCall`（T3・T4・T10）、`…ContentCacheRepairTests.UndeletableTombstoneOfTheSameIdentity_DoesNotBlockTheAcquisition` |
| AC3 | `…ContentCacheSweepTests.OneSweep_LeavesNoGarbage`（T1〜T7・T10〜T12）、`…ContentCacheMaintenanceTests.OneVerify_LeavesNoGarbage`（T8・T9） |
| AC4 | `…ContentCacheSweepTests.HeldByAnotherProcess_IsReportedAndCountedThenSwept`、`…ContentCacheSweepTests.PhysicalDeleteFailure_IsCountedUntilNextSweep`、`…ContentCacheSweepTests.FailedSweepStage_DoesNotStopTheLaterStages`（(d) の段の例外。差し戻しの修正 2 巡目で足した） |
| AC5 | `…ContentCacheMaintenanceTests.LeasedEntry_SurvivesSweepRepairClearAndVerify`（登録・読み・別の process の lease × T6・T7・T8）、`…ContentCacheSweepTests.JudgementChangedUnderLease_IsNotQuarantined`、`…ContentCacheRepairTests.RepairReleasesTheReadLeaseBeforeDeleting` |
| AC6 | `…ContentCacheRepairTests.RepairedEntry_ChangedByte_IsRejectedByValidation`、`OneStarMaker.Tests.Editor.Build.Units.ContentUnitSessionTests.RepairedUnitChangedBeforeRegistration_IsRejectedBeforeNativeRegistration`、`…ContentUnitSessionTests.MismatchedIndexCopyOrReceipt_IsRejectedBeforeNativeRegistration`（既存）、`…ContentCacheRepairTests.ValidateInstalled_HashesOnceAndRejectsAChangedByte` |
| AC7 | `…ContentCacheSweepTests.TransientReadFailure_KeepsTheEntry`（receipt・transport・content の各 file）、`…ContentCacheSweepTests.ReparsePoint_KeepsTheEntry`、`…ContentCacheSweepTests.ForeignReceipt_KeepsTheEntryUntilClear`（`control/` の未知の file を含む）、`…ContentCacheDamageTests.WrappedAndUnknownFailures_AreUndetermined`、`…ContentCacheSweepTests.OtherEntryJunction_IsNotFollowedAndUsageIsComplete`、`…ContentCacheSweepTests.JunctionEntry_IsNeverAnEvictionCandidate`、`…ContentCacheSweepTests.OtherEntryUnlistable_UsageUnknownBlocksOnlyNewReservations`、`…ContentCacheSweepTests.UnknownFailureType_StaysInTheEntryJudgement`、`…ContentCacheSweepTests.UnknownFailureTypeInTheTree_IsUndetermined`（この 2 件は差し戻しの修正 1 巡目で足した。AC7 (e) の「表に無い例外型」を製品の経路で）、`…ContentCachePlaceTests.HiddenManagedArea_IsNotCountedAsEmpty`（`tombstone`・`indexes`）、`…ContentCachePlaceTests.HiddenInstalledSet_KeepsTheIndexCopies`、`…ContentCachePlaceTests.JunctionWritePlace_IsNotWrittenThrough`（`staging`・`installed`）、`…ContentCachePlaceTests.JunctionTombstonePlace_DoesNotMoveInstalledOut`、`…ContentCachePlaceTests.CopiesBehindAJunction_AreNotDeletedWithTheLastUnit`（この 5 件は Phase D 前の外部レビューの差し戻しの修正で足した。AC7 (d) の junction と列挙の拒否を、entry の中ではなく置き場そのものに当てる。I6 と書き込みの境界） |
| AC8 | `…ContentCacheRepairTests.IdentityCollision_IsNotReplaced`（正しい entry と payload の壊れた entry × 調停の経路と installer の直接の呼び出し） |
| AC9 | `OneStarMaker.Tests.Editor.Build.Units.ContentUnitPrefetchTests.Prefetch_DoesNotRepairAndTheRequestDoes`、`…ContentCacheRepairTests.EvictFalse_ChangesNoInstalledEntry`、`…ContentCacheRepairTests.EvictFalse_EndsAtTheArrivalWithoutReachingTheOrigin`（T5〜T9）、`…ContentAcquisitionRulesTests.Arrival`（既存。`ConfirmedCorrupt` と `evict` 偽の TestCase）（この 2 件は差し戻しの修正 2 巡目で足した。I5 の経路 (b) を調停の段で） |
| AC10 | `…ContentCacheSweepTests.CrashCut_IsConvergedByNextSweep`（I7 の切れ目の TestCase） |
| AC11 | `…ContentCacheMaintenanceTests.Clear_RemovesAllButLeased`、`…ContentCacheMaintenanceTests.Verify_QuarantinesContentDamage`、`…ContentCacheMaintenanceTests.CanceledToken_RemovesNothing`、`…ContentCacheMaintenanceTests.CanceledMidway_KeepsUntouchedEntries`、`…ContentCacheMaintenanceTests.VerifyOnHealthyCache_RemovesNothing`、`…ContentCacheMaintenanceTests.Clear_KeepsUnidentifiableAndReparseEntries` |
| AC12 | 実機の case E（下の検証経路） |
| AC13 | `SampleGame.Tests.Editor.Build.PlayEntryCandidatesTests.CacheUnreadableWithPin_NamesThePin` |
| AC14 | `…ContentCacheSweepTests.LastSweep_IsRecordedAndNeverFailsTheOperation` |
| AC15 | `…ContentCacheSweepTests.UnreadableKnownGood_ProtectsEveryValidEntry`、`…ContentCacheSweepTests.UnreadableKnownGood_IsNotOverwrittenByMarkKnownGood`、`…ContentCacheSweepTests.HiddenKnownGood_ProtectsEveryValidEntryAndIsNotOverwritten`（差し戻しの修正 1 巡目で足した。在るが `File.Exists` に見えない記録） |

- 判定 C が当てる誤った実装の patch（それぞれ名指しの test が赤になることを確かめる。patch は判定 C が凍結版の本文から書く）: (P1) `ContentCacheDamage` が全ての `IoFailure` を `Confirmed` にする → AC7。(P2) 隔離の lease を receipt の値で作る → AC5。(P3) installer の修理を receipt の digest を見ずに再検証の失敗全般に掛ける → AC8。(P4) `ForArrival` が `Evict` を見ない → AC9。(P5) sweep が tombstone へ rename した時点の bytes を `GarbageBytes` から引く → AC4。(P6) `ValidateInstalled` が `VerifyTree` を呼ばない → AC6。(P7) sweep の (1) を印の在る staging だけにする → AC1・AC3（T2）。(P8) `RejectRequestedTombstone` を残す → AC2（T3・T4）。(P9) reparse point を `Confirmed` にする → AC7。(P10) inner を辿らず、包んだ側の code だけで分類する → AC7。(P11) sweep の 1 つの段の例外で残りの段を止める → AC4。(P12) sweep が今回の取得と関係の無い正常な entry も隔離する → AC1・AC3。(P13) 判定できない `known-good.json` を空の保護として扱う → AC15。(P14) 測れない部分木を 0 bytes と数える → AC7 (d)。(P15) `Clear` が削除の lease を取らずに消す → AC5。(P16) 判定の順で木を期待の digest との比較より先に見て、payload の壊れた別 digest の entry を破損として置き換える → AC8 (b)。(P17) 通常の追い出しが計測の walk だけを見て、reparse point を含む entry を消す → AC7 (d)。(P18) 計測が `Exists` の偽を「無い」と読み、在るが属性の読めない置き場を 0 bytes・完全と数える → AC7 (d)（`HiddenManagedArea_IsNotCountedAsEmpty`）。(P19) installer が staging の置き場の確認（`RequireWritablePlace(staging)`）をしない → AC7 (d)（`JunctionWritePlace_IsNotWrittenThrough("staging")`）。(P20) installer が final の置き場の確認をしない → 同（`("installed")`）。(P21) `DeleteEntry` が tombstone の置き場の確認をしない → AC7 (d)（`JunctionTombstonePlace_DoesNotMoveInstalledOut`）。(P22) `RemoveRevisionIndexIfLastUnitUnsafe` が削除の前の安全の確認を通さずに写しを消す → AC7 (d)（`CopiesBehindAJunction_AreNotDeletedWithTheLastUnit`）。P18〜P22 は Phase D 前の外部レビューの差し戻しの修正で足した（それぞれ修正の 1 か所を戻す形）。P1〜P22 は全て判定必須で、参考の patch は無い。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.BuildContent.Distribution.ContentCache|OneStarMaker.Tests.BuildContent.Distribution.ContentInstallerTests|OneStarMaker.Tests.BuildContent.Distribution.ContentDeliveryFailureMatrixTests|OneStarMaker.Tests.BuildContent.Distribution.ContentAcquisition|OneStarMaker.Tests.BuildContent.Distribution.ContentOriginGuardTests|OneStarMaker.Tests.BuildContent.Distribution.ContentUnit|OneStarMaker.Tests.BuildContent.ContentRevisionGateTests|OneStarMaker.Tests.Editor.Build.Units.ContentUnitPrefetch|OneStarMaker.Tests.Editor.Build.Units.ContentUnitDemandTests|OneStarMaker.Tests.Editor.Build.Units.ContentUnitSessionTests|SampleGame.Tests.Editor.Build.PlayEntryCandidatesTests|SampleGame.Tests.Editor.Build.PlayEntryAcquisitionTransactionTests`。変えた型・member を参照する既存の test を検索で足してよい（C も根拠付きで変えてよい。受け入れ条件の追加ではない）。T1 の Unity 実行は、この filter を A3 で凍結するので Phase B が流してよい。
- 判定必須テスト: 全 EditMode 回帰（XML の failed 0、root の result `Passed`）、§5 の表の test が全て XML に在って `Passed`、誤った実装の patch P1〜P17 での名指しの test の赤（patch ごとに限定の filter。赤にならない patch がある AC は示されていない）、実機の case E。
- 全 EditMode 回帰の適用除外: なし
- 統合・Unity テスト: 実機の case E だけ。
- 操作・実行時・目視条件の検証経路（AC12）:
  - 担当: 動作確認は Phase B の session が出口で 1 回（判定の入力にはしない）。判定 C の実行担当が GO 候補 head で 1 回。
  - 環境・初期状態: この PC、検証用の checkout X（基盤が `<主の worktree の親>\osm-v\s43c2-X` を用意）、run ごとの空の cache root と取得元の root（基盤の外部 root）。pin の file は置かない。
  - 操作（driver `tools/s43c2-cache-repair.ps1`。case の列）: `E1` batch の Unity で `SampleGameUnitReleaseBatch.Run`（`spring-full`）を呼び、取得元へ単位の revision を出す（S4-4b-6 と同じ）。`E2E5` 窓のある Editor で、(E2) 空の cache から Play ボタンを押して Title まで進め、先読みの log が 2 行（`kind=Prefetch`）か失敗の行が出るまで待ち（上限 180 秒）、Title の開始を 1 回送って季節の Stable まで進め、ExitPlaymode で止める。(E3) probe で `installed/<set>/<revision>.u.Season_Spring/content` の下の file のうち path の順で最初の 1 つの path と SHA-256 を記録し、その file を消し、その時点の Editor log の bytes の長さを record に残す（E4 の観測はこの長さより後の行だけを読む）。(E4) もう一度 Play ボタンを押して Title まで、先読みの log を待ち、開始を 1 回送って季節の Stable まで進める。(E5) 消した path の file の在否と SHA-256 を probe で読み、記録器の全区間を退避して ExitPlaymode で止める。`Cleanup` 管理する file を戻す。
  - 観測と合否: (1) E4 で季節の Stable の記録がある。(2) E3 で記録した長さより後の Editor log に、`kind=Request` で `Season_Spring` を含む supply の行があり、`repaired=1`、`deliveredBytes` が E1 で取得元に出た索引（`<origin>/<revision>/index.json` を driver が `ConvertFrom-Json` で読む。製品の method を使わない）の `Season_Spring` の content の bytes に等しい。(3) E5 で消した path の file が在り、SHA-256 が E3 で記録した値に等しい。(4) 同じ範囲の `kind=Prefetch` で `Season_Spring` を含む行は、無いか、`state=Failed` か `repaired=0`（先読みが直した時は (2) を証拠にしない。合否に使う）。構造・値の検査だけで、画像は使わない。
  - 対象版・保存証拠: driver の `driver.jsonl`、`base/` の Editor log、`evidence/` の probe の JSON（E3・E5）と記録器の退避、取得元の索引の写し。判定 C の evidence bundle に入れ、C' は blind bundle で読む。
- 未知の操作経路の疎通: 新しい操作は probe の「cache の単位の file を 1 つ消す」だけで、file の削除は Editor の C# で行う（driver に削除の code を書かない基盤の規則に従う）。Play の押し直し（1 つの Editor で Play を 2 回）は S4-4b-6 の driver が行っていない。**未確認。初回確認は Phase B の動作確認**（理由: Unity の実行が要る。担当: Phase B の session。確認地点: 動作確認の E2E5。不成立なら、E4 を Editor の再起動の後の別の case に分ける形へ driver を直す。基盤は Editor の再起動を offline test でだけ示しているので、その場合は判定 C の前に動作確認で疎通を取る）。
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし（実機の case E は Editor の 1 run で、不可逆な操作を含まない）
- 判定 C の照合 script の方式: なし（照合は AC12 の 4 つの観測を判定 C が原記録から読む。値の導出の規則は上の「観測と合否」のとおりで、機械向けの期待値 file を作らない）
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、offline の .NET テスト（CI）。
- A0/A1 主担当・モデル・ベンダー: A0 は上位の計画（PR #254）。A1 は Anthropic（Claude Opus 5.5）。
- 独立レビュー・証拠の監査の担当・モデル・ベンダー: 未定（Phase C の開始の時に、Phase A〜C に関与していない系列を優先して選ぶ。Phase A の A2 で使った系列は §5.1 に記録する）。
- 独立性の推奨（別系列）を満たせない場合の記録: A2 の記録を §5.1 に書く。

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビュー（3 件、2026-12-09。互いの所見は渡していない。入力版: 固定 base `1c4a4c861c32bd49c7dad5c619f405c9593f52b8` の clean な detached checkout と、HANDOFF の A1 の copy sha256 `da2960c8a7892ae834c5ae78862c8653d3daf34e7236081c2534ffb03d7c4054`。3 件とも照合を通った）:
  - **R1 目的レビュー**（Anthropic、Claude Opus。起草と同じ model の別 session の subagent。独立性制約あり）。入力は §1 の目的と利用者の原文だけ（sha256 `d9c3cb17a3ed93a9f8f9197b47d44b8e10bf52423d614f103291efedb1b4b7be`）。続けて同じ担当に A0（`CONTENT_CACHE_STRATEGY.md` の指定の節だけ）を渡し、初稿を見ない代替構成を出させた（R1b）。目的レビューのやり直しが要る時のために、未関与の担当を 1 件残す。
  - **R2 アーキテクチャゲート**（Anthropic、Claude Opus。同じく別 session の subagent。独立性制約あり）。
  - **R3 不変条件の反証と、誤った実装が GO になる反例**（OpenAI、Codex CLI `gpt-5.6-luna`、effort medium。read-only の sandbox。計画対象は実装済みと仮定する枠を prompt に固定した）。
  - 同じ系列（Anthropic）の 2 件には共通の盲点がありうる。R3 は別系列。
- A3 統合担当・モデル: Anthropic、Claude Opus 5.5（A1 と同じ session）。
- A3 の採否（主担当が決めた。目的・利用者の 2 欄は変えていないので、目的レビューのやり直しは要らない）:

| 指摘 | 採否 | 反映先 | 理由 |
|---|---|---|---|
| R3-1（阻害）8.3 の短い名前で同じ cache root を開いた 2 つの process で、path の key が別になり I1 が破れる | 一部採用（範囲を明記して移送） | §2.1「cache root の path」、I1、§2.4、A1-15 | 順序は正しい。ただし今の追い出しも同じ key で lease を取るので、このスライスが作る穴ではなく、直すには全ての lease の key を変える（process の調停の設計）。I1 の範囲を書き、lock を狭める行の「別の process との競り」へ送る。保証を今より弱めない |
| R3-2 reparse point・取消・包んだ例外・未知の code・一時的な不在が AC で閉じていない | 採用 | §2.1、I3 の (f)〜(i)、AC7 (b)(d)、§5 の単体 test、P9・P10 | 分類できない物は判定できないに倒す既定と、inner を辿る規則を書いた。不在は親の列挙で確かめる（R1b の案と同じ） |
| R3-3 `control/` の bytes が容量の契約にあるか不明 | 採用（契約の外と明記） | §2.1「容量の対象」、AC4 (c) | 予算の数え方を変えない（`last-sweep.json` を毎回書くので、数えると既存の予算の test の値が揺れる）。消せなかった物は結果に残す |
| R3-4 AC10 が切れ目の状態を作るか不明 | 採用 | AC10、I7 | 切れ目ごとの disk の状態を列挙し、「一貫した状態」を S1〜S3 の観測値と定義した。kill の再現ではなく状態の fixture で作る（同じ状態になるので） |
| R3-5 関係の無い正常な entry の保持を AC が直接見ない | 採用 | AC1・AC3、P12 | |
| R3-6 AC12 の log の範囲が曖昧で、E2 の行を E4 の証拠に使える | 採用 | AC12、§5 の検証経路 | E3 の時点の log の長さを記録し、その後だけを読む。製品の log に run の id は足さない（範囲で足りる） |
| R3-7 AC12 が先読みの修理を合否に使わない | 採用 | AC12、§5 の検証経路 (4) | |
| R3-8 P1〜P8 が I3・I7 の誤りを殺さない | 一部採用 | §5 の P9〜P12 | 短い名前の patch は R3-1 と同じく範囲の外（番号を振らない。P13 以降は外部計画レビューで足した物） |
| R2-F1 receipt の値の判定が 4 か所に残り、1 か所の policy でない | 採用 | A1-1、§3 | `ContentCacheDamage` が receipt の値も分類し、verifier は receipt の不一致を投げ分ける |
| R2-F2 修理の判定が調停と installer の 2 経路にある | 採用 | A1-3、§3 | 判定を store の `ClassifyInstalledUnsafe` 1 つにし、installer は orchestration だけにした |
| R2-F3 新しい公開型が責務マップに無い | 採用 | A1-10、§3 | |
| R2-F4 `LastSweep` と `last-sweep.json` に AC が無い | 採用（第一案） | S5、AC14 | 観測の能力は削らない |
| R2-F5 `Verify`・`Clear` に取消が無く、全 hash の間 transaction を持つ | 一部採用 | A1-10、S5、AC11、§2.4 | 取消を足す。transaction を entry ごとに切る形は lock を狭める行へ送り、それまでの制約を 13 章に書く |
| R2-F6 `ContentDeleteResult.Key` の意味が混ざる | 採用 | A1-10 | `ContentSet` と `Path` を足し、`Key` は今の意味のまま残す |
| R2-F7 `Foreign` と判定できないが公開面で区別できない | 採用 | A1-10、A1-14 | |
| R2-F8 `Sweep.cs` に変更理由が 2 つ | 採用 | A1-16、§3 | |
| R2-F9 `known-good.json` の判定が 2 か所、`control/` の未知の file の扱い | 採用 | A1-8、§2.1 | |
| R2-F10 manifest を `VerifiedInstalledRevision` に持たせると寿命が変わる | 採用 | A1-7、§3 | |
| R2-F11 `ReadJson` の code の変更の影響先 | 採用 | §3 | |
| R2-F12 行番号の誤り | 採用 | §1、I4 | |
| R2-F13 probe の doc | 採用 | §3 | |
| R1 目的レビュー（保証 G1〜G10、作らない物 N1〜N10、文言の曖昧さ） | 突き合わせの結果、初稿に無い保証は無かった。N5（root の長い排他）は R2-F5 と同じ扱い。文言の曖昧さ（「半端」に他の process の取得の途中を含むか、取り直しの上限、取得元に届かない時）は、§2.1・I1 (c)・A1-3（1 回まで）・S2 の「障害が無い時」で答えている | — | 2 欄は変えない |
| R1b 代替構成: 隔離の直前に排他の lease の下で判定をやり直す | 採用 | §2.1「隔離」 | |
| R1b 代替構成: 判定の順（自己一致の後に期待と比べる） | 採用 | §2.1「identity の衝突」 | |
| R1b 代替構成: sweep が file の有無と size も見る（hash はしない） | 不採用 | — | 全ての容量の確保で manifest を読み全 file を stat する費用が増える（G7）。content の破損は取得と `Verify` で足りる。費用の判断は S4-3c-4 |
| R1b 代替構成: `Verify` の全 hash を transaction の外で行い、install の guid で照合する | 不採用（移送） | §2.4 | lock の区間を変える設計で、lock を狭める行が持つ。それまでは取消で抑える |
| R1b 代替構成: Editor の起動の後と Play の後に sweep を走らせる | 不採用 | — | 合間の回収は S4-3c-3 の範囲（上位の計画 §4） |
| R1b 代替構成: `evict` の bool を列挙に変える | 不採用 | — | internal の名前で、意味（A1-4）を書けば足りる |

- 影響する A2 観点の再レビューの要否: 要らない。変更は指摘への直接の反映で、新しい状態・依存・公開 API の追加は R2 が求めた型の列挙と、R2-F5 の取消の引数だけである。外部計画レビューが統合案の全体を読む。
- 照合の試行: 対象外（判定 C の照合 script を作らない）。

#### 外部計画レビュー 1 巡目（PR #255 のコメント、対象 `bd98c1ff`、2026-12-09）

レビューの結論は「境界を明文化し検証計画に反映すれば進めてよい」。owner は同時に、Phase C も含めて「異常の検出と、正常である事の識別が出来るか」を見直すよう求めた。その答えが §2.6 である。

| 指摘 | 採否 | 反映先 | 理由と、担当が決めた形 |
|---|---|---|---|
| P1-1 判定できない物の局所化が使用量の計測と到着点の観測に届いていない（`MeasureTree`・`Directories` が 1 件で全体を投げる。測れない物を 0 にすると I6 が壊れる） | 採用 | §2.1「測れない使用量」、I6 (d)(e)、S1、AC7 (d)、A1-10、§2.6 | reparse point は辿らず link 自身を 0 と数える（先の bytes は置き場の外にあり、物理の使用量として正しい）。列挙・属性の失敗は「不明」で、`UsageComplete` を偽にし、新しい予約だけを `UsageUnknown` で止める。予約の要らない再利用・観測・他の sweep の段は続ける |
| P1-2 読めない `known-good.json` を空の保護にするのは今の保護の退行。`MarkKnownGood` が上書きしうる | 採用 | I8（新設）、A1-8、AC15、P13 | 確定した破損（保護の意思を表さない）と、判定できない・別の版（意思を読めない）を分けた。後者は全ての正常な entry を保護し、`MarkKnownGood` は失敗して書き換えない |
| P1-3 隔離のやり直しの内容と `Clear` の削除の許可が同じ policy で明確でない。identity の衝突の順が混在。AC5 に T7 が無い。installer の読みの lease と削除の lease | 採用 | §2.1「隔離」の 3 つの mode と「identity の衝突」の順、A1-3、AC5 (a)(b)(c)、AC8 (b)、AC11、P15・P16 | 判定の順を「自己一致 → 期待との比較 → 木」に固定し、payload の壊れた別 digest の entry は衝突として置き換えない（上位の計画の方針どおり。`Verify`・`Clear` で消える）。`Clear` も lease・包含・reparse・名前を確かめ、同定できない物は残す。読みの lease は削除の lease の前に返す |
| P2 判定必須の patch が P1〜P8 だけ。途中の取消の test が無い | 採用 | §5 の判定必須テスト、AC11 | P1〜P16 を全て判定必須にした。途中の取消は test の通知で 1 つ目の entry の後に取り消す |

- 影響する A2 観点の再レビューの要否: 要らない。変更は外部レビューの指摘と owner の観点への直接の反映で、新しい公開の欄は `UsageComplete` と失敗の code `UsageUnknown` の 2 つ（どちらも値の追加）である。I8 は今の保護を保つ不変条件の明記で、設計の向きを変えない。外部計画レビューの 2 巡目が修正差分を読む。

#### 外部計画レビュー 2 巡目（PR #255 のコメント、対象 `2d58881c`、2026-12-09）

1 巡目の反映は全て支持され、凍結の前に局所的な 2 点が残った。どちらも採用した。

| 指摘 | 採否 | 反映先 | 理由と、担当が決めた形 |
|---|---|---|---|
| P1 計測の walk と削除の前の安全の確認を分ける（今の `MeasureTree` が通常の追い出しの安全の確認を兼ねている）。`CompatibilityMismatch` を自動で消さないことの確認 | 採用 | §2.1「計測と削除の安全の確認は別の契約」「別の版」、AC7 (c)(d)、§5 の単体 test、P17 | 通常の追い出しの候補も、削除の lease の下で reparse point と名前を確かめ、成り立たなければ飛ばす。`CompatibilityMismatch`・`TargetMismatch` は別の版として扱い、新しい分類は足さない |
| P2 P8 が緑になりうる fixture（旧規則は tombstone の掃除の後に走る）と、I2 の登録の境界の証拠 | 採用 | AC2、AC6、§5 の表 | 同じ identity の消せない tombstone を残したまま取得が通る fixture を足した。登録の境界は既存の receipt の test に、content の bytes を変えた限定 test を足す |

- 影響する A2 観点の再レビューの要否: 要らない（1 巡目と同じ理由。2 巡目の変更は削除の安全の確認の位置と、fixture・test の追加で、公開面を変えない）。

## 6. Phase B 実装結果

- 実装: §3 の責務マップのとおり。`ContentCacheDamage`（新規）、`ContentCacheStore.Sweep.cs`（新規。sweep の (1)〜(5)、`ClassifyInstalledUnsafe`、`QuarantineUnsafe`、計測の walk と削除の前の安全の確認、`last-sweep.json`）、`ContentCacheStore.Maintenance.cs`（新規。`Clear`・`Verify`）、`ContentCacheStore.cs`（`MakeRoom` の前段の置き換え、`Inspect` の欄、`ReadPinFile` の分類、通常の追い出しの安全の確認、A1-10 の公開型）、installer の修理の枝、調停の到着点の分類と `ForArrival(observation, evict)`、`Repaired` と診断、`ReadJson` の失敗の投げ分け、verifier の manifest を返す overload と receipt の投げ分け、供給の log の `repaired=`、SampleGame の理由の文、probe の故障の注入、driver `tools/s43c2-cache-repair.ps1`、13 章の契約の書き換え。§5 の表の test は全て表の名前で書いた（表は変えていない）。
- 期待を直した既存の test（§4 の 4 件と、同じ規則の変更の直接の帰結）:
  - §4 の表の 4 件: `CorruptReceipt_StopsEvictionInsteadOfBecomingADeleteCandidate` は名前を `CorruptReceipt_IsQuarantinedBySweepInsteadOfStoppingEviction` に変えて `Deleted` を期待、`ContentAcquisitionRulesTests.Arrival` は `ConfirmedCorrupt`（evict 真で Proceed・偽で ArrivalFailure）と `Unverified` の行に、`CorruptReceiptOfTheTarget_IsTheCacheSide` は `Acquired` と `Repaired`、`CorruptKnownGood_IsTheCacheSideAndOtherOriginsAreNotTried` は名前を `CorruptKnownGood_IsSweptAndTheTargetIsAcquired` に変えて `Acquired`。
  - `ContentAcquisitionRulesTests.EveryArrivalAndPreReadValueIsInTheTable`（観測の値の数 5 → 6。A1-1 の `CorruptOrUnverified` の分割）、`ContentAcquisitionRulesTests.InstallFailure_IsDecidedByEvidenceAndTheReRead_NotByTheCode`（code の数 13 → 14。A1-10 の `UsageUnknown`）。
  - `ContentDeliveryFailureMatrixTests.DeleteFailure_LeavesOwnedTombstoneAndNextEvictionRetriesCleanup`（残った tombstone が同じ identity の確保を `InstallConflict` で拒む期待 → 拒まず tombstone が残る。A1-6）。
  - `ContentInstallerTests.Install_ExistingRevisionDifferentDigest_LeavesFinalUnchanged`（installer の衝突の code `IntegrityMismatch` → `InstallConflict`。AC8・A1-3）。
  - `ContentUnitPrefetchReclaimOrderTests.UnitsTheRequestDidNotReach_StayPrefetched_AndAreReclaimedFirst`（要求の組を失敗させる手段に「group の content を壊す」を使っていたが、S2 の修理で成功に変わる。test の意図（要求が着かなかった単位を先に回収する）を保ち、失敗の手段を「group の content を排他で開いたまま要求する」（判定できない → `ArrivalFailure`）に替えた）。
  - `ContentUnitPrefetchTests` の log の 1 行の期待の組み立てに `repaired=` を足した（A1-13）。
- HANDOFF との差（B 適応。契約・責務配置は変えていない）:
  - `ContentCacheStore.cs` は 538 行（予想 470）。増えたのは A1-10 の公開型（`ContentVerifyResult`・`ContentCacheSweepRecord`・`ContentCacheSnapshot` の欄）の doc と、通常の追い出しの安全の確認（`EvictEntry`）。変更理由は §3 と同じなので分けていない。
  - `ClassifyInstalledUnsafe` に `verifyContent`（構造の判定か全 hash か）と `takeReadLease`（削除の lease の下で読みの lease を取らない）の 2 つの引数を足した（§2.1 の 3 つの mode を 1 つの関数で行うため）。
  - `ContentInstallResult` に internal の `Repaired`・`RepairReason` を足した（installer から調停へ修理を渡す内部の欄。公開面は §3 の `ContentAcquisitionResult.Repaired` だけ）。
  - reparse point の検出の失敗の inner に internal の印 `ContentReparsePointException`（`IOException` の派生）を置いた。外側の code は今のまま（既存の呼び手と test の期待を変えない）で、判定は inner を辿って判定できないに倒す（§2.1・I3 (f)）。
  - 隔離は写しを消さない（最後の単位の隔離で孤立した写しは同じ sweep の (4) か、`Verify`・`Clear` の最後の片付けが消す）。修理の直後に同じ revision を取り直すので、隔離の時点で写しを消すと取り直した単位の写しが無くなるため。
  - `Verify`・`Clear` は取消の無い時に最後に staging・tombstone・写し・control の段を行う（S3 の「1 回の `Verify` の後に `GarbageBytes` が 0」と S5 の「写しも消す」のため）。`last-sweep.json` には `Clear` は返した結果を、`Verify` は隔離と片付けの削除の結果を書く。
- 未実行: 全 EditMode 回帰、誤った実装の patch（P1〜P17）、実機の case E の判定の証拠（判定 C の担当）。
- T1（起点 filter は §5 のとおり。原記録は B の worktree の `TestResults/t1-run*`、git 管理外）:
  - run 1（実装の途中。新しい test を入れる前）: 361 件、失敗 5（上の期待を直した 5 件）。18.6 分（Library の無い worktree の初回 import を含む）。
  - run 2: test の compile error（`Exception.HResult` の setter）で 0.3 分で終わった。
  - run 3: `IdentityCollision_IsNotReplaced` の installer を直接呼ぶ case が `Assert.ThrowsAsync` の main thread の同期の待ちで止まり（test の書き方の欠陥）、自分の run の Unity と確かめて CIM で止めた（20.8 分。止めた note を同じ run の directory に置いた。証拠にしない）。test を `await` で受ける形に直した。
  - run 4: 569 件、Passed 565・失敗 4。失敗は test の欠陥 2 種（`EvictFalse_ChangesNoInstalledEntry` の T5〜T7 は、壊した後に別の entry を入れたので、その install の片付けが壊れた対象を先に隔離していた。`PhysicalDeleteFailure_IsCountedUntilNextSweep` は、再帰の削除が read-only の file の前の file を物理に消すので残りの bytes が sweep の前より少なく、製品の値（残った実の bytes）が正しかった）。16.2 分。
  - run 5（直した 2 つの test の限定 filter。製品の code は run 4 と同じ）: 6 件全て Passed、step `passed`・exit 0。0.85 分。
  - 機械検査: `pwsh tools/contract-audit.ps1`（errors 0）、`pwsh tools/docs-audit.ps1`（errors 0、警告 3 は既存の HANDOFF の検査 3）。Editor のコンパイルは T1 の batch の Unity で確かめた（compile error 0）。
- implementation head commit: `53166a2a`
- Phase B 担当・モデル・ベンダー: Anthropic、Claude Opus 5.5（Phase A の A1・A3 と同じ系列の別 session）。

### 動作確認

- 対象 head: `53166a2a`
- 条件ごとの実行担当・環境・実行したコマンド: AC12（実機の case E）を Phase B の session が 1 回。この PC、基盤が用意した検証用の checkout X（`osm-v/s43c2-X`、`53166a2a` の detached）、run ごとの外部 root（`<drive>\ovr\s43c2\opcheck1`）。`pwsh -NoProfile -File tools/s43c2-cache-repair.ps1 -RunId opcheck1 -Head 53166a2a`（`Start-Process` で切り離して起動）。
- 生の観測と保存先・状態（原記録は B の worktree の `TestResults/scenario/s43c2/opcheck1`。git 管理外、ローカル固定済み（未昇格）。B の観測なので判定の入力にしない）:
  - E1: `SampleGameUnitReleaseBatch.Run` が revision `20261209T020336592Z-6e186500ebbf4a7ca6ecbb51a2fb6cab` を出した（`last-unit-result.json` は `state=Released`、head と索引は 11:07:58 に書かれた）。その後 batch が log を書かずに CPU を使い続けた（既知の終了の stall と同じ症状）ので、自分の run の batch（親が driver の pwsh、command line が checkout X の project、作成が run の開始の後）と確かめて CIM の `Terminate` で止めた。基盤の記録は `exited`・終了コード 0・`forced` 偽と書く（Harness README のとおり外から止めた終了を区別しない）。止めた時刻・PID・確かめた値は `TestResults/opcheck/e1-stall-note.txt`。
  - E2: 空の cache から Play、入口の record は `state=EnteredPlay`、先読みの 2 行（`InGameScene`・`Season_Spring` が `Succeeded`）、開始を送って季節の Stable、ExitPlaymode で停止。
  - E3: probe が `…u.Season_Spring/content/044a2c5ccf375d4aeb46954c40796d8d.cf`（17484 bytes、SHA-256 `b479d208…28b5`）を消した（`deleted=true`）。その時点の Editor log の長さ 205490 bytes。
  - E4（E3 の長さより後の log）: 入口の record は `state=EnteredPlay`。`kind=Prefetch units=Season_Spring state=Failed … repaired=0`（理由は「Installed file set differs from the manifest」の `ArrivalFailure`）。`kind=Request units=Season_Spring state=Succeeded deliveredBytes=5375385 alreadyInstalled=0 repaired=1`。取得元の索引（E1 の `revision.json`）の `Season_Spring` の `contentBytes` は 5375385。`InGameSession`・`Spring_Cell_0_4` が Stable。
  - E5: 消した path の file が在り、17484 bytes、SHA-256 `b479d208…28b5`（E3 と同じ）。ExitPlaymode で停止、Editor は終了コード 0・強制なし、3 case とも checkout は元に戻った（`gitStatusSame`・`headSame`・`indexClean`）。
  - 未知の操作経路「1 つの Editor で Play を 2 回」は、上のとおり E2 の停止の後に E4 の Play が入口・取得・季節まで通った（初回確認）。
- 検証経路の期待と違う観測と、B への差し戻し: なし（AC12 の (1)〜(4) の観測は検証経路の期待と差が無い。合否は書かない）。
- `未実施` の条件と理由・担当: なし。

### 差し戻しの修正（1 巡目）

- 対象: 独立レビュー 1 巡目（§8）の阻害の指摘 2 件。implementation head `53166a2a` → `d230385a`。
- IR1-1（採る）: `ReadPinFile` は `File.Exists` の偽を不在と読んでいた。`control/` の記録の在否を親の列挙で確かめる `ControlRecordPresence`（在る・無い・列挙できない）に替え、列挙に名前が無い時だけ記録なし、列挙できない時は判定できない（I8 のとおり全ての正常な entry を保護、`MarkKnownGood` は `InstallConflict`）とした。読みの例外は型で選ばずに分類へ渡し、読みの間に消えたと列挙で確かめ直した時だけ記録なしにする（前の code は同じ所で `File.Exists` をもう 1 度使っていた）。`last-sweep.json` の読みも同じ形にした。決定記録 R3、13 章の「保護の記録」に 1 文。
- IR1-2（採る）: `ClassifyInstalledUnsafe` の 4 つの catch を型で選ばない形（`OutOfMemoryException` を除く）にし、例外を `ContentCacheDamage.ClassifyFailure` に渡す。合わせて `ClassifyFailure` は包まれていない `FormatException`・`ArgumentException`・`InvalidDataException` を判定できないにした（今まで確定した破損。§7 の未確認の項。決定記録 R2）。これで表に無い型の例外は 1 つの entry の判定に留まり、`Inspect` は `UnverifiedPaths`、sweep は消さず、取得は修理せずに `ArrivalFailure`、`Verify` は `Undetermined` を返す。`ReadJson`・`Execute` の catch は変えていない（`ReadJson` の他の呼び手の例外の型を変えず、`Execute` は entry の判定の外の操作の失敗を表すため。entry の判定が全ての例外を捕まえるので、判定の経路からは届かない）。
- 足した test（§5 の表に同じ commit で足した）: `ContentCacheSweepTests.HiddenKnownGood_ProtectsEveryValidEntryAndIsNotOverwritten`（file の属性と中身の読みの Deny と `control/` の列挙の Deny で `File.Exists` が偽になる前提を assert し、予算を超える取得が正常な entry を消さずに `BudgetUnsatisfied`、`MarkKnownGood` が `InstallConflict`、記録の bytes が同じ）、`UnknownFailureType_StaysInTheEntryJudgement`（receipt の読みから包まれない `InvalidOperationException`）、`UnknownFailureTypeInTheTree_IsUndetermined`（verifier の木の検証から同じ）。`ContentCacheDamageTests` の表の包まれていない `FormatException` を確定から判定できないへ移し、`ArgumentException`・`InvalidDataException` を足した。前の code では、1 件目は保護が空になって `ra` が追い出され、2・3 件目は `Inspect`・`Verify` が例外で落ちる（code を読んで確かめた。前の code に当てた run はしていない）。
- B 適応: test だけが使う internal の通知 `ContentDeliveryFiles.ReadJsonObserved`（`ReadJson` の 1 回ごとに読みの前に path で呼ぶ）を足した。A1-10 の「test だけが使う internal の通知」と同じ種類で、製品の口は渡さない。fixture に任意の権利の `Deny` と、付けた順の逆に外す `RemoveDenies` を足した（`DenyListing` はこれを使う）。
- §7 の M1（移送）は直していない（S5 のまま）。R1 は §2 の決定記録に書いた。
- 実機の動作確認は流していない: 修正は取得の経路の関数に在るが、変わるのは「前は捕まえずに投げた型の例外」と「在るが `File.Exists` に見えない・列挙できない `known-good.json`」の時だけで、case E の条件（pin の file なし、例外なし）の振る舞いは前と同じ（列挙で不在 → 空の保護）。判定 C が最終 head で case E を取る。
- T1（原記録は B の worktree の `TestResults/t1-run6`〜`t1-run8`、git 管理外。どれも `tools/Harness/watch-unity-run.ps1` 越し、強制の停止なし）:
  - run 6（§5 の起点 filter）: compile error（`ReadLastSweepFile` の局所変数名の衝突 CS0136）で 1.4 分で終わった。名前を直した。
  - run 7（同じ filter）: 572 件、Passed 571・失敗 1。16.5 分。失敗は `HiddenKnownGood_…` の最後の bytes の読みで、製品の assert（前提・保護・`InstallConflict`）は全て通った後、test の後始末が Deny を付けた順に外したため、`control/` の列挙の Deny が残る間に file の Deny に icacls が届かなかった（test の欠陥）。外す順を逆にした。
  - run 8（fixture を使う `OneStarMaker.Tests.BuildContent.Distribution.ContentCache` に限定。製品の code は run 7 と同じ）: 97 件全て Passed、step `passed`・exit 0。3.0 分。
- 機械検査: `pwsh tools/contract-audit.ps1`（errors 0、warnings 0）、`pwsh tools/docs-audit.ps1`（errors 0、警告 4 は既存の HANDOFF の検査 3。この HANDOFF の警告は §7・§8 が埋まったため）。Editor のコンパイルは run 7・8 の batch の Unity で確かめた（compile error 0）。
- Unity の実行: 3 回、合計 20.9 分。
- 担当・モデル: Anthropic、Claude Opus 5.5（B と同じ系列の別 session）。

### 差し戻しの修正（2 巡目）

- 対象: 判定 C（判断担当）の NO-GO（§7。誤った実装 P4・P11 で名指しの test が赤にならない）。前の implementation head `d230385a`。製品の code は変えていない（判定 C は製品の欠陥を見つけていない）。共有の fixture（`ContentCacheFixture`）・SetUp・runner も変えていない。AC の文と製品の契約は変えていない（新しい事実なし）。
- 足した test（§5 の表の AC9・AC4 の行に同じ commit で足した）:
  - AC9（I5 の経路 (b)）: `ContentCacheRepairTests.EvictFalse_EndsAtTheArrivalWithoutReachingTheOrigin`（T5〜T9）。installed を変えない取得（`Evict` 偽）が壊れた対象で `ArrivalFailure` になり、取得の結果の `Attempts` に段 3（`ContentAcquisitionStage.Fetch`）の記録が無く、`Repaired` が偽。installer の修理の枝も `Evict` を見るので、installed の集合と失敗だけでは調停の段の誤りを区別できないため、調停が段 3 へ進んだかを直接見る（`ForArrival` の文字どおりの誤りだけでなく、調停が `Evict` を渡さない誤りも落とす）。加えて既存の `ContentAcquisitionRulesTests.Arrival` の `("ConfirmedCorrupt", false, "End", "ArrivalFailure")` の case を表に足した（規則の単体）。
  - AC4 (d)・I7: `ContentCacheSweepTests.FailedSweepStage_DoesNotStopTheLaterStages`。`tombstone/` の列挙を ACL の Deny（現在の user の ListDirectory）で拒んで段 (2) を例外で失敗させ（前提として列挙が投げることを assert）、結果に `Area = Tombstone` の `DeleteFailed`（段の失敗の 1 行）が残り、前の段の staging（T2）と後の段の写し（T10）・`indexes/` と `control/` の `*.tmp`（T12）が片付き、`UsageComplete` が偽（列挙できない tombstone を 0 と数えない）、正常な entry が残る。Deny を外した次の sweep で AC3 の値（`GarbageBytes` 0、`UsedBytes` が正常な entry の bytes、`UsageComplete` 真、disk にごみなし）になる。後の段に installed の壊れた entry を置かなかったのは、隔離が tombstone の置き場へ rename するので、Deny が隔離の成否に混ざるため。
- T1（原記録は B の worktree の `TestResults/t1-run9-head`・`t1-run-P4`・`t1-run-P11`、連続 run の script と時刻の記録は `TestResults/t1-r2-sequence.*`。git 管理外。どれも `tools/Harness/watch-unity-run.ps1` 越し、強制の停止なし、compile error 0。B の観測なので判定の入力にしない）:
  - run 9（patch なしの head。filter は `ContentCache`・`ContentAcquisitionRulesTests`・`ContentUnitPrefetchTests` の 3 つの前方一致）: 265 件全て Passed、step `passed`・exit 0。4.78 分。
  - P4 を当てた tree（patch は判定 C の実行担当の worktree の `TestResults/c-patches/P4/P4.patch`（sha256 `91d985f7…b8be`）を `git apply` で当て、run の後に `git apply -R` で戻し、製品の tree が clean なことを確かめた。filter は §5 の AC9 の行の 4 つの test）: 21 件、Passed 15・失敗 6。赤は足した 2 件の全て（`Arrival("ConfirmedCorrupt",False,"End","ArrivalFailure")` が `Proceed`、`EvictFalse_EndsAtTheArrivalWithoutReachingTheOrigin` の T5〜T9 の 5 件が段 3 の `ArrivedMeanwhile` の記録）。前からの 2 つの test は Passed（判定 C の観測と同じ）。1.28 分。
  - P11 を当てた tree（同じ手順。patch の sha256 `a593aff8…ecee`。filter は §5 の AC4 の行の 3 つの test）: 3 件、Passed 2・失敗 1。赤は `FailedSweepStage_DoesNotStopTheLaterStages`（後の段の写しと `*.tmp` が `indexes/` に残った）。1.28 分。
- 機械検査: `pwsh tools/contract-audit.ps1`（exit 0）。
- Unity の実行: 3 回、合計 7.3 分。
- 担当・モデル: Anthropic、Claude Opus 5.5（B と同じ系列の別 session）。

### 差し戻しの修正（Phase D 前の外部レビュー）

- 対象: Phase D 前の外部レビュー（PR #255 のコメント、§8 の EX-1・EX-2 と補足の `RemoveRevisionIndexIfLastUnitUnsafe`）。前の implementation head `e35aad4a` → `04edc1a5`。M1 など移送済みの指摘は扱っていない。新しい事実の分類は B 適応（凍結した §2.1 の「測れない使用量」「削除の前の安全の確認」と 13 章の reparse point の契約を、置き場の単位でも成り立たせる不具合の修正。公開 API・状態・asmdef・責務配置は変えていない。`RequireWritablePlace` は store の internal の関数）。
- 反証の fixture（新しい file `ContentCachePlaceTests`。既存の `ContentCacheFixture` の ACL の Deny と junction を使い、fixture は変えていない）を先に `e35aad4a` の製品で流した（製品の 3 file を HEAD に戻した tree）:
  - EX-1（成り立った）: `HiddenManagedArea_IsNotCountedAsEmpty`（`tombstone`・`indexes`）。置き場に 200000 bytes を置き、置き場の属性の読み（RA）と cache root の列挙を Deny にすると `File.Exists`・`Directory.Exists` がともに偽（前提を assert）。`e35aad4a` では `Inspect().UsageComplete` が真（2 case とも赤）で、置き場の bytes を数えれば超える予算の取得が通る経路に在った。
  - EX-1 の続き `SafeList`・`Directories`（成り立たなかった）: `HiddenInstalledSet_KeepsTheIndexCopies`（`installed/<set>` を同じ形で隠し、片付けの (4) を当てる）は `e35aad4a` で Passed。`Directories` は `Directory.Exists` の前に `RejectReparseAncestors` が置き場の属性を読み、拒まれると `UnauthorizedAccessException` を投げるので、`IndexGarbage` の catch が写しを残す。`SafeList` の「無い → 空」は削除に届かない（片付けの (4) の索引の set と `.units` の列挙と `Inspect` の報告だけ）。この 2 つは製品を変えていない。test は守りとして残す（殺す patch は置かない）。
  - EX-2（成り立った）: `JunctionWritePlace_IsNotWrittenThrough("installed")`（`installed/<set>` が外の directory への junction）は `e35aad4a` で install が rename で外へ entry を公開した（赤）。`("staging")` は 1 回目の run で Passed だった: install は junction の先へ staging を書いたが、`VerifyTree` の `RejectReparseAncestors` が祖先の junction を拒んで失敗し、失敗の片付けが外の staging を消したので、rename の前後だけを見る観測では外へ書いた事実が残らなかった。test に `VerifyTreeObserved` での観測を足した 2 回目の run で赤（外に staging が在る）。`JunctionTombstonePlace_DoesNotMoveInstalledOut`（`tombstone/` が junction、片付けの (3) の隔離と通常の追い出し）は赤で、installed の 2 つの entry が `tombstone/<guid>/revision`（junction の先）へ移された。
  - 補足の `RemoveRevisionIndexIfLastUnitUnsafe`: `CopiesBehindAJunction_AreNotDeletedWithTheLastUnit`（`<revision>.units` が junction）は `e35aad4a` で「reparse point の写しは自動では消さない」の assert だけが赤だった。Unity の Mono の `Directory.Delete(junction, true)` は link だけを消し、先の sentinel は残った（外の bytes は失っていない）。同じ写しを片付けの (4) は `SafeToDelete` で消すので、§2 の決定記録 R4 のとおり同じ境界に揃えた。
- 修正（`04edc1a5`）:
  - `Measure`（`ContentCacheStore.Sweep.cs`）: `File.Exists`・`Directory.Exists` がともに偽の時、親の列挙で名前が無いと確かめた時だけ `(0, true)`、確かめられない時は `(0, false)`（新しい `ConfirmedAbsent`。`ContentCacheDamage.AbsentByListing` を使う。§2 の決定記録 R3 の読みを計測へ当てた）。在るが見えない置き場で、新しい予約は `UsageUnknown`、正常な entry の再利用は `AlreadyInstalled` のまま（同じ test が確かめる）。
  - 書く置き場の確認 `RequireWritablePlace`（store の internal。root の包含と、既存の `RejectReparseAncestors` で cache root から書き先までの reparse point を拒む）を、installer の staging と final（容量の確保の前。成り立たなければ何も追い出さず・何も作らずに失敗）と、`DeleteEntry` の tombstone（作成と rename の前。隔離・追い出しの結果は `DeleteFailed` で entry は installed に残る）で呼ぶ。関係の無い正常な entry の再利用は止めない（`("staging")` の case が `AlreadyInstalled` を確かめる）。
  - `RemoveRevisionIndexIfLastUnitUnsafe`: 索引の写しと単位の記録の写しを `SafeToDelete` が通った時だけ消す（R4）。
  - 13 章の「壊れと片付け」の隔離と使用量の段に、書き込みの側の確認と、写しの削除の確認、「無い」を親の列挙で確かめることを足した。
- 足した test と patch: §5 の表の AC7 の行に 5 件、patch の表に P18〜P22。
- T1 と patch の run（原記録は B の worktree の `TestResults/ex-*`、git 管理外。どれも `tools/Harness/watch-unity-run.ps1` 越し、強制の停止なし、compile error 0。B の観測なので判定の入力にしない）:
  - 反証 1（`e35aad4a` の製品、`ContentCachePlaceTests`）: 7 件、Passed 2（`("staging")`・`HiddenInstalledSet_…`）・失敗 5。1.87 分。
  - 反証 2（同じ製品、`JunctionWritePlace` の 2 case。観測を足した test）: 2 件とも失敗。0.72 分。
  - T1（`04edc1a5` の tree、§5 の起点 filter の全体）: 585 件全て Passed、step `passed`・exit 0。16.57 分。
  - P18〜P22（`04edc1a5` に 1 つずつ当て、`ContentCachePlaceTests` の 7 件を流し、`git checkout` で戻して製品の tree が clean なことを確かめた。patch は `TestResults/ex-P18.patch`〜`ex-P22.patch`）: 赤は P18 が `HiddenManagedArea_…` の 2 case、P19 が `JunctionWritePlace_…("staging")`、P20 が `("installed")`、P21 が `JunctionTombstonePlace_…`、P22 が `CopiesBehindAJunction_…` で、それぞれ名指しの test だけが失敗、他は Passed。各 0.75〜0.77 分。
- 機械検査: `pwsh tools/contract-audit.ps1`（errors 0、warnings 0）、`pwsh tools/docs-audit.ps1`（errors 0、警告 4 は既存の HANDOFF の検査 3）。
- 取り直しの範囲の入力（判断は判定 C）: 製品の変更は計測（`Measure`。容量の確保・`Inspect` の全ての経路）、installer の容量の確保の前、`DeleteEntry`（隔離・追い出し・`Clear`）、最後の単位の追い出しの写しの削除に届く。T1 の起点 filter は通ったが、全 EditMode 回帰・P1〜P17・実機の case E はこの head で取っていない（停止規則のとおり）。
- Unity の実行: 8 回、合計 22.9 分。
- 担当・モデル: Anthropic、Claude Opus 5.5（B と同じ系列の別 session）。

## 7. Phase C

- 種別: 発見 C（構造・契約のレビュー）、1 回目。対象 implementation base / head `1c4a4c86` / `53166a2a`（引き継いだ記録 commit `b518fef1`、照合は一致）。巡ごとの所見の全文は PR のコメント。
- 使用した evidence bundle の取得案内・状態: 未生成（発見 C は commit `53166a2a` の完全 diff を git から直接読んだ。テスト未実行の入力）。
- 構造適合: 適合。§3 の file と責務、partial の分け方（Sweep・Maintenance）、`ContentCacheDamage` の単体 test、asmdef・Runtime / Editor・Game → Framework の境界は計画どおり。A1-1〜A1-16 は全て実装に在る（`RejectRequestedTombstone`・`CorruptOrUnverified`・`MeasureTree` は消えた）。§6 の B 適応 5 件は契約・責務配置を変えない。新規・編集の `.cs` は全て `#nullable enable`、`record`・`Task.Delay`・`Thread.Sleep` なし。§5 の表の test は全て表の名前で在る。行数の警報: `ContentCacheStore.Sweep.cs` が 560 行（予想 280）で、§6 の「HANDOFF との差」に説明が無い（下の M2）。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings:
  - M1（S5「隔離と回収の log の 1 行の形の整理」）: 修理で隔離した後に容量の確保（`ContentInstaller.cs:100`、try の外）が失敗すると、隔離が取得の結果（`Diagnostics`・`Repaired`）にも `LastSweep` にも残らない。最低条件・AC の違反ではない（S2 は障害の無い時）。
  - M2（S4-3c-3）: `ContentCacheStore.Sweep.cs` が、容量の確保と通常の追い出し（`ContentCacheStore.cs`）・写し（`Units.cs`）も使う計測・削除の基本の関数を持つ。同じ partial・同じ所有と寿命なので凍結条件の違反ではない。`Trim` を足す時に置き場を決める入力。
- 決定記録で確定する読み: R1 AC14 の「結果の件数がその操作の返した結果の件数に等しい」は、`ContentDeleteResult` を返す操作（容量の確保・`Evict`・`Clear`）に当てる。`Verify` の `LastSweep.Results` は隔離と片付けの削除の結果（A1-10 が `Results` の型を `ContentDeleteResult` に固定したため。§6 の B 適応と同じ読み）。合否は変わらない。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由: `pwsh tools/contract-audit.ps1` だけ。阻害する指摘が無く、修正の確認が要らないので Unity は流していない。
- テスト結果: contract-audit errors 0、warnings 0。
- 判定必須のうち未実行: 全て（全 EditMode 回帰、P1〜P17、実機の case E）。判定 C の担当。
- 未確認事項: `ContentCacheDamage.ClassifyFailure` は包まれていない `ArgumentException`・`FormatException` も `Confirmed` にする。今の呼び手は全て `ContentDeliveryException` で包んでから渡す、と読んだ（到達しない）。§2.2 の I1 の未確認（1 つの process の中で root を違う文字列で組み立てる経路）はそのまま。
- 担当・モデル: Anthropic、Claude Opus 5.5（A1・A3・B と同じ系列の別 session。共通の盲点がありうる）。独立レビューの所見は受け取っていない。

### 判定 C（実行担当）

実行の事実だけを書く。判定はしていない（判断担当が別 session で行う）。

- 対象: implementation base / head `1c4a4c86` / `d230385a`。引き継いだ commit `03cfd889`（HEAD と一致・clean、`d230385a` は祖先で差分は HANDOFF だけ、PR #255 の状態ブロックと一致）。実行は `d230385a` と同じ tree の worktree（Library の無い新しい worktree）。2026-12-09。
- 使用した evidence bundle の取得案内・状態: main checkout の git 管理外の取得案内の置き場の `evidence-guides/s4-3c-2/s43c2-judge-run-evidence-guide.md`（evidence stage、local。326 file。別 process の fetch で読み戻した）。原記録は実行担当の worktree の `TestResults/`（git 管理外）。
- (1) 全 EditMode 回帰（空 filter）1 回: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -OutputRoot TestResults/c-full`（`Start-Process` で切り離して起動。`-WithGraphics` なし）。XML: total 3720、passed 3644、failed 0、inconclusive 25（`SampleGame.Tests.Rendering.Vfx` の PlayTests）、skipped 51、root の result `Passed`。step は `failed`・exit 1（`failure` は Inconclusive と「Unity process が正常終了しませんでした: 2」）。Unity の終了コード 2、強制の停止なし（`forcedStop` 偽、自然終了）、compile error 0。45.3 分（初回 import を含む）。
- (2) 誤った実装の patch P1〜P17: §5 の P の各文と指した AC だけから書き、patch ごとに HEAD へ `git apply` で当て、`watch-unity-run.ps1 -Filter <filter> -OutputRoot TestResults/c-P<n>` で 1 回ずつ流し、`git apply -R` で戻して patch の file が HEAD と一致することを毎回確かめた（17 回とも一致、tree は clean）。patch を当てた tree は commit していない。filter は指した AC の §5 の表の test の完全名を正規表現で escape して `|` でつないだ物（`c-patches/P<n>/filter.txt`）。各 patch が変えた所（`c-patches/P<n>/P<n>.patch`）:
  - P1 `ClassifyFailure`: 鎖に code `IoFailure` の `ContentDeliveryException` があれば `Confirmed`。P9 同: `ContentReparsePointException` を `Confirmed`。P10 同: 鎖を一番外の例外だけにする。
  - P2 `QuarantineUnsafe`: receipt を読み、申告された contentSet・revision・target で削除の lease を取る（読めない時だけ置き場の path）。P15 同: `Explicit` の時は削除の lease を取らない。
  - P3 installer: 判定が `Valid` 以外なら（`Evict` が真の時）全て隔離へ進み、隔離のやり直しに要求の digest を渡さない。
  - P4 `ForArrival`: `ConfirmedCorrupt` の `when evict` を外す（installer は変えていない）。
  - P5 `InspectUnsafe`: `GarbageBytes` に tombstone の bytes を足さない。
  - P6 `ValidateInstalledUnsafe`: 構造の判定と、verifier の `VerifyTree` を飛ばす読み（verifier に `verifyTree` の引数を足した）で返す。
  - P7 sweep (1): `staging-owner.json` の在る staging だけを消す。P11 `SweepUnsafe`: 段が例外で失敗したら残りの段を走らせない（段の中の削除の失敗の結果は変えていない）。P12 sweep (3): 構造の判定が `Valid` の entry も `Explicit` で隔離する。
  - P8 `MakeRoom`: sweep の後に base `1c4a4c86` の `RejectRequestedTombstone` をそのまま呼ぶ。P13 `MakeRoom`: `known-good.json` が `Valid` でない時の `protectAll` を偽にする（`MarkKnownGood` は変えていない）。
  - P14 `Measure`: 読めない部分木で `Complete` を偽にしない（0 と数える）。
  - P16 `ClassifyInstalledUnsafe`: 自己一致 → 木（それ自身の digest で全 hash）→ 期待の digest との比較、の順にする。
  - P17 `EvictEntry`: 削除の前の安全の確認（`SafeToDelete`）を外す。
- patch ごとの run（AC、件数、所要。どれも強制の停止なし・compile error 0。失敗の test の完全名は各 `watch-summary.json` の `nonPassedCases` と XML）:

| patch | AC | total | passed | failed | step / Unity の終了コード | 分 |
|---|---|---|---|---|---|---|
| P1 | AC7 | 12 | 9 | 3 | failed / 2 | 1.75 |
| P2 | AC5 | 11 | 8 | 3 | failed / 2 | 1.09 |
| P3 | AC8 | 4 | 3 | 1 | failed / 2 | 0.71 |
| P4 | AC9 | 6 | 6 | 0 | passed / 0 | 0.99 |
| P5 | AC4 | 2 | 1 | 1 | failed / 2 | 0.83 |
| P6 | AC6 | 4 | 2 | 2 | failed / 2 | 1.22 |
| P7 | AC1・AC3 | 24 | 23 | 1 | failed / 2 | 1.40 |
| P8 | AC2 | 9 | 8 | 1 | failed / 2 | 1.06 |
| P9 | AC7 | 12 | 11 | 1 | failed / 2 | 1.69 |
| P10 | AC7 | 12 | 11 | 1 | failed / 2 | 1.61 |
| P11 | AC4 | 2 | 2 | 0 | passed / 0 | 0.91 |
| P12 | AC1・AC3 | 24 | 0 | 24 | failed / 2 | 1.40 |
| P13 | AC15 | 3 | 1 | 2 | failed / 2 | 0.92 |
| P14 | AC7 | 12 | 11 | 1 | failed / 2 | 1.61 |
| P15 | AC5 | 11 | 2 | 9 | failed / 2 | 1.04 |
| P16 | AC8 | 4 | 2 | 2 | failed / 2 | 0.72 |
| P17 | AC7 | 12 | 10 | 2 | failed / 2 | 1.61 |

- 判定の入力にしない試行 1 回: 最初の連続 run の script が順序つきの辞書を整数で引いて位置の index になり、P1 の patch に AC5 の filter が付いた（11 件全て Passed、1.14 分。`c-P1-attempt1-wrongfilter`・`c-patches-attempt1/NOTE.txt`）。連続 run の親の pwsh（自分が起動した物）だけを CIM で止め、Unity と watcher は自然に終わるまで待ち、tree を `git apply -R` で戻し、script を直して P1 から流し直した（上の表）。
- (3) 実機の case E 1 回: `pwsh -NoProfile -File tools/s43c2-cache-repair.ps1 -RunId c1 -Head d230385adac7abf83ff83dfcc0881389be8e1a9f`（`Start-Process` で切り離して起動。checkout X `osm-v/s43c2-X` は基盤が `53166a2a` から対象の commit に合わせた。外部 root `D:\ovr\s43c2\c1`）。E1・E2E5・Cleanup の 3 case とも `base=ok`。E1 の batch は 130 秒で自然終了（終了コード 0、signaled、強制なし。終了の stall は起きなかった）。E2E5 の窓のある Editor は終了コード 0、signaled、強制なし。3 case とも checkout は元に戻った（`gitStatusSame`・`headSame`・`indexClean`）。run は 04:18:49〜04:25:00 UTC（6.2 分）。AC12 の観測の原記録は `scenario/s43c2/c1/`（`driver.jsonl`、`base/` の Editor log、`evidence/E2E5/1/` の `e3.json`・`e4-editor-log.txt`・`e5.json`、`evidence/E1/1/revision.json`）。
- (4) `pwsh tools/contract-audit.ps1`: errors 0、warnings 0（exit 0、15 秒）。
- Unity の終了 stall の停止: なし（どの Unity も止めていない）。
- Unity の実行: test の run 19 回（全回帰 1、patch 17、判定の入力にしない試行 1。合計 67.0 分）と case E の 1 run（batch と窓のある Editor の 2 process、6.2 分）。合計 73.2 分。
- 担当・モデル: Anthropic、Claude Opus 5.5（A1・A3・B・発見 C と同じ系列の別 session）。patch は凍結版の本文から実行担当が書いた。

### 判定 C（判断担当）

- 判定: **NO-GO**（2026-12-09）。製品の欠陥ではなく証拠の不足である。誤った実装の patch P4・P11 で、指した AC の名指しの test が 1 件も赤にならず、§2「判定定義」の「§5 の誤った実装の patch を当てた時に名指しの test が赤にならなければ、その AC は示されていない（NO-GO）」と §2.6 の「patch で赤にならない test は『示されていない』で NO-GO」に当たる。AC9（I5 の経路 (b)）と AC4 (d)（I7 の「1 つの段の失敗は後の段を止めない」）が示されていない。
- 対象: implementation base / head `1c4a4c86` / `d230385a`。引き継いだ commit `efa3c2ed`（HEAD と一致・clean、`d230385a` は祖先で差分は HANDOFF だけ）。PR #255 の head も `efa3c2ed` で、状態ブロックの implementation base / head は §0 と一致した。状態ブロックの `引き継ぐ commit` は `03cfd889` のままで、実行担当の記録 commit の後に更新されていなかった（進行役の更新待ちと読み、起動指示の SHA と PR の head の一致で引き継いだ）。PR の timeline に独立レビュー 2 巡目より新しい comment は無かった。
- 使用した evidence bundle: §0 の取得案内で別 session から fetch した（status passed、326 file。新しい worktree なので `tools/Artifacts/README.md` の 3 project の Release build を先に作った。最初の fetch は DLL が無く `unconfirmed`）。B の T1 と動作確認の原記録は入力にしていない。
- patch の忠実さ: P4（`ForArrival` の `ConfirmedCorrupt when evict` から `when evict` を外す）と P11（`SweepUnsafe` で段の例外の後の段を走らせない）は、§5 の P の文と指した AC のとおりで、誤った実装を正しく表す。赤にならない理由はどちらも test の側にある。
  - P4: installer の修理の枝が `request.Evict` を別に見る（`ContentInstaller.cs:73`）ので、調停だけが `Evict` を見なくても先読みは installed を変えず失敗する。AC9 の名指しの test（`Prefetch_DoesNotRepairAndTheRequestDoes`、`EvictFalse_ChangesNoInstalledEntry` の T5〜T9）は installed の集合と先読みの失敗だけを見るので、調停の段の誤りを区別できない（6 件全て Passed）。I5 は経路 (b) と (c) を別々に挙げている。
  - P11: sweep の段の中の物理の削除の失敗は結果（`DeleteFailed`）に残り、例外にならない（`ContentCacheStore.Sweep.cs` の `SweepStaging`・`SweepTombstones` → `DeleteLeftover`）。AC4 の名指しの test（`HeldByAnotherProcess_IsReportedAndCountedThenSwept`、`PhysicalDeleteFailure_IsCountedUntilNextSweep`）は段の例外を作らないので、段の例外で残りを止める実装を通す（2 件とも Passed）。
- 他の判定必須の証拠（読んだ結果。NO-GO を変えない）:
  - 全 EditMode 回帰: XML の root `Passed`、total 3720・passed 3644・failed 0・inconclusive 25・skipped 51。Inconclusive は全て `SampleGame.Tests.Rendering.Vfx`（`-WithGraphics` なしの run）。凍結の条件（failed 0、root `Passed`）を満たす。step の `failed`・Unity の終了コード 2 は Inconclusive による（failed の test は無いので既知の失敗の受容は要らない）。§5 の表の test は全て XML に在り、全ての case が `Passed`。
  - 他の patch: P1〜P3・P5〜P10・P12〜P17 の 15 件は、どれも指した AC の名指しの test が赤になった（compile error 0、強制の停止なし）。赤の test の完全名は bundle の XML。P12 では正常の対照（AC1・AC3 の全 case）が赤になり、消しすぎを落とす。この 15 件の patch が本文に忠実かの精査は、P4・P11 で NO-GO が決まったので行っていない（次の判定 C が行う）。
  - 実機の case E（AC12）: (1) E4 で入口 `state=EnteredPlay`、`InGameSession`・`Spring_Cell_0_4` が Stable。(2) E3 の log の長さ 204814 bytes より後の行に `kind=Request units=Season_Spring state=Succeeded deliveredBytes=5375387 … repaired=1`、取得元の索引（`evidence/E1/1/revision.json`）の `Season_Spring` の `contentBytes` が 5375387。(3) E5 で消した file が在り、17484 bytes、SHA-256 が E3 と同じ `b479d208…28b5`。(4) 同じ範囲の `kind=Prefetch units=Season_Spring` は `state=Failed`・`repaired=0`。4 つとも AC12 の値に合う。
  - `contract-audit`: exit 0。
- 差し戻しの後の取り直しの範囲（判断担当の読み。次の判定 C が修正差分を見て確定する）: B の変更が test の追加と §5 の表だけで、製品の code・共有の fixture・SetUp・runner を変えないなら、全 EditMode 回帰、P1〜P3・P5〜P10・P12〜P17 の限定 run、case E、`contract-audit` はその入力に届かないので再利用できる。取り直すのは、足した test を含む AC9・AC4 の名指しの test の限定 run（patch なしの head）と、P4・P11 の限定 run（bundle の同じ patch。足した test が赤になること）。共有の fixture を変えたら、それを使う test の範囲を取り直す。
- 担当・モデル: Anthropic、Claude Opus 5.5（A1・A3・B・発見 C・実行担当と同じ系列の別 session。共通の盲点がありうる）。Unity は実行していない。

### 判定 C（実行担当、2 回目）

実行の事実だけを書く。判定はしていない（判断担当が別 session で行う）。取り直しの範囲は上の「判定 C（判断担当）」の記録のとおりで、範囲の外の run（全 EditMode 回帰、他の 15 件の patch、case E、`contract-audit`）は足していない。

- 対象: implementation base / head `1c4a4c86` / `e35aad4a`。引き継いだ commit `e35aad4a`（HEAD と一致・clean、HEAD と親の差分に test の 2 file があるので implementation head は HEAD 自身。`d230385a..e35aad4a` の `unity/` の差分は `ContentCacheRepairTests.cs`・`ContentCacheSweepTests.cs` への test の追加だけ）。PR #255 の head は `e35aad4a` で一致したが、状態ブロックは `引き継ぐ commit` が `1ed1a243`、implementation head が `d230385a`、状態の行が差し戻しの作業中のままで、B の出口の後に更新されていなかった（進行役の更新待ちと読み、起動指示の SHA・HEAD・PR の head の一致で引き継いだ）。実行は前回と同じ worktree（Library あり）。2026-12-09。
- 使った patch: evidence bundle 1 を別 process で fetch し（status passed）、`c-patches/P4/P4.patch`（sha256 `91d985f7…b8be`）・`c-patches/P11/P11.patch`（sha256 `a593aff8…ecee`）を使った（worktree の原 source の同じ file と hash が一致）。
- 使用した evidence bundle の取得案内・状態: main checkout の git 管理外の取得案内の置き場の `evidence-guides/s4-3c-2/s43c2-judge-run2-evidence-guide.md`（evidence stage、local。31 file。別 process の fetch で読み戻した）。原記録は worktree の `TestResults/cr2-*`（git 管理外）。
- 手順: 連続 run の script（`cr2-tools/run-cr2.ps1`）が、run ごとに tree の clean を確かめ、patch の run は `git apply` で当て、`tools/Harness/watch-unity-run.ps1 -Filter <filter> -OutputRoot TestResults/cr2-<run>` で 1 回流し、`git apply -R` で戻して patch の file が HEAD と一致すること・tree の clean を確かめた（2 回とも一致・clean）。sandbox 外で起動。patch を当てた tree は commit していない。filter は前回と同じ作り方（§5 の表の行の test の完全名を正規表現で escape して `|` でつなぐ。`cr2-patches/<run>/filter.txt`）。

| run | filter（§5 の行） | total | passed | failed | step / Unity の終了コード | 分 |
|---|---|---|---|---|---|---|
| head（patch なし） | AC9・AC4 の全ての test（7 test） | 24 | 24 | 0 | passed・exit 0 / 0 | 1.78 |
| P4 | AC9 の全ての test（4 test） | 21 | 15 | 6 | failed・exit 1 / 2 | 1.28 |
| P11 | AC4 の全ての test（3 test） | 3 | 2 | 1 | failed・exit 1 / 2 | 1.27 |

- head の XML の case: `ContentAcquisitionRulesTests.Arrival` 10、`EvictFalse_ChangesNoInstalledEntry` 5、`EvictFalse_EndsAtTheArrivalWithoutReachingTheOrigin` 5、`Prefetch_DoesNotRepairAndTheRequestDoes` 1、`FailedSweepStage_DoesNotStopTheLaterStages` 1、`HeldByAnotherProcess_IsReportedAndCountedThenSwept` 1、`PhysicalDeleteFailure_IsCountedUntilNextSweep` 1。全て `Passed`。
- P4 の `Passed` でない case（`watch-summary.json` の `nonPassedCases`）: `ContentAcquisitionRulesTests.Arrival("ConfirmedCorrupt",False,"End","ArrivalFailure")`、`ContentCacheRepairTests.EvictFalse_EndsAtTheArrivalWithoutReachingTheOrigin` の `T5MissingReceipt`・`T6BrokenReceipt`・`T7ReceiptOfAnotherIdentity`・`T8MissingContentFile`・`T9ChangedContentFile`（6 件とも `Failed`）。
- P11 の `Passed` でない case: `ContentCacheSweepTests.FailedSweepStage_DoesNotStopTheLaterStages`（`Failed`）。
- 3 run とも watch の終了コード 0、強制の停止なし（`forcedStop` 偽）、compile error 0。P4・P11 の step の `failure` は「失敗したテストがあります」「XML root result が Passed ではありません」「Unity process が正常終了しませんでした: 2」。
- Unity の終了 stall の停止: なし（どの Unity も止めていない）。
- Unity の実行: 3 回、合計 4.33 分（series の開始 04:55:53 から終了 05:00:14 UTC）。
- 担当・モデル: Anthropic、Claude Opus 5.5（A1・A3・B・発見 C・前回の実行担当と判断担当と同じ系列の別 session）。

### 判定 C（判断担当、2 回目）

- 判定: **GO**（2026-12-09）。§2「判定定義」の全てを最終 head `e35aad4a` で満たす。§2.2 の I1〜I8・S1〜S6 は §2.3 の AC の test で示され（§5 の表の 42 の test が全て XML に在って全ての case が `Passed`）、判定必須テスト（全 EditMode 回帰、P1〜P17、実機の case E）が通り、どの誤った実装の patch でも指した AC の名指しの test が赤になる。動作確認の `未実施` は無い。
- 対象: implementation base / head `1c4a4c86` / `e35aad4a`。引き継いだ commit `a5446d67`（HEAD と一致・clean、`e35aad4a` は祖先で差分は HANDOFF だけ）。PR #255 の head も `a5446d67` で一致した。状態ブロックは `引き継ぐ commit` が `1ed1a243`、implementation head が `d230385a` のままで、B の出口と実行担当の記録の後に更新されていなかった（前の 2 回と同じく進行役の更新待ちと読み、起動指示の SHA・HEAD・PR の head の一致で引き継いだ）。PR の timeline に判定 C（1 回目）の comment より新しい comment・review は無かった。
- 使用した evidence bundle: bundle 2 と bundle 1 を §0 の取得案内でこの session から fetch した（どちらも status passed、31 file・326 file）。B の T1 と動作確認の原記録は入力にしていない。
- 修正差分のレビュー（NO-GO を出した担当として `d230385a..e35aad4a` だけを読んだ）: `unity/` の差分は `ContentCacheRepairTests.cs`・`ContentCacheSweepTests.cs` への test の method の追加だけで、製品の code、共有の fixture（`ContentCacheFixture`）、SetUp・TearDown、runner、driver・probe、既存の test の期待は変わっていない。`EvictFalse_EndsAtTheArrivalWithoutReachingTheOrigin` の期待（`Evict` 偽の取得は段 3 へ進まず `ArrivalFailure`、`Repaired` 偽）は A1-3 の「`ConfirmedCorrupt` かつ `Evict` が真の時だけ段 3 へ進む」の文字どおりの帰結。`FailedSweepStage_DoesNotStopTheLaterStages` は AC4 (d) と I7 の「1 つの段の失敗は後の段を止めない」を段の例外で見る（AC4 (d) の「(b) の後」の読みは既存の `PhysicalDeleteFailure_IsCountedUntilNextSweep` が後の段の staging・写しを見て閉じている）。Deny は test の一時 directory だけに付き、fixture の TearDown が外す。両 file とも `#nullable enable`。阻害の指摘: なし。
- 取り直しの範囲（確定）と、最終 head へ再利用した証拠: 修正差分は test の method の追加だけで、他の test の入力（製品の code・fixture・SetUp・runner・期待）に届かず、足した test の副作用は test ごとの一時 directory に留まる。製品の code・driver・probe が同じなので case E の入力にも届かない。そこで次を `e35aad4a` の証拠として再利用する: bundle 1 の全 EditMode 回帰（`d230385a`）、P1〜P3・P5〜P10・P12〜P17 の限定 run（`d230385a`。test の追加は既存の赤を緑にしない）、実機の case E（`d230385a`）。取り直したのは bundle 2 の 3 run（`e35aad4a`。patch なしの head の AC9・AC4 の行の全ての test、P4、P11）と、`contract-audit`（test の file が変わったため。判断担当がこの worktree の HEAD `a5446d67` で実行。`docs/handoff` の外の tree は `e35aad4a` と同じ）。元の証拠の head は書き換えていない。
- 判定必須の各項目（どれも原記録をこの session で読んだ）:
  - 全 EditMode 回帰（`d230385a`、bundle 1 の `c-full`）: XML の root `Passed`、total 3720・passed 3644・failed 0・inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx`、`-WithGraphics` なし）・skipped 51（全て既存の 7 class（`PlayerOverlayEndToEndTests`・`PlayerKindEndToEndTests`・`ContentUnits` の case 群など）で、§5 の表の test は無い）。凍結の条件（failed 0、root `Passed`）を満たす。step の `failed`・Unity の終了コード 2 は Inconclusive による。
  - §5 の表の test: 42 の test の全ての case が `Passed`。40 は `c-full` に在り、足した 2 つ（`EvictFalse_EndsAtTheArrivalWithoutReachingTheOrigin` の T5〜T9、`FailedSweepStage_DoesNotStopTheLaterStages`）は bundle 2 の `cr2-head`（`e35aad4a`、24 件全て `Passed`）に在る。AC9・AC4 の行の他の test も `cr2-head` で `Passed`。
  - 誤った実装の patch: 17 件とも §5 の P の各文の誤りを、文が指す所だけで表す（patch の本文を全て読んだ。P1 鎖の `IoFailure` を確定、P2 隔離の lease を receipt の申告で取る、P3 修理を `Valid` 以外の全てに掛け期待の digest を渡さない、P4 `ForArrival` が `Evict` を見ない、P5 tombstone の bytes を `GarbageBytes` に数えない、P6 `ValidateInstalled` が木を検証しない、P7 印の在る staging だけを消す、P8 base の `RejectRequestedTombstone` を残す、P9 reparse point を確定、P10 一番外の例外だけで分類、P11 段の例外で残りの段を止める、P12 構造の判定が `Valid` の entry も隔離、P13 判定できない記録で `protectAll` を偽、P14 読めない部分木を 0 と数える、P15 `Clear` が削除の lease を取らない、P16 木の検証を期待の digest との比較より先にする、P17 通常の追い出しの削除の前の安全の確認を外す）。どの patch でも指した AC の名指しの test が赤になり、赤の message は patch が入れた誤りの観測（例: P4 は取得元の段の記録 `ArrivedMeanwhile`、P11 は後の段の写しと `*.tmp` が `indexes/` に残る、P12 は正常の対照の `UsedBytes` が 0）で、compile error・SetUp の失敗による赤は無い。17 回とも patch を戻した後の tree は HEAD と一致した（各 `series.jsonl`）。P4・P11 は bundle 1 と同じ bytes の patch（sha256 が一致）を `e35aad4a` に当てた。
  - 実機の case E（`d230385a`、bundle 1 の `scenario/s43c2/c1`）: 3 case とも `base=ok`。(1) E4 で入口 `state=EnteredPlay`、`InGameSession`・`Spring_Cell_0_4` が `stable=true`。(2) E3 の log の長さ 204814 bytes より後の Editor log に `kind=Request units=Season_Spring state=Succeeded deliveredBytes=5375387 … repaired=1`、取得元の索引（`evidence/E1/1/revision.json`）の `Season_Spring` の `contentBytes` が 5375387。(3) E5 で消した file が在り 17484 bytes、SHA-256 `b479d208…28b5` が E3 と同じ。(4) 同じ範囲の `kind=Prefetch units=Season_Spring` は `state=Failed`・`repaired=0`。4 つとも AC12 の値に合う。
  - `contract-audit`（HEAD `a5446d67`）: errors 0、warnings 0、exit 0。
- 後続スライスへ移送する findings: なし（新しい物は無い。発見 C の M1・M2 はそのまま）。
- 証拠の監査の入力: blind bundle を作り stage した（§0 の C' blind bundle の欄）。凍結した計画（`26e19c3a`）、Phase B の実装結果（`b518fef1` の §6）、C' 自身の前巡の指摘への決定記録 R2・R3（`8269e6b9`）、`docs/handoff` を除く完全 diff と実装 commit の間の差分、B の T1（run 4・5・7・8・9-head）、bundle 1・2 の生の証拠の全て、上の `contract-audit` の出力と、構成の README。HANDOFF の §7・§8、PR、commit message（`e35aad4a` の message は判定 C の所見を含む）は入れていない。
- Unity の実行: なし。
- 担当・モデル: Anthropic、Claude Opus 5.5（A1・A3・B・発見 C・前の実行担当と判断担当と同じ系列の別 session。共通の盲点がありうる）。

### 判定 C（実行担当、3 回目）

実行の事実だけを書く。判定はしていない（判断担当が別 session で行う）。範囲は §0 の引継ぎ票のとおり全部（全 EditMode 回帰、P1〜P22、実機の case E）で、前の証拠は再利用していない。

- 対象: implementation base / head `1c4a4c86` / `04edc1a5`。引き継いだ commit `1365fb70`（HEAD と一致・clean、`04edc1a5` は祖先で差分は HANDOFF だけ）。PR #255 の head・状態ブロックの `引き継ぐ commit` も `1365fb70`、implementation base / head は §0 と一致した。実行は前の 2 回と同じ worktree（Library あり）。2026-12-09。
- 使用した evidence bundle の取得案内・状態: main checkout の git 管理外の取得案内の置き場の `evidence-guides/s4-3c-2/s43c2-judge-run3-evidence-guide.md`（evidence stage、local、task `s4-3c-2-r3`。391 file。別 process の fetch で読み戻した）。原記録は worktree の `TestResults/cr3-*` と `TestResults/scenario/s43c2/c3`（git 管理外）。
- (1) 全 EditMode 回帰（空 filter）1 回: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -OutputRoot TestResults/cr3-full`（`Start-Process` で切り離して起動、sandbox 外。`-WithGraphics` なし）。XML: total 3733、passed 3657、failed 0、inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx`）、skipped 51（既存の 7 class: `ContentUnitCases` 4・`ContentUnitDemandCases` 5・`ContentUnitEntryCases` 2・`ContentUnitOverlayCases` 5・`OverlayFromLocalEditsR8Tests` 2・`PlayerKindEndToEndTests` 13・`PlayerOverlayEndToEndTests` 20）、root の result `Passed`。step は `failed`・exit 1（`failure` は Inconclusive と「Unity process が正常終了しませんでした: 2」）。Unity の終了コード 2、強制の停止なし（`forcedStop` 偽、自然終了）、compile error 0。41.9 分。
- (2) 誤った実装の patch P1〜P22: patch ごとに HEAD へ `git apply` で当て、`watch-unity-run.ps1 -Filter <filter> -OutputRoot TestResults/cr3-P<n>` で 1 回ずつ流し、`git apply -R` で戻して patch の file が HEAD と一致し tree が clean なことを毎回確かめた（22 回とも一致・clean。連続 run の script `cr3-tools/run-cr3.ps1`、記録 `cr3-patches/series.jsonl`）。patch を当てた tree は commit していない。filter は指した AC の §5 の表の行の全ての test の完全名を正規表現で escape して `|` でつないだ物（前の 2 回と同じ作り方。AC4・AC7・AC9 の行は今の §5 の表の行で、追加の test を含む）。使った patch:
  - P1〜P13・P15〜P17: 判定 C（1 回目）の実行担当の patch と同じ bytes（bundle 1 の `c-patches/P<n>/P<n>.patch`。P4 の sha256 `91d985f7…`、P11 `a593aff8…` は bundle 2 と同じ）。`04edc1a5` に offset だけで当たった。
  - P14: bundle 1 の patch は修正の行（`Measure` の `ConfirmedAbsent`）と context が重なって当たらないので、同じ 3 つの catch の変更（読めない部分木を 0 と数え `Complete` を偽にしない）を `04edc1a5` の行に当て直した。`ConfirmedAbsent` の行は変えていない。
  - P18〜P22: §5 の文から書いた（`cr3-tools/mkpatch.py`）。P18 `Measure` の `Exists` の偽を `(0, true)` に戻す。P19 installer の `RequireWritablePlace(staging)` を外す。P20 同 `RequireWritablePlace(final)` を外す。P21 `DeleteEntry` の `RequireWritablePlace(tombRoot)` を外す。P22 `RemoveRevisionIndexIfLastUnitUnsafe` の 2 つの `SafeToDelete` を外す。
- patch ごとの run（どれも強制の停止なし・compile error 0、watch の終了コード 0、step は `failed`・exit 1。Unity の終了コードと失敗の test の完全名は各 `watch-summary.json` と XML）:

| patch | AC | total | passed | failed | `Passed` でない case | 分 |
|---|---|---|---|---|---|---|
| P1 | AC7 | 19 | 16 | 3 | `WrappedAndUnknownFailures_AreUndetermined`、`TransientReadFailure_KeepsTheEntry("receipt.json")`・`("content/payload.bin")` | 2.53 |
| P2 | AC5 | 11 | 8 | 3 | `LeasedEntry_SurvivesSweepRepairClearAndVerify` の T7 × 3 | 1.28 |
| P3 | AC8 | 4 | 3 | 1 | `IdentityCollision_IsNotReplaced(True,True)` | 0.78 |
| P4 | AC9 | 21 | 15 | 6 | `Arrival("ConfirmedCorrupt",False,"End","ArrivalFailure")`、`EvictFalse_EndsAtTheArrivalWithoutReachingTheOrigin` の T5〜T9 | 1.28 |
| P5 | AC4 | 3 | 2 | 1 | `PhysicalDeleteFailure_IsCountedUntilNextSweep` | 1.03 |
| P6 | AC6 | 4 | 2 | 2 | `RepairedEntry_ChangedByte_IsRejectedByValidation`、`ValidateInstalled_HashesOnceAndRejectsAChangedByte` | 1.28 |
| P7 | AC1・AC3 | 24 | 23 | 1 | `OneSweep_LeavesNoGarbage(T2StagingWithoutMarker)` | 1.53 |
| P8 | AC2 | 9 | 8 | 1 | `UndeletableTombstoneOfTheSameIdentity_DoesNotBlockTheAcquisition` | 1.28 |
| P9 | AC7 | 19 | 18 | 1 | `WrappedAndUnknownFailures_AreUndetermined` | 2.28 |
| P10 | AC7 | 19 | 18 | 1 | `WrappedAndUnknownFailures_AreUndetermined` | 2.28 |
| P11 | AC4 | 3 | 2 | 1 | `FailedSweepStage_DoesNotStopTheLaterStages` | 1.28 |
| P12 | AC1・AC3 | 24 | 0 | 24 | 全て（`UnrelatedAcquisition_Succeeds` T1〜T12、`OneSweep_LeavesNoGarbage` の 10、`OneVerify_LeavesNoGarbage` の 2） | 1.53 |
| P13 | AC15 | 3 | 1 | 2 | `UnreadableKnownGood_ProtectsEveryValidEntry`、`HiddenKnownGood_ProtectsEveryValidEntryAndIsNotOverwritten` | 1.02 |
| P14 | AC7 | 19 | 18 | 1 | `OtherEntryUnlistable_UsageUnknownBlocksOnlyNewReservations` | 2.28 |
| P15 | AC5 | 11 | 2 | 9 | `LeasedEntry_SurvivesSweepRepairClearAndVerify` の T6・T7・T8 × 3 | 1.27 |
| P16 | AC8 | 4 | 2 | 2 | `IdentityCollision_IsNotReplaced(True,True)`・`(True,False)` | 0.77 |
| P17 | AC7 | 19 | 17 | 2 | `JunctionEntry_IsNeverAnEvictionCandidate(True)`・`(False)` | 2.28 |
| P18 | AC7 | 19 | 17 | 2 | `HiddenManagedArea_IsNotCountedAsEmpty("tombstone")`・`("indexes")` | 2.27 |
| P19 | AC7 | 19 | 18 | 1 | `JunctionWritePlace_IsNotWrittenThrough("staging")` | 2.28 |
| P20 | AC7 | 19 | 18 | 1 | `JunctionWritePlace_IsNotWrittenThrough("installed")` | 2.28 |
| P21 | AC7 | 19 | 18 | 1 | `JunctionTombstonePlace_DoesNotMoveInstalledOut` | 2.27 |
| P22 | AC7 | 19 | 18 | 1 | `CopiesBehindAJunction_AreNotDeletedWithTheLastUnit` | 2.28 |

- (3) 実機の case E 1 回: `pwsh -NoProfile -File tools/s43c2-cache-repair.ps1 -RunId c3 -Head 04edc1a50c9006f549dd250a41325e7dcee99160`（`Start-Process` で切り離して起動、sandbox 外。checkout X `osm-v/s43c2-X` は基盤が `d230385a` から対象の commit に合わせた。外部 root `D:\ovr\s43c2\c3`）。E1・E2E5・Cleanup の 3 case とも `base=ok`、3 case とも checkout は元に戻った（`gitStatusSame`・`headSame`・`indexClean`）。run は 11:50:42〜12:03:12 UTC（12.5 分）。
  - E1: `last-unit-result.json` は `state=Released`（revision `20261209T115213819Z-c10b822a3b9d4287bbf459df9af4d0dc`、11:53:59 UTC に書かれた）。その後 batch の log が 11:54 UTC の終了時の memory の報告で止まり、thread 1 で CPU を使い続けた（30 秒で user 時間 30 秒の増加）。Harness README の停止規則で、自分の run の batch（PID が `driver.jsonl` の `batch-start` の PID、親がこの run の driver の pwsh、command line が checkout X の project、作成が run の開始の後）と確かめ、11:59:03 UTC に CIM の `Terminate` で止めた（戻り値 0、CIM で居なくなったことを確かめた）。基盤の記録は `signaled`・終了コード 0・`forced` 偽と書く（外から止めた終了を区別しない）。note は `scenario/s43c2/c3/e1-stall-note.txt`。
  - E2E5（窓のある Editor は終了コード 0、signaled、強制なし）。AC12 の観測の原記録: E3（`evidence/E2E5/1/e3.json`）は `…u.Season_Spring/content/021f8134db2eac5cce00dc1154de2847.cf`（29192 bytes、SHA-256 `8b2035d3…f43a`）を消した（`deleted=true`）、その時点の Editor log の長さ 204855 bytes。E4（`e4.json`・`e4-editor-log.txt`、E3 の長さより後の log）: 入口の record は `state=EnteredPlay`、`InGameSession`・`Spring_Cell_0_4` が `stable=true`。`kind=Prefetch units=Season_Spring state=Failed deliveredBytes=0 … repaired=0`（理由は「Installed file set differs from the manifest」の `ArrivalFailure`）。`kind=Request units=Season_Spring state=Succeeded deliveredBytes=5375386 alreadyInstalled=0 repaired=1`。取得元の索引（`evidence/E1/1/revision.json`）の `Season_Spring` の `contentBytes` は 5375386。E5（`e5.json`）: 消した path の file が在り、29192 bytes、SHA-256 `8b2035d3…f43a`。
- (4) `pwsh tools/contract-audit.ps1`: errors 0、warnings 0（exit 0、17 秒。`cr3-contract-audit.txt`）。
- Unity の終了 stall の停止: 1 回（case E の E1 の batch。上の note）。test の run の Unity は止めていない。
- Unity の実行: test の run 23 回（全回帰 1 の 41.9 分、patch 22 の合計 37.4 分。合計 79.3 分）と case E の 1 run（batch と窓のある Editor の 2 process、12.5 分）。合計 91.8 分。
- 担当・モデル: Anthropic、Claude Opus 5.5（A1・A3・B・発見 C・前の実行担当と判断担当と同じ系列の別 session）。P14 の当て直しと P18〜P22 は実行担当が §5 の文から書いた。

### 判定 C（判断担当、3 回目）

- 判定: **GO**（2026-12-09）。§2「判定定義」の全てを implementation head `04edc1a5` で満たす。§2.2 の I1〜I8・S1〜S6 は §2.3 の AC の test で示され（§5 の表の 47 の test が全て全 EditMode 回帰の XML に在って全ての case が `Passed`）、判定必須テスト（全 EditMode 回帰、P1〜P22、実機の case E）が通り、どの誤った実装の patch でも指した AC の名指しの test が赤になる。動作確認の `未実施` は無い。
- 対象: implementation base / head `1c4a4c86` / `04edc1a5`。引き継いだ commit `13cf3f19`（HEAD と一致・clean、`04edc1a5` は祖先で差分は HANDOFF だけ）。PR #255 の head・状態ブロックの `引き継ぐ commit` も `13cf3f19`、implementation base / head は §0 と一致した。PR の timeline に、修正差分のレビューの comment（2026-12-09 10:28 UTC）より新しい comment・review は無かった。
- 使用した evidence bundle: bundle 3 を §0 の取得案内でこの session から fetch した（status passed、391 file。この worktree に 3 project の Release build を先に作った）。範囲は全部を `04edc1a5` で取り直した物で、bundle 1・2 と B の T1・動作確認の原記録は入力にしていない。
- 判定必須の各項目（どれも原記録をこの session で読んだ）:
  - 全 EditMode 回帰（`cr3-full`）: XML の root `Passed`、total 3733・passed 3657・failed 0・inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx`、`-WithGraphics` なし）・skipped 51（全て既存の 7 class。§5 の表の test は無い）。凍結の条件（failed 0、root `Passed`）を満たす。step の `failed`・Unity の終了コード 2 は Inconclusive による（failed の test は無いので既知の失敗の受容は要らない）。強制の停止なし、compile error 0。XML は commit を持たないので、run の対象は次で確かめた: 実行の worktree は run の開始（10:30:34 UTC）の前に `1365fb70`（`04edc1a5` に HANDOFF だけを足した commit、10:28:35 UTC）へ引き継がれ、直後の patch の連続 run の `series-start` が同じ `1365fb70` を記録し、XML に `04edc1a5` で足した `ContentCachePlaceTests` の 7 case が在る。
  - §5 の表の test: 47 の test の全ての case が `cr3-full` で `Passed`（AC7 の行の `ContentCachePlaceTests` の 5 test を含む）。
  - 誤った実装の patch P1〜P22: 22 件とも §5 の P の各文の誤りを、文が指す所だけで表す（patch の本文を全て読んだ）。P1〜P13・P15〜P17 は判定 C（2 回目）が読んだ物と同じ bytes（P4・P11 の sha256 も一致）。P14 は `04edc1a5` の `Measure` の 3 つの catch で読めない部分木を 0・完全と数える形に当て直した物で、`ConfirmedAbsent` の行には触れず、文の誤りと同じ。P18 は `Exists` の偽を `(0, true)` に戻す、P19・P20 は installer の `RequireWritablePlace(staging)`・`(final)` を外す、P21 は `DeleteEntry` の `RequireWritablePlace(tombRoot)` を外す、P22 は `RemoveRevisionIndexIfLastUnitUnsafe` の 2 つの `SafeToDelete` を外す、でそれぞれ文のとおり。どの patch でも指した AC の名指しの test が赤になり（§7 の実行担当の表と XML が一致）、赤の message は patch が入れた誤りの観測（例: P4 は取得元の段の記録 `ArrivedMeanwhile`、P11 は後の段の写しが `indexes/` に残る、P12 は正常の対照の `UsedBytes` が 0 で正常な entry の directory が無い、P18 は隠した置き場で `UsageComplete` が真、P20 は junction の先への rename、P21 は installed の entry が junction の先へ移る、P22 は reparse point の写しが消える）で、compile error・SetUp の失敗による赤は無い。22 回とも patch を戻した後の tree は HEAD と一致し clean（`series.jsonl` の `restoredToHead`・`statusAfter`）。
  - 実機の case E（`scenario/s43c2/c3`、checkout X の head `04edc1a5`）: 3 case とも `base=ok`・`failure` なし、checkout は元に戻った。(1) E4 で入口 `state=EnteredPlay`、`InGameSession`・`Spring_Cell_0_4` が `stable=true`。(2) E3 の log の長さ 204855 bytes より後の Editor log（`e4-editor-log.txt` が `base/` の `editor-1.log` のその offset より後と一致することを確かめた。offset より前の E2 の `kind=Request units=Season_Spring` の行は範囲の外）に `kind=Request units=Season_Spring state=Succeeded deliveredBytes=5375386 alreadyInstalled=0 repaired=1` が 1 行、取得元の索引（`evidence/E1/1/revision.json`）の `Season_Spring` の `contentBytes` が 5375386。(3) E5 で消した file が在り 29192 bytes、SHA-256 `8b2035d3…f43a` が E3 と同じ。(4) 同じ範囲の `kind=Prefetch units=Season_Spring` は 1 行で `state=Failed`・`repaired=0`（理由は「Installed file set differs from the manifest」の `ArrivalFailure`）。4 つとも AC12 の値に合う。
  - E1 の batch の終了 stall: 実行担当が Harness README の停止規則で止めた（`e1-stall-note.txt` に PID・親・command line・作成時刻・thread 数・CPU 時間の増加・`Terminate` の戻り値と消滅の確認がある）。強制終了した取得は成功証拠にしない規則のとおり、E1 の batch の終了を自然終了の証拠に読まない。AC12 の 4 つの観測は E2E5 の窓のある Editor（`signaled`・終了コード 0・強制なし、止めていない）が取った物で、E1 は取得元へ revision を出す準備である。その出力は止める前に書かれ（`last-unit-result.json` は `state=Released`、11:53:59 UTC。停止は 11:59:03 UTC）、E2 の取得と E4 の取り直しが製品の検証（manifest と hash）を通って同じ bytes を返した（E3・E5 の SHA-256 の一致）ので、case E の入力として使える。
  - `contract-audit`（`cr3-contract-audit.txt`、`1365fb70`）: errors 0、warnings 0。
- 取り直しの範囲: 全部を `04edc1a5` で取り直した物を使い、前の head の証拠は再利用していない。
- 後続スライスへ移送する findings: なし（新しい物は無い。発見 C の M1・M2 はそのまま）。
- 証拠の監査の入力: blind bundle を作り stage した（§0 の C' blind bundle の欄）。凍結した計画（`26e19c3a`）、§5 の今の表と patch の一覧（`4dced92d`。P18〜P22 と AC7 の追加の test を含む）、Phase B の実装結果（`b518fef1` の §6）、C' 自身の前巡の指摘への決定記録 R2・R3（`8269e6b9`）、`docs/handoff` を除く完全 diff と実装 commit の間の差分、B の `04edc1a5` の T1（`ex-t1`・`ex-run-P18`〜`P22`・`ex-red`・`ex-red2`）、bundle 3 の生の証拠の全て、構成の README。HANDOFF の §6 の差し戻しの小節・§7・§8、PR、commit message は入れていない。所見の語で grep し、当たったのは凍結した計画の空の欄の見出し、C' 自身の決定記録、完全 diff の中の test の comment（指摘の名前。実装の bytes）だけだった。
- Unity の実行: なし。
- 担当・モデル: Anthropic、Claude Opus 5.5（A1・A3・B・発見 C・前の実行担当と判断担当と同じ系列の別 session。共通の盲点がありうる）。

## 8. Phase C'

- 担当方式: AI（外部 CLI）。独立レビューは所見を含まない packet（凍結した計画 `26e19c3a` の HANDOFF、`b518fef1` の §6、`docs/handoff` を除く `1c4a4c86..53166a2a` の完全 diff、head の source、規則、T1 の XML）で渡した。PR・HANDOFF §7 は見せていない。
- 状態（工程ごと）: 独立レビュー 完了（2 巡目で阻害なし。Phase D 前の外部レビューの修正差分も阻害なし）、証拠の監査 完了（2 巡目、`04edc1a5` で阻害なし・軽微なし）
- 種別と巡: 独立レビュー 1 巡目（head `53166a2a`、2026-12-09、阻害 2 件で差し戻し）、2 巡目（修正差分 `53166a2a..d230385a`、2026-12-09、阻害なし・軽微なし。IR1-1・IR1-2 とも解消）。証拠の監査 1 巡目（head `e35aad4a`、2026-12-09、判定 C（2 回目）の証拠、阻害なし・軽微なし）。証拠の監査 2 巡目（head `04edc1a5`、2026-12-09、判定 C（3 回目）の全部を取り直した証拠、阻害なし・軽微なし）。巡ごとの所見の全文は PR のコメント。
- 受け取った決定記録の版: 2 巡目に R2・R3（§2 の決定記録、記録 commit `8269e6b9`）だけを渡した（R1 は発見 C の読みなので渡していない）
- 使用した blind audit bundle の取得案内・状態: 独立レビューは bundle を使わず、進行役が commit から作った packet（上）。証拠の監査は判定 C（2 回目）の判断担当が作った blind bundle（取得案内 `evidence-guides/s4-3c-2/s43c2-cprime-audit-guide.md`、399 file、packageSha256 `65607e72…9630`）を加工せずに展開し、head `e35aad4a` の source の関係する部分と規則を添えた packet で渡した（HANDOFF のある worktree の外）。bundle の中を所見の語で grep し、発見 C・判定 C の結論・指摘が無いことを確かめた（当たったのは C' 自身の前巡への決定記録 R2・R3、diff の中の code の comment、実行担当の script の取り直しの範囲を指す 1 行）。決定記録は R2・R3 のまま新たに渡していない。2 巡目は判定 C（3 回目）の判断担当が作った blind bundle（取得案内 `evidence-guides/s4-3c-2/s43c2-cprime-audit-r3-guide.md`、task `s4-3c-2-r3-cprime`、466 file、packageSha256 `95eadac8…7d50`）を進行役が別 session の fetch（status passed）で取得し、加工せずに展開して head `04edc1a5` の source の関係する部分（`BuildContent/Distribution`、13 章、`tools/Harness`、case E の driver）と規則を添えた packet で渡した。bundle の中の指摘の名前は決定記録 R2・R3 と diff の中の test の comment だけ（bundle の README がそう明記）。
- 確認範囲・方法: 静的なレビュー（Unity は実行していない）。独立レビューは凍結した計画 §1〜§5、§6、完全 diff の全部と周辺の source。証拠の監査は凍結した計画 §2・§2.3・§2.6・§5 を正として、全 EditMode 回帰の XML、§5 の表の test の在否と結果、P1〜P17 の patch の本文・filter・赤の test、`d230385a..e35aad4a` の差分（追加の test 2 件だけ）、case E の driver・E3〜E5・取得元の revision・log・SHA-256 を突き合わせた。2 巡目は同じ観点で、全 EditMode 回帰の XML（3733 件）、§5 の表の全 test、P1〜P22 の patch・filter・赤の test・戻した記録、`e35aad4a..04edc1a5` の差分と関係する source、case E の driver・E2〜E5 の原証拠・E1 の停止の note、contract-audit を突き合わせた（3.7 分）。
- 判定: 独立レビューは 1 巡目が阻害の指摘 2 件（差し戻し）、2 巡目が阻害なしで完了。証拠の監査は阻害なし・軽微なしで、証拠は凍結した計画の GO の条件を満たすとした（`d230385a` の証拠は、差分が判定用の test 2 件の追加だけで製品の code・fixture・実機の経路に届かないので `e35aad4a` に使える。P1〜P17 は §5 の指す箇所だけに指定の誤りを作り、名指しの test が patch の誤りで赤）。2 巡目も阻害なし・軽微なし（P1〜P22 とも忠実で名指しの test が赤。E1 の終了の停止は E1 の process の終了を合格の根拠にせず、E2〜E5 の原証拠で case E が成り立つとした）。
- 現在の問いを阻害する findings:
  - IR1-1（I8、AC15）: `ReadPinFile`（`ContentCacheStore.cs:459`）が `File.Exists` の false を「記録なし」として空の保護を返す。`File.Exists` は権限が足りない時も false を返すので、在るが読めない `known-good.json` で保護対象が通常の追い出しに入りうる。
  - IR1-2（I3、§2.1「分類できない物は判定できないに倒す」、AC7 (e)）: 判定の catch（`ContentCacheStore.Sweep.cs:253`〜`:295`）は `ContentDeliveryException`・`IOException`・`UnauthorizedAccessException` だけを捕まえ、`ReadJson`（`ContentDeliveryFiles.cs:112`〜`:120`）と `Execute`（`ContentCacheStore.cs:226`〜`:239`）も他の型を通すので、表に無い型の例外が entry の判定を越えて cache 全体の操作を失敗させる。`ContentCacheDamageTests` は分類の helper だけを見ている。
- Phase D 前の外部レビュー（PR #255 のコメント、2026-12-09、implementation `e35aad4a` の静的な読み。C・C' の証拠が偽という指摘ではなく、その入力に無かった境界）。進行役が code で成り立つことを確かめ、Phase B へ差し戻した:
  - EX-1（I6）: `Measure`（`ContentCacheStore.Sweep.cs:428`〜`:434`）は `File.Exists` と `Directory.Exists` がともに偽なら `(0, true)` を返す。置き場そのものの属性の読みが拒まれると、在る bytes を 0・完全と数え、`MakeRoom` が上限を超える予約を通しうる（IR1-1 と同じ形）。`SafeList`・`Directories` の同じ入口も確かめる。
  - EX-2（base からの退行）: base（`1c4a4c86`）の `MeasureTree` は置き場の reparse point を拒んで投げていたが、今の `Measure` は置き場そのものの reparse point を `(0, true)` とする。その後 installer（`ContentInstaller.cs:107`〜）と `DeleteEntry`（`Sweep.cs:342`〜）は書き先の祖先を確かめずに `staging/<guid>`・`tombstone/<guid>` を作るので、junction の置き場を通して cache の外へ書きうる。補足: `RemoveRevisionIndexIfLastUnitUnsafe` が `SafeToDelete` を迂回する。対処は §6 の「差し戻しの修正（Phase D 前の外部レビュー）」（implementation head `04edc1a5`）。
  - 修正差分のレビュー（`e35aad4a..04edc1a5`、2026-12-09）: 阻害なし・軽微なし（軽微な留保として、`ConfirmedAbsent` の列挙と別 process の作成・削除の間の TOCTOU は凍結した計画の対象外で、この差分で広がっていない）。EX-1・EX-2・補足とも解消とした。外部レビューの担当本人は呼べないので、進行役が外部レビューの所見の全文・修正差分・§6 の小節と決定記録 R3 の追記・R4・head の source・凍結した計画・T1 の XML の packet を作り、Codex CLI `gpt-5.6-luna`（effort medium、read-only、新しい session、2.6 分）が代わりに確かめた（独立性制約あり（A2 に関与した系列））。所見の全文は PR のコメント。
- 後続スライスへ移送する findings: なし
- 残存リスク: Vfx の Inconclusive 25 件は `GraphicsDeviceType.Null` の既知の受容範囲で、graphics のある環境での再検証は見ていない。判定 C・証拠の監査とも Unity の独自の再現はしていない（判定 C の生の証拠に依る）。
- 監査できなかった範囲: 独立レビューは全 EditMode 回帰、P1〜P17、実機の case E（判定 C の担当）、ACL の下の `File.Exists` と未知の例外の Unity 上の再現。証拠の監査は Unity の再実行、PR・remote・インターネット、全 diff の一般的なレビュー、graphics のある環境での Vfx。
- 独立性: 独立性制約あり（A2 に関与した系列）。Codex は Phase A の A2（R3 不変条件の反証）を担った。B・発見 C（Anthropic）とは別系列。
- 発見 C / 判定 C 結論の事前閲覧・設計実装への関与: なし（発見 C の所見・判定 C の結論は渡していない。設計・実装・判定に関与していない）。
- 担当・モデル: OpenAI、Codex CLI `gpt-5.6-luna`、effort medium、read-only の sandbox（独立レビュー 2 巡と証拠の監査は各々新しい session。証拠の監査は 5.2 分）。

## 9. Phase D

- C / C' の突合: 判定 C（3 回目、§7）は `04edc1a5` で GO、新しい移送なし（M1・M2 は移送済みのまま）。証拠の監査 2 巡目（§8）は同じ生証拠から阻害なし・軽微なし。両者の結論は一致し、食い違う所見は無い。両者とも E1 の batch の終了の停止は E1 の process の終了を根拠にせず、E2〜E5 の原証拠で case E が成り立つと読んだ。Phase D 前の外部レビュー（EX-1・EX-2）は修正差分のレビューと外部の再レビュー（PR のコメント、2026-12-09）で解消、追加の阻害なし。残存リスクは §8 のとおり（Vfx の Inconclusive 25 件、Unity の独自の再現なし）。
- マージ判断: owner が 2026-12-09 12:27 UTC に会話で「外部レビューで阻害なし。コメントを確認した後に Phase D をやってマージして後始末して」と指示した。外部の再レビューの条件（判定 C 3 回目の GO と最新 head の証拠の監査の阻害なし）が揃ったので、進行役がマージする。
- 必要な Evidence の保存・取得・必須内容の閲覧確認: 確認済み（2026-12-09、Phase D の担当。Phase D のためだけの再 publish・再取得・Unity の再テストはしていない。同じ bundle の確認済みの結果を使った）。
  - 判定の入力: bundle 3（task `s4-3c-2-r3`、ローカル固定・未昇格、391 file。全 EditMode 回帰・P1〜P22・case E・`contract-audit`）。判定 C（3 回目）の判断担当が別 session の fetch（status passed、391 file）で必須の内容を読んだ（§7）。最終の GO はこの bundle だけに依り、bundle 1・2 は前の head の判定の入力で、今の結論の入力ではない（どちらも task `s4-3c-2` に在り、作成の時点で別 session の fetch を確かめた。§0）。
  - 証拠の監査の入力: 今回の blind bundle（task `s4-3c-2-r3-cprime`、ローカル固定・未昇格、466 file）を進行役が別 session の fetch（status passed）で取得し、監査担当がその展開を読んだ（§8）。前の C' の bundle（task `s4-3c-2`、399 file）は、catalog の上限で fetch が `unconfirmed` になったが、ZIP の SHA-256 と manifest の全件の hash の一致で入力にした（§0）。
  - 最終のレビュー所見: 発見 C、独立レビュー 2 巡、判定 C 3 回、証拠の監査 2 巡、Phase D 前の外部レビューと修正差分のレビュー・外部の再レビューの全文は PR #255 のコメントと git 履歴（本書の §6〜§8）。blind の入力と所見は別の task・別の bundle で分けたまま。
  - 未保存分: B の T1 と動作確認の run（B の worktree の `TestResults/` と外部 root）は判定の入力にしていないので保存しない（B の `04edc1a5` の T1 は今回の blind bundle に写した）。判定 C（3 回目）の実行担当の原 source（その worktree の `TestResults/`）は、Phase D の harvest で case E の supply の行（E4 の `e4-editor-log.txt`）を読んだだけで、正本は bundle 3。
  - 昇格しない理由: 読み手は同じ PC・同じ Windows ユーザーの session と owner で、Cloud・別 host の読み手も owner の昇格の指示も無い。保持は Storage の条件（task の終了 + 30 日）。task の終了は進行役が行う。
  - Evidence の日次清掃 job: 非仮想化の pwsh で `pwsh tools/artifacts.ps1 evidence schedule status --profile osm --config <v2-config>` を実行し、`status` は `passed`（exit 0。scheduler は installed、次の run は 2026-12-10 03:00 local）。参考の観測: job の最後の run（2026-12-08T18:04Z）は `partial`・skipped 98・blocked 18・deleted 0、scheduler の lastResult 2。中身は分けて見ていない（この確認では直さない規則）。
- 取得案内の引渡し確認: 確認済み。取得案内 5 つ（`evidence-guides/s4-3c-2/` の bundle 1・2・3 と C' の bundle 2 つ）は main checkout の git 管理外の取得案内の置き場（worktree の削除で消えない）に在ることを、Phase D の担当が確かめた。bundle 3 の案内は reference・期待 packageSha256・base / head・用途・所在 task・locality `local`・保持条件・引渡し先・取得手順を持つ。C' の案内は所見を含まない。reference と hash の実値は案内だけに在り、本書と PR には書いていない。
- harvest: 済み（2026-12-09、この commit）。13 章の契約は Phase B が実装と一緒に書いたので、足したのは結論・実測・pointer だけ。契約を緩める読みは足していない。
  - 13 章「DIST transport と disk cache の境界」の「壊れと片付け」: 「測った設定」を足した（offline の EditMode の fixture の作り方、誤った実装 22 件がどれも名指しの test で落ちたこと、実機の case の要旨と実測の節への pointer、測っていないもの）。「単位の追加」の「先読み」の「保証しないこと」の受領先を S4-3c-2 から S4-3c-3 に直した（CONTENT_CACHE_STRATEGY §6.3 が送った先。S4-3c-2 はこの範囲を変えていない）。
  - `CONTENT_DIRECTORY_BUILD_FACTS.md`: 節「壊れた単位を要求の取得が直す（Editor、6000.6.9f1）」。判定の run `c3` の E4 の supply の行（先読みの `Season_Spring` は `Failed`・`repaired=0`、要求は `repaired=1`・`deliveredBytes` が索引の `contentBytes` と同じ 5375386、消した file は 29192 bytes なので修理は単位の content の全てを取り直す、要求の組の `acquireMs` 2468・`verifyMs` 669・`totalMs` 3152）、E5 の SHA-256 の一致、1 つの Editor で Play を 2 回、前の 2 run も同じ形、測っていないもの。短縮の率や比べ方は書いていない。
  - CONTENT_CACHE_STRATEGY: §6.1 の S4-3c-2 の行を完了にして結論・契約・実測・後続への pointer を足し、§0 の status に完了を足し、引継ぎ票を次の S4-3c-3 の Phase A に書き換えた（開始の条件「S4-3c-2 の Phase D」を満たすため。§6.1 の順と D-2・D-3 は owner が採用済み）。
  - program: §8 の S4-3c-2 の行を完了に、§5.3 に「壊れた cache の片付けと取得の中の修理」、§8 に「S4-3c-2 から移送した入力」（閉じた入力、S4-3c-3 へ送った入力、今回の GO の範囲、S4-3c-3 の M2 と `control/` の記録の形、S5 の M1 と `Busy`、lock を狭める行の 8.3 の alias・staging の規則の撤去の条件・`Verify` の区間・TOCTOU、未確認のまま残した事項）、§9.1 の利用者表に S4-3c-2 の行を足した。「S4-4b-6 から移送した入力」の S4-3c-2 の項に、S4-3c-3 へ送られたことを書いた。U11 の (t) を閉じた。
  - `docs/README.md`: 「S4-3c-2（完了）」の段落と、戦略の段落に完了の 1 文。
  - 対応不要で閉じた物: 発見 C の未確認（包まれていない例外の分類）は R2 で閉じた。IR1-1・IR1-2・EX-1・EX-2 と補足は §6 の修正で閉じた。
  - slice 用の一時の道具の扱い: 実機の case E の driver `tools/s43c2-cache-repair.ps1` は残す。S4-4b-5・S4-4b-6 の driver と同じく、実機の検証の基盤の利用者として program §9.1 に行を足した（後続の S4-3c-3 の実機の case（根を書いた後の Play）の土台になる）。HANDOFF への参照は、削除の commit で、この harvest の commit の本書を指す形に直す（S4-4b-6 の driver と同じ）。SampleGame の probe の故障の注入（`SampleGameUnitPlayProbe` の単位の file の削除と SHA-256 の読み）は実装の一部で、製品の code と test を変えない停止規則のとおり触っていない。判定 C の連続 run の script・patch の作り方（`run-cr3.ps1`・`mkpatch.py`）と誤った実装の patch は実行担当の worktree の git 管理外に在り、bundle 3 に収録済みなので、repo には入れない。
- 削除確認: 本書は次の commit で削除する（harvest の後）。
- 通常の task 終了・後始末の状態と未完了事項: Phase D の担当は push・マージ・`workflow-task.ps1 end`・worktree の後始末をしていない（進行役が行う）。未完了事項（実装・マージの状態と分けて書く）:
  - 進行役: push、PR #255 の状態ブロックの更新（Phase D の担当の開始の時点で `引き継ぐ commit` が `f93d276a`、状態の行が「証拠の監査（2 巡目）の実施中」のままだった。remote の branch の head は渡された `d07d05bc` と一致したので、更新待ちと読んで引き継いだ）と、本文の C / C' の結果の要約、効果の測定の値、マージ、task `s4-3c-2`・`s4-3c-2-r3`・`s4-3c-2-r3-cprime` の通常の終了、依頼範囲の作業領域（このスライスの worktree、検証用の checkout X、run の外部 root）の後始末。
  - Evidence: bundle は全てローカル固定・未昇格。保持は task の終了 + 30 日。task `s4-3c-2` は catalog が 1 MiB の上限で、fetch が `unconfirmed` になる（中身は ZIP と manifest の hash で照合できる）。
