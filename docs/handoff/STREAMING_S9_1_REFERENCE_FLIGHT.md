# S-9-1 参照フライトと初回観測

## 0. メタデータ

- type: slice。status: A3 統合ドラフト。revision: 0、未凍結。
- branch: `codex/streaming-s9-1`。implementation base: `19d345c6af5f8d872486e20dd0c1b5d2dc931784`。implementation head: 未固定。
- A3 凍結記録: 未凍結。owner: root。created: 2026-12-01。expires: 2027-01-31 または置換 revision。
- risk: high（実経路、Scene の寿命、実行時の操作）。harvest: `STREAMING_S9_PROGRAM.md`、`docs/streaming/STREAMING_CURRENT_SPEC.md` §6 と Architecture §21 §9。
- Phase A snapshot / Phase B result / evidence / C' blind bundle: 未生成。引継ぎ票: 未作成。

## 1. 目的と対象外

- 目的: SampleGame の再実行できる参照フライトを Editor で行い、OSM の既存の記録だけでロードと Streaming の診断の問いにどこまで答えられるか、根拠と欠けている理由を明らかにする。
- 利用者: OSM を使うゲームの開発者、OSM の開発者、SampleGame の実証担当。
- 対象外: 新しい Framework 計測・診断 API、性能の合否や Player の値、重い payload の一般化、観測機構の完成、ロードや距離政策の変更。Player 実行の合否は S-9-6。
- 現況: program §3 は静的照合であり実 Controller の計測値は無い。候補は `ISceneVolumeQuery` の `SceneResource.Volume`、距離判定は中心の XZ 距離。格子中心の推測は正本でない。LoadRadius 375、UnloadRadius 550、最大 Add 2、Tick 0.2 秒。`GetResidentCellIdentities` は Stable を再照合するため HUD の費用を含めて記録する。
- Title の開始ボタンは `TitleScene` の Title→Home を呼び、Home の Stable は `SceneFlow.EnterInGame` を呼ぶ。下記の限定疎通を 1 回行った。Harness による全自動の開始から証拠保存までは未確認。
- 2026-12-01 の静的照合: base の Spring Cell 54 asset は座標 54 件が重複なくあり、保存された中心は各行 z = 125, 375, 625, 875, 1125, 1375、各列 x = 125〜2125（間隔 250）。54 件すべてに対応 Environment asset とその子 GUID があり、Environment の保存体積は親の保存体積に含まれた。Season の子参照 57 件は Cell 54 と非候補の Event / Atmosphere / Lighting 3 件。`SceneVolumeRecalculator` は候補でない子を親へ合併し、`SceneDirector.TryGetSceneVolume` は保存された `Volume` を読む。これだけでは実行時の候補集合が一致する証明ではない。
- 同日の Editor 6000.6.9f1 読取: 54 Cell が候補フラグあり、y=4 の 9 件の中心 z は 1125。`(4,2)` は Environment / Lighting / VFX / Events、`(5,2)` は Environment / Lighting を子に持ち、それ以外は Environment 1 件。全 Cell で空でない非候補の直接子の保存体積が親の保存体積に含まれた。値は source asset の読み取りであり、まだ実 Play の候補集合の観測ではない。
- Play As の `spring-planner-whitebox` を空の開始 Scene から起動した予備確認では、Play 要求は受理され、起動と `ProfilerSummary` は出たが Title は載らなかった。source Play As の空 Scene を Title の成立経路とみなさない。
- directory の `VerifyAsync(spring-planner-whitebox, interactive: false)` は 5 秒の eval timeout 後も処理が継続し、終端に `PlayRequested at EnterPlaymode` を返した。Play 中、`UICommon` の `start-button` に `NavigationSubmitEvent` を送ると InGameSession と `Spring_Cell_0_4` は Stable、rig は `(125,28,1125)`、入力 ON だった。これは 1 回の疎通であり、Player の保証ではない。rig の入力を OFF にし公開 `Teleport` で `(125,28,1700)` へ移した約 20 秒後、y=4 の 9 件は `IsSceneLoaded` false、y=5 の 0 と 1 は Stable。単一点であって pending の不在や全経路の証明ではない。終了後の rolling log は SceneLoad 10、SceneUnload 6、ProfilerSummary を含み、Error / Critical 0。原ログの固定・取得状態は次項。
- 再起動後の追加疎通: installed `spring-planner-whitebox` の Built Play と Title submit で rig が spawn に到達。Editor の一時 callback から入力を OFF にし北側へ移した後、経過時間で毎 update `Teleport` する 42m/s の位置列を 12.029 秒再生した。1 秒ごとの 13 点は rig と Session Focus が一致し、x=125.294→629、z=1700、完了時入力は ON に戻った。終了時の一点で y=4 は `IsSceneLoaded` 0 件、y=5 の 1 と 2 が Stable。別の一時購読では移動に伴う `SceneEvent` 18 件（phase の値を含む）と終了印を取得した。Editor callback の短い予備実験であり、実装予定の runtime 再生器や全往復、全 Tick、Player の検証ではない。非秘密の原記録は同一 PC 向け Evidence としてローカル固定し、別担当が fetch と 5 ファイルの閲覧を確認済み（未昇格）。取得案内は既存の Evidence 引渡し先に記録した。これは凍結済み Phase A snapshot ではない。
- 既存 `osm.scenes` の疎通: 2026-12-01、固定 base の DebugStudio / CLI を Release build し、ローカル `--listen` と Built Play を接続。Title で管理中 2 件、Start 後の InGame で管理中 13 件の `id` / `state` / `pendingUnload` と `capturedFrame` を CLI が返した。`pendingUnload` は管理集合内の行だけであり、集合外の pending が無い証拠ではない。InGame の原出力はローカル固定済み（未昇格）。送信側 fetch は成功、別 session の取得確認はシェル操作の拒否で未完了。Title 側は応答のみの観察で raw 保存していない。
- 2026-12-01 の helper スパイク: 既存 Harness で起動した試作 wrapper が WPF を所有して終了要求を受け、正常時と body 例外時に WPF の signal・exit 0 と helper の終了を確認。ただし wrapper の異常死後の子の寿命は基盤が保証せず、一般的な成功証拠とはしない。隔離した Harness copy に case 所有 helper の窓へ終了要求を送る試作を加え、実 DebugStudio の直接起動・終了で signal、exit 0、forced false を確認。所有外 PID は拒否した。起動直後に例外を注入すると窓が未生成で要求は false、期限後に forced true・exit -1 となり case は失敗した。Unity 未接続の CLI `ping` は exit 1（未接続）で、WPF 起動と Runtime 接続は別。試作は本番実装ではなく、同一 PC の非秘密原記録と試作はローカル固定済み（未昇格）、別担当 fetch・閲覧は未確認。
- 同スパイクの偽時計: 既存 `Read-ScenarioEditorEval` と `Wait-ScenarioEditorEval` に 30 秒を指定し CLI 応答を仮想 31 秒後に返すと、両方が正常値を返した。単独の `TimeoutMs` は厳密な応答期限ではない。実 Editor の timeout の再現ではない。
- 北側の参照区間案は z=1700、x=125〜2125 の直線。保存中心に対し y=4 との最短 XZ 距離は 575 > UnloadRadius 550 > LoadRadius 375（余裕 25）、y=5 とは 325。z=1550 では y=4 は desired の外だが retain 内に残るため採らない。開始点への移動は計測区間に含めない案。経路は AC2 の未凍結案として指定し、実際の Focus、遷移、残留と区間開始は正式 run で確認する。昇格禁止解除は人間の凍結判断まで保留する。通常スポーンは `(0,4)` なので、初期ロード自体に y=4 が入る。
- `ResidentCellIdentities` は Stable だけを返す。空になった観測だけでは in-flight や未完了の unload が消えたとは証明できない。測定開始は y=4 の loaded が 0 かつ 0_5 Stable の境界とし、初期 unload の進行は許す。管理集合外・pending 不在の保証にはしない。
- 記録の静的調査: `SceneLoad` / `SceneUnload` span は合流や cancel・保留等で作られない経路がある。phase ごとの `SceneEvent.ElapsedMs` は別の公開 Observable で、rolling telemetry に自動保存されず、要求 ID を持たない。Stable の StateChanged と Added に同じ phase 時間があるので二重加算しない。span と phase は別の時計を使う。`ProfilerSummary` は約 1 秒の平均で個々の frame の値ではない。rolling log は非同期で、終了前にファイルが見えるだけで drain や欠落ゼロを証明できない。`producerSequence` は filter と他の log でも欠番になる。根拠は `SceneDirector.Loading.cs` / `SceneDirector.Unloading.cs` / `SceneEvent.cs`、`ProfilerTelemetryEmitter.cs`、`JsonFileTelemetrySink.cs`。
- 同一 PC・同一 Windows user の別担当からの静的調査を補助に使用（正式 A2 ではない）。前回の Editor は終了要求後も残存し、PID・親・作成時刻を照合の上で強制停止した。自然終了の証拠ではない。2 回目はページング領域不足で中断し、横断再生は確認できなかった。再起動後に task と作業ツリーを確認した。
- 再生の選択肢: `PlayerScene` が WorldReady 後に再生を所有し unload 時に止める。`FlyController.Teleport` と入力 OFF による位置列は可能性があるが、連続物理移動ではなく時刻・補間・Focus サンプリングを定義する必要がある。もう一つは `FlyController` 内に排他的な自動操縦を設け物理更新の速度所有を一本化する案。入力 OFF では `FixedUpdate` が速度をゼロにし、ON ではキーボードと F1〜F4 が競合する。いずれも実機未確認。Harness は起動・監視・証拠の役で、Editor と Player に共通の経路 code の代わりにはならない。
- A0 だけを読んだ代替案（目的レビュー担当の続行、未採否）: 北側の複数地点へ Teleport し各地点で状態を待つ案。入力競合を避けやすいが、連続横断中の挙動を代表しない。T-07 の Editor 横断と参照フライトの目的をこれだけで満たすかは未判断。候補の位置列再生・物理速度制御と比較する。
- UC と入力: 実証担当は scenario を起動する。run ID は機械が重複しない値を発行し、対象 commit は clean checkout の HEAD から機械が読む。判定 C は受け取った GO 候補 SHA と記録を照合し、違えば実行しない。明示的な指定は再現・固定のための任意入力で、通常操作に内部状態や期待値を手入力しない。出力先は Harness の既定で機械が決め、内容・経路・速度・実行回数は本書の宣言から決める。ゲーム開発者は問い別の表と根拠を読むだけ。Phase C は利用する installed revision を選んだ記録と取得可能性を証拠に残し、別途判断した content の値を入力しない。

| 利用操作 | 利用者が選ぶもの・時点 | 機械が決めるもの・根拠 |
|---|---|---|
| 参照 run を開始 | 開発者が実行時に開始する。判定用の固定 head は引継ぎ票に従う | 通常は clean HEAD と自動発行 ID。`Installed` は既定、経路・速度・出力先は本書と Harness の宣言 |
| 判定用の新しい content で実行 | C の実行担当が最終証拠で `Verify` を指定する | 宣言から build / install、実際の revision / digest を記録 |
| 結果を読む | 開発者が実行を選ぶ | 問い別表と原記録への参照を提示。値・欠測は記録から導く |

`-RunId` / `-Commit` は再現のために任意指定できるが、通常操作では不要。判定 C は外部から引き継いだ SHA と自動検出 HEAD を照合して同一の場合だけ進む。選択操作は参照 run の開始と高コスト証拠の使い分けを行うため必要。

## 2. 意思決定と受け入れ境界（A1 案、未凍結）

- 問い: 既存記録で program §4 の L1〜L5、S1〜S5 のどこまでを読めるか。
- 不変条件 I1: 通常のロード・Streaming 政策、Focus の供給元、Scene の所有・寿命を差し替えない。検討経路は Title→Home→InGame、`PlayerScene`→`IInGameSessionServices.Flight`→`SessionWorldStreamingDriver`→`WorldStreamingController`→SceneDirector、終了・取消。未確認の経路: 実装前の再生器の中断・破棄。I2: 観測の欠如と実行・回収の失敗を混同せず、既存 record から導けない因果や要求別対応を観測事実としない。破りうる経路は購読開始前、保存失敗、filter、同一 identity 再要求と未完了の処理。
- 成立条件: 固定条件の Editor 実経路を往復再生し、区間の開始・移動・終了と既存記録の生の証拠・manifest を残す。L1〜L5 と S1〜S5 の各問いに、読めた／一部／読めない、記録の位置、条件と理由を記す。記録がないことを処理がなかった根拠にしない。
- AC1（I1）: `spring-planner-whitebox` の検証済み content から Title を起動し、submit、InGameSession の WorldReady、Player の入力 ON と spawn を確認してから開始する。Installed mode は既存 installed revision の Built 入口、Verify mode は build → install の one-play ledger 入口を使う。両方に BuiltRoute を要求せず、共通の Title の `GetContentLoadRecord` で revision・digest と、その manifest の Title entry の実効表現を照合する。global の primary 表現は別に記録する（base では primary は Whitebox、Title entry は Full）。失敗・未到達なら実行失敗で、表の「未提供」にしない。Editor 側の起動と Player 共通の runtime 経路再生の責任を分ける。
- AC2（I1）: 参照区間は `(125,28,1700)`→`(2125,28,1700)`→出発点、42m/s、1 往復。初期 spawn から出発点へ移す区間は参照区間に入れない。実際の時刻・位置の標本と開始／方向転換／終了を保存する。毎 update の位置指定は衝突を伴う物理飛行ではないと明記する。実際の Focus と位置が食い違う、途中消失・中断・上限到達なら完走扱いにしない。出発点への移動後、y=4 の loaded が 0 かつ `Spring_Cell_0_5` Stable を最大 120 秒待つ。初期移動時の未完了 unload は `IsSceneLoaded` false でも残り得るので、購読を移動前に始める。開始境界は unload 完了ではなく進行中の初期 unload を許す。境界を跨ぐ可能性があり、同一 identity の再要求等で一意に対応付けられない event は帰属不能として残す。往路移動後は折返し点に静止し、往路開始以降に購読した `Spring_Cell_0_5` の Removed と現在の `Spring_Cell_8_5` Stable を確認してから復路の移動時計を新たに開始する。復路終点でも静止し、復路開始以降に購読した `Spring_Cell_8_5` の Removed と現在の `Spring_Cell_0_5` Stable を確認する。Removed は各脚の移動中に受け取ったものも有効で、該当脚の開始時に対象 Cell が Stable だったことを必須とする。脚ごとの event 記録は開始時に新しく区別し、古い脚の Removed を再利用しない。各端点の収束待ちは 120 秒、出発点の初期収束後から終点取得完了までの移動・待機は 480 秒を上限とし、初期収束と Verify の build 待ちは含めない。timeout・driver fault・記録を失った場合は run 失敗。`IsRunning` だけでは例外で止まったループを識別できず、in-flight 0 の証明にも使わない。
- 診断取得の待ち合わせ: 始点・折返し・終点の各収束後、runtime は位置を固定し、その run ID と地点を含む取得待ち状態を公開する。Harness は一致する状態を確認し、resident / owner と `osm.scenes` の取得・保存が全て成功した後に同じ run ID・地点で解放する。古い解放や重複は次の地点に使えない。取得失敗・不一致・各地点 30 秒の期限切れは run 失敗で、移動を再開しない。runtime は待機開始時から monotonic な期限を持ち、期限後の解放は受理しない。Harness も同じ地点待機を観測してからの残時間を各呼出しに渡し、呼出し後の実時刻も検査して期限を超えた成功応答を採用しない。送信結果が不明なら再送せず、run ID・地点ごとの消費済み状態を読む。状態を期限内に確認できなければ失敗とする。既存の eval 呼出しは 1 回が 60 秒までかかるため、30 秒で必ず処理全体が戻るとは主張しない。終点も取得完了を待ってから完了とする。出発点の待ち合わせも 480 秒の上限に含む。各移動時計は実際の解放時に開始する。静止中でも streaming 状態が変化し得るため、各写しの時刻を別々に記録し同時点の原子的 snapshot と主張しない。正常・失敗・期限切れ・古い解放の検査を追加する。
- AC3（I1）: 北側の測定区間で得られる Focus の x は 125〜2125、z は 1700、記録した標本に少なくとも始点・中間・終点・復路を含む。Game の active driver の `Controller.Candidates` を開始時に読み、identity と体積を固定して全件を記録する。経路式と実際の y=4 候補中心の XZ から独立に最短距離を計算し 375m 超とする。予備確認の asset 中心では最短 575m。基準の 54 件と異なっても無条件に拒否せず、候補の由来と y=4 の判別を確認して上の距離を再検算し、参照実験の条件変更を manifest に残す。判別不能、読み取り不能、距離不成立、または途中で driver が差し替われば失敗とし、経路を勝手にずらさない。通常 spawn が y=4 を最初に要求することは別区間として残す。標本は全 Tick の記録ではなく、全 Tick の Focus 一致を観測済みとは主張しない。
- AC4（I1）: 通常は再生機能が起動せず、二重開始を拒む。WorldReady 後に `FlyController` の一括取得操作で入力を占有し、進行中の F1〜F4 Teleport がある間は再生を拒む。取得の成功と入力 OFF は同じ main-thread の同期操作とし、その後は新規 debug Teleport を受けない。正常完了・利用者中断・再生や capture の例外では、rig が有効かつ Scene unload が始まっていなければ元の入力値を返す。PlayerScene の unload / rig 破棄時は入力を ON に戻さない。unload と例外が重なれば unload を優先する。購読と操作は全経路で解除し、破棄済み rig に触れない。開始直前に debug Teleport が保留中の反例、取得直後の入力、失敗注入後の入力値と token、中断・unload をテストする。端点より前の event、古い脚の event、脚の開始時に Stable でない Cell も検査する。
- AC5（I2）: 必須取得物は scene event、実位置と Focus の標本、active 候補、`osm.scenes`、resident / 指定 owner の写し、rolling log、run と manifest。scene phase event は既存 Observable を区間購読し、identity/type/state/phaseMs/UTC をそのまま保存する。start / end、件数と overflow / 書込み失敗を残し、保存できなければ capture 失敗。購読前は欠測。Stable の StateChanged と Added を重複加算しない。始点、折返し・復路終点の収束後に、既存の `osm.scenes` の CLI 応答、`IInGameSessionServices.ResidentCellIdentities` と `IAssetDiagnostics.GetOwnedAssets`（`App`、`Manual`、`Scene(Spring_Cell_0_5)`、`Scene(Spring_Cell_8_5)`）を写し、その時刻と owner を記録する。resident を取得する同じ main-thread の同期操作で Focus と driver identity を組にし、固定候補中心・UnloadRadius と照合できる点観測とする。別時刻の `osm.scenes` や resident を結合せず、全経路の retain 外 resident 数の観測とはしない。`osm.scenes` は管理集合の瞬間の写しで、pending は管理集合内の行だけ。既知 owner のキーは全 owner・参照回数・token / session の残数を表さない。診断 API が得られない場合は必須取得失敗として理由を明記し、空集合と取り違えない。既存 rolling log は run 前後の各世代の有無・長さ・offset、session ID と UTC の区間を保存し、Play 停止と Editor process handle の signal・自然 exit 0 の後にコピーする。切れた JSONL、対象 session の識別不能、収集失敗、強制終了は必須 capture の失敗。logger の failure file は別途回収するが、その不在を欠落 0 の証明としない。欠番は他 log と filter があるので欠落数に換算しない。
- AC5 の Editor 終了未確認は Installed / Verify を問わず失敗として保存し、同じ head で新 RunId の再取得を最大 1 回だけ行う。さらに未達なら owner に返す。強制終了を自然終了に数えない。
- AC6（I2）: manifest は program §5 の軸を記録し、既存値が取れない desired 数等は `未取得` と理由を書く。HUD の resident 再照合を含み、観測・capture の費用も含む。経路・content の選択、初回／再訪、Unity・package・backend・機械・quality・解像度、反復数、Profiler・HUD・観測設定を残す。時間や確保の前後差・一般的な性能の主張は行わない。
- AC7（I2）: program §4 の全 10 問を表に載せ、各欄に根拠となる記録の identity / 時刻と該当箇所、答えの範囲、欠落・対応付け不能の理由を記す。表は scenario が凍結された規則から生成する製品成果であり、判定 C / C' 開始前に原記録と一緒に固定する。記録から言える観測値と定義上の未提供・対応不能を区別し、必要値の全てが一意に読める時だけ「読めた」、一部なら「一部」、根拠が得られなければ「読めない」とする。必須 capture の失敗は表の分類ではなく run 失敗。判定 C と C' は同じ成果と原記録を独立に評価し、判定 C が書いた所見・結論を C' へ混ぜない。例: summary の 1 秒平均を frame 度数と呼ばず、span と phase の時計を足して全要求の確定的な所要にしない。想定と異なる結果でも根拠があれば正直に記録する。
- 表の判定入力: L1 は SceneLoad span と phase event、L2 は個別要求の結末、L3 は管理集合・各 owner・token / session、L4 は frame 度数と個別値、L5 は Level・Off 費用・欠落。S1 は候補分類、S2 は desired→発行→Stable、S3 は backlog・stale・取消、S4 は Tick の時間・確保・照会、S5 は retain 外 resident。入力の意味は program §4 が正。scenario は各入力について観測の範囲と原記録の参照を示し、未知の値や識別不能の相関を埋めない。L3 の `osm.scenes` は Editor 限定の点観測として根拠にし、集合外 pending まで見たとは扱わない。Level・限定 owner の写し・平均 frame 等、一部の入力だけが取得できた問いは「一部」以下とする。表の生成規則は fake record を使い、必要項目が全てある／一部欠ける／全て欠ける／capture 自体が失敗した場合を個別に検査する。
- 後続: S-9-2 政策の費用と guard、S-9-4a〜4c 観測機構、S-9-5 負荷と寿命、S-9-6 Player、S-9-7 評価。program §5 の payload 変更後の再測定を維持する。
- 分割検討: 経路再生と記録回収は独立に失敗するが、いずれもこの問いの観測に必要で、Player や新しい観測 API の検証を混ぜない。短い移動と event 購読の経路がそれぞれ疎通したため、現時点の案は同一 slice。A2 が別々の成立やコストから反証できる。
- 判定定義: GO は AC1〜AC7 と必須検証を全て満たし、問いに致命的な反証がない場合。NO-GO は実行・必須 capture の欠落、回収失敗、受入条件未達または契約違反。正常に取得した記録では答えられない問いがあることは、この問いの有効な結果であり NO-GO にしない。停止規則: 最低条件未達を GO としない。A3 後の例外承認・決定記録: なし。
- 制約: Game→Framework のみ、asmdef 追加は設計判断、SceneState 順序を変更しない。Unity 側変更 C# は `#nullable enable`、`record` 禁止。Unity Object の偽 null を守る。Editor / Runtime を混ぜず、テストに sleep / delay を使わない。Scene や asset は Editor 経由。Player の絶対値を Editor から判定しない。
- 未決: 本物の runtime 再生器・全行程の検証、SceneEvent adapter の停止と出力、独立した evidence の取得と受渡し、最終改稿について影響する A2 観点の独立再レビュー、人間による指摘の採否と凍結。実行時候補が asset と同じことは正式 run で確認する。昇格禁止の解除は、経路の範囲とこの確認の扱いについて A3 で裁定されるまで宣言しない。

## 3. 責務マップ

- `PlayerScene/ReferenceFlightPath.cs` 新規、概算 80〜120 行。区間ごとの経過時間から往路・復路の位置を求める純粋な計算と区間境界。Unity I/O・ログ・scene 管理を持たない。折返しの収束待ちでは位置を保持し、復路開始時に区間時計を 0 から始める。時間は引数で渡し、始点・折返し・終点と bounds を単体テストする。`SampleGame.InGame` 内部で完結する。
- `PlayerScene/ReferenceFlight.cs` 新規、概算 150〜250 行。opt-in の 1 回の再生、入力の占有と返却、時間・実位置・Focus の標本を所有する。`PlayerScene` の寿命で cancel / dispose、rig の破棄時は偽 null を確認する。`FlyController` の明示的な取得・返却と公開 `Teleport` を使う。Frame ごとに monotonic な経過時間から目標位置を決め、完了後は最終位置を明示する。物理速度を表明せず、標本に実際の `IInGameSessionServices.FocusWorldPosition` を残す。active 候補は下記の Game 内の読取口から取得し、ポリシーの置換・強制 Add はしない。純粋計算、ready 前・二重開始、cancel・例外・途中 unload、入力復元はテストする。
- `PlayerScene/ReferenceFlightCapture.cs` 新規、概算 100〜180 行。既存 `SceneDirector.OnSceneEvent` の値を購読して区間内の bounded な記録へ写す。開始・停止、記録数、overflow、保存成功／失敗を示し、未取得区間を明記する。イベント上限は 16,384 件、位置は 0.1 秒間隔と各境界で標本を取り、欠測・最大間隔と上限超過を明示する。標本は全 Tick を代表するとしない。寿命は 1 run、`ReferenceFlight` が所有して `finally` で購読解除し、正常終了なら開始側が取得するまで固定結果を保持する。unload や crash 等で結果に届かなければ Harness はその事実を capture／実行失敗として保存し、診断結果に使わない。途中停止で詳細の受渡しが必ず成功すると約束しない。保存 I/O は Harness が行い、固定結果をページ単位（最大 128 件）で読み、総数・順序・重複・欠落を照合してから成功とする。取得前に結果が消えた場合も失敗。observer に例外が起きても成功と扱わない。テストは duplicate・上限・終了後・例外・購読解除・unload と結果取得の競合を含む。必要な場合の telemetry は既存 rolling log を使い、新たな Framework API を追加しない。
- `PlayerScene.cs` 現在 181 行（空行除く）、概算 +30〜60 行。明示 opt-in の再生開始と状態を公開する SampleGame 専用の薄い入口。WorldReady 後だけ受付、同時二重開始を拒み、`OnPreUnLoadedImpl` で cancel。自身が既に持つ `SceneController` を既存公開 `SceneDirector` に確認して渡し、保護された `Assets` を既存 `IAssetDiagnostics` に cast して限定 owner の写しを渡す。どちらも所有を越える参照を保存しない。通常 Play では開始しない。新規公開は Game 内の検証入口に限り、Framework 公開 API と asmdef 参照は増やさない。
- `FlyController.cs` 現在 216 行（空行除く）、概算 +30〜50 行。既存 debug Teleport が pending かを開始から finally まで保持し、再生側の取得を同期的に拒否する。取得後は入力を OFF にして新たな debug 操作を遮断し、所有する token と元値を返す。finally は自分の操作を解除し、解放・cancel の時は token を照合する。unload 時は input OFF を優先する。テストでは debug Teleport の 1 frame 待ちの途中で再生開始を試み、両操作が同時に rig を所有しないことを検証する。
- `SessionSeasonController.cs`（675 行、概算 +10〜20 行）/ `InGameSessionScene.cs`（181 行、概算 +15〜25 行）/ 新規 Game 内部 interface（概算 30〜50 行）: 現在の active `SessionWorldStreamingDriver.Controller.Candidates` と driver の同一性を InGameSession 経由で参照する限定された読取口を追加する。単件 `ISceneVolumeQuery` を 54 回呼ぶだけでは追加候補を見逃すため使わない。driver 作成後に受け取り、driver 停止・Season の切替・破棄で無効にする。経路の間は毎標本で同一性を比較し、未生成や差替えは失敗にする。候補は読み出して独立 copy へ固定し、Tick と scene の所有を変えない。Game 側だけ、asmdef 参照の追加はしない。候補追加・欠落・volume 差・途中切替のテストを置く。675 行の controller は既に警報を超えているが、追加は driver 所有者が参照を返す最小の窓だけであり、再生・集計の判断を置かないためここでは分割しない。新たな独立責務が必要なら A に戻す。
- `tools/s9-1-reference-flight.ps1` 新規、概算 300〜450 行。既存 Harness scenario に Editor 起動、Built Play、Title submit、状態待ちと保存を宣言する。各状態変更は公開 `Send-ScenarioEditor` で 1 回ずつ送り、応答が不明でも再送せず公開 `Read-ScenarioEditor` / `Wait-ScenarioEditor` で対象 PID と消費済み状態を確認する。開始と 3 地点の解放は別々の送信であり、run ID・地点と状態が一致する時だけ受理する。固定済み capture のページは副作用のない読む eval で offset と件数を指定し、応答を再読できる。これらの入口は SampleGame の `PlayerScene` に置き、新規 Framework command は作らない。既存 DebugStudio WPF の `--listen` を scenario 所有 helper として起動し、CLI の `send --command osm.scenes --payload '{}'` を始点・折返し・終点で呼び、`success=true message=captured` と原応答を保存する。既存 listener に相乗りせず、必要な localhost port が使用中なら止めて報告し、他人の process を停止しない。build 済み DebugStudio / CLI が無い場合は別途 .NET Release build を準備する。Editor と helper の終了は基盤が確認する。正常・失敗・timeout と原出力を区別し、Game の計算・政策は持たない。`-RunId` と `-Commit` は任意で、省略時は自動発行と clean HEAD を使い、記録と入力検証は省かない。`-DryRun` を提供する。実結果、session で切った rolling log、scene event、実位置、manifest を同一 run の証拠へ保存する。
- helper は WPF を基盤が直接所有し、window への終了要求を所有 case の helper に限る汎用 Harness 公開口の追加案を採る。基盤の保持 handle に要求し、PID の再取得や driver での process 管理は行わない。case 終端の基盤が signal・exit code・forced を記録して確認し、終了未確認なら既存規則で checkout を隔離する。正常・例外・timeout で終了要求を試み、窓がまだ無く要求できない場合も失敗を記録し、期限後の強制終了を成功にしない。終了要求の失敗は元の例外を上書きせず、両方を残す。所有外拒否、ready 前、終了済み、要求失敗、timeout と隔離は偽 process で検査する。試作は実 DebugStudio で正常・早期例外を確認したが、本番 API・checkout 使用 case・全異常経路の実証ではない。WPF 起動と Runtime 接続を分け、Runtime 接続後に期限付き CLI `debugsocket.ping` を試す。使用した DebugStudio / CLI の build 元 commit、実行ファイルの path と digest を manifest に残す。Editor の自然終了条件と helper 終了判定は別。
- `tools/Harness/S91RecordTable.psm1` と `tools/Harness/tests/S91RecordTable.Tests.ps1` 新規、計 200〜350 行。入力 record の存在・欠測理由と原位置を AC7 に従い表へ写す決定的な変換と、その fake record による独立の期待の検査。実際の記録や phase 間の対応を捏造しない。出力は審査対象の製品成果であり C の照合 script ではない。互換性・欠落・取込み失敗を分ける。
- `SampleGame.Tests/Streaming/ReferenceFlight*Tests.cs` 新規、概算 200〜350 行。時間注入・fake 操作口で経路と停止・購読の境界を検査する。既存 `FlyControllerTeleportTests` と責務を重複させず、実 rig の継続移動は Editor 検証に委ねる。
- 新しい Runtime 型は `SampleGame.InGame` の Player の近傍に置き、入力制御の所有者と寿命を PlayerScene に合わせる。Harness の起動・ファイル I/O と Runtime の経路・購読は別の変更理由なので分離する。既存の `SessionSeasonController` の行数警報は上記の通り判断し、それ以外の新たな警報が出た場合は A に戻して判断する。

## 4. 実装計画

1. 明示開始の Game 入口と純粋な経路、取消・入力返却を作る。Game の公開 `SceneDirector` / `FlyController` を使い、距離政策と要求の実装を置換しない。
2. 既存 `SceneEvent` の区間 adapter と run の識別・取得状態を加える。結果は観測した値そのものとし、要求と span の独自の完全対応を生成しない。
3. Harness scenario に起動・待機・終了・証拠保存と、原記録から AC7 の規則に従う問い別表の生成を加える。正常・中断・収集失敗を区別する。表は審査前の成果として原記録と同じ run で固定し、C の判断や指摘を含めない。
4. 方針比較: 別地点への瞬間移動だけは T-07 の横断中を代表しない。`FlyController` に速度制御モードを追加する案は通常操作の物理・入力責務に変更を広げる。今回の問いは Focus の横断時に既存の記録を読むことであり、位置列はその用途を狭く満たす。ただし物理的な飛行・衝突の代表としない。予備の Editor callback は経路の一部だけを確かめたもので runtime 実装の検証ではない。
5. B から A へ戻す: 実行時の候補の由来や y=4 を判別できない、距離が不成立、または driver の同一性を追えない場合。候補や体積が予備観測と異なるだけなら AC3 の再検算と manifest 記録で扱う。ほかに Framework 公開面・asmdef・所有権の変更が要る、Game の開始や終了にこの配置で届かない、既存 record を回収できず問いを満たすには新たな意味の計測が必要、または変更のため異なる停止・受入境界が必要になった場合は A に戻す。

## 5. テストとレビュー計画

- 単体: 時間注入で往復区間の開始・折返し・終点・端数・中断を検査。実装から独立した期待は距離 2,000m、42m/s、移動は片道 2,000/42 秒で、端点の待機時間は含めない。ready 前／二重開始、入力の元値の復元、rig 破棄、Scene unload、capture 失敗・overflow・解除後のイベント非受理を個別に検査する。購読アダプタは偽イベント発行源で元の欄と順序の保存を検査し、新しい計測値を作らない。
- 差し戻し中の起点: `pwsh tools/run-tests.ps1 -Filter 'SampleGame.Tests.Streaming.ReferenceFlight'`。変更範囲に応じ `SampleGame.Tests.Streaming.FlyControllerTeleportTests` も追加。filter が新 test を選ぶことは XML の実行名で確認し、0 件は未実行。判定必須は新規 test を含む `pwsh tools/run-tests.ps1` の全 EditMode、`pwsh tools/Harness/tests/S91RecordTable.Tests.ps1 -ResultPath TestResults/s91-record-table.json`、下記の操作証拠。offline test は生成器と test を同じ fixture の正解に合わせるだけにせず、各問いの必要入力と独立した期待を program §4 から用意する。全 EditMode 除外はなし。Editor を閉じ、Harness README の既知 native stall の停止規則を先に読む。
- 操作経路: AI 実行担当が同一 PC・Unity 6000.6.9f1・Windows の Harness scenario で `pwsh tools/s9-1-reference-flight.ps1` を実行する（既定 `Installed`）。判定 C は引継ぎ SHA と自動検出 HEAD を照合、異なれば実行しない。scenario は自分の checkout と process だけを扱う。候補選択は `PlayEntryCandidates.Select` の既存規則を使う。記録された選択の有効時刻と install 時刻の新しい方で降順、同時は revision の ordinal 順に検証し、`ValidateInstalled` と宣言・target の一致に初めて通るものを使う。選択記録が無効なら既存の warning を残し install 時刻順。候補が無ければ拒否する。installed revision が実装 head と同じ source から生成されたと推測しない。空 Scene→Built→Title submit→WorldReady→1 run の開始→完了→Play と Editor の終了を状態で確認。ログと `driver.jsonl`、scene event、時刻・位置、manifest、問い別表を `Save-ScenarioArtifact` に保存する。待ちの時間上限、run ID、PID、timeout と終了の未確認を原記録に残す。対象 head と installed revision の由来・選択表現を記録する。動作確認は B の完了 head、判定 C は GO 候補 head。B の観測を判定 C の成功証拠に使わない。
- 高コスト証拠: 最終の新規 content 生成を含む `pwsh tools/s9-1-reference-flight.ps1 -Mode Verify` の Editor 参照フライト 1 run。判定 C と暫定 C' がそれ以外を確認した同一 head で、C の実行担当が scenario を実行する。宣言 `spring-planner-whitebox` の build → install → Play と、上記の全往復・原記録・manifest・終了確認を取る。期待は AC1〜AC7 と上記の距離・時間であり、実装側が書いた成功値ではなく program と SceneResource の実 volume、および記録した実位置から判定する。時間の実測は特性値で性能の合否ではない。予備確認はこの高コスト証拠ではない。終了 stall 等で終了を確認できない run はそのまま失敗として保存し、同じ head で新しい RunId の再取得を最大 1 回だけ行う。さらに未達なら判定 C 未完了として owner に返す。原因調査は Harness README の停止規則に従い、強制終了を自然終了として扱わない。高コスト evidence を追加した固定 bundle で最終 C / C' を行う。
- 判定 C の照合 script: なし。判定者は独立した期待の導出と原記録・固定テスト結果を直接照合し、実装の自己申告だけでは合格にしない。機械向け baseline や照合 script を作る必要が生じれば、方式と合成 fixture を A1 に追加して A2・A3 をやり直す。
- Evidence: Phase A 固定版、B result、C の生ログと XML、scenario 原記録・取得した元ログ・表・manifest を既存 Artifact Storage の規則で固定し、C と C' に同一 head の取得案内を渡す。C' 用は C 所見を除く。取得側が実際に fetch・内容閲覧できるまで引渡し完了としない。人間による目視判定はなし。
- 事前疎通: Built Play、Title submit、WorldReady 後の 12 秒の位置再生、SceneEvent 購読・保存、DebugStudio CLI の `osm.scenes` の点観測を確認した。未実装の runtime 再生器、完成した Harness の全往復・終了証拠、Player 起動は未確認。前二者は B 後の動作確認と C で実施し、経路が不成立なら基盤不備・契約変更を分類して A に戻す。Player 起動は S-9-6。Editor の同期操作 timeout は同じ送信を再実行せず、別の終端記録で判定する。
- 機械検査: `pwsh tools/docs-audit.ps1` と変更対象に応じた `pwsh tools/contract-audit.ps1`、scenario の `-DryRun` と関連する offline 検査。既存 test の実行名・件数と未実行を記録する。
- A0/A1 主担当: Codex / OpenAI。C' 用の候補として本 Phase の plan を読んでいない xAI 系を留保する。ただし今回の `cursor-agent` 読取専用 mode では shell が拒否され、入力の hash 自己照合ができなかった。C' の開始に必要な独立した取得・照合を実行できる経路は未成立で、凍結前に owner が代替担当・手順を裁定する。これを監査成立と扱わない。

### 5.1 A2 と A3

- 目的レビュー: A1 の目的・利用者の原文だけ、UTF-8/LF/末尾改行なしの SHA-256 `a78ce7d5b11df8ee3d67ea36b5e74caaafb4ed4a146004460302663c13bba2c3`。新規の独立 subagent、Codex / OpenAI（基盤から正確なモデル名は提示されていない）。根拠・不足の区別と収集失敗の扱いは採用。不要な手入力の指摘は採用し、run ID は自動発行・commit は clean HEAD から取得、必要なら明示固定できる案に変更。新規 Framework 計測・UI は対象外。目的・利用者は変更していない。
- 固定 A2 入力: base `19d345c6af5f8d872486e20dd0c1b5d2dc931784`、同じ時点の HANDOFF copy SHA-256 `25186d5df1e5557fd8c48fa35fe45fe664a0ed7f22e46e20da9bc38e68d8f352`。両担当は detached checkout の clean と copy hash を確認した。
- アーキテクチャゲート: GPT-6.1 Terra / OpenAI。P1「非同期 debug Teleport が入力を再有効化」採用し、pending 検出・排他的取得・中断のテストを追加。P1「実候補は単件 volume query から列挙できない」採用し、Game の active driver の候補と同一性を公開せずに渡す案に変更。P2「unload と結果取得の競合」採用し、正常時の固定結果と、失われた場合は取得失敗という判定を明記。改稿再レビューで候補差異時の停止と例外時の入力復元に矛盾・曖昧さが残ったため採用し訂正。次の固定 copy `042beabe1c70faa70a3fd7e4f8587dc68a0699684aeeef60fcc489632410e01e` の再確認では、この観点の新たな阻害指摘なし。実装・実機は未検証。
- 受入・証拠: GPT-6.2 Astra / OpenAI。P1 3 件（Built / Verify の入口違い、driver 停止、診断不能と capture 失敗の混同）と P2 4 件（表の作者と盲検、初期 unload の境界、rolling log の固定、往復の timeout）を採用し、§2・§5 に反映。改稿再レビューで残った候補差異・Title 表現・境界を跨ぐ event・例外時の入力・既存 `osm.scenes` の記載を採用し訂正。上の次の固定 copy の最終再確認は利用上限により未実施。新規 GPT 担当の追加起動は行わず、別系列のレビューで確認する。
- 異なる系列の A2: Claude Opus 5.5 / Anthropic、固定 base と copy `042beabe1c70faa70a3fd7e4f8587dc68a0699684aeeef60fcc489632410e01e` の HEAD・clean・hash を本人が確認。既知の終了 stall は自然終了の証拠にしない規則を維持し、同 head・新 RunId の再取得を最大 1 回とする点を採用。折返しの収束待ちと区間時計、UC ごとの入力表、Installed 選択規則と Mode、表生成の offline test、必須取得物の列挙を採用し反映。再確認 copy `088be097348ff935fa923dc0357faa4ed01030c9b310a0a76f79e3656c4676b6` では上記 5 点のうち終了 stall の適用範囲だけが残り、追加した `osm.scenes` の折返し同期・helper 終了・ready と版記録の不足も指摘された。採用して §2・§5 に反映したが、この最終改稿の独立再確認は未実施。原ログや将来の実装の成立はこの A2 では未検証。
- Grok 4.7 / xAI の A2 は shell が拒否され、clean と copy hash を担当自身が照合できず、指示どおり本文を読む前に中断した。正式レビューに数えない。
- A0 だけの代替案（目的レビューの前任、同系列）: 地点単位の Teleport は再現しやすいが横断中を代表しないため、連続した位置列の限定的な実証を採用。物理的な飛行は主張しない。
- 追加レビューとスパイク: PR #233 の外部再レビューは Harness 公開関数、helper の所有と終了、S5 の点観測を指摘。主担当は上記の試作を行い、公開 wrapper、応答期限後の拒否、基盤が直接所有する helper の小さな汎用終了要求口、Focus / resident の同期取得を統合案として追記した。30 秒で呼出しが戻る保証や試作のみでの全異常経路の成立は主張しない。既存 owner 裁定の昇格禁止解除は、全 Cell の原証拠の取得・閲覧確認後に裁定し、実行時候補の条件とは分ける。追加した Harness 公開口と受入条件は影響する A2 観点の独立再レビューを要する。人間の採否・凍結は未実施。
- A3 統合: Codex / OpenAI が上記をドラフトへ反映。外部計画レビュー（cursor[bot]、PR #233）は端点 event を脚の途中から数えること、状態変更・ページ取得の媒体、開始時 unload の境界、未決表記の不整合を指摘。主担当は採用して改稿し、昇格禁止の扱いは人間の凍結判断まで保留した。端点と通信の変更は受入条件・寿命に影響するため A2 観点の独立再レビューが必要。これと人間の採否・凍結は未実施。外部担当はローカル原証拠を取得しておらず、実機の証拠評価ではない。

## 6. Phase B 実装結果

未着手。動作確認: 未実施。

## 7. Phase C

未着手

## 8. Phase C'

未着手

## 9. Phase D

未着手。
