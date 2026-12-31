# S5-e: Git の版に合う Content を自動で揃える

## 0. メタデータ

- type: `slice`
- status: `D`
- branch: `claude/s5e-pin-writer-and-hook`
- implementation base commit: `8ff9a8fe105f24da636689591a10b290bef15d7d`
- implementation head commit: `1f4f81e547a2878aa81cb2897db5249090a6ef03`
- A3 凍結記録: owner が 2026-12-31 に revision 3 を凍結した。対象は commit `368415698622460aa0cbcbdde18ed3c1206d7ed9` の本文。根拠は、進行役の session での owner の明示の承認と、PR #401 の再レビュー（同じ head。追加の指摘なし、凍結を推奨）
- risk: `normal`
- owner: root
- created: 2026-12-31
- expires: 2027-02-28
- harvest to: `unity/Assets/Docs/Architecture/35-declared-play-path.md`（pin の file、取得の依頼、batch の入口）、`13-resource-system.md`（取得元の root の配置）、`18-asset-description.md`（CI の batch の後の手順）、`README.md`「試す」
- Phase A snapshot の取得案内・状態: 未生成
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 未生成
- C' blind bundle の取得案内・状態: 未生成
- 引継ぎ票:
  - 次の Phase・役割: Phase D（進行役）。
  - 次の作業: 証拠を保存して取得を確かめる。恒久の知見を移し、この HANDOFF を削除する。最終 head の CI が全て緑で、衝突が無ければ、merge commit で develop へマージし、後始末をする。
  - 権限: owner が 2026-12-31 に、4 つの条件（判定 C が GO、未解決の阻害なし、最終 head の CI が全て緑、衝突なし）が揃えば、聞かずにマージしてよいと承認した。
  - 停止規則: 条件が 1 つでも欠ければマージしない。
  - 引き渡さないもの: なし。

上位の計画は [EDITOR_WORKFLOW_PROGRAM.md](EDITOR_WORKFLOW_PROGRAM.md) の §5 の S5-e の行、§7 の D-2、§8 の S5-e の入力である。

## 1. 目的と対象外

- 目的: CI が版ごとにビルド済み Content を配り、大勢が取る現場で、Git の版を切り替えたら、それに合う Content が手作業なしで揃う。
- 利用者: (1) Git で版を切り替えて Unity Editor で Play する開発者。(2) CI で Content を build して配る担当。(3) Git を使わず、手か別の道具で版を選ぶ開発者。
- 対象外:
  - SVN など Git 以外の例、Workset（上位の D-2）。
  - `tools/SourceAssets`。入力にも完了条件にもしない。
  - Content を build する CI の workflow そのもの。この repo には無く、現場ごとに違う。CI が最後に呼ぶ道具と、その呼び方の説明までを作る。
  - 取得元の古い revision と対応の file の掃除。
  - この repo の開発者の `.git/hooks` を自動で変える事。
- 現況（base の code で確かめた）:
  - revision の名前は build の時刻と GUID から作る（`BuildContentCoordinator`）。commit から計算できず、同じ commit を build し直すと別の名前になる。だから対応を誰かが書く必要がある。
  - CI の batch は 2 本で、結果の file の形が違う。`SampleGameContentBatch` は `identity`・`publishPath`・`manifestSha256`、`SampleGameUnitReleaseBatch` は `revision`・`indexSha256`・`originRoot` を書く。どちらにも commit と target が無い。
  - revision の入口の file（`transport.json` か `revision.json`）は `contentSet`・`target`・`revision` を持ち、その SHA-256 が結果の file の digest と同じ物である。結果の file と入口の file を合わせれば、pin の 4 つの値が全て揃う。
  - pin の file（`UserSettings/OSMContentPin.json`）を書く道具は無い。読み手（`ContentPinFile`）は、聞かれた宣言の entry が無ければ pin なしとし、取得元の head（最新の 1 件）へ進む。
  - 窓のある Editor は依頼の file を約 1 秒ごとに拾って取得する。閉じていれば次の起動の後に拾う。batch の Editor は拾わない。
- 開いている PR（2026-12-31）: #399・#387・#358・#296。変更 file は §3 と重ならない。
- UC ごとの利用者の入力:

| UC | 利用者が入れるもの | 機械が決めるもの | 誰がいつ決めるか、入力の正当化 |
|---|---|---|---|
| UC1 CI が対応を書く | 結果の file の path（その commit で配る宣言の分を全部） | commit は HEAD。contentSet・target・revision・digest は入口の file。置き場は結果の file が指す取得元の root | CI の担当が、job を作る時に 1 回書く。どの宣言を配るかは CI しか知らない |
| UC2 版を切り替える | なし（`git switch`・`git pull` だけ） | どの commit の Content を使うか、pin、依頼 | 切り替えのたびに hook が決める |
| UC3 hook を入れる | 道具の写しを作る command と、自分の hook に足す 1 行 | hook が見る project と commit | 開発者が checkout ごとに 1 回。勝手に入れると、既にある Git LFS などの hook を壊す |
| UC4 hook を使わない | `sync-git-content-pins.ps1` の実行か、`set-content-pins.ps1` に渡す 4 つの値 | 書く順、依頼 | 開発者か別の VCS の道具。Git を使わない人にも同じ口を渡すため |
| UC5 Editor を閉じたまま取り終える | Unity の batch の起動 | 対象は pin と設定 | 夜間の job など、起動の前に取り終えたい人。手動の取得と同じ入力なので、対象の引数を足さない |

取得元の場所は、今の `UserSettings/OSMContentOrigin.json` を読む。新しい設定を足さない。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: Git の版を切り替えた後の Content を、手作業なしで、合う物に揃えられるか。揃えられない時に、黙って合わない物で Play しないか。core は VCS を知らないままか。

### 2.1 「この commit に合う Content の版」を誰が決め、どこに書くか

**決めるのは CI。書く場所は、Content と同じ取得元の root の `.git-commits/<commit>.json`。** 上位の S5-e の行に無かった項目で、このスライスの範囲に足す。

```json
{"version":1,"commit":"<HEAD の全桁>","contents":[
  {"contentSet":"spring-full","target":"StandaloneWindows64-Player","revision":"...","manifestSha256":"..."}]}
```

理由:

- build した commit と、出来た revision の両方を知るのは CI だけである。
- Content と同じ場所に置けば、置き場・配り方・読む権限を増やさずに済む。Content が届く人には対応も届く。
- `.origin/`（head）と同じく、手元の directory と static な HTTP の server の両方でそのまま配れる。
- Git の語は、この directory の名前と、それを読み書きする外の道具だけに現れる。

比べた案:

| 案 | 採らない理由 |
|---|---|
| repo に追跡する pin の file | build した commit 自身には、その結果を書けない。後追いの bot の commit が要り、branch ごとに衝突する |
| git notes か専用の ref | CI に repo への push の権限が、利用者に fetch の設定が要る。Content と別の経路で届くので、片方だけ届く |
| 取得元の head だけを使う（今の形） | 最新の 1 件しか指さない。古い版や別の branch へ切り替えた時に合わない |
| 結果の file をそのまま配る | 形が 2 つあり、commit と target が無い |
| revision の名前に commit を入れる | build の core が VCS を知る。build し直しと名前が衝突する |

規則:

1. **CI は、その commit で配る宣言を全部 publish した後に、1 回だけ書く。** 対応の file が在る事は、その commit の Content が揃っている事を示す。
2. **同じ commit を build し直したら、後の物で置き換える。** 壊れた build を直した時に、直した方を使わせるため。
3. **commit に対応が無ければ、祖先を `git rev-list --date-order` の順に見て、最初に対応が在る commit の物を使う。** 手元の commit や、CI がまだ終わっていない commit では普通に起きる。上限は、HEAD を含めて 200 件。子は必ず親より先に出るので、選んだ commit は、対応を持つ別の祖先の祖先にはならない。merge の両側に対応が在る時は、日時の新しい側が先に出やすく、親子の辺の数が最も少ない物とは限らない。最短の距離は求めない。両側のどちらも HEAD の祖先で、辺の数は Content の近さを表さないためである。手元の編集との差は、今の経路 Built + local edits が重ねる。道具は、使った commit と、そこまでに探した件数（HEAD を 1 件目と数える）を表示する。
4. **取得元が 2 つある時は、commit ごとに全部の取得元を見てから、次の祖先へ進む。** 順は core と同じく手元の root、LAN。同じ commit の対応が両方に在れば、先に見た方を使う。途中で確かめられない取得元に当たったら、そこで止めて不明とする。次の祖先へは進まない。`originRoot` が空で `lanBaseUrl` が在る設定は、取得元を LAN の 1 つとして扱う。既定の root は道具から見えないので見ない。「設定が無い」の不明にはしない。
5. **対応が見つからない・確かめられない時は、合う版が不明だと pin の file に書く。** 前の版の pin を残すと、合わない Content で黙って Play に入る。entry を消すだけでも、head へ進むので同じである。詳細は §2.2。
6. **CI は、build の前に結果の file を消す。** Unity が batch の method の前に終わると、前の commit の成功の結果がそのまま残る。道具は、同じ revision が別の commit の対応に在れば拒む。

### 2.2 pin の file の扱い

- **道具が書いた entry には、文字列の key `source`（例 `git:<対応の commit>`）を付ける。** 道具は `source` のある entry を全部入れ替え、`source` の無い entry（手で書いた物）には触れない。
- **同じ宣言と target の手書きの entry が在れば、手書きを残す。** 切り替えのたびに、残した事を表示する。
- **合う版が不明な時は、版 2 の形 `{"version":2,"unresolved":"<理由>","pins":[...]}` で書く。** `source` のある entry は消す。`ContentPinFile` は、聞かれた宣言の entry が在ればそれを使い、無ければ `unresolved` の理由つきの読めない pin にする。結果は今の読めない pin と同じ（Play の経路 Built は `Blocked`、取得は `Refused`、経路 Source は使える）。版 2 で `unresolved` が無い・空・文字列でない・重複する時は、file 全体を読めない pin にする。
- **版を 2 にするのは、古い版の Editor も止めるため。** 今の読み手は 1 以外の版の file 全体を読めない pin にする。版 1 のまま key だけを足すと、古い読み手は未知の key として無視し、head へ進む。
- **不明の時の案内は専用の文にする。** 今の「直すか消す」の文に従って file を消すと、head へ進むため。原因と、次にする事（取得元の設定、CI の確認、同期の道具の再実行）を書く。
- **同期は、照会の前に「同期中」の不明状態を書き、選べたら版 1 の pin に置き換える。** 照会の間に Play を押した時も、同期が途中で止められた時も、前の版では Play に入らない。
- **版 1 に置き換える直前に、HEAD を読み直す。** 照会の始めに読んだ commit と違えば、結果を捨てる。版 2 のまま、理由を「同期の間に HEAD が変わった。同期をやり直す」に変え、依頼を書かず、非 0 で終わる。Git は道具の lock を取らないので、照会の間に別の端末で版を切り替えられるためである。切り替えた側の hook が、lock の後に正しい版で同期する。hook の動かない操作で変わった時は、手で動かすまで止まったままになる。
- **対応に載っていない宣言は、今までどおり pin なしである。** CI が版ごとに配っていない物とみなす。前の切り替えで pin が在った宣言が今回の対応に無い時は、その名前を表示する。
- **他の未知の key は、読み手は今までどおり無視し、書き手は残す。** 必須の key の書き違いは、今でも読めない pin になる。
- **書き手は、壊れた file を直さない。** JSON として読めない、key が重複する、`version` が 1 でも 2 でもない、`pins` が object の配列でない時は、bytes を変えず失敗する。その file は読み手も読めない pin にするので、合わない Content では Play に入らない。
- **pin を置き換えた後に、依頼を書く。** 「同期中」と、HEAD が変わって捨てた時は書かない。他の不明で終わった時は書く。Editor の Console に理由が出るので、Git の GUI を使う人にも見える。
- **依頼の `source` に、使った commit と、探した件数を入れる。** 今の依頼の処理が Console に出す欄なので、祖先の Content を使っている事が Editor の中でも見える。

### 2.3 hook の置き方

- 例は `tools/ContentPin/git-hook.sh` の 1 本。`post-checkout` と `post-merge` から同じ物を呼ぶ。
- 道具一式は、checkout の中ではなく git の共通の directory（`$(git rev-parse --git-common-dir)/osm/`）に写して使う。道具がまだ無い古い版へ切り替えた時にも動かすため。写すのは `tools/ContentPin/` と `tools/content-acquire-request.ps1` で、`git archive` の 1 つの command で済む。更新も同じ command である。Unity project の場所は、script の位置からではなく、切り替えた checkout の root の `unity` とする（引数で変えられる）。
- 照会の期限は、HTTP の 1 件が 5 秒、全体が 15 秒。lock の待ちの上限は 30 秒。応答しない取得元で `git switch` を長く待たせないため。
- hook は常に 0 で終わる。`post-checkout` の失敗は `git switch` の終了コードを失敗にする（下の実測）。理由は標準エラーに出す。
- file だけの checkout（第 3 引数が 0）では何もしない。

小さな repo で測った事（git 2.56.1.windows.2）:

| 操作 | 動いた hook |
|---|---|
| `git switch`、`git worktree add`、`git rebase` | `post-checkout`（第 3 引数 1） |
| `git checkout -- <file>` | `post-checkout`（第 3 引数 0） |
| `git merge`、`git pull --ff-only` | `post-merge` |
| `git reset --hard` | どちらも動かない（`reference-transaction` は動く） |

`post-checkout` が 3 を返すと、`git switch` の終了コードは 1 になった。共通の directory に置いた script は、本体・worktree・下位の directory のどこから切り替えても、正しい checkout の root を得た。`reference-transaction` は commit や branch の作成でも動き、`reset` と区別できないので、例には使わない。`git reset --hard` の後と、衝突を手で直した merge の後（衝突で止まった merge では `post-merge` が動かない）は、UC4 の道具を手で動かす。説明書に書く。

### 2.4 進める最低条件

不変条件（起きてはいけない事）:

| ID | 守る主張 | 崩しうる既存の経路と、探した境界 |
|---|---|---|
| I1 | 同期が始まってから終わった後まで、`source` のある entry が、HEAD から選んだ対応以外を指したまま残らない。合う版が不明な時に、head や前の版で経路 Built の Play に入らない（対応に載っていない宣言は対象外） | `ContentPinFile` は entry が無ければ pin なしを返し、`ContentAcquireLauncher` と `PlayEntryCandidates` は head か新しい install へ進む。pin を読む 5 か所（launcher、候補の段、retention、状態の読み口、`PlayEntry.ReadPin`）は全て `ContentPinFile.Read` を通る事を grep で確かめた。Git は道具の lock を取らない（別の process が lock を持つ間も `git switch` が成功し、HEAD が変わる事を確かめた）。守れない範囲: (1) 道具が動かない時（hook を入れていない、`pwsh` が無い、hook の動かない操作）。(2) 最初の「同期中」の書き込みに失敗した時と、lock を 30 秒で取れない時。非 0 と理由の表示で知らせる。(3) Git が HEAD を変えてから、その hook が「同期中」を書くまでの間。(4) HEAD の読み直しから、pin の置き換えと依頼の書き込みまでの間に HEAD が変わった時。(3) と (4) は、次の同期が「同期中」を書くまでの短い間で、Git と不可分にはできない |
| I2 | 手で書いた entry と未知の key を失わない。壊れた file の bytes を変えない | 書き手は今は無い。同時に動く 2 つの書き手（Git の GUI と端末）が、古い HEAD の結果で上書きしうる |
| I3 | 対応の file は、配り終えた Content だけを指す | 前の commit の結果の file が残りうる（`SampleGameContentBatch` は、batch の method の中で前回の file を消す）。publish の後に revision の directory を消す・書き換える人がいうる |
| I4 | Runtime と Play の core が VCS を呼ばない。hook が Git の操作を失敗にしない | `Runtime/`・`Editor/Play/` に `git`・`svn`・`p4`・`hg` の起動と SDK の参照は無い（grep、0 件）。`Editor/Build/` では `Variants/` の 2 file だけが、build の表示名のために `git` を起動する。pin・取得・選択に関わらないので、`Variants/` だけを検査の範囲から外す |
| I5 | hook・依頼・batch・手動が、別の取得や選択の規則を持たない | 全て `ContentAcquireLauncher.Start` を通す。batch が独自に設定や pin を読むと崩れる |

成立条件（起きなければならない事）:

- G1: 対応の在る 2 つの commit の間で `git switch` すると、開いている Editor が、他の操作なしに、切り替えた先の Content を取り、Play がそれを使う。
- G2: 対応の無い commit では、§2.1 の 3 の順で最初に対応が在る祖先の Content を使う。
- G3: Editor を閉じたまま batch で取り終え、終了コードで成否が分かる。

### 2.5 受け入れ条件

| AC | 条件 | 結ぶ物 |
|---|---|---|
| AC1 | `record-git-content.ps1` は、2 種の結果の file のどちらからも正しい対応を書く。次の時は書かず非 0 で終わり、前からある対応の bytes を変えない: 結果の `exitCode` が 0 でない、入口の file が無い、入口の file の SHA-256 が結果と違う、`-Commit` を渡して HEAD と違う、同じ宣言と target が 2 件、同じ revision が別の commit の対応に在る、結果どうしの取得元の root が違う | I3 |
| AC2 | `sync-git-content-pins.ps1` は、HEAD から §2.1 の 3 の順に見て、最初に対応が在る commit の物を pin にする。merge の両側に対応がある時も、対応を持つ別の祖先の祖先を選ばない。取得元が 2 つの時も、この順で最初にどちらかに在る commit を選ぶ。表示する件数は、選んだ commit の順番と一致する | G2、I1 |
| AC3 | 次の時は、`source` のある entry を消して `unresolved` を書き、非 0 で終わる: 200 の中に対応が無い、取得元の設定が無い・読めない、HTTP が 200 と 404 以外か、接続できないか、期限を過ぎた、手元の対応の file を不存在以外の理由で読めない、対応の file が壊れているか中の commit が違う。次の祖先へ進まない。理由の文は原因ごとに違い、次にする事を含む | I1 |
| AC4 | 書き手は §2.2 の規則を守る。手で書いた entry と未知の key は、版 1 と版 2 の間の書き換えでも残る。壊れた file では bytes を変えず非 0。置き換えの途中で失敗しても、前の file か新しい file の全体が残る | I2 |
| AC5 | 照会の前に「同期中」の版 2 を書く。照会の途中で process を止めても、最後の書き込みに失敗しても、前の版の pin は残らない。依頼は最後の置き換えの後にだけ書く | I1 |
| AC6 | 同期が重なっても、後に終わった方が古い HEAD の結果で上書きしない。checkout ごとの lock を、HEAD を読む前に取る。上限までに取れなければ、理由を出して非 0。照会の間に HEAD が変わった同期は、版 1 の pin も依頼も書かず、版 2 のまま非 0 で終わる。最後の結果だけでなく、途中の pin と依頼も検査する | I1、I2 |
| AC7 | `ContentPinFile` は版 2 を §2.2 のとおり読む。その時、取得は `Refused`、候補は無しで、理由に `unresolved` の文が入る。使える旧い install が cache に在っても候補にせず、経路 Built の Play は `Blocked` になる。head の取得が始まらない。base の読み手も、書き手が出した版 2 の見本を読めない pin にする | I1 |
| AC8 | 書き手が出した file を `ContentPinFile` が読み、4 つの値が一致する（道具の test と EditMode の test が同じ見本の file を使う） | I1、G1 |
| AC9 | hook は、file だけの checkout で何もせず、同期が失敗しても 0 で終わり、既にある hook の中身と並べて動く。道具の無い版へ切り替えても動く | I4 |
| AC10 | contract-audit の検査 11 は、`Runtime/`・`Editor/Play/`・`Editor/Build/`（`Variants/` を除く）で VCS の実行 file の起動と SDK の参照を違反にする。違反の見本で落ち、注釈の語では落ちない | I4 |
| AC11 | batch の入口は `ContentAcquireLauncher.Start` を製品の口で呼び、終わりを待って終了コードを返す。0 は、結果が `Acquired` か `AlreadyInstalled` で、かつ Play が使う revision が取得した revision と同じ時だけ。始められない・取得の失敗・別の revision を使う時は、理由つきで非 0。`-quit` が付いている時は、取得を始めずに理由つきで非 0。Editor が忙しい間は最大 10 分待つ。domain reload が来たら、その前に非 0 で終える。終了の要求は 1 回だけで、後から来た完了や reload の通知で 2 回目を出さない。終わりに、operation の id・きっかけ・状態・revision・digest・Play の revision・要求した終了コードを log の 1 行に出す | G3、I5 |
| AC12 | 実機: 2 つの commit の Content を publish して対応を書き、hook を付けた checkout で `git switch` すると、開いている Editor が切り替えた先の revision を取り、経路 Built の Play の記録がその revision・`candidateDigest`・`candidateSource` = `pin` を示す。digest は、その commit の対応の file の値と同じ。対応の無い子の commit では親の revision と digest になり、pin の `source` が親の commit を指す。head はどちらの case でも同じ物を指すので、`pin` である事まで見る | G1、G2 |
| AC13 | 実機: 同じ pin について、依頼の取得、batch の取得、手動の `PlayEntry.StartAcquire` が、**それぞれ自分の operation で成功し**、同じ revision と digest を示す。経路ごとに、開始の結果・きっかけ・operation の id・終わりの状態・revision・digest を記録する。手動は、開始が `Started` で、その id の結果が `Acquired` か `AlreadyInstalled` である事が要る。batch と手動の間に未処理の依頼が無い。最後の経路 Built の Play も同じ revision と digest を `candidateSource` = `pin` で示す。batch は Editor を閉じて動かし、process の実際の終了コード 0 と取得の結果の両方を、同じ 1 回の起動で得る | I5、G3 |

曖昧になりやすい条件の例:

- AC2 の合格: `main` の D5 に対応があり、それを merge した topic の M（対応なし）で D5 を選ぶ。topic の古い祖先 D1 にも対応があっても D1 を選ばない。
- AC3 の不合格: LAN が落ちている時に、前の branch の pin が残っていて Play に入れる。
- AC2 の合格（期待値を固定する）: root から A と B に分岐し、B の子 C と A を merge した M（親は A、C。日時は root < A < B < C < M）で、対応が A と B にだけ在る時、B を選び、件数は 3。順は `M → C → B → A → root` である（実測）。親の A を選ぶのは不合格。
- AC2 の合格: 手元の root に祖先 D1 の対応、LAN に HEAD の対応がある時、HEAD の対応を選ぶ。
- AC2 の合格: 設定が `lanBaseUrl` だけの時、LAN に在る HEAD の対応を選び、版 1 の pin を書く。不明を書いて止まるのは不合格。
- AC3 の合格: HEAD の対応が手元の root に在れば、LAN が落ちていても使う（LAN を見る前に決まる）。
- AC6 の合格: 同期 A の HTTP の応答を server の側で止め、HEAD を B に切り替え、B の同期が lock を取る前に A の応答を返して A を終わらせる。この時点の pin は版 2 で、依頼は無く、A は非 0。その後の B の同期で B の pin と依頼が書かれる。止めるのも進めるのも合図で行い、時間を待たない。
- AC6 の不合格: 最後は B の pin になるが、途中で A の版 1 の pin か依頼が在った。
- AC4 の合格: 手書きの entry の値が誤っている file を、その値のまま残す。読み手が読めない pin にするので、利用者に見える。
- AC13 の不合格: 手動の開始が `Refused`・`Busy`・`Joined` だが、batch が入れた R1 が在るので最後の Play は R1 と `pin` を示す。
- AC13 の不合格: log には成功の行が在るが、process が終わらず script が止めた、または終了コードが 0 でない。取得は確かめられても、CI が正常終了を受け取れる事は示していない。
- AC7 の不合格: 取得は `Refused` になるが、候補の段が読めない pin の理由を見ず、旧い install で Play に入る。
- AC12 の不合格: Play の前に、人が窓の Acquire を押したか、script が依頼を別に書いた。

### 2.6 ここでは答えない問い

| 問い | 送り先 |
|---|---|
| hook を入れていない人や、hook の動かない操作の後に、Play の直前で版の食い違いを見つける。core が VCS を知らないので（上位の D8）、今の形では比べられない | 上位の program §8 の S5-e の項 |
| CI が後から終わった時に、開発者の pin を新しい対応へ進める仕組み。今は次の切り替えか、道具の手動の実行で進む | 同上。現場で困った時に起こす |
| LAN に届かない時に、前に使った対応を手元から引く | 同上 |
| 取得元の古い revision と対応の掃除 | 同上。revision を消す時は対応も消す事を説明書に書く |
| 成功した batch の後に Unity の process が終わらない既知の停止 | 18 章の既知の制限。終了コードを得られない時、publish の batch は、build の前に消した結果の file が新しく出来た事で読む。取得の batch は、CI の timeout を失敗として扱い、log の成功の行で成功に読み替えない。説明書に書く |
| 対応と Content を同じ server が揃えて偽る事 | 13 章の既存の境界。LAN の取得元は head でも同じ申告を認めている。結果の表示は `Pinned` になるが、保証は head より強くならない事を説明書に書く |

- スライス分割の判断: 分けない。対応を書く、pin を書く、hook から呼ぶの 3 つは、どれか 1 つでは目的に届かない。batch の入口（C#）だけは切り離せるが、約 100 行で、AC13 の対照は同じ実機の準備を使う。別に分けると、その準備を 2 度行う。
- 判定定義: AC1〜AC13 を全て満たせば GO。1 つでも満たさなければ NO-GO。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: 2026-12-31、Phase B の途中に owner が session で指示した追記 2 点。§2.1 の 4 の `lanBaseUrl` だけの設定の扱いと、§2.5 の AC2 の合格の例。他の条件は変えていない。同日、発見 C の差し戻しの後に、実機の scenario（P1〜H3）を修正した版でもう 1 回流す事を owner が承認した（上限 45 分）。§5 の回数を 1 回増やすだけで、条件の意味と合否は変えていない。同日、その run の H1 で Editor が crash した後に、H1〜H3 だけをもう 1 回流す事も owner が承認した（合計 90 分の上限の中。条件の意味と合否は変えていない）。
- 決定記録: なし
- 本文へ転記した実装制約: Unity 側の C# は `record` を使わず、先頭に `#nullable enable`。test で `Task.Delay`・`Thread.Sleep` を使わない。asmdef の参照を足さない。`Assets/OneStarMaker` から Game を参照しない。
- 未決事項: なし

## 3. 責務マップ

| file | 責務 | 依存・公開面 | 現在 → 増分（行） |
|---|---|---|---|
| `tools/ContentPin/set-content-pins.ps1`（新） | pin の file の書き換えと、その後の依頼。VCS を知らない | `tools/content-acquire-request.ps1` を呼ぶ。引数は project、`-Source`、`-Contents` か `-Unresolved` | 0 → 約 150 |
| `tools/ContentPin/sync-git-content-pins.ps1`（新） | HEAD から対応を選び、書き手を呼ぶ。lock | git、取得元の設定、対応の file | 0 → 約 210 |
| `tools/ContentPin/record-git-content.ps1`（新） | CI の結果から対応の file を書く | git、結果の file、入口の file | 0 → 約 120 |
| `tools/ContentPin/git-hook.sh`（新） | Git の hook の例。引数を見て同期を呼び、0 で終わる | `pwsh` | 0 → 約 20 |
| `tools/ContentPin/README.md`（新） | CI の手順（宣言ごとに、結果の file を消す → batch → 別の名前へ写す。最後に対応を 1 回書く）、hook の入れ方、手で動かす時、できない事 | | 0 → 約 90 |
| `tools/ContentPin/tests/ContentPin.Tests.ps1`（新）と見本の pin の file | AC1〜AC6・AC9 と AC8 の片側 | 一時の git の repo、loopback の HTTP | 0 → 約 450 |
| `unity/Assets/OneStarMaker/Scripts/Editor/Play/ContentPinFile.cs` | 版 2 を読む。書き手の注釈を直す | internal のまま | 210 → +40 |
| `unity/Assets/OneStarMaker/Scripts/Editor/Play/ContentAcquireBatch.cs`（新） | batch の入口。開始・待ち・終了コード | `ContentAcquireLauncher` の internal の口。public は入口の method 1 つ | 0 → 約 130 |
| `unity/Assets/OneStarMaker/Scripts/Editor/Play/ContentAcquireContract.cs` | きっかけの名前 `Batch` | internal | 166 → +2 |
| `unity/Assets/SampleGame/Tests/Editor/Build/ContentPinFileTests.cs` | AC7・AC8 | | 327 → +70 |
| `unity/Assets/SampleGame/Tests/Editor/Build/PlayEntryCandidatesTests.cs` | AC7 の候補の段 | 既存の `PlayEntryDecision` を呼ぶ | +40 |
| `unity/Assets/SampleGame/Tests/Editor/Build/ContentAcquireBatchTests.cs`（新） | AC11 | 偽の口 | 0 → 約 190 |
| `tools/contract-audit.ps1`・`contract-audit.tests.ps1` | 検査 11 | 報告の行の `checks=` に 11 を足す。これを固定の列で見る `contract-audit.tests.ps1` を直す（Harness は任意の番号の列を受ける） | 563 → +35、457 → +35 |
| `.github/workflows/offline-checks.yml` | 道具の test の step | | 174 → +2 |
| `tools/offline-test-matrix.json` | 上の変更に伴う `reviewedDigest` の更新 | 中身を確かめてから更新する | 1 値 |
| `tools/s5e-git-content.ps1`（新） | 実機の scenario（AC12・AC13） | Harness の scenario の基盤 | 0 → 約 260 |
| `.gitattributes` | `git-hook.sh` を LF に固定する。`git archive` は Windows の設定で CRLF を出す事を確かめた | | +1 |
| 35・13・18 章、`README.md` | §0 の harvest 先。35 章の「hook の file は repo に置かない」を「自動で効く hook は置かず、例を置く」に直す | | 文だけ |

500 行を超えるのは `contract-audit.ps1`（563 行）で、検査を 1 つ足すだけなので分けない。`ContentAcquireLauncher.cs` は変えない。新しい道具は VCS を知る物と知らない物で file を分け、別の VCS の人が `set-content-pins.ps1` だけを使えるようにする。C# の寿命: batch の入口は 1 回の process の間だけ動き、静的な状態を残さない。

## 4. 実装計画

- 順序:
  1. 書き手と、`ContentPinFile` の版 2、見本の file（AC4・AC5・AC7・AC8）。
  2. 対応を書く道具と、同期の道具（AC1〜AC3・AC6）。
  3. hook の例と説明書（AC9）。
  4. 検査 11 と CI の step（AC10）。
  5. batch の入口（AC11）。
  6. 実機の scenario の script（AC12・AC13）と、文書。
- Phase B から Phase A へ差し戻す条件:
  - 版 2 を足すと、pin を使わない利用者の挙動が変わる。
  - 入口の file だけでは target が決まらない配信の形が見つかる。
- 対象外を維持する方法: `Runtime/`・`Editor/Build/`・`tools/SourceAssets/` を変えない。CI の workflow は test の step だけを足す。

## 5. テストとレビュー計画

- 単体テスト: `tools/ContentPin/tests/ContentPin.Tests.ps1`（Unity なし）、`tools/contract-audit.tests.ps1`、EditMode の 3 class。
- 差し戻し中の起点 `-Filter`: `SampleGame.Tests.Editor.Build.ContentPinFileTests|SampleGame.Tests.Editor.Build.ContentAcquireBatchTests|SampleGame.Tests.Editor.Build.PlayEntryCandidatesTests`
- 判定必須テスト:

| AC | 証拠 |
|---|---|
| AC1〜AC6・AC9 | `ContentPin.Tests.ps1` の、AC の番号で始まる名前の case |
| AC7・AC8 | `SampleGame.Tests.Editor.Build.ContentPinFileTests` の全件。新しい test の名前は `Unresolved_WithoutEntry_IsUnreadableWithReason`、`Unresolved_WithEntry_UsesEntry`、`Unresolved_Malformed_IsUnreadable`、`Unresolved_StartIsRefusedWithoutHead`、`WriterSample_IsReadAsPin`。base の読み手については、`ContentPin.Tests.ps1` の AC7 の case が版 2 の見本の `version` が 1 でない事を確かめ、base の `ContentPinFileTests` に在る `Version2` の caseと合わせて示す |
| AC7（候補の段） | `SampleGame.Tests.Editor.Build.PlayEntryCandidatesTests` の全件。新しい test は `UnresolvedPin_HasNoCandidate_AndBuiltIsBlocked_ThoughAnOlderInstallIsUsable`。旧い install を入れ、それを指す版 1 の pin で候補になる事を先に確かめる（対照）。次に、その宣言の entry の無い版 2 に替え、候補が無い、理由に `unresolved` の文が入る、その理由を `PlayEntryDecision.Decide` に渡すと経路 Built が拒まれる、を見る。既存の `UnreadablePin_HasNoCandidate_WithTheReasonAndThePath_AndDoesNotThrow` は壊れた JSON だけを見るので、代わりにならない |
| AC10 | `contract-audit.tests.ps1` の検査 11 の case と、head での `contract-audit.ps1` |
| AC11 | `SampleGame.Tests.Editor.Build.ContentAcquireBatchTests` の全件。偽の口で、終了の要求の回数と値を見る: 成功・失敗・別の revision・`-quit`・忙しいまま 10 分、取得の途中の reload の通知で非 0 を 1 回、その後に遅れて来た完了で 2 回目を出さない、完了の後の reload の通知でも出さない。偽の口は、実際の Unity の通知が届く事を見ない。その範囲は下の「AC11 の範囲」 |
| AC12・AC13 | 実機の scenario の record、Editor の log、pin の file の写し、Play の記録、batch の process の終了コードと取得の結果（別々の欄） |

  AC11 の範囲:

  | 見る事 | 何で見るか |
  |---|---|
  | 通知を受けた後の判断（値、1 回だけ） | 偽の口の test |
  | 実際の Unity で、reload の直前の通知の中から `EditorApplication.Exit` で非 0 で終えられる事。その時点で取得の取消の結果が既に読める事 | 使い捨ての入口での実測（下の「疎通結果」） |
  | 製品の入口が、開始より前に `AssemblyReloadEvents.beforeAssemblyReload` を購読する事 | 判定 C が code を読む。製品の入口で実際に reload を起こす run はしない。購読が抜けた時の症状は、CI の job が timeout で失敗する事で、成功には見えないため |


  限定 run の filter は起点と同じに、既存の `ContentAcquireRequestsTests`・`ContentAcquireLauncherTests` を足す（pin の読みと開始を共有するため）。
- offline .NET の証拠の出所: AC1〜AC6・AC9・AC10 は `CI の群で可`。workflow は `offline-checks.yml`、対象は判定する head。合否の他に、case の名前の一覧の出力が要る。CI が使えない時は手元で同じ script を流す。
- 15 分以上の実行:

| 単位 | 上限 | 回数 |
|---|---|---|
| 実機 P1: 新しい checkout での 1 回目の publish（既存の実測は約 23〜29 分） | 45 分 | 1 |
| 実機 P2・H1〜H3: 2 回目の publish、hook の切り替え、batch と手動の対照 | 合わせて 45 分 | 1 |

  合計の上限は 90 分。条件付きの比較は無い。60 分以上の単位は無い。
- 誤った実装の patch:

| patch | 言明 | AC | 落ちる test |
|---|---|---|---|
| M1 | 対応が見つからない時、pin の file に触れずに終わる | AC3 | `ContentPin.Tests.ps1` の AC3 の case |
| M2 | 書き手が、`source` の無い entry も入れ替える | AC4 | 同 AC4 の case |
| M3 | 対応を書く道具が、入口の file の digest を比べない | AC1 | 同 AC1 の case |
| M4 | `ContentPinFile` が版 2 を受け、`unresolved` を無視する | AC7 | `Unresolved_WithoutEntry_IsUnreadableWithReason`、`Unresolved_StartIsRefusedWithoutHead` |
| M5 | 同期が、取得元ごとに最後の祖先まで見てから次の取得元へ進む | AC2 | `ContentPin.Tests.ps1` の AC2 の、取得元が 2 つの case |
| M6 | 同期が、照会の前に「同期中」を書かない | AC5 | 同 AC5 の case |
| M7 | 同期が、置き換えの直前に HEAD を読み直さない | AC6 | 同 AC6 の、照会の間に切り替える case |
| M8 | 同期が、HEAD からの辺の数が最も少ない commit を選ぶ | AC2 | 同 AC2 の、期待値を固定した merge の case |
| M9 | `PlayEntryCandidates.Select` が、読めない pin の理由を見ずに pin なしとして選ぶ | AC7 | `UnresolvedPin_HasNoCandidate_AndBuiltIsBlocked_ThoughAnOlderInstallIsUsable` |
| M10 | batch の入口が、終了を要求した後の完了で、もう一度終了を要求する | AC11 | `ContentAcquireBatchTests` の、reload の後に遅れて完了する case |

- 全回帰ゲート: `流さない`。変える C# は pin の読みと新しい入口だけで、共有する class は限定 run に入る。
- 統合・Unity テスト: 上の限定 run。
- 操作・実行時・目視条件の検証経路（担当は動作確認の実行担当、合否は判定 C）:

| case | 初期状態 | 操作 | 観測と合否 |
|---|---|---|---|
| P1・P2 | checkout X。固定の patch を当てた commit c1 と、当てない commit c2 | それぞれで batch の publish と `record-git-content.ps1` | 対応の file 2 つ。中の digest が入口の file と一致 |
| H1（AC12・AC13 の依頼） | checkout Y は c2。空の cache A、取得元は X の root。Editor を開く。hook は `git -c core.hooksPath=<run の directory>` で付け、`.git/hooks` に触れない | c1 へ `git switch`。取得の終わりを待って経路 Built の Play | 取得のきっかけが `Request` で成功し、その revision と digest が c1 の対応の file と同じ（R1・D1）。Play の記録も R1・D1 で、`candidateSource` が `pin` |
| H2（AC13 の batch と手動） | H1 の後、Editor を閉じる。**版は c1 のまま切り替えず、pin の file も変えない**（bytes を H1 の後の写しと比べる）。cache だけを空の B に替える。未処理・処理中の依頼の file が無い事を確かめる | batch の入口を `-quit` なしで起動。終わったら、依頼の file が無い事をもう一度確かめて Editor を開き、`PlayEntry.StartAcquire`、経路 Built の Play | batch: 終了コード 0（script が止めていない）と、同じ起動の結果がきっかけ `Batch`・`Acquired`・R1・D1。手動: 開始が `Started`、その id の結果がきっかけ `Manual`・`Acquired` か `AlreadyInstalled`・R1・D1。Editor の log にきっかけ `Request` の取得が無い。Play の記録が R1・D1・`pin` |
| H3（AC12 の祖先） | H2 の Editor を開いたまま | c2 の空の子 commit c3 へ `git switch`。取得の終わりを待って経路 Built の Play | pin の `source` が c2 を指す。取得のきっかけが `Request` で成功し、Play の記録が c2 の対応の file と同じ R2・D2・`pin`。head も R2 なので、revision だけでは合格にしない |

  H2 の batch の終了コードと取得の結果は別々の欄に保存し、一方から他方を推さない。終わらずに script が止めた時は「取得の結果は確認、終了コードは未確認」と記録し、合格にしない。その時は、空の cache で batch だけをやり直す（1 回は約 1 分、やり直しは 2 回まで）。3 回とも終了コードを得られなければ AC13 は未達とする。

  保存する証拠は、対応の file、pin の file（段ごとの写し）、依頼の有無、cache の一覧、経路ごとの取得の結果、batch の終了コード、Editor の log、Play の記録。`tools/s43d-base-selection.ps1` の publish・取得元・cache の準備と同じ組み立てを使う。
- 未知の操作経路の疎通結果:
  - hook の動き、共通の directory の script、JSON の未知の key の保持と重複の拒否、読まれている file への置き換えの失敗（`UnauthorizedAccessException`。書き手は短い再試行を持つ）は、使い捨ての repo と script で確かめた。
  - 対応の照会 200 件は、loopback の HTTP で 0.38 秒、`git rev-list` は 0.2 秒、`pwsh` の起動は 0.36 秒だった。接続を拒む port は 2 秒かかった。最初の接続の失敗で止めるので、待ちは 1 回分である。実の LAN では測っていない。
  - **確かめた（2026-12-31、6000.6.9f1、1 台の PC、各 1 回）:** batch の Editor（`-batchmode -nographics`、`-quit` なし）は、`executeMethod` が返った後も update が進み、取得が最後まで終わる。使い捨ての入口から製品の `ContentAcquireLauncher.Start` を製品の取得の口で呼び、cache・pin・選んだ base の記録だけを一時の場所にした。使い捨ての入口は commit していない。

    | case | 結果 | 入口に入ってから取得の終わりまで | process |
    |---|---|---|---|
    | `-quit` なし、手元の取得元 | `Acquired`、digest の出所 `Pinned`、Play の revision が pin と同じ | 2.4 秒（update 333 回） | 自然に終わり、終了コード 0 |
    | `-quit` なし、loopback の HTTP の取得元 | 同上 | 2.8 秒（update 7,128 回） | 同上 |
    | `-quit` あり | 結果なし。update が 1 回も来ないまま、取得の途中で終了が始まった | — | 終了コード -1073741819（access violation） |

    対象は 7.5 MB の revision 1 つ。`-quit` を付けた時の失敗は後からは拾えないので、AC11 は取得を始める前に拒む。既知の終了 stall は、この確認では起きていない。
  - **確かめた（同じ日・同じ PC、各 1 回）:** batch の取得の途中で script の reload を起こした。使い捨ての入口で、取消にだけ応じる取得を走らせ、`EditorUtility.RequestScriptReload` を呼んだ。

    | case | reload の直前の通知の時点 | その後 |
    |---|---|---|
    | 通知の中で `EditorApplication.Exit(5)` | 取得は `Canceled`・`CodeUnload` で終わり、結果を読めた | 次の domain に入らず、終了コード 5 で自然に終わった |
    | 何もしない | 同上 | 次の domain に入り、process は動き続けた。待っていた側の状態は失われるので、誰も終わらせない |

    AC11 の「その前に非 0 で終える」は、この通知の中の `Exit` で実現できる。
  - 実機の scenario では、`-quit` を付ける `Invoke-ScenarioBatch` に、付けない引数を足す。
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし
- 判定 C の照合 script の方式: なし
- 機械検査: `contract-audit.ps1`、`docs-audit.ps1`、`offline-test-scope.ps1`。
- A0/A1 主担当・モデル・ベンダー: Claude Opus 5.6、Anthropic
- 独立レビュー・証拠の監査の担当・モデル・ベンダー: `省略`（risk: normal）
- 独立性の推奨（別系列）を満たせない場合の記録: A2 の 2 件は主担当と同じ系列である。共通の盲点がありうる。

### 5.1 A2 の独立レビューと A3 の採否

入力版は、base `8ff9a8fe105f24da636689591a10b290bef15d7d` と、HANDOFF copy の sha256 `527f8794de4b7e6323aadb80bca338a0d03a8fe13cb77c441fbda53d147fd453`。目的レビューの入力は、目的と利用者の原文だけで、sha256 は `32a2bc436c9ccac516bea63ef508c763710277081d4ed15e4d903acc5e73b171`。担当はどちらも主担当と別の context で、互いの指摘を見ていない。どちらも Claude Opus 5.6、Anthropic。A3 の統合は主担当。目的と利用者の文言は変えていない。

アーキテクチャゲート（A）と目的レビュー（P）の採否:

| 指摘 | 採否 | 反映・理由 |
|---|---|---|
| A1 古い版の Editor が `unresolved` を無視し、head で Play に入る | 採用 | §2.2 の版 2、AC7 |
| A2 同期の失敗・中断で前の版の pin が残る | 採用 | §2.2 の「同期中」、I1 の守れない範囲、AC5・AC6 |
| A3 前の commit の結果の file を、今の commit の対応に書ける | 採用 | §2.1 の 6、AC1 |
| A4 取得元が 2 つの時と、設定の file が無い時の規則 | 採用 | §2.1 の 4、AC2・AC3。設定の file が無い時は、既定の root が C# の登録にしか無く道具から見えないので、core と違って不明とし、設定の書き方を表示する |
| A5 実機の対照が pin と head を区別できない | 採用 | AC12・AC13 の `candidateSource` |
| A6 対応に載っていない宣言は head へ進む | 採用（表示） | I1 の対象外と書き、無くなった名前を表示する。止めない理由: CI が配っていない宣言を手元で build して使う人の Play を壊す |
| A7 結果の file が次の batch で消える | 採用 | 説明書の CI の手順 |
| A8 衝突した merge の後は同期されない | 採用 | §2.3 |
| A9 batch の途中の reload で終わらなくなりうる | 採用 | AC11 |
| A10 HTTP の期限、A11 手元の読み取りの失敗、A12 写す範囲と project の場所、A13 理由の文 | 採用 | §2.2、§2.3、AC3 |
| A14 検査 11 の範囲 | 採用 | `Editor/Build/` を足し、`Variants/` だけを外す |
| A15 Harness を直す必要は無い | 採用 | §3 |
| P1 正しさを hook に頼らず、Play の前に版を比べる | 不採用（送る） | core は VCS を知らないという上位の決定（D8）に反する。hook の動く範囲では「同期中」と「不明」で止め、動かない範囲は I1 と §2.6 に書いた |
| P2 近い版で代用しない | 不採用 | 手元で commit するたびに、または CI の終わる前に pull するたびに、Built の Play が止まる。選ぶのは「最新」ではなく祖先で、差は経路 Built + local edits が重ねる。代用が見えないという懸念は採り、commit と探した件数を Console に出す |
| P3 版と Content の対応は後から変わらない | 不採用 | 壊れた build のやり直しを届けられなくなる |
| P4 無い理由を区別して、次にする事を示す | 採用 | AC3 |
| P5 往復の切り替えを通信なしで済ませる | 一部採用 | Content の bytes は cache から使う。対応の照会は通信する（§2.6 に送った） |
| P6 配り終えてから見えるようにする | 一致 | §2.1 の 1 |
| P7 Git を使わない人も同じ経路 | 一致 | UC4、AC13 |
| P8 版の番号の入力、確認の dialog、常駐の process、独自の server を作らない | 一致 | 作らない |

PR #401 の計画レビュー（1 巡目、head `eae0d1d39f43ad82414ff556aa5f1688171a21bf`）の採否。目的と利用者の文言は変えていない。

| 指摘 | 採否 | 反映・理由 |
|---|---|---|
| P1 照会の間に HEAD が変わると、旧い版の pin が一時的に有効になる | 採用 | §2.2 の HEAD の読み直し、I1 の守れない範囲、AC6 と例、M7。lock の間も `git switch` が通る事を再現した |
| P2 「一番近い」と探索の順、表示の距離が一致しない | 採用（小さい方の修正） | §2.1 の 3 を date-order の順に統一し、表示を探した件数にした。G2、AC2 と期待値を固定した例、M8。同じ形の repo で順を再現した |

PR #401 の計画レビュー（2 巡目、head `704fae2768fabfaabbf3dff795642dbda99fc433`）の採否。目的と利用者の文言は変えていない。1 巡目の 2 件は解消と判断された。

| 指摘 | 採否 | 反映・理由 |
|---|---|---|
| P1 依頼・batch・手動の結果を分ける | 採用 | AC12・AC13 と不合格の例、H1〜H3。batch の Editor が依頼を拾わない事を code で確かめた。切り替え直すと依頼がまた残るので、消すのではなく、H1 の c1 のまま batch と手動へ進む順にした |
| P1 版 2 で経路 Built も止まる事を直接見る | 採用 | AC7、`PlayEntryCandidatesTests` の新しい test、M9、限定 run。既存の case は壊れた JSON だけで、版 2 を担保していなかった |
| P2 batch の終了コードを log で代えない | 採用 | AC11・AC13、H2 の記録とやり直しの規則、§2.6、「AC11 の範囲」、M10。reload の配線の仕組みは、使い捨ての入口で実測した |

3 巡目（head `368415698622460aa0cbcbdde18ed3c1206d7ed9`、2026-12-31）: 2 巡目の 3 件は解消、追加の指摘なし、凍結を推奨。判定 C は、AC11 の証拠の区別（偽の口・使い捨ての入口での実測・code の読み。§5 の「AC11 の範囲」）を保つ。

A2 の再レビュー（1・2 巡目の反映について）: 不要と判断した。変えたのは、同期の競合の時の捨て方、探索の順の言い方、判定の条件で、目的・責務配置・公開面は変えていない。変更の差分は、2・3 巡目の外部レビューが読んだ。

## 6. Phase B 実装結果

implementation head は §0 の欄。§4 の順の 1〜6 を全て実装した。実機の scenario は、実装の session では走らせていない（下の「動作確認」で通した）。

### 作った物

- `tools/ContentPin/`: CI が対応を書く `record-git-content.ps1`、HEAD から対応を選ぶ `sync-git-content-pins.ps1`、VCS を知らない書き手 `set-content-pins.ps1`、hook の例 `git-hook.sh`、説明書、test。
- `ContentPinFile` の版 2（`unresolved`）と、`ContentAcquireBatch.Run`（きっかけ `Batch`）。
- `contract-audit` の検査 11 と、`offline-checks` の「Content pin tool tests」の step。
- `tools/s5e-git-content.ps1`。
- 文書: 35 章（pin の file の版 2、依頼、batch の取得）、13 章（`.git-commits/`）、18 章（CI の batch の後）、README の「試す」。

### B 適応（凍結した条件の意味と合否は変えていない）

- **共通の module を足した:** §3 に無い `tools/ContentPin/ContentPin.psm1`。3 本の script が、JSON の厳しい読み（重複した key の拒否）、entry の検査、一時名からの置き換えを同じ code で行うため。
- **H1・H2・H3 を 1 つの case `H` にした:** 基盤は case の終わりに checkout を対象の commit へ戻し、Editor を閉じる。3 つは版・pin・Editor の状態を引き継ぐので、分けられない。手順と証拠の欄は §5 の表のとおり。
- **c2 は対象の commit そのものにした:** 基盤が、case の終わりの HEAD が対象の commit と同じ事を確かめるため。c1 はその子で固定の patch を当てた commit、c3 は c2 の空の子。
- **基盤に `-NoQuit` を足した:** `Invoke-ScenarioBatch` は常に `-quit` を渡していて、batch の取得の入口を動かせなかった。既定の引数は変わらない（test で確かめた）。
- **hook の例の 1 行と、pin の file に書く理由は英語にした:** Windows の console の code page で日本語が化け、理由が読めなくなるため。差し戻しの修正 1 巡目で、`sync` と `set` の失敗の理由も英語にした。進み具合の表示と `record` の表示は日本語のままで、UTF-8 として読む側では化ける。
- **`PlayRefusal` の「次にする事」の欄は変えていない:** §3 の外の file のため。版 2 の理由の文に、file を消さない事と、同期の道具をもう一度動かす事を書いた。
- **手元の test に足した case:** 凍結の後に owner が足した「設定が `lanBaseUrl` だけの時」（AC2）。

### 検査の結果（手元、Windows）

| 検査 | 結果 |
|---|---|
| `tools/ContentPin/tests/ContentPin.Tests.ps1`（AC1〜AC6・AC8・AC9） | 47 件、失敗 0 |
| Unity T1（EditMode。`ContentPinFileTests` 90、`ContentAcquireBatchTests` 19、`PlayEntryCandidatesTests` 41、`ContentAcquireRequestsTests` 44、`ContentAcquireLauncherTests` 65） | 259 件、失敗 0。compile error 0。Unity は自分で終わった |
| `contract-audit`（検査 1〜11）、`docs-audit` | 違反 0 |
| `contract-audit.tests`、`offline-test-scope.tests`、`content-acquire-request.tests` | 失敗 0 |
| Harness の `Scenario.Tests` 25 件、`ScenarioUnity.Tests` 32 件 | 失敗 0 |
| Harness の `ScenarioDriver.Tests` 24 件 | 全件の run は 23 件成功、1 件失敗（新しい driver が `Remove-Item` を使い、静的検査が拒んだ）。driver を直した後、24 件を分けて流し直して全て成功 |

T1 の後に Unity 側の C# は変えていない。

### 外部実装レビュー 1 巡目（head `55c25434`）

4 件とも採用した。凍結した条件の意味と合否は変えていない。

| 指摘 | 確かめ方 | 直し方 |
|---|---|---|
| P1 書き手が拒んで残した旧い pin を、Editor が使える（重複した未知の key） | 再現した。同じ形が他に 2 つ在った: 文字列に戻せない escape と、BOM つきの UTF-16・UTF-32 | §2.2 の「その file は読み手も読めない pin にする」に、読み手を合わせた。未知の key の中の重複と escape も拒む。UTF-16・UTF-32 は、逆に書き手が Editor と同じに読む。拒む本文の一覧 `tests/broken-pins.json` を、書き手と読み手の両方の test が使う |
| P2 `publishPath` の末尾と revision の照合が無い | code で確かめた | 違えば書かずに非 0 |
| P2 大小文字だけが違う 2 つの root が混ざる | 大小文字を区別させた directory で確かめた | 入口の file を、対応を書く root の下から読む。OS ではなく file の有無で決める（2 巡目で改めた） |
| P2 PowerShell 7.0 に無い API を使う | API の版の記載で判断した（7.0 では動かしていない） | 要る版を 7.4 に上げ、各 script の `#requires` と説明書を揃えた。手元で動かしたのは 7.7.1 だけ（レビューの側は 7.4.19 で一部を動かした） |

読み手の変更は、pin の file を手で書いた人にも当たる。版 1 でも、未知の key が重複する file は読めない pin になる。pin の file を使わない人の挙動は変わらない。

### 外部実装レビュー 2 巡目（head `cee791ea`）

2 件とも採用した。1 巡目の直しの穴で、凍結した条件の意味と合否は変えていない。足した test は、直す前の道具で落ちる事を確かめた。

| 指摘 | 直し方 |
|---|---|
| P2 入口の file が在る事からは、2 つの root が同じ所だと言えない（入口だけが写された途中のミラー） | 綴りが大小文字まで同じ時だけ、同じ root とする。同じ所を違う綴りで指した時も拒むので、CI の設定で揃える |
| P2 BOM つきの UTF-8 の不正な bytes を置き換えて読み、壊れた pin を上書きする | `StreamReader` と `File.ReadAllText` は、BOM を見つけると置き換える読みに変わる。書き手と `ContentPinFile` の両方で、BOM から選んだ文字コードを厳しく復号する。一覧 `tests/broken-pin-bytes.json` を両方の test が使う |
| （自分で見つけた）PowerShell の `-ceq` は、表示されない文字だけが違う名前を同じとする | 未知の key を `source` と読んで手書きの entry を消しえた。名前の比較を ordinal にした |

### 外部実装レビュー 3 巡目（head `c1fd807e8e88927488f1c50541ce1c457d499473`）

2 巡目の 2 件は解消、修正差分に追加の指摘なし。レビューの側は Linux・PowerShell 7.4.19 で、取得元の一致と、壊れた bytes 8 種の拒否を動かして確かめた。Unity と実機の scenario は範囲外。これで外部実装レビューは収束した。

### 動作確認

- 対象 head: `c1fd807e8e88927488f1c50541ce1c457d499473`（implementation head との差は HANDOFF だけ）。c1 = `38a6d201`、c2 = 対象 head、c3 = `456f416d`。
- 実行担当・環境: 進行役の session（実装とは別の session。Claude Opus 5.6、Anthropic）。Windows、Unity 6000.6.9f1、2026-12-31 10:00〜10:43。`tools/s5e-git-content.ps1 -RunId op1 -Only P1,P2,H -Commit <対象 head>` を 1 回。driver の終了コード 0、やり直しなし。
- 所要: P1 は 30 分（うち約 21 分は下の stall）、P2 と H は合わせて 13 分。
- 証拠: `TestResults/scenario/s5e/op1/`（`driver.jsonl`、`base/`、`evidence/`、`stall-note-P1.json`、`stall-note-P2.json`）。まだ Artifact Storage に入れていない。

| case | 観測 |
|---|---|
| P1・P2 | 対応の file が 2 つ出来た。c1 → R1 `20261231T010453009Z-322a…`・D1 `e15782d2…`、c2 → R2 `20261231T013039828Z-5061…`・D2 `13d9fcee…`。digest は入口の file の SHA-256 と同じ |
| H1 | `git switch` の後の pin は `source` = `git:<c1>`・R1・D1、依頼の file が在った。取得はきっかけ `Request`・`Acquired`・R1・D1。Play は `EnteredPlay`・R1・D1・`pin` |
| H2 batch | 1 回目で process の終了コード 0（`forced` なし、外から止めていない）。同じ起動の log はきっかけ `Batch`・`Acquired`・R1・D1・`exitCode=0`。前後とも依頼の file は無く、pin の bytes は H1 の後と同じ |
| H2 手動 | 開始は `Started`。その id の結果はきっかけ `Manual`・`AlreadyInstalled`・R1・D1。その Editor の log で、`Request` の取得は H3 の 1 件だけ。Play は R1・D1・`pin` |
| H3 | pin の `source` は `git:<c2>`、表示は `searched=2`。取得はきっかけ `Request`・`Acquired`・R2・D2。Play は R2・D2・`pin` |

- 検証経路の期待と違う観測: なし。
- 外から止めた process: P1 と P2 の publish の Unity。publish の結果（`exitCode` 0）と log の終わりの後、終了だけが進まなかった（既知の終了 stall）。記録の終了コード 0 は自然終了の証拠ではない。publish は、消した後に新しく出来た結果の file で読む（§2.6）。
- 動作確認で分かった、記録と違う点: 道具の表示と例外の文は日本語で、driver が読んだ出力では化けた（`evidence/H/1/H1-switch.txt`）。版・`searched=`・pin に書く理由の部分は読めた。どの端末で化けるかは調べていない。
- `未実施` の条件: なし。

### 差し戻しの修正 1 巡目（発見 C の B-1、F-1〜F-3）

- 担当: 新しい session（Claude Opus 5.6、Anthropic）。記録は `TestResults/s5e-fix1/result.md`。C# は変えず、Unity は起動していない。
- B-1: `ContentPin.psm1` に `Invoke-Utf8Command` を足し、git を読む 2 か所（`sync`、`record`）をこれに替えた。子の process の出力を読む側だけを UTF-8 にする。console の設定は、呼び出し元の端末に残りうるので変えない。
- F-1: `sync` と `set` の失敗の理由を英語にした。F-2: 相対の path を PowerShell の今の directory から読む。F-3: 説明書の文を直した。
- test: 5 件を足した（直す前の道具で 5 件とも落ちた）。`ContentPin.Tests.ps1` は 52 件、失敗 0。`contract-audit` と `docs-audit` は違反 0。
- この修正は実機の scenario が通る script を変えるので、上の動作確認の証拠は、修正した版の AC12・AC13 の証拠に使わない。取り直す。
- `tools/content-acquire-request.ps1` の `-ProjectPath` も F-2 と同じ形だが、`tools/ContentPin/` の外なので変えていない。`set` は絶対の path で呼ぶ。

### 動作確認の取り直し（run `j1`。H の 1 回目は Play の停止で Editor が crash し、2 回目が最後まで通った）

- 対象: `692ebe0b62bdc60de06ab456bdc111930cbd632d`（implementation head との差は HANDOFF だけ）。2026-12-31 11:02〜11:11、9.0 分。`tools/s5e-git-content.ps1 -RunId j1 -Only P1,P2,H`。driver の終了コードは 1。証拠は `TestResults/scenario/s5e/j1/`。
- P1: c1 `24a00c20c2760bbf55880792587f05f892dd4704`、R1 `20261231T020252848Z-9558779285b747519793f463a4a0e783`、D1 `bea83d77…`。終了 stall を外から止めた（`stall-note-P1.json`）。
- P2: c2 は対象と同じ、R2 `20261231T020610444Z-ef416e73996f4fbdbceadf6b66a77bb1`、D2 `46d22a31…`。自然に終わった。どちらも digest は入口の file と同じ。
- H1: きっかけ `Request` で `Acquired`、R1・D1。Play の記録は `EnteredPlay`、R1・D1、`pin`。**この観測の後に、** Play の停止を求めてから約 1 分半応答が無く、Editor が native で crash した（終了コード `-1073741819`）。driver は case H を失敗とした。
- 1 回目の H2・H3 は始まっていない。
- crash の stack: `PlayerLoopController::ExitPlayMode` → `ResetPlayerInEditor` → `ContentLoadFrontend::WaitForAllOperations` → `ContentLoadFrontend::ContentSceneFile_IntegrateAtEndOfFrame`。写しは `j1/crash-H-1/`。
- 読み（言える範囲）: 末尾の 2 つは、既知の crash（Play に入った直後の domain reload。`CONTENT_DIRECTORY_BUILD_FACTS.md`、上位の S4-4d）と同じ。きっかけは違い、今回は Play の停止で起きた。S5-e の差分は、Content の load と Play の停止の code を変えていない。同じ scenario の Play の停止は、`op1` では 3 回とも crash しなかった。原因は確かめていない。
- 扱い: H のやり直しは §5 の回数を超えるので、owner の承認を得てから流した。Phase D で、この観測を事実の文書と S4-4d の入力に足す。
- H の 2 回目（同日 11:29〜11:33、4.2 分。`-RunId j1 -Only H`、対象と P1・P2 の結果は同じ。driver の終了コード 0。証拠は `j1/evidence/H/2/`、`j1/base/H/2/`）:

  | case | 観測 |
  |---|---|
  | H1 | きっかけ `Request`、`Acquired`、R1・D1。Play は `EnteredPlay`、R1・D1、`pin` |
  | H2 batch | 1 回目で process の終了コード 0（外から止めていない）。結果はきっかけ `Batch`、`Acquired`、R1・D1。前後に依頼の file は無く、pin の file は H1 の後と同じ bytes |
  | H2 手動 | `Started`、その id の結果はきっかけ `Manual`、`AlreadyInstalled`、R1・D1。Play は R1・D1、`pin` |
  | H3 | c3 `f026a5a626a31ea507c82bec2c2f1f45d7070a7f`。pin の `source` は `git:<c2>`、`searched=2`。きっかけ `Request`、`Acquired`、R2・D2。Play は R2・D2、`pin` |

- Editor は 2 回とも終了コード 0 で閉じ、crash は無い。Play の停止は、`op1` と `j1` を合わせて 7 回のうち 1 回で crash した。
- 実機の時間の合計は 57.0 分（`op1` 43.8、`j1` 9.0 と 4.2）。

### 確かめていない事

- 実の LAN の server での所要。test は loopback の HTTP だけ。
- Windows 以外での hook と道具。

## 7. Phase C

### 発見 C 1 巡目（head `50b785d8d2e2b146a50dbb1727fdf3c00cf19ea5`）

- 担当: 新しい session（Claude Opus 5.6、Anthropic）。実装・A2 と同じ系列なので、共通の盲点がありうる。所見の全文は `TestResults/s5e-discovery-c/findings.md`。
- 構造の適合: 責務マップと合う。`contract-audit` は違反 0。batch の入口が開始より前に `beforeAssemblyReload` を購読する事（AC11 の code を読む分）も確かめた。
- M1〜M10 の言明: 10 件とも、名指しの test が赤になると読めた。M10 は、終了の要求を 1 回にする守りが `Tick` と `End` の 2 か所に在るので、patch は両方を外す。

| 指摘 | 分類と採否 |
|---|---|
| B-1 日本語を含む path の checkout では、日本語 Windows の既定の code page（932）で同期が失敗し、前の版の pin が残る。git は path を UTF-8 で出すが、道具は console の code page で読む（`sync-git-content-pins.ps1` の `--show-toplevel` と `--absolute-git-dir`）。hook の経由でも再現した | 阻害（G1、AC2）。採用し、B へ戻す |
| F-1 道具の表示を UTF-8 として読む側では、日本語が化ける | 阻害しない。pin に書く理由と hook の最後の行は英語。B-1 と根が同じなので、一緒に直せるなら直す |
| F-2 相対の path が、pwsh の中の `Set-Location` に従わない | 阻害しない。小さいので B-1 と一緒に直す |
| F-3 説明書の「近い順」が §2.1 の 3 と違う | 阻害しない。同上 |
| F-4 検査 11 が、`git ` で始まる普通の文字列も違反にする。今は 0 件 | 後続へ送る（厳しい側の誤り） |

### 発見 C 2 巡目（head `692ebe0b62bdc60de06ab456bdc111930cbd632d`、修正差分だけ）

- 担当: 1 巡目と同じ session。所見は `TestResults/s5e-discovery-c/findings-2.md`。
- B-1 は閉じた（1 巡目の再現の手順で、直接の実行も hook 経由も正しい版になる）。新しい阻害の指摘は無く、未解決の阻害は 0 件。F-2・F-3 は直り、F-1 は失敗の理由の分が直った。
- 後続へ送る物が 1 つ増えた: `tools/content-acquire-request.ps1` の `-ProjectPath` も、相対の path が process の directory を基準にする。base から在る code である。

### 判定 C の前半（head `218ebd796a4ff404c64711472e2063ab6a865d4c`）

- 担当: 実装・発見 C と別の新しい session（Claude Opus 5.6、Anthropic。実装と同じ系列なので、共通の盲点がありうる）。全文は `TestResults/s5e-judge-c/verdict-1.md`。
- AC1〜AC11 は合格。AC12・AC13 と全体の GO は後半で決める。
- 限定 run: 259 件（90・19・41・44・65）、失敗 0。
- patch: M1〜M10 の 10 件とも、名指しの test が赤になった。
- CI: `offline-checks.yml` の run `52884624451`（`audit`、`harness-tests`）。`ContentPin.Tests.ps1` の必須の 52 件が過不足なく PASS。checkout した仮マージの tree は、判定した head と同一。

### 判定 C の後半（head `d85f1e6552e3f9c2d37882d047558025152eff57`）

- 担当: 前半と同じ session。全文は `TestResults/s5e-judge-c/verdict-2.md`。
- **結論: GO。** AC12・AC13 も合格で、AC1〜AC13 を全て満たした。未解決の阻害の指摘は 0 件。
- 合格の証拠には、H の 2 回目だけを使った。1 回目の crash は、H1 の観測が済んだ後に Unity の native の code で起き、S5-e の差分は Content の load と Play の停止の code を含まないので、AC の不成立とは扱わない。
- 残る不確かさ: Play の停止の crash の原因と、S5-e の差分が無い版での頻度は分からない。実機は 1 台の Windows だけ。LAN は loopback の HTTP の test だけ。

## 8. Phase C'

未着手

## 9. Phase D

未着手
