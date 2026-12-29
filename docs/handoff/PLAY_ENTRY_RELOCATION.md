# S5-d2: Play の登録・移設と公開

## 0. メタデータ

- type: `slice`
- status: `A`（revision 3、差分レビューの指摘を反映、未凍結）
- branch: `codex/s5-d2-play-entry`
- task: `s5-d2`（active）
- implementation base commit: `194fe7873fe549f0e4b81c8222961e34cbbf3a54`
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: `high`（公開 API、asmdef、Editor の初期化と reload、cache の書込）
- owner: root（依頼者）
- created: 2026-12-29
- expires: 2027-02-28 または Phase D の harvest
- harvest to: [Architecture §35](../../unity/Assets/Docs/Architecture/35-declared-play-path.md)、[§18](../../unity/Assets/Docs/Architecture/18-asset-description.md)、[依存図](../../unity/Assets/README.md)、[README「試す」](../../README.md)
- Phase A snapshot: 未生成。tracked HANDOFF 方式。B には凍結 commit、C / C′ には固定入力と取得案内を渡す。
- Phase B result snapshot / evidence bundle / C′ blind bundle: 未生成
- 引継ぎ票: owner が revision 3 の修正差分を確認して凍結を判断する。承認後は、その記録を含む凍結版を Phase B に引き渡す。B 開始前に #354 の Phase D と implementation base を再確認する。

## 1. 目的と対象外

- 目的: OSM を使う Unity プロジェクトが、自分のゲームの宣言を一度登録して Unity の Play ボタンから安全に始め、どの経路とコンテンツで起動したかを同じ読み口で確かめられるようにする。
- 利用者: OSM を組み込むゲーム開発者と、そのプロジェクトで Editor Play を使う開発者。
- 正本: [S5 program](EDITOR_WORKFLOW_PROGRAM.md) §4.1、§5（元の S5-d、分割、設計入力）、§7 D-1、§8。d1 [PR #379](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/379) は base に合流済み。
- 現況: `PlayHostAccess` は同一 assembly の partial で供給元を得る。関連機構は SampleGame の Editor assembly にあり、d1 で両 overlay の準備だけが公開 Build API に移行した。既存 `OneStarMaker.Editor` は Runtime と Addressables を参照する。Runtime には Editor への friend が既にあり、Editor には SampleGame Editor への一時 friend と `RuntimeLogMarkers` が残る。
- 対象外: X6、X7 の出力制限緩和、Player build の一般公開と実 Player の追加検証、S5-e の pin writer / batch 配線 / VCS、表示の保留 R4-3・R2-1・R2-2、未保存 asset の検知や Play policy の見直し、fixture の全経路実 Play。
- 並行: 2026-12-29 に remote develop の SHA と open PR 15 件の変更 file を照合。予定変更 file との重複は [#354](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/354) の `AbstractApplicationInitializer.cs` 1 本。先方は終了経路、こちらはログ定数を共通化する起動経路を触る。S5-d2 の Phase B の前に先方の Phase D と base を確認する。#378 の上位 program は今回の編集範囲外。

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
| AC7 | S3 | 既存の四経路の決定と取引の assert を保持。隔離 SampleGame で単位 Built + open scenes と Built + local edits、開始→季節→Result→退出の streaming を代表で観測する。既存 Build/Play テストは §5 の62クラスと旧配置・旧条件の置換表で照合。Built 三経路で受理した host の環境変数接頭辞を使い、Verify/受領は install 後に同じ host が Ready の時だけ bridge する。表に無い条件削除、明示 `[Explicit]` への移行、既存結果 schema の変更は不合格。 |

- 分割: d1 は Build 準備を独立に完了した。d2 では移設と登録/公開の境界を同時に変えなければ friend 撤去と public-only 消費側を同じ出荷物で確認できない。C の fixture コンパイル、実 Play、overlay 計画、SampleGame の非退行は個別に判定する。未知経路が不成立で共通 Harness の大幅改修が必要なら経路を先行スライスへ分離し、Phase A revision を改める。
- 後続: S5-e は独立。表示の保留、X6、X7、Player 一般公開は S5 program §3・§8、上位 program へ。
- 判定: AC1〜AC7 の限定テスト・原証拠・機械検査が揃い、現在の問いへの致命的な反証が無ければ GO。それ以外は NO-GO。合格後に別の問いの検証を追加しない。
- 未決事項: なし。A3 後の例外承認と決定記録は現時点でなし。

## 3. 責務マップ

Framework の配置は `unity/Assets/OneStarMaker/Scripts/Editor/Play`（namespace `OneStarMaker.Editor.Play`、既存 OneStarMaker.Editor）。Player の内部機構は同 assembly の `Play/Player`。SampleGame の結線、Build、batch は既存 `DependOnAll/Editor/Build`。Framework の内向き参照は program で合意した Selection / Materialization / Content / Foundation と既存 Runtime・Unity の範囲。Selection は leaf、Materialization は Selection / Runtime、Content はそれらを参照し、逆 edge はない。Foundation を参照する実 caller は `PlayAsLauncher` と `PlayEntryInterceptor` の Config。

混合テストは `SampleGame.Tests.Editor` に残すため、`PlayEntryUnitTransactionTests` が `AppConfig` に使う Foundation 参照も同 assembly の既存 edge を使う。新規の Framework テストは `OneStarMaker.Tests.Editor` の既存参照内で構成し、Foundation を含む参照を既存のテスト asmdef に追加しない。Framework テストで使う独立 fixture の素材と provider は非 friend の fixture を対象にし、型を直接参照せず製品 discovery で見つける。

| file / 変更理由 | 責務・依存・所有と寿命 | 規模・テスト境界 |
|---|---|---|
| `PlayEntryHostAttribute.cs` / `PlayEntryHostDefinition.cs` / `PlayHostAccess.cs`・`PlayEntryHost.cs` | assembly 属性 + public `IPlayEntryHostProvider` と入力型。Editor compilation の project/package assembly のうち OneStarMaker.Editor への参照を持つ assembly を対象とし、discovery と provider 実行を分離。assembly の属性は `CustomAttributeData` で検出して marker 以外の ctor を実行しない。候補がロード中なら NotReady。対象集合の読取失敗や安定後も候補を読めない場合は Invalid。確認できた零件だけ Unadopted。Ready/Invalid/Unadopted の確定は main thread で domain ごとに一回、再入は NotReady を返して保存しない。内部 host が入力コレクションを写す。 | 117+176 行から移動、分離後に新規合計約 170 行。状態機械は Unity 無しの入力境界で、実発見は非 friend assembly で照合。 |
| `PlayEntryInterceptor.cs`・`PlayEntryRecord.cs`・`PlayEntryTransaction.cs`・`PlayEntryDecision.cs` | 既存の Unity I/O、観測、取引、判定。新規開始だけ host guard。受理した押下は既存 ledger/SessionState key と cleanup owner を使う。複製・install・待ちの資源は既存 transaction/lease の解放順。 | 509/826/591/539 行、主に移動・呼出名。既存の責務は既に別 file でテスト可能。規模を下げるための並べ替えは今回の変更理由に含めない。 |
| `PlayOverlayPreparation.cs`・`PlayEntryOverlay.cs` | host は共通 bootstrap 入力と tag policy を与える。Framework が d1 の許容準備、通常/単位の実 planner、確認、再利用/Build 呼出しを所有。現 `SampleGameContentBuild.OverlayPorts` の closure は内部へ移設。公開ポートは置かない。入力は Selection/Materialization/Content の公開値。計画/取引の寿命は押下ごと。 | 約 90 行移動、既存 269 行の overlay の契約を維持。二 base の実 planner 計画を fixture で観測。 |
| `PlayEntry.cs`・`PlayEntryState.cs` | 公開の状態/最後の record の不変な写しと、既存の選択・取得・pin 読取・cache 操作への入口。内部 `PlayStateReader` と窓が同じ読み口を使う。公開 DTO は既存の理由と次の操作、取得と観測の区別、出所を落とさない。 | 新規約 180 行。状態の写しと拒否は純粋テスト。 |
| `ContentAcquireLauncher.cs`・`ContentRetentionHost.cs`・`ContentDeliverySettings.cs`・`CacheWindowController.cs`・`CacheWindowPanel.cs`・両窓 | 取得と回収は既存の試行/Editor session。保存が cache root/予算を変えた場合の同じ generation を収集・承認・worker の適用前確認へ渡す。非 Ready の開窓/保存/明示操作を止める。窓の close と reload の検収は既存 controller。 | 現 1011/272/110/356/140/293/304 行。取得は既存取得段・結果を維持するため移動と guard のみ、責務増なし。I/O と policy の境界は既存 ports でテスト。 |
| `PlayStateReader.cs`・`PlayStateView.cs`・`PlayStateRows.cs`・`PlayStateGameView.cs` | policy、record、拒否、cache 設定、任意 Player の観測を既存表示へ射影。状態の取得失敗を 0 と置かない。ready な Play だけに既存の描画オブジェクトを一つ付けて、終了/reload で解除する。 | 358/150/153/227 行。公開 DTO 化による重複読取を置かない。 |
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
3. 機構と `.meta` を移す。Play decision、overlay、candidate、transaction、record、read/view、selection、acquire/pin/bridge/retention、Player overlay/observations、cache を Framework に置く。ゲームのビルド・build mutation、report verifier/publisher、smoke scope、季節 policy と登録は game 側。Editor 用 public facade、overlay 準備、狭い batch writer / Player 指紋書出口を接続し、旧 partial・一時 friend・転送と無引数の内部互換 fallback を撤去する。互換読みが必要な既存永続データは読み続ける。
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
- Test Runner の判定は Editor adapter に限定する。既存の `InitTestScene` に加え、その Scene に実 Test Framework の controller 型の component があることを、assembly と型名を指定した runtime 型照合で確認する。Test Framework への新しい asmdef 参照は置かない。型または component が確認できない名前だけの一致は通常の押下。実際の版で Test Runner の起動前に取得できない場合は C の F1 で記録して Phase A に戻し、名前だけの除外には戻さない。これはユーザーの通常 Scene を同じ入口で守るための既存除外の修正。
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
- 判定必須の限定 EditMode は C が短い Windows の SampleGame 共存 checkout で Harness の `-Only GT` を一回実行する。GT は下表の filter で `Invoke-ScenarioTests -WithGraphics` を呼び、既存 `tools/run-tests.ps1 -Platform EditMode` を使う。選択するのは既存62クラスの通常 leaf と追加4クラス。各 class の namespace を付け、正規表現の名前の点をエスケープし、`^(?:候補を | で連結)(?:\.|$)` の境界で選ぶ。判定母集団は固定 base の通常 leaf に下の置換表を適用した集合と、AC 表の追加 case。XML で全件 Passed を確認する。新規 case は完全名の method（parameterized の表示名を除いた名前）を照合し、置換表で維持する各入力ケースの欠落も確認する。表に無い assertion の削除、Explicit 化、前提不成立による Ignore は欠落。fixture 専用 FT は別 filter。

| AC | GO 候補 head の NUnit fixture（完全名）と実機 |
|---|---|
| AC1 | `OneStarMaker.Tests.Editor.Play.PlayHostDiscoveryTests` の零件・重複・壊れ・再入に加え、`ConfirmedUnadoptedRemainsPassiveWhileEditorIsBusy` と `PendingDiscoveryDoesNotPassThroughOrPersistState` を必須とする。前者は compile/import を各々指定し、実製品の押下経路で取消・record・自動開窓なし。後者は未確定での一時拒否、理由、書込なしを確認する。実機 F0/F1。 |
| AC2 | `OneStarMaker.Tests.Editor.Play.PlayEntryOwnershipTests.OwnedEntryContinuesWhenHostIsUnavailable`、`OneStarMaker.Tests.Editor.Play.PlayEntryPublicAcquireTests.CancelRejectsStaleIdAndCancelsCurrentIdOnce`。旧状態からの callback と公開取消の対照、既存の取得・停止テスト、実機 F1 と R1/R2。 |
| AC3 | `SampleGame.Tests.Editor.Build.CacheWindowTests.ConfirmationRejectsSavedSelectionRoundTrip` を窓と公開経路で実施。既存の取得・保持・cache の群も併せて確認。 |
| AC4 | `OneStarMaker.Tests.Editor.Play.VerifyPlayOutputBoundaryTests.RejectsInvalidPublishParentBeforeBuildOrReuse`、`AcceptsNormalizedApprovedDestination`、`RejectsResolvedDestinationBeforePublishOrInstall`（後二つも同クラス）。`SampleGame.Tests.Editor.Build.PlayHostBoundaryTests`、FT の `PlayEntryFixture.Tests.PublicPlayEntryTests`、検査10と実属性を照合する。 |
| AC5/6 | 実機 F1/F2。FT で `PlayEntryFixture.Tests.PublicPlayEntryTests` は public-only の登録と Ready の読取、`OneStarMaker.Tests.Editor.Play.PlayFixtureOverlayConnectionTests` は `WholeBasePlansLocalEdits` / `UnitBasePlansLocalEdits` を実行。fixture 自身の二 assembly と test assembly に friend は不要。 |
| AC7 | 下記既存62クラス、`SampleGame.Tests.Editor.Build.PlayHostBindingTests.BuiltConflictsUseCapturedHostPrefix`（Built 三経路）、`SampleGame.Tests.Editor.Build.VerifyPlaySequenceTests.StopsBeforeBridgeIfAcceptedHostIsUnavailableOrChanged`（Verify と受領の両方）。Editor は idle のまま、install 後の host read を NotReady または別の Ready に変更し、bridge・Play を一度も呼ばない。同じ Ready が残る対照は各一回。Editor の compile/import flag だけを変えたテストで代えない。実機 R1/R2、SG。 |

### 固定 base から維持するテスト集合

`unity/Assets/SampleGame/Tests/Editor/Build` の fixture を、partial をまとめて66クラスと確認した。通常 leaf を持つ62クラスは全件必須。旧 namespace が `OneStarMaker.Tests.Editor.Build` のクラスもこのフォルダでは `SampleGame.Tests.Editor` assembly に属する。名前空間だけを根拠に移動しない。

次の51クラスの完全名は `SampleGame.Tests.Editor.Build.` と表中のクラス名を結合する。

| 系統 | クラス |
|---|---|
| 取得・保持・pin・cache | `CacheWindowTests`、`ContentAcquireLauncherTests`、`ContentAcquireOutcomesTests`、`ContentAcquireRequestsTests`、`ContentBaseSelectionTests`、`ContentDeliveryPlayBridgeTests`、`ContentDeliverySettingsTests`、`ContentPinFileTests`、`ContentRetentionHostTests`、`ContentUnitAcquireStepTests`、`MainThreadInstallTrackerTests` |
| Play の押下・状態・ホスト | `PlayEntryAcquisitionTransactionTests`、`PlayEntryBuildRecoveryTests`、`PlayEntryCandidatesTests`、`PlayEntryDecisionTests`、`PlayEntryLocalEditsDecisionTests`、`PlayEntryLocalEditsTransactionTests`、`PlayEntryMenuRootTests`、`PlayEntryOverlayRecordTests`、`PlayEntryOverlayTests`、`PlayEntryRecordTests`、`PlayEntryTransactionTests`、`PlayEntryUnitCandidatesTests`、`PlayEntryUnitTransactionTests`、`PlayHostAccessTests`、`PlayHostBindingTests`、`PlayHostBoundaryTests`、`PlayHostMenuTests`、`PlayRefusalCatalogTests`、`PlayStateGameViewTests`、`PlayStateRowsTests`、`PlayStateViewTests`、`PurposeLaunchSettingsTests` |
| Player | `PlayablePlayerLocatorTests`、`PlayerBaseInstallTests`、`PlayerBuildKindDefinesTests`、`PlayerCompatibilityTests`、`PlayerInputFilesTests`、`PlayerOverlayLaunchTests`、`PlayerOverlayStartupObserverTests` |
| 受領・公開・ゲーム Build | `AttachedAssetDeclarationTests`、`PlayPreparationTests`、`PublishedDirectoryReceiveTests`、`PublishedOriginAcquireIntegrationTests`、`SampleGameBuildPurposesTests`、`SampleGameContentBatchTests`、`SampleGameUnitLayoutTests`、`SampleGameUnitReleaseBatchTests`、`SeasonSceneTagPolicyTests`、`VerifyPlayOriginHeadTests`、`VerifyPlaySequenceTests` |

次の11クラスの完全名は `OneStarMaker.Tests.Editor.Build.` とクラス名を結合する。共通 Build の出力境界と SampleGame の接続が影響を受けるため、通常の統合テストも含む。

`AttachedAssetDirectoryIntegrationTests`、`Bs4FixtureComposerTests`、`BuildContentDirectoryIntegrationTests`、`ContentInstallTestOperationTests`、`EditorSnapshotCandidateIntegrationTests`、`OverlayFromLocalEditsIntegrationTests`、`OverlayRegistrationIntegrationTests`、`PlayerBuildIntegrationPolicyTests`、`PurposeBuildIndexIntegrationTests`、`RegisteredDirectoryRouteIntegrationTests`、`SampleGameBootstrapContentComposerTests`。

除外する4クラスは全 leaf が既存の `Explicit`。全件コンパイルし、名前と driver を保持する。

- `SampleGame.Tests.Editor.Build.PlayerOverlayEndToEndTests`、`SampleGame.Tests.Editor.Build.PlayerUnitEndToEndTests`、`OneStarMaker.Tests.Editor.Build.PlayerKindEndToEndTests`。実 Player は D-1 の追加検証の対象外。Player の指紋、候補、観測、拒否、起動前連携は通常クラスで検証する。
- `OneStarMaker.Tests.Editor.Build.OverlayFromLocalEditsR8Tests`。専用の import 条件を作る既存 scenario。今回は二種類の base の計画を FT、既存 SampleGame の上書き入場を SG、Build 組の出力と登録を通常の overlay 統合で検査する。

### 旧配置・旧条件を直接検査する leaf の置換

以下はすべて名前空間 `SampleGame.Tests.Editor.Build`。対応表に示す8 method の検査対象または条件を更新する。改名は転送型の検査1件だけ。他の method は名前と入力ケースを維持し、残る assertion をそれぞれ保存する。

| 固定 base の leaf | 移設後に Passed が必要な検査 |
|---|---|
| `PlayHostBoundaryTests.TheTemporaryFriend_IsUsedOnlyForTheTwoLogMarkers` | `PlayHostBoundaryTests.TemporaryFriendAndRuntimeLogForwarderAreAbsent` に置換。製品ソースと実 assembly で `RuntimeLogMarkers` が消え、Editor に SampleGame の製品用 friend が無いことを確認する。許可される二つの test friend は §3 と照合。移設した `PlayEntryRecord` は Runtime の定数を使い、既存 record テストは受け取るログの形式と照合結果を守る。 |
| `PlayHostBoundaryTests.EveryFileIsClassified_AndTheMechanismHasNoHostValues` | Framework `Scripts/Editor/Play` 配下（`Player` を含む）、SampleGame `DependOnAll/Editor/Build`、別置きの Runtime の描画 adapter を §3・§4 の役割と照合する。各 root の実ファイル集合と分類の期待が一致し、未分類・二重分類・旧側の機構の写しがあれば失敗。移設先の全機構と既存 `BootstrapComposer` の host 型・固定値の検査を維持する。型解決の許容は §4 の provider 型の生成と Test Runner の既知型の取得に絞り、公開機構から SampleGame の型を探索する反射は失敗とする。 |
| `PlayHostMenuTests.SelectedPurpose_BuildMenus_AreKept` | `SampleGameContentBuild` の assembly に宣言別と Player 用の既存7つの Build menu、`PlayEntryWindow` の assembly に `OneStarMaker/Play Entry` を確認。廃止した宣言別 Play As / Verify Play の menu がどちらの assembly にも無いことを確認する。 |
| `PlayStateRowsTests.DisplaysDrawOnlyFromRows` | Framework Editor の `PlayEntryWindow`・`PlayStateGameView`・`PlayStateReader` と Runtime の `PlayStateGameViewGui` を読む。表示は共有 row を使い、窓・描画側は生 record や設定を読み直さない。Runtime adapter は `UNITY_EDITOR` で限定し、`UnityEditor` と状態読み込みを持たない。reader は直接 store を操作しない。 |
| `PlayStateGameViewTests.OneDrawerAndNoStartupFailure` | 移設後の Editor と Runtime の2 file を読んで GUILayout の不使用を確かめる。重複生成、reload 後の再接続、退出時の解除、描画失敗で起動 record が壊れない実行時 assertion を全て保持する。 |
| `PlayRefusalCatalogTests.RefusalsAreTypedAndUnexpectedOnlyInCatch` | 型の検査を保持し、`PlayRefusal.cs` 自身を除いて Framework の Play（Player サブフォルダも含む）と SampleGame 側に残る Build の製品 `.cs` を走査する。両方が存在して機構 file を実際に走査したことも assert し、`Unexpected` を catch 外で組み立てた箇所を検出する。 |
| `PurposeLaunchSettingsTests.Menus_PerDeclaration_AreReplacedByThePlayEntryWindow` | 既存4つの menu prefix の各 case について Framework Editor と SampleGame Editor の両 assembly を探索し、廃止 menu が無いことを検査する。 |
| `PlayEntryDecisionTests.Row1_TestRunnerScene_PassesThrough_EvenWhenADirectoryPlayWouldBeRejected` | 入口 adapter が実際の Test Runner controller を確認した Scene のみを runner として渡す。同じ `InitTestScene` prefix の通常 Scene では directory-only と再利用 Scene の競合を拒否し、実 runner だけが既存の理由付き素通しになる対照をこの leaf で確認する。実 controller の開始時点は F1 でも観測する。 |

- 実行系は C の独立実行担当。短い Harness checkout で `pwsh tools/s5d2-play-entry.ps1 -RunId <id> -Commit <GO SHA> [-Only <case>]`。新規 driver は F0/F1/F2、非 SampleGame の限定 EditMode を走らせる FT、SampleGame 共存の GT、短い compile smoke を持つ。FT では `Invoke-ScenarioTests -WithGraphics` に AC4/AC6 の fixture 集合を渡し、GT と分ける。既存 `tools/s5a-play-record.ps1 -CheckHostEntry -CheckStateView` は R1/R2、`tools/s44b8-samplegame-overlay-play.ps1` の Prepare→E1→E5E6→E2E4→Cleanup は SG。各 driver は該当版の原出力を保存し、exit 0 単独は合格にしない。
  - GT は同じ隔離 checkout で Editor を起動して先に `EditorUserBuildSettings.activeBuildTarget` を `StandaloneWindows64` に揃え、切替後の import/compile 完了を待つ。初期 Scene は clean で、`EditorSceneManager.playModeStartScene` は未設定に揃える。必要なら隔離 checkout の clean な Scene を開き、Start Scene を解除する。これら三条件の値を Editor の応答として保存し、通常終了を確かめてから同じ checkout の batch テストを開始する。異なる初期状態や Unity の起動間で変化した前提による Ignore は停止して切り分ける。FT の Windows target も同じ方法で確認する。
  - F0/F1/FT: 隔離した同じ fixture の asset と起動 Scene を使い、F0 は登録 attribute がない状態、F1 と FT はある状態で開く。Harness の lease 下で process 起動前に `Invoke-ScenarioCommand` で固定 target の `unity/Assets/SampleGame` と folder meta の tracked 除外を適用し、fixture asset と project settings の差だけを固定 patch で切り替える。対象が登録済み checkout 内で、起動前に SampleGame の file が完全に存在しないことを観測し、残っていれば止める。終了確認・tracked 復元は Harness。compile 成功後に load された assembly 名と fixture の asmdef を採取する。Open Scene → 窓/状態保存の試行 → EnterPlaymode → domain/record/標識の観測 → ExitPlaymode。F0 の新規書込なしは設定・ledger・record・選択・要求・cache の前後で確認。F1 は Domain Reload 無効で二回押し、実 Scene と登録値・record・終了を確認。R1/R2 は reload で旧待ちを閉じ、Domain Reload 有効の実 Play を取る。
  - fixture の固定入力: `AbstractApplicationInitializer` を実装する fixture Runtime、起動用 config、二つのゲーム Scene と SceneResourceMap、Map の Addressables address と Built の logical key、Framework の UICommon Scene とその logical key。観測 marker は既存 `IAssetManagement` と適切な `AssetOwner` で読む。Scene/Map は Editor 操作で作り、fixture 用 EditorBuildSettings、Source 用 Addressables group/profile、Scene GUID と選択対象を適用する。SampleGame の group/Scene 参照が残れば fixture の preflight を失敗とし、F2 は F0/F1 に続ける。通常 checkout は fixture を登録しない。
  - F1 は通常 Scene の接頭辞一致の負例に続き、窓のある Editor の Test Runner API から小さな PlayMode smoke を一件流す。テスト開始・生成 Scene/controller の観測、記録の既存除外理由、テスト結果と退出を保存する。A 時点で現在の Test Framework による開始タイミングは未確認。C の F1 が初回の実確認。失敗時は型の取得、生成順、entry guard を切り分け、実 Runner の識別方法を Phase A へ返す。
  - FT は Unity の batch guard をそのまま通し、Play 要求を送らない。公開だけで作った provider を、製品の `PlayHostAccess` が発見・検証したことを fixture の検査で示す。別の `OneStarMaker.Tests.Editor` 側の観測担当が、その同じ host の宣言を `PlayEntryInterceptor` が使う内部 port factory に渡す。実 base の通常 receipt または単位 index/receipt と固定の編集済み入力を使い、製品 port の `Prepare` → `Plan` だけを実行して結果を採る。factory の選択・準備・planner が spy に置き換わる経路は使わない。観測担当は既存 Framework test friend だけを使い、fixture provider と fixture test assembly の非 friend 性を変えない。
  - `PlayEntryFixture.Tests.PublicPlayEntryTests` と `OneStarMaker.Tests.Editor.Play.PlayFixtureOverlayConnectionTests` のソースと fixture 用 test asmdef は、FT が隔離 checkout へ当てる専用の固定 patch に収録する。後者のソースは patch の適用時に既存 Framework test asmdef の下へ置く。通常 checkout には両クラスのコンパイル対象 file を置かず、空 filter の全 EditMode にも登録されない。FT では公開登録が fixture の `harbor` を返し、SampleGame の assembly が無いことを確認し、期待する両クラスと case を XML で必須にする。
  - F2: 別の fixture checkout/case の空 cache と許可済みの専用成果物 root で public d1 の準備から一回だけ Full build/publish。build 前の fixture asset marker と、source marker の差を固定。取得結果と manifest identity/revision/path を保存し、Built の Play が異なる marker を読んで退出するまで採取する。同じ publish を要する fixture テストに渡せる場合は一回の実 build を共有し、overlay 計画では既存の小さい fixture data で両 base を構成する。
  - SG: 既存 driver が単位 release を取得元に出し、open scenes の複製の安定/解放、local edits の上書き成立、開始→季節→Result と退出を観測。ドライバ内の namespace/assembly だけ更新し、editor log、record、asset/Scene の観測、取得元の manifest、patch と終了証明を保持する。
  - AC2 の限定ケースは、受理時の状態を保存 → domain 再接続用の状態を復元 → 登録が未採用・未準備・不正のいずれか → 起動ログなしで製品の `EnteredPlayMode` callback → `EnteredEditMode` callback の順を固定する。`MarkEnteredPlay` の実入場時刻と一回の終了、次の操作への所有の持ち越しがないことを確認する。観測は、先行ログで `EnteredPlay` になった場合と区別する。実 reload 自体は R1/R2、Domain Reload 無効の連続押下は F1 と分けて観測する。
  - 依頼の対照は `ContentAcquireRequestsTests` の製品 processor の同じ tick で取る。`requestId` と `operationId` が一致する待ちは非 Ready でも結果を一回回収し、待ちの無い `.processing` は非 Ready で rename/delete/claim が全てゼロ。同じ孤立 file を Ready にして初めて従来どおり戻して再処理する。F0 に対応記録の無い既存 `.processing` を置き、前後の名前と bytes も保存する。
  - 公開取消の限定ケースは、取得 A が終了して B が開始した後に A の ID で取消し、B の取消がゼロ。次に B の ID で取消し、その同じ ID の二度目の呼出しも含めて B の実取消は一回。受理済みの B は状態を非 Ready にした対照でも終了できる。
  - F2 と B の短い `Smoke` でも、case ごとの復元を前提に同じ SampleGame 除外、fixture patch、compile 後の assembly 観測を毎回適用する。B の動作確認は `-Only Smoke` で通常の Unity Play 押下と窓の状態読みを一回。実 Test Runner は C の F1 で初回。Build を要する F2、SG、Unity Test は C。未知は SampleGame を外した project の compile/初回ロード/fixture build。A 時点で Harness の同型の Windows 既存運用を静的確認し、現在開いている接続は確認できなかった。新規 fixture の初回 Build/採取は C が F0/F1 → F2 の順で確認。不成立時は配線不備と未対応の検証基盤を分け、fixture 配線を直すか §2 の分割とする。
- 高コスト証拠: F0/F1/F2 の fixture scenario は同一 head の 1 run、上限 50 分（Build/publish/install は F2 の一回、25 分まで）。R1/R2 は 1 run、上限 20 分。FT は 1 run、上限 25 分。GT は既存62クラスと追加4クラスを描画ありで 1 run、Editor の前処理を含め上限 55 分。旧 [S5-b #301](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/301) の全 EditMode 48分47秒、[S5-c2 #368](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368) の限定45クラス903 Passed、[S5-d1 #379](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/379) の限定10クラス122 Passed を規模の対照とした計画値で、今回の集合の実測ではない。SG の単位 publish と 2 Play は 1 run、上限 180 分（既存単位 release は120分、残りは二度の Editor 起動と観測）。判定初回合計の上限は 330 分。SG は freeze 承認の対象としてこの集合と上限を記録する。起動前に同条件の実績と累積を現行 flow で照合する。取り直しは入力に届く条件だけ。期待は provider 宣言、固定 marker、独立した publish receipt/manifest と Scene/asset の観測から導く。
- 保存: driver の `driver.jsonl`、`base/` と `evidence/`、終了ログと Unity XML、固定入力、offline の実行出力を対象 SHA に結び、既存 Artifact Storage で C/C′ へ取得案内。blind 側は所見を入れない。未保存は未保存と記録する。判定 C の照合 script は無し。AC 表の有限事例を原出力で照合する。
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/contract-audit.tests.ps1`、`pwsh tools/docs-audit.ps1`、必要な scenario の dry-run。offline .NET の証拠は該当なし。全回帰ゲートは流さない（[flow.md の現行既定](../../.agents/skills/osm-workflow/references/flow.md#全回帰ゲート)）。誤った実装の別 patch run は無し。人間の目視・美観判定は無し。
- A0/A1 主担当: Codex / OpenAI。高リスクなので C′ のレビューと証拠監査には Phase A / B / C 未関与の担当を予約し、実行担当の割付時に系列・所在と取得可能性を記録する。

### 5.1 A2 の独立レビューと A3 の採否

- A2 の固定入力: §0 の base、A1 HANDOFF SHA-256 `36a0553567ca52f7e294a3a95b71602bdcb4b8f875a80701fd4cff868fe6ef36`。アーキテクチャは別 Codex / OpenAI session で clean detached base と copy を照合。目的レビューは原文 2 欄だけ（SHA-256 `bcf6b0a9130c7b265cb1d741b6a89ff924e5578adb93dfebc36b52538eaa04ed`）を別 Codex session に渡した。初回の担当は他資料も参照したため件数から除き、原文だけを読んだ未関与の担当の結果を採用。代替構成は A0 revision 1 のみを別 Codex session に渡した。各所見の相互共有は無し。同じ系列による共通の見落としはありうる。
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

## 6. Phase B 実装結果

未着手。動作確認は未実施。

## 7. Phase C

- 判定: 未着手

## 8. Phase C′

- 独立レビュー: 未実施
- 証拠の監査: 未実施

## 9. Phase D

未着手。
