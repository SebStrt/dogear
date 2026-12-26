using System.Security.Cryptography;
using System.Text.Json;
namespace Dogear;

static class Log
{
    static readonly object L = new();
    public static void Write(string s)
    {
        try { lock (L) { var f = Path.Combine(Store.Dir, "log.txt"); if (File.Exists(f) && new FileInfo(f).Length > 500_000) File.Delete(f); File.AppendAllText(f, $"{DateTime.Now:s} {s}\n"); } } catch { }
    }
}

/// <summary>Files on this PC. Anything personal is encrypted for the signed-in Windows user (DPAPI).</summary>
static class Store
{
    public static readonly string Dir = Make(Environment.GetEnvironmentVariable("DOGEAR_DATA")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dogear"));
    static string Make(string d) { d = Path.GetFullPath(d); Directory.CreateDirectory(d); return d; }
    public static string Sub(string n) => Make(Path.Combine(Dir, n));

    public static byte[] Lock(byte[] b) => ProtectedData.Protect(b, null, DataProtectionScope.CurrentUser);
    public static byte[] Unlock(byte[] b) => ProtectedData.Unprotect(b, null, DataProtectionScope.CurrentUser);

    public static T Load<T>(string name) where T : new()
    {
        var f = Path.Combine(Dir, name + ".dat");
        try { if (File.Exists(f)) return JsonSerializer.Deserialize<T>(Unlock(File.ReadAllBytes(f))) ?? new T(); }
        catch (Exception e)
        {
            Log.Write($"Could not read {name}: {e.Message}");
            try { File.Copy(f, f + ".bad", true); } catch { }   // never silently lose notes
        }
        return new T();
    }
    public static void Save<T>(string name, T v)
    {
        try
        {
            var f = Path.Combine(Dir, name + ".dat");
            File.WriteAllBytes(f + ".new", Lock(JsonSerializer.SerializeToUtf8Bytes(v)));
            File.Move(f + ".new", f, true);
        }
        catch (Exception e) { Log.Write($"Could not save {name}: {e.Message}"); }
    }
}

sealed class Settings
{
    public bool Private { get; set; } = true;
    public bool SongHints { get; set; } = true;
    public bool BatteryHints { get; set; } = true;
    public bool KeepClips { get; set; } = true;
    public bool Clipped { get; set; }
    public bool MoreKeys { get; set; }
    public bool Folding { get; set; } = true;          // planes, balls and boats
    public bool WhitePaper { get; set; }                // for new notes
    public string Pen { get; set; } = "#8FD18A";        // the pencil colour of your own choice
    public string Tab { get; set; } = "clipboard";
    public void Save() => Store.Save("settings", this);
}
