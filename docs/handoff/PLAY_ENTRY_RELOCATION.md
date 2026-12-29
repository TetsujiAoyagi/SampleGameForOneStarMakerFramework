# S5-d2: Play の登録・移設と公開

## 0. メタデータ

- type: `slice`
- status: `GT 指摘の Phase B 修正完了、修正差分レビューと再検証待ち`
- branch: `codex/s5-d2-play-entry`
- task: `s5-d2`（active）
- implementation base commit: `68036e1b6b04536572f92820528214ef5bb6fc8f`
- implementation head commit: `4b7e95f2d8a92abb76032f756f7cfea733a7a5f8`
- A3 凍結記録: 2026-12-29、owner の「凍結しよ、その前にdevelop取り込んだ方がいいかは確認して」を受け、最新の develop を取り込んで revision 4 を凍結した。§5 の初回330分の検証計画を適用する。GT の条件付き比較を含む場合は GT 系85分、全体360分まで。これらは計画上限であり、今回の実測は未取得。
- A3 後の例外承認（revision 6）: 2026-12-30、owner が判定 C の全工程で、必須の確認が済んだ後の終了 stall の受容を承認した。SG E1 の publish 完了後の期限前停止も承認済み。適用条件は [§5 の終了 stall 例外](#第5巡-判定-c-の終了-stall-例外revision-6)、承認の原文は §6。revision 4 の他の判定条件と時間枠を引き継ぐ。
- risk: `high`（公開 API、asmdef、Editor の初期化と reload、cache の書込）
- owner: root（依頼者）
- created: 2026-12-29
- expires: 2027-02-28 または Phase D の harvest
- harvest to: [Architecture §35](../../unity/Assets/Docs/Architecture/35-declared-play-path.md)、[§18](../../unity/Assets/Docs/Architecture/18-asset-description.md)、[依存図](../../unity/Assets/README.md)、[README「試す」](../../README.md)
- Phase A snapshot: 未生成。tracked HANDOFF 方式。B には凍結 commit、C / C′ には固定入力と取得案内を渡す。
- Phase B result snapshot: 差し戻し前の固定入力は両担当で取得・閲覧済み。差し戻し修正のオフライン実行原本を同一 PC に保持。修正差分と原本の固定入力は発見 C と独立レビューへ別案内で渡し、受取時に照合する。
- 判定 C evidence bundle / C′ blind bundle: 第5巡の先行判定原本は同一 PC にローカル固定済み。取得案内を別に保持。最終判定一式と C′ 証拠監査用の bundle は再検証後に作る。第4巡の原本と取得確認を保持する。
- 引継ぎ票: 次は発見 C と独立レビューの修正差分確認。両担当へ固定入力を別々に渡す。独立レビューには自身の指摘への決定記録と固定資料を渡す。修正差分の収束と現公開 head の CI 成功を確認してから、実装から独立した判定 C セッションへ渡す。終了 stall の例外は §5、実行承認と起動前手順は §6、第4巡の判定と先行 GT の実績は §7。必須証拠が揃った後に別セッションの C′ 証拠監査へ進む。

## 1. 目的と対象外

- 目的: OSM を使う Unity プロジェクトが、自分のゲームの宣言を一度登録して Unity の Play ボタンから安全に始め、どの経路とコンテンツで起動したかを同じ読み口で確かめられるようにする。
- 利用者: OSM を組み込むゲーム開発者と、そのプロジェクトで Editor Play を使う開発者。
- 正本: [S5 program](EDITOR_WORKFLOW_PROGRAM.md) §4.1、§5（元の S5-d、分割、設計入力）、§7 D-1、§8。d1 [PR #379](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/379) は base に合流済み。
- 現況: `PlayHostAccess` は同一 assembly の partial で供給元を得る。関連機構は SampleGame の Editor assembly にあり、d1 で両 overlay の準備だけが公開 Build API に移行した。既存 `OneStarMaker.Editor` は Runtime と Addressables を参照する。Runtime には Editor への friend が既にあり、Editor には SampleGame Editor への一時 friend と `RuntimeLogMarkers` が残る。
- 対象外: X6、X7 の出力制限緩和、Player build の一般公開と実 Player の追加検証、S5-e の pin writer / batch 配線 / VCS、表示の保留 R4-3・R2-1・R2-2、未保存 asset の検知や Play policy の見直し、fixture の全経路実 Play。
- 並行: [#354](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/354) と [#378](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/378) のマージ時点 `bc767edd` から、[#350](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/350) と [#382](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/382) を含む `1197963c` に更新した。起動ログ定数の変更では #354 の終了処理の契約を保つ。#382 は Source の Editor snapshot と Built の Content Directory の解放経路を変更したため、実 Play と GT の基準に取り込み、追加の既存クラスを §5 に入れた。置換表の8 method と Framework の直接テスト2クラスに差分は無い。開いている PR では [#276](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/276) が同じ上位文書の S4-4d の保留を編集し、[#384](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384) が別の program に D-2 の補足を加える。いずれも異なる節・作業で、予定の製品 file に重複は無い。
- 着手順: owner は 2026-12-29 の対話で S5-d2 を先に完了し、S4-5d・e は移設先で進めると決めた。[上位 program の「入口の移設との順序」](PLAY_CONTENT_RESOLUTION_PROGRAM.md#s4-5-の残りの進め方) も同じ順に更新した。d/e の受け入れ条件と U10 の承認は各スライスが持つ。

| UC | 利用者が決める入力と時点 | 自動導出と既定 |
|---|---|---|
| OSM の Play 入口を採用 | 開発時に Editor asmdef の provider を一度宣言。宣言一覧、既定、初回 Scene、表現対応、config path と接頭辞はゲームの値。Built と local edits を提供する host は既存の起動 asset、tag policy、許可内の出力 root、取得設定を渡す。Verify と Player を提供する場合だけそれぞれの入力を渡す。 | 属性の検出と検証、宣言名の検索と並び、準備と publish/install、環境の復元は OSM が扱う。公開登録に時計、lease、上書き計画の制御を要求しない。 |
| Play / 状態を読む | Editor で経路と宣言を変えたい時だけ既存の選択 UI を使い、Play を押す。状態の読取に入力は要らない。 | 保存済みの選択、無ければ登録と既存の経路既定から選ぶ。押下で候補を検査し、policy、実際の起動観測、未確認を区別して返す。 |
| 取得 / pin の利用 / cache | Editor の既存の取得・選択・pin を読む操作、cache の対象操作と必要な確定入力（予算、上限、対象の確認）を選ぶ。 | 登録と保存済みの checkout 設定から対象を解決する。同じ検査と再確認を窓と公開口が使う。既存 pin file の schema を保つ。 |

## 2. 意思決定と受け入れ境界

- 問い: SampleGame を含まない host に Framework の Play 入口を提供しながら、未採用 project の Unity Play と、SampleGame の経路・寿命を保てるか。
- 不変条件:
  - I1/I2。通常の Play 押下はこの domain に宣言が無いと確認できた時だけ Unity Play に素通しし、compile/import 中でも取得・回収・設定/record/ledger 書込・自動開窓を始めない。宣言の重複、発見失敗、provider の例外・欠落・不正は理由付き拒否。採用済みの再入や compile/import と、判断前の一時状態は NotReady。判断前に一時停止する場合の理由表示と書込の境界は §4。batch と実際の PlayMode Test Runner は既存の除外。Scene 名の前方一致だけを除外理由にせず、host の普通の Scene は default guard を通す。調査起点は `PlayHostAccess.Read`、`PlayEntryInterceptor`、`ContentAcquireLauncher`、`ContentRetentionHost`、両窓の open/save/command、GameView の自動読取。未確認は Unity の実ロード順、実 Test Runner の開始時点、fixture の除外時。
  - I3/I4。受理済みの取引・record・予約・lease の終了は現在の登録の状態で捨てない。購読は各 domain 一度、idle 回収は Ready で Editor session 一回、Domain Reload 無効の連続 Play でも二重処理しない。調査起点は `beforeAssemblyReload`、`CloseInterruptedWait`、PlayMode state、startup log 観測、cache completion。未確認は移設後の実 reload。
  - I5。公開 API と窓が同じ host・保存済み cache 設定・対象選択を検査する。確認中に保存された A→B→A は古い確認を無効にし、その操作の store 開始はゼロ。調査起点は `ContentDeliverySettings.CacheVersions`、`CacheWindowController.StartWithConfirmation` と worker 側の再確認。既存設定の保存経由について保証する。
  - I6。Framework → Game の assembly 参照、SampleGame 製品用の Build/Editor friend、fixture friend を導入しない。Editor の friend は §3 の既存 Editor テスト assembly 二つに限定。内部ポート・store・setter を公開しない。通常・単位の経路と承認済み出力 root の検査を維持。調査起点は製品・テストの asmdef、三つの AssemblyInfo、実 assembly 属性と `contract-audit` 検査10。
- 成立条件:
  - S1。SampleGame を読み込まない fixture が public の登録のみで Source / Built に実入場し、異なる host の値と実際に読んだ asset の出所を公開状態と record で照合できる。
  - S2。fixture の同じ登録から、通常 base と単位 base の Built + local edits で接続と上書き計画に到達する。
  - S3。SampleGame の四経路、streaming、Verify/受領/取得/cache、Player の既存接続が維持される。record schema、設定、メニュー、CLI で使う batch 名を維持する。

| AC | 最低条件 | 観測と失敗例 |
|---|---|---|
| AC1 | I1/I2 | 未登録の fixture が Unity Play へ入り、その押下と窓操作で設定/record/ledger/cache/依頼の前後が同じ。所有証拠のない既存 `.processing` も戻したり削除したりしない。確定済み未採用 → compile/import 中 → `ExitingEditMode` の順でも、OSM の取消・record・自動開窓が全てゼロ。未確定の一時停止は理由だけを出して永続化しない。重複、例外、空・重複宣言、初期化再入、発見時の loader failure を別々に試す。発見例外をゼロ件で処理したり、通常 Scene の `InitTestSceneHarbor` で明示 directory-only の検査を飛ばしたりすれば不合格。実 Test Runner の除外は F1 で観測する。 |
| AC2 | I3/I4 | 受理済みの待ち/予約/lease・record は reload/停止で一度閉じる。新 domain が未採用/未準備/不正でも、旧押下が実際に入場した時はその取得済みの所有情報で entry を記録し、終了まで閉じる。依頼の file と `OSM.ContentAcquire.RequestWait.v1` の対応（request ID と operation ID）があるものは結果を回収する。Play の一回分の bridge ledger は別に扱う。限定テストでは待ち・予約・lease の受理と解除をそれぞれ数える。Source を Domain Reload 有効で一度、無効で連続二押下。押下ごとに別の結果と一回の介入・終了を読み、NotReady から Ready へ移った場合にも idle 回収が一回。 |
| AC3 | I5 | 窓と公開 action の適用前確認で A→B→A を行い、古い確認の store 呼出ゼロ、根の bytes 同一、開始なしの理由を観測。新しい確認は A に作用する。確認後から worker 開始前の保存も再確認で拒否する。閉窓・reload から旧 completion を新しい表示に渡さない。予算や根を store の生の呼出しで変更する公開口は不合格。 |
| AC4 | I6 | ソース検査10、GUID/名前の asmdef graph、実 assembly の参照と friend、公開型と公開メンバーの許容リスト、fixture の通常 compile を照合。条件付き属性、`.asmref` 所属、単に namespace を改名しただけの依存を検出する。d1 の二 assembly、OneStarMaker.Editor の順に全て検査。Verify の許可外 root、隣接 prefix、相対移動、root 自身または `transport` に置いた外向き junction と、正規化後の許可内対照を試す。Build 前に分かる宛先の拒否は、provider の Build、既存成果物の再使用、publish、install の呼出しと出力がゼロ。Build の返却値で初めて決まる宛先でも publish・install 前に拒否する。 |
| AC5 | S1 | fixture の宣言 `harbor`、非 SampleGame の config path、接頭辞 `HARBOR_`、二 Scene と Map、独自の表現変換、`artifacts/bs2b/s5d2-fixture` を使う。Source は source の marker、Built は publish 前の異なる marker と検証した identity/revision/path を実ロード後に読む。Play フラグのみ、同一 asset の別名、Source fallback、未確認を match としたものは不合格。 |
| AC6 | S2 | public provider を製品 discovery で読み、実押下と同じ製品の port factory から d1 の許容準備と `ContentOverlayPlanner.Plan` の二 overload に届く。各 fixture の編集済み root・要求・Scene key・固有 base identity、単位版の base unit set を計画出力で照合。偽 planner や直接別に呼んだ Build API の成功は証拠にしない。計画後の overlay build/入場は対象外。 |
| AC7 | S3 | 既存の四経路の決定と取引の assert を保持。隔離 SampleGame で単位 Built + open scenes と Built + local edits、開始→季節→Result→退出の streaming を代表で観測する。既存 Build/Play テストは §5 の63クラスと旧配置・旧条件の置換表で照合。Built 三経路で受理した host の環境変数接頭辞を使い、Verify/受領は install 後に同じ host が Ready の時だけ bridge する。表に無い条件削除、明示 `[Explicit]` への移行、既存結果 schema の変更は不合格。 |

- 分割: d1 は Build 準備を独立に完了した。d2 では移設と登録/公開の境界を同時に変えなければ friend 撤去と public-only 消費側を同じ出荷物で確認できない。C の fixture コンパイル、実 Play、overlay 計画、SampleGame の非退行は個別に判定する。未知経路が不成立で共通 Harness の大幅改修が必要なら経路を先行スライスへ分離し、Phase A revision を改める。
- 後続: S5-e は独立。表示の保留、X6、X7、Player 一般公開は S5 program §3・§8、上位 program へ。
- 判定: §5 の判定表に従い、AC1〜AC7 が全て成功し、必須の証拠・ゲートが揃った時だけ GO。不成立が観測できた時は失敗、必要な観測が得られない時は未確認として記録する。どちらも GO に進めない。失敗と未確認を同じ理由で扱わない。
- 未決事項: なし。A3 後の例外承認と決定記録は現時点でなし。

## 3. 責務マップ

Framework の配置は `unity/Assets/OneStarMaker/Scripts/Editor/Play`（namespace `OneStarMaker.Editor.Play`、既存 OneStarMaker.Editor）。Player の内部機構は同 assembly の `Play/Player`。SampleGame の結線、Build、batch は既存 `DependOnAll/Editor/Build`。Selection は leaf、Materialization は Selection / Runtime、Content はそれらを参照し、逆 edge はない。Foundation を参照する実 caller は `PlayAsLauncher` と `PlayEntryInterceptor` の Config。

混合テストは `SampleGame.Tests.Editor` に残すため、`PlayEntryUnitTransactionTests` が `AppConfig` に使う Foundation 参照も同 assembly の既存 edge を使う。新規の Framework テストは `OneStarMaker.Tests.Editor` の既存参照内で構成し、Foundation を含む参照を既存のテスト asmdef に追加しない。Framework テストで使う独立 fixture の素材と provider は非 friend の fixture を対象にし、型を直接参照せず製品 discovery で見つける。

| file / 変更理由 | 責務・依存・所有と寿命 | 規模・テスト境界 |
|---|---|---|
| `OneStarMaker.Editor.asmdef` | 既存参照を維持し、直接参照を `OneStarMaker.Build.Selection`、`OneStarMaker.Build.Materialization`、`OneStarMaker.Build.Content`、`OneStarMaker.Foundation` の4本だけ追加する。移設する宣言、Build 準備・計画と Config を同じ Editor assembly から使うため。追加の製品 edge は Phase A へ返す。 | JSON 4行の追加。AC4 で base と head の名前/GUID を解決して差分を照合し、実 assembly とも突き合わせる。 |
| `PlayEntryHostAttribute.cs` / `PlayEntryHostDefinition.cs` / `PlayHostAccess.cs`・`PlayEntryHost.cs` | assembly 属性 + public `IPlayEntryHostProvider` と入力型。Editor compilation の project/package assembly のうち OneStarMaker.Editor への参照を持つ assembly を対象とし、discovery と provider 実行を分離。assembly の属性は `CustomAttributeData` で検出して marker 以外の ctor を実行しない。候補がロード中なら NotReady。対象集合の読取失敗や安定後も候補を読めない場合は Invalid。確認できた零件だけ Unadopted。Ready/Invalid/Unadopted の確定は main thread で domain ごとに一回、再入は NotReady を返して保存しない。内部 host が入力コレクションを写す。 | 117+176 行から移動、分離後に新規合計約 170 行。状態機械は Unity 無しの入力境界で、実発見は非 friend assembly で照合。 |
| `PlayEntryInterceptor.cs`・`PlayEntryRecord.cs`・`PlayEntryTransaction.cs`・`PlayEntryDecision.cs` | 既存の Unity I/O、観測、取引、判定。新規開始だけ host guard。受理した押下は既存 ledger/SessionState key と cleanup owner を使う。複製・install・待ちの資源は既存 transaction/lease の解放順。 | 509/826/591/539 行、主に移動・呼出名。既存の責務は既に別 file でテスト可能。規模を下げるための並べ替えは今回の変更理由に含めない。 |
| `PlayOverlayPreparation.cs`・`PlayEntryOverlay.cs` | host は共通 bootstrap 入力と tag policy を与える。Framework が d1 の許容準備、通常/単位の実 planner、確認、再利用/Build 呼出しを所有。現 `SampleGameContentBuild.OverlayPorts` の closure は内部へ移設。公開ポートは置かない。入力は Selection/Materialization/Content の公開値。計画/取引の寿命は押下ごと。 | 約 90 行移動、既存 269 行の overlay の契約を維持。二 base の実 planner 計画を fixture で観測。 |
| `PlayEntry.cs`・`PlayEntryState.cs` | 公開の状態/最後の record の不変な写しと、既存の選択・取得・pin 読取・cache 操作への入口。内部 `PlayStateReader` と窓が同じ読み口を使う。公開 DTO は既存の理由と次の操作、取得と観測の区別、出所を落とさない。 | 新規約 180 行。状態の写しと拒否は純粋テスト。 |
| `ContentAcquireLauncher.cs`・`ContentRetentionHost.cs`・`ContentDeliverySettings.cs`・`CacheWindowController.cs`・`CacheWindowPanel.cs`・両窓 | 取得と回収は既存の試行/Editor session。保存が cache root/予算を変えた場合の同じ generation を収集・承認・worker の適用前確認へ渡す。非 Ready の開窓/保存/明示操作を止める。窓の close と reload の検収は既存 controller。 | 現 1011/272/110/356/140/293/304 行。取得は既存取得段・結果を維持するため移動と guard のみ、責務増なし。I/O と policy の境界は既存 ports でテスト。 |
| `PlayStateReader.cs`・`PlayStateView.cs`・`PlayStateRows.cs`・`PlayStateGameView.cs` | policy、record、拒否、cache 設定、任意 Player の観測を既存表示へ射影。状態の取得失敗を 0 と置かない。ready な Play だけに既存の描画オブジェクトを一つ付けて、終了/reload で解除する。`Inputs.TestRunner` は Play の入口と同じ Editor adapter の観測を使う。 | 358/150/153/227 行。公開 DTO 化による重複読取を置かない。 |
| Runtime `PlayStateGameViewGui.cs` | 既存 AddComponent 対象を Framework Runtime に移す。型全体を `#if UNITY_EDITOR` 内に保ち、`UnityEditor` 依存を入れない。既存 friend で Editor が callback の寿命と GameObject を所有する。 | 約 16 行の移動。R1/R2 で GameView の再接続、描画、解除を確認。 |
| `PlayEntryPlayerDefinition.cs`・`PlayerInputFiles.cs`・`PlayerCompatibility.cs`・`PlayerOverlayLaunch.cs` 等の Player adapter | Player 設定を optional とし、未設定時の read は従来の欠如表現。SampleGame は引き続き供給。Player build mutation の path/marker の単一所有者は SampleGame。build coordinator には既存の指紋の採取/シリアライズを行う狭い書出口だけを公開し、検索・比較・起動プロセスは internal。Player の menu を採用済みかつ設定ありでのみ有効にする。 | 181/166/541 行の機構を移す。指紋の shared codec と schema を維持、file 集合と既存拒否をテスト。 |
| `ContentBatchResult.cs`・`ContentOriginSettings.cs`・`VerifyPlayLauncher.cs` | batch と受領が共有する固定結果 file の writer と取得元の read/resolve を狭い公開口にする。結果 DTO の可変内部表現、process exit、Verify 取引は internal/host 側。host の batch は宣言と root を登録を組む同じ SampleGame の定義から読み直せる。Verify/受領の段が押下で確保した host と宣言を所有し、同じ read gate で bridge 適用直前を確認する。 | 47/134/642 行。保存済み file の読取・受領のテストを保つ。Verify は orchestration を維持し、公開 API は facade に置く。 |
| `BuildContentCoordinator.cs` | 既存の正規化済み出力境界の判定を、Build と Editor Play の Verify/overlay の入口で使う狭い場所へ抽出。Build.Content から Editor への依存や friend は追加しない。Player の既存出力境界も移設後の optional な登録に適用する。 | 約 15 行の抽出。許可 root/子と隣接 prefix/親を表で照合。Build を起こさずに先行拒否をテスト。 |
| `SampleGamePlayHost.cs`・`SampleGameContentBuild.cs`・二つの batch・`SampleGamePlayerBuildCoordinator.cs`・`PlayerBuildProjectMutation.cs` | ゲーム固有の値と bootstrap、build mutation と既存 batch/menu の所有者。公開 OSM のみ。Runtime に対する既存のゲームの起動規則に従う。 | 84/231/240/240/320/170 行。overlay closure 移設で減る。既存公開 Build 準備テストを残す。 |
| `SampleGameUnitPlayProbe.cs`・`PlayerInputFingerprintProbe.cs`・`CacheOperationProbe.cs`・関連 driver | unit probe は SampleGame の Scene/asset を観測し、Play の record、選んだ取得と cache 設定は公開 snapshot で読む。指紋 probe は build と同じ公開の互換 record から digest と file の値を読み、生 bytes の対照は probe で採る。cache probe の故障注入と描画観測は既存 verification driver が当てる固定 patch に移し、隔離 checkout の OSM Editor に probe を追加する。 | 既存 probe の置換。製品の public API は観測と通常操作まで。patch 適用時だけ既存の検証フックを使い、終了後は Harness が復元する。 |
| Runtime の startup ログ定数・`AbstractApplicationInitializer.cs`・`ContentRevisionGate.cs`・`PlayEntryOverlayCheck.cs`・Editor `AssemblyInfo.cs` | Runtime のログ発行側に sealed の定義を置く。正規化は既存 `TryNormalize` から path 部分だけを Runtime internal の `TryNormalizePath` に分け、Runtime は従来の identity/target 検査に続いて呼ぶ。移設後の Editor も同じ純粋関数とログ定数を既存 friend で使う。転送型を削除。ログ本文・比較の意味を維持。 | 数行の置換、構造テストと既存 record/比較テスト。 |
| `tools/contract-audit.ps1`・`tools/contract-audit.tests.ps1` | 検査10を Editor の `.asmref`/条件付き属性まで拡張。Editor の friend の集合は `OneStarMaker.Tests.Editor` と `SampleGame.Tests.Editor`。製品用または fixture への追加・重複を拒否する。Editor subtree の Build asmdef は元所属で判定し、既存の許容集合を維持。 | 実装約 40 行。既存 offline fixture に Editor の許可/拒否、GUID/名前、nested ownership の回帰を足す。Unity の実属性も同じ集合と照合。 |
| Framework / SampleGame の EditMode テスト、fixture assets、`tools/s5d2-play-entry.ps1` | 新規の契約・公開操作の検査は既存 `OneStarMaker.Tests.Editor`。既存の62通常クラスと4 Explicit 専用クラスは namespace と所属を維持する。`OneStarMaker.Editor/AssemblyInfo.cs` の旧製品用 friend の代わりに、既存 `UNITY_INCLUDE_TESTS` 制約のある `SampleGame.Tests.Editor` だけを追加で許可し、既存統合テストが移設先を参照する。fixture の Runtime / Editor / test asmdef は公開参照のみで独立。 | 既存テストは参照・構造検査の修正約 250–400 行。状態、公開取消、出力境界、両 overlay 計画など新規約 550–750 行。fixture/driver 約 450 行。Unity project の生成/終了/復元は Harness。 |

## 4. 実装計画

1. B 開始時に open PR、base、path 予算、依存と使用箇所を再照合。現地棚卸しの入口は `PlayHostBoundaryTests` の file リスト、全 `Build` file の production caller、test ごとの内部/host 混合判定、`rg 'SampleGame\.DependOnAll\.Editor\.Build\.' tools unity/Assets` と menu/serialized 名。Framework へ移した名前を使う既存 driver も更新し、SampleGame 固有の `-executeMethod` 名と menu は保持する。
2. 同期 discovery と immutable 登録に移行。現在の domain で確定した Unadopted を、新規操作の compile/import guard より先に返す。新しい provider が有効になるのは reload 後。未確定なら最初に候補 assembly の metadata を読む。現在の domain の対象集合を全件確認して宣言ゼロなら compile/import 中でも Unadopted。対象集合が未確定なら一時的な NotReady とし、通常 Play の開始は保留または取り消して一時的な理由だけを返す。record、設定、ledger、取得、回収、自動開窓は行わない。完全な探索の失敗をゼロとみなさない。採用を確認済みの compile/import、または provider の再入は NotReady。安定した観測で provider を一度生成し、初期 import 中の asset 不在を Invalid として固定しない。値の矛盾と必須 asset の存在は操作前に確認する。Main thread の最初の idle で NotReady なら回収の予約を一つだけ残し、Ready/未採用/Invalid/終了で解除。Ready の回収試行でのみ session の印を立てる。受理済みの cleanup は新規 guard を通さない。
3. 機構と `.meta` を移す。Play decision、overlay、candidate、transaction、record、read/view、selection、acquire/pin/bridge/retention、Player overlay/observations、cache を Framework に置く。ゲームのビルド・build mutation、report verifier/publisher、smoke scope、季節 policy と登録は game 側。Editor 用 public facade、overlay 準備、狭い batch writer / Player 指紋書出口を接続し、旧 partial・一時 friend・転送と `PlayHostAccess.RequireDefault()` の定義・呼び出しを製品から撤去する。新規押下、明示操作、観測の最上流で登録を一度取得して渡し、判断・計画・取得・cleanup の途中で欠けた host を現在の登録で補完しない。§4 に定義した Verify/受領の再読取は受理条件の再確認に使い、渡す host を入れ替えない。互換読みが必要な既存永続データは読み続ける。
4. 同一正本の generation/対象再確認を窓と公開側に接続し、既存 assertion を保持して fixture を実装。下記の混合テストの file と型の完全名を維持し、移設した製品型と押下時の host 入力へ参照を合わせる。旧配置・旧条件を直接検査する leaf の変更は §5 の置換表に従う。`PlayerOverlayEndToEndTests` は `tools/s42-player-overlay.ps1` の完全名を保持。旧製品 namespace/assembly を直接使う tool 参照だけを正す。資料に登録と依存図を反映する。Phase B ではコンパイルまで。
- B 停止: 許可外の edge/friend/公開責務、SceneState/AssetOwner を変える必要、既存データの読み互換を破る必要、fixture を成立させる目的で SampleGame asset や test friend が必要、経路が既存 Harness 上に載らない場合は事実と再現位置を A に返す。受け入れ条件を緩めない。

公開する境界:

- `PlayEntryHostAttribute` は Editor 側の `IPlayEntryHostProvider` の型を一つ指す。provider は `PlayEntryHostDefinition` に宣言と純粋な値の写しを返す。Built 設定に d1 の bootstrap 入力と公開 tag policy を含め、準備の実行と plan orchestration は内部に置く。登録が用意しない機能の明示操作には理由を返す。採用済み host の Built 押下を Source に変換しない。
- 既存の内部テスト入力 `new PlayHostAccess(null)` は「採用宣言は見つかったが provider の factory が欠けている」を表し、従来どおり `Invalid` / `HostInvalid`。宣言の探索が正常に完了して零件なら `Unadopted`。既存6クラスの不正ケースの期待値を維持し、零件と探索失敗の区別は `PlayHostDiscoveryTests`、実 Editor の未採用は F0 で確認する。この区別を表すための公開 API は追加しない。
- `PlayEntry` は `ReadState`、`ReadLastRecord`、宣言/経路の選択、明示取得とその取消、適用中の pin の読取、cache の観測・明示操作を持つ。取得と cache は押下時点の操作 ID または結果を返し、状態が無ければ理由を返す。読み取りで暗黙に取得、設定保存、Build、回収を始めない。
- cache の公開口は既存 controller に結ぶ。観測で得た write-capability を持たない不透明な確認対象を action に渡し、明示確認が要る操作はその対象に結び付いた確認結果を使う。内部で現 host と保存済み generation/対象を同じ境界で再チェックし、store を開く権利の確定と保存を順序づける。保存のロックを長い store I/O の間に保持しない。取消・拒否・Busy・操作完了・観測失敗を区別する。任意 root、store、lease、設定 setter、test injector は公開しない。
- batch の狭い入口は現行の結果 schema の書き込みと取得元の解決。Player の狭い入口は optional な登録と、build と launch が共有する互換 record の生成のみ。永続 file の欄・値と既存の batch の終了コードを変えない。
- 承認済み出力 root の照合は Build.Content の既存規則に一本化し、Verify の provider 呼出し前と、成果物の再使用/publish の前、上書き計画着手前に当てる。Build の出力制限を通った結果でも、別 root への publish の許可と見なさない。Player は既存の coordinator 側と同じ境界を使う。
- 旧押下の後始末は取引・record・ledger の所有で開始する。所有証拠無しで `ClearActiveAdmission` による SessionState の erase や `PlaySnapshotSession.Release` による掃除を行わない。standalone の snapshot 利用側が持つ既存の解除は維持する。対応なしの `.processing` の PutBack は Ready の新規依頼処理に残し、対応ありの終了は host 状態から独立する。未採用の Play は観測を新規に作らず、所有済みの旧観測だけを完了させる。
- Test Runner の判定は入口と GameView が共有する Editor adapter が持つ。既存の `InitTestScene` に加え、その Scene に `UnityEngine.TestTools.TestRunner.PlaymodeTestsController, UnityEngine.TestRunner` の component があることを型で照合する。Test Framework への新しい asmdef 参照は置かない。通常の `InitTestSceneHarbor` は directory-only の guard と GameView の通常表示を通す。固定 Unity 6000.6.9f1 の builtin Test Framework 1.8.0 を静読し、Editor の `TaskList` は `CreateBootstrapSceneTask` で Scene の作成・保存と controller の追加を行い、`PreparePlayModeRunTask` を経て `EnterPlayModeTask` が `EditorApplication.isPlaying` を設定することを確認した。実際の `ExitingEditMode` 時点の観測は未確認。F1 で先に小さい実テストを流し、通常 Scene の対照と共に確認できるまで F2/SG に進まない。取得できなければ Phase A へ返し、名前だけの除外には戻さない。
- 出力境界は正規化した子の検査に続き、承認 root と宛先までの各既存 segment で reparse point を拒否する。Verify では登録 root から既知の publish 親 `transport` までを、provider の Build と再使用の前に検査する。返却 identity を含む正確な宛先は publish の直前に再検査する。既存 Build の workspace 削除側の検査は維持する。
- S5-b からの (5) を採用する。Built、Built + open scenes、Built + local edits の競合検査に押下で固定した host を渡す。構成された runtime key に `HARBOR_` で値を置くと拒否し、同じ key の `SAMPLEGAME_` だけならその理由で拒否しない対照を取る。Scene/候補の他の条件は揃え、製品の facts 収集を通す。
- S5-b からの (6) を採用する。Verify と受領は、受理した宣言・host を使い続ける。install の await 後、bridge 直前に同じ host access を読み直し、Ready かつ同じ登録だけを許可する。compile/import で NotReady、または別の登録なら理由付きで終了し、環境、ledger、Play は変更しない。既に完了した install は既存の cache 契約で保持する。発行済み ledger の復元と受理済み操作の終了は従来どおり、その操作の世代を使う。

混合参照の棚卸し（固定 base の `unity/Assets/SampleGame/Tests/Editor/Build`、以下は `.cs` の basename）。次の19本は移設する型と残るゲーム/Player build 型の両方に触れる候補で、途中で一方を断つためのテスト用 public API は追加しない。全て既存 `SampleGame.Tests.Editor` でコンパイルする。

- `ContentDeliveryPlayBridgeTests`、`PlayEntryAcquisitionTransactionTests`、`PlayEntryCandidatesTests`、`PlayEntryDecisionTests`、`PlayEntryLocalEditsDecisionTests`、`PlayEntryLocalEditsTransactionTests`、`PlayEntryTransactionTests`、`PlayEntryUnitCandidatesTests`、`PlayEntryUnitTransactionTests`。
- `PlayerBaseInstallTests`、`PlayerOverlayEndToEndTests`、`PlayHostBindingTests`、`PlayHostBoundaryTests`、`PublishedDirectoryReceiveTests`、`PublishedOriginAcquireIntegrationTests`、`PurposeLaunchSettingsTests`、`SampleGameContentBatchTests`、`SampleGameUnitReleaseBatchTests`、`VerifyPlaySequenceTests`。

構造検査の新しい走査先は §5 の置換表に従う。共有 fixture と partial の所属も維持する。範囲外の `WorldAuthoring/VfxSceneStructureTests.cs` の直接参照は残る `SampleGameContentBuild` と `SampleGameBuildPurposes` のみ。受け入れ検査では `SampleGame.DependOnAll.Editor` と fixture に内部 API のアクセスが無いこと、テスト assembly が実際にビルドできることを両方見る。

AC4 の公開差分は以下の型とメンバー群で照合する。追加する DTO は constructor を公開せず、読み取り専用 collection の要素も独立の値にする。入口と provider・確認 callback は Editor main thread、cache worker は確定した対象と取消だけを受け取る。

| 公開境界 | 許可する型・操作 |
|---|---|
| 登録 | `PlayEntryHostAttribute(Type)`、`IPlayEntryHostProvider.CreateDefinition`、`PlayEntryHostDefinition` の §1 の入力。Built の共通 asset/準備入力と optional な `PlayEntryPlayerDefinition`。登録 provider の差し替え・再登録は無し。 |
| 観測と選択 | `PlayEntry.ReadState`、`ReadLastRecord`、`Select`。戻り値の `PlayEntryState`・`PlayEntryRecordSnapshot`・`PlayEntryCommandResult` と経路/状態/理由の列挙値。永続の record の全体を外から書き戻す API は無し。 |
| 取得と pin | `PlayEntry.StartAcquire`、`CancelAcquire(operationId)`、`ReadPin` と取得の ID、状態、拒否結果の読み取り。取消は受理済みの実行中 ID と一致する場合だけ対象に届く。同じ ID の重複取消は結果を変えず、期限切れの ID が新しい取得を取り消すことはない。受理済み ID の取消は現在の新規操作の登録状態に依らない。既存の Runtime 公開 pin/result 型が使える所は再利用。 |
| cache | `PlayEntry.OpenCache`、`PlayEntryCacheSession` の観測/結果読取、明示 action の開始と取消、`Dispose`。引数は action、予算/上限、観測由来の不透明な確認対象と必要な確認。UI の close と独立した呼出し側の owner を持つ。Ready 以外、古い対象、取消は store 呼出し無しで型付き結果を返す。 |
| host の相互運用 | `PlayEntryBatchResult` の既存成功/失敗の書込と取得元の解決、`PlayEntryPlayerCompatibility.CreateRecord` の不変 record（build と probe が必要な digest・entry 一覧・既存形式に直すシリアライズ）、`BuildContentCoordinator` の同じ出力境界を適用する preflight。 |

## 5. テストとレビュー計画

- 差し戻し用の起点 filter: `(PlayHostAccessTests|PlayHostBindingTests|CacheWindowTests|PlayEntryLocalEditsTransactionTests|PlayEntryUnitTransactionTests)`。GO には以下を使い、leaf 名・件数・結果を XML と照合。
- 判定必須の限定 EditMode は C が短い Windows の SampleGame 共存 checkout で Harness の `-Only GT` を一回実行する。GT は下表の filter で `Invoke-ScenarioTests -WithGraphics` を呼び、既存 `tools/run-tests.ps1 -Platform EditMode` を使う。選択するのは固定 base の既存63クラス、Framework の直接テスト2クラス、追加4クラス。名前空間と class の境界を `^(?:候補を | で連結)(?:\.|$)` で固定する。判定母集団は固定 base の通常 leaf に下の置換表を適用した集合と、AC 表の追加 case。XML で完全名・入力ケース・結果を照合する。表に無い assertion の削除、Explicit 化、前提不成立による Ignore は欠落。既知の失敗時は下の採否規則を適用する。fixture 専用 FT は別 filter。

| AC | GO 候補 head の NUnit fixture（完全名）と実機 |
|---|---|
| AC1 | `OneStarMaker.Tests.Editor.Play.PlayHostDiscoveryTests` の `CompleteDiscoveryWithoutDeclarationsIsUnadopted`、`DuplicateAttributesRejectBeforeProviderConstruction`、`MalformedAttributeOrMissingOrThrowingProviderIsInvalid`、`EmptyOrDuplicatePurposesAreInvalid`、`LoaderFailureIsInvalidAndNeverUnadopted`、`ReentrantReadIsNotReadyAndDoesNotCacheTheResult`、`ConfirmedUnadoptedRemainsPassiveWhileEditorIsBusy`、`PendingDiscoveryDoesNotPassThroughOrPersistState`。未採用対照は compile/import を各々指定し、実製品の押下経路で取消・record・自動開窓なし。実機 F0/F1 と `SampleGame.Tests.Editor.Build.PlayStateGameViewTests.TestRunnerAdapterDoesNotHideOrdinaryPrefixedScene` も必須。 |
| AC2 | `OneStarMaker.Tests.Editor.Play.PlayEntryOwnershipTests.OwnedEntryContinuesWhenHostIsUnavailable`、同クラスの `WaitReservationAndLeaseReleaseExactlyOnceAfterReloadOrStop`（待ち・Verify 予約・lease の各所有を一つずつ成立させ、reload と停止の各対照で受理と解除を数える）、`OneStarMaker.Tests.Editor.Play.PlayEntryPublicAcquireTests.CancelRejectsStaleIdAndCancelsCurrentIdOnce`、`SampleGame.Tests.Editor.Build.ContentRetentionHostTests.IdleReclaimRetriesNotReadyAndRunsOnceWhenReady`、`SampleGame.Tests.Editor.Build.ContentAcquireRequestsTests.ReloadOrphanWaitsForReadyAndOwnedRequestSettlesOnce`。実機 F1 と R1/R2。 |
| AC3 | `SampleGame.Tests.Editor.Build.CacheWindowTests.ConfirmationRejectsSavedSelectionRoundTrip` を窓と公開経路で実施。確認後の変更は同クラスの `StaleConfirmationAndInvalidatedResultCannotCrossCacheGenerations`、旧 completion は `ClosedWindowCannotPublishIntoSameOrChangedRoot` と `ReloadWaitsOnlyForWorkerAndRetiresCompletion` も照合する。 |
| AC4 | `OneStarMaker.Tests.Editor.Play.VerifyPlayOutputBoundaryTests.RejectsInvalidPublishParentBeforeBuildOrReuse`、`AcceptsNormalizedApprovedDestination`、`RejectsResolvedDestinationBeforePublishOrInstall`（後二つも同クラス）。GT の `OneStarMaker.Tests.Editor.Build.BuildContentFullModeTests` 全件を選び、既存 `Full_RootOutsideApprovedRoots_IsRejectedWithoutDeleting` で Build 本体の許可外拒否・既存 sentinel の保持を検証し、adapter の `ValidateTarget` と `Build` の両方がゼロであることも検査する。新しい同種のテストは重ねない。`OneStarMaker.Tests.BuildContent.ContentRevisionGateTests` 全件で同一 path の別表記と lease の解放を照合する。`SampleGame.Tests.Editor.Build.PlayHostBoundaryTests`、FT の `PlayEntryFixture.Tests.PublicPlayEntryTests`、検査10と実属性も必須。 |
| AC5/6 | 実機 F1/F2。FT で `PlayEntryFixture.Tests.PublicPlayEntryTests` は public-only の登録と Ready の読取、`OneStarMaker.Tests.Editor.Play.PlayFixtureOverlayConnectionTests` は `WholeBasePlansLocalEdits` / `UnitBasePlansLocalEdits` を実行。fixture 自身の二 assembly と test assembly に friend は不要。 |
| AC7 | 下記既存63クラス、`SampleGame.Tests.Editor.Build.PlayHostBindingTests.BuiltConflictsUseCapturedHostPrefix`（Built 三経路）、`SampleGame.Tests.Editor.Build.VerifyPlaySequenceTests.StopsBeforeBridgeIfAcceptedHostIsUnavailableOrChanged`（Verify と受領の両方）。Editor は idle のまま、install 後の host read を NotReady または別の Ready に変更し、bridge・Play を一度も呼ばない。同じ Ready が残る対照は各一回。Editor の compile/import flag だけを変えたテストで代えない。実機 R1/R2、SG。 |

### 固定 base から維持するテスト集合

`unity/Assets/SampleGame/Tests/Editor/Build` の fixture は、partial をまとめて67クラス。通常 leaf を持つ63クラスは全件必須。旧 namespace が `OneStarMaker.Tests.Editor.Build` のクラスもこのフォルダでは `SampleGame.Tests.Editor` assembly に属する。名前空間だけを根拠に移動しない。

次の51クラスの完全名は `SampleGame.Tests.Editor.Build.` と表中のクラス名を結合する。

| 系統 | クラス |
|---|---|
| 取得・保持・pin・cache | `CacheWindowTests`、`ContentAcquireLauncherTests`、`ContentAcquireOutcomesTests`、`ContentAcquireRequestsTests`、`ContentBaseSelectionTests`、`ContentDeliveryPlayBridgeTests`、`ContentDeliverySettingsTests`、`ContentPinFileTests`、`ContentRetentionHostTests`、`ContentUnitAcquireStepTests`、`MainThreadInstallTrackerTests` |
| Play の押下・状態・ホスト | `PlayEntryAcquisitionTransactionTests`、`PlayEntryBuildRecoveryTests`、`PlayEntryCandidatesTests`、`PlayEntryDecisionTests`、`PlayEntryLocalEditsDecisionTests`、`PlayEntryLocalEditsTransactionTests`、`PlayEntryMenuRootTests`、`PlayEntryOverlayRecordTests`、`PlayEntryOverlayTests`、`PlayEntryRecordTests`、`PlayEntryTransactionTests`、`PlayEntryUnitCandidatesTests`、`PlayEntryUnitTransactionTests`、`PlayHostAccessTests`、`PlayHostBindingTests`、`PlayHostBoundaryTests`、`PlayHostMenuTests`、`PlayRefusalCatalogTests`、`PlayStateGameViewTests`、`PlayStateRowsTests`、`PlayStateViewTests`、`PurposeLaunchSettingsTests` |
| Player | `PlayablePlayerLocatorTests`、`PlayerBaseInstallTests`、`PlayerBuildKindDefinesTests`、`PlayerCompatibilityTests`、`PlayerInputFilesTests`、`PlayerOverlayLaunchTests`、`PlayerOverlayStartupObserverTests` |
| 受領・公開・ゲーム Build | `AttachedAssetDeclarationTests`、`PlayPreparationTests`、`PublishedDirectoryReceiveTests`、`PublishedOriginAcquireIntegrationTests`、`SampleGameBuildPurposesTests`、`SampleGameContentBatchTests`、`SampleGameUnitLayoutTests`、`SampleGameUnitReleaseBatchTests`、`SeasonSceneTagPolicyTests`、`VerifyPlayOriginHeadTests`、`VerifyPlaySequenceTests` |

次の12クラスの完全名は `OneStarMaker.Tests.Editor.Build.` とクラス名を結合する。共通 Build の出力境界と SampleGame の接続が影響を受けるため、通常の統合テストも含む。

`AttachedAssetDirectoryIntegrationTests`、`Bs4FixtureComposerTests`、`BuildContentDirectoryIntegrationTests`、`ContentInstallTestOperationTests`、`DirectoryCellReleaseRetryTests`、`EditorSnapshotCandidateIntegrationTests`、`OverlayFromLocalEditsIntegrationTests`、`OverlayRegistrationIntegrationTests`、`PlayerBuildIntegrationPolicyTests`、`PurposeBuildIndexIntegrationTests`、`RegisteredDirectoryRouteIntegrationTests`、`SampleGameBootstrapContentComposerTests`。

除外する4クラスは全 leaf が既存の `Explicit`。全件コンパイルし、名前と driver を保持する。

- `SampleGame.Tests.Editor.Build.PlayerOverlayEndToEndTests`、`SampleGame.Tests.Editor.Build.PlayerUnitEndToEndTests`、`OneStarMaker.Tests.Editor.Build.PlayerKindEndToEndTests`。実 Player は D-1 の追加検証の対象外。Player の指紋、候補、観測、拒否、起動前連携は通常クラスで検証する。
- `OneStarMaker.Tests.Editor.Build.OverlayFromLocalEditsR8Tests`。専用の import 条件を作る既存 scenario。今回は二種類の base の計画を FT、既存 SampleGame の上書き入場を SG、Build 組の出力と登録を通常の overlay 統合で検査する。

### 旧配置・旧条件を直接検査する leaf の置換

以下はすべて名前空間 `SampleGame.Tests.Editor.Build`。対応表に示す8 method の検査対象または条件を更新する。改名は転送型の検査1件だけ。他の method は名前と入力ケースを維持し、残る assertion をそれぞれ保存する。

| 固定 base の leaf | 移設後に Passed が必要な検査 |
|---|---|
| `PlayHostBoundaryTests.TheTemporaryFriend_IsUsedOnlyForTheTwoLogMarkers` | `PlayHostBoundaryTests.TemporaryFriendAndRuntimeLogForwarderAreAbsent` に置換。製品ソースと実 assembly で `RuntimeLogMarkers` が消え、Editor に SampleGame の製品用 friend が無いことを確認する。許可される二つの test friend は §3 と照合。移設した `PlayEntryRecord` は Runtime の定数を使い、既存 record テストは受け取るログの形式と照合結果を守る。 |
| `PlayHostBoundaryTests.EveryFileIsClassified_AndTheMechanismHasNoHostValues` | Framework `Scripts/Editor/Play` 配下（`Player` を含む）、SampleGame `DependOnAll/Editor/Build`、別置きの Runtime の描画 adapter を §3・§4 の役割と照合する。各 root の実ファイル集合と分類の期待が一致し、未分類・二重分類・旧側の機構の写しがあれば失敗。移設先の全機構と既存 `BootstrapComposer` の host 型・固定値の検査を維持する。型解決の許容は §4 の provider 型の生成と Test Runner の既知型の取得に絞る。関係する両製品フォルダの `.cs` からコメント・文字列を除いた code で `RequireDefault` の定義・呼出しがゼロであることを確認する。C の構造レビューでは押下後の登録読取が §4 の再確認に限られることも照合する。 |
| `PlayHostMenuTests.SelectedPurpose_BuildMenus_AreKept` | `SampleGameContentBuild` の assembly に宣言別と Player 用の既存7つの Build menu、`PlayEntryWindow` の assembly に `OneStarMaker/Play Entry` を確認。廃止した宣言別 Play As / Verify Play の menu がどちらの assembly にも無いことを確認する。 |
| `PlayStateRowsTests.DisplaysDrawOnlyFromRows` | Framework Editor の `PlayEntryWindow`・`PlayStateGameView`・`PlayStateReader` と Runtime の `PlayStateGameViewGui` を読む。表示は共有 row を使い、窓・描画側は生 record や設定を読み直さない。Runtime adapter は `UNITY_EDITOR` で限定し、`UnityEditor` と状態読み込みを持たない。reader は直接 store を操作しない。 |
| `PlayStateGameViewTests.OneDrawerAndNoStartupFailure` | 移設後の Editor と Runtime の2 file を読んで GUILayout の不使用を確かめる。重複生成、reload 後の再接続、退出時の解除、描画失敗で起動 record が壊れない実行時 assertion を全て保持する。 |
| `PlayRefusalCatalogTests.RefusalsAreTypedAndUnexpectedOnlyInCatch` | 型の検査を保持し、`PlayRefusal.cs` 自身を除いて Framework の Play（Player サブフォルダも含む）と SampleGame 側に残る Build の製品 `.cs` を走査する。両方が存在して機構 file を実際に走査したことも assert し、`Unexpected` を catch 外で組み立てた箇所を検出する。 |
| `PurposeLaunchSettingsTests.Menus_PerDeclaration_AreReplacedByThePlayEntryWindow` | 既存4つの menu prefix の各 case について Framework Editor と SampleGame Editor の両 assembly を探索し、廃止 menu が無いことを検査する。 |
| `PlayEntryDecisionTests.Row1_TestRunnerScene_PassesThrough_EvenWhenADirectoryPlayWouldBeRejected` | 入口 adapter が実際の Test Runner controller を確認した Scene のみを runner として渡す。同じ `InitTestScene` prefix の通常 Scene では directory-only と再利用 Scene の競合を拒否し、実 runner だけが既存の理由付き素通しになる対照をこの leaf で確認する。実 controller の開始時点は F1 でも観測する。 |

- 実行系は C の独立実行担当。短い Harness checkout で `pwsh tools/s5d2-play-entry.ps1 -RunId <id> -Commit <GO SHA> [-Only <case>]`。新規 driver は F0/F1/F2、非 SampleGame の限定 EditMode を走らせる FT、SampleGame 共存の GT、短い compile smoke を持つ。FT では `Invoke-ScenarioTests -WithGraphics` に AC4/AC6 の fixture 集合を渡し、GT と分ける。既存 `tools/s5a-play-record.ps1 -CheckHostEntry -CheckStateView` は R1/R2、`tools/s44b8-samplegame-overlay-play.ps1` の Prepare→E1→E5E6→E2E4→Cleanup は SG。各 driver は該当版の原出力を保存し、exit 0 単独は合格にしない。
  - GT は同じ隔離 checkout で Editor を起動して先に `EditorUserBuildSettings.activeBuildTarget` を `StandaloneWindows64` に揃え、切替後の import/compile 完了を待つ。初期 Scene は clean で、`EditorSceneManager.playModeStartScene` は未設定に揃える。必要なら隔離 checkout の clean な Scene を開き、Start Scene を解除する。これら三条件の値を Editor の応答として保存し、自然終了または下記 revision 6 の終了・復旧条件を照合してから同じ checkout の batch テストを開始する。異なる初期状態や Unity の起動間で変化した前提による Ignore は停止して切り分ける。FT の Windows target も同じ方法で確認する。
  - F0/F1/FT: 隔離した同じ fixture の asset と起動 Scene を使い、F0 は登録 attribute がない状態、F1 と FT はある状態で開く。Harness の lease 下で process 起動前に `Invoke-ScenarioCommand` で固定 target の `unity/Assets/SampleGame` と folder meta の tracked 除外を適用し、fixture asset と project settings の差だけを固定 patch で切り替える。対象が登録済み checkout 内で、起動前に SampleGame の file が完全に存在しないことを観測し、残っていれば止める。終了確認・tracked 復元は Harness。compile 成功後に load された assembly 名と fixture の asmdef を採取する。Open Scene → 窓/状態保存の試行 → EnterPlaymode → domain/record/標識の観測 → ExitPlaymode。F0 の新規書込なしは設定・ledger・record・選択・要求・cache の前後で確認。F1 は Domain Reload 無効で二回押し、実 Scene と登録値・record・終了を確認。R1/R2 は reload で旧待ちを閉じ、Domain Reload 有効の実 Play を取る。
  - fixture の固定入力: `AbstractApplicationInitializer` を実装する fixture Runtime、起動用 config、二つのゲーム Scene と SceneResourceMap、Map の Addressables address と Built の logical key、Framework の UICommon Scene とその logical key。観測 marker は既存 `IAssetManagement` と適切な `AssetOwner` で読む。Scene/Map は Editor 操作で作り、fixture 用 EditorBuildSettings、Source 用 Addressables group/profile、Scene GUID と選択対象を適用する。SampleGame の group/Scene 参照が残れば fixture の preflight を失敗とし、F2 は F0/F1 に続ける。通常 checkout は fixture を登録しない。
  - F1 は通常 Scene の `InitTestSceneHarbor` で directory-only の競合を明示的に拒否する対照と、Source で同じ通常 Scene に入場し GameView が今回の読み口を描画する対照を取る。続いて窓のある Editor の Test Runner API から、F1 専用 patch の小さな PlayMode leaf 一件を開始する。開始前に観測をセットし、`ExitingEditMode` と `EnteredPlayMode` で Scene 名・controller 型と assembly・入口と GameView の除外結果を採る。指定 leaf の実行結果と退出を同じ run に含める。A の builtin ソース確認は順序の根拠。実 callback は C の F1 が初回で、観測成立まで F2/SG を始めない。
  - FT は Unity の batch guard をそのまま通し、Play 要求を送らない。公開だけで作った provider を、製品の `PlayHostAccess` が発見・検証したことを fixture の検査で示す。別の `OneStarMaker.Tests.Editor` 側の観測担当が、その同じ host の宣言を `PlayEntryInterceptor` が使う内部 port factory に渡す。実 base の通常 receipt または単位 index/receipt と固定の編集済み入力を使い、製品 port の `Prepare` → `Plan` だけを実行して結果を採る。factory の選択・準備・planner が spy に置き換わる経路は使わない。観測担当は既存 Framework test friend だけを使い、fixture provider と fixture test assembly の非 friend 性を変えない。
  - `PlayEntryFixture.Tests.PublicPlayEntryTests` と `OneStarMaker.Tests.Editor.Play.PlayFixtureOverlayConnectionTests` のソースと fixture 用 test asmdef は、FT が隔離 checkout へ当てる専用の固定 patch に収録する。後者のソースは patch の適用時に既存 Framework test asmdef の下へ置く。通常 checkout には両クラスのコンパイル対象 file を置かず、空 filter の全 EditMode にも登録されない。FT では公開登録が fixture の `harbor` を返し、SampleGame の assembly が無いことを確認し、期待する両クラスと case を XML で必須にする。
  - F2: 別の fixture checkout/case の空 cache と許可済みの専用成果物 root で public d1 の準備から一回だけ Full build/publish。publish に入れた marker と、Play 時の source marker の差を固定する。取得 receipt と manifest から期待する identity/revision/digest/path を導く。Built の実ロードの直後、同じ Unity process の Editor probe で公開 `ContentCacheStore.Observe()` を読み、`Available` の観測の `Entries` から `Use=Registered` の entry の `RevisionRoot/content` と revision/digest を採る。Runtime の `wired=true`、実ロードの marker、公開読み口と record を別々に採る。予定の環境変数や receipt の path だけを登録の証拠に使わない。 `Busy` は一時的な欠測として Play が続く間に同 case の期限内で読み直す。退出まで記録し、overlay 計画では既存の小さい fixture data で両 base を構成する。
  - SG: 既存 driver が単位 release を取得元に出し、open scenes の複製の安定/解放、local edits の上書き成立、開始→季節→Result と退出を観測。ドライバ内の namespace/assembly だけ更新し、editor log、record、asset/Scene の観測、取得元の manifest、patch と終了証明を保持する。
  - AC2 の限定ケースは、受理時の状態を保存 → domain 再接続用の状態を復元 → 登録が未採用・未準備・不正のいずれか → 起動ログなしで製品の `EnteredPlayMode` callback → `EnteredEditMode` callback の順を固定する。`MarkEnteredPlay` の実入場時刻と一回の終了、次の操作への所有の持ち越しがないことを確認する。観測は、先行ログで `EnteredPlay` になった場合と区別する。実 reload 自体は R1/R2、Domain Reload 無効の連続押下は F1 と分けて観測する。
  - 依頼の対照は `ContentAcquireRequestsTests` の製品 processor の同じ tick で取る。`requestId` と `operationId` が一致する待ちは非 Ready でも結果を一回回収し、待ちの無い `.processing` は非 Ready で rename/delete/claim が全てゼロ。同じ孤立 file を Ready にして初めて従来どおり戻して再処理する。F0 に対応記録の無い既存 `.processing` を置き、前後の名前と bytes も保存する。
  - 公開取消の限定ケースは、取得 A が終了して B が開始した後に A の ID で取消し、B の取消がゼロ。次に B の ID で取消し、その同じ ID の二度目の呼出しも含めて B の実取消は一回。受理済みの B は状態を非 Ready にした対照でも終了できる。
  - F2 と B の短い `Smoke` でも、case ごとの復元を前提に同じ SampleGame 除外、fixture patch、compile 後の assembly 観測を毎回適用する。B の動作確認は `-Only Smoke` で通常の Unity Play 押下と窓の状態読みを一回。実 Test Runner は C の F1 で初回。Build を要する F2、SG、Unity Test は C。未知は SampleGame を外した project の compile/初回ロード/fixture build。A 時点で Harness の同型の Windows 既存運用を静的確認し、現在開いている接続は確認できなかった。新規 fixture の初回 Build/採取は C が F0/F1 → F2 の順で確認。不成立時は配線不備と未対応の検証基盤を分け、fixture 配線を直すか §2 の分割とする。
- 高コスト証拠: F0/F1/F2 は同一 head の 1 run、上限50分（F2 の Build/publish/install は1回、25分まで）。R1/R2 は1 run、20分。FT は1 run、25分。GT は既存63クラス、直接テスト2クラス、追加4クラスを描画ありで1 run、Editor の前処理を含め55分。旧 [S5-b #301](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/301) の全 EditMode 48分47秒、[S5-c2 #368](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368) の限定45クラス903 Passed、[S5-d1 #379](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/379) の限定10クラス122 Passed を規模の対照とした計画値。新しい固定 base に含まれる `DirectoryCellReleaseRetryTests` には [K3 の判定記録](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/382) に2件53秒の実績がある。今回の GT の所要は未測定。SG の単位 publish と2 Play は1 run、180分（既存単位 release は120分、残りは二度の Editor 起動と観測）。判定初回の合計は330分。下記の GT 比較が発動する場合は各版15分を1回ずつ追加し、GT 系85分・合計360分とする。凍結時の上限は §0 に記録した。起動前に同条件の実績と累積を現行 flow で照合する。
- 保存: driver の `driver.jsonl`、`base/` と `evidence/`、終了ログと Unity XML、固定入力、offline の実行出力を対象 SHA に結び、既存 Artifact Storage で C/C′ へ取得案内。blind 側は所見を入れない。未保存は未保存と記録する。判定 C の照合 script は無し。AC 表の有限事例を原出力で照合する。
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/contract-audit.tests.ps1`、`pwsh tools/docs-audit.ps1`、必要な scenario の dry-run。offline .NET の証拠は該当なし。全回帰ゲートは流さない（[flow.md の現行既定](../../.agents/skills/osm-workflow/references/flow.md#全回帰ゲート)）。誤った実装の別 patch run は無し。人間の目視・美観判定は無し。
- A0/A1 主担当: Codex / OpenAI。高リスクなので C′ のレビューと証拠監査には Phase A / B / C 未関与の担当を予約し、実行担当の割付時に系列・所在と取得可能性を記録する。

### 判定 C の証拠と三つの結果

判定表の各行について、期待値、観測、原本内の位置、結果と理由を記録する。最初に固定 head、case と試行、適用した fixture、対象 process、開始・終了、runner と原本の整合を照合する。テストは対象 leaf が実行されていることと、step と XML の対象版・結果を照合する。実機は同じ押下・取得・取引の ID または連続した開始／終了の記録で結ぶ。コマンドの成功は操作の成立、表示は報告内容、runtime の事実は別の原観測として読む。

| 条件 | 成功を示す観測と期待値の出所 | 失敗の例 | 未確認の例 |
|---|---|---|---|
| AC1 | F0 の実入場と前後比較、GT の実入口と副作用カウンタ、F1 の通常 Scene／実 Runner の対照。未採用の期待は provider の無い固定 fixture、採用時の拒否は指定した不正入力から決める。 | 未採用で Cancel・設定書込・既存依頼の rename が発生。名前だけで通常 Scene の安全検査または GameView が飛ばされる。 | callback まで到達した記録や比較前の snapshot が無い。F1 で Runner を開始できず controller を観測できない。 |
| AC2 | GT の待ち・予約・lease の取得数と解放数、処理中 file の対照、旧押下の入退出、R1/R2 と F1 の各 Play の開始・終了。開始を一回観測して初めて、同じ ID の一回の解放を成立と読む。 | 成立を確認した lease が残る、または同じ受理を二度解放する。古い ID が別の取得を止める。 | そもそも対象を受理した証拠が無い。Play 前の起動ログだけで入場 callback を読み替える。 |
| AC3 | 保存した A→B→A の前後の generation、確認対象 ID、同じ試行の store 呼出数と bytes、最新確認の正の対照。窓と公開側、閉窓・reload 後の completion を区別する。 | 古い確認で store を呼ぶ。旧 completion が新しい表示に届く。 | 保存 B の成立、確認対象、store の呼出を数える位置のいずれかが欠ける。何も呼べない故障で両方ゼロになる。 |
| AC4 | 検査10、base と比較した asmdef graph、実 assembly 属性と fixture compile、GT の Build/Verify の許可内外・境界別の結果と副作用カウンタ。期待する edge・friend は §3 の一覧。 | 予定外の edge/friend が実在。許可外で Build や publish を呼ぶ。許可内の対照まで無条件で拒否する。 | audit の対象版が違う、fixture の compile が途中、または junction の準備を確認できず境界を通っていない。 |
| AC5 | F1/F2 の実ロード marker、Scene、公開状態と record、F2 の Runtime wiring と `Registered` の実 path。期待値は fixture が用意した異なる内容、publish manifest と取得 receipt から導く。 | Built が Source 側の marker を読む、公開 record が実ロードと違う、別の path が登録される。 | 設定と record だけが一致し、実ロードや登録を採れていない。`Busy` しか取れず path が読めない。 |
| AC6 | FT の public provider の実発見と製品 port factory の通常/単位両方の計画。fixture の編集入力・独立した base receipt または index と比較し、root・要求・Scene key・identity・単位集合を照合する。 | 片方で違う base の計画を作る、編集済みの必須 root が欠ける。 | 片方の overload を通った計画の原本が無い。公開 provider を通さず代替入力でだけ成功した。 |
| AC7 | GT の固定母集団、R1/R2、SG の E5/E6 と E2/E3/E4 で、SampleGame の四経路と退出、開始→季節→Result、既存の取得・Verify・Player の条件を照合する。期待は固定 base のテストと置換表、SG が組む既定要求と patch。 | 必須の経路や運用の assertion が落ち、今回の変更で破れたことを確認できる。SG で期待と異なる Scene/終了を観測。 | XML の対象 leaf が欠ける、SG が退出や Result より前に中断する、既知に似た失敗の原因・影響を区別できない。 |

実行記録に `Failed` があれば、その実行は失敗として残す。原本で受け入れ条件の反例を確認できれば条件も失敗。原本が不足する、入力に到達していない、矛盾を切り分けられない場合は条件を未確認とする。対象 leaf の消失がフィルタ漏れなら未確認、凍結した検査の無断削除を差分で確認できれば失敗。必須条件に失敗があれば NO-GO の理由に記録し、ほかの条件の未確認もそのまま残す。反例が無くても必須条件が未確認の間は GO を出さない。採否には AC ごとの結果、欠けた証拠、解消する担当を記録する。終了停滞で強制終了した実行から判定 C の証拠を採れるのは、下記の revision 6 の例外を満たす場合に限る。

**GT の既知失敗の切り分け。** [上位 program の BuildSystem 側の入力](PLAY_CONTENT_RESOLUTION_PROGRAM.md#s4-5-の残りの進め方) に記載の `Directory.Move` の Access denied、360秒 Timeout、`bee_backend.exe` の `0xC0000005` は別の事例として扱う。GT の前処理から終了まで専用時間を取り、他の Unity・Player・Build と待ち行列を照会して先行処理の終了を待つ。人間所有の Editor は停止しない。判定は、実行基盤が成立し該当する失敗 leaf と原ログが得られてから行う。

- 過去の事例のいずれかに合う失敗で、AC を直接破ったと分かるものを除き、失敗したクラスの集合だけを base と GO 候補 head で同じ設定・同じ filter にして各1回比較する。GT の原結果は保存したまま。単独で緑になっただけの場合は順序・共有状態・並行処理への影響を判定できないので未確認とし、成功へ変更しない。
- [既知の失敗の受容](../../.agents/skills/osm-workflow/references/flow.md#取り直しと既知の失敗の受容) の四条件をすべて満たし、各 AC の必須観測を独立に満たした場合だけ、非退行の扱いに理由付きで「既知失敗を受容」と記録する。該当実行の Failed は保持する。signature・起動条件・悪化有無を説明できない時は未確認。今回の欠陥を確認した時は失敗として B へ戻す。

### 第5巡 判定 C の終了 stall 例外（revision 6）

第5巡の新規判定 C の F0/F1/F2、R1/R2、FT、GT、SG と、それらの前処理 Editor に適用する owner 承認例外。revision 4 §5 と [Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) の自然終了に関する証拠採否を、この一巡に限って置き換える。通常は保持 handle の signal と実 exit 0 で自然終了を確認する。例外は次の必須確認を終え、終了処理だけの停滞を原本で確認した場合に使う。

| 工程 | 終了要求までに成立していること |
|---|---|
| F0 | 固定の未採用 fixture、実 Play と退出、窓0、設定・record・ledger・選択・要求・cache の前後不変。 |
| F1 | 固定の採用 fixture、通常 Scene の拒否、Source の連続2押下と描画・退出、実 Runner の2 callback と指定 leaf・suite の Passed、Runner の Play 退出。 |
| F2 | 同じ押下の Built marker とロード済み Scene、公開状態・record、Runtime wiring、publish manifest・全取得 receipt・実登録 path の照合、Play 退出。 |
| R1/R2 | 同じ Editor の R1/R2 で §5 の実 Play と旧待ちの回収を確認し、R2 の Play 退出、変更した設定の復元確認まで保存。 |
| FT・GT の前処理 Editor | FT は fixture の準備・コンパイルと固定入力、GT は Windows target・clean な初期 Scene・Start Scene 未指定と import/compile 完了を原応答で確認。各 Editor の終了と lock 解放を確認してから、同じ準備済み checkout の batch へ進む。前処理に続いて FT・GT の batch の証拠も取る。 |
| FT・GT の描画あり batch | 固定 head・起動条件の一致、FT の必須2クラスと入力、GT の69クラスと入力、必須 leaf 全件 Passed。停止前に閉じた XML の root が Passed で、failed・skipped・inconclusive は各0。停止後は runner 自体が終了し、stdout の marker が指す当該 step が `passed`・exit 0、compile error や他の failure がなく、設定・XML・原ログが一致。GT の既知失敗の限定比較は既存条件で判断。 |
| SG E1 | 今回の release log の成功、今回の `last-unit-result.json` の exit 0 と `Released`、配信 head・`revision.json`・全単位の transport manifest が揃い、revision、単位 identity と digest が一致。完了の後も当該 process が残留し、log が進まない。 |
| SG E5E6・E2E4 | E5 の Built + open scenes と複製、E2/E3 の Built + local edits の上書きと開始→季節→Result、両 Editor の Play 退出と各 case の原観測。最終 Cleanup と checkout/設定の復元も確認する。 |

- RunId、case、試行、SHA、対象 PID・親・作成時刻・project・原ログを結び、必須処理の完了、終了要求と待機、停滞、停止確認までを保存する。承認済みの SG E1 に限り、publish 完了と終了だけの停滞を確認できれば120分の driver 期限を待たずに止めてよい。ログの release 成功を確認してから今回の確定した配信成果物と結果を読み、前回の結果や書込途中のファイルを使わない。完了が不明な場合は driver の期限に従う。
- 停止は [Harness README の CIM と所有確認](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) に従う。外部停止を行った時は、時刻、PID、project、作成時刻、親、観測した停滞と完了の根拠を当該試行の別記録に保全する。外部停止では `driver.jsonl` に `forced=false`・exit 0 が残りうる。停止を自然終了に読み替えず、raw の case 結果・隔離も保持する。process と子の終了、project lock 解放、必要な `release` と checkout の復元を確認してから残りへ進む。
- Play や publish の途中、XML 完成前、製品・テストの反例、別原因の異常、必須観測や停止来歴の不足は従来の失敗・未確認で扱う。続行判断が必要なら後続の高コスト実行を始めず owner に返す。停滞だけを理由とした再実行や dump の追加は行わない。過去の判定、回数・予算、全回帰ゲート、証拠監査にはこの例外を遡及しない。

### 5.1 A2 の独立レビューと A3 の採否

- A2 の固定入力: 当時の base `194fe7873fe549f0e4b81c8222961e34cbbf3a54`、A1 HANDOFF SHA-256 `36a0553567ca52f7e294a3a95b71602bdcb4b8f875a80701fd4cff868fe6ef36`。アーキテクチャは別 Codex / OpenAI session で clean detached base と copy を照合。目的レビューは原文 2 欄だけ（SHA-256 `bcf6b0a9130c7b265cb1d741b6a89ff924e5578adb93dfebc36b52538eaa04ed`）を別 Codex session に渡した。初回の担当は他資料も参照したため件数から除き、原文だけを読んだ未関与の担当の結果を採用。代替構成は A0 revision 1 のみを別 Codex session に渡した。各所見の相互共有は無し。同じ系列による共通の見落としはありうる。
- A3 統合担当: Codex / OpenAI。以下は固定入力に対する指摘の採否。既存の目的・利用者の文言は同じ。

| 観点と指摘 | 採否と反映 |
|---|---|
| 目的: 一度の宣言で通常の Play を使い、設定不足の理由、予定と実観測、失敗の段を同じ読み口で知る | 採用。§1、AC1/5。Ready の通常操作では毎回の入力不要。入口未採用は S5 の既存契約に従い Unity Play、採用済みの宣言欠落・不正は理由付きで停止。 |
| 目的: 独自ランチャー、常時の指定・確認、暗黙の設定更新、追加ダッシュボード | 不採用。既存の窓・操作以外を追加する必要はない。既存経路が必要とする任意の選択・明示確認は保つ。 |
| 代替構成: 採用宣言を先に発見する pull 型、旧押下の所有、cache generation、新しい承認の対照と実ロード | 採用。§2〜§5。初期化順に依る push 型と新しい登録 asset は、同じ目的に追加の状態・操作が要るため不採用。 |
| 建築 1/5: assembly の完全性、NotReady 後の回収、受理済みの終了と orphan を区別 | 採用。I1〜I4/AC1/AC2、§3/§4。R1 は合成 record の閉じ、待ち・予約・lease の所有/解放は限定テストに割り当てる。 |
| 建築 2: GameView の AddComponent と三つの probe が SampleGame 境界を跨ぐ | 採用。Runtime の editor 限定描画 adapter と、公共の読み口または隔離 patch に置く verification probe を §3 に配置。 |
| 建築 3/7: 通常 run との登録衝突、fixture の project settings/Runtime/Map、既存混合テストの接続 | 採用。FT を隔離し、fixture の初期状態と source/Build の起動入力を §5 に明記。混合 assertion の移し先は §4。 |
| 建築 4/6: Verify の出力境界、公開 API の許容リストと cache worker の所有 | 採用。AC3/4 の失敗経路、§3/§4 の公開境界と適用前確認へ追加。 |
| 建築の差分再確認: batch の FT、F2 と B smoke の初期状態、Scene 名での Test Runner 誤判定、出力 root の junction | 採用。§5 の FT は public-only 登録を使い、既存 Framework test friend が実押下と同じ port factory の `Prepare` と `Plan` を観測する。F2 と smoke にも同じ fixture 構成を適用。AC1 に通常 Scene と実 Runner の対照、AC4 に物理宛先の拒否を追加。 |

- 外部計画レビュー 1 巡目: [Draft PR #383](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383)、head `893cc824dfe14b3628dc5d5ff468797c41b960ce`、別 Codex / OpenAI session。

| 外部指摘 | 採否と反映 |
|---|---|
| AC2 の R1/R2/F1 はいずれも非 Ready の旧押下の入場 callback を観測しない | 採用。実入場を通知する限定 callback テストと実 reload の各担当を §5 で特定した。 |
| B の動作確認と C の実 Test Runner 初回が同じ F1 を指す | 採用。B は `-Only Smoke` の通常押下、C は F1 で実 Test Runner を検証する。 |
| 未採用の孤立依頼と所有済み依頼の区別を判定で見られない | 採用。F0 の `.processing` の在否と bytes、本体の各状態での待ち回収と orphan の対照を追加。 |
| root が正規でも直下の `transport` が junction なら provider を先に動かせる | 採用。既知の publish 親まで provider/reuse 前に検査し、動的宛先は書込直前に再検査する。 |
| 公開取消が古い operation ID で新たな取得に届くかが曖昧 | 採用。現在の受理済み ID だけが対象、登録状態を読んで既存の取消を止めないことを §4 に明記。 |
| 全回帰ゲートの指定 | 固定 base の現行規則を照合し、レビュー担当が撤回。計画どおり流さない。 |

1 巡目の反映は、A2 で採った所有・出力境界の判定時点を明確にし、それを観測する事例を追加する。目的、依存、公開責務の配置は同じため、影響する確認は外部の差分レビューで行う。

- 外部計画レビュー 2 巡目: head `af1d9baef01a26e20d57378fbd1201d744149f1b` の修正差分を同じ担当が確認。前巡の阻害 4 件は解消。取得取消の公開契約を確認し、修正差分に新しい阻害は見つからなかった。凍結判断は owner に引き渡す。

- 追加の外部計画レビュー（Claude Code、head `c630032320138457db7b5bfd152de6ba23060751`）の6件を revision 2 に反映。目的・利用者の文言は維持した。変わるアーキテクチャ観点（test friend、discovery 状態、Verify の適用前再確認）と、判定の集合を修正差分の確認対象とする。

| 追加指摘 | 採否と反映 |
|---|---|
| [P1 既存テストの判定漏れ](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5085327524) | 採用。指摘の22クラスを含む通常62クラスを固定 base から全件列挙。既存 Explicit のみ4クラスはコンパイルを保持し、実行対象から外す理由を記録した。限定 run の上限を25分から55分、初回合計を300分から330分へ改めた。 |
| [P1 未採用と compile/import の優先順](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5085327533) | 採用。確定した未採用を先に返す。現在の domain を全件確認する前の一時停止は設定・record・自動開窓を伴わない。確定済みと未確定の対照を AC1 の必須テストにした。 |
| [P1 混合統合テストの配置](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5085327541) | 採用。19本の候補と依存の行き先を §4 に固定した。Build 各 assembly の既存例にならい、既存のゲームテスト assembly 一つにだけ Editor の test friend を追加。製品と fixture は公開境界を使う。 |
| [P2 テスト asmdef の Foundation 参照](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5085327549) | 依存の懸念を採用。実装の配置を改め、`PlayEntryUnitTransactionTests` を Foundation 参照がある既存 SampleGame test assembly に残す。追加 edge は不要。 |
| [P2 公開取消と出力境界のテスト名](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5085327557) | 採用。AC2/4 で class と method を固定。古い取得 ID、外向き junction、許可内対照、動的宛先を判定する。 |
| [P2 S5-b からの移送2件](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5085327567) | 両方採用。Built 三経路の接頭辞と、Verify/受領の bridge 直前の Ready 再確認を §4 と AC7 に反映した。 |

アーキテクチャの差分確認では、固定 base の66クラスと照合し、test friend の限定と実際の asmdef 参照を確認した。判定で既存テストを Ignore にしうる Windows target、初期 Scene、Start Scene の前提を GT に追加した。Verify の否定例は Editor 自体が idle のまま host 状態だけを変え、既存の Editor 状態確認だけでは通過できないようにした。

- 外部差分レビュー（Claude Code、head `fa68ba3cde4fe5365a655298611dbea9c2050f77`）は前回6件の解消を確認。追加3件を revision 3 に反映した。目的、製品の配置、asmdef、判定の時間上限は同じ。新しいアーキテクチャゲートは設けず、固定 base の method と比較して検査の置換・隔離条件を照合した。

| 追加指摘 | 採否と反映 |
|---|---|
| [P1 旧配置を要求する leaf](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5085596079) | 採用。指摘された7 method に、固定 base で確認した Test Runner 判定1 method を加えて旧→新を明記した。固定 base に置換表を当てた母集団を使い、他は従来どおり全件照合する。 |
| [P2 factory 欠落と宣言零件](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5085596088) | 採用。内部テスト入力の `null` は採用済みの factory 欠落を表し Invalid。正常に探索した宣言零件だけを Unadopted とし、既存の期待値と両立させる。 |
| [P3 fixture 専用テストの隔離](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5085596098) | 採用。既存 Harness の FT 専用 patch で両検査を追加する。通常 checkout に test leaf を登録せず、FT でのみコンパイルと実行を求める。 |

- 外部差分・判定計画レビュー（Claude Code、head `f88e4516fa23ee771cef51d59d0a8471cc32bdf0`）は前回3件の解消を確認した。今回分を revision 4 に反映し、主担当が固定 base のコードと判定の読みを再照合した。

| 指摘 | 採否と反映 |
|---|---|
| [P1 上位計画の着手順](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5085873549) | owner は S5-d2 先行を選択。上位 program に S5-d2 Phase D → 移設先で d → e の決定を記録。マージ済みの #354 と #378 を取り込んだ base で差分を照合した。 |
| [P2 製品 asmdef の4 edge](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5085873574) | 採用。4本の完全名と許容差分を責務マップと AC4 の判定に記載した。 |
| [P2 直接テストの不足](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5085873589) | 採用。Framework の2クラスを GT に追加。Build の root 拒否には既存の直接 leaf があったため、それに `ValidateTarget` 呼出しゼロを足す。 |
| [P2 既知失敗と GT の扱い](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5085873601) | 採用。専用時間と、条件付きで base/head 各一回の比較を計画した。再実行の緑だけでは受容せず、生の失敗と条件の判定を分ける。 |
| [P2 実 Test Runner と GameView](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5085873608) | adapter の共有と通常 Scene の対照を採用。同梱ソースで controller の型・assembly・Play 要求前の作成順を確認。実 callback の観測は未実施で、実テストは C の F1 を先行する。ソースの確認だけで実行時成功としない。 |
| [P2 AC1/AC2 の test 名](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5085873620) | 採用。探索の各分岐、idle の遷移、受理済み資源、孤立 file の対照を完全名で割り当てた。 |
| [P3 無引数 fallback](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5085873627) | 採用。既存の構造テストに定義・呼出しゼロの検査を置き、構造レビューで捕捉 host を現在値で補っていないことも確かめる。 |

主担当は判定表を合成した10例に適用した。実ロードと登録 path の一致、Source fallback、必須 assertion の失敗、通常 Scene の表示抑止、record だけの一致、単位の計画欠落、必須 leaf 欠落、強制終了、別 head、Runner の未観測を区別できた。これは判定の読み方の点検で、Unity を起動した取得でも実装の合否でもない。Built の実 path は同じ process の `ContentCacheStore.Observe` が登録 path の一致と identity だけの競合を区別することを、`ContentRevisionGate.Observe` まで読んで確認した。F1 の実 callback、F2 での観測採取、GT の所要は未確認。

凍結前に base を `1197963c` へ進め、新たに入った通常テスト2件を §5 の既存全件の規則に従って列挙した。`RegisteredDirectoryRouteIntegrationTests` の変更は新しいテストが使う helper 3個の可視性変更。目的・利用者、責務配置、合否の規則、検証予算を維持したため A2 は再実施しない。

## 6. Phase B 実装結果

- 実装: Play、取得、cache、Verify、Player 観測の Editor 機構を `OneStarMaker.Editor` の Play 配下へ移設した。GameView 用 MonoBehaviour は Runtime に置き、`UNITY_EDITOR` で限定した。SampleGame は公開 provider に宣言、起動設定、build 関数と Player 互換パラメータを渡す。登録の discovery、押下時の host の固定、受理済み処理の再接続と終了、cache 確認の世代検証、Build 出力境界の事前確認を実装した。既存の Batch 入口と記録を接続し、製品用 friend と Runtime log の転送を整理した。
- 検証配線: audit 検査10に Editor の friend 検査と offline fixture を追加した。既存テストの移設に伴う参照を調整し、Framework の追加テストと、SampleGame を除外する Harness の Smoke / F0 / F1 / F2 / FT、共存の GT を実装した。公開 provider と実 overlay port を使う専用テストのソースは FT patch に置いた。
- HANDOFF との差: なし。B 適応として、fixture の設定 JSON を宣言が読む Addressables アドレスに登録し、case 終了後に Harness 管理の設定を復元するようにした。既存テストの拒否の型参照は、移設した overlay の拒否型へ合わせた。設計、受け入れ条件、§5 の判定順序は凍結版を維持した。
- `contract-audit.ps1`: exit 0、対象 C# 1,213、エラー 0、警告 0。検査8は `applicable=False`。検査10を含む。audit の offline fixture は48件。docs-audit は exit 0、エラー 0、他の HANDOFF に既存の警告7件。F0 / F1 / F2 / FT / GT の dry-run は exit 0。
- コンパイル: Unity 6000.6.9f1 の Bee 応答ファイルと同梱 Roslyn を使い、最終 C# の Runtime、Build.Content、Framework Editor、SampleGame 製品 Editor、Framework と SampleGame の Editor テスト assembly 計6件をコンパイルし、各 exit 0 を確認した。指定 worktree での通常 Editor 起動はベンダー同梱 DLL の長いパスで import エラーになった。短い Harness checkout では SampleGame を除外した fixture を Unity がコンパイル・ロードし、下記の実 Play に進んだ。SampleGame 共存の通常 Editor import は未確認。
- 未実行: Unity テスト、Unity Build、Phase C の判定。F0 の前後比較、F1 の実 Test Runner と二回押下、F2 の Built 実ロードと cache 登録、FT、GT、R1/R2、SG の観測は Phase C に引き渡す。
- implementation head commit: `2654e1738b892b7f68964e331b6aa2d20524fbc0`
- Phase B 担当: Codex / OpenAI。

### 動作確認

- 対象 head: `2654e1738b892b7f68964e331b6aa2d20524fbc0`。Unity 6000.6.9f1、Windows、Harness の短い隔離 checkout で Phase B 担当が `pwsh tools/s5d2-play-entry.ps1 -RunId b-smoke-20261229-final -Commit <implementation head> -Only Smoke` を実行した。
- 生の観測: `fixture-initial-state.json` で SampleGame assembly 0 件、host `Ready`、経路 `Source`、開始 Scene `InitTestSceneHarbor`。`smoke-play.json` と Editor log で通常 Play の入場と `source-marker` の実ロード、record の errors / exceptions が各 0。`smoke-window.json` で Play Entry ウィンドウ1件と同じ状態。`smoke-exit.json` で Edit Mode 復帰。`driver.jsonl` で対象 Editor の通常終了、作業ツリーと管理設定の復元を確認した。
- 初回は fixture 設定 JSON の Addressables 登録が欠け、Source 入場後の marker を観測できなかった。fixture を修正し、最終 head で上記を取得した。
- 保存: Phase B result snapshot をローカル固定し、別プロセスで hash を照合して fetch した。取得案内は依頼者の Codex 作業フォルダにある `s5-d2-phase-b-evidence.json`。最終 Smoke の原出力は専用 worktree の `TestResults/scenario/s5d2-play-entry/b-smoke-20261229-final`。次担当自身の取得確認は未実施。
- §5 の B Smoke の未実施条件: なし。

### 差し戻し第1巡

- 対象 head: `1d7753612ceba309ba02278a5cdced05d97ec5a7`。取得ドライバーの移設先接続、固定押下の適用前確認、cache worker の開始境界と公開結果、待ち・予約・lease と Verify 出力のテスト、F0/F1 の観測と F2 の開始条件を修正した。凍結条件と公開境界は維持した。
- 契約検査 exit 0、C# 1,213 件、エラー・警告各 0。audit fixture 48 件成功、docs-audit はエラー 0・警告 8 件（既存 7 件、対象 HANDOFF の harvest 時期の警告 1 件）。Roslyn のオフラインコンパイル 5 件成功。対象 SHA の短い隔離 checkout で Smoke/F0/F1/F2/FT/GT の dry-run が 6 件成功し、Unity 起動 0、隔離 checkout の復元を確認。F2 の開始条件のオフライン対照 6 件成功。
- CI の事象は隔離コピーで再現し、修正後の Scenario driver offline suite 23 件を確認した。Unity 実測は第1巡の差分レビュー後に判定 C で行う。

### 差し戻し第2巡

- 対象 head: `e5e6253a46b6816c76c8de8f1731d58a552d01f6`。公開 cache 操作は確定した書込を `Completed` で返し、その後の観測結果を別に読めるようにした。書込競合と観測だけの失敗を検査する対照を既存 fixture に加えた。
- 対象 head の `git diff --check`、契約検査（C# 1,213 件、エラー・警告各 0）、Roslyn コンパイル 3 件が成功。Unity の実行、追加した EditMode leaf と Build の合否は判定 C で確認する。

### 差し戻し第3巡

- 対象 head: `192a49eb8935d3da07bd6b8146fbaa30956d83c5`。fixture 準備と F2 publish は一度だけ Editor の main thread に送り、その呼出しの開始と終端を保存する。publish は今回の呼出しが返した結果を採る。Runner の PlayMode fixture asmdef は組み込みの TestAssemblies の参照を使う。凍結した必須観測と順序は維持した。
- fixture 操作のオフライン対照、4つの固定 patch の適用と Runner asmdef の照合、契約検査（C# 1,213 件、エラー・警告各 0）を確認した。短い固定 checkout の Smoke/F0/F1/F2/FT/GT の dry-run は6件成功し、Unity 起動は0件。Unity 上の観測と判定は再開後に行う。

### 差し戻し第4巡

- 対象 head: `7d3783ed75e3acd9c03d86d7552bf32ba5cd9248`。F2 の全取得 receipt を短い連番名で保存し、各 revision・manifest digest・登録 path・原本との対応を同じ試行に記録する。修正は検証 driver の1ファイルのみで、実機の受け入れ条件を維持した。
- Harness の実保存関数を通す長い revision と複数行の対照を含む3件、契約検査（C# 1,213 件、エラー・警告各 0）、固定 head の dry-run 6件が成功。Unity の実測は判定 C に残る。

### 差し戻し第5巡

- owner は 2026-12-30 に4巡の上限を超える本巡の修正を承認した。範囲は第4巡の GT / F2 / SG の阻害と、PR #383 の追加実装レビュー。設計、依存、公開 API、所有者、寿命、凍結した §5 の受け入れ条件を維持する。S4-5d・e は対象外。
- 入力は引継ぎ `89c16e31271c16d9a3f9f97b71f165ff308853e4`、第4巡実装 `7d3783ed75e3acd9c03d86d7552bf32ba5cd9248`、公開先端 `9b57ecbeaf3c18de6b9b4a1101a65d32cdb424e0`。第5巡の実装は `44ee935f4a2f2e6afe05f8a4b32475348693ecc5`。第4巡の期待 SHA-256 を指定して fetch し、選択原本449件の hash、GT の XML と step の1,028 leaf、失敗17 leaf の ID、完全名、メッセージ、原ログを照合した。

| 第4巡 GT XML ID | 分類と修正 |
|---|---|
| 4827、4828、4833、4837、4838 | 登録・再入の合成属性が Unity Mono の非 virtual な `AttributeType` で落ちた。属性を構築せず constructor の宣言型を照合し、重複では provider の構築数も検査する。 |
| 6598 | cache の対照。必須欄の欠けた JSON は破損と判定され、budget の修復書込が Completed になった。正しい形の異版を使い、Refused、後続の観測、bytes を引き続き検査する。 |
| 6634 | 取得の test worker が登録を介して `EditorApplication.isUpdating` を読んだ。製品の取得設定と同様に、main thread で取得元 ID を確定して渡す。進捗と次の操作でのリセットを照合する。 |
| 7014、7373 | Scene 対照。未保存 Scene が残る EditMode で Additive 作成が失敗した。Single で作り一時資産に名前を付けて保存し、通常名・controller・判定と表示を検査する。終了時に元の Scene 構成を復元して一時資産を削除する。 |
| 7356 | 製品 overlay 準備。選択が失敗したときに準備結果が残っていたため、検証を通った値だけを後段へ渡す。 |
| 7369 | 再入の対照。凍結した入口は未準備を `PendingHost` として保持する。型付き理由と host・選択が未確定であることを検査する。 |
| 7387 | 製品の表示。観測中の record と一致する active admission を `ExitingPlayMode` で解除し、観測の完了は既存の `EnteredEditMode` で行う。 |
| 7573 | batch の失敗結果。例外詳細に含まれる引数名と JSON の成功用キーを区別し、成功用キーの不在を検査する。 |
| 7623〜7626 | 製品の明示 Verify／受領。未準備・不正の拒否理由を既存の拒否欄にも保存し、後続処理へ進まない。未採用では保存しない。 |

追加実装レビュー [#6550087970](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#pullrequestreview-6550087970) の対象は公開 `9b57ecbeaf3c18de6b9b4a1101a65d32cdb424e0` と実装 `7d3783ed75e3acd9c03d86d7552bf32ba5cd9248`。本文と行コメント6件の採否は第5巡実装 SHA に対応する。

| 指摘 | 採否と根拠 |
|---|---|
| [5090046556](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5090046556)、[5090046563](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5090046563) | 採用。GT 7014 と 7373 で実際に失敗した Scene 作成を上表の手順に変更した。 |
| [5090046575](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5090046575) | 採用。F0 前の専用 checkout のレイアウト保全と既定への設定を下記で固定し、driver も起動前に同梱ファイルとの SHA-256 一致を検査する。窓0の前後比較を維持する。 |
| [5090046593](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5090046593) | 採用。Smoke/F0/F1/F2 の失敗時は元の例外を記録する経路を維持し、Play の退出観測を試みた後で Editor の自然終了を別途確認する。第4巡 F2 の停滞は Play 退出後に発生した。 |
| [5090046604](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5090046604) | 採用。Available かつ実 Registered 行ありを待ち、publish manifest、receipt、登録 path、Runtime wiring、実ロード、同じ press の退出を照合する。全 receipt の短い連番保存と Editor 終了検査を含む。 |
| [5090046615](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5090046615) | 採用。第5巡と新しい時間枠を記録。第4巡の双方の再レビュー原本は `192a49eb` から `7d3783ed` の修正差分を対象とし、§7・§8 と一致した。追加レビューの到着前の PR 状態を更新する。 |
| 本文の Search 起動時索引 | 不採用。任意指摘。第4巡の F 系原本は索引の例外で停止しておらず、既存の比較条件を維持する。 |

- SG は dry-run 側の空配列が PowerShell の出力列挙で null になり、E2E4 に空の patch path が1件渡った。明示的な空配列を維持し、本実行時に Prepare が用意した LF の patch を渡す。F 系、FT、GT、R1/R2、SG の Editor／batch／子 runner へ同じ `-UnityExe` を指定できる。
- Harness の変更は既存の入力宣言内の module、driver、offline test。子 runner の既存引数を配線し、入力宣言はそのままに比較 digest を更新した。
- 最初の限定 Smoke は `163ee61b688e76c0d8737211937c57f66b188057` の `b5-smoke`。専用 checkout に第4巡 F2 の Built 選択が保存されており、Source の実入場前に Built の通常 Scene 拒否を観測した。driver exit 1、259.754秒。失敗時の退出確認、Editor の自然終了、checkout の復元を確認し、原本と対象 SHA を保全した。最終実装では Smoke の押下前に公開 API で Source を選択して結果を採る。
- 最終実装の `b5-finalsmoke` は93.874秒、driver exit 0。SampleGame assembly 0、`harbor` の Source、`InitTestSceneHarbor`、実ロード `source-marker`、Play Entry の窓1件を確認。同じ press の Edit Mode 復帰と Editor の handle signal・実 exit 0・forced=false、checkout の復元を確認した。正式な判定 C の証拠には B の Smoke を流用しない。
- 契約監査は C# 1,213 件、エラー・警告各0。監査の fixture 48件、文書監査エラー0・警告8件、Harness の Scenario Unity offline 31件。Unity 6000.6.9f1 の Roslyn 設定で製品とテストの4 assembly をコンパイルした。4つの fixture patch と SG patch を独立 index でチェックし、5構成の10適用を確認。固定最終実装の dry-run は F 側6、R1/R2 側1、SG 側5、全て `base=ok` で Unity の起動なし。F2 は保存連番、登録0件、digest・path・receipt・実ロード・Runtime wiring の不一致、元の例外と終了エラーの保持を offline で点検した。Unity での必須 leaf と正式な実機証拠は判定 C に残る。

#### 第5巡の公開後レビュー

- [実装レビュー #6550752877](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#pullrequestreview-6550752877) は公開 `a7bac7fad4b4423324a569866c52f1b1c592efa4`、実装 `44ee935f4a2f2e6afe05f8a4b32475348693ecc5` を確認。前回指摘の解消と製品修正4か所を確認し、新たに F2 の観測、終了 stall の扱い、GT の Scene 前提の3件を指摘した。
- [F2 の Scene 観測](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5090591823) を採用。第4巡の `f2-play.json` は `built-marker` かつ active Scene 名が空。無題 Scene からの Built の Additive ロードに合わせ、待機と最終照合はロード済み Scene 一覧で `InitTestSceneHarbor` を確認する。active Scene は原観測に残す。
- [終了 stall](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5090591835) を採用。第4巡 F2 は Play 退出と Quit 後、GT は XML 完成と終了要求後に残留し、どちらも1 thread のまま CPU が進んだ。既往の終了 stall と症状は整合し、native 停止位置の一致は未確認。第4巡 GT の失敗17件と第3巡 F2 の Play 退出欠測には、終了だけの例外を適用しない。
- [owner の承認](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5090626490) は「Stall起きたら受容が私の立場で 製品とテストに問題ないならOKでGOです」。対象範囲は前段の F2 / GT。revision 5 の終了条件案を、所見を相互共有しない2つの別 Codex / GPT-6 文脈で A2 にかけた。両者から適用範囲、固定入力と終了の来歴、復旧の明確化を採用し、§5 の例外へ反映した。目的・責務・製品境界に変更がないため、既存の目的・代替構成レビューを引き継ぐ。
- [GT の Scene 前提](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5090591847) の Scene 状態の干渉を採用。先行する `BadProbePrefab(true)` の prefab 生成と variant の実体化を test 所有の Preview Scene に閉じ、既存 assertion を保持する。提案された追加の短い Unity テストは Phase B の許可された起点と実行経路に該当しないため見送り、凍結済みの GT で現実の順序を確認する。
- 追補実装 `e5e73b407c221f56a7efa942ac9b97ca131b7b53` で、active Scene が空の第4巡原本にロード済み一覧を補う offline 対照を確認した。正しい名の Additive ロードは通り、別名のロードは拒否する。変更した SampleGame test fixture と非 SampleGame の fixture Editor を Unity 6000.6.9f1 の Roslyn で限定コンパイルし、driver dry-run 12ケース、契約監査のエラー・警告0、文書監査のエラー0・警告8件を確認した。今回の実 Unity F2・GT は判定 C に残る。

#### 先行 GT の差し戻し修正

- owner の承認で §7 の3クラスを一回実行し、前のテストが残し得る dirty Scene を、対照側が clean と仮定していたため失敗した。dirty になった箇所は原本から特定していない。owner は正式な Phase C の前に、この干渉を解消するよう指示した。
- 共有 helper は既存の空の Scene asset をテスト専用の名前に複製し、保存済みの一時 Scene だけを Additive で開閉する。controller は該当する Scene に直接作り、終了時に一時 asset を削除する。既存の active Scene とその保存状態を維持し、実 Scene 名・controller・入口の拒否と素通り・GameView 表示の assertion とテスト名を保持した。
- Preview Scene の試行では Unity 6000.6.9f1 の ObjectFactory が GameObject を指定した Preview Scene に置かなかった。実体の空 Scene を複製して Additive で開いた対照では、配置先と製品の controller 検出が一致した。既存 Scene に controller を置いてから移す操作を避け、実 Scene の方式を採用した。
- 固定修正 `44b3b6ab49bf19cc28fa2ea03efb3b4608528bec` の限定 Editor 確認では、一時の2 Scene がロード済みで名前が合い、通常対照では controller が検出されず、実 controller を持つ対照では検出された。Additive で開いている間と片付けの後で、元の active Scene、dirty 状態、既存 object を保持し、一時 Scene とフォルダーが消えた。Editor の自然終了と checkout の復元を確認した。Unity Test Runner の再実行は次の判定 C に残す。
- Unity 6000.6.9f1 の最終限定確認は40.065秒。Preview Scene の確認、起動引数長で eval が届かなかった試行、保存済み Scene の対照を含め、限定 Editor 4回の原本と約179.225秒の実績を保全した。契約監査は1,213 C# ファイルでエラー・警告各0、文書監査はエラー0・警告8。

#### develop の取り込みと追加レビュー

- 公開 `52726ca8e1e5f691a55b22c75bbaf80feede5ea7`、実装 `44b3b6ab49bf19cc28fa2ea03efb3b4608528bec` に届いた [develop 取り込みの指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5091075392) を採用。従来の実装 base は `1197963cf4e50f25a984ff1d942b68f289c7aef0`。[#385](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/385) を含む develop を履歴を保って取り込み、Git は移動済みの `VerifyPlayLauncher.cs` のコメントも自動統合した。新しい `UnitySceneBodySource` でもロードは Additive。F 系・R1/R2・SG の旧 head 実測を新 head の証拠に使わない。
- [SG の終了 stall 指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5091075404) を採用。[全工程への適用承認](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5091082652) と [SG E1 の期限前停止承認](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5091100720) を revision 6 に反映。F0/F1 は終了要求の前に観測成立を記録し、隔離後の回復は当該試行の記録と照合する。FT/GT は先行 Editor の終了失敗時に batch を起動しない。
- [Prefab の Scene 隔離](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383#discussion_r5091075413) を採用。保存済みの一時 Scene の方式を `BadProbePrefab(true)` に適用し、生成物の所属 Scene と従来の prefab dependency・拒否の検査を残した。先行 GT の dirty 状態がこの生成処理で発生したかは未確認。
- Harness の CI 対象に既に含まれる driver の変更を反映し、入力宣言の一致を確認したうえで比較用 digest を更新した。
- 統合後の契約監査はエラー・警告各0、文書監査はエラー0・既存警告8。固定 head の5構成で fixture patch 10回を確認し、F 系6・R1/R2 1・SG 5 の dry-run と、終了境界の offline 対照15件が成功した。統合後の Unity 実機・NUnit の採取は判定 C に残す。

#### 発見 C・独立レビュー後の差し戻し修正

- `4529cf1a8dc54c99dadbc17d822b576b308e964c`。新規操作は採用確認済みの compile/import 中に `NotReady` を返す。安定した状態での理由付き拒否、宣言ゼロの素通り、登録の一回生成を維持する。
- Play、選択、取得、cache、Verify/受領などの新規操作で必須 asset の存在を main thread 上で確認する。同じ登録の下で asset が復旧すれば次の操作が成立する。受理済みの所有で動く後始末と公開境界を維持する。S4-3d の barrier は既存の引数なし `DefaultPorts` を指定する。
- 固定実装で契約監査は C# 1,219 件、エラー・警告各0。監査 fixture 48件成功、文書監査はエラー0・既存警告8、S4-3d dry-run は全11 case が順序どおり成功。初回の dry-run は実行環境の一時 path の予算超過で起動前に停止し、標準一時領域で成功した。Unity Editor、NUnit、Build の実行は判定 C に残す。

#### 判定 C の GT 指摘の差し戻し修正

- `4b7e95f2d8a92abb76032f756f7cfea733a7a5f8`。cache の worker admission で host を再確認して操作を断ったとき、既存の操作未開始の説明と型付きの拒否を維持し、host の理由と次の操作を併記する。変更は `CacheWindowController` の完了表示1行。store の開始条件と既存テストの条件を維持する。
- 契約監査は C# 1,219 件でエラー・警告各0、監査 fixture 48件成功、文書監査はエラー0・既存警告8、`git diff --check` 成功。Unity、NUnit、Build は未実行。

#### 次の判定 C の起動前

1. develop を取り込んだ implementation base/head を §0 と PR で照合する。発見 C と独立レビューの収束、および現公開 head の Offline checks・PR base を含む CI の成功を確認してから別セッションで判定 C を始める。owner 承認は F 系50分（F2 Build/publish/install は一回・25分以内）、R1/R2 20分、FT 25分、描画あり69クラスの GT 55分、SG 180分、計330分。凍結 §5 の発動条件を満たす場合だけ GT base/head 各一回・各15分を追加し、合計360分まで。以前の原本・回数・実費を累積として残す。
2. Editor skill と Harness の native 終了 stall 停止規則を読む。短い登録済みの隔離 checkout を固定 SHA に揃え、clean・予約なし・lock なしを確認。直前に CIM で他の Unity・Build・Player・runner の順番待ちと残存子を確認する。Unity Hub の `6000.6.9f1/Editor/Unity.exe` のファイル版 `6000.6.9.9192743` と SHA-256 を、同一 PC の第4巡の取得原本と照合する。確認した絶対 path を3 driver の `-UnityExe` に渡す。R1/R2 と SG はそれぞれ `-ERoot` / `-XRoot` で確認した短い checkout を指定する。旧 D: の一時割当ては不要。
3. F0 前に専用 checkout の `unity/UserSettings/Layouts/default-6000.dwlt` の有無を記録し、存在する場合は元 bytes と SHA-256 を run の証拠側へ保全する。親を作成し、確認した Unity.exe と同じ Editor ディレクトリの `Data/Resources/Layouts/Default.wlt` をその path にコピーして hash を照合する。F0 の driver も起動前に照合する。F 系の最後に当該 Editor と lock の消滅を確認してから元 bytes を戻して hash を確認する。元が無かった場合は今回作った layout file だけを除く。終了未確認時は backup を保持し、Harness の復旧手順で対象の終了を確認してから戻す。
4. F0/F1/F2 は新しい同一 RunId と固定 head で実行する。F0/F1 の生の観測・Play 退出、自然終了または §5 revision 6 に従った停止、復元を照合してから F2 と SG に進む。F0 の終了隔離で F1 が未起動なら、復元・`release` 後に同じ RunId の `-Only F1` で残りを行う。
5. F0/F1 が観測成立後に隔離となった場合、§5 に従い停止、復元、`release` を確認する。同じ run を続ける場合は残った reservation を引き継ぐ。続けない場合は Harness の `unreserve` で管理対象設定も復元する。証拠の `evidence/<case>/<試行>/editor-stall-stop.json` に `runId`、`head`、`case`、数値の `attempt` と `pid`、真偽値の `forced=true` と `checkoutRestored=true`、停止・復元の原記録への対応を残す。判定担当が原本を照合した場合のみ `-Only F2 -RecoveredPrerequisiteStall F0`（該当 case が F1 または両方ならその集合）で続ける。
6. FT/GT の前処理 Editor の終了を実行担当が監視する。終了要求後に限り、前処理成立と自分の PID の停滞を確認した場合に §5 の手順で停止する。driver の待機中に保持 handle の signal・exit 0 が得られれば同じ checkout の batch へ進み、外部停止の事実を別記録へ残す。待機期限で終了を確認できず driver が隔離した場合は、未起動の batch を成功扱いせず、確認と復旧を行う。SG の承認済み手順は Prepare → E1 → E5E6 → E2E4 → Cleanup。R1/R2、FT、GT と必要な機械検査も現 head で取り直す。
7. SG はまず `-Only Prepare,E1` を使い、E1 の原本・終了・復元を照合する。期限前停止では `Invoke-ScenarioBatch` の待機中に当該 checkout と配信先の確定成果物を読み、終了後に driver が保存する原本と照合する。完了を確認できない場合は driver の期限に従う。成立後に同じ RunId と SHA で `-Only E5E6`、その観測・退出・復元の確認後に `-Only E2E4` へ進む。中断時も、checkout の安全を確認してから同じ run の `-Only Cleanup` を行う。

## 7. Phase C

- 発見 C 初回: `2654e1738b892b7f68964e331b6aa2d20524fbc0` を Codex / GPT-6 の別セッションでレビュー。担当による固定入力の hash 付き取得と原本閲覧を確認済み。責務配置、凍結済みの asmdef 参照 4 本と test friend 2 本を静的に照合。固定 checkout で `pwsh -NoProfile -File tools/contract-audit.ps1 -BaseRef 1197963cf4e50f25a984ff1d942b68f289c7aef0` が exit 0、C# 1,213 件、エラー・警告各 0。
- 差し戻し第1巡: 両セッションの所見の記録後に照合し、下表の8件を Phase B に渡した。判定 C の実機証拠は未取得。

| 根拠 | 修正する阻害指摘 |
|---|---|
| §4、PR #383 の Offline checks | S4-3b-2 driver が移設前の変数を使い、Fetch dry-run の W1 で失敗する。run `52540583861`、job `162557277825`。 |
| C-01、AC3 | cache worker の適用前確認で、現在の host と保存済み generation を照合する。 |
| C-02 / C′-2、AC3 | budget / owner の書込拒否や Busy を公開 status に反映する。 |
| C-03 / C′-4、AC2 | 停止と reload の各対照で、待ち・Verify 予約・lease の受理と解除を別々に数える。 |
| C-04 / C′-5、AC4 | Verify の root / `transport` の外向き junction、許可内の対照と副作用、Build adapter の `ValidateTarget` と `Build` の各呼出数を確認する。 |
| C-05 / C′-6、AC1 | F0 の bridge ledger と開窓の前後、compile / import の各入力での製品入口の副作用を観測する。 |
| C′-1、AC1 | 固定済みの押下は compile / import 中の新規適用を止め、受理済みの終了経路を維持する。 |
| C′-3、AC1 | F1 の実 Test Runner の callback・leaf と通常 Scene の GameView 描画を観測し、F0/F1 の成立確認後に F2 と SG に進む。 |

- 判定 C: 未完了。実装と別の Codex / GPT-6 セッションが `e5e6253a46b6816c76c8de8f1731d58a552d01f6` の `c-20261230-judgment` で F0/F1 を各1回試行した。対象 SHA はローカル tag `evidence/s5-d2/1` に保持。F0 は Play 押下前の準備観測、F1 は Editor の ready 前の compile で不成立。製品反例や受け入れ条件の合格は観測しておらず、AC1〜AC7 は未確認。F2、SG、R1/R2、FT、GT は未実行。
- F0/1（216.263 秒）: `base/F0/1` の eval 006 が準備の登録を応答した後、同一 Editor の eval 007〜039 は準備完了を返さなかった。`editor-1.log` に fixture 準備の実行と Scene 作成の痕跡がない。Editor は自然終了し checkout を復元した。
- F1/1（365.131 秒）: `base/F1/1/editor-1.log` が Runner fixture asmdef の `UnityEngine.TestRunner` 重複を報告した。Safe Mode の Quit で当該 Editor が自然終了し、保持 handle、実 exit 0、復元と対象プロセスの終了を確認した。両試行の driver は exit 1。合計実行時間は9分41.394秒。初回 run に原本を保持し、診断用の記録と選択した原本を同一 PC の Artifact Storage に固定した。
- 差し戻し第3巡: F 系の準備呼出しが待機中の `delayCall` に依存する配線と、F1 の Runner fixture の重複参照を修正する。§5 の F1 の必須観測と、F0/F1 成立を F2/SG の開始条件とする順序を維持する。
- 差分レビュー第3巡: `192a49eb8935d3da07bd6b8146fbaa30956d83c5` の固定修正差分を両担当が受け取り、別々に所見を記録してから照合した。未解決の阻害指摘はなし。旧 head の F0/F1 は診断に使用し、受け入れ証拠は新 head の同じ run で取得する。再開前の F 系の実消費は9分41.394秒で、凍結枠内の残りは40分18.606秒、初回全体枠内の残りは320分18.606秒。
- 判定 C の再開: `192a49eb8935d3da07bd6b8146fbaa30956d83c5`、`c-20261230-judgment-r3`。対象 SHA をローカル tag `evidence/s5-d2/2` に保持。F0/1 の保存済みプロジェクトレイアウトを別に保全し、隔離 checkout に同梱の既定レイアウトを適用。F0/2 で未採用の入場・復帰と副作用なし、F1/1 で通常 Scene の拒否と Source 2回・描画・退出、実 Runner の二つの callback、指定 leaf の成功、両 Editor の自然終了を観測した。
- F2/1: Built 実入場、`built-marker`、Runtime `wired=true` と `Registered` の revision/path、公開と取得の manifest の一致までを原本で確認した。既存 driver が68文字の receipt 証拠名を要求し、Harness の上限64に該当して退出前に停止。`ExitPlaymode` の送信と Edit Mode 復帰は未観測。Editor の通常終了要求後も保持 handle が未 signal で、Harness が checkout を隔離した。判定 C は未完了。R1/R2、FT、GT、SG は未実行。
- 差し戻し第4巡: F2 の証拠名と原本との対応を修正する。取得済み receipt と publish manifest、F0/F1/F2 の raw evidence は保全する。F2 の退出条件を未確認のまま通過にしない。
- 旧 F2 の終了: 判定担当は対象 PID と project・log・親・作成時刻を照合し、通常終了を確認できなかった Editor だけを CIM で停止した。原本の終了未確認・隔離の記録を保持し、対象 checkout は原本保全後に Harness の `release` と `unreserve` で復旧した。停止確認まで計上した F 系累計は1,234.211秒で、凍結枠内の残りは29分25.789秒。
- 差分レビュー第4巡: `7d3783ed75e3acd9c03d86d7552bf32ba5cd9248` の固定修正差分を両担当が hash 付きで取得し、別々の所見を記録した後に照合。receipt の全件保存・対応・退出順を確認し、未解決の阻害指摘はなし。前回 run の観測と強制停止の原本はローカルに固定して保全した。凍結した同一 run の条件に従い、F0/F1/F2 は新 head で取得する。
- 差分レビュー第1巡: `1d7753612ceba309ba02278a5cdced05d97ec5a7` で両所見を記録してから再照合。固定 bundle の取得・閲覧を両担当で確認。初回の阻害8件のうち7件は静的に解消し、C-02 / C′-2（AC3）の一部が両レビューで残った。`CacheWindowController` では `Written` 後の観測が Busy または Unavailable の場合、確定した書込の結果を公開側へ返せない。書込が完了した試行と書込が競合で拒まれた試行を区別できるよう、第2巡で書込結果と後段の観測を照合する。
- 差分レビュー第2巡: `e5e6253a46b6816c76c8de8f1731d58a552d01f6` で両担当が C-02 / C′-2 の対応を確認して所見を記録し、照合後に解消とした。固定 bundle の hash 付き取得と原本閲覧を両担当で確認。未解決の阻害指摘はなし。追加した検査ケースの実行結果は判定 C の限定 GT で確認する。
- 全回帰ゲート: `流さない`。既定を変更した #376 のマージ `96fa2444` は revision 4 凍結 commit の祖先であり、固定 base の `flow.md` と §5 が一致する。全回帰に追加実行時間は生じない。Phase D 前に判定 C の GO、証拠監査の PASS、最終 PR head の CI の成功と所見の突き合わせを確認する。

### 第4巡の判定 C

- **NO-GO。** 対象 `7d3783ed75e3acd9c03d86d7552bf32ba5cd9248`、ローカル tag `evidence/s5-d2/3`。実装と独立した Codex / GPT-6 セッションで、F0/F1/F2 は同一 run `c-20261230-judgment-r4`。R1/R2、FT、GT は同じ head で凍結経路を使用した。R1/R2、FT、GT の Unity 解決には、同一実行ファイルの hash を照合した task 専用の一時 D: 割当てを各 invocation 中だけ使った。
- F0/F1 は対象の未採用・通常 Scene・実 Runner、連続押下、実描画と Play 退出を観測し、当該 Editor の自然終了を確認。F2 は Built marker、Runtime wiring、登録 path、receipt/manifest と同じ press ID の Play 退出を観測。Editor は退出後の通常終了を確認できず、当該 PID だけを停止した。
- R1/R2 は実 reload 後の待ち終了、Source の実入場・退出、表示と Verify 一回、Editor の自然終了を観測。FT は指定3 leaf が Passed、runner と Unity の実 exit 0、自然終了。契約検査はエラー・警告各0、offline fixture は48件成功。docs-audit はエラー0、警告8件。
- GT の `results.xml` は固定 head の69クラス、740 method、1,028 leaf。Passed 1,011、Failed 17、Skip/Inconclusive 各0、root `Failed(Child)`。今回の `step.json` は `status=failed`、exit 1。Unity は XML 完成後に当該 PID だけを強制停止しており、Unity の exit 欄 0 や driver の exit 0 とは別に記録した。指定8置換中の普通 Scene との対照は setup で失敗し、他7 method の10 leaf は XML 上 Passed。§5 の既知失敗と一致する leaf はなく、条件付き比較は未実施。

| 条件 | 判定 | 固定 head の根拠 |
|---|---|---|
| AC1 | 不合格 | F0/F1 実機は成立。GT XML 4827、4828、4833 で重複・provider 例外の理由と再入の期待が不成立。busy 2入力と普通 Scene の限定対照2件は assertion 前に停止。 |
| AC2 | 未確認 | F1 と R1/R2 の実機は成立。旧押下、解除、取消、依頼の GT 必須 leaf は XML 上 Passed だが、GT は自然終了を確認できていない。 |
| AC3 | 不合格 | GT XML 6598 で公開状態が `Refused` の期待に対し `Completed`。書込競合と bytes の後続対照は未到達。 |
| AC4 | 未確認 | 検査10、4本の追加参照、FT の public-only compile を確認。GT の出力境界と実 assembly 検査は XML 上 Passed。GT の自然終了が不成立。 |
| AC5 | 未確認 | 実ロード、登録、receipt、manifest、Play 退出の原本は揃った。F2 の Editor 自然終了が不成立。 |
| AC6 | 合格 | FT/1 の公開登録、`WholeBasePlansLocalEdits`、`UnitBasePlansLocalEdits` の3 leaf と runner/Unity の自然終了を照合。 |
| AC7 | 不合格 | GT XML 6634 の取得中の非メインスレッド Unity API 呼出し、7356・7387 の Play 経路、7623〜7626 の Verify / Receive 拒否の検査が不成立。SG 実機は未実行。 |

- SG は GT の反例と差し戻し上限で着手を止めた。SG の dry-run では E2E4 で空の patch path により `git apply --check` が失敗した。実機の成否は未観測。Unity/scenario の累積実費は3,407.611秒、初回総枠の残りは16,392.389秒。F 系累計は1,717.326秒。追加 Unity は実行しない。
- 対象プロセスの終了、短い checkout の復元、隔離・予約と臨時 D: 割当ての解除を確認。第4巡の元の実行原本663ファイルを hash 付き目録で再照合し、選択した原本449ファイルをローカル固定した。別セッションで期待 hash を指定して取得し、全選択ファイルの hash と F2、GT、R1/R2、FT の指定原本の閲覧を確認した。判定所見と全17 leaf の照合記録は選択原本から分けて保持した。
- PR 公開 head `9b57ecbeaf3c18de6b9b4a1101a65d32cdb424e0` の CI は、入力選別で対象外になった .NET と Analyzer を除く必要な検査が成功。`develop` は判定時点で実装 base `1197963cf4e50f25a984ff1d942b68f289c7aef0` と一致。第4巡が差し戻しの上限であり、GT の必須失敗と F2/GT の自然終了不成立が残る。継続には owner の判断が必要。

- 第5巡: §6 の owner 承認で再開。第4巡の結果は上記の対象 SHA で保持する。第5巡の発見 C と判定 C は未実施。
- 先行 GT の限定確認: owner 承認により、実装 `e5e73b407c221f56a7efa942ac9b97ca131b7b53` の描画あり EditMode で実装と別の担当が一回実行した。第4巡の同じ3クラスの82 leaf と完全名が一致。順に PlayEntryDecisionTests 50/50、PlayPreparationTests 29/29、PlayStateGameViewTests 2/3 が Passed。唯一の失敗は `TestRunnerAdapterDoesNotHideOrdinaryPrefixedScene` の fixture 初期化時の dirty Scene。watcher 91.456秒、Unity 自然終了 exit 2、runner exit 1。原 XML・step・ログ・終了・復元記録を保全した。正式69クラスの GT は未実行で、次の判定 C にこの回を流用しない。

- develop 取り込み後の実装 `d8329f595722d00dfa260a530dff9c93facd6d49` で、発見 C と独立レビューが別の新規セッションで所見を記録し、取得・原本の閲覧後に照合した。compile/import 中の拒否経路、操作前の asset 検査、S4-3d barrier の反射参照を Phase B 適応へ差し戻した。公開 `44141a1dae33da98caa7d27bd463b046144eb136` の PR checks 24/24 成功。修正差分のレビューと新公開 head の CI が残る。判定 C の新規実行0回。

- 実装 `4529cf1a8dc54c99dadbc17d822b576b308e964c` への修正差分レビューは収束。公開 `c47d645f195eb2a5826e6f5e0d36b5f015c91610` の PR checks 25/25 成功後に正式判定 C を実行した。`develop` の #384 は独立した外部ツールと文書であり、固定した Unity・設定・検証手順への変更は無い。
- **NO-GO。** F0/F1/F2（同一 RunId `c-20261230-r5-judgment-f`）、R1/R2、FT の必須観測が成立。F2 の Editor は必須の Built 観測と Play 退出後に終了停滞し、revision 6 の停止証明・復元を確認。F 系703.20秒、R1/R2 178.88秒、FT 110.95秒。原記録は当該の実装 SHA で保持する。
- GT は描画あり69クラス、1,030 leaf のうち1,029件 Passed、`CacheWindowTests.WorkerRechecksHostBeforeOpeningStore` の1件 Failed。拒否結果の `did not start` の期待が満たされず（AC3）、後続の store 呼出数と bytes の対照は未到達。884.09秒。閉じた XML の後に残留した当該 PID を停止し、元結果の step `failed`・exit 1 と停止・復元の原本を保持。凍結済み既知失敗の条件付き比較、SG、全回帰ゲートの実行は0回。
- 修正適用後は、両担当の差分確認と現公開 head の CI の成功を照合する。F 系と R1/R2 は変更範囲と原本の照合で再利用を判断する。FT・GT は必須限定 EditMode のため、新 head で各1回の再実行を owner に確認する。SG は GT の確認後に初回枠で実行する。

## 8. Phase C′

- 独立レビュー: 第5巡の develop 取り込み後の固定実装 `d8329f595722d00dfa260a530dff9c93facd6d49` は、PR や他担当の所見を継承しない新規 Codex セッションが確認した。発見 C も OpenAI のモデル系列を使ったため、共通の盲点がありうる。修正差分の再レビューは未実施。本人の決定記録と所見を含まない Phase B 結果、固定差分、検査原本、F0 起動前の固定手順を専用案内で渡す。
- 独立レビューの修正差分確認は `4529cf1a8dc54c99dadbc17d822b576b308e964c` で収束した。GT 指摘の修正差分を新しい固定 head で再確認する。
- 証拠の監査: 未実施。第5巡の判定 C の必須証拠が揃ってから開始する。

## 9. Phase D

未着手。
