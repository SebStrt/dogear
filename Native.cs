using System.Text;
namespace Dogear;

/// <summary>Win32 calls. All coordinates are physical pixels (the process is per-monitor DPI aware).</summary>
static unsafe class N
{
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; public int W => R - L; public int H => B - T; }
    [StructLayout(LayoutKind.Sequential)] public struct MSLL { public POINT pt; public uint data, flags, time; public nint extra; }
    [StructLayout(LayoutKind.Sequential)] public struct MSG { public nint hwnd; public uint msg; public nint w, l; public uint time; public POINT pt; }
    [StructLayout(LayoutKind.Sequential)] public struct MONITORINFO { public int cb; public RECT mon, work; public uint flags; }
    [StructLayout(LayoutKind.Sequential)] public struct MOUSEINPUT { public int dx, dy; public uint data, flags, time; public nint extra; }
    [StructLayout(LayoutKind.Sequential)] public struct KEYBDINPUT { public ushort vk, scan; public uint flags, time; public nint extra; }
    [StructLayout(LayoutKind.Explicit)] public struct INPUTU { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
    [StructLayout(LayoutKind.Sequential)] public struct INPUT { public uint type; public INPUTU u; }

    public delegate nint HookProc(int code, nint w, nint l);
    public delegate bool EnumProc(nint h, nint l);
    public delegate bool MonProc(nint m, nint dc, ref RECT r, nint l);
    public delegate void WinEventProc(nint hook, uint ev, nint hwnd, int obj, int child, uint thread, uint time);

    [DllImport("user32", SetLastError = true)] public static extern nint SetWindowsHookExW(int id, HookProc p, nint mod, uint tid);
    [DllImport("user32")] public static extern bool UnhookWindowsHookEx(nint h);
    [DllImport("user32")] public static extern nint CallNextHookEx(nint h, int c, nint w, nint l);
    [DllImport("user32")] public static extern int GetMessageW(out MSG m, nint h, uint a, uint b);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern nint GetModuleHandleW(string n);
    [DllImport("user32")] public static extern uint SendInput(uint n, INPUT[] i, int cb);
    [DllImport("user32")] public static extern int GetSystemMetrics(int i);
    [DllImport("user32")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32")] static extern uint GetMessagePos();
    /// <summary>Where the pointer was when the click being handled happened. GetCursorPos is already further on in a quick drag.</summary>
    public static POINT ClickPos() { uint p = GetMessagePos(); return new POINT { X = (short)p, Y = (short)(p >> 16) }; }
    [DllImport("user32")] static extern int GetMessageTime(); public static int ClickTime() => GetMessageTime();
    [DllImport("user32")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32")] static extern bool GetLastInputInfo(ref LASTINPUT l); struct LASTINPUT { public uint Size, Time; }
    [DllImport("user32")] static extern void mouse_event(uint f, int x, int y, uint d, nint e);
    /// <summary>For the self-tests only.</summary>
    public static double IdleSeconds() { var l = new LASTINPUT { Size = 8 }; GetLastInputInfo(ref l); return unchecked((uint)Environment.TickCount - l.Time) / 1000.0; }
    /// <summary>For the self-tests only: one mouse movement that other programs' mouse hooks see too, unlike SetCursorPos.</summary>
    public static void MoveTo(int x, int y) { var v = System.Windows.Forms.SystemInformation.VirtualScreen; mouse_event(0xC001, (int)Math.Ceiling((x - v.X) * 65536.0 / v.Width), (int)Math.Ceiling((y - v.Y) * 65536.0 / v.Height), 0, 0); }
    /// <summary>For the self-tests only: presses or releases the main mouse button.</summary>
    public static void Wheel(int clicks) => mouse_event(0x800, 0, 0, unchecked((uint)(clicks * 120)), 0);
    public static void Press(bool down) { bool swap = System.Windows.Forms.SystemInformation.MouseButtonsSwapped; mouse_event(down ? swap ? 8u : 2u : swap ? 16u : 4u, 0, 0, 0, 0); }
    [DllImport("user32")] public static extern bool SetWindowPos(nint h, nint after, int x, int y, int w, int hh, uint f);
    [DllImport("user32")] public static extern nint GetWindowLongPtrW(nint h, int i);
    [DllImport("user32")] public static extern nint SetWindowLongPtrW(nint h, int i, nint v);
    [DllImport("user32")] public static extern bool SetWindowDisplayAffinity(nint h, uint a);
    [DllImport("user32")] public static extern bool EnumDisplayMonitors(nint dc, nint clip, MonProc p, nint l);
    [DllImport("user32")] public static extern bool GetMonitorInfoW(nint m, ref MONITORINFO i);
    [DllImport("user32")] public static extern nint MonitorFromPoint(POINT p, uint f);
    [DllImport("shcore")] public static extern int GetDpiForMonitor(nint m, int t, out uint x, out uint y);
    [DllImport("user32")] public static extern nint WindowFromPoint(POINT p);
    [DllImport("user32")] public static extern uint GetWindowThreadProcessId(nint h, out uint pid);
    [DllImport("user32")] public static extern nint GetForegroundWindow();
    [DllImport("user32")] public static extern bool SetForegroundWindow(nint h);
    [DllImport("user32")] public static extern bool IsWindow(nint h);
    [DllImport("user32")] public static extern bool IsWindowVisible(nint h);
    [DllImport("user32")] public static extern bool EnumWindows(EnumProc p, nint l);
    [DllImport("user32")] public static extern nint GetWindow(nint h, uint c);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetWindowTextW(nint h, StringBuilder s, int n);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetClassNameW(nint h, StringBuilder s, int n);
    [DllImport("user32")] public static extern bool RegisterHotKey(nint h, int id, uint mod, uint vk);
    [DllImport("user32")] public static extern bool UnregisterHotKey(nint h, int id);
    [DllImport("user32")] public static extern bool AddClipboardFormatListener(nint h);
    [DllImport("user32")] public static extern nint GetClipboardOwner();
    [DllImport("user32")] public static extern nint SetWinEventHook(uint a, uint b, nint mod, WinEventProc p, uint pid, uint tid, uint f);
    [DllImport("user32")] public static extern bool UnhookWinEvent(nint h);
    [DllImport("user32")] public static extern bool DestroyIcon(nint h);
    [DllImport("kernel32")] public static extern uint SetThreadExecutionState(uint f);
    [DllImport("dwmapi")] public static extern int DwmFlush();
    [DllImport("dwmapi")] public static extern int DwmGetWindowAttribute(nint h, int a, out int v, int cb);
    [DllImport("kernel32")] static extern nint OpenProcess(uint a, bool i, uint pid);
    [DllImport("kernel32")] static extern bool CloseHandle(nint h);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(nint h, uint f, StringBuilder s, ref int n);
    [DllImport("ntdll")] static extern int NtQueryInformationProcess(nint h, int c, nint buf, int len, out int ret);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern int GetApplicationUserModelId(nint h, ref int len, StringBuilder s);

    [DllImport("user32")] static extern nint GetDC(nint h);
    [DllImport("user32")] static extern int ReleaseDC(nint h, nint dc);
    [DllImport("gdi32")] static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32")] static extern nint CreateCompatibleBitmap(nint dc, int w, int h);
    [DllImport("gdi32")] static extern nint SelectObject(nint dc, nint o);
    [DllImport("gdi32")] static extern bool DeleteObject(nint o);
    [DllImport("gdi32")] static extern bool DeleteDC(nint dc);
    [DllImport("gdi32")] static extern bool BitBlt(nint d, int x, int y, int w, int h, nint s, int sx, int sy, uint rop);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct SHFILEINFO { public nint hIcon; public int iIcon; public uint attr; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string name; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string type; }
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern nint SHGetFileInfoW(string p, uint a, ref SHFILEINFO i, int cb, uint f);

    [DllImport("d3dcompiler_47", CharSet = CharSet.Ansi)]
    static extern int D3DCompile(byte[] src, nint len, string name, nint defs, nint inc, string entry, string target, uint f1, uint f2, out ID3DBlob code, out ID3DBlob err);
    [ComImport, Guid("8BA5FB08-5195-40e2-AC58-0D989C3A0102"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ID3DBlob { [PreserveSig] nint Ptr(); [PreserveSig] nint Size(); }

    public static byte[] CompileShader(string src, string target)
    {
        var b = Encoding.ASCII.GetBytes(src);
        int hr = D3DCompile(b, b.Length, "curl", 0, 0, "main", target, 1 << 15, 0, out var code, out var err);
        if (hr < 0) throw new InvalidOperationException("Shader: " + (err == null ? hr.ToString("x") : Marshal.PtrToStringAnsi(err.Ptr())));
        var r = new byte[(int)code.Size()];
        Marshal.Copy(code.Ptr(), r, 0, r.Length);
        return r;
    }

    /// <summary>Copies a piece of the screen into a frozen bitmap.</summary>
    public static BitmapSource Grab(int x, int y, int w, int h)
    {
        nint sdc = GetDC(0), dc = CreateCompatibleDC(sdc), bmp = CreateCompatibleBitmap(sdc, w, h), old = SelectObject(dc, bmp);
        try
        {
            BitBlt(dc, 0, 0, w, h, sdc, x, y, 0x00CC0020);
            SelectObject(dc, old);
            var src = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(bmp, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            var c = new FormatConvertedBitmap(src, PixelFormats.Bgr32, null, 0);
            var final = new CachedBitmap(c, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            final.Freeze();
            return final;
        }
        finally { DeleteDC(dc); DeleteObject(bmp); ReleaseDC(0, sdc); }
    }

    public static ImageSource FileIcon(string path)
    {
        try
        {
            var i = new SHFILEINFO();
            bool exists = File.Exists(path) || Directory.Exists(path);
            SHGetFileInfoW(path, 0x80, ref i, Marshal.SizeOf<SHFILEINFO>(), 0x100u | (exists ? 0u : 0x10u));
            if (i.hIcon == 0) return null;
            var s = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(i.hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            s.Freeze();
            DestroyIcon(i.hIcon);
            return s;
        }
        catch { return null; }
    }

    public static string Title(nint h) { var s = new StringBuilder(512); GetWindowTextW(h, s, 512); return s.ToString(); }
    public static string Class(nint h) { var s = new StringBuilder(256); GetClassNameW(h, s, 256); return s.ToString(); }
    public static uint Pid(nint h) { GetWindowThreadProcessId(h, out var p); return p; }

    public static string ExePath(uint pid)
    {
        nint h = OpenProcess(0x1000, false, pid);
        if (h == 0) return null;
        try { var s = new StringBuilder(1024); int n = 1024; return QueryFullProcessImageNameW(h, 0, s, ref n) ? s.ToString() : null; }
        finally { CloseHandle(h); }
    }
    public static string Aumid(uint pid)
    {
        nint h = OpenProcess(0x1000, false, pid);
        if (h == 0) return null;
        try { var s = new StringBuilder(512); int n = 512; return GetApplicationUserModelId(h, ref n, s) == 0 ? s.ToString() : null; }
        finally { CloseHandle(h); }
    }
    public static string CommandLine(uint pid)
    {
        nint h = OpenProcess(0x1000, false, pid);
        if (h == 0) return null;
        nint buf = Marshal.AllocHGlobal(70000);
        try
        {
            if (NtQueryInformationProcess(h, 60, buf, 70000, out _) != 0) return null;
            int len = Marshal.ReadInt16(buf) & 0xFFFF;
            return Marshal.PtrToStringUni(Marshal.ReadIntPtr(buf, IntPtr.Size), len / 2);
        }
        finally { Marshal.FreeHGlobal(buf); CloseHandle(h); }
    }

    public const nint Sig = 0x0D06EA12; // marks the input we send ourselves, so our own hook ignores it
    public static void Click()
    {
        bool swap = GetSystemMetrics(23) != 0;
        INPUT M(uint f) => new() { type = 0, u = new INPUTU { mi = new MOUSEINPUT { flags = f, extra = Sig } } };
        SendInput(2, [M(swap ? 8u : 2u), M(swap ? 16u : 4u)], Marshal.SizeOf<INPUT>());
    }
    public static void CtrlV()
    {
        INPUT K(ushort vk, bool up) => new() { type = 1, u = new INPUTU { ki = new KEYBDINPUT { vk = vk, flags = up ? 2u : 0u, extra = Sig } } };
        // Let go of modifiers that may still be held from a shortcut, then paste.
        SendInput(6, [K(0x12, true), K(0x10, true), K(0x11, false), K(0x56, false), K(0x56, true), K(0x11, true)], Marshal.SizeOf<INPUT>());
    }

    public static double ScaleAt(int x, int y)
    {
        var m = MonitorFromPoint(new POINT { X = x, Y = y }, 2);
        return GetDpiForMonitor(m, 0, out var dx, out _) == 0 ? dx / 96.0 : 1;
    }
    /// <summary>The monitor that reaches furthest right.</summary>
    public static RECT RightmostMonitor()
    {
        RECT best = default; bool any = false;
        EnumDisplayMonitors(0, 0, (nint m, nint dc, ref RECT r, nint l) =>
        {
            if (!any || r.R > best.R || (r.R == best.R && r.B > best.B)) { best = r; any = true; }
            return true;
        }, 0);
        return best;
    }
    public static List<RECT> Monitors() { var l = new List<RECT>(); EnumDisplayMonitors(0, 0, (nint m, nint dc, ref RECT r, nint _) => { l.Add(r); return true; }, 0); return l; }
    public static RECT MonitorAt(int x, int y) { var i = new MONITORINFO { cb = Marshal.SizeOf<MONITORINFO>() }; GetMonitorInfoW(MonitorFromPoint(new POINT { X = x, Y = y }, 2), ref i); return i.mon; }
    /// <summary>Every monitor with the part the taskbar leaves free.</summary>
    public static List<(RECT M, RECT Work)> Desks() => Monitors().Select(m => { var i = new MONITORINFO { cb = Marshal.SizeOf<MONITORINFO>() }; GetMonitorInfoW(MonitorFromPoint(new POINT { X = (m.L + m.R) / 2, Y = (m.T + m.B) / 2 }, 2), ref i); return (i.mon, i.work); }).ToList();
    [DllImport("user32")] public static extern nint SetCapture(nint h); [DllImport("user32")] public static extern bool ReleaseCapture();
    [DllImport("user32")] static extern short GetAsyncKeyState(int k);
    public static bool LeftDown() => GetAsyncKeyState(GetSystemMetrics(23) != 0 ? 2 : 1) < 0;
    [DllImport("user32")] static extern bool GetWindowRect(nint h, out RECT r);
    public static RECT Rect(nint h) { GetWindowRect(h, out var r); return r; }
    static readonly Dictionary<(int, int), nint> _trays = [];
    /// <summary>The taskbar at the bottom of a monitor, or 0.</summary>
    public static nint Tray(RECT m)
    {
        if (_trays.TryGetValue((m.L, m.T), out var t) && IsWindowVisible(t)) return t; nint found = 0;
        EnumWindows((h, _) => { if (Class(h) is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" && IsWindowVisible(h) && GetWindowRect(h, out var r) && r.L >= m.L - 4 && r.R <= m.R + 4 && r.B <= m.B + 80 && r.T > (m.T + m.B) / 2) { found = h; return false; } return true; }, 0); if (found != 0) _trays[(m.L, m.T)] = found; return found;
    }
    [DllImport("user32")] static extern bool IsIconic(nint h); [DllImport("user32")] static extern bool IsZoomed(nint h); [DllImport("user32")] static extern bool GetLayeredWindowAttributes(nint h, out uint key, out byte alpha, out uint f); [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(nint h, int a, out RECT v, int cb);
    /// <summary>The parts of the top edges of open windows that can be seen. Reads only positions and states, never titles or contents.</summary>
    public static Ledge[] Ledges()
    {
        var found = new List<Ledge>(); var front = new List<RECT>(); uint me = (uint)Environment.ProcessId;
        EnumWindows((h, _) =>      // from the front to the back
        {
            if (!IsWindowVisible(h) || IsIconic(h)) return true; long ex = GetWindowLongPtrW(h, -20), style = GetWindowLongPtrW(h, -16); if ((ex & 0x080000A0) != 0 || Pid(h) == me) return true;      // click-through, tool windows (also the desktop and the taskbar) and overlays that never get the focus
            bool frame = (style & 0xC40000) != 0; if ((ex & 0x80000) != 0 && (!frame || GetLayeredWindowAttributes(h, out var _, out var alpha, out var f) && (f & 2) != 0 && alpha == 0)) return true;      // may be see-through
            if (DwmGetWindowAttribute(h, 14, out int cloaked, 4) == 0 && cloaked != 0) return true; if (DwmGetWindowAttribute(h, 9, out RECT r, 16) != 0 && !GetWindowRect(h, out r) || r.W <= 0 || r.H <= 0) return true;
            if (frame && !IsZoomed(h))
            {
                int x = r.L; foreach (var c in front.Where(c => c.T <= r.T && c.B > r.T && c.R > r.L && c.L < r.R).OrderBy(c => c.L)) { if (c.L - x >= 8) found.Add(new(h, x, c.L, r.T, r.L, r.R)); x = Math.Max(x, c.R); } if (r.R - x >= 8) found.Add(new(h, x, r.R, r.T, r.L, r.R));
            }
            front.Add(r); return true;
        }, 0); return found.ToArray();
    }
    public static bool IsTopmost(nint h) => (GetWindowLongPtrW(h, -20) & 8) != 0;
    /// <summary>Is a somewhere above b in the pile of windows?</summary>
    public static bool Above(nint a, nint b) { for (int i = 0; i < 2000 && (b = GetWindow(b, 3)) != 0; i++) if (b == a) return true; return false; }
    public static void Topmost(nint h) => SetWindowPos(h, -1, 0, 0, 0, 0, 0x1 | 0x2 | 0x10);
    public static void ExStyle(nint h, int bit, bool on)
    {
        long v = GetWindowLongPtrW(h, -20);
        long nv = on ? v | (long)bit : v & ~(long)bit;
        if (nv != v) SetWindowLongPtrW(h, -20, (nint)nv);
    }
}
