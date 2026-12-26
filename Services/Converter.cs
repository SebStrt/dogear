using System.Diagnostics;
using System.Text;
namespace Dogear;

/// <summary>Converts files on the shelf with the separately installed Convert app (its --cli mode). Without that app there is no button, only a line on the shelf that says where to get it.</summary>
static class Converter
{
    public const string Site = "https://github.com/newtonstudios/convert/releases/latest";
    public static string Exe = Environment.GetEnvironmentVariable("DOGEAR_CONVERT") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Convert", "Convert.exe");
    /// <summary>What a file is being turned into right now, and what went wrong last.</summary>
    public static readonly Dictionary<string, string> Busy = new(StringComparer.OrdinalIgnoreCase), Said = new(StringComparer.OrdinalIgnoreCase); public static event Action Changed;
    static HashSet<string> _known; static (DateTime, long)? _seen; static int _tries; static Task _asking = Task.CompletedTask;
    /// <summary>Whether Convert was there at the last look.</summary>
    public static bool Here => _seen != null;

    // The usual formats, in the order they are shown. The rarer ones are behind "more…", in Convert's own window.
    static readonly (string id, string name)[] Usual =
    [
        ("mp4-h264", "MP4"), ("webm", "WebM"), ("mov-prores", "MOV"), ("gif", "GIF"), ("mp3", "MP3"), ("m4a", "M4A"), ("wav", "WAV"), ("flac", "FLAC"), ("opus", "Opus"), ("ogg", "OGG"),
        ("jpg", "JPG"), ("png", "PNG"), ("webp", "WebP"), ("pdf-img", "PDF"), ("heic", "HEIC"), ("avif", "AVIF"), ("tiff", "TIFF"), ("gif-img", "GIF"), ("bmp", "BMP"),
        ("pdf-doc", "PDF"), ("docx", "Word"), ("odt", "ODT"), ("rtf", "RTF"), ("txt", "text"), ("html", "HTML"),
        ("pdf-docx", "Word"), ("pdf-txt", "text"), ("pdf-jpg", "JPG pages"), ("pdf-png", "PNG pages"), ("font-woff2", "WOFF2"), ("font-woff", "WOFF"), ("font-desktop", "TTF / OTF"),
    ];
    /// <summary>Convert needs LibreOffice for these. Without it, Word can still make a PDF.</summary>
    public static bool ByWord(string path) => Word.Reads(path) && !Office;
    static bool Office => new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }.Any(p => File.Exists(Path.Combine(Environment.GetFolderPath(p), "LibreOffice", "program", "soffice.exe")));

    /// <summary>At start-up and whenever the shelf opens: is Convert there? That is one look at the file. Convert itself is only asked what it knows, in the background, when it is new or was replaced (three tries, in case it is still being installed).</summary>
    public static Task Look()
    {
        var now = Stamp(); if (now != _seen) { _seen = now; _known = null; _tries = 0; }
        if (now == null) return Task.CompletedTask; if (_tries > 0 && (_known != null || _tries > 2 || !_asking.IsCompleted)) return _asking;
        _tries++; return _asking = Ask(now);
    }
    static (DateTime, long)? Stamp() { try { return File.Exists(Exe) && new FileInfo(Exe) is var f ? (f.LastWriteTimeUtc, f.Length) : null; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; } }
    static async Task Ask((DateTime, long)? about)
    {
        try
        {
            var (code, text) = await Task.Run(() => Run("--list-extensions")); if (_seen != about) return;             // gone or replaced meanwhile
            var l = text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries); if (code != 0 || l.Length == 0) { Log.Write("Convert: no list of file types, code " + code); return; }
            _known = l.Select(x => "." + x.TrimStart('.')).ToHashSet(StringComparer.OrdinalIgnoreCase); Changed?.Invoke();
        }
        catch (Exception e) { Log.Write("Convert: " + e.Message); }
    }
    public static bool Can(string path) => _known?.Contains(Path.GetExtension(path)) == true && File.Exists(path);

    public static async Task<List<(string id, string name)>> Targets(string path)
    {
        if (ByWord(path)) return Word.Here ? [("word-pdf", "PDF")] : [];
        var (code, text) = await Run("--cli", "--targets", path); if (code != 0) return [];
        var ids = text.Split('\n', StringSplitOptions.TrimEntries).ToHashSet(); string own = Path.GetExtension(path).TrimStart('.').ToLowerInvariant() switch { "jpeg" => "jpg", "tif" => "tiff", "htm" => "html", "md" or "markdown" => "", var x => x };
       
        return [.. Usual.Where(t => ids.Contains(t.id) && t.id != own && !(t.id == "gif-img" && own == "gif") && !(t.id is "docx" or "odt" or "rtf" && !Office))];
    }
    /// <summary>The result lands next to the original and on the shelf.</summary>
    public static async Task<List<string>> Go(string path, string id, string name)
    {
        if (Busy.ContainsKey(path)) return []; Busy[path] = name; Said.Remove(path); Changed?.Invoke(); string trouble = null; var made = new List<string>();
        try { if (id == "word-pdf") made.Add(await Word.Pdf(path)); else { var (code, text) = await Run("--cli", id, path); made = Made(text, path); if (code != 0 || made.Count == 0) trouble = Why(text, path); } }
        catch (Exception e) { trouble = e.Message; }
        Busy.Remove(path);
        if (trouble != null) { Log.Write($"Convert to {id}: {trouble}"); Said[path] = trouble; App.After(9000, () => { Said.Remove(path); Changed?.Invoke(); }); }
        foreach (var m in made) App.Shelf.AddFile(m);
        Changed?.Invoke(); if (!App.Demo && !App.Corner.IsOpen) App.Corner.Hint("convert", trouble != null ? "Couldn't convert that" : Path.GetFileName(made[0])); return made;
    }
    public static void Window(string path) { try { Process.Start(new ProcessStartInfo(Exe) { ArgumentList = { path }, UseShellExecute = false }); } catch (Exception e) { Log.Write("Convert: " + e.Message); } }

    /// <summary>Reads "OK   song.wav → song.mp3 (0.11s)", perhaps followed by "saved to FOLDER: …". A page-per-picture PDF gives a folder.</summary>
    static List<string> Made(string text, string path)
    {
        string head = $"OK   {Path.GetFileName(path)} → ", dir = Path.GetDirectoryName(path); var lines = text.Split('\n', StringSplitOptions.TrimEntries); var ok = lines.FirstOrDefault(l => l.StartsWith(head)); if (ok == null) return [];
        if (lines.FirstOrDefault(l => l.StartsWith("saved to ")) is { } moved && moved.LastIndexOf(": ") is > 9 and var c) dir = moved[9..c];
        var names = ok[head.Length..ok.LastIndexOf(" (")]; bool There(string n) => File.Exists(Path.Combine(dir, n)) || Directory.Exists(Path.Combine(dir, n)); if (There(names)) return [Path.Combine(dir, names)];
        var l2 = names.Split(", ").Where(There).Select(n => Path.Combine(dir, n)).ToList(); return l2;
    }
    static string Why(string text, string path) { var l = text.Split('\n', StringSplitOptions.TrimEntries).FirstOrDefault(l => l.StartsWith("FAIL ")); string head = $"FAIL {Path.GetFileName(path)}: "; return l == null ? "that didn't work" : l.StartsWith(head) ? l[head.Length..] : l[5..]; }
    static async Task<(int code, string text)> Run(params string[] args)
    {
        var i = new ProcessStartInfo(Exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8, WorkingDirectory = Path.GetTempPath() }; foreach (var a in args) i.ArgumentList.Add(a);
        using var p = Process.Start(i); var t = await p.StandardOutput.ReadToEndAsync(); await p.WaitForExitAsync(); return (p.ExitCode, t);
    }
}
