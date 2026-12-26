using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
namespace Dogear;

sealed class Undoable
{
    public string Kind;                    // app, folder, deleted, moved, renamed, note
    public string Title, Detail, From, To, Exe, Args, Aumid; public DateTime Time = DateTime.Now; public NoteData Note; public TackData Tack;
}

/// <summary>Remembers closed apps and deleted, moved or renamed files. It never overwrites anything when bringing them back.</summary>
sealed class UndoService
{
    public readonly List<Undoable> Items = []; public event Action Changed;
    readonly List<FileSystemWatcher> _w = []; readonly string _sid = System.Security.Principal.WindowsIdentity.GetCurrent().User?.Value;
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern int SHGetKnownFolderPath(in Guid id, uint f, nint tok, out string path);

    public void Start(string test = null)
    {
        if (App.Demo && test == null) return; _test = test;
        new Thread(WatchApps) { IsBackground = true, Name = "apps" }.Start(); Threads(WatchFiles);
    }
    string _test;
    static void Threads(Action a) => Task.Run(() => { try { a(); } catch (Exception e) { Log.Write("Undo: " + e); } });
    void Push(Undoable u) => App.Ui(() => { Items.Insert(0, u); if (Items.Count > 60) Items.RemoveAt(60); Changed?.Invoke(); });
    public void NoteDeleted(NoteData n) => Push(new Undoable { Kind = "note", Title = n.Text.Trim().Split('\n')[0], Detail = "note thrown away", Note = n });
    /// <summary>The note is back by other means, so there is nothing left to undo.</summary>
    public void Forget(NoteData n) { if (Items.RemoveAll(u => u.Note == n) > 0) Changed?.Invoke(); }
    public void Dropped(TackData t) => Push(new Undoable { Kind = "tack", Title = t.Piece ? "Piece of the screen" : "Pinned picture", Detail = "tack pulled out", Tack = t });
    public void Seed(Undoable u) => Push(u);

    // ───── files ─────
    void WatchFiles()
    {
        _ = SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, 0, out var downloads);
        foreach (var dir in _test != null ? [_test] : new[] { Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), downloads }.Where(d => !string.IsNullOrEmpty(d) && Directory.Exists(d)).Distinct())
            try
            {
                var w = new FileSystemWatcher(dir) { IncludeSubdirectories = true, InternalBufferSize = 65536, NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName };
                w.Renamed += (_, e) => Renamed(e.OldFullPath, e.FullPath); w.Deleted += (_, e) => Gone(e.FullPath); w.Created += (_, e) => Came(e.FullPath); w.EnableRaisingEvents = true; _w.Add(w);
            }
            catch (Exception e) { Log.Write($"Watching a folder failed: {e.Message}"); }
        foreach (var d in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed))
            try
            {
                var bin = Path.Combine(d.RootDirectory.FullName, "$Recycle.Bin", _sid); if (!Directory.Exists(bin)) continue;
                foreach (var f in new DirectoryInfo(bin).EnumerateFiles("$I*").OrderByDescending(f => f.LastWriteTime).Take(12).Reverse()) Binned(f.FullName);
                var w = new FileSystemWatcher(bin, "$I*") { NotifyFilter = NotifyFilters.FileName }; w.Created += (_, e) => Task.Delay(250).ContinueWith(_ => Binned(e.FullPath)); w.EnableRaisingEvents = true; _w.Add(w);
            }
            catch (Exception e) { Log.Write($"Watching the Recycle Bin failed: {e.Message}"); }
        App.Ui(() => { Items.Sort((a, b) => b.Time.CompareTo(a.Time)); Changed?.Invoke(); });
    }
    static readonly Regex Noise = new(@"(^|\\)(~\$|~|\.)|\.(tmp|temp|crdownload|part|partial|download|opdownload|lock|bak|swp|log)$|\\(node_modules|obj|bin|\.git|\.vs|__pycache__)(\\|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    static bool Boring(string p) => Noise.IsMatch(p) || Path.GetFileName(p).Length == 0;
    readonly Dictionary<string, (string path, DateTime t)> _gone = new(StringComparer.OrdinalIgnoreCase); readonly Queue<DateTime> _burst = new();
    bool Flood() { lock (_burst) { var now = DateTime.Now; _burst.Enqueue(now); while (_burst.Count > 0 && now - _burst.Peek() > TimeSpan.FromSeconds(2)) _burst.Dequeue(); return _burst.Count > 25; } }   // a program at work, not you
    void Renamed(string a, string b) { if (!Boring(a) && !Boring(b) && !Flood()) Push(new Undoable { Kind = "renamed", Title = Path.GetFileName(b), Detail = "was “" + Path.GetFileName(a) + "”", From = a, To = b }); }
    void Gone(string p) { if (!Boring(p)) lock (_gone) { _gone[Path.GetFileName(p)] = (p, DateTime.Now); if (_gone.Count > 200) foreach (var k in _gone.Where(x => x.Value.t < DateTime.Now.AddSeconds(-5)).Select(x => x.Key).ToList()) _gone.Remove(k); } }
    void Came(string p)
    {
        if (Boring(p)) return;
        Task.Delay(300).ContinueWith(_ =>
        {   // a move inside one drive is "gone here, new there" with the file's old creation date
            (string path, DateTime t) g; lock (_gone) { if (!_gone.Remove(Path.GetFileName(p), out g)) return; }
            if (DateTime.Now - g.t > TimeSpan.FromSeconds(3) || g.path.Equals(p, StringComparison.OrdinalIgnoreCase) || !(File.Exists(p) || Directory.Exists(p)) || File.Exists(g.path) || Directory.Exists(g.path)) return;
            if (DateTime.Now - File.GetCreationTime(p) < TimeSpan.FromSeconds(4) || Flood()) return;
            Push(new Undoable { Kind = "moved", Title = Path.GetFileName(p), Detail = $"moved from {Path.GetFileName(Path.GetDirectoryName(g.path))} to {Path.GetFileName(Path.GetDirectoryName(p))}", From = g.path, To = p });
        });
    }
    void Binned(string info)
    {
        try
        {
            var b = File.ReadAllBytes(info); if (b.Length < 28) return; long ver = BitConverter.ToInt64(b, 0);
            var when = DateTime.FromFileTime(BitConverter.ToInt64(b, 16)); var path = ver >= 2 ? Encoding.Unicode.GetString(b, 28, (BitConverter.ToInt32(b, 24) - 1) * 2) : Encoding.Unicode.GetString(b, 24, 520).TrimEnd('\0');
            var data = Path.Combine(Path.GetDirectoryName(info), "$R" + Path.GetFileName(info)[2..]); if (!File.Exists(data) && !Directory.Exists(data)) return;
            Push(new Undoable { Kind = "deleted", Title = Path.GetFileName(path), Detail = "deleted from " + Path.GetFileName(Path.GetDirectoryName(path)), From = path, To = data, Args = info, Time = when });
        }
        catch (Exception e) { Log.Write("Recycle Bin: " + e.Message); }
    }

    // ───── apps ─────
    sealed class Win { public string Title, Exe, Args, Aumid; public uint Pid; public List<string> Folders; }
    void WatchApps()
    {
        var known = new Dictionary<nint, Win>(); uint me = (uint)Environment.ProcessId;
        while (true)
        {
            try
            {
                var now = new HashSet<nint>(); bool explorer = false;
                N.EnumWindows((h, _) =>
                {
                    if (!N.IsWindowVisible(h) || N.GetWindow(h, 4) != 0 || ((long)N.GetWindowLongPtrW(h, -20) & 0x80) != 0) return true;
                    var t = N.Title(h); if (t.Length == 0) return true;
                    if (known.TryGetValue(h, out var w)) { w.Title = t; if (w.Folders != null) explorer = true; now.Add(h); return true; }
                    var cls = N.Class(h); if (cls is "Progman" or "WorkerW" or "Windows.UI.Core.CoreWindow" or "Shell_TrayWnd") return true;
                    uint pid = N.Pid(h); if (pid == me || pid == 0) return true;
                    if (cls == "ApplicationFrameWindow")
                    {   // store apps live in a frame that belongs to someone else
                        uint inner = 0; EnumChildWindows(h, (c, _) => { var p = N.Pid(c); if (p != pid) { inner = p; return false; } return true; }, 0); if (inner == 0) return true; pid = inner;
                    }
                    var exe = N.ExePath(pid); if (exe == null) return true;
                    w = new Win { Title = t, Pid = pid, Exe = exe, Aumid = N.Aumid(pid), Args = cls == "CabinetWClass" ? null : N.CommandLine(pid), Folders = cls == "CabinetWClass" ? [] : null };
                    if (w.Folders != null) explorer = true;
                    known[h] = w; now.Add(h); return true;
                }, 0);
                foreach (var h in known.Keys.Where(h => !N.IsWindow(h)).ToList())
                {
                    var w = known[h]; known.Remove(h);
                    if (w.Folders != null) { foreach (var f in w.Folders) Push(new Undoable { Kind = "folder", Title = Path.GetFileName(f.TrimEnd('\\')) is { Length: > 0 } n ? n : f, Detail = "folder window closed", Exe = w.Exe, From = f }); continue; }
                    if (known.Values.Any(o => o.Pid == w.Pid || o.Exe == w.Exe)) continue;            // other windows of it are still open
                    var name = Clips.AppName(w.Exe);
                    Push(new Undoable { Kind = "app", Title = name, Detail = w.Title == name ? "app closed" : w.Title, Exe = w.Exe, Args = w.Args, Aumid = w.Aumid });
                }
                if (explorer) ReadFolders(known);
            }
            catch (Exception e) { Log.Write("Watching apps: " + e.Message); }
            Thread.Sleep(1500);
        }
    }
    [DllImport("user32")] static extern bool EnumChildWindows(nint h, N.EnumProc p, nint l);
    static void ReadFolders(Dictionary<nint, Win> known)
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); dynamic ws = shell.Windows(); var found = new Dictionary<nint, List<string>>();
        for (int i = 0; i < ws.Count; i++) try { dynamic w = ws.Item(i); if (w == null) continue; string url = w.LocationURL; nint h = (nint)(long)w.HWND; if (string.IsNullOrEmpty(url)) continue; var p = new Uri(url).LocalPath; if (!found.TryGetValue(h, out var l)) found[h] = l = []; l.Add(p); } catch { }
        foreach (var (h, l) in found) if (known.TryGetValue(h, out var w) && w.Folders != null) w.Folders = l;
        Marshal.FinalReleaseComObject(ws); Marshal.FinalReleaseComObject(shell);
    }

    // ───── bringing things back ─────
    public string Back(Undoable u)
    {
        string err = null;
        try
        {
            switch (u.Kind)
            {
                case "note": App.Notes.Reopen(u.Note); break;
                case "tack": App.Tacks.Back(u.Tack); break;
                case "folder": Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { u.From }, UseShellExecute = false }); break;
                case "app":
                    if (!string.IsNullOrEmpty(u.Aumid)) Process.Start(new ProcessStartInfo("explorer.exe", "shell:AppsFolder\\" + u.Aumid) { UseShellExecute = false });
                    else Process.Start(new ProcessStartInfo(u.Exe, Rest(u.Args)) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(u.Exe) });
                    break;
                default:
                    if (File.Exists(u.From) || Directory.Exists(u.From)) { err = "something with that name is already there"; break; }
                    bool dir = Directory.Exists(u.To); if (!dir && !File.Exists(u.To)) { err = "it's no longer where it was"; Items.Remove(u); Changed?.Invoke(); break; }
                    Directory.CreateDirectory(Path.GetDirectoryName(u.From)); if (dir) Directory.Move(u.To, u.From); else File.Move(u.To, u.From, false);
                    if (u.Kind == "deleted") try { File.Delete(u.Args); } catch { }
                    break;
            }
        }
        catch (Exception e) { err = e.Message; Log.Write("Undo: " + e.Message); }
        if (err == null) { Items.Remove(u); Changed?.Invoke(); }
        return err;
    }
    static string Rest(string cmd)
    {
        if (string.IsNullOrEmpty(cmd)) return ""; cmd = cmd.Trim();
        if (cmd[0] == '"') { int q = cmd.IndexOf('"', 1); return q < 0 ? "" : cmd[(q + 1)..].Trim(); }
        int e = cmd.IndexOf(".exe", StringComparison.OrdinalIgnoreCase); if (e > 0) return cmd[(e + 4)..].Trim();
        int s = cmd.IndexOf(' '); return s < 0 ? "" : cmd[(s + 1)..].Trim();
    }
    public void Latest() { var u = Items.FirstOrDefault(i => i.Time > DateTime.Now.AddHours(-1)); if (u == null) { App.Corner.Hint("undo", "nothing recent to undo"); return; } var e = Back(u); App.Corner.Hint("undo", e == null ? $"{u.Title} is back" : e); }
}
