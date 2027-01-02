# Content Directory の build の出力と登録（実測の事実）

Unity の Content Directory（`BuildPipeline.BuildContentDirectory`）の build の出力と、その出力を `ContentLoadManager` に登録して load した時の挙動について、Unity の公開文書に書かれておらず、OSM の配布と保存の設計が前提にする事実を、実測で確かめた範囲だけ置く。OSM の設計の正本ではない（設計は [Architecture](../../unity/Assets/Docs/Architecture/)）。

**範囲:** Unity 6000.6.0f1、StandaloneWindows64、loose file（`BuildCompression.Uncompressed`、`BuildContentOptions.None`。`CleanBuildCache` を付けた build を含む）、1 台の PC と 1 つの `Library`、SampleGame を使わない小さな fixture。登録と load の事実は、さらに Editor の Play（Domain Reload 無効）に限る。Unity の版を上げたら、下の「測り直し」で確かめ直すか、この文書を直すか消す。

**project の Unity は 2026-11-17 に 6000.6.9f1 へ上げた。** この文書の実測は、版を別に書いた箇所を除いて 6000.6.0f1 のもので、6000.6.9f1 では測り直していない。6000.6.1f1〜6000.6.9f1 の release note のうち、この文書の事実に当たる修正は 2 件ある。6000.6.3f1 の「prefab だけを編集した後の差分 build で Scene が作り直されない」の修正（UUM-151103。下の「製品の build 経路で作った上書きと、prefab を編集した後の差分 build」）と、6000.6.2f1 の「Content Directory の build が built-in resource の参照を解決する時、最初の content load で Player が落ちる」の修正（UUM-150973。この文書の Player の実測は、built-in resource の参照を分けて測っていない）。出力の形、build をまたぐ同じ file、2 つの directory の登録に当たる記載は release note に無い。記載が無いことは、挙動が変わっていないことの証明ではない。節に依拠して設計する後続のスライスは、その節を自分の A1 で 6000.6.9f1 で測り直す（割り当ては [program](../handoff/PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8）。「同じ file を持つ 2 つの directory の登録」と「同じ id で中身の違う file を持つ 2 つの directory の登録（上書き）」の 2 節は、2026-11-18 に 6000.6.9f1 で測り直して同じだった（下の「6000.6.9f1 での上書きと登録の測り直し」）。下の「部分 checkout の上書き（6000.6.9f1）」は最初から 6000.6.9f1 で測った。下の「Editor の Play の入口からの上書き（6000.6.9f1）」も 6000.6.9f1 で、上の範囲と違い SampleGame の実 Editor を使い、Domain Reload 有効の Play を含む。下の「Windows の Player での上書きの登録（6000.6.9f1）」は 6000.6.9f1 で、上の範囲と違い Editor の Play ではなく IL2CPP の Windows の Player で登録と load を測った。下の「UICommon を Player の build から外した時の strip（6000.6.9f1）」も 6000.6.9f1 の IL2CPP の Windows の Player で、SampleGame の製品の build と起動の経路を使った。下の「別の `Library` の上書きと script の field の差（Player、6000.6.9f1）」は「Windows の Player での上書きの登録」の harness を 2 つの `Library` で通し、「遊べる Player に製品の口で上書きを重ねる（6000.6.9f1）」は SampleGame の製品の入口・登録の口・検証済みの base で測った。下の「load の後の登録（Editor、6000.6.9f1）」は 6000.6.9f1 の Editor の Play（Domain Reload 無効、batch の `-nographics`）で、最初の load の後に 2 つ目の directory を登録した。下の「登録の寿命（Editor、6000.6.9f1）」は 6000.6.9f1 の窓のある Editor の Play（Domain Reload 無効と、有効にした Play に入る時）で、解除しない登録が domain reload の後に何を残すかを測った。下の「同じ revision の単位を load の後に足す（Editor、6000.6.9f1）」は 6000.6.9f1 の Editor の Play（Domain Reload 無効、batch の `-nographics`）で、同じ source の状態から別々に build した directory を最初の load の後に足した。下の「製品の経路で単位を作って載せる（Editor、6000.6.9f1）」は同じ条件で、製品の単位の build・取得・登録の口を通し、選んだ単位とその祖先を最初の load の前に登録した。下の「要求の時点で単位を取得して足す（Editor、6000.6.9f1）」も同じ条件で、bootstrap の単位だけを登録した Play の途中の要求で、製品の供給・追加の口を通して単位を取得して足した。下の「起動の key から単位の revision を始める（Editor、6000.6.9f1）」も同じ条件で、版 2 の head を書いた publish の後に、起動の key から製品の単位の起動の口を通して bootstrap の組を登録し、供給を付けて Play の途中の要求で単位を足した。下の「SampleGame を単位に分けて出し、Play ボタンで遊ぶ（Editor、6000.6.9f1）」は上の範囲と違い、SampleGame の実データを Unity の実 build で単位に分けて出し、窓のある Editor の実際の Play ボタンから製品の入口と initializer で起動した。下の「起動の後に単位を先読みする（Editor、6000.6.9f1）」も同じ条件で、起動の後の先読みを入れた head を測った。

## 出力の形

- 出力 directory の直下に、内容 hash を名前にした file が並ぶ: `.cf`（serialized object）、`.resS`（texture・mesh の stream）、manifest の `.json`、それと `BuildManifestHash.txt`（manifest の hash を書いた制御 file）。
- `Library/BuildHistory/<build>/ContentLayout.json`（Version 2）が、build の 1 回ごとに file の id（`.cfid`）、source asset の一覧、依存、内容 hash を持つ。`BuildManifestHash.txt` だけは layout に載らない。`Library/unity default resources` は内容 hash を持たない仮想の項目で、file ではない。
- `.resS` は layout の `BinaryArtifacts` にあり、`Category` が `contentfile` の項目の `ArtifactReferences` が、`Category` が `texture` 等の項目の `Index` を指す。
- **読める texture（`isReadable`）は `.resS` を持たなかった。** 1024×1024・RGB24・mipmap 無し・読める texture の `.cf` は 3,147,948 bytes（pixel の raw 3,145,728 bytes を上回る）で、その `contentfile` の項目に `ArtifactReferences` が無く、どの `contentfile` からも指されない `texture` の項目も無かった。layout の参照と size からは pixel が `.cf` の中にあると読める（`.cf` の bytes の中で位置を確かめてはいない）。読めない 256×256 の texture は `.cf` と `.resS` に分かれた。大きさと読める設定のどちらが効いたかは切り分けていない。

## build をまたぐ同じ file

別々に build した Content Directory の間で、共通の asset の content file は同じ id・同じ bytes になる。比べたのは、同じ root 集合の再 build（別の出力先、`name` と root の identity だけ別、別 process の `CleanBuildCache`、OSM の `BuildContentCoordinator` 経由）、root 集合の違う 6 対、依存先を変えた 3 回と元に戻した 1 回の、計 15 build。

- **同じになる:** texture、material、asset として参照される prefab、variant の無い自作 shader。root 集合と build の回によらない。
- **build の組み合わせで中身が変わる:** URP の `Lit` の shader と、build 内の全 MonoScript をまとめた file の 2 種類だけ。`Lit` が変わる理由は確かめていない（build 内の material の keyword で variant の集合が変わる、という仮説）。root の identity が違う build の間では、root の file と manifest も変わる（OSM の製品経路 `BuildContentCoordinator` は build ごとに identity を作り直すので、毎回変わる）。同じ root を別の出力先へ build し直した時は、比較から除外しており測っていない。
- **依存先を変えた時:** 比べた content file（manifest と `BuildManifestHash.txt` を除く）のうち、変わったのは書き換えた asset の file だけで、参照元の file の bytes は変わらなかった。manifest と `BuildManifestHash.txt` は内容が変われば変わる。UnityDataTools の形式文書は、その理由を「file 間の参照は相手の hash ではなく安定した id（`.cfid`）で持つ」と説明している（実測で確かめたのは bytes が変わらなかったことだけ）。
- **名前ではまとめられない:** `BuildManifestHash.txt` は同じ名前で、中身が build ごとに違う。まとめるのは sha256 で行う。それ以外の出力では、この fixture の全 build を通じて名前と sha256 の対応が一対一だった（同じ名前で sha256 が違う file も、同じ sha256 で名前が違う file も無かった）。名前に使われる hash は Unity の内容 hash で、sha256 そのものではない。

## 数値（fixture の比率で、実 project の代表値ではない）

| 項目 | bytes |
|---|---:|
| 別々の build `A` と `B` の合計 | 2,521,007 |
| 同じ 2 つの sha256 の和集合 | 1,574,899（946,108 減る） |
| `A` と `B` の root をまとめた 1 build | 1,374,182（和集合より 200,717 小さい） |
| 組み合わせで変わった file の延べ（shader 5 件 / script 4 件。下の注） | 1,679,044 / 7,984 |
| 依存先 1 つの変更で配り直す量（変更前の build に無い sha256 の file の合計。manifest と `BuildManifestHash.txt` を含む。texture は `A` で 48,488・`B` で 48,916 / material / prefab / 元に戻した時） | 48,488・48,916 / 6,764 / 8,544 / 0 |

- 「組み合わせで変わった file」は一意の file の量ではなく、root 集合の違う 6 対で違った file を対ごとに数えた延べ。内訳は `S`–`A` が shader 1 件、`S`–`B`・`S`–`AB`・`A`–`B`・`A`–`AB` が shader と script 各 1 件、`B`–`AB` が 0 件。
- OSM の製品経路で build した `P1` と `P2` を `ContentTransportPublisher.Publish` に通し、その `ContentTransportManifest.files` の `sha256` だけで、2 つの和集合を棚卸しと同じ 1,171,554 bytes に計算できた（`A` と `B` の和集合とは別の数。実行ごとに 1 byte 前後違うのは、毎回 identity が変わる root の file による）。

## 同じ file を持つ 2 つの directory の登録

別々に build した directory `A`・`B`（共通の texture・material・自作 shader・prefab が両方で同じ名前・同じ sha256 の file になる）を、同じ Play の中で `ContentLoadManager.RegisterContentDirectory` で両方登録した。登録の順は `A`→`B`・`B`→`A` の両方で、各 round を 2 回繰り返し、同じ値になった。「実体の数」は load の結果として区別できる `UnityEngine.Object` の数（相異なる `EntityId`）で、物理メモリの量ではない（texture の GPU 側の資源が共有されるかは測っていない）。

- **登録:** どちらの順でも 2 つ目の登録は有効な handle を返し、同じ名前の file の重複を知らせる Warning・Error は出なかった。
- **`Loadable` からの load:** 両方の root（handle ごとの `GetRootAssets`）の同じ prefab を load すると、prefab・material・texture とも実体は 1 つだった。両方の root の `LoadableObjectId` は等しい。
- **Scene の直接参照からの load:** `A` の Scene と `B` の Scene（どちらも Renderer が共通の material を直接参照する）を additive に load すると、material と texture の実体は 2 つずつだった。続けて `A` の root から prefab を load すると、その material は、登録の順 `A`→`B` では `A` の Scene の material と別の実体、`B`→`A` では同じ実体だった。
- **片方の登録解除:** 先に登録した側から `Loadable` で load した物を保持したまま、後から登録した側を `UnregisterContentDirectory` すると、保持している prefab・Renderer・material・texture の参照が解除の直後（同じ frame）に `== null` になった（`A`・`B` を入れ替えても同じ。両方から load して後から登録した側の物だけを先に Release した場合も同じ）。この時 Unity は Error も Exception も log に出さず、解除された directory は登録の一覧から消えた。逆に、後から登録した側から load した物は、先に登録した側を解除しても無傷だった。Scene の直接参照で載せた物は、もう片方の directory を解除しても無傷だった（もう片方の Scene を先に unload した場合も同じ）。どの場合も、解除の後に生き残った側の handle から同じ asset を load し直せた。
- **仕組みの推測（実測ではない）:** 公開文書は、登録中の directory を登録の逆順に探索すると言う。上の結果は、どちらの root から引いた `Loadable` も後から登録した directory の file に解決され、Scene の直接参照は Scene のある directory の中で解決された、と読むと説明できる。どちらの directory の file を読んだかを返す API は無い。
- **含意:** 中身が同じ file を各 directory に複製したまま両方を登録する形では、(1) Scene の直接参照の経路で同じ asset の実体が directory の数だけでき、(2) 後から登録した directory の登録解除が、先に登録した directory から `Loadable` で載せた物を黙って壊す。共有する asset を共有の directory に分けるか、登録の寿命を directory の間で結びつけるかは、Content の配布単位を設計する側が決める。

測っていないもの（結果を変えうる）: Player、archive、3 つ以上の directory、Scene に置いた prefab instance、sprite atlas、audio・video の `.resource`、片方の directory の file が disk から消えた時、Domain Reload 有効の Play、process をまたいだ再現（2 回の繰り返しは同じ Unity process の中）。中身が違う同じ id の file を両方登録した時は、次の節で測った。

## 同じ id で中身の違う file を持つ 2 つの directory の登録（上書き）

取得した build（以下 base）に、手元で build した上書きを後から登録する形を模した（2026-11-13〜14）。fixture の source を v1 で build した directory を base、source を v2 に変えた後に root の一部（Scene `SceneEdit` と texture `EditedTex`）だけを build した directory を上書きとした。両方を同じ `Library` で build し、製品の `UnityContentDirectoryBackend` を無改変で 2 つ持って両方を登録してから load した。component の script には、base だけが使う物、上書きだけが使う物、両方が使う物の 3 つの `MonoBehaviour`（probe）を置き、base と上書きで使う script の顔ぶれを違えた。各観測は、それが Unity process の最初の Play になる回から採り（Domain Reload 無効の Play では、前の Play が読んだ物が残りうるため）、同じ観測を 5 つの process で照合して一致した。「実体の数」の意味は上の節と同じ。

- **build の出力:** script をまとめた file は、base と上書きで同じ id・違う sha256 だった。その file の layout の `SourceAssets` は、その build が使う script だけを持った（base は `BuildContentRoot`・base だけの probe・両方の probe、上書きは `BuildContentRoot`・両方の probe・上書きだけの probe）。編集した Scene と texture の file は同じ id・違う sha256 だった。編集していない共通の texture・material・自作 shader と、編集した texture を参照する material の file は、同じ名前・同じ sha256 だった。
- **読まれる側（登録の順が base → 上書き）:** `SceneEdit` を、base の root から引いた id で要求しても上書きの root から引いた id で要求しても、上書きの版（v2）が出た。`EditedTex` も、両方の root の `Loadable` から load して v2 で、実体は 1 つだった。2 つの root の Scene の id も `LoadableObjectId` も等しかった（load は handle を取らない。Scene の id は Scene の GUID と同じ文字列で、Scene を別の folder へ移しても変わらなかった。下の「6000.6.9f1 での上書きと登録の測り直し」）。したがって、上書きを登録している間、要求する側は base の版を選べない。
- **class:** base だけにある Scene、上書きの Scene、base の root から `Loadable` で load した prefab の component は、`GetComponents` の位置ごとに正しい class の完全名と値になり、Missing は 0 だった。base の Scene と prefab の component は、上書きの script の一覧に無い script（base だけの probe）でも正しく解決された。
- **Scene の直接参照:** base だけにある Scene の Renderer が直接参照する material の `mainTexture`（編集した texture）は、base の版（v1）のままだった。共通の asset を編集した時、それを直接参照する Scene も上書きに入れないと、同じ Play の中で古い版と新しい版が混ざる。
- **実体の数:** base だけにある Scene と上書きの Scene を両方載せ、base の prefab と上書きの texture を `Loadable` で保持した時、両方の directory にある共通の texture・material・shader と、編集した texture・material は 2 つずつ、base だけにある prefab と texture は 1 つずつだった。base の Scene を先に載せた時と上書きの Scene を先に載せた時の 2 つの時点で同じ数だったが、Scene を load する順の効果は確かめていない。
- **寿命:** 上書きの Scene と base の Scene の unload と load し直し（間に `UnloadUnusedAssets`）を繰り返しても、保持している物は壊れず（`== null`、pixel の変化、material の参照の変化、class の変化のどれも無い）、Error も Exception も出なかった。上書きの Scene を load し直した時も、出た Scene は上書きの版だった（record の root の名前で確かめた。harness の判定の検出の範囲の外）。最後に上書き → base の順で解除し、登録は 0 件になった。
- **登録の順を逆にした時（上書き → base）:** どちらの root の id からも、`SceneEdit` と `EditedTex` は base の版（v1）が出た。載った Scene と prefab の class と値は正しく、Missing は 0 だった（この読みは「載った版の class と値で読む」と 2026-11-14 に owner が改めた語による。計画時の語は上書きの版が出ることを前提にしていた）。共通の asset と編集した texture の実体は 1 つずつだった。実体の数は登録の順で変わり（base → 上書きで 2、逆で 1）、一定ではない。
- **仕組みの推測（実測ではない）:** どちらの順でも、後から登録した directory の版が出た。公開文書の「登録の逆順に探索する」と合う。base の Scene の直接参照が base の版を読んだことは、上の節の推測（Scene の直接参照は Scene のある directory の中で解決される）と合う。設計上の保証ではなく、どちらの directory の file を読んだかを返す API は無い。
- **含意:** 上書きの版が読まれ、script の顔ぶれが違っても class が壊れなかったのは、登録の順が base → 上書きの時に限る（この fixture の範囲）。逆の順では上書きが効かない。

測っていないもの（結果を変えうる）: Player（Windows の IL2CPP・managed stripping High の Player での登録の順が base → 上書きの時は、下の「Windows の Player での上書きの登録（6000.6.9f1）」で測った。他の Player の構成と逆の順は測っていない）、別の PC・`Library` で build した base、実データ（SampleGame）、archive、3 つ以上の directory、上書きが 2 つ以上、上書きで script の code や field を変えた時、URP の `Lit` の variant、Scene に置いた prefab instance・nested prefab・sprite atlas・audio、Domain Reload 有効の Play、GPU 側の資源の重複。Scene を load した後に上書きを登録する順と Play の途中の上書きの解除は、下の「load の後の登録（Editor、6000.6.9f1）」で、製品の口を通さない native の登録を Editor で測った。fixture は 1 つ。

## 製品の build 経路で作った上書きと、prefab を編集した後の差分 build

製品の `BuildContentCoordinator` で、編集した asset の集合から逆引きした root だけを上書きとして build した（2026-11-14、S2-2）。fixture は合成 1 つで、root は 6 つ（編集した texture を material 経由で直接参照する Scene、prefab の instance を置いた Scene、入れ子の prefab の instance を置いた Scene、Object の root の prefab、上書きに入らない Scene 2 つ）。prefab は variant でなく、override が無く、unpack していない instance。source を v1 で base を `Full` で build・publish し、source を v2 にしてから上書きを別の contentSet で build し、fixture の source を消した Editor の Play で base → 上書きの順に登録して読んだ。同じ観測を、root を load する順だけが違う 2 つの Unity process で採り、一致した。

- **成り立ったこと:** 逆引きは、実 `AssetDatabase` の閉包から、編集の影響を受ける 4 root を選び、上書きに入らない 2 root を含まなかった。上書きの build は base の directory と workspace の file を 1 つも変えなかった。編集した texture を直接参照する Scene と、Object の root の prefab は上書きの版で出た。上書きに入らなかった Scene は base の版で出て、上書きに入った Scene と base だけの Scene が同じ texture を直接参照すると、同じ Play に 2 つの版が出た。両方の root が直接参照する共有の texture の実体は 2 つ、base だけの root が使う texture は 1 つで、重複の報告と合った。
- **成り立たなかったこと:** Scene に置いた prefab の instance と、入れ子の prefab の instance は、上書きから読んでも v1 だった。上書きの directory の中で、その Scene の file は base と同じ sha256 で、v2 の値（子の位置の float 列）はどの file にも無かった。
- **原因（同じ `Library` の build cache）:** 次の 3 つの観察で切り分けた。base を build した process と別の Editor process で上書きを build しても v1。同じ `Library` で base を `Full` で build し直しても v1。`BuildPipeline.CleanBuildCache()` の後に上書きを build すると v2。Unity が `Library/BuildHistory/<build>/BuildContentTEP.json` に残す trace（`SerializeBuildInstructions` の `changedCount` / `unchangedCount`）では、prefab を編集した後の build で Scene の build metadata は作り直されたが、Scene の build instruction は変わらず、前回書いた serialized file が再利用された。build した Scene には prefab の instance が展開されて焼き込まれる（実行時の Scene は prefab を参照しない）ので、差分 build の判定が Scene の file だけを見ていると、prefab の編集を取りこぼす。上書きに限らず、prefab を編集した後に同じ `Library` で行う Content Directory の build 全般に起きる。build は成功し、Warning も出ない。
- **OSM を含まない最小の再現:** package を持たない project で、prefab（子の位置 (1,2,3)）の instance を置いた Scene を build → prefab を (4,5,6) にして build → `CleanBuildCache()` の後に build、の 3 回で、2 回目は (1,2,3) のまま（build instruction 4 個中、変更 0）、3 回目で (4,5,6) になった。
- **Unity の修正と 6000.6.9f1 での確認（2026-11-17）:** Unity は 6000.6.3f1 の release note に、Content Directory の build で、Scene が使う prefab だけを編集した後の差分 build がその Scene を作り直さない不具合の修正を載せている（Build System、UUM-151103。<https://unity.com/releases/editor/whats-new/6000.6.3f1>）。同じ形の OSM を含まない最小の再現 project を 6000.6.9f1 で開き、`CleanBuildCache()` を挟まずに 2 回 build した。prefab の子 Probe の位置を (3,4,5) に変えた 2 回目の出力に (3,4,5) が入った。確かめた範囲は、入れ子でない prefab 1 つ、Editor の build、`CleanBuildCache()` なしの 2 回の build だけで、入れ子の prefab、model、製品の build 経路（印を外した状態）、Player の build は確かめていない。この節と下の 2 節（印の形と検知の鍵、製品の build 経路での印）の実測は 6000.6.0f1 のもので、書き換えない。入れ子・共有・variant・model と製品の build 経路は、下の「6000.6.9f1 で印を外した製品の build 経路」で測り、印を製品から外した（S2-2c、PR #199）。
- **Scene に意味のない変更を入れた時:** 値を 1 つ変える、空の GameObject を足す、のどちらでも、その build は新しい版になったが、Scene を元のバイトに戻して build すると古い版に戻った。cache の鍵は Scene の file のバイトで、prefab の状態は鍵に入らない。
- **回避（最小の再現の project で成立）:** Scene に `EditorOnly` tag の GameObject を印の置き場として 1 つ置き、build の直前にその名前を、Scene が焼き込む prefab（`GetDependencies(scene, true)` の `.prefab`）の中身のハッシュに書き換え、build の後に Scene を元のバイトに戻す。prefab を v1 → v2 → v2 → v1 → v2 と進めて戻した 5 回の build で、全て正しい版が出た。2 回目は Scene の 1 個だけを作り直し、3〜5 回目は作り直し 0 で、v1 に戻した build は 1 回目と同じ出力を再利用した。印の名前は出力に無く、全 build の後の Scene は元のバイトと一致した。build のたびに印の object を新しく足す形は、object の fileID が毎回変わって Scene のバイトが毎回違い、正しいが cache が当たらなかった。
- **含意（6000.6.0f1）:** Scene に prefab の instance を置く project で差分 build の正しさを保つには、Scene のバイトを焼き込む prefab の版に結び付ける必要があった。印を source に残さない形と、prefab の file を読まない検知の鍵は、下の「印の形と検知の鍵」で測り、製品の build 経路に実装した（S2-2b、PR #193。下の「製品の build 経路での印」）。6000.6.9f1 では Unity の差分 build が自分で拾うので、印は外した（下の「6000.6.9f1 で印を外した製品の build 経路」、契約は [18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md) §4）。

### 印の形と検知の鍵

印を source に残さない 2 つの形と、prefab の file を読まない検知の鍵を、1 回の batch で測った（2026-11-14、program §8 の S2-2b-0）。範囲: repository の外の package を持たない空の project、Unity 6000.6.0f1、1 つの Unity process の batch で Content Directory の build 36 回。小さい fixture は、2 段の入れ子の prefab（`Inner` を nest した `Mid` を、さらに nest した `Outer`）を置いた Scene、同じ prefab を置いた Scene 2 つ、`.obj` の model を置いた Scene、prefab を置かない Scene。規模の fixture は合成で、Scene 300（1 つ約 1 MB、prefab の instance 420 個）、prefab 3,000（3 分の 1 は入れ子）、material 10、texture は無い。

- **測った印の形:** どちらも build の直前に印の文字列を text で書き、build の後に元のバイトへ戻す。Scene を Unity の API で開いて保存しない。**M** は Scene の `.meta` の `userData` の行に書く（Scene 本体は書かない）。**F2** は Scene の file の末尾（最後の document の `SceneRoots`）に Unity が知らない key の行を 1 つ足し、戻しは file を元の長さに切り詰める。
- **印の値:** Scene ごとの依存閉包（製品の `AssetDependencySnapshotBuilder` と同じ除外をした `GetDependencies(scene, true)`）のうち、main asset が `GameObject` の物と `ModelImporter` が import した物を path の序数順に並べ、検知の鍵の値を連ねてハッシュにした。
- **成り立ったこと（M と F2 で同じ）:** 入れ子の内側の prefab、2 つの Scene が共有する prefab をそれぞれ編集した build は、編集した物を焼き込む Scene の serialized file だけを書き、他の Scene は書かなかった（書いた数は `BuildContentTEP.json` の `BuildPipeline::WriteSerializedFile` の event で数えた）。model を編集した build も、Scene のうちその model を置いた Scene だけを書き（他に書いたのは model 自身の出力）、他の Scene は書かなかった。これは書いた数の観察で、model の頂点は印なしでも出力に入る（下の「model の頂点」）ので、印が model の編集を検知した証拠ではない。変更なしの build と前の版へ戻した build は Scene を 1 つも書かず、出力はその版の前回の出力と名前・sha256 で一致した。全ての build の後、`Assets` の下の全ての file が build の前と同じバイトだった。印の文字列は出力に無く、印を書いた最後の build の出力は、同じ source を印なしで build した出力と Scene の file を含めて一致した。印による Error・Warning は無い。規模の fixture でも、source を変えない印ありの build は Scene を書かず、同じ出力を出した。
- **Scene の `.meta` も再利用の鍵に入る:** `.meta` の `userData` だけを変えた build で Scene は作り直され、元のバイトへ戻した build は前の出力を再利用した（M）。
- **検知の鍵:** `AssetDatabase.GetAssetDependencyHash`（public）は、prefab と model の編集で値が変わり、元のバイトへ戻すと最初の値に戻り、更新時刻だけを変えても変わらなかった。入れ子の外側の prefab の値は、外側の file を変えなくても内側の編集で変わった。prefab が参照する texture や material を変えても、prefab の値は変わらなかった（material の変更が file に落ちたことは確かめた）。`AssetDatabaseExperimental.LookupArtifact` の ID は全ての時点で `GetAssetDependencyHash` と同じ値だった（build の鍵には `GetAssetDependencyHash` を使った）。internal の `GetSourceAssetFileHash` は file のバイトにだけ追従し、外側の prefab の値は内側の編集で変わらなかった。
- **model の頂点:** `.obj` の頂点の編集は、印なしでも出力に入った（Mesh は Scene に焼き込まれない）。model の編集のうち階層と Transform は測っていない。
- **何も変えていない build への上乗せ（規模の fixture、各形 3 回）:** 印の計算、書き込み、`Refresh` の差、戻し、戻し後の `Refresh`、build の差を足し、印なしの変更なしの build の最小（約 15.8 秒）で割った。**M は 4.75〜5.16%、F2 は 4.79〜6.29%。** 印の計算は約 110 ms（0.7%）で、上乗せの約 8 割は書き込み・戻し・2 回の `Refresh` だった。M は build の差を除くと 4.75〜4.80% でほぼ一定、5% を超えた 2 回は build の差（53〜65 ms）の分だった。F2 は戻しと戻し後の `Refresh` が M より重い。印なしの変更なしの build は回によって約 15.7〜22.3 秒と揺れた（各 block の最初の回が約 6 秒遅い）。
- **上乗せの値の前提（この値を引く時は必ず付ける）:** 上の値は、印の計算と書き込みを製品の snapshot の後・adapter の `Refresh` の前に置き、その snapshot の閉包をそのまま使う場合の値である。閉包を `Refresh` の後に作り直す形では、閉包を作る所要（製品の snapshot の所要ではなく、`GetDependencies` と除外だけの所要。この batch で 2,954〜3,480 ms、割る値の 18.7〜22.1%）を足して読み直す。足すと両形とも 5% を大きく超える。
- **測っていない手順:** 印の `Refresh` を製品の `Refresh` とまとめる、Scene の間で鍵の結果を使い回す。上乗せの大半はこの側にある。
- **S2-2b への入力:** 判定は CONDITIONAL ACCEPT で、M の上乗せは 5% の合否が**未判定**（4.75〜5.16%）、F2 は**不合格**（4.79〜6.29%）だった。owner は 2026-11-14 に、この判定を書き換えずに、M と `GetAssetDependencyHash` の組を S2-2b の入力に採った。F2 は不合格の代替として残した（[program](../handoff/PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8）。この組の上乗せの値は、上の前提（印の計算と書き込みを製品の snapshot の後・adapter の `Refresh` の前に置き、その snapshot の閉包をそのまま使う）の下でだけ成り立つ。

測っていないもの（結果を変えうる）: Player の build、別の PC・`Library`、実データ（SampleGame）、texture を持つ規模の fixture、prefab variant・override を持つ instance・unpack した prefab、model の階層と Transform の編集、開いている Editor での build（測ったのは batch だけ）、build が途中で落ちた時の Scene の戻し、開いている Scene と読み取り専用の file、印の他の形（印の object を Scene に差し込む形、YAML のコメント行は公開文書が非対応と書く）、file の更新時刻で全バイトの読みを省く検知、`AssetPostprocessor` で prefab の保存を拾う検知、`BuildContentOptions.CleanBuildCache` が `CleanBuildCache()` と同じ効果か、cache を消した build の所要。

### 製品の build 経路での印

M と `GetAssetDependencyHash` の組を製品の `UnityContentDirectoryAdapter` に実装し、製品の `BuildContentCoordinator` で測った（2026-11-15、S2-2b、PR #193、Unity 6000.6.0f1、batch）。この印は S2-2c（PR #199）で製品から外した。この節は 6000.6.0f1 での記録として残す。印の計算と書き込みは製品の snapshot の閉包をそのまま使い、製品の `Refresh` の前に書いてその `Refresh` で読ませる（印のための `Refresh` は無い）。fixture は合成 1 つで、入れ子の prefab（`Inner` を nest した `Outer`）の instance を置いた Scene、共有の prefab `Shared` の instance を置いた Scene 2 つ、prefab を置かない対照の Scene。同じ `Library` で 7 回 build した: B1 全て v1 で `Full`、B2 `Inner` だけ v2 で `Incremental`、B3 変更なしで `Incremental`、B4 `Inner` を v1 に戻して `Incremental`、B5 全て v2 で `Full`、B6 `Outer` だけ v1 に戻した source から逆引きした root を上書きとして build、B5' `CleanBuildCache()` の後に B5 と同じ source で `Full`。版は子の位置の float 列を出力の `.cf` で探して読んだ。

- **入れ子と共有の prefab の編集が入った:** 7 回とも、出力の各 Scene はその回の手元の版の列だけを持った。B2 で、内側の prefab を外側の prefab 経由でだけ焼き込む Scene が (`Inner` v2, `Outer` v1) になった（印の無い時は v1 のままだった経路）。上書き（B6）の Scene も (`Inner` v2, `Outer` v1) で、Scene の file は B2 と同じ ContentHash だった。
- **差分 build の再利用が残った:** `Incremental` の回の `BuildPipeline::WriteSerializedFile` の event で、B2 は印の値が変わった Scene だけを書き、B3 は Scene を 1 つも書かなかった（書いたのは毎回新しい生成 root だけ）。B4 の 4 Scene の ContentHash は B1 と同じだった。
- **source が戻った:** 7 回とも、`coordinator.Build` が戻った直後に `Assets/` と `ProjectSettings/` の全 file が build の前と同じ sha256 で、各 Scene の `.meta` の `userData` は build の前と同じ（空）、生成 folder は残らなかった。対照の Scene の file と `.meta` は、14 回の前後とも sha256 と更新時刻が変わらなかった。
- **印は出力に入らなかった:** 7 回とも出力に印の接頭辞は無く、B5 と B5' の 4 Scene の file は同じ ContentHash だった。Scene 以外の file には B5 と B5' で差があり、印と無関係にも起きる（「build をまたぐ同じ file」）ので、ここでは判定に使っていない。
- **失敗経路（EditMode test、build の呼び出しを差し替えて）:** build の失敗・例外、build の前の例外、戻さずに終わった印の次の build での戻し（印の対象に含む時と、記録だけが残る時）、印の行以外を変えた `.meta` の部分的な戻しと Warning、2 つ目の `.meta` の書き込みの失敗、`Library` を消した後の印、Scene を移動した後の戻しで、build の後の `.meta` が元のバイトに戻った。開いている Scene・未保存の Scene・読み取り専用・自分の印でない `userData` では、どの file も書かずに止まった。
- **開いている Editor での観察（実 build ではない）:** `DisallowAutoRefresh` の区間の中で書いた `.meta` は、自動 refresh で import されず、明示の `Refresh` で import された。開いている Scene の `.meta` を書いて import すると、Scene は読み直されず未保存の変更も付かなかったが、次の Editor の更新で「The open scene(s) have been modified externally」の dialog が出て main thread が止まった（戻した後も同じ）。このため、開いている Scene を書く build は止める。`Refresh` が script の compile を起こしても、`Refresh` は compile を始めて戻り、直後の行と `finally` は走り、domain reload は C# のスタックが抜けた後に起きた（1 回の観察）。
- **測っていないもの（結果を変えうる）:** Player の build、別の PC・`Library`、実データ（SampleGame）、prefab variant・override を持つ instance・unpack した prefab、開いている Editor での実 build、Unity の build が importer を保存し直すか、host の project の `AssetPostprocessor`、上乗せの所要（owner の決定で測り直さず、上の「印の形と検知の鍵」の値の前提に合う置き方を構造で確かめた）。
- **測り直し:** harness は製品に残さず、git の commit `2bc0c108` の `unity/Assets/OneStarMaker/Tests/Editor/Spikes/PrefabStamp/` にある（PR #193）。その commit を別の worktree に取り出し、Editor を閉じ、active build target を StandaloneWindows64 の Player にして、次の 2 つを順に別々の Unity process で実行する。record は `TestResults/pst/<run id>/` に書かれ、第 2 process が record と写した build の履歴から判定の行を計算し直す。B5' の `CleanBuildCache()` は、その PC の `Library` の build cache を全て捨てる。process の自然終了を待たず、XML と record の終了行で完了を読む（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）。

```bash
pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Editor.Spikes.PrefabStamp.PrefabStampBuildProcess.Build
```

```bash
pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Editor.Spikes.PrefabStamp.PrefabStampVerdictProcess.Verdict
```

### 6000.6.9f1 で印を外した製品の build 経路

印を外した製品の `UnityContentDirectoryAdapter` と `BuildContentCoordinator` で、同じ `Library` の差分 build を測った（2026-11-17、S2-2c、PR #199、Unity 6000.6.9f1、batch、active build target は StandaloneWindows64 の Player）。fixture は合成 1 つで、上の S2-2b の fixture に、`Shared` の variant `SharedVariant`（override なし）と `.obj` の model `Model` を足した: `SOuter`（`Inner` を nest した `Outer`）、`SShared1`・`SShared2`（`Shared`）、`SVariant`（`SharedVariant`）、`SModel`（`Model`）、対照の `SPlain`。同じ `Library` で 9 回 build した: B1 全て v1 で `Full`、B2 `Inner` だけ v2 で `Incremental`、B3 変更なしで `Incremental`（Scene を開かない）、B3o B3 の後に `SShared1` を開いて root の名前を変えた未保存の状態で `Incremental`、B4 `Inner` を v1 に戻して `Incremental`、B4b `Shared` と `Model` を v2 にして `Incremental`、B5 全て v2 で `Full`、B6 `Outer` だけ v1 に戻した source から逆引きした root を上書きとして build、B5' `CleanBuildCache()` の後に B5 と同じ source で `Full`。prefab の版は子の位置の float 列、model の版は版だけが持つ group の名前（`.obj` を `g` の行で分けると、子の GameObject がその名前で Scene に焼き込まれる。`o` の行で分けると importer が名前を捨てて子が `default` 1 つになる）を、出力の `.cf` で探して読んだ。

- **入れ子・共有・variant・model の編集が入った:** 9 回とも、出力の各 Scene はその Scene が焼き込む prefab・model の、その回の手元の版の識別値だけを持ち、他の版の識別値を持たなかった。B2 で `SOuter` が (`Inner` v2, `Outer` v1) になった（6000.6.0f1 で印なしに v1 のままだった経路）。B4b で `SShared1`・`SShared2`・`SVariant` が `Shared` v2、`SModel` が `Model` v2 になった。`SPlain` はどの識別値も持たなかった。
- **上書きにも入った:** B6 の逆引きの root は `SOuter` だけで、上書きの `SOuter` は (`Inner` v2, `Outer` v1) の列を持ち、file の sha256 は B2 の `SOuter` と一致した。
- **差分 build の再利用が残った:** `BuildContentTEP.json` の `BuildPipeline::WriteSerializedFile` の event で、B2 は Scene のうち `SOuter` だけを、B4b は `SShared1`・`SShared2`・`SVariant`・`SModel` の 4 つだけを書き、B3 は Scene を 1 つも書かなかった。B4 は Scene を書かず、各 Scene の file の sha256 は B1 と一致した。数え方の対象外だが、B3o・B6 も Scene を書かず、B5（`Full`）は `SOuter` だけを書いた（`Full` でも workspace の外の build cache は再利用される）。
- **clean な build と同じ:** B5 と B5' の各 Scene の file は同じ sha256 だった（Scene 以外の file の差は「build をまたぐ同じ file」のとおりで、判定に使っていない）。
- **source を書かなかった:** 9 回とも、`coordinator.Build` が戻った直後に `Assets/` と `ProjectSettings/` の全 file が build の前と同じ sha256 で、fixture の各 Scene の file と `.meta` の更新時刻は変わらず、生成 folder は残らなかった。`Library/OneStarMaker/ScenePrefabStamp/` は run の始めと同じ状態で、どの出力にも `osm-prefab-stamp-` は無かった。
- **開いている未保存の Scene（batch）:** B3o の build は成功し、`SShared1` の file と `.meta` は build の前と同じ sha256、build の後も開かれたまま `isDirty` で変更が残り、出力の `SShared1` は変えた名前を持たなかった（disk の版を焼き込む）。対話の Editor（batch でない）での実 build は確かめていない。
- **編集の帰属:** 各回で書いた asset の file の sha256 は harness が書いたバイトと一致し、その asset の `GetAssetDependencyHash` は直前の回と違い、書いていない file の sha256 は変わらなかった。
- **失敗経路（EditMode test、build の呼び出しを差し替えて）:** 開いて未保存の変更を持つ Scene の `.meta` を読み取り専用にした時、`userData` が空でない `.meta` の時も build は成功し、Scene の file と `.meta` は変わらず、未保存の変更は残った。build の失敗と例外では build が失敗し、生成 folder は残らず、source は変わらなかった。
- **別に観察したこと:** 同じ PC の別の回で、coordinator が staging の directory を final へ移す `Directory.Move` が Windows の access denied で失敗したことがある（harness の 1 回と、全 EditMode 回帰の既存の統合 test 2 件。同じ test を実行し直すと通った）。印の撤去と無関係な coordinator の publish の失敗である。後の調査（2026-11-23）で、変更の通知を受けて staging の中の file を 1 つずつ開いて閉じる監視（Unity Hub、repo の root を監視する desktop app）の open と移動が重なると、中の file を開いた handle があるか直前に閉じた後に、同じ volume の directory の移動が access denied になると分かった（Unity を起動しない pwsh の再現でも出て、監視の外では 0）。直前に閉じた後の失敗で参照を持っていたものは見ていない。S5-0（PR #210）で、coordinator と publisher の移動を一時的な lock の失敗に限って短い上限で移し直すようにし、Unity Hub が動いたままの全 EditMode 回帰が 1 回の run で failed 0 になった（再試行は 3 回効き、どれも 2 回目で通った）。
- **測っていないもの（結果を変えうる）:** Player の build、別の PC・`Library`・CI の agent をまたぐ cache、6000.6.3f1 より前の Unity で build したことのある `Library`（印の無い `.meta` を鍵にした古い Scene cache を持つことがあり、印を外すとその鍵に戻る。当たると build は成功したまま古い Scene を出す。回復はその `Library` で `CleanBuildCache()` を 1 回）、override を持つ instance・unpack した prefab・2 段以上の入れ子、model の Transform の編集、実データ（SampleGame）、対話の Editor での実 build、印が残った `.meta` の実環境での戻し。
- **測り直し:** harness は製品に残さず、git の commit `16dbc387` の `unity/Assets/OneStarMaker/Tests/Editor/Spikes/NoStamp/` にある（PR #199）。その commit を別の worktree に取り出し、Editor を閉じ、active build target を StandaloneWindows64 の Player にして、次の 2 つを順に別々の Unity process で実行する。record は `TestResults/nst/<run id>/` に書かれ、第 2 process が record と写した build の履歴から判定の行（`ac`、`model-identifier`）を計算し直す。B5' の `CleanBuildCache()` は、その PC の `Library` の build cache を全て捨てる。process の自然終了を待たず、XML と record の終了行で完了を読む（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）。

```bash
pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Editor.Spikes.NoStamp.NoStampBuildProcess.Build
```

```bash
pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Editor.Spikes.NoStamp.NoStampVerdictProcess.Verdict
```

## 同じ `Library` での再 build の所要

同じ `Library` のまま、製品の publish と同じ条件で build を繰り返した時の所要を測った（2026-11-12〜13、各番 1 回ずつ）。条件: root の集合ごとに固定の出力先を毎回空にしてから書く、`name` と root asset は毎回新規、`Uncompressed`、1 build = 1 つの Unity process（batch）。所要は `BuildPipeline.BuildContentDirectory` の呼び出しだけで、Unity の起動と import を含まない。製品の `BuildContentCoordinator` は通していない。fixture は合成で、1024×1024 の読めない texture 300 枚、それを持つ URP `Lit` の material 300、Scene 100（各 Scene が material 20 を直接参照）。root の集合は X（Scene 0〜59）と Y（Scene 40〜99）で、出力はどちらも 660 file・約 142 MB。

| 番 | 操作 | 所要（秒） | 番 0 比 |
|---|---|---:|---:|
| 0 | X、`CleanBuildCache` | 336 | 100% |
| 1 | X、変更なし | 158 | 47% |
| 2 | X、texture 1 枚（Scene 4 つが参照）を変更 | 57 | 17% |
| 3 | Y、この `Library` で初回 | 250 | 74% |
| 4 | X、Y を挟んだ後 | 82 | 24% |
| 5 | Y、変更なし | 48 | 14% |
| 6 | X、`CleanBuildCache` | 437 | 130% |

- **変更の無い再 build は cache なしの build より短いが、0 にはならない。** 48〜158 秒（番 0 の 14〜47%）で、ばらつきが大きい。
- **別の root の集合を挟んでも、短さは失われなかった**（番 4・番 5）。
- **root の集合をまたいだ共有による短縮は小さかった。** 番 3 の出力は 308 file・68,062,048 bytes（bytes で 48%）が X の出力と同じ sha256 だが、所要は 74% だった。
- **texture 1 枚の変更で変わった file は 5 つ、799,353 bytes。** 変更の無い番 5 でも 3 file・98,038 bytes が変わる（毎回新しい identity の root と manifest の分と読める）ので、texture の分は 2 file・約 0.7 MB と読める。
- **読み方の限界:** `CleanBuildCache` の build 自体が 336 秒と 437 秒で 3 割違い、1 割単位の差は読めない。番 0 と番 1 の間は約 7 時間空いており、番 1 が他の変更なしの番より長い理由は切り分けていない。番 1 の出力と番 0 の出力の file の比較は取っていない。所要が短いことは「作り直していない」ことの証明ではない（時間から仕組みは読めない）。この PC・合成 fixture の範囲の数値で、実 project の絶対時間、別の PC、CI の agent をまたぐ cache は言えない。全ての番で、結果を書いた後に Unity を強制終了した（[Harness README](../../tools/Harness/README.md) の既知の native 終了 stall を待たないため）。
- **測り直し:** harness は git に残していない。上の条件と fixture で、EditMode の `[Explicit]` の test 1 件を 1 番として `pwsh tools/run-tests.ps1 -Filter <test の完全名>` で順に実行し、呼び出しの前後を stopwatch で測り、出力の file の sha256 を番ごとに控える。番 0 が 60 秒に満たない fixture では差が固定費に埋もれる。build 中に Burst の Error log が出ることがあり、test の枠組みに失敗と数えさせない設定が要る。

## 6000.6.9f1 での上書きと登録の測り直し

2026-11-18、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、Enter Play Mode は Domain Reload 無効で、上の 2 節の harness（下の「測り直し」）を git の commit から取り出して、各 filter を別々の Unity process で 1 回ずつ実行した（上書きの登録は 7 process、同じ file の登録は 3 process）。製品の code は変えていない。

- **上書きの登録:** record の観測の行は 5 つの観測の process で同じ値になり、6000.6.0f1 の節と全て一致した（登録の順が base → 上書きなら、どちらの root の id でも上書きの版。逆の順なら base の版。class は全て正しく Missing は 0。実体の数、寿命の 5 つの checkpoint での破損 0、build の出力で id が同じで中身が違う file が 3 つ）。Error / Exception の log は 0 件（build の段に Pipeline の設定の Warning が 2 件）。harness の `verdict` の行は `UNDECIDED` で、理由は下の「測り直し」が予告する補助の判定 code の既知の誤り（対照の順の class を上書きの版が出る前提で読む）。観測の値は上のとおり変わっていない。
- **同じ file を持つ 2 つの directory の登録:** harness の判定は `GO` で、答えは 6000.6.0f1 の節と全て一致した（`Loadable` からは実体 1、Scene の直接参照からは 2 つずつ、後から登録した側の解除が先に登録した側から `Loadable` で載せた物を Error なしに壊す）。第 1 process は XML と record の終了行を書いた後に終わらなかった（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）ので、その process だけを強制終了し、答えは XML と record で読んだ。
- **移動した Scene:** 製品の coordinator で Scene 2 つの目的を `Full` build した後、`AssetDatabase.MoveAsset` で 1 つを下の folder へ移し、中の物の名前を変えて保存し、移動後の path を編集の集合にして製品の逆引きと上書きの build を行った。逆引きは移した Scene だけを選び、上書きの build は成功した。`LoadableSceneIdEditorUtility.CreateLoadableSceneId` の値は移動の前後で同じで、Scene の GUID と同じ文字列だった。base と上書きの root のその Scene の entry の id も等しく、base → 上書きの順に登録するとどちらの entry から読んでも上書きの版が載った。製品の登録の口（S3-2）の実機の test でも、移した Scene の base と上書きの root の id は等しかった。rename は測っていない。
- **native の登録と Play の終わり:** Play の中で native に 2 つ登録し、解除せずに Play を終えると、一覧（`ContentLoadManager.GetContentDirectories`）に 2 件残った。Domain Reload 無効でも有効でも同じだった。続けて script の reload（`EditorUtility.RequestScriptReload`）を起こすと、reload の後の一覧は 0 件だった。Domain Reload 有効では、domain reload は Play に入る時に起き、Play を終える時には起きなかった。残った 2 件は、一覧から取った handle の `UnregisterContentDirectory` で解除できた。

測っていないもの（結果を変えうる）: Scene の rename、Scene 以外の asset の移動。別の PC・`Library`。Player は、上書きの登録の主の順（base → 上書き）だけを下の「Windows の Player での上書きの登録（6000.6.9f1）」で測り、同じ file の登録と逆の順は測っていない。Play に入る時の domain reload と Play の中の compile の reload が、解除しない登録と OS の file handle を消すかは、下の「登録の寿命（Editor、6000.6.9f1）」で測った。

## 部分 checkout の上書き（6000.6.9f1）

担当外の source の一部が手元に無い checkout で、製品の build 経路の上書きを作って base に重ねた（2026-11-21〜22、S3-4a、PR #202、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、Enter Play Mode は Domain Reload 無効）。fixture は合成 1 つで、Scene `A`（Full と Whitebox の 2 表現。Whitebox の Scene を以下 `AWhitebox`）と Scene `B` が texture `T` を Light の cookie として直接参照し、Scene `C` が material `M`（texture `U`）を使う。base は宣言の選ぶ `A`（Full）・`B`・`C` を `Full` で build・publish・install した。file を退かす時は `.meta` と一緒に `Assets` の外へ移して `AssetDatabase.Refresh` した。最初の観測は対象を限定した Editor 操作で取り、同じ答えを、製品の上書きの計画を通す test（下の「測り直し」）の判定の run で確かめた。

- **root の Scene の file が無い project の build:** `B` と `AWhitebox` を退かした project で、`A` だけの上書きを製品の coordinator で build でき、成功した。下の clean な checkout でも成功した。
- **上書きに入らなかった root の直接参照:** base と `A` だけの上書き（`T` を編集後の色）を base → 上書きの順に登録した Play で、`A` は上書きから載って（record は上書き）cookie の pixel は編集後の色、`B` は base から載って（record は base）cookie の pixel は base の build の時の色、`C` は base だった。上の「Scene の直接参照」と同じく、Scene の直接参照は Scene のある directory の中で解決されたと読める。
- **依存の file だけが無い時の `GetDependencies`:** `M` だけを退かすと、`AssetDatabase.GetDependencies(C, true)` は `C` 自身だけを返し、`M` の path も、`M` からしか届かない `U` も返さなかった。materialize は欠けを見つけず、手元の閉包が小さく見えるだけだった。依存の欠けを見分けるには、base の build の時点の閉包（publish の `sourceClosure`）の asset が手元で解決するかを見る必要がある。その記録の無い base では、依存の file だけが欠けた root は見分けられない。
- **退かしている間の AssetDatabase:** 退かしている間も、一度 import した `Library` の `AssetDatabase.GUIDToAssetPath` と `AssetPathToGUID` は、消えた asset の GUID と path の対応を返し続けた。手元で解決するかは file の有無で決める必要がある。materialize では、この状態の root は `UnresolvedRootGuid` ではなく `MissingRootAsset`（欠けを許す口では `RootFileMissing`）の欠けになる。退かして戻した `B`・`AWhitebox`・`M` の GUID と、`C` の依存は元のままだった。
- **一度も import していない `Library`（clean な checkout）:** 新しい worktree（`Library` の無い checkout）に、`B` と `AWhitebox` を除く fixture の file を `.meta` ごと写してから初めて import した。`B` と `AWhitebox` の GUID は `GUIDToAssetPath` が空を返し、写した file の GUID は元の checkout と同じだった。元の checkout が build・publish した base を install し、この checkout で計画すると、`T` が base と同じ内容なら上書き不要（作り直せない root も無い）、`T` を変えると `A` が上書き、`B` が作り直せない root になり、`A` だけの上書きを build でき、Play で `A` は手元の色、`B` は base の色だった。Unity の API で作った Scene の file は object の id が毎回変わって同じ内容を 2 回作れないので、2 つの checkout で同じ bytes と GUID にするには file を写す。

測っていないもの（結果を変えうる）: Player、別の PC の base（2 つの checkout は同じ PC）、実データ（SampleGame）、Domain Reload 有効の Play、上書きにある id の物を base の root から id で引いた時の版（上の節で上書きの版）、prefab や material を挟んだ参照の Play での版（`T` は Scene から直接参照した。`U` の編集は build までで Play では見ていない）、作り直せない root がどれくらいの頻度で生じるか。

測り直し: 1 つの checkout で file を退かす回は `unity/Assets/SampleGame/Tests/Editor/Build/OverlayFromLocalEditsIntegrationTests.cs` で、全 EditMode 回帰に入る（Content Directory の build を 5 回伴う）。clean な checkout の答えは同じ folder の `OverlayFromLocalEditsR8Tests` の `[Explicit]` の 2 つの test を、同じ head の 2 つの checkout で順に名前の filter で選んで走らせる（手順は test の class の comment）。後半の test は、初回の import を含む Unity process が XML を書いた後に終わらないことがある（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）ので、XML で読む。

## Editor の Play の入口からの上書き（6000.6.9f1）

SampleGame の実 Editor で、Play の入口の経路 Built + local edits（[18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「宣言からの Play 経路」）を作る前と判定の時に、開いている Editor を `eval` で操作して確かめた（2026-11-22、S3-4b、PR #203、Unity 6000.6.9f1、1 台の PC、Active Build Target は StandaloneWindows64 の Player、各 1 回）。

- **複製の保存が書く物:** `Title` を開き、`Title` が参照する asset 1 つと参照しない material 1 つを Dirty にして `EditorSceneManager.SaveScene(scene, 複製の path, saveAsCopy: true)` を呼ぶと、2 つとも Dirty が倒れ、値を変えた material の file が書き換わった。Scene の保存の hook を止めても同じで、書いているのは `SaveScene` 自身である。`Assets/` の下の Dirty の object を `Resources.FindObjectsOfTypeAll` と `EditorUtility.IsPersistent`・`IsDirty` で挙げ、`EditorUtility.ClearDirty` で印を外してから複製し、`SetDirty` で戻すと、file は 2 つとも変わらず、Dirty と memory の値は残った。この挙げ方は 2 つの asset を過不足なく返した（`Assets/` の外では built-in と package の object が数百件 Dirty と出るので、path で絞る）。挙げる所要は、約 15,000 件の object から数 ms だった。
- **複製の保存と Scene の保存の hook:** 複製の準備（`PlaySnapshotSession.Prepare`）の中で、`EditorSceneManager.sceneSaved` が元の Scene（`Title` の元の path）と開始 Scene について発火した。`sceneSaved` を購読する hook（OSM の `SceneVolumeSaveHook`）は、複製の保存のたびに走る。体積の変わらない編集では source に差分は出なかった。
- **対話の Editor での build と開いている Scene:** `Title` の root の名前を変えて Dirty にし、複製を準備したまま、Play の外の main thread の同期呼び出し（`eval`）から製品の Content Directory の build（上書きでない `Incremental`）を起こした。前後で開いている Scene の path・Dirty（真のまま）・root の数・変えた名前は同じで、build の間に `sceneSaved`・`sceneOpened` は 0 回、保存を求める dialog は出なかった。判定の上書きの build の前後でも、`Title` の path と Dirty は同じだった。
- **複製の置き場と build:** 上の build の間、複製の置き場（`Assets/OsmPlaySnapshot/<session>/`）の file の SHA-256 は前後で同じで、preflight の閉包に置き場の path は無かった。
- **`Refresh` の直後:** `Assets/` の下に text file を書いて `AssetDatabase.Refresh()` を呼んだ直後、`EditorApplication.isCompiling`・`isUpdating` は偽で、同じ呼び出しのまま `AssetPathToGUID` と `GetDependencies` が引けた（`LoadAssetAtPath<TextAsset>` は null を返した）。script の追加は試していない。
- **script だけで変えた URP の material:** URP の `Lit` の material の `_BaseColor` だけを `Material.SetColor` で変えて `SetDirty` し、`AssetDatabase.SaveAssets()` で保存すると、Dirty は倒れたが file の `_Color` は古い値のままで、続く `Refresh()` の再 import で Dirty が真に戻った。もう一度保存すると `_Color` が `_BaseColor` に揃った値で書かれ、以後は Dirty に戻らなかった。shader の custom editor（`LitShader`）の `ValidateMaterial` を通してから保存すると（Inspector の編集と同じ）、1 回の保存でその最終の形になった。揃える処理は URP の `BaseShaderGUI.SetMaterialKeywords` にある。保存の時に URP は `_ScreenSpaceReflections*` の 2 行も同じ file に足した。
- **Domain Reload 有効の Play と登録:** Reload Domain を有効にして、製品の directory の Play → 停止 → Play を行うと、停止の後の Edit mode で `ContentLoadManager.GetContentDirectories()` は 0 件（製品が Play の終わりに解除した）、2 回目の Play の中で 1 件で、登録と lease の取り直しが成功した。base → 上書きの 2 層でも、上書きの Play → 停止 → 上書きの Play で 2 回とも登録が成功し、2 回目は前回の上書きを再利用した。製品が解除しなかった native の登録を Play に入る時の reload が消すかは、ここでは測っておらず、下の「登録の寿命（Editor、6000.6.9f1）」で測った（消えた）。
- **SampleGame の部分 checkout:** 開いていない Scene の 1 つ（`Spring_Cell_1_5`）を `.meta` と一緒に `Assets` の外へ退かして `Refresh()` すると、Addressables の group の asset（`Default Local Group.asset`）が Dirty になり、次の保存で書かれた。その Scene と、手元にある別の Scene の両方が直接参照する material を編集して上書きの Play に入ると、手元の Scene は上書きから手元の値で、退かした Scene は base から base の build の時の値で載った（上の「部分 checkout の上書き」と同じ答えを、実データの 1 例で見た）。

測っていないもの（結果を変えうる）: Player、別の PC・`Library` の base、script の追加の後の `Refresh`、列挙に掛からない Dirty（Undo の履歴、sub-asset、Dirty の Scene、prefab の編集中、import の設定（`.meta`）の未適用の変更）、Play の間の script の compile。

## Windows の Player での上書きの登録（6000.6.9f1）

上の「同じ id で中身の違う file を持つ 2 つの directory の登録（上書き）」の主の順（base → 上書き）を、Editor の Play ではなく Windows の Player で測った（2026-11-23、S4-0、PR #209、Unity 6000.6.9f1）。fixture は上の節と同じ形の合成 1 つ（v1 の base、`SceneEdit` と `EditedTex` だけを v2 で build した上書き、base だけ・上書きだけ・両方が使う 3 つの probe の `MonoBehaviour`）。base・Player・上書きを同じ `Library` で、この順に build した。Player は IL2CPP、managed stripping High、development build でない、Scene は runner の 1 つだけ、Addressables は Player と一緒に build しない（製品の BS4 の Player と同じ値）で、`BuildPlayerOptions.previousBuildReportDirectories` に base の build report を渡した。Player は `-batchmode`（`-nographics` なし。graphics の device は `Direct3D11`）で起動し、Player の中の runner が Unity の公開 API（`ContentLoadManager`）で 2 つの directory を登録して load した。製品の登録の口と検証（publish → install → receipt）は通しておらず、base は「build の時に棚卸しした directory と、Player が登録する directory が digest で同じ bytes」と照合した directory である。製品の起動は Player に設定が無く `BeforeSceneLoad` で失敗し、常駐の service は無い状態だった。round（登録・観測・解除の 1 組）は Player の process 1 つにつき 1 つで、6 種の round を 3 回ずつ、18 の process で走らせた。比べる相手は上の節と「6000.6.9f1 での上書きと登録の測り直し」の Editor の実測で、Editor の実測は `-nographics` で製品の起動が成功した状態なので、host・graphics の device の有無・製品の起動の状態の 3 つが一緒に変わっている。

- **base だけ・上書きだけの登録:** base だけの Player では `SceneEdit` は v1、`EditedTex` の pixel は v1、Scene と prefab の component の列は期待どおりで Missing は 0、各物の実体は 1 つだった。同じ操作の列の寿命（Scene の unload と load し直し、`UnloadUnusedAssets`、解除）も壊れなかった。上書きだけの Player では `SceneEdit` と `EditedTex` は v2 だった。
- **読まれる側:** 2 つの root の `SceneEdit` の id と `EditedTex` の `LoadableObjectId` は等しく、base の root の id から要求しても上書きの root の id から要求しても v2 が出た。`EditedTex` はどちらから load しても同じ `EntityId` だった（Editor と同じ）。
- **class:** base だけにある Scene、上書きの Scene、base の root から `Loadable` で load した prefab の component は、位置ごとに正しい class と値で Missing は 0 だった。base だけにある Scene の Renderer が直接参照する material の `mainTexture` は v1 のままだった（Editor と同じ）。
- **実体の数:** 共通の texture・material・shader と編集した texture・material は 2 つずつ、base だけの prefab と texture は 1 つずつで、参照をたどった `EntityId` の集合と `FindObjectsOfTypeAll` の列挙の集合が全ての物で一致した（Editor と同じ数）。
- **寿命:** 保持した物は、Scene の unload と load し直しの全ての確認点で load 直後と同じだった。load し直した `SceneEdit` は v2 だった。最後に上書き → base の順で解除し、登録は 0 件になった。登録から解除までの round の段の Unity の Error・Exception の log は 0 件だった。
- **process の間:** 6 種の round のどれも、3 つの process の観測が一致した（差は `FindObjectsOfTypeAll` の列挙の並びの順だけで、集合と数は同じ）。
- **上書きだけが使う script の型:** base の build report を渡して build した Player に、base が使わない `ProbeOverlayOnly` も残っていた（base が使う型と同じ assembly にある `MonoBehaviour`）。上の class の答えは、型が Player にあった状態での観測で、別の assembly や組み込みの型の場合には広げない。
- **Addressables の data の無い Player の製品の起動:** 設定の JSON の Addressables 経由の同期 load が、`RuntimeData is null` の Error の後、data の欠落の失敗を返す途中で `ResourceManager+CompletedOperation<TextAsset>` の既定の constructor が strip されていて `MissingMethodException` になった（IL2CPP・High）。
- **test の中の Player の build と Project Auditor:** EditMode の test から `BuildPipeline.BuildPlayer`（IL2CPP）を `run-tests.ps1` の batch で完走できた（約 6 分）。test の後に同じ Unity の中で Project Auditor package の post-build 監査が走り、assembly ごとに compile し直して `SampleGame.InGame`・`SampleGame.OutGame` で `error CS8773` を出したので、XML の書き出しが約 6 分遅れ、`run-tests.ps1` の `step.json` が `failed`（compile error の検出）になった。XML は `Passed` で、Player の build は成功していた。
- **終わり:** 18 の Player は全て自分で終了した（exit 0、各 3 秒前後）。Player の log の 5 つに、終了処理の直前に stack を持たない native の行 `Curl error 42: Callback aborted` が 1 行あった（base だけの round にも出た）。

測っていないもの（結果を変えうる）: 他の Player の構成（Mono、他の stripping の水準、development build、窓を出した通常の起動、`-nographics`）、登録の順が上書き → base の時、別の PC・`Library` で build した base、製品の登録の口と検証済みの base、実データ（SampleGame）、Player を build した後に足した script や base が使わない組み込みの型・module を上書きが使う時、script の code・field の変更、Android・iOS、GPU 側の資源の重複、上の節の「測っていないもの」の残り。このうち別の `Library` の base、script の field の変更、製品の登録の口と検証済みの base、実データは、下の「別の `Library` の上書きと script の field の差（Player、6000.6.9f1）」と「遊べる Player に製品の口で上書きを重ねる（6000.6.9f1）」で、それぞれの範囲で測った。

## UICommon を Player の build から外した時の strip（6000.6.9f1）

SampleGame の遊べる Player（[Architecture §04](../../unity/Assets/Docs/Architecture/04-app-startup.md) §4.6「起動の構成」）で、UICommon の Scene と SceneResourceMap・`SceneResource` を、その写しも含めて Player の build から外し、起動の時に同梱の content から読んだ（2026-11-24、S4-1a、PR #213、Unity 6000.6.9f1）。Player は IL2CPP、managed stripping High、development build でない、Player の Scene は root の GameObject が 0 の開始 Scene 1 つだけで、`BuildPlayerOptions.previousBuildReportDirectories` に content（`spring-full`）の build report を渡した。`SampleGame/DependOnAll/link.xml` は変えていない（`UnityEngine.UIElementsModule` の `UnityEngine.UIElements.*` を全て残す）。build report の検査で、map が参照する 457 件の `SceneResource` の GUID、元の UICommon の Scene と map、mutation の root の下の物は、どれも packed assets に無かった。1 台の PC の 1 run で、窓を出した起動（`-screen-fullscreen 0 -screen-width 1280 -screen-height 720`）で観測した。

- **content から読んだ UICommon の型:** UICommon の Scene の component（`UICommon`（`OneStarMaker.Runtime`）、native の `PanelRenderer`、`EventSystem`、`InputSystemUIInputModule`）は欠けず、panel は ready になり、Title が安定した。desktop の操作で「スタート」を click すると、入力が届いて Home を経て InGame の `Player ready at Cell stream spawn` まで進んだ。`EventSystem` と `InputSystemUIInputModule` は Framework の code（`BootstrapUiCommonLoader.EnsureEventSystem` の `AddComponent`）も参照するので、どれが型を Player に残したかは分けていない。
- **content から読んだ map の参照:** content の SceneResourceMap の `SceneResource` の参照は Player で解け、Title・Home・InGame の Scene を読めた（写しの参照の書き換えは無い）。
- **strip の行:** 成功の起動の Player の log に `MissingMethodException`、`is missing`、`Could not produce class` は無く、`stripped` は committed の URP 設定が意図して落とす後処理の shader（`Shader 'Hidden/Universal Render Pipeline/…' is not supported or has been stripped from the build`）の行だけだった。game の log の Error 以上の行は 0 件。
- **空の開始 Scene:** root の GameObject が 0 の Scene 1 つだけの Player は起動し、`BeforeSceneLoad` で開始 Scene の名前を読めた。開始 Scene の GUID を持つ pack は 1 つだった。
- **test の中の Player の build:** 上の「test の中の Player の build と Project Auditor」と同じく `run-tests.ps1` の `step.json` は `failed`（`error CS8773` 57 行）で、XML は `Passed`、Player の build は成功していた。

測っていないもの（結果を変えうる）: 他の Player の構成（Mono、他の stripping の水準、development build、`-nographics`、`-batchmode`）、`spring-full` 以外の content、InGame の先の操作（移動、streaming の Cell の出入り、VFX、Spring 以外の Season）で初めて使う型、`link.xml` の UI Toolkit の指定を外した時、installed の pair から起動した時、Android・iOS。

## 別の `Library` の上書きと script の field の差（Player、6000.6.9f1）

上の「Windows の Player での上書きの登録（6000.6.9f1）」の harness（commit `b101b382`）を、同じ PC の 2 つの worktree X・Y（それぞれの `Library`）に取り出して測った（2026-11-23〜24、S4-2 の Phase A の gate、Unity 6000.6.9f1）。X で base と Player（IL2CPP・managed stripping High・development build でない）を build し、run の root を Y へ写し、Y の `Library` で fixture を v1 → v2 にして上書きだけを build し直して X の上書きと置き換え、Y で第 2 process（6 種の round を 3 回ずつ）を通した。harness に足した差分（Y で上書きだけを build し直す `[Explicit]` の test と、field の形に値を書く fixture の変更）は git に入れていない。

- **別の `Library` の base:** 答えは上の節と同じだった。両方の root の id から v2、class は正しく Missing は 0、実体の数は共通物 2 つずつ・base だけの物 1 つずつ、寿命は壊れず、18 の Player の process は全て自分で exit 0 で終わった。2 つの `Library` の間で、script の file と編集した 2 物の id は等しく bytes は違い、共通の texture・material・shader の file は名前と bytes まで同じだった。
- **型の集合の材料:** content の build ごとに Unity が `Library/BuildHistory/<build>/ScriptsOnlyCache.yaml` を書き、`usedScripts`（assembly ごとの script の class の完全名）と `nativeClasses`（engine の class ID の int32 little-endian の 16 進の列）を持つ。Unity を開かずに text で読め、base に無い script の class を class の粒度で見分けられた。Player の build 自身の保持の集合は binary の `.buildreport`（`strippingInfo`）にあり、読んでいない。`spring-full` の base の `nativeClasses` は 37 個で、`AudioSource`（82）・`ParticleSystem`（198）・`SpriteRenderer`（212）を含まない。
- **script の field の差:** Y で、base と上書きの両方が使う `MonoBehaviour`（field は `_tag`（string）と `_value`（int））を 4 通りに変えて上書きだけを build し直し、X の Player（build の時の script のまま）で第 2 process を通した。4 通りとも 18 の process は全て exit 0、Missing の component は 0、Player の log の Error・Exception の行は増えなかった。Player が上書きの版から読んだ値は、field を足す → 既存の 2 field は上書きの値で、足した field は無視された。field を消す（`_value`）→ `_tag` は上書きの値、`_value` は 0。型を変える（`_value` を string に、float に）→ `_tag` は上書きの値、`_value` は 0（float の値は変換されない）。足した variant の上書きの file に足した field の名前が入っていた（type tree が変わった）。

測っていないもの（結果を変えうる）: 入れ子の `[Serializable]` の型、配列、`[SerializeReference]`、field の改名、別の PC で build した base、上の節の「測っていないもの」の残り。

## 遊べる Player に製品の口で上書きを重ねる（6000.6.9f1）

SampleGame の遊べる Player に、Editor の menu `OneStarMaker/Content/Play Playable Player With Local Edits`（[Architecture §18](../../unity/Assets/Docs/Architecture/18-asset-description.md)「宣言からの Play 経路」）と同じ製品の口で上書きを重ねて起動した（2026-11-25、S4-2 の判定、PR #212、Unity 6000.6.9f1、1 台の PC の 1 run）。checkout X（新しい worktree）で遊べる Player と base（`spring-full`）を build し、Player と transport を checkout Y（別の worktree、別の `Library`）の `artifacts/playable/` の同じ path に写し、Y で transport を install して、Y の手元の編集から上書きを作った。Player は IL2CPP、managed stripping High、development build でない、窓を出した通常の起動（`-batchmode` なし）。判定の test は入口を製品の port で呼び、入口が返した process を観測した。

- **上書きの版が Player に出る:** Title の Scene が読む UXML の文字列、Title の Scene の file が持つ参照、UICommon の Scene が読む UXML、SceneResourceMap の `_generateHash` の編集が、どれも Player で上書きの版で出た（画像と log の `Bootstrap SceneResourceMap: source=content hash=<編集した値>`）。編集の無い起動と上書きの無い起動の map の行の `hash=` は base の値だった。「スタート」を押すと Home まで進み、窓を閉じて exit 0 で終わった。
- **要求時解決なしの層:** Player は要求時解決を配線しないが、content 入口の層の選び方と id による影で上書きの版が読まれた。
- **log の順:** `Content overlay registered: identity=<上書き> baseRevision=<Player の identity>` → `Content directory registered: … from=installed` → `Bootstrap UICommon: source=content` → `Bootstrap SceneResourceMap: source=content hash=…` → 初回 Scene の行。installed の pair から上書きなしで起動した時も、上書きの行が無いだけで同じ順だった（上の節の「測っていないもの」の installed の pair からの起動は、ここで成功した）。
- **拒否:** 上書きの directory の 1 file を書き換えて古い digest で起動、digest の key の欠け、digest の key だけ、別の identity の base を記録した上書き、installed の pair の無い起動（同梱の directory）は、どれも Player の log に理由の 1 行が出て exit 1 で終わり、Title も `Bootstrap UICommon:` の行も出なかった。動作確認の Player（`smoke`）に上書きの key を渡すと `before-scene-load` の失敗の receipt と exit 1。入口の照合を通った後・process を作る前に上書きの 1 file を書き換えると、Player が digest の不一致で exit 1 で終わった。
- **script の field を足す:** Title の Scene の view の script に field を足して値を入れた上書きでも、Player は build の時の script で起動し、Player の log と game の log の Error 以上の行は 0 だった（値は反映されない）。
- **同じ Player の folder の 2 つの process:** 上書きつきの Player A を開いたまま、編集を変えて入口をもう一度実行すると、新しい identity の上書きで Player B が同じ folder の exe から起動し、A の上書きの directory の file の一覧と hash は A の起動の時から変わらなかった（動いている Player は上書きの directory へ書かなかった）。A と B は閉じてどちらも exit 0。上書きなしで同じ folder の exe を 2 つ続けて起動した事前の測定（2026-11-24）では、2 つ目も初回 Scene まで進み、game の log は 2 つの process が同じ 1 file（`OneStarMakerLocal/Log/<日付>_000.log`）に書いて、132 行のうち 2 行が JSON として読めない行（行の混ざり）になった。Player の log は `-logFile` で process ごとに分かれる。
- **Player の build と `ProjectSettings` の保存:** 遊べる Player の build の途中で、disk の `ProjectSettings/ProjectSettings.asset` が project の mutation の値（Standalone の scripting backend、managed stripping、`preloadedAssets` に足された asset）で保存され、mutation の戻しはメモリの上だけだったので、disk は Unity の終了まで mutation の値のままで、終了の時に元の bytes へ戻った（build の間に disk の file を 0.5 秒ごとに読んで確かめた）。このため build を返した同じ Editor では Player の入力の指紋が `player-compat.json` と食い違った。戻した設定を mutation の後始末で保存するようにした後は、build を返した同じ process と新しい process の両方で差分 0 件だった。
- **UICommon の UXML に足した label:** UICommon の Scene の `UISystemDocument.uxml` に足した label は、上書きで Player に届いても（`Bootstrap UICommon: source=content`）Title の画面に見えなかった。`UICommon.OnPanelReload` が UXML の子の後に UI の層ごとの全画面の container を足し、UI Toolkit は同じ panel の中を木の順に描くので、label は層の container の下になり、Title では Background 層の全画面の背景画像に隠れる。UICommon の root の子に、同じ UXML を sorting order の大きい PanelSettings で描く 2 つ目の PanelRenderer を足すと、その label は Title の UI と背景の上に見えた（2 つ目の panel が窓の入力を遮るかは測っていない）。
- **作り直せない root だけの計画:** base に閉包の記録がある時、root の Scene の file を手元から退かしただけでは計画は `NotRequired` になった（編集の検出は手元で GUID が解決しない asset を編集に数えないので、その root は影響なしになる）。`UnbuildableOnly` にするには、記録の閉包でその root に当たる asset を編集する必要がある。持ち主の root が全て Scene の root である text の asset（春の Cell の Scene 7 つが持つ lighting の asset）の末尾に改行を 1 つ足し、持ち主の Scene の file と `.meta` を全て退かすと、計画は `UnbuildableOnly`（作れる root 0 個、作り直せない root 7 個、理由は全て `SourceAbsent`）になり、入口は作り直せない root の通知を出して base だけで起動した。
- **test の中の観測:** batch の EditMode の `[UnityTest]` が frame を譲る間に、`EditorApplication.update` に登録した製品の観測が進み、`last-attempt.json` の `startup` が `Pending` から `Observed`・`Failed` に変わった。
- **test の中の Player の build:** 上の「test の中の Player の build と Project Auditor」と同じく、Player を build する段の `run-tests.ps1` の `step.json` は `failed`（`error CS8773`）で、XML は `Passed` だった。

測っていないもの（結果を変えうる）: 別の PC で build した Player と base、Player に無い型を上書きが使う時、script の field を消す・型を変える時（製品の口では。harness の答えは上の節）、domain reload と Editor の再起動をまたぐ観測の読み直し、入口の停止の dialog の実窓、他の Player の構成（Mono、他の stripping の水準、development build、`-nographics`）、`spring-full` 以外の content、InGame の先の操作、Android・iOS。

## 遊べる Windows Player で単位に分けた revision を起動・取得する（6000.6.9f1）

2026-12-24 に SampleGame の `spring-full` を 1 台の Windows PC で測った（S4-5a、PR #305）。同じ checkout から、遊べる Player（`StandaloneWindows64-Player`、IL2CPP、Managed Stripping High、非 development）を build し、単位に分けた revision を別に publish した。単位起動には同梱の `content` directory を空にした Player の写しを使い、case ごとに新しい cache へ索引と bootstrap の組 `common`、`OutGameScene` だけを事前に入れた。

| 観測した経路 | ローカル実機の結果 |
|---|---|
| 単位の起動（AC5） | directory の取得元を指定し、`from=units` の登録、`wired=true provider=registered-content-units`、`Title` の初回 Scene（`stable=True`）の順を確認した。宣言の不一致の Warning は出ず、Title で 60 秒以上動作し、閉窓要求から 120 秒以内に exit 0 で終了した。終了後も cache は bootstrap の組だけだった。 |
| loopback HTTP での要求時の取得（AC6） | 「スタート」を 1 回押した後に `InGameScene` と `Season_Spring` の GET、検証、`kind=Request state=Succeeded`、各組の登録 1 回を観測した。終了後の cache で増えたのはその 2 単位で、再計算した manifest の SHA-256 は索引と一致した。`Player ready at Cell stream spawn` に到達し、game log の Error 以上と宣言の不一致の Warning は 0 件だった。 |
| 索引 digest と protected 設定の拒否（AC7・AC8） | 索引 digest の 1 文字を変えた起動は `register-content-directory` で拒否された。正しい索引 digest と protected 値の上書きを渡した起動は `BeforeSceneLoad` で単位用の拒否文を出し、`AfterSceneLoad` をスキップした。どちらも未登録のまま exit 1 で終了し、起動前後の cache の一覧は一致した。 |
| 破損応答（AC9） | loopback server が `InGameScene` の対象ファイルの先頭 1 byte を反転し、524,280 byte を配信した。Player のログは該当の要求を `integrity` で失敗と記録した。対象の組の `registerCalls=0`・`sectionMs=-`、終了後の cache に対象単位が無いこと、両 log に `Player ready` が無いことを確認した。 |
| 単位の key の無い起動（AC10） | 遊べる Player は同梱 directory から登録して Title へ進み、窓を閉じて exit 0 で終わった。smoke は同梱 directory を使い、完了の receipt（schema 2）を出して exit 0 で自発終了した。どちらも配線・単位供給の行は出なかった。 |

最初の AC6 は操作画面を取得できず、クリック待ちの期限に達した。Player の 47 ファイルと publish 済みの取得元の 281 ファイルを同一 bytes と照合して別 run へ写し、新しい cache と loopback server で AC6 の操作だけを取り直した。表の AC6 はこの補足 run の結果である。AC5 は directory を指定した bootstrap 起動の観測で、bootstrap 外の単位を directory から取得する実測は含まない。

通常版と、起動時の protected 値の照合を迂回する M2 の検出用 Player の `BuildPlayable` は、テスト XML の完成後に既知の Unity native 終了 stall が起き、対象 process を照合して停止した。通常版と M2 の単位の Publish は自然終了した。M2 は別に再 build・再 publish し、条件を揃えた protected 値の上書きで、拒否されるはずの起動が単位を登録して Title に進むことを観測した。Player の観測はローカルの暫定記録で、`BuildPlayable` の自然終了、正式な Artifact Storage の保存・取得、Workflow の receipt の確認は揃っていない。

限定 EditMode（AC1〜AC4）は自然終了し、183 件成功、失敗・skip・Inconclusive は 0 件。M1・M3〜M6 は名指しのテストで誤った実装を検出した。AC11 は差分に禁止 path が無く、Windows target の 3 定数が一致することを照合した。同じ実装 SHA の全 EditMode 回帰は、描画あり・空 filter で 1 回実行した。5,944 件中 5,880 件成功、明示実行専用のスキップ 64 件、失敗・Inconclusive は 0 件。Unity と runner は自然終了し、約 50 分で全回帰ゲートを通過した。

測定範囲は同一 PC・同一 checkout・上記 1 種の Player と宣言である。AC5・AC6・AC9 の要求と到達は S4-5a 時点の観測であり、初回 Scene 後の先読みとスタート時の全単位登録待ちを導入した後の観測は次節に記す。

## 遊べる Windows Player の先読みと入場待ち（6000.6.9f1）

2026-12-26、S4-5b（PR #343、実装 `a4640833`）の `c26c` で、1 台の Windows PC 上の SampleGame `spring-full` を観測した。同じ checkout から Windows Player（`StandaloneWindows64-Player`、IL2CPP、Managed Stripping High、非 development）と単位 revision を別々に作成した。単位起動は同梱 `content` が空の Player を使い、run ごとの cache に索引と bootstrap の 2 単位を事前取得した。残る 2 単位の取得元は loopback HTTP の模擬 server を使った。

| ケース | 観測 |
|---|---|
| 初回 Scene の後に先読み、スタートで入場 | 初回 Scene の観測から 1.57 秒で索引の 4 単位が cache に揃った。スタート 1 回で cache から残りを登録し、押下後の取得対象の HTTP 要求は 0 件だった。InGame へ到達し、閉窓後は exit 0。 |
| 取得元が応答を止める | 応答ヘッダー前と body 1 byte 後の停止・切断を別の接続で確認した。最初の押下から約 33 秒で失敗字幕を観測した。規則解除後に同じ Title で再び押すと取得・登録して InGame へ到達し、終了後の cache に 4 単位が揃った。 |
| 取得中の閉窓 | body 1 byte 後の停止中に閉窓し、要求から 1.08 秒で exit 0。cache には bootstrap と索引で停止対象より前にあった単位だけが残った。 |
| 単位 key のない起動 | 通常 Player は初回 Scene 後 60 秒以上動作してから閉窓で exit 0。smoke は完了の receipt（schema 2）を残し、3.62 秒で exit 0。 |

単位を取得・登録できない経路は停止した loopback HTTP で測った。Title の 120 秒の期限、取消、退場時の結果破棄は EditMode で確認した。別 PC からの取得、端末、単位の上書きと実データでの残り全単位の追加は後続の入力に残した。

## 遊べる Windows Player の起動成功と cache 回収（6000.6.9f1）

S4-5c（PR #388、実装 `b8362881`）を1台の Windows PC で観測した。SampleGame `spring-full` の2 revision と、Windows x64・IL2CPP・Managed Stripping High・非 development の Player を使用した。単位起動の Player は同梱 `content` を空にした写しで、cache をケースごとに隔離した。取得元は loopback HTTP か、同じ PC の配信 directory。

| ケース | 観測 |
|---|---|
| B の bootstrap が欠けた起動 | B は `InvalidConfiguration` を記録して exit 1。A の成功根と活動時刻は同一で、取得元停止後も A は Title に再到達した。正規取得後の B は Title に到達して成功根を更新し、別の持ち主の A を保った。 |
| 容量の圧力 | 記録済み上限 14,005,740 bytes、起動時の使用量 74,074,217 bytes。回収候補だけを削除し、根・別 process の read lease・生きた予約を保った。押下後の要求は `BudgetUnsatisfied` で登録0件。解除後に同じ版を登録して InGame へ到達した。 |
| 閉窓と強制終了の後の回復 | body が1 byte の時に中断した。閉窓は exit 0 で予約が消え、意図した強制終了では残った予約と staging を次の起動時の `Trim` が消した。どちらも次の起動で再取得・登録し、2回目の起動では同じ単位の本体 GET は0件で登録した。 |
| 同梱と smoke | 同梱は Title 到達後60秒以上動作し、閉窓で exit 0。smoke は完了 receipt を残して exit 0。両方の起動ログで単位 Player の保持・回収の記録は0件だった。 |

限定 EditMode は312件すべて成功。保存・回収の例外を独立に注入し、既存の Scene・session の継続と診断を確認した。製品の回復観測は上記の PC 内の取得、停止方法、単位の組に限る。

## 別の `Library` の base と手元の上書き（Editor、6000.6.9f1）

別の checkout で publish した base を取得元から取得し、手元の checkout の Editor の Play の入口の経路 Built + local edits（[Architecture §18](../../unity/Assets/Docs/Architecture/18-asset-description.md)「宣言からの Play 経路」）で上書きを重ねた（2026-11-27、S4-3a の判定、PR #214、Unity 6000.6.9f1、1 台の PC の 1 run）。checkout X と Y は同じ PC の 2 つの worktree（それぞれの `Library`）。X で batch が `spring-full` の base を publish し、Y の窓のある Editor の「Acquire content」で取得元 X から取得・install した（Y の base はこの revision）。Y に S4-2 の固定 patch（Title の Scene・Title の UXML・新しい UXML を変える）を当て、patch が触らない保存済みの `OutGameScene` を開いて、経路 Built + local edits で Play した。Play の中の記録は `eval` で `SceneDirector` の `GetContentLoadRecord` を読み、`Title` と `HpGauge` は Play の後に `AddScene` で 1 回ずつ要求した。

- **上書きの計画と登録:** record の上書きは `Built`、上書きに入れた root は 1 つ、作り直せない root は 0、上書きつきの登録の identity は計画と同じ（`overlayCheck=matched`）だった。
- **上書きの root（`Title`）:** load の記録は上書きの identity で、由来は `ContentOverlay`・受け入れ根拠は `RecordedBaseMatch` だった。画面の `pulse-button` の文字列は patch の UXML の token だった。
- **上書きに入らない root（`HpGauge`。`OutGameScene` の子で payload を持ち、patch が触らず開いてもいない）:** load の記録は取得した base の revision と digest で、由来は `ContentDirectory`・受け入れ根拠は `VerifiedDigest` だった。
- **開いた Scene（`OutGameScene`）:** Play の前の複製として載り、記録の由来は `EditorSnapshot`・受け入れ根拠は `OpenSceneSnapshot` だった。
- **Error:** 観測の前と後の record の Error と Exception は 0 だった。

答えは Player の答え（上の「別の `Library` の上書きと script の field の差（Player、6000.6.9f1）」）と同じく、別の `Library` の base に重ねても上書きの root は手元の版で、他の root は base の版で載った。

測っていないもの（結果を変えうる）: script の code・field の編集、作り直せない root のある計画、`spring-full` 以外の content、Reload Domain を有効にした Play。別の PC で build した base は下の「別の PC から LAN で取る（Editor、6000.6.9f1）」で同じ形の答えだった。

## load の後の登録（Editor、6000.6.9f1）

1 つ目の directory（以下 A）の Scene と asset を load して保持した後に、2 つ目の directory（以下 B）を登録した（2026-11-29、S4-4a、PR #220、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、Enter Play Mode は Domain Reload 無効、`run-tests.ps1` の batch（`-nographics`）、1 台の PC）。fixture は上の「同じ id で中身の違う file を持つ 2 つの directory の登録（上書き）」と同じ形の合成 1 つ（A は v1、B は `SceneEdit` と `EditedTex` を v2 で持つ。B にだけある Scene `SceneLate` を足した。3 つの probe の `MonoBehaviour`）で、A と B を同じ `Library` で build した。製品の登録の口と検証は通さず、製品の `UnityContentDirectoryBackend` と Unity の公開 API（`ContentLoadManager`）で登録・load・解除した。round（登録・観測・解除の 1 組）は Unity の process 1 つにつき 1 つで、5 種の round（A だけ、B だけ、load の前に A → B を登録する対照、後から B を足して終わりまで保持する、後から B を足して途中で外す）を 3 回ずつ、15 の process で走らせた。各観測は、その process の最初の Play の回である。

- **単独の基準と対照:** A だけでは `SceneEdit`・`EditedTex` は v1、B だけでは v2 だった。load の前に A → B を登録した対照は上の節と同じ答え（A の id から要求しても v2、`EditedTex` は A と B の id から同じ実体、A だけにある Scene の直接参照は v1）だった。
- **既載の物:** A を登録して `SceneKeep`・`SceneEdit`（v1）を load し、`EditedTex`・`SharedPrefab` を `Loadable` で保持した後に B を登録すると、保持した物は、B の登録の直後、B の後に新しく載せた後、Scene の unload と load し直しの後の確認点で、load の直後と同じだった（`== null`、pixel、material の参照、class の変化は無い）。
- **後の要求の版（後勝ち）:** B の登録の後は、A の root の id から要求しても B の root の id から要求しても、`EditedTex` と `SceneEdit` は v2 が出た。後から載った `EditedTex` は A と B のどちらの id からも同じ実体で、既に保持していた v1 の `EditedTex` とは別の実体だった（同じ Play に v1 と v2 が 1 つずつある）。v1 の Scene の copy を unload し、v2 の handle を離して `UnloadUnusedAssets` の後に A の id から load し直しても v2 だった。
- **class と参照:** B の登録の後に新しく載せた Scene（`SceneEdit` の v2 の copy、`SceneLate`）と prefab の component は、位置ごとに正しい class と値で Missing は 0 だった。material の参照は載った版（v2）の `EditedTex` に解決し、既載の v1 に解決した物は無かった。
- **実体の数:** B の後の load の後、共通の texture・material・shader と編集した texture・material は 2 つずつ、A だけの prefab と texture は 1 つずつだった（load の前に登録した対照と同じ数）。
- **途中で B を外した時:** B から載せた物を全て離してから B を解除すると、解除は例外なく終わり、登録の一覧は A だけになった。B の登録の前から保持していた A の物は無傷だったが、**B の登録の後に A の root の id から要求して保持していた `EditedTex`（v2 が出た物）は、B の解除の後に `== null` になった。** Error・Exception は無かった。その後に A の id から load し直すと `SceneEdit` と `EditedTex` は v1 で、`EditedTex` は既に保持していた v1 と同じ実体だった。
- **終わりの解除:** 全て離してから B → A の順に解除すると、登録は 0 件になった。
- **process の間:** 5 種の round のどれも、3 つの process の観測（版、既載と同じ実体か、class、数、壊れた物、操作の成否、Error の件数）が一致した。登録から解除までの Unity の Error・Exception の log は 0 件だった。
- **含意:** 要求に使った root の id は、載った実体の帰属も寿命も示さない。解除の成功や登録の一覧が正しく戻ったことも、既に保持している参照の安全を示さない。
- **仕組みの推測（実測ではない）:** 途中の解除で消えた物は、B の登録の後に A の id で要求して B の版が出た物で、B の file から読まれたと読むのが自然である。どの directory の file を読んだかを返す API は無く、確かめていない。

測っていないもの（結果を変えうる）: Player、Domain Reload 有効の Play、id も型も重ならない directory を後から足す時、後から足す directory が 2 つ以上、load の途中の登録、要求と操作の順を変えた時、別の PC・`Library` の base、製品の登録の口と検証済みの base、実データ（SampleGame）、cache の lease。Play に入る時の reload と Play の中の compile の reload の後に 1 層の登録が何を残すかは、下の「登録の寿命（Editor、6000.6.9f1）」で測った。

## 登録の寿命（Editor、6000.6.9f1）

製品の層の口（`ContentDirectoryLayers` と `ContentRevisionGate`）で 1 つの directory（以下 D）を登録して load し、解除しないまま次の 2 つの domain reload を起こして、何が残るかを測った（2026-11-30、S4-4c、PR #226、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、窓のある Editor、1 台の PC）。

- 主 1（Play に入る時の reload）: Reload Domain を有効にした Play 1 で D を登録して load し、物を離してから製品と同じ巻き戻しの保留（`DeferRollback`）を作って登録を残し、Play 2 に入る（その時に domain reload が起きる）。
- 主 2（Play の中の compile の reload）: Domain Reload 無効、Script Changes While Playing を Recompile And Continue Playing にした Play で、D を登録して texture を load し、token ごと残したまま script を書き換えて compile させる（Play を続けたまま domain reload が起きる）。

fixture は合成 1 つ（loose file、schema 2 の root、entry は texture 1 つ、上書きの無い 1 層）で、`run-tests.ps1` の batch の第 1 process が build した。round（登録・観測・解除の 1 組）は窓のある Editor の process 1 つにつき 1 つで、主 2 つと対照 3 つ（reload の起きない `Clean` と `KeepNoReload`、登録を持たずに Play の中の compile を起こす `CompileNoKeep`）を 3 回ずつ、15 の process で走らせた。観測は外の process からではなく Editor の中で、各観測点に native の一覧（`ContentLoadManager.GetContentDirectories` と handle ごとの root）、製品の 2 つの lock の file の排他の open、gate の予約と保留、domain id を書いた。Play の入口は明示の設定で Addressables の Play にして、Game が directory を登録しないようにした（全ての観測点で D 以外の handle は 0 件）。

- **主 1:** 3 process とも、Play 2 に入る時に domain が変わり、reload の後の最初の観測（Play 2 の中）で native の一覧の取得は成功して 0 件、2 つの lock は排他で開け、gate の予約と保留は無かった。その時点で削除の lease（`TryAcquireDelete`）は取れて返せた（直前と直後の一覧も 0 件）。同じ D をもう一度登録すると成功して一覧は 1 件、解除の後に lock は開け、削除の lease も取れた。強制の GC の後も同じだった。reload の直前（Play 1 を出た後）は一覧 1 件、lock は共有違反、予約と保留ありだった。
- **主 2:** 3 process とも、compile の reload で domain が変わり Play が続いた（`isPlaying` が真）。reload の直後の観測で一覧は 0 件、lock は開け、予約と保留は無く、削除の lease は取れた。Play を出た後と Play に入り直した後の観測でも同じで、Play に入り直した後は削除の lease も取れた（Play を出た後は試していない）。再登録・解除・削除の lease は主 1 と同じ。reload の直前は一覧 1 件、lock は共有違反、予約あり、load した texture は `!= null` だった。
- **対照:** reload の起きない `KeepNoReload` では、保留つきで残した登録は Play を出た後も一覧 1 件・lock は共有違反・予約と保留ありのまま残り、削除の lease は `RevisionBusy` で拒まれた（一覧と lock と削除の lease が残りを見分けられた）。同じ D の次の登録は成功し、その後の保留は無かった。`Clean` は正常の解除で一覧 0 件、`CompileNoKeep` は登録なしの Play の中の compile で reload が起き Play が続いた。
- **process の間:** 5 種の round のどれも 3 つの process の観測が一致した。数える区間（定めた操作・観測点・事象の区間）の Unity の Error・Exception は 0 件だった。
- **数える区間の外:** Play の中の compile の reload の後に Play を出る時、`InvalidOperationException: UICommon was disabled before its panel became ready.` が 1 件出た（主 2 と、登録を持たない `CompileNoKeep` の両方の 6 process。登録の寿命と別の、SampleGame の Play を compile の後も続けられるかの問いで、Play を続けて安全かはこの実測では保証しない）。round の終わりの Editor の終了の中に `ObjectDisposedException`（driver の eval の後始末）が出る process があった。
- **含意（言える範囲）:** この 2 つの事象と条件では、解除しない 1 層の登録と OS の read lease は domain reload で全て消え、次の登録・解除・削除の lease が成り立った。製品の巻き戻しの再試行（process に 1 つ、static に保留）を変えるべき証拠は得られなかった。「reload の後に何も残らない」ことを、複数の層・Scene を load した登録・複数の directory・非同期の install と reload の競合へ広げない。主 2 では、Play を出る時（reload の後）には削除の lease を試しておらず、一覧・lock・予約が正常だったことだけを見た。

測っていないもの（結果を変えうる）: Player、上書きの 2 層、2 つ以上の directory、非同期の install と reload の競合、Play を止めてから compile する設定と Script Changes While Playing の他の値、Editor の再起動、別の PC・`Library`、Unity 7（CoreCLR）。Scene を load した登録、`RequestScriptReload` だけの reload、製品の Play の入口を通した Play の中の reload は、下の「製品の Play の入口を通した Play の中の reload」で各 1 回だけ見た（登録が何を残すかは測っていない）。

**適用の範囲:** 上の答え（reload が解除しない 1 層の登録と OS の lease を全て消す）は、Unity 6000.6.9f1 の Mono の scripting backend の Editor で、1 層・Scene なしの登録について観測した事実である。Unity 7（CoreCLR）の domain の unload で同じことが起きる保証にしない（CoreCLR へ移る時に測り直す）。

### 製品の Play の入口を通した Play の中の reload（Editor、6000.6.9f1）

S4-3c（PR #223）の実機の検証の途中で、製品の Play の入口（経路 Built、取得した revision の Content Directory を登録して Title を load した Play。この project の Enter Play Mode は Domain Reload 無効）の中で script の reload（`EditorUtility.RequestScriptReload()`）を起こした時の観測（2026-11-30〜12-01、Unity 6000.6.9f1、Mono、窓のある Editor、1 台の PC）。どれも発見用の観測で、条件ごとに 1 回ずつしか走らせていない。

- **Play に入った直後（E-C7 の 2 回。条件が違う 1 回ずつ）:** 1 回目は Play の押下の約 3 秒後、record が `EnteredPlay`（Title の load の記録を含む）になった後に reload を要求した。2 回目は取得の間に要求した reload が取得の終わりまで保留され（S4-3c の途中の実装。今の製品は保留しない）、入口が Play に入った後に reload が起きた。どちらも `Reloading assemblies due to reload request.` → `Begin MonoManager ReloadAssembly` の後に Editor が native で crash し、process は終了コード `0xC0000005`（`-1073741819`）で終わった（強制なし）。managed の stack は `ContentLoadManager.UnregisterContentDirectory` ← `UnityEditor.ContentLoadManagerResetHandler.OnContentResetRequested`、native の stack は `ContentDirectory::UnloadAll` → `ContentLoadFrontend::WaitForAllOperations` → `ContentLoadFrontend::ContentSceneFile_IntegrateAtEndOfFrame` だった（Unity の content の reset が登録の解除を呼び、初回 Scene の統合の終わりを待つ所）。
- **落ち着いた Play の中（SP-D の 1 回）:** 空の cache から Play を押して取得の後に `EnteredPlay` になり、Title の load の記録の 30 秒後に `RequestScriptReload()` を呼ぶと、reload が起き（`domain initialized`）、crash の行は無く、その後の `isPlaying` は真だった。
- **読み（言える範囲）:** crash は「Content Directory の Scene を載せた Play の中の reload」一般ではなく、Play に入った直後（初回 Scene の統合の間）の reload で起きた。SP-D の 1 回は、初回 Scene の統合の外の全ての経路の安全を示さない。crash する順は Unity の native と Framework の登録の解除の順にあり、製品は直していない（後続は program §8）。S4-3c の製品は取得の間の reload を保留しないので、保留が作っていた入口（取得の終わりまで遅れた reload が、入口が Play に入った直後に起きる）は無い。残る入口の例: 取得を待たない Play の押下の直後に終わる compile、Play の中から求める reload が Scene の統合と重なる時、入口の `EnterPlaymode` の要求の後に別の理由の reload が重なる時。
- **測っていないもの:** 統合の間のどこまでが crash の窓か、実 compile の reload、Domain Reload 有効の Play、上書きの 2 層、Player、Unity 7（CoreCLR）、2 回目以降の再現率。

### Play の停止で同じ所が crash した 1 回（Editor、6000.6.9f1）

S5-e（[PR #401](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/401)）の実機の scenario での観測（2026-12-31、Unity 6000.6.9f1、Mono、窓のある Editor、Enter Play Mode は Domain Reload 無効、1 台の PC）。経路 Built で、取得した revision の Content Directory を登録して Title を load した Play を、`EditorApplication.ExitPlaymode()` で止めた。

- **観測:** 7 回の停止のうち 1 回で Editor が native で crash した（終了コード `0xC0000005`）。Play に入る要求から約 32 秒後に停止を求め、応答の無い状態が約 1 分半続いた後に落ちた。domain reload は挟まっていない。native の stack は `PlayerLoopController::ExitPlayMode` → `ResetPlayerInEditor` → `ContentLoadFrontend::WaitForAllOperations` → `ContentLoadFrontend::ContentSceneFile_IntegrateAtEndOfFrame` で、末尾の 2 つは上の reload の crash と同じである。
- **対照:** 残りの 6 回は、同じ scenario の停止で、crash しなかった。うち 3 回は、crash した run と同じ commit と同じ Content である。
- **読み（言える範囲）:** 統合の終わりを待つ所の crash は、Play に入った直後の reload だけの物ではない。原因と、起きる条件は調べていない。停止の時に load や統合が残っていたかは記録していない。7 回は頻度の測定ではない。

### 読み込みが終わらないうちの登録の解除と Play の終わり（Editor、6000.6.9f1）

Play の中で `ContentLoadManager.UnregisterContentDirectory` を、同じ directory からの読み込みが終わらないうちに呼んだ観測（2027-01-02、[PR #440](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/440)、Unity 6000.6.9f1、Mono、`run-tests.ps1` の batch（`-nographics`）、Enter Play Mode は Domain Reload 無効、1 台の PC）。共有版は material 3 つ・texture 1 つと、空の GameObject 1 つの Scene 1 つ。読み込みを始めた直後（同じ frame）に、BuildSystem の Play 停止の口から解除した。

- **Scene（`SceneManager.LoadSceneAsync` の additive）が終わっていない時:** 3 回中 3 回、解除の呼び出しの中で Editor が native で crash した（終了コード `0xC0000005`）。native の stack は `UnregisterContentDirectory` → `ContentDirectory::UnloadAll` → `ContentLoadFrontend::WaitForAllOperations` → `ContentLoadFrontend::ContentSceneFile_IntegrateAtEndOfFrame`。内訳は、上書きと 2 層で登録し object の読み込みも残した PlayerLoop の中の呼び出し 1 回、共有版 1 層で Scene だけを残した PlayerLoop の中の呼び出し 1 回、同じ条件で Editor の update からの呼び出し 1 回。
- **object（`Loadable.LoadAsync`）だけが終わっていない時（1 回）:** 解除は成功し、登録の一覧は 0 件になった。その後に Unity が Error `ObjectLoadOperation<UnityEngine.Object> { … } cannot be loaded. The asset might not exist in the build or it has already been released.` を出した。
- **Scene の読み込みを残して Play を抜けた時（登録は解除しない）:** 読み込みを始めた frame で `EditorApplication.ExitPlaymode()` を呼ぶと、3 回中 3 回、Editor が native で crash した。登録の解除は呼んでいない。native の stack は `PlayerLoopController::ExitPlayMode` → `ResetPlayerInEditor` → ContentLoad の `waitForLoadingToCompleteRegistrator` → `WaitForAllOperations` → `ContentSceneFile_IntegrateAtEndOfFrame` で、上の節の停止の crash と同じ経路である。`ExitingPlayMode` の event は crash の前に届き、`Application.quitting` と `EnteredEditMode` は届かなかった。
- **object の読み込みを残して Play を抜けた時（1 回）:** `ExitingPlayMode` で読み込みを始めて抜けると、読み込みは成功で終わり、抜けた後の解除も、次の Play の登録と読み込みも、Error なしに通った。
- **object の読み込みを始めた frame で Play を抜けた時（取消なし・取消済みの各 2 回中 2 回、1 つの process の中）:** 抜けた後、読み込みは終わっていて（取消済みの物は、native の終わりの後に回収されて）、BuildSystem の中核が数える終わっていない処理は 0 だった。抜けた後の解除で登録の一覧は 0 件になり、Error は無く、次の Play の登録と読み込みも通った。
- **抜け始めた後に始めた Scene の読み込み（`ExitingPlayMode`・`Application.quitting` の中。各 1 回）:** 読み込みは失敗で終わり、crash しなかった。残った読み込みの代わりの証拠にはならない。
- **終わりを待ってから解除した時（1 回）:** Play の中で、Scene と object の読み込みが残る所で `ContentPlaySession.CloseAsync` を待つと、3 frame 後に解除まで終わり、Error は無く、次の Play も通った。
- **抜けるのを取り消して待った時（2 回中 2 回）:** Scene の読み込みが残る所で Play を抜け始め、`ExitingPlayMode` の中で `EditorApplication.isPlaying = true` にすると、Play は続いた（`ExitingEditMode` の event がもう 1 度届いた）。`CloseAsync` を待ってから `ExitPlaymode()` を呼び直すと、crash も Error も無く抜け、次の Play も通った。
- **Scene の unload を残した時（各 3 回中 3 回）:** 載せ終えた Scene の `SceneManager.UnloadSceneAsync` を始めた frame で、(1) 登録を解除すると、unload は解除の呼び出しの中で成功で終わり、登録の一覧は 0 件になった。(2) 解除せずに `EditorApplication.ExitPlaymode()` を呼ぶと、unload は `ExitingPlayMode` の時は途中で、`EnteredEditMode` の時には成功で終わっていて、その後の解除も通った。どちらも crash も Error も無く、次の Play の登録と読み込みも通った。
- **読み（言える範囲）:** Play の終わりの crash は、Scene の読み込みが残っている事だけで起き、登録を解除するかどうかに依らない。上の節の停止の crash と経路は同じだが、その時に読み込みが残っていたかは今も分からない。
- **測っていないもの:** 読み込みを始めてから何 frame かたった後、窓のある Editor の停止ボタン、Player の終了、大きい Scene（待つ時間）、AssetManagement との併用、`ExitingPlayMode` を受ける他の code が取り消しをどう扱うか。

## 同じ revision の単位を load の後に足す（Editor、6000.6.9f1）

同じ source の状態から root の集合を変えて別々に build した directory（以下、単位）を、最初の単位の Scene と asset を load して保持した後に足した（2026-12-03、S4-4b-0、PR #236、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、Enter Play Mode は Domain Reload 無効、`run-tests.ps1` の batch（`-nographics`）、1 台の PC）。全ての単位を同じ `Library` で build し、製品の登録の口と検証は通さず、製品の `UnityContentDirectoryBackend` と Unity の公開 API（`ContentLoadManager`）で登録・load・解除した。

fixture は合成 1 つで、固定 GUID の asset と probe の型（`MonoBehaviour` 3 つと、状態を持つ `ScriptableObject` の `ProbeState`。状態は serialize しない field `_runtime` に round の code が 41 を書いて読んだ）を持つ。単位は次のとおり。

- U1・U2: 共通の物（material・texture・shader、編集した texture `EditTex`、`ProbeState` の `StateSo`）を、どちらも root と自分の Scene（`SceneU1`・`SceneU2`）の直接参照に持つ。共通の物の native の id と file の sha256 は U1 と U2 で等しく、script をまとめた file は id が同じで bytes が違った。
- K（共通の単位）: `StateSo` と texture 1 つだけを root に持つ。U1d・U3: Scene だけを持ち、状態を持つ物を直接参照しない（key で K から引く形）。U3・U1d・K は、script をまとめた file（3 つの組の全てで native id が衝突し、bytes が違った）を除いて、fixture の asset の file を共有しない。
- O（上書き）: `EditTex` の色だけを変えた状態で build した `EditTex` と `SceneU1`。製品の上書きの記録は持たない。O2 は O の全ての file を bytes のまま別の path に写した directory。

round（登録・観測・解除の 1 組）は Unity の process 1 つにつき 1 つで、8 種の round（単独 3 種、load の前に U1 → U2 を登録する対照、U1 の load の後に U2 を足す、K と U1d の load の後に U3 を足す、U1 → O の load の後に U2 を足す、その後に O2 を足す）を 3 回ずつ、24 の process で走らせた。各観測は、その process の最初の Play の回である。8 種のどれも、3 つの process の観測が一致した。

- **既載の物と class:** どの足し方でも、足す前から保持していた物は、足した直後と後の load の後の確認点で load の直後と同じだった（`== null`、pixel、class の列と値）。足した後に載せた Scene（足した単位の Scene と、先の単位の Scene の 2 つ目の copy）と `StateSo` は、位置ごとに正しい class と値で Missing は 0 だった。U3 の script をまとめた file の id が U1d・K と衝突して bytes が違っても、U1d の Scene の 2 つ目の copy の class は正しかった。足す登録から解除までの Unity の Error・Exception は 0 件だった（O2 の登録の拒否を除く。下）。
- **共通の物を複製した単位を足した時の後の要求（U1 → U2）:** U2 を足した後は、U1 の root の id から要求しても U2 の root の id から要求しても、共通の material・`EditTex`・`StateSo` は同じ 1 つの実体が返り、それは U1 から既に載せて保持していた実体とは別だった（同じ Play に既載と後の実体が 1 つずつ）。load の前に U1 → U2 を登録した対照では、両方の id から既載と同じ実体が返った。
- **状態を持つ共通の物は経路ごとに分かれた:** U1 から載せた `StateSo` に 41 を書いた後に U2 を足すと、root から引いた `StateSo`（U1 の id、U2 の id、離して `UnloadUnusedAssets` の後の U2 の id）と `SceneU2` の直接参照は 0 で、既載と別の実体だった。`SceneU1` の直接参照（足す前の copy と、足した後に load した 2 つ目の copy）は、既載と同じ実体で 41 だった。load の前に登録した対照では逆に、root から引いた物と `SceneU2` の直接参照が 41 で同じ実体、`SceneU1` の直接参照（1 つ目と 2 つ目の copy）は 0 で別の実体だった。どの経路が 1 つに保たれるかは、登録の時点で変わった。
- **共通の単位を持つ形（K → U1d、後から U3）:** U3 を足した後も、K の root から引いた `StateSo` は既載と同じ実体で 41、texture も既載と同じ実体だった。
- **上書きの後に単位を足した時（U1 → O、後から U2）:** 足す前は、U1 と O の root から引いた `EditTex` と `SceneU1` の `EditMat` の `mainTexture` は全て O の版で同じ実体だった。U2 を足した後は、U1・O・U2 のどの root の id から引いても `EditTex` は上書きの無い版（S）の同じ 1 つの実体で、保持していた O の版の実体とは別だった（後から足した単位が上書きを隠した）。足した後に load した `SceneU1` の 2 つ目の copy の `EditMat` の `mainTexture` は O の版で、保持していた O の実体と同じだった。`SceneU2` の `EditMat` は S の版で、root から引いた S と同じ実体だった。
- **上書きの積み直し（O2 を足す）:** O2 の登録は、Unity の Error `Failed to register manifest because another manifest with that name was already registered. Build name: 'unit-O'` と `InvalidOperationException`（`ContentLoadManager.RegisterContentDirectory`）で拒まれ、拒まれた直後の一覧は 3 件のままだった。O2 は O の bytes の写しなので、同じ build 名の 2 つ目の登録の拒否である。build の identity の違う上書きを単位の後に積み直す形は測っていない。
- **終わりの解除:** 全て離してから登録の逆順に解除すると、登録は 0 件になった。
- **含意:** 共通の物を複製した単位を後から足すと、既載を壊さずに足せるが、root から引く要求は足した単位の新しい実体に寄り、状態を持つ共通の物は「どの経路から取ったか」と「登録の時点」で実体が分かれる。状態を持つ共通の物を共通の単位だけに置いて key で引く形では、後から単位を足しても 1 つに保たれた（この fixture・順・script の file が衝突する範囲）。上書きを起動の時に重ねても、後から足した単位が上書きの版を root の要求から隠す。要求に使った root の id は、返る実体の版も帰属も示さない（「load の後の登録（Editor、6000.6.9f1）」と同じ）。
- **仕組みの推測（実測ではない）:** root から引く要求は後から登録した単位の file に解決し、Scene の直接参照はその Scene のある単位の中で解決し、既に載っている同じ file の実体があればそれを返す、と読むと全ての観測と合う。どの directory の file を読んだかを返す API は無く、確かめていない。

測っていないもの（結果を変えうる）: Player、Domain Reload 有効の Play、描画（`-nographics` なので shader の variant の欠けは見えない）、性能、途中の解除、K を後から足す順、script をまとめた file が衝突しない単位、3 つ以上の単位を後から足す時、build の identity の違う上書きを積み直す時、要求と操作の順を変えた時、別の PC・`Library` で build した単位、製品の登録の口・install・検証・lease、実データ（SampleGame）、archive。fixture は 1 つ。

## 製品の経路で単位を作って載せる（Editor、6000.6.9f1）

1 つの revision を、製品の単位の build・publish・取得・install・登録の経路（[18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md) §4「単位に分けた build」、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「単位の索引と取得」「単位に分けた revision の登録」）で単位に分け、選んだ単位とその祖先だけを最初の load の前に登録して読んだ（2026-12-04、S4-4b-1、PR #238、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、Enter Play Mode は Domain Reload 無効、`run-tests.ps1` の batch（`-nographics`）、1 台の PC）。build・取得・2 つの round を、それぞれ別の Unity process で 1 回ずつ走らせた。取得元は手元の directory（HTTP ではない）。2 つの round は、fixture の payload の source（asset 8 件と `.meta`）を checkout から消してから走らせた。

fixture は合成 1 つで、SceneResourceMap は build の process の memory に作った（asset にしていない）。単位の木は `common` → `Boot`（bootstrap）→ `Group` → `U1` と、`Boot` → `U2` の 5 単位で、`common` は状態を持つ `ScriptableObject` の `ProbeState`（root、key で引く）、`Group` は Scene を持たない論理 node の付随 asset の `GroupData`（root）、`U1`・`U2` は Scene と texture 1 つずつを root に持つ。`Boot` の folder に置いた texture `TexCommon` を `U1` と `U2` の Scene の material が直接参照する。

- **build と publish:** 計画の検査は issue なしで通り、5 つの単位の directory と索引が出た。単位ごとの索引の content の bytes は、取得元の `content/` の実測の bytes と全て同じだった（`common` 9,160、`Boot` 647,127、`Group` 9,154、`U2` 664,401、`U1` 664,375）。複製の表は `TexCommon` の 1 行で単位は `U1`・`U2`、`content/` の sha256 が単位の間で同じ file は 12 件・1,794,596 bytes、bootstrap の閉包の大きさは `Boot` と `common` の和の 656,287 bytes だった。取得元の `revision.json` の sha256 は索引の digest と、各単位の `transport.json` の sha256 は索引の manifest の digest と同じだった。
- **選んだ単位だけの取得:** cache root A に `U1` を求めると、`common`・`Boot`・`Group`・`U1` を取り、照会はその 4 つの単位の identity だけ、開いた相対 path（35 件）は `<revision>/revision.json` とその 4 つの単位の下だけで、cache root A のどこにも `U2` の file は無かった。読み口は取得の前が `None`、後が `Partial`（`U2` が無い）。cache root B に全ての単位を求めると 5 単位で `Whole` だった。
- **選んだ組だけの登録（cache root A）:** 4 つの単位を登録すると、`Boot` と `U1` の Scene と、祖先の root（`common` の `ProbeState`、`Group` の `GroupData`）が正しい class と値で読め、Missing は 0 だった。`U1` の material の `TexCommon` と `U1` の texture は、fixture の固定の幅・高さと pixel の SHA-256 で読めた。`U2` の Scene と texture の要求は `EntryMissing`（`The entry is in unit U2, which is not registered; acquire and register that unit.`）だった。
- **key で引いた祖先の物の実体:** `ProbeState` と `GroupData` のどちらも、driver が key で引いた物と、子の単位の Scene の probe が key で引いた物は同じ実体で、driver から書いた値を probe の参照から読めた。
- **全ての単位の登録（cache root B）:** 5 単位で、`U2` の Scene と texture も読め、`U1` と `U2` の Scene の material の `TexCommon` は同じ幅・高さと pixel の SHA-256 だった（直接参照の写しの値は単位の間で同じ。実体が 1 つかは見ていない）。
- **解除:** 2 つの round とも Unity の Error・Exception は 0 件で、登録の直前と close の後の native の一覧は 0 件だった。
- **消した asset の GUID:** payload の source を checkout から消した後の最初の round（cache root A）で、`AssetDatabase.GUIDToAssetPath` は消した 8 件の GUID に元の path を返した（file と `.meta` は無く、`AssetPathToGUID(path, AssetPathToGUIDOptions.OnlyExistingAssets)` は空、path から load できなかった）。続く round（cache root B）では空を返した。判定の 2 回の run（別の commit）で同じだった。`GUIDToAssetPath` の値は asset の有無の判定に使えない。
- **build の process の終了:** build の process は XML と record を書いた後に終わらず、外から止めた（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）。取得・round の process は自然に終わった。

測っていないもの（結果を変えうる）: Player、Domain Reload 有効の Play、reload をまたぐ寿命、描画（`-nographics`）、性能、HTTP の取得元、load の後に単位を足すこと（下の節で測った）、単位に分けた base への上書き、直接参照の写しの実体の同一性、`GetDependencies` の閉包と Unity が集める集合の違い、他の asset の種類、別の PC・`Library` で build した単位、実データ（SampleGame）、archive。fixture は 1 つ。

## 要求の時点で単位を取得して足す（Editor、6000.6.9f1）

上の節と同じ製品の経路で build した単位の revision で、bootstrap の組 `{common, Boot}` だけを最初の load の前に登録した Play の途中に、まだ取っていない単位の Scene と asset を要求時解決の loader で要求し、製品の単位の供給（[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「単位に分けた revision の登録」の「単位の追加」）が取得・検証・install・追加してから読んだ（2026-12-05、S4-4b-2、PR #240、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、Enter Play Mode は Domain Reload 無効、`run-tests.ps1` の batch（`-nographics`）、1 台の PC）。build・取得・3 つの round を、それぞれ別の Unity process で 1 回ずつ走らせた。取得元は手元の directory（HTTP ではない）。fixture は上の節と同じ合成 1 つ（asset と GUID を変えていない）で、3 つの round は payload の source を checkout から消してから走らせた。取得元は照会と open を記録する test の包みで、round の中の要求・組の記録・包みの事象に共通の通し番号を付けた。

- **取得（Play の前）:** cache root A と C に `Boot` を求めると `common`・`Boot` を取り（読み口は `Partial`）、cache root B に全ての単位を求めると 5 単位で `Whole` だった。root B の `U2` の取得で `<U2 の identity>/transport.json` は 2 回開かれた（取得の guard と installer が開く）。
- **欠けた祖先を足す Scene の要求（R1、cache root A）:** `Boot` の Scene を loader で載せ、`ProbeState` を key で要求して保持した後に `SceneU1` を要求すると、`Group`・`U1` が 1 つの組として取得・追加され（組の記録は区間 1 回・native の登録 2 回）、`Group`・`U1` の照会と open は要求を出した後にだけあった。続く `GroupData`・`TexU1` の要求は追加なしに読めた。Scene の probe の値（`Boot` 101、`U1` 201、`U2` 301）と texture の幅・高さ・pixel の SHA-256（`TexCommon` 8x4、`TexU1` 4x4、`TexU2` 4x8。`U1`・`U2` の material の texture は `TexCommon` と同じ）は fixture の固定値と同じだった。
- **既載の物は追加で変わらなかった:** 追加の前に key で読んで保持した `ProbeState` は、全ての追加の後も `!= null` で `EntityId` と serialize した値が変わらず、`SceneU1` の probe が key で引いた物と driver が key で引いた物と同じ実体で、driver から書いた値（7001）を probe から読めた。`GroupData` も同じ。`Boot` の Scene の probe の値は追加の前後で同じだった。
- **asset の要求が始めた取得に Scene の要求が合流した:** `U2` が未登録で cache root A に無いことを見てから `TexU2` を key で要求し、包みが `U2` の最初の content の file の open で止まった間（約 120 frame）に `SceneU2` の要求を 2 つ出した。包みを放す前は 3 つの要求のどれも終わっておらず `U2` は未登録で、放した後に `U2` は 1 つの組として登録され（区間 1 回・native の登録 1 回）、その後に 3 つの要求が成功した。`U2` の content の file（9 件）はそれぞれ 1 回開かれ、`transport.json` の open は root B の取得と同じ 2 回、Play の中の索引の open は 0 回で、Play の中に `common`・`Boot` の照会と open は無かった。
- **record の由来:** 成功した要求の候補の identity の revision は要求した key の単位の identity、digest は索引のその単位の manifest の digest で、事実の索引の digest は session の索引の digest だった。`TexU2` の所有者は要求に渡した owner だった。
- **全単位を起動の時に登録した対照（R2、cache root B）:** 同じ要求の列の答え（単位の名前、root の entry の key と表現、値、`ProbeState`・`GroupData` の同一性）は R1 と同じで、組の記録は 0 だった。
- **解除:** R1・R2 とも登録中の native の一覧は 5 件（R1 は追加の前 2 件）、close の後は 0 件で、解除の順は登録の逆（R1 は `U2`・`U1`・`Group`・`Boot`・`common`）だった。登録中は `U2` の削除の lease が拒まれ、Play の後は全ての単位で取れた。Play の窓の Unity の Error・Exception は 0 件（窓の始めと終わりに出した印の行はそれぞれ 1 件捕捉した）。
- **取得の途中の実 Play の停止（R3、cache root C）:** `{common, Boot}` を登録して `TexU2` を要求し、供給の検証用の保留点（取得と lease の中の検証の後）で止まった間は native の一覧が 2 件で `U2` の削除の lease が拒まれた。明示 close をせずに Play を出て、その後に保留点を放すと、worker は上限の前に終わり、`U2` の組は最後の状態が停止・区間に入った回数 0・native の登録の呼び出し 0 だった。その後の native の一覧は 0 件、gate の登録と保留は無く、`U2` の削除の lease が取れた。`TexU2` の要求は `ContentResolutionException`（`CandidatePreparationFailed`、内の例外は供給の停止による `OperationCanceledException`）で終わった。cache root C には取得を終えた `U2` が installed で残った（install は完了した物で、登録はしていない）。同じ process・同じ test でもう一度 Play に入り、`{common, Boot}` を登録して `SceneU2` を要求すると成功し、close の後の一覧は 0 件だった。2 回の Play の窓とも Error・Exception は 0 件だった。
- **繰り返し:** 判定の run（commit `336f2005`）と、それより前の 3 つの commit の判定の run で、build ごとに変わる値（revision・digest・bytes・所要）と frame 数を除いて同じ観測だった。
- **build の process の終了:** build の process は XML と record を書いた後に終わらず、どの run でも外から止めた（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）。取得・round の process は自然に終わった。

測っていないもの（結果を変えうる）: Player、Domain Reload 有効の Play と Play の中の script の compile の間の取得と追加、描画（`-nographics`）、性能と要求の待ちの長さ、HTTP の取得元、load の途中の登録（製品は発行中の native の load の終わりを待ってから足す）、追加の失敗と巻き戻し（offline の test だけ）、祖先の root の asset を子が直接参照する形、単位に分けた base への上書き、別の PC・`Library` で build した単位、実データ（SampleGame）、同じ cache root を使う別の process、archive。fixture は 1 つ。

## 起動の key から単位の revision を始める（Editor、6000.6.9f1）

上の節と同じ合成 fixture を製品の経路で単位に分けて build・publish し、版 2 の head（[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「取得元と取得」の head）を書いた取得元から、test が bootstrap の組を取得し、[04 章](../../unity/Assets/Docs/Architecture/04-app-startup.md) §4.7「単位に分けた revision の起動の設定」の key を test が作って `AppConfig` にし、製品の `ContentUnitStartup`（`Decide`・`Install`）と route を通して Play を始めた（2026-12-05、S4-4b-3、PR #243、commit `49b4664b`、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、Enter Play Mode は Domain Reload 無効、`run-tests.ps1` の batch（`-nographics`）、1 台の PC）。Build と Start を別の Unity process で 1 回ずつ走らせた。取得元は手元の directory（HTTP ではない）で、起動の key の取得元も directory だけを置いた。Start は fixture の payload の source を checkout から消してから走らせた。供給の native の口は登録を記録する包みで、供給の取得元は open を記録する包みで包んだ（供給の作り方そのものは製品の物）。Play ボタン・Play の入口・製品の initializer は通していない（入口が置く key が同じ形であることは offline の test で確かめた）。下の値は実装の出口の動作確認の run で、判定の run（同じ commit）は同じ導出の規則で照合して全ての項目が合った。

- **Build:** 単位は 5 つ、bootstrap の単位は `Boot`。書いた head は `version` 2・`form` `units`・`path` が revision と同じで、`manifestSha256` は publish した `revision.json` の bytes の SHA-256 と同じだった。
- **起動の前:** source を消した後（8 つの asset の file と meta が無く load できない）に、bootstrap の組の取得は `Acquired`（`common`・`Boot`）で、cache の installed の単位は `{Boot, common}` だった。渡した key は 8 個（`runtimeMode=directory`・`buildIdentity`・`representation=Full` と単位の 5 key）で、`Decide` は `Units` だった。
- **起動の後（t0）:** native の登録は `common`・`Boot` の順の 2 件だけで、供給の取得元の open は 0、供給の組の記録は 0 だった。登録の 1 行は `[AppInit] Content directory registered: identity=<revision> from=units bootstrap=common,Boot`、route の行は `provider=registered-content-units` で contentSet・revision・target・索引の digest を出し、供給の取得元の id は `content-units-directory` だった。
- **`SceneU2` の要求（t1）:** 要求は成功し、登録に `U2` だけが加わり、組の記録が 1 件（`{U2}`、成功、区間 1・登録 1）増えた。取得元の照会は `<revision>.u.U2` の 1 件で、open（11 件）は全て `U2` の公開物（`transport.json` が 2 回、続いて content の file）だった。要求の候補の identity は `<revision>.u.U2`、digest は索引の `U2` の manifest の digest で、供給元は `registered-content-units` だった。`Group`・`U1` の登録・照会・open は無かった。
- **`TexU1` の要求（t2）:** 要求は成功し、登録に `Group`・`U1` がこの順で加わり、組の記録が 1 件（`{Group, U1}`、成功、区間 1・登録 2）増えた。この区間の照会と open は `Group`・`U1` だけで、候補の identity は `<revision>.u.U1`、digest は索引の `U1` の manifest の digest だった。終わりの installed は全 5 単位。
- **窓と終了:** Play の窓の Unity の Error・Exception は 0 件（窓の始めと終わりの印の行はそれぞれ 1 件捕捉した）で、明示 close の後に session は閉じた。各単位の `transport.json` は供給の中で 2 回開かれた（照会と取得で 1 回ずつ。上の節と同じ）。Build の process は XML と record を書いた後に終わらず外から止め（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）、Start の process は自然に終わった。

測っていないもの（結果を変えうる）: 実際の Play ボタン・Play の入口・製品の initializer を通した Play（入口が置く key と、key から始まる起動の接続は offline の test だけ）、UICommon・SceneResourceMap を bootstrap の組から読む起動（fixture はどちらも持たない）、HTTP の取得元と HTTP の key、Player、Domain Reload 有効の Play、描画（`-nographics`）、性能と要求の待ちの長さ、実データ（SampleGame）、別の PC・`Library` で build した単位。fixture は 1 つ。

## 単位の base に上書きを重ねる（Editor、6000.6.9f1）

上の節と同じ合成 fixture（単位の木 `common` → `Boot` → `Group` → `U1`、`Boot` → `U2`。`TexCommon` はこの case だけ `Boot` の付随 asset（key `Boot:TexCommon`）にし、`SceneU1`・`SceneU2` が直接参照する）を、同じ source の状態から単位に分けた revision と目的 build の両方に製品の経路で build・publish し、bootstrap の組 `{common, Boot}` だけを取得して単位の記録の写しを置いた。
手元の編集は固定 patch で当て、製品の `ContentOverlayPlanner.Plan` の単位の overload と目的 build の overload で計画し、上書きを製品の `BuildContentCoordinator` で build し、単位の 6 key・上書きの 2 key・`content:unitOverlayBaseUnits`（計画の `UnitOverlayBaseUnitsValue` をそのまま読む）を test が `AppConfig` にして、製品の `ContentUnitStartup`（`Decide`・`Install`）と route を通して Play を始めた
（2026-12-06、S4-4b-4、PR #246、implementation head `adb83054`、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、Enter Play Mode は Domain Reload 無効、`run-tests.ps1` の batch（`-nographics`）、1 台の PC、取得元は手元の directory）。
Build と E1〜E4 を別の Unity process で 1 回ずつ走らせた。native の口は登録・解除・load を受けた native の名前と entry を記録する包みで包んだ。Play ボタン・SampleGame の上書きの段（`Prepare`）・Save と Refresh・入口の ledger・製品の initializer は通していない。下の値は判定の run の record で、同じ commit の判定の照合は全ての欄が期待と一致した。

- **共通の段:** bootstrap の組の取得は `Acquired`、単位の記録の写しは 5 単位とも置かれた（`Stored`）。単位の計画と目的 build の計画は、どの case でも状態・上書きの root・作り直せない root と理由が同じだった。
- **E1（`TexU1` と `GroupData` の値を編集）:** 計画は `BuildRequired`、上書きの root は `U1:TexU1`・`Group:GroupData`、`RequiredBaseUnits` と key の値は `common,Boot,Group,U1`。同じ上書きで 3 つの Play を続けて取った。
  - (a) 起動の段で供給が `Group`・`U1` を足し、上書きを足した（native の登録は `common`・`Boot`・`Group`・`U1`・上書きの順）。単位を足さずに `TexU1`（8×4）と `GroupData`（`group-data-v2`・222）を key から最初に load すると、どちらも patch の値で、load は上書きの native が受け、供給元は `registered-content-overlay`（由来 `ContentOverlay`）だった。
  - (b) (a) と同じ起動の後、**上書きの root を最初に load する前に** `SceneU2` を要求して `U2` を後から足した（native の登録は上の順の後に `U2`、供給の組の記録が 1 件増えて `{U2}`）。その後に初めて `TexU1` と `GroupData` を key から load すると、どちらも (a) と同じ patch の値（`TexU1` の画素の SHA-256 は 3 つの Play で同じ）で、`GroupData` の class は期待の型、load は上書きの native が受けた。`SceneU2` と `TexU2`（4×8）は base の値で、`U2` の native と `registered-content-units` から読まれた。後から足した単位は上書きの版を隠さなかった。
  - (c) key の値を `common,Boot,Group,U1,U2` にして起動の段で `U2` も足し、上書きを最後に足した Play でも、`TexU1` と `GroupData` は patch の値で、Play の途中の追加は 0 件だった。
  - 解除は 3 つとも台帳の逆順（(b) では `U2` → 上書き → `U1` → `Group` → `Boot` → `common`）で、close の後の native の一覧は 0 件、巻き戻しの保留は無かった。(b) の後の (c) も成り立った（同じ process の次の上書きの Play）。
- **E2（`TexCommon` を編集）:** 上書きの root は `Boot:TexCommon`・`SceneU1`・`SceneU2`、`RequiredBaseUnits` は全単位（key の値 `common,Boot,Group,U2,U1`。起動の段の供給は値の順に `Group`・`U2`・`U1` を足した）。Play の途中の追加は 0 件。`TexCommon` を key から読むと上書きの版（16×4）で、`SceneU1`・`SceneU2` の直接参照の texture も同じ上書きの版、どれも `registered-content-overlay` から読まれた。
  Scene の probe（`SceneU1` の probe は Start で `Lookup` から asset を引く）の解決を後始末の前に待った（2 フレーム）。
- **E3（`TexCommon` を編集し、`U2` の folder の source を遮断）:** 上書きの root は `Boot:TexCommon`・`SceneU1`、作り直せない root は `SceneU2`（`SourceAbsent`）、`RequiredBaseUnits` は全単位（`U2` は閉包に `TexCommon` を持つので入る）。`SceneU2` は単位の native から読まれ、その直接参照の texture は base の版（8×4。作り直せない root の直接参照は Scene のある directory の中で解決される）で、その後に `TexCommon` を key から読むと上書きの版だった。
- **E4（編集なし）:** 計画は `NotRequired` で `RequiredBaseUnits` は無く、上書きの key を置かずに単位の Play になった（登録の行は `bootstrap=common,Boot`、route の行に上書きの供給元は無い）。`SceneU1` を要求すると供給が `Group`・`U1` を 1 つの組で足した。
- **窓と終了:** どの Play も close の後に session は閉じ、native の一覧は 0 件だった。Build・E1・E2・E3 の process は XML と record を書いた後に終わらず外から止め（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）、E4 の process は自然に終わった。

測っていないもの（結果を変えうる。実際の Play ボタン・Built + open scenes の実機の Play・上書きだけが使う script の型・実データの起動の組の大きさは、後の「SampleGame の単位の base に重ねる Play」が SampleGame で測った）: 実際の Play ボタン（SampleGame の上書きの段・Save と Refresh・入口の ledger・製品の initializer）を通した Play、Built + open scenes の実機の Play（offline の test だけ）、Unity が root でない依存の物の id をどの directory で解決するか（Scene の直接参照は Scene の directory の中、`Loadable` の root は後勝ちまでで、prefab の依存は測っていない）、上書きだけが使う script の型を単位を後から足した後に読むこと、上書きの積み直しと 2 つ以上の上書き、HTTP の取得元、Player、Domain Reload 有効の Play と起動の段の取得の途中の reload、描画（`-nographics`）、性能と待ちの長さ、実データ（SampleGame。起動の組の大きさ）、別の PC・`Library`。fixture は 1 つ。

## SampleGame を単位に分けて出し、Play ボタンで遊ぶ（Editor、6000.6.9f1）

Title の押下後に観測した要求の組・時刻・到達・失敗は、この測定時点の結果である。S4-5b 後の Title は遷移前に全単位の登録を待つ。

SampleGame の宣言 `spring-full` を製品の `SampleGameUnitReleaseBatch`（[18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「SampleGame の宣言と Editor build」）で単位に分けて Unity の実 build・publish・版 2 の head まで出し（E1）、窓のある Editor で空の cache から実際の Play ボタン（`EnterPlaymode`）を押して製品の Play の入口・製品の initializer の単位の分岐から起動し（E2）、Title の開始の操作を 1 回送って game の流れで季節に入り（E3）、Play を止めた（E4）（2026-12-07、S4-4b-5、PR #249、判定の run は commit `21d2f12e`、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、Enter Play Mode は Domain Reload 無効、batch の Unity と窓のある Editor を 1 つずつ、1 台の PC、取得元は手元の directory）。driver は実機の検証の基盤で検証用の checkout を使い、Editor を開く前に取得元の root・cache root・Search の起動時の索引を止める設定（`UserSettings/Search.settings` の `indexOnEditorStartup = false`）を書いた。game の操作と観測は SampleGame の Editor の型つきの probe（`SampleGameUnitPlayProbe`）が行った。下の値は判定の run の record で、動作確認の 2 回（`50abf0eb`・`f970eb17`）の値も同じ形だった（revision と digest は run ごとに違う）。判定の後の 2 つの修正は起動の失敗の後始末の catch だけで、この経路を通らない。

- **E1（出す）:** 終了コード 0・`Released`、layout の issue 0。単位は `common`・`OutGameScene`・`InGameScene`・`Season_Spring` の 4 つで、bootstrap の単位は `OutGameScene`、親は `common` ← `OutGameScene` と `common` ← `InGameScene` ← `Season_Spring`。root は `common` が 2（SceneResourceMap と UICommon）、`OutGameScene` が 4（`Title`・`HpGauge`・`ConfirmDialog`・`OutGameScene`）、`InGameScene` が 4（`PlayerScene`・`InGameUI`・`Result`・`InGameSession:Lit`）、`Season_Spring` が 117。layout の持ち主の件数は `common` 446・`OutGameScene` 11・`InGameScene` 494・`Season_Spring` 184 で、`common` の 446 件は全て SceneResource の定義の asset（18 章の規則 (vi)）。head の `manifestSha256` は結果 file の索引の digest と `revision.json` の bytes の SHA-256 に等しかった。
- **単位の大きさと所要（E1）:** 単位ごとの build の所要は `common` 23.1 秒・`OutGameScene` 18.0 秒・`InGameScene` 17.8 秒・`Season_Spring` 24.2 秒、file の bytes（`transport.json` の file の合計）は 1,641,647・813,675・1,076,212・5,228,422 で、bootstrap の組（`common`・`OutGameScene`）は全体の 0.2803。case の所要は約 2 分（検証用の checkout の `Library` を使い回した run。最初の動作確認の run は結果 file まで約 8.5 分）。
- **複製と同じ path（E1）:** 複製の表は 1 件（`Seasons/Materials/DemoCellLit.mat` が `InGameScene` と `Season_Spring` の閉包に入る）。子の root の閉包に祖先の単位の root の asset が入る形は 111 件で、全て `Season_Spring` の root が `InGameScene` の root `InGameSession:Lit`（同じ material）を直接参照する形だった。単位の間で同じ相対 path・違う SHA-256 の file は `BuildManifestHash.txt`（単位ごとの manifest の指し先）の 1 件だけで、content の file に同じ path・違う bytes の物は無かった（描画は見ていない）。単位の `content/` の file の名前は `ContentHash` なので同じ path の file は bytes も同じで、この比べ方は単位の間の id の衝突を検出しない（S4-4b-9 が同じ宣言を manifest の `ID` で数え直し、Lit を含む衝突 3 つを見つけた。下の「単位の間で id が同じで bytes の違う shader」）。
- **E2（Play ボタンで起動）:** 押す前の cache root は空。Play を押した時の取得は `Acquired`（`common`・`OutGameScene`）で、区間の Editor.log に `[AppInit] Content directory registered: identity=<revision> from=units bootstrap=common,OutGameScene`、`[AppInit] Bootstrap UICommon: source=content`、`[AppInit] Bootstrap SceneResourceMap: source=content hash=…` が各 1 行あった。Title は Stable になり（動作確認の run では送ってから約 30 秒）、load の記録の候補は供給元 `registered-content-units`・identity `<revision>.u.OutGameScene`・digest が索引の `OutGameScene` の manifest の digest だった。その時点の installed は `common`・`OutGameScene` だけ。
- **E3（季節に入る）:** 開始の操作の受付の後、`InGameSession` と初期の Cell `Spring_Cell_0_4` が Stable になり（動作確認の run では約 4 秒）、installed は 4 単位になった。`Spring_Cell_0_4`・`Spring_Lighting` の候補は `<revision>.u.Season_Spring`、`PlayerScene` は `<revision>.u.InGameScene` で、3 つとも同じ索引の digest だった。
- **窓と終了:** E2〜E4 の区間の log の記録器（main thread の `Application.logMessageReceived`）の `Error`・`Exception`・`Assert` は 0。batch と Editor は自然に終わった。Search の起動時の索引を止めない run（最初の動作確認）では、索引が Play の後に始まり Unity の `SearchDatabase.EnumerateAll` の `ArgumentOutOfRangeException` が Play の区間に出て、入口の record が `StartupFailed` になった（OSM・SampleGame の frame は無い。過去の窓のある Editor の scenario の log にも同じ例外があった）。

測っていないもの（結果を変えうる）: 描画（shader の file が単位の bytes から読まれるか、同じ id で bytes の違う file を並べた時の描画）、単位の base に上書きを重ねる Play、別の thread の log、全ての Cell と季節の切り替え、要求の待ちの内訳（native の登録と `GetRoots` の区間）、HTTP の取得元、Player、Domain Reload 有効の Play、`all-full` の実 build（layout だけ）、別の PC・`Library`。

## 起動の後に単位を先読みする（Editor、6000.6.9f1）

Title の押下後に観測した要求の組・時刻・到達・失敗は、この測定時点の結果である。S4-5b 後の Title は遷移前に全単位の登録を待つ。

上の「SampleGame を単位に分けて出し、Play ボタンで遊ぶ」と同じ宣言 `spring-full`・同じ製品の入口と initializer で、起動の後の先読み（[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「単位に分けた revision の登録」の「単位の追加」の「先読み」）を入れた head を測った（2026-12-07、S4-4b-6、PR #250、driver `tools/s44b6-samplegame-prefetch.ps1`、判定の run は `r20261207-jc1`・head `289d2c99`、動作確認の run `r20261207-oc1` も同じ head で同じ形の観測だった。Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、Enter Play Mode は Domain Reload 無効、batch の Unity と窓のある Editor を 1 つずつ、1 台の PC、取得元は手元の directory、配信の設定の disk の予算は 10 GiB）。単位を出し（E1）、空の cache から実際の Play ボタンで起動し（E2）、先読みが済むのを待ってから Title の開始の操作を 1 回送り（E3）、Play を止めた（E4）。観測は製品の log の行（main thread の `Application.logMessageReceived` の記録器）と型つきの probe。その後の head（`5da6ded9`）が変えたのは、要求の組の後の先読みの記録と論理の取得順、要求の組の容量の確保の候補の順、`failure=` の改行の書き方で、どれもこの case（追い出しに入らない、失敗の行が無い）の観測に届かないので、取り直していない。

- **先読みの行:** 初回 Scene（Title）の `[AppInit] Editor content directory first scene: … stable=True` の行の後に、`[ContentUnits] supply batch=… kind=Prefetch` の行が 2 つだけあった。`units=InGameScene`・`deliveredBytes=1245188` と `units=Season_Spring`・`deliveredBytes=5393110` で、どちらも `state=Succeeded`・`alreadyInstalled=0`・`registerCalls=0`、要求の組の段（`queueMs`・`handoffMs`・`appendWaitMs`・`sectionMs`）は `-` だった。`deliveredBytes` は E1 の各単位の `transport.json` の file の大きさの和に等しかった。初回 Scene の行から 2 つ目の先読みの行までは約 2.86 秒（動作確認の run は 2.92 秒）。E2 の前の cache は空で、先読みの後は 4 単位とも installed だった。
- **開始の操作の前に要求は無い:** 開始の操作を送るまでの区間に `kind=Request` の行は 0。
- **季節に入る要求:** 開始の操作の後、`InGameScene` と `Season_Spring` の要求の組の行が 1 つずつあり、どちらも `state=Succeeded`・`deliveredBytes=0`・`alreadyInstalled=1`・`registerCalls=1` で、段の欄は全て値を持った。組の所要（`totalMs`）は 568 ms と 2018 ms、そのうち `acquireMs` は 421 と 1361、`verifyMs` は 128 と 645 で、取る bytes が 0 でも取得（installer は installed の単位の content を検証し直す）と lease の中の検証の所要は残った。`appendWaitMs` は 0、`sectionMs` は 10 ms と 7 ms（動作確認の run の値）。開始の操作から 2 つ目の要求の組の行までは約 2.94 秒、`Spring_Cell_0_4` の Stable は probe の読みで 4.54 秒以内（上限）。`InGameSession`・`Spring_Cell_0_4` は Stable で、`Spring_Cell_0_4` の候補の identity は `<revision>.u.Season_Spring` だった。
- **窓と終了:** E2〜E4 の記録器の `Error`・`Exception`・`Assert` は 0。E1 の batch は revision を書いた後に終了の stall に入り、外から止めた（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）。窓のある Editor は自然に終わった。

この case は先読みが済んでから操作するので、普段の Play で要求の待ちが何秒縮むか、先読みの途中で操作した時に要求が遅れないかは示さない（要求は走っている 1 単位の先読みの終わりまで待つ）。上の S4-4b-5 の節の値（季節の Scene の Stable まで約 4 秒）は別の run・別の build で、比べて短縮の率を言わない。

測っていないもの（結果を変えうる）: 先読みの途中の要求、予算に収まらない先読みと要求の確保の回収（offline の test だけ）、HTTP の取得元、Player、Domain Reload 有効の Play、描画、別の PC・`Library`、同じ cache root を使う別の process、繰り返し（判定と動作確認の 2 run）。

## SampleGame の単位の base に重ねる Play（Editor、6000.6.9f1）

Title の押下後に観測した要求の組・時刻・到達・失敗は、この測定時点の結果である。S4-5b 後の Title は遷移前に全単位の登録を待つ。

上の「SampleGame を単位に分けて出し、Play ボタンで遊ぶ」と同じ宣言 `spring-full` を製品の `SampleGameUnitReleaseBatch` で出し（E1）、窓のある Editor で空の cache から実際の Play ボタンを押して、単位に分けた revision を base に 2 つの重ねる経路を通した（[35 章](../../unity/Assets/Docs/Architecture/35-declared-play-path.md)「単位に分けた revision の入口」の「重ねる経路」）。
経路 Built + open scenes は `Season_Spring` の単位の `Spring_Event_MultiCellProof` だけを開いた Play（E5）と停止（E6）、経路 Built + local edits は固定 patch（`SampleGame.Common` に新しい `MonoBehaviour` の型 `OverlayScriptMarker` を足し、`Awake` で 1 行を出す GameObject を `Title`（`OutGameScene` の単位）と `Result`（`InGameScene` の単位）に置く）を当てて `OutGameScene` を開いた Play（E2）、季節に入った後の `Result` の要求（E3）、停止（E4）である
（2026-12-08、S4-4b-8、PR #252、driver `tools/s44b8-samplegame-overlay-play.ps1`、判定の run `r20261208-jc1`・implementation head `12a9f1fd`、動作確認の run `oc3` も同じ head で同じ形の観測だった。Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、Enter Play Mode は Domain Reload 無効、batch の Unity と窓のある Editor を 1 つずつ、1 台の PC、取得元は手元の directory）。
観測は製品の log の行（main thread の `Application.logMessageReceived` の記録器）、入口の record、SampleGame の Editor の型つきの probe（`SampleGameUnitPlayProbe` の `RequestScene`・`ReadRequest`。要求の終わり、`Loaded` の時点の候補、名前で探した GameObject の component の型と missing script の数）、game の log（ZLogger の JSON）である。

- **E5（開いた Scene を重ねる）:** rule `SnapshotRoute`、Play を押した時の取得は bootstrap の組 `{common, OutGameScene}` の `Acquired`。区間の Editor.log に次の順で 1 行ずつあった: `[ContentUnits] supply batch=1 kind=Request units=InGameScene,Season_Spring state=Succeeded` → `[AppInit] Editor play snapshot units: ensured=Season_Spring skipped=0` → `[AppInit] Editor play snapshot intake: scene=Spring_Event_MultiCellProof …` → `[AppInit] Editor play snapshot request: scene=Spring_Event_MultiCellProof stable=true`。
  複製は `sourceKind=EditorSnapshot`・`providerId=editor-play-snapshot` で Stable、installed は 4 単位。game の log の区間に `Create SeasonMajorEventScene Spring_Event_MultiCellProof` が 1 行あり、付随 asset（VFX の `Burst`。Scene の YAML に 2 つ）の読みの失敗の行と `Error`・`Critical` は 0 だった（失敗の log が無いことによる間接の観測で、VFX の描画は見ていない）。E6 の停止は期限内だった。
- **E2（手元の編集を重ねる）:** rule `LocalEditsRoute`、上書きは `Built`・root 2 つ（`Title`・`Result`）、`content:unitOverlayBaseUnits` は `common,InGameScene,OutGameScene`。起動の行は次の順だった: `[ContentUnits] supply batch=1 kind=Request units=InGameScene state=Succeeded` → `[AppInit] Content directory registered: … from=units bootstrap=common,OutGameScene,InGameScene` → `[AppInit] Content overlay registered: …` → `[AppInit] Content resolution: wired=true … overlayProvider=registered-content-overlay` → `[AppInit] Editor play snapshot units: ensured=- skipped=0` → `[AppInit] Editor play snapshot request: scene=OutGameScene stable=true`。
  登録の行の `bootstrap=` は `Install` が返った時点で登録済みの全単位で、入口の record の `bootstrapUnits` は `[common, OutGameScene]` だった（[04 章](../../unity/Assets/Docs/Architecture/04-app-startup.md) §4.7）。起動の後に `Title` を要求すると、`Loaded` の時点の候補は `registered-content-overlay`（由来 `ContentOverlay`）、GameObject `OverlayMarker-Title` の missing script は 0 で、`[OverlayScriptMarker] scene=Title …` の行が 1 行あった。
- **E3（単位を後から足した後に上書きの root を初めて載せる）:** 開始の操作で季節に入り、`[ContentUnits] supply batch=2 kind=Request units=Season_Spring state=Succeeded` の後に、まだ載っていない `Result` を初めて要求した。候補は `registered-content-overlay`、`OverlayMarker-Result` の missing script は 0 で型 `SampleGame.Common.OverlayScriptMarker` があり、marker の行が 1 行あった。
  このとき `Season_Spring` の build と上書きの build は、どちらも script をまとめた file を同じ id（`a2a42d71dddef12e8889849faf59bdd7.cfid`）で持ち、bytes の SHA-256 は違い、`OverlayScriptMarker` は上書きの側の `ScriptsOnlyCache.yaml` の `usedScripts` にだけあった。後から足した単位の script の file は、上書きだけが使う型の解決を隠さなかった。
  Editor では型が domain に compile 済みで script の file の id に依らず解決されうるので、これは Editor の Play の観測で、Player には広げない。E4 の停止は期限内だった。
- **起動の組の大きさ（合否にしない値）:** E1 の各単位の `transport.json` の記録（`sourceFiles`・`sourceClosure`・`index`）から、上書きの計画の規則（[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「単位の base に重ねる上書き」の「起動の組」）で代表の編集ごとに数えた。比は起動の組の単位の file の bytes の和を全単位の和（9,093,622 bytes）で割った値で、上書きの build の bytes・実際に取った bytes・待ちの時間ではない。

  | 編集 | 上書きの root | R | 起動の組 | bytes の比 |
  |---|---|---|---|---|
  | `Title.unity` | 1 | `OutGameScene` | `common`・`OutGameScene` | 0.27 |
  | `Spring_Cell_0_4.unity` | 1 | `Season_Spring` | 4 単位すべて | 1.0 |
  | `Seasons/Materials/DemoCellLit.mat` | 112 | `InGameScene`・`Season_Spring` | 4 単位すべて | 1.0 |
  | `Spring_Cell_0_4.asset`（SceneResource の定義） | 1（SceneResourceMap） | `common` | `common`・`OutGameScene` | 0.27 |
  | patch の組（`Title`・`Result` と新しい script） | 2 | `InGameScene`・`OutGameScene` | `common`・`InGameScene`・`OutGameScene` | 0.4069 |

  最後の行は E2 の実の Play の `content:unitOverlayBaseUnits` と root の数に一致した。季節の Scene 1 つや広く共有された material の編集では、起動の組は全ての単位になった。
- **build と単位の結び方:** 単位の `transport.json` の `files[].path` の名前は file の id（cfid）ではなく `ContentHash` で、layout の `BinaryArtifacts` の `ContentHash` の集合と結ぶと、E1 の 4 つの build（`Library/BuildHistory/` の directory）はそれぞれ 1 つの単位に決まった。
- **窓と終了:** E2・E3・E5 の区間の記録器の `Error`・`Exception`・`Assert` は 0、missing script の Warning は 0、game の log の区間の `Error`・`Critical` は 0。E1 の batch は結果 file と log の後に既知の終了の stall に入り、外から止めた（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）。窓のある Editor は自然に終わった。
  game の log は Play の停止の始まりで logger が閉じる（`Application.quitting` → `ReleaseAll` → `FrameworkServiceSet.Dispose` が `LoggerFactory` を Dispose する）ので、停止の区間（E4・E6）には entry が無かった。

測っていないもの（結果を変えうる）: Player（上書きの script の型を含む）、描画、snapshot の経路での先読み（初回 Scene を置かないので始まらない）、上書きの積み直しと 2 つ以上の上書き、HTTP の取得元、Domain Reload 有効の Play、`spring-full` 以外の宣言、待ちの長さ、別の PC・`Library`、繰り返し（判定と動作確認の 2 run）。

## 単位の間で id が同じで bytes の違う shader（Editor、6000.6.9f1）

合成の fixture（URP の Lit の material 2 つ: `MatPlain` は base 黒・emission 青・`_EMISSION` なし、`MatEmit` は base 黒・emission 赤・`_EMISSION` あり。Scene 2 つにそれぞれ quad 1 つ）を、単位 `UP`（root `ScenePlain`）と `UE`（root `SceneEmit`）は別々に、対照 `UA`（両方）は 1 つに build し（`BuildPipeline.BuildContentDirectory` を直接、`CleanBuildCache`）、`-WithGraphics` の batch の Editor の Play で製品の `UnityContentDirectoryBackend` から登録・load して RenderTexture に描いた（2026-12-09、S4-4b-9、PR #253、判定の run `exec1`・implementation head `8daf785c`。動作確認の run `opcheck1` も同じ値だった。Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、Enter Play Mode は Domain Reload 無効、graphics device は `Direct3D11`、round ごとに別の Unity process、1 台の PC）。light は無く ambient は黒なので、色は emission の variant だけで決まる（`MatPlain` は正しければ黒で、`_EMISSION` の variant で描かれれば青。`MatEmit` は正しければ赤で、`_EMISSION` の無い variant で描かれれば黒）。

- **衝突:** Lit の serialized file の `ID` は 3 単位とも `60e222f25a95302c94c80eef3f2e71ce.cfid` で、`ContentHash` は `UP` が `d1e5d7ea…`、`UE` と `UA` が `8f7b3fb3…` だった。build の `IPreprocessShaders`（`callbackOrder` は最大、読むだけ）の記録では、content の build でも callback は呼ばれ、Lit の callback は各単位 32 回、`UP` の ForwardLit の variant 40 個に `_EMISSION` を持つ物は 0、`UE` は `_EMISSION` の有無の両方を持った。同じ shader の写しは、その単位の material が要る variant の分だけ bytes が分かれた。
- **描画（主の round）:** `UP` → `UE`、`UE` → `UP` の順に 1 つずつ登録して load した round と、load の前に両方を両方の順で登録した round の全ての確認点で、`ScenePlain` の quad は黒、`SceneEmit` の quad は赤、まだ載せていない領域と背景は背景の色で、round の区間の `Error`・`Exception`・`Assert` は 0（`logMessageReceivedThreaded` で他の thread の log も受けた）、2 回の描画の差は 0.0 だった。2 つの material の shader の `EntityId` は全ての確認点で違った（同じ id の写しが 1 つの実体に寄らなかった）。どの単位の写しかを Unity は返さないので、各 Scene が自分の単位から載った写しで描かれたことは推定である。
- **対照と比べ方:** content を使わない Play（`R0`。shader は AssetDatabase の Lit、pass 9）と分けない build の Play（`RA`。2 つの material の shader は同じ `EntityId` で AssetDatabase に無い写し、pass 5）の描画は同じ値だった。正しい描画の基準には `RA` を使い、色は material の設計から導いた分類で比べた。
- **単位の写しに無い variant（probe）:** load した material の runtime の写しの keyword を切り替えて描いた。`UP` の `MatPlain` の写しで `_EMISSION` を有効にした probe は黒（描けなかった時の色）で、同じ probe は `R0`・`RA` では青だった。`UP` の記録にその variant が無いので、この範囲の Editor の Play の描画は単位の写しの variant に依ると読める。`UE` の `MatEmit` の写しで `_EMISSION` を無効にした probe は黒（描けた時の色）で、`UE` の記録にその variant があるので原因は分からない。variant の記録は build の途中の一覧で、最終の bytes の棚卸しでも、描画が使った pass の観測でもない。
- **shader cache と非同期の compile:** 検証用の checkout の `Library/ShaderCache` は 1076 file で、8 round の前後で増減・更新が無かった（温まった cache）。batch では `allowAsyncCompilation` が始めから false だった。
- **実データ（SampleGame の `spring-full` の 4 単位）:** 単位の manifest の `ID` と `ContentHash` で数えた（built-in を除く項目数は `common` 40、`InGameScene` 12、`OutGameScene` 14、`Season_Spring` 158）。2 つ以上の単位にある `ID` は 6 つで、衝突（`ContentHash` が違う）が 3 つ: built-in の extra（`0000…f000…`。4 単位で、`common` だけ hash が違う）、Lit（`InGameScene` と `Season_Spring`、どちらも非 root）、script をまとめた file（4 単位とも hash が違う）。重複（hash が同じ）が 3 つ: `FallbackError.shader` と `FallbackShader.shader`（`InGameScene` と `Season_Spring`、非 root）、`DemoCellLit.mat`（`InGameScene` で root、`Season_Spring` で非 root）。
- **含意:** 各 material が 1 つの単位にだけあり Scene の直接参照から載る経路では、同じ id で bytes の違う Lit の写しを並べて登録しても、この fixture・環境の Editor の Play の描画は分けない build と同じだった。写しが寄らなかったためで、寄れば色が変わる組だった。material を root から引く要求、material を複数の単位に複製した形（実データの `DemoCellLit.mat`）、実データの描画は測っていないので、この結果を当てはめない。

測っていないもの（結果を変えうる）: Player、窓のある Editor、非同期の compile の途中の表示、Domain Reload 有効の Play、別の graphics API、3 つ以上の写し、解除の途中、material を root から引く要求と複数の単位に複製した material、実データの描画の画素、built-in の extra と script の file の衝突の影響、冷えた shader cache、別の PC・`Library`。harness は製品に残さず、git の commit `8daf785c` の `unity/Assets/OneStarMaker/Tests/Editor/Spikes/ShaderUnits/` と driver `tools/s44b9-shader-units.ps1` にある。その commit を取り出し、Editor を閉じて `pwsh -NoProfile -File tools/s44b9-shader-units.ps1 -RunId <id> -Head <commit>` を実行すると、実機の検証の基盤（[Harness README](../../tools/Harness/README.md) の「実機の検証の scenario」）が検証用の checkout で E1（実データの batch）と S（build と 8 round）を走らせる。

## 壊れた単位を要求の取得が直す（Editor、6000.6.9f1）

上の「起動の後に単位を先読みする」と同じ宣言 `spring-full`・同じ製品の入口で、cache の片付けと取得の中の修理（[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「DIST transport と disk cache の境界」の「壊れと片付け」）を入れた head を測った（2026-12-09、S4-3c-2、PR #255、driver `tools/s43c2-cache-repair.ps1`、判定の run は `c3`・head `04edc1a5`。Unity 6000.6.9f1、Enter Play Mode は Domain Reload 無効、batch の Unity と窓のある Editor を 1 つずつ、1 台の PC、取得元は手元の directory、空の cache から始めた）。単位を出し（E1）、空の cache から Play ボタンで季節に入って Play を止め（E2）、Editor の probe で cache の `installed/<set>/<revision>.u.Season_Spring/content` の下の file を path の順で 1 つ消し（E3）、同じ Editor でもう一度 Play ボタンを押して季節に入り（E4）、消した file を読んだ（E5）。値は E3 の時点の Editor log の長さより後の行だけから読んだ。

- **先読みは壊れた単位を直さない:** E4 の `kind=Prefetch` の行は 2 つで、`InGameScene` は `state=Succeeded`・`alreadyInstalled=1`、`Season_Spring` は `state=Failed`・`deliveredBytes=0`・`repaired=0`（理由は installed の単位の検証の「Installed file set differs from the manifest」の `ArrivalFailure`）だった。
- **要求が 1 回の取得で直す:** 開始の操作の後の `Season_Spring` の要求の組の行は 1 つで、`state=Succeeded`・`deliveredBytes=5375386`・`alreadyInstalled=0`・`repaired=1`・`registerCalls=1`。`deliveredBytes` は E1 の索引（`revision.json`）の `Season_Spring` の `contentBytes` と同じで、消した file は 29192 bytes だった。修理は消えた file だけでなく単位の content の全てを取得元から取り直す。この組の `acquireMs` は 2468、`verifyMs` は 669、`totalMs` は 3152（同じ Play の `InGameScene` の要求の組は cache から `totalMs` 429）。`InGameSession`・`Spring_Cell_0_4` は Stable になった。
- **取り直した bytes:** E5 で消した path の file が在り、大きさと SHA-256 が E3 で消す前に記録した値と同じだった。
- **1 つの Editor で Play を 2 回:** E2 の停止の後の E4 の Play も、入口・取得・季節まで通った。
- **窓と終了:** 窓のある Editor は自然に終わった（終了コード 0）。E1 の batch は revision を書いた後に終了の stall に入り、外から止めた（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）。

同じ driver の前の 2 run（動作確認の head `53166a2a`、判定の 1 回目の head `d230385a`。どちらも消した file は 17484 bytes）も、先読みが `Failed`・`repaired=0`、要求が `repaired=1` で `deliveredBytes` が索引の `contentBytes` と同じだった。

測っていないもの（結果を変えうる）: 登録の後に file が消えた時、Player、HTTP の取得元、Domain Reload 有効の Play、要求の組の途中の修理の失敗、同じ cache root を使う別の process、別の PC・`Library`、繰り返し（3 run）。壊れの種類ごとの片付けと修理は offline の test だけで示した（13 章の「測った設定」）。

## 保持の根が Play に使った単位を残す（Editor、6000.6.9f1）

Title の押下後に観測した要求の組・時刻・到達・失敗は、この測定時点の結果である。S4-5b 後の Title は遷移前に全単位の登録を待つ。

上の「壊れた単位を要求の取得が直す」と同じ宣言 `spring-full`・同じ製品の入口で、cache の保持の根と利用の順（[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「DIST transport と disk cache の境界」の「保持の根と利用の順」。host が根を書く時点は [35 章](../../unity/Assets/Docs/Architecture/35-declared-play-path.md)「cache の保持の根」）を入れた head を測った（2026-12-10、S4-3c-3、PR #257、driver `tools/s43c3-cache-retention.ps1`、判定の run は `c-f1`・製品の tree は `94313b33`。Unity 6000.6.9f1、Enter Play Mode は Domain Reload 無効、batch の Unity と窓のある Editor を 1 つずつ、1 台の PC、取得元は手元の directory、空の cache から始め、pin の file は置かず、設定の予算は既定の 10 GiB）。単位の revision `R` を出し（F1）、空の cache から Play ボタンで季節に入って Play を止め（F2）、Editor の probe が別の contentSet `probe-filler` の詰め物の revision `X` を Framework の installer で入れ、予算の記録を `X` の後の使用量 + 詰め物の半分に置いて同じ大きさの `Y` を入れ（F3）、取得元の directory を退避し（F4）、同じ Editor でもう一度 Play ボタンを押して季節に入った（F5）。期待の集合は製品の分類でなく、Play record・Editor log の supply の行・file system から作った。

- **根:** F2 の後の `control/roots.json` に、checkout の path を正規化した持ち主の名前で、revision `R`・digest が取得元の索引の SHA-256 の選択の根と起動の根が在った。起動の根の名指しは `common`・`OutGameScene`（Play record の bootstrap の単位と同じ）。予算の記録の種は設定の既定の 10737418240 だった。
- **分類:** F2 が使った 4 単位（`common`・`OutGameScene`・`InGameScene`・`Season_Spring`）は全て利用済み（利用の順 5〜8）で、根の持ち主を持った。先読みが入れた `InGameScene`・`Season_Spring` には同じ Play の要求が着いたので、投機の単位は 0 件だった。
- **回収:** 詰め物は 8 MiB（directory は 8389612 bytes）、`X` の後の使用量は 18652665 bytes、記録の予算は 22846969 bytes で、`X` は `R` の単位より後に入った。`Y` は `Acquired` で、前後の installed の差で消えたのは `X` だけ（`LastSweep` の削除は `Evicted (Used).` の 1 件で、差と同じ）、`R` の単位は全て残った。入れた時刻の順なら `R` の単位が `X` より先に消える。
- **取得元なしの Play:** F5 は取得元の directory が無い状態で `EnteredPlay` になり、F2 と同じ経路・revision `R`・索引の digest で季節が Stable になった。要求の supply の行は 2 件（`InGameScene`・`Season_Spring`）で、どちらも `Succeeded`・`deliveredBytes=0`・`alreadyInstalled=1`・`usageRecord=ok` だった。run の全ての log に `usageRecord=failed` は無かった。
- **予算の記録:** F5 の後も記録は 22846969 のままで、host は設定（10 GiB）と違っても記録を書き換えなかった。
- **合間の回収:** 行は窓のある Editor の log に 1 回（Editor の起動の時点で cache が空なので `idle reclaim skipped: the cache root has no installed content.`）、F1 の batch の log に 0 回だった。
- **終了:** 窓のある Editor は自然に終わった。F1 の batch は revision を出した後に既知の終了 stall に入り、外から止めた（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）。

同じ driver の動作確認の run（head `ca5afbaa`。判定の入力ではない）も同じ形だった（使用量と予算は 3 bytes 違い、投機の単位は 0 件、入口の行に記録と設定の違いの警告が出た）。

測っていないもの（結果を変えうる）: 投機の単位が在る時の回収の順（offline の test だけ）、合間の回収の `Evict`、期限の実時間の経過、2 つ以上の checkout が同じ cache root を分け合う形、古い版の OSM の process、別の Editor の同時の取得、Player、HTTP の取得元、Domain Reload 有効の Play、別の PC・`Library`、繰り返し（判定と動作確認の 2 run）。

## 検証と集計の費用（Editor、6000.6.9f1）

content の disk cache の全 hash（1 つの entry の全 file を 1 回 hash すること。以下 H）と、使用量を数える木の走査の待ちを、製品の code を窓のある Editor の eval から background thread で呼んで測った（2026-12-10、S4-3c-4、PR #259。Unity 6000.6.9f1、Mono 6.13.0、16 論理 CPU、1 台の PC、warm（測る前に同じ file を 1 回読んだ）。base は `4e2bcfbf`、head は `93898d47` と同じ製品の code）。H の対象は SampleGame の `spring-full` の installed の単位でない revision 1 つ（`content` の下 253 file、6,671,508 bytes、最大の file 1,029,880 bytes、中央値 17,484 bytes）、走査の対象は一時 directory に作った合成の cache（installed の entry 128 個、各 8 directory × 32 file × 1 KiB、正しい receipt）である。

- **1H の内訳（base、5 回）:** `InstalledRevisionVerifier.VerifyInsideLease`（receipt・manifest の読みと検証を含む）809〜862 ms、うち file ごとの SHA-256 が 604〜607 ms。同じ file を 4 KiB ずつ読むだけなら 102〜109 ms、open と close だけなら 92〜147 ms、木の列挙と属性は 25〜27 ms。
- **hash の実装:** Editor の Mono の `SHA256.Create()` は `SHA256Managed` で、memory の上の 8 MiB に 598〜617 ms（約 13 MiB/s）。`SHA256CryptoServiceProvider`・`SHA256Cng` も同じ（597・594 ms）。Windows の CNG（`bcrypt.dll` の `BCryptHash`）を P/Invoke で呼ぶと 4.0 ms（初回 44.6 ms）で digest は一致した。上の revision の全 file を `File.ReadAllBytes` と CNG で hash すると 114〜154 ms。1H の待ちの約 7 割は algorithm ではなく managed の実装だった。
- **木の走査（base、3 回）:** `ContentCacheStore.Inspect()` は entry 1・8・32・128 個（256〜32,768 file）で 96〜167 ms・740〜786 ms・2,930〜2,959 ms・13,776〜15,649 ms、`Evict(long.MaxValue)`（片付けと走査だけで何も消さない）は 161〜165 ms・1,108〜1,138 ms・4,444〜4,505 ms・21,987〜24,796 ms で、file 1 つあたり約 0.45 ms、entry の数ではなく file の数に比例した。同じ 128 entry の installed（33,024 file）を item ごとに `File.GetAttributes` と `FileInfo.Length` で歩くと 6,567〜7,147 ms、`DirectoryInfo.GetFileSystemInfos()` の列挙の値の `Attributes` と `Length` を使うと 258〜281 ms（file 数と bytes の合計は一致）、名前だけの列挙は 165〜180 ms。待ちのほぼ全ては item ごとに属性と大きさを OS に問い直す呼び出しだった。
- **列挙の値の時点:** Mono の `GetFileSystemInfos()` の後、値を読む前に file を 1 つ消し、別の file に 50 bytes 足すと、消した file の item は `Attributes = Archive`・`Length = 100`、足した file は `Length = 100`（足す前の値）を返した。列挙の値は列挙の時点の写しで、読む時に問い直さない（遅延の値 `(FileAttributes)(-1)` は現れない）。
- **cold:** OS の file cache を空にする手段（管理者権限か再起動）を使っていないので測っていない。1 回だけ、まだ読まれていなかった HDD（SATA）の上の同じ revision を 4 KiB ずつ読むのに 3,731 ms かかった（2 回目以降は約 105 ms）。NVMe の SSD に写した warm の値は HDD の warm と変わらなかった（open と close 69〜103 ms、読むだけ 81〜89 ms、製品の hash 582〜597 ms）。
- **head（判定の run）:** native の hash（Windows の Editor の CNG）と列挙の値の走査を入れた head で、同じ revision の `VerifyInsideLease` 5 回は 275・246・242・241・251 ms（中央値 246 ms。base の中央値 814 ms の約 30%）、合成の cache 128 entry の `Inspect()` 3 回は 784・770・801 ms（中央値 784 ms。base の中央値 15,207 ms の約 5%）で、3 回とも 128 entry・使用量は完全・破損 0。`Evict(long.MaxValue)` 3 回は 1,246〜1,283 ms で何も消さなかった。測定の後の実装の選択は native だった。動作確認の run（判定の入力ではない）も同じ形（226〜282 ms、722〜769 ms、1,201〜1,239 ms）だった。

測っていないもの（結果を変えうる）: 実の Play の経路での H の回数と bytes（回数は code を読んで数えた。単位の revision の Play で cache に在り候補が見つかる時に 1 entry あたり 3H）、lock を握る区間の内訳（次の節で install の区間だけを測った）、cold、実 project の規模と HDD の上の cache、Player（native の hash は Windows の Editor だけで、Player は managed のまま）、別の PC。

## cache の lock を握る区間と 2 つの process（Editor、6000.6.9f1）

content の disk cache の transaction（`control/transaction.lock` を共有なしで開く OS の lock）を握る区間を、lock を狭める前の製品の code（`86dd4cb0`）の公開 API を窓のある Editor の eval から background thread で呼んで測った（2026-12-10、S4-3c-5 の着手の前、PR #260。Unity 6000.6.9f1、1 台の PC、warm、5 run）。取得元は SampleGame の `spring-full` の installed の revision 1 つ（`content` の下 253 file、6,671,509 bytes）をそのまま手元の directory の取得元として読み、cache root は C: の一時 directory で run ごとに空から始めた。どの区間も 1 つの transaction の中で走った。

- **空の cache への install の全体**（片付け・確保・取得元の読みと staging の書き込み・staging の全 hash・rename・利用の記録）: 851・668・664・663・685 ms。参考に、同じ file を同じ形（81,920 bytes の buffer、async の読み書き）で別の directory へ写すだけで 370・377・385・364・413 ms、同じ volume の directory の rename は 1.6〜1.9 ms。
- **他の区間:** `ValidateInstalled`（1 回の全 hash と receipt・manifest の検証）226〜276 ms、既に在る revision への install（`AlreadyInstalled`。再利用の判定の全 hash）308〜388 ms、entry 1 個の cache の `Inspect` 13〜17 ms、`Evict(long.MaxValue)`（片付けと走査だけ）38〜42 ms。
- **待たされた側:** install を始めて 30 ms 後から、同じ cache root の別の store の `Inspect` を約 5 ms ごとに呼ぶと、install が終わるまでの呼び出しは全て `Busy` だった（run ごとに 83〜102 回。`Busy` 以外の失敗は 0）。待つ口が無かったので、install の全体が待たされた側の失敗の幅だった。
- **読み:** 手元の directory の取得元でも、lock を握る時間の約 55〜60% が取得元の読みと staging の書き込み、約 35% が staging の全 hash で、公開の rename は 1% に届かなかった。HTTP の取得元では取得元の読みが通信の時間になる。
- **生存の file の前提（Mono 6.13.0、Windows）:** file を `FileMode.CreateNew`・`FileShare.None`・`FileOptions.DeleteOnClose` で開いたまま待つ process と、同じ file を `FileShare.None` で開こうとする別の process を動かすと、持ち主が生きている間は `IOException`（HResult の下位 16 bit が 32、共有違反）で file は在り、持ち主を `Stop-Process -Force` で終わらせた後は `FileNotFoundException` で file は消えていた。同じ Mono の `Path.GetFullPath` は 8.3 の短い名前を長い名前へ展開しなかった（既定と `unityjit-win32` の corlib の両方）。
- **2 つの process（lock を狭めた後の製品の code、2026-12-11、判定 C の T3。head `491fbe6a`）:** 2 つの Unity の batch の process が同じ cache root（一時 directory）を使った。A は上の revision を取得元の最初の content の file の読みの前で止め、その間（約 108 秒）に B の `Inspect` は成功して A の予約を 1 件（同じ revision、7,040,099 bytes、生きている）示し、合成の小さい content の install は `Installed`、`Evict(10 GiB)` は成功して A の staging を `DeferredBusy` で残した。A を進めると `Installed`、最後の片付けの後の `Inspect` は予約が空・staging が空だった。動作確認の run（判定の入力ではない）の所要は B の `Inspect` 45〜52 ms、B の install 187 ms。強制終了の case（別の空の cache root）では、A が転送の途中で止まっている間の B の片付けの前後とも A の 3 つの物（`<guid>.lock`・`<guid>.reservation.json`・`<guid>/`）が残り、A を `Stop-Process -Force` で終わらせると生存の file は消え、次の process の片付けが残りの 2 つを消して、同じ identity の install が `Installed`（動作確認の run で 766 ms）になった。生存の判定が「判定できない」になった観測は無い。
- **同じ checkout の 2 つ目の process:** A が動いている間に同じ checkout で 2 つ目の Unity の batch を起こすと、project の path を受けた直後（約 0.5 秒）に終了コード 1 で終わった（record は書かれない）。B と後の短い process は、同じ commit の `unity/` の写し（`Library` を含み、`Temp`・`Logs` を除く）から起こした。

測っていないもの（結果を変えうる）: 狭めた後の区間の長さ、cold、実の Play の押下の区間（Play 1 回の transaction の数は code を読んで数えただけ）、HTTP の取得元、実 project の規模と大きい cache（片付けと走査は cache の file の数に比例する。前の節の `Evict(long.MaxValue)`）、同じ checkout の 2 つの process、別名で開いた別の process、窓のある Editor・Player の間、別の PC。

## 別の PC から LAN で取る（Editor、6000.6.9f1）

Title の押下後に観測した要求の組・時刻・到達・失敗は、この測定時点の結果である。S4-5b 後の Title は遷移前に全単位の登録を待つ。

2 台の PC（配る PC X は有線、取得する PC Y は Wifi、同じ LAN）で、X が同じ commit から `spring-full` を目的 build（版 1 の head）と単位に分けた revision（版 2 の head）の 2 つに batch で publish し（publish の root を分けた）、X の server が配り、Y の検証用の checkout の窓のある Editor が `lanBaseUrl` だけを取得元にして取得と Play をした（2026-12-13〜14、S4-3b-2、PR #286、driver `tools/s43b2-lan-cross-machine.ps1`。動作確認の run と判定の run、Unity 6000.6.9f1、各 case 1 回）。server は `python -m http.server` と、test の道具の模擬の server（`tools/s43b-lan-server.ps1`。遅い転送・止まり・切断・1 回だけの失敗を注入する）の 2 つ。単位の revision は 4 単位、file 279 個、9,664,808 bytes。契約の答えは [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「取得元と取得」の「実の 2 台の LAN での確認」、Play の入口の答えは [35 章](../../unity/Assets/Docs/Architecture/35-declared-play-path.md)「宣言からの Play 経路」の S4-3b-2 の実測。

- **目的 build の Play の入口の所要（空の cache、LAN cold と local cold）:** Play の入口の `entryMs` は python の server から 6923 ms、模擬の server から 6519 ms、同じ revision を Y の手元の directory に写した取得元から 6892 ms だった。模擬の server の記録では、X が受けた GET 256 件（7.8 MB）は最初から最後まで 5206 ms で、`entryMs` の内である。照会の後の hash・install・登録・初回 Scene の段ごとは分けていない（製品に計時の口が無い）。
- **単位の供給の所要（`[ContentUnits] supply` の行）:** 先読みは 1 単位ずつ直列で、python の server では `InGameScene` が acquire 813・verify 13・total 826 ms、`Season_Spring` が acquire 5679・verify 122・total 5801 ms、模擬の server では acquire 855 と 4089、verify 14 と 97、total 869 と 4186 ms。bytes / `acquireMs` は約 0.95〜1.5 MB / 秒。季節に入る時の install 済みの単位への要求の組（`deliveredBytes=0`・`alreadyInstalled=1`）は total 129〜299 ms（queue 0〜2、acquire 101〜199、verify 14〜92、section 5〜9）。acquire の中の照会・転送・install の内訳は分けていない。
- **遅い転送の下で先読みの途中に要求した時:** 模擬の server の送りを接続ごとに 32768 bytes / 秒にすると、先読みの acquire は 40788 ms と 173149 ms で、季節に入る要求は走っている同じ単位の先読みの終わりまで列で待った（`queueMs` 14666 と 173132、その後の `acquireMs` 78 と 168。どちらも `deliveredBytes=0`・`alreadyInstalled=1`）。
- **先読みが失敗した単位の要求:** 先読みが最初に取る単位（`InGameScene`）の最大の content の file を模擬の server が 1 回だけ 503 で返すと、先読みはその単位で `Failed`（`NotFound`、acquire 24114 ms）になり以後の先読みは始まらず、「スタート」の要求の組が `InGameScene`（`deliveredBytes=1245188`）と `Season_Spring`（5393110）を LAN から取り、季節の Scene が stable になった。`deliveredBytes` は X の記録の 200 の応答の bytes の和と同じだった。
- **止まる server（同じ Editor・同じ managed domain で続けて）:** 応答の head の前で止めると開始から 31289 ms で `NotFound`（`headers timed out after 30s`）、body の途中で止めると進捗の最後の増加から 35116 ms で `NotFound`（`body idle timed out after 30s (65536 of 93904 bytes)`）、body の途中で止めて窓の Cancel を押すと開始から 9517 ms で `Canceled`。head の前の止まりを 10 回続けると各回 30134〜34089 ms。どの回も、止まっている間の Y の Unity の process の X への接続は 1 で、結果の時点から 15 秒後まで 0（持ち主の無い `TimeWait` が 1〜2 件）、X の記録は各回の client の側の切断を記録した。捨てた send・read の開始と終わりの数は結果の時点で等しく（最後は 13 / 13）、10 回の間に Unity の process の handle は 1763 → 1780（回ごとに -5〜+4）、thread は 138 → 137 だった。
- **改ざんと切断:** content の file の 1 byte の反転（目的 build）は `IntegrityFailure`、起動の組の単位の反転は Play が `Reject`（`UnitFailed`）、先読みの単位の反転はその単位の先読みと要求がどちらも `IntegrityFailure` で入らなかった。content の file の `Content-Length` に満たない切断は `NotFound`（`HTTP response body ended after 65536 of 576604 bytes`）。どれも `installed/` に入らず `staging/` は空だった。
- **別の PC の base に重ねる上書き:** 経路 Built + local edits の上書き（root 1）の段は prepare 1.869 秒、plan 1.947 秒、build 74.202 秒だった。
- **取得する PC の Unity が足す package:** Y の主の checkout では Unity が `com.unity.microsoft.gdk` の 2 つの package を manifest に足し `Assets/Resources/GDKEditionAutoGen/` を作った。検証用の worktree では足さず、`Packages/manifest.json` と `packages-lock.json` は X と同じで、全 case の前後の `git status --porcelain` は空だった。Editor log には `com.unity.purchasing` の importer の `The Microsoft GDK package is not installed. The selected store is FakeStore.` の行が出た。
- **製品の外の転送（参考、使い捨ての `curl.exe` 8.22）:** 同じ 279 file を Y から X へ直列・同時 2・4・8 本で取ると、どれも 5.5〜7.5 秒（約 1.3〜1.7 MB / 秒で頭打ち）で、同時の本数でほとんど変わらなかった。同じ測定を X の上で X 自身へ向けると 0.18〜0.69 秒。curl は接続を使い回すので、Unity の Mono の `HttpClient` の同時の振る舞いは示さない。模擬の server の送りの上限は接続ごとなので、同時の本数を増やすと合計の帯域も増える（この LAN と逆）。
- **閉じた port への接続（.NET、X の上）:** 閉じた port への GET の接続の拒否は 1 回あたり約 2.0 秒だった（Windows の再試行）。Unity の Mono では測っていない。

- **取得が進まない・失敗した時の Console の行と、Play の停止の後片付け（1 台、S4-3b-4）:** 2026-12-15、PR #290、driver `tools/s43b4-lan-outage.ps1`（1 台の 2 つの checkout。配る側は loopback の模擬の server、取得する側は窓のある Editor）。動作確認の run と判定の run の各 1 回で、どちらも同じ形の答えだった（数は判定の run）。行の契約は [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「単位の追加」の「待ちと失敗の Console の行」。
  - 要求の組の単位の content の file を、要求を読んだ後に応答せずに切る（`closeBeforeHeaders`。先読みは最初の単位の 1 回だけの 503 で止め、「スタート」の時点で要求の単位が cache に無い形にした）: 始まりの行、機械の行 `state=Failed`、人が読む error の行の順に出た。error の行の 1 行目に `unreachable`・`OSMContentOrigin.json`・「Play を止めてやり直す」があり、その後ろに 2 つの取得元（手元の directory と HTTP）の段・outcome・理由が出た。先読みの失敗は warning の人が読む行で、`unreachable` と影響の文だった。規則を外して同じ cache で Play し直すと季節の Scene が stable になり、要求の組の `alreadyInstalled` は計 2 だった。
  - 遅い転送（接続ごとに 8302 bytes / 秒）: 要求の組の `acquireMs` は 163549 と 703932 で、どちらも `state=Succeeded`（120 秒の実時間の期限は無い）。進みの行は先読み 18 行、要求の組 32 行と 139 行で、隣り合う行の間隔はどれも 5 秒以上だった。
  - Play の停止: 止まる server（応答の head の前、body の途中）に先読みが当たっている間、要求の組が当たっている間、要求を切った失敗の後の 5 点で Play を止めた（点ごとに新しい cache root）。5 点とも、停止の操作から 1359〜2306 ms で Unity の process の模擬の server の port への接続（`Established`・`CloseWait`・`FinWait1`・`FinWait2`）が 0 になって 60 秒の観測の終わりまで 0 のまま、`staging/` は空、停止から次の Play の開始までの Editor.log に供給の行は無く、次の Play は季節の Scene が stable で 4 単位とも installed だった。要求の組の停止点では、先読みが同じ path の止まりに当たって無通信の期限（約 30 秒）で失敗した後に、要求の組が止まりに当たった。

測っていないもの（結果を変えうる）: 目的 build の hash・install・登録・初回 Scene の段ごと、単位の acquire の中の照会・転送・install の内訳、単位の local cold、繰り返し（先読みの所要は 2 回だけ）、cache の warm と cold の比較、有線どうし・2 台を超える構成、実の Wifi の切断と復帰（[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「まだ保証しないこと」の観測。上の S4-3b-4 の項は 1 台の模擬の server の切断）、Player、単位の base に重ねる上書き。

## Player の入力の指紋と改行（この PC、6000.6.9f1）

SampleGame の Player の入力の指紋（[35 章](../../unity/Assets/Docs/Architecture/35-declared-play-path.md)「Player の入力の指紋」）が、同じ commit の 2 つの checkout で改行の違いにより食い違うかを測った（2026-12-15、S4-3b-3。同じ commit `7813303e` を、`core.autocrlf=true` の取り出しのまま（X）と、指紋に入る 3 file だけ `core.autocrlf=false` で取り出し直した（LF。Y）checkout に置き、それぞれで batch の probe `PlayerInputFingerprintProbe.Write` を流した）。

- 指紋に入る file は 40 file で、X と Y で同じ path の集合だった。改行の設定で bytes が変わるのは 3 file だけだった: `Packages/manifest.json`、`Packages/packages-lock.json`、`ProjectSettings/ProjectVersion.txt`。この 3 file の生の SHA-256 は X（CRLF）と Y（LF）で違った。
- 全体に NUL が無ければ CRLF の組を LF にしてから hash する規則では、3 file とも正規化した SHA-256 が X と Y で一致し、指紋の digest も同じだった。違う file の一覧は空だった。生の hash が違うのはこの 3 file だけで、他の 37 file は X と Y で同じ bytes だった。
- batch の import（probe を流した 1 回）は、指紋に入る file を書き換えなかった（X・Y とも run の前後の `git status --porcelain` が空）。
- 範囲を広げた確認（commit `51489807` を `core.autocrlf=false` と `true` の 2 つの checkout にし、`unity/ProjectSettings`・`unity/Packages`・`unity/Assets` の tracked 7537 file を比べた）: bytes が違ったのは 171 file。指紋の集合に入りうる file（`ProjectSettings/`、`Packages/manifest.json`・`packages-lock.json`、`Resources`、`StreamingAssets`）で違ったのは上の 3 file と、Editor の設定で指紋から除く `ProjectSettings/SceneTemplateSettings.json` の 4 つだけだった。`ProjectSettings/*.asset` と `.meta` は `.gitattributes` の `unity-yaml`（`eol=lf`）で両方とも LF で、違うのは `.json` と `.txt` だった。「NUL を含まない file だけ CRLF を LF にしてから SHA-256」の規則を 7537 file 全てに当てると、2 つの checkout の hash は全て一致した。render pipeline の閉包は Unity が要るので別に集めていないが、`unity/Assets` の全 tracked file を比べたので、閉包に入る file もこの 171 の中にしか無い。
- 測っていないこと: 改行以外の差（BOM、Unity が書く file の中身）、CI の実の checkout、NUL を含まない binary の file が指紋の対象に入った場合（改行の変換で壊れうるが、今の 40 file には無かった）。単独の CR・LF の混在は規則が変えないので、Git の変換が別の形に直す file があれば食い違いうる。
- 自 repo の `.gitattributes` で固定する形は採らなかった。OSM は framework で、利用者の repo の `.gitattributes` を当てにできないため、正規化は指紋の側に置いた。

## 同じ `Loadable` を載せたまま、もう一度 load する（Editor、6000.6.9f1）

同じ `Loadable<T>` のインスタンスと、同じ id から作った別のインスタンスで、load と `Release` を重ねた（2026-12-16、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、窓のある Editor の Play、Enter Play Mode は Domain Reload 無効、1 台の PC、各 case 1 回）。fixture は合成 1 つで、prefab 1 つ（`MeshFilter` と `MeshRenderer`）と、それが参照する mesh・material・texture（material の `mainTexture`）を、prefab の entry 1 つだけを持つ `BuildContentRoot` から loose file で build した。build の後に元の asset を消し、load が AssetDatabase から来ないようにした。Play の入口は明示の設定で Addressables の Play にして、Game が directory を登録しないようにした（登録の前の一覧は 0 件）。登録は `ContentLoadManager` を直接呼び、root は `GetRootAssets` で引いた。観測は `== null` で、物理メモリは見ていない。

- **載っている間の 2 回目の load:** root の entry の `Loadable` で `LoadAsync` を待ち終え（`Status` は `Loaded`）、同じインスタンスでもう一度 `LoadAsync` を呼ぶと、例外 `ObjectLoadOperation<Object> ... is being awaited multiple times.` で失敗した。1 回目に載せた prefab・mesh・material・texture は無事で、`Status` は `Loaded` のままだった。
- **`Release` の後の load:** 同じインスタンスで load → `Release` の後は、`Status` が `None` に戻り、載せた prefab は `== null` になった。その後の同じインスタンスの `LoadAsync` は成功した。
- **同じ id の別のインスタンス:** `LoadableObjectId` から `Loadable<Object>` を 2 つ作ってそれぞれ load すると、同じ実体が返った。片方を `Release` しても、prefab と、それから `Instantiate` した copy の mesh・material・texture は無事だった。両方を `Release` すると、prefab は `== null` になり、copy の GameObject は残ったが、その `sharedMaterial` と `sharedMesh` は `== null` になった（確認点は `Release` の 5 frame 後）。
- **製品の backend:** 製品の `UnityContentDirectoryBackend` で同じ directory を登録し、同じ entry で `InstantiateAsync` を 2 回続けると、1 回目は成功し、2 回目は上の 1 つ目と同じ例外で失敗した。1 回目の copy は無事だった。backend は load のたびに root の entry が持つ同じ `Loadable` のインスタンスで `LoadAsync` を呼んでいた（直す前の観測）。
- **直した後の製品の backend（2026-12-17、U12）:** backend が load のたびに `LoadableObjectId` から新しい `Loadable<Object>` を作る形にした後、実 integration の fixture の同じ entry の prefab で次が通った（6000.6.9f1、Domain Reload 無効の Editor、test の限定 run と全 EditMode の回帰）: native の load の途中の再要求（2 つ目の委譲の入口で 1 つ目の task が未完了だった事を記録して確かめた）、`InstantiateContentAsync` の 2 回、Load の handle と Instantiate の両方の順、型の不一致（`TypeMismatch`）の後始末、resident cache から copy と逆順、取消の直後の再要求と遅れた cleanup。どれも、片方を離した 10 frame 後に残る側の material・texture が `!= null` だった。最後の handle を離すと prefab・material・texture は 2 frame の内に、cache の追い出しの後は 1 frame の内に `== null` になり、その後の load し直しと close は成功した。
- **含意:** `Loadable` のインスタンスは、載っている間の参照を 1 つしか表さない。同じ asset を同時に複数の持ち手で持つには、持ち手ごとに id から別のインスタンスを作るか、1 つの load を持ち手の間で共有する。`Instantiate` した copy は元の asset の mesh・material・texture を共有するので、copy が残る間は元の asset の参照を離さない。

測っていないもの（結果を変えうる）: Player、Domain Reload 有効の Play、Scene の load、sub-asset、archive（`UseArchive`）、Unity の他の版。load の途中の 2 回目の load と製品の `AssetManagement` の入口は、直した後に上の行で測った。

## 取消した load の遅れた cleanup が走らない（Editor、6000.6.9f1、直す前の session）

直す前の `ContentDirectorySession` は、取消された load の native の task を `Preserve()` して `AttachExternalCancellation` で待ち、取消の後の cleanup がもう一度 await していた（2026-12-16、U12 の Phase B で見つけた）。製品の backend の load は `async UniTask` で、その source は continuation を 1 つしか持てない。`Preserve()` の `MemoizeSource` は完了の前の `OnCompleted` を元の source へそのまま渡すので、2 回目の await が `InvalidOperationException: Already continuation registered, can not await twice or get Status after await.` になった。

- **Editor の eval での再現:** `async` の UniTask を `Preserve()` し、`AttachExternalCancellation` を付けて取消してから、`try { await op; } catch (Exception) { } finally { … }` の `async UniTaskVoid` で待つと、catch に上の例外が入り、finally が走らなかった。元の処理を完了させても何も起きなかった。`AttachExternalCancellation` を付けない対照では finally が走った（compiler の生成物は見ていない）。
- **帰結:** cleanup の finally の処理の数の戻しが走らず、drain と close が終わらなかった。遅れて届いた token を誰も解放しなかった。実 integration の test では、取消の直後の再要求の後に session を閉じられず、同じ Editor の process の後の test が登録（`A content directory is already registered in this process.`）で落ちた。Object・Scene・Instantiate の 3 経路が同じ形だった。
- **直した後（2026-12-17）:** session は native の task を 1 つの観測者だけが 1 回 await し、`UniTaskCompletionSource` への受け渡しの成否で持ち主を決める。`async UniTask` を返す fake の native の test（`ContentDirectorySessionTests` の取消の経路）で、3 経路それぞれの取消の後に native を完了させると、後始末が 1 回走って close が 600 frame の内に終わった。native の失敗の転送、取消の後の失敗、取消しない成功、結果を受けた後の取消も同じ test で通った。二重の await に戻した patch では、3 経路とも close が上限の内に終わらず失敗した。
- **同じ形で測っていないもの:** Addressables の経路の `AssetManagement.LoadBackendAssetDedup` も `async UniTask` の task を `Preserve()` して並行の呼出し側に await させる。code の読みだけで、実測していない。

## 環境の記録と、2 つの checkout の検査つきの計画（Editor、6000.6.9f1）

共有版と手元の環境を比べる検査つきの計画（[18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md#検査つきの計画現況)）を、製品の経路で通した（2027-01-02、PR #432、Unity 6000.6.9f1、StandaloneWindows64、描画なしの EditMode、1 台の PC）。checkout は同じ commit の 2 つの worktree で、`Library` は別々で import 済み。fixture は material 3 つと、そのうち 2 つが参照する texture 1 つ。driver の run は 2 回で、答えは同じだった。

- **編集の無い利用側:** 提供側が build・publish した共有版を取得した計画は、違い 0、上書き不要、build 0 回だった。環境の記録は 134 組で、script・package・設定の 3 種類が在った。
- **build の前後の環境:** `Full` の Content Directory の build の前と後で、環境の記録は同じだった（上の提供側の 2 回と、1 つの checkout で通す `BuildStandaloneSharedBaseTests` の 3 件）。記録は改行を揃えた hash なので、改行だけの書き換えは見えない。
- **`.meta` を置かずに同じ path へ作り直した asset:** 消した asset の path に、`.meta` を置かずに asset を作り直すと、Unity は消えた asset の GUID を使い続けた（上の test を書く時に 1 つの checkout で観測）。別の GUID の `.meta` と一緒に置くと、その GUID の asset になった（`ContentOverlayCheckedPlanTests.ReplacedAsset_IsNotResolved`）。GUID だけでは作り直しを見分けられない場合が在るので、中身の違いは file の hash で見る。前者の形を通す test は無い。

測っていないもの（結果を変えうる）: 別の PC、改行の設定が違う checkout、一度も import していない `Library`、上書きの登録とロード、`ProjectSettings/` を書く callback や package を持つ project。

測り直し: `tools/standalone-b-shared-base.ps1` と、名前の filter で `BuildStandaloneSharedBaseTests`。

## 確かめていないこと

- 増分 build cache の仕組みの全体（出力の file ごとの build instruction のハッシュで再利用を決め、Scene の鍵は Scene の file のバイトであることまでは、上の「製品の build 経路で作った上書きと、prefab を編集した後の差分 build」で trace から読み、Scene の `.meta` のバイトも鍵に入ることを「印の形と検知の鍵」で観察した。他の asset の種類の鍵、cache の置き場と寿命は確かめていない）。
- 別の PC・`Library`・Unity の版・target の間、archive（`UseArchive`、圧縮）。
- 同じ file を持つ 2 つの directory を両方登録した時に、どちらの directory の file を読んでいるか（中身が同じ file では見分けられず、上の節の推測を実測で確かめていない。中身が違う file では、後から登録した側の版が出た。「同じ id で中身の違う file を持つ 2 つの directory の登録（上書き）」）。
- 測っていないもの（結果を変えうる）: sprite atlas、共通物と固有物をまたぐ循環参照（6.6 は 1 file に合併する）、lightmap と lighting data（Scene に置いた prefab instance・nested prefab・prefab variant・`.obj` の model は、上の節で焼き込みと差分 build を測った）、asset の rename と Scene 以外の asset の移動（Scene の移動は上の節で測った）、script の code の変更、mesh・audio・FBX の sub-asset、import 設定と Graphics / URP の stripping 設定の違い。
- 実データ（SampleGame）での重複の量は、単位に分けた revision の 1 つの宣言（`spring-full`）の複製の表だけを測った（上の「SampleGame を単位に分けて出し、Play ボタンで遊ぶ」）。目的 build の間の重複と、上書きの重複は測っていない。同じ宣言の単位の間の id の衝突と重複は、上の「単位の間で id が同じで bytes の違う shader」で数えた。

## 測り直し

実測の harness は製品に残さず、git の commit `f632707a` の `unity/Assets/OneStarMaker/Tests/Editor/Spikes/ContentFileIdentity/` にある（PR #177）。その commit を別の worktree に取り出し、Editor を閉じた状態で次の 3 つを順に、別々の Unity process で実行する。record は `TestResults/cfi/<run id>/` に書かれ、第 2 process が全 build の棚卸しから判定を計算し直す。

```bash
pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Editor.Spikes.ContentFileIdentity.FileInventoryTests
```

```bash
pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Editor.Spikes.ContentFileIdentity.IdentityBuilds.FirstProcess
```

```bash
pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Editor.Spikes.ContentFileIdentity.IdentityBuilds.SecondProcess
```

2 つ目（13 build、約 6 分）は、XML を書いた後に Unity が終わらないことがある（[Harness README](../../tools/Harness/README.md) の「Unity終了時の既知native stallと調査の停止規則」）。その時は XML と record の終了行で読む。

登録の事実の harness は、git の commit `444651ed` の `unity/Assets/OneStarMaker/Tests/Editor/Spikes/SharedFileRegistration/` にある（PR #179）。同じく別の worktree に取り出し、Editor を閉じ、Enter Play Mode の Domain Reload を無効にした状態で、次の 3 つを順に、別々の Unity process で実行する。record は `TestResults/sfr/<run id>/record.jsonl` に書かれ、XML の合格は harness が最後まで動いたことだけを示す（答えは record の観測の行から読む）。

```bash
pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Editor.Spikes.SharedFileRegistration.RegistrationVerdictTests
```

```bash
pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Editor.Spikes.SharedFileRegistration.RegistrationBuilds.FirstProcess
```

```bash
pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Editor.Spikes.SharedFileRegistration.RegistrationRounds.SecondProcess
```

上書きの登録の事実の harness は、git の commit `a304963b` の `unity/Assets/OneStarMaker/Tests/Editor/Spikes/OverlayRegistration/` と、probe だけを持つ asmdef の `unity/Assets/OneStarMaker/Tests/Spikes/OverlayProbes/` にある（PR #182）。probe は test 制約の無い asmdef に置く（test 制約を持つ assembly は player の script の compile に入らず、build された component の script が解決されない）。同じく別の worktree に取り出し、Editor を閉じ、Active Build Target を StandaloneWindows64、Enter Play Mode の Domain Reload を無効にした状態で、次を順に、それぞれ別の Unity process で実行する。record は `TestResults/ovl/<run id>/` に process ごとに書かれ、XML の合格は harness が最後まで動いたことだけを示す（答えは record の観測の行から読む）。

```bash
pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Editor.Spikes.OverlayRegistration.OverlayVerdictTests
```

```bash
pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Editor.Spikes.OverlayRegistration.OverlayBuilds.FirstProcess
```

```bash
pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Editor.Spikes.OverlayRegistration.OverlayRounds.ClassFirst
```

3 つ目と同じ形で、`OverlayRounds` の `LifetimeFirst`・`ReadFirst`・`ControlClassFirst`・`ControlReadFirst` を 1 つずつ別の process で続ける（最初に行う観測だけが違い、どれも 2 つ目の同じ出力を読む）。登録か load を Unity が拒否した時だけ、`BaseAloneFirst`・`OverlayAloneFirst` で単独の登録での成否を確かめる。補助の判定 code（`OverlayVerdict`）は、対照の順の class を上書きの版が出る前提で読むので、再利用する時は載った版の class と値で読むように直す。

Windows の Player での上書きの登録の harness は、git の commit `b101b382` の `unity/Assets/OneStarMaker/Tests/Editor/Spikes/PlayerOverlay/`（build・Player の起動・判定の写像）と、test 制約の無い 2 つの asmdef の `unity/Assets/OneStarMaker/Tests/Spikes/PlayerOverlayProbes/`（probe）・`unity/Assets/OneStarMaker/Tests/Spikes/PlayerOverlayRunner/`（Player の中で登録と観測をする runner）にある（PR #209）。同じく別の worktree に取り出し、Editor を閉じた状態で、次の 3 つを順に、別々の Unity process で実行する。record は `TestResults/pov/<run id>/` に Player の process ごとに書かれ、第 2 process の `verdict-second.json` は補助の判定で、答えは record の観測の行から読む。

```bash
pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Editor.Spikes.PlayerOverlay.PlayerOverlayVerdictTests
```

```bash
pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Editor.Spikes.PlayerOverlay.PlayerOverlayBuilds.FirstProcess
```

```bash
pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Editor.Spikes.PlayerOverlay.PlayerOverlayLaunch.SecondProcess
```

2 つ目（base・Player・上書きの build、約 8 分）は、上の「test の中の Player の build と Project Auditor」のとおり `step.json` が `failed` になりうるので、XML（total 1 以上、failed 0、root `Passed`）で読む。XML の後に Unity が終わらないこともある（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）。Player の構成を変えて測り直す時は、`PlayerOverlayProjectScope` が build の間だけ設定して戻す scripting backend と managed stripping の値と、`PlayerOverlayBuilds` の `BuildPlayerOptions`（`options`・`extraScriptingDefines` 等）を変え、起動の引数（`-batchmode` と `-logFile`）は `PlayerOverlayLaunch` で変える。変えた構成は record の先頭に出るので、測った範囲をそれに合わせて書く。答えが Editor と違った時に host と runner を分ける Editor の対照は、同じ folder の `PlayerOverlayEditorControl` にある（S4-0 では答えが同じだったので走らせていない）。

UICommon を Player の build から外した時の strip の観測は、製品の test の `OneStarMaker.Tests.Editor.Build.PlayerKindEndToEndTests`（`[Explicit]`）で取り直せる。Editor を閉じ、環境変数 `S41_RUN_ID` を同じ値にして、`pwsh tools/run-tests.ps1 -Filter 'OneStarMaker.Tests.Editor.Build.PlayerKindEndToEndTests.BuildPlayable$'`（build）と、同じ形の `LaunchPlayable$`（起動）を順に、別々の Unity process で実行する（`-Filter` は正規表現の部分一致なので末尾に `$` を付け、XML の total が 1 であることを確かめる）。record は `TestResults/s41/<run id>/` に書かれ、答えは record の Player の log と game の log の行から読む。

遊べる Player に製品の口で上書きを重ねる観測は、判定の driver `tools/s42-player-overlay.ps1` で取り直せる。driver は実機の検証の基盤（[Harness README](../../tools/Harness/README.md) の「実機の検証の scenario」）の上の scenario で、Editor を閉じて `pwsh tools/s42-player-overlay.ps1 -RunId <id>` を実行すると、基盤が 2 つの検証用の checkout（X と Y、それぞれの `Library`）を対象の commit で用意し、X の build と比較、X から Y への写し、Y の install と各 case を 1 つずつ別の Unity process で走らせる（`SampleGame.Tests.Editor.Build.PlayerOverlayEndToEndTests`、`[Explicit]`）。手で作った worktree を `-XRoot <X> -YRoot <Y>` で渡す時は、先に `tools/Harness/scenario-checkout.ps1 register` で登録する。編集を伴う case は Unity の起動の前に `unity/Assets/SampleGame/Tests/Editor/Build/PlayerOverlayEdits/` の patch を当て、case の後に基盤が HEAD へ戻すので、次の case は clean から始まる。基盤の外で Unity を開いて URP の global settings などが書き換わった checkout では、driver は戻さずに止まる（実行の担当が戻してから走らせる）。driver は合否を判定せず、答えは `TestResults/s42/<run id>/` の record・Player の log・game の log・画像から読む。「スタート」の押下は判定の担当が画面を見て行う（case が Title の画像を取った後に待つ）。`-DryRun` は Unity を起動せずに patch の適用と戻しだけを確かめる。

load の後の登録の harness は、git の commit `329a0b1c` の `unity/Assets/OneStarMaker/Tests/Editor/Spikes/LateRegistration/`（fixture・build・round・補助の判定）と、probe だけを持つ asmdef の `unity/Assets/OneStarMaker/Tests/Spikes/OverlayProbes/`、driver の `tools/s44a-late-registration.ps1` にある（PR #220）。その commit の checkout で Editor を閉じて `pwsh tools/s44a-late-registration.ps1 -RunId <id> -Commit 329a0b1cea47f036313df49571992db957032643` を実行すると、実機の検証の基盤（[Harness README](../../tools/Harness/README.md) の「実機の検証の scenario」）が検証用の checkout をその commit で用意し、build の 1 process、15 の round、補助の判定を、それぞれ別の Unity process で走らせる。record は run の root の `evidence/` に process ごとに書かれる。補助の判定は参考で、答えは record の観測の行から読む。build の process は XML を書いた後に Unity が終わらないことがある（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）。

登録の寿命の harness は、git の commit `d7b9dc99` の `unity/Assets/OneStarMaker/Tests/Editor/Spikes/RegistrationLifetime/`（build・probe・trigger）と、driver の `tools/s44c-registration-lifetime.ps1`、Domain Reload を有効にする固定 patch の `tools/s44c-domain-reload-on.patch` にある（PR #226）。その commit の checkout で全ての Unity Editor を閉じて `pwsh tools/s44c-registration-lifetime.ps1 -RunId <id> -Commit d7b9dc992afe2584854f9d9328c6a2ef669add84` を実行すると、実機の検証の基盤（[Harness README](../../tools/Harness/README.md) の「実機の検証の scenario」）が検証用の checkout をその commit で用意し、build の 1 process（batch）と 15 の round（窓のある Editor）を、それぞれ別の Unity process で走らせる。Script Changes While Playing（user の `EditorPrefs`）は Compile の round の間だけ変え、round の終わりに元の値へ戻す。record は run の root の `evidence/` に process ごとに書かれ、答えは record の観測の行から読む（補助の判定 code は無い）。build の process は XML を書いた後に Unity が終わらないことがある（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）。

同じ revision の単位を load の後に足す harness は、git の commit `5f82c515` の `unity/Assets/OneStarMaker/Tests/Editor/Spikes/UnitAppend/`（fixture・build・round・補助の判定）と、probe だけを持つ asmdef の `unity/Assets/OneStarMaker/Tests/Spikes/OverlayProbes/`、driver の `tools/s44b0-unit-append.ps1` にある（PR #236）。その commit の checkout で Editor を閉じて `pwsh -NoProfile -File tools/s44b0-unit-append.ps1 -RunId <id> -Head 5f82c51575f4c144dabfcf228cc86f660ec8820f` を実行すると、実機の検証の基盤（[Harness README](../../tools/Harness/README.md) の「実機の検証の scenario」）が検証用の checkout をその commit で用意し、build の 1 process、24 の round、補助の判定を、それぞれ別の Unity process で走らせる（`-DryRun` は Unity を起動せずに case の列を通す。`-Only` で case を選ぶ時は、配列で受けるので PowerShell の中から `& ./tools/s44b0-unit-append.ps1 -RunId <id> -Only <case>,<case>` で呼ぶ）。record は run の root の `evidence/` に process ごとに書かれる。補助の判定は参考で、答えは record の観測の行から読む。build の process は XML を書いた後に Unity が終わらないことがある（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）。

製品の経路で単位を作って載せる観測は、製品の test の `OneStarMaker.Tests.Editor.ContentUnits.ContentUnitCases`（`[Explicit]` の `Build`・`Acquire`・`R1`・`R2`）と、test 制約の無い probe の asmdef `unity/Assets/OneStarMaker/Tests/ContentUnitProbes/`（Player の target の content build に probe の script を載せるため）、driver の `tools/s44b1-content-units.ps1` で取り直せる。Editor を閉じて `pwsh -NoProfile -File tools/s44b1-content-units.ps1 -RunId <id> -Head <commit>` を実行すると、実機の検証の基盤（[Harness README](../../tools/Harness/README.md) の「実機の検証の scenario」）が検証用の checkout X をその commit で用意し、`Build` → `Acquire` → `R1` → `R2` を 1 case ずつ別の Unity process で走らせる。`R1`・`R2` の前に fixture の payload の source を消す patch（`unity/Assets/OneStarMaker/Tests/Editor/ContentUnits/source-cutoff.patch`）を当て、case の後に基盤が HEAD へ戻す。取得元・cache root・record は外部 root の下（取得元 `o`、cache `a`・`b`、`rec/<case>.json`）に書かれ、record は run の root の `evidence/` にも写される。driver は合否を判定せず、答えは record の観測の値から読む（S4-4b-1 で使った導出の規則は、git の commit `522b9abbbc6081812ceacbb00734af184987b5df` の S4-4b-1 の HANDOFF の §5 にある）。止まった run は同じ `-RunId` と `-Only <case>` で続け、`-DryRun` は Unity を起動しない。`Build` の process は XML を書いた後に Unity が終わらないことがある（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）。fixture の固定値（probe の値、texture の幅・高さと pixel の式、GUID）は `ContentUnitFixture` の定数と fixture の asset が正である。

要求の時点で単位を取得して足す観測は、製品の test の `OneStarMaker.Tests.Editor.ContentUnits.ContentUnitDemandCases`（`[Explicit]` の `Build`・`Acquire`・`R1`・`R2`・`R3`）と、上と同じ fixture・probe の asmdef・source を消す patch、driver の `tools/s44b2-content-unit-demand.ps1` で取り直せる。Editor を閉じて `pwsh -NoProfile -File tools/s44b2-content-unit-demand.ps1 -RunId <id> -Head <commit>` を実行すると、実機の検証の基盤（[Harness README](../../tools/Harness/README.md) の「実機の検証の scenario」）が検証用の checkout X をその commit で用意し、`Build` → `Acquire` → `R1` → `R2` → `R3` を 1 case ずつ別の Unity process で走らせる。`R1`・`R2`・`R3` の前に source を消す patch を当て、case の後に基盤が HEAD へ戻す。取得元・cache root・record は外部 root（環境変数 `S44B2_ROOT`）の下（取得元 `o`、cache `a`・`b`・`c`、`rec/<case>.json`）に書かれ、record は run の root の `evidence/` にも写される。driver は合否を判定せず、答えは record の観測の値から読む（S4-4b-2 で使った導出の規則は、git の commit `9b91e1a4ea668cc7a888c5e38404f962b74fa331` の S4-4b-2 の HANDOFF の §5 にあり、`ProbeState` の実体の読み方の確定（追加の前に保持した物で読む）は commit `336f2005a6445514646f3034ce7c3c6bcf554237` の同じ HANDOFF の §7 の DR-1 にある）。止まった run は同じ `-RunId` と `-Only <case>` で続け、`-DryRun` は Unity を起動しない。`Build` の process は XML を書いた後に Unity が終わらないことがある（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）。

起動の key から単位の revision を始める観測は、製品の test の `OneStarMaker.Tests.Editor.ContentUnits.ContentUnitEntryCases`（`[Explicit]` の `Build`・`Start`）と、上と同じ fixture・probe の asmdef・source を消す patch、driver の `tools/s44b3-content-unit-entry.ps1` で取り直せる。Editor を閉じて `pwsh -NoProfile -File tools/s44b3-content-unit-entry.ps1 -RunId <id> -Head <commit>` を実行すると、実機の検証の基盤（[Harness README](../../tools/Harness/README.md) の「実機の検証の scenario」）が検証用の checkout X をその commit で用意し、`Build` → `Start` を 1 case ずつ別の Unity process で走らせる（`-Head` を省くと driver のある checkout の HEAD）。`Start` の前に source を消す patch を当て、case の後に基盤が HEAD へ戻す。取得元・cache root・record は外部 root（環境変数 `S44B3_ROOT`）の下（取得元 `o`、cache `a`、`rec/<case>.json`）に書かれ、`Build` は publish した `revision.json` と head の生の bytes を record の隣に複製する。record と複製は run の root の `evidence/<case>/<試行>/` にも写される。driver は合否を判定せず、答えは record の観測の値から読む（S4-4b-3 で使った導出の規則は、git の commit `49b4664b509f5c9f3a3ffc10f87b07bc3aa2ee97` の S4-4b-3 の HANDOFF の §5 にある）。止まった run は同じ `-RunId` と `-Only <case>` で続け、`-DryRun` は Unity を起動しない。`Build` の process は XML を書いた後に Unity が終わらないことがある（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）。

単位の base に上書きを重ねる観測は、製品の test の `OneStarMaker.Tests.Editor.ContentUnits.ContentUnitOverlayCases`（`[Explicit]` の `Build`・`E1`〜`E4`）と、上と同じ fixture・probe の asmdef、同じ folder の固定 patch 3 つ（`overlay-edit-texu1-groupdata.patch`・`overlay-edit-texcommon.patch`・`overlay-cutoff-u2.patch`。E3 は後の 2 つを重ねる）、driver の `tools/s44b4-content-unit-overlay.ps1` で取り直せる。Editor を閉じて `pwsh -NoProfile -Command "& ./tools/s44b4-content-unit-overlay.ps1 -RunId <id> -Head <commit>"` を実行すると、基盤が checkout X を用意し、`Build` → `E1` → `E2` → `E3` → `E4` を 1 case ずつ別の Unity process で走らせる（`-Only` に case の列を渡す時は `-Command` の形にする。`-File` では列が 1 つの文字列になり、基盤が未知の case の名前として拒む）。取得元・目的 build の公開・case ごとの cache root・record は外部 root（環境変数 `S44B4_ROOT`）の下（取得元 `o`、目的 build `w`、`rec/build.json` と `rec/<case>.jsonl`）に書かれ、record は run の root の `evidence/<case>/<試行>/` にも写される。E の record は 1 行 1 JSON の追記で、要求の開始の行はその時点で file に残る。driver は合否を判定せず、答えは record の観測の値から読む（S4-4b-4 で使った期待と答えの写し方は、git の commit `a492dd799ac60b23566f5c607f494ded66a25d8b` の S4-4b-4 の HANDOFF の §2.7 と §5 にある）。同じ PC で Unity の test の process を同時に 2 つ走らせない（定数の revision を使う fixture どうしが、同じ Windows user の全 process で共有する file lock で干渉した。S4-4b-4 の判定 C の観測）。

SampleGame を単位に分けて出し Play ボタンで遊ぶ観測は、製品の `SampleGameUnitReleaseBatch` と SampleGame の Editor の probe（`SampleGame.DependOnAll.Editor.Verification.SampleGameUnitPlayProbe`）、driver の `tools/s44b5-samplegame-units.ps1` で取り直せる。Editor を閉じて `pwsh -NoProfile -File tools/s44b5-samplegame-units.ps1 -RunId <id> -Head <commit>` を実行すると、実機の検証の基盤（[Harness README](../../tools/Harness/README.md) の「実機の検証の scenario」）が検証用の checkout X をその commit で用意し、`E1`（batch の実 build）→ `E2E4`（窓のある Editor で E2〜E4 を続ける）→ `Cleanup`（Editor を開く前に書いた管理する file を書く前へ戻す）を走らせる。record と証拠は run の root の `driver.jsonl`・`base/`・`evidence/` に書かれ、driver は合否を判定しない（S4-4b-5 で使った期待と答えの写し方は、git の commit `888e920d087bcaf476ebf99afefa69b9a7affa8c` の S4-4b-5 の HANDOFF の §2.5・§2.7・§5 にある）。`E1` の batch の process は結果 file を書いた後に Unity が終わらないことがある（[Harness README](../../tools/Harness/README.md) の既知の終了 stall）。

同じ `Loadable` を載せたまま load し直す観測は、harness を残していない。Editor の eval で、上の fixture を作って `BuildPipeline.BuildContentDirectory`（`BuildCompression.Uncompressed`、`BuildContentOptions.None`、出力は `Assets/` の外）で build し、元の asset を消してから、環境変数 `SAMPLEGAME_CONTENT__RUNTIMEMODE` を `addressables` にして Play に入り、各 case を UniTask の 1 つの流れで走らせて結果を `AppDomain` の data に書いた。製品の backend は internal なので reflection で作って呼ぶ。Play を出た後に環境変数を戻す。
