# UnityFreeTests

Unity 側の NUnit テストのうち、エンジンに触れない群を **Unity を起動せずに .NET 8 で実行する**ための仕組み。テストも製品 source も書き直さず、`unity/Assets` の file をそのまま link して compile する。

```powershell
pwsh tools/unity-free-tests.ps1                      # 全 suite
pwsh tools/unity-free-tests.ps1 -List                # suite 名の一覧
pwsh tools/unity-free-tests.ps1 -Suite ContentDistribution -Filter 'ContentCacheBudgetTests'
```

`-Filter` は [`tools/run-tests.ps1`](../run-tests.ps1) と同じ書き方（`;` 区切りのテスト名、または full name への正規表現）で、同じ文字列を両方の入口へ渡せる。該当するテストが 1 件も無い指定は赤にする。結果の trx は `TestResults/unity-free/<suite>/` に出る。

## 位置づけ

- **Unity の run の前に、速く赤を見るための入口**である。Unity を起動しないので、編集から結果までが秒の単位で済む。
- **Unity の全回帰の代わりではない。** 合否の正本は Unity の結果のまま。ここで緑でも Unity で赤になりうる点は下の「Unity と結果が違いうる点」にある。
- 既存の `tools/*OfflineTests`（依存なしの手書き harness）とは別物で、あちらは offline 用に書いたテスト、こちらは **Unity 側のテスト file そのもの**を流す。このため NuGet の NUnit / NUnit3TestAdapter / Microsoft.NET.Test.Sdk に依存する。

## 構成

| 場所 | 役割 |
|---|---|
| `Directory.Build.props` | 全 suite 共通の設定。target framework、C# 9、package、define（Windows では `UNITY_EDITOR_WIN` を含む EditMode 相当）、`Shared/` の取り込み |
| `UnityFreeTests.runsettings` | 1 テスト 30 秒の timeout（Unity Test Framework の既定は 180 秒）、直列実行、該当なしを赤にする設定 |
| `Shared/` | エンジンの代役。`UnityEngine.JsonUtility`、`UnityEngine.Debug`、`UnityEngine.TestTools.LogAssert`、`SerializeField` |
| `<Suite>/<Suite>.csproj` | 1 つのテスト群。link する製品 source とテスト source の glob、外した file とその理由だけを書く |

suite は製品 source とテストを 1 つの assembly に compile するので、`internal` はそのまま見える。

## 今ある suite

| suite | 対象 | Unity に残した file |
|---|---|---|
| `ContentDistribution` | `Runtime/BuildContent/Distribution` と `Tests/BuildContent/Distribution` | `ContentDeliveryFailureMatrixTests.cs`（UniTask とエンジン側の配信経路を使う） |
| `ScriptSystem` | `Runtime/ScriptSystem` と `Tests/ScriptSystem` | `ScriptMachineTests.cs`、`ScriptUpdateElementTests.cs`（`Unity.Profiling.ProfilerRecorder` で GC を測る） |
| `StandIns` | `Shared/` の代役そのもののテスト | なし |

Unity に残した file が守っている振る舞いは、ここでは検査されない。例えば `ScriptMachine` の演算の誤りは `ScriptMachineTests.cs` が見るので、`ScriptSystem` suite は緑のままになる。

## suite の足し方

1. テスト群を選ぶ。向いているのは、テスト file と、それが使う製品 source が `UnityEngine` / `UnityEditor` / UniTask / Addressables などを使わないか、使っていても `Shared/` の代役で足りるもの。Scene、asset、GameObject、PlayerLoop、job、native container に触れるものは向かない。
2. `tools/UnityFreeTests/<Name>/<Name>.csproj` を作る。中身は `ScriptSystem/ScriptSystem.csproj` を写し、`$(UnityAssets)` からの glob を差し替える。製品 source は folder の glob で取り、足りない型は compile error を見て 1 file ずつ足す。
3. compile できないテスト file は `<Compile Remove=...>` で外し、**理由を comment に書く**。外した file は Unity でだけ走る。
4. `pwsh tools/unity-free-tests.ps1 -Suite <Name>` で流し、Unity の同じテストの結果と件数・合否を突き合わせる。食い違うテストは、原因が代役なら代役を直し、エンジン固有なら外して理由を書く。
5. `.github/workflows/offline-checks.yml` の `unity-free-tests` の matrix に suite 名を足す。

製品 source の一部だけがエンジンに依存していて file ごと link できないときは、その型を別 file へ分けるのが正しい直し方である。分けるまでの間だけ suite 側に写しを置くなら、写しが製品と食い違った時に赤になるテストを必ず付ける（`ContentDistribution/ProductCopyDriftTests.cs`）。

## 代役の規則

- 代役は**エンジンの状態に依らない API だけ**に置く（文字列を返す、log を出す、属性を付ける）。振る舞いをエンジンが決める API の代役は作らない。
- `Debug.LogError` / `LogAssertion` / `LogException` は Unity Test Framework と同じく、`LogAssert.Expect` で予告していなければテストを赤にする。予告した log が出なかった時も赤にする。
- `JsonUtility` の代役は、Unity が文書化している規則（field だけ、宣言順、null の文字列は `""`、null の配列は `[]`、pretty print は 4 space と `\n`、欠けた field は初期値のまま）で書いてある。期待値は `StandIns/JsonUtilityConformanceTests.cs` にある。この file は NUnit と `UnityEngine.JsonUtility` しか使わないので、Unity 側のテスト assembly に置けばエンジンの実物に対して同じ期待値を確かめられる。

## Unity と結果が違いうる点

- **runtime が違う。** ここは .NET 8、Unity は Mono。file 共有、lock、timer の粒度、例外の型や文言、`async` の継続の載り方が違いうる。
- **`JsonUtility` は代役。** 特に、型の合わない値の読み方、float の文字列化、parser が拒む入力は実物と違いうる。
- **Windows 以外では参考値。** `ContentDistribution` は Windows 以外で `ContentLocalNtfs` を「常に通す」代役に替え、`UNITY_EDITOR_WIN` も定義しない。junction、ACL、NTFS の stream、file の排他を使うテストは Windows 以外では赤になる。
- **写しがある。** `ContentDistribution/ContentEntryTableCopy.cs` は `ContentDirectoryIndex.cs` の末尾 2 型と `BuildContentKind` の写しである。製品側を変えると `ProductCopyDriftTests` が赤になり、写しを取り直すまで他のテストは古い写しに対して走る。
- **timeout が短い。** 180 秒の既定 timeout を前提にしたテストは、ここでは 30 秒で赤になる。
