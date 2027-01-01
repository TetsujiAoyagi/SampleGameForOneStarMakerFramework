# 受け渡した後に取り消された結果の回収を 1 か所にする（R4）

`ContentDirectorySession` は、native の結果を受け取った直後に取消が立っていると、その結果を自分で回収する。この処理が、アセット・Scene・Prefab の実体の 3 か所に同じ形で書かれている。1 つの method にまとめ、結果は変えない。

## 0. メタデータ

- type: `slice`
- status: `C`（判定 C 完了。次は Phase D）
- branch: `claude/osm-refactor-r4-plan`
- 上位計画: [OSM のリファクタ計画](OSM_REFACTOR_PROGRAM.md) の §4（R4）と §6
- implementation base commit: `097b360aedb35464c1417b8867557dc52f8fe1e4`
- implementation head commit: `5fa0e366db7983f1beb08f1ffa5960d1f9576af5`
- A3 凍結記録: 承認者 owner（root）、2027-01-01、対象 revision 2（`cee87bd802126717e2dbc383aab98b791cea07c8`）。根拠: PR #429 の 1 巡目のレビューに阻害の指摘が無く、owner が主担当の会話で「レビュー来て阻害の指摘なし コメント確認して必要なら対応頼む そのあと凍結しよ」と指示した。revision 2 は、その 3 件の提案を反映した版である
- risk: `normal`。上位計画は、寿命と非同期を扱う候補を高リスクとして個別に検討すると決めている。検討の結果、`normal` とする。結果の持ち主の決め方、数える時、登録を外す条件、停止の扱いのどれも変えず、変わるのは private な method の中の書き方だけだからである。変更の前後で全部のテストが通るだけでは、テストが誤りを見つける証拠にならないので、誤った実装の patch を 6 本流して補う（§5）。A2 の構造レビューも `normal` を妥当とした。
- owner: root
- created: 2027-01-01
- expires: 2027-02-28 または置換 revision
- harvest to: 上位計画 §4 の R4。Architecture [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「Shutdown をまたぐロード」は、今の記述のまま正しいので直さない。
- Phase A snapshot の取得案内・状態: 未生成（Git 外の入力は無い）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 未保存（判定 C の原証拠と patch 6 本は手元に在る。取得案内は、進行役が Evidence を保存する時に作る）
- C' blind bundle の取得案内・状態: 対象なし（独立レビューと証拠の監査を省く。§5）
- 引継ぎ票: 次は Phase D。独立レビューと証拠の監査は省略、全回帰ゲートは流さない（§5）。次の作業は、判定 C の原証拠と patch、記録を Evidence として保存して別の文脈で取得を確かめ、PR の状態ブロックと本文を最終の head に合わせ、その head の CI が緑である事を見て、マージの判断へ進む事。その後に、上位計画 §4 の R4 を結果へ替え、close を重ねて呼ぶ制限（§1）を上位計画へ移し、この HANDOFF を削除して task を終える。13 章は直さない。読む範囲は §0〜§3、§6、§7。必要な権限は、push、PR の更新、Evidence の保存、マージ。Unity の実行は要らない（implementation head の後の差分が `docs/` だけである間は、取り直す物が無い）。引き渡さないものは無い。task の ID は `osm-refactor-r4` で、登録済み。

## 1. 目的と対象外

- 目的: Content の読み込みが、結果を渡した直後に取り消された時の後始末を、アセット・Scene・Prefab の実体の 3 か所で別々に直さずに済むようにする。取り消された読み込みの結果を残さず、二重に返さず、呼び手が受け取った物には触れない。今の結果は変えない。
- 利用者: Content の読み込みの取消、回収、登録の解除のどれかを変える Framework の保守者。
- 対象外: 受け渡しの前に取り消された結果の回収（観測者が持つ）。`Release`、`UnloadSceneAsync`、同期終了の Scene の後始末で失敗した物の登録。`AssetManagement` の gate と台帳。失敗した後始末の再試行の順と、close を重ねて呼んだ時の再試行（下の「前から在る制限」）。回収の方法そのもの。公開 API と asmdef。
- UC ごとの利用者の入力: `なし`。操作も設定も増えない。

### 現況（base の code で確かめた事実）

先行作業の #404（計測・更新の依存分離）は 2026-12-31 に `develop` に入った。open の PR に、§3 の製品 file とテストを変える物は無い。

対象は [ContentDirectorySession.cs](../../unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/ContentDirectorySession.cs) の 3 つの入口（`LoadAssetAsync`、`LoadSceneAsync`、`InstantiateAsync`）である。

- **持ち主は 1 回で決まる。** native の完了を待つのは観測者（`ObserveNative`）だけで、受け渡しの `TrySetResult` が成功すれば呼出側、取消が先なら観測者が結果の持ち主になる。
- **受け渡しの後の取消。** 3 つの入口は、結果を受け取った後に取消が立っていれば、次を行う。この 4 段が 3 回書かれている。
  1. 結果を回収し、終わりを待つ。
  2. 失敗したら、同じ回収を `_failedCleanups` に登録する。close が再試行する。
  3. 生存数（`_liveTokens`）を 1 減らす。回収が失敗しても減らす。
  4. `OperationCanceledException` を投げる。回収の失敗は呼び手に見せない。
- **3 つの入口の違い。** アセットの回収は同期に終わる。Scene は unload の終わりを待つ。実体は、破棄の後に PlayerLoop が進むのを待ってから `Release` する。停止中かを見るのは Scene だけである。
- **回収の方法も 3 回書かれている。** 種類ごとの回収の方法（アセットは `Release`、Scene は unload、実体は破棄してから `Release`）が、観測者へ渡す時、受け渡しの後の回収、失敗の登録の 3 か所に出てくる。
- **観測者の順は違う。** 観測者は、生存数を戻してから回収する。受け渡しの後は、回収してから戻す。観測者の 1 は、渡せなかった結果を仮に数えた分なので、すぐに戻す。受け渡しの後の 1 は、呼び手の物として数えた分なので、回収が終わるまで生存と数える。違いは、回収の途中に `CaptureRetention` が返す生存数（0 か 1）に出る。close はどちらの順でも、処理の数が 0 になるまで待つので、結果は変わらない。
- **Scene だけは間に通知がある。** native の終わりの通知（`NativeEnded`）は、結果を受け取った直後、取消を見る前に 1 回出る。受け渡しの前の取消では出ない。回収を受け渡しの待ちの中へ畳むと、この通知が消えるか、unload の後にずれる。
- **Play の停止。** Scene の回収は、呼ばれるたびに停止中かを見る。停止の後の再試行は unload を始めずに終わる。
- **この経路に入る時。** native の呼び出しの中で取り消された時と、受け渡しから検査までの間に別の thread が取り消した時だけである。通常の Scene の遷移（`UnitySceneBodySource`）は、`AssetManagement` を直接呼ぶ時に取消を渡していない。公開の入口と `ContentRequestLoader` は、呼び手の取消を渡す。まれなので、3 か所のどれかが壊れても普段は見えない。
- **前から在る制限。** close を重ねて呼ぶと、2 つの close が同じ失敗した回収を同時に再試行しうる。先の close が登録を外した時に、後の close の回収が終わっていない事があり、後の close は台帳の範囲外で失敗する。今の製品の呼び手に、close を重ねる所は見つかっていない。この計画は変えず、Phase D で上位計画へ移す。

**今のテストで見えない所。** アセットの受け渡しの後の取消、3 種類の回収の失敗と再試行、回収の途中の生存数、失敗の後の Play 停止、回収と通知の順、受け取った後の取消。Scene と実体の回収の成功（`AC6g` の 2 件）と、停止の後に最初の回収を始めない事は、既にある。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 受け渡しの後の回収を 1 か所にまとめても、回収の回数、生存数、再試行、登録を外す時、停止の扱い、通知のどれも変わらないか。

### 進める最低条件

**不変条件（起きてはいけないこと）**

- **N1 取り消された読み込みの結果が、残ったままにも、成功した後にもう一度回収される事も無い。** 失敗した回収は、成功するまで忘れない。次の 2 つは除く。Play の停止が始まった後（残りは Unity の解体に任せる。N3）と、close を重ねて呼ぶ場合（前から在る制限。§1）。
  - 崩しうる経路: 失敗の登録を落とす。生存数を戻し忘れる、2 回戻す。回収の方法を別の種類と取り違える。再試行が、渡された結果と別の物を対象にする。
- **N2 回収が終わらない間と、失敗したままの間は、明示の close が登録を外さない。** close を重ねて呼ぶ場合は除く（§1）。
  - 崩しうる経路: 回収の前に処理の数を戻す。回収を待たずに戻る。
- **N3 Play の停止が始まった後は、取り消された Scene の unload を始めない。再試行でも始めない。**
  - 崩しうる経路: 停止中かを、回収を登録した時に決めてしまう。
- **N4 呼び手が受け取った結果を、session が回収しない。**
  - 崩しうる経路: 取消を見ずに回収する。受け取った後の取消に反応する。
- 探索した境界: `ContentDirectorySession` の 3 つの入口、観測者、停止、close、同期終了、失敗の再試行、`CaptureRetention`。`AssetManagement.ContentDirectory` の 3 つの呼び手。実物の native（`UnityContentDirectoryBackend`）の `Release` と unload。未確認: 別の thread からの取消が検査と重なる順は、code で読むだけで、テストでは再現しない。

**成立条件（起きなければならないこと）**

- **S1** 受け渡しの後の回収（上の 1〜3 段）は 1 つの method にだけある。種類ごとの回収の方法は、入口ごとに 1 回だけ書かれ、観測者と受け渡しの後の両方が同じ物を使う。
- **S2** 取り消した呼び手の待ちは、回収が終わってから `OperationCanceledException` で終わる。回収が失敗しても同じ例外で終わる。
- **S3** 計測をつないでも外しても、結果と回収の回数が同じである。Scene の native の終わりは、回収の前に 1 回だけ通知する。

### 受け入れ条件

- **「渡した」** は、session の中で受け渡しの `TrySetResult` が成功した時を指す。
- **「呼び手が受け取った」** は、3 つの入口が結果を返した時を指す。この計画が扱うのは、2 つの間の取消である。
- **「今の結果」** は、base の挙動を指す。§1 の前から在る制限も変えない。

「受け渡しの後の取消」は、native の結果が先に出来ていて、native の呼び出しの中で取り消される順を指す。今の `AC6g` の 2 件と同じ作り方である。3 種類は、アセット・Scene・実体を指す。数は `CaptureRetention` で見る。

**AC1（N1・S2）回収が成功する。** 3 種類のそれぞれで、受け渡しの後の取消は `OperationCanceledException` で終わる。その時までに、回収は 1 回終わっている。続く close は成功し、回収は 1 回のまま、登録の解除は 1 回である。

**AC2（N1・N2・S2）回収が失敗する。** 3 種類のそれぞれで、回収が失敗しても `OperationCanceledException` で終わる。その時の生存数は 0、処理の数は 0、失敗した後始末は 1 である。

- 1 回目の close も回収に失敗すると、`OperationFailed` で終わり、登録は外れない。失敗した後始末は 1 のままである。
- 回収が成功するようにしてもう一度 close すると成功する。回収は合計 3 回、登録の解除は 1 回、残る数は全部 0 である。
- 3 回の回収は、どれも native が渡した結果そのものを対象にする。
- 回収が始まる時に失敗しても、待った後に失敗しても、上の結果は同じである。待った後の失敗は、Scene の 1 回目の回収で見る。

**AC3（N2・S2）回収が終わらない。** Scene の unload が終わらない間、取り消した呼び手の待ちも、後から呼んだ close も終わらない。生存数は 1、処理の数は 1 で、登録は外れない。unload が終わると、呼び手は `OperationCanceledException` で、close は成功で終わる。unload は 1 回、登録の解除は 1 回である。

**AC4（N3）停止の後に unload を始めない。** 次のどの順でも、停止の後に unload の回数は増えない。

- 停止してから、受け渡しの前か後に取り消される。
- 受け渡しの後の取消で unload が失敗し、Play が停止し、その後に close が再試行する。unload は停止の前の 1 回だけで、失敗した後始末は 0 になり、登録の解除は 1 回である。

**AC5（N4）受け取った物に触れない。** 取り消されなかったアセットと実体は、呼び手が返すまで回収されず、その間の close は `ResourcesInUse` で拒まれる。Scene は、呼び手の unload の 1 回だけで終わる。3 種類のどれも、受け取った後に同じ token を取り消しても回収されず、生存数は 1 のままである。

**AC6（N1・N2）受け渡しの前の取消は変わらない。** 遅れて届いた成功は 1 回だけ回収し、遅れて届いた失敗では何も回収しない。回収の失敗は close が再試行する。

**AC7（S3）通知と計測は変わらない。** Scene の受け渡しの後の取消では、native の始まり、native の終わり、unload の順に 1 回ずつ起きる。例外、unload の回数、close の結果は、通知を渡さない時（AC1）と同じである。ほかの終わり方でも、計測をつないだ時と外した時で、結果と回収の回数が同じである。

**AC8（S1）重複が残らない。** 差分を読んで次を確かめる。

- 「回収し、失敗を登録し、生存数を 1 減らす」が 1 つの private な method にだけあり、3 つの入口がそれを呼ぶ。生存数を減らすのは、回収の成否に関わらず 1 回である。
- 各入口で、回収の方法は 1 つの変数に 1 回だけ書かれ、観測者への引数と新しい method への引数が同じ変数である。
- 取消の検査、`OperationCanceledException` を投げる所、`NativeEnded` の位置、例外の変換、`CompleteOperation` の位置は変わらない。
- `ObserveNative`、`AwaitHandoff`、`RetryFailedCleanupsAsync`、`CloseNow`、`CompletePlayStop` に差分が無い。
- 公開 API と asmdef に差分が無い。

**AC9（全部）変更の前後で同じで、テストが誤りを見つける。**

- テストだけを変えた commit（以下 T）と実装の head（以下 H）で、§5 の起点 filter が全部 `Passed` になる。テストの完全名の集合は同じである。
- T から H までの差分に `unity/Assets/OneStarMaker/Tests/` の file が無い。レビューでテストを直した時は、変える前の製品 code に直した後のテストを載せた commit を新しい T とし、両方を取り直す。
- §5 の patch 6 本を H に 1 本ずつ当てると、名指しのテストが、書いた理由で `Failed` になる。

### 判定と停止

- 判定定義: AC1〜AC9 を全部満たせば GO。1 つでも満たさなければ NO-GO。
- 停止規則: 最低条件を満たし、問いに致命的な反証が無ければ終わる。最低条件が未達のまま終わらない。
- ここでは答えない問い: 受け渡しの後の回収そのものを無くせるか（§3。結果が変わるので、要る時に別の計画にする）。`Release` と同期終了の失敗の登録をまとめるか（持ち主と減算の仕方が違う。要る理由が出た時に上位計画で決める）。
- スライス分割の判断: 分けない。3 か所は同じ理由で変わり、1 つだけ残すと、まとめた意味が無くなる。
- A3 後の例外承認: なし
- 決定記録: なし
- 未決事項: なし

### 本文へ転記した実装制約

- 新しい member は `ContentDirectorySession` の private な method 1 つだけである。公開 API と asmdef の参照を変えない。
- 編集する `.cs` の先頭の `#nullable enable` を外さない。Unity 側の C# で `record` を使わない。
- 破棄されうる `UnityEngine.Object` は `== null` / `!= null` で判定する。
- テストで `Task.Delay` / `Thread.Sleep` を使わない。path は `tools/path-budget.json` に従う。

## 3. 責務マップ

`S` = `unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent`、`T` = `unity/Assets/OneStarMaker/Tests/Editor/Build`。

| file | 責務と変更理由 | 所有・依存・テスト境界 | 行数（今 → 予想） |
|---|---|---|---|
| `S/ContentDirectorySession.cs` | 受け渡しの後の回収を private な method 1 つにまとめ、3 つの入口がそれを使う | 生存数と失敗した後始末の台帳を持つのは、今と同じ session。依存は増えない。fake の native でテストする | 804 → 805 |
| `T/ContentDirectorySessionTests.Reclaim.cs`（新規、`.meta` を含む） | AC1 のアセット、AC2、AC3、AC4 の再試行、AC5 の受け取った後の取消、AC7 の順 | 同じ partial class の `AsyncNativeFixture` を使う。`Cancellation.cs` は今 343 行で、足すと 500 行を超えるので分ける | 0 → 220 |
| `T/ContentDirectorySessionTests.Cancellation.cs` | fake の native に、`Release` を失敗させる口、`Release` と unload が受けた引数の記録、unload を知らせる口を足す。今のテストは変えない | — | 343 → 352 |
| [OSM のリファクタ計画](OSM_REFACTOR_PROGRAM.md)、`docs/README.md` | この計画への参照。Phase A で記入する。Phase D で結果へ替える | — | 各 1〜2 行 |

- **`ContentDirectorySession.cs` を分けない理由（500 行の警報）:** まとめる method が触るのは、生存数と失敗の台帳である。どちらも close・停止・解除の条件が読むので、別の型へ出すと、1 つの状態を 2 つの型が触る事になる。行数は増えない。
- **入口に残す物:** 取消の検査と例外は入口に残す。まとめた method が投げると、入口の後ろの行に届かない事が、読んでも分からない。
- **受け渡しの待ちの中へ畳まない理由:** 待ちと回収を 1 つの method にすれば入口は更に短くなる。ただし Scene では、回収が `NativeEnded` より先に走るか、通知のための引数が要る（§1）。AC7 を守れる、短い方を選ぶ。
- **観測者と共通にしない理由:** 観測者は生存数を先に戻す（§1）。揃えると `CaptureRetention` の値が変わる。上位計画も、受け渡しの前は観測者に残すと決めている。「失敗したら登録する」は、観測者と新しい method の 2 か所に残る。
- **受け渡しの後の回収を無くす案を採らない理由:** 理想は、持ち主が受け渡しの 1 回だけで決まり、その後に取消を見ない形である。観測者が受け渡しの前に取消を見て、呼出側は受け取った結果をそのまま返せば、回収は観測者の 1 か所だけになる。ただし次が変わる。取り消した呼び手が、回収の終わりを待たずに戻る。Scene では、unload の途中で gate が空き、次の読み込みが始まる。`NativeEnded` が出なくなる。別の thread の取消が受け渡しに負けると、取消ではなく成功が返る。上位計画 §6 は結果の差を含めないので、ここでは扱わない。今回の形にしておけば、後でこの案を採る時に消すのは、method 1 つと入口の検査 3 つだけになる。

## 4. 実装計画

1. **テストを先に足す（commit T）。** 新しい file とその `.meta`、fake に足す口と記録（§3）を入れる。製品の code は触らない。§5 の起点 filter を流し、全部通る事を確かめる。
2. **まとめる（commit H）。** 製品の code だけを変える。同じ filter を流し、全部通る事を確かめる。
3. T と H の SHA を §6 に書く。`pwsh tools/contract-audit.ps1` と `pwsh tools/docs-audit.ps1` を通し、PR へ push する。T と H は 2 つの commit のまま公開する。

形（名前は実装で変えてよい）:

```csharp
private async UniTask ReclaimAfterHandoffAsync<TResult>(TResult result, Func<TResult, UniTask> cleanup)
{
    try { await cleanup(result); }
    catch (Exception) { _failedCleanups.Add(() => cleanup(result)); }
    Interlocked.Decrement(ref _liveTokens);
}
```

入口は、回収の方法を変数に取り、`AwaitThroughObserver` に渡す。Scene は今と同じ所で `NativeEnded` を呼ぶ。取消が立っていれば、上の method を待ってから `ct.ThrowIfCancellationRequested()` を呼ぶ。method には、観測者と減算の順が違う事と、その理由をコメントで残す。

テストの作り方:

- 受け渡しの後の取消は、native の source を先に完了させ、`CancelOnLoad` を設定してから読む。
- 待ちは、今の `WaitWithinFrameLimit` と `ExpectCanceled` を使う。実体の破棄の確認は frame が進むのを待つので、`GetResult` で同期に待たない。
- AC2 の引数は、fake が失敗を投げる前に記録する。取消の直後、失敗した close の後、成功した close の後に、累計が 1・2・3 件で、どれも source に渡した元の object と `SameAs` である事を見る。実体は、破棄済みの `GameObject` ではなく、`Release` に渡る token を比べる。
- AC2 の Scene の 1 回目は、`PendingUnload` を設定して読み、呼び手の待ちが終わっていない事を見てから `PendingUnload.TrySetException(...)` で失敗させる。close の前に `PendingUnload` を外し、2 回目の失敗には `FailUnload` を使う。
- AC3 は、close を呼ぶ前と後の両方で、呼び手の待ちが終わっていない事を見る。
- AC4 の再試行は、停止の後、close を呼ぶ前に `FailUnload` を `false` に戻す。戻さないと、誤った実装では回数の検査より先に close の失敗で落ちる。
- AC5 の受け取った後の取消は、成功した結果を受け取ってから取り消し、回収 0 回と生存数 1 を見る。その後に呼び手として返し、close が成功する事を見る。
- AC7 は、`IContentSceneLoadObservation` の記録用の fake を session に直接渡し、unload も同じ列に記録する。

Phase A へ戻す条件:

- T で 1 件でも落ちる（今の挙動が §1 の読みと違う）。
- 計画に無い状態・型・公開 API、または観測者・停止・close の変更が要る。
- H で、観測できる結果が 1 つでも変わる。

## 5. テストとレビュー計画

- 起点 `-Filter`（T1 と判定 C の T・H で共通）:

  ```text
  OneStarMaker\.Tests\.(AssetManagement\.(AssetLoadLifetimeTests|ContentSceneLoadObserverTests|ContentSceneLoadWidthTests)|ContentResolution\.ContentRequestLoaderTests|Editor\.Build\.ContentDirectorySessionTests)\.
  ```

- patch の `-Filter`:

  ```text
  OneStarMaker\.Tests\.Editor\.Build\.ContentDirectorySessionTests\.
  ```

- 判定必須テスト: 判定の担当が、T と H で起点 filter を 1 回ずつ、patch ごとに patch の filter を 1 回ずつ流す（計 8 回）。実装の担当が §4 で流す 2 回は、判定の証拠にしない。XML で、下の表に名前を挙げたテストが全部ある事を見る。`ContentDirectorySessionTests` は同じ完全名の class が 2 つの assembly（`OneStarMaker.Tests.Editor` と `OneStarMaker.Tests`）に在り、filter は両方に当たる。

`D` = `ContentDirectorySessionTests`。

| 受け入れ条件 | テスト |
|---|---|
| AC1 | `D.ObjectCancelledAfterNativeCompletion_CleansUpOnceAndCloses`（新規）、`D.SceneCancelledAfterNativeCompletion_CleansUpOnceAndCloses`、`D.InstantiateCancelledAfterNativeCompletion_CleansUpOnceAndCloses` |
| AC2 | `D.CleanupFailureAfterHandoff_IsRetriedByClose`（新規。3 種類の `TestCase`） |
| AC3 | `D.PendingUnloadAfterHandoff_HoldsTheCallerAndTheClose`（新規） |
| AC4 | `D.PlayStopDoesNotStartUnloadForCanceledNativeScene`、`D.PlayStopDoesNotRetryUnloadThatFailedAfterHandoff`（新規）、`D.PlayStopDoesNotRetryCanceledSceneUnload` |
| AC5 | `D.CancelAfterDelivery_LeavesTheResultToTheCaller`（新規。3 種類の `TestCase`）、`D.AsyncNativeLoadSuccess_CallerOwnsTokenUntilRelease`、`D.LiveInstance_RejectsCloseUntilOwnerReleasesIt`、`D.NormalUnloadAndClose_JoinOneNativeUnloadBeforeUnregister` |
| AC6 | `D.CancelledObjectLoad_AsyncNativeCompletion_ReleasesLateTokenAndCloses`、`D.CancelledSceneLoad_AsyncNativeCompletion_UnloadsLateSceneAndCloses`、`D.CancelledInstantiate_AsyncNativeCompletion_DestroysLateInstanceAndCloses`、`D.CancelledObjectLoad_LateNativeFailure_ReleasesNothingAndCloses`、`D.CancelledSceneCleanupFailure_RetainsRegistrationUntilRetry`、`D.RetentionSnapshotPreservesFailedAndCanceledCleanup` |
| AC7 | `D.SceneCancelledAfterHandoff_ReportsNativeEndBeforeUnload`（新規）、`ContentSceneLoadObserverTests.UnobservedLoadsMatchObservedLoads` |
| AC8 | 差分のレビュー、`contract-audit`、`docs-audit` |
| AC9 | T と H の XML の照合、T から H までのテストの差分が空である事、下の patch |

- **誤った実装の patch**（H に 1 本ずつ当てる。file は判定 C の担当が言明から書く）:

| patch | 入れる誤り | 条件 | 名指しのテストと、落ちる理由 |
|---|---|---|---|
| P1 | 回収が失敗した時は、生存数を戻さない | AC2 | `D.CleanupFailureAfterHandoff_IsRetriedByClose` の 3 件。取消の後の生存数が 1 |
| P2 | 回収の失敗を登録しない | AC2 | 同じ 3 件。失敗した後始末が 0 |
| P3 | 生存数を、回収の前に戻す | AC3 | `D.PendingUnloadAfterHandoff_HoldsTheCallerAndTheClose`。回収の途中の生存数が 0 |
| P4 | 停止中かを、Scene の回収の方法を作る時に 1 回だけ読む | AC4 | `D.PlayStopDoesNotRetryUnloadThatFailedAfterHandoff`。停止の後の再試行で unload が 2 回になる |
| P5 | Scene の `NativeEnded` を、回収の後に呼ぶ | AC7 | `D.SceneCancelledAfterHandoff_ReportsNativeEndBeforeUnload`。順が入れ替わる |
| P6 | アセットの入口だけ、新しい method を呼ばずに取消の例外を投げる | AC1 | `D.ObjectCancelledAfterNativeCompletion_CleansUpOnceAndCloses`。回収が 0 回 |

- AC5 と AC6 には patch を作らない。AC5 を破る code はこの変更の中に無く、AC6 の観測者は差分が無い事を AC8 で見る。

- offline .NET の証拠の出所: なし
- 15 分以上の実行: なし。同じ filter に近い R3 の run は 161 件で約 80 秒だった。判定の 8 回で 11 分前後と見込む（この計画の filter では未測定）。
- 全回帰ゲート: `流さない`
- Player・Play の確認: 行わない。この経路は、取消の時点を制御しないと通らない。実物の native の取消は、base に在る `BuildContentDirectoryIntegrationTests` の同じ entry のテストが受け渡しの前の順で見ており、その経路は変えない。
- 操作・実行時・目視条件の検証経路: 対象なし。動作確認も対象なし。
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし
- 判定 C の照合 script の方式: なし
- 機械検査: `contract-audit`、`docs-audit`、PR の CI
- A0/A1 主担当・モデル・ベンダー: Claude Opus 5.6（Anthropic）
- 独立レビュー・証拠の監査: `省略`（`risk: normal`）。発見 C と判定 C は、実装と別の session が行う。

### 5.1 A2 の独立レビューと A3 の採否

`risk: normal` の規則どおり 2 件を、互いの指摘を渡さずに行った。どちらも主担当と同じ系列のモデル（Claude Opus 5.6、Anthropic）の別の文脈なので、共通の盲点がありうる。

- **構造と実行可能性**（入力: base `097b360aedb35464c1417b8867557dc52f8fe1e4` の clean な checkout と、初稿の sha256 `18a5259a3283d297ef4c16aebcb6f83ca1779e38b71ab193ef524b66df9cb450`）: 阻害の指摘は 1 件で、条件の文の矛盾。§4 の形で観測できる結果が変わる順は見つからなかった。AC2〜AC4 の数値と、T が base で全部通る予想は、code を追って同じ結論になった（テストは流していない）。
- **目的**（入力: §1 の目的と利用者の原文だけ。sha256 `d62ea6e4e972b5035d080614c314f810d25035ba8956ff86231c6e059b78c261`）: 作らない物の一覧は初稿と食い違わない。目的の文言の曖昧さを 6 点挙げた。

| 指摘 | 採否 | 反映 |
|---|---|---|
| N1 は「成功するまで忘れない」と書くが、AC4 は停止の後に unload せず台帳から消える事を求める（構造、阻害） | 採用 | N1 から Play の停止の後を除いた |
| close を重ねて呼ぶと、今の code で N1・N2 が文言どおりには破れる（構造） | 採用。直さない | §1 の前から在る制限、対象外、N2 |
| 受け取った後の取消に反応する誤りを、どのテストも見つけない（構造） | 採用 | AC5 と新規のテスト |
| 計測の有無の比較が、受け渡しの後の取消を通らない（構造） | 採用 | AC7 |
| P4 が、回数ではなく close の失敗で落ちうる（構造） | 採用 | §4 |
| 新規のアセットのテストが落ちる事を示す patch が無い（構造） | 採用 | P6 |
| 呼び手が取消を渡すかの説明と、3 つの入口の違いが足りない（構造） | 採用 | §1 |
| 観測者と減算の順が違う理由が無い（構造） | 採用 | §1 |
| 「渡した」と「受け取った」の境目、「今の結果」の範囲が決まらない（目的） | 採用 | §2 に定義 |
| 回収の失敗、登録の解除の扱いが目的の文に無い（目的） | 反映済み | N1、N2、AC2 |
| 3 か所を 1 つの code にするのか、規則を揃えるだけか（目的） | 反映済み | S1、AC8 |
| 複数の呼び手が 1 つの結果を共有する時の扱い（目的） | 対象外のまま | 共有は `AssetManagement` の gate と台帳が持つ。session の 1 回の読み込みの呼び手は 1 つである |

外部計画レビュー 1 巡目（PR #429、対象は revision 1 の `05907a112516e9de237a984e95e0536d3630ac57`）。阻害の指摘は無い。共通化の形、回収を無くす案の見送り、`risk: normal` はどれも妥当とされた。3 件とも code で確かめて採用し、revision 2 とした。

| 指摘 | 採否 | 反映 |
|---|---|---|
| 再試行が別の物を対象にしても、回数だけの検査では AC2 を通る | 採用。fake の `Release` と unload は、今は引数を見ない | N1、AC2、§3、§4 |
| 待った後に失敗する回収を、どのテストも通らない | 採用。`FailUnload` は task を返す前に投げる | AC2、§4 |
| N1 に、close を重ねて呼ぶ場合の除外が書かれていない | 採用 | N1 |

patch は 6 本のままにする。足した検査は値を直接比べるもので、名指しのテストは P1・P2 が既に落とす。テストの名前と件数、判定の run の回数も変わらない。

- A3 統合担当: 主担当。目的と利用者の文は変えていないので、目的レビューのやり直しは要らない。
- 構造の再レビューはしない。反映は条件の文言、テスト 1 件（3 種類）、patch 1 本の追加で、設計、所有者、寿命、公開面は変わっていない。revision 2 の反映も、条件の文言とテストの検査の追加だけなので、同じ扱いにする。

## 6. Phase B 実装結果

- 実装: 受け渡しの後の回収（回収し、失敗を登録し、生存数を 1 減らす）を、private な method `ReclaimAfterHandoffAsync` にまとめた。3 つの入口は、回収の方法を変数 `cleanup` に 1 回だけ書き、観測者と新しい method の両方に渡す。取消の検査、例外、`NativeEnded`、`CompleteOperation` の位置は動かしていない。観測者、受け渡しの待ち、再試行、close、停止、公開 API、asmdef は変えていない。
- T（テストだけの commit。製品の code は base と同じ）: `87dbc91f71f80d279a342ac1f202d0db5dd97817`
- H（implementation head）: `5fa0e366db7983f1beb08f1ffa5960d1f9576af5`
- 判定 C はこの T と H を使う。テストを 2 回直したので、どちらも 3 組目である。直すたびに AC9 のとおり、変える前の製品 code に直したテストを載せた commit を新しい T とし、それを merge で取り込んだ commit を H とした。前の組は、最初が `eb830ec21adf01bd6d57e20277bb73400ac72c0e` と `cabfa6e37bc7094863582e838044d1f269d95448`、外部実装レビューの後が `f528e5257bcaff3e34f8f078f5b78465fa902d40` と `886950912cd3eebcc06a3634b420593ae1ad6392`。
- T から H までの差分は、この HANDOFF と `ContentDirectorySession.cs` だけで、`unity/Assets/OneStarMaker/Tests/` の file は無い。

| run（§5 の起点 filter、描画なし） | 結果 |
|---|---|
| 最初の T | 148 件が Passed。step は `passed`、exit 0。自然終了。約 75 秒 |
| 最初の実装の commit | 148 件が Passed。step は `passed`、exit 0。自然終了。約 77 秒 |
| 2 組目の T | 148 件が Passed。step は `passed`、exit 0。自然終了。約 77 秒 |
| 2 組目の H | 148 件が Passed。step は `passed`、exit 0。自然終了。約 77 秒 |
| T | 148 件が Passed。step は `passed`、exit 0。自然終了。約 80 秒 |
| H | 148 件が Passed。step は `passed`、exit 0。自然終了。約 79 秒 |

- T と H のテストの完全名の集合は同じで、§5 の表に名前を挙げたテストは全部ある。T が全部通ったので、今の挙動についての §1 の読みは実測と合っている。
- class ごとの件数（6 つの run で同じ）: `AssetLoadLifetimeTests` 20、`ContentSceneLoadObserverTests` 28、`ContentSceneLoadWidthTests` 19、`ContentRequestLoaderTests` 15、`ContentDirectorySessionTests` 66（2 つの assembly の合計）。新規のテストは 6 つ、10 件。
- 行数: `ContentDirectorySession.cs` 804 → 810（予想 805。減算の順の理由を書いたコメントの分）、`Reclaim.cs`（新規）255（予想 220）、`Cancellation.cs` 343 → 359（予想 352）。分割の判断は変わらない。
- **外部実装レビュー:** head `a1424cdd7c24a7fff02b4bfc189928aac1c2dd39` を読み、N1〜N4 を破る変更と、回収の例外が呼び手へ漏れる経路は見つからなかった。発見 C を進めてよいとされた（[所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/429#issuecomment-8277481467)、2027-01-01T08:59:25Z）。静的なレビューで、Unity の実行と XML の照合はしていない。AC5 のテストの補強 1 件を code で確かめて採用した。受け取った後の取消で `GameObject` だけを壊して token を残す誤りは、回収の回数、生存数、回収の対象のどの検査も通る。`GameObject` が残っている事を直接見る検査を足した。製品の code、条件、テストの名前と件数は変わらない。
- **差し戻し 1 巡目（C-1）:** 製品の code は変えていない。`AsyncNativeFixture` が登録した session を覚え、`Dispose` の時に閉じていなければ `CompletePlayStop` で登録を外す。close を使わないのは、落ちたテストは生存数・処理・失敗した後始末を残しうるので、close では待ち続けるか拒まれるためである。通るテストは自分で close しているので、`Dispose` は何もしない。分類は B 適応。テストの名前、件数、検査、受け入れ条件、patch の言明、filter は変わらない。
  - 確かめ方: H に P1・P2・P6 と同じ誤りを 1 つずつ一時的に入れ、patch の filter（66 件）を流した。`Dispose` が登録を外したテストの名前も log に出した。確かめた後に全部戻した。実装の担当の確認なので判定の証拠ではなく、判定 C の担当は patch を言明から書く。
  - 結果: 赤は下の表が全部で、`RevisionBusy` で落ちたテストは無い。`Dispose` が登録を外したのは赤のテストだけだった。
  - P3・P4・P5 は流していない。

| 入れた誤り | 赤になったテストと理由 |
|---|---|
| P1 と同じ | `CleanupFailureAfterHandoff_IsRetriedByClose` の 3 件と `PlayStopDoesNotRetryUnloadThatFailedAfterHandoff`。どれも取消の後の生存数が 1 |
| P2 と同じ | 同じ 4 件。どれも取消の後の失敗した後始末が 0 |
| P6 と同じ | `ObjectCancelledAfterNativeCompletion_CleansUpOnceAndCloses`（回収が 0 回）と `CleanupFailureAfterHandoff_IsRetriedByClose` の `Object`（取消の後の生存数が 1） |

- HANDOFF との差: なし。AC5 の受け取った後の取消は、取消の直後に加えて 1 frame 進めた後も見る。実体の回収は破棄の後に frame を待つので、直後だけでは始まった回収が数に出ない。
- 機械検査: `contract-audit` は違反なし。`docs-audit` はエラー 0 件、警告 8 件（どれも他の作業文書）。
- 未実行: 判定 C の run（誤った実装の patch 6 本を含む）、全回帰（流さない計画）、Player・Play（行わない計画）。P3・P4・P5 の誤りを新しいテストが見つける事は、patch を流すまで確かめていない。
- Phase B 担当・モデル・ベンダー: 新しい session、Claude Opus 5.6（Anthropic）。差し戻し 1 巡目は、別の新しい文脈の同じモデル。A の主担当と同じ系列なので、共通の盲点がありうる。

### 動作確認

対象なし（§5）。

## 7. Phase C

### 発見 C（1 巡目）

- 種別: 発見。GO の判定はしない。
- 対象: implementation base `097b360aedb35464c1417b8867557dc52f8fe1e4` から head `886950912cd3eebcc06a3634b420593ae1ad6392` までの差分。引き継いだ commit は `636045708b1b3f09cc0755de9417f06851cb172c` で、head からの差分はこの HANDOFF だけ。
- 使用した evidence bundle の取得案内・状態: 未生成。固定した commit の差分と、実装の担当の XML（テストの順と名前を読むためだけに使った）を見た。
- 構造適合: §3 の責務マップのとおり。増えた member は private の `ReclaimAfterHandoffAsync` 1 つで、状態、依存、公開 API、asmdef は増えていない。`ContentDirectorySession.cs`（810 行）の行数の警報は `非分割妥当`。まとめた method が触る生存数と失敗の台帳は、close・停止・解除の条件と同じ状態で、分けると 1 つの状態を 2 つの型が触る。`Reclaim.cs` を分けた理由も §3 のとおり成り立つ。
- AC8 の照合: 5 項目とも満たす。「回収し、失敗を登録し、生存数を 1 減らす」は新しい method にだけあり、減算は `catch` の後の 1 回である。3 つの入口は変数 `cleanup` を 1 回書き、`AwaitThroughObserver` と新しい method の両方に渡す。取消の検査、例外、`NativeEnded`、例外の変換、`CompleteOperation` の位置は base と同じ。`ObserveNative`、`AwaitHandoff`、`RetryFailedCleanupsAsync`、`CloseNow`、`CompletePlayStop` に差分は無い。停止中かは、`cleanup` が呼ばれるたびに `CleanupAbandonedScene` が読む。
- AC1〜AC7 の照合（code の読み）: 製品の code に、結果を変える順は見つからなかった。§5 の表のテストは全部在り、各条件の数と対象を assert している。
- AC9 のうち差分で見える所: T から H までの差分に `unity/Assets/OneStarMaker/Tests/` の file は無い。T と H の製品以外の差は HANDOFF だけである。
- 誤った実装の patch の言明の読み（Unity は使っていない）:

| patch | 読んだ結果 |
|---|---|
| P1 | 最初の 1 件（`Object`）は、書いた理由（取消の後の生存数が 1）で赤になる。残りの 2 件は、別の理由で赤になる（C-1） |
| P2 | 最初の 1 件（`Object`）は、書いた理由（失敗した後始末が 0）で赤になる。残りの 2 件は、別の理由で赤になる（C-1） |
| P3 | 書いた理由で赤になる。先に落ちて登録を残すテストは見つからない |
| P4 | 書いた理由で赤になる。先に `PlayStopDoesNotRetryCanceledSceneUnload` も落ちるが、`CompletePlayStop` が登録を外した後なので、登録は残らない |
| P5 | 書いた理由で赤になる。先に落ちて登録を残すテストは見つからない |
| P6 | 名指しの 1 件は、別の理由で赤になる（C-1） |

- 現在の問いを阻害する findings:
  - **C-1 P1・P2・P6 で、名指しのテストが書いた理由で落ちない。** 違反する条件は AC9 の「§5 の patch 6 本を H に 1 本ずつ当てると、名指しのテストが、書いた理由で `Failed` になる」。
    - Content の登録は process に 1 件だけで、残っていると次の `Register` は `ContentRevisionGate.Reserve` で `RevisionBusy`（`A content directory is already registered in this process.`）になる。登録を外すのは、予約の返却（`ReservationLease.Dispose`）だけである。
    - 新しいテストは、assert が落ちると close に届かない。`AsyncNativeFixture.Dispose` は登録を片付けない（同 class のコメントにもそう書いてある）。`ContentDirectorySessionTests` に `SetUp` / `TearDown` は無い。したがって、1 件が落ちると、同じ run の後のテストは `fixture.Register()` で落ちる。
    - P1・P2: `CleanupFailureAfterHandoff_IsRetriedByClose` は `Object`、`Scene`、`Instance` の順に走る（H の XML の順）。`Object` が落ちて登録が残り、`Scene` と `Instance` は生存数・失敗した後始末の検査に届かない。Scene と実体の誤りをテストが見つける事は示せない。
    - P6: アセットの回収を飛ばすと、`CleanupFailureAfterHandoff_IsRetriedByClose(Object)`（XML で 100 番目）が先に落ちて登録が残る。名指しの `ObjectCancelledAfterNativeCompletion_CleansUpOnceAndCloses`（117 番目）は、回収の回数の検査に届かない。
    - 分類: B 適応。製品の code、受け入れ条件、patch の言明、filter、run の回数は変えなくてよい。直す向きの例は、`AsyncNativeFixture` が登録した session を覚え、`Dispose` の時に閉じていなければ登録を外す事（`CompletePlayStop` は生存数と失敗した後始末を待たずに外す）。どの形にするかは B が決める。確かめる事は、名指しのテストが落ちても次のテストの `Register` が通る事と、通る時の結果が変わらない事。
- 後続スライスへ移送する findings: 新しい物は無い。close を重ねて呼ぶ制限（§1）は、計画のとおり Phase D で上位計画へ移す。
- 実行したテストコマンドと `-Filter`: なし（Unity は使っていない）。
- 機械検査: `contract-audit` は違反なし。`docs-audit` はエラー 0 件、警告 8 件（どれも他の作業文書）。
- 判定必須のうち未実行: 判定 C の 8 回の全部。
- 未確認事項: patch の読みは、§5 の言明を最小の変更で書いた場合のもので、実際の赤は判定 C の run で確かめる。別の thread からの取消が検査と重なる順は、§2 のとおりテストでは再現しない。
- 担当・モデル: 計画にも実装にも関わっていない新しい文脈、Claude Opus 5.6（Anthropic）。計画・実装の担当と同じ系列なので、共通の盲点がありうる。外部実装レビューの所見の要約（§6）は、照合の前に読んでいる。

### 発見 C（2 巡目）

- 種別: 発見。GO の判定はしない。範囲は、C-1 の解消と修正差分だけ。
- 対象: 1 巡目の head `886950912cd3eebcc06a3634b420593ae1ad6392` から implementation head `5fa0e366db7983f1beb08f1ffa5960d1f9576af5` までの、`docs/` を除く差分。`ContentDirectorySessionTests.Cancellation.cs` の `AsyncNativeFixture` だけ（追加 6 行、削除 2 行）。引き継いだ commit は `561d1d71446e49bebfc2b09002a3d7cca5e55089` で、head からの差分はこの HANDOFF だけ。
- **C-1 は閉じた。**
  - `Dispose` は、登録した session が閉じていなければ `CompletePlayStop` を呼ぶ。この口は生存数・処理・失敗した後始末を見ずに層を解除し、予約を返す。fake の `Unregister` は投げないので、次の `Register` は `RevisionBusy` にならない。
  - この fixture を使うテストは、どれも fixture 1 つにつき登録が 1 回なので、覚える session を取り違えない。
  - 閉じた session には何もしない。呼ぶのはテストの検査が全部終わった後なので、通るテストの結果も、解除の回数の検査も変わらない。
  - 実装の担当が P1・P2・P6 と同じ誤りを入れた run の XML を読んだ。名指しのテストは全部 `Failed` で、message は §5 に書いた理由と合う（取消の後の生存数が 1、失敗した後始末が 0、回収の累計が 0）。`RevisionBusy` で落ちたテストは無い。判定の証拠ではない。
- P3・P4・P5 の読みは 1 巡目から変わらない。修正は、誤りを入れる所から名指しのテストの検査までの経路に触れない。
- AC9 のうち差分で見える所: T（`87dbc91f71f80d279a342ac1f202d0db5dd97817`）の製品の code は implementation base と同じ。T から H までの差分は HANDOFF と `ContentDirectorySession.cs` だけで、テストの file は無い。
- 構造適合: 変わらない。足した field は test の private な fixture の中だけで、`Cancellation.cs` は 359 行。製品の code は 1 巡目の head と同じ。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings: 新しい物は無い。
- 実行したテストコマンドと `-Filter`: なし（Unity は使っていない）。
- 機械検査: `contract-audit` は違反なし。`docs-audit` はエラー 0 件、警告 8 件（どれも他の作業文書）。
- 判定必須のうち未実行: 判定 C の 8 回の全部。
- 未確認事項: P3・P4・P5 の実際の赤は、まだ誰も流していない。
- 担当・モデル: 1 巡目と同じ担当（計画にも実装にも関わっていない）、Claude Opus 5.6（Anthropic）。

### 判定 C

**判定: GO**（2027-01-01）。AC1〜AC9 を全部満たす。現在の問いを阻害する指摘は無い。

- 種別: 判定。実行担当と判断担当を兼ねた。
- 開始時の照合: 引き継いだ commit `d880297b62c43dd6eeaf0bfeb4e97d26ee518f6d`、作業ツリー、implementation head からの差分（この HANDOFF だけ）、PR の状態ブロックは食い違わない。
- 使用した evidence bundle の取得案内・状態: 未保存（§0 と同じ）。8 つの run の原出力を直接読んだ。
- 実行したテスト: `tools/Harness/watch-unity-run.ps1` に §5 の filter をそのまま渡し、描画なしで、計画どおり 8 回流した。無効にした run と流し直した run は無い。T と H は clean な作業ツリーで、patch は H に 1 本ずつ当て、変わった file が `ContentDirectorySession.cs` だけである事を記録してから流し、run ごとに戻した。8 つとも自然終了で、強制の停止と compile error は無い。最初の開始から最後の終了まで約 9 分。

| run（開始、UTC） | step | XML | Unity の終了コード |
|---|---|---|---|
| T（09:38:42） | `passed`、exit 0 | 148 件。Passed 148 | 0 |
| H（09:40:02） | `passed`、exit 0 | 148 件。Passed 148 | 0 |
| P1（09:41:21） | `failed`、exit 1 | 66 件。Passed 62、Failed 4 | 2 |
| P2（09:42:21） | `failed`、exit 1 | 66 件。Passed 62、Failed 4 | 2 |
| P3（09:43:28） | `failed`、exit 1 | 66 件。Passed 65、Failed 1 | 2 |
| P4（09:44:34） | `failed`、exit 1 | 66 件。Passed 63、Failed 3 | 2 |
| P5（09:45:41） | `failed`、exit 1 | 66 件。Passed 65、Failed 1 | 2 |
| P6（09:46:47） | `failed`、exit 1 | 66 件。Passed 64、Failed 2 | 2 |

- Skipped と Inconclusive はどの run も 0。patch の step の `failed` は、テストの失敗とそれによる終了コード 2 だけが理由である。
- class ごとの件数（T と H で同じ）: `AssetLoadLifetimeTests` 20、`ContentSceneLoadObserverTests` 28、`ContentSceneLoadWidthTests` 19、`ContentRequestLoaderTests` 15、`ContentDirectorySessionTests` 66（2 つの assembly の合計）。§5 の表に名前のあるテストは、両方に全部在って `Passed`。

patch は §5 の言明から書いた。赤は下の表が全部で、`RevisionBusy` で落ちたテストは無い。

| patch | 入れた変更 | 名指しのテストの結果 | ほかに赤になったテスト |
|---|---|---|---|
| P1 | 新しい method の `catch` で、登録の後に戻る（減算しない） | 3 件とも Failed。取消の後の生存数が、期待 0 に対して 1 | `PlayStopDoesNotRetryUnloadThatFailedAfterHandoff`（同じ理由） |
| P2 | 新しい method の `catch` で登録しない | 3 件とも Failed。取消の後の失敗した後始末が、期待 1 に対して 0 | `PlayStopDoesNotRetryUnloadThatFailedAfterHandoff`（同じ理由） |
| P3 | 減算を回収の前へ移す | Failed。unload の途中の生存数が、期待 1 に対して 0 | なし |
| P4 | Scene の `cleanup` を作る時に停止中かを変数へ読み、それだけを見る | Failed。停止の後の unload の回数が、期待 1 に対して 2 | `PlayStopDoesNotRetryCanceledSceneUnload`、`PlayStopDoesNotStartUnloadForCanceledNativeScene`（どちらも unload が 1 回多い） |
| P5 | Scene の成功の `NativeEnded` を、回収の後へ移す | Failed。2 番目が、期待 `NativeEnded` に対して `Unload` | なし |
| P6 | アセットの入口から新しい method の呼び出しを除く | Failed。取消の後の回収の累計が、期待 1 に対して 0 | `CleanupFailureAfterHandoff_IsRetriedByClose` の `Object`（取消の後の生存数が 1） |

| 条件 | 結論 | 根拠 |
|---|---|---|
| AC1 | 満たす | 表の 3 件が H で Passed。取消の直後と close の後の回収の回数、登録の解除 1 回を見ている。P6 で赤 |
| AC2 | 満たす | 表の 3 件が H で Passed。3 つの数、失敗の code、回収の累計 1・2・3 と対象、解除の回数を見ている。Scene の 1 回目は待った後の失敗。P1・P2 で赤 |
| AC3 | 満たす | 表の 1 件が H で Passed。呼び手と close の待ち、生存数 1、処理の数 1、解除 0 回を、unload の途中で見ている。P3 で赤 |
| AC4 | 満たす | 表の 3 件が H で Passed。受け渡しの前（2 つの順）、受け渡しの後、失敗の後の停止を通る。P4 で赤 |
| AC5 | 満たす | 表の 6 件が H で Passed。close の拒否はアセットと実体で、受け取った後の取消は 3 種類で見ている |
| AC6 | 満たす | 表の 6 件が H で Passed。観測者の code は base と同じ |
| AC7 | 満たす | 表の 2 件が H で Passed。通知を渡さない時の結果は AC1 の Scene と同じ。P5 で赤 |
| AC8 | 満たす | base と H を読み比べた。減算は観測者・新しい method・`ReleaseToken` の 3 か所だけで、新しい method の減算は `catch` の後の 1 回。3 つの入口は変数 `cleanup` を 1 回書き、両方へ渡す。取消の検査、例外、`NativeEnded`、`CompleteOperation` の位置は同じ。`ObserveNative`、`AwaitHandoff`、`RetryFailedCleanupsAsync`、`CloseNow`、`CompletePlayStop` の本文は文字まで一致。公開 API と asmdef に差分は無い |
| AC9 | 満たす | T と H の完全名の集合は重複も含めて同じで、全部 `Passed`。T の製品の code は base と同じ。T から H までの差分に `unity/Assets/OneStarMaker/Tests/` の file は無い。patch 6 本は上の表のとおり |

- 構造適合: §3 の責務マップと一致。増えた member は private な method 1 つ。
- 現在の問いを阻害する findings: なし
- 後続スライスへ移送する findings: 新しい物は無い。close を重ねて呼ぶ制限（§1）は、計画のとおり Phase D で上位計画へ移す。
- 機械検査: `contract-audit` は違反なし。`docs-audit` はエラー 0 件、警告 8 件（どれも他の作業文書）。
- 判定必須のうち未実行: なし
- 検証の後に head が変わった場合の再利用: なし
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし
- 未確認事項: 全回帰と Player・Play（計画どおり行わない）。別の thread からの取消が検査と重なる順（§2 のとおり code の読みだけ）。この記録の commit の CI。
- 担当・モデル: 計画・実装・発見 C のどれにも関わっていない新しい文脈、Claude Opus 5.6（Anthropic）。同じ系列なので、共通の盲点がありうる。§6 と発見 C の記録は判定の前に読んだが、判定の根拠には使っていない。

### 全回帰ゲート

- 状態: `流さない`
