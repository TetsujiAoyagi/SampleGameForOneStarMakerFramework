# BuildSystem 独立化 C2-1 — 登録とロードの中核を AssetManagement から切り離す

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。

- type: `slice`
- status: `D`（判定 C は GO、証拠の監査は PASS。マージと後始末）
- branch: `claude/buildsystem-standalone-c2`
- implementation base commit: `2927a88ada5c26f182d0a8eb0eded1eca84d8683`（C1 のマージ。`develop`）
- implementation head commit: `609c51e244a5ec666d331e7c27a365cde98e9086`
- A3 凍結記録: 承認者 owner（root）、2027-01-02、対象 revision 2（`936d8c28ed176b26dec888c108ab03e6c34adc8b`。revision 1 は `51be59a6`）。根拠: 主担当の会話で、外部の計画レビュー 2 巡目に指摘が無い事を受けて「念のためコメント確認して問題無ければ凍結しよ」。2 巡目（`936d8c28` を読んだ所見）に凍結を妨げる指摘が無い事を確かめた。15 分以上の実行は §5 の限定 run（実装 1 回・判定 1 回、各上限 40 分）を含む。C2-2 は含まない
- risk: `high`（全ての Content Directory のロード・解放・停止が通る所を分ける）
- owner: root（依頼者）
- created: 2027-01-02
- expires: 2027-02-28、または完了時の harvest
- harvest to: [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)（登録とロードの部品の名前と持ち主）、[27 章](../../unity/Assets/Docs/Architecture/27-folder-structure.md) §2.2（連携部分の置き場所、共通契約の型）、[Assets README](../../unity/Assets/README.md)（フォルダ図）、[上位計画](ASSET_BUILDSYSTEM_INDEPENDENCE.md) §5.1（集合）
- Phase A snapshot / Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 進行役の手元の取得案内 `buildsystem-standalone-c2-1-judgement-c-1`（引渡し先は後続の担当と owner）。ローカル固定済み（未昇格）、別 process の読戻しは確認済み
- C' blind bundle の取得案内・状態: 進行役の手元の取得案内 `buildsystem-standalone-c2-1-audit-blind-1`（引渡し先は証拠の監査の担当）。ローカル固定済み（未昇格）、進行役が取得して監査の担当へ渡し、閲覧まで確認済み
- 上位計画: [BuildSystem 独立化](BUILDSYSTEM_STANDALONE_ENTRY.md) §4 の C2。後半は [C2-2](BUILDSYSTEM_STANDALONE_C2_2.md)
- 引継ぎ票:
  - 次の Phase・役割: Phase D（進行役）。harvest、本書の削除、マージ、後始末。その後の作業は [C2-2](BUILDSYSTEM_STANDALONE_C2_2.md) を読み直して凍結する事。
  - 停止規則: 最終 head の CI が成功しなければマージしない。

## 1. 目的と対象外

- 目的: 既存の Unity プロジェクトで共有ビルドに手元の変更を重ねて Play したい
- 利用者: 既存の Unity プロジェクトで作業する開発者
- 本スライスの受け持ち: 目的のうち、共有ビルドと上書きを登録して読む中核を、OSM の AssetManagement が無くてもコンパイルできる形にする所だけ。今の中核は AssetManagement の internal の型で書かれているので、BuildSystem だけを使う開発者には登録もロードも渡せない。利用者の操作は変わらない。公開の入口は C2-2 が足す。
- 対象外: public API の追加（C2-2）、assembly の分割と asmdef の参照（C3）、登録・解決・解除の規則の変更、共有版から読む root の警告（SU-2）、単位に分けた revision の単独の利用。
- 現況（base の実測）:
  - 上位計画 §5.1 の U-B の集合は、`ContentDirectorySession`（810 行）・`UnityContentDirectoryBackend`（131 行）・`ContentDirectoryLayers`（717 行）・`ContentUnitSupply`（785 行）の 4 file を除けば Runtime の Editor・Player とも成功する（exit 0、エラー 0）。
  - 除かずにコンパイルすると、どちらも 51 件のエラーになる。全部が `ContentDirectorySession` と `UnityContentDirectoryBackend` の中で、足りない型は AssetManagement の 9 つだけ: `IBackendAsset`・`IBackendScene`・`IBackendInstance`・`IContentDirectoryToken`・`IContentDirectoryBackend`・`DirectoryRetention`・`IContentSceneLoadObservation`・`SceneLoadOptions`・`AssetKey`。型のエラーに隠れる本文の依存も確かめた: 足りない型の定義だけを足してコンパイルすると、残るエラーは `UnitySceneUnload`（1 か所）の 1 件だけになる（Editor・Player とも）。
  - `ContentDirectoryLayers` 自身のエラーは 0。`ContentUnitSupply` だけを戻すと、`ContentDirectorySession` が無いという 2 件だけになる。
  - 中核の中身（層の登録・解決・数え方・遅れて終わる load の回収・解除）は AssetManagement の規則を使っていない。使っているのは token の形、Scene の load の設定、cache の key、状態の報告、計測の通知の 5 つだけである。
- UC ごとの利用者の入力: なし（操作・設定・key を足さず、減らさない）。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 今の利用（AssetManagement との併用）の挙動を変えずに、登録・解決・ロード・解放・解除の中核 4 file を BuildSystem の集合へ戻し、AssetManagement を知る部分を 1 つの変換に閉じ込められるか。

### 決めた事

| # | 決定 | 理由 |
|---|---|---|
| D1 | `ContentDirectorySession` は名前を保って BuildSystem の中核にし、`IContentDirectoryBackend` の実装をやめる。AssetManagement への変換は新しい `ContentDirectoryAssetBackend` が持つ | 中核の使い手（起動の持ち主、要求時解決、単位の供給）は session の値と解決だけを使い、変換を要るのは AssetManagement への install だけ。逆に中核へ新しい名前を付けると、変わらない使い手まで書き換える |
| D2 | `IContentNativeDirectory` は BuildSystem に属し、返す token は BuildSystem の internal の型（asset・scene・instance の 3 つ）にする | native の口は Unity の Content Directory の API の写しで、AssetManagement の都合を持たない。token の形は今の `IBackend*` と同じだが、あちらは Addressables の実装も従う AssetManagement の中の契約なので、片方の都合でもう片方が変わらないように分ける |
| D3 | `IBackend*` や `SceneLoadOptions` を共通契約へ移す案は採らない | 型を移しても変換の型は要る（cache の key、状態の報告、計測）。そのうえ共通契約が AssetManagement の internal で膨らみ、C3 で両方の本体に見せる事になる |
| D4 | `UnitySceneUnload` だけは共通契約 `Runtime/AssetBuildContracts/` へ移す。名前空間は据え置く | 「Scene が消えたか」の判定を 1 か所に保つ既存の契約が在り、両方の本体が使う。写しを作ると契約が割れる。Unity の API と UniTask しか使わない |
| D5 | `ContentUnitSupply` は BuildSystem の中核に置く | 使うのは session・取得・予約で、どれも BuildSystem の物。連携側へ残す理由が無い |
| D6 | 連携の型は新しい folder `Runtime/AssetBuildIntegration/` に置く | BuildSystem の集合を「folder の全 file」にでき、除外の一覧が要らなくなる。C3 ではこの folder がそのまま連携の assembly の候補になる |
| D7 | AssetManagement への install と「今 install されているのはこの session か」の問い合わせは、連携側の拡張メソッド 2 つ（`InstallContentDirectory`・`IsInstalledContentDirectory`、どちらも引数は session）で受ける | 変換の instance は install ごとに 1 つだけ作られ、呼び手が別の変換を作って参照の比較を外す事が起きない。今の呼び出しの字面もそのまま通る。今 install されている物を読む internal の口を `AssetManagement` に 1 つ足し（今は private の field と参照の比較しか無い）、拡張はそれが `ContentDirectoryAssetBackend` で、包む session が同じ参照かを比べる。対応表は持たない |
| D8 | 計測の通知は、中核では native の区間の始まりと終わりの 2 つの `Action?` で受け、変換が `IContentSceneLoadObservation` から渡す | 中核に計測の型を足さない。上位計画 §4.3 は、変換が観測つきの overload を実装する事を求めている（既定の実装は通知を捨て、native の区間だけが黙って欠ける） |
| D9 | `tools/unit-closure.ps1` を U-B まで広げ、U-A と一緒に既定で流す | 同じ検査を X6a・B・C1 の度に手で組み直してきた。C2・C3 でも要る |
| D10 | 有効化を遅らせる Scene の load（`ActivateOnLoad` が偽）の拒否は、変換の入口で行う | 中核は有効化を遅らせない load だけを持てばよく、設定の型を知らなくて済む。拒否の code と文言は同じ。変換は「受付中か → 取消済みか → 設定」の順に見て、今の中核と同じ優先順を保つ（受付の停止は `DirectoryNotRegistered`、取消済みは `OperationCanceledException`、どちらでもなければ `InvalidConfiguration`）。変わるのは、単位の追加を待つ間でも待たずに拒む事だけで、何も load しない |
| D11 | 中核の instance の token に、asset の token と同じ「解放済みなら何もしない」を足す | 今は 2 回目の解放でも生きている数を減らすので、数が負になり、その後の close がずっと `ResourcesInUse` になる。数え方を 1 組に保つなら、2 種類の token で規則が違う理由が無い。D10 と合わせて、意図して変える挙動はこの 2 つだけ |

### 不変条件

- **I1 数え方は 1 組のまま。** token・処理中の数・失敗した後始末は中核だけが数える。変換は数を持たない。上書き → base の順の解除と、失敗した時の保持と再試行が変わらない。
  - 崩しうる経路: `ReleaseToken`・`CompleteOperation`・`CloseNow`、変換の token の二重解放。
- **I2 返した token は、載せた層の native へ 1 回だけ戻る。** native の解放が失敗した token は中核が保持し、close の再試行で解放する。
  - 崩しうる経路: 変換の `Release`。AssetManagement は instance を `IBackendAsset` として解放に渡すので、変換の instance の token が両方の型を実装していないと、解放が黙って抜ける。
- **I3 native の task を待つのは観測者だけ。** 取消された load の遅れた結果は中核が回収する。
  - 崩しうる経路: 変換が中核の task を 2 回待つ、変換の中で例外が出て受け取った token を返さない。
- **I4 native の区間の計測が欠けない。** 始まりと終わりが、成功・失敗・取消で今と同じ回数と順で届く。
  - 崩しうる経路: 変換が観測なしの overload だけを実装する。
- **I5 cache の key と前置きが同じ。** 層・単位・表現が違えば別の key、同じなら同じ key。
  - 崩しうる経路: `GetObjectKey`・`CachePrefix` を変換へ移す所。
- **I6 停止の 3 つの経路が同じ。** 明示 close は待つ。Play 停止と同期の終了は待たない。
  - 崩しうる経路: `StopAndDrainAsync`・`CompletePlayStop`・`BeginSynchronousShutdown` の委譲の取り違え。
- **I7 Scene が残っていれば、解放を成功にしない。** 判定は移した `UnitySceneUnload` の 1 か所。
- 探索した境界: `Runtime/BuildContent/`・`AssetManagement/`・`ContentResolution/`・`Bootstrap/` の製品 code と、`unity/Assets` の test で上の型に触る file（約 40）。未確認: Player の build（変わるのは managed の型の分け方だけなので、本スライスでは流さない。§5）。

### 受け入れ条件

- **AC1（単独のコンパイル）** U-A（3 条件）と、U-B（Runtime の Editor・Player、`Build.Selection`、`Build.Materialization`、`Build.Content` の 5 つ）が、OSM の DLL を渡さずに全て exit 0・エラー 0。U-B の Runtime の source は `Runtime/AssetBuildContracts/` と `Runtime/BuildContent/` の全 `.cs` で、名指しの除外が無い。不合格例: 都合の悪い file を連携の folder へ移して集合を閉じる。
- **AC2（中核が BuildSystem に在る）** `ContentDirectorySession`・`ContentDirectoryLayers`・`ContentUnitSupply`・`IContentNativeDirectory` とその Unity の実装が `Runtime/BuildContent/` に在る。`Runtime/AssetBuildIntegration/` の型は数・層・登録の状態を持たない（field は中核への参照と token だけ）。共通契約に足す型は `UnitySceneUnload` の 1 つだけ。
- **AC3（今の利用の非退行、I1〜I3・I6）** §5 の既存の test が全て成功する。既存の test の変更は、偽の native の型の名前、変換を通す呼び出し、`UnitySceneUnload` に関わる物だけで、期待値と assertion を変えない。有効化を遅らせる Scene の load は、受付の停止・取消済み・どちらでもない、の 3 通りで D10 の優先順の結果になり、どれも native を呼ばない。
- **AC4（instance の解放、I2）** AssetManagement から作った instance を解放すると、載せた層の native の解放が 1 回だけ呼ばれ、close が成功する。同じ token を 2 回解放しても native の解放は 1 回だけで、**その後の close も成功する**（回数だけを見ると、数が負になる誤りを見逃す）。
- **AC5（解放の失敗、I1・I2）** native の解放が失敗した token が在る間、close は失敗し、登録と予約は残る。2 回目の close で解放と解除が済む。
- **AC6（計測、I4）** AssetManagement を通した Scene の load で、native の区間の始まりと終わりが 1 回ずつ届く。失敗でも終わりが届く。取消で呼び手が先に抜けた時は、今と同じく終わりが届かない。
- **AC7（key、I5）** base・上書き・単位の 3 つの登録で、変換が返す key と前置きの文字列が base の版の書式と同じ。key は登録した directory の絶対 path を含むので、書式の骨組みを test に定数で書き、path の所だけを test が埋める。期待値を製品の key を作る処理から取らない。
- **AC8（実 native）** 実の build を登録する既存の統合 test 4 class（§5）が成功する。base と上書きの 2 層、installed の pair の起動と停止、要求時解決、付随する asset を通る。
- **AC9（文書）** 27 章 §2.2 と 13 章・README の、連携部分の型の名前・置き場所・共通契約の型の一覧が head と合う。

- ここでは答えない問いと所有する後続: 単独の利用者へ渡す公開の入口と実際の Play は C2-2。assembly を分けた時に internal をどう見せるかは C3。
- スライス分割の判断: C2 を 2 つに分ける。本スライスは「今の利用の挙動を変えない」、C2-2 は「新しい公開面が正しく動く」で、変更の理由も失敗の仕方も違う。一緒にすると、公開面の差し戻しのたびに、全てのロードが通る分離の差分を読み直す事になる。順は本スライスが先。逆にすると、公開の入口を AssetManagement の型の上に作ってから付け替える事になる。
- 判定定義: AC1〜AC9 を全て満たせば GO。1 つでも満たさなければ NO-GO。
- 停止規則: 進める最低条件を満たし、問いに致命的な反証がなければ GO で終了する。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約: asmdef 参照を足さない。`#nullable enable`。Unity 側で `record` を使わない。破棄されうる Unity の object に `?.`・`??`・`is null` を使わない。test で `Task.Delay`・`Thread.Sleep` を使わない。path は予算内。
- 未決事項: なし

## 3. 責務マップ

行数は見込みで、合否にしない。

| file | 責務 | 変更理由 | 所有・寿命 | 依存 | 行数 |
|---|---|---|---|---|---|
| `BuildContent/ContentDirectorySession` | 1 つの登録の token・処理・後始末を数え、ロードと停止の入口を持つ | 数え方・停止の規則が変わる時 | 登録から解除まで | 同じ folder と UniTask・Unity だけ | 810 → 約 780 |
| `BuildContent/UnityContentDirectoryBackend` | native の口と Unity の実装、token の 3 つの interface | Unity の Content Directory の API が変わる時 | 層が持つ | Unity、共通契約の `UnitySceneUnload` | 131 → 約 155 |
| `BuildContent/ContentDirectoryLayers`・`ContentUnitSupply` | 変えない | — | — | — | 717・785 |
| `AssetBuildIntegration/ContentDirectoryAssetBackend`（新規） | 中核を `IContentDirectoryBackend` に写す: token、cache の key、状態の報告、計測、Scene の設定。install の拡張メソッド 2 つ | AssetManagement の口か中核の口が変わる時 | install ごとに 1 つ。AssetManagement が持つ | 中核、AssetManagement の internal | 約 200 |
| `AssetManagement/AssetManagement.ContentDirectory` | 今 install されている物を読む internal の口を 1 つ足す | — | — | 変わらない | +3 |
| `AssetBuildContracts/UnitySceneUnload` | 移すだけ | — | 状態なし | Unity、UniTask | 52 のまま |
| `tools/unit-closure.ps1` | U-A と U-B の集合のコンパイル | 集合が変わる時 | — | Unity 同梱の csc | 165 → 約 240 |

分割の理由: `ContentDirectorySession` は 500 行を超えたままだが、残る責務はどれも同じ 1 組の数を読み書きする。登録の入口だけを別の file に出す事はできるが、行が移るだけで理由が無い。本スライスで AssetManagement の変換が出て、責務は 1 つ減る。

中核が変換へ渡す値は、読むだけの口で出す: 解決した object の cache の key の文字列と分類、登録全体の前置き、状態の組（生きている token・解除していない層・処理中・失敗した後始末・予約の返却・close の失敗・停止の別）。

## 4. 実装計画

- 順序（commit を分ける）:
  1. `UnitySceneUnload` を `.meta` ごと移す（移動だけ）。
  2. token の interface を足し、中核と native の口を付け替え、変換と拡張メソッドを足す。製品の呼び手と test の偽の native を合わせる。
  3. `tools/unit-closure.ps1` を広げる。
  4. 文書。
- 変更対象: §3 の file、`Bootstrap/ContentDirectory/` の install の 2 か所と `ContentResolution/Directory/` の問い合わせの 3 か所（`using` だけの見込み）、偽の native を持つ test。
- Phase B から Phase A へ差し戻す条件: 数・層・登録の状態を変換に持たせないと通らない。`AssetManagement` の公開面か `IContentDirectoryBackend` の member を変えないと通らない。既存の test の期待値を変えないと通らない。
- 対象外を維持する方法: public の型・member を足さない。層の登録・解決・解除の規則の行を変えない。

## 5. テストとレビュー計画

- 単体テスト（新規 `ContentDirectoryAssetBackendTests`、`OneStarMaker.Tests.Editor`）: AC4〜AC7 と P5・P7 の、下の名指しの test。
- 差し戻し中の起点 `-Filter`: `ContentDirectoryAssetBackendTests|ContentDirectorySessionTests|ContentOverlaySessionTests|ContentSceneLoadObserverTests`
- 判定必須テスト（1 回の限定 run、描画なしの EditMode。判定は XML の class ごとの件数が 1 以上で failed 0）:
  - 中核と変換: `ContentDirectoryAssetBackendTests`、`ContentDirectorySessionTests`（`Tests/Editor/Build` と `Tests/Scene` の 2 つ）、`ContentOverlaySessionTests`、`ContentUnitSessionTests`、`ContentUnitOverlaySessionTests`、`ContentUnitDemandTests`、`ContentUnitReleaseTests`、`ContentUnitPrefetchTests`、`ContentUnitPrefetchReclaimOrderTests`、`ContentUnitSupplyFailureReportTests`、`ContentUnitSupplyProgressTests`、`ContentDeliveryFailureMatrixTests`
  - 使い手: `ContentDirectoryStartupTests`、`ContentDirectoryStartupUnitTests`、`ContentUnitStartupInstallTests`、`ContentUnitOverlayStartupTests`、`BeforeSceneLoadServiceStagingTests`、`PlayerUnitCacheStartupTests`、`ContentUnitStartupSnapshotUnitsTests`、`EditorSnapshotLoaderTests`、`ContentReadinessTests`、`RegisteredDirectoryProviderTests`、`OverlayDirectoryProviderTests`、`ContentRequestLoaderTests`、`AttachedAssetDirectoryTests`、`SceneDirectorContentLoaderTests`
  - AssetManagement: `ContentSceneLoadObserverTests`、`ContentSceneLoadWidthTests`、`AdoptedSceneTests`、`SealedAssetBackendTests`、`AssetReleaseTests`
  - 実 native（AC8）: `OverlayRegistrationIntegrationTests`、`BuildContentDirectoryIntegrationTests`、`RegisteredDirectoryRouteIntegrationTests`、`AttachedAssetDirectoryIntegrationTests`、`DirectoryCellReleaseRetryTests`
- offline .NET の証拠の出所: なし（.NET の検査は変わらない）
- 15 分以上の実行: 上の限定 run だけ。実装 1 回・判定 1 回、各上限 40 分、合計 80 分。近い規模の B-2 の限定 run（475 件、実 build 3 件を含む）は約 11 分だった。patch の run は 1 本 5 分以内。
- 誤った実装の patch（1 本ずつ、名指しの test が赤になる）:

| # | 言明 | 条件 | 名指しの test |
|---|---|---|---|
| P1 | 変換が観測つきの Scene の load を実装しない | AC6 | `SceneLoad_ReportsNativeIntervalOnce` |
| P2 | 変換の instance の token が `IBackendAsset` を実装しない | AC4 | `Instance_ReleasedThroughAssetManagement_ReturnsToItsLayerOnce` |
| P3 | 中核が native の解放の失敗を捕らえた後、後始末に積まずに捨てる（失敗は変換まで届かないので、変換を変えても赤にならない） | AC5 | `FailedRelease_KeepsRegistrationUntilCloseRetry` |
| P4 | 変換の key から層の部分を落とす | AC7 | `ObjectKeyAndPrefix_MatchRecordedFormat` |
| P6 | 中核の instance の token から、D11 の確認を外す | AC4 | `Instance_ReleasedTwice_StillAllowsClose` |
| P7 | 変換が、受付と取消を見る前に設定を拒む | AC3 | `DeferredActivation_StopAndCancellationComeFirst` |
| P5 | 変換の Play 停止が明示 close と同じ待ちをする | AC3 | `PlayStop_DoesNotWaitForPendingLoad` |

- 全回帰ゲート: **流さない。** session を直接使う class のうち、上に無いのは次の 3 組で、理由を付けて外す。`EditorSnapshotCandidateIntegrationTests` と `OverlayFromLocalEditsIntegrationTests`（登録と install の 2 行だけで使い、同じ経路を上の実 native の 4 class が通る。どちらも別の build を足す）、`Tests/Editor/ContentUnits` の明示の case（単位の実機の case で、中核の経路は単位の session の test が通る）。`IContentDirectoryBackend` の偽物だけを使う Scene・Streaming の test は、その interface を変えないので当たらない。偽の native の型の名前だけが変わる test は、コンパイルが見る。
- 操作・実行時・目視条件の検証経路: AC1 は `pwsh tools/unit-closure.ps1` を、一度 Unity で開いた checkout で判定の担当が流す（約 1 分）。ほかは EditMode の test。
- Player: 流さない。Player に入る違いは managed の型の分け方だけで、generic の load は今と同じく参照型の 1 つの interface の呼び出しのまま。Player の両 define のコンパイルは AC1 が見る。
- 未知の操作経路の疎通結果: なし
- 人間の判断が必要な条件: 凍結だけ
- 高コスト証拠: なし
- 判定 C の照合 script の方式: なし
- 機械検査: `contract-audit`（path の予算を含む）、`docs-audit`、AC1 の script。AC2・AC3 の後半・AC9 は `git grep` と `git diff` を判定の担当が読む。
- A0/A1 主担当: Claude（Anthropic）
- 独立レビュー・証拠の監査の担当: 実装の時に、本書の A1・A2 に関わっていない担当を充てる

### 5.1 A2 の独立レビューと A3 の採否

C2-2 と一緒に、base `2927a88a` の clean な checkout と計画の固定 copy で受けた。担当は 2 つ（アーキテクチャゲート、目的レビュー）で、互いの指摘を渡していない。目的レビューの担当は、§1 の目的と利用者の原文だけで先に答え、その回答を記録した後に A0 だけを受けて代替構成を出した。規約・branch 名・文書名は自動で見えていたと申告が在り、根拠には使っていないとの事。

| 指摘 | 採否 | 反映・理由 |
|---|---|---|
| 拡張メソッドから、今 install されている変換に届く口が無い | 採用（止める指摘） | D7・§3。`AssetManagement` に internal の読み口を 1 つ足す |
| instance の二重解放で数が負になり、close が成功しない | 採用（止める指摘） | D11・AC4・P6 |
| P3 は変換を変えても赤にならない | 採用（止める指摘） | 対象を中核の捕捉に替えた |
| key の期待値は path を含み、定数にできない | 採用 | AC7 |
| 「触る class は名指しした」が事実でない | 採用 | 3 class を足し、外す物は理由を書いた（§5 の全回帰の行） |
| 型のエラーに隠れた本文の依存が在りうる | 採用・確認済み | 足りない型の定義だけを足してコンパイルし、残りは `UnitySceneUnload` の 1 件だけだった（§1 の現況） |
| 代替: 型を下の層へ移して共有する | 不採用 | D3。推奨もこの案ではなかった |
| 代替: 中核は登録と解決までで、load は利用者が行う | 不採用 | 使用中に外した参照が黙って壊れるのを、防ぐ事も知らせる事もできない |
| 手元の script の形の違いと、計画の上書きの実登録を、本スライスの凍結の前に試す | 不採用 | どちらの結果でも、本スライスの境界（AssetManagement の型を中核から出す）は変わらない。影響を受けるのは C2-2 の対象と D の知らせ方で、C2-2 の凍結は本スライスのマージの後 |
| C2-2 の呼び出し例で境界を先に確かめる | 採用・済み | C2-2 の公開の面を同時に書き、中核に要る口（照合 1 回の登録、層つきの token）を本スライスの後の小さな追加で済むと確かめた |
| 外部の計画レビュー（PR、`51be59a6`）: 取消済みの要求と設定の誤りが重なった時、今は取消が先に出る | 採用 | D10・AC3・P7。受付の停止の優先順も今のまま保つ |

## 6. Phase B 実装結果

- 実装（§4 の順の 4 commit）:
  1. `UnitySceneUnload` を `Runtime/AssetBuildContracts/` へ移した（`.meta` ごと、移動だけ）。
  2. `ContentDirectorySession` は `IContentDirectoryBackend` をやめ、native の口と token を BuildSystem の internal の型（`IContentAssetToken`・`IContentSceneToken`・`IContentInstanceToken`）で持つ。変換 `ContentDirectoryAssetBackend` と install・問い合わせの拡張メソッドを `Runtime/AssetBuildIntegration/` に足した。製品の呼び手の変更は `using` の追加だけ。新しい test は `ContentDirectoryAssetBackendTests`（9 件。§5 の名指しの 7 件と、AC6 の失敗・取消の 2 件）。
  3. `tools/unit-closure.ps1` を U-B の 5 つまで広げた。
  4. 文書（27 章 §2.2、13 章、README、上位計画 §2.1・§5.1、`BUILDSYSTEM_STANDALONE_ENTRY.md` の検査の行）。
- HANDOFF との差（B 適応。契約・責務配置・公開の面は変えていない）:
  - `IContentInstanceToken` は `IContentAssetToken` を継ぐ。解放の口は asset の token を取るので、継がないと instance を渡す所が実行時の型の検査になり、外れた時に解放が黙って抜ける。
  - 中核が変換へ渡す状態の組と、key の文字列・分類は、名前つきの tuple で返す。専用の型を足していない。
  - native の口の `LoadSceneAsync` は `SceneLoadOptions` の代わりに `LoadSceneMode` だけを取る。有効化を遅らせる load は変換の入口で拒むので、native の側の `allowSceneActivation` の設定は消した（常に既定の true）。
  - `Build.Materialization` の除外は、残す file の一覧ではなく、除く 7 file の一覧で書いた。足した file が黙って検査から漏れないため。集合は上位計画 §5.1 の 8 file と同じ。
- 機械検査（implementation head）: `contract-audit` エラー 0、`docs-audit` エラー 0、`tools/unit-closure.ps1` は 8 つとも exit 0・エラー 0。中核から AssetManagement の型を参照する一時の file を足すと、U-B の Runtime の 2 つが CS0234 で失敗し、後の 2 つは未コンパイルとして失敗した（file は消した）。
- 検査の修正（`bef6dc06` の後。`tools/unit-closure.ps1` だけで、製品の code と test は同じ）: Editor の条件に `UNITY_EDITOR_WIN` を足し、`ContentSha256.cs` の Windows の Editor だけの区間も U-B のコンパイルに入れた。修正の後も 8 つとも exit 0・エラー 0、`contract-audit`・`docs-audit` はエラー 0。その区間に AssetManagement の型の参照を一時的に足すと `U-B.Runtime.Editor` が CS0234 で失敗した（戻した）。EditMode は流し直していない。
- T1（描画なしの EditMode、§5 の判定必須の 36 class。`bef6dc06` までに流した）:

  | run | 集合 | 結果 | 終わり方 |
  |---|---|---|---|
  | 1 | 36 class、529 件 | 失敗 291 件 | 自然終了 |
  | 2 | 同じ。下の直しの後 | 成功 528・失敗 1。既存の 35 class は全て成功 | XML の完成の後の既知の終了 stall で、見張りが止めた（`stall-note.json` が run の出力に在る） |
  | 3 | `ContentDirectoryAssetBackendTests` だけ。下の直しの後 | 成功 9・失敗 0。step は `passed`・exit 0 | 自然終了 |

  - run 1 と 2 の失敗の起点は、どちらも新しい test `ObjectKeyAndPrefix_MatchRecordedFormat` の期待値の誤りで、製品の code は変えていない。1 回目は、検証済みの base の path も大文字に畳むと書いていた（base の版から、検証が持つ字のまま使う）。2 回目は、単位の identity の区切りを `.u.` ではなく `~` と書いていた。
  - run 1 の残りの失敗は、その test が登録を閉じずに抜け、後の登録が `RevisionBusy` になったため（268 件は message に出ている。残る 22 件も run 2 で全て成功した）。新しい test は、途中で落ちても登録を外すように直した。
- 時間: 実装の担当の EditMode は 3 回の合計で 41.7 分（19.3 + 21.5 + 0.9）。A3 で承認した実装の分（1 回、上限 40 分）を、回数でも時間でも超えた。判定 C の上限 40 分を足すと 81.7 分で、A3 の合計 80 分も超える見込み。起動の前の承認は §0 の引継ぎ票に書いた。
- 未実行: 全回帰・Player・実機（§5 のとおり流さない）。誤った実装の patch（P1〜P7）は判定 C で流す。
- implementation head commit: §0 の欄
- Phase B 担当・ベンダー: Claude（Anthropic）

### 動作確認

- 対象 head: implementation head。
- 条件: 利用者の操作は無い。§5 の検証経路のとおり、AC1 は `pwsh tools/unit-closure.ps1`、ほかは EditMode の test で、結果は上に在る。実 native を通る 5 class（AC8 の統合 test 4 class と `DirectoryCellReleaseRetryTests`）も run 2 に入っている。
- 生の観測の保存先・状態: 実装の担当の手元の `TestResults/`（未保存）。判定の証拠には使わない。
- 期待と違う観測: なし
- 未実施: 対象なし（目視・実機の条件が無い）

## 7. Phase C

### レビュー（発見 C・独立レビュー・外部実装レビュー）

| 担当 | 読んだ head | 阻害の指摘 | その他の指摘と扱い |
|---|---|---|---|
| 発見 C（Claude Opus 5.6、新しい session） | `18db5fd8`、修正の差分は `609c51e2` | 0 件 | (1) AC7 の test は path のほかに索引の digest と `LoadableObjectId` も埋める。どちらも製品の key を作る処理から取った値ではないので、AC7 の目的は保たれる。(2) P2・P3・P5 の patch の作り方の注意は、判定 C へ渡した。(3) 作業台の進み具合の記述が古い。Phase D で直す |
| 独立レビュー（Codex `gpt-5.6-luna`、固定入力だけ） | `bef6dc06` | 1 件。決定記録の確認の後に 0 件 | 下の決定記録 |
| 外部実装レビュー（PR。owner は頼んでいない） | `18db5fd8` | 0 件 | P3: `UNITY_EDITOR_WIN` の区間が U-B のコンパイルに入らない。採用し、`609c51e2` で直した |

決定記録（第 1 版、2027-01-02）: 独立レビューの「`AssetManagement.LoadContentSceneAsync` が `ActivateOnLoad` を受付・取消より先に見るので、AC3・D10 に反する」は、阻害としては不採用。その順は base から在り、差分は触っていない。D10 が順を定めるのは変換で、比べる相手は base の中核である。公開の入口の順を変えると、「今の利用の挙動を変えない」という本スライスの問いに反する。指摘した担当は、条文と code で確かめて同意した。

### 判定 C


- 種別: 判定。**GO**（2027-01-02。AC1〜AC9 を全て満たす）
- 対象: 引き継いだ commit `8ffcd88c7c6c14c390c9d284e23450826b5db885`（implementation head との差は本書だけ）。ローカルの tag `evidence/buildsystem-standalone-c2-1/1`
- 使用した evidence bundle: §0 の判定用の取得案内
- 構造適合: §3 の責務マップと合う。asmdef・package・設定の差分は無い
- 現在の問いを阻害する findings: なし
- 後続スライスへ移送する findings: なし
- 限定 run: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -Filter '<§5 の 36 class の名前を | でつないだ 1 本>' -OutputRoot <空の directory> -MaxMinutes 40`。1 回、19.0 分。529 件すべて成功（failed・skipped・inconclusive 0）、step は `passed`・exit 0、自然終了。36 class が全て 1 件以上で、余分な class は無い。`ContentDirectorySessionTests` は `OneStarMaker.Tests.Editor` が 61 件、`OneStarMaker.Tests` が 5 件（名前空間は同じで、assembly が違う）
- 誤った実装の patch: 1 本ずつ、同じコマンドで `-Filter ContentDirectoryAssetBackendTests -MaxMinutes 5`。どれも 9 件が走り、自然終了。戻した後に `git diff --exit-code` が 0 で、file の bytes も元と同じ

  | patch | 条件 | 名指しの test の失敗（message の要点、`ContentDirectoryAssetBackendTests.cs` の行） | 失敗の数 | 所要 |
  |---|---|---|---|---|
  | P1（書き直し） | AC6 | `SceneLoad_ReportsNativeIntervalOnce`: 先頭が `observe native-started` のはずが `base load-scene`（45） | 3 | 0.9 分 |
  | P2 | AC4 | `Instance_ReleasedThroughAssetManagement_ReturnsToItsLayerOnce`: 破棄の通知の後に `overlay release` が無い（101） | 3 | 0.9 分 |
  | P3 | AC5 | `FailedRelease_KeepsRegistrationUntilCloseRetry`: 失敗した後始末の数が 1 のはずが 0（144） | 1 | 0.9 分 |
  | P4 | AC7 | `ObjectKeyAndPrefix_MatchRecordedFormat`: 上書きの登録の key に `~overlay:` の部分が無い（215） | 1 | 0.9 分 |
  | P5 | AC3 | `PlayStop_DoesNotWaitForPendingLoad`: Play 停止から戻った時に解除の記録が無い（248） | 1 | 0.8 分 |
  | P6 | AC4 | `Instance_ReleasedTwice_StillAllowsClose`: 生きている数が 0 のはずが -1（126） | 1 | 0.8 分 |
  | P7 | AC3 | `DeferredActivation_StopAndCancellationComeFirst`: 取消済みで `OperationCanceledException` のはずが `ContentDirectoryException`（271） | 1 | 0.8 分 |

  - P1 は最初の 1 本が空振りした（0.4 分、コンパイルエラー。赤に数えない）。観測つきの overload を型から消したので、変換の具体型を 5 引数で呼ぶ別の test（`ContentDirectorySessionTests.Reclaim.cs`）がコンパイルできなかった。言明を変えずに、その overload を `internal` にして interface の実装から外す形へ 1 回だけ書き直した。元の patch と run も bundle に在る。
  - P1 と P2 で一緒に落ちた test は、同じ誤りに触れる物（P1 は AC6 の失敗と取消の 2 件、P2 は instance の解放の 2 件）。
- 既知の終了 stall で止めた run: なし
- 受け入れ条件ごとの根拠:
  - AC1: `tools/unit-closure.ps1` の 8 つが全て exit 0・エラー 0。U-B の Runtime は 2 つの folder の全 `.cs`（57 file）で、除外の指定が無い。`contract-audit`・`docs-audit` もエラー 0
  - AC2: 中核 4 file の置き場所を `git ls-files` で確かめた。連携の型の field は session への参照と、包んだ token だけ。共通契約に増えた型は `UnitySceneUnload` だけ（内容の変更なしの移動）
  - AC3: 限定 run と P5・P7。既存の test の差分は `using`、偽の native と token の型、変換を通す呼び出しだけで、期待値は同じ（assertion の行の変更は、`GetObjectKey` を変換越しに呼ぶ 2 か所だけ）。`ContentDirectoryLayers`・`ContentUnitSupply` に差分は無い
  - AC4: 名指しの 2 件の成功と P2・P6
  - AC5: 名指しの 1 件の成功と P3
  - AC6: 成功・native の失敗・取消の 3 件の成功と P1
  - AC7: 名指しの 1 件の成功（期待値は test の中の定数の書式）と P4
  - AC8: 統合 test の 4 class（5 件）が成功
  - AC9: 27 章 §2.2・13 章・README の型の名前、置き場所、共通契約の型の一覧が head と合う
- 判定必須のうち未実行: なし
- 検証の後に head が変わった場合の再利用: なし
- 費用: 判定の Unity の起動は 9 回（限定 run 1、patch 8）、合計 25.3 分。実装の担当の分を含む限定 run の累計は 60.7 分で、owner が承認した範囲に収まる
- 残るリスク: Player は流していない（計画のとおり。両 define のコンパイルは AC1 で見た）。Mac・Linux の Editor だけの区間は AC1 の対象外。全回帰は流していない
- 担当・モデル: 判定と実行は同じ担当。Claude Opus 5.6（Anthropic）。実装・レビューとは別の session。実装の担当とは同じ系列なので、共通の盲点がありうる

### 全回帰ゲート

- 状態: 流さない

## 8. 証拠の監査（C'）

- 状態: 独立レビュー 完了（結果は §7 の表）、証拠の監査 完了
- 証拠の監査: **PASS**（2027-01-02、1 巡目）。阻害の指摘 0 件、後続へ送る指摘 0 件
- 使用した blind bundle: §0 の監査用の取得案内。所見・結論の混入は無いと担当が確かめた
- 確かめた事: 128 file の sha256 と size が全て一致。限定 run は 36 class・529 件で、失敗・skip・Inconclusive 0、step は `passed`・exit 0、自然終了。patch は言明の誤りだけを入れ、名指しの test がその理由で赤になった。P1 の最初の 1 本はコンパイルエラーで、赤に数えていない。AC1〜AC9 を全て満たす
- 監査できなかった範囲: test の再実行、Player、実機、全回帰（計画の対象外）
- 独立性: 計画・実装・レビュー・判定と別の新しい session で、固定した入力だけを渡した。独立レビューと同じモデル（Codex `gpt-5.6-luna`）だが、会話と所見は渡していない。実装・判定とは別の系列

## 9. Phase D

- C / C' の突合: AC1〜AC9 と P1〜P7 の全てで、判定 C と監査の結論が一致した。未解決の阻害の指摘は無い
- マージ判断: owner が 2027-01-02 に、判定 C の GO・監査の PASS・未解決の阻害の指摘なし・CI の成功を条件に、進行役のマージを承認した
- harvest: 13 章・27 章・Assets README・上位計画 §5.1 は実装の commit で済み。Phase D で、token の二重解放の規則（13 章）と、進み具合（上位計画・作業台の案内）を足す
