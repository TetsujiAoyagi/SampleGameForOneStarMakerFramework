# BuildSystem 独立化 C2-2 — 共有版と上書きを、BuildSystem だけで Play に載せる入口

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。

- type: `slice`
- status: `A`（revision 5 の統合案。実測、差分の A2、外部の計画レビュー 1 巡目を反映済み。その修正差分の確認と凍結の前。revision 4 は凍結して Phase B に入ったが、停止の契約が実 native で成り立たないと分かり、再開した。§6）
- branch: `claude/buildsystem-standalone-c2-2`（計画の改訂と実装）。revision 2 までの計画は [PR #438](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/438) でマージした
- implementation base commit: `fedcb7a663eafbcb50225b6cfd3982f8a2ec33a6`（C2-1 のマージ）。revision 2 までは `2927a88ada5c26f182d0a8eb0eded1eca84d8683` で読み、revision 3 でこの base と突き合わせた
- implementation head commit: 未固定
- A3 凍結記録: revision 5 は未凍結。revision 4 の凍結（承認者 owner、2027-01-02、`c2c8e2173ce7cf1383b34e6e11f23174db49ec96`）は revision 5 には効かない。停止の方針（読み込みが残る時は外さずに例外、停止ボタンへの対応は D）は、実測を見た owner が同日に承認した（「その方針で revision 5 に改訂して」）。15 分以上の実行は §5 の費用で承認を取り直す（revision 4 で承認された分は 1 回も使っていない）
- risk: `high`（公開 API を足し、実際の Play で登録と解除を行う）
- owner: root（依頼者）
- created: 2027-01-02
- expires: 2027-02-28、または完了時の harvest
- harvest to: [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)（単独の入口の契約）、[18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「検査つきの計画」、[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（script の形の違いの観測）、[独立化の計画](BUILDSYSTEM_STANDALONE_ENTRY.md) §4 の D（残った入力）
- Phase A snapshot / Phase B result snapshot / evidence bundle / C' blind bundle の取得案内・状態: 未生成
- 上位計画: [BuildSystem 独立化](BUILDSYSTEM_STANDALONE_ENTRY.md) §4 の C2。前半の C2-1 は完了（[PR #438](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/438)）し、HANDOFF は削除した。本書が C2-1 の節を指す所は [C2-1 の記録（マージ前の版）](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/a51410a63bbe1dcadd582fd9f3b5fab7175e5a18/docs/handoff/BUILDSYSTEM_STANDALONE_C2_1.md) を読む
- 引継ぎ票:
  - 次の Phase・役割: Phase A の続き（revision 5 の確認と統合）。次の順に進め、owner の凍結を得て止まる。
    1. [PR #440](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/440)（Draft）で外部の計画レビューの 2 巡目（1 巡目の指摘の解消と、その修正差分だけ）を受け、採否を §5.1 に書く。
    2. 凍結と §5 の費用の承認を owner に求め、凍結記録と次の担当（Phase B）を書いて凍結版を commit する。
    済んだ事: 凍結の前の実測（§4）、差分の A2 と外部の計画レビュー 1 巡目の採否（§5.1）。
  - 始め方: 上の branch に切り替え、`.agents/skills/osm-workflow/SKILL.md` と `.agents/skills/osm-unity-editor/SKILL.md` を読み、PR の timeline の新着を見る。
  - 読む範囲: 本書の全体と、[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)の「読み込みが終わらないうちの登録の解除と Play の終わり」。
  - 途中の実装: 同じ PC のローカル branch `claude/buildsystem-standalone-c2-2-wip`（未 push）に在る。凍結までこの branch に混ぜず、push もしない。その branch の `BuildStandalonePlayTests.Overlay_…` は Editor を落とすので流さない。
  - 引き渡さないもの: 独立レビューと証拠の監査の担当に、A2 の指摘と実装の担当の所見を渡さない。

## 1. 目的と対象外

- 目的: 既存の Unity プロジェクトで共有ビルドに手元の変更を重ねて Play したい
- 利用者: 既存の Unity プロジェクトで作業する開発者
- 本スライスの受け持ち: 目的のうち、取得した共有版と手元で作った上書きを、Play の中で登録して名前で読み、終わったら外す所。OSM の AssetManagement も起動処理も使わない公開の入口を 1 つ足す。Play ボタンから自動で呼ぶ事、取得から上書きの build までを 1 操作にまとめる事は D が受け持つ。
- 対象外: Play の始まりと終わりに自動で呼ぶ仕組み、上書きの build の自動実行、違いを認めて続けた事の表示（どれも D）、単位に分けた revision の単独の利用、prefab の生成や同じ asset の共有と寿命の管理（AssetManagement の仕事）、共有版から読む root の警告（SU-2）、assembly の分割（C3）。
- 現況（計画を読んだ base）:
  - 共有版の build → 公開 → 取得 → 検査つきの計画 → 上書きの build は、friend の無い test の assembly から公開 API だけで通る（B-2）。その先の登録とロードは internal しか無い。
  - 実 native で base と上書きの 2 層を登録して読む経路は、internal の口と AssetManagement を通す `OverlayRegistrationIntegrationTests` で通っている。検査つきの計画から作った上書きでは通していない。
  - script の serialize の形の違いは「build の時の script のままの Player が、形を変えて作った上書きを読む」向きだけ測ってある（欠けた field は既定値、足した field は無視、型の変わった field は 0。Error は出ない）。「手元の script を変えた Editor が、変える前に作った共有版を読む」向きは測っていない。
  - 登録を外すと、そこから載せて保持していた asset の参照は、Error も出ずに `== null` になる（実測の事実）。
- UC ごとの利用者の入力:

| UC | 入力 | 誰がいつ決めるか | 目的からの正当化 |
|---|---|---|---|
| Play に共有版を載せる | 取得の結果（`ContentInstallResult`） | 機械。取得の API が返した物をそのまま渡す | どの共有版かは取得で決まっている |
| 手元の変更を重ねる | 上書きの出力先と identity（上書きの build の結果の `ContentPath` と `Identity`） | 機械。計画が「上書きは要らない」なら渡さない | 重ねる物は 1 つだけ。Runtime の型なので Editor の build の結果の型は受けられず、値 2 つで受ける |
| 名前で読む | 名前、型または Scene の載せ方 | 開発時の宣言（root を選んだ時の logical key）を、ゲームの code が使う | 手元の変更が見えるのは、ゲームがこの経路で読んだ物だけ |
| 名前で読む | 表現 | 既定値 `Full` | 表現を分けない project は意識しない |
| 終わる | なし | Play の終わりに host が呼ぶ | 次の Play で作り直せるようにする |

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 検査つきの計画から作った上書きを共有版に重ね、公開 API だけで、Play の中で登録・解決・ロード・解放・停止・再実行まで通せるか。

### 決めた事

| # | 決定 | 理由 |
|---|---|---|
| D1 | 公開の入口は要る。BuildSystem が持ち、`ContentPlaySession` 1 つと、読んだ物の handle 2 つ（object・scene）だけを足す | 目的は Play で見える事で、取得と build だけでは届かない。中核の型を public にすると、単位の供給や cache の退避など、単独の利用者に要らない口まで約束になる |
| D2 | 索引（`ContentDirectoryIndex`）、解決の結果の型、検証（`InstalledRevisionVerifier`）は公開しない | 登録の入口が予約の中で全 file を照合する。ほかに単独で検証したい人には、cache の公開の検証が既に在る。名前が在るかは、読んで `EntryMissing` が返れば分かる |
| D3 | 読んだ handle は、層が上書きか共有版かと、その層の identity を持つ | 「自分の変更が出ているか」に答える唯一の確かな情報。E の合否も、登録した層と実際の値の一致を求める |
| D4 | `Open` は同期で、照合は予約の中の 1 回だけにする | 今の起動は、登録の前と予約の中で全 file を 2 回 hash する。取得の結果は既に照合済みの値なので、前の 1 回は要らない。Play のたびに掛かる時間が減る |
| D5 | 非同期の面は `Task` にする | BuildSystem の他の公開 API が `Task`。利用者の asmdef に UniTask の参照を足させない |
| D6 | prefab の生成は足さない | `GameObject` を読んで、利用者が Unity の API で生成すれば済む |
| D7 | `CloseAsync` は、読んだ物が残っていれば失敗し、登録を保つ。`StopPlay` は待たない。終わっていない読み込み（object と Scene の load。利用者が取消した後に native だけが走っている物と、その結果の回収を含む）が 1 つでも在るか、close が走っていれば、何も変えずに例外（`ResourcesInUse`）にする。無ければ、残った物を全て解放してから外す。Scene の unload の途中は拒まない。外している途中の再入は、この判定より先に D20 で扱う | 読み込みの途中で外すと、Scene なら Editor が落ち、object なら後から Error が出る（実測）。Play の後まで遅らせる形は、Scene の読み込みが残ったまま Play を抜けるだけで Unity が落ちるので成り立たない。拒むかは、中核が既に持っている「終わっていない処理の数」だけで決め、object と Scene の load は分けない。利用者が始めた unload はこの数に入っておらず、途中で外しても抜けても、その中で完了して crash も Error も無い（各 3 回中 3 回。測ったのは、unload を始めた同じ frame と、空の GameObject 1 つの Scene だけ。実測の事実）ので、数え方を変えずにそのまま通す。呼び手は `CloseAsync` を待ってから、もう一度呼ぶ |
| D8 | 停止は「終わった印」と「外し終えた」を分ける。印を付けた後は新しい要求を受けないが、途中で例外が出ても、2 回目の停止が残りを続ける。起動の持ち主 `ContentDirectoryStartup.CompletePlayStop` も同じ規則に直す | 今の起動の持ち主は、始めに印を立てて 2 回目を何もせずに返すので、解除の前に例外（cache の退避など）が出ると、外す人が居なくなる。解除そのものの失敗は例外にならず、既に「次の登録が先に外す」へ預けられているので、そこは変えない。AssetManagement の側は、途中で例外が出れば中核への参照を残すので、直すのは起動の持ち主だけで足りる |
| D9 | 上書きの登録に失敗したら例外で終わり、共有版だけで続けない | 手元の変更が入っていない Play を、入っていると思わせない |
| D10 | 一度に開けるのは process に 1 つ。既に登録が在れば `Open` が失敗する | 今の予約の規則のまま（`ContentRevisionGate.Reserve`。2 つ目は `RevisionBusy` か `PathInUse`）。止め忘れは、次の `Open` の失敗として見える。AssetManagement 側で登録している Play でこの入口を使う事も、同じ規則で拒む |
| D11 | 手元の script の形が共有版と違う時の読まれ方は、値を記録するだけで、合否にしない。扱いは D が決める | 結果はまだ分からない。分かってから「知らせる・止める・何もしない」を選ぶ |
| D12 | domain reload をまたいで `ContentInstallResult` を運ぶ方法は足さない | 取得の API に pin（revision と digest）を渡せば、手元に在る物が同じ型で返る。どこで取り直すかは Play の入口を作る D が決める |
| D13 | Play の終わりには、`CloseAsync` を呼んだかに関わらず `StopPlay` を呼ぶ事を契約にする | 明示 close の側の解除の失敗は、持ち主が持つだけで次の登録へ預けられない。`StopPlay` が残りを引き取れば、預け先は 1 つで済む。読み込みが残っていて例外になった時は、`CloseAsync` を待ってから呼び直す（`CloseAsync` が失敗で終わっても、読み込みは終わっているので `StopPlay` は通る。handle が残るか unload の途中の `ResourcesInUse` でも、回収か解除が失敗した `OperationFailed` でも同じ） |
| D14 | `CloseAsync` は、走っている間に重ねて呼ばれても 1 本だけ走らせ、同じ結果を返す（公開の側で束ねる）。失敗して終わった後の呼び出しは、新しく走る。close が走っている間（読み込みの終わりを待つ間と、失敗した回収をやり直す間）の `StopPlay` は、D7 のとおり例外で、close は続いて自分で外す。close が登録を外している途中の再入だけは、どちらの呼び出しも D20 が先で、走っている close の `Task` を返さない。中核の明示 close の規則は変えない | 中核の後始末の再試行は、2 本が重なると同じ物を 2 回実行しうる。停止は close が走る間は何も変えないので、close と停止が同じ登録を取り合う順序は無い |
| D15 | 渡す `Task` の継続は、呼んだ側の中で同期に走らせない（非同期に続ける設定の完了の源を使う）。利用者の `CancellationToken` は、main thread の外で取消されたら main thread へ移してから中核へ渡す | 取消や停止の途中で利用者の code が走ると、再入と例外の経路が増える。時間切れの取消は thread pool から来るのが普通で、中核は main thread の前提で書かれている |
| D16 | 返した handle・停止した後の handle の `Value`・`Scene` は `ObjectDisposedException` にする。由来の 2 つは読める | 黙った `null` は、外した後の参照の壊れ方と見分けられない |
| D17 | 取り下げ（revision 4 の「停止の後は自動で解除をやり直さない」）。中核が自動で解除を始める条件は変えない（失敗した時の預け先は D20） | `StopPlay` が外すのは読み込みが残っていない時だけなので、停止の後に届く load が無く、守る相手が居ない。AssetManagement との併用で自動の解除が走る時も今のままになる |
| D19 | 読み込みの途中で Play を抜ける操作を受け止めて待つ役は、本スライスで作らない。D が持つ | 抜ける要求を取り消し、`CloseAsync` を待って、抜け直せば避けられる（2 回中 2 回）。Editor の code なので Runtime の入口には置けず、Play の始まりと終わりの自動の呼び出しは D の仕事である。それまでは既知の制約として書く |
| D20 | 解除の呼び出しの中からの再入では、native の解除をもう一度呼ばず、停止の要求は失わない。(1) 層の列の解除（`ContentDirectoryLayers.TryUnregisterAll`）に「解除中」の印を 1 つ置き、印が在る間の呼び出しは、済みとも失敗ともせずに戻る。解除が例外で終わっても印は戻す。(2) 公開の `StopPlay` と `CloseAsync` は、ほかの判定（外し終えたか、close が走っているか、前の失敗、読み込みの残り）より先に印を読む。再入した `StopPlay` は、停止の要求を中核に残して例外なしに戻る。再入した `CloseAsync` は `ResourcesInUse` で失敗する。(3) 停止の要求が在る session の解除が失敗したら、どの道の解除でも、残りの層を次の登録の前の再試行に預ける（今は停止の道だけが預ける）。停止を呼んでいない session の失敗は、今のまま預けない | 途中の unload は解除の中で完了するので（実測）、Scene の `OnDestroy` などの利用者の code がそこで走りうる（callback そのものは見ていない）。終わりに必ず呼ぶ契約なので、`OnDestroy` から `StopPlay` を呼ぶのは自然で、今の中核は同じ層をもう一度外す（解除済みの印が native の呼び出しの後に立つ）。印を層の列に置くのは、解除の道（明示 close、自動の解除、Play の停止、次の `Open` の前の再試行）が全てそこを通るからである。最後の 1 つは session を通らないので、公開の側や session に置くと漏れる。再入を捨てるだけだと、外側が最後の handle の返却による自動の解除の時に、失敗を受け取る人も呼び直す契機も無く、登録と予約が残って次の `Open` も続けられない。AssetManagement との併用でも同じ |
| D18 | 公開の `ContentPlayScene.Scene` のために、中核の Scene の token（internal の `IContentSceneToken`）に `Scene` を足す | 今の token は読み込み済みか・名前・root の GameObject しか出さない。root から引く形は、空の Scene で成り立たない。native の実装は既に値を持っていて、出す口だけが無い |

### 効く範囲と、ここで見ない事

公開の面の XML コメントと 13 章に、次を書く。

- 手元の変更が見えるのは、この入口で名前を指定して読んだ物だけ。Scene や Prefab の直接参照、`Resources`、Unity の API で直接読む物には効かない。
- 渡された上書きが今の手元の状態から作られたかは見ない。`Open` が見るのは、上書きが渡された共有版の上に作られた事と、file が作った時のままである事だけ。作った後の編集は、Play の直前に計画を作り直す D が見る。
- 手元で消した・名前を変えた root は、古い名前で読めば共有版から返る。知らせるのは D（独立化の計画 §4 の D に割り当て済み）。handle の `IsOverlay` は偽になる。
- 外した後に、読んだ値（`Value`）だけを持ち続けると、Error も出ずに `== null` になる。handle を返すまで `CloseAsync` が拒むのはこのためである。`StopPlay` の後は Play の終わりなので防がない。
- Scene の読み込みが終わらないうちに Play を抜けると、登録を外したかに関わらず Unity 6000.6.9f1 の Editor が落ちる。この入口は防がない。抜ける前に `CloseAsync` を待つ。停止ボタンを受け止めるのは D（D19）。
- **Play を終える手順:** 抜ける前に `CloseAsync` を待ち、成功でも失敗でも続けて `StopPlay` を呼ぶ（`CloseAsync` の例外で `StopPlay` を飛ばさない）。`OnDestroy` や `ExitingPlayMode` のように待てない所で `StopPlay` が拒まれたら、session を手放さず、Play を抜けた後に呼び直す。object の読み込みだけが残る時は、Editor は落ちずに抜け、抜けた後の `StopPlay` で外れる（§4 の実測）。呼び直さなければ登録は残り、次の `Open` が失敗する。
- native の読み込みが終わらなければ、`CloseAsync` も終わらず、`StopPlay` は拒み続ける。打ち切る口は無い。

### 公開の面

| member | 契約 |
|---|---|
| `static ContentPlaySession Open(ContentInstallResult shared)` | 共有版だけを登録する。main thread。失敗は例外で、何も登録しない |
| `static ContentPlaySession Open(ContentInstallResult shared, string overlayContentPath, string overlayIdentity)` | 共有版 → 上書きの順に登録し、上書きが記録している土台と照合する |
| `Task<ContentPlayObject<T>> LoadObjectAsync<T>(string logicalKey, string representation = "Full", CancellationToken ct = default)` | 上書き → 共有版の順に完全一致を探し、無ければ `Full` を同じ順で探す。同じ名前を 2 回読めば handle は 2 つで、片方の解放はもう片方を壊さない |
| `Task<ContentPlayScene> LoadSceneAsync(string logicalKey, LoadSceneMode mode = Additive, string representation = "Full", CancellationToken ct = default)` | Scene を載せる |
| `Task CloseAsync()` | 新しい要求を止め、待っている要求を取消し、遅れて終わった load を回収し、上書き → 共有版の順に外す。handle が残っていれば `ResourcesInUse` で失敗し、受付は止まったままで、最後の handle を返した時か、もう一度呼んだ時に外れる。Play の終わりなら、失敗しても続けて `StopPlay` を呼ぶ。外している途中に重ねて呼ばれたら、走っている close が在ってもその結果を返さず `ResourcesInUse`。外し終えた後は何もしない |
| `void StopPlay()` | Play の終わりに必ず呼ぶ。待たない。終わっていない読み込み（取消した物を含む）が在るか、`CloseAsync` が走っていれば、何も変えずに `ResourcesInUse` で失敗する（`CloseAsync` を待つか Play を抜けた後に呼び直す）。無ければ、残った object の handle を解放し、Scene は Unity に任せ（unload の途中でもよい。その `Task` は unload の完了で成功に終わる）、上書き → 共有版の順に外す。外せなければ `OperationFailed` で、もう一度呼ぶか次の `Open` が残りを続ける。外し終えた後は何もしない。外している途中に（`OnDestroy` などから）重ねて呼ばれた時は、例外なしに戻り、続きは外側の解除に任せる。その解除が失敗したら、次の `Open` が残りを続ける（もう一度 `StopPlay` を呼んでもよい） |
| `ContentPlayObject<T>`: `Value`・`IsOverlay`・`BuildIdentity`・`Dispose()` | 2 回目の `Dispose` と、停止の後の `Dispose` は何もしない |
| `ContentPlayScene`: `Scene`・`IsOverlay`・`BuildIdentity`・`Task UnloadAsync()` | 外れなければ例外で、もう一度呼べる。停止の後は何もしない |

失敗は既存の公開の例外 `ContentDirectoryException`（理由の code つき）。取消は `OperationCanceledException`。

### 不変条件

- **I1 手元の変更が在る root は、必ず上書きから読まれ、そうでない root は共有版から読まれる。** 読んだ値と handle の `IsOverlay` が一致する。
  - 崩しうる経路: 中核の解決を通さずに層を選ぶ、handle が層でなく session 全体の identity を返す。
- **I2 登録は、どの終わり方でも外れる。** 登録の途中の失敗、close、Play 停止、停止の途中の例外。close で外せなかった物は `StopPlay` が続け、`StopPlay` で外せなかった物は 2 回目の `StopPlay` か次の登録が続ける。読み込みが残って `StopPlay` が拒んだ時は、`CloseAsync` を待った後か、Play を抜けて読み込みが終わった後の `StopPlay` が外す（呼び直すのは利用者で、次の登録へは預けない）。外している途中に再入した停止は受け付け、外側の解除が失敗したら次の登録が続ける（D20）。二重には外さない。
  - 崩しうる経路: 停止の始めの印、close の重なり、close が待つ間の停止、unload の途中の停止で、後から完了した unload が token をもう一度返す事、解除の呼び出しの中からの再入と、再入した停止の後の外側の失敗（D20）、利用者の継続の中の例外と再入（D15 で同期に走らせない）。
- **I3 遅れて終わった load の結果が残らない。** 取消・close の後に届いた asset と Scene は利用者に渡らず、回収される。
  - 崩しうる経路: `UniTask` から `Task` への変換の所、handle を作る前の例外。
- **I4 使っている間に外さない。** `CloseAsync` は handle が残れば外さない。`StopPlay` は、読み込みが残れば外さず、残った handle は解放してから外す。
- **I5 手元の変更を失敗で落とさない。** 上書きの登録・照合の失敗は `Open` の失敗。
- **I6 公開の面に OSM の他の型が出ない。** `ContentPlaySession` と handle の署名は、BuildSystem・共通契約・Unity・.NET の型だけ。
- **I7 共有版と上書きの file を書き換えない。**
- 探索した境界: `Runtime/BuildContent/`、`Bootstrap/ContentDirectory/`、friend の無い test の assembly。未確認: 検査つきの計画から作った上書きの実登録、手元の script の形が違う共有版のロード（どちらも本スライスの実機で見る）。

### 受け入れ条件

- **AC1（公開だけで通る、I1・I6）** friend の無い `OneStarMaker.Tests.BuildStandalone.Editor` から、共有版の build → 公開 → 取得 → texture の編集 → 検査つきの計画 → 上書きの build → Play → `Open` → ロード → `StopPlay` が 1 つの test で通る。**上書きの build の後、Play の前に、手元の texture を 3 つ目の色に変える**（手元の asset を直接読む誤りを、値で見分けるため）。A の texture の画素は 2 つ目の（上書きの build の時の）色で `IsOverlay` が真、C は共有版で偽、どちらの `BuildIdentity` もその層の build の identity。Scene の root も 1 つ、載せて外す。不合格例: 値は正しいが `IsOverlay` が session の値で、C も真になる。
- **AC2（再実行、I2）** AC1 の Play を抜けた後の登録の一覧が 0 件で、同じ process の 2 回目の Play で `Open` から読むところまで通る。
- **AC3（上書きなし）** 計画が「上書きは要らない」の時、共有版だけで開け、全て共有版から読める。
- **AC4（誤った上書き、I5）** 別の共有版を土台にした上書きを渡すと `Open` が失敗し、登録は 0 件で、予約も残らない。既に登録が在る時（AssetManagement 側の登録を含む）の `Open` は `RevisionBusy` か `PathInUse` で失敗し、先の登録は変わらない。
- **AC5（close、I3・I4）** 終わっていない load が在る間に `CloseAsync` を呼ぶと、その load の `Task` は取消で終わり、遅れて届いた結果は native へ返り、その後に上書き → 共有版の順に外れる。handle が残っていれば `ResourcesInUse` で登録は残り、最後の handle を返すと外れて、2 回目の close は成功する。close を 2 つ重ねても後始末は 1 回ずつで、両方が同じ結果になる。最後の handle を返した時の解除が失敗したら、続く `StopPlay` が残りを外す。
- **AC6（停止、I2〜I4）**
  - 読み込みが無い時: 残った handle が在っても、`StopPlay` の同じ呼び出しの中で、handle の解放 → 上書き → 共有版の順に終わる。その後の `Dispose`・`UnloadAsync`・2 回目の `StopPlay` は native を呼ばない。
  - 読み込みが残る時: `StopPlay` は待たずに `ResourcesInUse` で失敗し、何も変えない（登録、handle、待っている要求、受付のどれも。拒んだ後に始めた load も通る）。object の load、Scene の load、**利用者の `Task` は取消で終わったが native が走っている load** の 3 つで同じで、取消した Scene の回収（unload）の途中も含む。残った handle を返して `CloseAsync` を待てば、`StopPlay` は例外なく終わり、各層の成功した解除と各 token の返却は 1 回ずつである。不合格例: 利用者の `Task` が全て終わった事だけを見て外し、取消した Scene の読み込みの途中で Editor が落ちる。
  - close が走っている間の `StopPlay` も同じ失敗で、close はその後に自分で外して成功する。読み込みの終わりを待つ間と、**失敗した回収をやり直す間（この時、終わっていない処理の数は 0）** の両方。不合格例: 処理の数だけを見て、やり直しの途中で外す。
  - 処理が残っていなければ、`CloseAsync` が失敗で終わった後（handle が残る `ResourcesInUse`、回収の失敗の `OperationFailed`）の `StopPlay` は、残った handle を返して外す。
  - 解除の呼び出しの中から `StopPlay`・`CloseAsync` が再入しても、native の解除を重ねて呼ばず、各層の成功した解除は 1 回ずつで、順は上書き → 共有版のまま。再入した `StopPlay` は例外を出さず、`CloseAsync` は `ResourcesInUse`。外側が `CloseAsync`・最後の handle の返却による自動の解除・`StopPlay`・次の `Open` の前の再試行（再入するのは前の session）の 4 つで同じで、外側は自分の結果のとおりに終わる。不合格例: 外側が `CloseAsync` の時、close が走っている事を先に見て、`StopPlay` が例外になるか、`CloseAsync` が外側と同じ `Task` を返す。
  - 再入した `StopPlay` が戻った後に外側の解除が失敗しても、登録は残されたままにならない。外側が自動の解除と `CloseAsync` の 2 つで、前の session に触らずに次の `Open` を呼ぶと、未解除の層から続けて外し（解除済みの層は呼ばない）、新しい登録が通り、予約も残らない。外側の `CloseAsync` は `OperationFailed` で終わる。
  - Scene の unload の途中の `StopPlay` は通る。同じ呼び出しの中で外れ、その Scene の token の返却は 1 回だけで、`UnloadAsync` の `Task` は unload の完了で成功に終わる。完了が解除の中で来ても、後から来ても同じ。
  - 実 native でも、object と Scene の読み込みを残して `StopPlay` を呼ぶと失敗し、登録は残り、`CloseAsync` を待った後は登録が 0 件で、Error の log が出ずに次の Play の `Open` と読み込みが通る。object の読み込みだけを残して `StopPlay` が拒まれたまま Play を抜けても、抜けた後の同じ session の `StopPlay` で登録は 0 件になり、次の `Open` が通る。`UnloadAsync` を始めた frame の `StopPlay` は通り、登録は 0 件で、Error の log が出ない。
  - 実 native の各段の直前に、残した読み込みと unload の `Task` が未完了である事を確かめる。先に終わっていれば test は失敗にする（黙って通さない）。
  - main thread の外からの取消でも、利用者の `Task` は取消で終わり、handle の一覧と native に触るのは main thread だけである。
- **AC7（停止の途中の例外、I2）** `CloseAsync` を呼んでいない session で、上書きの解除が 1 回失敗すると `StopPlay` は例外を投げ、共有版は外さない。2 回目で残りだけが外れ、外し終えた層は再び呼ばれない。2 回目を呼ばなくても、次の `Open` が先に残りを外す。起動の持ち主は、解除の前に例外が出た時（cache の退避の callback が 1 回だけ投げる形で作る）、2 回目の `CompletePlayStop` で登録が外れる。`CloseAsync` が先に失敗した session では、最後の handle の返却が自動の解除を試みるので、1 回の失敗なら同じ `StopPlay` の中で続きが済み、例外にならない（順と回数は同じ）。handle の返却そのものの失敗は停止を止めない（中核が台帳に持ち、登録の解除へ進む。今の規則のまま）。
- **AC8（照合は 1 回、D4）** `Open` の経路は、予約の前に全 file の照合を呼ばない（判定の担当が code を読む）。取得の後に file が書き換えられていれば `Open` が失敗する。登録の入口は取得の結果に在る値だけを受け、無い値（Unity の版など）を仮の値で埋めない。
- **AC9（2 つの checkout）** 共有版を作る checkout と使う checkout を分けた実機で、`edit` の case で、A の texture の mip の数が編集後の 1（共有版は 3）で `IsOverlay` が真、C は偽。fixture の texture は画素を読めない設定で、既存の patch は mip の有無だけを変えるので、画素でなく mip の数を見る。
- **AC10（script の形の違いの記録）** 使う側で、共有版の root が使う script の field を 1 つ足し、1 つの型を変え、texture も編集した case で、違いを認めた計画から上書きを作り、Play で共有版の root を読む。record の必須の欄は、ロードの成否で分ける。成功: 残した field・型を変えた field・足した field の値と、その handle が共有版を指す事。失敗: 例外の型、在れば code、値と由来を取れなかった事。どちらでも必須: 成否と、その間の Error の log（無ければ無い事）。**ロードの失敗も答えの 1 つで、それだけでは NO-GO にしない。** **値その物は合否にしない。** texture の root は、`ProbeState` の root の成否に関わらず、AC9 と同じ値で読める事を求める。
- **AC11（単独のコンパイル）** `pwsh tools/unit-closure.ps1` が exit 0。AssetManagement の 3 条件（Editor・Player・Player で幅の define あり）と、BuildSystem の 5 つ（Runtime の Editor・Player、`Build.Selection`、`Build.Materialization`、`Build.Content`）が、OSM の DLL を渡さずに全てエラー 0。新しい 2 つの file は `Runtime/BuildContent/` に置き、集合から外す指定を足さない。
- **AC12（今の利用の非退行）** §5 の既存の test が成功する。

- ここでは答えない問いと所有する後続: Play の始まりと終わりでの自動の呼び出し、domain reload、違いの知らせ方、AC10 の結果の扱いは D。速さの許容値は E の前に決める。別の project での利用は C3・E。
- スライス分割の判断: C2 の分割の理由は C2-1 に在る。本スライスの中では分けない。AC10 の観測は新しい変更理由だが、製品の code を足さず、AC9 と同じ実機の 1 巡に乗る。
- 判定定義: AC1〜AC12 を全て満たせば GO。1 つでも満たさなければ NO-GO。
- 停止規則: 進める最低条件を満たし、問いに致命的な反証がなければ GO で終了する。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約: asmdef 参照を足さない。`#nullable enable`。Unity 側で `record` を使わない。破棄されうる Unity の object に `?.`・`??`・`is null` を使わない。test で `Task.Delay`・`Thread.Sleep` を使わない。利用者の test に friend を付けない。path は予算内。
- 未決事項: なし

## 3. 責務マップ

行数は見込みで、合否にしない。

| file | 責務 | 変更理由 | 所有・寿命 | 依存 | 行数 |
|---|---|---|---|---|---|
| `BuildContent/ContentPlaySession`（新規） | 1 回の Play の持ち主: 開く、読む、閉じる、止める。生きている handle と取消を持つ | 単独の利用者との約束が変わる時 | 利用者が持つ。`Open` から停止まで | 中核の `ContentDirectorySession` | 約 230 |
| `BuildContent/ContentPlayHandles`（新規） | object と scene の handle | 利用者へ渡す値が変わる時 | 利用者が持つ。停止で無効 | 上の持ち主 | 約 110 |
| `BuildContent/ContentDirectorySession`（変更） | 取得の結果から、照合 1 回で登録する入口。返す object と Scene の token に、載せた層（上書きか、identity）を持たせる。終わっていない読み込みが在るかを読む口（処理の数は既に持っている。数え方は変えず、利用者が始めた unload も足さない。観測用の `CaptureRetention` は流用しない）。停止の要求が在る時に、解除の失敗を預ける（D20 の (3)）。停止で外せなかった失敗を読む口（中核の停止は例外を投げず、失敗を持つだけなので、`StopPlay` が例外にする） | — | — | — | 816 → 約 860 |
| `BuildContent/ContentDirectoryLayers`（変更） | 解除中の印と、それを読む口（D20）。再入を、済み・失敗と分けて返す。次の登録の前の再試行への再入は、保留のままと扱う | — | — | — | 717 → 約 735 |
| `BuildContent/UnityContentDirectoryBackend`（変更） | Scene の token に `Scene` を足す（D18）。層の情報は native の token に足さず、中核が返す token だけが持つ | — | — | — | 約 +3 |
| `Bootstrap/ContentDirectory/ContentDirectoryStartup`（変更） | 停止の 2 回目が残りを続ける | — | — | — | 235 → ほぼ同じ |
| `Tests/Editor/BuildStandalone/`（変更） | 公開だけの経路と 2 つの checkout の case | — | — | 参照は今のまま | 合計で約 +260 |
| `IContentSceneToken` の偽の実装を持つ既存の test（変更） | `Scene` の member を足すだけ。期待は変えない。`ContentSceneLoadObserverTests`、`ContentSceneLoadWidthTests`、`BeforeSceneLoadServiceStagingTests`、`ContentDirectoryAssetBackendTests`、`ContentDirectorySessionTests`（2 つ）、`OverlayRegistrationFixture` の 7 file | — | — | — | 各 +1 |
| `Tests/Editor/Build/ContentPlaySessionTests`（新規） | 偽の native で AC4〜AC8（手で進める完了の源を使い、時間を待たない） | — | — | internal の overload | 約 300 |

`ContentDirectorySession` は 500 行を超えたままだが、数と停止の規則を 1 か所に保つ。公開の都合（handle の一覧、取消、`Task`）は新しい file が持つ。

## 4. 実装計画

- 順序: (1) 中核の入口と `ContentPlaySession`・handle と、偽の native の test。(2) 起動の持ち主の停止の直しと test。(3) friend の無い assembly の Play の test。(4) 2 つの checkout の case。(5) 文書。
- AC1 の fixture: 見本の host（`BuildStandaloneSharedBaseHost`）は root を `A.mat`・`B.mat`・`C.mat` に固定しているので、追加の root（名前と path）を受ける形にする。AC1 は Scene を 1 つ、下の 2 つの checkout の case は `ProbeState` の asset を 1 つ足す。Scene の root は、build の側が path の拡張子で種類を決めるので、製品の変更は要らない。AC1 の texture は test の中で画素を読める設定で作る。
- 2 つの checkout の fixture: `ProbeState`（`Tests/ContentUnitProbes` の `ScriptableObject`。Player の target の content build に入る probe 専用の assembly に在り、OSM の本体を参照しない）の asset を 1 つ足し、root にする。使う側の新しい patch は、既存の `edit` と同じ texture の変更に加えて、`_value` を `int` から `float` へ変え（読む property は `int` へ変換して残す）、field を 1 つ足す。`_tag` は残す field になる。共有版の root が 1 つ増えるが、texture を使わないので既存の 5 case の期待は変わらない。読んだ値は `JsonUtility.ToJson` で書き出し、case の assembly は `ProbeState` を参照しない。script の違いは `Assets/OneStarMaker/Tests/ContentUnitProbes` の 1 件として挙がる（script の記録は最寄りの asmdef の folder ごと）。依存の閉包は `.cs` を除くので、`ProbeState` の root は上書きに入らず、共有版から読まれる。`ProbeState` を使う別の fixture は、この case では build しない。
- 凍結の前に測った事（2027-01-02）: Scene の unload を始めた frame で Play を抜けると、3 回中 3 回、unload は抜ける間に成功で終わり、抜けた後の `StopPlay` も次の Play も Error なしに通った。同じ frame で `StopPlay` を呼ぶと、3 回中 3 回、unload は解除の呼び出しの中で成功で終わり、登録は 0 件で、次の Play も通った。よって unload は拒まない（D7）。object の読み込みを始めた frame で抜けると、利用者の取消の有無によらず各 2 回中 2 回、抜けた後に中核の処理の数は 0 で、抜けた後の `StopPlay` で登録は 0 件になり、次の Play も通った。詳細は実測の事実。
- 途中の実装から直す所（Phase B）: ローカル branch の実装を取り込み、(1) D17 のために足した確認を中核から外す、(2) 読み込みが残る時と close が走っている間の `StopPlay` の失敗と、D20 を足す（公開の側は、unload を始めた Scene の handle も、unload が終わるまで一覧に残す）、(3) 偽の native の停止の test を §5 の名前に直す、(4) Play の test の 2 回目を AC6 の実 native の形に直す、(5) 13 章と XML コメントの「成り立っていない所」を契約と既知の制約に書き直す、(6) 残りの文書（18 章・27 章）。
- Phase B から Phase A へ差し戻す条件: 公開の面に OSM の他の型を出さないと通らない。中核の登録・解決・解除・数え方の規則を、D20（再入の印と、停止の要求が在る時の預け先）のほかに変えないと通らない。検査つきの計画の上書きが、計画の側を変えないと登録できない。
- 対象外を維持する方法: 公開の面は §2 の表の member だけ。`Editor/Play` と起動の設定に触らない。

## 5. テストとレビュー計画

- 差し戻し中の起点 `-Filter`: `ContentPlaySessionTests|ContentDirectoryStartupTests|BuildStandaloneSharedBaseTests`
- 判定必須テスト（1 回の限定 run、描画なしの EditMode）: `ContentPlaySessionTests`、`BuildStandaloneSharedBaseTests`、`BuildStandalonePlayTests`（新規。AC1〜AC3）、`ContentDirectoryStartupTests`、`ContentDirectoryStartupUnitTests`、`BeforeSceneLoadServiceStagingTests`、`ContentDirectorySessionTests`（2 つ）、`ContentOverlaySessionTests`、`ContentUnitSessionTests`、`ContentUnitOverlaySessionTests`、`ContentDirectoryAssetBackendTests`、`OverlayRegistrationIntegrationTests`、`BuildContentDirectoryIntegrationTests`
- 判定必須テストの合格（AC12 と、AC1〜AC8 の test に共通）。XML の test case ごとの `result` を、assembly と完全修飾の class 名の組で数える（2 つの `ContentDirectorySessionTests` は名前空間も同じで、assembly だけが違う）:
  - 上の全ての class に、`Passed` が 1 件以上在る。
  - 上の class の test case は全て `Passed` である。failed だけでなく、skipped と inconclusive も 0。build target が StandaloneWindows64 の Player でないと `Assert.Ignore` する class が在り、件数と failed だけでは、走らなかった run が合格になる。skip が出た run は合格の証拠にせず、target を直して流し直す。
  - 下の patch の表で名指しした test と、AC1〜AC3 の test は、名前で引いて 1 件ずつ `Passed` を確かめる。AC1〜AC3 の test の名前は、実装の担当が §6 に書く。
  - 実機の case（AC9・AC10）も、各 case の test が `Passed` である事を求める。
- 実機（AC9・AC10）: 既存の driver `tools/standalone-b-shared-base.ps1` に case `script-shape` を足し、`edit` に Play とロードを足す。`-Only provide,edit,script-shape` で 1 巡。
- offline .NET の証拠の出所: なし
- 15 分以上の実行（判定の担当の回数は各 1 回）:

| 単位 | 条件 | 上限 |
|---|---|---|
| 限定 run | 実装 1 回・判定 1 回 | 各 40 分（C2-1 の限定 run は 36 class・529 件で 19.0 分だった。こちらは class が少なく、実 build と Play の往復が増える） |
| 実機の 3 case | import 済みの検証用の checkout 2 つ。動作確認 1 巡と判定 1 巡 | 各 45 分（B-2 の 5 case の 1 巡は約 11 分だった。初回の import から始めると 2 時間を超えうるので、import 済みの checkout が無ければ始めずに owner に聞く） |

  上限の累計は 170 分（限定 run 80 分、実機 90 分）。どちらも合計が 60 分以上なので、凍結の時に両方の承認を得る。
- 誤った実装の patch:

| # | 言明 | 条件 | 名指しの test |
|---|---|---|---|
| P1 | handle の `IsOverlay` を「session に上書きが在るか」で返す | AC1 | `Overlay_ServesEditedRootsAndSharedRootsFromTheirLayers` |
| P2 | 上書きの登録に失敗したら共有版だけで続ける | AC4 | `Open_WithOverlayOfAnotherBase_FailsAndLeavesNothing` |
| P3 | `CloseAsync` が待っている要求を取消さない | AC5 | `Close_CancelsPendingLoadAndReclaimsLateResult` |
| P4 | `CloseAsync` が残った handle を自分で解放して外す | AC5 | `Close_WithLiveHandle_KeepsRegistrationUntilDisposed` |
| P5 | `StopPlay` が handle を解放せずに外す | AC6 | `StopPlay_ReleasesHandlesThenOverlayThenBase` |
| P6 | `StopPlay` が、読み込みが残っていても外す（revision 4 の形） | AC6 | `StopPlay_WithPendingLoad_FailsAndChangesNothing` |
| P7 | `StopPlay` の 2 回目が、印だけを見て何もしない | AC7 | `StopPlay_AfterFailedUnregister_ContinuesOnSecondCall` |
| P8 | 起動の持ち主の 2 回目の停止が何もしない（今の形。退避の callback に 1 回投げさせて見る） | AC7 | `CompletePlayStop_AfterInterruption_ReleasesOnSecondCall` |
| P9 | `Open` が予約の中の照合を省く | AC8 | `Open_AfterInstalledFileChanged_Fails` |
| P10 | 利用者の取消を、来た thread のまま中核へ渡す | AC6 | `CancelFromWorkerThread_TouchesNativeOnMainThreadOnly` |
| P11 | `StopPlay` が、close が走っているかを見ない（失敗した回収をやり直す間に外してしまう。test はこの区間を必ず含める） | AC6 | `StopPlay_DuringClose_FailsAndCloseUnregistersOnce` |
| P12 | 重なった `CloseAsync` を 2 本とも走らせる | AC5 | `Close_CalledTwice_RunsCleanupOnce` |
| P15 | `StopPlay` が、利用者の `Task` が残っているかだけを見る（取消した後に走っている native を見逃す。test は load の途中と、取消した Scene の回収の途中の両方） | AC6 | `StopPlay_WithCanceledLoadStillRunning_Fails` |
| P16 | `StopPlay` が、handle を解放し、要求を取消してから、読み込みが残っていると失敗する | AC6 | `StopPlay_WithPendingLoad_FailsAndChangesNothing` |
| P17 | `StopPlay` が、Scene の unload の途中も失敗にする | AC6 | `StopPlay_DuringSceneUnload_UnregistersOnce` |
| P18 | 解除中の印を見ない（D20） | AC6 | `StopPlay_ReenteredFromUnregister_UnregistersEachLayerOnce` |
| P19 | 再入した停止の要求を捨てる（外側の解除が失敗しても、残りを預けない） | AC6 | `StopPlay_ReenteredFromFailingUnregister_NextOpenContinues` |
| P20 | `StopPlay` と `CloseAsync` が、解除中の印より先に、close が走っているかを見る | AC6 | `StopPlay_ReenteredFromUnregister_UnregistersEachLayerOnce`（外側が `CloseAsync` の case） |

  `StopPlay_WithPendingLoad_…` は object の load・Scene の load の 2 つの case を持ち、生きた handle と待っている要求を両方置く。P6 は例外が出ない事で、P16 は例外の後の状態の検査で赤になる（赤の理由も記録する）。

  `StopPlay_ReenteredFromUnregister_…` は AC6 の外側の 4 つを case に持ち、各 case で、再入した `StopPlay` と `CloseAsync` の両方の結果、外側の結果、層ごとの native の解除の回数と順を見る。`StopPlay_ReenteredFromFailingUnregister_…` は外側の 2 つを case に持ち、偽の native は、上書きの解除の中で再入の callback を呼んで戻った後に 1 回だけ失敗する。

- 全回帰ゲート: **流さない。** 新しい型を足すのが主で、既存の型の変更は上の class が直接通る。§3 の `ContentSceneLoadObserverTests`・`ContentSceneLoadWidthTests` は、偽の token に member を 1 つ足すだけなので、コンパイルで足りる。
- 操作・実行時・目視条件の検証経路: Play は test の中の `EnterPlayMode` で入る（この project は domain reload 無効）。Play の間に SampleGame の起動が Content Directory を登録しないよう、既存の統合 test と同じく環境変数 `SAMPLEGAME_CONTENT__RUNTIMEMODE` を `addressables` にし、終わりに元へ戻す。driver の step と XML で完走を、record で値を読む。見た目の確認は無い（画素の値で読む）。
- 未知の操作経路の疎通結果: 部品は通っている（Play の中の 2 層の登録は既存の統合 test、2 つの checkout の driver は B-2）。組み合わせは未確認で、初回の確認は動作確認。
- 人間の判断が必要な条件: 凍結と、上の限定 run・実機の費用の承認
- 高コスト証拠: なし
- 判定 C の照合 script の方式: なし
- 機械検査: `contract-audit`、`docs-audit`、`tools/unit-closure.ps1`。I6 は公開の面の署名を判定の担当が読む。
- A0/A1 主担当: Claude（Anthropic）
- 独立レビュー・証拠の監査の担当: 実装の時に、本書の A1・A2 に関わっていない担当を充てる

### 5.1 A2 の独立レビューと A3 の採否

受け方と担当は C2-1 の §5.1 と同じ。

| 指摘 | 採否 | 反映・理由 |
|---|---|---|
| `edit` の patch は色を変えず、fixture の texture は画素を読めない | 採用（止める指摘） | AC9。mip の数（3 と 1）で見る。今の fixture と patch を変えずに済む |
| 起動の持ち主の「途中の例外」は、解除の失敗では起きない | 採用 | D8・AC7・P8。例外の作り方を書き、解除の失敗は今の預け先のままと分けた |
| close の側の失敗に、続きをやる人が居ない。最後の handle を返すと 2 回目の close を待たずに外れる | 採用 | D13・I2・AC5 |
| close の重なりと、close が待つ間の停止 | 重なりは採用、停止の後に close を止める案は不採用 | D14・AC5・AC6・P11・P12。再開した close が残りを続けるのは、既存の test が確かめている契約なので保つ。統合案の初版は止めると書いていて、既存の test と矛盾していた |
| 停止の後に届いた object が、外した後に native を呼ぶ | 採用 | AC6。今の併用の道と同じ「1 回だけ返す」を契約にし、実 native で Error が出ない事を見る |
| 取消が main thread の外から来る | 採用 | D15・AC6・P10 |
| 照合が 1 回だけかを見る test が無い。入口に偽の値が要る | 採用 | AC8。構造を読む条件にし、仮の値で埋めないと書いた |
| 値だけでは手元の asset と区別できない | 採用 | AC1。上書きの build の後に 3 つ目の色へ変える |
| 停止の後の `Value`・`Scene` が未定義 | 採用 | D16 |
| fixture の型が AssetManagement の folder に在る | 採用（前倒し） | fixture を `ProbeState` に替えた |
| 古い上書き、消した root、閉じた後の `null`、効く範囲 | 採用 | §2「効く範囲と、ここで見ない事」。古い上書きと消した root を知らせるのは D |
| AssetManagement との同時の利用 | 採用 | D10・AC4。拒む |
| 由来の確認、script の形の違いの測定の担当、途中の失敗の後始末 | 計画に在る | D3、AC10、I2・AC4・AC7 |
| 上書きを生の path で受けず、検査を通った型だけで受ける | 不採用 | 上書きの build の結果は Editor の型で、Runtime の入口から見えない。path と identity は `Open` が root の記録と照合するので、違う物は失敗になる |
| 違いを承知で進める設定を作らない | 対象外 | B-2 で決めて実装済みの契約で、本スライスは触らない |
| 変更の量に従う待ち時間 | 後続 | 速さの許容値は E の前に決める。本スライスは照合を 1 回に減らすだけ |
| 外部の計画レビュー（PR、`51be59a6`）: 解除の失敗の後に届いた load が、自動で解除をやり直す | 採用 | D17・AC7・P13・§4。close の側の規則では塞げない事を code で確かめた |
| 同: AC10 は、ロードが失敗すると必須の記録が欠けて NO-GO になる | 採用 | AC10。成功と失敗で必須の欄を分けた |
| 同（`936d8c28`、凍結を妨げない提案）: 停止の前から待つ close が再開する順序は、既存の test では見られない | 採用 | AC6・P14 |

**C2-1 のマージの後の突き合わせ（revision 3、`fedcb7a6`）。** 主担当が、中核・起動の持ち主・AssetManagement の停止・既存の停止の test・2 つの checkout の driver を読んだ。test と build は流していない。

| 見つけた事 | 反映 |
|---|---|
| 公開の `Scene` を返す口が中核の token に無く、責務マップにもその file が無い。このままだと Phase B の差し戻しの条件に当たる | D18・§3 |
| 中核の停止は失敗を例外にせず持つだけで、`StopPlay` が例外にするための口が要る | §3 |
| D17 の確認は単位の session にも届くが、判定必須テストに、供給の途中の停止を通す class が無い | §5 に 3 class |
| AC11 が、削除した HANDOFF の受け入れ条件を指している | AC11 を自己完結の文にした（中身は同じ） |
| 限定 run も 2 回で計 80 分になり、owner の承認が要る | §0・§5 |
| 見本の host は root が 3 つに固定で、Scene と `ProbeState` を足せない | §4 |
| D8 は起動の持ち主だけで足りるか、D14 の束ねる範囲はどこまでか | D8・D14 に書き足した（決定は同じ） |
| D17 の確認を足しても、既存の停止の test の期待は変わらない（停止の後の自動の解除に依存する物は、読んだ範囲に無い） | 変更なし。§5 の限定 run で確かめる |

A2 の再レビューは要らないと判断した。目的・利用者・公開の面・不変条件・patch は同じで、変えた受け入れ条件は AC11 の書き方だけである。D18 は、既に決めた公開の `Scene` を返すための internal の member で、数え方・停止・解除の規則に触らない。revision 3 の外部の計画レビューは PR で受ける。

**revision 3 の外部の計画レビュー（PR #440、`4a10aa99` を読んだ所見）。**

| 指摘 | 採否 | 反映・理由 |
|---|---|---|
| 判定必須テストが、全件 skip でも「件数 1 以上、failed 0」で合格になる | 採用（必須テストの判定の条件だけを変える） | §5。skip する class は、挙がった `BuildStandaloneSharedBaseTests` のほかに `OverlayRegistrationIntegrationTests`・`BuildContentDirectoryIntegrationTests` にも在る。class ごとに `Passed` 1 件以上に加えて、skipped・inconclusive も 0 を求める。一部だけ skip した class も見逃さないためである |
| 同名の 2 class は、完全修飾の class 名で区別できる | 一部採用 | 名前空間も同じなので、assembly との組で数える |
| 責務マップ、D17、D18 に不足は無い。`ContentUnitSupplyProgressTests` は D17 の必須に要らない | 変更なし | 計画のとおり |

**revision 5（Phase B の停止と実測を受けた改訂、2027-01-02）。**

| 変えた所 | 理由 |
|---|---|
| D7・D13・D14・公開の面の `StopPlay`・I2〜I4・AC6・AC7・P6・P11、新しい P15・P16 | 読み込みが残る時は外さずに例外にする（§6 の実測） |
| D17・P13・P14 を取り下げ、必須テストから単位の 3 class を外した | 停止の後に届く load が無くなり、守る相手と、単位の session への影響が無くなった。番号は詰めない |
| D19、効く範囲の既知の制約 | 読み込みの途中で Play を抜ける操作は、この入口では防げない |
| §4 の「途中の実装から直す所」 | 停止の契約が変わった |
| D7・D13・D14・`StopPlay`・I2・I4・AC6・§3・P17: Scene の unload の途中は拒まない | 凍結の前の実測（§4）で、途中で外しても抜けても壊れなかった。案の初版は「中核が unload も 1 つの数で持っている」と書いていたが、利用者が始めた unload は code では数に入っておらず、そのままでは「`CloseAsync` を待てば `StopPlay` が通る」も unload で成り立たなかった |

**revision 5 の差分の A2（2027-01-02）。** 計画にも実装にも関わっていない担当 2 人が、base `fedcb7a6` と本書の固定 copy（sha256 `5f01abe681e3ae9d2087eaf7614bedfda316e09b42fc19506d12f9fc295de153`）を、互いの所見を見ずに読んだ。同じ系列のモデルの別の文脈なので、共通の盲点はありうる。目的と利用者の欄は変えていないので、目的レビューはやり直さない。

| 指摘 | 採否 | 反映・理由 |
|---|---|---|
| 解除の中から `StopPlay`・`CloseAsync` が再入すると、同じ層を 2 回外しうる（止める指摘） | 採用。印の場所は変えた | D20・I2・AC6・P18。案は公開の側の印だったが、自動の解除からの再入が残るので中核に置いた |
| 拒まれたまま Play が抜ける時の手順が無く、I2 が成り立たない（止める指摘） | 採用 | 効く範囲の「Play を終える手順」・I2・AC6。抜けた後に外せる事は測った（§4） |
| 「close が走っている間」が、読み込みを待つ区間だけで満たせる（止める指摘。2 人とも） | 採用 | AC6・P11 |
| close の失敗の後に `StopPlay` が通る事が、公開の面と AC に無い（止める指摘） | 採用 | 公開の面・D13・AC6 |
| AC7 の「1 回の失敗で例外」は、先に close が失敗した順では成り立たない（2 人とも） | 採用 | AC7 に前提を書いた |
| 実 native の前提の確認、P6・P16 の test の形、P15 に回収の途中を足す | 採用 | AC6・§5 |
| handle の返却の失敗が未定義 | 採用（今の規則を書いた） | AC7 |
| 読み込みが終わらない時に出口が無い、unload の実測の範囲 | 採用 | 効く範囲・D7 |
| `ContentSceneLoadObserverTests`・`ContentSceneLoadWidthTests` が必須に無い | 足さない | §5 に理由を書いた |

A2 の再レビューは取り直さない。足した D20 は、再入の時だけ働く印 1 つで、ほかの順序の挙動を変えない。修正差分は PR の外部の計画レビューで受ける。

**revision 5 の外部の計画レビュー 1 巡目（PR #440、`649697d5` を読んだ所見）。** 文書と code の静的な読みで、Unity の追試は無い。主担当が base の code と突き合わせた。

| 指摘 | 採否 | 反映・理由 |
|---|---|---|
| 再入した停止を捨てると、外側の自動の解除が後で失敗した時に、登録と予約が残り、次の `Open` も続けられない（凍結の前に決める） | 採用 | D20 の (3)・I2・AC6・P19・公開の面。code のとおりで、自動の解除は失敗を持つだけで預けない。外側が明示 close の時も同じ所を通るので、2 つとも見る |
| 明示 close の途中では D7・D14 と D20 が同時に当たり、順が決まっていない | 採用 | D7・D14・D20 の (2)・AC6・P20。解除中の判定を先にする |
| （突き合わせで見つけた）次の `Open` の前の再試行は session を通らずに層を外すので、session に置いた印では再入を防げない | 主担当が追加 | D20 の (1)・§3・AC6・P18。印を層の列に置く |

直したのは D20 の中身と、その検査だけで、目的・利用者・公開の member・拒む条件は変えていない。中核の挙動が変わるのは、解除の中からの再入と、停止を要求した後に解除が失敗した時だけである。修正差分は外部の計画レビューの 2 巡目で受ける。

上の表の D17・P13・P14 を採用した行と、「停止の後に届いた object」の行は、revision 4 までの記録である。

## 6. Phase B 実装結果

途中で止めた。分類は「A 再開」（失敗時と寿命の契約を変えないと AC6 を満たせない）。

### 止めた理由

AC6 は「終わっていない load が在る時の `StopPlay` は、load の終わりを待たずに同じ呼び出しの中で外す。実 native でも Error の log が出ない」を求める。実 native では、読み込みの直後（同じ frame）の解除で次になった。

- Scene の読み込みが残る時: 3 回中 3 回、`UnregisterContentDirectory` の中で Editor が crash した。PlayerLoop の中でも Editor の update でも、共有版 1 層だけでも起きた。
- object の読み込みだけが残る時（1 回）: 解除は成功し、後から Unity が Error を出した。AC6 に書いた「停止の後は object を返さない形へ直す」では消えない（出しているのは返却でなく、読み込みの完了の側）。

偽の native の test は全て通る。native の側の前提（D7 の「Play の終わりは Unity が全部を片付けるので待たない」）が違っていた。

止めた後の追加の実測（owner の依頼、2027-01-02。詳細は実測の事実）:

| 条件 | 結果 |
|---|---|
| Scene の読み込みを残して Play を抜ける（登録は外さない） | 3 回中 3 回、Unity 自身が crash |
| Play の中で `CloseAsync` を待ってから外す | 成功（1 回。3 frame） |
| `ExitingPlayMode` で抜けるのを取り消し、`CloseAsync` を待って、抜け直す | 成功（2 回中 2 回） |
| object の読み込みだけを残して抜け、抜けた後に外す | 成功（1 回） |

よって、Scene が残る時は、外すのを Play の後まで遅らせる形（前に挙げた案の (a) のうち Play をまたぐ場合と、(b)）は成り立たない。`StopPlay` の中だけでは防げず、Play を抜ける前に待つ人が要る。

答えは revision 5 の D7・D17・D19 に入れた。AssetManagement との併用の Play でも、Scene の読み込みの途中の停止で落ちると読める（落ちるのは Unity の側で、登録の持ち主に依らない）が、測っていない。D の入力にした（[独立化の計画](BUILDSYSTEM_STANDALONE_ENTRY.md) §4 の D）。

### 実装（途中）

- 所在: ローカル branch `claude/buildsystem-standalone-c2-2-wip`（未 push）。revision 4 の契約のままで、直す所は §4 に在る。
- 済み: §4 の (1)〜(4) の code と test（`ContentPlaySession`・handle、中核の入口、起動の持ち主の停止の直し、Play の test、driver の case `script-shape`）。(5) は 13 章・04 章・`unity/Assets/README.md` と実測の事実まで。18 章・27 章は未着手。
- B 適応の記録: なし。
- AC1〜AC3 の test: `BuildStandalonePlayTests.Overlay_ServesEditedRootsAndSharedRootsFromTheirLayers`（AC1・AC2。AC6 の実 native もここ）、`WithoutEdits_SharedBaseAloneServesEverything`（AC3）。

### 実行した物

| 実行 | 結果 |
|---|---|
| 起点の filter（`ContentPlaySessionTests`・`ContentDirectoryStartupTests`・`BuildStandaloneSharedBaseTests`） | 32 件 Passed、failed・skipped・inconclusive 0。XML の完成の後に、既知の終了 stall を見張りが止めた（run `c22/b2`。note は run の証拠に在る） |
| `BuildStandalonePlayTests` | 結果 XML なし。1 回目の Play（読む・外す・抜ける）の確認を通って 2 回目の Play に入り、そこで crash した（log で確認）。`WithoutEdits_…` は走っていない |
| 切り分けの使い捨ての test 5 本 | 上の「止めた理由」と実測の事実のとおり。source と run はローカルにだけ在る |
| `tools/contract-audit.ps1`・`tools/docs-audit.ps1`・`tools/unit-closure.ps1` | errors 0、errors 0、8 つとも exit 0 |

- 未実行: 判定必須テストの限定 run、実機の 3 case（AC9・AC10）。契約が変われば取り直しになるので流していない。

### 動作確認

- 未実施（上の理由）。

## 7. Phase C

未着手。

## 8. 証拠の監査（C'）

未着手。

## 9. Phase D

未着手。
