# BuildSystem 独立化 C1 — Content Directory の起動を 1 か所に集める

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。

- type: `slice`
- status: `D`（判定 C は GO、証拠の監査は PASS。次は Phase D。計画は revision 3 で凍結済み）
- branch: `claude/buildsystem-standalone-c1`
- implementation base commit: `858fd6423b1afa93b57f589662507d84da203ab5`（B-2 のマージ。`develop`）
- implementation head commit: `c1a33a5906ef36acf7ed485f28f12dd5e841166c`
- A3 凍結記録: 承認者 owner（root）、2027-01-02、対象 revision 3（`93e4e33cbe4729ab7df5f4f221665833b3e5a819`）。根拠: 主担当の会話で、外部レビュー 2 巡目の対応を頼んだ上で「これ終わったら全部含めて凍結しよか」。フォルダ整理の割り当て（[整理計画](OSM_FOLDER_LAYOUT_PROGRAM.md) §3 の revision 3）を含む
- risk: `high`（起動の順、失敗の後始末、Play の停止時の登録の解除に触れる）
- owner: root（依頼者）
- created: 2027-01-02
- expires: 2027-02-28、または完了時の harvest
- harvest to: [04 章](../../unity/Assets/Docs/Architecture/04-app-startup.md) §4.2・§4.3・§4.7（部品の名前と持ち主）、[27 章](../../unity/Assets/Docs/Architecture/27-folder-structure.md) §2.2（OSM 固有の起動構成の置き場所）、[上位計画](ASSET_BUILDSYSTEM_INDEPENDENCE.md) §2.1・§5.1（分類と集合）
- Phase A snapshot / Phase B result snapshot / evidence bundle / C' blind bundle の取得案内・状態: 判定 C の evidence bundle と証拠の監査の入力はローカル固定済み（未昇格）・取得と照合を確認済み（Phase A の凍結版と Phase B の結果も中に在る）。案内は引渡し先の `handoff-guides/buildsystem-standalone-c1/` に在る
- 上位計画: [BuildSystem 独立化](BUILDSYSTEM_STANDALONE_ENTRY.md) §4 の C1。設計素材だった `RUNTIME_REFACTOR_CONTENT_DIRECTORY_STARTUP.md` は本書に引き取って削除した（本文は base commit に在る）
- 引継ぎ票:
  - 次の Phase・役割: Phase D（進行役）。判定 C は GO、証拠の監査は PASS で、未解決の阻害の指摘は無い（§7・§8）。
  - 読む範囲: 監査の担当には、固定した入力だけを渡す。本書・PR・commit の本文は読ませない。進行役は §0・§7・§8。
  - 監査の入力の取得: 引渡し先（実行した PC の利用者の `OneStarMaker/`）の `handoff-guides/buildsystem-standalone-c1/evidence-audit.md` を担当に渡す。案内の `fetch` で取り出し、中の `README.md` から読む。同じ folder の `judge-c.md` は渡さない。
  - 受け入れ条件の例外: 実 Editor の終了の停滞について owner の決定（2027-01-02）が在る（§7「判定 C」）。監査の入力には、決定の日付・対象・範囲だけを入れてある。
  - 必要な権限: Unity も実機も要らない。
  - 停止規則: 差し戻しは上限 4 巡で、これまでに 1 巡。
  - 引き渡さないもの: 証拠の監査の担当に、発見 C・独立レビュー・判定 C の所見を渡さない。
  - 監査の後: PASS なら Phase D（harvest、HANDOFF の削除、最終 head の CI、マージ）。全回帰ゲートは流さない。

## 1. 目的と対象外

- 目的: 既存の Unity プロジェクトで共有ビルドに手元の変更を重ねて Play したい
- 利用者: 既存の Unity プロジェクトで作業する開発者
- 本スライスの受け持ち: 目的のうち、BuildSystem を OSM の起動処理から切り離せる形にする所だけ。今の起動処理は、BuildSystem の型・AssetManagement の登録の口・OSM の設定の読み方を 1,715 行の 1 file の中で混ぜている。そのままでは、C2（登録）と C3（assembly）が、どこを切ればよいかを決められない。本スライスだけで利用者の操作は変わらない。
- 対象外: assembly の分割と asmdef の参照、public API の追加、`IContentNativeDirectory`・`ContentDirectoryLayers`・`ContentUnitSupply` の帰属（C2）、target の名前の直書き（C3）、設定の key・起動の順・log の文言の変更、Editor の Play 入口（D）、Editor snapshot の取り込みの整理。
- 現況（base の実測）:
  - `AbstractApplicationInitializer.cs`（1,715 行）が、`Runtime/BuildContent/` の型 11 種と、`AssetManagement` の directory 用の internal の口 5 つ（封じ・install・close・Play 停止・Editor snapshot の供給元の据え付け）を直接使う。状態は 5 つの field（構成、session、loader、snapshot の供給元、baked）に分かれている。
  - `Runtime/BuildContent/` の中で OSM の設定（`AppConfig`）を読むのは `PlayerContentConfiguration`・`PlayerBakedContentConfiguration` の 2 file だけ。前者は `Bootstrap` の `ContentUnitStartupSettings` も受けるので、BuildContent → Bootstrap の逆向きの辺が在る。
  - 同じ性質の `ContentUnitStartup`・`ContentOverlayStartup`・`PlayerUnitCacheStartup` は `Bootstrap` の直下に在る。
  - C の開始前の確認（上位計画 §5）: 2027-01-02 に base で取り直した。U-A は `tools/unit-closure.ps1` が 3 条件とも成功。U-B は再分類した集合（同 §5.1）が Runtime の Editor・Player、Selection、Materialization、Content の 5 つとも、exit code 0・エラー 0 でコンパイルできた。併用時の非退行は本スライスの AC9・AC10 で見る。
- UC ごとの利用者の入力: なし（操作・設定・key を足さず、減らさない）。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 起動と終了の順、派生クラスに見せる面、log を変えずに、Content Directory の起動（構成の決定、Addressables の封じ、登録、要求時解決の配線、close、Play 停止）の持ち主を 1 つにし、`Bootstrap` の本体から BuildSystem の型と AssetManagement の登録の口への直接の参照を 0 にできるか。

### 決めた事

| # | 決定 | 理由 |
|---|---|---|
| D1 | 持ち主は internal の `ContentDirectoryStartup`。public の型を足さない | 素材は public の型を 1 つ作る案だった。起動処理も持ち主も OSM 固有で、C3 の後も同じ assembly に残る。公開する相手が居ない |
| D2 | OSM 固有の起動構成を `Runtime/Bootstrap/ContentDirectory/` に集める。新しい 3 file のほか、`Bootstrap` 直下の 3 file（`ContentUnitStartup`・`ContentOverlayStartup`・`PlayerUnitCacheStartup`）と `BuildContent` の 2 file（`PlayerContentConfiguration`・`PlayerBakedContentConfiguration`）を移す | `BuildContent` に OSM の設定を読む型が残らず、BuildContent → Bootstrap の辺が消える。U-B の集合の除外が 6 file から 4 file に減り、残る 4 つは全部 C2 の対象になる。素材は `Runtime/BuildContent/` に置く案だったが、除外の一覧が増える |
| D3 | 持ち主は起動 1 回ごとの instance。`AfterSceneLoad` は始めに 1 度だけ取り出し、以後はその instance を使う。**Play 停止の後の instance は終端で、登録を始めない**（`RegisterAsync` は native に触る前に `OperationCanceledException` で終わる） | 今は field を毎回読むので、止まった起動の続きが次の Play の構成・session を読みうる。instance を分ければ混ざらない。ただし分けるだけだと、今は構成の field が null になって飛ばす 2 つ目の登録の段に、止まった起動が入ってしまう。終端を持たせて塞ぐ。動いている起動の挙動は変わらない |
| D4 | 構成の決定と封じを 1 つの入口 `Begin` で行う | 「directory と決まったのに封じていない」状態を作れなくする |
| D5 | Unity の `Application` から取る値は引数で渡す。持ち主は決定済みの構成だけを受けて作り、`AppConfig` を持たない | 判定の表を、Play せずに 1 行ずつ確かめる。登録の側は設定の読み方を知らなくて済み、`AppConfig` を参照しない test の assembly からも作れる |
| D6 | required の JSON の読取と種類の latch は `BuildConfig` に残す | `BuildConfig` は OSM の設定の組み立てで、起動の構成ではない。latch は `ReleaseAll` の後の失敗の通知が読むので、起動の instance より長く生きる |
| D7 | `BuildContentDirectoryIntegrationTests` の 360 秒の超過は、本スライスで扱わない | 手元に残る 2026-11-13 以降の記録 13 件は全て合格で、82〜280 秒。超過は 2026-11-07 以前の記録にだけ在り、他の Unity と同時に動く条件が知られている。判定では単独で流す。再発したら BuildSystem 側の課題とし、timeout は延ばさない |
| D8 | initializer の file の中で、持ち主が返す値を名前を書かずに次の関数へ渡す事（`Session` を `ContentReadiness` や先読みへ）は許す | 型を隠す包みを足しても、実装は 1 つのままで層が増えるだけ。C3 で assembly が分かれた後も OSM は BuildSystem を参照してよい |
| D9 | `AfterSceneLoad` は、SceneDirector を作るまでの間、await から戻ったら、initializer の field・property に書く前に、始めに取った token の取消を確かめる（map の読込は結果を local で受けてから確かめる） | instance を分けても、`ContentReadiness`・loader・map・SceneDirector は initializer に 1 つずつしか無い。今の `ContentReadiness` は field を読むので、止まった起動が遅れて代入しても次の Play の session を見るが、D3 で自分の instance を捕まえると、次の Play に古い session を残してしまう。動いている起動では何も変わらない |
| D10 | 名前空間は全て据え置く | 既存の方針（上位計画 D2）。移動を内容の変更と混ぜない |

### 不変条件

- **I1 起動と終了の順が同じ。** 封じは `BeforeSceneLoad` の同期区間で、設定を読んだ直後・最初の `Create*` より前。登録は遊べる Player・Editor で UICommon より前、動作確認の Player でサービスの開始の後。終了は SceneDirector → AssetManagement の全解放 → directory の Play 停止。
  - 崩しうる経路: `InitializeBeforeSceneLoad`、`InitializeAfterSceneLoad` の 2 つの登録の段、`ReleaseAll`。
- **I2 登録した directory は、どの終わり方でも持ち主が居て解除される。** 成功後の停止、登録の途中の失敗、単位の残りを待つ間の停止、起動の後の段の失敗、動作確認の Player の正常終了。close の失敗は元の例外を隠さない。
  - 崩しうる経路: `InstallConfiguredContentDirectoryAsync` の catch、`ContentUnitStartup.Install` の `onInstalled`（待ちの前に session を渡す）、`RunPlayerContentSmokeAsync` の close、`CleanupAfterStartupFailureAsync`、`ReleaseAll`。
- **I3 止まった起動は、次の Play の登録と loader に触らない。** Domain Reload が無効の Editor では initializer の instance が次の Play でも同じなので起きうる。
  - 崩しうる経路: `AfterSceneLoad` の全ての await の後。特に、サービスの開始か派生の `OnServicesInitializing` を待つ間に止まり、hook が投げずに戻った時の 2 つ目の登録の段（今は構成の field が null なので入らない）と、その直前の `ContentReadiness` の代入。UICommon の取得が遅れて失敗する場合は既存の staging の test が見ているが、addressables の起動なので登録は見ていない。
- **I4 誤った設定で別の起動に逃げない。** 判定の順（単位 → 上書き → Player の照合 → addressables → pair → mode）と、例外の code・文言が同じ。key を残したまま addressables や base だけで始めない。
  - 崩しうる経路: `ReadContentDirectoryConfiguration` の早い return の位置。
- **I5 起動値は利用側から来る。** 表現・初回 Scene・build の identity は、設定（Player では exe と対の baked）の値で、共有版の中の宣言から取らない。宣言と違えば Warning を出すだけ。
  - 崩しうる経路: installed の pair の分岐だけが共有版の receipt を読む（`contentSet` の照合のため）。
- **I6 遊べる Player の起動の失敗は、どの段で失敗しても遊べる Player の失敗として通知される。** latch を `ReleaseAll` で消さない。
- 探索した境界: `Runtime/Bootstrap/`・`BuildContent/`・`ContentResolution/`・`AssetManagement/` の製品 code、`unity/` と `tools/` の中で移す名前と private field を読む所。未確認: 実機での所要と、移動後の Player の build。

### 受け入れ条件

- **AC1（境界）** `Runtime/Bootstrap/` の直下の `.cs`（`ContentDirectory/` の中は除く）に、`Runtime/BuildContent/` が宣言する型（private の入れ子を除く）の名前と、`SealAddressables`・`InstallContentDirectory`・`CloseContentDirectoryAsync`・`CompleteContentDirectoryPlayStop`・`InstallAdoptedSceneSource` が、コメントを除いて現れない。共通契約の `ContentDirectoryException` は `BuildContent/` の型ではないので数えない。base では `AbstractApplicationInitializer.cs` の 1 file だけに、型 11 種と口 5 つが在る。
- **AC2（BuildSystem 側に OSM が残らない）** `Runtime/BuildContent/` に `AppConfig`・`OneStarMaker.Foundation.Config`・`Bootstrap` の型が現れない。U-B の集合は、除外を `ContentDirectorySession`・`UnityContentDirectoryBackend`・`ContentDirectoryLayers`・`ContentUnitSupply` の 4 file だけにして、5 つとも成功する。U-A も成功を保つ。
- **AC3（判定の表、I4・I5）** §3 の表の各行が、例外の code と文言まで含めて test で固定される。Play に入らずに流れる。
- **AC4（封じ、I1）** directory の構成なら `Begin` が返った時点で Addressables の取得が拒否され、addressables の構成なら拒否されない。不合格例: `Begin` は構成だけを返し、封じは呼び手が別に呼ぶ。
- **AC5（登録の失敗、I2）** 登録の後の install が失敗したら、native の解除が 1 回呼ばれ、revision の予約が返り、元の例外がそのまま出る。解除も失敗した時は元の例外が出て、解除の失敗は Error の log に 1 行残る。
- **AC6（早い所有、I2）** 単位の base に上書きを重ねる起動で、残りの単位を待っている間に、持ち主が session を持っている。その間に停止すると、登録が全部解除され、上書きは足されない。
- **AC7（停止、I2・I3）** 登録した起動を `ReleaseAll` で止めると、native の解除が 1 回呼ばれ、予約が返る。2 回目は何もしない。**native の load が終わっていなくても待たずに解除する**（不合格例: load の終わりを待つ同期の停止で代える）。止めた後の `RegisterAsync` は native の登録を 1 回も呼ばずに取消で終わる。前の起動の待ちが遅れて**失敗しても、正常に戻っても**、次の Play の session・loader・`ContentReadiness`・登録は変わらない（不合格例: 止まった起動の hook が正常に戻り、取消を見ずに `ContentReadiness` を代入する）。
- **AC8（失敗の通知、I6）** 種類が `playable` の Player の構成で、構成の決定が失敗した時、`ReleaseAll` の後の通知で `IsPlayablePlayerKind` が真である。
- **AC9（実 Editor、I1・I2）** SampleGame を Play ボタンで始め、単位の base に開いた Scene を重ねる経路と、手元の編集を重ねる経路の両方で、起動の log の行の順が §5 の期待と同じで、初回 Scene が Stable になり、停止が期限内に終わる。installed の pair で始める Play は `BuildContentDirectoryIntegrationTests` で見る。
- **AC10（実 Player、I1・I2）** 遊べる Player の同じ build から、単位で始めるもの（先読みの途中で窓を閉じる）と同梱の content で始めるもの、別の build の動作確認の Player が、それぞれ §5 の期待どおりに始まって終わる。
- **AC11（外から見える面が同じ）** `AbstractApplicationInitializer` の public・protected の宣言、起動の段の名前（24 か所の代入の文字列）、`[AppInit]` で始まる log の文言の集合が base と同じ。SampleGame の製品 code は変わらない。
- **AC12（移動）** 移す 5 file とその `.meta` は、移動だけの commit で R100。GUID・名前空間・所属 assembly が同じで、旧 path を指す現行の文書・設定・test が無い。

- ここでは答えない問いと所有する後続: 登録の層の帰属と公開の入口は C2。assembly の境界を越える internal の扱いは C3。Play ごとの所有を単独の利用者にどう渡すかは C2・D。
- スライス分割の判断: 分けない。移動だけを先の PR にする案は、`Bootstrap` と `BuildContent` を 2 回レビュー・確認することになる。commit は分ける（§4）。initializer の残り（Editor snapshot の取り込み、Player の動作確認の尾）は変更理由が違うので入れない。
- 判定定義: AC1〜AC12 を全て満たせば GO。1 つでも満たさなければ NO-GO。
- 停止規則: 進める最低条件を満たし、問いに致命的な反証がなければ GO で終了する。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約: asmdef 参照を足さない。`#nullable enable`。Unity 側で `record` を使わない。test で `Task.Delay`・`Thread.Sleep` を使わない。path は予算内。
- 未決事項: なし

## 3. 責務マップ

置き場所は `unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/ContentDirectory/`。行数は見込みで、合否にしない。

| file | 責務 | 変更理由 | 所有・寿命 | 依存 | 行数 |
|---|---|---|---|---|---|
| `ContentDirectoryStartupConfiguration`（新規） | 設定と起動の状態から、directory で始めるか・何を登録するかを決める。状態を持たない | 設定の key・排他・照合の規則が変わる時 | 値。持ち主が持つ | `AppConfig`、同じ folder の `Decide` と Player の 2 型、BuildContent の検証 | 約 210 |
| `ContentDirectoryStartup`（新規） | 1 回の起動の directory の持ち主。封じ・登録・close・Play 停止 | 登録と解除の順、失敗の扱いが変わる時 | `BeforeSceneLoad` で作り、`ReleaseAll` で終わる | 上の構成、`ContentDirectorySession`、`AssetManagement` の internal の口 | 約 230 |
| `ContentResolutionWiring`（新規） | 登録した session から要求時解決の loader を組み、Editor snapshot の供給元を据え、1 行出す | 要求時解決の供給元の構成が変わる時 | 状態なし。結果は持ち主が持つ | `RegisteredDirectoryRoute`、`EditorPlaySnapshotBridge` | 約 120 |
| 移す 5 file | 変えない | — | — | `PlayerContentConfiguration` から見た単位の設定が、同じ folder の型になる | 855 のまま |
| `AbstractApplicationInitializer`（変更） | 3 つの段の順、派生への hook、失敗の境界、解放の順 | 起動の段そのものが変わる時 | 変えない | `ContentDirectory/` の型だけを通して directory に触る | 1,715 → 約 1,330 |

分割の理由: 設定の規則は code だけで確かめられ、寿命は偽の native が要る。1 つの型にすると約 540 行で、変更の理由も 2 つになる。配線を分けるのは、`#if UNITY_EDITOR` の分岐をそこに閉じるため。initializer は 500 行を超えたままだが、残る責務はどれも directory の起動ではなく、本スライスの問いに要らない。

### 持ち主の面（internal）

| member | 契約 |
|---|---|
| `static Begin(AppConfig, in ContentDirectoryStartupContext, AssetManagement)` | 構成を決め、directory なら封じて目印の log を出し、下の constructor で作って返す。addressables の時も instance を返し、`IsDirectory` が偽 |
| constructor（決定済みの構成。directory でなければ null） | 署名に `AppConfig` を出さない。製品では `Begin` だけが呼ぶ |
| `IsDirectory`・`StartsFromUnits`・`BuildIdentity`・`Representation`・`FirstScene`・`PlayerKind` | 決めた構成の値。`PlayerKind` は検証済みの baked の値で、Editor では `Smoke`（今と同じ。分岐は見ない） |
| `Session`（設定は private）・`HasUnitSession` | 登録した session。close・Play 停止の後は null。単位の先読み・snapshot の単位・cache の記録は、initializer が `Session` を中身を見ずに渡す |
| `ContinuePlayerCacheAsync(…)` | `PlayerUnitCacheStartup.ContinueAsync` へ、自分の `Session` と単位の設定を渡す。単位の設定を initializer に見せない |
| `RegisterAsync(IAssetManagement?, CancellationToken)` | 今の `InstallConfiguredContentDirectoryAsync` と同じ規則。単位の起動では残りを待つ前に `Session` を入れる。Play 停止の後は native に触る前に取消で終わる |
| `WireContentResolution(IAssetManagement?)`・`Loader`・`HasSnapshotProvider` | 配線し、fallback の表現を返す |
| `CloseAsync(AssetManagement)` | AssetManagement の close を待ち、成功した時だけ自分の `Session` を null にする。token は受けない。**動作確認の Player の close の後の取消の確認は initializer に残す**（閉じられた起動が成功の receipt を書かない） |
| `CompletePlayStop(IAssetManagement?)` | 具象なら `CompleteContentDirectoryPlayStop`、そうでなければ session の同期の停止。2 回目は何もしない。呼んだ後の instance は終端 |

- `AssetManagement` は持たずに引数で受ける。所有者は initializer のままで、test が差し替えた物と食い違わない。
- 登録と配線が使う設定は、決めた時に構成へ入れておく: 宣言との比較に使う値の引き当て（key → 値）と、Editor snapshot を期待するかの真偽。
- 偽の native を渡す口は、既存の `ContentUnitStartup.Install` と同じ形（native を作る関数と、供給を作る関数を受ける `RegisterAsync` の internal overload）にする。製品の呼び出しもこの overload を通るので、test 専用の member にはならない。
- `ContentDirectoryStartupContext` は internal の readonly struct で、Editor の Play か、Player の構成か、検証済みの baked、install の root を持つ。Player の構成なのに baked が無ければ、今と同じ `InvalidConfiguration`。R10 から下は、今と同じく Editor の Play かどうかを先に見る。

### 判定の表（上から見て、最初に当たった行で決まる）

表に在るのは、この入口が自分で投げる失敗だけ。下の型（Player の照合の `TargetMismatch`、installed の receipt の読取と検証など）の例外は、包まずにそのまま通す。

| # | 入力 | 結果 |
|---|---|---|
| R1 | 単位の key の組が規則に合わない | `InvalidConfiguration`、`ContentUnitStartup.Decide` の理由 |
| R2 | 上書きの key が規則に合わない（`addressables` と一緒の時を含む） | `InvalidConfiguration`、`ContentOverlayStartup.Decide` の理由 |
| R3 | 単位の起動 | 単位の設定つきの directory。Editor の表現は単位の設定、初回 Scene は設定から。Player は baked との照合の後、baked の値 |
| R4 | Player、mode が baked と違う（`addressables` の override を含む） | `InvalidConfiguration`「Protected Player runtime mode was overridden.」 |
| R5 | Player、installed の pair の片方だけ | `InvalidConfiguration`「Installed revision path and manifest digest must be provided together.」 |
| R6 | `addressables` | directory でない |
| R7 | Editor、pair の片方だけ | R5 と同じ文言 |
| R8 | mode が無い | pair が無ければ `InvalidConfiguration`「content:runtimeMode is required unless …」、在れば `directory` として続ける |
| R9 | 知らない mode | `InvalidConfiguration`「content:runtimeMode must be addressables or directory.」 |
| R10 | Editor の Play でも Player の構成でもない | `InvalidConfiguration`「Content Directory runtime mode is only available in Editor Play Mode.」 |
| R11 | Player で、Editor の Play でない | `PlayerContentConfiguration.Resolve` の値。directory が無ければ `InvalidConfiguration`「Configured Player content directory does not exist.」。上書きの決定が在れば付ける |
| R12 | Editor、path（pair が無い時）・identity・表現のどれかが空 | `InvalidConfiguration`「Directory mode requires absolute directoryPath, buildIdentity, and representation.」 |
| R13 | Editor、pair | 検証した content の path と、設定の identity・表現・初回 Scene。上書きの決定が在れば付ける |
| R14 | Editor、正規化できない path | `InvalidConfiguration`「Content directory path is invalid.」 |
| R15 | Editor、無い directory | `InvalidConfiguration`「Configured content directory does not exist.」 |
| R16 | Editor、在る directory | 正規化した path。初回 Scene は前後の空白を除いた値、無ければ空 |

## 4. 実装計画

- 順序（commit を分ける）:
  1. 5 file を移す（内容を変えない）。空になる folder は無い。path を名指しする現行の文書を同じ commit で直す。
  2. `ContentDirectoryStartupConfiguration` と判定の表の test。initializer はまだ使わない。
  3. `ContentDirectoryStartup`・`ContentResolutionWiring` を足し、initializer の 5 つの field と該当する method を置き換える。private field を reflection で読む test 2 つ（`BeforeSceneLoadServiceStagingTests`、`BuildContentDirectoryIntegrationTests`）と、log の定数・`FormatWired`・`ReadEditorFirstScene` を読む Editor と test（`PlayerContentConfigurationTests` を含む）を、新しい持ち主に合わせる。
- `_assetManagement`・`_sceneDirector`・`_cts`・`ReleaseAll`・`InitializeAfterSceneLoad` の名前は変えない（test と tool が読む）。
- Phase B から Phase A へ差し戻す条件: 順・例外・log を変えないと移せない所が在る。持ち主に §3 に無い役割が要る。public・protected の面を変える必要が出る。
- 対象外を維持する方法: `ContentDirectorySession`・`ContentDirectoryLayers`・`ContentUnitSupply`・`AssetManagement` の本文に差分を出さない。

## 5. テストとレビュー計画

- 単体テスト:

| 受け入れ条件 | test（class.method） |
|---|---|
| AC3 | `ContentDirectoryStartupConfigurationTests`（新規、`OneStarMaker/Tests/Bootstrap/`）: R1〜R16 を 1 行 1 つ以上。特に `OverlayKeysWithAddressables_AreRejected`（R2）、`PlayerAddressablesOverride_IsRejected`（R4）、`StartupValuesComeFromTheCaller`（R13。共有版の宣言の表現・初回 Scene と違う値を設定に置き、設定の値が返る） |
| AC4 | `ContentDirectoryStartupTests.Begin_Directory_SealsAddressables`、`.Begin_Addressables_LeavesAddressablesOpen`（新規、`OneStarMaker/Tests/Bootstrap/`。`AppConfig` を参照できる assembly） |
| AC5 | `.Register_InstallFailure_UnregistersAndKeepsTheOriginal`、`.Register_InstallAndCloseFailure_KeepsTheOriginalAndLogs`。単位の側は既存の `ContentUnitStartupInstallTests` |
| AC6 | `ContentDirectoryStartupUnitTests.Register_UnitOverlay_OwnsTheSessionWhileWaiting`（新規、`OneStarMaker/Tests/Editor/Build/Units/`。単位の fixture と、供給を止める hold がここに在る。決定済みの構成から持ち主を作り、hold に着いた時点で `Session` が在る事を直接確かめてから `CompletePlayStop` を呼ぶ） |
| AC7 | `BeforeSceneLoadServiceStagingTests.ReleaseAll_UnregistersWithoutWaitingForNativeLoads`（新規。終わらない native の load を 1 つ持たせる。`StagingNativeDirectory` の load は今は投げるだけなので、終わらない task を返せるようにする）、`ContentDirectoryStartupTests.Register_AfterPlayStop_DoesNotTouchNative`、既存の `StoppedUiCommonLoadKeepsNextStartupAlive`・`StoppedUiCommonBackendFailureKeepsNextStartupAlive`（待ちが失敗で終わる場合）、`BeforeSceneLoadServiceStagingTests.StoppedServicesHookKeepsNextStartupAlive`（新規。待ちが正常に終わる場合。PanelRenderer の無い UICommon と偽の map で hook まで進め、`OnServicesInitializing` を保留する → `ReleaseAll` → 次の Play の持ち主・loader・`ContentReadiness` を置く → 古い hook を正常に完了させる。3 つが同じ物のままで、次の native の登録・解除が増えない事を見る） |
| AC8 | `BeforeSceneLoadServiceStagingTests.PlayablePlayerConfigurationFailure_NotifiesAsPlayable`（新規。required の JSON を一時 file に置く） |

- 差し戻し中の起点 `-Filter`: `ContentDirectoryStartup|BeforeSceneLoadServiceStaging`
- 判定必須テスト: 上の表の test と、起動の code を直接通る既存の class（`BootstrapSourcePolicyTests`、`ContentUnitStartupDecideTests`、`PlayerContentConfigurationTests`、`ContentUnitStartupInstallTests`、`ContentUnitOverlayStartupTests`、`ContentUnitStartupSnapshotUnitsTests`、`PlayerUnitCacheStartupTests`、`ContentOverlayStartupTests`、`InvalidCompanionConfigStartupTests`、`PlayEntryRecordTests`、`PlayHostBindingTests`）を 1 本の限定 run で流す。`BuildContentDirectoryIntegrationTests` は別の run で単独に流す。class ごとの件数を XML で確かめ、0 件の class が在れば判定に使わない。
- offline .NET の証拠の出所: なし。
- 15 分以上の実行（他の Unity が動いていない時間に直列で流す）:

| 単位 | 中身 | 見込み | 上限・回数 |
|---|---|---|---|
| 実 Editor（AC9） | `tools/s44b8-samplegame-overlay-play.ps1` の全 case | 記録が残っておらず不明。build 1 回と Play 2 回 | 上限なし・1 回（driver の段ごとの期限はそのまま効く） |
| 実 Player（AC10） | `tools/s45b-player-readiness.ps1 -Only BuildPlayable,CopyUnitPlayer,Publish,LaunchPlayableUnitsCloseDuringPrefetch,LaunchPlayable,BuildSmoke,LaunchSmoke`。人の操作は無い | 約 25 分（2026-12-26 の全 9 case が 31 分） | 50 分・1 回 |

  owner は 2027-01-02 に、この集合を承認した。所要が分からない実 Editor は上限なしでよいとした。実 Player が上限に達したら、止めて報告し、自分で延ばさない。どちらも window を開くので、始める前に時間帯を owner に伝える。

- 誤った実装の patch（file は判定 C の担当が言明から書く。1 本ごとに名指しの test だけを流す）:

| # | 言明 | 条件 | 赤になる test |
|---|---|---|---|
| P1 | `Begin` が封じない | AC4 | `Begin_Directory_SealsAddressables` |
| P2 | addressables の判定を上書きの判定より前に置く | AC3 | `OverlayKeysWithAddressables_AreRejected` |
| P3 | addressables の判定を Player の照合より前に置く | AC3 | `PlayerAddressablesOverride_IsRejected` |
| P4 | 表現か初回 Scene を共有版の宣言から取る | AC3 | `StartupValuesComeFromTheCaller` |
| P5 | install の失敗で session を閉じない | AC5 | `Register_InstallFailure_UnregistersAndKeepsTheOriginal` |
| P6 | close の失敗が元の例外を置き換える | AC5 | `Register_InstallAndCloseFailure_KeepsTheOriginalAndLogs` |
| P7 | 単位の session を、残りを待った後に初めて持つ | AC6 | `Register_UnitOverlay_OwnsTheSessionWhileWaiting` |
| P8 | `ReleaseAll` が AssetManagement を手放した後に Play 停止を呼ぶ（引数が null になり、load を待つ同期の停止へ落ちる） | AC7 | `ReleaseAll_UnregistersWithoutWaitingForNativeLoads` |
| P9 | 種類の latch を `ReleaseAll` で Smoke に戻す | AC8 | `PlayablePlayerConfigurationFailure_NotifiesAsPlayable` |
| P10 | 止めた後の `RegisterAsync` が終端を見ずに登録する | AC7 | `Register_AfterPlayStop_DoesNotTouchNative` |
| P11 | hook から戻った後、取消を確かめずに `ContentReadiness` を代入する | AC7 | `StoppedServicesHookKeepsNextStartupAlive` |

- 全回帰ゲート: **流さない。** 変わるのは起動の配線だけで、上の test と実機がそれぞれの経路を直接通る。
- 操作・実行時・目視条件の検証経路: 実行担当が上の driver を対象 head の検証用 checkout で流す。判定 C の担当が、下の 2 つの表で読む。XML が在るのは NUnit を通る case だけなので、照合先を case ごとに分ける。

| case | 完走の判定に読む物 | log の期待を読む物 |
|---|---|---|
| s44b8 の E1（公開） | `e1.json`（batch の `exitCode` が 0、`forced` が偽。索引の sha256 が head の値と同じ）、`last-unit-result.json` | なし |
| E5E6 | `case.json`（`failure` が無い、`editorExitCode` が 0、`editorForced` が偽、`play.e6.stoppedTimedOut` が偽）、`e5.json`（入口と Scene の待ちが期限内） | `e5-editor-log.txt` |
| E2E4 | 同じ形の `case.json`（停止は `play.e4.stoppedTimedOut`）、`e2.json`、`e3.json` | `e2-editor-log.txt`、`e3-editor-log.txt` |
| s45b の CopyUnitPlayer、Publish | `driver.jsonl` の `step=copy`・`step=publish` の行と、case が失敗していない事。Publish は写した `last-unit-result.json`・head・`revision.json` の revision と digest が一致する事 | なし |
| LaunchPlayableUnitsCloseDuringPrefetch | 2 つの step（`AcquireBootstrap` と本体）の `results.xml`（それぞれ total 1・failed 0）と、下の Player の終了の記録。先読みの途中だった事は `close-during-prefetch.json`（`server` に止まっている通信の記録が在り、`closeRequestedUtc` が `observedUtc` より後） | `player.log` |
| BuildPlayable、BuildSmoke | `results.xml`（total 1・failed 0） | なし |
| LaunchPlayable | `results.xml`（total 1・failed 0）と、下の Player の終了の記録 | `player.log` |
| LaunchSmoke | LaunchPlayable と同じ物と、case の directory へ移された `bs4-smoke-receipt.json`（`succeeded` が真、`completedStages` の最後が `content-directory-closed`） | `player.log` |
| `BuildContentDirectoryIntegrationTests` | `results.xml`（failed 0、名指しの test が Passed） | なし |

Player の終了の記録: 起動の run の directory の `record.jsonl` から `caseName` が同じ行を選び、`timeout` が偽、`killed` が偽、`exitCode` が 0 である事を見る。行が無いか 1 行でなければ、その case は判定に使わない。起動の test は期限切れの Player を強制終了しても正常に戻りうるので、XML の合格だけで終了を判定しない。


| case | 期待（log の行はこの順。間に他の行が在ってよい） |
|---|---|
| E5E6（開いた Scene を重ねる） | `Content directory mode: Addressables backend sealed` → `Content directory registered: … from=units` → `Bootstrap UICommon: source=content` → `Bootstrap SceneResourceMap: source=content` → `Content resolution: wired=true` → `Editor play snapshot units:` → `… intake:` → `… request: … stable=true`。停止が期限内 |
| E2E4（手元の編集を重ねる） | 上と同じ順で、`registered:` の次に `Content overlay registered:`、配線の行に `overlayProvider=registered-content-overlay`。編集した Title と Result が上書きから出る。停止が期限内 |
| LaunchPlayableUnitsCloseDuringPrefetch | `sealed` → `registered: … from=units` → `UICommon: source=content` → `Player content first scene: … kind=playable stable=True`（Player の行は大文字で始まる）。窓を閉じてから期限内に exit 0 |
| LaunchPlayable | 同じ順で `from=directory`。期限内に exit 0 |
| LaunchSmoke | `sealed` → `UICommon: source=active-scene` → `SceneResourceMap: source=player-resources` → `registered: … from=directory`。receipt が成功で、段の列の最後が `content-directory-closed`。exit 0 |
| `BuildContentDirectoryIntegrationTests` | 実の起動処理が installed の pair を登録し、Play の間は revision を削除できず、停止で Play を抜ける |

- 未知の操作経路の疎通結果: なし（2 つの driver は S4-4b-8・S4-5b で使った物）。`s44b8` は S4-5b の後の Title の変更を受けた head では流していないので、季節に入る操作の時刻と要求の組は当時と違いうる。期待は上の表だけで読む。
- 人間の判断が必要な条件: 凍結と、15 分以上の実行の承認だけ。見た目・操作感の判定は無い
- 高コスト証拠: なし
- 判定 C の照合 script の方式: なし
- 機械検査: `contract-audit`（path の予算を含む）、`docs-audit`。AC1・AC2 の前半・AC11・AC12 は `git grep` と `git diff` の出力を判定の担当が読む。AC2 の U-B は、上位計画 §5.1 の手順で DLL ごとの exit code を読む。
- A0/A1 主担当: Claude（Anthropic）
- 独立レビュー・証拠の監査の担当: 実装の時に、本書の A1・A2 に関わっていない担当を充てる

### 5.1 A2 の独立レビューと A3 の採否

- 入力: base `858fd6423b1afa93b57f589662507d84da203ab5` の clean な checkout と、HANDOFF の A1 初稿（sha256 `14df5d7f676082545bd80774943030ac679432817b3ec44408085fc1f3f217d6`）。
- 担当: 2 人とも A1 の担当と同じ系列の、別の文脈の agent（独立性制約あり）。互いの指摘は見せていない。
  - アーキテクチャゲート: 上の入力を照合してから、code と照らして読んだ。凍結を止める指摘 4 件。A3 の担当が根拠の行を全て読み直し、4 件とも成り立つと確かめた。
  - 目的レビューと代替構成: 先に §1 の目的と利用者の 2 行だけ（sha256 `fa797b9439541a6d72715e9144cea9115acd4bb0fd345e5dcda0d5a18408fb25`）で答え、その記録の後に A0 だけ（sha256 `cc5448ee0421a1d366347d9985e9c063e50ba404d2b56b7b4ccbfad880e41d02`）から代替構成を出した。repository の規約と直近の commit 名が自動で見えていたと申告している。

| 指摘 | 採否 | 理由と反映先 |
|---|---|---|
| 止まった起動の instance が構成を持ったままなので、2 つ目の登録の段に入り、native に登録しうる（ゲート 1） | 採用 | D3・I3・AC7 に終端を足し、test と P10 を足した |
| P8 は名指しの test で赤にならない。load が無ければ同期の停止でも解除される（ゲート 2） | 採用 | 終わらない load を持たせた test に替えた（AC7・P8） |
| 新しい test の置き場所では `AppConfig` を参照できず、コンパイルできない（ゲート 3） | 採用 | 持ち主は決定済みの構成だけを受ける形にし（D5）、test を 2 つの assembly に分けた。asmdef の参照は足さない |
| `-Only` の case 名を driver が拒む（ゲート 4） | 採用 | §5 の名前を直した |
| Player の log は `stable=True`、R11 の条件、下の型の例外の扱い、持ち主の面の不足、AC1 の入れ子の型、close の後の取消の確認、合わせる test の漏れ | 採用 | §3・§4・§5・AC1 を直した |
| 目的レビュー: 変更が必ず反映される、食い違いは Play の前に理由つきで止まる、推測で埋めない | 採用（既にある） | 本スライスでは I4・I5 と AC3 が受け持つ。食い違いの検査は B-2 で入った |
| 目的レビュー: 共有側を壊さない、何に何を重ねたかが分かる、中断の後もやり直せる | 採用（既にある） | I2・AC5〜AC7 と、log を変えない AC11 |
| 目的レビュー: 速さ、既存プロジェクトへの入れやすさ、対応する変更の種類、操作の手数 | 後続 | D と E が受け持つ。本スライスは利用者の操作を変えない |
| 代替構成 1（推奨）: 起動処理と同じ寿命の持ち主にする。起動 1 回ごとの instance は、古い続きが見る状態が変わるので挙動の変更になる | 不採用 | 古い続きが見る状態が変わるのは事実で、そこをゲート 1 が突いた。終端を足せば、変わるのは「止まった起動が次の Play の状態を読む」所だけになる。寿命を今のままにすると、I3 を await ごとの確認で守り続ける事になる |
| 代替構成 3: C1 を省いて C3 へ進む | 不採用 | 提案した担当自身も勧めていない。起動の順・登録の帰属・公開の範囲・asmdef が 1 つの差分に重なる |
| 持ち主の引数と戻り値に BuildSystem の型を出さない（代替構成の条件） | 不採用 | D8。包みが 1 つ増えるだけで、依存の向きは元から正しい |
| フォルダ整理は C1 で 5 file、残りは C3 の移動だけの commit | 採用 | D2 と [整理計画](OSM_FOLDER_LAYOUT_PROGRAM.md) §3 |
| フォルダ整理を D には入れない（挙動と UI が変わる段なので差分が読めなくなる） | 不採用 | `Editor/Play/` を D の後に別に動かすと、同じ 48 file のレビューと確認が 2 回になる。移動だけの commit に分ければ差分は読める。D の計画で重すぎると分かれば、移動の commit だけを外せる |

外部レビュー（2027-01-02、PR #433。revision 1 の commit に対する 2 件。code と driver を読み直し、2 件とも成り立つと確かめた）:

| 指摘 | 採否 | 理由と反映先 |
|---|---|---|
| 止まった起動の hook が正常に戻る場合を見ていない。D3 のままだと、次の Play の `ContentReadiness` が古い session を見る状態で残りうる | 採用 | 共有の状態に書く前の取消の確認を D9 に決め、I3・AC7 に足した。test は `StoppedServicesHookKeepsNextStartupAlive`、patch は P11 |
| 「各 case の XML」では、NUnit を通らない case の判定の資料が揃わない | 採用 | §5 に、case ごとの照合先の表を足した |
| 2 巡目（revision 2 を読んだ）: 先読みの途中で閉じる case は `exit-signal.txt` を作らない。Launch の 3 case は、強制終了しても NUnit が正常に戻る経路が在る | 採用 | code を読んで確かめた。終了は `record.jsonl` で読む形に直し、先読みの途中だった事と Smoke の成功を読む file も決めた。設計と受け入れ条件は変わらないので、A2 の再レビューはしない |

## 6. Phase B 実装結果

- 実装: §4 の順に 3 つの commit。
  1. 5 file を `Bootstrap/ContentDirectory/` へ移した（10 file とも R100）。
  2. `ContentDirectoryStartupConfiguration` と、判定の表の test。
  3. `ContentDirectoryStartup`・`ContentResolutionWiring` を足し、initializer の 5 つの field と該当する method を置き換えた（1,715 行 → 1,381 行）。参照する Editor・test と、04 章・上位計画の型と method の名前を合わせた。
- HANDOFF との差:
  - Editor snapshot の供給元の据え付けが投げた時、base は loader を field に入れた後だったが、今は入れる前になる。どちらも起動の失敗で、違いは失敗の hook から `ContentLoader` が null に見える事だけ。据え付けが投げるのは、二重に据えた時と、予約する Scene が先に読み込まれている時。
  - §5 の表に無い test を 1 つ足した（`ContentDirectoryStartupTests.Register_Success_OwnsTheSessionAndCloseReleasesIt`。登録の成功と close）。
  - `ContentUnitOverlayStartupTests` の helper 4 つを、新しい単位の test と共有するために private から internal にした。
- 確かめた事（code は全て implementation head と同じ）:
  - 起点 filter と、判定必須の既存 class を合わせた限定 run: total 371・passed 371・failed 0。0 件の class は無い。自然終了、compile error 0。
  - 新しい test が誤った実装で赤くなるか: P1・P6・P7・P8・P9・P10・P11 を一時的に同時に入れて新しい test の class を流し、24 件中、名指しの 7 件だけがそれぞれの理由で赤になった。code は戻した。7 つを同時に入れた run なので、判定の patch の run の代わりにはしない。
  - `contract-audit`・`docs-audit` は違反なし（`docs-audit` の警告 9 件は、本書以外の既存の HANDOFF）。U-A（`tools/unit-closure.ps1`）は 3 条件とも成功。
  - AC1、AC2 の前半、AC11、AC12 を base との比較で自己点検し、外れは無かった。段の名前 24 か所は順も同じ。
- 未実行: AC2 の U-B のコンパイル、P2〜P5、実 Editor（AC9）、実 Player（AC10）、`BuildContentDirectoryIntegrationTests`。最後の test は、持ち主を読む形に直してコンパイルは通ったが、まだ流していない。
- implementation head commit: §0 の行を正とする。
- Phase B 担当: Claude（Anthropic）

### 動作確認

- 対象 head: `61dfbb5386ebc102bd94888ee99ad2f074dcf23a`。実行担当: Claude（Anthropic）。実装に関わっていない別の担当。2027-01-02、Unity 6000.6.9f1、Windows。
- 環境: 対象 head の検証用 checkout を 2 つ新しく作り（test と実 Editor 用、実 Player 用）、本番の前に Editor を開いて正常に閉じ、Library を温めた（これは下の回数に数えない）。他の Unity・Player・build が無い事を確かめ、直列で 1 回ずつ流した。

| run | コマンド | 所要 | 終わり方 |
|---|---|---|---|
| `BuildContentDirectoryIntegrationTests` | `watch-unity-run.ps1 -Filter 'BuildContentDirectoryIntegrationTests'` | 3 分 48 秒 | 自然終了 |
| 実 Editor | `s44b8-samplegame-overlay-play.ps1 -RunId c1e -Head <対象 head>`（全 case） | 8 分 10 秒 | driver は最後まで走り exit 0 |
| 実 Player | `s45b-player-readiness.ps1 -RunId c1p -Commit <対象 head> -Only <§5 の 7 case>` | 20 分 24 秒 | `BuildPlayable` の後で driver が止まり exit 1 |

完走の判定に読む物:

| case | 観測 | 期待との差 |
|---|---|---|
| E1 | batch の `exitCode` 0、`forced` 偽。索引の file から計算した sha256 は head の値と一致。`last-unit-result.json` は `exitCode` 0・`state=Released`・4 単位で、revision と digest が head と一致 | 無し |
| E5E6 | `failure` 無し、`editorExitCode` 0、`editorForced` 偽、`play.e6.stoppedTimedOut` 偽。入口と Scene の待ちはどちらも期限内で、Scene は `stable=true` | 無し |
| E2E4 | `failure` 無し、`editorExitCode` 0、`editorForced` 偽、`play.e4.stoppedTimedOut` 偽。`e2.json` は入口が `state=Blocked`、`startupDone` 偽、Title の要求は未送信。`e3.json` は無い | **在り** |
| BuildPlayable | `results.xml` は total 1・passed 1・failed 0。`unity.log` に `Build Finished, Result: Success.`。step は `status=failed`・`exitCode` 1 で、理由は compile error の検出だけ（85 件、全て `CS8773`、全て `Build Finished` より後の行）。driver は step が `passed` でないので case を失敗にして止まった | XML は無し。driver の停止が **在り** |
| CopyUnitPlayer、Publish、LaunchPlayableUnitsCloseDuringPrefetch、LaunchPlayable、BuildSmoke、LaunchSmoke | 始まっていない。Player は 1 度も起動していない | 未実施 |
| `BuildContentDirectoryIntegrationTests` | `results.xml` は total 2・passed 2・failed 0・skipped 0。`ScenePrefabTextureAndTwoRepresentationsBuildAndMoveAsOneDirectory`（88.7 秒）と `SameEntryHeldByManyHoldersLoadsAndReleasesIndependently`（95.9 秒）が Passed。step は `passed`・0、compile error 0 | 無し |

期待（log の行の順）:

| case | 観測 | 期待との差 |
|---|---|---|
| E5E6 | `sealed`（92 行目）→ `registered: … from=units`（120）→ `UICommon: source=content`（174）→ `SceneResourceMap: source=content`（249）→ `wired=true`（568）→ `snapshot units:`（730）→ `intake:`（764）→ `request: … stable=true`（784）。停止は期限内。記録器の Error・Exception は 0 | 無し |
| E2E4 | `sealed` から後の行は 1 つも無い。入口の行は `route=BuiltWithLocalEdits supply=all-full action=Reject rule=NoVerifiedCandidate`、`refusalCode=SharedBuildNotInstalled`、理由は「No verified installed content for 'spring-full' (shared build 'all-full'). … ended NotFound: No origin named a target for all-full/StandaloneWindows64-Player」。driver の E1 が公開したのは `spring-full`。Play に入っていないので、`Content overlay registered:`・`overlayProvider`・編集した Title と Result は観測できていない | **在り** |
| LaunchPlayableUnitsCloseDuringPrefetch、LaunchPlayable、LaunchSmoke | log も終了の記録も無い | 未実施 |
| `BuildContentDirectoryIntegrationTests` | 2 回目の Play の log は `sealed` → `registered: … from=installed` → `UICommon: source=content` → `SceneResourceMap: source=content` → `wired=true`。削除の拒否と Play の終了は、その assert を持つ test が Passed | 無し |

- 止めた run: `BuildPlayable` の Unity 1 つ。XML の完成の後に終わらず、スレッド 1・CPU 時間だけが増え続けた（既知の終了 stall）ので、Harness README の規則で自分の run の Unity だけを止め、`stall-note.json` を同じ directory に置いた。step の失敗の理由に、停止に由来する行は無い。
- 検証経路の期待と違う観測と、B への差し戻し: 上の 2 つ（E2E4、実 Player の driver の停止）。原因は調べておらず、流し直しも `-Only` での続きの実行もしていない。
- `未実施`: E3（Title の開始と Result の要求）と、実 Player の 6 case（CopyUnitPlayer、Publish、LaunchPlayableUnitsCloseDuringPrefetch、LaunchPlayable、BuildSmoke、LaunchSmoke）。理由は上の 2 つ。担当は差し戻しの後の動作確認。
- 原記録の保存先・状態: 実行した PC にそのまま残した。未昇格。所在は進行役へ渡した。

### 差し戻し 1 巡目

原因はどちらも driver に在り、製品の code は変えていない。凍結した受け入れ条件と §5 の期待も変えていない。

| 差 | 原因 | 直した事 |
|---|---|---|
| E2E4 が `SharedBuildNotInstalled` で拒まれた | 経路 Built + local edits は、2026-12-31 の変更（35 章「共有ビルドの供給と利用目的」）から、利用目的が `spring-full` で pin が無ければ共有ビルド `all-full` を選ぶ。driver は `spring-full` だけを公開していた。製品は仕様どおりに拒んだ | `s44b8` の E2E4 だけ、E1 が公開した revision と索引の digest を `spring-full` の pin に置く。pin が在れば供給は同名になる。E1 と E5E6 は今までどおり pin なし |
| 実 Player の driver が `BuildPlayable` の後で止まった | build の後に Project Auditor が project を compile し直して `CS8773` を出し、step が `failed` になる（Harness README の「読み違えやすい結果」）。driver は `passed` しか受けなかった。2026-12-26 の run が通ったのは、build の間だけ利用者の設定で監査を切っていたため | `s45b` の `BuildPlayable` と `BuildSmoke` だけ、下の条件を全て満たす時に次へ進み、`driver.jsonl` に `step=post-build-audit-only` を残す。step の記録と runner の成功契約は変えない |

- 進む条件: step の失敗の理由が compile error の検出の 1 行だけで `exitCode` が 1、Unity の `exitCode` が 0、XML が total 1 で名前の合う 1 件が Passed、`unity.log` の `Build Finished` が 1 回だけで Success、compile error が全て `CS8773` で全てその行より後、終了が確認済みで基盤の失敗が無い。1 つでも外れれば今までどおり止まる。
- 採らなかった案:
  - `all-full` を単位で公開し、利用目的は `spring-full` のままにする: 単位に分けた共有ビルドは別名では使えず、`SharedBuildDivided` で拒まれる。
  - 利用目的も `all-full` にする: 供給は同名になるが、`all-full` を単位で実際に build した記録が無く、確かめる事が増える。
- pin を使う事で変わる観測: 取得と base の候補の由来が head でなく pin になる。base の revision、上書き、起動の順は変わらない見込みで、§5 の E2E4 の期待はそのまま読む。pin なしの利用者が `all-full` で Play する経路は、この run では通らない。
- 残りの case の点検: Scene の名前、log の文言、probe、固定 patch の適用、公開の結果の欄、先読みの test と取得元の server の入出力を今の code と突き合わせた。ほかに古い前提は見つからなかった。読んで確かめただけで、E3 と実 Player の残りの 6 case は今の head でまだ動かしていない。
- 確かめた事（Unity は使っていない）:
  - 新しい判定に残っている原記録を通した。進むべき 4 件（今回と過去の `CS8773` だけの 2 件はどちらも終了 stall で止めた run、監査なしで `passed` の 2 件）は進み、test が失敗した過去の 1 件は止まった。
  - 今回の記録を変えた入力は全て止まった: `CS8773` が build より前、別の compile error の混入、`Build Finished` が無い・失敗・2 回、log が無い、失敗の理由が増えた、XML が Failed、Unity の `exitCode` が 1、終了が未確認、起動の case。
  - pin の関数に今回の E1 の head を渡し、digest が索引の file の sha256 と一致した。head が無い時、単位でない時、別の宣言の時は止まった。
  - 一時の repo での `-DryRun` は、2 つの driver とも選んだ case が全て通った。`-DryRun` は pin を書かず、build の判定も通らない。
  - `ScenarioDriver.Tests.ps1` は 24 件中 24 件が成功。`contract-audit` は違反なし。`docs-audit` も違反なしで、警告 9 件は前と同じ。
- 次の実機の run（PowerShell 7 の中で、repo の root から流す。checkout は前回の 2 つを使う。driver が対象 head へ切り替える）:

```powershell
./tools/s44b8-samplegame-overlay-play.ps1 -RunId c1e2 -Head c1a33a5906ef36acf7ed485f28f12dd5e841166c
./tools/s45b-player-readiness.ps1 -RunId c1p2 -Commit c1a33a5906ef36acf7ed485f28f12dd5e841166c -Only BuildPlayable,CopyUnitPlayer,Publish,LaunchPlayableUnitsCloseDuringPrefetch,LaunchPlayable,BuildSmoke,LaunchSmoke
```

| run | case | 所要の見込み | 根拠 |
|---|---|---|---|
| 実 Editor | 全て（Prepare、E1、E5E6、E2E4、Cleanup） | 12〜20 分（上限 60 分） | 前回は 8 分 10 秒で、うち E2E4 は拒否までの約 2 分。上書きの build、Title、季節、Result、停止の分を足した。この分は実測が無い |
| 実 Player | §5 の 7 case | 30〜45 分（上限 50 分） | 監査なしの 2026-12-26 の記録では、7 case の合計が約 18 分。build 2 回に監査の約 6 分ずつと、終了 stall の確認と停止を足した。前回の `BuildPlayable` は約 20 分だったが、初めての build なので次は短くなる見込み |

  実 Player は、終了 stall を見つけて止めるのが遅れると上限に近づく。XML の完成を見張り、Harness README の規則で止める。
- 前回の観測の扱いの案（決めるのは判断担当）:

| 観測 | 案 | 理由 |
|---|---|---|
| `BuildContentDirectoryIntegrationTests` | 取り直さない | 製品の code と test が同じで、変えた driver はこの test の入力でない |
| E5E6 | 前回の観測を使える | 製品の code と、この case の操作・設定が同じ。次の run にも含まれる（約 2 分）が、そのために増やす実行は無い |
| E1 | 取り直す | 観測自体は使えるが、E2E4 が同じ run の公開を base にする |
| E2E4 | 取り直す | Play に入っていない |
| BuildPlayable | 取り直す | 後の case が同じ run の Player の写しを使う。前回は case が失敗で終わったので、止めた run を証拠に使う条件も満たさない |
| 実 Player の残り 6 case | 初めて流す | 未実施 |

- 担当: Claude（Anthropic）。

## 7. Phase C

### 発見 C

- 種別: 発見。GO の判定はしていない。
- 対象: base `858fd6423b1afa93b57f589662507d84da203ab5` から implementation head までの完全な差分（差し戻し 1 巡目の driver の修正を含む）。
- 使用した evidence bundle の取得案内・状態: 無し（未生成）。code と、実行した PC に残る前回の原記録を直接読んだ。
- 構造適合: 責務マップのとおり。Content Directory の起動は `ContentDirectoryStartup` の 1 つの field に集まり、決定・持ち主・配線の 3 つに分かれている。asmdef・Packages・ProjectSettings の差分は 0。
- 経路ごとの比較（base と head の code を読んだ）:
  - 起動: 判定の順・code・文言、封じの位置、登録の 2 つの段、log の行の順は base と同じ。
  - 失敗: close と元の例外の扱いは base と同じ。close に成功した時だけ session の参照を外す。
  - 停止と次の Play: 止まった起動の遅い続きは、自分の instance しか触らない。共有の状態に書く前の await の後には、全て取消の確認が在る。
- 現在の問いを阻害する findings: なし。
- 申告された「HANDOFF との差」（loader を field に入れる順）: 阻害でない。I1 の順、AC11 の宣言・段・log のどれも変わらない。SampleGame に `ContentLoader` を読む所は無い。
- 機械検査:

| 対象 | 結果 |
|---|---|
| AC1 | 外れなし。`Bootstrap/` 直下の `.cs` に、BuildContent の宣言する型と 5 つの口は 0 件 |
| AC2 の前半 | 外れなし。`Runtime/BuildContent/` に `AppConfig`・`Foundation.Config`・Bootstrap の型は 0 件 |
| AC2 の U-B の入力 | 5 つの集合の source に、移した型と新しい型への参照は 0 件。コンパイルはしていない |
| AC11 | 外れなし。public・protected の宣言は 44 で一致、段の名前は順も一致、`[AppInit]` の文字列は 45 で一致、SampleGame の製品 code の差分は 0 |
| AC12 | 外れなし。移動の commit は 10 file とも R100。古い path への参照は無い |
| `contract-audit` | errors 0・warnings 0 |

- P1〜P11 の読み: 11 件とも、名指しの test が赤になる経路を code で確かめた。全て起点 filter に入る。赤の実測ではない。

| patch | 赤になる理由 |
|---|---|
| P1 | 偽の backend は封じなければ投げないので、`Assert.Throws` が落ちる |
| P2、P3 | 先に addressables と決まって構成なしが返り、拒否の `Assert.Throws` が落ちる |
| P4 | 宣言と設定に違う表現・初回 Scene を置いているので、宣言から取ると値の assert が落ちる |
| P5 | 解除の回数が 0 のまま |
| P6 | 元の例外の message が close の例外に置き換わる |
| P7 | 待ちに入った時点で session が null |
| P8 | 終わらない load が在るので、AssetManagement を渡さないと解除の回数が 0 のまま |
| P9 | 構成に失敗した通知の時点で Player の種類が偽になる |
| P10 | 終端を見ないと登録が成功し、失敗が記録されない |
| P11 | 止まった起動が次の起動の `ContentReadiness` を置き換える |

- P を判定で流す時の注意:
  - P7 は、`Install` に空の callback を渡し、戻り値を受けた後に session を入れる形で書く。callback を null にすると引数の検査で落ち、別の理由の赤になる。
  - P5 は process に予約が残るので、同じ run の後の test も落ちうる。赤の読みは名指しの test で行う。
- 差し戻し 1 巡目の driver の読み:
  - `s44b8` の pin: 形は製品の読み手（版 1）と合い、供給は同名の `spring-full` になる。索引は pin の digest で探され、単位の base・単位の記録・上書きの計画まで pin なしと同じ経路を通る。§5 の E2E4 の期待は観測できる形のまま。head から base を選ぶ経路は E5E6 が通る。
  - `s45b` の進む条件: build の 2 case だけに当たり、起動の case と test の失敗を成功に読み替えない。過去の `BuildSmoke` の原記録 4 件も条件に合う（`Build Finished` は 1 回で Success、`CS8773` は全てその後、XML は 1 件 Passed）。
  - 2 つの driver に、必ず途中で止まると読める所は無い。
- 実機の run が止まりうる所（どれも阻害の指摘ではない）:

| run | 所 | 起きる事と備え |
|---|---|---|
| 両方 | batch の終了 stall（E1、Publish） | driver の期限は 120 分で、承認の上限より長い。自動では間に合わないので、出力の完成を見張って Harness README の規則で止める |
| 両方 | 同じ PC の別の Unity | `run-tests.ps1` は順番を待ち、待ちも上限の時間に入る。始める前に他の Unity が無い事を確かめる |
| 両方 | disk の空き | 読んだ時点で checkout の在る drive の空きは約 58 GB（使用率 97%）。始める前に見る |
| 実 Editor | E5E6・E2E4 の終了 stall | 窓のある Editor には「止めた run を証拠に使う条件」を当てられない。期限で driver が止めると `editorForced` が真になり、§5 の期待を満たさない |
| 実 Editor | E2E4 の Play に入った後の全て | 上書きの build、Title、季節、Result は、今の head でまだ 1 度も動いていない。Scene の待ちは各 120 秒。期限切れでも driver は exit 0 で進みうるので、`e2.json`・`e3.json` の `timedOut` を読む |
| 実 Editor | 途中で止まった後の続き | pin は Cleanup まで残る。E2E4 の後に同じ RunId で E1 か E5E6 を選ぶと、pin が在るので止まる |
| 実 Player | Unity の終了の時の異常終了 | `run-tests.ps1` は終了時のアクセス違反を、他が揃えば失敗にしない。driver は Unity の `exitCode` が 0 でなければ止まる |
| 実 Player | build の後の監査が `CS8773` 以外の compile error を出す | 意図どおり止まる。過去の原記録では `CS8773` だけ |
| 実 Player | 起動の case が期限切れで Player を止めた時 | NUnit は Passed になり、driver は次へ進む。合否は `record.jsonl` で読む（§5 のとおり） |
| 実 Player | 50 分の上限 | 見込みが 30〜45 分で余裕が小さい。終了 stall が 2 回以上続くか、見つけるのが遅れると届く |

- 後続スライスへ移送する findings（阻害でない）:
  - `ContentDirectoryStartup.CompletePlayStop` は、始めに停止の印を立てる。途中で例外が出ると、base と違って 2 回目の停止が解除をやり直さない。今の code で実際に例外が出る経路は見つからなかった。C2 で登録の帰属を変える時に見直す。
  - pin なしの利用者が経路 Built + local edits で共有ビルド `all-full` を使う Play は、`s44b8` では通らなくなった。共有ビルドの供給を扱う後続で、実機の case が要るかを決める。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由: 無し。この段では Unity・test・build・実機を流さない。
- テスト結果: 無し。
- 既知の終了 stall で止めた run: なし。
- 判定必須のうち未実行: P1〜P11 の patch の run、AC2 の U-B のコンパイル、AC9 の E2E4、AC10。判定 C で読む限定 run の採否も未決。
- 検証の後に head が変わった場合の再利用: なし。
- 重い検証を発見段階で限定実行した場合の理由と範囲: 無し。
- 未確認事項: P の赤の実測、実機の所要、上書きの build と季節の所要、終了 stall が起きるかどうか。
- 担当・モデル: Claude（Anthropic）。実装と動作確認に関わっていない別の担当。

### 判定 C

- 種別: 判定。結果: **GO**（AC1〜AC12 を全て満たす）。
- 対象: base `858fd6423b1afa93b57f589662507d84da203ab5` から implementation head `c1a33a5906ef36acf7ed485f28f12dd5e841166c`。
- 使用した evidence bundle の取得案内・状態: ローカル固定済み（未昇格）・取得と照合を確認済み。案内は引渡し先の `handoff-guides/buildsystem-standalone-c1/` に在る。判定 C は `judge-c.md`、証拠の監査は `evidence-audit.md`。
- 構造適合: 計画の責務マップのとおり（AC1・AC2・AC11・AC12 の機械検査で確かめた）。

| AC | 結果 | 根拠 |
|---|---|---|
| AC1 | 満たす | head の `Bootstrap/` 直下 12 file に、BuildContent の型 221 と口 5 つの参照が 0 件。同じ検査は base で 108 件を見つける |
| AC2 | 満たす | 参照の向きの検査は head 0 件・base 9 件。U-A は 3 条件とも exit 0、error 0。U-B は Runtime の Editor・Player、Selection、Materialization、Content の 5 つとも exit 0、error 0。base の Runtime は同じ除外で 7 error になる |
| AC3 | 満たす | `ContentDirectoryStartupConfigurationTests` が全て Passed。P2・P3・P4 は名指しの test だけが赤 |
| AC4 | 満たす | `ContentDirectoryStartupTests` の封じの 2 件が Passed。P1 は名指しの test だけが赤 |
| AC5 | 満たす | install と close の失敗の test、`ContentUnitStartupInstallTests` が Passed。P5・P6 は名指しの test だけが赤 |
| AC6 | 満たす | `Register_UnitOverlay_OwnsTheSessionWhileWaiting` が Passed。P7 は名指しの test だけが赤 |
| AC7 | 満たす | §5 の名指しの test が全て Passed。P8・P10・P11 は名指しの test だけが赤 |
| AC8 | 満たす | `PlayablePlayerConfigurationFailure_NotifiesAsPlayable` が Passed。P9 は名指しの test だけが赤 |
| AC9 | 満たす（例外は使っていない） | E1・E5E6 は `c1e2`、E2E4 は `c1e4`、`BuildContentDirectoryIntegrationTests` は再利用した run で、どれも §5 の 2 つの表のとおり。E2E4 は Editor が自然に終わり（`editorExitCode` 0、`editorForced` 偽）、log の行の順、上書きの Title・Result の由来、待ちと停止の期限も期待のとおり |
| AC10 | 満たす | `s45b` / `c1p2` の 7 case とも `base=ok`。BuildPlayable・BuildSmoke・2 つの起動・先読み中の終了の XML は失敗なし。Publish の revision と索引の digest が一致。Player の log の行の順、先読み中の終了の時刻の順、Smoke の receipt は §5 の表のとおり |
| AC11 | 満たす | 公開面 44 件、段の代入 24 件とその順、`[AppInit]` の log 45 件が base と同じ（log は補間の式の変数名が 2 か所違うだけで、出る文は同じ）。asmdef・Packages・ProjectSettings の差分は 0。SampleGame の差分は test の 3 file だけ |
| AC12 | 満たす | 10 file が内容の変わらない移動（R100、blob が同じ）。旧 path の参照は 0 |

- 誤った実装の patch の run（どれも total 1・failed 1 で、赤は名指しの 1 件だけ）:

| # | 赤の理由 |
|---|---|
| P1 | `InvalidOperationException` を待つが、何も出ない（封じていない） |
| P2・P3 | `ContentDirectoryException` を待つが、何も出ない（拒まない） |
| P4 | 表現が `Minimal` でなく `Full`（宣言の値） |
| P5 | session の解除が 1 回でなく 0 回 |
| P6 | 元の `InvalidOperationException` でなく、close の `ContentDirectoryException` が出る |
| P7 | 残りの単位を待つ間、`Session` が null |
| P8 | 停止の時の解除が 1 回でなく 0 回 |
| P9 | `IsPlayablePlayerKind` が偽 |
| P10 | `OperationCanceledException` が出ず、停止の後に登録が成功する |
| P11 | 停止の後に `ContentReadiness` が別の物へ置き換わる |

- owner の決定（2027-01-02。窓のある Editor の E2E4 の終了の停滞）:
  - 対象: 実 Editor の run `c1e2` の case E2E4。
  - 決定: 終了の停滞で止まった run を、AC9 の証拠として採用してよい。
  - 範囲: §5 の「`editorExitCode` が 0、`editorForced` が偽」の、E2E4 の終了の停滞に限る例外。ほかの条件は緩めない。C1 の前の版との比較はしない。
  - 前提として示した事: Harness README は、窓のある Editor に「止めた run を証拠に使う条件」を当てないと書いている。
  - §5 の凍結した文は書き換えていない。
  - 進行役が owner に聞いて得た決定で、判定の担当は進行役から受け取った。
  - **この例外は使っていない。** 同じ driver と head で流した `c1e4` の E2E4 が自然に終わり、条件を全て満たしたので、そちらを証拠にした。`c1e2` の強制終了は事実として残す。
- `c1e4` の E1（batch）の扱い:
  - 終了 stall で止めた run で、E1 の証拠には使わない。Harness README は、batch の Unity を止める前に、PID が `batch-start` の `pid` と一致する事を確かめると書いている。この run では、その照合が止めた後になった（結果は一致）。E1 の証拠は、止める前に照合した `c1e2` の E1 にする。
  - `c1e4` の E2E4 は、この E1 が公開した revision を使う。revision の完成は、E1 の終了の形に依らない物で確かめた: 止める 77 秒前に書き終わった `last-unit-result.json`（`exitCode` 0、`state=Released`）、head・証拠の写し・取得元の `revision.json` の digest の一致、E2E4 がその revision を digest つきで取得して Play した事。
- 阻害する findings: なし。
- 後続スライスへ移送する findings（阻害でない）: 発見 C の 2 件（`CompletePlayStop` の停止の印、pin なしの `all-full` の実機の case）に加えて次の 1 件。
  - 窓のある Editor の終了の停滞を証拠に使う条件が、Harness README の表に無い。今回は自然に終わった run が取れたので要らなかった。経路を足すかは Harness の側で決める。
- 実行したテストコマンドと `-Filter`: `pwsh tools/run-tests.ps1` を見張り付きで直列に 12 回。限定 run は §5 の 15 class（class 名で書き、EditMode・描画なし）。P1〜P11 は名指しの test の完全修飾名 1 件ずつ。
- テスト結果: 限定 run は total 371・passed 371・failed 0、compile error 0、0 件の class なし。P は上の表。12 回とも自然に終わった。
- 実機の run（実行担当が流した）: 実 Editor `c1e2`（全 case）と実 Player `c1p2` は §6 の引数のまま。実 Editor `c1e4` は同じ head に `-Only Prepare,E1,E2E4,Cleanup` を付けた。
  - `c1e3`（実 Editor）は証拠に使わない。外の見張りが `driver.jsonl` を読んでいて driver の追記が失敗し、E3 の後で止まった。製品の失敗ではない。
  - BuildPlayable と BuildSmoke の step は `failed` だが、理由は build の後の監査が出した `CS8773` だけ。§5 が読む XML は passed。
- 既知の終了 stall で止めた run:
  - `c1e2` の E1（batch）と `c1p2` の BuildSmoke（`run-tests.ps1`）。どちらも Harness README の条件を満たす。note は原記録の中の `stall-note.json`。
  - `c1e4` の E1（batch）。上のとおり E1 の証拠には使わない。note は原記録の中の `stall-note.json`。
  - `c1e2` の E2E4（窓のある Editor）。証拠には使わない。Play の停止と証拠の保存の後、終了の要求に 120 秒応えず、driver が止めた（exit code -1、forced）。log は終了処理の末尾まで進んでいた。`stall-note.json` は無く、事実は bundle の中の別の note に在る。
  - `c1e2` の E2E4 の停滞が既知の stall と同じ事象か、C1 の変更と関係が在るかは未確認。
- 判定必須のうち未実行: なし。
- 検証の後に head が変わった場合の再利用:

| run | 元の head | 扱いと理由 |
|---|---|---|
| `BuildContentDirectoryIntegrationTests`（2 件 Passed） | `61dfbb5386ebc102bd94888ee99ad2f074dcf23a` | 再利用する。implementation head との差分は、本書と実機の driver 2 つだけ。製品の code・この test・その入力は同じ |

- 重い検証を発見段階で限定実行した場合の理由と範囲: なし（動作確認の run は §6）。
- 未確認事項: `c1e2` の E2E4 の停滞の原因、pin なしで `all-full` を使う Play。
- 担当・モデル: Claude（Anthropic）。実装、動作確認、発見 C、独立レビューに関わっていない別の担当。

### 全回帰ゲート

- 状態: 流さない

## 8. Phase C'

- 担当方式: AI
- 状態（工程ごと）: 独立レビュー 完了、証拠の監査 完了（PASS）

### 独立レビュー（1 巡目、全体）

- 対象: implementation head（発見 C と同じ）。
- 受け取った決定記録の版: なし
- 使用した blind 入力: 凍結した計画の §1〜§5（§5.1 の計画レビューの記録を除く）、§6 の全文、本書を除いた完全な差分、base と head の source、工程の規則。発見 C の所見は渡していない。入力は進行役が発見 C の記録 commit の前の版から作り、手元に残した。未昇格。
- 確認範囲・方法: 起動・登録・登録の失敗・単位の起動・停止・次の Play・失敗の通知の各経路を、base と head の code で比べた。Unity と test は起動していない。
- 現在の問いを阻害する findings: なし
- 後続スライスへ移送する findings: なし（挙がったのは、AC2 の U-B のコンパイル、AC9 の E2E4、AC10 の未実行で、判定 C で取る）
- 残存リスク: 実機の証拠が揃うまで、AC9・AC10 は確定しない。
- 監査できなかった範囲: 実 Editor・実 Player・U-B の結果、実機の所要。
- 独立性: 実装・発見 C と別系列のモデルの新しい session。この folder の外の情報は見えていなかったと申告している。
- 発見 C / 判定 C 結論の事前閲覧・設計実装への関与: なし
- 担当・モデル: Codex（OpenAI）

### 発見 C と独立レビューの突き合わせ

どちらも記録した後に進行役が比べた。食い違いは無く、未解決の阻害の指摘は 0。発見 C だけが挙げた後続の入力 2 件（`CompletePlayStop` の途中の例外、共有ビルド `all-full` の実機の case）は §7 のとおり後続へ送る。

### 証拠の監査（1 巡目、全体）

- 判定: PASS
- 対象: implementation head `c1a33a5906ef36acf7ed485f28f12dd5e841166c`。この後の変更は文書だけで、判定の証拠に届かない。
- 受け取った決定記録の版: 実 Editor の終了の停滞についての owner の決定（2027-01-02。日付・対象・範囲だけ）
- 使用した blind 入力: 判定 C の担当が作った監査用の固定入力（取得案内は `evidence-audit.md`）。発見 C・独立レビュー・判定 C の所見、本書の §7・§8、PR、commit の本文は渡していない。
- 確認範囲・方法: AC1〜AC12 を生の証拠と照合し、P1〜P11 の赤の理由を XML と patch で照合した。止めた run と再利用した run も、規則の条件で読んだ。Unity と test は起動していない。
- 現在の問いを阻害する findings: なし
- 後続スライスへ移送する findings: なし
- 判定 C との突き合わせ: 結論は一致。読みの違いは `c1e4` の E1 の 1 件だけ。監査は止めた run の条件を満たすと読み、判定 C は、`batch-start` の PID との照合が止めた後だったので証拠に使わなかった。AC9 の E1 は `c1e2` で満たすので、結論に影響しない。
- 残存リスク: 実機の所要と、移した後の Player の build の一般的な再現性は、この証拠の範囲では評価していない。`c1e2` の E2E4 の終了の停滞の原因と、本スライスとの関係は未確認。
- 監査できなかった範囲: `phases-and-handoff.md` は入力に入っておらず、読んでいない（blocker の基準は依頼文に要約を書いて渡した）。
- 独立性: 実装・発見 C・判定 C と別系列のモデルの新しい session。folder の外の情報は見えていなかったと申告している。
- 発見 C / 判定 C 結論の事前閲覧・設計実装への関与: なし
- 担当・モデル: Codex（OpenAI）
