# 03　横断シナリオ

[概要](00_SUMMARY.md) · [指摘と個別の根拠](02_FINDINGS.md) · [反証](06_REJECTED_FINDINGS.md)

以下は固定版の制御フローに基づく順序であり、ログから復元した実行履歴ではない。ゲートは任意の段を保留するテスト用の完了シグナルを表す。順序が逆になると結論が変わる点を示す。

## X01　同じキーに合流し、旧 Scene だけが消える（防御あり、C02・C07・C11・C27）

[SeasonScene.cs L42–66](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/World/SeasonScene.cs#L42-L66) のように Scene 所有で読み、[SceneBase.cs L177–185](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneBase.cs#L177-L185) の補助 API を使う。PreLoad 自体が戻らないのに通常撤去が先に完了するという仮定は置かない。ここでは、hook の外へ返った後にも残る待ちを使う。[SceneGenerationAssetTests.cs L109–187](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneGenerationAssetTests.cs#L109-L187) と [SceneGenerationAssetTests.cs L193–245](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Scene/SceneGenerationAssetTests.cs#L193-L245) が近い。

1. A が K を要求。互換経路は canonical key でまとめ、発行元のロードには None を渡す。A の待ちだけを取り消すか、A の破棄を先に完了させる。
2. 異なる名前の B は A の撤去中にも合流できる。同名の次世代なら A の枠が空いて B が開始できるまでロード結果を保留する。
3. A が取消済みなら TryDecide の一回性で A を飛ばす。取消なしなら、先に A と B の両方を台帳に載せた後で各継続を起こす。
4. 後者で A が先に復帰しても、KeepWhileAlive が返すのは旧 handle の分だけ。B の参照は残る。B の最後の返却時だけ cache または backend へ渡る。消滅した旧 handle は再取得で復活しない。
5. 先に取得を確定した後の token 取消だけでは取得を覆さない。生きた B がどの値を表示するかは Game の責務。直接 Assets を使う経路には補助 API の破棄後保証がない。

根拠は [AssetManagement.PendingAssets.cs L16–61](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.PendingAssets.cs#L16-L61) [AssetManagement.PendingAssets.cs L93–156](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.PendingAssets.cs#L93-L156) [SceneBase.cs L239–260](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneBase.cs#L239-L260) [SceneBase.cs L420–423](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneBase.cs#L420-L423) [AssetRegistry.cs L101–155](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Internal/AssetRegistry.cs#L101-L155) [AssetManagement.cs L485–496](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.cs#L485-L496)。取得一回の返却権と、同じ共有項目がまだ読めることを分けて判定した。

## X02　Content の取消、登録差替え、常駐 cache（防御あり、C08・C28）

- K を Directory へ要求 → Object の gate 内で台帳、cache、供給元を順に選択 → native 待ちを一つの観測者に渡す。A の取消が先なら handoff だけが取消になり、遅着 token は観測者が回収する。B は同じ要求リストに合流せず、gate の後に再判定する。[AssetManagement.ContentDirectory.cs L138–178](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetManagement.ContentDirectory.cs#L138-L178) [ContentDirectorySession.cs L594–642](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/ContentDirectorySession.cs#L594-L642)
- 表現が異なる時は既存 Scene の種類と表現を確認。解決中に供給元が差し替わる場合は候補の binding を検査する。希望表現を層間で優先し Full を代替にすることと、取得失敗後に別 backend へ逃げることを区別する。[ContentRequestLoader.cs L57–100](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/ContentResolution/ContentRequestLoader.cs#L57-L100) [ContentRequestLoader.cs L177–194](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/ContentResolution/ContentRequestLoader.cs#L177-L194) [ContentDirectoryIndex.cs L89–104](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/ContentDirectoryIndex.cs#L89-L104) [ContentDirectoryLayers.cs L471–512](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/ContentDirectoryLayers.cs#L471-L512) [ContentRequestLoaderTests.cs L216–301](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/ContentResolution/ContentRequestLoaderTests.cs#L216-L301)
- cache は辞書からの取り出しと Store、Clear、prefix 退避を持つ。asset の取得数がゼロでも予算内の滞在は許される。instance は cache 対象外。[AssetResidentCache.cs L52–161](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Cache/AssetResidentCache.cs#L52-L161) [13-resource-system.md L53](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/Docs/Architecture/13-resource-system.md#L53) [AssetManagementCacheTests.cs L113–139](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/AssetManagement/AssetManagementCacheTests.cs#L113-L139)。ここから全 revision の live 更新が安全とは推定しない。
- 境界を越える例が [F06](02_FINDINGS.md#f06)。取消に勝って生成が正常に終わった後では、未活性の GO を廃棄しても観測者に返却責任は戻らない。

## X03　公開途中に Director が閉じる（F01）

```mermaid
sequenceDiagram
    participant S as SceneInstance
    participant A as 待ち手1
    participant D as Director
    participant B as 待ち手2
    S->>S: 公開して待ち列を退避
    S->>A: 最初の待ちを完了
    A->>D: 同期継続から Dispose
    D->>S: Scope を破棄し EndService
    Note over S,B: 退避済みの列は空に見える
    D-->>A: 閉鎖完了
    A-->>S: 通知ループへ戻る
    S->>B: 退避した旧参照で成功
```

[SceneLifetime.cs L197–235](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneLifetime.cs#L197-L235) の公開前判定は通る。[SceneKernel.cs L403–432](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs#L403-L432) の同期閉鎖はこれに割り込める。W2 に Closed を渡した場合や W1 が非同期に一旦譲った場合には同じ結論を置けない。通常の Remove であれば閉鎖開始と破棄完了の間がある。[SceneKernel.cs L224–262](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs#L224-L262) [SceneKernel.cs L587–594](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs#L587-L594)

## X04　Ready の履歴と今の可用性（F02）

| 順番 | P | C | 遷移・履歴 |
|---|---|---|---|
| 1 | 独立 Add、Active、OnStabled 保留 | なし | A は Ready |
| 2 | 保留中 | OnDemand の開始が可能 | Switch で A を撤去 |
| 3 | Ready 前 | Ready | C の Outcome 取得、P 待ち |
| 4 | 独立需要あり | 個体指定の Remove 完了 | Busy 継続、履歴は未確定 |
| 5 | Ready | 終了済み | 確定前に C を見直さず Pushed、Completed |

[KernelDefinitions.cs L150–157](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/KernelDefinitions.cs#L150-L157) [KernelGuards.cs L363–370](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/KernelGuards.cs#L363-L370) [SceneTransitions.cs L280–299](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Transitions/SceneTransitions.cs#L280-L299)。必須の子に置き換えると親 Ready 前の撤去が保留される。P 自身が失敗すれば既存の失敗判定へ入る。到着後の Hide 中に消えた場合をこの反例に含めない。

## X05　撤去とフレーム末尾（防御あり、F03・F04 と比較）

[UpdaterDriver.cs L23–47](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UpdateSystem/Hosting/UpdaterDriver.cs#L23-L47) は Update 冒頭で活性化し、LateUpdate 後に main、structural を順番に呼ぶ。既に active の要素 A が Tick で自己解除すると、このフレームの LateUpdate は届く。解除前に要求した dirty 反映もまだ届き得る。[UpdateLayer.cs L83–108](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Layers/UpdateLayer.cs#L83-L108) [UpdateLayer.cs L208–232](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Layers/UpdateLayer.cs#L208-L232) [UpdateCoordinatorTests.cs L199–217](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UpdateSystem/Core/UpdateCoordinatorTests.cs#L199-L217)

- Player の終了 → InGameMenuInput.Dispose が無効化して解除 → InputManager.Dispose が中立化して解除 → 同じフレーム内の残りの呼出しは無害。[InGameMenuInput.cs L106–160](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/InGameMenuInput.cs#L106-L160) [InputManager.cs L190–207](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/InputSystem/InputManager.cs#L190-L207) [InputManager.cs L256–260](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/InputSystem/InputManager.cs#L256-L260)
- 次フレームに古い dirty handle が残っても slot 世代照合で新対象を汚さない。[MainThreadApplyProcessor.cs L47–73](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Apply/MainThreadApplyProcessor.cs#L47-L73) [UpdateElementRegistry.cs L99–143](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Elements/UpdateElementRegistry.cs#L99-L143)。任意 command の捕捉先には自動適用されない。
- これと異なるのが活性化の最中。A の Start がこれから始まる B を操作した時点では、B は配列のみ。二重登録と解除失敗が F03。A が投げると B を配列から戻しても Host は再走査の印を失う（F04）。[UpdateLayer.cs L111–163](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Layers/UpdateLayer.cs#L111-L163) [UpdateSystemHost.cs L78–106](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UpdateSystem/Hosting/UpdateSystemHost.cs#L78-L106)

### X05 の例外経路　同じフレーム末でも持ち越す対象が違う

1. Scene 所有の active 要素を直接 Unregister し、LateUpdate 末尾に反映する予定とする。別の発行者が apply command を A、例外を投げる B、C の順で積む。
2. [MainThreadApplyProcessor.cs L32–34](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Apply/MainThreadApplyProcessor.cs#L32-L34) で dirty が先に終わる。[MainThreadApplyCommandBuffer.cs L22–31](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Apply/MainThreadApplyCommandBuffer.cs#L22-L31) は一件ごとに取り出すため、B が投げると A と B は取り出し済み、C はまだ queue にいる。
3. [UpdaterDriver.cs L38–47](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UpdateSystem/Hosting/UpdaterDriver.cs#L38-L47) の後続の構造変更は呼ばれない。[UpdateLayer.cs L208–232](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Layers/UpdateLayer.cs#L208-L232) の削除を通らないので、次の Update が通常どおり来れば、解除要求済みの active 行も走査対象に残る。入力側は自分で disposed を検査するため副作用を抑えられる。次の正常な末尾に C と解除が届く。
4. 一方、dirty の処理そのものが途中で投げると [MainThreadApplyHandleBuffer.cs L28–42](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Apply/MainThreadApplyHandleBuffer.cs#L28-L42) で既に全件 drain 済みで、[MainThreadApplyProcessor.cs L47–73](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Apply/MainThreadApplyProcessor.cs#L47-L73) は次回冒頭に作業リストを空にする。残りは再要求されない限り自動再生されない。

[UPDATER_CURRENT_SPEC.md L106–109](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/docs/updater/UPDATER_CURRENT_SPEC.md#L106-L109) は main-thread apply の例外伝播を指定する。[UpdateCoordinatorTests.cs L506–519](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UpdateSystem/Core/UpdateCoordinatorTests.cs#L506-L519) は B が末尾であり、後続 C も構造変更も観測しない。これは失敗時の挙動の差であり、全件再送や同じフレームの解除が必須という前提を置かない。通常の SampleGame で同じ command 投入を確認したわけでもない。今後の利用時は、実体を閉じた後の callback を抑止する期間を単に一フレームと仮定できない。

## X06　Player を片付ける三つの順序

| 順序 | どこまで来るか | 結論 |
|---|---|---|
| 親ごと通常終了 | 親が距離制御を破棄し参照を外す。子 After が Pop と managed camera 返却を行う | 旧 Flight が親に残り続けるとはいえない |
| 子だけ通常終了 | Pre → 物理 unload → After。親は動いている | F08。破棄済み Unity 参照による解除のスキップを実機確認 |
| 物理失敗 → 再試行成功 | 失敗時に名前隔離。再試行は unload → ScopeRelease → Dispose | F07。カメラ返却処理に入らない。After 省略は仕様 |

[InGameSessionScene.cs L144–157](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/InGameSessionScene.cs#L144-L157) [PlayerScene.cs L100–146](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.cs#L100-L146) [SceneStageRunner.cs L159–174](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneStageRunner.cs#L159-L174) [SceneReleaseHolds.cs L167–205](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneReleaseHolds.cs#L167-L205)。F09 はこの表とは別で、Push の呼出し自体が失敗し、返却権を受け取れない。

## X07　メニューを閉じて入力を戻す（防御あり、F16・F18）

Player 利用可かつ飛行許可 → 離上後の押下で一度だけ Open → 元 map とカーソルを保存 → UI 切替と飛行停止 → AddChild → 対応個体の WhenEnded → 同じ Opening で両者が利用可能な時だけ復帰。失敗時も、親が閉じ始めていれば飛行を戻さない。[InGameMenuInput.cs L106–184](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/InGameMenuInput.cs#L106-L184) [InGameMenuInput.cs L186–259](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/InGameMenuInput.cs#L186-L259) [InGameMenuInputTests.cs L121–215](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/Tests/App/InGameMenuInputTests.cs#L121-L215)

- 正常復帰後も同じ押下を使い回せない。復元だけが例外なら finally で飛行は戻るが manager の採取は止まる。再選択経路は独立に必要（F16）。
- 子がある間の背面は残した Game のコードが明示的に無効化する。Framework の Blocker、初期 focus、継続入力は別の機構（F18）。[InGameMenuView.cs L142–162](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/SampleGame/InGame/InGameSession/InGameMenu/InGameMenuView.cs#L142-L162)
- UI 削除中に同じ Root を再登録しても、旧登録の後始末はノードの所有検査を通る。[UICommon.cs L500–566](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/UICommon.cs#L500-L566)。Behavior の逆再生の完了順はこの保護の外にある。

## X08　逆再生中の再割込（F11）

| 事象 | 割込の深さ | 保存された対象 | 要点 |
|---|---|---|---|
| A 実行 | 0 | A | B が来る |
| B が A の取消完了後 R1 待ち | 1 | A の完了情報 | R1 の CTS はローカル |
| C が R2 待ち | 2 | A の完了情報 | A の Done は再待機可能 |
| R2 → C 実行完了 | 1 | C の完了情報 | C の finally は深さ 0 ではない |
| R1 完了 → B 世代不一致 | 0 | C の完了情報 | 旧 A と C の Done が違い消せない |

[BehaviorRunner.cs L169–246](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/BehaviorRunner.cs#L169-L246) [BehaviorRunner.cs L263–293](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/BehaviorRunner.cs#L263-L293) [BehaviorRunner.cs L315–345](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/Behaviors/BehaviorRunner.cs#L315-L345)。R1 が style を触らない代役でも遷移中の印が残る。同期 Rewind では二つ目の割込を挟む待ちが消える。

## X09　外部コードが失敗する位置

| 入口 | 失敗する位置 | 残る状態 |
|---|---|---|
| VFX Tick または終了 | ロガーが backend 失敗や購読解除失敗の記録中に投げる | 次の個体の Tick は守られても、当人の回収は飛ぶ（F12） |
| AppTelemetry.Shutdown | Flush から自己解除し、次の列挙で例外 | 後続の sink と alert が残る（F13） |
| 共有 Scene 要求 | 撤回した作成者に同期の途中 Report | B の需要が残っていても Report 例外で生成に失敗（F14） |
| CameraStack.Push | 勝者更新後の通知で backend が拒否 | Pop 権が呼び手に渡らない（F09） |
| Modifier.Apply | 自己解除と false の併用 | index が別登録を指す（F10） |

対照は [SequentialUpdateExecutionBackend.cs L20–62](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Backends/SequentialUpdateExecutionBackend.cs#L20-L62) と [UpdateElementFailureTests.cs L152–191](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/UpdateSystem/Core/UpdateElementFailureTests.cs#L152-L191)。ログ側の失敗を含めて、要素の境界で後続実行を保つ。どの位置で失敗しても同じ例外処理でよいとは限らない。

## X10　初期化と再試行（F05・F15・F17）

Before の hook 途中での失敗は既生成のサービス集合を ReleaseAll に渡し After を開始しない。[AbstractApplicationInitializer.cs L202–251](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs#L202-L251) [BeforeSceneLoadServiceStagingTests.cs L71–132](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b1a69bc42ad951b4ab057ea510b261486b9b90b9/unity/Assets/OneStarMaker/Tests/Bootstrap/BeforeSceneLoadServiceStagingTests.cs#L71-L132)。旧 Play の UICommon 失敗は停止判定で排除される。旧 Map の遅い成功は catch を経由しない（F05）。同じ互換 backend で操作自体が失敗すれば呼び手には失敗が届き再試行はできるが、発行済み操作の返却は別問題（F17）。新しい Scene の hook まで進めても、Context の設定は PreLoad 復帰後（F15）。成功・失敗・取消と結果の公開時点をそれぞれ別の観測点にする。
