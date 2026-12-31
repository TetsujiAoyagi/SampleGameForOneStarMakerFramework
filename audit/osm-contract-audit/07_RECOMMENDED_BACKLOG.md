# 07　後続セッションの作業候補

[概要](00_SUMMARY.md) · [反例と根拠](02_FINDINGS.md) · [受入条件の候補](04_TEST_GAPS.md)

**上から推奨順**。B は作業候補の番号。承認済みの開発計画や発行済みチケットを示さない。各項目の F から入口、根拠、既存防御をたどり、T から入力、対照、期待値をたどれる。最初に後続作業時点の差分を確認する。既に同等の防御がある場合は対照を残し、変更を重ねない。

- **最初の並行単位**　B01・B02・B03 は別の状態を変更する。B04 は PlayMode が使える時点で検証のみを先行。B05 は B03 の所属表と整合させる。
- **次の単位**　B06・B07 は PlayerScene に集中するので同時編集を避ける。UI の実証作業が重なる時期には B08・B09、B12 が独立しやすい。
- **条件付き**　Probable の B04・B07・B14・B15 は条件を再現できたかを先に記録する。代役だけで起きるなら実環境の頻度を主張せず、契約の扱いを決めてから実装判断に進む。B16〜19 は仕様や説明の整合が主眼。
- **列の読み方**　Edit は EditMode、Play は PlayMode。Unity 欄は将来、主張の確認に必要な場所。競合は固定版の担当領域とファイルの重なりから見た推定で、他の作業ツリーの編集状況は未確認。

| 順 | 参照 | 対応目的 | モジュールと範囲 | 依存と進め方 | 主な回帰リスク | Unity | 競合 |
|---|---|---|---|---|---|---|---|
| B01 | [F01](02_FINDINGS.md#f01) · [T01](04_TEST_GAPS.md#t01) | 公開中のサービス配信 | SceneInstance の waiter 通知と XML。各未完了者の成功直前を検査 | なし。通常撤去時の扱いを先に決める | 既に渡した成功や token 取消を覆さない | Edit | 中・SceneLifetime |
| B02 | [F02](02_FINDINGS.md#f02) · [T02](04_TEST_GAPS.md#t02) | 遷移の到着確定 | SceneTransitions の祖先待ち後だけ、元個体の有効性を再確認 | なし。B01 と並行可 | Director 閉鎖時の結果、履歴版、Hide の扱いを維持 | Edit | 中・Scene 遷移 |
| B03 | [F03](02_FINDINGS.md#f03) · [T03](04_TEST_GAPS.md#t03) | 活性化中の所属 | UpdateLayer の処理中リストと Contains、Unregister。入れ子時も未処理行を追跡 | なし | 新規追加の順序と解除直後の再登録、割当増 | Edit | 中・B05 と同一層 |
| B04 | [F06](02_FINDINGS.md#f06) · [T06](04_TEST_GAPS.md#t06) | 未活性 Bind の成立性を確定 | まず実 GO と Content の観測だけ。再現時のみ Bind の既存返却へ合流する補完を別途設計 | なし。B01〜03 と並行可 | 全 GO の常時走査、disable 時の過早返却を避ける | Play | 低・検証のみ。実装なら高 |
| B05 | [F04](02_FINDINGS.md#f04) · [T04](04_TEST_GAPS.md#t04) | 開始例外の後始末 | UpdateLayer、Coordinator の登録解消と Host の次回要求。失敗した行を特定して外す | B03 と同じ表。順番に扱う | native 兼用 handle、意図的な例外伝播、失敗の無限再試行 | Edit | 高・B03 と直列 |
| B06 | [F07](02_FINDINGS.md#f07) · [T07](04_TEST_GAPS.md#t07) | Player のカメラ返却 | PlayerScene で After と Dispose の回収を一本化し、登録と実体を一回ずつ返す | なし。Kernel 変更不要 | App 終了時の破棄済み host と Pop 例外 | Edit、必要なら Play | 高・PlayerScene と UI |
| B07 | [F08](02_FINDINGS.md#f08) · [T08](04_TEST_GAPS.md#t08) | 親サービスからの解除時点 | Player 単独撤去を観測。再現時は同じ登録を実体の消滅前に解除し Dispose も合流 | B06 と同一ファイルなので直列 | 旧継続の再登録、新個体の解除、親を残す通常経路 | Play | 高・PlayerScene と UI |
| B08 | [F12](02_FINDINGS.md#f12) · [T12](04_TEST_GAPS.md#t12) | VFX の診断失敗を隔離 | VfxHandle の失敗処理、VfxSystem の終了と既存の二重故障試験 | なし | Destroy の重複、診断の消失、定常 Tick の割当 | Edit | 低・VFX 内 |
| B09 | [F13](02_FINDINGS.md#f13) · [T13](04_TEST_GAPS.md#t13) | 計測の終了を再入可能にする | TelemetrySinkRegistry の登録切離しと flush、alert の確実なリセット | なし。終了中の追加の扱いだけ決定 | 新規 sink の巻き込み、任意の所有物の Dispose | Edit、登録簿は Offline 候補 | 低・Foundation |
| B10 | [F11](02_FINDINGS.md#f11) · [T11](04_TEST_GAPS.md#t11) | 逆再生の終了を直列化または失効させる | BehaviorRunner で逆再生に世代と完了の管理を適用。既存の収束試験を拡張 | なし。UI 研究の進行と調整 | 取消非協力の演出で応答が遅くなる。新操作の勝者を固定 | Edit、表示は Play | 高・UI 研究 |
| B11 | [F09](02_FINDINGS.md#f09) · [T09](04_TEST_GAPS.md#t09) | Push の失敗時に登録を残さない | CameraView の所属検査と CameraStack の当該行の巻戻し | なし。B06 の正常 Push を対照 | 通知中の別の Push、backend の勝者と blend の不一致 | Edit・実 backend | 中・Camera |
| B12 | [F10](02_FINDINGS.md#f10) · [T10](04_TEST_GAPS.md#t10) | Modifier の登録単位を固定 | CameraModifierStack と Handle 内部に登録ごとの識別を持たせる | なし。B11 とは別の所有権 | Apply 内の追加時点、走査順とフレーム費用 | Edit、純粋部は Offline 候補 | 低・Modifier |
| B13 | [F17](02_FINDINGS.md#f17) · [T17](04_TEST_GAPS.md#t17) | 互換操作の失敗を返却 | AddressableBackend の単体 async・sync 入口で、移譲前に失敗した有効な操作だけ返す | なし。互換経路を維持する間が対象 | 自動解放される別操作への誤適用、元の例外の隠蔽 | 要・実 provider | 中・互換口 |
| B14 | [F05](02_FINDINGS.md#f05) · [T05](04_TEST_GAPS.md#t05) | 旧起動回の復帰を検出 | 同一 initializer で遅い成功を先に観測。必要なら Map のローカル保持と起動回照合に限定 | なし。B13 と同じ互換設定を共有可 | 旧管理への返却と新管理の再初期化の混同 | Edit と連続 Play | 中・Bootstrap |
| B15 | [F16](02_FINDINGS.md#f16) · [T16](04_TEST_GAPS.md#t16) | メニュー復帰失敗を閉じ込める | InGameMenuInput 側で失敗を記録。再現した構成でのみ生存中の再試行を制限付きで行う | なし。B06・07 と入力の終了を照合 | 閉鎖中に飛行を戻す、同じ押下を再使用する | Edit と Play | 高・メニュー研究 |
| B16 | [F15](02_FINDINGS.md#f15) · [T15](04_TEST_GAPS.md#t15) | Context の最初の可読段を統一 | まず SceneBase の XML と §05 の例を Loaded に合わせる。前倒し案は要件があれば別件 | なし | 実装順まで同時に動かすと既存 hook の消費が変わる | 説明のみ不要。契約固定は Edit | 低・文書と XML |
| B17 | [F14](02_FINDINGS.md#f14) · [T14](04_TEST_GAPS.md#t14) | 撤回後の通知先の責任を選択 | SceneRequest の公開説明を先に整合。途中通知を止める場合のみ StageRunner を変更 | なし。既存利用者の進捗期待を確認 | 通知件数と例外の意味、別要求への誤った付替え | 説明のみ不要。変更時 Edit | 中・Scene |
| B18 | [F18](02_FINDINGS.md#f18) · [T18](04_TEST_GAPS.md#t18) | 背面遮断の範囲を明文化 | §06 に pointer、初期 focus、継続キーの分担を明示。必要時だけ上位画面の存在を確認 | UI-SP の研究結果と照合。B10 には非依存 | アクセシビリティと既に無効な要素への影響 | 説明のみ不要。実挙動は Play | 高・UI 文書と研究 |
| B19 | [F19](02_FINDINGS.md#f19) · [T19](04_TEST_GAPS.md#t19) | 観測用 assembly の参照図を修正 | Assets README の観測器・テストの二行を分離し実際の参照を明記 | なし。先行可能 | 図のための asmdef 変更を避ける | 不要・静的 | 低・README |

## 終了の目安

後続の一件は、固定した反例が変わり、同じ入口からの正常対照も保たれ、次の利用者の操作が成功するところまでを見る。失敗が起きなくなっただけでは所有権が戻ったと判定しない。F14・F15・F18 のように仕様選択を含む場合、先にどの挙動を維持するかを明記する。今回の監査ではいずれも未着手。
