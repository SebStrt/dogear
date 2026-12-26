namespace Dogear;

/// <summary>A place to park files. It only remembers where they are; originals never move.</summary>
sealed class Shelf
{
    public readonly List<string> Items; public event Action Changed; public bool DraggingOut;
    public Shelf() { Items = Store.Load<List<string>>("shelf"); }
    static string Own => Store.Sub("shelf");
    public static bool Accepts(IDataObject d) => d.GetDataPresent(DataFormats.FileDrop) || d.GetDataPresent(DataFormats.UnicodeText) || d.GetDataPresent(DataFormats.Bitmap);
    public static DragDropEffects Effect(DragEventArgs e) => e.AllowedEffects.HasFlag(DragDropEffects.Copy) ? DragDropEffects.Copy : e.AllowedEffects.HasFlag(DragDropEffects.Link) ? DragDropEffects.Link : e.AllowedEffects & DragDropEffects.Move;
    public void Add(IDataObject d)
    {
        try
        {
            if (d.GetData(DataFormats.FileDrop) is string[] f) foreach (var p in f) Put(p);
            else if (d.GetData(DataFormats.UnicodeText) is string t && t.Trim().Length > 0)
            {
                bool url = Uri.TryCreate(t.Trim(), UriKind.Absolute, out var u) && u.Scheme.StartsWith("http");
                var name = Path.Combine(Own, Free((url ? u.Host : "Text " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss")) + (url ? ".url" : ".txt")));
                File.WriteAllText(name, url ? $"[InternetShortcut]\r\nURL={t.Trim()}\r\n" : t); Put(name);
            }
            else if (d.GetData(DataFormats.Bitmap) is BitmapSource b)
            { var name = Path.Combine(Own, Free("Picture " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") + ".png")); var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(b)); using (var s = File.Create(name)) enc.Save(s); Put(name); }
        }
        catch (Exception e) { Log.Write("Shelf: " + e.Message); }
        Save();
    }
    static string Free(string n) { var b = Path.GetFileNameWithoutExtension(n); var x = Path.GetExtension(n); for (int i = 2; File.Exists(Path.Combine(Own, n)); i++) n = $"{b} {i}{x}"; return n; }
    void Put(string p)
    {
        // Things in the temp folder disappear on their own, so keep a copy of those.
        if (p.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase) && !p.StartsWith(Own, StringComparison.OrdinalIgnoreCase) && File.Exists(p)) { var c = Path.Combine(Own, Free(Path.GetFileName(p))); File.Copy(p, c); p = c; }
        Items.RemoveAll(i => i.Equals(p, StringComparison.OrdinalIgnoreCase)); Items.Insert(0, p);
    }
    public void AddFile(string p) { Put(p); Save(); }
    public void Remove(string p)
    {
        Items.Remove(p);
        if (Path.GetDirectoryName(p)?.Equals(Own, StringComparison.OrdinalIgnoreCase) == true) try { File.Delete(p); } catch { }   // only our own copies
        Save();
    }
    public void Clear() { foreach (var i in Items.ToList()) Remove(i); }
    void Save() { Store.Save("shelf", Items); Changed?.Invoke(); }
}
