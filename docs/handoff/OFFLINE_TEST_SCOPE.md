# 中核の検査（SceneKernelOfflineTests）を、入力が変わった時だけ CI で流す

## 0. メタデータ

- type: `slice`
- status: `A`（revision 3、未凍結。実装を同じ PR に置いてある。理由は §4）
- branch: `claude/offline-test-scope`（PR の base は `develop`）
- implementation base commit: `3e4334aa57af809cb94cedfc8d94297ba461b911`
- implementation head commit: この票を含む commit
- A3 凍結記録: 未凍結。owner は 2026-12-26 に向きを指示した:「全部のprで流れて迷惑」「developへのマージでもいらんやろ 文章だけとか、vfxsystemの変更でも流す意味あるん？」。これは目的と向きの指示で、この文書の凍結ではない
- risk: `normal`（CI が流す検査の範囲を狭める。製品の code には触れない）
- owner: root
- created: 2026-12-26
- expires: 2027-01-31
- harvest to: [tools/SceneKernelOfflineTests/README.md](../../tools/SceneKernelOfflineTests/README.md) の CI の段落、workflow の注釈、`flow.md` の T0 の行（どれもこの PR で反映済み）
- Phase A snapshot・Phase B result・evidence bundle・C' blind bundle: 未生成（検証は script の検査と CI の run で閉じ、Git の外の証拠を持たない）
- 引継ぎ票:
  - 次の Phase・役割: owner の凍結とマージの判断。
  - 次の作業: §2 の「諦める事」を読み、受け入れるかを決める。レビューを足すかも owner が決める（§5）。
  - 引き渡さないもの: なし。

## 1. 目的と対象外

- 目的: 中核の検査（`SceneKernelOfflineTests`）の 11 job を、その入力が変わった PR と push でだけ流す。文書だけの変更や、関係の無い system だけの変更で、この 11 job を待たない。ほかの 5 project の検査（1 つ 30〜45 秒）は、今までどおり常に流す。
- 利用者: PR を出す担当と、CI の結果を待つ owner。
- 対象外:
  - `harness-tests`（約 10 分。全部の PR で流れる）、`audit`、`unity-null-analyzer`。入力の導き方が別なので、ここでは触らない。
  - `debugstudio.yml`（既に workflow の `paths` で絞ってある）。
  - 検査の中身、群の分け方、`k2a-wide` の扱い。
- 現況（2026-12-26、`develop` の `3e4334aa` の run で確かめた）:
  - `dotnet-offline-tests` は 16 job で、全部の PR と、`develop`・`main` への全部の push で流れる。
  - 中核の検査（`SceneKernelOfflineTests`）の 11 job は、1 つ 456〜1,436 秒、合計で約 161 分の runner の時間を使う。一番長い job が約 24 分で、CI 全体の待ちを決めている。
  - ほかの 5 project は 1 つ 30〜45 秒。`harness-tests` は 627 秒。
  - 必須の status check は無い（ruleset `OSMFrameworkBranchRules` の規則は削除の禁止・force push の禁止・PR の必須の 3 つ。branch の保護は無い。API で確かめた）。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 重い検査だけを、流し漏れなしに、手で書いた path の一覧に頼らずに絞れるか。
- 決めた事:
  - **D1. 入力で絞るのは `SceneKernelOfflineTests` だけにする。ほかの 5 project は常に流す。** 絞る project は `tools/offline-test-matrix.json` の `scopeByInputs` に名指しする。名指しの無い project（後で足した project を含む）は絞られない。
    - **revision 2 までは 6 project の全部を絞っていた。それは誤りだった。** Sound・Input・DebugCommand・ContentResolution の検査は、実行時に repo の source を読んで中身を判定している（`Runtime/SoundSystem/*.cs`、`Runtime/InputSystem/*.cs` と `InputSystem_Actions.inputactions`、`Runtime/DebugCommands/*.cs`、`Runtime/ContentResolution/Core/` の下の全部）。その file は csproj に現れないので、csproj から導いた入力では流し漏れる（例: `UnitySoundBackend.cs` だけの変更で Sound の検査が流れない）。
    - 追加の入力を一覧に手で書く案は採らない。検査が読む file を足すたびに直す一覧になり、直し忘れが流し漏れになる。この 5 project は合計で約 3 分の runner の時間で、並列なので待ちも増えない。絞っても得る物が無い。
    - 中核の検査が実行時に読む file は `KernelComparison/Core/GeneratedCases.cs` で、csproj の wildcard の入力に入っている。repo の根は検査自身の csproj を目印に探す。生成台本がまだ無い時も同じ根を使える。読む箇所が変わったら落ちる見張りを、script の検査に置いた。
    - 絞る project の入力は csproj から導く。`tools/<project>/` の下（csproj が指定していない Markdown は除く）と、csproj の file の項目の `Include`・`Update`。`*` は directory をまたがず、`**/` は下位 directory が 0 個の場合も含む。新規・削除の file は名前が pattern に合えば拾う。扱えない wildcard や escape がある場合は、その project を流す。
  - **D2. PR でも、統合先への push でも、同じ条件で決める**（owner の指示）。
  - **D3. workflow の `paths` では絞らず、job を条件で skip する。** GitHub の文書では、workflow が path の絞りで起動しないと、その check は Pending のまま残る。job が条件で skip された時は Success として報告される。今は必須の check が無いのでどちらでも止まらないが、後で必須にしても困らない側を採る。軽い 5 project を常に流すので、今の一覧では `dotnet-offline-tests` の全体が skip される事は無く、流れない中核の群の check が出ないだけである。展開後の名前（`dotnet-offline-tests (SceneKernelOfflineTests, k1a)` など）の check は出ない。**展開後の名前を必須の check にしてはいけない。** `offline-test-scope` を必須にしても足りない。この job の成功が保証するのは、流す job を選び終えた事までで、選ばれた検査が落ちても成功のままである。**検査の結果をマージの条件にする時は、固定の名前の集約 job を足して、それを必須にする。** その job は、1 つも選ばれなかった時は成功にし、選ばれた時は `dotnet-offline-tests` の結果（失敗と取消を含む）をそのまま返す。今は必須の check が無いので、この PR では足していない。
  - **D4. 絞る project で判断できない時は、流す。** 差分の基点が無い（新しい branch）、基点を取れない（force push）、差分を取れない、csproj に読めない項目が在る（`Import`、property の参照、知らない項目、repo の外の path）。
  - **D5. 全部を流す変更。** workflow 自身、選ぶ script、job の一覧、repo の直下と `tools/` の直下の build に共通の file（`Directory.Build.props`・`Directory.Build.targets`・`Directory.Packages.props`・`global.json`・`nuget.config`・`.editorconfig`・`.globalconfig`）。checkout 後の入力内容に影響する `.gitattributes` も含む。
  - **D6. PR の差分は、PR の全体で見る**（merge commit と、その第 1 親 = base の差分）。push ごとの差分で見ると、中核を変えた commit の後に文書だけの commit を足した時、最後の head で検査が skip され、前の失敗が隠れる。
  - **D7. job の一覧は `tools/offline-test-matrix.json` に置く。** script と検査が同じ一覧を読む。一覧の誤り（csproj の無い project、空の一覧、読めない名前）は、選ぶ job を失敗にする。
  - **D8. 改名は、元の path と先の path の両方を見る**（`git diff --no-renames`）。入力の directory から外へ動かした file を見落とさない。
- 諦める事（凍結で承認する事）:
  - **入力に触れない変更では、中核の検査は流れない。** `develop` の head の CI が緑でも、中核の検査がその commit で流れたとは限らない。流れた最後の commit は、入力に触れた最後の push である。
  - **repo の外の入力の変化では、中核の検査は流れない。** .NET SDK の更新（`setup-dotnet` の `8.0.x`）や runner の image の更新で検査が落ちるようになっても、次に入力へ触れるまで分からない。定期の run は足していない。要ると決まれば、`schedule` で全部を流す job を別のスライスで足す。
  - 判定 C などで「中核の検査が緑」を証拠に使う時は、その head の run で job が skipped でなく実際に流れた事を確かめる必要が在る。
- 受け入れ条件:
  - AC1: 文書（検査の project の下の README を含む）、`VfxSystem`・`SceneDirector`・Update・Camera・UI・AssetManagement・Sound・Input・DebugCommands・ContentResolution・Editor の `Build` だけの変更、中核の directory の `.meta` だけの変更では、中核の検査の 11 job は選ばれず、ほかの 5 job は選ばれる。
  - AC2: 中核（`Kernel/` の既存の file と新しい file）、`KernelComparison/Core/`、`SceneState.cs`、`SceneLifecycleManager.cs`、`tools/SceneKernelOfflineTests/` の検査の code の変更では、16 job が全部選ばれる。
  - AC3: `scopeByInputs` に無い project は、変更に依らず選ばれる。`scopeByInputs` が無い一覧では全部が選ばれる。一覧に無い project を名指しすると失敗する。csproj が指定した Markdown は、絞る project の入力になる。
  - AC4: D5 の file の変更と、D4 の差分を取れない場合では、16 job が全部選ばれる。
  - AC5: 入力の directory から外への改名で、その project の job が選ばれる。
  - AC6: csproj を読み切れない project は、変更に依らず選ばれる。一覧の誤りは失敗になる。`Kernel/*.cs` は下位 directory と `.cs.meta` に合わない。`**/` を使う pattern は下位 directory にも合う。
  - AC7: 一覧の project と `tools/*OfflineTests` の directory が食い違えば、検査が落ちる。絞る project の検査が実行時に file を読む箇所が変われば、検査が落ちる。
  - AC8: 実際の CI で、選ばれた job が今までと同じ名前で流れて通る。
- 未決事項: なし（諦める事は上に書いた。凍結で承認する）。

## 3. 責務マップ

| file | 責務 |
|---|---|
| [.github/workflows/offline-checks.yml](../../.github/workflows/offline-checks.yml) | job `offline-test-scope` が差分の基点を渡して script を呼ぶ。`dotnet-offline-tests` は、返った matrix だけを流す |
| [tools/offline-test-scope.ps1](../../tools/offline-test-scope.ps1) | 変わった file を取り、csproj から入力を導き、流す job の matrix を返す。GitHub の event は知らない（基点の commit だけを受ける） |
| [tools/offline-test-matrix.json](../../tools/offline-test-matrix.json) | 全部の job の一覧（project と、中核の検査の群）と、入力で絞る project の名指し（`scopeByInputs`） |
| [tools/offline-test-scope.tests.ps1](../../tools/offline-test-scope.tests.ps1) | script の検査。一時 fixture と、この repo の本物の csproj・一覧で流す。`harness-tests` の job が呼ぶ |

## 4. 実装計画

実装は 4 file と、README の 1 段落、`flow.md` の T0 の 1 文である（§3）。

**凍結の前に実装を同じ PR に置いた理由。** この変更は CI の workflow そのもので、AC8 は GitHub の上で流さないと確かめられない。計画だけを先に出しても、検証経路（matrix を動的に作った時の check の名前、skip の出方）が成り立つかを凍結の前に示せない。workflow の手順（凍結の後に実装）からの外れであり、担当の判断で行った。owner が計画を変えると決めれば、実装は捨てて書き直す。

## 5. テストとレビュー計画

- T0: `pwsh -NoProfile -File tools/offline-test-scope.tests.ps1`（AC1〜AC7）、`contract-audit`、`docs-audit`。CI では `harness-tests` と `audit` が流す。
- AC8: この PR の CI の run。この PR は workflow 自身を変えるので、16 job が全部選ばれる。
- **この PR の run では出せない物:** 中核の 11 job だけが選ばれない run（PR の差分が必ず workflow を含む）。マージの後、入力に触れない最初の PR の run で確かめる。revision 2 までと違い、`dotnet-offline-tests` の全体が skip される run は起きないので、「job が全部 skip された時に run が成功で終わるか」は、もう前提にしていない。
- Unity の test と全回帰ゲート: 適用除外。Unity の code・asset・test に触れない。
- レビュー: `risk: normal` なので、独立レビューと証拠の監査は省ける。構造・契約のレビューを足すかは owner が決める。

## 6. Phase B 実装結果

- 手元（Linux、pwsh 7.4.6）: `offline-test-scope.tests.ps1` は 45 件が全部通った。`--no-renames` を外すと「入力の directory からの改名」の検査が落ちる事を確かめた。
- `develop` の直近の 3 commit（31 file。文書と UI の直し）を基点にして script を流すと、16 job のどれも選ばれなかった（revision 1 の時の結果。revision 3 では、同じ入力で軽い 5 job だけが選ばれる）。
- レビューの指摘 2 件を入れた（2026-12-27）。検査の project の下の Markdown を入力から外し、検査を 5 件足した（Markdown を外す条件を消すと、足した検査が落ちる事を確かめた）。必須の check の説明を D3 で直した。
- revision 2 では、各 project の csproj と SceneKernel のファイル参照を確認した。生成済みの台本は `KernelComparison/Core/` にある。Update、カメラ、UI、アセット管理、Editor のビルド、Sound、Input の変更を、実際に参照するオフライン検査だけで拾うことをテストに追加した。
- revision 2 の手元確認（Linux、pwsh 7.4.6）は選別の検査59件が通過し、`contract-audit` と `docs-audit` はエラー0件だった。
- **revision 3（2026-12-27）: 2 巡目のレビューの P1（流し漏れ）を受けて、絞る対象を中核の検査だけに狭めた。** 指摘の 4 project が実行時に source を読む事を、検査の code で確かめた（`SoundSystemOfflineTests/Program.cs` の 289〜305 行、`InputSystemOfflineTests/Program.cs` の 259・305 行、`DebugCommandOfflineTests/Program.cs` の 140 行、`ContentResolutionOfflineTests` の `Program.cs` 274 行と `CompatibilityTests.cs` 611 行）。指摘の「追加の入力を一覧に書く」は採らず、絞らない形にした（理由は D1）。
- 同じ revision で、P3 の wildcard を MSBuild と同じ照合に直し（`Kernel/SceneKernel.cs.meta` だけの変更で中核の 11 job が流れない）、P2 の 1 文を [flow.md](../../.agents/skills/osm-workflow/references/flow.md) の T0 の行に足した。workflow を別の file に分ける案（P3）は入れていない。
- revision 3 の手元の確認（Linux、pwsh 7.4.6）: 選別の検査は 69 件が通過。`contract-audit` と `docs-audit` は errors 0。
- revision 3 の追加確認では、5 project の常時実行を維持した。Sound は `Runtime/SoundSystem/*.cs`、Input は `Runtime/InputSystem/*.cs` と action asset、DebugCommand は `Runtime/DebugCommands/*.cs`、ContentResolution は `Core` 以下の C# を実行時に読む。ScriptCommand から実行時のファイル読み込みは見つからず、ビルド時に ScriptSystem、Update の契約、SampleGame の HP ゲージの台本を参照する。SceneKernel は root 探索の目印を csproj に変更し、`.gitattributes` の変更と解釈できない glob を流す側へ倒した。
- 追加確認の結果は、選別75件、常時実行する5 project の実テスト計118件、中核の `key:covers_all_fields` が通過。生成台本の実パスも確認した。手元の `gen-sync` 全体は計算を150秒で区切ったため未確認。両 audit はエラー0件。
- CI の run の結果は、PR の本文に書く。
