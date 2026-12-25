# Streaming のロード半径と保持半径を有限値に限る（#337）

## 0. メタデータ

- type: slice
- status: B（revision 1、実装完了）
- branch: claude/streaming-radius-finite
- implementation base commit: 5249e79ec44a696f792715bf833c4345dd6f2bb2
- implementation head commit: この票を含む commit
- A3 凍結記録: 2026-12-25、owner の各計画の Phase A・B 実施指示により revision 1（計画 201ea10e16f82a4f99a15e50db2e560129d4f333）を凍結。§5 の限定経路・対象集合を含む。
- risk: high
- 理由: 公開コンストラクターの受理範囲を狭める。
- owner: root
- created: 2026-12-25
- expires: 2027-02-28 または当該スライスの終了時
- harvest to: docs/streaming/STREAMING_CURRENT_SPEC.md と設定の XML コメント
- 取得案内: 凍結原本と実装結果、T0・T1 の原本は専用ツリー内で進行役が保持。store-not-migrated のため正式な保存・引渡しは未了。判定証拠と監査用入力は未生成。
- 引継ぎ票: 次は固定した同一 head で発見 C と独立レビュー。C′ には PR と所見を渡さず、§0〜§5 の凍結条件と実装結果、実装差分と検査原本だけを使う。レビュー後は実装者と分けて判定 C。

## 1. 目的と対象外

- 目的: 距離でセルを出し入れするとき、無効な半径を設定時に検出し、ロード対象が保持範囲から外れる設定を使わせない。正しい半径でのロードと保持の境界は変えない。
- 利用者: セルのロード半径、アンロード半径、未完了の追加要求の上限を決めるゲーム開発者。
- 現況: #337。`StreamingPolicySettings` の単一のコンストラクターは非正と大小関係を `<=` で調べる。NaN の比較は偽で、有限なロード半径に対する正の無限大も通る。`WorldStreamingController` は最短距離を両半径と別々に比較するため、アンロード半径が NaN だと保持集合が空になる。
- 根拠: #327 §4 F と #329 §3 を起点に、上記 base の製品ファイルを .NET 10 で直接参照した。両半径それぞれに負の無限大、−1、0、0.125、100、200、float.MaxValue、正の無限大、NaN、上限に 0 と 2 を与えた162通りで非有限の18通りを受理し、ほかの差は0。前任の b5633d9a の実コードと偽 backend による記録では距離0、即時完了の8 Tick で (100, NaN) が追加4・撤去4、(100, 200) は追加1・撤去0。対象コードの差分なし。Unity での再現とは区別する。
- 要求・制約: 両半径は有限で `0 < loadRadius < unloadRadius`、上限は正。非有限値を補正しない。既存の有限設定の値・例外、ゲームからフレームワークへの依存と同期 Tick の費用を維持する。
- 対象外: 注視点と候補の Bounds 自体の非有限値は別入力。前任の限定実験で候補が外れる例もあるが別件として記録する。政策の変更、S-9 の測定・観測と Scene 制御は各 program が扱う。#344・#345 の Scene 観測や #348 の中核に変更なし。
- 問い: 設定だけで両半径の有限性と保持範囲の包含を保証できるか。次に進むには不正値を設定時に拒み、正しい設定と境界での挙動を維持する。未決事項なし。

| UC | 利用者が決めるもの | 自動決定 |
|---|---|---|
| 設定の生成 | 開発時に先読み距離・往復防止の保持距離・同時負荷の上限を指定 | 生成時に引数を検査し、Tick が対象を選ぶ。追加の操作はない |

## 2. 意思決定と受け入れ境界

- I1 不変条件。非有限、0 以下のロード半径、大小の逆転・同値、非正の上限で設定を返さない。公開の生成箇所と読み取り専用プロパティ、SampleGame、テスト、oracle を検索した。通常の生成は上記の入口のみ。外部ゲームの使用状況は未確認。
- I2 不変条件。正しい設定で、ロードを要求したセルを同じ距離のまま保持対象から落とさない。経路は Tick の desired と retain の比較、完了を反映した次の Tick の撤去。候補1件と有限な注視点で観測する。
- S1 成立条件。有効な3引数をそのまま保持し、無効なときは `ArgumentOutOfRangeException` と原因の引数名を返す。既存の非有限な組で既に拒否していた場合も既存の引数名を保つ。
- AC1（I1・S1）§1 の162通りで、有効な対だけ生成できること。NaN を含む組、(100, +∞, 2)、(float.MaxValue, +∞, 2) は必ず失敗。正の有限 load より大きい float.MaxValue は許す。
- AC2（I2・S1）半径 100 と 200 で、中心から X 方向に101離れた点では未ロードのまま、100で追加1回、完了後に99、100、101、199、200の順に移し追加も撤去も0回、201で当該セルを1回だけ撤去。
- 無限大を使う呼び出しを repo 内に認めず、SampleGame は375と550。最短距離計算は float.MaxValue で初期化し、より小さい時だけ更新する。無期限に保持したい場合にも有限な上限で足りる。従来通った正の無限大の拒否を含む計画を owner の凍結対象とする。
- 分割しない。設定値とその境界を同じ責務で保証する。全 AC と §5 の判定証拠が揃い反証なしで GO、未達は NO-GO。別入力の検査には広げず終了する。A3 後の例外承認・決定記録なし。

## 3. 責務マップ

`unity/Assets/OneStarMaker/` の下で既存 namespace、asmdef、所有者と寿命を維持する。追加依存なし。

| ファイル | 現在行 → 増分の目安 | 責務・境界 |
|---|---|---|
| Scripts/Runtime/Streaming/StreamingPolicySettings.cs | 54 → +4 | 設定自身が生成時に検査。候補交換を超えて存続。公開署名を保ち、XML と例外メッセージに有限性を明記。System のみ |
| Tests/Streaming/StreamingCandidateSetTests.cs | 108 → +40 | 入力検査の既存 fixture で生成と例外を観測。テストごとに完結 |
| Tests/Streaming/WorldStreamingControllerTests.cs | 406 → +24 | 偽 backend と候補1件の既存経路で境界を確認。実 Scene や Editor I/O 不要 |

## 4. 実装計画

1. §5 の2件を先に足す。現行で AC1 が落ち、AC2 は通ることを確かめる。
2. 既存の非正・大小・上限の3検査は式も順もそのまま残す。代入の前に load、次に unload それぞれの NaN と無限大を float.IsNaN と float.IsInfinity で拒否する。これまで通った組だけを新たに拒否し、上限も違反した場合などの既存の例外名を維持する。
3. 先頭 `#nullable enable` を維持し、record、asmdef 追加、Tick への分岐・割当、ベンチマークの変更はしない。署名変更や範囲の見直しが要れば A に戻す。

## 5. テストとレビュー計画

完全名の共通接頭辞は `OneStarMaker.Tests.Streaming.`。

| 条件 | テスト名と観測 |
|---|---|
| AC1 | `StreamingCandidateSetTests.PolicySettings_RadiusDomainAndArguments`。§1の直積を単一テスト内で全件照合。正当性は両半径の NaN・無限大を独立に除いた上で正・昇順・上限を検査。値3つの一致も確認。違反時は旧比較の順に load が非正なら loadRadius、unload が load 以下なら unloadRadius、上限が非正なら maxInFlight。ここまでに該当しない非有限値だけ load、unload の順に違反を返す。(NaN, 200, 0) と (100, +∞, 0) は maxInFlight、(+∞, 200, 2) は unloadRadius、(+∞, NaN, 2) は loadRadius。追加で隣接する有限値 (1f, 1.00000011920928955078125f, 1) も通す。既存の同値と上限0のテストも維持 |
| AC2 | `WorldStreamingControllerTests.Tick_ExactRadiusBoundaries_KeepLoadedCell`。1セルで初回を Loaded にし、各段で履歴と対象を照合。既存の Tick_CellBetweenRadii_IsRetained と Tick_CellBeyondUnloadRadius_IsRemoved も維持 |

誤実装 P1 は追加した非有限検査だけを外し、AC1 の新規テストが失敗すること。AC2 は変更しない政策の保護であり、政策への patch は使わない。

- T0 は `pwsh tools/contract-audit.ps1 -BaseRef origin/develop` と `pwsh tools/docs-audit.ps1`、差分検査。T1 の起点は `^OneStarMaker\.Tests\.Streaming\.(?!Benchmark\.(?:StreamingPolicyByteTests\.|StreamingPolicyMeasurementTests\.S92_AC5_6_Measurement))`。B・判定 C・P1 の限定 run はすべて専用の Explicit 測定を外す。参照検索で追加する先も測定に一致させない。S92ByteExperiment、MeasurementSmoke、Measurement の6件を含まず、AC1・2 と通常のガード・集計試験が走ることを XML で確かめる。B はこの範囲と参照検索で見つけた影響先に絞り、テストを先に追加して旧実装で指定した失敗、その後で修正を確認する。
- Unity 6000.6.9f1、対象 checkout の Editor を閉じた状態で `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -WithGraphics -Filter '<上記の正規表現>' -OutputRoot <毎回新しい空ディレクトリ>`。標準 runner の PC 全体の順番待ちに従う。終了時の停止は Harness README の既知 stall 規則に限る。終了コードだけで通過としない。
- B と別の新規セッションで発見 C、独立レビューの収束後、判定 C が GO 候補で同 filter の限定 run を取り直す。表の各テストと全ケースが XML で Passed、失敗・不確定 0、自然終了と step の成功を照合する。誤実装の patch は判定 C が本節で指定した誤りを1つずつ戻し、同じ範囲で名指しした失敗を確認する。コンパイル失敗は検出の証明にならない。
- head・引数、XML、ログ、step、監視 summary、patch と結果を保存し、所見を除いた固定入力を独立の C′ に渡す。独立レビューと証拠監査には設計・実装・判定に未関与の別セッションを予約。別系列を優先し、同系列の場合は共通の盲点が残ることを記録する。証拠監査と依頼分の外部実装レビュー後、最終 head で同じコマンドから `-Filter` と値を外して全 EditMode 回帰を1回行う。適用除外なし。
- Unity は未実行。既存 EditMode 経路で閉じる。追加の操作・目視・高コスト証拠・人による判定・専用照合スクリプトはなし。初回の試験が成立しなければ環境と製品を切り分け、観測条件を変える場合は A に戻す。
- A0/A1 は OpenAI GPT-6（Codex）。前回の計測を補助資料とし、正式な判定は当該 head で行う。

### 5.1 A2 の独立レビューと A3 の採否

- A3 統合担当は OpenAI GPT-6（Codex）。A2 は観点ごとに別の新規セッションで実施。互いの所見は回答の記録まで隔離した。同系列のため共通の見落としはあり得る。
- 目的レビュー（OpenAI GPT-6）は目的と利用者の原文のみ。SHA-256 `57342A8F6433B5D9E195873A87CA41FC5AC48AAD2D233CDE4632FFE738DF0770`。
- 構造・責務・寿命・検証経路（OpenAI GPT-6）は §0 の固定 base の clean detached checkout と A1 全文の固定 copy。SHA-256 `13389DF5C86C4826BF6DCAEB851BD3ACFBA2BB592B7630303DE9065919333972`。
- 代替構成（OpenAI GPT-6）は同じ固定 base と A0 限定の原文。限定 copy の SHA-256 `A3C0588642811C8663257003D522A1524BBEDD63BDEB49E309CC4B32FA63A820`。A1 を渡していない。
- 目的の入力拒否、無補正、追加操作不要、既存の負荷上限を採用。等しい半径を許す案は現行のヒステリシスと既存の同値拒否試験に反するため不採用。
- 代替案の生成時だけでの検査、隣接値と前後の境界試験を採用。構造レビューで、上限も無効な18組の引数名が変わる反例を確認。既存の拒否を先に通し、新規拒否だけを足す順に改めた。
- 目的と利用者の変更なし。外部計画レビューは下記。凍結は §0 に記録した。

- Draft PR #350 外部計画レビュー1巡目（OpenAI GPT-6、起草・A2 と別の新規セッション）。同系列のため共通の見落としは残る。固定 head `e3b8a4809472a8502e4b1d248ec66928a35a693c` と base の実装を静的に照合。専用指定を要求する Explicit 測定も旧 filter では選ばれる指摘を採用した。通常の4例を選択し専用測定8例を除外する正規表現を静的に照合した。全回帰は従来通り空 filter。目的・利用者は不変。既定の責務・方式と受け入れ条件を変えず観測を具体化したため、A2 は再実施しない。

## 6. Phase B 実装結果

- 実装担当は OpenAI GPT-6（Codex）。凍結 719e289b の revision 1 を照合。StreamingPolicySettings の生成時に両半径の NaN と無限大を拒否します。既存の検査を先に通すことで、引数が複数不正な場合にも従来の例外引数名を維持します。Tick は変更していません。
- Unity 6000.6.9f1 EditMode（Windows、描画あり）。修正前は306件成功し、AC1 の load=0.125、unload=Infinity、上限2で期待した例外が出ず1件失敗。AC2 は成功。修正後は AC1・AC2 を含む307件成功、失敗・不確定0件。前後とも専用測定8件は XML の Skipped で実行なし。修正後は自然終了、step passed、exitCode 0。
- 参照箇所を確認し §5 の Streaming 範囲で実施。git diff --check、契約・文書監査はエラーなし。動作確認は対象なし。判定 C、証拠監査、全回帰は未実施。

## 7. Phase C

- 発見: 未実施
- 判定: 未実施
- 全回帰ゲート: 未実施

## 8. Phase C'

- 独立レビュー: 未実施
- 証拠の監査: 未実施

## 9. Phase D

所見の突合、owner の判断、保存・引渡し、harvest、task 終了と後始末は未実施。
