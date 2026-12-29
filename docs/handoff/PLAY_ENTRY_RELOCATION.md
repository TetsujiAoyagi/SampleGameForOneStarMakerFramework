# S5-d1　ゲームから Build の内部参照を外す

## 0. メタデータ

- type: slice
- status: 判定 C GO、証拠監査 PASS、所見の突き合わせ完了。次は owner のマージ判断。
- branch: codex/s5-d-play-entry
- implementation base commit: 1d328ce9b348d16d484a6c37a99cca474efcac26
- implementation head commit: 01c52704d8669670ba6ebb8242adb6dd2cbae06c
- A3 凍結記録: 2026-12-29、owner がこの作業の引継ぎ指示で `0c025a917a9636130992956adb73d1f12ac9e401` の S5-d1 revision 1 と §5 の検証計画・実行予算を承認。外部計画レビュー2巡の反映済み版。凍結に伴う設計・受け入れ条件の変更なし。
- risk: high（公開 API と assembly 境界）
- owner: root
- created: 2026-12-29
- expires: 2027-02-28 または Phase D
- harvest to: Architecture 18 章、unity/Assets/README.md、EDITOR_WORKFLOW_PROGRAM §5
- task: s5-d（d1）。tracked。Phase A snapshot と初回 B result は後続担当が取得・閲覧・照合済み。修正後の完全実装差分と B result、判定 C の原記録はローカル固定（未昇格）し、別の監査担当が両方を取得して全 entry の hash と閲覧を確認済み。判定・監査の所見は盲検入力とは別に保管。取得案内はこの PC の進行役から引き渡す。
- 引継ぎ票: owner のマージ判断。実装 head `01c52704` の検証対象はローカルの `evidence/s5-d/1` からも到達可能。次の担当は起動指示の引継ぎ commit、clean な専用 worktree、PR #379、§0 の implementation head とローカル Evidence 取得案内を照合する。Phase D、task 終了と S5-d2 は未着手。

## 1. 目的と対象外

- 目的: OSM を使うゲームが、Build の内部実装への特別なアクセス権を持たずに、宣言から選んだ内容へ起動に必要な資源を加えられ、SampleGame の通常・単位・手元編集・検証用の各経路で選択と配信の意味が保たれるようにする。
- 利用者: OSM を自分のゲームに組み込む開発者と、SampleGame で Build や Play を使う開発者。
- 現況: [親計画](EDITOR_WORKFLOW_PROGRAM.md) G3。Selection と Materialization が SampleGame.DependOnAll.Editor を friend にしている。BootstrapComposer が plan と snapshot を再構築し、Bs4FixtureComposer が smoke の prefab を追加する。SampleGameUnitReleaseBatch は internal の DefinitionAssetGuid を集計する。DirectoryBootstrapKeys は実際には SampleGame.DependOnAll にあり、文字列もゲーム固有。起動資源の役割は共通でも値は host 所有。
- 問い: この三経路でゲームの製品 assembly から両 friend を外し、選択を壊さず公開契約で準備を終えられるか。
- 最低条件: 元の選択・除外・欠け・依存と要求、単位の集計、既存の起動 key が保たれ、衝突を拒み、任意の plan の作り直しをゲームに許さない。通常と単位と上書きでは UI と map、smoke ではさらに probe を含む入力ができる。
- 対象外: Play の登録・表示・ログと実 Editor の対照は S5-d2（親 §4.1・§5・D-1 の残り全部）。任意の入力から Build する X6、出力制限の一般化 X7 は ASSET_BUILDSYSTEM_INDEPENDENCE、hook は S5-e。C2 の表示改善は親 §8。実 Player や配信物の作り直しは要求しない。
- 制約: Game → Framework の一方向、Editor 内で完結。既存の生成物・設定・起動値・終了コードを保つ。親 §7 の Play 入口の置き場は owner が既存 OneStarMaker.Editor を指定。未決事項なし。

### UC と入力

| 操作 | 開発時に host が決める理由 | 実行時に人が選ぶ物 | 自動 |
|---|---|---|---|
| 組込み | 宣言・node tag policy はゲームの選択規則。UI Scene と map の所在、論理 key・表現は Runtime の読み先、出所名は追跡のため | なし | GUID、閉包、必須数、選択・除外、単位別の所有 |
| 通常・単位 Build、Verify、local edits | 既存の登録と出力先を流用 | 目的と経路、必要時の base は遊ぶ内容を決めるため | 非編集は厳格、編集だけ欠け許容。人は補助 root を列挙しない |
| smoke | host が検証 prefab の場所・論理名・出所を指定。実行ごとの照合に token が要る | 既存の smoke build だけ | host が生成・token 発行・削除。通常は追加なし |

目的との照合で新しい実行時入力なし。production に test の GUID 注入を要求しない。

## 2. 意思決定と受け入れ境界

### 不変条件と探索

- I1 ゲームから任意の selected や依存を捏造できる新しい口を作らない。宣言の選択外に加えるのは UI・map のほか、厳格版だけが許す自己完結した検証用 prefab 最大一件。API は実体・件数・依存・衝突を検査する。検証への用途限定と結果の渡し先は host の責任で、API は宣言名や後続の BuildContentRequest の用途を制限しない。現行二つの composer の internal ctor、内部 builder、batch の node、全 SampleGame 製品の型名参照と AssemblyInfo を探索。拡張・別名・条件コンパイルの漏れはコンパイルと実 assembly で確認する。
- I2 選択済み・除外済み・欠けた候補を新しい資源が上書きしない。Compose は元 snapshot への衝突しか見ず、追加同士や別の plan と組む余地がある。BuildUnchecked、unit Prepare、通常/単位 OverlayPorts の Prepare、smoke の callback を調査。公開口で選択から同じ入力を使う。
- I3 編集用の欠け、出所、単位所有の件数を落とさない。BootstrapComposer は Absences を渡すが Bs4FixtureComposer は渡さない。共通化時に後者へ寄せると overlay が壊れる。Graph の再生成も definition GUID を失いうる。調査の終点は BuildContentRequest / Plan 呼出と結果 file。生成後の Player、実配信は未確認。
- 成立条件 S1 異なるゲーム値でも公開の口で UI と map が各一件加わる。S2 SampleGame の各経路が同じ準備結果を消費し smoke だけに probe が加わる。S3 両 friend の撤去が継続的に検査される。

### 受け入れ条件

| ID | 主張 | 合格と反例 |
|---|---|---|
| AC1 | I1 S3 | ソースと実 assembly の friend は両方とも OneStarMaker.Tests.Editor と SampleGame.Tests.Editor、Selection だけ加えて OneStarMaker.Build.Materialization。順不同で完全一致し、重複・欠落・別名を含む追加は不可。製品に迂回 friend・反射・ctor 公開なし。contract-audit は一方の違反でも非零で対象を報告 |
| AC2 | I1 I2 S1 | 実 map と UI、非 SampleGame の key・出所で公開口を呼び、登録した二件だけを元の selected に追加。stable は logical + "/" + 表現、Representation tag、ExactlyOne、provenance は出所と logical、物理 GUID と閉包は実 asset と一致。選択失敗時は追加資源を読まず issue を保つ。参照不能、型違い、GUID 往復不一致、閉包取得失敗は結果を返さない |
| AC3 | I2 I3 | 既存全候補または追加同士で stable/logical/physical の一つでも一致、既存 requirement の logical、依存 root GUID、欠けた root との衝突、同一次元の値の矛盾は合成全体を拒否。全 root の Entries を横断し同じ GUID・同じ正規化済み path の共有は可、別 path は不可。closure が非 null でも issue が一つあれば不可。最終追加だけ失敗しても入力不変、部分結果なし。元 request・selected・excluded と理由・タグ・出所・graph・requirements・dependencies・Absences は全値保持。既存の順序規則を守る |
| AC4 | I3 S2 | SampleGame の通常・単位と両 overlay で同じ宣言の選択と bootstrap、元の resolution.Requirements を渡す。欠け許容の経路で欠けた selected の記録を残し、厳格経路で同じ欠けを成功にしない。選択失敗は PurposeSelectionException と batch 既存コード、build・release なし。単位結果 commonDefinitionAssets は graph の非 null GUID の ordinal distinct のうち owner が common の数。重複、非 common、owner なしを加算しない |
| AC5 | I1 I2 S2 | SampleGame が smoke にだけ渡す追加は bs4:fixture:prefab、宣言の主表現、bs4-fixture と token、生成 prefab GUID・path の自己一件だけ。通常・遊べる Player・単位・編集には混ぜない。異なる token、bootstrap と衝突、無効 prefab、他の content 依存を持つ probe の対照。token は空白・前後空白を拒み、有効ならそのまま。正常終了・marker 設置直後を含む失敗後とも、所有した root とその .meta が disk と AssetDatabase に残らず、外からの refresh なしで同じ場所の次の smoke 準備が成功する。所有不明・回収不能なら理由を報告して停止し、未所有の内容を変更しない |

### 分割と停止

合成は選択後に何を加えてよいかという独立の変更理由を持つ。登録の発見順・reload・窓や実 Play の失敗とは別に反証でき、元の assembly のまま先に両 friend を閉じられる。3 経路の一つでも残すと権限を外せないのでここは一括。d2 の入口・D-1 と実機の保証は親 §5 に残し、d1 だけで G3 完了にしない。上位の §2.2 の key 所有の記述は §1 の実測で訂正する。

全 AC を満たし致命的反証なしで判定 C GO、失敗は NO-GO、証拠欠落は未判定で止める。監査 PASS 前に次へ進めない。A3 後の例外承認・決定記録なし。未決事項なし。2026-12-29 の open PR 15 件（#264〜#378 の open 分）の files に対象との重複なし。B 前にも develop と open PR を再確認し重なる作業の Phase D を待つ。

## 3. 責務マップ

M = OneStarMaker/Scripts/Editor/Build/Materialization（namespace OneStarMaker.Editor.Build.Materialization、assembly OneStarMaker.Build.Materialization）。既に Selection の friend で gateway と snapshot の所有元。G = SampleGame/DependOnAll/Editor/Build。全て Editor、main thread の同期一呼出。戻り値は呼出側所有の不変値。購読・永続化・新しい static 状態なし。

| file（.cs、現行→概算） | 責務、依存、境界 |
|---|---|
| M/SceneResourceBuildPreparation 0→100 | 公開の準備。map path から実 map を読む → materializer → resolver → 合成。結果と失敗の変換だけ。asset 経路で test |
| M/BootstrapAssets 0→85 | 公開の不変入力と結果型。値検査は pure。可変 collection や ctor による結果組立を渡さない |
| M/BootstrapAssetReader 0→80 | Editor I/O。型、GUID、実依存を既存 gateway/builder で取得、pure 側に検証済み root を渡す。asset の変更・解放をしない |
| G/BootstrapComposer 136→M/BootstrapComposer 約140 | internal。合成と衝突規則のみ。plan・snapshot の対を一括で返す。合成入力で単体検査。既存 meta を伴う移動 |
| M/SceneResourceUnitLayout（272→280） | 公開の CountCommonDefinitionAssets(snapshot,layout) で所有照合を集計。割当規則の隣で pure に検査。GUID の setter・内部 node は開かない |
| Selection と M の AssemblyInfo（各12行前後から−1 と注釈）・tools/contract-audit.ps1 380→450 | 可視性と復活検出。既存検査の報告規約を保ち、検査10を専用関数に分離し属性の文字列を消す正規化の前に検査する |
| tools/contract-audit.tests.ps1 258→330 | 既存の一時 repo に両 asmdef と AssemblyInfo.cs を置き、検査10と機械出力を実コマンド経由で検査。fixture の寿命は既存の一試行 |
| G/SampleGameBootstrapContentComposer 37→25、Bs4FixtureComposer 57→20 | host の値から入力を作るだけ。旧 pure 呼出は test 側に移す。ゲーム固有の key と token を M に埋め込まない |
| G/SampleGameContentBuild 246→220、SampleGameUnitReleaseBatch 252→242、SampleGamePlayerBuildCoordinator 356→320 | 既存の各呼出先。準備の共通呼出と失敗変換、単位の結果、smoke の生成・finally をそれぞれ所有。汎用の compose callback は probe 指定に置換。既存の公開 Resolve は選択だけを維持 |
| G/SmokeProbeScope 0→180 | probe の作成と回収を coordinator から移す。Editor I/O は smoke 一回の寿命に閉じる。位置・リンクと内容の検査、直接除去、disk と AssetDatabase の不在確認を含む。同じ所有期間の取得と解放なので一つに保つ |
| OneStarMaker/Tests/Editor/Build/BootstrapPreparationTests 0→230、SampleGame/Tests/Editor/Build/PlayPreparationTests 0→320 | 前者は pure 衝突と失敗行列、後者は実 asset と host 配線、同じ隔離先を用いる回収失敗と再試行の対照を含む。test ごとの一時資源は finally で自分だけ回収 |
| 同 SampleGame tests の SampleGameBootstrapContentComposerTests 113、Bs4FixtureComposerTests 172、PlayHostBindingTests 671、BuildContentDirectoryIntegrationTests 506、PlayHostBoundaryTests 110、SampleGameUnitReleaseBatchTests 234（各±20）、BootstrapTestInputs 0→45 | 旧 synthetic Compose 呼出を test 内だけの adapter に寄せ M internal を既存 test friend で呼ぶ。assert は維持。機構一覧から移動済み一件を外し52件に、SmokeProbeScope.cs は Host に加え、移設先も禁止値検査。batch は件数観測を追加。大きな既存 fixture は呼出置換のみ、独立の検査は新規へ |

新規 file は上記の依存・test 境界で分ける。データ型同士と同一の衝突判定はさらに分けない。asmdef 変更なし。

## 4. 実装計画

1. M に public static SceneResourceBuildPreparation.Prepare と PrepareAllowingAbsentSources を置く。引数は BuildPurposeDeclaration、IBuildNodeTagProvider、BootstrapAssets（UI と map の asset path、各 logical key、共通表現、出所）。厳格版だけ任意の BuildProbePrefab（path、logical key、出所、token）を受ける。probe の表現は宣言から導く。BuildProbePrefab と厳格版の XML コメントに検証用・最大一件・自己依存のみ・用途管理は host と明記する。全文字列は空・周囲空白不可。任意の候補リスト、GUID、外部の plan/snapshot は受けない。型付き実 asset と一致する path を要求。既存の AssetDatabase としての読取だけを使いゲーム用のロードを加えない。
2. 公開の PreparedSceneContent は Resolution と合成後の Plan / Snapshot の getter。選択失敗は両方 null で issue を残す。materialize と追加資源の失敗は理由つき InvalidOperationException。不正引数は ArgumentException 系。選択成功後だけ root を解決し、追加同士を含め照合してから一度だけ対を作る。probe は content 依存が自身だけと確認する。graph と欠けをそのまま渡す。
3. 追加の型は SceneAsset、SceneResourceMap、prefab 本体の GameObject。AssetDependencySnapshotBuilder の issue と全 root の GUID/path の整合を別々に検査。比較は ordinal、GUID は小文字、path は既存 builder と同じ区切り。診断に対象の logical key または path と原因を含める。欠け許容も追加分には適用しない。snapshot の ExactlyOne は resolution.Requirements（到達の記録）に足さない。
4. G の全経路を切替。既存の出力先・識別子・環境変数・モード・overlay の base と clock・要求・エラー種別・ログの判断材料を保つ。テストからも旧本体を経由しない。friend を削り、runtime log の一時 friend は d2 まで維持。audit と test を足す。
5. SmokeProbeScope は作成前の前回分と finally の今回分を同じ手順で回収する。製品の対象は Assets/OneStarMakerGenerated/BS4 に固定。テストは一意の隔離先だけを渡す。marker 設置から Configure、Save（null も失敗）、準備、build までを例外時も回収し、一時 GameObject も必ず破棄する。
   - 作成前（前回分の処理前と処理後）にも、固定の基点から対象までの位置・親のリンク・単独の .meta を確認する。root がなくても親や対象がリンク、または所有不明の .meta があれば一切書き込まず停止する。
   - 削除前に対象の正規化済み位置、親から対象までのリンクなし、専用 marker（.bs4-fixture-owner の値が BS4-FIXTURE-V1）、内容が marker と Bs4Probe.prefab および各 .meta だけであることを確認する。他の項目・子 directory・リンク・所有不明の単独 .meta は触らず停止する。
   - AssetDatabase.DeleteAsset の戻り値と残存を別々に見る。未 import 等で false かつ root が残る場合は所有を再確認し、存在するものを prefab とその .meta → marker の .meta → root の .meta → marker 本体 → 空の root（非再帰）の順で直接除去する。途中で失敗したら後続を消さない。root の .meta が消せなければ marker を残し、次回は所有を再確認して回収を再試行する。marker 除去後に空の root を消せなかった場合は、次回も所有を推測せず停止する。
   - 直接除去後は AssetDatabase.Refresh で同期し、全経路で disk（root と .meta）と AssetDatabase（IsValidFolder と prefab の読取）の両方で不在を確認する。削除失敗・残存は元の例外とともに報告し、次の生成へ進まない。
6. Game→Framework の一方向、Editor 依存隔離、#nullable enable、record 禁止、Unity Object は == null、Task.Delay / Thread.Sleep 禁止、path-budget 遵守。SceneState、Update、ILogger、資産寿命、既存 asset は変えない。テスト用資源は Editor API で隔離して作る。設計外の public・friend・依存・寿命・失敗契約が要る場合は A へ。単なる配線・診断文の適応は B で記録。

## 5. テストとレビュー計画

T0 は pwsh tools/contract-audit.ps1、pwsh tools/contract-audit.tests.ps1、pwsh tools/docs-audit.ps1。AC1 は前二つの成功を必須とする。検査10は既存の worktree 列挙と所属判定で両 asmdef の名前・場所の一意性を確認し、各 assembly の全 .cs で InternalsVisibleTo を調べる。コメントを除き、改行・完全修飾・Attribute 接尾辞に対応し、解釈不能な指定を無視しない。対象や必須属性の欠落も error。AUDIT_RESULT と既存の path budget の assert を checks=1,2,3,4,5,6,7,8,9,10 に揃える。自己検査は AC1 の正例、各 assembly 単独の復活、別名の製品 friend を別 file に追加、重複、許可名・asmdef・AssemblyInfo の欠落を含む。C は実属性・公開型と差分も照合する。

新規テストの完全名は F = OneStarMaker.Tests.Editor.Build.BootstrapPreparationTests、G = SampleGame.Tests.Editor.Build.PlayPreparationTests に下表の member を連結する。各行の全 case を必須とする。

| AC | test と観測 |
|---|---|
| 1 | F.FriendBoundary（実属性と公開面）、G.PublicPreparation（public のみで非既定値を渡す） |
| 2 | G.PublicPreparation、G.BadAssetStops、F.SelectionFailure（届かない後段も count）、F.BadClosure |
| 3 | F.CollisionMatrix、F.PreservesInputs（合成前の値を別に控え、失敗後も比較） |
| 4 | G.Routes（実 map、両 overlay の Plan 引数、単位と通常の request）、G.SelectionStops、F.StrictAndAbsent、F.CommonCount、既存 unit 2 class、SampleGameBuildPurposesTests |
| 5 | G.ProbeOnlyForSmoke（生成と失敗時の回収を build の直前で打ち切る内部 delegate で観測）、G.ProbeCleanup、F.ProbeCollision、既存 Bs4FixtureComposerTests、PlayerBuildKindDefinesTests |

### 経路と観測点

- G.PublicPreparation は production の SampleGame.DependOnAll.Editor に置く通常の準備関数を共用し、別 key・出所を渡す。test assembly 自体には既存 friend があるため、これだけで公開性の証明にしない。両 friend 撤去後の製品 compile と公開シグネチャの照合を合わせる。F.FriendBoundary は両 assembly の全 InternalsVisibleToAttribute を取得し simple name を ordinal で AC1 と照合。d2 の無 friend fixture は別ゲート。
- G.Routes は spring-full と spring-planner-whitebox を使い、既存 Resolve と map から元の選択・要求、DirectoryBootstrapKeys から追加の期待を独立に出す。同じ設定を一度組み立て全経路に渡す。通常は BuildUnchecked の coordinator.Build、単位は Stages.Release への BuildContentRequest、両 overlay は Prepare 後 Plan を呼び、ContentOverlayPlanner.Plan の二つの overload と同じ引数を取る delegate で受ける。production は当該 method group、test は記録後専用例外で止める。差し替えは internal overload の呼出単位に限る。PlayHostBindingTests の install 例と public ContentUnitOverlayBase の異なる revision を使い、base、供給 Scene、contentSet、root、宣言、要求、plan と snapshot、該当時は mode、layout を比較。通常は宣言名、単位は Full と実 layout、編集は既存 suffix を確認。選択失敗は存在しない root の宣言で各後段 0 回、batch は ExitSelectionFailed (3)。unit は Stages.Prepare から同じ失敗を返す。経路を通さず引数の期待だけを組む test は不可。
- F.StrictAndAbsent は MaterializeAllowingAbsentSourcesTests と同じ偽 gateway で選択対象一件の file を欠けさせ、M 内部の同じ処理へ注入する。実 asset は消さない。前者は合成前停止、後者だけ同じ欠けを保持。G.Routes で両 overload が欠け許容へ接続することを呼出記録と差分で確認。F.CommonCount は重複 GUID の graph、G の既存 batch test は結果 file、SampleGameUnitLayoutTests は実 map で照合。
- G.ProbeOnlyForSmoke は上記の build 呼出直前まで同じ処理を通し、smoke と playable の差を読む。G.ProbeCleanup は一時 root で marker 設置直後・保存失敗・準備失敗を注入し、各回収直後に AC5 の不在と同じ場所での再作成を確認する。実 Editor の未 import と保存済みの両方に加え、削除が false で root を残す場合を呼出単位の内部 delegate で強制し、直接除去と前回分の回収を確認する。root の .meta の削除だけを一度失敗させ、marker の値が保たれ、新規生成が止まり、失敗を解除した次の呼出で回収と再作成が成功することも確認する。親リンクと root 不在の組（属性読取を注入）、単独 .meta、marker 不一致、未知 file、削除不能では未所有の内容が不変で生成 0 回と確認する。F.BadClosure は非 null + issue、F.CollisionMatrix は別 root の子同士の対照も含む。実 build の起動や人の目視は不要。

BuildContentDirectoryIntegrationTests は Content build と PlayMode の往復を含む。変更を test adapter への同じ引数の転送だけに限り、コンパイルと差分で照合し、合成結果は AC2〜4 で直接確認するため限定 run から外す。入力や assert、実行順に差が出る場合はこの除外を使わず A で範囲と費用を見直す。

起点 filter は BootstrapPreparationTests|PlayPreparationTests|SampleGameBuildPurposesTests|PlayerBuildKindDefinesTests。判定 C は次を一つの -Filter とし pwsh tools/Harness/watch-unity-run.ps1 -Filter '<filter>' -WithGraphics -OutputRoot <空の出力先> で固定 head、Editor を閉じた Windows、ProjectVersion の版で実行。B も起点と変更参照先に限定。既存 class の全通常 case を含め、Explicit の build/scenario は選ばない。

~~~text
^(OneStarMaker\.Tests\.Editor\.Build\.(BootstrapPreparationTests|Bs4FixtureComposerTests|SampleGameBootstrapContentComposerTests)|SampleGame\.Tests\.Editor\.Build\.(PlayPreparationTests|SampleGameBuildPurposesTests|PlayerBuildKindDefinesTests|PlayHostBoundaryTests|PlayHostBindingTests|SampleGameUnitLayoutTests|SampleGameUnitReleaseBatchTests))\.
~~~

watchExit 0、当該 step passed / exitCode 0、自然終了、XML の全指定 leaf 存在・Passed、failed/skipped/inconclusive 0、起動前に test 定義から控えた class・method・case 一覧と照合。開始前に Harness README 停止規則を読む。各 T1 上限20分、B と判定各1回、初巡合計40分。実測を含め flow の費用規則を再確認。全回帰ゲートは流さない。offline .NET、patch、高コスト証拠、動作確認対象、照合 script はなし。EditMode とソースで閉じ、判定担当が XML・ログ・step・差分を直接読む。新規 test は未実装、Unity での成立は未確認。B の限定確認後、独立した初回判定は Phase C。経路不成立は基盤と実装を切り分け条件を削らない。固定 head の原記録を Evidence として保存し、C′ は別の未関与 session に完全差分と凍結条件・原記録だけを渡す。

## 5.1 A2 と A3

2026-12-29。主担当と A2 三担当は OpenAI Codex（GPT-6 系）の別 session。会話を継承せず、相互の回答を渡さずに回収。同系列に共通の盲点がありうる。C′ は今回未関与の新規 session を確保する。目的・利用者原文は変更なし。

A2 base は 0540d3daee7d1d0191efa6a9659d93aa5b871b86 。公開前に #374 を含む develop を取り込み、§0 の実装基点を更新した。差分は Unity の試行記録と関連するテスト・CI・文書で、対象の製品コード・検証の引数・合否の条件は変わらない。記録開始に失敗して起動できない場合は基盤不成立とする。設計と受け入れ条件に影響がないため A2 は再実施しない。

| 担当・入力 | 採否と理由 |
|---|---|
| 目的のみ（原文 SHA-256 2E83A8768A8139801E56F07321963055C39C2E35B6D6C5E4094347762091F763） | 採用。製品で公開口を実際に使い、未選択の混入・単位の拡大・補完・二重追加を入力で検出、欠落箇所も診断する。再入力、汎用の選択拡張や別配信機構は作らない。実起動での供給元の実証は d2。全単位同梱の新規規則は不要で既存 layout を保つ |
| 代替構成（A2 base の clean detached、A0 SHA-256 3C6006D2BC929C5A265D2AD24BC8CE67B2789B1DB013D8668FDDE0CAA5BF90D9） | M で選択一回、集計だけ公開、追加同士の衝突拒否、probe 自己依存、欠け・要求の分離を採用。任意 plan は別宣言や部分集合が混ざるので不採用。外部 snapshot も受けず、map の path と選択入力の取り違えを防ぐ |
| 構造・検証（A2 base の clean detached、A1 SHA-256 8CF2F963EF29D4887681327D283F1C2E41F22C30655B47CB194A00A1FAEE4DA4） | 三件採用。単独の builder で拾えない閉包間の衝突と issue を AC3 に追加。Prepare だけでは空の要求を検出できず両 Plan と request の実引数まで §5 を拡張。CreateProbe が try 外のため所有後の失敗を AC5 と §4 で閉じる。d1 の分割・配置は支持 |

構造担当は同一 base と統合案 SHA-256 48FDB1D967C7A380A879D55BEA86556102158D5158364B1633C3D6F14BBC2E02 で、§5.1 を除き三件の反映差分を再確認。全件解消、新規阻害なし。指摘に従い SmokeProbeScope の分類を §3 に明記した。目的・利用者と代替構成の前提に変更なし。

親 §5 で d2 を割り当てた。C2 の R4-1 は公開操作の確認世代を検査する d2 へ、R4-3・R2-1・R2-2 は表示改善まで保留。外部計画レビューの記録は以下。

### 外部計画レビュー 1 巡目

[PR #379 のレビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/379#pullrequestreview-6538841585) は e9d31d6d91a8bf0f99db21e4bd56f2bd8c65bf12 に対する Claude Code（Anthropic 系列、別 session、採否を読んだ静的レビュー）。6 件を採用した。

- P1 は未 import 時に回収呼出だけでは残存を排除できないため、AC5 と §4・§5 で所有確認、限定した直接除去、再試行を規定した。実機での再現は未確認。
- N1・N2 は既存の検査番号の固定と別名の friend の見落としを防ぐため、自己検査を T0 に加え、実属性とソースに同じ許可一覧を適用する。
- N3 は I1 に検証用の一件と用途管理の責任を明記。N4 は選択と Player 設定の二組を加え、重い統合検査の除外根拠を §5 に記した。N5 は親 §2.2・§2.3・§3・§7・§8 を §5 の分割と揃えた。
- 所有資源の回収と検査経路が変わるため構造担当が A2 base と修正案 SHA-256 84E26C32031D94B059501FC7C60789E006F5EA4AD67386DEF9774345D3E692C3 を照合し §2〜5 を再確認した。検査10と filter に阻害なし。親リンク先への生成を防ぐ指摘を採用し、作成前の拒否と対照を追記した。目的・利用者の原文と代替案の責務配置は変わらず、両観点の再実施は不要。

### 外部計画レビュー 2 巡目

[PR #379 のレビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/379#pullrequestreview-6538923485) は同じ Claude Code 担当が 14a3f82277698abe7944c89a67cd9ce2fb3d6376 で前巡の指摘と修正差分を静的に確認した。P1 と N1〜N5 は解消、新規の阻害なし。外部計画レビューは完了。以下は主担当が採用した非阻害の指摘で、Unity での確認は未実施。

- R2-1　直接除去の途中で root の .meta だけが残ると、次回は所有を証明できない。§4 で marker 本体を .meta より後まで残し、§5 に削除失敗と再試行の対照を追加した。
- R2-2　§3 で所有確認・回収とその失敗対照を見込み、SmokeProbeScope は約180行、PlayPreparationTests は約320行に更新した。実装前の概算である。
- AC5 の所有確認・残存時の停止を具体化した。公開面、責務配置、所有期間、合否の境界は変わらず、A2 の再実施は不要。

### 凍結時の照合

2026-12-29、PR head・origin・専用 worktree が承認対象 `0c025a91` に一致。`develop` の `b2ab09f2` までの差分は Harness 自己検査3本と offline matrix の digest 更新で、d1 の製品範囲・限定 run の入口と条件に影響なし。open PR 14 件の変更ファイル（#379 を除く）に実装対象との重複なし。implementation base は §0 の値を維持する。

owner が既知の `-nographics` による VFX 25 件の Inconclusive を受容したことを記録する。§5 は描画ありの限定 run を要求し、この受容を今回の合否に適用しない。

## 6. Phase B と動作確認

2026-12-29。実装は新規の OpenAI Codex（GPT-6 系）セッション。検査10と smoke の生成・回収は同系列の実装補助が担当した。着手時に凍結 commit、clean な専用 worktree、Draft PR #379 とその base `develop` を照合した。Phase A の固定仕様を取得し、task、revision、base/head、manifest と同梱2文書の SHA-256 を照合した。固定仕様の取得から実装結果の記入まで約24分。

- Framework の Materialization に、宣言の選択から型付きの実資産を使って plan と snapshot を準備する公開口を置いた。選択の元の要求と、追加資源の ExactlyOne はそれぞれの結果に保持する。合成は該当する全候補と依存閉包の衝突を調べてから一括で行う。
- SampleGame の通常・単位・両 overlay・Player 経路を新しい準備口に接続した。両 overlay の Plan は base 型付きの呼出単位の delegate で実引数を検査する。単位の定義アセット数は公開の集計を使う。smoke の prefab は所有が確認できた専用 root だけで作成・回収し、build と回収が両方失敗した場合は両方の理由を保持する。
- Selection と Materialization の製品 friend を削除し、source の検査10と実属性のテストを追加した。旧合成を使うテストはテスト用 adapter へ付け替えた。凍結条件を変える新事実はなかった。

| 確認 | 実測と結果 |
|---|---|
| T0、実装 head `acf9a17c` | §5 の三本とも exit 0。contract-audit は検査1〜10、error 0・warning 0、15.44 秒。自己検査は39件成功、57.28 秒。docs-audit は既存の警告8件、4.66 秒。 |
| T1 初回、修正前 `c53a34cb` | §5 の10クラス・122 leaf を起動前に記録し、Unity 6000.6.9f1、EditMode、描画ありで起動した。Unity の原ログで統合テストの名前空間参照に CS0234 を確認。XML は生成されず、runner・step は exit 1、watch は exit 0、強制停止なし。step は Unity log の共有違反を記録したため compiler error の詳細は原ログを正とする。監視179.01 秒、Unity process 174.04 秒。 |
| T1 修正確認、実装 head `acf9a17c` | テストの adapter 呼出を完全修飾し、単位 batch fixture の定義 GUID を実際に単位所有が割り当てられる入力へ修正した。起点4クラスと変更先の `SampleGameUnitReleaseBatchTests` の計5クラスで、同じ Unity・EditMode・描画あり、watch 上限15分で実行した。事前一覧と XML の全78 leaf が一致し、78 Passed、failed・skipped・inconclusive 0。watch・runner・step・Unity は exit 0、自然終了で終了後の残存 process 0。監視151.71 秒、Unity process 146.77 秒、NUnit 45.31 秒。初回と合わせた監視実費は330.72 秒。 |

修正後の B 実行で未観測の44 leaf は `Bs4FixtureComposerTests`、`SampleGameBootstrapContentComposerTests`、`PlayHostBoundaryTests`、`PlayHostBindingTests`、`SampleGameUnitLayoutTests`。判定 C は §5 の実行対象を用いる。`BuildContentDirectoryIntegrationTests` は元の引数を adapter に渡す変更で、修正確認の Unity 起動時にコンパイルした。Explicit の build/scenario と全回帰は対象外。動作確認は対象なし。

T0 の標準出力・標準エラー・終了コード・所要と、両 T1 の起動記録・事前 leaf 一覧・watch/runner 記録・step・Unity log、および修正確認の XML と照合記録を別保管した。B result snapshot の保存と取得案内は進行役へ引き渡した。判定 C の結果は §7 に記録する。

**動作確認（別の OpenAI Codex セッション）。** 対象 `acf9a17c`。凍結仕様と実装の照合結果は `対象なし`。AC1〜5 はソース・監査と限定 EditMode で観測し、batch 外の操作・実行時・目視に該当する条件がない。固定した B result、差分、原記録を取得して対象版と hash を照合した。次は発見 C と独立レビュー。

**B 差し戻し（別の OpenAI Codex セッション）。** `01c52704` の修正は監査と自己検査の2本。検査10が `.asmref` の名前・GUID と最寄りの所属境界を解決し、Editor の条件構成ごとに属性別名と許可名の過不足・重複を照合する。候補ファイルで追加の条件シンボルがアセンブリあたり8個を超える場合は、対象を報告して非零にする。T0 は3本とも exit 0。契約監査 error 0・warning 0（17.10秒）、自己検査47件成功（75.36秒）、文書監査は既存警告8件（4.43秒）。Unity 側に差分が無いため、差し戻し中は Unity を再実行せず、判定 C に凍結済みの限定 run を引き継ぐ。`PlayPreparationTests` は host 経路と所有資源の回収ケースを同じ fixture の別 partial ファイルに置いた。回収の入力・後始末を独立して読めるようにした構造上の適応で、テスト対象クラスは同じ。

## 7. Phase C

発見 C は別の OpenAI Codex セッション。`acf9a17c` の AC1 に、`.asmref` 経由の属性を見落とす阻害1件。外部実装レビューの I-1 と同一。`01c52704` の修正差分を当該担当が確認し解消。未解決の阻害なし。初回の発見側契約監査は exit 0。修正後の T0 と再レビュー所見は別保管。

外部実装レビューは `acf9a17c` を対象とした Claude Code の所見。I-1 は採用。I-2 は回収停止後にディスクを手動で片付けた際の AssetDatabase の自動同期であり、凍結した所有確認と回収経路の範囲外の改善として保留。I-3 は §6 に配置理由を記録した。

判定 C は実装と別の OpenAI Codex セッション。固定 `01c52704` で §5 の T0 三本は exit 0。契約監査 error 0・warning 0、自己検査47件、文書監査は既存警告8件。`watch-unity-run.ps1` を §5 の固定 filter、描画あり、Unity 6000.6.9f1、EditMode、上限20分で1回実行した。実行前に C# から確定した10クラス・122 leaf と XML が完全一致し、122 Passed、failed/skipped/inconclusive 0。watch・runner・step・Unity は exit 0、台帳と CIM で自然終了を確認。試行 ID `2c4d7fc4-e3a1-46c6-80fb-8f7eb8f989e2`、watch 129.32秒、Unity 124.17秒。B を含む watch の実費は460.04秒。

判定 C は GO。実 assembly の friend 許可一覧と公開口、追加資源と依存の衝突拒否、通常・単位の request と両 overlay の実引数、probe の所有確認・回収・再試行を凍結した範囲で確認した。判定必須の未実施なし。全回帰ゲートは流さない。

## 8. Phase C′ と Phase D

独立レビューは新規 OpenAI Codex セッションが、PR と他担当の所見を含まない固定入力で実施。この PC で別系列の認証が成立せず、実装と同系列の共通の盲点は残る。`acf9a17c` で AC1 の条件分岐・属性別名と `.asmref` 経由の所属に阻害を指摘。修正経過で Editor 限定構成の必須属性欠落も併せて確認し、`01c52704` の固定差分で全件解消、新規阻害なし。

証拠の監査は、実装・判定・事前独立レビューに未関与の新規 OpenAI Codex セッションで実施。PR・他所見・判定結論は入力に含めず、ローカルの実装・B bundle と判定原記録 bundle を別担当が取得。固定 head `01c52704` の完全実装差分、各 bundle の全 entry、C# から独立に導いた122 leaf、XML と試行・終了記録を照合し、AC1〜5 に証拠の欠落なし。監査 PASS。進行役が判定 C と監査所見を突き合わせ、対象 head・件数・合否が一致し、未解決の阻害なし。実装後に変えたのはこの HANDOFF の記録のみ。

残存事項は §7 の I-2 の手動片付け後の同期。実 Player・配信と Editor Play の確認は凍結対象外。Phase D、task 終了と S5-d2 は未着手。
