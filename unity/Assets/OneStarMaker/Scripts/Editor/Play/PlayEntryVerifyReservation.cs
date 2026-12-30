#nullable enable

using System;
using System.Threading.Tasks;
using OneStarMaker.Build.Selection;
using UnityEditor;
using UnityEngine;

namespace OneStarMaker.Editor.Play
{
    /// <summary>窓の Verify の予約の口。test と実 Editor の検証は必要な口（Verify の末端など）だけを差し替える。</summary>
    internal sealed class PlayEntryVerifyPorts
    {
        /// <summary>押下の OnGUI の後に呼ぶ（製品は <c>EditorApplication.delayCall</c>）。</summary>
        internal Action<Action> Schedule { get; set; } = action => action();
        /// <summary>新しい操作の入口の判定（製品は <see cref="PlayHostAccess.ForNewOperation"/>）。未採用は null、未準備・不正は例外。</summary>
        internal Func<PlayEntryHost?> Host { get; set; } = () => null;
        /// <summary>今保存している Run Purpose。</summary>
        internal Func<PlayEntryHost, string> CurrentRunPurpose { get; set; } = PlayEntrySettings.RunPurposeOf;
        /// <summary>引き受けを止める Editor の状態（Play・compile・検証 Play の実行中・入口の待ち）。無ければ null。</summary>
        internal Func<PlayRefusal?> BusyReason { get; set; } = () => null;
        /// <summary>検証 Play の本体（製品は <see cref="VerifyPlayLauncher.VerifyAsync"/> の対話あり）。</summary>
        internal Func<BuildPurposeDeclaration, Task<VerifyPlayOutcome>> Verify { get; set; } =
            _ => throw new InvalidOperationException("Verify is not set.");
        internal Action<string> Report { get; set; } = _ => { };
    }

    /// <summary>
    /// 窓の Verify（常設のボタンと回復のボタン）の予約。押した時の宣言を予約し、OnGUI の後に登録・Editor の状態・選択を確かめ直してから
    /// 検証 Play に渡す。選択が変わった・忙しい時は理由を出して渡さない。予約は 1 つだけで、終わり（例外を含む）に解く。main thread だけで使う。
    /// </summary>
    internal sealed class PlayEntryVerifyReservation
    {
        internal static PlayEntryVerifyReservation Shared { get; } = new();

        internal const string RefusalKey = "OSM.PlayEntry.VerifyRefusal.v1";
        private bool _reserved;
        private bool _closedForReload;
        private Action? _pending;

        static PlayEntryVerifyReservation() => AssemblyReloadEvents.beforeAssemblyReload += () => Shared.CloseBeforeReload();

        internal bool IsReserved => _reserved;

        // A reservation queued in this domain cannot begin once reload starts. A Verify already handed off owns its own completion.
        internal bool CloseBeforeReload()
        {
            _closedForReload = true;
            if (_pending == null) return false;
            _pending = null;
            _reserved = false;
            return true;
        }

        /// <summary>予約する。予約しなかった時は理由（予約済み、登録が使えない、表示した宣言が今の選択でない）。</summary>
        internal PlayRefusal? Reserve(string shownDeclaration, PlayEntryVerifyPorts ports, string? shownPressId = null, string legacyJson = "")
        {
            if (ports == null) throw new ArgumentNullException(nameof(ports));
            if (_closedForReload) return PlayRefusal.Create(PlayRefusalCode.ReloadInProgress, "Scripts are being reloaded; verify after the reload.");
            if (_reserved) return PlayRefusal.VerifyReserved();
            PlayEntryHost? host;
            try { host = ports.Host(); }
            catch (Exception ex)
            {
                return (PlayRefusal.FromException(ex) ?? PlayRefusal.Create(PlayRefusalCode.Unexpected, ex.Message))
                    .WithReason("Verify Play is not available: " + ex.Message);
            }
            if (host == null) return PlayHostRead.Unadopted().Refusal;
            var current = ports.CurrentRunPurpose(host);
            if (!string.Equals(current, shownDeclaration, StringComparison.Ordinal))
                return PlayRefusal.Create(PlayRefusalCode.RunPurposeChanged, "The Run Purpose is now " + current + ", not " + shownDeclaration + ". Select " + shownDeclaration + " again to verify it.");
            var recoveryId = shownPressId == null ? null : PlayEntryRecord.ReserveRecovery(shownPressId, legacyJson, shownDeclaration);
            if (shownPressId != null && recoveryId == null)
                return PlayRefusal.Create(PlayRefusalCode.RecoveryUnavailable, "This Play record no longer offers Build with Verify Play.");
            _reserved = true;
            _pending = StartReserved;
            try { ports.Schedule(StartReserved); }
            catch
            {
                _pending = null;
                _reserved = false;
                throw;
            }
            return null;

            void StartReserved()
            {
                if (_pending != StartReserved) return;
                _pending = null;
                _ = RunAsync(shownDeclaration, ports, recoveryId);
            }
        }

        private async Task RunAsync(string declarationName, PlayEntryVerifyPorts ports, string? recoveryId)
        {
            try
            {
                var host = ports.Host();
                if (host == null)
                {
                    Report(ports, declarationName, PlayHostRead.Unadopted().Refusal!.WithReason(
                        "Verify Play for " + declarationName + " was not started: this project does not use the OSM Play entry."));
                    return;
                }
                var busy = ports.BusyReason();
                if (busy != null)
                {
                    Report(ports, declarationName, busy.WithReason("Verify Play for " + declarationName + " was not started: " + busy.Reason));
                    return;
                }
                var current = ports.CurrentRunPurpose(host);
                if (!string.Equals(current, declarationName, StringComparison.Ordinal))
                {
                    Report(ports, declarationName, PlayRefusal.Create(PlayRefusalCode.RunPurposeChanged, "Verify Play for " + declarationName + " was not started: the Run Purpose changed to " + current + "."));
                    return;
                }
                if (!host.TryFind(declarationName, out var declaration))
                {
                    Report(ports, declarationName, PlayRefusal.Create(PlayRefusalCode.DeclarationUnregistered, "Verify Play for " + declarationName + " was not started: the declaration is not registered."));
                    return;
                }
                if (recoveryId != null && !PlayEntryRecord.TakeRecovery(recoveryId, declarationName))
                {
                    Report(ports, declarationName, PlayRefusal.Create(PlayRefusalCode.RecoveryUnavailable, "This Play record no longer offers Build with Verify Play."));
                    return;
                }
                var outcome = await ports.Verify(declaration!);
                if (outcome.Refusal != null)
                {
                    if (recoveryId != null && outcome.Stage == VerifyPlayStage.Start) PlayEntryRecord.RestoreRecovery(recoveryId);
                    Report(ports, declarationName, outcome.Refusal.WithReason(
                        "Verify Play " + declarationName + ": " + outcome.Kind + " at " + outcome.Stage + ": " + outcome.Message));
                }
            }
            catch (Exception ex)
            {
                Report(ports, declarationName, (PlayRefusal.FromException(ex) ?? PlayRefusal.Create(PlayRefusalCode.Unexpected, ex.Message))
                    .WithReason("Verify Play for " + declarationName + " failed: " + ex.Message));
            }
            finally
            {
                _reserved = false;
            }
        }

        [Serializable]
        internal sealed class SavedRefusal
        {
            public string declaration = "";
            public string timestamp = "";
            public string code = "";
            public string reason = "";
            public string nextAction = "";
        }

        internal static void Report(PlayEntryVerifyPorts ports, string declaration, PlayRefusal refusal)
        {
            StoreRefusal(declaration, refusal);
            ports.Report(refusal.ForDisplay());
        }

        internal static void StoreRefusal(string declaration, PlayRefusal? refusal)
        {
            if (refusal == null)
            {
                SessionState.EraseString(RefusalKey);
                return;
            }
            SessionState.SetString(RefusalKey, JsonUtility.ToJson(new SavedRefusal
            {
                declaration = declaration, timestamp = DateTime.UtcNow.ToString("O"), code = refusal.Code.ToString(),
                reason = refusal.Reason, nextAction = refusal.NextAction,
            }));
        }

        internal static SavedRefusal? ReadRefusal()
        {
            var json = SessionState.GetString(RefusalKey, "");
            return json.Length == 0 ? null : JsonUtility.FromJson<SavedRefusal>(json);
        }

        internal static PlayRefusal? CheckBusy(bool running, bool entryIdle) =>
            running ? PlayRefusal.VerifyBusy() : entryIdle ? null : PlayRefusal.EntryBusy();

        /// <summary>製品の口。検証の eval は <see cref="PlayEntryVerifyPorts.Verify"/> だけを build しない spy に替えて同じ予約を通す。</summary>
        internal static PlayEntryVerifyPorts ProductPorts() => ProductPortsWithDialog(message =>
        {
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("Verify Play", message, "OK");
        });

        internal static PlayEntryVerifyPorts ProductPortsWithDialog(Action<string> showDialog) => new()
        {
            Schedule = action => EditorApplication.delayCall += () => action(),
            Host = () => PlayHostAccess.Default.ForNewOperation(),
            CurrentRunPurpose = PlayEntrySettings.RunPurposeOf,
            BusyReason = () => PlayAsLauncher.CheckEditorState()
                               ?? CheckBusy(VerifyPlaySequence.Shared.IsRunning, PlayEntryInterceptor.IsEntryIdle),
            Verify = declaration => VerifyPlayLauncher.VerifyAsync(declaration, interactive: true),
            Report = message =>
            {
                Debug.LogWarning(PlayEntryRecord.LogPrefix + message);
                showDialog(message);
            },
        };
    }
}
