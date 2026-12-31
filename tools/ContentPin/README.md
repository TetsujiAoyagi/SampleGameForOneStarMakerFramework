# ContentPin

Git の版を切り替えたら、その版に合うビルド済み Content が Unity Editor に揃うようにする道具です。

- **CI** が、build した commit と revision の対応を、Content と同じ取得元の root の `.git-commits/<commit>.json` に書く（`record-git-content.ps1`）。
- **開発者の checkout** の hook が、HEAD に合う対応を探し、pin の file（`UserSettings/OSMContentPin.json`）を書いて取得を依頼する（`git-hook.sh` → `sync-git-content-pins.ps1` → `set-content-pins.ps1`）。
- 開いている Editor は依頼を拾って取得する。閉じていれば、次に開いた時に拾う。

`pwsh`（PowerShell 7.4 以上）が要ります。各 script の引数と失敗の条件は、script の先頭の説明にあります。

## CI: 対応を書く

その commit で配る宣言ごとに 1〜3 を行い、全部が publish し終わった後に 4 を 1 回だけ行います。対応の file が在る事が、その commit の Content が揃った印になります。

1. 前の結果の file（`artifacts/bs2b/batch/last-result.json` など）を消す。Unity が batch の method の前に終わると、前の commit の成功の結果が残るためです。
2. Content の batch（`SampleGameContentBatch.BuildAndPublish` か `SampleGameUnitReleaseBatch.Run`）を動かす。
3. 結果の file を、宣言ごとの別の名前へ写す（次の batch が消すため）。
4. 写した結果を全部渡して、対応を書く。

```powershell
pwsh tools/ContentPin/record-git-content.ps1 -Commit <build した commit> results/spring-full.json results/units.json
```

publish に成功した batch の後に、Unity の process が終わらない事があります（[Harness README](../Harness/README.md#unity終了時の既知native-stallと調査の停止規則)）。job には timeout を置き、終了コードを得られなかった publish は、1 で消した結果の file が新しく出来た事と、その `exitCode` が 0 である事で読みます。

## 開発者: hook を入れる

checkout ではなく、共有の `.git` の下に道具の写しを置きます。古い commit へ切り替えて `tools/` が無くなっても動くようにするためです。worktree は同じ写しを使います。Git Bash で、repo の root から:

```sh
osm="$(git rev-parse --git-common-dir)/osm"
mkdir -p "$osm" && git archive HEAD tools/ContentPin tools/content-acquire-request.ps1 | tar -x -C "$osm"
```

`post-checkout` と `post-merge` の両方の hook に、次の 1 行を足します。hook の file が無ければ、先頭を `#!/bin/sh` にして作ります。Git LFS などの既存の hook が在れば、その行を残したまま足します。

```sh
sh "$(git rev-parse --git-common-dir)/osm/tools/ContentPin/git-hook.sh" "$@"
```

- 道具を更新する時は、最初の command をもう一度動かします。
- 取得元は checkout ごとに設定します（`unity/UserSettings/OSMContentOrigin.json` に `{"originRoot":"<directory>","lanBaseUrl":"http://<server>/"}`）。新しい worktree にも要ります。`originRoot`（手元の directory）と `lanBaseUrl`（HTTP）のどちらか片方だけでも動きます。`lanBaseUrl` だけなら、LAN だけを見ます。ゲームが登録した既定の root は、この道具からは見えません。
- hook は、同期に失敗しても Git の操作を失敗にしません。理由は標準エラーと、Play の拒否の理由に出ます。

HEAD に対応が無ければ、祖先を `git rev-list --date-order` の順（日時の新しい順。子は必ず親より先）に見て、最初に対応が在る commit の物を使います（HEAD を含めて 200 件まで）。どの commit を選んだかは、hook の出力と Console の `[ContentAcquireRequest]` の行に出ます。

合う版が決まらない時（取得元に届かない、対応が見つからないなど）は、pin の file に「不明」と理由を書きます。その間、手書きの entry が無い宣言は、取得も経路 Built の Play も止まります。file は消さず、理由を直してから次の節の command を動かしてください。消すと、版に関係なく取得元の最新の Content へ進みます。

## 手で同期する

hook の動かない操作（`git reset --hard`、衝突を手で直した merge など）の後と、CI が後から終わった時は、手で動かします。

```powershell
pwsh tools/ContentPin/sync-git-content-pins.ps1
```

## Git 以外で使う

版と Content の対応を自分で持っているなら、`set-content-pins.ps1` に 4 つの値（`contentSet`・`target`・`revision`・`manifestSha256`）を渡します。この script は VCS を知りません。

```powershell
pwsh tools/ContentPin/set-content-pins.ps1 -ProjectPath unity -Source 'svn:1234' -Contents (Get-Content -Raw contents.json)
```

道具は、自分が書いた entry（`source` を持つ物）だけを入れ替えます。手で書いた entry には `source` を付けないでください。付けると次の同期で消えます。

## Editor を開かずに取得する

夜間の job などで先に取り終えるには、batch の入口を使います。取る物は、その checkout に保存した Run Purpose と経路（`OneStarMaker/Play Entry` の窓の選択）、pin、取得元の設定で決まります。経路が Built + local edits なら、Run Purpose と別の名前の共有ビルドを取ることがあります（[Architecture 35](../../unity/Assets/Docs/Architecture/35-declared-play-path.md#共有ビルドの供給と利用目的)）。

```powershell
& <Unity.exe> -batchmode -nographics -projectPath unity -executeMethod OneStarMaker.Editor.Play.ContentAcquireBatch.Run -logFile acquire.log
```

`-quit` は付けません（付けると、取得を始めずに失敗します）。成否は process の終了コードで読みます。0 は、取得が済み、その revision が Play の候補になった時だけです。別の名前の共有ビルドを取った時の 0 は候補になった事までで、使えるかは Play を押した時に決まります。その共有ビルドが単位に分けた revision なら Play は使えないので、取得できても 5 で終わります。job には timeout を置き、process が終わらなければ失敗として扱います。log に成功の行が在っても、成功に読み替えません。

## できない事

- 対応の file が正しい事は、取得元を信じます。`manifestSha256` の照合は、対応が名指した revision と届いた Content が同じ事を確かめるだけで、LAN の server が渡した対応そのものが本物かは確かめません。
- 取得元の古い revision を消す時は、それを指す対応の file も消してください。残すと、その commit の取得が失敗します。
- 対応に載っていない宣言は pin なしになり、取得元の最新へ進みます。前の版で pin が在った宣言が載っていない時は、その名前を表示します。

## test

```powershell
pwsh tools/ContentPin/tests/ContentPin.Tests.ps1
```
