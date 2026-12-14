# network の一時的な切断の後に取得と遷移を続ける（S4-3b-4、Phase A）

program [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-3b-4 の行のスライス HANDOFF。§10 の U11 の (bv)（Wifi の切断・再接続の下の挙動）と (bx)（止まる server の後に Play を止める時の後片付けの順）を持つ。

## 0. メタデータ

- type: `slice`
- status: `A`（A3 統合案、revision 1。A2 の 3 件を統合した。外部計画レビューと owner の凍結を待つ。D-1〜D-4 は推奨の案で統合した（§2.6））
- branch: `claude/s4-3b-4-lan-reconnect`
- implementation base commit: `647b7f9b`（develop。A1 を始めた時点。PR #286 のマージ）
- implementation head commit: `未固定`
- A3 凍結記録（承認者・日付・対象 revision・承認の根拠）: `未凍結`
- risk: `high`（並行処理: 供給の worker の取り直しと待ち。寿命: 待ちの途中の停止と取得の lease。[Phase A の内部フロー](../../.agents/skills/osm-workflow/references/phases-and-handoff.md#phase-a-の内部フロー) の高リスクの例に当たる）
- owner: TetsujiAoyagi
- created: 2026-12-14
- expires: 2027-01-31
- harvest to: [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「単位の追加」「取得元と取得」「まだ保証しないこと」、[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「別の PC から LAN で取る（Editor、6000.6.9f1）」、[Harness README](../../tools/Harness/README.md)「実機の検証の scenario」（切断の注入）、program §8 の行と §10 の U11
- Phase A snapshot の取得案内・状態（必要な場合）: 不要（Git 外の補助 file を A2 に渡さない予定）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 未生成
- C' blind bundle の取得案内・状態: 未生成
- 引継ぎ票（2026-12-14、A3 統合案の Draft PR の後）: 次は外部計画レビュー（PR の 1 巡目は全体を読む）と owner の凍結の判断。凍結の時に owner は D-1〜D-4（§2.6）のうち異議のある決定だけを指す。凍結の前に残る作業: (1) §5.3 の Y の Wifi を driver から切る口の疎通（Y の実行担当）、(2) 外部レビューの採否と、影響する A2 観点の再レビューの要否の記録、(3) 判定 C の照合 script の合成の場合と期待を固定し、照合の試行を 1 回（[phase-a.md](../../.agents/skills/osm-workflow/references/phase-a.md)）、(4) AC の test の完全名と誤った実装の patch の固定。凍結版の commit の後、次は B。implementation head は `未固定`。必要な権限: なし（読むだけ。Y の疎通は Y の実行担当）。

## 1. 目的と対象外

- 目的: 開発者が LAN の取得元から content を取っている間に network が一時的に切れても、つながり直した後に手で Play をやり直さずに取得と遷移が続く（または、続けられない事が分かる形で止まる）ようにする。
- 利用者: 別の PC が LAN の HTTP の取得元で配る content を、自分の PC の窓のある Editor で取得して Play する開発者（取得する側。Wifi の PC を含む）。
- 対象外:
  - Player が LAN から取ること（S4-5）。cloud の取得元、認証、途中からの再開（range の取得）。
  - 取得元を切り替える・足す・選び直すこと（取得元の列は host が渡したまま）。別の revision へ進むこと（13 章「調停」の「対象の組を 1 回だけ決める」のまま）。
  - SceneDirector の遷移の PoNR（Unload → Add の順と、PoNR の後に取り消さない契約）を変えること。遷移を巻き戻すこと（D-2 で owner が (b) を選んだ時は、ここを後続の行へ送る。§2.5）。
  - 2 台を超える構成（U11 の (bw)）。共有 folder の取得元（U11 の (ac)）。cache の lock の中の HTTP の待ち（U11 の (bn)）。
  - 並列の取得、同時の本数（S4-4b-10）。
- 現況（develop `647b7f9b`。読んだ code の行は §2.3 の経路の箇条）:
  - **観測（S4-3b-2 の判定 C の `U2` の 1 回目、2026-12-14）:** 取得する PC Y の Wifi が約 7 秒切れた間に始まった単位の要求の組は、配る PC X へ GET を出さずに約 1.7 秒で `NotFound`（`No origin could deliver the target`）で終わった。その組も Title → Home の遷移（`CandidatePreparationFailed`）も取り直されず、60 分のあいだ取得も遷移も起きなかった。Y の network の event log で切断を確かめ、環境の一過性に分類した（program「S4-3b-2 から移送した入力」）。
  - **取得元:** `HttpContentArtifactSource` は接続できない・期限・2xx と 404 以外・redirect・途中の切断を `ContentDeliveryException(TransportFailure)` で投げ、404 だけを「無い」にする（13 章「HTTP の取得口」）。取得元は再試行しない。
  - **調停:** `ContentAcquisition` は取得元ごとの試行を `ContentAcquisitionResult.Attempts`（段・取得元・outcome（`Unavailable`・`Unreachable`・`Integrity` 等）・理由）に残す。全ての取得元が届かなかった時も、404 で「無い」と答えた時も、結果の状態は同じ `NotFound` で、理由は `No origin could deliver the target <revision>.` だけである（`ContentAcquisition.cs` の取得元が尽きた枝）。一過性か確定かの区別は結果の状態に無く、attempts の outcome にだけある。
  - **単位の供給:** `ContentUnitSupply` は要求の組の取得が失敗すると、組の待ち手を `ContentUnitSupplyException`（状態と `result.Reason`）で失敗させて終える。失敗を覚えないので、同じ単位の次の要求は新しい組で取り直す（`EnsureRegisteredAsync`）。先読みは 1 回失敗したら、その供給の寿命の間は二度と始めない（`ContentUnitSupply` の remarks「先読み」）。組の record（`ContentUnitSupplyBatchRecord`）と log の 1 行（`[ContentUnits] supply …`）の失敗の欄は例外の message だけで、取得元ごとの attempts は写さない。
  - **Play の入口と遷移:** 単位の供給元の `RegisteredUnitsProvider.PrepareAsync` が `EnsureRegisteredAsync` を待ち、失敗は `ContentRequestLoader` が `CandidatePreparationFailed` で包む。SampleGame の Title の「スタート」は `SwitchScene(Title → Home, CancellationToken.None)` を投げっぱなしで呼ぶ。`SceneDirector.SwitchSceneCore` は loading の表示の後（PoNR）に Title を unload してから Home を `AddScene(…, CancellationToken.None)` で足すので、Home の追加が失敗すると Title は既に無く、loading の表示を閉じた空の画面が残る。Title は失敗を `ZLogError`（`Title → Home 失敗 …`）に書くだけで、利用者が取り直す口は無い（Title が無いので「スタート」も押せない）。60 分の停止はこの形である。
  - **Play の前の取得（host）:** SampleGame の Editor の host の取得の操作（`ContentAcquireLauncher`、`ContentUnitAcquireStep`）は Play の前に base（目的 build、または単位の起動の組）を取る。失敗は Play の拒否として窓に出る（窓に Cancel がある）。取り直しは利用者が Play を押し直す。
- UC ごとの利用者の入力:

  | UC | 利用者が選ぶ・入れるもの | 機械が決めるもの | 誰がいつ決めるか | 目的からの正当化 |
  |---|---|---|---|---|
  | U-1 LAN の取得元から Play する（今のまま） | 取得元の URL（`OSMContentOrigin.json`）、Play の操作 | 取得の対象、取得元の当たる順 | 開発時の宣言（URL）、実行時の操作（Play） | 既存。このスライスは足さない |
  | U-2 Play の中で切断と復帰が起きる | なし | 一過性か確定かの分類、取り直しの間隔、待つ上限、上限の後の止まり方 | 自動導出（分類）、既定値（間隔と上限。D-1） | 目的が「手で Play をやり直さずに」なので、利用者の入力を足さない。上限を利用者の設定にしない（設定は目的から正当化できない。値は担当が実測から決める） |
  | U-3 待っている・止まったことを知る | なし（読むだけ） | Console の行の内容と時点（D-3） | 既定値 | 目的の「続けられない事が分かる形」 |

## 2. 意思決定と受け入れ境界

### 2.1 理想の形と、そこからの距離

理想の形（今の code の制約を外して書く）:

| 持ち手 | 知ること・持つ責任 | 理想の形 |
|---|---|---|
| 取得元（`HttpContentArtifactSource`、`ContentOrigins.Http`） | 1 回の HTTP の要求が届かなかった事実と理由（接続できない、期限、途中の切断、5xx）。利用者の待てる時間は知らない | 失敗を正直に返すだけで、自分では取り直さない（中で取り直すと期限 30 秒が回数倍になり、調停の取得元の順と理由の記録が隠れる）。**今の形のまま** |
| 調停（`ContentAcquisition`・`ContentUnitAcquisition`） | 取得元ごとの試行の結果。全ての取得元が「届かない」で終わったのか、誰かが「無い」「壊れている」と答えたのか | 結果が「一過性（全ての取得元に届かなかった）」と「確定（無い・整合性・使えない・到着点）」を機械で読める形で返す。取り直しはしない（待つ理由を持つ呼び手を知らない）。**距離: 分類が attempts の outcome の文字列にしか無い** |
| 単位の供給（`ContentUnitSupply`） | 待ち手が居るか（要求）、居ないか（先読み）。組を直列に回す唯一の持ち手で、停止の経路を持つ | 要求の組が一過性で失敗したら、待ち手が居る間、上限の時間まで間隔を空けて同じ組を取り直す。上限を超えたら待ち手を「届かない」理由つきで失敗させる。先読みは一過性の失敗で止まっても、供給の取得が後で成功したら再開する。待ちの途中の停止は待ちを即座に打ち切り、lease を返す。**距離: 取り直し・待ち・再開が無い** |
| Play の入口（resolver の候補の準備、SceneDirector） | 遷移の PoNR。PoNR の後は取り消さない | 準備の待ちは供給の上限で必ず終わる（今は `CancellationToken.None` で、供給が終わらせない限り終わらない）。PoNR を跨ぐ失敗の巻き戻しは SceneDirector 全体の契約で、network に固有ではない。**距離: 上限は供給が持てば足りる。巻き戻しは別の問い（D-2）** |
| host（SampleGame の Editor の Play の入口） | 利用者と取得元の列。窓と Cancel | Play の前の取得も同じ一過性の分類で待てる（窓の Cancel で止められる）。止まった時に何が届かなかったかを示す。**距離: Play の前は失敗が窓に見えて止まるので、目的の「分かる形で止まる」は今も満たす（D-4）** |
| game（Title） | 遷移を始めた事 | 何もしなくてよい（供給と入口が上限と理由を持つ）。 |

切断を知るのは取得元（1 回の要求の失敗）と調停（全取得元の失敗の集まり）で、取り直すのは単位の供給である。OS の network の event（`NetworkChange` や `Application.internetReachability`）は使わない: LAN の到達は internet の到達と違い、Unity の Mono での event の確かさも測っていない。復帰は取り直しの試行そのもので確かめる。

このスライスの範囲（距離のうち、目的に要る分）:

1. 調停の結果の一過性の分類（取得元が尽きた枝で調停が internal の印として結果に持つ。attempts の文字列を読み直さない。public の状態の値は変えない。§3）と、要求の組・先読みの record と log への取得元ごとの試行の理由。**観測の口を先に要るものとして扱う。** 理由: 取り直しの判定そのものがこの分類に依り、受け入れ条件の観測（なぜ取り直したか・なぜ止めたか）もこの口から読む。後に分けると、取り直しを口無しで作ってから口を足す 2 度の変更になる。
2. 要求の組の取り直し（待ち手の数に依らず、供給の「届かない期間」の上限まで。§2.3 の I2）。上限の後は「届かない」と分かる失敗。
3. 先読みの再開（一過性の失敗で止まった先読みを、その後の要求の組が取得元から bytes を受けて成功した後に再開する。先読みの仕事そのものは取り直さない。確定の失敗では今のまま止める）。
4. 待ち・取り直しの途中の Play の停止の後片付け（U11 の (bx) を含む。下の 2.5）。

### 2.2 このスライスが答える問い

LAN の取得元から単位を取る Editor の Play の中で、全ての取得元に一時的に届かなくなった要求の組と先読みが、network の復帰の後に利用者の操作なしで取得と遷移を続け、上限を超えた時は届かなかった取得元と理由が分かる形で止まり、その間のどの時点の Play の停止も取得の資源を残さないか。

### 2.3 進める最低条件

#### 不変条件

- **I1 確定した失敗を取り直さない。** 全ての取得元が「無い」（404）と答えた・整合性の失敗が 1 件でもある（届かない取得元と混ざっても `IntegrityFailure` のまま確定）・取得元の実装が投げた（`Threw`）・照会と違う entry（`MismatchedEntry`）・組の不完全（`Incomplete`）・整合性の失敗・使えない対象（`TargetUnusable`）・到着点と容量の失敗（`ArrivalFailure`・`BudgetUnsatisfied`）・登録の検証の失敗は、今と同じく 1 回で待ち手を失敗させる。取り直しは検証を通らない bytes を公開しない（installer の規則のまま）。
  - 崩しうる経路: (a) 調停の取得元が尽きた枝は、404 と接続の失敗の両方を `NotFound` にする（`ContentAcquisition.cs`）。状態だけで分類すると 404 を取り直す。(b) 複数の取得元の一部が 404、一部が届かない時（混在）。(c) `ContentUnitAcquisition` の組の確認の `BudgetUnsatisfied` は `UnitFailed` の理由の文にだけ出る。(d) 取得の後の lease の中の検証（`VerifyAppendInsideLease`）の失敗と、区間の追加の失敗は取得の結果ではない（供給の `catch`）。(e) 先読みの失敗（`ArrivalFailure` で cache を減らさない規則）を一過性と読む。(f) 取消（`Canceled`）を一過性と読む。(g) 照会の段の `Unavailable` は今 `ContentAcquisitionRules.ForQuery` で `Unanswered` にまとめられ、404 の `NotFound` と同じ枝を通る（分類は調停が取得元ごとに持つ必要がある）。
  - 探索した境界: `ContentAcquisition` の結果の作り（`Finish` の全ての呼び出し）、`ContentAcquisitionRules` の分類、`ContentOriginGuard` の pre-read の `Unreachable`、`ContentUnitAcquisition` の結果の状態、`ContentUnitSupply` の `RunBatchAsync`・`RunPrefetchAsync`・`RunSectionAsync` の失敗の枝。A2 で閉じた: 供給の経路（`AcquireLeasedAsync`）は索引を読まないので索引の照合の段を通らない。分類の表（取り直す outcome の許可の列）: 照会の `Unavailable`、pre-read と install の `Unreachable` が 1 件以上あり、`Integrity`・`Threw`・`MismatchedEntry` が 0 件で、取得元が尽きた `NotFound` で終わった単位の取得だけを一過性にする（許可の列で書き、「確定でなければ取り直す」と書かない）。directory の取得元の install の途中の file の欠けも `Unreachable` になるので一過性に入る（取得元の型で分岐しない 13 章の規則のまま。上限の分だけ確定が遅れる）。
- **I2 届かない間の待ちは上限の後に新しい試行を始めない。** 供給は「届かない期間」を 1 つ持つ: 最初の一過性の失敗の時刻に始まり、取得元から bytes を受けた取得（または取得元に触れずに着いた取得）で終わる。期間の始まりから上限（D-1）を過ぎた後、どの組も新しい取得の試行を始めず、その時点で一過性の失敗で終わった組の待ち手を失敗させる。次の試行の予定の時刻が上限を超えると分かった時点で、待たずに失敗させる。走っている 1 回の試行は今の期限（応答 30 秒・無通信 30 秒）か Play の停止で終わり、上限で切らない。上限の後の失敗は record・log・例外の文に「届かない」（一過性の分類、取得元ごとの最後の理由、取り直しの回数、届かない期間の長さ）を出す。
  - 崩しうる経路: (a) 1 回の試行そのものが長い（期限は 30 秒×段。body を少しずつ送り続ける server は無通信の期限に当たらず、試行は上限を超えて続く。これは 13 章の「止めるのは呼び手の取消」のままで、このスライスは保証しない（§2.5）。(b) 走っている組に後から合流した待ち手（合流は同じ組の結果を共有する）。(c) 取り直しの間に独立した要求が列に入る（直列の worker）。期間を組ごとに持つと、列の 2 組目が上限の 2 倍待つ。期間を供給に 1 つ持つので、2 組目は期間の上限の後に最大 1 試行で返る。(d) 先読みの仕事が走っている間に来た要求（要求は先読みの終わりまで列で待つ）。(e) 取得の呼び手は Title の遷移だけでなく、起動の上書きの段（`ContentUnitStartup` の残りの単位の `EnsureRegisteredAsync`。起動の token を渡す）と Play の複製の前の単位の登録もある。どれも同じ供給を通る。
  - 探索した境界: 供給の列と合流（`EnsureRegisteredAsync` の `_running` の合流の条件、`NextBatch`）、`HttpContentArtifactSource` の 2 つの期限、上の呼び手。未確認: Unity の Mono の `HttpClient` が Wifi の消失の後に接続の pool の接続（half-open）で無通信の期限より長く塞がる経路があるか（2 台の T3 で見る）。
- **I3 取り直しは同じ対象だけを取る。** 取り直しは同じ単位の組を、同じ索引の digest の pin で取る。別の revision・別の単位・別の取得元の列へ進まない。
  - 崩しうる経路: 取り直しの間に列の要求が組を作り直す（組の単位が変わる）。取り直しの組が、待ち手の居なくなった単位を取り続ける（待ち手の数に依らず上限まで取り直すと決めたので、待ち手の数を新しい状態として持たない。同じ組を取るだけで別の対象へは進まない）。A2 で試して破れなかった順序: 取り直しの間の別の要求、待ち手の取消、試行の間の別の process の追い出し。
- **I4 停止は待ちを残さない（(bx) を含む）。** 待ち・取り直し・止まる server の試行のどの時点で Play を止めても、`Stop` は取り直しの待ちを即座に打ち切り、待ち手を停止で失敗させ、取得の lease を返す。Play の停止の後、取得する側の Unity の process の取得元への接続（`Established`・`CloseWait`・`FinWait*`）は 0 に戻り、`staging/` は空で、次の Play の取得と登録は前の Play の取り直しの影響を受けない（前の Play の継続が次の Play の session に作用しない）。
  - 崩しうる経路: (a) 取り直しの待ちが `_stop.Token` を見ない（間隔の待ちが停止で起きない）。待ちを PlayerLoop の上の待ち（`UniTask.Delay` の既定など）にすると Play の停止の後に起きず、worker と明示の close（`WhenWorkerDoneAsync`）が終わらない（remarks の「PlayerLoop が再開しなくても返る」に反する）。(b) 停止の後に取り直しの次の試行が始まる（停止と試行の開始の競り）。(c) 止まる server の試行の中の停止（13 章「取消」: 打ち切った読みは後で戻り、捨てた send・read の linked source は task の終わりに破棄する）。(d) session の停止の経路の順（`ContentDirectorySession` が停止の最初で `Stop` を呼び、worker の終わりは待たない。明示の close だけが `WhenWorkerDoneAsync` を待つ）。(e) domain reload（Domain Reload 有効の Play、Play の中の script の compile）。
  - 探索した境界: `ContentUnitSupply.Stop` と lease の持ち主の 3 つの状態（remarks の (a)〜(c)）、`ContentUnitStartup` の起動の失敗の後始末。未確認: domain reload の窓（13 章「まだ保証しないこと」の既知の crash。このスライスは触らず、確かめない）。

#### 成立条件

- **S1 要求の組の継続。** 全ての取得元に届かずに終わった要求の組は、上限の内に取得元へ届けば、利用者の操作なしに同じ組を取り直して登録まで進み、待っていた遷移が続く（Title → Home → 季節の Scene の stable）。
- **S2 先読みの再開。** 一過性の失敗で止まった先読みは、同じ供給のその後の要求の組が取得元から bytes を受けて成功した後に再開し、失敗した単位を含む残りの単位を取る（cache だけで着いた要求の組では再開しない: 届かない間に要求のたびに先読みの試行が走り、次の要求を塞ぐため）。先読みの仕事そのものは取り直しの loop に入れない（走っている先読みが要求を上限まで塞ぐため）。確定の失敗で止まった先読みは今のまま再開しない。
- **S3 理由の観測。** 要求の組と先読みの仕事の失敗の record と log の行に、分類（一過性・確定）、取得元ごとの最後の試行（段・取得元・outcome・理由）、取り直しの回数、取り直しの待ちの所要が出る。成功した組でも、取り直した回数と待ちの所要が出る。取り直しの待ちは `acquireMs` に混ぜず別の欄（`retries`・`retryWaitMs`）にする（段の所要の読み違いを防ぐ）。取り直しのたびに main thread で Warning の 1 行（組の番号、回数、上限までの残り、取得元ごとの outcome と理由）を書き、復帰で 1 行書く。停止の後・次の Play では書かない（今の `WriteLog` と同じ規則）。
- **S4 止まり方の観測。** 上限を超えた時、待ち手の失敗の理由（`ContentUnitSupplyException` の文。`CandidatePreparationFailed` の内の例外として Title の `Title → Home 失敗 …` の行にそのまま出る）に、届かなかった取得元と最後の理由と届かない期間の長さが入る（D-2・D-3 の推奨の形。SampleGame は変えない）。

### 2.4 受け入れ条件（A3 統合案。test の名前は仮で、完全名は凍結の前に固定する）

供給の test は、時間の源（供給の既存の時計の口 `_clock` と、間隔の待ちの時間の源）を注入して進め、`Task.Delay` を使わない。停止の token と待ちの合成は製品の供給の code に置き、注入しない（AC6 が製品の合成を通る）。既定の待ちは PlayerLoop に依らない（thread pool の timer と token の登録）。

| AC | 条件 | 検証 | 紐付け |
|---|---|---|---|
| AC1 | 偽の取得元が単位の照会に N 回（上限の内）接続の失敗を返してから成功する時、要求の待ち手は成功し、失敗した単位の照会（`FindAsync`）は N+1 回、record は `retries=N`・`retryWaitMs` が間隔の和、Warning の行は N 行と復帰の 1 行。先に入った単位は 2 回目以降 `AlreadyInstalled` で取得元を呼ばない | EditMode（offline） `ContentUnitSupplyRetryTests.TransientThenRecovered_RequestSucceeds` | S1、S3、I2 |
| AC2 | 失敗が上限を超えて続く時、次の試行の予定が上限を超えると分かった失敗の時点で待ち手は失敗し、その後に試行を始めない。例外の文と log の行に「届かない」、取得元ごとの最後の理由、回数、期間の長さが出る。合格例（上限 60 秒、間隔 8 秒）: 56 秒の失敗で 64 秒が上限を超えるので 56 秒で失敗させる。不合格例: 64 秒に試行を始める、待ってから試行せずに 64 秒で失敗させる | EditMode `…ExhaustedBound_FailsWithUnreachableReason` | I2、S3、S4 |
| AC2b | 独立した 2 つの要求が列に並ぶ（A の組が届かずに取り直している間に B が列に入る）時、B の待ちは供給の届かない期間の上限の後、最大 1 試行で返る（上限の 2 倍待たない）。A が復帰で成功すれば B も続けて成功する | EditMode `…QueuedIndependentRequest_SharesTheUnreachablePeriod` | I2 |
| AC3 | 確定の行（全ての取得元が 404、整合性の失敗、整合性と届かないの混在、`Threw`、`MismatchedEntry`、`TargetUnusable`、容量の不足、`Incomplete`、lease の中の検証の失敗、区間の失敗、`Canceled`）は取り直し 0 回で、今と同じ例外の型・状態で失敗する。取得元 2 つの片方が 404・片方が届かない時は一過性として取り直す（届かない方が復帰すれば取れる） | EditMode（行ごとの case） `…DefinitiveFailure_IsNotRetried`、`…MixedOrigins_TransientWins`、調停の印の表の test（`ContentAcquisitionRulesTests`） | I1 |
| AC4 | 取り直しの間の組の単位・索引の digest・取得元の列が最初の試行と同じ（偽の取得元が受けた要求の列で見る）。取り直しの間に別の単位の要求が来ても組に混ぜない | EditMode `…Retry_KeepsTheSameBatch` | I3 |
| AC5 | 先読みが一過性で止まった後、要求の組が取得元から bytes を受けて成功すると、先読みが失敗した単位から再開する。cache だけで着いた要求の組では再開しない。確定の失敗の後は再開しない。先読みの仕事は取り直さない | EditMode `ContentUnitPrefetchTests` に case を足す | S2、I1 |
| AC6 | 取り直しの間隔の待ちの中・試行の中・上限の失敗の直後の各時点で `Stop` すると、待ち手は停止の例外で返り、次の試行は始まらず（偽の取得元の呼び出しの数が増えない）、lease は返り、`WhenWorkerDoneAsync` が終わる。間隔の時間の源が永遠に進まない時も、`Stop` の後に worker が終わる。捨てた取得元の操作の数え（`AbandonedOperations*`）が揃う。停止の後に Warning の行を書かない | EditMode `…StopDuringRetryWait_ReleasesEverything`（時点ごとの case） | I4 |
| AC7 | 模擬の server が要求の組の対象の単位の最初の M 回の接続を、要求を読んだ後に応答せずに切る（§5.3 の規則）。「スタート」の時点で対象の単位が cache に無い事を record で確かめる。Title の「スタート」の後、利用者の操作なしに季節の Scene が stable になり、supply の行に `retries` と理由、Warning の行が出る | T3（1 台、模擬の server。§5.3 の `R1`） | S1、S3 |
| AC8 | 模擬の server が上限より長く切り続ける。上限の後に `Title → Home 失敗` の行が届かない理由つきで出て、Play を止めた後の接続 0・`staging/` 空・次の Play が成功する | T3（1 台。`R2`） | I2、S4、I4 |
| AC9 | 止まる server（応答の head の前、body の途中）に要求の組と先読みが当たっている間、および取り直しの間隔の待ちの中に Play を止める。止めた後の接続 0、`staging/` 空、次の Play の同じ単位の取得と登録が成功する（前の Play の lease や継続に止められない）（U11 の (bx)） | T3（1 台。`R3`） | I4 |
| AC10 | 実の Wifi の切断（Y の driver が Wifi を約 10 秒切ってつなぎ直す）を、要求の組の前に入れる。利用者の操作なしに季節の Scene が stable になり、supply の行の `retries` が 1 以上 | T3（2 台。`R4`） | S1、I2 |

R5（body の転送の途中の切断）は観測の case で、合否に使わない: TCP が 10 秒の切断を生き延びると失敗も取り直しも起きずに続きうる。AC10 と S1 の結び付きは R4 だけが担う。

### 2.5 ここでは答えない問いと所有する後続、スライス分割の判断

- 遷移を巻き戻す・PoNR の後の失敗の後に利用者が取り直す口（D-2 で (b) を選んだ時）: 後続の行（S5 の状態の読み口・明示の操作と合わせるかは owner が行を置く時に決める。今は U11 へ）。
- Play の前の取得の取り直し（D-4 で「含めない」の時）: U11 に残す。
- Game view の overlay で待ちを見せる（D-3 で (b) を選ばない時）: [EDITOR_WORKFLOW_PROGRAM.md](EDITOR_WORKFLOW_PROGRAM.md) の状態の表示の行の入力。
- 2 台を超える構成（U11 の (bw)）、並列の取得（S4-4b-10）、Player（S4-5）。
- 少しずつ bytes を送り続けて期限に当たらない server の下で、走っている試行を上限で切ること（A2 の阻害の指摘 1。I2 は「上限の後に新しい試行を始めない」までを保証し、走っている試行は今の期限と Play の停止で終わる）: U11 へ。上限で試行を取り消すには、供給の停止と別の取消の token と、その結果の扱いが I1・I4 に要る。
- Play の前の取得（host）の取り直し（D-4 の (a)）: U11 へ。
- **スライス分割の判断:** 契機は 2 つあった。(1) 独立した変更理由の混在: 観測の口（record・log）と取り直しの仕組み。分けない: 取り直しの判定が観測と同じ分類に依り、AC の観測もこの口を読むので、分けると同じ分類を 2 度触る。(2) 独立して失敗しうる未知が複数: 仕組みの正しさ（1 台と offline で閉じる）と、実の Wifi の下の OS・Mono の socket の振る舞い（2 台でだけ見える）。分けない: 後者は前者の上の 2 case の確認で、新しい製品の変更を予定しない。ただし 2 台の case が仕組みの外の振る舞い（half-open の接続が無通信の期限より長く塞がる等）を見せたら、その対処は新しい事実として分類する（[新しい事実の分類](../../.agents/skills/osm-workflow/references/phases-and-handoff.md#新しい事実の分類)）。(bx) は同じ停止の経路を触るので同じスライスに入れる（取り直しの待ちが停止の経路に新しい状態を足すので、(bx) を後に分けると停止の順を 2 度確かめることになる。確かめる道具（止まる server）も同じ）。

### 2.6 owner に返す価値判断（未決事項）

担当が決めた事（理由は上と §3）: 取り直す持ち手は単位の供給（A0 だけから組んだ代替構成も同じ持ち手を推した）、取得元と調停は取り直さない、OS の network の event を使わない、観測の口を同じスライスで先に作る、(bx) を入れる、先読みの再開の条件、待ち手の数に依らず上限まで取り直す、上限は供給に 1 つの「届かない期間」で測る、上限・間隔の値（D-1 で有限を選んだ時の値。上限 60 秒、間隔 1・2・4・8 秒で以後 8 秒。internal の定数で、起動の key や public の設定にしない。値の根拠は観測した切断 7 秒と Windows の Wifi の再接続の所要で、凍結の前に Y の event log の S4-3b-2 の記録（`U2` の network-events）から測り直す）、public の状態の値を変えない事。

owner に返すのは次の 4 つ。owner は 2026-12-14 に回答の前に「phaseAのa3統合まで進めてドラフトpr作る」と指示したので、統合案（A2 と A3）は 4 つとも推奨の案で作る。凍結の時に owner が異議のある決定だけを指し、指した決定は §2・§5 を直してから凍結する（目的・利用者の欄は変わらないので目的レビューはやり直さない）。

- **D-1 Play の中で届かない時、どこまで待つか。**
  - (a) 有限の上限まで待って取り直し、超えたら止まる（推奨）。7 秒の切断は利用者の操作なしに続き、server が落ちたまま・URL の誤りは上限の後に理由つきで止まる。上限の間は loading の黒い画面のまま待つ。
  - (b) Play を止めるまで待ち続ける。復帰がいつでも続くが、取得元が戻らない時は今と同じく黒い画面のまま止まって見え、「続けられない事が分かる形」にならない（理由の行を待ちの間に出しても、止まったのか待っているのかを利用者が決められない）。
  - (c) 自動では取り直さず、止まった後に利用者の操作で取り直す口を作る。PoNR の後で Title が無いので、口は SceneDirector か host に新しく要る（D-2 の (b) と同じ規模）。
- **D-2 上限の後に止まった時、画面をどうするか。**
  - (a) 今の形のまま（Title は unload 済みで空の画面。Console の error に届かない取得元と理由が出る。続けるには Play を止めてやり直す）（推奨）。目的の「続けられない事が分かる形で止まる」を満たし、SceneDirector の PoNR の契約を変えない。
  - (b) 遷移を巻き戻して Title に戻す、または取り直しの口を出す。PoNR の後の失敗の扱いは network に固有でなく SceneDirector 全体の契約なので、別のスライスにする（このスライスの範囲は変えない）。
  - (c) host が Play を自動で止め、dialog で理由を出す。黒い画面に留まらないが、止めた後の状態（Scene・log）を開発者が見られない。
- **D-3 待っている間を利用者にどう見せるか。**
  - (a) Console の行だけ（取り直しのたびに Warning の 1 行（回数・上限までの残り・取得元と理由）、復帰で 1 行、上限で失敗の行）（推奨）。開発者は Console を見ており、画面は loading の表示のまま。
  - (b) Game view に「取得元に届かない・再試行中」の overlay を出す。Play の入口の状態の表示は S5（EDITOR_WORKFLOW_PROGRAM）の範囲なので、このスライスで作ると二重になる。
- **D-4 Play の前の取得（Play を押してから Play に入るまで）も同じく待つか。**
  - (a) 含めない（推奨）。Play の前の失敗は今も窓の拒否で見えて止まり、目的の「続けられない事が分かる形で止まる」を満たす。取り直すには Play を押し直す。U11 に残し、要る時に行を置く。
  - (b) 含める。Play の前の 7 秒の切断も押し直さずに続く。SampleGame の host の取得の操作（窓・Cancel・script の reload の直前の取消の 5 秒の待ち）に同じ分類と待ちを入れる。変更は host と、reload の取消との順の確かめが増える。

### 2.7 判定定義と停止規則

- GO: §2.3 の不変条件と成立条件の全てを §2.4 の AC で示し、判定必須テスト（§5）が全て `Passed`、T3 の各 case が期待の観測を残す。
- NO-GO: どれかの AC の不成立、または不変条件を破る順序が見つかった。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約: `AGENTS.md` の常時契約のうち、テストで `Task.Delay` / `Thread.Sleep` を使わない（取り直しの間隔と上限は時計と待ちの口を注入して進める）、新規・編集する `.cs` の先頭の `#nullable enable`、`record` を使わない、公開 API のログ抽象（供給の log は今の `UnityEngine.Debug` の 1 行の形を続ける）、偽 null。

## 3. 責務マップ（A3 統合案）

| file | 責務 | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 現在行数 → 予想 |
|---|---|---|---|---|---|---|---|
| `Runtime/BuildContent/Distribution/ContentAcquisitionRules.cs` | 取得元ごとの失敗の種別に照会の `Unavailable` を「届かない」として持たせ（今の `Unanswered` の行動は変えない）、取得元が尽きた時の一過性の判定（§2.3 の I1 の許可の列）を表の 1 か所に置く | 分類の規則 | static、状態なし | なし | internal | `ContentAcquisitionRulesTests` に表の行を足す | 135 → 約 165 |
| `Runtime/BuildContent/Distribution/ContentAcquisition.cs`・`ContentAcquisitionTypes.cs` | 取得元が尽きた枝で、一過性かの印を `ContentAcquisitionResult` の internal の欄に入れる。状態・理由・attempts は変えない | 分類の記録 | 結果と同じ | Rules | internal の欄だけ（public の面は変えない） | `ContentAcquisitionTests` に印の assert | 453 → 約 465、258 → 約 270 |
| `Runtime/BuildContent/ContentUnitSupplyRetry.cs`（新） | 取り直しの方針の純関数: 間隔の列、上限、届かない期間、次の試行を始めるか・待たずに失敗させるか。時刻は供給の `_clock` の値を受け、2 つ目の時計を持たない | 上限・間隔の値（D-1） | 状態は供給が持つ（期間の始まりの時刻）。この file は値を受けて答えるだけ | なし | internal | 時刻を値で渡す表の test | 0 → 約 70 |
| `Runtime/BuildContent/ContentUnitSupply.cs` | 要求の組の取り直しの loop（`AcquireLeasedAsync` の呼び出しの周り、受け渡しの前に閉じる。Handoff の状態を増やさない）、届かない期間の状態（`_sync` の中）、間隔の待ちと停止の token の合成（既定は thread pool の timer）、先読みの一過性の失敗の保留と再開、途中の Warning の行（main thread へ渡し、停止を確かめ直す） | S1・S2・I2・I4 | 既存 | 上と Records | internal（間隔の時間の源の注入の口は internal の constructor の引数） | 新しい `ContentUnitSupplyRetryTests`、`ContentUnitDemandTests`・`ContentUnitPrefetchTests` | 685 → 約 780。500 行を既に超えている。分割しない理由: 状態の移り変わりは全て `_sync` の中にあり、停止は Handoff の状態で lease の持ち主を決める。取り直しの loop を受け渡しの前に閉じて Handoff の状態を増やさないので、停止の経路は今の (a) の所有のまま。方針の純関数は別 file へ出す |
| `Runtime/BuildContent/ContentUnitSupplyRecords.cs` | record と log の行に `retries`・`retryWaitMs` と、取得元ごとの最後の試行の要約（`id:outcome:reason`）を足す。途中の Warning の行と、`ContentUnitSupplyException` の文の書式も同じ file に置く | S3・S4 | 既存 | 結果の型 | internal | 書式の test（照合の script の入力なので欄の順を固定） | 153 → 約 210 |
| `Runtime/Bootstrap/ContentUnitStartup.cs` | 供給を作る時に既定の方針を渡す（配線だけ） | 配線 | 既存 | 上 | internal | 既存の起動の test | 変化は数行 |
| 既存の test の harness（`Tests/Editor/Build/Units/UnitDemandHarness.cs` ほか） | 既存の test が要求の失敗を待つ case（directory の取得元の install の失敗の注入は新しい分類で一過性になる）に、取り直し 0 回の方針と時間の源を注入する | 既存の test の意味を変えない | — | — | — | — | 数十行 |
| `Tests/Editor/Build/Units/ContentUnitSupplyRetryTests.cs`（新） | AC1〜AC6 | — | — | 偽の取得元に「N 回だけ投げる」を足す | — | — | 新 約 400 |
| `tools/s43b-lan-server.ps1` | 規則に「要求を読んだ後に応答せずに接続を切る」を足す | AC7・AC8 の注入 | test の道具 | なし | — | — | 608 → 約 630 |
| `tools/s43b4-lan-reconnect.ps1`（新） | R1〜R5 の case（S4-3b-2 の driver の 2 台の調整の口と同じ形。Wifi を切ってつなぎ直す操作は Y の側の case にだけ置く） | T3 | test の道具 | Harness の scenario の基盤 | — | — | 新 |
| `tools/s43b2-lan-cross-machine.ps1` | 変えない。その `U2`（503 を 1 回返して先読みを止め、残りを要求の組に取らせる）は、このスライスの後は 503 が一過性で取り直され、先読みが再開するので前提が変わる。Harness README と driver の冒頭の注記に、S4-3b-4 の後は `U2` の前提が成り立たない事を書く | 記録 | — | — | — | — | 注記の数行 |
| `13-resource-system.md`・実測の事実・Harness README | harvest（「単位の追加」の供給の取り直しと先読み、「まだ保証しないこと」の再試行・合流・少しずつ送る server の項の書き替え） | — | — | — | — | docs-audit | — |

public の状態の値（`ContentAcquisitionState.NotFound` 等）は変えない。理由: 呼び手（host の取得の操作・窓・test）が状態で分岐しており、一過性の分類は供給だけが使う。asmdef の参照は足さない。依存方向は今のまま（Distribution ← BuildContent の供給 ← Bootstrap）。

## 4. 実装計画

- 変更対象: §3。
- 順序: 分類（Rules の表と調停の印、表の test）→ record と log の欄 → 取り直しの方針 → 既存の test の harness の注入 → 供給の loop と停止 → 先読みの再開 → 模擬の server の規則 → driver の case。
- Phase B から Phase A へ差し戻す条件: 分類を public の型に出す必要が出た、`SceneDirector` か `RegisteredUnitsProvider` の契約を変えないと I2 を満たせない、2 台の case が仕組みの外の振る舞いを見せて製品の変更が要る。
- 対象外を維持する方法: 取得元（`HttpContentArtifactSource`）と調停（`ContentAcquisition`）の振る舞い（状態・理由・attempts・取得元の当たる順）は変えない（調停は internal の印を足すだけ）。SampleGame の code は変えない（D-2・D-4 が推奨のとき）。

## 5. テストとレビュー計画（A1 初稿）

### 5.1 テストの段

- 単体テスト: 分類の表（I1 の経路ごとの行）、方針（時計を注入）、供給（`UnitDemandHarness` の偽の取得元に「N 回だけ投げる」を足す）。待ちは時計と待ちの口の注入で進め、`Task.Delay` を使わない。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.Editor.Build.Units`（`ContentUnitPrefetchTests`・`ContentUnitDemandTests`・`ContentUnitOverlaySessionTests` を含む）と `OneStarMaker.Tests.BuildContent.Distribution`（変えた型を参照する既存の test を検索で足す）。
- 判定必須テスト: AC1〜AC6 の test の限定 run と T3 の R1〜R5。test の完全名は A3 で固定する。全 EditMode 回帰は含めない（全回帰ゲートで流す）。
- 誤った実装の patch（凍結の前に名指しの test と一緒に固定する。候補）: P1 一過性の分類が 404 だけの取得元を含む（AC3）、P2 上限の後も試行を始める（AC2）、P3 間隔の待ちが停止の token を見ない（AC6 の「時間の源が進まない」case）、P4 取り直しが組を作り直す（AC4）、P5 先読みが確定の失敗の後も再開する（AC5）、P6 例外の文と log の行に取得元ごとの最後の理由を写さない（AC2）、P7 届かない期間を組ごとに持つ（AC2b）、P8 整合性と届かないの混在を一過性にする（AC3）、P9 先読みが cache だけの要求の成功で再開する（AC5）。
- 全回帰ゲートの適用除外: なし。実行条件は `-WithGraphics`。

### 5.2 動作確認と判定 C の担当

- 動作確認: 1 台の case（R1〜R3）は B の出口で実行担当が 1 回ずつ。2 台の case（R4・R5）は Y の実行担当（owner の PC Y の上の session）。
- 独立レビュー・証拠の監査: 行う（`risk: high`）。担当は A3 で決める。

### 5.3 操作・実行時の検証経路

基盤は [Harness README](../../tools/Harness/README.md)「実機の検証の scenario」。1 台の case は X の 2 つの checkout（配る側の模擬の server と取得する側の窓のある Editor）、2 台の case は S4-3b-2 の 2 台の形（X は有線で配る、Y は Wifi で取る）。

| case | 担当・環境 | 操作 | 観測と合否 |
|---|---|---|---|
| R1（AC7） | X の 1 台。模擬の server（loopback） | 単位の revision の Play。要求の組の対象の単位は「スタート」の時点で cache に無い物にする（先読みの順で後になる単位を対象に選ぶか、先読みの最初の単位に 1 回だけの確定でない失敗を当てて先読みを止めておく）。その単位の path に「要求を読んだ後に応答せずに切る」の規則を `times` 3 で当て、「スタート」を送る。前提（対象の単位が cache に無い）が record で崩れた run は不成立として扱う | 季節の Scene の stable。`[ContentUnits] supply kind=Request state=Succeeded` の行に取り直し 3、理由に接続の失敗。利用者の操作の記録（driver の送った操作）が「スタート」1 回だけ |
| R2（AC8） | 同 | 上限より長く（規則の `times` を十分大きく）reset し続ける | 上限の後の `Title → Home 失敗` の行に届かない取得元・理由・待った時間。Play を止めた後の Y の取得元への接続 0、`staging/` 空、次の Play（規則を外して）が成功 |
| R3（AC9、(bx)） | 同 | 応答の head の前・body の途中で止まる規則に要求の組と先読みが当たっている間と、取り直しの間隔の待ちの中に Play を止める（各 1 回） | 止めた後の接続 0、`staging/` 空、次の Play の取得と登録が成功、log に停止の後の supply の行が出ない |
| R4（AC10） | X（有線、模擬の server）と Y（Wifi） | R1 と同じく対象の単位が「スタート」の時点で cache に無い事を前提にし、Y の driver が「スタート」の直前に Wifi を切り、約 10 秒後につなぎ直す | 季節の Scene の stable。supply の行の取り直し ≥ 1。Y の event log（`WLAN-AutoConfig`）の切断と再接続の時刻と、取り直しの試行の時刻の対応 |
| R5（観測。合否に使わない） | 同 | 模擬の server の遅い転送（S4-3b-2 の `U2` の送りの上限）で要求の組の body の途中に Wifi を約 10 秒切る | 記録だけ: 季節の Scene の stable か、最初の試行の失敗の理由（無通信の期限か接続の失敗か）と所要。half-open で無通信の期限（30 秒）より長く塞がったら、I2 の経路 (a) の未確認の答えとして記録する |

- 2 台が要る条件: 取得する側の network の interface が消えて戻る時の OS と Unity の Mono の socket の振る舞い（即座の `NetworkUnreachable` か、pool の接続の half-open か、address の変化か）に依る主張、つまり R4（と観測の R5）だけ。R1 の切り方（要求を読んだ後に切る）と実の Wifi の切断（経路が無く GET を出さない）は socket の上では違うが、どちらも取得口の `TransportFailure` になり、照会の段で `Unavailable`、pre-read と install の段で `Unreachable` に落ちるので、調停より上の分類と取り直しは同じ code を通る。模擬の server は全ての応答に `Connection: close` を付けるので、接続の pool の自動の再送が切断を隠さない。1 台では取得する側の interface を消しても loopback の server は届き続けるので作れない。仕組み（分類、取り直し、上限、再開、停止）の正しさは offline と 1 台の模擬の server で閉じる（S4-3b-2 の棚卸しの (3)「Wifi の切断・復帰を扱う時」はこの 2 case で満たす）。
- 未知の操作経路と疎通:
  - 模擬の server の reset の規則: 未実装の検証の支援（Phase B で足す）。既存の規則（`times`、`status`、`stallBeforeHeaders`）は S4-3b・S4-3b-2 で疎通済み。
  - Y の driver から Wifi を切ってつなぎ直す口（案: `netsh wlan disconnect` と `netsh wlan connect name=<profile>`。管理者の権限が要らない見込み）: **未確認。** X は有線で Wifi の interface が無い（`netsh wlan show interfaces` が空）ので、X では確かめられない。A3 の前に Y の実行担当が Y で 1 回（切断、event log の `WLAN-AutoConfig` の切断の event、再接続、LAN の server への到達）を確かめる。不成立（権限が要る、つなぎ直しが自動で起きない）なら、Y の上の手の操作を case に書くのではなく、管理者の権限で interface を切る形か、owner が Y の Wifi を切る観察記録の受理かを A3 で owner と決める。
- 人間の判断が必要な条件: なし（R4・R5 の Wifi の切断を手の操作にするなら A3 で追加する）。
- 高コスト証拠: なし（Player・Build を使わない。T3 は窓のある Editor の Play）。
- 判定 C の照合 script の方式: 判定 C の offline 実行（log の supply の行と driver の記録を照合する script を判定 C の担当が凍結版から書く）。合成 fixture の期待は A3 で固定する。
- 機械検査: `contract-audit`、`docs-audit`。
- A0/A1 主担当: AI（Claude Code、Anthropic）。
- 独立レビュー・証拠の監査の担当: A3 で決める。
- 独立性の推奨（別系列）を満たせない場合の記録: A3 で書く。

### 5.4 A2 の独立レビューと A3 の採否

- A2 の入力版: 固定 base `647b7f9b66eae7a735fb9d09076b763f0849b6e2` の clean な detached checkout、HANDOFF の固定 copy の sha256 `bebdfe04ffa1a9e1536986f206c3df89a3f2478c5acfde16e3e2e3d76e20839a`（同一 PC なので commit しない）。3 件とも Claude Code の subagent（Anthropic の起草と同じ model の別 session、`独立性制約あり`: 同じ系列なので共通の盲点がありうる）で、互いの指摘を渡していない。
  - **アーキテクチャゲート**（責務マップ、依存、寿命、テスト可能性と、I1〜I4 を破る順序）: 上の固定 base と HANDOFF copy。照合は一致。
  - **目的レビュー**: §1 の目的と利用者の原文だけ（sha256 `f08b5294cd04dba48423e94d7d15a0590cf523414257b6dcc781933c833222aa`）。file を読まず、tool を使っていない。
  - **A0 だけから代替構成**: A0 の packet（§1 から UC の表を除いた物、program の行、U11 の (bv)〜(bx)。sha256 `c6fb1a3020c36f239d6ec2c0a0745679a5b7d816e153d181017c079610c65d25`）と固定 base。初稿を読んでいない。
- A3 統合担当: AI（Claude Code、Anthropic。A0/A1 の主担当と同じ session）。採否:

| 出所 | 指摘 | 採否と理由 |
|---|---|---|
| ゲート 1（阻害） | I2 の「上限の内に必ず返る」は、少しずつ送る server の下の取り直しの試行で破れる | 採用（案 (i)）。I2 を「上限の後に新しい試行を始めない。走っている試行は期限と Play の停止で終わる」に書き直し、試行を上限で切ることは U11 へ（§2.5）。(ii) の上限での取消は停止と別の取消の結果の扱いを I1・I4 に足す必要があり、目的（切断の後に続く・分かる形で止まる）に対して少しずつ送る server は network の切断ではないので、このスライスでは持たない |
| ゲート 2 | 直列の worker で、列の 2 組目が上限の 2 倍待つ。起点の読みが曖昧 | 採用。供給に 1 つの「届かない期間」で上限を測る（I2）。AC2b を足した |
| ゲート 3 | 待ちの口を注入すると P3 を test で検出できない。PlayerLoop の待ちは停止の後に起きない | 採用。注入は時間の源だけ、停止の token との合成は製品の code、既定は thread pool の timer（§2.4 の前書き、§3）。AC6 に「時間の源が進まない」case を足した |
| ゲート 4 | 既存の test（directory の取得元の install の失敗の注入）と S4-3b-2 の `U2` の前提が変わる | 採用。既存の test の harness に取り直し 0 回の方針を注入し（§3）、起点 filter に足した。s43b2 の `U2` は直さず、前提が変わる事を注記する（§3。S4-3b-2 は完了した行で、`U2` を流し直す予定は無い） |
| ゲート 5 | 先読みが対象の単位を先に入れると、R1・R4 の要求の組が network に触れない | 採用。R1・R4 に「対象の単位が cache に無い」前提と、崩れた run を不成立とする規則を足した |
| ゲート 6 | AC2 の終わりの境界が I2 と食い違う | 採用。「次の試行の予定が上限を超えると分かった時点で待たずに失敗」に決め、合格例・不合格例を AC2 に付けた |
| ゲート 7 | 途中の Warning の行の置き場と AC が無い | 採用。S3 と §3 の供給・Records に置き、AC1・AC6 で行の数と停止の後に書かない事を見る |
| ゲート 8 | 分類の表に `Threw`・`MismatchedEntry`・`Incomplete` の行が無い。I1 と AC3 の混在の読み。索引の照合の段は通らない | 採用。I1 に許可の列と確定の行を書き、整合性と届かないの混在は確定（`IntegrityFailure`）と明記した。索引の照合の段の未確認を閉じた。directory の取得元の file の欠けは一過性に入る事を書いた |
| ゲート 9 | 「待ち手が居る間」は待ち手の数という新しい状態が要る。呼び手は Title だけでない | 採用。「待ち手の数に依らず上限まで取り直す」に変え、起動の上書きと Play の複製の前の登録を I2 の経路 (e) に足した |
| ゲート 10 | 新しい 2 file はそれぞれ 2 つの変更理由を持つ。2 つ目の時計を作らない | 採用。`ContentAcquisitionTransience` を作らず、分類は Rules の表と調停の internal の印に、要約の書式は Records に置いた。方針の file は供給の `_clock` の値を受ける純関数にした |
| ゲート 11 | AC1 の数え方、AC5 の範囲、cache だけの成功で先読みを再開すると要求を塞ぐ | 採用。AC1 は失敗した単位の `FindAsync` の数、AC5 は失敗した単位から・取得元から bytes を受けた成功だけで再開 |
| ゲート 12 | R1 と実の Wifi の socket の違い、`Connection: close`、R5 は TCP が生き延びると合格しうる | 採用。§5.3 に同じ code 経路を通る理由を書き、R5 を観測の case にして AC10 を R4 だけにした |
| 代替構成 | 取り直しの持ち手は単位の供給（取得元・調停・loader・host を比べて） | 初稿と同じ。根拠の補強として §2.6 に記録 |
| 代替構成 | 分類は文字列でなく型で、調停の取得元が尽きた枝で internal の欄に。`ForQuery` の `Unavailable` に種別を持たせる。`Threw` は取り直さない | 採用（§3、I1） |
| 代替構成 | 先読みの仕事を取り直しの loop に入れない。一過性の失敗は保留にして再開 | 採用（S2）。「列が空の間の間隔の後にも再開する」は不採用: 届かない間に先読みが試行を繰り返し、要求を塞ぐ（ゲート 11 と同じ理由） |
| 代替構成 | `retries`・`retryWaitMs` を別の欄に。例外の文に取得元ごとの outcome を入れ、Title の `ZLogError` にそのまま出す | 採用（S3、S4） |
| 代替構成 | 取り直しのたびに組の既に入った単位を全 hash で再検証する費用、捨てた HTTP の操作の蓄積 | 採用。間隔を置く理由として記録し、AC6 で `AbandonedOperations*` が揃う事を見る |
| 代替構成 | owner の判断は上限の後に見せる物（D-2 と同じ） | 初稿の D-2 と同じ。推奨も同じ (a) |
| 目的レビュー | 保証: 自動で再開して同じ Play で遷移が続く、有限の時間で止まった事と取得元が分かる、切れた取得の残りを使わない、一過性と確定を区別、Editor が固まらず利用者が Play を止められる | 初稿に無い保証は無い。S1・S4・I1（検証を通らない bytes を公開しない）・I4 に当たる。「Editor が固まらない」は取り直しの待ちが worker（thread pool）の上で main thread を塞がない事で満たし、AC6 の停止で見る |
| 目的レビュー | 作らない: 再試行の設定、手で再開する操作、server 側の変更、offline の常設 cache、network の監視と専用 UI、取得元の自動の切り替え、途中からの再開、Play 以外への対応 | 初稿はどれも作らない（D-1〜D-4 の推奨、対象外）。模擬の server の規則は test の道具で、配る側の製品の変更ではない |

- 目的・利用者の欄は変えていないので、目的レビューのやり直しは要らない。
- 影響する A2 観点の再レビュー: 要らないと判断した。A3 の変更はゲートの指摘をそのまま採った物と、代替構成の推した形への寄せで、新しい責務・依存・状態を足していない（供給の「届かない期間」の時刻 1 つはゲート 2 の提案そのもの）。外部計画レビューの 1 巡目が全体を読む。

## 6. Phase B 実装結果

## 7. Phase C

## 8. Phase C'

## 9. Phase D
