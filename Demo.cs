namespace Dogear;

/// <summary>Self-test: plays every gesture with made-up content over a plain backdrop and saves pictures. It never touches the real mouse or real data.</summary>
static partial class Demo
{
    static string _dir; static int _n; static readonly System.Text.StringBuilder _log = new();
    static void Shot(string name, double size = 1040)
    {
        var (m, s, c) = App.Corner.Where; int p = (int)(Math.Min(size, c) * s); var b = N.Grab(m.R - p, m.B - p, p, p); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using var f = File.Create(Path.Combine(_dir, $"{++_n:00}-{name}.png")); e.Save(f);
    }
    static Task Wait(int ms) => Task.Delay(ms);
    static async Task Drag((double x, double y)[] pts, int ms) { for (int i = 1; i < pts.Length; i++) { int n = ms / 8; for (int j = 1; j <= n; j++) { double t = j / (double)n; App.Corner.Fake("move", pts[i - 1].x + (pts[i].x - pts[i - 1].x) * t, pts[i - 1].y + (pts[i].y - pts[i - 1].y) * t); await Wait(8); } } }

    public static async void Run(string dir, string part)
    {
        _dir = dir = Path.GetFullPath(dir); Directory.CreateDirectory(dir); var (m, s, c) = App.Corner.Where; Window back = null;
        if (part == "dpi")
        {
            int mx = m.R - 700, my = m.B - 600; var note = App.Notes.Peel(300, 0, () => (mx, my)); App.Notes.All[^1].Text = ""; await Wait(700); var pr = System.Windows.Forms.Screen.PrimaryScreen.Bounds; int tx = pr.Right - 700, ty = pr.Top + 300;
            for (int i = 1; i <= 50; i++) { mx = m.R - 700 + (tx - m.R + 700) * i / 50; my = m.B - 600 + (ty - m.B + 600) * i / 50; await Wait(8); }
            await Wait(500); note.LetGo(); ((TextBox)((Grid)((Grid)((Grid)note.Content).Children[0]).Children[1]).Children[0]).Text = "Hello from the\nmain monitor.\nText sits on\nthe lines."; await Wait(500); var img = N.Grab(tx - 30, ty - 30, 420, 420); var en = new PngBitmapEncoder(); en.Frames.Add(BitmapFrame.Create(img)); using (var f = File.Create(Path.Combine(dir, "95-dpi.png"))) en.Save(f); Application.Current.Shutdown(); return;
        }
        if (part == "bt")
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); void T(string s) { File.AppendAllText(Path.Combine(dir, "bt.txt"), $"{sw.ElapsedMilliseconds,6} ms  {s}\n"); }
            async Task Step(string n, Func<Task<string>> f) { var t = Task.Run(f); T(n + ": " + (await Task.WhenAny(t, Task.Delay(8000)) == t ? t.IsFaulted ? "ERROR " + t.Exception.InnerException.Message : t.Result : "TIMED OUT")); }
            await Task.WhenAll(Step("radio", async () => (await Windows.Devices.Radios.Radio.GetRadiosAsync()).Count.ToString()), Step("audio containers", async () => { await Task.Yield(); return Audio.AudioContainers().Count.ToString(); }), Step("battery", Blue.TestBattery), Step("paired", Blue.TestPaired), Step("media", async () => (await Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager.RequestAsync()).GetSessions().Count.ToString()));
            App.Demo = false; var b = new Blue(); b.Refresh(); for (int i = 0; i < 40 && b.On == null; i++) await Wait(200); T($"all together: on={b.On}, {b.Devices.Count} devices, {b.Devices.Count(d => d.Connected)} connected, {b.Devices.Count(d => d.Battery >= 0)} with battery, {b.Devices.Count(d => d.Audio)} audio, icons {string.Join(",", b.Devices.Select(d => d.Icon))}"); Application.Current.Shutdown(); return;
        }
        if (part == "sound")
        {
            void K(string w, bool ok) => _log.AppendLine((ok ? "ok    " : "FAIL  ") + w);
            try
            {
                foreach (var ch in Audio.Apps().Prepend(Audio.Master())) { double v = ch.Volume, t = v > .5 ? v - .01 : v + .01; ch.Volume = t; await Wait(60); double got = ch.Volume; ch.Volume = v; await Wait(60); K($"volume of {(ch.Pid == 0 && !ch.System ? "everything" : ch.Name)}", Math.Abs(got - t) < .004 && Math.Abs(ch.Volume - v) < .004); }
                var sys = Audio.Apps().FirstOrDefault(x => x.System); if (sys != null) { bool m0 = sys.Muted; sys.Muted = !m0; await Wait(60); bool flipped = sys.Muted == !m0; sys.Muted = m0; await Wait(60); K("mute and unmute (system sounds)", flipped && sys.Muted == m0); }
                var mic = Audio.Master(true); if (mic != null) { bool q = mic.Muted; mic.Muted = q; K("microphone switch accepts commands", mic.Muted == q); }
                var def = Audio.Outputs().First(o => o.Default); K("output switch accepted (to the one already in use)", Audio.SetOutput(def.Id) && Audio.Outputs().First(o => o.Default).Id == def.Id);
            }
            catch (Exception e) { _log.AppendLine("FAILED " + e); }
            File.WriteAllText(Path.Combine(dir, "sound.txt"), _log.ToString()); Application.Current.Shutdown(); return;
        }
        if (part switch { "calc" => CalcTest, "tack" => TackTest, "stack" => StackTest, "boat" => BoatTest, "ledge" => LedgeTest, "swap" => SwapTest, "click" => ClickTest, "frames" => FramesTest, "white" => WhiteTest, "shelf" => ShelfTest, "hand" => HandTest, _ => (Func<Task>)null } is { } more) { await Part(part, more); return; }
        if (part == "notion") { try { await NotionTest(); } catch (Exception e) { _log.AppendLine("FAILED " + e); } File.WriteAllText(Path.Combine(dir, "notion.txt"), _log.ToString()); Application.Current.Shutdown(); return; }
        if (part is "colours" or "convert") { try { await (part == "colours" ? ColourTest() : ConvertTest()); } catch (Exception e) { _log.AppendLine("FAILED " + e); } File.WriteAllText(Path.Combine(dir, part + ".txt"), _log.ToString()); Application.Current.Shutdown(); return; }
        if (part == "word") { try { await WordTest(); } catch (Exception e) { _log.AppendLine("FAILED " + e); } File.WriteAllText(Path.Combine(dir, "word.txt"), _log.ToString()); Application.Current.Shutdown(); return; }
        if (part == "text") { try { await TextTest(); } catch (Exception e) { _log.AppendLine("FAILED " + e); } File.WriteAllText(Path.Combine(dir, "text.txt"), _log.ToString()); Application.Current.Shutdown(); return; }
        if (part == "drag") { try { await DragTest(); } catch (Exception e) { _log.AppendLine("FAILED " + e); } File.WriteAllText(Path.Combine(dir, "drag.txt"), _log.ToString()); Application.Current.Shutdown(); return; }
        if (part == "throw") { try { await ThrowTest(); } catch (Exception e) { _log.AppendLine("FAILED " + e); } File.WriteAllText(Path.Combine(dir, "throw.txt"), _log.ToString()); Application.Current.Shutdown(); return; }
        if (part == "paper") { try { await PaperTest(); } catch (Exception e) { _log.AppendLine("FAILED " + e); } File.WriteAllText(Path.Combine(dir, "paper.txt"), _log.ToString()); Application.Current.Shutdown(); return; }
        if (part == "logic") { try { Seed(); await Wait(300); await Services(); } catch (Exception e) { _log.AppendLine("FAILED " + e); } File.WriteAllText(Path.Combine(dir, "logic.txt"), _log.ToString()); Application.Current.Shutdown(); return; }
        try
        {
            var g = new Grid { Background = new LinearGradientBrush(Color.FromRgb(0x3E, 0x7C, 0x9A), Color.FromRgb(0xC9, 0x7B, 0x63), 50) }; for (int i = 0; i < 26; i++) g.Children.Add(new TextBlock { Text = "The quick brown fox jumps over the lazy dog, line " + (i + 1), Foreground = Brushes.White, FontSize = 22, Margin = new(30 + i * 34, i * 42, 0, 0) });
            var bar = new Border { Height = 48, Background = Ink.B(Color.FromRgb(0x20, 0x20, 0x24)), VerticalAlignment = VerticalAlignment.Bottom, Child = new TextBlock { Text = "12:34", Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new(0, 0, 14, 0) } }; g.Children.Add(bar);
            back = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true, ShowActivated = false, Content = g, Left = 0, Top = 0, Width = 200, Height = 200 }; var h = new System.Windows.Interop.WindowInteropHelper(back).EnsureHandle(); N.SetWindowPos(h, -1, m.L, m.T, m.W, m.H, 0x10); back.Show(); N.SetWindowPos(h, -1, m.L, m.T, m.W, m.H, 0x10);
            Seed(); await Wait(900); var k = App.Corner;

            k.Fake("move", 8, 8); await Wait(500); Shot("hover", 260); k.Fake("move", 300, 300); await Wait(700); _log.AppendLine("hidden after hover: " + !k.IsVisible);
            // small pull, let go
            k.Fake("move", 6, 6); k.Fake("down", 6, 6); k.Frames = 0; var t0 = DateTime.Now; await Drag([(6, 6), (150, 110)], 260); Shot("pull-small"); await Drag([(150, 110), (290, 215)], 220); await Wait(120); Shot("pull-mid"); _log.AppendLine($"fps while pulling: {k.Frames / (DateTime.Now - t0).TotalSeconds:0}");
            k.Fake("up", 290, 215); await Wait(330); Shot("settling"); await Wait(170); Shot("creasing"); await Wait(1100);
            foreach (var p in k.Pages.Keys) { k.Go(p); await Wait(420); Shot("page-" + p, 560); }
            k.Go("clipboard"); await Wait(300); k.Fake("down", 700, 700); k.Fake("up", 700, 700); await Wait(150); Shot("closing"); await Wait(900); _log.AppendLine("closed by outside click: " + (!k.IsOpen && !k.IsVisible));
            k.Fake("move", 6, 6); k.Fake("down", 6, 6); await Drag([(6, 6), (620, 610)], 110); k.Fake("up", 620, 610); await Wait(900); _log.AppendLine("quick flick only opens: " + (k.IsOpen && App.Notes.All.Count == 2)); k.Shut(); await Wait(800);
            // tear a note
            k.Fake("move", 6, 6); k.Fake("down", 6, 6); await Drag([(6, 6), (300, 300), (425, 415)], 380); await Wait(200); Shot("resisting"); await Drag([(425, 415), (500, 490)], 250); await Wait(350); _log.AppendLine("still holds where it used to tear: " + (App.Notes.All.Count == 2)); await Drag([(500, 490), (590, 580)], 200); await Wait(60); Shot("torn-1"); _log.AppendLine("tears on a long pull: " + (App.Notes.All.Count == 3)); await Wait(130); Shot("torn-2"); await Drag([(590, 580), (640, 560)], 200); Shot("torn-3"); await Wait(250); Shot("healed-carrying"); k.Fake("up", 640, 560); await Wait(900); Shot("note-dropped"); _log.AppendLine("notes: " + App.Notes.All.Count + ", corner hidden: " + !k.IsVisible);
            App.Notes.Show(App.Notes.All[0], false); await Wait(500); Shot("notes");
            k.Hint("battery", "Headphones: 12% left"); await Wait(900); Shot("hint", 560); await Wait(3600);
            App.Focus.Go(25); App.Focus.Total = TimeSpan.FromMinutes(60); await Wait(2300); Shot("focus", 260); App.Focus.Stop(); await Wait(700);
            k.Fake("down", 600, 60); k.Fake("move", 400, 60); await Drag([(400, 60), (60, 60)], 200); await Wait(400); Shot("file-near", 400); k.Fake("up", 300, 300); await Wait(700);
            k.Open("sound"); await Wait(1300); _log.AppendLine("opened by shortcut: " + k.IsOpen); k.Shut(); await Wait(900); _log.AppendLine("closed: " + !k.IsVisible);
        }
        catch (Exception e) { _log.AppendLine("FAILED " + e); }
        File.WriteAllText(Path.Combine(dir, "result.txt"), _log.ToString()); back?.Close(); Application.Current.Shutdown();
    }
    /// <summary>A picture of a page without showing it.</summary>
    static void Still(FrameworkElement p, string name)
    {
        var g = new Border { Background = Ink.B(Color.FromRgb(0x29, 0x2A, 0x31)), Padding = new(20), Child = p, Width = 486, Height = 640 }; (p as Page)?.Shown(); g.Measure(new(486, 640)); g.Arrange(new(0, 0, 486, 640)); g.UpdateLayout(); var r = new RenderTargetBitmap(486, 640, 96, 96, PixelFormats.Pbgra32); r.Render(g);
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(Path.Combine(_dir, name))) e.Save(f); g.Child = null;
    }
    /// <summary>The colour picker on patches of known colours. Not at the same time as "screen", which covers them. Lays an invisible sheet over the screens for a second; the mouse isn't moved.</summary>
    static async Task ColourTest()
    {
        void Ok(string what, bool ok) => _log.AppendLine((ok ? "ok    " : "FAIL  ") + what);
        Ok("hex, rgb, hsl", Colours.Hex(Color.FromRgb(240, 184, 78)) == "#F0B84E" && Colours.Rgb(Colours.Of("#F0B84E")) == "rgb(240, 184, 78)" && Colours.Hsl(Colours.Of("#F0B84E")) == "hsl(39, 84%, 62%)" && Colours.Hsl(Colors.White) == "hsl(0, 0%, 100%)" && Colours.Hsl(Colours.Of("#FF0080")) == "hsl(330, 100%, 50%)");
        var (m, s, _) = App.Corner.Where; Window Patch(Color c, int x, int y) { var w = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Topmost = true, Background = Ink.B(c), Width = 10, Height = 10 }; var h = new System.Windows.Interop.WindowInteropHelper(w).EnsureHandle(); w.Show(); N.SetWindowPos(h, -1, x, y, 60, 60, 0x10); return w; }
        var prim = System.Windows.Forms.Screen.PrimaryScreen.Bounds; var spots = new[] { (c: Color.FromRgb(0x12, 0xAB, 0xEF), x: m.R - 400, y: m.B - 400), (c: Color.FromRgb(0xC0, 0x4A, 0x21), x: prim.Right - 300, y: prim.Top + 300) }; var patches = spots.Select(p => Patch(p.c, p.x, p.y)).ToList(); await Wait(250);
        foreach (var (c, x, y) in spots) { App.Dropper.Point = () => (x + 30, y + 30); App.Dropper.Toggle(false); await Wait(350); bool on = App.Dropper.On; App.Dropper.Pick(); Ok($"picks the colour under its own sheets ({(x < m.L ? "main" : "right")} monitor)", on && !App.Dropper.On && App.Colours.All.FirstOrDefault() == Colours.Hex(c)); await Wait(120); }
        App.Dropper.Toggle(false); await Wait(100); App.Dropper.Toggle(false); Ok("switching it off again picks nothing", App.Colours.All.Count == 2); foreach (var w in patches) w.Close(); Ok("no sheet stays behind", Application.Current.Windows.OfType<Window>().All(w => w.Title != "Dogear colour picker"));
        var gl = new Glass(); var px = new int[225]; for (int i = 0; i < 225; i++) px[i] = i % 15 + i / 15 < 14 ? 0x3E7C9A : 0xC97B63; gl.Look(BitmapSource.Create(15, 15, 96, 96, PixelFormats.Bgr32, null, px, 60)); Still(gl, "magnifier.png"); foreach (var h in new[] { "#F0B84E", "#3E7C9A", "#C97B63", "#6C86B4", "#ECE8DD", "#22332C", "#8E5BA6", "#E06C68" }) App.Colours.Add(h); Still(new ColoursPage(), "page-colours.png");
    }
    /// <summary>Word files to PDF with the real Word on throwaway files. A Word that was open before must still be there afterwards.</summary>
    static async Task WordTest()
    {
        void Ok(string what, bool ok) => _log.AppendLine((ok ? "ok    " : "FAIL  ") + what); if (!Word.Here) { _log.AppendLine("skip  Word isn't installed"); return; }
        static HashSet<int> Ids() => [.. System.Diagnostics.Process.GetProcessesByName("WINWORD").Select(p => p.Id)]; var before = Ids(); _log.AppendLine($"      Word running before: {before.Count}");
        var d = Path.Combine(_dir, "word"); if (Directory.Exists(d)) Directory.Delete(d, true); Directory.CreateDirectory(d); var a = Path.Combine(d, "Brief, für Oma (1).docx"); using (var z = System.IO.Compression.ZipFile.Open(a, System.IO.Compression.ZipArchiveMode.Create))
        {
            void Part(string n, string x) { using var w = new StreamWriter(z.CreateEntry(n).Open()); w.Write("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" + x); }
            Part("[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/></Types>");
            Part("_rels/.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/></Relationships>");
            Part("word/document.xml", "<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body><w:p><w:r><w:t>Hello from Dogear</w:t></w:r></w:p></w:body></w:document>");
        }
        File.WriteAllText(a + ":Zone.Identifier", "[ZoneTransfer]\r\nZoneId=3\r\n"); var rtf = Path.Combine(d, "note.rtf"); File.WriteAllText(rtf, "{\\rtf1 Hello}"); var bad = Path.Combine(d, "broken.docx"); File.WriteAllText(bad, "not a document"); var was = File.ReadAllBytes(a);
        await Converter.Look(); Ok("offers PDF and nothing else", Converter.Can(a) && await Converter.Targets(a) is [{ name: "PDF" }]); App.Shelf.Items.Clear(); async Task<List<string>> Go(string f) { var sw = System.Diagnostics.Stopwatch.StartNew(); var r = await Converter.Go(f, "word-pdf", "PDF"); _log.AppendLine($"      {Path.GetFileName(f)}: {sw.ElapsedMilliseconds} ms  {Converter.Said.GetValueOrDefault(f)}"); return r; }
        var both = await Task.WhenAll(Go(a), Go(rtf)); Ok("a downloaded .docx, and an .rtf at the same time", both.All(m => m.Count == 1 && File.ReadAllText(m[0]).StartsWith("%PDF"))); Ok("keeps the name", Path.GetFileName(both[0].FirstOrDefault()) == "Brief, für Oma (1).pdf"); Ok("on the shelf", App.Shelf.Items.Count == 2);
        var again = await Go(a); Ok("never overwrites", again.Count == 1 && again[0].EndsWith("(1) 2.pdf")); Ok("the original is untouched", File.ReadAllBytes(a).AsSpan().SequenceEqual(was)); Ok("a broken file says why", (await Go(bad)).Count == 0 && Converter.Said.ContainsKey(bad));
        for (int i = 0; i < 40 && Ids().Except(before).Any(); i++) await Wait(250); Ok("no hidden Word stays behind", !Ids().Except(before).Any()); Ok("a Word that was open still is", before.IsSubsetOf(Ids()));
    }
    /// <summary>Reads made-up text from small windows on both monitors, through the dimmed sheets. Not at the same time as "screen", which covers them.</summary>
    static async Task TextTest()
    {
        void Ok(string what, bool ok) => _log.AppendLine((ok ? "ok    " : "FAIL  ") + what); _log.AppendLine("      language: " + (Reader.Language ?? "none")); if (Reader.Language == null) return;
        const string say = "The quick brown fox jumps over 13 lazy dogs.\r\nInvoice 2026-0417, total 1,284.50 EUR\r\nhttps://example.com/fold-a-page"; var (m, _, _) = App.Corner.Where; var prim = System.Windows.Forms.Screen.PrimaryScreen.Bounds; var wins = new List<Window>();
        static string Bare(string t) => string.Concat((t ?? "").Where(c => !char.IsWhiteSpace(c))).ToLowerInvariant(); static double Like(string a, string b) { a = Bare(a); b = Bare(b); var d = new int[a.Length + 1, b.Length + 1]; for (int i = 0; i <= a.Length; i++) d[i, 0] = i; for (int j = 0; j <= b.Length; j++) d[0, j] = j; for (int i = 1; i <= a.Length; i++) for (int j = 1; j <= b.Length; j++) d[i, j] = Math.Min(Math.Min(d[i - 1, j], d[i, j - 1]) + 1, d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1)); return 1 - d[a.Length, b.Length] / (double)Math.Max(1, Math.Max(a.Length, b.Length)); }
        N.RECT Put(string t, double size, Color ink, Color back, int x, int y, int w, int h) { var win = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Topmost = true, Background = Ink.B(back), Width = 10, Height = 10, UseLayoutRounding = true, Content = new TextBlock { Text = t, FontFamily = new("Segoe UI"), FontSize = size, Foreground = Ink.B(ink), Margin = new(8), VerticalAlignment = VerticalAlignment.Center } }; var hw = new System.Windows.Interop.WindowInteropHelper(win).EnsureHandle(); win.Show(); for (int i = 0; i < 2; i++) N.SetWindowPos(hw, -1, x, y, w, h, 0x10); wins.Add(win); return new N.RECT { L = x, T = y, R = x + w, B = y + h }; }
        var tests = new[] { (n: "dark on light", r: Put(say, 14, Colors.Black, Colors.White, m.R - 1000, m.B - 800, 480, 110)), (n: "light on dark, small", r: Put(say, 12, Color.FromRgb(0xD0, 0xD0, 0xD0), Color.FromRgb(0x1E, 0x1E, 0x1E), m.R - 1000, m.B - 670, 480, 100)), (n: "coloured, on the main monitor", r: Put(say, 13, Color.FromRgb(0xF0, 0xB8, 0x4E), Color.FromRgb(0x22, 0x2E, 0x3C), prim.Left + 400, prim.Top + 200, 560, 130)) }; await Wait(400);
        foreach (var (n, r) in tests) { App.Reader.Toggle(false); await Wait(180); bool on = App.Reader.On; var got = await App.Reader.Take(r); double like = Like(say, got); Ok($"{n}: {like:0%}", on && !App.Reader.On && like > .95); if (like < 1) _log.AppendLine("      " + got.Replace("\r\n", " | ")); }
        var words = new[] { "Save", "42", "Ja", "Hi", "€ 9" }; var ones = words.Select((x, i) => Put(x, 13, Colors.Black, Colors.White, m.R - 1000 + i * 70, m.B - 480, 60, 40)).ToList(); var none = Put("", 13, Colors.Black, Colors.SteelBlue, m.R - 900, m.B - 560, 200, 80); var de = Put("Größe ändern: für Übung über die Straße", 14, Colors.Black, Colors.White, m.R - 680, m.B - 560, 330, 50); await Wait(300);
        var short_ = new List<string>(); foreach (var r in ones) short_.Add(await App.Reader.Take(r)); Ok("very short texts: " + string.Join(", ", short_), words.Zip(short_).All(p => Bare(p.First) == Bare(p.Second))); Ok("no text gives nothing", await App.Reader.Take(none) == ""); var u = await App.Reader.Take(de); _log.AppendLine($"      German: {Like("Größe ändern: für Übung über die Straße", u):0%}  {u}");
        App.Reader.Toggle(false); await Wait(100); App.Dropper.Toggle(false); Ok("never together with the colour picker", !App.Dropper.On); App.Reader.Toggle(false); foreach (var w in wins) w.Close(); Ok("no sheet stays behind", !App.Reader.On && Application.Current.Windows.OfType<Window>().All(w => w.Title != "Dogear text reader")); Still(new ClipboardPage(), "page-clipboard-scan.png"); Still(new Reader.Veil(), "veil.png"); Still(new Reader.Veil { Sel = new Rect(60, 180, 300, 120) }, "veil-box.png");
    }
    /// <summary>Moves like a hand, in small steps. After a jump with SetCursorPos, something on this PC (probably LittleBigMouse) swallows the next click.</summary>
    static async Task Glide(int x, int y, int ms)
    {
        N.GetCursorPos(out var a); int n = Math.Max(1, ms / 15); for (int i = 1; i <= n; i++) { N.MoveTo(a.X + (x - a.X) * i / n, a.Y + (y - a.Y) * i / n); await Wait(15); }
        for (int i = 0; i < 10; i++) { N.GetCursorPos(out var p); if (Math.Abs(p.X - x) < 2 && Math.Abs(p.Y - y) < 2) return; N.MoveTo(x, y); await Wait(15); }
    }
    /// <summary>Drags a box with the REAL mouse, three rounds over all monitors, about 15 s; warn the user first. Skips itself while the PC is in use.</summary>
    static async Task DragTest()
    {
        for (int i = 0; i < 80 && N.IdleSeconds() < 3; i++) await Wait(250); if (N.IdleSeconds() < 3) { _log.AppendLine("skip  the PC is in use"); return; }
        N.GetCursorPos(out var old); for (int round = 0; round < 3; round++) foreach (var m in N.Monitors())
        {
            int x = m.R - 700, y = m.B - 700; var win = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Topmost = true, Background = Brushes.White, Width = 10, Height = 10, Content = new TextBlock { Text = "Dragged with a real mouse", FontSize = 15, Foreground = Brushes.Black, Margin = new(12) } };
            var h = new System.Windows.Interop.WindowInteropHelper(win).EnsureHandle(); win.Show(); for (int i = 0; i < 2; i++) N.SetWindowPos(h, -1, x, y, 320, 70, 0x10); await Wait(250);
            App.Reader.Last = null; App.Reader.Toggle(false); await Wait(200); bool on = App.Reader.On; if (on) { await Glide(x + 2, y + 2, 350); await Wait(60); N.Press(true); try { await Glide(x + 316, y + 66, 250); await Wait(40); } finally { N.Press(false); } }
            for (int i = 0; i < 24 && App.Reader.Last == null; i++) await Wait(50); bool gone = !App.Reader.On; if (!gone) App.Reader.Toggle(false); win.Close(); _log.AppendLine((on && gone && App.Reader.Last == "Dragged with a real mouse" ? "ok    " : "FAIL  ") + $"a real drag on the {m.W}x{m.H} monitor at {m.L},{m.T}: {App.Reader.Last}");
        }
        await Glide(old.X, old.Y, 200);
    }
    /// <summary>Folds and crumples real note windows with a pretend hand, then plays thousands of throws on made-up monitors.</summary>
    static async Task PaperTest()
    {
        void Ok(string what, bool ok) => _log.AppendLine((ok ? "ok    " : "FAIL  ") + what); var (m, s, _) = App.Corner.Where; var shots = new List<(BitmapSource b, string n)>();
        BitmapSource Pic(Window w) { var c = (FrameworkElement)w.Content; var g = new DrawingVisual(); double W = Math.Max(420, c.ActualWidth), H = Math.Max(420, c.ActualHeight); using (var dc = g.RenderOpen()) { dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(0x3E, 0x7C, 0x9A), Color.FromRgb(0x1B, 0x1C, 0x20), 0), null, new Rect(0, 0, W, H)); dc.DrawRectangle(new VisualBrush(c) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top }, null, new Rect(0, 0, c.ActualWidth, c.ActualHeight)); } var r = new RenderTargetBitmap((int)W, (int)H, 96, 96, PixelFormats.Pbgra32); r.Render(g); return r; }
        void Sheet(string file) { int n = shots.Count, cols = 4, cell = 420; var g = new DrawingVisual(); using (var dc = g.RenderOpen()) for (int i = 0; i < n; i++) { dc.DrawImage(shots[i].b, new Rect(i % cols * cell, i / cols * cell, shots[i].b.PixelWidth, shots[i].b.PixelHeight)); } var r = new RenderTargetBitmap(cols * cell, (n + cols - 1) / cols * cell, 96, 96, PixelFormats.Pbgra32); r.Render(g); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using var f = File.Create(Path.Combine(_dir, file)); e.Save(f); shots.Clear(); }
        NoteData Note(int tint, string text = "Groceries\nolive oil\n2 lemons\nbread (the dark one)\nand something nice\nfor Saturday") { var d = new NoteData { Text = text, Tint = tint, X = m.R - (int)(1200 * s), Y = m.T + (int)(260 * s) }; App.Notes.All.Add(d); return d; }

        foreach (bool ball in new[] { false, true })
        {
            string what = ball ? "ball" : "plane"; var d = Note(ball ? 1 : 5); var w = App.Notes.Show(d, false); await Wait(250); int hx, hy; void At(double p) { hx = d.X + (int)((8 + (ball ? d.W * .45 : d.W * .46) * p) * s); hy = d.Y + (int)((ball ? d.H - 8 - d.H * .45 * p : d.H / 2) * s); } At(0);
            hx = d.X + (int)(8 * s); hy = d.Y + (int)((ball ? d.H - 8 : d.H / 2) * s); w.Pull(ball, () => (hx, hy), hx, hy); foreach (var p in new[] { .2, .4, .6, .8 }) { At(p); await Wait(420); shots.Add((Pic(w), "")); }
            w.Release(); await Wait(900); Ok($"{what}: let go early and it opens up again", d.Deleted == null && Toy.All.Count == 0 && App.Undo.Items.All(u => u.Note != d) && w.IsVisible); shots.Add((Pic(w), ""));
            At(0); w.Pull(ball, () => (hx, hy), hx, hy); Origami.Frames = 0; var sw = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 40; i++) { At(.2 + .5 * i / 40); await Wait(10); } _log.AppendLine($"      {what}: {Origami.Frames / sw.Elapsed.TotalSeconds:0} pictures a second while pulling"); At(1.1); for (int i = 0; i < 60 && Toy.All.Count == 0; i++) { await Wait(16); if (!ball && d.Deleted != null && shots.Count < 7) shots.Add((Pic(w), "")); }
            await Wait(250); Ok($"{what}: folded, it counts as thrown away and Undo has it", Toy.All.Count == 1 && d.Deleted != null && App.Undo.Items.Count(u => u.Note == d) == 1 && !w.IsVisible); var t = Toy.All[0]; Ok($"{what}: hangs from the hand", t.Held && Math.Abs(t.B.X - hx) < 2 && Math.Abs(t.B.Y - hy) < 2); shots.Add((Pic(t), ""));
            for (int i = 0; i < 25; i++) { hx -= 14; hy -= 5; await Wait(8); } shots.Add((Pic(t), "")); double x0 = t.B.X; t.LetGo(); Origami.Frames = 0; await Wait(350); _log.AppendLine($"      {what}: {Origami.Frames / .35:0} pictures a second in the air"); Ok($"{what}: a throw sends it on its way ({t.B.X - x0:0} px in 0.35 s)", t.B.X < x0 - 150); shots.Add((Pic(t), ""));
            if (ball) { for (int i = 0; i < 700 && !t.B.Still; i++) { await Wait(16); if (i == 40) shots.Add((Pic(t), "")); } shots.Add((Pic(t), "")); var desk = N.Desks().First(k => t.B.X >= k.M.L && t.B.X < k.M.R && t.B.Y >= k.M.T && t.B.Y < k.M.B); Ok("ball: comes to rest on the bottom of a monitor", t.B.Still && Math.Abs(t.B.Y + t.B.R - desk.Work.B) < 2); t.Unfold(); await Wait(600); Ok("ball: double-click gives the note back, nothing left to undo", d.Deleted == null && Toy.All.Count == 0 && App.Undo.Items.All(u => u.Note != d) && App.Notes.Show(d, false).IsVisible); App.Notes.Show(d, false).Close(); }
            else { await Wait(300); App.Notes.Reopen(d); await Wait(500); Ok("plane: Undo gives the note back and the plane goes", d.Deleted == null && Toy.All.Count == 0 && App.Notes.Show(d, false).IsVisible); App.Notes.Show(d, false).Close(); }
            Sheet($"paper-{what}.png");
        }
        // both halves of the fold must be there at every stage
        var plain = Ink.Paper(270, 260, 1, NoteWindow.Tints[1], true, 26, 624, 11); var bad = new List<string>();
        for (int i = 0; i <= 50; i++)
        {
            var v = new DrawingVisual(); using (var dc = v.RenderOpen()) { dc.PushTransform(new TranslateTransform(40, 20)); Origami.Dart(dc, plain, 270, 260, NoteWindow.Tints[1], i / 50.0); } var r = new RenderTargetBitmap(350, 340, 96, 96, PixelFormats.Pbgra32); r.Render(v); var px = new int[350 * 340]; r.CopyPixels(px, 1400, 0); int left = 0, right = 0; for (int k = 0; k < px.Length; k++) if ((px[k] >>> 24) > 128) { if (k % 350 < 175) left++; else right++; }
            if (Math.Abs(left - right) > 60) bad.Add($"{i / 50.0:0.00} ({left}/{right})");
        }
        Ok("the fold is even on both sides at every stage " + string.Join(", ", bad), bad.Count == 0);
        // other shapes and an empty note
        foreach (var (W, H, ball) in new[] { (620.0, 104.0, false), (170.0, 520.0, false), (620.0, 104.0, true), (170.0, 520.0, true) }) { var d = Note(2); d.W = W; d.H = H; var w = App.Notes.Show(d, false); await Wait(150); int x = d.X + 8, y = d.Y + (int)(H * s) - 8; int hx = x, hy = y; w.Pull(ball, () => (hx, hy), x, y); hx += (int)(W * .3 * s); hy -= ball ? (int)(H * .3 * s) : 0; await Wait(420); shots.Add((Pic(w), "")); hx += (int)(W * .3 * s); hy -= ball ? (int)(H * .3 * s) : 0; for (int i = 0; i < 60 && Toy.All.Count == 0; i++) await Wait(16); await Wait(60); shots.Add((Pic(Toy.All[0]), "")); Toy.All[0].LetGo(); Toy.All[0].Vanish(); await Wait(250); }
        Sheet("paper-shapes.png"); var none = Note(0, ""); var nw = App.Notes.Show(none, false); await Wait(150); int ex = none.X + 5, ey = none.Y + 100; nw.Pull(false, () => (ex, ey), ex, ey); ex += 300; for (int i = 0; i < 60 && Toy.All.Count == 0; i++) await Wait(16); Ok("an empty note is simply gone", !App.Notes.All.Contains(none) && Toy.All.Count == 1); Toy.All[0].Unfold(); await Wait(300); Ok("but can still be unfolded", App.Notes.All.Contains(none) && !App.Notes.Forgotten.Contains(none.Id) && none.Deleted == null); App.Notes.Show(none, false).Close();

        // ───── thousands of throws without windows ─────
        static (N.RECT, N.RECT) D(int l, int t, int w, int h, int bar) => (new N.RECT { L = l, T = t, R = l + w, B = t + h }, new N.RECT { L = l, T = t, R = l + w, B = t + h - bar }); var real = N.Desks();
        foreach (var (name, desks) in new[] { ("this PC", real), ("three side by side", [D(-1920, 208, 1920, 1080, 48), D(0, 0, 2560, 1440, 60), D(2560, 156, 1920, 1080, 48)]), ("one above the other", [D(0, 0, 1920, 1080, 0), D(300, 1080, 1920, 1080, 48)]), ("single", new List<(N.RECT, N.RECT)> { D(0, 0, 1920, 1080, 48) }) })
        {
            Body.Desks = () => desks; Body.World = desks; var ramp = Body.Ramp(); int inCorner = 0; var r = new Random(7); int stuck = 0, sunk = 0, lost = 0, nan = 0, crossed = 0; double longest = 0; int left = desks.Min(k => k.Item1.L), right = desks.Max(k => k.Item1.R);
            for (int n = 0; n < 3000; n++)
            {
                var (k, _) = desks[r.Next(desks.Count)]; var b = new Body { Ball = n % 2 == 0, K = n % 3 == 0 ? 1.25 : 1, R = 42 }; b.Place(k.L + 60 + r.NextDouble() * (k.W - 120), k.T + 60 + r.NextDouble() * (k.H - 200)); double a = r.NextDouble() * 6.28, v = r.NextDouble() * r.NextDouble() * 7000, t = 0; double x0 = b.X; b.Throw(Math.Cos(a) * v, Math.Sin(a) * v);
                while (!b.Still && !b.Gone && t < 60) { b.Step(1 / 90.0); t += 1 / 90.0; if (double.IsNaN(b.X + b.Y)) { nan++; break; } if (b.Ball && (b.X < left - 1 || b.X > right + 1)) { lost++; break; } }
                longest = Math.Max(longest, t); if (!b.Still && !b.Gone) stuck++; if (Math.Abs(b.X - x0) > 1920) crossed++; if (b.Still && !desks.Any(q => b.X >= q.Item1.L - 1 && b.X <= q.Item1.R + 1 && Math.Abs(b.Y + (b.Ball ? b.R : b.R * .3) - q.Item2.B) < 3)) sunk++; if (b.Still && name == "this PC" && b.X + b.R > ramp.X - ramp.Size && b.X <= ramp.X && Math.Abs(b.Y - ramp.Y) < 150) inCorner++;
            }
            Ok($"3000 throws, {name}: all come to rest or leave (longest {longest:0} s, {crossed} went over 1920 px); stuck {stuck}, not on a floor {sunk}, lost {lost}, broken {nan}, in Dogear's corner {inCorner}", stuck + sunk + lost + nan + inCorner == 0);
        }
        Body.Desks = N.Desks; Body.World = N.Desks();
    }
    /// <summary>Folds, crumples, throws, catches and unfolds with the REAL mouse, about 10 s on two monitors; warn the user first. Skips itself while the PC is in use.</summary>
    static async Task ThrowTest()
    {
        for (int i = 0; i < 60 && N.IdleSeconds() < 3; i++) await Wait(250); if (N.IdleSeconds() < 3) { _log.AppendLine("skip  the PC is in use"); return; }
        void Ok(string what, bool ok) => _log.AppendLine((ok ? "ok    " : "FAIL  ") + what); N.GetCursorPos(out var old); var desks = N.Desks(); string went = ""; System.Windows.Interop.ComponentDispatcher.ThreadFilterMessage += (ref System.Windows.Interop.MSG g, ref bool _) => { if (g.message is 0x201 or 0x202) { nint to = g.hwnd; went += $" {g.message:x}->{Application.Current.Windows.OfType<Window>().FirstOrDefault(w => new System.Windows.Interop.WindowInteropHelper(w).Handle == to)?.Title ?? N.Class(to)}"; } }; var main = desks.First(d => d.M.L == 0 && d.M.T == 0).M;
        try
        {
            foreach (var m in new[] { App.Corner.Where.mon, main })
            {
                double s = N.ScaleAt(m.L + 50, m.T + 50); string on = $"{m.W}x{m.H}"; NoteData Note() { var d = new NoteData { Text = "Throw me\naway", Tint = 5, X = m.L + m.W / 2, Y = m.T + m.H / 3 }; App.Notes.All.Add(d); App.Notes.Show(d, false); return d; } async Task Up() { N.Press(false); await Wait(30); }
                var a = Note(); await Wait(250); int x = a.X + (int)(7 * s), y = a.Y + (int)(a.H * s / 2); await Glide(x, y, 200); await Wait(60); N.Press(true); await Glide(x + (int)(150 * s), y, 220); for (int i = 0; i < 40 && Toy.All.Count == 0; i++) await Wait(16);
                Ok($"{on}: the left edge folds a plane that follows the pointer", Toy.All.Count == 1 && Toy.All[0].Held && a.Deleted != null); var t = Toy.All.FirstOrDefault(); double x0; if (t != null) for (int k = 0; k < 3; k++) { N.GetCursorPos(out var p); int dir = k == 1 ? 1 : -1; for (int i = 1; i <= 12; i++) { N.MoveTo(p.X + dir * 22 * i, p.Y + 3 * i); await Wait(10); } N.Press(false); await Wait(8); bool eaten = N.LeftDown(); if (eaten) { bool kept = t.Held; N.Press(false); await Wait(8); _log.AppendLine($"      another program swallowed the release (button still down for Windows: {eaten}, plane still held: {kept}, after a second release down: {N.LeftDown()})"); } for (int i = 0; i < 20 && t.Held; i++) await Wait(5); if (eaten) { t.Fling(dir * 1800, 0); } x0 = t.B.X; double v0 = t.B.VX; await Wait(200); Ok($"{on}: a flick throws it, {v0:0} px/s, {t.B.X - x0:0} px in 0.2 s", !t.Held && (t.B.X - x0) * dir > 120); if (k == 2) break; N.GetCursorPos(out p); var tries = new List<string>(); int ignored = 0, swallowed = 0; for (int i = 1; i <= 25 && !t.Held && t.B.Y > m.T + 20 && t.B.X > m.L && t.B.X < m.R; i++) { N.MoveTo(p.X + (int)((t.B.X + t.B.VX * .03 - p.X) * Math.Min(1, i / 8.0)), p.Y + (int)((t.B.Y + t.B.VY * .03 - p.Y) * Math.Min(1, i / 8.0))); await Wait(12); if (i >= 8) { N.GetCursorPos(out var c); var uw = N.WindowFromPoint(c); went = ""; tries.Add($"plane {t.B.X:0},{t.B.Y:0} at {t.B.VX:0} px/s, pointer {c.X},{c.Y}, over {(N.Pid(uw) == (uint)Environment.ProcessId ? "ours" : N.Class(uw))}, open {t.IsVisible}"); N.Press(true); await Wait(8); bool got = N.LeftDown(); for (int j = 0; j < 4 && !t.Held; j++) await Wait(8); tries[^1] += got ? $", press arrived, went to:{went}, front window {N.Class(N.GetForegroundWindow())}" : ", press swallowed before any window saw it"; if (got && !t.Held) ignored++; if (!got && !t.Held) swallowed++; if (!t.Held) N.Press(false); } } if (ignored > 0) foreach (var l in tries.Take(12)) _log.AppendLine("      " + l); if (swallowed > 0) _log.AppendLine($"      {swallowed} presses never arrived"); Ok($"{on}: no press on the flying plane was ignored", ignored == 0); if (!t.Held && !(t.B.Y > m.T + 20 && t.B.X > m.L && t.B.X < m.R)) { _log.AppendLine("      flew out of reach before it was caught"); break; } if (swallowed == 0 || t.Held) Ok($"{on}: caught in the air", t.Held); if (!t.Held) break; await Wait(120); } t?.Vanish(); await Wait(200);
                var b = Note(); await Wait(250); x = b.X + (int)(8 * s); y = b.Y + (int)((b.H - 8) * s); await Glide(x, y, 200); await Wait(60); N.Press(true); await Glide(x + (int)(125 * s), y - (int)(120 * s), 220); for (int i = 0; i < 40 && Toy.All.Count == 0; i++) await Wait(16); t = Toy.All.FirstOrDefault(); Ok($"{on}: the bottom left corner crumples it", t?.B.Ball == true && t.Held && b.Deleted != null); await Up(); if (t == null) continue;
                for (int i = 0; i < 300 && !t.B.Still; i++) await Wait(16); var w = desks.First(d => d.M.L == m.L && d.M.T == m.T).Work; Ok($"{on}: dropped, it lands on the bottom", t.B.Still && Math.Abs(t.B.Y + t.B.R - w.B) < 2);
                await Glide((int)t.B.X, (int)t.B.Y, 200); await Wait(60); N.Press(true); await Wait(60); bool held = t.Held; await Glide((int)t.B.X + 160, (int)t.B.Y - 160, 130); held &= t.Held; await Up(); x0 = t.B.X; await Wait(250); Ok($"{on}: it can be picked up and thrown again", held && !t.Held && t.B.X > x0 + 80);
                for (int i = 0; i < 500 && !t.B.Still; i++) await Wait(16); await Glide((int)t.B.X, m.T + m.H / 2, 200); await Glide((int)t.B.X, (int)t.B.Y, 200); await Wait(60); N.GetCursorPos(out var q); string under = $"ball at {t.B.X:0},{t.B.Y:0} still {t.B.Still}, pointer at {q.X},{q.Y} over {System.Diagnostics.Process.GetProcessById((int)N.Pid(N.WindowFromPoint(q))).ProcessName}, ours {N.Pid(N.WindowFromPoint(q)) == (uint)Environment.ProcessId}"; N.Press(true); await Wait(30); bool one = t.Held; N.Press(false); await Wait(70); N.Press(true); await Wait(30); N.Press(false); await Wait(500); if (b.Deleted != null) _log.AppendLine($"      {under}, first click held it {one}, now at {t.B.X:0},{t.B.Y:0}"); Ok($"{on}: double-click gives the note back", b.Deleted == null && Toy.All.Count == 0 && App.Undo.Items.All(u => u.Note != b)); App.Notes.Show(b, false).Close(); t.Vanish(); await Wait(200);
            }
        }
        finally { N.Press(false); } await Glide(old.X, old.Y, 200);
    }
    /// <summary>File conversion with the real Convert app on throwaway files.</summary>
    static async Task ConvertTest()
    {
        void Ok(string what, bool ok) => _log.AppendLine((ok ? "ok    " : "FAIL  ") + what); var px = new int[225]; for (int i = 0; i < 225; i++) px[i] = i % 15 + i / 15 < 14 ? 0x3E7C9A : 0xC97B63;
        if (!File.Exists(Converter.Exe)) { _log.AppendLine("skip  conversion (Convert isn't installed)"); return; }
        var d = Path.Combine(_dir, "convert, me (1)"); if (Directory.Exists(d)) Directory.Delete(d, true); Directory.CreateDirectory(d); var pic = Path.Combine(d, "Grüße, 1 → 2 (x).png"); var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(BitmapSource.Create(15, 15, 96, 96, PixelFormats.Bgr32, null, px, 60))); using (var f = File.Create(pic)) enc.Save(f);
        var wav = Path.Combine(d, "tone.wav"); using (var w = new BinaryWriter(File.Create(wav))) { int n = 8000; w.Write("RIFF"u8); w.Write(36 + n * 2); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(8000); w.Write(16000); w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(n * 2); for (int i = 0; i < n; i++) w.Write((short)(Math.Sin(i * .3) * 9000)); }
        var md = Path.Combine(d, "note.md"); File.WriteAllText(md, "# Hello\n\ntext"); var bad = Path.Combine(d, "broken.png"); File.WriteAllText(bad, "not a picture"); var dll = Path.Combine(d, "x.dll"); File.WriteAllText(dll, "");
        await Converter.Look(); Ok("knows what it can convert", Converter.Can(pic) && Converter.Can(wav) && Converter.Can(md) && !Converter.Can(dll) && !Converter.Can(d));
        var t = await Converter.Targets(pic); Ok("offers fitting formats, not its own", t.Any(x => x.name == "JPG") && t.All(x => x.name is not ("PNG" or "MP3"))); t = await Converter.Targets(md); _log.AppendLine("      for a .md: " + string.Join(", ", t.Select(x => x.name)));
        App.Shelf.Items.Clear(); foreach (var f in new[] { bad, md, wav, pic }) App.Shelf.AddFile(f);
        var page = new ShelfPage(); page.Shown(); var row = page.GetType().GetMethod("Turn", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); pic = App.Shelf.Items[0]; bad = App.Shelf.Items[3]; row.Invoke(page, [pic]); await Wait(2500); Still(page, "page-shelf-choices.png");
        var made = await Converter.Go(pic, "jpg", "JPG"); Ok("odd file names survive", made.Count == 1 && made[0].EndsWith("Grüße, 1 → 2 (x).jpg") && File.Exists(made[0]) && File.Exists(pic)); Ok("the result is on the shelf", made.Count == 1 && Path.GetFileName(App.Shelf.Items[0]) == Path.GetFileName(made[0]))   /* files from Temp are copied, so only the name is the same */; made = await Converter.Go(pic, "jpg", "JPG"); Ok("never overwrites", made.Count == 1 && !made[0].EndsWith("(x).jpg") && File.Exists(made[0]));
        var going = Converter.Go(wav, "mp3", "MP3"); page.Shown(); bool busy = Converter.Busy.ContainsKey(wav); made = await going; Ok("sound to MP3", busy && made.Count == 1 && new FileInfo(made[0]).Length > 500 && Converter.Busy.Count == 0); made = await Converter.Go(md, "pdf-doc", "PDF"); Ok("Markdown to PDF", made.Count == 1 && File.ReadAllText(made[0]).StartsWith("%PDF"));
        var pages = await Converter.Go(made.FirstOrDefault() ?? "x", "pdf-png", "PNG pages"); Ok("PDF to pictures", pages.Count == 1 && (File.Exists(pages[0]) || Directory.Exists(pages[0]))); made = await Converter.Go(bad, "jpg", "JPG"); Ok("a broken file says why", made.Count == 0 && Converter.Said.ContainsKey(bad)); _log.AppendLine("      " + Converter.Said.GetValueOrDefault(bad)); Still(page, "page-shelf-done.png");
    }
    /// <summary>The Notion link against a pretend Notion. Nothing leaves the PC.</summary>
    static async Task NotionTest()
    {
        void Ok(string what, bool ok) => _log.AppendLine((ok ? "ok    " : "FAIL  ") + what);
        var F = new FakeNotion(); var S = App.Notion; S.Handler = F; var all = App.Notes.All; NoteData Add(string t, int tint = 0) { var n = new NoteData { Text = t, Tint = tint, Filed = true }; all.Add(n); return n; } NoteData Has(string t) => all.FirstOrDefault(n => n.Deleted == null && n.Text.Contains(t));
        var shop = Add("Groceries\r\nolive oil", 1); var plan = Add("Ideas for the garden", 2); Add("Call the plumber", 3); Add("Book list", 4); var longer = Add("Long " + new string('x', 4990)); Add("");
        App.Clips.Add(new Clip { Kind = "text", Text = F.Token, Time = DateTime.Now }, "t");

        await S.Link("wrong"); Ok("wrong token is refused", !S.On && S.Bad && S.L.Token == null);
        F.Hidden = true; await S.Link(F.Token); Ok("asks for the page when it can't find it", !S.On && S.Bad && S.L.Token != null); await S.Link("https://app.notion.com/p/Sticky-notes-" + F.Page.Id.Replace("-", "") + "?pvs=4"); Ok("takes a page link", S.On && !S.Bad); F.Hidden = false;
        Ok("token leaves the clipboard history", App.Clips.All.All(c => c.Text != F.Token)); Ok("notion.dat is encrypted", !System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(Path.Combine(Store.Dir, "notion.dat"))).Contains(F.Token));
        Ok("one page, four columns", F.Page.Kids.Count == 1 && F.Columns.Count() == 4); Ok("every note with text is a card", F.Cards.Count == 5); Ok("cards are spread out", F.Columns.All(c => c.Kids.Any(k => k.Type == "callout")));
        Ok("colour and line breaks", (string)F.Card("Groceries").Data["color"] == "blue_background" && FakeNotion.Text(F.Card("Groceries")) == "Groceries\nolive oil"); Ok("long note arrives whole", FakeNotion.Text(F.Card("Long")).Length == 4995);
        int w = F.Writes; await S.Sync(); await S.Sync(); Ok("nothing changed, nothing written", F.Writes == w && all.Count == 6);

        shop.Text += "\r\nbread"; await S.Sync(); Ok("edit here shows there", FakeNotion.Text(F.Card("Groceries")).EndsWith("bread"));
        F.Retype(F.Card("garden"), "Ideas for the garden\nroses"); await S.Sync(); Ok("edit there shows here", plan.Text == "Ideas for the garden" + Environment.NewLine + "roses"); w = F.Writes; await S.Sync(); Ok("and doesn't bounce back", F.Writes == w);
        F.Type(F.Card("plumber"), "to_do", "before Friday"); await S.Sync(); Ok("lines added with Enter are read", Has("plumber").Text.Contains("☐ before Friday")); Has("plumber").Text = "Call the plumber today"; await S.Sync(); Ok("and replaced by an edit here", F.Card("plumber today") is { Kids.Count: 0 });
        F.Retype(F.Card("Book list"), "Book list: Dune"); Has("Book list").Text = "Book list: Emma"; await S.Sync(); Ok("edited on both sides keeps both", Has("Dune") != null && Has("Emma") != null && F.Card("Dune") != null && F.Card("Emma") != null);
        F.Card("Emma").Data["color"] = "yellow_background"; await S.Sync(); Ok("new colour there shows here", Has("Emma").Tint == 5); shop.Tint = 2; shop.Filed = false; await S.Sync(); Ok("new colour here shows there", (string)F.Card("Groceries").Data["color"] == "green_background");
        F.Type(F.Columns.Last(), "callout", "Written on the phone", "purple_background"); F.Type(F.Columns.Last(), "callout", ""); await S.Sync(); Ok("a new card becomes a filed note", Has("on the phone") is { Filed: true, Tint: 4 }); Ok("an empty card is left alone", all.Count(n => n.Text == "") == 1);

        F.Retype(F.Card("garden"), ""); await S.Sync(); Ok("emptying a card doesn't empty the note", plan.Text.Contains("roses")); F.Retype(F.Cards.First(c => FakeNotion.Text(c) == "" && (string)c.Data["color"] == "green_background"), "Ideas for the garden\nroses, tulips"); await S.Sync(); Ok("and filling it again works", plan.Text.Contains("tulips"));
        int notes = all.Count; F.Bin(F.Card("Groceries")); await S.Sync(); await S.Sync(); Ok("deleting a card keeps the note, off the board", all.Count == notes && shop.Deleted == null && F.Card("Groceries") == null); shop.Text += "\r\nmilk"; await S.Sync(); Ok("until it is edited", F.Card("milk") != null);
        App.Notes.Delete(Has("Emma")); await S.Sync(); Ok("throwing a note away removes the card", F.Card("Emma") == null); all.First(n => n.Text.Contains("Emma")).Deleted = null; await S.Sync(); Ok("undo brings the card back", F.Card("Emma") != null);
        longer.Text = ""; App.Notes.FileAway(longer); await S.Sync(); Ok("an emptied, filed note leaves the board", F.Card("Long") == null && Has("Long") == null);

        var lost = all.ToList(); int cards = F.Cards.Count; all.Clear(); await S.Sync(); Ok("lost notes come back from Notion, no card is lost", F.Cards.Count == cards && Has("milk") != null && Has("Dune") != null); all.Clear(); all.AddRange(lost); S.L.Notes.Clear(); await S.Sync(); Ok("notes with the same text are matched, not doubled", F.Cards.Count == cards && all.Count == lost.Count);
        F.Trashed = true; notes = all.Count; w = F.Writes; await S.Sync(); Ok("page in the bin: says so, touches nothing", S.Bad && all.Count == notes && F.Writes == w); F.Trashed = false; F.Offline = true; await S.Sync(); Ok("offline: says so", S.Bad); F.Offline = false; F.Busy = 2; await S.Sync(); Ok("waits when Notion is busy", !S.Bad);
        var pic = Add("With a picture"); pic.Picture = true; var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create((BitmapSource)App.Media.Art ?? BitmapSource.Create(2, 2, 96, 96, PixelFormats.Bgr32, null, new int[4], 8))); var ms = new MemoryStream(); enc.Save(ms); File.WriteAllBytes(NotesService.PicFile(pic), Store.Lock(ms.ToArray())); await S.Sync(); await S.Sync(); Ok("pictures go along, once", F.Card("With a picture") is { Kids: [{ Type: "image" }] } && F.Sent > ms.Length && F.Sent < ms.Length + 1000);
        F.Bin(F.Page.Kids[0]); await S.Sync(); Ok("a deleted grid is rebuilt with all notes", F.Columns.Count() == 4 && F.Cards.Count == all.Count(n => n.Deleted == null && n.Text != ""));
        void Look(string name) => Still(new SettingsPage(), name);
        Look("notion-linked.png"); notes = all.Count; cards = F.Cards.Count; S.Unlink(); Ok("unlinking keeps everything", all.Count == notes && F.Cards.Count == cards && !S.On); Look("notion-unlinked.png"); await S.Link(F.Token); Ok("linking again doubles nothing", S.On && all.Count == notes && F.Cards.Count == cards);
    }
    static async Task Services()
    {
        void Ok(string what, bool ok) => _log.AppendLine((ok ? "ok    " : "FAIL  ") + what);
        var d = Path.Combine(_dir, "files"); if (Directory.Exists(d)) Directory.Delete(d, true); Directory.CreateDirectory(d); var a = Path.Combine(d, "a.txt"); var b = Path.Combine(d, "b.txt"); File.WriteAllText(b, "x");
        Ok("undo rename", App.Undo.Back(new Undoable { Kind = "renamed", From = a, To = b }) == null && File.Exists(a) && !File.Exists(b)); File.WriteAllText(b, "other"); Ok("undo never overwrites", App.Undo.Back(new Undoable { Kind = "moved", From = b, To = a }) != null && File.ReadAllText(b) == "other");
        var l = Store.Unlock(Store.Lock([1, 2, 3])); Ok("encryption round trip", l.Length == 3); App.Clips.Flush(); Ok("clipboard file is encrypted", !System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(Path.Combine(Store.Dir, "clips.dat"))).Contains("Dinner")); Ok("clipboard reload", new Clips().All.Count == App.Clips.All.Count);
        Ok("search", App.Clips.Find("dinner").Count() == 1); await Wait(10); try { _log.AppendLine($"audio outputs: {Audio.Outputs().Count}, apps with sound: {Audio.Apps().Count}, master readable: {Audio.Master() != null}, mic: {Audio.Master(true) != null}"); } catch (Exception e) { Ok("audio " + e.Message, false); }
        // the watchers, on throwaway files
        var w = Path.Combine(_dir, "watch"); if (Directory.Exists(w)) Directory.Delete(w, true); Directory.CreateDirectory(Path.Combine(w, "sub")); File.WriteAllText(Path.Combine(w, "one.txt"), "1"); File.WriteAllText(Path.Combine(w, "two.txt"), "2"); File.WriteAllText(Path.Combine(w, "three.txt"), "3");
        App.Undo.Items.Clear(); App.Undo.Start(w); var had = System.Diagnostics.Process.GetProcessesByName("charmap").Select(p => p.Id).ToHashSet(); var cm = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("charmap.exe") { WindowStyle = System.Diagnostics.ProcessWindowStyle.Minimized, UseShellExecute = true }); await Wait(4300);
        File.Move(Path.Combine(w, "one.txt"), Path.Combine(w, "uno.txt")); File.Move(Path.Combine(w, "two.txt"), Path.Combine(w, "sub", "two.txt")); Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(Path.Combine(w, "three.txt"), Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin); cm.Kill(); await Wait(3000);
        Undoable Get(string k, string t) => App.Undo.Items.FirstOrDefault(i => i.Kind == k && (t == null || i.Title == t)); var ren = Get("renamed", "uno.txt"); var mov = Get("moved", "two.txt"); var del = App.Undo.Items.FirstOrDefault(i => i.Kind == "deleted" && i.From == Path.Combine(w, "three.txt")); var app = App.Undo.Items.FirstOrDefault(i => i.Kind == "app" && i.Exe.EndsWith("charmap.exe", StringComparison.OrdinalIgnoreCase));
        Ok("notices a rename", ren != null); Ok("notices a move", mov != null); Ok("notices a deletion", del != null); Ok("notices a closed app", app != null); foreach (var u in new[] { ren, mov, del }) if (u != null) App.Undo.Back(u);
        Ok("rename undone", File.Exists(Path.Combine(w, "one.txt"))); Ok("move undone", File.Exists(Path.Combine(w, "two.txt"))); Ok("restored from Recycle Bin", File.Exists(Path.Combine(w, "three.txt")) && del != null && !File.Exists(del.Args)); if (app != null) { App.Undo.Back(app); await Wait(1500); var again = System.Diagnostics.Process.GetProcessesByName("charmap").Where(p => !had.Contains(p.Id)).ToList(); Ok("app reopened", again.Count > 0); foreach (var p in again) p.Kill(); }
        // the clipboard, only if it holds plain text or nothing, and put back afterwards
        try { var o = Clipboard.GetDataObject(); var f = o?.GetFormats(false) ?? []; bool plain = f.All(x => x is "Text" or "UnicodeText" or "System.String" or "Locale" or "OEMText"); if (plain) { string old = f.Length > 0 ? Clipboard.GetText() : null; Ok("copy from history", App.Clips.Copy(App.Clips.Find("dinner").First()) && Clipboard.GetText().StartsWith("Dinner")); if (old == null) Clipboard.Clear(); else Clipboard.SetText(old); } else _log.AppendLine("skip  clipboard write (yours holds more than plain text)"); int n = App.Clips.All.Count; App.Clips.Changed_(); await Wait(700); _log.AppendLine("clipboard read ran, new entries: " + (App.Clips.All.Count - n)); } catch (Exception e) { Ok("clipboard " + e.Message, false); }
    }
    static void Seed()
    {
        App.Set.Private = false;
        var dv = new DrawingVisual(); using (var dc = dv.RenderOpen()) { dc.DrawRectangle(new LinearGradientBrush(Colors.DarkOrange, Colors.MediumVioletRed, 45), null, new Rect(0, 0, 200, 200)); dc.DrawEllipse(Brushes.MidnightBlue, null, new(100, 110), 52, 52); }
        var art = new RenderTargetBitmap(200, 200, 96, 96, PixelFormats.Pbgra32); art.Render(dv); art.Freeze(); App.Media.Fake("Paper Planes at Night", "The Dog-Ears", art);
        if (App.Clips.All.Count == 0) { int i = 0; foreach (var (k, t, ap) in new[] { ("text", "Dinner on Saturday: bring the good olive oil and two lemons", "Notepad"), ("link", "https://example.com/how-to-fold-a-page", "Browser"), ("color", "#F0B84E", "Paint"), ("text", "SELECT name, seen FROM notes ORDER BY seen DESC", "Terminal"), ("files", @"C:\Windows\notepad.exe", "File Explorer"), ("text", "Tracking number 00340 4341 6109", "Mail"), ("text", "Thanks, see you on Monday!", "Chat"), ("link", "https://example.com/paper", "Browser"), ("text", "one more line", "Notepad") }) App.Clips.Add(new Clip { Kind = k, Text = t, App = ap, Files = k == "files" ? [t] : null, Time = DateTime.Now.AddMinutes(-7 * i * i++), Pinned = i == 4 }, t); }
        if (App.Notes.All.Count == 0) { var (m, s, _) = App.Corner.Where; App.Notes.All.Add(new NoteData { Text = "Groceries\nolive oil\n2 lemons\nbread (the dark one)", Tint = 1, X = m.R - (int)(960 * s), Y = m.B - (int)(380 * s) }); App.Notes.All.Add(new NoteData { Text = "Ideas for the garden", Tint = 2, Filed = true, Edited = DateTime.Now.AddDays(-3) }); }
        App.Shelf.Items.Clear(); App.Shelf.Items.AddRange([@"C:\Windows\notepad.exe", @"C:\Windows\Fonts", @"C:\Windows\win.ini"]);
        App.Undo.Seed(new Undoable { Kind = "renamed", Title = "budget 2027.xlsx", Detail = "was “budget.xlsx”", From = "x", Time = DateTime.Now.AddHours(-3) }); App.Undo.Seed(new Undoable { Kind = "deleted", Title = "holiday photos", Detail = "deleted from Pictures", From = "x", Time = DateTime.Now.AddMinutes(-22) }); App.Undo.Seed(new Undoable { Kind = "app", Title = "Notepad", Detail = "shopping.txt", Exe = @"C:\Windows\notepad.exe", Time = DateTime.Now.AddMinutes(-2) });
        App.Blue.Seed(new BtDevice { Id = "1", Name = "Headphones", Audio = true, Connected = true, Battery = 72, Icon = "headphones" }, new BtDevice { Id = "2", Name = "Mouse", Connected = true, Battery = 14, Icon = "mouse" }, new BtDevice { Id = "3", Name = "Living room speaker", Audio = true, Icon = "speaker" }, new BtDevice { Id = "4", Name = "Controller", Icon = "gamepad" });
    }
}
