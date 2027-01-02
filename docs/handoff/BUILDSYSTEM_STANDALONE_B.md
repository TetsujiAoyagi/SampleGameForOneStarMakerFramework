# BuildSystem 独立化 B-2 — 共有版に重ねる上書きを、食い違いを黙らせずに作る

[独立化の計画](BUILDSYSTEM_STANDALONE_ENTRY.md) §4 の工程 B を 2 つに分けた 2 つ目である。1 つ目（利用者が選んだ出力先の保護）は B-1 で、[PR #422](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/422) で完了した。契約は [18 章「利用者が選ぶ出力先」](../../unity/Assets/Docs/Architecture/18-asset-description.md#利用者が選ぶ出力先現況)、本書が要る決定は下の「B-1 から引き継ぐ事」、全文は [B-1 の記録（マージ前の版）](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/4a42f9202f5f22a462b94f5094c2b5c4d9eee4a5/docs/handoff/BUILDSYSTEM_STANDALONE_B1.md) に在る。「B-1」「B-2」は独立化の工程名で、開発ワークフローの Phase B と区別する。

## 0. メタデータ

- type: `slice`
- status: `証拠の監査`（完了。発見 C・独立レビュー・判定 C も完了。次は Phase D。計画は revision 9。2 本の独立レビューを統合した revision 8 へ、外部の計画レビューの指摘 4 件を反映した。**凍結済み**）
- branch: `claude/buildsystem-standalone-b2`（B-1 のマージの後の develop から切った。PR の base は develop）。revision 6 までの経緯は [PR #422](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/422) に在る
- implementation base commit: `8cb7abd15502f0099a0948ecef20af245e288296`（B-1 を含む develop）
- implementation head commit: `7f3c8f36ac1d8590f45060a5723faebb091bf279`（外部実装レビューの指摘の修正を含む。§6 の限定 run と動作確認は、修正前の `91fad9a47917934e11d3f26e848c8d9a9ae87d91` の記述である）
- A3 凍結記録: 承認者 owner（root）、2027-01-02、対象 revision 9（`e94cbf3f938b6e6412606b4e5f6c60e96fd413d1`）。根拠: 主担当の会話で「#432は指摘なし、凍結しよ」。外部の計画レビュー 4 巡目は同じ head を読み、凍結を止める新しい指摘は無かった。凍結の commit には、その時の凍結を止めない指摘 1 件（§5 の `AcceptedReplacement_AttributesRemovalByGuid` が見る値）の明文化を含む。受け入れ条件の意味と合否は変えていない
- risk: `high`（公開 API、共有する記録の形式）
- owner: root
- created: 2027-01-01
- expires: 2027-02-28 または置換 revision
- harvest to: Architecture 18（検査つきの計画、環境の記録）、`docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`（2 つの checkout の実測）
- Phase A snapshot の取得案内・状態: 未生成（凍結した計画は、下の blind bundle に入れた）
- C' blind bundle（証拠の監査用）の取得案内・状態: ローカル固定済み（未昇格）。取得案内は git 管理外の既存の置き場。引渡し先は証拠の監査の担当（引渡しは進行役が行う）
- Phase B result の取得案内・状態: 未保存（§6 の run の原記録は、実装した PC の作業 checkout に在るだけ）
- 判定 C の evidence bundle の取得案内・状態: ローカル固定済み（未昇格）。取得案内は git 管理外の既存の置き場。引渡し先は後続の担当と owner。所見と結論を含むので、証拠の監査には渡さない
- 引継ぎ票:
  - 次の Phase・役割: Phase D。harvest、上位計画の状態の更新、本書の削除、最終 head の CI の確認、マージ、後始末。マージの判断は owner が条件つきで済ませている（判定 C が GO、証拠の監査が PASS、未解決の阻害の指摘が無い、最終 head の CI が緑）
  - 対象: implementation base から implementation head まで。判定 C の証拠は全部 implementation head で取った
  - head の保持: implementation head は local の軽量 tag `evidence/buildsystem-standalone-b2/2` で保つ。`/1` は、実装の担当が限定 run の未公開の commit を保つために先に使っていたので、動かしていない
  - 必要な権限: 監査は読み取りと `evidence fetch` だけ。Unity は使わない
  - push、PR の更新、証拠の監査の起動: 進行役が行う（判定 C の担当は行っていない）
  - 停止規則: 証拠の不足・矛盾は判定 C へ、実装の欠陥は B へ差し戻す。§2 の受け入れ条件・不変条件を変える必要が出たら、Phase A の主担当に返す。目的・利用者の文言を変える時、不変条件を弱める時は owner に返す
  - 引き渡さないもの: 証拠の監査の担当へ、レビューの所見と判定 C の結論

### B-1 から引き継ぐ事

- **出力先の契約。** 選んだ出力先で受けるのは、単一の Full と上書きの build だけである。印は `osm-build-output.mark` で、規約の出力先は印を持たない。target の名前は公開の `BuildContentCoordinator.TargetName` で読む。利用条件と保証しない事は 18 章を正とし、本書で広げない。
- **owner の決定（2027-01-02）。** 同時に使い始める時の保証は同じ PC の中だけとする。出力先の確認の順番が 60 秒来なければ、build を始めず、何も書かずに失敗する。別の build の `work/<target>`・`work/<target>.units` とその配下を、出力先に指定しない事を利用条件とする。
- **test の土台。** `OneStarMaker.Tests.BuildStandalone.Editor` は `OneStarMaker.Runtime` を、取得の型のためだけに参照する。一巡の test は `BuildStandaloneOutputRouteTests` に在る。
- **終了 stall。** B-1 では、実 build の `BuildStandaloneOutputRouteTests` を含む run が 4 本とも、XML の完成の後に Unity の終了 stall になった（含まない run は全て自然終了。原因は調べていない）。本書での扱いは §2 の D-5 に書く。
- **B-1 から残った入力は、どれも本書で受けない。** 上位計画 §4 の B の一覧は「該当の code を次に変えるスライスが受ける」としていて、本書は workspace の配置、`UnityContentDirectoryAdapter`、出力先の順番待ちを変えない。一時の folder の片付けの失敗は、AC16 の未追跡の file の照合で見える。

## 1. 目的と対象外

- 目的: 既存の Unity プロジェクトで共有ビルドに手元の変更を重ねて Play したい
- 利用者: 既存の Unity プロジェクトで作業する開発者

目的と利用者は上位計画 §1 の原文のままで、本書は変えない。B が担うのは Editor の側だけである。共有版を作って渡し、受け取った側で手元の編集から上書きを作る所までを扱い、登録・ロード・Play は C2 と D が持つ。

### この計画が大事だと考える事

共有版を使う開発者は、自分の編集が画面に出たのか、古い物を見ているのかを、毎回は確かめない。黙って古い内容で動く道が 1 本でも在れば、その道具は信用されなくなる。だから B の中心は、**共有版と手元が食い違っている時に、食い違いを黙らせない事**である。

ただし、黙らせない事と続けさせない事は別である。script・Packages・設定が共有版と同じで、asset を 1 つも消していない人だけが使える形でも、通常の編集には価値が在る（同じ commit に居る必要は無い）。ただし script を 1 行直した人は毎回止まる。そこで食い違いを 2 つに分ける。

- **違い**: 共有版と手元で何が違うかを全て挙げられる物。script・Packages・設定・Unity の版の違いと、共有版が使った asset が手元に無い事。全て挙げて既定で止め、host がその集合をそのまま認めた時だけ続ける。
- **続けられない理由**: 何が違うかを言えない、または続けても手元の版が出ない物。共有版の閉包の記録か環境の記録が使えない事、手元の環境が取れない事（file が読めない、script の compile 中か compile に失敗している）、共有版が手元の選択を隠す事（既存の `AliasedBaseProblems`）。認める道を持たない。

違いを認めて続ける時の意味は、2 種類で違う。

- **手元に無い asset** を認めるのは、「手元の版にはその asset が無い」と読む事への同意である。どの root が使っていたかは、共有版と手元の依存の記録から特定できる。だから影響を受ける root を手元の版で作り直す。
- **環境の違い**（script・Packages・設定・Unity の版）を認めるのは、「上書きに入らない root は、共有版の条件で作った物のまま使う」事への同意である。**どの root に影響するかは特定できないので、作り直さない。** 例えば root の選択も asset も同じで、texture の取り込みの処理だけを script で変えた時は、認めた計画は上書き 0 件になり、その texture を使う root は共有版の取り込みの結果のままである。手元の環境の変更を全ての root に反映したい時は、条件を揃えた共有版を作り直す。

**手元に無い asset** を「違い」に入れるのは、共有版が新しくて asset が増えた時と、手元で asset を消した時の両方で必ず起きるからである。Framework は、消したのか取得していないのかを見分けられない。だから見分けずに止め、続けるかを利用側に決めてもらう。**取得していないだけの asset を認めてはいけない。** 認めると、それを使う root がその asset を欠いたまま作り直され、共有版の正しい版を隠す。正しい操作は、取得してから計画し直す事である。

- 対象外: 出力先の選択と保護（B-1）。環境の違いが影響する root の推定。登録・ロード・Play（C1・C2・D）。assembly の分割（C3）。単位に分けた共有版を base にする検査つきの計画（E の別の実証）。Windows 以外の target と複数 target。他の project への持ち込み（C3 と E。Editor 側が `OneStarMaker.Runtime` の全体を参照しているので、B の時点では他の project へ単独で持ち込めない）。手元に置かない範囲を宣言する部分 checkout（§2「ここでは答えない問い」）。`artifacts/bs2b` と `TestResults/bs3-fixture` を host の規約へ移す事。

### 現況（`8cb7abd1` の code と実測で確かめた事）

| 事実 | 根拠 |
|---|---|
| 公開 API だけで、build → publish → head → 取得 → 計画 → 上書きの build まで繋がる。出力先と target の読み口は B-1 で足した | `ContentTransportPublisher.Publish`、`ContentOriginHeadWriter.Write`、`ContentAcquisition.AcquireAsync`、`ContentOverlayPlanner.Plan` |
| 依存の file を消すと、`AssetDatabase.GetDependencies` はその path も、その先の依存も返さない。だから単独の materialize は欠けを見つけずに成功し、消した事は共有版の記録との比較でしか分からない | `docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`「依存の file だけが無い時の `GetDependencies`」（6000.6.9f1 の実測） |
| 閉包の記録が在る base で、依存の file だけを手元から消し、他に編集が無いと、計画は「上書き不要」になる | `ContentOverlayPlanner.Classify` の `affected`（欠けは `unresolved` に入り、編集に数えない） |
| 依存が 1 つでも手元に無い root は、影響があると「作り直せない root」になる。手元の閉包が揃っていても作り直さない | 同 `sourceAbsent` |
| 共有版の記録は Unity の版を持つが、script・Packages・設定の情報を持たない。上書きの再利用の鍵も持たない | `ContentTransportManifest`、`ContentOverlayReuse`（既知の制約と明記） |
| 単独の materialize は、欠けが 1 件でも在れば snapshot を返さない（完全な checkout が前提） | `BuildCandidateMaterializer.Materialize` |
| render pipeline の設定の asset は `Assets/` に在り、`GraphicsSettings.asset` と `QualitySettings.asset` が GUID で指す。root の閉包にも `ProjectSettings/` の比較にも現れない | `unity/ProjectSettings/` の GUID を `Assets/` の `.meta` と突き合わせた |
| 公開の条件と、公開の時に読む報告の形は 1 か所ずつに在る | `ContentPublishPolicy`、`ContentPublishReports`（PR #421） |
| 別の条件で作られた内容が混ざる事を、知らせて続ける owner 裁定が 2 件在る（作り直せない root: 2026-11-23。利用範囲の外の root: 2026-12-31） | [SHARED_BUILD_SUPPLY_AND_PLAY_SCOPE.md](SHARED_BUILD_SUPPLY_AND_PLAY_SCOPE.md) §2.1・§2.2 |
| §3 の環境の記録と同じ対象（約 2,700〜2,900 file、約 21 MB）を、Editor で使ってきた 4 つの checkout で読み、各 HEAD の内容と比べた。改行を揃えると、LFS の pointer と実体の違い（DLL 130 件で、中身の照合はしていない）の他に違いは 0 件だった。改行を揃えないと 1,166〜1,274 file が違う | 2027-01-01 に 20 行の script で測定（Unity なし） |
| 同じ対象を読んで hash する時間は、温まった状態で 0.5〜1.5 秒、冷えた状態の 1 例で約 8 秒 | 同上 |
| Editor の設定を一度変えて元へ戻すだけで、`ProjectSettings/EditorSettings.asset` の 2 行が書き換わる事が在る（値の違いではなく、保存の形の違い）。過去の実機の case の記録 60 件で、`ProjectSettings` に差が残ったのは、Play の設定を切り替えて戻した 1 件だけだった。利用者の手元では、この形の「設定の違い」が挙がりうる | 2027-01-01 に過去の `restore-before.*` を読んだ。`tools/run-tests.ps1` の `Assert-EditorSettingsKnownDrift` も同じ 2 行を扱う |

### UC ごとの利用者の入力

| UC | 利用者が選ぶ・入れるもの（誰がいつ） | 機械が決めるもの | 目的からの正当化 |
|---|---|---|---|
| 共有（提供する担当） | root の一覧（X6a と同じ）、公開先。出力先は B-1 | 閉包、環境の記録、識別 | 何を共有するかは提供側にしか決められない |
| 編集（利用する開発者） | 取得元と cache の場所（開発時に 1 回） | 編集の検出、違いの一覧、作り直す root、再利用 | 共有版をどこから取るかは利用者にしか決められない |
| 編集（方針） | 挙がった違いを認めて続けるか（host の方針。計画が挙げた一覧を見て決める） | 違いの一覧、認めた違いの記録、上書きの鍵 | 上書きに入らない root が手元の環境の変更を映さない事を受け入れるかは、自分の変更を知っている利用者の判断（D-4） |
| 編集（方針） | 作り直せない root を認めて続けるか（既存の `Acknowledge`） | 集合と理由 | 2026-11-23 の owner 裁定と同じ |

編集の一覧、依存の一覧、上書きの対象、build の手順は、どの UC でも入力にしない。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: SceneResourceMap を持たない host が、別の checkout で作られた共有版に重ねる上書きを、公開 API だけで作れるか。共有版と手元が食い違う時に、食い違いを全て挙げて止まるか（段 1）。認めた時だけ、何を作り直し何を共有版のまま使うかを偽らずに続けられるか（段 2）。

### 進める最低条件

**不変条件（起きてはいけない事）**

| # | 主張 | 主張を崩しうる既存の経路 |
|---|---|---|
| I2 | 検査つきの計画は、挙げられる違いを挙げずに、上書きを作らず、「上書き不要」とも言わず、前回の上書きも返さない | (a) 閉包の記録が無い base を path の比較で続ける分岐、(b) 依存だけを消すと上書き不要になる分類、(c) 閉包に入らない入力（script・Packages・設定）、(d) それを鍵に持たない `GetReusableResult`、(e) 前の認めの使い回し、(f) 環境の記録を取った後、build が終わるまでに条件が変わる事、(g) 提供側の disk の script と、Editor が読み込み済みの assembly が違う事（compile の途中と失敗）、(h) 手元に無い asset の範囲が、違いの一覧と分類とで食い違う事、(i) 利用側の compile の途中か失敗の間に計画・build した上書きは、古い assembly で作られたのに新しい script の hash を鍵に持ち、compile の後に同じ鍵で返る事 |
| I3 | 今の経路の答えを変えない（OSM の Play の入口、規約の出力先の build、検査なしの計画、記録の無い旧い共有版、旧い runtime の install） | manifest に欄を足す事（上限を超えた時に閉包の記録を巻き込む事を含む）、環境を取る時の例外、`Detect`・`Classify`・`ComputeKey` に入力を足す事 |
| I4 | 利用者の作業を変えない（source、`.meta`、`ProjectSettings`、開いている Scene の構成、公開先の既存の物） | publish の `.staging`、Unity が開いている間に書く file。build の一時の folder の片付けは B-1 が持つ |
| I5 | 経路が、内部公開と OSM 固有の型に頼らない | 取得の型が `OneStarMaker.Runtime` に在るので、経路の test がその assembly を参照する事 |

探索した境界: 計画器の検出と分類、再利用の鍵、publisher、報告の DTO、manifest の検査。

**保証しない事（18 章に明記する）**

- 閉包にも環境の記録にも現れない依存。例は、importer が import の時に読む、§3 の一覧に無い種類の file と、project の file でなく `Library` や PC に残る個人の Editor の設定（texture の圧縮・最大の大きさの上書き、有効な Build Profile の選択など）と、sprite を使う root の閉包に現れない sprite atlas。Unity の import の依存を OSM が解釈する事になるので検出しない。
- 手元の root と GUID が同じ記録の root が使っていない asset への、手元の壊れた参照（手元で足した root や、手元で足した参照の先）。通常の Play と同じ壊れ方をする。
- 保存していない編集・設定と、`AssetDatabase.Refresh` の前の変更。提供側と利用側の両方の呼び手の前提で、利用側は D が Play の前に見る。
- 計画を作ってから、前回の上書きを受け取るまでに変えた条件。今の計画の前提（計画の後に source を変えない）と同じで、条件が変わりうる時は計画を作り直す。build する時は、build の前後の環境と、後の閉包の file を、計画の値と比べて失敗にする。
- 環境の違いを認めた時に、上書きに入らない root が手元の環境の変更を映す事（§1）と、共有版の root が手元の script で読める事。直列化の形が変わった時の振る舞いは、C2・D が実際のロードで確かめる。
- 取得していない asset の欠けを、消した asset と見分ける事。取得の範囲を絞った checkout で欠けを認めると、その asset を使う root は欠けたまま作り直され、共有版の正しい版を隠す。部分 checkout の宣言のスライスまでは、その使い方で欠けを認めない（完全な checkout を前提にする）。`ContentOverlayDifference` の API の文書と、違いを挙げる文にも「認めると、この asset が無い物として作り直す。取得していないだけなら、認めずに取得する」と書く。

**成立条件（起きなければならない事）**

| # | 条件 |
|---|---|
| S1 | 利用者が選んだ出力先（B-1）で、Full build → publish → 取得 → 検査つきの計画 → 上書きの build が、公開 API だけで通る |
| S2 | 変更が無ければ、違い 0・上書き不要・build 0。同じ編集の 2 回目は前回の上書きを受け取り build 0。`.meta` だけの編集でも上書きが作られる |
| S3 | 手元に無い asset を認めると、それを使っていた root だけが手元の版で作られる。環境の違いを認めると、環境の違いが無い時と同じ root だけが上書きに入り（通常の分類で上書き不要なら 0 件）、認めた違いが計画に残る。上書きを build した時はその記録にも残る |
| S4 | 提供側と利用側が別の checkout（別の `Library`）でも、S2・S3 が成り立つ |

### 受け入れ条件

番号は revision 4 のまま（AC1・AC2 は B-1 へ移した）。判定は 2 段に分ける。

- **段 1（違いが在れば止まる）**: AC3〜AC6、AC9 の印、AC11〜AC14、AC15・AC16 の認める前まで。
- **段 2（認めて続ける。D-4）**: AC7、AC8、AC9 の認めた違い、AC10、AC15・AC16 の認めた後。

| # | 条件（検証する最低条件） | 合格の例 / 不合格の例 |
|---|---|---|
| AC3 | 検査なしの計画の分類と鍵、既存の build・publish の test の答えが変わらない。既存の test は書き換えない（I3） | 否: 既存の鍵の値が変わる。否: 環境の記録を足したために `SourceClosurePublishTests` の期待を直す |
| AC4 | 検査つきの計画は、閉包の記録か環境の記録が「あり」でない base（無い・未対応の版・壊れている）と、手元の環境が取れない時（file が読めない、script の compile 中か compile に失敗している）を、続けられない理由として返し、計画を渡さない。列挙した file が読めない事を「無い」と読まない（I2 (a)(i)） | 否: path の比較に落ちて「編集なし」。否: 版 2 の閉包の記録で「上書き不要」。否: 手元の環境が取れない時に「違い 0」として続ける |
| AC5 | script・package の解決版・設定（`GraphicsSettings`・`QualitySettings` が指す `Assets/` の asset を含む）・Unity の版のどれか 1 つだけが共有版と違う時、その種類と対象（どの folder、どの package、どの file）を違いに挙げ、計画を渡さない。改行だけが違う text は違いに数えない。違いが在っても途中で止めず、ほかの種類と、手元に無い asset を全て集める（I2 (c)） | 合: script 1 file に 1 行足すと、その script の folder が 1 件挙がる |
| AC6 | 手元の選択の root と **GUID が同じ**記録の root の閉包の asset（以下「対応する記録の asset」。logical key・表現・kind は違ってよい）が手元に無い時、編集の有無に依らず、その path を違いに挙げ、計画を渡さない（I2 (b)） | 合: A・B を変えずに T だけ消すと、T が挙がる。合: A の logical key を変えて T を消しても、T が挙がる。合: T を消して同じ path に別の画像を置いても、T が挙がる。否: 上書き不要 |
| AC7 | 認めた欠けを編集に数えるのも、AC6 と同じ「対応する記録の asset」だけである。欠けは、GUID が同じ記録の root の閉包に、その GUID が在る手元の root にだけ当てる。path の一致では当てない（同じ path に別の asset を置いた時、それを使う root は、その asset の編集として数える）。AC6 の違いを認めると、その asset を使っていた手元の root が上書きに入り、手元の閉包から作られる。使っていない root は入らない。**共有版にだけ在る root は、認めた欠けを理由に「作り直せない root」にしない。** 同じ asset を手元の root と共有していても同じである。だから、消した asset を認めた事だけを理由に、別に `Acknowledge` を求める事は無い。通常の編集が共有版にだけ在る root に当たる時は、今までどおり作り直せない root になる（S3） | 合: A・B が上書きに入り、C は入らない。共有版にだけ在る D も T を使う時、T を認めるだけで A・B を build でき、D は作り直せない一覧に出ない。否: A・B が作り直せない root になる。否: 共有版が足した root D とその material が手元に無いだけで、`Acknowledge` を求める |
| AC8 | 認めは、今回挙がった違いの集合（種類・対象・両側の hash）と完全に一致する時だけ効く。足りない・余る・hash の古い集合では、今回の違いの全てを挙げて計画を渡さない。今回の違いが 0 件なら、認める物が無いので `accepted` を見ずに計画を渡す（I2 (e)） | 合: 認めた後に同じ script をもう一度変えると、また止まる。否: 種類だけの指定や真偽値で全部を認める。否: 前回認めた script を元へ戻した host が、理由も違いも無いまま計画を受け取れない |
| AC9 | 検査つきの計画の鍵は、今の鍵の入力に、検査つきである印と、認めた違いを足した物である。検査なしで作った上書きを受け取らない。認めた後に条件が変わり、改めて認めた計画は、前の上書きを受け取らない（I2 (d)） | 否: script を変えて認め直しても、前回の上書きを返す |
| AC10 | 環境の違いだけを認めた計画の分類は、違いが無い時と同じになる。環境の違いを除いた通常の分類で上書き不要なら、上書き 0 件だが、認めた違いを公開の欄に持つ。手元で足した root や logical key を変えた root は、asset の編集が無くても、今までどおり上書きに入る。host はその欄が空でない事で、共有版と手元の環境が違うまま使う事を知れる。上書きを build した時は、同じ内容が preflight の記録にも残る。続けて `Acknowledge` をしても消えない（S3） | 合: root の選択と asset が同じで script だけを変えると、認める前は止まり、認めた後は上書き 0 件で違い 1 件が残る。否: 「上書き不要」とだけ答え、違いが消える |
| AC11 | base が手元の選択を隠す組（既存の `AliasedBaseProblems` の 2 つ目）は、続けられない理由になる。base の宣言の名前が利用側と違う事だけでは止めない（SU-1 の結論） | 合: 名前が違う base で、host が既存の `baseDeclarationName` で名前を明示すると上書きの build が通る |
| AC12 | 欠けの記録を持つ snapshot（部分 checkout の materialize の結果）を検査つきの計画に渡すと、例外になる | 否: 説明の無い欠けのまま分類する |
| AC13 | 環境を build の前後で取る。Full の build は、前後が違う時・取れない時・script の compile 中か compile に失敗している時、環境の記録を publish に渡さず（その共有版は AC4 で止まる）、理由を outcome に残し、publish が警告に出す。build の時と publish の時で Unity の版が違う時も、同じに扱う。Full の build 自体の成否は変えない。検査つきの計画の上書きの build は、build の前と後のそれぞれで、環境が取れない時と、**計画が持つ値**と違う時に、`EnvironmentChangedDuringBuild` で失敗する。前の照合は Unity を呼ぶ前に行い、落ちたら Unity を呼ばない（I2 (f)(g)(i)、I3） | 否: 長い path の file が 1 つ読めないだけで、Full の build が例外で終わる。否: 計画の後に設定を変えて build すると、build の直前の値と比べて成功する。否: 計画と違う環境で build を始め、build の間に計画の値へ戻ると成功する |
| AC14 | 環境の記録を足した manifest を、今の install と再検証がそのまま受け付ける。欄の無い manifest は「記録なし」と読む。manifest が上限を超える時は、環境の記録だけを先に落とし、まだ超える時に今の規則で閉包の記録を落とす（I3） | 否: 環境の記録を足したために、今は載る閉包の記録が消える |
| AC15 | 内部公開を受けない test assembly が、B-1 で選べるようになった出力先で、Full build → publish → head → 取得 → 検査つきの計画 → 上書きの build → 同じ編集の 2 回目（build 0）を通す。`.meta` だけの編集で上書きが作られる。T を消すと T が違いに挙がり（段 1）、認めると A・B が作り直される（段 2）。test が使う OSM の namespace は `OneStarMaker.Build.Selection`・`OneStarMaker.Editor.Build.Materialization`・`OneStarMaker.Editor.Build.Content`・`OneStarMaker.Runtime.BuildContent` とその `Distribution` だけで、target の名前を文字列で書かない（S1、S2、I5） | 否: `SceneResourceMap` か AssetManagement の型を使う |
| AC16 | 実機の 2 つの checkout（提供・利用）で、§5 の case の期待どおりになる。各 case で、**Harness が checkout を戻す前**の tracked の file・index・未追跡の file が、case が当てた patch の他に変わっていない（S4、I4）。終了 stall で止めた case では、この条件は止めた時点までの状態で成立とし、終了の時の書き込みは条件に含めない（D-5） | 否: 変更の無い利用側で違いが 1 件でも出る。否: Unity が余分な `.meta` を 1 件残したのに、戻した後の状態だけを見て合格にする |

- ここでは答えない問いと所有する後続:
  - 上書きの登録とロード、Play の前後の後始末、違いを認めて続けた事を Play で知らせる事（C2・D。計画の公開の欄を材料にする）。
  - **手元に置かない範囲を宣言する部分 checkout**（独立した後続スライス。**持つかどうかは D の凍結前に決める**）。認めが実際に使われるのは D が Play につないだ時で、宣言が無いままだと、取得の範囲を絞った利用者に在る道が「欠けを認めて壊す」だけになるからである。D の前に作るか、作らずに D が完全な checkout だけを受けるかは、上位計画 §2 の保証の範囲なので D の凍結で選ぶ。初稿は工程 B に入れていたが外した。上位計画 §2 は完全な checkout だけを保証していて、B の既定（宣言の無い欠けは全て挙げて止める）は宣言を後から足しても変わらない。3 つ目の checkout と、取得の範囲を絞った worktree を Harness が扱えるかという独立した未知も、B から消える。
  - 共有版にだけ在って手元の選択に無い root を知らせる事（D。2026-12-31 の owner 裁定と同じく、読む時に知らせる）。手元で変えた asset に当たる時は、今までどおり作り直せない root になる。手元で消した asset だけに当たる時は、D の通知だけになる（AC7）。
  - 環境の違いを狭く言うための材料（例: 型の直列化の形）と、宣言した追加の入力の比較（必要が出た時の別スライス。記録は種類・名前・hash の組の列なので、種類を足せる）。
  - `Editor/Play` と `Runtime` の 4 file に残る target の名前の直書き（C3）。
  - 他の project で Editor 側を Unity にコンパイルさせる確認（C3 の最初の作業）。Bagel Game の移行の先行（上位計画 §2 の E の手順 1 で、BuildSystem を使わないので B を待たない）。
- スライス分割の判断: 工程 B を B-1（出力先の保護）と B-2 に分けた。B-2 の 2 つの段は、別のスライスに**しない**。同じ型・計画器・鍵を触り、分けると同じ file のレビューと実機の一巡が 2 回要る。公開 API の形（`accepted` の引数と `Differences`）は最初に決め、実装と判定だけを段に分ける。
- 判定定義: 判定 C は 1 回で、段ごとに GO / NO-GO を書く。段の GO は、その段の受け入れ条件が全て成立し、§5 のその段の patch が全て名指しの test を赤にした時。スライスの GO は両方の段の GO である。段 1 だけが GO で、段 2 を短く直せない時は、段 2 を別のスライスへ移し、`accepted` を外した head を段 1 だけで終えてよい。この時も、段 1 の受け入れ条件（AC15・AC16 の認める前までを含む）と P1・P2・P7・P9・P11〜P14 は判定の対象に残す。限定 run に加えて、外した差分が届く証拠と、まだ取れていない証拠だけを、最終の head で取り直す（計画器が変わるので、実機の `script-only`・`delete` の認める前は届く側に入る）。
- 停止規則: 進める最低条件を満たし、問いに致命的な反証が無ければ GO で終わる。
- A3 後の例外承認: なし
- 決定記録:
  - **D-5（2027-01-02、owner。主担当の会話で「b-1の証拠は採用で stall起きても証拠は採用です」）: 既知の終了 stall で止めた run も、判定 C の証拠に採用する。** B-1 の証拠の採用もここで改めて確認された。本書では、限定 run・patch の run・AC16 の case の全てに当てる。stall を理由に取り直さない。
    - 条件は、[PR #431](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/431) が `tools/Harness/README.md` に置く「止めた run を証拠に使う条件」の全部とする。#431 がマージされていなくても、本書には同じ条件を当てる。test の失敗、XML の未完成、別の理由で止めた run は、今までどおり不成立とする。
    - AC16 の case は見張りを通らず、driver が `run-tests.ps1` を直接起こす。見張りの summary の代わりに、note へ次を書く: 完成を確かめた出力と時刻、止めた時刻と PID、CIM で process が居なくなった事、止めた後に `run-tests.ps1` の pwsh が終わった事。基盤の記録は、`test-run` の `stepIsCurrent` と `terminationConfirmed` が真、`case-end` が `base=ok` である事も要る。
    - 実行担当が止める前に見る出力は、`results.xml` の root が閉じた事と、その case の JSON が書けている事である。`restore-before.*` は、Unity が終わった後に Harness が採る物なので、止めてよいかの判断では待たない。止めた後に在る事を、合否の突き合わせで見る。
    - 止めた run が示すのは、test の結果と、止めた時点までの file の状態である。Unity が終了の時に書く file は示さない。だから I4 の範囲は **case ごと**に決める。判定の記録に、case ごとに「自然終了」か「止めた」かと、確かめた範囲（自然終了なら終了の後まで、止めたなら止めた時点まで）を書く。ある case の自然終了を、止めた別の case の証拠にしない。止めた case の終了の時の保全は **GO の条件に含めず**、未確認として残す。18 章へ移す時も、操作ごとに同じ範囲で書く。
  - 2 種類の `NotInBase` の扱い（担当。上位計画 §3・§4 が凍結の前に決めるとした物）: 作り直せない理由の `NotInBase` は、手元に欠けが在る root か、閉包の記録の無い base でしか出ない。検査つきの計画は、前者を AC12 の例外、後者を AC4 の理由で先に止めるので、この理由には届かない。上書きに入れた root の `NotInBase`（手元で足した root）は拒まず、今までどおり上書きに入れる（AC10）。完全な checkout では、足した root は手元の版で作れるからである。
  - 手元の環境が取れない時の扱い（担当、revision 7）: revision 6 は共有版の側の記録の欠けだけを決めていて、手元の側が抜けていた。環境を取る関数は 1 つにし、値か、取れない理由のどちらかを返す。Full の build は記録なし、検査つきの計画は続けられない理由、検査つきの上書きの build は失敗と読む。
  - D-4（2027-01-01、owner。主担当の会話で「持つ、で」）: 共有版と違う手元で、挙がった違いを利用側が認めて続ける道（段 2）を**持つ**。上位計画 §2 の「不一致は理由を出して中止する」は、「既定で中止し、認めた時だけ続ける」になる。script を直している人と、共有版より進んだ・遅れた checkout も使える。保証するのは、違いが全て挙がって記録される事、消した asset を使っていた root が手元の版になる事、古い上書きを返さない事まで。**環境の変更が、上書きに入らない root に反映される事と、取得していないだけの asset を認めた時の内容は保証しない。** 本書は初めからこの案で書いてあるので、受け入れ条件・責務・test は変わらない。
- 本文へ転記した実装制約: Game → Framework。`UnityEditor` を Runtime に入れない。Unity 側の C# は `#nullable enable`、`record` を使わない。path は `tools/path-budget.json` に従う。製品の asmdef の参照を足さない。test で `Task.Delay` / `Thread.Sleep` を使わない。

### 未決事項

なし。初稿の D-1（部分 checkout）・D-2（Bagel Game の移行）・D-3（閉包に現れない入力）は担当が上のとおり決め、D-4 と D-5 は owner が決めた（決定記録）。D の番号は初稿のまま。

## 3. 責務マップ

path は `unity/Assets/OneStarMaker/Scripts/` からの相対（`Tests/` は `unity/Assets/OneStarMaker/` から、`tools/` は repo の直下から）。行数は現在 → 予想。

| file | 責務と変更理由 | 所有・寿命 / 依存 / 公開面 | test の境界 |
|---|---|---|---|
| `Editor/Build/Content/BuildContentCoordinator.cs`（347 → 約 375） | 環境を build の前後で取り、AC13 を決める。取るのは、出力先の順番待ちの外である（冷えた状態の約 8 秒の間、他の build を待たせない） | internal の constructor に、環境を取る関数を省略可の引数で足す。**省略した時は環境を取らない**（記録なし・理由なし・警告なし）。公開の constructor だけが下の `UnityBuildEnvironment` を渡す。だから偽 adapter の既存の test は、答えも所要も変わらず、実 project の中身にも依らない | 既存の Full の test と同じ偽 adapter に、環境を取る関数の偽物を渡す |
| 新規 `Editor/Build/Content/BuildEnvironmentRecord.cs`（0 → 約 220） | project の file から環境の組を作り、共有版の記録を読み、比べて違いを返す。取れるかの判断（compile の途中・失敗、読めない file、text でない設定の file）も、閉包を `Assets/` の下に絞る事も、ここが持つ | 状態なし。internal。入力は project の root の path、Unity の版、compile の途中か・失敗しているかの 2 つの真偽の値、GUID から閉包の path を引く関数（`GraphicsSettings`・`QualitySettings` の先だけに使う）で、Unity の API を使わない。file の hash に `ContentSourceHashes.Sha256File` を使わない（開けない長い path を「無い」と読む） | 一時 folder の木で検証できる |
| 新規 `Editor/Build/Content/UnityBuildEnvironment.cs`（0 → 約 40） | 上の入力を Editor から集めて渡すだけ。分岐を持たない | 状態なし。internal。Editor の main thread。公開の coordinator と公開の `PlanChecked` が渡す口 | 閉包の配線は、実 Editor で読むだけの test。compile の状態を渡す 2 行は、判定 C が読んで確かめる（§5） |
| 新規 `Editor/Build/Content/ContentOverlayCheckedPlan.cs`（0 → 約 150） | 検査つきの計画の結果: `Blockers`（続けられない理由の文）、`Differences`、渡せる時だけ値の在る `Plan`。違いの型 `ContentOverlayDifference`（種類・対象・両側の hash。値で等しさを決める。host が前回の集合を保存して渡せるよう、constructor も公開）と種類の enum | 不変の値。公開 | 偽の手元（`OverlayPlanWorld`）と一時 folder |
| `Editor/Build/Content/ContentOverlayPlanner.cs`（395 → 約 460） | 公開の入口 `PlanChecked(baseInstall, plan, snapshot, overlayContentSet, artifactsRoot, declaration, accepted)`。記録を確かめ、違いを集め、今の芯に「手元に無い asset を削除と読む」指定を渡して分類し、`accepted` と一致した時だけ計画を入れて返す。手元の選択に無い root の分類（`NotInLocalSelection`）では、`Removed` を編集に数えない（AC7）。今の `AliasedBaseProblems` は、記録が使えない事と、手元の選択を隠す組の 2 種類を 1 つの列で返す。隠す組の判定を internal の関数に分け、検査つきの計画はそれだけを呼ぶ（AC11）。環境を取る関数と手元の読み口を受ける internal の overload を、今の `Plan` と同じ形で置く。警報（500 行）の手前なので、違いの収集と比較は上の 2 file に置く | 変えない。今の 2 つの公開の `Plan` は指定なしで同じ芯を呼び、答えが変わらない | 既存 + 新規 |
| `Editor/Build/Content/ContentOverlayEditDetection.cs`（100 → 約 112） | 指定の在る時だけ、手元に無い「対応する記録の asset」を `unresolved` でなく編集の種類 `Removed` に数える。`HitsLocal` は path の一致でも当てるので、`Removed` には使わない（AC7） | 変えない | 既存 + 新規 |
| `Editor/Build/Content/ContentOverlayLocalSource.cs`（87 → 約 95） | 検査つきの計画に渡す時だけ、GUID の引いた path が今もその GUID の物かを `AssetPathToGUID` で確かめ、違えば「手元に無い」と答える。違いの収集と分類が同じ読み口を使うので、食い違わない（I2 (h)） | 変えない。検査なしの計画には今の読み方を渡す | 実 AssetDatabase で、build なし |
| `Editor/Build/Content/BuildContentProjection.cs`（177 → 約 180） | 公開の enum `BuildContentIssueCode` の末尾に `EnvironmentChangedDuringBuild` を足す。環境が取れない時も同じ code で、文に理由を書く | 公開の追加 | AC13 の test が code まで見る |
| `Editor/Build/Content/ContentOverlayPlan.cs`（327 → 約 350） | 編集の種類 `Removed`（enum の末尾。検査つきの計画だけが返す）、公開の欄 `AcceptedDifferences`（既定は空）、build の後に比べる環境の値（internal）。2 つとも、計画を複写する既存の 2 つの constructor で引き継ぐ。`Acknowledge` と状態の enum は変えない | 変えない | 既存 |
| `Editor/Build/Content/ContentOverlayReuse.cs`（189 → 約 200） | 検査つきの時だけ、鍵に印と認めた違いの行を足す。`KeyVersion` は上げない | 変えない | 既存の鍵の test + 新規 |
| `Editor/Build/Content/BuildContentReport.cs`（481 → 約 498） | 上書きの preflight に認めた違いの欄、outcome に環境の記録と、記録できなかった理由の欄を足す（どちらも後方互換の追加）。500 行を超えるなら、DTO を別 file へ出す事を Phase B が決めてよい | 変えない | 既存 |
| `Editor/Build/Content/ContentPublishReports.cs`（69 → 約 72）、`ContentTransportPublisher.cs`（222 → 約 240） | outcome の環境の記録を manifest に写す。`StageDirectory` には既定が「記録なし」の引数で渡し、単位の publish（`ContentUnitPublisher`）は変えない（版 0）。書いた記録は、索引と閉包の記録と同じく、読み口で読み直して確かめる。上限を超えた時は AC14 の順に落とす。記録できなかった理由を警告に出す。outcome が持つ build の時の Unity の版が、publish の時と違えば、記録を渡さない | 変えない | 既存の publish の test に足す |
| `Runtime/BuildContent/Distribution/ContentTransportManifest.cs`（236 → 約 258） | 任意の欄 `environment`（版と、種類・名前・SHA-256 の組の列）。版 0 は記録なし。install と再検証は見ない | DTO | 既存の検査の test |
| `Tests/Editor/BuildStandalone/` | 検査つきの計画を公開 API だけで通す test と、実機の case。参照と comment は B-1 が直した物を使う | test 専用 | — |
| 新規 `Tests/Editor/BuildStandalone/Fixture/`（material A・B・C、texture T と `.meta`） | 2 つの checkout で同じ bytes と GUID にするための fixture。A・B は T を参照し、C は参照しない。Unity の API で作る asset は作るたびに bytes が変わるので commit する。material は今の Editor と URP で保存した物にする（古い版だと import の時に書き直される） | test 専用。root の GUID は test が定数で持つ。**使うのは実機の case だけ**で、書き換えは driver の patch だけが行う。AC15 の test は、今の `BuildStandaloneOutputRouteTests` と同じく一時の folder に自分で asset を作る（途中で止まっても利用者の file に差分を残さない） | — |
| 新規 `Tests/Editor/BuildStandalone/Patches/`（edit・script-only・delete の 3 つ）と、repo 直下の `.gitattributes`（1 行） | 実機の case の patch。`.meta` は LF で checkout されるので、patch も `text eol=lf` にしないと当たらない | test 専用 | — |
| 新規 `tools/standalone-b-shared-base.ps1`（0 → 約 130） | 実機の driver。`tools/s44b1-content-units.ps1` と同じ形で、case の列・test の名前・patch・証拠だけを持つ | Harness の scenario の基盤 | — |

**検査つきの計画の 1 回の流れ。** (1) snapshot に欠けの記録が在れば例外。(2) base の manifest を今と同じ規則で照合し、閉包と環境の記録が「あり」でなければ、理由を返して終わる。(3) 手元の環境を取る。取れなければ、理由を返して終わる。環境・Unity の版・手元に無い asset の違いを、途中で止めずに全部集める。(4) (3) で挙げた asset の集合をそのまま `Removed` と読んで分類し（`Removed` は、AC7 のとおり GUID と記録の閉包だけで手元の root に当て、手元の選択に無い root を調べる段では除く。logical key を変えた root にも、GUID が同じ記録の root を通して当たる）、隠す組が在れば理由に足す。(5) 理由が 0 件で、違いが 0 件か、違いの集合が `accepted` と一致した時だけ、認めた違いを持つ計画を入れる。host は、前回認めた集合を最初から渡してよい（同じなら 1 回で済み、変わっていれば今回の違いが返る）。

**環境の記録の中身。** 提供側も利用側も同じ規則で project の file から作る。

- `script`: `Assets/` の下の `.cs`・`.dll`・`.asmdef`・`.asmref`・`.rsp` と、shader の include（`.hlsl`・`.cginc`・`.hlslinc`・`.glslinc`）と、それぞれの `.meta`。最寄りの `.asmdef`・`.asmref` の在る folder ごとに 1 組（無ければ `Assets`）。file ごとにしないのは、manifest に約 2,700 行が増え、上限（4 MiB。SampleGame の全体で今 1.03 MB）に近づくからである。shader の include は、`GetDependencies` が返すかを確かめていない。返すなら編集と違いの両方に出るだけで、黙りはしない。
- `package`: `Packages/packages-lock.json` の package ごとの版・出所・hash。埋め込みと local の folder の package は中身の file を、local の archive（`local-tarball`）はその file を hash に含める。この 3 つでは、lock file の `file:` の path を hash の入力から外す（置き場の違いだけで別の値にしない）。`Packages/manifest.json` の組でも、`dependencies` の値が `file:` で始まる物は、値を `file:` だけに替えてから hash する。package の名前、他の依存の版、registry などの設定は比較に残す。記録に残すのは名前と hash だけで、local package の絶対 path は残さない。`Packages/manifest.json` は 1 組。
- `setting`: `ProjectSettings/` の下の file ごとに 1 組（`ProjectVersion.txt` は除く。Unity の版は manifest の `unityVersion` と比べる）。`GraphicsSettings.asset`・`QualitySettings.asset` が指す `Assets/` の asset は、指された asset ごとに、その閉包の file と `.meta` で 1 組。閉包は大半が `Packages/` の path なので、読むのは `Assets/` の下だけにする（残りは `package` の組が持つ）。`Assets/` の下が読めない時は、飛ばさず「取れない」にする。この 2 つの設定の file が text（`%YAML`）でない時も、先を辿れないので「取れない」にする。`EditorBuildSettings.asset` などほかの file の先は、Scene の全体を設定に数えてしまうので辿らない。
- text の file（NUL を含まない）は改行を LF に揃えてから hash する。content の source（`sourceFiles`）の比べ方は今の bytes のままで、変えない。
- Unity が import しない名前（`.` で始まるか `~` で終わる folder と file）は、`Assets/` でも package でも数えない。`.git` などで、同じ commit でも毎回違いになるのを避ける。
- 記録を作るのは、上書きでない・単位に分けない Full の build だけである。Incremental の build は記録も hash もしないので、OSM の Play の入口が毎回通る build の所要は変わらない。

比較を「build の結果を変える変更だけ」に狭めない。importer・postprocessor・build の callback を含む script のうち、どれが効くかを OSM は言えず、同じだと示せない物を「同じ」と答えるのは黙る道を 1 本足す事になる。狭めるのは、自分の project を知っている host の方針にする。

## 4. 実装計画

- 変更対象: §3 の表。
- 順序: 段 1: (1) 環境の記録の作成・比較と publish（AC5 の比較、AC13、AC14）。(2) 検査つきの計画、印の在る鍵（AC3〜AC6、AC9、AC11、AC12）。(3) 公開 API だけの経路の test と fixture（AC15）。段 2: (4) 認め、`Removed`、鍵、記録（AC7〜AC10）。(5) 実機の driver（AC16。両方の段をまとめて 1 巡）。各項は前の項の test が通ってから進む。
- Phase B から Phase A へ差し戻す条件: §3 に無い公開の型・参照・寿命が要る。検査なしの `Plan` の答えを変えないと AC が満たせない。変更の無い checkout で環境の違いが出る（Content Directory の build が `ProjectSettings` を書き換える場合を含む）。製品の asmdef の参照を足す必要が出た。
- 対象外を維持する方法: `Runtime/BuildContent` の登録・session・単位の供給の file、`Editor/Play`、`Editor/Build/Materialization`、`SampleGame/` の製品の code を変えない（差分の file の一覧で確かめる）。

## 5. テストとレビュー計画

- 単体テスト（EditMode、偽の手元・偽 adapter・一時 folder。class は全て新規）:

| 受け入れ条件 | test |
|---|---|
| AC3〜AC6、AC9 の印、AC11、AC12（段 1） | `ContentOverlayCheckedPlanTests`（`OneStarMaker.Tests.Editor`）: `NoClosureRecord_Blocks` と `NoEnvironmentRecord_Blocks`（どちらも「無い・版 2・壊れている」の TestCase で、理由が 1 件である事まで見る）、`LocalEnvironmentUnavailable_Blocks`、`ScriptChanged_IsListedAndStops`、`PackageVersionChanged_IsListedAndStops`、`SettingChanged_IsListedAndStops`、`UnityVersionChanged_IsListedAndStops`、`DeletedDependency_IsListedAndStops`（編集なし・A の編集ありの TestCase）、`RenamedRootWithMissingDependency_IsListedAndStops`（logical key・表現の TestCase）、`ReplacedAsset_IsNotResolved`（実 AssetDatabase。同じ path に別の asset を置く）、`RootOnlyInBaseWithMissingAssets_IsNotReported`、`UncheckedOverlay_IsNotReusedByCheckedPlan`（検査なしの計画には返る事も見る）、`UncheckedPlan_KeyIsUnchanged`（`ComputeKey` に Unity の版を固定値で渡し、変更前の鍵の値を定数で持つ）、`BaseHidingLocalSelection_Blocks`、`DifferentDeclarationNameAlone_DoesNotStop`、`SnapshotWithAbsences_Throws` |
| AC7〜AC10（段 2） | `ContentOverlayAcceptedDifferenceTests`（同）: `AcceptedDeletion_RebuildsOnlyRootsThatUsedIt`、`AcceptedDeletionSharedWithBaseOnlyRoot_NeedsNoAcknowledge`（A・B と共有版だけの D が T を使う。同じ配置で T を編集しただけなら D が作り直せない一覧に出る事も見る）、`AcceptedReplacement_AttributesRemovalByGuid`（T を消して同じ path に U を置き、C が U を使う。T の `Removed` は A・B だけに当たり、C は U の編集で入る。公開の `ContentOverlayPlannedRoot.Edits` は重複を除いた path だけを持ち、T と U は同じ path なので、誤った実装と区別できない。root に編集を当てる判定を internal の 1 つの関数に置き、path に変える前の、C の編集の種類と GUID を見る: U の GUID の編集が在り、T の GUID の `Removed` が無い）、`Accept_RequiresExactSet`（script・package・T の欠けが同時の世界で、3 件が全部挙がる事を先に見る。部分集合・余る集合・hash だけ古い集合を拒む）、`AcceptedSetWithNoDifference_ReturnsPlan`、`Acknowledge_KeepsAcceptedDifferencesAndEnvironment`（環境を変えて build すると失敗する事まで見る）、`AcceptedScriptAlone_NeedsNoOverlayButKeepsDifference`（認める前に止まる事も見る）、`AcceptedScriptWithAssetEdit_PlansAsIfEqualAndIsRecorded`、`AcceptedThenChangedAgain_DoesNotReusePrevious`（同じ認めの計画は前回を受け取る事を先に見る） |
| AC5 の比較、AC13、AC14（段 1） | `BuildEnvironmentRecordTests`（同）: `Groups_FollowNearestAsmdef`、`EveryCollectedKind_ChangesItsGroup`（拡張子と `.meta` ごとの TestCase）、`PipelineAssetInAssets_IsASetting`、`LineEndingOnly_IsEqual`、`AddedAndRemovedGroups_AreDifferences`、`LocalPackageContent_IsCompared`（folder と archive。中身が同じで `manifest.json` と lock file の `file:` の path だけが違う時は等しく、package の名前が違う時は違いになる事も見る）、`IgnoredNames_AreNotCounted`、`CompilingOrFailed_IsUnavailable`（途中・失敗の TestCase）、`UnreadableFile_IsUnavailable`（`FileShare.None` で開いたまま取る）、`PackagePathsInPipelineClosure_AreSkipped`、`BinarySettings_IsUnavailable`、`UnityEnvironment_FollowsPipelineAssetsOfThisProject`（実 Editor で読むだけ。test が自分で引いた閉包を渡した結果と、設定の組が一致する。閉包が 2 file 以上の asset が在る事も見る）、`FullBuild_EnvironmentChangedDuringBuild_PublishesWithoutRecord`、`FullBuild_EnvironmentUnreadable_StillSucceeds`、`FullBuild_WhileScriptsAreNotCompiled_HasNoRecord`、`OversizedManifest_DropsEnvironmentBeforeClosure`、`Publish_ByAnotherUnityVersion_DropsRecord`、`CheckedOverlayBuild_EnvironmentDiffersFromPlan_Fails`（計画の後ずっと別の値・build の間だけ変わる・build の前だけ別の値・build の前だけ取れない、の TestCase。code まで見る。前が違う 3 つは、Unity の adapter が呼ばれない事も見る）、`CheckedOverlayBuild_EnvironmentUnavailableAfterBuild_Fails`（同）、`Manifest_WithRecord_Installs`、`Manifest_WithoutRecord_ReadsAsMissing` |
| AC15 | `BuildStandaloneSharedBaseTests`（`OneStarMaker.Tests.BuildStandalone.Editor`、実 AssetDatabase と実 build）: `SharedBase_BuildPublishAcquirePlanOverlayAndReuse`、`MetaOnlyEdit_BuildsOverlay`（段 1）、`DeletedTexture_IsListedThenRebuilt`（段 2） |

- 差し戻し中の起点 `-Filter`: `ContentOverlayCheckedPlanTests|ContentOverlayAcceptedDifferenceTests|BuildEnvironmentRecordTests|BuildStandaloneSharedBaseTests`
- 判定必須テスト: 次の 1 本の限定 run、下の patch の run、AC16 の実機。class ごとの件数を XML で確かめ、0 件の class が在れば判定に使わない。終了 stall で止めた run の扱いは D-5。
  - 限定 run: `ContentOverlayCheckedPlanTests|ContentOverlayAcceptedDifferenceTests|BuildEnvironmentRecordTests|BuildStandalonePathTests|BuildOutputRootTests|ContentOverlayPlannerTests|ContentUnitOverlayPlannerTests|ContentOverlayBuildAndReuseTests|BuildContentFullModeTests|BuildContentReportTests|BuildContentUnitsTests|ContentUnitReleaseTests|SourceClosurePublishTests|ContentPublishConditionTests|ContentPurposeIndexPublishTests|PlayEntryOverlayTests|BuildStandaloneSharedBaseTests|BuildStandaloneOutputRouteTests|PublishedOriginAcquireIntegrationTests|OverlayFromLocalEditsIntegrationTests`
- offline .NET の証拠の出所: なし（offline の project を足さない）。
- 15 分以上の実行:
  - 限定 run: 実装 1 回・判定 1 回、各上限 30 分（B-1 の判定の 13 class・219 件は約 8 分だった）。
  - 実機（AC16）: 動作確認 1 巡。上限 90 分。同じ形の scenario（test 5 回）は、import 済みの checkout で 6〜15 分、初回の import を含む 1 回で 132 分だった（2026-12 の s44b2 の記録）。ここでは import 済みの検証用の checkout 2 つの HEAD を切り替えて使い、初回の import を避ける。60 分以上なので owner の承認が要り、2027-01-01 に得た（主担当の会話で「b-2の時間も良いです」。対象は 5 case の 1 巡、上限 90 分）。集合・条件・上限を変える時は取り直す。
  - 合計の上限: 150 分。patch の run は 1 本 5 分以内で、ここに含めない。
- 誤った実装の patch（patch の file は判定 C の担当が言明から書く。段 1 は P1・P2・P7・P9・P11〜P14、段 2 は P3〜P6・P8・P10）:

| # | 言明 | 受け入れ条件 | 赤になる test |
|---|---|---|---|
| P1 | 環境の比較が常に「違い 0」を返す | AC5 | `ContentOverlayCheckedPlanTests.ScriptChanged_IsListedAndStops` |
| P2 | 手元に無い asset を違いに入れない | AC6 | `ContentOverlayCheckedPlanTests.DeletedDependency_IsListedAndStops` |
| P3 | 認めた欠けを `Removed` にせず `unresolved` のまま分類する | AC7 | `ContentOverlayAcceptedDifferenceTests.AcceptedDeletion_RebuildsOnlyRootsThatUsedIt` |
| P4 | `accepted` が空でなければ、中身を比べずに認める | AC8 | `ContentOverlayAcceptedDifferenceTests.Accept_RequiresExactSet` |
| P5 | 認めた違いを鍵に足さない | AC9 | `ContentOverlayAcceptedDifferenceTests.AcceptedThenChangedAgain_DoesNotReusePrevious` |
| P6 | 認めた欠けを、共有版にだけ在る root にも当てる | AC7 | `ContentOverlayAcceptedDifferenceTests.AcceptedDeletionSharedWithBaseOnlyRoot_NeedsNoAcknowledge` |
| P7 | 閉包の記録が無い base を、検査なしの計画と同じに続ける | AC4 | `ContentOverlayCheckedPlanTests.NoClosureRecord_Blocks` |
| P8 | `Acknowledge` が、認めた違いと環境の値を引き継がない | AC10 | `ContentOverlayAcceptedDifferenceTests.Acknowledge_KeepsAcceptedDifferencesAndEnvironment` |
| P9 | 上書きの build の後に環境を比べない | AC13 | `BuildEnvironmentRecordTests.CheckedOverlayBuild_EnvironmentDiffersFromPlan_Fails` |
| P10 | 環境の違いを認めた計画が上書き 0 件の時、認めた違いを空で返す | AC10 | `ContentOverlayAcceptedDifferenceTests.AcceptedScriptAlone_NeedsNoOverlayButKeepsDifference` |
| P11 | 手元の環境が取れない時に、理由を返さず違い 0 として続ける | AC4 | `ContentOverlayCheckedPlanTests.LocalEnvironmentUnavailable_Blocks` |
| P12 | 手元に無い asset の照合で、logical key と表現の一致も求める | AC6 | `ContentOverlayCheckedPlanTests.RenamedRootWithMissingDependency_IsListedAndStops` |
| P13 | 環境を取る時に、compile の途中と失敗を見ない | AC4、AC13 | `BuildEnvironmentRecordTests.CompilingOrFailed_IsUnavailable` |
| P14 | 上書きの build の前の環境を、計画の値と比べない | AC13 | `BuildEnvironmentRecordTests.CheckedOverlayBuild_EnvironmentDiffersFromPlan_Fails` |

- 全回帰ゲート: **流さない。** 既存の経路に入る変更は、Full の build の報告の欄、publish の manifest の任意の欄、検出・分類・鍵の既定の指定で、上の判定必須テストがそれぞれを直接通る。
- 操作・実行時・目視条件の検証経路（AC16）: Windows の実行担当が、上の driver で流す。checkout は X（提供）と Y（利用）。各 case は `Invoke-ScenarioTests` で名前を選んだ `[Explicit]` の test（`BuildStandaloneSharedBaseCases`）を 1 つ走らせ、test が結果の JSON を証拠の置き場に書く。認める前の結果は、認めた後へ進む前に別の JSON に書き終える（段 2 の失敗で段 1 の証拠を失わない。test が落ちた case の認める前の JSON を段 1 に使うのは、落ちた行が認めた後である事を XML で確かめた時だけで、止めた run には使わない）。case は Editor の設定を変えない。合否は判定 C の担当が、JSON と下の期待に加えて、case ごとに step の `status=passed`・`exitCode=0`・total 1・failed 0（test が落ちても driver は 0 で終わるので、step を見る）と、**各 case の `restore-before.status.txt`・`restore-before.work.diff`・`restore-before.index.diff`** を突き合わせる。status と差分がその case の patch の file と内容だけで、index の差分が空でなければ不合格にする（patch の無い provide・no-edit では 3 つとも空）。Harness は case の終わりに checkout を戻してから `GitStatusSame` を出すので、その値と `after.*` は保全の証拠にならない。3 つの file は Harness が既に保存しているので、実機の追加は無い。

| case | checkout | 操作 | 期待（fixture の参照の形から導く。実装の出力を期待にしない） |
|---|---|---|---|
| provide | X | A・B・C を root に Full build → publish → head | 成功。manifest の閉包の記録と環境の記録が版 1。環境の記録に 3 つの種類が在り、`GraphicsSettings.asset`・`QualitySettings.asset` が GUID で指す `Assets/` の asset が、設定に全部在る |
| no-edit | Y | 取得 → 検査つきの計画 | 理由 0、違い 0、上書き不要、build 0 |
| edit | Y | T の `.meta` の import の設定を 1 つ変える patch → 計画 → build → もう一度計画 | 編集は T の path で 1 件。上書きの root は A・B だけ。1 回目は build 1、2 回目は build 0 |
| script-only | Y | Framework の Runtime の script 1 file に comment を 1 行足す patch だけ → 計画 → 挙がった集合を渡して計画 | 1 回目は違いが script の組 1 件で、計画なし（段 1）。認めると「上書き不要」で上書き 0 件・build 0、計画に認めた違い 1 件が残る（段 2） |
| delete | Y | T とその `.meta` を消す patch → 計画 → 挙がった集合を渡して計画 → build | 1 回目は違いが T の 1 件で、計画なし（段 1）。認めると上書きの root は A・B だけ、build 1、preflight に認めた違い 1 件（段 2） |

- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: 2 つの checkout の scenario、case ごとの patch、`[Explicit]` の test の選択は、既存の driver（`tools/s43b4-lan-outage.ps1`、`tools/s44b1-content-units.ps1`）が使っている経路である。case の Unity が終了 stall になった時は、実行担当が停止規則の確かめ方で止め、D-5 の note をその case の証拠に置く（基盤の記録だけでは、止めた終了と自然終了を区別できない）。未確認は 1 件: Content Directory の build の前後で `ProjectSettings` が変わらない事。初回の確認は Phase B の AC15 の test（担当は実装者。前後の環境が違えば記録が書かれず test が落ちる）。落ちた時は §4 の差し戻しの条件に当たる。
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし（AC16 はやり直せる）
- 判定 C の照合 script の方式: なし（各 case の JSON と `restore-before.*` を、判定の担当が上の表と直接突き合わせる）
- 機械検査: `contract-audit`、`docs-audit`、path の予算。判定の担当が読んで確かめる物: `UnityBuildEnvironment` が `EditorApplication.isCompiling` と `EditorUtility.scriptCompilationFailed` を渡している事（test では、この 2 行の書き漏れを見つけられない）。AC15 の namespace は、test の 2 file の `using` と完全修飾名を判定の担当が読む（U-B の集合だけを渡したコンパイルは、上位計画 §5 のとおり C の開始前に行う）。
- A0/A1 主担当・モデル・ベンダー: 初稿・revision 2 は Claude（Anthropic）のクラウドの session。revision 3 以降は Claude（Anthropic）の Windows の session
- 独立レビュー・証拠の監査の担当: 実装の時に、本書の A1・A2 に関わっていない担当を充てる

### 5.1 A2 の独立レビューと A3 の採否

- A2（2027-01-01。担当は全て Claude（Anthropic）の、A1 と別の subagent）。互いの回答は見せていない。入力は固定 base `263f5ee1d32cb8edf2c1be205558f2baf43101c6` の clean な detached checkout と、revision 3 の HANDOFF copy（sha256 `e9e66c63daf839a8a4df2f07d2a2d0fd7b0e9f3416b2be62836938fa73abf2c6`）。
  - アーキテクチャゲートと不変条件の反証: 凍結を止める指摘 4 件、ほか 15 件前後。
  - 目的レビュー: 渡したのは目的と利用者の 2 欄だけ（sha256 `4d00624255598a0a5cc971ca4da0c0086cb2b9a91d37b8a76b26696e9bf597b5`）。file は読ませていない。
  - A0 だけからの代替構成: 目的レビューの回答を記録した後に、同じ担当が出した。
- A3 の統合担当: Claude（Anthropic）。A1 revision 3 と同じ session。引用された code と設定 file は、採用の前に読み直して確かめた。

出力先についての指摘と採否は [B-1 の記録の §5.1](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/4a42f9202f5f22a462b94f5094c2b5c4d9eee4a5/docs/handoff/BUILDSYSTEM_STANDALONE_B1.md#51-a2-の独立レビューと-a3-の採否) に在る。下の表の受け入れ条件の番号は本書の物である。

| 指摘 | 採否 | 理由と反映先 |
|---|---|---|
| 手元に無い asset の範囲が 3 か所で違い、共有版が足した root が「作り直せない root」に化ける | 採用 | 「対応する記録の asset」の 1 つの集合に固定した。AC6・AC7 |
| render pipeline の設定が `Assets/` に在り、違いにも編集にも出ない | 採用 | §3 の `setting`。build の結果が実際に変わるかは未確認だが、上位計画の「設定の不一致」に当たる |
| compile の途中・失敗の Full build が、disk の script で作ったと名乗る | 採用 | AC13 |
| 環境の記録が落ちた事が提供側に知らされない、取る時の例外が build を落とす、上限で閉包の記録を巻き込む | 採用 | AC13・AC14 |
| `Acknowledge` の複写で新しい欄が消える実装、build 後の比較を外す実装、拡張子の漏れが緑になる | 採用 | 新しい test と P8・P9 |
| 計画の後に条件を変えて、前回の上書きを受け取る | 前提として明記 | 今の計画も、閉包の file について同じ前提を持つ。受け取りの口だけを厳しくしない（「保証しない事」） |
| script を file ごとに記録する | 不採用 | manifest の大きさ。理由を §3 に書いた |
| Unity の版の二重の記録、違いの型の公開の constructor、印の戻し方、path の基準 | 採用 | §3、B-1 の AC1 |
| 代替構成: 条件の記録を別の file で publish する | 不採用 | 取得と検証が file を 1 つ増やして扱う事になる。manifest の任意の欄は、索引と閉包の記録で 2 回使った形で、base の digest がそのまま守る |
| 代替構成: Unity の版が違えば必ず止める | 不採用 | OSM は Unity の版の互換を制限しない（S4-3b-3 の決定）。違いに挙げて既定で止める |
| 代替構成: 環境の記録の無い共有版も認めて続ける | 不採用 | 何が違うかを挙げられない。公開し直せば直る |
| 代替構成: shader の include と import の処理が漏れると黙る | 一部採用 | shader の include を記録に足した。import の時に読む任意の file は「保証しない事」に残す |
| 代替構成: 無編集の checkout で差 0 を先に測る | 実施済みと AC16 | 使用済みの 4 つの checkout で 0 件（§1 現況）。2 つの checkout での確認は AC16 の no-edit |
| 代替構成: 入力を 1 種ずつ変え、全体 build の中身と比べる | 不採用 | 1 種ごとに全体 build が要り、B の問いより広い。種類ごとの検出は AC5 の test が持ち、全体との一致は E が見る |
| 目的レビュー: 違いを示して止め、続けるかは開発者が選ぶ。自動で直さない | 一致 | D-4 の推奨と同じ |
| 目的レビュー: 変更の量に応じた待ち時間、導入の軽さ、どちらの版が動いているかの確認 | 後続 | E（性能・導入）、C2・D（取得元の表示）。上位計画 §2・§4 が既に持つ |

**外部の計画レビュー 1 巡目（2027-01-01、revision 4 を読んだ）と、方針の提案。** 引用された code は読み直して確かめた。

| 指摘 | 採否 | 理由と反映先 |
|---|---|---|
| 手元の root と共有版にだけ在る root が同じ asset を使う時、認めた後も `Acknowledge` が要る | 採用 | `Classify` の後半は全ての編集を記録の root に当てるので、そのとおりになる。AC7、§3、P6 |
| ファイルの保全を、Harness が戻した後の状態で判定してしまう | 採用 | `Restore-ScenarioCheckout` の後に `GitStatusSame` を計算する事を確かめた。AC16 と §5 の突き合わせ |
| 環境の違いを認めても、影響を受ける root が作り直されるとは限らない | 採用 | 「影響を受ける root が手元の条件で作られる」が誤りだった。§1・S3・AC10・D-4 を、2 種類の同意に分けて書き直した。script だけの変更を test と実機の case に入れた。P10 |
| 出力先の保護を先に独立して判定する | 採用 | B-1 |
| 止まる経路を先に成立させ、最後に続行を加える | 一部採用 | 実装と判定を 2 段に分けた。別のスライスにはしない（§2 の分割の判断） |
| 実機の通しの確認は最後にまとめる | 採用 | AC16 は両方の段をまとめて 1 巡 |

**外部の計画レビュー 2 巡目（2027-01-01、revision 5 を読んだ）と、別の担当からの指摘 1 件（revision 4 を読んだ）。**

| 指摘 | 採否 | 理由と反映先 |
|---|---|---|
| 2 巡目（非阻害）: root の選択だけが変わった時は、asset の編集が無くても上書きが要る | 採用 | `LocalRoots` は logical key まで一致する記録だけを対応させるので、そのとおりになる。S3・AC10 を「環境の違いを除いた通常の分類で」に直した |
| 2 巡目（非阻害）: 段 1 だけで終える時の証拠の扱い | 採用 | 判定定義。認める前の結果を先に書き終える形も足した |
| 別の担当: 取得していない asset を認めると、共有版の正しい版を隠す | 採用 | 「保証しない事」、§1、D-4。API の文書と違いの文にも書く |
| 別の担当: 部分 checkout の宣言は、D が Play につなぐ前に行う | 一部採用 | 決める期限を D の凍結前に早めた。必ず作るかは保証の範囲の選択なので、D の凍結で決める |
| 自分の点検: Editor の設定を変えて戻すだけで、設定の file の違いが挙がりうる | 記録 | §1 現況。同じだと示せない物を「同じ」と答えない方針は変えない。D-4 を持つ理由の 1 つになる |

**revision 7（2027-01-02。B-1 のマージの後の読み直し）。** 目的・利用者の文言、不変条件の主張、D-4 は変えていない。変えたのは次の 5 つである。

| 変更 | 理由 |
|---|---|
| 手元の環境が取れない時を、続けられない理由にした（AC4・AC13、I2 (i)、P11） | revision 6 は共有版の側しか決めていなかった。compile の途中に作った上書きが、後で同じ鍵で返る順序が在る |
| 環境を Editor から集める部分を、別の file に分けた | 比較の規則は Unity なしで試せ、Editor の状態を読む部分と変更の理由が違う。coordinator と計画器が同じ口を使う |
| 終了 stall で止めた run の扱いを D-5 に書いた | owner の決定 |
| 2 種類の `NotInBase` の扱いと、B-1 から残った入力の扱いを書いた | 上位計画が凍結の前に決めるとした物が、本書に無かった |
| `GetDependencies` が消えた依存を返さない事を、未確認から実測の在る事実に直した | 既存の実測が在った |

**revision 7 の独立レビュー（A2、2027-01-02）と A3 の採否（revision 8）。** 担当は 2 本とも Claude（Anthropic）の、A1 と別の subagent で、互いの回答は見せていない。A1 と同じ系列なので、共通の見落としは残りうる。入力は固定 base `8cb7abd15502f0099a0948ecef20af245e288296` の clean な detached checkout と、revision 7 の HANDOFF copy（sha256 `0d301a91b82ae5e29e6154ad001c32d157476cf9f4f673406bdcd59b406cc882`）。目的と利用者の 2 欄は変わっていないので、目的レビューはやり直していない。D-5 の owner の決定は copy を渡した後で、レビューは決定前の文を読んだ。採用した指摘の引用は、code で読み直した。Unity は動かしていない。

| 指摘（A = アーキテクチャ、I = 不変条件の反証） | 採否 | 理由と反映先 |
|---|---|---|
| A・I（凍結を止める）: logical key か表現を変えた root では、手元に無い asset が挙がらず、欠けた上書きが作られる | 採用 | `LocalRoots` は 4 つが全部一致した時だけ対応させるので、そのとおりになる。照合の範囲を GUID が同じ記録の root へ広げた。AC6、P12 |
| A・I（凍結を止める）: 既存の上限の test と AC14 が衝突する | 採用 | 環境を取るのを公開の constructor だけにした。既存の test は書き換えない。AC3、§3 |
| I（凍結を止める）・A: compile の途中・失敗、読めない file、閉包の配線を外しても全ての証拠がそろう | 採用 | 判断を純粋な側へ移し、test を足した。残る 2 行は判定 C が読む。§3、§5、P13 |
| I（凍結を止める）・A: D-5 の条件の書き落とし。case の test が落ちても成功と読める。全 case を止めた時の I4 の範囲 | 採用 | D-5、§5 の突き合わせ |
| A: pipeline の asset の閉包は大半が `Packages/` の path で、全部読むと必ず「取れない」になる | 採用 | §3 の `setting` |
| A: 違い 0 件で `accepted` が余ると、理由も違いも計画も無い | 採用 | AC8、§3 の流れ (5) |
| A: 上書きの build の失敗の code が決まっていない | 採用 | 公開の enum に 1 つ足す。§3、AC13 |
| A: 実機の patch の置き場と `.gitattributes` が無い | 採用 | §3。レビューの担当が scratch の repo で、CRLF の patch が当たらない事と、LFS の file を消す patch が当たる事を確かめた |
| A・I: local package の範囲（`.git`、archive、絶対 path） | 採用 | §3 の `package`。この repo には該当が無い |
| I: build の直前の値と比べる実装、環境の違いで欠けの収集を飛ばす実装、未対応・壊れた記録、対照の無い test、編集ありの欠け | 採用 | §5 の test の中身。AC5・AC13 |
| I: `AliasedBaseProblems` をそのまま使うと P7 が赤にならない | 採用 | §3 で判定を 2 つに分けた |
| I: 同じ path に別の GUID の asset が在ると、欠けと読まれない | 採用 | Unity の答えは未確認なので、実 AssetDatabase の test で見る。§3、AC6 |
| I: Unity の版が publish の時の値である | 採用 | AC13 |
| I: 実物の記録の中身を、どの証拠も見ない | 採用 | §5 の provide の期待と、実 Editor で読むだけの test |
| I: AC15 の test が commit した fixture を書き換えうる | 採用 | §3 の fixture の行 |
| A: text でない設定の file、Build Profile、順番待ちの外で環境を取る事。I: sprite atlas | 採用 | §3、「保証しない事」 |
| I: `isUpdating` も「忙しい」と読む | 不採用 | 読むのは disk の file で、Refresh の前の変更は既に利用者の前提に在る。止める理由を増やすだけになる |
| A・I: 認めた asset が、作り直せない root の `MissingFiles` に出なくなる | 不採用 | 分類は変わらず、同じ asset が違いの一覧に在る |
| A: 開いている Scene の供給を `PlanChecked` に足す | 後続 | D が要る時に、後方互換で足せる |

**外部の計画レビュー 3 巡目（2027-01-02、revision 8 を読んだ）と A3 の採否（revision 9）。** 引用された code は読み直して確かめた。

| 指摘 | 採否 | 理由と反映先 |
|---|---|---|
| P1: 計画と違う環境で build を始め、build の間に計画の値へ戻ると、後の照合だけでは成功する。前が取れない時も同じ | 採用 | 前の値は既に取っているので、Unity を呼ぶ前に計画と比べる。AC13、P14 |
| P1: 自然終了した case と止めた case が混ざると、止めた case の終了の時の書き込みまで確認済みと読める | 採用 | I4 の範囲を case ごとに決め、止めた case の終了の時の保全は GO の条件に含めないと明記した。止める前に見る出力と、後で Harness が採る物も分けた。D-5、AC16 |
| P2: 同じ path に別の asset を置くと、消した asset の `Removed` が、それを使っていない root に当たる | 採用 | `HitsLocal` は path でも当てるので、そのとおりになる。GUID と記録の閉包だけで当てる。AC7、§3 |
| P2: lock file から path を外しても、`manifest.json` の `file:` の path で違いになる | 採用 | `manifest.json` にも同じ規則を当てる。§3 の `package` |
| 4 巡目（revision 9 を読んだ。凍結を止めない）: AC7 の置き換えの test が path だけを見ると、誤った帰属を見つけられない | 採用 | §5 の test が見る値を、編集の種類と GUID に決めた |

## 6. Phase B 実装結果

- 実装: §3 の責務マップのとおり、段 1・段 2 を 1 本の commit にした。公開に足したのは `ContentOverlayPlanner.PlanChecked`、`ContentOverlayCheckedPlan`・`ContentOverlayDifference`・`ContentOverlayDifferenceKind`、`ContentOverlayPlan.AcceptedDifferences`、enum の末尾の `ContentOverlayEditKind.Removed` と `BuildContentIssueCode.EnvironmentChangedDuringBuild`、manifest の任意の欄 `environment` とその DTO である。asmdef の参照は足していない。「変えない所」の file は差分に無い。18 章に「検査つきの計画（現況）」を足し、「まだ検査しない」の文を直した。
- HANDOFF との差（どれも受け入れ条件と公開の形を変えない）:
  - `BuildContentReport.cs` が 500 行を超えるので、DTO を `BuildContentReportFile.cs` へ移した（§3 が Phase B に任せた選択）。
  - lock file を読むために、既存の JSON の読み口へ internal の入口を 1 つ足した（`ContentManifestValidation.ReadJsonObject`）。JSON の library を足さない。
  - 検査つきの計画が持つ違いの収集は、internal の `ContentOverlayCheck` として `ContentOverlayCheckedPlan.cs` に置いた。
  - AC15 の test と実機の case が同じ host の操作を使うので、`BuildStandaloneSharedBaseHost.cs` に分けた。**namespace を読んで確かめる対象は、この file を含む 3 つになる。**
  - 既存の test の土台 `OverlayPlanWorld` に、同じ path へ別の GUID の asset を置く操作を足した。既存の test は書き換えていない。
  - `UncheckedPlan_KeyIsUnchanged` の定数は、変更前の鍵の入力の並びから、製品の code を通さずに計算した値である。変更前の code を走らせて取った値ではない。
- 観測（6000.6.9f1）:
  - `.meta` を置かずに同じ path へ asset を作り直すと、Unity は消えた asset の GUID を使い続ける。別の asset と数えられるのは、別の GUID の `.meta` と一緒に置いた時である（`ReplacedAsset_IsNotResolved`）。
  - Content Directory の build の前後で、環境の記録は同じだった（`BuildStandaloneSharedBaseTests` の 3 件とも版 1 を publish した）。§5 の未確認 1 件はこれで閉じ、§4 の差し戻しの条件には当たっていない。
- 実行した検査（描画なしの EditMode）。限定 run は、未公開の commit `8f3388f3ff9fdff6a4cdc94f8ffd92a35ef4d531` で取った。`91fad9a47917934e11d3f26e848c8d9a9ae87d91` との差は、実機の case の test（`BuildStandaloneSharedBaseCases.cs`。`[Explicit]` で、限定 run の filter に当たらない）の 2 行だけである。
  - §5 の限定 run 1 回: 475 件、Passed 475、step は passed・exit 0。20 class の全てが 1 件以上。Unity は自然終了。約 11 分。起点 filter の 4 class はこの中に含む（`BuildEnvironmentRecordTests` 51、`ContentOverlayCheckedPlanTests` 24、`ContentOverlayAcceptedDifferenceTests` 9、`BuildStandaloneSharedBaseTests` 3）。
  - `contract-audit` は違反 0。`docs-audit` はエラー 0（既存の警告 8 件）。
  - 途中の run で、`OversizedManifest_DropsEnvironmentBeforeClosure` が 1 回だけ落ちた。出力の移動の再試行のログを test が余計なログと数えていたためで、test の側を直した。製品は変えていない。
- 未実行: 誤った実装の patch（P1〜P14）、独立レビュー、発見 C・判定 C、全回帰（§5 のとおり流さない）。
- implementation head commit: §0 の欄を正とする
- Phase B 担当・モデル・ベンダー: Claude（Anthropic）の Windows の session。本書の A1・A2 とは別の session

### 外部実装レビューの指摘と処置

読まれた head は `9e49f3f0c009120d01bdc6e6b050b0f33552db5d`。2 件とも code で確かめて採用し、implementation head で直した。受け入れ条件と公開の形は変えていない。

| 指摘 | 処置 |
|---|---|
| P1（AC4・AC13）: lock file に解決版の無い package が在っても、空の値で記録できる。名前が空白だと、publish の読み直しで例外になる | 名前・`source`・`version` の無い package は、環境が「取れない」とする。registry・built-in・local の外の package（git の URL など）は、解決した中身を表す `hash` も要る。検査つきの計画は理由を返して止まり、Full は警告つきで記録なしの publish になる。`MalformedPackage_IsUnavailableAndPublishesWithoutRecord`、`MalformedPackage_BlocksCheckedPlan` |
| P2（AC14・I3）: 記録が無くても空の `environment` の欄の分だけ manifest が大きくなり、上限ちょうどの時に閉包の記録を落とす | 記録が無い時は欄ごと省く。その時の manifest は、欄を足す前の形と同じ大きさになる。`ManifestAtLimitWithoutEnvironment_KeepsClosure` |

- 修正の後の検査: publish と環境の記録に関わる 8 class を implementation head の内容で 1 回（描画なしの EditMode、約 5 分）。200 件、Passed 200、step は passed・exit 0。`BuildEnvironmentRecordTests` は 59（修正で 8 件増）。Unity は自然終了。`contract-audit` は違反 0、`docs-audit` はエラー 0。
- 2 巡目（head `23512d237ad70bdf6cecf9cbe442425fbcda6e3e`）は、2 件とも対応済みで、阻害の指摘は無い。保守の提案 1 件（記録が無い時は、旧い形の書き出し用の型を使う）は採らない。manifest の欄を 2 か所に書く事になり、足し忘れた欄が黙って消えるためである。今の形は、整形が変われば例外と test の失敗で分かる。
- 2 巡目の head は `contract-audit` の検査 11 に違反していた（package の source を VCS の名前で見分けていた）。registry・built-in・local の外は `hash` を必須とする規則へ直した。この 2 行は 2 巡目のレビューの後の変更である。上の検査の数は、直した後に取り直した値である。
- 限定 run の全部と AC16 の実機は、修正の後に取り直していない。判定 C が implementation head で取る。

### 動作確認

- 対象 head: `91fad9a47917934e11d3f26e848c8d9a9ae87d91`（外部実装レビューの修正の前）
- 条件ごとの実行担当・環境・実行したコマンド: AC16 の 5 case を、実装の担当が Windows の 1 台の PC（6000.6.9f1、import 済みの検証用の checkout 2 つ）で 1 巡した。`pwsh tools/standalone-b-shared-base.ps1 -RunId b2-check-2 -Commit <implementation head> -XCheckout <X> -YCheckout <Y>`。約 11 分。driver は exit 0
- 生の観測（出力、事前・事後の観測。合否は書かない）と保存先・状態: 各 case の step は status `passed`・exit 0・total 1。保存先は driver の run の root（作業 checkout の `TestResults/scenario/standalone-b/b2-check-2`、未保存）

  | case | record の値 | 戻す前の checkout（status・差分・index） |
  |---|---|---|
  | provide | 閉包の記録と環境の記録は版 1。環境の種類は package・script・setting、組は 134。描画と品質の設定が指す `Assets/` の asset 3 つが、設定の組に全部在る | 3 つとも空 |
  | no-edit | 理由 0、違い 0、計画は `NotRequired`、build 0 | 3 つとも空 |
  | edit | 違い 0。編集は T の 1 件、上書きの root は A・B。build 1。もう一度の計画は同じ identity の前回の上書きを受け取り、build は 1 のまま | `T.png.meta` だけ。差分は patch と同じ。index は空 |
  | script-only | 認める前: 違いは script の組 `Assets/OneStarMaker/Scripts/Runtime` の 1 件、計画なし。認めた後: `NotRequired`、上書きの root 0、認めた違い 1 件、build 0 | `AssemblyInfo.cs` だけ。差分は patch と同じ。index は空 |
  | delete | 認める前: 違いは T の 1 件（`MissingAsset`）、計画なし。認めた後: 上書きの root は A・B、認めた違い 1 件。build 1、preflight に認めた違い 1 件 | `T.png` と `.meta` の削除だけ。差分は patch と同じ。index は空 |

- 終了 stall: provide と edit の Unity が、XML と全ての record の完成の後に終わらなかった。自分の run の Unity と確かめて止め、`stall-note.json` を各 case の証拠に置いた。2 つとも、止めた後に `case-end` は `base=ok`、`test-run` は `terminationConfirmed`・`stepIsCurrent` が真だった。保全の観測は、止めた時点までの物である。他の 3 case は自然終了した
- 検証経路の期待と違う観測と、B への差し戻し: 対象 head では無い。1 巡目（run id `b2-check-1`、上の未公開の commit、約 24 分）では、`no-edit` と `script-only` の test が落ちた。record を書く行が、上書きの要らない計画に `GetReusableResult` を呼んで例外になっていた（test の誤り。計画その物は期待どおりの値だった）。2 行を直し、5 case の全部を取り直した。製品の code は変えていない
- `未実施` の条件と理由・担当（未実施が無ければ `なし`、検証経路に該当条件が無いスライスだけ `対象なし`）: なし

## 7. Phase C

### 発見 C

- 種別: 発見（GO の判定はしない）
- 対象: implementation base `8cb7abd15502f0099a0948ecef20af245e288296` から implementation head `7f3c8f36ac1d8590f45060a5723faebb091bf279` までの差分の全部。引き継いだ commit は `04e60a110df43cdce13c8e723d18fb36f8bab7b4`（両者の差は本書だけ）
- 使用した evidence bundle: なし（固定した commit の差分を直接読んだ）
- **現在の問いを阻害する findings: なし。** B への差し戻しは無い
- 構造適合:
  - §3 の責務マップと合う。環境の規則は Unity の API を使わない `BuildEnvironmentRecord`、Editor から集める部分は分岐の無い `UnityBuildEnvironment`、違いの収集は `ContentOverlayCheck` に在る。asmdef の変更は無く、§4 の「変えない所」の file も差分に無い。
  - マップに無い変更は、§6 が記録した物だけである。`ContentManifestValidation.ReadJsonObject` は internal の読み口の追加で、install の検査の規則は変わらない。
  - 500 行を超える file は無い。予想より大きいのは `BuildEnvironmentRecord.cs`（約 220 → 280 行）で、主に package の識別の規則の分である。責務は混ざっていない。
- 不変条件の経路を code で追った結果:
  - I2: 閉包が数えない拡張子（`.cs`・`.dll`・`.asmdef`・`.asmref`）は、全て環境の記録の `script` が持つ。閉包が外す `Packages/` の file は `package` が持つ。この 2 つの間に、どちらにも出ない種類は無い。
  - I2: 手元に無い asset は、違いの一覧と分類が同じ GUID の集合を使う。`Removed` は path では当たらず、共有版にだけ在る root にも当たらない。
  - I2: 上書きの build は、Unity の build の前と後のどちらも計画の値と比べる。環境を読めない coordinator に検査つきの計画を渡した時も失敗になる。
  - I3: 検査なしの計画は、検出・分類・鍵のどれにも検査の値を渡さない。`UncheckedPlan_KeyIsUnchanged` の定数は、base の鍵の行の並びから別に計算し、同じ値になった。
  - I3: 環境の記録の無い manifest は、単位の publish も含めて欄ごと省かれる。
- test と patch の言明: §5 に名前の在る test は全て在る。P1〜P14 は、言明の誤りを入れた時に名指しの test の assert まで届く事を読んで確かめた（実行はしていない）。P14 は、前の照合を丸ごと消すと `before` の場合も後の照合で失敗の code になり、Unity の adapter の呼び出しの数で赤になる。環境を取って比べないだけなら、成功になって赤になる。どちらの形でもよい。
- 後続へ送る findings（どれも凍結済み条件・常時契約の違反ではない）:
  - 上位計画 `BUILDSYSTEM_STANDALONE_ENTRY.md` の §0 は「実装はこれから」「次は B-2 の実装」のままで、今の状態と違う。Phase D の harvest で直す。
- 実行した検査: `contract-audit`（違反 0）、`docs-audit`（エラー 0、既存の警告 8）。Unity は使っていない
- テスト結果: なし（発見 C では Unity の test を流していない。§6 の数は実装者の run で、ここでは確かめていない）
- 判定必須のうち未実行: §5 の限定 run、P1〜P14 の patch の run、AC16 の実機。全て判定 C が取る
- 判定 C が読んで確かめる 2 点（§5 の機械検査）は、発見 C でも読んだ。`UnityBuildEnvironment` は `EditorApplication.isCompiling` と `EditorUtility.scriptCompilationFailed` をこの順で渡し、受け側の引数の順と合う。AC15 の 3 file が使う OSM の namespace は、AC15 の一覧の物だけである。判定 C の確認の代わりにはしない
- 未確認事項: `GUIDToAssetPath` が消えた描画の設定の asset の path を返し続ける間は、その asset の削除が「違い」でなく「手元の環境が取れない」になる、と code から読める。どちらでも止まり、理由に path が出るので、条件には反しない。実行では確かめていない
- 担当・モデル: Claude（Anthropic）の Windows の session。実装とは別の session で、本書の A1・A2 にも関わっていない。§6 の外部実装レビューの記録は読んだ。実装と同じ系列なので、共通の見落としはありうる

### 判定 C

- 種別: 判定（1 回目）
- 対象: implementation base `8cb7abd15502f0099a0948ecef20af245e288296`、implementation head `7f3c8f36ac1d8590f45060a5723faebb091bf279`。引き継いだ commit は `ff4e447a18079c8a626b23c71ecc70c201a9cc33`（head との差は本書だけ）。Unity 6000.6.9f1、描画なし。検証用の checkout 2 つを head の detached HEAD にし、run は 1 本ずつ流した
- **結論: 段 1 は GO、段 2 は GO、スライスは GO。** 現在の問いを阻害する指摘は無い。証拠の監査が揃うまで、スライスの完了とは読まない
- 実行の理由と費用（flow.md「判定 C が最初の実行を頼む前」）:

  | 実行 | これが無いと未確認のままになる物 | 上限 | 実費 | 実装の担当の分（§6 に記録の在る物）を含む累計 |
  |---|---|---|---|---|
  | 限定 run 1 回 | AC3〜AC15 の test の結果（head では誰も取っていない） | 30 分 | 約 13 分 | 約 24 分 |
  | 実機 5 case の 1 巡 | AC16（S4、I4） | 90 分（owner の承認） | 約 11 分 | 約 46 分 |
  | patch P1〜P14（14 本） | AC4〜AC10・AC13 の test が、誤った実装で赤になる事 | 1 本 5 分 | 1 本 41〜56 秒、計約 11 分 | 同左 |

- 限定 run（§5 の 20 class）: **483 件、Passed 483、failed 0、skip 0。** step は passed・exit 0、compile error 0。0 件の class は無い。§5 の表に名前の在る test は全て在り、全て Passed。§6 の 475 件との差の 8 件は、その後の修正で `BuildEnvironmentRecordTests` に足された分である（51 → 59）

  | class | 件数 | class | 件数 |
  |---|---|---|---|
  | `ContentOverlayCheckedPlanTests` | 24 | `BuildContentUnitsTests` | 12 |
  | `ContentOverlayAcceptedDifferenceTests` | 9 | `ContentUnitReleaseTests` | 24 |
  | `BuildEnvironmentRecordTests` | 59 | `SourceClosurePublishTests` | 8 |
  | `BuildStandalonePathTests` | 1 | `ContentPublishConditionTests` | 64 |
  | `BuildOutputRootTests` | 106 | `ContentPurposeIndexPublishTests` | 6 |
  | `ContentOverlayPlannerTests` | 70 | `PlayEntryOverlayTests` | 18 |
  | `ContentUnitOverlayPlannerTests` | 21 | `BuildStandaloneSharedBaseTests` | 3 |
  | `ContentOverlayBuildAndReuseTests` | 26 | `BuildStandaloneOutputRouteTests` | 2 |
  | `BuildContentFullModeTests` | 25 | `PublishedOriginAcquireIntegrationTests` | 1 |
  | `BuildContentReportTests` | 3 | `OverlayFromLocalEditsIntegrationTests` | 1 |

- 誤った実装の patch: 14 本とも compile error 0 で、名指しの test が期待した assert で赤になった。Unity は 14 本とも自然終了した。実行の前後で checkout は clean で、差分は各 patch の 1 file だけ

  | # | 段 | 名指しの test の結果 | 落ちた所 | 同じ class で他に赤になった test |
  |---|---|---|---|---|
  | P1 | 1 | 赤（1/1） | 違いの一覧が空 | 3（package・設定・Unity の版の変更） |
  | P2 | 1 | 赤（2/2） | 違いの一覧に T が無い | 3（`RenamedRootWithMissingDependency` 2、`ReplacedAssetAtTheSamePath`） |
  | P3 | 2 | 赤（1/1） | 上書きの root に A・B が無い | 2 |
  | P4 | 2 | 赤（1/1） | 一致しない集合で計画が返る | 0 |
  | P5 | 2 | 赤（1/1） | 前回の上書きが返る | 0 |
  | P6 | 2 | 赤（1/1） | 作り直せない root が出る | 0 |
  | P7 | 1 | 赤（3/3） | 理由が 0 件 | 0 |
  | P8 | 2 | 赤（1/1） | 認めた違いが空 | 0 |
  | P9 | 1 | 赤（4 case のうち `during` の 1） | 成功になる | 1（`…UnavailableAfterBuild_Fails`） |
  | P10 | 2 | 赤（1/1） | 認めた違いが空 | 0 |
  | P11 | 1 | 赤（1/1） | 理由が 0 件 | 0 |
  | P12 | 1 | 赤（2/2） | 違いの一覧に T が無い | 0 |
  | P13 | 1 | 赤（2/2） | 環境の値が返る | 2（`FullBuild_WhileScriptsAreNotCompiled_HasNoRecord`） |
  | P14 | 1 | 赤（4 case のうち `always`・`before`・`unavailableBefore` の 3） | `always` は Unity の adapter の呼び出しが 1、他は成功になる | 0 |

  - P9 と P14 は同じ test を名指す。4 つの TestCase のうち、P9 が外す後の照合だけが見つける物は `during`、P14 が外す前の照合だけが見つける物は残りの 3 つで、2 本で 4 つの case の全部が赤になった。P9 で通った 3 case は前の照合で、P14 で通った `during` は後の照合で失敗になる
  - P8 は 2 つを同時に落とす言明で、test は先に見る「認めた違い」で落ちた。環境の値だけを引き継がない誤りで赤になる事は、この run では示していない
- 実機（AC16。run は 1 巡、driver は exit 0）: 5 case とも、step は passed・exit 0・total 1・failed 0、`case-end` は `base=ok`、`test-run` は `stepIsCurrent`・`terminationConfirmed` が真。record と戻す前の checkout は、§5 の期待の全部と一致した

  | case | record の値 | 戻す前の checkout | 終了の形 | 保全を確かめた範囲 |
  |---|---|---|---|---|
  | provide | 閉包の記録・環境の記録は版 1。種類は 3 つ、組は 134。描画・品質の設定が指す `Assets/` の asset 3 つが、設定の組に全部在る | 3 つとも空 | 自然終了 | 終了の後まで |
  | no-edit | 理由 0、違い 0、`NotRequired`、build 0 | 3 つとも空 | 自然終了 | 終了の後まで |
  | edit | 違い 0。編集は T の 1 件、上書きの root は A・B。build 1。もう一度の計画は同じ identity を受け取り、build は 1 のまま | `T.png.meta` だけ。変わった行は patch と同じ。index は空 | **止めた** | 止めた時点まで |
  | script-only | 認める前: 違いは `Assets/OneStarMaker/Scripts/Runtime` の script の 1 件、計画なし。認めた後: `NotRequired`、上書きの root 0、build 0、認めた違い 1 件 | `AssemblyInfo.cs` だけ。同上 | 自然終了 | 終了の後まで |
  | delete | 認める前: 違いは T の `MissingAsset` の 1 件、計画なし。認めた後: 上書きの root は A・B、build 1、preflight に認めた違い 1 件 | `T.png` と `.meta` の削除だけ。同上 | **止めた** | 止めた時点まで |

- 終了 stall で止めた run（D-5。`origin/develop` の Harness README「止めた run を証拠に使う条件」を当てた）: 限定 run、実機の edit、delete の 3 つ。どれも XML の root が閉じ、実機はその case の record が全部書けた後、120 秒待っても thread 1 つで CPU 時間だけが増えていた。command line・作成時刻・親の runner を確かめ、自分の run の Unity だけを CIM で止めた。止めた後に runner は終わり、`step.json` が在る。限定 run の summary は `watchExit` 0、`stopConfirmed`・`runnerExitedAfterStop` が真。実機の 2 つは、止めた Unity の親の PID が `test-run` の `pid` と一致する。note は、それぞれの run の folder の `stall-note.json`（bundle に入れた）
- 受け入れ条件ごとの結果:
  - 段 1: AC3（既存の test は書き換えておらず、全て Passed。`UncheckedPlan_KeyIsUnchanged`）、AC4（P7・P11・P13）、AC5（P1）、AC6（P2・P12）、AC9 の印、AC11、AC12、AC13（P9・P13・P14）、AC14、AC15・AC16 の認める前まで、が成立
  - 段 2: AC7（P3・P6）、AC8（P4）、AC9 の認めた違い（P5）、AC10（P8・P10）、AC15・AC16 の認めた後、が成立
- 読んで確かめた物（§5 の機械検査）: `UnityBuildEnvironment.Capture` は `EditorApplication.isCompiling` と `EditorUtility.scriptCompilationFailed` をこの順で渡し、受け側の引数の順と合う。AC15 の 3 file が使う OSM の namespace は AC15 の一覧の中だけで、完全修飾名での使用も、target の名前の文字列の直書きも無い。その test assembly への内部公開も無い
- 機械検査（head の checkout）: `contract-audit` 違反 0（path の予算の検査 9 を含む）、`docs-audit` エラー 0（既存の警告 8 件）
- 判定に使わなかった run: なし。patch を順に流す手元の script が P1 の後に自分の誤りで止まったので、直して P2 から続けた。P1 の run は完了していて、取り直していない
- 未確認事項（どれも GO の条件に含まれない）:
  - edit と delete の、Unity の終了の時の書き込み（D-5）
  - P8 の環境の値の側だけの誤り（上の注記）
  - 発見 C の未確認事項（消えた描画の設定の asset の path が残る間の答え）は、ここでも実行していない
- 全回帰: 流していない（§5）
- 証拠の保存: 判定の evidence bundle と、所見・結論を含まない証拠の監査用の blind bundle を、別々にローカル固定した。状態は §0
- 終わった後: 検証用の checkout は 2 つとも clean で、head の detached HEAD のまま残した。製品と test の code は変えていない
- 担当・モデル: Claude（Anthropic）。実装・発見 C・独立レビューに関わっていない担当。発見 C と独立レビューの記録は読んだ

### 全回帰ゲート

- 状態: 流さない（§5）

## 8. Phase C'

- 担当方式: AI
- 状態（工程ごと）: 独立レビュー 完了、証拠の監査 完了（PASS）

### 独立レビュー

- 種別と巡: 独立レビューの 1 巡目（全体）と、自分の指摘への決定の確認 1 往復
- 対象: implementation base から implementation head までの差分の全部（発見 C と同じ head）
- 入力: 凍結した Phase A（§5.1 の過去の指摘の表を除く）、外部実装レビューより前の §6、完全な差分（`docs/handoff/` を除く）、head の source の写し、T0・T1 の結果。発見 C と外部実装レビューの所見は渡していない
- 現在の問いを阻害する findings: なし（1 件を挙げ、決定の確認で取り下げた）

  | 指摘 | 採否 | 理由 |
  |---|---|---|
  | AC5: 描画・品質の設定が指す GUID が解決しない時、環境が「取れない」にならず、その参照を飛ばす | 不採用（決定記録 版 1。指摘した担当が source を確かめて同意） | 片側だけで解決しなければ、設定の組の有無が違いに挙がる（`BuildEnvironmentRecord.Differences`）。両側で同じ GUID が解決しなければ、違いその物が無い。§3 の「`Assets/` の下が読めない時」は path が分かっている時の規則で、その時は今も「取れない」になる。未 import の asset は「保証しない事」の Refresh の前提に入る |

- 後続スライスへ移送する findings: なし（未解決の GUID の test が無い事の指摘は、上の決定で閉じた）
- 監査できなかった範囲: 実行の証拠（判定 C の前なので無い）。Unity は使っていない
- 独立性: 実装・発見 C と別の系列、新しい session、固定した packet だけを渡した。PR は読ませていない
- 担当・モデル: OpenAI（Codex CLI、`gpt-5.6-luna`）
- 発見 C との突き合わせ（進行役）: 発見 C も阻害の指摘は無い。発見 C の未確認事項（消えた描画の設定の asset が「違い」でなく「取れない」になりうる）と上の指摘は同じ場所の別の面で、どちらの場合も黙って続く経路は無い

### 証拠の監査

- 種別と巡: 証拠の監査の 1 巡目（全体）と 2 巡目（前巡の指摘の解消と、bundle の差分）
- 受け取った決定記録の版: 自分の 1 巡目の指摘への決定だけ（版 1）
- 入力: 判定 C の証拠を、所見と結論を除いて固定した blind bundle、head の source の写し、凍結した計画（§5.1 を除く）。PR・本書・レビューの所見は渡していない
- **判定: PASS**（1 巡目は FAIL）
- 1 巡目の阻害の指摘 1 件（解消）: 限定 run が implementation head で走った原記録が bundle に無い。採用。元の記録は残っていたので、run は取り直さず、checkout の切替と run の前後の HEAD・status、reflog を足して bundle を作り直した（他の payload は同じ bytes）。2 巡目で、限定 run と patch の run が implementation head の差分の無い checkout で行われた事を確かめた
- 原記録から確かめた範囲: bundle の全 file の hash と size、限定 run の filter・件数・20 class、P1〜P14 の patch と言明・落ちた assert、実機 5 case の step・record・戻す前の差分、止めた run が D-5 の条件を満たす事、§5 の読んで確かめる 2 点
- 現在の問いを阻害する findings: なし。後続スライスへ移送する findings: なし
- 監査できなかった範囲: 止めた 2 つの case の終了の時の書き込み（D-5 で GO の条件の外）。test の再実行はしていない
- 独立性: 実装・発見 C・判定 C と別の系列の新しい session。独立レビューと同じモデルの別 session で、その所見は渡していない
- 担当・モデル: OpenAI（Codex CLI、`gpt-5.6-luna`）

## 9. Phase D

- C / C' の突合（進行役）: 判定 C は GO、証拠の監査は PASS で、食い違う所見は無い。§7 の「実行の前後で checkout は clean」は、P1 だけ、手元の script が止まって patch が残り、判定の担当が戻してから P2 へ進んだ。P1 の run の対象と差分には影響しない事を、監査が原記録で確かめた
- 判定 C の担当は、進行役が起こした新しい文脈の subagent である（実装の session とは別）
- マージ判断: owner（2027-01-02、進行の指示の中で）。判定 C が GO、証拠の監査が PASS、未解決の阻害の指摘が無く、最終 head の CI が緑なら、聞かずにマージする
- 必要な Evidence の保存: 判定の evidence bundle と blind bundle をローカル固定済み（未昇格）。作り直した版を別の process で取得し、全 file の照合を確かめた。取得案内は git 管理外の既存の置き場
