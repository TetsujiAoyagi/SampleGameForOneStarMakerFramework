# BuildSystem 独立化 B — 共有版に重ねる上書きを、食い違いを黙らせずに作る

[独立化の計画](BUILDSYSTEM_STANDALONE_ENTRY.md) §4 の工程 B の個別計画である。本書の「B」は独立化の工程名で、開発ワークフローの Phase B と区別する。

## 0. メタデータ

- type: `slice`
- status: `A`（revision 4。A3 の統合案。**未凍結**）
- branch: 計画の文書は `claude/buildsystem-standalone-b-plan`。実装の branch は着手の時に切る（PR の base は develop）
- implementation base commit: `263f5ee1`（計画が読んだ develop。着手の時に develop を取り込み直す）
- implementation head commit: 未着手
- A3 凍結記録: 未凍結
- risk: `high`（公開 API、共有する記録の形式、file を消す経路）
- owner: root
- created: 2027-01-01
- expires: 2027-02-28 または置換 revision
- harvest to: Architecture 18（利用者が選ぶ出力先、検査つきの計画、環境の記録）、`docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`（2 つの checkout の実測）、`unity/Assets/README.md` と Architecture 27（test assembly の参照）
- Phase A snapshot / Phase B result / evidence bundle / C' blind bundle の取得案内・状態: 未生成
- 引継ぎ票:
  - 次の Phase・役割: 外部の計画レビュー（任意）と、owner による §2 の未決事項 1 件の判断・§5 の費用の承認・凍結
  - 読む範囲: 本書の全節、上位計画 §1・§2・§4 の B
  - 必要な権限: なし（文書のみ）
  - 停止規則: 目的・利用者の文言を変える時、§2 の不変条件を弱める時は owner に返す
  - 引き渡さないもの: なし

## 1. 目的と対象外

- 目的: 既存の Unity プロジェクトで共有ビルドに手元の変更を重ねて Play したい
- 利用者: 既存の Unity プロジェクトで作業する開発者

目的と利用者は上位計画 §1 の原文のままで、本書は変えない。B が担うのは Editor の側だけである。共有版を作って渡し、受け取った側で手元の編集から上書きを作る所までを扱い、登録・ロード・Play は C2 と D が持つ。

### この計画が大事だと考える事

共有版を使う開発者は、自分の編集が画面に出たのか、古い物を見ているのかを、毎回は確かめない。黙って古い内容で動く道が 1 本でも在れば、その道具は信用されなくなる。だから B の中心は、**共有版と手元が食い違っている時に、食い違いを黙らせない事**である。

ただし、黙らせない事と続けさせない事は別である。共有版と同じ commit に居て、script・Packages・設定に触れず、asset を 1 つも増減させていない人は少ない。食い違いを全て実行の禁止にすると、B が役に立つのはその人だけになる。そこで食い違いを 2 つに分ける。

- **違い**: 共有版と手元で何が違うかを全て挙げられる物。script・Packages・設定・Unity の版の違いと、共有版が使った asset が手元に無い事。全て挙げて既定で止め、host がその集合をそのまま認めた時だけ続ける。
- **続けられない理由**: 何が違うかを言えない、または続けても手元の版が出ない物。閉包の記録か環境の記録が使えない事と、共有版が手元の選択を隠す事（既存の `AliasedBaseProblems`）。認める道を持たない。

認めた時に受け入れる中身は 1 つに言える:「共有版から載る root は提供側の条件で作った物のままで、上書きに入る root は手元の条件で作り、両方が同じ Play に混ざる」。

**手元に無い asset** を「違い」に入れるのは、共有版が新しくて asset が増えた時と、手元で asset を消した時の両方で必ず起きるからである。Framework は、消したのか取得していないのかを見分けられない。見分けずに止め、認められた時は「手元の版にはその asset が無い」と読んで、それを使っていた root を手元の版で作り直す。

- 対象外: 登録・ロード・Play（C1・C2・D）。assembly の分割（C3）。単位に分けた共有版を base にする検査つきの計画（E の別の実証）。Windows 以外の target と複数 target。他の project への持ち込み（C3 と E。Editor 側が `OneStarMaker.Runtime` の全体を参照しているので、B の時点では他の project へ単独で持ち込めない）。手元に置かない範囲を宣言する部分 checkout（§2「ここでは答えない問い」）。`artifacts/bs2b` と `TestResults/bs3-fixture` を host の規約へ移す事。

### 現況（`263f5ee1` の code と実測で確かめた事）

| 事実 | 根拠 |
|---|---|
| 出力先は Unity project の親の `artifacts/bs2b` か `TestResults/bs3-fixture` の配下に限られる。repo の直下が Unity project の作品では、この場所は repo の外になる | `BuildContentCoordinator.OutputBoundary` |
| target の名前は internal の定数で、公開の読み口が無い。取得する側の host は build をしないので、build の結果からは受け取れない | `BuildContentCoordinator.TargetName`、`ContentOriginQuery` |
| 公開 API だけで、build → publish → head → 取得 → 計画 → 上書きの build まで繋がる。足りないのは出力先と target の読み口だけ | `ContentTransportPublisher.Publish`、`ContentOriginHeadWriter.Write`、`ContentAcquisition.AcquireAsync`、`ContentOverlayPlanner.Plan` |
| 閉包の記録が在る base で、依存の file だけを手元から消し、他に編集が無いと、計画は「上書き不要」になる | `ContentOverlayPlanner.Classify` の `affected`（欠けは `unresolved` に入り、編集に数えない） |
| 依存が 1 つでも手元に無い root は、影響があると「作り直せない root」になる。手元の閉包が揃っていても作り直さない | 同 `sourceAbsent` |
| 共有版の記録は Unity の版を持つが、script・Packages・設定の情報を持たない。上書きの再利用の鍵も持たない | `ContentTransportManifest`、`ContentOverlayReuse`（既知の制約と明記） |
| 単独の materialize は、欠けが 1 件でも在れば snapshot を返さない（完全な checkout が前提） | `BuildCandidateMaterializer.Materialize` |
| リンクの検査は workspace の掃除の中にだけ在る。`reports`・`staging`・`content`・`overlay` がリンクだと、リンク先に書く。`PreflightOutput` は同じ境界の判定を Play の入口にも使わせている | `BuildContentCoordinator.ClearWorkspace`・`PreflightOutput`、`ContentOverlayReuse.Write`、`VerifyPlayLauncher`、`PlayOverlayPreparation` |
| render pipeline の設定の asset は `Assets/` に在り、`GraphicsSettings.asset` と `QualitySettings.asset` が GUID で指す。root の閉包にも `ProjectSettings/` の比較にも現れない | `unity/ProjectSettings/` の GUID を `Assets/` の `.meta` と突き合わせた |
| 公開の条件と、公開の時に読む報告の形は 1 か所ずつに在る | `ContentPublishPolicy`、`ContentPublishReports`（PR #421） |
| 別の条件で作られた内容が混ざる事を、知らせて続ける owner 裁定が 2 件在る（作り直せない root: 2026-11-23。利用範囲の外の root: 2026-12-31） | [SHARED_BUILD_SUPPLY_AND_PLAY_SCOPE.md](SHARED_BUILD_SUPPLY_AND_PLAY_SCOPE.md) §2.1・§2.2 |
| §3 の環境の記録と同じ対象（約 2,700〜2,900 file、約 21 MB）を、Editor で使ってきた 4 つの checkout で読み、各 HEAD の内容と比べた。改行を揃えると、LFS の pointer と実体の違い（DLL 130 件で、中身の照合はしていない）の他に違いは 0 件だった。改行を揃えないと 1,166〜1,274 file が違う | 2027-01-01 に 20 行の script で測定（Unity なし） |
| 同じ対象を読んで hash する時間は、温まった状態で 0.5〜1.5 秒、冷えた状態の 1 例で約 8 秒 | 同上 |

### UC ごとの利用者の入力

| UC | 利用者が選ぶ・入れるもの（誰がいつ） | 機械が決めるもの | 目的からの正当化 |
|---|---|---|---|
| 共有（提供する担当） | 出力先の folder（開発時に 1 回）、root の一覧（X6a と同じ）、公開先 | target、閉包、環境の記録、識別 | disk のどこを使うかは利用者にしか決められない |
| 編集（利用する開発者） | 出力先の folder、取得元と cache の場所（開発時に 1 回） | 編集の検出、違いの一覧、作り直す root、再利用 | 同上 |
| 編集（方針） | 挙がった違いを認めて続けるか（host の方針。計画が挙げた一覧を見て決める） | 違いの一覧、認めた違いの記録、上書きの鍵 | 共有版の root が手元の条件を映さない事を受け入れるかは、自分の変更を知っている利用者の判断（D-4） |
| 編集（方針） | 作り直せない root を認めて続けるか（既存の `Acknowledge`） | 集合と理由 | 2026-11-23 の owner 裁定と同じ |

編集の一覧、依存の一覧、上書きの対象、build の手順は、どの UC でも入力にしない。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: OSM の置き場所の規約も SceneResourceMap も持たない host が、別の checkout で作られた共有版に重ねる上書きを、公開 API だけで作れるか。共有版と手元が食い違う時に、食い違いを全て挙げて止まり、認めた時だけ手元の版で作れるか。

### 進める最低条件

**不変条件（起きてはいけない事）**

| # | 主張 | 主張を崩しうる既存の経路 |
|---|---|---|
| I1 | 利用者の出力先の外の物と、出力先に元から在った物を、消さない・書き換えない | `ClearWorkspace`（Full の前に workspace を空にする）、失敗時の `staging`・`final` の削除、再利用の記録の置き換え（`File.Replace`）、出力先・その親・その中の folder がリンクである場合、2 つの project が同じ空の folder を同時に選ぶ事 |
| I2 | 検査つきの計画は、挙げられる違いを挙げずに、上書きを作らず、「上書き不要」とも言わず、前回の上書きも返さない | (a) 閉包の記録が無い base を path の比較で続ける分岐、(b) 依存だけを消すと上書き不要になる分類、(c) 閉包に入らない入力（script・Packages・設定）、(d) それを鍵に持たない `GetReusableResult`、(e) 前の認めの使い回し、(f) 環境の記録を取った後、build が終わるまでに条件が変わる事、(g) 提供側の disk の script と、Editor が読み込み済みの assembly が違う事（compile の途中と失敗）、(h) 手元に無い asset の範囲が、違いの一覧と分類とで食い違う事 |
| I3 | 今の経路の答えを変えない（OSM の Play の入口、規約の出力先の build、検査なしの計画、記録の無い旧い共有版、旧い runtime の install） | manifest に欄を足す事（上限を超えた時に閉包の記録を巻き込む事を含む）、出力の境界の判定（`PreflightOutput` は Play の入口も使う）、環境を取る時の例外、`Detect`・`Classify`・`ComputeKey` に入力を足す事 |
| I4 | 利用者の作業を変えない（source、`.meta`、`ProjectSettings`、開いている Scene の構成、公開先の既存の物） | adapter が `Assets/OneStarMakerGenerated/BS2b/<identity>` に作って消す一時の folder、publish の `.staging` |
| I5 | 経路が、内部公開と OSM 固有の型に頼らない | 取得の型が `OneStarMaker.Runtime` に在るので、経路の test がその assembly を参照する事 |

探索した境界: `Editor/Build/Content` の削除と置き換えの呼び出し、計画器の検出と分類、再利用の鍵、publisher、報告の DTO、manifest の検査。未確認: `ContentCacheStore` の削除経路（既存の所有の印と lock を持ち、B は変えない）。

**保証しない事（18 章に明記する）**

- 閉包にも環境の記録にも現れない依存。例は、importer が import の時に読む、§3 の一覧に無い種類の file。Unity の import の依存を OSM が解釈する事になるので検出しない。
- 共有版がどの root でも使っていない asset への、手元の壊れた参照。通常の Play と同じ壊れ方をする。
- 保存していない編集・設定と、`AssetDatabase.Refresh` の前の変更。提供側と利用側の両方の呼び手の前提で、利用側は D が Play の前に見る。
- 計画を作ってから、前回の上書きを受け取るか build を始めるまでに変えた条件。今の計画の前提（計画から build が終わるまで source を変えない）と同じで、条件が変わりうる時は計画を作り直す。
- 条件の違いを認めた時に、共有版の root が手元の script で読める事。直列化の形が変わった時の振る舞いは、C2・D が実際のロードで確かめる。

**成立条件（起きなければならない事）**

| # | 条件 |
|---|---|
| S1 | 利用者が選んだ出力先で、Full build → publish → 取得 → 検査つきの計画 → 上書きの build が、公開 API だけで通る。host は target の名前を書かない |
| S2 | 変更が無ければ、違い 0・上書き不要・build 0。同じ編集の 2 回目は前回の上書きを受け取り build 0。`.meta` だけの編集でも上書きが作られる |
| S3 | 違いの在る手元で、host が挙がった集合を認めると、影響を受ける root だけが手元の版で作られ、認めた違いが計画と build の記録に残る |
| S4 | 提供側と利用側が別の checkout（別の `Library`）でも、S2・S3 が成り立つ |

### 受け入れ条件

| # | 条件（検証する最低条件） | 合格の例 / 不合格の例 |
|---|---|---|
| AC1 | 規約の 2 か所の外の出力先が無いか空なら、build はその project の印を置いて使う。印は同時に 1 つの project しか置けない。印の無い中身の在る folder、別の project の印の在る folder、project の `Assets`・`Packages`・`ProjectSettings`・`Library`・`Temp`・`Logs`・`UserSettings`・`obj` の中、途中のどこかにリンクが在る出力先は、何も書かず・消さずに拒む。印が理由の時は、別の folder を選ぶか、印の file を自分で消せばよい事を文に含める（I1） | 合: 既存の file が在る folder を渡すと拒否、中身は前後で同じ。否: `work/` という名前の既存の folder を空にする |
| AC2 | 印の在る出力先の中の `reports`・`work`・`staging`・`content`・`overlay` のどれかがリンクなら、build は mode に依らず、最初の書き込みの前に失敗する（I1） | 合: `overlay` の junction の先の file が変わらない。否: workspace だけを見る |
| AC3 | 規約の 2 か所は、印なしで今までどおり通り、印も置かれない。`PreflightOutput` は今までどおり規約の 2 か所だけを通す（印を見ない）。検査なしの計画の分類と鍵、既存の build・publish の test の答えが変わらない（I3） | 否: 既存の鍵の値が変わる |
| AC4 | 検査つきの計画は、閉包の記録か環境の記録が「あり」でない base（無い・未対応の版・壊れている）を、続けられない理由として返し、計画を渡さない（I2 (a)） | 否: path の比較に落ちて「編集なし」 |
| AC5 | script・package の解決版・設定（`GraphicsSettings`・`QualitySettings` が指す `Assets/` の asset を含む）・Unity の版のどれか 1 つだけが共有版と違う時、その種類と対象（どの folder、どの package、どの file）を違いに挙げ、計画を渡さない。改行だけが違う text は違いに数えない（I2 (c)） | 合: script 1 file に 1 行足すと、その script の folder が 1 件挙がる |
| AC6 | 手元の root に対応する記録の閉包の asset（以下「対応する記録の asset」）が手元に無い時、編集の有無に依らず、その path を違いに挙げ、計画を渡さない（I2 (b)） | 合: A・B を変えずに T だけ消すと、T が挙がる。否: 上書き不要 |
| AC7 | 認めた欠けを編集に数えるのも、AC6 と同じ「対応する記録の asset」だけである。共有版にだけ在る root は、その asset が手元に無くても、違いにも作り直せない root にもならない。AC6 の違いを認めると、その asset を使っていた root が上書きに入り、手元の閉包から作られる。使っていない root は入らない（S3） | 合: A・B が上書きに入り、C は入らない。否: A・B が作り直せない root になる。否: 共有版が足した root D とその material が手元に無いだけで、`Acknowledge` を求める |
| AC8 | 認めは、今回挙がった違いの集合（種類・対象・両側の hash）と完全に一致する時だけ効く。足りない・余る・hash の古い集合では、今回の違いの全てを挙げて計画を渡さない（I2 (e)） | 合: 認めた後に同じ script をもう一度変えると、また止まる。否: 種類だけの指定や真偽値で全部を認める |
| AC9 | 検査つきの計画の鍵は、今の鍵の入力に、検査つきである印と、認めた違いを足した物である。検査なしで作った上書きを受け取らない。認めた後に条件が変わり、改めて認めた計画は、前の上書きを受け取らない（I2 (d)） | 否: script を変えて認め直しても、前回の上書きを返す |
| AC10 | 認めた違いは、計画の公開の欄と、上書きの build の preflight の記録に同じ内容で残る。続けて `Acknowledge` をしても消えない。環境の違いだけを認めた計画の分類は、違いが無い時と同じになる（S3） | |
| AC11 | base が手元の選択を隠す組（既存の `AliasedBaseProblems` の 2 つ目）は、続けられない理由になる。base の宣言の名前が利用側と違う事だけでは止めない（SU-1 の結論） | 合: 名前が違う base で、host が既存の `baseDeclarationName` で名前を明示すると上書きの build が通る |
| AC12 | 欠けの記録を持つ snapshot（部分 checkout の materialize の結果）を検査つきの計画に渡すと、例外になる | 否: 説明の無い欠けのまま分類する |
| AC13 | 環境を build の前後で取る。Full の build は、前後が違う時・取れない時・script の compile 中か compile に失敗している時、環境の記録を publish に渡さず（その共有版は AC4 で止まる）、理由を outcome に残し、publish が警告に出す。Full の build 自体の成否は変えない。検査つきの計画の上書きの build は、計画の時と build の後の環境が違えば失敗する（I2 (f)(g)、I3） | 否: 長い path の file が 1 つ読めないだけで、Full の build が例外で終わる |
| AC14 | 環境の記録を足した manifest を、今の install と再検証がそのまま受け付ける。欄の無い manifest は「記録なし」と読む。manifest が上限を超える時は、環境の記録だけを先に落とし、まだ超える時に今の規則で閉包の記録を落とす（I3） | 否: 環境の記録を足したために、今は載る閉包の記録が消える |
| AC15 | 内部公開を受けない test assembly が、選んだ出力先で、Full build → publish → head → 取得 → 検査つきの計画 → 上書きの build → 同じ編集の 2 回目（build 0）を通す。`.meta` だけの編集で上書きが作られる。T を消すと T が違いに挙がり、認めると A・B が作り直される（`GetDependencies` が消えた texture を返さない事を、実機の前に確かめる）。test が使う OSM の namespace は `OneStarMaker.Build.Selection`・`OneStarMaker.Editor.Build.Materialization`・`OneStarMaker.Editor.Build.Content`・`OneStarMaker.Runtime.BuildContent` とその `Distribution` だけで、target の名前を文字列で書かない（S1、S2、I5） | 否: `SceneResourceMap` か AssetManagement の型を使う |
| AC16 | 実機の 2 つの checkout（提供・利用）で、§5 の case の期待どおりになる。各 case の前後で、checkout の tracked の file と未追跡の file は case が当てた変更の他に変わらない（S4、I4） | 否: 変更の無い利用側で違いが 1 件でも出る |

- ここでは答えない問いと所有する後続:
  - 上書きの登録とロード、Play の前後の後始末、違いを認めて続けた事を Play で知らせる事（C2・D。計画の公開の欄を材料にする）。
  - **手元に置かない範囲を宣言する部分 checkout**（独立した後続スライス。要否は E の凍結前に決める）。初稿は B に入れていたが外した。上位計画 §2 は完全な checkout だけを保証していて、B の既定（宣言の無い欠けは全て挙げて止める）は宣言を後から足しても変わらない。3 つ目の checkout と、取得の範囲を絞った worktree を Harness が扱えるかという独立した未知も、B から消える。
  - 共有版にだけ在って手元の選択に無い root を知らせる事（D。2026-12-31 の owner 裁定と同じく、読む時に知らせる）。手元で変えた asset に当たる時は、今までどおり作り直せない root になる。手元で消した asset だけに当たる時は、D の通知だけになる。
  - 環境の違いを狭く言うための材料（例: 型の直列化の形）と、宣言した追加の入力の比較（必要が出た時の別スライス。記録は種類・名前・hash の組の列なので、種類を足せる）。
  - `Editor/Play` と `Runtime` の 4 file に残る target の名前の直書き（C3）。
  - 他の project で Editor 側を Unity にコンパイルさせる確認（C3 の最初の作業）。Bagel Game の移行の先行（上位計画 §2 の E の手順 1 で、BuildSystem を使わないので B を待たない）。
- スライス分割の判断: **分けない。** 変更理由は 2 つ在る（出力先の安全、共有版との食い違いの検査）が、出力先だけを先に出しても使う経路が無く、検査だけでは OSM の規約の場所でしか動かない。2 つで 1 つの問いになる。部分 checkout は上のとおり分けた。
- 判定定義: GO は AC1〜AC16 が全て成立し、§5 の誤った実装の patch が全て名指しの test を赤にした時。1 つでも欠ければ NO-GO。
- 停止規則: 進める最低条件を満たし、問いに致命的な反証が無ければ GO で終わる。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約: Game → Framework。`UnityEditor` を Runtime に入れない。Unity 側の C# は `#nullable enable`、`record` を使わない。path は `tools/path-budget.json` に従う。製品の asmdef の参照を足さない。test で `Task.Delay` / `Thread.Sleep` を使わない。

### 未決事項（owner の価値判断が要るもの）

| # | 足りない判断 | 選ぶと変わる事 | 推奨 |
|---|---|---|---|
| D-4 | 共有版と違う手元で、挙がった違いを利用側が認めて続ける道を持つか。上位計画 §2 の「不一致は理由を出して中止する」を、「既定で中止し、認めた時だけ続ける」に変える | 持つ: 共有版より進んだ・遅れた checkout と、script を直す人も使える。認めた時に保証するのは、違いが全て挙がり、記録され、影響を受ける root が手元の条件で作られ、古い上書きを返さない事まで。持たない: AC7〜AC10 の認めと S3 を落とし、共有版と同じ commit に居て script・Packages・設定に触れない人だけが使える | **持つ。** 持たないと目的の利用者の大半を外す。知らせて続ける形は owner が既に 2 回選んでいる。本書はこの案で書いてある |

番号は初稿のまま。初稿の D-1（部分 checkout）・D-2（Bagel Game の移行）・D-3（閉包に現れない入力）は、担当が上のとおり決めた。

## 3. 責務マップ

path は `unity/Assets/OneStarMaker/Scripts/` からの相対（`Tests/` は `unity/Assets/OneStarMaker/` から、`tools/` は repo の直下から）。行数は現在 → 予想。

| file | 責務と変更理由 | 所有・寿命 / 依存 / 公開面 | test の境界 |
|---|---|---|---|
| 新規 `Editor/Build/Content/BuildOutputRoot.cs`（0 → 約 120） | 利用者が選んだ出力先を使ってよいかの判定（読むだけ）と、印を置く操作（`FileMode.CreateNew` で作り、読み直して自分の印かを確かめる）。AC1 | 状態なし。印の file（`osm-build-output.json`。版と project の root の正規化した絶対 path）は出力先が所有する。internal | 一時 folder だけで検証できる |
| `Editor/Build/Content/BuildContentCoordinator.cs`（296 → 約 335） | `Build` の境界だけを「規約の 2 か所（今のまま）か、印の規則を通る folder」にし、後者では最初の書き込みの前に 5 つの folder のリンクを調べる。`PreflightOutput` は変えない。`TargetName` を公開にする。環境を build の前後で取り、AC13 を決める | 変えない。公開: 既存の定数 1 つ | 既存の Full・リンクの test と同じ偽 adapter |
| 新規 `Editor/Build/Content/BuildEnvironmentRecord.cs`（0 → 約 190） | project の file から環境の組を作り、共有版の記録と比べて違いを返す | 状態なし。internal。入力は project の root の path と、GUID から閉包の path を引く関数（`GraphicsSettings`・`QualitySettings` の先だけに使う）で、Unity の API を使わない | 一時 folder の木で検証できる |
| 新規 `Editor/Build/Content/ContentOverlayCheckedPlan.cs`（0 → 約 150） | 検査つきの計画の結果: `Blockers`（続けられない理由の文）、`Differences`、渡せる時だけ値の在る `Plan`。違いの型 `ContentOverlayDifference`（種類・対象・両側の hash。値で等しさを決める。host が前回の集合を保存して渡せるよう、constructor も公開）と種類の enum | 不変の値。公開 | 偽の手元（`OverlayPlanWorld`）と一時 folder |
| `Editor/Build/Content/ContentOverlayPlanner.cs`（395 → 約 455） | 公開の入口 `PlanChecked(baseInstall, plan, snapshot, overlayContentSet, artifactsRoot, declaration, accepted)`。記録を確かめ、違いを集め、今の芯に「手元に無い asset を削除と読む」指定を渡して分類し、`accepted` と一致した時だけ計画を入れて返す。警報（500 行）の手前なので、違いの収集と比較は上の 2 file に置く | 変えない。今の 2 つの公開の `Plan` は指定なしで同じ芯を呼び、答えが変わらない | 既存 + 新規 |
| `Editor/Build/Content/ContentOverlayEditDetection.cs`（100 → 約 112） | 指定の在る時だけ、手元に無い「対応する記録の asset」を `unresolved` でなく編集の種類 `Removed` に数える | 変えない | 既存 + 新規 |
| `Editor/Build/Content/ContentOverlayPlan.cs`（327 → 約 350） | 編集の種類 `Removed`（enum の末尾。検査つきの計画だけが返す）、公開の欄 `AcceptedDifferences`（既定は空）、build の後に比べる環境の値（internal）。2 つとも、計画を複写する既存の 2 つの constructor で引き継ぐ。`Acknowledge` と状態の enum は変えない | 変えない | 既存 |
| `Editor/Build/Content/ContentOverlayReuse.cs`（184 → 約 195） | 検査つきの時だけ、鍵に印と認めた違いの行を足す。`KeyVersion` は上げない | 変えない | 既存の鍵の test + 新規 |
| `Editor/Build/Content/BuildContentReport.cs`（481 → 約 498） | 上書きの preflight に認めた違いの欄、outcome に環境の記録と、記録できなかった理由の欄を足す（どちらも後方互換の追加）。500 行を超えるなら、DTO を別 file へ出す事を Phase B が決めてよい | 変えない | 既存 |
| `Editor/Build/Content/ContentPublishReports.cs`（69 → 約 72）、`ContentTransportPublisher.cs`（222 → 約 240） | outcome の環境の記録を manifest に写す。単位の publish は渡さない（版 0）。上限を超えた時は AC14 の順に落とす。記録できなかった理由を警告に出す | 変えない | 既存の publish の test に足す |
| `Runtime/BuildContent/Distribution/ContentTransportManifest.cs`（236 → 約 258） | 任意の欄 `environment`（版と、種類・名前・SHA-256 の組の列）。版 0 は記録なし。install と再検証は見ない | DTO | 既存の検査の test |
| `Tests/Editor/BuildStandalone/`（asmdef の参照に `OneStarMaker.Runtime` を足す） | 公開 API だけの経路の test と、実機の case。今は「参照を足さない」と comment・README・18 章・27 章に在るので、4 か所を「取得の型のために参照し、使う namespace は AC15 に限る。内部公開は受けない」に直す | test 専用 | — |
| 新規 `Tests/Editor/BuildStandalone/Fixture/`（material A・B・C、texture T と `.meta`） | 2 つの checkout で同じ bytes と GUID にするための fixture。A・B は T を参照し、C は参照しない。Unity の API で作る asset は作るたびに bytes が変わるので commit する | test 専用。root の GUID は test が定数で持つ | — |
| 新規 `tools/standalone-b-shared-base.ps1`（0 → 約 130） | 実機の driver。`tools/s44b1-content-units.ps1` と同じ形で、case の列・test の名前・patch・証拠だけを持つ | Harness の scenario の基盤 | — |

**検査つきの計画の 1 回の流れ。** (1) snapshot に欠けの記録が在れば例外。(2) base の manifest を今と同じ規則で照合し、閉包と環境の記録が「あり」でなければ、理由を返して終わる。(3) 環境・Unity の版・手元に無い asset の違いを集める。(4) (3) で挙げた asset の集合をそのまま `Removed` と読んで分類し、隠す組が在れば理由に足す。(5) 理由が 0 件で、違いの集合が `accepted` と一致した時だけ、認めた違いを持つ計画を入れる。host は、前回認めた集合を最初から渡してよい（同じなら 1 回で済み、変わっていれば今回の違いが返る）。

**環境の記録の中身。** 提供側も利用側も同じ規則で project の file から作る。

- `script`: `Assets/` の下の `.cs`・`.dll`・`.asmdef`・`.asmref`・`.rsp` と、shader の include（`.hlsl`・`.cginc`・`.hlslinc`・`.glslinc`）と、それぞれの `.meta`。最寄りの `.asmdef`・`.asmref` の在る folder ごとに 1 組（無ければ `Assets`）。file ごとにしないのは、manifest に約 2,700 行が増え、上限（4 MiB。SampleGame の全体で今 1.03 MB）に近づくからである。shader の include は、`GetDependencies` が返すかを確かめていない。返すなら編集と違いの両方に出るだけで、黙りはしない。
- `package`: `Packages/packages-lock.json` の package ごとの版・出所・hash。埋め込みと local の package は中身の file も含める。記録に残すのは名前と hash だけで、local package の絶対 path は残さない。`Packages/manifest.json` は 1 組。
- `setting`: `ProjectSettings/` の下の file ごとに 1 組（`ProjectVersion.txt` は除く。Unity の版は manifest の `unityVersion` と比べる）。`GraphicsSettings.asset`・`QualitySettings.asset` が指す `Assets/` の asset は、指された asset ごとに、その閉包の file と `.meta` で 1 組。`EditorBuildSettings.asset` などほかの file の先は、Scene の全体を設定に数えてしまうので辿らない。
- text の file（NUL を含まない）は改行を LF に揃えてから hash する。content の source（`sourceFiles`）の比べ方は今の bytes のままで、変えない。
- 記録を作るのは、上書きでない・単位に分けない Full の build だけである。Incremental の build は記録も hash もしないので、OSM の Play の入口が毎回通る build の所要は変わらない。

比較を「build の結果を変える変更だけ」に狭めない。importer・postprocessor・build の callback を含む script のうち、どれが効くかを OSM は言えず、同じだと示せない物を「同じ」と答えるのは黙る道を 1 本足す事になる。狭めるのは、自分の project を知っている host の方針にする。

## 4. 実装計画

- 変更対象: §3 の表。
- 順序: (1) 出力先と target（AC1〜AC3）。(2) 環境の記録の作成・比較と publish（AC5 の比較、AC13、AC14）。(3) 検査つきの計画、認め、鍵、記録（AC4〜AC12）。(4) 公開 API だけの経路の test と fixture（AC15）。(5) 実機の driver（AC16）。各段は前の段の test が通ってから進む。
- Phase B から Phase A へ差し戻す条件: §3 に無い公開の型・参照・寿命が要る。検査なしの `Plan` の答えを変えないと AC が満たせない。変更の無い checkout で環境の違いが出る（Content Directory の build が `ProjectSettings` を書き換える場合を含む）。製品の asmdef の参照を足す必要が出た。
- 対象外を維持する方法: `Runtime/BuildContent` の登録・session・単位の供給の file、`Editor/Play`、`Editor/Build/Materialization`、`SampleGame/` の製品の code を変えない（差分の file の一覧で確かめる）。

## 5. テストとレビュー計画

- 単体テスト（EditMode、偽の手元・偽 adapter・一時 folder。class は全て新規）:

| 受け入れ条件 | test |
|---|---|
| AC1・AC2・AC3 の出力先 | `BuildOutputRootTests`（`OneStarMaker.Tests.Editor`）: `EmptyRoot_IsMarkedAndUsed`、`NonEmptyUnmarkedRoot_IsRejectedUntouched`、`RootMarkedByAnotherProject_IsRejected`、`ProjectManagedFolder_IsRejected`、`RootUnderLink_IsRejected`、`Build_LinkedChildFolder_WritesNothing`（`reports`・`work`・`staging`・`content`・`overlay` の TestCase）、`ConventionalRoot_IsUsedWithoutMark`、`PreflightOutput_StillRejectsMarkedRoot` |
| AC4〜AC12 | `ContentOverlayCheckedPlanTests`（同）: `NoClosureRecord_Blocks`、`NoEnvironmentRecord_Blocks`、`ScriptChanged_IsListedAndStops`、`PackageVersionChanged_IsListedAndStops`、`SettingChanged_IsListedAndStops`、`UnityVersionChanged_IsListedAndStops`、`DeletedDependencyWithoutEdits_IsListedAndStops`、`AcceptedDeletion_RebuildsOnlyRootsThatUsedIt`、`RootOnlyInBaseWithMissingAssets_IsNotReported`、`Accept_RequiresExactSet`、`Acknowledge_KeepsAcceptedDifferencesAndEnvironment`、`AcceptedScript_PlansAsIfEqualAndIsRecorded`、`AcceptedThenChangedAgain_DoesNotReusePrevious`、`UncheckedOverlay_IsNotReusedByCheckedPlan`、`UncheckedPlan_KeyIsUnchanged`（`ComputeKey` に Unity の版を固定値で渡し、変更前の鍵の値を定数で持つ）、`BaseHidingLocalSelection_Blocks`、`DifferentDeclarationNameAlone_DoesNotStop`、`SnapshotWithAbsences_Throws` |
| AC5 の比較、AC13、AC14 | `BuildEnvironmentRecordTests`（同）: `Groups_FollowNearestAsmdef`、`EveryCollectedKind_ChangesItsGroup`（拡張子と `.meta` ごとの TestCase）、`PipelineAssetInAssets_IsASetting`、`LineEndingOnly_IsEqual`、`AddedAndRemovedGroups_AreDifferences`、`LocalPackageContent_IsCompared`、`FullBuild_EnvironmentChangedDuringBuild_PublishesWithoutRecord`、`FullBuild_EnvironmentUnreadable_StillSucceeds`、`FullBuild_WhileScriptsAreNotCompiled_HasNoRecord`、`OversizedManifest_DropsEnvironmentBeforeClosure`、`CheckedOverlayBuild_EnvironmentChangedDuringBuild_Fails`、`Manifest_WithRecord_Installs`、`Manifest_WithoutRecord_ReadsAsMissing` |
| AC15 | `BuildStandaloneSharedBaseTests`（`OneStarMaker.Tests.BuildStandalone.Editor`、実 AssetDatabase と実 build）: `SharedBase_BuildPublishAcquirePlanOverlayAndReuse`、`MetaOnlyEdit_BuildsOverlay`、`DeletedTexture_IsListedThenRebuilt` |

- 差し戻し中の起点 `-Filter`: `BuildOutputRootTests|ContentOverlayCheckedPlanTests|BuildEnvironmentRecordTests|BuildStandaloneSharedBaseTests`
- 判定必須テスト: 起点の 4 class に、変えた code を通る既存の class（`BuildStandalonePathTests|ContentOverlayPlannerTests|ContentUnitOverlayPlannerTests|ContentOverlayBuildAndReuseTests|BuildContentFullModeTests|BuildContentReportTests|BuildContentUnitsTests|ContentUnitReleaseTests|SourceClosurePublishTests|ContentPublishConditionTests|ContentPurposeIndexPublishTests|PublishedOriginAcquireIntegrationTests|OverlayFromLocalEditsIntegrationTests|PlayEntryOverlayTests|VerifyPlayOutputBoundaryTests`）を足した 1 run。下の patch の run。AC16 の実機。class ごとの件数を XML で確かめ、0 件の class が在れば判定に使わない。
- offline .NET の証拠の出所: なし（offline の project を足さない）。
- 15 分以上の実行:
  - 限定 run: 実装 1 回・判定 1 回、各上限 30 分（実 build を含む class が在る）。
  - 実機（AC16）: 動作確認 1 巡。上限 90 分。同じ形の scenario（test 5 回）は、import 済みの checkout で 6〜15 分、初回の import を含む 1 回で 132 分だった（2026-12 の s44b2 の記録）。ここでは import 済みの検証用の checkout 2 つの HEAD を切り替えて使い、初回の import を避ける。60 分以上なので、owner の承認は凍結の時。
  - 合計の上限: 150 分。patch の run は 1 本 5 分以内で、ここに含めない。
- 誤った実装の patch（patch の file は判定 C の担当が言明から書く）:

| # | 言明 | 受け入れ条件 | 赤になる test |
|---|---|---|---|
| P1 | 環境の比較が常に「違い 0」を返す | AC5 | `ContentOverlayCheckedPlanTests.ScriptChanged_IsListedAndStops` |
| P2 | 手元に無い asset を違いに入れない | AC6 | `ContentOverlayCheckedPlanTests.DeletedDependencyWithoutEdits_IsListedAndStops` |
| P3 | 認めた欠けを `Removed` にせず `unresolved` のまま分類する | AC7 | `ContentOverlayCheckedPlanTests.AcceptedDeletion_RebuildsOnlyRootsThatUsedIt` |
| P4 | `accepted` が空でなければ、中身を比べずに認める | AC8 | `ContentOverlayCheckedPlanTests.Accept_RequiresExactSet` |
| P5 | 認めた違いを鍵に足さない | AC9 | `ContentOverlayCheckedPlanTests.AcceptedThenChangedAgain_DoesNotReusePrevious` |
| P6 | 出力先の印が無くても、中身の在る folder を使う | AC1 | `BuildOutputRootTests.NonEmptyUnmarkedRoot_IsRejectedUntouched` |
| P7 | 閉包の記録が無い base を、検査なしの計画と同じに続ける | AC4 | `ContentOverlayCheckedPlanTests.NoClosureRecord_Blocks` |
| P8 | `Acknowledge` が、認めた違いと環境の値を引き継がない | AC10 | `ContentOverlayCheckedPlanTests.Acknowledge_KeepsAcceptedDifferencesAndEnvironment` |
| P9 | 上書きの build の後に環境を比べない | AC13 | `BuildEnvironmentRecordTests.CheckedOverlayBuild_EnvironmentChangedDuringBuild_Fails` |
| P10 | 出力先の中のリンクを workspace でしか調べない | AC2 | `BuildOutputRootTests.Build_LinkedChildFolder_WritesNothing` |

- 全回帰ゲート: **流さない。** 既存の経路に入る変更は、Full の build の報告の欄、publish の manifest の任意の欄、`Build` の出力の境界の 1 分岐、検出・分類・鍵の既定の指定で、上の判定必須テストがそれぞれを直接通る。Play の入口が使う `PreflightOutput` は変えず、変わらない事を `VerifyPlayOutputBoundaryTests` で見る。
- 操作・実行時・目視条件の検証経路（AC16）: Windows の実行担当が、上の driver で流す。checkout は X（提供）と Y（利用）。各 case は `Invoke-ScenarioTests` で名前を選んだ `[Explicit]` の test（`BuildStandaloneSharedBaseCases`）を 1 つ走らせ、test が結果の JSON を証拠の置き場に書く。合否は判定 C の担当が JSON と下の期待を突き合わせる。

| case | checkout | 操作 | 期待（fixture の参照の形から導く。実装の出力を期待にしない） |
|---|---|---|---|
| provide | X | A・B・C を root に Full build → publish → head | 成功。manifest の閉包の記録と環境の記録が版 1 |
| no-edit | Y | 取得 → 検査つきの計画 | 理由 0、違い 0、上書き不要、build 0 |
| edit | Y | T の `.meta` の import の設定を 1 つ変える patch → 計画 → build → もう一度計画 | 編集は T の path で 1 件。上書きの root は A・B だけ。1 回目は build 1、2 回目は build 0 |
| script-edit | Y | 上の patch と、Framework の Runtime の script 1 file に comment を 1 行足す patch → 計画 → 挙がった集合を渡して計画 → build → もう一度同じ集合で計画 | 1 回目は違いが script の組 1 件で、計画なし。認めると上書きの root は A・B、build 1、preflight に認めた違い 1 件。最後は build 0 |
| delete | Y | T とその `.meta` を消す patch → 計画 → 挙がった集合を渡して計画 → build | 1 回目は違いが T の 1 件で、計画なし。認めると上書きの root は A・B だけ、build 1 |

- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: 2 つの checkout の scenario、case ごとの patch、`[Explicit]` の test の選択は、既存の driver（`tools/s43b4-lan-outage.ps1`、`tools/s44b1-content-units.ps1`）が使っている経路である。未確認は 1 件: Content Directory の build の前後で `ProjectSettings` が変わらない事。初回の確認は Phase B の AC15 の test（担当は実装者。前後の環境が違えば記録が書かれず test が落ちる）。落ちた時は §4 の差し戻しの条件に当たる。
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし（AC16 はやり直せる）
- 判定 C の照合 script の方式: なし（JSON 5 件と上の表を、判定の担当が直接突き合わせる）
- 機械検査: `contract-audit`、`docs-audit`、path の予算。AC15 の namespace は、test の 2 file の `using` と完全修飾名を判定の担当が読む（U-B の集合だけを渡したコンパイルは、上位計画 §5 のとおり C の開始前に行う）。
- A0/A1 主担当・モデル・ベンダー: 初稿・revision 2 は Claude（Anthropic）のクラウドの session。revision 3 は Claude（Anthropic）の Windows の session
- 独立レビュー・証拠の監査の担当: 実装の時に、本書の A1・A2 に関わっていない担当を充てる

### 5.1 A2 の独立レビューと A3 の採否

- A2（2027-01-01。担当は全て Claude（Anthropic）の、A1 と別の subagent）。互いの回答は見せていない。入力は固定 base `263f5ee1d32cb8edf2c1be205558f2baf43101c6` の clean な detached checkout と、revision 3 の HANDOFF copy（sha256 `e9e66c63daf839a8a4df2f07d2a2d0fd7b0e9f3416b2be62836938fa73abf2c6`）。
  - アーキテクチャゲートと不変条件の反証: 凍結を止める指摘 4 件、ほか 15 件前後。
  - 目的レビュー: 渡したのは目的と利用者の 2 欄だけ（sha256 `4d00624255598a0a5cc971ca4da0c0086cb2b9a91d37b8a76b26696e9bf597b5`）。file は読ませていない。
  - A0 だけからの代替構成: 目的レビューの回答を記録した後に、同じ担当が出した。
- A3 の統合担当: Claude（Anthropic）。A1 revision 3 と同じ session。引用された code と設定 file は、採用の前に読み直して確かめた。

| 指摘 | 採否 | 理由と反映先 |
|---|---|---|
| 境界を緩めると Play の入口（`PreflightOutput`）の拒否が変わる | 採用 | `Build` だけを変える。AC3、判定必須テスト |
| `overlay`・`content` などがリンクだと外へ書く | 採用 | AC2 を書き直した。P10 |
| 手元に無い asset の範囲が 3 か所で違い、共有版が足した root が「作り直せない root」に化ける | 採用 | 「対応する記録の asset」の 1 つの集合に固定した。AC6・AC7 |
| render pipeline の設定が `Assets/` に在り、違いにも編集にも出ない | 採用 | §3 の `setting`。build の結果が実際に変わるかは未確認だが、上位計画の「設定の不一致」に当たる |
| 親がリンクの出力先、印の競合 | 採用 | AC1、`BuildOutputRoot` |
| compile の途中・失敗の Full build が、disk の script で作ったと名乗る | 採用 | AC13 |
| 環境の記録が落ちた事が提供側に知らされない、取る時の例外が build を落とす、上限で閉包の記録を巻き込む | 採用 | AC13・AC14 |
| `Acknowledge` の複写で新しい欄が消える実装、build 後の比較を外す実装、拡張子の漏れが緑になる | 採用 | 新しい test と P8・P9 |
| 計画の後に条件を変えて、前回の上書きを受け取る | 前提として明記 | 今の計画も、閉包の file について同じ前提を持つ。受け取りの口だけを厳しくしない（「保証しない事」） |
| script を file ごとに記録する | 不採用 | manifest の大きさ。理由を §3 に書いた |
| Unity の版の二重の記録、違いの型の公開の constructor、印の戻し方、path の基準 | 採用 | §3、AC1 |
| 代替構成: 条件の記録を別の file で publish する | 不採用 | 取得と検証が file を 1 つ増やして扱う事になる。manifest の任意の欄は、索引と閉包の記録で 2 回使った形で、base の digest がそのまま守る |
| 代替構成: Unity の版が違えば必ず止める | 不採用 | OSM は Unity の版の互換を制限しない（S4-3b-3 の決定）。違いに挙げて既定で止める |
| 代替構成: 環境の記録の無い共有版も認めて続ける | 不採用 | 何が違うかを挙げられない。公開し直せば直る |
| 代替構成: build のたびに新しい子 folder を作り、空にしない | 不採用 | 今の build の置き方を変える。印とリンクの検査で I1 を満たす |
| 代替構成: shader の include と import の処理が漏れると黙る | 一部採用 | shader の include を記録に足した。import の時に読む任意の file は「保証しない事」に残す |
| 代替構成: 無編集の checkout で差 0 を先に測る | 実施済みと AC16 | 使用済みの 4 つの checkout で 0 件（§1 現況）。2 つの checkout での確認は AC16 の no-edit |
| 代替構成: 入力を 1 種ずつ変え、全体 build の中身と比べる | 不採用 | 1 種ごとに全体 build が要り、B の問いより広い。種類ごとの検出は AC5 の test が持ち、全体との一致は E が見る |
| 目的レビュー: 違いを示して止め、続けるかは開発者が選ぶ。自動で直さない | 一致 | D-4 の推奨と同じ |
| 目的レビュー: 変更の量に応じた待ち時間、導入の軽さ、どちらの版が動いているかの確認 | 後続 | E（性能・導入）、C2・D（取得元の表示）。上位計画 §2・§4 が既に持つ |
