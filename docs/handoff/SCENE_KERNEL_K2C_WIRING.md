# K2c: 寿命の中核を製品へ本配線し、SceneDirector の旧い寿命の手順を消す

## 0. メタデータ

- type: `slice`
- status: `D`（判定 C は GO、証拠の監査は PASS、全回帰ゲートは通過）
- branch: `claude/scene-kernel-k2c`（PR の base は `develop`）
- implementation base commit: `30d5984b`（`develop`。A2 が読んだ `a8091777` との差は文書だけ。B の開始までに `develop` が進んだら、B の担当が取り込んで書き直す）
- implementation head commit: `e96658dfcb686146292ab37b47088c18a431bb5d`
- A3 凍結記録（revision 1）: 承認者 owner（root）、2026-12-28、対象 `bfb8a8b4f35635eb3a33e04e73a0bcc07d2062bf`。根拠: 主担当の会話で、外部計画レビュー 2 巡の反映の後に凍結するかを問い、owner が「新しいコメント来たので確認して そのあとで凍結しよ」と指示した。3 巡目の指摘は 1 件（X-6）で、対象の commit に反映した。決めた動きは変えず、I4 の例外の範囲を書いただけである。`c57f2fca` からの差はその反映だけで、反映の後の文は外部レビューに見せていない。凍結の commit が足すのは、この記録と §0 の欄だけである
- 凍結の後の追加（承認者 owner、2026-12-28）: program §9 の「旧い入口の削除から移送した入力」の 1（取り残される祖先）に当たる行が無かったので、§2.2 に「直る不具合」、AC2・AC3・AC8・AC11 にこの順の確認、§5 の patch の表に P25、§5.2 に 1 行を足した。B が「足してよいか」を問い、owner が「承認します」と答えた。目的・所有者・公開 API・決めた動きは変えていない
- risk: `high`（公開 API の振る舞い、所有者・寿命、並行処理を変える）
- owner: root（依頼者）
- created: 2026-12-28
- expires: 2027-03-31
- harvest to: `unity/Assets/Docs/Architecture/05-scene.md`、`21-scene-streaming.md`、`28-telemetry-contract-v3.md`、`tools/SceneKernelOfflineTests/README.md`、[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9
- Phase A snapshot: 不要（git の外の補助 file・期待値 file・script を使わない。AC14 の飛行の入力 `cell-centers.json` は、§5 に path と sha256 を固定した）
- Phase B result snapshot: 単独では作っていない（出口の版 `2f00b496` の §6 を、下の 2 つの bundle に入れた）
- evidence bundle: ローカル固定済み（未昇格）。作成した session の読戻しは済み。取得案内の file 名は `scene-kernel-k2c-judgement-c-1.md`（git 管理外。所在は起動指示で渡す）
- C' blind bundle（証拠の監査）: ローカル固定済み（未昇格）。引渡し未完了（監査の担当の取得と閲覧がまだ）。取得案内の file 名は `scene-kernel-k2c-audit-blind-1.md`（git 管理外。所在は起動指示で渡す）
- 引継ぎ票:
  - 次の Phase・役割: Phase C' の証拠の監査。判定 C は GO で終わった（§7）。
  - 引き継ぐ commit: この票を含む commit。SHA は起動指示と PR の状態ブロックで渡す。監査の対象は §0 の implementation head 欄の commit。
  - 監査の担当に渡す物: 監査用の取得案内（上の欄）と [phase-c-prime.md](../../.agents/skills/osm-workflow/references/phase-c-prime.md) だけ。この HANDOFF、PR の本文とコメント、判定用の取得案内は渡さない。
  - 担当の条件: 新しい session。これまでの担当と、判定 C に関わっていない者。
  - 進行役が先に見る所: §7 の判定 C の「判断の要る事実」（AC1 の証拠の出所、飛行の本数、1 本目の F5）。
  - 必要な権限: Artifact Storage の fetch（非仮想化の pwsh）。Unity と .NET の検査は流し直さない。
  - 停止規則: §2.6。
  - 監査の後: 判定 C と監査の所見の突き合わせ → 最終の head で全回帰ゲート → Phase D（下の進行役の票）。
- 進行役の票（発見 C からマージの後始末まで）:
  - 範囲: [工程](../../.agents/skills/osm-workflow/references/flow.md#工程) の順に、発見 C と独立レビュー → 所見の突き合わせ → 判定 C → 証拠の監査 → 突き合わせ → 全回帰ゲート → Phase D → マージ → 後始末。進行役は担当を別々の session で起こし、出口を確かめ、次へ渡す。レビューと判定を自分でしない。差し戻しの修正は B の担当（新しい session でよい）が行う。
  - 承認: owner が 2026-12-28（指示の時刻 `20261228T0911Z`）に、問題が無ければ Phase D・マージ・後始末まで進めるよう指示した。「問題が無い」は、§2.6 の判定定義で GO、証拠の監査が PASS、全回帰ゲートが通過、マージする head の CI が全部通過、届いた外部の所見に未解決の阻害が無い、の全部が成り立つ事とする。成り立てば、改めて聞かずに `develop` へマージする。
  - owner へ返す時: §4 の「Phase A へ戻す条件」に当たる。凍結した条件か保証を変えないと進めない。既知の失敗の受容に当たらない失敗を受け入れたい。飛行が `線の外`。返す時は、事実と自分の推奨を添える。
  - 記録と push: 担当は自分の欄を書いて commit するまで。PR の状態ブロックの更新と push は進行役だけが行う（全担当の起動指示に書く）。独立レビューと証拠の監査の担当は commit せず、最終の文を進行役が §8 へ写す。
  - 重い検査: `k2a-wide` 33 件の `PASS` は、`5875e792` の build の物で、今の implementation head まで検査の入力に差分が無い（§6.11）。レビューの修正が `SceneSystem/Kernel/` か `tools/SceneKernelOfflineTests/` に触れなければ、判定 C はその結果を使う（AC2）。触れたら、修正とその確かめが全部済んだ後に 1 回だけ、1 件ずつ流し直す（約 3 時間。並列に流さない。[テストの段](../../.agents/skills/osm-workflow/references/flow.md#テストの段)）。
  - 窓が開く run: 飛行は暖機 1 本と 4 本（線を超えたら、base と head を 4 本ずつ足す）。始める前に、時間帯と本数を owner に伝える。飛行の間は、他の重い run を流さない。
  - 外部実装レビュー: 1 回届き、直した（§7）。次の所見は待たずに進み、届いたら flow.md の扱いに従う。独立レビューの担当に、§7 と PR のコメントを見せない。
  - Phase D で忘れやすい物: §6.2 の 4（`KernelContractCases.cs` の古い出典の文）を、次に中核の検査へ触るスライスの仕事として program §9 に移す。`k2a-wide` の生の記録は AC2 の証拠なので、判定 C の evidence bundle に入れ、保存を確かめるまで B の作業 folder を消さない。task の id は `scene-kernel-k2c`。

## 1. 目的と対象外

- 目的: Scene の個体がいつ始まり、いつ閉じ、いつ終わるかの判断を、寿命の中核（`SceneKernel`）の 1 か所にする。利用者が複雑な順序（ロード中の撤去、親と子の同時の撤去、同じ名前の出し直し、hook の中からの操作、途中の失敗、閉鎖）で Scene を出し入れしても、要求と撤去が必ず 1 回だけ決着し、外した物が残らず、次に出した物へ影響しないようにする。その保証のために、今の実行の速さを落とさない。
- 利用者: OSM で Scene を出し入れするゲーム開発者（画面の切替を書く人と、Streaming のように出し入れを続ける仕組みを書く人）。Scene System を変更する担当（人と AI）。
- 対象外: 見限りの公開面、K3・K4、実体のロードの幅を 1 から上げる事、1 回の撤去で閉じる個体が 256 を超える規模の保証、解放の失敗からの回復、閉鎖の後に戻ったロードが台帳へ登録される欠陥（K2b の O12f。今の製品にも在る）、SS-5 の残り（実体の I/O の差し替え口の整理、`UICommon` への依存の port 化、遷移の層の組み立てを Director の外へ出す事）、公開 API の型・member の追加と削除、hook の中で自分か祖先の撤去を待って止まる形の検出（今と同じく、文書で禁じる）。
- 現況:
  - owner は 2026-12-28 に、Δ1・Δ4・Δ5・Δ6・Δ7 を全部採ると決め、K2c へ進むと決めた（program §9 の「次の作業」の 8）。契約の変更の中身は §2.2。
  - 中核は `SceneSystem/Kernel/` に在り、製品からは呼ばれない。.NET の検査（`tools/SceneKernelOfflineTests`）が、完了の順の総当たりで規則を見ている。
  - 今の `SceneDirector*.cs` は 5,337 行。寿命の手順は、`Instances`・`Loading`・`Unloading`・`FailedLoadCleanup`・`TreeClosure`・`Operations` に分かれている。
  - 中核で公開面を動かせる事、保証の `破れ` が 0 件である事、費用と frame 時間が線の内である事は、実験の配線（採らない code）で確かめた（program §9 の「次の作業」の 1〜7）。実験の code は branch `claude/scene-kernel-candidate-flight-probe` の `368c0731` に在る。**写して使わない。** §2.3 の直しが要る。
  - 実験の配線で既存の test の全体を流したのは、旧い入口を消す前の版が最後である。今の `develop` で名前が増えた 93 件のうち、候補で流れたのは 24 件の class に入る分だけで、`StartupSceneRequestsTests`（26 件）・`SceneRequestLifetimeTests`（10 件）・`SceneDirectorCloseTests`（4 件）などは候補で 1 度も流れていない。
  - ロード中に撤去されたセルは、新旧どちらの Player の飛行でも 0 件だった。この経路の確認を S-9-7 から引き取る（program §9「S-9-7 から K2c への確認項目」。AC4・AC5）。
- UC ごとの利用者の入力: 新しい入力は `なし`。`IScenes.Add`・`AddChild`・`Remove` と、その options は変えない。

## 2. 意思決定と受け入れ境界

### 2.1 答える問いと最低条件

- **このスライスが答える問い:** 中核を製品の唯一の寿命の判断にして旧い手順を消した時、利用者への保証（§2.2 の契約の変更を反映した物）が保たれ、実際のゲームの経路と速さが今の水準に留まるか。

**不変条件（起きてはいけない事）**

| # | 主張 | 崩しうる経路（確かめた境界と、未確認） |
|---|---|---|
| I1 | 受理した要求と撤去は、それぞれ 1 回だけ決着する。決着しないまま残る物、2 回決着する物、待ち手を受け取れない呼び手が無い | 効果を渡している最中の再入の Add・Remove。中核の歩の上限の例外が API から抜けると、受理済みなのに待ち手が返らない（`SceneKernel.cs:1060-1066`）。port が投げると、渡し終えた効果がもう一度渡る（`:1075-1101`）。別の thread からの token の取消 |
| I2 | 閉じた個体の撤去・遅れて戻った段・取消・遅れて読めた asset は、同じ名前の次の個体に作用しない | `_currentScenes`・`UICommon`・`ReleaseScene`・`AssetOwner.Scene` は名前で引く。中核は、枠が空くまで次の世代を始めないので、撤去の後始末は交差しない。交差するのは、待たない段（`OnStabled`・切り離した `ViewIn`）が後から戻る時で、`OnStabled` の中で待っていたロードは、個体の終わりの後に名前の所有で登録される（`AssetManagement.PendingAssets.cs:34-61`）。同じ asset の読み込み中の要求は 1 つのロードに合流し、最初の要求の token がそのロード全体を止めるので、旧い個体の取消が、合流した次の個体のロードを失敗させる（同 `:16-47`）。実験の配線の `_currentAdd`（例外の後に、別の個体へ前の Add の Priority・Context が付く） |
| I3 | 親の撤去が終わった時、部分木の個体、進行中のロード、Scene が所有する asset、公開中の service、View の登録が残らない。残るのは、解放に失敗して隔離された物（その失敗は撤去の結果に出る）と、待たない `OnStabled` がまだ待っているロードだけで、後者は読めた時点で返る | ロード中の子を途中で外す経路（Δ5）。実体が読めた後にロードの処理が投げる順（`SceneDirector.Loading.cs:1232-1268`。中核は成功した段だけに出口を持つので、unload が呼ばれない）。factory の失敗。I2 の遅れて読めた asset |
| I4 | 閉鎖を始めた後、新しい hook・ロード・unload の段を始めない。`SceneBase` は 1 回だけ破棄される。閉鎖では、残る `SceneBase` の破棄が、まだ渡していないどの決着よりも先に終わる（閉鎖の前に決まっていた決着を含む）。`SceneDirector.Dispose()` が戻る時、その破棄と、全部の要求・撤去の決着が終わっている（呼び手は直後に `ReleaseAll` を呼ぶ）。**例外は 1 つ:** 閉鎖を始めた時に、もう `Dispose(bool)` の途中に在る `SceneBase`（閉鎖がその中から呼ばれた物）。もう一度は呼ばず、外側の 1 回が、閉鎖の戻りの後に終わる。その個体の決着は、その破棄が終わる前に届く | 閉鎖の token の取消が同期に hook を戻し、まだ閉じていない中核が進む順。効果を渡している最中の `Dispose`（中核は再入の pump をせず、決着を外側へ残して戻る。`SceneKernel.cs:932-936`）。`Ready` の通知の中の `Dispose`（同じ個体の要求の決着が、もう列に在る。`:829-852`）。factory の中からの `Dispose` |
| I5 | 同じ閉鎖の根を持つ、根を除く個体の中では（失敗で別の根になった兄弟は含まない。今の中核の失敗の規則のまま）、全部の ViewOut と `OnPreUnLoaded` が、どの Unity の Scene の unload よりも先に終わる。根は、子が全部終わってから、自分の ViewOut と `OnPreUnLoaded` を始める（今の `05-scene.md` §5.14 の (ii)・(iv) と同じ）。祖先は、子が全部終わるまで、自分の `OnAfterUnLoaded` を始めず、`SceneBase` と、Scene 所有の asset を返さない | 中核は、閉鎖の根でない祖先の `OnAfterUnLoaded` と scope を、子の終わりを待たずに進める（`SceneKernel.cs:1406-1424`）。段が全部同期でも、番号の小さい祖先が先になる（A2 が .NET で観測）。今の Director は、深い方から始める |
| I6 | 失敗は、それを待つ要求の全員に元の例外で届き、1 つの失敗のログは 1 回である。片付けの hook の失敗は、撤去も他の個体も止めない | 実験の配線の例外の引き方は、後から控えた別の例外を返しうる。中核の遅れた失敗の効果は、どの段の物かを運ばない |
| I7 | 観測 Off では、寿命の観測のための値を作らず、記録もしない。既に在る行・span・stage・`osm.scenes` の項目の名前を消さず、意味を変えない | span を書く場所が、消える手順の中に在る（`SceneLoad`・`SceneUnload`）。`SceneLoadPeriod` の失敗の判定が `SceneGroup.Failure` を読む |

- 探索した境界: `SceneSystem/` の全部、`SceneDirector` と周辺の型を使う Framework・SampleGame・Editor の code の検索、実験の配線、既存の test。
- 未確認: `UICommon` の中で 2 つの演出の code が同時に走る事の影響（今と同じ）。外部の独自 backend。Windows 以外の Player。

**成立条件（起きなければならない事）**

- E1: 起動、画面の切替、季節・セル・companion・major Event の出し入れが、製品の配線で最後まで動く。
- E2: 製品の code に、旧い寿命の手順、変種の切替、実験の切替が残っていない。
- E3: 速さが今の水準に留まる（AC13・AC14 の線）。
- E4: `05-scene.md` と関係する文書・comment が、新しい契約を書いている。

### 2.2 変わる契約（owner が決めた物と、その帰結）

`05-scene.md` を次のように書き直す。

| 記号 | 今 | K2c の後 |
|---|---|---|
| Δ1 | 締切の後のロード中の個体への `Remove` は、Ready まで進めてから外す。要求は Ready で終わる | 今の段の戻りを待って、そこから外す。要求は `NotReady`（`Removed`）で終わる。`OnStabled` の戻りは待たない |
| Δ4 | 最後の要求を取り下げた後、撤去が始まる前に求め直すと、同じ個体が残る | 取り下げで閉じた個体には合流しない。次の世代になる |
| Δ5 | 親の撤去は、ロード中の子が Active になるのを待ってから外す | 子も今の段の戻りの後で外れ、残りの入口の hook は呼ばれない。要求は `ParentRemoved` で終わる |
| Δ6 | 親が Active になる前の `AddChild` の子は、親の `OnStabled` の戻りの後に始まる | 親が Active（Stable に着いて service を公開した時点）になれば始まる |
| Δ7 | 名前だけの `Add` の子は、祖先のロード中に PreLoad を始める | 祖先が Active になってから始まる |

- 例外が 1 つ残る: 必須の子（`NecessaryAlways`）への `Remove` は、必須の鎖の上の親が Ready になるか終わるまで遅らせる（今と同じ）。
- **付いてくる差（[K2b の記録](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b994cb042c3ba4b1cb3325ec6fec075a2084dc63/docs/handoff/SCENE_KERNEL_K2B_WIRING_SPIKE.md) §6.3 の N1〜N6・N8〜N12。採る）:** 撤去が 1 つの呼び出しの中で終わりうる（N1）。実体のロードの前に終わった個体に unload を呼ばない（N3）。`PreLoading`・`PreUnloading` の通知は、遷移の後に出る（N9）。終わりの理由の優先の差（N2・N5・N6。直接求められていない必須の子の失敗が `ParentRemoved` でなく `Failed` になる物を含む）、回収が全部の子の終わりを待つ（N8）、ほかは表のとおり。**N7・N13 は今の振る舞いを保つ**（owner、2026-12-23。中核の側で直してある）。
- **解放に失敗した個体の `WhenEnded`** は、子が全部終わった後に解ける（今は失敗した時点）。名前の隔離は今と同じく失敗した時点で、同じ名前の Add はその時から `Rejected(ReleaseFailed)` になる。
- **遷移の途中で行き先を外した時:** 遷移の結果は `Completed` でなく `Failed`（`AddTo`、例外は null）になり、履歴に積まれない。Ready の前に外せるようになった帰結である。今の製品に、この操作をする code は見つかっていない。`05-scene.md` §5.5 に書く。
- **祖先の後始末（I5）は新しく約束する。** 代価: 戻らない子が居ると、その祖先の `OnAfterUnLoaded` が来ず、Scene 所有の asset も返らない。`OnAfterUnLoaded` が frame をまたぐ hook を木の複数の段が持つ時は、その分が直列になり、撤去の終わりと同じ名前の出し直しが遅くなる（同期の hook では変わらない。製品で中身を持つのは `InGameUI` と `PlayerScene` の 2 つで、どちらも同期）。service の公開は、今と同じく撤去の開始で終わる。子は撤去の前に得た参照を使う。
- **遅れて読めた asset（I2）。** `SceneBase` の Scene 所有のロードの入口（`LoadSceneScopedAssetAsync`・`LoadAttachedAssetAsync`）は、`SceneBase` が破棄された後なら、始めずに `OperationCanceledException` を投げ、待っている間に破棄されていれば、受け取った handle を 1 つ返してから `OperationCanceledException` を投げる。`Assets` と `SceneAssetOwner` を直接使うロードは守れない。`05-scene.md` に書く。
- **合流したロードの取消（I2）。** `IAssetManagement.LoadAssetAsync` に渡した token は、その要求の待ちだけを止める。同じ asset を待つほかの要求は続く（今は、最初の要求の取消が全員を失敗させ、後から合流した要求の token は見られない）。取り消し済みの token を渡した要求は、読み込み済みの asset でも取消で終わる（今は、読み込み済みか cache に在れば成功する）。全員が取り消した後に読めた物は、1 回だけ返す（今は、取り消した Addressables のロードの handle が返らない）。実際の読み込みの失敗は、今と同じく全員に届く。`LoadContentAssetAsync` は合流しないので変わらない。`13-resource-system.md` と `IAssetManagement.cs` の comment に書く。
- **定義の木は、最初の要求の時に 1 回読む。** 以後に `SceneResourceMap` を作り直しても読み直さない（今は要求の度に読む）。
- **直る不具合: 取り残される祖先（program §9 の移送した入力 1）。** 要求 D が祖先 P を作り、P にも要求が在り、D を取り下げた後に、P の `OnPreLoaded` が、頼まれていない取消の例外を自分で投げる順。今は P が `PreLoading` のまま残り、P への要求が決着しない。K2c の後は、P への要求が、投げた例外そのもので `NotReady(Failed)` になり、P は終わり、次の `Add(P)` は Ready になる。hook が自分で投げた取消を失敗として扱う契約は今と同じで、この順だけが守れていなかった。起動は、この時も P の片付けの終わりまで待ってから正常に戻る（今は、片付ける者が居ないので待たずに戻る）

### 2.3 担当が決めた事

| # | 決定 | 理由 |
|---|---|---|
| D1 | 1 スライスで行い、2 段に分ける。段 1 は中核の口と規則（.NET だけで閉じる）、段 2 は配線と削除。段 1 の検査が全部通るまで段 2 の配線を始めない | 段 1 だけを先にマージしても、利用者に届く物が無く、中核の口の過不足は配線して初めて分かる。段ごとに commit を分ければ、レビューは分けて読める。段 2 を分ける案は、寿命の判断が 2 つ在る期間を作るので採らない（program の「K2c は分けて入れない」と同じ） |
| D2 | 変種の切替（`KernelContractVariant`）と、それだけが使う code・検査を、段 1 の最初の commit で消す。`scanBackward` と `rescanAll` は残す | Δ は全部採ると決まった。残す 2 つは、見る順に依らない事と、「変わった個体だけを見直す形」の正解を確かめる唯一の手段である。最初に消し、残る検査の状態数と hash が不変である事を確かめれば、後の変更と混ざらない |
| D3 | 中核の要求・撤去・個体に、持ち主の欄（`object? External`）を 1 つずつ置く。Add の入力に、作った要求の値（`Tag`）と「受理の時点で取り下げ済み」を足す。`Tag` は、その Add が作った個体の全部（祖先を含む）が持ち、対象の個体かどうかは別に分かる。`External` は、API が戻る時と最初の効果の早い方で、親から順に作る。要求の token は、受理を受けた所で、hook より先に登録する | 実験の配線の辞書 3 つ、呼び出しの間だけ生きる `_currentAdd`・`_currentRemoval`、控えを外す時点の推定が全部要らなくなる。I1・I2 を崩す経路が構造ごと消える。再入の Add の効果は、API の戻りより後に渡る |
| D4 | 中核の結果と効果に足す: 拒否の理由と相手の名前、遅れた失敗の段、閉じた効果に「失敗の元の個体と段」、`RemovalAccepted` に、その Remove の扱い（この呼び出しが閉じた・遅らせた・既に閉じていた・終わっていた・PreLoad の間に閉じた。判断の後に出す）、閉鎖・隔離で中核が片付けない scope の知らせ（`ScopeLeftBehind`）、名前から最新の個体を引く辞書 | どれも、中核が見た事実を配線がもう一度走査して推している所である（K2b の記録の §6.2 の 4・8・9・14・15・22）。`Find`・`IsLoaded` は毎 frame 呼ばれうるので、線形に探さない |
| D5 | scope の生成（factory と注入）を、中核の段 `ScopeCreate` にする。同期に終わり、失敗を返せる。始めた時から出口が要る段とし、失敗したら普通の出口の `ScopeRelease` が、Scene 所有の asset を返し、`SceneBase` が在れば 1 回だけ破棄する。`SceneBase` の破棄の持ち主は中核でなく `SceneNode` に置く: 段の実行は、factory が返した物を、閉鎖されていなければその場で node に置き、閉鎖されていれば破棄する。破棄する時は、node から取り外してから `Dispose` を呼ぶ。探索では既定で同期に成功させ、失敗と閉鎖は名指しのシナリオで見る | factory は利用者の code で、失敗も閉鎖も起きる。効果の受け手の中で呼ぶと、失敗を次の段の失敗に見せかける写しが残る。後始末の道を 1 本にする。段が戻っても中核の適用は後になるので、「段が走っているか」で破棄の要否を決めると、0 回か 2 回になる順が在る。探索の状態を増やさないので、CI の所要は増えない見込み（段 1 で測る。1 つの job が 25 分を超えたら §4 の条件で戻す） |
| D6 | 効果を渡す位置を、渡す前に進める。port は利用者の code の例外を段の結果に直し、中核へ投げない | port が投げても、同じ段を 2 回始めない |
| D7 | 1 回の pump が歩の上限（10,000）に達したら、例外にせず、そこまでの効果を渡して戻り、続きを次の frame で進める（`IKernelPort.ContinueLater` と `SceneKernel.Continue`）。続きは Host が UniTask の player loop で 1 本だけ予約し（予約の印は `Continue` を呼ぶ前に倒す）、中核が閉鎖されていれば何もしない。`UpdateSystemRuntime` には登録しない。続きの連なりごとに Error のログを 1 回出す。.NET の探索・契約の例・評価の検査では、`ContinueLater` の呼び出しを違反（L2）とする（上限を越える事を見る名指しの例を除く） | 例外は、受理した要求の待ち手を呼び手から奪う（I1）。`UpdateSystemRuntime` の新しい登録は、遷移の途中の Scene が在る間は活性化されない（`UpdateSystemHost.cs:92`）ので、撤去の続きを置くと互いに待って止まる。毎 frame の仕事でなく 1 回の続きなので、登録の契約にも当たらない。例外は「規則が回り続ける」誤りの唯一の検出だったので、代わりを置く |
| D8 | 中核の閉鎖を 2 つに分ける: 事実を書く（以後の完了と入力は何も進めない）→ Director が閉鎖の token を取り消す → `ScopeLeftBehind` で、node に残る `SceneBase` を破棄する（段が走っている個体にも出す。node が空なら何もしない）→ 決着を渡す。`ScopeLeftBehind` は列の末尾に積まず、まだ渡していない効果より先に全部渡す。事実を書いてから破棄が全部終わるまで、入れ子の API（token の取消で戻った hook や `Dispose(bool)` の中からの呼び出し）は列を渡さない。閉鎖の前に列に在った決着は捨てず、値を変えず（`Ready` は `Ready` のまま）、破棄の後に元の順で 1 回ずつ渡す。`SceneDirector.Dispose()` は、効果を渡している最中に呼ばれても、残りの効果をその場で渡し切ってから戻る | token の取消が hook を同期に戻しても、中核は進まない（I4）。隔離された個体の `ScopeLeftBehind` は、個体の終わりで 1 回出し、配線が持って閉鎖で破棄する（今と同じ時点）。D6 で位置を先に進めるので、入れ子に渡しても 2 回渡らない。列の順を越えるのは、閉鎖の破棄だけである。破棄の途中の `SceneBase` はもう node に無いので、`ScopeLeftBehind` の対象にならない（I4 の例外）。終わりを待つと、自分の呼び手を待つ事になって止まる。破棄が先・決着が後という今の順（`SceneDirector.cs:403-432`）を保つ |
| D9 | 祖先の `OnAfterUnLoaded` を始める前に、子が全部終わるのを待つ（`StepDown` の実体の深さの行に `AllChildrenEnded` を足す）。scope の返却はその後なので、一緒に守られる。`abandon-case:intermediate_scope_returns_first` は、逆の順を期待する例へ書き直す | I5。scope の行に置くと、祖先が自分で解放した物に子の `OnAfterUnLoaded` が触る。子は、閉じて実体を返した祖先を「返した」と数え、祖先の終わりを待たないので、循環しない（A2 が .NET で確かめた）。見限った個体の子が残る間、祖先の asset が返らなくなる事は、見限りの公開面を決める時の入力として program §9 へ残す |
| D10 | 拒否の理由が重なる時の順は、今の公開の順（親の解放の失敗 → 親の終わり → 祖先の順に、解放の失敗・離脱）を保つ | 公開の値を理由なく変えない |
| D11 | 段の結果に「実体は確保したが失敗した」（`FailedAfterAcquire`）を足す。中核は、実体の深さを 1 つ進めてから失敗で閉じ、普通の出口が `PhysicalUnload` を 1 回呼ぶ。それが失敗すれば、今の規則で隔離になる。段の中では unload しない。実体のロードの method は、読めた後の例外を、`BackendSceneLoaded` を持つ internal の例外で包んで投げ（署名は変えない）、段の実行が結果に直す。要求へは元の例外を渡す | 「確保した段だけに出口が在る」を保ち、実体を残さない（I3）。親の撤去と重なった時に段の中で返すと、兄弟の `OnPreUnLoaded` より先に unload が走り（I5）、閉鎖の後にも unload が始まる（I4）。閉鎖の後に戻った物は `ReleaseAll` が返す |
| D12 | 口を 2 つに分ける。**事実**（個体の `IsClosing`・`IsAvailable`、service の公開の終わり、`Find` と名前の `Remove` の相手、要求の `Instance` と `Status`）は、API が戻る時点で決まっているので、中核を読んで答える。`IsClosing` は、自分か祖先が閉じているか、遅らせた `Remove` を持てば真。`IsAvailable` は、`HasReachedReady` かつ `IsClosing` でない。`Added` を受けた時に閉じていれば、service を公開しない（今と同じ）。**観測**（`SceneState`、`IsSceneStable`・`IsSceneLoaded`・`GetLoadedScene`（今と同じく `SceneState` で決める。`IsClosing` では断らない）、`HasReachedReady`、service の公開の始まり、`Events`、`WhenReady`・`WhenEnded`・await の継続、`HasSceneInTransition`、`osm.scenes`）は、効果を順に当てた写しから答える。遷移の途中の数は写しの 1 か所で増減し、`ScopeCreate` を終え、終わっておらず、閉じているか Stable でない個体だけを数える（今と同じ範囲）。毎 frame の走査をやめる | 「呼び出しの中で `IsClosing` が立つ」「`Instance` と `Status` は同期に読める」は公開の約束である（`IScenes.cs:41-56`、`05-scene.md` §5.14）。効果を渡している最中の API は、事実だけを書いて戻るので、全部を写しから答えると、通知の中の `Remove` の直後に古い答えが出て、続く名前の `Remove` が空振りする。受理から数えると、Δ7 で待つ個体が Update の活性化を止める |
| D13 | `SceneInstance` は、終わりを写した時に中核の個体への参照を切り、終わり（`SceneEnd`）、失敗の元の例外（内部。D18 が読む）、部分木で解放に失敗した個体の一覧、親の `SceneInstance` だけを持つ。一覧は、隔離の効果を受けた写しが、その個体と親の鎖へ足す。終わった個体への `AddChild` と `Remove` は中核へ渡さず、Host がこの値から答える | 利用者が古い個体を 1 つ持つと、祖先の中核の個体が全部残るのを防ぐ（公開の `Parent` は残る） |
| D14 | hook の戻りは main thread へ揃えてから中核へ渡す。別の thread からの token の取消は、main へ送ってから取り下げる。`Add`・`Remove`・`Dispose` を main thread で呼ぶ前提は今と同じで、文書に書く | pump の途中へ別の thread が入ると、列が壊れる。今は同じ前提が、どこにも書かれていない |
| D15 | 見限りは公開しない。中核の `Abandon` と検査は残す。写しは、見限りで決着した撤去を成功にしない（内部の例外で失敗にする） | 公開面は K2c の後に決める。写しの側に「残っているのに成功」という道を残さない |
| D16 | `osm.scenes` の `parentReclaim`・`reserved` は残し、常に `false` を返す。`05-scene.md` §5.12 に「予約という状態は無くなった」と書く | 項目は足すだけで消さない、という今の約束（`ScenesDebugCommand.cs:19`）を守る。`false` は「予約が無い」という今の意味のまま正しい |
| D17 | `SceneLoad` の span は、要求が作った個体ごとに 1 本で、区間は受理から、Ready か個体の終わりまで（今と同じ）。Ready なら `Completed`、失敗なら `Failed`、ほかは `Canceled`。`SceneUnload` は、その個体を閉じた `Remove` に span を 1 本。必須の子で遅らせた `Remove` は、今の名前の点の行（`Deferred`）を書き、効いた時に span を 1 本。閉じている個体への `Remove` は `AlreadyUnloading`、遅らせた `Remove` が既に在る個体への `Remove` は `AlreadyDeferred` の点の行。scope を作る前の個体を閉じた `Remove` は、今と同じく行を書かない。PreLoad の間に閉じた `Remove` は今と同じ `CancelRequested` の行 | 読み手（`FrameCaptureTrigger`、DebugStudio の集計）の母数と合図を変えない。締切の後のロード中の `Remove` は、`Deferred` の行と span の 2 つから、span の 1 つになる（Δ1 の帰結） |
| D18 | `StartupSceneRequests` は、片付けの待ちを「自分の `WhenEnded`。その後に閉じている祖先を読み、その全部（理由を問わない）の `WhenEnded`」に、元の失敗の探し方を「閉じた個体が持つ失敗の元」に替える。Ready のまま残る祖先は待たない | 今は `Group`・`Lineage`・`WhenGenerationSettled` を読む。どれも消える。Δ7 の後は、子が失敗する時に祖先は Active で、需要が無くなって `Withdrawn` で閉じる。失敗した祖先だけを待つと、その unload と、起動の後始末（content directory を閉じる）が重なる。起動の約束（片付けが済むまで戻らない、元の例外で失敗する）は変えない |
| D19 | `MajorEventDriver` と `SessionCellCompanionLoadDriver` は、`Removed`・`ParentRemoved` で終わった要求を正常な終わりとして扱い、Error・Warning を出さない | Δ1・Δ5 を採る条件（owner、2026-12-23）。`ParentRemoved` の誤ったログは今も出ている |
| D20 | 今の Director と中核を比べる検査（`KernelComparisonTests` 636 件と、`today` から作った台本）を、「配線した Director と、中核だけの駆動が一致する」検査に替える。台本は手書きの 67 本と、既定の中核の探索から作る約 430 本 | 比べる相手が無くなる。写しの誤りを見る検査としては要る。この検査は中核を正解にするので、中核の規則の誤りは、契約の例・探索と、公開の結果を見る test が見る |
| D21 | 内部の数の読み口は 4 つにする: 終わっていない個体、決着していない要求、決着していない撤去、戻っていない段。どれも配線が実際に持つ数を返す。ほかの読み口（`HasPendingUnload`・`GroupMemberCount`・`UnloadClaimCount`・`InFlightOperationCount`・`TrackedRequestCount`・`LatestGenerationCount`）は消し、使っている test（19 file、58 か所）をこの 4 つか公開の結果へ付け替える | 中核に当たる事実の無い読み口は、常に 0 か偽を返し、言明が空に通る。個体の数だけでは、出入りを繰り返した時の要求・撤去の控えの漏れと、閉鎖の後に戻っていない段が見えない |
| D22 | 遅れて読めた asset（§2.2）は `SceneBase` の入口で返す。所有の世代を `AssetManagement` に持たせない。印は、virtual でない `SceneBase.Dispose()` の先頭で、`Dispose(bool)` を呼ぶ前に立てる。引数と宣言の検査は、今と同じく呼び出しの中で同期に投げる。返却が投げたら記録だけする。個体が閉じた後に `OnStabled` が `OperationCanceledException` で戻った物は、失敗として記録しない | Δ1 で、自分への `Remove` でも `OnStabled` の途中で終わるようになり、今は祖先の撤去だけで当たる漏れが広がる。破棄済みかを知っているのは `SceneBase` で、所有の世代を AssetManagement に持たせる変更は要らない。`_disposed` は Game の override が base を呼ばないと立たない。正しい使い方の撤去で Error を出さない |
| D23 | 合流したロードの取消を、`AssetManagement` の中で要求ごとに分ける。backend には呼び手の token を渡さない。要求ごとに「取得が確定した」か「取り消された」かを、先に来た方で 1 回だけ決める。取得の確定（`Commit`）の後の取消は効かず、handle が届く。`LoadAssetAsync` に取り消し済みの token を渡した要求は、読み込み済みか（registry）・cache に在るか・まだ無いかに依らず、取消で終える。判定は `AssetManagement.cs` の入口で、今の所有者と封鎖の検査の後、registry を見る前に行う。取消の例外は、その要求の token を持つ。待ち手の続きは、今と同じく main thread で走る。token への登録は、決まった時に外す。取得した要求が 1 つも無ければ、今の「使われなかった token を返す」道で 1 回返す | `SceneBase` の入口で token を渡さない案は、`Assets` を直接使う Scene と、Scene でない呼び手の取消が残るので採らない。根は合流の側に在る。確定と配達の間に、先の待ち手の続きが別の要求を取り消しうるので、確定の後は取消を勝たせない（勝たせると、台帳に入った handle を誰も受け取らない）。入口で見ないと、同じ取り消し済みの要求が、ほかの所有者の有無で成功にも取消にもなる。`LoadContentAssetAsync` は、今も入口の待ちで取消になる |

- 新しい公開 API、asmdef の参照、`SceneState` の値の追加は `なし`。
- 未決事項: `なし`。

### 2.4 受け入れ条件

test の置き場所は、断りが無ければ `unity/Assets/OneStarMaker/Tests/Scene/`。`新` は新しく書く test で、名前は B が付け、§6 に表で残す。判定 C は、その表の全部が XML に在って `Passed` である事を見る。

| # | 条件 | 守る物 | 確かめ方 |
|---|---|---|---|
| AC1 | 変種を消した commit で、消えた検査が、`--list` の差で名指しの 76 件（名前を §6 に書く）とちょうど一致し、残る 214 件の出力が、所要の欄を除いて消す前と同じである（状態数・遷移数・hash を含む）。`k1a-copy` の 36 件が CI の群に残っている。`k2a-wide` はここでは流さない | E2 | .NET。前後の出力の突き合わせ |
| AC2 | 判定の head で、引数なしの全部と `k2a-wide` の 33 件が `PASS`。`k2a-wide` は、流した commit から head までに `SceneSystem/Kernel/` と `tools/SceneKernelOfflineTests/` の差分が無い事を示せる時だけ、前の結果を使ってよい。足した契約の例: 頼まれていない取消を、祖先を作った要求が居なくなった後に hook が自分で投げる順（取り下げ・Remove・合流した別の子・対照として頼まれた取消、の 4 本）、取り消し済みの Add、拒否の理由の優先（D10 の 3 段の全部の組）、`ScopeCreate` の失敗（`ScopeRelease` が 1 回）と、その最中の閉鎖、`FailedAfterAcquire`（`PhysicalUnload` が 1 回。それも失敗すれば隔離、次の Add は拒否、上の撤去の結果に失敗が出る）、port が投げた時に同じ段が 2 回始まらない、上限を越えた撤去と Add が待ち手を返し `Continue` で終わる、`ContinueLater` が名指しの例の外で呼ばれたら違反、閉鎖の事実の後の `Complete` が段を始めない、まだ渡していない要求と撤去の決着が在る時の閉鎖で `ScopeLeftBehind` が全部先に出る、効果の中の `Dispose` が決着を渡し切って戻る、3 段の木で、どの `PreLoadExit` の開始の時にもその個体の子が全部終わっている、失敗の元が最初に失敗した段を指す | I1・I3〜I6 | .NET |
| AC3 | 台本の全部（手書き 67 本と、取り残される祖先の順の 4 本（合わせて 71 本）と生成した台本。生成の本数は段 2 の 8 で固定し、自己検査が数を言明する）で、配線した Director と中核だけの駆動が、記録の 9 種（`TraceKind` の全部）と、拒否の理由・相手の名前で一致する。種類を比べから外す設定を持たない。隔離は `WhenEnded` でなく、`osm.scenes` の `releaseFailed` から読む。最後まで進めない台本は、理由つきの名指しの一覧と過不足なく一致する。一覧に無い未検査と、台本が期待していない配線の Error のログは、1 件でも赤 | I1〜I5 | Unity。`KernelComparison/`。例外の中身・個体の間の順・Priority・Context・Progress は見ない（AC6・AC8 が見る）。相手の名前は、Host が要求に持つ internal の値から読む。期待するログは、台本が失敗させた段ごとに 1 行 |
| AC4 | **ロード中のセルの撤去（S-9-7 からの確認項目）。** `IScenes.AddChild` で出したセルを、信号で順を固定して Ready の前に `Remove` する。(a) 締切の前の PreLoad の途中、(b) 締切の後の実体のロードの途中、(c) `OnLoaded` の途中の 3 つ。止めた段を戻した後、Add は `NotReady`（`Removed`）で 1 回、Remove は成功で 1 回だけ決着し、途中で Ready・Stable の通知が出ない。`SceneRequest` の行と、実行した撤去の `ScenePhase/AfterUnloading` の行が、その個体の連番で 1 行ずつ在る。(b) の `SceneUnload` は `Completed` の span 1 本で、`Deferred` の行は出ない | I1・I3・I7 | `SceneStreamingBackendTests.RequestRemove_WritesVerboseUnloadSpan` の (b)・(c) を起点にした `新`。`StreamingIntegrationTests` の `FastTraversal_CancelDuringLoad_…`・`PendingUnload_…` を書き直す |
| AC5 | **親の閉鎖と次の世代（同上）。** セルと季節は、`OnPreLoaded` で Scene 所有の asset を 1 つずつ借りる。セルのロードを止め、貸し出しが 1 以上である事を言明してから親の季節を外す。ロードを完了させると、季節の撤去は、セルの実体の unload と asset の返却の後に終わる。終わった時、D21 の 4 つの数が出す前と同じで、`GetOwnedAssets(AssetOwner.Scene(id))` が両方 0 件である。外した後に同じ名前のセルを出し（`Ready` になる）、旧い世代の (i) 遅れて戻る `OnStabled`、(ii) その中で待っていた asset のロードの完了、(iii) 遅れて戻る `ViewIn`、(iv) token の取消を後から起こしても、新しい個体は Ready のまま、その View と asset が残り、旧い分の貸し出しが 0。(ii) は、次の個体と別の key を読む。**同じ key の合流:** 旧いセルの `OnStabled` が key K を token 1 で読み始め、読み終わる前に撤去し、同じ名前の次のセルが `OnPreLoaded` で K を別の token で要求する（backend のロードは 1 本のまま）。token 1 を取り消すと、旧い待ちだけが `OperationCanceledException` で終わり、K が読めると次のセルは `Ready` になり、K の持ち主は次のセルの 1 件だけである。次のセルを外すと、K は 1 回だけ返る。偽の backend は、受けた token の取消でロードを失敗させる物を使う（token を見ない偽物では、直さなくても通る）。`AssetManagement` だけの test でも、先の要求の取消・後の要求の取消・全員の取消（返却が 1 回）・確定の後の取消の 4 つを見る。取り消し済みの token では、registry に在る・cache に在る・まだ無いの 3 つのどれでも、元の token を持つ取消で終わり、貸し出しが増えず、cache の中身が減らず、backend の呼び出しが増えない。次の個体が居ない時と、`Dispose(bool)` が投げる個体の (ii) も 0 で、Error のログは出ない（投げた `Dispose` の分を除く）。旧い個体を持ったまま 3 回出し入れし、終わった `SceneInstance` が中核の個体を参照していない | I2・I3 | 貸し出しは、本物の `AssetManagement` と偽の backend で見る（`SceneDirectorSceneScopedAssetLoadTests` の形。`TestableSceneDirector` のままでよい）。季節の test の偽のセルは今は何も借りないので、借りる形を足す。`SampleGame/Tests/Streaming/DistanceSeasonIntegrationTests` と `新`。`RepeatedVisits_KeepOnlyLiveTargets` は 4 つの数が最初に戻る事を言明する |
| AC6 | 効果を渡している最中（`StateChanged`・`Added`・`Ready`・`Removed` の通知、`WhenReady`・`WhenEnded` の継続、取り下げで決着した要求の継続、取消の callback）からの同期の Add・AddChild・Remove で: (a) 要求と撤去が 1 回ずつ決着する。(b) API の直後に、`Remove` した個体と部分木の `IsClosing` が真、`Find` が今足した個体を返し、続く名前の `Remove` がそれを外す。Ready の個体への Add は `Ready`、新しい要求の `Instance` が読める。Stable の通知の中で `Remove` した個体の service は公開されず、`WaitService` は `SceneServiceUnavailableException`。(c) 1 つの通知の中で出した、値の違う 2 つの Add の Context・Progress が、それぞれの対象の個体にだけ、Priority が、その Add の作った祖先と対象にだけ付く。(d) `StateChanged`・`Added`・`Ready` の通知の中では、通知の `State`、個体の状態、`IsSceneStable`、`osm.scenes` の行の `state`、`HasSceneInTransition` が同じ状態を指す。`Removed` の通知の中では、`osm.scenes` に行が無く、`IsSceneStable` は偽で、その個体は `HasSceneInTransition` に数えられない。(e) 別の thread からの token の取消は、main thread で 1 回だけ取り下げになる | I1・I2 | `新` |
| AC7 | 1 つの親と 1,200 の子を 1 回で外すと、呼び出しは例外を出さず待ち手を返し、続きの frame で全部終わり、Error のログは 1 回。本物の `UpdateSystemHost` をつないだ状態で見る。256 個体までは、段が同期に終わる時、呼び出しの中で終わる | I1 | `新`。.NET の `cost:limit_*` の 5 件 |
| AC8 | 失敗の経路: factory（例外と null）、PreLoad、実体のロード（読む前・読めた後）、`OnInitialize`、`OnLoaded`、`ViewIn`、`OnStabled`、必須の子の失敗のそれぞれで、その個体を待つ要求の全員が元の例外を受け、読めた実体は unload されるか隔離され、`SceneBase` の破棄は 1 回、ログは 1 回、兄弟と、他の要求が残る祖先は残る。祖先を作った要求を取り下げた後に、その祖先の `OnPreLoaded` が自分で取消の例外を投げる順でも、祖先への要求の `Failure` が投げた例外そのもので、祖先が残らず、次の Add が `Ready` になる。片付けの hook の失敗は撤去を止めない。解放の失敗は隔離になり、部分木の撤去の結果に、失敗した個体の全部が出る。子を止めたまま親の解放を失敗させると、その場の Add が `Rejected(ReleaseFailed)`、親の `WhenEnded` は未決着で、子を離すと解ける | I3・I6 | 既存の `SceneFailureReclaimTests`・`SceneRemovalFailureTests`・`SceneRemovedLoadFailureTests`・`SceneDirectorFailedLoadCleanupTests` と `新`。読めた後の失敗は、実物の `PerformUnitySceneLoad` を通る `SceneDirectorContentLoaderTests` の組み立てに、`GetRootGameObjects` が投げる偽物を足し、loader を通る経路と通らない経路（`WithoutLoader_DirectEntryIsUsed_AndNoRecord` の組み立て）の両方で見る（`SceneUnloads` が 1、次の Add が `Ready`） |
| AC9 | 閉鎖: 閉鎖の token の取消で同期に戻る hook が在り、かつ閉じると次の段が始まる兄弟が在る時、閉鎖の後に始まる段が 0。通知・`WhenEnded` の継続・factory の中からの閉鎖も含めて、`Dispose()` から戻った時点で、`SceneBase` の破棄が（factory が後から返す物と、閉鎖を呼んだ `Dispose(bool)` の途中の物を除き）1 回ずつ終わり、要求と撤去が全部決着している。factory が返した物の破棄も 1 回。factory の中と `Dispose(bool)` の中で別の要求の token を取り消し、その待ち手が閉鎖する順と、`Dispose(bool)` の中から直接閉鎖する順でも、破棄は 1 回。後の順は、ほかの個体 B を残し、A の撤去の `Dispose(bool)` の中を最初の閉鎖にして、2 つの時点で見る: A の `Remove` の継続に入った時、B の破棄は済み、A の `Dispose(bool)` は呼ばれた回数が 1 で、まだ終わっていない。外側の `Dispose(bool)` が戻った時、A の破棄も終わり、回数は 1 のままである。実体のロードを止めて同じ個体を待つ `Add` を 2 本作り、再開した後の `Ready` の通知の中から閉鎖すると、それぞれの `Add` の継続に入った瞬間に、`SceneBase` の破棄が 1 回済んでいて、2 本とも `Ready` を 1 回受ける。閉鎖の token の取消で戻った hook が、破棄の前に `Add`・`Remove` を呼んでも、この順は変わらない。実体のロードを止めたまま閉鎖し、「読めた後の失敗」で戻しても、unload は始まらない | I4 | `SceneDirectorCloseTests`・`SceneInstanceContractTests` と `新` |
| AC10 | 3 段の木を根から外し、全部の hook が同期の時と、葉の `OnAfterUnLoaded` を止めた時の両方で、I5 の順（`OnAfterUnLoaded` が葉 → 中間 → 根）が守られる。中間の `OnPreUnLoaded` を止めている間、葉の Unity の Scene の unload は始まらず、最初の unload は、葉と中間の ViewOut・`OnPreUnLoaded` が全部終わった後である。根の `OnPreUnLoaded` は、葉と中間が終わった後に始まる。葉の `OnAfterUnLoaded` の中で、撤去の前に得た中間の祖先の service が PreLoad で作った物と、祖先の Scene 所有の asset が使える | I5 | `SceneTreeClosureTests` と `新` |
| AC11 | 起動: `StartupSceneRequestsTests` の全部が、起動の約束（片付けが済むまで戻らない、元の例外、閉鎖の型）を言明したまま通る。起動が作った祖先の下の Scene の PreLoad を失敗させ、祖先の片付けを止めると、起動は戻らない。祖先を作った要求が取り下げられた後に、その祖先が自分で取消を投げる組も、祖先の片付けが済むまで戻らず、その後に正常に戻る（§2.2 の「直る不具合」）。通知の回数や途中の状態だけを書き直した所は、§5.2 の表に理由が在る | E1 | `StartupSceneRequestsTests`・`InvalidCompanionConfigStartupTests` |
| AC12 | 観測: `SceneDirectorTelemetryTests`・`SceneRequestTelemetryTests`・`SceneLoadPeriodTests`・`SceneTelemetryOffTests`・`SceneTelemetryAssemblyBoundaryTests` が通る（期待を変えるのは §5.2 の行だけ）。D17 の stage、`SceneLoadPeriod` の失敗と撤去の区別、Off の時に値を作らない事（`Builders` と memory の採取の回数で見る）を言明する。項目の名前の一覧（`SceneLoadOutcome`・`SceneUnloadOutcome` の名前、`SceneRequest`・`SceneLoadPeriod` の stage の文字列、`osm.scenes` の JSON の項目）が base と同じか、増えただけである | I7 | 同左 |
| AC13 | 判断の費用: `recheck:looks` と `cost:roundtrip_*`・`cost:limit_*` の全部が、base の上限を上げずに `PASS`。加えて `--measure-cost` を base と head で交互に 3 回ずつ流し、5 つの形の値を §6 に並べる。時間は合否に使わない（同じ binary でも中央値が最大 3.7 倍揺れる） | E3 | .NET |
| AC14 | 実経路: Player で参照フライトを 4 本流し、寿命の契約の破れが 0 件、要求したセルの全部が Ready に届き、下の「飛行の読み方」が `線の内` | E1・E3 | 高コスト証拠 1 |
| AC15 | Editor の Play（installed の Built）で、起動 → Title →（Start）→ Home → InGame と進め、初期セルが使えるようになった後、`eval` で InGameSession の個体に Result を 1 回 `AddChild` する（Result を出す操作は製品に無い）。Result → Title の自動の切替が終わった時、`osm.scenes` に InGame とその子孫が無く、Title が Stable。もう 1 度 Start を押し、2 周目の InGame も使えるようになる。Play に入り終えてから Stop の前まで、Error・例外が 0 | E1・I2 | 高コスト証拠 2 |
| AC16 | `SceneDirector*.cs` に残る member が、§3.1 の「残す物」だけである（B が §6 に全部を書き、code と過不足なく一致する）。個体・要求・撤去の集合を持つ field が、Host への参照のほかに無い。`SceneSystem/`（`Kernel/` を除く）に §3.1 の「消す」の名前が、単語の一致で comment も含めて 0 件。`KernelContractVariant` と環境変数の切替が無い。`SceneLifecycleManager` へ遷移を書く呼び手が 1 か所である。誤ったログの 2 か所（D19）が、`Removed`・`ParentRemoved` で Error・Warning を出さない | E2 | 検索。`MajorEventDriverTests`・`SessionCellCompanionLoadDriverTests` |
| AC17 | 遷移の途中で行き先を外すと、結果が `Failed`（段 `AddTo`、例外 null）で、`CanGoBack` が変わらない。§3.3 の文書と comment が新しい契約を書き、`pwsh tools/docs-audit.ps1` が通る | E4・§2.2 | `SceneTransitionsTests` に `新`。文書は発見 C の読みと機械検査 |

**合格例と不合格例**

- AC4: 合格 = ロードの完了の後に外れ、Add が `NotReady(Removed)`。不合格 = Remove が先に決着し、実体の unload が後から来る。Add が `Withdrawn` になる。
- AC5: 合格 = 季節の撤去が、止めたロードの完了を待って終わる。不合格 = 季節の撤去は終わったが、貸し出しの数が 1 残る。旧い `ViewIn` の戻りが、新しい View の登録を消す。
- AC5（同じ key）: 不合格 = 旧い世代の取消で、次のセルが `OperationCanceledException` で失敗する。
- AC6: 不合格 = 通知の中で `Remove(x)` した直後に `x.IsClosing` が偽で、`Switch(from: x)` が受理される。
- AC10: 不合格 = 中間の祖先の `OnAfterUnLoaded` が、葉のそれより先に始まる（決着の数と残りは合うので、AC3・AC5 では見えない）。
- AC3: 不合格 = 未検査の台本が 1 本増え、`Mismatch` が 0 なので通る。

**飛行の読み方（AC14。run の前に固定）**

- 値は F1〜F5 の 5 つ。計算の規則（窓、区間、p99 の取り方、中央値）は、[PR #365 の HANDOFF](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/d8cb4fb1/docs/handoff/SCENE_KERNEL_CANDIDATE_FLIGHT.md) §2.3 を正とする。
- 線は、同じ PR の「今」の 4 本の中央値に、同じ PR が許した差を足した値: 1 frame の平均（F1）0.672 ms、窓ごとの最大の間隔の p99（F2）3.249 ms、一括の撤去の最大の間隔（F3）11.378 ms、飛行中の最大の間隔（F4）14.067 ms、16.667 ms 以上の frame（F5）は 4 本の合計で 2 回。
- head を、暖機 1 本の後に 4 本流す。F1〜F4 は 4 本の中央値、F5 は合計が、全部線以下なら `線の内`。
- 1 つでも線を超えたら `未判定` とし、base（`develop`）の Player を同じ機械で build して、base と head を 4 本ずつ、順を釣り合わせて流す（head は取り直す）。head の中央値（F5 は合計）が、base の値に許した差（0.05・0.5・8.3・9.712 ms・2 回）を足した値以下なら `線の内`、超えれば `線の外`。線を作った測定は寿命の span の行を止めていたので、食い違えばこの比べを採る。
- `線の外` は NO-GO。原因を調べて B へ戻す。
- 契約の破れ（要求が決着しない、外したセルが残る、Error・例外）は、速さと別に、1 件で NO-GO。
- **head の Player が起動の後に完走しない・落ちる・記録が揃わない時は、** Player の log・終了の code・画面から原因を書く。原因が head の外（他の process、DebugStudio の停止、窓の操作）に在ると示せた時だけ、無効にして取り直す。示せなければ NO-GO。無効にした run も記録に残す。
- 飛行の中でロード中に外れたセルが 0 件でも、不成立にしない。その経路は AC4・AC5 が答え、Player では未確認のまま残す（S-9-7 の決定）。

### 2.5 答えない問いと持ち主

- 見限りの公開面、K3・K4: program §9（K2c の後に owner が決める）。
- 閉鎖の後に戻ったロードの台帳への登録（O12f）: program §9 の K2b の結果の 2。
- 実体の I/O の差し替え口、`UICommon` の port、遷移の層の組み立ての移動: SS-5。
- 256 個体を超える規模の frame 時間、ロードの幅: program §9 の「owner に返す事」の 1。
- 参照フライトの観測の取り直し（S-9 の問い）: 済み。取り直さない。

### 2.6 分割の判断・判定・停止規則

- **分割:** しない（D1）。契機は「独立した変更理由の混在」（中核の規則と配線）。段 1 は .NET だけで合否が決まり、段 2 と別に判定できるので、commit と検査の区切りで分ける。
- **判定定義:** GO = AC1〜AC17 の全部が成り立つ。NO-GO = 1 つでも成り立たない。`証拠不足` = 表の test が XML に無い、run が成立していない（飛行は、head の外の原因を示せた時だけ）、飛行が `未判定` のまま。証拠不足は GO にしない。
- **凍結の後の例外承認（AC1 の証拠の出所。承認者 owner、2026-12-28T13:43Z）:** 共通 214 件のうち、判定 C が流していない 54 件ずつは、実装の担当の記録を証拠に使ってよい。変更の前の側は、CI の log（290 件、差 0）が別に裏付ける。AC1 の条件は変えない。進行役が「この 54 件を流し直さず、実装側の記録で代える例外を承認しますか」と問い、owner が「承認っす」と答えた。
- **停止規則:** 保証の破れが中核の規則の追加なしに直らない時、または AC14 が `線の外` で、原因が中核の評価の形に在る時は、マージを保留して owner に返す（program §9 の決定の表の「置き換え」の行、2026-12-28）。D3〜D11 に書いた中核の変更は、この「追加」に数えない。最低条件を満たし、致命的な反証が無ければ GO で終える。
- A3 後の例外承認: 1 件。承認者 owner、2026-12-28T09:53Z。§5.2 の N7 の行の「期待を変えない」を、`SceneFailureReclaimTests.RootLoadedFault_LoadingIncrementalChildPreUnloadFails_RemovedOnce` に限って外し、2 組に分ける（hook が始まった子は `OnPreUnLoaded` 1 回で元の期待のまま。始まっていない子は 0 回）。元の場面の 0 回は Δ5 の帰結である。独立レビューが阻害に挙げ、進行役が「N7 の test を 2 組に分ける事を、凍結の後の例外として承認しますか」と問い、owner が「承認する」と答えた。ほかの条件・保証・期限は変えていない
- 決定記録: `なし`

### 2.7 本文へ写した制約

- `SceneState` の 14 値を減らさず、並べ替えない。遷移は `SceneLifecycleManager` だけが行い、進める事を決めるのは中核だけ。
- asset は `IAssetManagement` 経由。Scene 所有の asset は `ReleaseScene(identity)` で返す。
- 公開面に `ZLogger*` を出さない。Unity 側の C# で `record` を使わない。新しい・編集する `.cs` の先頭に `#nullable enable`。
- 破棄されうる `UnityEngine.Object` は `== null` で見る。
- test で `Task.Delay`・`Thread.Sleep` を使わない。
- asmdef の参照を足さない。path は `tools/path-budget.json` の予算に従う。
- 7 引数の `SceneDirector` の constructor を変えない（SampleGame の test が reflection で組み立てる）。同じ test が名前で読む `SceneDirector` の private の欄 `_transitions`・`_uiCommon`・`_assetManagement`・`_sceneVariant`・`_useContentDirectory` も残す。

## 3. 責務マップ

置き場所は `unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/`。新しい型は全部 `internal`。寿命はどれも `SceneDirector`（App）と同じで、個体ごとの物は、終わりを写した時に手放す。

### 3.1 製品の code

| file | 責務（変わる理由） | 依存 | test の境界 | 行数（今 → 見込み） |
|---|---|---|---|---|
| `Kernel/*.cs`（既存） | 寿命の規則。いつ始め、いつ閉じ、いつ終わるか | なし（Unity を使わない） | .NET | 3,997 → 約 3,950（変種の約 350 行が消え、D3〜D11 が約 300 行） |
| `KernelHost/SceneKernelHost.cs`（新） | 中核の入口と出口。公開の要求を中核の入力に直し、受けた効果を下の 3 つへ配る。続きの frame（D7）、main thread への揃え（D14）、終わった個体への操作の答え（D13）、定義の木（最初の要求の時に 1 回。親を先に並べ、null と重複は今と同じく先の物を使う） | 中核、下の 3 つ、`SceneResourceMap` | AC3・AC6・AC7 | 0 → 約 400 |
| `KernelHost/SceneStageRunner.cs`（新） | 段の実行。factory・hook・実体の I/O・UI・asset の返却を呼び、結果に直して返す。寿命の判断を持たない | `ISceneFactory`、`SceneBase` とそこへ注入する物、`UICommon`、`IAssetManagement`、閉鎖の token、実体の load と unload の delegate 2 つ。`SceneDirector` の参照は持たない（method の access は変えない） | AC8 | 0 → 約 400 |
| `KernelHost/SceneNode.cs`（新） | 個体 1 つに付く外の世界の物（`SceneInstance`・`SceneResource`・`SceneBase`・Add の値・取消の source・段ごとの例外・`BackendSceneLoaded`・root の一覧・`ContentRecord`・span）。`External` に置く。値の入れ物で、判断を持たない | なし | 上の 2 つを通す | 0 → 約 120 |
| `KernelHost/SceneProjection.cs`（新） | 効果 → 公開の事実（`SceneInstance`・`SceneRequest`・`SceneRemoval`・`SceneEvent`・`SceneState`・途中の数）。順と理由の写し | 公開の型、`SceneLifecycleManager` | AC3・AC12 | 0 → 約 450 |
| `Diagnostics/SceneTelemetry.cs`（既存） | 観測の行と span。効果から受けた事実で書く | Telemetry | AC12 | 327 → 約 420 |
| `SceneDirector.cs`・`.Instances.cs`・`.Operations.cs`・`.DebugSnapshot.cs`（既存） | 公開の入口と、組み立て、照会 | Host | 既存の test | 2,169 → 約 800 |
| `SceneDirector.UnityScenes.cs`（`Loading`・`Unloading` から改名） | 実体のロードと unload の 2 つの method（test が差し替える）と、D11 の後始末 | `IAssetManagement`、content の loader | AC8 | 1,862 → 約 330 |
| `SceneDirector.TreeClosure.cs`・`.FailedLoadCleanup.cs`・`SceneDemandPolicy.cs`・`Kernel/KernelContractVariant.cs` | **消す** | — | — | 1,306＋125＋変種 → 0 |
| `SceneLifetime.cs`・`SceneRequest.cs`（既存） | 公開の個体・要求・撤去の値。`Group`・`Lineage`・撤去の所有・保留・予約の印を消す | — | 契約の test | 871 → 約 700 |
| `SceneBase.cs`（既存） | 状態を動かさずに hook だけを呼ぶ口にする。D22 の返却 | — | 既存、AC5 | 437 → 約 450 |
| `AssetManagement/AssetManagement.PendingAssets.cs`・`AssetManagement.cs`（既存） | D23。前者は合流したロードの、要求ごとの取消と取得。後者は `LoadAssetAsync` の入口の取消の判定（数行） | backend | AC5。`Tests/AssetManagement/AssetLoadLifetimeTests`・`AssetManagementCacheTests` に `新` | 前者 113 → 約 150 |
| `Bootstrap/StartupSceneRequests.cs`（既存） | D18 | 公開の個体 | AC11 | 185 → 約 150 |
| `SampleGame/…/MajorEventDriver.cs`・`SessionCellCompanionLoadDriver.cs`（既存） | D19 | — | AC16 | 数行 |

- **`KernelHost/` を分ける理由:** `Kernel/` は Unity に依存しない（.NET が link する）。配線は Unity と Game の hook に依存する。依存の向きが違うので folder を分ける。`KernelHost/` を `SceneDirector` の partial にしない: Director の private な状態に触れると、寿命の判断が戻ってくる。
- **500 行の警報:** `Kernel/SceneKernel.cs`（1,576 行）は割らない。1 つの規則の組で、分けると不変条件の持ち主が割れる（K1a の判断と同じ）。新しい file は 500 行を超えない見込み。超えたら、発見 C が分割か非分割を判断する。
- **残す物（AC16）:** `SceneDirector*.cs` に残る member は、公開の口、constructor、`Dispose`、照会（`ISceneQuery`・`ISceneVolumeQuery`・`GetContentLoadRecord`・`CaptureDebugSnapshot`・`HasSceneInTransition`・D21 の数）、実体の I/O の 2 つの method とその下請けだけ。`async` の method は実体の I/O だけ。
- **消す名前（AC16 の検索）:** `RunGeneration`・`RunGenerationCore`・`LoadSceneBase`・`LoadSceneBaseCore`・`LoadUnityScene`・`LoadUnitySceneCore`・`IncrementalLoadAsync`・`CompleteReady`・`EvaluateClosure`・`EvaluateDemand`・`CancelGroup`・`CloseSubtreeOf`・`TakeClaim`・`RemoveScene`・`RemoveSceneCore`・`RemoveForRemovalAsync`・`RunReadyRemoval`・`DrainAndRemoveAsync`・`CleanupCanceledScene`・`ReclaimFailedGroupAsync`・`TransitionSceneState`・`WhenGenerationSettled`・`WhenFailedAncestorsSettled`、型の `SceneGroup`・`SubtreeDrain`・`SceneDemandPolicy`・`UnloadClaim`・`LoadFlight`・`ScenePair`・`GenerationStop`。一覧に無い残骸は、上の「残す物」との突き合わせが拾う。

### 3.2 検査と道具

| file | 変更 |
|---|---|
| `tools/SceneKernelOfflineTests/` | 変種の検査を消し、AC2 の例を足し、`ContinueLater` を L2 の違反として見る（例外の文字列で見ている `KernelExplorer`・`KernelContractCases`・`KernelRecheckChecks` を替える）。台本の生成を既定の中核に替える（`gen-sync`・`gen-reach` は段 1 の 1 で消し、段 2 の 8 で新しい台本の検査として足し直す）。README（歩の上限の説明を含む）を直す |
| `tools/offline-test-matrix.json`・`.github/workflows/offline-checks.yml`・`tools/offline-test-scope.tests.ps1` | 群 `k1b`・`k1b-grid-abandon`・`k1b-siblings` を消し、`k1a-copy` を `k1a` へ移す。残す検査が CI から落ちない事を AC1 で見る |
| `Tests/Scene/KernelComparison/` | D20。`DirectorDriver` の隔離の読み口を `osm.scenes` に替え、拒否の理由を比べる。folder の名前は変えない（道具が path で引く）。`KernelComparisonSelfTests` の、変種を使う 2 件を消し、旧い順を期待する 4 件（`Detects`・`golden_notice`・`golden_stage`・`golden_pending`）を中核の順へ書き直す。同じ台本を 2 回流す検査は、手書きの 67 本だけに減らす |
| `tools/Harness/reference-flight.ps1` | Player に `-logFile` を渡し、run ごとの証拠に log を残す（今は次の起動で上書きされ、Error の有無を後から確かめられない） |
| `Tests/Scene/SubtreeDrainTests.cs`・`SceneDemandPolicyTests.cs` | 型と一緒に消す（10 件と 23 件）。見ていた規則は、中核の契約の例と探索が見る。B は、消す言明ごとに対応する検査の名前を §6 に書く |

### 3.3 文書と comment

- `05-scene.md` の §5.1〜§5.9・§5.12〜§5.14（特に §5.8 の `Remove` の表、§5.14 の「需要と取り下げ」「hook の中からの要求」「木を閉じる」「閉鎖」）。`OnStabled` で待つ操作の表は、`KernelHazards` の答えに合わせて書き直す。
- `21-scene-streaming.md`、`13-resource-system.md`（D23）、`28-telemetry-contract-v3.md`、`06-ui.md`、`04-app-startup.md`、`docs/GOALS_AND_STRENGTHS.md` と root の `README.md`（「子は親の Ready を前提にしてよい」→ 親が Active で service を公開している事）、`tools/DebugStudio/src/DebugStudio.Cli/README.md`、`10-coding-rules.md`（命名の例が消える member を指す）、`docs/updater/UPDATER_CURRENT_SPEC.md`（撤去の所有の説明）。
- comment: `IAssetManagement.cs`（D23）・`ISceneInstance.cs`・`IScenes.cs`・`SceneRequest.cs`・`ISceneStreamingBackend.cs`・`SceneDirectorStreamingBackend.cs`・`CellCompanionScene.cs:69-71`・`SeasonMajorEventScene.cs:31,98-99`。

## 4. 実装計画

**段 1: 中核（.NET だけ。製品の振る舞いは変わらない）**

1. 変種を消す（D2）。`KernelComparison/` の変種の使用も同じ commit で直して Unity の compile を保つ（今の Director との比較はここで外し、8 で配線した Director との比較として戻す）。AC1 の突き合わせ。
2. 欄と理由を足す（D3・D4・D10）。寿命の順は変えない。
3. 配達の位置、閉鎖の 2 段、`Continue`（D6〜D8）。
4. 祖先の後始末の待ち（D9）、`ScopeCreate`（D5）、`FailedAfterAcquire`（D11）。CI の群ごとの所要を手元で測る。
5. AC2 の全部。`k2a-wide` は 1 件ずつの process で流す（約 3〜3.5 時間、無人）。段 2 で `Kernel/` を直したら取り直す。

**段 2: 配線**

配線の前に、D23 を別の commit で入れる（`AssetManagement` だけで閉じ、寿命の配線に依らない）。

6. `KernelHost/` を書き、`SceneBase` の口（D22 を含む）を直し、`SceneDirector` の入口を向け、旧い手順を消す。消える型と member を読む所は、製品（D18 の起動、`SceneGroup` を読む観測、`Transitions/`）も test（D21 の読み口、`SubtreeDrainTests`・`SceneDemandPolicyTests` の削除）も、全部この commit で移す。移さないと Runtime か test の assembly が compile できず、次の 1 本を流せない。切替を作らない。最初に通す 1 本: 親と必須の子の Add → ロード中の Remove → 同じ名前の Add → 閉鎖。これが通るまで、既存の test の期待（言明する値と順）は直さない。読み口の付け替えで赤になった test は、8 まで赤のまま残す。
7. 観測の残り（D17 の行・span の規則）、SampleGame の 2 か所（D19）。
8. 台本の検査（D20）と、test の期待の書き直し（§5.2）。
9. 文書と comment（§3.3）。
10. 出口の T1（§5）。**ここで初めて、今の `develop` の既存の test の全体が中核の上で流れる。** 落ちた test は、§5.2 の表に在る原因か、配線の誤りか、新しい契約の差かに分ける。新しい契約の差は、下の条件で扱う。

**Phase A へ戻す条件**

- §2.2 に無い契約の差が、既存の test か製品の code の期待を変える（§2.2 で採ると書いた N1〜N6・N8〜N12 に当たる物は、§5.2 に行を足して進めてよい）。
- D3〜D11 に無い規則・待ち・段を中核へ足さないと、不変条件を満たせない。
- 公開 API・asmdef の参照・新しい所有者が要る。
- 段 1 の後、CI の 1 つの job が 25 分を超える。

**対象外を保つ方法:** `Transitions/` は、消えた member の参照だけを直す。`AssetManagement` は、D23 の 2 file と comment だけを変える。

## 5. テストとレビュー計画

- **単体テスト:** 中核の規則は .NET（AC1・AC2）。配線は、偽の factory と偽の I/O の上の EditMode（AC3〜AC12）。
- **起点 filter（B と差し戻し）:** `OneStarMaker.Tests.(AssetManagement|SceneSystem|Streaming|Bootstrap|SampleGame|Rendering.Vfx|UpdateSystem)`、`SampleGame.Tests.Streaming`、`SampleGame.Tests.Rendering.Vfx`（描画が要るので `-WithGraphics`）。XML に §5.2 の test の名前が全部在る事を先に見る。B の出口では、この全部を 1 回流す（共通の基盤を変えるので広く取る。全回帰ではない。`InputManagerTests`・Editor の Build の test は全回帰に任せる）。
- **判定必須テスト:** §2.4 の AC1〜AC13・AC16・AC17 の検査と test の限定 run（B が §6 に書いた完全名の表と filter）、AC14・AC15 の実機の証拠。
- **全回帰ゲート:** 適用する。`-WithGraphics`、証拠の監査と外部実装レビューの後に、最終の head で 1 回。適用除外は `なし`。
- **機械検査:** `contract-audit`、`pwsh tools/docs-audit.ps1`、`pwsh tools/offline-test-scope.tests.ps1`。

**誤った実装の patch（判定 C が言明から書く）**

| # | 入れる誤り | 条件 | 赤になる test |
|---|---|---|---|
| P1 | 段 1: 効果を渡し終えてから位置を進める | AC2 | port が投げる契約の例 |
| P2 | 段 1: 上限で例外を投げる | AC2 | 上限の契約の例 |
| P3 | 段 1: 祖先の待ちを、実体の深さから PreLoad の深さ（scope の返却の前）へ動かす | AC2 | 3 段の木の `PreLoadExit` の例 |
| P4 | 閉鎖で、token の取消を中核の閉鎖より先にする | AC9 | 閉鎖の test（同期に戻る hook と、閉じると次の段が始まる兄弟の両方が在る物） |
| P5 | Add の値を、中核の `Tag` でなく Director の field で渡す | AC6 | 1 つの通知の中で値の違う Add を 2 つ出す test |
| P6 | 切り離した `ViewIn` の戻りで、View の登録を個体でなく名前で外す | AC5 | (iii) の test |
| P7 | 実体のロードが読めた後に失敗した時、`FailedAfterAcquire` でなく `Failed` を返す | AC8 | `SceneDirectorContentLoaderTests` に足す読めた後の失敗の test |
| P8 | 元の例外でなく、最後に控えた例外を要求へ返す | AC8 | 失敗の後に片付けも失敗する test |
| P9 | ロード中の撤去で、Add を `Withdrawn` にする | AC4 | セルの撤去の test、台本の一致 |
| P10 | 親の撤去の完了を、ロード中の子の終わりを待たずに返す | AC5 | 季節の test |
| P11 | `SceneLoadPeriod` の失敗の判定を、閉じた後に渡す | AC12 | 失敗と撤去の区別の test |
| P12 | 観測の有効の確認より前に `Builders` を呼ぶ | AC12 | `SceneTelemetryOffTests` |
| P13 | 起動で、閉じている祖先の終わりを待たない | AC11 | AC11 の祖先の片付けを止める test、`Add_JoinedAncestorPreLoadFails_WaitsAncestorCleanup` |
| P14 | 台本の検査で、未検査の一覧との突き合わせを外す | AC3 | 一覧に無い未検査を 1 本足した自己検査 |
| P15 | 段 1: 祖先の後始末の待ちは残したまま、決まった 2 つの個体が互いを起こし続ける規則を足す（規則の周） | AC2 | 探索（`ContinueLater` の違反） |
| P16 | `SceneBase` のロードの入口から、破棄済みの確認を外す | AC5 | (ii) の test |
| P17 | `IsClosing` を、中核でなく効果を当てた写しから答える | AC6 | (b) の test |
| P18 | `Dispose()` が、効果の最中なら決着を外側へ残して戻る | AC9 | 通知の中からの閉鎖の test |
| P19 | 別の thread からの token の取消を、その thread のまま中核へ渡す | AC6 | (e) の test |
| P20 | `MajorEventDriver` のログの条件を元へ戻す | AC16 | `MajorEventDriverTests` |
| P21 | 合流したロードの backend へ、最初の要求の token を渡す | AC5 | 同じ key の合流の test |
| P22 | 取得の確定の後の取消を勝たせる | AC5 | `AssetManagement` の「確定の後の取消」の test |
| P23 | 段 1: `ScopeLeftBehind` を、まだ渡していない効果の後ろに積む | AC2・AC9 | 未配達の決着が在る閉鎖の契約の例、`Ready` の通知からの閉鎖の test |
| P24 | `LoadAssetAsync` の入口の取消の判定を外す | AC5 | 取り消し済みの token の test（registry・cache の 2 つ） |
| P25 | 取消の結果を、閉じていない個体でも頼まれた取消と読む（`SceneKernel.ApplyCompletion` の `&& m.IsClosed` を外す） | AC2 | 足した契約の例の `own_cancel_*` 3 本 |

**検証経路（操作・実行時）**

| 条件 | 担当 | 環境と操作 | 観測と合否 |
|---|---|---|---|
| AC14 | 判定 C の実行担当 | head の固定 checkout で遊べる Player を build し、`pwsh tools/Harness/reference-flight.ps1 -Commit <head> -RunId <id> -Group P -PlayerDirectory <dir> -CellCenters <path> -Only 'P-W,P-1,P-2,P-3,P-4'`。`cell-centers.json` は main checkout の `TestResults/s9-reference-flight-raw/p-raw-1/flights-p/p-1/evidence/P-1/1/cell-centers.json`（git 管理外。sha256 `f3236a3ef40d6ca5ff90fd5116e26696416d0ea72625e48fd7c39dadde578af0`）。無人、約 25 分。窓が開くので、時間帯を先に owner へ伝える | DebugStudio の記録と、run ごとの Player の log。§2.4 の「飛行の読み方」 |
| AC15 | 動作確認は B、判定は判定 C の実行担当 | [osm-unity-editor](../../.agents/skills/osm-unity-editor/SKILL.md) に従い、installed の Built の Play で、AC15 の順に 2 周目の InGame まで進む。base では、同じ窓の Error が 0 である事を B が先に 1 回確かめ、0 でなければ、その行を §6 に書いて差し引く | Console の Error・例外。Title に戻った時の `osm.scenes` |

- 未知の経路: `reference-flight.ps1` の `P` の組と、installed の Built の Play は、PR #363・#365 で動いている。`-Only` で本数を絞る起動は script の引数に在るが、この組み合わせでは流していない。`未確認。初回確認は判定 C の実行担当`（起動しなければ、組の全部を流す）。
- 高コスト証拠: 1 = AC14 の飛行、2 = AC15 の Play。期待する値は §2.4 に固定した。どちらも、レビューが収束した head で原則 1 回。
- 判定 C の照合 script: 飛行の計算は、§2.4 が指す規則から判定 C が書き直す（判定 C の offline 実行）。合成 fixture は `なし`（線は 5 つの値の大小だけで、答えの分岐は §2.4 に全部在る）。計算が正しい事は、PR #363 の 6 本（`cell-centers.json` と同じ folder）で、同じ規則の表（PR #365 の HANDOFF §2.3）の値を再現して確かめる。
- 人間の判断が要る条件: `なし`。

**担当**

- A0・A1・A3: Claude Opus 5.6。
- 独立レビュー・証拠の監査: Phase A〜C に関与していない新しい session。別系列が使えれば充てる。使えなければ「同じ系列なので共通の盲点がありうる」と §8 に書く。

### 5.1 A2 の独立レビューと A3 の採否

A2 は、base `a8091777` の clean な checkout と、A1 の固定 copy（sha256 `f355726f…31de1`）で、4 つの担当が互いの所見を見ずに読んだ。全員が同じ系列なので、共通の盲点がありうる。Unity は誰も流していない（.NET の検査だけ、copy の上で動かした）。

| 観点 | 指摘 | 結果 |
|---|---|---|
| アーキテクチャゲート（A-1〜A-17） | blocker 1、major 8、minor 8 | 全部採用。構造（Host・StageRunner・Projection と Node、1 スライス 2 段）は変えない |
| 不変条件を破る順序（V-1〜V-17） | blocker 2、major 9、minor 6 | 全部採用。V-9 の「決着の後に破棄」だけは、今の順（破棄 → 決着）を保つ形にした |
| 受け入れ条件と判定の証明可能性（J-1〜J-24） | blocker 4、major 12、minor 8 | 全部採用（J-19 の「注入」は消した） |
| 目的レビュー（§1 の目的・利用者の原文だけ。sha256 `9a3c8719…a026`） | 保証 27、作らない物 12、決まらない事 12 | 目的・利用者の文言は変えない。突き合わせで足した物: 出入りの繰り返しで控えが増えない事（AC5）、自分の撤去を hook で待つ形を対象外に明記（§1） |
| 代替構成（A0 だけから。目的レビューと同じ担当） | 推す案は、この計画と同じ 3 分割 | 採用: 事実は中核から読む（D12）、遅れて読めた asset（D22）、定義の木の作り方、最初に通す 1 本。不採用: 下 |

**本文を大きく変えた指摘**

| 指摘 | 何が起きるか | 直し |
|---|---|---|
| V-1・A-5 | 初稿の待ちの位置では、祖先の `OnAfterUnLoaded` が子より先に始まり、今より悪くなる | D9 の位置を実体の深さへ。I5・AC10・P3 |
| V-2（代替案も同じ） | 撤去が成功した後に、`OnStabled` の中のロードが残り、次の世代の所有に混ざる | D22、I2・I3、AC5、P16 |
| A-1・V-4・V-5 | 「返せなければ隔離」に当たる規則が中核に無く、B が止まる | D11 を、普通の出口に任せる形へ |
| A-2・V-7・V-8 | 通知の中の `Remove` の直後に `IsClosing` が偽で、続く名前の `Remove` が空振りする | D12 を事実と観測に分ける。AC6・P17 |
| A-3・V-9 | 通知の中の `Dispose` が決着の前に戻り、`ReleaseAll` と順が逆になる | D8、AC9、P18 |
| A-4・V-3 | 起動が、`Withdrawn` で閉じた祖先の片付けを待たない | D18、AC11、P13 |
| V-6 | 続きの frame を `UpdateSystemRuntime` に置くと、互いに待って止まる | D7、AC7 |
| A-7 | 旧い手順が残っていても検索が緑になる | 残す物で書く（§3.1、AC16） |
| J-2・J-6・J-7 | patch や貸し出しの数が、誤りが在っても変わらない | P6・P7、AC5・AC8 の組み立て |
| J-3・J-4・J-10 | 正しい実装が通れない（製品に無い画面の順、揺れる時間の線、4 本の線を 1 本に当てる） | AC13〜AC15 |
| J-1・J-14 | 台本の比べが、正しい配線で必ず赤になる所と、見ていない列が在る | AC3 |

**不採用**

| 案 | 理由 |
|---|---|
| 段 1 と段 2 を別の PR にする（代替案） | 段 1 だけでは利用者に届く物が無く、中核の口の過不足は配線して初めて分かる。先に口を固める狙いは、段 1 の検査が全部通るまで段 2 を始めない事で満たす |
| 上限の例外を残し、待ち手だけ先に結ぶ（代替案） | 止まった撤去を続ける道が無く、部分木が残る（I3） |
| 時間の線を `fan` だけに緩めて残す（J-4 の別案） | 計算量は見た回数が、実際の速さは飛行が見る |

**差分の見直し（r2、sha256 `ad6e106a…eb7b`）。** 不変条件の担当と受け入れ条件の担当が、直した所だけを読み直した。前の指摘の直しは大半が足り、残りは次の 19 件（blocker 1、major 6、minor 12）で、全部採用した。その後の文は、レビューの担当には見せていない。D9 の待ちを実体の深さに置いた中核の写しで、.NET の探索 57 件は全部 `PASS`（`abandon-late`・`abandon-never`・`k1a-copy`・`k2a-wide` は流していない。D9 のほかの規則は写しの探索に入れていない）。

| 指摘 | 直し |
|---|---|
| R-1（blocker）: `RequestRemove_WritesVerboseUnloadSpan` の期待が、D17・AC4 と矛盾する | §5.2 で行を移し、行の名前を D17 に書いた |
| W-1（major）: 閉鎖の時に「段が走っているか」で破棄を決めると、0 回か 2 回になる順が在る | D5・D8 の破棄の持ち主を node にした。AC9 |
| W-2（major）: 破棄済みの印が、Game の `Dispose(bool)` の書き方で立たない | D22 の印の時点。AC5 |
| R-2〜R-5（major）: reflection で読む 3 本、貸し出しの組み立て、読めた後の失敗の 2 経路、`Removed` の通知の中の口 | §5.2、AC5・AC8・AC6 (d) |
| W-3〜W-7・R-6〜R-12（minor） | D7・D11・D12・D17・D18・D22、I5、AC3・AC5・AC6、P15、§3.2、§5.2 |

**A2 の後に変わった前提:** `develop` に PR #366（S-9-7）が入った。文書だけの変更で、base を `30d5984b` へ進め、確認項目の起点の test と 2 つの時点（締切の前・後）を AC4 に写した。

**外部計画レビュー（Draft PR、head `2e551fdd`）。** code の静的な照合だけで、Unity・.NET は流していない。3 件とも base の code で確かめ、全部採用した。目的・利用者の文言は変えていない。

| 指摘 | 確かめた事 | 直し |
|---|---|---|
| X-1（P1）: I5 の前半に閉鎖の根を含めると、今の順でも成り立たない | 根の `CanRetire` は子が全部終わるのを待つ（`KernelGuards.cs:235-243`）。`05-scene.md` §5.14 の (ii)・(iv) も同じ順 | I5 を「根を除く」に直し、根の順を書いた。AC10 に最初の unload と `OnPreUnLoaded` の前後を足した。中核は変えない |
| X-2（P1）: 同じ key に合流したロードで、旧い世代の取消が次の世代を失敗させる | 合流した全員へ最初の要求の失敗が配られ、Addressables の backend は token で待ちを切る。Content Directory の道は合流しないので当たらない | D23、I2、§2.2、AC5、P21・P22。A2 で置いた「`AssetManagement` は変えない」を外した |
| X-3（P2）: 手順 6 で消す member を、7・8 まで残る code が読むので、最初の 1 本を compile できない | `StartupSceneRequests.cs:57,142,156-158` と、`HasPendingUnload` ほかを読む test | §4 の 6〜8。参照の移行を削除と同じ commit にし、待たせるのは期待の書き直しだけにした |

A2 の観点の再レビューは求めない。X-1 は今の中核と文書の順に文を合わせただけ、X-3 は commit の区切りだけの変更で、X-2 は `AssetManagement` に閉じ、規則の分かれ目（先・後・全員・確定の後の取消）を AC5 と P21・P22 が 1 つずつ見る。

**外部計画レビューの 2 巡目（head `dd7fa68c`）。** X-1〜X-3 の反映は確認済み。静的な照合だけで、新しい 2 件を base の code で確かめ、全部採用した。目的・利用者の文言は変えていない。

| 指摘 | 確かめた事 | 直し |
|---|---|---|
| X-4（P1）: `Ready` の通知から閉鎖すると、列に在る要求の決着が、`SceneBase` の破棄を追い越す | `MakeReady` は `InstanceReady` と要求の決着を続けて積み、閉鎖の後の選別は決着を捨てない（`SceneKernel.cs:829-852`、`:1075-1107`）。今の Director は、全部の破棄の後に知らせる（`SceneDirector.cs:403-432`） | D8・I4: 破棄を未配達の効果より先に渡す。同じ追い越しが、閉鎖の途中の入れ子の API からも起きるので、破棄が終わるまで列を渡さないと決めた。AC2・AC9・P23 |
| X-5（P2）: 取り消し済みの要求が、registry・cache に在る時だけ成功する | `AssetManagement.cs:116-137` は、両方に無い時だけ合流の側へ行く | D23: 判定を入口に置き、`AssetManagement.cs` も変更の対象にした。§2.2・§3.1・§4・AC5・P24 |

**3 巡目（head `c57f2fca`）。** X-1〜X-5 の反映は確認済み。新しい指摘は 1 件で、採用した。

| 指摘 | 確かめた事 | 直し |
|---|---|---|
| X-6（P2）: 撤去の `Dispose(bool)` の中から最初の閉鎖をすると、その `SceneBase` の破棄は、閉鎖が戻る時にまだ終わっていない | D5 は node から外してから `Dispose` を呼ぶので、`ScopeLeftBehind` の対象にならず、呼び出しの外側でしか終わらない。I4 の文は満たせない | I4 に例外を 1 つだけ書き、D8 に理由、AC9 に 2 つの時点を足した。ほかの個体の「破棄 → 決着」は変えない。決めた動きは変わらないので、再レビューは求めない |

2 巡目の後も、A2 の観点の再レビューは求めなかった。X-4 は今の Director の順へ戻す直しで、.NET の契約の例と P23 が順を直接見る。X-5 は入口の判定 1 つで、3 つの場合を AC5 が全部見る。

### 5.2 期待を書き直す既存の test

base に同じ名前で在り、実験の配線で落ちた物は 68 本。原因ごとに並べる。そのうち期待を変えるのは、telemetry・N7・N13 の 9 本を除いた物である。

- **書き直しの規則。** 途中の値・順だけを新しい契約の値に替え、後ろに在る保証の言明（残らない、次の世代が始まれる、ログは 1 回）は残す。値は必ず assert する（実験の branch の書き換えは、値を記録するだけで assert していない）。言明を消す時は、代わりに見る test の名前を §6 に書く。
- 原因が `telemetry` の物は、期待を変えない。製品が span を書いて通す。N7・N13 の物も変えない: 落ちたのは中核を直す前で、今は通るはずである。赤なら、配線か中核の誤りとして扱う。
- 消す読み口（D21）を使う test（19 file、58 か所）は、この表と別に付け替える。どれを何へ替えたかを §6 に書く。`HasPendingUnload` の言明は `IsClosing` か撤去の結果へ、`InFlightOperationCount` は「戻っていない段」へ、`TrackedRequestCount` は「決着していない要求」へ、`UnloadClaimCount` は「決着していない撤去」へ、`LatestGenerationCount` は「終わっていない個体」へ、`GroupMemberCount` は公開の結果（作り直した子の失敗で親が残る）へ替える。
- `SceneDirectorDebugSnapshotTests` の 3 本（`Capture_ParentAndChild_CopiesManagedSetStatesAndPendingUnloads`・`Capture_AfterSwitchFailsPastPointOfNoReturn_HistoryUnchanged`・`Capture_Repeated_DoesNotChangeStateOrEmitEvents`）は、消える `_currentScenes` を reflection で読む。期待は変えず、読み口を、test が購読した `Events` から作った集合と、`ContainsScene`・`GetSceneState` に替える（写しと写しを比べない）。
- 片付けを止めるのに、読めなかった Scene の unload を使っている test（`StartupSceneRequestsTests.cs:214-233,324-342,360-367`）は、unload が呼ばれなくなる（N3）ので、止める所を `OnAfterUnLoaded` へ移す。
- `StartupSceneRequestsTests`・`SceneRequestLifetimeTests`・`SceneRequestTelemetryTests`・`SceneDirectorCloseTests`・`SceneLoadPeriodTests`・`SceneDirectorTelemetryTests` は、候補での結果が無いか、一部しか無い。B の出口の T1 で落ちた物を、この表に足す。原因を §2.2 の記号で書けない期待の変更は、退行として止める。
- B は、書き直した test ごとに「変えた言明・原因・残した保証」の 1 行を §6 に書く。発見 C は、保証の言明が弱まっていないかを読む。

| 原因 | test |
|---|---|
| Δ1（21） | `DistanceSeasonIntegrationTests`: `DeferredRemove_SwitchesWithoutReentry`、`RepeatedVisits_KeepOnlyLiveTargets`<br>`MajorEventDriverTests`: `CompletionDuringLoading_EndsAndUnloadsOnce`、`TerminalDuringLoading_ReturnsToIdleOnlyAfterAddEnds`<br>`SceneDemandTests`: `NecessaryGroup_WithdrawDuringParentUnityLoad_ReadyThenWithdrawn`、`PendingUnload_ConsumedAtReady_AutoCreatedAncestor`、`PendingUnload_ConsumedAtReady_IncrementalChild`、`RemoveLoading_AfterPoNR_WaitsEnded`、`SoleWithdraw_AfterPoNR_ReadyThenRemoved`<br>`SceneDirectorCancellationTests`: `UnloadScene_AfterPNR_RegistersPendingUnload`<br>`SceneDirectorFailedLoadCleanupTests`: `Recover_ChildPreUnloadHookFails_RemovesWholeGroup`、`Recover_PreUnloadHookFails_RemovesAndLogsHookOnce`、`UnloadScene_DuringFailedAdd_DoesNotLeavePending`<br>`SceneDirectorSceneScopedAssetLoadTests`: `DirectUnloadDuringOnLoadedAssetLoad_RunsOnceAfterStable_AndLeavesNoOwner`<br>`SceneDirectorTelemetryTests`: `DeferredUnloadAndRepeat_AreSeparateRequests`<br>`SceneFailureReclaimTests`: `DeferredRemoveReleaseFailure_FirstRemoveFails`<br>`SceneInstanceContractTests`: `ReadyNotification_Reentry`<br>`SceneTransitionsTests`: `Switch_FromOwnOnStabled_ThenHookThrows_ResultIsTerminal`<br>`SceneTreeClosureTests`: `ReservedChildReadyEvent_RejectsGrandchildUnderUnmarkedParent`<br>`ScenesDebugCommandHandlerTests`: `Handler_PendingUnloadAfterPointOfNoReturn_IsMarkedOnlyOnThatRow`<br>`StreamingIntegrationTests`: `PendingUnload_CellStabilizes_ThenAutoUnloads` |
| Δ1 と読み口（2） | `SceneRemovedLoadFailureTests`: `Remove_DuringLoad_NoFault_ReachesReadyThenRemoved`、`Remove_DuringLoad_ThenOwnOnStabledThrows_Converges` |
| Δ1・telemetry（1） | `SceneTelemetryOffTests`: `OffSkipsObservationAcrossOutcomes` |
| Δ1・N1・telemetry（1） | `SceneStreamingBackendTests`: `RequestRemove_WritesVerboseUnloadSpan`（(c)(e) と (d)(g) は、`Deferred` を含む 3 行から `AlreadyUnloading`・`Completed` の 2 行へ替える。水準と (a)・(b)・(f) は変えない） |
| Δ1・Δ5 と読み口（2） | `SceneLoadPeriodTests`: `ClassifiesEveryClosingRoute`（`:206` の Δ1 と `:267` の Δ5 の期待を `RemovedStable` から `RemovedStopped` へ替える。ほかの 7 経路は変えない。1 本で 9 経路を順に流し、候補では 2 つ目で止まったので、経路ごとの test に分ける）、`AncestorFailureIsFailedForEveryDescendant`（`Group` を読む前提の言明を公開の結果に替える。`Failed` の期待は変えない） |
| Δ1・Δ4（2） | `SceneDemandTests`: `ReservedAncestor_NameOnlyChildAdd_LiftsReservation`、`WithdrawAfterPoNR_NewAddBeforeReady_KeepsInstance` |
| Δ1・Δ5（1） | `SceneTreeClosureTests`: `ParentRemove_ChildFailsAfterDeadline_ReclaimEndsChild` |
| Δ5（5） | `DistanceSeasonIntegrationTests`: `ParentExit_WaitsForLoadingCell`<br>`SceneDirectorSceneScopedAssetLoadTests`: `ParentUnloadDuringChildOnLoadedAssetLoad_RunsOnceAfterStable_AndLeavesNoOwner`<br>`SceneTreeClosureTests`: `LateActiveChild_StabledAwaitsParentRemoval_Converges`、`StuckDrain_SnapshotShowsSubtreeAndReservations`<br>`SeasonMajorEventPlayTests`: `SessionUnloadDuringEventLoad_EventEndsAfterPending_AndRequestsAreRejected` |
| Δ7（4） | `SceneDemandTests`: `SharedAncestorLoadStartedByOther_NotCanceled`、`SharedAncestor_WithdrawOneCell_KeepsAncestorAndOther`<br>`SceneDirectorConcurrentAddSceneTests`: `Concurrent_AddTwoCells_UnloadOneDuringParentLoad_Converges`<br>`SceneFailureReclaimTests`: `AutoCreatedAncestorJoiner_ChildPreLoadFault_AncestorReachesReady` |
| N1（3） | `SceneDemandTests`: `NecessaryChildRequestSucceeds_ParentCompletes`<br>`SceneInstanceContractTests`: `StabledRemovesOwnAncestor_NotReady`<br>`SceneTransitionsTests`: `TransitionChain_ResultShape_ExitsAfterReady` |
| N11（1） | `SceneTreeClosureTests`: `ParentRemove_WaitsChild_LineageOnlyAdmission` |
| N12（1） | `SceneUpdateActivationGateTests`: `Removal_ViewOutInProgress_KeepsGateClosed` |
| N13（3。期待を変えない） | `SceneDirectorFailedLoadCleanupTests`: `Recover_FailedAfterUnload_LoggedAndRemoved_AllowsReAdd`、`Recover_FailedPreUnload_LoggedAndRemoved_AllowsReAdd`、`Recover_FailedUnityUnload_QuarantinesName` |
| N2（1） | `SceneDemandTests`: `MutualDemand_BothWithdrawnBeforePoNR_BothCleaned` |
| N3（4） | `SceneDirectorContentLoaderTests`: `DeclaredSnapshotScene_CanceledInPreLoad_IsCleanedUpThroughTheRegistryOnly`<br>`SceneDirectorDebugSnapshotTests`: `Capture_DuringCancelCleanup_ShowsLoadCanceled`<br>`SceneUpdateActivationGateTests`: `ReleaseFailed_OnCancelCleanup_DoesNotBlockOtherScenesActivation`<br>`VfxSystemSceneDirectorTests`: `CancelDuringPreLoad_DestroysAtLoadCanceled` |
| N4（1） | `SceneRemovalFailureTests`: `CleanupFaults_CancelCleanup_ContinueLoggedOnce` |
| N5（2） | `SceneFailureReclaimTests`: `NestedLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes`、`NestedLoadedFault_FaultsOnTwoLevels_ReclaimCompletes` |
| N6（1） | `SceneFailureReclaimTests`: `RootLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes` |
| N7（1。期待を変えない） | `SceneFailureReclaimTests`: `RootLoadedFault_LoadingIncrementalChildPreUnloadFails_RemovedOnce` |
| N8（4） | `DistanceBranchClosureTests`: `CloseAtPreLoaded_ReclaimsDespiteIgnoredCancel`、`CloseAtPreLoaded_StabledCancel_ReclaimsChild`、`CloseDuringPreLoadingEvent_ReclaimsOnlySelectedChild`<br>`SceneFailureReclaimTests`: `UserRemoveOfIncrementalChild_ParentFailsMidway_KeepsNormalHookHandling` |
| telemetry（5。期待を変えない） | `SceneDirectorTelemetryTests`: `LifecycleTelemetry_ReportsPhasesAndOutcomes`、`StableMarkerBindsExactInstanceBeforeReady`<br>`SceneEventIdentityTests`: `Events_CarryInstance_SequenceMonotonic`<br>`SceneStreamingBackendTests`: `RequestAdd_AfterParentClosing_IsRejectedAndObserved`<br>`StreamingIntegrationTests`: `Backend_RequestAdd_PropagatesPriorityAndVerboseTelemetry` |
| 読み口（2） | `SceneFailureReclaimTests`: `RecreatedNecessaryChildFault_KeepsReadyParent`<br>`SceneInstanceContractTests`: `Dispose_ClosesSupersededUnregisteredGeneration` |
| §2.2 の「直る不具合」（1） | `StartupSceneRequestsTests`: `Add_JoinedAncestorOfWithdrawnRequestFails_WaitsOnlyForRunningCleanup`（親が自分で取消を投げる組の期待を、`returns` から `held returns []` へ替える。名前は `…_WaitsAncestorCleanup` へ替える） |

**B の T1 で落ちた物（足した行）。** 下の test は候補での結果が無かったか、表に無かった。期待を変えた物は、どれも §2.2 の記号で書ける。

| 原因 | test |
|---|---|
| Δ1（10） | `SceneRequestLifetimeTests`: `Remove_RepeatedWhileLoading_RemovesOnceAfterReady`、`ReentrantRemoval_KeepsSuccessorPendingUnload`、`AddAfterDeferredUnload_GetsNextGeneration`<br>`SceneRequestTelemetryTests`: `EveryOutcomeWritesOneRow`<br>`SceneDirectorTelemetryTests`: `DeferredUnloadAndRepeat_AreSeparateRequests`<br>`SceneDirectorDebugSnapshotTests`: `Capture_DeferredRemove_ShowsPendingUntilRemovalStarts`<br>`ScenesDebugCommandTests`: `Handler_PendingUnloadAfterPointOfNoReturn_IsMarkedOnlyOnThatRow`<br>`SceneDirectorFailedLoadCleanupTests`: `Remove_DuringInitializing_RemovesAfterReady_AndAllowsReAdd`、`UnloadScene_DuringFailedAdd_DoesNotLeavePending`<br>`StartupSceneRequestsTests`: `Add_ReleaseFails_ReturnsOriginalReleaseException` |
| Δ1・N3（1） | `SceneTreeClosureTests`: `ParentRemove_ConsumesChildDeferredRemoveOnce` |
| Δ1・Δ7（1） | `SceneRequestLifetimeTests`: `UnloadDuringAncestorLoad_CancelsInWindow` |
| Δ5（1） | `StartupSceneRequestsTests`: `Remove_AlreadyLeaving_WaitsUntilRemoved`（(c) だけ） |
| Δ6・Δ7（2） | `SceneRequestLifetimeTests`: `NameOnlyAdd_ChildStartsAfterAncestorStabled`<br>`StartupSceneRequestsTests`: `Add_AncestorOfOtherRequestFails_ReturnsAncestorException` |
| Δ7・N3（1） | `StartupSceneRequestsTests`: `Add_ScenePreLoadFails_WaitsForTheAncestorItCreated` |
| N8（2） | `SceneRemovalFailureTests`: `SubtreeReleaseResult_CrossPhaseFailure_SettledBeforeReturn`<br>`StartupSceneRequestsTests`: `Remove_Quarantined_ReturnsReleaseFailureWhenSettled`（(e) の未確定の場面だけ） |
| N9（1） | `SceneDirectorCloseTests`: `DisposeDuringHooks_BlocksFurtherTransitions` |
| N12（1） | `StartupSceneRequestsTests`: `Remove_OwnedByAncestorRemoval_WaitsForTheWholeSubtreeResult`（途中の状態の 1 か所だけ） |
| ログの回数（1） | `StartupSceneRequestsTests`: `Add_JoinedAncestorPreLoadFails_WaitsAncestorCleanup`（親が自分で取消を投げる組。合流した側へ作り直した例外が渡らなくなり、同じ失敗のログが 2 行から 1 行になる。I6 の「1 つの失敗のログは 1 回」） |

**N7 の 1 本は、表の「期待を変えない」どおりにならなかった。** `RootLoadedFault_LoadingIncrementalChildPreUnloadFails_RemovedOnce` の場面では、子 I は実体のロードの途中で、`OnInitialize` を始めていない。N7 の規則（`OnInitialize` が済んだ個体には `OnPreUnLoaded` が来る）はこの I に当たらず、Δ5 で hook が来ないので、注入した失敗が起きない。表の「今は通るはず」がこの場面では誤りだった（`SCENE_KERNEL_UNVERIFIED_TESTS.md` も同じ理由を書いている）。直しは 2 組に分けた: `hooksStarted=true`（I を `OnLoaded` の途中で止める。期待は元のまま: `OnPreUnLoaded` 1 回、unload 1 回、`ParentRemoved`）と、`hooksStarted=false`（元の場面。`OnPreUnLoaded` 0 回、ほかの言明は元のまま）。

## 6. Phase B 実装結果

### 6.1 実装

段 1（中核。.NET）と段 2（配線と削除）を行った。commit は段ごとに分けた。`develop` は B の終わりに文書だけ進んだ（PR #370。`tools/Artifacts/README.md` と Artifact Storage の計画の 2 file）。この branch の file と重ならないので取り込んでおらず、base は `30d5984b` のままである。

- 寿命の判断は `SceneKernel` だけが行う。`KernelHost/` の 4 file が、公開の要求を中核の入力へ、中核の効果を公開の事実へ写す。
- `SceneDirector.Loading.cs`・`.Unloading.cs`・`.TreeClosure.cs`・`.FailedLoadCleanup.cs`・`SceneDemandPolicy.cs` を消した。`SceneDirector*.cs` は 5,337 行から 735 行になった。
- 切替は作っていない。

### 6.2 HANDOFF との差

1. **N7 の 1 本**の期待を、上の §5.2 の説明のとおり 2 組に分けた。**計画の「期待を変えない」からのずれなので、発見 C と owner に見てほしい。**
2. **個体が閉じた後に戻った失敗は、Error でなく Warning（`Late failure: …`）で 1 回ログする。** 計画はログの有無だけを決めていて、水準を書いていなかった。その失敗はどの結果も変えない。N13 の 3 本（期待しない Error を許さない）がこの水準を要する。取消の例外（`OperationCanceledException`）で戻った物は、正しい終わり方なのでログしない。
3. **D18 に 1 つ足した。** `StartupSceneRequests.Remove` も、閉じている祖先の終わりを待つ。待たないと、祖先の撤去と重なった時、同じ部分木のほかの Scene の片付けの途中で起動が戻る（`Remove_OwnedByAncestorRemoval_…` の保証）。待ちは Add と同じ `WaitCleanup` で、新しい規則は無い。Add の途中で外された個体の解放の失敗は、撤去の結果から読む。
4. `KernelContractCases.cs` の 1 か所に、消した file（`SceneDirector.Loading.cs`）を出典として書いた文が残る。規則の由来の説明で、検査の動きには関わらない。直すと `k2a-wide` を取り直す事になるので残した。
5. 生成した台本は 330 本（計画の見込みは約 430）。最後の歩まで出せない台本は手書きの `remove_deferred_closes_staged_child` の 1 本で、`ScriptAgreement` に理由つきで載せた。
6. 台本の検査で、hook が自分で投げた取消のログは、例外の文でなく行の数で照らす（async の hook を通ると取消の例外の文が失われる）。

### 6.3 AC1: 消えた検査と、残った検査

変種を消した commit（`77a4b2a8`）で、base の 290 件から次の 76 件だけが消え、残る 214 件の出力は所要を除いて同じだった（差 0）。

<details><summary>消えた 76 件</summary>

`abandon-today-case:stabled_exit_starts_early`、`abandon-today-hazard:afterunload_awaits_self_removal`、`abandon-today-hazard:incremental_stabled_awaits_parent_removal`、`abandon-today-hazard:loaded_awaits_parent_removal`、`abandon-today-hazard:loaded_awaits_self_removal`、`abandon-today-hazard:nested_required_awaits_direct_parent_removal`、`abandon-today-hazard:nested_required_awaits_root_removal`、`abandon-today-hazard:ondemand_under_required_awaits_parent_removal`、`abandon-today-hazard:preloaded_awaits_self_removal`、`abandon-today-hazard:preunload_awaits_parent_removal`、`abandon-today-hazard:preunload_awaits_sibling_removal`、`abandon-today-hazard:required_stabled_awaits_own_removal`、`abandon-today-hazard:required_stabled_awaits_root_removal`、`abandon-today-hazard:stabled_awaits_parent_removal`、`abandon-today-hazard:stabled_awaits_self_removal`、`abandon-today-hazard:stabled_awaits_sibling_removal`、`explore-today:addchild`、`explore-today:chain`、`explore-today:chain_fault`、`explore-today:chain_plain`、`explore-today:fork`、`explore-today:grid_fan_dem_dem_a3`、`explore-today:grid_fan_dem_dem_r2`、`explore-today:grid_fan_dem_inc_a3`、`explore-today:grid_fan_dem_inc_r2`、`explore-today:grid_fan_dem_req_a3`、`explore-today:grid_fan_dem_req_r2`、`explore-today:grid_fan_inc_dem_a3`、`explore-today:grid_fan_inc_dem_r2`、`explore-today:grid_fan_inc_inc_a3`、`explore-today:grid_fan_inc_inc_r2`、`explore-today:grid_fan_inc_req_a3`、`explore-today:grid_fan_inc_req_r2`、`explore-today:grid_fan_req_dem_a3`、`explore-today:grid_fan_req_dem_r2`、`explore-today:grid_fan_req_inc_a3`、`explore-today:grid_fan_req_inc_r2`、`explore-today:grid_fan_req_req_a3`、`explore-today:grid_fan_req_req_r2`、`explore-today:grid_line_dem_dem_a3`、`explore-today:grid_line_dem_dem_r2`、`explore-today:grid_line_dem_inc_a3`、`explore-today:grid_line_dem_inc_r2`、`explore-today:grid_line_dem_req_a3`、`explore-today:grid_line_dem_req_r2`、`explore-today:grid_line_inc_dem_a3`、`explore-today:grid_line_inc_dem_r2`、`explore-today:grid_line_inc_inc_a3`、`explore-today:grid_line_inc_inc_r2`、`explore-today:grid_line_inc_req_a3`、`explore-today:grid_line_inc_req_r2`、`explore-today:grid_line_req_dem_a3`、`explore-today:grid_line_req_dem_r2`、`explore-today:grid_line_req_inc_a3`、`explore-today:grid_line_req_inc_r2`、`explore-today:grid_line_req_req_a3`、`explore-today:grid_line_req_req_r2`、`explore-today:incremental`、`explore-today:mixed_inc_req`、`explore-today:mixed_req_inc`、`explore-today:ondemand_exit`、`explore-today:ondemand_exit_plain`、`explore-today:ondemand_fault`、`explore-today:ondemand_race`、`explore-today:poison`、`explore-today:rejoin`、`explore-today:required`、`explore-today:required_exit`、`explore-today:required_plain`、`explore-today:siblings`、`explore-today:single`、`explore-today:single_plain`、`explore-today:two_roots`、`gen-reach`、`gen-sync`、`row-delta1c`

</details>

- 次の commit（`9906fd94`）で変種だけが使っていた残骸を消し、`cost:roundtrip_root_with_required` の調べた数が 969 から 967 に減った。ほかの差は無い。この数は、規則を足した後の head では 983 になる（§6.10）。
- 規則を足した commit で状態数が変わった物: `explore:ondemand_exit` は 152,668 状態・423,841 遷移から 132,166・402,595（D9 の待ち）、`explore:chain_fault` は 60,886・206,139 から 45,958・147,185（子の終わりの待ち）。
- 書き直した契約の例: `abandon-case:intermediate_scope_returns_first` → `intermediate_waits_for_child_end`（逆の順を期待していた。D9）、`case:dispose_in_state_notice_starts_nothing`（閉鎖の 2 段。D8）。

### 6.4 段 1 で足した検査（AC2）

| 条件 | 検査 |
|---|---|
| 頼まれていない取消（4 本） | `case:own_cancel_after_creator_withdrawn`・`own_cancel_after_creator_removed`・`own_cancel_reaches_joined_child`・`requested_cancel_is_not_a_failure` |
| 取り消し済みの Add、`Tag` | `case:add_already_withdrawn`・`tag_marks_what_the_add_created` |
| 拒否の理由の優先 | `case:reject_parent_release_failed_first`・`reject_parent_ended_before_ancestors`・`reject_nearest_ancestor_first`・`reject_deferred_ancestor`・`reject_own_name_before_ancestors`・`reject_outside_the_tree` |
| `ScopeCreate` | `case:scope_create_fails`・`scope_create_fails_and_release_fails`・`dispose_during_scope_create`・`dispose_inside_scope_create` |
| `FailedAfterAcquire` | `case:physical_failed_after_acquire`・`…_closed`・`…_unload_fails` |
| port の例外、上限 | `case:port_exception_does_not_restart`・`over_limit_continues` |
| 閉鎖 | `case:closed_facts_stop_everything`・`dispose_with_undelivered_removal`・`dispose_in_ready_notice_keeps_ready` |
| 子の終わりの待ち | `case:cleanup_waits_for_children`・`abandon-case:intermediate_waits_for_child_end` |
| 失敗の元 | `case:failure_origin_is_the_first_failure`・`failure_origin_without_stage` |
| 台本 | `gen-sync`・`gen-reach`・`gen-unfinished` |

結果（どれも PASS。`Kernel/` と `tools/SceneKernelOfflineTests/` は、下の行の後に変えていない）:

- `case`・`abandon-case`・`k1a-copy`・`gen-*` の 114 件（引数なしの全部 244 件の一部。`artifacts/k2c/s7.txt`）。CI の群: `k1a` 142、`k1a-incremental` 1、`k1a-chain` 3、`k1a-grid` 36、`k2a` 33、`k2a-late` 14、`k2a-never` 7、`k2a-never-grid` 4。CI の群は、契約の例 4 本（`own_cancel_*`・`requested_cancel_*`）を足す前の commit で流した。その 4 本は上の 114 件の run で流した。
- `k2a-wide` 33 件: 全部 `PASS`（1 件 1 process。`5875e792` の build で流した。約 3 時間、最長は `abandon-never:grid_line_inc_inc_r2` の 11,293 秒）。
- 自分で入れた誤り（8 種）は、どれも検査が赤になった。P25 の patch では `own_cancel_*` の 3 本が赤になり、対照の 1 本は緑のまま。

### 6.5 足した test（完全名は `OneStarMaker.Tests.SceneSystem.<class>.<method>`。断りの在る物を除く）

| AC | test |
|---|---|
| AC3 | `KernelComparisonTests.Script`（台本ごとに 1 件、全部で 401 件）、`KernelComparisonSelfTests` の `ScriptsAreAllAccountedFor`・`UnfinishedScriptIsNotAnAgreement`・`FinishedScriptMustNotStayListed` |
| AC4 | `SceneLoadingRemovalTests.CellRemovedBeforeReady_SettlesOnceAfterTheStartedStage`、`SceneRemovalObservationTests` の `RemovedWhilePreLoading_WritesOnlyTheRequestedRow`・`RemovedWhileLoading_WritesOneSpan` |
| AC5 | `SceneGenerationAssetTests` の全部、`OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests.ParentExit_WaitsForLoadingCell`（借りる形を足した）、`AssetLoadLifetimeTests` の `CancelingOneRequest_LeavesTheSharedLoadToTheOther`・`CancelingEveryRequest_ReturnsTheLoadedTokenOnce`・`CancelingInsideTheBackendCall_PrecedesItsSynchronousCompletion`・`CancelingAfterTheAcquisition_StillDeliversTheHandle`・`LoadFailure_ReachesEveryRequestThatIsStillWaiting`・`CancelingFromAnotherThread_ResumesOnTheMainThread`・`CanceledToken_IsRefusedWhetherOrNotTheAssetIsLoaded`、`AssetManagementCacheTests.Cache_CanceledToken_LeavesTheCachedAssetInPlace` |
| AC6 | `SceneEffectReentryTests` の `SynchronousReentry_AnswersAtOnceAndSettlesOnce`・`RemoveInStableNotice_ServiceIsNeverPublished`・`TwoAddsInOneNotice_KeepTheirOwnValues`・`InsideANotice_EveryReaderShowsTheSameState`・`CancelFromAnotherThread_WithdrawsOnceOnTheMainThread` |
| AC7 | `SceneEffectReentryTests` の `RemovingAVeryWideTree_ContinuesInLaterFrames`・`Removing256Instances_EndsInsideTheCall` |
| AC8 | `SceneFailureStageTests` の全部、`SceneDirectorContentLoaderTests.FailureAfterTheSceneWasRead_UnloadsItOnce_AndTheNextAddIsReady`、`SceneFailureReclaimTests.AncestorOwnCancellation_AfterItsCreatorWithdrew_FailsTheRemainingRequest` |
| AC9 | `SceneDirectorCloseOrderTests` の全部 |
| AC10 | `SceneLoadingRemovalTests` の `ThreeLevelRemoval_RunsFromTheLeaf`・`HeldMiddlePreUnload_BlocksEveryPhysicalUnload` |
| AC11 | `StartupSceneRequestsTests` の `Add_ScenePreLoadFails_WaitsForTheAncestorItCreated`・`Add_JoinedAncestorOfWithdrawnRequestFails_WaitsAncestorCleanup` |
| AC12 | `SceneRemovalObservationTests` の `RequiredChildRemovedBeforeParentReady_WritesDeferredThenOneSpan`・`OutcomeNames_KeepWhatReadersMatch`、`SceneLoadPeriodTests` の `Classifies_*` 8 本（9 経路を 1 本で流していた `ClassifiesEveryClosingRoute` を分けた） |
| AC16 | `OneStarMaker.Tests.Streaming.MajorEventDriverTests` の `RemovedWhileLoading_IsANormalEnd`・`FailedLoad_LogsErrorOnce`、`SessionCellCompanionLoadDriverTests.Reconcile_CompanionEndsWhileLoading_WarnsOnlyForAFailure` |
| AC17 | `SceneTransitionsTests.Switch_TargetRemovedOnTheWay_FailsAtAddToWithoutException` |
| 最初の 1 本 | `SceneLoadingRemovalTests.RemoveWhileLoading_ThenAddAgain_ThenClose` |

filter は §5 の起点 filter（`-WithGraphics`）。

### 6.6 付け替えた読み口（D21）

| 消えた物 | 替えた物 |
|---|---|
| `InFlightOperationCount == 0` | `OpenStageCount == 0 && OpenRequestCount == 0`（ほかの使い方は `OpenStageCount`） |
| `UnloadClaimCount` | `OpenRemovalCount` |
| `TrackedRequestCount` | `OpenRequestCount` |
| `LatestGenerationCount` | `LiveGenerationCount` |
| `HasPendingUnload(x)` | `Find(x) is { IsClosing: true }` |
| `request.IsSettled` | `request.Status` |
| `GroupMemberCount` | `LiveGenerationCount` と `parent.IsAvailable` |
| 個体の `Drain`・`Drains` | `IsEnded` と、中核の個体への参照が切れている事 |
| `LoadFlowFinished` の中身 | `WhenReady`・`WhenEnded` |
| `_currentScenes` の reflection（`SceneDirectorDebugSnapshotTests`） | 購読した `Events` から作った集合と、`ContainsScene`・`GetSceneState` |
| `SceneTelemetryAssemblyBoundaryTests` の表の method 名 | `SceneLifetimeTelemetry..ctor/1`・`WriteRemoveOutcome/3`、`SceneProjection.ScopeOpened/1`、`SceneStageRunner` の `RunBody` |

### 6.7 書き直した test

「残した保証」に書いた言明は、値を assert したまま残っている。改名した物は「旧 → 新」。

| test | 変えた言明 | 原因 | 残した保証 |
|---|---|---|---|
| `SceneDemandTests`: `SoleWithdraw_AfterPoNR_ReadyThenRemoved` → `SoleWithdraw_WhileLoading_EndsWithoutReady` | Ready に達してから外れる → 達しない。`OnStabled` 1 回 → 0 回 | Δ1 | 終わりは `Withdrawn`、読んだ実体の unload 1 回（足した） |
| 同 `PendingUnload_ConsumedAtReady_IncrementalChild`・`…_AutoCreatedAncestor` → `RemoveWhileLoading_IncrementalChild_…`・`RemoveWhileLoading_AutoCreatedAncestor_EndsAfterTheRunningStage`、`RemoveLoading_AfterPoNR_WaitsEnded` → `RemoveWhileLoading_WaitsForTheEnd` | `ReachedReady` 真 → 偽。要求は `NotReady(Removed)` | Δ1 | 撤去は個体の終わりまで決着しない、残りが無い |
| 同 `NecessaryGroup_WithdrawDuringParentUnityLoad_ReadyThenWithdrawn` → `…_EndsWithoutReady` | 同上。子の理由は `Withdrawn` → `ParentRemoved` | Δ1・N2 | 親は `Withdrawn`、両方が 1 回で終わり、残らない |
| 同 `WithdrawAfterPoNR_NewAddBeforeReady_KeepsInstance` → `WithdrawWhileLoading_NewAdd_GetsNextGeneration` | 同じ個体 → 次の世代。unload 0 → 1（旧い個体の分） | Δ4 | 求め直した要求は Ready になり、残り続ける |
| 同 `ReservedAncestor_NameOnlyChildAdd_LiftsReservation` → `WithdrawnAncestor_NameOnlyChildAdd_IsRejectedUntilItEnds` | 旧い P の下で Ready → 離れる途中は `Rejected(ParentLeaving)`、終わった後の Add は次の P の下で Ready | Δ1・Δ4 | 子が Ready になった後、P も子も外れない |
| 同 `SharedAncestor_WithdrawOneCell_…`・`SharedAncestorLoadStartedByOther_NotCanceled` | 子は祖先のロード中に PreLoad を始める → 始めない | Δ7 | 他の要求が残る祖先は取り消されない |
| 同 `MutualDemand_BothWithdrawnBeforePoNR_BothCleaned` | 子の理由 `Withdrawn` → `ParentRemoved` | N2 | 両方が掃除され、残りが無い |
| 同 `NecessaryChildRequestSucceeds_ParentCompletes` | 失敗のログを期待に足した | N1 | 要求の結果、親の完了 |
| `SceneRequestLifetimeTests`: `Remove_RepeatedWhileLoading_…AfterReady` → `…AfterTheRunningStage`、`AddAfterDeferredUnload_…` → `AddAfterRemoveWhileLoading_…` | Add は Ready → `NotReady(Removed)` | Δ1 | 終わりは 1 回、次の世代が Ready |
| 同 `ReentrantRemoval_KeepsSuccessorPendingUnload` → `ReentrantRemoval_EndsTheSuccessor` | 後の個体は Ready の後に外れる → 始まらずに外れる | Δ1 | 後の個体は別の個体で、残らない |
| 同 `NameOnlyAdd_ChildStartsAfterAncestorStabled` → `NameOnlyAdd_ChildStartsWhenAncestorIsActive` | 祖先の `OnStabled` の戻りを待つ → 待たない。祖先のロード中は始まらない | Δ6・Δ7 | 子と祖先が Ready になる |
| 同 `UnloadDuringAncestorLoad_CancelsInWindow` → `UnloadDuringAncestorLoad_EndsTheWaitingTarget` | 対象は掃除の通知を出す → 始まっていないので出さない。祖先は Ready に達しない | Δ1・Δ7 | 対象は `Removed`、求める者の居ない祖先は `Withdrawn` で外れる |
| `SceneTreeClosureTests`: `ParentRemove_ChildFailsAfterDeadline_ReclaimEndsChild` → `ParentRemove_ClosedChildFailsLater_EndsWithoutChangingResults` | 子は `Failed` → `ParentRemoved`。ログは警告 | Δ1・Δ5 | 親の撤去は子の終わりを待つ、残りが無い |
| 同 `ParentRemove_WaitsChild_LineageOnlyAdmission` → `…_AcceptedBeforeParentIsActive` | 受理の時に親が無い → 在る | N11 | 親の撤去は子の終わりを待つ |
| 同 `ReservedChildReadyEvent_RejectsGrandchildUnderUnmarkedParent` → `WithdrawnParent_RejectsGrandchildUnderUnfinishedChild` | C の Ready の通知の中から出す → 取り下げの直後と、片付けの通知の中から出す（N は片付けで止める） | Δ1 | 孫は `Rejected(ParentLeaving)` で作られない |
| 同 `LateActiveChild_StabledAwaitsParentRemoval_Converges` → `ClosedChild_…`、`StuckDrain_SnapshotShowsSubtreeAndReservations` → `StuckRemoval_SnapshotShowsSubtreeAndStage` | hook に入ってから外す。写しは予約でなく `closing` と残りの数 | Δ5 | 待ち合いが解ける、止まった所が写しに見える |
| 同 `ParentRemove_ConsumesChildDeferredRemoveOnce` → `ParentRemove_WhileChildRemovalWaits_RemovesChildOnce` | 通知 `Removed` → `CancelCleanedUp` | Δ1・N3 | 子の終わりは 1 回 |
| `SceneFailureReclaimTests`: `DeferredRemoveReleaseFailure_FirstRemoveFails` → `RemoveWhileLoading_ReleaseFailure_FirstRemoveFails` | 要求は Ready → `NotReady(Removed)` で、解放の例外を持つ | Δ1 | 最初の撤去が解放の失敗で終わる |
| 同 `RootLoadedFault_ChildPreUnloadFaultOnce_…` / `NestedLoadedFault_…` 2 本 | 子の理由 `Removed` → `ParentRemoved` / `ParentRemoved` → 自分の失敗の `Failed` | N6 / N5 | 失敗の例外が元の物、回収が終わる |
| 同 `UserRemoveOfIncrementalChild_ParentFailsMidway_…` | 要求の決着を、子の hook を離した後に見る | N8 | hook の回数、撤去の決着 |
| 同 `AutoCreatedAncestorJoiner_…`・`RecreatedNecessaryChildFault_…`・`RootLoadedFault_LoadingIncrementalChildPreUnloadFails_…` | §5.2 のとおり（Δ7・読み口・N7） | Δ7・N7 | 祖先が Ready、親が残る、失敗の hook の後も片付く |
| `SceneRemovalFailureTests`: `CleanupFaults_CancelCleanup_…` / `SubtreeReleaseResult_CrossPhaseFailure_…` | ログの順 / 2 つの失敗の順と、P の終わりの時に結果が未確定 → 確定 | N4 / N8 | ログは 1 回ずつ、結果に失敗した個体の全部 |
| `SceneRemovedLoadFailureTests`: `Remove_DuringLoad_NoFault_ReachesReadyThenRemoved` → `…_EndsWithoutReady`、`…_ThenOwnOnStabledThrows_Converges` | Ready・`Failed` → `Removed`。解放の回数は「1 回」→「読んだ分だけちょうど」 | Δ1・N3 | 読んだ実体は 1 回だけ返る、次の世代が Ready |
| `SceneDirectorFailedLoadCleanupTests`: `Remove_DuringInitializing_…` → `…_DoesNotWaitForViewIn_AndAllowsReAdd`、`UnloadScene_DuringFailedAdd_…`、`Recover_*PreUnloadHookFails_*` 2 本 | Ready に達する → 達しない。外した後の失敗は `Removed`（警告） | Δ1 | 残らない、同じ名前がまた使える、hook の失敗のログは 1 回 |
| `SceneDirectorCancellationTests`: `UnloadScene_AfterPNR_RegistersPendingUnload` → `Remove_WhileUnitySceneLoads_EndsAfterTheRunningStage`、`SceneDirectorSceneScopedAssetLoadTests` 2 本 `…AfterStable…` → `…AfterTheHook…` | 同上 | Δ1・Δ5 | 今の段が戻るまで終わらない、unload 1 回、持ち主が残らない |
| `SceneDirectorConcurrentAddSceneTests`・`DistanceBranchClosureTests` 3 本・`DistanceSeasonIntegrationTests` 3 本・`StreamingIntegrationTests` 2 本 | 通知の種類と時点。`DistanceBranchClosureTests` は、兄弟の unload を離した後に子の終わりを見る | Δ1・Δ5・Δ7・N3・N8 | 終わりは 1 回、季節の撤去はセルの終わりを待つ、次の季節は 1 回だけ始まる、貸し出し 0 |
| `MajorEventDriverTests`: `CompletionDuringLoading_…`・`TerminalDuringLoading_…` | 途中の状態（Ready → 片付け中） | Δ1 | 撤去は 1 回、終わるまで Idle にならない |
| `SeasonMajorEventPlayTests.SessionUnloadDuringEventLoad_…` | 季節の `PreUnloading` は Event のロードの後 → 季節の `AfterUnloading` と `Removed` が Event の終わりの後 | Δ5 | 要求の拒否、Session の撤去は Event の終わりを待つ、VFX と source が残らない |
| `SceneInstanceContractTests`: `StabledRemovesOwnAncestor_NotReady`、`SceneTransitionsTests` の `TransitionChain_…`・`Switch_FromOwnOnStabled_…` | 途中を待つ言明 → 終わりも許す | N1 | 結果の値 |
| `SceneDirectorCloseTests.DisposeDuringHooks_BlocksFurtherTransitions` | 通知の時の状態 `None` → `PreLoading` | N9 | 閉鎖の後に遷移も通知も無い |
| `SceneUpdateActivationGateTests`: `Removal_ViewOutInProgress_…` / `ReleaseFailed_OnCancelCleanup_…` | ViewOut の間の状態 `Stable` → `PreUnloading` / 取り消す時点を実体のロードの間へ | N12 / N3 | 門が閉じたまま / 他の Scene が動き出す |
| `SceneDirectorContentLoaderTests.DeclaredSnapshotScene_…ThroughTheRegistryOnly` → `…WithoutUnload`、`VfxSystemSceneDirectorTests.CancelDuringPreLoad_…` | 読んでいない実体の unload を呼ぶ → 呼ばない | N3 | 複製を離さない、effect を 1 回壊す |
| `SceneDirectorDebugSnapshotTests`: `Capture_DuringCancelCleanup_…` / `Capture_DeferredRemove_…` | 取り消す時点を実体のロードの間へ / 遅れる場面を必須の子へ | N3 / Δ1 | 途中の状態がそのまま写る / 遅れた撤去が写しに見える |
| `ScenesDebugCommandTests.Handler_PendingUnloadAfterPointOfNoReturn_…` → `Handler_DeferredRemove_…`、`SceneTelemetryOffTests`、`SceneDirectorTelemetryTests.DeferredUnloadAndRepeat_…` → `RepeatedUnloadWhileLoading_IsOneRemovalAndOneJoin`、`SceneRequestTelemetryTests`、`SceneStreamingBackendTests.RequestRemove_WritesVerboseUnloadSpan` | `Deferred` の行は必須の子だけ。繰り返しは `AlreadyUnloading` と `Completed` の 2 行 | Δ1 | 行の数と水準、Off の時に値を作らない |
| `SceneLoadPeriodTests` | `RemovedStable` → `RemovedStopped`（2 経路）。外した後の失敗は `Removed` | Δ1・Δ5 | 区間の長さ、ほかの経路の分類 |
| `StartupSceneRequestsTests` | §5.2 の行のとおり。片付けを止める所を `OnAfterUnLoaded` へ移した | N3 ほか | 片付けが済むまで戻らない、元の例外、残らない |

### 6.8 消した test の言明の行き先

| 消した test | 今それを見る検査 |
|---|---|
| `SubtreeDrainTests`（10 件。部分木の残りを数え、0 になった時だけ完了する） | 数える型が無くなった。撤去の決着が部分木の終わりの後で 1 回だけである事は、.NET の探索の不変条件（全部の `explore:*`）と `case:release_failed_waits_children`・`cleanup_waits_for_children`、重なる撤去は `SceneTreeClosureTests.OverlappingDrains_ChildAndParent_BothCompleteInOrder`、閉鎖は `SceneTreeClosureTests.DisposeDuringDrain_DirectorClosed` |
| `SceneDemandPolicyTests`（`Table_AllRows` の 23 行。需要の有無から、残す・取り消す・外すを引く表） | 表が無くなった。需要の規則は `case:third_request_keeps_demand`・`ancestor_with_own_demand_survives`・`demand_lost_together_withdraws_all`・`demand_lost_in_two_branches`・`deferred_removes_close_from_top` と、`SceneDemandTests` |

### 6.9 AC16: `SceneDirector*.cs` に残る member

- 公開の口: `Add`・`AddChild`・`Remove`（2 つ）・`Find`・`OnSceneEvent`・`Transitions`・`Closed`・`GetLoadedScene`・`IsSceneLoaded`・`IsSceneStable`・`GetContentLoadRecord`・`TryGetSceneVolume`・`Dispose`
- 組み立て: constructor 3 つ（6・7・9 引数）と、欄 `_closedCts`・`_closedToken`・`_closed`・`_uiCommon`・`_sceneResourceMap`・`_sceneVariant`・`_useContentDirectory`・`_contentLoader`・`_contentFallbackRepresentation`・`_assetManagement`・`_sceneEventSubject`・`_transitions`・`_telemetry`・`_projection`・`_kernelHost`、`CancelClosedToken`
- 内部の照会: `HasSceneInTransition`・`LiveGenerationCount`・`OpenRequestCount`・`OpenRemovalCount`・`OpenStageCount`・`ContainsScene`・`GetSceneState`・`GetCurrentInstance`・`SceneHistoryCount`・`IsUnloadedOrCanceled`・`OwnInstance`・`CaptureDebugSnapshot`・`CountLive`、観測の差し替え口 `DirectorObservationId`・`CaptureTelemetryMemory`・`TelemetryBuilders`・`FinishRemoveTelemetry`
- 実体の I/O: `PerformUnitySceneLoad`・`LoadThroughContentLoaderAsync`・`RootsOf`・`PerformUnitySceneUnload`

`async` の method は、実体の I/O の 3 つだけである。個体・要求・撤去の集合を持つ field は無い。

### 6.10 検査の結果

| 検査 | 結果 |
|---|---|
| 出口の T1（起点 filter、`-WithGraphics`、`5875e792` の木。後の修正の確認は §6.11） | 1949 件中 1948 件 `Passed`、1 件 `Failed`。落ちたのは `StreamingPolicyByteTests.S92ByteExperiment` で、`The Profiler capture is owned by the exact dedicated EditMode test invocation`。専用の起動でだけ動く test で、この file はこの branch で変えていない。base で同じ filter は流していない |
| 台本の比較（`KernelComparisonTests.Script`） | 401 件 `Passed` |
| `contract-audit` | errors 0、warnings 0 |
| `docs-audit` | 検査 1・2 に違反なし |
| `offline-test-scope.tests.ps1` | 75 passed |

**AC13（費用）。** `recheck:looks` は base と head で同じ 121,336（上限 142,000。上げていない）。`cost:roundtrip_*`・`cost:limit_*` は全部 PASS。`roundtrip` の 1 往復で調べる数は少し増えた（上限を持たない値で、判定は「往復を重ねても増えない」）: child 232 → 236、root 208 → 212、root_with_required 969 → 983、logic_failed 162 → 166、stabled_never_returns 229 → 233、viewin_never_returns 207 → 211。object と要素の数は同じ。

`--measure-cost` を base・head の順に交互に 3 回（中央値、ms。個体 256）:

| 形 | base 1 | head 1 | base 2 | head 2 | base 3 | head 3 |
|---|---|---|---|---|---|---|
| fan | 4.37 | 4.62 | 4.73 | 4.67 | 4.33 | 4.63 |
| fan_env | 5.65 | 5.90 | 5.56 | 6.37 | 5.60 | 5.98 |
| chain | 4.19 | 4.42 | 4.32 | 4.31 | 1.93 | 4.60 |
| required_fan | 0.59 | 0.62 | 0.58 | 0.62 | 0.59 | 0.62 |
| required_chain | 1.16 | 1.14 | 1.20 | 1.18 | 1.14 | 1.16 |

**未実行:** 全 EditMode 回帰（全回帰ゲート）、Player の build と AC14 の飛行（判定 C）、誤った実装の patch（判定 C が書いて流す。上の 8 種は段 1 の中で B が中核に入れた物で、判定の代わりにならない）。

- implementation head commit: `e96658dfcb686146292ab37b47088c18a431bb5d`

- Phase B 担当・モデル・ベンダー: 主担当、Claude Opus 5.6、Anthropic

### 6.11 出口の後の修正（`5875e792` → `5cbe85b3`）

直した物（どれも、段か backend の呼び出しの途中で、利用者の code が同期に閉鎖・取消を起こす順）:

- `SceneStageRunner.PreLoad`: `PreLoadStarted` の通知の中で閉じたら、`OnPreLoaded` を呼ばない。`PreLoadCompleted` の通知の中で閉じたら、次の通知を出さない（I4・AC9）。
- `SceneBase.Initialize`: `SearchUIView` の中で閉じたら、`OnInitialize` を呼ばない（I4。同じ形の順なので一緒に直した）。
- `AssetManagement.PendingAssets`: 先頭の要求も、backend を呼ぶ前に取消へ登録する（D23・AC5）。

足した test: `SceneDirectorCloseOrderTests.CloseInsideAStage_CallsNothingMoreInIt`（3 件）、`AssetLoadLifetimeTests.CancelingInsideTheBackendCall_PrecedesItsSynchronousCompletion`（2 件）。直す前の code で 5 件とも赤（始まった hook・通知の名前と、`Canceled` のはずが `Succeeded`）、直した後は緑。

何を流し直し、何を流し直さなかったか:

| 検査 | 扱い | 理由 |
|---|---|---|
| Unity: `AssetManagement`・`SceneSystem`（台本 401 件を含む）・`Bootstrap`・`Streaming`（`Benchmark` を除く） | 流した。1503 件全部 `Passed`（`-WithGraphics`。commit の直前の、同じ中身の木） | 直した 3 file を通る test の全部 |
| Unity: `Rendering.Vfx`・`UpdateSystem`・`SampleGame`・`Streaming.Benchmark` | 流さない。`5875e792` の結果を使う | 変わったのは、通知・検索・backend の呼び出しの中で閉鎖か取消が起きた時だけで、この test 群にその順は無い。全体は全回帰ゲートが見る |
| .NET: `k2a-wide` 33 件、§6.4 の 114 件、CI の群、AC13 の費用 | 流さない。`5875e792` の結果を使う | 検査が読む file（`SceneSystem/Kernel/`、`SceneState.cs`、`SceneLifecycleManager.cs`、`KernelComparison/Core/`、`tools/SceneKernelOfflineTests/`）に差分が無い。AC2 の再利用の条件を満たす |
| Editor の Play（AC15） | 流さない | 直した分岐は、普段の経路では通らない。判定 C が判定の head で 1 回行う |
| `contract-audit` | 流した。errors 0、warnings 0 | — |

### 6.12 差し戻しの修正（1 巡目、`5cbe85b3` → `c26790ad`）

| # | した事 |
|---|---|
| F1 | `05-scene.md` の §5.3 の表と §5.14 の「閉鎖」を、事実（閉鎖は PreLoad の `ct` を取り消さない。閉鎖で待ちをやめる hook は `Scenes.Closed` も見る）に合わせた。`SceneKernelHost.Close` の comment と引数の名前（`cancelClosedToken`）も合わせた。`SceneKernel.BeginDispose` は触っていない |
| F2 | 2 つの通知を `SceneStageRunner` の実体のロードの段の始めへ移した。この段は、中核の規則で、必須と逐次の子孫の PreLoad が全部終わってから始まる。通知の中で個体か Director が閉じたら、次の通知も実体のロードも始めない（段は `Canceled` で戻る。何も確保していないので unload も無い）。`SceneLoadProgress.cs` の comment と `05-scene.md` の「進捗」を合わせた |
| F3 | `SceneLoadingRemovalTests.ThreeLevelRemoval_RunsFromTheLeaf` で、中間と根が Scene 所有の asset を 1 つずつ借り、葉の `OnAfterUnLoaded` の中（止めた組は再開の後も）で両方の貸し出しが 1 である事と、撤去の後に 0 である事を言明した |
| F4 | `11-scene-graph-editor.md` §11.9.3 の図（消えた締切と、消えた method の名前）、`21-scene-streaming.md` の R-1、`IAssetManagement.cs`、`AssetManagement.cs`、`SeasonScene.cs`。同じ語を検索し、`04-app-startup.md` の「通常の撤去の 3 フェーズ」も直した。`21-scene-streaming.md` の過去の記録（H-4、チケットの記録）と、Phase D が書き換える A-5 は残した |
| F5 | `KernelComparison/README.md` の本数を、手書き 71 本（21・15・35）、生成 330 本に合わせた |
| F6 (a) | **今の台本では隠せない。** 閉鎖の歩か Arm を持つ台本は 3 本（手書き 1、生成 2）で、どれも閉鎖の前に失敗も取消もさせない。期待を減らす行は、1 度も値を変えていなかった。後で台本を足した時に欠落を隠せる形なので、その行を消した。閉鎖の前の失敗をまだログしていない台本を足すと、隠れずに赤になる |
| F6 (b) | **隠せる形だったので直した。** `LiveSceneOf` は、2 つの世代の `SceneBase` が重なると、黙って一方を選んでいた。次の世代の `SceneBase` が作られた時に旧い世代の物が破棄されていなければ、道具の不成立として落とす。正しい配線では重ならない（名前の枠は破棄の後に空く。401 本で当たらない） |

**base と違う所（F2）。** 通知の順、`IsCancelable` の値、全部の PreLoad の後で対象の実体のロードの前に届く事は、base と同じである。次の 3 つが違う。どれも今の文書（「対象の Unity の Scene のロードの直前」）には合う。

- 通知が届く時の対象の `SceneState` は、base では `PreLoaded`、今は `Loading`（段の始めなので、`Loading` の `StateChanged` が先に出る）。
- 祖先も一緒に作る時、base の 2 つの通知は祖先の実体のロードより前に出た。今は後に出る（対象の実体の段は、親が必須の子を待つ段まで進むのを待つ。`KernelGuards.CanStartPhysicalLoad`）。code を読んで確かめた事で、これを言明する test は無い。
- `PreLoadCompleted` の中で閉じた時、base は `UnitySceneLoading` も出した。今は出さない。

足した test（どれも `OneStarMaker.Tests.SceneSystem.`）:

- `SceneDirectorMiscTests.Progress_WithOwnedChild_WaitsForItsPreLoad`（2 件）、`Progress_ClosedInsideTheReport_StartsNoLoad`（4 件）
- `SceneDirectorCloseOrderTests.CloseInsideAStage_CallsNothingMoreInIt` の `UnitySceneLoadingReport`（1 件）と、閉鎖の後に実体のロードが始まらない言明

直す前の製品の code で流した結果: `Progress_WithOwnedChild_…` の 2 件と、`Progress_ClosedInsideTheReport_…` の `PreLoadCompleted` の 2 件が赤（子の PreLoad の前に 2 つの通知が出る、閉じた後に次の通知が出る）。ほかの 35 件は緑で、足した中の `UnitySceneLoading` の 3 件は、直す前から成り立っていた動きを保つ物である。F3 の言明も直す前から緑（code の誤りではなく、test の穴だった）。

言明が誤りを見つける事は、製品の code に誤りを 2 つ入れて確かめ、戻した: 実体の unload の直後に asset を返すと、`ThreeLevelRemoval_…` の 2 件が `Mid:0` で赤。撤去の最後で `SceneBase` を破棄しないと、出し直しの台本 2 本が F6 (b) の検査で赤。

何を流し直し、何を流し直さなかったか:

| 検査 | 扱い | 理由 |
|---|---|---|
| Unity: `AssetManagement`・`SceneSystem`（台本 401 件を含む）・`Bootstrap`・`Streaming`（`Benchmark` を除く） | 流した。1511 件全部 `Passed`、step は `passed`・exit 0（自然終了。`-WithGraphics`。`c26790ad` と同じ中身の、commit の直前の木）。filter は `OneStarMaker\.Tests\.(AssetManagement\|SceneSystem\|Bootstrap)\.\|\.Tests\.Streaming\.(?!Benchmark)`。§6.11 の 1503 件との差 8 のうち 7 は足した test。残る 1 は `SampleGame.Tests.Streaming.FlyControllerTeleportTests.Teleport_InterpolatedBody_KeepsTargetPositionEveryFrame` で、前の run の filter が拾っていなかった（`artifacts/k2c/unity/r1-green/` の XML と照合。減った test は 0 件） | 直した段の実行と test の側を通る test の全部 |
| Unity: `Rendering.Vfx`・`UpdateSystem`・`SampleGame`・`Streaming.Benchmark` | 流さない。`5875e792` の結果を使う | 動きが変わるのは `Progress` を渡した `Add` だけで、この test 群と製品の code に、渡す所は無い（`SceneLoadProgress` の検索）。全体は全回帰ゲートが見る |
| .NET（`k2a-wide`、§6.4 の 114 件、CI の群、費用） | 流さない。`5875e792` の結果を使う | 検査が読む file に、`5875e792` から `c26790ad` まで差分が無い（`git diff --name-only` が 0 件） |
| Editor の Play（AC15）、Player | 流さない | 判定 C が判定の head で行う |
| `contract-audit`・`docs-audit` | 流した。errors 0・warnings 0／検査 1・2 に違反なし（警告 8 件は、前と同じ片付けの警告） | — |

次に中核の検査へ触るスライスへ送る物（§6.2 の 4 と一緒に）: `SceneKernel.BeginDispose` の comment、`Core/ScriptAgreement.cs` の「足した 31 本」の comment（正しくは 35 本。数を見る定数 71 は正しい）。

残る疑い（§6.13 で直した）: `05-scene.md` の「進捗」の「`Report` の例外は 1 回ログし、個体と要求の結果を変えない」は、`Completed` だけの話である（`SceneAddOptions.Progress` の comment はそう書いている）。ほかの 3 つの通知で投げると、その段の失敗になる。base の文も同じで、base の code でもこの 3 つの例外は生成の失敗になる（`SceneDirector.Loading.cs`）ので、今回は変えていない。

### 6.13 差し戻しの修正（2 巡目、文書だけ。`c26790ad` → `e96658df`）

| 所見 | した事 |
|---|---|
| C5 | `11-scene-graph-editor.md` §11.9.3 の図を、[3]〜[5] が 1 つの Scene の通る段である形に直した。子の [3] が始まる時点を LoadType ごとに書き（`OnDemand` は親の Active の後、`NecessaryAlways` / `IncrementalAlways` は親の [3] の後）、「まだロードされていない」を、その Scene 自身の Unity の Scene の話にした |
| 進捗の文 | `05-scene.md` の「`Report` の例外は結果を変えない」を `Completed` に限り、ほかの 3 つの通知では、その通知を出した段の失敗になると書いた |
| この HANDOFF の文 | §6.4・§6.11・§6.12 の「引数なし（の全部）」を、流した範囲（114 件）に直した。§6.12 の件数の差の残る 1 件の理由を書いた |

同じ流れを書いた文を検索し、一緒に直した物:

- `11-scene-graph-editor.md` §11.9.1 の図: 「親シーンを再帰収集」「親シーンを先にロード」。
- 同 IK-3: 「再帰 PreLoad がスタックオーバーフローする」。今、再帰するのは定義の木を読む所（`SceneKernelHost.ReadDefinitions`）である。
- `05-scene.md` §5.7「祖先のロード」: 「各段は親が Active になってから始まる」は、`NecessaryAlways` / `IncrementalAlways` の祖先に当たらず、§5.6 の表と矛盾していた。
- `06-ui.md` IK-8: 「親子ツリー同時ロード」。並行するのは、親と一緒に作る子の PreLoad である。
- `README.md` の「Scene の木」: 「親が先に Stable になり」は `OnDemand` の子だけの話である。

検索の範囲は、`docs/handoff/` を除く `docs/`、`unity/Assets/` の下の `Docs/` と README、`README.md`、`tools/` と `.agents/` の `.md`。語は「親 → 子」「再帰」「祖先」「PreLoad」「Unity Scene ロード」「ロードされていない」「同時ロード」「並行」「直列」「先読み」「プリフェッチ」「連鎖」「NecessaryAlways」「IncrementalAlways」「WaitLoadChildScene」と、「親が」「子が」に「前・後・間・中」が続く形。

見て残した物:

- `21-scene-streaming.md` の 172〜175 行の表と 343〜464 行（H-1・H-4、T-01〜の記録）: 直した時点の過去の記録。A-5 は Phase D が書き換える。
- `21-scene-streaming.md` の 131 行（季節 → セルの順）、`33-…` の D-3、`34-…` の「親 Stable 後の明示 Add」、`28-…` の `SceneLoad` の span（親を待つ時間を含む）、`12-…` の段ごとの span の図（1 つの Scene の段）: 今の順と合う。
- `13-…` と `18-…` の「親 → 子」: content の単位の登録の順で、Scene の寿命の話ではない。
- `docs/handoff/` のほかの文書: 作業の記録。
- code の comment: この巡では code を変えない。`Scripts/` と `SampleGame/` の `.cs` も検索し、Δ7 の前の順を書いた物は見つからなかった。

検査: `contract-audit` は違反なし。`docs-audit` は検査 1・2 に違反なし（警告 8 件は前と同じ）。Unity と .NET は流していない（code と test に差分が無い）。

### 動作確認

- 対象 head: `5875e79245b326ab069beff140bf2471508e9b5a`
- 条件: AC15。実行担当は B。環境は Windows の Unity Editor 6000.6.9f1、Play Entry の Route は `Built`（installed の検証済みの revision）。操作は `eval` から 1 つずつ送った（Title の Start、InGameSession への `AddChild("Result")`）。

| 観測 | base（`30d5984b`） | head |
|---|---|---|
| 1 周目: InGame が使えるようになる | なる（個体 19） | なる（同じ 19。名前と状態が一致） |
| Result → Title の後の `osm.scenes` | `OutGameScene` と `Title` だけ。どちらも `Stable` | 同じ |
| 2 周目: InGame が使えるようになる | なる | なる（個体 19、base と一致） |
| 窓の間（Play に入り終えてから Stop の前）の Error・例外・Assert | 0 | 0 |
| Play 全体の Warning | 2（検証済みの revision が複数在る、DebugStudio に繋がらない） | 同じ 2 |

- 生の記録: 担当の PC の作業 folder に在る。証拠の置き場へは保存していない（この動作確認の記録は、判定の証拠ではない）。
- 期待と違う観測と B への差し戻し: `なし`
- `未実施` の条件: AC14（Player の飛行）。判定 C の実行担当が、固定 checkout の Player で行う。

## 7. Phase C

### 発見 C（1 回目）

- 種別: 発見。GO 判定はしていない。
- 読んだ head: 引き継ぐ commit `ceac5f079701cadaffffb4caa86e155e394dfad4`（implementation head `5cbe85b3` との差はこの HANDOFF だけ）。base は `30d5984b`。作業 tree は clean、起動指示の SHA と一致。
- evidence bundle: `なし`（未生成。commit を直接読んだ）。
- **結論: B へ戻す。** 阻害の指摘は 4 件（C1〜C4）で、修正先はどれも `B 適応`。`Phase A 再開` と `スパイク` に当たる物は無い。中核の規則の追加も要らないので、§2.6 の停止規則には当たらない。

**構造適合: 適合。** 責務マップ（§3.1）と code を照合した。

- 依存: asmdef の差は無い。`KernelHost/` は `SceneDirector` を参照せず、delegate と注入だけを受ける。`Kernel/` は Unity に依存しない。
- 所有: 寿命の判断は `SceneKernel` だけが持つ。`SceneLifecycleManager.TransitionTo` を呼ぶ製品の code は `SceneProjection` の 1 か所。
- 公開 API: 型と member の追加・削除は見つからない。
- AC16 の読み: `SceneDirector*.cs` の field と method は §6.9 の一覧と一致する。個体・要求・撤去の集合の field は無い。「消す」の名前は `SceneSystem/`（`Kernel/` を除く）で 0 件。`KernelContractVariant` と環境変数の切替も無い。
- 行数の警報: `Kernel/SceneKernel.cs`（1,515 行）は `非分割妥当`。1 つの規則の組で、分けると不変条件の持ち主が割れる（§3.1 の判断のまま。計画の時の 1,576 行から減った）。ほかに 500 行を超えた file は無い（最大は `SceneProjection.cs` の 497 行）。

**現在の問いを阻害する findings**

| # | 所見 | 違反した条件 | 修正先と直し方 |
|---|---|---|---|
| C1 | `05-scene.md` の「閉鎖」の (2) は「走っている PreLoad の `ct` を取り消す」と書き、§5.3 の表も「個体が閉じると取り消される」と書く。code は、Director の閉鎖では `ct` を取り消さない。`SceneStageRunner.PreLoad` は独立の `CancellationTokenSource` を作り、`_closed` とつながない。取消の口は `IKernelPort.RequestCancel` だけで、`SceneKernel.BeginDispose` はこれを出さない。`ct` だけを待つ `OnPreLoadedImpl` は、閉鎖の後も戻らない。base も取り消していないので、振る舞いの退行ではなく、新しく書いた文書の誤りである。`SceneDirectorCloseOrderTests` の hook は `Scenes.Closed` で戻るので、この差を見つけない | E4・AC17 | B 適応。文書を事実に合わせるか、閉鎖で `ct` も取り消す。後者なら、`ct` だけを待つ hook の test を足す。どちらでも、`SceneKernelHost.Close` と `SceneKernel.BeginDispose` の comment（「hook の取消を頼む」）を同じ事実に合わせる |
| C2 | 進捗の `PreLoadCompleted` と `UnitySceneLoading` が届く時点が、base と変わった。base は、必須と逐次の子孫の PreLoad を全部待ってから出す（`LoadSceneBase(..., isLoadChildren: true)` の戻りの後）。head は、対象自身の PreLoad が戻った時に 2 つを続けて出す（`SceneStageRunner.PreLoad`）。定義の持ち物の子は、親の PreLoad の後に始まる。だから子を持つ対象では、子の PreLoad が始まる前に「全 SceneBase の PreLoad 完了」と「Unity Scene ロード開始」が届く。`AddScene_Progress_ReportsAllPhases` は子の無い対象だけを見るので通る。SampleGame と Framework の製品 code に `Progress` の利用は見つからず、今の実害は無い | §1 の「options は変えない」。`SceneLoadProgress.cs` の公開 comment（E4）。§2.2 の差の一覧に無い | B 適応。2 つの通知を実体のロードの段の始めへ移し、必須の子を持つ対象で順を見る test を足す。同じ file の「ポイント・オブ・ノーリターン通過済み。キャンセル不可」も、新しい契約（ロードはどの段でも閉じられ、実体のロードは戻りを待つ）に合わせる |
| C3 | AC10 の「葉の `OnAfterUnLoaded` の中で、祖先の Scene 所有の asset が使える」を見る test が無い。`SceneLoadingRemovalTests.ThreeLevelRemoval_RunsFromTheLeaf` は、PreLoad で立てた自前の印を見るだけで、asset を借りない。asset を見る `SceneGenerationAssetTests.ParentRemoval_WaitsForTheLoadingCell…` と `DistanceSeasonIntegrationTests.ParentExit_WaitsForLoadingCell` は、撤去の根とその子だけの木で、根でない祖先を見ない。code の誤りは見つかっていない（asset の返却は `ScopeRelease` の段だけで、`PreLoadExit` の後に来る） | AC10 | B 適応。この test の 3 段の木で、中間と根に Scene 所有の asset を 1 つずつ借りさせ、葉の hook の中（止めた時は再開の後も）で両方の貸し出しが 1 である事を言明する |
| C4 | `11-scene-graph-editor.md` の §11.9.3（349〜350 行）が、消えた契約を今の動きとして書いている。「群の根の Unity ロードの開始で群の締切を越える → 以降キャンセル不可（05-scene §5.8）」とあるが、指している §5.8 は「どの段に居ても止められる」に変わり、群も締切も無い。§3.3 の一覧に無い file なので、計画の漏れでもある | E4 | B 適応。文だけを直す |

**独立の欠陥ではないが、C1〜C4 と一緒に直すとよい語**（この slice で消えた「3 フェーズ」「キャンセル窓」「PoNR」を指す所）: `IAssetManagement.cs` の 52・72 行、`AssetManagement.cs` の 311 行、`SeasonScene.cs` の 44 行、`21-scene-streaming.md` の 261 行（R-1）。

**後続へ移送する findings**

- Phase D: `21-scene-streaming.md` の 335 行（A-5）は「現行の SceneDirector」と「K2c の本配線では…に引き継ぐ」を書いている。AC4・AC5 の判定が出た後に、その結果へ書き換える。

**特に見てほしいと書かれた所**

- §6.2 の 1（N7 を 2 組に分けた）: 妥当と読む。hook が始まっている組は元の期待を保ち、始まっていない組は元の場面を保つ。違うのは hook の回数（1 と 0）とログだけで、決着・片付け・次の世代の言明は両方に残る。凍結した「期待を変えない」からのずれなので、受け入れるかは owner の判断である。2〜6 に問題は見つからない。6 は検査が少し弱くなるが、理由が在る。
- §6.7: 書き直した test の diff を全部読んだ。変わった期待は §2.2 の契約の変更に対応し、残すと書いた保証の言明は残っている。`SceneRemovedLoadFailureTests` と `DistanceSeasonIntegrationTests` は、実体と asset の返却の言明が増えて強くなった。
- `KernelHost/` の 4 file: C1・C2 のほかに阻害は無い。閉鎖の 2 段と再入、名前でなく個体で外す事、読めた後の失敗、観測 Off、1 回だけの破棄を追った。

**誤った実装の patch の言明（P1〜P25）**

名指しの test が赤になる経路を code で読んだ。赤にならない理由を示せた言明は無い。patch は流していない。P25 は B が実際に赤を確かめている（§6）。

| 言明 | 赤にする言明 |
|---|---|
| P1・P2・P3・P23・P25 | .NET の契約の例: `PortExceptionDoesNotRestart`、`OverLimitContinues` と `cost:limit_*`、`cleanup_waits_for_children`、未配達の決着が在る閉鎖の例と `CloseInReadyNotice…`、`own_cancel_*` |
| P4・P18 | `HooksReturningOnClosure_StartNothing` の unload の記録、`CloseFromInside`（通知の中）の戻りの時点の決着 |
| P5・P17・P19 | `TwoAddsInOneNotice`、`SynchronousReentry…` の `IsClosing`、`CancelFromAnotherThread…` の thread |
| P6・P9・P10・P16 | `LateReturnOfTheOldCell`（ViewIn が戻る組）、`CellRemovedBeforeReady…`、`ParentRemoval_WaitsForTheLoadingCell…`、`LoadStartedAfterTheEnd_NeverReachesTheBackend` |
| P7・P8 | `FailureAfterTheSceneWasRead…` の unload の回数、`FailureThenReleaseFailure…` の例外 |
| P11・P12 | `SceneLoadPeriodTests` の失敗の行（`Failed` でなく `RemovedStopped` になる）、`SceneTelemetryOffTests` |
| P13・P14・P20 | `StartupSceneRequestsTests` の片付けを止める組、`UnfinishedScriptIsNotAnAgreement`、`RemovedWhileLoading_IsANormalEnd` |
| P21・P22・P24 | `CancelingOneRequest_LeavesTheSharedLoadToTheOther` と `SharedLoad_…`、`CancelingAfterTheAcquisition…`、`CanceledToken_IsRefused…` と `Cache_CanceledToken…` |
| P15 | 規則の周は歩の上限まで回り、`FakeKernelPort.ContinueLater` が違反にする。探索の木でその規則に届くかは、判定 C が書く patch の形に依るので `確かめられない`。patch の run に残す |

- 実行した検査と理由: 文書と構造の機械検査だけ。`pwsh tools/contract-audit.ps1` は errors 0・warnings 0・files 1,175。`pwsh tools/docs-audit.ps1` は errors 0・warnings 8（全部、§7 と §8 が埋まった HANDOFF の片付けの警告。この file の 1 件は、外部レビューの表と §8 の枠を埋まったと数えた物）。
- テスト結果: `なし`（Unity と .NET の test は流していない）。
- 判定必須のうち未実行: 全部（限定 run、`k2a-wide` を含む .NET、patch の run、AC14・AC15）。
- 重い検証を発見段階で限定実行した理由: `なし`。
- 未確認事項: C1〜C4 は読みで確定した物で、実行して再現していない。独立レビューの所見は見ていない。
- 担当・モデル: Claude Opus 5.6（新しい session）。B と同じ系列なので、共通の盲点がありうる。

### 発見 C（2 回目）

- 種別: 発見。GO 判定はしていない。
- 読んだ head: 引き継ぐ commit `e57a0d15bc3029babe0402ea5baceb5fe273eb05`（implementation head `c26790ad` との差はこの HANDOFF だけ）。作業 tree は clean、起動指示の SHA と一致。読んだ差分は `git diff 5cbe85b3 c26790ad`（16 file）の全部。
- **結論: B へ戻す（2 巡目）。** 阻害は、文書の 1 件（C5）だけ。code と test に、阻害の指摘は無い。修正先は `B 適応`。§2.6 の停止規則と、§4 の「Phase A へ戻す条件」には当たらない。

**1 回目の所見の状態**

| # | 状態 | 確かめた事 |
|---|---|---|
| C1 | 解消 | `05-scene.md` の表と「閉鎖」、`SceneKernelHost.Close` の comment と引数名が、`ct` を取り消さない事実と一致する |
| C2 | 解消 | 2 つの通知は `PhysicalLoad` の段の始めに在る。`KernelGuards.CanStartPhysicalLoad` は、定義の持ち物の子孫の PreLoad が全部終わるか閉じるまで、この段を始めない。通知の中で閉じた時の `Canceled` は、実体の深さを進めないので unload を呼ばない（`SceneKernel.ApplyCompletion`）。Director の閉鎖では個体が先に終わるので、`SceneKernel.IsClosed` が真になり、後の完了は捨てられる |
| C3 | 解消 | 中間と根の貸し出しを、葉の `OnAfterUnLoaded` の中で 1、撤去の後で 0 と言明している |
| C4 | 締切の文は解消。同じ図に C5 が残る | — |

`DirectorDriver.cs` の 2 つの変更（F6）は、どちらも検査を強くする。P1〜P25 の言明が赤になる経路に、修正差分は届いていない（1 回目の表のまま）。

**現在の問いを阻害する findings**

| # | 所見 | 違反した条件 | 修正先と直し方 |
|---|---|---|---|
| C5 | `11-scene-graph-editor.md` §11.9.3 の図の [3]〜[4] が、Δ7 の前の順を今の動きとして書いている。図は「`Main` がまだ出ていなければ、一緒に作る」（[2]）の後に、親 → 子の順で SceneBase を全部作り、「この段階では Unity Scene はロードされていない」とし、その後で親 → 子の順に Unity の Scene を読む。今は、対象が `OnDemand` なら、祖先が Active になるまで（祖先の Unity の Scene のロードと `OnLoaded` の後まで）対象の SceneBase も作らない。`KernelGuards.CanTakeSlot` がそう決め、`SceneRequestLifetimeTests.NameOnlyAdd_ChildStartsWhenAncestorIsActive` が言明している。`05-scene.md` §5.7 の「祖先のロード」とも矛盾する。base から在る文で、1 回目の発見 C も見落とした | E4 | B 適応。文だけを直す。[3]〜[5] を 1 つの Scene の段として書き、「祖先を一緒に作る時は、祖先がこの段を進んで Active になった後に、`OnDemand` の対象の [3] が始まる」と書く。「この段階では Unity Scene はロードされていない」は、対象自身の Unity の Scene の話に直す |

**F2 の base との違い 3 つ（1 つずつの判定）**

| 違い | 判定 | 根拠 |
|---|---|---|
| 通知の時の対象の `SceneState` が、`PreLoaded` でなく `Loading` | **違反でない** | `Progress` の公開の約束（`SceneAddOptions`、`SceneLoadProgress`、`05-scene.md`）は、通知の時の `SceneState` を言っていない。base の文書にも無い。通知の順・`IsCancelable` の値・「実体のロードの前」は保たれる。凍結した条件で `Progress` と状態を結ぶ物は無い（AC6 (d) は `StateChanged`・`Added`・`Ready` の通知の話） |
| 祖先も一緒に作る時、2 つの通知が祖先の実体のロードの後に出る | **違反でない**。test が無い事も阻害にしない | 対象が `OnDemand` なら、Δ7 の帰結である。対象の PreLoad そのものが祖先の Active の後に始まるので、「対象の PreLoad が終わった」を祖先の実体のロードの前に言う事はできない。Δ7 の順は `NameOnlyAdd_ChildStartsWhenAncestorIsActive` が言明する。対象が `NecessaryAlways`・`IncrementalAlways` の時は Δ7 に当たらず、通知を対象の実体の段に置いた事だけで後になる。§1 の「options は変えない」と §2.2 の一覧に照らして見たが、変わったのは祖先との前後だけで、公開の文はどの版でも祖先との前後を約束していない。`UnitySceneLoading` は対象の名前で「ロードの開始」を知らせる物なので、対象のロードの直前に出る今の方が文に合う。既存の test と製品の code で、この前後に依る物は無い（製品に `Progress` の利用が無い）ので、§4 の「Phase A へ戻す条件」にも当たらない |
| `PreLoadCompleted` の中で閉じた時、`UnitySceneLoading` が出ない | **違反でない** | 始めないロードの開始を知らせる方が誤りである。Director の閉鎖では I4・AC9（X1 で採った形）、個体の閉じでは Δ1・Δ5（今の段から外れ、先へ進まない）に沿う。`Progress_ClosedInsideTheReport_StartsNoLoad` が言明している |

2 つ目を言明する test は、受け入れ条件に当たらないので足さなくてよい。

**一緒に直すとよい文（阻害ではない）**

- `05-scene.md` の「進捗」の最後の文「`Report` の例外は 1 回ログし、個体と要求の結果を変えない」を、`Completed` の話に限る。ほかの 3 つの通知で投げると、その段の失敗になる。base も同じ動きと文なので、この slice の違反ではない。
- §6.4・§6.11・§6.12 の「引数なし（の全部）」を、`5875e792` の build で流した範囲に直す。記録に在る `artifacts/k2c/s7.txt` は `case`・`abandon-case`・`k1a-copy`・`gen-*` の 114 件で、引数なしの全部は 244 件である。AC2 は判定の head で全部を流すと決めているので、判定に穴は空かない。
- §6.12 の「残る 1 は…理由を確かめていない」: `artifacts/k2c/unity/r1-green/` に前の run の XML が在り、差は `SampleGame.Tests.Streaming.FlyControllerTeleportTests.Teleport_InterpolatedBody_KeepsTargetPositionEveryFrame` だった。前の run の filter が `SampleGame.Tests.Streaming` を拾っていなかっただけで、減った test は 0 件。

**後続へ移送する findings**

- 1 回目の Phase D の 1 件（`21-scene-streaming.md` の A-5）のまま。§6.12 が挙げた中核の comment 2 つは、次に中核の検査へ触るスライスへ送る。

- 実行した検査: `pwsh tools/contract-audit.ps1` は違反なし、`pwsh tools/docs-audit.ps1` は errors 0・warnings 8（1 回目と同じ片付けの警告）。`5875e792` から `c26790ad` までの中核の検査の入力の差分は 0 件。`k2a-wide` の `summary.txt` は 33 行とも `OK`。§6.12 の run の XML は 1,511 件・failed 0 で、§2.4 と §6.5 が名指す test の class と method が全部在る。base から変えた test の class は、全部が §6.10 か §6.12 の run の XML に在る。
- テスト結果: `なし`（Unity と .NET の test は流していない。上は B の記録を読んだ物）。
- 判定必須のうち未実行: 全部。
- 未確認事項: C5 と F2 の判定は読みで確定した物で、実行していない。
- 担当・モデル: Claude Opus 5.6（1 回目と同じ session）。B と同じ系列なので、共通の盲点がありうる。

### 発見 C（3 回目）

- 種別: 発見。GO 判定はしていない。
- 読んだ head: 引き継ぐ commit `3bbb498f90d2c9f4d2c8385cbbdf7a157725510f`（implementation head `e96658df` との差はこの HANDOFF だけ）。作業 tree は clean、起動指示の SHA と PR の状態ブロックに一致。読んだ差分は `git diff c26790ad e96658df` のうち `docs/handoff/` を除いた文書 4 file の全部。code と test の差分は無い。
- **結論: 発見 C は収束した。判定 C へ進む。** 阻害の指摘は無い。B との往復は 2 巡で終わった。

| 対象 | 状態 | 確かめた事 |
|---|---|---|
| C5 | 解消 | `11-…` §11.9.3 の図は、[3]〜[5] を 1 つの Scene の段として書き、子の [3] の時点を LoadType ごとに書いている。`KernelGuards.CanTakeSlot`（`OnDemand` は親の Active、定義の持ち物の子は親の PreLoad の後）、`CanStartPhysicalLoad`（子孫の PreLoad と親の実体を待つ）、`05-scene.md` §5.6 の表と一致する |
| 進捗の文 | 直った | `Completed` は `ReportCompletedAsync` が捕まえて 1 回ログする。ほかの 3 つは段の中で投げるので、段の失敗になる |
| `05-scene.md` §5.7 の「祖先のロード」 | 正しい | §5.6 の表と同じ規則になった |
| `11-…` の IK-3 と §11.9.1 | 正しい | `SceneKernelHost.ReadDefinitions` は、名前を登録する前に親へ再帰するので、循環が在れば止まらない |
| `06-ui.md` の IK-8、`README.md` | 正しい | 一緒に作る子は、親の PreLoad の後に互いを待たずに PreLoad を始める。`README.md` の文は `OnDemand` の子に限っている |
| この HANDOFF の §6.4・§6.11・§6.12 の直し | 正しい | 2 回目に確かめた記録と一致する |

- 実行した検査: `pwsh tools/contract-audit.ps1` は違反なし、`pwsh tools/docs-audit.ps1` は errors 0・warnings 8（前と同じ片付けの警告）。`5875e792` から `e96658df` までの中核の検査の入力の差分は 0 件。
- テスト結果: `なし`（文書だけの差分なので流していない）。
- 後続へ移送する findings: 2 回目のまま。
- 判定必須のうち未実行: 全部（§0 の票の一覧）。
- 未確認事項: `なし`。
- 担当・モデル: Claude Opus 5.6（1・2 回目と同じ session）。B と同じ系列なので、共通の盲点がありうる。

### 判定 C

- **判定: GO。** AC1〜AC17 は全部成り立つ。対象は `e96658df`（base `30d5984b`）。受容した失敗は無い。日時は 2026-12-28 19:18〜22:20 頃（JST）。
- 場所: run は、`e96658df` に固定した別の checkout で流した（base の Player の build の間だけ `30d5984b` へ切り替え、戻した）。

| AC | 結果 | 根拠 |
|---|---|---|
| AC1 | 成立 | `--list` で消えたのは §6.3 の 76 件だけ、足された物は 0。残る 214 件の出力は、所要を除いて差 0（証拠の出所は下の 1）。`k1a-copy` 36 件は群 `k1a` に在る |
| AC2 | 成立 | head の引数なしの全部で 244 件 `PASS`、exit 0、`--list` と過不足なし。`k2a-wide` 33 件は、入力の差分が 0 件なので `5875e792` の `PASS` を使う。P1・P2・P3・P15・P23・P25 は赤 |
| AC3〜AC12 | 成立 | 限定 run は 1,856 件全部 `Passed`、step は `passed`・exit 0（自然終了）。§6.5 の名前と、書き直した test が XML に在る。台本は 401 件。AC12 の公開の名前と `stage` の文字列は base と同じ。patch は下の表 |
| AC13 | 成立 | `recheck:looks` は 121,336（上限 142,000。base から上げていない）、`cost:*` は 11 件とも `PASS`。`--measure-cost` は下 |
| AC14 | 成立 | base と比べて `線の内`。契約の破れは 0（下） |
| AC15 | 成立 | Title → Home → InGame → Result → Title → Home → InGame。Title に戻った時に残っていたのは `OutGameScene` と `Title`（どちらも Stable）だけ。2 周目も使える。Error・例外・Assert は 0 |
| AC16 | 成立 | 消す名前 30 個は 0 件、残る member は §6.9 と過不足なし、`TransitionTo` の呼び手は 1 か所、変種と環境変数の切替は 0 件。P20 は赤 |
| AC17 | 成立 | `Switch_TargetRemovedOnTheWay_FailsAtAddToWithoutException` が `Passed`、`docs-audit` は errors 0。文書の読みは発見 C の記録による |

**判断の要る事実**

1. **AC1 の証拠の出所を、途中で変えた。** 条件（共通 214 件の出力が同じ）は変えていない。
   - 判定 C が自分で流したのは、base（`30d5984b`）と段 1（`77a4b2a8`）の同じ 160 件ずつで、差 0。残る 54 件ずつは流していない。214 件の全部は、B の記録（base の 290 件と、段 1 の 159 件 + 55 件）どうしを自分の script で比べて差 0。自分で流した分と B の記録も差 0。
   - B の記録は、前の票で「参考であって判定の証拠ではない」とされていた。owner が 2026-12-28 22:05 頃に「今の判定Cもクソ長くてやって欲しくないんだが」と述べたのを受け、進行役が、残りの run を止めて B の記録を使うと決めた。**owner が、この扱いを例外として個別に承認したのではない。**
   - 段 1 の記録の binary は残っていて、PDB に入った source の hash は 32 file とも `77a4b2a8` と一致した（build はその commit の 4 分前なので、DLL の版の文字列は 1 つ前の commit を指す）。
   - base の記録の binary は残っていない。`30d5984b` に固定した worktree で build し、直接流した事は、B の session の実行の記録で確かめた。binary の中身は確かめられない。
2. **飛行は計 14 本で、owner に伝えていた最大 13 本より 1 本多い。** 比べの前に、base の Player の暖機 1 本を判定 C の判断で足した。初めて起動する Player の遅さが base の値に入ると、head に甘い比べになるためである。
3. **1 回目の head の 1 本目で、F5 が 17 回だった。原因は示せていない。** 2 周目の「止まる」区間の約 1.2 秒の間に、60〜109 ms の frame が続けて出た。セルのロードが終わった約 2 秒後で、その間に Scene の出し入れの記録は無い。無効にはせず、規則どおり `未判定` として比べへ進んだ。その後の head の 7 本では 0 回だった。数えない決まりの暖機 1 本にも 7 回在った（50 ms 以上の frame は 0。どこで出たかは調べていない）。

**飛行（AC14）**

| 値 | 線 | 1 回目の head（4 本） | base（4 本） | head（取り直しの 4 本） | base + 許した差 |
|---|---|---|---|---|---|
| F1（ms） | 0.672 | 0.610 | 0.613 | 0.616 | 0.663 |
| F2（ms） | 3.249 | 2.784 | 2.854 | 2.831 | 3.354 |
| F3（ms） | 11.378 | 3.012 | 3.201 | 3.234 | 11.501 |
| F4（ms） | 14.067 | 4.420 | 4.324 | 4.607 | 14.036 |
| F5（回、合計） | 2 | **17** | 0 | 0 | 2 |

- 1 回目は F5 だけが線を超えて `未判定`。base も同じ機械で build し、base の暖機の後に「base・head・head・base・base・head・head・base」の順で流した。5 つとも線の内。
- 契約の点検（暖機を含む head の 9 本）: 全部完走、終了の code 0、Error・例外 0、失敗の行 0、記録の欠け 0。作ったセル（88 個。暖機は 90 個）は全部 Stable に届き、最後の残りの仕事と、範囲の外に残ったセルは 0。
- ロード中に外れたセルは 0 件で、Player ではこの経路は未確認のまま（§2.4 の決定）。
- 2 つの Player の build は、run の step が `failed`（製品の code の CS8773 の行だけを拾う、前から在る読み）。build は `Success` で、受領書の幅の define は空。どちらも XML の完成の後に Unity が終わらず、見張りが止めた。test の成功の証拠には使っていない。

**費用（`--measure-cost`、中央値 ms、base → head を交互に 3 回。合否に使わない）**

| 形 | base | head |
|---|---|---|
| `limit_fan` | 4.61・4.39・4.42 | 2.97・4.68・4.68 |
| `limit_fan_env` | 5.87・2.28・5.87 | 3.02・6.23・6.23 |
| `limit_chain` | 4.39・2.66・1.31 | 2.51・4.62・4.50 |
| `limit_required_fan` | 0.61・0.62・0.61 | 0.64・0.66・0.66 |
| `limit_required_chain` | 1.16・1.18・1.15 | 1.19・1.17・1.16 |

**誤った実装の patch（25 種とも赤）**

run を取った head は、全部 `e96658df`。扱いは全部 `新規`（前に取った run は無いので `D` も無い）。名前は、断りの無い物は `OneStarMaker.Tests.SceneSystem.` の下。patch なしの対照は、Unity は限定 run、.NET は head の全部の run で、どれも緑。

| patch | 受け入れ条件 | 名指しの test | 結果 |
|---|---|---|---|
| P1 | AC2 | `case:port_exception_does_not_restart` | 赤（同じ段が 2 回始まった） |
| P2 | AC2 | `case:over_limit_continues` | 赤（上限の例外で process ごと終わる） |
| P3 | AC2 | `case:cleanup_waits_for_children`、`abandon-case:intermediate_waits_for_child_end` | 赤 2／2（子が終わる前の後始末） |
| P4 | AC9 | `SceneDirectorCloseOrderTests.HooksReturningOnClosure_StartNothing` | 赤 2／2 |
| P5 | AC6 | `SceneEffectReentryTests.TwoAddsInOneNotice_KeepTheirOwnValues` | 赤 1／1 |
| P6 | AC5 | `SceneGenerationAssetTests.LateReturnOfTheOldCell_DoesNotTouchTheNext(ViewInReturns)` | 赤（同じ test のほかの 3 組は、この誤りに触れず緑） |
| P7 | AC8 | `SceneDirectorContentLoaderTests.FailureAfterTheSceneWasRead_UnloadsItOnce_AndTheNextAddIsReady` | 赤 2／2 |
| P8 | AC8 | `SceneFailureStageTests.FailureThenReleaseFailure_RequestKeepsTheFirst` | 赤 1／1（要求へ渡した後の例外が、期待しないログになる。値の言明へ届く前に落ちる） |
| P9 | AC4 | `SceneLoadingRemovalTests.CellRemovedBeforeReady_SettlesOnceAfterTheStartedStage`、`KernelComparison.KernelComparisonTests.Script` | 赤 3／3、台本は 401 本のうち 42 本が赤 |
| P10 | AC5 | `SceneGenerationAssetTests.ParentRemoval_WaitsForTheLoadingCell_AndNothingStaysBorrowed`、`OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests.ParentExit_WaitsForLoadingCell` | 赤 2／2 |
| P11 | AC12 | `SceneLoadPeriodTests` | 11 件のうち 8 件が赤（失敗が `RemovedStopped` になる物を含む） |
| P12 | AC12 | `SceneTelemetryOffTests.OffSkipsObservationAcrossOutcomes` | 赤 1／1 |
| P13 | AC11 | `StartupSceneRequestsTests.Add_ScenePreLoadFails_WaitsForTheAncestorItCreated`、`Add_JoinedAncestorPreLoadFails_WaitsAncestorCleanup` | 赤 1／1、4／4 |
| P14 | AC3 | `KernelComparison.KernelComparisonSelfTests.UnfinishedScriptIsNotAnAgreement` | 赤 1／1 |
| P15 | AC2 | `explore:chain_fault`、`explore:chain_plain` | 赤 2／2（`L2` 1 回の pump の規則の適用が 10000 回に達した）。2 段の木の `explore:ondemand_exit_plain`・`explore:single_plain` は、入れた規則に届かず緑（状態数も patch なしと同じ）。この規則が働く「実体を返した後に子の終わりを待つ祖先」は、閉鎖の根でない中間の個体だけで、3 段の木にしか現れない |
| P16 | AC5 | `SceneGenerationAssetTests.LoadStartedAfterTheEnd_NeverReachesTheBackend` | 赤 1／1 |
| P17 | AC6 | `SceneEffectReentryTests.SynchronousReentry_AnswersAtOnceAndSettlesOnce` | 赤 8／8 |
| P18 | AC9 | `SceneDirectorCloseOrderTests.CloseFromInside_FinishesBeforeItReturns` | 赤 3／3 |
| P19 | AC6 | `SceneEffectReentryTests.CancelFromAnotherThread_WithdrawsOnceOnTheMainThread` | 赤 1／1 |
| P20 | AC16 | `OneStarMaker.Tests.Streaming.MajorEventDriverTests.RemovedWhileLoading_IsANormalEnd` | 赤 2／2 |
| P21 | AC5 | `OneStarMaker.Tests.AssetManagement.AssetLoadLifetimeTests.CancelingOneRequest_LeavesTheSharedLoadToTheOther(True)`、`SceneGenerationAssetTests.SharedLoad_OldCellsCancellation_LeavesTheNextCellLoading` | 赤 2／2（前者の `False` の組は、この誤りに触れず緑） |
| P22 | AC5 | `OneStarMaker.Tests.AssetManagement.AssetLoadLifetimeTests.CancelingAfterTheAcquisition_StillDeliversTheHandle` | 赤 1／1 |
| P23 | AC2・AC9 | `case:dispose_with_undelivered_removal`、`case:dispose_in_ready_notice_keeps_ready`、`SceneDirectorCloseOrderTests.CloseInReadyNotice_DisposesBeforeTheWaitersContinue` | 赤 2／2、2／2 |
| P24 | AC5 | `OneStarMaker.Tests.AssetManagement.AssetLoadLifetimeTests.CanceledToken_IsRefusedWhetherOrNotTheAssetIsLoaded`、`AssetManagementCacheTests.Cache_CanceledToken_LeavesTheCachedAssetInPlace` | 赤 2／2、1／1 |
| P25 | AC2 | `case:own_cancel_after_creator_withdrawn`、`case:own_cancel_after_creator_removed`、`case:own_cancel_reaches_joined_child` | 赤 3／3。対照の `case:requested_cancel_is_not_a_failure` は緑 |

- 残った疑い: 上の 3 の原因。AC15 の Play は、この PC に入っていた 2026-11-19 の content で流した（head で build した content ではない）。head で build した content は、飛行が通った。
- 流していない物: 全回帰（証拠の監査の後の全回帰ゲートで流す）。
- 担当・モデル: Claude Opus 5.6。実行と判断を同じ担当が行った。実装・発見 C・独立レビューには関わっていない。B と同じ系列なので、共通の盲点がありうる。

### 全回帰ゲート

- 結論: **通過**。head `0d2b78db6bbe90dd4dbab01969f2f361b559656a`（`e96658df` との差は `.md` だけ）を、固定 checkout で 1 回流した。描画あり・空 filter の全 EditMode。
- 件数: 5,535 件中 5,467 件が `Passed`、failed 0、Inconclusive 0。流れなかった 68 件は、全部が明示の指定でだけ動く test（`Explicit`）。XML の root は `Passed`。
- `REGRESSION_WATCH_EXIT` 0、step は `passed`・`exitCode` 0・`failure` なし。
- 終わり方: **既知の終了 stall で、見張りが止めた。** XML の完成（14:29:54Z）の後に Unity が終わらず、約 2 分半後に、この run の Unity だけを止めた。止める前の thread は 1 本。`stopConfirmed` と `runnerExitedAfterStop` は真。`flow.md` の「既知の終了 stall で止めた run は通過にできる」を当てた。
- 所要: Unity の process で 42 分。計時の attempt ID は `0df0e8ff-9b31-4600-8360-853d492dc2a8`（`measured`、履歴へ保存済み）。
- 流した担当: 進行役（製品の実装にも、レビューと判定にも関わっていない）。前後で checkout の HEAD は同じで、clean だった。
- 証拠: 取得案内 `scene-kernel-k2c-close-1.md`（独立レビューと証拠の監査の全文も同じ包みに在る）。

### 外部実装レビュー

- 1 回目: 読んだ head `041c928565066d0a3b1ee547de077e80f4874934`、届いた時刻 2026-12-28T09:17Z。静的な読みで、test は流していない。

| # | 所見 | 採否 | 対応 |
|---|---|---|---|
| X1（P1） | 進捗の通知から閉鎖すると、破棄済みの Scene で PreLoad が始まる（I4・AC9）。`PreLoadCompleted` の後の通知も出る | 採る（阻害） | 直した。test で再現した |
| X2（P2） | 先頭の asset の要求だけ、backend の呼び出しの中の取消を取りこぼす（D23） | 採る（阻害） | 直した。test で再現した |

X1 と同じ形を探し、`SearchUIView` の中の閉鎖を見つけて一緒に直した。修正と、流し直した範囲の判断は §6.11。

- 2 回目: 読んだ head `ceac5f079701cadaffffb4caa86e155e394dfad4`、届いた時刻 2026-12-28T09:30Z。1 回目からの差分だけの静的な読み。X1・X2 は解消済みで、追加の阻害の指摘は無い。`k2a-wide` を流し直す必要が無い事も同じ読みだった。

## 8. Phase C'

- 状態: 独立レビュー 完了（1 巡目。阻害 1 件は下の F7）、証拠の監査 完了（2 巡で PASS）。

### 独立レビュー（1 巡目）

- 読んだ head: `5cbe85b3f30054319dfb63ea3cad83063654a23e`（base `30d5984b` からの完全な差分）。静的な読みで、test は流していない。
- 担当・モデル: Codex CLI の `gpt-5.6-luna`（effort high）、OpenAI。新しい session を 2 本に分けた（製品の code / 検査・道具・文書）。Phase A・B と別の系列で、どちらの session もこの計画と実装に関わっていない。
- blind の充足: repo の外に作った入力（凍結した計画、owner の追加、§6、完全な差分、head と base の tree、工程の規則）だけを渡した。`docs/handoff/`、§7・§8、PR、発見 C と外部レビューの所見は入れていない。
- 製品の code の担当: 阻害の指摘なし。閉鎖の後に始まる段、二重の破棄、世代の混ざり、祖先の待ち、再入、消した `SceneDirector` の責務の移り先を追って、破れは見つからなかった。工程の規則の 1 file は文字が化けて、blocker の基準のほかは読めていない。`SceneKernelHost.ReasonOf` が `NotChildOfParent` と `Abandoned` に公開の理由を割り当てず例外を投げる点は、公開の経路から届く順を組めず「確かめられない」とした。
- 検査・道具・文書の担当: 阻害 1 件（N7 の test の期待を変えた）、後続の入力 1 件（台本の README の本数が古い）。P1〜P25 のどれにも、赤になる経路が在ると読んだ。確かめられない疑い 2 件: `DirectorDriver` が同じ名前の旧い世代と次の世代を取り違える順、`DisposeDirector` が自分で投げた取消のログの欠落を隠す順。どちらも、今の台本で起きる順は示されていない。
- 見られなかった範囲: 実機の frame の順、Unity の unload の失敗の形、Player の stripping、描画。

### 所見の突き合わせ（進行役）

発見 C と独立レビューの所見を、両方が書かれた後に突き合わせた。重なったのは N7 の 1 件だけだった。

| # | 元 | 採否 | 直し方 |
|---|---|---|---|
| F1 | C1 | 採る | 文書を事実に合わせる。閉鎖で `ct` も取り消す形にはしない: 今の振る舞いは base と同じで、変えると §2.2 に無い契約の変更になる。`05-scene.md` と `SceneKernelHost.Close` の comment を直す。`SceneKernel.BeginDispose` の comment は、中核の検査の入力なので今は変えない（呼び手が閉鎖の token を取り消す事を指す文としては正しい）。次に中核へ触るスライスへ、§6.2 の 4 と一緒に送る |
| F2 | C2 | 採る | 2 つの通知を、base と同じく、必須と逐次の子孫の PreLoad が終わった後（実体のロードの段の始め）へ戻す。必須の子を持つ対象で順を見る test を足す。X1 で直した、通知の中の閉鎖の動きを保つ。`SceneLoadProgress.cs` の comment を新しい契約に合わせる |
| F3 | C3 | 採る | 発見 C の書いた形で test に言明を足す |
| F4 | C4 と、一緒に直すとよい語 | 採る | 文と comment だけを直す |
| F5 | 独立レビューの後続の入力 | 採る（文書だけなので今直す） | `KernelComparison/README.md` の台本の本数を、実装（手書き 71 本、生成 330 本）に合わせる |
| F6 | 独立レビューの、確かめられない疑い 2 件（`DirectorDriver.cs`） | 読んで決める | (a) `DisposeDirector` が、期待した取消のログの数を実際の数まで減らす行で、今の台本のログの欠落を隠せるか。(b) `LiveSceneOf` が同じ名前の旧い世代と次の世代を取り違え、台本の不一致を隠せるか。隠せる物は直し、隠せない物は理由を §6.12 に書く |
| F7 | 独立レビューの阻害、発見 C の §6.2 の 1 | owner が承認（2026-12-28T09:53Z） | 凍結した「期待を変えない」からのずれなので、凍結の後の例外承認が要る。進行役の推奨は承認（元の場面の 0 回は、承認済みの Δ5 の帰結）。記録は §2.6 の「A3 後の例外承認」 |

採らない物: `ReasonOf` の例外は、到達しない値を黙って別の理由に写すより良いので残す。

### 証拠の監査（1 巡目）

- 対象: head `e96658df`。結論は「阻害あり」（AC14・AC1 の 2 件）。ほかの 15 の AC は、生の値から数え直して成り立つと読んだ。値の食い違いの指摘は無い。
- 担当・モデル: Codex CLI の `gpt-5.6-luna`（effort high）、OpenAI。新しい session で、Phase A〜C に関わっていない。
- blind の充足: 監査用の包みを展開した写し、head の tree、工程の規則、`5cbe85b3` 以降の差分だけを渡した。所見の混入が無い事を、起動の前に検索で確かめた。包みを固定した後に進行役が足した物は 1 つ: base と中核の検査の入力が同じ commit（`fe403178`）を CI が流した log 11 件。
- 見られなかった範囲: 限定 run の raw の出力に head の SHA が無い、AC15 の Play の content の出所が raw の記録に無い、`ac16.txt` の 1 行の文字化け。

| # | 指摘 | 進行役の確認と扱い |
|---|---|---|
| A1（AC14） | 比べの base の飛行の記録の `commit` が head を指すので、base の Player だと示せない。build の step は 2 つとも `failed` | 解消できる。`commit` の欄は測定の道具の checkout で（`reference-flight.ps1:178`）、Player の出所ではない。飛行の記録の `content.revision` は base の build の id と一致し、飛ばした Player の `GameAssembly.dll` はその build の物と同じ bytes。その build の `OneStarMaker.Runtime.dll` には、head で消した `SceneDemandPolicy` が在り、head で足した `SceneKernelHost` が無い（head の build は逆）。build の間の checkout は `30d5984b`（reflog の 20:42:38〜20:58:13）。step の `failed` は、両側に同じく在る CS8773 の行だけを拾う物で、log は 2 つとも `Build Finished, Result: Success.` |
| A2（AC1） | 共通 214 件のうち 54 件ずつが実装の担当の記録で、独立した証拠でなく、方式の変更を owner が承認していない | 規則の上で正しい。変更の前の側は、CI の log が 290 件とも記録と差 0 なので、独立した証拠になった。残るのは段 1（`77a4b2a8`）の側の 54 件だけで、流し直すか（約 25 分）、owner の例外承認を得るかのどちらかだった。**owner が、流し直さずに記録で代える例外を承認した（2026-12-28T13:43Z）。** 値と条件（214 件の出力が同じ）は変えていない |

### 証拠の監査（2 巡目）

- 結論: **PASS**。A1 と A2 は、どちらも解消した。担当は 1 巡目と同じ `gpt-5.6-luna` の新しい session。渡した物は、1 巡目の答え、2 件の決定記録、base の Player の出所の記録。
- 自分で確かめた値: base の飛行 5 本の build の id・`content.revision`・manifest の digest の一致、CI の 290 件と記録の差 0、共通 214 件の差 0。
- 残る危険: 段 1 の側の 54 件の記録そのものが誤っている場合。owner の承認の範囲の内と読んだ。
- 判定 C と監査の所見の突き合わせ: 食い違う結論は無い。未解決の阻害は無い。

## 9. Phase D

- 保存と引渡し: 判定 C の入力の包みと、全回帰・レビュー・監査の包みを、どちらも Artifact Storage に固定し、別 process の fetch で hash を照合した。Evidence の日次清掃 job の `schedule status` は `passed`。
- 残す知見の移し先: Architecture §05・§12・§21、`STREAMING_CURRENT_SPEC.md`、program §9 の「K2c の結果と残る判断」、`STREAMING_S9_PROGRAM.md`、2 つの README。
- この版の後の commit で、この HANDOFF を削除する。
