using System.Diagnostics;
namespace Dogear;

/// <summary>
/// Word, ODT and RTF files to PDF with the installed Microsoft Word, in a hidden Word of its own. Macros stay off and the original is opened read-only.
/// If the user opens a document meanwhile, Windows may hand it to that hidden Word; then it is shown and left running instead of closed.
/// </summary>
static class Word
{
    static readonly SemaphoreSlim One = new(1, 1);
    public static bool Here => Type.GetTypeFromProgID("Word.Application") != null;
    public static bool Reads(string path) => Path.GetExtension(path).ToLowerInvariant() is ".doc" or ".docx" or ".odt" or ".rtf";

    public static async Task<string> Pdf(string path)
    {
        await One.WaitAsync();
        try
        {
            var before = Ids(); var done = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously); var tmp = Path.Combine(Path.GetTempPath(), "dogear-" + Guid.NewGuid().ToString("n") + ".pdf");
            var t = new Thread(() => { try { Print(path, tmp); done.TrySetResult(null); } catch (Exception e) { done.TrySetException(e); } }) { IsBackground = true, Name = "word" }; t.SetApartmentState(ApartmentState.STA); t.Start();
            try
            {
                if (await Task.WhenAny(done.Task, Task.Delay(TimeSpan.FromMinutes(2))) != done.Task) { Clear(before); throw new IOException("Word didn't answer"); }
                try { await done.Task; } catch (COMException e) { Log.Write("Word: " + e.Message); throw new IOException("Word couldn't open this file. Is it damaged or protected by a password?"); }
                return Keep(tmp, path);
            }
            finally { try { File.Delete(tmp); } catch { } }
        }
        finally { One.Release(); }
    }
    static void Print(string path, string pdf)
    {
        dynamic app = Activator.CreateInstance(Type.GetTypeFromProgID("Word.Application")), doc = null;
        try
        {
            app.Visible = false; app.DisplayAlerts = 0; app.AutomationSecurity = 3;                       // no questions, no macros
            // The made-up password only matters for protected files: it makes Word fail instead of asking.
            doc = app.Documents.Open(FileName: path, ConfirmConversions: false, ReadOnly: true, AddToRecentFiles: false, PasswordDocument: "-", Visible: false);
            doc.ExportAsFixedFormat(OutputFileName: pdf, ExportFormat: 17, OpenAfterExport: false);
        }
        finally
        {
            try { if (doc != null) doc.Close(SaveChanges: 0); } catch (Exception e) { Log.Write("Word, closing: " + e.Message); }
            try { if (app.Documents.Count > 0) app.Visible = true; else app.Quit(SaveChanges: 0); } catch (Exception e) { Log.Write("Word, quitting: " + e.Message); }
            if (doc != null) Marshal.FinalReleaseComObject(doc); Marshal.FinalReleaseComObject(app);
        }
    }
    /// <summary>Next to the original under a free name, or on the shelf only if that folder can't be written to.</summary>
    static string Keep(string tmp, string path)
    {
        foreach (var dir in new[] { Path.GetDirectoryName(path), Store.Sub("shelf") })
            for (int i = 1; i < 1000; i++)
            {
                var to = Path.Combine(dir, Path.GetFileNameWithoutExtension(path) + (i == 1 ? "" : " " + i) + ".pdf"); if (File.Exists(to)) continue;
                try { File.Copy(tmp, to, false); return to; } catch (IOException) when (File.Exists(to)) { } catch (Exception e) when (e is UnauthorizedAccessException or IOException) { break; }
            }
        throw new IOException("the PDF couldn't be saved");
    }
    static HashSet<int> Ids() => [.. Process.GetProcessesByName("WINWORD").Select(p => p.Id)];
    /// <summary>Ends a Word that hangs, but only one that appeared for us and shows no window.</summary>
    static void Clear(HashSet<int> before) { foreach (var p in Process.GetProcessesByName("WINWORD")) try { if (!before.Contains(p.Id) && p.MainWindowHandle == 0 && N.CommandLine((uint)p.Id)?.Contains("/Automation", StringComparison.OrdinalIgnoreCase) == true) p.Kill(); } catch { } }
}
