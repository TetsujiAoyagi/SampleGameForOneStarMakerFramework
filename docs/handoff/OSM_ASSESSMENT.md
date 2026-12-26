# OSM の評価 — 外部との比較、現在地、進む道

**結論。** OSM は、境界（依存の向き）と失敗の扱い（Scene、content の build・取得・cache）で、比べた外部の実装より踏み込んだ契約と検査を持つ。足りないのは 3 つである。(1) Unity の test 約 4,100 件が作者の PC でしか走らない。(2) 最初に作った runtime の台帳（Update、資産、UI、終了処理）が利用者の悪い振る舞いで壊れ、うち 1 つは常時契約（`AGENTS.md`）に反したまま 2 か月残っている。(3) 規模が 8 週間で約 2 倍になり、`OneStarMaker.Runtime` 1 つに 52,715 行、`SceneDirector` 1 class に 6,348 行が集まった。進む道は、契約の負債、資産の解放、build の identity、無人の runner、assembly の分割の順である。

## 0. この文書の位置

- type: research
- owner: root（依頼者）
- created: 2026-12-24
- expires: 2027-02-28、または §7 の行をスライスの A0 へ取り込んだ時
- harvest to: §7 の行ごとに、そのスライスの A0。恒久の結論は実装したスライスが Architecture と各 program へ移す
- status: 評価と提案。owner 未採否。**実装指示ではない。** マージは着手の指示ではない
- 評価対象: `develop` の `4bfbe8e6`
- 台帳ごとの破れの再現（スパイク）は [OSM_LEDGER_GUARANTEES](OSM_LEDGER_GUARANTEES.md) に在る。この文書はその上位で、全体の評価を置く
- 同じお題の文書が他に 2 つ在る（[PR #327](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/327)、[PR #282](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/282)）。どれを残すかは owner が決める

**方法。** 調査は 4 本で行った。(a) 構造・ソース・test の計測（`git ls-files` の file を script で数えた。Unity も test も起動していない）。(b) 外部の一次資料の収集（OSS の source、公式文書、講演の資料、技術 blog）。(c) 作者の手元に在る過去の比較・評価の資料（2026-07〜11 の 13 本と、相手ごとの 13 シリーズ。git 管理外）の読み直しと、そこで出た指摘 39 件の今の code との照合。(d) 台帳の破れの再現（上の文書）。

**確かさの印。** 「確認」は、この文書を書いた担当が code の行か外部の原文を自分で開いた物。「担当」は、調査の担当の読みのままの物。外部資料の「問われる事」は担当の解釈で、資料の主張ではない。

## 1. 評価の一覧

| 軸 | 評価 | 一番の根拠 | 直す点（§7 の番号） |
|---|---|---|---|
| 現在地（外部との比較） | 設計は先に居る。実証は後ろに居る | 寿命の木と content の失敗経路は外部より厚い。Unity の CI、性能の数字、第三者の変更の実績は無い（§2） | 4、7 |
| 構造 | 境界は守られている。粒度が追いついていない | asmdef 20、循環 0、Framework から Game への参照 0。一方で Runtime 1 つが 52,715 行（§3） | 5 |
| アーキテクチャ | 新しい部分は強い。古い部分に契約との食い違いが残る | Scene・content は失敗と取消の検査を持つ。Update・資産・UI・終了処理は持たない（§4） | 1、2 |
| ソースコード | 規律は高い。複雑さが 2 箇所に集まった | TODO 0、`async void` 0。100 行超の method が 8 → 32、`SceneDirector` が 9 file・6,348 行（§5） | 5、6 |
| テスト | 量と失敗の注入は厚い。外で走らない | `[Test]` 2,395・`[UnityTest]` 522・`[TestCase]` 1,182。CI で走る Unity の test は 0（§6） | 4 |
| Build 側（主目的） | 失敗を成功として残さない規則は強い。再現性の根が未完 | build の identity が時刻と GUID（`Editor/Build/Content/BuildContentCoordinator.cs` L57、確認） | 3、4 |

## 2. 現在地 — 外部との比較

| 領域 | 外部の物差し | OSM の位置 |
|---|---|---|
| Scene の寿命 | [Navigathena](https://github.com/mackysoft/Navigathena) は小さい API と PlayMode の CI を持つ画面遷移の library（最終 push 2026-10-23、確認）。Unreal の World Partition は cell を 3 状態で見せる（担当） | 親子の scope、14 状態、取消と後始末の失敗まで扱う点で射程が広い。画面遷移だけなら相手が軽い。「14 状態が何を多く表すか」を利用者に 1 枚で説明できていない |
| 資産の所有 | YooAsset は handle を取得ごとの object にし、Addressables は取得ごとに数える（どちらも確認。行は [OSM_LEDGER_GUARANTEES](OSM_LEDGER_GUARANTEES.md) §5） | 解放が「key と owner の値」を名指すので、既存の test が確かめている使い方で他人の参照が消える（確認、スパイク）。この点は両者より後ろに居る |
| Update と例外 | [UniTask](https://github.com/Cysharp/UniTask/blob/bb18bb4a2cf4ecd48514823b6a9b29a1574e9b72/src/UniTask/Assets/Plugins/UniTask/Runtime/Internal/PlayerLoopRunner.cs#L173-L192) は投げた item を外して続ける。[VContainer](https://github.com/hadashiA/VContainer/blob/71932d27fe56dc16dafa4b1edcde7e9dcace7955/VContainer/Assets/VContainer/Runtime/Unity/PlayerLoopItem.cs#L33-L36) は handler が無ければ再 throw する（どちらも確認）。Unity の ECS は「例外で system を自動で外す」を撤去した（担当） | 契約は「1 つの例外で他を止めない」（`AGENTS.md`）で、VContainer の既定より強い約束である。実装は止まる（確認）。外すか残すかは外部でも割れていて、OSM は決めて書く必要が在る |
| content の build | Unity の [Content directories](https://unity.com/blog/content-directories-beyond-the-assetbundle)（2026-09）: 6.6 で使えるのは Player 同梱だけで、遠隔配信は Unity 7 の世代、詳細は 2027 年。増分 build は 32 分 16 秒が 3 分 4 秒（確認） | 開発時の「base + 上書き」と単位の取得・cache は、公式がまだ持たない場所に在る。期限つきの優位である。取得と配信の層は、公式に置き換えられる側に在る |
| build の再現性 | Bazel の remote cache は「再利用が正しいのは build が再現できる時だけ」とする。Unity の文書は、cache を消して結果が変わるなら非決定的とする（どちらも担当） | identity が入力から決まらないので、同じ入力の 2 回の build を比べる検査を置けない（確認） |
| test と CI | FoundationDB は故障を注入する決定的な simulation、Riot は不安定な test の即隔離を述べる。OSS の Unity ゲーム 22 件のうち 17 件は自作の自動 test を持たないという調査が在る（どれも担当） | test を持つ事自体は上位に居る。Scene の中核は Unity を起動しない総当たりを持つ。ただし Unity の test は CI に 1 本も無い。GameCI 型の外部の再現性は 2026-08 の指摘のまま未達である |
| DI | VContainer は 1.20.0（2026-12-17、確認）で保守が続く | 手動 DI は「配線が全部見える」事が理由で、相手の停滞は理由にならない。親の service を `GetLoadedScene` で取る箇所が 4 つ在り、文書の「コンストラクタ注入のみ」と食い違う（担当） |
| 実証 | 「framework が複雑なゲームに耐える」事を定量で示した資料は、探した範囲では見つからなかった | OSM も持たない（GOALS §3 が自分で書いている）。`SampleGame/InGame` に score・damage・enemy を含む file は 0（確認） |

**前提を変える外の動き（担当。Unity の forum の原文は取得できず、確認していない）。** Unity 7.0 は domain reload を無くす予定とされる。この project は既に domain reload 無しで Play に入る設定で（`ProjectSettings/EditorSettings.asset` の `m_EnterPlayModeOptions: 1`、確認）、static の可変 state は製品に 55 個在る。各 state の reset は今回確かめていない。

## 3. 構造

| 物 | 10-28 | 今 |
|---|---|---|
| フレームワークの製品（file / 行） | 392 / 43,431 | 542 / 78,505 |
| うち `OneStarMaker.Runtime` | 226 / 24,797 | 337 / 52,715 |
| フレームワークの test | 131 / 25,732 | 316 / 90,684 |
| SampleGame の製品 | 89 / 9,391 | 148 / 22,830 |

（今の Runtime・Foundation・Editor・Debug の行数と `SceneDirector` の行数は確認。10-28 の列と他の行は担当が同じ script で測った。）

- **良い所。** asmdef 20、内部の参照 60、循環 0、Framework から Game への参照 0（確認）。全体の配線は `DependOnAll` に集まる。
- **粒度。** Runtime の行の約半分が `BuildContent`（13,645 行）と `SceneSystem`（13,152 行）で、1 つの asmdef に入っている。Runtime の中の folder の間には循環が残る（`CameraSystem` と `Streaming`。担当）。`Bootstrap` が他の folder の internal の型を使う数は 8 から 27 に増えた（担当）。asmdef の境界は folder の間の依存を止めない。
- **向きの例外。** フレームワークの Editor 側の 3 asmdef が、`SampleGame.DependOnAll.Editor`（test でない Game の assembly）に `InternalsVisibleTo` を張る（担当）。参照の向きは守ったまま、内部の型を Game に見せている。
- **SampleGame の重心。** `DependOnAll` は Runtime 側 1,047 行、Editor 側 15,034 行（担当）。SampleGame の製品 code の約 3 分の 2 が build と Play の道具である。主目的（BuildSystem）とは合っているが、フレームワークへ上げる物と Game に残す物の線が引かれていない。

承認済みの方向（[VERIFICATION_LAYERS_PROGRAM](VERIFICATION_LAYERS_PROGRAM.md) の「層を assembly の境界で決める」）は、この粒度の問題と同じ手で解ける。

## 4. アーキテクチャ

- **強い所は、失敗を先に設計した部分である。** Scene の個体（後始末の失敗の隔離）、Content Directory の session（取消・失敗・同時の caller）、content の cache・取得・公開（切断点ごとの失敗、別 process の保持、lease）は、利用者と環境の悪い振る舞いを入れた検査を持つ。
- **弱い所は、先に作って契約を後から書いた部分である。** Update、資産、UI、終了処理は、その検査を持たない。スパイクを当てた Update と資産は両方破れた（[OSM_LEDGER_GUARANTEES](OSM_LEDGER_GUARANTEES.md) §4）。
- **常時契約と実装の食い違いが 1 つ在る。** 「1 つの `UpdateSystem` の例外で、他のシステムの `Tick` を止めない」は実装されていない。2026-10-31 の評価が指摘し、直しは [PR #265](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/265) に在るが未マージである。全エージェントが毎回読む契約に守られていない行が在ると、他の行の重みも下がる。
- **Scene は二重になっている。** 総当たりの検査を持つ中核（Kernel）は製品から呼ばれていない（Kernel の folder の外に参照 0、確認）。製品は `SceneDirector`（9 file、6,348 行）で動く。置き換えの判定は program が止めている。止めている間、検査の厚い方と製品で動く方が別の物である。
- **過去の指摘の追跡。** 手元の資料が出した指摘 39 件を今の code と照合した（担当。うち 8 件は確認）。

| 今の状態 | 件数 | 代表 |
|---|---|---|
| 解消 | 9 | DebugSocket の契約の二重管理、Addressables の封鎖の抜け、Scene の合流者への取消の波及 |
| 前提が変わって無効 | 2 | `MarkKnownGood` の配線、sparse-checkout の生成 |
| 一部 | 11 | Ready の順の文書、Release での Debug、期限つきの wrapper、Runtime の循環 |
| 未着手 | 17 | Update の例外の隔離、build の identity、Unity の CI、graph を跨ぐ閉路（[PR #264](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/264) が open）、ゲームのルール、Runtime の分割 |

傾向は 2026-11-28 の評価と同じである。スライスに属する推奨は速く実行され、どのスライスにも属さない負債と、作者の外に証拠を置く推奨が残る。

## 5. ソースコード

| 指標（製品） | 10-28 | 今 |
|---|---|---|
| 1,000 行を超える file / 500 行を超える file | 1 / 9 | 4 / 29 |
| 100 行を超える method（うち Runtime） | 8（4） | 32（17） |
| static の可変 state | 24 | 55 |
| 型を絞らない catch（うち空 / log だけ） | 183（20 / 42） | 452（55 / 68） |
| `#nullable enable` の無い file | 45 | 41（うち `Foundation/UpdateSystem` が 33） |

（担当の計測。method の長さは波括弧の深さによる概算で、式形式の method は入らない。）

- **規律は高い。** TODO・FIXME・HACK は 0、`async void` は 0、test の `Thread.Sleep` と `WaitForSeconds` は 0（担当）。
- **複雑さは 2 箇所に在る。** 長い method の上位 20 のうち 7 つが `SceneDirector` で、最長は `AbstractApplicationInitializer.InitializeAfterSceneLoad` の 212 行である。起動の組み立て（`Bootstrap`）は 1,555 行（確認）で、test の行の比は 0.34 と領域の中で低い（担当）。
- **catch は行数より速く増えた。** 製品の行は 1.9 倍、型を絞らない catch は 2.5 倍。空の catch は理由の comment を持つ物が多いが、DebugSocket の通信部の 5 箇所は理由が無い（担当）。握りつぶしの是非は数からは言えない。
- **製品の loop が例外 1 回で止まる所が残る。** `SessionWorldStreamingDriver` の loop は、例外を log に出して終わる（`SampleGame/InGame/.../SessionWorldStreamingDriver.cs` の `RunLoopAsync`、確認）。

## 6. テスト

| 領域 | test の行 ÷ 製品の行 | 失敗の注入（例外・保留・取消） |
|---|---|---|
| Scene | 2.0 | 3 つとも |
| Editor の Build | 1.9 | 3 つとも |
| BuildContent | 0.97 | 3 つとも |
| AssetManagement | 0.73 | 3 つとも（台帳の二重解放は無い） |
| Foundation と UpdateSystem | 0.66 | 例外だけ |
| UISystem | 0.57 | 3 つとも |
| Bootstrap | 0.34 | — |
| Editor の SceneGraph | 0.21 | 無い |

（担当の計測。folder の名前で対にした概算。）

- **厚い。** Unity の test の属性は `[Test]` 2,395、`[UnityTest]` 522、`[TestCase]` 1,182（確認）。fake は全部自前で、完了を保留できる fake を持つ。
- **外で走らない。** Unity の test の asmdef は全部 Editor 専用で（確認）、CI の workflow は Unity を起動しない（`.github/workflows/offline-checks.yml` L3–4、確認）。PR で自動に守られるのは audit、.NET の offline、DebugStudio だけである。
- **薄い所。** 製品の型の名前が test に一度も出ない file が 117（約 13,556 行、製品の約 13%）。主に `Editor/SceneGraph` の画面と `DebugSocketServices` の通信部（担当。間接に通る物が在るので、未検証とは言えない）。
- **種類の偏り。** 検査は名指しの筋書きが中心である。操作の列を機械で作る検査は Scene の中核にしか無い。Update と資産の破れは、既存の test が緑のまま、生成した列で見つかった。
- **小さい穴。** DebugStudio の CI は、testhost が非 0 で終わった時に「325 件以上通れば成功」とする道を持つ。今の test は約 566 件で、下限が実数より低い（担当）。`[Explicit]` 53 件のうち理由を持つのは 2 件（担当）。

## 7. 進むべき道と、直すべき点

順は「これを作ると、次の物を確かめられる」で並べた。

| 順 | 作る物 | これで確かめられる事 | 今の距離 |
|---|---|---|---|
| 1 | **契約の負債を閉じる。** Update の 3 点（例外の隔離は #265、Start の失敗の出口、層の新設の反映点）、graph を跨ぐ閉路（#264）、公開文書のずれ（`05-scene.md` の Ready の順、`07-09-services.md` の起動の説明、`STREAMING_CURRENT_SPEC.md` の CI） | `AGENTS.md` の全部の行が実装と合う。直しと同じスライスで、その台帳の「行儀の悪い利用者」の検査を足す | #265・#264 は Draft で在る。残りは [OSM_LEDGER_GUARANTEES](OSM_LEDGER_GUARANTEES.md) §3 の 1 |
| 2 | **資産の解放を取得 1 回に結ぶ。** 続けて、UI と終了処理の後始末を失敗しても続ける形にする | content の受け口の台帳が、利用者の呼ぶ順で壊れない | 同 §3 の 2〜4。素描は在る。費用は未測定 |
| 3 | **build の identity を入力から導き、manifest に commit を記録する** | 同じ入力の 2 回の build を比べる検査が置ける。変わっていなければ作り直さない、が書ける | 未着手。材料（build 前の閉包の hash、Unity の版、target）の大半は在る（11-28 の評価の読み） |
| 4 | **無人の runner。** `develop` の head で、Unity の EditMode と content の build・publish を定期に回す | マージの後の `develop` が緑か（スライスごとの全回帰は、マージの前の各自の head でしか流れない）。build の所要・成功率の推移。3 の「同じ入力の 2 回の build」を比べる場所 | 未着手。費用と利益は測っていない（下の段落）。先に、`develop` の head で全回帰と content の batch を手で 1 回流し、所要と、マージの後に赤が出るかを見る |
| 5 | **Runtime を assembly で分ける。** 先に `BuildContent` と `SceneSystem` | folder の間の依存を compiler が止める。検証の層を assembly の境界で決められる | 未着手。asmdef の追加は設計判断なので、VERIFICATION_LAYERS_PROGRAM の計画に入れる |
| 6 | **Scene の中核を製品に配線するかを判定する** | 総当たりで検査した物と製品で動く物が同じになる | program が判定まで止めている。判定の材料（性能）は Streaming の計測の後 |
| 7 | **InGame 縦糸と、第三者の変更の実験** | GOALS §3 が主張できないと書いた「侵食防止の実証」 | 未着手。1・2 が緑でないと、見えた侵食が基盤の物かゲームの物か区別できない |

**順に入れない、いつでも直せる小さい物。**

- `StreamingPolicySettings` が NaN と unload 半径の無限大を受理する。
- `SessionWorldStreamingDriver` の loop が例外 1 回で止まる。
- DebugStudio の CI の下限（325 件）を今の件数に合わせる。
- `[Explicit]` の test に理由を書く。
- `Foundation/UpdateSystem` の 33 file に `#nullable enable` を足す（1 でその folder に触る時に）。
- DebugSocket の通信部の空の catch に、理由を書くか log を足す。

**runner を 1 番にしない理由。** 2026-08-30 と 11-28 の評価は runner を 1 番に置いた。この文書の初版もそれを引き継いだが、費用と利益を確かめていなかったので下げた。

- **利益は当時より小さい。** 今の工程は、スライスごとに最終の head で全回帰を 1 回流す（`.agents/skills/osm-workflow/references/flow.md`）。Unity の順番待ちと、終了 stall の時に XML の完成で返す規則も在る（`tools/Harness/README.md`）。11-28 の評価が「足りない」とした期限つきの wrapper は、その後に大半が入っている。runner が新しく見せるのは、マージの後の `develop` の状態と、build の数字の推移の 2 つである。
- **「作者の外」にはならない。** 同じ PC、同じ作者の runner は、第三者の再現の証拠ではない。
- **費用は測っていない。** 分かっているのは、全 EditMode が 857 秒（2026-11-24、2,378 件。今は test が増えている）、content の batch が clean な checkout で 23〜29 分、という過去の観測だけである。毎晩 1 時間前後 Unity を 1 本占め、同じ PC で動く他の作業の Unity と順番と memory を取り合う。作る手間と、落ちた run を読む手間は見積もっていない。

**Build 側（主目的）への効き方。** 3 は再現性の根で、4 は build の数字（所要、成功率、壊れていた時間）の出どころである。2 は content の asset が入る台帳で、session が token を正しく数えていても、上の台帳が数え間違えると正しい手続きで早すぎる返却が起きる。

## 8. 見ていない事

- Unity と test を起動していない。今の全 test が緑かは確かめていない。
- test が誤りを捕まえる力（coverage、mutation）は測っていない。
- 性能。公開できる数字は repo にまだ無く、Streaming の計測の program が進行中である。
- UI 層（MVVM）、VFX、Sound、Input、Camera、ScriptSystem の中身と、その外部との比較。
- 外部資料の多くは担当の読みで、講演は動画を見ていない。「見つからなかった」は、探した範囲の話である。
- static の state が domain reload 無しで実害を出すか。catch の握りつぶしが正しいか。長い method を分けるべきか。どれも数からは言えない。
