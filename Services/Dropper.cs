using System.Windows.Interop;
namespace Dogear;

/// <summary>The last colours you picked, newest first.</summary>
sealed class Colours
{
    public readonly List<string> All = Store.Load<List<string>>("colours"); public event Action Changed;
    public void Add(string hex) { All.Remove(hex); All.Insert(0, hex); if (All.Count > 28) All.RemoveAt(28); Save(); }
    public void Remove(string hex) { All.Remove(hex); Save(); }
    public void Clear() { All.Clear(); Save(); }
    void Save() { Store.Save("colours", All); Changed?.Invoke(); }
    public static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";
    public static Color Of(string hex) { try { return (Color)ColorConverter.ConvertFromString(hex); } catch { return Colors.Gray; } }
    public static string Rgb(Color c) => $"rgb({c.R}, {c.G}, {c.B})";
    public static string Hsl(Color c)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, hi = Math.Max(r, Math.Max(g, b)), lo = Math.Min(r, Math.Min(g, b)), d = hi - lo, l = (hi + lo) / 2, s = d == 0 ? 0 : d / (1 - Math.Abs(2 * l - 1));
        double h = d == 0 ? 0 : hi == r ? (g - b) / d % 6 : hi == g ? (b - r) / d + 2 : (r - g) / d + 4; int deg = ((int)Math.Round(h * 60) + 360) % 360; return $"hsl({deg}, {Math.Round(s * 100)}%, {Math.Round(l * 100)}%)";
    }
}

/// <summary>
/// Picks a colour anywhere on screen. Invisible sheets over every monitor catch the click, and a magnifier follows the pointer.
/// Sheets and magnifier are left out of screen captures, so what is read is always what lies underneath.
/// </summary>
sealed class Dropper
{
    readonly List<Window> _sheets = []; Window _loupe; Glass _glass; bool _back; int _run; public bool On { get; private set; } public Func<(int x, int y)> Point = () => { N.GetCursorPos(out var p); return (p.X, p.Y); };

    public void Toggle(bool back) { if (On) Stop(null); else if (!App.Reader.On) Start(back); }
    void Start(bool back)
    {
        On = true; _back = back; int run = ++_run; App.Corner.Resting(true); App.Corner.Shut();
        try
        {
            foreach (var m in N.Monitors())
            {
                var w = Bare(); w.Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)); w.Cursor = Cursors.Cross; w.Title = "Dogear colour picker"; var h = Ready(w); _sheets.Add(w);
                w.MouseLeftButtonUp += (_, _) => Pick(); w.MouseRightButtonUp += (_, _) => Stop(null);
                w.PreviewKeyDown += (_, e) => { e.Handled = true; switch (e.Key) { case Key.Escape: Stop(null); break; case Key.Enter or Key.Space: Pick(); break; case Key.Left: Nudge(-1, 0); break; case Key.Right: Nudge(1, 0); break; case Key.Up: Nudge(0, -1); break; case Key.Down: Nudge(0, 1); break; } };
                w.Show(); for (int i = 0; i < 2; i++) N.SetWindowPos(h, -1, m.L, m.T, m.W, m.H, 0x10);          // twice, because the first move can change the scaling
            }
            _loupe = Bare(); _loupe.Content = _glass = new Glass(); _loupe.IsHitTestVisible = false; var l = Ready(_loupe); N.ExStyle(l, 0x20, true); Follow(null, null); _loupe.Show(); Follow(null, null);
            CompositionTarget.Rendering += Follow; if (!App.Demo) { var (x, y) = Point(); var at = _sheets.Zip(N.Monitors()).FirstOrDefault(s => x >= s.Second.L && x < s.Second.R && y >= s.Second.T && y < s.Second.B).First ?? _sheets[0]; at.Activate(); at.Focus(); }
            App.After(120_000, () => { if (On && _run == run) Stop(null); });                                       // never leave the screen covered
        }
        catch (Exception e) { Log.Write("Colour picker: " + e); Stop(null); }
    }
    internal static Window Bare() => new() { WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = null, ShowInTaskbar = false, ShowActivated = false, Topmost = true, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0, Width = 10, Height = 10, Focusable = true };
    internal static nint Ready(Window w) { var h = new WindowInteropHelper(w).EnsureHandle(); N.ExStyle(h, 0x80, true); N.SetWindowDisplayAffinity(h, 0x11); return h; }
    static void Nudge(int dx, int dy) { N.GetCursorPos(out var p); N.SetCursorPos(p.X + dx, p.Y + dy); }

    void Follow(object s, EventArgs e)
    {
        try
        {
            var (x, y) = Point(); int r = Glass.Cells / 2; _glass.Look(N.Grab(x - r, y - r, Glass.Cells, Glass.Cells));
            var m = N.MonitorAt(x, y); double k = N.ScaleAt(x, y); int w = (int)(Glass.W * k), h = (int)(Glass.H * k), gap = (int)(22 * k); int lx = x + gap + w > m.R ? x - gap - w : x + gap, ly = y + gap + h > m.B ? y - gap - h : y + gap;
            N.SetWindowPos(new WindowInteropHelper(_loupe).Handle, -1, lx, ly, w, h, 0x10);
        }
        catch (Exception x) { Log.Write("Magnifier: " + x.Message); Stop(null); }
    }
    public static Color At(int x, int y) { var b = new byte[4]; N.Grab(x, y, 1, 1).CopyPixels(b, 4, 0); return Color.FromRgb(b[2], b[1], b[0]); }
    public void Pick() { if (!On) return; var (x, y) = Point(); string hex = null; try { hex = Colours.Hex(At(x, y)); } catch (Exception e) { Log.Write("Colour: " + e.Message); } Stop(hex); }
    void Stop(string hex)
    {
        if (!On) return; On = false; CompositionTarget.Rendering -= Follow; foreach (var w in _sheets) try { w.Close(); } catch { } _sheets.Clear(); try { _loupe?.Close(); } catch { } _loupe = null;
        App.After(80, () => App.Corner.Resting(false)); if (hex != null) { App.Colours.Add(hex); if (!App.Demo) App.Clips.Copy(new Clip { Kind = "color", Text = hex }); }
        if (App.Demo) return; if (_back) App.After(120, () => App.Corner.Open("colours")); else { if (N.IsWindow(App.LastWindow)) N.SetForegroundWindow(App.LastWindow); if (hex != null) App.After(400, () => App.Corner.Hint("colours", hex + " copied")); }
    }
}

/// <summary>The magnifier: a wobbly ring with big pixels, and the colour's name on a slip below.</summary>
sealed class Glass : FrameworkElement
{
    public const int Cells = 15; public const double W = 178, H = 212; BitmapSource _b; Color _c;
    public Glass() { Width = W; Height = H; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor); }
    public void Look(BitmapSource b) { _b = b; var p = new byte[4]; b.CopyPixels(new Int32Rect(Cells / 2, Cells / 2, 1, 1), p, 4, 0); _c = Color.FromRgb(p[2], p[1], p[0]); InvalidateVisual(); }
    protected override void OnRender(DrawingContext dc)
    {
        if (_b == null) return; var mid = new Point(W / 2, 86); double r = 78, cell = r * 2 / Cells; var ring = new EllipseGeometry(mid, r, r); var night = Color.FromRgb(0x27, 0x28, 0x2F);
        dc.PushClip(ring); dc.DrawImage(_b, new Rect(mid.X - r, mid.Y - r, r * 2, r * 2)); dc.Pop();
        dc.DrawGeometry(null, Ink.P(Ink.B(night), 7), ring); dc.DrawGeometry(null, Ink.P(Ink.Chalk, 2), Ink.Rough(ring, 4, 1.1, 4, 20));
        var box = new Rect(mid.X - cell / 2, mid.Y - cell / 2, cell, cell); dc.DrawRectangle(null, new Pen(Ink.B(night), 3), box); dc.DrawRectangle(null, new Pen(Ink.Amber, 1.5), box);
        dc.PushTransform(new TranslateTransform(24, 172)); dc.DrawRoundedRectangle(Ink.B(night), null, new Rect(1, 1, 128, 34), 7, 7); dc.DrawGeometry(null, Ink.P(Ink.Dim, 1.5), Ink.RoughRect(130, 36, 3));
        dc.DrawEllipse(Ink.B(_c), Ink.P(Ink.Chalk, 1.3), new Point(20, 18), 9, 9); dc.DrawText(new FormattedText(Colours.Hex(_c), System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Ink.Hand, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), 19, Ink.Chalk, VisualTreeHelper.GetDpi(this).PixelsPerDip), new(38, 5)); dc.Pop();
    }
}

/// <summary>A blot of paint. The seed gives each one its own shape.</summary>
sealed class Blot : FrameworkElement
{
    readonly Color _c; readonly int _seed; bool _over;
    public Blot(string hex, double size, Action click = null)
    {
        _c = Colours.Of(hex); _seed = _c.R * 7 + _c.G * 3 + _c.B; Width = Height = size; ToolTip = hex; System.Windows.Automation.AutomationProperties.SetName(this, hex); if (click == null) return; Cursor = Cursors.Hand;
        MouseEnter += (_, _) => { _over = true; InvalidateVisual(); }; MouseLeave += (_, _) => { _over = false; InvalidateVisual(); }; MouseLeftButtonUp += (_, e) => { click(); e.Handled = true; };
    }
    protected override void OnRender(DrawingContext dc)
    {
        double s = ActualWidth, r = s * .34; dc.DrawRectangle(Ink.Clear, null, new Rect(0, 0, s, s)); var rnd = new Random(_seed); var g = new StreamGeometry(); int n = 9; var pts = new Point[n]; for (int i = 0; i < n; i++) { double a = i * Math.PI * 2 / n, l = r * (.84 + rnd.NextDouble() * .4); pts[i] = new(s / 2 + Math.Cos(a) * l, s / 2 + Math.Sin(a) * l); }
        Point Mid(int i) => new((pts[i % n].X + pts[(i + 1) % n].X) / 2, (pts[i % n].Y + pts[(i + 1) % n].Y) / 2); using (var c = g.Open()) { c.BeginFigure(Mid(0), true, true); for (int i = 1; i <= n; i++) c.QuadraticBezierTo(pts[i % n], Mid(i), true, true); }
        var edge = Ink.P(_over ? Ink.Amber : Ink.B(Ink.ChalkC, .55), _over ? 2 : 1.3); dc.DrawGeometry(Ink.B(_c), edge, g); for (int i = 0; i < 2; i++) { double a = rnd.NextDouble() * 6.28, d = s * .045 * (.7 + rnd.NextDouble()); dc.DrawEllipse(Ink.B(_c), Ink.P(edge.Brush, 1), new(s / 2 + Math.Cos(a) * s * .43, s / 2 + Math.Sin(a) * s * .43), d, d); }
    }
}
