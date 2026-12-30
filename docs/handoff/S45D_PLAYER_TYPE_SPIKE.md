# S4-5d の先行スパイク — ビルド記録で資産の互換性をどこまで判定できるか

## 0. メタデータ

- type: `research`
- status: `A`（A3 統合案、revision 1、外部計画レビュー待ち）
- task: `s4-5d-type-spike`
- branch: `codex/s4-5d-player-type-spike`
- implementation base commit: `18536b4304d329718b9bc822bcd28c21c954a04c`
- implementation head commit: `未固定`
- A3 凍結記録: `未凍結`
- risk: `normal`（使い捨ての実験。製品側の高リスク変更は S4-5d 本体で扱う）
- owner: root（依頼者）
- created: 2026-12-30
- expires: 2027-02-28、または S4-5d 本体の A0 への引渡し時
- harvest to: [Play Content Resolution program §8 の S4-5d](PLAY_CONTENT_RESOLUTION_PROGRAM.md) と [Content Directory の実測](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)
- Phase A snapshot、実験準備の結果、測定 evidence: `未生成`。固定版と観測の引渡し先は同一 PC の実行担当・記録確認担当・S4-5d 本体の A0。通常の tracked HANDOFF を使う。
- 引継ぎ票: 次は外部計画レビュー担当。Draft PR の固定 head と本書を照合し、§2 の判定境界、§3 の分離、§4–5 の取得経路を確認する。A3 主担当は所見を反映し、owner の対象 revision の承認を記録してから実験準備の担当へ渡す。

## 1. 目的と対象外

- 目的: Windows Player に後から渡す資産について、型の欠落、コードストリッピング、シリアライズ差をビルド記録からどこまで区別できるかを同一条件の対照で測り、登録前に判定できる範囲を S4-5d 本体へ渡す。
- 利用者: 別にビルドした Windows Player と資産を組み合わせ、登録前に使えるか知りたいゲーム開発者、および判定の根拠を組み立てる OSM 開発者。
- 対象外: 製品の互換判定、既存形式の扱い、起動や登録の変更、新しい署名や digest 方式、ストリッピングの製品設定変更、描画や shader、別 OS/PC、Player への単位 base 上書きの製品経路。
- 現況:
  - `develop` は S4-5c（PR #388）のマージまで進んでいる。S4-5a は完了済み。S5-d2（PR #383）で Editor 側の `PlayerCompatibility` と `PlayerOverlayLaunch` を Framework に移設済み。公開中の PR の変更パスを照合し、同じ program を触る #276 は S4-4d の保留を扱う。スパイクで既存の製品ファイルを編集しない。上位計画 §8 が定める U10 拡張承認の対象外は現行 Windows 範囲の測定と上書きの合成入力まで。
  - `PlayerCompatibilityRecord` は選択した Player の識別子とソース側の入力指紋を持つ。`PlayerOverlayLaunch` が host の入力と照合する。`PlayerBuildReportVerifier` は主に packed assets と出力ファイルを確認し、`UnityContentDirectoryAdapter.BuildWithUnity` は report の成否と要約を返す。`previousBuildReportDirectories` に content の出力を渡す経路がある。これらは exe に残った各 managed 型や、外部資産のシリアライズ形の対照表を生成していない。
  - S4-2 は `ScriptsOnlyCache.yaml` の `usedScripts` で base と上書きの型集合の差を読めた。同じ型の field の型変更では process は正常終了し、対象値が 0 になった。Unity の公開 API `BuildReport.strippingInfo` は native engine module の情報を示す。managed 型ごとの保持情報の取得は今回の測定項目。[Unity StrippingInfo](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Build.Reporting.StrippingInfo.html)
- UC ごとの入力:

| 操作 | 人が選ぶもの・時点 | 機械が決めるもの | 入力が必要な理由 |
|---|---|---|---|
| 検証を起動する | 実行担当が測定用 checkout と空の出力先を指定 | driver が固定した Unity 版、fixture、構成、順序、対応する記録、ケースごとの終了を採る | 実験の checkout と記録を普段の作業から隔離するため |
| S4-5d 本体の判定範囲を組み立てる | OSM 開発者が実測で判定できた軸を参照 | 実験の結果に各軸の根拠、判定不能になった箇所を残す | 本体で保証する範囲と追加記録の要否を決めるため |

## 2. 意思決定と受け入れ境界

- 問い: 同じ Windows x64 IL2CPP Player に別 build の content を渡すとき、既存 build 記録だけで、互換・型欠落・stripping・同名型のシリアライズ差を、登録前に根拠付きで区別できるか。
- I1（対応の誤りを防ぐ）: 別 build の記録、古い `LastBuild`、base の集合を、選んだ exe や当該 content の観測として採用しない。`BuildReport.GetLatestReport` は次の build で内容が変わり得る。`previousBuildReportDirectories` は linker への入力なので、保持結果の代用にしない。調査範囲は build API の直後から各試行の出力と比較まで。`Library/BuildHistory` 上の実ファイルの対応付けは未確認。
- I2（結果の混同を防ぐ）: 型が見えたことだけで値が残ったと判定しない。型を見つけられない時、最初からコンパイルされていない場合と linker 後に消えた場合を独立に確認できる証拠なしに分けない。`PlayerBuildReportVerifier` の packed asset 検査、Editor の project fingerprint、Player の正常 exit は単独では証拠にならない。型の実体・値の観測は fixture の load と記録まで。製品の初回・後からの登録での扱いは本体へ渡す。
- I3（判定の入力を固定する）: 判定対象のケース名、fixture のソース差、対照用の linker と Player の観測は、既存記録だけで行う一次識別を固定した後に開示する。`BuildReport` の出力 path・fixture 名・build 時刻や `usedScripts` の意図が分かる probe 型名で結果が漏れることがある。生記録から出所を追える状態で、それらを中立な対応 ID に置換した一次識別用の写しを作る。探す対象は Player と content の各ペア。意味をずらさず伏せられない記録は露出項目を記録し、その軸の一次識別を判定不能とする。
- E1: 既存記録だけで見分けられる軸と、追加の採取が要る軸を、固定した対照・生記録・不足項目とともに再読できる。判定不能も結果として残す。

| ID | 固定する対照 | 独立に確かめること |
|---|---|---|
| AC1（I1、I3、E1） | 各 build の記録を次の build 前に保存する。一次識別用の写しに、別ペアの記録を関連付けた対照を含める | build ID、対象 exe の成果物組、content の識別子と digest を関連付ける。別ペアの記録は比較に入る前に拒否する。`BuildHistory` は一意に対応したものを使う。既存記録から出した分類と根拠を固定してから対照を開示する |
| AC2（I2、E1） | 同じ exe・同じ型と field で値だけが異なる 2 つの content（既定値と異なる `17` と `29`） | それぞれの process で期待の値が復元される。フィールドの復元を型名や digest から推定しない |
| AC3（I2、E1） | X の Player 入力に無く、Y の content が使う `ScriptableObject` の型。他の fixture の型や schema 差をこの root の参照に含めない | 同じ build の linker 入力の集合と型定義を読み、Player に元から無いことを確認。Y の Editor の読み戻しで対象の型・値が有効なことを確認し、基準 exe での欠落・失敗・値を記録する |
| AC4（I2、E1） | X の基準 exe の linker 入力にある、直接参照の無い `[Serializable]` な managed reference 実装と、その型だけの `link.xml` を追加した保持対照 exe。対象 content の記録は両 exe の linker に渡さない | 両 exe の linker 入力・出力が同じ各 build に由来することを確かめ、基準 exe で入力には存在して出力から消え、保持対照では出力に存在し、両 exe に同じ content を渡した元の値の比較で保持対照だけが復元した時に stripping の対照が成立する。型が基準 exe にも残った場合は `対照未成立` |
| AC5（I2、E1） | X と Y で assembly 名、型の完全名・MonoScript GUID と local file ID を揃え、Y で `_value` だけを `int` から `string` へ変更。`_tag` に content を区別できる値を持たせる | X の Player の型と field、Y の Editor が import した型と生成 asset を対比する。Y の読み戻し、基準 exe での `_tag`、`_value`、Missing または load 失敗、ログを記録する。同じ値の復元・値の変化・拒否をそれぞれ観測として残す |

- スライス分割: S4-5d の製品判定を凍結する前に、別のステップで型・シリアライズ・stripping の材料の有無を測る。観測自体が技術的に成立しない軸は、本体の保証に入れる前に S4-5d の記録生成の作業へ送る。A1 の時点で製品のフォーマットや互換とみなす条件を決めると、測定結果が変わった時に再設計が必要になる。
- 後続の問い: S4-5d 本体が Editor の host 起動と単独 Windows Player の事前判定、起動・後着単位・上書き fixture、旧形式と理由を所有する。S4-5e が単位 base への実際の上書きと描画、S4-5h が target と設定、U10 が拡張範囲の承認を所有する。
- 判定定義: 先に AC1 の取得・固定と AC2 の基準観測を確認する。共通の出所の誤結合、一次識別の開示順の違反、基準観測の失敗はいずれも `NO-GO`。分離できる任意の軸の欠測は、その軸の評価にだけ反映する。次に各軸を、対照で裏付けた `既存記録で識別可能`、対照は成立したが `既存記録不足`、対照の input または runtime の証拠が足りない `対照未成立` のいずれかとする。再読できる根拠、足りない取得点、後続の所有者を各軸に記す。これが揃い全軸で識別できれば `GO`、それ以外で AC1・AC2 が成立し各軸の不足を局所化できれば `CONDITIONAL ACCEPT`、局所化できなければ `NO-GO`。本体ではこの記録から別途、受け入れ範囲を承認する。
- 停止規則: 固定した対照の取得を一巡した時点で判定する。候補が残った場合の設定変更・追加 build、実製品データ、古い Unity での比較は追加しない。何が不足したかを後続入力にする。
- A3 後の例外承認・決定記録: なし。未決事項: 凍結判断。

## 3. 責務マップ

| 予定箇所 | 現在 → 増分 | 責務、依存、所有・寿命、検証 |
|---|---:|---|
| `unity/Assets/OneStarMaker/Tests/Spikes/PlayerTypes/Editor/PlayerTypeBuilds.cs` | 0 → 約 170 行 | 二つの `-executeMethod` 入口と build の順序。試験専用の Editor asmdef 内で `BuildPipeline` と S4-0 の設定スコープの手順を利用。生成物は実験 checkout と run が所有する |
| 同じ場所の `PlayerTypeFixtures.cs` | 0 → 約 140 行 | `AssetDatabase` で Scene、試験 root と入力用 asset、保持対照の `link.xml` を生成し、読み戻して型と値を記録する。生成 asset は対象 checkout の専用 folder に限り、終了時に自分の物を除去する |
| 同じ場所の `PlayerTypeRecords.cs` | 0 → 約 130 行 | build の戻り値と既存ファイルから、由来付きで生の観測を抜き出す。Unity の report の読み口と、Unity に依存しない assembly metadata の読み口を取得点として分ける。欠測を空の集合と区別して記録する |
| `unity/Assets/OneStarMaker/Tests/Spikes/PlayerTypes/` | 0 → fixture・runner 計 約 150 行 | 試験専用の root `ScriptableObject` と probe 型、Player runner。root は `Unity.Loading.ContentLoadManager.GetRootAssets<T>` で取得し、関連する probe を読み出す。runner は観測結果を記録する。候補型への静的参照を持たず、保持指定は Editor が生成する保持対照用のファイルが所有する |
| `tools/s45d-player-type-spike.ps1` | 0 → 約 140 行 | Harness の Scenario に case の順序、X/Y、source patch、capture の method、Player の組と引数を渡す。起動・終了・checkout の lease・隔離・編集の復元は既存 Harness が所有する。`-DryRun` で patch の適用と復元を確認できる |
| `tools/s45d-field-and-type.patch` | 0 → 約 30 行 | 固定した実験用ソース差。Y の fixture の field 型を変更し、試験専用の型を足す。編集対象は試験 asmdef のファイルだけ。同じ型の `.meta` は維持し、新規型の `.meta` は固定する。Y の Unity 起動前に適用する |

S4-0（`b101b382`）の build・設定スコープ・起動の手順を参照する。S4-0 の runner が使った製品 `BuildContentRoot` の箇所には試験専用 root を使う。Editor 側は `MonoScript.GetClass()` と `SerializedObject` で試験型を設定する。試験用の Editor asmdef は Editor 限定とし、試験用 Player の asmdef は自動参照を無効にして Unity の組み込み API を使う。二つの asmdef に製品 asmdef の参照を追加しない。native 登録の handle は各 Player process が所有し、観測後に解除する。終了時には実際の process の状態を記録する。既存 asmdef に参照編集が要ることが分かった場合は A に戻す。

## 4. 実験準備

1. S4-0 の試験専用の作り方をもとに Editor の入口と probe を用意し、実験のソースを固定する。実行担当は Scenario 基盤で短い検証 checkout を X・Y 一つずつ固定し、別の `Library` を使う。§3 の patch は Y の case の `-Patches` に指定する。Scenario が Unity を起動する前に適用し、終了と project lock の解除を確認して復元する。終了未確認時は手を加えず基盤の隔離に従う。C# の先頭に `#nullable enable` を置き、`record` は使わない。Unity Object の null 判定は `== null` / `!= null`。Scene・Prefab・asset の操作は Editor API、待機は process や完了のシグナルで行う。
2. X の `CaptureBase` は `int` 版の基準 content、値違い、stripping 専用 content を作る。Windows x64・Unity 6000.6.9f1・IL2CPP・Managed Stripping High・非 development で基準 exe と保持対照 exe を別出力へ build する。両方に渡す `previousBuildReportDirectories` は同じ基準 content のみ。`CleanBuildCache` を指定して各 Player を一回ずつ build し、保持対照だけに候補型を指定した `link.xml` を加える。生成 asset と設定の変更はこの検証 checkout 内に限り、自分の変更だけを戻す。[Unity の clean build](https://docs.unity3d.com/6000.6/Documentation/Manual/build-clean-build.html)
3. Y の `CaptureChanged` は起動時に patch 後のコンパイルを確認する。MonoScript の GUID と local file ID、型の完全名と assembly 名を記録し、Editor で新しい型と `string` field を持つ asset が作られたことを確認する。欠落試行とシリアライズ試行は別の content にし、生成 root の参照を相互に含めない。二つの content を build し、それぞれの source の状態と出力を受領書に固定する。Scenario の復元に先立ち、記録と成果物を run 所有の出力先へ置く。
4. 各 build の戻り直後、次の build 前に原記録を固定する。`BuildHistory` は S4-0 と同様に直前の一覧との差分と、`BuildManifestHash.txt` / `ContentLayout.json` の対応で特定する。古い候補や複数の候補を採用しない。Player 成果物は exe・`GameAssembly.dll`・対応するデータの組、content は対象 directory と識別子・digest を、個別に同じ build の受領書へ対応付ける。対照のための linker 前後の assembly は、利用できる callback と build log に沿ってコンパイラの出力、linker の実入力、IL2CPP が受けた実出力の由来を押さえる。出力の完全な列挙で欠落した assembly を確認できる場合にだけ不在を確定する。未対応の取得点は欠測とする。[Unity の build callback](https://docs.unity3d.com/6000.6/Documentation/Manual/build-callbacks.html)
5. X の Player case は実行前に両 checkout の受領書と実際の Player・content を照合する。各 process の開始と終了の記録を case ID・選んだ content の識別子・復元値へ対応させる。実測のために `ContentLoadManager` で試験 root を登録し、観測後に解除する。既存記録の一次識別は、組を知る取得担当が用意した写しを、計画策定・fixture の準備・測定に関わっていない識別担当が読む。生記録から許すフィールドは report・元の content 記録で観測できるものと、出所照合用 ID に限る。識別担当は各ペアの判定と使った記録箇所を固定して返す。その後に取得担当が対応表と対照を開き、記録確認担当が根拠と答えを照合する。対照を見た情報は一次識別へ戻さない。

## 5. テストとレビュー計画

- 入口: `pwsh -NoProfile -File tools/s45d-player-type-spike.ps1 -RunId <未使用ID> -Commit <固定実験SHA> -UnityExe <6000.6.9f1 の Unity.exe>`。`-DryRun` は Unity を起動せずに checkout と patch の適用・復元を点検する。検証担当は対象 module と path 予算を事前確認する。成果物は `Get-ScenarioDirectory` で割り当てた専用出力先へ保存する。`driver.jsonl` と case の記録を用いて、固定 head・入力・終了の対応を確認する。
- 実行順: X、Y の Capture は `Invoke-ScenarioBatch`（`-TimeoutMs 1980000` と `720000`、両方に `-KillOnTimeout`）で行う。`-executeMethod` には順に `OneStarMaker.Tests.Spikes.PlayerTypes.Editor.PlayerTypeBuilds.CaptureBase`、`OneStarMaker.Tests.Spikes.PlayerTypes.Editor.PlayerTypeBuilds.CaptureChanged` を渡す。受領書と各 build の成功を確認してから、X の Player case の `Invoke-ScenarioCommand -TimeoutMs 90000 -KillOnTimeout` で成果物の exe を各 1 回起動する。Player の引数は `-batchmode`、試行専用の `-logFile`、case ID と content/結果の絶対 path。X の基準が揃い、特定の変種だけが欠測の場合は利用できる case を続ける。強制停止または隔離が発生した時は run を停止する。
- 高コスト証拠: Player build 2 回、content build は基準・値違い・欠落・stripping・field 型変更の各入力を最大 1 回、Player は基準 exe 5 ケースと保持対照 1 ケースを各 1 回。取得の上限は X の Capture 33 分、Y の Capture 12 分、Player の観測は 1 case 90 秒で最大 9 分（合計 54 分）。強制停止後の終了確認は当該 case と同じ時間上限で待ち、最大 33 分を別に見込む。実行担当は専用時間を取り、起動前の CIM で同じ PC に Unity・Player・build・重い検査・待機中の runner・残存の子がないことを確認する。時間超過は Scenario の終了処理・隔離に従う。開始した取得を起動し直す場合や承認範囲を超える場合は追加取得に該当する。
- 取得の成立: Scenario が保持した handle の終了、exit 0、`forced=false` に加え、実行担当が外部からの強制終了が無かったことを確認する。終了の由来が不明な場合は当該取得を不成立とする。Capture は各 build の成功と受領書が必要。最終の `Build Finished, Result: Success.` の後に既知の Project Auditor `CS8773` だけが記録された場合は、該当する状態を記録に残し、他の条件を満たした build の観測を利用する。ビルド完了前の `CS8773`、他の compile error、受領書の欠けは該当取得の不成立とする。Player case は case ID、選択した content と完了記録の対応を照合する。[Harness の終了時の停止規則](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則)
- 証拠の対応: 実験 head、Unity 版と backend/stripping、各 build の結果、対照の fixture 入力・生観測・出所の対応、`driver.jsonl` の開始・終了・exit・強制終了、batch log、command の出力、各受領書と Player log を記録する。必要な報告内容が共有可能か検査してから同一 PC の既存 Artifact Storage に固定する。内部経路や参照・hash の実値を公開の HANDOFF に書かない。
- 未知の検証経路: S4-0 の Windows 実行と、S4-2 の別 checkout での field 変更は公開記録で確認済み。手元の Unity 実行ファイルと Windows x64 IL2CPP の非 development 用ファイルを確認した。今回の root、`BuildHistory` の同定と実 linker 入出力、AC4 の stripping 対照は未確認。初回確認は実験実行担当が各 Capture と Player case で行い、不成立なら §2 の判定へ写す。
- 照合方式: 人が §2 の対照と raw record を照合する。判定用の自動 script は置かない。期待値の根拠は fixture に明示した値、構成時に一つだけ変更した内容、同一 build の生記録。metadata の採取が Unity なしで読める範囲は固定 DLL で点検できる。製品の変更・恒久テスト・全回帰ゲート・誤った実装の patch は対象なし。手元の Windows ビルドを CI の別環境で代用しない。
- 機械検査: Phase A の文書は `pwsh -NoProfile -File tools/docs-audit.ps1` と差分点検。実験の C#・試験経路は判定担当の限定実行で確認する。
- A0/A1 担当: Codex（GPT-6、OpenAI）。記録の確認担当は実験の作成・実行から独立したセッションを用意する。

### 5.1 A2 の独立レビューと A3 の採否

- A2 の目的レビュー（別セッション、OpenAI Codex / GPT-6）: 入力は §1 の目的と利用者の原文（SHA-256 `f403ca0a4aaf4f58cf69f2911ac2d42efaf734aa2a60370e3019c883b8335c79`）。一因ずつ変える対照、記録の出所、値が読めるかの観測、判定不能の取り扱いを採用した。製品向けの判定器、修復、人の手入力を増やす必要はないとの所見を対象外と UC に反映した。
- A2 のアーキテクチャレビューと証拠レビュー（互いに所見を渡さない別セッション、OpenAI Codex / GPT-6）: 固定 base は §0、初稿の SHA-256 は `9262bacf659ae335cf2d0b717f330d06db4f544a8409daa3300d9a71966fc4df`。同系列のため共通の見落としはあり得る。
- A3 主担当（OpenAI Codex / GPT-6）の採否: 型の変更は別 Editor process と別 Library に移し、出所の差替え対照と欠測の判定を具体化した。Unity API に接続する試験専用 root を選び、依存を試験の中で閉じた。既存記録での一次識別は対照を開示する前に固定する。Project Auditor の既知事象は build の観測に限って条件を記した。差分確認で patch の適用・復元と終了の責務の指摘を受け、時間上限を持つ既存 Scenario の batch と command を使う。目的・利用者の原文は同一。
- 外部計画レビューと owner の凍結承認: 未着。

## 6. 実験準備の結果

- 未着手。

## 7. 測定結果

- 測定: 未実施

## 8. 記録確認

- 確認: 未実施

## 9. 引渡し

- S4-5d 本体の A0 への実測・判定範囲の引渡しは未実施。
