# 13. リソースシステム + メモリバジェット設計

> ステータス: AssetResidentCache（常駐キャッシュ）実装済み。テレメトリ配線 / 品質降格 / Editor 概算ツールは次パス

---

## 目次

1. [目的](#1-目的)
2. [決定事項サマリ](#2-決定事項サマリ)
3. [設計思想](#3-設計思想)
4. [レイヤー構成](#4-レイヤー構成)
5. [Interface 設計](#5-interface-設計)
6. [AssetType / QualityLevel](#6-assettype--qualitylevel)
7. [AssetDescription 汎用化](#7-assetdescription-汎用化)
8. [メモリバジェット](#8-メモリバジェット)
9. [キャッシュ戦略](#9-キャッシュ戦略)
10. [バジェット超過フロー](#10-バジェット超過フロー)
11. [メモリテレメトリ](#11-メモリテレメトリ)
12. [STG 向け簡易実装](#12-stg-向け簡易実装)
13. [施行 (T9-T15)](#13-施行-t9-t15)
14. [トレードオフ記録](#14-トレードオフ記録)
15. [将来拡張](#15-将来拡張)
16. [受け入れた前提と制約](#16-受け入れた前提と制約)

---

## 1. 目的

- プロジェクト毎に **メモリバジェット** を定義し、カテゴリ別に予算管理する
- **AssetKey.AssetType** にアセット種別メタを保持する
- 将来パスで **LFU + 時間減衰キャッシュ** を運用し、頻繁に使うものを保持・使わないものを解放する
- **Mesh LOD** と **Texture Mip** を独立に interface 化し、将来の高度なストリーミング（MeshShader 等）に対応する
- キャッシュの使用状況を **テレメトリ** に統合する

---

## 2. 決定事項サマリ

| 項目 | 決定 |
|---|---|
| LOD 制御 | Unity 標準 LODGroup を土台。`ILodProvider` interface で抽象化 |
| Mip 制御 | Unity Texture Streaming を土台。`IMipStreamingProvider` interface で抽象化 |
| LOD と Mip | 独立 interface として分離（制御対象が異なる） |
| キャッシュ戦略 | LFU + 時間減衰（halfLife = 300s）。カテゴリ別バジェットプール |
| バジェット定義 | ScriptableObject + AppConfig Override |
| 概算メモリ | 精度は追求しない。参考値として記録。Editor バッチツールで算出 |
| STG 向け実装 | Full / Unloaded の 2 段階。品質降格は将来有効化 |
| QualityLevel | 4 段階定義（Full / Reduced / Minimum / Unloaded）。STG では Full/Unloaded のみ使用 |
| 現行コア | `IAssetManagement` + `AssetRegistry` でスコープ付き寿命管理。Addressables 型は公開 API へ出さない |
| キャッシュ配置 | **常駐キャッシュ方式**。`AssetManagement` 内に統合し、refcount 0 のアセットを `AssetResidentCache` に退避。独立 `IResourceCache` レイヤーは不採用 |
| バジェット計上 | **キャッシュ内 (refcount 0) のみ**。使用中アセットは計上しない。**総メモリ上限は保証しない**（責務はスコープ設計側） |
| キャッシュ対象 | `LoadAssetAsync` / `LoadAppAssetSync` のアセットのみ。**シーンと `InstantiateAsync` のインスタンスは対象外** |
| バジェット未定義の AssetType | キャッシュせず即解放（明示オプトイン方式。バジェットを定義しない限り従来挙動） |
| 公開 API | `IAssetManagement` に Content Directory 用の型付き Object / Scene / Prefab 入口を追加。既存 Addressables API の署名と既定挙動は維持 |
| テレメトリ結合 | `AssetResidentCache.GetSnapshot()` をテレメトリ層がポーリング（配線は次パス）。AssetManagement にリアクティブ依存（R3）を持ち込まない判断 |
| 配信 cache | transport の取得・検証・disk budget・保持の記録（根・利用の順・予算）・物理削除は DIST が所有。`AssetResidentCache` のメモリ budget と混同しない |
| 要求時解決 | `Runtime/ContentResolution/` の任意の層が、要求に対する候補の探索と由来の記録を持つ。`IAssetManagement` に member を足さず、所有と解放は既存の API のまま。この層を使わない AssetManagement と BuildSystem の単独利用は変わらない |

### Unity 6.6 Content Directories の実証済み境界

Unity `6000.6.0f1` の direct Content Directories API は、隔離した最小 fixture と
Standalone Windows Player（Mono、High stripping）で、root・asset・additive Scene の
build、登録、load、unload、release、unregister、欠損 directory からの再試行、別 path
への移設が成立した。Content build report の `ScriptsOnlyCache.yaml` は
`BuildPlayerOptions.previousBuildReportDirectories` の入力として受理された。

これは BuildSystem の backend 候補を認めた限定実証であり、現行
`IAssetManagement` / `AddressableBackend` を置き換えた事実ではない。後続の BS4 では、
本番 SceneResource graph から選択した content と Windows x64 IL2CPP / High stripping Player を
同じ build identity で対応付け、directory 登録、論理初回 Scene、代表 Prefab、明示 close までを
実 Player で確認した。HTTP 配信、処理中 native load の取消、全 incremental matrix は未実証である。
要求取消は native abort と同一視せず、発行済み処理の終端を単一 owner
が受け取ってから資源を解放する設計を後続 runtime backend の条件とする。

BS2b の Editor build 経路は、成功した選択 plan と materialization snapshot から
Scene・Prefab・Texture の Content Directory を生成する。成果物内の単一
`BuildContentRoot` が logical key・表現・Unity loadable ID の対応を保持する。
BS3 では、この root を Runtime で検証・索引化し、移設先 directory から型付きで
load・解放・unregister する経路を追加した。通常 Play は directory。Addressables backend は明示互換口として残る。

directory session が Unity 登録 handle、発行済み native 処理、root、unregister を所有する。
`AssetManagement` は `AssetOwner` 台帳と resident cache の唯一の owner であり、
directory 由来の token が session 利用権を保持する。caller の取消は native abort ではない。
発行済み処理が終端してから、不要になった成功結果と依存資源を回収する。明示 close は
新規受付を止めて処理を drain し、live owner/Prefab instance が残れば `ResourcesInUse`
として登録を保ち、解放後の再試行を許す。cache entry も解放前は revision の利用中とみなす。
生きている token の数は session だけが数え、解放済みの token をもう一度解放しても何も起きない（asset・instance・Scene とも）。2 回数を減らすと数が負になり、使用中の物が無いのに以後の明示 close が `ResourcesInUse` のままになる。
backend は load のたびに entry の `LoadableObjectId` から新しい `Loadable<Object>` を作り、返す token がその個体を持つ（型の不一致で捨てる時は作った個体を解放する）。
そのため同じ解決済み entry を、Load の handle・resident cache・Instantiate の copy の複数の持ち手が同時に（native の load の途中を含めて）持て、ある持ち手の解放・追い出し・型の不一致の後始末は、他の持ち手の asset とその依存（material・texture）を落とさない。
session は Object・Scene・Instantiate の native の task を 1 つの観測者だけが 1 回 await し、結果を呼出し側へ渡せたかで持ち主を一度で決める。取消が先に勝った結果は観測者が終端で解放し、その後の drain と close は終わる。
実 integration の `BuildContentDirectoryIntegrationTests.SameEntryHeldByManyHoldersLoadsAndReleasesIndependently` と `ContentDirectorySessionTests`（取消の経路）が Editor 6000.6.9f1 で確かめる（U12、[実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「同じ `Loadable` を載せたまま、もう一度 load する（Editor、6000.6.9f1）」）。
測っていない: Player、Domain Reload 有効の Play、Unity の他の版、archive、sub-asset、同じ Scene の entry の二重 load。

`ContentRevisionGate` は identity+target と正規化 absolute path の双方について、
同一 process の token と同一 Windows user の process lease を束ねる。登録側は shared read lease を
session の reservation から drain / unregister 完了まで保持し、削除側は exclusive lease を
物理削除の成功または失敗が確定するまで保持する。待ち合わせはせず、競合は busy、
lock I/O failure は fail closed とする。別 Windows user、非 NTFS cache、外部 tool による変更は保証範囲外である。
検証済み snapshot は所有 token ではないため、session は reservation 取得後、native 登録前に
receipt、manifest、全 files を再検証する。`AssetManagement` は従来どおり owner 台帳と
resident cache を所有し、DIST の利用台帳を別に作らない。
通常の Play 停止は Runtime `ReleaseAll` のあと、同じスタックで同期の play-stop 完了が終わる。
directory Scene は `ReleaseSceneTokenAfterPlayStop` で token だけ返し、`ReleaseSceneAfterUnityShutdown`
は使わない。native `UnloadSceneAsync` も Addressables `UnloadSceneAsync` も呼ばない。
完了は受付停止、cache 退避、unregister、OS read lease 解放であり、`StopAndDrain` も pending native
も待たない。`UniTask.GetResult` で待たない。明示 close は新規受付を止めて `StopAndDrain` し、
残 Scene を unload する。live owner/Prefab instance が残れば `ResourcesInUse` として登録を保ち、
解放後の再試行を許す。cache entry も解放前は revision の利用中とみなす。Play 停止と明示 close を
同じ「完全 drain」として書かない。

#### base と上書きの登録契約（S2-2 で定めた。強制は internal の登録の口にあり、起動から呼ぶ（S3-4b））

開発時の Editor の Play と遊べる Player で、取得した目的 build（base）に手元で build した上書きを重ねる時の文である。
上書きの作り方は [18 章](18-asset-description.md)「上書きの build と逆引き（現況）」、実測は
[実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md) の 2 つの上書きの節と、6000.6.9f1 の測り直しの節と、部分 checkout の上書きの節と、Windows の Player の上書きの節。load の後の登録の native の実測は、同じ文書の「load の後の登録」の節と、同じ revision から別々に build した directory を load の後に足した「同じ revision の単位を load の後に足す」の節。単位に分けた base に上書きを重ねた実測は同じ文書の「単位の base に上書きを重ねる（Editor、6000.6.9f1）」の節。
「禁止」は未測定のため契約で塞ぐ意味で、後続が測れば解ける。

**強制する実装（S3-2）:** internal の `ContentDirectorySession.RegisterVerifiedWithOverlay(VerifiedInstalledRevision, overlayPath, overlayIdentity)` が、
下の順序・個数・時点・照合・解除の順を呼び手に書かせずに守る。1 つの session が層（base と任意の上書き 1 つ）を順のある列
（`ContentDirectoryLayers`）で所有し、`AssetManagement` は今までどおり session を 1 つだけ install する（2 件目を拒む）。
token・発行済みの処理・失敗した後始末は層をまたいで session で 1 組だけ数え、`ContentRevisionGate` は層 2 つを 1 件の登録として予約する
（どちらの層の path・revision の削除の許可も拒み、層どうしの path か revision の重複は予約の前に拒む）。
失敗は例外で返し、base だけの session を返さない。製品で呼ぶのは起動（`AbstractApplicationInitializer`）だけで、config に上書きの key がある
Editor の directory Play と遊べる Player（S4-2）で、検証済みの base（installed の pair）に対してだけ呼び、その例外を握らず起動の失敗にする（base だけの登録へやり直さない。
[04 章](04-app-startup.md#47-設定の読み込みappconfig) §4.7「上書きの起動の設定」）。key を置くのは SampleGame の Play の入口の経路 Built + local edits、
遊べる Player を起動する SampleGame の menu、自分で作った上書きを渡す別の host の入口である（[35 章](35-declared-play-path.md)「宣言からの Play 経路」）。
強制を確かめた設定は、Domain Reload 無効の Play、同じ PC・同じ `Library` で作った base と上書き、要求時解決の loader の経路で、
製品の build 経路の base（build → publish → install → 検証）と上書き（逆引き → 上書きの build）を実機で登録・読み・解除した。S3-4b で、SampleGame の
実 Editor の Play ボタンから起動の登録までを、Domain Reload の無効と有効の両方で通した（上書きの Play → 停止 → 再 Play で 2 回とも登録が成功した）。
上書きのために足した public の値と面（`ContentSourceKind.ContentOverlay`、`ContentAcceptanceBasis.RecordedBaseMatch`、
`ContentCompatibilityFactKeys.OverlayBase*`、`ContentCompatibilityMismatch.OverlayBaseFactMissing`、`ContentDirectoryFailureCode.OverlayBaseMismatch` /
`OverlayBaseMissing`、`BuildContentRoot.OverlayBase` と `BuildContentOverlayBase`）は、program の S3-4b の縦断の実証まで暫定としていた。
S3-4b は見直しの条件（program §5.3）に当たらずに縦断を実証したので暫定を解き、上書きの方式を見直す時にだけ外す。

- **順序:** base を先に、上書きを後に登録する。逆の順では base の版が出た（実測）。
- **個数:** base 1 つと上書き 0 か 1 つ。編集が増えたら、和集合の編集で上書きを作り直す（2 つ以上は未測定のため禁止）。単位に分けた revision（下の「単位に分けた revision の登録」）は、選んだ単位とその祖先の組を base の代わりに 1 回の口で登録する。その session にだけ、同じ索引のまだ登録していない単位を後から足せ（下の「単位の追加」）、上書きを 1 つ重ねられる（下の「単位の base に重ねる上書き」。2 つ以上と積み直しは同じく禁止）。
- **時点:** 両方の登録を、最初の Scene と asset の load より前に終える（load の後の登録は禁止。製品の口を通さない native の登録を Editor で測った実測はある（実測の事実の「load の後の登録」「同じ revision の単位を load の後に足す」。後者では、後から足した directory が起動の時に重ねた上書きの版を root の要求から隠した）が、製品の経路では確かめていない）。例外は、単位に分けた revision の session に、同じ検証済みの索引の単位を足すことだけである（S4-4b-2 が禁止をこの範囲に限って解いた。下の「単位の追加」）。単位の session に上書きの層を足す口も、最初の load の前だけ通る（下の「単位の base に重ねる上書き」）。base・上書き・directory の path の session の層は登録の口の引数だけで決まり、層を足す member を持たない（呼ぶと `InvalidConfiguration`）。層を外す member はどの session にも無い。
- **同じ id の物:** 上書きの登録中は、上書きにある id の物の base の版を選べない。どちらの root から引いても上書きの版を得る（実測。製品の既定の制約として受け入れた）。
- **logical key の解決:** (logical key, kind, 実効の表現) の単位で層を選ぶ（設計上の規則で、実測には依らない）。要求の表現を上書き → base の順に引き、
  どちらにも無く要求の表現が `Full` でなければ `Full` を同じ順に引く（表現を指定しない要求は `Full` だけ）。key だけの単位にすると、
  上書きに片方の表現だけがある時、編集と関係の無い他方の表現の要求が 1 directory の時より後退する。上書きにだけある root もこの規則で上書きから読む。
  移動した Scene の id は変わらない（6000.6.9f1 の実測）ので、同じ id の規則でも key の規則でも上書きの版が出る。rename は測っていない。
- **id による影:** 上書きの root のどれかの entry と native の id（Scene の id か Object の `LoadableObjectId`）が同じ base の entry は、
  base の層から除く。native の load は directory を指定せず id で読むので、その entry を base から読んでも上書きの版が出て、
  record と base の pin が嘘になるため（例: 表現の tag だけを変えて上書きを作った asset）。影の entry は loader でも `IAssetManagement` の
  content 入口でも base から引かれず、content 入口は要求の表現の base の entry を影で除いた上で別の表現を選ぶ時に `EntryMissing` で拒む
  （表現を読み替えたい呼び手は `Full` を明示する。loader は採った候補の表現で呼ぶ）。影が見るのは上書きの **root の entry** だけで、
  上書きに依存として入った同じ id の物は影にならない。その物と、base の root が参照する依存の版は record に出ない（S4-3）。
- **重ねてよい組み合わせ:** 上書きは、作った時に記録した base の identity（contentSet・revision・target・transport manifest の bytes の SHA-256）と宣言の名前が一致する base にだけ重ねる。
  この宣言の名前は base を build した宣言の物で、上書きの選択を作った宣言の名前とは違ってよい（[35 章](35-declared-play-path.md)「共有ビルドの供給と利用目的」）。
  上書きの build が root（`BuildContentRoot.OverlayBase`）に base の記録・上書き自身の contentSet・build した Editor の Unity の版を書き、
  登録は予約の中で base を検証し直してから base → 上書きの順に native へ登録し、上書きの root の記録と base の検証済みの値
  （`VerifiedInstalledRevision` と base の root の宣言の名前）を 5 欄とも ordinal で比べる。合わなければ `OverlayBaseMismatch`（違う欄の名前を理由に書く）、
  記録の無い root は `OverlayBaseMissing`、記録を持つ root を base や単独の directory として登録すると `InvalidRoot` で、どれも load を受け付ける前に
  上書き → base の順に巻き戻す。digest は小文字 16 進 64 字（receipt の `manifestSha256` と同じ形）で、上書きの build はこの形でない値を report の前に拒む。
  検証済みでない base（`directoryPath` の明示、Player に同梱した directory）には重ねられない。照合が保証するのは「記録した base 以外に重ねない」ことで、
  記録は上書きの build の呼び手が渡した値の写しなので、上書きがその base の内容から作られたことは保証しない。単位に分けた base では、digest の欄は索引 `revision.json` の SHA-256 で
  （欄の意味は「base の revision の入口の file の SHA-256」。下の「単位の base に重ねる上書き」）、目的 build の記録を持つ上書きと単位の base、単位の記録を持つ上書きと目的 build の組は、この欄で `OverlayBaseMismatch` になる。
- **解除:** Play の終わりまで両方を保持し、どちらから載せた物も全て離してから、上書き → base の順に解除する。途中の解除と base を先に解除する順は禁止（後から登録した側の解除が、先に登録した側から載せた物を Error なしに壊した実測がある。load の後に足した directory の途中の解除も、その登録の後に先の directory の root の id から要求して保持した物を Error なしに壊した）。
  明示 close と自動の解除は、どちらの層の token・処理・失敗した後始末が残る間もどちらの層も解除しない。Play 停止だけは今までどおり token を待たない。
  どの経路も層の列の 1 つの method（`TryUnregisterAll`）で逆順に 1 層ずつ解除し、上書きの解除が失敗したら base を解除せず、成功した層は再び解除せず、
  全ての層を解除してから予約を返す。登録の巻き戻しと Play 停止で解除が失敗した層の列は、process に 1 つの再試行として保留し、次の登録が native の登録の前に走らせる
  （失敗すれば登録を拒む）。解除しない 1 層の登録と OS の read lease は、Play に入る時の domain reload でも Play の中の compile の reload でも消え、その後の登録・解除・削除の lease が成り立った（S4-4c、測った範囲は下の「測った設定」）。この方式を変える証拠は無いが、複数の層・Scene・複数の directory・非同期の install と reload の競合では確かめていない。
- **範囲:** 単位に分けた base に重ねるのは Editor の Play だけである（遊べる Player の上書きは Player 自身の build の install だけを base にし、単位の base を受けない）。上書きを重ねるのは Editor の Play と、Windows の遊べる Player（`content:playerKind` = `playable`）に installed の pair（Player と同じ build の検証済みの revision）を渡した起動だけである（S4-2 で Player の禁止をこの範囲で解いた）。遊べる Player では上書きの digest の key が必須で、native の登録の前に Player が digest を取り直して比べる（[04 章](04-app-startup.md#47-設定の読み込みappconfig) §4.7「上書きの起動の設定」）。動作確認の Player（`smoke`）と、installed の pair の無い Player（同梱の directory）には重ねず、起動の失敗にする。この上書きの base は Player と同じ build の revision に限る。この起動では content 入口が層の選び方と id による影を守る。上の順序・個数・時点・照合・解除は Player でも同じ口が守る。
- **実体の重複:** 上書きの root と base の root の両方が直接参照する共有 asset は実体が 2 つになり、状態を持つ asset（参照の同一性で共有する ScriptableObject 等）は別の実体に分かれる。上書きの build は、`Assets/` の下の該当 asset の一覧を preflight に出す（実測で一覧と実体の数が合った）。
- **上書きの中身:** 上書きの root は build の時の手元の版で作られる。渡していない手元の編集も、上書きの root が直接参照していれば入るので、同じ Play に同じ asset の 2 つの版が出うる（実測）。
- **作り直せない root:** 手元の編集の影響を受けるが手元の source で作り直せない root（[18 章](18-asset-description.md)「上書きの build と逆引き」の計画の分類。呼び手がその集合を認めた時だけ上書きが作られる）は、上書きに版を持たない。その root の entry は base から載り（record は base を指す）、その root が直接参照する asset は base の build の時の bytes で出る（Scene の直接参照は Scene のある directory の中で解決される。合成 fixture、製品の build 経路、6000.6.9f1 の実測）。同じ asset を直接参照する root が上書きに入っていれば、同じ Play に手元の版も出る（上の「上書きの中身」と同じ性質）。上書きにある id の物をこの root から id で引いた時の版は、上の「同じ id の物」と「id による影」のとおりで、この root のための別の規則は無い。
- **Scene に置いた prefab の編集:** Scene に置いた prefab の instance（入れ子を含む）を編集した時、同じ `Library` の差分 build が古い Scene の出力を再利用する不成立は、Unity 6000.6.3f1 の修正（UUM-151103）で解消し、S2-2b で入れた Scene の `.meta` の印は外した（S2-2c）。印を書く Scene が開いていると build が止まる制約も無くなった。契約は [18 章](18-asset-description.md) §4「Scene に焼き込む prefab と model の編集」、実測は [実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)。
- **測った設定:** Domain Reload 無効の Play、同じ PC・同じ `Library` で作った base と上書き。prefab の証拠は variant・override・unpack の無い instance に限る。
  native の登録は Play を終えても Unity が自分では解除せず（Domain Reload の有無によらない）、script の reload の後は一覧が 0 件になった。
  Domain Reload 有効の Play は S3-4b が入口から確かめた。製品は Play の終わりに解除するので、停止の後の Edit mode で native の一覧は 0 件で、次の Play で
  登録と read lease の取り直しが成功した（上書きなしと上書きあり。SampleGame の実 Editor、6000.6.9f1）。製品が解除しない 1 層の登録（保留つきで残した物、token ごと残した物）は、Play に入る時の reload（Domain Reload 有効）でも
  Play の中の compile の reload（Recompile And Continue Playing）でも、native の一覧・OS の lease の file handle・gate の予約と保留が全て消え、同じ directory の次の登録と解除の後の削除の lease が成り立った（S4-4c。窓のある Editor、合成 fixture 1 つ、上書きの無い 1 層。Play の中の compile の後も Play を続けて安全かは保証しない）。別の PC の base は S4-3。
  Player: 1 台の PC・同じ `Library` で base → Player（base の build report を渡す）→ 上書きの順に build した、IL2CPP・managed stripping High・development build でない Windows の Player を `-batchmode`（graphics の device あり）で起動し、合成 fixture・base → 上書きの順で、製品の登録の口・検証と起動を通さずに測った（S4-0）。上書きだけが使う script の型は、base が使う型と同じ assembly にあり Player に残っていた。
  製品の口（S4-2）: 同じ PC の別の checkout（別の `Library`）で build した遊べる Player と base（installed）に、手元の checkout で build した上書きを SampleGame の menu から重ね、窓を出した通常の起動で、実データ（`spring-full`。Title の Scene・UICommon・SceneResourceMap の編集を含む）を上書きの版で読み、Title から操作を続けて窓を閉じて exit 0 で終わった。digest の不一致・key の欠け・別の base の記録・同梱の directory・`smoke` は、どれも UICommon を読む前の起動の失敗（exit 1）だった。script の差を製品の口で確かめたのは field を足す時だけで、Player に無い型を上書きが使う時は確かめていない。実測は [実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「Windows の Player での上書きの登録（6000.6.9f1）」「別の `Library` の上書きと script の field の差（Player、6000.6.9f1）」「遊べる Player に製品の口で上書きを重ねる（6000.6.9f1）」。

**単位に分けた revision の登録（S4-4b-1。要求の時点の追加は S4-4b-2）:** 1 つの revision を単位に分けて build した物（[18 章](18-asset-description.md) §4「単位に分けた build」）は、
最初の load の前に、internal の `ContentDirectorySession.RegisterVerifiedUnits(VerifiedRevisionUnits)` で bootstrap の組（呼び手が選んだ単位とその祖先）を登録し、
その後は下の「単位の追加」だけで単位を足す。呼び手は起動（`AbstractApplicationInitializer`。単位の起動の key がある Editor の Play で、internal の `ContentUnitStartup.Install` が組を登録し供給を付ける。[04 章](04-app-startup.md) §4.7「単位に分けた revision の起動の設定」）と Play の検証の driver である。
要求時解決は単位の session にも route を作る（下の「登録した directory の供給元」の「単位に分けた revision の供給元」）。

- **組の検証:** `InstalledRevisionUnits` が、呼び手の pin した索引の digest で cache の索引の写しを照合し（写しを根拠にしない）、選んだ単位の祖先が全て組に入っていること、
  各単位が installed で receipt の manifest の digest が索引と同じこと、identity が索引の revision と単位の名前から作った値と同じことを確かめる。
  登録の予約の中で全ての単位を検証し直し、欠けか不一致があれば native の登録の前に失敗する（一部の単位だけで登録しない）。
- **順序と時点:** 単位の木の親 → 子、同じ深さは名前の ordinal 順で登録する。順を変える口は無い。bootstrap の組は base と同じく最初の load の前に 1 回の口で登録する。
  後から足した単位を含め、解除は Play の終わりに層の列の逆順（最後に足した単位が先）で、上の「解除」の規則がそのまま当たる。祖先は常に子より先に足すので、逆順は常に子 → 親になる。
- **identity と役割:** 単位の identity は `<revision>.u.<unit>` である。今の口（installed の pair の `RegisterVerified`、管理下の path の `Register`、上書きの層）は、
  identity が単位の形（`.u.` を含む）の directory を native の登録の前に `InvalidConfiguration` で拒む（索引との結び付きを迂回させない）。単位の口（`RegisterVerifiedUnits`）に上書きを渡しても
  `InvalidConfiguration` で拒み、単位の session に上書きを足すのは下の「単位の base に重ねる上書き」の口だけである。層は役割（base・上書き・単位）を持ち、上書きの判定を層の数で決めない。単位の session の `BuildIdentity` は revision、`VerifiedRevision` は null で、
  組は `VerifiedUnits` に持つ。単位に分けない session の `BuildIdentity`・`Declaration`・cache の prefix と key・上書きの判定は今までと同じである。
- **要求の答え:** 1 つの `(logical key, kind)` の全ての表現は 1 つの単位にあり、root の key は単位の間で重ならない（build と索引の読みが守る。[18 章](18-asset-description.md) §4）。
  key の単位を索引で決め、その単位の層の中だけで今の規則（要求の表現 → `Full`）で引くので、答えは登録した単位の集合と順に依らない。key の単位が登録されていなければ
  `EntryMissing` で、理由に単位の名前を書く（`The entry is in unit <unit>, which is not registered; ...`）。登録は native の登録の後に、各単位の root の identity が層の identity と同じこと
  （`ContentDirectoryIndex.TryCreate`）、root の entry の `(logical key, kind, representation)` の集合が索引のその単位の一覧と等しいこと、単位の root の entry の native の id
  （Scene の id か `LoadableObjectId`）が他の単位の root の entry と重ならないことを確かめ、違えば巻き戻して失敗する。
- **保証しないこと:** root でない物（祖先の単位の持ち主の asset を子が直接参照した写し、持ち主の無い asset、script をまとめた file）は各単位に写り、単位の間で native の id が衝突しうる。
  示したのは、同じ source の状態から 1 回の build で作った単位の間で値が等しいことまでで、実体の同一性は保証しない。状態を共有する物は持ち主の単位の root にして、子の単位は key で引く。
  祖先の root の asset を子が直接参照する形では、子を足した後に祖先の root の key から載せた物が子の写しの新しい実体になりうる（全単位を起動の時に登録した場合も子の写しが後に登録される）。値は同じで、状態を持つ物をこの形に置くことは保証しない。
  公開の `AcquireAsync` で取った bootstrap の組は、取得の終わりから登録までの間は追い出しから守らず、登録の予約の中の再検証で検出するだけである（下の「単位の索引と取得」）。要求の時点の追加は取得の lease でつなぐ（下の「単位の追加」）。
- **測った設定:** Domain Reload 無効の Editor の Play、`-nographics`、同じ `Library` で build した合成 fixture 1 つ、手元の directory の取得元。祖先の root を key で引いた物と子の単位の Scene が key で引いた物は
  同じ実体で状態を共有し、取っていない単位の Scene と asset の要求は、供給を付けない session では `EntryMissing` で、close の後の native の一覧は 0 件だった（[実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)
  「製品の経路で単位を作って載せる（Editor、6000.6.9f1）」）。要求の時点の追加の測った設定は下の「単位の追加」。Domain Reload 有効の Play、reload をまたぐ寿命、描画、Player、HTTP の取得元は確かめていない。

**単位の追加（S4-4b-2）:** bootstrap の組で始めた Play で、まだ取っていない単位の Scene と asset を loader で要求すると、その単位と欠けた祖先を取得・検証・install・登録してから読む。
答える entry と値、所有・由来・失敗・終了の契約は、全ての単位を起動の時に登録した場合と同じである。足すのは internal の **単位の供給**（`ContentUnitSupply`。`Runtime/BuildContent/`）で、
resolver も Scene も host も参照しない。以下は全て internal で、公開の面に足したのは `ContentLoadRejection.CandidatePreparationFailed` と `ContentCompatibilityFactKeys.UnitRevisionIndexSha256`
（`osm.compat.unitRevisionIndexSha256`）の 2 つだけである。

- **追加の口:** 単位の session（`VerifiedUnits` を持つ session）にだけ、追加の区間の口（`ContentDirectorySession.AppendUnitsInSection`、層の `ContentDirectoryLayers.AppendUnits`）と、供給を付ける
  `AttachUnitSupply` がある。追加が受けるのは、session を登録した時と同じ索引の digest の、まだ登録していない単位の組と、その組を取得の lease の中で検証した結果だけで、登録済みの単位を渡すと
  `InvalidConfiguration` で拒む。base・上書き・directory の path の session と、単位でない登録の gate は追加を拒む（`InvalidConfiguration`）。session の `VerifiedUnits` は追加のたびに「登録済み ∪ 足した単位」に替わる。
  層を外す口は無い（外すのは終わりだけ）。上書きを重ねた単位の session への追加は、下の「単位の base に重ねる上書き」の「追加との関係」の検査も通る。
- **組と順:** 要求された単位 X に対し、供給は `WithAncestors({X})` から登録済みの単位を除いた組を、登録の順（親 → 子、同じ深さは名前の ordinal 順）で足す。子を祖先より先に足さない。
  答えは登録した単位の集合と順に依らない（上の「要求の答え」）ので、bootstrap の組と追加の順の違いで要求の意味は変わらない。
- **gate:** 単位の登録は `Reserve` の時に単位の登録の印を持つ。`ContentRevisionGate.Extend` は、登録が現役で単位の登録である時だけ、足す単位の層の OS の read lease を取って同じ 1 件の登録に加え、
  延長の handle（`ContentRegistrationExtension`）を返す。削除中の revision・path と、既に在る層と同じ path か revision の層は lease を取る前に拒む。現役の確認と追加は gate の lock の中で行い、
  登録の返却と排他する（返却の後の `Extend` は拒まれ、lease を取らない）。延長は `Commit` で本体の lease に併合されて終わりの返却で一緒に返るか、`Dispose`（commit の前）で自分の層を外して自分の lease を返す。
  `Dispose` は延長の全ての層の native の登録が無い時だけで、巻き戻しの解除が失敗した時は `Commit` する（下の「失敗」の (iv)）。登録の基数（process に 1 件）は変わらない。
- **取得から登録まで lease を切らさない:** 供給は internal の `ContentUnitAcquisition.AcquireLeasedAsync` で取得する。検証済みの索引を受けて索引を取得元から読み直さず（Play の中の取得は単位の file だけを開く）、
  組の最後の読み直しの後に各単位の read lease（`ContentRevisionGate.AcquireRead`）を取って結果に持たせる。worker はその lease の中で、足す単位を索引の digest と単位の manifest の digest で検証する
  （`InstalledRevisionUnits.VerifyAppendInsideLease`。祖先の欠けは「登録済み ∪ 足す単位」に対して見て、content の hash は足す単位だけ取る。hash は main thread に置かない）。read lease は削除の許可を拒むので、
  「lease の中の検証 → main thread の `Extend`」は起動の時の「予約の中の再検証」と同じ強さである。`Extend` が登録の lease を取った後に取得の lease を返す。
- **lease の持ち主:** 取得の lease の持ち主は、組ごとの受け渡しの物 1 つの状態で決まる（移り変わりは lock の中の比較と交換）。(a) worker の所有（取得・検証）: 停止を見たら worker が自分の thread で lease を返す。
  (b) main thread へ渡した・区間の前（main thread の継続と追加の待ちの間）: 停止の経路が「放棄」に替えてその場で lease を返す（PlayerLoop が再開しなくても返る）。後で古い継続が走っても「放棄」を見て何もせず、
  継続は自分の session と供給だけを持つので次の Play の session に作用しない。main thread へ渡す口が例外で終わった時は、worker が (b) を「放棄」に替えられた時だけ lease を返して組を失敗で終える。
  (c) 区間の所有: 区間は最後まで走り、終わりに lease を返す。どの順でも lease を返すのは 1 者である。
- **追加の区間:** main thread の 1 つの同期の区間で、受付と供給の停止の確認 → `Extend` → 親 → 子の順に 1 単位ずつ native の登録とその単位の検査 → 層の列と単位の辞書の copy-on-write の差し替えと
  `VerifiedUnits` の差し替え → 延長の `Commit` と取得の lease の返却、を `await` を挟まずに行う。検査は起動の時の登録と同じ（root の件数と identity、root の entry の集合と索引の一覧、宣言の名前）を足した単位だけについて行い、
  native の id の重なりは登録済みの全ての単位と同じ区間で足した単位の root の entry に対して見る（登録済みの id は集合で持つ）。解決に使う公開の層の列と、解除の順を持つ後始末の台帳は別に持つ。
- **追加の待ち（load と重ねない）:** 区間の前に session は追加の待ちに入る。待ちに入った時点から新しい native の load・instantiate を待たせ（待ちは session の `BeginOperation` の前。writer 優先で、load が絶えなくても追加は始まる）、
  発行中の native の処理が 0 になってから区間に入る。待たされた load は、区間の後に受付をもう一度確かめ、解決をやり直してから native へ渡る。区間が終わるか、受け渡しの物が放棄されるか、session が止まると
  待ちから戻り、止まっていれば受付の拒否で終わって native へ渡らない。load の途中の登録は測っておらず、重ねない形で閉じている（外す条件は、重なりを測って害が無いと分かった時）。待つ時間は要求の待ちに入る。
- **失敗（組ごとに all-or-nothing）:** 1 つの区間の追加は全ての単位が検査を通った時だけ公開する。(i) `Extend` の前の失敗（取得の失敗・取消、lease の中の検証の失敗、停止）は何も登録しない。
  (ii) native の登録の例外と (iii) 登録の後の検査の失敗は、同じ区間で登録した単位を逆順に解除し、全て解除できたら延長を `Dispose` して取得の lease を返す（未公開で、追加の待ちで発行中の処理は 0 なので、
  その単位から載った物は無い）。(i)〜(iii) の後も登録済みの単位と session はそのまま使え、次の要求は取り直しから始める（失敗を覚えて拒み続けない）。
  (iv) 巻き戻しの解除が失敗した時は、その層で逆順の解除を止め（親を先に解除しない）、延長を `Commit` して未解除の層の lease を native の登録が残る間ずっと持つ。session は **止めた状態**
  （停止の経路の受付の停止とは別の印で、token 0 の自動の close を起こさない）になり、以後の load を受け付けず（供給元は `Unavailable`、content 入口は受付の拒否、照合は偽）、供給も止める。未解除の層は公開の層の列に入れず、
  後始末の台帳に入れ、終わりの解除（明示 close・Play 停止）が台帳の逆順に解除し直す。その再試行も失敗した時は、今の巻き戻しの保留に引き渡す（gate の登録はその時も返さない）。
- **停止:** session の停止の 4 経路（`StopAndDrainAsync`・`CloseAsync`・`BeginSynchronousShutdown`・`CompletePlayStop`）と internal の `BeginStop`（何度呼んでもよい。`AssetManagement` からは `IContentDirectoryBackend` の同じ名前の member で呼び、`ContentDirectoryAssetBackend` が session へ渡す）は、
  受付を止めてから供給を止め（以後の組を始めず、取得の token を取り消す）、(b) の受け渡しの物を放棄して lease を返し、追加の待ちの load を起こす。`AssetManagement.CloseContentDirectoryAsync` は content の load の gate を取る
  **前に** `BeginStop` を呼ぶので、待たされて gate を持つ load は受付の拒否で終わって gate を返し、close は gate を取れる。明示 close が待つのは、発行中の native の処理の終わり、待たされた load の終わり、供給の worker の終わりである。
  Play 停止と同期の終了は取得を待たない（(a) の worker は取消を見て自分の thread で lease を返す）。区間は最初に受付と供給の停止を見て、止まっていれば `Extend` も native の登録もしない。単位でない session の `BeginStop` は何もしない。
- **供給:** 起動の配線（`ContentUnitStartup.Install`。取得元の列・store・索引の digest・予算は起動の key から作る）と検証の driver が作り、`AttachUnitSupply` で session に 1 回だけ付ける（単位の session 以外、2 回目、受付を止めた session は `InvalidConfiguration`）。作る時に store の cache root と
  索引の digest が session の `VerifiedUnits` と等しいことを確かめる（違えば `InvalidConfiguration`）。供給を付けない単位の session は追加をしない。口は `EnsureRegisteredAsync(unitName, waitToken)` で、
  登録済みなら即座に終わり、そうでなければ欠けた組の追加まで待ち、main thread で返る。供給が持つ取得の入力は取得元の列・cache の store・disk の予算で、索引は session の `VerifiedUnits` から読む。
  - **合流:** session ごとに 1 本の worker（thread pool）が組を 1 つずつ直列に取得して追加する。要求の単位が走っている組に含まれ、その組がまだ終わっていない（組の記録が `Running`）時だけ合流し、
    それ以外は待ちの列に入る。次の組は、待ちの列の要求のうち、欠けた組が他の待ちの要求の欠けた組を真に含まない物（同着は早い物）の欠けた組で作り、その組に含まれる単位だけを求める待ち手も入る
    （祖先だけの要求は、先に並んだ子孫の要求より先に祖先だけの組で走る。独立した要求の単位を 1 つの組にまとめない）。供給を通る要求の間で、同じ単位を 2 回取得・登録しない。並列の取得は無い。
  - **取消と失敗の伝え方:** 待ち手の token の取消はその待ち手の待ちだけを止め（`OperationCanceledException`）、組は止めない（止めるのは供給の停止だけ）。組が成功すれば全ての待ち手が成功し、失敗すれば
    全ての待ち手が組の失敗を受ける（巻き戻されて未登録に戻った祖先の単位の待ち手も失敗する）。後で同じ単位を独立に要求すれば新しい組で取り直す。走っている組に後から合流した待ち手は、
    自分の単位と関係の無い単位の失敗を共有しうる（組ごとの all-or-nothing と直列の worker の制約）。供給の停止で終わった待ち手は停止を理由にした失敗を受ける。
  - **保護:** 取得の request の保護の key に、組の単位と登録済みの全ての単位を入れる。予算が足りなければ取得の失敗（`BudgetUnsatisfied`）で、要求は失敗する。登録済みの単位は gate の lease で、
    取得中の組は取得の保護と取得の lease で守る。それ以外（別の revision、選んでいない単位）は今の追い出しの規則のまま。
  - **組の確認（S4-3c-3）:** 要求の組の取得（公開の `ContentUnitAcquisition.AcquireAsync` と供給の要求）は、最初の単位の前に 1 回、組が入るかを確かめる（store の internal の `CheckDemandFits`。自分の transaction で要求の確保と同じ片付けを走らせ、追い出さずに戻る）。組の bytes は下限で、正常に installed でない単位（receipt の digest と target が索引と合わない物を含む）の content の bytes と、公開の組の取得なら索引の写しの予約（同じ bytes の写しが在れば 0。その時はその写しが残る前提なので、回収できる量に写しを数えない）を、片付けの後の状態から数える。供給の要求は写しを置かないので索引を数えない。「使用量 + 下限 − 回収できる量 > 予算」なら何も消さずに組は `UnitFailed`（`Units` は空、理由に `BudgetUnsatisfied`、結果・供給の例外の `CapacityHolders` に容量の持ち主）で終わる。予約が 0（組が全て正常に installed）なら拒まない。確認を通った組が後の単位で失敗しても、それまでの単位の確保が消した entry は戻らない（cache は巻き戻さない。入った単位は installed のまま検証を通る）。
  - **アプリから全単位の登録を待つ。** アプリ寿命の `ContentReadiness.EnsureAllAsync(token)` を main thread から呼ぶと、現在の単位 session の未登録単位を索引順に既存の供給へ要求する。最初の失敗で戻り、それまでに登録した単位は保持する。同時に全単位と既存の保持対象を収める予算が必要で、容量不足は `Failed / Other` で返る。供給の受付と全単位の登録を確認できれば `Ready`、供給停止は `Failed / Stopped`、呼び手の取消は `Canceled`。取消は待ち手だけに効き、既に供給へ渡した要求は続く。先に呼び手の取消で完了した待ちを、直後の供給停止で上書きしない。単位 session が存在しない時は、登録前や解除後も同期で `Ready` を返す。
  - **先読み。** 起動後に、まだ要求されていない単位を cache に取っておき、登録に先立つ取得の待ちを減らす。登録は要求の時点で行う。
    - 始める所: 起動処理が、単位 session で Editor Play または遊べる Windows Player の初回 Scene の load に成功した後に、internal の `ContentUnitStartup.StartPrefetch` を 1 回呼ぶ。供給が無い・止まっている・既に始めた場合は何もせず戻る。Editor の上書き付き起動は上書きの層を載せた後に先読みを始める。先読み専用の key や host API は設けない。
    - 対象と順: 先読みの仕事は 1 つの単位で、仕事を始める時点で未登録の、この起動でまだ試していない単位を索引の順（`index.Units` の順。祖先が先）に 1 つずつ選ぶ。worker は待ちの列に要求があれば要求の組を先に作り、要求が無い時だけ次の先読みの仕事を始める。走っている先読みの仕事は止めないので、要求が待たされるのは走っている 1 単位の取得の終わりまで。要求の単位が走っている先読みの単位でも合流しない（要求は次の組で installed を確かめて足す）。
    - 検証と失敗: 仕事の lease の中の検証は単位 1 つ（`InstalledRevisionVerifier.VerifyInsideLease`）。取得・検証・予算で失敗すると、その仕事の記録を `Failed` にして Warning の log を 1 行出し、以後の先読みを始めない。要求・session・起動は失敗させず、要求の組は今どおり自分で取得する。供給の停止は走っている仕事を要求の組と同じ token で取り消し、以後の仕事を始めない。停止の後に先読みの log は書かない。
    - cache を消さない: 先読みの取得（取得の意図 `Speculative`）の容量の確保は追い出さない形で行い、予算に収まらなければ何も消さずに `BudgetUnsatisfied` で失敗する。片付けは staging と tombstone の段だけを行い、installed を変えない（壊れた対象に当たった先読みは隔離も取り直しもせずに諦め、続く要求の取得が直す。下の「壊れと片付け」）。先読みが新しく入れた entry は、利用の記録に投機として残る（下の「保持の根と利用の順」）。
    - 要求の確保の回収の順（S4-3c-3 で cache の記録に移した）: 供給は投機の印と取得の順を memory に持たない。要求の組の取得は取得の意図 `Demand`、先読みは `Speculative` で、回収の順と分類は cache root の利用の記録（`control/usage.json`）から読む（下の「保持の根と利用の順」）。要求の取得が着いた単位（新しく入れた・既に在った）は利用済みになり、新しい番号を持つ。先読みの取得が既に在る単位に着いても、分類と番号は変えない。組が途中で失敗しても、取得に着いた単位は利用済みになり、着いていない単位と着いて失敗した単位は投機のままである。要求の組の保護の列は、組の単位と登録済みの全ての単位（投機の単位も組の単位なら守る）。
    - 先読みが要求を悪くしない範囲（S4-3c-3 で置き換えた）: (a) 先読みは installed の content を消さない。(b) 要求の確保は、投機の entry を、利用済み・根の entry より先に回収する（組の自分の単位を除く）。(c) 投機の entry の回収が拒まれた時（削除の lease が取れない）に代わりに消えうるのは、根でも使用中でもない entry だけである。(d) 先読みの失敗・停止は要求を失敗させない。先読みが済んだ単位の要求は取得元から取らずに（`AlreadyInstalled`）同じ答えを返す。先読みの無い時と回収する entry が同じであることは保証しない。組の確認と巻き戻さない規則は上の「組の確認」。
    - 保証しないこと: 組が途中で失敗した時に、それまでの単位の確保が消した entry は戻らない（cache は巻き戻さない）。利用の記録の書き込みが失敗した単位は、取得に着いても投機のまま残り（結果の欄と供給の log の `usageRecord=failed`）、次に要求の取得が着いた時にやり直す。それまでの間、その単位は利用済みより先に回収されうる（起動に使った単位は起動の根が名指しして守る）。同じ cache root を別の session・process が同時に使う時の成否（transaction の lock の `Busy`）と、停止の後の取消が installer に届くまでの file lock の窓（すぐ次の Play の取得の `Busy`）は、今どおり保証しない。
  - **観測と検証用の口:** 供給は組と先読みの仕事ごとの記録（番号（組と先読みの仕事で共通の、始めた順）、種別 `Request` / `Prefetch`、単位の名前、受け渡しの物の最後の状態、区間に入った回数、区間の中の native の登録の呼び出しの回数、取った bytes、`AlreadyInstalled` だった単位の数、段の所要）を持つ。段の所要は同じ単調時計（既定は `Stopwatch`）の連続する時刻の差で、`queueMs`（要求の組だけ。最も早い要求を受けた時 → 組を始めた時）・`acquireMs`・`verifyMs`・`handoffMs`（要求の組だけ）・`appendWaitMs`・`sectionMs`・`totalMs` である。入らなかった段は値を持たず、届いた段の和は `totalMs` に等しい。組・仕事が `Succeeded` か `Failed` で終わった時に main thread で 1 行の log を出す（`[ContentUnits] supply batch=<番号> kind=<Request|Prefetch> units=<名前,…> state=<状態> deliveredBytes=<n> alreadyInstalled=<n> queueMs=… acquireMs=… verifyMs=… handoffMs=… appendWaitMs=… sectionMs=… totalMs=… registerCalls=<n> usageRecord=<ok|failed|->`。`usageRecord` は取得が着いた単位の利用の記録の成否（1 つでも失敗なら `failed`、書いていなければ `-`）。入らなかった段は `-`。`Failed` は Warning で末尾に `failure=<文>`（CR・LF は `\r`・`\n` の 2 文字に書き換え、1 行に保つ）。`Stopped`・`Abandoned` は書かない）。log は観測の土台で、値の解釈は利用者が行う。先読みの後も、要求の組の取得（installer は installed の単位の content も検証し直す）と lease の中の検証の所要は 0 にならない。取得と検証の後・main thread へ渡す前に
    test だけが設定する保留点（`InstallHoldForTest`。test の signal だけで抜け、停止では抜けない）があり、製品の配線は設定しない。
  - **待ちと失敗の Console の行（S4-3b-4）:** 終わりの機械の 1 行（上の書式と水準は変えていない）とは別に、供給は次の行を main thread で書く。どの行も、渡した継続が走る時に停止を確かめ直し、停止の後は書かない。log は観測の土台で、行の有無は組の結果を変えない。
    - 始まり: 要求の組が取得に入る時に組ごとに 1 行（`Log`。`[ContentUnits] supply start batch=<番号> kind=Request units=<…> origins=<id,…>` と、取得元が応答しない時は要求ごとに応答 30 秒・無通信 30 秒の期限で失敗の行が出る事、待てない時は Play を止めてよい事）。先読みの仕事は始まりの行を書かない。
    - 待ち: 先読みの仕事が走っている時に列へ入った要求ごとに 1 行（`Log`。`[ContentUnits] supply wait units=<要求の単位> behindPrefetch=<単位>`）。並んだ時点では組が無いので番号を持たない。後で要求が 1 つの組にまとまっても分かれても、始まりの行は組ごとに 1 行である。
    - 進み: 要求の組と先読みの仕事の取得の間、届いた bytes が直前の報告より増えた報告で、前の行（初めは取得の始まり）から 5 秒以上たった時だけ 1 行（`Log`。`[ContentUnits] supply progress batch=<番号> kind=<…> elapsedMs=<取得の始まりからの ms> deliveredBytes=<d> totalBytes=<t> unit=<i>/<n>`）。時刻は供給の時計で測る。増えない報告（file を開いた時の 0 byte、同じ値、取得元の切り替えで 0 から数え直した報告）では書かない。間隔は期限ではなく、取得を止めない（供給に新しい期限・timer は無い）。進みの行が出ない間も、各 HTTP の要求は取得口の期限で終わる。
    - 人が読む失敗の行: 組・仕事が `Failed` で終わった時、機械の行の後に 1 行。要求の組は `LogError`（Play を続けられなくなりうるので、warning の表示を切った Console でも見える）、先読みは `LogWarning`。形は `[ContentUnits] Unit request failed (batch <番号>: <単位>): <分類> — <次の操作> | origins: <id>:<stage>:<outcome>:<reason>; …`（先読みは頭が `Unit prefetch failed`）で、Console の一覧に見える行の頭から「何が・分類・次の操作」の順に並ぶ。CR・LF は機械の行と同じく 2 文字に書き換える。
      - 分類は `unreachable`・`not-found`・`integrity`・`failed(<状態の名前>)` のどれかで、失敗した単位の取得の分類の印（下の「取得元と取得」の調停）だけから決める。状態の `NotFound` は 404 と届かない取得元の両方を含むので、状態からは決めない。印が無い・`Settled` の時は `failed(<その単位の状態>)`、取得の後の段（lease の中の検証・受け渡し・追加の待ち・区間）の失敗は `failed(<段の名前>)` で、どちらも次の操作の代わりに理由を書く。
      - 次の操作は実在する操作だけを示し、呼び手の成り行きを断定しない。`unreachable` は「取得元の設定（`OSMContentOrigin.json`）の取得元（HTTP の server、または folder）が使えるか、この PC から届くかを確かめる。画面が進まない時は Play を止めてやり直す。」と、cache が保たれていれば既に入った単位を次の Play で取り直さない事、`not-found` は配る revision と取得する revision の照合、`integrity` は取得元の content の配り直しである。先読みは次の操作の代わりに「この Play の間は先読みを止める。残りの単位は要求の時に取る。」を書く。
      - `origins:` は失敗した単位の attempts の、取得元ごとの最後の 1 件（現れた順）である。段は `Target`（照会）と `Fetch`（pre-read と install）だけなので、pre-read と install は理由の文で分かれる。HTTP の 401・403・5xx は取得口の `TransportFailure` なので `unreachable` に入り、理由の文に status が出る（確定の失敗に分けない）。
    - 待ち手が受ける `ContentUnitSupplyException` の文は、今の頭（状態と理由）の後ろに ` | ` と同じ報告を足す。
    - SampleGame の Title → Home のように PoNR の後に単位の要求が失敗する遷移では、Console に出る失敗の行は、供給の行と、`SceneDirector` が失敗した個体の元の例外を 1 回出す行である（Title の `ZLogError` は ZLogger の出力先に Unity の Console が無いので出ず、遷移の層は失敗を log に書かずに結果の `SceneTransitionResult` で返す。Title を unload した後なので空の画面が残る）。
- **測った設定:** Domain Reload 無効の Editor の Play、`-nographics`、同じ `Library` で build した合成 fixture 1 つ（S4-4b-1 と同じ）、手元の directory の取得元、bootstrap の組 `{common, boot}`。
  欠けた祖先を足す Scene の要求、asset の要求が始めた取得に Scene の要求 2 つが合流すること、全単位を起動の時に登録した対照と同じ答え、取得の途中の実 Play の停止と同じ process の次の Play を確かめた
  （[実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「要求の時点で単位を取得して足す（Editor、6000.6.9f1）」）。巻き戻し・止めた状態・停止の各順序は fake の native と取得元の offline の test で確かめた。
  Domain Reload 有効の Play と Play の中の script の compile の間の取得と追加、描画、Player、同じ cache root を使う別の process は確かめていない。
  SampleGame の実データで HTTP の取得元から要求の時点に取って足すことは、実の 2 台の LAN で確かめた（下の「取得元と取得」の「実の 2 台の LAN での確認」）。

**単位の base に重ねる上書き（S4-4b-4）:** 単位に分けた revision を base にした Editor の Play で、手元の上書きを 1 つ重ねる。編集の載り方（どの root が上書きの版で出るか、作り直せない root、記録した base 以外に重ねない照合）は、単位に分けない base に重ねた時と同じである。
上の「base と上書きの登録契約」の順序・同じ id の物・logical key の解決・id による影・照合・解除の規則は、base を「索引が決める key の単位の層」に置き換えてそのまま当たる。
Unity は同じ id の物を後から登録した directory から読み、登録の順を指定する口が無いので（実測の事実「同じ revision の単位を load の後に足す」の O-B）、上書きの版を隠しうる単位を上書きより先に登録し、それ以外の単位だけを上書きの後に足す。

- **起動の組:** 上書きの層より前に登録する単位の組は、上書きの計画が導く `ContentOverlayPlan.RequiredBaseUnits`（bootstrap の組 ∪ 上書きの要る単位 R ∪ その祖先、登録の順）である。R は、上書きに入れる root の asset と編集の検出が `Changed`・`Moved` とした asset の GUID の集合 G について、
  単位ごとの記録の閉包（その単位の全ての root の閉包の asset の和。単位の directory に写る物はこの和に入る）が G と交わる単位の集合で、記録の和が揃わない時（閉包の記録の版 0・未対応・壊れている）は索引の全ての単位にする（要るか示せない時は少なくしない）。
  上書きの root と同じ id の物（root の asset の写し）と、編集した asset の写し（作り直せない root の単位に写っていても）を持つ単位が R に入るので、R の外の単位を後から足しても上書きの root と編集した asset の版は変わらない。
  R の外の単位が持つ編集していない共有の asset の写しは、後から足すと id で引く経路がその単位の写しになりうるが、値は base と同じで、実体の同一性は上の「保証しないこと」のとおり保証しない。script をまとめた file は閉包の asset でないので G・R に数えない。
  後から足した単位の script をまとめた file が上書きの file と同じ id で bytes が違っても、Editor の Play では上書きだけが使う script の型は解決された（下の「測った設定」。Editor では型が domain に compile 済みで、script の file の id に依らず解決されうるので、Player には広げない）。
  導出は Framework の Editor の internal の `ContentUnitOverlayRequirement` にあり、計画の作り方は [18 章](18-asset-description.md)「上書きの build と逆引き」の「単位に分けた base」。起動の組を起動へ渡す key は [04 章](04-app-startup.md#47-設定の読み込みappconfig) §4.7「単位の base に重ねる上書きの起動の設定」。
- **口と条件:** internal の `ContentDirectorySession.AppendOverlayInSection(overlayPath, overlayIdentity)` だけが単位の session に上書きの層を足す。通るのは、単位の session で、上書きの層がまだ無く、受付が止まっておらず、発行中の native の処理と生きている token が 0（最初の load の前であることを前提の検査にする）、
  上書きの identity が単位の形（`.u.`）でない時だけで、外れれば何も登録せずに `InvalidConfiguration` である。上書きの native は単位の session の native の作り方に上書きの identity を渡して作る。
- **区間と照合:** main thread の 1 つの同期の区間で、gate の `Extend` → native の登録 → 上書きの root の記録と、session の `VerifiedUnits`（contentSet・revision・target・索引の digest）と単位の root の宣言の名前（全単位で同じ）の 5 欄の ordinal の照合 → 影の計算 → 層の列と影の copy-on-write の差し替え →
  上書きの root の entry の native の id を単位の id の集合に足す → 延長の `Commit` を `await` を挟まずに行う。記録の無い root は `OverlayBaseMissing`、欄の違いは `OverlayBaseMismatch`（違う欄の名前を理由に書く）。失敗は単位の追加と同じ all-or-nothing で、上書きの層を解除して延長を `Dispose` し、
  登録済みの単位と session はそのまま使える。巻き戻しの解除が失敗した時は延長を `Commit` して session を止めた状態にし、供給も止める（上の「単位の追加」の「失敗」の (iv) と同じ）。
- **影:** 公開済みの上書きでない全ての層（`common` に限らない起動の組の全ての単位）の entry のうち、上書きの root の entry と native の id が同じ物を影にする。影の entry は loader でも content 入口でも単位の層から引かれず、別の表現を選ぶ要求は `EntryMissing` で拒む（上の「id による影」と同じ）。
  単位に分けない base の上書きでは公開済みの上書きでない層は base 1 つなので、答えは前と同じである。
- **追加との関係:** 上書きの後の単位の追加は、足す単位の root の entry と、上書きの root の entry を含む登録済みの id の集合との重なりを今の追加の検査で見て、重なれば組の全ての単位を巻き戻して `EntryAmbiguous` で失敗する（上書きの層と登録済みの単位はそのまま使える）。
  起動の組の導出が正しければ起きない防御の検査で、通った単位の層には影が生じないので、追加で影を計算し直さない。追加の差し替えは上書きの層・影・上書きの root の id の集合を保つ。
- **解決:** `(logical key, kind, 実効の表現)` で、上書きの要求の表現 → key の単位の層の要求の表現（影なら飛ばす）→ 要求の表現が `Full` でなければ上書きの `Full` → 単位の層の `Full`（影なら飛ばす）の順に引く。上書きにだけある root は索引に無いので、索引で key の単位を決める前に上書きを引く。
  上書きに要求の表現があれば、key の単位が未登録でも上書きで答える（供給を呼ばない）。上書きに要求の表現が無く、索引がその key の単位に要求の表現（`Full` でない）があると示し、その単位が未登録なら、上書きの `Full` へ落ちる前に未登録の単位の結果を返す（供給が足してから引き直す）。
  索引がその表現を示さなければ上書きの `Full` → 単位の `Full` へ進む。これで答えは登録した単位の集合に依らない（上の「要求の答え」の不変）。
- **route:** 上書きの層を持つ単位の session の route は、上書きの供給元（`registered-content-overlay`、由来 `ContentOverlay`）を単位の供給元（`registered-content-units`）の前に置き（Editor snapshot の供給元はその前のまま）、`OverlayProvider` と `UnitsProvider` の両方を持つ。
  上書きの候補の identity・由来・互換の事実は単位に分けない base の上書きと同じ欄で（下の「登録した directory の供給元」の「上書きを重ねた登録の候補」）、base の値は索引の contentSet と revision（`.u.` なし）である。単位の供給元は、解決が上書きの層を選んだ要求に `NotFound` を返す。
- **解除:** 層の台帳は登録の順（起動の組の単位 → 上書き → 後から足した単位）で、終わりは逆順（後から足した単位 → 上書き → 起動の組の子 → 親）に解除する。上書きの解除が失敗したら起動の組の単位を解除せず、今の巻き戻しの保留に渡す。順を変える口は無い。
- **測った設定:** Domain Reload 無効の Editor の Play、`-nographics`、同じ `Library` で同じ source の状態から目的 build と単位の revision の両方を build した合成 fixture 1 つ、手元の directory の取得元。後から足した単位が上書きの版を隠さないこと（上書きの root を最初に load する前に、起動の組の外の単位を足した Play）、
  起動の組を全単位にした Play、編集した asset が作り直せない root の単位に写った Play、close の後の native の一覧 0 件と同じ process の次の Play を確かめた（[実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「単位の base に上書きを重ねる（Editor、6000.6.9f1）」）。
  巻き戻し・止めた状態・解決の各順序・解除の失敗は fake の native の offline の test で確かめた。
  SampleGame の実データ（宣言 `spring-full`）では、実際の Play ボタン（Save・Refresh・SampleGame の上書きの段・入口の ledger・製品の initializer）で経路 Built + local edits と Built + open scenes を 1 回ずつ通した（S4-4b-8）。上書きの root は上書きの供給元から読まれ、
  季節に入って `Season_Spring` を後から足した後に初めて載せた上書きの root でも、上書きだけが使う script の型が解決された（missing script 0）。代表の編集ごとの起動の組の大きさも数えた（実測の事実「SampleGame の単位の base に重ねる Play（Editor、6000.6.9f1）」）。
  Player、Domain Reload 有効の Play、起動の段の供給の取得の途中の reload、描画、HTTP の取得元、上書きの積み直しと 2 つ以上の上書きは確かめていない。

### DIST transport と disk cache の境界

OSM transport manifest v1 は UTF-8 JSON で、product、contentSet、revision、
固定 target `StandaloneWindows64-Player`、Unity version、root schema、player config schema、
content files と案内用 sourceFiles を持つ。request は受信した manifest bytes の SHA-256 を pin し、
consumer は再 serialization した JSON を同一性の根拠にしない。Unity 内部 manifest と
Content BuildReport は opaque な build 成果物であり、外部 transport protocol ではない。

install は caller が明示した local NTFS cache の `staging` で全 file の size/hash と集合を検証し、
同一 volume の rename で immutable な `installed/<contentSet>/<revision>` を公開する。partial、取消、
timeout、404、切断、hash mismatch は active install にしない。同じ revision の異なる manifest は
上書きしない。HTTP と local directory は同じ validation/install 経路を使い、Runtime は network から起動しない。

検証の SHA-256（staging・再利用・候補・起動・登録の検証、受信した bytes の照合）は 1 つの口（`ContentSha256`）で計算する。Windows の Editor では
Windows の CNG（`bcrypt.dll`）、Player と他の platform では managed の実装で、どちらも同じ algorithm・同じ digest である。`bcrypt.dll` が読めない
Editor だけ、process の中で最初の hash の時に managed を選ぶ。native を選んだ後の呼び出しの失敗は別の実装で計算し直さず、hash を計算できなかった
失敗（`IOException` の派生）として投げる。この失敗は content の破損ではなく、cache の判定では「判定できない」で、entry を隔離しない。取得の
manifest の先の読みの中で起きたら、取得は次の取得元へ進まずに `ArrivalFailure` で終わる（到着点の側の失敗。attempt の outcome は `HashUnavailable`）。
file の size は、hash が実際に読んだ bytes の数で照合する（size と digest が同じ読みの bytes を対象にする）。検証の digest を path や更新時刻で覚えて
使い回すことはせず、使うたびに全 file を読む。

測った設定（検証と集計の費用、S4-3c-4）: hash の口・hash の失敗の扱い・列挙の値の走査（下の「壊れと片付け」の「使用量」）・`ReadBudget` は、一時 directory の
EditMode の test（Unity 6000.6.9f1、NTFS。native の失敗は製品の P/Invoke の層の差し替えの口が失敗の状態を返した物、reparse point は junction と file の
symlink、大小文字を区別する directory は `fsutil file setCaseSensitiveInfo` で属性を付けた物）で示した。誤った実装（失敗の状態を見ずに出力を返す、最初の
buffer の分だけを hash する、native の失敗を managed で計算し直す、hash の失敗を破損と読む、列挙の値の reparse point の印を見ない、大小文字を区別して
引く、列挙の重複を集合に潰す、size の照合を抜く、など 23 件）を当てると、どれも名指しの test が落ちた。待ちは同じ PC の窓のある Editor の warm の値で、
SampleGame の installed の revision 1 つ（253 file、約 6.7 MB）の検証 1 回が約 0.8 秒から約 0.25 秒に、合成の cache（128 entry × 256 file）の `Inspect`
1 回が約 15 秒から約 0.8 秒になった（[CONTENT_DIRECTORY_BUILD_FACTS](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「検証と集計の費用」）。
hash の回数・位置・lock は変えていない。cold の読み（OS の file cache に無い bytes）、実の Play の経路の hash の回数と bytes、lock を握る区間の内訳、
Player、実 project の規模の cache は測っていない。

disk cache の transaction（`control/transaction.lock` を共有なしで開く OS の lock）は、cache の中の名前空間と容量の帳簿を変える短い区間だけを
同じ root 内で直列化する: install の受け入れ（同じ identity の確認・片付け・容量の確保・予約の作成）と公開（final の確認・rename・利用の記録・
予約の記録の削除）、inspect、保持の記録の書き込み、eviction、cleanup、隔離の 1 つの entry の区間、`Clear` の 1 つの entry の区間。取得元の読み・
staging の書き込み・content の全 hash は lock の外で、対象を所有する lease の中で行う（staging は下の予約の生存の file、installed の entry は
revision の読みの lease）。区間の中で非同期に待たない（`ContentCacheLock` は `Task` を返す・async の delegate を区間を始める前に
`InvalidOperationException` で拒む）。lock が取れない時は上限（既定 10 秒）まで取消を見て待ち、上限まで取れなければ `Busy`、共有違反でない
I/O の失敗は `LockUnavailable` で失敗する（`Busy` は「上限まで待っても取れない」の意味）。
- **予約:** install は受け入れの区間の中で、`staging/<guid>.lock`（生存の file。`FileShare.None`・`DeleteOnClose` で開いたまま持つ空の file）→
  `staging/<guid>.reservation.json`（予約の記録。種類・contentSet・revision・digest・target・意図・bytes）→ `staging/<guid>/` の順に作り、公開か
  失敗の後片付けで記録と staging を消してから生存の file を閉じる。生存は生存の file を共有なしで開いて判定する（共有違反は生きている、不在か
  開けた時は死んでいる、他の I/O は判定できない）。予約の bytes は公開した後の entry の大きさ（content の file の和 + `transport.json` + 受領と
  置き場の印）で、余りを足さない。
- **同じ identity の合流:** 受け入れが同じ contentSet・revision で digest と target も同じ生きている予約（修理の所有を含む）を見つけたら、
  lock を返してその生存の file が外れるまで呼び手の取消で待ち（上限なし）、受け入れからやり直す（final が在れば自分で全 hash して
  `AlreadyInstalled`）。同じ名前に digest の違う予約が並んでいても、合う予約を全件から探す（組の確認の credit と同じ探索で、credit した予約が
  受け入れの時にまだ生きていれば必ずそこへ合流する）。合う予約が無い digest の違う同じ名前は合流せず、今どおり identity の衝突になる。別の identity の
  install は転送を並行して行う。例外: 受け入れの後に final が現れて公開の区間がそれを見つけた時（合流しない digest の違う同じ名前の取得か、古い版の
  process が公開した時だけ）の再利用の判定と、そこから進む修理は取消を見ないので、その中の修理の所有への合流の待ち（上限なし）と lease の競合の待ち
  （上限まで）は呼び手の取消で止まらない。
- **公開の lease:** 公開の区間は rename の前に final の path で revision の読みの lease を取り、取れなければ（別の削除の lease）lock を返して
  上限まで待ってやり直し、上限を超えれば staging と予約を片付けて `Busy` で失敗する。待っている間は呼び手の取消を見て、取消なら同じく
  片付けて `Canceled` で終わる（待たずに公開できた時は取消を見ない。下の「取得元と取得」の取消）。rename の後の失敗（予約の記録の削除、利用の記録）は
  公開した install を失敗にしない。
- **測った設定（cache の lock、S4-3c-5）:** 区間・予約と生存・合流・公開の lease・lease の受け渡し・lock の外の全 hash・片付けと `Clear` の生存の分け方・
  修理の所有・別名は、一時 directory の EditMode の test（Unity 6000.6.9f1、NTFS。取得元を止めるのは決めた file の最初の読みで signal を待つ test の
  取得元、lock と各待ちの上限は process の internal の待ちの口を偽の時計と signal に差し替えた物、別の process は同じ cache root の別の store と、test が
  OS の handle を直接持つ生存の file・revision の lease、別名は 8.3 の短い名前）で示した。誤った実装（予約を作らない・二重に数える、片付けが staging を
  全て消す・記録だけを見る、待たずに `Busy`、合流した側が全 hash を省く、組の最後に lease を取る、公開の後の観測が取消を見る、容量の確保と予約の
  作成の間で lock を返す、など 52 件）を当てると、どれも名指しの test が落ちた。実機は 2 つの Unity の batch の process が同じ cache root を使う case で、
  一方が取得元の読みの前で止まっている間に、他方の `Inspect`（止まっている側の予約を 1 件示す）・別の revision の install・`Evict` が `Busy` にならずに
  終わり、止まっていた側も `Installed` になった。止まっている側を強制終了した case では、生存の file を OS が外した後の片付けがその予約と staging を消し、
  同じ identity の install が入った（[CONTENT_DIRECTORY_BUILD_FACTS](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「cache の lock を
  握る区間と 2 つの process」）。同じ checkout から 2 つ目の Unity の batch は起動しないので、2 つ目の process は同じ commit の `unity/` の写しから起こした。
  同じ checkout の 2 つの process、別名で開いた別の process、狭めた後の区間の長さ、cold、HTTP の取得元、大きい cache、別の PC は測っていない。

budget は installed、死んだ予約の staging、tombstone と単位の索引の写しと単位の記録の写し（`indexes/`。下の「単位の索引と取得」）の実 file bytes と、
生きている予約の bytes と、新規 request の予約を数える。生きている・生存の判定できない予約の staging の directory は歩かず（転送の途中の大きさで
二重に数えない）、記録の読めない・判定できない予約が在る間は使用量が不明（`UsageUnknown`）である。予約の記録と生存の file（`staging/` の直下の
`<guid>.lock` と `<guid>.reservation.json`）は `control/` と同じく使用量に数えず、予算の保証の対象の外である（記録は数百 bytes、生存の file は 0 bytes）。
予算を下げても、既に在る予約は取り消さない（その転送は公開まで進み、予算を超えた分は次の確保の追い出しか `BudgetUnsatisfied` で表れる）。
budget の値は、cache root の予算の記録（`control/budget.json`）が正常に読めればその値、無ければ呼び手が渡した値である（manifest の事前の判定も同じ値を使う）。
記録を書くのは明示の `SetBudget(bytes)` だけで、Framework は自分では書かない。`Evict(target)` の `target` は明示の目標で、記録に依らない。
根が守る entry、今回 request、利用 lease を持つ revision を強制削除しない。根は host が明示的に書き、install 成功だけでは根にならない。

#### 保持の根と利用の順

- **根:** 持ち主（host が渡す不透明な名前。SampleGame の Editor では checkout の project root を正規化した文字列）は contentSet ごとに、
  選択の根（`DeclareSelection(owner, contentSet, root?)`。null で外す）と起動の根（`MarkLaunched(owner, root, units)`）を 0〜1 件ずつ持つ。
  根は contentSet・revision・digest（目的 build は manifest の digest、単位の revision は索引の digest）の組で、まだ cache に無い revision を指してよい。
  `ReleaseOwner(owner)` はその持ち主の根を全て外す。根を書くたびに持ち主の最後の活動が今の時刻になり、期限（持ち主ごと。既定 14 日）を過ぎた根は守らない。
  時計が最後の活動より前なら有効とし、未来の最後の活動は誰かが根の記録を書く時にその時刻へ丸める。期限の 2 倍を過ぎた持ち主は、次の書き込みで記録から落ちる。
  Windows の単位 Playable は、`Application.dataPath` の絶対 path の区切り・末尾区切り・大小文字を正規化し、Player 用の名前空間で起動の根の持ち主名を作る。
  起動の根を `Written` で保存した時だけ、今の session の lease を保ったまま起動時の `Trim` を行う。記録済みの共有予算、他の根・read lease・生きた予約と、判定不能な物の扱いは store の規則に従う。
  Player の起動時診断は処理段、型付き状態、計数と安全な相対識別子を記録する。
- **根が守る entry:** 有効な根の contentSet の entry のうち、名前が revision と同じで receipt の digest が根の digest と同じ物（目的 build）と、
  名前が `<revision>.u.` で始まる物（単位。digest は照合しない）で、どちらも分類が投機でない物。起動の根が名指しした単位は分類に依らず守る。
  根は確保の要求の contentSet に依らず効く。
- **利用の記録:** entry ごとの分類（投機・利用済み）と利用の順（cache root に 1 つの通し番号。時計を読まない）を `control/usage.json` に持つ。
  要求の取得が entry に着く（installer の公開、再利用、到着点の観測が正常と判定した時）たびに利用済みと新しい番号を書き、先読みの取得は新しく入れた時だけ
  投機と番号を書く。`MarkLaunched` は名指しの単位と目的 build の entry を利用済みにして番号を進める。記録の無い entry は利用済み・番号 0 である。
  行は receipt の `installedUtc` の印で entry と照合し、印の合わない行は読まない（取り直した entry は古い分類を引き継がない）。entry の回収・隔離は同じ
  transaction でその行を消し、要求の確保は snapshot の後に installed に無い行と印の合わない行を落とす。取得の結果は記録の成否を internal の欄に持ち、
  記録の書き込みの失敗は取得を失敗させない。
- **回収の順:** 回収の候補（正常な entry から、根が守る entry・今回の対象・呼び手の保護の列を除いた物）を、投機（利用の順）→ 利用済み（利用の順）の順に、
  同じ順の中は `installedUtc` → `ContentSet` → `Revision` で並べる（`ContentEvictionPolicy`）。先読みの確保と、根の記録が判定できない時は
  候補を作らない（追い出しが要れば `BudgetUnsatisfied`）。利用の記録が判定できない時は、記録が無い時と同じに読む（全て利用済み・順 0 で、
  順は `installedUtc` の順に落ちる。候補は作り、追い出しは起きる）。
- **入るかの確認:** 新しい bytes を予約する確保は、片付けの後に「使用量 + 要求の bytes − 回収できる量 > 予算」なら何も消さずに `BudgetUnsatisfied` で失敗する。
  使用量は他の生きている予約の bytes を含む（上の「予約」）。組の確認は、同じ identity・digest・target の生きている転送の予約が在る単位の bytes を
  足さない（その単位は合流するので。死んだ・判定できない・digest の違う予約と修理の所有には足さない分を与えない）。組の確認は事前の下限の確かめで、
  確認の後・単位の受け入れの前に先の取得が終わる・死ぬとその単位は合流せず、単位の受け入れが予算を確かめ直す（入らなければ `BudgetUnsatisfied`）。
  生きている予約は回収の候補ではなく、
  容量の持ち主に `Reserved`（先読みの予約は `Speculative`）で載る。
  回収できる量は候補の bytes に、installed の単位が全て候補である単位の revision の写し（索引と単位の記録）の bytes を足した値。`Evict`（要求 0）には掛けない。
  `BudgetUnsatisfied` の失敗は `Data["CapacityHolders"]` と、取得の結果の `CapacityHolders` に容量の持ち主（根・今回の対象と保護・消せなかった物、contentSet、
  名前、bytes、根の持ち主）を載せる。
- **観測:** `Inspect` は entry ごとの分類・利用の順・最後の利用の時刻・根の持ち主と、根の列（期限と有効か）、予算の記録、回収できる量を返す。
  記録が読めない時も投げず、その欄は「記録なし」の値になる。
- **予算だけの読み:** `ReadBudget()` は `control/budget.json` だけを読み、木を歩かずに `Inspect().BudgetBytes` と同じ値を返す。記録が無い・
  判定できない・別の版・確定した破損は、どれも null で区別しない（「使える記録が無い」）。cache の lock が取れない時は `Inspect` と同じ例外の
  code で投げ、null を返さない（null は host が設定の値で記録を作る合図になる）。host が操作のたびに予算を照合する時はこの口を使う（SampleGame の
  host は Play の押下ごとに呼ぶ）。
- **測った設定:** 根・利用の順・回収の順・入るかの確認・組の確認・記録の欠落と破損・予算の記録・観測は、一時 directory の EditMode の test
  （Unity 6000.6.9f1、NTFS。時刻は store の internal の時計の口で進め、別の session は同じ cache root の新しい store と供給、利用の記録の書き込みの
  失敗は別の handle が `FileShare.Read` で `usage.json` を開いたままにして置き換えだけを失敗させた物）で示した。誤った実装（根を確保の要求と同じ
  contentSet でしか効かせない、単位の根を名前の完全一致で照合する、時計の逆行を期限切れと読む、入るかを確かめずに消してから失敗する、
  入るかの確認の回収できる量に写しを数えない、記録の予算を使わない、など 45 件）を当てると、どれも名指しの test が落ちた。実機は SampleGame の
  1 つの Editor で Play を 2 回押す case で、Play の成功の後に選択の根と起動の根が書かれ、別の contentSet の取得が容量を使っても Play に使った単位は
  残って根の無い entry が回収され、取得元を止めた次の Play が同じ revision で入った（[CONTENT_DIRECTORY_BUILD_FACTS](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)
  「保持の根が Play に使った単位を残す」）。この case の投機の単位は 0 件で（先読みが入れた単位に同じ Play の要求が着いた）、投機を先に回収する
  ことは offline の test だけで示した。合間の回収の `Evict` は、Editor の起動の時点で cache が空だったので実機では走っていない（見送りの行だけ）。
  別の Editor・古い版の OSM の process との競り、2 つ以上の持ち主、期限の実時間の経過、Player、HTTP の取得元、Domain Reload 有効の Play は測っていない。

物理削除は exclusive delete lease を取得し、lease の下で root 包含、reparse point を含まないこと、名前、receipt（通常の追い出し）を
確かめてから tombstone へ rename する。tombstone は登録できない置き場で、物理削除失敗時は残って使用量に数え続け、次の片付けの対象になる。
残った tombstone は同じ identity の取り直しを拒まない（取り直した entry は installed の別の path に入り、tombstone の片付けは元の path の
lease で待つ）。失敗時も lease を解放する。壊れた entry と記録は削除を止めず、下の「壊れと片付け」の区別で扱う。

#### 壊れと片付け

cache が壊れた・半端な状態でも、利用者が cache を操作せずに続けられることの契約（S4-3c-2）。判定は `ContentCacheDamage` の 1 か所の
policy で、1 つの entry の判定は store の `ClassifyInstalledUnsafe` が行う。

- **区別:** **確定した破損**は bytes を読めた上の不一致（receipt の構文・欄・置き場、`transport.json` と receipt の digest、manifest、
  file の集合・size・hash）か、親の directory の列挙で確かめた不在で、これだけを自動で隔離する。**判定できない**物（共有違反・
  access denied などの I/O、取消、lease・lock が取れない、reparse point、分類できない例外と code）は消さずに次の機会に判定し直す。
  例外は inner を辿って分類し、包んだ側の code だけで確定しない（`ReadJson` は I/O を `IoFailure`、構文の誤りを `InvalidManifest` で投げ分ける）。
  **別の版**（receipt の version 2 以上・未知の target、manifest の互換の不一致、`control/` の未知の file）は別の checkout の OSM では
  有効でありうるので自動では消さない。**identity の衝突**（同じ revision の名前で digest が違い、receipt と `transport.json` が自己一致）は
  破損ではなく、置き換えない。判定の順は「receipt の構文と置き場 → receipt と `transport.json` の自己一致 → 期待の digest との比較 →
  木と manifest」で固定する。**正常**は全 hash を通った時だけで、`Inspect` の `Entries` は「receipt の構造が読めた」entry である。
- **片付け（sweep）:** 容量の確保（install・写しの書き込み・`Evict`）の最初に transaction の中で走る冪等な段の列: (1) `staging/` の下を
  guid ごとに生存で分ける（生存の file が生きている・判定できない guid の物は、記録の有無・状態に依らず残して `DeferredBusy`・`Undetermined` に
  載せ、死んでいると確定した guid の staging・記録・生存の file の残りと、生存の file の無い guid の物と、guid でない名前は消す。印
  `staging-owner.json` の有無では分けない）、(2) `tombstone/` の下を全て消す（印の読める物は元の path の削除の
  lease を取る）、(3) installed の構造の判定（receipt だけ。hash しない）が確定した破損の entry を隔離する、(4) `indexes/` の一時 file と
  installed の単位が 0 の revision の写しを消す、(5) `control/` の確定した破損の記録と一時 file を消す。1 つの段の失敗は後の段を止めず、
  消せなかった物は結果（`ContentDeleteResult` の `Area`・`ContentSet`・`Path`、`DeferredBusy`・`DeleteFailed`・`Undetermined`）に残り、
  使用量に数え続けて次の片付けが続ける。先読みの確保（installed を変えない取得）は (1)(2) だけを行う。結果は `control/last-sweep.json` に
  写し（`Inspect` の `LastSweep`）、書けなくても片付けと取得を失敗にしない。
- **隔離:** 削除の lease は receipt に依らず置き場の path から作り（壊れた receipt の自己申告で別の identity の lease を取らない）、lease の
  下で判定をやり直して、まだ確定した破損の時だけ tombstone へ rename して消す。片付けの段 (3) の構造の判定は lock の中で行う。全 hash を
  要る判定（修理と `Verify`）は、削除の lease の中・lock の外で判定をやり直し、確定した破損の時だけ 1 つの entry の短い区間で tombstone への
  rename・利用の行の削除・tombstone の物理の削除を行う（区間の長さは 1 つの entry の削除の長さ）。使用中（登録・読み・別の process の lease）の entry は
  消さずに `DeferredBusy`。削除の前の安全の確認（reparse point を含まない、root の包含、名前が `Segment` を通る）は計測の walk とは別の
  契約で、通常の追い出しの候補と、最後の単位の追い出しが同じ transaction で消す写しにも掛かる（成り立たない entry は消さずに
  `Undetermined` で飛ばし、次の候補へ進む。成り立たない写しは残し、次の片付けが報告する）。書き込みの側も、install の staging と final、
  隔離と追い出しの tombstone は、作成と rename の前に root の包含と、cache root から書き先までに reparse point が無いことを確かめ、
  成り立たなければ書かずに失敗する（計測が置き場そのものの junction を 0 と数えても、その link を通して cache の外へ書かない・移さない）。
- **取得の中の修理:** 到着点の観測で対象が確定した破損なら、installed を変えてよい取得（先読みでない）は段 3 へ進み、installer が
  修理の所有（同じ identity の bytes 0 の予約。既に生きている予約・所有が在れば作らずに合流する）を短い区間で作ってから削除の
  lease を取り（別の lease に拒まれたら上限まで待ち、超えたら所有を返して `Busy` で entry を消さない）、lease の中・lock の外で判定し直す。
  確定した破損なら上の隔離の区間で消し、同じ所有のまま容量を確保して記録を転送の予約に置き換え、同じ呼び出しの中で取り直す（1 回の取得に 1 回。
  入らなければ `BudgetUnsatisfied`）。判定し直して正常なら隔離せず `AlreadyInstalled`、不在なら取り直し、identity の衝突・判定できないなら今どおり失敗する。結果の `Repaired` が真になり、`Diagnostics` に
  隔離の 1 行が載る（単位の供給の終わりの log は `repaired=<組の中の修理した単位の数>`）。登録は `Repaired` を再検証の代わりにしない。
  観測が判定できない・別の版なら `ArrivalFailure`、identity の衝突なら `ArrivalDigestConflict` で、どちらも消さない。
- **使用量:** 数えるのは cache root の下の物理の bytes で、reparse point は辿らずその link 自身を 0 と数える。列挙・属性・大きさの読みが
  失敗した部分木は「不明」で（置き場や部分木を「無い」と読むのは親の列挙で確かめた時だけ。属性の読みが拒まれた時の `Exists` の偽は
  不在の根拠にしない）、`Inspect` は投げずに `UsageComplete = false` と測れた分（下限）の `UsedBytes` を返す。不明の間、新しい
  bytes の予約は何も追い出さずに `UsageUnknown` で失敗し、予約の要らない再利用（`AlreadyInstalled`）と片付けの他の段は続く。
  `GarbageBytes` は staging・tombstone・確定した破損・写しのごみ・同定できない物の bytes。`control/` の下は容量の契約の外。
  属性と大きさは directory の列挙が item ごとに返す値（列挙の時点の写し）で読み、item ごとに問い直さない。だから列挙の後に消えた・伸びた
  file は、その回の値に列挙の時の大きさで入り、`UsageComplete` を偽にしない（読めない部分木の「不明」は、列挙・属性の読みの失敗だけを指す）。
  lock の外で cache の中を書く製品の操作は、生きている予約の `staging/<guid>/` への転送の書き込みだけで、計測はその directory を歩かず
  予約の bytes で数えるので、協調する書き手との間でこの差は生じない。名前空間を変える他の製品の書き込みは transaction の lock の中で走り、
  計測も同じ lock の中で走る。lock の外の書き手（製品でない process、手の操作）との競りは、下の「まだ保証しないこと」の別の process との競りのままである。
  内容の検証（`VerifyTree`）の木の列挙も同じ列挙の値で reparse point を判定し、path の引き当ては大小文字を区別しない（NTFS の上で大小文字だけ違う
  directory の区切りを持つ manifest を、不在と読まない）。削除の前の安全の確認の walk は、item ごとに属性を読み直す今の歩き方のままである。
- **保持の記録:** `roots.json`・`usage.json`・`budget.json` の確定した破損は意思を表さないので片付けが消す（失っても host の入力から作り直せる写し）。
  判定できない・別の版の `roots.json` の時は消さず、その回の確保は全ての正常な entry を保護として扱い（追い出しが要れば `BudgetUnsatisfied`）、
  `DeclareSelection`・`MarkLaunched`・`ReleaseOwner` は記録を書き換えずに `RecordUnreadable` を返す。判定できない・別の版の `usage.json` の時は記録が
  無い時と同じに読み（順は `installedUtc` の順に落ち、追い出しは起きる）、`budget.json` の時は渡された予算を使い、どちらも書き換えない（`SetBudget` は `RecordUnreadable`）。前の版の `known-good.json` は退役した名前として片付けが消す。
  記録が無いと読むのは `control/` の列挙に名前が無い時だけで、在るが属性の読めない記録と、列挙できない `control/` は判定できない物に倒す。
- **明示の操作:** `Clear(token)` は使用中の entry を除いて installed（別の版を含む）・staging・tombstone・写しを全て消し（使用中の entry と
  その revision の写しは残す）、`Verify(token)` は全ての entry をそれ自身の receipt の digest で全 hash して確定した破損を隔離し、entry ごとに
  `ContentVerifyStatus` を返す。どちらも取消を entry の間で見て、手を付けていない entry は消さずに `Undetermined` で返す。どちらも
  一覧を短い区間で作り、entry ごとに区間を切る（`Clear` は 1 つの entry の削除を 1 つの区間で、`Verify` は全 hash を読みの lease の中・lock の外で
  行い、確定した破損の時だけ上の隔離の区間を取る）。最後の片付けも別の区間である。だから区間の間に他の取得と `Inspect` が進み、`Clear` の
  一覧の後に入った entry は消さない。生きている予約の staging は `Clear` でも残る（上の段 (1) と同じ規則）。
- **cache root の path:** revision の lease（`RevisionProcessLease`）は path の文字列（`Path.GetFullPath` の後、大小文字を除く）の key に加えて
  identity（revision の名前と target）の key も取るので、revision の読みの lease と削除の lease は path の別名でも衝突する。transaction の lock・
  予約・生存の file は cache root の中の file と guid の名前で作るので、別名に依らない。長い名前で取った読みの lease と生きている予約が、同じ root を
  8.3 の短い名前（作れない環境では `subst` の drive）で開いた store の追い出し・片付けから守られることを、同じ process の中で確かめた。
  別名で開いた別の process の間は確かめていない（code の上では同じ OS の file に依る）。identity の key は cache root と contentSet を含まないので、
  別の root の同じ revision 名の lease とも当たる（安全側の過剰な保護）。
- **測った設定:** 区別・片付け・修理・明示の操作・使用量・保護の記録は、一時 directory の EditMode の test（Unity 6000.6.9f1、NTFS。
  共有違反は `FileShare.None` で開いたままの file、読めない置き場と列挙の拒否は現在の user の ACL の Deny、reparse point は junction、物理の
  削除の失敗は read-only の file、別の process の使用中は `RevisionProcessLease` を直接取った OS の lease、process の途中の停止は切れ目ごとの
  disk の状態を fixture で作った物）で示した。誤った実装（修理を先読みにも掛ける、読めない物を破損と読む、測れない部分木を 0 と数える、
  junction の置き場を通して書く、など 22 件）を当てると、どれも名指しの test が落ちた。実機は SampleGame の 1 つの Editor で Play を 2 回押す
  case で、cache に入った単位の file を 1 つ消すと、次の Play の先読みは消さずに諦め、要求の取得が単位を取り直して季節に入った
  （[CONTENT_DIRECTORY_BUILD_FACTS](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「壊れた単位を要求の取得が直す」）。
  別の Editor・Player の実 process との競り、8.3 の名前で開いた cache root（上の「cache root の path」の同じ process の中の確かめを除く）、rename の途中の
  電源断、Player での修理は測っていない。

#### cache の観測と明示操作

管理用の `Observe()` は、時点付きの `Available`、transaction 競合の `Busy`、読めない状態の `Unavailable` を返す。競合は最初の試行で返る。転送中も transaction が空いていれば予約・使用量・保持の根・利用状態を観測できる。確認できた使用中の状態は同じ process の記録に基づく。候補量は観測時点の policy 上の見積もりである。

`Trim` は cache の共有予算、未記録時は checkout が渡した予算を使う。`EvictDetailed` はその操作の上限を使う。最初に対象の集合を固定し、各 entry の transaction で現在の根・使用量・receipt と実体を確かめ、削除 lease を非待機で試す。結果は回収、保護、使用中による見送り、判定不能、失敗を項目ごとに返す。記録の書き込み結果と、その後の観測結果もそれぞれ読める。

`ClearDetailed` は根による保護を越えて片付け、使用中の lease と生きている予約を保つ。`VerifyDetailed` は全 hash と再判定で確定破損を隔離する。実体が入れ替わった項目は残す。回収・隔離の Runtime の行には rename と物理削除の成否が出る。lease と transaction を返してから log sink に渡す。

共有予算と checkout の根は `SetBudget` と `ReleaseOwnerOnly` で書く。根の解除は対象 owner の行だけに作用する。token を取る入口は transaction の待機から書き込み開始直前まで取消を受け付け、置換を始めた記録は既存の原子的な置換手順で閉じる。回収は独立した操作で始める。

#### 目的 build の索引と選択

publish は manifest に、その目的 build が含む root の一覧を任意の欄 `index` として書く（生成は
[18 章](18-asset-description.md) §4「配信用 transport の公開境界」）。`ContentPurposeIndex`
（`Runtime/BuildContent/Distribution/`）は、manifest の bytes と、呼び手が別に得た期待 digest だけを入力にする。
content の file を開かず、Content Directory を登録しない。

- **読みの順:** (a) 上限 4 MiB と digest の照合、(b) `index` の欄の有無、(c) 版に関係しない JSON の型の規則
  （`index` は object、`version` は 32 bit の整数、`entries` は object の配列、entry の欄は文字列）、(d) 版。
  欄が無いか版 0 は「索引なし」、版 2 以上は「未対応の索引」で、どちらも「含む」とも「含まない」とも答えない。
  上限の超過、digest の不一致、型の失敗、負の版、版 1 の値の失敗（欄の欠け、未知の kind、重複、空白だけの値）は
  検証の失敗である。
- **照合:** 登録した directory の解決（`ContentDirectoryIndex`）と同じ 1 つの規則（`ContentEntryTable`）を使う。
  空の表現は `Full` と読み、要求した表現が無ければ `Full` へ fallback する。表現を指定しない要求は `Full` だけに当たる。
  kind が違えば当たらない。
- **選択（`Select`）:** 呼び手が渡した順に候補を評価し、最初の「含む」か最初の検証の失敗で止まる。
  「含まない」「索引なし」「未対応の索引」の候補は理由を残して飛ばし、止まった後ろの候補は「未評価」とする。
  順は呼び手（host の policy）が決め、revision や contentSet の文字列の大小では決めない。
  どの候補も含まなければ「見つからない」で、成功ではない。
- **install との分担:** install と installed の再検証（`ContentManifestValidation.ValidateRequiredFields`）は、
  `index` があれば (c) の型だけを検査し、版と値は見ない。型の規則を保つ限り、新しい版の索引を持つ manifest も
  古い runtime が install できる。
- **選択が保証しないこと:** 読み口は `index` の欄だけを検査し、manifest の他の必須欄、互換性、`content/` の実在は
  見ない。選んだ build は、install と登録の検証を省かずに通す。

#### 単位の索引と取得

1 つの revision を単位に分けて publish した物（[18 章](18-asset-description.md) §4「配信用 transport の公開境界」）は、単位ごとの公開物
`<公開先>/<単位の identity>/`（今の transport manifest v1 と `content/`）と、revision の索引 `<公開先>/<revision>/revision.json` からなる。
単位の identity は `<revision>.u.<unit>`（`ContentRevisionIndex.UnitIdentity`）で、各単位は今の 1 つの目的 build と同じ形の installed revision として
`installed/<contentSet>/<単位の identity>` に入る（install・receipt・追い出し・削除の lease・tombstone は単位ごとに今のまま働く）。revision の同一性は名前ではなく、
利用者が pin する索引の bytes の SHA-256 で結ぶ。索引は各単位の manifest の SHA-256 を持つので、単位の manifest に索引を指す欄は無く、manifest の DTO・root の serialize の欄・
receipt は単位に分けない build と同じである。

- **索引の読み**（`ContentRevisionIndex.Read(bytes, pinnedSha256)`。`Runtime/BuildContent/Distribution/`）: 目的 build の索引と同じ順で、上限 4 MiB、digest、JSON の形と必須の欄、版（1 だけ）を見て、
  値を検査する: 単位の名前（`.` を除く Segment の文字の 1〜48 字。大文字小文字を無視して一意）、identity が revision と名前から作った値と同じこと、木の成立（親の無い単位は予約名 `common` の 1 つだけ、
  全ての親が索引にあり、環が無い）、bootstrap の単位の存在、同じ `(logical key, kind)` の全ての表現が 1 つの単位にあること、単位の間で root の key が重ならないこと。
  合わなければ検証の失敗（`ContentRevisionIndexFailure`）で、どの単位も返さない。
- **読み口:** 祖先の列は `Ancestors` だけが出し、取得と登録はそれを使う（別に実装しない）。`WithAncestors` は選んだ単位とその祖先を登録の順（親 → 子、同じ深さは名前の ordinal 順）で返し、
  `FindUnitOf` は key の単位を登録した directory の解決と同じ表現の規則で返す。未取得の単位も、登録せずに索引から選べる。
- **観測:** 索引は単位ごとの content の bytes と build の所要、単位の間の複製（2 つ以上の単位の閉包に入った source の asset の GUID とその単位、`content/` の sha256 が同じ file の数と bytes）を持ち、
  `BootstrapClosureBytes` は bootstrap の単位とその祖先の bytes の和を返す。閾値は持たない。祖先の単位（特に `common`）の肥大を見る材料で、分ける規則は持たない。
- **取得**（`ContentUnitAcquisition.AcquireAsync(request, indexSource, origins, store, token)`）: 索引を取得元の root からの相対の path `<revision>/revision.json` で読み、pin した digest で照合する。
  選んだ単位（bootstrap を含めなくてよい）にその祖先を全て足し、単位ごとに下の「取得元と取得」の調停を pin（単位の identity と索引の manifest の digest）で呼ぶ。選んでいない単位の照会と file は開かない。
  途中の単位が失敗したら残りを始めずに `UnitFailed` を返す（install 済みの単位は残る）。
  単位の取得が 1 つでも installed（`AlreadyInstalled` を含む）になった時だけ、検証済みの索引の bytes を cache の写し `<cache root>/indexes/<contentSet>/<revision>.json` に置き、置けなければ
  （予算が足りない `BudgetUnsatisfied`、IO の失敗 `IoFailure`）`Incomplete` にする。組の完全さは、写しを置いた後の 1 回の読み直しだけで決める（写しの予約が組の単位を追い出しうるので、保存の前の読みは根拠にしない）。
  読み直しで組の一部が installed でなければ `Incomplete`、読み直しが cache の lock を取れなければ（`Busy` など）組を確かめられないので例外を外へ出さずに `Incomplete`（理由つき）にする。
  `Acquired` は、写しを置いた後の読み直しで選んだ組が全て installed で索引と一致したこと（登録に使えること）である。`Incomplete` の直し方は同じ索引の digest での取り直しで、install 済みの単位は消さない。
  結果の cache の状態はその読み直しの値である。
- **進捗:** `AcquireAsync` の overload は `IProgress<ContentUnitAcquisitionProgress>` を受ける（単位の名前、組の中の番号（1 から、登録の順）と数、その単位の delivered / total、組の delivered / total）。
  組の total は取得を始める時に installed でない単位の索引の content の bytes の和、組の delivered は終わった単位の和と今の単位の delivered の和である。単位が終わるたびにその単位の delivered = total を 1 回報告するので、
  組を全て取れた時の最後の報告は組の delivered = total になる。取得元の切り替えで今の単位の delivered が戻ることがある（単調を約束しない）。組が全て installed なら報告しない。報告は読みの thread から同期に呼ばれる。
- **索引の探し方**（`ContentUnitAcquisition.FindIndexAsync(sources, contentSet, target, revision, digest, token)`）: 呼び手が渡した source の列を順に、`<revision>/revision.json` を読む。
  無い・読めない（不在・不通・例外・上限を超える大きさ）と、bytes の digest の違い（目的 build の pin や別の bytes）は次の source へ進む。digest の合った bytes は以後の source を見ずに確定し、
  索引の構造の検証に落ちれば `IndexInvalid`、contentSet・revision・target が要求と違えば `IdentityMismatch` で止まる（同じ digest の bytes はどの source でも同じなので、次の source で直らない）。
  取消は `Canceled`、どこにも無ければ `NotFound`。見つかれば検証済みの索引と読んだ source を返す。source は呼び手が作って渡し、破棄も呼び手の仕事である。ここで確かめたことを後の段の根拠にせず、
  取得と登録はそれぞれの段で索引の文脈との照合を持ち続ける。
- **installed の組の検証**（`ContentUnitAcquisition.VerifyInstalledSet(store, contentSet, target, revision, indexSha256, units)`）: 下の「単位に分けた revision の登録」の組の検証と同じ規則（internal の
  `InstalledRevisionUnits`）を公開する。`units` が null なら索引の bootstrap の組を検証し、成否・理由・検証した単位（登録の順）・bootstrap の単位の installed の `transport.json` の path を返す。
  成功は利用権ではなく、起動の登録は同じ検証をやり直す。host（Play の入口の候補）はこれを使い、検証の規則を写さない。
- **lease を持たせる取得**（internal の `AcquireLeasedAsync`。要求の時点の追加だけが使う）: 検証済みの索引を受けて索引を取得元から読み直さず、組の最後の読み直しの後に各単位の read lease を取って結果に持たせる
  （上の「単位に分けた revision の登録」の「単位の追加」）。
- **保護の範囲:** 1 回の取得の呼び出しの間は、組の単位の key をその取得自身の install の容量の確保（と写しの予約）の追い出しから守る（install の request の `ProtectedRevisions`）。永続はしない。
  別の取得、明示の `Evict`、掃除が組の単位を消すことは止めず、取得の最後の読み直しと登録の予約の中の再検証で検出して失敗にする（部分的な組を登録しない）。登録した単位は今の read lease で
  Play の終わりまで守られる。公開の `AcquireAsync` の終わりから登録までの間は守らない（要求の時点の追加は lease を持たせる取得で切らさない）。
- **索引の写し:** cache の transaction の中で一時 file と rename で書き、同じ bytes が既に在れば書き直さない（取り直しに余分な空きを求めない）。書く前に install と同じ規則で bytes を予約し、cache の使用量に数える。
  読む側は常に呼び手の pin した digest で照合し直し、写しを根拠にしない（無い・合わない時は「索引が無い」）。その revision の最後の単位を追い出し・削除する同じ transaction の中で消す。
  今の掃除は `indexes/` を壊れた file として扱わない。
- **単位の記録の写し**（`ContentUnitAcquisition.StoreUnitRecordsAsync(sources, store, index, diskBudgetBytes, protectedUnits, token)`。S4-4b-4）: 上書きの計画は全ての root の記録を要するが、単位の記録（単位の `transport.json` の `sourceFiles`・`sourceClosure`・`index`）は
  各単位の閉包に絞られて散る（[18 章](18-asset-description.md)「配信用 transport の公開境界」）。この口は索引の全ての単位の `<単位の identity>/transport.json` の bytes を取得元の列から読み、単位ごとに列の先頭から、索引の `manifestSha256` と digest が等しい最初の bytes を使い（受信した bytes の hash を根拠にしない）、
  `<cache root>/indexes/<contentSet>/<revision>.units/<unit>.json` に置く。**保証するのは単位の content（`content/` の下）を開かないことで、費用として全ての単位の `transport.json`（metadata）を読む。** 写しは 1 回の transaction・1 回の予約でまとめて置き、
  予約は install と同じ規則で使用量に数え、容量の確保は呼び手が渡した単位（取得した組と登録済みの単位）を追い出さない。同じ bytes は書き直さない。結果は `Stored`（全ての写しが在る）・`Incomplete`（読めない・合わない単位を失敗として残し、他の写しは置いた）・
  `Failed`・`Canceled` で、単位の取得の結果を変えない別の段である。読むのは Framework の Editor の計画だけで、internal の `ReadUnitRecords` が単位ごとに写しか installed の `transport.json` を索引の digest で照合し直し、
  どちらも無い・合わない単位を「記録なし」で返す（写しを根拠にしない）。写しの directory は、その revision の最後の単位を追い出す同じ transaction で索引の写しと一緒に消える。呼ぶのは SampleGame の取得の操作の単位の段で、組の取得が `Acquired` の後に 1 回呼ぶ（[35 章](35-declared-play-path.md)「単位に分けた revision の入口」）。
- **記録の写しの失敗と取消**（S4-4b-7）: `Failed` が何を残すかは cache が返した失敗の code で分かれる。予算の不足（`BudgetUnsatisfied`。予約は書く前に行う）と、その revision の単位が 1 つも installed でない時は、どの写しも置かない（`Reason` は `no record copy was saved` を含む）。それ以外の code（`IoFailure` ほか）では、写しを 1 つの予約の後に file ごとに置き換えるので、失敗の前に置いた検証済みの写しが残りうる（`Reason` は `may remain` を含む）。複数 file の巻き戻しは作らない。残った写しは読みが索引の digest で照合し直すので誤った記録にはならず、取得のやり直しで揃う。取消は各 source を読む前と、写しを置く直前（検証できた単位が 1 つ以上ある時の `WriteUnitRecords` の呼び出しの直前）に見て、`Canceled` はどの写しも置いていない。一部の単位だけ検証できた時にその点で取り消されると、`Incomplete` でなく `Canceled` になる。置き始めた後は token を見ない（cache の transaction の中で止めない）。記録の写しの失敗は、通常の Built の取得の失敗に上げない。
- **cache の読み口**（`ContentUnitAcquisition.Inspect(store, index)`）: 索引に対して単位ごとに installed（receipt の digest が索引と一致）か無いかと、revision として `Whole` / `Partial` / `None` を返す。
- **写しの残り:** 最後の単位の追い出しで写しの削除が失敗した時と、写しの書き込みが途中で落ちて一時 file が残った時は、その写しと一時 file が
  残って使用量に数え続け、次の片付けの (4)（上の「壊れと片付け」）が回収する。
- **まだ保証しないこと:**`Acquired` は読み直しの時点の事実で、その後に別の操作が組の単位を消すことは止めない（登録の予約の中の再検証が部分的な組を拒む）。
  取得の合流は要求の時点の追加の供給と SampleGame の host の取得の操作の中だけにあり、`AcquireAsync` は合流しない。

#### 取得元と取得

**取得元**（`IContentOrigin`、`Runtime/BuildContent/Distribution/`）は、検証する前の bytes を持つ場所である
（手元の publish 済みの directory、LAN、cloud）。到着点（installed cache）でも、要求時解決の供給元（`IContentProvider`）でもない。
取得元が答えるのは 2 つだけで、照会（`FindAsync`。contentSet・target と任意の revision を受け、`Found` / `NotFound` /
`Unavailable` で答える。「持っていない」は例外ではなく `NotFound`）と、見つけた 1 件の bytes の取得口を開くこと
（`OpenArtifacts`。今の `IContentArtifactSource` を返す）である。entry の所在は取得元だけが解釈する不透明な文字列である。
差込口は `UnityEditor` に依存せず、資格情報の引数を持たない（実装は host が資格情報ごと組み立てて渡す）。
手元の directory の取得元は `ContentOrigins.Directory(id, root)` で、root が無い時も「無い」と答える。
LAN の取得元は `ContentOrigins.Http(id, baseUri)` である（下の「HTTP の取得元」）。

- **呼び出しの契約**（`IContentOrigin` の doc）: 共通の側が取得元に行う 5 つの呼び出し（`FindAsync`、`OpenArtifacts`、取得口の
  `OpenReadAsync`、stream の `ReadAsync`、取得口と stream の `Dispose`）は、I/O を待つ間に呼び出し元の thread を塞がずに Task を返す
  （同期の 2 つは I/O をしない）。どの thread から呼ばれてもよい（Unity の main thread を要らない）。取得元に渡す token は呼び手の token
  ではなく共通の側の token で、呼び手の取消の後に thread pool の上で取り消される。期限は取得元の実装が持ち、共通の側は取得元ごとの
  期限を持たない。

- **head:** 取得元が、ある contentSet と target について勧める 1 件。置き場所は取得元の root の
  `.origin/<contentSet>/<target>.json`（`ContentOriginHead.RelativePath`）で、版 1 の欄は `version`・`contentSet`・`target`・
  `revision`・`manifestSha256`・`path`（root からの相対の directory。その下に `transport.json` と `content/`）、上限は 64 KiB。
  時刻の欄は持たない。版 2 は単位に分けた revision（上の「単位の索引と取得」）の head で、版 1 の欄に `form`（値は `"units"`）を足し、
  `manifestSha256` は索引 `<revision>/revision.json` の SHA-256、`path` は revision の名前と等しい物だけである（canonical。索引は常に
  `<revision>/revision.json` から読み、head から別の所在を引き継がない）。どちらの版も `manifestSha256` は「revision の入口の file の
  SHA-256」なので、head から digest を写す道具は revision の形を知らずに済む。読み（`ContentOriginHead.Read`）は、file の不在と版 0 を
  「head なし」（`NotFound`）、開けない時、版 3 以上と版 2 の知らない `form`（未対応）、形の失敗（型、欄の欠け、相対でない path、hash の形、
  照会と違う contentSet・target、版 2 の `form` の欠け、版 2 の `path` が revision と違う）を `Unavailable` にし、読めた head の形
  （`ContentRevisionForm.Whole` / `Units`）を `ContentOriginHeadRead.Form` と `ContentOriginEntry.Form` に持たせる。revision を指定しない
  照会は、版 2 の head を `Form` が `Units` の entry（申告の digest は索引の digest）で答える。revision を指定した照会には、head が版 1 で
  revision が同じならその entry を、それ以外（head が版 2 の時を含む）は root の直下の revision の名前の directory の `transport.json` を
  開けた時に、申告の digest の無い `Found` を答える（索引の digest を `transport.json` の digest として照合させない）。directory の列挙は
  使わない。書き手は 18 章「配信用 transport の公開境界」（版 2 は `ContentOriginHeadWriter.WriteUnits`）。
- **`.git-commits/`:** 取得元の root の `.git-commits/<commit>.json` は、Git の commit とその版の Content（contentSet・target・revision・
  `manifestSha256`）の対応である。CI が書き、checkout の道具が読んで pin の file にする（[`tools/ContentPin`](../../../../tools/ContentPin/README.md)）。
  取得の code はこの directory を読まない。
- **HTTP の取得元**（`ContentOrigins.Http`）: `baseUri` の下に手元の取得元の root と同じ配置（`.origin/` の head と revision の directory）を
  置いた static な server を読む。OSM は server を配らず、server の契約だけを持つ: GET で相対の path の file をそのまま返す、無い file は
  404、redirect しない、200 の応答は `Content-Length` を持つ（chunked と、接続の終わりを body の終わりにする応答は受けない）、`.origin` の
  ような `.` で始まる directory と拡張子の無い file も返す。照会（head と、revision の `transport.json`）の 404 は `NotFound`（head なし、
  revision なし）、それ以外の失敗（接続できない、期限、2xx と 404 以外、redirect、`Content-Length` の無い 200、head の読みの途中の切断）は
  `Unavailable` である。401・403 も「2xx と 404 以外」で `Unavailable` になる（認証は持たない）。取得の段（段 3）の失敗は全て取得元の側の
  失敗で、次の取得元で同じ対象の組を探す。照会ごとに取得口（`HttpContentArtifactSource`。`HttpClient` を 1 つ持つ）を作り、返す stream が
  取得口を所有して「stream → 取得口」の順に閉じる。開けなかった照会と打ち切った照会はその場で閉じ、照会をまたぐ状態と接続の再利用は
  持たない。LAN の取得元に `AcceptDeclared` を渡した時に確かめるのは、取得元の申告（head の digest）と渡された bytes が食い違わないこと
  だけで、同じ server が head と bytes を揃えて変えた時の真正性は保証しない。真正性は pin がある時だけである。
- **HTTP の取得口**（`HttpContentArtifactSource`。public）: redirect を辿らない。期限は 2 つで、合計の上限は持たない。応答の期限（既定
  30 秒）は request の送信で張り、応答の head（status と header）が来た時に解く。無通信の期限（既定 30 秒）は body の読みごとに張り、
  その読みが bytes を返した時に解く。少しずつ bytes が来続ける server は止まらないので、止めるのは呼び手の取消である。期限の失敗の文は
  固定の句で区別し（応答は `HTTP response headers timed out`、無通信は `HTTP response body idle timed out`）、取得の試行の理由にも入る。
  200 の応答に `Content-Length` が無い時は body を読まずに、body が `Content-Length` より短く終わった時は EOF を返さずに、どちらも
  `TransportFailure` を投げる（途中の切断を短い bytes と読み違えて整合性の失敗にしない）。public の `OpenReadAsync` は 2xx 以外（404 を
  含む）を全て `TransportFailure` にし、404 を区別する読みは HTTP の取得元だけが internal の口で行う。これらの規則は public な取得口の
  契約なので、調停を通らずに取得口を直接 installer へ渡す使い方（SampleGame の Delivery の窓の HTTP の install）にも同じく当たる。
  その使い方では取得口と stream の呼び出しは呼び手の thread で行われ、下の「取得元の呼び出しの受け止め」の外である（取得口は呼び手の
  token に応答の破棄を登録するので、取消の callback は呼び手の取消の thread で走る）。期限か取消で send・read を待たずに捨てた時は、
  捨てた task の終わりに、終わり方（成功・取消・失敗）に依らず、その linked の `CancellationTokenSource` を破棄する。捨てた task が
  終わるまでは残る（取得口の `Dispose` が `HttpClient` を閉じて中断する前提）。
- **実の 2 台の LAN での確認**（S4-3b-2、PR #286、6000.6.9f1）: 有線の PC で publish した revision（目的 build の版 1 の head と、単位に分けた
  revision の版 2 の head。publish の root を分けた）を、同じ LAN の Wifi の PC の窓のある Editor が LAN の取得元だけから取り、Play に使った。
  配る server は OSM の外の static な server（`python -m http.server`）と test の道具の模擬の server の両方で、上の server の契約は一般の
  static な server で足りた。確かめたこと: 目的 build の取得・照合・install と経路 Built の Play（`ContentDirectory`・`VerifiedDigest`）、
  別の PC の base に手元の上書きを重ねた Play（[35 章](35-declared-play-path.md)「宣言からの Play 経路」）、単位の起動の組と先読みと
  要求の時点の取得（`content:unitOriginHttp`）、単位の記録の写し（配る側の単位の記録と同じ bytes）。content の file の 1 byte の反転は
  `IntegrityFailure`、`Content-Length` に満たない切断は `NotFound`（LAN の試行は `Unreachable`、理由は `TransportFailure`）で、どちらも
  `installed/` にその revision（単位）は無く `staging/` は空、Play はそれを base にしなかった。応答の head の前で止まる server は
  約 30〜34 秒で応答の期限、body の途中で止まる server は無通信の期限、窓の Cancel は `Canceled` で止まり、どれも結果の時点で
  取得する側の Unity の process の、server への接続（`Established`・`CloseWait`・`FinWait*`）は 0 で、捨てた send・read は全て終わっていた。
  止まる server に 10 回続けて当てても、接続と終わっていない捨てた操作は増えなかった。値は [実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)
  「別の PC から LAN で取る（Editor、6000.6.9f1）」。
- **digest の出所:** installer は必ず期待 digest を受け取る。出所は pin（`ContentPin`。bytes と別の経路で得た revision と digest）と、
  申告（取得元の head に書いてあった digest）の 2 つで、結果に残す（`ContentDigestAuthority`）。host は取得元ごとに信頼
  （`ContentOriginTrust`）を渡し、Framework の既定は `PinnedOnly`、申告も使う取得元は `AcceptDeclared` である。pin があれば
  head と申告は使わず、pin の revision を照会して pin の digest で検証する。申告を認めた取得元は、そこに書ける人による差し替えを
  検出しない（出所は結果に出るが止めない）。`ContentLoadRecord` の由来と受け入れ根拠は変えず、どの取得元から来た revision も
  install の後は同じ `ContentDirectory` / `VerifiedDigest` である。receipt に取得の出所の欄は無い。pin を運ぶのは host で、SampleGame の
  host は checkout ごとの pin の file から宣言と target の pin を読んで要求に入れる（[35 章](35-declared-play-path.md)「pin の file」）。
  `ContentPin.ManifestSha256` は「その revision の入口の file の SHA-256」で、目的 build なら `transport.json`、単位に分けた revision なら
  索引の digest である。`ContentAcquisition` に渡す pin は目的 build の物で、単位に分けた revision の pin は host が
  `ContentUnitAcquisition.FindIndexAsync`（上の「単位の索引と取得」）で索引の digest として照合する（SHA-256 の衝突は無いと置くので、
  1 つの digest は 1 つの形にだけ当たる）。
- **調停**（`ContentAcquisition.AcquireAsync(request, origins, store, token)`）: 対象の組（revision と digest）を 1 回だけ決め、
  以後、別の revision へは進まない。取得元を当たる順は host が渡した列の順で、取得元の型や `Id` で分岐しない。
  1. **対象を決める:** pin があれば pin の組。無ければ `AcceptDeclared` の取得元を順に照会し、最初に digest つきで `Found` と
     答えた head（`PinnedOnly` の取得元は「pin が要る」と残して飛ばす）。照会の失敗・例外・digest の無い答え・照会と違う entry は
     理由を残して次へ。決まらなければ `NotFound`。pin の無い取得で決めた head が版 2（単位に分けた revision）なら、install せずに
     `UnitRevision`（`Revision`、`IndexSha256`（索引の digest）、`TargetOriginId`。attempt は `Target` の段の `UnitRevision`）を返し、
     下位の取得元の head へ移らない。組の取得は呼び手が `ContentUnitAcquisition` で索引の digest から行う。読めない版 2・版 3 の head は
     今の規則で次の取得元へ進む。
  2. **到着点を見る:** 対象の revision が在り、receipt の digest が同じで再検証が通れば `AlreadyInstalled` で、bytes の取得口を
     開かない。digest が違えば `ArrivalDigestConflict`（上書きしない）。確定した破損なら、installed を変えてよい取得は段 3 へ進み、
     installer が隔離して取り直す（上の「壊れと片付け」の「取得の中の修理」。先読みは `ArrivalFailure`）。cache を読めない・判定できない・
     別の版の時は `ArrivalFailure`（消さない）。
  3. **取得元から取る:** 照会の失敗、`transport.json` に届かない・読んでいる途中の失敗、bytes が対象の digest と違う時は、
     理由を残して次の取得元で同じ対象の組を探す。digest は同じで manifest が壊れている・identity か target が違う・互換でない時は
     `TargetUnusable`（同じ bytes なので他の取得元でも同じ）、budget を超える時と cache の側の失敗は `ArrivalFailure` で終わる。
     installer が成功すれば `Acquired`（その間に別の操作が同じ revision を入れて再利用で返れば `AlreadyInstalled`）。取得元が尽きた時、
     整合性の失敗が 1 件でもあれば `IntegrityFailure`、無ければ `NotFound`。
  - **取得元が尽きた時の分類（S4-3b-4）:** 状態・理由・attempts とは別に、取得元が尽きた 2 つの枝（段 1 で head が決まらない、段 3 で
    取得元が尽きた）でだけ、internal の分類の印 `ContentAcquisitionResult.Exhausted` を置く（public の状態の値は変えない）。印は取得元ごとの
    最後の試行の種類から `ContentAcquisitionRules.ClassifyExhausted` の 1 か所で決める: 整合性の失敗が 1 件でもあれば `Integrity`（届かない
    取得元と混ざっても）、使えない答え（照会の例外・照会と違う entry・digest の無い答え・pin が要る取得元）が混ざれば `Settled`、届かない
    取得元（照会の `Unavailable`、pre-read・install の取得元の側の失敗）が 1 件以上あれば `Unreachable`（404 の取得元と混ざっても。届かない
    取得元が戻れば取れうる）、全ての取得元が 404 なら `Absent`、取得元が無ければ `Settled`。照会の行動は種類に依らず次の取得元へ進むまま
    である。単位の取得は常に pin つきで段 1 を通らないので、単位の供給の失敗の行（上の「単位の追加」）が読むのは段 3 の印である。
- **失敗の振り分け**（`ContentAcquisitionRules`）: installer の失敗 code だけでは決めない（同じ code が取得元の側と到着点の側の
  両方から出る）。段と、guard（`ContentOriginGuard`）が取得元の open・read の失敗を観測したか、guard が installer へ渡した bytes
  そのものが対象と食い違ったか（`transport.json` の SHA-256 か上限、content の file の大きさか SHA-256）で決める。どちらも無い失敗と、
  installer の失敗の後に cache を読み直して対象が在る時は、到着点の側とする。hash の違いと「短い」は EOF まで渡した時だけ確定する。
- **取得元の受け止め:** 取得元を信用しない。照会の答えも bytes も検証を通るまで使わない。到着点へ書くのは installer だけで、
  調停は cache に書かず、先に読んだ manifest を install の根拠にしない。guard は取得元の例外を installer へ
  `ContentDeliveryException(TransportFailure)` で返し、取得元が自分で投げた `OperationCanceledException` も取得元の失敗にする。
  取得口と stream の `Dispose` の例外と、打ち切った task の後で走る遅れた後片付けの例外は投げ直さず、結果の `Diagnostics` に入れる。
  後片付けは成功・取消・元の失敗の結果を上書きせず、結果を作った後に来た分は入らない。呼び手の取消の後の後片付けは待ちが直ちに
  打ち切られうるので、その例外が `Diagnostics` に入ることは保証しない（取消の無い経路では結果を作る前に入る）。
- **取得元の呼び出しの受け止め**（internal の `ContentOriginCallScope`。guard は検証・証拠・進捗の数えを持ち、呼び出しを scope に頼む）:
  5 つの呼び出しを thread pool の上で行い、呼び手の取消で待たずに打ち切る。契約に反して thread を塞ぐ実装も、取得を止めず、cache の
  lock を持ち続けさせない。呼び手の取消は、取得元へ渡した token の取消を thread pool の上で行うことだけを予約するので、取得元がその
  token に登録した callback が塞いでも投げても、呼び手の `Cancel()`（Editor の main thread を含む）は止まらず例外も受けない（callback の
  例外は後片付けの失敗と同じ扱い）。stream と取得口の `Dispose` も thread pool で行い、呼び手（installer の stream の破棄、調停の結果作り）は
  それが戻るか呼び手の取消までは待つ。
- **stream と取得口の寿命:** 取得口は、それが開いた全ての stream の破棄（打ち切った読み・打ち切った open の後の遅れた破棄を含む）が
  終わった後にだけ破棄される。打ち切った読みが戻らない間は、その stream も取得口も破棄しない。打ち切った open が後で返した stream と、
  打ち切った読みが後で戻った stream は、戻した thread でその場で破棄する。scope の寿命は 1 回の試行より長く、最後の遅れた呼び出しが
  戻って最後の資源を閉じた時に終わる。
- **取消:** 呼び手の token の取消は `Canceled`。取得元が応じなくても待たずに打ち切り、installer の staging の片付けと cache の
  lock の解放を待ってから戻る。打ち切った読みが後で終わっても installer の buffer には書かない。installer が取消を見る最後の点
  （最後の file の、取得元からの最後の読みが戻る時）より後の取消は見ないので、その取得は `Acquired` で終わる。例外は、公開の lease が
  別の削除の lease で拒まれて実際に待つ間で、そこでは取消（待ちの前に来ていた物を含む）を見て staging を片付け `Canceled` で終わる
  （上の「公開の lease」）。最後の点より後の
  `Dispose`（最後の file の stream、公開の後の取得口）が塞いでいる間に取り消すと、待ちを打ち切って公開した `Acquired` を返す。
- **進捗:** `AcquireAsync` の overload は `IProgress<ContentAcquisitionProgress>`（`OriginId`、`DeliveredBytes`、`TotalBytes`）を受ける。
  渡した bytes は 1 つの取得元から installer へ渡した content の file の bytes の累計で、取得元ごとに 0 から数え（次の取得元へ進むと、
  その最初の報告は 0）、`transport.json` は数えない。全体の bytes は対象の manifest の content の file の大きさの和である。到着点に既に
  在る時（`AlreadyInstalled`）は報告しない。報告は読みの thread から同期に呼ばれ、同期 context へ移さない（表示へ移すのは受け手の仕事）。
- **呼べる thread:** `AcquireAsync` はどの thread から呼んでもよい（Unity の main thread を要らない）。同じ cache root に同時に 2 つ呼ぶと、
  別の identity の取得は転送を並行して行い、同じ identity・digest の取得は installer の受け入れで先の予約に合流して待つ（上の「同じ identity の
  合流」）。lock は区間の間だけで、区間の待ちが上限を超えた時だけ到着点の側の失敗（`ArrivalFailure`、`Busy`）になる。
- **転送の間の cache の lock:** installer は取得口からの読みと staging の全 hash を lock の外で、予約の生存の file を持ったまま行うので、転送の間も
  他の install と `Inspect` は区間の待ちの後に進む。到着点の判定・再利用・公開は検証した entry の revision の読みの lease を取ったまま返し、
  host の口 `AcquireHeldAsync`（`ContentAcquisition` と `ContentUnitAcquisition`。`ContentHeld<T>` の `Dispose` で返す）はそれを呼び手へ渡す。
  単位の組の取得は単位ごとに受け取った lease を組の終わりまで持つ。成功でない結果は lease を持たない。SampleGame の host は、保持を選択の根の
  宣言が返った後まで持ち、取得の操作が走っている間 Play の入口が候補を検証せずに拒否する（35 章「宣言からの Play 経路」）。
- **移動の再試行:** installer の staging → final の公開と、削除・隔離の tombstone への移動は、coordinator の公開と同じ
  `ContentStagingMove` の条件と上限（18 章 §4「選択済み content の Content Directory build」）で一時的な失敗を移し直す。移し直しの待ちの間も
  その区間の cache の lock は持ったままである。
- **古い install を消しうる:** installer の容量の確保は、budget を超える時に今回の対象でも根が守る entry でもない install を、上の「回収の順」で消す。
  取得は成功だけでなく、失敗や取消で終わっても、今まで Play が使っていた revision を消しうる。結果の `RemovedInstalls` は、調停が
  installer の呼び出しの前後で cache を読んだ観測の差（`<contentSet>/<revision>`）で、transaction の外で読むので他の操作の削除も
  入りうる（原因の帰属ではない）。staging の片付けの失敗は `Diagnostics` に載る。

---

## 3. 設計思想

### なぜ概算精度は重要でないか

- MeshShader / LOD によってメッシュ頂点数がフレーム毎に動的に変化する
- Texture Streaming によって Mip レベルが距離に応じて動的に変化する
- 実際の VRAM 使用量はフレーム毎に変わる → 静的な概算は参考値でしかない

### それでもバジェットが必要な理由

- 上限がないと際限なくロードする
- バジェット超過時に「品質を下げる / アセットを捨てる」の判断基準になる
- テレメトリで実使用量とバジェットの関係を追跡できる

---

## 4. レイヤー構成

```
┌──────────────────────────────────────────────────────────┐
│  Game 層 (SceneDirector から透過的に利用)                  │
├──────────────────────────────────────────────────────────┤
│  IAssetManagement ← スコープ付きロード/解放 + 常駐キャッシュ   │
│    ├── IAssetHandle / ISceneHandle                         │
│    ├── AssetKey / AssetOwner / SceneLoadOptions             │
│    ├── AssetRegistry ← refcount + owner tracking            │
│    └── AssetResidentCache ← refcount 0 退避 / LFU エビクション│
│          └── IBudgetProvider (MemoryBudgetConfig)            │
├──────────────────────────────────────────────────────────┤
│  IQualityPolicy (将来)      ← バジェット超過時の品質戦略     │
├──────────────────────────────────────────────────────────┤
│  IStreamingProvider (interface)                            │
│    ├── ILodProvider         ← Mesh LOD 制御              │
│    │     └── UnityLodGroupProvider (Unity LODGroup ラップ) │
│    └── IMipStreamingProvider ← Texture Mip 制御          │
│          └── UnityTextureStreamingProvider (Unity 標準)    │
├──────────────────────────────────────────────────────────┤
│  AddressableBackend         ← Addressables を呼ぶ唯一の実装 │
│  Addressables (Unity)       ← 実際のロード/アンロード      │
│  LODGroup (Unity)           ← Mesh LOD 切替              │
│  Texture Streaming (Unity)  ← Mip レベル制御             │
└──────────────────────────────────────────────────────────┘
```

---

## 5. Interface 設計

### 現行 AssetManagement API

```csharp
public interface IAssetManagement
{
    UniTask<IAssetHandle<T>> LoadAssetAsync<T>(AssetKey key, AssetOwner owner, CancellationToken ct = default)
        where T : UnityEngine.Object;
    IAssetHandle<T> LoadAppAssetSync<T>(AssetKey key) where T : UnityEngine.Object;
    UniTask<ISceneHandle> LoadSceneAsync(
        string sceneIdentity,
        SceneAssetDescription desc,
        string variant = "",
        SceneLoadOptions options = default,
        CancellationToken ct = default);
    UniTask UnloadSceneAsync(string sceneIdentity, CancellationToken ct = default);
    UniTask<GameObject> InstantiateAsync(AssetKey key, Transform? parent = null, bool worldSpace = false, CancellationToken ct = default);
    UniTask<IAssetHandle<T>> LoadContentAssetAsync<T>(string logicalKey, string representation, AssetOwner owner, CancellationToken ct = default)
        where T : UnityEngine.Object;
    UniTask<ISceneHandle> LoadContentSceneAsync(string sceneIdentity, string representation, SceneLoadOptions options = default, CancellationToken ct = default);
    UniTask<GameObject> InstantiateContentAsync(string logicalKey, string representation, Transform? parent = null, bool worldSpace = false, CancellationToken ct = default);
    void Release(IAssetHandle handle);
    void ReleaseScene(string sceneIdentity);
    void ReleaseAll();
}
```

`AssetOwner.App` / `AssetOwner.Scene(sceneIdentity)` / `AssetOwner.Bind(go)` / `AssetOwner.Manual` で寿命を明示する。内部 backend は `IAssetBackend` で、`AsyncOperationHandle` / `SceneInstance` / `Addressables.` は公開 API に出さない。

### アセットの取得と返却

Bind 先の GameObject は、ロードの受付と取得の確定に必要になる。待機中に破棄された場合は `OperationCanceledException` で終わる。
`LoadAssetAsync` は、同じキーのロードが走っていれば合流する。渡した `ct` が止めるのは、その要求の待ちだけである。

- 合流したほかの要求は続く。backend のロードには、どの要求の token も渡さない。
- 要求ごとに、取得の確定と取消の先に来た方で 1 回だけ決まる。取得が確定した後の取消は効かず、handle が返る。
- 取り消し済みの token を渡した要求は、アセットが読み込み済みでも、キャッシュに在っても、取消で終わる。
- 全員が取り消した後に読めた物は、発行元へ 1 回返す。
- 読み込みの失敗は、まだ待っている全員に届く。

`LoadContentAssetAsync` は合流しない（下の Content Directory の規則）。

Addressables の共有ロードは、有効な待ち手の取得を全て台帳に載せてから呼び手を再開する。共有結果に持ち手がいない時と、同期・非同期の別の token が既存の台帳項目と競合した時は、未採用の token だけを発行元へ一度返す。
Content Directory で先頭の取得が失効した場合は、その取得の token を発行元へ返す。後続は gate を通って自身のロードを行う。

同じアセットを複数回取得しても、ハンドルごとに一回分を所有する。`Release(handle)` と Scene・GameObject の自動回収のうち、先に到達した方がその一回分を返す。同じハンドルを再度返したり、別の `AssetManagement` が発行したハンドルを渡したりしても、他の取得は減らない。

最後の取得を返した時点で、アセットは常駐キャッシュまたは backend への返却に進む。返却済みのハンドルも共有中の同じ項目は読み取れる。最後の取得が終わると `IsValid` は `false`、`Value` は `null` になり、同じアセットをキャッシュから再取得しても旧ハンドルは復活しない。

### Scene 解放の役割分担

| API | 用途 | Scene backend Unload | 同期性 |
|---|---|---|---|
| `UnloadSceneAsync` | 通常 gameplay（個体の片付けの実体の段） | する | await 可能 |
| `ReleaseScene` | 所有アセット解放（個体の片付けの最後）。未 Unload Scene 本体が残っていると例外。1 つの返却が投げても残りを返し、最後に例外（1 件なら元の例外、複数なら `AggregateException`）。返せなかった asset は、次の `ReleaseScene` が返す | しない | 同期 |
| `ReleaseAll` | quitting / SubsystemRegistration の Shutdown。Unity 解体済み前提。返せない asset が在っても、ログして最後まで進む | **しない**（directory は `ReleaseSceneTokenAfterPlayStop`。Addressables Unload は呼ばない） | **同期**。続けて `CompletePlayStop`（`StopAndDrain` は待たない） |

#### Shutdown をまたぐロード

`ReleaseAll` は、実行中の新規 Scene ロードと、境界をまたいで確定しようとする旧ロードを `ObjectDisposedException` で終える。Addressables、Content Directory、Editor Snapshot のいずれも、旧結果から台帳を更新したり、管理ハンドルを返したりしない。旧 directory の成功 token は発行元に一度返す。Play 停止開始後は、caller 取消の後始末で native Scene unload を新しく開始・再試行しない。

`UnloadSceneAsync` は、復帰時に開始時と同じ台帳行が残る場合にだけ unload 済みの印を付ける。Content Directory の明示 close と同期 Play 停止は、開始時に捕捉した directory が現在も登録中の場合に、その登録を外す。Scene の行は、読んだ登録と表現を持ったまま変わらない。`ReleaseAll` を挟まずに登録だけが外れて残った Scene と、外れた後に成功したロードの Scene は、次の登録では再利用されず、unload するまで同じ identity の要求を `EntryAmbiguous` で拒む。`ReleaseAll` 単独で世代が進み同じ directory が残った場合は、旧 Scene 行への更新を打ち切り、その directory の close と登録解除を完了する。進行中の unload と同期 Play 停止が重なったときも、Scene token の返却は一度に限られる。

Unity が動き続ける起動失敗や管理インスタンス再利用では、境界の後に Additive ロードが成功して旧 Scene と GameObject が Hierarchy に残ることがある。Addressables の native handle も残りうる。後の Director は同じ名前でロード済みの Scene を既存 Scene として扱う経路を持つ。Shutdown 契約の保証は管理側の台帳とハンドルの整合までで、実 Scene の回収や同名再利用の挙動は保証しない。

Play Mode 終了で `Addressables.UnloadSceneAsync` を呼ぶと `Cannot find handle for scene` になり得るため、
`ReleaseAll` は意図的に Addressables backend Scene Unload を行わない。directory の Play 停止完了は
続けて同期 `CompletePlayStop` が所有し、`StopAndDrain` は明示 close だけが使う。`.Forget()` による
非同期 Unload も持たない。

Editor の snapshot の Play では、台帳は外で読んだ Scene（Play 前の複製）を 3 つ目の種別として預かる（下の「Editor snapshot の供給元」）。
`UnloadSceneAsync` は預かった Scene を預け元の unload に渡し、`ReleaseAll` は台帳の印だけを倒す（Unity が解体する）。
`CloseContentDirectoryAsync` は directory の token の Scene だけを unload し、預かった Scene は close の後も台帳に残る。

### 要求時の Content 解決（`Runtime/ContentResolution/`）

呼び出し側が供給元の種類や所在を知らないまま、要求に対して候補を得てロードし、何をどの供給元から得たかを説明するための任意の層である。

| 型 | 役割 |
|---|---|
| `ContentRequest` | logical key、kind（Scene / Object）、表現、任意の fallback の表現、expected identity。resolver も provider も書き換えない |
| `IContentProvider` | 供給元。候補の有無を `Available` / `NotFound` / `Unavailable` / `Rejected` で答えるだけで、bytes の取得や install はしない |
| `IContentCompatibilityRule` | 候補を採ってよいかの規則。製品の実装は `ContentCompatibilityRule`（下記）で、host が policy に渡す |
| `ResolutionPolicy` | provider の順序と規則 |
| `ContentResolver` | 上の 3 つを順に当て、probe ごとの結果を残す。Unity に依存しない（`Core/`） |
| `ContentRequestLoader` | 採用した候補の供給元が準備の口を持てば準備を待ち（下の「単位に分けた revision の供給元」）、その後に供給元に実ロード元との一致を尋ね、一致した時だけ既存の `LoadContentSceneAsync` / `LoadContentAssetAsync<T>` に渡し、handle と `ContentLoadRecord` を返す |

- **順序・可用性・互換は別の判定である。** 供給元の順序、候補があること、候補を採ってよいことを混ぜない。採用した時点で以後の供給元を probe しない。不在・不達・規則の不採用は記録して次へ進む。
- **fail-closed:** 採用、identity の無い `Rejected`、pin の食い違い、`Fault`、取消の 5 つだけが探索を止める。候補は受け入れ根拠（`ContentAcceptanceBasis`）を申告し、供給元の種別ごとの固定表に合わなければ規則が採用しても採用しない。`Rejected` が 4 欄そろった identity を伴うときは、その identity と全欄一致する検証済みの候補だけで修復できる。この pin は 1 要求の中だけで持続する。
- **`IAssetManagement` に member を足さない理由:** 探索と由来は任意の機能なので、使わない利用者の必須依存にしない。loader は AssetManagement の public だけを使い、同じ assembly の internal を呼ばない。別 asmdef に分けていないので、コンパイルでは防げない。この点を確かめる検査は常設していない。
- **所有と解放は既存の契約のまま。** `Release`、`UnloadSceneAsync` → `ReleaseScene`、`ReleaseAll` を使い、解放 API を足さない。loader の失敗の後に、Addressables・source・別の directory へ読み直さない。

#### 登録した directory の供給元（`Directory/`）

実在の供給元は、検証済みの installed revision から登録した session の層を答える `RegisteredDirectoryProvider`（internal）と、単位に分けた revision の session を答える `RegisteredUnitsProvider`（internal）である。
1 つの directory の登録には供給元 1 つ（id `registered-content-directory`）、base に上書きを重ねた登録には層ごとに 1 つ（上書き `registered-content-overlay` → base の順）、単位の session には 1 つ（id `registered-content-units`）、上書きを重ねた単位の session には上書き `registered-content-overlay` → 単位の順に 2 つを作る。
`RegisteredDirectoryRoute.TryCreate` が、登録した session と実物の `AssetManagement` から、供給元・互換の基準・policy・loader を組み立てる。起動の配線と test は同じ関数を使う。
`Provider` は base の層の供給元で、上書きの層の供給元は `OverlayProvider` にある（起動の log と既存の利用者が読む意味を変えない）。単位の session の route は base の層の供給元を持たず（`Provider` を読むと例外）、`UnitsProvider` を持ち、上書きを重ねた単位の session では `OverlayProvider` も持つ（上の「単位の base に重ねる上書き」の route）。

- **対象は検証済みの登録だけ。** session が `VerifiedInstalledRevision`（contentSet・revision・target・manifest の SHA-256 と、検証で読んだ manifest の Unity の版・root schema の版）か、単位の組の `VerifiedUnits`（下の「単位に分けた revision の供給元」）を持つ時だけ組み立てる。持たない登録（`directoryPath` の明示、Player に同梱した directory など、installed cache の外の path）には「作らない」と理由を返す。検証済みの登録で組み立てが失敗した時（その session を登録していない `AssetManagement`、受付を止めた session）は例外を投げる。結果はこの 3 通りだけである。
- **候補の値の出所。** identity は登録の検証済みの 4 欄、受け入れ根拠は `VerifiedDigest`、経路は `ContentDirectory`。互換の事実（`osm.compat.engineVersion` / `osm.compat.rootSchemaVersion`）は検証で読んだ manifest の値から作る。基準は contentSet と target が登録の検証済みの値、root schema が `ContentManifestValidation` の定数（この runtime が受け付ける値）で、revision は固定しない。基準に engine（Unity）の版は無い（下の「候補の互換判定」）。事実と基準を同じ定数から作ると判定が常に通るので、出所を分けている。
- **上書きを重ねた登録の候補。** 各供給元は、session の層の解決（load の入口と共有する、上の「logical key の解決」と「id による影」）が自分の層を選んだ時だけ候補を返す。
  base の供給元は、上書きの層が選ばれた要求に `NotFound`（影なら理由にそう書く）を返す。上書きの候補は由来 `ContentOverlay`・受け入れ根拠 `RecordedBaseMatch`・経路 `ContentDirectory`、
  identity は上書き自身の contentSet・build identity・target と空の digest（上書きは install も publish もされない）、互換の事実は上書きの root の記録から作る
  （base の 4 欄 `osm.compat.overlayBase*`、build した Editor の Unity の版、root の schema）。互換の基準は base の検証済みの値のままで、上書きの候補は記録した base の値を基準と比べる。
  上書きの候補の digest は空なので、上書きを pin で選ぶ要求は作れない（上書きの登録中に base の版を選べないことの帰結）。
- **単位に分けた revision の供給元（S4-4b-2）。** `RegisteredUnitsProvider` は、供給を付けた単位の session にも付けない単位の session にも作る（由来 `ContentDirectory`、受け入れ根拠 `VerifiedDigest`、経路 `ContentDirectory`）。Editor の Play と遊べる Windows Player の単位起動では、`RegisteredDirectoryRoute.TryCreate` がこの供給元を resolver の policy に結び付け、`ContentRequestLoader` を `SceneDirector` と initializer の protected `ContentLoader` に渡す。起動での配線条件は [04 章 §4.6](04-app-startup.md#46-play-from-any-sceneeditor-対応)。
  - **候補:** 索引の `FindUnitOf` が答える key には、その単位が登録済みでもまだでも候補を返す。`FindAsync` は取得しない（副作用を持たない）。表現は単位の中の今の規則（要求の表現が無ければ `Full`）で、
    未登録の単位は索引の root の一覧で決める（登録の後の root の entry の集合が索引と等しいことは追加の検査が確かめる）。identity は (contentSet、単位の identity、target、索引の単位の manifest の digest)、
    互換の事実は索引の Unity の版と root schema と `osm.compat.unitRevisionIndexSha256`（session の索引の digest）である。基準は contentSet と target が索引の値、root schema が Distribution の定数で、
    revision は固定しない（単位ごとに identity が違う。1 つの session の候補は全て 1 つの索引の digest の単位なので、要求をまたぐ revision の一貫は構成で保たれる）。要求の expected identity は、
    単位の identity と単位の manifest の digest で書く（revision の値で書くと今の規則のとおり不一致）。
  - **準備:** 供給元は internal の `IContentCandidatePreparation`（`PrepareAsync(candidate, assetManagement, token)`）を実装し、供給の `EnsureRegisteredAsync` を呼ぶ。loader は解決の `await` の後、経路の確認の後に、
    候補の供給元が準備を持てば `await` し（完了は main thread）、その後に照合（同期）と content 入口を呼ぶ。準備の失敗（取得の失敗、lease の中の検証の失敗、追加の失敗、供給の停止、供給を付けていない session の未登録の単位）は
    `ContentResolutionException`（`ContentLoadRejection.CandidatePreparationFailed`、内の例外に理由）で、待ち手自身の token の取消だけは `OperationCanceledException` のまま通す。準備を持たない供給元の候補には `await` を足さない。
    採用した候補だけを準備するので、採られない候補の単位は取らない。
  - **照合:** `IsLoadedBy` は、session がその `AssetManagement` に install され受け付けていて、候補の供給元・由来・根拠・経路が一致し、今の層の解決が候補の単位の登録済みの層を指し、identity がその層の検証済みの値と等しい時だけ真である（未登録の単位の候補は偽）。
    照合の後、content 入口は load の gate の後に受付を確かめ、session の load は追加の待ちの後に受付と解決をやり直す。間に単位が足されても層は増えるだけで、key の単位は索引で決まるので答えは変わらない。
  - **直接の経路は取得しない（host の規約。Framework は強制しない）:** Player の単位起動でも、要求をきっかけに `EnsureRegisteredAsync` を呼ぶのは loader（と loader を使う `SceneDirector`）の経路だけである。content 入口を直接呼ぶ利用は、未登録の単位の key に今の `EntryMissing`（理由に単位の名前）を返し、取得しない。
    そのため直接の読みの content は、読む時点で登録済みの単位に在る必要がある。(a) 起動の時に直接読む物（UICommon・SceneResourceMap）は bootstrap の組に置く。(b) `SceneBase` の付随 asset は、その Scene の node か祖先の node が宣言した物だけを読み、
    単位の木は SceneGraph の木から作り、asset の持ち主は [27 章](27-folder-structure.md) §3.4 の軸 B の置き場（宣言した node の folder）から決まるので、その Scene の単位か祖先の単位に在り、Scene を loader で準備した時点で登録済みである。
    軸 B に反して付随 asset を兄弟の node の folder に置くと兄弟の単位に入り、読む時点で未登録なら `EntryMissing` になる（host の置き場の規約の違反）。起動の時の検査は無い。
    (c) Editor の Play の開いた Scene の複製は loader の準備を通らずに load される（下の「Editor snapshot の供給元」）ので、(b) の規約だけでは複製の Scene の単位が登録済みにならない。起動が複製を load する前に複製の単位を供給で揃える（[04 章](04-app-startup.md#47-設定の読み込みappconfig) §4.7「単位に分けた revision の起動の設定」の段 `ensure-snapshot-units`。S4-4b-8）。
    付随 asset の読みを要求の時点の取得に繋ぐ形（content 入口の契約の変更）は採っていない。
    SampleGame はこの規約を境界と置き場で満たす: UICommon と SceneResourceMap は合成の root として `common`、初回 Scene の `Title` は bootstrap の単位 `OutGameScene` に入り（bootstrap の組 `{common, OutGameScene}`）、
    付随 asset の root は宣言した node の Scene の単位かその祖先の単位に入る（`SampleGameUnitLayoutTests` が `spring-full` の layout で確かめ、実際の Play ボタンの起動と季節に入る要求の区間に Error・Exception の log は無かった。
    実測の事実「SampleGame を単位に分けて出し、Play ボタンで遊ぶ（Editor、6000.6.9f1）」）。開いた Scene の複製でも、`Season_Spring` の単位の `Spring_Event_MultiCellProof` だけを開いた Play で、
    起動が複製の単位を揃えた後に、その Scene が付随 asset（VFX の `Burst`）を読む区間に読みの失敗の log は無かった（失敗の log が無いことによる間接の観測で、VFX の描画は見ていない。実測の事実「SampleGame の単位の base に重ねる Play（Editor、6000.6.9f1）」）。
- **寿命。** 供給元は session と同じ寿命で、session の token を取らず native の load もしない。供給元が生きていても close は完了する。close と Play 停止の後は `Unavailable` を返す。
- **置き場。** `Directory/` は BuildContent の session・索引・定数と、`AssetManagement` への internal の問い合わせ 1 つ（`IsInstalledContentDirectory`。session で尋ねる `AssetBuildIntegration/` の拡張メソッド）を使う連携部分である。参照の向きは `Directory/` → BuildContent・AssetBuildIntegration・AssetManagement・`Core/` の一方向で、AssetManagement と BuildSystem 本体は `ContentResolution` を参照しない。`Core/` は Unity と BuildContent を参照せず、loader は BuildContent を知らない。`EditorSnapshot/` も連携部分で、`Core/` と、`AssetManagement` の internal の預かる口・預け元を据える口・預け元の port を使い、Bootstrap と BuildContent を参照しない（宣言は配線が値に写して渡す）。

#### record と実ロード元の一致

loader が成功として返す record の候補の identity は、その handle の中身を読んだ directory の identity と 4 欄とも一致する。一致を確かめられない時は native の load を始めない。

- **照合は供給元が答える。** `AssetManagement` は登録中の directory の identity を公開しないので、loader は採用した候補を返した供給元に internal の `IContentSourceBinding.IsLoadedBy(candidate, assetManagement)` を尋ねる。`RegisteredDirectoryProvider` は、渡された `IAssetManagement` が実物の `AssetManagement` で、今登録している directory が自分の session で、session が受付中で、候補の provider id・由来・受け入れ根拠・経路・identity の 4 欄が自分の層の値と一致する時だけ真を返す（base の候補を上書きの照合に、上書きの候補を base の照合に渡すと偽）。上書きを重ねた登録では、record は読んだ entry の root の層（上書きか base か）を由来・provider の id・identity で言う。wrapper・fake・別実装の `IAssetManagement` は今読む directory を確かめられないので偽になる。照合は session ごとに答えるので、directory の数を公開面に固定しない。
- **確かめずに読む道は無い。** 照合を答えない供給元の候補は `ContentLoadRejection.SourceBindingUnavailable`、偽なら `SourceBindingMismatch` で、どちらも content 入口を呼ばずに `ContentResolutionException` で拒む。`IContentSourceBinding` は internal なので、host が自作した供給元の候補は loader では読めない。成功した record の `SourceBindingVerified` は常に true で、欄は後続の経路が確かめられない record を作りうるために残している。
- **照合と content 入口の呼び出しの間に `await` を置かない。** 照合は各 load method の中で、解決の `await`（と単位の供給元の準備の `await`）の後に同期で行い、その直後に content 入口を呼ぶ。content 入口は最初の `await` より前にその時点の directory を掴み、load gate の後に登録中の directory を読み直さない。このため、解決の後の directory の入れ替えは照合で落ちるか、掴んだ directory の受付停止で失敗する。この掴む位置を動かさない。
- **record は新しく読んだか再利用かを言わない。** 言うのは「その handle の中身はこの directory の物」である。`LoadContentSceneAsync` は、台帳の同じ identity の Scene が directory の token の Scene で、今の登録が同じ表現で読んだ物の時だけ再利用する。読んだ登録と表現は Scene の行が持つ。Addressables で載った同じ identity の Scene は、前に同じ identity を directory から読んでいても `EntryAmbiguous` で拒む。close は token の Scene を全て unload する。unload 済みの行が台帳に残っていても再利用の対象にせず、次の要求では新しく読む。

#### 表現の fallback

- **要求した表現を黙って変えない。** loader に渡した要求が表現を指定した時、別の表現の中身を返すのは、要求が `ContentRequest` の `fallbackRepresentation`（constructor の末尾の任意引数）で fallback を明示した時だけである。表現を指定しない要求の fallback、要求の表現と同じ値、空・空白だけの値は constructor が拒む。
- **採否の判定は resolver だけにある。** 供給元は directory の索引が返した entry の実効の表現をそのまま申告する（索引は要求の表現の entry が無ければ `Full` の entry を返し、空の表現の entry は `Full` と読む）。resolver は、候補の表現が要求の表現か明示した fallback と一致する時だけ採り、それ以外は `RepresentationMismatch` にする。directory が代わりに返すのは `Full` だけなので、`Full` 以外を fallback に書いても候補は出ない。
- **record の表現は実際に読んだ表現である。** loader は候補の表現（実効の値）で content 入口を呼ぶ。resolver を使わずに content 入口を直接呼ぶ利用は、今も索引で黙って `Full` に読み替わる。直接の経路と loader の経路が同じ Scene を別の表現の名前で要求すると、Scene の台帳が `EntryAmbiguous` で拒む。

#### SceneDirector の経路

- loader を渡した `SceneDirector`（internal の constructor。public の constructor は変えない）は、content directory の分岐で Scene を loader で読み、record をその Scene の組に持たせる。`GetContentLoadRecord(sceneIdentity)` が今持つ Scene の record を返す。loader を通らずに用意した Scene（Addressables、既に `SceneManager` にあって再利用した Scene、payload の無い論理 node）、持っていない id、unload の後は null で、例外にしない。失敗・取消の後始末で組が外れると record も消える。
- 起動時の表現は全 Scene に同じ値なので、それが空でも `Full` でもない時だけ fallback に `Full` を明示して要求する。表現を持たない Scene は `Full` で載り、record の表現は `Full` になる。
- loader が拒んだ時は既存の load の失敗と同じ後始末をし、content 入口を直接呼んで読み直さない。取消は今までどおり Unity の Scene の load に渡さない。
- loader が「既ロードの口を持つ供給元がこの identity を宣言している」と答えた identity に限り、`SceneDirector` は payload の無い論理 node の判定の後、`SceneManager` にある同名の Scene の再利用より前に loader に尋ねる（下の「Editor snapshot の供給元」）。宣言に無い identity と snapshot の無い Play の順は変わらず、Unity が既に載せた同名の Scene を再利用する（その Scene に record は無い）。
- 起動での配線の条件は [04 章 §4.6](04-app-startup.md#46-play-from-any-sceneeditor-対応)。

#### Editor snapshot の供給元（`EditorSnapshot/`。Editor の build だけ）

経路 Built + open scenes の Play（[35 章](35-declared-play-path.md)「宣言からの Play 経路」）では、入口が Play の前に作った複製を要求時解決の供給元の 1 つにする。
開いて編集した Scene はその Play の間ずっと複製で動き、開いていない Scene は directory の版で動き、途中で黙って入れ替わらない。
新しい型と分岐は全て `#if UNITY_EDITOR` の中にあり、Player の compile の結果は変わらない。配線は [04 章 §4.6](04-app-startup.md#46-play-from-any-sceneeditor-対応)。

- **宣言にある identity には複製だけが答える（fail-closed）。** `EditorSnapshotProvider`（id `editor-play-snapshot`）は policy の先頭に置かれ、宣言にある identity の Scene の要求には常に `Available`（由来 `EditorSnapshot`、根拠 `OpenSceneSnapshot`、経路 `AlreadyLoadedScene`、identity は空）を返し、`NotFound` と `Unavailable` を返さない。このため resolver は directory の供給元へ進まない。宣言に無い identity と Object の要求には `NotFound` を返す。expected identity を載せた要求は、identity の無い `Rejected` で探索を止める（理由は「この Play はこの Scene を snapshot から読む」）。これは `Rejected` の元の意味（供給元が申告と bytes の食い違いを検出した）より広い使い方である。
- **候補の表現は要求の写しである。** 候補は要求の表現をそのまま申告し、表現の指定が無い要求には `Full` を申告する。複製を採る理由は利用者が開いている Scene であることで、表現も digest も検証しない。snapshot の record の表現は、中身の表現の保証ではない。
- **既ロードの経路。** loader は経路 `AlreadyLoadedScene` の候補を、供給元の internal の口（`IContentSceneLoadBinding`）に任せる。供給元は台帳の預かる口を呼び、台帳は directory の load と同じ gate の中で、load 済みの複製を読み直さずに採るか、無ければ複製の path を読み直す。load を終えた時点の Scene を照合し（名前が identity と等しい、path が宣言の複製、同名の load 済みの Scene が他に無い。照合は 1 つの純粋な関数で、起動の取り込みも同じ関数を使う）、合った時だけ台帳に入れて `SourceBindingVerified` を true にする。record の事実は `osm.editorSnapshot.sourcePath` / `copyPath` / `wasDirty` / `sha256`。
- **採れない時は directory へ進まない。** file が無い、load が失敗した、同名が別の path で load 済み、のどれでも、預け元は identity と理由を文に持つ `InvalidOperationException` を投げ、loader は包まずに通す（content 入口の load の失敗と同じ扱い）。読んだ Scene は unload され、loader も `SceneDirector` も directory から読み直さない。既ロードの口を持たない供給元の `AlreadyLoadedScene` の候補は `LoadPathUnsupported`、預け元を据えていない `AssetManagement` と組んだ候補は `SourceBindingMismatch` で、どちらも load の前に `ContentResolutionException` で拒む。
- **台帳が預かる。** 配線は Play の初めに預け元（`IAdoptedSceneSource`）を `AssetManagement` に 1 つ据え、宣言の identity を予約する（その時点で台帳に同じ identity があれば起動の失敗）。予約した identity の `LoadContentSceneAsync` は、複製が台帳にあるかどうかに関係なく `EntryAmbiguous` で拒む。resolver を通さない直接の呼び手も、snapshot の Play の間は宣言にある identity を directory から読めない。預かるのは directory が受付中の時だけで、同じ identity の並行の預かりは 1 回の取得で同じ Scene を返す。取得の途中の取消は、Unity の load が止まらないので完了を待って unload してから取消を返す。預け元の unload は、既に無効な Scene を unload 済みと扱い、load 済みの Scene の unload の失敗は例外にして台帳を未 unload のまま残す（もう一度呼べる）。台帳は snapshot を知らず、外で読んだ Scene、その unload の手段、予約する identity だけを知る。
- **物理的な load と lifecycle を分ける。** 取り込みは宣言の全ての複製を起動時に物理的に load するが、lifecycle に入るのは明示的に要求された Scene だけである。起動時の要求は Play の入口が複製ごとの印で宣言し（`PlaySnapshotSession.Prepare` の必須の引数。Framework は「開いていれば要求する」という既定を持たない。SampleGame の入口は「SceneResourceMap にある Scene は全て要求する」）、その後の要求は Runtime の code が出す。未要求の複製は load 済みのまま `SceneDirector` の組を持たず、台帳に現れず、Framework はその Scene の `AssetOwner.Scene` の所有を作らない。Unity の `Awake` / `Start` は止めない。要求した Scene の親や子として SceneResourceMap が指す Scene は、明示の要求の帰結であって未要求ではない。
- **host の規約（Framework は強制しない）。** Scene が要求されて lifecycle に入る前に、その Scene の `AssetOwner.Scene` で asset を取らない。`AssetRegistry` は owner の Scene に組や台帳の entry があるかを検査しないので、規約に反して取った asset は、後のその Scene の要求の失敗の後始末で、Scene が load 済みのまま解放されうる。
- **後始末が他の Scene を名前で unload しない。** `SceneDirector` は宣言にある identity の組を、作る時点で「台帳経由で unload する」と印す。PreLoad の取消・失敗などの後始末は `UnloadSceneAsync(identity)` だけを呼び、台帳に無ければ何もしないので、未要求の複製は load 済みのまま残る。宣言にある identity で SceneResource の payload が空の論理 node でも、印は台帳経由のままにする（名前の unload に戻すと未要求の複製を離しうる）。
- **起動時の要求の失敗。** stage `request-snapshot-scenes` の `Add` が失敗すると、load 済みの複製を取り込みの失敗と同じ規則で全て unload してから起動の失敗にする。要求済みの Scene の台帳の entry と `SceneDirector` の組は、起動の失敗の後始末（`ReleaseAll`）まで残る。
- **由来の表示。** Editor の `PlaySnapshotSession.SourceChanged` は「宣言の identity と同名の Scene が複製以外の path で load された」とだけ言う。どの供給元から来たかの正本は Runtime の record である（SampleGame の入口の record は由来を `snapshot->other` と書く）。複製の file の中身は Play の間に再検証しない。record は複製の path と、Play の前の SHA-256・Dirty を事実として持つ。

#### まだ保証しないこと

- 供給元は登録した session の層（base と任意の上書き 1 つ、または単位の組と任意の上書き 1 つ）と、Editor の snapshot の Play の複製だけである。上書きを Play に載せる入口、Local / LAN の供給元は無い。要求の時点の install は、単位に分けた revision の session に単位の供給を付けた時だけで（上の「単位の追加」）、供給を作って付けるのは起動（単位の起動の key がある Editor の Play）と Play の検証の driver である。起動は初回 Scene の後に先読みを始める（上の「単位の追加」の「先読み」。登録はしない）。
- 要求の時点の追加の待ちには、取得と、発行中の native の load の終わり（追加の待ち）が入る。別の単位の並列の取得と、待ちを短くする最適化は無い。load の途中の登録は測っておらず、重ねない形で閉じているだけである。走っている組に後から合流した要求は、関係の無い単位の失敗を共有しうる。
- 取得元（上の「取得元と取得」）の実装は手元の directory と HTTP（LAN）だけで、cloud の取得元、認証、取得の自動の再試行と途中からの再開は無い。Framework の調停は同時の取得を 1 つの呼び出しにまとめない（同じ identity・digest の install は installer の受け入れで先の予約に合流し、取得元の content を読むのは 1 回だが、照会と `transport.json` の読みはそれぞれの取得が行う。呼び出しごとの合流は SampleGame の host の取得の操作と、要求の時点の追加の単位の供給の中にある）。取得元が持つ revision の一覧（head より多い物）と、互換でない head の下の古い互換な revision へ進むことも無い。
- 契約に反して thread を塞ぐ取得元の呼び出しは、取得を止めないが、塞がれた thread はその呼び出しが戻るまで戻らない。永久に戻らない取得元を繰り返し呼んだ時の thread と資源の蓄積は保証せず、隔離や回収の仕組みは無い。`ContentOrigins.Directory` は UNC の path も拒まないが、file の操作が同期なので、SMB の失敗で thread pool の thread を長く塞ぎうる（速やかに Task を返す契約の外）。
- 破棄の待ちは呼んだ thread の同期の待ちで、呼び手の取消でだけ打ち切る。`AcquireAsync` を Unity の main thread から呼び、取得元の `Dispose` が契約に反して塞ぐと、main thread は別の thread から呼び手の token が取り消されるまで止まる（SampleGame の取得の操作は thread pool から呼ぶので当たらない）。
- `HttpContentArtifactSource` が期限か取消で捨てた send・read の linked の `CancellationTokenSource` は、捨てた task が終わるまで残る（上の「HTTP の取得口」）。捨てた task が終わることは、取得口の `Dispose`（`HttpClient.Dispose`）が下の要求を中断することに頼る。実の 2 台の LAN（上の「実の 2 台の LAN での確認」）では期限・取消の結果の時点で接続が閉じ、捨てた操作は全て終わっていたが、確かめたのは 1 組の機械の 1 経路（有線の配る側と Wifi の取得する側）で、Unity の Mono の HTTP の handler の中断を一般には保証しない。止まる server に 10 回続けて当てた間に取得する側の Unity の process の handle の数は 1763 から 1780 になり、もっと多い回数で増え続けるかは分からない。
- 取得の外で検証した revision を登録の前に取得が消さないことは、同じ Editor の中で SampleGame の host の Play の入口の拒否が塞ぐだけである。同じ cache root を使う別の process（別の Editor）との競りは保証しない。要求の時点の追加は、登録済みの単位を gate の lease で、取得中の組を取得の保護と取得の lease で守り、それ以外（別の revision、選んでいない単位）は今の追い出しの規則のままである。
- LAN の取得元の実機の確認は、同じ PC の loopback の模擬の HTTP server（遅延・切断・状態 code を注入する test の道具）と、実の 2 台の LAN（1 組の機械、取得する側は Wifi。上の「実の 2 台の LAN での確認」）だけである。2 台を超える構成（複数の配る PC、複数の取得する PC の同時の取得）は確かめていない。
- network の切断で失敗した取得は取り直さない（取得の自動の再試行は無い。上の取得元の実装の項）。観測: 取得する側の Wifi が約 7 秒切れた間に始まった単位の要求の組は、配る側へ GET を出さずに約 1.7 秒で `NotFound` で終わり、その組は取り直されず、Title から先への遷移も取り直されなかった（その後 60 分のあいだ取得も遷移も起きなかった）。開発者が次の操作を決める材料は Console の供給の行（上の「単位の追加」の「待ちと失敗の Console の行」）で、進みの行が続いていれば待ち、失敗の行が出たら分類と次の操作に従って Play を止めてやり直す。やり直しは、cache が保たれていれば前の Play で入った単位を `AlreadyInstalled` で取り直さない。
  - 取得全体の締め切りは無い。1 単位の取得は取得元ごとに複数の要求（照会の 2 本（head と `transport.json`）、pre-read、install の file）を順に出し、それぞれが取得口の期限を持つので、失敗の行が出るまでに 60 秒を超えうる（期限の合計の上限は保証しない）。少しずつ bytes を送り続ける server の下では失敗しない（進みの行は出続ける）。
  - 遷移の巻き戻し、PoNR の後に取り直す口、Game view の待ちの表示、全ての単位を Play の前に取る操作は無い。先読みが失敗した後の復旧は次の Play に任せる。
  - 分類と行は、1 台の loopback の模擬の server（要求を読んだ後に応答せずに切る、遅く送る、止まる）で確かめた。実の Wifi の切断と、そこから戻る時の client の側の socket の振る舞い（half-open など）は確かめていない。どちらも取得口の `TransportFailure` になれば分類の後の code は同じだが、塞がる時間は取得口の期限と停止で決まる。
  - Runtime の単位の供給が止まる server（応答の head の前・body の途中）に当たっている間（先読みと要求の組）と、失敗の後に Play を止めた時の後片付けは、1 台の loopback で各 1 回確かめた: 停止から数秒で Unity の process の取得元への接続は 0 になり、`staging/` は空で、停止の後に供給の行は出ず、次の Play は同じ単位を取得して登録した（[実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「別の PC から LAN で取る（Editor、6000.6.9f1）」）。同期に保証するのは今の停止の経路のまま（待ち手を返す、main thread へ渡した組の lease の放棄、以後の組を始めない）で、worker が持つ取得の lease の返却と接続の終わりは有限の時間での収束である。
- head の書き手は 1 つの取得元の root に同時に 1 つを前提にし、直列化しない。前提が破れても他の書き手の head は壊さない（後から書いた方が勝つ）が、置き換えの部分失敗の後に別の書き手が head を置いていた時は、前の head が backup の名前のまま残る（診断に path が出る）。
- 取得の途中の script の compile（domain reload）: Framework の取得は reload を知らず、止めるのは呼び手の取消だけである。SampleGame の host の取得の操作は reload の直前に取り消し、worker の終わりを上限 5 秒まで待つ（[35 章](35-declared-play-path.md)「宣言からの Play 経路」の「script の reload の直前の取消」）。この上限は callback が main thread を返すまでの物で、**reload が始まるまでの上限（SLA）ではない**。取得の中には取消の token を見ない区間がある: 内容の検証（`ContentDeliveryFiles.VerifyTree` の hash）、容量の確保の追い出し（`EnsureCapacityUnsafe`）、最後の `MoveDirectory`、取得元の呼び出しを打ち切った後も続く thread（`ContentOriginCallScope`）。検証の hash と容量の確保の木の走査は、
保証を変えずに実装の定数を下げた（Windows の Editor の native の SHA-256 と、列挙の値の走査。S4-3c-4）ので、同じ cache ではこれらの区間は前より短い。
それでも区間の長さは cache と content の大きさに比例し、上限は無い。上限として測ってはおらず、5 秒を超えれば reload は worker が止まるまで待つ（利用者に見える freeze）。実機で見た切り所は content の 1 つ目の file の EOF の前（staging の書き込みの途中）と LAN の送信の途中の 2 種類だけで、各 1 回、worker は 12〜16 ms で止まり、lock は開け、`installed/` と `staging/` は空で、次の取得は `Acquired` だった。他の区間で reload に切られた時の cache の状態は測っていない。止めた後の取得は自動で再開しない。
- Play に入った直後（初回 Scene の統合の間）の domain reload で、Content Directory の登録の解除が Unity の native で crash する（[実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「製品の Play の入口を通した Play の中の reload（Editor、6000.6.9f1）」）。Framework の登録の解除の順は直しておらず、この窓に reload が来ない保証は無い。Play の停止でも、同じ native の所の crash を 1 回観測した（同じ文書の「Play の停止で同じ所が crash した 1 回」。原因は調べていない）。
- cache の明示操作と使用状態の表示は SampleGame の Editor 配信窓にある（35 章）。根の宣言は SampleGame の Editor host が所有する。
- cache の lock（S4-3c-5）で保証しないこと: 区間の長さは片付けと追い出し・1 つの entry の隔離の削除の長さで、上限は無い（待つ側は上限の
  既定 10 秒の後に `Busy`）。同じ identity の合流の待ちは上限を置かず、先の取得の取得元が遅ければ呼び手の取消まで待つ。別の process の
  強制終了で残った予約は、生存の file を OS が外した後の片付けが消すまで staging に残る。生存の file の読みが拒まれる（access denied）間は
  その予約を消さず使用量を不明とする（新しい bytes の確保は `UsageUnknown`）。失敗した install の後片付けは記録を消してから生存の file を閉じるので、
  その間に別の store が読むと「生きていて記録が欠落」と読み、新しい bytes の確保が一時的に `UsageUnknown` になりうる。再利用・到着点の判定は在否を
  見てから読みの lease を取るので、その間に別の process が entry を消すと判定できないになり、再利用は `InstallConflict`、到着点は読めない cache の
  失敗で終わりうる（受け入れからやり直さない）。受け入れの後に final が現れた時の取消の例外は上の「同じ identity の合流」。古い版の OSM の process
  （片付けが staging を全て消し、予約と生存の file を知らない）と同じ cache root を分け合う時は、生きている install の staging を消しうる（検証して
  いない bytes は公開されず、その install が失敗する）。実の process の間は 2 つの Unity の batch の process（上の「測った設定」）だけで、窓のある
  Editor・Player との競りと、別名で開いた別の process の間は確かめていない。
- 保持（S4-3c-3）で保証しないこと: 古い版の OSM の checkout が同じ cache root を使う時、その process は根を読まずに `installedUtc` の順で消す（読みの lease・予約も知らない）。SampleGame の host は取得した entry の読みの lease を
  選択の根の宣言が返るまで持つが、宣言が書けなかった時（`RecordUnreadable`・例外）は lease を返した後の entry を根で守らない。取得も起動の成功も経ない利用（失敗で終わった Play、Play の外の登録）は利用の順を進めない。単位の根は revision の全ての単位を守る（使っていない単位も守りすぎる）。保持の記録を失った間・読めない間は、根と分類の無い答え（全てを保護、または候補なし）になる。利用の記録の書き込みに失敗した単位の昇格は次の到着まで遅れる（上の「先読み」）。同じ時刻の印での取り直しは別の個体と見分けられない（行を消す書き込みと公開の書き込みが続けて失敗し、時計の逆行で同じ印が出た時だけ）。
- 大小文字を区別する directory（NTFS の directory ごとの属性。WSL が作る directory など）の上の cache は扱いを決めていない。manifest の file の隣に大小文字だけ違う file が在る entry は検証を通らない（`IntegrityMismatch`）が、manifest の `a.bin` に対して disk の名前が `A.bin` だけの entry は、path の引き当て（大小文字を区別しない）を通った後の hash の open が不在で失敗し、「判定できない」になる。確定した破損ではないので隔離されず、自動では直らない（S4-3c-4 の発見 C）。
- pin の出所は SampleGame の Editor の checkout ごとの pin の file だけで、pin を書く製品の口（VCS の adapter・CI）は無く、pin と checkout の対応の正しさは判定しない。遊べる Player の入口は pin を読まない。通常の起動と既存の上書き起動の base は Player の build に固定される。単位起動は明示された索引を使う。
- Editor snapshot は Scene の要求にだけ答え、開いている Scene が参照する asset・prefab の手元の版を届けない。未要求の複製を要求まで load しないこと、snapshot の無い配線済みの Play で Unity が載せた同名の Scene を拒むことも無い。
- game の code が `SceneManager` を直接呼んで載せた同名の Scene は扱わない。同じ identity を `SceneDirector` と loader の直接の呼び手が同時に持つ使い方は保証しない（台帳は identity ごとに 1 件で参照を数えないので、片方の unload がもう片方の Scene を離す）。`SceneDirector` の unload の Phase 2 と Phase 3 の間（`ExecuteAfterUnLoad` の `await`）に同じ identity を再び要求すると、Phase 3 の `ReleaseScene` が新しい entry を消しうる。directory の Scene も snapshot の Scene も同じである。
- record が言うのは採用した **root の entry** の層までで、その Scene から見える依存の asset の版が同じ層に揃うことは言わない（上の「id による影」の限界）。
- 起動時の読み込み（UICommon の Scene、SceneResourceMap）と、`SceneBase` が読む付属 asset は resolver を通らず、record は無い。単位の session でも取得しないので、読む時点で登録済みの単位に在る必要がある（上の「単位に分けた revision の供給元」の host の規約。単位キーで起動する Editor の Play と遊べる Windows Player では、UICommon の Scene と SceneResourceMap は bootstrap の組に在る必要があり、無ければ `EntryMissing`（理由に単位の名前）で起動の失敗になる。起動はこの配置を前もって検査しない）。
- 採用の後に content 入口が失敗した時、probe と候補は呼び手に残らない。`Rejected` の expected identity は record に残らない。要求をまたぐ pin と revision の固定は無い。
- `SceneDirector` の取消は Unity の Scene の load に届かない。
- resident cache から取り出す asset が別の directory・別の層の物にならないことは cache の key に依る。key は session に共通の前置き（base の path・identity・target）の後に、上書きの層なら `~overlay:` と上書きの path・identity を続け、close と Play 停止の退避は共通の前置き 1 回で両方の層に届く。key を作るのは session（`GetObjectKey`・`CachePrefix`）と `AssetManagement.EvictContentDirectoryCache` だけである。
- directory の層の経路の実 Editor での確認は Reload Domain 無効の Play だけである。snapshot の Play は Reload Domain の無効と有効の両方で確かめた。Player の実機は確かめていない。session と gate の層の化を通る 1 層の経路の Player の実機の非退行は S4-1 が確かめる。
- 単位の追加（要求の時点の取得と追加）は Domain Reload 無効の Editor Play と、遊べる Windows Player の同一 PC の loopback HTTP で観測した。Windows Player の測定条件は [実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md) を参照。thread pool で走る取得の途中の domain reload（Domain Reload 有効の Play、Play の中の script の compile）と、足した層を含む解除が reload の窓で crash するかは確かめていない（Play に入った直後の reload の crash は上の項）。

#### Unity の版の違い（S4-3b-3）

OSM は Unity の版の違いで content を拒まない。manifest・索引・上書きの root が書く build した Unity の版（`unityVersion`）は記録で、取得・install・検証・登録・候補の判定のどれにも「この Unity だけ」という照合は無い（`SupportedUnityVersion` と `EngineVersionMismatch` を返す経路は無い。`EngineVersionMismatch = 9` は値を残すだけである）。残る照合は形式と root schema の版である。

- **形式:** manifest と索引の `unityVersion` が空・空白だけなら不正（manifest は `InvalidManifest`、索引は `InvalidIndex`）。版の文字列の中身（`6000.6.9f1` の形か）は見ない。
- **登録の時の Warning:** build した Unity の版が実行中の `Application.unityVersion` と ordinal で違う時、登録の口が `[ContentCompat] Unity version differs: <what> was built with <build>, running <runtime>. OSM does not restrict Unity versions; if loading fails, rebuild the content with this Unity.` を `Debug.LogWarning` で 1 行出す。出す時点は native の登録の前で、登録が native で失敗する場合も Warning が先に残る。base は検証し直した値、単位の組は索引の版、上書きは root の版を使う。単位を後から足す（`AppendUnits`）時は出さない。Warning の処理は例外を投げず、登録の結果を変えない。
- **保証しないこと:** 版が違う content が Unity で読めるかは Unity に委ねる。Warning は、読めない・黙って違って読まれる可能性を人に知らせるだけで、読めることの保証でも、拒む判定でもない。上書きの root の Warning を確かめる test は無い。
- **別の版で build した content の cache:** cache の検証は版の違いを理由に壊れと見ない。別の Unity の版の manifest の entry も、他の entry と同じ検証を通って `Valid` になる（`ContentCacheSweepTests.ForeignReceipt_KeepsTheEntryUntilClear`）。
- **記録の版の意味:** 単位の上書きの base の記録（`ContentUnitBaseRecord`）は最初の単位の manifest の Unity の版を書くが、単位ごとに版が違いうるので、この記録の版の意味は定まっていない（照合には使わない。後続）。

#### 候補の互換判定（`ContentCompatibilityRule`）

`IContentCompatibilityRule` の製品実装である。host の宣言（宣言名・Scene 名等）を知らず、Play 前に固定した互換の基準 `ContentCompatibilityEnvelope` と、要求の expected identity だけで判定する。汎用の既定値は持たず、基準の値の出所は policy を組む側が決める（登録した directory の基準は上の「登録した directory の供給元」）。

| 基準の欄 | 扱い |
|---|---|
| content set、target | 必須。候補と ordinal で完全一致させる。正規化も大文字小文字の同一視もしない |
| root schema の version | 必須（1〜999,999,999）。候補の事実は ASCII の `1`〜`9` で始まる 9 桁以内の 10 進表記だけを受け付ける |
| revision | 任意。null は「固定しない」で、互換な候補ならどの revision でも採る |

基準に Unity（engine）の版は無い。OSM は Unity の版の違いで候補を拒まない（S4-3b-3。版の違いは登録の時の Warning で知らせる。下の「Unity の版の違い」）。候補は engine と root schema の version を、`ContentCandidate.Facts` の予約 key `osm.compat.engineVersion` / `osm.compat.rootSchemaVersion`（`ContentCompatibilityFactKeys`）で申告する。`osm.compat.` の下の未知の key は判定に使わない。host 固有の事実は別の key に書く。

判定は次の順で、最初に当たった 1 つを `ContentCompatibilityMismatch` の値として返す（`Unset = 0` は「判定していない」で、`default` が互換と読めないようにしている）。

1. 由来と受け入れ根拠の組が `ContentDirectory` + `VerifiedDigest`、`EditorSnapshot` + `OpenSceneSnapshot`、`ContentOverlay` + `RecordedBaseMatch` のどれでもなければ `UnsupportedSource`。この表は `ContentResolver` の private な固定表の複製なので、由来を足すときは両方を直す（offline テストが一致を確かめる）。
2. 要求に expected identity があれば、由来に関係なく 4 欄すべてを比べる（`ExpectedIdentityMismatch`）。
3. `EditorSnapshot` はここで採る。受け入れ理由が digest ではないので、identity・engine・schema を要求せず、利用者が開いている Scene を host の述語で崩さないよう述語も当てない。
4. `ContentDirectory` は identity の完全さ、content set、revision（固定した時だけ）、target、engine の事実の有無、schema を比べる。engine の版の値は比べない（記録するだけ）。事実が欠けた・空白だけの候補は `…Missing`、schema の表記が壊れた候補は `SchemaVersionMalformed` で採らない。比べられない事実を一致として扱わない。
   `ContentOverlay` は identity の完全さを要求せず（digest が空なのが正常）、重なる base の記録の事実 4 つ（`osm.compat.overlayBaseContentSet` / `…Revision` / `…Target` / `…ManifestSha256`）の有無（`OverlayBaseFactMissing`。欠けた key を理由に書く）、
   記録の base の content set（`ContentSetMismatch`）、revision（固定した時だけ。`RevisionMismatch`）、記録の base の target と候補の target（`TargetMismatch`）、engine の事実の有無、schema の順に比べる。
5. host が登録した述語（directory と上書きの候補に当てる）（`IContentCompatibilityRule` の実装）を登録順に評価し、全てが採ると答えた時だけ採る（AND）。最初に false を返した述語で止め（`HostPredicateRejected`）、述語が true を返しても汎用の不採用は覆らない。述語の例外は捕まえず包み直さない。resolver が、取消済みの token の `OperationCanceledException` は取消として投げ直し、それ以外は `Fault` を記録して探索を止める。

- **不採用の残り方:** 規則の不採用は例外にせず、probe に `RuleRejected` と理由 `compat:<種別>:` を残して次の供給元へ進む。採用時の理由は `compat:Compatible:<由来>` の固定文字列で、述語の理由を連結しない。
- **要求の終わり方は既存の `DecideFailureCode` の優先順に従う。** 「規則で落ちたら必ず `NoCompatibleCandidate`」ではない。pin が未充足なら `IntegrityRejected`、`Fault` があれば `ProviderFault` になりうる。
- **`Evaluate` は互換性だけの部分判定である。** 要求の logical key・kind・表現と候補の一致、probe した供給元と候補の一致は resolver が規則の前に見る。resolver を通さずに結果だけで候補を確定する呼び手は、それらの一致を別に保証する。
- **基準を固定しない要求の読み方:** expected identity も基準の revision も無ければ、互換な候補はどの revision・digest でも採る。上位の供給元が不採用で、下位の別 revision が採られることは整合性の失敗ではない（別 revision を避けたい host は基準の revision か expected identity で固定する）。同名で digest が違う候補を見分けるのは expected identity がある時だけである。要求が表現を指定しない時は、別表現の候補も採りうる。
- **snapshot を優先する policy は、要求に directory の expected identity を載せない。** 載せると identity の空な snapshot は pin と一致せず、pin に合う directory が成功する。
- **`RecordedBaseMatch` の保証の境界:** 規則は上書きの候補の記録の事実があることと基準との整合だけを見て、記録した base と実際に登録した base の一致そのものは確かめない（基準に base の digest は無く、事実は供給元の申告である。`VerifiedDigest` でも core が digest を検証しないのと同じ契約）。一致を保証するのは 3 つの輪である。(1) 登録の口が、上書きの root の記録と base の検証済みの値を照合する。(2) 上書きの供給元は、照合を通った session からしか作られない（供給元も route も internal）。(3) loader は internal の照合（`IContentSourceBinding`）を答える供給元の候補だけを読み、host が自作した供給元が同じ由来と根拠を申告しても `SourceBindingUnavailable` で読まない。
- **まだ保証しないこと:** 規則は供給元の申告を照合するだけで、申告が bytes と一致することは証明しない。host の述語を登録しない policy は、宣言だけが違う候補を採る。実在の manifest・root から事実を作る供給元は、登録した session の層の供給元だけである。複数 package の合成の可否、要求をまたぐ revision の一貫も判定しない。

### IResourceHandle / IResourceCache（不採用: 独立レイヤー案）

`LoadAsync` / `IResourceHandle` / `Observable<CacheEvent>` を持つ独立 `IResourceCache` レイヤー案は不採用。`AssetRegistry` と台帳が二重化するため、`AssetManagement` 内の `AssetResidentCache` に統合した。

### IAssetResidentCache（実装済み）

```csharp
/// <summary>refcount 0 のアセットを退避し、同一 key の再ロードで再利用する常駐キャッシュ。</summary>
internal interface IAssetResidentCache
{
    /// <summary>key がキャッシュにあれば取り出して返す（エントリはキャッシュから除去され、統計は復帰用に保持される）。</summary>
    bool TryTake(string key, out IBackendAsset asset);
    /// <summary>refcount 0 のアセットを退避する。バジェット超過分は effectiveFrequency 最小からエビクトされる。</summary>
    void Store(string key, AssetType type, IBackendAsset asset);
    /// <summary>全エントリをエビクトする（ReleaseAll 用）。</summary>
    void Clear();
    /// <summary>ヒット/ミス/エビクション数と type 別使用バイトのスナップショット。</summary>
    CacheStatsSnapshot GetSnapshot();
}
```

### CacheStatsSnapshot（実装済み）

```csharp
/// <summary>常駐キャッシュの統計スナップショット。</summary>
public readonly struct CacheStatsSnapshot
{
    public int HitCount { get; }
    public int MissCount { get; }
    public int EvictionCount { get; }
    public IReadOnlyDictionary<AssetType, long> ResidentBytes { get; }
}
```

### IQualityPolicy

```csharp
/// <summary>バジェット超過時の品質戦略を決定する。</summary>
public interface IQualityPolicy
{
    QualityLevel RecommendQuality(IResourceHandle handle, MemoryBudgetSnapshot budget);
}
```

### ILodProvider

```csharp
/// <summary>Mesh LOD 制御の抽象化。</summary>
public interface ILodProvider
{
    void SetLodBias(float bias);
    void ForceLodLevel(GameObject target, int level);
}
```

### IMipStreamingProvider

```csharp
/// <summary>Texture Mip ストリーミング制御の抽象化。</summary>
public interface IMipStreamingProvider
{
    void SetMipBias(float bias);
    void SetMemoryBudget(long bytes);
    long CurrentMipMemoryUsage { get; }
}
```

### IBudgetProvider（実装済み）

```csharp
/// <summary>AssetType 別のキャッシュバジェットを提供する。</summary>
public interface IBudgetProvider
{
    /// <summary>type のキャッシュバジェット（バイト）。未定義の type は 0 を返し、その type はキャッシュされない。</summary>
    long GetBudgetBytes(AssetType type);
}
```

---

## 6. AssetType / QualityLevel

```csharp
public enum AssetType
{
    Scene,
    Prefab,
    Texture,
    Audio,
    Other,
}

public enum QualityLevel
{
    /// <summary>最高品質（LOD0, Mip0）。</summary>
    Full = 0,
    /// <summary>品質低下（LOD1, Mip 制限）。</summary>
    Reduced = 1,
    /// <summary>最低品質（LOD2, 最低 Mip）。</summary>
    Minimum = 2,
    /// <summary>アンロード済み。</summary>
    Unloaded = 3,
}

public enum ResourceState
{
    Unloaded,
    Loading,
    Resident,
    Streaming,
}
```

---

## 7. AssetDescription 汎用化

```
IAssetPayloadProvider
└── AssetDescription (abstract, Serializable、埋め込み用)
    └── SceneAssetDescription
        ├── LoadType
        └── AssetPayload の一覧
```

現行の基底はScriptableObjectではない。SceneResourceの埋め込み構造を維持する。
AssetTypeはAssetKeyのカテゴリmetadataであり、上図の基底フィールドではない。
Prefab / Audio / Texture / Mesh等の個別Descriptionは未実装で、実需要時に追加する。
Payload列挙と拡張の現況は[18. AssetDescription](18-asset-description.md)を参照。

---

## 8. メモリバジェット

### MemoryBudgetConfig (ScriptableObject)

```csharp
[CreateAssetMenu(menuName = "OneStarMaker/MemoryBudgetConfig")]
public class MemoryBudgetConfig : ScriptableObject, IBudgetProvider
{
    [SerializeField] private long _totalBudgetMB = 256;
    [SerializeField] private long _sceneBudgetMB = 128;
    [SerializeField] private long _prefabBudgetMB = 64;
    [SerializeField] private long _textureBudgetMB = 48;
    [SerializeField] private long _audioBudgetMB = 16;
    ...
}
```

### AppConfig Override

```
Memory:Budget:Total = 512
Memory:Budget:Scene = 256
```

SO のデフォルトを AppConfig で上書き可能。QA テスト時にビルドなしで上限変更。

---

## 9. キャッシュ戦略

### LFU + 時間減衰

```
effectiveFrequency = accessCount × 0.5^(経過秒 / halfLifeSeconds)
```

- **halfLife** = 300s (5 分)。`MemoryBudgetConfig.HalfLifeSeconds` で設定可変。
- 新規ロード時 `accessCount = 1`
- `TryTake` でキャッシュヒットした際に `accessCount` を引き継ぎ、次の `Store` 時に累積される（使用中→解放のたびにリセットされない）
- エビクション判定時に `effectiveFrequency` が最小のエントリを解放
- **退避対象**は refcount 0 になったアセットのみ（使用中アセットはキャッシュに入らない）

### カテゴリ別プール

```
AssetCache
├── Pool: Scene  (budget: 128MB) ── LFU sorted entries
├── Pool: Prefab (budget: 64MB)
├── Pool: Texture (budget: 48MB)
└── Pool: Audio  (budget: 16MB)

Total budget: 256MB
```

各カテゴリが独立にバジェット管理。「Audio が Scene のバジェットを食い潰す」を防止。

---

## 10. バジェット超過フロー

```
バジェット監視 (毎秒 + ロード時)
    │
    ├─ 80% 超過 → CacheEvent.BudgetWarning テレメトリ発火
    │
    ├─ 90% 超過 → IQualityPolicy に問い合わせ
    │    └─ effectiveFrequency 最低のリソースを Reduced に降格
    │        └─ ILodProvider / IMipStreamingProvider で品質調整
    │
    └─ 100% 超過 → エビクション実行
         └─ effectiveFrequency 最低 + QualityLevel.Minimum のリソースをアンロード
             └─ CacheEvent.Evicted テレメトリ発火
```

※ STG 向け簡易実装では 90% の品質降格をスキップし、100% で即エビクション。

---

## 11. メモリテレメトリ

### ポーリング方式（実装済み / 配線は次パス）

常駐キャッシュは `GetSnapshot()` でカウンタと type 別常駐バイトを返す。テレメトリ層がこれを定期的にポーリングし、`ITelemetrySink` 等へ書き込む想定（配線は次パス）。

```csharp
// AssetResidentCache.GetSnapshot() が返す値
CacheStatsSnapshot {
    HitCount, MissCount, EvictionCount,
    ResidentBytes  // AssetType → 常駐バイト合計
}
```

**注:** 当初案の `Observable<CacheEvent>` (R3) 前提は破棄。**AssetManagement 層にリアクティブ依存を持ち込まない**という判断であり、`GetSnapshot()` ポーリングで足りる。R3 自体はプロジェクトに導入済みで、UI 層（`HpGaugeViewModel` 等）では使っている。

### CacheEvent 種別（将来のテレメトリ配線用）

品質降格・バジェット警告等のイベント駆動テレメトリは将来パス。現行は上記スナップショットのポーリングのみ。

```csharp
public enum CacheEventType
{
    CacheHit,       // キャッシュから取得
    CacheMiss,      // 新規ロード
    Loaded,         // ロード完了
    Evicted,        // バジェット超過でアンロード
    BudgetWarning,  // 80% 閾値超過
    BudgetExceeded, // 100% 超過
}
```

---

## 12. STG 向け簡易実装

| 機能 | フル版 | STG 簡易版 |
|---|---|---|
| QualityLevel | Full / Reduced / Minimum / Unloaded | **Full / Unloaded のみ** |
| バジェット超過時の品質降格 | IQualityPolicy で段階的 | **スキップ（即エビクション）** |
| ILodProvider | 品質降格時に ForceLodLevel | **SetLodBias のみ（Unity LODGroup 任せ）** |
| IMipStreamingProvider | Mip バイアス動的制御 | **SetMemoryBudget のみ（Unity Texture Streaming 任せ）** |
| AssetDescription サブクラス | Scene / Prefab / Audio / Texture | **Scene のみ** |

---

## 13. 施行の記録 (T9-T15)

> **T12 / T13 は当初案であり、そのままの形では実装していない。** 独立 `IResourceCache` レイヤーは
> §5 のとおり不採用となり、`AssetManagement` 内の `AssetResidentCache` に統合された（実装は
> `Runtime/AssetManagement/Cache/`）。この表は当時の分割の記録であって、これから作るものの指示ではない。

| Phase | 内容 | 結果 |
|---|---|---|
| T9 | `AssetDescription` 基底、`AssetType`, `QualityLevel`, `ResourceState`, 全 interface | 施行済み |
| T10 | `MemoryBudgetConfig` (SO + IBudgetProvider) + AppConfig Override | 施行済み |
| T11 | `UnityLodGroupProvider`, `UnityTextureStreamingProvider` | 施行済み |
| T12 | `ResourceCache` (IResourceCache 実装) + `ResourceHandle` | **不採用**。`AssetResidentCache`（`AssetManagement` 内・LFU + 時間減衰）に置き換え |
| T13 | SceneDirector に IResourceCache 注入・統合 | **不採用**。T12 の変更に伴い不要 |
| T14 | CacheEvent → ITelemetrySink 接続 | 方式変更。`GetSnapshot()` ポーリング（R3 依存を持ち込まない判断）。配線は次パス |
| T15 | Editor: AssetMemoryEstimator バッチツール | 未着手 |

---

## 14. トレードオフ記録

| 決定 | 選択肢 | 採用 | 理由 |
|---|---|---|---|
| LOD 抽象化 | 直接呼び / ILodProvider / 統合 interface | ILodProvider (分離) | LOD と Mip は制御対象が異なる。MeshShader 差替え時に ILodProvider だけ交換可能 |
| QualityLevel 段階 | 2 / 4 / 連続値 | 4 段階 (STG は 2 のみ使用) | LODGroup の LOD0-2 + Unload に自然にマッピング |
| バジェット監視頻度 | ロード時のみ / 毎フレーム / 毎秒+ロード時 | 毎秒 + ロード時 | 毎フレームはコスト高、ロード時のみは遅い |
| Cache と SceneDirector | 内包 / 独立サービス / Cache が包含 | **AssetManagement 内の常駐キャッシュ** | 当初は「独立サービス」を採用したが、`AssetRegistry` と台帳が二重化するため撤回（§5 / 下段の「キャッシュ統合方式」が最終判断） |
| テレメトリ結合 | Observable(R3) / GetSnapshot ポーリング / delegate | GetSnapshot ポーリング | **AssetManagement にリアクティブ依存を持ち込まない**ため Observable 案は破棄（R3 自体は UI 層で使用中）。キャッシュはテレメトリに非依存のまま |
| バジェット定義場所 | AppConfig のみ / SO のみ / 両方 | SO + AppConfig Override | SO はエディタ調整可能、AppConfig で QA 時にビルドなし変更 |
| 概算計算 | Import 時自動 / バッチ / ビルド前バリデーション | バッチ + ビルド前バリデーション | Import 頻度が高すぎる。バッチ + バリデーションで忘れ防止 |
| STG 実装範囲 | Interface のみ / on/off のみ / LFU (2 段階) | LFU (Full/Unloaded) | LFU エビクションは STG でも有用。品質降格は将来有効化 |
| キャッシュ統合方式 | 独立 IResourceCache レイヤー / AssetManagement 内常駐キャッシュ | 常駐キャッシュ方式 | 独立レイヤーは `AssetRegistry` と台帳二重化のため不採用 |
| バジェット計上範囲 | 使用中+キャッシュ / キャッシュ内のみ | キャッシュ内 (refcount 0) のみ | 使用中メモリの上限はスコープ設計の責務。バジェットは投機的保持分の上限 |
| LFU 時間減衰 | 純 LRU / LFU+減衰 / 固定 TTL | LFU + 時間減衰 | LRU に漸近するが、共通アセット保護のため accessCount 引き継ぎ付き LFU を維持 |

---

## 15. 将来拡張

| # | 内容 | トリガー |
|---|---|---|
| F1 | `MeshShaderLodProvider` — 独自 MeshShader LOD | オープンワールド着手時 |
| F2 | `VirtualTextureProvider` — Virtual Texture Mip 制御 | 大規模テレイン着手時 |
| F3 | QualityLevel 4 段階フル有効化 | F1/F2 完了後 |
| F4 | Adaptive Budget — デバイス RAM に応じた動的バジェット | 多機種対応開始時 |
| F5 | 実メモリ vs 概算の乖離テレメトリ | テレメトリ運用開始後 |
| F6 | PrefabAssetDescription / AudioAssetDescription | 各アセット種別のキャッシュ着手時 |
| F7 | フレーム分散エビクション — 大量エビクション時のスパイク抑制 | 大規模シーン遷移で GC スパイクが問題化した時 |
| F8 | CacheEvent テレメトリ配線 — `GetSnapshot()` ポーリングからイベント駆動へ | テレメトリ運用開始時 |
| F9 | AppConfig によるバジェット上書き | QA テストでビルドなし上限変更が必要になった時 |
| F10 | 品質降格 (IQualityPolicy, ILodProvider, IMipStreamingProvider) | F1/F2 完了後 |

---

## 16. 受け入れた前提と制約

1. **総メモリ上限は保証しない。** 使用中アセットの上限はスコープ設計の責務。バジェットは「投機的に持つ追加メモリ」の上限。
2. **エビクション = 即メモリ解放ではない。** Addressables はバンドル単位のため、実効性はバンドル分割粒度に依存する近似ノブ。
3. **概算の歪みは AssetType ごとに異なる。** `Profiler.GetRuntimeMemorySizeLong` は Prefab の依存 Texture/Mesh を含まない過小値。バジェット値は実測で調整する仮値。
4. **`AssetOwner.App` プリロードとの棲み分け:** 確実に必要なものは App スコープで明示固定（保証あり）、キャッシュは自動・保証なし。キャッシュはプリロードの代替ではない。
