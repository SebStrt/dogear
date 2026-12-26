using System.Windows.Interop;
using WF = System.Windows.Forms;
namespace Dogear;

sealed class App : Application
{
    public static Settings Set; public static Clips Clips; public static Shelf Shelf; public static UndoService Undo; public static NotesService Notes; public static Media Media; public static Blue Blue; public static Focus Focus; public static NotionService Notion; public static Colours Colours; public static Dropper Dropper; public static Reader Reader; public static TackService Tacks; public static CornerWindow Corner;
    public static bool Demo; public static nint LastWindow; public static List<(string keys, string what, bool ok)> Keys = [];
    static WF.NotifyIcon _tray; static HwndSource _msg; static N.WinEventProc _fg; static Mutex _one; static EventWaitHandle _knock;
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--icon") { File.WriteAllBytes(args[1], Art.Ico()); return; }
        if (args.Length == 1 && args[0] == "--quit") { if (EventWaitHandle.TryOpenExisting("DogearQuit", out var q)) q.Set(); return; }      // closes the running Dogear properly, for updates
        Demo = args.Length > 0 && args[0] == "--demo";
        string tag = Demo ? "DogearDemo" + string.Concat(args.Skip(2)) : "Dogear"; _one = new Mutex(true, tag, out bool first); _knock = new EventWaitHandle(false, EventResetMode.AutoReset, tag + "Knock");
        if (!first) { _knock.Set(); return; }
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Write("CRASH " + e.ExceptionObject);
        var a = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown }; a.DispatcherUnhandledException += (_, e) => { Log.Write("ERROR " + e.Exception); e.Handled = true; };
        a.Startup += (_, _) => a.Begin(args); a.Run();
    }

    public static void Ui(Action a) => Current?.Dispatcher.BeginInvoke(a);
    public static void After(int ms, Action a) { var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += (_, _) => { t.Stop(); a(); }; t.Start(); }

    /// <summary>After so many drawn frames. Unlike After it also comes on time while something is moving: timers wait until all drawing is done.</summary>
    public static void Frames(int n, Action a) { TimeSpan last = default; EventHandler h = null; h = (_, e) => { var t = ((RenderingEventArgs)e).RenderingTime; if (t == last) return; last = t; if (--n > 0) return; CompositionTarget.Rendering -= h; a(); }; CompositionTarget.Rendering += h; }

    void Begin(string[] args)
    {
        var tip = new Style(typeof(ToolTip)); tip.Setters.Add(new Setter(Control.BackgroundProperty, Ink.B(Color.FromRgb(0x14, 0x15, 0x19)))); tip.Setters.Add(new Setter(Control.ForegroundProperty, Ink.Chalk)); tip.Setters.Add(new Setter(Control.BorderBrushProperty, Ink.B(Color.FromRgb(0x4A, 0x4B, 0x54)))); tip.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(9, 5, 9, 6))); Resources[typeof(ToolTip)] = tip;
        bool fresh = !File.Exists(Path.Combine(Store.Dir, "settings.dat"));      // asked now, because the corner window already saves the settings
        Set = Store.Load<Settings>("settings"); if (Environment.GetEnvironmentVariable("DOGEAR_VISIBLE") != null) Set.Private = false; Clips = new(); Shelf = new(); Undo = new(); Notes = new(); Media = new(); Blue = new(); Focus = new(); Notion = new(); Colours = new(); Dropper = new(); Reader = new(); Tacks = new();
        var hook = new MouseHook(); Corner = new CornerWindow(hook); if (!Demo || args.Length > 2 && args[2] == "throw") hook.Start();
        _msg = new HwndSource(new HwndSourceParameters("Dogear messages") { WindowStyle = 0, Width = 0, Height = 0 }); _msg.AddHook(Msg);
        _fg = (_, _, h, _, _, _, _) => { Corner.StayOnTop(); if (h != 0 && N.Pid(h) != (uint)Environment.ProcessId && N.Class(h) is not ("Shell_TrayWnd" or "Shell_SecondaryTrayWnd")) LastWindow = h; }; N.SetWinEventHook(3, 3, 0, _fg, 0, 0, 0); LastWindow = N.GetForegroundWindow();
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (_, _) => Ui(() => After(700, () => { Corner.Measure(); Toy.Resettle(); }));
        Body.Ramp = () => { var (m, s, _) = Corner.Where; return (m.R, m.B, (int)(130 * s)); };
        if (Demo) { Dogear.Demo.Run(args.Length > 1 ? args[1] : ".", args.Length > 2 ? args[2] : "screen"); return; }

        if (!N.AddClipboardFormatListener(_msg.Handle)) Log.Write("Clipboard listener failed");
        if (!Key_(1, 0x20, "Ctrl+Alt+Space", "open the corner")) { Keys.Clear(); Key_(1, 0x44, "Ctrl+Alt+D", "open the corner"); Log.Write("Ctrl+Alt+Space is taken by another app, using Ctrl+Alt+D"); } Key_(2, 0x56, "Ctrl+Alt+V", "clipboard"); Key_(3, 0x5A, "Ctrl+Alt+Z", "undo the last thing"); Key_(4, 0x4E, "Ctrl+Alt+N", "new note"); Key_(5, 0x43, "Ctrl+Alt+C", "pick a colour"); Key_(6, 0x54, "Ctrl+Alt+T", "copy text from the screen"); Key_(7, 0x50, "Ctrl+Alt+P", "pin a piece of the screen");
        Tray(); Media.Start(); Blue.Start(); Undo.Start(); Notes.Restore(); Tacks.Restore(); Notion.Start(); _ = Converter.Look();
        new Thread(() => { while (true) { _knock.WaitOne(); Ui(() => Corner.Open(null)); } }) { IsBackground = true }.Start();
        var quit = new EventWaitHandle(false, EventResetMode.AutoReset, "DogearQuit"); new Thread(() => { quit.WaitOne(); Ui(Quit); }) { IsBackground = true }.Start();
        SessionEnding += (_, _) => Flush();
        if (fresh) { Set.Save(); After(1500, () => Corner.Hint("notes", "Pull this corner")); }
        if (AutoStart) AutoStart = true;      // keeps the entry right if the app was moved
        Log.Write("Started");
    }
    static bool Key_(int id, uint vk, string keys, string what) { bool ok = N.RegisterHotKey(_msg.Handle, id, 0x4003, vk); Keys.Add((keys, what, ok)); return ok; }
    static nint Msg(nint h, int m, nint w, nint l, ref bool handled)
    {
        if (m == 0x031D) Clips.Changed_();
        else if (m == 0x0312) { handled = true; switch ((int)w) { case 1: Corner.Toggle(); break; case 2: Corner.Toggle("clipboard"); break; case 3: Undo.Latest(); break; case 4: Notes.New(); break; case 5: Dropper.Toggle(false); break; case 6: Reader.Toggle(false); break; case 7: Reader.Toggle(false, true); break; } }
        return 0;
    }
    static void Tray()
    {
        var m = new WF.ContextMenuStrip(); m.Items.Add("Open the corner", null, (_, _) => Corner.Open(null)); m.Items.Add("New note", null, (_, _) => Notes.New()); m.Items.Add("Copy text from the screen", null, (_, _) => Reader.Toggle(false)); m.Items.Add("Pin a piece of the screen", null, (_, _) => Reader.Toggle(false, true)); m.Items.Add("Pick a colour", null, (_, _) => Dropper.Toggle(false)); m.Items.Add("Settings", null, (_, _) => Corner.Open("settings")); m.Items.Add(new WF.ToolStripSeparator()); m.Items.Add("Quit Dogear", null, (_, _) => Quit());
        _tray = new WF.NotifyIcon { Text = "Dogear", Icon = new System.Drawing.Icon(new MemoryStream(Art.Ico()), 32, 32), ContextMenuStrip = m, Visible = true }; _tray.MouseClick += (_, e) => { if (e.Button == WF.MouseButtons.Left) Corner.Toggle(); };
    }
    static void Flush() { Log.Write("Closed normally"); Notes.Flush(); Clips.Flush(); Set.Save(); }
    public static void Quit() { Flush(); Awake.Set(false); if (_tray != null) _tray.Visible = false; Current.Shutdown(); }
    public static void SetPrivate(bool v) { Set.Private = v; Set.Save(); Corner.ApplyPrivacy(); Notes.Privacy(); Tacks.Privacy(); }
    public static bool AutoStart
    {
        get { using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey); return k?.GetValue("Dogear") != null; }
        set { using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey); if (value) k.SetValue("Dogear", $"\"{Environment.ProcessPath}\""); else k.DeleteValue("Dogear", false); }
    }
}

static class Art
{
    static byte[] Png(int n)
    {
        var v = new DrawingVisual(); using (var d = v.RenderOpen())
        {
            d.PushTransform(new ScaleTransform(n / 32.0, n / 32.0)); var paper = Ink.B(Color.FromRgb(0x33, 0x35, 0x40)); var line = Ink.B(Color.FromRgb(0x6C, 0x86, 0xB4));
            d.DrawGeometry(paper, Ink.P(Ink.Chalk, 1.6), Geometry.Parse("M4,3 H28 V17 L17,29 H4 Z")); foreach (var y in new[] { 9, 14, 19 }) d.DrawLine(Ink.P(line, 1.4), new(8, y), new(y == 19 ? 17 : 24, y)); d.DrawGeometry(Ink.Amber, Ink.P(Ink.Amber, 1), Geometry.Parse("M28,17 H17 V29 Z")); d.Pop();
        }
        var b = new RenderTargetBitmap(n, n, 96, 96, PixelFormats.Pbgra32); b.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); var m = new MemoryStream(); e.Save(m); return m.ToArray();
    }
    public static byte[] Ico()
    {
        int[] sizes = [16, 24, 32, 48, 64, 256]; var imgs = sizes.Select(Png).ToArray(); var m = new MemoryStream(); var w = new BinaryWriter(m); w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length); int off = 6 + 16 * sizes.Length;
        for (int i = 0; i < sizes.Length; i++) { w.Write((byte)(sizes[i] % 256)); w.Write((byte)(sizes[i] % 256)); w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write(imgs[i].Length); w.Write(off); off += imgs[i].Length; } foreach (var i in imgs) w.Write(i); return m.ToArray();
    }
}
