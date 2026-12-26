using System.Windows.Controls.Primitives;
using System.Windows.Interop;
namespace Dogear;

/// <summary>Hue around, saturation outwards; the brightness comes from a slider below it.</summary>
sealed class ColourWheel : FrameworkElement
{
    double _h, _s, _v = 1; BitmapSource _img; double _drawn = -1; public Action<Color> Changed;
    public ColourWheel() { Width = Height = 168; Cursor = Cursors.Cross; System.Windows.Automation.AutomationProperties.SetName(this, "Colour wheel"); MouseLeftButtonDown += (_, e) => { e.Handled = true; CaptureMouse(); At(e.GetPosition(this)); }; MouseMove += (_, e) => { if (IsMouseCaptured) At(e.GetPosition(this)); }; MouseLeftButtonUp += (_, e) => { e.Handled = true; ReleaseMouseCapture(); }; }
    public double Bright { get => _v; set { _v = Math.Clamp(value, 0, 1); InvalidateVisual(); Changed?.Invoke(Now); } }
    public Color Now => Of(_h, _s, _v);
    public void Show(Color c) { double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, hi = Math.Max(r, Math.Max(g, b)), d = hi - Math.Min(r, Math.Min(g, b)); _v = hi; _s = hi == 0 ? 0 : d / hi; if (d > 0) _h = ((hi == r ? (g - b) / d : hi == g ? (b - r) / d + 2 : (r - g) / d + 4) * 60 + 360) % 360; InvalidateVisual(); }
    public void At(Point p) { double c = Width / 2, x = p.X - c, y = p.Y - c; _h = (Math.Atan2(y, x) * 180 / Math.PI + 360) % 360; _s = Math.Min(1, Math.Sqrt(x * x + y * y) / (c - 4)); InvalidateVisual(); Changed?.Invoke(Now); }
    public static Color Of(double h, double s, double v) { double F(double n) { double k = (n + h / 60) % 6; return v - v * s * Math.Max(0, Math.Min(Math.Min(k, 4 - k), 1)); } return Color.FromRgb((byte)Math.Round(F(5) * 255), (byte)Math.Round(F(3) * 255), (byte)Math.Round(F(1) * 255)); }
    protected override void OnRender(DrawingContext dc)
    {
        const int n = 336; double c = Width / 2, R = c - 4; if (_drawn != _v)
        {
            var px = new int[n * n]; double m = n / 2.0, rr = R * n / Width; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { double x = i + .5 - m, y = j + .5 - m, d = Math.Sqrt(x * x + y * y), a = Math.Clamp(rr - d + .5, 0, 1); if (a <= 0) continue; var q = Of((Math.Atan2(y, x) * 180 / Math.PI + 360) % 360, Math.Min(1, d / rr), _v); px[j * n + i] = (int)(a * 255) << 24 | (int)(q.R * a) << 16 | (int)(q.G * a) << 8 | (int)(q.B * a); }
            _img = BitmapSource.Create(n, n, 96 * n / Width, 96 * n / Width, PixelFormats.Pbgra32, null, px, n * 4); _img.Freeze(); _drawn = _v;
        }
        dc.DrawImage(_img, new Rect(0, 0, Width, Width)); dc.DrawGeometry(null, Ink.P(Ink.Dim, 1.5), Ink.Rough(new EllipseGeometry(new Point(c, c), R + 1, R + 1), 3, .8, 3, 16)); double t = _h * Math.PI / 180; var o = new Point(c + Math.Cos(t) * _s * R, c + Math.Sin(t) * _s * R); dc.DrawEllipse(Ink.B(Now), Ink.P(Brushes.Black, 3.4), o, 6.5, 6.5); dc.DrawEllipse(null, Ink.P(Brushes.White, 1.7), o, 6.5, 6.5);
    }
}

/// <summary>The little sheet that opens from the pencil row: wheel, brightness and what the colour picker found lately.</summary>
sealed class PenPicker : Popup
{
    public readonly ColourWheel Wheel = new(); readonly PencilSlider _bright = new() { Seed = 6, Width = 168 }; public readonly WrapPanel Lately = new() { Width = 176 }; readonly TextBlock _say = Ink.T("", 14, Ink.Dim); readonly Action<Color, bool> _pick;
    /// <summary>pick gets the colour, and whether the choice is made (a click on a recent one) or still being tried out on the wheel.</summary>
    public PenPicker(UIElement at, Action<Color, bool> pick)
    {
        _pick = pick; PlacementTarget = at; Placement = PlacementMode.Bottom; HorizontalOffset = -96; VerticalOffset = 2; StaysOpen = false; AllowsTransparency = true; PopupAnimation = PopupAnimation.Fade; Wheel.Changed = c => _pick(c, false); _bright.Changed = v => Wheel.Bright = v; _bright.ToolTip = "Brightness"; _bright.Margin = new(0, 6, 0, 4); System.Windows.Automation.AutomationProperties.SetName(_bright, "Brightness");
        _say.TextWrapping = TextWrapping.Wrap; _say.TextTrimming = TextTrimming.None; _say.Width = 168; _say.HorizontalAlignment = HorizontalAlignment.Left; _say.Margin = new(0, 2, 0, 3);
        Child = new RoughBox { Seed = 9, Fill = Ink.B(Color.FromRgb(0x29, 0x2A, 0x31)), Child = new StackPanel { Margin = new(14, 13, 8, 12), Children = { new Border { Child = Wheel, HorizontalAlignment = HorizontalAlignment.Left }, new Border { Child = _bright, HorizontalAlignment = HorizontalAlignment.Left }, _say, Lately } } };
        Opened += (_, _) => { if (PresentationSource.FromVisual(Child) is HwndSource h) N.SetWindowDisplayAffinity(h.Handle, App.Set.Private && !App.Demo ? 0x11u : 0u); };
    }
    public void Open(Color now)
    {
        Wheel.Show(now); _bright.Value = Wheel.Bright; Lately.Children.Clear(); var l = App.Colours.All.Take(14).ToList(); _say.Text = l.Count > 0 ? "recently picked" : "Colours you pick from the screen (Ctrl+Alt+C) will wait here too.";
        foreach (var hex in l) { var c = Colours.Of(hex); var s = new RoughBox { Width = 22, Height = 22, Fill = Ink.B(c), Seed = c.R % 9 + 2, Margin = new(0, 0, 3, 3), ToolTip = hex, Click = () => { _pick(c, true); IsOpen = false; } }; System.Windows.Automation.AutomationProperties.SetName(s, hex); Lately.Children.Add(s); }
        IsOpen = true;
    }
}

/// <summary>The fifth pencil: a rainbow ring around the colour of your own choice.</summary>
sealed class PenRing : FrameworkElement
{
    public Color Mine; bool _sel; public bool Sel { get => _sel; set { _sel = value; InvalidateVisual(); } }
    public PenRing(Action click) { Width = 22; Height = 28; Cursor = Cursors.Hand; ToolTip = "Any other colour"; System.Windows.Automation.AutomationProperties.SetName(this, "Any other colour"); MouseLeftButtonDown += (_, e) => e.Handled = true; MouseLeftButtonUp += (_, e) => { e.Handled = true; click(); }; }
    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Ink.Clear, null, new Rect(0, 0, Width, Height)); var o = new Point(11, 14); double r = Sel ? 7.8 : 6.6; for (int i = 0; i < 12; i++) { Point P(double a) => new(o.X + r * Math.Cos(a), o.Y + r * Math.Sin(a)); double a0 = i * Math.PI / 6, a1 = a0 + Math.PI / 6; dc.DrawLine(new Pen(Ink.B(ColourWheel.Of(i * 30, .72, .95)), 2.7), P(a0 - .04), P(a1 + .04)); }
        dc.DrawEllipse(Ink.B(Mine), null, o, Sel ? 4.8 : 3.6, Sel ? 4.8 : 3.6);
    }
}
