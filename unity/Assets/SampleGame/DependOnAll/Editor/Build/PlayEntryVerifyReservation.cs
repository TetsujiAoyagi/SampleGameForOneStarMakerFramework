#nullable enable

using System;
using System.Threading.Tasks;
using OneStarMaker.Build.Selection;
using UnityEditor;
using UnityEngine;

namespace SampleGame.DependOnAll.Editor.Build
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
        internal Func<string?> BusyReason { get; set; } = () => null;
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

        private bool _reserved;

        internal bool IsReserved => _reserved;

        /// <summary>予約する。予約しなかった時は理由（予約済み、登録が使えない、表示した宣言が今の選択でない）。</summary>
        internal string? Reserve(string shownDeclaration, PlayEntryVerifyPorts ports)
        {
            if (ports == null) throw new ArgumentNullException(nameof(ports));
            if (_reserved) return "A Verify Play is already reserved.";
            PlayEntryHost? host;
            try { host = ports.Host(); }
            catch (Exception ex) { return "Verify Play is not available: " + ex.Message; }
            if (host == null) return "This project does not use the OSM Play entry.";
            var current = ports.CurrentRunPurpose(host);
            if (!string.Equals(current, shownDeclaration, StringComparison.Ordinal))
                return "The Run Purpose is now " + current + ", not " + shownDeclaration + ". Select " + shownDeclaration + " again to verify it.";
            _reserved = true;
            try { ports.Schedule(() => _ = RunAsync(shownDeclaration, ports)); }
            catch
            {
                _reserved = false;
                throw;
            }
            return null;
        }

        private async Task RunAsync(string declarationName, PlayEntryVerifyPorts ports)
        {
            try
            {
                var host = ports.Host();
                if (host == null)
                {
                    ports.Report("Verify Play for " + declarationName + " was not started: this project does not use the OSM Play entry.");
                    return;
                }
                var busy = ports.BusyReason();
                if (busy != null)
                {
                    ports.Report("Verify Play for " + declarationName + " was not started: " + busy);
                    return;
                }
                var current = ports.CurrentRunPurpose(host);
                if (!string.Equals(current, declarationName, StringComparison.Ordinal))
                {
                    ports.Report("Verify Play for " + declarationName + " was not started: the Run Purpose changed to " + current + ".");
                    return;
                }
                if (!host.TryFind(declarationName, out var declaration))
                {
                    ports.Report("Verify Play for " + declarationName + " was not started: the declaration is not registered.");
                    return;
                }
                var outcome = await ports.Verify(declaration!);
                if (outcome.Kind != VerifyPlayOutcomeKind.PlayRequested) ports.Report("Verify Play " + declarationName + ": " + outcome);
            }
            catch (Exception ex)
            {
                ports.Report("Verify Play for " + declarationName + " failed: " + ex.Message);
            }
            finally
            {
                _reserved = false;
            }
        }

        /// <summary>製品の口。検証の eval は <see cref="PlayEntryVerifyPorts.Verify"/> だけを build しない spy に替えて同じ予約を通す。</summary>
        internal static PlayEntryVerifyPorts ProductPorts() => new()
        {
            Schedule = action => EditorApplication.delayCall += () => action(),
            Host = () => PlayHostAccess.Default.ForNewOperation(),
            CurrentRunPurpose = PlayEntrySettings.RunPurposeOf,
            BusyReason = () => PlayAsLauncher.CheckEditorState()
                               ?? (VerifyPlaySequence.Shared.IsRunning ? "Another Verify Play or From published directory operation is in progress." : null)
                               ?? (PlayEntryInterceptor.IsEntryIdle ? null : "The Play entry is handling a Play; try again after it finishes."),
            Verify = declaration => VerifyPlayLauncher.VerifyAsync(declaration, interactive: true),
            Report = message =>
            {
                Debug.LogWarning(PlayEntryRecord.LogPrefix + message);
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Verify Play", message, "OK");
            },
        };
    }
}
