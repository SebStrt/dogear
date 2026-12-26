using System.Diagnostics;
using System.Windows.Threading;
namespace Dogear;

sealed class ClipboardPage : Page
{
    public override string Heading => "Clipboard"; readonly StackPanel _l = new(); readonly TextBox _q; readonly PaperScroll _s; bool _vis; readonly TextBlock _ph = Ink.T("search what you copied", 17, Ink.Dim);
    public ClipboardPage()
    {
        RowDefinitions.Add(new() { Height = new(52) }); RowDefinitions.Add(new());
        _q = new TextBox { Background = Brushes.Transparent, BorderThickness = new(0), Foreground = Ink.Chalk, CaretBrush = Ink.Amber, FontFamily = Ink.Hand, FontWeight = FontWeights.Bold, FontSize = 18, VerticalAlignment = VerticalAlignment.Center, Margin = new(44, 2, 12, 2) };
        var scan = new IconBtn("scan", 40, 27, "Copy text from the screen", () => App.Reader.Toggle(true)) { HorizontalAlignment = HorizontalAlignment.Right }; Children.Add(scan); Children.Add(new IconBtn("snip", 40, 27, "Pin a piece of the screen", () => App.Reader.Toggle(true, true)) { HorizontalAlignment = HorizontalAlignment.Right, Margin = new(0, 0, 40, 0) });
        System.Windows.Automation.AutomationProperties.SetName(_q, "Search clipboard history");
        _q.TextChanged += (_, _) => { _ph.Visibility = _q.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; Fill(); _s.Top(); }; _q.PreviewKeyDown += (_, e) => { if (e.Key == Key.Enter && App.Clips.Find(_q.Text).FirstOrDefault() is { } c) { App.Clips.Paste(c); e.Handled = true; } };
        _ph.Margin = new(47, 0, 0, 0); _ph.IsHitTestVisible = false; var ic = new IconBtn("search", 26, 20) { Color = Ink.Dim, HorizontalAlignment = HorizontalAlignment.Left, Margin = new(11, 0, 0, 0) };
        var box = new RoughBox { Height = 38, Seed = 2, Margin = new(0, 0, 86, 0), VerticalAlignment = VerticalAlignment.Center, Child = new Grid { Children = { ic, _ph, _q } } }; Children.Add(box); _s = new PaperScroll { Content = _l }; SetRow(_s, 1); Children.Add(_s);
        App.Clips.Changed += () => { if (_vis) Fill(); };
    }
    public override void Shown() { _vis = true; Fill(); App.After(60, () => { if (_vis) _q.Focus(); }); }
    public override void Hidden() { _vis = false; _q.Text = ""; _l.Children.Clear(); _s.Top(); }
    void Fill()
    {
        _l.Children.Clear(); int n = 0;
        foreach (var c in App.Clips.Find(_q.Text).Take(80)) { _l.Children.Add(Make(c)); n++; }
        if (n == 0) _l.Children.Add(Empty("clipboard", _q.Text.Length > 0 ? "Nothing like that in here." : App.Set.KeepClips ? "Copy something and it lands here." : "Clipboard history is switched off in the settings."));
    }
    Row Make(Clip c)
    {
        FrameworkElement ic = null; string title = string.Join(" ", (c.Text ?? "").Split((char[])null, 60, StringSplitOptions.RemoveEmptyEntries)); if (title.Length > 160) title = title[..160];
        if (c.Kind == "image") { c.Thumb ??= App.Clips.Picture(c, 96); ic = new Border { Width = 38, Height = 38, CornerRadius = new(3), Background = new ImageBrush(c.Thumb) { Stretch = Stretch.UniformToFill }, RenderTransform = new RotateTransform(-3, 19, 19) }; }
        else if (c.Kind == "color") { Color col; try { col = (Color)ColorConverter.ConvertFromString(c.Text.Trim()); } catch { col = Colors.Gray; } ic = new RoughBox { Width = 34, Height = 34, Fill = Ink.B(col), Stroke = Ink.Chalk, Seed = 4 }; }
        else if (c.Kind == "files") { ic = N.FileIcon(c.Files[0]) is { } s ? Row.Pic(s) : new IconBtn("file", 34, 27); title = c.Files.Count == 1 ? Path.GetFileName(c.Files[0]) : $"{Path.GetFileName(c.Files[0])} and {c.Files.Count - 1} more"; }
        else ic = new IconBtn(c.Kind == "link" ? "link" : "text", 34, 25) { Color = Ink.Dim };
        var r = new Row(ic, title, string.Join("  ·  ", new[] { c.Size, c.App, Ago(c.Time) }.Where(x => !string.IsNullOrEmpty(x)))); r.Cursor = Cursors.Hand;
        r.MouseLeftButtonUp += (_, e) => { if (!e.Handled) r.Flash(App.Clips.Copy(c) ? "copied" : "that file is gone"); };
        r.Tool("paste", "Paste into the window you were in", () => App.Clips.Paste(c)).Tool("star", c.Pinned ? "Don't keep it any longer" : "Keep for good", () => App.Clips.Pin(c), c.Pinned).Tool("trash", "Forget this", () => App.Clips.Remove(c));
        if (c.Kind == "image") r.Tack(() => App.Clips.Picture(c) as BitmapSource); else if (c.Kind == "files" && c.Files.Count == 1 && TackService.IsPicture(c.Files[0])) r.Tack(() => TackService.Load(c.Files[0]));
        if (c.Pinned) { r.Title.Foreground = Ink.Amber; }
        r.ToolTip = new ToolTip { MaxWidth = 460, Content = c.Kind == "image" ? new LazyImage(c) : new TextBlock { Text = c.Text.Length > 1200 ? c.Text[..1200] + "…" : c.Text, TextWrapping = TextWrapping.Wrap, FontFamily = new("Segoe UI"), FontSize = 13 } }; ToolTipService.SetInitialShowDelay(r, 650);
        return r;
    }
    sealed class LazyImage : Image { public LazyImage(Clip c) { MaxHeight = 340; Loaded += (_, _) => Source ??= App.Clips.Picture(c, 420); } }
}

sealed class ShelfPage : Page
{
    public override string Heading => "Shelf"; readonly StackPanel _l = new(); readonly RoughBox _all; readonly IconBtn _clear;
    public ShelfPage()
    {
        RowDefinitions.Add(new()); RowDefinitions.Add(new() { Height = new(52) }); Children.Add(new PaperScroll { Content = _l });
        _all = new RoughBox { Dashed = true, Height = 40, Seed = 8, VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand, Child = Center("drag everything out from here") }; SetRow(_all, 1); Children.Add(_all);
        _clear = new IconBtn("trash", 34, 21, "Empty the shelf (originals stay where they are)", () => App.Shelf.Clear()) { HorizontalAlignment = HorizontalAlignment.Right, Margin = new(0, 0, 8, 0) }; SetRow(_clear, 1); Children.Add(_clear);
        Out(_all, () => [.. App.Shelf.Items]); App.Shelf.Changed += Fill; Converter.Changed += Fill; Fill();
    }
    static TextBlock Center(string s) { var t = Ink.T(s, 16, Ink.Dim); t.HorizontalAlignment = HorizontalAlignment.Center; return t; }
    public override void Shown() { _ = Converter.Look(); Fill(); } public override void Hidden() => _turn = null;
    static Action<string> Web = Open;
    /// <summary>Without Convert: one quiet line, on the second ruled line below the rest.</summary>
    static FrameworkElement Offer(bool middle)
    {
        var t = Ink.T("Dogear can convert files if you install Convert.", 16, Ink.Dim); t.Height = Ink.Line; t.Margin = new(middle ? 0 : 46, Ink.Line, 0, 0); t.HorizontalAlignment = middle ? HorizontalAlignment.Center : HorizontalAlignment.Left; t.Cursor = Cursors.Hand; t.ToolTip = "Opens Convert's download page";
        t.MouseEnter += (_, _) => t.Foreground = Ink.Chalk; t.MouseLeave += (_, _) => t.Foreground = Ink.Dim; t.MouseLeftButtonUp += (_, _) => Web(Converter.Site); return t;
    }
    string _turn; List<(string id, string name)> _into;
    async void Turn(string path) { if (_turn == path) { _turn = null; Fill(); return; } _turn = path; _into = null; Fill(); List<(string, string)> l; try { l = await Converter.Targets(path); } catch (Exception e) { Log.Write("Convert: " + e.Message); l = []; } if (_turn == path) { _into = l; Fill(); } }
    /// <summary>The formats a file can become, as a few small boxes under its row. Always a whole number of ruled lines high.</summary>
    FrameworkElement Choices(string path)
    {
        var w = new WrapPanel { Margin = new(46, 0, 0, 0), Width = 390, HorizontalAlignment = HorizontalAlignment.Left }; void Box(string s, Action a, Brush ink = null) { var b = RoughBox.Button(s, a, double.NaN, s.Length + 2, ink); b.Height = 32; b.Margin = new(0, 3, 8, 4); var t = (TextBlock)b.Child; t.FontSize = 15; t.Margin = new(11, 0, 11, 1); w.Children.Add(b); }
        if (_into == null) w.Children.Add(new Border { Height = 26, Child = Ink.T("let me see…", 16, Ink.Dim) });
        else { if (_into.Count == 0) w.Children.Add(new Border { Height = 39, Margin = new(0, 0, 12, 0), Child = Ink.T(Path.GetExtension(path).ToLowerInvariant() is ".doc" or ".docx" or ".odt" or ".rtf" ? "this one needs Word or LibreOffice" : "nothing that fits", 15, Ink.Dim) }); foreach (var (id, name) in _into) Box(name, () => { _turn = null; _ = Converter.Go(path, id, name); }); if (!Converter.ByWord(path)) Box("more…", () => { _turn = null; Converter.Window(path); Fill(); }, Ink.Amber); }
        w.Measure(new(390, double.PositiveInfinity)); w.Height = Math.Ceiling(w.DesiredSize.Height / 26) * 26; return w;
    }
    static void Out(FrameworkElement f, Func<string[]> what)
    {
        Point p = default; bool armed = false; f.PreviewMouseLeftButtonDown += (_, e) => { if (e.OriginalSource is TackHandle) return; p = e.GetPosition(f); armed = true; }; f.PreviewMouseLeftButtonUp += (_, _) => armed = false;
        f.PreviewMouseMove += (_, e) =>
        {
            if (!armed || e.LeftButton != MouseButtonState.Pressed || (e.GetPosition(f) - p).Length < 7) return; armed = false; var l = what().Where(x => File.Exists(x) || Directory.Exists(x)).ToArray(); if (l.Length == 0) return;
            App.Shelf.DraggingOut = true; try { DragDrop.DoDragDrop(f, new DataObject(DataFormats.FileDrop, l), DragDropEffects.Copy | DragDropEffects.Link); } catch (Exception x) { Log.Write("Drag out: " + x.Message); } finally { App.After(200, () => App.Shelf.DraggingOut = false); }
        };
    }
    void Fill()
    {
        _l.Children.Clear(); _clear.Visibility = _all.Visibility = App.Shelf.Items.Count > 1 ? Visibility.Visible : Visibility.Hidden;
        foreach (var p in App.Shelf.Items)
        {
            var path = p; bool there = File.Exists(p) || Directory.Exists(p); var r = new Row(N.FileIcon(p) is { } s ? Row.Pic(s, 34) : new IconBtn("file", 34, 27), Path.GetFileName(p.TrimEnd('\\')) is { Length: > 0 } n ? n : p, there ? Info(p) : "it's no longer there"); if (Converter.Busy.TryGetValue(p, out var into)) { r.Sub.Text = $"turning it into {into}…"; r.Sub.Foreground = Ink.Amber; } else if (Converter.Said.TryGetValue(p, out var why)) { r.Sub.Text = why; r.Sub.Foreground = Ink.Red; }
            r.Cursor = Cursors.Hand; r.ToolTip = Converter.Said.TryGetValue(p, out var full) ? full : p; ToolTipService.SetInitialShowDelay(r, 900); Out(r, () => [path]); if (Converter.Can(p) && !Converter.Busy.ContainsKey(p)) r.Tool("convert", "Turn it into another format", () => Turn(path), _turn == p); r.MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 2 && !e.Handled) Open(path); };
            r.Tool("app", "Open", () => Open(path)).Tool("folder", "Show in its folder", () => Process.Start("explorer.exe", $"/select,\"{path}\"")).Tool("close", "Take off the shelf", () => App.Shelf.Remove(path)); if (there && TackService.IsPicture(p)) r.Tack(() => TackService.Load(path)); if (!there) r.Opacity = .5; _l.Children.Add(r); if (_turn == p && Converter.Can(p)) _l.Children.Add(Choices(p));
        }
        if (App.Shelf.Items.Count == 0) _l.Children.Add(Empty("shelf", "Drag files into the corner and they wait here until you drag them out again."));
        if (!Converter.Here) _l.Children.Add(Offer(App.Shelf.Items.Count == 0));
    }
    static void Open(string p) { try { Process.Start(new ProcessStartInfo(p) { UseShellExecute = true }); } catch (Exception e) { Log.Write("Open: " + e.Message); } }
    static string Info(string p) { try { if (Directory.Exists(p)) return "folder in " + Path.GetFileName(Path.GetDirectoryName(p)); long b = new FileInfo(p).Length; return (b < 1024 ? $"{b} bytes" : b < 1 << 20 ? $"{b / 1024} KB" : b < 1 << 30 ? $"{b / 1048576.0:0.#} MB" : $"{b / 1073741824.0:0.##} GB") + "  ·  from " + Path.GetFileName(Path.GetDirectoryName(p)); } catch { return ""; } }
}

sealed class UndoPage : Page
{
    public override string Heading => "Undo"; readonly StackPanel _l = new(); bool _vis;
    public UndoPage() { Children.Add(new PaperScroll { Content = _l }); App.Undo.Changed += () => { if (_vis) Fill(); }; }
    public override void Shown() { _vis = true; Fill(); } public override void Hidden() => _vis = false;
    void Fill()
    {
        _l.Children.Clear();
        foreach (var u in App.Undo.Items.ToList())
        {
            FrameworkElement ic = u.Kind switch { "app" when N.FileIcon(u.Exe) is { } s => Row.Pic(s), "note" => new IconBtn("notes", 34, 26), "tack" => new IconBtn("image", 34, 26), "folder" => new IconBtn("folder", 34, 27), "deleted" => new IconBtn("trash", 34, 26), "moved" => new IconBtn("next", 34, 23), "renamed" => new IconBtn("text", 34, 25), _ => new IconBtn("app", 34, 26) };
            Row r = null; r = new Row(ic, u.Title, $"{Ago(u.Time)}  ·  {u.Detail}", null); void Go() { var e = App.Undo.Back(u); if (e != null) r.Flash(e); }
            r.Cursor = Cursors.Hand; r.MouseLeftButtonUp += (_, e) => { if (!e.Handled) Go(); }; r.Tool("undo", u.Kind is "app" or "folder" ? "Open it again" : "Put it back", Go); if (u.From != null) { r.ToolTip = u.From; ToolTipService.SetInitialShowDelay(r, 900); } _l.Children.Add(r);
        }
        if (App.Undo.Items.Count == 0) _l.Children.Add(Empty("undo", "Close an app or lose a file, and you can bring it back from here."));
    }
}

sealed class NotesPage : Page
{
    public override string Heading => "Notes"; readonly StackPanel _l = new(); bool _vis;
    public NotesPage() { Children.Add(new PaperScroll { Content = _l }); App.Notes.Changed += () => { if (_vis) Fill(); }; }
    public override void Shown() { _vis = true; Fill(); } public override void Hidden() => _vis = false;
    void Fill()
    {
        _l.Children.Clear(); var all = App.Notes.All.Where(n => n.Deleted == null).OrderByDescending(n => n.Filed).ThenByDescending(n => n.Edited).ToList();
        foreach (var n in all)
        {
            var lines = n.Text.Trim().Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries); var c = NoteWindow.Tints[n.Tint % NoteWindow.Tints.Length]; var lit = Color.FromRgb((byte)Math.Min(255, c.R * 1.7), (byte)Math.Min(255, c.G * 1.7), (byte)Math.Min(255, c.B * 1.7));
            var r = new Row(new RoughBox { Width = 32, Height = 32, Fill = Ink.B(lit), Seed = n.Tint + 2, RenderTransform = new RotateTransform(-4, 16, 16) }, lines.FirstOrDefault() ?? (n.Picture ? "a picture" : n.Lines.Count > 0 ? "a drawing" : "empty note"), (n.Filed ? "filed away" : "on the screen") + (n.Stack != null ? ", in a stack" : "") + "  ·  " + Ago(n.Edited), () => { if (n.Filed) App.Notes.Reopen(n); else App.Notes.Show(n, false); });
            r.Tool("trash", "Throw away (Undo brings it back)", () => App.Notes.Delete(n)); _l.Children.Add(r);
        }
        if (all.Count == 0) _l.Children.Add(Empty("notes", "Pull the corner until it gives way and it tears off as a note. Drag a note back here to file it."));
    }
}

sealed class SoundPage : Page
{
    public override string Heading => "Sound"; readonly StackPanel _l = new(), _apps = new(), _outs = new(); readonly DispatcherTimer _meter, _scan; Audio.Channel _master; readonly PencilSlider _mv = new() { Seed = 3 }; readonly IconBtn _mm; readonly TextBlock _dev = Ink.T("", 17);
    readonly List<(Audio.Channel c, PencilSlider s, IconBtn m)> _rows = []; string _key; readonly Grid _now = new() { Height = 104 }; readonly TextBlock _title = Ink.T("", 20), _artist = Ink.T("", 16, Ink.Dim); readonly Border _art = new() { Width = 78, Height = 78, CornerRadius = new(3), RenderTransform = new RotateTransform(-3, 39, 39) }; readonly IconBtn _play; bool _open;
    public SoundPage()
    {
        _now.ColumnDefinitions.Add(new() { Width = new(98) }); _now.ColumnDefinitions.Add(new()); _art.HorizontalAlignment = HorizontalAlignment.Left; _art.VerticalAlignment = VerticalAlignment.Center; _now.Children.Add(_art);
        _play = new IconBtn("play", 38, 24, "Play or pause", () => App.Media.Toggle()); var b = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(-8, 0, 0, 0), Children = { new IconBtn("prev", 38, 21, "Previous", () => App.Media.Prev()), _play, new IconBtn("next", 38, 21, "Next", () => App.Media.Next()) } }; var st = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _title, _artist, b } }; SetColumn(st, 1); _now.Children.Add(st); _l.Children.Add(_now);
        _mm = new IconBtn("sound", 36, 24, "Mute everything", () => { if (_master != null) { _master.Muted = !_master.Muted; Pull(); } }); _mv.Changed = v => { if (_master != null) _master.Volume = v; };
        _l.Children.Add(Line(_mm, _mv, _dev, () => { _open = !_open; Outs(); })); _l.Children.Add(_outs); _l.Children.Add(_apps); Children.Add(new PaperScroll { Content = _l });
        _meter = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(55) }; _meter.Tick += (_, _) => { if (_master != null) _mv.Level = Math.Max(_master.Peak, _mv.Level * .8); foreach (var (c, s, _) in _rows) s.Level = Math.Max(c.Peak, s.Level * .8); };
        _scan = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; _scan.Tick += (_, _) => Pull(); App.Media.Changed += Now; Now();
    }
    static Grid Line(FrameworkElement icon, PencilSlider s, TextBlock name, Action click)
    {
        var g = new Grid { Height = 52, Background = Ink.Clear }; g.ColumnDefinitions.Add(new() { Width = new(46) }); g.ColumnDefinitions.Add(new()); icon.HorizontalAlignment = HorizontalAlignment.Left; icon.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(icon);
        name.VerticalAlignment = VerticalAlignment.Top; name.Margin = new(8, 2, 24, 0); s.VerticalAlignment = VerticalAlignment.Bottom; s.Margin = new(0, 0, 8, 1); SetColumn(name, 1); SetColumn(s, 1); g.Children.Add(name); g.Children.Add(s);
        if (click != null) { var d = new IconBtn("down", 26, 15, "Choose where sound plays", click) { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new(0, 0, 8, 0) }; SetColumn(d, 1); g.Children.Add(d); name.Cursor = Cursors.Hand; name.MouseLeftButtonUp += (_, _) => click(); } return g;
    }
    void Now() { bool on = App.Media.Title != null; _now.Visibility = on ? Visibility.Visible : Visibility.Collapsed; if (!on) return; _title.Text = App.Media.Title; _artist.Text = App.Media.Artist; _play.Icon = App.Media.Playing ? "pause" : "play"; _art.Background = App.Media.Art == null ? Ink.Faint : new ImageBrush(App.Media.Art) { Stretch = Stretch.UniformToFill }; _art.Child = App.Media.Art == null ? new IconBtn("song", 40, 34) { Color = Ink.Dim } : null; }
    public override void Shown() { _key = null; _open = false; Outs(); Pull(); _meter.Start(); _scan.Start(); } public override void Hidden() { _meter.Stop(); _scan.Stop(); _rows.Clear(); _apps.Children.Clear(); _master = null; }
    void Outs()
    {
        _outs.Children.Clear(); if (!_open) return;
        foreach (var d in Audio.Outputs()) { var t = Ink.T((d.Default ? "" : "") + d.Name, 16, d.Default ? Ink.Amber : Ink.Chalk); t.Margin = new(8, 0, 0, 2); var g = new Grid { Height = 26, Background = Ink.Clear, Cursor = Cursors.Hand, Margin = new(46, 0, 0, 0), Children = { t } }; g.MouseEnter += (_, _) => g.Background = Ink.Faint; g.MouseLeave += (_, _) => g.Background = Ink.Clear; g.MouseLeftButtonUp += (_, _) => { _open = false; if (!Audio.SetOutput(d.Id)) _dev.Text = "Windows refused to switch"; App.After(250, () => { _key = null; Outs(); Pull(); }); }; _outs.Children.Add(g); }
    }
    void Pull()
    {
        try
        {
            _master = Audio.Master(); if (_master != null) { _dev.Text = _master.Name; if (!_mv.Dragging) _mv.Value = _master.Volume; _mv.Muted = _master.Muted; _mm.Icon = "sound"; _mm.Color = _master.Muted ? Ink.Red : Ink.Chalk; _mm.InvalidateVisual(); } else _dev.Text = "no speakers found";
            var apps = Audio.Apps(); var key = _master?.Name + string.Join("|", apps.Select(a => a.Exe ?? "sys"));
            if (key != _key)
            {
                _key = key; _rows.Clear(); _apps.Children.Clear();
                foreach (var a in apps)
                {
                    var c = a; var s = new PencilSlider { Seed = a.Name.Length + 5 }; var m = new IconBtn("sound", 26, 17, "Mute", null); FrameworkElement ic = a.System ? new IconBtn("bell", 34, 25) : N.FileIcon(a.Exe) is { } i ? Row.Pic(i, 28) : new IconBtn("app", 34, 25); s.Changed = v => { Find(c).Volume = v; }; var g = Line(ic, s, Ink.T(a.Name, 17), null);
                    var mb = new IconBtn("sound", 26, 17, "Mute " + a.Name, () => { var x = Find(c); x.Muted = !x.Muted; Pull(); }) { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new(0, 0, 8, 0) }; SetColumn(mb, 1); g.Children.Add(mb); _apps.Children.Add(g); _rows.Add((a, s, mb));
                }
            }
            for (int i = 0; i < _rows.Count; i++) { var (_, s, m) = _rows[i]; _rows[i] = (apps[i], s, m); if (!s.Dragging) s.Value = apps[i].Volume; bool mu = apps[i].Muted; s.Muted = mu; m.Color = mu ? Ink.Red : Ink.Dim; m.InvalidateVisual(); }
        }
        catch (Exception e) { Log.Write("Mixer: " + e.Message); }
    }
    Audio.Channel Find(Audio.Channel c) => _rows.Select(r => r.c).FirstOrDefault(x => x.Exe == c.Exe && x.System == c.System) ?? c;
}

sealed class BluetoothPage : Page
{
    public override string Heading => "Bluetooth"; readonly StackPanel _l = new(); readonly Tick _on; bool _vis; readonly DispatcherTimer _t; readonly Dictionary<string, string> _say = [];
    public BluetoothPage()
    {
        RowDefinitions.Add(new() { Height = new(52) }); RowDefinitions.Add(new());
        _on = new Tick("Bluetooth is on", true, null) { VerticalAlignment = VerticalAlignment.Center }; _on.Changed = async v => { if (!await App.Blue.SetRadio(v)) _on.On = App.Blue.On == true; };
        var add = RoughBox.Button("add a device", () => { App.Blue.Search(!App.Blue.Searching); Fill(); }, 140, 6); add.HorizontalAlignment = HorizontalAlignment.Right; Children.Add(_on); Children.Add(add);
        var s = new PaperScroll { Content = _l }; SetRow(s, 1); Children.Add(s); App.Blue.Changed += () => { if (_vis) Fill(); }; App.Blue.NearbyChanged += () => { if (_vis) Fill(); }; _t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) }; _t.Tick += (_, _) => App.Blue.Refresh();
    }
    public override void Shown() { _vis = true; Fill(); App.Blue.Refresh(); _t.Start(); } public override void Hidden() { _vis = false; _t.Stop(); if (App.Blue.Searching) App.Blue.Search(false); }
    void Fill()
    {
        _l.Children.Clear(); _on.On = App.Blue.On == true; _on.IsEnabled = App.Blue.On != null;
        if (App.Blue.Searching)
        {
            var h = Ink.T(App.Blue.Nearby.Count == 0 ? "looking around…" : "nearby", 16, Ink.Amber); h.Height = 26; _l.Children.Add(h);
            foreach (var d in App.Blue.Nearby.ToList()) { var r = new Row(new IconBtn(d.Icon, 34, 26), d.Name, _say.GetValueOrDefault(d.Id, "click to pair")); r.Cursor = Cursors.Hand; r.MouseLeftButtonUp += async (_, _) => { Say(d, "pairing…"); var e = await App.Blue.Pair(d, async q => { Say(d, q); if (!q.StartsWith("same")) return true; return MessageBox.Show(q, d.Name, MessageBoxButton.YesNo) == MessageBoxResult.Yes; }); Say(d, e ?? "paired"); if (e == null) App.After(900, () => App.Blue.Search(false)); }; _l.Children.Add(r); }
            var h2 = Ink.T("yours", 16, Ink.Amber); h2.Height = 26; _l.Children.Add(h2);
        }
        foreach (var d in App.Blue.Devices)
        {
            var sub = _say.GetValueOrDefault(d.Id) ?? (d.Connected ? "connected" : d.Audio ? "not connected" : "connects by itself when you switch it on"); var r = new Row(new IconBtn(d.Icon, 36, 28) { Color = d.Connected ? Ink.Amber : Ink.Dim }, d.Name, sub);
            if (d.Battery >= 0) r.Tools.Children.Add(new BatteryPic(d.Battery)); if (d.Audio) { var b = RoughBox.Button(d.Connected ? "let go" : "connect", async () => { Say(d, d.Connected ? "letting go…" : "connecting…"); bool ok = await App.Blue.Connect(d, !d.Connected); _say.Remove(d.Id); if (!ok) { Say(d, "no answer. Is it on and nearby?"); App.After(3500, () => { _say.Remove(d.Id); Fill(); }); } else Fill(); }, 92, d.Name.Length); b.Height = 34; r.Tools.Children.Add(b); }
            r.Always(); _l.Children.Add(r);
        }
        if (App.Blue.Devices.Count == 0) _l.Children.Add(Empty("bluetooth", App.Blue.On == null ? "This PC doesn't seem to have Bluetooth." : "No paired devices yet."));
    }
    void Say(BtDevice d, string s) { _say[d.Id] = s; Fill(); }
    sealed class BatteryPic : FrameworkElement
    {
        readonly int _p; public BatteryPic(int p) { _p = p; Width = 78; Height = 26; Margin = new(0, 0, 8, 0); VerticalAlignment = VerticalAlignment.Center; ToolTip = p + "% battery"; }
        protected override void OnRender(DrawingContext dc)
        {
            var b = _p <= 20 ? Ink.Red : Ink.Chalk; var t = new FormattedText(_p + "%", System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Ink.Hand, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), 15, b, VisualTreeHelper.GetDpi(this).PixelsPerDip); dc.DrawText(t, new(36 - t.Width, 4)); dc.PushTransform(new TranslateTransform(42, 6)); dc.DrawGeometry(null, Ink.P(b, 1.4), Ink.RoughRect(30, 15, 2, 2, .7)); dc.DrawLine(Ink.P(b, 2), new(32, 5), new(32, 10));
            double w = 24 * _p / 100.0; var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(new(4, 11), false, false); int k = 0; for (double x = 5; x <= 3 + w; x += 2) c.LineTo(new(x + 1, k++ % 2 == 0 ? 4 : 11), true, true); } dc.DrawGeometry(null, Ink.P(b, 1.3), g); dc.Pop();
        }
    }
}

sealed class FocusPage : Page
{
    public override string Heading => "Focus"; readonly TextBlock _time = Ink.T("", 64), _state = Ink.T("", 17, Ink.Dim); readonly Ring _ring = new() { Width = 186, Height = 186 }; readonly StackPanel _pick, _run; readonly RoughBox _pause; readonly Tick _mic, _awake, _priv; int _custom = 40; bool _vis;
    public FocusPage()
    {
        var st = new StackPanel(); _time.HorizontalAlignment = _state.HorizontalAlignment = HorizontalAlignment.Center; var mid = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _time, _state } }; st.Children.Add(new Grid { Height = 208, Children = { _ring, mid } });
        _pick = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Height = 52 }; foreach (var m in new[] { 15, 25, 50 }) { var n = m; var b = RoughBox.Button($"{m} min", () => App.Focus.Go(n), 86, m); b.Margin = new(4, 0, 4, 0); _pick.Children.Add(b); }
        RoughBox cu = null; cu = RoughBox.Button("40 min", () => App.Focus.Go(_custom), 86, 9, Ink.Amber); cu.Margin = new(4, 0, 4, 0); cu.ToolTip = "Scroll to change the minutes"; cu.MouseWheel += (_, e) => { _custom = Math.Clamp(_custom + (e.Delta > 0 ? 5 : -5), 5, 180); ((TextBlock)cu.Child).Text = $"{_custom} min"; e.Handled = true; }; _pick.Children.Add(cu);
        _run = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Height = 52 }; _pause = RoughBox.Button("pause", () => App.Focus.Pause(), 100, 3); var more = RoughBox.Button("+ 5 min", () => App.Focus.More(), 100, 4); var stop = RoughBox.Button("stop", () => App.Focus.Stop(), 100, 5, Ink.Red); foreach (var b in new[] { _pause, more, stop }) { b.Margin = new(5, 0, 5, 0); _run.Children.Add(b); }
        st.Children.Add(_pick); st.Children.Add(_run); _mic = new Tick("Microphone muted", false, v => { try { if (Audio.Master(true) is { } m) m.Muted = v; else _mic.On = false; } catch (Exception e) { Log.Write("Mic: " + e.Message); } }); _awake = new Tick("Keep the PC awake", false, Awake.Set); _priv = new Tick("Hide Dogear in screen shares and screenshots", true, v => App.SetPrivate(v)); st.Children.Add(new StackPanel { Margin = new(0, 26, 0, 0), Children = { _mic, _awake, _priv } }); Children.Add(st); App.Focus.Changed += () => { if (_vis) Fill(); };
    }
    public override void Shown() { _vis = true; Fill(); } public override void Hidden() => _vis = false;
    void Fill()
    {
        var f = App.Focus; _pick.Visibility = f.Running ? Visibility.Collapsed : Visibility.Visible; _run.Visibility = f.Running ? Visibility.Visible : Visibility.Collapsed; _time.Text = f.Running ? f.Left.TotalHours >= 1 ? f.Left.ToString(@"h\:mm\:ss") : f.Left.ToString(@"m\:ss") : "ready?"; _time.FontSize = f.Running ? 52 : 40; _state.Text = f.Running ? f.Paused ? "paused" : "keep going" : "the corner curls as time runs out"; _state.MaxWidth = 130; _state.TextWrapping = TextWrapping.Wrap; _state.TextAlignment = TextAlignment.Center; ((TextBlock)_pause.Child).Text = f.Paused ? "go on" : "pause"; _ring.Part = f.Running ? 1 - f.Left / f.Total : 0; _ring.InvalidateVisual();
        try { _mic.On = !App.Demo && Audio.Master(true)?.Muted == true; } catch { } _awake.On = Awake.On; _priv.On = App.Set.Private;
    }
    sealed class Ring : FrameworkElement
    {
        public double Part; protected override void OnRender(DrawingContext dc)
        {
            double c = ActualWidth / 2, r = c - 8; dc.DrawGeometry(null, Ink.P(Ink.B(Ink.ChalkC, .28), 1.6), Ink.Rough(new EllipseGeometry(new Point(c, c), r, r), 3, 1.4, 5, 30)); if (Part <= .002) return; double a = Math.Min(.9995, Part) * Math.PI * 2; var g = new StreamGeometry(); using (var x = g.Open()) { x.BeginFigure(new(c, c - r), false, false); x.ArcTo(new(c + r * Math.Sin(a), c - r * Math.Cos(a)), new(r, r), 0, a > Math.PI, SweepDirection.Clockwise, true, true); }
            dc.DrawGeometry(null, Ink.P(Ink.Amber, 3.4), Ink.Rough(g, 6, 1.6, 5, 26)); dc.DrawGeometry(null, Ink.P(Ink.Amber, 2), Ink.Rough(g, 9, 2, 5, 22));
        }
    }
}

sealed class ColoursPage : Page
{
    public override string Heading => "Colours"; readonly StackPanel _l = new(); string _hex; bool _vis;
    public ColoursPage() { Children.Add(new PaperScroll { Content = _l }); App.Ui(() => App.Colours.Changed += () => { _hex = null; if (_vis) Fill(); }); }
    public override void Shown() { _vis = true; _hex = null; Fill(); } public override void Hidden() => _vis = false;
    void Fill()
    {
        _l.Children.Clear(); var top = new StackPanel { Orientation = Orientation.Horizontal, Height = 52 }; top.Children.Add(RoughBox.Button("pick a colour", () => App.Dropper.Toggle(true), 150, 4, Ink.Amber)); var key = Ink.T(App.Keys.FirstOrDefault(k => k.what == "pick a colour" && k.ok).keys ?? "", 15, Ink.Dim); key.Margin = new(14, 0, 0, 0); top.Children.Add(key); _l.Children.Add(top);
        var all = App.Colours.All; if (all.Count == 0) { _l.Children.Add(Empty("colours", "Pick any colour on the screen. Its code is copied and the paint stays here.")); return; }
        var hex = _hex ??= all[0]; var c = Colours.Of(hex); var g = new Grid { Height = 130 }; g.ColumnDefinitions.Add(new() { Width = new(138) }); g.ColumnDefinitions.Add(new()); g.Children.Add(new Blot(hex, 122)); var st = new StackPanel { Margin = new(0, 26, 0, 0) }; SetColumn(st, 1); g.Children.Add(st);
        foreach (var s in new[] { hex, Colours.Rgb(c), Colours.Hsl(c) })
        {
            var t = Ink.T(s, 18, s == hex ? Ink.Amber : Ink.Chalk); t.Margin = new(4, 0, 0, 0); var r = new Grid { Height = 26, Background = Ink.Clear, Cursor = Cursors.Hand, ToolTip = "Copy this", Children = { t } }; r.MouseEnter += (_, _) => r.Background = Ink.Faint; r.MouseLeave += (_, _) => r.Background = Ink.Clear;
            r.MouseLeftButtonUp += (_, _) => { t.Text = App.Clips.Copy(new Clip { Kind = s == hex ? "color" : "text", Text = s }) ? "copied" : "the clipboard is busy"; App.After(900, () => t.Text = s); }; st.Children.Add(r);
        }
        _l.Children.Add(g); var h = new Grid { Height = 26, Children = { Ink.T("lately", 16, Ink.Amber) } }; h.Children.Add(new IconBtn("trash", 26, 18, "Forget all colours", () => App.Colours.Clear()) { HorizontalAlignment = HorizontalAlignment.Right, Margin = new(0, 0, 8, 0) }); _l.Children.Add(h);
        var w = new WrapPanel(); foreach (var x in all) { var v = x; var b = new Blot(v, 52, () => { _hex = v; Fill(); }); b.ToolTip = v + " (right-click to forget)"; b.MouseRightButtonUp += (_, _) => App.Colours.Remove(v); w.Children.Add(b); } _l.Children.Add(w);
    }
}

sealed class SettingsPage : Page
{
    public override string Heading => "Settings"; readonly StackPanel _l = new(), _n = new(); bool _vis; string _drawn;
    public SettingsPage() { Children.Add(new PaperScroll { Content = _l }); App.Ui(() => App.Notion.Changed += () => { if (_vis) Notion(); }); }
    public override void Hidden() => _vis = false;
    /// <summary>The Notion part: a place to paste the token, or how the link is doing. Redrawn only when something changed, so typing isn't lost.</summary>
    void Notion()
    {
        var N = App.Notion; string now = $"{N.On}|{N.L.Token != null}|{N.State}"; if (now == _drawn) return; _drawn = now; _n.Children.Clear();
        var h = Ink.T("Sticky notes in Notion", 20, Ink.Amber); h.Height = 52; h.Padding = new(0, 22, 0, 0); _n.Children.Add(h);
        void Line(string s, Brush b) { var t = Ink.T(s, 16, b); t.TextWrapping = TextWrapping.Wrap; t.TextTrimming = TextTrimming.None; t.LineHeight = 26; t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; t.VerticalAlignment = VerticalAlignment.Top; _n.Children.Add(t); }
        static void Web(string u) { try { Process.Start(new ProcessStartInfo(u) { UseShellExecute = true }); } catch (Exception e) { Log.Write("Open: " + e.Message); } }
        var row = new StackPanel { Orientation = Orientation.Horizontal, Height = 52 };
        if (N.On)
        {
            Line($"“{N.L.Title}”: {(N.State.Length > 0 ? N.State : "waiting")}", N.Bad ? Ink.Red : Ink.Dim); var o = RoughBox.Button("open in Notion", () => Web(N.L.Url), 160, 3); o.Margin = new(0, 0, 12, 0); row.Children.Add(o);
            var u = RoughBox.Button("unlink", () => N.Unlink(), 100, 6); u.ToolTip = "Your notes stay here and in Notion"; row.Children.Add(u); _n.Children.Add(row); return;
        }
        if (N.State.Length > 0) Line(N.State, N.Bad ? Ink.Red : Ink.Dim); string what = N.L.Token == null ? "paste the token here" : "paste the page link here";
        var ph = Ink.T(what, 16, Ink.Dim); ph.Margin = new(14, 0, 0, 0); ph.IsHitTestVisible = false;
        var box = new PasswordBox { Background = Brushes.Transparent, BorderThickness = new(0), Foreground = Ink.Chalk, CaretBrush = Ink.Amber, FontSize = 16, VerticalAlignment = VerticalAlignment.Center, Margin = new(10, 2, 10, 2) }; System.Windows.Automation.AutomationProperties.SetName(box, what);
        box.PasswordChanged += (_, _) => ph.Visibility = box.Password.Length == 0 ? Visibility.Visible : Visibility.Collapsed; void Go() => _ = N.Link(box.Password); box.PreviewKeyDown += (_, e) => { if (e.Key == Key.Enter) { Go(); e.Handled = true; } };
        row.Children.Add(new RoughBox { Width = 236, Height = 38, Seed = 5, VerticalAlignment = VerticalAlignment.Center, Child = new Grid { Children = { ph, box } } }); var b = RoughBox.Button("link", Go, 72, 4, Ink.Amber); b.Margin = new(10, 0, 0, 0); row.Children.Add(b);
        var g = RoughBox.Button("get one", () => Web(NotionService.Portal), 96, 8); g.Margin = new(10, 0, 0, 0); g.ToolTip = "Opens Notion's page for connections"; row.Children.Add(g); _n.Children.Add(row);
    }
    public override void Shown()
    {
        _vis = true; _drawn = null; Notion();
        _l.Children.Clear(); void Add(string s, bool on, Action<bool> a) => _l.Children.Add(new Tick(s, on, v => { a(v); App.Set.Save(); }));
        Add("Start with Windows", App.AutoStart, v => App.AutoStart = v); Add("Hide Dogear in screen shares and screenshots", App.Set.Private, App.SetPrivate); Add("Remember what I copy (7 days, encrypted)", App.Set.KeepClips, v => App.Set.KeepClips = v); Add("Lift the corner for a new song", App.Set.SongHints, v => App.Set.SongHints = v); Add("Lift the corner for a low battery", App.Set.BatteryHints, v => App.Set.BatteryHints = v); Add("White paper for new notes", App.Set.WhitePaper, v => App.Set.WhitePaper = v); Add("Fold notes into planes, balls and boats", App.Set.Folding, v => { App.Set.Folding = v; App.Notes.Tricks(); });
        _l.Children.Add(_n); var h = Ink.T("Shortcuts", 20, Ink.Amber); h.Height = 52; h.Padding = new(0, 22, 0, 0); _l.Children.Add(h); foreach (var (k, t, ok) in App.Keys) { var g = new Grid { Height = 26 }; var a = Ink.T(k, 16); var b = Ink.T(ok ? t : t + " (taken by another app)", 16, ok ? Ink.Dim : Ink.Red); b.Margin = new(150, 0, 0, 0); g.Children.Add(a); g.Children.Add(b); _l.Children.Add(g); }
        var row = new StackPanel { Orientation = Orientation.Horizontal, Height = 78 }; var c = RoughBox.Button("forget all copies", null, 170, 4); c.Click = () => { App.Clips.Clear(); ((TextBlock)c.Child).Text = "forgotten"; }; c.ToolTip = "Pinned ones stay"; c.Margin = new(0, 0, 12, 0); row.Children.Add(c); row.Children.Add(RoughBox.Button("quit Dogear", () => App.Quit(), 130, 7, Ink.Red)); _l.Children.Add(row);
    }
}
