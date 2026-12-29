# レビュー証拠と指摘記録

## 対象を固定する

Phase C と C' は同じ実装を評価する。レビュー開始時に次を固定する。

- implementation base commit SHA
- implementation head commit SHA
- implementation base から head までの完全 diff、stat、name-status
- 実行した機械検査、そのコマンド、結果。未実行ならその旨
- 実行した場合は、その head に対するテストの生ログと XML、コマンド、filter、対象集合
- evidence bundle の生成時刻と識別子または hash

テスト未実行でも、固定した diff と機械検査（と T1 の結果）だけで発見 C と独立レビューを開始してよい。その bundle では GO 判定も証拠の監査も開始しない。判定と証拠の監査に使う bundle には、判定必須テストの生ログと XML を含める。高コスト証拠は「高コスト証拠と最終証拠ラウンド」の順序で加える。

implementation head はレビュー対象の実装差分を固定する値であり、HANDOFF に C/C' の結果だけを追記した review-record commit とは分ける。次の担当が HEAD と照合する引き継ぐ commit との区別と票への書き方は [引継ぎ票](phases-and-handoff.md#引継ぎ票) に従う。staged diff や可変な作業ツリーだけを正本にしない。実装対象の diff が変わった場合は [判定後の head 変更](#判定後の-head-変更) に従う。

**固定の対象:** 発見 C の差し戻し入力に限り、完全な変更集合を収録した stage snapshot（reference と packageSha256）で固定できる。判定 C と C' は commit 固定を必須とし、C / C' 用 bundle は同一 commit から生成する。snapshot を使うレビューでは、送信元の可変な作業ツリーをレビュー入力にしない。

stage snapshot は、base commit の SHA、追跡済み・未追跡・削除・バイナリを含む完全な変更集合を表す `changes.patch`、変更後の全 file を収録する。送信側は実 index に触れず、一時 index（`GIT_INDEX_FILE`）へ `git add -A` した後に `git diff --cached --binary --no-color --no-renames <base SHA>` で `changes.patch` を作る。収録 file 集合は patch の追加・変更対象の全 file とし、削除は patch だけに現れる。具体的な手順は [Artifacts README の changes.patch](../../../../tools/Artifacts/README.md#レビュー用の変更集合changespatch) を正とする。review-record commit の規則は変わらない。

Phase A snapshot、Phase B result snapshot、evidence bundle、C' blind audit bundle は、それぞれ path / id、生成時刻、hash を manifest に記録する。独立レビューの入力は、実装の出口で固定した差分（発見 C と同じ commit）と T0・T1 の結果から作る。判定 C と証拠の監査の入力 bundle は、どちらかを開始する前に同じ snapshot と判定 evidence から生成する。最終証拠ラウンドでは、高コスト証拠を加えた bundle を同じ規則で生成し直す。発見 C の所見を独立レビューと証拠の監査に渡さず、安い XML だけを証拠の監査に渡さない。Phase B result へ発見 C の指摘を転載しない。

固定manifest・実際の取得案内と、tracked HANDOFFの公開要約を分ける。HANDOFFの全Phase欄には、既存の取得案内の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を公開可能な範囲で記録し、reference・期待packageSha256の実値、ローカルpath、内部catalog/receiptは転記しない。実値は下記の取得案内に残し、C' 用は所見から分離する。各snapshot・bundleの生成時刻と内容hashは固定manifestに保持し、取得package全体のpackageSha256と混同しない。空欄や生成済みだけを保存・引渡し済みと扱わない。

## 保存先とリモートへの配布

**Evidenceの保存・引渡しは、tracked HANDOFF / H1 CURRENTによる作業指示・run管理の選択とは別である。** 対応済みの同一PC・同一Windowsユーザーでは、通常レビューのEvidenceも既存Artifact Storageを使い、同一PC内の既定は `evidence stage`（R2・資格情報を使わないローカル固定）と `fetch` とする。Cloud・別hostの読み手、または端末喪失に備えてownerが指示した時は、同じartifactを `evidence promote` でR2へ昇格する。referenceとpackageSha256は変わらないので、取得案内は `locality` だけを `promoted` に更新する。昇格が応答不明で止まった場合は、同じartifactへの次の `fetch`・`evidence promote` か日次清掃が回復し、`ready` になればそのまま、`staged` に戻れば同じ `evidence promote` を再実行する。referenceとhashは変わらない。Cloud・別hostからの取得経路は後続（Artifact Storage program §4 C）で、成立するまでその読み手の作業はassistとする。H1未移行を旧保存方式の継続理由にしない。操作、明示入力、非秘密確認、事前承認の範囲と保持条件は [Artifacts README](../../../../tools/Artifacts/README.md) を正とする。

A3で `external-current-v1` を採用したtaskでは、Git外の固定recordを正本とし、`run` IDからpath/hash/時刻を機械表示する。Gitへの生成証拠追加と手転記hash台帳は使わない。H1は同一マシンの別worktreeまでを保証し、他マシン配布は成立済みと扱わない。Artifact Storageの利用を理由にCURRENT管理方式を暗黙移行しない。

上記の対応済み環境では、C / C' へ固定入力を引き渡す時点で、通常のtask開始、終了済みtaskなら再開を済ませ、採用する非秘密file集合を明示してstage（Cloud・別hostの読み手には上記のとおり昇格）する。blind入力と所見は分け、内部台帳や作業directory全体を無条件に送らない。C' 用 bundle に過去の bundle・所見を再帰的に詰め込まず、固定した実装差分と必須の生証拠を収録する。ローカルの生成先は原sourceであり、そこに残しただけでは保存・引渡し完了としない。

publishするfile集合を確定する時点で、Artifact Storageの保護名規則に当たるfile名を点検する。改名は送信担当が非秘密と確認したfile（テストfixtureの `Credentials.json` 等）に限り、元名・新名・内容hashの対応表を同じbundleに収録する。保護名規則そのものは変えない。

stage / publishが返すreferenceと独立した期待packageSha256、対象base / head、bundleの用途、所在task、取得手順、保持条件、引渡し先、`locality`（`local` / `promoted`）を小さな取得案内にする。referenceとpackageSha256の実値は取得案内に置き、tracked HANDOFF・PR本文・公開文書には取得案内の所在だけを書く。内部catalog / receiptを手転記して第二の台帳を作らない。取得案内は次の担当が利用でき、内容の公開可否に合った既存の引渡し先に残し、削除予定worktreeだけに置かない。新しい保存サービスや承認制度を前提にしない。C' には所見を含まない独立した案内を渡し、取得のためにPR本文や可変HANDOFF全文を読ませない。GitHubには公開可能な検証要約を残せばよく、内部台帳や機微なローカルpathの掲載を完了条件にしない。

取得側の別sessionで、案内のreferenceと独立した期待hashを使ってfetchし、検証済みのログ・XML・原画像等の必須内容を閲覧できることを確認する。`locality` が `local` の案内でも同じ確認を行う（Phase D を含む）。送信側の読戻し成功だけを次の担当への引渡し完了としない。作業中保持・task終了から30日というStorageの保持条件に従い、継続利用はREADMEのresume / useを使う。古いPRリンクやGETだけを保持延長の根拠にしない。

別host / Cloudや外部のレビュー担当への配布は、到達性・権限・取得と閲覧が成立した範囲だけを確認済みとする。未対応・承認拒否・保存/取得失敗の場合は元証拠を保持し、理由、未完了の引渡し、次の担当を記録する。Git配布、Release asset、CI artifact、別checkoutへの移管へ自動で退避せず、公開範囲の拡大や拒否の迂回をしない。既存証拠の一括移動・削除やGit履歴の書き換えを、この方針だけを根拠に実行しない。

## 操作・目視証拠の受け渡し

判定 C の GO 判定前と、その証拠を入力にする証拠の監査の開始前に、凍結済み最低条件と証拠を対応付け、必須の操作・目視証拠が収録され、受け渡し先で読めることを確認する。高コスト証拠も検証の工程で取るので、その収録・閲覧も証拠の監査の開始前に確認する。独立レビューは判定の証拠を入力にしないので、この確認を待たない。これは証拠の存在・対象版・形式の確認であり、監査所見の先回りではない。発見 C の開始を妨げず、判定 C が必要な証拠を取得する責任も変えない。高コスト証拠を除く凍結済みの操作・実行時・目視の条件の証拠が GO 候補 head で揃わないうちは、判定必須テストが全て通っていても判定 C を完了と記録しない。`判定 C 未完了` とし、欠けている条件・担当・次の手順を引継ぎ票に書き、証拠の監査用の bundle を作らず証拠の監査を起動しない。「未確認」と書き添えて完了にすることも、これに含める。凍結時に合意した証拠形式は [検証経路の成立](phases-and-handoff.md#検証経路の成立) に従う。

人間の観察も、対象版・場面・観察者・結果を持つ独立した観察記録として保存する。本人の「明白な seam は見えない」等の一次判断を含む原記録を blind bundle に入れ、Phase C の解釈・所見・結論は除く。可変 HANDOFF の「確認済み」だけに依存しない。監査担当は証拠の不足・矛盾を指摘できるが、凍結時に合意していない撮影や全件目視を自動的に追加しない。

証拠不足は、観測そのものの欠落と、既存証拠の収録・転送不備を分ける。後者なら先に元証拠から再梱包し、ゲーム操作や人間の目視をやり直させない。再観測が必要なら、欠けている凍結条件、既存証拠では足りない理由、追加取得する範囲を示す。対象実装の変更による再検証は既存の head 固定規則に従う。

hash 付き bundle を別 worktree / 環境へ渡す場合は、送信元だけでなく受け渡し経路を通したコピーで展開・hash・必須ファイルの閲覧を確認する。Git の改行変換や LFS pointer を内容ファイルと取り違えない。再梱包で変わった bundle の id / hash は更新し、旧 id / hash との対応と payload 同一性の検証結果を残す。implementation head は変わっておらず、payload の同一性が確認できた転送修正は、既存の判定結論を無効にせず、Unity 回帰の再実行理由にしない。内容の同一性を確認できない変更や証拠追加にはこの扱いを適用しない。

## Phase D の保存・引渡し確認

Phase Dでは、判定入力、最終のレビュー所見、削除前HANDOFFの必要部分など、採用したEvidenceに未保存分がないことと、取得案内の引渡しを確認する。同一bundleのpublish・取得・閲覧が確認済みなら、その結果を使い、Phase Dのためだけに再publish・再取得・Unity再テストを要求しない。未保存分や転送不備だけを既存経路で解消し、blind入力と所見の分離は維持する。

あわせて、非仮想化のpwshで `pwsh tools/artifacts.ps1 evidence schedule status --profile osm --config <v2-config>` を実行し、Evidenceの日次清掃jobが `passed` を返すことを確認する（仮想化されたhostの担当は非仮想化の担当へ依頼する。未登録や `scheduler-identity-mismatch` など `passed` 以外なら、確認した担当が[Artifacts README](../../../../tools/Artifacts/README.md#自動清掃)「自動清掃」の切替の手順で原因を分け、手順が許す時だけ直して `passed` と今回のrunを確かめる。ownerへ返さないが、手順が許さない失敗を切替で押し通さず、復旧しなければ未復旧と報告する）。

保存・引渡し確認後に恒久知見をharvestし、HANDOFFを削除する。task全体の完了/打切りは、人間の決定を処理する既存の通常最終手順で `workflow-task.ps1 end` に記録する。`completed` や配送待ち0は終了イベントの状態であり、Evidence一式の保存済み証明ではない。これは担当者の完了確認であり、Workflow / Storageに証拠網羅性を自動検査する機能があるという意味ではない。

終了済みtaskで未保存Evidenceの保存・利用を再開する場合は、statusを確認して通常のresumeを先に完了する。終了イベントの配送再試行だけなら同じDecision / 内容を使い、再開や新しい終了に読み替えない。詳しい状態と回復手順は [Workflow README](../../../../tools/Workflow/README.md) に従う。

原source、利用者/Harnessのcopy、worktreeはStorageの自動清掃対象ではない。保存・引渡しの確認後も、未保存の変更、他task・他sessionの利用、所有者を確認し、依頼された自分の作業領域だけを後始末する。保存・引渡しが未完了なら元証拠を残し、「実装／マージ済み、Evidence引渡し・後始末は未完了」と区別して報告する。worktreeの保全だけをPhase D・後始末完了に読み替えない。

## Phase C の入力

- 凍結した Phase A snapshot
- Phase B の実装結果と未実行事項
- 固定した evidence bundle

Phase C は構造、進める最低条件とその詳細である受け入れ条件、失敗経路、テスト結果を確認する。スライスの終了可否は進める最低条件で判定する。finding は次の二つに分類して HANDOFF の Phase C 欄へ書く。

- **現在の問いを阻害する欠陥:** 凍結済みの進める最低条件、受け入れ条件、または常時契約への違反を示し、違反する条件または契約を記録できるもの。
- **後続スライスの入力:** 上記の違反根拠を持たない新しい不確実性。重要度にかかわらず現スライスの実装や受け入れ条件を自動拡張しない。

A3 後に後者を現スライスへ取り込むには、人間が例外として明示承認し、置き換える既存条件または期限・検証予算を指定したうえで Phase A を新しい revision として再開する。

発見 C の欠陥は [新しい事実の分類](phases-and-handoff.md#新しい事実の分類) で修正先を決める。B 適応なら Phase A を再開せずに修正へ戻し、その時点では判定 C / C' を起動しない。修正後の GO 候補 head で判定必須検証と C/C' を行う規則は変わらない。診断項目の追加も、凍結済み条件・常時契約への違反根拠がなければ後続へ送り、成功経路が動くことだけで失敗経路の欠陥を先送りしない。

## Phase C' の blind audit bundle

独立レビューへ渡す入力は発見 C と同じ固定差分から、証拠の監査へ渡す入力は判定 C の入力から生成する。どちらにも次を含めない。

- 発見 C と判定 C の結論、指摘、要約
- root や他モデルが挙げた疑念候補
- facade、旧 identifier、factory test gap のような探索先の例示
- Phase C 後に追加された誘導的な説明
- Phase B result へ転載した発見 C の所見
- 発見 C・判定 C の指摘に対する決定記録

C' は PR の会話を継承しない新規 session とし、固定された blind 入力だけを読む。独立レビュー（検証の前）は凍結した Phase A snapshot、所見を含まない Phase B の実装結果、完全 diff と T0・T1 の結果、下記の C' 用決定記録だけを読む。証拠の監査（検証の後）はそれに判定 C と同じ evidence bundle を加える（[phase-c-prime.md](phase-c-prime.md)）。同じテストの再実行は必須にしない。判定 C と証拠の監査の所見は、監査の完了後に人間または Phase D 担当が初めて突き合わせる。突き合わせは Phase D の前（[全回帰ゲート](flow.md#全回帰ゲート) を流すなら、その前）に済ませる。

検証の後に implementation head または対象 diff が変わった場合は [判定後の head 変更](#判定後の-head-変更) に従う。

### C' 用決定記録

2 巡目以降の C' には、C' 自身の前巡の指摘に対する決定（結論と理由）だけを、[決定記録](phases-and-handoff.md#決定記録) の版を明示して渡す。発見 C・判定 C の所見との重なり、推論、疑念候補は書かない。C' は、決定が不変条件を破ること、または凍結条件の意味・合否を変えていることを示せる場合に限り、決定への異議を blocker にできる。

### 巡ごとの範囲

- C' の 1 巡目は全体を初見で監査する。
- 2 巡目以降は、前巡の C' 指摘の解消と、前巡の head から新 head への修正差分・その影響経路を中心に監査する。差分の外でも、[blocker の基準](phases-and-handoff.md#blocker-の基準) を満たす違反根拠を示せる指摘は blocker にできる。
- 証拠の監査は、生証拠の全体と、独立レビューが見た head 以降の差分を見る。

## 機械検査と意味レビュー

決定的な検査は1回だけ実行し、モデルごとに再探索させない。ただし単純 grep が意味判定を必要とする場合、その結果は failure ではなく review flag とする。

- 明確な hard gate の例: 編集した Unity `.cs` の `#nullable enable`、Unity 側の `record`、テスト内の `Task.Delay` / `Thread.Sleep`
- 意味判定が必要な flag の例: 破棄されうる `UnityEngine.Object` に対する偽 null パターン、公開 API に露出したログ実装型

GUID、asmdef、保護 YAML などの検査は、変更種類と過去の実害に応じて実行する。全スライスへ無条件に増やさない。

## CI の結果を判定 C に使う

対象は、計画が出所を「CI の群で可」とした、結果が決定的な offline .NET の検査だけである。時間の測定、実機、Unity、patch の run には使わない。CI は実装担当から独立した実行なので判定の証拠にできるが、記録には CI の run と書き、手元の実行と書かない。

**採る単位。** 計画が独立に扱えるとした群ごとに決める。1 つの単位は、1 つの run の 1 つの attempt の中で揃っていなければならず、別の run の成功を寄せ集めない。ある単位が条件を満たさなくても、独立な他の単位は使ってよい。計画に単位の記入が無ければ、必要な群の全部を 1 つの単位とする。

**採る条件。** 判定の担当が原本から全部を確かめる。1 つでも確かめられなければ、その単位には使わない。検証の後に head が変わった時も、CI の結果を使い続けてよいかは、この条件を新しい head に当てて決める。

1. **実行元。** この repository の、その PR の、計画が許した workflow の run である（固定した旧版は、下の項のとおり）。run・attempt・job の ID、PR の head、実際に checkout した commit（ログの `HEAD is now at`。PR では仮マージで、両親も見る）を書く。必要な job の検査の step が実際に走り、成功で終わっている。省略・取消・失敗を許した緑は使わない。その PR が workflow か検査の起動を変えていれば、変更後も計画の検査が同じコマンドで走る事を差分で確かめる。
2. **入力。** 実際に checkout した commit と判定対象の head の差を、CI の選別と同じ関数に渡し、その project が選ばれない事を見る（下の例。判定対象の head の clean な checkout で流す）。「同じ入力の run」も、この関数で選ばれない事で決める。選ばれるか、例外で止まれば使わない。checkout した commit が手元に無ければ、先に取る。例の `Invoke-ScopeGit` を素の `git diff` に替えない。替えると、commit が無くて失敗した時に、差が 0 件と同じ結果になる。`--no-renames` も外さない。外すと、入力の directory へ移された file の移動元か移動先が一覧から落ちる。
3. **集合。** 必須の ID を、判定対象の head から、CI のログを見ずに出す（SceneKernel は build して `--group <群> --list`。検査は流れない。`--list` の無い project は検査の定義から）。ログの `PASS` の行と集合で比べ、欠け・余分・重複が無く、失敗・未完走が 0、合計の行（`TOTAL` か `… passed, … failed, … executed`）が件数と合う。件数だけの一致は証拠にしない。
4. **出力。** 計画が合否のほかに要る出力（状態の数・遷移の数・hash 等）を書いていれば、ID ごとにその値も見る。`PASS` の一致で代えない。ログに値が無ければ、その単位には使わない。他の条件を満たす run で、値が在って計画と違えば、証拠の不足ではなく受け入れ条件の不成立として扱い、手元で流し直して消さない。
5. **同居。** 同じ process で流す事に意味が在る組の全 ID が、検査の program の 1 回の起動（1 つの process）に入っている。同じ job に在るだけでは足りない。workflow の定義（step が program を何回起動するか）と、ログ（組の全 ID が、同じ起動の出力と 1 つの合計の行の間に在る）で確かめる。組は対象の版から毎回確かめる（例: `gen-sync` は `explore:chain_plain` の結果を使う）。別の job か別の起動に割れているか、見分けられなければ、その組を含む単位の全部に使わず、手元では、計画が群ごとに流すと書いていても、組を 1 つの process で流す（SceneKernel は `--only` を並べる）。残りの ID は別に流してよい。組の費用は、組を含む単位のどちらにも数える。引数なしの通し実行そのものが必須なら、群に分けた CI では代えられない。
6. **環境。** ログの image の名前が計画と同じで、版が計画に書いた版以降である。OS・arch、`setup-dotnet` の指定、効く `global.json`、実行コマンドが、計画が指した workflow の定義と同じである。build に使われた SDK や runtime の版は、導入済みの版の一覧から推測せず、分からなければ「不明」と書く。版そのものが条件の検査では、不明なら使わない。

```powershell
. ./tools/offline-test-scope.ps1
$paths = @(Split-GitRecords (Invoke-ScopeGit $PWD @('diff', '--no-renames', '--name-only', '--no-ext-diff', '-z', '<checkout した commit>', '<判定対象の head>', '--')))
(Get-OfflineSelection $PWD (Get-OfflineInventory $PWD <判定対象の head>) @{ Paths = $paths; Reason = '' }).Reasons
```

**同じ検査の run がいくつも在る時。** 採る直前の時刻（UTC）を書き、その PR の、同じ入力の run と attempt を全部並べる。待機中で checkout のログがまだ無い物など、入力を確かめられない run も、同じ入力として並べる。失敗した job だけを再実行した run は、前の attempt の失敗も並べる。条件を満たす物が複数なら、その単位の最後の job が最も早く終わった物を採る。

- 同じ単位・同じ入力の失敗・中断・取消、手で始めた再実行の途中、記録が見られず追えない attempt が在れば、その単位は保留する（走っていて入力がまだ分からないだけの run は、次の項）。古い成功で消さない。解くには、原因を説明でき、それが検査の対象と入力の外に在ると示すか、直した後の版の結果を採る。もう一度流して通っただけでは解かず、手元で流した成功でも代えない。原因を調べる実行は、費用の表に従って流してよいが、その成功は証拠にしない。再実行の途中の保留は、それが終わり、並べた attempt に失敗・中断・取消が無ければ解ける。調べても原因を示せなければ、分かった事と直す案を付けて Phase A へ返す。保留の単位が在る間は、判定 C を確定しない。
- 採る時に、入力が同じと確かめた自動の run が待っているか走っているだけなら、待たずに進む。その run は成功に数えず、run・job の ID と、終わりを見る担当（証拠の監査の担当は除く）を書く。入力を確かめられない run が在れば、確かめられるまで判定 C を確定しない。入力が違うと分かれば一覧から外す。終わっても確かめられなければ、上の保留を解く条件で扱う。
- 判定 C の確定、証拠の監査の開始、全回帰ゲートの開始（流す時）、マージの判断の直前に、増えた run も含めて見直す。後の run が落ちたら、その単位の採用を止め、判定と監査を保留に戻す。
- **全回帰ゲートの開始（流す時）とマージの判断は、並べた run が全部終わり、落ちた物が解けるまで進めない。** ゲートの後に始まった run も含む。

**保存。** job のログは 90 日で消える。使う job の生のログ、run と job の一覧、必須 ID の一覧と出し方、照合の結果と時刻を、判定の evidence bundle に入れる。URL だけでは足りない。証拠の監査には、所見を除いた同じ原本を渡す。監査の担当は自分で条件を当て、満たさない条件を示して、その単位の実行を求められる（保留の単位は、先に保留を解く）。保存だけが漏れたら、先に原本を取り直す。取り直せない時に手元で流すのは、その単位だけである。

```powershell
gh api --allow-escape-sequences "repos/<owner>/<repo>/actions/jobs/<job id>/logs" > <群>.log
```

`--allow-escape-sequences` が無いと、`gh` は空の file を残して失敗する。`gh run view --log` を並列に流すと、共有の cache が壊れて一部が空になる。取った後に、行数と合計の行が在る事を見る。

**固定した旧版との比較。** 版ごとに、独立の担当か条件を満たす CI の原本を探し、足りない版だけを流す。CI は、その版を checkout した run を見て、上の条件の「判定対象の head」をその版と読み替える。途中の commit に CI が在るとは限らない。版ごとの出所・コマンド・比べる項目は計画に書く。比較の計算は判定の担当が原本からやり直す。実装担当の出力しか無い版は、足りない版として扱う。揃った原本どうしで、計画の比べる項目が違えば、受け入れ条件の不成立として扱い、流し直して消さない。

## 発見 C と判定 C

Phase C は欠陥発見と最終判定を分ける。検証範囲の縮小ではなく、重い検証を実施するタイミングをずらす。BS3 の実績は、全 EditMode を毎回走らせた記録でも、毎回 8 filter の記録でもない。関連 filter と重い統合検証を、複数の Unity 起動で繰り返していた。

- **発見 C:** 固定した実装差分の構造・契約・失敗経路を先行し、確認可能な指摘を凍結済み範囲でまとめる。テスト未実行の証拠で開始してよいが、GO 判定は行わない。差し戻し中のテストは、修正と影響範囲の確認に必要なものを `-Filter` 等で選び、対象・理由・結果・未確認範囲を記録する。Phase A の起点 filter を使うが、凍結済み条件または常時契約の確認に必要なら根拠付きで変更してよい。受け入れ条件の追加とは区別する。PlayMode 統合や Player 検証も、当該欠陥の再現・修正確認に必要な場合は理由と範囲を記録して限定実行できる。通常は最終判定時にまとめる。
- **判定 C:** 未解決の blocker がなくなった GO 候補 head で判定必須テスト（受け入れ条件の表の test の限定 run、A3 で凍結した誤った実装の patch の run、実機の証拠）を実行する。全 EditMode 回帰は判定必須に含めない（[全回帰ゲート](flow.md#全回帰ゲート)）。同じ platform / graphics 条件でまとめられるテストは 1 プロセスに集約する。プロセス分離自体が検証条件なら維持する。XML の実行テスト名と件数で、必要な集合が収録されたことを確認する。namespace filter は全件性を保証しない。高コスト証拠を除く凍結済みの操作・実行時・目視の条件の証拠が GO 候補 head で揃うまでは、判定 C を完了と記録しない（[操作・目視証拠の受け渡し](#操作目視証拠の受け渡し)）。
- **C':** 独立レビューは発見 C と同じ head の snapshot と完全 diff を、証拠の監査は判定 C と同じ head の生結果と機械検査を評価する（[phase-c-prime.md](phase-c-prime.md)）。発見 C と判定 C の所見・誘導情報は渡さない。同じテストの再実行は必須にしない。

BS4 にも同じ順序を適用する。Player の target、stripping、IL2CPP/AOT の必須範囲は Phase A で固定し、最終候補で bootstrap → 登録 → 論理初回 Scene → 代表 content → 終了を確認する。検証した Player / content と実装 head の対応を記録する。Editor 成功を Player 成功の代用にせず、必須 Player 検証未実行を GO にしない。

使ってはいけない implicit な読み替え:

- 狭い filter の成功を全体成功にする（判定 C の GO を全回帰ゲートの通過と読む事を含む）。
- 最後の小修正を、再利用の点検（[限定 run と patch の run の再利用](flow.md#限定-run-と-patch-の-run-の再利用)）を当てずに古い XML で通す。
- 発見 C の指摘を C' に渡す。Phase B result への転載も含む。
- Player 固有の問題を fake だけで直ったとする。
- 構造レビューを飛ばして先に長い Unity を起動する。
- 差し戻しが決まったあとに最終判定用の検証一式を実行する。

### 判定後の head 変更

検証の後にレビュー対象の implementation head または対象 diff が変わった場合、どの証拠を使い、どの範囲を取り直すかは [取り直し](flow.md#取り直しと既知の失敗の受容) に従って判断担当が決め、範囲と理由を記録する。判定 C の限定 run と誤った実装の patch の run は [限定 run と patch の run の再利用](flow.md#限定-run-と-patch-の-run-の再利用) の点検で決め、その表（元の head、新しい head、patch ごとの扱いと理由）で記録する。それ以外の証拠（実機、高コスト証拠）は、変更が届かないと説明できなければ新 head の合格証拠に流用しない。全回帰は判定 C の証拠ではないので取り直しの範囲に入らない。修正とレビューへ戻り、[最終 head の成立](flow.md#取り直しと既知の失敗の受容) を満たしてからマージする。計画に [全回帰ゲート](flow.md#全回帰ゲート) が在れば、その head で 1 回通し、修正 commit ごとには流さない。発見 C の差し戻しだけでは C' を起動しない。HANDOFF へレビュー結果だけを追記した review-record commit は implementation head を更新せず、再実行条件にしない。

## 高コスト証拠と最終証拠ラウンド

A1 で、判定に必要な証拠のうち不可逆・高コストのもの（実 R2 等の実操作、Player Build、人間の観察等）を **高コスト証拠** に分類し、取得手順と、実装から独立した期待値を書いて A3 で凍結する。期待値は可能な限り機械で照合できる形にし、機械向けの期待値 file の置き場所は [判定 C の照合 script](#判定-c-の照合-script) に従う。

高コスト証拠を分類したスライスも [工程](flow.md#工程) の順で進める。独立レビューが検証の前に済んでいるので、暫定 C' は置かない。

1. レビューの阻害指摘が無くなった GO 候補 head で、判定 C が判定必須テストと高コスト証拠を 1 回取る。
2. **最終証拠ラウンド:** 判定 C は高コスト証拠を加えた固定 bundle で判定する。証拠の監査用には完全 diff、生証拠、凍結した手順、独立した期待値を含む固定 blind bundle を作る。
3. 判定 C と証拠の監査の両方が揃うまで GO にしない。

高コスト証拠で欠陥が出たら通常の差し戻しに戻る。高コスト証拠でしか再現しない欠陥の確認は、発見 C の限定実行と同じく理由と範囲を記録して行える。

## 判定 C の照合 script

判定 C が原記録（ログ、receipt 等）を script で照合する場合、実行できない担当にその script を書かせない。実装担当（Phase B）は書かない。方式は A1 で次のどちらかに決め、A3 で凍結する。

- **判定 C の offline 実行:** 判定 C の担当が script を書き、原記録の複製に対して自分の環境で実行する。資格情報・本番設定・通信へのアクセスが遮断され、偽 transport を注入できる環境に限る。
- **A3 凍結 script:** 判定 C の担当が上記の環境で script を書いて実行できない場合、A1 で script を書き、A2 でレビューし、A3 で凍結する。判定 C は凍結済み script を実行する。原記録の出力形に合わせる適応（field 名等）は根拠付きの差分として記録して判定 C が承認し、凍結した合成 fixture を再実行してから原記録へ適用する。

照合 script の実行は、どちらの方式でも、実行担当が代行する場合も、資格情報・本番設定・通信へ届かない環境に限る。成立しない環境では script を実行せず、未実行として記録して人間に返す。どちらの方式でも、原記録へ適用する前に、A3 で期待値を凍結した合成 fixture で一度通す。判断担当が実行できない場合の実行は [実行担当と判断担当](phases-and-handoff.md#実行担当と判断担当) に従う。

**置き場所:** 判定 C が使う機械向けの期待値（key 一覧、baseline、合成 fixture とその期待出力等）と照合 script の本体は、どちらの方式でも Artifact Storage に置き、git に入れない。commit せず、push もしない。A3 時点に存在する機械向けの期待値・合成 fixture・script は、方式を問わず Phase A snapshot に収録して A3 で凍結し、これを正本にする（凍結の前の [照合の試行](phase-a.md) が書いた script・合成の record・期待値は除く）。**A3 凍結 script** 方式では A2 入力版の時点から同じものを Phase A snapshot に入れ、A2 はそれも読む。通常 A2 の HANDOFF copy と base の固定に snapshot は必須でない。A3 より後に生まれるもの（**判定 C の offline 実行** 方式の script）は判定 evidence bundle に置き、凍結済みの Phase A snapshot には追記しない。HANDOFF には方式と、人間が判断する導出の規則（どの入力から、どの規則で期待値を導いたか）だけを文章で書く。file の一覧と内容 hash は snapshot / bundle の manifest が持つ。repo のテストは、スライスで凍結した期待値 file に依存させない。期待値の照合は判定 C の実行であり、恒久的なテストが必要なら実装から導ける fixture を別に作る。この恒久 fixture は repo に置いてよく、この節の対象ではない。Phase A snapshot の使い方と Phase A の固定と commit 点は [Phase A の commit と snapshot](phases-and-handoff.md#phase-a-の-commit-と-snapshot) に従う。

## findings ledger

Unity の serialized enum 値や content 登録方式など、数字・宣言だけでは意味を確定できない指摘は、対象バージョンの定義・実際の参照経路・必要なら限定観測を照合してから blocker とする。未確認の推測は確認待ちとして扱い、ユーザーへ修正作業を返す根拠にしない。

レビュー価値を時間や token だけで評価しない。各指摘に次を記録する。

- severity
- category: machine / obvious / semantic
- unique または他レビューとの duplicate
- accepted / rejected / false positive
- 発見した Phase、担当、モデル
- 根拠となるファイル・行・契約
- bucket: 現在の問いを阻害する欠陥 / 後続スライスの入力。前者は違反する凍結済み条件または常時契約
- 修正 commit、または不採用理由

外部レビューは一つの依頼へ論点を詰め込まず、観点を限定して findings-first で出力させる。モデル可用性や quota は重い本依頼の前に小さい probe で確認し、空振りを同じ重さで反復しない。
