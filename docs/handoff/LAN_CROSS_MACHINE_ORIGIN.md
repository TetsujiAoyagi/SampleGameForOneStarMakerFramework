# 別の PC からの LAN の取得（S4-3b-2、Phase A）

program [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-3b-2 の行のスライス HANDOFF。

## 0. メタデータ

- type: `slice`
- status: `D`（判定 C の GO、全回帰ゲートの通過（`6d0b97ca`）。Phase D で harvest してマージする）
- branch: `claude/s4-3b-2-lan-fetch`
- implementation base commit: `6471f103`（develop。A1 を始めた時点）
- implementation head commit: `04bed09e`（B の 3 巡目。製品は `269771de` から変えていない）
- A3 凍結記録（承認者・日付・対象 revision・承認の根拠）: owner、2026-12-13、revision 1（この記録を含む commit。SHA は tree の外で渡す）。根拠は owner の言葉「君の方でもphaseCでちゃんと検証出来るかを改めてチェックして」「それ終わったら凍結しようか」（開発用の PC の session が中継した）と、その session の Phase C の検証可能性の点検（F1〜F5）を統合したこと。F3 の port の規則と F4 の電源の設定は owner の作業として残し、凍結を止めない。次担当は Phase B。
- risk: `normal`（理由は §2.4 の D-6）
- owner: TetsujiAoyagi
- created: 2026-12-13
- expires: 2027-01-31
- harvest to: [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「取得元と取得」「まだ保証しないこと」、[18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「宣言からの Play 経路」、[35 章](../../unity/Assets/Docs/Architecture/35-declared-play-path.md)（単位の revision の入口）、[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)、[Harness README](../../tools/Harness/README.md)「実機の検証の scenario」、repo の README「試す」7、program §8 の行と §9.1
- Phase A snapshot の取得案内・状態（必要な場合）: 不要（Git 外の補助 file を A2 に渡さない）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 未生成
- C' blind bundle の取得案内・状態: 未生成（`risk: normal` で証拠の監査を省く予定。§5）
- 引継ぎ票（2026-12-14、判定 C の GO の後）: 次は Phase C の最終段。判定 C の evidence bundle の保存（X の Artifact Storage。証拠は X の `TestResults/judge-c/` と `TestResults/scenario/s43b2x/judge-1214b/`）と、最終の head での全回帰ゲート（[flow.md](../../.agents/skills/osm-workflow/references/flow.md#全回帰ゲート)。`risk: normal` で証拠の監査は省くので、判定 C の GO と外部実装レビューの所見の後に流せる）。外部実装レビューの最後の所見は head `2a374596` で阻害なし。その後の差分は `tools/s43b2-lan-cross-machine.ps1` の `U2` の経路と HANDOFF だけ。必要な権限: Unity（sandbox 外）。停止規則: 既定（終了 stall は Harness README）。引き渡さないもの: なし。下は前の票。
- 前の引継ぎ票（2026-12-14、B の 3 巡目の後）: 次は判定 C の `U2` の取り直し（2 台。Y は Wifi のまま。有線は使えない）。手順は §6 の B の 2 巡目の「判定 C の `U2` の取り直しの使い方」で、新しい head なので新しい RunId にする。driver の `U2` は要求の組の失敗を見るとそのプレイを終えてプレイし直す（最大 3 回。§6 の B の 3 巡目）。判定の読み方もそこに書いた: AC5d は最後のプレイで判定し、失敗した各回は Y の network の event log の切断と突き合わせ、説明できない失敗が 1 回でも在れば NO-GO。製品は変えていないので、`U2` 以外の AC の証拠は `269771de` の判定 C のまま使う。spike の結論は §7 の「`U2` の NO-GO の因果の spike」。下は前の票（経路の説明として残す）。
- 前の引継ぎ票: 次は B（判定 C の NO-GO からの差し戻し。B と発見 C の 3 巡目、上限 4）。読む範囲: §0、§2.3 の AC5d、§5.3 の `U2`、§6、§7 の「`U2` の取り直し（judge-1214a）」と「判定 C の結論」。[新しい事実の分類](../../.agents/skills/osm-workflow/references/phases-and-handoff.md#新しい事実の分類) の「スパイク」に当たる（凍結の条件に関わる失敗で、原因が未確認）: 先に因果を確かめ、その後に B 適応・A 再開・後続スライスのどれかへ分類して記録する。確かめる事: 先読みが 503 で失敗した単位を、要求の組が X へ 1 件の GET も出さずに 1.6 秒で `NotFound`（`No origin could deliver the target`）で終えた経路（`ContentAcquisition.cs` の段 3 で、取得元の試行が全て `Unreachable` か pre-read の失敗で尽きた時だけこの文言になる。試行の内訳は record にも log にも出ていない）。judge-1213c（同じ `269771de`）では同じ順で要求の組が LAN から 1245188 bytes を取って成功したので、順や時刻に依る分岐を疑う。終了条件: 因果が log か限定の再現で確かめられ、分類を記録した時。証拠の所在: X の `D:\repositories\unity\osm-s4j2\TestResults\scenario\s43b2x\judge-1214a\`（`evidence/Serve/1/mock-requests.jsonl`、Y の package `y-judge-1214a-send1.zip`）、展開した物は X の `D:\repositories\unity\osm-s4d5\TestResults\judge-c\y-1214a\`（`base/U2/2/editor-1.log`、`evidence/U2/2/`）。必要な権限: 因果の確認は X の 1 台と模擬の server でよい（2 台は要らない見込み。要るなら判定 C と同じ §5.4）。停止規則: 既定。引き渡さないもの: なし。

## 1. 目的と対象外

- 目的: 別の PC で build・publish した content を、開発者が自分の PC の Editor で LAN の HTTP の取得元から取得して Play でき（手元の上書きを重ねる時と、単位に分けた revision を要求の時点で取る時を含む）、実の 2 台の間の network でも S4-3b の取得元の契約（検証の前に使わない、期限と取消で止まる、止めた後に接続を残さない）が成り立つことを示す。
- 利用者: LAN の別の PC が publish した content を、手元の checkout の Editor で取得して遊ぶ開発者（取得する側）と、publish した PC で static な HTTP の server を立てる開発者（配る側）。
- 対象外:
  - Player が LAN から取ること（S4-5 と §10 の U10）。cloud の取得元、認証、取得の自動の再試行と途中からの再開（13 章「まだ保証しないこと」のまま）。
  - 受け入れ版の literal、transport の protocol の版、CI の Player の改行（S4-3b-3）。
  - 共有 folder（SMB）を取得元にすること（U11 の (ac)）。cache の lock の中の HTTP の待ちの実測（U11 の (bn)）。照会ごとの `HttpClient` と接続の再利用（G19 の調査記録）。
  - 取得元が持つ revision の一覧、base の選び方の規則の変更（S4-3d の行で閉じた形のまま）。
- 現況（develop `6471f103`）:
  - LAN の取得元 `ContentOrigins.Http` と public の取得口 `HttpContentArtifactSource`、server の契約、期限（応答 30 秒・無通信 30 秒）は S4-3b で入った。SampleGame の host は `unity/UserSettings/OSMContentOrigin.json` の `lanBaseUrl` から取得元の列（手元 → LAN）を作り（`ContentOriginSettings.Origins`）、単位の revision の Play には `content:unitOriginHttp` を置く（`ContentDeliveryPlayBridge`）。単位の取得の段も LAN を列に足す（`ContentUnitAcquireStep`）。
  - これまでの実機の確認は同じ PC の loopback の模擬の server（`tools/s43b-lan-server.ps1`）だけで、HTTP の key の Play と単位の HTTP の取得は offline の test だけである（program の「S4-4b-3 から移送した入力」）。
  - 2026-12-13 の手動の通し（README「試す」7）: 開発用の PC（以下 X）で develop `6471f103` から `spring-full` を batch publish し（版 1 の head）、`artifacts/bs2b/transport` を root に `python -m http.server` で 8080 を配った。検証用の PC（以下 Y。Wifi、checkout の root は path 予算の内）の Editor は `lanBaseUrl` だけを取得元にして取得・digest の照合・install（256 file、約 7.2 MB）を行い、経路 Built で Play に入った（EnteredPlay、errors 0）。その後 owner が Y で、LAN から取得した revision を手で InGame まで遊び、変な所は無かったと確かめた（人間の観察で、記録は無く、受け入れ条件の証拠にしない。AC2 は record で取り直す）。確かめていないこと: 上書きを重ねた Play、期限・取消での接続の閉じ方、単位（版 2 の head）の HTTP からの取得と先読み、OSM が server を配るかの判断。X の batch の Unity は head を書いた後に既知の終了 stall で止まり、外から止めた。
  - 実機の検証の基盤（§9.1、Harness の `Scenario*.psm1`）は 1 台の PC の中の checkout と process だけを扱い、別の PC の process を起こす操作は無い。
- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの | 誰がいつ決めるか | 目的からの正当化 |
|---|---|---|---|---|
| UC1 配る（X） | publish の操作（既存）。static な server を publish の root に立てる（server の程序と port は利用者が選ぶ） | head・revision・digest・単位の索引（publish が書く） | 配る側が実行時の操作で | どの機械のどの port で配るかは network の運用で、機械は知らない。OSM は server を配らない（D-1） |
| UC2 取得元を指す（Y） | `OSMContentOrigin.json` の `lanBaseUrl`（既存） | 取得元の列の順（手元 → LAN）、照会と期限 | 取得する側が開発時の設定で、一度 | どの server から取るかは機械が知り得ない唯一の値 |
| UC3 取得して Play する（Y） | 「Acquire content」か Play（既存） | revision と digest（head と信頼の規則）、形（whole / units。head の版）、起動の key、install・選択・記録 | 実行時の操作 / 自動導出 | 既存の操作のまま。このスライスは入力を足さない |
| UC4 上書きを重ねる（Y） | 経路 Built + local edits の Play（既存） | 上書きの計画と照合 | 実行時の操作 / 自動導出 | 既存のまま |

このスライスは利用者の入力を足さない。

- 受けた移送の入力（program の各「移送した入力」の S4-3b-2 の項と §9.1。中身は元の箇所を正とし、ここは受け先だけを書く）:

| 元 | 項目 | このスライスでの受け先 |
|---|---|---|
| S4-0 の A1 が振り分けた入力（S4-3 の項。S4-3a・S4-3b の A1 を経てこの行へ） | 別の PC で build した base と手元の上書きの組み合わせ（Editor） | E2、AC3・AC4 |
| 同上 | 上書きに依存として入った同じ id の物の読み先（別の PC の base では中身が違いうる） | M2（答えは合否にしない） |
| 同上 | §9 の G09（Local miss → LAN hit）・G13（不正 hash・途中切断）を実の LAN で | E1・AC1、I1・AC7 |
| 同上 | §9 の G19（LAN cold の段ごとの計測） | M1 |
| S4-2 から移送した入力（S4-3 の項。同上の経路でこの行へ） | 別の PC で build した base | E2、AC3（Player の側は S4-5） |
| S4-3b から移送した入力 | 本文: 別の PC の base と上書き（Editor）・実の 2 台の LAN・OSM が server を配るか | E2、E1、D-1 と E4・AC6 |
| 同上の S4-3b-2 の項 | DR-1 の (b) と C' の項目: 実の network で期限・取消の後に接続が client の側で閉じるか、止まり続ける server に繰り返し当たった時の蓄積 | I2、AC8〜AC11、M3 |
| S4-3c から移送した入力の S4-3b-2 の項 | DR-1 の (a): 捨てた send・read の linked source を破棄しない時の資源の閉じ方 | E5・AC12（D-2: 測らずに形で閉じる） |
| S4-4b-1 から移送した入力の S4-4b-2 の (7)（S4-4b-2 から移送した入力で受領先をこの行へ） | HTTP の取得元から単位を取る経路（要求の時点の追加を含む） | E3、AC5 |
| S4-4b-3 から移送した入力の S4-3b-2 の項 | HTTP の取得元から単位と版 2 の head を取ること、`content:unitOriginHttp` で渡した Play の供給 | E3、AC5 |
| S4-4b-4 から移送した入力の S4-3b-2 の項 | HTTP の取得元からの単位の記録の写し（`StoreUnitRecordsAsync`） | E3、AC5 |
| S4-4b-6 から移送した入力の S4-3b-2 の項 | HTTP の取得元での先読みと実測 | E3、AC5、M1 |
| §9.1 実機の検証の基盤 | 基盤の上に case を足し、利用者表の自分の行を A3 で確かめ直す | §5.3、§4 の (4)、D-3 |

受けない物: S4-3b から移送した入力の「取得元ができた後の調査記録（G19）」（照会ごとの `HttpClient`）は行が無いまま（§2.5）。U11 の (bn) の HTTP の待ちは U11 のまま。

## 2. 意思決定と受け入れ境界

### 2.1 このスライスが答える問い

別の PC で build・publish した content（版 1 の whole と版 2 の units）を、実の 2 台の間の LAN の HTTP の取得元だけから取って、手元の Editor の Play（上書きを重ねる時と、単位を要求の時点で取って季節に入る時を含む）に使えるか。そのとき期限・取消の後に、取る側の process に接続と資源を残さないか。

### 2.2 進める最低条件

#### 不変条件

- **I1 検証の前の bytes を使わない（実の LAN）:** X の server が返した bytes が head の digest と食い違う時、Y はその revision を install せず、cache に半端な物を残さず、Play の base にしない。
  - 崩しうる経路: HTTP の取得元の照会と取得口が、短い応答・途中の切断を EOF と読む経路（`Content-Length` の扱い。S4-3b で塞いだ）。実の network だけで起きる TCP の分割・遅延の下で、`ContentOriginGuard` が渡した bytes と installer が hash した bytes の対応が崩れる経路。単位の取得（`ContentUnitAcquisition`）が単位の file を HTTP から読む経路（loopback でも未測定）。
  - 探索した境界: `ContentArtifactSource.cs`（`HttpContentArtifactSource`）、`HttpContentOrigin`、`ContentOriginGuard`、`ContentUnitAcquisition` の読みの呼び出し。installer の内部は S4-3a・S4-3b の範囲で変えていないので洗っていない。
  - 未確認: Wifi の再接続の間の挙動。
- **I2 期限・取消の後に接続を残さない:** Y の取得が期限か利用者の取消で終わった後、Y の Unity の process は X の server への TCP の接続を閉じる。止まり続ける server に繰り返し当たっても、接続の数は増え続けない。
  - 崩しうる経路: head と `transport.json` の照会は、期限・失敗のその場で取得口を閉じる（`IndexedContentOrigin` の照会の後片付け）。content の file の取得口の応答の期限の経路は send の task を捨て、`HttpClient` の中断に頼る（`ContentArtifactSource.cs` の 117〜170 行）。Unity の Mono の HTTP の handler が捨てた send の下の接続を中断するかは未確認（program の「S4-3b から移送した入力」の S4-3b-2 の項、DR-1 の (b)）。読みの期限の経路は `_response.Dispose()` で解く（212〜254 行）。捨てた send・read の linked の `CancellationTokenSource` は破棄しない（120・212 行の注記。DR-1 の (a)）。照会ごとに `HttpClient` を作り、取得口の `Dispose` で閉じる（174 行）。接続が残るなら、`HttpClient.Dispose` が Unity の Mono で下の接続を閉じない場合を疑う。
  - 探索した境界: 上の file と、取得口を閉じる `ContentOriginCallScope` の寿命の規則（13 章「stream と取得口の寿命」）。Mono の handler の内部は読めないので、実の network の観測で答える。
  - 未確認: Wifi で接続が切れた後の client の側の socket の状態（I2 の case は有線の X と Wifi の Y の間の 1 経路だけ）。Runtime の単位の供給（起動の組と先読み）が止まる server に当たった後に Play を止める順（§2.5 へ送る）。
- **I3 上書きの照合を縮退しない（別の PC の base）:** 別の PC の base に重ねた上書きは、計画と登録の identity が一致した時だけ載り、上書きの root は手元の版、上書きに入らない root は base の版で出る。照合が失敗すれば base だけの Play に縮退せずに止まる。
  - 崩しうる経路: 別の機械の base の記録と手元の計画の入力（`sourceFiles`・`sourceClosure`）の照合（`ContentOverlayStartup`、S4-3a の Built + local edits の経路）。base の bytes が別の機械の build で違う時に、手元の判定が同じ PC の前提（同じ `Library`）に頼る経路。
  - 探索した境界: S4-3a の S8 の測定の経路（実測の事実「別の `Library` の base と手元の上書き（Editor）」）。照合の code は変えない。
  - 未確認: 上書きに依存として入った同じ id の物の読み先（M2 で測る。答えは合否にしない）。

#### 成立条件

- **E1 whole:** Y の Editor が X の publish（版 1 の head）を LAN だけから取得・照合・install し、経路 Built の Play で Title から「スタート」で InGame の `Player ready` まで進む。
- **E2 上書き:** E1 の base に Y の手元の上書きを重ねた Play（経路 Built + local edits）が、上書きの root を手元の版、上書きに入らない root を base の版で載せる。
- **E3 units:** X が publish した単位に分けた revision（版 2 の head）を、Y の Play が `content:unitOriginHttp` の LAN の取得元から起動の組として取り、季節に入る前の先読みを LAN から済ませて季節に入る。単位の記録の写し（`StoreUnitRecordsAsync`）が LAN から取れている。先読みが済んでいない単位を要求した時、その要求の組（`Request`）が LAN から取って登録し、Scene の解決が成り立つ。
- **E4 第三者の static な server:** E1 と E3 の取得は、OSM の外の static な server（`python -m http.server`）でも成り立つ（D-1 の根拠）。
- **E5 linked source の破棄:** `HttpContentArtifactSource` は、期限か取消で捨てた send・read が後で終わった時に、終わり方（成功・取消・失敗）に依らず、その linked の `CancellationTokenSource` を破棄する（DR-1 の (a) を形で閉じる。§2.4 の D-2）。

### 2.3 受け入れ条件

検証する条件を各行の右に書く。実機の case の ID は §5.3 の検証経路の ID。

| ID | 受け入れ条件 | 条件 | 証拠 |
|---|---|---|---|
| AC0 | 各 case の前に、Y の検証用の worktree の既定の手元の root（`artifacts/bs2b/transport`）が存在せず、`OSMContentOrigin.json` が `originRoot` を持たない（`L1` だけは例外。§5.3）ことを記録する。各 case の証拠に、driver が読んだ ready の内容の写しを残し、全 case で同じ内容である。X の publish の source の commit と Y の worktree の HEAD が同じ implementation head である（D-8）。X と Y の Unity の版と `core.autocrlf` を記録する（program の行の Q3 の前提）。Y の検証用の worktree の `git status --porcelain` を各 case の前と後に記録し、Unity が自動で足す package（`Packages/manifest.json`・`packages-lock.json` の X との差）と生成する file を記録する（D-14） | 全 AC の前提 | driver の記録、X の publish の結果 file |
| AC1 | E1 の case（`W1`）で、Y の取得の結果が `Acquired`、手元の取得元の試行が `NotFound`、LAN の取得元の試行が成功、install した revision と digest が X の publish の結果 file（X の証拠。ready の値ではない）の revision と `transport.json` の SHA-256 と同じ | E1 | Y の取得の結果・試行、Console の `[ContentAcquire]`、X の publish の結果 file |
| AC2 | `W1` の Play の record の由来が `ContentDirectory`・受け入れ根拠が `VerifiedDigest`、InGame の `Player ready` の log が出る、record の Error と Exception が 0 | E1、I3 の前提 | Play の record、Editor log |
| AC3 | E2 の case（`O1`）で、base は Y が LAN から取得した物（`O1` の base の取得の試行が LAN）で、上書きの計画の `overlayCheck=matched`、上書きの root の load の記録は上書きの identity・由来 `ContentOverlay`・受け入れ根拠 `RecordedBaseMatch`、上書きに入らない root（`HpGauge`）は X の revision と digest・`ContentDirectory`・`VerifiedDigest`、画面の token が固定 patch の版。S4-3a の S8 と同じ観測の形 | E2、I3 | Play の record、eval の観測 |
| AC4 | 上書きの照合の失敗の判定の既存の test（`SampleGame.Tests.Editor.Build.PlayEntryOverlayRecordTests` の全件。計画した上書きの登録が無い・identity が違う・計画に無い登録を不一致にする）が `Passed`。実機の case を置かない理由: 照合は計画と登録の identity の比較で、base を作った機械に依らない。別の PC の base で検証が通った（`VerifiedDigest`）まま照合だけを失敗させる入力を、製品の口を通して作れない（記録の digest を変えると install 済みの検証で先に止まり、照合の経路に届かない） | I3（失敗経路） | 判定 C の限定 run |
| AC5 | E3 の case（`U1m`。模擬の server）で、Y の Play の起動の key に `content:unitOriginHttp` が X の URL で入り（`content:unitOriginDirectory` は在っても存在しない directory を指す）、X の server の記録に、起動の組の単位の `transport.json` と content の file、単位の記録、先読みの単位の GET がある。先読みの log が完了を示し、季節に入る（S4-4b-6 の E2〜E4 と同じ観測の形）。単位の記録の写しの file が cache に在り、中身が X の単位の記録と同じ bytes | E3 | Play の record、先読みの log、cache の listing と SHA-256、X の server の requests.jsonl、X の publish の結果 file |
| AC5d | 要求の時点の取得の case（`U2`。模擬の server が単位の file を遅い転送で返す接頭辞。§5.3）で、季節に入る要求の後の単位の供給の記録（既存の log の `kind`・`units`・`deliveredBytes`・`alreadyInstalled`）に、次を全て満たす組が 1 つ以上在る: 種類が `Request`、成功、その組自身の `deliveredBytes` が 0 より大きく、組の単位のうち少なくとも 1 つが `alreadyInstalled` でなくその組で取得された（同じ単位を `Prefetch` の組が先に取得していない。単位の identity と、記録の中の `Prefetch`・`Request` の組の順で照合する）。その単位の `transport.json` と content の file の GET が X の server の記録に、`U2` の接頭辞と試行で対応付けて在る（Y の要求の時刻と X の GET の時刻を直接比べない。§5.4 で約 5 秒の差を観測した）。その単位が登録され、季節の Scene の load が成功する（Play の record の Error と Exception が 0）。そういう組が無ければ（走っていた先読みが同じ単位を取って `Request` が install 済みで成功した場合を含む）観測不成立で NO-GO（遅い転送の速さを直して取り直す） | E3（要求の時点） | 単位の供給の記録（組の種類・単位・`deliveredBytes`・`alreadyInstalled`・順）、X の server の requests.jsonl、Play の record |
| AC6 | `W1`・`U1`（`python -m http.server`）で AC1・AC2 と、AC5 のうち X の server の記録を除く条件が成り立ち、`W1m`（模擬の server）で AC1・AC2 が成り立つ | E4、E1、E3 | 同上 |
| AC7 | 改ざんの case `T1`（whole。模擬の server が content の file の 1 byte を反転する）で、Y の取得の結果が `IntegrityFailure`、cache の `installed/` にその revision が無く `staging/` が空、続く Play は取得を始めて同じ失敗で止まり base にしない | I1（失敗経路） | Y の取得の結果、cache の listing、Play の試行の記録 |
| AC7u | 改ざんの case `T1u`（units。起動の組の単位の content の file の 1 byte を反転する）で、単位の取得が失敗し、`installed/` にその単位が無く、Play が単位を欠いた組で起動しない。`T1p`（先読みの単位の 1 byte を反転する）で、その単位が install されず、先読みの log がその単位の失敗を示す | I1（失敗経路、単位） | 同上と、先読みの log |
| AC7t | 途中の切断の case（`T2`。whole。模擬の server が content の file 1 つを `Content-Length` に満たない bytes で切る）で、取得の状態が `NotFound`、LAN の試行の outcome が `Unreachable`、理由が `TransportFailure` に当たる句を含み（整合性の失敗にならない）、cache の `installed/` にその revision が無く `staging/` が空、続く Play は base にしない | I1（失敗経路、§9 の G13 の途中切断） | Y の取得の結果・試行、cache の listing、Play の試行の記録 |
| AC8 | head（`.origin/<contentSet>/<target>.json`）の応答の head の前で止まる case（`F1`）で: (a) 陽性対照: 止まっている間に、Y の Unity の process が X の模擬の server の port へ持つ `Established` の接続が 1 つ以上観測される（観測されなければ観測不成立で NO-GO）。(b) 取得の状態は `NotFound`、LAN の試行の outcome は `Unavailable`、理由は `HTTP response headers timed out` を含み、Y の driver の単調な時計で、取得の開始から結果までが 30〜45 秒（X の stall-start の時刻は request の対応付けにだけ使い、2 台の時計を引き算しない）。(c) 取得の結果の時刻（Y の時計）を起点に、起点＋10 秒より前のある sample から後の全 sample で、その接続（`Established`・`CloseWait`・`FinWait*`）が 0。(d) X の server の記録に、止めた request の client の側の切断の event がある。(e) 捨てた操作の数（D-13 の観測の口。開始の数と後で終わった数）が、起点＋10 秒までに開始＝終わりになる | I2 | Y の `Get-NetTCPConnection` の時系列（時刻つき。Unity の pid で絞った表と、持ち主を問わない表の両方）、捨てた操作の数の時系列、X の server の requests.jsonl |
| AC9 | content の file の 1 つの body の途中で止まる case（`F2`）で、取得の状態は `NotFound`、LAN の試行の outcome は `Unreachable`、理由は `HTTP response body idle timed out` を含み、Y の driver が進捗（渡した bytes）の最後の増加を観測した時刻から結果までが Y の時計で 29〜45 秒（進捗の読みは 1 秒ごと）、AC8 の (a)(c)(d)(e) が成り立つ | I2 | 同上と、進捗の時系列 |
| AC10 | `F2` と同じ止め方の取得を、Play Entry の窓の Cancel で止めた case（`F3`）で、結果が `Canceled`、AC8 の (a)(c)(d)(e) が成り立つ | I2 | 同上 |
| AC11 | `F1` を 10 回続けた case（`F4`）で、各回に AC8 の (a)(c)(d)(e) が成り立ち、捨てた操作の未終了の数（開始−終わり）が 10 回の間に増えない（各回の起点＋10 秒で 0）。Y の Unity の process の handle と thread の数を各回の後に記録する（合否にしない。§2.4 の D-4） | I2（DR-1 の (b) の socket と continuation の蓄積） | 同上と、handle・thread の数の時系列 |
| AC12 | E5 の offline test（§5 の表。send と read のそれぞれで、捨てた後に後で成功・取消・失敗で終わる場合と、read の応答の `Dispose` が投げる場合）が XML に在って `Passed`。各 test は、呼び手が戻った時点で捨てた task が未終了で linked source が未破棄であること、後で終わらせた後に破棄されていることの順を見る。誤った実装の patch P1〜P7（§5）で、それぞれの名指しの test が赤 | E5 | 判定 C の限定 run と patch の run |
| AC13 | 既存の HTTP の取得口と取得元の test（`ContentHttpArtifactSourceTests`、`HttpContentOriginTests`）が全て `Passed` | I1・I2 の非退行 | 判定 C の限定 run |
| AC14 | 模擬の server の offline test（`tools/s43b-lan-server.Tests.ps1`）が通り、追加した面の test を含む: 明示の address と固定の port の bind（既定は今のまま loopback と port 0）、URL の接頭辞から root と program への対応、止まっている間は server から閉じず client の切断（読みが 0 を返す・reset）の時だけ切断の event を書く、ready と stop と証拠の PUT の口は RunId が一致しない時 404、証拠の PUT は上限の大きさを超えれば拒み、受けた bytes をそのまま StateDirectory に書く | §3 の test の道具の非退行 | offline test の出力 |
| AC15 | Phase B の commit が変える file は §3 の責務マップの file と、program・HANDOFF・文書だけ。基盤を変えた場合は `tools/Harness/` の該当の file とその offline test を含めてよく、§6 に変えた理由を書く | 範囲 | `git diff --name-only` |

**測定（答えの中身は合否にしない。記録したことを合否にする）:**

| ID | 測る物 | 記録の置き場 |
|---|---|---|
| M1 | `W1` と `U1` の段ごとの所要（照会、転送、hash、install、登録、初回 Scene まで）を、同じ revision の手元の取得元（X の publish を Y の既定の root の外へ写した directory。`L1`）と比べる（§9 の G19 の LAN cold と local cold） | 判定 C の記録、harvest で実測の事実 |
| M2 | 上書きに依存として入った同じ id の物の読み先: 上書きの root と上書きに入らない root の両方が参照する asset を固定 patch で変え、上書きに入らない root を load した時にどちらの版が出るか（§5.3 の `O3`）。対象の asset が `spring-full` に無ければ `対象なし` と理由を記録し、項目を U11 へ送る | 同上 |
| M3 | `F4` の handle と thread の数と、捨てた操作の開始・終わりの数の推移 | 同上 |
| M4 | `U1m` の要求の組と先読みの組の内訳（先読みが季節に入る前に済むので、要求の組は 0 の見込み。要求の時点の経路は `U2` の AC5d で判定する） | 同上 |

合格例・不合格例（AC8）: 止まっている間に `Established` が 1 本見え、期限の失敗の後 3 秒で 0 になり、X の記録に client の側の切断の event が出る → 合格。止まっている間に接続が 1 本も見えない → 観測不成立で NO-GO（address の形の違い・proxy などで絞りが外れている）。期限の失敗の後も接続が `Established` のまま残り、X の記録の close が server の stop の後にしか出ない → 不合格。接続が `TimeWait` で残る → 合格（client の側が閉じた後の状態。数えるのは `Established`・`CloseWait`・`FinWait*` で、`TimeWait` は数えない）。

### 2.4 担当が決めた事（決定と理由）

- **D-0 開始条件（owner の決定の記録）:** 行の開始条件「別の PC の用意」は、owner が 2026-11-28 に「当面用意できない」と決めていた。2026-12-13 に owner が検証用の PC（Y）を用意し、README「試す」7 の LAN の手動の通しが成功したので、開始条件は満たしたと owner が決めた。program の行と移送の 2 項の「開始条件は別の PC の用意のまま」を同じ commit で直す。
- **D-1 OSM は LAN の HTTP の server を配らない（行が決める事）:** server の契約（13 章「HTTP の取得元」）は GET・404・redirect なし・`Content-Length`・`.` で始まる directory を返すことだけで、一般の static な server が満たす（2026-12-13 の `python -m http.server` の通しと、E4・AC6 で確かめる）。OSM が server を配ると、待ち受けの port・認証・firewall の運用という製品の外の責務を Framework が持つことになり、program §4.4 の責務の境界（BuildSystem は成果物を作り、配信は host か外の道具）に反する。E4 が成り立たなければ、この決定を Phase A の新しい revision で見直す（server の契約の側を一般の server に合わせるか、配るか）。owner が配ると決めれば、それは目的の変更として A を開き直す。
- **D-2 DR-1 の (a) は測らずに形で閉じる:** linked source を破棄しないのは「捨てた task が後で token に触れうる」ためで、捨てた task の終わりに（終わり方に依らず）破棄すれば、その心配は無くなる（資源の寿命を task の寿命に結ぶのが理想の形）。捨てた task が終わらない間は今と同じく残るが、取得口の `Dispose`（`HttpClient.Dispose`）で中断されて終わる前提で、その成否は I2 の観測で見る。loopback で残るかを測ってから直す手順は、直す形が測る前から決まっているので踏まない。public の API と期限・取消の結果は変えない。test の口は internal の追加だけにする（public は変えない。外部計画レビューの P1-3）: (1) 制御の口: 既存の internal の constructor に、省略できる `Func<HttpMessageHandler>? handlerFactory` を足す（既定は今の `HttpClientHandler`）。test は自分の handler で send の task を `TaskCompletionSource` で持ち、応答の content の stream の `ReadAsync` も `TaskCompletionSource` で持つので、send と read が取消の後も未終了であることと、後で成功・取消・失敗のどれで終わるかを test が決める。期限は既存の `wait` の口で先に終わらせる。(2) 観測の口: 同じ constructor に省略できる `Action? abandonedSettled` を足し、continuation の中で破棄の後に呼ぶ。test は callback を待ってから、`wait` に渡された token の `WaitHandle` が `ObjectDisposedException` を投げることで破棄を確かめる（Unity の Mono での挙動は Phase B が最初に確かめ、違えば同じ口で観測できる別の性質を §6 に書く）。**順序:** 捨てる時は、`abandoned` を立てた直後、応答の `Dispose` と遅れた結果の `Dispose` の前に continuation を登録し、continuation の本体は遅れた結果の後片付けを `try` で、linked source の破棄を `finally` で行う。応答の `Dispose` が投げても、登録済みの continuation が破棄する。
- **D-3 2 台の間の調整は HTTP の口で行い、基盤に別の PC の process の操作を足さない（基盤の変更は D-14 の Unity の解決先の引数だけ）:** X の模擬の server は 1 つの固定の port で、URL の接頭辞 `/<case>/` を「publish の root（whole か units）＋その case の fault の program」に対応させる（対応は X の driver が server の起動の前に置く。Y からは program を変えない）。Y は case ごとに `lanBaseUrl` を `http://<-ServeHost>:<port>/<case>/` に替えるだけで、X の記録は path で case に帰属する。Y の driver は ready の口（X の driver が StateDirectory に置いた file を、RunId が一致する時だけ返す）を待ち、最後の case で stop の口を叩く（明示の引数の時だけ）。X の case の body は模擬の server が stop で終わるのを待ってから戻り、`python -m http.server` は短い `TimeoutMs` と `-KillOnTimeout` で起こして case の終わりに基盤が止める（基盤の記録の forced は判定 C で失敗に読まない）。どちらも §9.1 の「補助の process を driver の 1 回の呼び出しの間だけ起動・終了する」のままで、driver は process を自分で止めない。別の PC へ process を起こす遠隔の操作（SSH・WinRM）は、この PC 群に経路が無く（2026-12-13、A1 の確認で SSH の接続先の登録は 0 件）、資格情報と firewall の運用を基盤に持ち込むので採らない。
- **D-4 handle と thread の数は合否にしない:** Unity の Editor の process の handle と thread は取得と無関係に増減するので、閾値を置くと誤った NO-GO と誤った GO の両方を作る。接続の数（AC8〜AC11）で I2 を判定し、handle と thread は M3 として記録する。
- **D-5 Wifi の切断・再接続は測らない:** Y は Wifi だが、問いは「実の 2 台の間で契約が成り立つか」で、無線の品質の評価ではない。切断の注入は X の模擬の server の program（切る・止める）で行う。
- **D-6 risk は `normal`:** 製品の code の変更は `HttpContentArtifactSource` の linked source の破棄だけで（public の型だが、API・結果・期限は変えない）、残りは実機の証拠と test の道具と driver である。program の行も `normal`。並行処理に触れるが、捨てた task の後片付けに限り、取得の結果の決まり方を変えない。独立レビューと証拠の監査は省き、構造・契約のレビュー、判定 C、全回帰ゲートを残す。
- **D-7 単位の case は SampleGame の `spring-full` の単位の revision を使う:** S4-4b-5・S4-4b-6 の driver が出す物と同じ（batch の `-executeMethod` で X が出す）。合成 fixture は LAN の性質を測るのに足りず、実データの大きさ（M1）が要る。
- **D-8 別の PC の base の build は X の develop の head ではなく、このスライスの implementation head:** Y の checkout も同じ head に揃える（Player・base の入力の指紋と上書きの照合を同じ source で行う）。同じ source を別の機械で build することが問いで、source の違いは問わない。AC0 で照合する。
- **D-9 whole と units は publish の root を分ける:** head は root と contentSet ごとに 1 つなので、同じ `spring-full` の版 1 と版 2 を同じ root に置くと後の方が head を上書きする。
- **D-11 Y の証拠は LAN で X へ運び、X の Artifact Storage に保存する:** 新しい host の Artifact Storage は store root の印を発行する手段が repo に無く（[Artifacts README](../../tools/Artifacts/README.md)「実行するprocessの条件」）、別の PC は R2 を直接読まず資格情報のある host で扱う形だけが書かれている（同「別PCで取得したPlayerとContentを使う手順」）。そこで Y の driver は最後の case の後に、自分の run の証拠の directory を 1 つの package（zip）にして SHA-256 を取り、X の模擬の server の `/.scenario/<id>/evidence` に PUT する（RunId が一致する時だけ受け、上限の大きさを超えれば拒む）。X の driver は受けた package の SHA-256 を、Y が同じ request の header で申告した値と、Y の driver の記録に残した値の両方と照合し、一致した物だけを X の run の証拠に入れる。package の名前は RunId と試行を含み、同じ名前の受信を拒む。`Content-Length` に満たない受信と照合の失敗の file は証拠に採らず、失敗として記録する。X の証拠と一緒に、既存の手順で X の Artifact Storage へ stage・publish する。Y の Artifact Storage と新しい host の印の発行は、このスライスの前提にしない。
- **D-13 捨てた操作の数を実機で読む口を置く:** DR-1 の (b) の「continuation の蓄積」は socket が閉じても task が終わったとは限らないので、handle と thread の数では代えられない（外部計画レビューの P1-2）。`HttpContentArtifactSource` に internal の static な 2 つの数（捨てた send・read の数と、そのうち後で終わった数。`Interlocked` で数える）を置き、Y の driver は Play 中・取得の後の読む `eval` で読む（reflection で internal を読むのは観測だけで、製品の挙動を変えない）。数は process の寿命の累計で、case の開始の値からの差で見る。
- **D-14 Y の Unity の解決先と、Y の Editor が足す package:** Harness の Unity の解決先は `Get-ScenarioDefaultSeams` の `UnityRoot`（`D:\UnityEditor`）に固定で、driver が上書きする口が無い（`Set-ScenarioSeam` は offline test 専用）。Y の Unity は Unity Hub の既定の置き場に在る。基盤の `New-Scenario` に省略できる `-UnityRoot` と `-UnityExe` を足して seams に渡し（既定は今のまま。`run-tests.ps1` の `-UnityRoot` と同じ形）、driver の `-Side Fetch` が引数で受けて渡す（space を含む path を許す）。基盤の公開の口の追加なので §3 に載せ、offline test を足す。Y で Unity を開くと、Unity が `com.unity.microsoft.gdk` の 2 つの package を manifest に足し `Assets/Resources/GDKEditionAutoGen/` を作る（X には無い。開発用の PC の担当の観測、2026-12-13）。検証用の worktree でも起きる見込みで、Y の Editor の package の構成は X と違い、worktree は Editor を開いた後に dirty になる。扱い: AC0 で記録し、合否にしない（content の build は X だけで行い、Y の上書きは Y の計画と照合する）。B の後の最初の Y の動作確認で、(1) 基盤の checkout の確認と片付けが、この dirty を拒まないか、(2) `O1`・`O3` の上書きの計画の入力（`sourceFiles`・`sourceClosure`）に入らないか、を確かめる。拒む・入る時は [新しい事実の分類](../../.agents/skills/osm-workflow/references/phases-and-handoff.md#新しい事実の分類) で扱う（driver で checkout を戻す迂回はしない）。
- **D-15 Y の運用:** Y の担当は C の間 session の Keep awake を入れ、driver を background の task として走らせる（Keep awake は turn と background の task の間だけ効く。Y のスリープは AC 1800 秒）。owner が C の間 Y のスリープを切ると確実（owner の作業）。idle・非フォーカスの Editor で `delayCall` が tick しない観測（[editor-eval-facts](../../.agents/skills/osm-unity-editor/references/editor-eval-facts.md)）は、driver が eval で操作するので影響は小さい見込みだが、AC8・AC9 の時間に効かないかを動作確認で見る。Y の事実（2026-12-13）: pwsh 7.7.1、Unity CLI 1.3.0（サインイン済み）、python は無い（Y では要らない）。新しい検証用の worktree の初回の import に約 10 分かかり、URP の global settings の書き換えが起きる（editor-eval-facts）。Y の担当は新しい session か新しい shell で動かす（install の後の PATH）。
- **D-12 模擬の server の port は 8081:** 8080 は手動の通しの python の server が使う。firewall の規則は送り元を Y の address に限る（stop と証拠の PUT の口を LAN の他の機械から叩かせない）。address の値は tracked の文書に書かず、driver の引数と owner の規則に置く。
- **D-10 判定 C の期待は X の証拠から導く:** ready の値は被験の server を通るので driver の案内だけに使い、照合の期待は X の run の publish の結果 file から判定 C の担当が導く。

### 2.5 ここでは答えない問いと所有する後続

| 項目 | 所有 |
|---|---|
| 受け入れ版の literal、transport の protocol の版、CI の Player の改行 | S4-3b-3 |
| Player が LAN から取る、Player での単位の起動と先読み | S4-5 |
| cache の lock の中の HTTP の待ち、片付けの競り | U11 の (bn) |
| 共有 folder の取得元 | U11 の (ac) |
| 照会ごとの `HttpClient` と接続の再利用、thread pool の遅れ | G19 の調査記録（行は無い） |
| Wifi の切断・再接続の下の挙動 | U11 へ新しく足す（D-5） |
| 2 台を超える構成（複数の配る PC、複数の取得する PC の同時の取得） | U11 へ新しく足す |
| 別の PC の base に、Player に無い型を使う上書きを重ねる | S5-1（S4-2 から移送した入力のまま） |
| Runtime の単位の供給が止まる server に当たった後に Play を止める順の後片付け | U11 へ新しく足す |

### 2.6 スライス分割の判断

契機: 独立して失敗しうる未知が複数ある（実の network の接続の閉じ方、単位の HTTP の取得、別の PC の base への上書き、2 台の間の検証経路）。

判断: 分けない。4 つは同じ 2 台の構成と同じ publish の上で 1 回の case の列として取れ、分けると 2 台の用意（X の publish と server、Y の checkout と Editor）を問いの数だけ繰り返す。各未知の成立は別の受け入れ条件（I1: AC7・AC7u、I2: AC8〜AC11、E2・I3: AC3・AC4、E3: AC5）で別に判定でき、1 つの不成立が他の判定を隠さない。ただし 2 台の間の検証経路そのものは他の全ての前提なので、凍結の前に疎通を確かめる（§5.4）。疎通が成り立たなければ、問いを分けずに検証経路の整備を先行の行にする（A3 で owner と決める）。

### 2.7 判定定義

- **GO:** AC0〜AC15（AC5d・AC7u・AC7t を含む）を全て満たし、M1〜M4 を記録した（M2 は `対象なし` と理由でもよい）。
- **NO-GO:** どれかの AC が満たされない。I2 の AC8〜AC11 が満たされない時は、D-2 の破棄が効いているかを切り分け、接続が残る原因が Mono の handler にあるなら、取得口が捨てた時に `HttpClient` を閉じる形を足すか（A 再開の要否は [新しい事実の分類](../../.agents/skills/osm-workflow/references/phases-and-handoff.md#新しい事実の分類) で決める）を記録する。

停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。

- A3 後の例外承認: なし
- 決定記録: なし
- 未決事項: なし（凍結の前に要る owner の作業は §5.4 の「必要な権限」に書く。価値判断ではない）

### 2.8 本文へ転記した実装制約

- `HttpContentArtifactSource` の public の member、期限の既定値、失敗の文の固定の句、`TransportFailure` の振り分けを変えない。
- Unity 側の C# は `record` を使わず、新規・編集する `.cs` の先頭に `#nullable enable` を置く。test で `Task.Delay` / `Thread.Sleep` を使わない（後で終わる send・read は test の handler の `TaskCompletionSource` で起こす）。
- 模擬の server の既定の bind は loopback と port 0 のまま。LAN の address と固定の port の bind は明示の引数だけで行う。
- linked source の破棄は continuation の中で、終わり方（成功・取消・失敗）に依らず行う。continuation を付けた後は、その linked source に触れない。
- Y の case は checkout を使う case にする（基盤は checkout を使わない case の外部 command を拒む）。
- D-13 の数は Unity の process ではなく managed domain の寿命で数える。`F1`〜`F4` は同じ Editor の process で、domain reload をはさまずに行い（driver は case の間に reload が無いことを記録する）、数の初期化や巻き戻りを 0 と読まない（開始の値より小さい読みは観測不成立）。開始の数は continuation の登録の前に、終わりの数は後片付けが済んだ後に数える。期限・取消の前に handler が終わって捨てる分岐に入らなかった時は開始・終わりとも増えないのが正しいので、増えなかった case はその区別（捨てたか否か）を試行の記録と合わせて記録する。
- P7 のように callback が来ない誤りの patch では、test は有限の上限（NUnit の test の上限）で失敗する。無限の待ちや runner 全体の停止にしない。時間の待ちに `Task.Delay` / `Thread.Sleep` を使わない。
- driver は process の起動・終了、worktree の確認、証拠の退避、patch の適用を自分で書かない（§9.1 の境界の規則）。
- path は `tools/path-budget.json` の予算に従う（Y の checkout の root を含む）。

## 3. 責務マップ

| file | 責務 | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 現在行数 → 予想 |
|---|---|---|---|---|---|---|---|
| `unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/Distribution/ContentArtifactSource.cs` | HTTP の取得口 | D-2: 捨てた send・read の linked source を、その task の終わりに（終わり方に依らず）破棄する。D-13: 捨てた操作の数 | 取得口の 1 回の照会の寿命（数は process の寿命） | 変えない | public は変えない。internal の constructor に省略できる `handlerFactory` と `abandonedSettled` を足し、internal static の 2 つの数を置く | `ContentHttpArtifactSourceTests` | 292 → 約 330 |
| `unity/Assets/OneStarMaker/Tests/BuildContent/Distribution/ContentHttpArtifactSourceTests.cs` | 取得口の offline test | AC12 の 7 つの test と、test の handler | — | 変えない | — | — | 239 → 約 420 |
| `tools/s43b-lan-server.ps1` | 模擬の HTTP server（test の道具） | 明示の address と固定の port の bind、URL の接頭辞から root と program への対応、遅い転送の program（bytes / 秒の上限）、止まっている間の client の切断の検知と event、RunId つきの `ready` と `stop` の口（D-3）、RunId つきで上限のある証拠の package の PUT の口（D-11） | driver の 1 回の呼び出し | 変えない | 引数を足す（既定は今のまま） | `tools/s43b-lan-server.Tests.ps1` | 290 → 約 420 |
| `tools/s43b-lan-server.Tests.ps1` | 模擬の server の offline test | AC14 | — | — | — | — | 214 → 約 300 |
| `tools/s43b2-lan-cross-machine.ps1`（新規） | 2 台の検証の driver（`-Side Serve` は X、`-Side Fetch` は Y） | §5.3 の case の列 | 1 回の run | Harness の `Scenario*.psm1`、模擬の server | — | `-DryRun` | 0 → 約 650 |
| `tools/Harness/Scenario.psm1` | 実機の検証の基盤 | D-14: `New-Scenario` に省略できる `-UnityRoot`・`-UnityExe` を足し seams に渡す | 1 回の run | 変えない | 引数を足す（既定は今のまま） | `tools/Harness/tests/Scenario.Tests.ps1` | 887 → 約 900（500 行を超えるが、足すのは既存の seams の値の受け渡しだけで、責務は増えない） |
| `tools/Harness/tests/Scenario.Tests.ps1` | 基盤の offline test | 引数を渡した時に解決先が変わり、渡さない時は今のまま | — | — | — | — | 587 → 約 620 |
| `docs/handoff/PLAY_CONTENT_RESOLUTION_PROGRAM.md` | program | 行の開始条件（D-0）、§9.1 の利用者表の S4-3b-2 の行（A3 で足した。B は基盤を変えた時だけ直す） | — | — | — | docs-audit | 文書 |

- 行数の警報: 新規の driver は 500 行を超える見込み。既存の driver（`s43d-base-selection.ps1` 709 行、`s43b-lan-origin.ps1` 604 行）と同じく 1 つの run の case の列だけを持つ file で、process の扱いは基盤にあるので分けない。`-Side` で 2 つの file に分けると、case の ID と照合の値の定義が 2 箇所になる（同じ事実の 2 箇所）。
- 基盤（`tools/Harness/`）は D-14 の引数のほかは変えない（D-3）。変える必要が出たら、§9.1 の境界の規則のとおり基盤を直し offline test を足し、§6 に理由を書く（AC15 が許す）。B 適応の範囲かを [新しい事実の分類](../../.agents/skills/osm-workflow/references/phases-and-handoff.md#新しい事実の分類) で決める。
- 製品の SampleGame の code は変えない（LAN の列と単位の key は既にある）。

## 4. 実装計画

- 変更対象: §3。
- 順序: (1) `ContentArtifactSource.cs` の破棄と offline test（AC12）。(2) 模擬の server の追加と offline test（AC14）。(3) 基盤の `-UnityRoot`・`-UnityExe` と offline test（D-14）。(4) driver と `-DryRun`。
- Phase B から Phase A へ差し戻す条件: 基盤に別の PC の process の操作が要ると分かった時。`HttpContentArtifactSource` の public の面を変えないと E5 が書けない時。SampleGame の製品の code を変えないと AC1・AC5 が成り立たない時。
- 対象外を維持する方法: 製品の code は §3 の 1 file だけ。driver は Player を起動しない。

## 5. テストとレビュー計画

- 単体テスト: `ContentHttpArtifactSourceTests` に 7 つの test を足す: send と read のそれぞれで「期限か取消で捨てた後に、捨てた task が後で成功で終わる」「取消で終わる」「失敗で終わる」（6 つ）と、「read を捨てる時に応答の `Dispose` が投げる」（1 つ）。後の終わりは test の handler の `TaskCompletionSource` で起こし、時間で待たない（D-2）。各 test は、呼び手が戻った時点で未終了・未破棄、後で終わらせて `abandonedSettled` を待った後に破棄、の順を見る。D-13 の数も同じ test で、開始と終わりが 1 ずつ増えることを見る。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.BuildContent.Distribution.ContentHttpArtifactSourceTests|OneStarMaker.Tests.BuildContent.Distribution.HttpContentOriginTests|SampleGame.Tests.Editor.Build.PlayEntryOverlayRecordTests`
- 判定必須テスト:

| AC | test の完全名 |
|---|---|
| AC12 | `OneStarMaker.Tests.BuildContent.Distribution.ContentHttpArtifactSourceTests` の 7 つの新しい test（send・成功、send・取消、send・失敗、read・成功、read・取消、read・失敗、read・Dispose が投げる。Phase B は名前を HANDOFF §6 に書く。判定 C は §6 の名前で照合する） |
| AC13 | `ContentHttpArtifactSourceTests` と `HttpContentOriginTests` の全件 |
| AC4 | `SampleGame.Tests.Editor.Build.PlayEntryOverlayRecordTests` の全件 |

  限定 run の filter は起点 `-Filter` と同じ。実機の証拠は §5.3 の case の列。
- 誤った実装の patch:

| patch | 言明 | AC | 名指しの test |
|---|---|---|---|
| P1 | 捨てた send が後で終わっても linked source を破棄しない（今の形に戻す） | AC12 | send・成功、send・取消、send・失敗 |
| P2 | 捨てた read が後で終わっても linked source を破棄しない | AC12 | read・成功、read・取消、read・失敗 |
| P3 | 捨てた send の linked source を、後で成功で終わった時だけ破棄する | AC12 | send・取消、send・失敗 |
| P4 | 捨てた read の linked source を、後で成功で終わった時だけ破棄する | AC12 | read・取消、read・失敗 |
| P5 | 捨てた send の linked source を、後で成功で終わった時は破棄しない | AC12 | send・成功 |
| P6 | 捨てた read の linked source を、後で成功で終わった時は破棄しない | AC12 | read・成功 |
| P7 | read を捨てる時の continuation の登録を、応答の `Dispose` の後に置く（今の順） | AC12 | read・Dispose が投げる |

  patch は破棄の呼び出しか登録の位置だけを変え、`abandonedSettled` の呼び出しは残す（残さないと test が待ちで止まり、赤の理由が破棄の有無でなくなる）。
- 全回帰ゲートの適用除外: なし（製品の code を変えるので最終の head で 1 回流す）。
- 全回帰ゲートの実行条件: `-WithGraphics` を付けて流す。
- 統合・Unity テスト: 上の限定 run だけ。
- 判定 C の照合 script の方式: 判定 C の offline 実行（AC の照合は record・log・cache の listing・`Get-NetTCPConnection` の時系列・X の server の記録から判定 C の担当が書く。期待は X の run の publish の結果 file と server の記録から導き（D-10）、製品の分類を使わない）。
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、offline の Pester / .NET テスト。
- 高コスト証拠: なし（X の batch の publish は数分で、取り直せる）。
- 人間の判断が必要な条件: なし（見た目の判断は無い。画面の token は eval で読む）。

### 5.3 操作・実行時の検証経路

**構成:** X = 開発用の PC（有線）。implementation head の検証用の worktree で batch の publish を 2 つ（whole と units。同じ head。publish の root を分ける。D-9）行い、2 つの server を補助の process として起動する: `python -m http.server`（whole の root と units の root に 1 つずつ、port は 8082 と 8083。python の app の受信の規則で届く。case の終わりに基盤が止める。AC6 の第三者の server）と、模擬の server（固定の port 1 つ、LAN の address で bind、URL の接頭辞 `/<case>/` ごとに root と fault の program を持つ。D-3）。X の batch の publish の終了 stall は [Harness README の停止規則](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) に従う（結果 file の完成の後に止めた run は、publish の結果として使う）。Y = 検証用の PC（Wifi、checkout の root は path 予算の内）。同じ head の検証用の worktree（checkout を使う case）の窓のある Editor で、取得・Play・観測を行う。

**順序と 2 台の調整（D-3）:**

1. X の担当が `pwsh tools/s43b2-lan-cross-machine.ps1 -Side Serve -RunId <id> -BindAddress <X の LAN の address> -Port 8081` を起動する（8080 は手動の通しの python の server が使うので、模擬の server は 8081 に固定する。D-12）。publish の後に、接頭辞の対応（case ごとの root と program）を置いて server を起動し、ready の file（RunId、publish の結果の写し、各 server の port と接頭辞）を StateDirectory に置く。模擬の server は `/.scenario/<id>/ready` でその file を返す（RunId が違えば 404）。
2. Y の担当が `pwsh tools/s43b2-lan-cross-machine.ps1 -Side Fetch -RunId <id> -ServeHost <X の address> -Port 8081 -UnityRoot <Y の Unity の置き場>` を起動する（D-14・D-15）。driver は ready の口を待ち、URL は `-ServeHost` と port と接頭辞から組み立てる（X が申告する address を使わない）。ready の内容は driver の案内だけに使い、各 case の証拠に写しを残す（AC0）。
3. Y の case の列（各 case は新しい cache root、各 case の前に AC0 の前提を記録）: `W1`（whole、python）→ `W1m`（whole、模擬）→ `L1`（ready が指す whole の directory を HTTP で Y の既定の root の外へ写し、`L1` の間だけ `originRoot` に置き、終わったら設定と写しを消す。M1 の比較）→ `O1`（上書き。base は `W1` と同じく LAN から取る）→ `O3`（M2）→ `U1`（units、python）→ `U1m`（units、模擬）→ `U2`（units、模擬の遅い転送の接頭辞。起動の組の後、先読みの終わりを待たずに季節に入る要求を送る。遅い転送の速さは、全ての単位の先読みに季節に入る操作の数倍の時間がかかる値を Phase B が `U1m` の所要から決めて §6 に書く）→ `T1`（whole、反転）→ `T1u`（units、起動の組の単位を反転）→ `T1p`（units、先読みの単位を反転）→ `T2`（whole、content の file 1 つを途中で切る）→ `F1`（head の前で止める）→ `F2`（content の file 1 つの body の途中で止める）→ `F3`（`F2` と同じ止め方で Cancel）→ `F4`（`F1` を 10 回）→ 自分の run の証拠を package にして証拠の PUT の口へ送る（D-11）→ 最後に stop の口を叩く（`-Stop` の明示の時だけ。`-Only` で一部をやり直す時は叩かない。証拠の送信は `-Only` でも行い、package の名前に試行を入れる）。
4. X の case の body は模擬の server が stop か上限（既定 3 時間）で終わるのを待ってから戻り、python の server は case の終わりに基盤が止める（D-3）。受けた Y の証拠の package の SHA-256 を照合し（D-11）、server の記録と一緒に証拠に退避して終わる。

**観測:**

- Y: Play の record（eval）、取得の結果と試行（取得元の id・outcome・理由）、Console と Editor log の `[ContentAcquire]`・先読みの log・単位の供給の log、cache の listing と SHA-256、`Get-NetTCPConnection` の時系列（各 sample に時刻。取得の開始の前、止まっている間、期限・取消の結果の時点、その後 1 秒ごとに 15 秒。Unity の pid で絞った表と、X の address と port だけで絞った表の両方。address は IPv4 と IPv4 写像の IPv6 の両方の形で照合する）、`F4` では各回の後の process の handle と thread の数。`F1`〜`F4` では D-13 の捨てた操作の数（取得の開始の前、結果の時点、その後 1 秒ごとに 15 秒）。時間の判定は全て Y の driver の単調な時計で測る（AC8・AC9）。
- X: 2 つの publish の結果 file、模擬の server の requests.jsonl（接頭辞で case に帰属。client の側の切断の event を含む）。python の server の access log は取らない（基盤は補助の process の出力を捕まえない。python の case は Y の試行の記録と AC0 の前提で LAN から来たことを示す）。
- 固定 patch: `O1`・`O3` は S4-2 の固定 patch と、M2 の asset を変える patch（Phase B が `spring-full` から選ぶ。選び方は「上書きの root と、上書きに入らない root の両方の閉包にある asset で、eval で値を読める物」）。
- 証拠の置き場: X の run の証拠の directory（Y の証拠は D-11 の package として入る）。判定 C の evidence bundle は X で作り、X の Artifact Storage から渡す。

### 5.4 未知の操作経路の疎通と必要な権限

**凍結の前に確かめる事:** 次を Y と X の担当が、Unity を使わずに 1 回ずつ確かめ、結果をここに書く。Unity・Build を要る確認は判定 C の前の動作確認で行う。

1. Y で AI の担当（session）が動き、Y の checkout で git の fetch と、検証用の worktree の作成と片付けができる。
2. Y から X の模擬の server（LAN の address と固定の port で bind）へ GET が届く（X の Windows の firewall の受信の許可が要る。2026-12-13 の通しは python の 8080 だけ）。
3. Y の process が保持している TCP の接続（X の 8081 で受けて閉じずに保つ一時の listener への接続）を、Y で `Get-NetTCPConnection` が `Established` で観測でき（陽性対照）、閉じた後に消える。
5. Y から X の 8081 の一時の listener へ短い package を PUT し、X で受けた bytes の SHA-256 が Y の申告と一致する（D-11 の受信と照合。X の Artifact Storage への保存は既存の経路で、ここでは確かめない）。
4. Y の run の証拠を判定 C の担当が読める経路。D-11 で、LAN で X へ運び X の Artifact Storage に保存する形に決めた（疎通 2 と同じ port を使うので、追加の確認は 2 に含まれる）。

**疎通の結果（2026-12-13、Y の担当が読み取りだけで確かめた。Unity・資格情報は使わない）:**

- 1: Y の担当（session）が動いている。Y の checkout で `git fetch origin` は exit 0（認証なし）。worktree の作成と片付けは下の spike で確かめた。
- 2: 成立（2026-12-13）。owner が X に port の規則（TCP 8081 の受信、送り元は Y の address だけ、profile は Private と Public）を入れた。X の有線の接続は Public で、pwsh・powershell の app の規則は無いので、通ったのは port の規則による。X の担当が pwsh の `TcpListener` を X の LAN の address の 8081 だけに bind した一時の listener を立て、Y の担当が確かめた: `Test-NetConnection` は成功、`Invoke-WebRequest` の `GET /probe` は 200 で本文は期待どおり。X の listener の log に、Y からの接続と `GET /probe` の要求の行が残った。確認の後に listener は止めた。8080 は python の app の規則で届いている（既存の 8080 の port の規則は Private にしか効かない）。
- 3: 管理者でない PowerShell で `Get-NetTCPConnection` は拒否されずに動く。python の server へ GET した直後には自分の接続が見えなかった（server が閉じる短い接続のため）。保った接続の陽性の観測は下の spike で確かめた。
- 2 の追加（2026-12-13、Phase B の間の owner の報告）: owner が X の既存の port の規則 OSMLanTest を TCP 8081〜8083 に広げ、Y からの疎通を確かめた。python の server の 8082・8083 は app の規則に依らずに届く（下の「必要な権限」の 8082・8083 の作業は済んだ）。
- 4: Y に Artifact Storage の store root は無く、新しい host の印を発行する手段も repo に無いので、D-11（LAN で X へ運び X の Artifact Storage に保存）に決めた。受信と照合は下の spike の 5 で確かめた。X の Artifact Storage への保存は既存の経路で、最終の証拠が判定 C から読めることは判定 C のゲートで確かめる。

**凍結前の spike の結果（2026-12-13、Y は PowerShell 5.1・管理者でない。X は pwsh の `TcpListener` を X の LAN の address の 8081 だけに bind した一時の listener。Unity・資格情報は使わない。確認の後に listener を止めた）:**

- 1（worktree）: Y で `git fetch origin` は exit 0。`worktree add --detach <scratch> origin/claude/s4-3b-2-lan-fetch` は exit 0（detached HEAD `0ab299ce`、8414 file）。`worktree list` は 2 行になり、`worktree remove` は exit 0 で、その後は checkout の 1 行だけ、scratch の path は無い。成立。
- 3（接続の観測）: Y の process が接続を保っている間、`Get-NetTCPConnection -OwningProcess $PID -RemotePort 8081` は `Established` を返した（陽性対照）。閉じた 1 秒後は `FinWait2`、2 秒後から 15 回は該当なし。X の listener は、Y の close を読みが 0 を返したことで検知して閉じた。成立。AC8 の (c) が `FinWait*` を数えて 10 秒の窓を置く形と合う。
- 5（証拠の PUT）: Y が 721 bytes の zip を SHA-256 の header つきで PUT し、200 が返った。X は受けた 721 bytes の SHA-256 が header と一致することを確かめ、file を後から計算し直しても同じ値だった。成立。
- 時計: 同じ出来事の時刻は、X の方が Y より約 5 秒進んでいた。AC8・AC9 の時間を Y の時計だけで判定し、X の時刻を対応付けにだけ使う形の根拠になる。

**必要な権限（owner の作業。価値判断ではない）:** Y で AI の担当を動かすこと（Unity の Editor の起動を含む）、X の firewall で python の server の 8082・8083 の受信を、送り元を Y の address に限って Private と Public の両方で許すこと（2026-12-13 に済んだ。上の 2 の追加）、C の間 Y のスリープを切ること（D-15）、X の firewall で模擬の server の port 8081 の受信を、送り元を Y の address に限って許すこと（port の規則。D-12。2026-12-13 に owner が入れた）。X の Artifact Storage の stage・publish は既存の事前承認の範囲（[レビュー証拠](../../.agents/skills/osm-workflow/references/review-evidence.md#保存先とリモートへの配布)）。

**凍結前の小さな spike（外部計画レビューの P1-4。結果は下）:** 3 と 5 と、1 の worktree の作成と片付けは、模擬の server を実装する前でも、X の担当の一時の listener（pwsh の `TcpListener`。受けて保つ、PUT を受けて書く）と Y の担当の命令で確かめられる。Unity は使わない。結果をこの節に書いてから凍結する。

**不成立の時:** 1 が成り立たなければ、検証経路が成立しないので凍結しない（人間が Y を操作して代わりに見ることを既定にしない）。2〜4 が成り立たなければ、代わりの経路（port、観測の口、証拠の渡し方）を決めてから凍結する。2 は成立した。

### 5.5 担当

- A0/A1 主担当・A3 統合: AI。
- 独立レビュー・証拠の監査: 省略（`risk: normal`、D-6）。

### 5.1 A2 の独立レビューと A3 の採否

- A2 の入力版: 固定 base `6471f103`（code と規則は `git show 6471f103:<path>` で読んだ。clean な detached checkout の代わりに、変わらない commit の object から読んだ）、HANDOFF の固定 copy の sha256 `a663aaec8eb9335691a24efd89b9c1600e303b957bbd8fbfab00f8cc6f9bb985`、program の差分の sha256 `2d408cbb50f87b9962281e0dc341e97df5f2f9baaba5338558e6a6eebd04626c`。3 件とも同じモデルの別の subagent で、互いの所見を見ていない（同じ系列なので共通の盲点がありうる）。
- **R-P 目的レビュー**（入力は目的・利用者の原文だけ。sha256 `7a9fb8a74f96a42805a7ec59c3b64f946915f44ce871603f5fc42416cc0a42d5`）: 保証すべき物 9 項目と作らない物 9 項目。初稿との突き合わせ: 保証の 9 項目は全て AC に対応がある（検証の前に使わない: AC7・AC7u、base と取得の食い違いを混ぜない: AC3・AC4、単位の revision が見える: AC5、期限・取消で止まる: AC8〜AC10、接続を残さないことを取る側から観測し配る側と突き合わせる: AC8 の (a)(c)(d)、配る側の固有の状態に依存しない: AC1（別の PC の publish を LAN だけから取る）、static な server で足りる: AC6・D-1、network の失敗で古い・不完全な content で進まない: AC7・AC8〜AC10）。作らない物は、初稿が作る物と重ならない（server・認証・自動発見・push・選択の UI・再試行の層・契約の変更・Player・配る側の上書き・常設の CI は、どれも作らない）。driver は 1 つの run の case の列で、常設の基盤ではない。目的・利用者の文言は変えない。
- **R-A アーキテクチャゲート:**
  - B1（阻害、採用）: 破棄を決まった結果の出る test にする口が無い。→ D-2 に internal の `abandonedSettled` と観測の方法を決め、§3 の公開面に書いた。場面を「後で取消・失敗で終わる」に直した。
  - B2（阻害、採用）: case ごとの fault の選び方。→ D-3 を、1 つの固定の port と URL の接頭辞ごとの root と program の対応に決めた（受け入れ条件の反証の R5 の (c) の案。B2 の案の「program ごとに instance」より firewall の許可が 1 つで済む）。
  - B3（阻害、採用）: X の補助の process の止め方。→ X の case の body が模擬の server の終わりを待ち、python は短い `TimeoutMs` と `-KillOnTimeout` で基盤が止める形に決めた。python の access log は観測から外した。AC15 は基盤を変えた時の file を許す形にした。
  - N1（採用）: 破棄は終わり方に依らず、continuation の後は触らない → §2.8。D-2 の「資源の残りも無くなる」を直した。
  - N2（採用）: ready は StateDirectory の file を返すだけ、RunId 不一致は 404、明示の address だけに bind → D-3・AC14。
  - N3（採用）: §9.1 の利用者表の S4-3b-2 の行を A3 で program に足した。
  - N4（採用）: Y の case は checkout を使う case → §2.8・§5.3。
  - N5（同意）: driver を 1 file。
  - N6（採用）: HANDOFF からモデル名を外した（§5.5）。
- **R-V 受け入れ条件と検証経路の反証:**
  - R1（阻害、採用）: 既定の手元の root と `content:unitOriginDirectory` は常に入る。→ AC0（既定の root が無いことの記録）、AC1（手元の試行が `NotFound`）、AC5（LAN から来たことを X の server の記録で示す）、`L1` の写し先と設定の後始末を §5.3 に書いた。
  - R2（阻害、採用）: `Unavailable` は取得の状態に無い。→ AC8・AC9 を状態・試行の outcome・理由の句で書き分け、F1 は head、F2・F3 は content の file 1 つを止めると固定した。
  - R3（阻害、採用）: 陽性対照と、client の切断の event の定義。→ AC8 の (a)(d)、AC14（止まっている間は server から閉じず、client の切断の時だけ event）、持ち主を問わない表、IPv4 写像の形。
  - R4（阻害、採用）: 後で取消・失敗で終わる経路。→ 4 つの test と P3・P4。
  - R5（阻害、採用）: head の衝突、port、fault の切り替え。→ D-9（root を分ける）、固定の port、接頭辞（D-3）。
  - R6（阻害、採用）: 単位の失敗経路。→ AC7u（`T1u`・`T1p`）。
  - R7（阻害、採用）: `O2` は照合の経路に届かない。→ 実機の `O2` をやめ、AC4 を照合の判定の既存の test の非退行にした（理由は AC4 の行）。
  - N1（採用）: 起点、sample の時刻、server が切断を検知したら閉じる、30〜40 秒の幅 → AC8。
  - N2（採用）: 照会の経路は取得口をその場で閉じる → I2 の経路と §2.7。
  - N3（採用、移送）: Runtime の単位の供給が止まった後に Play を止める順 → §2.5（U11）。
  - N4（採用）: 要求の時点の追加は M4 で記録、continuation の蓄積は §2.5（U11）。
  - N5（採用）: RunId の 404、stop は明示の時だけ、ready の写しを各 case に、URL は `-ServeHost` から、publish の stall の扱い → §5.3・AC0・AC14。
  - N6（採用）: 期待は X の証拠から（D-10）、D-8 の照合と Unity の版・`core.autocrlf` の記録 → AC0。
  - N7（採用）: AC15 は基盤を変えた時の file を許す。`tools/path-budget.json` は Y の root が予算の内なので変えない。
  - N8（採用）: `O1` の base の取得が LAN → AC3。
  - N9（採用）: token 自身の破棄を見る → D-2。
- **A3 の後の修正（2026-12-13、開発用の PC の担当の指摘）:** 「Y で Artifact Storage を使えるようにする」は、新しい host の store root の印を発行する手段が repo に無いので owner が行っても成り立たない。→ D-11（Y の証拠を LAN で X へ運び、X の Artifact Storage に保存する）に替え、模擬の server に証拠の PUT の口を足した（§3、AC14）。再レビューは要らない: 足した口は test の道具の中で、製品・基盤・公開面に触れず、外部計画レビューが読む。
- **外部計画レビュー 1 巡目（PR #286 のコメント、2026-12-13T04:13:28Z、読んだ head `28a4df48`。判定は「A3 凍結前に修正（P1 4 件）」）:**
  - P1-1（採用）: 要求の時点の取得が通らなくても GO になる。→ E3 に要求の時点を足し、AC5d（`U2`。模擬の server の遅い転送で先読みを遅らせ、先読みの終わりを待たずに季節に入る。`Request` の組が無ければ観測不成立で NO-GO）を足した。M4 は内訳の記録にし、§2.5 の再移送をやめた。模擬の server に遅い転送の program を足す（§3）。
  - P1-2（採用）: G13 の途中切断と continuation の蓄積。→ AC7t（`T2`。`Content-Length` に満たない切断）を足した。D-13 で捨てた操作の数を数える internal の口を置き、AC8 の (e) と AC11 で開始＝終わりと蓄積しないことを判定する。§2.5 の再移送をやめた。
  - P1-3（採用）: AC12 の test を決まった結果にする制御の口が無い。→ D-2 に internal の `handlerFactory`（制御）と `abandonedSettled`（観測）、continuation の登録の順と `finally` を決めた。test を 7 つ（後で成功で終わる場合と、応答の `Dispose` が投げる場合を含む）にし、P5〜P7 を足した。
  - P1-4（採用）: 凍結前の疎通と判定の成立条件の食い違い、別の時計。→ §5.4 に 1 の worktree の作成と片付け、3 の陽性の観測、5 の PUT と SHA-256 の照合を足し、一時の listener の小さな spike で凍結の前に確かめる。AC8 の (b) は Y の単調な時計で開始から結果まで、AC9 は Y が観測した進捗の最後の増加から結果まで、に替えた。
  - 非阻害（採用）: D-11 の package の名前（RunId と試行）、部分の受信を採らないこと、python の 2 つの port（8082・8083、python の app の規則で届く）と寿命を §5.3 に書いた。D-1・D-6 は維持する。
  - 2 巡目の再レビューの要否: 要る（外部計画レビューの規則のとおり、前巡の指摘の解消と修正差分を読む）。A2 の観点の再レビューは要らない: 足した物は指摘の提案の範囲で、製品の変更は同じ 1 file の internal の追加だけ、目的・利用者は変えない。
- **外部計画レビュー 2 巡目（PR #286 のコメント、2026-12-13T04:23:00Z、読んだ head `c2ee1d55`。判定は「AC5d の判定条件だけ小修正して A3 凍結可」）:** 前巡の P1-2〜P1-4 は解消。残りの P1-1（AC5d の false positive: 走っていた先読みが同じ単位を取り、`Request` が install 済みで成功する場合）を採用し、`Request` の組自身の `deliveredBytes` > 0、`alreadyInstalled` でない単位、`Prefetch` との順の照合、X の GET を接頭辞と試行で対応付けて時刻を比べないことを AC5d に書いた。B の注意 3 点（D-13 の数の寿命と数える点と捨てない分岐の区別、P7 の有限の上限、§5.4 の古い記述）を §2.8 と §5.4 に反映した。レビューは「この修正が入れば再度の外部計画レビューは必須としない」とした。
- **開発用の PC の担当の Phase C の検証可能性の点検（2026-12-13。owner の指示「君の方でもphaseCでちゃんと検証出来るかを改めてチェックして」による。HANDOFF `c2ee1d55` と Y の読み取りの事実）:** F1（Harness の Unity の解決先が `D:\UnityEditor` に固定で Y で起動しない）は採用して D-14 と §3 に基盤の引数を足した。F2（Y の Unity が GDK の package を足し worktree が dirty になる）は採用して AC0 の記録と D-14 の扱い（動作確認で基盤の片付けと上書きの計画の入力を確かめる）を書いた。F3（8082・8083 は python の app の規則に依存）は §5.4 の owner の作業に書いた。F4（Y の電源と Keep awake、`delayCall` の観測）と F5（Y の道具と初回の import）は D-15 に書いた。再レビューは要らない: 足した基盤の口は既定を変えない引数 1 組で、F1 の指摘そのものの形である。
- 影響する A2 観点の再レビューの要否: 要らない。採用した変更は全て指摘した担当の提案の範囲で、目的・利用者は変えず、新しい責務・依存・公開面は internal の test の口 1 つ（B1 の提案そのもの）だけである。外部計画レビュー（Draft PR）が修正差分を含めて読む。

## 6. Phase B 実装結果

- 実装した物（§4 の順）:
  1. `ContentArtifactSource.cs`: 捨てた send・read の linked source を、その task の continuation の `finally` で破棄する（終わり方に依らず）。continuation は `abandoned` を立てた直後、応答・遅れた結果の `Dispose` の前に登録する。internal の constructor に省略できる `handlerFactory` と `abandonedSettled` を足し、internal static の `AbandonedOperationsStarted`・`AbandonedOperationsSettled`（`Interlocked`。開始は continuation の登録の前、終わりは破棄の後）を置いた。public の面・期限・失敗の文は変えない。
  2. `tools/s43b-lan-server.ps1`: `-BindAddress`・`-Port`（既定は今のまま 127.0.0.1 と 0）、`-SitesFile`（接頭辞ごとの root と規則）、規則 `bytesPerSecond`、止まっている間の client の切断の検知（event `client-closed`。止まっている間 server からは閉じない）、`-RunId` つきの `/.scenario/<RunId>/ready`・`stop`・`evidence/<name>`（RunId 不一致は 404、`-MaxEvidenceBytes` を超えれば 413、名前の重複は 409、`Content-Length` に満たない受信は残さず `evidence-incomplete`、受けた bytes の SHA-256 と header の申告を `<name>.receipt.json` に書く）。記録の行に `site`・`remote` を足した。既存の 3 つの driver の使い方（`-Root`・`-StateDirectory`・`program.json`）は変えない。
  3. 基盤: `New-Scenario` に省略できる `-UnityRoot`・`-UnityExe` を足し、その呼び出しの seams の写しだけを変える（共有の seams は変えない）。
  4. `tools/s43b2-lan-cross-machine.ps1`（新規）: `-Side Serve`（`PublishWhole`・`PublishUnits`・`Serve`・`Cleanup`）と `-Side Fetch`（`Prepare`・`W1`・`W1m`・`L1`・`O1`・`U1`・`U1m`・`U2`・`T1`・`T1u`・`T1p`・`T2`・`F1F4`・`Send`・`Cleanup`）。
- AC12 の 7 つの test の完全名（判定 C はこの名前で照合する。名指しの対応: send・成功／取消／失敗 = `AbandonedSend_…(Success|Canceled|Failed)`、read・成功／取消／失敗 = `AbandonedRead_DisposesItsLinkedSourceWhenTheReadLaterEnds(Success|Canceled|Failed)`、read・Dispose が投げる = `AbandonedRead_DisposesItsLinkedSourceEvenWhenClosingTheResponseThrows`）:
  - `OneStarMaker.Tests.BuildContent.Distribution.ContentHttpArtifactSourceTests.AbandonedSend_DisposesItsLinkedSourceWhenTheSendLaterEnds(Success)`・`(Canceled)`・`(Failed)`
  - `OneStarMaker.Tests.BuildContent.Distribution.ContentHttpArtifactSourceTests.AbandonedRead_DisposesItsLinkedSourceWhenTheReadLaterEnds(Success)`・`(Canceled)`・`(Failed)`
  - `OneStarMaker.Tests.BuildContent.Distribution.ContentHttpArtifactSourceTests.AbandonedRead_DisposesItsLinkedSourceEvenWhenClosingTheResponseThrows`
  - 各 test は `[Timeout(30000)]` と、`abandonedSettled` の待ちに 25 秒の安全の上限（`CancelAfter`。成功の経路は待たない）を持つ（P7 で有限に失敗する。§2.8）。捨てた操作の開始の数は 1 増えることを等しさで、終わりの数は 1 以上増えることで見る（数は process の累計で、同じ fixture の前の test の捨てた send が後で終わると終わりの数も動くため）。
- D-2 の観測の前提（Unity の Mono）: 破棄した linked source の token の `WaitHandle` が `ObjectDisposedException` を投げることは、下の T1 の run で 7 件が `Passed` になったことで確かめた（別の性質に替えていない）。
- B 適応・決めた事:
  - **M2 は `対象なし`（U11 へ送る）:** 上書きの逆引き（18 章「上書きの build と逆引き」）は、編集を依存閉包に 1 つでも含む selected の root を全て上書きに入れる。固定 patch で asset を変えると、その asset を参照する root は全て上書きの root になるので、「上書きに入らない root が、変えた asset を参照する」組を製品の口で作れない（§5.3 の選び方の「両方の閉包にある asset」を満たす asset は、変えた時点で上書きに入らない root の閉包から外れる）。変えない共有の asset（逆引きの結果の `SharedAssets`）は同じ source から build するので、eval で読む値では版を見分けられない。driver に `O3` の case を置かない。program §10 の U11 へ「上書きに依存として入った同じ id の物（`SharedAssets`）の読み先を、別の PC の base で bytes が違う時に見分ける観測」として送る（harvest で program に足す）。
  - **U2 の遅い転送の速さ:** `-SlowBytesPerSecond` の既定を 32768 bytes / 秒にした（起動の組の外の全ての単位の content の file に当てる）。`U1m` の所要を Phase B では測れない（Y の Editor は動作確認で初めて動かす）ので、起動の組の外の単位の合計（whole 約 7.2 MB の大半）が数分かかり、季節に入る操作（数秒）より十分長い値を選んだ。動作確認で `U1m` の所要を見て、`Request` の組が先読みに先を越されるなら値を下げ、変えた値をここに書く（driver の引数なので code は変えない）。`U2` の季節に入る待ちは遅い転送の下の要求の取得を含めて 30 分にした。
  - **F1〜F4 を 1 つの case `F1F4` にした:** §2.8 の「同じ Editor の process で domain reload をはさまずに行う」を、case ごとに Editor を起こす基盤の形で満たすため。証拠の名前は `F1`・`F2`・`F3`・`F4-<回>` で分ける。domain の識別（`AppDomain.Id`）を毎 sample に残す。
  - **`Send` を `Cleanup` の前に置いた:** `Cleanup` が run の外部 root（package の置き場を含む）を消すため。`-Only` の時も `Send` を足す。`-Stop` は `-Only` の無い時だけ stop の口を叩く。Y の driver の記録の写しは、package と別の小さな file `<RunId>-send<試行>-package.json` を同じ口へ PUT して X に渡す（X は受けた bytes・header の申告・この写しの 3 つの SHA-256 を照合し、一致した package だけを証拠に入れる。`evidence-packages.json` に照合の表を残す）。
  - **whole の root:** X の既定の root（`artifacts/bs2b/transport`）を配らず、publish の直後に head と revision を run の外部 root の `whole` へ写して配る（後の publish が head を変えない。D-9）。units は `PublishUnits` が `originRoot` を run の外部 root の `units` にして出す。
  - **基盤の test の置き場:** `-UnityRoot`・`-UnityExe` の offline test は、§3 の `Scenario.Tests.ps1` ではなく、偽の Unity の起動（seams の Starter）を持つ `tools/Harness/tests/ScenarioUnity.Tests.ps1` に置いた。driver の scan の一覧と dry-run の test は `tools/Harness/tests/ScenarioDriver.Tests.ps1` に足した（AC15 が許す基盤の offline test）。
  - **行数:** driver は 1003 行（§3 の見込み約 650）。2 つの側と F 系列の接続の観測・証拠の照合を 1 file に持つため。§3 の非分割の判断（case の ID と照合の値の定義を 2 箇所にしない）のまま分けない。`s43b-lan-server.ps1` は 589 行（見込み約 420）、test は 414 行。
- 実行した test:
  - T0: `pwsh tools/s43b-lan-server.Tests.ps1` 14 executed / 0 failed（AC14）。`tools/Harness/tests/Scenario.Tests.ps1` 25 / 0、`ScenarioUnity.Tests.ps1` 31 / 0（新しい 1 件を含む）、`ScenarioDriver.Tests.ps1` 20 / 0（S4-3b-2 の dry-run と scan の一覧を含む）。`contract-audit` は errors 0・warnings 0、`docs-audit` は exit 0（警告は HANDOFF の §7・§8 の欄の検査 3 の既存の形だけ）。
  - T1（起点 `-Filter`、`watch-unity-run.ps1` 越し、この worktree、head は commit の前の working tree）: 1 回目は test の compile error（`ControlledStream` の field 名 `Read` が `Stream.Read` と衝突）で不成立。直して 2 回目は step `passed`・exit 0、XML 51 件 Passed・failed 0、Unity は自然終了（`forcedStop` 偽）。AC12 の 7 件と AC13・AC4 の既存の test を含む。
- 動作確認からの差し戻し（B 適応、1 巡目。動作確認の担当が B を兼ねて直した。対象は driver `tools/s43b2-lan-cross-machine.ps1` だけで、製品と基盤は変えていない。`92778ae7` の最初の X・Y の run と、X の上で `-Side Fetch` を X 自身の server へ向けた切り分けの run で見つけた。切り分けの run は動作確認の観測にも判定 C の入力にもしない）:
  - **`Serve` の head の読み:** whole の head の `path` は revision の directory の名前そのもの（区切りなし）で、`Split-Path -Parent` が空文字を返し `Serve` が引数の束縛で失敗した。`revision` の欄を直接使う。
  - **外部 root の印:** cache root を `-PathOnly` で受けて Unity に作らせていたので、最初の case で Unity が印（`scenario-external.json`）の無い外部 root を作り、`L1` の `Get-ScenarioDirectory` を基盤が拒んだ（Y の `W1`・`W1m` の後の `L1` で失敗）。`Set-CacheRoot` の先頭で基盤に外部 root を作らせる。
  - **`Player ready` の待ち先:** game の `ILogger` の行は ZLogger の rolling file（`<project>/OneStarMakerLocal/Log/yyyy-MM-dd_NNN.log`、1 行 1 JSON）と realtime の stream にだけ出て、Editor log と Unity の log の記録器には出ない。driver は Editor log を待っていたので、whole の Play（`W1`・`W1m`・`L1`）の `playerReady` が毎回 10 分で timeout した（Y でも X でも同じ。game は「スタート」の送信の 1 秒以内に `Player ready` の行を出していた）。game の log の file から、「スタート」の送信の時刻以後の `Timestamp` の行を待つ `Wait-GameLog` に替え、上限を 2 分にした。開いたままの file の更新時刻は書き込みごとには進まない（時刻で絞ると行の検出が約 80 秒遅れた）ので、名前の新しい 2 つの file を読む。
  - **`Send` の写し:** run root の `scenario-run.lease` は基盤が run の間ずっと排他で開いていて、run root を丸ごと写す `Copy-Item` が失敗した。lease を除いて写す。
  - **`-Only` の渡し方（使い方の事実。code は変えていない）:** `pwsh -File ... -Only A,B` は `A,B` を 1 つの文字列として渡し、driver が「case の列に無い名前」で止まる。複数の case は `pwsh -Command "& tools/s43b2-lan-cross-machine.ps1 ... -Only A,B"` か、開いた pwsh の中の呼び出しで渡す。
  - 直した後の確認（X の上の切り分け。同じ RunId の `-Only W1m,Send`）: `W1m` の `playerReady.line` に `PlayerScene.cs` 176 行の行が入り、`Send` は zip（3,325,134 bytes）の PUT の応答の SHA-256 と bytes が driver の値と一致した。offline: `ScenarioDriver.Tests.ps1` 20 / 0、`s43b-lan-server.Tests.ps1` 14 / 0、`contract-audit` 違反なし、`docs-audit` exit 0。
- 発見 C からの差し戻し（B 適応、2 巡目。§7 の DC-1 だけ。2026-12-13、実装・動作確認とは別の session。変えた file は `tools/s43b-lan-server.ps1`・`tools/s43b-lan-server.Tests.ps1`・`tools/s43b2-lan-cross-machine.ps1` の `U2` の経路だけで、製品・基盤・他の case の経路は変えていない）:
  - **模擬の server の規則 `times`:** 規則に省略できる `times`（整数）を足した。その規則を server の寿命の中で最初の `times` 回の当たりにだけ使い、使い切ったら当たらない物として次の規則へ進む。数は site の接頭辞と規則の番号ごと（`SitesFile` の無い形では規則の番号ごと）。`times` の無い規則は今のまま常に当たる。offline test を 1 件足した（同じ site の 1 回目は 503、2・3 回目は次の規則で 200 と全 bytes、別の site は自分の数を持つ、記録の `rule` は 0 → 1）。
  - **driver の `U2`:** `U2` の接頭辞の規則の先頭に、先読みが最初に取る単位（索引の順で起動の組の外の最初の単位。`T1p` と同じ選び方の `InGameScene`）の最大の content の file を `status` 503・`times` 1 で返す規則を置いた。遅い転送の規則はその後ろに残した（1 回を使い切った後の取得は遅い転送で返る）。ready の `choices.prefetchFailOnce` に単位・path・status・times を書く。Play の手順は、`U2` でも先読みの行（`state=Failed` か 2 行）を待ってから「スタート」を送る形にし（他の単位の case と同じ順）、`U2` だけ季節に入る待ちを 30 分にした（`-EnterBeforePrefetch` を `-SlowSeason` に替えた。「先読みの終わりを待たずに送る」分岐は置き換えたので消した）。
  - **AC5d の case の読み替え（決定記録。判定の条件は変えない）:** AC5d の「模擬の server が単位の file を遅い転送で返す接頭辞」は、「先読みが最初に取る単位の content の file を 1 回だけ失敗させ、その後は遅い転送で返す接頭辞」と読む。§5.3 の `U2` の「先読みの終わりを待たずに季節に入る要求を送る」は、「先読みの失敗の行を待ってから季節に入る要求を送る」と読む。AC5d の末尾の「遅い転送の速さを直して取り直す」は、この製品では効かない（§7 の DC-1 のとおり、先読みは 1 単位ずつ走り、要求は走っている先読みに合流せずその終わりを待つ）ので、「故障の注入を直して取り直す」と読む。理由: DC-1。期待する順は、(1) 先読みが `InGameScene` を取りに行き 503 で `Failed`（以後の先読みは始まらない。`ContentUnitSupply.cs` 536 行）、(2) 「スタート」の要求の組が `InGameScene` を取り直して `deliveredBytes` > 0・`alreadyInstalled` でない、(3) `Season_Spring` も要求の組が取る。AC5d の組の条件（`Request`・成功・`deliveredBytes` > 0・`Prefetch` が先に取得していない単位・X の GET の対応・季節の Scene の load）は変えていない。Unity も実機も使っていないので、この順が実機で起きるかは判定 C の `U2` の run で初めて分かる。
  - **判定 C の `U2` の取り直しの使い方（code は変えていない。この session が X で確かめた事実）:** X の `opcheck-1213b` の外部 root（`D:\ovr\s43b2x` の下）は `Cleanup` が消していて空だった。基盤は同じ RunId の run を続ける時に印の commit が今回の commit と同じことを求めるので、新しい head では新しい RunId になる。driver の `Serve` は whole と units の両方の root から server の計画を作る（`Get-ServePlan` が whole の head を読む）ので、§7 の DR-C1 の「X の `-Only PublishUnits,Serve`」は whole の root が無くて止まる。X は `-Only PublishWhole,PublishUnits,Serve` で起こす（whole の publish が加わる。終了 stall の扱いは §6 の動作確認の欄のとおり）。Y の `-Only U2` は stop の口を叩かない（`-Stop` は `-Only` の無い時だけ）ので、X の `Serve` は `-ServeHours` の上限まで待つ。Y の証拠の送信（`Send`）の後に、判定 C の実行担当が `/.scenario/<RunId>/stop` を叩いて X を終わらせる。X の `Cleanup` は別の呼び出しで行う。
  - 実行した test（T0）: `pwsh tools/s43b-lan-server.Tests.ps1` 15 executed / 0 failed を 2 回（その前の 1 回目は 15 / 1 で、`evidence PUT … rejects duplicates …` の重複の名前の 409 の assert が 1 回だけ落ちた。今回の差分が触らない証拠の PUT の経路で、その test だけを変更前と変更後の server で 2 回ずつ流して全て通り、全件の 2 回も通ったので、偶発の失敗として記録し直していない）。`tools/Harness/tests/ScenarioDriver.Tests.ps1` 20 / 0、`contract-audit` 違反なし、`docs-audit` は検査 1・2 に違反なし（警告は HANDOFF の §7・§8 の欄の検査 3 の既存の形だけ）。Unity・実機は使っていない（§0 の票のとおり）。
- 未実行: 誤った実装の patch P1〜P7 の run（判定 C）、実機の判定の run（判定 C）、全回帰ゲート。
- 判定 C の NO-GO からの差し戻し（B 適応、3 巡目。2026-12-14。変えた file は `tools/s43b2-lan-cross-machine.ps1` の `U2` の経路だけで、製品・基盤・模擬の server・他の case の経路は変えていない）:
  - 理由: judge-1214a の `U2` は Y の Wifi の 7 秒の切断で要求の組が 1 回失敗し、製品に自動の再試行が無いので、driver は季節に入らないまま 30 分の期限を 2 つ待った（§7）。待っても入らない状態を待つより、プレイし直す方が検証になる（owner の提案、2026-12-14）。
  - **プレイし直し:** `U2` の季節の待ちは、Scene の stable か、記録器の `kind=Request` の `state=Failed` の行のどちらかまで読む（`Wait-SceneOrRequestFailure`）。失敗の行を見たらそのプレイを閉じ（record・log・記録器を今までどおり残す）、失敗の前後 60 秒の Y の `WLAN-AutoConfig`・`NetworkProfile`・`NCSI` の event log を `<プレイ名>-network-events.json` に残し、新しい cache root（`cache-U2-<attempt>-r<n>`）と次の接頭辞で同じ Editor のままプレイし直す。プレイは最大 3 回（接頭辞 `U2`・`U2r2`・`U2r3`、プレイ名 `U2`・`U2-r2`・`U2-r3`）。X の模擬の server は 3 つの接頭辞に同じ規則（先頭が `.resS` の 503・`times` 1、残りが遅い転送）を置き、`times` の数は接頭辞ごとなので、各プレイで「先読みの失敗 → 要求の組が LAN から取る」の形がもう一度起きる。取得元と cache root の設定は Play の押下ごとに file から読まれる（`PlayEntryInterceptor` → `ContentAcquireLauncher.LoadSettings()`）。プレイごとの `launchKeys` と `installedAfterPrefetch.cacheRoot` が、新しい設定が効いたことの証拠になる。`case.json` の `play` は最後のプレイ、`plays` は全てのプレイ。要求の失敗以外（期限切れ・入口の失敗）ではプレイし直さない。
  - **判定の読み方（AC5d の条件は変えない）:** AC5d は最後のプレイの記録で判定する。それより前の失敗したプレイは、それぞれの `network-events.json` に、失敗の行の時刻から `totalMs` を引いた開始から失敗までの間に Wifi の切断（`NetworkProfile` 10001 か `WLAN-AutoConfig` 11004 の後に再開が無い形）が在る事を確かめる。説明できない失敗が 1 回でも在れば NO-GO（プレイし直しで失敗を隠さない）。3 回とも失敗すれば NO-GO。
  - 実行した test（Unity なし。一時の script は commit していない）: script の構文の解析で error 0。`Wait-SceneOrRequestFailure` を stub の probe で 3 通り（3 回目の読みで失敗の行 → 止まり時刻は UTC の o 形式、2 回目の読みで stable → 失敗なし、期限切れ）と、judge-1214a の `U2-log-recorder.json` の実物で確かめた（失敗の時刻 `2026-12-13T23:39:47.0123257Z` を拾う）。ここで不具合を 2 つ見つけて直した: pwsh 7 の `ConvertFrom-Json` が時刻を DateTime に変えて精度と UTC を落とす事、日本語の Windows で event の無い窓を error と読む事（`FullyQualifiedErrorId` の `NoMatchingEventsFound` で判定する）。`Save-NetworkEvents` を X の event log で、event の無い窓（0 件・error 0）と在る窓（1 件・error 0）で確かめた。`$unitCase` を stub で失敗 0・1・3 回の順に流し、プレイ数 1・2・3、接頭辞・cache root・証拠の名前の順が期待どおり。`Get-ServePlan` を judge-1214a の whole と units の root で作り、`U2`・`U2r2`・`U2r3` が同じ 3 規則（先頭 503×1）を持ち、ready の接頭辞に載る。実機の 2 台の run はこの後の判定 C の取り直しで行う。

### 動作確認（Phase B の後）

- 対象 head: `aa422ec3`（1 回目は `92778ae7` で行い、driver の欠陥で `Serve`（X）と `L1`（Y）が失敗したので B へ戻した。上の「動作確認からの差し戻し」）。日付は 2026-12-13。合否と GO / NO-GO は書かない。
- 実行担当: X の操作は開発用の PC の担当（この session）、Y の操作は Y の担当（Y の session）。RunId は X・Y とも `opcheck-1213b`。X は有線、Y は Wifi、同じ LAN。Unity は両方 6000.6.9f1。Y の `core.autocrlf` は `true`。
- **X（`-Side Serve`）の生の観測:**
  - `PublishWhole`: base ok。publish の結果は出た（revision `20261213T072738657Z-d606449e07d44535bb6a1523de5ccc03`、`transport.json` の SHA-256 `48a4037f384ddb459f370b5414e86125dd5ce7d4ccec7d20574e93b371d64b8b`）が、batch の Unity が終了処理の log の後も終わらず（既知の終了 stall）、基盤が上限（90 分）で止めた（`forced` 真、exit -1）。07:27:14Z 開始、08:57:17Z 終了。
  - `PublishUnits`: base ok。revision `20261213T085738895Z-0d5b6d39403c44568a48c60cc7e8f2c1`、index の SHA-256 `b0e0855cffb719a5edc70f5cba80922a917911f711c8493f0b671ffa0c8ff900`。batch の log は 08:59:10Z に終了処理の行（`MemoryLeaks`）で止まり、process は残った。[Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) の停止規則のとおり、この run の batch（pid 23520）だと CIM で確かめて 09:50Z に `Terminate` で止めた（戻り値 0。note は run root の `base/PublishUnits/1/stall-note.json`）。基盤の記録は exit 0・`forced` 偽になった。
  - `Serve`: ready の口は 09:50:21Z に 200。模擬の server（8081）と python の server（8082・8083）は Y の全 case の間動いた。証拠の PUT は 2 件（zip 1,781,629 bytes と package の記録）を受け、受けた bytes の SHA-256 と宣言の SHA-256 は一致した（`a91836cd29a4e1f6d1905f31a3182375e3b867fd64b2b8685d74c07b6f8cffa5`）。
  - 1 回目の head（`92778ae7`）の `PublishWhole`・`PublishUnits` は 2 つとも自然終了（約 10 分と約 2 分）だった。終了 stall は 2 回目の 2 つの batch で起きた。
- **Y（`-Side Fetch -UnityRoot <Unity Hub の既定の置き場>`）の生の観測:** 全 case（`Prepare`〜`Cleanup`）が attempt 1・base ok・failure なし。Y の driver は ready の口を約 2 時間 20 分待ってから進んだ（timeout や再試行の行は無い）。窓のある Editor は全 case で自然終了（exit 0、`forced` 偽）。
  - `Prepare`（AC0・D-14 の (1)）: `readyCommit` と Y の HEAD は `aa422ec3`。`Packages/manifest.json` は X と同じ、`packages-lock.json` の SHA-256 は X と同じ（`89a01e83…57de`）、`Assets/Resources/GDKEditionAutoGen` は無い。全 case の前・後の `git status --porcelain` は空（`O1` の patch を当てている間の 4 行を除く）。**検証用の worktree では Unity は GDK の package を足さず、生成物も作らなかった**ので、基盤の checkout の確認・片付けが拒む場面は無かった。Editor log には `The Microsoft GDK package is not installed. The selected store is FakeStore.`（`com.unity.purchasing` の importer）の行が在る。
  - D-14 の (2): 前提（GDK の package・生成物が worktree に現れる）が起きなかった。`O1` の証拠に `gdk`・`GDKEditionAutoGen` を含む行は 0 件。上書きの計画の入力（`sourceFiles`・`sourceClosure`）そのものは driver の証拠に写っておらず、外部 root は `Cleanup` が消したので、直接は読んでいない。
  - `W1`（python）・`W1m`（模擬）・`L1`（HTTP で写した directory を `originRoot` に置く）: 取得は `Finished`、Play は `route=Built`・`state=EnteredPlay`・`errors=0`・`exceptions=0`・`sealed=True`（`entryMs` は 6923・6519・6892）。Title の load は `ContentDirectory`・`registered-content-directory`・`VerifiedDigest` で、revision と digest は X の publish の値と同じ。「スタート」の送信の後、game の log の `Player ready at Cell stream spawn (125.0, 28.0, 1125.0)`（`PlayerScene.cs` 176 行）の行が、送信の時刻から 0.45〜0.47 秒の `Timestamp` で在った。
  - `O1`: `route=BuiltWithLocalEdits`・`rule=LocalEditsRoute`・`state=EnteredPlay`、上書きは `state=Built`・`roots=1`（prepare 1.869 秒、plan 1.947 秒、build 74.202 秒）、base の取得は `Acquired`。Title は `ContentOverlay`・`registered-content-overlay`・`RecordedBaseMatch`、HpGauge は `ContentDirectory`・`registered-content-directory`・`VerifiedDigest`（LAN から取った base の revision と digest）。
  - `U1`（python）・`U1m`（模擬）: `[ContentUnits] supply` の行（Editor log に出る）は、先読みが `InGameScene`（`deliveredBytes=1245189`）と `Season_Spring`（5393110）の 2 つで `state=Succeeded`。`acquireMs` / `totalMs` は `U1` が 813 / 826 と 5679 / 5801、`U1m` が 855 / 869 と 4089 / 4186。「スタート」の後の要求の 2 つは `deliveredBytes=0`・`alreadyInstalled=1`・`registerCalls=1`、`totalMs` は 129・299（`U1`）と 132・286（`U1m`）。`installed` は 4 単位とも在る。
  - `U2`（模擬、`-SlowBytesPerSecond` 32768 の既定）: 先読みの `acquireMs` は `InGameScene` 40788、`Season_Spring` 173149（合計約 214 秒。`U1m` の約 5 秒の約 43 倍）。「スタート」は先読みの途中に送られ、要求の行は `InGameScene` が `queueMs=14666`・`totalMs=14769`、`Season_Spring` が `queueMs=173132`・`totalMs=173423` で、どちらも `deliveredBytes=0`・`alreadyInstalled=1`（要求は、走っている同じ単位の先読みの終わりまで列で待った）。`Spring_Cell_0_4` の安定は「スタート」の約 3 分 12 秒後。**遅い転送の速さは 32768 bytes / 秒のまま変えない**（要求が先読みの終わる前に届いている）。
  - `T1`（whole、反転）・`T2`（whole、途中で切る）: Play は `action=Reject`・`rule=NoVerifiedCandidate`、取得は `IntegrityFailure`（`T1`）と `NotFound`（`T2`）、`playing` は偽。`T1u`（起動の組の単位を反転）: `Reject`、`UnitFailed: Unit OutGameScene was not acquired (IntegrityFailure)`。
  - `T1p`（先読みの単位 `InGameScene` を反転）: Play は起動の組で `EnteredPlay`。先読みの行は `state=Failed`・`deliveredBytes=0`・`failure=… (IntegrityFailure): No origin delivered bytes matching the target digest.`。`installed` は `common`・`OutGameScene` だけ。driver は続けて「スタート」を送り、要求の行も同じ理由で `Failed`（`totalMs=639`）、game の log に Title の `ContentResolutionException … CandidatePreparationFailed` の Error が 1 行、`InGameSession`・`Spring_Cell_0_4` の安定の待ちは 2 分ずつで期限に達した（反転した単位は要求でも入らない）。
  - `F1F4`（同じ Editor、`AppDomain.Id` は全 sample で `1`）: `F1`（head の前で止める）は開始から 31289 ms で `NotFound`（`headers timed out after 30s`）、`F2`（body の途中で止める）は 35116 ms で `NotFound`（`body idle timed out after 30s (65536 of 93904 bytes)`）、`F3`（`F2` の止め方で Cancel）は開始から 9517 ms で `Canceled`（`Canceled while installing`）。`F4` の 10 回は 30134〜34089 ms で全て `NotFound`。どの回も、止まっている間の Unity の接続は 1、結果の時点から 15 秒後まで Unity の接続（`Established`・`CloseWait`・`FinWait1`・`FinWait2`）は 0（持ち主の無い `TimeWait` が 1〜2 件）。捨てた操作の数は回ごとに 1 ずつ増え、started と settled は全 sample で同じ値（最後は 13 / 13）。`F4` の 10 回の間の Unity の handle は 1763 → 1780（回ごとに -5〜+4）、thread は 138 → 137 で横ばい。
  - `Send`: zip の PUT の応答の SHA-256 と bytes は driver の値と一致（`answerMatches` 真）。`Cleanup`: 外部 root を消した。
- 期待（§5.3 の検証経路と §6 の `U2` の前提）との差: なし。
- 実施できなかった条件: なし（`O3` は §6 の B 適応で `対象なし`。D-14 の (2) は前提が起きなかった）。
- 判定 C へ渡す注意（観測そのものは判定 C の入力にしない）: X の batch の終了 stall は publish の結果が出た後に起きる。基盤の batch の上限は 90 分で、待つと Y の開始がその分遅れる。Y の driver の exit code は Y の担当の起動の仕方（`Start-Process -PassThru`）で取れなかったので、判定の run では exit code が残る起動にする。

### 後続スライス向けの測定と、別の PC が要る検証の棚卸し（2026-12-13、owner の指示。合否にしない）

owner の指示（別の PC を使える機会が限られるので、今のうちに後続に要る実測を取り、以後を 1 台で続けられるようにする）で、動作確認の後に取った。このスライスの受け入れ条件・凍結条件は変えていない。Phase D でこの節を program の「S4-3b-2 から移送した入力」と [実測の事実の文書](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md) へ写す。

- **条件:** X（開発用の PC、有線）と Y（検証用の PC、Wifi）、同じ LAN、Unity 6000.6.9f1、head `aa422ec3`、宣言 `spring-full` の単位の revision（4 単位、file 279 個、9,664,808 bytes。先読みの対象は `InGameScene` 1,245,189 bytes と `Season_Spring` 5,393,110 bytes）。1 日・1 組の機械・1 回ずつの値で、繰り返しの幅は下に書いた分しか無い。
- **製品の経路の値（Y の Editor の Play、`[ContentUnits] supply` の行。動作確認の run `opcheck-1213b`）:**
  - 先読み（1 単位ずつ直列）の `acquireMs`: python の server で 813（`InGameScene`）・5679（`Season_Spring`）、模擬の server で 855・4089。`verifyMs` は 13〜14 と 97〜122。bytes / `acquireMs` は約 0.95〜1.5 MB / 秒。
  - install 済みの単位への要求（取る bytes は 0）: `totalMs` 129〜299（`acquireMs` 101〜199、`verifyMs` 14〜92、`queueMs` 0〜2、`sectionMs` 5〜9）。
  - 遅い転送（模擬の server の `bytesPerSecond` 32768）の下で先読みの途中に要求した時: 要求は走っている同じ単位の先読みの終わりまで列で待った（`queueMs` 14666 と 173132。その後の `acquireMs` は 78 と 168）。要求が先読みを止めたり追い越したりする経路は無い（S4-4b-10 の行が決める事のまま）。
  - 止まる取得の後の資源（`F1`〜`F4`）: 動作確認の欄のとおり（結果の後の Unity の接続 0、捨てた操作の started と settled が一致、10 回で handle 1763 → 1780・thread 137）。handle の増え（10 回で +17）が続くかは、この回数では分からない。
- **製品の外の値（使い捨ての script。`curl.exe` 8.22 の `--parallel --parallel-max N` で同じ 279 個を取り、捨てる。commit していない）:** Y → X は、直列・同時 2・4・8 本のどれも 5.5〜7.5 秒（python の server で 6450 / 5859 / 6259 / 6516、6875 / 6216 / 6194 / 6677、6509 / 6398 / 6292 / 6929 ms。模擬の server で 7512 / 6149 / 6497 / 6203、6535 / 6185 / 5488 / 5721、6068 / 5978 / 5704 / 5760 ms）。同じ測定を X の上で X 自身の server へ向けると 0.18〜0.69 秒だった。**この LAN（Y が Wifi）では、合計の転送の時間は同時の本数でほとんど変わらなかった（約 1.3〜1.7 MB / 秒で頭打ち）。** curl は接続を使い回すので、製品の HTTP の経路（Unity の Mono の `HttpClient`）の同時の振る舞いは示さない。
- **取らなかったもの:** `U1m` の繰り返し（Y の run の最後に片付けが走り、同じ RunId では取り直せなかった。新しい RunId は X の publish のやり直しが要るので見送った。先読みの所要の繰り返しは、上の python と模擬の 2 回だけ）。installer の段ごと（転送・hash・予約・staging・公開）の内訳と、cache の lock の区間の所要（製品に計時の口が無い。足すのは製品の変更なので、このスライスでは入れない）。cold / warm の cache の比較と lock の競り（1 台で測れる）。
- **S4-4b-10 への入力:** (1) 並列の取得の効果を、手元の directory や loopback の値で決めない、という行の条件はそのまま。上の値は「帯域で頭打ちの LAN では、同時の本数を増やしても合計は縮まない」という 1 つの観測で、並列が効くのは、順番を入れ替えて要求の単位を先に終わらせる時と、取得元が帯域より遅い時、という仮説を支えるだけである。(2) 模擬の server は、応答の遅延（要求ごとの待ち）を足す規則を持たず、`bytesPerSecond` は接続ごとの上限なので、同時の本数を増やすと合計の帯域も増える（実の LAN と逆）。1 台で並列の方式を比べる時は、この違いを前提に置くか、合計の帯域の上限を模擬の server に足す。(3) 別の PC での再検証が要る条件: 同時の本数を帯域・遅延から決める方式を採る時、HTTP の経路（client の使い回し・接続の数・keep-alive）を変える時、Wifi の切断・復帰を扱う時。機構（列・取消・予約・公開の順）の正しさは 1 台と模擬の server で確かめられる。
- **別の PC が要る検証の棚卸し（program §8・§9.1 を `別の PC`・`2 台` で検索して読んだ）:** 未完了の行で 2 台を開始の条件・検証に書いているのは、この行（S4-3b-2）だけ。S4-3b-3（互換の方針）は「この PC の `core.autocrlf` の違う 2 つの checkout で確かめる」形で 1 台。S4-4b-10・S4-4b-11・S4-4d・S5 は 1 台と模擬の server で進められる（上の (3) を除く）。行を持たない候補（§10 の U11 に在るもの・このスライスが U11 へ送るもの）: SMB の取得元、Wifi の切断と復帰、M2。どれもこのスライスでは扱わない。模擬の環境の値は、実の LAN の実測と同じ証拠として扱わない。

## 7. Phase C

### 発見 C（2026-12-13、head `aa422ec3`、base `6471f103`）

- 入力: 引き継ぐ commit `1ae246cf`（detached）。照合: HEAD と一致、clean、`aa422ec3` は祖先で、そこからの差分は `docs/handoff/` の 2 file だけ。PR の状態ブロックの引き継ぐ commit・base・head も一致。PR の timeline に外部の所見は未着（依頼文だけ）。
- 担当: 判定 C を兼ねる予定の session（実装・動作確認の session とは別）。同じ系列のモデルなので、B と共通の盲点がありうる。
- 機械検査: `pwsh tools/contract-audit.ps1` は errors 0・warnings 0。
- 構造: 製品の変更は §3 の 1 file（`ContentArtifactSource.cs`）だけで、public の面・期限・失敗の文・`TransportFailure` の振り分けは変えていない（§2.8）。test の口は internal の constructor の省略できる引数 2 つと internal static の数 2 つで、D-2・D-13 のとおり。基盤の変更は `New-Scenario` の `-UnityRoot`・`-UnityExe` と、呼び出しの seams の写しだけ（D-14）。driver 1054 行・模擬の server の増分は §6 の非分割の判断のまま受ける。Unity の偽 null・`record`・`#nullable enable`・test の `Task.Delay` は該当なし。
- E5・AC12 の読み: send は `abandoned` を立てた直後、read は応答の `Dispose` の前に continuation を付け、破棄は `finally` にある（§2.8 と D-2 の順）。continuation が同期に走って linked source を先に破棄しても、その後の code は linked source に触れない。外側の `finally` は `abandoned` の時に破棄しない。
- 誤った実装の patch の言明の読み（Unity は使わない）: P1・P2（破棄しない）は 3 つの名指しの test の「破棄される」の assert で赤。P3・P4（成功の時だけ破棄）は取消・失敗の test の同じ assert で赤。P5・P6（成功の時は破棄しない）は成功の test で赤。P7（continuation を応答の `Dispose` の後に付ける）は、`Dispose` が投げると continuation が付かず `abandonedSettled` が来ないので、`WhenSettled` の 25 秒の上限の `TimeoutException` で有限に赤（§2.8）。7 つとも、限定 filter に入り、誤りを入れる所に到達し、assert で観測できる。赤にならない理由を示せた言明はない。
- **阻害の指摘:**
  - **DC-1（AC5d・E3 の要求の時点。成立条件の不成立）:** `U2` の形（模擬の server の遅い転送で先読みを遅らせ、先読みの途中で「スタート」を送る）では、AC5d が求める組（種類 `Request`・成功・その組の `deliveredBytes` > 0・`alreadyInstalled` でない単位）が、遅い転送の速さに依らず起きない。一次証拠は製品の `ContentUnitSupply.cs`: worker は 1 つで、要求の列を先にし、列が空の時だけ先読みの仕事を索引の順に 1 単位ずつ始める（`RunAsync`・`NextPrefetch`、258〜300 行。41〜45 行の注記「要求は走っている先読みの仕事に合流しない」「要求が待つのはその 1 つの終わりまで」）。順序: (1) Title で先読みが `InGameScene` を始める。(2) 「スタート」の要求（`InGameScene`）は走っている先読みの終わりまで待つ。(3) 先読みが終わると worker は列の要求を先に流し、それは install 済みで終わる（`deliveredBytes=0`・`alreadyInstalled=1`）。(4) この時点で列は空なので、worker は続けて先読みの `Season_Spring` を始める。(5) `Season_Spring` の要求は `InGameSession` の load の後に出るので、(4) の後に列に入り、また走っている先読みの終わりを待つ。速さを変えても (3)〜(5) の順は変わらない。§6 の動作確認の `U2` の観測（要求の 2 つとも `deliveredBytes=0`・`alreadyInstalled=1`、`queueMs` は先読みの所要とほぼ同じ）はこの順と一致し、AC5d が観測不成立で NO-GO と名指す形そのものである。§6 の「期待との差: なし」と「遅い転送の速さは変えない」は AC5d の条件を照合していない。AC5d の「遅い転送の速さを直して取り直す」は、この製品では効かない。
    - 直す向き（選ぶのは B）: 要求が、先読みがまだ始めていない単位を取る状態を作る。例: 模擬の server の program に「その path の最初の n 回だけ失敗する」規則を足し、`InGameScene` の先読みの取得を 1 回だけ失敗させる（先読みの仕事が失敗すると以後の先読みを始めない、同じ file の 42〜46 行。続く要求は同じ単位を取り直して `deliveredBytes` > 0 になり、`Season_Spring` も要求が取る）。遅い転送は残してよい。どの形でも AC5d の判定の条件は変えず、変えるのは `U2` の故障の注入の仕組みだけなので、B 適応として HANDOFF に決定記録（AC5d の case の説明の「遅い転送」と取り直しの句の読み替え、理由はこの指摘）を残す。判定の条件を変える必要が出たら A へ戻す。
  - **DC-2（取り下げ）:** 「X の `core.autocrlf` と Unity の版が記録に無い」と書いたが誤り。X の Unity の版は X の run の `base/PublishWhole/1/batch-1.log`・`base/PublishUnits/1/batch-1.log` の 5 行目（`6000.6.9f1 (8c45277fb9c5)`）に在り、X の `core.autocrlf` は system の gitconfig の `true`（run の間変わらない設定で、判定 C が記録する）。AC0 の記録は揃うので阻害しない。
- **後続の入力（阻害しない）:** なし。
- **決定記録 DR-C1（2026-12-13、この発見 C の担当。owner の問い「実装は何も変わってないのに、動作確認と検証でまた時間をかけるのか」を受けて）:**
  - 動作確認の run `opcheck-1213b`（head `aa422ec3`）の生の記録は X に残っている（X の run root の `evidence/`: 2 つの publish の結果 file、`mock-requests.jsonl`、ready、Y の証拠の package と受信の照合の表。Y の package の SHA-256 は受信・申告・Y の記録の 3 つで一致）。判定 C は、`U2` 以外の全 case（`Prepare`・`W1`・`W1m`・`L1`・`O1`・`U1`・`U1m`・`T1`・`T1u`・`T1p`・`T2`・`F1F4`）を、この生の記録から判定 C の担当が自分で照合して判定の入力にする。新しい run で取り直さない。
  - 理由: (1) Y の観測は Y の session が取り、B ではない（[動作確認](../../.agents/skills/osm-workflow/references/phases-and-handoff.md#動作確認phase-b-の後) の条件を満たす）。(2) X の側の記録は、X の session が driver を直した後に取ったので「B の session が取った観測」に当たるが、判定が使うのは Unity の batch と模擬の server が書いた機械の記録（publish の結果 file、requests.jsonl）と、Y の package の SHA-256 の照合だけで、X の session の読みや合否を使わない。§6 の動作確認の欄の要約は判定の入力にしない（DC-1 のとおり、その読みには誤りがある）。(3) DC-1 の修正は模擬の server と driver の `U2` の経路だけに限るので、他の case の入力（publish の content、server の規則、driver の手順）に届かない。修正の後の head と `aa422ec3` の差分を判定 C が file ごとに確かめ、届くと言えない変更が在れば、その case を取り直す（[取り直し](../../.agents/skills/osm-workflow/references/flow.md#取り直しと既知の失敗の受容)）。(4) D-8（X の publish の source と Y の HEAD が implementation head と同じ）は、修正が `tools/` だけで content の build の入力に届かないので、`aa422ec3` で取った run をそのまま読む。
  - 判定 C が新しく取るもの: `U2` だけの実機の run と、受け入れ条件の表の test の限定 run、誤った実装の patch P1〜P7 の run（どれもまだ判定として取っていない。B の T1 の run は判定の入力にしない）。限定 run と patch の run は製品の code が DC-1 の修正で変わらないので、B の修正を待たずに `aa422ec3` で取ってよい。
  - 残るリスク: X の側の記録を取った session が B を兼ねていたこと。判定は機械の記録だけを読み、package の SHA-256 の照合で Y の記録の改変が無いことを確かめるので、判定への影響は無いと読む。
- 次: B へ戻す（2 巡目、DC-1 だけ）。判定 C は始めていない。


### 判定 C（途中。2026-12-13）

- 対象: 製品の code は implementation head `aa422ec3`。走らせた worktree の HEAD は `bc460cc8` で、`aa422ec3` との差分は `docs/handoff/` の 2 file だけ（test の入力に届かない）。DC-1 の修正は `tools/` だけの予定なので、この 2 種類の run は修正の後も [再利用の点検](../../.agents/skills/osm-workflow/references/flow.md#限定-run-と-patch-の-run-の再利用) で残る見込み（修正の head で点検して表に書く）。
- **受け入れ条件の表の限定 run（AC4・AC12・AC13）:** `watch-unity-run.ps1 -Filter '<§5 の起点 -Filter>'`。step `passed`・exit 0、Unity は自然終了（`forcedStop` 偽）、compile error 0。XML 51 件 Passed・failed 0（`HttpContentOriginTests` 28、`ContentHttpArtifactSourceTests` 16、`PlayEntryOverlayRecordTests` 7）。§6 の AC12 の 7 件の完全名は全て XML に在って `Passed`。
- **誤った実装の patch の run（AC12）:** patch は判定 C の担当が §5 の言明から書いた（破棄の呼び出しか登録の位置だけを変え、`abandonedSettled` の呼び出しは残す）。patch ごとに当てて `-Filter 'OneStarMaker\.Tests\.BuildContent\.Distribution\.ContentHttpArtifactSourceTests\.Abandoned'`（7 件）を流し、戻した。7 run とも step `failed`・exit 1、Unity は自然終了、compile error 0。

| patch | 名指しの test | 赤になった test（7 件中） | 赤の理由（XML の message） |
|---|---|---|---|
| P1 | send・成功／取消／失敗 | 名指しの 3 件だけ | 「後で終わった send の linked source は破棄される」が偽 |
| P2 | read・成功／取消／失敗 | 名指しの 3 件と read・Dispose が投げる | 「後で終わった読みの linked source は破棄される」が偽 |
| P3 | send・取消／失敗 | 名指しの 2 件だけ | 同上（send） |
| P4 | read・取消／失敗 | 名指しの 2 件だけ | 同上（read） |
| P5 | send・成功 | 名指しの 1 件だけ | 同上（send） |
| P6 | read・成功 | 名指しの 1 件と read・Dispose が投げる | 同上（read） |
| P7 | read・Dispose が投げる | 名指しの 1 件だけ | `TimeoutException: abandonedSettled was not called.`（25 秒の上限。§2.8 のとおり有限に失敗） |

  P2・P6 で名指しの外の read・Dispose が投げる が赤なのは、その test も後で成功で終わる read なので、同じ誤りに当たるため（言明と矛盾しない）。名指しの test が赤にならない patch は無い。
- 証拠の所在: X の worktree の `TestResults/judge-c/`（`limited/`、`patch-P1`〜`patch-P7/`、`patches/`。XML・log・`step.json`・見張りの summary）。evidence bundle と Artifact Storage への保存は、`U2` を取り直した後に判定 C の残りとまとめて行う。
- **動作確認の生の記録の照合（DR-C1。`opcheck-1213b`、head `aa422ec3`）:** 判定 C の担当が照合 script（`judge-c/judge_opcheck.py`。期待は X の publish の結果 file と `mock-requests.jsonl` から導き、ready の値は使わない）で、Y の package（SHA-256 は 3 つの値で一致）と X の記録を読んだ。195 項目のうち不成立は AC5d の 1 件だけ（DC-1 のとおり、`Request` の組は 2 つとも `deliveredBytes=0`・`alreadyInstalled=1`。`U2` の取り直しで判定する）。
  - AC0: 全 case で既定の root が無い、`originRoot` は `L1` だけ、ready の写しは全 case で同じ、X と Y の commit は `aa422ec3`、Y の `git status` の前後を記録、`manifest.json` と lock は X と同じで GDK の生成物は無い。Unity は Y が各 case の `6000.6.9f1`、X が batch の log の `6000.6.9f1 (8c45277fb9c5)`。`core.autocrlf` は Y・X とも `true`（X は system の gitconfig）。
  - AC1・AC2・AC6: `W1`（python）・`W1m`（模擬）で `Acquired`、手元の試行は `NotFound`、LAN の試行は `Installed`、revision と digest は X の publish の結果 file と同じ。Title は `ContentDirectory`・`VerifiedDigest`、game の log に `Player ready`、record の Error・Exception 0。`U1`（python）で AC5 の X の記録以外が成り立つ。
  - AC3: `O1` の base は LAN から取得、`overlayCheck=matched`、Title は `ContentOverlay`・`RecordedBaseMatch`（上書きの identity）、HpGauge は X の revision と digest・`ContentDirectory`・`VerifiedDigest`、token は固定 patch の `S42-AC1-UXML-TOKEN`。
  - AC5（`U1m`）: 起動の key は模擬の server の `U1m` の URL、`unitOriginDirectory` は無い directory。先読み 2 単位 `Succeeded`、季節の 2 scene が stable、単位の記録の写し 4/4 が X の単位の記録と同じ SHA-256。X の記録に全単位の `transport.json` と content、revision の索引の GET。
  - AC7・AC7t・AC7u: `T1` は `IntegrityFailure`、`T2` は `NotFound`・LAN の `Unreachable`・`TransportFailure: HTTP response body ended after 65536 of 576604 bytes`。どちらも取得の後と Play の後に `installed` に無く `staging` は空、Play は `Reject`（`NoVerifiedCandidate`）で Play の入口の取得が同じ状態で止まった。`T1u` は Play が `Reject`、`installed` は `common` だけ。`T1p` は先読みの `InGameScene` が `Failed`（`IntegrityFailure`）で install されない。
  - AC8〜AC11: `F1`・`F2`・`F3`・`F4` の 10 回の全てで、(a) 止まっている間に Unity の `Established` が在り、(c) 結果＋10 秒以後の 12 sample で Unity の接続 0、(d) X の記録の `client-closed` が `stall-start` と同じ数（1・1・1・10）、(e) 結果＋10 秒で捨てた操作の started＝settled で、増え方は回ごとに 1、domain は全 sample で同じ。(b) は `F1` 31289 ms・`F4` 30134〜34089 ms（`headers timed out`、`Unavailable`）、`F2` は進捗の最後の増加から 35116 ms（`body idle timed out`、`Unreachable`）、`F3` は `Canceled`。10 秒**以内**の収束（外部実装レビュー 2026-12-13T14:58:42Z の確認点）: 13 回（`F1`・`F2`・`F3`・`F4` の 10 回）の全てで、Unity の接続 0 と started＝settled は結果の sample（結果＋0 ms）で既に成り立ち、結果の後の 16 sample（結果＋約 42 秒まで）の全てで崩れなかった（照合 script の (c) は「結果＋10 秒より前に 0 の sample が在り、以後の全 sample が 0」、(e) は「結果＋10 秒までの最後の sample で一致」を検査する）。`F3` は止まった取得を呼び手の取消で解いた case で、期限の失敗ではない（`Canceled by the caller.`）。
  - M1〜M4: **M1 は部分成立で、答えた範囲を記録済みとして GO の条件を満たす**（owner の決定。下の「M1 の扱い」）。答えた範囲: (1) whole の LAN cold と local cold の合計: Play の入口の `entryMs` は `W1` 6923・`W1m` 6519・`L1`（手元の取得元）6892。(2) whole の転送: X の記録で `W1m` の 256 件の GET（7.8 MB）は最初から最後まで 5206 ms（`entryMs` 6519 の内。残りの照会の後・hash・install・登録・初回 Scene は分けられない）。(3) 単位の段ごと（製品の `[ContentUnits] supply` の行）: `U1` の先読みは `InGameScene` acquire 813・verify 13・total 826、`Season_Spring` acquire 5679・verify 122・total 5801、要求の組（install 済み）は queue 2/1・acquire 101/199・verify 14/92・handoff 2/2・section 9/5・total 129/299。`U1m` は先読み acquire 855/4089・verify 14/97・total 869/4186、要求の組 total 132/286。答えていない範囲: whole の hash・install・登録・初回 Scene の段ごと、単位の acquire の中の照会・転送・install の内訳（製品に計時の口が無い）、単位の local cold（凍結の計画は `L1` を whole の 1 case だけ置いた）。前の版のこの行は (2)(3) を落とし、段ごとが無いことを「取れない」とだけ書いていた。M2 は `対象なし`（§6）。M3 は `F4` の handle 1763→1780・thread 138→137。M4 は `U1m` の要求の組 2 つが `deliveredBytes=0`・`alreadyInstalled=1`（見込みどおり）。
- **AC14:** implementation head `269771de` で `pwsh tools/s43b-lan-server.Tests.ps1` 15 executed・0 failed（B の 2 巡目の `times` の test を含み、明示の bind と固定の port、接頭辞ごとの root と program、止まっている間は server から閉じず client の切断の時だけ `client-closed`、RunId の 404、証拠の PUT の重複・上限・短い body の拒否を含む）。基盤の offline test は `Scenario` 25・`ScenarioUnity` 31・`ScenarioDriver` 20、どれも failed 0（B の 2 巡目は基盤を変えていない）。`contract-audit` は errors 0・warnings 0。
- **AC15:** `git diff --name-only 6471f103 269771de` は §3 の file と、基盤の offline test 2 つ（§6 の置き場の判断。AC15 が許す）と、HANDOFF・program だけ。
- **発見 C（2 巡目。修正差分 `aa422ec3`..`269771de` だけ）:** 阻害の指摘なし。DC-1 は閉じた: 模擬の server の `times` は `times` を持つ規則にだけ効き（`Take`。数は site と規則の番号ごと、使い切った規則は次の規則へ落ちる）、他の site と既存の規則の当たり方は変わらない。driver は `U2` の接頭辞の規則の先頭に、先読みが最初に取る単位の最大の content の file を 1 回だけ 503 で返す規則を置き、先読みの行を待ってから「スタート」を送る。`U1`・`U1m`・`T1p` の手順は前と同じ（消した分岐は `U2` だけが通っていた）。期待する順は製品の `ContentUnitSupply.cs` と合う（先読みの失敗で以後の先読みを止め、要求は試していない単位も取る。動作確認の `T1p` で、先読みが失敗した単位を要求の組が取り直しに行ったことを観測済み）。実機で起きるかは `U2` の run で見る。AC5d の case の読み替え（§6 の決定記録）は判定の条件を変えていないので受ける。DR-C1 の再利用の範囲は狭めない（変更は `U2` の経路だけで、他の case の入力に届かない）。B が §6 に書いた起動の直し（X は `-Only PublishWhole,PublishUnits,Serve`、新しい RunId、stop は実行担当が叩く）を判定 C の手順にする。
- **限定 run と patch の run の再利用（[点検](../../.agents/skills/osm-workflow/references/flow.md#限定-run-と-patch-の-run-の再利用)）:** 新しい head `269771de`。`D` = `git diff --name-only bc460cc8 269771de -- . ':!docs'` は `tools/s43b-lan-server.ps1`・`tools/s43b-lan-server.Tests.ps1`・`tools/s43b2-lan-cross-machine.ps1`。限定 run は `D` が空でないので手順 2 に当たるが、`D` は製品の file・test・test の入力・runner とその入力のどれでもなく、限定 run の入力（Unity の project と runner）に届かないので再利用する。

| patch | 受け入れ条件 | 名指しの test | run を取った head | 扱い | 理由 |
|---|---|---|---|---|---|
| P1〜P7 | AC12 | §5 の表のとおり | `bc460cc8`（製品の code は `aa422ec3`） | 再利用 | 点検 1: patch が触る `ContentArtifactSource.cs` は `D` に無い。2: 名指しの test の file は `D` に無い。3: 入力（test の class・asmdef・runner）は `D` に無い。4: DC-1 の違反根拠は AC5d で AC12 ではない。`D` に製品の file が無いので手順 4 は当たらない |

- 残り: `U2` の取り直し（新しい RunId。X の `-Only PublishWhole,PublishUnits,Serve`、Y の `-Only U2`）、evidence bundle の保存。
- **外部実装レビュー（PR #286 のコメント、2026-12-13T14:58:42Z、読んだ head `f152bb95`）:** 判定は「実装の方向は妥当。U2 の実機検証を続けてよい。最終 GO の前に M1 の未達の扱いを確定」。P1（M1 の計測範囲が縮んだまま GO の条件に残る）を受け、上の M1 を部分成立に書き直した。製品・AC12・DC-1 の直し・再利用への所見は阻害なし。AC8 (c)/(e) の確認点は上の AC8〜AC11 に記録した。
- **M1 の扱い（owner の決定、2026-12-14。owner の言葉「Move the rest to U11」）:** M1 は上の答えた範囲で記録済みとし、答えていない範囲（whole の hash・install・登録・初回 Scene の段ごと、単位の acquire の中の照会・転送・install の内訳、単位の local cold）を program §10 の U11 へ送る（harvest で U11 に書く。M2 と同じ扱い）。§2.6 の M1 の行と §2.7 の GO の定義は凍結のまま変えず、この決定記録で読む。理由: 段ごとの内訳には installer と Play の入口への計時の口が要り、製品の変更で §3 の責務の外（[新しい事実の分類](../../.agents/skills/osm-workflow/references/phases-and-handoff.md#新しい事実の分類) の A 再開に当たる）。このスライスの問い（LAN 越しの取得が契約どおり成り立つか）の合否には効かない。採らなかった道は、計時の口を足して A を再開し M1 を全成立させること。
- RunId `judge-1213c`（2026-12-13、`269771de`）は未完で捨てた: X は 2 つの publish が自然終了し `Serve` の ready まで進んだ。Y は 20:41:38 JST に予期せず停止した（System log の Kernel-Power 41・EventLog 6008。その後 OS の更新で 10.0.26200 → 10.0.26300）。Y の `U2` は止まる前に進んでいた（Y の session の報告。Y の `editor-1.log`）: LAN から whole の取得が `Acquired`、`EnteredPlay`、先読みの `InGameScene` が `Failed`（`NotFound`、acquireMs 22165）、要求の組の `InGameScene` が `Succeeded`（`deliveredBytes=1245188`、acquireMs 39166）。case-end・Send・exit code は無く、証拠の package は X に届いていない。**前の版のこの行の「Y からの GET が届かない」は誤り:** 判定役が見たのは python の server（whole の site）の出力だけで、模擬の server の `mock-requests.jsonl` は見ていない。その記録も、判定役が `Serve` を stop の口を通さずに process ごと止めたので残っていない。上の観測は AC5d の期待の順と合うが、片側の記録しか無い未完の run なので判定の入力にしない。Y の片付け（`-Only Cleanup`）は使用中の記録を Harness README の手順で解いた後に exit 0。次は別の RunId で取り直し、X の `Serve` は stop の口で止める。

- **`U2` の取り直し（RunId `judge-1214a`、2026-12-14、X・Y とも `269771de`。X の driver は `def16114`（`269771de` との差は `docs/` だけ））:**
  - X: `PublishWhole` は自然終了（exit 0）。`PublishUnits` は released の行（07:47 JST）の後に既知の Unity の終了 stall に入り、27 分後に判定役が Harness README の規則で止めた（driver の記録の batch の pid 14824・command line・作成時刻で確かめた。publish の出力は止める前に書き終わっていた。publish は判定の入力ではない）。その前に、judge-1213c の `Serve` を stop の口を通さず止めたために残った X の checkout の使用中の記録と予約を、`scenario-checkout.ps1 -Operation release`・`unreserve` で解いた。`Serve` は 23:14:52Z に ready、判定役が stop の口で止め、自然終了（exit 0）。Y の package（`judge-1214a-send1.zip`、1553714 bytes、sha256 `43ea96bc…0646`）は X の受領と宣言と Y の答えの 3 つが一致。
  - Y: attempt 1 は Unity のライセンスが無く（Y の停止と OS の更新の後）、`editor-ready` の前に exit 198。U2 の GET は 0 件で、模擬の server の 1 回だけの 503 の規則は消費されなかったので、同じ RunId で attempt 2 を走らせた（owner がライセンスを直した後）。attempt 2 は driver の exit 0、case-end U2 は base ok・failure なし、Send も ok。
  - 観測（attempt 2）: whole の取得は LAN から `Acquired`、`EnteredPlay`（BuiltRoute、errors 0）。X の記録の `U2` の接頭辞の GET は 122 件で、最後は 23:39:41.601Z の `InGameScene` の `.resS` の 503（規則 0）。**その後 `U2` の GET は 1 件も無い**（次の X への要求は 00:41:28Z の証拠の PUT）。Y の log: 先読み `InGameScene` が `Failed`（`NotFound`、acquireMs 24849）、続く要求の組 `InGameScene` も `Failed`（`deliveredBytes=0`、queueMs 3、acquireMs 1652、`NotFound`: `No origin could deliver the target …u.InGameScene.`）。`Season_Spring` の supply の行は無い。game の log に Title の Error「Title → Home 失敗 … `registered-content-units` was rejected before loading: CandidatePreparationFailed」。季節の 2 scene の待ちは期限切れ、`installed` は `common`・`OutGameScene` だけ（`InGameScene`・`Season_Spring` は無い）、`staging` は空。
- **判定 C の結論（2026-12-14、head `269771de`）: NO-GO。** AC5d が成り立たない: `Request` の組は `Succeeded` でなく、`deliveredBytes` > 0 でなく、X の記録に先読みの失敗の後の LAN の GET が無い。AC0〜AC15 の他の条件は §7 の照合のとおり成り立つ（DR-C1 の再利用、限定 run、patch の run、AC14、AC15）。M1 は owner の決定で記録済み。原因は未確認（judge-1213c では同じ commit・同じ順で要求の組が LAN から取って成功しているので、順や時刻に依る分岐の疑い。judge-1213c は片側の記録しか無い未完の run で判定の入力ではない）。B へ戻す（§0 の引継ぎ票）。全回帰ゲートは GO の後なので走らせていない。

- **`U2` の NO-GO の因果の spike（2026-12-14、B の 3 巡目。X の 1 台だけ。製品・基盤・driver は変えていない。一時の診断の test は commit していない）:**
  - 確かめる条件: judge-1214a の `U2` で、先読みの失敗の後の要求の組が X に 1 件の GET も出さずに 1.65 秒で `NotFound`（段 3 の尽き）で終わった経路。観測範囲: 製品の code・模擬の server・Unity の Mono の HTTP の client の組で決定的に起きるか。終了条件: 因果が log か限定の再現で確かめられ、分類を記録した時。
  - 時刻の対応（Y の driver の記録と X の `mock-requests.jsonl`）: X の時計は Y より約 5 秒進む（§5.4 と同じ。Y の「Acquire content」の送信 23:38:41.8Z と X の最初の GET 23:38:48.0Z が合う）。X の `.resS` の 503（23:39:41.60Z、X）は Y の約 23:39:36.6Z で先読みの物、Y の driver が先読みの失敗を読んだのが 23:39:40.58Z、「スタート」の送信が 23:39:45.07Z（X の約 23:39:50）。それ以後 `U2` の GET は X に無い。
  - 段 1（Unity なし）: X の loopback で模擬の server を judge-1214a の `U2` の site の規則のまま起こし、.NET の `HttpClient` で `.resS`（503）→ head → `transport.json` を GET した。503 の後も全て即 200 で、記録の行も残った。**模擬の server が 503 の後に答えなくなる線は否定。**
  - 段 2（Unity の Mono、`watch-unity-run.ps1` 越しの限定 run、1 件 Passed）: 模擬の server（loopback、`-Root`、`content/payload.bin` を 503・`times` 1）に対し、取得元の列を「無い directory → HTTP」にした pin の取得を 2 回続けた。1 回目は `NotFound`（HTTP の試行は `Unreachable`・`Artifact request failed: 503`）、2 回目は head・`transport.json`・content を GET して `Installed`。**503 の後に Mono の client が同じ取得元へ送れなくなる線は否定。**
  - 段 3（同、1 件 Passed）: X の judge-1214a の units の publish（索引の SHA-256 `99df0406…950e`、Y の run と同じ）と `U2` の site の規則（`.resS` の 503・`times` 1 と 32768 bytes / 秒）で、製品の `ContentUnitAcquisition.AcquireLeasedAsync` を `InGameScene` に `Speculative` → `Demand` の順で同じ取得元の列で呼んだ。1 回目は 26098 ms で `UnitFailed`（`NotFound`、HTTP の試行は 503 の `Unreachable`。実機の先読みの 24849 ms と同じ形）、2 回目は head と `transport.json` から全 content を GET し、`.resS` は遅い転送の 200 で、44048 ms で `Acquired`。**製品と模擬の server の組は、この順で要求の組を LAN から取らせる**（judge-1213c の観測と同じ）。
  - 所要の照合（.NET、X の上）: 閉じた port（X の LAN の address と loopback）への GET の接続の拒否は 1 回あたり約 2.0 秒（Windows の再試行）。pin の照会は head と `transport.json` の 2 回の GET をするので、拒否なら約 4 秒、firewall で落とされれば 30 秒の応答の期限になり、どちらも 1.65 秒と合わない。1.65 秒で X に何も届かない形に合うのは、Y の側で送る前に即座に失敗する場合（Wifi の一時の切断などで経路が無い）だが、Mono での所要は測っておらず、実機の試行の理由は record にも log にも無いので確定していない。
  - Y の event log（2026-12-14、Y の担当が読み取りだけで確かめた。Y の時計。adapter は Wifi の 1 本だけで、有線は未接続）: `WLAN-AutoConfig` の 11004（security の停止）が 23:39:46.973Z、`NetworkProfile` の 10001（切断）が 23:39:46.985Z、NCSI の V4・V6 の機能の喪失が 23:39:47.449Z。再接続は 8000（23:39:52.706Z）→ 11001（23:39:54.318Z）→ `NetworkProfile` の接続（23:39:54.45Z 頃）、V4 のインターネットの到達の回復は 23:39:56.084Z。IP の変化の行は無い。前後 10 分（23:29Z〜23:50:30Z）で切断・再接続はこの 1 回だけ。別に、1 秒以内に戻る security の停止・再開の組が 23 回ある。
  - 突き合わせ: 要求の組の失敗の log は Y の 23:39:47.012Z（`U2-log-recorder.json`）で、`totalMs` 1655 から開始は 23:39:45.357Z。切断の記録（23:39:46.97Z）は失敗の 27 ms 前で、要求の組の 1.65 秒の中に入る。X に GET が届かなかった事、所要が接続の拒否（約 4 秒）にも応答の期限（30 秒）にも合わない事と矛盾しない。
  - 分類: **環境の一過性**（Y の Wifi の切断）。製品・基盤は変えない。driver には、待っても入らない状態を待たずにプレイし直す変更を B 適応として足した（§6 の B の 3 巡目）。切断の後に要求の組が 1 回の失敗で終わり、Title の遷移も取り直さない事は製品の欠け（観測: 7 秒の切断の後、60 分のあいだ取得も遷移も起きなかった）で、§2.5 の「Wifi の切断・再接続の下の挙動」（U11）が持つ。AC5d は同じ形の取り直し（判定 C の `U2` の run）で判定する。自動の再試行は 13 章「まだ保証しないこと」のまま。終了条件は満たした。
- **`U2` の取り直し（RunId `judge-1214b`、2026-12-14、X・Y とも `ef6a3057`。`269771de` との差は `tools/s43b2-lan-cross-machine.ps1` と `docs/` だけで、製品は同じ）:**
  - X: 始める前に、judge-1214a の X の `Cleanup`（§6 の「別の呼び出し」）が未実行で checkout の予約が残っていたので、judge-1214a を走らせた worktree から `-RunId judge-1214a -Only Cleanup` を流して解いた。`PublishWhole` は publish の結果 file の完成（03:24:49Z）の後に既知の終了 stall に入り、18 分後に判定役が Harness README の規則で止めた（command line・作成時刻・親の pwsh・thread 1 本と CPU の増加を確かめた。`base/PublishWhole/1/stall-note.json`。publish は判定の入力ではない）。`PublishUnits` は自然終了。`Serve` は Y の `Send` の後に判定役が stop の口で止め、driver は exit 0。Y の package（`judge-1214b-send1.zip`、365523 bytes、sha256 `0787d420…5f71`）は X の受領と宣言と Y の答えの 3 つが一致。
  - Y（Y の担当の報告と package）: `-Only U2` で driver の exit 0、case-end `U2` は base ok・failure なし、Unity は自然終了（`editorForced` 偽）。プレイは 1 回（失敗したプレイは無く、プレイし直しは起きていない。説明を要る失敗は無い）。Y の担当が読んだ `WLAN-AutoConfig`・`NetworkProfile`・NCSI の event log は 03:45:30〜03:51:00Z で 0 件。
  - 照合（判定 C の担当の script `TestResults/judge-c/judge_u2_1214b.py`。期待は X の publish の結果 file と `mock-requests.jsonl` から導き、ready の値は使わない）: 18 項目が全て成立。AC0（`U2`）: 既定の root が無い、`originRoot` が無い、ready と Y の commit が `ef6a3057`、Y の `git status` の前後が空、Unity `6000.6.9f1`。AC5d: 起動の key は `U2` の接頭辞の URL で `unitOriginDirectory` は無い directory。単位の供給の記録は (1) `Prefetch` `InGameScene` `Failed`（`NotFound`、acquireMs 24114）、(2) `Request` `InGameScene` `Succeeded`・`deliveredBytes=1245188`・`alreadyInstalled=0`、(3) `Request` `Season_Spring` `Succeeded`・`deliveredBytes=5393110`・`alreadyInstalled=0` の順（§6 の期待の順と同じ）。どちらの単位も先に `Prefetch` が取得していない。X の記録の `U2` の接頭辞に 503 は先読みの `InGameScene` の `.resS` の 1 件だけで、その後に `InGameScene` の `transport.json`・content 15 件（1245188 bytes）と `Season_Spring` の `transport.json`・content 171 件（5393110 bytes）の 200 が在り、bytes は Y の `deliveredBytes` と一致する。季節の 2 scene（`InGameSession`・`Spring_Cell_0_4`）が stable、Play の record の Error・Exception 0、2 単位とも `installed` に在る。
  - 限定 run と patch の run の再利用（[点検](../../.agents/skills/osm-workflow/references/flow.md#限定-run-と-patch-の-run-の再利用)）: `D` = `git diff --name-only 269771de ef6a3057 -- . ':!docs'` は `tools/s43b2-lan-cross-machine.ps1` だけ。上の `269771de` での判断と同じ理由（製品・test・test の入力・runner とその入力のどれでもない）で、限定 run と P1〜P7 を再利用する（run を取った head は `bc460cc8`、点検 1〜4 は上の表と同じに満たす）。`U2` 以外の case の証拠（DR-C1）も、変更が `U2` の経路だけなので再利用する。
- **判定 C の結論（2026-12-14、implementation head `04bed09e`、run の head `ef6a3057`）: GO。** AC0〜AC15 が成り立つ（AC5d は judge-1214b、他は上の DR-C1 の照合・限定 run・patch の run・AC14・AC15 の再利用）。M1 は owner の決定で記録済み、M2 は `対象なし`、M3・M4 は記録済み。判定 C の担当は B・動作確認・spike の session と別の session。`risk: normal` で証拠の監査は省く（D-6）。次は evidence bundle の保存と全回帰ゲート。
### 全回帰ゲート

- 状態: 通過（`6d0b97ca`）
- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -WithGraphics -OutputRoot <新しい directory>`（空 filter）。2026-12-14 08:23〜09:10Z（47 分）。
- 結果: step `status=passed`・`exitCode=0`、Unity は自然終了（見張りの `forcedStop` 偽、`watchExit` 0）、compile error 0。XML は total 4134・passed 4077・failed 0・skipped 57・inconclusive 0、root result `Passed`。受容した失敗は無い。
- 条件: 判定 C の GO（証拠の監査は `risk: normal` で省略）、外部実装レビューの最後の所見（head `2a374596`）は阻害なし。ゲートの後の差分は文書・HANDOFF と `tools/s43b2-lan-cross-machine.ps1` の header の注記（harvest で HANDOFF への参照を書き換えた）だけで、`unity/` の外にあり runner とその入力でもないので流し直さない。
- Evidence: XML・log・`step.json`・見張りの summary を判定 C の bundle とは別に Artifact Storage に stage した（task `s4-3b-2-lan-fetch`、locality `local`）。

## 8. Phase C'

- 状態（工程ごと）: 独立レビュー 省略（risk: normal）、証拠の監査 省略（risk: normal）

## 9. Phase D

- owner の指示（2026-12-14）: 「続けて 何もなければphaseDに進んでマージして後始末して」。
- 保存・引渡し確認: 判定 C の evidence bundle（264 file）と全回帰ゲートの Evidence（7 file）は ローカル固定済み（未昇格）。取得案内は git 管理外の取得案内の置き場の `s4-3b-2/`（main checkout の置き場）に 2 つ。実行担当が別 process の fetch と必須 file の閲覧を確かめ、取得案内だけを渡した別の担当の取得も確かめた。run を取った head はローカル tag `evidence/s4-3b-2/1`（`ef6a3057`。他の run の head はその祖先）で到達可能に保つ（push しない）。
- Evidence の日次清掃 job: 非仮想化の pwsh で `evidence schedule status` を流し、`failed`・`scheduler-identity-mismatch` だった。この確認では直さない（owner が Artifacts README「自動清掃」の切替手順で処置する。PR #285 の Phase D と同じ状態）。
- harvest: 13 章・35 章・実測の事実・Harness README・repo の README「試す」7・docs/README・program（§8 の行、§9.1、「S4-3b-2 から移送した入力」、U11 の (bv)〜(bz)）。18 章は 35 章への pointer だけなので変えない。driver の header の HANDOFF への参照は、削除の前の commit を指す形にした。
- 未完了事項: owner の日次清掃 job の処置。
