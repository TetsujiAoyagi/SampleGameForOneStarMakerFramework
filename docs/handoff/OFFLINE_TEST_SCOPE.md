# offline の .NET テストを、入力が変わった時だけ CI で流す

## 0. メタデータ

- type: `slice`
- status: `A`（revision 2、未凍結。実装を同じ PR に置いてある。理由は §4）
- branch: `claude/offline-test-scope`（PR の base は `develop`）
- implementation base commit: `3e4334aa57af809cb94cedfc8d94297ba461b911`
- implementation head commit: この票を含む commit
- A3 凍結記録: 未凍結。owner は 2026-12-26 に向きを指示した:「全部のprで流れて迷惑」「developへのマージでもいらんやろ 文章だけとか、vfxsystemの変更でも流す意味あるん？」。これは目的と向きの指示で、この文書の凍結ではない
- risk: `normal`（CI が流す検査の範囲を狭める。製品の code には触れない）
- owner: root
- created: 2026-12-26
- expires: 2027-01-31
- harvest to: [tools/SceneKernelOfflineTests/README.md](../../tools/SceneKernelOfflineTests/README.md) の CI の段落（この PR で反映済み）と、workflow の注釈
- Phase A snapshot・Phase B result・evidence bundle・C' blind bundle: 未生成（検証は script の検査と CI の run で閉じ、Git の外の証拠を持たない）
- 引継ぎ票:
  - 次の Phase・役割: owner の凍結とマージの判断。
  - 次の作業: §2 の「諦める事」を読み、受け入れるかを決める。レビューを足すかも owner が決める（§5）。
  - 引き渡さないもの: なし。

## 1. 目的と対象外

- 目的: offline の .NET テスト（`tools/*OfflineTests`）を、その検査の入力が変わった PR と push でだけ流す。文書だけの変更や、関係の無い system だけの変更で、中核の検査の 11 job を待たない。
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

- このスライスが答える問い: 流す・流さないを、手で書いた path の一覧に頼らずに決められるか。
- 決めた事:
  - **D1. 6 project の入力は csproj から導く。** `tools/<project>/` 配下と、csproj の file 項目の `Include`・`Update` を見る。project 配下の Markdown は、明示的な項目に該当する時だけ流す。例えば `None Update` で出力にコピーするテストデータは入力となる。wildcard は、その手前の directory の下を入力とする。新規・削除された入力や、後で追加した link も拾う。
  - **D2. PR でも、統合先への push でも、同じ条件で決める**（owner の指示）。
  - **D3. workflow の `paths` では絞らず、job を条件で skip する。** GitHub の文書では、workflow が path の絞りで起動しないと、その check は Pending のまま残る。job が条件で skip された時は Success として報告される。今は必須の check が無いのでどちらでも止まらないが、後で必須にしても困らない側を採る。ただし matrix の job を job ごと skip すると、展開後の名前（`dotnet-offline-tests (SceneKernelOfflineTests, k1a)` など）の check は出ない。**展開後の名前を必須の check にしてはいけない。** `offline-test-scope` を必須にしても足りない。この job の成功が保証するのは、流す job を選び終えた事までで、選ばれた検査が落ちても成功のままである。**検査の結果をマージの条件にする時は、固定の名前の集約 job を足して、それを必須にする。** その job は、1 つも選ばれなかった時は成功にし、選ばれた時は `dotnet-offline-tests` の結果（失敗と取消を含む）をそのまま返す。今は必須の check が無いので、この PR では足していない。
  - **D4. 判断できない時は、流す。** 差分の基点が無い（新しい branch）、基点を取れない（force push）、差分を取れない、csproj に読めない項目が在る（`Import`、property の参照、知らない項目、repo の外の path）。
  - **D5. 全部を流す変更。** workflow 自身、選ぶ script、job の一覧、repo の直下と `tools/` の直下の build に共通の file（`Directory.Build.props`・`Directory.Build.targets`・`Directory.Packages.props`・`global.json`・`nuget.config`・`.editorconfig`・`.globalconfig`）。
  - **D6. PR の差分は、PR の全体で見る**（merge commit と、その第 1 親 = base の差分）。push ごとの差分で見ると、中核を変えた commit の後に文書だけの commit を足した時、最後の head で検査が skip され、前の失敗が隠れる。
  - **D7. job の一覧は `tools/offline-test-matrix.json` に置く。** script と検査が同じ一覧を読む。一覧の誤り（csproj の無い project、空の一覧、読めない名前）は、選ぶ job を失敗にする。
  - **D8. 改名は、元の path と先の path の両方を見る**（`git diff --no-renames`）。入力の directory から外へ動かした file を見落とさない。
- 諦める事（凍結で承認する事）:
  - **入力に触れない変更では、検査は流れない。** `develop` の head の CI が緑でも、中核の検査がその commit で流れたとは限らない。流れた最後の commit は、入力に触れた最後の push である。
  - **csproj に現れない入力の変化では流れない。** .NET SDK の更新（`setup-dotnet` の `8.0.x`）や runner の image の更新で検査が落ちるようになっても、次に入力へ触れるまで分からない。定期の run は足していない。要ると決まれば、`schedule` で全部を流す job を別のスライスで足す。
  - 判定 C などで「中核の検査が緑」を証拠に使う時は、その head の run で job が skipped でなく実際に流れた事を確かめる必要が在る。
- 受け入れ条件:
  - AC1: 入力に指定されていない文書、または `VfxSystem`・`SceneDirector`・`UpdateSystemHost`・`CameraSystem`・`UISystem`・`AssetManagement`・Editor の `Build` の実装だけの変更では、16 job のどれも選ばれない。Sound と Input も、`UnitySoundBackend.cs` や `InputManager.cs` のように csproj から link されていない file だけの変更は同じ。
  - AC2: 中核（`Kernel/` の既存の file と新しい file）、`KernelComparison/Core/`、`SceneState.cs`、`SceneLifecycleManager.cs`、`tools/SceneKernelOfflineTests/` の検査コードの変更では、中核の検査の 11 job が全部選ばれる。
  - AC3: project が link する file の変更では、その project の job が選ばれる。`InputFrame.cs` と `UpdateLayerIds.cs` は InputSystem、`SoundPlayer.cs` は SoundSystem、`IUpdateElement.cs` は ScriptCommand の job を選ぶ。2 つの project が link する file では両方。csproj で明示した Markdown も該当 project を選ぶ。
  - AC4: D5 の file の変更と、D4 の差分を取れない場合では、16 job が全部選ばれる。
  - AC5: 入力の directory から外への改名で、その project の job が選ばれる。
  - AC6: csproj を読み切れない project は、変更に依らず選ばれる。一覧の誤りは失敗になる。
  - AC7: 一覧の project と `tools/*OfflineTests` の directory が食い違えば、検査が落ちる。
  - AC8: 実際の CI で、選ばれた job が今までと同じ名前で流れて通る。1 つも選ばれない時は `dotnet-offline-tests` が skipped になり、run は成功で終わる。
- 未決事項: なし（諦める事は上に書いた。凍結で承認する）。

## 3. 責務マップ

| file | 責務 |
|---|---|
| [.github/workflows/offline-checks.yml](../../.github/workflows/offline-checks.yml) | job `offline-test-scope` が差分の基点を渡して script を呼ぶ。`dotnet-offline-tests` は、返った matrix だけを流す |
| [tools/offline-test-scope.ps1](../../tools/offline-test-scope.ps1) | 変わった file を取り、csproj から入力を導き、流す job の matrix を返す。GitHub の event は知らない（基点の commit だけを受ける） |
| [tools/offline-test-matrix.json](../../tools/offline-test-matrix.json) | 全部の job の一覧（project と、中核の検査の群） |
| [tools/offline-test-scope.tests.ps1](../../tools/offline-test-scope.tests.ps1) | script の検査。一時 fixture と、この repo の本物の csproj・一覧で流す。`harness-tests` の job が呼ぶ |

## 4. 実装計画

実装は 4 file と、README の 1 段落である（§3）。

**凍結の前に実装を同じ PR に置いた理由。** この変更は CI の workflow そのもので、AC8 は GitHub の上で流さないと確かめられない。計画だけを先に出しても、検証経路（matrix を動的に作った時の check の名前、skip の出方）が成り立つかを凍結の前に示せない。workflow の手順（凍結の後に実装）からの外れであり、担当の判断で行った。owner が計画を変えると決めれば、実装は捨てて書き直す。

## 5. テストとレビュー計画

- T0: `pwsh -NoProfile -File tools/offline-test-scope.tests.ps1`（AC1〜AC7。59 件）、`contract-audit`、`docs-audit`。CI では `harness-tests` と `audit` が流す。
- AC8 の前半（選ばれた job が同じ名前で流れて通る）: この PR の CI の run。この PR は workflow 自身を変えるので、16 job が全部選ばれる。
- AC8 の後半（1 つも選ばれない時の skip）: **この PR の run では出せない**（PR の差分が必ず workflow を含む）。マージの後、入力に触れない最初の PR の run で確かめる。それまでの根拠は、GitHub の文書の記述（条件で skip された job は Success で報告される）と、`any` が `false` になる事の検査（AC1）だけである。
- Unity の test と全回帰ゲート: 適用除外。Unity の code・asset・test に触れない。
- レビュー: `risk: normal` なので、独立レビューと証拠の監査は省ける。構造・契約のレビューを足すかは owner が決める。

## 6. Phase B 実装結果

- 手元（Linux、pwsh 7.4.6）: `offline-test-scope.tests.ps1` は 45 件が全部通った。`--no-renames` を外すと「入力の directory からの改名」の検査が落ちる事を確かめた。
- `develop` の直近の 3 commit（31 file。文書と UI の直し）を基点にして script を流すと、16 job のどれも選ばれなかった。
- レビューの指摘 2 件を入れた（2026-12-27）。検査の project の下の Markdown を入力から外し、検査を 5 件足した（Markdown を外す条件を消すと、足した検査が落ちる事を確かめた）。必須の check の説明を D3 で直した。
- revision 2 では、各 project の csproj と SceneKernel のファイル参照を確認した。生成済みの台本は `KernelComparison/Core/` にある。Update、カメラ、UI、アセット管理、Editor のビルド、Sound、Input の変更を、実際に参照するオフライン検査だけで拾うことをテストに追加した。
- revision 2 の手元確認（Linux、pwsh 7.4.6）は選別の検査59件が通過し、`contract-audit` と `docs-audit` はエラー0件だった。
- CI の run の結果は、PR の本文に書く。
