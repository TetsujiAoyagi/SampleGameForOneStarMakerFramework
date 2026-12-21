# K1a: Scene の寿命の中核を、製品に配線せずに C# で作り、.NET の上で順を総当たりして確かめる

## 0. メタデータ

- type: `slice`
- status: `C`（判定 C は GO（2026-12-21。§7）。全回帰ゲートは通過（`4cb4355a`。1 件の失敗を既知の失敗として受容した。§7）。次は Phase D。発見 C は収束した（1 巡目の D1 は `3d5789ef` で閉じた）。revision 5 の実装の元は `ebad6c55`。revision 4 の実装は `ce7ac7f8`）
- branch: `claude/scene-kernel-k1a`（PR の base は `develop`）
- workflow task: `scene-k1-kernel`（2026-12-20 に `start` 済み）
- implementation base commit: `58012ddf`（2026-12-20 の `origin/develop`。PR #313 のマージの後）。code の事実と行番号はこの commit の値
- implementation head commit: `3d5789ef1825647000777530b936892527b73420`
- A3 凍結記録（revision 5）: 承認者 owner（root）、2026-12-21、対象 revision 5（この凍結版の commit。SHA は tree の外で渡す）。根拠: owner の指示「外部レビューしてblockerなし / 凍結しよ」。外部計画レビューは 2 巡（`f2ef618c`・`3a1011bb`）で、最後の巡に阻害の指摘が無い
- A3 凍結記録（revision 4。revision 5 の凍結で置き換わった）: 承認者 owner（root）、2026-12-20、対象 revision 4（この凍結版の commit。SHA は tree の外で渡す）。根拠: owner の指示「外部レビューきてBlockerなし / 君自身がPhaseCで問題なく判断できるとしたら凍結しようか」。外部計画レビューは 3 巡（`30f5f813`・`08d49091`・`73f4c53e`）で、最後の巡に阻害の指摘が無い。条件の「判定 C が問題なく判断できるか」は、主担当が §5.1 の「凍結の前の判定 C の判断可能性の点検」で確かめた
- risk: `normal`。理由: 製品の振る舞いを変えない（中核は製品から呼ばれない。§2 の I1）。公開 API・asmdef・`SceneState`・既存の寿命の code を変えない。中核に誤りが残っても、製品には届かない。ただし検査そのものがこのスライスの対象なので、独立レビューと証拠の監査を省く代わりに、検査の健全性（探索器の鍵の網羅、到達の目標、中核の無い状態で全部が赤になる事、再入の探索）を受け入れ条件にした（AC-6・AC-9・AC-10）。中核を製品へ配線する K2 は `high` にする
- owner: root（依頼者）
- created: 2026-12-20
- expires: 2027-02-28、または置き換える revision。期限時は owner が更新・廃止を判断する
- harvest to: 中核と検査そのものは製品の code と tool として残る。恒久の説明は `tools/SceneKernelOfflineTests/README.md`（このスライスで作る。公開面の `tools/**/README.md`）。結果（判断点の記録、探索の所要と規模、K1b・K2 への入力）は `docs/handoff/SCENE_SYSTEM_PROGRAM.md` §9 の、研究の文書の §11 を移した K の段の行へ移す。§11 がまだ program へ移っていなければ、program §9 の SS-5 の段の後続の入力として書く。`unity/Assets/Docs/Architecture/` は変えない（契約を変えないため）
- Phase A snapshot の取得案内・状態: 不要（Git の外の補助 file、機械向けの期待値 file、照合 script を使わない。§5 の「判定 C の照合 script の方式」）
- Phase B result snapshot の取得案内・状態: 不要（発見 C・判定 C は commit で固定する。Git の外の入力を使わない）
- evidence bundle の取得案内・状態: 判定 C の bundle（base `58012ddf` / head `3d5789ef`、task `scene-k1-kernel`）。取得案内は、判定 C の worktree の git の管理外の手元層に置いた K1a の判定 C の取得案内（進行役が持つ。reference と packageSha256 はそこにだけ書く）。状態: local（evidence stage、2026-12-21）。判定 C の判断担当が fetch して `passed` を得た copy で判定した（§7）。保持は task の終了 + 30 日
- C' blind bundle の取得案内・状態: 対象外（`risk: normal` で独立レビューと証拠の監査を省く。§5）
- 引継ぎ票:
  - 次の Phase・役割: Phase D（保存・引渡し・harvest・owner のマージ判断）。判定 C は GO、全回帰ゲートは通過（どちらも §7）。証拠の監査は省略（`risk: normal`）。外部実装レビューは `ebad6c55` で阻害なしで完了している
  - 次の作業: [Phase D の保存・引渡し確認](../../.agents/skills/osm-workflow/references/review-evidence.md#phase-d-の保存引渡し確認)（判定 C の bundle。全回帰ゲートと切り分けの原本は `osm-k1a-ev/runs/gate`・`triage-head`・`triage-base`・`gate-crashdump`）、§0 の harvest、HANDOFF の削除、owner のマージ判断。**harvest では、§7 の全回帰ゲートの欄の「harvest で足す文」を、develop の `docs/handoff/PLAY_CONTENT_RESOLUTION_PROGRAM.md` の「BuildSystem 側の入力」の行へ足す（受容の条件 4。マージの前に済ませる）。** マージする head が `4cb4355a` から変わる時は、flow.md の「通過の後に head が変わった時」で差分を点検する（文書と HANDOFF だけなら流し直さない）
  - 読む範囲: §0、§6（結果の要約）、§7、§9
  - 必要な権限: Artifact Storage の通常操作（fetch・promote・inspect）、git の commit。資格情報は要らない
  - 停止規則: §2.4
  - 引き渡さないもの: B の session の会話、B が試した誤りの patch（判定 C は §5 の言明から自分で書く）。B の run は判定の入力ではない
  - 運用の条件（Phase C〜D の進行役が足した。2026-12-21）: owner はリモートからしか答えない。担当は確認を求めず、停止規則で止まって最終メッセージに理由を書く。他の担当を起こさない。PR の状態ブロックの更新と push は進行役だけが行う（担当は記録 commit を切るまで）。外部実装レビューは `ebad6c55` を読んで阻害の指摘なしで完了しており、待たない。記録 commit では implementation head 欄を SHA のまま残す
  - 判定 C の役割の分け方: 判断担当（patch・一時の csproj を書き、静的な検査・code の読み・照合をして判定を書く）と実行担当（凍結したコマンドだけを流す）を別の session にし、どちらも発見 C と別の session にする。Unity の run は `tools/Harness/watch-unity-run.ps1` 越しに起こし、既知の終了 stall は `tools/Harness/README.md` に従う

### この文書の入力

研究の文書 `docs/handoff/SCENE_SYSTEM_ARCHITECTURE_STUDY.md`（PR #315、未マージ。branch `claude/scene-architecture-study`、head `159c1646`。以下「研究」）の §6（推奨する設計）、§9（モデルと検査）、§11.2（K1 の進め方）、§14（外部のレビューの採否と反例）と、Python のモデル `tools/Research/SceneKernelModel/`（同じ head）を A0 の入力にした。PR #315 は未マージなので、B が要る規則・表・検査・反例は全部この文書の本文へ写した。B は研究とモデルを読まなくてよい。写した物と研究が食い違えば、この文書が正である（研究を直すのは PR #315 の側で、このスライスは PR #315・#309・#310 を変えない）。

書き分け: 〔事実〕= base の code・文書で確かめた事。〔研究〕= 研究とモデルが示した事で、本書は取り直していない物。〔推論〕= 導いたが確かめていない事。

## 1. 目的と対象外

- 目的: Scene の寿命の判断（生成・前進・撤去・取消・失敗・閉鎖）を、Unity に依らない 1 つの中核（取り消されない事実、対になった段、親・子・名前の枠だけを読む guard、再入しない 1 本の進行）として C# で書き、製品に配線しないまま、その規則の組が C# の上でも組み合わせごとの例外を足さずに成り立つかを、完了の順の総当たりと契約の例で確かめる。結果を見て、owner が中核を製品へ配線する段（K2）へ進むか、打ち切るかを決められるようにする。
- 利用者: (a) owner。このスライスの結果で、K2 へ進むか・打ち切るかを決める。(b) Scene System を変更する担当（人と AI）。中核と検査を、現行の実装との突き合わせ（K1b）と配線（K2）で使う。ゲーム開発者の操作は無い（製品の振る舞いを変えないため）。
- 対象外:
  - 製品への配線（`SceneDirector`・`SceneBase`・`IScenes` から中核を呼ぶ事）。K2 が持つ。
  - 現行の `SceneDirector` との突き合わせ（同じ入力列で今の実装を動かして観測を記録し、中核の効果と比べる事）。K1b が持つ（§2 のスライス分割の判断）。
  - 契約の変更 Δ1・Δ4・Δ5・Δ6・Δ7 の採否。中核は研究の設計のとおり Δ を含む形で書く（§2.3）が、製品の契約は変えない。採否は K2 の A0 の実測の後に owner が決める。
  - 一様な入れ子の撤去の順（研究の `uniform`）。最初の配線で採らない順なので、中核は今の順（`root_last`）だけを持つ。K4 が持つ。
  - 実体の解放を枠へ渡して遅らせる形（研究のモデルの `detach`）、解放の再試行、隔離を解く操作、予算で持つ形。K3・K4 が持つ。
  - streaming の将来の要件（依存やロードの単位を bake の時に確定する形）。研究 §11.2 のとおり K1 では解かない。
  - 新しい asmdef。中核の source は既存の Runtime の assembly に置く（研究 §6.11）。engine を参照しない独立の asmdef へ移すかは K2 で決め、owner の承認を要る。
  - 研究の文書と `tools/Research/SceneKernelModel/` の削除。研究の harvest（PR #315 の側）が持つ。
- 現況:
  - 寿命を進める今の機構は `SceneDirector` の部分 class 群（`SceneDirector*.cs`、合計 6,336 行）に在る〔事実: `wc -l`〕。研究は、個体を終わらせる手順が 6 本在り、外からの出来事を印として置いて await の後で読み直す形が、SS-1〜SS-4a の差し戻しの共通の原因だと診断した〔研究 §2〕。
  - 研究の中核の Python のモデルは、15 シナリオ × 撤去の順 2 つを全探索して違反が無く、契約の例 11 件が期待と合い、変異 32 個が全部検出された〔研究 §9.2・§9.6〕。ただし初版は外部のレビューに 10 件の誤りを指摘され、全部を局所の規則で直した〔研究 §14〕。C# の中核は 1 行も無い。
  - `SceneState`（14 値）と、その遷移の許可表を持つ `SceneLifecycleManager` は、`System` と `System.Diagnostics` だけを使う〔事実: `SceneState.cs`、`SceneLifecycleManager.cs:1-4`〕。.NET の project から source を link して使える。
  - Runtime の source を link して Unity なしで検査する .NET の project の前例が在る（`tools/ContentResolutionOfflineTests/`。`OutputType` は `Exe`、`net8.0`、`LangVersion` 9.0、`Compile Include` で Runtime の source を引く）〔事実〕。CI は `.github/workflows/offline-checks.yml` の `dotnet-offline-tests` の matrix で、各 project を `dotnet run -c Release` で流す。job の上限は 20 分〔事実: 同 file の 81〜102 行〕。
- UC ごとの利用者の入力: なし（利用者の操作が無い）。担当が検査を走らせる操作は、引数なしの `dotnet run -c Release --project tools/SceneKernelOfflineTests/SceneKernelOfflineTests.csproj` の 1 つで、シナリオ・予算・期待は全部 code の中の宣言から決まる（開発時の宣言）。`--only <検査の id>` は判定 C の patch の run と、原因を絞る時だけに使う任意の引数である。

## 2. 意思決定と受け入れ境界

### 2.0 決まった事

- このスライスが答える問い: **研究の中核の規則の組（§2.3）を C# で書いた時、組み合わせごとの例外を足さずに、完了の順の総当たり・契約の例・hook の中の await の地図の全部で期待どおりに振る舞い、規則を 1 つ壊した中核をこの検査が必ず赤にするか。**
- スライス分割の判断（A1 の終わり）: **分割する。** 研究 §11.2 の K1 は、(1) 中核を書いて規則の組が C# の上で保てるか、(2) 現行の `SceneDirector` を完了の順を握って決定的に動かし、観測を記録できるか、(3) 順の総当たりが現実的な時間で終わるか、の 3 つの未知を 1 つに持っていた。(1) と (3) は .NET の上だけで答えが出る。(2) は Unity の EditMode の上の問いで、今の Director は撤去の途中で `UniTask.Yield()` を使う（`SceneDirector.TreeClosure.cs:549,596`、`SceneDirector.Loading.cs:408`〔事実〕）ので、frame を跨ぐ順の制御が成り立つかが独立に失敗しうる。検証の層も変わる理由も違うので分ける。順は (1)(3) を先にする。研究の最初の判断点（隔離と再生成の反例を、共通の規則のまま直せるか）は (1) に在り、ここで打ち切りなら (2) の費用を払わずに済むからである。(2) は **K1b** とし、問いは「現行の `SceneDirector` を、偽の factory と偽の実体の I/O で、完了の順を握って決定的に動かし、K1a の中核と同じ入力列で観測（hook の順、`SceneState` の通知、要求と Remove の結果）を記録して、契約の変更 Δ を除いて一致するか」である。K1b は K1a の GO の後に、自分の HANDOFF を切って始める。**K2 は K1b の後に限る**（研究 §11.2 の、現行との突き合わせを配線の前に行う順は変えない）。研究 §11.2 の確かめる事の 1・3・4・5・6 は K1a、2 は K1b が持つ。提供する保証と優先順位は変わらないので、主担当が決めた。program への反映は §0 の harvest のとおり。
- revision 5 の理由: revision 4 の実装（`ce7ac7f8`）への外部実装レビュー 2 通（PR #316 のコメント、2026-12-20）が、凍結した予算の 1 歩外で、個体を見る順に依る反例 2 つと、`Dispose` の後に段が始まる順、C1 の比較の抜けを示した。計画の時の総当たりで、止まる順も 1 つ見つかった。規則（R6・R7・枠の guard・枠の順）が変わるので Phase A を開き直した。目的・利用者・問い・責務の配置は変えない。採否は §5.1。
- risk と工程: `risk: normal`（§0）。独立レビュー（C' の前半）と証拠の監査（C' の後半）を省く。構造・契約のレビュー（発見 C）、判定 C、全回帰ゲートは行う。
- 判定 C の照合 script: 使わない。判定は .NET の program の出力の行と終了コードを、判定 C の担当が読む。

### 2.1 進める最低条件

**不変条件（起きてはいけない事）**

- **I1 製品の振る舞いを変えない。** 主張: このスライスの後も、Unity の上の製品のどの経路も中核の code を実行しない。既存の製品の file を 1 つも変えない。
  - 崩しうる経路: (a) 中核は Runtime の assembly の中に在るので、同じ assembly の製品の code（`SceneDirector` 等）は `internal` の型を参照できる。(b) Unity が属性・派生で自動に実行する経路: `[RuntimeInitializeOnLoadMethod]`、`[InitializeOnLoad]`（Editor）、`MonoBehaviour`・`ScriptableObject` の派生、`[SerializeField]` の型としての使用。(c) static constructor と static の field の初期化の副作用（型が読まれた時に走る）。(d) 名前による型の検索（`Type.GetType`、`Activator.CreateInstance`）で中核の型を作る経路。(e) link する既存の file（`SceneState.cs`・`SceneLifecycleManager.cs`）を、.NET で compile するために書き換える事。(f) `Kernel/` の file の中で別の名前空間を宣言し、製品の `public partial class`（例: `SceneDirector`、`SceneDirector.cs:34`）の続きを書く事（file は `Kernel/` に在り、文字列 `SceneSystem.Kernel` も外に出ないのに、製品の構築のたびに走る。A2 の指摘）。(g) `[assembly:]`・`[module:]` の属性、`ModuleInitializer`。(h) `.meta` が欠けて Unity が file を取り込まない事。
  - 探索した境界: (a)〜(c) と (e)〜(h) は、中核の folder と差分の静的な検査で塞ぐ（AC-1）。(d) は、base の Runtime の assembly に `Type.GetType` と `Activator.CreateInstance` の呼び出しが 1 つも無い事を確かめた〔事実: base で `Scripts/Runtime` の `*.cs` を検索して 0 件〕。Editor・Game の assembly の reflection は探していない（中核は `internal` なので、他の assembly からは名前で作れても型を使えない〔推論〕）。
  - 未確認: Unity の Player の build の stripping が、参照されない `internal` の型をどう扱うか（残っても実行はされない。I1 の主張には影響しない）。
- **I2 中核は Unity と UniTask に依らない。** 主張: 中核の source は、`UnityEngine`・`UnityEditor`・`Cysharp`（UniTask）を参照せずに compile でき、Unity の上と .NET の上で同じ source が同じ意味で compile される。
  - 崩しうる経路: `using UnityEngine`・`Debug.Log`・`UnityEngine.Assertions`・UniTask の型の使用。`#if UNITY_...` 等の条件付きの compile（.NET と Unity で違う code が通り、.NET の検査が Unity の上の code を見なくなる）。.NET 8 にだけ在る API（Unity の .NET Standard 2.1 に無い API）の使用は、Unity の上で compile できない側に崩れる。
  - 探索した境界: 前の 2 つは AC-2 で塞ぐ。最後の 1 つは、link した source を `netstandard2.1` の library としても build する事（AC-2 の (3)）と、判定必須の Unity の起点 filter の run（§5）で塞ぎ、全回帰ゲートの compile でも拾う。
- **I3 中核は、研究の設計の不変条件を破らない。** 主張: §2.3 の不変条件 1〜13 と、`SceneState` の写しの規則（§2.3 の S22・S23）が、§5 の探索の上限の中で、どの完了の順でも成り立つ。
  - 崩しうる経路: §2.3 の規則のどれかを C# に写し損ねる事。研究の初版は、検査が規則どうしの矛盾しか見ず、今の契約を知らなかったので、10 件の誤りを通した〔研究 §14〕。この形の穴は、契約の例（AC-4）で塞ぐ。今の実装との一致そのものは K1b で確かめる（I3 は今の実装との一致を主張しない）。
  - 探索した境界: 上限の中（§5 のシナリオの予算）。上限の外は何も言えない。revision 4 は、隔離が 1 回までの予算と、根だけを動かす予算しか持たなかったので、反例 3 つが上限の 1 歩外に在った。revision 5 は、3 個の名前の形を子の種類の全部の組で並べた `grid`（§5）を足して、手で選んだシナリオに依らない面を作る。4 個以上の名前の形と、`grid` より大きい予算は、今も何も言えない。
- **I4 検査は、誤った中核を通さない。** 主張: §5 の誤った実装の patch（規則を 1 つ壊した中核）のどれを当てても、名指しの検査が `FAIL` になる。
  - 崩しうる経路: 検査が中核の内部の値だけを読み、壊れた規則が同じ値も一緒に壊す（誤った理由と誤った結果が揃って通る。研究 §14 の 5 の形）。検査が観測の口（偽の port が記録した効果と結果）を読まず、中核の自己申告を読む事。
    探索器が状態を取りこぼす事: 重複を除く鍵が状態の欄を 1 つ落とすと、違う状態が同じ鍵になり、その先を探さずに `PASS` になる（`INCOMPLETE` も出ない）。初期状態しか見ない空振りの探索も、止まらないはずの形と、名指しされないシナリオを素通りする。再入（hook の同期の部分や効果の受け手からの API、段の開始の中の同期の完了）を探索に入れなければ、R3 を破る中核が通る（A2 の指摘）。
  - 探索した境界: 不変条件の判定は偽の port の記録から行い、中核の読み口（`KernelSnapshot`）を判定に使う検査は §5 の表に印を付けた。重複を除く鍵は、検査の側が中核の object の全部の field を reflection で機械的に並べて作り、欄を選んで書かない（§3）。シナリオごとに到達の目標を宣言し、届かなければ `FAIL` にする（AC-10）。中核の無い状態で全部の検査が赤になる事を判定で確かめる（AC-6 の P0）。探索の操作に同期の完了と同期の API を入れる（§5）。C1 の比較が黙って落ちる経路（revision 4 の実装は、再入のシナリオで再入の無い経路も比べていなかった）は、再入を持たないシナリオで比べた遷移の数を数えて塞ぐ（AC-10）。

**成立条件（起きなければならない事）**

- **E1** 中核が §3 の file に在り、§2.3 の規則 R1〜R7・段の表・guard の表・名前の枠・受理と需要の規則のとおりに、偽の port の上で個体を進める。
- **E2** §5 のシナリオ 57 件（名前つき 21 件と `grid` 36 件）の全探索が、全部 `PASS` で終わり、上限に当たった探索（`INCOMPLETE`）が無い。program 全体（E2〜E4 の全部）の所要が、この PC の Release の 1 回の run で 900 秒以内である。
- **E3** §5 の契約の例 21 件が、個体を前から見る中核と後ろから見る中核の両方で、全部期待と合う（`reentry_follows_creation_order` だけは、方向ごとに違う期待を持つ）。
- **E4** §5 の hook の中の await の地図 15 件が、全部期待（止まる / 止まらない）と合う。
- **E5** 隔離と再生成の反例（シナリオ `poison`・`mixed_inc_req`・`mixed_req_inc` と、契約の例 `quarantined_required_child`）が、閉じる規則を §2.3 の R7 の 2 つだけにしたまま通る。子の種類（必須・逐次・要求）と定義の順で分ける分岐が、閉じる規則と pump の中に無い。**これが研究の最初の判断点である**（§2.4 の停止規則）。
- **E6** CI の `dotnet-offline-tests` の matrix がこの project を流し、PR の head で通る。
- **E7** 中核は決定的である。同じ入力列を 2 回再生した中核は、同じ鍵と同じ効果の列に着く（探索の各状態で確かめる。目的レビューの指摘）。

### 2.2 受け入れ条件

| AC | 条件 | 検証する条件 | 失敗経路 |
|---|---|---|---|
| AC-1 | (1) `git diff --name-only <implementation base> <implementation head>` の file が、`unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/` の新しい file（各 `.meta` と、folder の `SceneSystem/Kernel.meta` を含む）、`tools/SceneKernelOfflineTests/` の file、`.github/workflows/offline-checks.yml`、`docs/handoff/` の本書だけである。`offline-checks.yml` の差分は、matrix への 1 行の追加と、`dotnet-offline-tests` の `timeout-minutes` を 20 から 30 にする 1 行だけである（それでも足りなければ §2.4 のとおり A へ戻す）。(2) `rg -n "SceneSystem\.Kernel" unity/Assets --glob '!**/SceneSystem/Kernel/**'` が 0 件。(3) `Kernel/` の中に `RuntimeInitializeOnLoadMethod`・`InitializeOnLoad`・`MonoBehaviour`・`ScriptableObject`・`SerializeField` が 0 件。(4) `Kernel/` の中の `static` の field は `readonly` か `const` で、static constructor が無い。(5) `Kernel/` の全部の `.cs` の名前空間の宣言が `OneStarMaker.Runtime.SceneSystem.Kernel` だけである。(6) `Kernel/` の中に `[assembly:`・`[module:`・`ModuleInitializer` が 0 件。(7) `Kernel/` の各 `.cs` と folder（`SceneSystem/Kernel.meta`）に `.meta` が在る | I1 | 製品の code が中核を参照する、Unity が自動に実行する、製品の partial class の続きを書く、既存の file を書き換える、`.meta` が欠ける、の各経路で (1)〜(7) のどれかが成り立たなくなる |
| AC-2 | (1) `tools/SceneKernelOfflineTests/SceneKernelOfflineTests.csproj` は `PackageReference` と `Reference` を持たず、Runtime から link する source は `SceneSystem/Kernel/*.cs`・`SceneSystem/SceneState.cs`・`SceneSystem/SceneLifecycleManager.cs` だけで、`dotnet build -c Release` が成功する。(2) `Kernel/` の中に `#if`・`#elif`・`#define` が 0 件。(3) `Kernel/*.cs` の **全部** が link されていて（下限）、同じ source の組を `TargetFramework` `netstandard2.1`、`LangVersion` 9.0 の library として build する（判定 C の担当が一時の csproj で行う。repo に足さない）と成功する | I2 | `using UnityEngine` か UniTask を足すと (1) の build が失敗する。条件付きの compile を足すと (2) が 1 件以上になる。.NET 8 にだけ在る API（例: `ArgumentNullException.ThrowIfNull`）は (3) の build が失敗する。link から漏れた file は (3) の下限で見つかる |
| AC-3 | program の引数なしの run が終了コード 0 で終わり、§5 のシナリオ 57 件の各 id に `PASS` の行（状態の数・遷移の数・C1 で比べた遷移の数・世代の上限で打ち切った枝の数・所要を含む）が在り、`INCOMPLETE` と `FAIL` の行が無く、出力の最後の所要の行が 900 秒以下 | E1・E2・I3 | 規則の写し損ねは、どれかのシナリオの `FAIL`（違反した検査の記号と、反例の手順）になる。探索が上限に当たれば `INCOMPLETE` になり、`PASS` と書かない |
| AC-4 | 同じ run で、§5 の契約の例 21 件の各 id に `PASS` の行が在る（1 件を前から・後ろからの 2 つの中核で流し、両方が期待と合う時だけ `PASS`） | E3・I3 | 期待と違う結果・理由・効果の順は、その例の `FAIL`（違った期待の文と、そこまでの手順）になる |
| AC-5 | 同じ run で、§5 の await の地図 15 件の各 id に、期待と一致した事を示す `PASS` の行が在る | E4・I3 | 止まらないはずの形が止まる、または止まるはずの形が止まらないと `FAIL` になる |
| AC-6 | 判定 C の担当が、§5 の誤った実装の patch の各々を implementation head に当て、`--only <名指しの検査>` で流した run が、終了コード 0 でなく、名指しの検査が `FAIL` である。P0（中核の API が事実を書かずに戻る）は、名指しを「全部のシナリオ・契約の例・await の地図」とし、引数なしの run で全部が `FAIL` である | I4・E7 | patch を当てても名指しの検査が `PASS` のままなら、その規則を検査が守っていない |
| AC-7 | 判定 C の担当が中核の code を読み、(1) 閉じる規則（R7 の (1)）が「遅らせた Remove が効く」「隔離された名前の、枠を取っていない個体が失敗する」の 2 つだけである、(2) 閉じる規則・進める規則・pump の中に、子の種類か定義の順を条件にする分岐が無い（段の表と guard の表の行としての子の種類の参照は、表の外の分岐に数えない）、(3) 個体の段の出口を始めるのが、進める規則の下りの枝の 1 箇所だけである、を確かめる | E5・E1 | 隔離と再生成の反例を、種類か順ごとの例外で直すと (1)(2) に、片付けの担い手を複数の箇所が決めると (3) に反する |
| AC-8 | PR の implementation head で、CI の `dotnet-offline-tests (SceneKernelOfflineTests)` の job が成功する | E6 | matrix に足し忘れる、CI の上で所要が job の上限を超える、Windows の runner でだけ落ちる、のどれでも job が失敗するか存在しない |
| AC-9 | 判定 C の担当が、`KernelScenarios.cs`・`KernelContractCases.cs`・`KernelHazards.cs` を §5 の表と 1 件ずつ照合し、定義・予算・世代の上限・到達の目標・入力列・期待（期待の文の全部の項）・await の相手と期待が一致する事を確かめる | E2・E3・E4 | 期待の項を code で省く、予算を下げる、await の期待を入れ替える、のどれでも表と食い違う |
| AC-10 | 同じ run で、各シナリオの宣言した到達の目標（§5）に全部届いた事を示す行が在り、E7 の決定性の検査に違反が無い。再入の探索を持たないシナリオ（`explore` の 53 件）の行で、C1 で比べた遷移の数（`c1=`）が遷移の数（`transitions=`）と等しい（等しくなければ program が `FAIL` にする） | E2・E7・I4 | 初期状態しか見ない探索、鍵が状態を取りこぼして枝を探さない探索は、目標に届かず `FAIL` になる。入力の再生で違う状態に着く中核は E7 で `FAIL` になる。C1 の比較を一部の遷移で落とした検査は `c1=` が足りず `FAIL` になる |

AC-3〜AC-5・AC-10 の run は 1 回で取る（同じ run の出力）。AC-10 の行には `key:covers_all_fields` と `key:budget_distinguishes` の `PASS` を含む。

合格例と不合格例（読み違えやすい所だけ）:

- AC-3 の所要: 合格は「この PC で Release、既定の並列で 1 回流した run の、最後の行の所要が 900 秒以下」。CI の上の所要は AC-8 が見るので、AC-3 には数えない。不合格は「`--only` で分けて流した run の所要の合計」で 900 秒以下と言う事。
- AC-7 の (2): 合格は、段の表の「必須の子の段の guard」が子の種類の欄を読む事（表の行である）。不合格は、pump か閉じる規則の中に `if (kind == Required && order == ...)` の形の分岐が在る事。
- AC-6 の `FAIL`: 合格は、名指しの検査の行が `FAIL` で出る事。process が stack overflow 等で落ちて行が出ない run は、赤と数えない（言明を変えずに patch を書き直す）。

### 2.3 中核の規則（研究 §6 から写した。B が実装する正）

用語: **個体** = 1 回の生成の単位（同じ名前の世代ごとに 1 つ）。**段** = 対になった準備と片付け。**事実** = 取り消されない入力。**pump** = 事実を受けて個体を進める唯一の実行者。**枠** = 名前ごとの排他。**port** = 段を実際に行う外の code（K1a では検査の偽物だけ）。

**概念と持つ物**

| 概念 | 持つ状態 | 責務 |
|---|---|---|
| 個体 | 段の位置（深さ、向き、進行中の段）、閉じた理由、閉鎖の根、Ready、終わりの理由、需要の数、遅らせた Remove、出口の要る段の集合、待っている要求と Remove | 自分の位置と事実を持つだけ。判断しない |
| 段の表 | 無し（固定の表） | 各段の入口と出口、取消できるか、出口が要る時点、`SceneState` の写し |
| guard の表 | 無し（固定の表） | 段へ入ってよいか・出てよいかを、自分・親・子・同じ閉鎖の仲間・枠だけを読んで答える |
| 中核（pump） | 生きている個体の列、閉鎖の印、処理待ちの完了の列 | 事実を受けて個体を進める |
| 名前の枠 | 名前ごとの状態（空き・保持中（どの個体か）・隔離）と、待っている個体の列 | 同じ名前の排他、枠を渡す順、隔離 |
| 待ち手 | 要求と Remove の結果 | 中核が、決まった事実の時点で 1 回だけ決着させる |

**段の表**（製品の hook の対と同じ形。深さ 5 と 6 を分ける。研究のモデルは 1 つにまとめていた）。片付けの順は今の取消の掃除と同じ `OnAfterUnLoaded` → Scene 所有の asset の解放 → `Dispose` である〔事実: `SceneDirector.Unloading.cs:700-717`〕。**解放の失敗は、深さ 3 の unload と深さ 1 の asset の解放の両方で起こりうる**（研究のモデルは `X_PHYS` と `X_SCOPE` の両方で `releaseFailed` を受ける。外部計画レビューの指摘 3）。どちらも同じ扱い（枠の隔離、残りの出口を走らせない、子の後に `ReleaseFailed` で終わる）にする

| 深さ | 段 | 入る（前進） | 出る（片付け） | 取消 | 出口が要る時点 | 入る時の `SceneState` | 出る時の `SceneState` |
|---|---|---|---|---|---|---|---|
| 0 | 名前の枠 | 枠を取る | 枠を返す | — | 成功した時 | `None` | — |
| 1 | scope | scope を作る | Scene 所有の asset の解放 → `Dispose`（解放は失敗しうる → 隔離） | — | 成功した時 | `None` | （下の注） |
| 2 | PreLoad | `OnPreLoaded(ct)` | `OnAfterUnLoaded` | できる | **始めた時** | `PreLoading` → 成功で `PreLoaded` | `AfterUnloading` |
| 3 | 実体 | 実体のロード（止められない。失敗しうる） | unload（失敗しうる → 隔離） | できない | 成功した時 | `Loading` → 成功で `Loaded` | `Unloading` → `Unloaded`（論理の段へ入った個体だけ） |
| 4 | 必須の子 | 必須の子の Ready を待つ（guard だけ。port を呼ばない） | 無し | — | — | `WaitLoadChildScene` | — |
| 5 | 論理 | `Initialize`（`OnInitialize`）→ 閉じていなければ `OnLoaded(ct)` | `OnPreUnLoaded` | できない | 成功した時 | 成功で `Initializing` | `PreUnloading` → `PreUnloaded` |
| 6 | 表示 | ViewIn | ViewOut | できない | 成功した時 | （`Initializing` のまま） | （`PreUnloading` の中） |
| — | Active | service の公開と `Added` の効果を出し、`OnStabled` を **切り離して** 始める。戻れば Ready | 戻りを待たない | — | — | `Stable` | — |

- `SceneState` は位置の写しである。**中核は `SceneState` の遷移を効果として出すだけで、`SceneLifecycleManager` を持たない**（製品では `SceneBase` が `_lifecycle` を持ち telemetry の observer も繋ぐ。`SceneBase.cs:102`。中核が持つと K2 で書き手が 2 つになり、`Stopwatch` を持つ class に依る事にもなる。A2 の指摘）。中核の依存は `SceneState` の enum だけである。K1a では偽の port が個体ごとの `SceneLifecycleManager`（link した既存の class。変えない）に `TransitionTo` で適用し、許可表に無い遷移の例外を S22 の違反として記録する。K2 では port の向こうの `SceneBase` の `_lifecycle` が同じ役をする。
- 論理の段へ入る前に片付けへ回った個体は、その時の状態が `PreLoading`〜`WaitLoadChildScene` なら `LoadCanceled` を書き、後始末の時に `AfterUnloading` を書く。`None` のまま片付けへ回った個体（PreLoad を始めていない）は状態を書かずに終わる。論理の段へ入った個体は `PreUnloading` から書く。どちらの場合も、`PreUnloading` か `LoadCanceled` を書いてから実体の unload を始める（S23。VfxSystem が頼る順）。
- **論理の段の入口は 2 つの hook の続きである。** port は `Initialize` の後、`OnLoaded` を始める前に、中核に個体が閉じたかを問う（`IsClosed`）。閉じていれば `OnLoaded` を始めず、入口の結果を「中断」で返す。中断は成功ではないので、論理の段の出口（`OnPreUnLoaded`）は要らない〔事実: `SceneDirector.Loading.cs:1554-1557` は、`OnInitialize` の中で同期に解体されたら次の hook を呼ばない〕。K1a の偽の port はこの規則で書く。中核の側の責務は、問いに答える事と、中断を「入っていない」として扱う事である。
- ViewIn の失敗の後に ViewOut を通すかは、今の code では通る側と読める〔研究 §6.2 の推論〕。K1a は表のとおり「成功した時から」で書き、今の実装との差は K1b で突き合わせる。

**規則**

- **R1（事実は取り消されない）。** 個体への入力は「閉じた（理由: 外された・親が閉じた・取り下げ・失敗）」と「Remove を遅らせている」の 2 つだけ。立てたら戻さない。閉じた個体は二度と前へ進まない。
- **R2（API は事実を書いて戻る）。** `Add`・`AddChild`・`Remove`・取り下げ・段の完了は、同期に事実を書き、pump を起こして戻る。受理は同期である。API の中で利用者の code も I/O も呼ばない。
- **R3（pump は再入しない）。** pump の実行中に pump を起こした者（hook の同期の部分、効果の受け手、同期に完了した段）は、印を立てて戻る。pump は今の周回の後でもう 1 周する。段の完了は、同期に完了した時も、処理待ちの列を通す。状態を書き終えてから外の code を呼ぶ（効果は状態の書き込みの後に、出た順で port へ渡す）。
- **R4（始めた段は捨てない）。** 個体が閉じても、走っている段の完了を待つ。取消できる段（PreLoad）には取消を頼むだけで、完了を待つ。
- **R5（片付けは 1 本）。** 閉じた個体は、出口の要る段を逆順に出る。外された・取り下げられた・失敗した・親が閉じた、のどれでも同じ進行で、違うのは終わりの理由の値だけである。
- **R6（閉鎖は入口の 1 箇所）。** `Dispose` の後は pump が何もしない。届いた完了は入口で捨てる。未決着の待ち手は閉鎖で決着する。効果の受け手が `Dispose` を呼んだ時は、出してあってまだ渡していない効果のうち、**外の仕事か、利用者に見える変化を始める物**（段の開始、取消の依頼、scope の生成、`SceneState` の遷移、`Added`）を捨てる。決着と記録の効果は渡す（全部を捨てると待ち手が決着しない）。
- **R7（閉じる規則が先）。** pump は、(1) 閉じる規則（遅らせた Remove が効く。隔離された名前の、枠を取っていない個体が失敗する）を、効く物が無くなるまで適用し、(2) その後で進める規則を 1 歩だけ適用して (1) へ戻る。定義の持ち物の子の生成は 1 歩で全部作る。「進めた」と答えてよいのは実際に状態が変わった時だけで、1 件でも進んだら全部の個体を見直す。
  - **閉じる規則は、同じ時点の状態で効く個体を全部集めてから、1 度に閉じる。** 1 個体ずつ閉じて伝えると、先に見た個体の伝播が、同じ規則で閉じるはずだった兄弟の理由を書き換える（`x_poison2` の反例）。順は、(i) 効く個体と理由を全部集める、(ii) 必須の子の失敗が Ready の前の親を失敗にする伝播を、集めた組へ上向きに足し切る、(iii) 組の全部に理由を書く（各個体が自分の閉鎖の根になる）、(iv) 組の個体の子孫へ「親が閉じた」を伝える。閉じていない子孫は、**一番近い**、組に入った祖先の閉鎖に入る、(v) 需要を見直す: (iv) までを書き終えた同じ時点で、Ready の前の、要求の持ち物で、需要が 0 の閉じていない個体を **全部集め**、全部を「取り下げ」の組として (ii) から通す。当たる個体が無くなるまで続ける。1 個体ずつ上へ閉じていくと、別の枝で同時に需要を失った個体の理由が「親が閉じた」に書き換わり、見る順で結果が変わる（契約の例 `demand_lost_in_two_branches`）。段の失敗・外からの Remove による閉じは組が 1 個体の場合として (i) から、取り下げは (v) から、同じ手順を通る。
  - 規則の適用の回数（閉じる規則の周と、進める規則の歩の両方）は L2 の上限に数える。
  - **pump は個体を作った順（親が先）に見る。** 再入の無い入力列では、結果はこの順に依らない（不変条件 9）。効果の受け手からの同期の API・段の開始の中の同期の完了は、周回の途中の時点で事実が入るので、結果がこの順で決まる。そこでは、作った順である事そのものが規則である（決定的である事は E7 が、作った順である事は契約の例 `reentry_follows_creation_order` が見る。E7 は同じ順の 2 回を比べるので、いつも逆順で進む中核も通す）。今の製品との比較は K1b。

**入る時の guard**

| 段 | 条件 |
|---|---|
| 名前の枠 | 待ちの列の先頭に居る（下の「名前の枠」）。枠が空いている。親が要る深さに居る（要求の子は親が Active、定義の持ち物の子（必須・逐次）は、親が PreLoad を終え、**かつ定義の持ち物の子が全部作られている**） |
| 実体 | 定義の持ち物の子孫（必須・逐次。**孫以下を含む**）の全部が、PreLoad を終えたか閉じた。親の実体が在る |
| 必須の子 | 必須の子が全部 Ready で、閉じていない |

- 「定義の持ち物の子が全部作られている」は、名前だけの `Add` で逐次の子が先に居る時に要る。無いと、親の PreLoad の後に「残りの子を作る歩」と「既に居る子が枠を取る歩」が両方出せて、作った子が隔離で親を失敗させる時に、既に居る子の `OnPreLoaded` が走るかどうかが見る順で決まる（`x_inc_relfail` の反例）。親の子の名前と定義だけを読み、子の種類では分けない。

**出る時の guard（今の順 `root_last`）**

| 出口 | 閉鎖の根 | 根でない個体 |
|---|---|---|
| 表示・論理（退場） | 子が全部終わった | 子孫が全部「静か」（論理の段を出たか入っておらず、利用者の hook が走っていない） |
| 実体の unload | （退場の条件に含まれる） | 同じ閉鎖の仲間（**閉鎖の根を除く**）が全部退場した |
| 後始末（`OnAfterUnLoaded` 以降） | 同上 | 同じ閉鎖の仲間（**閉鎖の根を除く**）の実体が全部外れた |
| 終わり | 子が全部終わった | 子が全部終わった |

「同じ閉鎖の仲間」は、個体が最初に閉じた時の閉鎖の根で決まる。先に自分で閉じていた枝は、後から祖先が閉じても別の仲間のままである。

- **閉鎖の根は、根でない個体の待ちの相手に入らない。** 根は子が全部終わるまで退場しないので、根を待ちに入れると、根は子の終わりを、子は根の退場を待って循環する（例: `child_end_restarts_parent` で Ready の P・D に Remove(P)）。研究のモデルも S6・S16 で根を除く（外部計画レビューの指摘 1）。
- **「実体が外れた」の定義:** 終わった、**または解放の失敗が確定した（枠を隔離した）**、または閉じていて実体を持たず実体の出し入れが進行中でない。解放に失敗した個体は子の終わりを待つので、その実体が外れる事を子の後始末の条件にすると循環する（例: `release_failed_waits_children` の M と L）。研究のモデルの `released()` と同じ（外部計画レビューの指摘 2）。

**名前の枠**

- 枠は、待ちの列の先頭の個体にだけ渡す。列の前の個体が全部終わるまで、次の個体は深さ 0 へ入れない。
- **列の順は、個体を作った順ではなく、祖先から見た順である。** 同じ名前の 2 つの個体を、根の側から祖先を比べ、最初に違う所の 2 つの個体を作った順で並べる。親が同じなら作った順になる。作った順だけで並べると、外れる親の子が、次の世代の親の子より後に作られた時に止まる: P（根）・A（P の必須）・B（A の必須）で、Add(P) → P の PreLoad 成功 → Remove(A の 1 世代目)（遅らせる）→ Add(A) → Add(B)（A の 2 世代目の下に B が出来る）→ A の 1 世代目の PreLoad 成功（その下に B が出来る）。後の B は前の B の終わりを待ち、前の B は A の 2 世代目を、A の 2 世代目は A の 1 世代目の終わりを、A の 1 世代目は後の B を待つ。
- 列の途中へ入る個体が、既に枠を取った個体の前へ入る事は無い（枠を取るには親が枠を取っていて、それには祖先の前の世代が子孫ごと終わっている事が要る）。これは規則から導いた事で、S3 は見ない（S3 は、枠を取った時に前の個体が残っていない事を見る）。
- 実体の unload か Scene 所有の asset の解放（以下まとめて「解放」）に失敗したら枠は隔離になる。隔離された名前への `Add` は拒否する。隔離された名前の、まだ枠を取っていない個体（先に受理された次の世代、親が作った子）は、枠を待たずに失敗する（R7 の閉じる規則）。必須の子なら親も失敗する。
- 解放に失敗した個体は、残りの出口を走らせず、子が全部終わってから `ReleaseFailed` で終わる。

**受理・拒否・合流・完了**

| 操作 | 拒否 | 合流 | 新しい個体 | 完了 |
|---|---|---|---|---|
| `Add(名前)` / `AddChild(親の個体, 名前)` | 閉鎖の後。名前か祖先の名前が隔離。祖先が閉じている（か Remove を遅らせている）。定義が無い | その親の **個体** の下の、その名前の最新の個体が閉じておらず Remove を遅らせていない | それ以外。定義の祖先が無ければ作る。枠が空くのを待つ | Ready（個体）か、NotReady（理由は個体が閉じた原因。渡すのは個体の終わり）か、取り下げ |
| `Remove(個体)` | 無い（終わった個体には、記録した終わりを返す） | 同じ個体への Remove は同じ終わりを待つ | — | 個体の終わり（部分木と解放まで）。外された・部分木の解放の失敗・閉鎖 |
| 取り下げ（要求ごと） | — | — | — | その要求だけが取り下げでその場で決着する |

- 祖先も合流の相手も、親の個体を照合して上から探す。名前だけで探さない。
- 理由が決まる時（閉じた時）と、結果を渡す時（個体の終わり）は別である。解放の失敗で終わった個体の要求には、元の理由と解放の例外の両方を載せる。
- 必須の子の失敗は、需要の見直しより先に、Ready の前の親を「失敗」で閉じる。
- 需要は個体ごとの数で、未決着か保持中の直接の要求の数 + 需要の在る閉じていない子が居るか、である。要求は 1 件ずつ数える（上限で丸めない）。見直すのは事実を書いた時（取り下げ、個体が閉じた）で、個体が終わった時ではない。見直しは R7 の (v) のとおり、当たる個体を全部集めてから閉じる。Ready の前で、要求の持ち物の個体の需要が 0 になったら「閉じた（取り下げ）」を書く。
- 必須の子への Remove は、必須だけで繋がる鎖の上に Ready の前の親が居る間は受理して覚えるだけにし、その親が Ready に達した後で効かせる。**祖先に、まだ効いていない遅らせた Remove が在る間も、必須の子への Remove は受理して覚えるだけにする**（Ready の前の親が居なくなった後でも。親の Ready の通知の受け手が Remove を出す時に要る。契約の例 `remove_in_ready_notice_waits_for_ancestor`）。祖先にも遅らせた Remove が在る時は、上の物だけが効き、下の個体は「親が閉じた」で、祖先の閉鎖の仲間として外れる（下の個体を自分の根で閉じると、兄弟の退場を待たずに実体を unload する）。
- `AddChild` の子は、親が Active でなければ親の Active で始まる（Δ6）。名前だけの `Add` が祖先を作った時も、子は親の Active で始まる（Δ7）。今の製品はどちらも違う（Δ6: 親の Ready の後、Δ7: 親の PreLoaded の間）。中核は研究の設計のまま Δ を含めて書き、契約の例で印を付ける（§5）。採否は K2。
- 失敗の 3 分類: 片付けの hook の例外は記録して続ける。解放の失敗（実体の unload・Scene 所有の asset の解放）は隔離と `ReleaseFailed`。閉鎖は別の理由。閉じた後に戻った前進の hook の例外は記録だけで、要求には返さない（Δ1）。

**不変条件**（括弧は §5 の検査の記号）

1. 閉じた個体は前進せず、Ready に達しない。閉じた個体の下に閉じていない個体は居ない（S5）。
2. 出口を走らせるのは出口の要る段だけで、出口の要る段を残して終わらない（S4・S21。閉鎖で終わる個体を除く）。
3. 個体は、子孫が全部終わってから終わる（S2。閉鎖で終わる個体を除く）。
4. 同じ名前の枠を持つ個体は 1 つで、同じ名前の実体は 1 つ。持ち主の居ない実体は残らない（S3・S12。残らない事は、閉鎖の後を除く）。
5. Ready の個体は Active で、必須の子は全部 Ready。需要の無い要求の持ち物は Ready に達しない（S8・S13）。
6. 要求は 1 回だけ決着し、結果は個体が閉じた原因と合う。Ready に達しなかった Add の結果も Remove の結果も、個体の終わりより前に渡らない。解放の失敗で終わった個体の要求には解放の例外が載る（S7・S11・S15・S17）。
7. 撤去の順を守る（S1・S6・S14・S16）。
8. 閉鎖の後は何も処理せず、閉鎖の前に出した効果でも、外の仕事を始めない（S10）。
9. 再入の無い入力列では、pump の結果は、個体を見る順に依らない（C1）。再入（効果の受け手・hook の同期の部分からの API、段の開始の中の同期の完了）を含む入力列では、作った順に見た結果に決まる（E7 と、契約の例 `reentry_follows_creation_order`）。
10. 必須の子が失敗したら、Ready の前の親は「失敗」で閉じる（S18）。
11. 実体のロードは、定義の持ち物の子孫の全部の PreLoad の後に始まる（S19）。
12. 要求は、解決した親の個体の下の個体にだけ合流する（S20）。
13. 始めた段がいつか完了するなら、閉じた個体は必ず終わり、閉じていない個体は Ready に達するか閉じる（L1・L2）。

**禁じる待ち**（利用者に禁じる形。中核の誤りではない。§5 の await の地図が期待を持つ）: 自分の hook が戻る事を必要とする完了を、その hook の中で await してはならない。(a) 片付けと対になる段の hook の中で、自分か祖先の撤去の完了を待つ。(b) 片付けの hook の中で、同じ撤去に入っている他の個体の撤去の完了を待つ。(c) `OnStabled` の中で、まだ効いていない Remove（必須の子の自分、必須だけで繋がる直親、祖先の遅らせた Remove の下に在る必須の子）を待つ。

### 2.4 ここでは答えない問い・判定・停止

- ここでは答えない問いと所有する後続:
  - 現行の `SceneDirector` と同じ結果か（Δ を除く）。完了の順を握って決定的に動かせるか、1 本の所要。→ **K1b**（K1a の GO の後に HANDOFF を切る。所有の計画は §0 の harvest 先）
  - ViewIn の失敗の後の ViewOut、`SceneState` の通知の今の順との一致。→ K1b
  - 見る順（作った順）で決まる再入の結果が、今の製品と合うか。Δ を外した中核の変種で、除外なしの一致を見る 1 本（外部の提案。PR #315 のコメント 7885888791 の 3）。→ K1b の A0 の入力
  - 閉鎖の時に残った実体・scope・走っている段の片付け（中核は出口を走らせない。§5 の「閉鎖で終わる個体の扱い」）。→ K2 の A0
  - 戻らない段からの出口を事実として持つか（同じコメントの 2）。→ K1b の計画か、K2 の前の規則の組の改訂。owner が決める
  - Δ1・Δ4・Δ5・Δ6・Δ7 の採否、既存の test の書き直しの量、Unity の上の振る舞い（同じ frame の完了の順、unload の失敗の形、VfxSystem の回収）、pump の走査の費用（streaming の個体の数）。→ K2 の A0（研究 §11.3）
  - 一様な入れ子の順、遅らせた解放、予算、隔離の解除。→ K3・K4
  - 独立の asmdef へ移すか。→ K2（owner の承認）
- 判定定義（patch の名指しが複数の時は、名指しの全部が `FAIL` である事を求める）:
  - **GO:** AC-1〜AC-10 の全部が満たされる。
  - **NO-GO:** どれか 1 つでも満たされない。差し戻して直す。
- **最初の判断点（Phase B の中）:** B は、契約の例と反例の検査を先に書き、中核を書く途中で、隔離と再生成の反例（E5）を通した所で 1 回止まって確かめる。次のどれかに当たったら、実装を進めずに Phase A へ戻す（[新しい事実の分類](../../.agents/skills/osm-workflow/references/phases-and-handoff.md#新しい事実の分類) の A 再開に当たる。規則の組が変わるため）: (a) R7 の閉じる規則を 3 つ目以上に増やさないと通らない、(b) 子の種類か定義の順ごとの分岐を閉じる規則か pump に足さないと通らない、(c) 片付けを始める箇所を 2 つ以上にしないと通らない。戻した後、主担当が記録し、owner が試作の打ち切りか、規則の組の改訂（新しい revision）かを決める。打ち切りの時に残す物（契約の例と反例の一覧は、K1b と今の実装の改善の入力にする）も、その時に決める。revision 5 の直しは、(a) 閉じる規則は 2 つのまま（効く個体を集めて閉じる順を決めただけ）、(b) 子の種類・定義の順の分岐なし、(c) 片付けの開始は 1 箇所のまま、である。B は直しを入れた所でもう 1 度この 3 つを確かめる。
- 探索の所要（E2）が 900 秒を超えたら、または CI の job（revision 5 で上限 30 分）が所要で落ちたら、B は予算を減らさずに止め、所要の内訳（シナリオごと）を記録して Phase A へ戻す。予算を減らすのは検査の範囲を変える判断なので、A の revision で決める。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし
- 未決事項: なし

### 2.5 本文へ転記した実装制約

- 中核の型は全部 `internal`。名前空間は `OneStarMaker.Runtime.SceneSystem.Kernel`。`public` の型を足さない（Runtime の公開面を変えない）。
- 中核は 1 つの thread で動く。lock・`Task`・`async`・`await` を使わない。段の完了は port が `Complete` を呼んで届ける。
- 中核は時刻・乱数・環境変数を読まない（探索の再現のため。E7）。
- 既存の `SceneState.cs` と `SceneLifecycleManager.cs` は link するだけで変えない。中核の source が参照してよいのは `SceneState` だけで、`SceneLifecycleManager` は検査の偽の port だけが使う。
- 言語は C# 9（`LangVersion` 9.0。Unity と同じ）。`Nullable` は enable。.NET 8 にだけ在る API を使わない（.NET Standard 2.1 の範囲）。
- `.meta` の file は Unity が作る物を commit する（既存の Runtime の folder と同じ。AC-1 の (7)）。
- 契約の例と await の地図は、中核の内部の名前ではなく、観測の語彙（API の呼び出し、段の完了とその結果、port が受けた効果、`SceneState` の遷移、要求と Remove の結果）で入力と期待を書く。K1b で、同じ例を現行の `SceneDirector` に当てるためである（目的レビューの指摘）。

## 3. 責務マップ

新しい file だけで、既存の file の行は変わらない（`offline-checks.yml` の 2 行を除く）。行数は予想。

**中核（`unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/`。Runtime の assembly。製品から呼ばない）**

| file | 責務（一文） | 変える理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 行数 |
|---|---|---|---|---|---|---|---|
| `SceneKernel.cs` | API（`Add`・`AddChild`・`Remove`・`Withdraw`・`Complete`・`Dispose`・`IsClosed`）で事実を書き、再入しない pump で閉じる規則と進める規則を回し、効果（`SceneState` の遷移を含む）を出た順に port へ渡す | pump の規律・事実の書き方が変わる時 | 中核の生成者（K1a では検査）が持つ。Manual の寿命（`Dispose` まで） | 下の全部 | `internal` の class 1 つ | 偽の port の上で .NET から全部 | 450 |
| `KernelInstance.cs` | 個体の状態（位置・事実・需要・待ち手・出口の要る段）を持ち、判断しない | 個体に持つ欄が変わる時 | `SceneKernel` が持つ。生成から終わりまで | `SceneState` | `internal` | 単独では検査しない（`SceneKernel` を通す） | 150 |
| `KernelStageTable.cs` | 段の表（深さ、入口と出口の効果、取消できるか、出口が要る時点、`SceneState` の写し）を宣言する | 段の切り方が変わる時 | 不変の表 | `SceneState` | `internal static readonly` の表 | 同上 | 120 |
| `KernelGuards.cs` | 入る時・出る時の guard と、遅らせた Remove が効く条件（必須の鎖の上の Ready の前の親、祖先が先）を、自分・親・子・閉鎖の仲間・枠だけを読んで答える（`root_last`） | 親子の順の契約が変わる時 | 状態を持たない | `KernelInstance`、`KernelNameSlots` | `internal static` の関数 | 同上 | 200 |
| `KernelRequests.cs` | 受理・拒否・合流の解決、需要の数え、待ち手の決着の値を決める | 要求の意味（合流・需要・Remove の遅らせ）が変わる時 | 状態は `KernelInstance` に在る。これは規則だけ | `KernelInstance`、`KernelDefinitions`、`KernelNameSlots` | `internal static` の関数 | 同上 | 250 |
| `KernelNameSlots.cs` | 名前ごとの枠（空き・保持中・隔離）と、祖先から見た順の待ちの列を持つ | 名前の排他・隔離の扱いが変わる時（K3 の移し先） | `SceneKernel` が持つ | 無し | `internal` | 同上 | 100 |
| `KernelDefinitions.cs` | 定義の木（名前、親の名前、子の種類: 必須・逐次・要求）を、`SceneResourceMap` に依らない値で受け取る | 定義の形が変わる時 | 生成時に渡し、不変 | 無し | `internal` の値の型 | 同上 | 60 |
| `KernelContracts.cs` | port の interface（段を始める・取消を頼む・効果を受ける）、段の結果（成功・失敗・取消・中断・解放の失敗）、効果、要求と Remove の結果の値、閉じた理由・終わりの理由の enum | 中核と外の境目の語彙が変わる時 | 値の型 | `SceneState` | `internal` | 同上 | 150 |
| `KernelSnapshot.cs` | 中核の状態を、決定的な値（個体の列・枠・処理待ちの完了）として読み出す | 記録で見せる物が変わる時 | 呼んだ時の写し | 上の型 | `internal` | 反例の記録の表示と、§5 で `*` を付けた検査。探索の重複の判定には使わない | 80 |

- 分割の判断: 中核の合計は約 1,600 行になる。`SceneKernel.cs` 以外は 1 つの変える理由ごとに分けた（研究 §8.3 が挙げた新しい抽象: 段の表、guard の表、枠、要求の規則）。`SceneKernel.cs` は 500 行の警報に近い。pump と API と効果の順は「状態を変える道は事実を書いて pump だけ」という 1 つの規律で、分けると外の code を呼べる場所が 2 つになる（研究 §8.3 の制約 1 を型の形で守れなくなる）ので分けない。（revision 4 の実装は 864 行、空行と括弧だけの行を除いて 485 行だった。分けない判断は変えない。）500 行を超えたら、B は API の受理の検査を `KernelRequests.cs` へ寄せ、それでも超えるなら理由を §6 に書く。
- `KernelGuards.cs` と `KernelRequests.cs` を分ける理由: 前者は撤去と前進の順（親子の契約）、後者は要求の意味（合流・需要）で、研究の反例も別々に出た（§14 の 7 と 6・8）。遅らせた Remove の効く条件は、親の Ready と必須の鎖という親子の順の契約なので `KernelGuards.cs` に置く（A2 の指摘）。
- 置き場所の理由: 研究 §6.11。Runtime の assembly に置けば asmdef を足さずに始められ、Unity の C# の制約（I2）を B の出口で確かめられる。製品から呼ばないので、Runtime の assembly の依存の edge は増えない。folder の境界は「Policy（Unity に依らない寿命の判断）/ infrastructure（`SceneDirector` の I/O）」の違いに当たる（アーキテクチャゲート）。

**検査（`tools/SceneKernelOfflineTests/`。.NET 8 の console。CI が流す）**

| file | 責務 | 行数 |
|---|---|---|
| `SceneKernelOfflineTests.csproj` | 中核と `SceneState.cs`・`SceneLifecycleManager.cs` を link する。package を参照しない | 20 |
| `Program.cs` | 引数（`--only <id>`、繰り返し可）、全検査の実行、`PASS` / `FAIL` / `INCOMPLETE` の行、所要の行、終了コード | 120 |
| `FakeKernelPort.cs` | 偽の port。始まった段を処理待ちにするか、探索が選べば段の開始の中で同期に完了させる。効果を受けた時に、探索が選べば同期に API（Remove・Add）を呼ぶ（再入の探索）。効果・`SceneState` の遷移（個体ごとの `SceneLifecycleManager` に適用）・要求と Remove の結果を記録する。論理の段の入口を `Initialize` → `IsClosed` → `OnLoaded` の 2 つで行う | 300 |
| `KernelInvariants.cs` | S1〜S23、C1、L1、L2 を、偽の port の記録と、必要な所だけ `KernelSnapshot` から判定する | 400 |
| `KernelExplorer.cs` | 状態の全探索。入力の列の再生で状態を作り（中核を複製しない）、中核と偽の port の object の全部の field を reflection で決まった順に並べて鍵を作り、重複を除く（欄を選んで書かない。A2 の指摘）。ただし偽の port が持つ `SceneLifecycleManager` は、その時の `State` だけを鍵に写し、計測の値（`Stopwatch`・経過時間）を入れない。偽の port の、出力だけに使う記録（効果・遷移・結果の列）は鍵に入れず、検査の判定に使う port の状態（処理待ちの段、実体の数、`PreUnloading`・`LoadCanceled` を書いたか等）は入れる。除く物は、この 2 つを名指しした一覧だけにし、一覧は README に書く（外部計画レビューの指摘 5）。**探索の側の残りの予算（操作の種類ごとの回数）も鍵に入れる**。中核と port の状態が同じで残りの予算だけ違う 2 つの状態を同じ鍵にすると、予算の少ない方を先に登録した時に、もう一方でだけ可能な入力列が落ちる（例: `two_roots` で A を隔離した直後と、拒否される Add(A) をもう 1 回した後。研究のモデルの `freeze()` も予算を含む。外部計画レビュー 2 巡目の指摘 1）。検査 `key:budget_distinguishes` が、同じ中核と port で予算だけを変えた 2 つの状態の鍵が違う事を直接確かめる。鍵を作る時に辿った field の一覧を返し、検査 `key:covers_all_fields` が、中核の 3 つの型（`SceneKernel`・`KernelInstance`・`KernelNameSlots`）の全部の field が一覧に在る事を直接確かめる（外部計画レビューの指摘 7）。同じ列を 2 回再生して鍵と効果の列が一致する事を見る（E7）。到達の目標の達成を数える。上限に当たったら `INCOMPLETE`。反例の手順を出す | 350 |
| `KernelScenarios.cs` | §5 のシナリオ（名前つき 21 件、`grid` の 36 件を作る 1 つの関数）の定義・予算・世代の上限 | 250 |
| `KernelContractCases.cs` | §5 の契約の例 21 件（入力列と、先に書いた期待） | 450 |
| `KernelHazards.cs` | §5 の await の地図 15 件 | 150 |
| `README.md` | 走らせ方、検査の一覧、言える事と言えない事 | 100 |

- C1 は、中核の生成時に渡す個体を見る順（前から・後ろから）を変えて、同じ入力列の結果を比べる。見る順は `SceneKernel` の `internal` の生成引数で、既定は前から。製品の挙動を選ぶ設定ではなく、検査のための引数である事を code の comment に書く。
- 検査の側は 2,000 行前後になるが、中核と変える理由も寿命も違う（製品に入らない）。

## 4. 実装計画

- 変更対象: §3 の新しい file と、`.github/workflows/offline-checks.yml` の 2 行（matrix への `SceneKernelOfflineTests` と、`dotnet-offline-tests` の `timeout-minutes` 20 → 30）。上限を変える理由: revision 4 は手元 133.5 秒・CI 8 分 36 秒で、revision 5 の試作は手元 263.0 秒なので、同じ比なら CI は約 16〜17 分になり、20 分では余裕が無い。
- 順序:
  1. `tools/SceneKernelOfflineTests/` の骨格、`KernelContracts.cs`・`KernelDefinitions.cs`、中身の無い `SceneKernel`（API は事実を書かずに戻る）を作る。
  2. 契約の例 15 件と await の地図 15 件と 17 シナリオの検査を書き、中身の無い中核で **全部が `FAIL` になる**事を確かめて、その run の出力の要約を §6 に記録する（研究 §11.2 の 1。検査が中核の無い状態を通さない事の確認）。
  3. 中核を書く。名前の枠・scope・PreLoad の段から始め、`poison`・`mixed_*` と `quarantined_required_child` を通した所で、§2.4 の最初の判断点を確かめて §6 に記録する。
  4. 残りの段、撤去の順、要求の規則を書き、全検査を通す。
  5. CI の matrix に足す。README を書く。
  6. B の出口: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`、program の全 run（AC-3〜AC-5 の形）、Unity の起点 filter の run（§5）。
- revision 5 の順序（`ce7ac7f8` の上に直す。変える file は §3 の新しい file と本書、`offline-checks.yml` の `timeout-minutes` の 1 行）:
  1. 検査を先に直す: `grid` と `*_plain` のシナリオ、契約の例 6 件と、契約の例を両方の順で流す事、受け手からの `Dispose`、`c1=` の全数の検査、S3・S10 の文。**中核を変えずに**流し、`explore:grid_fan_req_req_r2`・`explore:grid_fan_req_inc_r2`・`explore:grid_line_req_req_a3`・`case:dispose_in_state_notice_starts_nothing`・`case:demand_lost_in_two_branches`・`case:remove_in_ready_notice_waits_for_ancestor` が `FAIL` になる事を §6 に記録する。
  2. 中核を直す: 閉じる規則と需要の見直しの同時の適用、祖先に遅らせた Remove が在る間の API の Remove、枠の guard、枠の列の順、閉鎖の後の効果、L2 の数え方。§2.4 の判断点をもう 1 度確かめる。
  3. B の出口（上の 6）。
- Phase B から Phase A へ差し戻す条件: §2.4 の最初の判断点、探索の所要の超過。§2.3 の規則で書けない事実が出た時（例: 規則の組が止まる順を作る、guard が見る順に依る、§2.3 の表に無い段が要る）。[アーキテクチャゲート](../../.agents/skills/osm-workflow/references/architecture-gates.md) の Phase B の停止条件。
- 対象外を維持する方法: AC-1 の静的な検査。製品の code を開いて変えたくなったら、K2 の入力として §6 に書いて止める。

## 5. テストとレビュー計画

- 単体テスト: 中核の検査は全部 `tools/SceneKernelOfflineTests/` の中にある（.NET。Unity なし）。Unity の EditMode の test は足さない（中核は製品から呼ばれず、Unity の上で見る振る舞いが無い）。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.SceneSystem.SceneLifecycleManagerTests`（Runtime の assembly が新しい source を含んで compile でき、link した `SceneLifecycleManager` の既存の test が通る事の確認。I2 の最後の経路）。.NET の側は program の全 run。
- 判定必須テスト（GO 候補 head）:
  - program の引数なしの run 1 回（AC-3〜AC-5）。コマンド: `dotnet run -c Release --project tools/SceneKernelOfflineTests/SceneKernelOfflineTests.csproj`。出力の全行と終了コードと所要を保存する。
  - 誤った実装の patch の run（AC-6。下の表）。
  - AC-1・AC-2（`netstandard2.1` の build を含む）・AC-7・AC-9 の静的な検査と code の読み、AC-8 の CI の結果。
  - Unity の起点 filter の run（下の起点 `-Filter`）1 回。I2 の Unity の上の compile を見る。B の session の run は判定の入力にしない。
  - Unity の実機の証拠（Play・Player）: なし。
- program の出力の形（判定 C が読む）: 検査ごとに 1 行で、先頭は `PASS`・`FAIL`・`INCOMPLETE` のどれか、次に検査の id（`explore:<id>`・`case:<id>`・`hazard:<id>`・`key:<id>`）。`explore` の行は状態の数・遷移の数・打ち切った枝の数・所要と、到達の目標の達成（`goals=<届いた数>/<宣言した数>`）を持つ。`hazard` の行は期待と観測（止まる / 止まらない）を持つ。`FAIL` の行の次に、違反した検査の記号（S・C・L・E7、または契約の例の期待の文）と反例の手順を出す。E7 の違反は、その状態を見た `explore` の行の `FAIL` として出す。最後の行は `TOTAL` で、`PASS`・`FAIL`・`INCOMPLETE` の件数と全体の所要（秒）を持つ。終了コードは、全部が `PASS` の時だけ 0
- Unity の起点 filter の run の合否: `pwsh tools/run-tests.ps1 -Filter 'OneStarMaker.Tests.SceneSystem.SceneLifecycleManagerTests'` の今回の invocation の `step.json` が `status=passed`・`exitCode=0` で、XML の件数が 1 件以上・failed 0（`tools/Harness/README.md` の runner の成功契約）
- 検査の一覧（program の検査の id）:

  **シナリオ**（`explore:<id>`。予算は (Add, Remove, 取り下げ, 前進の失敗, 解放の失敗, Dispose) の回数の上限。`AddChild` は Add の予算から数える。世代の上限は名前ごと）

  | id | 定義（名前: 親, 種類） | 予算 | 世代の上限 | 見る事 |
  |---|---|---|---|---|
  | `single` | A: 根 | (4,3,2,2,1,1) | A 4 | ロード中の撤去と再要求、新旧の世代、取消と失敗、解放の失敗の後の再要求、終了 |
  | `ondemand_exit` | P: 根、D: P, 要求 | (2,1,1,1,0,1) | 各 2 | 終了と未完了の処理 |
  | `required_exit` | P: 根、C: P, 必須 | (2,1,1,1,0,1) | 各 2 | 終了と未完了の処理 |
  | `two_roots` | A: 根、B: 根 | (3,2,0,1,1,0) | 各 2 | 片方の失敗・隔離が他方を止めない |
  | `ondemand_fault` | P: 根、D: P, 要求 | (3,2,0,1,1,0) | 各 2 | 前進の失敗・解放の失敗と撤去の競合 |
  | `ondemand_race` | P: 根、D: P, 要求 | (3,3,1,0,0,0) | 各 2 | 部分木の閉鎖と個別の操作、祖先の自動生成と取り下げ |
  | `required` | P: 根、C: P, 必須 | (3,2,1,1,1,0) | 各 2 | 子の失敗・遅らせた Remove・解放の失敗と親の競合 |
  | `chain_fault` | R: 根、M: R, 必須、L: M, 要求 | (1,2,0,1,1,0) | 各 1。Add は L だけ | 失敗と解放の失敗が上へ伝わる |
  | `poison` | P: 根、A: P, 必須、B: P, 必須 | (2,1,0,0,1,0) | 各 2。Add・Remove は P だけ | 隔離の後の再生成（研究 §14 の 1） |
  | `mixed_inc_req` | P: 根、A: P, 逐次、B: P, 必須 | (2,1,0,0,1,0) | 各 2。Add・Remove は P だけ | 研究 §14 の追記の反例（定義の順: 逐次 → 必須） |
  | `mixed_req_inc` | P: 根、A: P, 必須、B: P, 逐次 | (2,1,0,0,1,0) | 各 2。Add・Remove は P だけ | 同（必須 → 逐次） |
  | `rejoin` | R: 根、M: R, 必須、L: M, 要求 | (3,1,0,1,0,0) | R 1、M 2、L 2。Add は L・M、Remove は M | 遅らせた Remove の後の再要求（研究 §14 の 6） |
  | `fork` | P: 根、M: P, 必須、N: P, 必須、L: N, 必須 | (1,2,0,1,0,0) | 各 1。Add は P | Ready の枝と深い必須の枝 |
  | `siblings` | P: 根、X: P, 要求、Y: P, 要求 | (3,2,0,1,1,0) | P 1、X 2、Y 1。Add は X・Y | 兄弟の退場の前に解放しない、解放の失敗の後の他の進行 |
  | `chain` | R: 根、M: R, 必須、L: M, 要求 | (2,2,1,1,0,0) | 各 2。Add は L・R | 祖先の自動生成、入れ子の撤去と取り下げ |
  | `incremental` | P: 根、N: P, 必須、I: P, 逐次 | (2,2,0,1,0,0) | 各 2 | 逐次の子は親の Ready を止めない |
  | `addchild` | P: 根、D: P, 要求 | (3,2,1,1,0,0) | 各 2。Add は P、`AddChild` は生きている P の個体と D | 親の個体を指す要求（研究のモデルに無かった。S20 と Δ6） |
  | `single_plain` | `single` と同じ | 同じ | 同じ | 再入なしで、全部の遷移の C1 |
  | `ondemand_exit_plain` | `ondemand_exit` と同じ | 同じ | 同じ | 同上 |
  | `required_plain` | `required` と同じ | 同じ | 同じ | 同上 |
  | `chain_plain` | `chain` と同じ | 同じ | 同じ（Add は L・R） | 同上 |

  **形の総当たり**（`explore:grid_<形>_<A の種類>_<B の種類>_<予算>`。36 件）: P は根。形は `fan`（A・B とも P の子）と `line`（A は P の子、B は A の子）。A・B の種類は `req`（必須）・`inc`（逐次）・`dem`（要求）の全部の組。予算は `r2` = (2,1,0,0,2,0)（隔離が 2 回）と `a3` = (3,1,0,0,1,0)（要求が 3 回）。世代の上限は各 2 で、Add・Remove は全部の名前に出す。再入は入れない。到達の目標は下の共通の規則のとおり。`x_poison2` の反例は `grid_fan_req_req_r2`、`x_inc_relfail` は `grid_fan_req_inc_r2`、枠の列の順で止まる反例は `grid_line_req_req_a3` の中に在る

  予算と世代の上限は研究のモデルの値を写した（`addchild` を除く）。状態の数は、段を 7 つに分けたので研究の値と比べない。

  **到達の目標**（AC-10）: 各シナリオで、探索のどこかで次の全部に届く。届かない物が 1 つでも在れば `FAIL`。全シナリオ共通: 根の個体が Ready に達する、ある個体が外されて終わる。予算に前進の失敗が在るシナリオ: ある個体が失敗で終わる。予算に解放の失敗が在るシナリオ: ある名前が隔離になる、ある個体が `ReleaseFailed` で終わる。予算に取り下げが在るシナリオ: ある要求が取り下げで決着する。予算に `Dispose` が在るシナリオ: 未決着の待ち手が閉鎖で決着する。子の定義が在るシナリオ: 子の個体が Ready に達する。`poison`・`mixed_*`: 隔離された必須の子を持つ新しい親が失敗で閉じる。`rejoin`: 同じ名前の 2 世代目の子が Ready に達する。

  **再入の探索**（R3。A2 の指摘）: `single`・`ondemand_exit`・`required`・`chain` では、探索の操作に次の 2 つを足す。(a) 段の開始の中で、同期に完了させる（成功・失敗。予算の中で）。(b) `Added` と `SceneState` の効果を受けた時に、同期に Remove（受けた個体か、その親）か Add か `Dispose` を呼ぶ（それぞれの予算から数える）。受け手からの同期の API は 1 歩に 1 回まで。他のシナリオは所要のために足さない。

  **状態の検査**（どの到達状態・遷移でも見る。記号の後の `*` は、`KernelSnapshot` を判定に使う物）

  | 記号 | 内容 |
  |---|---|
  | S1 | 個体が論理の退場を始める時、子孫は全部「静か」 |
  | S2 | 個体は子孫が全部終わってから終わる。閉鎖の根は、子が全部終わってから実体の unload を始める |
  | S3 | 同じ名前の枠を持つ個体は 1 つ。枠を取った時、§2.3 の列の順で前の個体が全部終わっている（port が、記録した親子と作った順から自分で並べて見る） |
  | S4 | 出口を走らせるのは出口の要る段だけ（PreLoad は始めた時から、他は成功した時から） |
  | S5 | 閉じた個体は前進しない・Ready に達しない。閉じた個体の下に閉じていない個体は居ない * |
  | S6 | 根でない個体は、同じ撤去の仲間（閉鎖の根を除く）が全部退場するまで、実体の unload を始めない |
  | S7 | 要求は、個体が Ready に達したか終わった時に決着している |
  | S8 | Ready は Active の個体だけ。必須の子は全部 Ready で閉じていない |
  | S9 | 隔離した名前の枠を取る個体は居ない |
  | S10 | `Dispose` を呼んだ後（効果の受け手の中で呼んだ時は、呼んだ時点から）は、段の完了を処理せず、新しい段を始めず、取消の依頼・scope の生成・`SceneState` の遷移・`Added` の効果を出さない。決着と記録の効果は、`Dispose` を呼んだ歩の中でだけ渡してよい。閉鎖の後に呼んだ Remove の受理と決着（記録した終わりを返す）は数えない |
  | S11 | Remove の結果は個体の終わりより前に決着しない |
  | S12 | 実体の数が合う（二重のロード、持ち主の居ない実体が無い） |
  | S13 | 需要の無い要求の持ち物は Ready に達しない |
  | S14 | 閉鎖の根は、子孫が全部終わってから退場を始める |
  | S15 | 要求の結果は個体が閉じた原因と合う。解放の失敗で終わった個体の要求には解放の例外が載る |
  | S16 | 根でない個体は、同じ撤去の仲間（閉鎖の根を除く）の実体が全部外れる（§2.3 の定義。解放の失敗の確定を含む）まで、後始末の hook を始めない |
  | S17 | Add の結果は個体の終わりより前に決着しない（Ready と取り下げを除く） |
  | S18 | 必須の子が失敗したら、Ready の前の親は「失敗」で閉じている * |
  | S19 | 実体のロードは、定義の持ち物の子孫（孫以下を含む）の PreLoad が全部済んでから始まる |
  | S20 | 要求は、解決した親の個体の下の個体にだけ合流する |
  | S21 | 出口の要る段を残して終わらない（解放の失敗で終わる時と、閉鎖で終わる時を除く） |
  | S22 | 個体の `SceneState` の遷移は、`SceneLifecycleManager` の許可表の物だけ（例外が出たら違反） |
  | S23 | 実体の unload を始める前に、その個体の `PreUnloading` か `LoadCanceled` が書かれている |
  | C1 | **再入の無い歩の全部**（受け手からの同期の API・段の開始の中の同期の完了・await の地図の hook の Remove を含む歩と、それを経路に含む状態からの歩を除く）で、同じ入力列で、個体を見る順を前からと後ろからにした 2 つの中核を、各 pump の後で比べ、次が一致する: (a) 個体を（名前, その名前の中の世代）で指した状態の集合（親も同じ形で指す。研究のモデルの `canon()` と同じ）と個体の数、(b) 個体ごとの効果の列、(c) 要求と Remove の結果、(d) 名前ごとの枠の状態（空き・保持者・隔離）と待っている世代の順（保持者と世代は (a) と同じ（名前, 世代）の形で指す）、実体の数、持ち主の居ない実体の数、残りの予算、閉鎖の有無（研究のモデルの `canon()` の `slot`・`phys`・`orph`・`bud`・`disposed`。外部計画レビュー 2 巡目の指摘 2）。**別の個体の効果どうしの前後は比べない**（独立な兄弟の PreLoad の開始の前後は見る順で入れ替わってよい。外部計画レビューの指摘 6）。個体どうしの順の契約は S1・S2・S6・S14・S16・S19・S23 が見る |
  | L1 | 完了しうる段が 1 つも無い状態では、どの個体も「終わった」か「閉じていない Ready」で、未決着の要求と Remove が無い |
  | L2 | 1 回の pump の中の、規則の適用の回数（閉じる規則の周と、進める規則の歩の和）が 10,000 以下（回り続ける pump を捕まえる。研究 §14 の 4） |

  **閉鎖（`Dispose`）で終わる個体の扱い。** 閉鎖は撤去ではなく、同期の打ち切りである。出口を走らせず、子と走っている段を待たずに、その場で全部の個体を「閉鎖」で終わらせる。上の検査のうち、次だけが変わる。

  | 記号 | 「閉鎖」で終わる個体と、閉鎖の後 |
  |---|---|
  | S2 | 前半（子孫が全部終わってから終わる）を当てない |
  | S12 | 「持ち主の居ない実体が無い」を、閉鎖の後は当てない。二重のロードは当てる |
  | S21 | 当てない（出口の要る段を残してよい。例: `dispose_in_state_notice_starts_nothing` では、scope は作られていて `ScopeRelease` は始まらない） |
  | R4 の検査（始めた段の完了を待ってから終わる） | 当てない |
  | L1 | 閉鎖の後は当てない（全部の個体が終わっている）。待ち手が残らない事は S7 が見る |

  他は閉鎖でも変わらない。特に S7（待ち手は 1 回だけ決着する）、S10（新しい仕事を始めない）は、閉鎖の後こそ見る。「閉鎖」以外の理由で終わる個体には、閉鎖の前と同じ検査を全部当てる。残った実体・scope・走っている段を誰がどう片付けるかは、中核の外（port）の問いで、K2 の A0 が決める。

  **契約の例**（`case:<id>`。21 件。1 件ごとに、個体を前から見る中核と後ろから見る中核の両方で流す。期待は 2 つの方向で同じで、`reentry_follows_creation_order` だけが方向ごとの期待を持つ。前から見る中核は、見る順の生成引数を渡さずに既定で作る（既定の取り違えを見るため）。期待は run の前にここで固定した。「流す」は、始まっている段を成功で全部完了させ、効く物が無くなるまで続ける事）

  | id | 定義 | 入力列と期待 | 期待の出どころ |
  |---|---|---|---|
  | `preload_cancel_runs_cleanup` | A: 根 | Add(A) → A の要求を取り下げ → A の PreLoad が取消で戻る。期待: 次に始まる段は PreLoad の出口（`OnAfterUnLoaded`）。それと scope の出口（Scene 所有の asset の解放 → `Dispose`）を完了させると、A は取り下げで終わり、枠は空く | `SceneDirectorCancellationTests.CleanupCanceledScene_CallsAfterUnLoad` |
  | `preload_failure_runs_cleanup` | A: 根 | Add(A) → PreLoad が失敗。期待: 次は PreLoad の出口で、要求はまだ決着していない。流すと、A は失敗で終わり、要求は失敗（解放の例外なし）で決着する | `SceneDirector.Unloading.cs` の取消の掃除（AfterUnload → ReleaseScene → Dispose） |
  | `load_failure_then_release_failure` | A: 根 | Add(A) → PreLoad 成功 → 実体のロード成功 → 論理の入口が失敗。期待: A は「失敗」で閉じ、要求はまだ決着していない。続く実体の unload が解放の失敗で戻ると、A は `ReleaseFailed` で終わり、要求は「失敗」と解放の例外の両方で決着し、名前 A は隔離になる。次の Add(A) は拒否され、個体は増えない | `SceneFailureReclaimTests.ReclaimReleaseFailure_RequestsSettleWithCleanupFailure` |
  | `required_child_failure_fails_parent` | P: 根、C: P, 必須 | Add(C) → P の PreLoad 成功 → C の PreLoad 失敗。期待: P も C も「失敗」で閉じる（P は取り下げではない）。流すと両方とも失敗で終わり、C を求めた要求は失敗で決着する | `05-scene.md` §5.14「Ready の前の失敗」 |
  | `rejoin_binds_under_new_parent` | R: 根、M: R, 必須、L: M, 要求 | Add(L) → Remove(M の 1 世代目) → Add(M) → Add(L)。期待: 最後の要求は、M の 2 世代目の下の L の 2 世代目を指し、L の 1 世代目は M の 1 世代目の下のまま、各世代の要求は 1 件ずつ。流すと、M の 1 世代目は外されて終わり、その下の L の 1 世代目の要求は「親が閉じた」で決着する。M・L の 2 世代目は、古い世代が終わった後で枠を取り、Ready に達する | `05-scene.md` §5.14「同じ名前の次の世代」 |
  | `tree_preload_before_physical_load` | P: 根、M: P, 必須、N: P, 必須、L: N, 必須 | Add(P) → P・M・N の PreLoad 成功（L の PreLoad は走っている）。期待: P は実体のロードを始めていない。L の PreLoad が失敗すると、P も失敗で閉じ、実体のロードは 1 つも始まっていない。流すと全部が終わり、実体は 1 つもロードされない | `SceneDirector.Loading.cs` の `LoadSceneBase` の再帰 |
  | `third_request_keeps_demand` | A: 根 | Add(A) を 3 回 → 要求を 2 件取り下げ。期待: A は閉じず、未決着の要求は 1 件。A を Active まで進めて `OnStabled` を戻すと、残った要求は Ready で決着する | 研究 §14 の 8 |
  | `child_end_restarts_parent` | P: 根、D: P, 要求 | Add(D) → P と D を Ready まで進める → Remove(P)。流すと、外からの入力なしで全部の個体が終わる | 研究 §14 の 4 |
  | `quarantined_required_child` | P: 根、A: P, 必須、B: P, 必須 | Add(P) → P の PreLoad 成功 → Remove(P の 1 世代目) → Add(P) → A・B の PreLoad が取消で戻る → A・B の PreLoad の出口を完了 → A の scope の出口は成功、B の scope の出口（Scene 所有の asset の解放）は解放の失敗（B は隔離）→ P の 1 世代目の後始末を完了 → P の 2 世代目の PreLoad 成功。期待: P の 2 世代目は「失敗」で閉じ、A・B の 2 世代目はどの段も始めていない。流すと全部が終わる | 研究 §14 の 1 |
  | `ancestor_with_own_demand_survives` | P: 根、D: P, 要求 | Add(D) → Add(P) → P の PreLoad・実体・論理・表示が成功 → D の PreLoad が失敗 → P の `OnStabled` が戻る。期待: P は Ready で閉じていない。流すと、D は失敗で終わり、D の要求は失敗で決着する | `SceneFailureReclaimTests.AutoCreatedAncestorJoiner_ChildPreLoadFault_AncestorReachesReady` |
  | `ondemand_child_starts_at_parent_active` | P: 根、D: P, 要求 | Add(D) → P の PreLoad 成功。期待（Δ7 の印）: D はどの段も始めていない。P の実体・論理・表示が成功すると、期待（Δ6 の印）: P の `OnStabled` は始まって戻っておらず、D の PreLoad は始まっている。**今の製品と違う事を意図した例**（今は Δ7 で D の PreLoad が P の PreLoaded の間に走り、Δ6 で子は親の Ready の後に始まる） | 研究 §8.3 の Δ6・Δ7 |
  | `addchild_starts_at_parent_active` | P: 根、D: P, 要求 | Add(P) → P の PreLoad 成功 → AddChild(P の個体, D)。期待: 受理され、D の個体は P の個体の下に在り、どの段も始めていない。P の実体・論理・表示が成功すると、P の `OnStabled` が戻る前に D の PreLoad が始まる（Δ6 の印。今の製品と違う事を意図した例） | 研究 §8.3 の Δ6、`SceneDirector.Loading.cs:665-671`（今は親の Ready の後） |
  | `initialize_self_remove_skips_loaded` | A: 根 | Add(A) → PreLoad・実体のロードが成功 → 論理の入口の `Initialize` の中で、同期に Remove(A)。期待: `OnLoaded` は始まらず、`OnPreUnLoaded` も走らない。A の `SceneState` は `WaitLoadChildScene` から `LoadCanceled` を書く。流すと、実体の unload と PreLoad の出口を通り、`AfterUnloading` を書いて、A は「外された」で終わる。Remove の結果は外された、Add の結果は NotReady（外された） | `SceneDirector.Loading.cs:1554-1557`、研究 §10.3（PR #309 の反例） |
  | `added_effect_sync_remove` | A: 根 | Add(A) → A を Active まで進める → port が `Added` の効果を受けた時に、同期に Remove(A) を呼ぶ。期待: `OnStabled` は始まらない（閉じた個体は前進しない）。A は `PreUnloading` から片付けへ回り、流すと「外された」で終わる。Add の結果は NotReady（外された）、Remove の結果は外された | 研究 §6.3 の R3（効果の受け手からの再入）。A2 の反例 |
  | `release_failed_waits_children` | R: 根、M: R, 要求、L: M, 要求 | Add(L)（R と M は作られる）→ R・M・L を Ready まで進める → Remove(R) → L と M の退場を完了 → M と L の実体の unload が始まる → M の unload が解放の失敗で戻り、L の unload は成功する（L の後始末はまだ）。期待: M は終わっていない。L の後始末を完了して L が終わった後で、M は `ReleaseFailed` で終わり、名前 M は隔離になる。流すと R も終わり、R の Remove は部分木の解放の失敗で決着する | 研究 §9.4 の反例 6（根でない親の解放が子の終わりより前に始まる、今の 3 相の順の形） |
  | `dispose_in_state_notice_starts_nothing` | A: 根 | `PreLoading` の通知の受け手が同期に `Dispose` を呼ぶ用意をして Add(A)。期待: port が始めた段は 0、Add は受理されていて、その要求は「閉鎖」で決着する | 外部実装レビュー（`ce7ac7f8`） |
  | `deferred_removes_close_from_top` | P: 根、N: P, 必須、K: N, 必須、L: N, 必須 | Add(P) → 4 つの PreLoad と P・N の実体のロードが成功 → K と L を Ready まで進める → Remove(L) → Remove(N)。期待: どちらもまだ閉じていない。N を Ready まで、続けて P を Ready まで進める。期待: N は「外された」、K と L は「親が閉じた」で閉じる。L の退場（表示・論理の出口）を完了しても、L の実体の unload は始まらない。K の退場を完了すると始まる。流すと、N・K・L は終わり、P は残り、L と N の Remove は 1 回ずつ決着する | §2.3 の「上の物だけが効く」 |
  | `demand_lost_together_withdraws_all` | P: 根、A: P, 要求、B: A, 要求 | Add(B) → P を Active まで、A の PreLoad が成功 → B の要求を取り下げ。期待: P・A・B の全部が「取り下げ」で閉じ、流すと全部が取り下げで終わる | A2 の再レビュー（閉じる向きの読み違い） |
  | `demand_lost_in_two_branches` | R: 根、N: R, 必須、M: N, 要求、L: M, 逐次 | Add(M) → R・N の PreLoad と実体が成功 → N の論理・表示が成功（`OnStabled` は戻さない）→ M の 1 世代目の PreLoad 成功 → Remove(L の 1 世代目) → Add(L) → M の 1 世代目の要求を取り下げ → Remove(N の 1 世代目) → Add(N) → Add(L) → N の 2 世代目の要求を取り下げ → L の 1 世代目の PreLoad が取消で戻り、PreLoad の出口が完了し、scope の出口が解放の失敗。期待: R と、M の 1・2 世代目は、どれも「取り下げ」で閉じている。流すと全部が終わる | A2 の再レビュー（見る順に依る反例） |
  | `remove_in_ready_notice_waits_for_ancestor` | P: 根、N: P, 必須、K: N, 必須、L: N, 必須 | Add(P) → N・K・L を Ready まで進める → Remove(N)（遅らせる）→ P の Ready の通知の受け手が同期に Remove(L) を呼ぶ用意をして、P を Ready まで進める。期待: N は「外された」、K と L は「親が閉じた」で閉じる。流すと P は残り、L と N の Remove は 1 回ずつ決着する | A2 の再レビュー |
  | `reentry_follows_creation_order` | P: 根、D: P, 要求 | Add(D) → P の PreLoad・実体・論理が成功 → P の `OnStabled` が、開始の中で同期に失敗する用意をして、P の表示が成功。期待: D の PreLoad が始まった回数は、前から見る中核（既定）で **0 回**、後ろから見る中核で **1 回**。どちらも P は「失敗」、D は「親が閉じた」で閉じ、流すと全部が終わる | 外部計画レビュー（`f2ef618c`）。R7 の見る順 |

  **hook の中の await の地図**（`hazard:<id>`。hook がある Remove を出し、その完了を hook の中で待つ。期待「止まらない」は L1 を満たす事、「止まる」は L1 の違反が出る事。予算は (2,1,0,1,0,0)、世代の上限は各 2）

  | id | 定義 | hook と待つ相手 | 期待 |
  |---|---|---|---|
  | `stabled_awaits_parent_removal` | P: 根、D: P, 要求 | D の `OnStabled` が P の Remove を待つ | 止まらない |
  | `stabled_awaits_self_removal` | 同上 | D の `OnStabled` が自分の Remove を待つ | 止まらない |
  | `required_stabled_awaits_root_removal` | P: 根、C: P, 必須 | C の `OnStabled` が P の Remove を待つ | 止まらない |
  | `nested_required_awaits_root_removal` | P: 根、N: P, 必須、M: N, 必須 | M の `OnStabled` が P の Remove を待つ | 止まらない |
  | `incremental_stabled_awaits_parent_removal` | P: 根、N: P, 必須、I: P, 逐次 | I の `OnStabled` が P の Remove を待つ | 止まらない |
  | `ondemand_under_required_awaits_parent_removal` | P: 根、N: P, 必須、D: N, 要求 | D の `OnStabled` が N の Remove を待つ | 止まらない |
  | `stabled_awaits_sibling_removal` | P: 根、X: P, 要求、Y: P, 要求 | X の `OnStabled` が Y の Remove を待つ | 止まらない |
  | `required_stabled_awaits_own_removal` | P: 根、C: P, 必須 | C の `OnStabled` が自分の Remove を待つ | 止まる |
  | `nested_required_awaits_direct_parent_removal` | P: 根、N: P, 必須、M: N, 必須 | M の `OnStabled` が N の Remove を待つ | 止まる |
  | `loaded_awaits_self_removal` | P: 根、D: P, 要求 | D の `OnLoaded` が自分の Remove を待つ | 止まる |
  | `loaded_awaits_parent_removal` | 同上 | D の `OnLoaded` が P の Remove を待つ | 止まる |
  | `preloaded_awaits_self_removal` | 同上 | D の `OnPreLoaded` が自分の Remove を待つ | 止まる |
  | `preunload_awaits_parent_removal` | 同上 | D の `OnPreUnLoaded` が P の Remove を待つ | 止まる |
  | `afterunload_awaits_self_removal` | 同上 | D の `OnAfterUnLoaded` が自分の撤去の完了を待つ | 止まる |
  | `preunload_awaits_sibling_removal` | P: 根、X: P, 要求、Y: P, 要求 | X の `OnPreUnLoaded` が、同じ撤去に入っている Y の Remove を待つ | 止まる |

- 誤った実装の patch（AC-6）。patch の file は判定 C の担当が言明から書き、evidence bundle に入れる。限定 filter は `--only <名指しの検査>`。

  | patch | 言明（中核に入れる誤り 1 つ） | 名指しの検査 |
  |---|---|---|
  | P1 | 閉じる規則と進める規則を、個体を見る順のまま混ぜて 1 個体ずつ適用し、定義の持ち物の子を 1 歩に 1 つずつ作る | `explore:poison`、`explore:mixed_inc_req` |
  | P2 | pump が 1 巡で打ち切り、1 件進んだ後に見直さない | `case:child_end_restarts_parent` |
  | P3 | PreLoad が失敗・取消で戻った時に、PreLoad の出口（`OnAfterUnLoaded`）を飛ばす | `case:preload_cancel_runs_cleanup` |
  | P4 | Add の結果を、個体の終わりではなく閉じた時に渡す | `explore:single` |
  | P5 | 解放の失敗で終わった個体の要求へ、解放の例外を載せない | `case:load_failure_then_release_failure` |
  | P6 | 必須の子の失敗を親へ伝える前に、需要を見直す | `case:required_child_failure_fails_parent` |
  | P7 | 合流の相手を、親の個体を照合せずに名前だけで探す | `case:rejoin_binds_under_new_parent` |
  | P8 | 実体のロードの前に待つ PreLoad を、直接の子だけにする | `case:tree_preload_before_physical_load` |
  | P9 | 同じ個体への要求を 2 件までしか数えない | `case:third_request_keeps_demand` |
  | P10 | 閉じた時に、進行中の実体のロードを待たずに下りる | `explore:single` |
  | P11 | 閉じた個体を Ready まで前進させてから外す（今の製品の保留の形） | `explore:single` |
  | P12 | 同じ撤去の仲間の退場を待たずに、実体の unload を始める | `explore:chain_fault` |
  | P13 | 仲間の実体が外れるのを待たずに、後始末の hook を始める | `explore:chain_fault` |
  | P14 | 実体の解放に失敗した個体を、子の終わりを待たずに終わらせる | `case:release_failed_waits_children` |
  | P15 | 必須の子への Remove を、親の Ready を待たずにすぐ効かせる | `explore:required_exit` |
  | P16 | 名前の枠を列の順に渡さない（待っている個体のうち、見た順に最初の物が取る） | `explore:required_exit` |
  | P17 | 祖先にも遅らせた Remove が在る個体の Remove を、自分の閉鎖の根で効かせてよい | `case:deferred_removes_close_from_top` |
  | P18 | `Dispose` が待ち手を決着させるだけで、個体を終わらせず、pump を止めず、その後に届いた段の完了も処理する | `explore:single` |
  | P19 | 閉鎖の根が、子孫の終わりを待たずに退場を始める | `explore:ondemand_exit` |
  | P20 | 失敗した段（実体のロード・論理）を入った物として扱い、その出口を走らせる | `explore:single` |
  | P21 | 論理の段の入口の「中断」を成功として扱う（論理の出口を要る事にする） | `case:initialize_self_remove_skips_loaded` |
  | P22 | 閉じる規則が、既に閉じた個体にも「進めた」と答える | `explore:single` |
  | P23 | 前進の失敗で、枠を返さずに終わる | `explore:single` |
  | P24 | 隔離した枠を取ってよい | `explore:single` |
  | P25 | 閉じた事を子孫へ伝えない | `explore:ondemand_exit` |
  | P26 | Remove の結果を、終わりではなく退場で決着させる | `explore:single` |
  | P27 | 需要が無くなっても閉じない | `explore:single` |
  | P28 | 失敗で閉じた個体の要求を「外された」で決着させる | `explore:single` |
  | P29 | 必須の子の失敗を親が無視して進む | `explore:required_exit` |
  | P30 | 閉じた後に戻った `OnStabled` で Ready を立てる | `explore:single` |
  | P31 | 子孫が静かになるのを待たずに論理の退場を始める | `explore:chain_fault` |
  | P32 | 片付けが `OnStabled` の戻りを待つ | `hazard:stabled_awaits_parent_removal` |
  | P33 | 枠が塞がっていても、列の先頭でなくても、取る | `explore:single` |
  | P34 | `AddChild` の子を、親の Active ではなく親の Ready（`OnStabled` の戻り）の後に始める（今の製品の形） | `case:addchild_starts_at_parent_active` |
  | P35 | 論理の段へ入る前に片付けへ回った個体で、`LoadCanceled` を書かずに実体の unload を始める | `explore:single` |
  | P36 | 効果を、状態を書き終える前にその場で port へ渡し、受け手から呼ばれた API の中でも pump が周回する（効果は 1 回ずつ渡す） | `explore:single` |
  | P37 | （検査の側の誤り）探索の鍵が、個体の遅らせた Remove の欄を落とす | `key:covers_all_fields` |
  | P38 | scope の出口の解放の失敗で、枠を隔離しない | `case:quarantined_required_child` |
  | P39 | 枠の guard が「定義の持ち物の子が全部作られている」を見ない | `explore:grid_fan_req_inc_r2` |
  | P40 | 閉じる規則を、効く個体を集めずに 1 個体ずつ閉じて伝える | `explore:grid_fan_req_req_r2` |
  | P41 | `Dispose` の後も、渡していない段の開始を渡す | `case:dispose_in_state_notice_starts_nothing` |
  | P42 | `Dispose` の後は、決着も含めて渡していない効果を全部捨てる | `explore:single` |
  | P43 | 枠の待ちの列を、個体を作った順だけで並べる | `explore:grid_line_req_req_a3` |
  | P44 | （検査の側の誤り）C1 の比較を、1 つおきの遷移で飛ばす | `explore:required_plain` |
  | P45 | 需要の見直しで、当たる個体を集めずに、閉じた個体ごと（見る順）に、その親から根まで上がりながら需要 0 の個体を 1 つずつ閉じて伝え、終わってから次の閉じた個体へ移る | `case:demand_lost_in_two_branches` |
  | P46 | 祖先に遅らせた Remove が在っても、Ready の前の親が居なければ、必須の子への Remove をすぐ効かせる | `case:remove_in_ready_notice_waits_for_ancestor` |
  | P47 | 見る順の生成引数の既定を、後ろから（新しい順）にする | `case:reentry_follows_creation_order` |
  | P0 | 中核の API が事実を書かずに戻る（中核の無い状態） | 全部のシナリオ・契約の例・await の地図 |

  名指しは、研究のモデルで同じ変異を最初に検出した検査を写した（P14・P21・P34〜P38・P0 は新しい例で、P17・P39〜P47 は revision 5 の試作で名指した。P0 の外の 47 本は、凍結の前に試作の中核と検査に当てて、名指しが `FAIL` になる事を確かめた。§5.1）。P37 は、鍵を作る reflection に「その欄を除く」条件を一時に足す patch で書く（遅らせた Remove の有無は他の欄にも現れるので、探索の結果では区別できない。外部計画レビューの指摘 7）。名指しの検査が赤にならなければ、その規則は守られていない（AC-6 の不成立）。判定 C は、赤にならない patch を見つけたら、検査の穴として B へ戻す。

- 全回帰ゲートの適用除外: なし（中核の source を Runtime の assembly に置くので適用する。証拠の監査を省くので、判定 C の GO の後、最終の head で 1 回流す）
- 全回帰ゲートの実行条件: `-WithGraphics` を付けて流す（`pwsh tools/run-tests.ps1 -WithGraphics`、空 filter）
- 統合・Unity テスト: 起点 filter（上）と全回帰ゲートだけ。中核の振る舞いを Unity の上で見る test は無い
- 操作・実行時・目視条件の検証経路: 対象なし（操作・実行時・目視を伴う条件が無い）
- 未知の操作経路の疎通結果: なし
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし
- 判定 C の照合 script の方式: なし（program の出力の行と終了コードを、判定 C の担当が読む）
- 機械検査: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`、CI の `offline-checks`
- A0/A1 主担当・モデル・ベンダー: Claude Opus 5.5（Anthropic）。研究の文書を書いた session とは別の session
- 独立レビュー・証拠の監査の担当: 省略（`risk: normal`）
- 独立性の推奨（別系列）を満たせない場合の記録: A2 は同じモデルの別 session（下の §5.1）。共通の盲点がありうる

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビュー（2026-12-20。どちらも起草と同じモデル（Claude Opus 5.5、Anthropic）の別 session（subagent）。互いの所見を見ていない。同じ系列なので共通の盲点がありうる）:
  - アーキテクチャゲート: 入力は固定 base `58012ddf` の clean な detached checkout と、本書の A1 初稿の固定 copy（sha256 `d4f48c285197ae7fcf24f0b63236ca1bbbeb3d0d822fb6c7be5629a7acfa51b2`）。担当が HEAD・clean・hash を照合した。指摘 10 件（阻害 1、要修正 6、軽微 3）
  - 目的レビュー: 入力は §1 の目的と利用者の原文だけ（sha256 `91c1da76ad49de7679c7bf94fcb7115350f3d0daff037616661ff27ede766f9e`）。問いは「何を保証すべきか」「何を作らないべきか」
  - 高リスクの代替構成のレビュー: 行わない（`risk: normal`）
- A3 統合担当・モデル: 起草と同じ session（Claude Opus 5.5）
- A3 の採否（アーキテクチャゲート）:

  | # | 重さ | 指摘 | 採否 | 直した所 |
  |---|---|---|---|---|
  | 1 | 阻害 | 探索器の健全性の AC が無い。鍵が中核の自己申告で、欄を落とすと違う状態が同じ鍵になり `PASS` する。名指しされないシナリオと「止まらない」hazard は空振りの探索でも通る。中核の無い状態の run が AC でない | 採用 | 鍵は検査の側が reflection で全部の field から作る（§3）。到達の目標と AC-10。P0（中核の無い状態）と P37（鍵が欄を落とす）を AC-6 に足した。I4 の経路 |
  | 2 | 要修正 | `Kernel/` の中で製品の `public partial class` の続きを書くと AC-1 を抜ける | 採用 | I1 の経路 (f)(g)、AC-1 の (5)(6) |
  | 3 | 要修正 | Unity で compile できない .NET 8 の API が AC に掛からない。link の下限が無い | 採用 | AC-2 の (3)（`netstandard2.1` の build と link の下限）。Unity の起点 filter の run を判定必須へ移した（§5） |
  | 4 | 要修正 | 中核が `SceneLifecycleManager` を持つと、K2 で `SceneState` の書き手が 2 つになる。`Stopwatch` に依る | 採用 | 中核は遷移を効果として出し、enum だけに依る。偽の port が `SceneLifecycleManager` に適用する（§2.3・§2.5・§3） |
  | 5 | 要修正 | R3（再入しない）を探索していない。`Added` の受け手が同期に Remove(P) を呼ぶ順で、閉じた個体が前進しても検出されない | 採用 | §5 の再入の探索、契約の例 `added_effect_sync_remove`、P36 |
  | 6 | 要修正 | 期待を code で弱めても AC-3〜AC-5 を通る | 採用 | AC-9（判定 C が §5 の表と code を 1 件ずつ照合する） |
  | 7 | 要修正 | CI の所要が上限を超えた時の扱いが無い。AC-1 が timeout の変更を塞ぐ | 採用 | §2.4 の停止規則に CI の超過を足し、A の revision で timeout を変える事にした |
  | 8 | 軽微 | 遅らせた Remove の効く条件の置き場所 | 採用 | `KernelGuards.cs` へ移し、理由を §3 に書いた |
  | 9 | 軽微 | `.meta` の検査が無い | 採用 | I1 の経路 (h)、AC-1 の (7) |
  | 10 | 軽微 | risk の理由が循環している。C' を省くなら 1・5 の自己検査を AC にする事が `normal` の前提 | 採用 | §0 の risk の理由を書き直した。`normal` は保つ |

- A3 の採否（目的レビュー。回答を初稿と突き合わせた）:

  | 回答の項 | 初稿との関係 | 採否 |
  |---|---|---|
  | 判定の決定性（同じ入力列から同じ判断） | 初稿は §2.5 の制約だけで、検査が無い | 採用。E7 と AC-10 |
  | 規則の組だけで閉じる（例外を足さない） | 初稿の E5・AC-7 に在る | 変更なし |
  | 総当たりの範囲を結果に明示する | 初稿は `PASS` の行の中身を決めていない | 採用。AC-3 の行に状態の数・遷移の数・打ち切った枝の数・所要を入れた |
  | Unity に依らない事を assembly の境界で機械的に確かめる | 初稿の AC-2 に在る | 変更なし（AC-2 の (3) で強めた） |
  | owner が一目で読める結果。打ち切りも正当な結果 | 初稿は §2.4 で打ち切りを扱うが、結論の欄が無い | 採用。§6 に owner 向けの結論の欄 |
  | 契約の例を K1b で現行の実装に当てられる形にする | 初稿に無い | 採用。§2.5 の制約（観測の語彙で書く） |
  | 作らない物: 配線、突き合わせ、開発者向けの API・UI、非同期の基盤、1 つしか使わない抽象、汎用の状態機械、テレメトリの基盤、性能の最適化、前もった例外の備え | 初稿の対象外と一致する。`KernelSnapshot` は反例の表示と一部の検査だけに使い、記録の基盤にしない。所要の測定は E2 の停止の判断だけに使う | 変更なし |

- 外部計画レビュー 1 巡目（2026-12-20、PR #316 の review、対象 `30f5f813`。owner が研究と Python のモデル（`159c1646`）と base の `SceneLifecycleManager` と照合した。分割は妥当との所見）。7 件とも研究のモデルの該当の行（根を除く待ち、`released()`、`X_SCOPE` の `releaseFailed`、`canon()`）を読んで確かめ、全部を採った:

  | # | 重さ | 指摘 | 採否 | 直した所 |
  |---|---|---|---|---|
  | 1 | P1 | `root_last` の待ちの相手から閉鎖の根を除かないと、根と子が循環して止まる | 採用 | §2.3 の出る時の guard と注、§5 の S6・S16 |
  | 2 | P1 | 解放に失敗した親を子の後始末が待つと循環する。解放の失敗の確定を「外れた」に数える | 採用 | §2.3 の「実体が外れた」の定義、S16 |
  | 3 | P1 | scope の解放の失敗でも隔離しないと、`quarantined_required_child` の B を隔離する根拠が無い | 採用 | §2.3 の段の表（Scene 所有の asset の解放を深さ 1 の出口へ移し、失敗しうるとした）と名前の枠・失敗の分類、契約の例 2 件の文、P38 |
  | 4 | P1 | GO に AC-9・AC-10 が入っていない | 採用 | §2.4 の判定定義 |
  | 5 | P1 | 偽の port の `SceneLifecycleManager` の `Stopwatch` が鍵に入ると E7 が失敗する | 採用 | §3 の `KernelExplorer.cs`（鍵へは `State` だけを写し、出力だけの記録を除く） |
  | 6 | P1 | 独立な兄弟の効果の前後は見る順で入れ替わるので、効果の列の完全一致は C1 にできない | 採用 | §5 の C1（状態は名前と世代で整列して比べ、効果は個体ごとの列だけを比べる） |
  | 7 | P2 | P37 は探索の結果では赤にならない。欄の欠落を直接見る検査にする | 採用 | 検査 `key:covers_all_fields`、P37 の名指し |

- 外部計画レビュー 2 巡目（2026-12-20、PR #316 の review、対象 `08d49091`。修正差分だけを読み、1 巡目の 7 件は全部反映済みとの所見）。2 件とも研究のモデル（`freeze()` が予算を含む、`canon()` が枠・実体・予算・閉鎖を含む）で確かめ、採った。どちらも凍結済みの条件はまだ無いので、2 巡目の阻害の基準ではなく、主担当の採否で入れた:

  | # | 重さ | 指摘 | 採否 | 直した所 |
  |---|---|---|---|---|
  | 1 | P1 | 重複の判定の鍵に探索の側の残りの予算が無いと、予算だけ違う状態の片方の枝が落ちる | 採用 | §3 の `KernelExplorer.cs`、検査 `key:budget_distinguishes`、AC-10 |
  | 2 | P2 | C1 の比較に名前の枠の状態が無いと、片方の見る順でだけ隔離が空きに戻る誤りを見逃す | 採用 | §5 の C1 の (d) |

  PR の本文の patch の数（37 → 38）も直した。外部計画レビューの完了の条件（`flow.md` の「計画の外部レビュー」: 前巡の阻害の指摘が閉じ、修正差分に新しい阻害の指摘が無い）は、この修正差分（2 件と本文の数）を owner が見て凍結を判断する時に確かめる。読むレビューの 3 巡目は重ねない。
  受け入れ条件（AC-10 の中身、GO の定義）と段の表を変えたので、影響する A2 観点（アーキテクチャゲート）の再レビューの要否を見た。行わない。変えた所は全部、指摘が示した研究のモデルの規則への一致で、責務の配置・依存・公開面は変えていない（Scene 所有の asset の解放を深さ 2 から深さ 1 の出口へ移したのは段の表の 1 行で、`KernelStageTable.cs` の中に閉じる）。2 巡目は外部計画レビューが修正差分だけを読む（`flow.md` の「計画の外部レビュー」）
- 外部計画レビュー 3 巡目（2026-12-20、対象 `73f4c53e`）: 2 巡目の 2 件は解消、修正差分に凍結を妨げる指摘は無い。完了の条件を満たした
- 凍結の前の判定 C の判断可能性の点検（主担当、2026-12-20。owner の凍結の条件）: AC ごとに、判定 C が凍結した文だけで合否を決められるかを見た。
  - 確かめた事: CI の `offline-checks` は Draft の PR でも `pull_request` で動く（PR #316 で既存の job が走った）ので AC-8 を取れる。`netstandard2.1`・`LangVersion` 9.0 の一時の csproj は、この PC の `dotnet` で build できる（`SceneState.cs` で試した）ので AC-2 の (3) を取れる。AC-1・AC-2 の (2) は検索、AC-7・AC-9 は code と §5 の表の読みで決まる
  - 凍結版で書き足した事（どの条件の合否も変えず、読み方を 1 つに決めただけ）: program の出力の形と終了コード（§5）、patch の名指しが複数の時は全部が `FAIL`（§2.4）、Unity の起点 filter の run の合否（§5）
  - 残る判断: AC-6 の patch は、言明から判定 C が実装に合わせて書く。言明が実装の形に当てはまらない時は、`flow.md` の「当て直し」と同じく言明を変えずに書き、変えられない時は新しい事実として扱う
- 影響する A2 観点の再レビュー（A2 の反映について）: 行わない。変えた所は全部アーキテクチャゲートの担当が出した直し方の採用で、目的・利用者の文言は変えていない。2 巡目は Draft PR の外部計画レビューが読む（`flow.md` の「計画の外部レビュー」）

- **revision 5**（2026-12-20。主担当は revision 4 の B と同じ session。Claude Opus 5.5。同じ session が自分の実装の誤りを計画の側から見るので、独立性は下の A2 の再レビューと外部計画レビューで補う）
  - 入力: 外部実装レビュー 2 通（PR #316 の issue コメント、2026-12-20T13:17Z と 13:21Z。どちらも読んだ head は `ce7ac7f8`）。指摘 4 件は全部、`ce7ac7f8` の copy で再現した。

  | # | 出どころ | 指摘 | 採否 | 直した所 |
  |---|---|---|---|---|
  | 1 | 1 通目の 1（`x_inc_relfail`） | 隔離の後、既に居る逐次の子の `OnPreLoaded` が走るかどうかが、見る順で決まる | 採用（指摘の案の guard） | §2.3 の枠の guard、`grid_fan_req_inc_r2`、P39 |
  | 2 | 1 通目の 2（`x_poison2`） | 2 つの必須の子が隔離された時、終わりの理由が見る順で入れ替わる | 採用 | §2.3 の R7（効く個体を集めてから閉じる）、`grid_fan_req_req_r2`、P40 |
  | 3 | 2 通目の 1 | 状態の通知の受け手が `Dispose` すると、戻った後に段が始まる | 採用 | §2.3 の R6、S10、契約の例 `dispose_in_state_notice_starts_nothing`、受け手からの `Dispose` の探索、P41・P42 |
  | 4 | 2 通目の 2 | 重複の判定の鍵に再入の有無が無く、再入のシナリオの再入の無い経路が C1 の比較から落ちる | 採用（指摘の 2 つ目の案。再入なしの探索を別に走らせる。鍵に足す案だけでは、C1 の比較が別の理由で落ちた時に見えない） | `*_plain` の 4 件、AC-10 の `c1=`、P44 |
  | 5 | 計画の時の総当たり | 名前の枠を作った順で渡すと、次の世代の親の子が先に作られた時に止まる（`ce7ac7f8` でも止まる） | 採用 | §2.3 の名前の枠、S3、`grid_line_req_req_a3`、P43 |
  | 6 | 計画の時の patch の試行 | revision 4 の P18・P36 は、言明どおりに書いても名指しを赤にしない書き方が在り、P36 は process が落ちて行が出ない書き方も在る。P17 は R7 の直しの後は `fork` で赤にならない。P22 は閉じる規則の周を数えないので終わらない | 採用 | L2 の数え方、P17・P18・P36 の言明と名指し、契約の例 `deferred_removes_close_from_top`、AC-6 の合格例 |
  | 7 | 1 通目の結びと PR #315 のコメント 7885888791 の 1 | 再入の上では不変条件 9 が成り立たない事を黙って狭めず、見る順を規則として書く | 採用 | §2.3 の R7・不変条件 9、§5 の C1 |
  | 8 | 同コメントの 2・3 | 戻らない段からの出口を事実として持つ。Δ を外した変種での一致 | 後続（今の問いを変えない） | §2.4 の後続 |

  - 試作（計画の根拠。git に入れない。判定の入力でもない）: `ce7ac7f8` の copy に上の直しと検査を入れた。引数なしの run は 95 件（`key` 2・契約の例 21・await の地図 15・`explore` 57）が全部 `PASS`、263.0 秒（この PC、単独）、状態 11,559,030・遷移 42,844,187。P0 を除く 47 本の patch は、全部、名指しの検査の `FAIL` の行が出た
  - 試作の広い総当たり（§5 に入れない。上限で切った物は、そこまでに違反が無い事だけを言う）: 3 個の名前の形 18 × 予算 5 の 90 件で違反 0（76 件は最後まで、14 件は 1,000,000 状態まで。下の A2 の再レビューの直しの後の試作でも、200,000 状態までで違反 0）。4 個の名前の形 54 × 予算 2 の 108 件で違反 0（21 件は最後まで、87 件は 250,000 状態まで。受け手からの `Dispose`・L2 の数え方・A2 の再レビューの直しを入れる前の試作で流した）
  - 目的レビューのやり直し: 行わない（目的・利用者の文言を変えていない）
  - A2（アーキテクチャゲートと不変条件）の再レビュー: 行う（規則の組と検査の定義を変えたため）。担当は起草に関わっていない別 session（subagent、同じモデル。共通の盲点がありうる）。入力は固定 checkout `ce7ac7f8` と本書の固定 copy（sha256 `e1629f4553835250dcd5666240f57d2067e6e860bd936d0cb6db0aeeb2d1b120`）で、担当が照合した。試作は渡さず、担当は文から自分で直しを書いて流した。指摘 5 件（阻害 1、要修正 2、軽微 2）を全部採った:

  | # | 重さ | 指摘 | 直した所 |
  |---|---|---|---|
  | 1 | 阻害 | 需要の見直しが 1 個体ずつのままだと、別の枝で同時に需要を失った個体の理由が、見る順で入れ替わる（再入なし。4 個の名前の反例） | §2.3 の R7 の (v)、`demand_lost_in_two_branches`、契約の例を両方の順で流す事、P45 |
  | 2 | 要修正 | (v) の閉じる向きが 2 通りに読め、どちらも検査を通る | 同じ直しと、`demand_lost_together_withdraws_all` |
  | 3 | 要修正 | 祖先の遅らせた Remove が在る時の規則が、API の Remove に掛かるか読めない | §2.3（必須の子への Remove に掛ける）、`remove_in_ready_notice_waits_for_ancestor`、P46 |
  | 4 | 軽微 | S10 に取消の依頼が無い。閉鎖の後の Remove の決着が S10 の文と食い違う | S10 |
  | 5 | 軽微 | S3 は、列の途中への割り込みを見られない | §2.3 の名前の枠の文 |

  - A2 の再レビューの直しの確認: 同じ担当が修正差分だけを読み（copy の sha256 `7c5de956bea827da0689538a25b9e74e11337c9c8f144ec17372730cf44945de`）、5 件とも閉じた、凍結を止める指摘は 0 件とした。新しい指摘 2 件も採った: P45 の言明が 2 通りに読め、片方は赤にならない（要修正。言明を、担当が赤になる事を確かめた読みに決めた）、禁じる待ち (c) の例に、祖先の遅らせた Remove の下の必須の子が無い（軽微。足した）
  - 外部計画レビュー 1 巡目（2026-12-20T14:42Z、PR #316 の issue コメント、読んだ head は `f2ef618c`）: 前回の 2 件は計画の上で解消との所見。新しい指摘 2 件を採った:

  | # | 重さ | 指摘 | 採否 | 直した所 |
  |---|---|---|---|---|
  | 1 | P1 | 作った順を規則にしたのに、いつも逆順で進む中核を検出する検査が無い（E7 は同じ順の 2 回を比べ、再入の歩は C1 から外れる） | 採用。試作で既定を逆にすると、`explore:ondemand_exit`・`explore:ondemand_exit_plain` は `PASS` のままで、足した契約の例だけが `FAIL` になった | R7・不変条件 9・E3、`reentry_follows_creation_order`、P47 |
  | 2 | P2 | `Dispose` で打ち切る時に S2・S12・S21 のどこが外れるかが表に無く、文どおりに検査を書くと期待どおりの中核が違反になる | 採用。revision 4 の検査は既にこの形で外していた（R4 の検査と L1 も同じなので一緒に書いた） | §5 の「閉鎖で終わる個体の扱い」、不変条件 2〜4、S21、§2.4 の K2 の入力 |

  - 外部計画レビュー 1 巡目の後の A2 の再レビュー: 行わない。中核の規則は変えておらず、検査を 1 件足し、既に在る検査の例外を書いただけである。修正差分は外部計画レビューの 2 巡目が読む
  - 外部計画レビュー 2 巡目（2026-12-20T15:04Z、PR #316 の issue コメント、読んだ head は `3a1011bb`。修正差分だけ）: 1 巡目の 2 件は解消、凍結を妨げる指摘は無い。完了の条件を満たした

## 6. Phase B 実装結果

### revision 5 の実装結果

- 実装: §4 の「revision 5 の順序」のとおり、検査を先に直し、その後で中核を直した。変えた file は、中核の `SceneKernel.cs`・`KernelGuards.cs`・`KernelNameSlots.cs`・`KernelInstance.cs`（`KernelInstance.cs` は下の外部実装レビューの反映で変えた。発見 C の指摘で足した）、`tools/SceneKernelOfflineTests/` の 6 つの `.cs` と README、`offline-checks.yml` の `timeout-minutes`（20 → 30）、本書。file の追加・削除は無い
- 中核を変えずに流した run（§4 の revision 5 の順序の 1）: `TOTAL pass=83 fail=12 incomplete=0`
  - §4 が名指した 6 件のうち 5 件が `FAIL`: `explore:grid_fan_req_req_r2`・`explore:grid_fan_req_inc_r2`・`explore:grid_line_req_req_a3`・`case:dispose_in_state_notice_starts_nothing`・`case:remove_in_ready_notice_waits_for_ancestor`
  - **残る 1 件の `case:demand_lost_in_two_branches` は `PASS` だった（§4 の予想と違う）。** `ce7ac7f8` は閉じる規則も 1 個体ずつ適用するので、隔離された L の 2 つを順に閉じる間、残る方の枝が R の需要を保ち、R は最後に「取り下げ」で閉じる。この例が見る誤りは、閉じる規則だけをまとめて需要の見直しを 1 個体ずつ残した形（P45）で、その形では `FAIL` になる事を確かめた。受け入れ条件（AC-4 の期待と AC-6 の P45）には影響しないので、凍結した §4 の文は直さず、ここに記録する
  - 名指しの外の `FAIL` は 7 件: `explore:single`・`explore:ondemand_exit`（受け手からの `Dispose`）、`explore:grid_fan_req_req_a3`・`explore:grid_fan_req_inc_a3`・`explore:grid_fan_inc_req_r2`・`explore:grid_fan_inc_req_a3`・`explore:grid_line_req_inc_a3`
- 中核を直した後の引数なしの run（B の出口。判定の入力ではない）: 終了コード 0、`TOTAL pass=95 fail=0 incomplete=0 seconds=263.8`（この PC、単独）。状態の合計 11,559,030、遷移の合計 42,844,187。再入を持たない `explore` 53 件は全部 `c1=` が `transitions=` と等しい
- 直した所:
  - 閉じる規則: `ClosingReason` で効く個体を全部集め、`CloseTogether` が 1 度に閉じる。需要の見直し（`ReviewDemand`）も、当たる個体を全部集めてから閉じ、無くなるまで続ける
  - 枠の guard に `OwnedChildrenCreated` を足し、枠の待ちの列を祖先から見た順にした（`KernelNameSlots.Enqueue`）
  - API の Remove と閉じる規則が、同じ条件 `KernelGuards.RemoveMustWait` を読む
  - 閉鎖の後は `FlushEffects` が外の仕事か利用者に見える変化を始める効果を捨て、決着と記録は渡す
  - L2 は閉じる規則の周と進める規則の歩の和を数える
- HANDOFF の読み方を決めた所（B 適応。規則の組・責務配置・依存・公開面は変えていない）:
  - 必須の子の失敗の伝播の先の親が、同じ組に他の理由で既に居る時は「失敗」を優先する（不変条件 10 と S18 のとおり）
  - 検査に、閉鎖の後に終わっていない個体か未決着の待ち手が残れば違反にする確認を足した（§5 の「待ち手が残らない事は S7 が見る」「その場で全部の個体を終わらせる」）
  - 探索は見る順を明示して中核を作り、既定で作るのは契約の例の前から見る中核だけにした（既定を取り違えても C1 が 2 つの向きを比べ続ける）
- 最初の判断点（§2.4）の 2 度目の確認: (a) 閉じる規則は `SceneKernel.ClosingReason` の 2 つのまま、(b) 閉じる規則・進める規則・pump に子の種類か定義の順の分岐は無い（種類は `KernelDefinitions` の行としてだけ読む）、(c) 片付けを始めるのは `Step` の下りの枝だけ。停止条件のどれにも当たらない
- 検査の効き目の試し（scratch の複製で流した。判定の入力ではない）: P17・P22・P39〜P47 の 11 本は、全部、名指しの検査が `FAIL` になった
- `SceneKernel.cs` は 970 行（空行と括弧だけの行を除いて 555 行。comment を含む）。500 行を超えたが、API の受理の判断は既に `KernelRequests.Resolve` に在り、足したのは組で閉じる手順である。事実の書き込みと pump は「状態を変える道は事実を書いて pump だけ」の 1 つの規律なので分けない（§3 の理由）
- 静的な確認: `contract-audit` は errors 0・warnings 0。`Kernel/*.cs` の全部は、一時の csproj の `netstandard2.1`・`LangVersion` 9.0 でも build できた。AC-1 の (1)〜(7) と AC-2 の (2) の検索に当たる違反は無い
- Unity の起点 filter の run: step は `status=passed`・`exitCode=0`、XML は total 30・passed 30・failed 0、compile error 0、自然終了（commit の前の作業ツリーで流した。その後に変えたのは本書だけ）
- 未実行: 判定 C の全部（AC-6 の残りの patch と P0 を含む）、AC-8 の CI（この push で走る）、全回帰ゲート（判定 C の GO の後）
- Phase B 担当・モデル・ベンダー: Claude Opus 5.5（Anthropic）。計画と revision 4 の実装とは別の session
- owner 向けの結論: 外部レビューが示した反例と、計画の時に見つけた止まる順は、閉じる規則 2 つのまま、子の種類ごとの例外を足さずに直った。言えるのは §5 の予算と 3 個までの名前の形の中だけである

#### 外部実装レビュー（`34d7650a`）の反映

上の数は `34d7650a` の値である。今の値はこの節が正。PR #316 のコメント（2026-12-20T15:30Z、読んだ head は `34d7650a`）の指摘 2 件を、どちらも複製で再現してから採った。凍結した文に実装を合わせる直し（B 適応）で、§2〜§5 の文・規則の組・責務配置・公開面は変えていない。

| # | 重さ | 指摘 | 破っていた所 | 直した所 |
|---|---|---|---|---|
| 1 | P2 | 撤去が終わった後に戻った `OnStabled` の失敗が記録されない | §2.3 の Δ1（閉じた後に戻った前進の hook の例外は記録だけ） | 終わった個体に、まだ戻っていない `OnStabled` の印を残し、初めての戻りが失敗なら `LateFailureRecorded` を 1 回出す。決着した結果は変えない。閉鎖の後の完了は今までどおり捨てる |
| 2 | P2 | 段が同期に完了すると、同じ歩の後の通知からの API が探索されない | §5 の再入の探索（1 歩に 1 回までは、受け手からの API だけの制限） | 偽の port の印を、C1 を比べない歩の `ReactionFired` と、受け手の API を使った `NoticeApiUsed` に分けた |

- 足した検査: 閉じた後に戻った前進の hook の失敗の記録がちょうど 1 回である事を、全部の探索・契約の例で見る（`FakeKernelPort.DoComplete`）。選択の生成を見る `key:sync_completion_keeps_notice_choices`。契約の例は 21 件のまま
- 中核の 1 の直しを入れずに流すと、`explore:single` と `explore:single_plain` が前の検査で `FAIL` になった。2 は、直す前の port で、同期の成功の後の Loading の通知に選択の点が出ない事を確かめた
- 引数なしの run（B の出口。判定の入力ではない）: 終了コード 0、`TOTAL pass=96 fail=0 incomplete=0 seconds=274.0`（この PC、単独）。状態の合計 11,884,822、遷移の合計 44,497,737。再入を持たない 53 件は全部 `c1=` が `transitions=` と等しい。広がった探索（`single` は 369,758 → 514,287 状態、`ondemand_exit` は 46,168 → 76,804 状態）で、新しい違反は出なかった
- Unity の起点 filter の run: step は `status=passed`・`exitCode=0`、XML は total 30・passed 30・failed 0、compile error 0、自然終了（commit の前の作業ツリーで流した。その後に変えたのは本書だけ）

#### 発見 C の差し戻し 1 巡目（D1）の修正

§7 の D1 を、凍結した §2.3 の guard の表に code を合わせる直し（B 適応）として直した。§2〜§5 の文・規則の組・責務配置・依存・公開面は変えていない。

- 変えた file: `KernelGuards.cs`（`MayLeaveUpperStages`）と `SceneKernel.cs`（その呼び出しの 1 行）、本書
- 直した所: 根でない個体が実体の側へ下りる guard は、閉鎖の根の部分木の全部（`SubtreeQuiet(root)`）ではなく、生きている個体の列から `ClosureRoot` が同じで根でない個体を選び、その全部が「静か」（`IsQuiet`）かを見る。先に自分で閉じていた枝（別の閉鎖の根とその仲間）は待たない。doc comment も同じ条件を書く。後始末の guard（`MatesReleased`）と同じ仲間の選び方である
- 引数なしの run（B の出口。判定の入力ではない）: 終了コード 0、`TOTAL pass=96 fail=0 incomplete=0 seconds=298.9`（この PC、単独）。状態の合計 12,333,051、遷移の合計 46,063,135。再入を持たない `explore` 53 件は全部 `c1=` が `transitions=` と等しい
- 静的な確認: `contract-audit` は違反なし。`Kernel/*.cs` と link の 2 file は、一時の csproj の `netstandard2.1`・`LangVersion` 9.0 で build でき、エラー 0
- 最初の判断点（§2.4）: (a) 閉じる規則は 2 つのまま、(b) 子の種類・定義の順の分岐は足していない、(c) 片付けの開始の箇所は変えていない
- 未実行: Unity の起点 filter の run（変えたのは C# 9 の範囲の関数 1 つと呼び出し 1 行で、`netstandard2.1` の build で compile を確かめた。判定必須の run は判定 C が取る）。判定 C の全部、AC-8 の CI（この push で走る）、全回帰ゲート
- Phase B 担当・モデル・ベンダー: Claude Opus 5.5（Anthropic）。発見 C の session とは別の session

### revision 4 の実装結果

> ここから下は revision 4 の実装（`ce7ac7f8`）の記録である。今の実装は上の「revision 5 の実装結果」が正。この記録のうち、次の 2 つは外部実装レビューで誤りと分かった: (1)「再入のシナリオの再入の無い経路では全部の歩で比べる」は事実でない（`single` 577・`ondemand_exit` 350・`required` 843・`chain` 554 の遷移しか比べていなかった。重複の判定の鍵が再入の有無を含まないため）。(2)「要った例外の数は 0」「中核の規則の誤りは 0 件」は、revision 4 の予算の中でだけ言える（§5.1 の revision 5）。


- 実装: §3 の file を全部作った。中核は `Runtime/SceneSystem/Kernel/` の 9 file（`.meta` と folder の `.meta` は Unity が import で作った物）。検査は `tools/SceneKernelOfflineTests/` の 8 file と README。`offline-checks.yml` の matrix に `SceneKernelOfflineTests` の 1 行を足した。既存の製品の file は変えていない（`SceneState.cs`・`SceneLifecycleManager.cs` は link だけ）
- HANDOFF との差（全部 B 適応。§2.3 の規則の組、責務配置、依存、公開面は変えていない）:
  - 効果の語彙: port が観測だけで検査できるように、`KernelEffectKind` に `InstanceCreated`・`SlotTaken`・`ScopeCreated`・`Added`・`InstanceReady`・`InstanceClosed`（閉鎖の根を載せる）・`NameQuarantined`・`SlotReleased`・`InstanceEnded`・`RequestAccepted`・`RequestSettled`・`RemovalAccepted`・`RemovalSettled`・`LateFailureRecorded`・`CleanupFailureRecorded` を置いた。受理（`RequestAccepted`・`RemovalAccepted`）は、外からの `Add` の pump の中で同期の完了が個体を Ready まで進める時に、port が要求を先に知るために要った
  - Active を 2 歩にした（Stable と `Added` を出す歩と、OnStabled を切り離して始める歩）。`Added` の受け手が同期に Remove を出した時に OnStabled を始めないため（契約の例 `added_effect_sync_remove`）。要求の子の枠の guard の「親が Active」は「親が `Added` を出した後」と読んだ
  - 段の表の「出口が要る時点」を `KernelStageRow.ExitRequiredFromStart` で持ち、深さ（入った段の数）で出口を決める。PreLoad の失敗・取消は深さを PreLoad の後へ進めて出口を走らせる
  - 再入の探索（§5）: 段の開始の中の同期の完了は、入口の段（PreLoad・実体・論理の OnLoaded・ViewIn）と OnStabled に置いた。受け手からの同期の API は 1 歩に 1 回までにした（再入の経路はこれで通り、組み合わせを増やしても新しい形は増えない。制限なしでは `required` で 1 状態あたり遷移が約 160 になった）。選択の点は（個体, 点の種類, 段か状態）で指す
  - C1 の比較の外に置いた歩: pump の途中の、見る順に依る時点で外の事実が入る歩（受け手からの同期の API、段の開始の中の同期の完了、await の地図の hook が出す Remove）と、経路にそれを含む状態からの歩。前から見る中核と後ろから見る中核が、規則どおりでも違う状態に着く（例: 親の OnStabled が同期に失敗する歩で、前から見ると子の PreLoad を始める前に親が閉じ、後ろから見ると始めた後に閉じる）。再入の無いシナリオと、再入のシナリオの再入の無い経路では全部の歩で比べる
  - await の地図に到達の目標を置いた（hook が待ちを出した、止まらない物では待った hook が戻った）。中核の無い状態の探索が「止まらない」を空振りで `PASS` にしないため（AC-6 の P0）
  - Dispose の後も、port は処理待ちの段を成功で完了させる歩を出す（中核が捨てる事を S10 で観測するため。P18）
  - S3 に「枠を世代の順に渡す」の観測（前の世代が終わる前に次の世代が枠を取った）を足した（P16 の観測の口）。S20 に、受理と拒否の規則を port の記録から独立に当てる検査を足した（中核からの呼び出しの中の API は port の記録が遅れるので当てない）
  - 探索器: 状態の数の上限 12,000,000。鍵は型ごとに compile した field の読み出しで作り、生成の後に変わらないシナリオの宣言（`ScenarioSpec`・`KernelDefinitions`・`HazardSpec`）は 1 回だけ hash して使い回す（辿る field と値は reflection と同じ）。再生の前半（既に検査した歩）は検査を止めて流す（検査は状態を書かない。E7 が同じ鍵に着く事を確かめる）。偽の port は、終わった個体の記録を既定値へ戻し、処理待ちの段を（個体, 段）の順に並べる（どちらも、同じ状態を違う鍵にしないため。直す前は `incremental` が上限に当たった）
  - `SceneKernel.cs` は 864 行（空行 119・括弧だけの行 260 を除くと 485 行）。API の受理の判断は既に `KernelRequests.Resolve` に在る。残りは API・pump・効果の順・段の進めと完了で、「状態を変える道は事実を書いて pump だけ」の 1 つの規律なので分けない（§3 の理由）
  - 片付けの hook の失敗は `CleanupFailureRecorded` を出して続ける。探索は片付けの hook の失敗を選ばない（研究のモデルと同じ）
- 未実行: AC-6 の patch の run と AC-1・AC-2 の (3)・AC-7・AC-9 の判定（判定 C）。AC-8 の CI（この push で走る）。全回帰ゲート（判定 C の GO の後）
- implementation head commit: `ce7ac7f8`
- Phase B 担当・モデル・ベンダー: Claude Opus 5.5（Anthropic）
- 中核の無い状態の run（§4 の 2）の要約: API が事実を書かずに戻る中核で引数なしの run を流し、終了コード 1、`TOTAL pass=1 fail=48 incomplete=0`。17 シナリオ全部が `FAIL`（到達の目標 0 / 宣言の数）、契約の例 15 件全部が `FAIL`（2〜4 歩目で歩を出せない）、await の地図 15 件全部が `FAIL`（止まる物は「別の違反」、止まらない物は到達の目標に届かない）、`key:covers_all_fields` が `FAIL`（個体が作られないので `KernelInstance` の field を辿らない）。`PASS` は P0 の名指しに入らない `key:budget_distinguishes` の 1 件だけ
- owner 向けの結論:
  - 成り立った。§2.3 の規則の組を C# で書き、組み合わせごとの例外を足さずに、17 シナリオの全探索・契約の例 15 件・await の地図 15 件が全部期待どおりになった（B の session の run。判定の入力ではない）
  - 反例: 中核の規則の誤りは 0 件。出た違反は全部検査の側の誤り（port の記録の時点、C1 を比べてよい歩の範囲、鍵の取りこぼし）で、中核の規則を変えずに検査の側を直した。要った例外の数は 0（閉じる規則は 2 つのまま）
  - 探索の範囲: 状態の数の合計 6,206,756、遷移 23,812,659（研究のモデルの `root_last` の 2,065,351 状態の約 3 倍。段を 7 つに分け、Active を 2 歩にし、再入の探索を足したため）。最大は `incremental` の 2,163,601 状態
  - 所要: この PC（16 論理 core）の Release の引数なしの run で 133.5 秒（E2 の 900 秒以下）。CI（4 vCPU）の所要は AC-8 の run で見る
- 最初の判断点（§2.4）の記録: 名前の枠・scope・PreLoad の段を含む中核で、`explore:poison`・`explore:mixed_inc_req`・`explore:mixed_req_inc` と `case:quarantined_required_child` を通した所で止まって確かめた。(a) 閉じる規則は「遅らせた Remove が効く」「隔離された名前の、枠を取っていない個体が失敗する」の 2 つのまま（`SceneKernel.ApplyClosingRule`）、(b) 閉じる規則・進める規則・pump に子の種類か定義の順の分岐は無い（子の種類は `KernelDefinitions` の行 `IsOwnedByDefinition`・`FailureFailsUnreadyParent`・`RemoveWaitsForParentReady`・`StartsAtParentActive`・`OwnedChildren`・`RequiredChildren` としてだけ読む）、(c) 片付けを始めるのは `StepDown`（進める規則の下りの枝）だけ。停止条件のどれにも当たらないので続けた

### 動作確認

- 対象なし（§5 の検証経路に該当する条件が無い）

## 7. Phase C

### 発見 C（1 巡目。2026-12-21）

- 種別: 発見 C（構造・契約のレビュー）。最初のレビュー（巡の数に数えない）
- 使用した evidence bundle の取得案内・状態: 使わない（§0 のとおり commit で固定）。入力は implementation base `58012ddf` から implementation head `ebad6c554a7ab2e1e1d6e0d3dbbd905a31fb018c` までの差分。revision 5 の差（`ce7ac7f8` から）も別に読んだ。引き継いだ commit `71c86f58` は worktree の HEAD と一致し、`ebad6c55` との差は本書 1 file だけ（`git diff --stat`）。PR #316 の timeline は、`ebad6c55` への外部実装レビュー（2026-12-20T21:36Z、阻害の指摘なし）の後に新着が無い
- 構造適合:
  - AC-1 の (1)〜(7) と AC-2 の (2) に当たる検索: 違反なし。差分の file は許された 4 か所だけで、`offline-checks.yml` の差は matrix の 1 行と `timeout-minutes` 20 → 30 の 1 行。`Kernel/` の外の `SceneSystem.Kernel` は 0 件。`Kernel/` に Unity の自動実行の属性・派生、`[assembly:]`・`[module:]`・`ModuleInitializer`、static constructor、`readonly` でない static の field、`#if`・`#elif`・`#define`、`UnityEngine`・`UnityEditor`・`Cysharp`・`async`・`Task`・時刻・乱数・環境変数の参照は無い。名前空間の宣言は 9 file とも `OneStarMaker.Runtime.SceneSystem.Kernel`、型は全部 `internal`、`record` 無し、`.meta` は 9 file と folder の全部に在る。`Kernel/` と `tools/SceneKernelOfflineTests/` の `.cs` は全部 `#nullable enable` で始まる。csproj は `PackageReference`・`Reference` を持たず、link は `Kernel/*.cs` と既存の 2 file だけ
  - `pwsh tools/contract-audit.ps1`: errors 0・warnings 0
  - 責務マップ（§3）: file と責務は表のとおり。依存は `SceneState` だけで、`SceneLifecycleManager` は偽の port だけが使う。`SceneKernel.cs` は 980 行で 500 行を超えるが、§3 の条件どおり API の受理は `KernelRequests.Resolve` に在り、分けない理由は §6 に在る。受け入れる
  - 規則との照合（AC-7 の判定そのものは判定 C）: 閉じる規則は `SceneKernel.ClosingReason` の 2 つ、子の種類は `KernelDefinitions` の行（`FailureFailsUnreadyParent`・`RemoveWaitsForParentReady`・`StartsAtParentActive`・`IsOwnedByDefinition`・`OwnedChildren`・`RequiredChildren`）としてだけ読まれ、`SceneKernel.cs` に `KindOf`・`KernelChildKind` の参照は無い。片付けの開始（`Descending` を立てる所と出口の段を始める所）は `Step` の下りの枝と `StepDown` だけ。R6（`FlushEffects` が閉鎖の後に捨てる効果の種類）、R7 の (i)〜(v)（`CloseBatch`・`AddFailedParents`・`CloseDescendants`・`ReviewDemand`）、名前の枠の列の順（`KernelNameSlots.IsAhead`）、受理・拒否・合流（`KernelRequests.Resolve`）は §2.3 と合う。下の D1 だけが §2.3 の guard の表と食い違う
  - 偽 null: 対象なし（`UnityEngine.Object` を扱わない）
- 現在の問いを阻害する findings:
  - **D1（B 適応）: 根でない個体が実体の側へ下りる guard が、「同じ閉鎖の仲間」ではなく閉鎖の根の部分木の全部を待つ。** `KernelGuards.MayLeaveUpperStages`（`KernelGuards.cs:162-176`、呼び出しは `SceneKernel.cs:821`）は、根でない個体について `SubtreeQuiet(root)` を返す。根の子孫には、根が閉じる前に自分で閉じた枝（別の閉鎖の根とその仲間）が含まれる。§2.3 の出る時の guard の表は、実体の unload の条件を「同じ閉鎖の仲間（閉鎖の根を除く）が全部退場した」とし、「先に自分で閉じていた枝は、後から祖先が閉じても別の仲間のままである」と書く。同じ関数の doc comment も「同じ閉鎖の仲間（根を除く）」と書いており、code と食い違う
    - 破る条件: E1（「§2.3 の…guard の表…のとおりに」）と、guard の責務（§2.3 の概念の表・§3 の `KernelGuards.cs`: 自分・親・子・同じ閉鎖の仲間・枠だけを読む）
    - 起きる形（code から読んだ筋。`siblings` の定義で届く）: P が Ready、要求の子 X・Y が Ready → Remove(X)（X は自分が根。X の ViewOut が走る）→ Remove(P)（P が根、Y が仲間）→ Y の退場が済む。表のとおりなら Y の仲間（根を除く）は Y だけなので、Y は実体の unload を始めてよい。今の code では、Y は別の閉鎖の X の ViewOut の完了まで unload を始めない。S6・S16 は必要条件だけを見るので、どちらの形も `PASS` になる
    - 結果を支えているか（発見 C の限定の確認。判定の入力ではない）: scratch の複製で、この guard を「`ClosureRoot` が同じで根でない個体が全部 `IsQuiet`」に変えて引数なしの run を流し、終了コード 0、`TOTAL pass=96 fail=0 incomplete=0 seconds=292.3`。表のとおりの guard でも、全部の探索・契約の例・await の地図が通る。規則の組を変える必要は無く、B 適応で直せる（Phase A 再開の理由に当たらない）
    - 阻害の理由: このスライスの成果は「§2.3 の規則の組を C# で書いた中核」で、K1b はこれを今の `SceneDirector` と突き合わせる。表より強い待ちが入ったままでは、答えた問いの規則の組が凍結した物と違い、K1b が比べる順もずれる
    - 直し方の指定は無い（B が決める）。直した後に、関数の doc comment と code が同じ条件を書いている事、§6 に B 適応として記録する事
- 後続スライスへ移送する findings:
  - L1（K1b の入力）: 状態の検査（S6・S16）は撤去の順の必要条件だけを見て、guard が表より多く待つ事を区別しない（D1 が全部の検査を通った理由）。待ちの過不足は、K1b で今の `SceneDirector` と効果の順を突き合わせる時に差として現れる
  - 非阻害の記録の誤り（D1 の修正と一緒に直してよい）: §6 の「revision 5 の実装結果」の「変えた file」に `KernelInstance.cs` が無いが、`ebad6c55`（外部実装レビューの反映）で変わっている（`OnStabled` の印を終わった後も残す `Canonicalize`）。「外部実装レビュー（`34d7650a`）の反映」の節は変えた file を書いていない
- 誤った実装の patch の言明（§5 の P0〜P47）の読み: 言明ごとに、名指しの検査が `--only` で選べる事、誤りを入れる所への到達（シナリオの予算と世代の上限、契約の例の入力列）、観測する検査（S・L・C1・期待の文）を push した head の code で辿った。赤にならない理由を code で示せた言明は無い。全部を「確かめられない（判定 C の patch の run で確かめる）」とする。D1 の修正は P12・P13（`chain_fault`。L の unload・後始末が仲間 M の退場・解放の前に始まると S6・S16）の観測の口を変えない
- 実行したテストコマンドと `-Filter`、対象を選んだ理由:
  - `pwsh tools/contract-audit.ps1`（phase-c の機械検査）
  - D1 が結果を支えているかの確認だけに、scratch の複製（`Kernel/` と link の 2 file と `tools/SceneKernelOfflineTests/` を写し、`MayLeaveUpperStages` を表のとおりに変えた物）で `dotnet run -c Release --project tools/SceneKernelOfflineTests/SceneKernelOfflineTests.csproj`。repo は変えていない。Unity は使っていない
- テスト結果: contract-audit は `AUDIT_RESULT kind=contract files=1075 errors=0 warnings=0`。複製の run は上の D1 のとおり（この PC、単独）
- 判定必須のうち未実行: 全部（判定 C の前。program の引数なしの run、AC-6 の patch の run と P0、AC-1・AC-2 の (3)・AC-7・AC-9 の判定、AC-8 の CI、Unity の起点 filter の run）
- 検証の後に head が変わった場合の再利用: 該当なし（判定 C の前）
- 未確認事項: AC-8 の CI の結果は見ていない（判定 C）。P0〜P47 が実際に赤になるかは判定 C の patch の run で確かめる
- 担当・モデル: Claude Opus 5.5（Anthropic）。計画・実装の session とは別の session

### 発見 C（差し戻し 1 巡目の確認。2026-12-21）

- 種別: 発見 C。B と発見 C の差し戻しの 1 巡目（上限 4 巡）の、修正差分だけの確認
- 入力: `ebad6c55` から `3d5789ef1825647000777530b936892527b73420`（引き継いだ commit で、worktree の HEAD・implementation head と一致）までの差分。間の commit は発見 C の記録 `218416cf`（本書だけ）と B の修正 `3d5789ef`。code の差は `KernelGuards.cs`（`MayLeaveUpperStages`）と `SceneKernel.cs` の呼び出しの 1 行だけ。PR #316 の timeline は、1 巡目の発見 C の記録の後に新着が無い
- D1: **閉じた。** 根でない個体の guard は、生きている個体の列から `ClosureRoot` が同じで根でない個体を選び、その全部が `IsQuiet` かを見る（`KernelGuards.cs:163-190`）。§2.3 の出る時の guard の表（実体の unload: 同じ閉鎖の仲間（閉鎖の根を除く）が全部退場した）と合い、先に自分で閉じた枝を待たない。doc comment も同じ条件を書く。仲間の選び方は `MatesReleased` と同じで、終わった個体は `Canonicalize` で `ClosureRoot` が null になるので選ばれない。`MayLeaveUpperStages` の呼び出しは `SceneKernel.cs:821` の 1 つだけで、`SubtreeQuiet` は根でない個体の退場の guard（`CanRetire`。表の「子孫が全部静か」）にだけ残る。修正の論理は、1 巡目に scratch で流した変更（`TOTAL pass=96 fail=0 incomplete=0`）と同じ
- 修正差分の新しい阻害の指摘: なし。閉じる規則・進める規則・pump・片付けの開始の箇所・子の種類の参照は変わっていない（AC-7 の観点）。依存・公開面・`#nullable enable` も変わらない。P12・P13（`chain_fault`）の観測の口は変わらない
- 1 巡目の非阻害の記録の誤り（§6 の「変えた file」の `KernelInstance.cs`）: §6 で直った
- 実行した検査: `pwsh tools/contract-audit.ps1` は `AUDIT_RESULT kind=contract files=1075 errors=0 warnings=0`。program と Unity の run は流していない（判定 C が取る）
- 判定必須のうち未実行: 全部（判定 C）
- 未確認事項: なし（P0〜P47 が赤になるか、AC-8 の CI は判定 C）
- 担当・モデル: Claude Opus 5.5（Anthropic）。1 巡目の発見 C と同じ担当。B の session とは別の session

### 判定 C（2026-12-21）

- 判定: **GO**（AC-1〜AC-10 の全部を満たす。§2.4 の判定定義）
- 使用した evidence bundle の取得案内・状態: §0 の evidence bundle の欄の取得案内（git の管理外）。判断担当が `pwsh tools/artifacts.ps1 fetch`（sandbox の外の PowerShell）で取得した copy の生の出力だけを読み、元の置き場は読んでいない。1 回目の fetch はこの worktree に Artifacts の 3 project の Release build が無いため `unconfirmed` で止まり（`tools/Artifacts/README.md` の「理由を返さない失敗の原因」の 1 行目）、3 行の `dotnet build` の後の 2 回目が `passed`。1 回目の残り（transfers の operation）は消していない。bundle の中身: patch 49 本（P0〜P47 と参考の `P24-guard-only`）と runlist、生成 script・sha256 の表、一時の netstandard2.1 の csproj と build の出力、判断担当の前半のメモ、program の引数なしの run、patch の run（patch ごとの apply・出力・終了コード・patch の sha256）、Unity の起点 filter の run（`step.json`・XML・`unity.log`・見張りの summary）
- 入力の照合: 引き継いだ commit `82a682e9` は worktree の HEAD と一致し、implementation head は §0 の `3d5789ef`。全部の run は実行担当の checkout の `82a682e9` で取った（patch の run の記録の head、program の run の記録、Unity の run の checkout の reflog は 2026-12-21 07:26 JST から `82a682e9` のまま）。`git diff --name-only 3d5789ef 82a682e9 -- . ':!docs'` は空なので、implementation head の証拠として使う（flow.md の再利用の手順 1）。patch の run の記録の patch の sha256 は、bundle の patch と sha256 の表の 49 本と全部一致し、`git apply` は全部成功、patch ごとの前後で checkout は clean だった。PR #316 の timeline は、発見 C の記録の後に新着が無い
- 役割: 判断担当（patch・一時の csproj を書き、静的な検査・code の読み・照合・判定をした）と実行担当 2 つ（program と patch の run、Unity の run）は別の session。どれも発見 C・B と別の session
- AC ごとの結果:

| AC | 結果 | 根拠 |
|---|---|---|
| AC-1 | 満たす | (1) `58012ddf..3d5789ef` の差分は追加 29 file（`Kernel/` の 9 個の `.cs` と各 `.meta`、`SceneSystem/Kernel.meta`、`tools/SceneKernelOfflineTests/` の 9 file、本書）と、`offline-checks.yml` の `timeout-minutes` 20 → 30 と matrix の 1 行だけ。(2)(3)(6) の検索は 0 件。(4) static の field は `static readonly` と `const` だけで、static constructor は無い。(5) 名前空間は 9 file とも `OneStarMaker.Runtime.SceneSystem.Kernel` だけで `partial` は無い。(7) `.meta` は全部在る |
| AC-2 | 満たす | (1) csproj は `PackageReference`・`Reference`・`ProjectReference` を持たず、link は `Kernel/*.cs` と既存の 2 file だけ。Release の build は成功（program の run と patch なしの写しの build）。(2) `#if`・`#elif`・`#define` は 0 件。(3) 一時の csproj（`netstandard2.1`、`LangVersion` 9.0、Kernel の 9 file の数を build で確かめる）の build が警告 0・エラー 0 |
| AC-3 | 満たす | 引数なしの run は終了コード 0、`TOTAL pass=96 fail=0 incomplete=0 seconds=292.7`（900 秒以下）。シナリオ 57 件の全部の id に、状態・遷移・`c1=`・打ち切った枝・所要を持つ `PASS` の行が在り、`FAIL`・`INCOMPLETE` は無い |
| AC-4 | 満たす | 同じ run で契約の例 21 件の全部が `PASS`（`orders=2`、前から・後ろからの両方） |
| AC-5 | 満たす | 同じ run で await の地図 15 件の全部が `PASS`（期待と観測が一致。止まる 8 件・止まらない 7 件） |
| AC-6 | 満たす | patch の run で、P1〜P47 の名指しの検査の全部が `FAIL`、終了コードは全部 1。P0 の引数なしの run は終了コード 1、シナリオ 57・契約の例 21・await の地図 15 の 93 行が全部 `FAIL`（`TOTAL pass=1 fail=95`。`PASS` は名指しの外の `key:budget_distinguishes` だけ）。どの run も行が出て、process の異常終了は無い |
| AC-7 | 満たす | 閉じる規則は `SceneKernel.ClosingReason` の 2 つだけ。子の種類は `KernelDefinitions` の行の述語としてだけ読まれ、閉じる手順の中の参照は R7 の (ii) の伝播（`FailureFailsUnreadyParent`）だけ。`if (kind == ... && order == ...)` の形の分岐も、定義の順の分岐も無い。`Descending` を立てるのは `Step` の 1 箇所で、出口の段を始めるのは `StepDown` の中だけ |
| AC-8 | 満たす | `dotnet-offline-tests (SceneKernelOfflineTests)` は implementation head `3d5789ef` で success（16 分 31 秒。上限 30 分）。PR の head `82a682e9` でも success |
| AC-9 | 満たす | シナリオ（名前つき 21 件と grid 36 件）・契約の例 21 件・await の地図 15 件を §5 の表と 1 件ずつ照合した。定義・予算・世代の上限・到達の目標・入力列・期待の文の全部の項・await の相手と期待に食い違いは無い |
| AC-10 | 満たす | 同じ run の explore 57 件が全部 `goals=<n>/<n>`。再入を持たない 53 件は全部 `c1=` が `transitions=` と等しい（再入の 4 件は `single` 577、`ondemand_exit` 350、`required` 827、`chain` 554）。`key:covers_all_fields`・`key:budget_distinguishes` は `PASS`。E7 の違反は無い |

- Unity の起点 filter の run（I2 の Unity の上の compile）: `pwsh tools/run-tests.ps1 -Filter 'OneStarMaker.Tests.SceneSystem.SceneLifecycleManagerTests'` を `tools/Harness/watch-unity-run.ps1` 越しに起こした。今回の invocation の `step.json` は `status=passed`・`exitCode=0`・`failure` 空・compile error 0、XML は total 30・passed 30・failed 0・root `Passed`、Unity は自然終了（`Exiting with code 0`。見張りは `runner-exited`、強制停止なし）。§5 の合否を満たす
- patch の表（AC-6。全部 `82a682e9` で取った新規の run。言明は §5 のまま。中身と赤の経路の読みは bundle の判断担当のメモ）:

| patch | 名指しの検査 | 結果 |
|---|---|---|
| P0 | 全部のシナリオ・契約の例・await の地図（93 件） | 93 件全部 `FAIL` |
| P1 | `explore:poison`、`explore:mixed_inc_req` | 両方 `FAIL` |
| P2 | `case:child_end_restarts_parent` | `FAIL`（2 歩目で歩を出せない。誤りそのものが pump を止める） |
| P3 | `case:preload_cancel_runs_cleanup` | `FAIL` |
| P4・P10・P11・P18・P20・P22・P23・P24・P26・P27・P28・P30・P33・P35・P36・P42 | `explore:single` | 全部 `FAIL` |
| P5 | `case:load_failure_then_release_failure` | `FAIL` |
| P6 | `case:required_child_failure_fails_parent` | `FAIL` |
| P7 | `case:rejoin_binds_under_new_parent` | `FAIL` |
| P8 | `case:tree_preload_before_physical_load` | `FAIL` |
| P9 | `case:third_request_keeps_demand` | `FAIL` |
| P12・P13・P31 | `explore:chain_fault` | 全部 `FAIL` |
| P14 | `case:release_failed_waits_children` | `FAIL` |
| P15・P16・P29 | `explore:required_exit` | 全部 `FAIL` |
| P17 | `case:deferred_removes_close_from_top` | `FAIL` |
| P19・P25 | `explore:ondemand_exit` | 全部 `FAIL` |
| P21 | `case:initialize_self_remove_skips_loaded` | `FAIL` |
| P32 | `hazard:stabled_awaits_parent_removal` | `FAIL` |
| P34 | `case:addchild_starts_at_parent_active` | `FAIL` |
| P37 | `key:covers_all_fields` | `FAIL` |
| P38 | `case:quarantined_required_child` | `FAIL` |
| P39 | `explore:grid_fan_req_inc_r2` | `FAIL` |
| P40 | `explore:grid_fan_req_req_r2` | `FAIL` |
| P41 | `case:dispose_in_state_notice_starts_nothing` | `FAIL` |
| P43 | `explore:grid_line_req_req_a3` | `FAIL` |
| P44 | `explore:required_plain` | `FAIL` |
| P45 | `case:demand_lost_in_two_branches` | `FAIL` |
| P46 | `case:remove_in_ready_notice_waits_for_ancestor` | `FAIL` |
| P47 | `case:reentry_follows_creation_order` | `FAIL` |
| （参考）P24-guard-only | `explore:single` | `PASS`（判定の入力にしない。下の P24 の判断） |

- **P24 の書き方の判断: §5 の言明を変えない書き直しに当たる。** 言明は「隔離した枠を取ってよい」。この中核で、隔離された名前を待つ個体が枠を取るのを止めているのは、枠の guard の「枠が空いている」と、閉じる規則の隔離の項（§2.3 の名前の枠の「まだ枠を取っていない個体は、枠を待たずに失敗する」）の 2 つで、pump は閉じる規則を進める規則より必ず先に当てる。guard だけを変えると、待つ個体は guard に届く前に失敗で閉じるので、振る舞いは変わらない。参考の run はこれを示した: `P24-guard-only` の `explore:single` は、patch なしの run と同じ状態の数 514,287・遷移の数 2,351,176 で `PASS` だった（探索した状態の空間が同じ。等価な変異）。そこで P24 は「隔離された名前を待つ個体が、失敗する代わりに枠を取る」として 2 箇所を変えた。これは 1 つの誤り（取ってよい）を、この中核の中で取る事を止めている所の全部に入れた物で、2 つ目の独立した誤りは足していない。隔離の項だけを外しても、待つ個体は隔離のまま空かない枠を待つだけで、取らない。隔離の後の `Add` の拒否は変えていない。run は S9「隔離した名前の枠を取った」で `FAIL` になった（A の 1 世代目の解放の失敗の歩で、待っていた 2 世代目が枠を取る）。等価な変異は、どの検査でも赤にできないので検査の穴ではなく、§5 の「赤にならない patch は検査の穴として B へ戻す」には当たらない
- P2 の読み: 名指しの行は `FAIL` で、AC-6 の合否（名指しの行が `FAIL`、終了コード 0 でない、行が出る）を満たす。期待の文の前の歩で止まるのは、言明の誤り（pump が 1 巡で打ち切る）が段を始めないためで、別の理由の赤ではない
- 判定必須のうち未実行: なし（program の run、patch の run と P0、静的な検査、AC-8 の CI、Unity の起点 filter の run を全部取った）
- 検証の後に head が変わった場合の再利用: 該当なし（判定の後に code は変わっていない。この記録 commit は本書だけ）
- 未確認事項: なし。限界: 言えるのは §5 の予算と 3 個までの名前の形の中だけ（I3）。Unity の起点 filter の run は `-nographics` で、全回帰ゲートの条件（`-WithGraphics`）とは別
- 担当・モデル: Claude Opus 5.5（Anthropic）。判断担当の 1 つの session が前半（patch・csproj・静的な検査）と後半（照合と判定）を持った。実行担当は別の session。発見 C と B の session とは別。同じモデルの系列なので、共通の盲点がありうる

### 全回帰ゲート

- 状態: **通過（`4cb4355a2a4349f145c08d25f05e298d98d9b233`）**。全件の run の 1 件の failed を、flow.md の既知の失敗の受容（条件 1〜4）で受容した。前の判断（`e66e8076` の記録）は、条件 2〜4 の材料が無いので不成立とした。その後の切り分けの run で材料が揃ったので、判断し直した
- 流した head: `4cb4355a`（実行担当の checkout `osm-k1a-jx`。reflog で 2026-12-21 08:32 JST から run の終わりまで HEAD は `4cb4355a`）。implementation head `3d5789ef` からの差は本書だけ（`git diff --name-only 3d5789ef 4cb4355a -- . ':!docs'` は空）
- コマンド: 空 filter の `pwsh tools/run-tests.ps1 -WithGraphics` を `tools/Harness/watch-unity-run.ps1 -WithGraphics` 越しに 1 回（§5 の実行条件。argv に `-nographics` も `-testFilter` も無い）
- step（今回の invocation `e5cc0ba2-7b57-40f7-a1af-0d212eaceb78`）: `status=failed`・`exitCode=1`。`failure` は「失敗したテストがあります」「XML root result が Passed ではありません」「Unity process が正常終了しませんでした: 2」の 3 行。compile error 0
- 終わり方: Unity は自然終了。終了コードは 2 で、`unity.log` の最後に `Test run completed. Exiting with code 2 (Failed). One or more tests failed.` が在り、Unity の crash の記録は無い（test の失敗による通常の終了。flow.md の「落ちた時」の目印と同じ）。見張りは `watchExit=0`・`runner-exited`、強制停止なし、`stepPresent` 真。run の枠（`run-slot.json`）は待ち 0.4 秒で取り、同じ時間に他の Unity は居ない
- XML: total 4571・passed 4513・failed 1・skipped 57・inconclusive 0、root `Failed(Child)`。skipped 57 件は Streaming の Benchmark、ContentUnits の Cases、Player の end-to-end の系で、大半は `runstate="Explicit"`（flow.md のとおり `Passed` を求めない）
- 所要: 約 49 分（Unity の process 2026-12-20T23:33:06Z〜2026-12-21T00:22:14Z。step の `durationMs` 2,950,037）
- 受容した失敗: `OneStarMaker.Tests.Editor.Build.BuildContentDirectoryIntegrationTests.ScenePrefabTextureAndTwoRepresentationsBuildAndMoveAsOneDirectory`（00:10:17Z〜00:11:10Z、53 秒）
  - signature: message `Unhandled log message: '[Error] Internal build system error. Read the full binlog without getting a BuildFinishedMessage. The backend process appears to still be running.'`。`unity.log` では、test の `BuildContentCoordinator.Build` → `UnityContentDirectoryAdapter.BuildWithUnity` → `BuildPipeline.BuildContentDirectory` の中の、player の script の compile の前の「Recompiling all scripts before compiling player scripts」の `bee_backend.exe`（`ScriptAssemblies` の DAG）が `ExitCode: -1073741819`（0xC0000005、access violation）、13 秒で落ち、続いて上の message と「Error building Player because scripts have compile errors in the editor」が出た。`error CS` の行は 0 件。同じ run の `bee_backend` の他の 51 回は、終了コード 0 が 50 回と 4 が 1 回（dag の読み直しを求める通常の戻り）
  - crash dump: 同じ時刻に `bee_backend.exe.25936.dmp`（2026-12-21 09:11:03 JST、626,865 bytes）ができた。`osm-k1a-ev/runs/gate-crashdump/` へ写した（SHA-256 `89859A93…C3A08A`）。この PC に debugger が無く、中身は読めていない
- 切り分けの run（進行役が流した。どちらも `watch-unity-run.ps1 -WithGraphics -Filter 'OneStarMaker.Tests.Editor.Build.BuildContentDirectoryIntegrationTests'`、他の Unity なし、同じ checkout `osm-k1a-jx`、Unity 6000.6.9f1。原本は `osm-k1a-ev/runs/triage-head/`・`triage-base/`）:
  - head 側（reflog で `4cb4355a`。2026-12-21T00:39:19Z〜00:42:02Z）: step `passed`・`exitCode=0`・`failure` 空、2/2 `Passed`（落ちた test を含む）、`Exiting with code 0`、`bee_backend` の負の終了コードと `Internal build system error` は 0 件
  - base 側（reflog で 09:42:40 JST に `58012ddf` へ切り替えた後。00:42:46Z〜00:45:39Z）: 同じく step `passed`・`exitCode=0`、2/2 `Passed`、`bee_backend` の負の終了コードは 0 件
- 既知の失敗の受容（flow.md）の条件ごとの判断:
  1. **満たす。** 落ちた test は Editor の Content Directory の build の統合 test で、§2.2 の AC と常時契約のどれにも当たらない
  2. **満たす。** signature（`bee_backend` の native の access violation と、それに続く `Internal build system error`）を、base と head で、同じ条件（`-WithGraphics`、他の Unity なし、同じ checkout と Unity の版）の同じ class の run で照合した。どちらにも出ず、どちらも通った。このスライスが crash の段に届く経路は、player の script の compile の入力（Runtime の assembly）に `Kernel/` の 9 file を足した事だけである。同じ入力は、ゲートの run の中の他の 50 回の compile と、head 側の切り分けの run で正常に compile できた。compile の誤り（`error CS`）は 0 件で、落ちたのは compile する側の native の process である。入力に依る失敗なら同じ入力で再び出るはずだが、出ていない。したがって、この変更が原因になった、または悪化させたとは言えない。限界: 1 回の全件の run の中の 1 回（52 回の `bee_backend` の起動の 1 回）の事象で、頻度は測っていない。dump の中身も読めていない
  3. **満たす。** 単独の class の run で通る。順序・共有状態・並行処理への影響を疑ったが、このスライスの変更は、Unity の上で実行される経路を持たない（AC-1: 製品からの参照 0、自動実行の属性・派生・static constructor・module の初期化子 0、asmdef・asset・Editor の code・Unity の test を足していない）。他の test の実行順・Editor の状態・共有の cache・asset に触れる経路が無く、ゲートの run には並行の Unity も居ない。疑いは残らないので、流し直す範囲は無い
  4. **満たす（Phase D の harvest で結ぶ）。** 結ぶ先は develop の `docs/handoff/PLAY_CONTENT_RESOLUTION_PROGRAM.md` の「BuildSystem 側の入力」の行（type `program` の生きている文書で、この test の不安定さを「Build の test の安定性の調査（BuildSystem 側）の入力」として持つ既存の置き場）。同じ test の不安定さを集める所なので、結ぶ先として足りる。ただし既存の行は「他の Unity が同時に動く条件」と `Directory.Move` の記録なので、今回の signature は、既存の文の原因の書きぶりを広げずに、別の観測として足す（下の文）。Issue は作らない（既存の置き場で調査の入力に足りる）。この追記はマージの前に済ませる（§0 の引継ぎ票）
- harvest で足す文（「BuildSystem 側の入力」の行の末尾へ）: 「K1a（PR #316）の全回帰ゲート（2026-12-21、head `4cb4355a`、`-WithGraphics`、他の Unity なし）では、この test が別の signature で 1 回落ちた: Content Directory の build の中の「Recompiling all scripts before compiling player scripts」の `bee_backend.exe` が 0xC0000005（access violation）で落ち、`Internal build system error. Read the full binlog without getting a BuildFinishedMessage. The backend process appears to still be running.` の Error のログで失敗した（`error CS` は 0 件、同じ run の他の `bee_backend` の 51 回は正常）。同じ条件の同じ class の run は、base `58012ddf` と head の両方で通った。crash dump は在るが、読めていない（debugger が無い）。原因は未確定。」
- 通過の後に head が変わった時: `4cb4355a` の後の commit（`e66e8076` とこの記録）は本書だけで、全 EditMode の実行の入力に届かないので流し直さない（flow.md の「通過の後に head が変わった時」）
- 判断担当: Claude Opus 5.5（Anthropic）。判定 C の判断担当と同じ session。実行担当と進行役は別の session。原本（`osm-k1a-ev/runs/gate/`・`triage-head/`・`triage-base/`・`gate-crashdump/`。判定 C の bundle には入れていない）を読んだ

## 8. Phase C'

- 状態（工程ごと）: 独立レビュー 省略（risk: normal）、証拠の監査 省略（risk: normal）

## 9. Phase D

- C / C' の突合:
- マージ判断:
- 必要な Evidence の保存・取得・必須内容の閲覧確認:
- 取得案内の引渡し確認:
- harvest:
- 削除確認:
- 通常の task 終了・後始末の状態と未完了事項:
