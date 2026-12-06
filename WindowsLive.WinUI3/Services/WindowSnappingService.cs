using System;
using System.Runtime.InteropServices;

namespace WindowsLive.Services;

public static class WindowSnappingService
{
    private const int SWP_NOZORDER = 0x0004;
    private const int SWP_SHOWWINDOW = 0x0040;
    private const int SW_RESTORE = 9;
    private const uint MONITOR_DEFAULTTONEAREST = 2;

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    public static void SnapForegroundWindow(SnapPosition pos)
    {
        IntPtr hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return;

        ShowWindow(hwnd, SW_RESTORE);

        IntPtr hMonitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
        var mi = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfo(hMonitor, ref mi)) return;

        int workW = mi.rcWork.Right - mi.rcWork.Left;
        int workH = mi.rcWork.Bottom - mi.rcWork.Top;

        int x = mi.rcWork.Left;
        int y = mi.rcWork.Top;
        int w = workW;
        int h = workH;

        switch (pos)
        {
            case SnapPosition.LeftHalf:
                w = workW / 2;
                break;
            case SnapPosition.RightHalf:
                x = mi.rcWork.Left + (workW / 2);
                w = workW / 2;
                break;
            case SnapPosition.TopHalf:
                h = workH / 2;
                break;
            case SnapPosition.BottomHalf:
                y = mi.rcWork.Top + (workH / 2);
                h = workH / 2;
                break;
            case SnapPosition.Maximize:
                break;
        }

        SetWindowPos(hwnd, IntPtr.Zero, x, y, w, h, SWP_NOZORDER | SWP_SHOWWINDOW);
    }
}

public enum SnapPosition
{
    LeftHalf,
    RightHalf,
    TopHalf,
    BottomHalf,
    Maximize
}
