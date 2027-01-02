# ドキュメント方針

> **この文書がドキュメント方針の正本である。** 人間とエージェントに共通する公開文書の規則を置く。
> エージェントの常時契約は `AGENTS.md`、作業別の手順は `.agents/skills/` が正本で、どちらも tracked である。
> 特定の AI ツール用設定を正本にしない。

**公開面の仕様と案内は現況を説明する。** 進行中の作業は作業台に置き、再利用する価値のある OSM の過去の調査は [研究記録](research/README.md) に置く。

第三者リポジトリの分析と外部フレームワークの詳しい比較は、手元の `docs/reference/` に置く。計画書・発表資料の手元の置き場も下の表に示す。

`docs/handoff/` には、進行中のスライスの作業指示と、複数スライスに跨る計画を置いてよい（実装を別セッション / 別ツールへ渡すため git worktree に持っていく必要がある）。**1 本に限らない。** 複数スライスに跨る計画を置くなら、harvest 先と期限を本文に書くこと。完了したスライスはマージ時に、後段のPhase D手順（保存・引渡し確認 → harvest → 削除・後始末）に従う。進行中 program / 未承認候補は、計画文書のマージ後も owner・期限・harvest 先付きで保持し、解決・置換時にも同じPhase D手順を適用する。

H1適用をA3で明示したArtifacts/Harness作業では、Git外のCURRENTと固定仕様を正本にする。入口は `pwsh tools/harness.ps1 current -Task <id>`。Gitへの新しいPhase RESULT・REVISION・raw実行結果の追加はそのtaskの `pwsh tools/contract-audit.ps1 -HarnessTask <id>` が拒否する。未移行のprogram/Unity作業は従来のtracked HANDOFFを続け、通常のauditは新検査を `not-applicable` と表示する。適用taskの合格根拠に通常auditを流用しない。H1のCURRENT・runは同一Windowsユーザー/マシン内のstore root（UserProfile Known Folder直下のOneStarMaker）に置き、別マシン配布はまだ保証しない。
完了済みH2c（`h2c-unity-gate` / `h2c-unity-gate-r2`）も同じGit外CURRENT方式で固定記録を持っていたが、そのCURRENTは2026-10-20に削除した（下の現況）。B限定Unity実行の許可範囲は [Harness README](../tools/Harness/README.md#h2c-unity-pilot) を正とし、H2cの検証の要約はPR #93を正とする。他taskはA3で移行を明示するまで従来方式を続ける。

**現況（2026-10-20）:** `h2c-unity-gate` / `h2c-unity-gate-r2` と `h1-transport-identity`・`artifact-evidence-lifecycle` のCURRENTは、仮想化されたhost（Codex）が書いたLocalCache側のcopyにだけあり、そのcopyは合流せずに削除した。`harness.ps1 current -Task <id>` はこの4 taskでは「CURRENTが見つかりません」で止まる。検証の要約はPR（H1 #82、H2c #93、スライスA #109）を正とする。

**Evidenceの保存・引渡しはH1/CURRENTへの移行とは別である。** tracked HANDOFFを使うtaskも、対応済み環境では既存Artifact Storageを使い、[レビュー証拠の保存・配布規約](../.agents/skills/osm-workflow/references/review-evidence.md#保存先とリモートへの配布) に従う。ローカルの原source保持だけを引渡し完了とせず、公開文書への内部台帳・機微なpathの転記やpayloadのGit配布を既定にしない。別host/Cloudへの配布は成立した範囲だけを確認済みとする。

## 3つの層

以下は現況・作業・手元の文書の置き場である。過去の OSM の調査は [研究記録の規則](#研究記録) を参照する。

| 層 | 場所 | git | 寿命 |
|---|---|---|---|
| **公開面** | `README.md` / `unity/Assets/ARCHITECTURE.md` / `unity/Assets/Docs/Architecture/` / `docs/` 直下 / **`docs/updater/`**（UpdateSystem 正本仕様 + 視覚メモ） / **`docs/streaming/`**（Streaming 現状仕様 + 対照。到着契約は Architecture §34） / **`docs/unity-content/`**（Unity の Content Directory の build の出力と登録について実測で確かめた事実。版と範囲を明記） / `protocol/` / `tools/**/README.md` | tracked | 永続。**今この瞬間に真であること** |
| **作業台** | `docs/handoff/` | tracked | 進行中のスライス。複数スライスに跨る計画も置いてよい（harvest 先と期限を本文に書く）。完了スライスはマージ時にPhase D手順（保存・引渡し確認 → harvest → 削除・後始末）で閉じる。進行中 program / 候補は解決・置換時に同手順を適用する |
| **手元** | `docs/planning/` `docs/reference/` `docs/slides/` `docs/debugstudio/` `docs/agents/` | ignored | 無期限。公開面から参照しない。`docs/agents/` は実行環境に固有の運用メモと取得案内だけを持ち、Phase契約の正本にしない。モデル・製品の担当割当は固定しない |

## 公開面のルール

1. **今この瞬間に真であること。** 古くなったら直すか消す。同じ主張の新旧を併存させない。役割が違う二枚（現状仕様と到着契約）は UpdateSystem / Streaming のとおり公開面に置いてよい。到着契約は「未実装の設計方向」と明示する
2. **ファイル名に日付を入れない。** 日付が要るなら、それは現況ではなく記録である
3. **「これは読むな」と書きたくなったら、その文書は消す。** 消しても git 履歴に残る
4. **手元の層へリンクしない。** clone した人には存在しないため

3 が実際に必要だった。かつては「正本表」（同じ主題に複数の文書があり、どちらを読むべきかの対応表）を維持していたが、**表の各行は「消すべきだったのに消していない文書」の一覧**でしかなかった。古いほうを消せば表そのものが要らなくなる。

## 研究記録

[`docs/research/`](research/README.md) は、公開できる OSM の評価、調査、試作、設計判断を Git で残す履歴の置き場である。正本の仕様は Architecture と各領域の現状仕様で確認する。進行中の指示と受け入れ条件は作業台で管理し、実装に進む時は通常の開発工程で範囲を決める。

研究時点と対象 commit を明記し、観測・反例・限界と、その後の評価・採否を区別して記録する。長期に使う要点を残し、元の PR・固定版・レビュー・後続の PR や Issue を指す。作業台の原文には commit SHA を固定したファイルリンクを使う。外部事例は OSM の判断に必要な要点と出典を記載する。生証拠の引渡しは上の Evidence 規約に従い、公開できる再現条件と結果の要点を記録に残す。

関連する契約変更や再利用の際に後続を照合し、訂正・置換の経緯が分かるように追記する。記録を増やす時は [研究索引](research/README.md) を入口にする。

## 作業台（`docs/handoff/`）

1スライス = 1ブランチ = 1 HANDOFF が原則。実装を別のエージェントやセッションへ渡すための自己完結した指示書で、**git worktree に持っていく必要があるため tracked にしてある**。

複数スライス計画（構図の正本、空間プロトコルの Plan など）も作業台に置いてよい。ただし harvest 先と期限を本文に書くこと。作業指示だけに限らない。
§7 / §8 を持たない長期計画は検査3 の網に掛からない。harvest 期限を本文に書くこと。

**program は次の表の5件。** Artifact Storage は完了（保留list付き）で、他の4件は進行中。表に載せていない program（`CONTENT_CACHE_STRATEGY.md`、`STREAMING_S9_PROGRAM.md` と付属の `STREAMING_POLICY_BENCHMARK.md`、`VERIFICATION_LAYERS_PROGRAM.md`、`VERIFICATION_REUSE_PROGRAM.md`、`SCENE_SYSTEM_PROGRAM.md`、`UI_SYSTEM_SPIKE_PROGRAM.md`、`UI_SYSTEM_PROGRAM.md`、`ASSET_BUILDSYSTEM_INDEPENDENCE.md`、`SHARED_BUILD_SUPPLY_AND_PLAY_SCOPE.md`、`OSM_CONTRACT_FIX_PROGRAM.md`、`OSM_FOLDER_LAYOUT_PROGRAM.md`）の状態は、表の下の各段落が持つ。

表外の program には `OSM_REFACTOR_PROGRAM.md` も含む。状態は表の下の「OSM のリファクタ」に記す。

| ファイル | 役割 | 実装キューか |
|---|---|---|
| `HLOD_PROGRAM.md` | 観測した問題→最小代替比較→条件付き aggregate pilot の必要性判断 | いいえ。PR #91 は文書修正 A3 のみ。Gate 0 / 1 で pilot なしの終了も可能。`HLOD_RESIDENT_PILOT.md` は未承認候補で、必要性が残った場合だけ新 A1 / A2 / A3 を行う。owner は root、期限は 2027-01-31 または置換 revision（改訂は S-9 再設計の D-9 の裁定の後） |
| `SEASON_WORLD_DESIGN.md` | 世界構図・実証・スライス順序 | 着手時 HANDOFF を切るまでの正本。スライス表の順で切る。S-9 はこの列と独立に完了し、SampleGame の性能予算判定は W-8 が持つ。W-5 / W-6 は Content Directory / DIST。S-6 / S-7 実装スライスは廃止済み |
| `BUILD_SYSTEM_ARTIFACT_STORAGE_PROGRAM.md` | 開発用Artifact Storageの単一保存契約と、完了後の保留list | いいえ。**完了（保留list付き）**。ownerが2026-10-17に開発の完了を決めた。完了の範囲は同一Windowsユーザー・非仮想化processで検証した基本操作と運用契約（Evidence・Build・Contentの保存と取得、30日清掃と件数清掃、削除の確定、秘密の非露出）で、経緯はPR #109〜#131。残りは再開条件付きの保留listで、条件を満たした時にownerが再開を判断する。2026-10-18 に保留項目 1 件（store root の LocalAppData 外への移設）を再開し、PR #139・#140 で 2026-10-19 に完了した（store root は UserProfile 直下の `OneStarMaker`。program §4 F）。2026-10-19 に保留項目「LocalCache側copyの扱い」を再開し、2026-10-20 にcopyを合流せずに削除した（スライスAのCURRENTも一緒に削除。検証の要約はPR #109）。現在の機能と方針は[Artifacts README](../tools/Artifacts/README.md) |
| `PLAY_CONTENT_RESOLUTION_PROGRAM.md` | 要求時の Content 解決と Editor Play の入口（汎用の要求・候補・所有の契約、任意の resolver、Editor で開いている Scene の Play 前 snapshot tier、Local → LAN の供給元、Play ボタンを入口にした Editor Play）の A0 planning packet とスライス列 S0-a/b/c〜S5 | いいえ。A0 revision 3.2（2026-11-08、外部レビュー R1・R2・R3 と owner 側提案 Rev3 / Rev4 と owner 回答を反映。R3 の採否は program §11。S0 の A1 着手可）。各スライスは着手時に `slice` の HANDOFF を切る。owner は root、期限は 2027-02-28 または各スライスへの取り込み、harvest 先は §18 §4・§35・§04 §4.6〜4.8・§13・§20 §1/§6・README「試す」。§8 の S5 の行は 2026-12-12 に `EDITOR_WORKFLOW_PROGRAM.md` への pointer にした |
| `EDITOR_WORKFLOW_PROGRAM.md` | S5: Play の入口を OSM の製品にする（record が確かめた事だけを言う、host の継ぎ目、状態の読み口・表示・明示の操作、Framework への移設と公開面、pin を書く道具と hook の例）。スライス列 S5-a〜S5-e | いいえ。owner が 2026-12-12 に採用（revision 4.1、PR #266。§7 の D-1〜D-3 を推奨どおりに決めた）。`PLAY_CONTENT_RESOLUTION_PROGRAM.md` §8 の S5 の行を置き換える。各スライスは着手時に `slice` の HANDOFF を切る。owner は root、期限は 2027-02-28 または各スライスへの取り込み、harvest 先は §35・§04 §4.6〜4.8・§13・§18・`unity/Assets/README.md`・README「試す」 |

**OSM のフォルダ整理**　[配置と移動順の計画](handoff/OSM_FOLDER_LAYOUT_PROGRAM.md) の全体計画（PR #406）。版と凍結の状態は本文 §0。最初の F1〜F3（描画環境、Update の共有定数、DebugSocket の生成物）は [PR #418](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/418) で完了し、HANDOFF は harvest の後に削除した。配置の規則は Architecture 27 章 §2.1。BuildSystem の C1 に割り当てた起動構成の 5 file は [PR #433](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/433) で移した。F4 以降は未着手。owner・期限・harvest 先は本文 §0。

**未承認の単一スライス候補:** `UI_ACCESSIBILITY_BUTTON_PILOT.md` は Button の Windows Narrator 最初の実証に向けた A1 改稿（A2・PR コメントを照合）。実装キューではなく、検証経路と人間の A3 合意が未成立。保留中で、実装は未着手（2026-12-12）。owner は root、期限は 2027-02-28 または置換 revision、harvest 先は Architecture §6。上の表の program とは別に保持する。

**S4-5a（PR #305）。** 遊べる Windows Player で明示した単位 revision を起動し、Player 自身が要求時に取得・検証・登録する経路を実装した。別途 publish した revision の明示起動は owner が承認した開発・検証に限る。起動の契約は [04 章 §4.7](../unity/Assets/Docs/Architecture/04-app-startup.md#47-設定の読み込みappconfig)、ローカルの観測と取得条件は [実測の事実](unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md#遊べる-windows-player-で単位に分けた-revision-を起動取得する600069f1)、後続は [親 program §8](handoff/PLAY_CONTENT_RESOLUTION_PROGRAM.md#8-スライス列) の S4-5 と「S4-5a から移送した入力」にある。owner が承認したローカル相当の判定と独立証拠監査を行い、同じ実装 SHA で全回帰ゲートを通過した。

**S4-5b（PR #343）。** 単位起動の遊べる Windows Player は、初回 Scene 後に先読みを始める。SampleGame は遷移前に登録を待ち、失敗時は Title から再試行できる。[起動の契約](../unity/Assets/Docs/Architecture/04-app-startup.md#47-設定の読み込みappconfig)、[登録待ちと先読みの契約](../unity/Assets/Docs/Architecture/13-resource-system.md)、[Windows Player の実測](unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md#遊べる-windows-player-の先読みと入場待ち600069f1) に記録した。後続は [親 program §8](handoff/PLAY_CONTENT_RESOLUTION_PROGRAM.md#8-スライス列) の「S4-5b から移送した入力」にある。

**Update の活性化の gate（完了）:** 解放の失敗の後に、どの Scene の新しい Update Element も動き始めなくなる不具合を直す単一スライスは PR #311 で実装し、HANDOFF `UPDATE_ACTIVATION_GATE.md` は harvest の後に削除した。gate は通知を積み上げた写しを捨て、判定のたびに `SceneDirector` の internal の読み口 `HasSceneInTransition` を読む。結論は `docs/updater/UPDATER_CURRENT_SPEC.md` の `UpdateSystemHost` の節、`SCENE_SYSTEM_PROGRAM.md` 側の記録は SS-4 の「SS-4 から残る入力」の 2。

**OSM のリファクタ**　[責務分離の優先順と検証案](handoff/OSM_REFACTOR_PROGRAM.md) は revision 3 を全体計画として凍結済み（PR #407）。Content の公開判定の共通化（R1）は [PR #421](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/421) で完了し、HANDOFF は harvest の後に削除した。Scene 定義の読み取りの分離（R2）も [PR #424](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/424) で完了し、HANDOFF は harvest の後に削除した。読み込んだ Scene の登録と表現の記録（R3）も [PR #427](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/427) で完了し、HANDOFF は harvest の後に削除した。取消後の回収の共通化（R4）も [PR #429](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/429) で完了し、HANDOFF は harvest の後に削除した。残りは条件を待つ候補で、着手は個別に判断する（同書 §5）。owner・期限・harvest 先は本文 §0。

**検証の再利用と実行制御**　[検証の再利用プログラム](handoff/VERIFICATION_REUSE_PROGRAM.md) は第 3 版を A3 で凍結済み。最初のスライス VR-0（判定 C が最初の実行を頼む前の規則）は [PR #373](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/373) で完了し、HANDOFF は harvest の後に削除した。規則は `flow.md`・`review-evidence.md`・`handoff-template.md`・`phase-c.md` に在り、後続へ送る物はプログラム §9.4 に在る。導入後に A3 で凍結する計画から適用し、進行中のスライスには遡らない。判定 C の初回に条件を満たす CI と重なる検査を省き、追加実行の必要性を費用の申請前に確認する方針。レビュー修正後の照合は効果を見て判断する。SceneKernel の広い探索の専用実装は保留。owner、期限、harvest 先は本文 §0。条件付きの VR-L（Unity の試行の開始・実起動・終端の記録）は [PR #374](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/374) で完了し、HANDOFF は harvest の後に削除した。置き場と読み方は `tools/Harness/README.md`、後続へ送る物はプログラム §9.5 に在る。ほかは未着手で、次に進むかは、判定 C に達する次の 3 スライスの集計（プログラム §9.1）で決める。

**検証の層:** `VERIFICATION_LAYERS_PROGRAM.md` は、受け入れ条件の証明の場所（.NET・対象の環境・Unity）を assembly の境界で決める検証の構造の A0 planning packet である。実装キューではない。状態・owner・期限・harvest 先は本文 §0 を正とする。

**Scene System の再設計:** `SCENE_SYSTEM_PROGRAM.md` は、Scene System（通常の Scene 操作と Streaming）の利用者の契約を先に決め、SceneDirector の責務をその契約に沿って分ける program の A0 planning packet である（スライス列 SS-0〜SS-5 と SS-R1）。実装キューではない。owner が 2026-12-14 に program として採用した（PR #289。O-1 は採用、O-2 は強い寿命の保証という方向を採用し、詳細な契約は各スライスの A3 で凍結する、O-3 の着手の時期は別途判断）。採用は着手の指示ではない。2 巡目の計画レビューの指摘は、本文 §9 に SS-0〜SS-4 の設計入力・受け入れ条件として記録した。状態・owner・期限・harvest 先は本文 §0 を正とする。 SS-1〜SS-4・SS-4a は完了。旧い入口（`AddScene` ほか）の削除も完了した（PR #357）。製品の契約は Architecture §05 と §21 にある。Scene の寿命の判断は、中核 `SceneKernel` の 1 か所に移した（K2c、PR #367。HANDOFF `SCENE_KERNEL_K2C_WIRING.md` は harvest の後に削除した）。解放に失敗した Scene のやり直しも入れた（K3、PR #382。HANDOFF `SCENE_KERNEL_K3_RELEASE_RETRY.md` は harvest の後に削除した）。中核の検査は [tools/SceneKernelOfflineTests](../tools/SceneKernelOfflineTests/README.md)、結果・残る入力・この後に owner が決める物は [program §9](handoff/SCENE_SYSTEM_PROGRAM.md#k2c-の結果と残る判断)（K3 は[その次の節](handoff/SCENE_SYSTEM_PROGRAM.md#k3-の結果と残る判断)）にある。

**契約の横断監査への修正:** `OSM_CONTRACT_FIX_PROGRAM.md` は、[契約の横断監査](research/contract-audit.md) の 19 件について、直す順序・担当する型・合格条件を決める program の A0 である。実装キューではない。owner が 2026-12-31 に program として採用した（PR #412）。採用は着手の指示ではなく、各スライスは着手時に個別の計画を作る。状態・owner・期限・harvest 先は本文 §0 を正とする。

**UI System の実証スパイク（計画の組。計画 1〜3 は完了）:** `UI_SYSTEM_SPIKE_PROGRAM.md` は、SampleGame の InGameMenu を題材に、現行の UI System（構造・寿命・Navigation・動的な要素・Behaviour・入力・制作の手数）を実装で確かめるスパイクの地図である。program の採用の判断は置かず、判断の単位で分けた 4 つの計画を、owner の着手の指示で 1 つずつ始める。計画は `UI_SYSTEM_SPIKE_1_ENTRY.md`（入口）、`UI_SYSTEM_SPIKE_2_NAVIGATION.md`（階層）、`UI_SYSTEM_SPIKE_3_ITEMS.md`（一覧）、`UI_SYSTEM_SPIKE_4_REVIEW.md`（結合と総合評価）で、計画 1〜3 は完了し、計画 4 も終えた（残る code は `develop` に入れる前）。11 の問いの答えと今後直す順の案は `UI_SYSTEM_SPIKE_5_CONCLUSION.md` に在る。調査の事実は `UI_SYSTEM_SPIKE_INVENTORY.md` に在る。実装キューではない。計画が終わるごとに、残す SampleGame の code だけを `develop` に入れ、Framework の試作は入れない。状態・owner・期限・harvest 先は各文書の §0 を正とする。

**UI System の目標と計画（owner が 2027-01-02 に方針を採用）:** `UI_SYSTEM_PROGRAM.md` は、上の実証スパイクの結果から、UI System の最優先の保証（前面のモーダルが生きている間、背面には、どの入力の道具でも操作が届かない。閉じたら、操作と focus は Framework が戻す）と、採った 3 つの契約（部品の寿命、時計の宣言、遷移の合成と反転）、保証の仕組みを決める試作の問いと判定の表、スライスの候補と順を書いた program の A0 である（PR #428）。実装キューではない。スパイクの最終の記録 §4 の直す順を引き継ぐ。採用は着手の指示ではなく、各スライスは着手時に個別の計画を作る。時計を誰が作るかと、メニューの間に世界の何を止めるかは未決である。状態・owner・期限・harvest 先は本文 §0 を正とする。

**Content の disk cache の戦略:** `CONTENT_CACHE_STRATEGY.md` は content の disk cache の戦略（保持・片付けと修理・先読みの保証・検証の費用）の A0 planning packet で、`PLAY_CONTENT_RESOLUTION_PROGRAM.md` §8 の S4-3c-2 の行を 3 行に置き換える案である。実装キューではない。計画（A0 revision 2、外部の計画レビュー 1 巡目を反映）は `program` として owner が 2026-12-09 に採用し（PR #254。文書 §10 の D-1〜D-3 を推奨どおり採用）、S4-3c-2 の着手を指示した。S4-3c-2 は 2026-12-09、S4-3c-3 と S4-3c-4 は 2026-12-10、S4-3c-5 は 2026-12-11 に完了し、§6.1 の 4 行は全て済んだ（下の段落。文書の終了の作業は文書の §0 の引継ぎ票）。Architecture 13 章の契約は、各スライスの実装と一緒に変える。owner は root、期限は 2027-01-31 または各スライスの HANDOFF への取り込み、harvest 先は Architecture §13・§35 と `docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`。上記 program とは別に保持する。

**BuildSystem 独立化（X6a・B・C1・C2-1 は完了、C2-2 は計画の改訂中、C3〜E は未凍結）**　[既存プロジェクトで共有ビルドに手元の変更を重ねる](handoff/BUILDSYSTEM_STANDALONE_ENTRY.md)。最初の X6a（root の一覧から依存の逆引きまで）は [PR #402](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/402) で完了し、契約は [18 章「利用者が指定した root からの materialization」](../unity/Assets/Docs/Architecture/18-asset-description.md#利用者が指定した-root-からの-materialization現況) にある。文書は残る C2-2〜E の計画と E の比較案を持つ。B-1（出力先の保護）は [PR #422](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/422) で完了し、契約は [18 章「利用者が選ぶ出力先」](../unity/Assets/Docs/Architecture/18-asset-description.md#利用者が選ぶ出力先現況) にある。B-2（共有版と手元の食い違いの検査）は [PR #432](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/432) で完了し、契約は [18 章「検査つきの計画」](../unity/Assets/Docs/Architecture/18-asset-description.md#検査つきの計画現況) にある。C1（起動を 1 か所に集める）は [PR #433](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/433) で完了し、契約は [04 章 §4.2](../unity/Assets/Docs/Architecture/04-app-startup.md#42-クラス構造)・§4.3・§4.7、置き場所の規則は [27 章 §2.2](../unity/Assets/Docs/Architecture/27-folder-structure.md#22-依存の向き参照してよい方向--下向き) にある。C2-1（登録とロードの中核を AssetManagement から切り離す）は [PR #438](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/438) で完了し、置き場所の規則は 27 章 §2.2、解放と停止の契約は [13 章](../unity/Assets/Docs/Architecture/13-resource-system.md) にある。次の [C2-2（単独の公開入口と実際のロード）](handoff/BUILDSYSTEM_STANDALONE_C2_2.md) は、読み込みの途中の停止で Editor が落ちる実測を受けて、計画を改訂している（未凍結）。実 Play と停止後の再実行を別プロジェクトで確認するまでは単独利用を保証しない。[全体計画](handoff/ASSET_BUILDSYSTEM_INDEPENDENCE.md) の ASSET_CYCLE（#165）・BOOTSTRAP（#166）は完了。owner は root、期限は 2027-02-28 または置換 revision。harvest 先は各 §0。

**共有ビルドの供給範囲と Play の利用範囲の分離（SU-1 は完了、SU-2・SU-3 は未着手）:** 広い範囲の共有ビルドを base に、開発者が選んだ狭い範囲へ手元の編集を重ねて Play する経路（SU-1）は [PR #403](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/403) で完了した。契約は [35 章「共有ビルドの供給と利用目的」](../unity/Assets/Docs/Architecture/35-declared-play-path.md#共有ビルドの供給と利用目的) と 18 章「上書きの build と逆引き」にある。`SHARED_BUILD_SUPPLY_AND_PLAY_SCOPE.md` は、残る SU-2（範囲外の古い内容を読む時の警告）と SU-3（単位の取得の節約）の設計の入力と owner の裁定、BuildSystem の独立化への影響を持つ `program` で、SU-2・SU-3 は凍結しておらず、着手の指示を待つ。実装キューではない。owner は root、期限は 2027-02-28 または置換 revision、harvest 先は Architecture 35・18・13。

**Streaming の S-9（計測と観測、完了）:** 2026-12-28 に S-9-7 の判断で完了。基準値と観測の範囲は [Streaming 現状仕様 §6](streaming/STREAMING_CURRENT_SPEC.md#6-テストと計測)、構造と撤退の判定は [Architecture §21 §9〜§11](../unity/Assets/Docs/Architecture/21-scene-streaming.md#9-テレメトリと受け入れ条件)。SampleGame の性能予算は W-8、ロード中のセル撤去は PR #367 が EditMode の統合テストで確認した（Player の実経路では未確認）。[S-9 program](handoff/STREAMING_S9_PROGRAM.md) と付属の測定器の定義は、証拠と取得案内の保存状態を確認するまで作業台に保持する。

**S-9-2（完了）:** `STREAMING_S9_PROGRAM.md` §9 の S-9-2（政策の基準値と構造の guard）は PR #239 で完了し、HANDOFF `STREAMING_S9_2_POLICY_BASELINE.md` は harvest の後に削除した。guard と測定の中身と参考値は `docs/streaming/STREAMING_CURRENT_SPEC.md` §6、結果の要約と後続の入力は program §9 の「S-9-2 の結果」にある。byte の測定は S-9-2-byte が持つ。

**S4-4b-2（完了）:** `PLAY_CONTENT_RESOLUTION_PROGRAM.md` §8 の S4-4b-2（要求の時点の単位の取得と登録）は PR #240 で完了し、HANDOFF `CONTENT_UNIT_ON_DEMAND.md` は harvest の後に削除した。結論は program §5.3、契約は Architecture 13 章、実測は `docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`、後続の入力は program の「S4-4b-2 から移送した入力」にある。S4-4b の分割計画（owner 採用 2026-12-04）はこの slice と完了した S4-4b-1 に取り込み、計画の文書は削除した。

**S4-4b-3（完了）:** `PLAY_CONTENT_RESOLUTION_PROGRAM.md` §8 の S4-4b-3（Play の入口と起動の key で単位に分けた revision を使う）は PR #243 で完了し、HANDOFF `CONTENT_UNIT_PLAY_ENTRY.md` は harvest の後に削除した。結論は program §5.3、入口の契約は Architecture 35 章、起動の key は 04 章 §4.7、配信の契約は 13 章、実測は `docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`、後続の入力は program の「S4-4b-3 から移送した入力」にある。

**S4-4b-4（完了）:** `PLAY_CONTENT_RESOLUTION_PROGRAM.md` §8 の S4-4b-4（単位に分けた base に手元の上書きを重ねる）は PR #246 で実装し、HANDOFF `CONTENT_UNIT_OVERLAY.md` は harvest の後に削除した。結論は program §5.3、登録・解決・単位の記録の写しの契約は Architecture 13 章、上書きの計画は 18 章、起動の key は 04 章 §4.7、入口の重ねる経路は 35 章、実測は `docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`、後続の入力は program の「S4-4b-4 から移送した入力」にある。

**S4-4b-7（完了）:** `PLAY_CONTENT_RESOLUTION_PROGRAM.md` §8 の S4-4b-7（単位に分けた revision を取得元へ出す製品の入口）は PR #248 で実装し、HANDOFF `CONTENT_UNIT_PUBLISH_ENTRY.md` は harvest の後に削除した。結論は program §5.3、入口の契約は Architecture 18 章「配信用 transport の公開境界」、単位の記録の写しの失敗と取消の契約は 13 章「単位の索引と取得」、後続の入力は program の「S4-4b-7 から移送した入力」にある。

**S4-4b-5（完了）:** `PLAY_CONTENT_RESOLUTION_PROGRAM.md` §8 の S4-4b-5（SampleGame を単位に分けた revision で出し、Play ボタンで遊ぶ）は PR #249 で実装し、HANDOFF `CONTENT_UNIT_SAMPLEGAME.md` は harvest の後に削除した。結論は program §5.3、定義の asset の持ち主の規則と SampleGame の単位の batch は Architecture 18 章、軸 B との関係は 27 章 §3.4、直接の読みの host の規約は 13 章、起動の失敗の後始末は 04 章 §4.7、実測は `docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`、後続の入力は program の「S4-4b-5 から移送した入力」にある。

**S4-4b-6（完了）:** `PLAY_CONTENT_RESOLUTION_PROGRAM.md` §8 の S4-4b-6（起動の後に単位を要求の前に cache へ取る先読み）は PR #250 で実装し、HANDOFF `CONTENT_UNIT_PREFETCH.md` は harvest の後に削除した。結論は program §5.3、先読み・要求の確保の回収の順・先読みが要求を悪くしない範囲と保証しないこと・記録の log の契約は Architecture 13 章「単位の追加」、起動の後の開始は 04 章 §4.7、実測は `docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`、後続の入力は program の「S4-4b-6 から移送した入力」にある。

**S4-3c-2（完了）:** `CONTENT_CACHE_STRATEGY.md` §6.1 の S4-3c-2（content の disk cache の収束する掃除と自動の修理。`PLAY_CONTENT_RESOLUTION_PROGRAM.md` §8 の S4-3c-2 の行）は PR #255 で実装し、HANDOFF `CONTENT_CACHE_SWEEP.md` は harvest の後に削除した。結論は program §5.3、破損の区別・片付け・取得の中の修理・明示の操作の契約は Architecture 13 章「DIST transport と disk cache の境界」の「壊れと片付け」、実測は `docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`、後続の入力は program の「S4-3c-2 から移送した入力」にある。

**S4-3c-3（完了）:** `CONTENT_CACHE_STRATEGY.md` §6.1 の S4-3c-3（content の disk cache の保持の根と最終利用）は PR #257 で実装し、HANDOFF `CONTENT_CACHE_RETENTION.md` は harvest の後に削除した。結論は program §5.3、根・利用の順・回収の順・入るかの確認・保持の記録・予算の記録の契約は Architecture 13 章「DIST transport と disk cache の境界」の「保持の根と利用の順」、host が根を書く時点は 35 章「cache の保持の根」、実測は `docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`、後続の入力は program の「S4-3c-3 から移送した入力」にある。

**S4-3c-4（完了）:** `CONTENT_CACHE_STRATEGY.md` §6.1 の S4-3c-4（content の disk cache の検証と集計の費用）は PR #259 で実装し、HANDOFF `CONTENT_CACHE_VERIFY_COST.md` は harvest の後に削除した。結論は program §5.3、検証の SHA-256 の口と失敗の扱い・列挙の値で数える使用量・予算だけの読み（`ReadBudget`）の契約は Architecture 13 章「DIST transport と disk cache の境界」、実測は `docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`「検証と集計の費用」、検証を省く形を採らない owner の決定は戦略の文書の §10 の D-4、後続の入力は program の「S4-3c-4 から移送した入力」にある。

**S4-3c-5（完了）:** `CONTENT_CACHE_STRATEGY.md` §6.1 の S4-3c-5（content の disk cache の lock を予約と公開の短い区間へ狭める）は PR #260 で実装し、HANDOFF `CONTENT_CACHE_LOCK.md` は harvest の後に削除した。結論は program §5.3、transaction の区間・予約と生存・同じ identity の合流・公開の lease・片付けの段 (1)・隔離と修理・`Clear`・`Verify`・cache root の path・lease の受け渡し（`AcquireHeldAsync`）の契約は Architecture 13 章「DIST transport と disk cache の境界」と「取得元と取得」、実測は `docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`「cache の lock を握る区間と 2 つの process」、全回帰ゲートの不成立（Unity の終了コード 2、test の failed 0）を owner が受容した記録と後続の入力は program の「S4-3c-5 から移送した入力」にある。

**S4-3b-2（完了）:** `PLAY_CONTENT_RESOLUTION_PROGRAM.md` §8 の S4-3b-2（別の PC で publish した content を LAN から取って Play する）は PR #286 で実装し、HANDOFF `LAN_CROSS_MACHINE_ORIGIN.md` は harvest の後に削除した。実の 2 台の LAN での確認、捨てた send・read の linked source の破棄、まだ保証しないこと（network の切断の後に取り直さない観測を含む）は Architecture 13 章「取得元と取得」と「まだ保証しないこと」、別の PC の base に重ねた Play と `content:unitOriginHttp` の Play は 35 章「宣言からの Play 経路」、所要の実測は `docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`「別の PC から LAN で取る（Editor、6000.6.9f1）」、2 台の検証の driver の使い方は [Harness README](../tools/Harness/README.md)「実機の検証の scenario」、手順は repo の README の「試す」7、後続の入力は program の「S4-3b-2 から移送した入力」にある。OSM は LAN の HTTP の server を配らない（一般の static な server で足りた）。全回帰ゲートは通過した。

**S5-a（完了）:** `EDITOR_WORKFLOW_PROGRAM.md` §5 の S5-a（Play の入口の record が確かめた事だけを言い、Play に入らなかった押下を reload を挟んでも閉じる）は PR #298 で実装し、HANDOFF `PLAY_RECORD_TRUTH.md` は harvest の後に削除した。結論は 35 章「record の突き合わせ」と「reload で途切れた Play の待ちと押下」、後続の未確認は program §8 の S5-a の項。

**S5-b（完了）:** `EDITOR_WORKFLOW_PROGRAM.md` §5 の S5-b（Play の入口の機構がゲームの型を参照せず、1 つの登録から全てを引いて今の挙動を保つ）は PR #301 で実装し、HANDOFF `PLAY_ENTRY_HOST_SEAM.md` は harvest の後に削除した。結論は 35 章「Play の入口の host 登録」、宣言ごとの menu を置き換えた窓の手順は repo の README の「試す」1・3、後続の未確認は program §8 の S5-b の項。

**S5-e（完了）:** `EDITOR_WORKFLOW_PROGRAM.md` §5 の S5-e（Git の版を切り替えたら、合うビルド済み Content が手作業なしで Editor に揃う）は [PR #401](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/401) で実装し、HANDOFF `PIN_WRITER_AND_HOOK.md` は harvest の後に削除した。使い方は `tools/ContentPin/README.md`、契約は 35 章の pin の file・取得の依頼・batch の取得と 13 章の `.git-commits/`、後続の項目は program §8 の S5-e の項。

**開発ワークフロー V2:** owner が 2026-12-05 に恒久の規則として採用した（PR #241・#242）。規則は `.agents/skills/osm-workflow/references/flow.md`、導入の理由と基準の値は同じ場所の `workflow-rationale.md` に移し、提案の文書は削除した。

**S-9-5・S-9-6（完了）:** 参照フライトの Editor での検証、寿命の判断を中核へ移す前の Player の基準値、ロードの幅の対照は [PR #363](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/363) で終え、HANDOFF `STREAMING_REFERENCE_FLIGHT_BASELINE.md` は harvest の後に削除した。値は `docs/streaming/STREAMING_CURRENT_SPEC.md` §6、後続の入力は `STREAMING_S9_PROGRAM.md` §9 と `SCENE_SYSTEM_PROGRAM.md` §9 の「次の作業」の 3。

**DebugStudio の保存ログ分析**　[Scene 解放後の Asset 参照の調査](../tools/DebugStudio/src/DebugStudio.Cli/README.md#asset-retention-after-a-scene-unload) を [PR #409](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/409) で実装した。Streaming の待ち、フレーム間隔、実行間比較は [全体計画](handoff/DEBUGSTUDIO_TELEMETRY_ANALYSIS_PROGRAM.md) の後続候補。

**SS-5（完了）:** Unity の Scene の実体を読み・返す処理を `SceneDirector` の継承から差し替えられる部品へ移し、親の定義の循環を例外で知らせるようにした（[PR #385](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/385)）。HANDOFF `SCENE_SYSTEM_SS5_SCENE_BODIES.md` は harvest の後に削除した。契約は Architecture §05 の §5.9・§5.14、残りの項目の決定と後続の入力は `SCENE_SYSTEM_PROGRAM.md` §9 の SS-5 にある。

**SS-5 の事前調査:** `SCENE_SYSTEM_SS5_PRE_INVESTIGATION.md` は、Scene System の SS-5（Director を境界に沿って分ける）に先立って、SS-2 の後の状態・印・終端処理を読んだ `research` の記録と、スライスの分け方の提案（owner 未採否）。実装指示ではない。owner は root、期限は 2027-02-28 または SS-5 の HANDOFF への取り込み。harvest 先は SS-5 の A0。SS-5 は PR #385 で完了したので、削除してよい時期に来ている（本文の削除の条件に当たるかを確かめてから消す）。

**DebugStudio の Viewer 分離:** [全体計画](handoff/DEBUGSTUDIO_REFACTOR_PROGRAM.md) は、既存のデータとドック領域で Viewer を追加できるようにする DS-R0〜R7 の構成案。DS-R0（現況と最初の移設単位の照合）は [PR #411](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/411)、DS-R1 の初回（Telemetry の保持 3 型の Core への移設）は [PR #416](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/416)、DS-R3（WPF の共通部品の Wpf.Foundation への移設）は [PR #420](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/420)、DS-R4 の第1段階（表示通知の隔離と終了）は [PR #426](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426)、第2段階（一覧登録と保存配置の復元）は [PR #430](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/430)、第3段階（ウィンドウとドック配置の Wpf.Shell への移設）は [PR #437](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/437)、DS-R1 の残り（共有 Store・検索・受信の振分けの Core への移設）は [PR #439](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/439) で完了し、各 HANDOFF は harvest の後に削除した。現在の構造は [DebugStudio の現況案内](../tools/DebugStudio/README.md)、後続への入力は全体計画の §6 にある。後続は個別に計画と着手を判断する。状態・owner・期限・harvest 先は全体計画の §0 を正とする。

Streaming の M-1〜M-4 と S-4c は完了し、決定を公開面へ harvest して、移行計画と各着手時 HANDOFF を削除済み。テストアセンブリの分離も完了し、依存の向きは `unity/Assets/README.md` と `unity/Assets/Docs/Architecture/27-folder-structure.md` にある。完了済み HANDOFF は復活させない。

S-3 の記録は公開面 `docs/streaming/STREAMING_CURRENT_SPEC.md` に移した。**実装指示ではない。** 旧 `SEASON_LEVELS_IMPLEMENTATION.md` を復活させない。

ローカル資格情報管理の現在の利用方法・責務・検証方法は [tools/Artifacts/README.md](../tools/Artifacts/README.md) に置く。製品に依存しないArtifact操作の事前承認、秘密の保護、個別承認と実行環境の承認境界も同READMEを正本とし、`AGENTS.md`から参照する。段1の完了HANDOFFは保持せず、検証証拠の台帳は [PR #76](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/76) に残す。

**計画セッションに構図を確定させない。** 制約と品質バーと「答えてはいけない既定解」を渡し、設計セッションに構図を出させ、人が図を見てから座標をコードへ落とす。計画セッションに「全部書いて完成に見せる」を求めると、開いた論点は最安の合法解で埋まる（実例: 2026-08-27 に撤回した季節矩形レイアウト `0, 5, 12, 17`）。

完了したスライスのマージ時に次を行う（Phase D の完了条件）。進行中 program / 未承認候補の文書 PR では、owner・期限・harvest 先を保って作業台を保持し、解決・置換時に適用する。HLOD 計画の文書マージから未実装の表示・品質・性能を harvest しない。

1. **保存・引渡し確認** — [レビュー証拠のPhase D](../.agents/skills/osm-workflow/references/review-evidence.md#phase-d-の保存引渡し確認) に従い、必要なEvidenceの保存・取得確認と取得案内の引渡しを済ませる。同一bundleの確認済み結果は再利用する
2. **harvest** — 恒久的な設計判断と、レビューで判明した不変条件を `Docs/Architecture/` 側へ移す。`type: research` を閉じる時は、再利用する価値のある要点を [研究記録](research/README.md) へ移し、元の PR や固定版を示す。
3. **削除・後始末** — HANDOFFを削除し、通常のtask終了と依頼範囲の作業領域の後始末を行う。未完了事項は実装・マージの状態と分けて報告する

公開面や研究記録に移す必要のない内容は、必要なEvidenceの保存・引渡しを済ませた後に作業台から削除してよい。内部台帳や機微なpathをGitHubへ公開して穴埋めせず、元証拠をworktreeに残しただけでPhase D完了とはしない。

## 検査

```bash
pwsh tools/docs-audit.ps1
```

リンク切れ・層をまたぐ参照・harvest 忘れを検出する。
