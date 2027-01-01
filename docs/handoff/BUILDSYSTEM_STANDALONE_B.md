# BuildSystem 独立化 B — 共有版に重ねる上書きを、食い違いを黙らせずに作る

[独立化の計画](BUILDSYSTEM_STANDALONE_ENTRY.md) §4 の工程 B の個別計画である。本書の「B」は独立化の工程名で、開発ワークフローの Phase B と区別する。

## 0. メタデータ

- type: `slice`
- status: `A`（A1 の初稿。A2 の独立レビューと A3 の統合は未実施。**未凍結**）
- branch: 計画の文書は `claude/buildsystem-standalone-b-plan`。実装の branch は着手の時に切る（PR の base は develop）
- implementation base commit: 未定（着手の時の develop）。初稿が読んだ版は `bd19e911c966ad54583bb2012d92419efc0b03e1`
- implementation head commit: 未着手
- A3 凍結記録: 未凍結
- risk: `high`（公開 API、共有する記録の形式、file を消す経路）
- owner: root
- created: 2027-01-01
- expires: 2027-02-28 または置換 revision
- harvest to: Architecture 18（利用者が選ぶ出力先、検査つきの計画、環境の記録、欠けを許す root の入口）、`docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`（複数の checkout の実測）、`unity/Assets/README.md`（test assembly の参照）、`tools/Harness/README.md`（取得の範囲を絞った checkout を使う scenario）
- Phase A snapshot / Phase B result / evidence bundle / C' blind bundle の取得案内・状態: 未生成
- 引継ぎ票:
  - 次の Phase・役割: A2 の独立レビュー（アーキテクチャゲート 1 件、目的レビュー 1 件、A0 だけから代替構成を出すレビュー 1 件）と A3 の統合。その前に owner が §2 の未決事項 4 件を決める
  - 読む範囲: 本書の全節、上位計画 §1〜§5、18 章「上書きの build と逆引き」「利用者が指定した root からの materialization」
  - 必要な権限: なし（文書のみ）。§5 の凍結前の疎通 2 件は Windows の実行担当
  - 停止規則: 目的・利用者の文言を変える時、§2 の不変条件を弱める時は owner に返す
  - 引き渡さないもの: なし

## 1. 目的と対象外

- 目的: 既存の Unity プロジェクトで共有ビルドに手元の変更を重ねて Play したい
- 利用者: 既存の Unity プロジェクトで作業する開発者

目的と利用者は上位計画 §1 の原文のままで、本書は変えない。B が担うのは Editor の側だけである。共有版を作って渡し、受け取った側で手元の編集から上書きを作る所までを扱い、登録・ロード・Play は C2 と D が持つ。

### この計画が大事だと考える事

独立化の入口（X6a）は root の一覧から依存を逆引きできる。しかし他人の project でそれを使える物にするのは、速さでも API の数でもなく、**共有版と手元が食い違っている時に、食い違いを黙らせない事**である。共有版を使う開発者は、自分の編集が画面に出たのか、古い物を見ているのかを、毎回は確かめない。黙って古い内容で動く道が 1 本でも在れば、その道具は信用されなくなる。

その食い違いの中で一番扱いにくいのが「手元に無い file」である。Unity からは、消したのか、取得していないのかを見分けられない。OSM 自身の経路は、これを全て「取得していないかもしれない」と読んで続ける。上位計画の B は、逆に全て拒む（完全な checkout を求める）。前者は削除を黙って古い版にし、後者は部分 checkout という、共有版を使う一番の理由を捨てる。

見分ける材料は Unity の中には無く、作業コピーを作った側が持っている。だから B は、**利用する側が「手元に置かない範囲」を宣言する口**を 1 つ持ち、宣言で説明のつく欠けは共有版のまま届け、説明のつかない欠けは拒む。完全な checkout は、宣言が空の場合として同じ規則に入る。Framework は VCS を知らず、宣言を作るのは host である。

もう 1 つ、黙らせない事と、続けさせない事は別である。上位計画 §2 は「同一の script・Packages・設定」を前提に置く。B はこれを**保証の範囲の定義と、何も言わない時の既定**として継ぎ、実行の禁止にはしない。禁止にすると、共有版より 1 commit 進んだ checkout も、script を 1 行直した programmer も毎回拒まれ、B が役に立つのは、共有版と同じ commit に居て script・Packages・設定に触れない人だけになる。それは上の利用者の大半を外す。だから B は、食い違いを 2 つに分ける。

- **計画そのものを確定できない食い違い**（閉包の記録が無い、説明のつかない欠け、base が手元の表現を隠す）。どの root が手元の版で、どの root が共有版のままかを言えないので、続ける道を持たない。直す手段は別に在る（記録の在る共有版を使う、作業範囲を宣言する、手元の表現を持つ共有版を使う）。
- **計画は確定できるが、共有版が別の条件で作られている食い違い**（script・Packages・設定・追加の入力・Unity の版）。種類と対象を全て挙げて既定で止め、host がその集合をそのまま認めた時だけ続ける。認めた違いは計画と build の記録に残り、上書きの鍵に入る。受け入れる中身は 1 つに言える:「共有版から載る root は提供側の条件で作った物のままで、上書きに入る root は手元の条件で作り、両方が同じ Play に混ざる」。

何を認めるかは host の方針で、Framework は「全部認める」口も、種類ごとの恒久の許可も持たない（§2 の D-4）。比べる範囲を「直列化の形を変える変更だけ」に狭めて拒否を減らす案は採らない。build の結果を変える script は直列化の形だけではなく（importer、postprocessor、build の時の callback）、どれが効くかを OSM が言うには Unity の import と直列化を解釈する事になる（D-3 で採らない案と同じ理由）。同じだと示せない物を「同じ」と答えるのは、黙る道を 1 本足す事である。比較は広いまま全て挙げ、狭めるのは自分の project を知っている host の方針にする。

- 対象外: 登録・ロード・Play（C1・C2・D）。assembly の分割（C3）。単位に分けた共有版を base にする検査つきの計画（E の別の実証）。Windows 以外の target と複数 target。他の project への持ち込み（下の「他人の project を使う時期」）。削除を編集として上書きに反映する事（欠けの理由を言って止めるまでが B）。VCS から作業範囲を導く道具の製品化（検証の driver が 1 つ持つだけ）。`artifacts/bs2b` と `TestResults/bs3-fixture` を host の規約へ移す事。

### 現況（`bd19e911` の code と文書で確かめた事）

| 事実 | 根拠 |
|---|---|
| 出力先は Unity project の親の `artifacts/bs2b` か `TestResults/bs3-fixture` の配下に限られる。repo の直下が Unity project の作品では、この場所は repo の外になる | `BuildContentCoordinator.OutputBoundary`（217〜224 行） |
| target の名前は internal の定数で、呼ぶ側は同じ文字列を自分で持っている（`Editor/Play` の 3 file と `Bootstrap` の 1 file に、定数か直書きで 5 か所） | `BuildContentCoordinator.TargetName`（36 行）、`VerifyPlayLauncher.Target`、`ContentDeliveryWindow`、`ContentDeliveryPlayBridge`、`AbstractApplicationInitializer` |
| 公開 API だけで、build → publish → head → 取得 → 計画 → 上書きの build まで繋がる。足りないのは target の読み口だけ | `ContentTransportPublisher.Publish`、`ContentOriginHeadWriter.Write`、`ContentOrigins.Directory`、`ContentAcquisition.AcquireAsync`、`ContentOverlayPlanner.Plan`、`BuildContentRoot.CurrentSchemaVersion` |
| 部分 checkout の仕組みは計画器に既に在る（欠けの記録、閉包の記録との照合、作り直せない root、認める口）。単独の入口だけが欠けを 1 件も許さない | `AssetDependencySnapshotBuilder.BuildAllowingAbsence`、`BuildCandidateMaterializer.MaterializeCore`（60〜79 行。issue が 1 件でも在れば snapshot を返さず、欠けの記録は常に空） |
| 閉包の記録が在る base で、依存の file だけを手元から消し、他に編集が無いと、計画は「上書き不要」になる（消した事は計画に現れない） | `ContentOverlayPlanner.Classify` の `affected`、18 章「分類」 |
| 共有版の記録は Unity の版を持つが、script・Packages・設定の情報を持たない | `ContentTransportManifest`、18 章「検出に現れないもの」 |
| OSM の今の経路は、共有版が別の条件で作られている事では止めない。Unity の版の違いは登録の時に警告して続け（「OSM は Unity の版の互換を制限しない」）、script・Packages・設定は見ない。古い内容と新しい内容が混ざる事を知らせて続ける owner 裁定が 2 件在る（作り直せない root: 2026-11-23。利用範囲の外の root: 2026-12-31 の D-1） | `ContentDirectorySession.WarnIfBuiltWithAnotherUnity`、[SHARED_BUILD_SUPPLY_AND_PLAY_SCOPE.md](SHARED_BUILD_SUPPLY_AND_PLAY_SCOPE.md) §2.1・§2.2 |
| 上書きの再利用の鍵は、base の識別・Unity の版・上書きの閉包の file の hash を持ち、script・Packages・設定を持たない。作り直せない root の認めは、その計画の集合との完全な一致だけを受け付け、鍵には入れず、受け取りの口が毎回求める | `ContentOverlayReuse.ComputeKey`、`ContentOverlayPlan.Acknowledge`・`RequireBuildable` |
| manifest の任意の欄（`index`・`sourceClosure`）は版 0 が「無し」で、install の検査は必須の欄が在る事だけを見る | `ContentManifestValidation.RequireFields`（122〜127 行） |
| `*.cs` は `text` 属性だけで改行を固定していない。改行の設定が違う 2 つの checkout では、同じ commit でも script の bytes が違う | `.gitattributes` |
| BuildSystem の Editor 側は `OneStarMaker.Runtime` の全体を参照する | `OneStarMaker.Build.Content.asmdef`、`OneStarMaker.Build.Materialization.asmdef` |

### 他人の project を使う時期

B の検証に、E の対象の Bagel Game（上位計画 §2）を前倒しで使う事も検討したが、採らない。理由は 2 つある。

1. B の時点では、BuildSystem を他の project へ単独で持ち込めない。上の表の最後の行のとおり、Editor 側が OSM の Runtime 全体を参照している。切り分けは C3 の仕事で、B で仮の asmdef を作って写すと、C3 の設計を B の検証の都合で先取りする事になる。
2. B の問いは、この repo の複数の checkout で答えが出る。出力先の安全、記録の形、拒否の規則は project の中身に依らない。他人の project でしか出ない失敗（Unity でのコンパイルの閉包、package の有無、作品の移行）は、どれも B の問いではない。

前倒しして意味が在るのは、BuildSystem を全く使わない部分である。上位計画 §2 の E の手順 1（Bagel Game を 6000.6.9f1 へ移し、導入前に通常の Play を確かめる）は、今すぐ単独でできる。これが成り立たなければ E の対象を変える計画改訂が要るので、最後に知るより今知る方がよい（§2 の未決事項 D-2）。Editor 側を実際に他の project でコンパイルする確認は、C3 の A0 の最初の作業にする（§2「ここでは答えない問い」）。

### UC ごとの利用者の入力

| UC | 利用者が選ぶ・入れるもの（誰がいつ） | 機械が決めるもの | 目的からの正当化 |
|---|---|---|---|
| 共有（提供する担当） | 出力先の folder（開発時に 1 回）、root の一覧（X6a と同じ）、公開先 | target、閉包、環境の記録、識別 | 出力先は他人の disk のどこを使うかで、利用者にしか決められない |
| 共有（任意） | 比べない設定 file、追加で比べる入力の path（開発時の宣言） | 記録への写し。利用側は記録の範囲だけを比べる | 何が build の結果を変えるかの残りは project 固有（D-3） |
| 編集（利用する開発者） | 出力先の folder、取得元と cache の場所（開発時に 1 回）。部分 checkout なら手元に置かない範囲（host が VCS から導く。全て取得していれば入力なし） | 編集の検出、食い違いの拒否と理由、作り直す root、再利用 | 手元に置かない範囲は作業コピーを作った側しか知らない |
| 編集（方針） | 作り直せない root を認めて続けるか（host の方針。既存の `Acknowledge`） | 集合と理由 | 古い版が載る事を受け入れるかは利用者の判断（2026-11-23 の owner 裁定と同じ形） |
| 編集（方針） | 共有版と違う条件（script・Packages・設定・追加の入力・Unity の版）を認めて続けるか（host の方針。計画が挙げた種類と対象を見て決める） | 違いの一覧、認められる種類か、認めた違いの記録、上書きの鍵 | 共有版の root が手元の条件を映さない事を受け入れるかは、自分の変更を知っている利用者の判断（D-4） |

編集の一覧、依存の一覧、上書きの対象、build の手順は、どの UC でも入力にしない。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: OSM の置き場所の規約も SceneResourceMap も持たない project で、共有版に重ねる上書きを公開 API だけで作れるか。共有版と手元が食い違う時に理由を言って止まり、手元に無い source を「宣言された未取得」と「説明のつかない欠け」に分けられるか。

### 進める最低条件

**不変条件（起きてはいけない事）**

| # | 主張 | 主張を崩しうる既存の経路 |
|---|---|---|
| I1 | 利用者が確保した出力先の外の物を、消さない・書き換えない | `ClearWorkspace`（Full の前に workspace を空にする）、失敗時の `staging`・`final` の削除、再利用の記録の置き換え、出力先そのものがリンクである場合 |
| I2 | 共有版と食い違う手元で、食い違いを挙げずに上書きを作らず、「編集なし」とも言わず、前回の上書きも返さない。続けられるのは、計画が挙げた条件の違いの集合を host がそのまま認めた時だけで、認めた違いは記録に残る | (a) 閉包の記録が無い base を `sourceFiles` の path の比較で続ける分岐、(b) 上の表の「依存だけを消すと上書き不要」、(c) 閉包に入らない入力（script・Packages・設定）、(d) 再利用の鍵に入らない入力で前回を返す `GetReusableResult`、(e) base にも手元にも無い root（`NotInBase`）を認めて続ける道、(f) 認めの使い回し（前の計画の認め、部分集合、種類だけの指定）、(g) 認めた後に手元の条件がもう一度変わった時と、検査なしで作った上書きが残っている時に、前回を返す `GetReusableResult`（今の鍵は条件を持たない） |
| I3 | 今の経路の答えを変えない（OSM の Play の入口、`artifacts/bs2b` の build、記録の無い旧い共有版、旧い runtime の install） | manifest に欄を足す事、`ContentOverlayPlanState` に値を足す事、出力の境界の判定を変える事、publish できる build の preflight に欄を足す事 |
| I4 | 利用者の作業を変えない（source、`.meta`、開いている Scene の構成、公開先の既存の物） | adapter が `Assets/OneStarMakerGenerated/BS2b/<identity>` に作って消す一時の folder、publish の `.staging` |
| I5 | 新しい経路が、内部公開と OSM 固有の型に頼らない | 経路の test が `OneStarMaker.Runtime` を参照せざるを得ない事（取得の型が Runtime に在る）。参照した時点で、OSM 固有の型を使ってもコンパイルは通る |

探索した境界: `Editor/Build/Content` の削除・置き換えの呼び出し（`Directory.Delete`・`File.Delete`・`File.Replace`・`File.Move` の検索）、計画器の分類、publisher、adapter の生成と片付け、manifest の検査。未確認: `ContentCacheStore`（取得先。既存の所有の印と lock を持ち、B は変えない）の削除経路、単位の publish と head の書き込み（B の経路は head の書き込みだけを使い、変えない）。

**成立条件（起きなければならない事）**

| # | 条件 |
|---|---|
| S1 | 利用者が確保した出力先で、Full build → publish → 取得 → 計画 → 上書きの build が、公開 API だけで通る。host は target の名前を書かない |
| S2 | 変更が無ければ拒否 0・上書き不要・build 0。同じ編集の 2 回目は前回の上書きを受け取り build 0。`.meta` だけの編集でも上書きが作られる |
| S3 | 手元に置かない範囲を宣言した checkout で、範囲の外の root は計画に現れず（共有版のまま）、編集が届く範囲の外の root は理由つきの作り直せない root になり、認めた時だけ残りを build できる |
| S4 | 提供側と利用側が別の checkout（別の `Library`）でも、S1〜S3 が同じ答えになる。利用側の 1 つは、範囲の外の source を一度も import していない |
| S5 | 条件の違いだけが在る手元で、host が挙げられた違いの集合を認めると、計画は違いが無い時と同じ分類になり、上書きは手元の条件で作られ、認めた違いが計画と上書きの build の記録に残る |

### 受け入れ条件

| # | 条件（検証する最低条件） | 合格の例 / 不合格の例 |
|---|---|---|
| AC1 | 確保していない出力先、project の管理 folder の中、project の root とその祖先、drive の root、リンクの出力先は、確保も build も拒み、何も書かない・消さない（I1） | 合: 既存の file が在る folder を確保しようとして拒否、中身は前後で同じ。否: `work/` という名前の既存の folder を空にする |
| AC2 | 確保した出力先の中に後からリンクを置くと、Full の build は何も消さずに失敗する。別の project が確保した出力先は使えない（I1） | 合: junction の先の file が残る |
| AC3 | `artifacts/bs2b` と `TestResults/bs3-fixture` の配下は、確保なしで今までどおり通る。既存の build・上書き・publish の test の答えが変わらない（I3） | 否: 既存の checkout で出力先の確保を求める |
| AC4 | 検査つきの計画は、閉包の記録・環境の記録のどちらかが「あり」でない base を、理由つきで拒む。今の計画（検査なし）は、同じ base で今までどおり答える（I2 (a)、I3） | 否: 記録の無い base で path の比較に落ちて「編集なし」 |
| AC5 | 検査つきの計画は、script・Packages の解決版・設定・Unity の版・宣言された追加の入力のどれか 1 つだけが共有版と違う時、その種類と対象（どの folder、どの package、どの file）を挙げて拒む。改行だけが違う text は違いに数えない。この拒否は AC15 の「条件の違い」である（I2 (c)） | 合: script 1 file に 1 行足すと、その script の folder を挙げて拒否。否: コンパイルの失敗で止まっただけ |
| AC6 | 検査つきの計画は、記録の閉包の asset か root の file が手元に無く、宣言された範囲の外でもない時、編集の有無に依らず、その path を挙げて拒む（I2 (b)） | 合: A・B を変えずに T だけ消すと、T を挙げて拒否。否: 上書き不要 |
| AC7 | 宣言された範囲の外の欠けは拒まない。その root は、編集が届かなければ計画に現れず、届けば `SourceAbsent` の作り直せない root になる。認めない計画から build の request は作れない（S3） | 合: 範囲の外の B と手元の A が T を共有し、T を編集すると、上書きは A だけ、B は作り直せない root |
| AC8 | 単独の入口は、欠けを許す呼び方で、手元に無い root を閉包の無い候補として残し、欠けの記録を返す。欠けを許さない今の呼び方の答えは変わらない（S3、I3） | 否: 欠けた root が 1 件在るだけで snapshot が返らない |
| AC9 | base にも無く手元でも作れない root、利用側の主値の表現を base が隠す組（`AliasedBaseProblems` の (2)）は、検査つきの計画では拒否になる。base の宣言の名前が利用側と違う事だけでは拒まない。base の宣言の名前は、今の口（request の `baseDeclarationName`）で host が明示する（I2 (e)、SU-1 の結論） | 合: 宣言の名前が違う base で、host がその名前を明示し、他に問題が無ければ、計画も上書きの build も通る。否: 名前が同じである事を、使える事の条件にする |
| AC10 | 認めていない拒否が 1 件でも在る計画は、分類の結果に依らず状態が `Refused` で、build の request も前回の上書きの受け取りも例外になる（I2 (d)） | 否: 同じ編集の上書きが前回在るので、script が違っても前回を返す。否: 拒否が在るのに状態が `NotRequired` |
| AC11 | 公開 API だけを使う test が、確保した出力先で、Full build → publish → head → 取得 → 検査つきの計画 → 上書きの build → 同じ編集の 2 回目（build 0）を通す。target の名前を文字列で書かない。`.meta` だけの編集で上書きが作られる（S1、S2） | 否: test が `StandaloneWindows64-Player` を書く |
| AC12 | その test の source は、上位計画 §5.1 の再分類した U-B の DLL の組だけを渡した `csc` でコンパイルできる。製品の asmdef の参照と friend の差分は 0（I5） | 否: test が `SceneResourceMap` か AssetManagement の型を使う |
| AC13 | 環境の記録を足した manifest を、今の install と再検証がそのまま受け付ける。記録の無い manifest は「記録なし」と読む（I3） | |
| AC14 | 実機の 3 つの checkout（提供・全て取得した利用・範囲を絞った利用）で、§5 の case の期待どおりになる。各 case の前後で、checkout の tracked の file と未追跡の file は case が当てた変更の他に変わらない（S4、I4） | 否: 変更 0 の利用側で環境の違いが 1 件でも出る |
| AC15 | 拒否は code ごとに、認められる種類か否かが決まっている（host は変えられない）。認められるのは条件の違い（script・package・setting・input・Unity の版）だけである。記録なし（AC4）、説明のつかない欠け（AC6）、AC9 の 2 つは認められず、1 件でも在る計画に認めを渡すと例外になる（I2） | 合: script の違いと説明のつかない欠けが両方在る計画は、認めを受け付けない。否: 欠けを「認める」口で通す（欠けを通す口は作業範囲の宣言だけ） |
| AC16 | 認めは、その計画が挙げた条件の違いの集合と完全に一致する集合だけを受け付ける。部分集合、別の計画の集合、種類だけの指定は例外になる。認めた計画は、違いが無い時と同じ分類の状態になり、認めた集合を持つ。上書きの build の preflight の記録に同じ一覧が出る（S5、I2 (f)） | 合: script の 2 組が違う計画に 1 組だけ渡すと例外。否: 真偽値 1 つで全部を認める |
| AC17 | 検査つきの計画の上書きの鍵は、今の鍵の入力に、検査つきである事と、認めた違い（種類・対象・手元の hash）を足した物である。認めて上書きを作った後、同じ対象の手元がもう一度変わると、前回の上書きは返らない。検査なしの計画が作った上書きを、検査つきの計画は受け取らない。今の計画の鍵は変わらない（I2 (g)、I3） | 否: script を変えても、編集が同じなら前回の上書きを返す |

- ここでは答えない問いと所有する後続:
  - 上書きを登録して読む、Play の前後の後始末（C2・D）。拒否の結果を受けて Play を止める事（D）。
  - 認めた違いを、Play に入る時と root を読む時に知らせる事（D。2026-12-31 の D-1・D-2 と同じ形で、計画の認めた集合を材料にする）。
  - 条件の違いを狭く言うための材料（例: 提供側が型の直列化の形を記録する）を環境の記録に足す事（必要が出た時の別スライス。記録は種類・名前・hash の組の列で、種類を足せる）。
  - BuildSystem の Editor 側を他の project で Unity にコンパイルさせる確認（C3 の A0 の最初の作業にする。`Unity.Addressables` への参照が本当に要るかも、そこで答えが出る）。
  - 作業範囲の宣言を VCS から導く道具の製品化（`tools/SourceAssets` は取得の範囲を既に持つ。E の凍結前に要否を決める）。
  - 削除を編集として扱い、参照していた root を作り直す事（必要が出た時の別スライス。B は理由を言って止める）。
  - E の合否に、範囲の外の root 1 件を足すか（E の凍結。D-1 を採るなら、足すのが本書の推奨）。
  - 単位に分けた共有版の検査つきの計画（E の単位配布の実証）。
  - 規約の 2 つの出力先を host の確保へ移す事（C3）。
- スライス分割の判断: **分けない。** 変更理由は 2 つ在る（出力先の安全、共有版との食い違いの検査）が、出力先だけを先に出しても使う経路が無く、検査だけを先に出すと OSM の規約の場所でしか動かない。2 つで 1 つの問いになる。独立に失敗しうる未知（複数の checkout での環境の記録の偽の不一致、範囲を絞った checkout を Harness が扱えるか）は実装の後ではなく凍結の前に確かめる（§5）。他の project への持ち込みは、独立した未知が別に 2 つ（作品の移行、Editor 側の切り分け）在るので B に入れない。
- 判定定義: GO は AC1〜AC17 が全て成立し、§5 の誤った実装の patch が全て名指しの test を赤にした時。1 つでも欠ければ NO-GO。
- 停止規則: 進める最低条件を満たし、問いに致命的な反証が無ければ GO で終わる。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約: Game → Framework。`UnityEditor` を Runtime に入れない。Unity 側の C# は `#nullable enable`、`record` を使わない。path は `tools/path-budget.json` に従う。製品の asmdef の参照を足さない。test で `Task.Delay` / `Thread.Sleep` を使わない。

### 未決事項（owner の価値判断が要るもの）

| # | 足りない判断 | 選ぶと変わる事 | 推奨 |
|---|---|---|---|
| D-1 | 部分 checkout を独立化の保証に入れるか | 入れる: B は「説明のつかない欠けを拒む」を契約にし、作業範囲の宣言を入力に持つ。上位計画 §2 の「部分 checkout は保証しない」を「宣言の無い部分 checkout は保証しない」にする（この案で、同じ PR で上位計画 §2 の 1 行を直してある）。入れない: AC7・AC8・S3 と §3 の `BuildWorkspaceScope`・欠けを許す入口を落とし、欠けは全て拒む。実機の checkout は 2 つになり、上位計画 §2 のその 1 行を戻す | **入れる。** 拒否の規則は公開の契約で、後から緩めると利用者の手順が変わる。仕組みは計画器に既に在り、足すのは宣言の型 1 つと入口 1 つである |
| D-2 | E の手順 1（Bagel Game の移行と通常の Play の確認）を、B を待たずに今行うか | 行う: 上位計画の仮予算（準備から機能確認までで 1 作品 120 分）の内。成り立たなければ E の対象を今変えられる。行わない: E の凍結前まで分からない | **行う。** BuildSystem を使わないので、どの工程も待たない |
| D-3 | 閉包に現れない入力のうち、どこまでを保証に入れるか | 本書の案: script・Packages（埋め込みと local の package は中身まで）・設定と、提供側が宣言した追加の入力は違えば拒む。宣言されていない import 時だけの依存（例: importer が読む別の file）は保証の外と 18 章に明記する。全部を検出する案は、Unity の import の依存を OSM が解釈する事になり、採らない | **本書の案** |
| D-4 | 共有版と違う条件（script・Packages・設定・追加の入力・Unity の版）の手元で、利用側が認めて続ける道を持つか | 持つ: 既定は拒否のまま。host が、計画の挙げた違いの集合をそのまま認めた時だけ続け、認めた違いは計画・build の記録・上書きの鍵に残る。共有版の root が手元の条件と合っている事を保証するのは、条件が同一の時だけである。認めた時に保証するのは、違いが全て挙がり、記録され、上書きが手元の条件で作られ、古い上書きを返さない事までである。持たない: AC15〜AC17・S5 と認めの口を落とし、§1 に「B が役に立つのは、共有版と同じ commit に居て script・Packages・設定に触れない人だけ」と書く | **持つ。** 持たないと、共有版より進んだ checkout と script を直す人が毎回拒まれ、目的の利用者の大半を外す。古い内容が混ざる事を知らせて続ける形は、owner が既に 2 回選んでいる（2026-11-23、2026-12-31 の D-1）。計画を確定できない食い違いには、この道を開かない（AC15）。本書の I2・S5・AC10・AC15〜AC17 は、この案で書いてある |

費用の承認は §5 の「15 分以上の実行」に在る（実機の一巡は 60 分を超える見込みで、上限は凍結前に実績から埋める）。

## 3. 責務マップ

path は `unity/Assets/OneStarMaker/Scripts/` からの相対。行数は現在 → 予想。

| file | 責務と変更理由 | 所有・寿命 / 依存 / 公開面 | test の境界 |
|---|---|---|---|
| 新規 `Editor/Build/Content/BuildOutputRoot.cs`（0 → 約 130） | 利用者が選んだ出力先を確保し、印で所有を示す。場所の規則（AC1）と印の読み書きだけを持つ | 状態なし。印の file（`osm-build-output.json`。版と project の root の正規化した絶対 path）は出力先が所有する。公開: `Claim(string path)`（正規化した path を返す）。infrastructure | 一時 folder だけで検証できる。Unity は project の root を読む 1 か所 |
| `Editor/Build/Content/BuildContentCoordinator.cs`（296 → 約 330） | 出力の境界を「規約の 2 か所（今のまま）か、この project の印を持つ folder」にする。target の公開の読み口 `Target` を足す | 変えない。`OutputBoundary` と `PreflightOutput` だけが印を読む | 既存の Full・リンクの test に、確保した出力先の case を足す |
| `Editor/Build/Content/BuildContentReport.cs`（481 → 約 498） | `BuildContentResult.Target` と、request の任意の入力 `EnvironmentScope`（公開の property、既定は全部を比べる）を足す。上書きの build の preflight に、認めた違いの一覧を 1 行の呼び出しで足す。環境の記録と認めた違いの書き出しは新規 file に置き、この file を 500 行の手前で止める（超える見込みになったら、上書きの preflight の書き出しを別 file へ出す判断を Phase B の返却に書く） | 変えない | 既存 |
| 新規 `Editor/Build/Content/BuildEnvironmentRecord.cs`（0 → 約 220） | project の file から環境の記録を作り、共有版の記録と比べて違いを返す。Unity の API を使わない（project の root の path を受ける） | 状態なし。internal。入力は file system だけ | Unity なしで、一時の folder の木で検証できる |
| 新規 `Editor/Build/Content/BuildEnvironmentScope.cs`（0 → 約 50） | 提供側の宣言（比べない設定 file、追加の入力の path）。値だけ | 不変の値。公開 | 値の検査 |
| 新規 `Editor/Build/Content/BuildWorkspaceScope.cs`（0 → 約 70） | 利用側の宣言（手元に置かない path。末尾が `/` なら folder の配下）。path がその範囲かを答える。VCS を知らない | 不変の値。公開: `Complete`（範囲なし）、`Excluding(paths)`、`IsOutside(path)` | 値の検査 |
| 新規 `Editor/Build/Content/ContentOverlayChecks.cs`（0 → 約 185） | 検査つきの計画の拒否を決める（記録の状態、環境、説明のつかない欠け、`NotInBase`、base が隠す表現）。分類の規則は持たず、計画器の結果と検出の結果を読む。code ごとの「認められる種類か」の表と、認めた違いの一覧を preflight の記録へ書く口も持つ | 状態なし。internal。公開は拒否の型 `ContentOverlayRefusal`（code・対象・説明・`IsAcceptable`）と code の enum | 既存の偽の手元（`OverlayPlanWorld`）で検証できる |
| `Editor/Build/Content/ContentOverlayPlanner.cs`（395 → 約 430） | 公開の入口 `PlanChecked(baseInstall, plan, snapshot, workspaceScope, overlayContentSet, artifactsRoot, declaration)` を足す。今の芯を通してから検査を呼ぶ。他の供給元は空 | 変えない。今の 2 つの公開の `Plan` の答えを変えない（芯が検出の結果を検査へ渡す内部の口だけを足す） | 既存 + 新規 |
| `Editor/Build/Content/ContentOverlayPlan.cs`（327 → 約 395） | 状態 `Refused`（末尾に足す）と `Refusals` の一覧（認めていない拒否）。`Refused` の計画からの request と再利用を例外にする。`AcceptDifferences(differences)`（集合の完全な一致だけを受け、認められない拒否が在れば例外。認めた計画を返し、鍵を作り直す）と `AcceptedDifferences` | 変えない。既存の `Acknowledge`（作り直せない root）は変えず、口も統合しない。規則（その計画の集合との完全な一致、計画ごと）は同じで、対象が違う: root の認めは上書きの中身を変えないので鍵に入れず、条件の認めは上書きの中身を変えるので鍵に入れる | 既存 + 新規 |
| `Editor/Build/Content/ContentOverlayReuse.cs`（184 → 約 200） | 検査つきの計画の鍵に、検査つきである事と認めた違いの行を足す口。今の `ComputeKey` の答えは変えない | 変えない | 既存の鍵の test + 新規 |
| `Editor/Build/Content/ContentTransportPublisher.cs`（267 → 約 290） | preflight の環境の記録を manifest に写し、書いた bytes を読み直す（閉包の記録と同じ扱い。上限を超えたら版 0） | 変えない | 既存の publish の test に足す |
| `Runtime/BuildContent/Distribution/ContentTransportManifest.cs`（236 → 約 260） | 任意の欄 `environment`（版、種類・名前・SHA-256 の組の列、比べなかった物の列）。版 0 は記録なし。install と再検証は見ない | DTO | 既存の検査の test |
| `Editor/Build/Materialization/BuildCandidateMaterializer.cs`（105 → 約 135） | `MaterializeAllowingAbsentSources(candidates)` を足す。既存の builder の欠けを許す口を呼ぶだけで、欠けの規則は増やさない | 変えない | 既存の偽の gateway |
| `Tests/Editor/BuildStandalone/`（asmdef の参照に `OneStarMaker.Runtime` を足す） | 公開 API だけの経路の test（AC11）と出力先・作業範囲の test。取得の型が Runtime に在るので参照を足し、独立性は AC12 の `csc` で示す | test 専用 | — |
| 新規 `Tests/Editor/BuildStandalone/Fixture/`（prefab A・B・C、material 3、texture T と `.meta`） | 複数の checkout で同じ bytes と GUID にするための固定の fixture。A・B は material を経て T を参照し、C は参照しない。B とその material は範囲の外に置く folder `Out/` に入れる。Framework の test に asset の fixture を commit するのは初めてである。Unity の API で作った asset は作るたびに bytes が変わり、別の checkout で同じ物を作れないので（既存の R8 は file を写して補っている）、commit する | test 専用。commit する。root の GUID は test が定数で持つ（手元に file が無い checkout でも root を名指しできる） | — |

環境の記録の中身は次のとおり。どれも project の file だけから決まり、利用側は記録に在る組だけを同じ規則で作り直して比べる（何を比べるかは記録が持ち、利用側の code は持たない）。

- `script`: `Assets/` の下の `.cs`・`.dll`・`.asmdef`・`.asmref`・`.rsp` とその `.meta`。閉包の規則（`AssetDependencySnapshotBuilder.IsContent`）が外す物と同じ集合に `.rsp` を足した物で、最寄りの `.asmdef`・`.asmref` の在る folder ごとに 1 組にする（無ければ `Assets`）。
- `package`: `Packages/packages-lock.json` の package ごとの名前・版・出所・hash。埋め込みと local の package は中身の file も含める。`Packages/manifest.json` は 1 組。
- `setting`: `ProjectSettings/` の下の file ごとに 1 組。
- `input`: 提供側が宣言した追加の path。
- text の file（NUL を含まない）は改行を LF に揃えてから hash する。現況の表のとおり、この repo でも script の改行は checkout ごとに変わりうる。content の source（`sourceFiles`）の比べ方は今の bytes のままで、変えない。
- Unity の版は manifest の `unityVersion` を実行中の版と比べ、条件の違いの 1 種として挙げる。登録の時の今の警告（`WarnIfBuiltWithAnotherUnity`）は変えない。
- 記録を作るのは、上書きでない Full の build の preflight だけである（publish できるのはその build だけ）。Incremental の build と上書きの build は記録を作らず、OSM の Play の入口が毎回通る build の所要を変えない。

利用者が選ぶ出力先の印は、出力先を「この project の BuildSystem が作った物しか入っていない folder」にするための物である。確保できるのは、まだ無い folder か空の folder だけで、以後の削除は印の在る folder の中に限る。名前の一致で消してよい場所を決めない。

## 4. 実装計画

- 変更対象: §3 の表。
- 順序: (1) 出力先と target（AC1〜AC3）。(2) 環境の記録の作成・比較と publish（AC5 の比較、AC13）。(3) 欠けを許す入口と作業範囲の値（AC8）。(4) 検査つきの計画と拒否、認めと鍵（AC4〜AC7、AC9、AC10、AC15〜AC17）。(5) 公開 API だけの経路の test と fixture（AC11、AC12）。(6) 実機の driver（AC14）。各段は前の段の test が通ってから進む。
- Phase B から Phase A へ差し戻す条件: §3 に無い公開の型・参照・寿命が要る。今の `Plan` の分類を変えないと AC が満たせない。環境の記録の組の決め方を変える必要が出た（凍結前の疎通で偽の不一致が出た時を含む）。製品の asmdef の参照を足す必要が出た。
- 対象外を維持する方法: `Runtime/BuildContent` の登録・session・単位の供給の file、`Editor/Play`、`SampleGame/` の製品の code を変えない（差分の file の一覧で確かめる）。今の `Plan` と `Materialize` の本体を変えない。

## 5. テストとレビュー計画

- 単体テスト（EditMode、偽の手元と一時 folder）:

| 受け入れ条件 | test（class は新規。名前は凍結の時に確定） |
|---|---|
| AC1・AC2 | `BuildOutputRootTests`（`OneStarMaker.Tests.BuildStandalone.Editor`）: `Claim_RejectsNonEmptyFolder`、`Claim_RejectsProjectManagedFolders`、`Claim_RejectsLinkedRoot`、`Build_RejectsUnclaimedRoot`、`Build_RejectsRootClaimedByAnotherProject`、`FullBuild_WithLinkInsideClaimedRoot_DeletesNothing` |
| AC3 | 既存の `BuildContentFullModeTests`・`ContentOverlayBuildAndReuseTests`・`SourceClosurePublishTests` を変えずに通す |
| AC4〜AC7・AC9・AC10・AC15〜AC17 | `ContentOverlayCheckedPlanTests`（`OneStarMaker.Tests.Editor`）: `NoClosureRecord_Refuses`、`NoEnvironmentRecord_Refuses`、`ScriptChanged_RefusesNamingFolder`、`PackageVersionChanged_RefusesNamingPackage`、`SettingChanged_RefusesNamingFile`、`LineEndingOnly_IsNotADifference`、`DeletedDependencyWithoutOtherEdits_Refuses`、`UndeclaredAbsence_Refuses`、`DeclaredAbsence_IsServedFromBase`、`DeclaredAbsenceHitByEdit_IsUnbuildableAndNeedsAcknowledge`、`NotInBase_Refuses`、`DifferentDeclarationNameAlone_DoesNotRefuse`、`RefusedPlan_CannotBuildOrReuse`、`UncheckedPlan_AnswersAsBefore`、`StructuralRefusal_CannotBeAccepted`、`Accept_RequiresExactSet`、`AcceptedDifference_PlansAsIfEqualAndIsRecorded`、`AcceptedDifference_LocalChangeAgain_DoesNotReusePrevious`、`CheckedPlan_DoesNotReuseUncheckedOverlay`、`UncheckedPlan_KeyIsUnchanged` |
| AC5 の記録 | `BuildEnvironmentRecordTests`（`OneStarMaker.Tests.Editor`）: 組の決め方、改行の正規化、比べない設定と追加の入力が記録に出る事 |
| AC8 | 既存の `BuildCandidateMaterializerTests` に `AllowingAbsentSources_KeepsCandidateAndRecordsAbsence`、`Materialize_StillRejectsAbsence` |
| AC13 | 既存の publish と install の test に、記録の在る manifest と無い manifest の case |
| AC11 | `BuildStandaloneSharedBaseTests`（`OneStarMaker.Tests.BuildStandalone.Editor`、実 AssetDatabase と実 build）: `SharedBase_BuildPublishAcquirePlanOverlayAndReuse`、`MetaOnlyEdit_BuildsOverlay` |

- 差し戻し中の起点 `-Filter`: `BuildOutputRootTests|ContentOverlayCheckedPlanTests|BuildEnvironmentRecordTests|BuildCandidateMaterializerTests|BuildStandaloneSharedBaseTests|BuildStandalonePathTests`
- 判定必須テスト: 上の表の限定 run に、変えた型を参照する既存の class（`ContentOverlayPlannerTests|ContentUnitOverlayPlannerTests|ContentOverlaySelectionTests|ContentOverlayBuildAndReuseTests|BuildContentFullModeTests|SourceClosurePublishTests|ContentPurposeIndexPublishTests|MaterializeAllowingAbsentSourcesTests|OverlayFromLocalEditsIntegrationTests`。対象の head で検索し直す）を足した 1 run、下の patch の run、AC12 の `csc`、AC14 の実機。
- offline .NET の証拠の出所: なし（B は offline の project を足さない。`BuildEnvironmentRecord` は Unity の API を使わないので、検証の層の計画が Build の project を作る時に移せる）。
- 15 分以上の実行:
  - 限定 run: 実装 1 回・判定 1 回、各上限 30 分（実 build を含む class が在る）。
  - patch の run: 7 本、各上限 10 分。
  - 実機（AC14）: 1 巡。検証用の checkout 3 つの初回 import を含み、60 分を超える見込み。**上限は未記入で、凍結前に Windows の実行担当が、直近の複数 checkout の scenario の実績から埋める。owner の承認は凍結の時。**
- 誤った実装の patch（patch の file は判定 C の担当が言明から書く）:

| # | 言明 | 受け入れ条件 | 赤になる test |
|---|---|---|---|
| P1 | 環境の比較が常に「同じ」を返す | AC5 | `ContentOverlayCheckedPlanTests.ScriptChanged_RefusesNamingFolder` |
| P2 | 作業範囲が全ての path を「外」と答える | AC6 | `ContentOverlayCheckedPlanTests.UndeclaredAbsence_Refuses` |
| P3 | 拒否の在る計画から request と再利用を作れる | AC10 | `ContentOverlayCheckedPlanTests.RefusedPlan_CannotBuildOrReuse` |
| P4 | 出力の境界が印を読まずに、どの folder も通す | AC1 | `BuildOutputRootTests.Build_RejectsUnclaimedRoot` |
| P5 | 閉包の記録が無い base を、今の計画と同じに続ける | AC4 | `ContentOverlayCheckedPlanTests.NoClosureRecord_Refuses` |
| P6 | 認めの口が、認められない種類の拒否（説明のつかない欠け）も受け付ける | AC15 | `ContentOverlayCheckedPlanTests.StructuralRefusal_CannotBeAccepted` |
| P7 | 認めた違いを上書きの鍵に足さない | AC17 | `ContentOverlayCheckedPlanTests.AcceptedDifference_LocalChangeAgain_DoesNotReusePrevious` |

- 全回帰ゲート: **流す。** 理由: 上書きでない Full の build の preflight と全ての publish の manifest に欄を足し、出力の境界の判定を変える。build か publish を直接呼ぶ test の file だけで Framework と SampleGame に 41 在り（`bd19e911` での検索）、その成果物を間接に読む test（取得、cache、Play の入口）は参照の検索で挙げ切れない。範囲: 全 EditMode（空 filter）。
- 全回帰ゲートの実行条件: `-WithGraphics`。
- 操作・実行時・目視条件の検証経路（AC14）: Windows の実行担当が、Harness の scenario の基盤の上の driver（新規 `tools/standalone-b-shared-base.ps1`）で流す。checkout は X（提供）、Y（全て取得した利用）、Z（`Tests/Editor/BuildStandalone/Fixture/Out/` と、その隣の `Out.meta` を取得の範囲から外した利用。作った時から外してあり、その folder を Unity が一度も import していない。`Out.meta` だけを残すと Unity が消して checkout を変える）。各 case は `Invoke-ScenarioTests` で名前を選んだ `[Explicit]` の test を 1 つ走らせ、test が結果の JSON を証拠の置き場に書く。合否は判定 C の担当が JSON と下の期待を突き合わせる。

| case | checkout | 操作 | 期待（fixture の定義から導く。実装の出力を期待にしない） |
|---|---|---|---|
| provide | X | fixture の A・B・C を root に Full build → publish → head | 成功。manifest の閉包の記録と環境の記録が版 1 |
| no-edit | Y | 取得 → 検査つきの計画 | 拒否 0、上書き不要、build 0 |
| edit | Y | T の `.meta` の import の設定を 1 つ変える patch → 計画 → build → もう一度計画 | 編集は T の path で 1 件。上書きの root は A・B だけ。1 回目は build 1、2 回目は build 0 |
| script | Y | Framework の Runtime の script 1 file にコメントを 1 行足す patch → 計画 → 挙がった集合を認める | 認める前は `Refused`。理由は script の組 1 件で、その folder を挙げ、認められる種類である。認めた後は上書き不要、build 0、認めた違い 1 件 |
| script-edit | Y | script と edit の patch を両方当てる → 計画 → 認めずに request → 認めて build → もう一度計画して認める | 認めない request は例外。認めると上書きの root は A・B、build 1、preflight の記録に認めた違い 1 件。2 回目は build 0 |
| partial-undeclared | Z | 宣言なしで計画 | `Refused`。理由は `Out/` の下の B の file を挙げる。build 0 |
| partial-no-edit | Z | driver が `git ls-files -t` の skip-worktree の path から宣言を作って渡す → 計画 | 拒否 0、上書き不要、build 0 |
| partial-edit | Z | 同じ宣言で、edit と同じ patch → 計画 → 認めずに request → 認めて build | 上書きの root は A だけ。B は `SourceAbsent`。認めない request は例外。認めると build 1 |

- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: **未確認が 2 件在り、どちらも凍結の前に Windows の実行担当が確かめる（Unity は要らない）。**
  1. Harness の検証用の checkout（linked worktree）で、取得の範囲を絞った状態（sparse-checkout）を基盤の事前確認と復元の照合が受け付けるか。受け付けなければ、範囲を絞った checkout を作る口を基盤に足す作業を §3 に加えて凍結する。それも成り立たなければ、既知の経路（`OverlayFromLocalEditsR8Tests` の、file を写して初めて import する形）に置き換え、宣言は driver が写さなかった path から作る。
  2. 変更の無い 2 つの checkout（できれば 2 台の PC）で、§3 の環境の記録の組を作って比べ、違いが 0 か。20 行程度の script で、実装の前に測れる。違いが出た組は、原因（Unity が開いた時に書き換える設定 file、改行、LFS）を見て、§3 の組の決め方か提供側の既定の「比べない設定」を凍結の前に直す。
- 人間の判断が必要な条件: なし
- 高コスト証拠: AC14 の実機の一巡。期待は上の表で、fixture の参照の形（A・B → T、C は独立、B は `Out/`）から導く。
- 判定 C の照合 script の方式: なし（test の結果の JSON と上の表を、判定の担当が直接突き合わせる。件数が 8 で、規則の分岐を持たない）
- 機械検査: `contract-audit`、`docs-audit`、path の予算、AC12 の `csc`（DLL ごとの終了コードと診断で読む）。
- A0/A1 主担当・モデル・ベンダー: Claude（Anthropic）のクラウドの session。Unity と Windows の実行環境を持たず、§1 の現況は code と文書の読みだけで確かめた
- 独立レビュー・証拠の監査の担当: 未定（A3 で決める。初稿の担当を充てない）
- 独立性の推奨を満たせない場合の記録: 未定

### 5.1 A2 の独立レビューと A3 の採否

- A2: 未実施。
- A3: 未実施。初稿の担当が自分で見直して直した点は PR の本文に在る。

## 6. Phase B 実装結果

未着手

## 7. Phase C

未着手

## 8. Phase C'

未着手

## 9. Phase D

未着手
