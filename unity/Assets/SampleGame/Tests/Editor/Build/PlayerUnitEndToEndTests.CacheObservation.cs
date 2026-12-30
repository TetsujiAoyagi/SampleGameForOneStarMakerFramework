#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    public sealed partial class PlayerUnitEndToEndTests
    {
        private sealed class Reservation
        {
            internal Reservation(string recordPath, ContentReservationRecord record)
            {
                RecordPath = recordPath;
                StagingPath = recordPath.Substring(0, recordPath.Length - ContentStagingReservation.RecordSuffix.Length);
                Id = Path.GetFileName(StagingPath);
                LockPath = StagingPath + ContentStagingReservation.LockSuffix;
                RecordHash = Hash(recordPath);
                Bytes = record.bytes;
                Intent = record.intent;
            }

            internal string Id { get; }
            internal string RecordPath { get; }
            internal string StagingPath { get; }
            internal string LockPath { get; }
            internal string RecordHash { get; }
            internal long Bytes { get; }
            internal string Intent { get; }
        }

        private static Reservation? FindReservation(Preparation input, string identity)
        {
            var staging = Path.Combine(input.cache, "staging");
            if (!Directory.Exists(staging)) return null;
            return Directory.EnumerateFiles(staging, "*" + ContentStagingReservation.RecordSuffix).Select(path =>
            {
                var id = Path.GetFileName(path).Substring(0, Path.GetFileName(path).Length - ContentStagingReservation.RecordSuffix.Length);
                if (!ContentStagingReservation.IsGuid(id)) return null;
                try
                {
                    var record = JsonUtility.FromJson<ContentReservationRecord>(File.ReadAllText(path));
                    if (!record.Valid || !record.IsTransfer || record.contentSet != Set ||
                        record.revision != identity || record.target != Target) return null;
                    var reservation = new Reservation(path, record);
                    return Directory.Exists(reservation.StagingPath) &&
                           ContentStagingReservation.Probe(reservation.LockPath) == ContentReservationLiveness.Live
                        ? reservation : null;
                }
                catch (FileNotFoundException) { return null; }
            }).SingleOrDefault(value => value != null);
        }

        private static void SaveReservation(PlayerProcessRun run, string stage, Reservation reservation)
        {
            var hasRecord = File.Exists(reservation.RecordPath);
            var hasStaging = Directory.Exists(reservation.StagingPath);
            var lockDirectory = Path.GetDirectoryName(reservation.LockPath)!;
            var hasLock = Directory.Exists(lockDirectory) &&
                Directory.EnumerateFileSystemEntries(lockDirectory).Contains(reservation.LockPath, StringComparer.OrdinalIgnoreCase);
            var liveness = ContentStagingReservation.Probe(reservation.LockPath);
            File.WriteAllText(Path.Combine(run.CaseDirectory, stage + ".txt"),
                $"{Now()} pid={run.Process.Id} reservation={reservation.Id} bytes={reservation.Bytes} intent={reservation.Intent} " +
                $"record={hasRecord} hash={(hasRecord ? Hash(reservation.RecordPath) : "-")} " +
                $"staging={hasStaging} lock={hasLock} liveness={liveness}");
            if (hasRecord) File.Copy(reservation.RecordPath, Path.Combine(run.CaseDirectory, stage + ".reservation.json"));
            if (hasStaging)
                File.WriteAllLines(Path.Combine(run.CaseDirectory, stage + "-staging.txt"),
                    Directory.EnumerateFiles(reservation.StagingPath, "*", SearchOption.AllDirectories)
                        .Select(path => Path.GetRelativePath(reservation.StagingPath, path) + " " + new FileInfo(path).Length));
        }

        private static DateTime ClickTitle(PlayerProcessRun run, TimeSpan limit)
        {
            var process = run.Process;
            var deadline = DateTime.UtcNow + limit;
            var target = IntPtr.Zero;
            Assert.That(run.WaitUntil(() =>
            {
                process.Refresh();
                if (process.HasExited) return false;
                target = process.MainWindowHandle;
                if (!OwnedBy(target, process.Id)) return false;
                if (GetForegroundWindow() != target) SetForegroundWindow(target);
                return GetForegroundWindow() == target && GetClientRect(target, out var client) &&
                       client.Right == 1280 && client.Bottom == 720;
            }, limit, "title-window"), Is.True, "No foreground 1280x720 Player window for the held PID.");
            // Center of the Start button in the centered Title panel at the fixture's client size.
            var point = new ScreenPoint { X = 640, Y = 398 };
            Assert.That(ClientToScreen(target, ref point) && OwnedBy(WindowFromPoint(point), process.Id), Is.True,
                "The Start location belongs to another window.");
            Assert.That(!process.HasExited && DateTime.UtcNow < deadline && GetForegroundWindow() == target &&
                        OwnedBy(target, process.Id) && SetCursorPos(point.X, point.Y) &&
                        GetCursorPos(out var cursor) && cursor.X == point.X && cursor.Y == point.Y &&
                        OwnedBy(WindowFromPoint(cursor), process.Id) && GetForegroundWindow() == target,
                Is.True, "Start input target changed or its deadline elapsed.");

            var click = DateTime.UtcNow;
            var inputs = new[]
            {
                new MouseInput { Data = new MouseData { Flags = 0x0002 } },
                new MouseInput { Data = new MouseData { Flags = 0x0004 } },
            };
            var sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<MouseInput>());
            var line = $"{PlayerProcessRun.Utc(click)} pid={process.Id} hwnd={target.ToInt64()} " +
                $"client=640,398 screen={point.X},{point.Y} sent={sent}";
            File.AppendAllLines(Path.Combine(run.CaseDirectory, "title-input.txt"), new[] { line });
            Assert.That(sent, Is.EqualTo(2), "Win32 did not accept a full click.");
            return click;
        }

        private static bool OwnedBy(IntPtr window, int pid) =>
            window != IntPtr.Zero && GetWindowThreadProcessId(window, out var actual) != 0 && actual == pid;

        [StructLayout(LayoutKind.Sequential)]
        private struct ScreenPoint { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct ClientRectangle { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MouseInput { public uint Type; public MouseData Data; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MouseData { public int X, Y; public uint Wheel, Flags, Time; public UIntPtr Extra; }

        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
        [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr window, out ClientRectangle rect);
        [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr window, ref ScreenPoint point);
        [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(ScreenPoint point);
        [DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")] private static extern bool GetCursorPos(out ScreenPoint point);
        [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint count, MouseInput[] input, int size);
    }
}
