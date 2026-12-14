# LAN の取得が進まなくなった時に開発者が次の操作を分かるようにする（S4-3b-4、Phase A）

program [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-3b-4 の行のスライス HANDOFF。§10 の U11 の (bv)（Wifi の切断・再接続の下の挙動）と (bx)（止まる server の後に Play を止める時の後片付けの順）を持つ。

## 0. メタデータ

- type: `slice`
- status: `C`（判定 C が GO、全回帰ゲートは通過（`ee0365cd`）。2026-12-15。§7「判定 C の結論」「全回帰ゲート」。次は Phase D）
- branch: `claude/s4-3b-4-lan-reconnect`
- implementation base commit: `647b7f9b`（develop。A1 を始めた時点。PR #286 のマージ）
- implementation head commit: `87d22626`（外部実装レビューの driver の指摘を反映した head。以後の記録 commit は docs だけ）
- A3 凍結記録（承認者・日付・対象 revision・承認の根拠）: owner、2026-12-14、revision 3（この記録を含む commit。SHA は tree の外で渡す）。根拠は owner の言葉「外部レビューでblockerなし、凍結しよ」。凍結の直前に、照合の試行で見つかった読みの分かれを本文で閉じた（§5.4。期待の答えは変えていない）
- risk: `normal`（revision 1 の `high` から下げた。理由: 取り直しの loop・待ち・届かない期間の状態を作らない。足すのは失敗の分類の印、log の行、取得の進みの観測で、供給の状態の移り変わりと停止の経路（lease の持ち主）を変えない。(bx) は今の停止の経路の確認で、製品の変更を予定しない。Phase B で停止の経路を直す必要が出たら、新しい事実として分類し risk を見直す）
- owner: TetsujiAoyagi
- created: 2026-12-14
- expires: 2027-01-31
- harvest to: [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「単位の追加」「取得元と取得」「まだ保証しないこと」、[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「別の PC から LAN で取る（Editor、6000.6.9f1）」、[Harness README](../../tools/Harness/README.md)「実機の検証の scenario」（接続を切る規則）、program §8 の行と §10 の U11
- Phase A snapshot の取得案内・状態（必要な場合）: 不要（Git 外の補助 file を A2 に渡さない）
- Phase B result snapshot の取得案内・状態: 不要（実装は commit で固定する。T1 の原記録は §6 の要約だけで、引き渡さない）
- evidence bundle の取得案内・状態: 判定 C の evidence bundle 1（task `s4-3b-4-lan-reconnect`、192 file。判断担当の固定物、限定 run と patch の run、実行担当の出力、照合の結果、T3 の run `judge-c1` の記録と `evidence/`、完全 diff）は ローカル固定済み（未昇格）。取得案内は git 管理外の取得案内の置き場の `s4-3b-4-lan-reconnect/s43b4-judge-evidence-guide.md`（main checkout の置き場）。判定 C の判断担当が別 process の fetch と必須 file の閲覧を確かめた。別 session の取得の確認は未実施
- C' blind bundle の取得案内・状態: 未生成
- 引継ぎ票（2026-12-15、Phase D の進行役）: 次は Phase D の harvest と HANDOFF の削除。owner は 2026-12-15 に「外部レビューさせて blocker なし。Phase C も問題なければ、そのまま全回帰、Phase D やってマージして後始末して」と指示した。外部実装・判定 C の再レビュー（PR #290 の comment、読んだ head `ee0365cd`）は阻害なしで、判定 C の GO を支持した。全回帰ゲートは `ee0365cd` で通過。Evidence の保存・引渡しの確認は進行役が済ませた（判定 C の bundle は別 session の fetch を確かめた。全回帰ゲートの原記録は stage と fetch を確かめた。取得案内は main checkout の Git 外の置き場。日次清掃の `schedule status` は passed）。担当がする事: §0 の harvest to の各文書へ、このスライスで確かめた恒久の知見だけを観測として写す（既存の契約を緩める読みを残さない。今の code と照合する）。program の §8 の S4-3b-4 の行を完了にし、§10 の U11 の (bv)・(bx) を、閉じた事と残した事（取得全体の締め切り、再 Play の頻度が問題になった時の評価など）に書き直す。この HANDOFF を削除し、HANDOFF への参照を grep で全件直す。`docs-audit` と `contract-audit` を通して記録 commit を 1 つ切る（push しない）。製品の code と test は変えない。必要な権限: 文書の編集と機械検査だけ。owner は夜間で答えられない。確認を求めず、push・PR の本文・マージ・後始末は進行役が行う。停止規則: 恒久の知見が code と食い違う所を見つけたら、写さずに最終の応答で報告する。引き渡さないもの: なし。

## 1. 目的と対象外

- 目的: 開発者が LAN の取得元から content を取って Editor で Play している間に取得が進まなくなった時、Play したまま何も進まず何をすればよいか分からない状態を無くし、開発者が作業を再開できるようにする（Play を止めてやり直す事を、再開の手段に含む）。
- 利用者: 別の PC が LAN の HTTP の取得元で配る content を、自分の PC の窓のある Editor で取得して Play する開発者（取得する側。Wifi の PC を含む）。製品の利用者（Player）ではない。
- 目的の置き直しの記録: revision 1 の目的は owner の原文「開発者が LAN の取得元から content を取っている間に network が一時的に切れても、つながり直した後に手で Play をやり直さずに取得と遷移が続く（または、続けられない事が分かる形で止まる）ようにする。」だった。2026-12-14 に owner が PR #290 の comment（外部計画レビューの再評価）で「自動復旧を前提にしない。Play を止めてやり直す事も合理的な解。最も避けたいのは、Play したまま取得も遷移も進まず、開発者が何をすればよいか分からない状態」と示し、chat で上の文への置き換えと最小案を承認した。
- 対象外:
  - 自動の取り直し（要求の組・先読み・Play の前の取得のどれも）。先読みが失敗した後の復旧は次の Play に任せる（今のまま）。
  - Player が LAN から取ること（S4-5）。cloud の取得元、認証、途中からの再開（range の取得）。
  - 取得元を切り替える・足す・選び直すこと。別の revision へ進むこと。
  - SceneDirector の遷移の PoNR を変えること、遷移を巻き戻すこと、Play を自動で止める・やり直すこと。
  - Game view の overlay などの専用の UI、事前取得の推奨や自動化（要る時は S5 の [EDITOR_WORKFLOW_PROGRAM.md](EDITOR_WORKFLOW_PROGRAM.md) の入力にする）。
  - 少しずつ bytes を送り続けて無通信の期限に当たらない server の下の、取得全体の締め切り（U11 に残す。§2.5）。
  - 2 台を超える構成（U11 の (bw)）、共有 folder の取得元（U11 の (ac)）、cache の lock の中の HTTP の待ち（U11 の (bn)）、並列の取得（S4-4b-10）。
- 現況（develop `647b7f9b`）:
  - **観測（S4-3b-2 の判定 C の `U2` の 1 回目、2026-12-14）:** 取得する PC Y の Wifi が約 7 秒切れた間に始まった単位の要求の組は、配る PC X へ GET を出さずに約 1.7 秒で `NotFound`（`No origin could deliver the target`）で終わった。Title → Home の遷移（`CandidatePreparationFailed`）も失敗し、60 分のあいだ取得も遷移も起きなかった。
  - **取得元:** `HttpContentArtifactSource` は接続できない・期限（応答 30 秒・無通信 30 秒）・2xx と 404 以外・redirect・途中の切断を `ContentDeliveryException(TransportFailure)` で投げ、404 だけを「無い」にする。401・403・5xx も `TransportFailure` になる（`ContentArtifactSource.cs` の status の分岐）。応答しない server は、無通信の期限で 30 秒の内に失敗になる。黙って待ち続けるのは、少しずつ bytes を送り続ける server の時だけである。
  - **調停:** `ContentAcquisition` は取得元ごとの試行を `ContentAcquisitionResult.Attempts`（段・取得元・outcome・理由）に残す。全ての取得元に届かなかった時も、404 で「無い」と答えた時も、結果の状態は同じ `NotFound` で、理由は `No origin could deliver the target <revision>.` だけである。
  - **単位の供給:** `ContentUnitSupply` は組の取得が失敗すると、待ち手を `ContentUnitSupplyException`（状態と `result.Reason`）で失敗させる。組の record と log の 1 行（`[ContentUnits] supply …`。失敗は `LogWarning`、他は `Log`）は組の終わりにだけ書き、失敗の欄は例外の message だけで、取得元ごとの attempts を写さない。組の始まりの行は無い。供給は取得の進みの口（`IProgress<ContentUnitAcquisitionProgress>`）を使っていない（`AcquireLeasedAsync` に口が無い。`AcquireAsync`・`AcquireHeldAsync` には在る）。先読みは 1 回失敗したら、その供給の寿命の間は始めない。
  - **Play の入口と遷移:** `RegisteredUnitsProvider.PrepareAsync` が `EnsureRegisteredAsync` を待ち、失敗は `ContentRequestLoader` が `CandidatePreparationFailed` で包む（`ContentResolutionException` の message は解決の結果と拒否の理由で、内の例外の message を含まない）。Title は「スタート」で `SwitchScene(Title → Home, CancellationToken.None)` を呼び、失敗を `ZLogError(ex, "Title → Home 失敗 {ex.Message}")` に書く。ZLogger の出力先は JSON の file と stream だけで Unity の Console への出力先が無い（`AppLoggerFactory.cs`）ので、この行は Console に出ない。`SceneDirector.SwitchSceneCore` は PoNR の後の `AddScene` の例外を catch せず、log も書かずに呼び手へ投げる（`finally` は表示を閉じるだけ。`SceneDirector.Transitions.cs`）。よって Title → Home の経路で Console に出る失敗の行は、供給の `[ContentUnits] supply …` の `LogWarning` の 1 行だけである。この行は機械の読む欄（`batch=`・`kind=`・`units=`・`state=`・`deliveredBytes=` ほか約 15 欄）の後の末尾の `failure=` に例外の文が入るので、Console の一覧で読めるのは `state=Failed deliveredBytes=0 …` までで、warning の表示を切った Console では何も見えない（`SceneDirector.Loading.cs` の incremental load の失敗は catch して `Debug.LogError` で書き、Play は続く。この経路が単位の供給に当たるかは未確認で、T3 の R1 で記録する）。`SceneDirector` は PoNR の後に Title を unload してから Home を足すので、Home が失敗すると空の画面が残る。
  - **Play の前の取得（host）:** `ContentAcquireLauncher`・`ContentUnitAcquireStep` は Play の前に base（目的 build、または単位の起動の組）だけを取る。全ての単位を Play の前に取る操作は無い（Delivery 窓の `Prepare` も起動の組まで）。
- UC ごとの利用者の入力:

  | UC | 利用者が選ぶ・入れるもの | 機械が決めるもの | 誰がいつ決めるか | 目的からの正当化 |
  |---|---|---|---|---|
  | U-1 LAN の取得元から Play する（今のまま） | 取得元の URL（`OSMContentOrigin.json`）、Play の操作 | 取得の対象、取得元の当たる順 | 開発時の宣言（URL）、実行時の操作（Play） | 既存。このスライスは足さない |
  | U-2 取得を待っている間に、待つか止めるかを決める | なし（Console を読む） | 始まりの行と進みの行の内容と時点 | 既定値（進みの行の最短の間隔 5 秒） | 目的の「何も進まず分からない状態」を、新しい操作を足さずに無くす |
  | U-3 取得が失敗した時に次の操作を知る | Play を止めてやり直す（既存の操作） | 失敗の分類、取得元ごとの理由、次の操作の文 | 自動導出（分類） | 目的の「作業を再開できる」。再開は既存の操作だけで行う |

## 2. 意思決定と受け入れ境界

### 2.1 理想の形と、そこからの距離

| 持ち手 | 知ること・持つ責任 | 理想の形 | 距離 |
|---|---|---|---|
| 取得元（`HttpContentArtifactSource`） | 1 回の要求が届かなかった事実と理由 | 失敗を正直に返す。取り直さない | 今の形のまま |
| 調停（`ContentAcquisition`） | 取得元ごとの試行の結果の集まり | 「全ての取得元に届かなかった」「取得元が無いと答えた」「整合性」「その他の確定」を機械で読める形で返す | 分類が attempts の outcome の文字列にしか無い |
| 単位の供給（`ContentUnitSupply`） | 組の始まり・進み・終わり。停止の経路 | 組の始まり・進み・失敗を、分類と取得元ごとの理由と次の操作つきで Console に出す。停止の後は書かない | 始まりと進みの行が無い。失敗の行に取得元ごとの理由と次の操作が無い |
| Play の入口・SceneDirector | PoNR の契約 | 変えない。失敗の後に空の画面が残っても、Console が次の操作を示せば目的を満たす | 無し（変えない） |
| game（Title） | 遷移を始めた事 | 変えない（供給の行が次の操作を示す） | 無し |

範囲:

1. 調停の結果の分類（取得元が尽きた枝で internal の印として結果に持つ。attempts の文字列を読み直さない。public の状態の値は変えない）。
2. 要求の組と先読みの失敗の record・log の行と例外の文に、分類、取得元ごとの最後の試行、次の操作を写す。
3. 要求の組の始まりの行と、取得の進みの行（bytes が進んだ時だけ、最短 5 秒の間隔）。新しい期限や timer を足さない。
4. 取得の途中と失敗の後に Play を止めた時の後片付け（U11 の (bx)）の確認。

### 2.2 このスライスが答える問い

LAN の取得元から単位を取る Editor の Play の中で取得が進まない・失敗した時、開発者が Console だけで「待てばよいか（取得が進んでいる）」「止めてやり直すべきか（失敗した。原因と取得元が分かる）」を区別でき、どの時点で Play を止めても次の Play で同じ content を取得して登録できるか。

### 2.3 進める最低条件

#### 不変条件

- **I1 分類は誤らない。** 失敗の分類は次の許可の列で決める: 単位の取得が取得元の尽きた `NotFound` で終わり、取得元ごとの最後の試行に照会の `Unavailable` か pre-read・install の `Unreachable` が 1 件以上あり、`Integrity`・`Threw`・`MismatchedEntry` が 0 件の時だけ「取得元に届かない」。全ての取得元が 404 なら「取得元に無い」、整合性の失敗が 1 件でもあれば「整合性」（届かない取得元と混ざっても）、他は今の状態の名前のまま「確定」。
  - 崩しうる経路: (a) 取得元が尽きた枝は 404 と接続の失敗の両方を `NotFound` にする。状態だけで分類すると 404 を「届かない」と読む。(b) 一部が 404・一部が届かない（混在）は「届かない」（届かない取得元が復帰すれば取れうる。次の操作の文は両方の取得元の理由を出す）。(c) 照会の `Unavailable` は `ContentAcquisitionRules.ForQuery` で `Unanswered` にまとまり、404 と同じ枝を通る（分類は調停が取得元ごとに持つ）。(d) 401・403・5xx は `TransportFailure` で「届かない」に入る。このスライスは HTTP の型を広げないので、「届かない」は「network・server・取得元の設定のどれか」と読める文にし、HTTP の status を含む取得元の理由をそのまま出す（status で「確定」に分けることは保証しない）。(e) directory の取得元の install の途中の file の欠けも `Unreachable` で「届かない」に入る。文は取得元の id と理由を出すので、directory の取得元でも読み違えない。
- **I2 長い正常な転送を失敗にしない。** 新しい期限・timer・上限を足さない。取得が失敗するのは今の期限（応答 30 秒・無通信 30 秒）と停止だけである。進みの行は bytes が進んだ時だけ書く（進まない取得に「進んでいる」と書かない）。
- **I3 停止の後に供給の行を書かない。前の Play の継続が次の Play に作用しない。** 始まり・進み・終わりのどの行も、main thread で書く時に停止を確かめ直す（今の `WriteLog` の規則）。進みの観測は停止の後に供給の状態を変えない。
- **I4 停止は資源を残さない（(bx)）。** 取得の途中（応答の head の前・body の途中）と失敗の後に Play を止めた時: 同期の保証（`Stop` の呼び出しの中）は今の停止の経路のままの 3 つ: 待ち手は停止の例外で返る（組の状態が終わりに書き換わる前の停止）か元の結果のまま（後の停止。`Finish` の `State != Running` の判定のまま）、main thread へ渡した組（`HandedToMain`）の lease を放棄して返す、以後の組を始めない。有限の期限での収束（Play の停止から 60 秒の内。§5.3 の照合の期限）: worker が持つ取得の lease を worker が自分の thread で返し（`ContentUnitSupply` の remarks の (a)）、取得する側の process の取得元への接続（`Established`・`CloseWait`・`FinWait*`）が 0 に戻り、`staging/` が空になり、`WhenWorkerDoneAsync` が終わる。次の Play は同じ単位を取得して登録できる。不完全な bytes を公開せず、索引の digest の pin を変えない（installer の規則のまま）。
  - 崩しうる経路: (a) 止まる server の試行の中の停止（13 章「取消」: 打ち切った読みは後で戻り、捨てた send・read は task の終わりに破棄する）。(b) session の停止の順（`ContentDirectorySession` が停止の最初で `Stop` を呼び、worker の終わりは待たない）。(c) 進みの観測の継続が停止の後に main thread へ渡る。(d) domain reload（13 章「まだ保証しないこと」の既知の crash。触らず、確かめない）。

#### 成立条件

- **S1 失敗に気づけて、次の操作が読める。** 要求の組の失敗では、今の機械の読む 1 行（`FormatLog`。書式と照合の script の入力は変えない）とは別に、人が読む行を 1 つ `LogError` で書く（Play が続けられなくなりうる失敗なので error。Console の一覧に見える行の頭から「何が（組の番号と単位）・分類・次の操作」の順で、取得元ごとの最後の試行（段・取得元の id・outcome・理由）はその後ろ）。`ContentUnitSupplyException` の文は今の頭（状態と理由）を変えずに、分類・取得元ごとの最後の試行・次の操作を後ろに足す（文の頭を assert する既存の test を変えないため）。先読みの失敗は Play が続くので、人が読む行を `LogWarning` で書く（S2）。次の操作の文は実在する操作だけを示し、呼び手の成り行き（供給は知らない）を断定しない:
  - 届かない: 「取得元の設定（`OSMContentOrigin.json`）の取得元（HTTP の server、または folder）が使えるか、この PC から届くかを確かめる。画面が進まない時は Play を止めてやり直す。」（取得元の種類に依らない文。どの取得元かは後ろの取得元の id と理由が示す）と、cache が保たれていれば、既に入った単位は次の Play で取り直さない事（追い出しや整合性の異常の後に取り直さない保証ではない）。
  - 取得元に無い: 「取得元が配る content の revision と、取得する revision が合っているかを確かめる。」
  - 整合性: 「取得元の content を配り直す。」
  - 確定（他）: 今の状態の名前と理由だけ（次の操作を推測で書かない）。
- **S2 先読みの失敗の行が影響を示す。** 先読みの失敗の人が読む行（`LogWarning`）に、分類と取得元ごとの理由と「この Play の間は先読みを止める。残りの単位は要求の時に取る」が入る。
- **S3 待っている事が分かる。** 要求の組が取得に入る時に始まりの 1 行（組の番号、単位、取得元の id の列、「取得元が応答しない時は、要求ごとに応答 30 秒・無通信 30 秒の期限で失敗の行が出る。待てない時は Play を止めてよい」）を `Log` で書く。要求が走っている先読みの仕事の後ろに並んだ時（要求は先読みに合流せず、その終わりを待つ。`ContentUnitSupply` の remarks「先読み」）は、並んだ時点で待ちの 1 行を要求ごとに書く。並んだ時点の要求は `_queue` の `Request` で、組（`Batch` と record の番号）は worker が `NextBatch` で作るまで無いので、待ちの行は組の番号を持たず、要求の単位と待っている先読みの単位を出す。後で複数の要求が 1 つの組にまとまっても、別の組に分かれても、始まりの行は組が取得に入る時の組ごとに 1 行のまま。要求の組と先読みの仕事の取得の間、届いた bytes が直前の報告より増えた報告で、前の進みの行（または始まりの行・仕事の始まり）から 5 秒以上たっていれば進みの 1 行（組の種類と番号、届いた bytes / 合計、単位の位置）を書く。増えない報告（最初の file を開いた時の 0 byte の報告、同じ値の報告）では書かない。取得元を切り替えて数が 0 から数え直す時は、切り替えた後に増えた報告から数える。開発者の読み方: 進みの行が続いていれば待つ。進みの行が出ない間も、各 HTTP の要求は今の期限で終わる。ただし 1 単位の取得は取得元ごとに複数の要求（照会の 2 本（head と `<rev>/transport.json`）、pre-read、install の file）を順に出し、それぞれが期限を持つので、失敗の行が出るまでに 60 秒を超えうる（期限の合計の上限は保証しない。§2.5）。
- **S4 やり直しが進む。** 失敗の後に Play を止めてやり直すと、前の Play で入った単位は `AlreadyInstalled` で取得元を呼ばず、残りの単位を取る。

### 2.4 受け入れ条件（A3 統合案。test の名前は仮で、完全名は凍結の前に固定する）

供給の test は時計（`_clock`）を注入して進め、`Task.Delay` を使わない。

| AC | 条件 | 検証 | 紐付け |
|---|---|---|---|
| AC1 | 要求の組の失敗で、機械の 1 行（`FormatLog` の書式は今のまま）と別に、人が読む行が `LogError` で 1 行出て、行の頭から組の番号と単位・分類・次の操作の順に並ぶ（`LogAssert.Expect` で水準と頭の文を見る）。先読みの失敗の人が読む行は `LogWarning`。分類の表: 全て届かない・全て 404・混在（404 と届かない）・整合性と届かないの混在・`Threw`・`MismatchedEntry`・directory の file の欠けの各行で、調停の印と、供給の例外の文と log の行の分類と次の操作の文が §2.3 の I1・S1 のとおり。取得元ごとの最後の試行が文に出る | EditMode（offline）、調停の印の表（`ContentAcquisitionRulesTests`・`ContentAcquisitionTests`）と供給の行ごとの case（`ContentUnitSupplyFailureReportTests`） | I1、S1 |
| AC2 | 先読みの失敗の行に分類、取得元ごとの理由、影響の文が出る | EditMode `ContentUnitPrefetchTests` に case を足す | S2 |
| AC3 | 要求の組の始まりの行が組ごとに 1 行。走っている先読みの仕事の後ろに 2 つの要求が並ぶ時、並んだ時点で要求ごとに待ちの行（組の番号なし、要求の単位と先読みの単位）が出て、先読みの進みの行も出る。2 つが 1 つの組にまとまる case と別の組に分かれる case で、始まりの行は組ごとに 1 行。偽の取得元が bytes を段階的に渡す時、進みの行は前の行から 5 秒以上たった増えた報告の時だけ出る（4.9 秒の増えた報告では出ない、5 秒で出る）。5 秒以上たった後の 0 byte の報告と同じ値の報告では出ない。取得元の切り替えで数が 0 に戻った後は、増えた報告から出る。長い転送（時計で 120 秒進める）は失敗にならない | EditMode `ContentUnitSupplyProgressTests` | S3、I2 |
| AC4 | 進みの観測の継続が停止の後に main thread で走っても行を書かない。始まりの行を渡した後の停止も同じ | EditMode `ContentUnitSupplyProgressTests` | I3 |
| AC5 | 2 単位の組の 1 つ目が入り 2 つ目が届かずに失敗した後、新しい session（次の Play）の同じ要求で、1 つ目は `AlreadyInstalled`、2 つ目だけを取る | EditMode `ContentUnitSupplyFailureReportTests` | S4 |
| AC6 | 模擬の server が要求の組の対象の単位の接続を、要求を読んだ後に応答せずに切る（§5.3）。「スタート」の時点で対象の単位が cache に無い事を record で確かめる。Console に始まりの行と、人が読む失敗の行が error で出て、Console の一覧に見える範囲（行の頭の 1 行目）で分類と次の操作が読める（決定記録 DR-1: Editor.log の人が読む行の 1 行目（最初の改行まで）に分類の印と次の操作の鍵の語が在る事を機械で見る。Console の一覧は message の 1 行目を出すので、これで足りる。画面の記録は取らない）。取得元の id と理由がその後ろに出る。Play を止めた後の接続 0・`staging/` 空。規則を外した次の Play が季節の Scene の stable まで進む | T3（1 台。`R1`） | S1、I4 |
| AC7 | 模擬の server が対象の単位を遅く送る（`bytesPerSecond`、全体で 120 秒より長い。実時間で足した期限（P7）を見つけるため）。進みの行が 5 秒以上の間隔で続き、失敗せずに季節の Scene が stable になる | T3（1 台。`R2`） | S3、I2 |
| AC8 | 止まる server（応答の head の前、body の途中）に要求の組と先読みが当たっている間と、失敗の後に Play を止める。止めた後の接続 0、`staging/` 空、log に停止の後の supply の行が出ない、次の Play の同じ単位の取得と登録が成功する（U11 の (bx)） | T3（1 台。`R3`） | I3、I4 |

### 2.5 ここでは答えない問いと所有する後続、スライス分割の判断

- 自動の取り直し（短い取り直し、届かない期間を共有する取り直し、先読みの再開）: U11 の (bv) に残す。要る時に owner が行を置く。revision 1 の設計と A2・外部レビューの指摘（停止と完了の順、取り直しの間の数え）は、その時の入力にする（§5.4）。
- 少しずつ送る server の下の、取得全体の締め切り: U11 へ（期限を足すと長い正常な転送を失敗にしうる。I2）。
- HTTP の 401・403 を「確定」に分けること: U11 へ（HTTP の取得口の型を広げる変更）。
- 遷移の巻き戻し・PoNR の後に取り直す口、Game view の待ちの表示、全ての単位を Play の前に取る操作: S5 の EDITOR_WORKFLOW_PROGRAM の入力。
- 2 台を超える構成（U11 の (bw)）、並列の取得（S4-4b-10）、Player（S4-5）。
- **スライス分割の判断:** 契機は「独立した変更理由の混在」（失敗の報告と進みの観測、(bx) の確認）。分けない: どれも同じ供給の log の口と停止の確かめ直しの規則（I3）を通り、T3 の道具（模擬の server の規則）も同じ。

### 2.6 owner の決定と、担当が決めた事

- owner の決定（2026-12-14、PR #290 の comment と chat）: 目的の置き直し（§1）、最小案（自動の取り直しをしない）、先読みの復旧は次の Play に任せる、SceneDirector と Title を変えない、専用の UI を作らない。revision 1 の D-1〜D-4 はこれで閉じた（D-1 は取り直さない、D-2 は今の画面のまま、D-3 は Console の行だけ、D-4 は Play の前の取得を含めない）。
- 担当が決めた事: 分類を調停の internal の印に置く（owner の comment の「Acquisition は分類」と同じ）、進みの行の最短の間隔 5 秒（無通信の期限 30 秒の内に 5 回まで出せ、Console を埋めない）、始まりの行を要求の組だけに出す（先読みの仕事は単位ごとに始まるので Console を埋める。進みの行は先読みにも出す。要求が先読みの後ろで待つ間に何も出ない状態を無くすため）、log の水準（機械の 1 行は今のまま。人が読む行は要求の組の失敗を `LogError`、先読みの失敗を `LogWarning`。Play が続けられなくなりうる失敗を warning の表示を切った Console でも見せるため。費用として、要求の組の失敗を注入する既存の test は Unity の test runner の未予期の error で落ちるので、Phase B で `LogAssert.Expect` を足す。Title の `ZLogError` は変えない）、2 台の case を合否に使わない（§5.3）。

### 2.7 判定定義と停止規則

- GO: §2.3 の不変条件と成立条件の全てを §2.4 の AC で示し、判定必須テスト（§5）が全て `Passed`、T3 の各 case が期待の観測を残す。
- NO-GO: どれかの AC の不成立、または不変条件を破る順序が見つかった。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録:
  - DR-1（2026-12-14、凍結の後。revision 3 の外部計画再レビューの軽微な確認による。合否の意味を変えない）: AC6 の「Console の一覧に見える範囲で読める」の確かめ方を、画面の記録ではなく、Editor.log の人が読む行の 1 行目の機械の検査に決めた（人間の判断が要る条件を足さない）。S1 の次の操作の文を取得元の種類に依らない文にし、cache の節を「cache が保たれていれば」に限った。§5.4 の「body の途中で切る決定的な case（R3）」は、R3 が転送の途中の停止の case である事に合わせて書き直した（切断による失敗は R1 の切り方で足り、`closeAfterBytes` の変種は足さない。自動の取り直しを作らないので、body の途中の切断に固有の復旧の主張が無い）。
- 本文へ転記した実装制約: テストで `Task.Delay` / `Thread.Sleep` を使わない（時計を注入する）、新規・編集する `.cs` の先頭の `#nullable enable`、`record` を使わない、公開 API のログ抽象（供給の log は今の `UnityEngine.Debug` の 1 行の形を続ける）、偽 null。

## 3. 責務マップ（A3 統合案）

| file | 責務 | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 現在行数 → 予想 |
|---|---|---|---|---|---|---|---|
| `Runtime/BuildContent/Distribution/ContentAcquisitionRules.cs` | 照会の `Unavailable` を取得元ごとの種別として持たせ（`Unanswered` の行動は変えない）、取得元が尽きた時の分類（I1 の許可の列）を表の 1 か所に置く | 分類の規則 | static | なし | internal | `ContentAcquisitionRulesTests` に表の行 | 135 → 約 165 |
| `Runtime/BuildContent/Distribution/ContentAcquisition.cs`・`ContentAcquisitionTypes.cs` | 取得元が尽きた枝で分類の印を `ContentAcquisitionResult` の internal の欄に入れる。状態・理由・attempts は変えない | 分類の記録 | 結果と同じ | Rules | internal の欄だけ | `ContentAcquisitionTests` に印の assert | 453 → 約 465、258 → 約 270 |
| `Runtime/BuildContent/Distribution/ContentUnitAcquisition.cs` | `AcquireLeasedAsync` に進みの口（省略可の引数）を足し、中の取得へ渡す | 進みの観測 | 既存 | 既存 | internal | 既存の test | 数行 |
| `Runtime/BuildContent/ContentUnitSupply.cs` | 要求の組の始まりの行、先読みの後ろに並んだ要求の待ちの行（`EnsureRegisteredAsync` の列に入れる所）、要求の組の失敗の人が読む行（`LogError`）と先読みの失敗の人が読む行（`LogWarning`）、要求の組と先読みの仕事の進みの観測（`_sync` の中で最後の行の時刻を `_clock` で持ち、5 秒以上なら main thread へ渡す。渡した継続は停止を確かめ直す）、失敗の例外に分類と試行を渡す | S1〜S3・I3 | 既存 | Records | internal | 新しい `ContentUnitSupplyProgressTests`・`ContentUnitSupplyFailureReportTests`、`ContentUnitPrefetchTests`。要求の組の失敗を注入する既存の test に `LogAssert.Expect` を足す | 685 → 約 740。500 行を既に超えている。分割しない理由: 足すのは log の口の呼び出しと進みの時刻 1 つで、状態は全て `_sync` の中にある。書式は Records へ出す |
| `Runtime/BuildContent/ContentUnitSupplyRecords.cs` | 人が読む失敗の行（頭から組の番号と単位・分類・次の操作、後ろに取得元ごとの試行）と待ちの行の書式、分類・取得元ごとの最後の試行の要約（`id:stage:outcome:reason`。段の値は `Target`（照会）と `Fetch`（pre-read と install）の 2 つだけで、pre-read と install はどちらも outcome `Unreachable` なので、要約では区別しない。区別は理由の文に任せる）・次の操作の文の書式、始まりと進みの行の書式、`ContentUnitSupplyException` の文の書式 | S1〜S3 | 既存 | 結果の型 | internal | 書式の test（照合の script の入力なので欄の順を固定） | 153 → 約 220 |
| `Tests/Editor/Build/Units/ContentUnitSupplyProgressTests.cs`・`ContentUnitSupplyFailureReportTests.cs`（新） | AC1・AC3〜AC5 | — | — | 偽の取得元に「bytes を段階的に渡す」「この単位だけ届かない」を足す | — | — | 新 約 200・約 250 |
| `tools/s43b-lan-server.ps1` | 規則に「要求を読んだ後に応答せずに接続を切る」を足す | AC6 の注入 | test の道具 | なし | — | — | 608 → 約 630 |
| `tools/s43b4-lan-outage.ps1`（新） | R1〜R3 の case（S4-3b-2 の driver の 1 台の形） | T3 | test の道具 | Harness の scenario の基盤 | — | — | 新 |
| `13-resource-system.md`・実測の事実・Harness README | harvest（供給の始まり・進み・失敗の行、分類、「まだ保証しないこと」の再試行の項の書き替え） | — | — | — | — | docs-audit | — |

public の状態の値と型は変えない。asmdef の参照は足さない。依存方向は今のまま（Distribution ← BuildContent の供給 ← Bootstrap）。SampleGame の code は変えない。`tools/s43b2-lan-cross-machine.ps1` の `U2` の前提（503 で先読みが止まる）は変わらない（取り直さないので）。

## 4. 実装計画

- 変更対象: §3。
- 順序: 分類（Rules の表と調停の印、表の test）→ 書式（Records）→ 供給の失敗の文 → 進みの口と始まり・進みの行 → 模擬の server の規則 → driver の case。
- Phase B から Phase A へ差し戻す条件: 分類を public の型に出す必要が出た、停止の経路（lease の持ち主、`Finish` の順）を変えないと I3・I4 を満たせない、T3 の (bx) が今の停止の経路の不具合を見せて製品の変更が要る（新しい事実として分類する）。
- 対象外を維持する方法: 取得元と調停の振る舞い（状態・理由・attempts・当たる順）は変えない（調停は internal の印を足すだけ）。供給の組の列・合流・先読みの停止の規則は変えない。

## 5. テストとレビュー計画

### 5.1 テストの段

- 単体テスト: 分類の表（I1 の経路ごとの行）、書式、供給（偽の取得元と時計の注入）。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.Editor.Build.Units` と `OneStarMaker.Tests.BuildContent.Distribution`（変えた型を参照する既存の test を検索で足す。失敗の文を assert する既存の test は文の頭を変えないので通る見込み。変わる物は Phase B で直し、理由を §6 に書く）。
- 判定必須テスト: 次の EditMode の test の限定 run と T3 の R1〜R3。全 EditMode 回帰は含めない（全回帰ゲートで流す）。
  - AC1: `OneStarMaker.Tests.BuildContent.Distribution.ContentAcquisitionRulesTests.ExhaustedClassification_FollowsThePermitList`、`OneStarMaker.Tests.BuildContent.Distribution.ContentAcquisitionTests.ExhaustedOrigins_CarryTheClassificationMark`、`OneStarMaker.Tests.Editor.Build.Units.ContentUnitSupplyFailureReportTests.RequestFailure_WritesHumanErrorLineFirst`、`OneStarMaker.Tests.Editor.Build.Units.ContentUnitSupplyFailureReportTests.ClassificationRows_MatchTheTable`（I1 の表の行ごとの case）
  - AC2: `OneStarMaker.Tests.Editor.Build.Units.ContentUnitPrefetchTests.PrefetchFailure_WritesHumanWarningLineWithImpact`
  - AC3: `OneStarMaker.Tests.Editor.Build.Units.ContentUnitSupplyProgressTests.RequestBatch_WritesOneStartLinePerBatch`、`OneStarMaker.Tests.Editor.Build.Units.ContentUnitSupplyProgressTests.QueuedBehindPrefetch_WritesWaitLinePerRequest`（まとまる case と分かれる case）、`OneStarMaker.Tests.Editor.Build.Units.ContentUnitSupplyProgressTests.ProgressLine_OnlyOnIncreaseAfterFiveSeconds`、`OneStarMaker.Tests.Editor.Build.Units.ContentUnitSupplyProgressTests.LongTransfer_DoesNotFail`
  - AC4: `OneStarMaker.Tests.Editor.Build.Units.ContentUnitSupplyProgressTests.AfterStop_WritesNoLines`
  - AC5: `OneStarMaker.Tests.Editor.Build.Units.ContentUnitSupplyFailureReportTests.NextSession_SkipsInstalledUnits`
- 誤った実装の patch（A3 で凍結。言明・受け入れ条件・名指しの test。patch の本体は判定 C が凍結版から作る。各 patch の下で名指しの test のどれか 1 つ以上が `Failed` になる事を判定 C が示す）:

  | patch | 言明 | AC | 名指しの test・検査 |
  |---|---|---|---|
  | P1 | 状態の `NotFound` だけで分類し、全て 404 を「届かない」にする | AC1 | `ExhaustedClassification_FollowsThePermitList`、`ClassificationRows_MatchTheTable` |
  | P2 | 整合性と届かないの混在を「届かない」にする | AC1 | 同上 |
  | P3 | 人が読む行と例外の文に取得元ごとの最後の試行を写さない | AC1 | `RequestFailure_WritesHumanErrorLineFirst`、`ClassificationRows_MatchTheTable` |
  | P4 | 次の操作の文を分類に依らず同じにする | AC1 | `ClassificationRows_MatchTheTable` |
  | P5 | 進みの報告が来るたびに行を出す（0 byte・同じ値の報告でも出す）、または 5 秒の間隔を守らない | AC3 | `ProgressLine_OnlyOnIncreaseAfterFiveSeconds` |
  | P6 | 進みの行・始まりの行の継続が main thread で停止を確かめ直さない | AC4 | `AfterStop_WritesNoLines` |
  | P7 | `_clock` を使わない実時間の期限（`CancelAfter`・timer）を取得に足す | AC7 | EditMode では見つけない（時計を注入するので）。判定 C の差分の検査（変えた Runtime の file に新しい `CancelAfter`・`System.Threading.Timer`・`Task.Delay`・`UniTask.Delay` が無い）と R2 の 120 秒より長い実の転送 |
  | P8 | 先読みの後ろに並んだ要求の待ちの行を、先読みの終わりまで書かない | AC3 | `QueuedBehindPrefetch_WritesWaitLinePerRequest` |
  | P9 | 次の操作を機械の行の末尾（`failure=`）にだけ置き、人が読む行を出さない | AC1、AC6 | `RequestFailure_WritesHumanErrorLineFirst`、R1 の照合 |
  | P10 | 要求の組の人が読む行を `LogWarning` で書く | AC1 | `RequestFailure_WritesHumanErrorLineFirst` |
  | P11 | 前の Play で入った単位を次の Play で取り直す（失敗した組の install を捨てる） | AC5 | `NextSession_SkipsInstalledUnits` |
- 全回帰ゲートの適用除外: なし。実行条件は `-WithGraphics`。

### 5.2 動作確認と判定 C の担当

- 動作確認: 1 台の case（R1〜R3）は B の出口で実行担当が 1 回ずつ。
- 独立レビュー・証拠の監査: `省略（risk: normal）`。

### 5.3 操作・実行時の検証経路

基盤は [Harness README](../../tools/Harness/README.md)「実機の検証の scenario」。1 台の case は X の 2 つの checkout（配る側の模擬の server と、取得する側の窓のある Editor）。

| case | 担当・環境 | 操作 | 観測と合否 |
|---|---|---|---|
| R1（AC6） | X の 1 台。模擬の server（loopback） | 単位の revision の Play。要求の組の対象の単位は「スタート」の時点で cache に無い物にする（先読みの最初の単位に 1 回だけの 503 を当てて先読みを止めておく。S4-3b-2 の `U2` と同じ手）。対象の単位の path に「要求を読んだ後に応答せずに切る」を当て、「スタート」を送る。失敗の行の後に Play を止め、規則を外して Play し直す。前提（対象の単位が cache に無い）が record で崩れた run は不成立 | 始まりの行、失敗の行（分類「届かない」、取得元の id と理由、次の操作）。停止の後の接続 0、`staging/` 空。次の Play で季節の Scene が stable、前の Play で入った単位は `AlreadyInstalled` |
| R2（AC7） | 同 | 対象の単位を `bytesPerSecond` で遅く送る（全体で 120 秒より長く。P7 を見つけるため） | 進みの行が 5 秒以上の間隔で続き、失敗の行が出ず、季節の Scene が stable |
| R3（AC8、(bx)） | 同 | 応答の head の前・body の途中で止まる規則に要求の組と先読みが当たっている間、と R1 の失敗の後に、Play を止める（各 1 回） | 止めた後の接続 0、`staging/` 空、次の Play の取得と登録が成功、log に停止の後の supply の行が出ない |

- 2 台が要らない理由: 実の Wifi の切断（経路が無く GET を出さない）と R1 の切り方（要求を読んだ後に切る）は socket の上で違うが、どちらも取得口の `TransportFailure` になり、照会の段で `Unavailable`、pre-read と install の段で `Unreachable` に落ちるので、調停より上の分類と行は同じ code を通る。このスライスは取り直さないので、interface が消えて戻る時の socket の振る舞い（half-open など）に依る主張を持たない。half-open で無通信の期限より長く塞がる経路が在っても、進みの行が出ない事で「待っても進まない」と読め、期限か停止で終わる。2 台の実の Wifi の切断は、要る時に観測の case として Y の実行担当が足す（合否に使わない）。
- 未知の操作経路と疎通: 模擬の server の「要求を読んだ後に切る」規則は未実装の検証の支援（Phase B で足す）。既存の規則（`times`、`status`、`stallBeforeHeaders`、`closeAfterBytes`、`bytesPerSecond`）は S4-3b・S4-3b-2 で疎通済み。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし。
- 判定 C の照合 script の方式: 判定 C の offline 実行（Console の log の file（Editor.log）の供給の行と driver の記録（操作・時刻・接続の数・`staging/` の一覧）を照合する script を、判定 C の担当が凍結版から書く）。照合が読む行の書式（Records の書式の契約。欄の名前と順、行の頭の印）:
  - 機械の行: 今の `[ContentUnits] supply batch=<n> kind=<Request|Prefetch> units=<a,b> state=<…> …`（書式は変えない）。
  - 人が読む失敗の行: `[ContentUnits] Unit request failed (batch <n>: <units>): <class> — <次の操作の文> | origins: <id>:<stage>:<outcome>:<reason>; …`。`<class>` は `unreachable`・`not-found`・`integrity`・`failed(<状態の名前>)` のどれか。先読みは頭が `[ContentUnits] Unit prefetch failed (batch <n>: <unit>)`。行の水準は Editor.log で行に続く呼び出し元の行（`UnityEngine.Debug:LogError (object)`・`UnityEngine.Debug:LogWarning (object)`）で読む。
  - 始まりの行: `[ContentUnits] supply start batch=<n> kind=Request units=<…> origins=<id,…>`。待ちの行: `[ContentUnits] supply wait units=<…> behindPrefetch=<unit>`。進みの行: `[ContentUnits] supply progress batch=<n> kind=<…> elapsedMs=<組の始まりからの ms（供給の `_clock`）> deliveredBytes=<d> totalBytes=<t> unit=<i>/<n>`。人が読む失敗の行の `origins:` は `; ` で取得元ごとに区切り、各取得元は最初の 3 つの `:` で `id`・`stage`・`outcome`・`reason` に分ける（`reason` は `:` を含みうる）。
  - 時点の読み方: Editor.log の行は時刻を持たないので、「停止の後」は driver が記録する Editor.log の byte の位置で決める。driver は Play の停止と次の Play の開始の操作の直前に Editor.log の大きさを記録し、「停止の後の供給の行」はその 2 つの位置の間の行とする（60 秒の期限は接続と `staging/` にだけ掛かり、log の検査には掛からない）。進みの行の間隔は `elapsedMs` の差（最初の進みの行は 0 からの差）、転送の全体は組の機械の行の `acquireMs` で測る。「進みの行が続く」は 2 行以上。次の操作の文の照合は、分類の印と、分類ごとの次の操作の文の鍵の語（`unreachable` は `OSMContentOrigin.json` と「Play を止めてやり直す」）を含むかで見る（文の全文と cache の節は AC1 の EditMode が見る）。成功の機械の行は今の `state=Succeeded`。
- 前提が崩れた run: R1〜R3 のどれも、§5.3 の操作の列の前提（R1 の対象の単位が cache に無い、R2 の転送の全体が 120 秒より長い、R3 の止める時点）が record で崩れた run は不成立とし、合格にも不合格にもしない。判定 C は不成立の case を取り直す。
- 停止の後の収束の観測の期限: Play の停止から 60 秒（I4 の有限の期限での収束。接続の数と `staging/` の一覧は driver が停止から 60 秒の内に 1 秒ごとに取り、最後の値で判定する）。
- 合成の場合と期待（A3 で凍結。判定 C は凍結版から script を書いた後、原記録の前にこの場合を合成して一度通す）:

  | 場合 | 条件 | 期待する答え |
  |---|---|---|
  | F1 | R1: 始まりの行、人が読む失敗の行（error、`unreachable`、次の操作、取得元の試行）、機械の行 `state=Failed`。開始の時点の record で対象の単位が cache に無い。停止の後 60 秒の内に接続 0・`staging/` 空。次の Play で季節の Scene が stable | 合格 |
  | F2 | F1 から人が読む失敗の行を除く（次の操作は機械の行の `failure=` にだけある） | 不合格（P9） |
  | F3 | F1 の人が読む失敗の行が warning | 不合格（P10） |
  | F4 | F1 で、開始の時点の record で対象の単位が既に cache に在る | 不成立（前提が崩れた run。合格にも不合格にもしない） |
  | F5 | R2: 進みの行が 5 秒以上の間隔で続き、転送の全体が 125 秒、失敗の行が無い、季節の Scene が stable | 合格 |
  | F6 | F5 で、隣り合う進みの行の間隔が 3 秒の所が 1 つある | 不合格（P5） |
  | F7 | F5 で、転送の全体が 90 秒 | 不成立（120 秒より長い前提が崩れた run） |
  | F8 | R3: 停止の後に供給の行が無い、停止の後 60 秒の内に接続 0・`staging/` 空、次の Play の取得と登録が成功 | 合格 |
  | F9 | F8 で、停止と次の Play の開始の位置の間に供給の行（進みの行）が 1 つある | 不合格（P6、I3） |
  | F10 | F8 で、停止から 60 秒の最後の値で接続が 1 残る | 不合格（I4） |
- 機械検査: `contract-audit`、`docs-audit`。
- A0/A1 主担当: AI（Claude Code、Anthropic）。

### 5.4 A2 の独立レビューと A3 の採否

- revision 1（取り直しの設計）の A2: 固定 base `647b7f9b66eae7a735fb9d09076b763f0849b6e2` の clean な detached checkout と HANDOFF の固定 copy（sha256 `bebdfe04ffa1a9e1536986f206c3df89a3f2478c5acfde16e3e2e3d76e20839a`）で、アーキテクチャゲート・目的レビュー（sha256 `f08b5294cd04dba48423e94d7d15a0590cf523414257b6dcc781933c833222aa`）・A0 だけからの代替構成の 3 件（Claude Code の subagent、`独立性制約あり`）。統合した revision 1 は commit `43b62b08`（PR #290）。その外部計画レビュー（PR #290 の comment、2026-12-14）は I2 の期間の終わり、完了と停止の順、取り直しの間の数え、分類の範囲を指摘し、続く再評価の comment が目的の置き直しを求めた。revision 2 は取り直しを作らないので、取り直しに固有の指摘は U11 の (bv) の入力に回した（§2.5）。取り直しに依らずに残る指摘は採った: 完了と停止の順と、同期の保証と有限の期限での収束の区別（I4）、HTTP の 401・403 を分けない事の明記（I1 の (d)）、directory の取得元での文（I1 の (e)）、転送の途中で Play を止める case（R3。body の途中の切断による失敗は R1 と同じ失敗の行の経路で、変種を足さない。DR-1）。
- revision 2 の A2（同一 PC なので commit しない）: 入力は上と同じ固定 base の clean な detached checkout と、revision 2 の HANDOFF の固定 copy（sha256 `d3645849705df2989ef6bfb9e595fa264b4d958b619d5bd858a14efd17165508`）。Claude Code の subagent（Anthropic の起草と同じ model の別 session、`独立性制約あり`）で、互いの指摘を渡していない。
  - **目的レビューのやり直し**（目的・利用者の 2 欄を変えたため）: 2 欄の原文だけ（sha256 `c47e0a4496e64097f059bca1825c0a2aa980d1415797d3713fec8ab371a8e1b0`）。revision 1 にも初稿にも関与していない担当。file を読まず、tool を使っていない。やり直しは 1 回目。
  - **アーキテクチャゲート**: 上の固定 base と HANDOFF copy。照合は一致。阻害 0 件、重要 4 件、軽微 3 件。
- A3 統合担当: AI（Claude Code、Anthropic。A0/A1 の主担当と同じ session）。採否:

| 出所 | 指摘 | 採否と理由 |
|---|---|---|
| ゲート 1（重要） | I4 の同期の保証は、取得中の組の lease を `Stop` の中で返さない（worker が自分の thread で返す）ので code と食い違う | 採用。同期の保証を待ち手・`HandedToMain` の組の lease・以後の組を始めない、の 3 つにし、worker の lease を有限の期限での収束へ移した |
| ゲート 2（重要） | 照会は 2 本の HTTP（head と transport.json）、その後に pre-read と install が続き、それぞれ期限を持つ。transport.json は進みに数えない。「30 秒で失敗の行」は誤り | 採用。S3 の読み方と始まりの行の文を「要求ごとの期限、合計は 60 秒を超えうる」に直した。合計の上限は保証しない（§2.5 の取得全体の締め切りと同じ後続） |
| ゲート 3（重要） | 0 byte の報告・単位の終わりの total の報告・取得元の切り替えで数が戻る。P5 と P7 を AC3 が見分けない | 採用。進みを「直前の報告より増えた報告」と定め、AC3 に 0 byte・同じ値・切り替えの case を足した。P7 を「実時間の期限」と定め、AC7 の転送を 120 秒より長くし、判定 C の差分の検査を足した |
| ゲート 4（重要） | 要求は走っている先読みに合流せず終わりまで待つ。遅い・止まった先読みの間は何も出ず、目的の状態そのもの | 採用。先読みの後ろに並んだ時点で始まりの行を書き、先読みにも進みの行を出す（S3、AC3、P8） |
| ゲート 5（軽微） | R1 の組が 1 単位なら、AC6 の S4（前の Play で入った単位を取り直さない）は何も示さない | 採用。AC6 から S4 を外した（AC5 が offline で示す） |
| ゲート 6（軽微） | Title の `ZLogError` は Console に出ない（ZLogger の出力先に Console が無い） | 採用。現況に書き、次の操作の文を Console に必ず出る供給の `LogWarning` の行に置く理由を §2.6 に書いた。`SceneDirector` の `Debug.LogError` は R1 で記録する |
| ゲート 7（軽微） | 段の値は `Target` と `Fetch` だけで、pre-read と install は区別できない。cache を読めない時は `AlreadyInstalled` の単位にも完了の報告が出る | 採用。要約の書式に段の値を明記した。cache を読めない時の完了の報告は 1 回だけの増えた報告で、取得は一瞬で終わるので、進みの行が 1 行余分に出うる事を許す（止まった取得を「進んでいる」と見せる誤りではない） |
| 目的レビュー | 保証: 有限の時間で止まったと判定、知らせに何が・なぜ・次の操作、やり直しを前の失敗が壊さない、Editor が固まらない、壊れた content で進まない、戻った時に沈黙しない、揺らぎで誤報しない、同じ知らせで Console を埋めない | 初稿に無い保証は無い。「有限の時間」は今の要求ごとの期限で満たし、合計の上限と少しずつ送る server は保証しない（§2.5。進みの行が出るので「待っても進まない」とは誤読しない）。他は S1・S3・S4・I2〜I4 に当たる |
| 目的レビュー | 作らない: timeout・再試行の設定、再試行の操作・UI、取得元の差し替え・自動の切り替え、自動回復だけに頼る作り、Player 向けの UI、配る側の監視、network の診断、差分取得、外部への通知 | 初稿はどれも作らない（§1 の対象外、§2.6） |

- revision 2 の外部計画レビュー（PR #290 の comment、2026-12-14、commit `1498a05f` を静的に照合）: 判定は修正後に凍結可。採否:

| 出所 | 指摘 | 採否と理由 |
|---|---|---|
| 外部 P1（凍結前） | `SwitchSceneCore` は PoNR の後の失敗を log に書かずに投げ、Title の `ZLogError` は Console に出ないので、Console の失敗は長い機械の 1 行の warning だけで、次の操作は末尾に来る。warning を切った Console では何も見えない。AC6 はこれを GO で通す | 採用。機械の 1 行とは別に人が読む行を足し（頭から何が・分類・次の操作）、要求の組は `LogError`、先読みは `LogWarning`（S1・S2、§2.6）。AC1 に水準と行の頭、AC6 に Console の一覧で読める事を足し、P9・P10 を足した。§1 の現況を code の読みで書き直した（incremental load の経路は R1 の確認として残す）。既存の test の `LogAssert.Expect` は Phase B の費用として §3 に書いた |
| 外部 P2（凍結前） | 並んだ時点の要求には組の番号が無く、複数の要求がまとまる・分かれる時の行の数が決まっていない | 採用。並んだ時点の行を「待ちの行」として別に定め（組の番号なし、要求ごとに 1 行）、始まりの行は組ごとに 1 行のまま（S3、AC3、P8） |
| 外部 P3 | R2 の転送の長さが §2.4（120 秒）と §5.3（30 秒）で違う | 採用。§5.3 を 120 秒より長くに揃えた |
| 外部 P3 | 次の操作の「Play を止めてやり直す」は、呼び手が生き残る経路では強すぎる | 採用。「取得元を確かめる。画面が進まない時は Play を止めてやり直す」と条件つきにした（S1） |
| 外部 P3 | 先読みの進みの行は要求が待つ間だけで足りる（採否は担当） | 不採用（今の案のまま常に出す）。待つ間だけにすると、先読みの進みの行を出すかを要求の列の状態で分ける条件が増える。5 秒より短い仕事は行を出さないので Console を埋めない |

- 凍結の直前の照合の試行（2026-12-14）: 主担当が F1〜F10 の場合と期待を固定した後、期待の列を除いた HANDOFF の copy（sha256 `ec3088876601bf5f7dc77d6e73c191db7684a496a8c5716fa19022ca3023382f`。盲検）を、revision 1〜3 の A2 と目的レビューに関与していない担当（Claude Code の subagent、同じ model の別 session）に渡し、計画だけから generator と checker を書いて `python -I` で一度通させた。主担当が出力を期待と突き合わせた結果: 一致 10 件、不一致 0 件、未実施 0 件。答えを変えうる読みの分かれ 5 件は全て採り、本文で閉じた（§5.3）: (1) R2 の転送の長さの前提が崩れた run を不成立とする規則を R1〜R3 の全てに広げた（F7 の期待「不成立」と本文を揃えた）。(2) Editor.log の行に時刻が無いので、「停止の後」を driver が記録する Editor.log の byte の位置で決め、F9 の条件を位置で書き直した（期待は変えない）。行の水準は続く呼び出し元の行で読む。(3) 「停止の後の供給の行」の範囲を停止から次の Play の開始までに決め、60 秒の期限は接続と `staging/` だけに掛かると書いた。(4) 進みの行に `elapsedMs` を足して間隔の起点を決め、転送の全体を機械の行の `acquireMs` で測り、「続く」を 2 行以上とした。(5) 次の操作の文の照合を分類の印と鍵の語にし、`origins:` の区切りを決め、成功の状態の名前を書いた。直した後に F1〜F10 の期待の文言と本文を突き合わせ、整合している（F9 の条件の文言だけを位置に直した）。この件数は試行した版の結果で、凍結版の検証ではない。試行が書いた script と合成の記録は捨てる（git にも snapshot にも入れない）。
- 影響する A2 観点の再レビュー: 要らないと判断した。revision 3 の変更は外部レビューの指摘をそのまま採った log の行と水準と文で、責務・依存・状態を足していない（待ちの行は列に入れる所で書くだけ）。revision 2 の A3 の変更もゲートの指摘をそのまま採った物で、新しい責務・依存・状態を足していない（足した始まりの行の時点と先読みの進みの行は、ゲート 4 の提案そのもの）。目的・利用者の欄は A2 の後に変えていない。

## 6. Phase B 実装結果

担当: AI（Claude Code、Anthropic）。§4 の順序で実装した。Phase A へ差し戻す条件（public の型の追加、停止の経路の変更、(bx) の不具合）には当たらなかった。

### 実装（§3 の file ごと）

- **調停の分類**（`ContentAcquisitionRules.cs`・`ContentAcquisition.cs`・`ContentAcquisitionTypes.cs`）: `ContentOriginFailureKind` に `Absent`（404）を足し、`ForQuery` の種類を `NotFound` → `Absent`、`Unavailable` → `Unreachable`、他（`Threw`・`MismatchedEntry`・`MissingDigest`）→ `Unanswered` に分けた（行動は全て次の取得元へ進むのまま）。許可の列は `ClassifyExhausted`（internal の `ContentExhaustedClass`: `Unreachable`・`Absent`・`Integrity`・`Settled`）の 1 か所。調停は取得元ごとの最後の試行の種類を列の位置で持ち（`PinRequired` は `Unanswered`）、取得元が尽きた 2 つの枝（段 1 の head が決まらない、段 3 の取得元が尽きた）でだけ印を `ContentAcquisitionResult.Exhausted`（internal）に置く。状態・理由・attempts は変えていない。
- **進みの口**（`ContentUnitAcquisition.cs`）: `AcquireLeasedAsync` に省略可の `IProgress<ContentUnitAcquisitionProgress>` を足し、公開の組の取得と同じ `SetProgress` を使う（組の始まりに cache を 1 回読む。読めなければ全ての単位を取る前提で数える。今の公開の口と同じ）。
- **書式**（`ContentUnitSupplyRecords.cs`）: 人が読む失敗の行・始まり・待ち・進みの行の書式（§5.3 の形）と、失敗の報告 `ContentUnitSupplyReport`（`<class> — <次の操作> | origins: <id>:<stage>:<outcome>:<reason>; …`。CR・LF は `\r`・`\n`）。分類は失敗した単位（組の単位の結果のうち最後の成功でない物）の印だけから決め、印が無い・`Settled` の時は `failed(<その単位の状態>)`（単位が無ければ組の状態）で、次の操作の代わりに理由を書く。取得元ごとの試行は失敗した単位の attempts の取得元ごとの最後の 1 件（現れた順）。
- **供給**（`ContentUnitSupply.cs`）: 要求の組の始まりの行（worker が組を選んだ直後）、先読みの仕事が走っている時に列へ入った要求の待ちの行（`EnsureRegisteredAsync` の列に入れる所）、要求の組と先読みの仕事の進みの観測（`ProgressLines`。`_sync` の中で直前の報告の組の delivered と前の行の時刻を `_clock` で持ち、増えた報告で 5 秒以上の時だけ渡す。停止の後・終わった組では何もしない）。3 つの行は `PostLine` で main thread へ渡し、継続は走る時に停止を確かめ直す。取得の失敗の例外は `ContentUnitSupplyException.ForAcquisition` が今の頭の後ろに ` | ` と報告を足し、報告を記録（`FailureReport`）へ写す。`Emit` は機械の行を今の水準で書いた後に、失敗なら人が読む行を要求の組は `LogError`、先読みは `LogWarning` で書く。新しい期限・timer は無い。
- **模擬の server**（`tools/s43b-lan-server.ps1`）: 規則 `closeBeforeHeaders`（request を読んだ後に応答を 1 byte も送らずに閉じる。記録の event は `closed`、status は 0）。offline test に 1 case を足した。
- **driver**（`tools/s43b4-lan-outage.ps1`、新）: scenario `s43b4`（X と Y）の PublishUnits → Prepare → R1 → R2 → R3 → Cleanup。case ごとに loopback の模擬の server を sites の形で起こし、プレイし直しは規則の無い接頭辞へ取得元を替える（`times` の数は server の寿命で数えるので、規則を書き換えない）。記録の欄は driver の冒頭の説明に書いた。`ScenarioDriver.Tests.ps1` の構文の走査と dry-run に足した。

### B 適応（契約と責務配置を変えない実装の詳細。Phase A は再開しない）

1. 取得の後の失敗（lease の中の検証、受け渡し、追加の区間）は取得の状態を持たないので、分類を `failed(<失敗した段の名前>)`（`Verify`・`Handoff`・`AppendWait`・`Section`）、理由を例外の文にした（§5.3 の `failed(<状態の名前>)` の形の中の選び方）。記録の今の段を読む `CurrentStage` を足した。
2. 先読みの人が読む行の次の操作の位置には S2 の影響の文を置き、`failed(…)` の時はその後ろに理由を足す（先読みでは「Play を止めてやり直す」を示さない）。
3. 始まり・待ち・進みの行が終わりの行と同じ頭 `[ContentUnits] supply ` を持つので、test の `SupplyLogCapture` の既定を終わりの行（`supply batch=`）だけにし、他の行は頭の印を渡した時だけ受けるようにした（既存の行数の assert を変えないため）。
4. 要求の組の失敗を注入する既存の test に `LogAssert.Expect`（`UnitDemandHarness.ExpectRequestFailureLine`）を足した（§2.6 の費用）。worker から渡す失敗の行は main thread の継続が書くので、test の中で書かせるために失敗の後に `FlushMainAsync`（main thread の context に印を渡して待つ）を置いた。対象は `ContentUnitDemandTests` の 13、`ContentUnitPrefetchReclaimOrderTests` の失敗の helper と 1、`ContentUnitPrefetchTests` の 2、`ContentUnitOverlayStartupTests`・`ContentUnitStartupSnapshotUnitsTests` の各 1。渡す口が常に投げる `ALogDispatchThatThrows_…` は行が出ないので足していない。
5. main thread への渡し口を数えて「最初の渡し＝区間の受け渡し」と読む既存の test（`ContentUnitDemandTests` の 7）は、始まりの行の渡しが先に来るので、最初の 1 回を context へそのまま渡す包み `AfterStartLine` と、進みの行を出さない `FrozenClock` を使うようにした（区間の受け渡しの順と停止の経路の assert は変えていない）。
6. 新しい test の偽の取得元（照会の振る舞いを単位ごとに決める `ScriptedUnitOrigin`、content を段ごとに渡す `StagedPayload`）は `ContentUnitSupplyFailureReportTests.cs` に置き、進みの test と AC2 の test から使う。`UnitDemandHarness.Start` に取得元の列の引数を足した。
7. R3 の止める時点は、先読みの head の前・body の途中、要求の組の head の前・body の途中、R1 の形の失敗の後の 5 つ（各 1 回。停止点ごとに新しい cache root。下の外部実装レビューの採否）。body の途中は `stallAfterBytes=1`（どの大きさの file でも途中で止まる）。R2 の速さは既定で R1 の失敗の行の組の単位の content の bytes の和を 150 秒で送る値（R1 の記録が無ければ起動の組の外の全ての単位）。
8. 行数: `ContentUnitSupply.cs` 685 → 781（予想 約 740）、`ContentUnitSupplyRecords.cs` 153 → 284（予想 約 220）。増えたのは進みの観測の入れ子の型と書式の注記で、状態は全て `_sync` の中にあり、§3 の非分割の理由は変わらない。

### テスト（T0・T1）

- `contract-audit`: errors 0・warnings 0。`tools/s43b-lan-server.Tests.ps1`: 16 executed、0 failed。`tools/Harness/tests/ScenarioDriver.Tests.ps1`: 21 executed、0 failed。
- 起点 filter `OneStarMaker\.Tests\.Editor\.Build\.Units|OneStarMaker\.Tests\.BuildContent\.Distribution`（`-WithGraphics` なし、`watch-unity-run.ps1` 越し）: 1 回目は test の compile error（using の欠け）で不成立。2 回目は total 1136・passed 1125・failed 11（step `failed`、Unity の終了コード 2、強制の停止なし）。判定必須テスト（§5.1）は全て Passed。failed の 11 は全て B 適応 5 の前の `ContentUnitDemandTests`（渡し口を数える 7 method・11 case）で、5 を入れた後の結果は下の 3 回目。
- 3 回目（`OneStarMaker\.Tests\.Editor\.Build\.Units`、5 を入れた後。Distribution の側は 2 回目から code を変えていない）: total 257・passed 257・failed 0、step `passed`・exit 0、自然終了（強制の停止なし）。判定必須テストのうち Units の物（AC1 の供給の 2 つ、AC2〜AC5）は全て Passed。

### 外部実装レビュー（PR #290 の comment、2026-12-14、読んだ head `4d90abae`）の採否

製品の code への指摘は無く、driver の R3 の 2 件を全て採った（製品と凍結した条件は変えない。B 適応）。

| 指摘 | 採否と変更 |
|---|---|
| P1: R3 の 5 つの停止点が 1 つの cache root を共有し、前の停止点の再 Play が入れた単位で後の停止点の故障が当たらなくなる | 採用。停止点ごとに新しい cache root（`cache-R3-<試行>-<接頭辞>`）を置き、停止点と直後の再 Play の 2 回だけが同じ root を使う。停止点の始まりの installed の一覧（`installedAtStart`）を残す |
| P2: 先読みの停止点は Title の静穏の待ちの間に止まりが無通信の期限で終わりうる。過去の `stall-start` だけで「取得の途中」と読む | 採用。先読みの停止点は Title を待たずに止まりを待つ。止める直前に、その `stall-start` と同じ接頭辞・同じ client の接続に終わりの event が無い事（`stallActiveAtStop`）を確かめ、無ければ 60 秒の観測をせず `precondition` に崩れを残す（判定 C は不成立と読む） |
| P2: 60 秒の収束の標本が sleep の累積で 60 秒を超えうる。TCP の観測の失敗を 0 件と読む | 採用。標本は停止の操作からの Stopwatch の ms で 1 秒ごとの目標の時刻に取り、60 秒を超えた標本は取らない。最後まで 0 件・`staging/` 空が続いた最初の標本の ms を `settledAtMs` に残す。接続の観測は一致が無い時（`ObjectNotFound`）だけを 0 件と読み、他の失敗は `countedUnity` を null にして `error` を残す |

`ScenarioDriver.Tests.ps1`（構文の走査と dry-run）: 21 executed、0 failed。製品の code と test は変えていないので、Unity の限定 run は取り直していない。

### 動作確認（2026-12-15、B の session が実行。判定 C の入力にしない）

対象 head `87d22626`。`pwsh -NoProfile -File tools/s43b4-lan-outage.ps1 -RunId oc1 -Commit 87d226265b081bfba583ca0ed6065422b0f5a17f`（X・Y は基盤が新しく作った）。driver は exit 0、全 case の `base` は `ok`、隔離なし。原記録は driver のある checkout の `TestResults/scenario/s43b4/oc1/`（Git 外）。検証経路の期待との差: **なし**。

| case | 観測 |
|---|---|
| PublishUnits | publish（revision `20261214T143936107Z-a409…`、4 単位）と head の書き込みの後に batch の Unity が既知の終了 stall（thread 1 本で CPU 時間だけ増える）になり、Harness README の規則で CIM の `Terminate` で止めた。`case-end` は `exited`・0・`forced=false` と書く（README の既知の事実）。note は `evidence/PublishUnits/1/forced-exit-note.json` |
| R1 | 先読みの失敗の人の行（`LogWarning`、`unreachable`、影響の文）→ 要求の組の始まりの行 → 機械の行 `state=Failed` → 人の失敗の行（`LogError`、`unreachable`、`OSMContentOrigin.json` と「Play を止めてやり直す」を含む、取得元ごとの試行）。「スタート」の直前に InGameScene と Season_Spring は cache に無い。停止から 60 秒の Unity の接続は全標本 0（`settledAtMs`=2325）、`staging/` 空。停止から次の Play までに供給の行なし。次の Play は季節の Scene が stable で、要求の組は `alreadyInstalled=1`、4 単位とも installed |
| R2 | 速さ 8302 B/s（R1 の失敗の組の単位の和 ÷ 150 秒）。要求の組 InGameScene は `acquireMs=163414`、Season_Spring は `acquireMs=702833` で、どちらも `state=Succeeded`。進みの行 189 行。要求の組の失敗の行なし。presence `Whole` |
| R3 | 5 つの停止点とも新しい cache root（`installedAtStart` は 0）。止まり 4 点（先読み・要求 × head の前・body の途中）は `stall-start` が在り `stallActiveAtStop=true`。R1 の形の失敗の後の 1 点は失敗の行を見て止めた。5 点とも停止から 60 秒の接続は 0（`settledAtMs` 1399〜2389）、`staging/` 空、停止から次の Play までに供給の行なし、次の Play は季節の Scene が stable で 4 単位 installed |

記録しておく事（差ではない）:

- R2 の速さは起動の組の外の全ての単位に当たるので、5.4 MB の Season_Spring が約 12 分かかり、R2 全体は約 17 分だった。driver の設計どおり。
- 次の Play の `installedBeforeStart` と `installed` の probe は、Play の入口の record に取得した revision が無い時（既に installed で取得しない Play）に `The Play entry record has no acquired revision.` を返す。installed の一覧は `installedListing`（cache の directory）と、機械の行の `alreadyInstalled` で読める。
- R3 の要求の組の停止点では、先読みが同じ path の止まりに当たって無通信の期限（約 30 秒）で失敗した後に、要求の組が止まりに当たった。

### 未実行

- T3 の R1〜R3 の判定 C の取得（B 以外の実行担当）。
- 全 EditMode 回帰（全回帰ゲート）。

## 7. Phase C

### 発見 C（2026-12-15）

- 種別: 発見。対象は implementation base `647b7f9b` から head `87d22626` までの差分（commit で固定。HEAD `e91daa6d` からの差分は HANDOFF だけである事を照合した）。PR #290 の timeline に、記録 commit の後の新着は無い。
- 使用した evidence bundle の取得案内・状態: 未生成（発見 C は commit の差分と T0・T1 の結果で行った。bundle は判定 C の担当が判定の入力から作る）。
- 構造適合: §3 の責務マップと一致する。分類の許可の列は `ContentAcquisitionRules.ClassifyExhausted` の 1 か所。印は調停の取得元が尽きた 2 つの枝でだけ `ContentAcquisitionResult.Exhausted`（internal）に置かれ、状態・理由・attempts は変えていない。書式は Records、log の口と進みの観測は供給にある。足した型と member は全て internal で、asmdef の参照、依存方向、SampleGame は変えていない。行数のトリガー: `ContentUnitSupply.cs` 685 → 781、`ContentUnitSupplyRecords.cs` 153 → 284（+86%）。どちらも §6 の B 適応 8 の説明（進みの観測の入れ子の型と書式の注記。状態は全て `_sync` の中にある）で足り、分割を求めない。偽 null の対象（`UnityEngine.Object`）は差分に無い。
- 凍結条件との照合（code の読み）:
  - I1: 単位の取得は pin つきなので段 1 を通らず、段 3 が全ての取得元を照会して取得元ごとの最後の種類を置く。照会の `Unavailable` → `Unreachable`、404 → `Absent`、`Threw`・`MismatchedEntry`・`MissingDigest`・pin の要る取得元 → `Unanswered`（確定）、pre-read・install の取得元の側の失敗 → `Unreachable`、bytes の食い違い → `Integrity`。判定の順は整合性 → 確定 → 届かない → 全て 404 → 他で、許可の列のとおり。組の取得は最初の失敗した単位で止まるので、報告が読む「最後の成功でない単位」は失敗した単位である。
  - S1・S2: 機械の行は今の書式と水準のまま。その後に人が読む行を、要求の組は `LogError`、先読みは `LogWarning` で書く。行の頭は組の番号と単位、分類、次の操作の順。例外の文は今の頭の後ろに ` | ` と同じ報告を足す。次の操作の文は S1 の文（DR-1 の版）と一致する。
  - S3・I2: 始まりの行は worker が要求の組を選んだ直後に組ごとに 1 行。待ちの行は、走っている先読みの仕事がある時に列へ入れる所で、要求ごとに 1 行。進みの行は、直前の報告より増え、かつ前の行（初めは取得の段に入った時）から 5000 ms 以上の時だけ書く。変えた Runtime の file に新しい `CancelAfter`・`System.Threading.Timer`・`Task.Delay`・`UniTask.Delay` は無い（差分の検査。§5.1 の P7 の検査と同じ式）。
  - I3: 始まり・待ち・進みの行は `PostLine` で main thread へ渡し、継続は走る時に `_stopped` を確かめ直す。進みの観測は停止の後と、終わった組では何もしない。終わりの行は今の `WriteLog` の規則のまま。
  - I4: 停止の経路（lease の持ち主、`Finish` の順、`HandedToMain` の放棄）は変えていない。
- 誤った実装の patch の言明の読み（push した head の code。Unity は使っていない）:

  | patch | 赤になる経路（限定 filter・誤りへの到達・assert） | 読み |
  |---|---|---|
  | P1 | `ExhaustedClassification_FollowsThePermitList` の `Absent,Absent` の行、`ClassificationRows_MatchTheTable` の `NotFound,NotFound` の行（行の頭の `not-found` と次の操作） | 赤になる |
  | P2 | 規則の表の `Integrity,Unreachable`・`Unreachable,Integrity,Absent`、供給の `WrongManifest,Unavailable`（`integrity`） | 赤になる |
  | P3 | `RequestFailure_WritesHumanErrorLineFirst` が行の全文と例外の文の末尾を等しさで見る。`ClassificationRows_MatchTheTable` が取得元ごとに 1 件・現れた順を見る | 赤になる |
  | P4 | `ClassificationRows_MatchTheTable` が分類ごとに次の操作の文を行の頭で見る | 赤になる |
  | P5 | `ProgressLine_OnlyOnIncreaseAfterFiveSeconds` が 6 秒後の 0 byte の報告、4.9 秒の増えた報告、切り替えの 0 の報告、同じ値の報告で行が出ない事を見る | 赤になる |
  | P6 | `AfterStop_WritesNoLines` が始まりと進みの行の継続を停止の後に走らせ、行が無い事を見る | 赤になる |
  | P7 | EditMode では見つけない（§5.1 の定め）。差分の検査は上のとおり該当なし。R2 の実の転送は判定 C の T3 に残す | 確かめられない（判定 C の検査と R2 へ） |
  | P8 | `QueuedBehindPrefetch_WritesWaitLinePerRequest` が先読みの止まりを解く前に待ちの行 2 行を見る | 赤になる |
  | P9 | `RequestFailure_WritesHumanErrorLineFirst` の `LogAssert.Expect(Error, …)` と人の行の `Single` | 赤になる |
  | P10 | 同じ test の `LogAssert.Expect(LogType.Error, …)` と水準の assert | 赤になる |
  | P11 | `NextSession_SkipsInstalledUnits` が次の session の `AlreadyInstalled=1`、`DeliveredBytes`、group の取得元を開かない事を見る | 赤になる |

  名指しの test は全て §5.1 の完全名で在り、起点 filter の namespace（`OneStarMaker.Tests.Editor.Build.Units`・`OneStarMaker.Tests.BuildContent.Distribution`）に入る。期待の文は test の中に HANDOFF の文から書かれ、製品の書式の method を使っていない。
- 既存の test の変更: 要求の組の失敗を注入する test には `LogAssert.Expect` と main thread の flush を足しただけ。渡し口を数える test は、最初の渡し（始まりの行）を context へ通す包みと止まった時計に替えた。どちらも既存の assert を消していない・緩めていない。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings: なし。記録だけ残す: 段 1（pin なしの head の照会）で取得元が尽きた枝にも印を置くが、その枝の印の test は無い。単位の取得は常に pin つきで段 1 を通らないので、このスライスの AC と供給の行には届かない。
- 実行したテストコマンド: `pwsh tools/contract-audit.ps1`（errors 0・warnings 0、検査 1〜9）。Unity の run は無い（読みで足り、差し戻しの確認が要らなかった）。
- テスト結果: §6 の T1（Units 257/257 Passed、Distribution は 2 回目の run で失敗なし）を読んだ。発見 C は取り直していない。
- 判定必須のうち未実行: §5.1 の限定 run、P1〜P11 の patch の run、P7 の差分の検査（判定 C の記録として）、T3 の R1〜R3（B 以外の実行担当の取得）。
- 検証の後に head が変わった場合の再利用: なし（検証の前）。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし。
- 未確認事項: なし。
- 担当・モデル: AI（Claude Code、Anthropic）。実装の session とは別の新しい session。発見 C の担当は計画・実装と同じ系列のモデルなので、共通の盲点がありうる。独立レビューは `省略（risk: normal）`。

### 判定 C（前半: 判断担当、2026-12-15）

- 種別: 判定（未完了。実行担当の原記録の前）。対象は implementation head `87d22626`（base `647b7f9b`）。引き継いだ commit `480cb58d` と HEAD・§0 の欄を照合した（一致、HEAD との差分は HANDOFF だけ、作業ツリーは clean）。PR #290 の timeline は進行役が見る（この session は push と PR の操作をしない）。
- この session は Unity・driver を実行していない。凍結版（revision 3、DR-1）の §5.1・§5.3 から次を書き、判断担当の worktree（この PC、branch `claude/s4-3b-4-lan-reconnect` の checkout）の Git 外の `TestResults/judge-c-s43b4/` に置いた（file の一覧と SHA-256 は同じ directory の `manifest.txt`。git に入れない。evidence bundle に入れるのは照合の時）。
  - `patches/P1.patch`〜`P11.patch`: 誤った実装の patch。生成は `script/make_patches.py`（implementation head の file を `git show` で読み、言明の誤りを 1 つだけ入れる置換。置換が一意でなければ止まる）。11 本とも HEAD の作業ツリーに `git apply --check` が通る。誤りを入れる所: P1 調停の `FinishExhausted`（状態の `NotFound` → 届かない、`IntegrityFailure` → 整合性として印を置く）、P2 `ClassifyExhausted`（届かない取得元が在れば整合性にしない）、P3 報告の `origins:` を `-` に、P4 次の操作の文を全ての分類で届かないの文に、P5 進みの観測の「増えた」と 5 秒の判定を外す、P6 `PostLine` の継続の停止の確かめ直しを外す、P7 要求の組の取得に `CancelAfter(120 秒)` の token を渡す、P8 待ちの行を要求の終わりの後に書く、P9 要求の組の人が読む行を書かない（機械の行の `failure=` には例外の文として次の操作が残る）、P10 要求の組の人が読む行を warning で書く、P11 要求の組の取得の失敗で、その組で `Acquired` になった単位の installed の directory を消す。
  - `script/judge_s43b4.py`: §5.3 の照合 script（判定 C の offline 実行。driver の記録（`scenario-run.json`・`driver.jsonl` の `case-end`・`evidence/<case>/<試行>/case.json`・`editor-log.txt`）だけを読み、通信・資格情報に触れない）。`script/check_runs.py`: 限定 run と patch の run の見張りの summary と `results.xml` の読み（判定必須テストの 11 method・39 件の在否と結果、patch ごとの名指しの test の `Failed`）。
  - `run-limited-and-patches.ps1`: 実行担当が流す限定 run と patch の run の列（下の 1）。
- **合成の場合 F1〜F10（原記録の前の 1 回）:** `python -I script/make_synthetic.py synthetic`（driver の記録の形で 10 の run root を書き、照合 script に通す）。結果は一致 10 件、不一致 0 件（F1・F5・F8 は合格、F2・F3・F6・F9・F10 は不合格、F4・F7 は不成立。§5.3 の期待のとおり）。記録は `synthetic/synthetic-result.json`。
- **P7 の差分の検査（判断担当の記録。§5.1）:** 式は「Runtime の差分の追加行に `CancelAfter`・`System.Threading.Timer`・`new Timer(`・`Task.Delay`・`UniTask.Delay`」。base `647b7f9b` → head `87d22626`: 該当なし。P7 を当てた tree（一時の index に `git apply --cached`、作業ツリーと index は変えていない）→ base: `deadline.CancelAfter(TimeSpan.FromSeconds(120));` の 1 行が該当。検査は P7 を見つける。記録は `p7-check/`。R2 の 120 秒より長い実の転送は下の 2 の R2 で取る。
- 照合の読み方の決定（凍結条件の合否を変えない。決定記録の扱い）:
  - DC-1: P1 の誤りは状態から印を決める所（調停）に入れたので、規則の表の `ExhaustedClassification_FollowsThePermitList` は赤にならない見込みで、`ClassificationRows_MatchTheTable` の 404 の行・確定の行が赤になる見込み。§5.1 の「名指しの test のどれか 1 つ以上が `Failed`」で読む。
  - DC-2: patch の run は 10 本とも限定 run と同じ filter（判定必須テストの全部）で流し、patch ごとに名指しの test の `Failed` を見る（名指しの外の `Failed` は記録だけ）。P7 は EditMode で流さない（§5.1）。
  - DC-3: R1 の合否は AC6 と F1 の項目（「スタート」の時点の対象の単位が cache に無い前提、始まりの行、同じ組の機械の行 `state=Failed`、人が読む行が error で 1 行目に `unreachable`・`OSMContentOrigin.json`・「Play を止めてやり直す」・その後ろに取得元の id と理由、停止から 60 秒の最後の標本で接続 0・`staging/` 空、規則を外した次の Play の季節の Scene の stable）で決める。次の Play の `alreadyInstalled` と、停止から次の Play までの供給の行は観測として出し、R1 の合否に使わない（S4 は AC5、I3 は R3 が持つ。§5.4 のゲート 5）。
  - DC-4: R2 の「進みの行が 5 秒以上の間隔」はその Play の全ての組（先読みを含む）の進みの行で見る（組ごとに、最初の行は 0 から、隣り合う行は `elapsedMs` の差）。「続く」は転送の全体を測った要求の組（成功した要求の組のうち `acquireMs` が最大の組）の進みの行が 2 行以上。要求の組の失敗（人が読む行か機械の行の `state=Failed`）が在れば、転送の長さの前提より先に不合格と読む（実時間の期限で失敗した run を不成立にしないため）。
  - DC-5: R3 は 5 つの停止点のどれかが不合格なら不合格、そうでなく不成立の点が在れば不成立（その点の取り直し）、他は合格。停止点の前提は、止まりの 4 点が `stallActiveAtStop` 真、失敗の後の 1 点が失敗の行を見て止めた事。
  - DC-6: どの case も、`case-end` の `base` が `ok` でない試行と、run の commit が `87d22626` でない run は不成立。PublishUnits の batch が既知の終了 stall で止められた run は、止めた事の note（§6 の動作確認と同じ形）が在り、units の head と索引が保存されていれば R1〜R3 の前提を崩さない（R1〜R3 の証拠は公開した revision を読む取得の側の記録で、publish の Unity の終わり方に依らない）。
  - 照合 script は B の動作確認の記録（`oc1`）に当てていない（判定の入力にしない。§6）。記録の欄の名前と Editor.log の行の形（呼び出し元の行の列）だけを読み、合成の場合をその形で書いた。
- **実行担当が流す凍結したコマンド**（判断担当の worktree の root で、sandbox 外の `pwsh` から。Unity Editor がこの project と検証用の checkout を開いていない事を先に確かめる。1 と 2 は重ねずに順に流す）:
  1. `pwsh -NoProfile -File TestResults/judge-c-s43b4/run-limited-and-patches.ps1` — （版 2。下の「コマンド 1 の版 1 の不成立と script の修正」）前提（作業ツリーの内容が HEAD と同じ、HEAD の `docs/` の外が `87d22626` と同じ）を確かめ、既に取った run（`watch-summary.json` の在る出力）を SKIP して、patch なしの限定 run（出力 `TestResults/judge-c-s43b4/limited/`）と、P1〜P6・P8〜P11 を 1 本ずつ当てた限定 run（`patch-<P>/`）を `tools/Harness/watch-unity-run.ps1` 越しに流し、patch を毎回戻す。11 run。`-WithGraphics` は付けない（§5.1 は全回帰ゲートにだけ求める）。filter は判定必須テストの 11 method（期待 39 件）。最後の行が `PATCHES_DONE` で終わる。途中で throw したら止まり、作業ツリーに patch が残っていれば `git apply -R TestResults/judge-c-s43b4/patches/<P>.patch` で戻して進行役へ返す。
  2. `pwsh -NoProfile -File tools/s43b4-lan-outage.ps1 -RunId judge-c1 -Commit 87d226265b081bfba583ca0ed6065422b0f5a17f` — T3 の R1〜R3（PublishUnits → Prepare → R1 → R2 → R3 → Cleanup。動作確認では約 1 時間半、R2 が約 17 分）。原記録は `TestResults/scenario/s43b4/judge-c1/`。PublishUnits の batch の Unity が publish と head の書き込みの後に既知の終了 stall になったら、[Harness README の停止規則](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) のとおり自分の run の Unity だけを CIM の `Terminate` で止め、時刻・PID・確かめた値の note を `TestResults/scenario/s43b4/judge-c1/evidence/PublishUnits/1/forced-exit-note.json` に置く。driver が非 0 で止まった時は、`-Only` の続きを自分で決めずに止めて返す。
- **コマンド 1 の版 1 の不成立と script の修正（2026-12-15）:** 実行担当がコマンド 1 を流し（原記録は `TestResults/judge-c-s43b4/` の `limited/`・`patch-P1/`・`run1-stdout.txt`・`run1-stderr.txt`・`executor-note.txt`）、`limited` と `patch-P1` の 2 run は見張りの exit 0・Unity の自然終了・step が在る形で終わった。続く P2 の前の clean の確かめ（版 1 の 31 行目、`git status --porcelain -- <製品の directory>`）が `dirty before P2` で止め、P2〜P11 とコマンド 2 は流れていない。
  - 原因は script の不具合（製品・patch・凍結した条件の不成立ではない）: この checkout は `core.autocrlf=true` で、`git apply -R` が `ContentAcquisition.cs` を CRLF で書き戻し、内容は HEAD と同じ（`git diff` は空、`git hash-object` は index の blob と同じ）なのに `git status --porcelain` が ` M` を返した。判断担当が Unity を使わずに再現した: P1・P2・P5・P11 を当てて戻すと、4 回とも戻した後の `git diff --quiet HEAD` は差分なし、`git status --porcelain` は 3 回で ` M` を返した（再現で stat の汚れた 2 file は内容が HEAD と同じ事を確かめてから `git checkout --` で戻した）。実行担当は止まった後に `git checkout --` で `ContentAcquisition.cs` を戻した（作業ツリーは CRLF のまま。この checkout には元から CRLF の製品の file が多数あり、`git apply` は改行を変換して当たる。P1 の `git apply --check` が今の作業ツリーで通る事を確かめた）。
  - 修正（版 2。凍結した合否・filter・patch の bytes・見張りの起動は変えない）: clean の確かめを内容の比較（`git diff --quiet HEAD -- <paths>` と `git ls-files --others --exclude-standard`）にし、patch を戻した後にも製品の directory の内容が HEAD と同じ事を確かめる。出力の directory に `watch-summary.json` が在る run は流し直さずに SKIP し（directory だけが在って summary が無ければ止まる）、同じコマンドで残りだけを流せるようにした。最後の行の前に Unity が変えた tracked の file を `CHANGED_AFTER` で出す。あわせて、`check_runs.py` と `judge_s43b4.py` の出力を pipe（既定の cp932）へ書くと `—` で落ちる事が分かったので、標準出力を UTF-8 にした（照合の規則は変えていない。変えた後に F1〜F10 を通し直し、一致 10 件・不一致 0 件）。版 1 と版 2 の SHA-256 は `manifest.txt`。
  - **取った run の再利用（DC-7）:** `limited` と `patch-P1` は再利用し、取り直さない。理由: どちらも HEAD `b83f6b74`（`docs/` の外は `87d22626` と同じ）で、版 1 の script の確かめ（作業ツリーが clean、HEAD の `docs/` の外が `87d22626`）を通った後に取り、見張りの exit 0・`forcedStop` 偽・Unity の自然終了・step が在る（`limited` は step `passed`・exit 0・39/39 Passed、`patch-P1` は step `failed`・39 件中 6 件 Failed・compile error 0）。不成立は 2 run が終わった後の P2 の前の確かめで起き、P1 は clean な作業ツリーに当てて取った。版 2 で変えたのは run を起動する前後の確かめと SKIP だけで、filter・runner・見張り・patch・test の入力に届かない。今の HEAD との差分も HANDOFF だけ（[限定 run と patch の run の再利用](../../.agents/skills/osm-workflow/references/flow.md#限定-run-と-patch-の-run-の再利用) の手順 1）。2 run が判定に足りるかは照合の時に `check_runs.py` で読む（この記録では判定しない。読めることだけを確かめた）。
  - （この時点の未実行の 9 run と T3 は、下の「実行担当の 2 回目」で取った。）
- **実行担当の 2 回目（2026-12-15、HEAD `66d3b333`）:** 原記録は `TestResults/judge-c-s43b4/` の `patch-P2`〜`patch-P11`・`run2-stdout.txt`・`run2-stderr.txt`・`run3-t3-stdout.txt`・`run3-t3-stderr.txt`・`executor-note.txt`（2 番目の note）と、T3 の run root `TestResults/scenario/s43b4/judge-c1/`。コマンド 1（版 2）は `limited`・`patch-P1` を SKIP し、9 run を流して `PATCHES_DONE`・`CHANGED_AFTER` 空で終わった。コマンド 2 は全 case（PublishUnits・Prepare・R1・R2・R3・Cleanup）が試行 1 で `case-end` の `base=ok`。PublishUnits の batch は自然終了（`forced=false`、実行担当は止めていない）。driver の終了コードは取られていない（標準出力の最後の行は `[s43b4] done (run id judge-c1)`）。終わった後の作業ツリーの改行だけの差（内容は HEAD と同じ）は進行役が戻した。
- **照合（判断担当、2026-12-15。`python -I script/check_runs.py .` → `check-runs.json`、`python -I script/judge_s43b4.py ../scenario/s43b4/judge-c1 --commit 87d22626…` → `judge-t3.json`。どちらも `TestResults/judge-c-s43b4/`）:**
  - **限定 run（patch なし、AC1〜AC5）:** 見張りの exit 0、`forcedStop` 偽、step `passed`・exit 0、compile error 0。判定必須テストの 11 method が XML に期待の件数（計 39）で在り、全て `Passed`。
  - **誤った実装の patch の run:** 10 run とも見張りの exit 0・`forcedStop` 偽・XML 完成・39 件実行・compile error 0・Unity の自然終了で、step は `failed`。名指しの test が `Failed` にならない patch は無い。赤の理由は XML の message で言明と合う:

    | patch | Failed（39 件中） | 名指しの test の Failed | 赤の理由（XML の message） |
    |---|---|---|---|
    | P1 | 6 | `ClassificationRows_MatchTheTable` の 3 行（`NotFound,NotFound`・`Threw,…`・`MismatchedEntry,…`） | 期待の分類の行の代わりに `unreachable` の error の行が出た（未予期の log）。`ExhaustedClassification_FollowsThePermitList` は DC-1 の見込みどおり赤にならず、名指しの外の `ExhaustedOrigins_CarryTheClassificationMark` の同じ 3 行が赤 |
    | P2 | 4 | 規則の表の `Integrity,Unreachable`・`Unreachable,Integrity,Absent`、供給の `WrongManifest,Unavailable` | 期待 `Integrity`、実際 `Unreachable`。供給の行は `integrity` の代わりに `unreachable` |
    | P3 | 9 | `ClassificationRows_MatchTheTable` の 7 行、`RequestFailure_WritesHumanErrorLineFirst` | 「取得元ごとに 1 件、現れた順（P3）」と行の全文の不一致 |
    | P4 | 4 | `ClassificationRows_MatchTheTable` の `not-found`・`integrity`・`failed(…)` の行 | 分類は正しく、次の操作が届かないの文 |
    | P5 | 5 | `ProgressLine_OnlyOnIncreaseAfterFiveSeconds` | 「file を開いた時の 0 byte の報告は 5 秒以上たっても出ない」に 0 byte の進みの行 |
    | P6 | 1 | `AfterStop_WritesNoLines` | 「停止の後に走った継続は書かない」に始まりと進みの行 |
    | P8 | 2 | `QueuedBehindPrefetch_WritesWaitLinePerRequest` の 2 case | 先読みが止まっている間の待ちの行が 0 行 |
    | P9 | 15 | `RequestFailure_WritesHumanErrorLineFirst` | 期待の error の行が出ない（`LogAssert.Expect`）。名指しの外は同じ行を期待する test |
    | P10 | 9 | `RequestFailure_WritesHumanErrorLineFirst` | 期待の error の行が出ない（warning で出た） |
    | P11 | 1 | `NextSession_SkipsInstalledUnits` | 「group は前の Play で入った物（P11）」に期待 1、実際 0 |

  - **P7:** 差分の検査は上のとおり（head に該当なし、P7 の tree で `CancelAfter` を見つける）。R2 の実の転送は、要求の組 InGameScene が `acquireMs=163549`、Season_Spring が `acquireMs=703932` で、どちらも `state=Succeeded`（120 秒の実時間の期限は無い）。
  - **T3（run `judge-c1`、commit `87d22626`。B 以外の実行担当の取得）:**
    - R1（AC6）: 合格。「スタート」の時点の record で InGameScene と Season_Spring は cache に無い（前提が成り立つ）。始まりの行（組 2、InGameScene）、同じ組の機械の行 `state=Failed`、人が読む行が error で、1 行目に `unreachable`・`OSMContentOrigin.json`・「Play を止めてやり直す」と、その後ろに取得元 `content-units-directory`・`content-units-http` の段・outcome・理由。停止から 60 秒の最後の標本（59223 ms）で Unity の接続 0・`staging/` 空（`settledAtMs`=2072）。規則を外した次の Play は季節の Scene が stable。観測（合否に使わない、DC-3）: 停止から次の Play までの供給の行 0、次の Play の要求の組の `alreadyInstalled` の和 2。
    - R2（AC7）: 合格。要求の組の失敗の行なし。転送の全体（成功した要求の組の最大の `acquireMs`）703932 ms で 120 秒より長い（前提が成り立つ）。進みの行は全ての組で隣り合う間隔 5 秒以上（先読み 18 行、要求の組 2 が 32 行、組 3 が 139 行）。季節の Scene が stable。
    - R3（AC8、(bx)）: 合格。5 つの停止点とも前提が成り立ち（止まりの 4 点は `stallActiveAtStop` 真、失敗の後の 1 点は失敗の行を見て止めた）、新しい cache root（`installedAtStart` 空）。5 点とも停止から次の Play の開始までの供給の行 0、停止から 60 秒の最後の標本で接続 0・`staging/` 空（`settledAtMs` 1359〜2306）、次の Play は季節の Scene が stable。
  - **ConvertTo-Json の深さの警告（DC-8）:** R3 の後・Cleanup の前に出た警告の記録は、`driver.jsonl` の R3 の `case-end` の行（736 行のうち 1 行）で、基盤がその行に写した body のうち、停止の後の標本の接続の行（`connections.all` の各行）が `System.Collections.Specialized.OrderedDictionary` の文字列に切られている（472 か所）。照合が読む値はそこに無い: `case-end` から読むのは最上位の `base`（`ok`。`failure` は空）だけで、合否の値は `evidence/R3/1/case.json`（driver の `Save-Json`）から読み、その file は切れていない（R1・R2・R3 の `case.json` のどれにも切れた値が無く、`connections.all` の行も `countedUnity`・`error`・`staging` も在る事を確かめた）。よって不成立にしない。driver の記録の深さは後続の改善の入力にとどめる（凍結条件の違反ではない）。
- **判定 C の結論（2026-12-15、implementation head `87d22626`、run の head `b83f6b74`（limited・patch-P1）と `66d3b333`（他）。どちらも head との差分は HANDOFF だけ）: GO。** §2.4 の AC1〜AC8 が成り立つ（AC1〜AC5 は限定 run と P1〜P6・P8〜P11 の赤、AC6〜AC8 は T3 の R1〜R3 と P7 の差分の検査・R2 の実の転送）。§2.3 の不変条件 I1〜I4 を破る順序は見つかっていない。§2.7 の停止規則により GO で終える。
  - 現在の問いを阻害する指摘: なし。後続へ移送する指摘: なし（記録だけ: DC-8 の driver の深さ、版 1 の script の autocrlf の誤検知）。
  - 検証の後に head が変わった場合の再利用: なし（判定の後に製品は変わっていない）。
  - evidence bundle: 判定 C の evidence bundle 1 を Artifact Storage に stage した（task `s4-3b-4-lan-reconnect`、locality `local`、192 file）。T3 の run の `base/`（基盤の eval の code と応答・Editor と batch の log、約 1,350 file）は入れず原 source に残す（照合は `case.json`・`editor-log.txt`・`driver.jsonl`・`scenario-run.json` だけを読む。catalog の上限を避けるため）。run の head はローカル tag `evidence/s4-3b-4-lan-reconnect/1`（`66d3b333`）で残す。取得案内の所在と状態は §0。
  - 全回帰ゲート: `通過（ee0365cd）`（下の「全回帰ゲート」）。独立レビュー・証拠の監査: `省略（risk: normal）`。
- **全回帰ゲート（2026-12-15、検証の側の実行担当。実装・判断担当の session とは別の session）: `通過（ee0365cd）`。**
  - 流した head: `ee0365cd`（implementation head `87d22626` との差分は HANDOFF だけ）。起動の前に全ての checkout の `Unity.exe` を CIM で数えて 0、`git diff HEAD` と `git status --porcelain` が空、出力先が無い事を確かめた。
  - コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -WithGraphics -OutputRoot TestResults/gate-s43b4`（空 filter。sandbox 外の pwsh から `Start-Process` で切り離して起動）。invocation `cdf587dc-9885-48e7-adea-9feddb059d66`。
  - step: `status=passed`・`exitCode=0`・`failure` 空・`filter` 空・`withGraphics` 真・compile error 0。XML: root の result `Passed`、total 4207 / passed 4150 / failed 0 / skipped 57 / inconclusive 0（skipped は `[Explicit]` 等の Build・実機の case と計測の test。見張りの summary の `nonPassedCases` は全て `Skipped`）。
  - 終わり方: XML の完成（18:09:58Z）の後 120 秒を過ぎても Unity が終わらず、見張りが停止規則のとおり自分の run の Unity（PID 28504、親は runner の pwsh 9428、command line がこの checkout の `unity` とこの run の `results.xml`）だけを CIM の `Terminate` で止めた（18:12:29Z。thread 数 1、CPU 時間は 30 秒で約 29 秒分増えた。既知の終了 stall と同じ症状）。見張りの summary は `watchExit=0`・`forcedStop` 真・`stopConfirmed` 真・`runnerExitedAfterStop` 真・`runnerExitCode=0`・`stepPresent` 真。flow.md の終了 stall の例外の条件を全て満たすので、自然終了の run と同じに読み通過とした（原因が分かった事にはしない）。
  - 受容した失敗・結んだ既知の課題: なし。所要: 約 51 分（見張りの開始 17:20:56Z → 終了 18:12:31Z。XML の test の時間は 2894.6 秒）。
  - 原記録: Git 外の `TestResults/gate-s43b4/`（`watch-summary.json`・`launcher.json`・`runner-stdout.txt`・`runner-stderr.txt`、`cdf587dc-…/` の `results.xml`・`unity.log`・`step.json`・`stall-note.json`）。判定 C の evidence bundle には入れていない。Artifact Storage への stage は未実施。
- 担当・モデル: 判断担当は AI（Claude Code、Anthropic）。実装・発見 C の session とは別の新しい session。計画・実装・発見 C と同じ系列のモデルなので、共通の盲点がありうる。

## 8. Phase C'

## 9. Phase D
