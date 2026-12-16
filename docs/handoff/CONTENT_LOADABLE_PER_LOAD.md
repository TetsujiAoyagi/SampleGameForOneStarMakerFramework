# 同じ Content の entry を複数の持ち手が同時に持てるようにする（U12、Phase A）

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。

- type: `slice`
- status: `A`（A3 revision 3 を 2026-12-16 に凍結。Phase B が 2026-12-16 に §4 の差し戻しの条件「§3 に無い file が要る」に当たって止まり、Phase A へ戻した。観測は §6。program [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §10 の U12）
- branch: `claude/content-loadable-per-load`
- implementation base commit: `ee0cc367`（develop、PR #299 のマージ。A1 を始めた時点）
- implementation head commit: `未固定`
- A3 凍結記録（承認者・日付・対象 revision・承認の根拠）: TetsujiAoyagi、2026-12-16、revision 3（commit `f0600d05` の本文）、外部計画レビューの指摘を全て採った revision 3 を owner が読んで凍結を承認（Draft PR #300 の作業 session での承認）
- risk: `normal`（理由は §2「risk の判断」）
- owner: TetsujiAoyagi
- created: 2026-12-16
- expires: 2027-02-28（program の期限）、または Phase D
- harvest to: [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「まだ保証しないこと」の同じ `Loadable` の項（保証へ移し、測った環境と測っていない環境を書く）、[CONTENT_DIRECTORY_BUILD_FACTS.md](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「同じ `Loadable` を載せたまま、もう一度 load する」の「製品の backend」の行（直した後の観測を足す）、program §10 の U12 の行（完了の記録）
- Phase A snapshot の取得案内・状態（必要な場合）: 不要（Git 外の補助 file を A2 に渡さない）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 未生成
- C' blind bundle の取得案内・状態: 不要（`risk: normal` で独立レビューと証拠の監査を省く）
- 引継ぎ票:
  - 次の Phase・役割: Phase A（revision 4 の A1 から。新しい事実の分類は「A 再開」）。
  - 次の作業: §6「Phase A へ戻す事実」を入力に revision 4 を作り、A2・A3 を行う。進行役の決定（2026-12-16）: (a) 取消の経路の欠陥はこのスライスで直す（U12 の目的の S2・I1(c) は取消の直後の再要求と遅れた cleanup を含み、直さないと AC3b を判定できない。分けると AC3b を外した GO になる）。§3 に `ContentDirectorySession.cs` を足す。直し方の第一候補は、native の task を session が 1 回だけ待ち、結果を複数の待ち手を許す形（既存の `_appendReleased` と同じ `UniTaskCompletionSource`）に移して、呼出し側と drain がそれを待つ形で、Object・Scene・Instantiate の 3 経路に当てる（理想の形から測り、他の候補と比べた理由を書く）。(b) 既存の fake の test が `UniTaskCompletionSource` を返してこの形を通らなかった事を受け、`async UniTask` を返す fake で 3 経路の取消の後に cleanup が走り close が終わる事を見る Unity なしの test と、誤った実装の patch を足す。(c) 並行処理の経路を変えるので、risk の判断を見直して書く。(d) B の実装（§6）は凍結した計画どおりなので使う。owner の凍結の前に Phase B を始めない。
  - 読む範囲: 全節（Phase A の既定）。§6 を先に読む。
  - 必要な権限: Phase A はなし（文書だけ。原因の再現を確かめ直すなら Unity の Editor の eval）。
  - 停止規則: Phase A の規則のまま。
  - 引き渡さないもの: A2 の担当どうしの指摘。
  - 担当の起動の形: 担当は §0 の照合（引継ぎ票）に従って始める。commit は担当が切り、push と PR の状態ブロックは進行役（PR #300 の作業 session）が行う。

## 1. 目的と対象外

- 目的: 同じ Content の asset（解決した同じ entry）を、Load の handle・resident cache・Instantiate した copy など複数の持ち手が同時に持っても、2 つ目以降の取得が失敗せず、どの持ち手の解放も他の持ち手が持つ asset とその依存（material・texture）を壊さないようにする。
- 利用者: Content Directory から asset を読むゲームの code を書く開発者（`IAssetManagement` の `LoadContentAssetAsync`・`InstantiateContentAsync` を呼ぶ側）。
- 対象外:
  - Scene の load（`LoadSceneAsync` は `LoadableSceneId` から `SceneManager` で読み、`Loadable` を使わない。同じ Scene の二重 load を許すかは program §10 の U12 の「Scene へ広げるかは別に決める」のまま。Scene の台帳は identity で 1 つに束ねている）。
  - 台帳（`AssetRegistry`）による load の共有の規則、resident cache の方針、公開 API、root の schema（`BuildContentEntry` の serialized の形）。
  - Addressables の経路（`AddressableBackend`）。
  - Player・Domain Reload 有効の Play・archive（`UseArchive`）・sub-asset での観測（§2「ここでは答えない問い」）。
- 現況（base `ee0cc367`）:
  - `UnityContentDirectoryBackend.LoadObjectAsync<T>`（`unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/UnityContentDirectoryBackend.cs:35`）は root の entry が持つ `Loadable<Object>`（`entry.Object`）そのものに `LoadAsync` を呼び、返す `DirectoryAsset` にその同じインスタンスを持たせる。`InstantiateAsync` も同じ経路で prefab を読む。
  - Unity 6000.6.9f1 の Editor で、同じ `Loadable` のインスタンスが載っている間に 2 回目の `LoadAsync` を呼ぶと `ObjectLoadOperation<Object> ... is being awaited multiple times.` で失敗する。同じ `LoadableObjectId` から作った別のインスタンスは、それぞれ load でき、同じ実体を返し、片方の `Release` で他方の持つ prefab と copy の mesh・material・texture は壊れない（[実測](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「同じ `Loadable` を載せたまま、もう一度 load する（Editor、6000.6.9f1）」）。
  - 製品の backend で同じ entry を `InstantiateAsync` で 2 回続けると、2 回目が上の例外で失敗する（同じ実測）。
  - session（`ContentDirectorySession`）は native の load を token に包み、取消された load は `DrainAbandonedAsset` が終端まで待って解放する。`AssetManagement.LoadContentAssetAsync` は台帳で同じ key の token を共有し（2 回目は native load を呼ばない）、`InstantiateContentAsync` は台帳を通らず copy ごとに native load を呼ぶ。
  - `Loadable<T>` は public な `Loadable(ref LoadableObjectId)` の constructor を持つ（Unity 6000.6.9f1 の `UnityEngine.ContentLoadModule.xml`。runtime の API で `UnityEditor` に依存しない）。既存の code は Editor の build 側（`UnityContentDirectoryAdapter`）と test でだけこの constructor を使う。
- UC ごとの利用者の入力:

  | UC | 利用者が選ぶ・入れるもの | 機械が決めるもの | 誰がいつ |
  |---|---|---|---|
  | 同じ asset を複数の持ち手で取る | logical key と表現（今と同じ） | 解決する entry、native の参照を持ち手ごとに分けること | 実行時の操作（key と表現）。分け方は backend が自動で決める |

  新しい入力は無い。目的「持ち手が増えても失敗しない・壊さない」は、利用者が持ち手の数や共有を宣言しないで済むことを含むので、分け方を利用者に選ばせない。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 製品の backend が load ごとに別の `Loadable` を作れば、同じ解決済み entry を複数の持ち手が同時に持つ実 Content Directory の経路（Load の handle・resident cache・Instantiate、取消と再要求、最後の解放と load し直し）が、Editor 6000.6.9f1 で失敗せず、互いの asset を壊さないか。
- 進める最低条件:
  - 不変条件:
    - **I1 ある持ち手の解放が、他の持ち手の asset とその依存を壊さない。** 崩しうる経路: (a) backend が持ち手の間で同じ `Loadable` を共有し、片方の `Release` が共有の参照を落とす（今の `entry.Object` の共有。今は 2 回目の load が先に失敗するので表に出ていない）、(b) `InstantiateAsync` が copy を返した後に元の prefab の参照を離す（copy は元の asset の mesh・material・texture を共有する）、(c) 取消された load の遅れた cleanup（`DrainAbandonedAsset`）が、後の要求の参照を落とす、(d) resident cache の追い出し（`EvictByPrefix` から `ReleaseBackend`）が他の持ち手の参照を落とす、(e) 取得が型の不一致で失敗した時の解放（`LoadObjectAsync` の型の検査）が、自分の作った個体でなく共有の参照を落とす。探索した境界: `UnityContentDirectoryBackend`、`ContentDirectorySession` の Load・Instantiate・Release・Drain の経路、`AssetManagement.ContentDirectory.cs` と `AssetManagement.cs` の `ReleaseOrStore`・`ReleaseBackend`。未確認: Unity の native の参照数が `Loadable` のインスタンスごとに数えられることは Editor の 1 回の実測だけで、Unity の文書には書かれていない（AC で製品の経路の上で測る）。
    - **I2 成功した load と型の不一致の経路で、全ての持ち手が離れた後に、native の参照が残らない（native の `LoadAsync` 自体が失敗した経路は対象外）。** 崩しうる経路: load ごとに作った `Loadable` を、返す token が持たない・解放しない（参照の漏れ）。型の不一致で捨てる時に、作ったインスタンスを解放しない。探索した境界: `LoadObjectAsync` の成功・型の不一致の経路、`DirectoryAsset.Release`、`DirectoryInstance.Release`。未確認: `LoadAsync` が例外で終わった時の `Loadable` の状態（解放が要るか）。今の code と同じく解放しない（I2 の観測は成功した load にだけ当てる）。
  - 成立条件:
    - **S1** 同じ解決済み entry に対し、別の持ち手が持っている間（載っている間と、load の途中）の 2 回目以降の取得が成功する。
    - **S2** 取消の直後の同じ entry の再要求が成功する。
    - **S3** 最後の解放の後に同じ entry を load し直せ、全てを離した後の session の close が成功する。
- 受け入れ条件（全て実 Content Directory、製品の `UnityContentDirectoryBackend`、`AssetManagement` で、既存の実 integration fixture の `shared-logical`/`Low` の prefab（Cube に `Shared.mat`、その `mainTexture` が `Texture.png`）を使う。「material・texture が残る」は copy か prefab の `Renderer.sharedMaterial != null` かつ `sharedMaterial.mainTexture != null`。mesh は built-in の Cube なので判別に使わない。「確認点」は破棄・解放・追い出し・drain の後（破棄なら破棄した GameObject が `== null` になってから）10 frame 後。10 frame の窓は AC4 が陽性の対照として確かめる。session は製品の `UnityContentDirectoryBackend` を test の中の薄い包み（`IContentNativeDirectory` を実装し、全ての呼出しを実 backend へそのまま渡す。§3）越しに登録する。包みは実 backend の load・解放を置き換えず、(i) 委譲した load の呼出しごとに、その入口で先に委譲した load の実 backend の task がまだ終わっていないかを記録し、(ii) 鍵を掛けた時だけ、次の `LoadObjectAsync` の成功 token を、実 backend が返した後に test が鍵を外すまで session へ返さない。case は下の表の順に走らせ（順は凍結する）、各 case の前に、対象の key が台帳に無く（`LoadedAssetCountForTests == 0`）生きている copy が無いことを assert する。失敗の message には case の ID を付ける）:

  | ID | 検証する条件 | 手順と観測 |
  |---|---|---|
  | AC3a | S1 | session 1（cache なしの `AssetManagement`）。`InstantiateContentAsync` を待たずに始め、同じ frame で `LoadContentAssetAsync<GameObject>`（`AssetOwner.Manual`）を始める。包みの記録で、2 つ目の委譲の入口で 1 つ目の実 backend の task が未完了だったことを assert する（native の load の途中の再要求であることの証明。成り立たなければ検証経路の不成立として A へ戻す）。両方が成功する。copy を破棄し handle を離す。 |
  | AC3b | I1、S2 | 包みに鍵を掛け、`LoadContentAssetAsync` を取消 token 付きで始める。包みが「実 backend の load が成功し、token を保留した」と知らせるまで上限付きで待ち、取消す。`OperationCanceledException` で終わる。直後に `session.WaitForOperationsDrainedAsync()` を取り、未完了である（session が未終端であることの証明。native の I/O はこの時点で終わっていて、その途中の再要求は AC3a が見る）。同じ entry を取消なしで再要求して成功し（先行の native の参照が載ったままの 2 回目の load）、handle の `Value` が `!= null` で、その material・texture が残る。ここで鍵を外し（先行の token が session へ返り、遅れた cleanup がそれを解放する）、drain の待ちを await する。確認点で再要求の handle の `Value` が `!= null` で、その material・texture が残る（遅れた cleanup が、生きている後続の token を落とさない）。handle を離す。 |
  | AC1 | I1、S1 | `InstantiateContentAsync` を 2 回続け、どちらも成功する。1 つ目の copy を破棄し、確認点で 2 つ目の copy の material・texture が残る。2 つ目を破棄する。 |
  | AC2a | I1、S1 | `LoadContentAssetAsync<GameObject>` の後に `InstantiateContentAsync` が成功する。handle を `Release` し、確認点で copy の material・texture が残る。copy を破棄する。 |
  | AC2b | I1、S1 | `InstantiateContentAsync` の後に `LoadContentAssetAsync<GameObject>` が成功する。copy を破棄し、確認点で handle の `Value` が `!= null` で、その material・texture が残る。handle を離す。 |
  | AC5 | I1、I2 | `InstantiateContentAsync` で copy を持ったまま、同じ entry を `LoadContentAssetAsync<Texture2D>` で要求し、`ContentDirectoryException`（`TypeMismatch`）で終わる。確認点で copy の material・texture が残る。copy を破棄する（作った個体の漏れは AC4 が捕まえる）。 |
  | AC4 | I2、S3 | `LoadContentAssetAsync<GameObject>` で prefab と、その `sharedMaterial`・`mainTexture` の参照を取っておき、handle を離す。3 つとも離してから 10 frame 以内に `== null` になる（10 frame の窓の陽性の対照。なるまでの frame 数を message に出す）。その後に同じ entry の `LoadContentAssetAsync` が成功し `Value != null`。それを離し、`session.CloseAsync()` が例外なく終わる。 |
  | AC2c | I1、I2、S1 | session 2。`AssetManagement` を internal の constructor `AssetManagement(IAssetBackend, IAssetResidentCache)` で作り、cache は `AssetResidentCache` に全ての型へ正の予算を返す test の `IBudgetProvider` を与える（`MemoryBudgetConfig` の既定は予算 0 で、Store が即解放するので使わない）。(1) cache から copy へ: load して `Release` し、cache の `GetSnapshot()` が 1 件を持つことを assert する。`InstantiateContentAsync` が成功する。copy が生きている間に test が cache の `EvictByPrefix(session.CachePrefix)` を呼んで追い出し、確認点で copy の material・texture が残る。copy を破棄する。(2) 逆順: `InstantiateContentAsync` で copy を持ち、`LoadContentAssetAsync<GameObject>` で prefab と、その `sharedMaterial`・`mainTexture` の参照を取っておいて handle を `Release` し、snapshot が 1 件を持つ。copy を破棄し、確認点で cache が持つ prefab の material・texture が残る。(3) cache の経路の I2: `EvictByPrefix` で追い出し、prefab・material・texture が 10 frame 以内に `== null` になる。(4) もう一度の `LoadContentAssetAsync` が成功し `Value != null`。離して追い出し、close する。 |

  各 case は終わった時に自分の ID を完了の記録へ足し、test の最後で記録が表の順の全ての ID と一致することを assert する（途中の skip や早い return を合格と取り違えない）。

  合格例・不合格例（AC1）: 2 つ目の copy が確認点で material と texture を持つ → 合格。2 回目の `InstantiateContentAsync` が例外 → 不合格（S1）。確認点で `sharedMaterial == null` → 不合格（I1）。確認点より前に一度だけ見て残っていた、は合格の根拠にしない（確認点で見る）。
- ここでは答えない問いと所有する後続スライス:
  - Player・Domain Reload 有効の Play・Unity の他の版・archive・sub-asset で同じ振る舞いか: 所有する後続なし（program §10 の U12 の行に「測っていない環境」として記録を残す）。Player は、実 Content Directory を Player で開いて任意の case を走らせる既存の経路が無く、作れば別の harness になる（依頼の「別の巨大な harness は作らない」）ので、このスライスでは測らない。
  - Scene へ広げるか: program §10 の U12 のまま（所有する後続なし）。
  - `LoadAsync` が失敗した時の `Loadable` の解放の要否: 所有する後続なし（今の code の振る舞いを変えない）。
- スライス分割の判断: 契機なし。変更理由は 1 つ（backend の native の参照の持ち方）で、受け入れ条件は全てこの問いの判定に使う。分割しない。
- risk の判断: `normal`。公開 API・asmdef・`SceneState`・Addressables・並行処理の規則を変えない。所有者・寿命については、token と解放の対応（1 つの token が 1 つの native の参照を持ち、token の解放がそれを返す）は今の設計の契約で、変えるのは backend がその契約どおりに持ち手ごとの参照を作ることだけである。session と `AssetManagement` の所有の規則は変えない。
- 判定定義: GO は、受け入れ条件の表の test の限定 run で表の test が全部 XML に在って `Passed`、§5 の誤った実装の patch が全部、名指しの test を `Failed` にし、その失敗の message が §5 の表でその patch に許した AC の ID を持つこと。どれかを満たさなければ NO-GO。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約:
  - Unity 側の C# で `record` を使わない。新規・編集する `.cs` の先頭に `#nullable enable`。
  - 破棄されうる `UnityEngine.Object` は `== null` / `!= null` で判定する（`?.`・`??`・`is null` を使わない）。
  - test で `Task.Delay` / `Thread.Sleep` を使わない。frame の待ちは `yield return null`・`UniTask.Yield`・`UniTask.WaitUntil` の上限付きで行う。
  - asmdef の参照を足さない。Editor の code を Runtime に置かない。
  - path は `tools/path-budget.json`（repo 相対 150 文字）に従う。
- 未決事項: なし

## 3. 責務マップ

| file | 責務 | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 現在行数 → 予想 |
|---|---|---|---|---|---|---|---|
| `unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/UnityContentDirectoryBackend.cs` | Unity の native の load を token にする（既存） | `LoadObjectAsync` が `entry.Object` の `LoadableObjectId` から load ごとに新しい `Loadable<Object>` を作り、その個体を `DirectoryAsset` に持たせる。型の不一致の時は作った個体を解放する | 作った `Loadable` は返す `DirectoryAsset` が所有し、その `Release`（session の token の解放）で返す。今と同じ所有の線 | 変えない（`Unity.Loading`） | internal のまま | 実 Content Directory の integration test（Unity の native なしで測れない。fake は session の規則の test が既に持つ） | 133 → 約 136 |
| `unity/Assets/SampleGame/Tests/Editor/Build/BuildContentDirectoryIntegrationTests.cs` | 実 Content Directory の integration test（既存） | fixture（texture・material・Scene・prefab・選択・bootstrap の合成）の作成を private の helper に切り出し、既存の test と新しい test が使う。bootstrap の合成は引数で切れる形にする（新しい test は addressables の Play だけなので使わない）。既存の test の手順と assert は変えない。class を `partial` にする | test の寿命（既存の `[UnityTearDown]` の片付け） | 変えない | なし | Unity の test | 493 → 約 510 |
| `unity/Assets/SampleGame/Tests/Editor/Build/BuildContentDirectoryIntegrationTests.SameEntry.cs`（新規） | 同じ entry を複数の持ち手で持つ受け入れ条件の test | 新しい `[UnityTest]` 1 つ（`[Timeout(360000)]`。§2 の case を表の順に 1 つの Play の中で走らせ、case ごとに失敗の message に AC の ID を付け、完了の記録を最後に assert する）。§2 の包み（`IContentNativeDirectory` を実装する private の入れ子 class。`SampleGame.Tests.Editor` は Runtime の `InternalsVisibleTo` に入っているので asmdef の参照は足さない）を持ち、session 1・2 ともこれ越しに登録する。fixture は上の helper で作り、Full の build を 1 回、local の取得元から install し、`ContentDirectorySession.RegisterVerified` で登録する。test の `IBudgetProvider` を中に持つ。session ごとに `try/finally` で囲み、finally で残った handle の `Release`、残った copy の破棄、`WaitForOperationsDrainedAsync` の待ち、`CloseAsync` を行う（既存の test の close の形と同じ）。finally の中の例外は記録に留め、本体の case の失敗を上書きしない | 同じ class の片付けを使う | 既存の test assembly の参照のまま | なし | Unity の test | 新規 約 270 |

配置の理由: 新しい test は既存の fixture と片付け（`[UnityTearDown]`、`_folder`・`_copy`・`_deliveryRoot`）を同じ class で共有する必要があるので、同じ class の `partial` の別 file に置く。既存の file に足すと 500 行を超え、既存の大きな test と新しい case が 1 file に混ざる。別の class にすると片付けの経路を複写することになる。

## 4. 実装計画

- 変更対象: §3 の 3 file（Runtime は backend の 1 file だけ）。
- 順序: (1) backend の `LoadObjectAsync` を直す（型の不一致の時は作った個体を解放する）。(2) fixture の helper を切り出し、既存の test が同じ手順で動くことを保つ。(3) 新しい test を書く。
- 新しい test の流れ（case の順は §2 の表の順で凍結する。patch の赤の位置がこの順に依る）:
  1. fixture を作って Full で 1 回 build し、`ContentTransportPublisher.Publish` と `LocalContentArtifactSource` で install する（HTTP の取得元と Incremental の build は既存の test が見るので使わない）。source の asset を消してから Play に入る（`SAMPLEGAME_CONTENT__RUNTIMEMODE=addressables`。既存の test と同じ）。
  2. session 1（cache なしの `AssetManagement`）で AC3a・AC3b・AC1・AC2a・AC2b・AC5・AC4 を走らせる（AC4 が close する）。
  3. session 2（cache を持つ `AssetManagement`、§2 の AC2c）で AC2c を走らせ、close する。
  4. Play を出る。
- Phase B から Phase A へ差し戻す条件: `new Loadable<Object>(ref id)` が製品の経路で使えない（例外、別の実体を返す、片方の解放が他方を壊す）。AC3a の前提（2 つ目の委譲の入口で 1 つ目の実 backend の task が未完了）か、AC4・AC2c(3) の 10 frame の窓が、unpatched の run で成り立たない。§3 に無い file・公開 API・asmdef の参照が要る。
- 対象外を維持する方法: Scene の経路・台帳・cache・`AddressableBackend` の code に触らない。既存の test の assert を変えない。

## 5. テストとレビュー計画

- 単体テスト: なし（変える中核ロジックは Unity の native の参照の持ち方だけで、Unity なしで意味のある test が書けない。session の規則の fake の test は変えない）。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.Editor.Build.BuildContentDirectoryIntegrationTests;OneStarMaker.Tests.Editor.Build.ContentInstallTestOperationTests;OneStarMaker.Tests.Editor.Build.EditorSnapshotCandidateIntegrationTests;OneStarMaker.Tests.Editor.Build.PurposeBuildIndexIntegrationTests;OneStarMaker.Tests.Editor.Build.RegisteredDirectoryRouteIntegrationTests`（実の `UnityContentDirectoryBackend` を使う既存の test と、`BuildContentDirectoryIntegrationTests` の片付けの口を直接使う `ContentInstallTestOperationTests`。検索で拾った。実 backend を使う `ContentUnitDemandCases`・`ContentUnitOverlayCases` は `[Explicit]` の harness の case で、専用の script から流すので意図して除く）。
- 判定必須テスト:

  | 受け入れ条件 | test の完全名 |
  |---|---|
  | AC3a・AC3b・AC1・AC2a・AC2b・AC5・AC4・AC2c（全ての小 case。完了の記録の assert を含む） | `OneStarMaker.Tests.Editor.Build.BuildContentDirectoryIntegrationTests.<新しい test の名前>`（B が名前を決め、§6 に書く） |
  | 既存の fixture の振る舞いを保つ | `OneStarMaker.Tests.Editor.Build.BuildContentDirectoryIntegrationTests.ScenePrefabTextureAndTwoRepresentationsBuildAndMoveAsOneDirectory` |

  限定 run の filter: `OneStarMaker.Tests.Editor.Build.BuildContentDirectoryIntegrationTests`。実機の証拠（T3）: なし。
- 誤った実装の patch（patch の file は判定 C の担当が言明から書く。名指しの test は全て上の新しい test。限定 filter は `OneStarMaker.Tests.Editor.Build.BuildContentDirectoryIntegrationTests.<新しい test の名前>`）:

  | patch | 言明 | 受け入れ条件 | 失敗の message に許す AC の ID |
  |---|---|---|---|
  | P1 | `LoadObjectAsync` が新しい `Loadable` を作らず、`entry.Object` に `LoadAsync` を呼んでそれを持たせる（base の振る舞い） | AC3a、AC3b、AC1、AC2a、AC2b、AC2c | AC3a または AC3b（AC3a の「load の途中の再要求」の base の振る舞いは測っていない。途中なら通っても、AC3b の再要求は先行の参照が載ったままの 2 回目の load で、実測どおり失敗する） |
  | P2 | `InstantiateAsync` が copy を作った直後に元の prefab の `DirectoryAsset` を解放する（copy が元の asset の参照を持たない） | AC1、AC2a | AC1（AC3a・AC3b は copy の material を見ないので先に落ちない） |
  | P3 | 取消の遅れた cleanup（`DrainAbandonedAsset`）が、自分の asset に加えて、自分より後に backend が返した同じ entry の生きている token があれば、それも解放する（過剰な解放。AC3b では包みの保留で、その token が必ず在る） | AC3b | AC3b |
  | P4 | `DirectoryAsset.Release` が `Loadable.Release` を呼ばない（参照の漏れ） | AC4 | AC4 |
  | P5 | 型の不一致の時に、作った個体でなく `entry.Object` を解放する | AC5、AC4 | AC5 または AC4（`entry.Object` の解放が例外になれば AC5、ならなければ漏れを AC4 が捕まえる） |

- 全回帰ゲートの適用除外: なし
- 全回帰ゲートの実行条件: `-WithGraphics` を付けて流す。
- 統合・Unity テスト: 上の起点 filter と判定必須。Unity を起動する担当は、起動の前に動いている Unity の process と空きメモリを確かめる（他の session が Unity を使っていることがある）。
- 操作・実行時・目視条件の検証経路: 対象なし（全て EditMode の integration test の中で、Play の出入りも test が行う）。
- 未知の操作経路の疎通結果: 2 つが未確認。初回確認は Phase B の T1（B が流す起点 filter の run）。(1) AC3a の前提（2 つ目の委譲の入口で 1 つ目の実 backend の task が未完了）。各 case の前の assert で台帳と copy が空なので native load は frame をまたぐと読む。AC3b の順は包みの保留で決まり、native の時間に依らない。(2) AC4・AC2c(3) の 10 frame の窓（実測は「`Release` の 5 frame 後に copy の material が `== null`」まで）。どちらかが base の上の unpatched の run で成り立たなければ、§4 のとおり A へ戻して前提の作り方か確認点の frame 数を決め直す。
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし
- 判定 C の照合 script の方式: なし（XML の test 名と結果、patch ごとの失敗の message を読む）
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`
- A0/A1 主担当・モデル・ベンダー: Claude（Anthropic）
- 独立レビュー・証拠の監査の担当: 省略（`risk: normal`）
- 独立性の推奨（別系列）を満たせない場合の記録: 該当なし（独立レビューを省く）

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビューごとの観点・担当・モデル・ベンダー、入力版:
  - アーキテクチャゲート: 別の context の subagent（同じモデル、Claude・Anthropic。共通の盲点がありうる）。入力版は base `ee0cc367` の clean detached checkout と HANDOFF の固定 copy（revision 1、sha256 `996ed2c0cff700e8658e12c99225b457750abfafa2e5a7d669cd55d8c66af11b`）。
  - 目的レビュー: 別の context の subagent（同じモデル）。§1 の目的と利用者の原文だけ（sha256 `a77eb485e4a069b14760b3ce4fe5faeb065f0ad40960585aeb6b3e021a704d65`）。file を読んでいない。
- A3 統合担当・モデル・採否: 主担当（Claude、Anthropic）。指摘の根拠は code で確かめた。
  - アーキテクチャゲート 1（阻害。P3 は AC3b を赤にせず AC4 で赤になる。どの AC で落ちてもよいとする判定定義のため I1(c) の証拠が無いまま GO になる）: 採用。P3 を過剰な解放に変え、判定定義を「patch ごとに許した AC の ID で落ちる」にし、case の順を凍結した。
  - 2（阻害。`MemoryBudgetConfig` の既定は予算 0 で Store が即解放し、AC2c が cache なしと同じ道を通る。追い出しが起きない）: 採用。cache を internal の constructor と test の予算で作り、保持の assert と、copy が生きている間の `EvictByPrefix` を足した（予算超過の追い出しでなく直接の追い出しにしたのは、prefab の大きさの概算に依らず決定的にするため）。
  - 3（重要。型の不一致の経路で作った個体の漏れ・取り違えを捕まえる AC と patch が無い）: 採用。AC5 と P5。目的レビューの「取得の途中の失敗が他の持ち手を壊さない」もこれで受ける。
  - 4（重要。依存の unload の陽性の対照が無く、10 frame の窓の根拠が無い）: 採用。AC4 で prefab・material・texture が 10 frame 以内に `== null` になることを assert する。
  - 5（重要。台帳や生きている copy があると AC3a・AC3b の前提が崩れる）: 採用。各 case の前の assert と、順の凍結。
  - 6（重要。観測の property は要らず、既存の `WaitForOperationsDrainedAsync` で足りる）: 採用。Runtime の変更は backend の 1 file だけになった。
  - 7（重要。case の途中の失敗の片付けが無い）: 採用。session ごとの `try/finally`。
  - 8（軽微。起点 filter に `ContentInstallTestOperationTests` が無い）: 採用。`[Explicit]` の case を除いた理由も書いた。
  - 9（軽微。新しい test に bootstrap の合成は要らない。`[Timeout]` の明示）: 採用。
  - 目的レビュー（保証すべき事）: 「2 つ目以降の取得が順序・同時発行に依らず成功」「解放が他を壊さない」「最後の解放ですべて解放」「全解放の後の再取得」「取得の途中の失敗が他を壊さない」は AC1〜AC5 にある。「同時に持つ間は同じ asset が返る」は不採用: 解決の規則と `LoadableObjectId` は変えず、同じ id の別の個体が同じ実体を返すことは実測にある。「二重の解放が他を減らさない」は不採用: token と `DirectoryAsset` の解放の冪等は既存の契約で、このスライスは変えない。「`AssetOwner` の寿命の規則はそのまま」は対象外の「台帳の規則を変えない」に含まれる。「解放の順で結果が変わらない」は AC1・AC2a・AC2b が順を変えて見る。
  - 目的レビュー（作らない物）: 利用者の入力・新しい API・参照数の公開・新しい観測の機構は作らない（§1 の UC の表、§3）。「持ち手ごとに asset を複製して読み直す方式」は当たらない: 作るのは同じ id の参照の個体で、実体は 1 つ（実測で同じ実体が返る）。
  - 影響する A2 観点の再レビュー: 要らない。変更はアーキテクチャゲートの修正案をそのまま採った物と、目的レビューの受け取りで、新しい責務・依存・公開面を足していない。外部計画レビューが全体を読む。
- 外部計画レビュー（revision 2、`be34eace`。Draft PR #300 のコメント、2026-12-16。Unity は実行していない静的なレビュー）: 判定は修正方針に賛成、AC3 の競合の成立条件を直して凍結へ。採否（根拠は `ContentDirectorySession` の `LoadAssetAsync`・`DrainAbandonedAsset`・`WaitForOperationsDrainedAsync` で確かめた）:
  - P2（凍結前）AC3a・AC3b の発生順: 採用。drain の待ちは pending 全体の待ちで、取消された先行 load の cleanup が後続の token の発行より先に終わりうるので、revision 2 の AC3b は I1(c) の危険な順を通る保証が無く、P3 の赤が native の完了順に依っていた。§2 の包みで先行の成功 token の返却を保留して順を決め、P3 を「後続の token が在る時にそれも解放する」に直した。AC3a は包みの記録で native の load の途中の再要求であることを assert する。native の I/O の未完了（AC3a）と session の未終端（AC3b）は別の assert にした。Runtime に観測の API は足さない（包みは test の中だけ）。
  - P2（小修正）AC2c の最終解放と逆順: 採用。AC2c に逆順（copy を持ってから handle を cache へ移す）と、cache の経路の I2 の陽性の対照（追い出しの後に 10 frame 以内で `== null`）を足した。
  - 軽微: 判定必須の表記を全ての小 case にし、完了の記録の assert を足した。I2 の見出しを成功した load と型の不一致の経路に限った。constructor は `ref` を書いた。
  - 計画をこれ以上広げない、Player の harness を足さない、risk `normal`: 受け入れた。
  - 影響する A2 観点の再レビュー: 要らない。足したのは外部計画レビューの修正案の test の中の包みと case で、Runtime・公開面・依存は revision 2 と同じ。

## 6. Phase B 実装結果

- 状態: 中断（§4 の差し戻しの条件に当たった）。implementation head は固定しない。担当: Claude（Anthropic）、非対話の session。
- 実装した物（commit `cd12b668`。§4 の (1)〜(3) を全て書いた）:
  - `UnityContentDirectoryBackend.LoadObjectAsync` が `entry.Object.LoadableObjectId` から load ごとに `new Loadable<UnityEngine.Object>(id)` を作り、返す `DirectoryAsset` にその個体を持たせる。型の不一致の時は作った個体を解放する。constructor は Unity 6000.6.9f1 の XML で `#ctor(Unity.Loading.LoadableObjectId&)`。既存の code と同じく `ref` を書かずに渡して compile が通った。
  - `BuildContentDirectoryIntegrationTests` を `partial` にし、fixture の作成を `CreateFixture(bool composeBootstrap)` に切り出した。既存の test の手順と assert は変えていない。content の環境変数の名前の一覧を static の field にし、既存の test と新しい test が共有する。
  - 新しい test `OneStarMaker.Tests.Editor.Build.BuildContentDirectoryIntegrationTests.SameEntryHeldByManyHoldersLoadsAndReleasesIndependently`（`BuildContentDirectoryIntegrationTests.SameEntry.cs`、§2 の表の順の 8 case、包み、session ごとの片付け）。
  - B 適応（凍結した条件の合否を変えない読み）: AC2c の「snapshot が 1 件を持つ」は、`CacheStatsSnapshot` が件数を持たないので、cache の `estimateBytes` を 1 に固定し、`ResidentBytes` の合計が 1 である事で読む。cache の既定の解放の口（Content Directory の token は使わない）は呼ばれたら例外にした。
- 機械検査: `pwsh tools/contract-audit.ps1` は違反 0（commit の前の working tree）。`docs-audit` は HANDOFF の更新の後に流した（下）。compile は T1 の run の中で通った（error 0。nullable の警告 3 件は直してから commit した。直した後は、起動した Editor で eval が通り `isCompiling` が偽だった所までで、警告が消えた事は確かめていない）。
- T1（§5 の起点 filter、`-WithGraphics` なし、2026-12-16、6000.6.9f1、run は repo の `TestResults` の下で git 管理外）: step `failed`、12 件中 passed 8・failed 4。
  - 新しい test: AC3a は通った（§5 の未確認 (1) の前提「2 つ目の委譲の入口で 1 つ目の実 backend の task が未完了」は、base の session と修正した backend の上で成り立った）。AC3b で `[AC3b] 取消した load の cleanup が終わらない（1800 frame）` で落ちた。その前の AC3b の assert（取消が `OperationCanceledException` で終わる、直後の drain の待ちが未完了、先行の参照が載ったままの再要求が成功し material・texture が残る）は通った。AC1 以降は走っていないので、§5 の未確認 (2)（10 frame の窓）は測れていない。
  - 他の失敗 3 件（`ScenePrefabTextureAndTwoRepresentationsBuildAndMoveAsOneDirectory`、`EditorSnapshotCandidateIntegrationTests`、`RegisteredDirectoryRouteIntegrationTests` の各 1 件）は全て登録の時の `A content directory is already registered in this process.` で、新しい test の session 1 が閉じられずに登録を残した事の連鎖である（`unity.log` に新しい test の片付けの `Same-entry session operations did not drain.` がある）。
- Phase A へ戻す事実（分類: A 再開。直すには §3 に無い `ContentDirectorySession.cs` の変更が要る）:
  - **`ContentDirectorySession` の取消の経路は、native の load が取消の後に完了すると、その token を解放せず、処理の数を 0 に戻さない。** `LoadAssetAsync` は `operation = native.LoadObjectAsync<T>(entry).Preserve()` を `operation.AttachExternalCancellation(ct)` で待ち、取消されると `DrainAbandonedAsset(native, operation)` がもう一度 `await operation` する。`AttachExternalCancellation` は内部で `operation` を既に await している（UniTask の `AttachExternalCancellationSource.RunTask`）。`Preserve()` の `MemoizeSource` は完了の前の `OnCompleted` を元の source へそのまま渡し、`async UniTask` の source は continuation を 1 つしか持てないので、2 回目の `await` が `InvalidOperationException: Already continuation registered, can not await twice or get Status after await.` になる。
  - Editor の eval（6000.6.9f1、UniTask は project の package）で、同じ形を同期に再現した: `async` の UniTask を `Preserve()` し、`AttachExternalCancellation` を付けて取消してから、`try { await op; } catch (Exception) { } finally { … }` の `async UniTaskVoid` で待つと、catch に上の例外が入り、**finally が走らず**、元の処理を完了させても何も起きなかった。`AttachExternalCancellation` を付けない対照では finally が走った。C# の async の状態機械は中断のために finally を状態の値で守っており、`AwaitUnsafeOnCompleted` の中で投げた例外を catch が受けた時は finally を飛ばす、と読んでいる（この読みは eval の観測と合うが、compiler の生成物は見ていない）。
  - 帰結（code の読み）: `DrainAbandonedAsset` の finally の `CompleteOperation()` が呼ばれないので `_pendingOperations` が 0 に戻らず、`WaitForOperationsDrainedAsync`・`StopAndDrainAsync`・`CloseAsync` は終わらない。遅れて届いた token は誰も解放しない（native の参照の漏れ）。同じ形が `LoadSceneAsync`（`DrainAbandonedScene`）と `InstantiateAsync`（`DrainAbandonedInstance`）にもある。製品の backend の `LoadObjectAsync`・`InstantiateAsync`・`LoadSceneAsync` は `async UniTask` なので、包みに固有の事ではない。session は base `ee0cc367` から変えていないので、この欠陥は base にある。session の取消の fake の test は `UniTaskCompletionSource<T>`（複数の await を許す）を返す fake で、この形を通らない。他の `AttachExternalCancellation` の使い方（`UICommon`、SampleGame の Streaming）は `UniTaskCompletionSource` の `Task` か、1 回だけ await する形で、検索した範囲では同じ形は無い。
  - このスライスへの影響: AC3b（I1(c)、S2）は、session を直さないと凍結した手順のまま合格にできない（遅れた cleanup が走らない）。P3（遅れた cleanup の過剰な解放）も、cleanup が走らない限り赤の意味を持たない。test が片付けで session を閉じられないと、同じ Editor の process の後の test が登録で落ちる（上の連鎖）。
- 未実行: 判定必須の test の合格、AC1 以降の case、§5 の未確認 (2)、全回帰。

## 7. Phase C

未着手。

### 全回帰ゲート

- 状態: 未実施

## 8. Phase C'

- 状態（工程ごと）: 独立レビュー 省略（risk: normal）、証拠の監査 省略（risk: normal）

## 9. Phase D

未着手。
