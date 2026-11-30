// SPDX-License-Identifier: GPL-3.0-only
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using GameVoice;

namespace GameVoice.Desktop;

internal sealed record GameWindow(nint Handle, uint Owner, string Class, string Title)
{
    public override string ToString() => Title;
}

internal static class WindowCapture
{
    private const int MaxPixels = 9_000_000;

    public static List<GameWindow> List()
    {
        var windows = new List<GameWindow>();
        Native.EnumWindows((handle, _) =>
        {
            var window = Identify(handle);
            if (window is not null) windows.Add(window);
            return true;
        }, 0);
        return windows.OrderBy(window => window.Title, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static GameWindow? Identify(nint handle)
    {
        if (!Native.IsWindowVisible(handle) || Native.IsIconic(handle)) return null;
        Native.GetWindowThreadProcessId(handle, out var owner);
        if (owner == 0 || owner == Environment.ProcessId ||
            (Native.DwmGetWindowAttribute(handle, 14, out var cloaked, sizeof(int)) == 0 && cloaked != 0))
            return null;
        var title = new StringBuilder(256);
        var name = new StringBuilder(256);
        if (Native.GetWindowText(handle, title, title.Capacity) <= 0 ||
            Native.GetClassName(handle, name, name.Capacity) <= 0) return null;
        var cleanTitle = new string(title.ToString().Where(ch => !char.IsControl(ch)).ToArray()).Trim();
        return cleanTitle.Length == 0 ? null : new GameWindow(handle, owner, name.ToString(), cleanTitle);
    }

    private static Rectangle? Bounds(GameWindow target)
    {
        if (Native.GetForegroundWindow() != target.Handle ||
            Identify(target.Handle) is not { } current || current.Owner != target.Owner ||
            current.Class != target.Class)
            return null;
        if (!Native.GetClientRect(target.Handle, out var window)) return null;
        var origin = new Native.Point();
        if (!Native.ClientToScreen(target.Handle, ref origin)) return null;
        var bounds = new Rectangle(origin.X, origin.Y, window.Right, window.Bottom);
        if (bounds.Width <= 0 || bounds.Height <= 0 || !InsideDesktop(bounds)) return null;
        return bounds;
    }

    private static bool InsideDesktop(Rectangle bounds)
    {
        // A bounding rectangle can include gaps between irregularly arranged monitors.
        using var uncovered = new System.Drawing.Region(bounds);
        foreach (var screen in Screen.AllScreens) uncovered.Exclude(screen.Bounds);
        using var matrix = new Matrix();
        return uncovered.GetRegionScans(matrix).Length == 0;
    }

    public static Bitmap? Snapshot(GameWindow target) => Capture(target, null);
    public static bool IsForeground(GameWindow target) => Bounds(target) is not null;

    public static (PixelFrame Dialogue, PixelFrame? Speaker)? Read(GameWindow target, GameVoice.Region dialogue, GameVoice.Region? speaker)
    {
        var initial = Bounds(target);
        if (initial is null) return null;
        using var text = Capture(target, dialogue);
        if (text is null) return null;
        using var name = speaker is null ? null : Capture(target, speaker);
        if (speaker is not null && name is null || Bounds(target) != initial) return null;
        return (Pixels(text), name is null ? null : Pixels(name));
    }

    private static Bitmap? Capture(GameWindow target, GameVoice.Region? roi)
    {
        var client = Bounds(target);
        if (client is null) return null;
        var source = client.Value;
        if (roi is not null)
        {
            if (!roi.IsValid) return null;
            var left = (int)Math.Floor(source.Width * roi.X);
            var top = (int)Math.Floor(source.Height * roi.Y);
            var right = Math.Min(source.Width, (int)Math.Ceiling(source.Width * (roi.X + roi.Width)));
            var bottom = Math.Min(source.Height, (int)Math.Ceiling(source.Height * (roi.Y + roi.Height)));
            source = new Rectangle(source.X + left, source.Y + top, right - left, bottom - top);
        }
        if (source.Width is < 2 or > 4096 || source.Height is < 2 or > 4096 ||
            (long)source.Width * source.Height > MaxPixels) return null;
        var bitmap = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppRgb);
        try
        {
            using var draw = Graphics.FromImage(bitmap);
            draw.CopyFromScreen(source.Location, Point.Empty, source.Size, CopyPixelOperation.SourceCopy);
            if (Bounds(target) == client) return bitmap;
        }
        catch (System.ComponentModel.Win32Exception) { }
        bitmap.Dispose();
        return null;
    }

    private static PixelFrame Pixels(Bitmap image)
    {
        var area = new Rectangle(0, 0, image.Width, image.Height);
        var data = image.LockBits(area, ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
        try
        {
            var stride = image.Width * 4;
            var bytes = new byte[stride * image.Height];
            for (var row = 0; row < image.Height; row++)
                Marshal.Copy(data.Scan0 + row * data.Stride, bytes, row * stride, stride);
            return new PixelFrame(image.Width, image.Height, bytes);
        }
        finally { image.UnlockBits(data); }
    }

    internal static class Native
    {
        internal delegate bool EnumProc(nint handle, nint state);
        [StructLayout(LayoutKind.Sequential)]
        internal struct Point { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)]
        internal struct Rect { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")] internal static extern bool EnumWindows(EnumProc callback, nint state);
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(nint hwnd);
        [DllImport("user32.dll")] internal static extern bool IsIconic(nint hwnd);
        [DllImport("dwmapi.dll")] internal static extern int DwmGetWindowAttribute(nint hwnd, int attribute, out int data, int size);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern int GetWindowText(nint hwnd, StringBuilder text, int max);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern int GetClassName(nint hwnd, StringBuilder text, int max);
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(nint hwnd, out uint owner);
        [DllImport("user32.dll")] internal static extern nint GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern bool GetClientRect(nint hwnd, out Rect rect);
        [DllImport("user32.dll")] internal static extern bool ClientToScreen(nint hwnd, ref Point origin);
        [DllImport("user32.dll")] internal static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(nint hwnd, int id);
    }
}
