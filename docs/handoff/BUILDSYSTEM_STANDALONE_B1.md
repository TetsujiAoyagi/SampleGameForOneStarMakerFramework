# BuildSystem 独立化 B-1 — 利用者が選んだ出力先で、他の物を壊さずに build する

[独立化の計画](BUILDSYSTEM_STANDALONE_ENTRY.md) §4 の工程 B を 2 つに分けた 1 つ目である。2 つ目（共有版と手元の食い違いの検査）は [B-2](BUILDSYSTEM_STANDALONE_B.md)。

## 0. メタデータ

- type: `slice`
- status: `D`（A3 凍結済み。発見 C・独立レビュー・判定 C・証拠の監査は 2027-01-02 に完了した。工程 B の計画の revision 4 から切り出した）
- branch: `claude/buildsystem-standalone-b-plan`（PR #422、base は develop）。実装も、この PR へ push する。同じ PR に在る B-2 は未凍結の計画のままで、実装を含めない。B-2 の実装は、B-1 のマージの後に別の branch と PR で行う
- implementation base commit: `263f5ee1`（計画が読んだ develop。2027-01-02 の着手の時も develop の先頭だったので、取り込みは無い）
- implementation head commit: `dac975802d2e01eed4942b67a12f763d181703cc`
- A3 凍結記録: 承認者 owner（root）、2027-01-01、対象 revision 3（`e88f25a158f6433ce7581cf3e65f82683f64a919`）。根拠: PR #422 の外部の計画レビュー 4 巡目に阻害の指摘が無く、owner が主担当の会話で「レビュー来て阻害の指摘なし b-1凍結しよ」と指示した。凍結版は対象 revision に、この記録と §2 の決定記録 1 件を足した物で、受け入れ条件は変えていない
- 実装と保証範囲の固定: 2027-01-02、owner。外部実装レビュー 3 巡目の後、B-1 の追加実装をここで区切り、implementation head の実装と §2 の例外承認 3 件を、発見 C 以降の入力にすると決めた
- risk: `high`（公開 API、file を消す経路）
- owner: root
- created: 2027-01-01
- expires: 2027-02-28 または置換 revision
- harvest to: Architecture 18（利用者が選ぶ出力先）、`unity/Assets/README.md` と Architecture 27（test assembly の参照）
- Phase A snapshot / Phase B result / evidence bundle / C' blind bundle の取得案内・状態: blind の一式（入力と判定の生の証拠）はローカル固定済み（未昇格）で、証拠の監査の担当へ引渡し済み。他は作っていない
- 引継ぎ票:
  - 次の Phase・役割: Phase D。harvest、本書の削除、マージ、後始末
  - 読む範囲: 本書の §0〜§8（§5.1 は不要）。§2 の「A3 後の例外承認」と「決定記録」は受け入れ条件と一緒に読む
  - 必要な権限: 読み取りと、ローカルの Evidence の取得
  - 停止規則: 目的・利用者の文言を変える時、§2 の不変条件を弱める時は owner に返す
  - 引き渡さないもの: なし

## 1. 目的と対象外

- 目的: 既存の Unity プロジェクトで共有ビルドに手元の変更を重ねて Play したい
- 利用者: 既存の Unity プロジェクトで作業する開発者

目的と利用者は上位計画 §1 の原文のままである。本スライスが担うのは、その開発者が自分の project で出力先を選び、そこで共有版と上書きを作れる所までである。

今の build は、OSM の規約の 2 か所にしか出力できない。公開 API だけで build から取得と上書きまでは既に繋がっているので、出力先を選べるようにすれば、それだけで単独の host が使え、単独で判定できる。選んだ場所には利用者の物が在りうる。今の build は folder を空にする段を持つので、**消してよい場所だと確かめられた時だけ書く**事が中心になる。この安全の規則は、選んだ出力先と OSM の規約の出力先とで分けない。分けると、規約の側から隣の出力先を壊す道が残る。

- 対象外: 共有版と手元の食い違いの検査（B-2）。選んだ出力先での Incremental の build と、単位に分けた build（今の規約の場所では変えない。要る時に別のスライスで足す）。登録・ロード・Play（C・D）。Windows 以外の target。publish 先と取得の cache（今の所有の規則のまま）。

### 現況（`263f5ee1` の code で確かめた事）

| 事実 | 根拠 |
|---|---|
| 出力先は Unity project の親の `artifacts/bs2b` か `TestResults/bs3-fixture` の配下に限られる | `BuildContentCoordinator.OutputBoundary` |
| target の名前は internal の定数で、公開の読み口が無い | `BuildContentCoordinator.TargetName` |
| 公開 API だけで、build → publish → head → 取得 → 計画 → 上書きの build まで繋がる | `ContentTransportPublisher.Publish`、`ContentOriginHeadWriter.Write`、`ContentAcquisition.AcquireAsync`、`ContentOverlayPlanner.Plan` |
| リンクの検査は、Full の前に workspace を空にする段だけが持つ。報告・staging・content・再利用の記録とその別名（`<contentSet>.json.tmp`）は、途中や file 自体がリンクでもその先へ書く | `BuildContentCoordinator.ClearWorkspace`・`CheckPathSegments`、`ContentOverlayReuse.Write` |
| Incremental と単位の build は、workspace のリンクを調べずに Unity に渡す | `BuildContentCoordinator.Build`、`BuildContentUnits.Build` |
| Full は workspace の中を、何が在っても全て消す | `ClearWorkspace` |
| 選んだ出力先の中で、build が書く時に既に在りうる固定の名前の file は、上書きの再利用の記録と、その別名（`<contentSet>.json.tmp`）だけである。報告・staging・content は build ごとに新しい名前で、workspace は空にしてから Unity に渡す | `Editor/Build/Content` の書き込み・置き換え・削除の呼び出しの全件 |
| 別名が出力先の外の file へのハードリンクだと、`File.WriteAllText` は外の file の中身を変える。ハードリンクは reparse point ではないので、今の検査では見つからない。`overlay` が別の出力先の `overlay` への junction だと、`File.Replace` はその別の出力先の記録を置き換える。記録の側を置き換える `File.Replace`、workspace の file の削除、別名を消してから新しく作る事は、外の file を変えない（symbolic link の別名も同じ） | 2027-01-01 に Windows の一時 folder で測定（Unity なし） |
| `PreflightOutput` は同じ境界の判定を Play の入口にも使わせている | `VerifyPlayLauncher`、`PlayOverlayPreparation` |
| build は `Assets/OneStarMakerGenerated/BS2b` を作り、終わりに、空なら親の 2 つの folder も消す。build の前から在った空の folder と `.meta` も消す | `UnityContentDirectoryAdapter.EnsureFolder`・`DeleteIfEmpty` |

### UC ごとの利用者の入力

| UC | 利用者が選ぶ・入れるもの（誰がいつ） | 機械が決めるもの | 目的からの正当化 |
|---|---|---|---|
| 共有版を作る・上書きを作る | 出力先の folder（開発時に 1 回） | target、印、中の folder の配置 | disk のどこを使うかは利用者にしか決められない |

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: OSM の置き場所の規約を持たない host が、自分で選んだ出力先で、共有版と上書きを公開 API だけで作れるか。その時に、build が作っていない物を壊さないか。

### 進める最低条件

**不変条件（起きてはいけない事）**

| # | 主張 | 主張を崩しうる既存の経路 |
|---|---|---|
| I1 | 選んだ出力先の外の物と、出力先に元から在った物を、消さない・書き換えない。別の project の印の在る出力先は、規約の場所に在っても同じ。別の build の workspace の中を出力先に指定した場合は含まない（下の「A3 後の例外承認」） | `ClearWorkspace`、失敗時の `staging`・`final` の削除、再利用の記録の置き換え（`File.Replace`）と別名への書き込み、途中の folder・file がリンクである場合（隣の出力先を指す時は印が見えない）、別名がハードリンクである場合、別の project が選んだ出力先が自分の規約の場所に在る場合、出力先の中に別の出力先が在る場合、2 つの project が同じ空の folder を同時に選ぶ事 |
| I2 | 今の経路の答えを変えない（OSM の Play の入口、規約の出力先の build）。変わるのは AC4 に挙げる、他の物を壊しうる配置の時だけ | `OutputBoundary` を緩める事（`PreflightOutput` も同じ判定を使う）、規約の側にも掛ける検査 |
| I3 | 利用者の作業を変えない（source、`.meta`、`ProjectSettings`、開いている Scene の構成） | adapter が `Assets/OneStarMakerGenerated/BS2b/<identity>` に作って消す一時の folder と、その親の片付け |

探索した境界: `Editor/Build/Content` の書き込み・削除・置き換えの呼び出し。未確認: `ContentCacheStore` の削除経路（既存の所有の印と lock を持ち、本スライスは変えない）。

**保証しない事（18 章に明記する）**

- 規約の出力先の Incremental の build で、前回の workspace の中の file が外の file へのハードリンクである場合。前回の出力を開いて書き直すのは Unity で、その再利用が Incremental の目的である（選んだ出力先は Full だけなので起きない）。
- build の検査が済んでから終わるまでに、他の process が出力先の中をリンクに置き換える事。
- 別の PC から、共有 folder の同じ出力先を同時に使う場合（2027-01-02 に owner が決めた。下の「A3 後の例外承認」）。
- 規約・選択のどちらの出力先でも、別の build の `work/<target>`・`work/<target>.units` 自身か、その配下を出力先に指定した場合（利用条件で禁じる。2027-01-02 に owner が決めた）。
- 利用者が、出力先の中の OSM の folder（`reports`・`work`・`staging`・`content`・`overlay`）へ後から置いた file その物。印の在る出力先の中は、build が消してよい場所である（その file がリンクやハードリンクで指す外の物は I1 が守る）。別の出力先の印だけは例外で、見つけたら止まる（AC3）。

**成立条件（起きなければならない事）**

| # | 条件 |
|---|---|
| S1 | 選んだ出力先で、Full build → publish → 取得 → 計画 → 上書きの build → 同じ編集の 2 回目（前回を受け取り build 0）が、公開 API だけで通る。host は target の名前を書かない |

### 受け入れ条件

| # | 条件（検証する最低条件） | 合格の例 / 不合格の例 |
|---|---|---|
| AC1 | 規約の 2 か所の外の出力先が無いか空なら、build はその project の印を置いて使う。印は同時に 1 つの project しか置けない。次の出力先は、何も書かず・消さずに拒む: 印の無い中身の在る folder、別の project の印の在る folder、**上の階層のどこかに印の在る folder の配下**（同じ project の印でも）、project の `Assets`・`Packages`・`ProjectSettings`・`Library`・`Temp`・`Logs`・`UserSettings`・`obj` の中、途中のどこかがリンクの path。印や中身が理由の時は、別の folder を選ぶか、その folder を自分で空にすればよい事を文に含める（I1） | 合: project X の出力先 `R` の下の、まだ無い `R/work/<target>/foo` を project Y が選ぶと、印を置かずに拒む。否: `work/` という名前の既存の folder を空にする |
| AC2 | build は、**規約の出力先でも選んだ出力先でも、リンクを通って書かず、既に在る file を開いて書かない**（I1）。(a) 最初の書き込みの前に、報告・staging・content の folder と、上書きの build では再利用の記録の folder を、境界（規約の場所か、選んだ出力先自身）から下の各階層で調べ、1 つでもリンクなら何も書かずに失敗する。(b) Unity を呼ぶ前に、どの mode でも、単位の build でも、workspace までの各階層と workspace の中の folder と file の全てを調べ、リンクが在れば Unity を呼ばず、何も消さずに失敗する（(a) を通った報告の folder へ失敗を書くのは、今の Full と同じ）。(c) 再利用の記録の別名は、既に在れば名前を消してから新しい file として作る。消せなければ記録の失敗として今までどおり結果に写す | 合 (a): 規約の場所の中に `X-output` と `Y-output` が並び、`Y-output/overlay` が `X-output/overlay` への junction の時、Y の上書きの build の後も X の記録は変わらず、Y の報告も増えない。合 (b): `work/<target>/<contentSet>` だけが junction の時、Incremental でもリンク先は変わらない。合 (c): 別名が外の file へのハードリンクか symbolic link の時、build は成功し、外の file の bytes は変わらない。否: 規約の出力先を検査から外す。否: 直下の 5 つの folder だけを調べる |
| AC3 | 規約の出力先でも選んだ出力先でも、(a) 出力先自身か上の階層に**別の project の印**が在れば、最初の書き込みの前に失敗する。(b) workspace の中に印が在れば、Unity を呼ばず、何も消さずに失敗する。どちらも印の path を文に含める（I1） | 合 (a): project Y の規約の場所の中の空の folder `R` を X が選んで build した後、Y が `R` を出力先に同じ `contentSet` で Full を実行すると、X の workspace・成果物・再利用の記録は変わらず、Y の報告も増えない。合 (b): Y の印と成果物が X の workspace の中に在る時、X の Full の後も Y の物が残る。否: workspace の中の印だけを調べる |
| AC4 | 規約の 2 か所は、印なしで今までどおり通り、印も置かれない。今は通って、変更後に失敗するのは次の配置だけである: 境界から下の書き込み先にリンクが在る（今も Full は workspace のリンクで失敗する）、別の project の印が在る。既存の build・publish・再利用の記録の test は、変えずに通る。`PreflightOutput` は今までどおり規約の 2 か所だけを通す（印を見ない。印の拒否は、書き込みの入口である `Build` が持つ）（I2） | 否: 規約の外の、印の在る folder を Play の入口が通す。否: 前回の別名が残っているだけで、規約の出力先の build が失敗する |
| AC5 | 選んだ出力先で受けるのは、問い（S1）に要る、1 つの directory の Full の build と、上書きの build だけである。Incremental と、単位の宣言の在る build は、印も報告も書かずに拒み、規約の場所なら使える事を文に含める | 否: `BuildContentMode` の既定（Incremental）のまま渡すと、印だけを置いて build する |
| AC6 | build の片付けは、その build が作った親の folder だけを消す。前から在った空の `Assets/OneStarMakerGenerated` と `BS2b` は、成功の時も失敗の時も、GUID と `.meta` の bytes が変わらずに残る（I3） | 合: 親だけが前から在れば、`BS2b` だけが消える。否: 空なら作成者を見ずに消す |
| AC7 | 内部公開を受けない test assembly が、選んだ出力先で S1 の一巡を通す。途中で 1 回 Full を失敗させ、前の成功した共有版が変わらない事も見る。使う OSM の namespace は `OneStarMaker.Build.Selection`・`OneStarMaker.Editor.Build.Materialization`・`OneStarMaker.Editor.Build.Content`・`OneStarMaker.Runtime.BuildContent` とその `Distribution` だけで、target の名前を文字列で書かない（S1、I1） | 否: `SceneResourceMap` か AssetManagement の型を使う |

AC6 で変わる事が 1 つ在る。今は、build が異常終了して残った空の親 2 つを、次の build が消す。変更後は、次の build には自分が作った物かどうかが分からないので残す（中の所有の印の在る folder は、今までどおり次の build が消す）。

- ここでは答えない問いと所有する後続: 共有版と手元の食い違い（[B-2](BUILDSYSTEM_STANDALONE_B.md)）。本スライスの後も、検査なしの `Plan` の制約（script・Packages・設定を見ない、依存だけを消すと上書き不要になる）は今のまま残る。単独の host に食い違いの保証を名乗るのは B-2 の後である。
- スライス分割の判断: 工程 B を B-1 と B-2 に分けた。初稿は「出力先だけを先に出しても使う経路が無い」として分けなかったが、上の現況のとおり経路は既に在るので誤りだった。本スライスは owner の判断も長い実機も要らず、B-2 の D-4 を待たずに始められる。
- 判定定義: GO は AC1〜AC7 が全て成立し、§5 の誤った実装の patch が全て名指しの test を赤にした時。1 つでも欠ければ NO-GO。
- 停止規則: 進める最低条件を満たし、問いに致命的な反証が無ければ GO で終わる。
- A3 後の例外承認:
  - 2027-01-02、owner: 2 つの project が同じ出力先を同時に使い始める時の保証（I1・AC1・AC3）は、**同じ PC の中だけ**とする。主担当の会話で「同一PCだけでええ」と指示した。別の PC から同じ共有 folder を同時に使う場合は、「保証しない事」に加える。
  - 2027-01-02、owner: AC4 の「変更後に失敗するのは次の配置だけ」に、次の 1 つを加える。**別の build が出力先の確認と最初の報告を終えるのを 60 秒待っても順番が来なければ、build を始めず、何も書かずに失敗する。** 主担当が理由（無限に待つと Editor が固まり、待たずに進むと I1 が崩れる）を添えて尋ね、「よいす」と承認した。
  - 2027-01-02、owner（PR #422 の会話欄の方針決定と、主担当の会話での確認）: 規約・選択のどちらの出力先でも、**別の build の `work/<target>`・`work/<target>.units` 自身とその配下を出力先に指定しない事を、利用条件とする。** 実行中かどうかを問わない。選んだ出力先では拒むが、規約の出力先どうしでは自動で拒まれない場合が在り、成果物への混入や、次の Full での削除が起こりうる。I1 の保証に含めない。既存の保護の処理と test は維持し、通常の利用での誤削除・別の project の印・リンク先の保護は、引き続き判定の対象とする。この指定を前提にした指摘だけでは進行を止めない。保証の範囲の中でも再現する場合は、別に評価する。
  - 2027-01-02、owner（進行役の質問への回答「この run を受け入れる」）: 判定 C の限定 run（invocation `e8800891-92cd-4cbb-bc51-dd38c7a034da`、2027-01-01 22:15Z 開始、13 class・219 件が全て成功）は、XML の完成の後に既知の終了 stall になり、停止規則のとおり止めた。**この 1 本に限り、止めた run を判定 C の成功証拠に使ってよい。** 規則そのものは変えず、止めた事実は証拠に残す。
- 決定記録:
  - 決定 1（2027-01-01、主担当。凍結の時点で適用）: 単位の build では、AC2 (b)・AC3 (b) の検査を、**単位の loop に入る前に全ての単位の workspace へ**掛ける。今の `BuildContentUnits.Build` は単位ごとに掃除と build を続けて行うので、loop の中で検査すると、2 つ目の単位のリンクを見つける前に 1 つ目を消して build してしまい、「Unity を呼ばず、何も消さずに失敗する」を満たさない。受け入れ条件の読みを変えない、実装の位置の決定である。`BuildOutputRootTests` に `UnitsBuild_LinkOrMarkOnSecondUnit_BuildsNothing`（2 つ目の単位だけにリンクか別の印。1 つ目の既存の file が残り、adapter の build の呼び出しは全体で 0 回）を足し、判定必須に含める。外部の計画レビュー 4 巡目の非阻害の補足による。
  - 決定 2（2027-01-02、進行役。判定 C の前に適用）: 印の file の名前を、§3 に書いた `osm-build-output.json` から `osm-build-output.mark` に替える。規約の出力先は印を持たないので、別の project はその `overlay` を出力先に選べる。`.json` だと、`contentSet` が `osm-build-output` の上書きの再利用の記録（`overlay/<contentSet>.json`）と同じ path になり、記録の置き換えが別の project の印を消す（I1・AC3 (a)）。印の検査を足す形は、自分の記録との見分けと 2 回目の検査が要り、それでも隙間が残るので採らなかった。受け入れ条件・印の中身・公開面は変えない。
  - 決定 3（2027-01-02、進行役。読みの確定）: AC2 (a) と AC4 の「境界から下」は境界自身を含む。§3 が今までどおり通すとしたのは「境界より上の階層のリンク」だけで、`263f5ee1` の Full と `PreflightOutput` も境界自身のリンクを拒む。
  - 決定 4（2027-01-02、進行役）: 2 つの project が同じ規約の出力先と `contentSet` を同時に使うと workspace を共有する、という独立レビューの指摘は不採用とする。AC4 と I2 が、規約の出力先を印なしで今までどおり通す事を求め、I1 が規約の場所で守るのは印の在る出力先だけである。`263f5ee1` と同じ挙動で、この変更が開けた道ではない。指摘した担当が、この決定を読んで阻害を取り下げた。
- 本文へ転記した実装制約: Game → Framework。`UnityEditor` を Runtime に入れない。Unity 側の C# は `#nullable enable`、`record` を使わない。path は `tools/path-budget.json` に従う。製品の asmdef の参照を足さない。test で `Task.Delay` / `Thread.Sleep` を使わない。
- 未決事項: なし

## 3. 責務マップ

path は `unity/Assets/OneStarMaker/Scripts/` からの相対（`Tests/` は `unity/Assets/OneStarMaker/` から）。行数は現在 → 予想。

| file | 責務と変更理由 | 所有・寿命 / 依存 / 公開面 | test の境界 |
|---|---|---|---|
| 新規 `Editor/Build/Content/BuildOutputRoot.cs`（0 → 約 130） | 選んだ出力先を使ってよいかの判定（読むだけ。出力先自身と上の階層の印も見る。別の project の印の検査は規約の出力先でも使う）と、印を置く操作（`FileMode.CreateNew` で作り、読み直して自分の印かを確かめる）。AC1・AC3 | 状態なし。印の file（`osm-build-output.json`。決定 2 で `osm-build-output.mark` に替えた。版と project の root の正規化した絶対 path）は出力先が所有する。internal | 一時 folder だけで検証できる |
| `Editor/Build/Content/BuildContentCoordinator.cs`（296 → 約 345） | `Build` の境界だけを「規約の 2 か所（今のまま）か、印の規則を通る folder」にする。拒む時の例外は今と同じ `ArgumentException`。既存の `CheckPathSegments` を、AC2 (a) の folder に最初の書き込みの前に当てる。`ClearWorkspace` の検査の部分（リンク、AC3 (b) の印）を消す操作から分け、mode に依らず Unity を呼ぶ前に通す。選んだ出力先では mode と単位を絞る。`PreflightOutput` は変えない。`TargetName` を公開にする | 変えない。公開: 既存の定数 1 つ | 既存の Full・リンクの test と同じ偽 adapter |
| `Editor/Build/Content/BuildContentUnits.cs`（単位の build の 1 か所） | workspace の検査を、Full の時だけでなく、どの mode でも、単位の loop の前に全ての単位へ掛ける（AC2 (b)、決定記録の決定 1） | 変えない | 既存の `BuildContentUnitsTests` と同じ偽 adapter |
| `Editor/Build/Content/ContentOverlayReuse.cs`（184 → 約 188） | 別名が既に在れば消し、`FileMode.CreateNew` で作る。消す所も今の失敗の扱いの中に置く（AC2 (c)） | 変えない | 既存の `ContentOverlayBuildAndReuseTests` |
| `Editor/Build/Content/UnityContentDirectoryAdapter.cs`（261 → 約 270） | 作った親の folder を、作るたびに控え（作成の途中で例外が出ても分かるように）、片付けは控えた物だけを、空なら消す。AC6 | 変えない | 既存の `UnityContentDirectoryAdapterTests`（実 AssetDatabase、偽の build） |
| `Tests/Editor/BuildStandalone/`（asmdef の参照に `OneStarMaker.Runtime` を足す） | 公開 API だけの経路の test。今は「参照を足さない」と comment・README・18 章・27 章に在るので、4 か所を「取得の型のために参照し、使う namespace は AC7 に限る。内部公開は受けない」に直す | test 専用 | — |

**安全の規則は 1 つにする。** 「リンクを通って書かず、既に在る file を開いて書かない」を、どの出力先にも同じに掛ける。報告・staging・content は build ごとに新しい名前、workspace はリンクを検査してから使い（Full は空にする。Incremental の中の file を Unity が書き直す事は「保証しない事」）、記録は置き換え、別名は消してから作る。出力先ごと、リンクの種類ごとの例外を持たない。revision 2 までは規約の出力先を検査から外し、見つかった配置を 1 つずつ足していた。外す理由は「今の答えを変えない」だけで、規約の場所をリンクで使う手順は repo に無く（`docs/`・`tools/`・既存の test を検索した）、Play の入口と Full は既にリンクを拒んでいる。

- 出力先の木の全体は走査しない。成功した版が溜まり、その中へは書かないからである。
- 境界より上の階層のリンク（repo を junction の先に置く等）は、規約の出力先では今までどおり通す。印は出力先自身の path で読むので、上の階層がリンクでも、同じ folder を指していれば見つかる。

## 4. 実装計画

- 変更対象: §3 の表。
- 順序: (1) `BuildOutputRoot` と coordinator（AC1〜AC5）。(2) adapter の片付け（AC6）。(3) 公開 API だけの経路の test（AC7）。
- Phase B から Phase A へ差し戻す条件: §3 に無い公開の型・参照・寿命が要る。規約の出力先の答えを、AC4 に挙げた配置の他でも変えないと AC が満たせない。既存の test を書き換えないと通らない。製品の asmdef の参照を足す必要が出た。
- 対象外を維持する方法: `ContentOverlayPlanner.cs`、`Editor/Play`、`Editor/Build/Materialization`、`Runtime`、`SampleGame/` の製品の code を変えない（差分の file の一覧で確かめる）。

## 5. テストとレビュー計画

- 単体テスト（EditMode）:

| 受け入れ条件 | test |
|---|---|
| AC1 | `BuildOutputRootTests`（新規、`OneStarMaker.Tests.Editor`）: `EmptyRoot_IsMarkedAndUsed`、`NonEmptyUnmarkedRoot_IsRejectedUntouched`、`RootMarkedByAnotherProject_IsRejected`、`RootInsideMarkedRoot_IsRejectedWithoutMark`（まだ無い workspace の path を別の project が選ぶ順序）、`ProjectManagedFolder_IsRejected`、`RootUnderLink_IsRejected` |
| AC2 | 同: `Build_LinkOnOutputFolder_WritesNothing`（`reports`・`staging`・`content`・`overlay` × 規約の場所・選んだ場所の TestCase）、`OverlayBuild_OverlayLinkedToSiblingOutput_LeavesItsRecord`（規約の場所の `X-output` と `Y-output`）、`Build_LinkOnWorkspacePath_LeavesTarget`（`work`・`work/<target>`・`work/<target>/<contentSet>`・workspace の中の folder と file × 規約の場所の Incremental と Full・選んだ場所の Full、単位の build の Incremental の TestCase）、`OverlayBuild_ExistingReuseTempFile_LeavesOutsideFile`（ハードリンク・symbolic link・普通の file の TestCase。build と記録は成功し、外の file の bytes は変わらない） |
| AC3 | 同: `Build_RootOwnedByAnotherProject_WritesNothing`（規約の場所の中の `R` の直下に別の project の印、workspace と `overlay` にその project の既存の file。Full と上書き、出力先が `R` 自身と `R` の下の folder の TestCase）、`FullBuild_WorkspaceHoldingAnotherMark_DeletesNothing`（規約の場所と選んだ場所の TestCase） |
| AC4 | 同: `ConventionalRoot_IsUsedWithoutMark`、`PreflightOutput_StillRejectsMarkedRoot` |
| AC5 | 同: `ChosenRoot_RejectsIncrementalAndUnits`（TestCase 2 つ） |
| AC6 | `UnityContentDirectoryAdapterTests`（既存）: `PreexistingEmptyParents_KeepGuidAndMeta`（親だけ・親と `BS2b` × 成功・失敗の TestCase 4 つ） |
| AC7 | `BuildStandaloneOutputRouteTests`（新規、`OneStarMaker.Tests.BuildStandalone.Editor`、実 AssetDatabase と実 build）: `ChosenRoot_BuildPublishAcquireOverlayAndReuse`、`FailedFullBuild_KeepsPreviousContent` |

- `.tmp` のハードリンクは、特別な権限なしに作れる。file の symbolic link を作るには Windows の Developer Mode が要る。今の検証用の PC では作れる事を確かめた（2027-01-01）。作れない環境で Ignore になった test は、判定では未実行と扱う。
- 差し戻し中の起点 `-Filter`: `BuildOutputRootTests|UnityContentDirectoryAdapterTests|BuildStandaloneOutputRouteTests`
- 判定必須テスト: 起点の 3 class に、変えた code を通る既存の class（`BuildStandalonePathTests|BuildContentFullModeTests|BuildContentReportTests|BuildContentUnitsTests|ContentOverlayBuildAndReuseTests|SourceClosurePublishTests|BuildContentDirectoryIntegrationTests|PublishedOriginAcquireIntegrationTests|PlayEntryOverlayTests|VerifyPlayOutputBoundaryTests`）を足した 1 run。下の patch の run。class ごとの件数を XML で確かめ、0 件の class か、上の表の test に Ignore が在れば判定に使わない。
- offline .NET の証拠の出所: なし（offline の project を足さない）。
- 15 分以上の実行: 限定 run が実装 1 回・判定 1 回、各上限 30 分、合計の上限 60 分。patch の run は 1 本 5 分以内で、ここに含めない。
- 誤った実装の patch（patch の file は判定 C の担当が言明から書く）:

| # | 言明 | 受け入れ条件 | 赤になる test |
|---|---|---|---|
| P1 | 印が無くても、中身の在る folder を使う | AC1 | `BuildOutputRootTests.NonEmptyUnmarkedRoot_IsRejectedUntouched` |
| P2 | 上の階層の印を見ない | AC1 | `BuildOutputRootTests.RootInsideMarkedRoot_IsRejectedWithoutMark` |
| P3 | workspace のリンクを、直下の `work` でしか調べない | AC2 (b) | `BuildOutputRootTests.Build_LinkOnWorkspacePath_LeavesTarget` の `work/<target>/<contentSet>`、Incremental |
| P4 | workspace の中の別の印を見ずに消す | AC3 | `BuildOutputRootTests.FullBuild_WorkspaceHoldingAnotherMark_DeletesNothing` |
| P5 | 親の folder を、作成者を見ずに、空なら消す | AC6 | `UnityContentDirectoryAdapterTests.PreexistingEmptyParents_KeepGuidAndMeta` |
| P6 | 規約の出力先では、出力先自身と上の階層の印を見ない | AC3 | `BuildOutputRootTests.Build_RootOwnedByAnotherProject_WritesNothing` |
| P7 | 別名が既に在る時、消さずに開いて書く | AC2 (c) | `BuildOutputRootTests.OverlayBuild_ExistingReuseTempFile_LeavesOutsideFile` のハードリンク |
| P8 | 規約の出力先では、報告・staging・content・`overlay` のリンクを調べない | AC2 (a) | `BuildOutputRootTests.OverlayBuild_OverlayLinkedToSiblingOutput_LeavesItsRecord` |

- 全回帰ゲート: **流さない。**
- 操作・実行時・目視条件の検証経路: なし（選んだ出力先での実 build は AC7 の test が通す。2 つの checkout での確認は B-2 の実機がまとめて行う）。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: なし
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし
- 判定 C の照合 script の方式: なし
- 機械検査: `contract-audit`、`docs-audit`、path の予算。AC7 の namespace は、test の file の `using` と完全修飾名を判定の担当が読む。
- A0/A1 主担当・モデル・ベンダー: Claude（Anthropic）の Windows の session
- 独立レビュー・証拠の監査の担当: 実装の時に、本書の A1・A2 に関わっていない担当を充てる

### 5.1 A2 の独立レビューと A3 の採否

- A2: 分ける前の計画（工程 B の revision 3）に対して行った。担当・入力版・観点は [B-2 の §5.1](BUILDSYSTEM_STANDALONE_B.md#51-a2-の独立レビューと-a3-の採否) に在る。切り出した後の本書は、A2 の担当に見せ直していない。
- A3 の統合担当: Claude（Anthropic）。引用された code は、採用の前に読み直して確かめた。

| 指摘 | 採否 | 理由と反映先 |
|---|---|---|
| A2: 境界を緩めると Play の入口（`PreflightOutput`）の拒否が変わる | 採用 | `Build` だけを変える。AC4 |
| A2: `overlay`・`content` などがリンクだと外へ書く | 採用 | AC2 |
| A2: 親がリンクの出力先、印の競合 | 採用 | AC1 |
| A2（代替構成）: build のたびに新しい子 folder を作り、空にしない | 不採用 | 今の build の置き方を変える。印とリンクの検査で I1 を満たす |
| 外部 1 巡目: 直下の 5 つの folder より深い path と、既存の file のリンク | 採用 | AC2 (a)〜(c)。P3・P7 |
| 外部 1 巡目: 別の project の出力先を入れ子にできると、Full で消える | 採用 | AC1（上の階層の印）と AC3（消す前の印の検査）。P2・P4 |
| 外部 1 巡目: 前から在った空の folder の `.meta` が消える | 採用 | AC6、§3 の adapter の行。P5 |
| 外部の方針: 出力先の保護を先に独立して判定する | 採用 | 本書。分けない理由が現況と矛盾していた |
| 外部の方針: 新しい出力先は単一の Full と上書きに絞る | 採用 | AC5。検査する path が coordinator の既存の変数に収まる |
| 自分の点検: 別の project の印で拒んだ時に「印の file を消せばよい」と案内すると、次は中身が在るので拒まれる | 修正 | AC1 の文を「folder を空にする」に直した |
| 外部 2 巡目: 規約の場所の中を別の project が選ぶと、規約の側の build が印を見ずに消す・置き換える | 採用 | AC3 (a)・AC4、P6 |
| 外部 2 巡目: 別名の file がハードリンクだと、リンクの検査を通って外の file を書き換える | 採用 | 実測で再現した（§1 現況）。「既に在る file を開いて書かない」の規則にした。AC2 (c)、§3、P7。revision 2 の「別名が在れば build を拒む」は、規約の出力先で既存の test（別名を開いたまま build が成功する）に反するので、消してから作る形に替えた |
| 外部 3 巡目: 規約の出力先の `overlay` が、隣の別の project の `overlay` を指すと、印が見えないまま記録を置き換える | 採用 | Windows の junction と `File.Replace` で再現した。配置を足すのではなく、規約の出力先を検査から外すのをやめた。AC2 (a)、AC4、§3、P8 |
| 自分の点検: 同じ免除のため、規約の出力先の Incremental と単位の build は workspace のリンクを通って書く。別名のハードリンクも規約の側で残る | 採用 | AC2 (b)(c)。上と同じ規則で塞がる |
| 外部 4 巡目（非阻害）: 複数の単位で「何も消さず」を守るには、loop の前に全ての単位を検査する | 採用 | §2 の決定記録の決定 1 |

A2 の観点の再レビュー: 行わない。切り出しと規則の変更は、外部の計画レビューが 2〜4 巡目で差分を読み、`ArgumentException` の互換・既存の test との整合は主担当が code で確かめた。構造の観点で A2 から変わったのは検査を掛ける場所だけで、所有者・依存・公開 API は変わっていない。

## 6. Phase B 実装結果

- 実装: §4 の (1)〜(3) を全て入れた。
  - 出力先の判定と印は `BuildOutputRoot`（internal）に置き、`BuildContentCoordinator.Build` が最初の書き込みの前に通す。規約の出力先は別の project の印だけを見る。`PreflightOutput` の答えは変えていない。
  - workspace の検査（`VerifyWorkspace`）を掃除（`ClearWorkspace`）から分け、全ての mode で Unity を呼ぶ前に掛ける。単位の build は loop の前に全ての単位へ掛ける（決定 1）。
  - 再利用の記録の別名は、消してから `FileMode.CreateNew` で作る。adapter の片付けは、作る前に控えた親だけを対象にする。
  - 増えた公開面は `BuildContentCoordinator.TargetName`（既存の定数を public にした）だけである。製品の asmdef の参照は足していない。
  - 文書は 18 章（「利用者が選ぶ出力先」の節。保証しない事の 5 件を含む）、27 章、`unity/Assets/README.md`、`BuildStandalonePathTests` の comment を直した。
- HANDOFF との差（レビューで先に見てほしい物）:
  - AC3 (b) の印の検査を、workspace の中だけでなく、出力先より下の workspace までの各階層（例: `work/<target>` の直下）にも掛けた。`work/<target>` を別の出力先にされ、上書きでない build の `contentSet` がその出力先の folder の名前と同じだと、印が workspace の外に在るまま中身を消すからである。拒む配置は「別の出力先の印が書き込み先の途中に在る」だけで、I1 のための追加である。test は `FullBuild_MarkBetweenRootAndWorkspace_DeletesNothing`。
  - 読めない印と知らない版の印は、別の project の印と同じに拒む（`RootWithUnreadableOrUnknownMark_IsRejected`）。
  - 出力先の path の末尾の区切りは取り除いてから使う。残すと、自分の印を上の階層の印と読み違える。
  - workspace のリンクを拒む例外の文言を、掃除だけでなく書き込みにも当たる文に変えた。文言を見る既存の test は無い。
  - 既存の test の本体は変えていない（`UnityContentDirectoryAdapterTests` は追加だけ、`BuildStandalonePathTests` は comment だけ）。
- Unity の限定 run（EditMode、`watch-unity-run.ps1`）:

| run | filter | 結果 | 所要 |
|---|---|---|---|
| 1 | 起点の 3 class | 82 件のうち 81 件が成功、1 件が失敗（`BuildOutputRootTests` 72 件中 1、`UnityContentDirectoryAdapterTests` 8 件・`BuildStandaloneOutputRouteTests` 2 件は全て成功）。Ignore・Inconclusive 0。結果の XML の完成の後に既知の終了 stall が起き、Harness の停止規則で止めた | 約 7 分 |
| 2 | `BuildOutputRootTests` | 72 件が全て成功。Ignore・Inconclusive 0。自然終了 | 約 1 分 |

  run 1 の失敗は `OverlayBuild_ExistingReuseTempFile_LeavesOutsideFile("hard link",Conventional)` の準備の `mklink` で、製品の code には届いていない。外の file を C: の一時 folder に置いたので、D: の repo の出力先からハードリンクを張れなかった。外の file を同じ volume に置くよう test を直し、変えた class だけを流し直した。run 1 の後に変えたのは、この test の file と文書だけである。計画の「実装 1 回」に対し取り直しが 1 回増えたが、合計は約 8 分で、上限 30 分の中に在る。
- 機械検査: `contract-audit` と `docs-audit` は error 0。
- 未実行: 判定必須のうち、実装の側では一度も流していない 6 class（`BuildStandalonePathTests`・`SourceClosurePublishTests`・`BuildContentDirectoryIntegrationTests`・`PublishedOriginAcquireIntegrationTests`・`PlayEntryOverlayTests`・`VerifyPlayOutputBoundaryTests`）。誤った実装の patch P1〜P8。どちらも判定 C が行う。全回帰は計画のとおり流さない。
- implementation head commit: §0 の行のとおり
- Phase B 担当・モデル・ベンダー: Claude（Anthropic）の Windows の session

### 外部実装レビュー 1 巡目の差し戻し

読んだ head は `75041f31729535028865643fbdc1d0bf6491a865`。指摘 2 件は、どちらも code を読んで成立を確かめ、採用した。

| 指摘 | 採否 | 対応と test |
|---|---|---|
| P1: 規約の側が印なしと判定した後、最初の書き込みの前に、別の project が同じ空の folder を選んで build を終えると、規約の側がその workspace を消す（I1・AC3 (a)） | 採用 | 所有の確認・リンクの検査・印・最初の報告を、PC 全体の排他（名前付き mutex）の中の 1 か所にまとめた。確認は排他の中だけで行うので、やり直しの漏れは無い。逆の順序（選んだ側が空と判定した後に、規約の側が書く）も同じに塞がる。`ConventionalBuild_RootMarkedJustBeforeTheClaim_WritesNothing`、`ChosenBuild_RootUsedWithoutMarkJustBeforeTheClaim_WritesNothing`、`Build_WhileAnotherBuildClaimsAnOutput_WritesNothing` |
| P2: 相対 path の印が、読む側の作業 directory によって自分の project の印に見える（I1・AC1） | 採用 | 正規化した絶対 path だけを根拠にする。相対・drive 相対・root 相対・正規化していない絶対 path は、別の project の印として拒む。`RootWithMarkThatIsNotANormalizedAbsolutePath_IsRejected`（規約の場所と選んだ場所） |
| 自分の点検: 同じ隙間が、workspace の検査と掃除の間にも在る。単位の build では、先の単位の build の間に後の単位の workspace へ印が置かれうる | 修正 | 掃除の直前の検査と削除を同じ排他の中で行う（2 巡目で、排他でなく path の規則に替えた）。単位の loop の前の検査（決定 1）は残す。test は 2 巡目の物に置き換えた |

- 排他は出力先ごとに分けず、PC 全体で 1 つにした。上の階層と下の階層を別々に選んだ 2 つの build も互いを見落とさない。中では Unity の build を呼ばず、60 秒待っても順番が来なければ、何も書かず・消さずに失敗する。規約の出力先の build が新しく失敗しうるのは、この時だけである。
- `BuildContentCoordinator` の internal の constructor に、所有を確かめる直前の hook と待ち時間を足した（test が順序を固定するため）。公開面は変えていない。
- この時点で塞いでいなかった物（2 巡目で、(1) は owner が保証の外と決め、(2) は塞いだ）: (1) 排他は同じ PC の中だけで、別の PC から共有 folder を同時に使う組には届かない。選んだ側どうしは印の `CreateNew` で守られるが、規約の側と選んだ側の組は守られない。(2) 規約の側が掃除を終えて Unity を呼んでいる間に、別の project がその空の workspace の中を出力先に選ぶと、印は置ける。OSM の code は消さないが、実行中の Unity の build が同じ folder に書く。次の build は印を見て止まる。
- Unity の限定 run 3（起点の 3 class に、同じ経路を偽の adapter で通す `BuildContentFullModeTests|BuildContentReportTests|BuildContentUnitsTests|ContentOverlayBuildAndReuseTests` を足した）: 165 件が全て成功（`BuildOutputRootTests` は 89 件）。Ignore・Inconclusive 0。約 5 分。XML の完成の後に既知の終了 stall が起き、停止規則で止めた。実装の側の累計は 3 回、約 14 分。
- test の外で確かめた事: Unity 同梱の Mono の 2 つの process で、片方が mutex を持つ間はもう片方が取れず、手放した後は取れた。
- `contract-audit` と `docs-audit` は error 0。

### 外部実装レビュー 2 巡目の差し戻し

読んだ head は `bfc044a6a6fbdf4e3020797444a0ba0c80f72a9f`。1 巡目の 2 件は、同じ PC の中で解消したと確かめられた。

| 指摘 | 採否 | 対応と test |
|---|---|---|
| P1: 単位の Incremental の build で、先の単位の build の間に後の単位の workspace へ置かれた別の project の印と file が、成果物へ写る（I1・AC2 (b)・AC3 (b)） | 採用 | どの mode でも、各単位を使う直前に検査し直す。loop の前の全件の検査は残す。`UnitsBuild_MarkPlacedDuringEarlierUnit_IsNotUsed`（両 mode。成果物に写らない事も見る） |
| Unity の実行中に、使用中の workspace の中を別の project が出力先に選べる | 採用 | OSM の build は、どの出力先でも workspace を `work/<target>` か `work/<target>.units` の下に置く。その中を、使用中かに依らず path の形で拒む。`RootInsideAWorkspace_IsRejectedUntouched`、`RootOutsideWorkspaces_IsUsed`、`WorkspaceInUse_CannotBeChosenByAnotherProject`（adapter の中から選ぶ。単一・単位 × 両 mode） |
| 別の PC からの共有 folder の同時使用 | owner の判断 | 保証の外とした（§2 の「A3 後の例外承認」） |
| P2: 待ち切れなかった時の「何も書かず、消さず」は、掃除の時の失敗には当たらない | 採用 | 掃除の排他を外したので、排他は build の最初の 1 か所だけになった。文言は「build を始めず、何も書かない」にした。AC4 の例外に加える事は owner が承認した（§2 の「A3 後の例外承認」） |

- 使用中の出力先を記録する仕組みは作らなかった。path の規則なら状態を持たず、異常終了の後始末も要らず、掃除の排他も外せる。AC1 の拒む物の一覧に対しては追加で、選ぶと必ず消えるか成果物に混ざる場所だけを拒む。
- Unity の限定 run 4（run 3 と同じ 7 class）: 181 件が全て成功（`BuildOutputRootTests` は 105 件）。Ignore・Inconclusive 0。約 5 分。XML の完成の後に既知の終了 stall が起き、停止規則で止めた。実装の側の累計は 4 回、約 19 分。
- `contract-audit` と `docs-audit` は error 0。

### 外部実装レビュー 3 巡目

読んだ head は `cf407138bbb4e537c932cfa6b13e0ce3bf2be141`。2 巡目の指摘は解消したと確かめられた。**未解決の阻害の指摘は無い。**

| 指摘 | 採否 | 対応 |
|---|---|---|
| 規約の出力先どうしでは、workspace の中への入れ子をまだ作れる（最初は P1。owner の決定で P3・非阻害に変わった） | 実装は不採用、文書は採用 | code を読んで成立を確かめた。`IsInsideWorkspace` は選んだ出力先にしか掛からない。規約の場所の中の入れ子は `263f5ee1` でも通る配置で、本スライスが新しく開けた道ではない。owner の決定に従い、利用条件と保証の範囲を §2 と 18 章に書き、code と test は変えない |

- 2 巡目の表の「その中を、使用中かに依らず path の形で拒む」は、**選んだ出力先**についての記述である。
- この巡で変えたのは文書だけで、Unity は流していない。

### 動作確認

対象なし（§5 に、操作・実行時・目視条件の検証経路が無い）。

### 発見 C の差し戻し

- 修正: `dac975802d2e01eed4942b67a12f763d181703cc`（`9788b790` からの 1 commit）。製品の変更は印の名前の定数だけ（決定 2）。test は `OverlayBuild_RecordFolderOwnedByAnotherProject_LeavesItsMark` を足した。18 章に、リンクの検査が規約の場所自身を含む事と、印が見分けない組を書き、`PublishedOriginAcquireIntegrationTests` の古い comment を直した。
- Unity の限定 run（`BuildOutputRootTests|ContentOverlayBuildAndReuseTests`）: 2 回。run 5 は採らなかった形（印の検査を足す）で 135 件が全て成功、2 分 10 秒。run 6 は今の形で 132 件が全て成功（`BuildOutputRootTests` 106、`ContentOverlayBuildAndReuseTests` 26）、55 秒。どちらも Ignore・Inconclusive 0、自然終了。実装の側の累計は 6 回、約 22 分。
- `contract-audit` と `docs-audit` は error 0。担当: 計画と最初の実装に関わっていない Claude（Anthropic）の別 session。

## 7. Phase C

### 発見 C

- 担当: 計画と実装に関わっていない Claude（Anthropic）の別 session。実装と同じ系列なので、共通の盲点がありうる。読んだ head は `9788b790aba138e5a7d0e7e7ea289b6e37127861`、修正の後は `dac975802d2e01eed4942b67a12f763d181703cc` までの差分。
- 照合で、前の implementation head（`20e7c4ee`）から引き継ぐ commit までの差分に、HANDOFF の他に 18 章の 5 行が在ると分かった。code は同じだったので、対象を `9788b790` までの全差分にして読んだ。今の §0 の欄は、この 5 行も含む。

| 指摘 | 分類と採否 |
|---|---|
| N1: 別の project の印が、`contentSet` `osm-build-output` の再利用の記録で置き換わる | 阻害として採用（I1・AC3 (a)）。決定 2 で修正 |
| N2: 規約の場所自身がリンクの時の読みが書かれていない | 決定 3 で読みを確定し、18 章に書いた |
| N3: 印は、別の PC の同じ絶対 path の project を区別しない | 非阻害。18 章に書いた |
| N4: `work/<target>[.units]` の配置の知識が 3 か所に在り、ずれを見つける test が無い | 後続の入力。この配置を次に変えるスライスが受ける |
| N5: 古い comment 1 件と、上位計画の古い記述 1 件 | comment は修正済み。上位計画は Phase D で直す |

- P1〜P8 の言明は、全て名指しの test が赤になると code で読めた。P7 は、別名を消す行を外すだけでなく、既に在る file を開いて書く形にする（`CreateNew` を残すと言明と違う誤りになる）。
- 修正差分の確認: N1 は解消し、新しい阻害の指摘は無い。新しい test は、印の名前を `.json` に戻すと赤になると読めた。P1〜P8 の読みは変わらない。非阻害の N6（18 章の「2 つの project が同時に使う組は見分けない」は、同時でない時にも当たる）は、Phase D の文書の反映で直す。

### 判定 C

**GO**（implementation head `dac975802d2e01eed4942b67a12f763d181703cc`、checkout `b085f4bdc87cfc2c453b51c182539eaaa744b1f0`。tag `evidence/buildsystem-standalone-b1/1`）。担当: 計画・実装・レビューに関わっていない Claude（Anthropic）の別 session（実装と同じ系列）。

- 最初の判定は NO-GO だった。理由は限定 run を強制で止めた事だけで、§2 の owner の例外承認を受けて GO に確定した。
- 限定 run 1 回: 219 件が全て成功。Ignore・Inconclusive・compile error 0。停止まで 8 分 16 秒。class ごとの件数は `BuildOutputRootTests` 106、`UnityContentDirectoryAdapterTests` 8、`BuildStandaloneOutputRouteTests` 2、`BuildStandalonePathTests` 1、`BuildContentFullModeTests` 25、`BuildContentReportTests` 3、`BuildContentUnitsTests` 12、`ContentOverlayBuildAndReuseTests` 26、`SourceClosurePublishTests` 8、`BuildContentDirectoryIntegrationTests` 2、`PublishedOriginAcquireIntegrationTests` 1、`PlayEntryOverlayTests` 18、`VerifyPlayOutputBoundaryTests` 7。
- patch P1〜P8: 8 本とも名指しの test が赤。1 本 49〜59 秒、全て自然終了。
- 実 build の test（`BuildStandaloneOutputRouteTests`）を含む run は、実装の側の 3 本と判定の 1 本の 4 本が全て終了 stall になり、含まない run は全て自然終了した。観測だけで、原因は調べていない。
- 阻害としない疑い: 出力先の順番待ちの mutex を別の Windows ユーザーが持つ時は、60 秒待たずに失敗しうる（何も書かない。code の読みで、実行では確かめていない）。
- 全回帰ゲート: 流さない。

## 8. Phase C'

### 独立レビュー

- 状態: 完了。担当: OpenAI の Codex（実装と別の系列）の新しい session。入力は、凍結した計画、所見を除いた実装の結果、owner の例外承認、完全な差分、head の source だけ。読んだ head は `9788b790aba138e5a7d0e7e7ea289b6e37127861`。
- 阻害の指摘 1 件（規約の出力先どうしの同時使用）は決定 4 で不採用とし、担当が同意して取り下げた。
- 非阻害: `AssetDatabase.DeleteAsset` の戻り値を見ないので、一時の folder の片付けの失敗が結果に出ない。`263f5ee1` から同じで、後続の入力とする。

### 証拠の監査

**PASS**（阻害の指摘なし）。implementation head と入力の一式は判定 C と同じ。2 つの新しい session が、互いの結果を見ずに行った。

- 1 本目: Claude（Anthropic）。起動の文脈に判定 C の結論の要約が入っていたので、**独立性制約あり**。結論は原証拠から数え直している。
- 2 本目: OpenAI の Codex（実装・判定と別の系列。独立レビューとは別の session）。固定した入力だけを渡し、判定の結論は渡していない。1 本目の制約を補うために行った。
- どちらも、13 class・219 件、P1〜P8 の赤の理由、止め方が停止規則と owner の例外に合う事を、原証拠から確かめた。
- 非阻害: 規約の場所自身がリンクの時と、境界より上のリンクを通す事の test が無い。`FailedFullBuild_KeepsPreviousContent` は失敗の理由を assert していない。排他は同じ process の別 thread でだけ試している。限定 run の開始前の HEAD の記録が無い（直後の clean の記録で補った）。

### 所見の突き合わせ

判定 C と証拠の監査の結論に食い違いは無い。残った物は全て非阻害で、後続の入力は独立化の計画 §4 の B へ移す。
