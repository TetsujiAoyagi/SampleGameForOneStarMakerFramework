# AI 主体の開発プロセスの観測・評価・改善 program（提案）

## 0. メタデータと位置づけ

- type: `program`
- status: `A`（A0/A1 入力の提案、未承認・未凍結。実装キューではない）
- branch: `docs/ai-development-process-observability`
- 調査 base: `701bad0601f3388b7452cbf7a3853db495e12d98`（develop、2026-11-29）
- owner: root（提案。採否・予算・着手順は owner が裁定）
- created: 2026-11-29
- expires: 2027-01-31 または置換 revision（提案。継続する場合は明示的に見直す）
- harvest to: 実際に成立した恒久的な運用契約は既存の workflow skill / workflow-rationale.md、導入した観測ツールの現状仕様は当該ツール README。採用しない比較・実験記録は保存・引渡しの後に Git 履歴へ。完了・棄却・置換時は Phase D の規則に従い本書を削除する。
- 次の担当: owner による目的・予算・着手可否の裁定、続いて未関与者による目的・アーキテクチャ・検証経路のレビュー。採用後は T0 から個別 HANDOFF を作成する。
- 未実施: A2 独立レビュー、A3 凍結、ローカルログ取得、外部ツールのインストール・実行、docs-audit/contract-audit。Evidence 取得案内は未生成。

本書はプリンシパルの提言を外部計画レビューへ供するための program 候補であり、現行 workflow の規則を上書きしない。Draft PR の作成は owner の依頼によるが、実装承認や各数値の承認を意味しない。既存 program の順序を変更しない。採用してマージする場合は docs/README.md の作業台の現況と整合させる。

## 1. プリンシパルとしての提言

### 1.1 目的と利用者

目的は、信頼できるソフトウェアと技術的知見を、より少ない資源で継続的に得ること。AI 主体の開発プロセスを、観測・評価・反証・リファクタリングできるシステムとして扱う。利用者は owner と各開発担当であり、開発基盤の利用者やゲーム利用者の価値を間接的に支える。

最適化対象は Phase A/C/C' の個別費用ではない。問いの設定から、信頼できる回答を得て次の開発で利用できるまでの総資源消費である。成立・不成立の双方を成果とし、未回答・移送・打切りと区別する。技術実験の否定結果は失敗コストに自動分類しない。

**提言 P1: 品質保証プロセス自身にも、OSM が製品に要求するのと同じ証拠主義を適用する。** 現行規則を守ったこと、あるいは指摘が減ったことは、その規則の有効性の証明ではない。プロセスを変更する際は欠陥検出能力・誤判定・目的達成・費用を比較する。

**P2: まず観測し、次に実験し、最後に規則を変更する。** C' の削除、Phase A の追加強化、モデル固定は今回の目的ではない。現行の品質境界を弱めないままベースラインを得る。

**P3: 外部の既存成果に乗る。** AI ログの解析、価格表、評価ランナー、隔離、可視化、プロセスマイニングは既に外部で実装されている。OSM が独自に所有する価値があるのは task/Phase/問い/契約の意味、過去の事故と正常例、成立判定基準である。既存ツールの導入自体を目的化せず、適合しない場合は採用しない。

**P4: 人間の意思決定を尊重し、人間が配管になることをやめる。** owner の目的・許容リスク・スコープ・例外の裁定は残す。SHA の転記、既知の証拠の探索、結果転記、単純照合、同じ情報の再説明は削減候補。人間の操作・割込み・復旧と、AI を待つだけで他の作業が可能な時間を区別する。

**P5: 規則を増やす前に原因を直す。** 事故ごとの指示追加はコンテキスト・認知負荷・手続きの退行を生む。既存規則の一般化・削除・機械化を比較する。規則の変更は文単位の到達性と独立 fixture による回帰確認を行う。規則の多さを成熟度と誤認しない。

**P6: 計画を横断するのは契約が横断する場合に限る。** API、所有権、寿命、状態、移行途中の保証、検証の依存を共有するスライスに横断 Planning/レビューを適用する。独立した作業まで巨大な context に入れない。詳細一括計画よりも、共通契約だけを先に設計して各スライスの A1 に渡す方式（Contract-first）を比較候補とする。

### 1.2 現行プロセスの評価

| 工程 | 担保するもの | 検証すべき仮説 |
|---|---|---|
| A0/A1 | 問い、設計、検証可能性、範囲 | 要求が正しいか、詳細化の限界利益があるか |
| A2/A3 | 目的・構造・条件の独立批判、採否、凍結 | 複数レビューの追加価値、修正が誘発した再指摘、誤指摘 |
| B | 固定契約の実現、新事実の分類 | 適応と設計再開の区別、実装不能な計画の割合 |
| 動作確認/発見 C | 実装の構造・契約・失敗経路の発見 | 重い検証前の発見が総費用を減らすか |
| 判定 C | 固定 head の成立性、証拠の照合 | false GO / false NO-GO、期待値自身の正しさ |
| C' | 独立監査、共通の見落としへの対抗 | 無指摘時の保証能力、C との補完、共通モード故障 |
| D | 知見の保存、引渡し、harvest、後始末 | 保存と復旧にかかる費用、知見を再利用できたか |

現行の発見 C と判定 C の分離、決定的な検査の共有、固定 head と証拠の対応、C' の blind 性、後続への移送、HANDOFF の harvest は合理的な設計である。しかしそれは評価の出発点であり、最適性の証明ではない。

A3 以降は blocker の範囲が凍結条件・常時契約に限られるため、後工程の指摘減少には分類規則の効果も混ざる。移送は解決ではない。独立モデルでも同じ誤った期待値や仕様を見れば同じ誤りを見逃す。監査はモデル系列、入力、セッション、検証手段、問題設定の独立性を分けて考える。

### 1.3 OSM で直接確認した事例と限界

- [workflow-rationale.md](../../.agents/skills/osm-workflow/references/workflow-rationale.md): 2026-08-06 の SceneGraph では 480 応答、実効 23.7M token、履歴再読 11.7M。5 セッション分割で約 40% 減という値は推定であり比較実測ではない。現在の課金 token やクレジットとも別物。SceneGraphView の肥大化、構造レビュー導入、古い計画書の肥大化も記録されている。
- [PR #194](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/194): 常時指示の縮小 7,945→5,823 bytes。移動 23 文のうち 2 文が途中で必読経路から脱落。3 場面の少数 fixture を試したが、モデルも揃っておらず無劣性の証明ではない。プロセス回帰テストの先例として重要。
- [PR #215](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/215): 別 repo の予約解除、証拠上書き、大小文字差などの修正、空 Base64 の誤指摘取り下げ、manifest や blind 入力の指摘。実装欠陥・誤検出・保証基盤の欠陥を別に評価する材料。
- [PR #212](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/212): 後続の計画文書には判定 C/C' 阻害指摘ゼロとモデル系列の独立性制約が併記されている。無指摘と監査能力は別。
- [PR #221](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/221): S4-3b の凍結時 PR 本文に、目的 0、構造 7、不変条件・検証 8、外部 5+7+4、横断 7、凍結前 6、内部点検 9、再レビュー 5、計 58 の延べ指摘。重複除去した欠陥数でも、費用削減の実証でもない。中間版の reload 制約 O-4、共通 member の責務境界などが横断レビューの具体的な論点。実装前のため後工程効果は未観測。
- [PR #224](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/224)（調査時点 open）: PR 本文によれば #220 の外部計画レビュー 5 巡後でも、判定 C 照合の試行で 31 ケース一致、解釈を選んだ箇所 20、合否を変える読み 3 が判明。subagent 1 本、Unity 起動なし。判定可能性の検証を安く前倒しする有力例。報告値であって生証拠の再実行はしていない。#224 を本 program のために変更しない。

Phase C 以降の手戻り減少は owner の体感。全 PR の重複排除、修正前後の統計、AI サービス利用量、実機証拠、拘束時間は未取得。現行方式の費用優位も劣位も断定しない。

## 2. 評価契約（program に対する最低条件の提案）

### 2.1 不変条件

- 観測機構の停止・欠測・失敗が、通常の開発、GO 判定、task の終了、Evidence 保存・引渡しに影響しない。観測は品質ゲートではない。
- 既存の Workflow / Artifacts / Harness / Unity / DebugStudio の責務を拡張しない。ゲームの実行時 telemetry とは異なる領域。既存の store へ書かず、lock や lifecycle を操作しない。採用ツールは別プロセス・ユーザー制御下で動かす。
- AI ログ本文、指示、秘密、個人情報、ローカル path、Evidence reference/packageSha256、内部台帳を Git・PR・外部サービスに送らない。既存の盲検性・Evidence 保存規則に従う。収集に必要なアクセスは owner が承認し、サブスクリプション・API 利用条件を尊重する。
- 異なる provider の credit/token/利用枠/実課金/参考 API 価格を合算しない。不明は null。部分的な観測を全体と表現しない。人間の手入力で精度を捏造しない。
- 既存契約を変更する実験は本番判定に影響しない shadow で先行する。現行条件を守ることと目的の成立性を別々に評価する。

### 2.2 成立条件（最初の観測 pilot）

1. 現行セッションログを既存 OSS または公式 export から読める範囲で取り込み、provider/モデル/単位/期間/取得元/欠測理由を識別できる。追加課金と参考価格を混同しない。
2. OSM の task/Phase へ一意に結合できる行と、共有・不明の行を区別できる。再取込で二重計上しない。
3. 1 つ以上の完了 task と進行中 task、並行 worktree、再開・差し戻し、共有計画を含む期間を集計できる。実測の対象と非対象を明示する。
4. 現行の開発を阻害せず、owner が週次集計を見て次の改善実験を選べる。日々の手入力は原則なし、必要なら 1～2 分程度の粗い拘束時間記録に限定する。
5. 採用したツールを停止・撤去しても開発が継続でき、秘密の転送・公開・常駐が残らない。採用しないという結論も有効な成果。

## 3. 現実解: 外部成果を利用した開発プロセス telemetry

### 3.1 外部 OSS の一次選定（採用確定ではない）

2026-11-29 に GitHub の repository metadata と下記主要候補の README を取得した。機能は文書上の主張。バイナリ・ライセンス範囲・Windows 実行・実ログとの一致は T0/T1 で検証する。バージョン固定は採用時に release/commit 単位で記録する。上流の README 変更を暗黙に追わない。

| 候補 | 利用できる可能性 | 採用の障壁・確認点 |
|---|---|---|
| [Tokscale](https://github.com/junhoyeo/tokscale) | 軽量 CLI、Claude/Codex ログ、Cursor API キャッシュ、JSON 集計の第一候補 | 必要粒度で session/cwd/time/model を出力できるか。Cursor IDE と CLI は別、cookie や自動ログインを既定にしない。README は MIT + AGPL-3.0 と記載するため使用部分のライセンスを確認 |
| [budi](https://github.com/siropkin/budi) | repo/branch/ticket/session 別分析、Claude/Codex/Cursor、Windows の導入手順 | init は daemon・自動起動・status line/extension を設定するとの記載。導入せずに import/export できるか、ネットワーク・資格情報・撤去を先に確認。MIT。更新状況も確認 |
| [Decant](https://github.com/dosu-ai/decant) | repo/worktree を含むセッション分析、JSON/ATIF export、tool/file/context の分析 | native Windows の公開バイナリなし、Cursor CLI token はログにない。transcript を複製し、Docker 構成で archive API の露出に注意。Apache-2.0。WSL 等を追加する価値が生じた時だけ |
| [Token Meter](https://github.com/splunk/token-meter) | ローカル利用量、branch 集計、session 比較、再作業分析の参考 | Windows Beta。push 後を再作業と扱う推定は OSM の Phase を表さない。MIT。現状は代替候補 |
| [Coder Eval](https://github.com/UiPath/coder_eval) | YAML task、Skill の発動、Agent/設定 A/B、採点・隔離 | Claude/Codex 対応を README で確認。Cursor/Grok は標準対応未確認。Windows 固有実行・契約/費用・採点 oracle の独立性。Apache-2.0 |
| [Harbor](https://github.com/harbor-framework/harbor) | Agent 比較・Docker 等の隔離・実行記録 | API 利用条件、WSL/Docker、Windows Unity への直接適用不可の可能性。Apache-2.0。Coder Eval の代替 |
| [ReviewBench](https://github.com/review-bench/ReviewBench) | PR レビュー評価、Agent contract、Codex 例、judge/採点 | 独自 dataset とレビュー出力の投入可否、judge の誤り、外部への payload 送信条件。MIT。計画/Evidence の評価は別途必要 |
| [Inspect AI](https://github.com/UKGovernmentBEIS/inspect_ai) | 汎用評価ランナーと採点 | 上記で不足した場合に限る |
| [PM4Py](https://github.com/process-intelligence-solutions/pm4py) | 既存 event から経路、待ち、適合性分析 | AGPL-3.0。単純集計で足りる間は不要。ライセンス確認 |
| [Apache DevLake](https://github.com/apache/devlake) | GitHub/CI の開発データ集約 | 常駐・DB 等の運用と PR 前の観測欠落。現時点では導入しない |

第一試行は既存 CLI で必要な数値が取り出せるか（Tokscale、必要なら budi と比較）。CLI だけで判断に足るなら OSM に collector を作らない。可視化、ログ parser、モデル単価表、認証、daemon、評価ランナー、汎用 workflow engine を新設しない。上流の制約で不足した場合は、設定・公式 export・上流への小さな改善提案を自作より先に検討する。

### 3.2 既存 OSM 資産を再利用する

- [Workflow README](../../tools/Workflow/README.md): repositoryId + taskId、start/end/resume、immutable event。task の活動状態の正本。merge/timeout/C 合格を task 完了と推測しない。観測用イベントをこの lifecycle store に追加しない。
- [HANDOFF template](../../.agents/skills/osm-workflow/references/handoff-template.md): Phase、revision、担当、入力版、採否、差戻し、後続移送、判定。未移行作業の情報源。H1/external-current-v1 採用 task は既存 CURRENT/固定仕様を参照する。過去 RESULT の探索で穴埋めしない。
- [Review Evidence](../../.agents/skills/osm-workflow/references/review-evidence.md): head、固定 bundle、機械照合、所見の分離、保存・引渡し。既存の公開可能な metadata のみ利用。観測層から Evidence lifecycle を操作しない。
- Git/PR: commit SHA、base/head、PR の時刻、レビューと対応 commit。履歴整理・squash・HANDOFF 削除のため欠測がある。Git の時刻を作業開始終了、人間時間、全再作業に読み替えない。
- [Harness README](../../tools/Harness/README.md): 実行時間や検証回数は既存ログから取得できる範囲に限定し、収集のために Unity を再起動しない。
- Windows の store root、仮想化された host、別 worktree/host によるログ欠落は既存資料に記録されている。観測のために store を移行/合流/走査しない。権限がない場合は欠測。アプリ実行時の DebugStudio telemetry は用途が異なるため接続しない。

構成案:

```text
provider logs / official exports -> upstream CLI (read-only)
existing Git / PR / HANDOFF / CURRENT / Workflow summaries
                         |
              optional thin, read-only join
                         |
         private, rebuildable normalized observations
                         |
         weekly summary + owner decisions (not a gate)
```

観測用ディレクトリは Git 管理外・owner が指定する専用領域（path の実値は公開しない）。原本は既存の各 source が所有する。派生データは再生成可能とし、新しい永続台帳を正本にしない。初期は手動の on-demand 実行。スケジューラ、サーバー、UI、CI 強制、常駐収集は対象外。

### 3.3 最小スキーマと結合

物理形式は採用ツールで得られる JSON/CSV を優先。変換が必要なら JSONL/CSV に以下を投影する。値は例示で実測ではない。

```json
{"schema":1,"kind":"usage","source":"provider-export","source_version":"example","source_record_id":"opaque-001","observed_at":"2026-11-29T02:30:00Z","task_id":"example","phase":"A2","phase_revision":0,"session_id":"opaque-session","provider":"example","surface":"cli","model":"recorded-model","metric":"input_tokens","unit":"token","value":1200,"basis":"reported","attribution":"explicit"}
{"schema":1,"kind":"usage","source":"provider-export","source_record_id":"opaque-002","task_id":null,"phase":null,"session_id":"opaque-session","provider":"example","metric":"credits","unit":"provider-specific","value":null,"missing_reason":"not-exported","attribution":"unknown"}
{"schema":1,"kind":"event","event_id":"opaque-003","task_id":"example","activity":"rework","from_phase":"C-discovery","to_phase":"B","reason":"implementation-defect","occurred_at":"2026-11-29T02:00:00Z","source":"handoff","basis":"reported"}
{"schema":1,"kind":"outcome","task_id":"example","question_id":"example-Q","result":"not-established","basis":"verified-negative","transferred_to":null}
```

論理単位は slice/question、session/run、event、finding（重大なもののみ）。各 source の元単位を保ち、開始/終了、effort、キャッシュ read/write、実課金、参考 API 相当額、利用枠、計算機時間は取得可能なものだけ追加する。token の累積/差分と subagent の親子関係を確認し、親合計＋子合計や重複 export を二重計上しない。id の再利用・衝突、同一ログの再読、ログ追記、異なる collector で同じ session を読む場合を区別。schema version と取得範囲を保存し、再取込は idempotent にする。

結合の優先順位:
1. source が明示する task/session ID、既存の引継ぎ記録や起動時 metadata。
2. 固定 worktree/branch と対象期間、PR/Phase 境界の一意な対応（推定と記録）。
3. 共有 Planning の batch ID、対象スライス群。
4. 不明・競合は unassigned。複数候補のうち一つに強制帰属させない。

同一 branch の複数 Phase、session 跨ぎ、並行 run、rename/rebase、subagent、Cloud Agent では branch だけで Phase を決めない。時刻のみで一意に決めない。集計のためだけに全 session の起動 wrapper や新しい承認を要求しない。T2 で必要性が示された場合のみ既存入口に任意の task/phase label を付ける案を比較する。

### 3.4 プライバシー、信頼境界、取得不能

T0 ではログの存在と export 仕様、native/WSL/仮想化、課金/利用枠、利用規約、権限、外部転送、ライセンス、削除方法を調査する。未知の install script を直接 pipe 実行しない。バージョンを固定して内容を確認、owner が承認した範囲で実行する。cookie/token、環境変数、prompt/response 本文、個別 file path、内容 hash を新規に採集・転送しない。元ログを読む必要がある OSS の保存/転送挙動を調べ、ローカル限定・必要最小権限にできない場合は採用しない。認証が必要な provider は公式の許可された export/経路を優先する。外部への同期・公開 leaderboard への参加は既定で無効。

ChatGPT Web、Cursor Cloud/CLI 等の利用量が取れない場合、セッション存在/実行数/時刻が確認できる場合のみ記録し、usage は null。サブスクリプションで追加課金が 0 でも credit 消費は 0 ではない。月額を各 session に架空配賦しない。API 参考価格を表示する場合は価格表の版、通貨、cache 条件を付け、請求額から分離する。集計の分母も取得不能なら coverage を不明とする。機微な分析結果の公開は owner の別判断。

## 4. 評価指標と週次の出力

### 4.1 成果と資源を別軸で比較

Verified Outcome は「問いに対して十分な証拠を伴う回答が確定したこと」。成立、証拠付き不成立、部分成立、未回答、打切り、後続移送を区別。問い ID は分割前後で維持し、同じ問いを複数成果として数えない。goal は件数の最大化でない。

| 指標 | 最小の観測 | 誤用・副作用 |
|---|---|---|
| AI 消費 | provider/model/Phase 単位の実測、coverage | 異単位合算、利用枠と請求の混同 |
| 人間の拘束 | 裁定、操作、伝達、復旧、拘束待機の粗い時間帯・介入数 | チャット時刻差や AI 実行時間で代用しない |
| lead time | 問い開始→信頼できる回答、必要なら D 終了を別計測 | PR 作成時点を起点にしない。開始不明は null |
| 手戻り | 再計画、B 適応、再レビュー、再検証、転送復旧の原因と実費 | commit 数、push 後消費を機械的に手戻りとしない |
| 欠陥流出 | 既存契約違反の重大度・影響・発見時点・修正費用 | 未発見欠陥、観測期間、新規要求との違い |
| 発見寄与 | 固有/重複/無効/移送/解消、根拠 | 指摘数を目標にしない。潜在欠陥と実欠陥を混ぜない |
| 判定信頼性 | fixture に対する false GO / false NO-GO、recall、根拠 | 同一の誤 oracle、過剰差戻し |
| 管理費 | 引継ぎ・証拠・文書・計測基盤の費用 | 製品機能の開発費と混同 |
| 横断契約 | 中間版保証、他スライス再計画、移送の滞留 | 共有費用を恣意的に配賦しない |

通常作業、予防、評価、内部失敗、外部失敗、環境障害、研究実験、管理・品質基盤の維持を必要な範囲で分類。Phase と費用分類は別軸。二重計上を防ぎ、分類が不明なら unknown とする。失敗・打切りの消費も含める。人間時間は日次任意入力（粗い帯でも可）とし、集計に使うなら実測/自己申告/推定を区別。

リスク（既存分類）、不確実性、変更範囲、公開契約の影響、検証環境、依存群を開始前に可能な範囲で固定し、同種で比較。恣意的な難易度スコアや総合効率スコアは設けない。モデル版・workflow 版・利用条件が異なる期間は別に扱う。

### 4.2 週次出力の最小形

期間・取得できた provider と対象外、確定した問い/未回答/移送、provider 内の Phase 別利用量と unassigned、総人間拘束（計測できた範囲）、重大な手戻りの原因、計測費用、前週との差と説明できない差を Markdown/CSV で出す。30/90 日または後続完了まで流出を追う。未完了 cohort と完了 cohort を分け、短い週次観測の差を因果効果としない。手戻り率・欠陥流出率は定義と母数・観測期間を明示できる時だけ計算する。

## 5. 品質保証プロセス自体の評価（別スライス）

### 5.1 OSM 固有の fixture を公開資産に乗せる

評価 runner の第一候補は Coder Eval、代替 Harbor/Inspect。PR レビュー採点は ReviewBench の契約・judge・出力形式を検討。最初から専用 ProcessBench framework は作らない。OSM 固有の fixture/判定規則だけを資産化する。評価環境の Windows Unity 移植は対象外。最初は静的計画・レビュー・合成証拠・offline task。

候補:
- #194 必読規則の到達不能と正常移動
- #215 別 repo 予約解除・証拠上書き・大小文字差と空 Base64 正常例
- 古い head の XML、0 件実行、必要 test fullname 欠落、hash/manifest 不整合、証拠の転送不備と実観測の欠落の区別
- #221 共有 member/寿命/取消、中間版制約の明示と正当な移送（未実装のため plan 評価）
- #224 曖昧な判定規則と読み方が一意な正常例（元 fixture を用いる場合は取得・公開の許可を別確認）
- 正常な差分、正当な scope 限定、証拠を再梱包すれば足りる例、不可逆・高コスト観測を不要に再実行させない例

過去の修正前 snapshot と正常な修正後 snapshot、新規の人工欠陥、正常対照を混ぜる。実欠陥と mutant の結果は別集計。正解は当時の契約・再現テスト・owner 裁定で根拠を固定し、モデル judge の意見だけで決めない。未知の妥当な指摘は独立に裁定して採点する。欠陥の種類と severity を事前分類し、複数欠陥と判断保留を扱う。

### 5.2 比較の独立性・合否

評価対象に正解、修正後 diff、過去のコメント、C/C' 結論、評価 rubric の具体的な答えを渡さない。評価環境には必要な契約・対象 snapshot のみ、.git/remote/PR link/余計な履歴を除き、外部検索と connector を制限する。秘密・実際の内部証拠は渡さない。既知の公開例は学習データ混入の可能性があるため、新規非公開 holdout を別に設ける。評価の開発用セットと holdout は分離し、変更前に合否を固定する。公開済み benchmark の答えをプロンプトに含めない。

同一入力、モデル版、effort、ツールアクセス、予算を揃えて比較し、必要な反復を行う。比較方式そのものの差は記録する。結果は欠陥単位の recall/precision、case 単位の false GO/false NO-GO、未判定、重大度別の失敗、根拠、消費で評価。C と C' の通常運用では対象 head が異なることがあるため、独立性は同一 snapshot の独立 run で比較する。各モデルの固有発見、補完、全モデル共通の見逃しを記録。モデル系列が違うことだけを能力の証明にしない。

### 5.3 実験候補と変更条件

| 実験 | 対照/比較 | 成功の条件 |
|---|---|---|
| A の厚さ | 現行 / risk 別レビュー構成 | 同等の目的・契約・検証可能性で後工程も含めた費用を削減 |
| 判定 C | 手動照合 / 機械照合 + 意味判断 | oracle と AC の対応、欠陥/正常例の正しい判定、負担減 |
| C' | 現行 / 機械結果を共有して意味監査に集中 / risk 別監査 | 重大見逃しなし、誤差戻しを増やさず、blind を維持 |
| 横断計画 | 個別 / 詳細一括 / Contract-first | 依存群全体の費用、横断矛盾、計画陳腐化、中間版の保証で比較 |
| 規則変更 | 旧 skill / 新 skill | 必読経路、停止・例外・検証・復旧の退行なし |

現行方式の出力を本番正本にし、候補方式は shadow。変更を一つずつ試す。重大 fixture に新規見逃し・false GO、blind 破り、無断条件緩和、欠測隠蔽、重大流出が出た場合は停止・撤回。比較に必要な証拠が不足なら未決。少数 fixture の無失敗は非劣性の証明ではない（独立・代表試行という仮定で 30 回失敗 0 でも片側 95% 上限は約 9.5%）。暫定 15～20% の資源削減は検討の目安でノルマではない。品質基準と非劣性 margin、必要試行数、期間、予算は個別 A3 の前に owner と決める。重大リスクのある工程を小規模実験だけで削除しない。

## 6. 実装計画（各行は未承認。着手時に A1/A2/A3 を行う）

| ID | 問い / 作業 | 開始条件と出口 |
|---|---|---|
| T0 | 既存 telemetry OSS が Windows の実ログを扱えるか | owner の読取・調査予算承認。README/license/版/入出力・ログ availability、2候補までの安全な比較。何も採用しない結論も可 |
| T1 | 既存 export のみで必要な利用量を観測できるか | T0 の候補選定。実ログの匿名化 metadata と synthetic fixture で単位・粒度・重複・欠測を確認。手作業 CLI 集計で足りれば終了 |
| T2 | task/Phase の対応付けだけを薄く追加する価値があるか | T1 の不足が具体化。既存記録から join、unassigned/shared、週次 Markdown/CSV。必要な場合のみ小さな独立 script を作る |
| T3 | 現行プロセスの資源分布・手戻りを観測できるか | T1 または T2 で baseline。2～4 週間/5～10 スライス目安、終了条件と予算を先に決める。品質変更なし |
| E0 | 外部評価 runner が OSM の静的 fixture を扱えるか | T0 と独立に可。1 異常 + 1 正常の再現、隔離・採点・費用。既存ツールが合わなければ手動比較を許容 |
| E1 | 評価用 dataset が現行プロセスの退行を検出できるか | E0 で成立した経路。12～20 件程度を上限目安、開発用/holdout、重大例と正常例、再現性・誤採点を確認 |
| X1 | 一つの改善案が現行と比較して有益か | T3 と E1 の必要証拠、owner が対象を裁定。shadow → 規則変更の是非。変更しない結果も成果 |
| X2 | Contract-first 横断 Planning の利益を確認できるか | 契約依存のある対象群、現行方式との比較。既存 S4 や Streaming の順序を勝手に変更しない |

依存は T0→T1→（必要時 T2）→T3、E0→E1、T3/E1→X1。X2 は依存群と比較予算が確定した時だけ。T1 で既存 CLI のみで目的を満たした場合 T2 を作らない。T3 の計測が負担に見合わなければ終了し E0/E1 のみを別判断する。全 program を完成させること自体を目的としない。

### 6.1 T0/T1 の具体的な実証手順

1. owner とローカル担当が Claude Code/Codex CLI/Cursor CLI/Cloud Agent/ChatGPT Web のログ取得可否・権限・利用条件を一覧化（ログ本文を公開しない）。OSM の Cursor CLI は Grok 系限定という AGENTS.md の常時契約を維持。
2. バージョン固定した既存ツールの read-only export を、可能なら合成ログを置いた隔離領域で実行。既存設定や自動起動への変更をしない。公式の入出力を確認するまで具体コマンドを固定しない。
3. 実セッションの owner 承認済みサンプルを 2 provider で比較（取得不能なら理由と代替を明示）。期待値は元 export/既知の synthetic fixture から独立に導出。累積、cache、子 run、同じ session の再取込、単位、同一時刻の別 session、欠測を照合。UI に出た参考金額を請求額の正解としない。
4. 観測できた期間・session・単位・欠測、導入/復旧費用と制約を owner に提示。直接利用 / thin adapter / 不採用を裁定。必要なら代替を 1 つ試し、目的を満たせない場合は止める。

### 6.2 T2 の責務・実装境界（必要時の候補）

採用される場合だけ、独立の観測用 script/README/tests を既存の PowerShell 運用に合う置き場で検討する（例: tools/ProcessObservation、未確定）。一つの入口で upstream export を読み、正規化、join、集計を副作用のない関数に分ける。依存方向は observation → upstream 出力/既存の公開 metadata の read-only。Workflow/Artifacts/Harness/DebugStudio/Unity から observation へ依存を作らない。既存の provider parser、価格表、task state machine のコピーは置かない。配置・既存コード行数・増分・公開面・検証範囲は T2 の A1 で調査して確定する。

最低 fixture: 重複取込、累積値、並行 session、同一 branch 複数 Phase、期間境界とタイムゾーン、task 再開、共有 batch、異種単位、欠測、未知 schema、破損 export、仮想化/権限による読取失敗、秘密の非出力、原本不変。golden の独立期待値と集計を照合。生成物は再作成可能、失敗時は non-GO な観測結果を返すだけで既存開発を止めない。T2 の A3 で実機検証の要否と最終 EditMode 回帰の適用/除外根拠を決める。program が自動的な免除を与えるものではない。

### 6.3 コスト上限と撤去

提案する初期予算: owner の追加記録 1～2 分/日以内、週次確認 10～15 分程度、初回 OSS 比較 2 候補まで、観測と評価実験の AI 予算は別枠で owner が事前に上限を決める。新しい daemon/DB/クラウド/認証サービス/CI gate は別の提案・承認を必要とする。観測機構の開発・維持・更新の費用も観測する。負担が超過、欠測が多く意思決定に使えない、データ移送に無理がある、または既存 CLI だけで十分なら、縮小/撤去を選択する。停止後は派生データの保持/削除を owner が選び、既存 Evidence を勝手に削除しない。

## 7. 採否の判断と現時点で変えないもの

品質を満たした上で、AI 消費（サービス別）、人間拘束、lead time、計算機時間の複数軸で比較する。ひとつのスコアに変換しない。改善案が一軸で良く他軸で悪いなら、owner が trade-off を裁定する。未計測を成功にしない。指摘ゼロ、PR 数、コード行数、完了スライス数を目標にしない。

今回変えないもの: A3 の凍結、Phase の責任分離、構造レビュー先行、発見 C/判定 C の分離、固定 head と証拠の対応、C' の blind 性、実機固有の保証、Evidence の保存/引渡し、harvest、人間の重要な裁定、既存の model/Unity/Artifacts 運用制約。#224 の採否も別 PR の責務。

owner の裁定項目（推奨案）:
- O-0: program の目的・範囲を承認するか（推奨: 観測のみの試験を先行、現行規則は維持）。
- O-1: T0/T1 の読み取り範囲、利用量/機密の取り扱い、追加 AI/人間予算（推奨: ローカル・読取専用、公式 export、外部同期なし）。
- O-2: 計測層の置き場所（推奨: 最初は OSM の外、T2 は必要性が成立した場合のみ）。
- O-3: E0/E1 を並行試行するか、予算と未公開 holdout の所有者（推奨: 独立の小規模スパイク、通常開発と競合させない）。
- O-4: T3 の終了期間と次の改善対象（推奨: まず baseline、X1/X2 は別裁定）。
- O-5: expiry/harvest/既存 program との順序（推奨: 既存の製品開発を止めない）。

## 8. 外部の評価思想・参考情報

以下は設計の根拠となる一次情報・研究への参照。今回の PR では外部 OSS の README/metadata の再確認を優先した。論文の全データ再分析や 2026-11-29 時点の網羅的な文献レビューをしていない。企業自己報告・短期 benchmark・プレプリントから OSM の改善効果を外挿しない。

- [ASQ Cost of Quality](https://asq.org/quality-resources/cost-of-quality): 予防、評価、内部/外部失敗の費用分類。
- [DORA metrics](https://dora.dev/guides/dora-metrics/)、[SPACE](https://www.microsoft.com/en-us/research/publication/the-space-of-developer-productivity-theres-more-to-it-than-you-think/): 配送安定性と多次元生産性。OSM のマージ数を deployment と同一視しない。
- [METR 2025 randomized OSS productivity study](https://arxiv.org/abs/2507.09089): 体感と実測の乖離、対象・時期に依存する。
- [OpenAI Harness Engineering](https://openai.com/index/harness-engineering/)、[Anthropic long-running agent harness](https://www.anthropic.com/research/effective-harnesses-for-long-running-agents): コンテキスト、引継ぎ、開発環境自体への投資。
- [Anthropic parallel C compiler](https://www.anthropic.com/research/building-c-compiler): Agent の並行化と独立 oracle。正解実装が存在する compiler と未知の設計課題は異なる。
- [Agentless](https://arxiv.org/abs/2407.01489): 単純な制約付き構成との比較の重要性。
- [NASA IV&V](https://www.nasa.gov/ivv-overview/): 独立性はモデル系列だけではない。
- [Are Mutants a Valid Substitute for Real Faults in Software Testing?](https://homes.cs.washington.edu/~mernst/pubs/mutation-effectiveness-fse2014-abstract.html): 人工欠陥と実欠陥の関係、両者を用いる理由。
- [SWE-RPG-Bench](https://github.com/Xin-Zhou-smu/SWE-RPG-Bench)、[SWE-Skills-Bench](https://github.com/GeniusHTX/SWE-Skills-Bench)、[Agent-Rigor/RigorBench](https://github.com/MeherBhaskar/agent-rigor): 計画・Skill・開発規律の評価候補。具体的な再利用性は E0 で必要なものに限り確認する。

## 9. この提案の終了基準

観測と評価の最小経路が成立し、次に改善する価値のある問い、または投資をやめる合理的な理由を owner が判断できれば program は目的を達する。プロセスの完全自動化・全 provider 対応・全 Phase の数値化・大規模評価基盤の完成は終了条件に含めない。

**OSM が作るべきものは、すべての Agent を監視する基盤ではない。既存の資産を利用して、OSM の開発がなぜ成功し、なぜ失敗し、次に何を変えるべきかを検証できる状態である。**
