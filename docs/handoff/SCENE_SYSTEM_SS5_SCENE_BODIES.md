# SS-5: 実体の出し入れを SceneDirector の外へ出し、定義の循環で落ちないようにする

## 0. メタデータ

- type: `slice`
- status: `D`（判定 C は GO、証拠の監査は PASS。harvest と削除の前）
- branch: `claude/scene-system-ss5`（PR の base は `develop`）
- implementation base commit: `1197963c`
- implementation head commit: `84bd3f0d2f741f97cefe209b5a91dd1ae2278d6a`
- A3 凍結記録（revision 3）: 承認者 owner（root）、2026-12-29、対象 revision 3（この行を含む commit）。根拠: 主担当の会話で、owner が「レビューきて指摘無し。念のためコメント確認して、そのあとで凍結しよ」と指示した。レビューが読んだ版（`5b6d61d8`）との差は、§5.1 の「凍結の直前」の 2 点だけ
- risk: `high`（公開 class の `protected virtual` を消す。実体の返却の経路を移す）
- workflow task: `scene-system-ss5`
- owner: root（依頼者）
- created: 2026-12-29
- expires: 2027-02-28
- harvest to: `unity/Assets/Docs/Architecture/05-scene.md`（§5.1 の file の一覧・§5.4・§5.9）、`06-ui.md` §6.10、`04-app-startup.md`、`11-scene-graph-editor.md` の IK-3、`21-scene-streaming.md`（旧い method 名の 2 か所）、[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9 の SS-5・§8 の表の UISystem と Content の行（§2 の「しない」に合わせる）・§13 の 5、`SCENE_KERNEL_UNVERIFIED_TESTS.md` の測る区間の終わり、`PLAY_CONTENT_RESOLUTION_PROGRAM.md` の `RegisterAlreadyLoadedScenes` の行（どちらも旧い method 名）
- Phase A snapshot: 不要（Git の外の補助 file・期待値 file を使わない）
- Phase B result snapshot / evidence bundle / C' blind bundle: 判定用と監査用の 2 つを、ローカル固定済み（未昇格）。取得案内は、ローカルの取得案内の置き場に在る
- 引継ぎ票:
  - 次の Phase・役割: Phase D（保存・引渡しの確認、harvest、この HANDOFF の削除、マージ、後始末）。進行役が続けて行う
  - 引き継ぐ commit: この票を含む commit

## 1. 目的と対象外

- 目的: Unity の Scene の実体を読み・返す処理を、`SceneDirector` の継承でなく、1 つの差し替えられる部品にする。供給元（Addressables、Content Directory、Editor の複製、既に開いている Scene）を足す・変える時に、Director と寿命の code を開かずに済むようにする。あわせて、Scene の親の定義が循環している時に、process を落とさず、どの定義が循環しているかを開発者に伝える。Scene の寿命の契約と観測の出力は変えない。
- 利用者: OSM の framework の開発者（供給元と test を書く人）と、Scene の定義を作るゲームの開発者。
- 対象外: 寿命の規則（`Kernel/` は 1 行も変えない）、K4、見限りの公開面、ロードの幅、Generate の時の循環の検出（[PR #264](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/264) が持つ）。
- 現況（base で読んだ事実）:
  - 実体の I/O は `SceneDirector.UnityScenes.cs`（173 行）の `protected virtual` 2 つ。override するのは test だけで、`TestableSceneDirector`・`RecordingDirector`・`RootObjectsSceneDirector` の 3 class（`ExposedDirector` は呼ぶだけ）。製品に `SceneDirector` の派生は無い。
  - この 2 つは、引き取った Scene と content の記録を、名前で個体を引き直して（`_projection.FindScope`）書き、読む。呼び手の `SceneStageRunner` は個体（`SceneNode`）を既に持っている。
  - `SceneDirector` の `_uiCommon`・`_assetManagement`・`_sceneVariant`・`_useContentDirectory` は、SampleGame の VFX の Play の test 3 class が、reflection で読んでアプリの Director の複製を作る。同じ手順が 3 か所に写されていて、7 引数の constructor も引数の数で探している。`_uiCommon` は、この test のほかに読む者が無い。test の assembly `SampleGame.Tests` には、Runtime の internal が既に公開されている。
  - `SceneKernelHost.ReadDefinitions` は、`SceneResource.Parent` を再帰して読む。循環が在ると stack overflow で、Unity ごと落ちる。
  - `SceneNode._failures` は、段が失敗するたびに 1 件増える。解放のやり直しが失敗し続けると、個体が片付くまで増え続ける（K3 の「残る入力」の 1）。読むのは、段ごとの最初の例外と、最後の例外だけである。
- UC ごとの利用者の入力: `なし`（実行時の操作は無い。供給元の選択は、今と同じく起動の設定から決まる）

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 寿命の契約と観測の出力を変えずに、実体の出し入れを Director から独立した部品にできるか。
- 進める最低条件:
  - 不変条件:
    - **I1. 閉鎖の前に片付く個体では、`Load` が返した実体がちょうど 1 回返される（失敗した返却のやり直しを除く）。閉鎖の後は `Unload` を始めない（今の契約のまま。直後の `AssetManagement.ReleaseAll` は台帳の印と token だけを片付け、Scene は Play の終了で Unity が解体する。引き取った Scene には誰も触れない）。自分が読んでいない Scene は外さない。** 崩しうる経路: 閉鎖（load の途中と、Ready の後）。読めた後で根の取得が失敗する。引き取った Scene が外で閉じられ、同じ名前の別の Scene が開く。unload が失敗して、やり直す。複製の宣言が在る identity と、payload の無い論理 node（後始末の印が経路で違う）。
    - **I2. 寿命の契約と観測の出力が変わらない。** 崩しうる経路: 段の完了が 1 frame 遅れる（`await` を足す）。content の記録が、Loaded の通知の時点で読めない。例外の型・`SameAs` の同一性が変わる。
    - **I3. 定義に循環が在っても、process は落ちず、壊れた定義の表で動き出さない。** 崩しうる経路: 同じ identity を持つ別の `SceneResource` を挟む循環（object の比較では見つからない。**登録の順によっては、登録済みの名前を飛ばす処理に隠れ、親を辿らないまま動き出す**）。循環した定義だけを飛ばし、残りで動き出す。1 回目の `Add` が途中まで作った表が残り、定義を直した後の `Add` が、番号のずれた中核を作る。
    - 探索した境界: `SceneSystem/` の Director と `KernelHost/` の全部、`AbstractApplicationInitializer` の組み立て、`SceneDirector` を作る・派生する・reflection する全部の test。未確認: 循環の在る実 asset での起動の表示（起動の失敗の経路は、既存の「`Add` が同期に投げる」と同じ）。
  - 成立条件:
    - **S1.** 供給元ごとの読み方と返し方は、`ISceneBodySource` と `ISceneBody` の実装だけに在る。Director・段の実行・`SceneNode` は、供給元の種類で分岐しない（Scene に付く asset の読み口 `SceneContentBinding` に渡す mode と variant は対象外。段の実行が持ち続ける）。`SceneDirector` に `PerformUnitySceneLoad`・`PerformUnitySceneUnload` が無い。
    - **S2.** 循環の在る定義への最初の `Add` が、循環した identity の並びを含む `InvalidOperationException` を同期に投げる。
    - **S3.** やり直しが何度失敗しても、`SceneNode` が持つ例外は、段の種類の数 + 1 を超えない。
- 受け入れ条件:

| ID | 条件 | 検証 |
|---|---|---|
| AC1（I1） | 読めた後で根の取得が失敗すると、要求は元の例外を受け、unload は 1 回。次の `Add` は Ready | 既存 `SceneDirectorContentLoaderTests.FailureAfterTheSceneWasRead_UnloadsItOnce_AndTheNextAddIsReady`（loader・直接の 2 case） |
| AC2（I1） | 引き取った Scene は、その Scene だけが外れる。外で差し替わった同名の Scene は、やり直しでも外さない | 既存 `SceneReleasePathTests` の 3 件 |
| AC3（I1） | 複製・論理 node・宣言の無い identity の、後始末の経路が今と同じ | 既存 `SceneDirectorContentLoaderTests` の `DeclaredSnapshotScene_IsReadThroughTheLoader_AndUnloadedThroughTheRegistry`（宣言在り）、`Record_IsReadableAfterAdd_AndNotAfterUnload_WithTheSameUnloadCalls`（宣言無しを loader で読んだ時の返す回数が、loader なしと同じ）、`LogicalNodeWithoutPayload_*`。PreLoad で失敗・取消した個体は実体を持たないので、`Unload` は呼ばれない: 既存 `DeclaredSnapshotScene_CanceledInPreLoad_*` と、言明を `Is.Empty` に直す 2 件（下の一覧）。**複製の宣言は、同じ名前の Scene が既に開いていても、loader で読む**（順を見る既存の test が無いので足す）: 新規 `DeclaredSnapshotScene_WithTheSameNameOpen_IsReadThroughTheLoader` |
| AC3b（I1） | 論理 node の返し方が今と同じ: 複製の宣言が在れば台帳経由、無ければ何もしない | 新規 `UnitySceneBodySourceTests.LogicalNode_ReturnsTheSameWayAsBefore`（供給元を直接呼び、返った `ISceneBody` の種類を見る） |
| AC4（I1・S1） | 個体は、自分の load が返した実体だけを返す。解放のやり直しも同じ実体に対して行う。**test の中で書いた新しい供給元が、Director・段の実行・`SceneNode` を変えずに通る** | 新規 `SceneBodySourceTests.Unload_GoesToTheBodyOfItsOwnLoad_AlsoOnRetry`（load ごとに別の実体を返す供給元） |
| AC4c（I1） | load の途中で閉じても、Ready の後に閉じても、`Unload` は 0 回 | load の途中: 既存 `SceneDirectorCloseOrderTests.LoadReturningAfterClosure_StartsNoUnload`。Ready の後: 新規 `SceneBodySourceTests.ClosingAfterReady_DoesNotUnloadTheBody` |
| AC4b（I1・I2） | 根の取得の失敗（取消の例外を含む）で、要求は元の例外を受け、同じ実体が 1 回返り、返している間も content の記録が読める | 新規 `SceneBodySourceTests.RootsFailure_ReturnsTheBodyOnce_WithItsRecord`（普通の例外と取消の例外。どちらも `SameAs` で見る） |
| AC5b（I2） | 供給元の load が同期に終わる時、次の段（`OnLoaded`）は frame を待たずに始まる。frame の番号でなく、`Add` が戻った時に `OnLoaded` が済んでいる事で見る | 新規 `SceneBodySourceTests.SynchronousLoad_StartsTheNextStageWithoutWaiting`。base の code の読みでは、`Add` から `OnLoaded` までに frame を待つ所が無い。run での確認は Phase C が初めて行う |
| AC5（I2） | `Assembly` の境界、通知、span、診断の写し、段の順の既存の test が、言明を変えずに通る | namespace `OneStarMaker.Tests.SceneSystem` の全部。言明を変えてよいのは下の一覧だけ |
| AC6（I2） | content の記録は、Ready の後に読め、終わりの後に null。表現・variant の渡し方が同じ | 既存 `SceneDirectorContentLoaderTests` の `Record_*`・`WhiteboxVariant_*`・`FullOrEmptyVariant_*`、`SceneVariantForwardingTests` |
| AC7（I3・S2） | 循環（自分が親、2 つ、3 つ、同じ identity の別 object を挟む）で、`Add` が `InvalidOperationException` を投げ、message に循環した identity が全部入る。**2 回目の `Add` も、循環に入っていない名前への `Add` も、同じ型で、message に同じ循環を持つ例外を投げる**（読み直すので、例外の object は別でよい）。定義を直した後の、循環に居た名前への `Add` は Ready になり、**その個体の `Identity` は求めた名前と同じ** | 新規 `SceneDefinitionCycleTests`。定義の表の先頭に、循環に入らない `Solo` を置く。別 object の case は、object としては閉じない鎖にし（`A1 → B → A2`、A2 は A1 と同じ identity で親が無く、表に載せない）、**表の順を `Solo, A1, B` と `Solo, B, A1` の 2 通り**で見る。循環しない同じ identity の別 object（表の `A1` と、`B` の親の A2。どちらも親が無い）は、今と同じく拒まない |
| AC8（S3） | 同じ段で 3 回失敗すると、`FailureOf(段)` は 1 回目、`LastFailure` は 3 回目。違う段を挟んでも同じ | 新規 `SceneNodeFailureTests`。件数の上限は構造レビューで見る |
| AC9（S1） | `SceneDirector` の複製を作る VFX の Play の test が、共通の helper を通り、今と同じ言明で通る | `VfxScenePlayTests`・`LocalVfxEventPlayTests`・`SeasonMajorEventPlayTests`。Ignore は合格に数えない |
| AC10（S1） | `git grep PerformUnityScene -- 'unity/**/*.cs'` が 0 件（comment の言及も新しい名前へ直す）。`SceneSystem/` の中で、`UnitySceneBodySource.cs` の外に、Scene を読み・外す呼び出しが無い | 静的な検査。後半は、表の下の command が 0 件（base では、消す file の 6 行だけが当たる）。`SceneSystem/` の外の呼び出し（起動の UI の Scene、loader の中）は範囲に入れない |
| AC11（S1） | Player の構成で、Runtime の script が compile できる | `-Filter` の run とは別に 1 回。§5 の「Player の構成の compile」 |

  - AC10 の後半の command:

    ```bash
    git grep -nE 'LoadSceneAsync\(|LoadContentSceneAsync\(|UnloadSceneAsync\(|UnitySceneUnload\.|SceneManager\.(LoadScene|GetScene)' -- unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem ':!unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/UnitySceneBodySource.cs'
    ```

  - AC5 で変えてよい言明: `SceneTelemetryAssemblyBoundaryTests` の許可表の `SceneDirector..ctor/9` の引数の数と、走査する型の一覧（`UnitySceneBodySource` と実体の型を**足す**。足さないと、I/O が検査の外へ黙って出る）。`SceneFailedAfterLoadException` を投げる test 2 か所は、偽の供給元の「根の取得の失敗」の口に替える。`SceneDirectorConcurrentAddSceneTests` の message の中の旧い method 名。ここまでは、確かめる中身が同じである。`DeclaredSnapshotScene_FailedInPreLoad_*` と `UndeclaredScene_KeepsTheExistingCleanupFlag` の `Unloads.All(...)` は、列が空で何も確かめていないので、`Is.Empty` へ強める（後者の名前は、確かめる事に合わせて変える）。
  - AC7 の不合格例: 1 回目は循環の例外、`Add("Solo")` は Ready になる。
- ここでは答えない問いと所有する後続:
  - 供給元を足す事そのもの: 必要になったスライス。
  - 解放を遅らせる・実体を持ち続ける: K4（利用者が現れた時）。
- 作らないと決めた物（program の SS-5 の残りの一覧から外す。担当の技術判断で、理由は次のとおり）:

| 残りの一覧の項目 | 決定 | 理由 |
|---|---|---|
| `UICommon` を port に替える | しない | 実装が 1 つで、差し替える test も無い。`SceneStageRunner` が呼ぶのは `AddUIView`・`RemoveUIView` の 2 つだけで、失敗は `UIView` の側で起こせる。UI の側に 2 つ目の実装が出た時に、その 2 つを切り出せば足りる |
| 遷移の層の組み立てを Director の外へ出す | しない | 由来は「寿命の調停と遷移を分ける」事だった。K2c で寿命の調停は `SceneKernelHost` へ移り、Director は入口と組み立てになった。遷移は `IScenes`（= Director）を要し、Director は `SceneBase` へ遷移を注入するので、外へ出すと 2 段の結線と「未結線」の状態が増える |
| content の記録の読み口を interface へ出す | しない | 読むのは Editor の検証 probe 1 つで、具象を既に持っている |
| `WaitService` を取り消した待ち手が残る | しない | 残るのは個体が公開か終わりに着くまでで、上限が在る |
| `NecessaryAlways` の子の解放の失敗が、親の再 Add を止める | 済み | K3 の `RetryRelease` が回復の口になった（§05 §5.14 の残る制約に記載済み） |
| 遷移の memory の警告の文 `after SwitchScene` | しない | 観測の出力なので変えない |
| 遷移の span と memory の警告の発行を、観測へ寄せる（SS-4 の入力の 3） | しない | 発行元は遷移の層 1 つで、項目を変える予定も無い。観測の項目を変えるスライスが、変える時に寄せる |
| IL の検査器が `Type.InvokeMember` を拾わない（SS-4 の入力の 4） | しない | 製品の code に使う所が無く、Scene の実体とも関係しない |
| 旧い入口の名前が残る test の comment 3 か所 | する | 文だけ。最後の残りなので、ここで閉じる |

- スライス分割の判断: 分けない。契機は「独立した変更理由の混在」（実体の出し入れと、定義の読み）。循環の検査と例外の保持は、それぞれ 1 つの method の変更で、同じ組み立ての test を使う。分けると、`high` の工程を 2 回通す費用が、変更の大きさに見合わない。それぞれの AC と patch は独立に判定できる。
- 判定定義: AC1〜AC11（枝番を含む）が全部成立し、§5 の patch が全部、名指しの test を赤にし、S3 の件数の上限を構造レビューが code で確かめた記録が在れば GO（AC8 の test は上限の無い実装でも通るので、S3 を支えるのは構造レビューである）。1 つでも欠ければ NO-GO。
- 停止規則: 上を満たせば終了する。新しい不確実性は後続へ送る。
- A3 後の例外承認: `なし`
- 決定記録: `なし`
- 本文へ転記した実装制約: `UnityEngine.Object` に `?.`・`??`・`is null` を使わない。新しい `.cs` の先頭に `#nullable enable`。Unity 側で `record` を使わない。`.meta` を一緒に commit する。asmdef・`InternalsVisibleTo` は変えない。
- 未決事項: `なし`

### 2.1 設計

```csharp
/// Scene の実体を読む所。個体も Director も知らず、状態を持たない。
internal interface ISceneBodySource
{
    /// 例外で抜けたら、実体は段の実行へ渡っていない。段の実行は Unload を呼ばない。取得の途中の失敗の後始末は、
    /// 取得した側（loader と AssetManagement）が今のまま持つ（その unload も失敗すれば、Scene は残り、log に出る）。
    /// 閉鎖の後に戻った load の例外の型は約束しない（誰も受け取らない。Add の待ち手は、閉鎖の時に決着している）。
    /// Scene を取得した後に失敗しうる処理は、ここに書かず、実体を返してから GetRoots で行う。供給元の中に unload を足さない
    /// （兄弟の片付けの順と、閉鎖の後に何も始めない約束を、中核が守るため）。
    UniTask<ISceneBody> Load(string identity, SceneResource resource, int priority);
}

/// 読めた実体 1 つ。返し方は自分が知る。
internal interface ISceneBody
{
    ContentLoadRecord? Record { get; }   // loader で読んだ時だけ
    GameObject[] GetRoots();
    /// 失敗したら例外。やり直しで、もう一度呼ばれうる。閉鎖の後は呼ばれない。
    /// AssetManagement.ReleaseAll が台帳の印と token を片付け、Scene は Play の終了で Unity が解体する。
    /// 台帳の外に返す物を持つ供給元は、閉鎖の時の返し方を自分で決める必要がある。
    UniTask Unload();
}
```

- **製品の実装は `UnitySceneBodySource`。** 今の load の分岐を、順を変えずに移す（宣言済みの複製 → 開いている Scene → 空の payload → loader → directory / Addressables）。持つのは `IAssetManagement`・variant・content directory の有無・loader・fallback の表現。実体は 3 種類で、台帳経由（`IAssetManagement.UnloadSceneAsync`）、引き取った Scene（控えた `Scene` だけを外す）、論理 node（何もしない）。複製の宣言が在る論理 node は、今と同じく台帳経由にする。
- **根の取得は、段の実行が load の後に別に呼ぶ。** load が戻った時点で実体を `SceneNode.Body` に置き、続く `GetRoots` の失敗は、種類を問わず（取消の例外も）「確保した後の失敗」にする。供給元の作者が例外を包む必要は無く、`SceneFailedAfterLoadException` は消える。間に `await` を足さない。`GetRoots` の例外はその場で捕まえて個体に置く（async method の外へ出すと、UniTask が取消の例外を作り直し、元の例外でなくなる）。
- **`SceneNode` は `Body` を 1 つ持つ**（`BackendSceneLoaded`・`AdoptedScene`・`ContentRecord` の 3 欄を置き換える）。書くのは `SceneStageRunner` だけ。unload が終わっても失敗しても消さない（やり直しと、記録の照会が使う）。`GetContentLoadRecord` の振る舞いは変わらない。
- **constructor。** 公開の 6 引数は変えない。internal は、起動の配線が使う 9 引数（最後の 2 つに既定値。7 引数の形を兼ねる）と、`ISceneBodySource` を直接受ける 8 引数の 2 つにする。loader と mode の組の検査は `UnitySceneBodySource` へ移す（例外の型は同じ `ArgumentException`）。Director の欄 `_uiCommon`・`_assetManagement`・`_sceneVariant`・`_useContentDirectory`・`_contentLoader`・`_contentFallbackRepresentation` は消す。
- **口は `internal` にする。** ゲームが供給元を差し替える使い方は無い。`protected virtual` 2 つは公開面から消える（互換の口は残さない。製品に派生が無い）。
- **循環。** `ReadDefinitions` は local の表に作り、中核の生成まで成功した時だけ欄へ置く。失敗は覚えず、次の `Add` が読み直す。**循環の検査は、表を作る処理から分け、先に全部済ませる。** 登録された `SceneResource` の 1 つずつから親の鎖を最後まで辿り、鎖の中に同じ identity（ordinal）がもう一度出たら投げる。登録済みの名前かどうかでは飛ばさない（飛ばすと、`B` を先に読んだ時に `A1 → B → A2` を見落とす）。親へは再帰せず、loop で辿る。循環が 1 つでも在れば、全部の `Add` を拒む（一部だけで動かすと、「定義が壊れていて使えない名前」という新しい状態と拒否の理由が要る。今は、process が落ちるか、同じ identity の別 object の片方の親が黙って捨てられるかで、どちらも定義の誤りである）。message は `A → B → A` の形で、循環の部分だけを書く。
- **例外の保持。** 段ごとの最初の 1 件と、最後の 1 件だけを持つ。

## 3. 責務マップ

| file（`SceneSystem/` の下） | 責務 | 変更する理由 | 所有者・寿命 | 依存 | test の境界 | 行数（今 → 予想） |
|---|---|---|---|---|---|---|
| `KernelHost/ISceneBodySource.cs`（新） | 実体を読む口と、読めた実体の口 | 段の実行が実体に求める事が変わる | 供給元は Director、実体は個体（`SceneNode`） | `SceneResource`、Unity の型 | 偽の実装 | 0 → 約 55 |
| `KernelHost/UnitySceneBodySource.cs`（新） | 供給元を選んで Scene を読み、読んだ所へ返す（Unity の I/O） | 供給元の追加・変更 | Director と同じ。状態を持たない（実体 3 種は個体と同じ） | `IAssetManagement`、content の loader、`SceneManager` | Director なしで直接呼ぶ（`SceneVariantForwardingTests`） | 0 → 約 200 |
| `SceneDirector.UnityScenes.cs` | 消す | — | — | — | — | 173 → 0 |
| `SceneDirector.cs` | 公開の入口・組み立て・照会 | 公開面と組み立て | App | 上の口 | 既存 | 267 → 約 235 |
| `KernelHost/SceneStageRunner.cs` | 段の実行 | 段の中身 | Director と同じ | delegate 2 つを `ISceneBodySource` に替える | 既存と `SceneBodySourceTests` | 336 → 約 325 |
| `KernelHost/SceneNode.cs` | 個体に付く値 | 持つ値が変わる | 個体 | — | `SceneNodeFailureTests` | 166 → 約 160 |
| `KernelHost/SceneKernelHost.cs` | 中核の入口と出口。定義を読む | 中核との受け渡し | Director と同じ | — | `SceneDefinitionCycleTests` | 437 → 約 460 |

- 新しい folder・asmdef・公開 API は無い。`KernelHost/` に置くのは、呼ぶのが段の実行だけで、個体の値（`SceneNode`）と一緒に変わるためである。
- 500 行・50% の警報は出ない。

## 4. 実装計画

- 順序:
  1. 循環の検査と、例外の保持（独立。test を先に足す）。
  2. `ISceneBodySource`・`UnitySceneBodySource` を足し、段の実行と `SceneNode` を替え、Director の 2 method と欄を消す。
  3. test の double を移す。`TestableSceneDirector` は、公開の口（gate・回数・`RootObjectsFactory`・`UnitySceneUnloadAction`）を保ち、中で偽の供給元を base へ渡す。`RootObjectsFactory` の例外は、今と同じ「読む前の失敗」とし、「根の取得の失敗」を起こす口を 1 つ足す。使う 28 file のうち変えるのは、その口へ移す 2 file だけ。`RecordingDirector` は実物を包む供給元（`Unloads` の真偽は、実体の種類が台帳経由かで作り、既存の言明を変えない）、`ExposedDirector` は `UnitySceneBodySource` の直接の呼び出し（`Constructor_NullVariant_Throws` は Director の検査のまま残す）、`RootObjectsSceneDirector` は `TestableSceneDirector` の `RootObjectsFactory` に替える。
  4. VFX の Play の test 3 class の複製の手順を、`SampleGame/Tests/Rendering/Vfx/` の helper 1 つにまとめる。constructor は型付きで呼ぶ。アプリの値（`UICommon`・asset・variant・mode・ローディング表示）は、今持っている所（`SceneStageRunner`・`SceneTransitions`）の欄から helper だけが reflection で読み、欄が無ければその名前を挙げて失敗する。鎖は `SceneDirector._kernelHost` → `SceneKernelHost._stages` → `SceneStageRunner._uiCommon`・`_assets`・`_injection` と、`SceneDirector._transitions` → `SceneTransitions._loadingDisplay`。test が内部の欄名に依るのは今と同じで、依る所が 3 file から 1 file になる。製品に使い手の無い公開の口や欄を Director に足すより、この結合を選ぶ。
  5. comment 3 か所と、code の comment の旧い method 名（`AbstractApplicationInitializer`・`VerifyPlayLauncher`・SampleGame の test を含む）。文書は Phase D で harvest する（§0）。
- Phase A へ差し戻す条件: `Kernel/` か既存の test の言明（AC5 の一覧の外）を変えないと成り立たない。段の実行か `SceneNode` が、実体の種類を知る必要が出る。asmdef・`InternalsVisibleTo` を変える必要が出る。
- 対象外を維持する方法: `git diff --stat <base> -- unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel` が空。

## 5. テストとレビュー計画

- 起点 `-Filter`: `OneStarMaker\.Tests\.SceneSystem`
- 判定必須テスト: 次の 2 本を各 1 回。
  1. `OneStarMaker\.Tests\.(SceneSystem|Bootstrap|Streaming)|SampleGame\.Tests\.(Scene|Streaming)|VfxSystemSceneDirectorTests|AssetRetentionTests|InputManagerTests|GameSceneLoggingTests`（AC1〜AC8。後ろの 4 class は、作り直す test の double と共通の基底を使う）
  2. `(VfxScenePlayTests|LocalVfxEventPlayTests|SeasonMajorEventPlayTests|DirectoryCellReleaseRetryTests|EditorSnapshotCandidateIntegrationTests)`、`-WithGraphics`（AC9 と、9 引数の constructor を使う SampleGame の test）
- offline .NET の証拠の出所: `なし`（`Kernel/` を変えないので、中核の検査は受け入れ条件にしない。CI では流れる）
- 15 分以上の実行: 限定 run 1 は、K2c の同じ範囲の 1,856 件の実績に近い規模で、上限 30 分・1 回。ほかは 15 分未満の見込み。60 分以上の単位は無い。
- 誤った実装の patch（patch の run の filter は、名指しの test の class）:

| patch | 言明（入れる誤り） | AC | 赤になる test |
|---|---|---|---|
| P1 | `GetRoots` の失敗を「確保した後の失敗」にせず、一般の失敗として返す | AC1・AC4b | `FailureAfterTheSceneWasRead_*`、`RootsFailure_ReturnsTheBodyOnce_WithItsRecord` |
| P2 | 引き取った Scene を、控えた物でなく名前で引き直して外す | AC2 | `SceneManagerScene_ReplacedOutside_IsNotUnloadedByTheRetry` |
| P3 | unload を始める時に `SceneNode.Body` を空にする | AC4 | `Unload_GoesToTheBodyOfItsOwnLoad_AlsoOnRetry` |
| P4 | 複製の宣言を、開いている Scene の再利用より後に見る | AC3 | `DeclaredSnapshotScene_WithTheSameNameOpen_IsReadThroughTheLoader` |
| P5 | 台帳経由の実体に、loader の記録を入れない | AC6 | `Record_IsReadableAfterAdd_AndNotAfterUnload_WithTheSameUnloadCalls` |
| P6 | `UnitySceneBodySource` の Addressables の分岐で、variant を空文字にする | AC6 | `SceneVariantForwardingTests.Load_ForwardsExactVariantAndPreservesDefaultFallback` の `Whitebox` |
| P7 | 循環の検査を先に全部済ませず、登録の 1 つごとに、その直前で行う。名前と `SceneResource` の表は、local でなく欄へ直接作る。番号は、今の code と同じく local の定義の件数で振る（循環の検出は残す） | AC7 | `SceneDefinitionCycleTests` の、自分が親の case（`Solo, A`）で、定義を直した後の個体の `Identity`（番号がずれ、`Solo` の個体が Ready になる） |
| P8 | 循環を、identity でなく object の同一性で比べる | AC7 | `SceneDefinitionCycleTests` の、同じ identity の別 object の case |
| P9 | `FailureOf` が最後の例外を返す | AC8 | `SceneNodeFailureTests` |
| P10 | `LastFailure` が最初の例外を返す | AC8 | `SceneNodeFailureTests` |
| P11 | 循環した定義だけを飛ばし、残りで中核を作る | AC7 | `SceneDefinitionCycleTests` の `Solo` への `Add` |
| P14 | 循環の検査を表を作る処理の中で行い、登録済みの名前は親を辿らずに飛ばす | AC7 | `SceneDefinitionCycleTests` の、`Solo, B, A1` の順の case |
| P12 | load と `GetRoots` の間に 1 frame 待つ | AC5b | `SynchronousLoad_StartsTheNextStageWithoutWaiting` |
| P13 | 複製の宣言が在る論理 node を、何もしない実体にする | AC3b | `LogicalNode_ReturnsTheSameWayAsBefore` |

  循環の検出を丸ごと外す patch は作らない。Unity が stack overflow で落ち、赤の記録が取れない。P7・P8・P11・P14 は、検出を残したまま守りの 1 つずつを外す。
- AC3 の新しい test は、同名の Scene を Single で開く既存の型を使うので、基底の `UICommon` を作り直す。保存していない Scene が開いていると Ignore になり、それは合格に数えない。
- 構造レビューで必ず見る物: S3 の件数の上限。引き取った Scene を、根を読む前に実体へ入れている事（引き取った Scene の根の失敗を起こす口は無い）。供給元の種類の分岐が、`UnitySceneBodySource` の外に無い事。製品の組み立てが、同じ mode と variant を供給元と `SceneContentBinding` の両方へ渡している事（供給元を直接受ける constructor は test 用で、組の検査を持たない）。`#if UNITY_EDITOR` の分岐の外の順が base と同じ事。
- 全回帰ゲート: `流さない`
- 操作・実行時・目視条件の検証経路: `なし`（全部 test と静的な検査で閉じる。Player の飛行は求めない。実体の I/O の呼び先と順を変えず、AC1〜AC6 が見る）
- 高コスト証拠: `なし`
- Player の構成の compile（AC11）: GO 候補 head で 1 回。Editor から `UnityEditor.Build.Player.PlayerBuildInterface.CompilePlayerScripts` を、`ScriptCompilationSettings` の `target` は `StandaloneWindows64`、`group` は `Standalone`、option なしで呼び、出力は `unity/Temp/` の下の、呼ぶ前に無い folder に置く。合格は、返った assembly の一覧と出力の folder の両方に `OneStarMaker.Runtime.dll` が在り、その呼び出しの間の Editor の log に `error CS` が 0 件である事。Build はしない。見込み 10 分以内（未測定）。複製の宣言の分岐（`#if UNITY_EDITOR`）が Editor の外で壊れていない事を見る。分岐の外の順が base と同じ事は、構造レビューが見る。この口が使えなければ、別の手段へ替えずに Phase A へ戻す
- 判定 C の照合 script の方式: `なし`
- 機械検査: `pwsh tools/docs-audit.ps1`、contract-audit、AC10 の grep、`Kernel/` の差分が空
- A0/A1 主担当・モデル・ベンダー: Claude Opus 5.6（Anthropic）
- 独立レビュー・証拠の監査の担当: 未定（A・B・C と別の session。使えれば別系列）
- 独立性の推奨を満たせない場合の記録: A2 は同じ系列の別の文脈で行う。共通の盲点がありうる

### 5.1 A2 の独立レビューと A3 の採否

2026-12-29。base `1197963c` と A1 初稿の copy を固定し、互いの所見を見せずに 3 本（どれも Claude Opus 5.6 の別の文脈。同じ系列なので、共通の盲点がありうる）。

- 目的レビューの入力（§1 の目的と利用者の原文）の sha256: `977bc41f05961da69267f01953b2c51ca6a87c629adf72880601ebb74b3e5009`。代替構成のレビューは A0 だけを読んだ（copy の sha256 `c64b9c75514a2f1311c071621e27776599eb3e936446dee6e9fa2636fa1894a0`）。
- 契約とアーキテクチャのレビューが読んだ A1 初稿の copy: `45e8e0e6142c20a42eb272f3a3af19984c90882fedcb3f5b87f2bbcd6eaae942`。設計を変えた後の再確認が読んだ copy: `1b903b651fdad3e29dd86b4cc613b149276b2a9afb110c05b62df3a58b4ebc59`。この再確認には、契約と patch の成否だけを頼み、アーキテクチャゲートは頼んでいない。

| 出所 | 指摘 | 採否 |
|---|---|---|
| 契約 B1（阻害） | P7 は、循環の検出が残る限り 2 回目の `Add` では赤にならない | 採用。「定義を直した後の `Add`」を AC7 に足し、P7 の赤の場所をそこへ移した。飛ばして続ける誤りは P11 |
| 契約 B2（阻害） | P8 は、fixture の鎖の閉じ方で緑になる | 採用。AC7 に鎖の形を書いた |
| 契約 N1 | telemetry の境界の検査から、I/O が黙って外れる | 採用。走査する型を足す |
| 契約 N2・N3 | 後始末の種類と、読めた後の失敗で運ぶ値を見る test が無い | 採用。AC3b・AC4b・P13。引き取った Scene の根の失敗は構造レビュー |
| 契約 N4・N5・N7・N9 | filter の漏れ、P6 の場所、文書と message の漏れ、Ignore | 採用 |
| 契約 N6 | SS-4 の入力の 3・4 の扱いが無い | 採用（§2 の表に「しない」と理由） |
| 契約 N8 | 1 frame の遅れを見る test が無い | 採用。AC5b・P12 |
| 契約の再確認（設計を変えた後の統合案） | I1・I2 を破る順序は見つからない。阻害 1: P7 は「Ready になる」だけでは緑（番号がずれ、別の名前の個体が Ready になる）。ほかに、取消の例外の作り直し、AC5b の測り方、`RecordingDirector` の真偽の作り方 | 全部採用。AC7・AC4b・AC5b・P7・§2.1・§4 |
| 代替構成 1 | 読めた実体が返し方を持ち、根の取得を load から分ける | **採用（設計を変えた）。** 初稿の値 `SceneBody` は、返し方が増えるたびに共通の値と段の実行を開く。目的の「供給元の追加で開かない」に反する |
| 代替構成 2 | 起動の値を `SceneDirectorSetup` にまとめ、Director が持つ | 不採用。後から読むのは test だけで、製品に使い手の無い型と欄が増える |
| 代替構成 3 | 残りの一覧の UI・遷移・記録の読み口は作らない。循環は全部の `Add` を拒む | 初稿と一致 |
| 目的 1-8 | 循環の失敗を、無関係な Scene に及ぼさない | 不採用。§2.1 の「循環」の理由 |
| 目的 1-5 | 供給元が守る約束を明文化し、どの供給元も同じ test で確かめられるようにする | 約束は口の comment に書く。共通の test の一式は作らない（製品の供給元は 1 つ） |
| 目的 2 | 供給元の選択・自動の切り替え・登録・継承の併存・循環の修復を作らない | 初稿と一致 |

#### 外部計画レビュー 1 巡目（head `faec2081`。Anthropic の別 session）

11 件とも code と合い、全部採用した。

| # | 指摘 | 反映 |
|---|---|---|
| 1（要修正） | I1 の「ちょうど 1 回」が、閉鎖の経路で成り立たない | I1、AC4c、口の comment |
| 2（要修正） | AC10 の後半に検査が無く、文字どおりには偽 | 範囲と command を書いた。提案より狭め、例外は `UnitySceneBodySource.cs` だけにした |
| 3 | AC3 の test 2 件が、空の列への `All` で何も見ていない | 言明を `Is.Empty` へ強める。A2 の N2 でも指摘されていて、採用と書きながら反映が漏れていた |
| 4 | Player の構成の compile を誰も見ない | AC11 |
| 5 | S1 に `SceneContentBinding` を含めるか | 対象外と書き、組の一致は構造レビュー |
| 6 | 供給元に、load の中での unload を勧める読みになる | 口の comment |
| 7・8・9・10・11 | 「同じ例外」の意味、S3 の判定、reflection の鎖、harvest 先、入力版の記録 | AC7、判定定義、§4、§0、§5.1 |

#### 反映の後の確認（revision 2 の copy `fbae69543d6f13e777254be4b51d8c442830b56c6887e0a9a3df91eda180d39b`。Anthropic の別の文脈）

設計を変えた後に見ていなかったアーキテクチャゲートと、上の 11 件の反映を見た。ゲートは適合、阻害 0。非阻害 5 件は全部採用した: 判定定義に AC11 が入っていなかった、閉鎖の後に残る物の記述が `ReleaseAll` の code と違った、load の約束の例外、AC11 の手順の不足、AC10 の pattern の漏れ。

#### 外部計画レビュー 2 巡目（head `f56532fd`。OpenAI Codex の別 session）

1 巡目の要修正 2 件は解消と確認された。新しい指摘 3 件は code と合い、全部採用した。

| 指摘 | 反映 |
|---|---|
| I3: 表の順が `B` 先だと、同じ identity の別 object を挟む循環が、登録済みの判定に隠れる | §2.1 の循環の検査を、表を作る処理から分けた。AC7 に 2 つの順、P14 を追加。P7 は、検査が先に済むと赤にならないので、言明を改めた |
| `Load` が例外で抜けた時に、Scene が残らない事までは保証できない（複製の照合の失敗の後の unload も失敗する経路） | 約束を「実体は段の実行へ渡っていない」に改め、I1 も `Load` が返した実体に限った |
| 閉鎖の後に戻った load の例外の型は 1 つでない（directory の受付の停止など） | 型を約束しないと書いた。提案（世代の検査の時だけ型を書く）より弱いが、受け取る者が居ないので要らない |

影響する観点は AC7 の答えだけなので、レビューを重ねず、定義を読む処理の小さな model で確かめた（Unity は使っていない）。循環の 5 つの形（自分が親、2 つ、3 つ、別 object の 2 つの順）で、計画の実装は全部の言明を満たし、P7・P8・P11・P14 はそれぞれ 1 つ以上の形で言明に反した。P14 が反するのは `Solo, B, A1` の順だけである。循環しない別 object は拒まなかった。

#### 外部計画レビュー 3 巡目（head `5b6d61d8`。2 巡目と同じ session）と、凍結の直前

前回の 3 件は解消し、凍結を妨げる指摘は無かった。凍結の直前に、設計と合否を変えない 2 点を直した。

- 3 巡目の非阻害の提案: P7 を赤にする case を「自分が親」と名指しした（`B` が先の順では、個体の `Identity` を見る前に失敗する）。P14 の case は、名指し済みだった。
- 主担当の点検: AC5b が、Phase B で流せない Unity の test の run を B に求めていた。base の code を読み、今の時点を確かめて本文に書いた。

## 6. Phase B 実装結果

- 実装: §4 の 1〜5 を、計画の設計のまま入れた。差し戻し条件に当たる事は無かった。
  - 循環の検査は `SceneKernelHost.ThrowIfParentsFormCycle`、例外の保持は `SceneNode.StoreFailure`。
  - 根の取得は `SceneStageRunner.TakeRoots` が load の直後に呼び、例外をその場で個体に控える。
  - VFX の Play の test の共通 helper は `SampleGame/Tests/Rendering/Vfx/AppSceneSetup.cs`。
- HANDOFF との差（どれも B 適応。条件と設計は変えていない）:
  - 行数が予想を超えた file: `SceneKernelHost.cs` は 486 行（予想 約 460。検査とその理由の comment の分。500 行の警報の手前）、`SceneDirector.cs` は 246 行（予想 約 235）。ほかは予想との差が 2 行以内か、予想より少ない。
  - 旧い入口の名前が残る test の comment は、3 か所のうち 2 か所（`SessionSeasonControllerTests`・`SceneDirectorSceneScopedAssetLoadTests`）を直した。残りの `SeasonMajorEventPlayTests` は、base より前に `e1f1d1f1` で直っていた。
  - `docs/README.md` の SS-5 の行から Phase の記述を外し、状態は本文 §0 だけが持つ形にした。
- 確認した事:
  - Unity Editor 6000.6.9f1 で開き、compile の失敗が無い事（`error CS` 0 件、`EditorUtility.scriptCompilationFailed` が偽、新しい型が test の assembly から引ける）。
  - contract-audit は違反 0、docs-audit は error 0。AC10 の 2 つの検索は 0 件。`Kernel/`、asmdef、`AssemblyInfo.cs` の base との差分は空。
- 未実行（Phase C が行う）: Unity の test（新しい test を含め、1 件も動かしていない）、P1〜P14 の run、AC11。
- implementation head commit: §0 の欄のとおり
- Phase B 担当・モデル・ベンダー: Claude Opus 5.6（Anthropic）

### 動作確認

対象なし（§5 の「操作・実行時・目視条件の検証経路」が `なし`）。

## 7. Phase C

### 発見 C

- 結果: 阻害 0。読んだ head は `8e4aabad`（implementation head は `84bd3f0d`）。GO 判定はしていない。
- 起点 filter `OneStarMaker\.Tests\.SceneSystem` を 1 回: step は `passed`・exit 0、1023 件が全部 Passed（skip・Inconclusive は 0）、自然終了、約 2 分。新しい 4 class は全部在って Passed。
- 構造レビュー: §5 の「必ず見る物」は全部適合。
  - **S3**: 例外を持つ欄は `SceneNode._firstFailures` と `LastFailure` だけで、書くのは `StoreFailure` だけ。同じ段の 2 件目は `FailureOf(stage) == null` の検査で入らず、`LastFailure` は代入なので、件数は「段の種類の数 + 1」（11 + 1）を超えない。
  - 引き取った Scene は、根を読む前に実体へ入る。供給元の種類の分岐は `UnitySceneBodySource.cs` の外に無い。同じ mode と variant が、供給元と `SceneContentBinding` の両方へ渡る。`#if UNITY_EDITOR` の外の順、`await` の段数、例外の扱いは base と同じ。
  - AC5 の一覧の外で変わった test の言明は無い。
- patch の言明の読み: P1〜P14 の全部で、名指しの test が赤になる経路を読めた。P11 は、循環した名前への `Add` が循環の例外を投げたままの形で書くと、言明どおり `Solo` への `Add` で赤になる。
- 機械検査: contract-audit は 0 件、docs-audit は error 0。AC10 の 2 つの検索は 0 件。`Kernel/`・asmdef・`AssemblyInfo.cs` の差分は空。
- 後続の入力（阻害ではない）:
  - 登録された `A1` の親が表に無い `B'`、登録された `B2` の親が表に無い `A'` で、`B'` と `A'` に親が無い定義は、検査を通る。1 つの鎖の中に同じ identity は 2 度出ないので、§2.1 の循環に当たらず、process も落ちない（base も同じ）。同じ identity の別 object を拒むかは、Generate の検査（PR #264）の問いとする。
  - `SceneKernelHost.cs` は 486 行で、500 行の警報に近い。次に触るスライスが、定義を読む処理を分けるかを決める。
  - test の名前 `DeclaredSnapshotScene_FailedInPreLoad_IsCleanedUpThroughTheRegistryOnly` は、強めた言明（unload が 0 回）と合わない。次に触る時に直す。
- 担当・モデル: Claude Opus 5.6（Anthropic）。実装と同じ系列の別の文脈で、共通の盲点がありうる。

### 外部実装レビュー

- 読んだ head `8e4aabad`。阻害 0、提案 1: AC3b の test が、宣言の在る論理 node で台帳の unload が呼ばれた事まで直接には見ていない。
- 採否: 今は足さない。凍結した AC3b の検証は「返った実体の種類」で、`RegistryBody.Unload` は分岐なしに `UnloadSceneAsync` を呼ぶ 1 行である事を code で確かめた。この method に分岐を足すスライスが、呼び出しを見る test も足す。

### 判定 C

- 結果: **GO**。AC1〜AC11（枝番を含む）が全部成立し、P1〜P14 が全部、名指しの test を赤にし、S3 の件数の上限を code で確かめた。
- 証拠を取った head: `28e4c655`（implementation head `84bd3f0d` との差は HANDOFF だけ）。
- 判定必須テスト（各 1 回、どちらも自然終了）:
  - 1 本目（描画なし）: step は `failed`・exit 1。1565 件のうち Passed 1564、Failed 1、skip・Inconclusive 0。約 2.7 分。
  - 2 本目（`-WithGraphics`）: step は `passed`・exit 0。20 件が全部 Passed、skip・Inconclusive 0。約 3.9 分。
- 受容した失敗 1 件: `StreamingPolicyByteTests.S92ByteExperiment`。`[Explicit]` の測定で、凍結した filter の `Streaming` に当たって走り、描画が無いので最初の前提の検査で落ちた。`flow.md` の「既知の失敗の受容」の 4 条件を満たす。
  1. 受け入れ条件の test でなく、製品の code に着く前に落ちる。
  2. base の checkout で、同じ描画なしの条件で 1 回流し、message と stack が一致した（計画に無い追加の run）。
  3. 単独でも同じ所で落ちるので、順序や共有状態の影響ではない。
  4. 既知の課題は `SCENE_KERNEL_UNVERIFIED_TESTS.md` の §5 で名指し済み。
- 誤った実装の patch: 14 本とも、名指しの test が全部赤。compile error は 0、run ごとに tree が戻った事を記録した。作り直した patch は無い。P12 は、名指しでない `Unload_GoesToTheBodyOfItsOwnLoad_AlsoOnRetry` も patch の下で timeout になった。
- AC11: 凍結した引数で 1 回。返った assembly 88 個と出力の folder が一致し、両方に `OneStarMaker.Runtime.dll` が在り、`error CS` は 0 件。compile は 33.6 秒。
- 機械検査: contract-audit は 0 件、docs-audit は error 0。AC10 の 2 つの検索は 0 件。`Kernel/`・asmdef・`AssemblyInfo.cs` の差分は空。
- 検証の後の head の変更と再利用: `なし`
- 後続の入力: 描画なしの run の filter が `Streaming` を含むと、上の `S92ByteExperiment` で step が必ず `failed` になる。次に filter を凍結する計画は、これを避ける。
- 監査の後の追加の run（非阻害の指摘 1 件への対応。凍結した条件と合否は変えない）: 判定必須テスト 1 の filter の `GameSceneLoggingTests` は file の名前で、中の class（`GameSceneFactoryTests`・`GameSceneCommandTests`）が流れていなかった。`GameSceneCommandTests` は作り直した `TestableSceneDirector` を使うので、判定の担当が head `89385f1d` で 2 class を 1 回流した（描画なし）。step は `passed`・exit 0、29 件が全部 Passed、自然終了、約 1 分。test の double・共通の基底・`SceneDirector` の constructor を使う class を検索して 2 本の XML と突き合わせ、ほかの漏れは無い。Unity の test の run は、これを含めて 18 回
- 見ていない範囲: Player の build・起動。引き取った Scene の根の取得の失敗（計画どおり、code の読みだけ）。
- Unity の test の run は 17 回（必須 2、patch 14、base の追加 1）、合計約 25 分。ほかに AC11 の Editor の起動が 1 回。強制終了は 0 回。
- 担当・モデル: Claude Opus 5.6（Anthropic）。実装・発見 C と同じ系列の別の文脈で、共通の盲点がありうる。

### 全回帰ゲート

- 状態: `流さない`

## 8. Phase C'

- 独立レビュー: `完了`。阻害 0。
  - 入力: 所見を含まない固定入力（凍結した計画 `fbc8a632`、§6 の写し、`1197963c`〜`84bd3f0d` の完全 diff、head の source）。Unity の test は未実行の時点で、読むだけ。
  - 確かめた経路: load の分岐と順、根の取得の失敗と unload、個体ごとの実体とやり直し、閉鎖との競合、content の記録、循環の検出と直した後の `Add`、例外の上限、S1・AC10。
  - 採らなかった記述: 描画なしの run の Inconclusive を許容するという記述が在ったが、凍結した条件に無い。AC9 は §5 のとおり `-WithGraphics` で取り、Ignore も Inconclusive も合格に数えない。
  - 独立性: 実装・計画の起草と別の系列（OpenAI Codex）の新しい session。発見 C と外部実装レビューの所見は渡していない。同じ系列の別 session が、計画の外部レビューの 2・3 巡目を担当している。
- 発見 C との突き合わせ: 両方とも阻害 0 で、食い違いは無い。
- 証拠の監査: `完了`。**PASS**、阻害 0。
  - 入力: 所見を含まない監査用の包み（生の証拠、凍結した計画、§6 の写し、完全 diff、patch と言明の対応）と、規則・source の写し。取得した file は全件、hash が一致した。
  - 確かめた事: AC1〜AC11、判定必須テスト 2 本、P1〜P14、AC11、S3 を、生の XML・log・code から自分で集計・照合して、全部成立。落ちた 1 件（`S92ByteExperiment`）は、既知の失敗の受容の条件を満たすと、独立に判断した。
  - 非阻害の指摘 3 件: (1) 判定必須テスト 1 の filter の `GameSceneLoggingTests` は file の名前で、中の class を 0 件しか選んでいない → §7 の「監査の後の追加の run」で塞いだ。(2) 受容した失敗を既知の課題へ結ぶ → §7 に記録済み。(3) Player の構成の compile の手順に、呼び出しの時の commit と `git status` の記録を足す → 次に同じ手順を凍結する計画への入力。
  - 残存リスク: 引き取った Scene の根の取得の失敗には test が無い（構造レビューで確かめた）。循環の在る実 asset での起動の表示は未確認。
  - 独立性: 実装・レビュー・判定に関わっていない別の文脈。発見 C・独立レビュー・判定 C の所見は渡していない。モデルは Claude Opus 5.6（Anthropic）で、計画・実装と同じ系列なので、共通の盲点がありうる。

## 9. Phase D

- C / C' の突合: 発見 C・独立レビュー・外部実装レビュー・判定 C・証拠の監査のどれにも、未解決の阻害は無い。食い違いは S3 の上限の数（発見 C は 10 + 1、判定 C と監査は 11 + 1）だけで、段は 11 種なので後者が正しい。条件の成否は同じである。
- マージ判断: owner が、判定 C の GO、監査の PASS、阻害の指摘 0、最終 head の CI の緑、状態ブロックと本文の一致を条件に、事前に承認した（2026-12-30、進行役の session）。
- 必要な Evidence の保存・取得・閲覧: 判定用と監査用の包みは保存済み。監査用は、別の担当が取得して全 file を照合し、閲覧した。レビューと監査の所見の全文、追加の run、削除する前のこの HANDOFF は、最後の包みに入れる。
- 取得案内の引渡し: ローカルの取得案内の置き場に在る（削除する worktree の外）。
- harvest: §0 の一覧のとおり。
