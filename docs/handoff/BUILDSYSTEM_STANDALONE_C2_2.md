# BuildSystem 独立化 C2-2 — 共有版と上書きを、BuildSystem だけで Play に載せる入口

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。

- type: `slice`
- status: `A`（revision 4 で凍結済み。Phase B は未着手）
- branch: `claude/buildsystem-standalone-c2-2`（計画の改訂と実装）。revision 2 までの計画は [PR #438](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/438) でマージした
- implementation base commit: `fedcb7a663eafbcb50225b6cfd3982f8a2ec33a6`（C2-1 のマージ）。revision 2 までは `2927a88ada5c26f182d0a8eb0eded1eca84d8683` で読み、revision 3 でこの base と突き合わせた
- implementation head commit: 未固定
- A3 凍結記録: 承認者 owner（root）、2027-01-02、対象 revision 4（`c2c8e2173ce7cf1383b34e6e11f23174db49ec96`）。根拠: 主担当の会話で、外部の計画レビューの指摘が全て閉じた事と、下の 2 つの費用を示した問いに「凍結と実行承認っす」。revision 4 の差分（必須テストの合格条件を厳しくした）を読んだ外部の所見は無い事も、先に伝えた。15 分以上の実行の承認は §5 のとおり: 限定 run（実装 1 回・判定 1 回、各上限 40 分、計 80 分）と、実機の 3 case（動作確認 1 巡・判定 1 巡、各上限 45 分、計 90 分）。これを超える実行は含まない
- risk: `high`（公開 API を足し、実際の Play で登録と解除を行う）
- owner: root（依頼者）
- created: 2027-01-02
- expires: 2027-02-28、または完了時の harvest
- harvest to: [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)（単独の入口の契約）、[18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「検査つきの計画」、[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（script の形の違いの観測）、[独立化の計画](BUILDSYSTEM_STANDALONE_ENTRY.md) §4 の D（残った入力）
- Phase A snapshot / Phase B result snapshot / evidence bundle / C' blind bundle の取得案内・状態: 未生成
- 上位計画: [BuildSystem 独立化](BUILDSYSTEM_STANDALONE_ENTRY.md) §4 の C2。前半の C2-1 は完了（[PR #438](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/438)）し、HANDOFF は削除した。本書が C2-1 の節を指す所は [C2-1 の記録（マージ前の版）](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/a51410a63bbe1dcadd582fd9f3b5fab7175e5a18/docs/handoff/BUILDSYSTEM_STANDALONE_C2_1.md) を読む
- 引継ぎ票:
  - 次の Phase・役割: Phase B の実装の担当。§4 の順に実装し、§5 の動作確認までを終えて、[PR #440](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/440) へ push し、§6 に結果を書いて止まる（レビューと判定は別の担当）。
  - 始め方: 上の branch に切り替え、`.agents/skills/osm-workflow/SKILL.md` と `.agents/skills/osm-unity-editor/SKILL.md` を読み、PR の timeline に新しい指摘が無い事を見てから始める。
  - 読む範囲: 本書の全体と、C2-1 の §2・§3。
  - 必要な権限: 実装で Unity の EditMode test と、検証用の checkout 2 つの実機の case を流す。
  - 停止規則: 差し戻しは上限 3 巡。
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
| D7 | `CloseAsync` は、読んだ物が残っていれば失敗し、登録を保つ。`StopPlay` は待たず、残った物を全て解放してから外す | 外すと参照が黙って壊れるので、ゲームが続く間に呼ぶ方は拒む。Play の終わりは Unity が全部を片付けるので待たない。AssetManagement との併用で今も守っている区別と同じ |
| D8 | 停止は「終わった印」と「外し終えた」を分ける。印を付けた後は新しい要求を受けないが、途中で例外が出ても、2 回目の停止が残りを続ける。起動の持ち主 `ContentDirectoryStartup.CompletePlayStop` も同じ規則に直す | 今の起動の持ち主は、始めに印を立てて 2 回目を何もせずに返すので、解除の前に例外（cache の退避など）が出ると、外す人が居なくなる。解除そのものの失敗は例外にならず、既に「次の登録が先に外す」へ預けられているので、そこは変えない。AssetManagement の側は、途中で例外が出れば中核への参照を残すので、直すのは起動の持ち主だけで足りる |
| D9 | 上書きの登録に失敗したら例外で終わり、共有版だけで続けない | 手元の変更が入っていない Play を、入っていると思わせない |
| D10 | 一度に開けるのは process に 1 つ。既に登録が在れば `Open` が失敗する | 今の予約の規則のまま（`ContentRevisionGate.Reserve`。2 つ目は `RevisionBusy` か `PathInUse`）。止め忘れは、次の `Open` の失敗として見える。AssetManagement 側で登録している Play でこの入口を使う事も、同じ規則で拒む |
| D11 | 手元の script の形が共有版と違う時の読まれ方は、値を記録するだけで、合否にしない。扱いは D が決める | 結果はまだ分からない。分かってから「知らせる・止める・何もしない」を選ぶ |
| D12 | domain reload をまたいで `ContentInstallResult` を運ぶ方法は足さない | 取得の API に pin（revision と digest）を渡せば、手元に在る物が同じ型で返る。どこで取り直すかは Play の入口を作る D が決める |
| D13 | Play の終わりには、`CloseAsync` を呼んだかに関わらず `StopPlay` を呼ぶ事を契約にする | 明示 close の側の解除の失敗は、持ち主が持つだけで次の登録へ預けられない。`StopPlay` が残りを引き取れば、預け先は 1 つで済む |
| D14 | `CloseAsync` は、走っている間に重ねて呼ばれても 1 本だけ走らせ、同じ結果を返す（公開の側で束ねる）。失敗して終わった後の呼び出しは、新しく走る。待つ間に `StopPlay` が走ったら、停止はその場で外し、再開した close は残りだけを続ける。中核の明示 close の規則は変えない | 中核の後始末の再試行は、2 本が重なると同じ物を 2 回実行しうる。停止の後に再開した close が残りを続け、各層の成功した解除が 1 回である事は、今の中核の契約で、既存の test（`ContentOverlaySessionTests`・`ContentDirectorySessionTests`）が確かめている |
| D15 | 渡す `Task` の継続は、呼んだ側の中で同期に走らせない（非同期に続ける設定の完了の源を使う）。利用者の `CancellationToken` は、main thread の外で取消されたら main thread へ移してから中核へ渡す | 取消や停止の途中で利用者の code が走ると、再入と例外の経路が増える。時間切れの取消は thread pool から来るのが普通で、中核は main thread の前提で書かれている |
| D16 | 返した handle・停止した後の handle の `Value`・`Scene` は `ObjectDisposedException` にする。由来の 2 つは読める | 黙った `null` は、外した後の参照の壊れ方と見分けられない |
| D17 | 停止の後は、遅れた load の終わりや token の返却から、自動で解除をやり直さない（中核の、処理の終わりと token の返却からの自動の解除にだけ、停止の後なら何もしない確認を足す。明示 close からの解除は変えない）。続きをやるのは、呼び手が結果を受け取る物（2 回目の `StopPlay`、走っていた `CloseAsync`）か、次の登録だけ | 今の中核は、停止で解除に失敗した後も、最後の load が終わった時に解除をやり直す。いつ外れるかが load の終わりの時刻で変わり、失敗も呼び手に届かない。AssetManagement との併用でも同じ確認が効くが、失敗した物は今も次の登録へ預けられているので、外す人は残る |
| D18 | 公開の `ContentPlayScene.Scene` のために、中核の Scene の token（internal の `IContentSceneToken`）に `Scene` を足す | 今の token は読み込み済みか・名前・root の GameObject しか出さない。root から引く形は、空の Scene で成り立たない。native の実装は既に値を持っていて、出す口だけが無い |

### 効く範囲と、ここで見ない事

公開の面の XML コメントと 13 章に、次を書く。

- 手元の変更が見えるのは、この入口で名前を指定して読んだ物だけ。Scene や Prefab の直接参照、`Resources`、Unity の API で直接読む物には効かない。
- 渡された上書きが今の手元の状態から作られたかは見ない。`Open` が見るのは、上書きが渡された共有版の上に作られた事と、file が作った時のままである事だけ。作った後の編集は、Play の直前に計画を作り直す D が見る。
- 手元で消した・名前を変えた root は、古い名前で読めば共有版から返る。知らせるのは D（独立化の計画 §4 の D に割り当て済み）。handle の `IsOverlay` は偽になる。
- 外した後に、読んだ値（`Value`）だけを持ち続けると、Error も出ずに `== null` になる。handle を返すまで `CloseAsync` が拒むのはこのためである。`StopPlay` の後は Play の終わりなので防がない。

### 公開の面

| member | 契約 |
|---|---|
| `static ContentPlaySession Open(ContentInstallResult shared)` | 共有版だけを登録する。main thread。失敗は例外で、何も登録しない |
| `static ContentPlaySession Open(ContentInstallResult shared, string overlayContentPath, string overlayIdentity)` | 共有版 → 上書きの順に登録し、上書きが記録している土台と照合する |
| `Task<ContentPlayObject<T>> LoadObjectAsync<T>(string logicalKey, string representation = "Full", CancellationToken ct = default)` | 上書き → 共有版の順に完全一致を探し、無ければ `Full` を同じ順で探す。同じ名前を 2 回読めば handle は 2 つで、片方の解放はもう片方を壊さない |
| `Task<ContentPlayScene> LoadSceneAsync(string logicalKey, LoadSceneMode mode = Additive, string representation = "Full", CancellationToken ct = default)` | Scene を載せる |
| `Task CloseAsync()` | 新しい要求を止め、待っている要求を取消し、遅れて終わった load を回収し、上書き → 共有版の順に外す。handle が残っていれば `ResourcesInUse` で失敗し、受付は止まったままで、最後の handle を返した時か、もう一度呼んだ時に外れる。外し終えた後は何もしない |
| `void StopPlay()` | Play の終わりに必ず呼ぶ。待たない。要求を取消し、残った object の handle を解放し、Scene は Unity に任せ、上書き → 共有版の順に外す。外せなければ例外を投げ、もう一度呼ぶか次の `Open` が残りを続ける |
| `ContentPlayObject<T>`: `Value`・`IsOverlay`・`BuildIdentity`・`Dispose()` | 2 回目の `Dispose` と、停止の後の `Dispose` は何もしない |
| `ContentPlayScene`: `Scene`・`IsOverlay`・`BuildIdentity`・`Task UnloadAsync()` | 外れなければ例外で、もう一度呼べる。停止の後は何もしない |

失敗は既存の公開の例外 `ContentDirectoryException`（理由の code つき）。取消は `OperationCanceledException`。

### 不変条件

- **I1 手元の変更が在る root は、必ず上書きから読まれ、そうでない root は共有版から読まれる。** 読んだ値と handle の `IsOverlay` が一致する。
  - 崩しうる経路: 中核の解決を通さずに層を選ぶ、handle が層でなく session 全体の identity を返す。
- **I2 登録は、どの終わり方でも外れる。** 登録の途中の失敗、close、Play 停止、停止の途中の例外。close で外せなかった物は `StopPlay` が続け、`StopPlay` で外せなかった物は 2 回目の `StopPlay`、走っていた close、次の登録のどれかが続ける。二重には外さない。
  - 崩しうる経路: 停止の始めの印、close の重なり、close が待つ間の停止、利用者の継続の中の例外と再入（D15 で同期に走らせない）。
- **I3 遅れて終わった load の結果が残らない。** 取消・close・停止の後に届いた asset と Scene は利用者に渡らず、回収される。
  - 崩しうる経路: `UniTask` から `Task` への変換の所、handle を作る前の例外。
- **I4 使っている間に外さない。** `CloseAsync` は handle が残れば外さない。`StopPlay` は解放してから外す。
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
- **AC6（停止、I2〜I4）** 終わっていない load と残った handle が在る時に `StopPlay` を呼ぶと、同じ呼び出しの中で、handle の解放 → 上書き → 共有版の順に終わる。load の終わりは待たない。その後の `Dispose`・`UnloadAsync`・2 回目の `StopPlay` は native を呼ばない。停止の後に届いた object は利用者へ渡らず、native へ 1 回だけ返る（AssetManagement との併用で今も通る道と同じ）。遅れた Scene は Unity に任せ、native を呼ばない。close が待つ間に停止すると、停止の呼び出しの中で外れ、再開した close の後も、各層の成功した解除と各 token の返却は 1 回ずつのままである。その停止で上書きの解除が 1 回失敗した時は、load が終わって再開した close が残りを外し、close は成功する（close が走っていない AC7 の、自動では外さない場合と対になる）。実 native でも、終わらない load を残して停止し、Error の log が出ずに次の `Open` が通る。実 native で object を返す所が Error になるなら、object も Scene と同じく停止の後は返さない形へ直す（本スライスの中の修正）。main thread の外からの取消でも、利用者の `Task` は取消で終わり、handle の一覧と native に触るのは main thread だけである。
- **AC7（停止の途中の例外、I2）** 上書きの解除が 1 回失敗すると `StopPlay` は例外を投げ、共有版は外さない。2 回目で残りだけが外れ、外し終えた層は再び呼ばれない。2 回目を呼ばなくても、次の `Open` が先に残りを外す。終わらない load を残して停止し、上書きの解除が失敗した後に、その load が届いて回収されても、どちらの層の解除の回数も増えない。残りは、その後の 2 回目の `StopPlay` か次の `Open` で外れる。起動の持ち主は、解除の前に例外が出た時（cache の退避の callback が 1 回だけ投げる形で作る）、2 回目の `CompletePlayStop` で登録が外れる。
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
| `BuildContent/ContentDirectorySession`（変更） | 取得の結果から、照合 1 回で登録する入口。返す object と Scene の token に、載せた層（上書きか、identity）を持たせる。停止の後の、自動の解除を止める。停止で外せなかった失敗を読む口（中核の停止は例外を投げず、失敗を持つだけなので、`StopPlay` が例外にする） | — | — | — | 816 → 約 860 |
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
- Phase B から Phase A へ差し戻す条件: 公開の面に OSM の他の型を出さないと通らない。中核の登録・解決・解除の規則を、D17 の確認のほかに変えないと通らない。検査つきの計画の上書きが、計画の側を変えないと登録できない。
- 対象外を維持する方法: 公開の面は §2 の表の member だけ。`Editor/Play` と起動の設定に触らない。

## 5. テストとレビュー計画

- 差し戻し中の起点 `-Filter`: `ContentPlaySessionTests|ContentDirectoryStartupTests|BuildStandaloneSharedBaseTests`
- 判定必須テスト（1 回の限定 run、描画なしの EditMode）: `ContentPlaySessionTests`、`BuildStandaloneSharedBaseTests`、`BuildStandalonePlayTests`（新規。AC1〜AC3）、`ContentDirectoryStartupTests`、`ContentDirectoryStartupUnitTests`、`BeforeSceneLoadServiceStagingTests`、`ContentDirectorySessionTests`（2 つ）、`ContentOverlaySessionTests`、`ContentUnitSessionTests`、`ContentUnitOverlaySessionTests`、`ContentUnitDemandTests`、`ContentUnitPrefetchTests`、`ContentUnitOverlayStartupTests`（この 3 つは、供給や load が残る間の Play 停止を通す。D17 の確認は単位の session にも効く）、`ContentDirectoryAssetBackendTests`、`OverlayRegistrationIntegrationTests`、`BuildContentDirectoryIntegrationTests`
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
| P6 | `StopPlay` が load の終わりを待つ | AC6 | `StopPlay_DoesNotWaitForPendingLoad` |
| P7 | `StopPlay` の 2 回目が、印だけを見て何もしない | AC7 | `StopPlay_AfterFailedUnregister_ContinuesOnSecondCall` |
| P8 | 起動の持ち主の 2 回目の停止が何もしない（今の形。退避の callback に 1 回投げさせて見る） | AC7 | `CompletePlayStop_AfterInterruption_ReleasesOnSecondCall` |
| P9 | `Open` が予約の中の照合を省く | AC8 | `Open_AfterInstalledFileChanged_Fails` |
| P10 | 利用者の取消を、来た thread のまま中核へ渡す | AC6 | `CancelFromWorkerThread_TouchesNativeOnMainThreadOnly` |
| P11 | close が走っている間の `StopPlay` が、close に任せて何もしない | AC6 | `StopPlay_DuringClose_UnregistersNowAndOnlyOnce` |
| P12 | 重なった `CloseAsync` を 2 本とも走らせる | AC5 | `Close_CalledTwice_RunsCleanupOnce` |
| P14 | 停止の後に再開した close が、残りを外さずに成功で終わる | AC6 | `Close_ResumedAfterFailedStop_UnregistersRemainderOnce` |
| P13 | 停止の後も、遅れた load の終わりから自動で解除する（今の形） | AC7 | `StopPlay_AfterFailedUnregister_LateLoadDoesNotUnregister` |

- 全回帰ゲート: **流さない。** 新しい型を足すのが主で、既存の型の変更は上の class が直接通る。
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

## 6. Phase B 実装結果

未着手。

## 7. Phase C

未着手。

## 8. 証拠の監査（C'）

未着手。

## 9. Phase D

未着手。
