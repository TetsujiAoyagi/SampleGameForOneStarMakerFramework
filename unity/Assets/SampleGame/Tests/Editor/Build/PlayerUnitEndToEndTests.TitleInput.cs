#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using NUnit.Framework;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    public sealed partial class PlayerUnitEndToEndTests
    {
        private static DateTime ClickTitle(PlayerProcessRun run, TimeSpan limit)
        {
            var process = run.Process;
            var deadline = DateTime.UtcNow + limit;
            var pid = process.Id;
            var target = IntPtr.Zero;
            var frame = default(ScreenRect);
            var point = default(ScreenPoint);
            var captureBounds = default(ScreenRect);
            byte[]? pixels = null;
            var observation = "no-window";
            var hitPid = 0u;
            var sequence = Directory.GetFiles(run.CaseDirectory, "title-screen-*.png").Length + 1;
            var evidencePath = Path.Combine(run.CaseDirectory, "title-input.txt");
            // Keep desktop capture, hit-testing and cursor positioning in physical pixels, even on a scaled monitor.
            var previousDpi = SetThreadDpiAwarenessContext(new IntPtr(-4)); // PER_MONITOR_AWARE_V2
            Assert.That(previousDpi, Is.Not.EqualTo(IntPtr.Zero), "Could not select physical desktop coordinates.");
            try
            {
                var found = run.WaitUntil(() =>
                {
                    process.Refresh();
                    if (process.HasExited || DateTime.UtcNow >= deadline) return false;
                    target = process.MainWindowHandle;
                    hitPid = 0;
                    observation = "no-owned-window";
                    if (OwnerPid(target) != pid) return false;
                    if (GetForegroundWindow() != target) SetForegroundWindow(target);
                    observation = "not-foreground";
                    if (GetForegroundWindow() != target) return false;
                    observation = "no-screen-frame";
                    if (!TryGetScreenFrame(target, out frame)) return false;
                    var captured = CaptureScreen(frame);
                    observation = "capture-failed";
                    if (captured == null) return false;
                    pixels = captured;
                    captureBounds = frame;
                    observation = "title-buttons-not-found";
                    if (!TryFindTitleStart(captured, frame.Width, frame.Height, out var imageY)) return false;
                    point = new ScreenPoint { X = frame.Left + frame.Width / 2, Y = frame.Top + imageY };
                    hitPid = ScreenPointOwner(point);
                    observation = hitPid == pid ? "ready" : "screen-point-owner-mismatch";
                    return hitPid == pid && GetForegroundWindow() == target;
                }, limit, "title-screen");

                File.AppendAllLines(evidencePath, new[]
                {
                    $"{Now()} pid={pid} hwnd={target.ToInt64()} foregroundPid={OwnerPid(GetForegroundWindow())} " +
                    $"frame={frame.Left},{frame.Top},{frame.Width},{frame.Height} screen={point.X},{point.Y} hitPid={hitPid} stage={observation}",
                });
                if (pixels != null) SaveScreen(Path.Combine(run.CaseDirectory, $"title-screen-{sequence}.png"), captureBounds, pixels);
                Assert.That(found, Is.True, "The foreground Player's Start button could not be resolved from the screen: " + observation);

                Assert.That(!process.HasExited && DateTime.UtcNow < deadline && IsClickTarget(target, pid, frame, point) &&
                            SetPhysicalCursorPos(point.X, point.Y) && GetPhysicalCursorPos(out var cursor) &&
                            cursor.X == point.X && cursor.Y == point.Y && IsClickTarget(target, pid, frame, cursor),
                    Is.True, "The Player window, screen point or input deadline changed after capture.");
                var click = DateTime.UtcNow;
                var inputs = new[]
                {
                    new MouseInput { Data = new MouseData { Flags = 0x0002 } },
                    new MouseInput { Data = new MouseData { Flags = 0x0004 } },
                };
                var sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<MouseInput>());
                File.AppendAllLines(evidencePath, new[]
                {
                    $"{PlayerProcessRun.Utc(click)} pid={pid} hwnd={target.ToInt64()} screen={point.X},{point.Y} sent={sent}",
                });
                Assert.That(sent, Is.EqualTo(2), "Win32 did not accept a full click.");
                return click;
            }
            finally { SetThreadDpiAwarenessContext(previousDpi); }
        }

        private static bool IsClickTarget(IntPtr window, int pid, ScreenRect captured, ScreenPoint point) =>
            GetForegroundWindow() == window && OwnerPid(window) == pid &&
            TryGetScreenFrame(window, out var current) && current.Equals(captured) && ScreenPointOwner(point) == pid;

        private static uint OwnerPid(IntPtr window) =>
            window != IntPtr.Zero && GetWindowThreadProcessId(window, out var pid) != 0 ? pid : 0;

        // On Windows x64, POINT is passed by value in one 64-bit argument. Preserve negative monitor coordinates.
        private static uint ScreenPointOwner(ScreenPoint point) =>
            OwnerPid(WindowFromPoint(unchecked((long)(uint)point.X | ((long)point.Y << 32))));

        private static bool TryGetScreenFrame(IntPtr window, out ScreenRect frame) =>
            DwmGetWindowAttribute(window, 9, out frame, Marshal.SizeOf<ScreenRect>()) == 0 && // DWMWA_EXTENDED_FRAME_BOUNDS
            frame.Width >= 640 && frame.Width <= 4096 && frame.Height >= 360 && frame.Height <= 4096;

        // Title.uxml places two centered, 200-unit-wide buttons under the subtitle. The upper button
        // is Start. Find both horizontal edges of both buttons in the visible raster before using its coordinates.
        private static bool TryFindTitleStart(byte[] pixels, int width, int height, out int y)
        {
            var center = width / 2;
            var half = width / 12; // PanelSettings scales by width against a 1200-unit reference.
            var bands = new List<(int Top, int Bottom)>();
            var start = -1;
            var end = height * 3 / 4;
            for (var row = height * 48 / 100; row <= end; row++)
            {
                var buttonRow = row < end && IsTitleButtonRow(pixels, width, height, center, half, row);
                if (buttonRow && start < 0) start = row;
                if (!buttonRow && start >= 0)
                {
                    var size = row - start;
                    if (size >= half / 4 && size <= half * 3 / 5)
                        bands.Add((start, row));
                    start = -1;
                }
            }
            y = 0;
            var matches = 0;
            for (var i = 1; i < bands.Count; i++)
            {
                var upper = bands[i - 1];
                var lower = bands[i];
                var gap = lower.Top - upper.Bottom;
                if (gap < half / 20 || gap > half / 3 ||
                    Math.Abs((upper.Bottom - upper.Top) - (lower.Bottom - lower.Top)) > half / 5) continue;
                y = (upper.Top + upper.Bottom) / 2;
                matches++;
            }
            return matches == 1;
        }

        private static bool IsTitleButtonRow(byte[] pixels, int width, int height, int center, int half, int y)
        {
            int At(int x) => ((height - y - 1) * width + x) * 4;
            int Difference(int left, int right) => Math.Max(Math.Abs(pixels[left] - pixels[right]),
                Math.Max(Math.Abs(pixels[left + 1] - pixels[right + 1]), Math.Abs(pixels[left + 2] - pixels[right + 2])));
            var wing = half * 4 / 5;
            var margin = Math.Max(2, half / 8);
            var left = At(center - wing);
            var right = At(center + wing);
            if (Difference(left, right) > 10 || Difference(left, At(center - half + margin)) > 10 ||
                Difference(right, At(center + half - margin)) > 10) return false;
            return Difference(left, At(center - half - margin)) >= 18 && Difference(right, At(center + half + margin)) >= 18;
        }

        private static byte[]? CaptureScreen(ScreenRect frame)
        {
            var screen = GetDC(IntPtr.Zero);
            if (screen == IntPtr.Zero) return null;
            var memory = IntPtr.Zero;
            var bitmap = IntPtr.Zero;
            try
            {
                memory = CreateCompatibleDC(screen);
                if (memory == IntPtr.Zero) return null;
                bitmap = CreateCompatibleBitmap(screen, frame.Width, frame.Height);
                if (bitmap == IntPtr.Zero) return null;
                var previous = SelectObject(memory, bitmap);
                if (previous == IntPtr.Zero || previous == new IntPtr(-1)) return null;
                bool copied;
                try
                {
                    copied = BitBlt(memory, 0, 0, frame.Width, frame.Height, screen, frame.Left, frame.Top, 0x40CC0020);
                }
                finally { SelectObject(memory, previous); }
                if (!copied) return null;
                var header = new BitmapInfoHeader
                {
                    Size = (uint)Marshal.SizeOf<BitmapInfoHeader>(), Width = frame.Width, Height = frame.Height,
                    Planes = 1, BitCount = 32,
                };
                var pixels = new byte[frame.Width * frame.Height * 4];
                return GetDIBits(memory, bitmap, 0, (uint)frame.Height, pixels, ref header, 0) == frame.Height ? pixels : null;
            }
            finally
            {
                if (bitmap != IntPtr.Zero) DeleteObject(bitmap);
                if (memory != IntPtr.Zero) DeleteDC(memory);
                ReleaseDC(IntPtr.Zero, screen);
            }
        }

        private static void SaveScreen(string path, ScreenRect frame, byte[] pixels)
        {
            // GDI leaves the unused byte unspecified. PNG evidence should show the captured pixels opaque.
            for (var i = 3; i < pixels.Length; i += 4) pixels[i] = 255;
            var texture = new Texture2D(frame.Width, frame.Height, TextureFormat.BGRA32, false);
            try
            {
                texture.LoadRawTextureData(pixels);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ScreenPoint { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct ScreenRect
        {
            public int Left, Top, Right, Bottom;
            public int Width => Right - Left;
            public int Height => Bottom - Top;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MouseInput { public uint Type; public MouseData Data; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MouseData { public int X, Y; public uint Wheel, Flags, Time; public UIntPtr Extra; }

        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapInfoHeader
        {
            public uint Size;
            public int Width, Height;
            public ushort Planes, BitCount;
            public uint Compression, SizeImage;
            public int XPelsPerMeter, YPelsPerMeter;
            public uint ClrUsed, ClrImportant;
        }

        [DllImport("user32.dll")] private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
        [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(long packedPoint);
        [DllImport("user32.dll")] private static extern bool SetPhysicalCursorPos(int x, int y);
        [DllImport("user32.dll")] private static extern bool GetPhysicalCursorPos(out ScreenPoint point);
        [DllImport("user32.dll")] private static extern uint SendInput(uint count, MouseInput[] input, int size);
        [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr window, uint attribute, out ScreenRect value, int size);
        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr window);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr window, IntPtr dc);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleBitmap(IntPtr dc, int width, int height);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr value);
        [DllImport("gdi32.dll")] private static extern bool BitBlt(IntPtr target, int x, int y, int width, int height, IntPtr source, int sourceX, int sourceY, uint operation);
        [DllImport("gdi32.dll")] private static extern int GetDIBits(IntPtr dc, IntPtr bitmap, uint start, uint lines, byte[] bits, ref BitmapInfoHeader info, uint usage);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr value);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
    }
}
