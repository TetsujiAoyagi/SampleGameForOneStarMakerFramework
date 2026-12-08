---
name: osm-unity-editor
description: >-
  Use when editing Unity scenes, SceneResource assets, WorldCell generator menus,
  Addressables, or AuthoredRoot transforms in this OneStarMaker / SampleGame
  repository. Overrides upstream unity-cli for this repo: open the local Editor
  when needed, then use named Pipeline commands or eval; keep Unity batch tests/builds
  in Phase C unless the task's A3 fixes a limited Phase B test route. Never YAML-edit .unity when an Editor is reachable. Cloud agents
  without an Editor do not invoke the Unity CLI.
---

# OSM Unity Editor（このリポジトリの上書き）

公式 `unity-cli` skill より **このファイルを先に守る。** 公式が載せる `unity test` / `unity run` はこのリポジトリでは使わず、バッチテストとBuildの判定はPhase Cに分ける。

## 環境

- **ローカル:** まず `tools/unity-editor.cmd status` で接続と対象projectを確認する。Editor が閉じていれば、作業に必要なときは `unity/ProjectSettings/ProjectVersion.txt` の版と対象pathを確認し、Unity CLI の `open` でこのprojectを起動してよい。人間の在席や手動起動を待たない。`ready` 後は同ラッパーの `command` / `eval <UTF-8 Base64>` で操作する。起動方法は `unity-cli` Skill の該当コマンド参照に従う。
- **Cloud / Editor が無いマシン:** Unity CLI を叩かない。C# と git 上の宣言（manifest / HANDOFF）だけ書く。

`com.unity.pipeline` は `unity/Packages/manifest.json` に宣言済み。`packages-lock.json` はローカルで Editor を開いたときに UPM が書く。手で lock を捏造しない。バージョンが Editor 側でずれたら lock を正とする。

`unity/Library/` と `unity/Temp/UnityLockfile` はブランチを捨てても残るため、起動前に対象projectと既存Editorを確認する。

## 標準入口と権限

- ローカルのEditor操作はリポジトリルートから `tools/unity-editor.cmd status` / `tools/unity-editor.cmd command ...` を使う。ラッパーはPATH上のUnity CLIを優先し、無ければ `%LOCALAPPDATA%\Unity\bin\unity.exe` を解決し、通常はこのリポジトリの `unity/` を接続先に固定する。CD0 E7の使い捨てhostだけは `--cd0-player-host` を先頭へ付け、固定path `artifacts/cd0/player-host/unity/` へ接続してよい。任意project path指定には一般化しない。
- Cursor IDE / Cursor CLI / Claude Code / Codexでは、任意のshell全体ではなく `tools/unity-editor.cmd` のcommand prefixだけを永続許可する。`pwsh`、`unity.exe`、`Unity.exe` 全体を無確認にしない。
- 設定例はCursor IDEの `terminalAllowlist` に `tools\\unity-editor.cmd`、Cursor CLIのallowに `Shell(tools\\unity-editor.cmd)`、Claude Codeのallowに `Bash(tools/unity-editor.cmd:*)`。Codexは承認画面で同prefixをAlways allowにする。個人設定はgit管理しない。
- prefix allowlistがshell制御演算子の後続まで許す実装もあり得る。`tools/unity-editor.cmd ... && 別command` のように連結せず、1 tool callをラッパー1 invocationだけにする。allowlistは安全境界ではなく承認疲れを減らす補助と扱う。
- ラッパーは開いているEditor用の `status`、`command`、任意C#用の `eval <UTF-8 Base64>`、Safe Mode診断用の `pipeline list` だけを通す。`.cmd`のquote再解釈を避けるため、C#はUTF-8 bytesをBase64化して `eval` に1引数で渡す。Editorのopen、CLIのinstall/update、Build、MCP設定は必要な権限でUnity CLIまたはリポジトリの標準手順を使い、承認境界を迂回しない。
- Unity CLIは更新してよい。更新後は `unity --version`、ラッパーの `status`、`command` discoveryを再確認し、公開command名を推測で固定しない。
- Unity MCPは任意の補助経路。人間が希望し、導入済みで到達可能なら使ってよいが、計画・実装・テストの前提条件にしない。MCPが無い/壊れている場合もPipeline CLIで同じ作業を継続できること。

## やってよい

1. `tools/unity-editor.cmd status` で接続を確認する。閉じていて必要なら正しい版・project pathでEditorを起動し、`ready`を確認する。
2. `tools/unity-editor.cmd command` で **この Editor が公開している名前** を見る。推測でコマンド名を固定しない。一覧は長いので、名前で絞って見る（例: `tools/unity-editor.cmd command | Select-String refresh`）。出力を絞るフィルタ（`Select-String` 等）へのパイプだけは、上の「連結しない」の例外とし、他の command へはつながない。存在しない名前を呼ぶと一覧全体がエラーとして返る。
3. 名前付き command を先に使う。Pipeline 0.4 系なら `move_asset` / `open_scene` / `save_scene` / `set_transform` / `menu` が候補。
4. 名前付き command が足りないときだけ `tools/unity-editor.cmd eval <UTF-8 Base64>`。PowerShellなら `$encoded = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($code))` で作る。
5. `eval` で長い処理（content build など）、観測、測定を行う前、Library の無い worktree で Editor を開く前に、[実測の事実](references/editor-eval-facts.md) を読む。timeout の応答の読み方、Editor が working tree に残す差分、値が取れない観測の対象を置いている。
6. S-4b P3 以降、`WorldCellStreamingSliceCreator` / `SeasonWorldGenerationCommand` メニューは HEAD に無い。Generate を再実行しない。

## Phase B でやってはいけない（H2未適用）

- `unity test`、`unity run`、`pwsh tools/run-tests.ps1`、Addressables ビルドの実行・判定（Phase Cに渡す）

## Editor 操作でやってはいけない

- 接続できる Editor があるときの `.unity` / `.prefab` / `.asset` YAML 手直し
- 単独の `git mv` をシーン移送の正本にする（GUID は `move_asset` が運ぶ）
- Safe Mode（コンパイルエラーで Pipeline が載らない）を YAML 編集で迂回する。C# を直して Editor を立て直す
- Cloud セッションで `unity` バイナリを入れて接続確認したことにする
- 本番の Scene / Prefab / Addressables 等を依頼された範囲の外で変更する。範囲内でも広範な再生成・上書きは、個別に影響を確認してから行う。Test/Build用assetや出力は作業範囲と生成先を確認して扱う

## テスト

H2未適用のUnity作業では、Phase B の実装エージェントはEditorでのコンパイル確認まで行い、Unityテストは走らせず「未実行」と報告する。H1適用のArtifacts/Harness作業はUnityを変更せず、完了引渡し時のofflineテストをBで実行する。B限定のUnityテストは、A3 snapshotが実行経路と対象集合を固定したtaskだけに成立する。完了済みH2cの実例は `tools/Harness/README.md` の「H2c Unity pilot」を正とする。Phase C はEditorを閉じてから `osm-workflow` に従い、標準 `run-tests.ps1` と必要なBuildを人間の在席を待たず実行してよい。run の終わりを確認の繰り返しで待たない時は、`run-tests.ps1` を `tools/Harness/watch-unity-run.ps1` 越しに起動する（使い方・終了コード・読み方は [Harness README](../../../tools/Harness/README.md#unity-の-run-を見張る)。exit 0 は test の PASS ではない）。`unity test` / `unity run` はPhase Cでも使わない。自分で起動したEditorだけを未保存変更の確認後に正常終了させ、人間が開いたEditorを強制終了しない。
