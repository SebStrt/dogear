namespace Dogear;

/// <summary>Everything that makes it look drawn: ink, paper, wobbly lines, icons.</summary>
static class Ink
{
    public const double Line = 26;          // spacing of the ruled lines; every row is a multiple of it
    public static readonly Color ChalkC = Color.FromRgb(0xEC, 0xE8, 0xDD), DimC = Color.FromRgb(0xA5, 0xA2, 0x99),
        AmberC = Color.FromRgb(0xF0, 0xB8, 0x4E), RedC = Color.FromRgb(0xE0, 0x6C, 0x68);
    public static readonly Brush Chalk = B(ChalkC), Dim = B(DimC), Amber = B(AmberC), Red = B(RedC), Faint = B(ChalkC, .10), Clear = B(Colors.White, 0.004);
    public static readonly FontFamily Hand = new("Ink Free, Segoe Print");

    public static SolidColorBrush B(Color c, double a = 1) { var b = new SolidColorBrush(Color.FromArgb((byte)(a * 255), c.R, c.G, c.B)); b.Freeze(); return b; }
    public static readonly Brush Dark = B(Color.FromRgb(0x2C, 0x2E, 0x38)), DarkDim = B(Color.FromRgb(0x7A, 0x7C, 0x86)), DarkAmber = B(Color.FromRgb(0xC2, 0x7C, 0x0E));
    public static bool Light(Color paper) => paper.R > 160;
    /// <summary>The same ink on white paper.</summary>
    public static Brush On(bool white, Brush b) => !white ? b : b == Chalk ? Dark : b == Dim ? DarkDim : b == Amber ? DarkAmber : b;
    public static Pen P(Brush b, double w) => new(b, w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };

    public static TextBlock T(string s, double size = 17, Brush b = null, bool bold = true) => new()
    {
        Text = s, FontFamily = Hand, FontSize = size, Foreground = b ?? Chalk, TextTrimming = TextTrimming.CharacterEllipsis,
        FontWeight = bold ? FontWeights.Bold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center
    };

    static double Hash(int n) { unchecked { n = (n << 13) ^ n; return 1.0 - ((n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff) / 1073741824.0; } }
    static double Noise(int seed, double x)
    {
        int i = (int)Math.Floor(x); double f = x - i; f = f * f * (3 - 2 * f);
        return Hash(seed * 977 + i) * (1 - f) + Hash(seed * 977 + i + 1) * f;
    }

    /// <summary>Redraws a clean outline the way a hand would.</summary>
    public static Geometry Rough(Geometry g, int seed, double amp = .5, double step = 2, double wave = 6)
    {
        var flat = g.GetFlattenedPathGeometry(.08, ToleranceType.Absolute);
        var o = new StreamGeometry();
        using (var c = o.Open())
        {
            int fi = 0;
            foreach (var fig in flat.Figures)
            {
                var pts = new List<Point> { fig.StartPoint };
                foreach (var s in fig.Segments)
                    if (s is PolyLineSegment pl) pts.AddRange(pl.Points); else if (s is LineSegment ls) pts.Add(ls.Point);
                if (fig.IsClosed) { pts.Add(pts[0]); }
                var d = new List<Point>(); double len = 0; int sd = seed * 31 + fi++ * 7;
                Point W(Point p) => new(p.X + amp * Noise(sd, len / wave), p.Y + amp * Noise(sd + 3, len / wave));
                d.Add(W(pts[0]));
                for (int i = 1; i < pts.Count; i++)
                {
                    var v = pts[i] - pts[i - 1]; double l = v.Length; int n = Math.Max(1, (int)(l / step));
                    for (int j = 1; j <= n; j++) { len += l / n; d.Add(W(pts[i - 1] + v * j / n)); }
                }
                if (fig.IsClosed && pts.Count > 2) { var v = pts[1] - pts[0]; if (v.Length > .01) { v.Normalize(); len += amp * 3; d.Add(W(pts[0] + v * amp * 3)); } }
                c.BeginFigure(d[0], false, false);
                c.PolyLineTo(d.Skip(1).ToList(), true, true);
            }
        }
        o.Freeze();
        return o;
    }
    public static Geometry RoughLine(double x1, double y1, double x2, double y2, int seed, double amp = .8) =>
        Rough(new LineGeometry(new(x1, y1), new(x2, y2)), seed, amp, 4, 22);
    public static Geometry RoughRect(double w, double h, int seed, double r = 7, double amp = .9) =>
        Rough(new RectangleGeometry(new Rect(1.5, 1.5, Math.Max(1, w - 3), Math.Max(1, h - 3)), r, r), seed, amp, 4, 18);

    /// <summary>Dark ruled paper with a little grain, a few fibres and a red margin.</summary>
    public static BitmapSource Paper(int w, int h, double scale, Color baseC, bool upright, double margin, double marginFrom, int seed, double strength = 1)
    {
        // "upright" rules run across; the back of the page is ruled the other way, because folding it over turns it round.
        var px = new int[w * h]; var rnd = new Random(seed);
        var grainRow = new double[w / 3 + 2];
        double L = Line * scale; bool white = Light(baseC);
        for (int y = 0; y < h; y++)
        {
            if (y % 3 == 0) for (int i = 0; i < grainRow.Length; i++) grainRow[i] = (rnd.NextDouble() - .5) * 5;
            for (int x = 0; x < w; x++)
            {
                double fx = w - x - .5, fy = h - y - .5;                 // measured from the bottom right corner, like the shader
                double g = grainRow[x / 3] + (rnd.NextDouble() - .5) * 6;
                double along = upright ? fx : fy, across = upright ? fy : fx;
                double wob = 0.45 * scale * Math.Sin(along * .013 / scale + Math.Floor(across / L + .5) * 1.7);
                double dl = Math.Abs((across + wob + L / 2) % L - L / 2) / scale;
                double li = Math.Max(0, 1 - dl / 1.1) * .62 * strength * (.8 + .2 * Math.Sin(along * .05));
                double m = upright ? fx / scale : fy / scale;
                double mi = margin > 0 ? Math.Max(0, 1 - Math.Abs(m - (marginFrom - margin)) / 1.2) * .7 : 0;
                double r = baseC.R + g, gg = baseC.G + g, b = baseC.B + g;
                if (white) { r += (128 - r) * li; gg += (160 - gg) * li; b += (206 - b) * li; r += (222 - r) * mi; gg += (112 - gg) * mi; b += (112 - b) * mi; }
                else { r += (74 - r) * li; gg += (94 - gg) * li; b += (128 - b) * li; r += (150 - r) * mi; gg += (62 - gg) * mi; b += (68 - b) * mi; }
                px[y * w + x] = unchecked((int)0xFF000000) | C(r) << 16 | C(gg) << 8 | C(b);
            }
        }
        for (int f = 0; f < w * h / 9000; f++)
        {
            double x = rnd.Next(w), y = rnd.Next(h), a = rnd.NextDouble() * 6.28, bend = (rnd.NextDouble() - .5) * .3; int n = rnd.Next(5, 15), add = rnd.Next(5, 13); if (white) add = -add;
            for (int i = 0; i < n; i++, a += bend)
            {
                x += Math.Cos(a); y += Math.Sin(a);
                if (x < 0 || y < 0 || x >= w || y >= h) break;
                int o = (int)y * w + (int)x, v = px[o];
                px[o] = unchecked((int)0xFF000000) | C(((v >> 16) & 255) + add) << 16 | C(((v >> 8) & 255) + add) << 8 | C((v & 255) + add);
            }
        }
        static int C(double v) => (int)Math.Clamp(v, 0, 255);
        var s = BitmapSource.Create(w, h, 96 * scale, 96 * scale, PixelFormats.Bgr32, null, px, w * 4);
        s.Freeze();
        return s;
    }

    public static readonly Dictionary<string, string> Icons = new()
    {
        ["clipboard"] = "M5.5,5 H18.5 V21 H5.5 Z M9,6.5 V4 C9,2 15,2 15,4 V6.5 Z M9,11 H15 M9,14 H15 M9,17 H13",
        ["shelf"] = "M3,13 L6,5 H18 L21,13 V20 H3 Z M3,13 H8 C8.5,17 15.5,17 16,13 H21",
        ["undo"] = "M8,4 L3.5,8.5 L8,13 M4,8.5 H14 C22,8.5 22,19 14,19 H8",
        ["notes"] = "M4,4 H20 V14 L14,20 H4 Z M20,14 H14 V20 M8,8.5 H16 M8,12.5 H12",
        ["sound"] = "M3,9 H7 L12,5 V19 L7,15 H3 Z M15,9 C17,10.5 17,13.5 15,15 M17.8,6.2 C21.8,9.5 21.8,14.5 17.8,17.8",
        ["bluetooth"] = "M7,7.5 L17,16.5 L12,21 V3 L17,7.5 L7,16.5",
        ["focus"] = "M12,4 A8.5,8.5 0 1 1 11.9,4 M12,8 V12.5 L15,14.5 M10,1.8 H14",
        ["settings"] = "M4,7 H20 M4,12.5 H20 M4,18 H20 M9,5 V9 M15.5,10.5 V14.5 M7,16 V20",
        ["clip"] = "M9,8 V15.5 C9,19 14.5,19 14.5,15.5 V6 C14.5,1.5 6,1.5 6,6 V16 C6,23 17.8,23 17.8,16 V8",
        ["play"] = "M7,4.5 L19,12 L7,19.5 Z", ["pause"] = "M8,5 V19 M16,5 V19",
        ["next"] = "M5,5 L15,12 L5,19 Z M18.5,5 V19", ["prev"] = "M19,5 L9,12 L19,19 Z M5.5,5 V19",
        ["mic"] = "M12,3 C15,3 15,6 15,7 V11 C15,15 9,15 9,11 V7 C9,6 9,3 12,3 M5.5,11 C5.5,19 18.5,19 18.5,11 M12,17.5 V21 M8.5,21 H15.5",
        ["micoff"] = "M12,3 C15,3 15,6 15,7 V11 C15,15 9,15 9,11 V7 C9,6 9,3 12,3 M5.5,11 C5.5,19 18.5,19 18.5,11 M12,17.5 V21 M8.5,21 H15.5 M3.5,3.5 L20.5,20.5",
        ["awake"] = "M4,9 H16 V15 C16,20 4,20 4,15 Z M16,10.5 C21,9.5 21,16 16,15 M7.5,6.5 C6.5,5 8.5,4 7.5,2.5 M12,6.5 C11,5 13,4 12,2.5",
        ["trash"] = "M5,7 H19 M9.5,7 V4 H14.5 V7 M6.5,7 L7.5,20.5 H16.5 L17.5,7 M10.3,10.5 V17 M13.7,10.5 V17",
        ["pin"] = "M14,3 L21,10 L17,11 L13.5,14.5 L13,18.5 L5.5,11 L9.5,10.5 L13,7 Z M9,15 L3.5,20.5",
        ["plus"] = "M12,4.5 V19.5 M4.5,12 H19.5", ["close"] = "M6,6 L18,18 M18,6 L6,18", ["check"] = "M4.5,13 L10,18.5 L20,5.5",
        ["folder"] = "M3,19 V5.5 H9.5 L11.5,8 H21 V19 Z", ["file"] = "M6,3 H14 L19,8 V21 H6 Z M14,3 V8 H19",
        ["text"] = "M5,6 H19 M5,10.5 H19 M5,15 H16 M5,19.5 H11", ["link"] = "M10,14 C7,11 8,10 11,7 C14,4 20,9 16.5,12.5 L15,14 M14,10 C17,13 16,14 13,17 C10,20 4,15 7.5,11.5 L9,10",
        ["image"] = "M3,5 H21 V19 H3 Z M3,16 L9,10.5 L14,15.5 L16.5,13 L21,17 M16,8 A1.4,1.4 0 1 1 15.9,8",
        ["search"] = "M10.5,4 A6.5,6.5 0 1 1 10.4,4 M15.3,15.3 L20.5,20.5",
        ["headphones"] = "M4,15 V12 C4,2 20,2 20,12 V15 M4,14 H8 V20 H4 Z M16,14 H20 V20 H16 Z",
        ["keyboard"] = "M2.5,7 H21.5 V18 H2.5 Z M6,10.5 H7 M10,10.5 H11 M14,10.5 H15 M18,10.5 H18.6 M8,14.5 H16",
        ["mouse"] = "M12,3 C18,3 18,8 18,11 V14 C18,23 6,23 6,14 V11 C6,8 6,3 12,3 M12,3 V9",
        ["phone"] = "M7,2.5 H17 V21.5 H7 Z M10.5,18.5 H13.5", ["gamepad"] = "M7,7.5 H17 C21,7.5 23,18 19.5,18 C17.5,18 17,15 15.5,15 H8.5 C7,15 6.5,18 4.5,18 C1,18 3,7.5 7,7.5 M8,9.5 V13 M6.2,11.2 H9.8 M16,10.5 H16.4 M17,12.5 H17.4",
        ["speaker"] = "M6,2.5 H18 V21.5 H6 Z M12,11 A3.6,3.6 0 1 1 11.9,11 M12,5.5 A1.2,1.2 0 1 1 11.9,5.5",
        ["battery"] = "M3,8 H19 V16.5 H3 Z M21.5,11 V13.5 M6,10.5 V14", ["song"] = "M9,18 A3,2.4 0 1 1 8.9,16 V5 L19,3 V15.5 A3,2.4 0 1 1 18.9,14",
        ["eye"] = "M2.5,12 C7,4.5 17,4.5 21.5,12 C17,19.5 7,19.5 2.5,12 M12,9 A3,3 0 1 1 11.9,9 M4,20 L20,4",
        ["app"] = "M3.5,4.5 H20.5 V19.5 H3.5 Z M3.5,9 H20.5 M6.5,6.8 H7 M9.5,6.8 H10", ["quit"] = "M12,3 V11.5 M7.5,5.5 C0,10 4,21 12,21 C20,21 24,10 16.5,5.5",
        ["down"] = "M5,9 L12,16 L19,9", ["paste"] = "M12,3 V14 M7.5,10 L12,14.5 L16.5,10 M4,15 V20.5 H20 V15", ["bell"] = "M5,17 C7.5,14 6,4.5 12,4.5 C18,4.5 16.5,14 19,17 Z M10,20 C11,21.5 13,21.5 14,20 M12,4.5 V2.5",
        ["calculator"] = "M5,3 H19 V21 H5 Z M8,6 H16 V9.5 H8 Z M8.3,13 H9 M11.8,13 H12.5 M15.3,13 H16 M8.3,17 H9 M11.8,17 H12.5 M15.3,17 H16",
        ["history"] = "M4.5,6 V10.5 H9 M5,10 A8.3,8.3 0 1 1 4,13.5 M12.5,8.5 V13 L15.5,15",
        ["star"] = "M12,3 L14.7,9 L21,9.7 L16.2,14 L17.6,20.5 L12,17.2 L6.4,20.5 L7.8,14 L3,9.7 L9.3,9 Z",
        ["snip"] = "M4,9 V4 H9 M20,13.5 V20 H13.5 M4,14 V20 H9 M15,8 A2.6,2.6 0 1 1 14.9,8 M15.5,10 L13,15",
        ["tack"] = "M12,4 A5,4.4 0 1 1 11.9,4 M12,13 V20.5",
        ["pencil"] = "M4,20 L5,15.5 L16,4.5 L19.5,8 L8.5,19 Z M13.8,6.8 L17.2,10.2",
        ["eraser"] = "M4,15 L13,5.5 L20,12 L12.5,19.5 H8.5 Z M8.5,10.3 L15.5,16.8 M11,20 H20",
        ["left"] = "M15,5 L8,12 L15,19", ["right"] = "M9,5 L16,12 L9,19",
        ["erase"] = "M8,5.5 H21 V18.5 H8 L2.5,12 Z M11.5,9.3 L16.7,14.7 M16.7,9.3 L11.5,14.7",
        ["scan"] = "M4,8.5 V4 H8.5 M15.5,4 H20 V8.5 M20,15.5 V20 H15.5 M8.5,20 H4 V15.5 M8,9 H16 M12,9 V16.5",
        ["convert"] = "M4,8.5 H19 M14.5,4 L19.5,8.5 L14.5,12 M20,16 H5 M9.5,12 L4.5,16 L9.5,20.5",
        ["colours"] = "M13,7.5 L17,11.5 L8,20.5 L3.8,20.8 L4,16.5 Z M11.3,5.8 L18.7,13.2 M14.8,9 L18,5 C20.5,2.5 23,5.5 20.5,8 L16,11",
        ["back"] = "M20,20 H5.5 V5.5 M5.5,20 L18,7.5 M10.5,7 H18.3 V15",
    };
    static readonly Dictionary<(string, int), Geometry> _cache = [];
    public static Geometry Icon(string k, int seed)
    {
        if (_cache.TryGetValue((k, seed), out var g)) return g;
        return _cache[(k, seed)] = Rough(Geometry.Parse(Icons.TryGetValue(k, out var d) ? d : Icons["app"]), seed + k.Length * 13 + k[0], .42, 1.6, 5);
    }
    public static void DrawIcon(DrawingContext dc, string k, double size, Brush b, int seed, double weight = 1.7)
    {
        dc.PushTransform(new ScaleTransform(size / 24, size / 24));
        double u = 24 / size;
        dc.DrawGeometry(null, P(b, weight * u), Icon(k, seed));
        dc.PushOpacity(.45); dc.DrawGeometry(null, P(b, weight * .6 * u), Icon(k, seed + 50)); dc.Pop();
        dc.Pop();
    }
}

/// <summary>A hand-drawn icon. The drawing "boils" like pencil animation while the pointer is on it.</summary>
class IconBtn : FrameworkElement
{
    string _icon; bool _active; int _frame; DispatcherTimer _boil;
    public Brush Color = Ink.Chalk; public double Glyph = 24; public Action Click; public bool Ring;
    public string Icon { get => _icon; set { if (_icon != value) { _icon = value; InvalidateVisual(); } } }
    bool _white; public bool OnWhite { set { if (_white != value) { _white = value; InvalidateVisual(); } } }
    public bool Active { get => _active; set { if (_active != value) { _active = value; InvalidateVisual(); } } }
    public IconBtn(string icon, double box = 36, double glyph = 24, string tip = null, Action click = null)
    {
        _icon = icon; Width = Height = box; Glyph = glyph; Click = click;
        if (tip != null) { ToolTip = tip; System.Windows.Automation.AutomationProperties.SetName(this, tip); }
        if (click != null) Cursor = Cursors.Hand; else IsHitTestVisible = false;
        MouseLeftButtonDown += (_, e) => { if (Click != null) { e.Handled = true; CaptureMouse(); } };
        MouseLeftButtonUp += (_, e) => { if (IsMouseCaptured) { ReleaseMouseCapture(); e.Handled = true; if (IsMouseOver) Click?.Invoke(); } };
        MouseEnter += (_, _) => { _boil ??= new DispatcherTimer(TimeSpan.FromMilliseconds(120), DispatcherPriority.Render, (_, _) => { _frame = (_frame + 1) % 3; InvalidateVisual(); }, Dispatcher); _boil.Start(); InvalidateVisual(); };
        MouseLeave += (_, _) => { _boil?.Stop(); _frame = 0; InvalidateVisual(); };
        Unloaded += (_, _) => _boil?.Stop();
    }
    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        dc.DrawRectangle(Ink.Clear, null, new Rect(0, 0, w, h));
        if (Ring || _active && Ring) dc.DrawGeometry(null, Ink.P(Ink.Dim, 1.4), Ink.Rough(new EllipseGeometry(new Point(w / 2, h / 2), w / 2 - 2, h / 2 - 2), 4 + _frame, .9, 3, 12));
        dc.PushTransform(new TranslateTransform((w - Glyph) / 2, (h - Glyph) / 2));
        Ink.DrawIcon(dc, _icon, Glyph, Ink.On(_white, _active ? Ink.Amber : Color), _frame, Math.Max(1.4, Glyph / 13));
        dc.Pop();
    }
}

/// <summary>A wobbly outline around its child, usable as a button.</summary>
class RoughBox : Decorator
{
    public Brush Stroke = Ink.Dim, HoverFill = Ink.Faint, Fill; public int Seed = 1; public bool Dashed; Action _click;
    public Action Click { get => _click; set { _click = value; Cursor = value == null ? null : Cursors.Hand; } }
    public RoughBox()
    {
        MouseEnter += (_, _) => InvalidateVisual(); MouseLeave += (_, _) => InvalidateVisual();
        MouseLeftButtonDown += (_, e) => { if (Click != null) { e.Handled = true; CaptureMouse(); } };
        MouseLeftButtonUp += (_, e) => { if (IsMouseCaptured) { ReleaseMouseCapture(); e.Handled = true; if (IsMouseOver) Click?.Invoke(); } };
    }
    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight; if (w < 4 || h < 4) return;
        dc.DrawRoundedRectangle(Fill ?? (Click != null && IsMouseOver ? HoverFill : Ink.Clear), null, new Rect(2, 2, w - 4, h - 4), 7, 7);
        var p = Ink.P(Stroke, 1.5); if (Dashed) p.DashStyle = new DashStyle([4, 4], 0);
        dc.DrawGeometry(null, p, Ink.RoughRect(w, h, Seed));
    }
    public static RoughBox Button(string text, Action click, double w = double.NaN, int seed = 1, Brush ink = null) => new()
    {
        Seed = seed, Click = click, Width = w, Height = 36, Stroke = ink ?? Ink.Dim,
        Child = new TextBlock { Text = text, FontFamily = Ink.Hand, FontWeight = FontWeights.Bold, FontSize = 17, Foreground = ink ?? Ink.Chalk, Margin = new(14, 0, 14, 2), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center }
    };
}

/// <summary>A pencil line you drag. The filled part is scribbled; Level shows what is playing right now.</summary>
class PencilSlider : FrameworkElement
{
    double _v, _level; public Action<double> Changed; public int Seed = 1; bool _muted;
    public bool Dragging => IsMouseCaptured;
    public double Value { get => _v; set { value = Math.Clamp(value, 0, 1); if (Math.Abs(_v - value) > .001) { _v = value; InvalidateVisual(); } } }
    public double Level { get => _level; set { value = Math.Clamp(value, 0, 1); if (Math.Abs(_level - value) > .015) { _level = value; InvalidateVisual(); } } }
    public bool Muted { get => _muted; set { if (_muted != value) { _muted = value; InvalidateVisual(); } } }
    public PencilSlider()
    {
        Height = 26; Cursor = Cursors.Hand;
        MouseLeftButtonDown += (_, e) => { CaptureMouse(); At(e.GetPosition(this).X); e.Handled = true; };
        MouseMove += (_, e) => { if (IsMouseCaptured) At(e.GetPosition(this).X); };
        MouseLeftButtonUp += (_, e) => { ReleaseMouseCapture(); e.Handled = true; };
        MouseWheel += (_, e) => { Value += e.Delta > 0 ? .02 : -.02; Changed?.Invoke(_v); e.Handled = true; };
    }
    void At(double x) { Value = (x - 8) / Math.Max(1, ActualWidth - 16); Changed?.Invoke(_v); }
    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth - 16, y = ActualHeight / 2; if (w < 10) return;
        dc.DrawRectangle(Ink.Clear, null, new Rect(0, 0, ActualWidth, ActualHeight));
        dc.PushTransform(new TranslateTransform(8, y));
        dc.DrawGeometry(null, Ink.P(Ink.B(Ink.ChalkC, .3), 1.6), Ink.RoughLine(0, 0, w, 0, Seed));
        double x = w * _v;
        if (x > 2)
        {
            var b = _muted ? Ink.B(Ink.ChalkC, .3) : Ink.Chalk;
            dc.DrawGeometry(null, Ink.P(b, 2.2), Ink.RoughLine(0, -1.2, x, -1.2, Seed + 1));
            dc.DrawGeometry(null, Ink.P(b, 1.8), Ink.RoughLine(0, 1.2, x, 1, Seed + 2));
            if (_level > .01 && !_muted)
            {   // loudness, scribbled above and below the line
                var g = new StreamGeometry(); using (var c = g.Open())
                { c.BeginFigure(new(0, 0), false, false); double lx = x * Math.Min(1, _level); for (double i = 3; i < lx; i += 4) c.LineTo(new(i, ((int)(i / 4) % 2 == 0 ? -1 : 1) * (3 + 4 * _level)), true, true); }
                dc.DrawGeometry(null, Ink.P(Ink.Amber, 1.4), g);
            }
        }
        dc.DrawEllipse(Ink.B(Color.FromRgb(0x2A, 0x2B, 0x32)), null, new Point(x, 0), 7, 7);
        dc.DrawGeometry(null, Ink.P(_muted ? Ink.Dim : Ink.Chalk, 1.9), Ink.Rough(new EllipseGeometry(new Point(x, 0), 6.5, 6.5), Seed + 5, .7, 2, 6));
        dc.Pop();
    }
}

/// <summary>A box you tick with a pencil.</summary>
class Tick : StackPanel
{
    readonly Box _b = new(); public Action<bool> Changed;
    public bool On { get => _b.On; set { _b.On = value; _b.InvalidateVisual(); } }
    public Tick(string label, bool on, Action<bool> changed)
    {
        Orientation = Orientation.Horizontal; Height = 26; Background = Ink.Clear; Cursor = Cursors.Hand; Changed = changed; _b.On = on;
        Children.Add(_b); var t = Ink.T(label); t.Margin = new(10, 0, 0, 2); Children.Add(t);
        System.Windows.Automation.AutomationProperties.SetName(this, label);
        MouseLeftButtonDown += (_, e) => { On = !On; Changed?.Invoke(On); e.Handled = true; };
    }
    class Box : FrameworkElement
    {
        public bool On; public Box() { Width = Height = 22; }
        protected override void OnRender(DrawingContext dc)
        {
            dc.PushTransform(new TranslateTransform(1, 2)); dc.DrawGeometry(null, Ink.P(Ink.Dim, 1.5), Ink.RoughRect(19, 19, 3, 3, .8)); dc.Pop();
            if (On) { dc.PushTransform(new TranslateTransform(1, -3)); Ink.DrawIcon(dc, "check", 23, Ink.Amber, 2, 2.4); dc.Pop(); }
        }
    }
}

/// <summary>Scrolls in whole ruled lines, so writing always lands on the paper's lines.</summary>
class PaperScroll : ScrollViewer
{
    double _target; bool _run;
    static readonly LinearGradientBrush Fade = new([new(Colors.Black, 0), new(Colors.Black, .86), new(Color.FromArgb(40, 0, 0, 0), 1)], 90);
    public PaperScroll()
    {
        VerticalScrollBarVisibility = ScrollBarVisibility.Hidden; HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled; Focusable = false;
        ScrollChanged += (_, _) => OpacityMask = VerticalOffset < ScrollableHeight - 4 ? Fade : null;
    }
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        e.Handled = true;
        if (!_run) _target = VerticalOffset;
        _target = Math.Clamp(Math.Round((_target - Math.Sign(e.Delta) * Ink.Line * 2) / Ink.Line) * Ink.Line, 0, Math.Ceiling(ScrollableHeight / Ink.Line) * Ink.Line);
        if (!_run) { _run = true; CompositionTarget.Rendering += Step; }
    }
    void Step(object s, EventArgs e)
    {
        double d = _target - VerticalOffset;
        if (Math.Abs(d) < .6 || !IsVisible || (_target > ScrollableHeight && VerticalOffset >= ScrollableHeight - .5)) { ScrollToVerticalOffset(_target); _run = false; CompositionTarget.Rendering -= Step; }
        else ScrollToVerticalOffset(VerticalOffset + d * .28);
    }
    public void Top() { ScrollToTop(); _target = 0; }
}

/// <summary>Two ruled lines: a picture in the margin, a title, a small line below, and tools that show on hover.</summary>
class Row : Grid
{
    public readonly TextBlock Title, Sub; public readonly StackPanel Tools = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
    public bool KeepTools;
    public Row(FrameworkElement icon, string title, string sub, Action click = null)
    {
        Height = Ink.Line * 2; Background = Ink.Clear;
        ColumnDefinitions.Add(new() { Width = new(46) }); ColumnDefinitions.Add(new()); ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        if (icon != null) { icon.HorizontalAlignment = HorizontalAlignment.Left; icon.VerticalAlignment = VerticalAlignment.Center; Children.Add(icon); }
        Title = Ink.T(title, 18); Title.VerticalAlignment = VerticalAlignment.Bottom; Title.Margin = new(0, 0, 6, 26);
        Sub = Ink.T(sub, 14, Ink.Dim); Sub.VerticalAlignment = VerticalAlignment.Bottom; Sub.Margin = new(0, 0, 6, 3);
        SetColumn(Title, 1); SetColumn(Sub, 1); SetColumn(Tools, 2); Children.Add(Title); Children.Add(Sub); Children.Add(Tools);
        Tools.Visibility = Visibility.Collapsed;
        MouseEnter += (_, _) => { Background = Ink.B(Ink.ChalkC, .055); Tools.Visibility = Visibility.Visible; };
        MouseLeave += (_, _) => { Background = Ink.Clear; if (!KeepTools) Tools.Visibility = Visibility.Collapsed; };
        if (click != null) { Cursor = Cursors.Hand; MouseLeftButtonUp += (_, e) => { if (!e.Handled) click(); }; }
    }
    public Row Tool(string icon, string tip, Action a, bool active = false) { Tools.Children.Add(new IconBtn(icon, 32, 20, tip, a) { Active = active }); return this; }
    /// <summary>A thumbtack that is always there, for pictures.</summary>
    public Row Tack(Func<BitmapSource> picture) { ColumnDefinitions.Add(new() { Width = GridLength.Auto }); var t = new TackHandle(picture, Flash); SetColumn(t, 3); Children.Add(t); return this; }
    public Row Always() { KeepTools = true; Tools.Visibility = Visibility.Visible; return this; }
    public void Flash(string sub)
    {
        var old = Sub.Text; Title.Foreground = Ink.Amber; Sub.Text = sub; Sub.Foreground = Ink.Amber;
        App.After(1100, () => { Title.Foreground = Ink.Chalk; Sub.Foreground = Ink.Dim; if (Sub.Text == sub) Sub.Text = old; });
    }
    public static FrameworkElement Pic(ImageSource s, double size = 30) { var i = new Image { Source = s, Width = size, Height = size, Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); return i; }
}

abstract class Page : Grid
{
    public abstract string Heading { get; }
    public virtual void Shown() { }
    public virtual void Hidden() { }
    protected static FrameworkElement Empty(string icon, string text)
    {
        var t = Ink.T(text, 18, Ink.Dim); t.TextWrapping = TextWrapping.Wrap; t.TextAlignment = TextAlignment.Center; t.LineHeight = 26; t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; t.Margin = new(0, 18, 0, 0);          // 52 + 60 + 18 = five ruled lines
        return new StackPanel { Margin = new(30, 52, 30, 0), Children = { new IconBtn(icon, 60, 54) { Color = Ink.Dim }, t } };
    }
    protected static string Ago(DateTime t)
    {
        var d = DateTime.Now - t;
        return d.TotalSeconds < 50 ? "just now" : d.TotalMinutes < 60 ? $"{Math.Max(1, (int)d.TotalMinutes)} min ago" : d.TotalHours < 24 ? $"{(int)d.TotalHours} h ago" : d.TotalDays < 2 ? "yesterday" : $"{(int)d.TotalDays} days ago";
    }
}
