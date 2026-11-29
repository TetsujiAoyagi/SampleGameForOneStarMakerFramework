# LAN の取得元 — S4-3b

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。空欄を保存済み・引渡し済みと扱わない。

- type: `slice`（[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-3b。分け方は §2.5）
- status: `Phase D 中`（§9。C' の独立性制約は owner が受容、外部レビューの P1・P2 は決定記録 DR-1）
- branch: `claude/lan-content-origin`（PR の base は `develop`）
- implementation base commit: `3b79733b5c43ac0a9ef71393d6df831b5c1fe415`（`develop`、2026-11-28、PR #219 の merge）
- implementation head commit: `d4efe16bc842af4923a2d913bf855e5cc0d35e95`
- A3 凍結記録: owner（root）、2026-11-29、revision 0（凍結版はこの記録を含む commit。凍結した内容は commit `3132d5d41fe58adc26d4613eea8d912dc635659f` の本書に、§0 の凍結の記録と票を足した物）。根拠: owner の chat の指示（A3 凍結前・再レビューの反映の後に凍結して Phase B へ進む）。§2.9 の O-0〜O-4 は同日に推奨案のとおり承認済み。外部計画レビュー 3 巡、横断計画レビュー、A3 凍結前レビュー 2 巡と内部の点検の採否は §5.1
- risk: `high`（Framework の公開面に LAN の取得元の入口と進捗の型を足し、取得元の呼び出しを thread pool へ移して打ち切りと寿命の規則を変え、取得を Editor の main thread の外で走らせて同時の要求を合流させる。高リスクの例の「公開 API」と「並行処理」に当たる。program の行は `normal`）
- owner: root（依頼者）
- created: 2026-11-28
- expires: 2026-12-31、または Phase D で harvest・削除した時点
- harvest to: [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「取得元と取得」と「まだ保証しないこと」（LAN の取得元、期限、取得元の呼び出しの契約、stream と取得口の寿命、進捗、どの thread でも呼べること、移動の再試行）、[18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「宣言からの Play 経路」の取得の操作（LAN の設定、合流、進捗、main thread の外）、[Harness README](../../tools/Harness/README.md)「実機の検証の scenario」（補助の process の ready の待ちと実の使い方）、repo の README の「試す」7、[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の行と後続へ送る入力
- Phase A snapshot の取得案内・状態: 該当なし（機械向けの期待値・照合 script は無い。§5。A2 の入力は本書の固定 copy と base の code だけ）
- Phase B result snapshot の取得案内・状態: 未生成（B の test の原記録はローカルの作業 directory にだけあり、保存・引渡しはしていない。判定に使う証拠は Phase C の実行担当が取り直す）
- evidence bundle の取得案内・状態: ローカル固定済み（未昇格）。判定 C の担当が 2026-11-29 に task `s43b-lan-content-origin` へ `evidence stage` した。取得案内は進行役の session の group の共有 notes（git 管理外）にあり、送信側の別 process の fetch と閲覧は確認済み、受け手の session での取得確認は未了
- C' blind bundle の取得案内・状態: ローカル固定済み（未昇格）。進行役が 2026-11-29 に task `s43b-lan-content-origin` へ `evidence stage` した。取得案内（所見を含まない）は進行役の session の group の共有 notes（git 管理外）にあり、送信側の別 process の fetch は確認済み
- 引継ぎ票:
  - 次の Phase・役割: Phase D（owner のマージ判断）。
  - 次の作業: §7 の判定 C（GO）と §8 の C'（blocker なし、独立性制約あり。owner が受容）と §9 の決定記録 DR-1 を突き合わせてマージを判断する。その後、Evidence の保存・引渡しの確認、harvest（§0 の harvest to と DR-1 の 13 章・program §8 の項目）、本書の削除、task の終了。
  - 引き継ぐ commit: この票を含む commit（SHA は PR の状態ブロックで渡す）。
  - 読む範囲: 全節。
  - 必要な権限: マージ（owner）、Artifact Storage の通常操作（`fetch`、`evidence schedule status`）。
  - 停止規則: 外部レビューで凍結条件・常時契約への違反が示されたら、マージせずに §2.7 と新しい事実の分類で修正先を決める。
  - 引き渡さないもの: なし。

### 実測の方法

- base `3b79733b` の worktree で code と文書を読み、行数は `Get-Content` で数えた。Unity は起動していない。
- 前例は S4-3a の HANDOFF（PR #214 の履歴）の §0〜§2 と決定記録 DC-2 を読んだ。S4-3a の結論は、merge した 13 章・18 章と program §8 の S4-3a の行と「S4-3a から移送した入力」を正とした。

## 1. 目的と対象外

- 目的: 手元の取得元に無い検証済みの content（目的 build）を、LAN の取得元（同じ network の HTTP の server が配る publish 済みの directory）から、S4-3a と同じ 1 つの操作で取得・検証・install して、Play（経路 Built）の base に使えるようにする。LAN の取得元は信用せず、network の失敗（届かない、応答が来ない、途中で止まる、途中で切れる）と取得元の不正（申告や bytes の食い違い）では、未検証の bytes や別の revision に切り替えずに、取得元ごとの理由を示す。遅い転送は利用者が止められ、その間も Editor の操作を塞がず、進み具合が見える。同じ対象の 2 つ目の取得の要求は、走っている取得に合流する。
- 利用者: (a) 手元の取得元に無い検証済みの content を、LAN の server から受け取って Editor で Play する人（遊ぶだけの人、編集する開発者）。(b) 手元の publish 済みの directory を LAN に配る人（publish した開発者。OSM の外の static な HTTP の server を使う）。(c) 取得元の実装を足す host の開発者。
- 目的・利用者の改訂の記録: A0 の文言のまま（A1 で改めていない）。
- 対象外（所有は §2.6）:
  - 別の PC で build・publish した base を受け取った時の答え（Editor）と、実の 2 台の間の LAN（S4-3b-2。開始条件は別の PC の用意）。本書の検証は、この PC の loopback の模擬の server で成り立たせる。
  - 受け入れ版 `SupportedUnityVersion` の literal、transport の protocol の版、CI で build した Player の入力の指紋の改行（S4-3b-3）。
  - 共有 folder（SMB の UNC の path）を LAN の取得元にすること（§2.2 の D-1）。OSM が HTTP の server を配ること（D-2）。
  - 取得を始めるきっかけ（Play を押した時、先読み、checkout hook。S4-3c）。本書の取得は S4-3a の窓の操作と `eval` から始まる。Play の入口（`PlayEntry*.cs`）は、D-8 の取得の走っている間の拒否の 1 条件と、窓の進捗の 1 行の他は変えない。
  - base の選び方と pin を運ぶ経路（S4-3d）。要求の時点の install と登録、Runtime の取得（S4-4、program §10 の U10）。
  - cloud の取得元、認証、自動の再試行、途中からの再開、配布の単位の変更（revision 全体の取得のまま）、署名による検証。
  - 取得の段ごとの所要の計測（program §9 の G19）。
- 現況（base `3b79733b`）:

| 事実 | 場所 | 本書に効く点 |
|---|---|---|
| 取得元の差込口 `IContentOrigin` は照会 `FindAsync`（非同期）と `OpenArtifacts`（同期）の 2 つ。doc は「`OpenArtifacts` と取得口の `Dispose` は同期で待たない契約で、共通の側はこの 2 つを打ち切れない」と書き、`FindAsync` と取得口の `OpenReadAsync`・stream の `ReadAsync` が Task を返す前に止まった時の規則は無い（S4-3a の決定記録 DC-2 が S4-3b へ送った） | `Runtime/BuildContent/Distribution/ContentOrigin.cs`（118 行。`:19-20`、`:23-36`） | 取得元の呼び出しの契約を決める（D-5） |
| guard は `origin.FindAsync(...)` を呼び出し元の thread で呼び、返った Task を `AwaitOrAbandon` で待つ（取消で待たずに戻る）。Task を返す前に止まる実装は呼び出し元を止める。`OpenArtifacts` は guard の constructor で同期に呼ぶ。stream の `ReadAsync` も呼び出し元の thread で呼ぶ | `ContentOriginGuard.cs`（356 行。`:41-56`、`:76-98`、`:151-169`、`:211-235`、`:260-292`） | 打ち切れない 3 つの呼び出しが残っている |
| guard の `Dispose` は取得口をすぐ破棄する。stream は、打ち切った読みが走っている間は破棄を遅らせ、読みの後に閉じる。取得口と stream の破棄の順は決まっていない（遅れた読みが残る間に取得口が破棄されうる） | `ContentOriginGuard.cs:171-178`、`:327-341` | DC-2 の「stream と取得口の寿命」（D-6） |
| 取得元の実装の共通の形 `IndexedContentOrigin`（internal）は、相対の所在を開く関数（`Opened` / `Missing` / `Unreadable`）と取得口を作る関数を受ける。public の入口は `ContentOrigins.Directory` だけで、file の有無と open を同期に行う（UNC の path も受けるが、SMB の失敗では同期の呼び出しが長く止まりうる） | `IndexedContentOrigin.cs`（147 行。`:36-48`、`:127-145`） | HTTP の取得元は同じ形の上に足せる（D-1） |
| HTTP の取得口 `HttpContentArtifactSource` は public。redirect を辿らず、2xx 以外（404 を含む）を `TransportFailure` にする（「無い」と「読めない」を区別しない）。期限は request の開始から最後の読みまでの合計 60 秒で、大きな file は正常な転送でも切れる。`Content-Length` より短く切れた body は EOF として返りうる（短さは installer の大きさの照合で `IntegrityMismatch` になる） | `ContentArtifactSource.cs`（162 行。`:40-93`、`:64-67`、`:72-74`、`:115-134`） | 404 の読み方、期限、切断の振り分けを変える（D-3、D-4） |
| 調停 `ContentAcquisition.AcquireAsync` は `ConfigureAwait(false)` を付けず、呼び手の同期 context で続く。進捗の口は無い | `ContentAcquisition.cs`（332 行。`:31-51`、`:133-212`、`:304-325`） | 進捗（D-9）と thread（D-10） |
| installer は install の全体（取得口からの読みを含む）の間 cache の transaction の lock を持ち、2 つ目の操作は待たずに `Busy` になる。最後の公開は `Directory.Move` で再試行しない。content の file は順に 1 つずつ読む | `ContentInstaller.cs`（185 行。`:43`、`:105-108`、`:113`）、`ContentCacheStore.cs:98-117` | 遅い転送の間、Play の入口と他の install が `Busy`（D-7）。移動の再試行（D-11） |
| cache の削除（`DeleteRevision`）の tombstone への移動も `Directory.Move` で再試行しない。容量の確保の削除は、登録・読みの lease を持つ revision を消さない（`ContentRevisionGate.TryAcquireDelete`） | `ContentCacheStore.cs`（438 行。`:212-224`、`:383`）、`Runtime/BuildContent/ContentRevisionGate.cs`（303 行。`:39-75`） | 登録の後の revision は取得に消されない。消されうるのは Play の入口の検証から登録までの間（D-8） |
| 一時的な移動の失敗の再試行 `ContentStagingMove` は Editor の asmdef にあり internal。呼び手は Editor の 3 file（`BuildContentCoordinator`、`ContentTransportPublisher`、`ContentOriginHeadWriter`） | `Editor/Build/Content/ContentStagingMove.cs`（93 行。`:30-92`）、Runtime の `AssemblyInfo.cs:7`（`OneStarMaker.Editor` へ internal を見せる） | Runtime へ移せば Editor の呼び手はそのまま使える |
| 取得の操作 `ContentAcquireLauncher` は 1 つずつ走り、走っている間の 2 つ目の `Start` は `Rejected`。Play の間・移行の間・compile の間は始まらない。main thread の上で非同期に走る。進捗を持たない。既存の test は 2 つ目の `Start` が `Rejected` であることを見る | `SampleGame/DependOnAll/Editor/Build/ContentAcquireLauncher.cs`（286 行。`:130-148`、`:169-223`、`:270-276`）、`SampleGame/Tests/Editor/Build/ContentAcquireLauncherTests.cs`（183 行。`:120-131`） | 合流（D-9）、thread（D-10）、進捗の表示 |
| host の取得元の列は手元の directory 1 つ（`AcceptDeclared`）。場所の上書きは `UserSettings/OSMContentOrigin.json` の `originRoot` | `ContentOriginSettings.cs`（57 行。`:20-56`） | LAN の取得元を列に足す（D-2） |
| 窓の取得の欄は、走っている間ボタンを無効にし「Acquiring content from the origin...」を出す | `PlayEntryWindow.cs`（240 行。`:110-127`） | 進捗の 1 行を足す |
| Play の入口は、取得が cache の lock を持つ間に押すと「cache を読めない」で拒否する | [18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「選んだ base の記録」の「使えない記録」 | 転送の間も lock を持つ決定（D-7）の帰結。S4-3c が使う |
| 実機の検証の基盤の `Start-ScenarioHelper` は補助の process を起動して保持し、case の終わり（checkout を使う case）か呼び出しの終わりに終了を確かめる。ready を待つ口と止める口は無い。実の使い方は無い（§9.1 の (b)） | `tools/Harness/Scenario.psm1`（839 行。`:482-501`、`:723-736`）、[Harness README](../../tools/Harness/README.md)「実機の検証の scenario」の `:172` | 模擬の server の port を知る手段が要る（§3 の基盤の変更） |
| HTTP の offline test は test の中の TCP の loopback の server（`LoopbackServer`、private）で、遅延・切断・404 を作れる。調停の test の表は `[Values] OriginKind` で取得元の種類ごとに同じ表を走らせる | `OneStarMaker/Tests/BuildContent/Distribution/ContentHttpArtifactSourceTests.cs`（301 行。`:237-`）、`ContentAcquisitionTests.cs`（307 行。`:31-279`）、`ContentOriginTestSupport.cs`（279 行） | HTTP の取得元を表の 4 つ目の種類にできる |
| この PC の worktree は `core.autocrlf=true` | `git config --get core.autocrlf` | 改行の検証は、この PC で値の違う checkout を作れば成り立つ（S4-3b-3） |

- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの（誰がいつ） | 目的からの正当化 |
|---|---|---|---|
| U1 LAN の取得元を設定する（任意。LAN から受け取る人だけ） | LAN の server の URL 1 つ（`UserSettings/OSMContentOrigin.json` の `lanBaseUrl`。開発時の宣言。手で編集する） | 取得元の id（`samplegame-lan`）、信頼（`AcceptDeclared`。owner の決定）、手元の取得元の後に当たる順、期限（host の既定値） | LAN の場所は機械が導けない。使わない人には入力が無く、動きは S4-3a のまま |
| U2 取得する | 「Acquire content」のボタンを押すこと（S4-3a のまま） | 対象の組（取得元の head。自動導出）、当たる順（手元 → LAN。既定値）、cache root と budget（Delivery の窓の設定） | 目的の「同じ 1 つの操作」 |
| U3 取り消す | 「Cancel」を押すこと（S4-3a のまま） | 打ち切りと片付け（共通の側） | 目的の「遅い転送は利用者が止められる」 |
| U4 進み具合と結果を読む | なし（窓と Console を読む） | 進捗（取得元、渡した bytes、全体の bytes）、取得元ごとの理由 | 目的の「進み具合が見える」「取得元ごとの理由」 |
| U5 LAN に配る（利用者 (b)） | 配る HTTP の server と、その root（publish の取得元の root `artifacts/bs2b/transport`）。OSM の外の操作 | head と revision の directory の配置（publish が書く。S4-3a のまま） | 目的の「HTTP の server が配る publish 済みの directory」。OSM は server の契約（§2.2 の D-2）だけを持つ |
| U6 取得元の実装を足す（利用者 (c)） | `IContentOrigin` の実装（開発時の宣言） | 期限の外側の打ち切り、寿命、進捗、検証（共通の側） | 取得元の呼び出しの契約（D-5）に従えば共通の側が受け止める |

自己点検: 目的の「同じ 1 つの操作」に対して、取得の時の入力は S4-3a と同じボタンだけで、LAN の URL は一度だけの任意の宣言である。「Editor の操作を塞がない」は取得を thread pool で走らせて満たし、取得の操作が走っている間の Play は理由つきで拒否される（D-7・D-8。Play を押した時の扱いは S4-3c）。この拒否は Editor の操作を塞ぐことではなく、理由つきの拒否である。

## 2. 意思決定と受け入れ境界

### 2.1 用語（S4-3a の用語に足す物）

- **LAN の取得元:** HTTP の static な server が配る、publish の取得元の root と同じ配置（`.origin/<contentSet>/<target>.json` の head と、revision の directory）。code の入口は `ContentOrigins.Http(id, baseUri)`。
- **応答の期限:** request を送ってから応答の head（status と header）が来るまでの上限。**無通信の期限:** body の 1 回の読みで bytes が 1 つも来ない間の上限。合計の上限は持たない。
- **取得元の呼び出し:** 共通の側が取得元に対して行う 5 つの呼び出し（`FindAsync`、`OpenArtifacts`、取得口の `OpenReadAsync`、stream の `ReadAsync`、取得口と stream の `Dispose`）。
- **進捗:** 調停が installer へ渡した content の file の bytes の累計と、対象の manifest の全体の bytes。取得元ごとに 0 から数える。
- **合流:** 取得の操作が走っている間の、同じ取得の入力の 2 つ目の要求が、新しい取得を始めずに走っている操作の番号と結果を受け取ること。
- **取得の入力:** `Start` が main thread の同期の区間で 1 回だけ読んだ設定の snapshot のうち、取得の結果を変えうる値: 宣言（RunPurpose）、cache root（大小文字と末尾の区切りを正規化）、budget、取得元の列を決める設定の値（手元の取得元の root と `lanBaseUrl`。id と信頼と順は host の固定なので、この 2 つで列が決まる）。合流の key はこの値の組で、要求もこの snapshot から作る（D-10。A3 凍結前レビューの P1-3）。

### 2.2 設計の決定（担当が決めた物。理由つき）

- **D-1 LAN の形は HTTP。** 共有 folder（UNC）は採らない。理由: SMB の file の操作は同期で、server が落ちると数十秒止まりうる。同期に止まる呼び出しは thread pool へ移しても thread を塞ぎ続ける（D-5）。HTTP は既に非同期の取得口（`HttpContentArtifactSource`）があり、期限と取消を自分で持てる。`ContentOrigins.Directory` に UNC の path を渡すことは拒まないが、速やかに Task を返す保証の外とし、13 章に書く。
- **D-2 OSM は HTTP の server を配らない。** 配る人は任意の static な server を使い、OSM は server の契約だけを書く: GET で相対の path の file をそのまま返す、無い file は 404、redirect しない、200 の応答は `Content-Length` を持つ（chunked と、接続の終わりを body の終わりにする応答は受けない。外部計画レビュー 1 件目の X-2）、`.origin` のような `.` で始まる directory と拡張子の無い・未知の拡張子の file も返す。理由: 最も簡単で、実の 2 台の行（S4-3b-2）が実際に使う server を見てから配るかを決められる。本書の検証の server は test の道具（`tools/s43b-lan-server.ps1`）で、製品の server ではない。**信頼の境界（横断計画レビューの W-4）:** LAN の取得元の既定の信頼 `AcceptDeclared` は、取得元の申告（head の digest）と渡された bytes が食い違わないことだけを確かめる。同じ server が head と bytes を揃えて変えた時の真正性は保証しない（S4-3a の owner の決定のまま）。真正性は pin（出所 `Pinned`。pin を渡す経路は S4-3d）がある時だけで、13 章に書く。
- **D-3 期限は応答 30 秒・無通信 30 秒、合計の上限なし。** 今の合計 60 秒を置き換える。理由: 合計の上限は大きな file の正常な転送を切る。少しずつ bytes が来続ける server は止まらないが、利用者が取り消せる。値は既定で、計測から決めない（SampleGame の所要を閾値にしない）。test は internal の constructor で短い値を渡す。期限は `HttpContentArtifactSource` が持ち、HTTP の取得元の照会（head の読み）にも同じ値が効く。**期限の測り方（A3 凍結前レビューの P1-1）:** 応答の期限は request の送信で張り、応答の head が来た時に解く。無通信の期限は body の読みごとに張り、その読みが bytes を返した時に解く（request の全体や最初の読みからの期限は持たない）。期限の待ちは internal の constructor で渡せる待ちの関数（既定は実時間）で測り、test は手で進める fake の時計に替えて、長い正常の転送が切れないこと（AC3 の正常の行）を時間で待たずに示す。
- **D-4 HTTP の失敗の読み方。** 照会の時の 404 は `NotFound`（head なし、または revision なし）、それ以外の失敗（接続できない、期限、2xx 以外、redirect、途中で切れる）は `Unavailable`。取得の段（段 3）の失敗は全て取得元の側の失敗（guard の証拠 (i)）で、次の取得元へ進む。200 の応答に `Content-Length` が無い時は、body を読まずに `TransportFailure`（照会なら `Unavailable`）にする。body が `Content-Length` より短く終わった時は、HTTP の取得口が EOF を返さずに `TransportFailure` を投げる。これで途中の切断は必ず取得元の側の失敗になり、整合性の失敗と読み違えない（X-2）。期限の失敗の文は固定の句で区別する: 応答の期限は `HTTP response headers timed out`、無通信の期限は `HTTP response body idle timed out`。試行の reason はこの句を含む（Y-4）。`HttpContentArtifactSource.OpenReadAsync` の public の契約（404 も `TransportFailure`）は変えず、状態 code を返す internal の open を足して HTTP の取得元が使う。照会（head と revision の `transport.json`）の HTTP の取得口は照会ごとに作り、返す stream がその取得口を所有して「stream → 取得口」の順に閉じる。open が失敗した時はその場で閉じる。打ち切られた照会も同じ規則で閉じる（取得元は照会をまたぐ状態を持たない。A3、G-3）。401・403 は「2xx と 404 以外」として `Unavailable`（段 3 は証拠 (i)）にする（W-3）。理由: program §4.1 の「権限拒否」は、供給元が自分の申告と bytes の食い違いとして検出する整合性の失敗を指す（同節の注）。HTTP の 401・403 は bytes を渡す前の transport の応答で、申告と bytes の食い違いではない。どちらの読みでも次の取得元へ進み、同じ対象の組だけを探すので、別の revision へは進まない（本書は認証を持たない。§1 の対象外）。
- **D-5 取得元の呼び出しの契約と、共通の側の受け止め。** 契約: 5 つの呼び出しは、I/O を待つ間に呼び出し元の thread を塞がずに Task を返す（同期の 2 つは I/O をしない）。どの thread から呼ばれてもよい（Unity の main thread を要らない）。受け止め: guard は 5 つの呼び出しを thread pool の上で行い（`Task.Run`）、呼び手の取消で待たずに打ち切る。契約に反して thread を塞ぐ実装も、取得を止めず、cache の lock を持ち続けさせない。**取消の callback（R-2）:** scope は取得元に呼び手の token を渡さず、scope が持つ自分の token を渡す。呼び手の取消は、scope の token の取消を thread pool の上で行うことだけを予約し（呼び手の取消の thread で取得元の callback を走らせない）、scope の側の打ち切りはその完了を待たない。取得元が token に登録した callback が塞いでも投げても、呼び手の `Cancel()`（launcher の main thread を含む）は止まらず例外も受けない。callback の例外は遅れた後片付けと同じ規則で、結果を作る前なら `Diagnostics`、後なら捨てる。製品の HTTP の取得口の `token.Register(response.Dispose)` もこの規則の下で worker の上で走る。払う物: 塞がれた thread は、その呼び出しが戻るまで戻らない（13 章の「まだ保証しないこと」に書く）。永久に戻らない契約違反の取得元を繰り返し呼んだ時に thread と資源が溜まることも保証の外とし、同じ節に書く。隔離の仕組みは作らない（W-5）。**取消を受ける最後の点は S4-3a のまま変えない（X-1）:** installer が取消を見る最後の点（最後の file の、取得元からの最後の読みが installer に戻る時）より後の取消は見ず、その取得は公開して `Acquired` で終わる。stream と取得口の `Dispose` は scope が thread pool で行い、呼び手（installer、調停の結果作り `Finish`）は **戻るか呼び手の取消までは待つ**（外部計画レビュー 2 巡目の Y-1。取消の無い経路では、塞がらない `Dispose` の例外は今までどおり結果の前に `Diagnostics` に入り、S4-3a の後片付けの test は決定的に通る。呼び手の取消の後の後片付けでは、待ちが直ちに打ち切られうるので、`Dispose` の例外が `Diagnostics` に入ることを保証しない。既存の `ContentOriginGuardTests.SourceAndStreamDisposeThrowWhileCanceling_StaysCanceled` は「結果が `Canceled` で、`Dispose` の例外が外へ出ない」に改める。3 巡目の Z-1）。待ちを取消で打ち切った時: 最後の点より前（最後より前の file の stream）なら installer が次の file の前で token を見て `Canceled`。最後の点より後（最後の file の stream、公開の後の取得口）なら公開して `Acquired` を返す。打ち切った後に届く例外は捨てる。共通の側は取得元ごとの期限を持たない（期限は取得元の実装が持つ。HTTP は D-3）。
- **D-6 stream と取得口の寿命。** 自分が開いた全ての stream の破棄（打ち切った読み・打ち切った open の後の遅れた破棄を含む）が終わってから取得口を破棄する。打ち切った読みが戻らない間は取得口を破棄しない。遅れた破棄の例外は、結果を作る前なら結果の `Diagnostics` に入り、後なら捨てる（S4-3a の規則のまま）。**置き場（A3、G-4）:** 取得元の呼び出しを thread pool で行い打ち切ること（D-5）と、この寿命（結果を返した後も続く未完了の呼び出しと資源の所有）は、新しい internal の具体型 `ContentOriginCallScope`（`Distribution/`）に置く。guard は渡した bytes の検証・証拠・進捗の数えを持ち、呼び出しを scope に頼む。2 つは独立して変わる（打ち切りと寿命の規則は digest・大きさ・進捗の意味を変えずに変えられる）。scope の寿命は guard の試行より長く、最後の遅れた呼び出しが戻って最後の資源を閉じた時に終わる。
- **D-7 cache の lock は転送の間も持つ。** installer の作りは変えない（取得口から読みながら staging に書き、全体の間 lock を持つ）。理由: (1) 取得の公開と容量の確保の削除が lock の中だけで起き、Play の入口の検証と競らない（D-8）、(2) installer・cache の code を変えない。払う物: 転送の間（取得の操作が走っている間）、Play の入口は D-8 の固定の句で候補を検証せずに拒否し、Delivery の窓の install は `Busy`。転送が止まっても無通信の期限（D-3）か取消で lock は離れる。採らなかった案: content を lock の外の download の場所へ先に取り、短い lock で手元から install する（Play を転送の間に許せるが、download の場所の片付けと容量の数え方、Play の入口の検証から登録までの間の削除を防ぐ lease が要る）。S4-3c か S4-4 が転送の間の Play を要る時に、この案を検討する。
- **D-8 digest から登録までの窓と cache lease。** 同じ Editor の取得は、Play の入口の検証から登録までの間に revision を消さない。lock は対象を決める間と調停の先の読みの間には無い（installer に入るまで取らない）ので、lock だけでは足りない（A3、G-2: 取得が先の読みの間に Play の入口が R0 を検証し、その後 installer の容量の確保が R0 を消して、Play の登録が失敗する順）。塞ぎ方: (1) Play の入口は、取得の操作が走っている間（`ContentAcquireLauncher.IsRunning`）、候補を検証せずに理由（取得が走っている。取消か終わりを待つ）つきで拒否する（`PlayEntryInterceptor.CollectFacts` の候補の段に 1 つの条件を足す。判定の規則と回復の値は変えない）。理由の文は固定の句 `Content acquisition is running` を含む（F2）。条件は、走っているかと候補の選択の関数を受けて、走っている間は選択を呼ばずに理由を返す internal の純粋な関数として `PlayEntryInterceptor` の中に置き、Unity なしで test する（lock の `Busy` に頼る誤った実装を offline で落とす。P1-2）。(2) 取得は Play の間と移行の間に始まらない（今のまま）。Play の入口の検証・ledger・`EnterPlaymode` は 1 つの同期の呼び出しの中で続く（`PlayEntryTransaction.cs:117`）ので、その間に main thread の `Start` は割り込めない。(3) 登録の後は登録の lease が削除を拒む（今のまま）。新しい lease は足さない。S4-3c はこの拒否を「合流して待つ」に置き換えてよい（§2.8）。保証は同じ Editor の中に限る。別の process（同じ cache root を使う別の Editor）との競りと、S4-4 の要求の時点の取得（S4-4b の案）が走っている間の競りは保証しない（13 章に書く。W-7）。S4-2 が開発用の Player で受け入れた、digest の取り直しから native の登録までの間の書き換えの窓は、閉じる必要の証拠が無いので閉じない（program §8「S4-2 から移送した入力」の「必要が出たら」の条件が成り立っていない）。この読みは owner が承認した（§2.9 の O-3、2026-11-29）。
- **D-9 進捗と合流は host の取得の操作に置き、進捗の値は Framework が出す。** Framework: `ContentAcquisition.AcquireAsync` に `IProgress<ContentAcquisitionProgress>` を受ける overload を足し、guard が installer へ渡した content の bytes を数えて報告する（manifest の全体の bytes は調停の先の読みで分かる）。合流: `ContentAcquireLauncher` が、走っている操作と同じ取得の入力の `Start` に、同じ操作の番号を返す（`Rejected` にしない）。取得の入力のどれかが違う `Start`（宣言・cache root に加え、走っている間に budget か取得元の設定を変えた時）は今までどおり `Rejected` で、走っている操作は古い設定のまま続く。変えた設定は次の操作から効く。取消は操作の全体に効く（今の利用者が始めた取消の意味のまま）。合流するか・拒否するか・新しく始めるかの判断は、Unity の API を呼ばない internal の純粋な関数（走っている操作の key と要求の key から決める）として launcher の中に置き、Unity なしで test する（A3、G-5）。合流した要求の数と、番号ごとの終わりを待つ口は持たない（今の利用者は番号と `LastResultJson` で読む。待つ口は使う S4-3c が足す。A3、G-7）。Framework の 2 つの `AcquireAsync` を同じ cache root に同時に呼ぶことは今までどおり安全（後の方が lock で `ArrivalFailure`）で、合流はしない。理由: 合流を使うのは S4-3c の Play の入口と hook で、どちらも同じ host の操作を通る（program の境界）。Runtime の要求の時点の合流（G25）は S4-4 が持つ。
- **D-10 取得を Editor の main thread の外で走らせる。** `ContentAcquireLauncher` が `AcquireAsync` を `Task.Run` で呼ぶ。`Start` は main thread の同期の区間で設定を 1 回だけ読み（`LoadSettings`。`Application.unityVersion` など Unity の API の読みもここに置く）、その snapshot から合流の key と `ContentAcquisitionRequest` と取得元の列を作り、worker へは値だけを渡す。`RunAsync` は設定を読み直さない。`Start` の順と例外の境界（再レビューの R-1）: (1) 走っていない時は、今のまま先に `EditorBusyReason` を見て、理由があれば設定を読まず取得も呼ばずに `Rejected` にする。(2) 設定の読み・宣言の解決・path の正規化・key と要求の作りで投げた例外は、今の `RunAndStore` と同じく今回の番号の `Failed`（理由つき）として直近の結果に置き、`Start` の外へ出さない（走っている時も同じで、合流も新しい開始もしない）。(3) 走っている操作の状態・取消・snapshot は、後の `Start` の成否に依らず変えない（P1-3。今の base は `RunAsync` の最初の `await` の前に読むので main thread だが、thread pool へ移す時に位置を固定する。S4-3d の D-3a はこの snapshot に pin の読みを足す）。結果の後の処理（選んだ base の記録、Play が使う revision の確かめ、Console）と、その後の `LastResultJson` を置くことと `IsRunning` を下ろすことは、今までどおり main thread で、この順に行う（D-8 の Play の拒否と S4-3c が `IsRunning` に依る。Y-6）。Framework の調停・guard・installer は main thread を要らない（`JsonUtility.FromJson` を background の thread から呼ぶことは Unity の scripting API の記述で許されている。この repo の EditMode では AC11 が確かめる）。`AcquireAsync` の doc に「どの thread から呼んでもよい」と書く。
- **D-11 installer と cache の移動の再試行。** `ContentStagingMove` を Runtime の `BuildContent/Distribution/` へ移し（internal のまま、namespace を変える）、installer の staging → final の公開と、`DeleteRevision` の tombstone への移動に通す。Editor の 3 つの呼び手は asmdef `OneStarMaker.Build.Content` にあり、Runtime の今の `InternalsVisibleTo` は `OneStarMaker.Editor` 向けなので、Runtime の `AssemblyInfo.cs` に `[assembly: InternalsVisibleTo("OneStarMaker.Build.Content")]` を足す（A3、G-1。Build.Content → Runtime の asmdef の参照は既にあり、asmdef の参照は足さない。public にしない）。呼び手は using だけを変える。移動をやめて final へ直接書く方式は採らない（再試行で足りない証拠が無い）。
- **D-12 Artifacts の `content fetch` の取得物を取得元として読む。** 新しい code は足さない。取得物（`transport.json` を root に持つ 1 revision の directory）を `<root>/<revision>/` に置けば、`ContentOrigins.Directory` が pin の照会（revision を指定した照会）に答える。pin は fetch に渡した期待 manifestSha256。host が pin を渡す経路は S4-3d。本書は offline test でこの読みを確かめる（AC15）。
- **D-13 容量の確保の削除は S4-3a のまま（W-1）。** installer は manifest を読んだ後、content の転送の前に lock の中で容量を確保し、budget を超える時は今回の対象でも known-good でもない install を消す（`ContentInstaller.cs:92-107`、`ContentCacheStore.cs:184-232`）。その後の network の失敗・期限・取消で取得が終わっても、消した install は戻さない（13 章「古い install を消しうる」の既存の契約。結果の `RemovedInstalls` に載る）。本書が保証するのは「半端な install を公開しない」（N1・N3）で、「既存の install が変わらない」は budget に余裕がある時だけである。理由: 本書の問いは共通の側（installer・cache）を変えずに通すことで、消された install は取得し直せる cache であり、消されたくない物は known-good で守る既存の手段がある。転送の後に容量を確保する案は、installer の予約の順（同じ空き容量の二重の予約を防ぐ）を変えるので採らない。

### 2.3 このスライスの問いと、進める最低条件

- このスライスが答える問い: S4-3a の差込口に LAN の取得元（HTTP）を足して、Local miss → LAN hit を、network の失敗と、取得元を信用しない前提の下で通せるか。そのために、取得元の呼び出しの契約・寿命・期限・進捗・取消・同時の要求の扱いを、共通の側（検証・install・cache・選択・記録）を変えずに決められるか。

#### 不変条件（起きてはいけないこと）

| ID | 守る主張 | 主張を崩しうる既存の経路と、探索した境界 |
|---|---|---|
| N1 | 期待 digest と互換の検証を通っていない bytes が、到着点（`installed/`）に現れない。LAN の取得元・network の失敗・期限・打ち切った呼び出しでも同じ | 到着点へ書くのは `ContentInstaller.InstallCore` の rename だけ（S4-3a の N1 の探索のまま）。HTTP の body が短く切れて EOF になると、installer は大きさの照合で落とす（今も公開しない）。打ち切った読みが後で戻った時に installer の buffer へ書く経路は、guard が自分の buffer で受けて写すので無い（`ContentOriginGuard.cs:264-283`）。thread pool へ移した読みでも同じ規則を保つ必要がある。未確認: Unity の Mono の `HttpClient` が途中で切れた body を例外にするか EOF にするか（D-4 で HTTP の取得口が自分で判定するので、どちらでも N1 は保たれる） |
| N2 | 1 回の取得が、最初に決めた対象の組と違う revision・digest の物を結果にしない。network の失敗・期限を、互換の不一致や整合性の失敗と読み違えて別の扱いにしない | S4-3a の止まる規則（段と guard の証拠 (i)(ii) で振り分ける）。HTTP の短い body が EOF で返ると、guard の証拠 (ii)「短い」になり、取得元が尽きた時の状態が `NotFound` でなく `IntegrityFailure` になる（読み違えの経路。D-4 で塞ぐ）。照会の 5xx・期限を `NotFound` と読むと、head の無い取得元と区別できない（`Unavailable` にする） |
| N3 | 取得の失敗・取消・期限が、半端な install、持ったままの cache の lock、結果を返した後も走る install を残さない。契約に反して thread を塞ぐ取得元、取消の callback で塞ぐ・投げる取得元でも同じ（R-2） | installer は取消を受けて staging を片付け、lock を離してから投げる（`ContentInstaller.cs:118-127`）。guard が呼び出し元の thread で取得元を呼ぶと、Task を返す前に止まる実装で調停ごと止まり、lock を持つ installer も戻らない（`ContentOriginGuard.cs:82`、`:158`、`:269`）。`OpenArtifacts` の同期の呼び出し（`:49`）と取得口の `Dispose`（`:177`）も同じ。探索した境界: guard の 5 つの呼び出しと installer の `await` の点。容量の確保（転送の前）が消した install は失敗・取消でも戻らない（D-13。既存の契約で、この不変条件の「半端な install」に当たらない）。未確認: thread pool で走る取得の途中の domain reload（reload の保留は S4-3c の D-5。S4-3c の merge までの中間版の扱いは §2.9 の O-4） |
| N4 | 取得元の種類（LAN、HTTP、期限）が、要求時解決・lifetime・起動に現れない（program §6 の I3） | `Runtime/ContentResolution/`、`Runtime/AssetManagement/`、`Runtime/SceneSystem/`、`Runtime/Bootstrap/` に Phase B の差分が無いこと。`ContentSourceKind` と `ContentAcceptanceBasis` に値を足さないこと |
| N5 | LAN を使わない利用者について、取得の結果（状態、対象の組、試行、選んだ base の記録、Play が使う revision）と、取得の操作が走っていない時の Play の入口の判定が変わらない（program §6 の I8・I10）。取得元の種類に依らず意図して変える物は次だけ（X-5）: 走っている取得と同じ要求の合流（D-9。今は `Rejected`）、取得の走っている間の Play の入口の拒否（D-8。今は lock の間だけ「cache を読めない」）、進捗の表示、取得が main thread の外で走ること（D-10）、一時的な移動の失敗の再試行（D-11）、取消の後の後片付けで `Dispose` の例外が `Diagnostics` に入ることを保証しなくなること（D-5、Z-1。既存の test 1 件を改める）、走っている間に budget か取得元の設定を変えた `Start` が `Rejected` になること（D-9。今は走っている間の `Start` が全て `Rejected` なので結果は同じ） | `lanBaseUrl` の無い設定の取得元の列、Delivery の窓・検証 Play・Player の起動が通る installer・cache の code（移動の再試行だけが変わる）。`HttpContentArtifactSource` の期限の変更は、今の HTTP の利用者（offline test だけ。製品の呼び手は無い）にも効く |
| N6 | 同じ Editor の同時の要求で、同じ対象の組の install が 2 回公開されない。合流した要求が別の取得の入力の結果を受け取らない。同じ Editor の取得が、Play の入口が検証した revision を登録の前に消さない | `ContentAcquireLauncher.Start` の判定（今は 2 つ目を `Rejected`）。合流の key を宣言だけにすると、cache root を変えた後の要求が前の cache の結果を受け取る。key に budget と取得元の設定が無いと、`lanBaseUrl` や手元の root を変えた後の要求が古い取得元の列の結果を受け取る。key を作る設定と要求を作る設定を別々に読むと、2 つが食い違う（P1-3）。取得の容量の確保の削除（`ContentCacheStore.cs:209-227`）は lock の中だが、lock は installer に入るまで取らない（`ContentAcquisition.cs:153` の先の読みは `ContentInstaller.cs:43` より前）。Play の入口の候補の検証の read lease は検証の間だけ（`InstalledRevisionVerifier.cs:48`）。取得の先の読みの間に Play の入口が R0 を検証し、その後 installer が R0 を消すと、Play の登録が失敗する（A3、G-2。D-8 の (1) で塞ぐ）。未確認: 同じ cache root を使う別の process（D-8） |
| N7 | 共通の側が取得元の型・id で分岐しない。差込口が `UnityEditor` と資格情報を要らない | HTTP の取得元のために、guard や調停に「HTTP なら」の分岐を入れると崩れる。期限は取得元の実装の中だけに置く |

#### 成立条件（起きなければならないこと）

| ID | 条件 |
|---|---|
| S1 | 手元の取得元に対象が無く（head なし）、LAN の取得元にある時、取得の操作が LAN から取得・検証・install し、結果と選んだ base の記録に、対象を決めた取得元と bytes を得た取得元（どちらも LAN）・digest の出所（申告）が残り、Play（経路 Built）がその revision を base にする（program §9 の G09） |
| S2 | LAN の取得元の network の失敗（接続できない、応答の期限、無通信の期限、途中で切れる、404、2xx 以外、redirect）は、取得元ごとの理由を残して次の取得元へ進み（同じ対象の組だけを探す）、取得元が尽きれば `NotFound` で終わる（整合性の失敗が無い時） |
| S3 | 遅い転送の間の取消は、取得元が応じなくても、取消から有限の時間（offline は呼び手の待ちが取得元の解放を待たないこと、実 Editor は 5 秒以内）で `Canceled` を返し、その時には cache の lock が離れ、staging が残らない |
| S4 | 取得の間、進捗（取得元の id、渡した bytes、全体の bytes）が報告され、窓と `eval` から読める。`Acquired` の最後の報告は渡した bytes が全体の bytes に等しい |
| S5 | 走っている取得と同じ取得の入力の 2 つ目の要求は合流し、取得元への取得は 1 回だけ行われる |
| S6 | 取得元の 5 つの呼び出しのどれか、または取得元が token に登録した取消の callback（R-2）が、呼び出し元の thread を塞いでも、呼び手の取消で取得が終わる（取消を受ける最後の点より前なら `Canceled`、後なら公開して `Acquired`。D-5）。塞がった `Dispose` の待ちも取消で打ち切る。打ち切った呼び出しが後で戻ると、遅れた stream は破棄され、取得口は全ての stream の後に破棄される |
| S7 | 取得の操作の調停・install は Editor の main thread の外で走る |
| S8 | installer の公開と cache の削除の移動は、一時的な失敗（access denied、共有違反、lock 違反）を `ContentStagingMove` と同じ規則で移し直す |
| S9 | 調停の test の表（S4-3a の S6）が、HTTP の取得元でも他の 3 種類と同じ結果になる |

#### network の失敗の振り分け（N2 と S2 の境目。S4-3a の止まる規則に足す）

| 起きたこと（HTTP の取得元） | 段 1（head の照会） | 段 3（revision の照会） | 段 3（`transport.json`・content の取得） |
|---|---|---|---|
| 接続できない・応答の期限・無通信の期限・2xx と 404 以外・redirect・`Content-Length` の無い 200・`Content-Length` より短い body | `Unavailable` → 次の取得元 | `Unavailable` → 次の取得元 | 証拠 (i)（`Unreachable`）→ 次の取得元 |
| 404 | `NotFound`（head なし）→ 次の取得元 | `NotFound` → 次の取得元 | 証拠 (i)（`Unreachable`）→ 次の取得元 |
| 最後まで届いた bytes が対象・manifest と違う | 該当なし | 該当なし | 証拠 (ii)（`Integrity`）→ 次の取得元 |
| 呼び手の取消 | `Canceled` | `Canceled` | `Canceled` |

合格例: 手元の取得元は head なし、LAN の取得元が `transport.json` の途中で接続を切る。結果は `NotFound` で、試行に手元の `NotFound` と LAN の `Unreachable`（理由に切断）が残り、`installed/` は変わらない。不合格例: 同じ条件で結果が `IntegrityFailure`（切断を「短い」と読んだ）。不合格例: LAN の head の照会が 503 で、試行が `NotFound`（head なしと区別できない）。不合格例: LAN の R1 が切れたので、手元の古い R0 を取得する。

### 2.4 受け入れ条件

検証の場所: 「offline」は Unity の EditMode test（batch。窓の Editor なし）、「E」は §5 の実 Editor の検証（E 系列）、「機械」は git と audit。

| ID | 条件（合格例・不合格例） | 検証する条件 | 検証 |
|---|---|---|---|
| AC1 | 手元の取得元の root を空の directory、LAN の取得元を P1 の publish を配る模擬の server にして取得すると、状態 `Acquired`、`targetOrigin` と `bytesOrigin` が `samplegame-lan`、`digestAuthority` が `Declared`、revision と digest が P1 の `last-result.json` の値と同じ。試行は「段 1 手元 `NotFound`、段 1 LAN `Target`、段 3 手元 `NotFound`、段 3 LAN `Installed`」の順。選んだ base の記録が同じ組を持つ。続けて Play（経路 Built）に入ると、`Title` の load の記録が同じ revision と digest、`ContentDirectory`、`VerifiedDigest` | S1、N7 | E（L1） |
| AC2 | 進捗: (a) offline で、`Acquired` の取得の報告は取得元ごとに渡した bytes が減らず、最後の報告が全体の bytes（manifest の `files` の大きさの和）に等しい。先の取得元の途中で次の取得元へ進んだ時は、次の取得元の報告が 0 から始まる。`AlreadyInstalled` では content の bytes の報告が無い。(b) E で、server が content の file の途中で止まっている間に読んだ `ContentAcquireLauncher.ProgressJson`（欄は `operation`・`originId`・`deliveredBytes`・`totalBytes`。新しい操作の始めに `operation` をその番号にし、bytes を 0 に戻す。F4）が、その操作の番号（`operation`）・`samplegame-lan`・0 より大きく全体より小さい渡した bytes・P1 の manifest から判定の担当が数えた全体の bytes を持つ | S4 | offline、E（L1） |
| AC3 | network の失敗の表（§2.3）の各行を、loopback の server で起こす: 接続できない（閉じた port）、応答の期限、無通信の期限、head の 404、revision の照会の 404、content の 404、503、302、`Content-Length` の無い 200（chunked と接続の終わりで終える応答）、`Content-Length` より短い body、応答の head の前の切断。期限の 2 行は internal の constructor で短い期限 T を渡し、server を止めたまま失敗し、試行の reason が D-4 の期限の句（行ごとに違う句）を含む。下限は、応答の期限は test が測った request の開始から、無通信の期限は header と最初の bytes を即座に送って止まる fixture で guard が同期に呼ぶ `IProgress` の test の実装で渡した bytes が初めて 0 より大きくなった時刻から、失敗までが T 以上（Z-4）（期限の値の下限は offline だけで確かめる。X-4、Y-4、Y-5）。各行で（budget は事前の revision と対象の和より大きい）、試行の段と結果の名前が表のとおり、`installed/` が事前と同じ（事前に入れておいた別の revision の receipt と、file の集合・大きさ・SHA-256 が一致する）、staging が残らず、直後の `Inspect` が通る。同じ bytes を持つ 2 つ目の取得元を後ろに置いた時は、そこから `Acquired`（同じ対象の組）。照会（head と revision の `transport.json`）の取得口が照会ごとに閉じること（D-4、G-3）は、各照会の後に loopback の server が接続の終わりを観測することで見る（F8）。server は応答の後に自分から接続を閉じない（keep-alive の応答）ので、観測する終わりは client の側からの物に限る。server が先に閉じた接続は証拠に数えない（R-5）。加えて 1 case（D-13、W-1。凍結前レビューの P2）: budget を、対象だけなら収まり、事前の revision R0 と対象の和では収まらない値にする。R0 は known-good でも lease の対象でもない唯一の削除の候補にする。content の file の途中で切ると、結果は `NotFound` で、loopback の server の記録に content の GET が届いて切った記録があり、R0 が `installed/` から消え、結果の `RemovedInstalls` が R0 だけを持ち、`installed/` に対象の revision の directory が無く、staging が残らず、直後の `Inspect` が通る（容量の確保 → 削除 → 切断の順を通った証拠。R0 が消えない結果は fixture の不成立で不合格。一般の契約は「消えうる」のまま）。**正常の行（P1-1）:** fake の時計（D-3）と短い期限 T で、(a) 応答の head を時計が 0.9T 進んだ所で返し、(b) 同じ content の file の body を 4 つ以上の chunk に分け、各 chunk の前に時計を 0.9T 進め（client が前の chunk を受けて次の読みの期限を張ったことを fake の時計の signal で知ってから進める）、(c) その request の時計の累計が 3T を超え、(d) 最後まで送ると `Acquired` で digest が一致する。時計の進め方と chunk の受け取りの順は記録した signal で示す。不合格例: request の全体か最初の読みからの期限で、累計が T を超えた所で `Unreachable` になる。test の側の打ち切り（watchdog）は残してよいが、製品に合計の期限は足さない。fake の時計を通らない期限が残らないこと（今の `CancelAfter(60 秒)` を消す。`HttpClient.Timeout` は応答の head までしか効かないので期限に使わず無限にし、応答の期限も時計の口で測る）は、Phase B が §6 に code の箇所で書き、判定 C が code で確かめる（R-3）。不合格例: 短い body の行が `Integrity` になる。不合格例: 503 の head が `NotFound` になる。不合格例: budget の小さい case で対象の revision が `installed/` に現れる | S2、N1、N2、N3、D-3 | offline |
| AC4 | 実 Editor で LAN の server が (a) content の file の途中で接続を切る、(b) `transport.json` の応答の head を返さない、(c) content の file の body の途中で止まる。どれも結果は `NotFound`、LAN の試行は `Unreachable`（(b)(c) の理由は期限）、`installed/` の一覧（revision の directory と receipt の digest）が case の前と同じで、cache の `staging/` が空。時間は fault の時点から上限だけを見る（取得の全体の時間に上限を置かず、server の止まり始めを client の期限の起点と同一視しない。期限の値の下限は AC3 の offline で見る。X-4）: (a) server の記録の切断の時刻から結果の `finishedUtc` まで 30 秒以下。(b)(c) LAN の試行の reason が D-4 の期限の句（(b) は応答の期限、(c) は無通信の期限の句）を含み、server の記録の止まり始めの時刻から `finishedUtc` まで 30 秒 + 15 秒以下（不合格例: 止まり始めから 60 秒で終わる。不合格例: 理由が期限でない）。各 case（(a)、(b)、(c) のそれぞれ）の後に、同じ cache root で fault を外して取得し直すと `Acquired`（`AlreadyInstalled` は network を通らないので不合格。凍結前レビューの P2。A3、V-1・V-6） | S2、S3、N1、N3 | E（L2、L3） |
| AC5 | 実 Editor で server が content の file の途中で止まっている間に、(a) `ContentCacheStore.Inspect()` が `Busy` で失敗する（転送の間 lock を持つ。D-7）、(b) 同じ間に Play（経路 Built）に入ろうとすると、入口の record が `Blocked` で、理由が D-8 の固定の句 `Content acquisition is running` を含み、`Content cache lock is unavailable` を含まない（候補を検証しない。D-8。F2）。(c) は (b) と別の取得の試行で行う（(b) の観測の静かな待ちの間に無通信の期限が切れうるため。X-3）: 1 つ目の試行の終わり（`LastResultJson` の `operation` が 1 つ目の番号で `finishedUtc` を持ち、`IsRunning` が false。Z-2）を待ってから新しく `Start()` し、返った番号が 1 つ目と違うことを確かめ（合流でない。Y-3）、止まりの進捗（`ProgressJson` の `operation` が 2 つ目の番号で `deliveredBytes` が 0 より大きい。F4）を確かめた直後に Cancel を送ると、送った時刻から 5 秒以内に 2 つ目の番号の結果が `Canceled` になり、その後の `Inspect()` が通り、`staging/` が空で、`installed/` の一覧が case の前と同じ。server の記録で、2 つ目の試行の content の `stall-start` が Cancel を送った時刻より前にある（止まった body の読みを取り消した証拠。F4）。(b) の Play を送る `eval` は、送った時点の `IsRunning` を同じ応答で返す（真でなければ未観測で、合格に数えない）。(d) lock の前の窓（G-2 の順。P1-2）: 同じ cache root に P1 の revision R0 を正常に取得し（`playRevision` が R0 で、Play の候補になることを確かめる）、次に head の応答の前で止まる program で新しく `Start()` する。1 つの `eval` で `IsRunning`（真）と `Inspect()`（通る。lock が無い）を読み、同じ `eval` で Play を送る。入口の record は `Blocked` で、理由が D-8 の固定の句を含み `Content cache lock is unavailable` を含まない、`isPlaying` は false、server の記録に head の `stall-start` がある（この試行は期限で終わってよい）。(e) offline: D-8 の純粋な関数が、走っている時は選択の関数を呼ばずに理由を返し、走っていない時は選択の結果をそのまま返す。不合格例: server の止まりを解くまで `Canceled` にならない。不合格例: (b) か (d) で Play に入る。不合格例: (d) の理由が「cache を読めない」 | S3、N3、N6 | offline（(e)）、E（L4） |
| AC6 | 最後の点より後（X-1、Y-1、Y-2）: (i) 最後の file の stream の `Dispose`、(ii) 公開の後の取得口の `Dispose` を塞ぐ fake（1 case ずつ）で、塞いだまま token を取り消すと、`AcquireAsync` は塞ぎを解く前に `Acquired` を返し、`installed/` に対象が残る。返った時点で `Inspect()` が通り、塞ぎを解いて遅れた呼び出しの終わりを signal で知った後も返った結果の欄は変わらず、(i) では取得口の `Dispose` が最後の stream の破棄の後にだけ呼ばれる（Z-3）。取消の無い経路で塞がない `Dispose` の例外は結果の `Diagnostics` に入る（S4-3a の取消の無い経路の後片付けの test が変更なしで通る。取消の時の 1 件は D-5 のとおり改める）。最後の点より前: 取得元の呼び出しのどれか 1 つ（`FindAsync`、`OpenArtifacts`、`OpenReadAsync`、EOF を返す読みを含む全ての `ReadAsync`（EOF の読みを塞いだ case を含む）、最後より前の file の stream の `Dispose`）が、呼ばれた thread を signal で塞ぐ fake の取得元（呼び出しごとに 1 case）で、塞いだまま呼び手の token を取り消すと、`AcquireAsync` が塞ぎを解く前に `Canceled` を返し、その時点で `Inspect()` が通る（lock が離れている）。合格の判定は「塞ぎの signal を解いていないこと」を確かめてから結果を見る（時間で待たない）。続けて塞ぎを解き、fake が遅れた呼び出しの終わりを signal で知らせた後に、もう一度 `Inspect()`・staging・`installed/`（事前と同じ）と、先に返った結果の欄（状態、試行、`Diagnostics`）が変わっていないことを見る（結果を返した後に install が続かない。A3、V-2）。(i)(ii) と最後の点より前の `Dispose` の case は、thread pool からの呼び出しに加えて、Unity の同期 context のある EditMode の main thread から `AcquireAsync` を呼び、塞ぐ fake の thread から token を取り消す形でも走らせる（D-10 の「どの thread から呼んでもよい」の確かめ。満たせなければ D-10 の doc を狭める判断を Phase A へ戻す。F7）。不合格例: 塞ぎを解いた後にだけ結果が返る。不合格例: 塞ぎを解いた後に `installed/` に対象が現れる。取消の callback（R-2）: 読みの途中で、渡された token に登録した callback を signal で塞ぐ fake（もう 1 case は callback が投げる）で、main thread から取消を呼ぶと、取消の呼び出しが戻り、callback の塞ぎを解く前に `Canceled` が返って `Inspect()` が通る。塞ぎを解いた後も返った結果の欄は変わらない。投げる case では取消の呼び出しが例外を受けない。不合格例: main thread から呼ぶと取消で戻らない。不合格例: callback の塞ぎを解くまで取消の呼び出しが戻らない | S6、N3 | offline |
| AC7 | 寿命: 同じ試行で 2 つの stream を扱い、1 つは読みを塞ぎ、もう 1 つは `OpenReadAsync` を塞いだまま打ち切る。(a) 取得口の `Dispose` は、塞いだ読みが戻ってその stream が破棄され、かつ塞いだ open が後で返した stream が破棄された後にだけ呼ばれる（記録した呼び出しの順で見る。2 つの塞ぎを解く順を入れ替えた 2 case）。(b) どちらかの塞ぎが解けない間は取得口の `Dispose` が呼ばれない。不合格例: 1 つ目の stream の破棄だけで取得口が破棄される（A3、V-3） | S6、N3 | offline |
| AC8 | 取得元を信用しない: (a) LAN の content の file の 1 byte を変えた fixture は `IntegrityFailure`（試行 `Integrity`）で install しない、(b) head が `transport.json` と違う digest を申告すると `IntegrityFailure`、(c) 手元の取得元の bytes が壊れていて LAN に正しい bytes がある時は、LAN から `Acquired`（手元の試行は `Integrity`）。(a)(c) は offline と E の両方、(b) は offline | N1、N2、S2 | offline、E（L5） |
| AC9 | 調停の test の表の `[Values] OriginKind` に HTTP の取得元（loopback の server が fixture の directory を配る）を足し、表の全ての test が他の種類と同じ結果になる | S9、N7 | offline |
| AC10 | 合流: (a) 走っている間の同じ取得の入力の `Start` は同じ操作の番号を返し、取得の口（ports の `Acquire`）の呼び出しは 1 回、直近の結果の `operation` がその番号。(b) 取得の入力のどれか（宣言、cache root、budget、手元の root、`lanBaseUrl`）が違う `Start` は `Rejected`（新しい番号と理由が直近の結果に残り、走っている操作は続く）。(c) 取消の後、その番号の直近の結果が `Canceled`。(d) 判断の純粋な関数を、走っていない・同じ key・宣言だけ違う・cache root だけ違う（大小文字と末尾の区切りだけの違いは同じ）・budget だけ違う・手元の root だけ違う・`lanBaseUrl` だけ違うの表で Unity なしに test する（A3、G-5）。(f) 設定の snapshot（P1-3）: 1 回の `Start` で設定の読みの口は 1 回だけ main thread で呼ばれ、`Start` の後に読みの口の返す値を変えても、取得の口が受け取った要求と取得元の列と cache root は `Start` の時の値である。(g) 例外の境界（R-1）: 設定の読みの口が投げる fake で、走っていない時と走っている時のそれぞれ、`Start` は例外を出さず、返した番号の `Failed` の結果（理由つき）が直近の結果に置かれ、取得の口は呼ばれない。走っている時は、走っている操作がそのまま続き、自分の番号の結果で終わる。(e) E で、合流した 2 つの `Start` の後の server の request の記録で、各 content の path の GET が 1 回 | S5、N6 | offline、E（L6） |
| AC11 | main thread の外: (a) offline で、launcher の製品の経路（固定の `Task.Run`。注入した `Acquire` は記録するだけで thread を切り替えない。F1）を通して、取得の口が呼ばれた時点で、managed thread が main thread と違い、かつ `SynchronizationContext.Current` が null（調停・installer・cache の続きが main thread へ戻る経路が無いことの根拠。製品に thread の記録の口は足さない）。設定の読み（`Start` の区間）、選んだ base の記録の保存、Play の revision の確かめ、直近の結果を置くことと `IsRunning` を下ろすことは main thread で、この順に呼ばれる（Y-6、P1-3）。(b) offline で、同期 context の無い thread pool の上で本物の `AcquireAsync`（installer・cache・公開を含む）を走らせて `Acquired` になる（`JsonUtility` を含む）。(c) E の L1 で、server が止まっている間に送った読む `eval` が答える（補助の観測で、(a)(b) の代わりにしない） | S7 | offline、E（L1） |
| AC12 | 移動の再試行: installer の公開と `DeleteRevision` の移動に注入した移動が、一時的な失敗を k 回返した後に成功すると、install・削除が成功する。恒久の失敗と、final が既にある時は移し直さない。Editor の 3 つの呼び手の既存の test は namespace の変更の後も通る | S8、N5 | offline |
| AC13 | Phase B の commit の差分に `Runtime/ContentResolution/`・`Runtime/AssetManagement/`・`Runtime/SceneSystem/`・`Runtime/Bootstrap/` の file が無く、`ContentSourceKind` と `ContentAcceptanceBasis` の値が変わらない | N4 | 機械 |
| AC14 | LAN を使わない利用者: `lanBaseUrl` の無い設定は、取得元の列が S4-3a と同じ 1 件（同じ id と信頼）で、S4-3a の launcher の test（結果の欄、選んだ base の記録、Play が使う revision）が、2 つ目の `Start` の 1 件（合流へ改める）の他はそのまま通る。取得が走っていない時の Play の入口の test は変更なしで通る（X-5）。Editor が忙しい（`EditorBusyReason` がある）時の `Start` は、設定の読みの口も取得の口も呼ばずに `Rejected` になる（R-1。今の `EditorBusy_IsRejectedWithoutTouchingTheCache` に、2 つの口が呼ばれないことを足す）。`lanBaseUrl` が絶対の http(s) の URL でない時は、LAN の取得元を足さず、理由を結果の Warning に出し、手元の取得元で取得する。不合格例: 壊れた URL で取得が `Failed` になる | N5 | offline |
| AC15 | Artifacts の `content fetch` の取得物を `<root>/<revision>/` に置いた directory（head なし）を `ContentOrigins.Directory` の取得元にし、pin を渡すと `Acquired`（出所 `Pinned`）。pin が無いと `NotFound` | 問い（D-12） | offline |
| AC16 | 基盤: `Start-ScenarioHelper -ReadyFile` は、補助の process がその file を書くと内容を返す。書く前に process が終わると基盤の失敗として record に残り、process の終了は確かめられる。期限を過ぎると失敗として残り、process は case の終わりに今までどおり確かめられる。driver の走査の列に `tools/s43b-lan-origin.ps1` が入り、`-DryRun` の case の順が §5 の表のとおり。模擬の server の fault の規則（止まる、切る、状態 code、bytes を変える、止まりを解く）と、200 の応答が止まる・切る program でも全体の大きさの `Content-Length` を持つこと（D-2。Y-7）を Unity なしの test で示す | §5 の検証経路の成立 | offline（pwsh） |
| AC17 | 最終の全 EditMode 回帰で、XML の failed 0 と root result `Passed`。既知の受容: (1) content build の staging の `Directory.Move` の access denied（`<failure><message>` に `Directory.Move`・`Access to the path`・`is denied`。落ちる test は run ごとに変わる）、(2) `-nographics` の VFX の Inconclusive で `step.json` が `failed`、(3) XML の完成の後の Unity の終了 stall（`tools/Harness/README.md` の停止規則）。判定に使うのは 1 回の全回帰の XML（XML の完成を判定の入力にし、終了 stall は結果に数えない）。その XML の failed が全て (1) の形だけの時は、同じ head で全回帰をもう 1 回走らせ、その XML が failed 0 と `Passed` なら合格とし、2 回の XML を別の記録として残す。(1) 以外の failed が 1 件でもあれば不合格（A3、V-8） | N5 | 全回帰 |
| AC18 | Phase B の commit が変える file は §3 の責務マップの file だけ。ほかに許すのは、§3 の `.cs` の `.meta`（新しい file の `.meta` と、移す `ContentStagingMove.cs.meta`）、本書、`tools/s43b-lan-server.Tests.ps1`（§3 の server の行のテスト境界の file）だけ（F6） | 範囲 | 機械 |

### 2.5 スライス分割の判断（A1 の終わり）

- 契機 1（独立した変更理由の混在）: 行の項目は 3 つの変更理由に分かれる。(A) 取得元と network の失敗（HTTP の取得元、期限、取得元の呼び出しの契約、寿命）、(B) 取得の走り方（進捗、取消、lock の扱い、合流、窓、main thread の外、移動の再試行）、(C) 互換の方針（受け入れ版の literal、protocol の版、CI の Player の改行）。**A と B は分けない。** B の lock と取消の決定は遅い network の転送が理由で、検証は同じ遅い模擬の server を使い、S4-3c は A の失敗と B の進捗・合流を一緒に使う。B のうち移動の再試行（D-11）は独立した理由（file の監視）だが、未知を持たず offline test で閉じ、分けると Phase A〜D の費用が勝つ。Phase B は別の commit に分ける。**C は分ける**（S4-3b-3）。LAN にも network にも依らず、触る file（`ContentManifestValidation.cs`、`PlayerCompatibility.cs`、`.gitattributes`）も違う。
- 契機 2（別の問いの判定に使う受け入れ条件）: 「別の PC で build した base に手元の上書きを重ねた時の答え（Editor）」は program の行の gate にあるが、本書の問い（LAN の取得元を足して network の失敗と信用しない前提で通せるか）ではなく、別の機械が作った base の互換の測定で、別の PC が要る。**分ける**（S4-3b-2。開始条件は別の PC の用意）。実の 2 台の間の LAN も同じ行に置く。gate の項目を後続へ送るので owner の裁定を待つ（§2.9 の O-1）。
- 契機 3（高リスクの初回実機で独立して失敗しうる未知）: 実機の未知は、Unity の Mono の HTTP の振る舞い（期限、切断、取消）、thread pool で走る取得、補助の process の実の使い方の 3 つ。前の 2 つは offline test が Unity の Mono の上で先に確かめ（AC3、AC6、AC11）、E 系列は同じ経路を実 Editor で 1 回ずつ通すだけである。補助の process は基盤の拡張点の実の使い方で、失敗しても製品の判定と切り分けられる（AC16）。分けない。

### 2.6 ここでは答えない問いと所有する後続

program §8 の「S4-3a から移送した入力」の S4-3b の項目、DC-2 の項目、S5-0・S4-2・Unity の更新から来た項目の行き先。中身は元の箇所を正とする。

| 入力 | 行き先 |
|---|---|
| G09、G13 と、§2.2 の D-1〜D-13 が扱う項目（DC-2 の 2 項目、S5-0 の移動の再試行、`content fetch` の取得物の読み方を含む。pin を渡す host の経路は S4-3d） | **S4-3b（本書）** |
| 別の PC で build した base と手元の上書き（Editor）、上書きに依存として入った同じ id の物の読み先の別の機械での確認、実の 2 台の間の LAN、OSM が HTTP の server を配るか | **S4-3b-2**（新しい行。開始条件は別の PC の用意。owner の裁定待ち O-1） |
| 受け入れ版 `SupportedUnityVersion` の literal（literal か実行中の engine の版か、patch 版の違いを拒むか、拒んだ時に作り直しを案内するか）、transport の protocol の版を採否に含めるか、CI で build した Player の入力の指紋の改行の正規化 | **S4-3b-3**（新しい行。この PC で成り立つ。owner の裁定待ち O-2） |
| Play を押した時に取得が走っている時の扱い（合流して待つか）、転送の間に Play を許すこと（D-7 の採らなかった案）、取得の途中の domain reload（thread pool で走る取得を含む） | S4-3c（§2.8） |
| pin を渡す経路（`content fetch` の取得物の pin を含む）、取得元が持つ revision の一覧 | S4-3d |
| Runtime の要求の時点の install の合流・取消・進捗・期限（G25） | S4-4（本書の進捗の型と guard を使える） |
| 取得の段ごとの所要（G19）、Built の Play の繰り返しの再検証 | 取得元ができた後の調査記録（行は無い。S4-3a の決定のまま） |
| 同期に塞ぐ取得元の呼び出しが thread を返さない時の thread の回収（繰り返し呼んだ時の蓄積を含む。W-5）、同じ cache root を使う別の process との競り | 所有なし（Phase D で program §10 の U11 に足す） |
| 共有 folder（UNC）を LAN の取得元にすること | 所有なし（要る人が出た時に owner が行を置く。D-1） |

### 2.7 判定定義と停止規則

- GO: §2.3 の不変条件 N1〜N7 を破る観測が無く、成立条件 S1〜S9 が AC1〜AC18 のとおり観測され、全 EditMode 回帰が AC17 を満たす。
- NO-GO: どれかの AC の失敗、不変条件を破る観測、判定必須の証拠の欠け。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。本書はスパイクではなく、CONDITIONAL ACCEPT を使わない。

### 2.8 他の行との境界と前提

**前提にする他の行の契約:**

- S4-3a の差込口・調停・止まる規則・選んだ base の記録（13 章・18 章）。本書は止まる規則の表を変えず、network の失敗の振り分け（§2.3）を足す。
- 実機の検証の基盤（S4-V）。本書は `Start-ScenarioHelper` に ready の待ちを足す（§3）。

**本書の後の行が使う契約（本書が決める）:**

- **S4-3c（取得のきっかけ）:** (1) `ContentAcquireLauncher.Start` の合流: 同じ取得の入力の要求は走っている操作の番号を返す。番号ごとの終わりを待つ口は本書が持たず、S4-3c が要る形で足す（取消は操作の全体に効くので、待つのをやめる側は取消を呼ばずに待ちを捨てる）。(2) **Play を押した時に取得が走っている:** 本書の Play の入口は、取得の操作が走っている間、候補を検証せずに理由つきで拒否する（D-8。転送の間は lock でも `Busy`）。S4-3c はこの拒否を「合流して取得の終わりを待ってから候補を検証する」に置き換えてよいが、検証から登録までの間に取得の install が入らない順（D-8 の (1)(2)）を保つ。取得は Play の間と移行の間に始まらない（今のまま）ので、S4-3c の Play の時の取得は Play を取り消した後の idle の間に始める。(3) 進捗は `ProgressJson`（`eval`）と internal の最新の値で読める。(4) 取得は thread pool で走る。取得の途中の compile（domain reload）の扱いは S4-3c が決める（S4-3c の D-5 が取得の間 reload を保留する案。main thread の外の task が domain の破棄で止められる時の staging と lock の file の handle は未測定）。本書の merge から S4-3c の merge までの中間版の扱いは §2.9 の O-4。S4-3c の保留の解放は main thread で行う必要があるので、本書の `RunAndStore` の終わり（結果を置き、`IsRunning` を下ろす所）は main thread で動く（D-10。S4-3c の §2.8 の求め）。S4-3c の保留が 6000.6.9f1 の compile に効くかの初回の確かめは S4-3c の E-C6 で、本書はその結果を前提にしない。(5) 取得の操作の入口は「取得元の種類に依らない」: S4-3c は `ContentOriginSettings` の列をそのまま使い、LAN の有無で分岐しない。
- **合流の判断の置き場（W-6）:** 合流するか・拒否するか・新しく始めるかの判断は、launcher の 1 つの純粋な関数（D-9）だけが持つ。S4-3c の入口の合流と S4-3d の pin の比較（S4-3d の D-3a。pin の読みの結果が違えば合流せず、始まる前に `Rejected`）は、この関数に引数を足して使い、別の比較を並べない。3 つの行を合わせた合流と開始前の拒否の統合の検証は、後に merge する行の Phase B（S4-3d の AC9・AC10）が持ち、本書は自分の判断の表（AC10 (d)）だけを確かめる。
- **S4-3d（base の選び方）:** pin は `ContentAcquisitionRequest.Pin` のまま。設定を `Start` の main thread で 1 回読み、その snapshot から合流の key と要求を作る位置は本書が決める（D-10、P1-3）。S4-3d の D-3a はこの snapshot と合流の key に pin の読みの結果を足す。HTTP の取得元は revision を指定した照会に `<revision>/transport.json` で答える（pin の取得に使える）。`content fetch` の取得物の読み方は D-12。
- **S4-4（要求の時点の install）:** `ContentAcquisitionProgress` と guard の受け止め（取得元の呼び出しを thread pool で行う）は Runtime の型で、要求の時点の取得にも使える。合流は Editor の host の操作にしか無い。

**Phase B が変える file・member（共有の file は member で書く）:**

- `ContentAcquireLauncher.cs`（S4-3c と共有）: `ContentAcquirePorts`（main thread の判定の注入。注入するのはこれと今の `Acquire` などの口だけで、thread pool への切り替え（`Task.Run`）は注入せず launcher の固定の code に置く。F1）、`Start(ContentAcquirePorts)`（設定の snapshot と合流）、`RunAndStore`、`RunAsync`（渡された snapshot での取得の呼び出しと進捗の受け取り。設定を読み直さない）、新しい `ProgressJson`・進捗の最新の値・合流の判断の純粋な関数。`Describe` は進捗の行を足すだけ。`Start()`（public、引数なし）・`Cancel()`・`LastResultJson`・`LastOperation`・`IsRunning` の契約は変えない。S4-3c が変える「始め方」（窓と Play の入口と hook からの呼び出し）には触れない。
- 取得元の型（S4-3d と共有しうる）: `IContentOrigin` の doc（契約の文）、`ContentOrigins` に `Http` を足す。`ContentOriginQuery`・`ContentOriginEntry`・`ContentOriginAnswer` は変えない。
- `ContentOriginSettings.cs`: `Settings` に `lanBaseUrl`、`Origins(root)` を `Origins(root, lanBaseUrl)` に、URL の読みの関数を足す。
- `PlayEntryWindow.cs`: 取得の欄の進捗の 1 行だけ。
- `PlayEntryInterceptor.cs`（S4-3c と共有）: `CollectFacts` の候補の段（`validateCandidate` の分岐）に、取得の操作が走っている時は候補を選ばずに `CandidateFailure` を理由にする条件だけを足し、その条件を internal の純粋な関数に置く（D-8、P1-2）。
- `PlayEntryCandidates.cs`・`PlayEntryDecision.cs`・`PlayEntryTransaction.cs`・`ContentBaseSelection.cs` は変えない。

**Phase B の順:** program の既定（S4-3b → S4-3c → S4-3d の直列）に従う。S4-3b-3 は触る file が重ならないので、owner が並行にしてよい。program の文書（`PLAY_CONTENT_RESOLUTION_PROGRAM.md`）は S4-3c・S4-3d の PR も書き換えるので、merge と rebase の時に他の PR が足した行と移送の項目を落とさない（W-7）。

### 2.9 owner の裁定の項目と、決定済みの項目

**owner の裁定の項目（2026-11-29 に O-0〜O-4 を全て推奨案のとおり承認。凍結はまだしない）:**

| ID | 何を決めるか | 推奨案 | 理由 | 認めない時にどうなるか |
|---|---|---|---|---|
| O-0 | §1 の目的と利用者の文言（この行で新しく書いた。A2・外部計画レビューで変えていない） | §1 の文言のまま承認する | 目的レビュー（A2）は初稿に無い保証も要らない物も挙げなかった。program の行の問いと、S4-3a が S4-3b へ移した利用者（遊ぶだけの人）をそのまま写している | 文言を owner が直し、目的レビューを未関与の担当で 1 回やり直してから凍結する |
| O-1 | program の行の gate の「別の PC で build した base に手元の上書きを重ねた時の答え（Editor）」と実の 2 台の間の LAN を、後続へ送るか | 新しい行 S4-3b-2（開始条件は別の PC の用意）へ送る。OSM が server を配るかもその行で決める | 別の PC は当面用意できない（owner、2026-11-28）。本書の問いは loopback の模擬の server で答えられ、別の機械が要るのはこの 2 つだけ | 本書が別の PC の用意まで凍結・Phase B に進めず、S4-3c・S4-3d の直列も止まる |
| O-2 | S4-3a の振り分けで本書に来た互換の方針（受け入れ版の literal、protocol の版）と CI の Player の改行を、別の行へ移すか | 新しい行 S4-3b-3（この PC で成り立つ）へ移す | LAN・network に依らない独立した変更理由で、触る file（`ContentManifestValidation.cs`、`PlayerCompatibility.cs`、`.gitattributes`）も重ならない | 本書に戻して受け入れ条件と責務マップを足し、Phase A をやり直す（範囲が広がり high のまま 2 つの変更理由を抱える） |
| O-3 | gate の「cache lease」を、新しい lease を足さずに満たすと読むか | 取得の走っている間は Play の入口が候補を検証せず拒否し、取得は Play の間に始まらないことで満たす（D-8）。保証は同じ Editor の中に限り、別の process と S4-4 の要求の時点の取得（S4-4b の案）が走っている間は保証しない（横断計画レビューもこの条件で承認を推奨。W-7）。S4-2 が受け入れた Player の書き換えの窓は閉じない | 同じ Editor では検証から登録までの間に取得の install が入らなくなる（外部計画レビューの G-2 の順を塞ぐ）。lease は使う呼び手が今は無く、Player の窓を閉じる必要の証拠も無い | Play の入口の検証から登録まで持つ lease を足す（Play の入口と Runtime の登録に跨る変更で、S4-3c・S4-4 の境界に入る）か、Player の窓を閉じる作業を足して Phase A をやり直す |
| O-4 | 本書の merge から S4-3c の merge までの中間版で、手動の取得の途中の script の compile（domain reload）を保証しないことを、制約として認めるか（W-2） | 認める。中間版の制約として 18 章「宣言からの Play 経路」の取得の操作に「取得の間に script を編集すると、取得が途中で失われうる。失われて取得と Play が `Busy` のままなら Editor を再起動する」と書き、解除条件を S4-3c の D-5（取得の間の reload の保留）の merge とする。本書は reload の保留を足さない | S4-3a の取得も main thread の `await` の間の reload で失われることがあり、今も保証していない（S4-3c の §1 の現況）。本書で変わるのは、失われる時に thread pool の上で I/O の途中でありうることで、その止まり方は未測定。reload の保留は S4-3c が取得の始め方の 1 か所（3 つのきっかけで共有）に置く計画で、本書が先に同じ member に足すと、保留の取り方と離し方を 2 つの行が決めることになる。程度: 取得の対象は手動の操作 1 つで、Phase B の順は S4-3b → S4-3c の直列なので中間版は短い。lock の file の handle は process の終わりで閉じるので、Editor の再起動で戻る | 本書が launcher に reload の保留（`EditorApplication.LockReloadAssemblies` を始まりで、解放を main thread の終わりの全ての経路で）を足し、AC と §3 を足して Phase A をやり直す。S4-3c の D-5 の前半と §2.8 の member の割り当ても移すので、S4-3c の Phase A もやり直す |

**決定済みの項目:** §2.2 の D-1〜D-13 と、risk を `high` に上げたこと（§0）。O-0〜O-4 の推奨案（owner の承認、2026-11-29）。

**owner が決めた前提:** LAN の信頼の既定は「申告を認め、記録に残す」（S4-3a の HANDOFF §2.3、2026-11-25）。別の PC は当面用意できない（2026-11-28）。

### 2.10 その他の欄

- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約:
  - 新規・編集する Unity 側の `.cs` は先頭に `#nullable enable` を置く。既存の file から外さない。
  - Unity 側の C# で `record` を使わない。
  - Editor の code を Runtime の asmdef に置かない（`ContentStagingMove` は `UnityEditor` に依存しないので Runtime へ移せる）。`UnityEditor` に依存する code は Editor の asmdef に置く。
  - 公開 API の log の抽象は `ILogger<T>`。`ZLogger*` の型を公開面に出さない（本書の公開面は log を受けない）。
  - 破棄されうる `UnityEngine.Object` は `== null` / `!= null` で判定する。
  - test で `Task.Delay` / `Thread.Sleep` を使わない。待ちは signal への反応にするか、時間を注入する（期限の test は internal の constructor で短い期限を渡し、server の側は signal で止める）。模擬の server も時間で待たず、control の file の変化を待つ。
  - asmdef の参照を足さない（足す必要が出たら Phase A へ戻す）。
  - 参照 0 を削除理由にしない。
  - path は `tools/path-budget.json`（repo 相対 150 字）に従う。
  - 依存は Game → Framework の一方向。Framework の型は SampleGame を知らない。
  - Update は `UpdateSystemRuntime` に登録する（本書は Update を足さない。窓の再描画は既存の `EditorWindow` の仕組みのまま）。
  - 実機の検証の driver は `tools/Harness/Scenario.psm1` だけを import し、process の起動と終了・checkout の確認と復元・証拠の退避・patch の適用・fault を入れる時点の制御を書かない（時点は `Wait-ScenarioEditor` で取得の進捗を読んで決め、fault の中身は模擬の server の program の file に書く）。
- 未決事項: なし（O-0〜O-4 は 2026-11-29 に承認済み。同日に A3 凍結）。

## 3. 責務マップ

| file | 責務（1 文） | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 配置の理由 | 行数 → 予想 |
|---|---|---|---|---|---|---|---|---|
| `Runtime/BuildContent/Distribution/ContentArtifactSource.cs` | bytes の取得口（Local と HTTP）。HTTP は期限と短い body の判定を持つ | HTTP の期限（D-3）、短い body（D-4）、状態 code を返す internal の open | 呼び手が 1 回の取得の間持つ。HTTP の client は取得口ごと | `System.Net.Http` | `HttpContentArtifactSource` の振る舞い（期限の意味）が変わる。signature は変えない。internal の constructor（期限）と open | loopback の server と fake の時計（期限の待ちの関数の注入。D-3）の offline test | 既存の HTTP の取得口の中 | 162 → 約 215 |
| `.../IndexedContentOrigin.cs` | head と revision の所在で答える取得元と、host の入口 `ContentOrigins` | `ContentOrigins.Http` と HTTP の open の関数 | 状態なし | 上の取得口 | **新しい public:** `ContentOrigins.Http(string id, Uri baseUri)` | loopback の server の offline test | Directory と同じ入口に並べる | 147 → 約 185 |
| `.../ContentOrigin.cs` | 取得元の差込口の型 | 呼び出しの契約の doc（D-5） | — | — | doc の契約だけ | — | 差込口の型の file | 118 → 約 125 |
| `.../ContentOriginGuard.cs` | 取得元から installer へ渡した物の検証と観測（例外の変換、証拠 (i)(ii)、渡した bytes の数え） | 呼び出しを scope に頼む形にする、進捗の数え（D-9） | 1 つの取得元への 1 回の試行 | 取得元の型、下の scope | internal | fake の取得元の offline test | 進捗の数えは証拠 (ii) と同じ点（渡した bytes）で数えるので同じ変更理由 | 356 → 約 330（打ち切りと遅れた破棄を scope へ移す分が減る） |
| `.../ContentOriginCallScope.cs`（新しい） | 取得元の呼び出しを thread pool で行って呼び手の取消で打ち切り（取得元には自分の token を渡し、その取消を worker で行う。R-2）、未完了の呼び出しと取得口・stream の寿命を最後の資源を閉じるまで所有する | D-5、D-6（A3、G-4） | 1 つの取得元への試行を作った時から、最後の遅れた呼び出しが戻って最後の資源を閉じるまで（試行より長い） | 取得元の型 | internal の具体型（interface を作らない） | 塞ぐ fake の offline test（AC6・AC7） | 打ち切りと寿命の規則は digest・大きさ・進捗の意味と独立して変わる | 約 150 |
| `.../ContentAcquisition.cs` | 取得の調停 | 進捗の overload と guard への受け渡し、どの thread でもよいことの doc | 1 回の取得 | guard、installer、cache | **新しい public:** `AcquireAsync(request, origins, store, token, IProgress<ContentAcquisitionProgress>? progress)` | 調停の test の表 | 既存の調停 | 332 → 約 350 |
| `.../ContentAcquisitionTypes.cs` | 調停の入出力の型 | 進捗の型 | 値 | — | **新しい public:** `ContentAcquisitionProgress`（`OriginId`、`DeliveredBytes`、`TotalBytes`） | — | 入出力の型の file | 143 → 約 165 |
| `.../ContentStagingMove.cs`（`Editor/Build/Content/` から移す） | 揃った staging を同じ volume の final へ移す時の一時的な失敗の再試行 | Runtime の installer と cache が使う（D-11） | 状態なし | `UnityEngine.Debug`（log） | internal（`OneStarMaker.Build.Content` と test から見える） | 既存の `ContentStagingMoveTests` | installer と cache が Runtime にあるので Runtime へ。写しを作らない | 93 → 93（namespace だけ） |
| `Runtime/AssemblyInfo.cs` | Runtime の internal を見せる assembly の一覧 | `OneStarMaker.Build.Content` を足す（A3、G-1） | — | — | internal の可視性 | compile | 既存の IVT の置き場 | 13 → 15 |
| `.../ContentInstaller.cs` | 1 回の取得・検証・公開 | 公開の移動を `ContentStagingMove` に通す。test 用の移動の注入（internal） | 1 回の install | cache | 変えない | 注入した移動の offline test | 既存 | 185 → 約 195 |
| `.../ContentCacheStore.cs` | cache の transaction・確認・削除 | tombstone への移動を `ContentStagingMove` に通す。test 用の移動の注入（internal） | cache root ごと | 同上 | 変えない | 同上 | 既存 | 438 → 約 445 |
| `Editor/Build/Content/BuildContentCoordinator.cs`、`ContentTransportPublisher.cs`、`ContentOriginHeadWriter.cs` | （既存） | `ContentStagingMove` の namespace の using | — | — | 変えない | 既存の test | — | +1 ずつ |
| `SampleGame/DependOnAll/Editor/Build/ContentOriginSettings.cs` | この host の取得元の列と、その設定の読み | `lanBaseUrl` と LAN の取得元（D-2、U1） | 取得の開始のたびに読む | Framework の取得元の型 | internal | 設定の file の offline test | 既存の host の設定 | 57 → 約 90（約 58% 増。非分割: 増える分は同じ設定の file の 1 欄の読みと列への追加で、変更理由は「この host の取得元の列」1 つ） |
| `.../ContentAcquireLauncher.cs` | 利用者が始める 1 回の取得の操作（走らせ方、合流、進捗、結果の文） | thread pool で走らせる（D-10）、設定の snapshot と合流（D-9、D-10）、進捗の保持と `ProgressJson` | Editor の process の間の static（今のまま） | Framework の調停、`PlayEntryCandidates`、`ContentBaseSelection` | public static の `ProgressJson` を足す | 合流の判断は Unity の API を呼ばない純粋な関数で Unity なしに test、thread と context は ports を差し替える EditMode の test（A3、G-5） | 走らせ方と合流は同じ「1 回の操作の寿命」に属する | 286 → 約 350 |
| `.../PlayEntryInterceptor.cs` | Play ボタンの入口（判定の事実を集め、transaction へ渡す） | 取得が走っている間は候補を検証しない（D-8。A3、G-2） | — | launcher の `IsRunning` | 変えない | 走っている間の条件の純粋な関数を Unity なしで test（AC5 (e)。test は `ContentAcquireLauncherTests` に置く。入力が launcher の `IsRunning` で、`PlayEntryDecisionTests` は既に 578 行のため）、E 系列の L4（AC5 (b)(d)） | 候補の事実を集める既存の場所 | 289 → 約 305（`CollectFacts` は `:182-250`） |
| `.../PlayEntryWindow.cs` | Play の入口の詳細窓 | 取得の欄に進捗の 1 行 | — | launcher | 変えない | 目視なし（文は launcher の `Describe` の test で見る） | 既存の窓 | 240 → 約 248 |
| test: `OneStarMaker/Tests/BuildContent/Distribution/` の `ContentHttpArtifactSourceTests.cs`（期限・短い body）、新しい `HttpContentOriginTests.cs`（照会の読み、AC3 の表）、新しい `ContentOriginBlockingTests.cs`（AC6・AC7）、`ContentAcquisitionTests.cs`（進捗、thread pool、`content fetch` の配置、HTTP の種類）、`ContentOriginTestSupport.cs`（HTTP の種類、塞ぐ fake、loopback の server を test の間で共有する形）、`ContentInstallerTests.cs`（移動の再試行）、`OneStarMaker/Tests/Editor/Build/ContentStagingMoveTests.cs`（using）、`SampleGame/Tests/Editor/Build/ContentAcquireLauncherTests.cs`（合流・thread・進捗・設定。2 つ目の `Start` を `Rejected` と見る既存の test は「違う宣言なら `Rejected`」に改める） | — | — | test の間 | — | — | — | 既存の置き場。guard の test は 407 行で、塞ぐ fake の case を足すと 500 を超えるので別の file にする | file ごと（A3、G-6）: `ContentHttpArtifactSourceTests` 301 → 約 380、`HttpContentOriginTests` 新 約 250、`ContentOriginBlockingTests` 新 約 220、`ContentAcquisitionTests` 307 → 約 400（30% 増）、`ContentOriginTestSupport` 279 → 約 380（36% 増。loopback の server を private から support へ移す分）、`ContentInstallerTests` 157 → 約 210（34% 増）、`ContentStagingMoveTests` 363 → 363、`ContentOriginGuardTests` 407 → 約 407（取消の時の後片付けの 1 件の期待を D-5 のとおり改める。Z-1）、`ContentAcquireLauncherTests` 183 → 約 330（80% 増。非分割: 全て同じ launcher の 1 回の操作の振る舞いの test で、合流の純粋な関数の表、設定の snapshot、D-8 の走っている間の条件の表もここに置く。500 未満） |
| `tools/Harness/Scenario.psm1` | 実機の検証の基盤 | `Start-ScenarioHelper -ReadyFile -ReadyTimeoutMs`（補助の process の ready の待ち） | run | 既存の内部の関数 | 基盤の公開関数の引数を足す | `tools/Harness/tests/Scenario.Tests.ps1` の offline test | 補助の process の起動と終了は基盤が持つので、ready の待ちも基盤に置く（driver に process の観測を書かない） | 839 → 約 870（500 超えは既存。S4-V の非分割の判断のまま） |
| `tools/Harness/tests/Scenario.Tests.ps1`、`tools/Harness/README.md` | （既存） | ready の待ちの test と、使い方の 1 段落 | — | — | — | — | — | 521 → 約 570（9% 増。500 超えは既存で、基盤の module の test の file として 1 つの変更理由。非分割）、README +3 行 |
| `tools/s43b-lan-server.ps1`（新しい） | E 系列の模擬の LAN の server（loopback の TCP、static な配り、program の file の fault、request の記録） | 本書の検証 | case の間（補助の process） | pwsh だけ | なし（test の道具） | 専用の `tools/s43b-lan-server.Tests.ps1` の Unity なしの test（A3、G-6） | §9.1 の「利用者が自分で持つ物」。driver と同じ `tools/` の直下 | 約 250（test は約 150） |
| `tools/s43b-lan-origin.ps1`（新しい） | E 系列の driver（case の列、設定、fixture、eval の code、保存する証拠） | 本書の検証 | — | `Scenario.psm1` | なし | 走査と `-DryRun` の順の test | S4-3a の driver と同じ置き場 | 約 450 |
| `tools/Harness/Tests/ScenarioDriver.Tests.ps1` | driver の offline test | 走査の列に s43b、`-DryRun` の順（server の fault の test は専用の file へ） | — | — | — | — | 既存の driver の test の置き場 | 459 → 約 500（9% 増。変更理由は「driver の接続と case の順の検査」1 つで非分割） |

新しい公開 API: `ContentOrigins.Http`、`ContentAcquisition.AcquireAsync` の進捗の overload、`ContentAcquisitionProgress`（Framework）。`HttpContentArtifactSource` の期限の意味の変更（signature なし）。`IContentOrigin` の契約の文。`ContentAcquireLauncher.ProgressJson`（SampleGame、`eval` 用）。asmdef の参照の追加: なし（Runtime の `InternalsVisibleTo` に `OneStarMaker.Build.Content` を足す。D-11）。新しい状態: launcher の進捗の最新の値（Editor の process の間）、`UserSettings/OSMContentOrigin.json` の `lanBaseUrl` の欄。`SceneState`: なし。

## 4. 実装計画

- 変更対象: §3 の file だけ。
- 順序（各段で起点 filter を通してから次へ。commit は段ごと）:
  1. `ContentStagingMove` を Runtime へ移し（`AssemblyInfo.cs` の IVT を足す）、installer と cache の移動に通す（AC12）。
  2. `HttpContentArtifactSource` の期限・短い body・状態 code の open（AC3 の取得口の部分）。
  3. `ContentOrigins.Http`（AC3、AC9）。
  4. `ContentOriginCallScope`（thread pool と寿命）、guard の進捗の数え、調停の overload と進捗の型（AC2、AC6、AC7、AC8、AC11 (b)、AC15）。
  5. `ContentOriginSettings` の `lanBaseUrl`、launcher の thread pool・合流・進捗、窓の 1 行、`PlayEntryInterceptor.CollectFacts` の取得の走っている間の条件（AC5 (b)、AC10、AC11 (a)、AC14）。
  6. 基盤の `-ReadyFile` と test と README（AC16 の基盤の部分）。
  7. 模擬の server、driver、driver の test（AC16）。driver の `-DryRun` を通す。
  8. 全 EditMode 回帰（AC17）と機械検査（AC13、AC18）。E 系列の 1 回は動作確認で行う。
- Phase B から Phase A へ差し戻す条件: (1) Unity の Mono の `HttpClient` で、無通信の期限か取消が body の読みに届かず、AC3・AC5 を `HttpContentArtifactSource` の中で満たせない（取得口の作りを変える必要）。(2) thread pool の上で `JsonUtility` か installer が動かず、AC11 (b) を満たせない（D-10 の見直し）。(3) 取得元の呼び出しを thread pool へ移すと、S4-3a の止まる規則（証拠 (i)(ii) の帰属）を変えずに AC6 を満たせない。(4) 転送の間 lock を持つ決定（D-7）では AC5 か AC10 が成り立たない。(5) §3 に無い file・公開 API・asmdef の参照・状態が要る。
- 対象外を守る方法: `PlayEntry*.cs` は `PlayEntryInterceptor.CollectFacts` の 1 つの条件と `PlayEntryWindow` の進捗の 1 行の他に触れず、`ContentBaseSelection.cs` に触れない（AC18）。`ContentManifestValidation.cs` と `PlayerCompatibility.cs` に触れない。13 章・18 章・program の文の更新は Phase D の harvest に置き、受け入れ条件にしない。

## 5. テストとレビュー計画

- 単体テスト: §2.4 の offline の AC。新しい中核（HTTP の照会の読み、期限、短い body、塞ぐ取得元の打ち切り、寿命の順、進捗、合流、移動の再試行）は全て Unity の Editor の窓なしで EditMode の test になる（fake の取得元、loopback の TCP の server、ports の差し替え、注入した移動）。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.BuildContent.Distribution`、`OneStarMaker.Tests.Editor.Build.ContentStagingMoveTests`、`OneStarMaker.Tests.Editor.Build.ContentOriginHeadWriterTests`、`SampleGame.Tests.Editor.Build.ContentAcquireLauncherTests`、`SampleGame.Tests.Editor.Build.PublishedOriginAcquireIntegrationTests`。pwsh: `tools/Harness/tests/Scenario.Tests.ps1`、`tools/Harness/Tests/ScenarioDriver.Tests.ps1`、`tools/s43b-lan-server.Tests.ps1`。
- 判定必須テスト（GO 候補 head）: 上の起点 filter の全て、最終の全 EditMode 回帰（AC17）、pwsh の 3 つの test、E 系列（L1〜L6）、機械検査。
- 全 EditMode 回帰の適用除外: なし。
- 統合・Unity テスト: E 系列（下の表）。PlayMode テストと Player の build は使わない。

**E 系列（実 Editor の検証。実行の担当: Phase C の実行担当。動作確認では B 以外の実行担当が 1 回ずつ通す）:**

driver `tools/s43b-lan-origin.ps1`（scenario `s43b`、checkout X と Y。引数は S4-3a の driver と同じ `-RunId`・`-Only`・`-DryRun`・`-Commit`・`-XRoot`・`-YRoot`）。試行ごとの状態（F3）: server の `-StateDirectory` と cache root は、run の外部 root の下で case 名と試行の番号を含む用途の名前にする（`-Only` で続ける時は番号を進める）。前の試行の `stop`・`release`・`ready.json`・`requests.jsonl` と cache を引き継がない。初期状態: 検証用の checkout X・Y が対象の commit で clean（基盤が用意・確認する）。Y の Variant profile の選択は空（S4-1a の注記。S0 が `Set-ScenarioFile` で空にする）。模擬の server は Y を使う case の body が `Start-ScenarioHelper -ReadyFile`（`-KillOnTimeout`）で起動し、ready の file の port で `lanBaseUrl`（`http://127.0.0.1:<port>/`）を書き、case の終わりに stop の file を書いて終わらせる（基盤が終了を確かめる）。server は fixture の root（外部 root の下）を配り、program の file（case が書く JSON。path の規則ごとに、止まる位置、切る位置、状態 code、変える byte）を request ごとに読み、request の記録（JSONL）を書く。止まりは control の file の変化で解く。

固定する呼び出しと形（A3、V-7）:
- 全体: `pwsh -NoProfile -File tools/s43b-lan-origin.ps1 -RunId <id> -Commit <implementation head>`（続きは同じ RunId に `-Only <case>…`。`-Only` で続けてよいのは止まった case 以降）。`-DryRun` は Unity と server を起動しない。
- server の起動（driver の case の body。`Start-ScenarioHelper` の引数）: `-Executable 'pwsh'`、`-Arguments '-NoProfile','-File',<repo>/tools/s43b-lan-server.ps1,'-Root',<配る directory>,'-StateDirectory',<外部 root の下の case の directory>,'-MaxLifetimeSeconds','1800'`、`-ReadyFile <StateDirectory>/ready.json`、`-ReadyTimeoutMs 60000`、`-TimeoutMs 120000`、`-KillOnTimeout`。
- `ready.json`: `{"port": <整数>, "pid": <整数>}`（127.0.0.1 に bind した後に書く）。server は `program.json`（`{"rules":[{"path":<相対 path の完全一致か接頭辞>,"stallBeforeHeaders":<bool>,"stallAfterBytes":<整数か null>,"closeAfterBytes":<整数か null>,"status":<整数か null>,"flipByteAt":<整数か null>}]}`）を request ごとに読み、`release` の file が現れると止まりを解き、`stop` の file が現れると新しい接続を受けずに終わる（終了コード 0）。`requests.jsonl` の各行は `utc`・`path`・`status`・`bytesSent`・`rule`・`event`（`stall-start`・`closed`・`released`・`completed`）を持つ。
- 停止の確認: body の最後（`finally`）で `stop` を書き、基盤が case の終わりに handle の signal と終了コードで終了を確かめる（`driver.jsonl` の `helper-start` と `process-exit` の行の `pid`・`signaled`・`exitCode`・`forced`）。終わらなければ `-KillOnTimeout` で止めて `forced` と記録される。
- 観測の成立（F5）: server を止めてから観測する case（L1、L4 の (a)(b)(d)、L6）では、観測の `eval` が同じ応答で `IsRunning` と `ProgressJson` の `operation` を返し、記録に残す。`requests.jsonl` で、その試行の `stall-start` から `released`（解かない case は観測の `eval` の時刻）までが 30 秒未満で、その間に `closed` が無いことを観測の前提とする。前提が成り立たない試行は「検証の不成立」として同じ case を新しい試行の番号でやり直し、NO-GO に数えない（2 回続けて成り立たなければ判定の担当が driver の不備として B へ返す）。止める content の file は、P1 の `transport.json` の `files` のうち、大きさが止める位置（program の `stallAfterBytes`）より大きい物を driver が選ぶ（無ければ driver が fixture の不成立で止まる）。
- 期待値は判定の担当が P1 の `last-result.json`（revision、manifestSha256）と公開した `transport.json`（`files` の大きさの和）から導き、取得の結果から導かない。

| case | checkout | 操作 | 観測して残す物（合否は判定の担当が §2.4 で決める） |
|---|---|---|---|
| S0 | Y | Delivery の設定（run ごとの cache root）、手元の取得元の root（外部 root の空の directory `local-empty`）、選んだ base の記録の初期化、Variant の選択を空にする | 管理する file の記録 |
| P1 | X | batch で `spring-full` を publish（`Invoke-ScenarioBatch`、`SampleGameContentBatch.BuildAndPublish`）。X の取得元の root の `.origin` と revision の directory を外部 root の `lan-root` へ写し、1 つの content の file の 1 byte を変えた写し `lan-tamper` と、正しい bytes の写し `local-good`・content の file の 1 byte を変えた写し `local-bad`（`transport.json` は変えない。F9）を作る | batch の終了コード、`last-result.json`、head、`transport.json`（証拠） |
| L1 | Y | 新しい cache root。server（`lan-root`、最初の content の file の途中で止まる program）。Editor を起動し、入口の RunPurpose・経路 Built を設定し、`Start()`。`Wait-ScenarioEditor` で `ProgressJson` の渡した bytes が 0 より大きくなるまで待ち、`ProgressJson` と、簡単な読む `eval` の原応答を残す。control の file で止まりを解き、終わりを待つ。Play に入り、`Title` の load の記録を読み、Play を止める | `LastResultJson`、`ProgressJson`、読む `eval` の原応答と時刻、選んだ base の記録、load の記録、server の request の記録（AC1、AC2 (b)、AC11 (c)） |
| L2 | Y | 新しい cache root。server が 2 つ目の content の file の途中で接続を切る program で `Start()`、終わりを待つ。cache の `installed/`・`staging/` の一覧を読む。program を正常に書き換えて、もう一度 `Start()` | 2 回の `LastResultJson`、cache の一覧（AC4 (a)） |
| L3 | Y | (b)・(c) にそれぞれ新しい cache root を使う。(b) `transport.json` の応答の head を返さない program、(c) content の file の body の途中で止まる program で、それぞれ `Start()` して終わりを待ち（止まりは解かない）、その cache root のまま正常の program で取得し直す（fault ごとに 1 回） | 各 fault と回復の `LastResultJson`（`startedUtc`・`finishedUtc`・状態）、cache の一覧（AC4 (b)(c)） |
| L4 | Y | 新しい cache root。(d) を先に行う: 正常の program で `Start()` して終わりを待ち（`playRevision` を残す）、head の応答の前で止まる program で `Start()`、`IsRunning`・`Inspect()` を読んで Play を送る 1 つの `eval`、`Wait-ScenarioEditor -QuietMs` の後に入口の record と `isPlaying` を読み、試行の終わりを待つ。次に別の新しい cache root で、content の file の途中で止まる program で `Start()`、進捗が 0 より大きくなるまで待つ。`ContentCacheStore.Inspect()` を読む `eval` で呼ぶ。`IsRunning` を返し `EditorApplication.EnterPlaymode()` を送る `eval` で Play を試み、`Wait-ScenarioEditor -QuietMs` の後に入口の record と `isPlaying` を読む（この試行は期限で終わってよい）。1 つ目の試行の終わりを `Wait-ScenarioEditor` で待ってから新しく `Start()` し、返った番号が 1 つ目と違うことを残し、`ProgressJson` の `operation` が 2 つ目の番号で `deliveredBytes` が 0 より大きくなったら直ちに Cancel を送る `eval`（送った時刻を残す）、終わりを待ち、`Inspect()` と cache の一覧を読む（X-3） | (d) の `playRevision`・送った時点の `IsRunning` と `Inspect`・入口の record・`isPlaying`・server の記録、2 回の `Inspect` の結果、入口の record と `isPlaying`、Cancel の時刻、`LastResultJson`、case の前後の cache の一覧（AC5） |
| L5 | Y | 新しい cache root。(a) server が `lan-tamper` を配り、手元は `local-empty`。(c) server が `lan-root`、手元の取得元の root を `local-bad` にする。それぞれ `Start()` | `LastResultJson`、cache の一覧（AC8 (a)(c)） |
| L6 | Y | 新しい cache root。止まる program で `Start()` を 2 回送り、2 つの番号を残す。止まりを解いて終わりを待つ | 2 つの番号、`LastResultJson`、server の request の記録（AC10 (e)） |
| Cleanup | なし | 外部 root の cache と fixture を消す（`Remove-ScenarioDirectories`）、管理する file を戻す | 基盤の record |

- 操作・実行時・目視の条件の検証経路: 上の表。全て構造・値の観測で、画像で判断する見た目は無い。E 系列の証拠は同じ PC の loopback の模擬の server の物で、実の 2 台の間の LAN の証拠ではない（実の 2 台は S4-3b-2）。記録と harvest でこの 2 つを区別して書く（W-7）。保存する証拠は基盤の run の root（`driver.jsonl`、`base/`、`evidence/`）。C / C' への受け渡しは evidence bundle（Phase C）。
- 未知の操作経路の疎通結果と確認地点: (1) `Start-ScenarioHelper` の実の使い方と `-ReadyFile`（基盤の拡張点の初めての実の使い方）: 未確認。初回確認は Phase B の動作確認（L1 の 1 回）。理由: Phase A は Unity と helper を起動しない。不成立の時: 基盤の不備なら Phase B で直す（offline test を付ける）。(2) Unity の Mono の HTTP の期限・切断・取消、thread pool の上の取得: 未確認。初回確認は Phase B の offline test（AC3、AC6、AC11 (b)）。不成立の時は §4 の差し戻し条件。(3) Play への移行の間に `eval` を送らない待ち、Play の中の load の記録の読み: S4-3a の E 系列で通った経路（`Wait-ScenarioEditor -QuietMs`、`GetContentLoadRecord` の reflection）をそのまま使う。
- program §9.1 の利用者表の自分の行の確かめ直し: 「`-Only` の呼び出しをまたいで生かす分」は要らない（server は case ごとに起動・終了する）。足すのは補助の process の ready の待ち（`Start-ScenarioHelper -ReadyFile`）。fault を入れる時点の制御は `Wait-ScenarioEditor` で取得の進捗を読んで決め、fault の中身は server の program の file に置く。program §9.1 の S4-3b の行をこのとおりに直した。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし（Player の build、実の R2、人の観察を使わない。batch の publish と窓の Editor は繰り返せる）。
- 判定 C の照合 script の方式: 判定 C の offline 実行。判定 C の担当が、run の root の複製（`driver.jsonl`、`evidence/`、`base/`）を読む script を自分で書いて走らせてよい（資格情報・network に届かない環境。模擬の server は loopback で、照合は記録の複製だけを読む）。期待値の導出の規則は上の E 系列の段落（P1 の `last-result.json` と `transport.json` から）と §2.4 の表。A3 で凍結する script・期待値の file は無い。
- 機械検査: `pwsh -NoProfile -File tools/docs-audit.ps1`、`pwsh -NoProfile -File tools/contract-audit.ps1`、Phase B の commit の差分の file の一覧（AC13、AC18）、新規・編集した `.cs` の先頭の `#nullable enable` と `record` の不在。
- A0/A1 主担当・モデル・ベンダー: A0/A1 の起草は Claude Code の subagent（Anthropic、Claude Opus 5.5）。行の境界と制約の決定・A3 の統合の確認は進行役の session（Anthropic、Claude Fable 5.2）。
- C' 用に予約した担当・モデル・ベンダー: Anthropic と OpenAI 以外の系列（候補は xAI の Grok。Google の系列は使えない）。
- 独立性の強化条件を満たせない場合の理由: 満たせる見込み（Phase A は Anthropic と OpenAI だけを使い、xAI を C' に残した）。Phase B・C の系列は未定。

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビューごとの観点・担当・モデル・ベンダー、入力版（3 件とも新しい session、互いの指摘を見せない。2026-11-28）:
  - 目的レビュー（P）: OpenAI の Codex CLI、gpt-5.6-luna、effort medium。入力は §1 の目的と利用者の原文だけ（sha256 `d1f9d5a9ee30fd244d7eaf3d1e2590e23e17ba8c79b232753f7be16cf6fd152d`）。
  - アーキテクチャゲート（G）: OpenAI の Codex CLI、gpt-6-astra、effort high（risk `high`）。固定 base `3b79733b5c43ac0a9ef71393d6df831b5c1fe415`、HANDOFF の copy の sha256 `1af6aedd33d4d6f19b2dbd5b59a140bc112a1b5e2cad06fdf2f737ac47282e0b`。
  - 不変条件・受け入れ条件・検証経路（V）: OpenAI の Codex CLI、gpt-5.6-luna、effort medium。同じ固定 base と HANDOFF の copy。
- A3 統合担当・モデル: Claude Code の subagent（Anthropic、Claude Opus 5.5）が統合案を作り、進行役の session（Anthropic、Claude Fable 5.2）が確かめる。目的・利用者の 2 欄は A2・A3 で変えていない（目的レビューのやり直しは要らない）。

| 指摘 | 要旨 | 採否 | 理由と反映先 |
|---|---|---|---|
| P（問い 1） | 保証すべき物 13 項目（取得・検証・install、1 つの操作、Play の base、不正の検出、network の失敗の検出、切り替えない、理由、止める、塞がない、進み具合、合流、外の server での配布、取得元の追加） | 採用（初稿が既に持つ） | 初稿に無い保証は無かった。「外の server で配布できる」は D-2 の server の契約で持つ |
| P（問い 2） | 作らない物（未検証の fallback、別 revision への自動切替、無条件の信用、失敗を汎用 error で隠す、Editor を塞ぐ待ち、止められない取得、重複の転送、OSM の専用 server、配る人への別の操作、受け取る人への取得元の運用操作、目的外の入力・revision の選択） | 採用（初稿が既に満たす） | 要らない物を作っていない。受け取る人の入力は任意の URL 1 つ（U1）で、LAN の場所は導けないので残す |
| G-1 | `ContentStagingMove` の呼び手は asmdef `OneStarMaker.Build.Content` で、今の IVT（`OneStarMaker.Editor`）では internal に届かない | 採用 | 事実を確かめた（`OneStarMaker.Build.Content.asmdef`、`AssemblyInfo.cs:7`）。D-11、§3 に `AssemblyInfo.cs` を足した |
| G-2 | 取得の lock の外の段（照会・先の読み）の間に Play の入口が R0 を検証し、その後 installer が R0 を消す順を防いでいない | 採用 | D-8 を改め、Play の入口が取得の走っている間は候補を検証しない条件を足した（`PlayEntryInterceptor.CollectFacts`）。N6 の経路、AC5 (b)、§2.8、§3、§4 |
| G-3 | HTTP の照会の取得口の所有者と寿命が無い | 採用 | D-4 に照会ごとの生成と「stream → 取得口」の閉じ方を書いた |
| G-4 | guard の非分割の理由が総称で、打ち切り・寿命と bytes の検証は独立して変わる | 採用 | 新しい internal の具体型 `ContentOriginCallScope` に打ち切りと寿命を置いた（D-6、§3） |
| G-5 | 合流の判断を Unity なしで検証する境界が無い | 採用 | 判断を launcher の中の純粋な関数にした（新しい型は作らない。D-9、AC10 (d)、§3） |
| G-6 | 行数の警報の判断漏れ（設定 58% 増、`Scenario.Tests.ps1`、test の一括）、server の fault の test を driver の test に入れる理由が無い | 採用 | §3 に file ごとの行数と判断を書き、server の test を `tools/s43b-lan-server.Tests.ps1` に分けた |
| G-7 | `Completion(int)` と合流の数は今の利用者が無い | 採用 | 両方を外し、待つ口は S4-3c が足す（D-9、§2.8） |
| V-1 | AC4 の「始まりから 30〜45 秒」が合計の上限なし（D-3）と矛盾し、切断は即時に終わりうる | 採用 | 時間を server の記録の fault の時点から測る形に改めた（AC4） |
| V-2 | 取消の後、塞ぎを解いた後の遅れた結果が staging・install・結果に効かないことを見ていない | 採用 | AC6 に解いた後の観測を足した |
| V-3 | 寿命の AC が 1 つの stream しか見ない | 採用 | AC7 を 2 つの stream（塞いだ読みと塞いだ open）と解く順の 2 case にした |
| V-4 | thread の AC が installer・cache・公開の thread の証拠にならず、E の `eval` の応答は今の作りでも成り立つ | 一部採用 | AC11 (a) に `SynchronizationContext.Current` が null であることを足し（続きが main thread へ戻る経路が無い根拠）、(b) を本物の調停・installer・公開で走らせる形と明記し、(c) を補助にした。製品に thread を記録する口は足さない（今の問いの判定に要らない計測の口を作らない） |
| V-5 | 合流した各要求が同じ結果を受け取る観測と、番号ごとの終わりの待ちが無い | 一部採用 | 待つ口は G-7 のとおり作らない（今の利用者は番号と直近の結果で読む）。AC10 (a)(c) に直近の結果の番号と状態を見る条件を足した |
| V-6 | 「`installed/` が変わらない」が事前との比較になっていない | 採用 | AC3 は事前の receipt と file の集合・大きさ・SHA-256、E（AC4・AC5）は case の前後の一覧の比較にした |
| V-7 | driver の呼び出し、server の引数、ready の file の形、停止の方法が固定されていない | 採用 | §5 の E 系列に固定する呼び出しと形を書いた |
| V-8 | AC17 の判定に使う run が曖昧 | 採用 | 判定に使う XML と、(1) だけの失敗の時のもう 1 回の全回帰の扱いを書いた |

- 再レビューの要否: G-2 の採用で `PlayEntryInterceptor.cs` を変える file に足し、Play の入口の振る舞い（取得の走っている間の拒否）が変わった。所有者・寿命の構成（G-4 の新しい型）も変わった。どちらも指摘の直し方のとおりで、新しい未知を足していないので、A2 の観点の再レビューは担当の判断では要らない。外部計画レビュー（Draft PR）で確かめる。owner が要ると判断すれば G の観点だけをやり直す。

**外部計画レビュー（1 件目）:** OpenAI の Codex CLI、gpt-6-astra、effort high、A2 と別の新しい session。入力は Draft PR #221 の統合案の commit `6f6a5499` と固定 base `3b79733b5c43ac0a9ef71393d6df831b5c1fe415` の checkout。採否の統合は Claude Code の subagent（Anthropic、Claude Opus 5.5）。

| 指摘 | 要旨 | 採否 | 理由と反映先 |
|---|---|---|---|
| X-1 | 公開の後に取得口の `Dispose` が塞がり、その間に取消が来ると、S6・AC6 の「`Canceled`・`installed/` は事前と同じ」と S4-3a の成功の境界が両立しない | 採用 | 取消を受ける最後の点を S4-3a のまま明記し、`Dispose` を結果作りが待たないことを D-5 に書いた。S6 と AC6 を公開の前と後に分けた |
| X-2 | `Content-Length` の無い応答では、途中の切断が正常な EOF として届き整合性の失敗になる | 採用 | server の契約（D-2）に `Content-Length` を必須とし、無い 200 は取得元の失敗にした（D-4）。§2.3 の振り分けの表と AC3 に case を足した |
| X-3 | L4 の Play の観測の静かな待ち（45 秒）の間に無通信の期限（30 秒）が切れ、Cancel が走っている取得に届かない | 採用 | AC5 と L4 で、Play の拒否の確認と取消の確認を別の取得の試行にした |
| X-4 | AC4 の「止まり始めから 30 秒以上」は client の期限の起点と一致しない | 採用 | E は期限の理由と上限と回復だけを見る形にし、期限の値の下限は AC3 の offline（test が測る request の開始から）で見る |
| X-5 | N5 の「LAN を使わない利用者は変わらない」が、取得元の種類に依らない合流・Play の拒否などの変更と矛盾する | 採用 | N5 に意図して変える物を挙げ、守る範囲を具体にした。AC14 に S4-3a の launcher の test と Play の入口の test の非退行を足した |

- 再レビューの要否: X-1・X-2 は設計（取消の境界の明記、HTTP の server の契約）を、X-3〜X-5 は受け入れ条件と検証経路を変えた。どれも指摘の直し方のとおりで、新しい file・公開 API・所有者・寿命・依存を足していない（X-1 は D-6 の scope が `Dispose` を待たない既定の動きの明記、X-2 は HTTP の取得口の中の判定）。アーキテクチャゲート（G）の再レビューは要らない。不変条件・受け入れ条件・検証経路（V）の観点は変更が多いが、2 件目の外部計画レビューで確かめれば足りると担当は判断する。owner が V の観点のやり直しを要ると判断すれば、V だけを固定した新しい copy で行う。

**外部計画レビュー（2 巡目）:** Anthropic の Claude Opus 5.5、新しい session。入力は修正差分 `6f6a5499..a837e9d7` と修正後の本書、S4-3c・S4-3d の境界の節。範囲は修正差分。採否の統合は Claude Code の subagent（Anthropic、Claude Opus 5.5）。

| 指摘 | 要旨 | 採否 | 理由と反映先 |
|---|---|---|---|
| Y-1（阻害） | X-1 の直しの「`Dispose` を待たない」が、D-6 の「結果の前の例外は `Diagnostics` に入る」と S4-3a の後片付けの test を非決定にする | 採用 | D-5 を「戻るか呼び手の取消までは待つ」に改め、打ち切った時の結果を最後の点の前後で決めた。AC6 の最後の点より後の case を「塞いだまま取り消すと `Acquired`」に改め、既存の test が変更なしで通ることを足した |
| Y-2（要修正） | 最後の file の stream の `Dispose` と EOF の読みが AC6 の case から漏れる | 採用 | AC6 に最後の file の stream の `Dispose` の case と、EOF の読みを含む全ての `ReadAsync` を足した |
| Y-3（要修正） | L4 の 2 つ目の `Start` が 1 つ目に合流しうる | 採用 | AC5 (c) と L4 で、1 つ目の終わりを待ち、2 つ目の番号が違うことを確かめ、結果を番号で指す |
| Y-4（要修正） | E の期限の判定の根拠「理由が期限」の文が決まっていない | 採用 | D-4 に 2 つの期限の固定の句を書き、AC3 と AC4 (b)(c) がその句で判定する |
| Y-5（提案） | 無通信の期限の下限を request の開始から測ると弱い | 採用 | AC3 の無通信の行を、最初の bytes を即座に送って止まる fixture で、最初の bytes を受けた時刻から測る形にした |
| Y-6（提案） | 結果を置くことと `IsRunning` を下ろすことを main thread で行う範囲が無い | 採用 | D-10 に順と thread を書き、AC11 (a) で確かめる |
| Y-7（提案） | 検証の server も `Content-Length` の契約に従うことを確かめていない | 採用 | AC16 の server の test に足した |

- 再レビューの要否: Y-1 は取消と後片付けの境界（並行処理の契約）を変えたが、新しい file・公開 API・所有者・依存は足さず、S4-3a の既存の規則（結果の前の診断）へ戻す向きの変更なので、G の観点の再レビューは要らない。Y-2〜Y-7 は受け入れ条件と検証経路の詳しさを足しただけで、V の観点のやり直しも担当の判断では要らない。

**外部計画レビュー（3 巡目。最終の確かめ）:** Anthropic の Claude Opus 5.5、新しい session。入力は修正差分 `a837e9d7..b3e068ce` と修正後の本書、2 巡目の指摘の原文。範囲は修正差分と、それが触れた節。結論は「Z-1 の解消の後に凍結してよい」（Y-1 は一部、他は解消）。採否の統合は Claude Code の subagent（Anthropic、Claude Opus 5.5）。

| 指摘 | 要旨 | 採否 | 理由と反映先 |
|---|---|---|---|
| Z-1（要修正） | 取消の後の後片付けでは待ちが直ちに打ち切られ、S4-3a の取消の後片付けの test が非決定になる | 採用（案 (a)） | D-5 に、取消の後は `Dispose` の例外が `Diagnostics` に入ることを保証しないと書き、該当の test を改めることを §3 と AC6 に書いた。「変更なしで通る」を取消の無い経路に絞った |
| Z-2（提案） | AC5 (c) の待ちの条件が `IsRunning` を下ろす前に成り立ちうる | 採用 | 1 行で直せる。待ちの条件に `IsRunning` が false を足した |
| Z-3（提案） | AC6 の最後の点より後の case に、塞ぎを解いた後の観測が無い | 採用 | 1 文で直せる。AC6 の (i)(ii) に返った時点と解いた後の観測を足した |
| Z-4（提案） | AC3 の無通信の期限の起点の観測の場所が決まっていない | 採用 | 1 句で直せる。guard が同期に呼ぶ `IProgress` の test の実装で測ると書いた |

- この反映の後の確かめは未実施（最後の巡のため）。

**横断計画レビュー（S4-3b〜S4-4）:** 担当・モデルは PR のコメントに書かれていない。対象は head `ea68c35f`。S4-3b〜S4-4 の行をまたぐ観点で、個別の独立レビューや Unity の実行の代わりではない（コメントの言明）。判定は「修正・明示の後に A3 の凍結を推奨」。番号はコメントの P1-1・P1-2・P2 の 4 項・owner の裁定を、この表で W-1〜W-7 と振った。採否の統合は Claude Code の session（Anthropic、Claude Opus 5.5）。

| 指摘 | 要旨 | 採否 | 理由と反映先 |
|---|---|---|---|
| W-1（P1-1） | installer は転送の前に容量を確保して既存の install を消すので、AC3・AC5 の「`installed/` が事前と同じ」は budget に余裕のある fixture でしか成り立たない。削除を許すのか守るのかを明記し、evict の後に切れる case を足す | 採用（既存の契約を明記） | code を確かめた（`ContentInstaller.cs:92-107`、`ContentCacheStore.cs:184-232`）。13 章「古い install を消しうる」の既存の契約を変えない決定を D-13 に書き、N3 の探索、AC3 の budget の前提と budget の小さい 1 case を足した。E の AC4・AC5 は case ごとに新しい cache root で、消す対象が無い |
| W-2（P1-2） | 取得を thread pool へ移すので、S4-3c の reload の保留の前に merge した中間版でも手動の取得の途中の compile が起こる。保護を持つか、実測するか、中間版の制約と解除条件を owner が裁定する | 採用（owner の裁定 O-4 にした） | 中間版の制約として 18 章に書き、解除条件を S4-3c の D-5 の merge とする案を推奨にした（§2.9 の O-4）。保留を本書に足すと S4-3c と同じ member を 2 つの行が決めるため。§2.8 の (4) に S4-3c の E-C6 との関係を書いた |
| W-3（P2） | HTTP の 401・403 を通常の `Unavailable` にしてよい根拠を、program §4.1 の権限拒否・整合性の失敗の契約と照らして残す | 採用 | D-4 に根拠を書いた（program §4.1 の権限拒否は供給元が検出する申告と bytes の食い違いで、HTTP の 401・403 はそれに当たらない） |
| W-4（P2） | `Declared` は申告と bytes の整合で、同じ server が head と bytes を両方変えた時の真正性を保証しない。`Pinned` との信頼の境界を明記する | 採用 | D-2 に信頼の境界を書いた（13 章に書く） |
| W-5（P2） | 永久に戻らない取得元を繰り返し呼ぶ時の thread・資源の蓄積は保証外と明示する。大きな隔離は要らない | 採用 | D-5 の払う物と §2.6 の所有なしの行に足した |
| W-6（P2） | S4-3c・S4-3d との合流の境界を launcher に一本化し、S4-3d の pin による開始前の拒否の契約も含めて統合の検証へ渡す | 採用 | §2.8 に合流の判断の置き場を足した。統合の検証は後に merge する行（S4-3d の AC9・AC10）が持つ |
| W-7（owner の裁定） | O-0・O-1・O-2 は承認を推奨。O-3 は同じ Editor の中の保証に限り、別の process と S4-4b の実行中の取得を保証しない条件で承認を推奨。loopback と実の 2 台の証拠を区別する。program の merge で他の PR の移送の項目を落とさない | 採用 | D-8 と O-3 の推奨に保証の範囲を書き、§5 の検証経路に証拠の区別、§2.8 の Phase B の順に program の merge の注意を書いた。O-0〜O-2 の推奨は変えない |

- 再レビューの要否: 設計の変更は無い。D-13 は既存の契約の明記で、O-4 は中間版の制約を owner に問う項目である。新しい file・公開 API・所有者・寿命・依存も無い。AC3 に足した 1 case は既存の fixture と同じ形で作れる。G・V の観点のやり直しは、担当の判断では要らない。

**A3 凍結前レビュー:** 担当・モデルは PR のコメントに書かれていない。対象は head `496aa7bf`（base `3b79733b`）。計画レビューで Unity は実行していない。横断計画レビューを読んでいるので blind ではない（コメントの言明）。判定は「P1 の受け入れ条件を補強してから凍結を推奨」。O-0〜O-4 には異論なし。番号はコメントの P1-1〜P1-3 をそのまま使い、P2 は P2-1〜P2-3 と振った。採否の統合は Claude Code の session（Anthropic、Claude Opus 5.5）。

| 指摘 | 要旨 | 採否 | 理由と反映先 |
|---|---|---|---|
| P1-1 | D-3 の変更理由（長い正常の転送が切れない）の正の証明が無い。request の全体や最初の読みからの期限を残す誤った実装も AC3 と L1 を通る | 採用 | D-3 に期限を張る点と解く点、期限の待ちの関数の注入を書いた。AC3 に、fake の時計で chunk の間は T 未満、累計は 3T 超で `Acquired` になる正常の行を足した。E 系列は増やさない |
| P1-2 | D-8 が塞ぐ G-2 の窓（installer の lock の前）を AC5 が観測しない。lock の `Busy` に頼る誤った実装が通る | 採用 | AC5 に (d)（head の前で止めて、`IsRunning` 真と `Inspect` が通ることを同じ `eval` で読み、Play が取得の理由で `Blocked`）と (e)（D-8 の条件の純粋な関数の offline test）を足した。(b) の `eval` も送った時点の `IsRunning` を返す。L4、§3、§2.8 を合わせた。lease は足さず、O-3 も変えない |
| P1-3 | 合流の key と設定の snapshot、thread の境界が曖昧。同じ root と宣言で取得元の設定や budget を変えた `Start` が古い結果を受け取る。key と要求の設定を別々に読むと食い違う | 採用（推奨の側） | §2.1 に「取得の入力」を定め、`Start` の main thread で 1 回読んだ snapshot から key と要求を作り、`RunAsync` は読み直さないと D-10 に書いた。budget か取得元の設定が違えば `Rejected`（D-9）。AC10 (b)(d) に値を足し、(f) を足した。AC11 (a) に設定の読みの thread を足した。S4-3d の D-3a は同じ snapshot に pin を足す（§2.8） |
| P2-1 | AC3 の D-13 の case は R0 が消えなくても合格する | 採用 | budget を、対象だけなら収まり R0 との和では収まらない値にし、R0 を唯一の削除の候補にした。content の GET に届いたこと、R0 の削除、`RemovedInstalls` との一致を見る。消えない結果は fixture の不成立で不合格 |
| P2-2 | AC4 は fault ごとの回復を求めるが、L3 は (b)(c) の後に 1 回だけ取得し直す。`AlreadyInstalled` の偽陽性 | 採用 | L3 を fault ごとに新しい cache root と回復に分けた。AC4 の回復は `Acquired` だけを合格にする |
| P2-3 | N5 に D-5・Z-1 の診断の保証の縮小が無い。§1 の「`PlayEntry*.cs` は変えない」が D-8 と食い違う。L6 の参照は AC10 (e) | 採用 | N5 に足し（P1-3 の設定の変更の `Rejected` も足した）、§1 を D-8 の 1 条件と窓の 1 行の他は変えないと改め、L6 の参照を直した |

- 再レビューの要否: 新しい file・公開 API・所有者・依存は無い。internal で足すのは、HTTP の取得口の期限の待ちの関数と、`PlayEntryInterceptor` の中の純粋な関数の 2 つ。設定を読む位置（`Start`）は S4-3d が予定していた変更を先に置くもので、寿命も変えない。

**判定 C の目での点検（担当の内部の確かめ）:** Claude Code の subagent（Anthropic、Claude Opus 5.5。計画の書き手の session が起こしたので独立ではない）。入力は凍結前レビューの反映の途中の本書と base の code。凍結前レビューの指摘と重なる物を除き、判定 C が合否を決められない・検証経路が成り立たない・誤った実装が通る、の 3 種だけを探させた。9 件（阻害 1、要修正 6、提案 2）で、主な根拠は統合の担当が code で確かめた。全て採用。

| 指摘 | 要旨 | 採否 | 反映先 |
|---|---|---|---|
| F1（阻害） | thread pool への切り替えを ports で注入すると、製品の経路が main thread のまま `AcquireAsync` を呼ぶ誤った実装が AC11 を通る | 採用 | §2.8 で切り替えを注入しない固定の code にし、AC11 (a) を製品の経路で見る |
| F2 | AC5 (b) の理由の文が決まらず、D-8 の条件が無くても lock の失敗の文で `Blocked` になる（`ContentCacheStore.cs:111`） | 採用 | D-8 に固定の句、AC5 (b)(d) は句を含み lock の文を含まないこと |
| F3 | `-Only` で続けると前の試行の state の file と cache が残る。L1 は新しい cache root でない | 採用 | §5 に試行ごとの用途の名前、L1 に新しい cache root |
| F4 | L4 の Cancel が前の操作の進捗で送られうる。`ProgressJson` の欄が決まっていない | 採用 | AC2 (b) に欄と操作ごとの初期化、AC5 (c) と L4 に `operation` の照合と `stall-start` の順 |
| F5 | 止めてから観測する case で、観測の間に無通信の期限が切れると正しい実装でも落ちる。止める file の選び方が無い | 採用 | §5 に観測の成立の前提、不成立の扱い、止める file の規則 |
| F6 | AC18 が `.meta`・本書・server の test の file を許さず、文字どおりには必ず落ちる | 採用 | AC18 に許す file を書いた |
| F7 | AC6 の呼び手の thread が決まらず、main thread から呼ぶ形が試されない（`ContentInstaller.cs:105`、`ContentAcquisition.cs:308` の同期の破棄） | 採用 | AC6 に main thread から呼ぶ形を足した |
| F8 | 照会ごとの取得口の破棄を見る AC が無い | 採用 | AC3 に接続の終わりの観測 |
| F9 | `local-bad` の変える byte が `transport.json` だと AC8 (c) の期待と合わない | 採用 | P1 で content の file の 1 byte と明記 |

- 再レビューの要否: 設計の変更は無く（F1 は注入の範囲を狭めた）、受け入れ条件と検証経路を締めただけである。この反映の後のレビューは行っていない。

**A3 凍結前・再レビュー:** 担当・モデルは PR のコメントに書かれていない。対象は head `a496116d`（base `3b79733b`）で、修正差分と base の該当箇所の静的レビュー（Unity は実行していない）。前回の P1-1〜P2-3 と F1〜F9 は解消と判断し、O-0〜O-4・分割・lease を足さないことは再議論しない。判定は「局所的な補強の後に凍結を推奨」。番号は R-1〜R-5 と振った。採否の統合は Claude Code の session（Anthropic、Claude Opus 5.5）。

| 指摘 | 要旨 | 採否 | 理由と反映先 |
|---|---|---|---|
| R-1（P1） | 設定の読みを `Start` へ移すと、今 `RunAndStore` の try の中にある例外（`ContentOriginSettings.cs:49` の `GetFullPath` など）が `Start` の外へ漏れ、番号の結果が残らない。忙しい時に設定を読まない今の契約も保つ | 採用 | D-10 に順と例外の境界（忙しい時は読まずに `Rejected`、作りの例外は今回の番号の `Failed`、走っている操作は変えない）を書いた。AC10 (g) と AC14 に case を足した |
| R-2（P1） | 取消の callback は `Cancel()` を呼んだ thread で同期に走るので、取得元の callback が塞ぐ・投げると Editor の取消が止まる・例外を受ける（今の HTTP の取得口は `token.Register(_response.Dispose)`。`ContentArtifactSource.cs:118`） | 採用（推奨の側） | D-5 に、scope は取得元に自分の token を渡し、その取消を worker で行うと書いた。N3・S6・§3・AC6 に callback の case を足した。汎用の隔離の基盤は作らない |
| R-3（P2） | fake の時計を通らない合計の期限（今の `CancelAfter`）が残らないことを静的にも確かめる。`HttpClient.Timeout` は head までしか効かない | 採用 | AC3 の正常の行に、§6 の code の箇所の記述と判定 C の確認を足した |
| R-4（P2） | D-7 の「cache を読めない」は D-8 の固定の句に揃える | 採用 | D-7 を改めた。Delivery の `Busy` はそのまま |
| R-5（P2） | F8 の接続の終わりの観測は、server が先に閉じると証拠にならない | 採用 | AC3 で、keep-alive の応答と client の側からの終わりに限った |

- 再レビューの要否: 新しい file・公開 API・所有者・依存は無い。R-2 は scope の中の token の扱いで、寿命の規則は変えない。owner は、この反映の後に凍結すると決めた（§0）。

## 6. Phase B 実装結果

- 実装（§4 の順。commit は段をまとめて 4 つと、doc の補い 1 つ。実装の差分は base `3b79733b` から implementation head まで）:
  - 段 1（commit `55db14f7`）: `ContentStagingMove` を Runtime の `BuildContent/Distribution/` へ移し（internal のまま、namespace だけ変更、`.meta` の GUID は移動で保つ）、Runtime の `AssemblyInfo.cs` に `OneStarMaker.Build.Content` 向けの `InternalsVisibleTo` を足した。installer の staging → final と、`DeleteRevision` の tombstone への移動を `ContentCacheStore.MoveDirectory`（internal。既定は `ContentStagingMove.Move`）に通した。test は `ContentInstallerTests` の 5 件（一時的な失敗 k 回の後の install・削除の成功、恒久の失敗と final が現れた時に移し直さない）。
  - 段 2〜4（commit `fd8182a0`）: `HttpContentArtifactSource` の応答・無通信の期限（既定 30 秒ずつ、合計なし）、`Content-Length` の無い 200 と短い body を `TransportFailure`、状態 code を返す internal の `OpenAsync`。`ContentOrigins.Http(id, baseUri)`（照会ごとに取得口を作り、stream が取得口を所有して「stream → 取得口」の順に閉じる。head の読みの途中の切断・期限は `Unavailable`）。新しい `ContentOriginCallScope`（取得元の 5 つの呼び出しを thread pool で行い、取得元へは scope の token を渡し、呼び手の取消は scope の token の取消を thread pool に予約するだけ。stream の数を数え、全ての stream の破棄の後に取得口を破棄）。guard は呼び出しを scope に頼み、installer へ渡した content の bytes を数えて報告する。`ContentAcquisition.AcquireAsync` の `IProgress<ContentAcquisitionProgress>` の overload と `ContentAcquisitionProgress`、どの thread からでも呼べる doc。test: `HttpContentOriginTests`（AC3 の表 12 行 × 2 つ目の取得元の有無、容量の確保 → 削除 → 切断の 1 case、fake の時計の長い正常の転送、照会ごとの接続の終わり）、`ContentOriginBlockingTests`（AC6・AC7）、`ContentHttpArtifactSourceTests`（期限の下限、短い body、`Content-Length` なし、404 の 2 つの open）、`ContentAcquisitionTests`（表の 4 つ目の種類 `Http`、進捗、同期 context なしの thread pool、申告の食い違い、content fetch の配置）。`ContentOriginGuardTests` は取消の時の後片付けの 1 件の期待を D-5 のとおり改めた（Z-1）。
  - 段 5（commit `5742493a`）: `ContentOriginSettings` に `lanBaseUrl`・`Resolve`（設定の file を 1 回読む）・`Origins(root, lanBaseUrl)`（手元 → LAN、id `samplegame-lan`、`AcceptDeclared`）。`ContentAcquireLauncher` は `Start` の main thread で設定の snapshot を 1 回作り（`Application.unityVersion` の読みもここ）、合流の key（宣言・正規化した cache root・budget・手元の root・`lanBaseUrl`）と純粋な関数 `Admit` で合流・拒否・開始を決め、`Task.Run` で取得を呼び、結果の後の処理は await の後の main thread で行う。`ProgressJson`（欄 `operation`・`originId`・`deliveredBytes`・`totalBytes`）。窓に進捗の 1 行。`PlayEntryInterceptor.SelectUnlessAcquiring`（取得が走っている間は選択を呼ばずに固定の句 `Content acquisition is running` を含む理由を返す）。test は `ContentAcquireLauncherTests`（合流・拒否の表と 4 つの入力の違い、取消、snapshot、例外の境界、thread と順、進捗、LAN の URL、D-8 の純粋な関数）。
  - 段 6・7（commit `e2f99860`）: `Start-ScenarioHelper -ReadyFile -ReadyTimeoutMs` と offline test と README の 1 段落。模擬の server `tools/s43b-lan-server.ps1`（C# を `Add-Type` で載せた loopback の HTTP。control の file の出現を `FileSystemWatcher` で待つ）と `tools/s43b-lan-server.Tests.ps1`、driver `tools/s43b-lan-origin.ps1` と `ScenarioDriver.Tests.ps1` の走査の列と `-DryRun` の順の test。
  - 段 2〜4 の補い（commit `3d0626d9`）: `IContentOrigin` の doc に呼び出しの契約（5 つの呼び出しは I/O を待つ間 thread を塞がない、どの thread から呼ばれてもよい、渡す token は共通の側の物）と受け止め（thread pool で呼び取消で打ち切る、塞がれた thread と蓄積は保証の外、取得口は全ての stream の後に破棄）を書き、S4-3a の「この 2 つを打ち切れない」の文を消した。doc の comment だけの変更。
- R-3（時計を通らない期限が残らないこと）の code の箇所（implementation head の `ContentArtifactSource.cs`）: `HttpClient.Timeout` は `Timeout.InfiniteTimeSpan`（`:88`）。応答の期限は送信の前に `_wait(_responseTimeout, phase.Token)` で張り、head が来た時に `phase.Cancel()` で解く（`:125` 付近）。無通信の期限は読みごとに `_wait(_idleTimeout, read.Token)` で張り、読みが返ると解く（`:218` 付近）。待ちの関数の既定は `Task.Delay(delay, token)`（`:86`）で、internal の constructor が置き換える。今の `CancelAfter(60 秒)` は消え、`Runtime/BuildContent/` の下に `CancelAfter` は無い。
- HANDOFF との差（全て B 適応。契約・責務配置・公開 API・asmdef の参照は §3 のまま）:
  1. Editor の 3 つの呼び手（`BuildContentCoordinator`、`ContentTransportPublisher`、`ContentOriginHeadWriter`）は既に `using OneStarMaker.Runtime.BuildContent.Distribution;` を持っていたので変えていない（§3 は +1 行ずつ）。
  2. 移動の注入は installer と cache で別々に持たず、installer が持つ store の internal の `MoveDirectory` 1 つにした（installer は store を通して公開する）。
  3. `ContentOriginSettings.Origins(root)` と `ResolveRoot` は消さずに残した（§3 の外の `ContentBaseSelectionTests`・`PublishedOriginAcquireIntegrationTests` が使い、AC18 で触れない）。`Origins(root, lanBaseUrl)` と `Resolve` を足した。
  4. 進捗の行は `Describe(outcome)` に足さず、`ContentAcquireLauncher.DescribeProgress(view)` として分け、窓が走っている間に出す（`Describe` は終わった操作の結果の文で、進捗は走っている操作の値のため）。
  5. guard の constructor の取消の token は最後の省略できる引数にした（guard の単体 test の呼び出しを変えないため）。open・read の待ちは、それぞれに渡された token の取消でも打ち切る（scope は呼び出しごとの token と constructor の token の両方を見る）。`OpenArtifacts` は constructor から最初の open へ移した（thread pool で行い打ち切れるようにするため）。証拠 (i) の扱いは変えていない。`IContentOrigin` の doc の契約の文（D-5）は段 7 の後の commit（上の「実装」の段 2〜4 の補い）で書いた。
  6. 打ち切った後に返った stream と、打ち切った読みの後の stream の破棄は、新しい thread pool の task を作らず、返した取得元の thread でその場で行う（誰も待っていない。既存の `LateStreamWhoseDisposeThrows_AfterCancel_DoesNotEscape` が変更なしで決定的に通る）。待つ破棄（installer の `using` と結果作り）は thread pool で行い、戻るか呼び手の取消まで待つ。
  7. AC3 の期限の 2 行の置き場: 応答の期限の行は head の照会で止め（段 1 の `Unavailable`）、下限を取得を始める前に測った時刻から見る。無通信の期限の行は content の body で止め、下限を同期の `IProgress` が初めて 0 より大きい bytes を受けた時刻から見る。各行で短くするのは測る期限だけにした（両方を 0.5 秒にした初回の run で、loopback でも最初の request の応答の head が 0.5 秒を超え、`IdleTimeout` の行が `HTTP response headers timed out` の `Target:Unavailable` になった）。
  8. AC3 の「revision の照会の 404」の行は pin の要求で、LAN の取得元の head も 404 にした（head が同じ revision を指すと照会は head で答え、`transport.json` の取得の 404（表の段 3 の取得の列、`Unreachable`）を測ってしまう。初回の run の観測は `Fetch:Unreachable`）。
  9. `ContentHttpArtifactSourceTests` の private の loopback の server を消し、共有の `LoopbackHttpServer`（`ContentOriginTestSupport`）へ移した。`ContentOriginTestSupport` は 279 → 753 行で、§3 の予想（約 380）を超え 500 を超えた。中身は HTTP の種類の共有の server・fault・手で進める時計・塞ぐ取得元で、どれも取得元の test の fake という 1 つの変更理由の test の道具であり、AC18 が新しい file を許さないので分けていない。
  10. 模擬の server は 1 つの接続で 1 つの request に答えて閉じる（`Connection: close`）。照会ごとの接続の終わり（F8）は offline の keep-alive の server で見るので、E の server は keep-alive を持たない。
  11. 合流は番号を消費しない（`Start` は走っている操作の番号を返す）。新しい操作を始める時に `ProgressJson` の番号を変え bytes を 0 に戻す。
  12. 環境: この worktree は git LFS の object を持っておらず、NuGet の DLL が pointer のままで最初の batch が compile できなかった（`git lfs pull --include="unity/**"` で取った）。途中で切れた run が Burst の hash cache（`unity/Library/BurstCache/JIT/Hashes/` の 2 file、16 bytes 未満）を壊し、`PublishedOriginAcquireIntegrationTests` が Burst の `Failed to find entry-points` のログで落ちた。その 2 file だけを消して単独で再実行し 1 件 Passed（Unity は自然に終了）。
- 実行した test（B の起点 filter。結果の XML は scratch にあり、evidence bundle は未生成）:
  - Unity EditMode、`-Filter` は §5 の起点 filter の 5 つを `|` でつないだ 1 本: 444 件、passed 437、failed 1（上の 12 の Burst のログ）、skipped 6（`ContentOriginBlockingTests` の main thread の形を破棄の case だけで走らせるための `Assert.Ignore`）。その 1 件の単独の再実行は 1 件 Passed。この filter の run の 2 回（直前の run を含む）は XML の後に Unity が終わらず（既知の native の終了 stall。thread 1 本で CPU 時間だけ増加）、Harness README の停止規則のとおり command line（この worktree の project）・親（その run の `run-tests.ps1` の pwsh）・作成時刻を確かめて CIM の `Terminate` で止めた（2026-11-29 13:46 JST、PID 41468 と 22004）。強制終了した取得は成功の証拠に数えない。
  - pwsh: `tools/Harness/tests/Scenario.Tests.ps1` 25 件 0 失敗、`tools/Harness/Tests/ScenarioDriver.Tests.ps1` 16 件 0 失敗、`tools/s43b-lan-server.Tests.ps1` 4 件 0 失敗。
  - 機械: `tools/contract-audit.ps1` errors 0・warnings 0、`tools/docs-audit.ps1` 違反なし（警告 2 件は他の HANDOFF の既存の物）。新規・編集した `.cs` は全て先頭が `#nullable enable` で `record` を使っていない。AC13: 差分に `Runtime/ContentResolution/`・`Runtime/AssetManagement/`・`Runtime/SceneSystem/`・`Runtime/Bootstrap/` の file は無く、`ContentSourceKind`・`ContentAcceptanceBasis` は変えていない。AC18: 差分の file は §3 の file、その `.meta`、本書、`tools/s43b-lan-server.Tests.ps1` だけ。
  - 全 EditMode 回帰（AC17）: implementation head `3d0626d9` で 1 回（`pwsh tools/run-tests.ps1`、filter なし）: XML の total 2825、passed 2759、failed 0、inconclusive 25、skipped 41、root result `Skipped:Ignored`、step.json は `failed`（理由は Inconclusive と root result）。inconclusive の 25 件は全て `SampleGame.Tests.Rendering.Vfx` の `-nographics` の物（AC17 の既知の受容 (2)）で、failed は 0 件なので受容 (1) の再実行は要らない。Unity は XML の後に自然に終了した（stall なし）。doc の補いの前の `e2f99860` でも 1 回走らせ、同じ件数・同じ 25 件だった。
- 未実行: E 系列（L1〜L6。B の後の動作確認と Phase C の実行担当）。Editor の窓での compile 確認はしていない（batch の compile は通った）。
- implementation head commit: §0 の欄を正とする。
- Phase B 担当・モデル・ベンダー: Claude Code の session（Anthropic、Claude Opus 5.5）。

### 動作確認

- 対象 head: implementation head `3d0626d97349c1b87169b970760d78bfbc738ab6`（driver は B の記録 commit `987537a8` の worktree から実行。implementation head からの差分は本書だけ）。
- 条件ごとの実行担当・環境・実行したコマンド: E 系列の全 case（S0・P1・L1〜L6・Cleanup）を B 以外の実行担当（Claude Code の別 session。Anthropic、Claude Opus 5.5）が 2026-11-29 に 1 回通した。この PC、Unity 6000.6.9f1、検証用の checkout X・Y は基盤が新しく作った `osm-v\s43b-X`・`osm-v\s43b-Y`（HEAD は implementation head）。コマンド: `pwsh -NoProfile -File tools/s43b-lan-origin.ps1 -RunId oc1 -Commit 3d0626d97349c1b87169b970760d78bfbc738ab6`（`-Only` の続きなし、試行は全 case 1 回）。driver の exit 0、全 case の `case-end` の `base` は `ok`、`quarantine` の行なし、各 case の `restore` は `gitStatusSame`・`headSame`・`indexClean` が true。Editor（case ごとに 1 つ）と batch（P1）と模擬の server（8 個）は全て `signaled` true・`forced` false。終了コードは server の 1 つ（D3）を除き 0。`helper-ready` は 8 個とも `ready`（`Start-ScenarioHelper -ReadyFile` の初めての実の使い方。§5 の未知の操作経路の (1)）。
- 生の観測（出力、事前・事後の観測。合否は書かない）と保存先・状態:
  - P1: batch の終了コード 0。`last-result.json` の revision `20261129T065210421Z-684d8ae3…`、manifestSha256 `ea87f6b2…3407`、head は同じ組。`transport.json` の `files` は 253 個、大きさの和 6549009。止める file（driver の選択）は `06665d9e….cf`（93904 bytes）、L2 で切る file は `0b07cb85….cf`（576604 bytes）。
  - L1: 進捗の読み `True|0|{operation 1, samplegame-lan, deliveredBytes 107576, totalBytes 6549009}`（07:10:05.499Z）。止まっている間の読む `eval` は `6000.6.9f1` を返した（07:10:06.366Z）。server の記録は `stall-start` 07:10:05.292Z → `released` 07:10:06.373Z、間に `closed` なし。結果 `Acquired`、`targetOrigin`・`bytesOrigin` `samplegame-lan`、`digestAuthority` `Declared`、revision と digest は P1 と同じ。試行は「Target 手元 NotFound、Target LAN Target、Fetch 手元 NotFound、Fetch LAN Installed」の順。選んだ base の記録は同じ組。Play: `isPlaying` True、`Title` の load の記録は同じ revision・digest、`ContentDirectory`、`registered-content-directory`、`VerifiedDigest`。入口の record の `record.state` は `StartupFailed`（`exceptionCount` 1、`firstFailure` は `ArgumentOutOfRangeException`。Editor の log の stack は `UnityEditor.Search.SearchDatabase.GetDefaultSearchDatabase` ← `SearchInit.IndexationOnStartup` ← `EditorApplication.Internal_CallDelayFunctions`。新しく作った checkout の Library の Editor）。§2.4 の AC1 の欄にはこの record の状態は無い。cache は前 `installed` 空 → 後 R0 1 件、`staging` 空。
  - L2: 切断の試行は `NotFound`、LAN の Fetch は `Unreachable`（`HTTP response body ended after 65536 of 576604 bytes (Content-Length).`）。server の `closed` 07:12:40.510Z、`finishedUtc` 07:12:40.547Z。cache の前と切断の後は `installed`・`staging` とも空。program を外した 2 回目は `Acquired`（LAN から Installed）、cache は R0 1 件・`staging` 空。
  - L3: (b) `stall-start`（`transport.json`、head の前）07:13:36.695Z、`finishedUtc` 07:14:06.822Z、`NotFound`、LAN の Fetch `Unreachable`（`HTTP response headers timed out after 00:00:30.`）。(c) `stall-start`（content の body、65536 bytes）07:14:17.853Z、`finishedUtc` 07:14:47.884Z、`NotFound`、LAN の Fetch `Unreachable`（`HTTP response body idle timed out after 00:00:30 (65536 of 93904 bytes).`）。fault の後の cache はどちらも空、`staging` 空。回復の取得は 2 回とも `Acquired`（LAN から Installed、`AlreadyInstalled` ではない）。server の 2 つの止めた接続の `closed` は、両方とも server の stop の時（07:14:57.267Z）に記録された。
  - L4 (d): 準備の取得 `Acquired`、`playRevision` R0、cache R0 1 件。head の前で止まる program の取得（番号 2）の間、server の head の `stall-start` 07:15:52.481Z の後に送った 1 つの `eval` の応答は `True|ok|07:15:54.295Z`（`IsRunning`、`Inspect()`、時刻。`ProgressJson` は返していない）。入口の record は `Blocked`、rule `NoVerifiedCandidate`、理由は `No verified installed content for 'spring-full'. Content acquisition is running; cancel it or wait until it finishes, then press Play again.`（`Content cache lock is unavailable` を含まない）、`isPlaying` False。取得 2 は `NotFound`、LAN の Target `Unavailable`（`Head cannot be read: HTTP response headers timed out after 00:00:30.`）、`finishedUtc` 07:16:24.203Z。
  - L4 (a)(b): 取得（番号 3）の進捗の読み `True|2|{operation 3, samplegame-lan, 107576, 6549009}`（07:16:29.005Z）。server の `stall-start` 07:16:28.548Z。`Inspect()` の `eval` の応答は `failed|07:16:29.775Z|Content cache lock is unavailable.`（例外の message だけで、失敗の code は記録していない。D2）。Play を送る `eval` の応答は `True|07:16:30.628Z`（`IsRunning` と時刻）。入口の record は `Blocked`、理由は (d) と同じ文、`isPlaying` False。取得 3 は `NotFound`、LAN の Fetch `Unreachable`（無通信の期限）、`finishedUtc` 07:16:58.599Z。
  - L4 (c): `Start` は番号 4（1 つ目は 3）。進捗の読み `True|3|{operation 4, samplegame-lan, 107576, 6549009}`（07:17:04.881Z）。server の 2 つ目の `stall-start` 07:17:04.340Z。Cancel を送った時刻（Editor の側）07:17:05.874Z、結果は番号 4 で `Canceled`（LAN の Fetch `Canceled while installing.`）、`finishedUtc` 07:17:05.974Z。その後の `Inspect()` は `ok`。cache の case の前と後は `installed`・`staging` とも空。止めた接続の `closed` は server の stop の時（07:17:08.974Z）。
  - L5: (a) `IntegrityFailure`、LAN の Fetch `Integrity`（`content/044a2c5c….cf digest differs from the manifest`）、cache 空。(c) `Acquired`、`targetOrigin` `samplegame-local-publish`、`bytesOrigin` `samplegame-lan`、手元の Fetch `Integrity`、LAN の Fetch `Installed`、cache R0 1 件・`staging` 空。
  - L6: 2 つの `Start` は両方とも番号 1（2 つ目の前の読みは `True|0|{operation 1, …, 107576, …}`）。`stall-start` 07:19:01.212Z → `released` 07:19:03.238Z。結果 `Acquired`（LAN）。server の記録で content の 253 個の path は各 1 回の request（止めた file は `stall-start`・`released`・`completed` の 1 つの request）。`transport.json` は 2 回（L1 の 1 回の取得と同じ回数）。
  - 保存先・状態: 基盤の run の root（driver のある worktree の `TestResults/scenario/s43b/oc1/` の `driver.jsonl`・`base/`・`evidence/`）。未保存（ローカルの作業 directory にだけあり、Artifact Storage への保存・引渡しはしていない）。Cleanup が外部 root（cache、fixture、server の状態の directory）を消したので、server の `requests.jsonl` は `evidence/` の写しだけが残る。
- 検証経路の期待と違う観測と、B への差し戻し（3 件。B へ戻す）:
  - D1（§5 の観測の成立 F5）: F5 は「server を止めてから観測する case（L1、L4 の (a)(b)(d)、L6）では、観測の `eval` が同じ応答で `IsRunning` と `ProgressJson` の `operation` を返し、記録に残す」。L4 の観測の `eval` は、(a) の `Inspect()` が `IsRunning` も `operation` も返さず、(b) の Play と (d) の Inspect・Play は `IsRunning` だけを返し `operation` を返さない（L1 と L6 の進捗の読みは両方を返す）。driver の `$inspectTemplate`・`$runningPlay`・`$runningInspectPlayTemplate`。
  - D2（AC5 (a) の観測）: AC5 (a) は `Inspect()` が `Busy` で失敗すること。driver の `$inspectTemplate` は例外の message だけを残し、message `Content cache lock is unavailable.` は `ContentCacheStore` の `Busy` と `LockUnavailable` の両方に使われる（`ContentCacheStore.cs:115-120`）ので、残した記録から失敗の code を読めない。
  - D3（§5 の server の形）: §5 は server が `stop` の file で終わる時の終了コードを 0 とする。L4 の 2 つ目の server（`lan-b`、PID 33520。(a)(b) と (c) の止めた接続を持った）は `signaled` true・`forced` false・`exitCode` 1。同じ case の `lan-d`（head の前の止めた接続を持った）と他の 6 個は 0。server の標準出力・標準誤差は記録に無く、状態の directory は Cleanup で消えたので、終了コード 1 の理由は残っていない。
  - 原因の調査と再実行はしていない。
- `未実施` の条件と理由・担当: なし。

### 動作確認からの差し戻し（1 巡目）

- 入力: 動作確認の記録 commit `e3fad274`（implementation head `3d0626d9`）。差し戻しは上の D1〜D3。3 件とも B 適応（検証の道具の driver と模擬の server だけを直し、製品の code・契約・責務配置・公開 API・asmdef の参照と、§5 の server の形・終了コード・記録の欄は変えない）。
- 実装（commit `87c0cd4f`。差分は `tools/s43b-lan-origin.ps1`、`tools/s43b-lan-server.ps1`、`tools/s43b-lan-server.Tests.ps1` だけ）:
  - D1: L4 の観測の 3 つの `eval`（`$inspectTemplate`、`$runningInspectPlayTemplate`、`$runningPlay`）は、観測の操作（Inspect・Play）の前に `IsRunning` と `ProgressJson`（改行を除く）を読み、同じ応答の先頭に返す。応答の形: Inspect は `<IsRunning>|<ProgressJson>|<Inspect>|<時刻>`、(d) の Inspect と Play は同じ形、(b) の Play は `<IsRunning>|<ProgressJson>|<時刻>`。L4 (c) の Cancel の後の Inspect も同じ template なので同じ形になる。
  - D2: Inspect の結果は `ok` か `failed:<code>:<message>`。`ContentDeliveryException` は `Code`（`Busy`・`LockUnavailable` 等）を、他の例外は型の完全名を `<code>` に置く。
  - D3: offline で再現した経路（L4 の run の終了コード 1 の原因と推定する物）は、driver の `Stop-LanServer` が `stop` を書いた直後に `requests.jsonl` を写す間（基盤の `-Path` の写しは `File.ReadAllBytes` で、書きを拒んで開く）に、server が止めた応答の `closed` を書こうとして共有違反の `IOException` になり、`Serve` の catch の中の 2 回目の記録も同じ例外で task が失敗し、`Run` の `Task.WaitAll` が例外を投げて pwsh の終了コードが 1 になったこと。`lan-b` は止めた応答を 2 つ持ち、stop の時の書きが `lan-d`（1 つ）より多かった。書きを拒む読み手を `requests.jsonl` に置いたまま stop を書く offline の再現で、直す前の server は終了コード 1 と同じ共有違反の message を出した（L4 の run の記録には標準誤差が無いので、この経路だったことの直接の観測ではない）。直し: server は記録を読み・書きの共有を許して追記し、開けない時は標準誤差へ出して例外を出さない。driver の 2 つの読み手（`Wait-ServerEvent` の Editor の読む `eval` と、`Stop-LanServer` の証拠の写し）は読み・書きの共有を許して開く（写しは読んだ bytes を `Save-Evidence -Content` で渡す）。server の doc に読み手の開き方を足した。
  - test: `tools/s43b-lan-server.Tests.ps1` に 2 件（stop の間に `FileShare.ReadWrite` の読み手を置くと終了コード 0 で `closed` も残る、`FileShare.Read` の読み手を置いても終了コード 0）。直す前の server でこの 2 件を走らせると `FileShare.Read` の件が終了コード 1 で失敗した。3 つの `eval` の body と読む `eval` の body は、型を真似た stub と合わせて C# として compile し、応答の形を確かめた（Unity は起動していない）。
- 実行した test: pwsh の `tools/Harness/tests/Scenario.Tests.ps1` 25 件 0 失敗、`tools/Harness/Tests/ScenarioDriver.Tests.ps1` 16 件 0 失敗（s43b の `-DryRun` の順を含む）、`tools/s43b-lan-server.Tests.ps1` 6 件 0 失敗。`tools/contract-audit.ps1` 違反なし、`tools/docs-audit.ps1` 違反なし（警告 2 件は他の HANDOFF の既存の物）。Unity の EditMode の test は走らせていない（`3d0626d9` からの差分は上の 3 つの pwsh の file と本書だけで、`unity/` の下の file は無い）。
- 未実行: E 系列（次の動作確認の再実行）。
- Phase B 担当・モデル・ベンダー: Claude Code の session（Anthropic、Claude Opus 5.5）。

### 動作確認（再実行。差し戻し 1 巡目の後）

- 対象 head: implementation head `87c0cd4f55adbaa2c5f4ad78d352d99ec0f623b1`（driver は B の記録 commit `dd22e747` の worktree から実行。implementation head からの差分は本書だけ）。
- 条件ごとの実行担当・環境・実行したコマンド: E 系列の全 case（S0・P1・L1〜L6・Cleanup）を B 以外の実行担当（Claude Code の別 session。Anthropic、Claude Opus 5.5）が 2026-11-29 に 1 回通した。この PC、Unity 6000.6.9f1、検証用の checkout X・Y は前回の `osm-v\s43b-X`・`osm-v\s43b-Y` を基盤が使い回し、implementation head に合わせた（各 case の `case-start` の `head` は `87c0cd4f`）。コマンド: `pwsh -NoProfile -File tools/s43b-lan-origin.ps1 -RunId oc2 -Commit 87c0cd4f55adbaa2c5f4ad78d352d99ec0f623b1`（`-Only` の続きなし、試行は全 case 1 回）。その前の `-DryRun`（RunId `oc2dry`）は、checkout がまだ対象の commit に無いので基盤が「checkout を作らず HEAD を切り替えない」と出して何も走らせなかった（`-DryRun` は §5 の手順の外の任意の確かめ）。driver の exit 0、全 case の `case-end` の `base` は `ok`、`failure` は空、`quarantine` の行なし、各 case の `restore` は `gitStatusSame`・`headSame`・`indexClean` が true。Editor（case ごとに 1 つ）と batch（P1）と模擬の server（8 個）は全て `signaled` true・`forced` false・`exitCode` 0。`helper-ready` は 8 個とも `ready`。
- 生の観測（出力、事前・事後の観測。合否は書かない）と保存先・状態:
  - P1: batch の終了コード 0。`last-result.json` の revision `20261129T083555810Z-ec329854…`、manifestSha256 `4710846b…298a`、head は同じ組。`transport.json` の `files` は 253 個、大きさの和 6549009。止める file は `06665d9e….cf`（93904 bytes）、L2 で切る file は `0b07cb85….cf`（576604 bytes）。
  - S0: Y の `unity/UserSettings/OSMContentBaseSelection.json` は S0 の前から有り、`entries` は前回の run `oc1` の cache root の 7 件（`S0-selection-before.json`）。S0 は記録を写すだけで消さない（driver の S0 の body）。
  - L1: 進捗の読み `True|0|{operation 1, samplegame-lan, deliveredBytes 107576, totalBytes 6549009}`（08:37:17.142Z）。止まっている間の読む `eval` は `6000.6.9f1`（08:37:17.964Z）。server の記録は `stall-start` 08:37:16.802Z → `released` 08:37:17.971Z、間に `closed` なし。結果 `Acquired`、`targetOrigin`・`bytesOrigin` `samplegame-lan`、`digestAuthority` `Declared`、revision と digest は P1 と同じ。試行は「Target 手元 NotFound、Target LAN Target、Fetch 手元 NotFound、Fetch LAN Installed」の順。選んだ base の記録は `oc1` の 7 件に、この run の cache root の 1 件（同じ組、`selectedUtc` 08:37:21.477Z）を足した 8 件。Play: `isPlaying` True、`Title` の load の記録は同じ revision・digest、`ContentDirectory`、`registered-content-directory`、`VerifiedDigest`。入口の record は action `Intervene`、rule `BuiltRoute`、`record.state` `EnteredPlay`、`exceptionCount` 0。cache は前 `installed` 空 → 後 R0 1 件、`staging` 空。
  - L2: 切断の試行は `NotFound`、LAN の Fetch は `Unreachable`（`TransportFailure: HTTP response body ended after 65536 of 576604 bytes (Content-Length).`）。server の `closed` 08:39:56.728Z、`finishedUtc` 08:39:56.832Z。cache の前と切断の後は `installed`・`staging` とも空。program を外した 2 回目は `Acquired`（LAN から Installed）、cache は R0 1 件・`staging` 空。
  - L3: (b) `stall-start`（`transport.json`、head の前）08:40:52.966Z、`finishedUtc` 08:41:23.043Z、`NotFound`、LAN の Fetch `Unreachable`（`HTTP response headers timed out after 00:00:30.`）。(c) `stall-start`（content の body、65536 bytes）08:41:35.242Z、`finishedUtc` 08:42:05.350Z、`NotFound`、LAN の Fetch `Unreachable`（`TransportFailure: HTTP response body idle timed out after 00:00:30 (65536 of 93904 bytes).`）。fault の後の cache はどちらも空、`staging` 空。回復の取得は 2 回とも `Acquired`（LAN から Installed、`AlreadyInstalled` ではない）。2 つの止めた接続の `closed` は両方とも 08:42:14.997Z（server の stop の時）。
  - L4 (d): 準備の取得（番号 1）`Acquired`、`playRevision` R0、cache R0 1 件。head の前で止まる program の取得（番号 2）の間、server の head の `stall-start` 08:43:11.267Z の後に送った 1 つの `eval` の応答は `True|{operation 2, originId "", deliveredBytes 0, totalBytes 0}|ok|08:43:13.177Z`（`IsRunning`、`ProgressJson`、`Inspect()`、時刻）。入口の record は `Blocked`、rule `NoVerifiedCandidate`、理由は `No verified installed content for 'spring-full'. Content acquisition is running; cancel it or wait until it finishes, then press Play again.`（`Content cache lock is unavailable` を含まない）、`isPlaying` False。取得 2 は `NotFound`、LAN の Target `Unavailable`（`Head cannot be read: HTTP response headers timed out after 00:00:30.`）、`finishedUtc` 08:43:43.171Z。lan-d の記録に `closed` なし。
  - L4 (a)(b): 取得（番号 3。`Start` の前の読みは `False|2|{operation 2, …}`）の進捗の読み `True|2|{operation 3, samplegame-lan, 107576, 6549009}`（08:43:48.177Z）。server の `stall-start` 08:43:47.703Z。`Inspect()` の `eval` の応答は `True|{operation 3, samplegame-lan, 107576, 6549009}|failed:Busy:Content cache lock is unavailable.|08:43:48.968Z`。Play を送る `eval` の応答は `True|{operation 3, samplegame-lan, 107576, 6549009}|08:43:49.846Z`。入口の record は `Blocked`、理由は (d) と同じ文、`isPlaying` False。取得 3 は `NotFound`、LAN の Fetch `Unreachable`（無通信の期限）、`finishedUtc` 08:44:17.795Z。
  - L4 (c): `Start` は番号 4（前の読みは `False|3|{operation 3, …}`）。進捗の読み `True|3|{operation 4, samplegame-lan, 107576, 6549009}`（08:44:23.708Z）。server の 2 つ目の `stall-start` 08:44:23.174Z。Cancel を送った時刻（Editor の側）08:44:24.596Z、結果は番号 4 で `Canceled`（LAN の Fetch `Canceled while installing.`）、`finishedUtc` 08:44:24.677Z。その後の `Inspect()` の応答は `False|{operation 4, samplegame-lan, 107576, 6549009}|ok|08:44:27.487Z`。cache の case の前と後は `installed`・`staging` とも空。lan-b の 2 つの止めた接続の `closed` は両方とも 08:44:27.571Z（server の stop の時）。lan-b（PID 10152）と lan-d（PID 36476）の終了コードは 0。
  - L5: (a) `IntegrityFailure`、LAN の Fetch `Integrity`（`IntegrityMismatch: Installed file failed size or digest validation. (delivered bytes: content/044a2c5c…`）、cache 空。(c) `Acquired`、`targetOrigin` `samplegame-local-publish`、`bytesOrigin` `samplegame-lan`、手元の Fetch `Integrity`、LAN の Fetch `Installed`、cache R0 1 件・`staging` 空。
  - L6: 2 つの `Start` は両方とも番号 1（2 つ目の前の読みは `True|0|{operation 1, …, 107576, …}`、08:46:30.563Z）。`stall-start` 08:46:29.313Z → `released` 08:46:31.400Z、間に `closed` なし。結果 `Acquired`（LAN）。server の記録で content の 253 個の path は各 1 回の request（止めた file は `stall-start`・`released`・`completed` の 1 つの request）。`transport.json` は 2 回（L1 と同じ回数）。
  - 保存先・状態: 基盤の run の root（driver のある worktree の `TestResults/scenario/s43b/oc2/` の `driver.jsonl`・`base/`・`evidence/`）。未保存（ローカルの作業 directory にだけあり、Artifact Storage への保存・引渡しはしていない）。Cleanup が外部 root を消したので、server の `requests.jsonl` は `evidence/` の写しだけが残る。
- 1 巡目の差し戻し（D1〜D3）の直しが出たか: D1 は L4 の観測の `eval`（(a) の Inspect、(b) の Play、(d) の Inspect と Play、(c) の後の Inspect）が全て応答の先頭に `IsRunning|ProgressJson` を返した。D2 は Inspect の応答が `failed:Busy:Content cache lock is unavailable.` と `ok`。D3 は L4 の 2 つの server を含む 8 個の server の終了コードが全て 0。
- 検証経路の期待と違う観測と、B への差し戻し（1 件。B へ戻す）:
  - D4（§5 の S0 の操作）: §5 の表の S0 は「選んだ base の記録の初期化」を操作に持つ。driver の S0 は Y の `OSMContentBaseSelection.json` を証拠に写すだけで初期化しないので、使い回した checkout Y では前回の run `oc1` の 7 件が残り、L1 の後の記録は 8 件だった（L1 の cache root の 1 件は同じ組）。前回の動作確認は新しく作った Y だったので記録が無く、この差は出なかった。
  - 原因の調査と再実行はしていない。
- `未実施` の条件と理由・担当: なし。
- 動作確認の実行担当・モデル・ベンダー: Claude Code の session（Anthropic、Claude Opus 5.5）。

### 動作確認からの差し戻し（2 巡目）

- 入力: 動作確認（再実行）の記録 commit `3f7ec8ff`（implementation head `87c0cd4f`）。差し戻しは上の D4。B 適応（driver と driver の test だけを直し、製品の code・契約・責務配置・公開 API・asmdef の参照・基盤と、§5 の case の列・観測・記録の欄は変えない）。
- 実装（commit `eef3c0f9`。差分は `tools/s43b-lan-origin.ps1` と `tools/Harness/tests/ScenarioDriver.Tests.ps1` だけ）:
  - D4: S0 は、Y に選んだ base の記録があれば、写しを証拠 `S0-selection-before.json` に残して、Y に何も書かずに止まる（実行の担当が checkout の外へ退避して新しい RunId で走らせ直す）。同じ S0 の Variant の選択の扱い（§5 の「空にする」を、あれば止まる前提の確かめとして行う既存の形）と同じにし、2 つが揃って有れば 1 つの文で両方を挙げる。§5 の「初期化」をこの形にした理由: 記録は Editor が取得の後に書き足す file で、基盤の管理する file（`Set-ScenarioFile`）は書いた後に変わった file の戻しと続きの実行を拒む（`ScenarioRun.psm1` の `Restore-ScenarioManagedFiles`・`Assert-ScenarioManagedFilesUnchanged`）ので、空の記録を管理する file として書くと Cleanup が止まる。driver の走査（`Get-DriverScanFindings`）は driver に削除と移動の code を許さない。基盤に「製品が書き足す管理する file」を足す案は §3 に無い file（`ScenarioRun.psm1`）を要るので採らなかった。
  - test: `ScenarioDriver.Tests.ps1` に 1 件（`-DryRun` で、Y に記録がある時、S0 の `case-end` が失敗で記録の path を挙げ、L1 以降が走らず、記録の bytes が変わらず、Delivery の設定を書かない）。直す前の driver でこの件を走らせると失敗した。
- 実行した test: pwsh の `tools/Harness/tests/Scenario.Tests.ps1` 25 件 0 失敗、`tools/Harness/Tests/ScenarioDriver.Tests.ps1` 17 件 0 失敗（s43b の `-DryRun` の順を含む）、`tools/s43b-lan-server.Tests.ps1` 6 件 0 失敗。`tools/contract-audit.ps1` 違反なし、`tools/docs-audit.ps1` 違反なし（警告 2 件は他の HANDOFF の既存の物）。Unity の EditMode の test は走らせていない（`87c0cd4f` からの差分は上の 2 つの pwsh の file と本書だけで、`unity/` の下の file は無い）。
- 動作確認の再実行への注意: 使い回す checkout Y（`osm-v\s43b-Y`）には run `oc1`・`oc2` の記録が残っており、このままでは S0 で止まる。
- 未実行: E 系列（次の動作確認の再実行）。
- Phase B 担当・モデル・ベンダー: Claude Code の session（Anthropic、Claude Opus 5.5）。

### 動作確認（再実行。差し戻し 2 巡目の後）

- 対象 head: implementation head `eef3c0f9934803367e4bccb842fd9e254f553a1c`（driver は B の記録 commit `eae8552b` の worktree から実行。implementation head からの差分は本書だけ）。
- 条件ごとの実行担当・環境・実行したコマンド: E 系列の全 case（S0・P1・L1〜L6・Cleanup）を B 以外の実行担当（Claude Code の別 session。Anthropic、Claude Opus 5.5）が 2026-11-29 に 1 回通した。この PC、Unity 6000.6.9f1、検証用の checkout X・Y は前回までの `osm-v\s43b-X`・`osm-v\s43b-Y` を基盤が使い回し、implementation head に合わせた（各 case の `case-start` の `head` は `eef3c0f9`）。走らせる前に、Y の `unity/UserSettings/OSMContentBaseSelection.json`（run `oc1`・`oc2` の記録）を checkout の外（実行担当の作業 directory）へ移した。コマンド: `pwsh -NoProfile -File tools/s43b-lan-origin.ps1 -RunId oc3 -Commit eef3c0f9934803367e4bccb842fd9e254f553a1c`（`-Only` の続きなし、試行は全 case 1 回）。driver の exit 0、全 case の `case-end` の `base` は `ok`、`failure` は空、`quarantine` の行なし、各 case の `restore` は `gitStatusSame`・`headSame`・`indexClean` が true。Editor（case ごとに 1 つ）と模擬の server（8 個）は全て `signaled` true・`forced` false・`exitCode` 0。`helper-ready` は 8 個とも `ready`。batch（P1）は下の P1 のとおり実行担当が止めた。
- 生の観測（出力、事前・事後の観測。合否は書かない）と保存先・状態:
  - S0: Y に選んだ base の記録が無い状態で走り、S0 は止まらず、`OSMContentDelivery.json`・`OSMContentOrigin.json` を管理する file として書いた（`S0-selection-before.json` の証拠は無い）。
  - P1: batch（PID 42872、09:02:31Z 起動）の log は `[SampleGameContentBatch] published …\20261129T090254124Z-60ade0e3…` の行を出し、最後の行（09:03:31Z 頃、`MemoryLeaks` の後の `~StackAllocator(ALLOC_TEMP_MAIN) m_LastAlloc not NULL`）の後も process が終わらなかった（thread 1 本、CPU 時間だけ増加。前回の P1 は約 1.5 分で終わった）。Harness README の停止規則の確かめ（command line は X の project、作成時刻は driver の pwsh の起動 09:02:25Z の後、PID は `driver.jsonl` の P1 の `batch-start` の `pid`、親はこの run の driver の pwsh）の後、09:21:04.995Z に CIM の `Terminate`（Reason 1）で止めた。`process-exit` は `signaled` true・`exitCode` 1・`forced` false（1 は止めた時に渡した Reason で、Unity の終了コードではない。`forced` は基盤の `-KillOnTimeout` の時だけ立つ）。この batch は強制終了の取得で、P1 の batch の自然な終了コードは取れていない。原因の調査はしていない。`last-result.json` は `exitCode` 0、revision `20261129T090254124Z-60ade0e3…`、manifestSha256 `3aa7efb4…04f7`、head は同じ組。`transport.json` の `files` は 253 個、大きさの和 6549009。止める file は `06665d9e….cf`（93904 bytes）、L2 で切る file は `0b07cb85….cf`（576604 bytes）、`lan-tamper`・`local-bad` で変えた file は `044a2c5c….cf`。
  - L1: 進捗の読み `True|0|{operation 1, samplegame-lan, deliveredBytes 107576, totalBytes 6549009}`（09:21:49.590Z）。止まっている間の読む `eval` は `6000.6.9f1`（09:21:50.410Z）。server の記録は `stall-start` 09:21:49.155Z → `released` 09:21:50.417Z、間に `closed` なし。結果 `Acquired`、`targetOrigin`・`bytesOrigin` `samplegame-lan`、`digestAuthority` `Declared`、revision と digest は P1 と同じ。試行は「Target 手元 NotFound、Target LAN Target、Fetch 手元 NotFound、Fetch LAN Installed」の順。選んだ base の記録は 1 件（この run の L1 の cache root、同じ組、`selectedUtc` 09:21:53.820Z）。Play: `isPlaying` True、`Title` の load の記録は同じ revision・digest、`ContentDirectory`、`registered-content-directory`、`VerifiedDigest`。入口の record は action `Intervene`、rule `BuiltRoute`、`record.state` `EnteredPlay`、`exceptionCount` 0。cache は前 `installed` 空 → 後 R0 1 件、`staging` 空。
  - L2: 切断の試行は `NotFound`、LAN の Fetch は `Unreachable`（`TransportFailure: HTTP response body ended after 65536 of 576604 bytes (Content-Length).`）。server の `closed` 09:24:22.238Z、`finishedUtc` 09:24:22.311Z。cache の前と切断の後は `installed`・`staging` とも空。program を外した 2 回目は `Acquired`（LAN から Installed）、cache は R0 1 件・`staging` 空。
  - L3: (b) `stall-start`（`transport.json`、head の前）09:25:17.663Z、`finishedUtc` 09:25:47.768Z、`NotFound`、LAN の Fetch `Unreachable`（`HTTP response headers timed out after 00:00:30.`）。(c) `stall-start`（content の body、65536 bytes）09:25:59.567Z、`finishedUtc` 09:26:29.612Z、`NotFound`、LAN の Fetch `Unreachable`（`TransportFailure: HTTP response body idle timed out after 00:00:30 (65536 of 93904 bytes).`）。fault の後の cache はどちらも空、`staging` 空。回復の取得は 2 回とも `Acquired`（LAN から Installed）。2 つの止めた接続の `closed` は両方とも 09:26:38.672Z（server の stop の時）。
  - L4 (d): 準備の取得（番号 1）`Acquired`、`playRevision` R0、cache R0 1 件。head の前で止まる program の取得（番号 2）の間、server の head の `stall-start` 09:27:33.923Z の後に送った 1 つの `eval` の応答は `True|{operation 2, originId "", deliveredBytes 0, totalBytes 0}|ok|09:27:35.932Z`。入口の record は `Blocked`、rule `NoVerifiedCandidate`、理由は `No verified installed content for 'spring-full'. Content acquisition is running; cancel it or wait until it finishes, then press Play again.`（`Content cache lock is unavailable` を含まない）、`isPlaying` False。取得 2 は `NotFound`、LAN の Target `Unavailable`（`Head cannot be read: HTTP response headers timed out after 00:00:30.`）、`finishedUtc` 09:28:05.605Z。lan-d の記録に `closed` なし。
  - L4 (a)(b): 取得（番号 3。`Start` の前の読みは `False|2|{operation 2, …}`）の進捗の読み `True|2|{operation 3, samplegame-lan, 107576, 6549009}`（09:28:10.234Z）。server の `stall-start` 09:28:09.758Z。`Inspect()` の `eval` の応答は `True|{operation 3, samplegame-lan, 107576, 6549009}|failed:Busy:Content cache lock is unavailable.|09:28:11.015Z`。Play を送る `eval` の応答は `True|{operation 3, samplegame-lan, 107576, 6549009}|09:28:11.797Z`。入口の record は `Blocked`、理由は (d) と同じ文、`isPlaying` False。取得 3 は `NotFound`、LAN の Fetch `Unreachable`（無通信の期限）、`finishedUtc` 09:28:39.806Z。
  - L4 (c): `Start` は番号 4（前の読みは `False|3|{operation 3, …}`）。進捗の読み `True|3|{operation 4, samplegame-lan, 107576, 6549009}`（09:28:45.346Z）。server の 2 つ目の `stall-start` 09:28:44.777Z。Cancel を送った時刻（Editor の側）09:28:46.155Z、結果は番号 4 で `Canceled`（LAN の Fetch `Canceled while installing.`）、`finishedUtc` 09:28:46.180Z。その後の `Inspect()` の応答は `False|{operation 4, samplegame-lan, 107576, 6549009}|ok|09:28:48.890Z`。cache の case の前と後は `installed`・`staging` とも空。lan-b の 2 つの止めた接続の `closed` は両方とも 09:28:48.981Z（server の stop の時）。lan-b と lan-d の終了コードは 0。
  - L5: (a) `IntegrityFailure`、LAN の Fetch `Integrity`（`IntegrityMismatch: Installed file failed size or digest validation. (delivered bytes: content/044a2c5c…`）、cache 空。(c) `Acquired`、`targetOrigin` `samplegame-local-publish`、`bytesOrigin` `samplegame-lan`、手元の Fetch `Integrity`、LAN の Fetch `Installed`、cache R0 1 件・`staging` 空。
  - L6: 2 つの `Start` は両方とも番号 1（2 つ目の前の読みは `True|0|{operation 1, …, 107576, …}`）。`stall-start` 09:30:48.148Z → `released` 09:30:50.138Z、間に `closed` なし。結果 `Acquired`（LAN）。server の記録で content の 253 個の path は各 1 回の request（`completed` が各 1 行。止めた file は `stall-start`・`released`・`completed` の 1 つの request）。`transport.json` は 2 回（L1 と同じ回数）。
  - 走らせた後の Y: `OSMContentBaseSelection.json` は run `oc3` の 7 つの cache root の記録を持って残っている（Editor が取得の後に書く file で、基盤は戻さない）。Y の `git status` は clean、HEAD は `eef3c0f9`。
  - 保存先・状態: 基盤の run の root（driver のある worktree の `TestResults/scenario/s43b/oc3/` の `driver.jsonl`・`base/`・`evidence/`）。未保存（ローカルの作業 directory にだけあり、Artifact Storage への保存・引渡しはしていない）。Cleanup が外部 root を消したので、server の `requests.jsonl` は `evidence/` の写しだけが残る。P1 の batch を止めた時の確かめた値の note は実行担当の作業 directory にあり、未保存。
- 2 巡目の差し戻し（D4）の直しが出たか: Y に記録が無い状態で S0 は止まらずに書き、L1 の後の選んだ base の記録はこの run の 1 件だけだった。記録がある時に S0 が止まることは、この run では観測していない（記録を先に退避したため。B の `-DryRun` の test が見る）。
- 検証経路の期待と違う観測と、B への差し戻し: なし（B へ戻さない）。P1 の batch の終了 stall は Harness README の既知の Unity の native の終了 stall と同じ症状（log の終わりの後、thread 1 本で CPU 時間だけ増加）で、driver・模擬の server・製品の code の観測ではないので差し戻しに数えない。
- `未実施` の条件と理由・担当: なし。ただし P1 の batch の自然な終了コードは、上のとおり強制終了したので観測していない（publish の出力と `last-result.json` は取れた）。GO 候補 head での証拠は判定 C の担当が揃える。
- 動作確認の実行担当・モデル・ベンダー: Claude Code の session（Anthropic、Claude Opus 5.5）。

### 発見 C からの差し戻し（3 巡目）

- 入力: 発見 C（1 回目）の記録 commit `26a04639`（implementation head `eef3c0f9`）。差し戻しは §7 の C1（AC17 の root result）。B 適応（test の組み方だけを変え、製品の code・契約・責務配置・AC の文は変えない）。
- 実装（commit `d4efe16b`。差分は `unity/Assets/OneStarMaker/Tests/BuildContent/Distribution/ContentOriginBlockingTests.cs` だけ。+10 −4）:
  - C1: `BlockedBeforeTheLastPoint_CancelEndsAsCanceledBeforeTheBlockIsReleased` から `[Values(false, true)] bool fromMainThread` と `Assert.Ignore` を外し、thread pool から呼ぶ 7 case（`[Values] Before point`）にした。main thread から呼ぶ形は、最後より前の stream の `Dispose` の 1 case を別の test `EarlierStreamDisposeBlockedWhileCalledFromTheMainThread_CancelEndsAsCanceledBeforeTheBlockIsReleased` にした。本体は 2 つが共有する private の `CancelBeforeTheLastPoint(point, fromMainThread)` で、前と同じ。AC6 の F7 の範囲（(i)(ii) の `BlockedAfterTheLastPoint_…` の main thread の 2 case と、最後の点より前の `Dispose` の main thread の 1 case）は前と同じ case を走らせる。fixture の case は 22（うち Ignored 6）→ 16。
- 実行した test: `pwsh -NoProfile -File tools/run-tests.ps1`（filter なし。sandbox 外。head `d4efe16b` の tree。2026-11-29 10:23:14Z〜10:53:26Z）: XML の root result `Passed`、total 2819、passed 2759、failed 0、inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx`。AC17 の既知の受容 (2)）、skipped 35（全て `Explicit`。`label="Ignored"` の test-case は 0）。`ContentOriginBlockingTests` は 16 case 全て Passed、`OneStarMaker.Tests.BuildContent.Distribution` は 387 件全て Passed（前回の 393 から Ignored の 6 を除いた数）。failed が 0 なので受容 (1) の再実行は要らない。`step.json` は `failed`（Inconclusive と、下の停止の Reason の終了コード 1）。
  - 終了: XML の完成（10:53:29Z）と `unity.log` の最後の書き（10:53:33Z、`MemoryLeaks` の行）の後も Unity が終わらず（thread 1 本、CPU 時間だけ増加）、Harness README の既知の native の終了 stall と同じ症状だった。停止規則の確かめ（command line はこの worktree の project と今回の run の `results.xml`、作成時刻は run の開始の後、親はこの run の `run-tests.ps1` の pwsh）の後、11:12:43Z に CIM の `Terminate`（Reason 1）で止めた。強制停止した取得で、process の自然終了は観測していない。判定に使う入力は停止の前に完成した XML（AC17 の既知の受容 (3)）。確かめた値の note は run の directory にある。
  - 保存先・状態: 未保存（この worktree の `TestResults/` の run の directory にだけある）。
- 機械: `tools/contract-audit.ps1` errors 0・warnings 0、`tools/docs-audit.ps1` errors 0（警告 2 件は他の HANDOFF の既存の物）。変えた `.cs` は先頭が `#nullable enable` で、`record`・`Task.Delay`・`Thread.Sleep` を足していない。AC18: 3 巡目の差分は §3 の test の file だけ。
- 未実行: E 系列（差分が test の file だけなので動作確認の再実行は要らない）。Editor の窓での compile 確認（全回帰の batch の compile は通った）。
- Phase B 担当・モデル・ベンダー: Claude Code の session（Anthropic、Claude Opus 5.5）。

## 7. Phase C

- 種別（発見 / 判定）: 発見 C（1 回目。2026-11-29）。対象は implementation base `3b79733b` から head `eef3c0f9` の完全 diff（引き継いだ commit `deaab4f0`。head からの差分は本書だけ）。結論: B へ差し戻す（阻害する finding 1 件、C1）。GO の判定はしない。
- 使用したevidence bundle の取得案内・状態（§0と同じ案内）: 未生成（固定した commit の diff を worktree で直接読んだ。test の原記録はローカルの作業 directory にだけあり、未保存）。
- 構造適合:
  - 変えた file は §3 の file・その `.meta`・本書・`tools/s43b-lan-server.Tests.ps1` だけ（AC18）。base..head の diff に出る `docs/handoff/PLAY_CONTENT_RESOLUTION_PROGRAM.md` と `tools/Harness/README.md` の一部は Phase A の commit（`6f6a5499`〜`68807202`）の変更で、Phase B の commit は README の 1 段落（§3 の行）だけ。`Runtime/ContentResolution/`・`AssetManagement/`・`SceneSystem/`・`Bootstrap/` の file は無く、`ContentSourceKind`・`ContentAcceptanceBasis` は変わらない（AC13）。asmdef の参照の追加なし（Runtime の `InternalsVisibleTo` に `OneStarMaker.Build.Content` を足しただけ。D-11）。
  - 責務の配置は §3 のとおり: 打ち切りと寿命は新しい internal の `ContentOriginCallScope`、検証・証拠・進捗の数えは guard、期限と短い body の判定は `HttpContentArtifactSource` の中、合流の判断は launcher の純粋な関数 `Admit`、D-8 の条件は `PlayEntryInterceptor.SelectUnlessAcquiring`。共通の側に取得元の型・id の分岐は無い（N7）。
  - 行数の警報: `ContentOriginTestSupport.cs` 753 行（§3 の予想 約 380 を超え 500 超）は B が §6 の差の 9 で理由を書いた（取得元の test の fake という 1 つの変更理由。AC18 が新しい file を許さない）。読んだ範囲で中身はその説明のとおりで、構造の劣化として扱わない。他の file は §3 の予想の範囲。
- 現在の問いを阻害する findings（違反する凍結済み条件 / 常時契約を併記）:
  - **C1（AC17 の不成立）:** 全 EditMode 回帰の XML の root result が `Passed` でなく `Skipped:Ignored`。原因はこのスライスが足した `ContentOriginBlockingTests.BlockedBeforeTheLastPoint_CancelEndsAsCanceledBeforeTheBlockIsReleased` の `[Values] Before point × [Values(false, true)] bool fromMainThread` の組のうち、main thread の形を破棄の case だけで走らせるための `Assert.Ignore`（`ContentOriginBlockingTests.cs:96`）の 6 case（`(Find,True)`〜`(LastEndOfFileRead,True)`）。XML の `label="Ignored"` の test-case はこの 6 件だけで（他の skipped 35 件は `Explicit`）、`Skipped:Ignored` はこの fixture から assembly・root まで伝わっている。違反する凍結済み条件: AC17「最終の全 EditMode 回帰で、XML の failed 0 と root result `Passed`」。既知の受容 (1)〜(3) のどれにも当たらない（(2) は VFX の Inconclusive による `step.json` の `failed` で、root result の受容ではない）。§6 の B の全回帰の記録も root result `Skipped:Ignored` を書いているが、AC17 との差として扱っていない。分類: B 適応（test の組み方の変更だけで、製品の code・契約・責務配置・AC の文は変えない。例えば main thread の破棄の case を別の test method か `TestCaseSource` に分け、AC6 の F7 の範囲（(i)(ii) と最後の点より前の `Dispose` の case を main thread からも走らせる）を保つ）。一次証拠: 下の全回帰の XML（`results.xml` の `test-run` の `result` が `Skipped:Ignored`、上の 6 件の test-case の `label="Ignored"`）。
- 後続スライスへ移送する findings（違反根拠なし。現スライスを広げない）:
  - **T1（S4-4 へ）:** `ContentOriginCallScope.WaitForCaller` は破棄の待ちを呼んだ thread の同期の `Task.Wait(caller)` で行う（D-5 の「戻るか呼び手の取消まで待つ」のとおり）。`AcquireAsync` を Unity の main thread から呼び（D-10 は許す）、取得元の `Dispose` が契約に反して塞ぐと、main thread は呼び手の token が別の thread から取り消されるまで止まり、main thread の UI からの取消は届かない。SampleGame の launcher は `Task.Run` で呼ぶので当たらず、AC6 の F7 の main thread の形は塞ぐ fake の thread から取り消す。Runtime の要求の時点の取得（S4-4）が main thread から呼ぶなら、thread pool で呼ぶか main thread 以外の取消の源を持つ必要がある。
- 観測の記録（阻害しない。読み方の確定だけ）:
  - AC3 の「同じ bytes を持つ 2 つ目の取得元を後ろに置いた時は、そこから `Acquired`」について、`HttpContentOriginTests` は同じ対象の組で `Acquired` を見るが bytes を渡した取得元は見ない。`HeadNotFound` の行は段 3 の revision の照会に LAN の revision の directory が答えて LAN から bytes が来る（S4-3a の止まる規則どおり、同じ対象の組だけを探す）。製品の振る舞いは凍結済みの止まる規則に合い、文言の隙間なので blocker にしない。
  - 寿命・打ち切り（D-5、D-6、R-2）、HTTP の期限（D-3。fake の時計を通らない期限は無く、`HttpClient.Timeout` は無限、`Runtime/BuildContent/` に `CancelAfter` は無い）、404 と切断の振り分け（D-4）、合流と設定の snapshot（D-9、D-10、R-1）、D-8 の条件、`lanBaseUrl` の読み（AC14）は code で確かめ、凍結済みの決定との食い違いは見つからなかった。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由:
  - 機械: `pwsh -NoProfile -File tools/contract-audit.ps1`（errors 0・warnings 0）、`pwsh -NoProfile -File tools/docs-audit.ps1`（errors 0、警告 2 件は他の HANDOFF の既存の物）。変えた `.cs` は全て先頭が `#nullable enable` で `record` なし。test の diff に `Task.Delay`・`Thread.Sleep` なし（製品の HTTP の期限の既定の待ち `Task.Delay` だけ）。
  - pwsh: `tools/Harness/tests/Scenario.Tests.ps1`、`tools/Harness/tests/ScenarioDriver.Tests.ps1`、`tools/s43b-lan-server.Tests.ps1`（それぞれ `pwsh -NoProfile -File`）。
  - Unity: `pwsh -NoProfile -File tools/run-tests.ps1`（filter なし。sandbox 外）。§5 の起点 filter の 5 つは全回帰に含まれるので 1 process にまとめ、XML で件数を確かめた。
- テスト結果（XML 上の実行テスト名と件数）:
  - pwsh: 25 件 0 失敗、17 件 0 失敗、6 件 0 失敗。
  - 全 EditMode（head `eef3c0f9` の tree。2026-11-29 18:44〜19:17 JST）: total 2825、passed 2759、failed 0、inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx`）、skipped 41（`Explicit` 35、`Ignored` 6。C1）、root result `Skipped:Ignored`。`step.json` は `failed`（Inconclusive、root result が `Passed` でない、Unity の終了コード 2）。Unity は XML の後に自然に終わった（終了コード 2、終了 stall なし）。起点 filter の集合: `OneStarMaker.Tests.BuildContent.Distribution` 393（passed 387、skipped 6）、`ContentStagingMoveTests` 16、`ContentOriginHeadWriterTests` 14、`ContentAcquireLauncherTests` 20、`PublishedOriginAcquireIntegrationTests` 1、計 444 で B の起点 filter の run と同じ件数。新しい test は `HttpContentOriginTests` 27、`ContentOriginBlockingTests` 22（うち Ignored 6）。
- 判定必須のうち未実行: E 系列（L1〜L6）。C1 で差し戻しが決まったので、最終判定用の検証一式を走らせない規則（phase-c）に従った。準備で checkout Y の選んだ base の記録を退避したが、走らせないので元の場所へ戻した（run `oc3` の 7 件のまま）。
- 重い検証を発見段階で限定実行した場合の理由と範囲: 全 EditMode 回帰を 1 回走らせた（引継ぎ票の指示。差し戻しの決定はこの XML による）。
- 未確認事項: E 系列の GO 候補 head での観測（§6 の動作確認の 3 回の観測は判定の証拠ではない）。Editor の窓での compile 確認。
- 担当・モデル（実行担当を判断担当と分けた場合は両方）: Claude Code の session（Anthropic、Claude Opus 5.5）が判断と実行を兼ねた。B・動作確認と同じ model の別 session で、独立性の制約がある（owner 受容。進行役の起動指示）。

### 発見 C（2 回目）

- 種別（発見 / 判定）: 発見 C（2 回目。3 巡目の差し戻しの後の再レビュー。2026-11-29）。対象は implementation base `3b79733b` から head `d4efe16b` の完全 diff（引き継いだ commit `b0710191`。head からの差分は本書だけで、`unity/`・`tools/` は head と同じ）。結論: 現在の問いを阻害する finding なし。C1 は直った。GO の判定はしない（判定 C へ渡す）。
- 使用したevidence bundle の取得案内・状態（§0と同じ案内）: 未生成（固定した commit の diff を worktree で直接読んだ。B の全回帰の原記録はこの worktree の `TestResults/` にだけあり、未保存）。
- C1 の確かめ: 3 巡目の差分（`eef3c0f9..d4efe16b`）は `ContentOriginBlockingTests.cs` の +10 −4 だけ。`Assert.Ignore` と `[Values(false, true)] bool fromMainThread` を外し、thread pool から呼ぶ 7 case と、main thread から呼ぶ最後より前の stream の破棄の 1 case（別の test）が同じ private の本体 `CancelBeforeTheLastPoint` を通る。本体の手順と assert は前と同じ。AC6 の F7 の範囲（(i)(ii) の main thread の 2 case と最後の点より前の `Dispose` の main thread の 1 case）は保たれた。B の全回帰の XML（`TestResults/3d522fbe-…/results.xml`。新しい test 名を含むので修正後の tree の run）を読み直した: root result `Passed`、total 2819、passed 2759、failed 0、inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx`）、skipped 35（全て `Explicit`）、`label="Ignored"` の test-case 0、`ContentOriginBlockingTests` 16 case 全て Passed。
- 構造適合: 1 回目の記録のまま（3 巡目は §3 の test の file だけを変えた。AC18）。完全 diff の file の一覧は 1 回目と同じ 37 file（§3 の file・その `.meta`・本書・program の Phase A の変更・`tools/s43b-lan-server.Tests.ps1`）。
- 製品の code の読み直し（1 回目と独立に、完全 diff の Runtime と SampleGame の code を読んだ。tools の driver・server は動作確認の 3 回の観測と offline test に依り、行ごとには読み直していない）: `ContentOriginCallScope`（thread pool の呼び出し、scope の token と取消の予約（R-2）、打ち切った open の数の戻し、stream の数が 0 になってからの取得口の破棄、`WaitForCaller` の取消での打ち切り）、guard（自分の buffer で受けて写す（N1）、証拠 (i)(ii)、進捗を証拠 (ii) と同じ点で数える）、`HttpContentArtifactSource`（応答と無通信の期限を待ちの関数で測る、`HttpClient.Timeout` は無限、短い body と `Content-Length` なしは `TransportFailure`）、`ContentOrigins.Http`（照会ごとの取得口と「stream → 取得口」の順、404 は `Missing`、他は `Unreadable`、head の読みの途中の失敗は `Unavailable`）、調停の進捗の overload、launcher（main thread の snapshot、`Admit`、`Task.Run`、結果の後の処理と `IsRunning` を下ろす順、古い操作の進捗で新しい値を上書きしない）、`ContentOriginSettings`（壊れた URL は LAN を足さず注意に出す）、`PlayEntryInterceptor.SelectUnlessAcquiring`。凍結済みの決定（D-3〜D-11）・不変条件との食い違いは見つからなかった。呼び手の取消の thread で走る callback は scope の予約と待ちの解きだけで、HTTP の取得口の `token.Register(response.Dispose)` は scope の token に付く（R-2）。
- 現在の問いを阻害する findings（違反する凍結済み条件 / 常時契約を併記）: なし。
- 後続スライスへ移送する findings（違反根拠なし。現スライスを広げない）:
  - T1（S4-4 へ）: 1 回目の記録のまま。
  - **T2（S4-4 へ）:** guard の open（最初の `OpenArtifacts` を含む）と read は、scope の打ち切りの `OperationCanceledException` を、その呼び出しに渡された token が取り消されている時だけ取消として通し、それ以外は取得元の失敗 (i) として記録する。scope は guard の constructor の token（調停の token）の取消でも打ち切るので、2 つの token が違う呼び手では、調停の取消が証拠 (i) に読まれうる。今の製品の経路は調停が installer と guard に同じ token を渡すので当たらない。S4-4 が guard を別の token の組で使うなら、2 つの token のどちらの取消も取消として扱う必要がある。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由:
  - 機械: `pwsh -NoProfile -File tools/contract-audit.ps1`（違反なし）、`pwsh -NoProfile -File tools/docs-audit.ps1`（検査 1・2 違反なし。警告 2 件は他の HANDOFF の既存の物）。
  - pwsh: `tools/Harness/tests/Scenario.Tests.ps1`、`tools/Harness/Tests/ScenarioDriver.Tests.ps1`、`tools/s43b-lan-server.Tests.ps1`（それぞれ `pwsh -NoProfile -File`）。
  - Unity: 走らせていない。理由: 3 巡目の差分は test の 1 file の組み方だけで、その確かめに要るのは全回帰の XML の root result と件数であり、B が同じ tree で走らせた全回帰の XML を読んで確かめた。判定必須の全回帰は判定 C が GO 候補 head で取り直す。
- テスト結果: pwsh 25 件 0 失敗、17 件 0 失敗、6 件 0 失敗。Unity は上の B の XML の読み直しだけ。
- 判定必須のうち未実行: 全て（発見 C は判定をしない。判定 C が GO 候補 head で揃える）。
- 未確認事項: E 系列の GO 候補 head での観測。Editor の窓での compile 確認。tools の driver・server の行ごとの読み直し。
- 担当・モデル（実行担当を判断担当と分けた場合は両方）: Claude Code の session（Anthropic、Claude Opus 5.5）が判断と実行を兼ねた。B・動作確認・発見 C（1 回目）と同じ model の別 session で、独立性の制約がある（owner 受容。進行役の起動指示）。

### 判定 C

- 種別（発見 / 判定）: 判定 C（2026-11-29）。GO 候補 head は implementation head `d4efe16b`（引き継いだ commit `98ca5313`。head からの差分は本書だけで、`unity/`・`tools/` は head と同じ）。開始時の照合: 渡された SHA と worktree の HEAD が一致し clean、`d4efe16b` は HEAD の祖先で差分は本書だけ、PR の状態ブロックの `引き継ぐ commit` と implementation base / head は §0 と一致、PR #221 の timeline に発見 C（2 回目）の後の新着なし。
- **結論: GO。** §2.3 の不変条件 N1〜N7 を破る観測は無く、成立条件 S1〜S9 は AC1〜AC18 のとおり観測され、全 EditMode 回帰は AC17 を満たした（§2.7）。
- 使用したevidence bundle の取得案内・状態（§0と同じ案内）: ローカル固定済み（未昇格）。中身は base..head の完全 diff・stat・name-status、下の全回帰の `results.xml`・`step.json`・`unity.log`・runner の出力、機械検査と pwsh の出力、E 系列 run `jc1` の run の root の複製（`driver.jsonl`・`base/`・`evidence/` を 1 つの zip）、照合 script とその出力、P1 の停止の note。
- 構造適合: 発見 C（1 回目・2 回目）の記録のとおり。AC18 は Phase B の 8 つの commit（`55db14f7`〜`d4efe16b`）の file の和を取り直して確かめた（§3 の file、その `.meta`、`tools/s43b-lan-server.Tests.ps1`。README は Phase B では 1 行だけ）。AC13 は差分に `Runtime/ContentResolution/`・`AssetManagement/`・`SceneSystem/`・`Bootstrap/` が無く、`ContentSourceKind`・`ContentAcceptanceBasis` の file は差分に無い。新規・編集の `.cs` 24 file は全て先頭が `#nullable enable`、差分の追加行に `record`・`Thread.Sleep` は無く、`Task.Delay` は製品の HTTP の期限の既定の待ち（`ContentArtifactSource.cs:86`）だけ。R-3 は code で確かめた（`Runtime/BuildContent/` に `CancelAfter` なし、`HttpClient.Timeout` は `Timeout.InfiniteTimeSpan`（`:88`）、応答の期限は `_wait(_responseTimeout, phase.Token)`（`:125`）、無通信の期限は読みごとの `_wait(_idleTimeout, read.Token)`（`:218`））。
  - 行数の警報の記録（阻害しない）: §3 の予想を超えた file は `ContentOriginTestSupport.cs`（B が §6 の差の 9 で説明済み）のほかに、`ContentArtifactSource.cs` 162 → 292（予想 約 215、+80%）、`IndexedContentOrigin.cs` 147 → 252（予想 約 185、+71%）、`ContentOriginCallScope.cs` 新 273（予想 約 150）、`ContentAcquireLauncher.cs` 286 → 476（予想 約 350、+66%）、`ContentOriginGuard.cs` 356 → 359（予想 約 330）がある（発見 C の「他の file は §3 の予想の範囲」は、この 4 file について事実と違う）。どれも 500 未満。読んだ範囲で増えた分は各 file の §3 の変更理由の中にある: HTTP の取得口は期限つきの `ResponseStream` と状態 code を返す internal の open（D-3・D-4）、`IndexedContentOrigin` は `ContentOrigins.Http` と照会ごとの取得口の所有（D-4、G-3）、scope は打ち切り・遅れた破棄・stream の数と取得口の破棄の順（D-5・D-6、R-2）だけ、launcher は ports・設定の snapshot・合流の key・進捗の値の型を同じ「1 回の操作の寿命」の file に置いた（§3 の配置の理由のまま）。独立した変更理由の混在は見つからず、分割を求めない。
- 現在の問いを阻害する findings（違反する凍結済み条件 / 常時契約を併記）: なし。
- 後続スライスへ移送する findings（違反根拠なし。現スライスを広げない）: 発見 C の T1・T2 のまま。新しい項目なし。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由（全て GO 候補 head `d4efe16b` の tree）:
  - 機械: `pwsh -NoProfile -File tools/contract-audit.ps1`（exit 0、違反なし）、`pwsh -NoProfile -File tools/docs-audit.ps1`（exit 0、検査 1・2 違反なし、警告 2 件は他の HANDOFF の既存の物）。
  - pwsh: `tools/Harness/tests/Scenario.Tests.ps1`、`tools/Harness/Tests/ScenarioDriver.Tests.ps1`、`tools/s43b-lan-server.Tests.ps1`（それぞれ `pwsh -NoProfile -File`）。
  - Unity: `pwsh -NoProfile -File tools/run-tests.ps1`（filter なし、sandbox 外）。§5 の起点 filter の 5 つは全回帰に含まれるので 1 process にまとめ、XML の test 名と件数で集合を確かめた。
  - E 系列: `pwsh -NoProfile -File tools/s43b-lan-origin.ps1 -RunId jc1 -Commit d4efe16bc842af4923a2d913bf855e5cc0d35e95`（`-Only` の続きなし、全 case 1 試行、sandbox 外）。走らせる前に、checkout Y の `unity/UserSettings/OSMContentBaseSelection.json`（run `oc3` の記録）を checkout の外（判定 C の作業 directory）へ移した。
  - 全回帰と E 系列は別の Unity project（この worktree と、検証用の checkout X・Y）で、同じ時間帯に並行で走らせた。同じ時間帯にこの PC で別の session の Unity（別の checkout の EditMode の run）も走っていた。
  - 照合: 判定 C の offline 実行（§5）。判定 C が書いた PowerShell の script が、run の root の複製の `evidence/` だけを読み、期待値（revision、manifestSha256、全体の bytes）を P1 の `last-result.json` と `transport.json` から導く。A3 で凍結した合成 fixture は無い（§5 のとおり）。初回の実行で script の不具合 2 件（時刻を秒に丸めた読み、request の path の `content/` の付け忘れ）で 2 項目が FAIL になり、script を直して同じ複製に再実行した（記録の値は変えていない）。
- テスト結果（XML 上の実行テスト名と件数）:
  - 機械と pwsh: 上のとおり。pwsh は 25 件 0 失敗、17 件 0 失敗、6 件 0 失敗。
  - 全 EditMode（2026-11-29 11:34:45Z〜12:12:05Z。XML の start 11:35:33Z・end 12:11:58Z）: root result `Passed`、total 2819、passed 2759、failed 0、inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx`）、skipped 35（全て `Explicit`）、`label="Ignored"` は 0。Unity は XML の後に自然に終了した（終了コード 2、終了 stall なし）。`step.json` は `failed`（理由: Inconclusive、Unity の終了コード 2、`unity.log` を読めない）。`unity.log` は runner が読む時点で他の process に開かれていて、runner の compile error の検査と log の hash が取れなかったので、判定 C が読み・書きの共有を許して開き、`error CS\d+`（大小文字を区別しない）が 0 件であることを確かめた。AC17 の判定は XML（failed 0、root `Passed`）による。起点 filter の集合: `OneStarMaker.Tests.BuildContent.Distribution` 387、`ContentStagingMoveTests` 16、`ContentOriginHeadWriterTests` 14、`ContentAcquireLauncherTests` 20、`PublishedOriginAcquireIntegrationTests` 1、計 438 で全て Passed（`HttpContentOriginTests` 27、`ContentOriginBlockingTests` 16 を含む）。
  - offline の AC と test（XML の名前）: AC2 (a) `ContentAcquisitionTests.Progress_CountsDeliveredContentBytesPerOrigin_FromZero`、AC3 `HttpContentOriginTests.NetworkFailure_IsAnOriginSideFailure_AndTheNextOriginStillDeliversTheSameTarget`（24 case）・`CapacityRemovedThePriorInstall_ThenTheContentWasCut_IsNotFoundAndTheRemovalIsReported`・`SlowButSteadyTransfer_LongerThanThreeTimeouts_IsAcquired`・`EachQuery_ClosesItsConnectionFromTheClientSide` と `ContentHttpArtifactSourceTests` の期限・短い body・`Content-Length` なし、AC5 (e) `ContentAcquireLauncherTests.PlayEntryCandidate_WhileAcquiring_IsRefusedWithoutSelecting`、AC6・AC7 `ContentOriginBlockingTests` の 16 case、AC8 (a)(b)(c) `ContentAcquisitionTests` の `EveryOriginDeliversWrongBytes_…`・`HeadDeclaresADigestTheManifestDoesNotHave_…`・`FirstOriginCorruptContent_…`、AC9 `ContentAcquisitionTests` の 4 種類の `[Values]`、AC10 (a)〜(d)(f)(g) `ContentAcquireLauncherTests` の `SecondStartWithTheSameInputs_JoinsTheRunningOperation`・`SecondStartWithAnotherInputWhileRunning_IsRejected`（4 case）・`CancelAfterJoin_…`・`Admission_Table`・`Settings_AreReadOnceOnTheMainThread_…`・`SettingsReadThrows_IsFailedWithItsOwnNumber_WhetherOrNotRunning`、AC11 (a) `Acquisition_RunsOffTheMainThread_AndTheFollowUpRunsOnTheMainThreadInOrder`・(b) `ContentAcquisitionTests.OnTheThreadPoolWithoutASynchronizationContext_TheRealAcquisitionInstalls`、AC12 `ContentInstallerTests` の移動の再試行の 5 件と `ContentStagingMoveTests` 16、AC14 `WithoutLanBaseUrl_TheOriginListIsTheLocalOneOnly_AndAnInvalidUrlWarnsAndUsesTheLocalOrigin`・`EditorBusy_IsRejectedWithoutTouchingTheCache`、AC15 `ContentAcquisitionTests.ContentFetchLayout_AnswersAPinnedQueryOnly`。全て Passed。AC16 は pwsh の 3 つの test。
  - E 系列 run `jc1`（2026-11-29 11:34:5xZ〜12:21:41Z）: driver の exit 0。全 9 case の `case-end` の `base` は `ok`・`failure` 空、`quarantine` なし、8 case の `restore` は `gitStatusSame`・`headSame`・`indexClean` が true。Editor 6 個と server 8 個は全て `signaled` true・`forced` false・`exitCode` 0、`helper-ready` は 8 個。P1 の batch（PID 33036）は publish の行（revision `20261129T113700887Z-ec5175b3…`）と `MemoryLeaks`・`~StackAllocator` の行の後に終わらず（thread 1 本、20 秒で CPU 時間 1814 → 1834 秒）、Harness README の停止規則の確かめ（command line は X の project、作成 11:34:56.906Z は P1 の `batch-start` の後、PID は `batch-start` の `pid`、親はこの run の driver の pwsh）の後、12:06:56Z に CIM の `Terminate`（Reason 1）で止めた（`process-exit` は `exitCode` 1・`forced` false。1 は Reason の値）。強制停止した取得で、batch の自然な終了コードは観測していない。`last-result.json` は `exitCode` 0、revision `20261129T113700887Z-ec5175b3…`、manifestSha256 `73e52bd8…5df`、head は同じ組。期待値: `transport.json` の `files` 253 個、大きさの和 6549008。
  - 照合 script の項目（全 30 項目 PASS）: AC1（状態 `Acquired`、`targetOrigin`・`bytesOrigin` `samplegame-lan`、`Declared`、P1 と同じ revision・digest、試行の順、選んだ base の記録 1 件が同じ組、Play の `Title` の load の記録が `ContentDirectory`・`VerifiedDigest`、入口の record `EnteredPlay`・`exceptionCount` 0）。AC2 (b)（`operation` 1、`samplegame-lan`、107576 / 6549008）。AC11 (c)（止まっている間の読む `eval` 12:11:49.601Z が `stall-start` 12:11:48.438Z と `released` 12:11:49.608Z の間）。AC4 (a)（`NotFound`、LAN の Fetch `Unreachable`、server の切断から `finishedUtc` まで 0.041 秒）・(b)（理由に `HTTP response headers timed out`、止まり始めから 30.109 秒）・(c)（理由に `HTTP response body idle timed out`、30.13 秒）。3 つとも `installed/` は前と同じ・`staging/` 空、回復の取得は LAN から `Installed` で `Acquired`。AC5 (a)（`failed:Busy:Content cache lock is unavailable.`、同じ応答で `IsRunning` True と `operation` 3）・(b)（入口の record `Blocked`、理由に `Content acquisition is running`、`Content cache lock is unavailable` を含まない、`isPlaying` False）・(c)（1 つ目の番号 3 の終わりの後に `Start` が番号 4、止まりの進捗の後に Cancel を 12:19:23.598Z に送り 0.007 秒後に番号 4 の `Canceled`、2 つ目の `stall-start` 12:19:22.380Z は Cancel の前、その後の `Inspect()` は `ok`、`installed/`・`staging/` は前と同じ）・(d)（準備の取得の `playRevision` が R0、head の `stall-start` の後の 1 つの `eval` で `IsRunning` True・`Inspect()` `ok`、入口の record `Blocked`・同じ句・`isPlaying` False）。F5 の観測の成立（L1 1.17 秒、L4 (d) 1.99 秒、L4 (a)(b) 2.10 秒、L6 1.99 秒。どれも 30 秒未満で間に `closed` なし）。AC8 (a)（`IntegrityFailure`、LAN の Fetch `Integrity`、cache 空）・(c)（`Acquired`、手元の Fetch `Integrity` → LAN の Fetch `Installed`）。AC10 (e)（2 つの `Start` が番号 1、content の 253 個の path が各 1 回の `completed`）。
- 判定必須のうち未実行: なし。
- 未確認事項: Editor の窓での compile 確認（判定必須ではない。全回帰の batch の compile と E 系列の窓の Editor の起動は通った）。P1 の batch の自然な終了コード（強制停止。publish の出力と `last-result.json` は取れた）。evidence bundle の受け手の session での取得確認（送信側の別 process の fetch・展開・閲覧と照合 script の再実行は通った）。
- 担当・モデル（実行担当を判断担当と分けた場合は両方）: Claude Code の session（Anthropic、Claude Opus 5.5）が判断と実行を兼ねた。B・動作確認・発見 C と同じ model の別 session で、独立性の制約がある（owner 受容。進行役の起動指示）。

## 8. Phase C'

- 担当方式（人間 / AI）: AI。
- 種別と巡: 最終 C'（高コスト証拠なし）、1 巡目（2026-11-29）。対象は implementation base `3b79733b` / head `d4efe16b`。
- 受け取った決定記録の版: なし（1 巡目）。
- 使用したblind audit bundle の取得案内・状態（§0と同じ案内）: ローカル固定済み（未昇格）。進行役が判定 C の evidence bundle と同じ base / head から作り、task `s43b-lan-content-origin` へ `evidence stage` した。含めた物: 凍結版（commit `68807202`）と Phase B の結果・動作確認の記録まで（commit `deaab4f0`）の本書の blob、本書を除いた base..head の完全 diff・stat・name-status、判定 C と同じ全 EditMode 回帰・機械検査・pwsh の test の出力、E 系列 `jc1` の run の root の zip、P1 の停止の note。含めなかった物: 発見 C・判定 C の記録（本書の §7）、判定 C の照合 script とその出力、判定 C の bundle の README。取得案内は進行役の session の group の共有 notes（git 管理外）にある。進行役が stage の後に別 process で fetch し passed。C' の packet は、fetch した bundle（加工なし）、その zip を展開しただけの写し、head の関係する source の `git archive`（本書を除く）、C' の規則の写し、指示書。
- 確認範囲・方法: packet の file だけを読む静的な監査（git・shell は使わない）。凍結版の N1〜N7・S1〜S9・AC1〜AC18 と `AGENTS.md` の常時契約に照らし、diff と source を読み、全回帰の XML と E 系列の記録から観測を自分で確かめた（P1 の `transport.json` の SHA-256 と files の和を自分で計算し、`head.json`・`last-result.json` と照合した）。test の再実行はしていない。
- 判定: blocker なし。
- 現在の問いを阻害する findings（違反する凍結済み条件 / 常時契約を併記）: なし。
- 後続スライスへ移送する findings:
  - S4-3b-2（実の LAN）: 期限・取消の後に client の側で接続が閉じたかは E で観測できていない（L3・L4 の止めた接続の `closed` は server の stop の時刻）。応答の期限の経路は `send` を捨てて `phase.Cancel()` に頼り、Unity の Mono の handler が下の接続を中断するかは未確認。止まり続ける server に繰り返し当たると socket と continuation が溜まりうる（W-5 と同じ系）。
  - S4-4（Runtime・main thread の呼び手）: `CloseStream`・`CloseSource` は呼び手の thread で `task.Wait(_caller)` で待つ。main thread から `AcquireAsync` を呼び、契約に反して `Dispose` が塞ぐ取得元に当たると、取消を呼べる別の thread が無い限り main thread が止まる（launcher は `Task.Run` で呼ぶので当たらない）。
  - G19（所要の調査）: HTTP の照会は照会ごとに `HttpClient` と handler を作り、接続を再利用しない。
  - test の整備: D-4 の「打ち切られた照会も同じ規則で閉じる」を直接見る test は無い（F8 は正常な照会だけ）。`ContentOriginTestSupport.cs` は 753 行で、共有の `LoopbackHttpServer.Shared` に足した site は test の間で積み上がる。
- 残存リスク: P1 の batch は終了 stall で CIM で止めたので、自然な終了コードは未観測（publish の出力と digest の整合は C' が確かめた）。AC2 (a) の「途中で次の取得元へ進んだ時」の 0 からの数え直しは、offline では先の取得元が最後まで渡した後の整合性の失敗で示しており、転送の途中の失敗から進む形は assert に無い（文言の隙間）。読み 1 回ごとの `Task.Run` で、塞ぐ取得元や大量の file では thread pool が遅れうる（保証の外として凍結済み）。E 系列は同じ PC の loopback の模擬で、実の 2 台の証拠ではない（W-7）。`ContentStagingMove` は cache の lock を持ったまま worker の上で最大約 2 秒眠る。
- 監査できなかった範囲: git を使えないので AC18 を commit の単位で照合していない（diff の `PLAY_CONTENT_RESOLUTION_PROGRAM.md` は文言から Phase A の commit と読んだ）。`unity.log`（約 7.2 万行）は通読せず、新しい code に関わる語だけを grep した。Unity の Mono の `HttpClientHandler` の内部の既定の期限は source が無く未確認。
- 独立性: **独立性制約あり。** §5 の予約（Anthropic と OpenAI 以外の系列）の xAI の Grok（cursor-agent）は、2026-11-29 の最小のプローブで `grok-4.7-high`・`grok-4.7-low` とも `resource_exhausted` で使えず、OpenAI の Codex はクレジットの上限で使えない。進行役が Anthropic の Claude Opus 5.5 の新しい subagent に切り替えた。B・発見 C・判定 C と同じ model なので、モデル選定の最低条件（C' は B・C と異なるモデル）を満たさない。盲検の独立監査済みとは扱わず、採否は Phase D の人間が判断する。
- 発見 C / 判定 C 結論の事前閲覧・設計実装への関与: なし（packet の外を読まない指示で起動し、発見 C・判定 C の結論は渡していない）。
- 担当・モデル: Claude Code の subagent（Anthropic、Claude Opus 5.5）。packet の作成と起動は進行役の session（Anthropic、Claude Opus 5.5）。

## 9. Phase D

- C' の独立性制約の採否: owner（root）が 2026-11-29 に受容した（chat「独立性ありで受容」）。C' は B・C と同じ model の別 session で、モデル選定の最低条件（C' は B・C と異なるモデル）を満たさないことを承知のうえでの例外の受容である。理由: 予約の系列（Grok、Codex）が同じ日に使えず、C' は結論を共有しない blind 入力で行われた。盲検の独立監査済みとは記載しない。
- 外部の実装・判定記録レビュー（PR の 2026-11-29 13:16 UTC のコメント。head `ed08939a`／implementation `d4efe16b`。C/C' の結論を読んだ静的レビューで、blind audit には数えない）: P1・P2 を下の決定記録で扱った。
- 決定記録 DR-1（版 1、2026-11-29、owner が推奨案で承認。適用時点: implementation head `d4efe16b`。凍結条件の意味・合否を変えない読みの確定）:
  - N5 の経路の欄の事実の訂正: 「`HttpContentArtifactSource` の期限の変更は、今の HTTP の利用者（offline test だけ。製品の呼び手は無い）にも効く」は誤り。implementation head でも Delivery の窓（`ContentDeliveryWindow.cs:106-111`、Source が HTTP の時）が `HttpContentArtifactSource` を直接作って `ContentInstaller.InstallAsync` を呼ぶ（調停・`ContentOriginCallScope`・launcher を通らない）。N5 の守る主張（LAN を使わない利用者の取得の結果と、取得が走っていない時の Play の入口の判定）は Delivery の窓の install を含まないので、N5 の合否は変わらない。
  - D-3・D-4 の HTTP の規則（応答 30 秒・無通信 30 秒で合計の上限なし、`Content-Length` の無い 200 と短い body を `TransportFailure`）は、public な `HttpContentArtifactSource` の契約として Delivery の窓の直接の install にも意図して適用する。理由: D-2 の server の契約は `Content-Length` を要求し、窓が読むのは同じ publish 済みの directory である。短い body は以前も大きさの照合で失敗し公開しなかった（失敗の種類だけが変わる）。直接の install の経路は SampleGame の既存の統合 test（`BuildContentDirectoryIntegrationTests`、`ContentInstallTestOperationTests`、`OverlayFromLocalEditsFixture`、`PurposeBuildIndexIntegrationTests` が `HttpContentArtifactSource` で install する）が implementation head の全回帰で通り、期限・短い body・`Content-Length` なしの public の振る舞いは `ContentHttpArtifactSourceTests` が見る。呼び手の token に `response.Dispose` を登録する取消は base にもあった（base の `ContentArtifactSource.cs:118`）ので、この経路の取消の thread の扱いは本書の変更ではない。code と test は変えない。harvest で 13 章の HTTP の取得口の契約にこの適用範囲を書く。
  - 期限・取消の後の資源の寿命（外部レビューの P2、C' の S4-3b-2 への移送と同じ系）の後続への移送: (a) loopback で確かめられる部分（打ち切った send・read の下の task が後で正常に終わった時に、linked の CTS と token の登録を含む資源が閉じるか。implementation head の `ContentArtifactSource.cs:119-140`・`:214-254` は打ち切った時に linked の CTS を破棄しない）は S4-3c の入力とし、開始条件は S4-3c の Phase A（Play を押すたびに取得を繰り返す利用が、製品の HTTP の期限・取消を繰り返すため）。(b) 実の network で期限・取消の後に下の接続が閉じるか（Unity の Mono の handler が中断するか、止まり続ける server に繰り返し当たった時の socket の蓄積）は S4-3b-2 の入力とし、開始条件は S4-3b-2 のまま（別の PC の用意）。実測なしに socket の漏れを確定したとは扱わない。harvest で program §8 の後続へ送る入力に書く。
- C / C' の突合:
- マージ判断:
- 必要なEvidenceの保存・取得・必須内容の閲覧確認:
- 取得案内の引渡し確認:
- harvest:
- 削除確認:
- 通常のtask終了・後始末の状態と未完了事項:
