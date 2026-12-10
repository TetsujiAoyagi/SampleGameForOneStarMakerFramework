# Content の disk cache の戦略（A0 planning packet、revision 2）

## 0. メタデータ

- type: `program`（複数スライスの計画。実装キューではない。各スライスは着手時に `slice` の HANDOFF を切る）
- status: `A`（A0 revision 2。外部の計画レビュー 1 巡目を反映した。owner は 2026-12-09 に、§10 の D-1〜D-3 を推奨どおり採用し、計画のマージと S4-3c-2 の着手を指示した。S4-3c-2 は 2026-12-09 に完了した（PR #255。§6.1）。S4-3c-3 は 2026-12-10 に完了した（PR #257。§6.1）。S4-3c-4 は 2026-12-10 に完了し（PR #259。§6.1）、§6.1 の 3 行は全て済んだ。§10 の「後で owner に返す判断」（D-4）は owner が 2026-12-10 に答えた。owner は 2026-12-10 に、lock を狭める行を S4-4b-10 の前提から独立のスライス S4-3c-5 に移すことを承認した（§6.1 の 4 行目））
- レビューの状態: 外部の計画レビュー 1 巡目（PR #254 のコメント、対象 `8f2cc2de`）。採否は §13。独立レビュー（A2）は各スライスで行う。§6・§8 はスライスの単位の仮の実装計画で、各スライスの設計の詳細（API の形、変える既存 test の一覧、test の列挙）は、そのスライスの A1 が書く
- branch: なし（計画は PR #254 で `develop` へマージする。各スライスは自分の branch を `develop` から切る）
- 調査の base: `e693748b`（`develop` の head、2026-12-09）。code の事実は全てこの base で読んだ。各スライスの着手時に head を取り直す
- implementation head commit: 該当なし（program）
- risk: スライスごとに決める。§6 の S4-3c-2 と S4-3c-3 は `high`（自動の削除の範囲と、凍結済みの保証を変える）
- owner: root（依頼者）
- created: 2026-12-09
- expires: 2027-01-31、または §6 の各スライスの HANDOFF へ取り込まれた時点。期限時は owner が更新・廃止を判断する
- harvest to: `unity/Assets/Docs/Architecture/13-resource-system.md`「DIST transport と disk cache の境界」「単位の索引と取得」「単位の追加」の「先読み」「まだ保証しないこと」、`35-declared-play-path.md`（根を書く時点）、`docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`（費用の実測）
- 関連: [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md)（上位の program。§8 の S4-3c-2 の行と「移送した入力」の S4-3c-2 の項が、この文書の入力。この文書は S4-3c-2 の行を §6 の 3 行に分ける。上位の program の S4-3c-2・S4-4b-10・S5 の行には、この文書への pointer を足した（2026-12-09）。行そのものの書き直しは、各スライスの Phase D の harvest で行う）
- 引継ぎ票:
  - 次の Phase・役割: S4-3c-5（lock を狭める）の Phase A の主担当。A1 から始める。S4-3c-4 は 2026-12-10 に完了した（PR #259。§6.1 の 3 行目）。この文書の終了（§0 の harvest と削除。期限 2027-01-31）は、S4-3c-5 の Phase D の後に行う（S4-3c-4 の Phase D が書いた終了の票を、owner の S4-3c-5 の承認で置き換えた）。
  - 開始の条件: S4-3c-4（PR #259）が `develop` にマージされている。同じ store の code（`ContentCacheStore`・`ContentDeliveryFiles` の走査と hash）を変えたので、測定と code の読みはマージの後の head で行う。未マージなら着手せずに止める（2026-12-10 の `86dd4cb0` で満たした）。
  - 次の作業: branch `claude/s4-3c-5-cache-lock`（Draft PR で公開済み）に `develop` の最新を merge する（S4-3c-4 の harvest がこの文書の §6.1 の 3 行目と上位の program を書き換えるので、衝突はその結論の pointer を残して解く）。`docs/handoff/` に S4-3c-5 の HANDOFF を切って A1 初稿を書き、同じ Draft PR を A3 統合案の PR として使う（PR の本文と状態ブロックを A1 の内容に書き換える）。最初の作業は測定で、確保 1 回・単位の取得 1 回・Play 1 回について、transaction lock を握る区間の内訳（取得元からの読み、staging の検証の hash、公開の rename、install の前後の観測、sweep と確保）と、待たされた側の `Busy` を cold と warm で取る（S4-3c-4 の §1 が「測っていない事」に残した値）。測定は設計の入力で、着手の可否を決める gate にしない。
  - 範囲（owner が 2026-12-10 に承認した。詳細と分割は A1 が決める）: 入れる: 取得元からの読みの間 lock を握らない形（予約と公開の短い区間）、§6.2 の妥協（`staging/` を置き場の所有で全て消す規則）を staging の生存の lock に置き換えること、lock の無い窓（対象を決める間、取得の終わりから lease を取るまで）、同じ cache root への同時の取得、取得の途中の `Inspect`、別の process との競り（§6.3）。入れない: 並列の取得そのものと、走っている先読みを要求で止める形（S4-4b-10）、検証を省く形（S4-3c-4 の D-4）。合間の回収と確保を background へ移すこと（上位の program の「S4-3c-3 から移送した入力」の lock を狭める行の項）を入れるかは、A1 の分割の検討で決める。
  - A0 の入力: この文書の §2.3 の G3・G6、§2.4 の (3)・(6)、§3.3 の「置き場の所有」、§5 の lock の範囲の行、§6.1 の 4 行目、§6.2 の妥協と撤去の条件、§6.3 の別の process の行、§9.3（S5 が取得の途中に読む物）。上位の program の S4-4b-10 の行と、「S4-3c-2 から移送した入力」「S4-3c-3 から移送した入力」の lock を狭める行の項。code の事実はこの文書の §2（`e693748b`）ではなく着手の時の head と 13 章「DIST transport と disk cache の境界」「壊れと片付け」「保持の根と利用の順」で読み直す。新しい A1 なので、利用者の入力の表・目的レビュー・分割の検討・不変条件と成立条件を適用する。
  - 引き継ぐ commit: この票を含む commit（実値は起動の指示で渡す）。
  - 必要な権限: Phase A の文書の変更には無い。測定で Unity を動かす時は `AGENTS.md` の Unity Editor の運用に従う。
  - 停止規則: 開始の条件が満たされていなければ止める。人間の凍結（A3）の前に Phase B へ進まない。13 章の契約は計画の段階で書き換えず、実装と一緒に変える。
  - 引き渡さないもの: なし。

## 1. 目的と利用者

- **目的:** OSM を使う開発者が、content の cache の存在を普段は意識せずに、限られた storage の中で継続的かつ安全に開発できる。単位の配信・要求の時点の取得・先読み・複数の revision・手元の編集による上書きを、個別の機能ではなく 1 つの cache の戦略として成り立たせる。
- **利用者:** (a) 編集する開発者（1 台の PC に複数の checkout を持ちうる）。(b) 遊ぶだけの人（source を持たず、content だけで Play する）。(c) host application を作る人（cache root・予算・「今の作業に要る revision」を決める code を書く）。(d) 観測の UI と明示の操作を作る S5 の担当。
- **この計画が答える問い:** 開発者が cache を操作しなくても、(1) 今の作業に要る content が容量の圧力で消えず、(2) 要らなくなった物が上限の中で回収され、(3) 壊れた・半端な状態が次の取得で自動で直り、(4) それらが検証していない bytes を使わないことと、使用中の物を消さないことを崩さずに成り立つか。
- **目的でないもの:** 性能の最適化の実装そのもの（費用は評価し、測ってから決める。§6 の S4-3c-4）。cache を作り直すこと。取得元の側の保持（publish した物の掃除）。
- **使われ方の違いは選択に出て、cache には出ない。** 利用者ごとの違いは「どの部分を、どの頻度で新しくするか」である（毎日 head を追う人、担当の外を固定して担当だけ手元で上書きする人、軽い data だけ追って重い背景は固定したい人）。これは選択の性質で、粒度は配布の分け方が決める。pin と選んだ base の記録は contentSet と target ごとに 1 件なので、頻度を変えたい部分は別の contentSet として出す事になる。単位が分けるのは「いつ取るか」で、「どの版か」ではない（1 つの revision の単位は一緒に進む）。cache は部分ごとの頻度の設定を持たない。cache が負うのは、選択が決めた物を消さないこと（§3.2 の根）と、選択が進んだ時の取り直しを小さくすること（§3.2 の「追従の費用」）である。

## 2. 現況（base `e693748b`）

### 2.1 仕組み

cache root の下は `installed/<contentSet>/<revision>`（単位は `<revision>.u.<unit>`。どちらも 1 つの entry）、`staging/<guid>`、`tombstone/<guid>`、`indexes/`（索引の写しと単位の記録の写し）、`control/`（`transaction.lock` と `known-good.json`）である。process をまたぐ利用と削除の調停は、cache root の外（`LocalApplicationData` の `OneStarMaker/RevisionLocks`）の file の共有・排他の open で行う（`RevisionProcessLease`、`ContentRevisionGate`）。規則の正本は 13 章「DIST transport と disk cache の境界」「単位の索引と取得」。

- **入れる:** `ContentInstaller` が staging に全 file を写し、size と SHA-256 と file の集合を検証し、同じ volume の rename で公開する。公開した entry は書き換えない。
- **守る:** 追い出さないのは、`known-good.json` の entry、今回の対象、呼び手がその 1 回に渡した保護の列、削除の lease が取れない（登録中・読み中の）entry。
- **消す:** 予算を超える書き込みの直前にだけ、`installedUtc` の古い順に消す（`ContentEvictionPolicy`）。削除は排他の lease を取り、tombstone へ rename してから物理に消す。
- **確かめる:** 再利用（既に在る entry）・登録の予約・先読みのそれぞれで、entry の全 file を hash し直す（`InstalledRevisionVerifier` → `ContentDeliveryFiles.VerifyTree`）。写しは常に pin した digest で照合し直し、写しを根拠にしない。

### 2.2 長所（変えない）

1. 公開した entry は immutable で、公開は rename の 1 点。半端な entry が `installed/` に見えない。
2. 同一性は名前ではなく digest（manifest・索引の SHA-256）で結び、cache の中の写しを信頼の根拠にしない。
3. 使用中の entry は、同じ process でも別の process でも消えない（lease）。
4. 書く前に予約し、書き込みで予算を超えない。
5. 単位が目的 build と同じ形の entry なので、install・削除・lease が 1 つの仕組みで済んでいる。
6. 要求を先読みより先にし、先読みは installed の content を消さない。
7. 失敗は code と削除の結果（`ContentDeleteResult`）で構造化されている。

### 2.3 問題

| # | 問題 | 根拠（code と文書） | 利用者に起きること |
|---|---|---|---|
| G1 | **残す物を「いつ入れたか」だけで決める。** 最終利用を記録せず、今の作業に要る revision を守る根が製品に無い | `ContentEvictionPolicy.Select` は `InstalledUtc` 順。`MarkKnownGood` の製品の呼び手は 0 件（test だけ）。`known-good.json` は contentSet ごとに 1 件で、単位の revision（索引の digest と単位の組）を表せない | 毎日使っている base が、後から入った別の目的・別の checkout の revision より先に消える。取得元に届かない時は Play できなくなる |
| G2 | **掃除の入口が、予算を超える書き込みの直前だけ。** | `Evict` の製品の呼び手は 0 件。`MakeRoom` は install と写しの書き込みからだけ走る | 予算いっぱいまで溜まり続け、空ける操作が無い。回収は取得の待ちの中で起きる |
| G3 | **片付けの失敗が、取得の全体を止めるか、永久に残る。** 壊れた receipt が 1 つあると全ての確保が `InstallConflict`。印の無い staging・印の読めない tombstone は消えずに使用量に数え続ける。残った tombstone は同じ identity の取り直しを拒む。最後の単位の追い出しで写しが残る | `MakeRoom` の `CorruptPaths.Count != 0` の throw、`CleanupStaging` / `CleanupTombstones` の catch、`RejectRequestedTombstone`、13 章「まだ保証しないこと」 | 1 つの壊れが関係の無い取得まで止め、直す操作も無い。手で directory を消すしかない |
| G4 | **壊れた entry を取り直す道が無い。** 製品の外で file が消えた・変わった entry は、再利用の検証で失敗し続ける | 取得の調停（`ContentAcquisition.ObserveArrival`）は、receipt が読めない・再利用の検証に落ちた entry を `CorruptOrUnverified` と観測して失敗で終える。`ContentInstaller.InstallCore` の `Directory.Exists(final)` の枝も `Verify` が投げて終わる。どちらも隔離も再取得もしない | その revision は、予算の圧力で偶然消えるまで使えない |
| G5 | **先読みの保証が「先読みが無かった時と同じ」という反実仮想で書かれている。** 成り立つ範囲が狭く、組の途中の失敗の片付けが未定義。投機の印は session の memory だけにある | 13 章「単位の追加」の「先読みが要求を悪くしない範囲」「保証しないこと」、`ContentUnitSupply` の `_speculative`・`_acquireOrder` | 前の Play が先読みして使わなかった単位が、次の Play では普通の entry として残り、使っている物を先に追い出しうる |
| G6 | **cache root 全体の lock を、取得元からの読みの間ずっと握る。** | `InstallCore` は `AcquireTransaction` の中で全 file を読む。lock は待たずに `Busy` を返す | 取得は 1 本ずつ。走っている先読みが要求と別の Editor を待たせる。取得の間は観測（`Inspect`）も `Busy` |
| G7 | **同じ bytes を使うたびに全 hash し、確保のたびに全ての木を歩く。** | `VerifyTree` の全 file の SHA-256。再利用の検証（`ValidateInstalled`）は 1 回の呼び出しで 2 回 hash する。`MakeRoom` は `InspectUnsafe`（entry ごとに木を歩く）と `MeasureManagedBytes`（4 つの木を歩く）を呼び、削除のたびに数え直す | 取得が要らない Play でも entry ごとに 3〜4 回、取得を経ると 5〜8 回の全 hash が走る。取る bytes が 0 の要求の所要のほぼ全てが検証である（回数と値は §2.4） |
| G8 | **予算が cache root の性質ではなく、呼び出しごとの引数。** | `ContentInstallRequest.DiskBudgetBytes`、`Evict(budgetBytes)`。cache root の既定は Windows の user ごとに 1 つで checkout をまたいで共有するが、予算の設定は checkout ごとに在る（§2.4 の (5)） | 呼び手ごと・checkout ごとに違う値を渡せる。上限が何かを 1 か所で言えない |

G1〜G5 がこの計画の中心で、G6・G7 は別の変更理由（並行と費用）である。

### 2.4 実測と確かめた事実

**(1) 全 hash の回数。** 以下「H」は、1 つの entry の全 file を 1 回 hash すること（`VerifyTree` の 1 回）。回数は呼び出しの連鎖を code で読んで数えた値で、実行して数えた値ではない。

- **再利用の検証は 1 回の呼び出しで 2H である。** `ContentCacheStore.ValidateInstalled` は `InstalledRevisionVerifier.Verify` と `ReadValidatedManifestInsideLease` を続けて呼び、どちらも `ReadVerifiedManifest` の最後で `VerifyTree` を走らせる。2 回とも transaction lock の中である。2 回目は manifest を返すためだけに在り、1 回目との間に検証の対象は変わらない（保証を変えずに 1H に出来る重複）。

| 経路 | 1 つの entry あたり |
|---|---|
| 単位の revision の Editor Play。cache に在り、候補が見つかる（取得は走らない） | 3H（候補の選択、起動の検証、登録の予約の中の検証） |
| 同。候補が無く、取得が `AlreadyInstalled` を返す | 6H（再利用の検証 2、候補の選択 2 回、起動の 2） |
| 同。空の cache から取得する | 5H（staging の検証 1、候補の選択 2 回、起動の 2） |
| Play の途中で、cache に無い単位を要求する | 2H（staging の検証、足す前の検証）。cache に在って未登録なら 3H |
| 先読みが済んだ単位を要求する | 通算 5H（先読みの時 2、要求の時 3） |
| 単位に分けない目的 build の Play。候補が見つかる | 4H。取得を経ると 7〜8H |

**(2) 実測（`CONTENT_DIRECTORY_BUILD_FACTS.md`。SampleGame、予算 10 GiB）。**

- 単位の大きさは `common` 1,641,647、`OutGameScene` 813,675、`InGameScene` 1,076,212、`Season_Spring` 5,228,422 bytes。
- 先読みが済んだ単位の要求（取る bytes は 0、`alreadyInstalled=1`）の所要は、`InGameScene` で 568 ms、`Season_Spring` で 2,018 ms。内訳は取得（`acquireMs`）421 と 1,361、lease の中の検証（`verifyMs`）128 と 645、登録の区間（`sectionMs`）10 と 7。
- **読み（推定）:** `verifyMs` は 1H に当たり、`acquireMs` はそのおよそ 2 倍強である。上の「再利用の検証は 2H」と合う。つまり取る bytes が 0 の要求でも、所要のほぼ全てが同じ bytes の検証である。hash・木の走査・lock を分けた測定は無い（1H が 5 MB で 645 ms かかる理由も未測定）。SampleGame の値は方式の閾値にしない（上位の program §5.3）。

**(3) transaction lock。** `control/transaction.lock` を `FileShare.None` で開く OS の排他で、別の process にも効く。待たずに `Busy` を返す。

- 握ったまま行う事: 取得元からの全 file の読み（`ContentInstaller.InstallCore`）、再利用の検証（2H）、`Inspect`（全 entry の receipt の読みと木の走査）。
- 1 つの entry の取得（`ContentAcquisition`）は lock を 2〜3 回取り直す（観測、install、install の後の観測）。単位の取得は単位ごとにこれを繰り返し、前後に観測と写しの書き込みが加わる。
- lock は、対象を決める間と、取得の終わりから組の lease を取るまでの間には無い。その窓で別の取得が容量を空けると、検証した entry が消えうる（13 章が今「保証しない」と書いている窓）。

**(4) 残す根拠。** 製品が追い出しから守るのは、その取得の対象、要求と先読みが渡す「登録済みの単位と今の組」、lease を持つ entry だけである。

- `MarkKnownGood` と `Evict` の製品の呼び手は 0 件。`known-good.json` は読まれるだけで、書く製品の code が無い。
- host は「pin」（`ContentPinFile`）と「選んだ base の記録」（`ContentBaseSelection`）を既に持つが、Play の候補の選択にだけ使い、追い出しの保護には渡していない。§3.2 の根は、host が既に持つこの 2 つから作れる。

**(5) cache root と予算。** cache root の既定は `%LOCALAPPDATA%\OSM\ContentCache` で、Windows の user ごとに 1 つ（checkout をまたいで共有する）。予算と cache root の設定は checkout ごとの `UserSettings/OSMContentDelivery.json` に在り、予算の既定は 10 GiB。つまり、共有の root に checkout ごとの予算が渡りうる。単位の起動の予算は、候補を選んだ時点の値が起動の key に写る。

**(6) staging と別の process。** staging は install の lock の区間の中でだけ作られ、掃除も lock の中でだけ走るので、別の Editor の install の途中の staging を掃除が消すことは無い（相手の側が `Busy` で失敗する）。印は directory を作った後に書くので、その間に落ちた残りは印が読めず、`DeleteFailed` を記録するだけで消されない。消す経路は他に無く、使用量に数え続ける。

**(7) 13 章が今「保証しない」と書く cache の項目と、この計画の受け先。**

| 13 章の項目 | 受け先 |
|---|---|
| 印の前に失われた staging、壊れた install を直す操作、`Evict` と known-good の入口が無い | S4-3c-2（前の 2 つ）、S4-3c-3 |
| 投機の単位が組に入ると回収できない。組が途中で失敗した時の片付けの規則が無い | S4-3c-3 |
| 同じ cache root への同時の取得は後の方が失敗する。転送の間は他の install と `Inspect` が `Busy`。lock の無い窓で検証した revision が消えうる。別の process との競り | lock を狭める行 |
| `VerifyTree`・容量の確保・公開の rename は取消を見ない区間で、長さは未測定 | S4-3c-4 の測定に含める |
| 取得の途中の domain reload | この計画では扱わない（受領先は上位の program のまま） |

### 2.5 S4-3c-2 に移送された入力

上位の program §8 の S4-3c-2 の行と、「S4-3c・S4-3d・S4-4b-1・S4-4b-2・S4-4b-3・S4-4b-4・S4-4b-6 から移送した入力」の S4-3c-2 の項、§10 の U11 の (t)・(ab)・(al)・(ay)。項目ごとの扱いは §6.3 に書く。

## 3. あるべき姿

### 3.1 原則

1. **cache は導出した状態である。** 正は取得元の bytes と、利用者が pin した digest にある。cache root の中身は、使用中でなければいつ消えても正しさを失わず、失うのは時間だけである。
2. **使う時は閉じ、片付ける時は開く。** 検証していない bytes を Unity に渡さない（今のまま）。一方、片付けの都合（壊れた receipt、残った staging、読めない印）で取得を止めない。分からない物は隔離して取り直す。
3. **操作ごとに完全な巻き戻しを作らず、掃除が収束させる。** 各操作が守るのは 2 つの安全の条件（検証していない物を使わない、使用中と根を消さない）だけにする。途中で落ちた・失敗した後の半端な状態は、冪等な掃除（以下 sweep）が次の機会に一貫した状態へ寄せる。
4. **残す物は、根からの到達と最終利用で決める。** 入れた時刻では決めない。
5. **公開の後に変わる記録は `control/` に置き、`installed/` の下には書かない。** entry を immutable に保つことが、将来の content hash による共有（hardlink）と、今の lease の単純さの両方の前提になる。記録は失っても作り直せる写しとして扱う。
6. **費用は信頼の境界で払う。** 外から来た bytes は必ず全 hash する。自分が検証して公開した物を使うたびに同じ費用を払うかは、測って決める。

### 3.2 保持: 何を、なぜ、いつまで

entry（revision 全体か、1 つの単位）ごとに 1 つの分類を持つ。上ほど先に消す。

| 分類 | 何か | いつまで |
|---|---|---|
| ごみ | staging の残り、tombstone、installed の単位が 0 の revision の写し、receipt が読めない・identity と合わない entry | 次の sweep まで |
| 投機 | 先読みが入れて、要求が一度も取っていない単位 | 容量が要る時に最初に消す。要求が取ったら「利用済み」へ移る。Play をまたいで投機のまま |
| 利用済み（根なし） | 要求・Play で使ったが、どの根にも属さない entry | 最終利用の古い順に消す |
| 根 | host が「今の作業に要る」と書いた revision の、installed の entry（投機を除く） | 根が更新されている間。更新の止まった根（消えた checkout など）は期限で外れ、利用済みへ落ちる |
| 使用中 | 登録・読み・取得の lease を持つ entry | lease を返すまで。どの規則でも消さない（今のまま） |

- **根は保持だけに使い、選択に使わない。** 「known-good の自動適用はしない」（04 章 §4.7、35 章）は変えない。どの revision で Play するかは、今どおり pin・取得元の head・host の選択が決める。
- **根は host の保持の意思**で、lease でも選択の正本でもない。根の持ち主は host が渡す不透明な名前（checkout と目的）で、Framework は checkout を知らない。1 人の持ち主は contentSet ごとに「今の pin」と「最後に起動に成功した revision」を持てる。守る集合は、全ての持ち主の根の和である。今の `known-good.json`（製品の呼び手が無い）を、この形に作り替える。
- **根の寿命:** 「今の pin」の根は、host が選択を評価するたび（Play の押下、候補の選択）に宣言し直す。取得の前に書くので、まだ cache に無い revision を指してよい（取得の成功から根を書くまでの窓を作らない）。既に cache に在る pin を選び直した時も、同じ所で更新される。pin を変えた・外した時は、古い根をその場で外す。「最後に起動に成功した revision」は起動の成功の時だけ更新し、起動の失敗では変えない。期限は持ち主の最後の活動（宣言し直した時）から数えるので、使っている checkout の根は Play の成功が無くても切れない。期限で外れるのは、活動の止まった持ち主（消えた checkout など）の根だけである。
- **単位:** 根は revision（単位の revision なら索引の digest）を指し、守るのはその revision の installed の単位のうち投機でない物。revision の一部だけが在る状態（`Partial`）は正常で、要求の時点の取得が埋める。
- **根と使用中だけで予算を超える時**は、何も消さずに `BudgetUnsatisfied` を返し、何が容量を持っているかを結果に入れる（予算が今の作業に足りていない。直すのは予算の値で、cache ではない）。
- **予算は cache root に 1 つ。** 今は checkout ごとの設定の値が呼び出しごとに渡り、同じ root に違う値が来た時の答えが無い（§2.4 の (5)）。root の設定として 1 か所に置き、違う値が渡った時は検出して知らせる。小さい方を黙って適用しない。置き場と、公開の型を変えるかは S4-3c-3 の A1 が決める。
- **追従の費用（重複と共有）:** 単位の identity は revision の名前を含む（`<revision>.u.<unit>`）ので、revision を 1 つ進めると、中身が同じ単位も別の entry として取り直す。cache に revision をまたぐ file の共有は無い（今は entry ごとに bytes を持つ。開発では重複を許す、という上位の program §5.3 の当面の方針）。head を頻繁に追う人にとっては、容量より、この取り直しの時間と bytes が主な費用になる。減らす手段は 2 つある。
  - (a) 配布の側で、変わる頻度の違う部分を別の contentSet に分ける。cache の変更は要らない。ただし Play の入口は今、base を 1 つ選んで手元の上書きを重ねる形で、複数の contentSet を別々の revision で重ねる入口は見当たらない（§12）。要るのは選択と合成の側の行である。
  - (b) content hash で保存と取得を共有する（object の置き場と hardlink。使用量は link を数えて測る）。原則 5 を守れば後から足せる。
  - この計画ではどちらも作らない。着手の判断は、上位の program が owner に残した「配布と保存を hash でまとめるか」の決定（実データの集計の後）に従う。その集計で見る量は、保存の重複ではなく「revision を 1 つ進めた時に取り直す bytes のうち、前の revision と同じ bytes の割合」にする。既存の build の履歴から安く取れるなら、実装と切り離して集計だけを早めに行う（取れるかは §12）。

### 3.3 整合性と修理

- **sweep（冪等、transaction の中）:** (1) `staging/` の下を消す。(2) `tombstone/` の下を消す。(3) `installed/` の下で破損が確定した entry（下の「破損の区別」）を、削除の lease が取れた時だけ隔離して消す。(4) `indexes/` の下で、installed の単位が 0 の revision の写しを消す。(5) cache の `control/` の記録（根・最終利用・投機の印）の中身が壊れていれば、捨てて空から始める。消せなかった物は結果に残し、次の sweep が続きを行う。走る時点は、容量の確保の前、明示の操作、Editor の合間。
- **数え方:** 容量を返したと数えるのは、物理に消えた bytes だけである。tombstone へ rename しただけの物は使用量に残す。
- **記録を失った間:** 根の記録を失うと、host の次の活動が根を宣言し直すまで、保持の保証が失われる（順は最終利用だけで決まる）。取得元に届かない時の Play を無条件には保証しない。host の pin の file は cache の記録ではなく host の入力なので、sweep は触らない（読めない pin は今どおり host が失敗として示す）。
- **破損の区別:** 自動で隔離するのは、破損が確定した物だけである。
  - **確定した破損:** bytes を読めた上で、receipt の構文か欄が不正・置き場と合わない、manifest の digest が期待と違う、file が無い（存在しないと確かめられた）、size か hash が違う。
  - **判定できない:** open・read が一時的な理由で失敗した（共有違反、access denied、I/O の失敗、取消）。隔離せず、構造化した結果で返し、次の機会に判定し直す。一時的な障害を、有効な cache の消失に変えない。
  - **identity の衝突:** 同じ revision の名前で digest が違い、それ自身は検証を通る entry（取得の調停の `DifferentDigest`）。破損ではないので置き換えず、今どおり構造化した失敗で返す（別の checkout の有効な pin を互いに追い出さない）。
  - 削除の lease は、壊れた receipt の自己申告に依らず、path から決まる identity で同定する。同定できない entry は消さない（§12）。
- **先読みの経路は installed を直さない。** 先読みの確保は、今どおり staging と tombstone の掃除だけを行い、sweep の (3) と下の自動の修理を行わない。壊れた対象に当たった先読みは諦め、要求の経路が直す。「先読みは installed の content を消さない」（S4-4b-6）は、S4-3c-2 の後も文字どおり成り立つ。S4-4b-6 の I2 は、S4-3c-3 が置き換えるまで有効な契約として残す。
- **置き場の所有:** `staging/`・`tombstone/` の下は、root の包含と reparse point の検査を通れば Framework の物として扱い、印の有無で消す・消さないを分けない（印を書く前に落ちた残り（U11 の (t)）がこれで消える）。今の直列化（install は transaction を握る）が前提で、lock を狭める時は staging の生存の lock に置き換える（§6 の撤去の条件）。
- **取得の中の自動の修理:** 要求と Play の取得で、再利用の検証が確定した破損を見つけた entry は、削除の lease が取れればその場で隔離し、同じ取得の中で 1 回だけ取り直す。lease が取れない（使用中）時と、判定できない時は今どおり失敗し、障害が無くなった後の取得で直る。
- **自動と明示の境界:** 自動で行うのは「破損が確定した物と、Framework の置き場（staging・tombstone）の残りを消して、取り直す」こと。利用者の明示の操作に残すのは、時間や通信を大きく使う物と、根を越えて消す物だけである: `Verify`（全 entry の全 hash）と `Clear`（使用中を除いて全て消す）。「壊れた install を直す操作」は作らない（自動で直るので、操作として要らない）。
- **登録中との競合:** 登録・取得の lease を持つ entry は、sweep も修理も明示の操作も触らない。結果は `DeferredBusy` で返す（今の型のまま）。登録の後に製品の外で file が消えた場合は保証しない（読むのは Unity で、cache は間に居ない）。次の Play の検証が見つけて直す。

### 3.4 要求の時点の取得と先読み

- **保証を置き換える。** 「先読みの無い時と同じ」（S4-4b-6 の I2）をやめ、順序の保証にする: (a) 先読みは installed の content を消さない（今のまま）。(b) 要求の確保は、投機の entry を、利用済み・根の entry より必ず先に回収する。(c) 投機の entry が回収を拒まれた（lease）時に代わりに消えうるのは、根でも使用中でもない entry だけである。(d) 先読みの失敗・停止は要求を失敗させない（今のまま）。
- **投機の印を cache の記録に置く。** Play をまたいで効き、別の session の先読みの残りも先に回収できる。供給の memory の列（`_speculative`、`_acquireOrder`）を無くせるかは A1 で確かめる。分類の移り方の不変条件は 2 つ: 利用済みの entry を、別の session の先読みが当たっただけで投機に戻さない。取り直した entry は古い分類を引き継がず、その取得の理由から決める。投機から利用済みへ移す時点（要求の取得の成功か、session の登録の成功か）は S4-3c-3 の A1 が決める。
- **完全な巻き戻しは保証しない。** cache の原子性は entry（単位）ごとで、組の all-or-nothing は登録（session）の性質である。組が途中で失敗した時、入った単位は検証済みの cache として残り（次の要求は取り直さない）、確保で消えた entry は戻さない（取り直せる）。戻すには消した bytes を取っておく場所が要り、容量を空ける目的と矛盾する。
- **無駄な回収を減らす。** 組の確保は、最初の単位を入れる前に、組が足す bytes（単位の content、索引と単位の記録の写し、staging の予約）が「回収できる物を全て回収すれば入るか」を確かめる。回収できる物には、根・使用中・既に登録した組・消せなかったごみを入れない。入らないと分かった組は、正常な entry を 1 つも消さずに失敗する。確認の後に別の process が lease や容量を取った場合と、I/O・取得元の失敗による途中の失敗は防がず、巻き戻しも保証しない（上の規則で収束する）。組の全体を 1 つの transaction にはしない。
- **走っている先読みを要求で止める形**は、S4-4b-10 が持つ（lock を狭める S4-3c-5 の後）。

### 3.5 性能と費用

- 今の設計は、同じ entry を「入れた時」「再利用の時」「登録の時」に全 hash し、確保のたびに全ての木を数える（§2.4 に回数と値）。安全のための費用が、cache の大きさと Play の回数の積で増える形である。
- 保証を変えない重複: 再利用の検証の 2 回の hash（§2.4 の (1)）は 1 回に出来る。S4-3c-2 が同じ枝（再利用の検証と隔離）を書き換えるので、そこで直す。
- 余地: (i) 全 hash の結果を `control/` の検証の印（file ごとの size と更新時刻の指紋）に残し、再利用と登録は指紋の照合で済ませる。全 hash は、install・指紋の不一致・明示の `Verify`・古い印の時だけ走らせる。(ii) entry の bytes を記録から足し、木を歩くのは sweep と不一致の時だけにする。
- 失う物: 更新時刻と size を保ったままの書き換え・劣化は、次の全 hash まで見つからない。これは性能の改善ではなく、保証の変更である（登録の前の検証が見つけていた破損を、見つけなくなる）。登録の後の外部の変更を今も保証していないことは、登録の前の検証を省く根拠にしない。
- この計画では実装を必須にしない。先に測る（hash の回数と bytes、file の open と列挙、lock を握る区間の内訳を、cold と warm で。S4-3c-2 の重複の除去の前後も取る）。検証を省く形へ進むかは、測定の後に owner が決める。決めるまでの既定は全 hash のままである（§6 の S4-3c-4、§10）。§3.2・§3.3 の記録の置き場（`control/`）は、印を後から足せる形にする。

## 4. 現況から理想までの距離

| 項目 | 今 | あるべき姿 | 距離 | 所有 |
|---|---|---|---|---|
| 片付けの失敗 | 止まるか残る（G3） | sweep が収束させる | 中。`MakeRoom` の前段の作り替えと、壊れを止める契約の変更 | S4-3c-2 |
| 壊れた entry | 使えないまま（G4） | 隔離して取り直す | 小。取得の調停は既に `CorruptOrUnverified` を観測として分けているので、その枝と installer の再利用の枝に隔離を足す | S4-3c-2 |
| 明示の操作と観測 | `Evict`・`Inspect` は在るが呼び手が無い | `Clear`・`Verify`・状態の読み口 | 小（口）。UI は S5 | S4-3c-2 |
| 残す物の決め方 | 入れた時刻（G1） | 根と分類と最終利用 | 中。`control/` の記録 2 つと、順の規則 1 か所 | S4-3c-3 |
| 合間の回収 | 無い（G2） | `Trim` と、host・Editor adapter が呼ぶ時点 | 小 | S4-3c-3 |
| 先読みの保証 | 反実仮想（G5） | 順序の保証と、巻き戻さない宣言 | 中。凍結済みの保証と test の期待の置き換え | S4-3c-3 |
| 検証と集計の費用 | 使うたびに全部（G7） | 信頼の境界で払う | 測ってから | S4-3c-4 |
| lock の範囲 | 取得の全体（G6） | 予約と公開の短い区間 | 大。並行の設計 | S4-3c-5（S4-4b-10 の前提） |
| 予算の持ち方 | 呼び出しごと・checkout ごと（G8） | root に 1 つ。違う値は検出して知らせる | 小〜中。置き場と、公開の型を変えるかは A1 | S4-3c-3 |
| 追従の費用（revision を進めた時の取り直し） | 中身が同じ単位も取り直す | 配布を頻度で分けるか、content hash で共有する（§3.2） | 大。owner の未決定に従う。先に「同じ bytes の割合」を集計する | 行を置かない（配布と選択の側、または後の object store） |

変えない物は §2.2 の 7 つ。install の経路・lease・tombstone への rename・単位の entry の形・取得元と調停（`ContentAcquisition`）・索引と写しの照合は、そのまま使う。

## 5. 設計案の比較

| 案 | 中身 | 目的に対して | 費用と危険 |
|---|---|---|---|
| A. 積み残しを個別に埋める | `MarkKnownGood` と `Evict` に呼び手を足し、修理の操作と、写し・staging の失敗の経路の手当てを足す | 届かない。入れた時刻の順のままなので、使っている base が先に消える。壊れは操作を知っている人しか直せない。先読みの保証は狭いまま | 小さい。ただし失敗の経路ごとの手当てが増え続ける |
| **B. 根と最終利用、収束する掃除（推奨）** | §3。今の store の上で、保持の規則と片付けの規則を 1 つずつに作り替える | 届く。普段は操作が要らず、壊れは取得が直す | 中。自動の削除の範囲と凍結済みの保証が変わる（§10） |
| C. content hash の object store へ作り替える | `objects/<sha256>` と hardlink の entry、参照で回収、blob ごとの lock | 届き、重複・並行・file 単位の修理まで解く | 大。hardlink の使用量の集計、Unity の directory の形との両立、移行。重複の利得は実 project で測れていない |
| D. 追い出しをやめ、明示の掃除だけにする | 予算を警告に変える | 届かない。容量の上限が利用者の作業になる | 小 |

B を推奨する。B は C を妨げない（原則 5）ので、C は利得を測れた時に B の上に足す。A の項目は B の結果として全て片付く（§6.3）。

## 6. スライスと範囲

### 6.1 列

| 順 | スライス | 答える問い | risk | 開始の条件 |
|---|---|---|---|---|
| 1 | **S4-3c-2 収束する掃除と自動の修理**（完了、2026-12-09、PR #255。結論は上位の program §5.3「壊れた cache の片付けと取得の中の修理」、契約は 13 章「壊れと片付け」、実測は `docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`「壊れた単位を要求の取得が直す」、後続は上位の program の「S4-3c-2 から移送した入力」） | cache が壊れた・半端な状態から、利用者の操作なしに、関係の無い取得を止めず、次の取得で一貫した状態へ戻るか | high | この計画のマージの後（§10 の D-1 は採用済み） |
| 2 | **S4-3c-3 保持の根と最終利用**（完了、2026-12-10、PR #257。結論は上位の program §5.3「保持の根と最終利用」、契約は 13 章「保持の根と利用の順」と「単位の追加」の「先読み」、host が根を書く時点は 35 章「cache の保持の根」、実測は `docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`「保持の根が Play に使った単位を残す」、後続は上位の program の「S4-3c-3 から移送した入力」） | 今の作業に要る content が容量の圧力で消えず、要らない物（特に使われなかった先読み）から先に回収されるか | high | S4-3c-2 の Phase D（§10 の D-2・D-3 は採用済み） |
| 3 | **S4-3c-4 検証と集計の費用**（完了、2026-12-10、PR #259。risk は測定の後に high に決めた。結論は上位の program §5.3「検証と集計の費用」、契約は 13 章「DIST transport と disk cache の境界」の hash の段落と「壊れと片付け」の「使用量」・「保持の根と利用の順」の「予算だけの読み」、実測は `docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`「検証と集計の費用」、後続は上位の program の「S4-3c-4 から移送した入力」。検証を省く形は採らない（§10 の D-4）） | 全 hash と木の走査を信頼の境界に寄せて、検証の信頼を保ったまま待ちを減らせるか | 測定の後に決める | S4-3c-3 の Phase D。先に測る。検証を省く形へ進むかは、測定の後に owner が決める（保証の変更） |
| 4 | S4-3c-5 lock を狭める（Phase A。branch `claude/s4-3c-5-cache-lock`、HANDOFF は [CONTENT_CACHE_LOCK.md](CONTENT_CACHE_LOCK.md)） | 取得元からの読みの間 cache root の lock を握らずに、予約と公開の安全と、install の途中の staging の生存を保てるか | high | S4-3c-4 の Phase D（済み、2026-12-10）。2026-12-10 に owner が S4-4b-10 の前提から独立の行に移した（S4-4b-10 の開始の条件は当面満たせず、S5 の取得の途中の観測、合間の回収の background 化、別の process との競りもこの行を待つ） |
| — | 観測の UI と明示の操作の menu | — | — | S5（契約は §9.3） |

S4-3c-2 を 2 つに分ける理由: 片付け（何が壊れていても収束する）と、保持（何を残すか）は、変わる理由・危険・確かめ方が独立である。先に片付けを置くのは、保持の記録（根と利用の記録）自体を「失っても動く写し」として扱う土台になるからである。上位の program の行の risk（normal）は high に上げる（自動の削除の範囲と、失敗の時に拒否する契約を変えるため）。

### 6.2 S4-3c-2 の範囲

- 入れる: sweep（§3.3 の (1)〜(5)）、容量の確保の前段を sweep に置き換えること、壊れた receipt で確保を止める throw をやめること、再利用の検証の失敗の後の隔離と 1 回の取り直し、再利用の検証の 2 回の hash を 1 回にすること（同じ枝。保証は変えない）、破損の区別（確定した破損・判定できない・identity の衝突。§3.3）、Framework の公開の口 `Clear`・`Verify`、状態の読み口（entry・ごみの bytes・最後の sweep の結果。取得の途中でも読める観測用の読みを足すかは A1）、SampleGame の入口の理由の文（cache が読めない時に pin の行を足す）。
- 入れない: 追い出しの順（S4-3c-3）、根（同）、検証の省略（S4-3c-4）、先読みの経路での installed の修理、同じ名前で digest の違う entry の置き換え、lock の範囲、UI。
- 妥協と撤去の条件: `staging/` を置き場の所有で全て消す規則は、install が transaction を握る今の直列化に依る。lock を狭める行（S4-3c-5）が、staging の生存の lock に置き換える。

### 6.3 移送された入力の扱い

| 入力 | 扱い |
|---|---|
| known-good の昇格の呼び手 | 単独の呼び手は足さない。S4-3c-3 で根に作り替え、host が Play の起動の成功の後に書く |
| cache の掃除の入口（`Evict` の呼び手） | 通常は取得の確保が回収する。合間と明示は S4-3c-3 の `Trim`、全消しは S4-3c-2 の `Clear` |
| 壊れた install を直す操作 | 操作として作らない。S4-3c-2 の sweep と、取得の中の自動の修理 |
| 印を書く前に失われた staging（U11 の (t)） | S4-3c-2。置き場の所有で消す |
| pin がある時に `Inspect` が失敗した時の理由の文 | S4-3c-2。文に pin の行を足す。取得の途中の `Busy` 自体は lock を狭める行まで残る |
| 索引の写し・単位の記録の写しの掃除の失敗の経路 | 失敗の経路は直さない。S4-3c-2 の sweep の規則（installed の単位が 0 の revision の写しはごみ）で消える |
| known-good と掃除の入口が単位を扱う形 | S4-3c-3。根は revision（索引の digest）、守るのは installed の単位。`Partial` は正常 |
| 製品の外で installed の file が消えた時 | S4-3c-2。取得の検証が見つけ、隔離して取り直す。登録の後に消えた場合は保証しない |
| 先読みと要求の組の副作用 (1)〜(3) | S4-3c-3。保証を §3.4 の順序に置き換える |
| 同 (4) 組が途中で失敗した時の片付け | S4-3c-3。巻き戻さないと決め、13 章に書く |
| 同 (5) 回収の拒否と一時的な失敗の policy | S4-3c-3。拒まれた entry は飛ばして次へ（今のまま）。組の合計の事前の確認を足す |
| 別の process との競り（U11 の (ab)・(al)） | lock を狭める行。それまで今どおり保証しない。sweep は別の process の使用中を lease で避ける |
| 索引の写しの path の規則の重複（U11 の (ay)・(an)） | この計画では触らない（asmdef の参照を伴う別の設計判断）。受領先は今のまま |

## 7. リスク

| # | リスク | 起きること | 抑え方 |
|---|---|---|---|
| K1 | 自動の隔離が有効な entry を消す | 取り直しが要る。取得元に届かなければ作業が止まる | 隔離を確定した破損に限る（§3.3 の区別。一時的な読みの失敗と identity の衝突は隔離しない）。使用中は path から同定した lease で外し、同定できなければ消さない。消した物と理由を結果と log に残す |
| K2 | 根が付かない・外れない | 付かなければ今より悪くはならない（最終利用の順）。外れなければ容量が詰まる | 根の期限、根と使用中だけで超える時の結果の中身、`Clear` |
| K3 | 凍結済みの保証と test の期待を変える | 13 章の「破損 receipt は削除を止める」と S4-4b-6 の I2 と、その test（`ContentInstallerTests`、`ContentDeliveryFailureMatrixTests`、`ContentUnitPrefetchReclaimOrderTests` ほか）が変わる | owner の確認（§10）。変える期待を A1 で列挙し、誤った実装の patch で新しい規則を名指しの test に結ぶ |
| K4 | 最終利用に壁時計を使う | 時計の逆行・同値で順が変わる（S4-4b-6 は論理の順でこれを避けた） | 粒度を粗く（日）し、同じ session の中の順は論理の順を残すかを A1 で決める |
| K5 | Windows で消せない file（Unity や監視の tool が握る） | ごみが残る | 消せなかった物は次の sweep が続ける。今の移動の再試行を使う |
| K6 | 範囲が膨らむ | 2 つの high のスライスが長引く | 費用と lock を gate つきで後ろへ置いた。保持と片付けを分けた |

## 8. 成立の判断

**S4-3c-2（片付け）。** 壊れの種類ごとに、同じ 3 つを確かめる。種類: 印の在る staging・印の無い staging、印の読める tombstone・読めない tombstone、receipt が無い・壊れた・別の identity を指す entry、content の file が消えた・変わった entry、installed の単位が 0 の revision の写し、読めない `control/` の記録。

以下の「障害が無い時」は、取得元に届き、実の容量が足り、lease と OS が削除を拒まない時を指す。

1. 成立: その壊れを入れた cache で、関係の無い revision の取得が、残りの予算に入る限り成功する。
2. 成立: 障害が無い時、壊れた revision 自身の取得が、利用者の操作なしに 1 回で `Acquired` になり、登録の検証を通る。
3. 成立: 障害が無い時、1 回の sweep の後、使用量にごみが数えられていない。
4. 成立: 障害が在る時（削除の lease を別の process が持つ、物理の削除が失敗する）は、消せなかった物を結果（`DeferredBusy` など）に残し、その bytes を使用量に数え続ける。tombstone へ rename しただけの物を、返した容量に数えない。障害が無くなった後の次の sweep で 3 が成り立つ。
5. 不変: 登録・読み・取得の lease を持つ entry（別の process の lease を含む）は、sweep・修理・`Clear`・`Verify` のどれでも消えない。
6. 不変: 隔離と取り直しの間に書き換えられた entry を、登録は今どおり拒む（検証していない bytes を使わない）。
7. 不変: install・削除・sweep の各段のどこで落ちても、次の sweep の後は 1〜4 が成り立つ（file の操作の列の各切れ目に失敗を注入する。`MoveDirectory` は既に差し替えられる）。
8. 不変: 有効な entry の receipt や file の読みが一時的に失敗しても（共有違反、access denied、取消を注入する）、その entry は消えない。
9. 不変: 同じ revision の名前で digest が違い、検証を通る entry は、置き換えられない。
10. 不変: receipt が壊れていて、別の process が lease を持つ entry は消えない。
11. 不変: 先読みの確保は、壊れた entry を含めて installed を消さない。
12. 実機: SampleGame の単位の revision で、installed の単位の file を 1 つ消してから Play を押し、操作なしに季節へ入る（上位の program §9.1 の基盤の case）。

誤って合格する例: 壊れた entry を「見ない」ことで 1 を通す実装（3 と 2 が落ちる）。使用中を含めて全部消すことで 3 を通す実装（5 が落ちる）。読めなかった物を全て破損として消すことで 2 を通す実装（8 が落ちる）。rename の時点で容量を返したと数えることで 3 を通す実装（4 が落ちる）。

**S4-3c-3（保持）。**

1. 成立: 根の付いた古い revision と、根の無い新しい revision が在る cache に、予算を超える取得を入れると、消えるのは根の無い方である（今の順では逆になる）。
2. 成立: 取得元を止めた状態で、別の目的の取得が容量を使った後でも、根の付いた revision で Play に入れる（根の記録が無事な時。記録を失った間はこの保証は無い）。
3. 成立: 前の Play の先読みが入れて使わなかった単位は、次の Play の要求の確保で、利用済みの entry より先に消える。
4. 成立: 更新の止まった根は期限の後に外れ、その entry が回収の候補に入る。
5. 不変: 根と使用中だけで予算を超える時は何も消さずに失敗し、結果が容量の持ち主を示す。
6. 不変: 最初の確認で入らない組は、追い出しが 0 件のまま失敗する。確認の後に回収を拒まれた組は、巻き戻さずに失敗し、入った単位は検証済みの cache として残る（2 つを別の case で確かめる）。
7. 不変: `control/` の記録を消しても・壊しても、取得と Play は失敗しない（保持の保証が失われ、順が最終利用の無い形へ落ちるだけ）。
8. 不変: 根は選択を変えない（根だけが在って pin が別の revision を指す時、Play は pin の revision を選ぶ）。
9. 実機: SampleGame の Play の成功の後に根が書かれ、2 の筋を 1 回通す。
10. 成立: 2 人の持ち主が別の revision を根にした時、どちらの根も守られる（和）。
11. 成立: pin を変えた・外した時、古い根はその場で外れ、その entry が回収の候補に入る。
12. 成立: 期限の前に活動（選択の評価）が在れば根は延び、Play の成功が無くても切れない。
13. 成立: 同じ root に違う予算が渡った時の答えが 1 つに決まり、検出して知らせる（小さい方を黙って適用しない）。
14. 不変: 利用済みの entry は、別の session の先読みが当たっても投機に戻らない。取り直した entry は古い分類を引き継がない。

**S4-3c-4（費用）。** 着手の前に、cache の大きさを変えて、Play 1 回の全 hash の回数・bytes・所要と、確保 1 回の木の走査の所要を、file の open と列挙・lock を握る区間の内訳つきで、cold と warm で測る。検証を省く形へ進むかは、その値を見て owner が決める。着手したら: size か更新時刻の変わる書き換えは必ず見つかること、印を消すと全 hash に戻ること、明示の `Verify` が印に依らないこと、待ちの値が測定の値に対して減ること。

## 9. 責務

### 9.1 誰が決め、誰が操作するか

| | 決めること | 操作すること |
|---|---|---|
| Framework（Runtime の配信の層） | 置き場と記録の形、lease、sweep、分類と順の規則、検証、結果の型。checkout・目的・VCS を知らない | — |
| Framework の Editor adapter | Editor の中で sweep と `Trim` を呼ぶ時点（起動の後の合間、取得の前）、明示の操作の入口 | — |
| host（SampleGame） | cache root の場所、予算の値、根の持ち主の名前、どの revision が今の作業に要るか（pin と選択。今どおり）、起動の成功の判定 | 根を書く呼び出し |
| 開発者 | 普段は何も決めない。変えたい時だけ予算 | 普段は無し。容量を返したい時の `Clear`、疑わしい時の `Verify` |

### 9.2 Editor と Player

- **共通:** 置き場の形、lease、sweep、分類と順、検証、結果の型。同じ store を使う。
- **Editor に固有:** 根の持ち主が checkout と目的であること、複数の checkout が 1 つの root を分け合うこと、domain reload による取消、合間の回収の時点。
- **Player に固有:** 根の持ち主は app の install の 1 つで、「最後に起動に成功した revision」の重みが大きい。予算は platform の storage の事情で決まる。sweep の時点は起動の時。今の store は local の NTFS と Windows の target だけを受けるので、他の platform は S4-5 が置き場と lease の手段から決める。この計画は Player の実装を持たない。

### 9.3 S5 へ渡す契約

- **状態の読み口:** entry ごとの contentSet・revision・単位・bytes・入れた時刻・最終利用・分類（根なら持ち主）・使用中か、全体の使用量・予算・回収できる量・ごみの量、最後の sweep と回収の結果。観測値であり、削除の許可ではない（今の `Inspect` の規則）。
- **明示の操作:** `Trim`・`Clear`・`Verify`。どれも entry ごとの結果（消した・使用中で見送った（`DeferredBusy`）・守った・判定できなかった・失敗した）を返す。
- **記録:** 回収と隔離は 1 件ごとに、何を・どの分類から・何のために消したかを log の 1 行に出す（「なぜ消えたか」を後から読める）。
- UI は取得の途中でも状態を読める必要がある。lock を狭めるまでは、観測用の読みが `Busy` になりうる事を S5 の制約とする（S4-3c-2 の A1 が、lock を取らない観測の読みを足すかを決める）。

## 10. owner に返す判断

価値判断が要るのは次の 3 件である。どれも「何を保証し、何を諦めるか」に当たる。外部の計画レビュー 1 巡目は 3 件とも条件つきで採用を推奨し、その条件は下の推奨に取り込んだ（§13）。**owner は 2026-12-09 に、3 件とも下の推奨どおり採用した。**

| ID | 判断 | 推奨 | 選ばない時に変わること |
|---|---|---|---|
| D-1 | 壊れた・持ち主の分からない cache の中身を、「止めて知らせる」（今の 13 章の契約）から「隔離して取り直す」へ変えるか | 変える。cache の中身は取り直せるので、止める利得より、1 つの壊れが全ての取得を止める損の方が大きい。消した物は結果と log に残す。自動で隔離するのは確定した破損だけで、判定できない物と identity の衝突は隔離せずに返す（§3.3） | 変えないなら、S4-3c-2 は「明示の修理の操作」を作る形（§5 の A 寄り）になり、利用者が cache を意識する場面が残る |
| D-2 | 先読みの保証を、「先読みの無い時と同じ」（S4-4b-6 の I2）から、順序の保証（§3.4）と「cache は巻き戻さない」へ置き換えるか | 置き換える。反実仮想の保証は範囲が狭く、広げるには消した bytes を取っておく仕組みが要る。先読みは正常な entry を追い出さない・要求を優先する・登録の原子性は変えない、の 3 つは保つ。I2 は S4-3c-3 が置き換えるまで有効 | 置き換えないなら、S4-3c-3 は I2 の範囲を広げる方向になり、組の単位の巻き戻しの設計が要る |
| D-3 | 何を根にし、更新の止まった根をいつ外すか | 根は「checkout と目的ごとの今の pin」と「最後に起動に成功した revision」。持ち主ごとに宣言・解除でき、期限は持ち主の最後の活動から数える（初期値 14 日。host が変えられる）。根は保持の policy で、lease でも選択でもない | 根を「最後に起動に成功した revision」だけにすれば単純だが、取得しただけでまだ Play していない pin が守られない |

担当が決めた事（異議があればその項目だけ指してほしい）: 案 B を採る。S4-3c-2 を 3 行に分け、片付けを先にする。費用と lock を gate つきで後ろに置く。content hash の共有はこの計画で作らず、妨げない形（原則 5）だけを守る。「壊れた install を直す操作」と known-good 単独の呼び手は作らない。

後で owner に返す判断: S4-3c-4 で、使うたびの全 hash を指紋の照合に置き換えるか（保証の変更。測定の後に返す。決めるまでの既定は全 hash のまま）。**D-4 として返し、owner が 2026-12-10 に答えた: 使うたびの全 hash のままにする（指紋の照合などの検証を省く形は今は採らない）。待ちが実際に困る所まで来たら改めて検討する（PR #259 のコメント）。** S4-3c-4 は検証の回数ではなく実装の定数を下げ（Windows の Editor の native の SHA-256 と列挙の値の走査）、warm の 1H は約 0.8 秒から約 0.25 秒になった（上位の program §5.3）。改めて検討する時の入力（cold の読み、同じ Play の中の 3H を 1H に寄せる形、receipt の識別子）は上位の program の U11 にある。

## 11. 類似事例（2026-12-09 調査。比較の材料で、採用の決定ではない）

公式の文書と設計文書で確かめた範囲だけを書く。この計画の案に対応する型ごとにまとめた。

| 型 | 確かめた事例 | この計画との関係 |
|---|---|---|
| 消さない物を明示の根で示し、根に期限を持たせる | containerd は lease と `gc.root` の label で残す物を示し、lease は期限を持てる（`WithLease` の既定は 24 時間）。Nix は `gcroots` の下の symlink が根。Apple の On-Demand Resources は利用中の request が根で、purge は保存の優先度の低い tag から。Bazel・ccache・Cargo のような build の cache には根が無く、古さと大きさだけで決まる（[containerd](https://containerd.io/docs/2.2/garbage-collection/)、[Nix](https://nix.dev/manual/nix/latest/package-management/garbage-collector-roots)、[ODR](https://developer.apple.com/library/archive/documentation/FileManagement/Conceptual/On_Demand_Resources_Guide/Managing.html)） | §3.2 の根と期限。OSM の cache は「取り直せるが、取得元に届かない時に作業を止めたくない物」を持つので、build の cache より根を持つ側に近い |
| 最終利用を安く・粗く記録する | Bazel（7.0 以降）と ccache は entry に触れた時に file の mtime を更新し、古い順に消す。Cargo は SQLite に最終利用を持ち、更新を溜めてまとめて書く（[Bazel](https://bazel.build/remote/caching)、[ccache](https://ccache.dev/manual/latest.html)、[Cargo](https://doc.rust-lang.org/nightly/nightly-rustc/cargo/workspace/global_cache_tracker/index.html)） | §3.2 の最終利用。OSM は entry を immutable に保つので、mtime ではなく `control/` の記録に置く |
| 記録は実体から作り直せる写しとして扱う | Cargo は database を disk の実体に合わせ直す（手で消された file に対応するため）。Chromium の simple cache は索引なしでも directory を走査して動く。ccache は掃除で大きさを数え直す。Nix は逆で、database の hash が正本（[Cargo](https://doc.rust-lang.org/nightly/nightly-rustc/cargo/workspace/global_cache_tracker/index.html)、[Chromium](https://www.chromium.org/developers/design-documents/network-stack/disk-cache/very-simple-backend/)） | 原則 1・5、§3.3 の sweep の (5) |
| 回収は合間に行い、lock が取れなければその回を飛ばす | Bazel は build の合間の idle（既定 5 分）に、Gradle は 24 時間に 1 回 daemon の停止の時に、Cargo は 1 日 1 回、git は background で回収する。Cargo の自動の回収は lock が握られていれば待たずに飛ばす。Unity の `Caching` と ccache は書き込みの時に同期で空ける（[Gradle](https://docs.gradle.org/current/userguide/directory_layout.html)、[Cargo](https://doc.rust-lang.org/cargo/reference/config.html)、[git](https://git-scm.com/docs/git-maintenance)、[Unity](https://docs.unity3d.com/ScriptReference/Cache-spaceFree.html)） | §3.2 の `Trim`。今の OSM は同期の回収だけ（G2） |
| 取り直す費用で保持の長さを変える | Cargo は network から取り直す物を 3 か月、手元で作り直せる物を 1 か月。Gradle は 30 日と 7 日。BuildKit は作り直せる物を最初の段で消す（[Cargo](https://doc.rust-lang.org/cargo/reference/config.html)、[Gradle](https://docs.gradle.org/current/userguide/directory_layout.html)、[BuildKit](https://docs.docker.com/build/cache/garbage-collection/)） | §3.2 の分類（投機を先に、根を最後に）。§10 の D-3 の期限の値の目安 |
| 検証は取得の時が標準で、全体の検証は明示の重い操作に分ける | Addressables の CRC は「cache 済みを除く（download の時だけ）」を選べる。Nix の `--check-contents` は全 hash を比べる明示の操作。Unreal の `ChunkDownloader` の `ValidateCache` は全 file を読む block する呼び出し（[Addressables](https://docs.unity3d.com/Packages/com.unity.addressables@2.7/manual/ContentPackingAndLoadingSchema.html)、[Nix](https://nix.dev/manual/nix/latest/command-ref/nix-store/verify)、[ChunkDownloader](https://docs.unrealengine.com/4.27/en-US/API/Plugins/ChunkDownloader/FChunkDownloader/ValidateCache/index.html)） | §3.5 と S4-3c-4、明示の `Verify`。今の OSM は使うたびに全 hash する側（G7） |
| 壊れを見つけた後の対応は分かれる | `ChunkDownloader` は合わない file を自動で消す。git は promisor の object が無ければ取り直す。Nix は `--repair` を付けた時だけ直す | §10 の D-1。取り直せる content を持つ system は自動で消す・取り直す側にある |
| 「無い」は正常で、壊れと区別する | git の partial clone は promisor の object が無いことを正常として扱い、無い物の一覧を持たない。Play Asset Delivery は on-demand の pack の存在を仮定させない（[git](https://git-scm.com/docs/partial-clone)、[PAD](https://developer.android.com/guide/playcore/asset-delivery)） | §3.2 の `Partial` は正常、という読み |

- **確かめられなかった事:** 「先読みで入れた物を、要求で入れた物より先に捨てる」規則を明記した事例は見つからなかった（ODR の prefetch の区分は download の順に効くだけで、purge は保存の優先度で決まる）。§3.4 の投機の分類は、保存の優先度の型を OSM の先読みに当てた、この計画の設計である。
- 上限を「一時的な超過を許す」と明記した文書も見つからなかった。この計画は、書く前に予約して超えない今の形を保つ。

## 12. 未確認

- 削除の lease を、receipt が読めない entry に対して path だけから同定できるか。今の削除は lease の key を revision・target・content の path から作り、target は receipt から読む。S4-3c-2 の A1。
- 既存の build の履歴から、revision をまたぐ同じ bytes の割合と転送の所要を安く集計できるか（履歴の置き場と量を確かめていない）。
- 1H の所要の内訳（5 MB の単位で 645 ms。hash の計算・file の open・その他）。S4-3c-4 の最初の測定。S4-3c-4 が答えた: warm では約 7 割が managed の SHA-256 の実装で、open と読みは 1〜2 割、木の走査の待ちのほぼ全ては item ごとの属性の問い直しだった（`docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`「検証と集計の費用」）。cold は測っていない。
- 1 回の Play が複数の contentSet を別々の revision で重ねられるか。Play の入口（`PlayEntryInterceptor`・`PlayEntryCandidates`）を読んだ範囲では、base を 1 つ選んで手元の上書きを重ねる形だけが在る（網羅は未確認）。頻度で配布を分ける形（§3.2 の (a)）の前提で、この計画の外（上位の program の選択の行）が確かめる。
- 根の持ち主の名前を host がどう作るか（checkout の path か、設定の値か）。S4-3c-3 が答えた: SampleGame は checkout の project の root の絶対 path を正規化した文字列にした（35 章「cache の保持の根」）。Framework は名前を不透明な文字列として受ける。
- 残った tombstone が同じ identity の取り直しを拒む規則（`RejectRequestedTombstone`）を外せるか。外す理由は在る（置き場が別）が、登録の path との関係を A1 で確かめる。
- 取得の途中でも読める観測の読みを足すか（lock を取らない読みが返す値の一貫性）。S4-3c-2 の A1。
- 供給の memory の列（`_speculative`・`_acquireOrder`）を cache の記録で置き換えられるか。S4-3c-3 が答えた: 置き換えた（利用の記録 `control/usage.json` の分類と通し番号。13 章「保持の根と利用の順」）。
- 実 project の規模での全 hash と木の走査の値。S4-3c-4 が測る。SampleGame の値は方式の閾値にしない（上位の program §5.3）。S4-3c-4 は SampleGame の revision 1 つと合成の cache（128 entry × 256 file）だけを測った。実 project の規模・cold・HDD の上の cache は未確認のまま（上位の program の U11）。

## 13. 外部の計画レビューの採否

### 1 巡目（PR #254 のコメント、対象 `8f2cc2de`、2026-12-09 に反映）

レビューの結論は「案 B と 3 行の分割に賛成。条件つきで、改稿の後 GO を推奨」。指摘は全て採用した。

| 指摘 | 採否 | 反映先 | 理由と、担当が決めた形 |
|---|---|---|---|
| P1-1 自動の修理の判定を「読めなかった」と「破損が確定した」に分ける。identity の衝突を破損と扱わない。lease を receipt の自己申告に依らずに同定する。pin の破損を cache の記録と混同しない | 採用 | §3.3、§6.2、§7 の K1、§8 の S4-3c-2 の 8〜10、§10 の D-1、§12 | revision 1 の条件「receipt が読めない」は一時的な読みの失敗を含み、有効な cache を消す道になっていた。identity の衝突は置き換えないと決めた（revision 1 の §12 の未確認を閉じた） |
| P1-2 先読みの「installed を消さない」と、sweep・修理の範囲を接続する。分類の移り方を A1 へ渡す | 採用 | §3.3、§3.4、§6.2、§8 の S4-3c-2 の 11 と S4-3c-3 の 14、§10 の D-2 | 示された 2 つの形のうち「先読みでは installed の修理を行わない」を採った。S4-3c-2 の後も S4-4b-6 の契約が文字どおり成り立ち、I2 を S4-3c-3 まで変えずに済む |
| P1-3 共有の cache root の予算と、根の寿命を決める | 採用 | §3.2、§3.3、§4、§8 の S4-3c-3 の 2・7・10〜13、§10 の D-3 | 予算は root に 1 つで、違う値は検出して知らせる。根は取得の前に宣言し、期限は最後の活動から数える。記録を失った間は保持の保証が無いと明記した |
| P1-4 収束と予算の合否を、実際に消えた bytes と、実行できる条件で定義する | 採用 | §3.3、§3.4、§8 の S4-3c-2 の 1〜4 と S4-3c-3 の 6 | revision 1 の「1 回で `Acquired`」「1 回の sweep でごみが無い」は、§3.3 が認める残りと両立しなかった。障害の有無で条件を分けた |
| P2 S4-3c-4 の測定の gate を明確にし、検証の省略を保証の変更として別に裁定する。revision をまたぐ同じ bytes の割合を早めに集計する | 採用 | §3.2、§3.5、§6.1、§8 の S4-3c-4、§10、§12 | 「登録の後は元から保証していない」を省略の根拠にしていた文を外した。集計は、既存の履歴から安く取れる時だけ早める（取れるかは未確認） |
| 上位の program へ、S4-4b-10 と S5 が受け取る物を反映する | 採用 | 上位の program §8 の S4-3c-2・S4-4b-10・S5 の行 | 行の書き直しではなく、この文書への pointer を足した（同じ事実を 2 か所に書かない） |

レビューの範囲（レビューの記載による）: 計画の本文と、`e693748b` の上位の program・13 章との照合。実装の全体の再監査と、Unity・test の実行は含まない。

### S4-3c-2 の A1 へ渡す入力

- 破損の 3 つの区別（§3.3）を、今の失敗の code と観測（`CorruptOrUnverified`・`CacheUnreadable`・`DifferentDigest`）にどう対応させるか。
- 削除の lease を path から同定する形（§12）。
- 先読みの確保が sweep の (3) と自動の修理を通らない事を、code のどこで分けるか（今の `evict: false` の枝）。
- 使用量の数え方（物理に消えた bytes だけを返す）を保ったまま、`MakeRoom` の前段を sweep に置き換える形。
- 変える既存の test の期待の列挙（§7 の K3）。
