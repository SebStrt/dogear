using System.Windows.Interop;
using System.Windows.Media.Effects;
namespace Dogear;

sealed class TackData
{
    public string Id { get; set; } = Guid.NewGuid().ToString("n");
    public int X { get; set; } public int Y { get; set; }          // upper left corner of the picture, in screen pixels
    public double W { get; set; } public double H { get; set; }
    public bool Piece { get; set; }                                 // cut from the screen: hardly any border, so it sits exactly where it was
}

/// <summary>Pictures held on the desktop by a thumbtack, always on top. Each has its own encrypted copy; the original in the clipboard or on the shelf stays where it is.</summary>
sealed class TackService
{
    public readonly List<TackData> All; readonly Dictionary<string, TackWindow> _open = [];
    public TackService()
    {
        All = Store.Load<List<TackData>>("tacks"); if (All.Count == 0 && File.Exists(Path.Combine(Store.Dir, "tacks.dat.bad"))) return;
        foreach (var f in Directory.GetFiles(Store.Sub("tacks"), "*.img")) if (All.All(t => File_(t) != f)) try { File.Delete(f); } catch { }      // tack pulled out; Undo only remembers it until Dogear quits
    }
    static string File_(TackData t) => Path.Combine(Store.Sub("tacks"), t.Id + ".img");
    public void Save() => Store.Save("tacks", All);
    public void Restore() { foreach (var t in All.ToList()) Show(t); }
    TackWindow Show(TackData t, BitmapSource b = null)
    {
        if (_open.TryGetValue(t.Id, out var w)) return w; try { b ??= Clips.Decode(Store.Unlock(File.ReadAllBytes(File_(t)))); } catch (Exception e) { Log.Write("Tack: " + e.Message); return null; }
        w = new TackWindow(t, b); _open[t.Id] = w; w.Closed += (_, _) => { if (_open.TryGetValue(t.Id, out var o) && o == w) _open.Remove(t.Id); }; w.Appear(); return w;
    }
    /// <summary>x, y is where the tack goes in, or for a piece of the screen its upper left corner.</summary>
    public TackWindow Add(BitmapSource b, int x, int y, bool piece = false)
    {
        double s = N.ScaleAt(x, y), w = b.PixelWidth / s, h = b.PixelHeight / s; if (!piece) { double k = Math.Min(1, Math.Min(380 / w, 340 / h)); if (Math.Max(w, h) * k < 90) k = 90 / Math.Max(w, h); w *= k; h *= k; }
        var t = new TackData { W = w, H = h, X = piece ? x : x - (int)(w * s / 2), Y = piece ? y : y - (int)(6 * s), Piece = piece }; bool clear = b.Format == PixelFormats.Bgra32 || b.Format == PixelFormats.Pbgra32; if (!b.IsFrozen) b.Freeze();
        BitmapEncoder e = !clear && (long)b.PixelWidth * b.PixelHeight > 1_500_000 ? new JpegBitmapEncoder { QualityLevel = 93 } : new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using var m = new MemoryStream(); e.Save(m); File.WriteAllBytes(File_(t), Store.Lock(m.ToArray()));
        All.Add(t); Save(); return Show(t, b);
    }
    public void Drop(TackData t)
    {
        if (!All.Remove(t)) return; Save(); App.Undo.Dropped(t); if (_open.Remove(t.Id, out var w)) w.Fall();
    }
    /// <summary>Let go while still over the page: nothing was pinned.</summary>
    public void Cancel(TackData t) { if (!All.Remove(t)) return; Save(); try { File.Delete(File_(t)); } catch { } if (_open.Remove(t.Id, out var w)) w.Fall(); }
    public void Back(TackData t) { if (!All.Contains(t)) { All.Add(t); Save(); } Show(t); }
    public void Privacy() { foreach (var w in _open.Values) w.ApplyPrivacy(); }

    // ───── where pictures come from ─────
    public static bool IsPicture(string p) => Path.GetExtension(p).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".bmp" or ".gif" or ".tif" or ".tiff" or ".webp" or ".heic" or ".avif" or ".ico" && File.Exists(p);
    /// <summary>A picture file, the right way up and not needlessly large. Null if Windows can't read it.</summary>
    public static BitmapSource Load(string path)
    {
        try
        {
            using var s = File.OpenRead(path); var f = BitmapDecoder.Create(s, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad).Frames.OrderByDescending(x => x.PixelWidth).First(); int turn = 0;
            try { turn = (f.Metadata as BitmapMetadata)?.GetQuery("System.Photo.Orientation") is ushort o ? o switch { 3 => 180, 6 => 90, 8 => 270, _ => 0 } : 0; } catch { }
            return Fit(f, turn);
        }
        catch (Exception e) { Log.Write("Picture: " + e.Message); return null; }
    }
    public static BitmapSource Fit(BitmapSource b, int turn = 0)
    {
        double k = Math.Min(1, 2400.0 / Math.Max(b.PixelWidth, b.PixelHeight)); if (k < 1 || turn != 0) b = new TransformedBitmap(b, new TransformGroup { Children = { new ScaleTransform(k, k), new RotateTransform(turn) } });
        b = new FormatConvertedBitmap(b, b.Format.Masks.Count > 3 || b.Format == PixelFormats.Bgra32 || b.Format == PixelFormats.Pbgra32 || b.Format == PixelFormats.Indexed8 ? PixelFormats.Bgra32 : PixelFormats.Bgr32, null, 0); b = new CachedBitmap(b, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); b.Freeze(); return b;
    }
}

/// <summary>The thumbtack itself, seen from the front.</summary>
sealed class Tack : FrameworkElement
{
    public bool Small; public Tack(bool small = false) { Small = small; Width = small ? 26 : 34; Height = small ? 30 : 40; MouseEnter += (_, _) => InvalidateVisual(); MouseLeave += (_, _) => InvalidateVisual(); }
    protected override void OnRender(DrawingContext dc) { dc.DrawRectangle(Ink.Clear, null, new Rect(0, 0, ActualWidth, ActualHeight)); double k = Small ? .72 : 1; dc.PushTransform(new ScaleTransform(k, k)); Draw(dc, new Point(Small ? 18 : 17, Small ? 18 : 15), IsMouseOver); dc.Pop(); }
    public static void Draw(DrawingContext dc, Point c, bool lit)
    {
        var red = lit ? Color.FromRgb(0xF0, 0x7A, 0x6A) : Color.FromRgb(0xD9, 0x5C, 0x50); dc.DrawLine(Ink.P(Ink.Dim, 1.8), new(c.X + 2, c.Y + 9), new(c.X + 5, c.Y + 20));
        dc.DrawEllipse(Ink.B(Color.FromRgb(0x9C, 0x3B, 0x33)), null, new(c.X + 1.5, c.Y + 3), 11, 9.5); dc.DrawEllipse(Ink.B(red), null, c, 9.5, 8.5); dc.DrawGeometry(null, Ink.P(Ink.B(Color.FromRgb(0x5E, 0x20, 0x1C)), 1.3), Ink.Rough(new EllipseGeometry(c, 9.5, 8.5), 3, .5, 3, 9));
        dc.DrawGeometry(null, Ink.P(Ink.B(Colors.White, .75), 1.7), Geometry.Parse(FormattableString.Invariant($"M{c.X - 5},{c.Y - 1} Q{c.X - 4.5},{c.Y - 5} {c.X},{c.Y - 5.4}")));
    }
}

sealed class TackWindow : Window
{
    const double M = 70; readonly double F;             // room for swinging and the shadow; the photo's border
    public readonly TackData D; readonly nint _h; readonly BitmapSource _b; readonly Grid _outer = new(); readonly Border _photo; readonly Tack _tack = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Cursor = Cursors.Hand, ToolTip = "Pull the tack out" };
    readonly RotateTransform _rot = new(); readonly ScaleTransform _push = new(1, 1, 17, 34); double _scale = 1, _ang, _angV, _vx, _vy, _t; Point _grip, _lastPos; Func<(int, int)> _hand; bool _real, _run, _fall, _fresh; TimeSpan _last;
    public bool Held => _hand != null; public bool Falling => _fall;

    public TackWindow(TackData d, BitmapSource b)
    {
        D = d; _b = b; F = d.Piece ? 2 : 6; Title = "Dogear picture"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = null; ShowInTaskbar = false; ShowActivated = false; Topmost = true; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.Manual; Left = Top = 0; UseLayoutRounding = true;
        var img = new Image { Source = b, Stretch = Stretch.Fill }; RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality); _photo = new Border { Background = d.Piece ? Ink.B(Ink.ChalkC, .75) : Ink.B(Color.FromRgb(0xE4, 0xE0, 0xD5)), Padding = new(F), Child = img, Cursor = Cursors.SizeAll, Margin = new(M), ToolTip = "Drag to move, scroll to make it bigger or smaller" }; ToolTipService.SetInitialShowDelay(_photo, 1200);
        _tack.Margin = new(0, M - 14, 0, 0); _tack.RenderTransform = _push; _outer.Children.Add(_photo); _outer.Children.Add(_tack); _outer.Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 5, Opacity = .5, Direction = 270 }; _outer.RenderTransform = _rot; Content = _outer;
        _photo.MouseLeftButtonDown += (_, e) => { e.Handled = true; var p = N.ClickPos(); _photo.CaptureMouse(); Carry(() => { N.GetCursorPos(out var c); return (c.X, c.Y); }, true, new((p.X - D.X) / _scale, (p.Y - D.Y) / _scale)); }; _photo.MouseLeftButtonUp += (_, _) => _photo.ReleaseMouseCapture();
        _photo.MouseWheel += (_, e) => { Size(e.Delta > 0 ? 1.08 : 1 / 1.08); e.Handled = true; }; bool armed = false; _tack.MouseLeftButtonDown += (_, e) => { armed = true; e.Handled = true; }; _tack.MouseLeftButtonUp += (_, e) => { e.Handled = true; if (armed && !_fall) App.Tacks.Drop(D); };
        _h = new WindowInteropHelper(this).EnsureHandle(); N.ExStyle(_h, 0x80, true); ApplyPrivacy(); DpiChanged += (_, e) => { _scale = e.NewDpi.DpiScaleX; Fit(); Move(); };
    }
    public void ApplyPrivacy() => N.SetWindowDisplayAffinity(_h, App.Set.Private && !App.Demo ? 0x11u : 0u);
    void Fit() { _photo.Width = D.W + 2 * F; _photo.Height = D.H + 2 * F; Width = D.W + 2 * F + 2 * M; Height = D.H + 2 * F + 2 * M; }
    void Move() => N.SetWindowPos(_h, 0, (int)Math.Round(D.X - (M + F) * _scale), (int)Math.Round(D.Y - (M + F) * _scale), 0, 0, 0x1 | 0x4 | 0x10);
    public Point TackAt => new(D.X + D.W * _scale / 2, D.Y - F * _scale);
    public void Appear()
    {
        var c = new N.POINT { X = D.X + 40, Y = D.Y + 10 }; if (N.MonitorFromPoint(c, 0) == 0) { var (m, s, _) = App.Corner.Where; D.X = m.R - (int)((CornerWindow.S + D.W + 60) * s); D.Y = m.T + (int)(80 * s); }      // its monitor is gone
        _scale = N.ScaleAt(D.X + 40, D.Y + 10); Fit(); Move(); Show(); _scale = VisualTreeHelper.GetDpi(this).DpiScaleX; Fit(); Move(); Stick();
    }
    /// <summary>The tack goes in with a little push.</summary>
    void Stick() { foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) _push.BeginAnimation(p, new DoubleAnimation(1.7, 1, TimeSpan.FromMilliseconds(190)) { EasingFunction = new BackEase { Amplitude = .5, EasingMode = EasingMode.EaseOut } }); }
    void Size(double k)
    {
        if (_fall) return; double w = Math.Clamp(D.W * k, 60, 1900), f = w / D.W; if (D.H * f < 40 || D.H * f > 1300) return; D.X -= (int)Math.Round((w - D.W) * _scale / 2); D.W = w; D.H *= f; Fit(); Move(); App.Tacks.Save();
    }
    /// <summary>Hangs from the hand at grip, measured from the picture's upper left corner. Without one it hangs from the tack.</summary>
    public void Carry(Func<(int, int)> hand, bool real, Point? grip = null, bool fresh = false) { if (_fall) return; _fresh = fresh; _hand = hand; _real = real; _grip = grip ?? new(D.W / 2, -F); var (x, y) = hand(); _lastPos = new(x, y); N.Topmost(_h); Run(); }
    public void LetGo() { if (_hand == null) return; var (x, y) = _hand(); _hand = null; if (_fresh && App.Corner.Over(x, y)) { App.Tacks.Cancel(D); return; } _fresh = false; if (_photo.IsMouseCaptured) _photo.ReleaseMouseCapture(); App.Tacks.Save(); Stick(); }
    public void Fall()
    {
        if (_fall) return; _hand = null; _fall = true; _t = 0; IsHitTestVisible = false; _grip = new(D.W / 2, D.H * .3); _vy = -180 * _scale; _vx = (Random.Shared.NextDouble() - .5) * 160 * _scale; _angV = (Random.Shared.NextDouble() < .5 ? -1 : 1) * (18 + 30 * Random.Shared.NextDouble());
        foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) _push.BeginAnimation(p, new DoubleAnimation(0, TimeSpan.FromMilliseconds(130))); Run();
    }
    void Run() { if (_run) return; _run = true; _last = default; CompositionTarget.Rendering += Tick; }
    void Stop() { _run = false; CompositionTarget.Rendering -= Tick; }
    double _fx, _fy;
    void Tick(object s, EventArgs e)
    {
        var rt = ((RenderingEventArgs)e).RenderingTime; if (rt == _last) return; double dt = _last == default ? .008 : Math.Min((rt - _last).TotalSeconds, .04); _last = rt;
        if (_fall)
        {
            if (_t == 0) { _fx = D.X; _fy = D.Y; } _t += dt; _vy += 3400 * _scale * dt; _fx += _vx * dt; _fy += _vy * dt; _ang += _angV * dt; Turn(); N.SetWindowPos(_h, 0, (int)(_fx - (M + F) * _scale), (int)(_fy - (M + F) * _scale), 0, 0, 0x1 | 0x4 | 0x10);
            if (_t > 1.6 || _t > .2 && _fy > N.MonitorAt(D.X + 40, D.Y + 10).B + 80) { Stop(); Close(); } return;
        }
        double goal = 0; if (_hand != null)
        {
            if (_real && !N.LeftDown()) LetGo();
            else { var (x, y) = _hand(); D.X = (int)Math.Round(x - _grip.X * _scale); D.Y = (int)Math.Round(y - _grip.Y * _scale); Move(); double v = (x - _lastPos.X) / dt; _lastPos = new(x, y); _vx += (v - _vx) * Math.Min(1, dt * 14); goal = Math.Clamp(_vx * .011, -14, 14) * Math.Min(1, 240 / Math.Max(D.W, D.H)); }
        }
        double h = dt / 4; for (int i = 0; i < 4; i++) { _angV += ((goal - _ang) * 110 - _angV * 8) * h; _ang += _angV * h; } Turn();
        if (_hand == null && Math.Abs(_ang) < .04 && Math.Abs(_angV) < .3) { _ang = _angV = _vx = 0; Turn(); Stop(); }
    }
    void Turn() { _rot.CenterX = M + F + _grip.X; _rot.CenterY = M + F + _grip.Y; _rot.Angle = _ang; }
}

/// <summary>The little tack next to a picture in a list: drag it out and the picture hangs from the pointer until you let go.</summary>
sealed class TackHandle : Grid
{
    public TackHandle(Func<BitmapSource> picture, Action<string> say)
    {
        Width = 30; Background = Ink.Clear; Cursor = Cursors.Hand; ToolTip = "Drag this onto the desktop to pin the picture there"; Children.Add(new Tack(true) { VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false }); System.Windows.Automation.AutomationProperties.SetName(this, "Pin to the desktop"); N.POINT from = default; bool armed = false;
        MouseLeftButtonDown += (_, e) => { e.Handled = true; from = N.ClickPos(); armed = true; CaptureMouse(); }; MouseLeftButtonUp += (_, e) => { e.Handled = true; if (armed) say("drag the tack onto the desktop"); armed = false; ReleaseMouseCapture(); }; LostMouseCapture += (_, _) => armed = false;
        MouseMove += (_, _) => { if (!armed) return; N.GetCursorPos(out var p); if (Math.Abs(p.X - from.X) + Math.Abs(p.Y - from.Y) < 7) return; armed = false; ReleaseMouseCapture(); if (picture() is not { } b) { say("Windows can't show this one"); return; } App.Tacks.Add(b, p.X, p.Y)?.Carry(() => { N.GetCursorPos(out var c); return (c.X, c.Y); }, true, null, true); };
    }
}
