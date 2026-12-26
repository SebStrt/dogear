using System.Windows.Interop;
namespace Dogear;

/// <summary>Pencil drawings on a note. A stroke is one list of numbers: pencil, then x, y, x, y…, measured from the paper's upper left corner.</summary>
sealed class Doodle : FrameworkElement
{
    public static readonly Color[] Pens = [Ink.ChalkC, Ink.AmberC, Ink.RedC, Color.FromRgb(0x86, 0xB4, 0xE6)]; static readonly Color[] OnWhite = [Color.FromRgb(0x2C, 0x2E, 0x38), Color.FromRgb(0xDB, 0x92, 0x14), Color.FromRgb(0xD2, 0x43, 0x3E), Color.FromRgb(0x36, 0x78, 0xC4)];
    /// <summary>A pencil is 0 to 3 for the ready ones, which suit themselves to the paper, or this bit plus a colour.</summary>
    const int Own = 1 << 24; public static int Custom(Color c) => Own | c.R << 16 | c.G << 8 | c.B; public static Color Of(int pen, bool white) => (pen & Own) != 0 ? Color.FromRgb((byte)(pen >> 16), (byte)(pen >> 8), (byte)pen) : (white ? OnWhite : Pens)[Math.Clamp(pen, 0, Pens.Length - 1)];
    bool White => D.Tint % NoteWindow.Tints.Length == NoteWindow.White;
    readonly NoteData D; bool _on, _rub; List<Point> _now; Point _last; readonly Dictionary<double[], (Geometry, Geometry)> _cache = []; readonly List<(bool Added, double[] S, int At)> _done = []; public int Pen; public bool Eraser;
    public Doodle(NoteData d) { D = d; IsHitTestVisible = false; Cursor = Cursors.Pen; }
    public bool On { get => _on; set { _on = IsHitTestVisible = value; if (!value) End(); InvalidateVisual(); } }
    public void Pick(int pen, bool eraser) { Pen = pen; Eraser = eraser; Cursor = eraser ? Cursors.Cross : Cursors.Pen; }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { e.Handled = true; CaptureMouse(); var p = e.GetPosition(this); if (Eraser) { _rub = true; Rub(p); } else Start(p); }
    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e) { e.Handled = true; End(); CaptureMouse(); _rub = true; Rub(e.GetPosition(this)); }
    protected override void OnMouseMove(MouseEventArgs e) { if (!IsMouseCaptured) return; var p = e.GetPosition(this); if (_rub) Rub(p); else if (_now != null) Go(p, Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { e.Handled = true; ReleaseMouseCapture(); } protected override void OnMouseRightButtonUp(MouseButtonEventArgs e) { e.Handled = true; ReleaseMouseCapture(); }
    protected override void OnLostMouseCapture(MouseEventArgs e) => End();

    public void Start(Point p) { End(); _now = [p]; _last = p; InvalidateVisual(); }
    /// <summary>With Shift the line stays straight.</summary>
    public void Go(Point p, bool straight = false) { if (_now == null) return; if (straight) { _now = [_now[0], p]; _last = p; InvalidateVisual(); return; } if ((p - _last).Length < 1.6) return; _now.Add(p); _last = p; InvalidateVisual(); }
    public void End()
    {
        _rub = false; if (_now == null) return; var s = new double[1 + _now.Count * 2]; s[0] = Pen; for (int i = 0; i < _now.Count; i++) { s[1 + i * 2] = Math.Round(_now[i].X, 1); s[2 + i * 2] = Math.Round(_now[i].Y, 1); }
        _now = null; D.Lines.Add(s); _done.Add((true, s, D.Lines.Count - 1)); InvalidateVisual(); App.Notes.Dirty();
    }
    public void Rub(Point p)
    {
        for (int i = D.Lines.Count - 1; i >= 0; i--) { var s = D.Lines[i]; bool hit = false; for (int j = 1; j + 1 < s.Length && !hit; j += 2) { var a = new Point(s[j], s[j + 1]); var b = j + 3 < s.Length ? new Point(s[j + 2], s[j + 3]) : a; var d = b - a; double t = d.LengthSquared < .01 ? 0 : Math.Clamp((p - a) * d / d.LengthSquared, 0, 1); hit = (p - (a + d * t)).Length < 7; } if (hit) { D.Lines.RemoveAt(i); _done.Add((false, s, i)); InvalidateVisual(); App.Notes.Dirty(); } }
    }
    public void Undo() { if (_done.Count == 0) { if (D.Lines.Count == 0) return; D.Lines.RemoveAt(D.Lines.Count - 1); } else { var (added, s, at) = _done[^1]; _done.RemoveAt(_done.Count - 1); if (added) D.Lines.Remove(s); else D.Lines.Insert(Math.Min(at, D.Lines.Count), s); } InvalidateVisual(); App.Notes.Dirty(); }

    /// <summary>Through the middles between the points, so a quick hand still gives round lines.</summary>
    static Geometry Smooth(IReadOnlyList<Point> p)
    {
        var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(p[0], true, false); /* flattening skips figures that aren't filled */ if (p.Count == 1) c.LineTo(p[0] + new System.Windows.Vector(.6, .6), true, true); else if (p.Count == 2) c.LineTo(p[1], true, true); else { for (int i = 1; i < p.Count - 1; i++) c.QuadraticBezierTo(p[i], p[i] + (p[i + 1] - p[i]) / 2, true, true); c.LineTo(p[^1], true, true); } } g.Freeze(); return g;
    }
    protected override void OnRender(DrawingContext dc)
    {
        if (_on) dc.DrawRectangle(Ink.Clear, null, new Rect(0, 0, ActualWidth, ActualHeight));
        foreach (var s in D.Lines)
        {
            if (s.Length < 3) continue; if (!_cache.TryGetValue(s, out var g)) { var p = new List<Point>(); for (int i = 1; i + 1 < s.Length; i += 2) p.Add(new(s[i], s[i + 1])); var a = Smooth(p); int seed = (int)(s[1] * 7 + s[2] * 3) & 0xFFFF; _cache[s] = g = p.Count < 2 ? (a, a) : (Ink.Rough(a, seed, .4, 2, 7), Ink.Rough(a, seed + 50, .7, 2, 9)); }
            var c = Ink.B(Of((int)s[0], White)); dc.DrawGeometry(null, Ink.P(c, 2), g.Item1); dc.PushOpacity(.45); dc.DrawGeometry(null, Ink.P(c, 1.2), g.Item2); dc.Pop();
        }
        if (_now != null) dc.DrawGeometry(null, Ink.P(Ink.B(Of(Pen, White)), 2), Smooth(_now));
    }
}

/// <summary>A pencil to choose: a small blob of its colour.</summary>
sealed class PenDot : FrameworkElement
{
    readonly int _pen; bool _sel, _white; public bool OnWhite { set { _white = value; InvalidateVisual(); } } public bool Sel { get => _sel; set { _sel = value; InvalidateVisual(); } }
    public PenDot(int pen, string name, Action click) { _pen = pen; Width = 19; Height = 28; Cursor = Cursors.Hand; ToolTip = name; System.Windows.Automation.AutomationProperties.SetName(this, name); MouseLeftButtonDown += (_, e) => { e.Handled = true; click(); }; }
    protected override void OnRender(DrawingContext dc) { dc.DrawRectangle(Ink.Clear, null, new Rect(0, 0, Width, Height)); var _c = Doodle.Of(_pen, _white); var o = new Point(9.5, 14); dc.DrawEllipse(Ink.B(_c), null, o, 5.2, 4.8); if (_sel) dc.DrawGeometry(null, Ink.P(Ink.B(_c), 1.4), Ink.Rough(new EllipseGeometry(o, 8.5, 8.5), 4, .6, 3, 9)); }
}

/// <summary>The paper clip that holds a stack together.</summary>
sealed class PaperClip : FrameworkElement
{
    static readonly Geometry G = Geometry.Parse("M9,15 V35 C9,42 18,42 18,35 V9 C18,-1 4,-1 4,9 V37 C4,50 23,50 23,37 V14"); public bool Ghost;
    public PaperClip() { Width = 27; Height = 50; Cursor = Cursors.Hand; ToolTip = "Pull the clip off: the notes come apart"; System.Windows.Automation.AutomationProperties.SetName(this, "Pull the clip off"); MouseEnter += (_, _) => InvalidateVisual(); MouseLeave += (_, _) => InvalidateVisual(); }
    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Ink.Clear, null, new Rect(2, 2, 23, 46)); if (Ghost) { dc.DrawGeometry(null, Ink.P(Ink.Amber, 2), G); return; } dc.PushTransform(new TranslateTransform(1.2, 1.6)); dc.DrawGeometry(null, Ink.P(Ink.B(Colors.Black, .4), 2.6), G); dc.Pop();
        dc.DrawGeometry(null, Ink.P(Ink.B(IsMouseOver ? Color.FromRgb(0xD9, 0xA6, 0x4A) : Color.FromRgb(0x8E, 0x95, 0xA3)), 2.8), G); dc.PushTransform(new TranslateTransform(-.5, -.5)); dc.DrawGeometry(null, Ink.P(Ink.B(Colors.White, .55), .9), G); dc.Pop();
    }
}

/// <summary>Stacks: notes held together by a clip. One lies in front and has a window; the others only show their edges.</summary>
sealed partial class NotesService
{
    public List<NoteData> Stack(NoteData n) => n.Stack == null ? [n] : All.Where(x => x.Stack == n.Stack && x.Deleted == null).OrderBy(x => x.Nr).ToList();
    void Tidy()
    {
        foreach (var n in All.Where(n => n.Stack == null || n.Deleted != null)) { n.Stack = null; n.Under = false; }
        foreach (var g in All.Where(n => n.Stack != null).GroupBy(n => n.Stack).ToList()) { var front = g.FirstOrDefault(n => !n.Under) ?? g.First(); bool one = g.Count() == 1; foreach (var n in g) { n.Under = n != front; if (one) n.Stack = null; } }
    }
    NoteWindow Open(NoteData n, NoteWindow above = null, bool pop = false)
    {
        var w = new NoteWindow(n); _open[n.Id] = w; w.Closed += (_, _) => { if (_open.TryGetValue(n.Id, out var o) && o == w) _open.Remove(n.Id); }; w.Appear(pop); if (above != null) w.Behind(above); return w;
    }
    /// <summary>The note this one would be clipped to if it were let go now: more than half of the smaller one is covered.</summary>
    public NoteWindow Target(NoteWindow me)
    {
        NoteWindow best = null; double most = .55; var a = me.Box; foreach (var w in _open.Values) { if (w == me || !w.Quiet) continue; var b = w.Box; var i = Rect.Intersect(a, b); if (i.IsEmpty) continue; double part = i.Width * i.Height / Math.Min(a.Width * a.Height, b.Width * b.Height); if (part > most) { most = part; best = w; } } return best;
    }
    /// <summary>Puts a (with everything under it) on top of b.</summary>
    public void Clip(NoteData a, NoteData b)
    {
        if (a == b || a.Stack != null && a.Stack == b.Stack) return; List<NoteData> l = [.. Stack(a), .. Stack(b)]; var id = Guid.NewGuid().ToString("n"); for (int i = 0; i < l.Count; i++) { l[i].Stack = id; l[i].Nr = i; l[i].Under = l[i] != a; l[i].OnTop = b.OnTop; }
        var wa = _open.GetValueOrDefault(a.Id); var wb = _open.GetValueOrDefault(b.Id); if (wb != null) { _open.Remove(b.Id); if (wa != null) wa.Slide(b.X, b.Y, wb.Leave); else wb.Leave(); } wa?.Stacked(); Dirty();
    }
    public void Flip(NoteData front, int way) { var l = Stack(front); if (l.Count > 1) Bring(front, l[((l.IndexOf(front) + way) % l.Count + l.Count) % l.Count], way); }
    NoteWindow Bring(NoteData front, NoteData to, int way = 1)
    {
        var old = _open.GetValueOrDefault(front.Id); bool typing = old?.IsActive == true; to.X = front.X; to.Y = front.Y; to.OnTop = front.OnTop; to.Under = false; front.Under = true; _open.Remove(front.Id); var w = Open(to, old); if (typing) w.Activate(); old?.Aside(way); Dirty(); return w;
    }
    /// <summary>Takes one note out of its stack. If it was in front, the next one moves up.</summary>
    void Unclip(NoteData n)
    {
        if (n.Stack == null) return; var l = Stack(n); int i = l.IndexOf(n); bool front = !n.Under, filed = n.Filed; l.Remove(n); n.Stack = null; n.Under = false; if (l.Count == 0) return;
        var next = front ? l[i % l.Count] : l.FirstOrDefault(x => !x.Under) ?? l[0]; foreach (var x in l) { x.Under = x != next; if (l.Count == 1) x.Stack = null; } if (filed) return; if (!front) { _open.GetValueOrDefault(next.Id)?.Stacked(); return; }
        next.X = n.X; next.Y = n.Y; next.OnTop = n.OnTop; var above = _open.GetValueOrDefault(n.Id); above?.Stacked(); Application.Current.Dispatcher.BeginInvoke(() => { if (!next.Filed && next.Deleted == null && !next.Under && !_open.ContainsKey(next.Id)) Open(next, above); });      // never while drawing
    }
    public void TakeOff(NoteData n) { if (n.Stack == null) return; Unclip(n); var (dx, dy) = Way(n); _open.GetValueOrDefault(n.Id)?.Slide(n.X + dx, n.Y + dy, null); Dirty(); }
    public void Apart(NoteData n)
    {
        var l = Stack(n); if (l.Count < 2) return; var (dx, dy) = Way(n); int i = 0; foreach (var x in l) { x.Stack = null; x.Under = false; } _open.GetValueOrDefault(n.Id)?.Stacked(); var above = _open.GetValueOrDefault(n.Id);
        foreach (var x in l.Where(x => x != n)) { i++; x.X = n.X; x.Y = n.Y; x.OnTop = n.OnTop; Open(x, above).Slide(n.X + dx * i, n.Y + dy * i, null); } Dirty();
    }
    /// <summary>Towards the middle of the monitor, so nothing ends up outside.</summary>
    static (int, int) Way(NoteData n) { double s = N.ScaleAt(n.X + 30, n.Y + 14); var m = N.MonitorAt(n.X + 30, n.Y + 14); return ((int)((n.X + n.W * s / 2 < (m.L + m.R) / 2.0 ? 44 : -44) * s), (int)((n.Y + n.H * s / 2 < (m.T + m.B) / 2.0 ? 40 : -40) * s)); }
}

sealed partial class NoteWindow
{
    Doodle _draw; StackPanel _pens; IconBtn _off, _rubber; PenDot[] _dots; PenRing _ring; PenPicker _wheel; readonly PaperClip _clip = new() { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new(M + 9, M - 13, 0, 0), Visibility = Visibility.Collapsed };
    readonly StackPanel _flick = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new(0, 0, 24, 1), Height = 24, Visibility = Visibility.Collapsed, Background = Ink.Clear }; readonly TextBlock _count = Ink.T("", 14, Ink.Dim);
    readonly Grid _pile = new() { IsHitTestVisible = false }; readonly TranslateTransform _shift = new(); NoteWindow _over; (int X, int Y)? _to; double _tx, _ty; Action _there; static int _flicked;
    public Rect Box => new(D.X, D.Y, D.W * _scale, D.H * _scale); public bool Quiet => !_leaving && _bend == Bend.None && _mouse == null && _to == null; public bool Drawing => _draw.On; public Doodle Pencil => _draw;

    /// <summary>Everything for drawing and stacks. Called once, after the paper has its other parts.</summary>
    void Extras(Grid strip)
    {
        _pens = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Visibility = Visibility.Collapsed, Background = Ink.Clear, Cursor = Cursors.Arrow };
        _dots = Doodle.Pens.Select((_, i) => new PenDot(i, new[] { "Pencil", "Amber", "Red", "Blue" }[i], () => Pick(i, false))).ToArray(); foreach (var d in _dots) _pens.Children.Add(d);
        _ring = new PenRing(() => { if (_wheel?.IsOpen == true || Environment.TickCount - _shut < 200) return; if (_wheel == null) { _wheel = new PenPicker(_ring, (c, _) => { App.Set.Pen = Colours.Hex(c); Pick(Doodle.Custom(c), false); }); _wheel.Closed += (_, _) => { _shut = Environment.TickCount; App.Set.Save(); }; } var mine = Colours.Of(App.Set.Pen); Pick(Doodle.Custom(mine), false); _wheel.Open(mine); }); _pens.Children.Add(_ring);
        _rubber = new IconBtn("eraser", 24, 17, "Eraser (or the right mouse button)", () => Pick(_draw.Pen, true)) { Height = 28 }; _pens.Children.Add(_rubber); _pens.Children.Add(new IconBtn("undo", 24, 16, "Take back (Ctrl+Z)", () => _draw.Undo()) { Height = 28 }); _pens.Children.Add(new IconBtn("check", 24, 17, "Done drawing (Esc)", () => Draw(false)) { Height = 28, Color = Ink.Amber }); strip.Children.Add(_pens); Pick(0, false);
        _off = new IconBtn("clip", 28, 17, "Take this note off the stack", () => App.Notes.TakeOff(D)) { Visibility = Visibility.Collapsed }; _tools.Children.Insert(3, _off); _tools.Children.Insert(2, new IconBtn("pencil", 28, 17, "Draw on it", () => Draw(true)));
        _count.VerticalAlignment = VerticalAlignment.Center; _flick.Children.Add(new IconBtn("left", 24, 13, "The one before (or turn the mouse wheel)", () => App.Notes.Flip(D, -1))); _flick.Children.Add(_count); _flick.Children.Add(new IconBtn("right", 24, 13, "The next one (or turn the mouse wheel)", () => App.Notes.Flip(D, 1))); _paper.Children.Insert(_paper.Children.IndexOf(strip), _flick);
        _outer.Children.Add(_pile); Panel.SetZIndex(_pile, -1); _outer.Children.Add(_clip); _clip.MouseLeftButtonDown += (_, e) => e.Handled = true; _clip.MouseLeftButtonUp += (_, e) => { e.Handled = true; if (!_clip.Ghost) App.Notes.Apart(D); };
        _paper.PreviewMouseWheel += (_, e) => { if (D.Stack == null || _bend != Bend.None || _leaving || _draw.On) return; var sv = (_text.Template?.FindName("PART_ContentHost", _text) as ScrollViewer); if (sv != null && sv.ScrollableHeight > 1 && _text.IsMouseOver) return; e.Handled = true; if (Environment.TickCount - _flicked < 130) return; _flicked = Environment.TickCount; App.Notes.Flip(D, e.Delta < 0 ? 1 : -1); };
        PreviewKeyDown += (_, e) => { if (!_draw.On) return; if (e.Key == Key.Escape) { if (_wheel?.IsOpen == true) _wheel.IsOpen = false; else Draw(false); e.Handled = true; } else if (e.Key == Key.Z && Keyboard.Modifiers == ModifierKeys.Control) { _draw.Undo(); e.Handled = true; } }; Stacked();
    }
    void Pick(int pen, bool rub) { _draw.Pick(pen, rub); for (int i = 0; i < _dots.Length; i++) _dots[i].Sel = !rub && i == pen; _ring.Mine = Colours.Of(App.Set.Pen); _ring.Sel = !rub && pen >= _dots.Length; _rubber.Active = rub; }
    int _shut = -1000; public PenPicker Wheel => _wheel; public bool OnWhite => D.Tint % Tints.Length == White;
    /// <summary>Everything written or drawn on the paper in ink that shows on it.</summary>
    void Dress()
    {
        bool w = OnWhite; _text.Foreground = _count.Foreground = Ink.On(w, Ink.Chalk); _count.Foreground = Ink.On(w, Ink.Dim); _text.CaretBrush = Ink.On(w, Ink.Amber); foreach (var d in _dots) d.OnWhite = w; _draw.InvalidateVisual();
        void Walk(DependencyObject o) { foreach (var c in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>()) { if (c is IconBtn b) b.OnWhite = w; else Walk(c); } } Walk(_paper);
    }
    /// <summary>The corner is dark, so a white note torn off it brightens up on the way.</summary>
    void Bleach() { var i = new Image { Source = Sheet_(0), Stretch = Stretch.None, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false }; _paper.Children.Insert(1, i); var f = new DoubleAnimation(0, TimeSpan.FromMilliseconds(420)); f.Completed += (_, _) => _paper.Children.Remove(i); i.BeginAnimation(OpacityProperty, f); }
    public void Tricks() { foreach (var z in _zones.Concat(_marks)) z.Visibility = App.Set.Folding ? Visibility.Visible : Visibility.Collapsed; }
    public void Draw(bool on) { if (_leaving || _bend != Bend.None) return; _draw.On = on; if (!on && _wheel != null) _wheel.IsOpen = false; if (on) Pick(_draw.Pen, false); _tools.Visibility = on ? Visibility.Collapsed : Visibility.Visible; _pens.Visibility = on ? Visibility.Visible : Visibility.Collapsed; _text.Focusable = !on; if (on) { Activate(); Focusable = true; FocusVisualStyle = null; Focus(); } else Tools(_paper.IsMouseOver ? 1 : 0, _grip); }

    /// <summary>Shows clip, count and the edges of the notes below, as far as there are any.</summary>
    public void Stacked()
    {
        var l = App.Notes?.Stack(D) ?? [D]; bool many = l.Count > 1; Visibility v = many ? Visibility.Visible : Visibility.Collapsed; _clip.Ghost = false; _clip.InvalidateVisual(); _clip.Visibility = _flick.Visibility = _off.Visibility = v; _count.Text = $"{l.IndexOf(D) + 1} of {l.Count}"; _text.Margin = new(33, 34, 10, many ? 26 : 4); _pile.Children.Clear(); if (Topmost != D.OnTop) { Topmost = D.OnTop; _pin.Active = D.OnTop; } if (!many) return; int at = l.IndexOf(D);
        for (int i = Math.Min(2, l.Count - 1); i >= 1; i--) { var n = l[(at + i) % l.Count]; _pile.Children.Add(new Border { Background = new ImageBrush(Sheet_(n.Tint)) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top }, BorderBrush = n.Tint % Tints.Length == White ? Ink.B(Colors.Black, .22) : Ink.B(Ink.ChalkC, .13), BorderThickness = new(1), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new(M + i * 4, M + i * 4, 0, 0), RenderTransform = new RotateTransform(i == 1 ? 1.1 : -.8, 20, 0) }); } PileFit();
    }
    void PileFit() { foreach (Border b in _pile.Children) { b.Width = D.W; b.Height = D.H; } }
    void Aim(NoteWindow over) { if (_over == over) return; _over = over; _clip.Ghost = over != null; _clip.Visibility = over != null || D.Stack != null ? Visibility.Visible : Visibility.Collapsed; _clip.InvalidateVisual(); }
    public void Slide(int x, int y, Action there) { _to = (x, y); _tx = D.X; _ty = D.Y; _there = there; if (D.OnTop) N.Topmost(_h); Track(); }
    void Sliding(double dt) { if (_to is not { } q) return; double k = 1 - Math.Exp(-17 * dt); _tx += (q.X - _tx) * k; _ty += (q.Y - _ty) * k; if (Math.Abs(q.X - _tx) + Math.Abs(q.Y - _ty) < 1.2) { (D.X, D.Y) = q; _to = null; var a = _there; _there = null; Dispatcher.BeginInvoke(() => { a?.Invoke(); App.Notes.Dirty(); }); } else { D.X = (int)Math.Round(_tx); D.Y = (int)Math.Round(_ty); } Move(); }
    public void Behind(NoteWindow w) { if (w._h != 0 && w.IsVisible) N.SetWindowPos(_h, w._h, 0, 0, 0, 0, 0x1 | 0x2 | 0x10); }
    /// <summary>Gone at once: something else already lies in its place.</summary>
    public void Leave() { if (_leaving) return; _leaving = true; IsHitTestVisible = false; Close(); }
    /// <summary>Flicked away to the side.</summary>
    public void Aside(int way)
    {
        if (_leaving) return; _leaving = true; IsHitTestVisible = false; _pile.Visibility = _clip.Visibility = Visibility.Collapsed; var ms = TimeSpan.FromMilliseconds(190); _rot.CenterX = M + D.W / 2; _rot.CenterY = M + D.H; var f = new DoubleAnimation(0, ms) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } }; f.Completed += (_, _) => Close();
        _shift.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(80 * way, ms)); _rot.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(9 * way, ms)); _outer.BeginAnimation(OpacityProperty, f);
    }
}
