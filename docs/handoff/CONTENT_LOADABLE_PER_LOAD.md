# 同じ Content の entry を複数の持ち手が同時に持てるようにする（U12、Phase A）

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。

- type: `slice`
- status: `C`（A3 revision 6 を 2026-12-16 に凍結。revision 6 の Phase B を 2026-12-16 に完了（§6）。発見 C を 2026-12-16 に完了（§7。阻害の指摘なし）。独立レビューを 2026-12-16 に完了（§8。阻害の指摘なし）。AC3a の待ちを上限付きにする test の修正を進行役が足した（§6）。判定 C を 2026-12-16 に実行し、2026-12-17 に GO（§7。限定 run の 2 回と P5 の強制停止は owner の常設の決定（選択肢 A の条件）で証拠に読んだ。patch の run は 6 本とも許した ID で赤）。証拠の監査 PASS（2026-12-17、§8）。全回帰ゲート通過（2026-12-17、head `08530e53`、自然終了、§7）。Phase D の着手待ち。program [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §10 の U12）
- branch: `claude/content-loadable-per-load`
- implementation base commit: `ee0cc367`（develop、PR #299 のマージ。A1 を始めた時点）
- implementation head commit: `e328e69c`
- A3 凍結記録（承認者・日付・対象 revision・承認の根拠）: TetsujiAoyagi、2026-12-16、revision 6（commit `86630855` の本文）、外部計画レビュー 3 と 12:57 UTC の再確認の指摘を全て採った revision 6 を owner が凍結を承認（Draft PR #300 の作業 session での承認）。revision 3 の凍結（2026-12-16、`f0600d05`）は Phase B の差し戻しで置き換わった
- risk: `high`（revision 4 で `normal` から上げた。理由は §2「risk の判断」）
- owner: TetsujiAoyagi
- created: 2026-12-16
- expires: 2027-02-28（program の期限）、または Phase D
- harvest to: [CONTENT_DIRECTORY_BUILD_FACTS.md](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md) に session の取消の経路の欠陥（`async UniTask` の native の task を 2 回 await して遅れた cleanup が走らなかった事。§6）と、直した後に AC6 で確かめた事を観測として足す（revision 4）、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「まだ保証しないこと」の同じ `Loadable` の項（保証へ移し、測った環境と測っていない環境を書く）、[CONTENT_DIRECTORY_BUILD_FACTS.md](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「同じ `Loadable` を載せたまま、もう一度 load する」の「製品の backend」の行（直した後の観測を足す）、program §10 の U12 の行（完了の記録）
- Phase A snapshot の取得案内・状態（必要な場合）: 不要（Git 外の補助 file を A2 に渡さない）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 判定 C の生証拠をローカル固定済み（未昇格）。取得案内は同一 PC の handoff-guides に置いた（引渡し先: 進行役）。所見を含まない。全回帰ゲートの原記録（XML・log・step・見張りの summary・launcher・runner の出力、9 file）は別の bundle としてローカル固定済み（未昇格）。取得案内は同一 PC の handoff-guides（`full-regression-08530e53`、引渡し先: 進行役と Phase D）。判定 C と C' の bundle には入れていない。送信側の別 process の fetch で 9 file の一致を確かめた
- C' blind bundle の取得案内・状態: 独立レビュー用の packet は未保存（同一 PC の進行役の scratchpad に固定。凍結した §1〜§5、所見を含まない B の結果、HANDOFF を除く完全 diff、head `831045a3` の関係 file）。証拠の監査用はローカル固定済み（未昇格）。取得案内は同一 PC の handoff-guides に置いた（引渡し先: 証拠の監査の担当、起動は進行役）。所見を含まない（凍結した §1〜§5、所見を含まない B の結果、HANDOFF を除く完全 diff と独立レビューの head からの差分、head の関係 file、T0、C' 用決定記録、判定の生証拠 81 file を bytes のまま）。別 process の fetch で 101 file の取得と元の file との hash の一致を確かめた
- 引継ぎ票:
  - 次の Phase・役割: Phase D（全回帰ゲートは通過。§7）。
  - 次の作業: 進行役が push と PR #300 の状態ブロックを更新し、owner のマージ判断を受ける。マージの後に Phase D の保存・引渡し確認、§0 の harvest、HANDOFF の削除。通過した head `08530e53` からマージする head までの差分は flow.md「通過の後に head が変わった時」で読む（文書と HANDOFF だけなら流し直さない）。
  - 読む範囲: 既定（§0〜§8）。Phase D の担当は §9 も。
  - 必要な権限: Artifacts の fetch（sandbox 外の非仮想化の pwsh。通常操作）。Unity は不要。
  - 停止規則: マージする head が通過した head から文書・HANDOFF 以外を変えていれば、全回帰ゲートを流し直す。
  - 引き渡さないもの: なし。
  - 担当の起動の形: 担当は非対話（CLI）で動く。owner に確認を求めず停止規則で止まり、他の担当を起こさない。commit は担当が切り、push と PR の状態ブロックは進行役（PR #300 の作業 session）が行う。Unity を起動する担当は、起動の前に動いている Unity の process と空きメモリを確かめる。

## 1. 目的と対象外

- 目的: 同じ Content の asset（解決した同じ entry）を、Load の handle・resident cache・Instantiate した copy など複数の持ち手が同時に持っても、2 つ目以降の取得が失敗せず、どの持ち手の解放も他の持ち手が持つ asset とその依存（material・texture）を壊さないようにする。
- 利用者: Content Directory から asset を読むゲームの code を書く開発者（`IAssetManagement` の `LoadContentAssetAsync`・`InstantiateContentAsync` を呼ぶ側）。
- 対象外:
  - Scene の load（`LoadSceneAsync` は `LoadableSceneId` から `SceneManager` で読み、`Loadable` を使わない。同じ Scene の二重 load を許すかは program §10 の U12 の「Scene へ広げるかは別に決める」のまま。Scene の台帳は identity で 1 つに束ねている）。revision 4 の session の取消の経路の修正は、同じ欠陥がある session の `LoadSceneAsync` にも当てる（§4）が、Scene の二重 load は対象外のまま。
  - 台帳（`AssetRegistry`）による load の共有の規則、resident cache の方針、公開 API、root の schema（`BuildContentEntry` の serialized の形）。
  - Addressables の経路（`AddressableBackend`）。revision 4 の調査で、`AssetManagement.LoadBackendAssetDedup` が `async UniTask` の `AddressableBackend.LoadAssetAsync` を `Preserve()` して並行の caller に共有し、2 人目が同じ task を await する形を見つけた（同じ欠陥の形。code の読みだけで、実測していない）。このスライスでは直さない（§2「ここでは答えない問い」）。
  - Player・Domain Reload 有効の Play・archive（`UseArchive`）・sub-asset での観測（§2「ここでは答えない問い」）。
- 現況（base `ee0cc367`）:
  - `UnityContentDirectoryBackend.LoadObjectAsync<T>`（`unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/UnityContentDirectoryBackend.cs:35`）は root の entry が持つ `Loadable<Object>`（`entry.Object`）そのものに `LoadAsync` を呼び、返す `DirectoryAsset` にその同じインスタンスを持たせる。`InstantiateAsync` も同じ経路で prefab を読む。
  - Unity 6000.6.9f1 の Editor で、同じ `Loadable` のインスタンスが載っている間に 2 回目の `LoadAsync` を呼ぶと `ObjectLoadOperation<Object> ... is being awaited multiple times.` で失敗する。同じ `LoadableObjectId` から作った別のインスタンスは、それぞれ load でき、同じ実体を返し、片方の `Release` で他方の持つ prefab と copy の mesh・material・texture は壊れない（[実測](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「同じ `Loadable` を載せたまま、もう一度 load する（Editor、6000.6.9f1）」）。
  - 製品の backend で同じ entry を `InstantiateAsync` で 2 回続けると、2 回目が上の例外で失敗する（同じ実測）。
  - session（`ContentDirectorySession`）は native の load を token に包み、取消された load は `DrainAbandonedAsset` が終端まで待って解放する設計である。`AssetManagement.LoadContentAssetAsync` は台帳で同じ key の token を共有し（2 回目は native load を呼ばない。`_contentAssetLoadGate` で直列化し、同じ task を 2 回 await しない）、`InstantiateContentAsync` は台帳を通らず copy ごとに native load を呼ぶ。
  - （revision 4 で追加）session の取消の経路は、native の task が `async UniTask` の時に働かない（§6「Phase A へ戻す事実」。Phase B の Editor の eval で再現）。`LoadAssetAsync`・`LoadSceneAsync`・`InstantiateAsync` は native の task を `Preserve()` し、`AttachExternalCancellation(ct)` で 1 回 await し、取消されると `DrainAbandoned*` がもう一度 await する。`Preserve()` の `MemoizeSource` は完了の前の `OnCompleted` を元の source へ渡し（UniTask の package の `UniTask.cs` の `MemoizeSource.OnCompleted`）、`async UniTask` の source は continuation を 1 つしか持てないので、2 回目の await が `InvalidOperationException` になり、drain の finally の `CompleteOperation()` が走らない。製品の `UnityContentDirectoryBackend` の 3 つの load は `async UniTask` なので、製品の経路で、取消の後に完了した load の token は解放されず、session の処理の数は 0 に戻らず、`WaitForOperationsDrainedAsync`・`StopAndDrainAsync`・`CloseAsync` は終わらない。base `ee0cc367` から在る欠陥で、session の取消の fake の test は複数の await を許す `UniTaskCompletionSource<T>` の `Task` を返すので、この形を通らない。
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
    - **I1 ある持ち手の解放が、他の持ち手の asset とその依存を壊さない。** 崩しうる経路: (a) backend が持ち手の間で同じ `Loadable` を共有し、片方の `Release` が共有の参照を落とす（今の `entry.Object` の共有。今は 2 回目の load が先に失敗するので表に出ていない）、(b) `InstantiateAsync` が copy を返した後に元の prefab の参照を離す（copy は元の asset の mesh・material・texture を共有する）、(c) 取消された load の遅れた cleanup（base の `DrainAbandonedAsset`。revision 4 の後は session の観測者の後始末）が、後の要求の参照を落とす（revision 4: 今の session では遅れた cleanup がそもそも走らないので、この経路は session を直した後に初めて表に出る）、(d) resident cache の追い出し（`EvictByPrefix` から `ReleaseBackend`）が他の持ち手の参照を落とす、(e) 取得が型の不一致で失敗した時の解放（`LoadObjectAsync` の型の検査）が、自分の作った個体でなく共有の参照を落とす。探索した境界: `UnityContentDirectoryBackend`、`ContentDirectorySession` の Load・Instantiate・Release・Drain の経路、`AssetManagement.ContentDirectory.cs` と `AssetManagement.cs` の `ReleaseOrStore`・`ReleaseBackend`。未確認: Unity の native の参照数が `Loadable` のインスタンスごとに数えられることは Editor の 1 回の実測だけで、Unity の文書には書かれていない（AC で製品の経路の上で測る）。
    - **I2 成功した load と型の不一致の経路で、全ての持ち手が離れた後に、native の参照が残らない（native の `LoadAsync` 自体が失敗した経路は対象外）。** 崩しうる経路: load ごとに作った `Loadable` を、返す token が持たない・解放しない（参照の漏れ）。型の不一致で捨てる時に、作ったインスタンスを解放しない。取消の後に成功した native の load の token を、遅れた cleanup が受け取れず解放しない（revision 4。今の session の欠陥で、Object・Scene・Instantiate の 3 経路にある）。session を直す時に、native の task の結果や例外を呼出し側へ渡しそこねる（呼出し側が永久に待つ）、観測者が終端で処理の数を戻さない、取消が先に勝った結果を後始末しない、呼出し側が受け取った結果まで後始末する（過剰な解放）。探索した境界: `LoadObjectAsync` の成功・型の不一致の経路、`DirectoryAsset.Release`、`DirectoryInstance.Release`、session の `LoadAssetAsync`・`LoadSceneAsync`・`InstantiateAsync` の取消の分岐と `DrainAbandonedAsset`・`DrainAbandonedScene`・`DrainAbandonedInstance`、`AttachExternalCancellation` と `Preserve()` の UniTask の実装。未確認: `LoadAsync` が例外で終わった時の `Loadable` の状態（解放が要るか）。今の code と同じく解放しない（I2 の観測は成功した load にだけ当てる）。
  - 成立条件:
    - **S1** 同じ解決済み entry に対し、別の持ち手が持っている間（載っている間と、load の途中）の 2 回目以降の取得が成功する。
    - **S2** 取消の直後の同じ entry の再要求が成功する。
    - **S3** 最後の解放の後に同じ entry を load し直せ、全てを離した後の session の close が成功する。取消した load の native の task が後で終わった場合も、その後の close が終わる（revision 4 で明記）。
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

  session の取消の経路の受け入れ条件（revision 4 で追加。実 Content Directory を使わない EditMode の test。上の表の実 integration の test と別の test にする。AC3b は取消の直後の再要求と遅れた cleanup が後続を壊さない事を実 backend で見て、ここは 3 経路それぞれで遅れた cleanup が走って close が終わる事を、製品の backend と同じ `async UniTask` の source で見る）。共通の形: session を、3 つの load の method が `async UniTask<T>` の method で、中で test が持つ `UniTaskCompletionSource<T>` を 1 回 await して返す fake の native（`IContentNativeDirectory`）で登録する（返る task の source は async の method の builder の物で、製品の backend と同じく continuation を 1 つしか持てない）。各 test は自分の native の load の呼出しが 1 回だった事も assert する。待つ時は `UniTask.Yield` を 1 回ずつ、上限 600 frame まで繰り返し、上限に達したら失敗にする。失敗の message には AC の ID を付ける:

  | ID | 検証する条件 | 手順と観測 |
  |---|---|---|
  | AC6a | I2、S3 | Object: `LoadAssetAsync<Texture2D>` を取消 token 付きで始め、取消す。呼出し側が `OperationCanceledException` で終わる。`CloseAsync()` を始め、未完了で unregister が 0 回である。fake の source を fake の asset で完了させる。上限の内に close が例外なく終わり、fake の `Release` が 1 回、unregister が 1 回。 |
  | AC6b | I2、S3 | Scene: `LoadSceneAsync` で AC6a と同じ手順。完了させるのは fake の scene。close が終わり、fake の `UnloadSceneAsync` が 1 回、unregister が 1 回。 |
  | AC6c | I2、S3 | Instantiate: `InstantiateAsync` で AC6a と同じ手順。完了させるのは GameObject を持つ fake の instance。close が終わり、その GameObject が `== null`、fake の `Release` が 1 回、unregister が 1 回。 |
  | AC6d | S3 | native の失敗の転送: 取消 token なしで `LoadAssetAsync<Texture2D>` を始め、fake の source を例外（`InvalidOperationException`）で完了させる。上限の内に呼出し側が `ContentDirectoryException`（`OperationFailed`、内側の例外がその `InvalidOperationException`）で終わり、続く `CloseAsync()` が例外なく終わり、unregister が 1 回、`Release` が 0 回。 |
  | AC6e | I2、S3 | 取消の後の native の失敗: `LoadAssetAsync<Texture2D>` を取消 token 付きで始め、取消す。呼出し側が `OperationCanceledException` で終わる。`CloseAsync()` を始め、未完了である。fake の source を例外（`InvalidOperationException`）で完了させる。上限の内に close が例外なく終わり、`Release` が 0 回、unregister が 1 回。 |
  | AC6f | I1、I2、S3 | 取消しない成功の持ち主: 取消 token なしで `LoadAssetAsync<Texture2D>` を始め、fake の source を fake の asset で完了させる。上限の内に呼出し側が token を受け取り、その時点で `Release` が 0 回。`CloseAsync()` が `ContentDirectoryException`（`ResourcesInUse`）で拒まれ、`Release` は 0 回のまま。token を解放すると `Release` が 1 回になり、続く `CloseAsync()` が例外なく終わり、unregister が 1 回。 |
  | AC6g | I2、S3 | 結果を受けた後の取消（Scene と Instantiate の 2 経路で、別の test）: fake の native の load の method が、その中で同期に `cts.Cancel()` してから、完了済みの結果（fake の scene、GameObject を持つ fake の instance）を返す。呼出し側が `OperationCanceledException` で終わる。後始末が 1 回走る（Scene は `UnloadSceneAsync` が 1 回、Instantiate は GameObject が `== null` で `Release` が 1 回）。続く `CloseAsync()` が上限の内に例外なく終わり（`ResourcesInUse` にならない）、unregister が 1 回。 |
- ここでは答えない問いと所有する後続スライス:
  - Player・Domain Reload 有効の Play・Unity の他の版・archive・sub-asset で同じ振る舞いか: 所有する後続なし（program §10 の U12 の行に「測っていない環境」として記録を残す）。Player は、実 Content Directory を Player で開いて任意の case を走らせる既存の経路が無く、作れば別の harness になる（依頼の「別の巨大な harness は作らない」）ので、このスライスでは測らない。
  - Scene へ広げるか: program §10 の U12 のまま（所有する後続なし）。
  - `LoadAsync` が失敗した時の `Loadable` の解放の要否: 所有する後続なし（今の code の振る舞いを変えない）。
  - Addressables の経路の `AssetManagement.LoadBackendAssetDedup` が、`async UniTask` の task を `Preserve()` して並行の caller に 2 回 await させる形（§1 対象外。同じ欠陥の形だが code の読みだけで実測していない）: 所有する後続なし。harvest で program §10 の U12 の行に入力として残す（Addressables の経路は U12 の対象外で、program に所有する行が無い）。
- スライス分割の判断（revision 4 で見直した）: 分割しない。session の取消の経路の欠陥は backend の持ち方とは別の変更理由だが、このスライスの問いの「取消と再要求」の経路（S2、I1(c)、AC3b）は、session を直さないと遅れた cleanup が走らず判定できない。session の修正を別のスライスに分けると、このスライスは AC3b を外した GO しか出せず、問いに答えない（2026-12-16 の進行役の決定。§5.1 の revision 4 の記録）。session の修正の成立は AC6 で別に判定でき、AC3b はその上で backend の修正を見る。受け入れ条件は全てこのスライスの問い（取消と再要求を含む）の判定に使う。
- risk の判断（revision 4 で `normal` から `high` に上げた）: session の 3 つの load の、native の task の完了の受け取り方（取消の時と、取消しない時の両方）を変える。全ての Content Directory の load が通る非同期の経路で、誤ると呼出し側か drain が永久に待つ、token が漏れる、二重に解放する。高リスクの例の「並行処理」に当たる。revision 3 で `normal` にした理由（並行処理の規則を変えない）は成り立たなくなった。公開 API・asmdef・`SceneState`・Addressables は変えない。所有者・寿命の規則（1 つの token が 1 つの native の参照を持ち、token の解放がそれを返す。取消された load の結果は session が終端まで待って解放する）は変えず、session がその規則どおりに動くように直す。`high` に伴い、A2 に代替構成のレビューを足し（§5.1）、独立レビューと証拠の監査を行う（§5）。
- 判定定義: GO は、受け入れ条件の表（実 integration と session の取消の経路の 2 つの表）の test の限定 run で表の test が全部 XML に在って `Passed`、§5 の誤った実装の patch が全部、名指しの test を `Failed` にし、その失敗の message が §5 の表でその patch に許した AC の ID を持つこと。どれかを満たさなければ NO-GO。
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
| `unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/ContentDirectorySession.cs`（revision 4 で追加） | session の load・取消・drain・close（既存） | `LoadAssetAsync`・`LoadSceneAsync`・`InstantiateAsync` で、native の task を 1 つの観測者だけが await し、受け渡しの `UniTaskCompletionSource<T>` の成否で結果の持ち主を決める形に変える（§4「session の取消の経路の直し方」）。`Preserve()`・`AttachExternalCancellation`・3 つの `DrainAbandoned*`・`terminalCleanupOwnsCounter` を消し、観測者（private の `async UniTaskVoid` 1 つ）を足す。counter の関数（`BeginOperation`・`CompleteOperation`）、`ReleaseToken`、`CleanupAbandonedInstance`、`_failedCleanups` と close の経路は変えない | 変えない（取消された load の結果は session が終端まで待って解放する。今の設計の所有の線。持ち主の判定を 1 か所に寄せる） | 変えない（UniTask） | なし（private だけ） | session の fake の EditMode test（下の新規 file）と既存の session の test | 774 → 約 780 |
| `unity/Assets/OneStarMaker/Tests/Editor/Build/ContentDirectorySessionTests.cs`（revision 4 で追加） | session の規則の fake の test（既存） | class を `partial` にするだけ（新しい file が既存の `CreateRoot`・`FakeScene`・`FakeInstance`・`FakeAsset` を使う）。既存の test と fake は変えない | test の寿命 | 変えない | なし | Unity の EditMode test | 881 → 881 |
| `unity/Assets/OneStarMaker/Tests/Editor/Build/ContentDirectorySessionTests.Cancellation.cs`（revision 4 で追加、新規） | session の取消の経路の受け入れ条件の test（AC6a〜AC6g） | 8 つの `[Test]`（下の名前）。3 つの load の method が `async UniTask<T>` の fake の native（private の入れ子 class）と、Object と Scene の entry を持つ root を作る helper を持つ。片付けは既存の test と同じ `try/finally`（root と一時 directory を消す。残った GameObject を破棄する） | test の寿命 | 既存の test assembly の参照のまま | なし | Unity の EditMode test（実 Content Directory を使わない） | 新規 約 290 |

AC6 の test の名前（`OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.` の後）: AC6a `CancelledObjectLoad_AsyncNativeCompletion_ReleasesLateTokenAndCloses`、AC6b `CancelledSceneLoad_AsyncNativeCompletion_UnloadsLateSceneAndCloses`、AC6c `CancelledInstantiate_AsyncNativeCompletion_DestroysLateInstanceAndCloses`、AC6d `AsyncNativeLoadFailure_IsForwardedAndSessionCloses`、AC6e `CancelledObjectLoad_LateNativeFailure_ReleasesNothingAndCloses`、AC6f `AsyncNativeLoadSuccess_CallerOwnsTokenUntilRelease`、AC6g `SceneCancelledAfterNativeCompletion_CleansUpOnceAndCloses` と `InstantiateCancelledAfterNativeCompletion_CleansUpOnceAndCloses`。

B の実装（commit `cd12b668`）の行数: backend 140、`BuildContentDirectoryIntegrationTests.cs` 506、`BuildContentDirectoryIntegrationTests.SameEntry.cs` 540（予想 約 270 を超えた）。500 行の超過は分割しない: `SameEntry.cs` は 1 つの `[UnityTest]` の凍結した順の case 列と、それだけが使う包み・予算の入れ子 class で、変更理由は 1 つ（このスライスの受け入れ条件）。包みを別 file にしても同じ test だけが使い、読む時に行き来が増える。既存の `BuildContentDirectoryIntegrationTests.cs` の 506 行は fixture の helper を切り出した結果で、既存の test 1 つと helper で、責務は増えていない。`ContentDirectorySession.cs`（774 行）と `ContentDirectorySessionTests.cs`（881 行）は base から 500 行を超えている既存の file で、このスライスは session の 3 つの load の method の待ち方を入れ替える（3 つの drain を 1 つの観測者にまとめ、行数はほぼ変わらない）だけで、test は別の partial の file に置くので、既存の大きさを分割する理由にしない（分割は別の変更理由）。

session の修正の配置の理由: 直す対象は session が native の task を待つ形そのもので、3 つの load の method と `DrainAbandoned*` が session の private にある。観測者も session の private に置く（session の外で同じ形を使う所は無い。§1 の Addressables の dedup は対象外）。新しい型や file にしない（実装 1 つで層を作らない）。test は既存の fake と root の helper を使うために同じ class の partial にし、既存の 881 行の file には足さない。

配置の理由: 新しい test は既存の fixture と片付け（`[UnityTearDown]`、`_folder`・`_copy`・`_deliveryRoot`）を同じ class で共有する必要があるので、同じ class の `partial` の別 file に置く。既存の file に足すと 500 行を超え、既存の大きな test と新しい case が 1 file に混ざる。別の class にすると片付けの経路を複写することになる。

## 4. 実装計画

- 変更対象: §3 の 6 file（Runtime は backend と session の 2 file）。
- 順序: (1) backend の `LoadObjectAsync` を直す（型の不一致の時は作った個体を解放する）。(2) fixture の helper を切り出し、既存の test が同じ手順で動くことを保つ。(3) 新しい test を書く。(1)〜(3) は revision 3 の Phase B が commit `cd12b668` で書いた（§6）。revision 4 の計画は (1)〜(3) を変えないので、B はその commit の上から続け、作り直さない。(4) session の取消の経路を下の形に直す。(5) AC6 の test を書く。(4) の前に (5) を書いて、直す前の session で AC6a〜AC6c・AC6e が赤、AC6d・AC6f・AC6g が緑になる事を T1 で見てよい（任意。判定の証拠は §5 の patch の run。行うなら §5 の P6 と同じく、test の完全名で 1 つずつ別の Editor process で流す）。
- session の取消の経路の直し方（revision 4。A3 で A2 の代替構成のレビューの推奨を採って、A1 の初稿の形から変えた。§5.1）:
  - 理想の形: native の 1 つの load の task を await するのは、発行した時から 1 つの観測者だけにする。結果の持ち主（呼出し側か、session の後始末か）は、終端の時点の 1 回の判定で決まる。呼出し側の待ちは取消で即座に終われ、native の task は終端まで観測者が待つ。source の実装（continuation を何個持てるか）に依らない。後始末は native の完了の側で走る。
  - 採る形（3 つの load の method に同じ形を当てる。名前は B が決める）:
    - 呼出し側の method は、native の呼出し（同期に投げれば今と同じく外の `try` で受ける）の後に、受け渡しの `UniTaskCompletionSource<T>`（以下 handoff）を作り、観測者を起動し、`ct.Register` で `handoff.TrySetCanceled(ct)` を呼ばせて（登録は method を抜ける時に解く）、`handoff.Task` を 1 回だけ await する。`Preserve()`・`AttachExternalCancellation`・`DrainAbandoned*`・`terminalCleanupOwnsCounter` は使わない（消す）。
    - 観測者は session の private の `async UniTaskVoid` 1 つ（3 経路で共有し、後始末の処理を引数で受ける）。起動の時に同期に `BeginOperation()` し、native の task を 1 回だけ await する。成功なら `_liveTokens` を足してから `handoff.TrySetResult(r)` を呼び、false（取消が先に勝った）なら `_liveTokens` を戻して後始末（Object は `native.Release`、Scene は `native.UnloadSceneAsync`、Instantiate は `CleanupAbandonedInstance`。失敗は今の drain と同じく `_failedCleanups` に足す）を走らせる。native が例外で終われば `handoff.TrySetException(ex)` を呼ぶ（false なら何もしない。解放する物は無い）。どの経路も finally で `CompleteOperation()` する。
    - 呼出し側の処理の数は今と同じく自分の区間を `BeginOperation`・`CompleteOperation`（finally で必ず）で数える。観測者は自分の分を別に数える。これで close は、呼出し側の区間と、観測者の終端と後始末の両方を待つ。
    - 呼出し側が結果を受けた後に `ct` が立っていた時の今の分岐（受けた token を解放して `OperationCanceledException`）は残す。`_liveTokens` は観測者が受け渡しの時に数えるので、この分岐は数を戻す。呼出し側は token を受けた時に数を足さない（二重に数えない）。
    - `UniTaskCompletionSource<T>` は状態を CAS で 1 回だけ確定し（UniTask の package の `UniTaskCompletionSource.cs` の `TrySignalCompletion`）、`TrySetException` は `OperationCanceledException` を取消として持つ。session の `_appendReleased` が同じ型を使う。
  - 他の候補と比べた理由:
    - native の task を 1 回だけ await して結果を `UniTaskCompletionSource<T>` へ写す helper を置き、`Preserve()` をそれに置き換えるだけにする（A1 の初稿の形。変更は約 15 行）: 2 回目の await は例外にならなくなるが、結果を受け取る口が呼出し側（`AttachExternalCancellation` の中の待ち）と `DrainAbandoned*` の 2 つ残り、持ち主は `AttachExternalCancellation` の中の先勝ちと呼出し側の catch の分岐の 2 か所で決まる。後始末は呼出し側の取消の continuation の上で始まり、取消が main thread の外で起きて、その時に結果が既に届いていれば、解放が main thread の外で走りうる（code の読み。今の base にもある性質）。理想の形から遠いので採らない。採る形では後始末の解放は native の完了の側で走る。ただし close（処理の数を最後に 0 にした所の `CloseNow`）は、別 thread で取消すと、その thread の上の呼出し側の finally で走りうる（base と同じ）。`ct` の取消は main thread で行う前提とし、別 thread の取消はこのスライスでも保証しない。
    - native の契約を「返す task は複数の await を許す」に変え、backend の側で包む: 不変条件を各 backend の実装者に押し付け、今回の欠陥が fake で隠れたのと同じ構図を残す。採らない。
    - drain が `operation.Status` を毎 frame 見て、`MemoizeSource` が保存した結果を読む（2 回目の await をしない）: 1 人目の待ちの `GetResult` に依る polling で、取消と完了の順の推論が不明瞭になる。採らない。
    - `AttachExternalCancellation` をやめ、呼出し側も native の終端まで待つ: 取消で呼出し側の待ちが即座に終わる今の振る舞い（既存の `CancelledSceneLoad_DrainsNativeCompletionBeforeUnregister` 等が見る）を変える。採らない。
  - 変えない事: 取消の後に完了した結果を session が解放する事、取消が native の load を止めない事、取消で呼出し側の待ちが即座に終わる事、close が全ての処理の終端を待つ事、`_failedCleanups` の再試行、処理の数が操作ごとに必ず 1 回だけ終端する事（今の `terminalCleanupOwnsCounter` が守る契約。変数の形は観測者の数え方に置き換わってよい）、後始末が終わるまで unregister しない事、native が同期に完了・同期に投げる経路と、入口で既に取消されている経路の今の振る舞い、main thread の前提。製品に test のための強制の unregister を足さない（test の失敗で片付けが終わらない時は、既存の test runner の隔離と停止で扱う）。新しい汎用の async の基盤・公開 API・台帳・cache・schema は変えない、例外の写し方（呼出し側は `OperationCanceledException` をそのまま、他を `ContentDirectoryException`（`OperationFailed`）に包む）。既存の fake の test（`UniTaskCompletionSource` を返す fake）も観測者を通るので、今と同じ結果になる事を見る。
- 新しい test の流れ（case の順は §2 の表の順で凍結する。patch の赤の位置がこの順に依る）:
  1. fixture を作って Full で 1 回 build し、`ContentTransportPublisher.Publish` と `LocalContentArtifactSource` で install する（HTTP の取得元と Incremental の build は既存の test が見るので使わない）。source の asset を消してから Play に入る（`SAMPLEGAME_CONTENT__RUNTIMEMODE=addressables`。既存の test と同じ）。
  2. session 1（cache なしの `AssetManagement`）で AC3a・AC3b・AC1・AC2a・AC2b・AC5・AC4 を走らせる（AC4 が close する）。
  3. session 2（cache を持つ `AssetManagement`、§2 の AC2c）で AC2c を走らせ、close する。
  4. Play を出る。
- B が直す既存の実装（`cd12b668`）の 1 点: `UnityContentDirectoryBackend.cs` のコメント「`BuildContentDirectoryIntegrationTests` が確かめている」は、AC1 以降が通るまで断定しない書き方（「が検証する」）にする。判定必須の test の合格の後に断定へ戻してよい。
- Phase B から Phase A へ差し戻す条件: `new Loadable<Object>(ref id)` が製品の経路で使えない（例外、別の実体を返す、片方の解放が他方を壊す）。AC3a の前提（2 つ目の委譲の入口で 1 つ目の実 backend の task が未完了）が unpatched の run で成り立たない。AC4・AC2c(3) で 60 frame の窓でも unload が観測できない（確認点の frame 数は B が 10 から 60 まで延ばしてよい。値は全ての case の確認点で共通にし、AC4・AC2c(3) で unload を観測した frame 数と使った値を §6 に書く。表の「10 frame」はその値に読み替える。確かめる強さは変わらない）。§3 に無い file・公開 API・asmdef の参照が要る。session の取消の経路が上の形で直らない（AC6a〜AC6g のどれかが直した session で通らない、または既存の `ContentDirectorySessionTests` の test が落ちる）。
- 対象外を維持する方法: Scene の経路（session の `LoadSceneAsync` の native の task の待ち方だけは上の形に揃える。Scene の二重 load・台帳の規則は変えない）・台帳・cache・`AddressableBackend`・`AssetManagement` の code に触らない。session は §3 の行に書いた所だけを変える。既存の test の assert を変えない。

## 5. テストとレビュー計画

- 単体テスト: backend の native の参照の持ち方は、Unity の native なしで意味のある test が書けないので実 integration の test で見る。revision 4 の session の取消の経路の修正（新しい中核ロジック）は、実 Content Directory を使わない fake の EditMode test（AC6a〜AC6g、§3 の新規 file）で見る。既存の session の fake の test は変えない。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.Editor.Build.BuildContentDirectoryIntegrationTests;OneStarMaker.Tests.Editor.Build.ContentInstallTestOperationTests;OneStarMaker.Tests.Editor.Build.EditorSnapshotCandidateIntegrationTests;OneStarMaker.Tests.Editor.Build.PurposeBuildIndexIntegrationTests;OneStarMaker.Tests.Editor.Build.RegisteredDirectoryRouteIntegrationTests;OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests;OneStarMaker.Tests.Editor.Build.ContentOverlaySessionTests;OneStarMaker.Tests.Editor.Build.AttachedAssetDirectoryTests;OneStarMaker.Tests.Editor.Build.OverlayDirectoryProviderTests;OneStarMaker.Tests.Editor.Build.RegisteredDirectoryProviderTests;OneStarMaker.Tests.Editor.Build.Units;OneStarMaker.Tests.Editor.Build.AttachedAssetDirectoryIntegrationTests;OneStarMaker.Tests.Editor.Build.OverlayRegistrationIntegrationTests;OneStarMaker.Tests.BuildContent.Distribution.ContentDeliveryFailureMatrixTests;OneStarMaker.Tests.Editor.Build.OverlayFromLocalEditsIntegrationTests`（実の `UnityContentDirectoryBackend` を使う既存の test と、`BuildContentDirectoryIntegrationTests` の片付けの口を直接使う `ContentInstallTestOperationTests`。revision 4 で、`ContentDirectorySession` を登録して load を通す test を検索で足した（`ContentDirectorySessionTests` 以降。`OverlayFromLocalEditsIntegrationTests` は実 backend の session の `LoadSceneAsync` を通し、build が 6 回で重いが、取消しない成功の経路の受け取り方も変えるので入れる。`OneStarMaker.Tests.Editor.Build.Units` は namespace の前方一致で、その下に `[Explicit]` の test は無い）。実 backend を使う `ContentUnitDemandCases`・`ContentUnitOverlayCases` は `[Explicit]` の harness の case（namespace `OneStarMaker.Tests.Editor.ContentUnits`）で、専用の script から流すので意図して除く）。
- 判定必須テスト:

  | 受け入れ条件 | test の完全名 |
  |---|---|
  | AC3a・AC3b・AC1・AC2a・AC2b・AC5・AC4・AC2c（全ての小 case。完了の記録の assert を含む） | `OneStarMaker.Tests.Editor.Build.BuildContentDirectoryIntegrationTests.SameEntryHeldByManyHoldersLoadsAndReleasesIndependently`（revision 3 の B が決めた名前。§6） |
  | AC6a〜AC6g | `OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.` の後に §3 の 8 つの名前 |
  | 既存の fixture の振る舞いを保つ | `OneStarMaker.Tests.Editor.Build.BuildContentDirectoryIntegrationTests.ScenePrefabTextureAndTwoRepresentationsBuildAndMoveAsOneDirectory` |
  | 既存の session の取消・drain の規則を保つ | `OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests` の既存の test 全部 |

  限定 run の filter: `OneStarMaker.Tests.Editor.Build.BuildContentDirectoryIntegrationTests;OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests`。実機の証拠（T3）: なし。
- 誤った実装の patch（patch の file は判定 C の担当が言明から書く。P1〜P5 の名指しの test は `SameEntryHeldByManyHoldersLoadsAndReleasesIndependently` で、限定 filter はその完全名。P6 の名指しの test は AC6a・AC6b・AC6c の 3 つの test で、class 全体の filter では流さない。P6 を当てた head で、3 つの test を完全名で 1 つずつ、別の Editor process で流す（3 run。閉じられない session が `ContentRevisionGate` の static の登録を process に残し、同じ run の後の test が `A content directory is already registered in this process.` の連鎖で落ちるため。§6 の T1 の後続 3 件と同じ）。赤と数えるのは、取消の後の close が上限の内に終わらない assert で落ちた時だけとし、登録の失敗は数えない。P1〜P5 も、patch で session が閉じられない時の連鎖の失敗を赤と数えず、限定 filter の 1 test の run を patch ごとに別の Editor process で流す。P1〜P5 は session を直した head に当てる）:

  | patch | 言明 | 受け入れ条件 | 失敗の message に許す AC の ID |
  |---|---|---|---|
  | P1 | `LoadObjectAsync` が新しい `Loadable` を作らず、`entry.Object` に `LoadAsync` を呼んでそれを持たせる（base の振る舞い） | AC3a、AC3b、AC1、AC2a、AC2b、AC2c | AC3a または AC3b（AC3a の「load の途中の再要求」の base の振る舞いは測っていない。途中なら通っても、AC3b の再要求は先行の参照が載ったままの 2 回目の load で、実測どおり失敗する） |
  | P2 | `InstantiateAsync` が copy を作った直後に元の prefab の `DirectoryAsset` を解放する（copy が元の asset の参照を持たない） | AC1、AC2a | AC1（AC3a・AC3b は copy の material を見ないので先に落ちない） |
  | P3 | 取消の遅れた cleanup（session の観測者の、取消が先に勝った時の後始末）が、自分の asset に加えて、自分より後に backend が返した同じ entry の生きている token があれば、それも解放する（過剰な解放。AC3b では包みの保留で、その token が必ず在る） | AC3b | AC3b |
  | P4 | `DirectoryAsset.Release` が `Loadable.Release` を呼ばない（参照の漏れ） | AC4 | AC4 |
  | P5 | 型の不一致の時に、作った個体でなく `entry.Object` を解放する | AC5、AC4 | AC5 または AC4（`entry.Object` の解放が例外になれば AC5、ならなければ漏れを AC4 が捕まえる） |
  | P6 | session の `LoadAssetAsync`・`LoadSceneAsync`・`InstantiateAsync` を base の二重の await の形に戻す（native の task を `Preserve()` して `AttachExternalCancellation(ct)` で待ち、取消されたら base の `DrainAbandoned*` と同じ処理がもう一度 await する） | AC6a、AC6b、AC6c | 3 つの test がそれぞれ自分の ID（AC6a・AC6b・AC6c）で落ちる事（3 経路それぞれで赤の理由を確かめる） |

  AC6d〜AC6g は patch を持たない回帰の test として残す（外部計画レビューの「代表 1 種で十分、patch の増殖は不要」を採った。§5.1）。AC6c の GameObject の観測は fake の instance の GameObject で、実 Content の instance の破棄は既存の Unity の test と AC1〜AC5 が見る保証であり、AC6c が確かめたとは書かない。

- 全回帰ゲートの適用除外: なし
- 全回帰ゲートの実行条件: `-WithGraphics` を付けて流す。
- 統合・Unity テスト: 上の起点 filter と判定必須。Unity を起動する担当は、起動の前に動いている Unity の process と空きメモリを確かめる（他の session が Unity を使っていることがある）。
- 操作・実行時・目視条件の検証経路: 対象なし（全て EditMode の integration test の中で、Play の出入りも test が行う）。
- 未知の操作経路の疎通結果: 2 つが未確認。初回確認は Phase B の T1（B が流す起点 filter の run）。(1) AC3a の前提（2 つ目の委譲の入口で 1 つ目の実 backend の task が未完了）。各 case の前の assert で台帳と copy が空なので native load は frame をまたぐと読む。AC3b の順は包みの保留で決まり、native の時間に依らない。(2) AC4・AC2c(3) の 10 frame の窓（実測は「`Release` の 5 frame 後に copy の material が `== null`」まで）。(1) が成り立たないか、(2) が 60 frame まで延ばしても成り立たなければ、§4 のとおり A へ戻す（(2) は 60 frame までは B が延ばしてよい）。revision 3 の B の T1 で (1) は成り立った（§6）。(2) は AC3b で止まったので未確認のまま、revision 4 の B の T1 で初めて見る。AC6 の経路（fake の native と EditMode の frame の待ち）は、既存の `CancelledInstance_DestroysUnownedGameObjectBeforeUnregister` が同じ待ち（`UniTask.WaitUntil`）を EditMode で通しているので既知とする。
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし
- 判定 C の照合 script の方式: なし（XML の test 名と結果、patch ごとの失敗の message を読む）
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`
- A0/A1 主担当・モデル・ベンダー: Claude（Anthropic）
- 独立レビュー・証拠の監査の担当: 行う（revision 4 で `risk: high`）。担当は各工程の開始時に選ぶ。Phase A は Anthropic の系列だけを使ったので、独立レビューと証拠の監査には、使えるなら Phase A・B・C に関与していない系列を充てる（[独立性](../../.agents/skills/osm-workflow/references/flow.md#独立性) の推奨）。
- 独立性の推奨（別系列）を満たせない場合の記録: 満たせない時は、その工程の記録に同じ系列である事と共通の盲点がありうる事を書く。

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
- revision 4（2026-12-16。Phase B の差し戻し（§6）を入力に、A1 から。新しい事実の分類は A 再開）:
  - 入力の決定（進行役、2026-12-16）: session の取消の経路の欠陥はこのスライスで直す（U12 の目的の S2・I1(c) は取消の直後の再要求と遅れた cleanup を含み、直さないと AC3b を判定できない。分けると AC3b を外した GO になる）。§3 に `ContentDirectorySession.cs` を足す。`async UniTask` を返す fake の test と誤った実装の patch を足す。並行処理の経路を変えるので risk を見直す。revision 3 の B の実装（commit `cd12b668`）は凍結した計画どおりなので使う。
  - A1 主担当: Claude（Anthropic）。目的・利用者の 2 欄は revision 3 から変えていないので、目的レビューはやり直さない（revision 1 の記録のまま）。
  - A2 の担当・入力版（どれも同じモデルの別の context の subagent、Claude・Anthropic。共通の盲点がありうる）:
    - アーキテクチャゲート: commit `af91d633` の clean detached checkout と、A1 の HANDOFF の固定 copy（sha256 `81abe4e1095d583a69a8e33bd6b5ccbb4f443a156e5f5f2177c5f0e9e4319801`）。A3 で設計を変えた後、同じ担当が修正差分を再レビューした（A3 案の固定 copy、sha256 `740fcd50c72060cc89127c203a74cb5e220dfa91e0708e5be043bfa583237f0c`、と A1 の copy からの diff）。
    - 代替構成（`risk: high` の追加。初稿を見ない）: 同じ checkout と、A0 の抜粋（§1 と §6「Phase A へ戻す事実」、sha256 `56a408a9bd42777317744cee4ca14789070bd4c405581f50c9262139e26c65e3`）だけ。初稿の HANDOFF は読んでいない。
  - A3 統合担当・採否: 主担当（Claude、Anthropic）。根拠は `ContentDirectorySession.cs` と UniTask の package（`MemoizeSource`、`AttachExternalCancellation`、`UniTaskCompletionSource<T>`）で確かめた。
    - 代替構成の推奨（1 つの観測者が native を 1 回だけ await し、handoff の `TrySetResult` の成否で持ち主を 1 回で決める。初稿の形は受け取る口が 2 つ残り、後始末が取消した側の thread で始まりうる）: 採用。初稿は「受け取る口が 1 つ」を理想に掲げながら、比較で差を「書き直しの量だけ」として退けていた。§4 の採る形と比較を書き直し、§3 の session の行を変えた。代替構成の test の案のうち、取消の後の native の失敗（AC6e）と、取消しない成功の持ち主（AC6f）を採った。fake の source が `OnCompleted` の回数を数える案は不採用: `async UniTask` の fake で 2 回目の await は close の hang として赤になり、製品と同じ source の形で見られる。後始末の失敗の再試行は既存の `CancelledSceneCleanupFailure_RetainsRegistrationUntilRetry` が観測者を通るので足さない。同じ形の欠陥の `AssetManagement.LoadBackendAssetDedup` は §2「ここでは答えない問い」へ。
    - アーキテクチャゲート 1 回目（阻害なし）: 重要 1（§8 が risk `normal` のまま）は採用し直した。軽微: 起点 filter に `OverlayFromLocalEditsIntegrationTests` が無い → 採用、AC6d の紐付けが I2 の除外と合わない → 採用（S3 だけにした）、取消の後の native の失敗の AC が無い → 採用（AC6e）、文書の形の崩れ → 採用、harvest に session の欠陥が無い → 採用（§0）。
    - アーキテクチャゲート再レビュー（阻害なし）: 重要 1（結果を受けた後に `ct` が立っていた分岐の `_liveTokens` の戻しは revision 4 で 3 経路の数え方が変わるのに、守る AC が無い）は採用し、AC6g（Scene と Instantiate）と P13 を足した。軽微: 別 thread の取消で close が main thread の外で走りうる（base と同じ）→ 採用、§4 に前提として書いた。P11 の名指しの明記 → 採用。§5.1 の記録 → この節。P10 で AC6d も落ちる → 記録だけ（判定は名指しの AC6e で読む）。
    - 影響する A2 観点の再レビュー: アーキテクチャゲートは上のとおり修正差分を再レビューした。AC6g・P13 と軽微の修正はその再レビューの指摘の修正案をそのまま採った物で、再々レビューはしない。代替構成の担当は推奨が採られたので再レビューしない。目的レビューは 2 欄を変えていないのでやり直さない。
  - 外部計画レビュー: 未（revision 4 の A3 案を Draft PR #300 で受ける）。

- 外部計画レビュー 2（revision 4 の前の範囲への所見、PR #300 のコメント、2026-12-16、head `af91d633`。静的なレビュー）: 判定は A 再開と同じスライスでの修正に賛成、Runtime は backend と session の 2 file を基本の上限、これ以上の横断設計は要らない。進行役が revision 4（`19a3b992`）と照合して A3 で採否に分けた:
  - native の task を 1 回だけ await し、複数の待ち手を許す `UniTaskCompletionSource<T>` へ移す private の helper、全ての終端の転送、持ち主は呼出し側か後始末の一方だけ: revision 4 の観測者の形がこれに当たる。採用済み。
  - `terminalCleanupOwnsCounter` と後始末の再試行の契約、`CompleteOperation` は 1 回、後始末まで unregister しない、同期の完了と既に取消済みの経路、main thread の前提、製品に強制の unregister を入れない: §4「変えない事」に明記した。
  - 3 経路を一緒に直し、Scene は取消の後の unload と counter の終端だけ: revision 4 のまま。
  - `async UniTask` の fake、3 経路の取消の後の完了、遅れた失敗を代表 1 経路: AC6a〜AC6c と AC6e が当たる。採用済み。Unity なしの test で実 GameObject の破棄を確かめたと書かない: §5 に明記した。
  - patch は二重の await へ戻す代表 1 種で十分、増殖させない: 採用。revision 4 の P6〜P13 を、3 経路をまとめて base の形へ戻す P6 の 1 つにし、3 つの test がそれぞれ自分の ID で落ちる事を求める。AC6d〜AC6g は patch の無い回帰の test として残す（A2 の再レビューが求めた AC6g・P13 のうち P13 はここで外した。AC6g の test は残す）。
  - risk の再評価: revision 4 の `high` のまま（規約どおり独立レビューと証拠の監査を行う）。
  - backend のコメントの「確かめている」: 採用。§4 で B に直させる。
  - Addressables の経路の同じ形・Player・他の系への helper の展開: 記録に留める（revision 4 の §2 のまま）。
  - 影響する A2 観点の再レビュー: 要らない。採ったのは外部計画レビューの指摘で、patch の削減と文言の明記だけ。責務・依存・公開面は revision 4 と同じ。
- 再確認のコメント（PR #300、2026-12-16 12:57 UTC、head `af91d633`。revision 4 の公開の前の静的なレビュー）:
  - 完了通知の再入と所有権: 採用（今の形で足りる）。観測者は `_liveTokens` を足してから `TrySetResult` を呼び、その成否で持ち主を決めた後に通知の後の状態を変えない。観測者の `CompleteOperation()` は `TrySetResult` の後（呼出し側の continuation が同期に走った後）になるが、token の所有権は通知の前に決まっている。処理の数が 1 残る間に呼出し側が `CloseAsync` を呼んでも観測者の終端を待ってから閉じる。追加の競合 test は足さない（外部計画レビュー 3 の確認と同じ）。
  - 赤の試験の隔離: 採用。§5 の patch の run を test の完全名ごとの別の Editor process にした。製品に強制の unregister は足さない。
- 外部計画レビュー 3（revision 5、PR #300 のコメント、2026-12-16、head `f4fae992`。静的なレビュー）: 判定は 1・2 を書き足せば凍結してよく、再レビューは要らない。
  - 1（P6 は class の filter では 3 経路の赤を確かめられない）: 採用。§5 の P6 を完全名ごとの 3 run にし、赤は close の上限の assert の失敗だけと数える。§4 の (5) の任意の赤の確認も同じ流し方にした。
  - 2（12:57 UTC の再確認の採否が無い）: 採用。上の記録。
  - 3（10 frame の窓が足りない時に A へ戻さず延ばせるようにする）: 採用。§4 の差し戻しの条件を「60 frame でも unload を観測できない」にし、B が共通の値で延ばしてよいとした。
  - 4（PR 本文の要約が revision 3 のまま）: 採用。進行役が PR 本文を直す。
  - 進め方: 凍結の後に A へ戻すのは §4 の差し戻しの条件に当たった時だけ。新しい懸念は I1・I2 を破る具体的な順序を示せなければ記録だけして止めない。Player・Domain Reload 有効・Addressables の同じ形は「測っていない」と記録し、GO を Player での保証と読まない。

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
- この節は revision 3 の Phase B の記録で、revision 4 の計画の入力にした。revision 4 の Phase B の結果はこの下に足す。

### revision 6 の Phase B（2026-12-16）

- 状態: 完了。implementation head `831045a3`（`cd12b668` の上。§4 の (4)・(5) と backend のコメント）。担当: Claude（Anthropic）、非対話の session。差し戻しの条件には当たらなかった。
- 実装した物:
  - `ContentDirectorySession`: `LoadAssetAsync`・`LoadSceneAsync`・`InstantiateAsync` から `Preserve()`・`AttachExternalCancellation`・`terminalCleanupOwnsCounter`・3 つの `DrainAbandoned*` を消し、§4 の形にした。private の `AwaitThroughObserver`（handoff を作り観測者を起動し、`AwaitHandoff` を返す）、`AwaitHandoff`（`ct.Register` で `TrySetCanceled(ct)`、method を抜ける時に解く。handoff を 1 回 await）、観測者 `ObserveNative`（`async UniTaskVoid` 1 つを 3 経路で共有。後始末を引数で受ける）の 3 つ。観測者は起動の時に同期に `BeginOperation()`、native を 1 回 await、成功なら `_liveTokens` を足してから `TrySetResult`、false なら戻して後始末（失敗は `_failedCleanups`）、native の例外は `TrySetException`、finally で `CompleteOperation()`。呼出側の「結果を受けた後に `ct` が立っていた」分岐は残し、3 経路とも `_liveTokens` を戻す（Scene・Instantiate は呼出側の増加を消したので戻しを足した）。呼出側の区間は今と同じく finally で必ず `CompleteOperation()`。§3 の「観測者 1 つ」に対し、呼出側の待ちを包む private の helper 2 つを足した（3 経路の同じ手順を 1 か所にするため。新しい型・file・公開面は無い）。775 行（予想 約 780）。
  - `UnityContentDirectoryBackend` のコメント: 「確かめている」を「Editor 6000.6.9f1 の実測にあり、製品の経路の上では `BuildContentDirectoryIntegrationTests` が検証する」にした（§4。判定 C の合格の後に断定へ戻してよい）。
  - `ContentDirectorySessionTests` を `partial` にした（881 行のまま）。`ContentDirectorySessionTests.Cancellation.cs`（新規、338 行）: §3 の 8 つの test 名で AC6a〜AC6g。3 つの load の method が `async UniTask<T>` で test の `UniTaskCompletionSource<T>` を 1 回 await する fake の native、Object と Scene の entry を持つ root と一時 directory・texture・fake の instance を片付ける fixture、`UniTask.Yield` を 1 回ずつ上限 600 frame まで待つ helper。失敗の message は全て `[AC6x]` で始まる。close の上限の失敗の message は「…close が 600 frame の内に終わらない」。
- 機械検査: `pwsh tools/contract-audit.ps1` 違反 0（commit の前の working tree）。`docs-audit` はこの HANDOFF の更新の後に流した。compile は T1 の run で通った（下の 1 回目の compile error を直した後。触った file の `warning CS` は log に無い）。
- T1（2026-12-16、6000.6.9f1、`-WithGraphics` なし、見張り `watch-unity-run.ps1` 越し。run は repo の `TestResults` の下で git 管理外）:
  - 1 回目（§5 の起点 filter）: compile error 2 件（新しい test file に `using OneStarMaker.Runtime.AssetManagement;` が無く `SceneLoadOptions` が解決しない）で test は走らなかった。直した。
  - 2 回目（同じ filter）: Unity が `PurposeBuildIndexIntegrationTests` の content の build（player script の compile）の途中で `mono-2.0-bdwgc.dll` の access violation（`0xc0000005`、Windows の Application の log の 22:41 の APPCRASH）で落ち、`results.xml` が無く step `failed`。落ちる前に新しい test は AC4 と AC2c(3) の unload の log まで進んでいた。落ちた test が残した `unity/Assets/OneStarMakerGenerated/` の fixture は消した。repo の文書に同じ crash の記録は無い。
  - 限定 filter（§5 の判定必須の filter）: step `passed`・exit 0・自然終了。34 件全部 `Passed`（AC6 の 8 test、既存の session の test 全部、`SameEntryHeldByManyHoldersLoadsAndReleasesIndependently`、`ScenePrefabTextureAndTwoRepresentationsBuildAndMoveAsOneDirectory`）。
  - 3 回目（起点 filter、変更なしで crash の再現を見る 1 回だけ）: step `passed`・exit 0・自然終了、384 件全部 `Passed`、約 20 分。crash は再現しなかった。原因は調べていない（1 回の再実行で止めた。後の run で同じ症状が出たら、この記録と突き合わせる）。
- §5 の未確認の初回確認: (1) AC3a の前提は今回の head でも成り立った（AC3a の assert が通った）。(2) 10 frame の窓は延ばさずに足りた。限定 run の log で、AC4 は最後の handle を離した後 2 frame、AC2c(3) は追い出しの後 1 frame で prefab・material・texture が unload された。確認点の値は表のとおり 10 frame。
- 任意の (5) 先行の赤の確認（§4）: 行っていない（判定の証拠は §5 の P6 の run）。
- 未実行: 誤った実装の patch の run（P1〜P6。判定 C）、全回帰（全回帰ゲート）。

- 進行役の test の修正（2026-12-16、commit `e328e69c`。発見 C の §7 の「P1 の AC3a の経路は確かめられない」を受けた）: AC3a の `await instantiate`・`await load` に上限が無く、P1 で native の待ちが終わらない形なら `[Timeout]` で落ちて message が case の ID を持たない（判定定義で赤と数えない）。2 つの取得の終端を既存の `WaitUntilBoundedAsync`（1800 frame）で待ってから await する形にした（3 行の追加。製品の code と他の case は変えない）。T1 は流していない（判定 C の限定 run が初めて流す）。この修正の差分は発見 C・独立レビューとも読んでいない（test の待ちの上限だけで、受け入れ条件・手順を変えない）。

## 7. Phase C

### 発見 C（2026-12-16）

- 種別: 発見 C。担当: Claude（Anthropic）、非対話の新しい session（実装・計画の session の会話を持たない）。
- 入力: implementation base `ee0cc367` から head `831045a3` の完全 diff（`git diff ee0cc367 831045a3`。10 file、+1320 / -127）、§0〜§6、§6 の T1 の記録。evidence bundle は作っていない（取得案内は未生成のまま。発見 C は commit 固定の diff で読んだ）。Unity は使っていない。
- 機械検査（head `831045a3` と同じ tree の HEAD で）: `pwsh tools/contract-audit.ps1` 違反 0（検査 1〜9、警告 0）。`pwsh tools/docs-audit.ps1` 違反 0（警告 7 件は検査 3 の「§7/§8 が埋まっている」で、この HANDOFF を含む既存の HANDOFF に出る。exit code に影響しない）。
- 構造適合（§3 の責務マップと照合）:
  - `ContentDirectorySession.cs`（774 → 775 行）: 3 つの load から `Preserve()`・`AttachExternalCancellation`・`terminalCleanupOwnsCounter`・`DrainAbandoned*` が消え、観測者 `ObserveNative`（`async UniTaskVoid` 1 つ）が入った。§3 の「観測者 1 つ」に対し、呼出側の待ちを包む private の `AwaitThroughObserver`・`AwaitHandoff` が増えた（§6 に B が記録）。private で、新しい型・状態・公開面・依存は無く、§4 の「名前は B が決める」の範囲と読む。counter の関数・`ReleaseToken`・`CleanupAbandonedInstance`・`_failedCleanups`・close の経路は diff に無い（変えていない）。
  - `UnityContentDirectoryBackend.cs`: `LoadObjectAsync` だけが変わり、型の不一致の時は作った個体を解放する。コメントは §4 の指示どおり「検証する」。
  - `BuildContentDirectoryIntegrationTests.cs`: fixture の作成を `CreateFixture(bool)` へ移しただけで、既存の test の手順と assert は同じ（`git diff -w` で、移した行は同じ文）。`ContentEnvNames` の共有と `partial` 化。
  - `ContentDirectorySessionTests.cs` は `partial` の 1 語だけ。新しい 2 file はどちらも `#nullable enable`、asmdef の変更は無い。
  - 行数の警報: `BuildContentDirectoryIntegrationTests.SameEntry.cs` 540 行は 非分割妥当（§3 の B の判断に同意。1 つの `[UnityTest]` の凍結した順の case 列と、それだけが使う包み・予算の入れ子 class で、変更理由は 1 つ）。`ContentDirectorySession.cs` と `ContentDirectorySessionTests.cs` の 500 行超は base から在る（このスライスが作った劣化ではない）。
- 受け入れ条件と test の照合: §2 の 2 つの表の手順を test の code と 1 行ずつ照合した。AC3a〜AC2c は表の順（`SameEntryCaseOrder`）、各 case の前の台帳・copy の assert、完了の記録の assert、case の ID 付きの message（`RunCaseAsync` が assert 以外の例外も ID 付きの失敗にする）、包みの (i)(ii)、cache の作り方が表どおり。AC6a〜AC6g は 8 つの名前が §3 と一致し、fake の 3 つの load が `async UniTask<T>` の method、上限 600 frame の `UniTask.Yield` の待ち、load の呼出し 1 回の assert、`[AC6x]` の message が §2 どおり。
- 失敗経路（session の観測者。§4「変えない事」と I2・S3 に照らして読んだ。main thread の前提）: 成功（観測者が `_liveTokens` を足してから `TrySetResult`、呼出側は数えない）、取消が先（`TrySetResult` が false で数を戻して後始末、失敗は `_failedCleanups`）、native の失敗（`TrySetException`、取消が先なら何もしない）、結果を受けた後の取消（3 経路とも呼出側が後始末して数を戻す）、同期の完了・同期の取消（AC6g の形。`ct.Register` が登録の中で同期に `TrySetCanceled` を試み、受け渡しが先に済んでいれば何もしない）、native の同期の throw（観測者を起動する前に外の `try` が受ける）。どの経路も観測者の finally の `CompleteOperation()` が 1 回で、呼出側の区間も finally で 1 回。受け渡しは必ず `AwaitHandoff` が 1 回 await するので、観測されない例外は残らない。I1・I2・S3 を破る順序は見つからなかった。
- 誤った実装の patch の言明の読み（head `831045a3` の code で、限定 filter に入る事・誤りへの到達・assert）:
  - P2 → AC1: 赤になる経路を読めた。copy ごとの個体が直後に解放されるので、AC1 で 2 つ目の copy の material・texture は確認点で `== null`（AC4 が示す unload の速さ）。AC3a・AC3b は copy の material を見ず、AC3a の Load の handle は自分の個体を持つので先に落ちない。
  - P3 → AC3b: 経路を読めた。包みの保留で、遅れた cleanup の時点に再要求の token が必ず生きており、それも解放されると全ての参照が落ち、確認点の `AssertDependenciesAlive(... handle.Value ...)` が `[AC3b]` で落ちる。
  - P4 → AC4: 経路を読めた。AC3a〜AC5 は「残る」側だけを見るので通り、AC4 の `AssertUnloadedWithinCheckpointAsync` が `[AC4]` で落ちる。
  - P5 → AC5 または AC4: 経路を読めた。`entry.Object.Release()`（このスライスの後は一度も load されない個体）が投げれば session が `OperationFailed` に包み AC5 の code の assert が落ちる。投げなければ作った個体が漏れて AC4 で落ちる。同じ id の他の個体の参照を落とす形なら AC5 の copy の assert で落ちる。どれも許した ID。
  - P6 → AC6a・AC6b・AC6c: 経路を読めた。取消の時点で base の drain の 2 回目の `await` が `MemoizeSource` 越しに `async UniTask` の source の 2 つ目の continuation を登録して投げ、drain の finally が走らない（§6 の eval と同じ形）。close は 600 frame の上限の assert で `[AC6x] 取消の後の close が 600 frame の内に終わらない` で落ちる。それより前の assert（取消、close が未完了、unregister 0 回）は base の形でも通る。
  - P1 → AC3a または AC3b: 確かめられない（判定 C の patch の run に残す）。AC3b は実測（載っている間の 2 回目の `LoadAsync` が失敗する）どおりなら `[AC3b] 予期しない例外` で落ちる。AC3a の「load の途中の 2 回目の `LoadAsync`」の native の振る舞いは測っていない。例外なら `[AC3a]` で落ちるが、native の待ちが終わらない形なら、AC3a の `await instantiate`・`await load` に上限が無いので `[Timeout]` で落ち、message が AC の ID を持たない（判定定義では赤と数えない）。code の読みで、そうなるとも、ならないとも示せない。
- 現在の問いを阻害する指摘: なし。
- 後続スライスへ移送する指摘: なし（Addressables の `LoadBackendAssetDedup` の同じ形は §2 で既に記録済み）。
- 判定 C への申し送り（指摘ではない）: P6 の patch は、head では `_liveTokens` を観測者が数えるので、base の形へ戻す時は呼出側の加算（Object は await の直後、Scene・Instantiate は return の直前）と、Scene・Instantiate の「結果を受けた後の取消」の分岐に head が足した数の戻しも base に戻す（3 経路を base の形に揃える。§5 の言明どおり）。
- findings ledger: 阻害・重要の指摘は無い。上の 2 つの記録（helper 2 つの追加、`SameEntry.cs` の 540 行）は軽微・obvious・accepted（B の §6・§3 の記録と同じ判断。修正なし）。
- 実行したテスト: なし（発見 C は Unity を使わない。§6 の T1 を入力にした）。
- 未確認: P1 の AC3a の経路（上）。動作確認は §5 で対象なし。

### 判定 C（2026-12-16）

- 種別: 判定 C。担当: Claude（Anthropic）、非対話の新しい session（実装・計画・発見 C の session の会話を持たない）。実行担当と判断担当を兼ねる。
- 入力: 引き継ぐ commit `ca6c920d`（implementation head `e328e69c` から HANDOFF だけの差分。`git merge-base --is-ancestor` と `git diff --stat` で確かめた）。PR #300 の状態ブロックは引き継ぐ commit・base・head とも一致。§0〜§8。
- 結果（2026-12-16 の時点）: **判定 C 未完了**（GO でも NO-GO でもない。2026-12-17 に下の「判定 C の完了」で GO）。受け入れ条件の test は全部 Passed で、誤った実装の patch は全部、許した ID で赤だった。ただし限定 run の 2 回とも Unity が自然終了せず、見張りが XML の完成の後に止めた。Harness README の停止規則は、強制停止の取得を成功証拠にしない（例外は全回帰ゲートだけ）。同じ規則で追加の取得は 1 回に限ったので、3 回目は取っていない。製品の欠陥は見つかっていない。
- 機械検査（`ca6c920d` の clean な tree）: `pwsh tools/contract-audit.ps1` 違反 0・警告 0（検査 1〜9）。
- 実行（6000.6.9f1、`-WithGraphics` なし（§5 の凍結のまま。T1 の限定 run と同じ条件）、`tools/Harness/watch-unity-run.ps1` 越し。run は 1 本ずつ別の Unity process。開始の前に他の Unity の process は無かった。生の記録は evidence bundle）:

  | run | filter | step | 件数 | 終わり方 | 名指しの test と message |
  |---|---|---|---|---|---|
  | 限定 1 | §5 の限定 run の filter | passed / 0 | 34 件全部 Passed | XML 完成の後に既知の終了 stall。見張りが止めた（stopConfirmed、runnerExitedAfterStop、stall-note あり） | §5 の判定必須の 10 test（新しい test、AC6 の 8 test、既存の fixture の test）と既存の session の test が全部 Passed |
  | 限定 2（停止規則の 1 回の追加取得） | 同上 | passed / 0 | 34 件全部 Passed | 同じ症状で見張りが止めた | 同上 |
  | P1 | 新しい test の完全名 | failed / 1 | 1 件 Failed | 自然終了 | `[AC3a] 予期しない例外: … ObjectLoadOperation<Object> … is being awaited multiple times.` |
  | P2 | 同上 | failed / 1 | 1 件 Failed | 自然終了 | `[AC1] 2 つ目の copy の sharedMaterial が null` |
  | P3 | 同上 | failed / 1 | 1 件 Failed | 自然終了 | `[AC3b] 遅れた cleanup の後の再要求の handle の prefab が破棄されている` |
  | P4 | 同上 | failed / 1 | 1 件 Failed | 自然終了 | `[AC4] 最後の handle を離した後 10 frame 以内に unload されない（prefab False、material False、texture False）` |
  | P5 | 同上 | failed / 1 | 1 件 Failed | XML 完成の後に終了 stall で見張りが止めた | `[AC4] 最後の handle を離した後 10 frame 以内に unload されない（…）`（`entry.Object.Release()` は投げず、作った個体が漏れた側） |
  | P6（AC6a） | AC6a の完全名 | failed / 1 | 1 件 Failed | 自然終了 | `[AC6a] 取消の後の closeが 600 frame の内に終わらない` |
  | P6（AC6b） | AC6b の完全名 | failed / 1 | 1 件 Failed | 自然終了 | `[AC6b] 取消の後の closeが 600 frame の内に終わらない` |
  | P6（AC6c） | AC6c の完全名 | failed / 1 | 1 件 Failed | 自然終了 | `[AC6c] 取消の後の closeが 600 frame の内に終わらない` |

  全 run で compile error 0。P1〜P5 の XML は新しい test 1 件だけ、P6 の各 XML は名指しの 1 test だけを持つ。各 run の後に patch を戻し、working tree が clean である事を確かめた。
- patch の書き方（言明からの読み。evidence bundle に file）: P1 は `LoadObjectAsync` で `entry.Object` に `LoadAsync` する（base の形）。P2 は Instantiate の直後に元 prefab の `DirectoryAsset` を解放する。P3 は session の Object の経路で、呼出側へ返した token を（logical key・表現・token で）覚え、観測者の取消が先に勝った後始末が、自分の token に加えて同じ entry の生きている token を全部解放する（「自分より後に backend が返した」を「後始末の時点で生きている同じ entry の token」で近似した。AC3b では各 case の前に台帳が空なので、それは再要求の token だけで、言明と同じ物になる）。P4 は `DirectoryAsset.Release` が `Loadable.Release` を呼ばない。P5 は型の不一致の時に `entry.Object` を解放する。P6 は session の file を base `ee0cc367` の形へ戻す（`git diff e328e69c ee0cc367` の session の差分。発見 C の申し送りの `_liveTokens` の戻しも base に戻る）。
- 照合（判定定義）: P1〜P6 は全部、名指しの test を `Failed` にし、message が §5 の表で許した AC の ID を持つ（P1 は AC3a、P2 は AC1、P3 は AC3b、P4 は AC4、P5 は AC4、P6 は 3 run がそれぞれ AC6a・AC6b・AC6c で、赤は close の上限の assert）。発見 C の「未確認」だった P1 の AC3a の経路は、load の途中の 2 回目の `LoadAsync` が例外になる形で、`[AC3a]` で落ちた。限定 run は 2 回とも表の test が全部 XML に在って `Passed` だが、上のとおり強制停止の run である。
- P5 の run も強制停止の run である。赤の読みは完成した XML の message で、成功証拠の扱いとは別だが、証拠の監査が読めるように記録する。
- 終了 stall の記録: 停止規則の「最初の 1 回だけ限定調査」は行っていない（原因の調査はせず、自然終了の run を得るための取り直しを 1 回だけ行った。その前に意図を driver の log に書いた）。症状は既知の物と一致する（XML 完成の後、thread 1 つで CPU 時間が増え続ける）。10 run のうち 3 run（限定 2 回と P5、どれも実 Content Directory の build を含む約 3 分以上の run）で起きた。Phase B の T1 の限定 run（同じ filter）は自然終了していた。
- 現在の問いを阻害する指摘: なし（製品・test の欠陥は無い）。
- 後続スライスへ移送する指摘: なし。
- owner に返す事項（価値判断。担当では決められない）: 限定 run の自然終了の証拠が無い事をどう扱うか。
  - 足りない判断: 強制停止の run を判定 C の成功証拠に読むかは、runner の成功契約の例外を広げる事で、owner が全回帰ゲートに限って決めた例外（flow.md、2026-12-09）の範囲の外にある。
  - 選択肢 A（推奨）: 全回帰ゲートの例外と同じ条件（症状が既知の終了 stall と一致、XML の完成の後に止めた、自分の run の Unity だけを止めた、止めた後に runner が終わって step が在る、見張りの summary が `stopConfirmed`・`runnerExitedAfterStop` が真、stall-note を同じ証拠に入れた）を満たす限定 run を、このスライスの判定 C の証拠に読む。今ある 2 run が条件を満たすので、追加の Unity の実行なしで GO にでき、証拠の監査へ進める。理由: 合否に効くのは XML の test の結果で、終了の stall は全テストの後に起き、結果を書き換えない。2 run とも同じ 34 件 Passed。
  - 選択肢 B: 例外を広げず、自然終了の限定 run を取り直す。停止規則の追加取得の上限（1 回）を超えるので、owner が回数か条件（例: `-WithGraphics`、他の時間帯）を決める。stall がまた起きれば同じ所で止まる。
  - 選択肢 C: 限定 run の判定を全回帰ゲートの通過で代える。全回帰ゲートは受け入れ条件の証拠に使わない規則（flow.md）を変える事になるので推奨しない。
- owner に返す事項への決定（進行役、2026-12-17）: 選択肢 A。owner の常設の決定（2026-11-30、owner「どうせ強制終了は起きるから、それで証拠にならないと言ってたら全部証拠になってない」。停止規則で止めた run も、XML と記録が揃っていれば証拠として扱い、取り直しを求めない）が判定 C の run にも当たるので、owner へ改めて返さない。限定 run の 2 回と P5 の run は、選択肢 A の条件（症状が既知の終了 stall と一致、XML の完成の後に止めた、自分の run の Unity だけを止めた、止めた後に runner が終わって step が在る、見張りの summary の `stopConfirmed`・`runnerExitedAfterStop` が真、stall-note を同じ証拠に入れた）を満たす限りで、判定 C の証拠に読む。取り直しはしない。強制停止の run であることは記録に残す。
- evidence bundle: ローカル固定済み（未昇格）。中身は全 10 run の `results.xml`・`unity.log`・`step.json`・`watch-summary.json`・`launcher.json`・runner の標準出力と標準エラー、限定 2 回と P5 の `stall-note.json`、P1〜P6 の patch、driver の script と log（81 file）。別 process の fetch で 81 file の取得と XML の閲覧を確かめた。証拠の監査用の bundle は作っていない（判定 C が未完了のため）。
- 判定必須のうち未実行: なし（全部実行した。限定 run の自然終了の証拠だけが無い）。

### 判定 C の完了（2026-12-17）

- 種別: 判定 C（判断担当）。担当: Claude（Anthropic）、非対話の新しい session（実装・計画・発見 C・2026-12-16 の判定 C の session の会話を持たない）。Unity は起動していない（取り直しはしない決定のとおり）。
- 入力: 引き継ぐ commit `18160716`（implementation head `e328e69c` から HANDOFF だけの差分。`git merge-base --is-ancestor` と `git diff --stat` で確かめた）。判定 C の evidence bundle を取得案内の reference と期待 hash で別 process から fetch した（81 file）。
- **結果: 判定 C GO**（head `e328e69c`。run を取った `ca6c920d` は製品と test の tree が head と同じ。`git diff --name-only e328e69c 18160716 -- . ':!docs'` は空）。
- 選択肢 A の条件の照合（限定 1・限定 2・P5 の 3 run。生の記録で確かめた）:

  | 条件 | 限定 1 | 限定 2 | P5 |
  |---|---|---|---|
  | 症状が既知の終了 stall と一致（`stall-note.json` の `kind` が `forced-stop-after-xml-complete`、thread 1 つで 30 秒に CPU 時間が増える） | 一致（約 30.0 秒分） | 一致（約 29.0 秒分） | 一致（約 30.1 秒分） |
  | XML の完成の後に止めた（`xmlCompletedAt` < 停止の `requestedAt`） | 15:04:31 < 15:07:02 | 15:10:17 < 15:12:48 | 15:20:13 < 15:22:44 |
  | 自分の run の Unity だけを止めた（止めた PID の親が今回の runner の PID、command line が今回の run の `results.xml` と filter、開始時に他の Unity なし） | 13216 ← 37732 | 37624 ← 15236 | 5440 ← 27140 |
  | 止めた後に runner が終わって step が在る（今回の invocation の step。runner の標準出力の step の path が run の directory と一致） | 在る（passed / 0） | 在る（passed / 0） | 在る（failed / 1） |
  | 見張りの summary の `watchExit` 0、`stopConfirmed`・`runnerExitedAfterStop` が真 | 満たす | 満たす | 満たす |
  | `stall-note.json` と見張りの summary を同じ証拠に入れた | 在る | 在る | 在る |

- 判定定義の照合（XML と message）: 限定 run は 2 回とも 34 件全部 `Passed`、root `Passed`、compile error 0。§5 の判定必須の test（`SameEntryHeldByManyHoldersLoadsAndReleasesIndependently`、AC6a〜AC6g の 8 test、`ScenePrefabTextureAndTwoRepresentationsBuildAndMoveAsOneDirectory`、既存の `ContentDirectorySessionTests` 全部）が XML に在る。P1〜P6 は全部、名指しの 1 test だけを持つ XML で `Failed`、message の先頭が許した ID（P1 `[AC3a]`、P2 `[AC1]`、P3 `[AC3b]`、P4 `[AC4]`、P5 `[AC4]`、P6 は `[AC6a]`・`[AC6b]`・`[AC6c]` の close の上限の assert）。P5 以外の patch の run は自然終了（`forcedStop` 偽、`watchExit` 0）。
- 機械検査（`18160716` の tree）: `pwsh tools/contract-audit.ps1` 違反 0・警告 0（検査 1〜9）。`pwsh tools/docs-audit.ps1` 違反 0（警告 7 件は検査 3 の既存の HANDOFF の物）。
- 強制停止の run である事の記録: 限定 run の 2 回と P5 は停止規則で止めた run で、自然終了の証拠ではない。stall の原因は分かっていない（調べていない）。生の記録は書き換えていない。
- 証拠の監査用の bundle: 作った（§0 の C' blind bundle の欄）。判定 C の所見・この節・§7 を含まない。中身は凍結した §1〜§5（`c06194cc`）、所見を含まない B の結果（`4731f80e` の §6。head の §6 と同じ）、HANDOFF を除く `ee0cc367..e328e69c` の完全 diff・stat・name-status と `831045a3..e328e69c` の差分、head の変更 file の全文と `AGENTS.md`、T0 の出力、C' 用決定記録（版 1。独立レビューの指摘への決定だけ）、判定の生証拠 81 file（bytes のまま。hash で照合）、README（中身の一覧と実行条件）。
- 現在の問いを阻害する指摘: なし。後続スライスへ移送する指摘: なし。owner に返す事項: なし。

### 全回帰ゲート

- 状態: **通過**（2026-12-17）。担当: Claude（Anthropic）、非対話の新しい session（検証の側の実行担当。実装の session ではない）。
- 対象: head `08530e53`（implementation head `e328e69c` から HANDOFF だけの差分。`git merge-base --is-ancestor` と `git diff --name-only e328e69c 08530e53 -- . ':!docs'` が空で確かめた）。作業ツリー clean。起動前に他の Unity は無し（見張りの `unityAtStart` も空）、空きメモリは物理 約 17.6 GB・commit 約 10.7 GB。
- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -WithGraphics -OutputRoot <repo>/TestResults/u12-full-regression-20261217`（空 filter の `pwsh tools/run-tests.ps1 -WithGraphics` を見張り越しに 1 回。sandbox 外）。
- step（今回の invocation `d1b03f7c`）: `status=passed`、`exitCode=0`、`failure` 空、`filter` 空、`withGraphics` 真、compile error 0、Unity の process の終了コード 0。
- 終わり方: Unity は自然終了（見張りの `watchExit` 0、`watchReason` `runner-exited`、`forcedStop` 偽、stall-note なし。`unity.log` の末尾は `Exiting with code 0 (Ok)`）。
- XML: total 4278 / passed 4221 / failed 0 / skipped 57 / inconclusive 0、root `Passed`。skipped 57 は Benchmark・ContentUnits・Player の end-to-end 等の既存の skip で、このスライスの変更とは関係しない（合否は failed 0 で読む）。
- 受容した失敗: なし（既知の課題との結び付けなし）。
- 所要: Unity の process 約 56 分（XML の実行 約 54.9 分）。
- 原記録: Evidence として stage した（§0 の evidence bundle の欄）。判定 C の evidence bundle と C' の blind bundle には入れていない。

## 8. Phase C'

- 状態（工程ごと）: 独立レビュー 完了（1 巡、阻害の指摘なし）、証拠の監査 PASS（1 巡、阻害の指摘なし）
- 証拠の監査（2026-12-17）: 担当は Codex CLI（OpenAI、`gpt-5.6-luna`、effort medium、新しい session、workspace-write の sandbox）。実装・判定に関わっていない系列。入力は判定 C の担当が作った所見を含まない bundle（取得案内は同一 PC の handoff-guides。進行役が fetch して中身を変えずに packet に写し、混入の grep で所見が無い事を確かめた）と、bundle の外の規則の写し（証拠の監査の役割、flow の全回帰ゲートの節、Harness の停止規則、強制停止の run についての owner の常設の決定とこのスライスでの当て方）。HANDOFF・PR・判定 C と発見 C の所見は渡していない。読んだ head: `e328e69c`。
  - 結論: PASS。限定 run の 34 件全部 Passed と判定必須の test の在り、P1〜P5 の各 1 test・別 process・許した ID（P1 AC3a、P2 AC1、P3 AC3b、P4 AC4、P5 AC4）、P6 の完全名ごとの 3 run の close の上限の赤（登録の連鎖を数えていない）、patch の中身と §5 の言明の一致、取った commit の tree が head と同じ事、実行条件が凍結どおりである事を、生証拠の行で確かめた。強制停止の 3 run（限定 2 回と P5）は、owner の常設の決定の条件（XML の完成の後、自分の run の Unity、停止の確認、runner の終了、stall-note）を満たす。
  - 後続の入力: 全回帰ゲートと `-WithGraphics` の検証はこの bundle の対象外（全回帰は別の工程）。
- 判定 C と証拠の監査の所見の突き合わせ（進行役、2026-12-17）: 矛盾なし。判定 C の GO の根拠（§7）と証拠の監査の確認は同じ生証拠の同じ値を指し、監査は判定 C に無い指摘を出していない。独立レビュー（§8 の上）と発見 C（§7）の後続の入力（Player・Domain Reload 有効・Addressables の経路、`Loadable` の参照の分離が Editor の実測に依る事）は §2「ここでは答えない問い」と同じで、harvest で program §10 の U12 の行に残す。外部実装レビューは owner が頼んでいない。全回帰ゲートへ進める。
- 独立レビュー（2026-12-16）: 担当は Codex CLI（OpenAI、`gpt-5.6-luna`、effort medium、新しい session、workspace-write の sandbox）。Phase A〜C に関与していない系列。入力は進行役が作った blind の packet だけ（凍結した計画 §1〜§5（`c06194cc` の HANDOFF から抜粋）、所見を含まない B の結果（commit・§3 との差・最終の T1 の件数・未実行事項）、HANDOFF を除く `ee0cc367..831045a3` の完全 diff、head `831045a3` の AGENTS.md と関係 file）。発見 C の所見・T1 の途中経過・PR は渡していない。読んだ head: `831045a3`。
  - 阻害として挙げた 1 件「P1〜P6 と全回帰が未実行で GO 判定不可」は、判定 C と全回帰ゲートがこれから行う工程の順で、実装の欠陥ではない。阻害として扱わない（進行役の決定）。
  - 確認できた範囲: load ごとの新しい `Loadable`、型の不一致で作った個体の解放、native の task の二重の await を避ける観測者、遅れた成功・失敗・結果を受けた後の取消の 3 経路の扱い、後始末の前に unregister しない構造、AGENTS.md の常時契約（nullable・偽 null・`Task.Delay`・依存の向き）、AC の ID・case の順・片付けの構成。
  - 後続の入力（重要。このスライスを止めない）: Player・Domain Reload 有効・Addressables の経路は未確認（§2「ここでは答えない問い」と同じ）。`Loadable` の個体ごとの参照の分離は Editor 6000.6.9f1 の実測に依る。同期の完了・取消の callback・`CloseAsync` の同時進行は静的な読みだけでは全ての順を排除できないので、AC6 と P6 の run の結果を証拠に残す。
  - 見られなかった範囲: test の実行（静的なレビュー）。


## 9. Phase D

未着手。
