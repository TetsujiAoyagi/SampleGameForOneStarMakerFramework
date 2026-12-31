# DebugStudio の保存ログから異常の手掛かりを見つける

最初に扱うのは、Scene を閉じた後で Asset の参照が見えた時の調査。たとえば Title の終了が frame 120、保持数が 121 で 0 件、180 で 2 件なら、**両方**を根拠の行とともに返す。再入場があり得るので、180 の 2 件を前の Title の解放漏れと断定しない。

## 0. 計画の位置付け

- type: program
- status: A0 revision 2（後続 3 件は提案）。[Scene 解放後の参照調査](../../tools/DebugStudio/src/DebugStudio.Cli/README.md#asset-retention-after-a-scene-unload) は PR #409 で実装済み。
- branch: `develop` に保管。後続候補の作業ブランチは着手時に作る。
- implementation base commit: 未固定（後続候補）
- implementation head commit: 未固定
- owner: root（依頼者）。作成 2026-12-31。期限は 2027-03-31 または置換時。期限に継続と残す項目を見直す。
- risk: normal（計画）。各実装は個別に評価する。使い方・判定限界・例は [CLI の README](../../tools/DebugStudio/src/DebugStudio.Cli/README.md) に置き、実証した要点だけを必要に応じて [Streaming 現状仕様](../streaming/STREAMING_CURRENT_SPEC.md) に戻す。

## 1. どの調査を自動化するか

現行の `telemetry` は保存行の抽出、`--scene-retention` は Scene 解放後の参照調査、`--frame-capture` は個別のフレーム記録の検査、`compare` は起動・SceneLoad の時間と件数などの比較を提供する。[S-9 の観測](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md) のうち、複数の行を手で照合して初めて分かることを順に CLI に移す。誰が調べても元の行に戻って判断を再現できることを目標とする。

| 順 | 開発者の問い | 使う記録と最小の成果 | 次へ進める条件 |
|---|---|---|---|
| 1　Asset の参照 | 閉じた Scene 名でいつ何件の参照を観測したか | `ScenePhase` と `AssetRetention` を照合し、各標本の正の件数、確認した 0、観測不足を返す。観測番号の飛びと観測再開も示す | 別 session の混入、明細の欠落、再入場、0 の後の再出現を合成ログで区別できる |
| 2　Streaming の待ち | 要求を出してから Stable に達するまでどこで待ったか | `StreamingStats` の AddIssued から bind を親 span でたどり、session・Director・個体と観測時計で `ScenePhase/Initializing` の Stable 到達に結ぶ。到着しなかった候補も母数に残す | 同名再入場を区別し、欠けた端点、複数候補、別時計を所要時間に変換しない。`SceneRequest` の Ready とも区別する |
| 3　フレーム間隔 | ロード前・中・後のどこで長いフレームが増えたか | 既存の `--frame-capture` の結果で trigger と区間を確認し、区間別の観測数、最大値、欠測を並べる。Summary だけなら窓単位に留める | 保存漏れと採取漏れを分け、観測の重なりから原因を断定しない。既存コマンドだけで足りれば終了 |
| 4　実行間の比較 | 同じ手順の 2 回でどの観測が変化したか | 既存の `compare` と重複しない指標を 1 つ選び、条件・標本数・差分・比較不能理由を出す | 各指標の単独判定が安定し、母数が違う時や片側欠測時の読み方を定義できる。実行をまたいで個体の連番を照合しない |

2〜4 は着手候補。1 の結果を見て、実ログの調査で繰り返す作業が残るものだけを個別に計画する。2 と 3 は互いの実装を必要としない。欠測の意味は指標ごとに違うため、先に共通の判定基盤を作らない。比較の前に、同じ診断を実際に複数箇所で使うと分かった時点で共有を検討する。

## 2. Cloud で進める境界

- 対象は .NET 8 の DebugStudio CLI とそのテスト。保存済みの正規化 NDJSON と、現行の export 型で作る小さな合成データを使う。既存の reader と入力規則を共用する。結果は機械からも読める JSON で返し、観測値と不明の理由を分ける。
- 最初のスライスでは Cloud で Linux の動作を確認し、正式な判定を承認済み Windows 環境の別セッションで行った。判定原本は同じ Windows 環境の Artifact Storage に保全した。実行条件と確認結果の要約は [PR #409](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/409) に残した。
- 必要な観測が記録に無ければ、その不足と再現例を残す。送信側の変更や新規採取は別の計画で扱う。Unity の実行時負荷、実ゲームでの発生率、常駐メモリへの効果はこの計画では測らない。
- 公開するのは仕様・合成例・テスト。実ログ、個別の環境情報、判定の生データをリポジトリに置かない。外部へのログ送信や自動修正は加えない。
