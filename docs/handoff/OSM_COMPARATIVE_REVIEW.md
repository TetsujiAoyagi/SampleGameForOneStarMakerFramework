# OSM 再評価 — 画面を閉じた後、次の画面は安全に動くか

**OSM の強みは、Scene を閉じるときに UI・資産・更新をどの順で片付けるかを、ゲーム側から追えることにある。今いちばん先に直したいのは、取得した資産を二度返せることと、更新の途中で実行順が変わることだ。** 前者は他の所有者の資産を無効にし、後者は同じフレームの処理を二度進める。どちらも Scene の寿命を判断する中核を入れ替えても残る。

部分的な作業環境でコンテンツを差し替える経路は、Windows Player と別 PC からの Editor Play でそれぞれ動いている。次に価値があるのは、別の開発者が機能を一つ足し、取得の遅れや退場演出の例外があっても実体の解放に成功すれば、**既存の機能に手を入れず、同名の画面をもう一度使えるか**を示すことだ。

[現在地](#1-現在地) · [外部比較](#2-外部比較) · [構造とアーキテクチャ](#3-構造とアーキテクチャ) · [コードの指摘](#4-コードの指摘) · [テストの評価](#5-テストの評価) · [推奨する順序](#6-推奨する順序)

## 0. 調査の範囲

- type: research
- owner: root（依頼者）
- created: 2026-12-23
- expires: 2027-02-28 または採否の確定時。期限に owner が更新か廃止を判断する。
- harvest to: 採る項目だけを担当領域の A0 に送る。Scene・検証・観測は §6 の既存 program に接続する。確定した製品契約は各変更時に Architecture と現状仕様へ反映し、採否を整理後にこの調査記録を削除する。
- status: 評価と提案。優先順、実装、保証範囲の変更は未承認。本書のマージは着手の指示を意味しない。
- 評価対象は [develop の `86be49c9`](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/tree/86be49c9664f449b3e9977cbd10fdeef3e7bb2e8)（Unity 6000.6.9f1）。行番号と集計はこの版のもの。未マージの PR は関連作業としてのみ扱う。
- [目標の五つの問い](../GOALS_AND_STRENGTHS.md)を、要求の競合、処理の失敗、担当者の交代という条件から検討した。ソースとテストは経路を選んだレビュー。**今回の再現**は .NET 8 で実コードの一部を動かした結果、**静読**は分岐から導いた予測、**既存実測**はリンク先にある過去の実行記録を指す。Unity、実機、比較先の製品は今回起動していない。

## 1. 現在地

| 問い | 評価 | どこまで確かめられるか |
|---|---|---|
| 入れ子の寿命を誰が閉じるか | Scene の契約は強い。末端の後始末に穴がある | 要求を取り下げる人と個体を撤去する人を分け、同名の新旧を区別できる。資産・UI の登録が古い個体と一緒に消えるかは別に検査が要る。 |
| いつ使えるか | 実装の区別が案内に届いていない | `Stable` の通知、`OnStabled` の成功、個体の利用可否は異なる。必須の子が親の準備完了を待つと親子で待ち合う。 |
| 依存の向きを強制できるか | assembly 間は強い。実行時の参照先は人に依存する | Game から Framework への向きと InGame・OutGame の分離を確認。Scene の名前で誰を引くかは型検査を通る。 |
| 一部だけ持って作業できるか | 実験から製品の入口まで進んだ | Player の上書きと LAN 供給は別々の条件で実証。遅い先読みの待ち時間、スクリプトの変更が反映される範囲、複数人の反復費用に注意。 |
| 観測は本体に影響しないか | 例外の隔離には根拠がある。費用の上限は未確定 | 観測先の例外と本体の例外を区別できる。同期書き込みの遅延、Player のフレーム時間、メモリは別の問い。 |

### 前の評価から変わった判断

[前回の構造評価 #282](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/282) は `d6c991a4` で Scene 操作の完了を契約にする案を挙げた。現在は [IScenes](../../unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/IScenes.cs) と [ISceneInstance](../../unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/ISceneInstance.cs) がある。今の問いは「撤去が終わった時、別の台帳に何が残ってよいか」へ進んだ。Runtime の一括分割を急がない点には同意する。§4 の二つの再現はどちらも一つの assembly 内で起きる。

以前の「別の機械」「実データ」「検証の再現性」への懸念も、同じ結論のままにはできない。

- **既存実測**　[Content Directory 実測記録](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md) の 174、242–250、540–560 行。部分 checkout、遊べる Windows Player への上書き、別 PC からの Editor Play の記録がある。Player で Title の UXML は変わったが、後で追加したスクリプトの field は反映されず、エラーログも出なかった。「読めた」「変更が反映された」を別に示す必要がある。現行の [PlayerInputFiles](../../unity/Assets/SampleGame/DependOnAll/Editor/Build/PlayerInputFiles.cs) 25–46 行は設定や package などの指定入力を集める。[保存後の差分を止めるテスト](../../unity/Assets/SampleGame/Tests/Editor/Build/PlayerOverlayLaunchTests.cs) 159–173 行もある。この検査は任意の C# 変更が既存 Player に反映された保証を与えない。
- **既存実測**　同じ記録の 544–547 行。空の cache での入口は LAN 6,923 ms、手元 6,892 ms という各一例。差を回線の費用とは推定できない。一方、接続ごとに 32,768 bytes/秒に絞った時、同じ単位の先読みを待つ要求の `queueMs` は 14,666 と 173,132。後続が受け取った転送量はどちらも 0 bytes だった。転送量だけを改善指標にすると、この待ちを見落とす。先読みを切った対照が要る。
- **既存実測**　[Streaming 現状仕様 §6](../streaming/STREAMING_CURRENT_SPEC.md) に模型の同期 Tick の時間と、Editor Play の観測がある。大きなゲームでのフレーム予算と第三者による機能追加の成否は、この調査で確認できていない。

## 2. 外部比較

同じ故障や変更をどこで引き受けるかを比べた。講演は公開された範囲、OSS は参照した版・文書に限る。実行速度の横比較や、資料に載っていない機能の有無は判定しない。

| 原典と比較する状況 | 相手の設計・実績 | OSM での判断 |
|---|---|---|
| [Navigathena 2.0 の screen lifecycle](https://github.com/mackysoft/Navigathena#screen-lifecycle) — 表示の途中で失敗 | 画面ごとに callback を直列化し、部分的な起動失敗では入力を無効にしてから片付ける。画面と Unity の実体を adapter で接続する。 | 画面だけの利用者にはこの説明の単位が分かりやすい。OSM では並存する親子や世界のセルを残し、入力・登録・表示を誰が戻すかを UI 側で閉じる（§4 D）。 |
| [VContainer の additive scene](https://vcontainer.hadashikick.jp/scoping/generate-child-via-scene) — 子が親のサービスを要する | 読み込み前に親の `LifetimeScope` を指定できる。 | 親を決めることと親のサービスが使える時刻には別の保証が要る。まず必須の子と要求時の子を分けて案内する。DI コンテナ導入は配線の重複を測ってから再検討する。 |
| [YooAsset の ProviderBase（yoo3）](https://github.com/tuyoogame/YooAsset/blob/yoo3/Assets/YooAsset/Runtime/ResourceManager/Providers/ProviderBase.cs) と [Addressables のメモリ管理](https://docs.unity3d.com/Packages/com.unity.addressables@1.21/manual/MemoryManagement.html) — 同じ資産を二人が使う | 前者は生成した handle 自体を保持して解放に受け取る。後者は明示した load と release の対応、参照数と実メモリ解放の違いを説明する。 | OSM の自動回収は有用。取得一回ごとに、誰が先に返しても二重に減らない設計を借りる。実メモリと registry の状態は分けて検査する（§4 A）。 |
| [Bevy ECS の Commands](https://docs.rs/bevy_ecs/latest/bevy_ecs/system/struct.Commands.html) — 走査中に構造を変える | 構造変更をキューに入れ、`ApplyDeferred` で順に反映する。 | OSM も反映点を持つ。キューの外で起きる層の新設・整列まで対象にする。ECS への移植は不要（§4 B）。 |
| [O3DE Asset Processor](https://docs.o3de.org/docs/user-guide/assets/asset-processor/) — 編集したものだけを届ける | source、処理 job、生成物の依存を追い、接続した端末もホストの cache を読める。 | OSM の選択 build と固定した base はオフラインで同じ入力を選び直しやすい。借りたいのは「どの入力が変わったので作り直すのか」を編集者に返す部分。 |
| [Guerrilla の GDC 2023 講演概要](https://gdcvault.com/play/1028848/Scaling-Tools-for-Millions-of) — 大量の資産を扱う | Decima は全体のメタデータをメモリに置き、実体を一つのサーバーから供給する。 | OSM では部分 checkout と配布単位の選択が前提。全体を知る索引の費用と選んだ実体の転送・待ちを分けて測る。サーバー運用の前提まで持ち込まない。 |
| [QualiArts の CEDEC 2025 公開スライド 15・20](https://speakerdeck.com/qualiarts/mobairugemunokai-fa-wozhi-eruji-pan-nobu-mi-zai-xian-xing-noarukai-fa-rainwoliang-chan-surumi-jue) — 別の開発者が使えるか | プロジェクトで使った UI 機能を基盤に移し、社内のパッケージ配布を整えた経緯がある。 | OSM で汎用化する根拠には、二つ目の利用箇所で変更せずに済んだ契約を使う。公開 API 数を増やす前に別担当の変更差分を取る。 |
| [Unity Open Project #1](https://github.com/UnityTechnologies/open-project-1) — 初参加の開発者はどこから入るか | 貢献の入口から作業候補、参加手順、コードと Scene 階層の規約を辿れる。 | OSM では §6 の一機能を例に、編集対象と最初の検査を一続きに案内し、判断に迷った場所を記録する。 |
| [Unity Megacity Metro](https://github.com/Unity-Technologies/megacity-metro) と [Profile Analyzer の解説](https://unity.com/how-to/optimize-your-game-unity-profile-analyzer) — 負荷時にどこで待つか | 前者は ECS のストリーミングと描画をゲーム内で組み合わせる。後者は複数フレームの marker を集計し、異なる記録を比較できる。 | 同じ経路を模型、実 Scene、描画あり Player で辿り、遅いフレームを OSM の要求と照合する。候補数を他作品のプレイヤー数に換算する根拠はない。 |
| [Unity の AccessibilityHierarchy](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Accessibility.AccessibilityHierarchy.html) — ボタンが読み上げられるか | 読み上げと操作に使う階層を API で表す。 | [UIAccessibilityText](../../unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/UIAccessibilityText.cs) は名前・ヒントを View の寿命に合わせるが、支援機能への登録は行わない。[Button の候補](UI_ACCESSIBILITY_BUTTON_PILOT.md) は保留中。再開時は名前の取得に加え、OS 上での操作と撤去後のフォーカスを確かめる。 |
| [Riot Games の SREcon 2024 スライド 26・34・36](https://www.usenix.org/system/files/srecon24emea_slides-moreira.pdf) — 観測量をどう抑えるか | サービス運用で、エラーを優先する trace の抽出と、値の種類が増え続ける指標の制限を導入。 | OSM の Summary には集計、Verbose には個体の識別を残す。途中の欠落で因果が切れるため、詳細を行ごとに間引く方式は避け、記録区間と欠番を明示する。 |
| [Factorio 開発ブログ #60](https://www.factorio.com/blog/post/fff-60) と [CEDEC 2025 開発者テスト講演の登壇者解説](https://www.nowsprinting.com/entry/2025/07/28/080000) — どこまで一緒に試すか | Factorio は小さなマップに対象を置き更新後の状態を調べる。講演の補足はテスタビリティと保守性、統合テストの粒度を論じる。 | 最小の親子と一つの共有資産で、撤去後も別の利用者が動くか観測する。OSM では許された並行順を固定しすぎないよう、禁止状態と終端を照合する。 |
| [GameCI Test Runner](https://game.ci/docs/github/test-runner/) — 別環境で同じ検査を再現 | EditMode と PlayMode の分離、結果の保存、ライセンス設定を例示する。 | 既存の runner と結果判定を保ち、独立した環境で小さな Unity 検査を再現する。描画・ライセンス・終了確認が必要な範囲は明示する。 |

## 3. 構造とアーキテクチャ

### 依存の境界

[依存図](../../unity/Assets/README.md)と実際の asmdef を照合した。矢印は参照先。主要な経路に絞った。

```text
SampleGame.DependOnAll ─┬→ InGame  ─┬→ Common ─→ Runtime ─→ Foundation
                        ├→ OutGame ─┘
                        └→ Debug ──────────────→ Runtime

Build.Content ─→ Build.Materialization ─→ Build.Selection
      └────────────────┴────────────────→ Runtime
```

- `unity/Assets/{OneStarMaker,SampleGame}` の追跡済み asmdef はテスト込みで 20。各 JSON の `references` のうちこの集合の `name` と一致する辺が 60。本集合の `.asmdef.meta` に一致する GUID 参照は 0。全頂点から辿って循環、Framework → Game、InGame ↔ OutGame の到達経路はいずれも 0。外部 package、asset の参照、実行時の検索はこの集計の外にある。
- [AppInitializer](../../unity/Assets/SampleGame/DependOnAll/AppInitializer.cs) と [GameSceneFactory](../../unity/Assets/SampleGame/DependOnAll/GameSceneFactory.cs) が Game の配線を引き受ける。一方 [TitleScene](../../unity/Assets/SampleGame/OutGame/Title/TitleScene.cs) 100 行や [InGameUI](../../unity/Assets/SampleGame/InGame/InGameSession/InGameUI/InGameUI.cs) 99 行は親を名前で引いて能力を調べる。どちらも親を選ぶ意図は正しいが、[ISceneQuery](../../unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/ISceneQuery.cs) は任意の名前を受ける。「配線点を集約」と「全依存がコンストラクタに出る」は強さが違う。
- [Runtime](../../unity/Assets/OneStarMaker/Scripts/Runtime/OneStarMaker.Runtime.asmdef) の下には 337 個の C# ファイルがあり、Scene、UI、資産、起動の参照方向をこの一つの asmdef では強制できない。分割の候補は、**Unity を外しても同じ問いに答えられる範囲**から選ぶ。たとえば [SceneKernel の .NET project](../../tools/SceneKernelOfflineTests/SceneKernelOfflineTests.csproj) は実ソースを直接取り込めている。一方 [Content の判定](../../tools/ContentResolutionOfflineTests/ContentResolutionOfflineTests.csproj) と Unity への登録を一緒に切り出せば、純粋な判定にも登録側の依存を持ち込む。先に両者をまたぐ型と呼び出しを記録する。ファイル数から分割数を決めない。

### ソースの保守性

対象版の追跡済み C# は `OneStarMaker/Scripts` が 538 ファイル、`OneStarMaker/Tests` が 311 ファイル。後者は補助コードや生成した台本も含むため、比率を網羅率には使えない。製品側で `#nullable enable` の記述がない 36 ファイルのうち 33 が Foundation の UpdateSystem に集まる。[contract-audit](../../tools/contract-audit.ps1) の検査 1 は差分が対象なので、文書だけの検査が通っても既存コード全体の対応を意味しない。§4 B・C で触る型から、登録失敗時の値や未発見時の戻り値を型に反映する。残りの一括整備は動作の変更と分ける。

### 本当に守りたい順序

1. **要求と個体**　同名への `Add` が同じ個体に合流しても、取り下げるのは自分の要求。ほかに需要が残れば生成は進む。個体への `Remove` は部分木を閉じ、待ち手の取消後も撤去を続ける。[SceneRequest](../../unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneRequest.cs) と個体の `WhenEnded` に別々の問いを持たせた点がよい。
2. **親子の準備**　[SceneDirector.Loading](../../unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneDirector.Loading.cs) 1539–1590 行では親が `NecessaryAlways` の子を待ち、親の初期化・ロード後処理へ進む。各個体は Stable → サービス公開 → Added → OnStabled → Ready の順。子が自分の hook 内で親の公開を待つと循環する。[§05](../../unity/Assets/Docs/Architecture/05-scene.md) 814 行はこの点を説明するが、359 行は親が先に Stable になると一般化している。後者を直し、必須の子は hook を返した後の継続で待つ例と、親の下に後から追加する子の例を並べたい。[SceneInstanceContractTests](../../unity/Assets/OneStarMaker/Tests/Scene/SceneInstanceContractTests.cs) 27–75 行が Added 時点で要求が未完了の例になる。
3. **撤去と独立性**　[Streaming backend](../../unity/Assets/OneStarMaker/Scripts/Runtime/Streaming/SceneDirectorStreamingBackend.cs) 117–141 行は同名でも親個体を照合する。[更新可否の判定](../../unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneDirector.Operations.cs) 100–122 行は解放失敗で隔離された終端済み個体を除く。一方、終端前の個体に撤去の所有者がいるか Stable 以外なら、別の Scene の新規 Element も起動を待つ。他に遷移がなく撤去も始まっていなければ、OnStabled の完了待ちだけでは止めない。既に動く Element の停止とは違う。全体で揃える利点と、別の枝の待ち時間を測ってから、起動を枝ごとに分ける必要を判断する。
4. **資産の受け渡し**　[ContentDirectorySession](../../unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/ContentDirectorySession.cs) 568–606 行は native 完了を一人が観測する。通知前に生存数を増やし、取消が先なら遅れて取れた資産を自分で片付ける。この「どちらか一方だけが引き取る」規則は §4 A の解放側にも適用できる。

### build の識別と再利用

[BuildContentCoordinator](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/BuildContentCoordinator.cs) 45–71、104–120 行は作業領域を使い回す一方、成果物には時刻と GUID で毎回別の名前を付ける。build 前後の入力の照合は別に行う。[SourceClosurePublishTests](../../unity/Assets/OneStarMaker/Tests/Editor/Build/SourceClosurePublishTests.cs) 99–109 行は、依存先の `.meta` だけを書き換えた場合にも成功ディレクトリを残さず、公開を拒むことを検査している。この防御は維持したい。

同じ入力かを知りたい時に build 名だけを比べることはできない。再利用を増やすなら、まず入力とビルド条件が同じ二回で、生成物の差とその理由を出す。差を説明できるまで、出力の名前を入力のハッシュに変えるだけで同じ生成物と扱うのは危険だ。

### Scene 中核の移行判断

[Scene program の K2b](SCENE_SYSTEM_PROGRAM.md) 539–586 行は、現行 Director と置換候補を分けて読む必要がある。既存実測で配線のテストは 457 件中 456 件通過した。内訳は台本数の検査 1 件と台本 456 本で、台本の全観測一致は 454 本。両方が同じ箇所で止まった 1 本もテストは通っている。旧入口の相手選択に誤りが残り、判断は未判定だった。

同じ記録で候補は 1,024 往復後に 1,025 個体を保持し、64 往復の所要が 38 ms から 142 ms へ伸びた。Editor・偽の I/O の値。現行製品の漏れと読めば修正対象を間違える。**支持する順序は、終了個体の保持と費用を先に確かめ、次いで利用者の保証を比較すること**。[#326](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/326) と重なる。進める条件は、合意した規模内での費用と、同じ個体・世代への作用、別の枝の進行、回収後の再入が両立すること。

## 4. コードの指摘

A〜C では .NET 8 上で台帳と更新処理を動かし、F では設定の受理を確認した。D・E と F の後続動作は静読で、確認方法を併記する。パスの起点は [OSM](../../unity/Assets/OneStarMaker/)。優先順は §6 にまとめた。

### A. Scene の回収が App の資産まで消す

**今回の再現**　[AssetRegistry](../../unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Internal/AssetRegistry.cs) 57–61、72–151、195–217 行。同じキー K を App と Scene("Title") が各 1 回取得する。Scene の分だけ明示解放してから、自動回収を行った。

| 操作 | 保持する所有者 | 参照数 | K が台帳にあるか |
|---|---|---:|---|
| 両者が取得 | App、Title | 2 | ある |
| Title の分を明示解放 | App | 1 | ある |
| 続けて Title を自動回収 | App が古い項目に残る | 0 | 消えた |
| 対照として最初から明示解放を省き、自動回収だけを実行 | App | 1 | ある |

**原因**　明示解放時に逆引き `_sceneOwned` に K が残る。自動回収が同じ所有者をもう一度外し、`Owners.Remove` の失敗を無視して減算する。[AssetManagement](../../unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.cs) 269–303、398–416、469–485 行では参照数 0 で App の handle も無効になり、cache の有無で格納か backend 返却に進む。ここは静読。Unity のメモリが直ちに返るとは言えない。

**契約のねじれ**　[IAssetManagement](../../unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/IAssetManagement.cs) 54 行は Manual 所有での明示解放を説明するが、[AssetOwnerLookupTests](../../unity/Assets/OneStarMaker/Tests/AssetManagement/AssetOwnerLookupTests.cs) 169–210 行は Scene と App の明示解放も要求する。公開側で禁止して済ませると既存の使い方を変える。

**直し方と検出**　同じ owner が二本取れるため、owner の有無だけでは足りない。取得ごとに一度だけ消費できる登録を発行し、handle と自動回収から同じ登録を閉じる。台帳で Manual の旧取得を解放 → 同じ K を再取得 → 旧取得と同じ引数でもう一度解放すると、新しい項目が消えることも確認した。回帰テストでは cache なしで App が有効、backend 返却 0 回、最後の解放で 1 回を検査する。同じ owner の二本、旧 handle の再解放、Bind の自動回収も順を反転させて試す。

### B. 登録の途中で同じフレームを二度進める

**今回の再現**　[UpdateCoordinator](../../unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/World/UpdateCoordinator.cs) 60–83、115–151、316–356 行。層 A（順序 10）の要素が一度だけ、新しい層 B に一要素を登録する。各行は独立した coordinator で activation → Update → LateUpdate を一度ずつ実行した。

| A が登録する時点 | B の順序 | FrameIndex 1 で観測した順 |
|---|---:|---|
| Update | 0 | A.Update → **A.Update** → A.LateUpdate |
| LateUpdate | 0 | A.Update → A.LateUpdate → **A.LateUpdate** |
| Update | 20 | A.Update → A.LateUpdate |
| Start | 20 | 同じ activation 内で B も Start し、A・B ともに Update と LateUpdate を実行 |

**原因**　[UpdateSystemRuntime.RegisterElement](../../unity/Assets/OneStarMaker/Scripts/Runtime/UpdateSystem/Api/UpdateSystemRuntime.cs) は coordinator に直行する。要素自体が保留でも、層はその場で追加して整列する。走査中に列が `[A]` から `[B,A]` になるため、次の添字も A を指す。[実行構成変更の説明](../updater/UPDATER_CURRENT_SPEC.md) 164–172 行だけを読むと見落とす。Start 中の後順登録は層ごとの処理開始時点が異なるために起きる。

**直し方と検出**　走査中の層の並びを固定し、新しい層を安全な反映点で可視化する。元の件数だけ保存すると、未実行の別の層を飛ばし得る。activation も対象を全層で先に確定する案がよい。[UpdateCoordinatorTests](../../unity/Assets/OneStarMaker/Tests/UpdateSystem/Core/UpdateCoordinatorTests.cs) 167–192 行の同じ層への登録に、新規の前順・後順、既存の後順、三つ目の層を加える。A と三つ目の層は各段で一度、B の新しい要素は次の activation 後に一度。Start 中の登録については初回を次に揃える提案で、現行挙動が変わる。

### C. 例外で後続の更新と起動要求を失う

**今回の再現**　有効な二層で先の要素が Update 中に投げると、後の層の Update に届かず呼び出し元へ例外が返った。[逐次 backend](../../unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Backends/SequentialUpdateExecutionBackend.cs) 18–36 行と上記テスト 360–401 行は中断と翌フレームの再開を支持する。[常時契約](../../AGENTS.md) の他システムの Tick 継続と衝突する。managed 要素の例外隔離は [#265](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/265) に提案済み。エラーを記録して同フレームの他の要素と構造変更が進むことを確認する。native 処理全体の異常まで同じ扱いに広げない。

**Start は別の問題**　同一層の先頭の Start が投げた場合、[UpdateLayer](../../unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Layers/UpdateLayer.cs) 104–138 行は後続を pending に戻す。今回、残り 1 件を確認し、明示的に再度 activation すると後続が動いた。テスト 338–357 行も再度呼ぶ。

**開始できなかった要素の登録も残る。** 同じ再現で Start が投げた A に対し、`UnregisterElement(A)` は false、`ApplyStructuralChanges()` は 0、`TryGetHandle(A, out ...)` は true だった。A は既に層から外れているため、coordinator 237–262 行で解除成功にならず、[登録表](../../unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Elements/UpdateElementRegistry.cs) の辞書が参照を持ち続ける。[Adapter](../../unity/Assets/OneStarMaker/Scripts/Runtime/UpdateSystem/Adapters/UpdateBehaviourAdapter.cs) の OnDestroy もこの経路を使う。対照として handle の `RequestUnregister` と反映を行うと検索は false になった。Start 失敗の出口で、他の利用先がない要素を登録表からも外し、後続だけを再起動するテストを足す。

**静読**　[Host](../../unity/Assets/OneStarMaker/Scripts/Runtime/UpdateSystem/Hosting/UpdateSystemHost.cs) 49–69 行は起動要求を先に消費し、[Driver](../../unity/Assets/OneStarMaker/Scripts/Runtime/UpdateSystem/Hosting/UpdaterDriver.cs) 33–38 行は失敗時に再要求しない。新しい登録、Added、再接続が無ければ次フレームに残りを起動する契機がない。失敗を通知したまま残件の再要求を保証し、[SceneUpdateActivationGateTests](../../unity/Assets/OneStarMaker/Tests/Scene/SceneUpdateActivationGateTests.cs) の `RunDriverFrame` と同じ条件で、追加通知なしの次フレームに後続だけが一度始まるか試す。この helper は Driver の順序を複製しているため、Driver 自体を直す場合は製品と共通の処理をテストから呼ぶ。

### D. ViewOut が失敗しても旧画面の登録を残さない

**静読**　[UICommon](../../unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/UICommon.cs) 208–255、323–352、393–409、504–515 行。uGUI も Toolkit も `await view.ViewOut()` の後に、背面の入力を遮る Blocker と登録を消す。例外ならそこに届かない。[Director の撤去](../../unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneDirector.Unloading.cs) 415–416 行と [例外処理](../../unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneDirector.TreeClosure.cs) 687–701 行は記録して次へ進む。Toolkit の Blocker は Root の兄弟なので、[View 自身の破棄](../../unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/UIToolkitView.cs) 196–211 行で Root を外しても残り得る。次の同名画面で先に古い登録が見つかる危険もある。

[SceneRemovalFailureTests](../../unity/Assets/OneStarMaker/Tests/Scene/SceneRemovalFailureTests.cs) 130–193 行は既に C3 の ViewOut を失敗させ、ログ、子の終端、親の再生成を検査している。C3 は 630–644 行で ViewOut だけを上書きし、[既定の Normal](../../unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/UIView.cs) なので Blocker は元々ない。まず同じ UICommon で同名の子を再表示し、取得した View が新個体と一致するか確認する。次に Modal で失敗前の Blocker の存在、失敗後の消滅、背面への入力復帰を調べる。[Toolkit のテスト](../../unity/Assets/OneStarMaker/Tests/UISystem/UICommonUIToolkitTests.cs) にも同じ観点を加える。取得済みの node を使い、元の例外を保持しつつ UICommon の片付けを必ず実行する。K2b の O9 は候補の ViewIn 失敗で、今回の入口は現行の ViewOut 失敗である。

### E. 読み込み中の所有者消滅と、終了通知の失敗

**静読**　[通常の Content 経路](../../unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.ContentDirectory.cs) 78–112 行は待機の後に取得を確定する。待っている間に `AssetOwner.Bind(go)` の対象を破棄すると、[通知の取り付け](../../unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.cs) 455–466 行は偽 null を見て戻る。既に失った破棄通知を待つ所有分が残り得る。[既存の保留できる fake](../../unity/Assets/OneStarMaker/Tests/Editor/Build/ContentDirectorySessionTests.cs) 401–431 行で、Bind の取得を保留 → 同じキーの App 要求を gate で待たせる → 対象を破棄 → 成功を返す順を作る。App が先に取得済みなら台帳から即座に返り、この待ちを作れない。無効になった取得分を確定せず、後続の App 分は生かす。所有者一覧と backend の返却回数まで見る。

**静読**　[起動と終了](../../unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs) 358、418、1133–1194 行。Game が初期化時に登録した取消 callback が投げると、[`Cancel()` の例外](https://learn.microsoft.com/en-us/dotnet/api/system.threading.cancellationtokensource.cancel) により同じ呼び出しの後段でサービスや資産を解放できない。[SceneDirector](../../unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneDirector.cs) 359–382 行に通知失敗を記録して続行する先例がある。[起動時のテスト](../../unity/Assets/OneStarMaker/Tests/Bootstrap/BeforeSceneLoadServiceStagingTests.cs) を補い、正常な callback と失敗する callback を並べ、最初の終了直後に登録解除と資産回収を確かめる。再度終了を呼んでからの確認では漏れが隠れる。

### F. 距離の設定から NaN を通さない

**今回の再現**　[StreamingPolicySettings](../../unity/Assets/OneStarMaker/Scripts/Runtime/Streaming/StreamingPolicySettings.cs) 20–42 行は `(100f, float.NaN, 2)` を受理した。**静読**　[Controller](../../unity/Assets/OneStarMaker/Scripts/Runtime/Streaming/WorldStreamingController.cs) 124–194 行では距離 0 のセルがロード対象に入り、保持対象から外れる。即時に撤去が完了し距離も一定なら、次に追加し、再び撤去し得る。サンプルの標準設定で発生したという観測はない。

[独立した期待値計算](../../unity/Assets/OneStarMaker/Tests/Streaming/Benchmark/StreamingBenchmarkOracle.cs) 20–50 行は非有限値を先に拒むため、通常の比較ではこの差を拾えない。[設定テスト](../../unity/Assets/OneStarMaker/Tests/Streaming/StreamingCandidateSetTests.cs) 93–106 行に両半径の NaN を加える。無限大を許す用途が無いかを確認して有限値に制限し、有効な入力ではロード対象が必ず保持対象に含まれることも試す。

## 5. テストの評価

**強いのは失敗を注入した後に別の仕事が進むことまで見るテスト。弱いのは、失敗を起こした層の終了だけで成功と判断できるテストである。**

| 層 | 評価の根拠 | ここからは判断できないこと |
|---|---|---|
| .NET の判定と状態探索 | [SceneKernelOfflineTests](../../tools/SceneKernelOfflineTests/README.md) は再入・取り下げ・見限りを扱う。反例の手順を出し、探索未完了も成功と区別する。 | 製品 Director の配線。台本の一致と利用者の期待の充足も別の判定。 |
| Unity の統合 | [起動の gate](../../unity/Assets/OneStarMaker/Tests/Scene/SceneUpdateActivationGateTests.cs) 54–80 行は解放失敗後に別の仕事を起動できるか調べる。[資産の同時要求](../../unity/Assets/OneStarMaker/Tests/Editor/Build/ContentDirectorySessionTests.cs) は二人が待つまで完了を保留して、実体の返却一回まで見る。 | 手動で次の activation を呼ぶと実際の起動要求の喪失を隠す。二人とも Manual では Scene の回収との競合を通らない。 |
| 観測と性能 | [観測テスト](../../unity/Assets/OneStarMaker/Tests/Streaming/StreamingObservationTests.cs) 59–77 行は Off・Summary・Verbose と例外を投げる sink を通して本体例外の同一性を見る。[送信側](../../unity/Assets/OneStarMaker/Scripts/Foundation/Telemetry/AppTelemetry.cs) 519–534 行は sink ごとに例外を隔離する。 | 同期呼び出しなので遅い sink の時間は残る。[Summary](../../unity/Assets/OneStarMaker/Scripts/Runtime/Streaming/StreamingObservations.cs) 131–140 行は間隔と件数変化の条件がある。記録のない時間を負荷ゼロとは扱えない。 |
| 実際の利用 | Player で上書きを読み、古い digest や別の base を拒否する検査がある。 | 初見の担当者が反映されなかった変更に自力で気付けるか。同じ宣言での複数人の変更・復旧にかかる時間。 |

### 今回動かしたもの

[PR ごとの offline 検査](../../.github/workflows/offline-checks.yml) 80–113 行に沿って、評価対象の checkout で `dotnet run -c Release --project tools/<名前>OfflineTests/<名前>OfflineTests.csproj` を実行した。SceneKernel は末尾に `-- --group <群>` を付けた。実行単位は各 runner の検査で、Unity のテスト数とは合算しない。

| 名前 | 今回の結果 | 確認範囲 |
|---|---|---|
| ContentResolution | 72 / 72 成功 | 候補の受理・拒否、上書きの条件 |
| DebugCommand / InputSystem | 6 / 6、13 / 13 成功 | コマンドと入力の境界 |
| ScriptCommand / SoundSystem | 17 / 17、10 / 10 成功 | 実行・通知と音声の契約 |
| SceneKernel | k1a 96 / 96、k1b 112 / 112、k2a 58 / 58 成功（未完了 0） | 中核と比較用の道具。CI 外の `k2a-wide` は未実行 |

今回の .NET 検査は合計 384 件が成功した。SceneKernel の各群が報告した所要は k1a 505.3 秒、k1b 758.2 秒、k2a 691.8 秒。別の処理も動く一台で各一回の値で、性能基準には使わない。修正中は反例に直接届く短い検査を先に実行し、広い探索を別に残す理由になる。

**成功の意味に注意。** たとえば今回の `abandon-today-hazard:preunload_awaits_sibling_removal` は「止まる」という期待を含んで成功した。[検査の定義](../../tools/SceneKernelOfflineTests/README.md) 38–41 行で、この群は規則を切り替えた比較用の中核について、見限りを入れない場合の停止・進行と、待ち手を先に解放する操作を一度入れた場合の進行の両方を検査する。停止を検出できることは長所だが、この成功を「製品で待ち合わせが起きない」とは読めない。

§4 の再現は上表とは別。作業用の .NET 8 console に `Scripts/Foundation/UpdateSystem/**/*.cs`、`AssetRegistry.cs`、`AssetOwner.cs`、`StreamingPolicySettings.cs` 等を直接含め、Unity の型はプロジェクトと同版の Editor の CoreModule と既存の参照 DLL で解決した。managed の逐次実行に限定し、台帳の辞書キーは文字列、読まれない `AssetKey` は空の代替型、backend は未使用で null とした。測ったのは呼び出し順、pending 数、台帳、引数の受理。公開 API での再現には §4 の既存 fixture を使う。

[Streaming の既存実測](../streaming/STREAMING_CURRENT_SPEC.md) 113–117 行は Editor Mono・模型 backend で 10,000 候補の同期 Tick が反復中央値約 3.8 ms。正式測定は Explicit。別の描画あり実験では既知の割り当てすら検出できず、managed byte は全値欠測。これを Player のフレーム時間や 0 byte の根拠にはできない。同節の「CI は DebugStudio のみ」は現在の [offline workflow](../../.github/workflows/offline-checks.yml) と食い違う。Unity の EditMode は同 workflow の対象外で、今回も Unity の合否や網羅率を判定していない。

## 6. 推奨する順序

| 順 | 進めること | 次へ進める根拠 |
|---|---|---|
| 先に直す | **資産の二重回収（A）と更新の二重実行（B）** を別々に直す。C は既存の例外隔離案と、Start 失敗時の登録解放・後続の再起動を分けて扱う。 | 回収の順を反転しても他人の取得分が残る。どこで層を増やしても各段の実行は一度。失敗した要素の後続も進む。 |
| 同時に案内を直す | §3 の親子順、§5 の CI の説明、[サービス §9](../../unity/Assets/Docs/Architecture/07-09-services.md) 63–90 行を修正。そこにある `IHostBuilder`、`IHostedServiceExecutor`、`StopServicesAsync` は `unity/Assets` の C# に見当たらない。実物の [FrameworkServiceSet](../../unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/FrameworkServiceSet.cs) と Game の初期化 hook を例にする。 | 初見の人が親の公開を待てる場所、サービスの開始・終了、どのテストがどこで走るかを実在する型とコマンドで辿れる。 |
| 次に故障を再現する | D・E の失敗を最小の Unity テストで先に再現し、F は設定の境界で拒否する。Scene Graph も [Validator](../../unity/Assets/OneStarMaker/Scripts/Editor/SceneGraph/SceneGraphValidator.cs) 145–166 行の自己辺チェックと全体の閉路検出を区別し、[#264](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/264) の複数ファイルの例へ合流する。 | 旧登録なし、別の所有者が生存、片付け一度、実体の解放が成功した名前は再利用可能。実体解放に失敗した名前は [既存の失敗テスト](../../unity/Assets/OneStarMaker/Tests/Scene/SceneRemovalFailureTests.cs) 325–343 行どおり同名 Add が拒否される。 |
| 既存の開発に接続する | [Scene](SCENE_SYSTEM_PROGRAM.md) は §3 の費用、[検証の層](VERIFICATION_LAYERS_PROGRAM.md) は §5 の失敗を見つける最小の環境、[S-9](STREAMING_S9_PROGRAM.md) は下の原因の切り分けを判断材料にする。 | 読み込みの待ちとフレームの遅さを分け、どの記録が欠けると原因を特定できないか言える。 |

### OSM の目標を試せる二つの実験

**別の人が一機能を追加する。** 例は「セッションで得た報酬を確認画面で一度だけ受け取る」。ルールは Game が持ち、通信の代わりに完了を保留できる供給元を使う。担当者には公開文書と受け取り条件を渡す。確認中に親を閉じ、同名の新セッションを始め、旧応答を返す。別の枝はその間も更新する。旧応答が新しい残高・UI に届かず、二重付与、残留 Blocker、所有分の残りが無いことを調べる。参照を増やした assembly、Framework を変更した理由、口頭の助言が必要だった箇所を記録する。Game 固有の規則が基盤に入れば境界の失敗。説明だけで解けた場合は案内の問題として扱う。

**同じ遅さを別の原因で作る。** 固定した経路とコンテンツで、同じ単位の先読み、別単位の先読み、先読みなしを比較する。転送だけを遅らせる回と main thread の処理だけを重くする回を分け、cold / warm ごとに反復する。要求から利用可能になるまでの時間、列の待ち、取得、登録、Ready、フレーム時間、観測の欠落を同じ要求・個体で照合する。現行の [StreamingStats](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md) 130–139 行は発行と終端を span で結び、Stable と Ready を区別する。この対応を起点に、時刻が近いだけの他の要求を混ぜない。集計だけを見た別担当が原因を区別できるか、詳細を足すと何が分かるか、Off 時に比べて費用がどれだけ増えるかを測る。詳細のない区間は不明と記す。先読みを切る判断や性能予算の設定はその結果を待つ。

進行中の [単位を使う Player #305](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/305)、[Play 状態表示 #307](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/307)、[フレーム観測 #324](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/324) は実験の接続先になり得る。採用済みの機能や今回確認した実測には数えていない。
