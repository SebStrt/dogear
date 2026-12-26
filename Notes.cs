using System.Windows.Interop;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
namespace Dogear;

sealed class NoteData
{
    public string Id { get; set; } = Guid.NewGuid().ToString("n");
    public string Text { get; set; } = "";
    public int Tint { get; set; }
    public int X { get; set; } public int Y { get; set; }
    public double W { get; set; } = 270; public double H { get; set; } = 26 * 10;
    public bool Filed { get; set; } public bool OnTop { get; set; } = true;
    public DateTime? Deleted { get; set; }
    public DateTime Edited { get; set; } = DateTime.Now;
    public bool Picture { get; set; }
    public List<double[]> Lines { get; set; } = [];                 // what was drawn on it, see Doodle
    public string Stack { get; set; } public int Nr { get; set; } public bool Under { get; set; }      // clipped together: which stack, which place in it, and whether another one lies in front
    [System.Text.Json.Serialization.JsonIgnore] public bool Blank => string.IsNullOrWhiteSpace(Text) && !Picture && Lines.Count == 0;
}

sealed partial class NotesService
{
    public readonly List<NoteData> All; readonly Dictionary<string, NoteWindow> _open = []; readonly DispatcherTimer _save;
    public event Action Changed;
    public readonly HashSet<string> Forgotten = [];     // dropped for good on purpose, so Notion shouldn't bring them back
    public NotesService()
    {
        All = Store.Load<List<NoteData>>("notes");
        foreach (var old in All.Where(n => n.Deleted < DateTime.Now.AddDays(-7)).ToList()) { All.Remove(old); Forgotten.Add(old.Id); try { File.Delete(PicFile(old)); } catch { } }
        foreach (var n in All) n.Lines ??= []; Tidy();
        _save = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) }; _save.Tick += (_, _) => Flush();
    }
    public static string PicFile(NoteData n) => System.IO.Path.Combine(Store.Sub("notes"), n.Id + ".img");
    public void Restore() { foreach (var n in All.Where(n => !n.Filed && n.Deleted == null && !n.Under).ToList()) Show(n, false); }
    public void Dirty() { _save.Stop(); _save.Start(); Changed?.Invoke(); }
    public void Flush() { _save.Stop(); Store.Save("notes", All); }

    public NoteWindow Show(NoteData n, bool pop)
    {
        if (_open.TryGetValue(n.Id, out var w)) { w.Activate(); return w; }
        if (n.Under) { if (Stack(n).FirstOrDefault(x => !x.Under) is { Filed: false } front) return Bring(front, n); n.Under = false; }
        return Open(n, null, pop);
    }
    int NextTint() => App.Set.WhitePaper ? NoteWindow.White : All.Count % NoteWindow.White;
    public void New(string text = "")
    {
        var (mon, s, _) = App.Corner.Where; int i = _open.Count % 5;
        var n = new NoteData { Text = text, Tint = NextTint(), X = mon.R - (int)((CornerWindow.S + 320 + i * 34) * s), Y = mon.B - (int)((470 + i * 34) * s) };
        All.Add(n); Show(n, true).Focus2(); Dirty();
    }
    /// <summary>Turns the torn-off flap into a note that hangs from the pointer.</summary>
    public NoteWindow Peel(double leg, double angle, Func<(int, int)> mouse)
    {
        var n = new NoteData { Tint = NextTint() }; All.Add(n);
        var w = new NoteWindow(n); _open[n.Id] = w; w.Closed += (_, _) => _open.Remove(n.Id);
        w.Torn(leg, angle, mouse); Dirty(); return w;
    }
    public void Reopen(NoteData n)
    {
        if (n.Stack != null && !n.Filed && n.Under) { Show(n, false); return; } if (!All.Contains(n)) { All.Add(n); Forgotten.Remove(n.Id); }      // an empty one was forgotten at once
        n.Filed = false; n.Deleted = null; var (mon, s, _) = App.Corner.Where;
        if (n.X <= 0 && n.Y <= 0 || App.Corner.NearCorner(n.X + (int)(n.W * s), n.Y + (int)(n.H * s))) { n.X = mon.R - (int)((CornerWindow.S + 320) * s); n.Y = mon.B - (int)(470 * s); }
        foreach (var x in Stack(n)) { x.Filed = false; x.Under = x != n; x.X = n.X; x.Y = n.Y; }
        Toy.Taken(n, () => Show(n, true)); Dirty();
    }
    /// <summary>A stack goes as a whole and comes back as a whole.</summary>
    public void FileAway(NoteData n) { foreach (var x in Stack(n)) { x.Filed = true; if (x.Blank) { Unclip(x); Forget(x); } } Dirty(); }
    void Forget(NoteData n) { All.Remove(n); Forgotten.Add(n.Id); }
    public NoteData FromNotion(string text, int tint) { var n = new NoteData { Text = text.Replace("\n", Environment.NewLine), Tint = tint, Filed = true }; All.Add(n); return n; }
    /// <summary>Shows a change that came from Notion in the open note.</summary>
    public void Refresh(NoteData n) { if (_open.TryGetValue(n.Id, out var w)) w.Refresh(); }
    public void Delete(NoteData n) { Folded(n); if (_open.TryGetValue(n.Id, out var w)) w.Vanish(); }
    /// <summary>Thrown away, but the window stays: it is just turning into a plane or a ball.</summary>
    public void Folded(NoteData n)
    {
        Unclip(n); if (n.Blank) Forget(n);
        else { n.Deleted = DateTime.Now; App.Undo.NoteDeleted(n); }
        Dirty();
    }
    public void Privacy() { foreach (var w in _open.Values) w.ApplyPrivacy(); foreach (var t in Toy.All) t.ApplyPrivacy(); }
    /// <summary>Folding switched on or off. What was folded is in Undo anyway.</summary>
    public void Tricks() { foreach (var w in _open.Values) w.Tricks(); if (!App.Set.Folding) foreach (var t in Toy.All.ToList()) t.Vanish(); }
}

sealed partial class NoteWindow : Window
{
    public static readonly Color[] Tints = [Color.FromRgb(0x29, 0x2A, 0x31), Color.FromRgb(0x22, 0x2E, 0x3C), Color.FromRgb(0x23, 0x33, 0x2C), Color.FromRgb(0x39, 0x28, 0x2C), Color.FromRgb(0x31, 0x29, 0x3D), Color.FromRgb(0x39, 0x30, 0x20), Color.FromRgb(0xF6, 0xF4, 0xEE)]; public const int White = 6;      // Notion only knows the first six; there white counts as grey
    static readonly Dictionary<(int, double), BitmapSource> Papers = [];
    const double M = 90;                         // room around the paper for swinging and the shadow
    public readonly NoteData D; nint _h; double _scale = 1;
    readonly Grid _outer = new(), _paper = new(); readonly Image _bg = new() { Stretch = Stretch.None, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    readonly TextBox _text; readonly Image _pic = new() { MaxHeight = 26 * 6, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left, Margin = new(36, 0, 12, 12) };
    readonly StackPanel _tools = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Opacity = 0 };
    readonly RotateTransform _rot = new(); readonly ScaleTransform _zoom = new(); readonly IconBtn _grip; IconBtn _pin; readonly Polygon _fold = new() { IsHitTestVisible = false };
    Func<(int, int)> _mouse; Point _gripPt; double _ang, _angV, _s = 1, _sV, _unfold = 1, _goalS = 1; Point _lastPos; double _vx; bool _tracking, _near, _leaving; TimeSpan _last; Point _pos;

    public NoteWindow(NoteData d)
    {
        D = d; Title = "Dogear note"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = null; ShowInTaskbar = false; ShowActivated = false; Topmost = d.OnTop;
        ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.Manual; Left = Top = 0; UseLayoutRounding = true;

        _text = new TextBox
        {
            Text = d.Text, AcceptsReturn = true, AcceptsTab = true, TextWrapping = TextWrapping.Wrap, Background = Brushes.Transparent, BorderThickness = new(0), Foreground = Ink.Chalk, CaretBrush = Ink.Amber,
            SelectionBrush = Ink.Amber, FontFamily = Ink.Hand, FontWeight = FontWeights.Bold, FontSize = 19, Margin = new(33, 34, 10, 4), Padding = new(0), VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, SpellCheck = { IsEnabled = false }
        };
        TextBlock.SetLineHeight(_text, 26); TextBlock.SetLineStackingStrategy(_text, LineStackingStrategy.BlockLineHeight);
        System.Windows.Automation.AutomationProperties.SetName(_text, "Note text");
        _text.TextChanged += (_, _) => { D.Text = _text.Text; D.Edited = DateTime.Now; App.Notes.Dirty(); };
        DataObject.AddPastingHandler(_text, (_, e) => { if (!e.DataObject.GetDataPresent(DataFormats.UnicodeText) && PastePicture()) e.CancelCommand(); });
        _text.PreviewKeyDown += (_, e) => { if (e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control && !SafeHasText() && PastePicture()) e.Handled = true; };

        var strip = new Grid { Height = 28, VerticalAlignment = VerticalAlignment.Top, Background = Ink.Clear, Cursor = Cursors.SizeAll };
        strip.Children.Add(_tools);
        var dot = new IconBtn("notes", 28, 17, "Next colour (one of them is white)", () => { D.Tint = (D.Tint + 1) % Tints.Length; Paint(); App.Notes.Dirty(); });
        _pin = new IconBtn("pin", 28, 17, "Keep on top", () => { D.OnTop = Topmost = !D.OnTop; _pin.Active = D.OnTop; App.Notes.Dirty(); }) { Active = d.OnTop };
        _tools.Children.Add(dot); _tools.Children.Add(_pin); _tools.Children.Add(new IconBtn("back", 28, 17, "Stick back into the corner", () => FileAway())); _tools.Children.Add(new IconBtn("trash", 28, 17, "Throw away (Undo brings it back)", () => App.Notes.Delete(D)));
        strip.MouseLeftButtonDown += (_, e) => { if (e.Handled) return; e.Handled = true; Mouse.Capture(strip); Carry(e.GetPosition(_paper)); };
        strip.MouseLeftButtonUp += (_, _) => { if (strip.IsMouseCaptured) strip.ReleaseMouseCapture(); };
        strip.LostMouseCapture += (_, _) => { if (_mouse != null) LetGo(); };

        var grip = new IconBtn("down", 22, 13) { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Color = Ink.Dim, IsHitTestVisible = true, Cursor = Cursors.SizeNWSE, RenderTransform = new RotateTransform(-45, 11, 11), Opacity = 0 };
        _grip = grip; Point st = default; Size sz = default;
        grip.PreviewMouseLeftButtonDown += (_, e) => { N.GetCursorPos(out var p); st = new(p.X, p.Y); sz = new(D.W, D.H); grip.CaptureMouse(); e.Handled = true; };
        grip.MouseMove += (_, _) => { if (!grip.IsMouseCaptured) return; N.GetCursorPos(out var p); D.W = Math.Clamp(sz.Width + (p.X - st.X) / _scale, 170, 620); D.H = Math.Clamp(Math.Round((sz.Height + (p.Y - st.Y) / _scale) / 26) * 26, 104, 26 * 29); Fit(); Move(); };
        grip.PreviewMouseLeftButtonUp += (_, e) => { if (grip.IsMouseCaptured) { grip.ReleaseMouseCapture(); App.Notes.Dirty(); e.Handled = true; } };

        var body = new Grid(); body.RowDefinitions.Add(new()); body.RowDefinitions.Add(new() { Height = GridLength.Auto }); Grid.SetRow(_pic, 1); body.Children.Add(_text); body.Children.Add(_pic);
        _paper.Children.Add(_bg); _paper.Children.Add(body); Handles(); _draw = new Doodle(D); _paper.Children.Add(_draw); _paper.Children.Add(strip); _paper.Children.Add(_top); _paper.Children.Add(grip); _paper.Children.Add(_fold);
        _paper.HorizontalAlignment = HorizontalAlignment.Left; _paper.VerticalAlignment = VerticalAlignment.Top; _paper.Margin = new(M, M, 0, 0);
        _paper.MouseEnter += (_, _) => Tools(1, grip); _paper.MouseLeave += (_, _) => Tools(0, grip);
        _outer.Children.Add(_paper); _outer.Effect = new DropShadowEffect { BlurRadius = 20, ShadowDepth = 5, Opacity = .5, Direction = 270 };
        _outer.RenderTransform = new TransformGroup { Children = { _zoom, _rot, _shift } }; Content = _outer; Extras(strip);

        _h = new WindowInteropHelper(this).EnsureHandle(); N.ExStyle(_h, 0x80, true); ApplyPrivacy();
        DpiChanged += (_, e) => { _scale = e.NewDpi.DpiScaleX; Paint(); Fit(); if (D.Stack != null) Stacked(); };
        if (D.Picture) ShowPicture();
    }
    static bool SafeHasText() { try { return Clipboard.ContainsText(); } catch { return false; } }
    void Tools(double to, UIElement grip) { if (_bend != Bend.None) return; var a = new DoubleAnimation(to, TimeSpan.FromMilliseconds(140)); _tools.BeginAnimation(OpacityProperty, a); grip.BeginAnimation(OpacityProperty, a); foreach (var k in _marks) k.BeginAnimation(OpacityProperty, a); }
    public void ApplyPrivacy() => N.SetWindowDisplayAffinity(_h, App.Set.Private && !App.Demo ? 0x11u : 0u);

    public void Refresh() { if (_text.Text != D.Text) { int at = _text.CaretIndex; _text.Text = D.Text; _text.CaretIndex = Math.Min(at, _text.Text.Length); } Paint(); }
    void Paint()
    {
        _bg.Source = Sheet_(D.Tint); Dress();
    }
    BitmapSource Sheet_(int tint) => Papers.TryGetValue((tint, _scale), out var b) ? b : Papers[(tint, _scale)] = Ink.Paper((int)(624 * _scale), (int)Math.Round(780 * _scale), _scale, Tints[tint % Tints.Length], true, 26, 624, 11);
    void Fit() { _paper.Width = D.W; _paper.Height = D.H; Width = D.W + 2 * M; Height = D.H + 2 * M; ClipPaper(); PileFit(); }
    void ClipPaper()
    {
        // Folded, the flap is the upper left half of the square; unfolding swings the other half out.
        double w = D.W, h = D.H, u = _unfold, bx = w / 2 + w / 2 * u, by = h / 2 + h / 2 * u;
        var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(new(0, 0), true, true); c.PolyLineTo([new(w, 0), new(bx, by), new(0, h)], false, false); } g.Freeze(); _paper.Clip = g;
        _fold.Visibility = u < 1 ? Visibility.Visible : Visibility.Collapsed;
        if (u < 1) { _fold.Points = [new(w, 0), new(bx, by), new(0, h)]; _fold.Fill = Ink.B(Colors.Black, .55 * (1 - u)); }
    }
    void Move() => N.SetWindowPos(_h, 0, (int)Math.Round(D.X - M * _scale), (int)Math.Round(D.Y - M * _scale), 0, 0, 0x1 | 0x4 | 0x10);

    void Begin(int x, int y) { _scale = N.ScaleAt(x, y); Paint(); Fit(); Move(); Show(); _scale = VisualTreeHelper.GetDpi(this).DpiScaleX; Paint(); Fit(); Move(); }

    public void Appear(bool pop)
    {
        var (mon, s, _) = App.Corner.Where;
        // If its monitor is gone, bring the note back to somewhere visible.
        var c = new N.POINT { X = D.X + 30, Y = D.Y + 14 }; if (N.MonitorFromPoint(c, 0) == 0) { D.X = mon.R - (int)(900 * s); D.Y = mon.B - (int)(500 * s); }
        if (pop) { _s = .25; _ang = -14; _unfold = 0; double k = N.ScaleAt(D.X, D.Y); _gripPt = Toy.At(D) is { } t ? new((Math.Clamp((t.X - D.X) / k, 0, D.W) - D.W / 3 * _s) / (1 - _s), (Math.Clamp((t.Y - D.Y) / k, 0, D.H) - D.H / 3 * _s) / (1 - _s)) : new(0, 0); Transform(); }      // unfolded, it grows out of the plane, ball or boat
        Begin(D.X, D.Y); if (pop) Track();
    }
    public void Focus2() { App.After(120, () => { Activate(); _text.Focus(); _text.CaretIndex = _text.Text.Length; }); }

    public void Torn(double leg, double angle, Func<(int, int)> mouse)
    {
        _mouse = mouse; _gripPt = new(5, 5); _s = leg / D.W; _ang = angle; _unfold = 0; _text.IsHitTestVisible = false;
        var (x, y) = mouse(); D.X = x; D.Y = y; _lastPos = new(x, y); Follow(); Begin(x, y); if (OnWhite) Bleach(); Transform(); N.Topmost(_h); Track();
    }
    void Carry(Point grip) { _to = null; if (_there is { } a) { _there = null; Dispatcher.BeginInvoke(a); } _mouse = () => { N.GetCursorPos(out var p); return (p.X, p.Y); }; _gripPt = grip; var (x, y) = _mouse(); _lastPos = new(x, y); Track(); }
    void Follow() { var (x, y) = _mouse(); D.X = (int)Math.Round(x - _gripPt.X * _scale); D.Y = (int)Math.Round(y - _gripPt.Y * _scale); }

    public void LetGo()
    {
        _mouse = null; _text.IsHitTestVisible = true;
        if (_near) { _near = false; App.Corner.Lift(false); FileAway(); return; }
        if (_over is { Quiet: true } o) { _over = null; App.Notes.Clip(D, o.D); return; } Aim(null);
        App.Notes.Dirty(); if (D.Blank) Focus2();
    }
    void FileAway() { if (_leaving) return; App.Notes.FileAway(D); Vanish(true); }
    public void Vanish(bool toCorner = false)
    {
        if (_leaving) return; _leaving = true; IsHitTestVisible = false;
        var ms = TimeSpan.FromMilliseconds(toCorner ? 300 : 220); var ease = new CubicEase { EasingMode = EasingMode.EaseIn };
        if (toCorner)
        {
            var (mon, _, _) = App.Corner.Where; App.Corner.Lift(true); int x0 = D.X, y0 = D.Y; var t0 = DateTime.Now; _gripPt = new(0, 0);
            var t = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(8) };
            t.Tick += (_, _) => { double p = Math.Min(1, (DateTime.Now - t0) / ms); p *= p; D.X = (int)(x0 + (mon.R - 30 - x0) * p); D.Y = (int)(y0 + (mon.B - 30 - y0) * p); Move(); if (p >= 1) { t.Stop(); App.Corner.Lift(false); D.X = x0; D.Y = y0; App.Notes.Dirty(); Close(); } }; t.Start();
        }
        _zoom.CenterX = _zoom.CenterY = M;
        _zoom.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(toCorner ? .12 : .7, ms) { EasingFunction = ease }); _zoom.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(toCorner ? .12 : .7, ms) { EasingFunction = ease });
        var f = new DoubleAnimation(toCorner ? .5 : 0, ms); if (!toCorner) f.Completed += (_, _) => Close(); _outer.BeginAnimation(OpacityProperty, f);
    }

    void Track() { if (_tracking) return; _tracking = true; _last = default; CompositionTarget.Rendering += Tick; }
    void Tick(object s, EventArgs e)
    {
        var rt = ((RenderingEventArgs)e).RenderingTime; if (rt == _last) return; double dt = _last == default ? .008 : Math.Min((rt - _last).TotalSeconds, .04); _last = rt;
        if (_leaving) { Stop(); return; }
        if (_bend != Bend.None) { if (!Folding(dt)) Stop(); return; }
        double goal = 0;
        if (_mouse != null)
        {
            Follow(); Move(); var (x, y) = _mouse(); double v = (x - _lastPos.X) / dt; _lastPos = new(x, y); _vx += (v - _vx) * Math.Min(1, dt * 14);
            goal = Math.Clamp(_vx * .011, -16, 16);                                  // it trails behind the hand
            bool near = App.Corner.NearCorner(x, y) && !App.Corner.IsOpen && _unfold >= 1; if (near != _near) { _near = near; App.Corner.Lift(near); } Aim(near || _unfold < 1 ? null : App.Notes.Target(this));
        }
        else Sliding(dt);
        double h = dt / 4; for (int i = 0; i < 4; i++) { _angV += ((goal - _ang) * 130 - _angV * 13) * h; _ang += _angV * h; _sV += ((_goalS - _s) * 170 - _sV * 21) * h; _s += _sV * h; }
        if (_unfold < 1) { _unfold = Math.Min(1, _unfold + dt / .34); ClipPaper(); }
        Transform();
        if (_mouse == null && _to == null && Math.Abs(_ang) < .05 && Math.Abs(_angV) < .4 && Math.Abs(_s - 1) < .002 && _unfold >= 1) { _ang = 0; _s = 1; _angV = _sV = 0; Transform(); Stop(); }
    }
    void Stop() { _tracking = false; CompositionTarget.Rendering -= Tick; }
    void Transform() { _zoom.CenterX = _rot.CenterX = M + _gripPt.X; _zoom.CenterY = _rot.CenterY = M + _gripPt.Y; _zoom.ScaleX = _zoom.ScaleY = _s; _rot.Angle = _ang; }

    bool PastePicture()
    {
        try
        {
            if (!Clipboard.ContainsImage()) return false;
            var img = new FormatConvertedBitmap(Clipboard.GetImage(), PixelFormats.Bgr32, null, 0); var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(img)); using var ms = new MemoryStream(); enc.Save(ms);
            File.WriteAllBytes(NotesService.PicFile(D), Store.Lock(ms.ToArray())); D.Picture = true; if (D.H < 26 * 13) { D.H = 26 * 13; Fit(); }
            ShowPicture(); App.Notes.Dirty(); return true;
        }
        catch (Exception e) { Log.Write("Paste picture: " + e.Message); return false; }
    }
    void ShowPicture() { try { _pic.Source = Clips.Decode(Store.Unlock(File.ReadAllBytes(NotesService.PicFile(D)))); } catch { D.Picture = false; } }
}
