using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
namespace Dogear;

sealed class Clip
{
    public string Id { get; set; } = Guid.NewGuid().ToString("n");
    public string Kind { get; set; }           // text, link, color, files, image
    public string Text { get; set; }
    public List<string> Files { get; set; }
    public string Hash { get; set; }
    public string App { get; set; }
    public string Size { get; set; }
    public DateTime Time { get; set; } = DateTime.Now;
    public bool Pinned { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public ImageSource Thumb;
}

/// <summary>Clipboard history: 7 days, encrypted, and never what a password manager marks as private.</summary>
sealed class Clips
{
    public readonly List<Clip> All; public event Action Changed; readonly DispatcherTimer _save;
    public Clips()
    {
        All = Store.Load<List<Clip>>("clips"); Prune();
        _save = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; _save.Tick += (_, _) => Flush();
    }
    public void Flush() { _save.Stop(); Store.Save("clips", All); }
    static string Img(Clip c) => Path.Combine(Store.Sub("clips"), c.Id + ".img");
    void Dirty() { _save.Stop(); _save.Start(); Changed?.Invoke(); }
    void Prune()
    {
        foreach (var c in All.Where(c => !c.Pinned && c.Time < DateTime.Now.AddDays(-7)).Concat(All.Where(c => !c.Pinned).OrderByDescending(c => c.Time).Skip(500)).Distinct().ToList()) Drop(c);
    }
    void Drop(Clip c) { All.Remove(c); if (c.Kind == "image") try { File.Delete(Img(c)); } catch { } }
    public void Remove(Clip c) { Drop(c); Dirty(); }
    public void Clear() { foreach (var c in All.Where(c => !c.Pinned).ToList()) Drop(c); Dirty(); }
    public void Pin(Clip c) { c.Pinned = !c.Pinned; Dirty(); }
    public IEnumerable<Clip> Find(string q) => All.Where(c => string.IsNullOrWhiteSpace(q) || (c.Text ?? "").Contains(q, StringComparison.OrdinalIgnoreCase) || (c.App ?? "").Contains(q, StringComparison.OrdinalIgnoreCase) || c.Kind.StartsWith(q, StringComparison.OrdinalIgnoreCase))
        .OrderByDescending(c => c.Pinned).ThenByDescending(c => c.Time);

    int _seq;
    public void Changed_(int tries = 0)
    {
        if (!App.Set.KeepClips) return;
        int my = ++_seq;
        App.After(tries == 0 ? 60 : 120, () => { if (my != _seq) return; try { Read(); } catch (Exception e) when (e is COMException or ExternalException or OutOfMemoryException) { if (tries < 5) Changed_(tries + 1); else Log.Write("Clipboard busy: " + e.Message); } catch (Exception e) { Log.Write("Clipboard: " + e.Message); } });
    }
    void Read()
    {
        var d = Clipboard.GetDataObject(); if (d == null) return;
        if (d.GetDataPresent("ExcludeClipboardContentFromMonitorProcessing") || d.GetDataPresent("Clipboard Viewer Ignore")) return;
        if (d.GetDataPresent("CanIncludeInClipboardHistory") && d.GetData("CanIncludeInClipboardHistory") is MemoryStream ms && ms.Length >= 4 && ms.ReadByte() == 0) return;
        string app = null; try { var o = N.GetClipboardOwner(); if (o != 0) app = AppName(N.ExePath(N.Pid(o))); } catch { }
        if (app == "Dogear") app = null;
        if (d.GetDataPresent(DataFormats.FileDrop) && d.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
            Add(new Clip { Kind = "files", Files = [.. files], Text = string.Join("\n", files), App = app }, string.Join("|", files));
        else if (d.GetDataPresent(DataFormats.UnicodeText) && d.GetData(DataFormats.UnicodeText) is string t && t.Trim().Length > 0)
        {
            if (t.Length > 400_000) return; var s = t.Trim();
            string kind = Regex.IsMatch(s, @"^#([0-9a-fA-F]{6}|[0-9a-fA-F]{3})$") ? "color" : Regex.IsMatch(s, @"^https?://\S+$") ? "link" : "text";
            Add(new Clip { Kind = kind, Text = t, App = app }, t);
        }
        else if (Clipboard.ContainsImage())
        {
            var img = new FormatConvertedBitmap(Clipboard.GetImage(), PixelFormats.Bgr32, null, 0); img.Freeze();
            Task.Run(() =>
            {
                var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(img)); using var m = new MemoryStream(); enc.Save(m); var b = m.ToArray();
                var c = new Clip { Kind = "image", Text = "Picture", Size = $"{img.PixelWidth} × {img.PixelHeight}", App = app }; File.WriteAllBytes(Img(c), Store.Lock(b));
                App.Ui(() => Add(c, Convert.ToHexString(SHA256.HashData(b))));
            });
        }
    }
    public void Add(Clip c, string raw)
    {
        c.Hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(c.Kind + raw)));
        var old = All.FirstOrDefault(x => x.Hash == c.Hash);
        if (old != null) { old.Time = DateTime.Now; if (c.Kind == "image") try { File.Delete(Img(c)); } catch { } } else All.Add(c);
        Prune(); Dirty();
    }
    public static BitmapSource Decode(byte[] png, int width = 0)
    { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; if (width > 0) b.DecodePixelWidth = width; b.StreamSource = new MemoryStream(png); b.EndInit(); b.Freeze(); return b; }
    public ImageSource Picture(Clip c, int width = 0) { try { return Decode(Store.Unlock(File.ReadAllBytes(Img(c))), width); } catch { return null; } }

    public bool Copy(Clip c)
    {
        for (int i = 0; i < 5; i++)
            try
            {
                var d = new DataObject();
                if (c.Kind == "image") { if (Picture(c) is not BitmapSource b) return false; d.SetImage(b); }
                else if (c.Kind == "files") { var l = new System.Collections.Specialized.StringCollection(); l.AddRange([.. c.Files.Where(f => File.Exists(f) || Directory.Exists(f))]); if (l.Count == 0) return false; d.SetFileDropList(l); }
                else d.SetText(c.Text);
                Clipboard.SetDataObject(d, true); return true;
            }
            catch (COMException) { Thread.Sleep(40); }
        return false;
    }
    /// <summary>Copies it and pastes it into the window you were in before.</summary>
    public void Paste(Clip c)
    {
        if (!Copy(c)) return; var w = App.LastWindow; if (!App.Set.Clipped) App.Corner.Shut();
        if (!N.IsWindow(w)) return; N.SetForegroundWindow(w); App.After(130, () => { if (N.GetForegroundWindow() == w) N.CtrlV(); });
    }
    static readonly Dictionary<string, string> Names = [];
    public static string AppName(string exe)
    {
        if (exe == null) return null; lock (Names) { if (Names.TryGetValue(exe, out var n)) return n; }
        string r; try { var v = System.Diagnostics.FileVersionInfo.GetVersionInfo(exe); r = string.IsNullOrWhiteSpace(v.FileDescription) ? Path.GetFileNameWithoutExtension(exe) : v.FileDescription; } catch { r = Path.GetFileNameWithoutExtension(exe); }
        lock (Names) Names[exe] = r; return r;
    }
}
