# 書き換えた test の一覧と、誤り 4 つの表（W3）

書き換えの 2 巡目の後の凍結 head `06ee5ca7` の run から `report.py` と同じ読み方で出した。対照・候補の run は、どちらも 87 件が全部通過。候補の期待値は、2 本を除き、候補の本番（W4）の前に `d4e9e1a5` で固定した。候補の 1 回目の結果の後に直したのは `SceneTelemetryOffTests.OffSkips…`（待つ合図）と `SeasonMajorEventPlayTests.SessionUnload…`（Δ5 の期待値 2 つ）だけである。その後の 2 巡目（W5b の指摘の直し。一番下の節）では、候補の期待値を替えていない。

## 誤り 4 つを 1 つずつ入れた時の、件ごとの結果

赤 = 落ちた。緑 = 通った。— = その保証を付けていない件。緑の理由:

- **A:** 撤去の決着を読まない件（取り下げ、失敗、親や部分木の閉鎖、すぐ戻る旧い Unload）。片付けは個体の終わりの継続で読む。早すぎる決着は、この操作の読みに現れない。片付けの前に終わりを公開する誤り（m-G6）では赤になる。候補が実体をロードしない件は m-G6 が当たらないので、代わりに片付けの hook を抜く誤り（m-G4）で赤になる事を確かめた（表に書く）。
- **D:** 候補では、対象の個体が PreLoad も始めずに終わる件（Δ7。祖先が Active になる前に外す）。hook も実体も始まらないので、返す物が無く、どの誤りも現れない。見ているのは「始めなかった事」と、祖先と残りの子が影響を受けない事である。
- **B:** 撤去の決着を読むが、候補では片付けの全部が Remove・Unload の呼び出しの中で同期に終わる件（偽の I/O と hook が待たず、中核は ViewIn・`OnStabled` の戻りを待たない）。早い決着と本当の決着の間に、呼び手の code が走る隙間が無い。m-G6 では赤になる。
- **C:** driver が Remove と Add の両方の決着を待つので、早い Remove の決着だけでは先へ進まない件。m-G6 では赤になる。
- m-G3 の `PLoad` の緑: 論理の段に入った個体が無く、退場の hook が 1 つも無い（計画の §3 の「必ず在る記録」のとおり）。

| test | m-G2 | m-G3 | m-G4 | m-G6 | m-G2 が緑の理由 |
|---|---|---|---|---|---|
| `DistanceBranchClosureTests.CloseAtPreLoaded_ReclaimsDespiteIgnoredCancel_Continued` | 赤 | — | — | — |  |
| `DistanceBranchClosureTests.CloseAtPreLoaded_StabledCancel_ReclaimsChild_Continued` | 赤 | — | — | — |  |
| `DistanceBranchClosureTests.CloseDuringPreLoadingEvent_ReclaimsOnlySelectedChild_Continued` | 赤 | — | — | — |  |
| `DistanceSeasonIntegrationTests.DeferredRemove_SwitchesWithoutReentry_Continued` | 赤 | — | — | 赤 |  |
| `DistanceSeasonIntegrationTests.ParentExit_WaitsForLoadingCell_Continued` | 赤 | — | — | — |  |
| `DistanceSeasonIntegrationTests.RepeatedVisits_KeepOnlyLiveTargets_Continued` | 赤 | — | — | — |  |
| `MajorEventDriverTests.CompletionDuringLoading_EndsAndUnloadsOnce_Continued` | 緑 | — | 赤 | — | C |
| `MajorEventDriverTests.TerminalDuringLoading_ReturnsToIdleOnlyAfterAddEnds_Continued` | 赤 | — | — | 赤 |  |
| `SceneDemandTests.MutualDemand_BothWithdrawnBeforePoNR_BothCleaned_Continued` | 緑 | — | 赤 | — | A（m-G4 で赤） |
| `SceneDemandTests.PendingUnload_ConsumedAtReady_AutoCreatedAncestor_Continued` | 赤 | — | — | — |  |
| `SceneDemandTests.PendingUnload_ConsumedAtReady_IncrementalChild_Continued` | 赤 | — | — | — |  |
| `SceneDemandTests.RemoveLoading_AfterPoNR_WaitsEnded_Continued` | 赤 | — | — | — |  |
| `SceneDemandTests.ReservedAncestor_NameOnlyChildAdd_LiftsReservation_Continued` | 緑 | — | — | — | A |
| `SceneDemandTests.SharedAncestorLoadStartedByOther_NotCanceled_Continued` | 緑 | — | — | — | D |
| `SceneDemandTests.SharedAncestor_WithdrawOneCell_KeepsAncestorAndOther_Continued` | 緑 | — | — | — | D |
| `SceneDemandTests.SoleWithdraw_AfterPoNR_ReadyThenRemoved_Continued` | 緑 | — | 赤 | — | A |
| `SceneDemandTests.WithdrawAfterPoNR_NewAddBeforeReady_KeepsInstance_Continued` | — | — | — | 赤 |  |
| `SceneDirectorCancellationTests.UnloadScene_AfterPNR_RegistersPendingUnload_Continued` | 緑 | — | — | — | A |
| `SceneDirectorConcurrentAddSceneTests.Concurrent_AddTwoCells_UnloadOneDuringParentLoad_Converges_Continued` | 緑 | — | — | — | D |
| `SceneDirectorContentLoaderTests.DeclaredSnapshotScene_CanceledInPreLoad_IsCleanedUpThroughTheRegistryOnly_Continued` | 緑 | — | — | — | A（m-G4 で赤） |
| `SceneDirectorDebugSnapshotTests.Capture_DuringCancelCleanup_ShowsLoadCanceled_Continued` | 緑 | — | — | — | A（m-G4 で赤） |
| `SceneDirectorFailedLoadCleanupTests.Recover_ChildPreUnloadHookFails_RemovesWholeGroup_Continued` | 緑 | — | — | — | A |
| `SceneDirectorFailedLoadCleanupTests.Recover_FailedAfterUnload_LoggedAndRemoved_AllowsReAdd_Continued` | 赤 | — | — | 赤 |  |
| `SceneDirectorFailedLoadCleanupTests.Recover_FailedPreUnload_LoggedAndRemoved_AllowsReAdd_Continued` | 赤 | — | — | 赤 |  |
| `SceneDirectorFailedLoadCleanupTests.Recover_FailedUnityUnload_QuarantinesName_Continued` | — | — | — | — |  |
| `SceneDirectorFailedLoadCleanupTests.Recover_PreUnloadHookFails_RemovesAndLogsHookOnce_Continued` | 緑 | — | — | — | A |
| `SceneDirectorFailedLoadCleanupTests.Recover_PreUnloadHookFails_RemovesAndLogsHookOnce_Substitute` | 緑 | — | — | — | B |
| `SceneDirectorFailedLoadCleanupTests.UnloadScene_DuringFailedAdd_DoesNotLeavePending_Continued` | 緑 | — | — | — | A |
| `SceneDirectorSceneScopedAssetLoadTests.DirectUnloadDuringOnLoadedAssetLoad_RunsOnceAfterStable_AndLeavesNoOwner_Continued` | 緑 | — | 赤 | — | A |
| `SceneDirectorSceneScopedAssetLoadTests.ParentUnloadDuringChildOnLoadedAssetLoad_RunsOnceAfterStable_AndLeavesNoOwner_Continued` | 赤 | — | 赤 | — |  |
| `SceneDirectorTelemetryTests.DeferredUnloadAndRepeat_AreSeparateRequests_Continued` | 緑 | — | — | — | A |
| `SceneDirectorTelemetryTests.StableMarkerBindsExactInstanceBeforeReady_Continued` | 緑 | — | — | — | B |
| `SceneDirectorTransitionTests.SwitchScene_FromOwnOnStabled_ThenHookThrows_Returns_Continued` | 緑 | — | — | — | B |
| `SceneFailureReclaimTests.AutoCreatedAncestorJoiner_ChildPreLoadFault_AncestorReachesReady_Continued` | 緑 | — | — | — | A（m-G4 で赤） |
| `SceneFailureReclaimTests.DeferredRemoveReleaseFailure_FirstRemoveFails_Continued` | — | — | — | — |  |
| `SceneFailureReclaimTests.NestedLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes_Continued` | 緑 | — | 赤 | 赤 | A |
| `SceneFailureReclaimTests.NestedLoadedFault_FaultsOnTwoLevels_ReclaimCompletes_Continued` | 緑 | — | 赤 | 赤 | A |
| `SceneFailureReclaimTests.RecreatedNecessaryChildFault_KeepsReadyParent_Continued` | 緑 | — | — | 赤 | B |
| `SceneFailureReclaimTests.RootLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes_Continued` | 緑 | — | 赤 | 赤 | A |
| `SceneFailureReclaimTests.RootLoadedFault_LoadingIncrementalChildPreUnloadFails_RemovedOnce_Continued` | 緑 | — | 赤 | — | A |
| `SceneFailureReclaimTests.RootLoadedFault_LoadingIncrementalChildPreUnloadFails_RemovedOnce_Substitute` | 緑 | — | 赤 | — | A |
| `SceneFailureReclaimTests.UserRemoveOfIncrementalChild_ParentFailsMidway_KeepsNormalHookHandling_Continued` | 赤 | — | 赤 | — |  |
| `SceneInstanceContractTests.Dispose_ClosesSupersededUnregisteredGeneration_Continued` | — | — | — | — |  |
| `SceneInstanceContractTests.ReadyNotification_Reentry_Continued` | 赤 | — | — | 赤 |  |
| `SceneInstanceContractTests.StabledRemovesOwnAncestor_NotReady_Continued` | 緑 | — | — | — | A |
| `SceneInstanceContractTests.StabledRemovesOwnAncestor_NotReady_Substitute` | 緑 | — | — | — | A |
| `SceneLegacyCompatTests.PendingInstance_AfterTaskAndHideRunAfterRemovalStarts_Continued` | 緑 | — | — | — | A |
| `SceneLegacyCompatTests.UnloadDuringAncestorLoad_CancelsInWindow_Continued` | 緑 | — | 赤 | — | A |
| `SceneOperationBoundaryTests.DisposeDuringHooks_BlocksFurtherTransitions_Continued` | — | — | — | — |  |
| `SceneOperationBoundaryTests.OnDemandChild_JoinsEndsAndReenters_Continued` | 緑 | — | — | 赤 | B |
| `SceneOperationTests.ParentOwnsChild_DuplicateUnloadJoins_Continued` | 赤 | — | 赤 | — |  |
| `SceneOperationTests.ReentrantRemoval_KeepsSuccessorPendingUnload_Continued` | 緑 | — | — | — | A |
| `SceneOperationTests.ReentrantRemoval_KeepsSuccessorPendingUnload_Substitute` | 赤 | — | — | 赤 |  |
| `SceneOperationTests.Reentry_DoesNotAdoptOldTarget_Continued` | 緑 | — | — | 赤 | B |
| `SceneOperationTests.StabledFault_RetainsTargetUntilRemoval_Continued` | 緑 | — | 赤 | — | A |
| `SceneRemovalFailureTests.CleanupFaults_CancelCleanup_ContinueLoggedOnce_Continued` | 緑 | — | — | 赤 | B |
| `SceneRemovedLoadFailureTests.LegacyUnload_InOnStabled_ThenOwnOnStabledThrows_Converges_Continued` | 緑 | — | 赤 | 赤 | B |
| `SceneRemovedLoadFailureTests.Remove_DuringLoad_NoFault_ReachesReadyThenRemoved_Continued("NLoad")` | 赤 | 赤 | 赤 | 赤 |  |
| `SceneRemovedLoadFailureTests.Remove_DuringLoad_NoFault_ReachesReadyThenRemoved_Continued("NLoaded")` | 赤 | 赤 | 赤 | 赤 |  |
| `SceneRemovedLoadFailureTests.Remove_DuringLoad_NoFault_ReachesReadyThenRemoved_Continued("NStabled")` | 緑 | 赤 | 赤 | 赤 | B |
| `SceneRemovedLoadFailureTests.Remove_DuringLoad_NoFault_ReachesReadyThenRemoved_Continued("PLoad")` | 赤 | 緑 | 赤 | 赤 |  |
| `SceneRemovedLoadFailureTests.Remove_DuringLoad_NoFault_ReachesReadyThenRemoved_Continued("PLoaded")` | 赤 | 赤 | 赤 | 赤 |  |
| `SceneRemovedLoadFailureTests.Remove_DuringLoad_NoFault_ReachesReadyThenRemoved_Continued("PStabled")` | 緑 | 赤 | 赤 | 赤 | B |
| `SceneRemovedLoadFailureTests.Remove_DuringLoad_ThenOwnOnStabledThrows_Converges_Continued("NLoad")` | 赤 | 赤 | 赤 | 赤 |  |
| `SceneRemovedLoadFailureTests.Remove_DuringLoad_ThenOwnOnStabledThrows_Converges_Continued("NLoaded")` | 赤 | 赤 | 赤 | 赤 |  |
| `SceneRemovedLoadFailureTests.Remove_DuringLoad_ThenOwnOnStabledThrows_Converges_Continued("NStabled")` | 緑 | 赤 | 赤 | 赤 | B |
| `SceneRemovedLoadFailureTests.Remove_DuringLoad_ThenOwnOnStabledThrows_Converges_Continued("PLoad")` | 赤 | 緑 | 赤 | 赤 |  |
| `SceneRemovedLoadFailureTests.Remove_DuringLoad_ThenOwnOnStabledThrows_Converges_Continued("PLoaded")` | 赤 | 赤 | 赤 | 赤 |  |
| `SceneRemovedLoadFailureTests.Remove_DuringLoad_ThenOwnOnStabledThrows_Converges_Continued("PStabled")` | 緑 | 赤 | 赤 | 赤 | B |
| `SceneStreamingBackendTests.RequestAdd_AfterParentClosing_IsRejectedAndObserved_Continued` | — | — | — | — |  |
| `SceneStreamingBackendTests.RequestRemove_WritesVerboseUnloadSpan_Continued` | 赤 | — | — | — |  |
| `SceneTelemetryOffTests.OffSkipsObservationAcrossOutcomes_Continued` | 緑 | — | — | — | B |
| `SceneTransitionsTests.Switch_FromOwnOnStabled_ThenHookThrows_ResultIsTerminal_Continued` | 緑 | — | — | — | B |
| `SceneTransitionsTests.TransitionChain_ResultShape_ExitsAfterReady_Continued` | 緑 | — | — | — | B |
| `SceneTreeClosureTests.LateActiveChild_StabledAwaitsParentRemoval_Converges_Continued` | 赤 | — | — | — |  |
| `SceneTreeClosureTests.ParentRemove_ChildFailsAfterDeadline_ReclaimEndsChild_Continued` | 赤 | — | 赤 | — |  |
| `SceneTreeClosureTests.ParentRemove_ConsumesChildPendingUnloadOnce_Continued` | 赤 | — | 赤 | — |  |
| `SceneTreeClosureTests.ParentRemove_WaitsChild_LineageOnlyAdmission_Continued` | 赤 | — | — | — |  |
| `SceneTreeClosureTests.ReservedChildReadyEvent_RejectsGrandchildUnderUnmarkedParent_Substitute` | 緑 | — | — | — | A |
| `SceneTreeClosureTests.StuckDrain_SnapshotShowsSubtreeAndReservations_Continued` | 赤 | — | — | — |  |
| `SceneUpdateActivationGateTests.ReleaseFailed_OnCancelCleanup_DoesNotBlockOtherScenesActivation_Substitute` | — | — | — | — |  |
| `SceneUpdateActivationGateTests.Removal_ViewOutInProgress_KeepsGateClosed_Continued` | 赤 | — | — | — |  |
| `ScenesDebugCommandHandlerTests.Handler_PendingUnloadAfterPointOfNoReturn_IsMarkedOnlyOnThatRow_Continued` | 緑 | — | — | — | A |
| `SeasonMajorEventPlayTests.SessionUnloadDuringEventLoad_EventEndsAfterPending_AndRequestsAreRejected_Continued` | 赤 | — | — | — |  |
| `StreamingIntegrationTests.Backend_RequestAdd_PropagatesPriorityAndVerboseTelemetry_Continued` | 緑 | — | — | — | A |
| `StreamingIntegrationTests.PendingUnload_CellStabilizes_ThenAutoUnloads_Continued` | 緑 | — | — | — | A |
| `VfxSystemSceneDirectorTests.CancelDuringPreLoad_DestroysAtLoadCanceled_Continued` | — | — | — | — |  |

## 替えた言明の一覧

「前提」の行は、注入した例外・握った段・再入が起きるかの予想が、対照と候補で違う物だけを出した。log の行は、その log が出るか。場面の名前が違うだけで同じ期待の行は、別の行のまま残した。

| test | 言明 | 対照 | 候補 |
|---|---|---|---|
| `VfxSystemSceneDirectorTests.CancelDuringPreLoad_DestroysAtLoadCanceled_Continued` | unload に入った時の VFX の破棄の数（-1 は unload なし） | 1 | -1 |
| `SceneDemandTests.MutualDemand_BothWithdrawnBeforePoNR_BothCleaned_Continued` | AC18-a: N ends Withdrawn | Withdrawn | ParentRemoved |
| `SceneDemandTests.PendingUnload_ConsumedAtReady_AutoCreatedAncestor_Continued` | AC6-c: removed at its Ready | True | False |
| `SceneDemandTests.PendingUnload_ConsumedAtReady_IncrementalChild_Continued` | AC6-a: removed at its Ready | True | False |
| `SceneDemandTests.RemoveLoading_AfterPoNR_WaitsEnded_Continued` | end.ReachedReady | True | False |
|  | AC10-b: the request is Ready (T9) | none | NotReady:Removed |
| `SceneDemandTests.ReservedAncestor_NameOnlyChildAdd_LiftsReservation_Continued` | T4: C の Add の決着 | none | Rejected:ParentLeaving |
|  | T4: C is under the reserved P | True | False |
|  | T4: P reached Ready | True | False |
|  | T4: P の終わり | alive | Withdrawn |
|  | T4: the new child's demand lifts P's reservation | 0 | 1 |
|  | G2: P の終わりの時点で片付いていない個体 | P は終わっていない |  |
| `SceneDemandTests.SharedAncestor_WithdrawOneCell_KeepsAncestorAndOther_Continued` | 前提: AC4: 祖先のロード中に Cell_B が PreLoaded | True | False |
| `SceneDemandTests.SharedAncestorLoadStartedByOther_NotCanceled_Continued` | 前提: AC5-d: 祖先のロード中に CellA が PreLoading | True | False |
| `SceneDemandTests.SoleWithdraw_AfterPoNR_ReadyThenRemoved_Continued` | end.ReachedReady | True | False |
|  | AC5-b: OnStabled once | 1 | 0 |
|  | AC5-b: legacy Removed | Removed | CancelCleanedUp |
| `SceneDemandTests.WithdrawAfterPoNR_NewAddBeforeReady_KeepsInstance_Continued` | AC5-c: the reservation is undone (same instance) | True | False |
|  | AC5-c: unload の回数 | 0 | 1 |
|  | AC5-c: 1 つ目の個体の終わり | same | Withdrawn |
| `SceneDirectorCancellationTests.UnloadScene_AfterPNR_RegistersPendingUnload_Continued` | PNR 通過後の UnloadScene はペンディングに登録されるべき | True | False |
| `SceneDirectorContentLoaderTests.DeclaredSnapshotScene_CanceledInPreLoad_IsCleanedUpThroughTheRegistryOnly_Continued` | 名前の unload に落とさず、台帳経由（台帳に無いので何もしない） | (Snap, True) |  |
| `SceneDirectorDebugSnapshotTests.Capture_DuringCancelCleanup_ShowsLoadCanceled_Continued` | 前提: 取消の片付けの unload の中で写せた | True | False |
|  | 途中の状態をそのまま写す | LoadCanceled | none |
| `SceneDirectorFailedLoadCleanupTests.Recover_ChildPreUnloadHookFails_RemovesWholeGroup_Continued` | director.HasPendingUnload('ChildA') | True | False |
| `SceneDirectorFailedLoadCleanupTests.Recover_FailedAfterUnload_LoggedAndRemoved_AllowsReAdd_Continued` | log: Cleanup failure: a stage that returned after the close of TestScene .*ViewIn failure after unload started | False | True |
|  | 旧い Add の結果 | InvalidOperationException | none |
| `SceneDirectorFailedLoadCleanupTests.Recover_FailedPreUnload_LoggedAndRemoved_AllowsReAdd_Continued` | log: Cleanup failure: a stage that returned after the close of TestScene .*ViewIn failure after unload started | False | True |
|  | 旧い Add の結果 | InvalidOperationException | none |
| `SceneDirectorFailedLoadCleanupTests.Recover_FailedUnityUnload_QuarantinesName_Continued` | log: Cleanup failure: a stage that returned after the close of TestScene .*ViewIn failure after unload started | False | True |
|  | 旧い Add の結果 | InvalidOperationException | none |
|  | Unload の結果 | Unity unload failure | Unity unload failure |
| `SceneDirectorFailedLoadCleanupTests.Recover_PreUnloadHookFails_RemovesAndLogsHookOnce_Continued` | director.HasPendingUnload('TestScene') | True | False |
|  | log: Cleanup failure: OnPreUnLoadedImpl of TestScene .*PreUnload always fails | True | False |
|  | the legacy Add throws the original failure | ViewIn failure | none |
|  | 前提: PreUnload が投げた | True | False |
| `SceneDirectorFailedLoadCleanupTests.Recover_PreUnloadHookFails_RemovesAndLogsHookOnce_Substitute` | log: Cleanup failure: a stage that returned after the close of TestScene .*ViewIn failure | False | True |
|  | the legacy Add throws the original failure | ViewIn failure | none |
| `SceneDirectorFailedLoadCleanupTests.UnloadScene_DuringFailedAdd_DoesNotLeavePending_Continued` | 前提: OnLoaded が投げた | True | False |
|  | 旧い Add の結果 | InvalidOperationException | none |
| `SceneDirectorSceneScopedAssetLoadTests.DirectUnloadDuringOnLoadedAssetLoad_RunsOnceAfterStable_AndLeavesNoOwner_Continued` | Stable に到達していない | True | False |
| `SceneDirectorSceneScopedAssetLoadTests.ParentUnloadDuringChildOnLoadedAssetLoad_RunsOnceAfterStable_AndLeavesNoOwner_Continued` | Stable に到達していない | True | False |
| `SceneDirectorTelemetryTests.DeferredUnloadAndRepeat_AreSeparateRequests_Continued` | Unload の span: Deferred | 1 | 0 |
|  | Unload の span: AlreadyDeferred | 1 | 1 |
| `SceneDirectorTelemetryTests.StableMarkerBindsExactInstanceBeforeReady_Continued` | telemetry: Stable の印 | ScenePhase/Initializing/True/True/True |  |
|  | telemetry: Stable の印の数 | 1 | 0 |
|  | telemetry: PreUnloading の span | True | False |
|  | telemetry: Initializing の span に印が無い | False/False |  |
| `SceneDirectorTransitionTests.SwitchScene_FromOwnOnStabled_ThenHookThrows_Returns_Continued` | AC25b: the Add of Y has not started | True | False |
|  | P の要求 | NotReady:Failed | NotReady:Removed |
| `SceneFailureReclaimTests.AutoCreatedAncestorJoiner_ChildPreLoadFault_AncestorReachesReady_Continued` | AC16: Season waits for Cell_A's flow | True | False |
| `SceneFailureReclaimTests.DeferredRemoveReleaseFailure_FirstRemoveFails_Continued` | T9: the request | none | NotReady:Removed |
|  | T9: the request is Ready | True | False |
| `SceneFailureReclaimTests.NestedLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes_Continued` | M ends | ParentRemoved | Failed |
| `SceneFailureReclaimTests.NestedLoadedFault_FaultsOnTwoLevels_ReclaimCompletes_Continued` | every child ends | ParentRemoved | ParentRemoved |
|  | every child ends | ParentRemoved | Failed |
| `SceneFailureReclaimTests.RecreatedNecessaryChildFault_KeepsReadyParent_Continued` | P's group is {P, N} | 2 | 0 |
|  | the ended N leaves P's group (round 0) | 1 | 0 |
|  | the recreated N does not join the finished P's group | 1 | 0 |
|  | the ended N leaves P's group (round 1) | 1 | 0 |
|  | Director.GroupMemberCount('P') | 1 | 0 |
| `SceneFailureReclaimTests.RootLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes_Continued` | A ends (the held legacy Unload decided Removed first) | Removed | ParentRemoved |
| `SceneFailureReclaimTests.RootLoadedFault_LoadingIncrementalChildPreUnloadFails_RemovedOnce_Continued` | log: Cleanup failure: OnPreUnLoadedImpl of I .*ss1 IA child PreUnload always fails | True | False |
|  | I's PreUnload is called once | 1 | 0 |
|  | 前提: I の PreUnload が投げた | True | False |
| `SceneInstanceContractTests.Dispose_ClosesSupersededUnregisteredGeneration_Continued` | AC9: X0, X1 and X2 are alive | alive/alive/alive | alive/Removed/alive |
|  | AC9: X1 ends DirectorClosed | DirectorClosed | Removed |
|  | AC9: Remove(X1) settles | ObjectDisposedException | none |
| `SceneInstanceContractTests.ReadyNotification_Reentry_Continued` | AC20 (b): 出し直しの節目 | Ready | CancelCleanedUp |
| `SceneInstanceContractTests.StabledRemovesOwnAncestor_NotReady_Continued` | 前提: AC17 preloaded root: 旧い Add の時点で Root が閉じる途中 | True | False |
|  | AC17 preloaded root: legacy Add after the closing started (T13) | InvalidOperationException | none |
|  | 前提: AC17 auto-created root: 旧い Add の時点で Root が閉じる途中 | True | False |
|  | AC17 auto-created root: legacy Add after the closing started (T13) | InvalidOperationException | none |
| `SceneLegacyCompatTests.PendingInstance_AfterTaskAndHideRunAfterRemovalStarts_Continued` | the Unload is deferred | True | False |
|  | afterOnLoadedTask runs after the removal started | True | null |
| `SceneLegacyCompatTests.UnloadDuringAncestorLoad_CancelsInWindow_Continued` | 前提: Cell が、World のロード中に始まっている | True | False |
|  | CountEvents('CancelCleanedUp:Cell') | 1 | 0 |
|  | worldEnd.ReachedReady | True | False |
| `SceneOperationBoundaryTests.DisposeDuringHooks_BlocksFurtherTransitions_Continued` | AC7: no transition after disposal | None | PreLoading |
| `SceneOperationBoundaryTests.OnDemandChild_JoinsEndsAndReenters_Continued` | AC6: deferred | True | False |
|  | AC6: reason read after the fact | Removed | CancelCleanedUp |
|  | AC6: reason read again | Removed | CancelCleanedUp |
| `SceneOperationTests.ParentOwnsChild_DuplicateUnloadJoins_Continued` | AC2 late joins the leader | True | False |
| `SceneOperationTests.ReentrantRemoval_KeepsSuccessorPendingUnload_Continued` | 前提: AC2 cancel: 次の個体がロードの途中に居る | True | False |
|  | AC2 cancel successor keeps its pending unload | True | False |
|  | AC2 cancel: 次の世代が登録された | True | False |
|  | 前提: AC2 failure: 次の個体がロードの途中に居る | True | False |
|  | AC2 failure successor keeps its pending unload | True | False |
|  | AC2 failure: 次の世代が登録された | True | False |
|  | AC2 pending: old deferred | True | False |
|  | 前提: AC2 pending: 次の個体がロードの途中に居る | True | False |
|  | AC2 pending successor keeps its pending unload | True | False |
|  | AC2 pending: 次の世代が登録された | True | False |
| `SceneOperationTests.Reentry_DoesNotAdoptOldTarget_Continued` | AC2: 3 つ目の世代が登録された | True | False |
| `SceneOperationTests.StabledFault_RetainsTargetUntilRemoval_Continued` | AC3: removed once after Stable | Removed | CancelCleanedUp |
|  | AC3: one removal per instance | 2 | 1 |
|  | AC3: no Removed on disposal | 2 | 1 |
| `SceneRemovalFailureTests.CleanupFaults_CancelCleanup_ContinueLoggedOnce_Continued` | log: Cleanup failure: cancel\ callback of D .*d\ cancel\ callback\ fault | False | True |
|  | log: Cleanup failure: cancel\ callback of D .*d\ cancel\ callback\ fault | True | False |
| `SceneRemovedLoadFailureTests.Remove_DuringLoad_NoFault_ReachesReadyThenRemoved_Continued` | 実体のロードの成功 N/M/P | 1/1/1 | 0/0/1 |
|  | OnLoaded の終わり N/M/P | 1/1/1 | 0/0/0 |
|  | 前提: G3 を見られる（N か M の OnPreUnLoaded が在る） | True | False |
|  | Remove/PLoad/None P reached Ready | True | False |
|  | 要求の結果 | none | NotReady:Removed |
|  | Remove/PLoad/None removal reached Ready | True | False |
|  | 実体のロードの成功 N/M/P | 1/1/1 | 1/1/1 |
|  | OnLoaded の終わり N/M/P | 1/1/1 | 0/1/0 |
|  | Remove/NLoad/None P reached Ready | True | False |
|  | Remove/NLoad/None removal reached Ready | True | False |
|  | OnLoaded の終わり N/M/P | 1/1/1 | 1/1/0 |
|  | Remove/NLoaded/None P reached Ready | True | False |
|  | Remove/NLoaded/None removal reached Ready | True | False |
|  | Remove/NStabled/None P reached Ready | True | False |
|  | Remove/NStabled/None removal reached Ready | True | False |
|  | OnLoaded の終わり N/M/P | 1/1/1 | 1/1/1 |
|  | Remove/PLoaded/None P reached Ready | True | False |
|  | Remove/PLoaded/None removal reached Ready | True | False |
|  | Remove/PStabled/None P reached Ready | True | False |
|  | Remove/PStabled/None removal reached Ready | True | False |
| `SceneRemovedLoadFailureTests.Remove_DuringLoad_ThenOwnOnStabledThrows_Converges_Continued` | 実体のロードの成功 N/M/P | 1/1/1 | 0/0/1 |
|  | OnLoaded の終わり N/M/P | 1/1/1 | 0/0/0 |
|  | 前提: G3 を見られる（N か M の OnPreUnLoaded が在る） | True | False |
|  | 前提: P の OnStabled が投げた | True | False |
|  | Remove/PLoad/PStabled P reason | Failed | Removed |
|  | Remove/PLoad/PStabled P failure | thrown | null |
|  | Remove/PLoad/PStabled request end | Failed | Removed |
|  | Remove/PLoad/PStabled removal end | Failed | Removed |
|  | 実体のロードの成功 N/M/P | 1/1/1 | 1/1/1 |
|  | OnLoaded の終わり N/M/P | 1/1/1 | 0/1/0 |
|  | Remove/NLoad/PStabled P reason | Failed | Removed |
|  | Remove/NLoad/PStabled P failure | thrown | null |
|  | Remove/NLoad/PStabled request end | Failed | Removed |
|  | Remove/NLoad/PStabled removal end | Failed | Removed |
|  | OnLoaded の終わり N/M/P | 1/1/1 | 1/1/0 |
|  | Remove/NLoaded/PStabled P reason | Failed | Removed |
|  | Remove/NLoaded/PStabled P failure | thrown | null |
|  | Remove/NLoaded/PStabled request end | Failed | Removed |
|  | Remove/NLoaded/PStabled removal end | Failed | Removed |
|  | Remove/NStabled/PStabled P reason | Failed | Removed |
|  | Remove/NStabled/PStabled P failure | thrown | null |
|  | Remove/NStabled/PStabled request end | Failed | Removed |
|  | Remove/NStabled/PStabled removal end | Failed | Removed |
|  | OnLoaded の終わり N/M/P | 1/1/1 | 1/1/1 |
|  | Remove/PLoaded/PStabled P reason | Failed | Removed |
|  | Remove/PLoaded/PStabled P failure | thrown | null |
|  | Remove/PLoaded/PStabled request end | Failed | Removed |
|  | Remove/PLoaded/PStabled removal end | Failed | Removed |
|  | Remove/PStabled/PStabled P reason | Failed | Removed |
|  | Remove/PStabled/PStabled P failure | thrown | null |
|  | Remove/PStabled/PStabled request end | Failed | Removed |
|  | Remove/PStabled/PStabled removal end | Failed | Removed |
| `ScenesDebugCommandHandlerTests.Handler_PendingUnloadAfterPointOfNoReturn_IsMarkedOnlyOnThatRow_Continued` | 前提: PoNR の後の UnloadScene は待ちに入る | True | False |
|  | pendingUnload の行 | TestScene |  |
| `SceneTelemetryOffTests.OffSkipsObservationAcrossOutcomes_Continued` | telemetry: ScenePhase | True | False |
|  | director.HasPendingUnload(Identity) | True | False |
|  | telemetry: 1 回目の Unload の stage | Deferred | CancelRequested |
|  | telemetry: 新しい Add の memory | 2 | 0 |
|  | telemetry: 新しい Add の span | 1 | 0 |
|  | telemetry Off: SceneLoad/Completed | 0 | 0 |
|  | telemetry: 撤去の span の終端の数 | 1 | 0 |
|  | telemetry: 新しい Remove の memory | 2 | 0 |
|  | telemetry: 新しい Remove の span | 1 | 0 |
|  | telemetry Off: SceneUnload/Completed | 0 | 0 |
|  | ((SceneInstance)instance).RemoveTelemetryLevel | Verbose | null |
|  | telemetry: 新しい Remove の受理の記録 | 1 | 0 |
|  | telemetry Off: SceneUnload/Deferred | 0 | 0 |
|  | Add の結果 | none | NotReady:Removed |
|  | end.ReachedReady | True | False |
|  | telemetry: 遅らせた Remove の memory | 2 | 0 |
|  | telemetry: 遅らせた Remove の span | 1 | 0 |
|  | telemetry Verbose: SceneLoad/Completed | 1 | 0 |
|  | telemetry Verbose: SceneUnload/Completed | 1 | 0 |
|  | telemetry Verbose: SceneUnload/Deferred | 1 | 0 |
|  | telemetry: 閉じた span | False/True |  |
|  | deferred.RemoveTelemetryLevel | Verbose | null |
|  | spy.UnloadSpans | 1 | 0 |
|  | telemetry: 撤去の span の行 | True/Verbose |  |
| `SceneTransitionsTests.Switch_FromOwnOnStabled_ThenHookThrows_ResultIsTerminal_Continued` | AC25a: the Add of Y has not started | True | False |
|  | AC25a: accepted | Pending | Completed |
|  | P の要求 | NotReady:Failed | NotReady:Removed |
| `SceneTransitionsTests.TransitionChain_ResultShape_ExitsAfterReady_Continued` | In が、要求の戻りの時点でまだ在る | True | False |
| `SceneTreeClosureTests.LateActiveChild_StabledAwaitsParentRemoval_Converges_Continued` | 前提: AC8(c) new: L の OnStabled に入った | True | False |
|  | AC8(c) new: hook の待ちが戻った | True | False |
|  | 前提: AC8(c) legacy: L の OnStabled に入った | True | False |
|  | AC8(c) legacy: hook の待ちが戻った | True | False |
| `SceneTreeClosureTests.ParentRemove_ChildFailsAfterDeadline_ReclaimEndsChild_Continued` | log: a stage that returned after the close of C .*ss2 p1-1 loaded fault | False | True |
| `SceneTreeClosureTests.ParentRemove_ConsumesChildPendingUnloadOnce_Continued` | AC9(b): the legacy pending unload is set | True | False |
|  | CountEvents('Removed:C') | 1 | 0 |
| `SceneTreeClosureTests.ParentRemove_WaitsChild_LineageOnlyAdmission_Continued` | AC1(7): admitted with Lineage only (no parent bound) | null | P |
|  | AC1(7): the admitted generation ends in the synchronous closing section | True | False |
|  | AC1(7): the legacy OnDemand request ends with the legacy type for a parent that left after admission | Canceled | none |
|  | AC1(7): no factory for C | 0 | 1 |
| `SceneTreeClosureTests.ReservedChildReadyEvent_RejectsGrandchildUnderUnmarkedParent_Substitute` | 取り下げの直後の N.IsClosing（合否に入れない記録） | False | True |
| `SceneTreeClosureTests.StuckDrain_SnapshotShowsSubtreeAndReservations_Continued` | AC13: C is reserved by the parent removal | True | False |
| `SceneUpdateActivationGateTests.Removal_ViewOutInProgress_KeepsGateClosed_Continued` | AC3: the lifecycle state is still Stable during ViewOut | True | False |
| `SceneStreamingBackendTests.RequestAdd_AfterParentClosing_IsRejectedAndObserved_Continued` | telemetry: セルの SceneLoad の span が在る | True | False |
| `SceneStreamingBackendTests.RequestRemove_WritesVerboseUnloadSpan_Continued` | (a): 撤去の span | Completed:Verbose |  |
|  | (b): 撤去の span | CancelRequested:Verbose |  |
|  | (c)(e): 撤去の span | Deferred:Verbose,Deferred:Verbose,Completed:Verbose |  |
|  | (d)(g): 撤去の span | Deferred:Verbose,AlreadyDeferred:Verbose,Completed:Verbose |  |
|  | (f)(g): 撤去の span | AlreadyUnloading:Verbose,Completed:Summary |  |
| `StreamingIntegrationTests.Backend_RequestAdd_PropagatesPriorityAndVerboseTelemetry_Continued` | telemetry: SceneLoad の span が在る | True | False |
|  | telemetry: SceneUnload の span | Verbose | none |
| `StreamingIntegrationTests.PendingUnload_CellStabilizes_ThenAutoUnloads_Continued` | PoNR 通過後に desired から外れたセルは保留アンロードへ登録されるべき。 | True | False |
|  | 対象のセルの終わり | True | False |
| `DistanceBranchClosureTests.CloseAtPreLoaded_ReclaimsDespiteIgnoredCancel_Continued` | AC9 preloaded: the cancel cleanup calls the unload once | 1 | 0 |
| `DistanceBranchClosureTests.CloseAtPreLoaded_StabledCancel_ReclaimsChild_Continued` | AC9 preloaded stabled-cancel: the cancel cleanup calls the unload once | 1 | 0 |
| `DistanceBranchClosureTests.CloseDuringPreLoadingEvent_ReclaimsOnlySelectedChild_Continued` | AC9 preloading: the cancel cleanup calls the unload once | 1 | 0 |
|  | AC9 preloading stabled-fault: the cancel cleanup calls the unload once | 1 | 0 |
| `DistanceSeasonIntegrationTests.DeferredRemove_SwitchesWithoutReentry_Continued` | AC1: 保留の Unload | True | False |
|  | AC1: Removed の数 | 1 | 0 |
| `DistanceSeasonIntegrationTests.ParentExit_WaitsForLoadingCell_Continued` | AC4: cell removed once | 1 | 0 |
| `DistanceSeasonIntegrationTests.RepeatedVisits_KeepOnlyLiveTargets_Continued` | AC5: 保留の Unload の回数 | 50 | 0 |
|  | AC5 held: director keeps the in-flight Add | True | False |
| `MajorEventDriverTests.CompletionDuringLoading_EndsAndUnloadsOnce_Continued` | Event が Ready に達した | True | False |
| `MajorEventDriverTests.TerminalDuringLoading_ReturnsToIdleOnlyAfterAddEnds_Continued` | Event が Ready に達した | True | False |
| `SeasonMajorEventPlayTests.SessionUnloadDuringEventLoad_EventEndsAfterPending_AndRequestsAreRejected_Continued` | Session の unload の開始の直後に Season の unload が始まった（drain の前） | True | False |
|  | Session の unload が Event の終端の前に戻った | 1 | 0 |
|  | Event のロード中に Season の unload が始まった（drain の前） | False | True |

## 書き換えの 2 巡目（W5b の指摘の直し。候補で流す前に固定）

記録の確認（W5b）で見つけた、言明の弱い所を直す。候補の期待値を替えた所は無い。

代わりの検査 `SceneOperationTests.ReentrantRemoval_KeepsSuccessorPendingUnload_Substitute`（cancel・failure・pending の 3 経路。両側で同じ期待値）:

| 保証 | 操作の後に読む公開の結果 | 期待値 |
|---|---|---|
| G1 | 前の `BeginAdd` の結果。次の `BeginAdd` の結果と `Remove` の決着 | 前は failure だけ `InvalidOperationException`、ほかは正常。次は正常に戻る。撤去は `Removed` |
| G2 | `Remove(次の個体)` の決着の継続と、最後に、個体ごとの実体の出し入れと hook の対 | 残り無し |
| G6 | 次の個体のロードの途中で、前の個体の終わりと残り。次の PreLoad の始めの重なり | 終わっている。残り無し。重なり無し |

`PREMISE`（両側で true）: 終わりの通知の中で出した次の個体が、ロードの途中に居る。元の件は G2 までとし、G6 をここへ移す（候補では、次の個体が PreLoad も始めずに終わるので、元の件では観測できない）。

| 直した所 | 足した言明 | 期待値（両側） |
|---|---|---|
| 旧い Add の戻りを読む 9 か所（8 本） | 個体の終わりを待つ前に、旧い Add が戻った時点で名前が外れている | 外れている |
| `DeferredRemoveReleaseFailure_FirstRemoveFails` | `Removed` と `CancelCleanedUp` の和。解放が投げた回数 | 0、1 |
| `SwitchScene_FromOwnOnStabled_…`・`Switch_FromOwnOnStabled_…` | 切り替え先の Y を作る時点の P・N・M の残り | 無し |
| `Recover_FailedAfterUnload_…`・`Recover_FailedPreUnload_…` | 旧い Unload の戻りの継続で読む残り | 無し |
| `ParentRemove_WaitsChild_LineageOnlyAdmission` | P を閉じ始めた後に C を作った回数 | 0 |

印の直し: `SceneRemovedLoadFailureTests` は、退場の hook を始めた子が居る時だけ G3 の印を書く。`StabledRemovesOwnAncestor_NotReady` と `SessionUnloadDuringEventLoad_…` の印の説明を、実際の言明に合わせた。

**結果（`06ee5ca7`）:** 対照・候補とも 87 件が全部通過し、上の期待値と一致した。代わりの検査は、m-G2 と m-G6 で赤になる。`Recover_Failed…` の 2 本は、m-G2 で緑から赤に変わった。切り替えの 2 本は m-G2 で緑のまま（理由 B。候補では、P の片付けが旧い Unload の呼び出しの中で同期に終わる）。
