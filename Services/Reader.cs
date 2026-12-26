using System.Runtime.InteropServices.WindowsRuntime;
using System.Windows.Interop;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
namespace Dogear;

/// <summary>
/// Copies text from anything on screen: drag a box, and Windows' own text recognition reads it. Nothing leaves the PC and the picture isn't kept.
/// Like the colour picker, its sheets are left out of screen captures, so the dimming never gets into the picture.
/// </summary>
sealed class Reader
{
    readonly List<Window> _sheets = []; bool _back; int _run; public bool On { get; private set; } public string Last;

    bool _pin;
    /// <summary>With pin, the box is cut out and tacked to the screen instead of read.</summary>
    public void Toggle(bool back, bool pin = false) { if (On) Stop(); else if (!App.Dropper.On) { _pin = pin; Start(back); } }
    void Start(bool back)
    {
        On = true; _back = back; int run = ++_run; App.Corner.Resting(true); App.Corner.Shut();
        try
        {
            N.GetCursorPos(out var c); Window under = null;
            foreach (var m in N.Monitors())
            {
                var w = Dropper.Bare(); w.Cursor = Cursors.Cross; w.Title = "Dogear text reader"; var v = new Veil { Say = _pin ? "drag a box around what you want to pin" : "drag a box around the text" }; w.Content = v; var h = Dropper.Ready(w); _sheets.Add(w); N.POINT from = default; bool drag = false;
                N.RECT Box(N.POINT p) { int x = Math.Clamp(p.X, m.L, m.R), y = Math.Clamp(p.Y, m.T, m.B); return new N.RECT { L = Math.Min(from.X, x), T = Math.Min(from.Y, y), R = Math.Max(from.X, x), B = Math.Max(from.Y, y) }; }
                void Draw(N.RECT r) { double k = VisualTreeHelper.GetDpi(w).DpiScaleX; v.Sel = new Rect((r.L - m.L) / k, (r.T - m.T) / k, r.W / k, r.H / k); v.InvalidateVisual(); }
                w.MouseLeftButtonDown += (_, _) => { from = N.ClickPos(); drag = true; w.CaptureMouse(); }; w.MouseMove += (_, _) => { if (drag) { N.GetCursorPos(out var p); Draw(Box(p)); } };
                w.MouseLeftButtonUp += (_, _) => { if (!drag) return; drag = false; var r = Box(N.ClickPos()); w.ReleaseMouseCapture(); if (r.W < 8 || r.H < 8) { v.Sel = Rect.Empty; v.InvalidateVisual(); } else if (_pin) Cut(r); else _ = Take(r); };
                w.MouseRightButtonUp += (_, _) => Stop(); w.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Stop(); } };
                w.Show(); for (int i = 0; i < 2; i++) N.SetWindowPos(h, -1, m.L, m.T, m.W, m.H, 0x10); if (c.X >= m.L && c.X < m.R && c.Y >= m.T && c.Y < m.B) under = w;
            }
            if (!App.Demo) { under ??= _sheets[0]; under.Activate(); under.Focus(); }
            App.After(120_000, () => { if (On && _run == run) Stop(); });
        }
        catch (Exception e) { Log.Write("Text reader: " + e); Stop(); }
    }
    void Stop(bool quiet = false)
    {
        if (!On) return; On = false; foreach (var w in _sheets) try { w.Close(); } catch { } _sheets.Clear(); App.After(80, () => App.Corner.Resting(false));
        if (App.Demo || quiet) return; if (_back) App.After(120, () => App.Corner.Open("clipboard")); else if (N.IsWindow(App.LastWindow)) N.SetForegroundWindow(App.LastWindow);
    }
    public TackWindow Cut(N.RECT r)
    {
        BitmapSource b = null; try { b = N.Grab(r.L, r.T, r.W, r.H); } catch (Exception e) { Log.Write("Pinning a piece: " + e.Message); } Stop(true); if (!App.Demo && N.IsWindow(App.LastWindow)) N.SetForegroundWindow(App.LastWindow); return b == null ? null : App.Tacks.Add(b, r.L, r.T, true);
    }
    /// <summary>Photographs the box (in screen pixels), clears the screen and reads.</summary>
    public async Task<string> Take(N.RECT r)
    {
        string text = null, trouble = null; BitmapSource b = null; bool back = _back;
        try { b = N.Grab(r.L, r.T, r.W, r.H); } catch (Exception e) { trouble = "That didn't work"; Log.Write("Text reader: " + e.Message); }
        Stop(true); if (!App.Demo && !back && N.IsWindow(App.LastWindow)) N.SetForegroundWindow(App.LastWindow);
        if (b != null) try { text = await Read(b); if (text == null) trouble = "Windows can't read text here"; else if (text.Length == 0) trouble = "No text in there"; } catch (Exception e) { trouble = "That didn't work"; Log.Write("Text reader: " + e.Message); }
        Last = text; if (App.Demo) return text; if (trouble == null && !App.Clips.Copy(new Clip { Kind = "text", Text = text })) trouble = "The clipboard is busy";
        if (trouble == null && back) App.After(200, () => App.Corner.Open("clipboard")); else { var line = (text ?? "").Split('\r')[0]; App.After(300, () => App.Corner.Hint("scan", trouble ?? "Copied: " + (line.Length > 24 ? line[..23] + "…" : line))); }
        return text;
    }

    /// <summary>One of the user's languages, and not English if there is a choice: the others read English as well. (The English one got German umlauts right in the self-test.)</summary>
    static OcrEngine Engine()
    {
        var all = OcrEngine.AvailableRecognizerLanguages; var mine = Windows.System.UserProfile.GlobalizationPreferences.Languages.Select(l => l.Split('-')[0]).ToList();
        var best = all.Where(l => mine.Contains(l.LanguageTag.Split('-')[0])).OrderBy(l => l.LanguageTag.StartsWith("en")).FirstOrDefault() ?? all.FirstOrDefault(); return best == null ? null : OcrEngine.TryCreateFromLanguage(best);
    }
    public static string Language => Engine()?.RecognizerLanguage.LanguageTag;
    /// <summary>Null if Windows has no recognition installed, empty if there is no text.</summary>
    public static async Task<string> Read(BitmapSource b)
    {
        bool small = b.PixelHeight < 1200 && b.PixelWidth < 2000; var t = await Read(b, small ? 3 : 2); return t == "" && small && b.PixelWidth * b.PixelHeight < 200_000 ? await Read(b, 6) : t;      // a bigger try finds some very short texts
    }
    static async Task<string> Read(BitmapSource b, double zoom)
    {
        var eng = Engine(); if (eng == null) return null;
        // Bigger, dark on light and with some room around it reads far better than what is usually on a screen.
        double max = OcrEngine.MaxImageDimension - 100, k = Math.Min(Math.Min(zoom, max / b.PixelWidth), max / b.PixelHeight); const int room = 40; int w = (int)(b.PixelWidth * k) + room * 2, h = (int)(b.PixelHeight * k) + room * 2;
        var grey = new FormatConvertedBitmap(b, PixelFormats.Gray8, null, 0); var small = new byte[grey.PixelWidth * grey.PixelHeight]; grey.CopyPixels(small, grey.PixelWidth, 0); var count = new int[256]; foreach (var x in small) count[x]++; int paper = Array.IndexOf(count, count.Max()); long sum = 0; foreach (var x in small) sum += x; bool dark = sum / small.Length < 128;
        var dv = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(dv, BitmapScalingMode.HighQuality); using (var dc = dv.RenderOpen()) { dc.DrawRectangle(Ink.B(Color.FromRgb((byte)paper, (byte)paper, (byte)paper)), null, new Rect(0, 0, w, h)); dc.DrawImage(grey, new Rect(room, room, w - room * 2, h - room * 2)); }
        var big = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); big.Render(dv); var px = new byte[w * h]; new FormatConvertedBitmap(big, PixelFormats.Gray8, null, 0).CopyPixels(px, w, 0); if (dark) for (int i = 0; i < px.Length; i++) px[i] = (byte)(255 - px[i]);
        using var soft = SoftwareBitmap.CreateCopyFromBuffer(px.AsBuffer(), BitmapPixelFormat.Gray8, w, h); var r = await eng.RecognizeAsync(soft); return string.Join(Environment.NewLine, r.Lines.Select(l => l.Text)).Trim();
    }

    /// <summary>Dims the screen and leaves the box clear.</summary>
    internal sealed class Veil : FrameworkElement
    {
        public Rect Sel = Rect.Empty; public string Say = "drag a box around the text";
        protected override void OnRender(DrawingContext dc)
        {
            var all = new Rect(0, 0, ActualWidth, ActualHeight); var shade = Ink.B(Color.FromRgb(0x14, 0x15, 0x19), .38);
            if (Sel.IsEmpty)
            {
                dc.DrawRectangle(shade, null, all); var t = new FormattedText(Say, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Ink.Hand, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), 21, Ink.Chalk, VisualTreeHelper.GetDpi(this).PixelsPerDip); double w = t.Width + 44;
                dc.PushTransform(new TranslateTransform((ActualWidth - w) / 2, 46)); dc.DrawRoundedRectangle(Ink.B(Color.FromRgb(0x27, 0x28, 0x2F)), null, new Rect(1, 1, w - 2, 46), 8, 8); dc.DrawGeometry(null, Ink.P(Ink.Dim, 1.6), Ink.RoughRect(w, 48, 6)); dc.DrawText(t, new(22, 10)); dc.Pop(); return;
            }
            dc.DrawRectangle(Ink.Clear, null, all); dc.DrawGeometry(shade, null, new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(all), new RectangleGeometry(Sel)));
            if (Sel.Width > 4 && Sel.Height > 4) { dc.PushTransform(new TranslateTransform(Sel.X - 3, Sel.Y - 3)); dc.DrawGeometry(null, Ink.P(Ink.Amber, 2), Ink.RoughRect(Sel.Width + 6, Sel.Height + 6, 5, 3)); dc.Pop(); }
        }
    }
}
