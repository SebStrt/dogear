namespace Dogear;

/// <summary>Low-level mouse hook on its own thread, so a busy UI can never make the cursor lag.</summary>
sealed class MouseHook
{
    public Func<int, int, bool> Down, Up;   // return true to keep the event from reaching other apps
    public Action<int, int> Move; public volatile bool Off;
    N.HookProc _proc; nint _h; bool _caught;

    public void Start()
    {
        var t = new Thread(() =>
        {
            _proc = Proc;
            _h = N.SetWindowsHookExW(14, _proc, N.GetModuleHandleW(null), 0);
            if (_h == 0) Log.Write("Mouse hook failed: " + Marshal.GetLastWin32Error());
            while (N.GetMessageW(out _, 0, 0, 0) > 0) { }
        }) { IsBackground = true, Name = "mouse", Priority = ThreadPriority.Highest };
        t.Start();
    }

    public unsafe nint Proc(int code, nint w, nint l)
    {
        if (code == 0)
        {
            var m = (N.MSLL*)l;
            // A plane or ball in flight is caught here: by the time Windows looks for the window under the pointer, it has flown on.
            if (_caught && w == 0x202) { _caught = false; Toy.HookHeld = false; return 1; }
            if (m->extra != N.Sig && !Off && w == 0x201 && Toy.Grab(m->pt.X, m->pt.Y, (int)m->time)) { _caught = true; return 1; }
            if (m->extra != N.Sig && !Off)
            {
                try
                {
                    int x = m->pt.X, y = m->pt.Y;
                    if (w == 0x200) Move(x, y);
                    else if (w == 0x201) { if (Down(x, y)) return 1; }
                    else if (w == 0x202) { if (Up(x, y)) return 1; }
                }
                catch (Exception e) { Log.Write(e.ToString()); }
            }
        }
        return N.CallNextHookEx(_h, code, w, l);
    }
}
