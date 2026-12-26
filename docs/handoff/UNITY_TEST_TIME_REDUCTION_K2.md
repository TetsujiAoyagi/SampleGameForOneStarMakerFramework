# K2 配信・cache の HTTP テスト時間

## 0. メタデータ

- type: `slice`
- status: `B`（実装・T1 完了、発見 C と独立レビューへ引渡し）
- branch: `codex/unity-test-time-reduction-k2`
- implementation base commit: `055dd383c54abd4d1d1a3e55c20a6265f6c35411`
- implementation head commit: `943676e63086156d16f8b401c22cb13f66933a40`
- A3 凍結記録: owner（root）、2026-12-26 JST、revision 3。第 2 巡確認と必要な対応後に凍結する本チャットの指示に基づき、§5.1 の採否を反映した版を凍結した。
- risk: `normal`（変更先は EditMode のテスト支援のみ。実装の独立レビューを行い、判定 C で並行処理と検出力を確認する）
- owner: root
- expires: 2027-02-28 または改訂版への置換
- harvest to: [検証の層 program §8](VERIFICATION_LAYERS_PROGRAM.md#8-成立の判断)。製品の HTTP 経路に残った時間は配信・cache の所有 program へ渡す。
- Phase A snapshot: 凍結仕様の正本は commit `355a56f7cadb4835e20348160f714c056b737d75` の tracked HANDOFF revision 3。基準 XML と完全名一覧は別 session の検証側実行担当が同一 PC のローカルに固定し、B が取得・閲覧済み。Workflow の登録と入口計測の標準保存・引渡しは未完了。
- Phase B result / 独立レビュー入力: 同一 PC のローカルに固定。原記録と固定入力の取得案内は B の引継ぎに添付する。判定 evidence / C' の証拠監査用 bundle は未生成。
- 引継ぎ票: 次の担当は発見 C と独立レビュー。同じ implementation head の完全差分と T0・T1 を読み、発見 C の所見は独立レビューから隔離する。独立レビューは PR の会話を経ず、B から届く固定入力の取得案内を使う。レビュー収束後、検証側が描画ありの比較、誤実装 patch と offline 確認を §5 に従って行う。全回帰ゲートは後続の最終 head で実施する。
- 出典: [K5 #349](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/349) が移管した未凍結 A1。

## 1. 目的と対象外

- 目的: 配信・cache の HTTP テストが全回帰に占める時間を、テスト集合と検出力を保って短縮できるか調べる。
- 利用者: OSM の検証を行う担当と、凍結・マージを判断する owner。
- 対象外: 製品 HTTP の変更、全回帰ゲートや runner の変更、Unity から .NET への合否の移管（検証の層 program V1〜V4）、K3・K4・K6。
- 利用者の入力: 検証担当は固定した head と出力先を選ぶ。filter・描画・基準と照合の規則は本計画で指定する。owner は計画全体の凍結とマージを判断する。

## 2. 意思決定と受け入れ境界

K5 が記録した 2026-12-22 の描画あり全 EditMode は 5,823 件、テスト区間約 3,045 秒。配信・cache は 886 件で合計 1,323 秒、そのうち `Http` を含むと集計した 67 件は 797 秒（約 26%）。`HttpContentOriginTests` の 27 件で 366 秒、`ContentAcquisitionTests` の HTTP 15 件で 319 秒、同クラスの残り 59 件は 33 秒。完全名の照合に必要な元 XML は未取得。[#321](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/321) の同日・同件数のゲート記録は候補。XML の test 時間表記が 3,049 秒なので、日付と件数の一致だけで同一 run と扱わない。

**問い**　テストケース・assert・製品コードを維持して、固定した比較集合の HTTP テストを合計 300 秒以上短縮できるか。

| 条件 | 観測と合格 |
|---|---|
| I1 テスト集合の維持 | 固定 base と変更後の限定 XML で、対象クラス全体の完全名集合が ordinal で一致する。重複、欠落、追加、改名、実行除外は不合格。計時対象は対象クラス内で、両 XML に各 1 件あること。 |
| I2 テストの言明と fixture の境界 | テスト側の差分を §3 の支援ファイル 1 件に限定する。製品・テスト本体・期待値・期限・HTTP 応答の fault と切断の観測を維持する。登録の解除後は当該 site のファイル読みと callback の開始を禁止する。解除を検出した遅延応答は §4 の規則で切断する。§5 の経路表と差分に加え、offline 確認 A の合格と負の対照の赤、確認 B の合格を必須とする。 |
| I3 検出力 | §5 の誤実装を候補 head に別々に当て、通常は緑の名指し leaf が所定の理由で赤になることを確かめる。P1 が緑の場合は固定 base で再現性を区別し、§5 に定める条件で検出力を示す。set-up / tear-down・基盤の失敗は失敗箇所を見分けるために記録する。 |
| C1 短縮幅 | 選び方は下記。固定 base と候補 head の同条件・同 filter の限定 XML で、同じ完全名の leaf の `duration` の差を丸め前に計算し、合計 300 秒以上短い。 |
| C2 通常の成功 | 固定 base と候補 head の両方で対象クラス全 leaf が `Passed`。描画ありの自然終了と invocation の `step.json`（`status=passed`、Unity・runner の exit 0）、XML の root と件数を照合する。 |

**比較集合と基準**　固定 base の 3 クラス限定 run から、完全名に大文字小文字を区別して `Http` を含む leaf を採る。現行ソースと .NET は 27＋15＋17 の 59 件で一致する。過去の 67 件との差 8 件は、2026-12-22 時点（`0319d1b`）と固定 base のソースからは説明できず、797 秒とともに候補選定の来歴に留める。凍結対象は選定規則と取得・照合手順。完全名の一覧は凍結後に固定 base の有効な XML から導出し、B の着手前に原 XML と一緒に Git 外へ固定する。観測が事前に数えた 59 件と違えば、完全名・所属と差の根拠を確認して着手を停止する。条件を揃えた取り直しでも同じ一覧と照合し、集合の差は Phase A に戻す。

停止規則は次のとおり。

- 凍結後、B の着手前に §5 で基準の成立と短縮の見込みを確認する。計時対象の合計が 300 秒未満、300 秒以上の短縮を見込む根拠がない、対象集合が不成立、または原証拠を固定できない場合は、実装の着手を止める。
- I1〜I3 と C1・C2 の全部で GO。それ以外は実装を採用せず、観測を program §8 に渡す。比較 run の再取得は §5 に定めた条件・上限で行う。
- テスト支援の候補は既存 fixture の 1 スライスに置く。製品の HTTP・OS・runner が残り時間の主因だった場合は計測結果を program に渡す。
- A3 後の例外承認・決定記録: 2026-12-26 JST に owner（root）が現環境で Artifact Storage を利用できないことを受容した。基準と B の原証拠を同一 PC のローカルに固定し、取得案内と SHA-256 を担当間で渡す。§5 の着手・判定では凍結済みの計測条件と数値基準を適用する。

## 3. 責務マップ

`unity/Assets/OneStarMaker/Tests/BuildContent/Distribution/ContentOriginTestSupport.cs`（753 行、見込み +60 行以内）内の `LoopbackHttpServer` が loopback listener・TCP 接続・site 登録・要求と切断の記録を所有する。listener は既存どおりテスト domain で 1 個、site はテスト単位。依存は既存の BCL socket・同期・ファイル I/O。公開 API、asmdef、製品依存への追加は 0。server が配信開始と site のファイル終了境界を一緒に所有するので、この変更で 753 行のファイルを分割しない。動作は既存の EditMode テストと、.NET での loopback 観測で絞って確かめる。

## 4. 入口測定と実装案

### 入口測定（Unity 起動 0 回）

- `953e6dfe` の UnityFreeTests を `055dd383` の Assets に向けると、`UnityEngine.Application.unityVersion` を使う 2 ファイルで compile 不成立。初稿の代替経路で `953e6dfe` のソースを実行した。Windows、net8.0 target をインストール済み .NET 10 へ roll-forward。配信 suite 830 件、leaf 合計 **171.723 秒**、実行入口合計 177.5 秒。829 Passed、1 Failed、timeout 0。失敗は `ResponseHeadersNeverCome_FailsWithTheResponseTimeoutAfterT` の後始末で `transport.json` が開かれていた。別の 3 クラス限定 run で 102 件中 3 件が赤（同じ後始末と、2 件の実時間下限）。速度測定の参考値として扱う。
- 同じ名前選択（クラス名込み、ordinal）では旧版の HTTP 52 件、合計 **15.838 秒**。補足として、`Application.unityVersion` だけを `6000.6.9f1` で代用した一時ランナーを現行 Assets に向けた。配信 suite 871 件、leaf 合計 **170.005 秒**、入口合計 174.3 秒（870 Passed、1 Failed、timeout 0）。HTTP **59 件、15.956 秒**。内訳は取得元 27 件 13.876 秒、取得調停 15 件 1.005 秒、取得口 17 件 1.075 秒。完全名で旧版の 52 件はすべて現行版に含まれ、取得口に 7 件増えた。現行版も同じ後始末が赤。旧版・現行版とも、長いのは ClosedPort の約 6.3 / 2.1 秒、応答期限と無通信期限だった。元の XML が未取得のため、Unity との完全名の共通集合・片側の名前・Unity 側上位 20 件は未照合。
- `NetworkFailure_…(IdleTimeout,False)` は .NET で 0.616 秒。HTTP は head の発見と再照会、manifest、payload の 4 論理要求。payload の部分送信後の 500 ms の無通信期限は意図した待ち。別例 `ClosedPort,False` の 2.116 秒は listener を閉じた port への接続失敗を含み、server 側の高速化の対象にならない。transport の自動再試行回数はコード上から固定できない。
- `EachQuery_ClosesItsConnectionFromTheClientSide` は 0.016 秒。最初は head 1 件、別 revision の照会は head と manifest の 2 件。製品は問い合わせ用の取得口を request ごとに作り、stream の破棄で接続を閉じる。20 秒 watchdog は失敗時の上限。各照会で server の EOF が必要。
- `Progress_CountsDeliveredContentBytesPerOrigin_FromZero(Http)` は 0.112 秒。初回は第一 site 4 件（head・再照会・manifest・payload）と第二 site 4 件（無い head・revision の所在確認・manifest・payload）、再取得は第一 site の head のみ。payload 不一致による fallback と 2 つの origin の進捗を比較する。明示的な時間待ちは置いていない。
- 現行 `LoopbackHttpServer` の受理は生成元の `SynchronizationContext` を引き継ぎ、`Serve` も応答を同じ経路で進めうる。ヘッダーは 1 byte ずつ非同期で読む。現行の `HttpFault` と server を抜き出した .NET 11 の試作で、キュー式コンテキスト上から TCP 1 接続で 3 要求を送った。現行処理は継続 4 回をキューから実行、受理ループを ThreadPool から開始した版は 0 回。両方で 3 応答、client 起点の EOF 1 件、server 起点の切断 0 件。現行 Assets の一時コピーで受理ループを ThreadPool に移し、site の解除とファイル読みを同期させた予備版でも 3 クラス 118 件を実行した。117 Passed、1 Failed。後始末エラーはこの回は出ず、別 run で現行にも出た応答期限の実時間下限（500 ms に対し 492 ms）が赤。試作は callback 境界の最終案を含まない。Unity 上での寄与と 300 秒の短縮幅は未計測。

### B の設計

1. listener を起動した後、`AcceptLoop` を ThreadPool から始め、受理、各接続の I/O と fault の継続をテスト起動元の同期コンテキストから外す。要求の解析、接続再利用の観測、応答の生成と fault の順序は維持する。既存 callback のキューと signal の働きを保つ。`Fault` が fixture の可変な `_release` を閉じ込める場合も扱う。
2. site の解除と、同期ファイル読み・callback の同期開始を同じ site 内で直列化する。解除は実行中の同期区間の後で完了し、site 参照を取得済みの遅延応答にも、新しい読み・callback を許さない。`OnRequest`、`Fault`、`BeforeChunk`、`OnClientClosed` の delegate の公開と呼び出しには同じ境界を適用する。callback が返す Task、socket I/O、fault の解除 signal の待機はロックの外で行う。`OriginFixture.Create` の静的な入口を保ち、`Dispose` は既存 server の登録から `site.Root` の親が自分の temp root と一致する site だけを解除し、削除する。非 HTTP の `Dispose` で listener は起動しない。手動解除済みの site を再度解除する操作は安全とする。
3. site の参照取得直後と、応答前の停止・部分送信の停止などから再開した時は、次の読み・callback・書き込みに進む前に解除状態を確かめる。解除を検出した応答は残りのヘッダーや body を送らず、接続を閉じる。閉じた事をその site の `ClientClosed` / `ServerClosed` に追加しない。解除前に開始済みの socket I/O は、その後に新しい書き込みを始める許可にはならない。登録中の同一 site では既存の応答と client 起点・server 起点の区別を保つ。site をまたぐ keep-alive は現行の HTTP 取得口では経路が確認できず、K2 の変更範囲から外す。
4. `#nullable enable`、`record` 不使用、`Task.Delay` / `Thread.Sleep` 不使用、asmdef・製品変更なし。fixture のスケジューリングと後始末で解決できない場合は Phase A に返す。pipe、HTTP の応答形式、製品の期限を変更して帳尻を合わせない。

## 5. テストとレビュー計画

### 比較 run と B の着手条件

C1 と C2 の比較 filter は次の 3 クラス。B の T1 は後述の別 filter を使う。

```text
^OneStarMaker\.Tests\.BuildContent\.Distribution\.(ContentAcquisitionTests|ContentHttpArtifactSourceTests|HttpContentOriginTests)\.
```

1. owner の凍結後、実装に関わらない別 session の検証側実行担当が、固定 base の clean な専用 checkout で限定 run を 1 回取る。Windows・Unity 6000.6.9f1・描画あり、他の Unity の無い枠で、`pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -WithGraphics -Filter '<比較 filter>' -OutputRoot '<新規出力先>'` を使う。Unity Hub の配置を使う host は `-UnityRoot` に各版のディレクトリが並ぶ root を渡す。凍結前には要求版と実行ファイルの版、既存 watcher 出力の XML と step の閲覧を確認した。今回の XML と完全名の一覧は実行後に固定する。標準の保存・引渡しが成立しない場合は原ファイルを保全し、B の着手条件を未成立とする。
2. C2 の基準側を満たす run で、対象 leaf の合計が 300 秒以上であることを確かめる。短縮の見込みは、同じ基準 XML から以下の 2 項の合計を秒で求める。
   - `ContentAcquisitionTests` の 15 メソッドで、完全名の末尾の引数だけが異なる `(Http)` と `(Directory)` の葉を 1 対 1 に対応させる。各組の `max(0, Http の duration − Directory の duration)` を足す。
   - `HttpContentOriginTests` では `NetworkFailure_IsAnOriginSideFailure_AndTheNextOriginStillDeliversTheSameTarget` の `ClosedPort`、`ResponseTimeout`、`IdleTimeout` の各 `False` / `True` を除外する。残る 21 件ごとに `max(0, leaf の duration − 前項の Directory 15 件の最大 duration)` を足す。
   - 丸め前の合計が 300 秒以上なら着手可。15 組または対象の 21 件を予定どおり照合できなければ着手を止める。これは基準だけで作る着手の目安で、短縮の合否は C1 の前後差で判断する。着手できない場合は内訳を program §8 に渡す。
3. 比較集合と着手判断を検証側から B へ渡す。レビュー収束後、判定 C は同じ Windows host、Unity 版・描画設定・filter、同等の cache 準備と他 Unity の無い枠を照合し、先取りした基準を再使用して候補 head を 1 回計測する。基準を再使用できない場合は候補の計測前に基準を取り直す。取り直しは下記の共通枠内とする。
4. 判定 C は invocation の step、XML、見張り summary、log、slot を保存する。判定の秒数は XML の leaf duration。runner 所要、slot、読込・開始待ち・XML root duration・終了と見張り完了は別に記録する。比較条件を両側の原証拠で確かめ、同条件の限定 run 1 組の結果として報告する。最終 head の全回帰の実測も別に記録する。

### 比較 run の再取得

再取得枠は基準の先取りから判定 C まで **1 組で 1 回**。成立しなかった片側だけから秒数を継ぎ足さない。候補の計測前に基準が不成立または再使用不可なら、基準だけを取り直してから初回の候補を取る。候補の計測後に不成立が分かった場合は base・候補を順に取り直す。取り直した基準も C2 と §2 の比較集合の条件を満たすことを確かめる。成功側を含め原結果を保存し、C2 を満たした同じ組だけを使う。再取得枠を使い切って比較が成立しなければ §2 の停止規則を適用する。

- 基盤不成立は `unityAtStart` 非空、欠落 step、強制終了、または事前に揃えた比較条件の不一致。通常の失敗 leaf と区別する。既知の終了 stall は Harness の停止規則に従う。
- 実時間下限のぶれは、自然終了した run の失敗が **下表の leaf だけで 1 件以上** あり、すべて指定 assertion の不足 **0 ms 超・16 ms 以下** に収まる場合だけ再取得できる。16 ms は再取得の上限であり、テストの期待値と C2 の合格条件は維持する。XML の失敗箇所・期待値・実測値を確認し、表に無い leaf の失敗、set-up / tear-down の失敗、指定外の assertion、compile error があれば対象外。この規則は C1/C2 の比較専用で、共通の再取得枠を使う。

以下の `D` は `OneStarMaker.Tests.BuildContent.Distribution`。

| 対象の完全名（`D` は上記の名前空間） | 再取得できる assertion |
|---|---|
| `D.HttpContentOriginTests.NetworkFailure_IsAnOriginSideFailure_AndTheNextOriginStillDeliversTheSameTarget(ResponseTimeout,False)` | `finishedAt >= 500 ms` |
| `D.HttpContentOriginTests.NetworkFailure_IsAnOriginSideFailure_AndTheNextOriginStillDeliversTheSameTarget(IdleTimeout,False)` | `finishedAt - firstBytesAt >= 500 ms` |
| `D.ContentHttpArtifactSourceTests.ResponseHeadersNeverCome_FailsWithTheResponseTimeoutAfterT` | `clock.Elapsed >= 400 ms` |
| `D.ContentHttpArtifactSourceTests.BodyStopsAfterTheFirstBytes_FailsWithTheIdleTimeoutAfterT` | `clock.Elapsed >= 400 ms` |

### Phase B の T1

起点 filter は比較の 3 クラスに、`OriginFixture.Dispose` を直接通るテストと、`ContentCacheFixture.Dispose` 経由で通るテストを含める。同じ watcher と描画条件で 1 run にまとめる。比較側の filter は上記のまま使う。

```text
^OneStarMaker\.Tests\.BuildContent\.Distribution\.(ContentAcquisitionTests|ContentHttpArtifactSourceTests|HttpContentOriginTests|ContentCacheConcurrencyTests|ContentOriginBlockingTests|ContentOriginGuardTests|IndexedContentOriginTests|ContentUnitAcquisitionTests|ContentUnitIndexSearchTests|ContentUnitLeasedAcquisitionTests|ContentUnitRecordCopyTests|ContentUnitRevisionArbitrationTests|ContentUnitSetAcquisitionTests|ContentCacheMaintenanceTests|ContentCachePlaceTests|ContentCacheRepairTests|ContentCacheRetentionTests|ContentCacheSweepTests|ContentSha256Tests|ContentSourceAdvisorTests)\.
```

### 検出力の確認

| 変更の届く経路 | 既存の観測 |
|---|---|
| 要求到着から正しい応答、転送の不一致と再取得 | `D.ContentAcquisitionTests.Progress_CountsDeliveredContentBytesPerOrigin_FromZero(Http)` の origin 別 bytes と最後の到着、`D.HttpContentOriginTests.EachQuery_ClosesItsConnectionFromTheClientSide` の Found と client 起点 EOF |
| 応答前の停止、無通信、切断、応答形式とステータス | `D.HttpContentOriginTests.NetworkFailure_IsAnOriginSideFailure_AndTheNextOriginStillDeliversTheSameTarget` の各 `False` 行の attempt・結果・staging。ResponseTimeout と IdleTimeout は理由と時間の下限を含む。各 `True` 行で次の origin への fallback を照合 |
| 部分送信と取消、ヘッダーなし、EOF の種別 | `D.ContentHttpArtifactSourceTests.ResponseBodyStalls_CallerCancellationStopsTheRead`、`D.ContentHttpArtifactSourceTests.BodyShorterThanContentLength_IsATransportFailureNotEndOfFile`、`D.ContentHttpArtifactSourceTests.OkWithoutContentLength_IsATransportFailure` の両行。クライアントが閉じた事は `D.HttpContentOriginTests.EachQuery_ClosesItsConnectionFromTheClientSide` で ServerClosed が空である事と合わせて見る |
| 解除と遅い継続の競合 | `D.ContentHttpArtifactSourceTests.ResponseHeadersNeverCome_FailsWithTheResponseTimeoutAfterT` が期限後に signal を解いて root を削除する。これは確率的な観測。解除後の `Respond` 復帰と次の SetUp の `_release` を旧 `Fault` が参照する競合は、offline 確認 A で決定的に点検する。 |

| 誤実装の言明 | 条件と名指しの test |
|---|---|
| P1 `IndexedContentOrigin.OwningStream.Dispose` で `_owner.Dispose()` だけを省く。内側の stream の破棄と失敗時の取得口の破棄は維持する | I3。 `D.HttpContentOriginTests.EachQuery_ClosesItsConnectionFromTheClientSide`。最初の head を EOF まで読み Found になった後、watchdog が client 起点の EOF の欠落を検出する。候補が所定の赤になれば成立。候補が緑の場合の手順は下記。 |
| P2 `HttpContentArtifactSource.ResponseStream.ReadAsync` の無通信期限成立時の例外生成箇所だけで `BodyIdleTimedOut` と異なる理由を返す。期待値の定数、取消と stream の後始末は同じ | I3。 `D.HttpContentOriginTests.NetworkFailure_IsAnOriginSideFailure_AndTheNextOriginStillDeliversTheSameTarget(IdleTimeout,False)` が無通信期限の理由の不一致で赤。 |

パッチは判定 C の担当が言明から一時 checkout に作り、名指し leaf のみを完全名のアンカー付き filter で 1 本ずつ流す。名指し leaf が XML にちょうど 1 件あり、所定の失敗位置と signature が一致し、runner が終了したことを確かめる。製品を誤らせた checkout は通常の判定 head・全回帰に使わない。S4 の既存 cache 用 patch は現在の変更が届く HTTP の待ちや接続所有を名指ししないため、直接観測を使う。

P1 が候補で緑の場合だけ、同じ誤り・名指し leaf・実行条件で固定 base にも 1 回当てる。base が所定の赤で候補が緑なら I3 不成立。両方が緑なら元から区別できない変異として記録し、既存の通常 EOF テストが両側で緑であることと、offline 確認 C の合格・負の対照の赤を追加で求める。base での実行不成立や想定外の赤は判定材料にせず、I3 未成立へ戻す。P2 は候補で所定の赤を必須とする。

- 起動上限は B の T1 最大 5、比較の base・候補各 1、比較の再取得最大 2 起動、候補の patch 2、P1 が緑の時だけ base の patch 1、全回帰 1 の計 **13**。差し戻し・再取得・P1 の追加が無ければ **6** 起動。
- 全回帰ゲートは空 filter の `-WithGraphics` を最終 head で 1 回。標準のゲートを用い、対象クラスと計時対象の全回帰での値を program §8 に渡す。限定 run の短縮量と分ける。
- 機械検査: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`。新しい恒久 test、実機・目視、高コスト証拠、判定 C の照合 script はなし。判定 C の担当が XML 原本を読み照合する。
- 主担当: A1 初稿 Claude（Anthropic）、A1 改稿 Codex（OpenAI）。Phase B 以降は未着手。実装の独立レビューは同一実装 head を読む別 session で行い、site の解除、遅延継続の打ち切り、同期区間を確認する。

### 後始末と接続記録の offline 確認

判定 C の別担当が、候補 head の支援コードの一時コピーを Windows/.NET の loopback で確認する。順序は signal で制御し、通常側の一時コピーに足す変更は停止・再開の hook に限る。元の候補との差分、負の対照の差分、対象 head、観測結果を原証拠として保存する。

- **A（I2、必須）。** 旧接続が site を引いた直後と、応答前または部分送信の停止後に解除される順序をそれぞれ作る。解除・fixture 状態の差し替えの後に再開し、新しいファイル読み・callback・応答 bytes・切断記録の追加が無く、client の読みが接続の終了を観測することを確認する。別 site の新しい接続では通常の応答が成立する。解除ガードを無効にした負の対照で、用意した順序により旧応答の開始や記録のどれかを検出して赤になることを必須とする。別に、ファイル読みと同期 callback の直前でそれぞれ signal を使って止め、別 thread から `Remove` と同じ site の lock に `Monitor.TryEnter(gate, 0)` を試して取得できないことを確かめる。読み・callback 側の lock を外した負の対照では取得できて赤になる。取得できた場合は同じ thread が解放し、停止用の signal を解いてから接続と `Remove` の完了を観測する。
- **B（I2、必須）。** listener を起動していない新しい process で非 HTTP の `OriginFixture` を生成し、temp root を削除する。破棄後も共有 listener が未生成であることを観測する。
- **C（P1 が両側で緑の場合の I3）。** 同一 site で client が閉じる接続と、既存 fault で server が閉じる接続を 1 本ずつ作る。client 起点だけが `ClientClosed` と `OnClientClosed` に現れ、server 起点は `ServerClosed` に現れることを確認する。server 起点を client 起点へ誤分類する負の対照は、同じ順序で赤を必須とする。

### 5.1 A2 の独立レビューと A3 の採否

- A2 アーキテクチャ・検証経路: Codex（OpenAI、主担当と別 session）。固定 base `055dd383c54abd4d1d1a3e55c20a6265f6c35411`、clean detached checkout、固定 A1 copy SHA-256 `17c80910ef7f21d561bfe9c42cdddc81d4c746e6ac0afa24dfb100db5a3f7682`。
- A2 目的: Codex（OpenAI、別 session、目的と利用者の原文のみ）。入力 SHA-256 `67b6cc5f27d15064af83d251424117ea14143c20d66751fb59545e15ddb60a52`。観点間の所見は各回答を出すまで隔離した。同系列の共通の盲点は残る。
- A3 統合担当: Codex（OpenAI）。比較条件を揃えた限定 run のペアと全回帰での別計時、静的 `Create` を保つ site 解除、遅延 callback と次の fixture の競合防止、keep-alive の site 別観測、P1/P2 の失敗位置の限定を採用。正規表現の逆斜線に関する指摘は、実文字列とマッチ結果の確認後に撤回された。
- 全回帰の反復計測は不採用。同条件の限定ペアで 300 秒の採否を判断し、通常ゲートの 1 回でも所要を取る。全回帰の回ごとのばらつきは未測定。Unity への追加フラグ、手動セットアップ、常設の計測基盤の追加は 0。
- 外部計画レビュー第 1 巡。対象 `3bcb7a4deb483c76fb08c71af437e945b7400e4f` の所見を採用した。計時集合は固定 base の選定規則に一本化し、基準の先取りと着手条件、条件付き再取得と回数、解除時の応答、T1 の利用者、I2 の決定的な確認、P1/P2 の読みを改稿した。site をまたぐ keep-alive は、現行の取得経路に必要性が確認できないため外した。並行処理の境界は実装の独立レビューでも確認する。 [第 1 巡の所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/360#pullrequestreview-6511570153)
- 外部計画レビュー第 2 巡は `147bb2bb3c158cda2a52bbc3e541935fbc684a93` を確認し、第 1 巡の全指摘は解消、新しい阻害なしと判定した。任意の改善 3 件も採用した。既知 4 leaf の失敗が複数でも、すべて指定範囲なら既存の再取得枠を使う。着手見込みの計算を測定前に固定し、読みと callback の直前に同じ lock が取得できないことを offline 確認 A で検証する。通常 6・最大 13 起動、C1 の 300 秒と C2 の全 leaf Passed は維持する。 [第 2 巡の所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/360#pullrequestreview-6511623336)
- 目的・利用者、配置、公開面、依存は同一。採用した修正は第 2 巡で示された選定・確認手順の明確化で、site の同期境界と A2 で見た条件を維持する。A2 の再レビューと第 3 巡は設けない。owner の条件付き凍結指示を §0 に記録した。

## 6. Phase B 実装結果

- 着手時の照合: 専用 worktree は clean。引継ぎ commit、Draft PR #360 の状態ブロック、§0 の凍結記録が一致した。別 session の検証側実行担当（Codex）から着手可と取得案内を受領し、B がローカルの原 XML、完全名一覧と固定ファイル 13 件の SHA-256 を照合した。
- 基準は固定 base の描画あり EditMode で 118 件すべて Passed、自然終了、再取得枠の消費 0。対象 59 件は 744.491702 秒。§5 の見込みは 15 組の 309.559480 秒と 21 件の 288.029921 秒を足した 597.589401 秒。両方とも着手基準の 300 秒を超えた。
- 実装担当は Codex。変更は `ContentOriginTestSupport.cs` のみ（追加 100 行、削除 36 行）。共有 listener の受理を ThreadPool に移し、site の解除と同期ファイル読み、callback と書き込みの開始を同じ site のロックで直列化した。解除を検出した接続は応答や切断記録を追加せずに閉じる。fixture の破棄時は該当する登録を削除してから一時 root を削除する。
- T1: implementation head `943676e63086156d16f8b401c22cb13f66933a40` で §5 の 20 クラスを Unity 6000.6.9f1 の描画あり EditMode で 1 回実行した。自然終了で runner と watcher が 0、`step.json` は passed / 0。XML は 20 クラス、539 件すべて Passed、failed / skipped / inconclusive は各 0。コンパイル成立。動作確認の対象はなし。
- 機械検査: `pwsh tools/docs-audit.ps1` はエラー 0、既存警告 6。`pwsh tools/contract-audit.ps1 -BaseRef 055dd383c54abd4d1d1a3e55c20a6265f6c35411` はエラー 0、警告 0。
- 未実施: 発見 C、独立レビュー、判定 C の基準と候補の比較、P1・P2 の誤実装 patch、offline 確認 A・B と条件付き C、証拠の監査、全回帰ゲート。

## 7. Phase C と全回帰ゲート

未実施

## 8. Phase C' 独立レビューと証拠の監査

未実施

## 9. Phase D

未実施
