using System.Windows.Interop;
using System.Windows.Media.Media3D;
using System.Windows.Shapes;
namespace Dogear;

/// <summary>
/// The peeling corner. "Pull" is the vector from the monitor's bottom right corner to the lifted paper tip,
/// in DIPs, with x to the left and y up. Folding by a pull (S,S) and creasing it leaves an exact S×S square.
/// </summary>
sealed class CornerWindow : Window
{
    public const double S = Ink.Line * 20;                       // 520: the opened square
    static readonly double OpenLen = S * Math.Sqrt(2);
    enum Mode { Rest, Drag, Open, Heal }

    readonly MouseHook _hook;
    readonly Grid _root = new(), _under = new(), _content = new(), _tabs = new() { Height = 52 };
    readonly Rectangle _curl = new() { IsHitTestVisible = false };
    readonly CurlEffect _fx = new();
    readonly Border _pad = new() { Width = 190, Height = 190, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Background = Ink.Clear, AllowDrop = true, Visibility = Visibility.Collapsed };
    readonly TextBlock _minutes = Ink.T("", 21, Ink.Amber);
    readonly IconBtn _hintIcon = new("bell", 34, 30) { Color = Ink.Amber, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new(0, 0, 10, 10) };
    readonly Grid _slip = new() { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Height = 52, Visibility = Visibility.Collapsed, IsHitTestVisible = false };
    readonly TextBlock _slipText = Ink.T("", 19);
    readonly TranslateTransform _slipMove = new();
    readonly ImageBrush _snapBrush = new() { Stretch = Stretch.Fill };
    readonly TextBlock _heading = Ink.T("", 30);
    readonly Underline _rule = new();
    readonly Grid _host = new();
    readonly IconBtn _clip;
    readonly Dictionary<string, IconBtn> _tabBtns = [];
    public readonly Dictionary<string, Page> Pages = [];

    N.RECT _mon; double _scale = 1, C = 1040; public nint Hwnd;
    Mode _mode = Mode.Rest; Vector _m, _v, _goal; double _crease; bool _creasing;
    double _time, _healT, _healFrom, _ripple; Vector _healDir;
    double _resist, _tearPull, _strained; bool _regrab; Vector _grabOff;
    TimeSpan _last; bool _awake; int _idle;
    bool _hover, _lift, _dropOpened; double _focusCurl; DateTime _hintUntil; bool _flap;
    readonly Queue<(string, string)> _hints = [];
    NoteWindow _carried;
    readonly DispatcherTimer _keepTop;
    public Page Current { get; private set; }
    public bool IsOpen => _mode == Mode.Open;
    public event Action Tore;

    // Shared with the hook thread.
    volatile int _mx, _my, _dx, _dy, _grip = 26; volatile bool _down, _moved, _pending, _dragging, _swallow, _inZone, _nearDrag, _outside, _open;
    N.RECT _square;

    public CornerWindow(MouseHook hook)
    {
        _hook = hook; Title = "Dogear";
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = null; ShowInTaskbar = false; ShowActivated = false; Topmost = true;
        ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.Manual; Left = Top = 0; Width = Height = 100;
        UseLayoutRounding = true;

        Pages["clipboard"] = new ClipboardPage(); Pages["shelf"] = new ShelfPage(); Pages["undo"] = new UndoPage(); Pages["notes"] = new NotesPage();
        Pages["sound"] = new SoundPage(); Pages["bluetooth"] = new BluetoothPage(); Pages["focus"] = new FocusPage(); Pages["colours"] = new ColoursPage(); Pages["calculator"] = new CalculatorPage(); Pages["settings"] = new SettingsPage();

        // Underneath the page: plain paper, the row of icons, and whatever a small lift shows.
        _tabs.HorizontalAlignment = HorizontalAlignment.Right; _tabs.VerticalAlignment = VerticalAlignment.Bottom; _tabs.Width = S;
        var bar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var (k, p) in Pages)
        {
            if (k == "settings") continue;
            var key = k; var b = new IconBtn(k, 50, 29, p.Heading, () => Go(key)) { Margin = new(2, 0, 2, 0) };
            _tabBtns[k] = b; bar.Children.Add(b);
        }
        _tabs.Children.Add(bar);
        _minutes.HorizontalAlignment = HorizontalAlignment.Right; _minutes.VerticalAlignment = VerticalAlignment.Bottom; _minutes.Margin = new(0, 0, 9, 5);
        _under.Children.Add(new Image { Stretch = Stretch.Fill }); _under.Children.Add(_tabs); _under.Children.Add(_minutes); _under.Children.Add(_hintIcon);

        // On top of flap and hole together.
        _content.Width = _content.Height = S; _content.HorizontalAlignment = HorizontalAlignment.Right; _content.VerticalAlignment = VerticalAlignment.Bottom;
        _content.RowDefinitions.Add(new() { Height = new(Ink.Line * 3) }); _content.RowDefinitions.Add(new()); _content.RowDefinitions.Add(new() { Height = new(Ink.Line * 2 + 6) });
        var head = new Grid { Background = Ink.Clear, Cursor = Cursors.SizeAll, ToolTip = "Pull away for a note, push to the corner to close" };
        ToolTipService.SetInitialShowDelay(head, 1500);
        _heading.Margin = new(54, 0, 0, 0); _heading.VerticalAlignment = VerticalAlignment.Bottom; _heading.HorizontalAlignment = HorizontalAlignment.Left;
        _rule.Margin = new(52, 0, 0, 0); _rule.VerticalAlignment = VerticalAlignment.Bottom; _rule.HorizontalAlignment = HorizontalAlignment.Left; _rule.Height = 6;
        head.Children.Add(_heading); head.Children.Add(_rule);
        var tools = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new(0, 6, 14, 0) };
        _clip = new IconBtn("clip", 38, 25, "Keep open", () => { App.Set.Clipped = !App.Set.Clipped; _clip.Active = App.Set.Clipped; App.Set.Save(); }) { Active = App.Set.Clipped };
        _tabBtns["settings"] = new IconBtn("settings", 38, 24, "Settings", () => Go("settings"));
        tools.Children.Add(new IconBtn("plus", 38, 24, "New note", () => App.Notes.New())); tools.Children.Add(_clip); tools.Children.Add(_tabBtns["settings"]);
        head.Children.Add(tools);
        head.MouseLeftButtonDown += (_, _) => GrabFlap();
        _host.Margin = new(54, 0, 20, 0); _host.ClipToBounds = true; Grid.SetRow(_host, 1);
        _content.Children.Add(head); _content.Children.Add(_host); _content.Visibility = Visibility.Collapsed;

        _slip.Children.Add(new Image { Stretch = Stretch.UniformToFill }); _slip.Children.Add(new SlipEdge());
        _slipText.Margin = new(24, 0, 26, 2); _slip.Children.Add(_slipText); _slip.RenderTransform = _slipMove; _slip.MaxWidth = 380;

        _curl.Fill = _snapBrush; _curl.Effect = _fx;
        _root.Children.Add(_under); _root.Children.Add(_slip); _root.Children.Add(_curl); _root.Children.Add(_content); _root.Children.Add(_pad);
        Content = _root;

        AllowDrop = true;
        _pad.DragEnter += (_, e) => { if (Shelf.Accepts(e.Data)) { _dropOpened = true; Open("shelf"); } e.Handled = true; };
        _pad.DragOver += (_, e) => { e.Effects = Shelf.Accepts(e.Data) ? Shelf.Effect(e) : DragDropEffects.None; e.Handled = true; };
        _pad.Drop += (_, e) => { _dropOpened = false; App.Shelf.Add(e.Data); e.Handled = true; };
        DragOver += (_, e) => { e.Effects = Shelf.Accepts(e.Data) ? Shelf.Effect(e) : DragDropEffects.None; e.Handled = true; };
        Drop += (_, e) => { _dropOpened = false; if (!App.Shelf.DraggingOut) { App.Shelf.Add(e.Data); Go("shelf"); } e.Handled = true; };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { Shut(); e.Handled = true; } };

        _hook.Down = HookDown; _hook.Move = HookMove; _hook.Up = HookUp;
        _keepTop = new DispatcherTimer(TimeSpan.FromMilliseconds(400), DispatcherPriority.Background, (_, _) => { if (IsVisible && _carried == null) N.Topmost(Hwnd); }, Dispatcher);

        new WindowInteropHelper(this).EnsureHandle();
        Hwnd = new WindowInteropHelper(this).Handle;
        N.ExStyle(Hwnd, 0x80, true);                              // tool window: not in Alt+Tab
        HwndSource.FromHwnd(Hwnd).AddHook((nint h, int msg, nint w, nint l, ref bool handled) => { if (msg == 0x02E0) Dispatcher.BeginInvoke(Place); return 0; });
        ApplyPrivacy();
        SetState(); Measure();
        Go(Pages.ContainsKey(App.Set.Tab) ? App.Set.Tab : "clipboard");
        // Warm up off to one side of time: the first real pull should not wait for JIT, shader and layout.
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () => { if (_mode == Mode.Rest && !IsVisible) { Snap(); Reveal(); Wake(); } });
    }

    static bool Showing => !App.Set.Private || App.Demo;
    public void ApplyPrivacy() => N.SetWindowDisplayAffinity(Hwnd, Showing ? 0u : 0x11u);

    /// <summary>Finds the corner again, for instance after a monitor was plugged in.</summary>
    public void Measure()
    {
        _mon = N.RightmostMonitor(); if (_mon.W == 0) return;
        _scale = N.ScaleAt(_mon.R - 2, _mon.B - 2);
        C = Math.Min(1040, Math.Min(_mon.W, _mon.H) / _scale);
        int px = (int)Math.Round(C * _scale); C = px / _scale;
        int s = (int)Math.Round(S * _scale);
        _square = new N.RECT { L = _mon.R - s, T = _mon.B - s, R = _mon.R, B = _mon.B };
        ((Image)_under.Children[0]).Source = Ink.Paper(px, px, _scale, Color.FromRgb(0x1C, 0x1D, 0x22), true, 40, S, 3, .85);
        var back = Ink.Paper(px, px, _scale, Color.FromRgb(0x27, 0x28, 0x2F), false, 40, 80, 5);
        _fx.Paper = new ImageBrush(back) { Stretch = Stretch.Fill };
        ((Image)_slip.Children[0]).Source = Ink.Paper((int)(400 * _scale), (int)(52 * _scale), _scale, Color.FromRgb(0x27, 0x28, 0x2F), true, 0, 0, 9);
        Place();
    }
    void Place()
    {
        int px = (int)Math.Round(C * _scale);
        N.SetWindowPos(Hwnd, -1, _mon.R - px, _mon.B - px, px, px, 0x10);
        _root.Width = _root.Height = C;
    }
    double _snapAge = -9;
    void Snap()
    {
        int px = (int)Math.Round(C * _scale);
        // Our own window must not end up in the picture, so it steps out of screen captures for a moment.
        bool hide = IsVisible && Showing; if (hide) { N.SetWindowDisplayAffinity(Hwnd, 0x11); N.DwmFlush(); N.DwmFlush(); }
        try { _snapBrush.ImageSource = N.Grab(_mon.R - px, _mon.B - px, px, px); _snapAge = _time; } catch (Exception e) { Log.Write("Snapshot: " + e.Message); }
        if (hide) ApplyPrivacy();
    }

    // ───────────── hook thread: decide quickly, hand everything else to the UI ─────────────

    void Post(Action a) => Dispatcher.BeginInvoke(DispatcherPriority.Input, a);
    bool InGrip(int x, int y) => x >= _mon.R - _grip * _scale && y >= _mon.B - _grip * _scale && x <= _mon.R + 40 && y <= _mon.B + 40;
    bool Near(int x, int y, double d) => x >= _mon.R - d * _scale && y >= _mon.B - d * _scale && x <= _mon.R + 40 && y <= _mon.B + 40;

    bool HookDown(int x, int y)
    {
        _down = true; _moved = false; _dx = _mx = x; _dy = _my = y; _outside = false;
        if (!_open && InGrip(x, y)) { _pending = _swallow = true; return true; }
        if (_open && !(x >= _square.L && y >= _square.T && x < _square.R && y < _square.B))
            _outside = App.Demo || N.Pid(N.WindowFromPoint(new N.POINT { X = x, Y = y })) != (uint)Environment.ProcessId;
        return false;
    }
    void HookMove(int x, int y)
    {
        _mx = x; _my = y;
        if (_down)
        {
            if (!_moved && Math.Abs(x - _dx) + Math.Abs(y - _dy) > 6 * _scale)
            {
                _moved = true;
                if (_pending) { _pending = false; _dragging = true; Post(() => BeginDrag(false)); }
            }
            if (_moved && !_dragging && !_pending)
            {
                bool near = Near(x, y, 120);
                if (near != _nearDrag) { _nearDrag = near; Post(() => Lift(near)); }
            }
        }
        else
        {
            bool z = InGrip(x, y);
            if (z != _inZone) { _inZone = z; Post(() => { _hover = z; if (z && _mode == Mode.Rest) Start(); Wake(); }); }
        }
    }
    bool HookUp(int x, int y)
    {
        _down = false; _mx = x; _my = y;
        if (_pending) { _pending = _swallow = false; Task.Run(N.Click); return true; }    // just a click: pass it on to whatever is there
        if (_dragging) { _dragging = false; bool s = _swallow; _swallow = false; Post(EndDrag); return s; }
        if (_outside && !_moved) Post(() => { if (!App.Set.Clipped) Shut(); });
        if (_nearDrag) { _nearDrag = false; Post(() => Lift(false)); }
        if (_dropOpened) Post(() => App.After(500, () => { if (_dropOpened) { _dropOpened = false; if (!App.Set.Clipped) Shut(); } }));
        return false;
    }

    // ───────────── actions ─────────────

    void Start() { SetState(); if (!IsVisible || _time - _snapAge > .5) Snap(); Reveal(); }
    void Reveal() { if (!IsVisible) { Show(); Place(); } N.Topmost(Hwnd); }

    public void BeginDrag(bool regrab)
    {
        if (!regrab) { if (_mode == Mode.Heal) _m = default; Start(); }
        else Snap();
        _hover = _inZone = false; _regrab = regrab; _mode = Mode.Drag; _open = false; _creasing = false; _grabOff = regrab ? new Vector(S, S) - Mouse() : default;
        _resist = regrab ? OpenLen : 430; _tearPull = regrab ? 290 : 390; _strained = 0;
        SetState(); Wake();
    }
    void GrabFlap()
    {
        if (_mode != Mode.Open) return;
        // The press itself reached our window normally; from here the hook reports the movement.
        _swallow = false; _dragging = true; BeginDrag(true);
    }
    Vector Mouse() => new((_mon.R - _mx) / _scale, (_mon.B - _my) / _scale);

    void EndDrag()
    {
        if (_carried != null) { var n = _carried; _carried = null; n.LetGo(); return; }
        if (_mode != Mode.Drag) return;
        if (_m.Length > (_regrab ? OpenLen * .8 : 85)) Open(null); else Shut();
    }
    public void Toggle(string tab = null) { if (_mode == Mode.Open && (tab == null || Current == Pages[tab])) Shut(); else Open(tab); }
    public void Open(string tab)
    {
        if (tab != null) Go(tab);
        if (_mode == Mode.Open) return;
        if (_mode != Mode.Drag) { if (_mode == Mode.Heal) _m = default; Start(); }
        _mode = Mode.Open; _open = true; _goal = new Vector(S, S); _creasing = false;
        SetState(); Wake();
        App.After(380, () => { if (_mode == Mode.Open && !_nearDrag && !_dropOpened) Activate(); });
    }
    public void Shut()
    {
        if (_mode is Mode.Heal) return;
        if (_mode == Mode.Open) Snap();
        bool was = _mode == Mode.Open; _mode = Mode.Rest; _open = false; _creasing = false;
        if (was) Current?.Hidden();
        SetState(); Wake();
        if (was && IsActive && N.IsWindow(App.LastWindow)) N.SetForegroundWindow(App.LastWindow);
    }
    void Tear()
    {
        double leg = _m.Length / Math.Sqrt(2), ang = Math.Atan2(_m.Y, _m.X) * 180 / Math.PI - 45;
        _healDir = _m; _healDir.Normalize(); _healFrom = _m.Length / 2 + 40; _healT = 0; _ripple = 16;
        _mode = Mode.Heal; _open = false; _m = default; _v = default; _crease = 0; _creasing = false;
        if (_regrab) Current?.Hidden();
        SetState();
        _carried = App.Notes.Peel(leg, ang, () => (_mx, _my));
        Tore?.Invoke(); Wake();
    }
    public void Go(string tab)
    {
        if (!Pages.TryGetValue(tab, out var p)) return;
        if (Current != p)
        {
            if (_content.IsVisible) Current?.Hidden();
            Current = p; _host.Children.Clear(); _host.Children.Add(p); _heading.Text = p.Heading;
            _heading.Measure(new(400, 60)); _rule.Width = _heading.DesiredSize.Width + 8 - _heading.Margin.Left; _rule.InvalidateVisual();
            foreach (var (k, b) in _tabBtns) b.Active = k == tab;
            p.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(170)));
            if (tab != "settings") { App.Set.Tab = tab; App.Set.Save(); }
            if (_content.IsVisible) p.Shown();
        }
    }
    /// <summary>While a colour is being picked the corner ignores the mouse.</summary>
    public void Resting(bool on) { _hook.Off = on; if (on) { _down = _pending = _dragging = _swallow = _hover = _inZone = false; } }
    /// <summary>A file (or a note) is being carried near the corner: open up a little to catch it.</summary>
    public void Lift(bool on)
    {
        if (_lift == on) return;
        _lift = on; if (on && _mode == Mode.Rest) Start(); SetState(); Wake();
    }
    /// <summary>0 hides the focus timer's curl; otherwise it grows from 0 to 1 over the session.</summary>
    public void FocusCurl(double part, string label)
    {
        double want = part <= 0 ? 0 : 42 + 66 * part; _minutes.Text = label ?? "";
        if (want > 0 && _focusCurl == 0 && _mode == Mode.Rest) Start();
        if (Math.Abs(want - _focusCurl) > .4 || want == 0) { _focusCurl = want; if (_mode == Mode.Rest && want > 0) Snap(); Wake(); }
    }
    public void Hint(string icon, string text)
    {
        if (_mode != Mode.Rest) return;
        if (_hintUntil > DateTime.Now) { if (_hints.Count < 3) _hints.Enqueue((icon, text)); return; }
        Start(); _hintIcon.Icon = icon; _slipText.Text = text; _hintUntil = DateTime.Now.AddSeconds(3.4); _flap = true;
        _slip.Margin = new(0, 0, 96, 58); _slip.Visibility = Visibility.Visible;
        _slip.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260)) { BeginTime = TimeSpan.FromMilliseconds(160), FillBehavior = FillBehavior.HoldEnd });
        _slipMove.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(130, 0, TimeSpan.FromMilliseconds(420)) { EasingFunction = new BackEase { Amplitude = .3, EasingMode = EasingMode.EaseOut } });
        App.After(3300, () =>
        {
            _slip.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(260)));
            _slipMove.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(120, TimeSpan.FromMilliseconds(300)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } });
            App.After(300, () => { _slip.Visibility = Visibility.Collapsed; SetState(); Wake(); if (_hints.Count > 0) { var (i, t) = _hints.Dequeue(); Hint(i, t); } });
        });
        SetState(); Wake();
    }

    void SetState()
    {
        bool rest = _mode == Mode.Rest, hint = _hintUntil > DateTime.Now;
        _tabs.Visibility = rest ? Visibility.Collapsed : Visibility.Visible;
        _hintIcon.Visibility = rest && hint ? Visibility.Visible : Visibility.Collapsed;
        _minutes.Visibility = rest && !hint ? Visibility.Visible : Visibility.Collapsed;
        _pad.Visibility = rest && _lift ? Visibility.Visible : Visibility.Collapsed;
        N.ExStyle(Hwnd, 0x20, rest && !_lift || _mode == Mode.Heal);           // let clicks fall through unless there is something to touch
        if (_mode != Mode.Open && _content.Visibility == Visibility.Visible)
        {
            var f = new DoubleAnimation(0, TimeSpan.FromMilliseconds(90)); f.Completed += (_, _) => { if (_mode != Mode.Open) _content.Visibility = Visibility.Collapsed; };
            _content.BeginAnimation(OpacityProperty, f);
        }
        Cursor = _mode == Mode.Drag ? Cursors.SizeAll : null;
    }
    void ShowContent()
    {
        if (_content.Visibility == Visibility.Visible && _content.Opacity > .9) return;
        _content.Visibility = Visibility.Visible;
        _content.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));
        Current?.Shown();
    }

    // ───────────── motion ─────────────

    void Wake() { _idle = 0; if (!_awake) { _awake = true; _last = default; CompositionTarget.Rendering += Tick; } }

    public int Frames;
    void Tick(object s, EventArgs e)
    {
        var rt = ((RenderingEventArgs)e).RenderingTime; if (rt == _last) return;
        double dt = _last == default ? 1 / 120.0 : Math.Min((rt - _last).TotalSeconds, 1 / 25.0); _last = rt; _time += dt; Frames++;

        if (_mode == Mode.Heal)
        {
            _healT += dt / .62;
            double x = Math.Clamp(_healT, 0, 1), ease = x < .5 ? 4 * x * x * x : 1 - Math.Pow(-2 * x + 2, 3) / 2;
            double e0 = _healFrom + (-46 - _healFrom) * ease; _ripple = 5 + 15 * Math.Sin(Math.PI * Math.Min(1, x * 1.05));
            Draw(_healDir, e0, 0, 1);
            if (_healT >= 1) { _mode = Mode.Rest; _m = default; SetState(); _idle = 0; }
            return;
        }

        double k = 260, c = 24;
        if (_mode == Mode.Drag)
        {
            var want = Mouse() + _grabOff; double len = Math.Max(want.Length, .01);
            double a = Math.Atan2(want.Y, want.X); a = Math.Clamp(a, .40, 1.17);
            a = Math.PI / 4 + (a - Math.PI / 4) * Math.Clamp(len / 90, 0, 1);
            double over = len - _resist;
            _strained = over > 0 ? _strained + dt : 0;                                            // a quick flick is not a tear: it has to be meant
            if (over > _tearPull && _strained > .28) { Tear(); return; }
            over = Math.Min(over, _tearPull);
            double strain = Math.Max(0, over / _tearPull);
            if (over > 0) len = _resist + over * (.34 - .12 * strain) + Math.Sin(_time * 75) * 1.6 * strain * strain;   // it holds on, and starts to tremble
            _goal = new Vector(Math.Cos(a) * len, Math.Sin(a) * len); k = 1500; c = 70;
        }
        else if (_mode == Mode.Rest)
        {
            double g = _focusCurl;
            if (_hover) g = Math.Max(g, 34);
            if (_lift) g = Math.Max(g, 112);
            if (_hintUntil > DateTime.Now) g = Math.Max(g, 84 + (_flap ? 5 * Math.Sin(_time * 9) * Math.Clamp((_hintUntil - DateTime.Now).TotalSeconds - 2.2, 0, 1) : 0));
            _goal = new Vector(g, g); k = _m.Length > 300 ? 120 : 190; c = _m.Length > 300 ? 21 : 19;
        }
        else { k = 150; c = 20; }

        int steps = Math.Max(1, (int)Math.Ceiling(dt / .004)); double h = dt / steps;
        for (int i = 0; i < steps; i++) { _v += ((_goal - _m) * k - _v * c) * h; _m += _v * h; }
        if (_m.X < 0) { _m.X = 0; _v.X = 0; } if (_m.Y < 0) { _m.Y = 0; _v.Y = 0; }

        if (_mode == Mode.Open)
        {
            if (!_creasing && (_goal - _m).Length < 26) _creasing = true;                        // page is down: run a finger along the fold
            if (_creasing) _crease = Math.Min(1, _crease + dt / .30);
            if (_crease > .62) ShowContent();
        }
        else _crease = Math.Max(0, _crease - dt / .10);

        double grip = Math.Max(26, _mode == Mode.Rest ? _focusCurl * .8 : 0); _grip = (int)grip;
        double rad = Math.Min(44, _m.Length * .17);
        if (_m.Length < 1.2 && _goal.Length < 1) { _under.Clip = Geometry.Empty; _curl.Visibility = Visibility.Collapsed; }
        else Draw(_m, _m.Length, rad, 0);

        bool still = (_goal - _m).Length < .25 && _v.Length < 2 && (_mode != Mode.Open || _crease >= 1) && _mode != Mode.Drag && !(_hintUntil > DateTime.Now) && (_mode == Mode.Open || _crease <= 0);
        _idle = still ? _idle + 1 : 0;
        if (_idle > 4)
        {
            _awake = false; CompositionTarget.Rendering -= Tick;
            if (_mode == Mode.Rest && _goal.Length < 1 && _slip.Visibility != Visibility.Visible) Hide();
        }
    }

    static double Smooth(double a, double b, double x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    void Draw(Vector dir, double len, double rad, int mode)
    {
        dir.Normalize(); double sweep = -560 + 1120 * _crease, soft = 150;
        _curl.Visibility = Visibility.Visible;
        _fx.A = new Point4D(dir.X, dir.Y, len, rad);
        _fx.B = new Point4D(sweep, soft, C, mode);
        _fx.E = new Point4D(1, _mode == Mode.Drag ? .006 : 0, _time % 60, _ripple);
        // The sheet underneath only shows up to the fold.
        var g = new StreamGeometry();
        using (var x = g.Open())
        {
            Point At(double t, double w) => new(C - (dir.X * t - dir.Y * w), C - (dir.Y * t + dir.X * w));
            x.BeginFigure(At(-3000, -3000), true, true);
            for (double w = -1500; w <= 1500; w += w > -760 && w < 760 ? 20 : 185)
            {
                double t;
                if (mode == 1) t = len + _ripple * (.6 * Math.Sin(w * .018 + _time % 60 * 9) + .4 * Math.Sin(w * .041 - _time % 60 * 13)) + 4;
                else { double r = Math.Max(rad * Smooth(sweep - soft, sweep + soft, w), .6); t = (len + Math.PI * r) / 2 - r * .15; }
                x.LineTo(At(t, w), false, false);
            }
            x.LineTo(At(-3000, 3000), false, false);
        }
        g.Freeze(); _under.Clip = g;
    }

    /// <summary>For the self-test: stands in for the mouse without moving the real one.</summary>
    public void Fake(string what, double x, double y)
    {
        int px = _mon.R - (int)(x * _scale), py = _mon.B - (int)(y * _scale);
        if (what == "down") HookDown(px, py); else if (what == "up") HookUp(px, py); else HookMove(px, py);
    }
    public (N.RECT mon, double scale, double c) Where => (_mon, _scale, C);
    public void StayOnTop() { if (IsVisible && _carried == null) N.Topmost(Hwnd); }
    /// <summary>Is this spot on the open page?</summary>
    public bool Over(int x, int y) => _open && x >= _square.L && y >= _square.T && x < _square.R && y < _square.B;
    public bool NearCorner(int x, int y) => Near(x, y, 150);

    class Underline : FrameworkElement
    {
        protected override void OnRender(DrawingContext dc)
        { if (ActualWidth > 5) { dc.DrawGeometry(null, Ink.P(Ink.Amber, 2), Ink.RoughLine(2, 2.5, ActualWidth - 2, 1.5, 7, 1.1)); } }
    }
    class SlipEdge : FrameworkElement
    { protected override void OnRender(DrawingContext dc) => dc.DrawGeometry(null, Ink.P(Ink.Dim, 1.3), Ink.RoughRect(ActualWidth, ActualHeight, 6, 2, 1)); }
}
