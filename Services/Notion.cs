using System.Net.Http;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
namespace Dogear;

/// <summary>Saved encrypted as notion.dat, because it holds the token.</summary>
sealed class NotionLink
{
    public string Token { get; set; }
    public string Page { get; set; } public string Url { get; set; } public string Title { get; set; }
    public string Grid { get; set; }                       // the column list that holds the cards
    public List<Linked> Notes { get; set; } = [];
}
/// <summary>Which card belongs to which note, and what both sides looked like when they last agreed.</summary>
sealed class Linked
{
    public string Note { get; set; } public string Block { get; set; }
    public string Mine { get; set; } = ""; public string Theirs { get; set; } = "";
    public int Tint { get; set; } public bool Filed { get; set; }
    public bool Gone { get; set; }                         // taken off the board in Notion; stays off until the note is edited
    public long Pic { get; set; } public string PicBlock { get; set; }
}
sealed class NotionError(int code, string text) : Exception($"{code} {text}") { public readonly int Code = code; }

/// <summary>
/// Mirrors the sticky notes as coloured callouts in columns on ONE Notion page (no page per note), both ways.
/// Nothing that happens in Notion ever deletes a note on this PC. Runs on the UI thread; only the web requests are awaited.
/// </summary>
sealed class NotionService
{
    const string Version = "2026-12-01"; const int Columns = 4; public const string PageName = "Sticky notes", Portal = "https://app.notion.com/developers/connections";
    static readonly string[] Colours = ["gray", "blue", "green", "red", "purple", "brown"];       // same order as NoteWindow.Tints
    sealed class Card { public string Id, Text = ""; public int Tint; public List<string> Kids = []; }

    public NotionLink L = Store.Load<NotionLink>("notion"); public string State = ""; public bool Bad; public event Action Changed;
    public bool On => L.Token != null && L.Page != null;
    public HttpMessageHandler Handler { set => _http = new HttpClient(value) { Timeout = TimeSpan.FromSeconds(40) }; }
    HttpClient _http; readonly DispatcherTimer _soon = new() { Interval = TimeSpan.FromSeconds(3) }, _poll = new() { Interval = TimeSpan.FromSeconds(30) };
    bool _busy, _again; string _seen; int _more;

    public NotionService()
    {
        Handler = new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(10) };
        _soon.Tick += (_, _) => { _soon.Stop(); if (On && Pending()) _ = Sync(); }; _poll.Tick += (_, _) => _ = Look();
    }
    public void Start() { App.Notes.Changed += () => { if (On) { _soon.Stop(); _soon.Start(); } }; _poll.Start(); if (On) _ = Sync(); }
    void Save() => Store.Save("notion", L);
    void Say(string s, bool bad = false) { if (State != s && bad) Log.Write("Notion: " + s); State = s; Bad = bad; Changed?.Invoke(); }
    public static string Norm(string s) => (s ?? "").Replace("\r\n", "\n").Replace('\r', '\n').TrimEnd();

    // ───── linking ─────
    /// <summary>Takes a token, or a link to the page once the token is known. The state line tells how it went.</summary>
    public async Task Link(string typed)
    {
        typed = (typed ?? "").Trim(); if (typed.Length == 0 || _busy) return; string page = null;
        if (typed.Contains("notion.") && Regex.Matches(typed.Split('?')[0].Replace("-", ""), "[0-9a-fA-F]{32}").LastOrDefault() is { } m) page = m.Value;
        if (page == null) { L.Token = typed; L.Page = null; } else if (L.Token == null) { Say("first paste the token, then the page link", true); return; }
        Say("asking Notion…");
        try
        {
            if (page == null)
            {
                var found = (await Call(HttpMethod.Post, "search", new JsonObject { ["query"] = PageName, ["filter"] = new JsonObject { ["property"] = "object", ["value"] = "page" }, ["page_size"] = 100 }))["results"].AsArray();
                page = (string)(found.FirstOrDefault(p => string.Equals(TitleOf(p), PageName, StringComparison.OrdinalIgnoreCase)) ?? (found.Count == 1 ? found[0] : null))?["id"];
                foreach (var c in App.Clips.All.Where(c => c.Text?.Trim() == typed).ToList()) App.Clips.Remove(c);      // the token doesn't belong in the clipboard history
                if (page == null) { Save(); Say($"I can't see a page called “{PageName}”. Paste its link here.", true); return; }
            }
            var p = await Call(HttpMethod.Get, "pages/" + page); page = (string)p["id"];
            if (L.Notes.Count > 0 && L.Grid != null) { try { await Call(HttpMethod.Get, "blocks/" + L.Grid); } catch (NotionError e) when (e.Code == 404) { L.Grid = null; L.Notes.Clear(); } }
            L.Page = page; L.Title = TitleOf(p); L.Url = (string)p["url"]; Save();
        }
        catch (NotionError e) when (e.Code == 401) { L.Token = null; Save(); Say("Notion doesn't accept that token", true); return; }
        catch (NotionError e) when (e.Code == 404) { Say("the connection isn't allowed to see that page yet", true); return; }
        catch (Exception e) { Say("that didn't work: " + e.Message, true); return; }
        await Sync();
    }
    /// <summary>Forgets the token. The page and all notes stay as they are, so linking again picks up where it left off.</summary>
    public void Unlink() { L.Token = null; L.Page = null; _seen = null; Save(); Say(""); }
    static string TitleOf(JsonNode page) => page["properties"] is JsonObject o ? string.Concat(o.Select(x => x.Value).Where(x => (string)x["type"] == "title").SelectMany(x => x["title"].AsArray()).Select(t => (string)t["plain_text"])) : "";

    // ───── when ─────
    /// <summary>One cheap question: did the page change? Notion's clock only shows minutes, so keep reading a little after every change.</summary>
    async Task Look()
    {
        if (!On || _busy) return;
        try { var t = (string)(await Call(HttpMethod.Get, "pages/" + L.Page))["last_edited_time"]; if (t != _seen) { _seen = t; _more = 3; } if (_more > 0 || Bad || Pending()) { _more--; await Sync(); } }
        catch (Exception e) { Trouble(e); }
    }
    bool Pending()
    {
        foreach (var k in L.Notes) if (Find(k.Note) is not { Deleted: null } n || Norm(n.Text) is { Length: > 0 } t && t != k.Mine || !k.Gone && (Tint(n) != k.Tint || n.Filed != k.Filed || PicTime(n) != k.Pic)) return true;
        return Loose().Any();
    }
    static NoteData Find(string id) => App.Notes.All.FirstOrDefault(n => n.Id == id);
    static int Tint(NoteData n) => n.Tint % Colours.Length;
    static long PicTime(NoteData n) { try { return n.Picture ? File.GetLastWriteTimeUtc(NotesService.PicFile(n)).Ticks : 0; } catch { return 0; } }
    IEnumerable<NoteData> Loose() { var known = L.Notes.Select(k => k.Note).ToHashSet(); return App.Notes.All.Where(n => n.Deleted == null && !known.Contains(n.Id) && (Norm(n.Text).Length > 0 || n.Picture)).OrderBy(n => n.Edited).ToList(); }

    public async Task Sync()
    {
        if (!On) return; if (_busy) { _again = true; return; } _busy = true;
        try { do { _again = false; await Round(); } while (_again && On); if (On) Say("in step"); }
        catch (Exception e) { Trouble(e); }
        finally { _busy = false; Save(); }
    }
    void Trouble(Exception e)
    {
        if (!On) return;
        Say(e switch { NotionError { Code: 401 } => "Notion no longer accepts the token", NotionError { Code: 403 } => "the connection may not edit; allow read, insert and update", NotionError { Code: 404 } => "I can't see the page any more", HttpRequestException or TaskCanceledException => "no connection, I'll keep trying", _ => "trouble: " + e.Message }, true);
    }

    // ───── one round ─────
    async Task Round()
    {
        var page = await Call(HttpMethod.Get, "pages/" + L.Page); if ((bool?)page["in_trash"] == true) throw new NotionError(404, "the page is in the bin");
        L.Url = (string)page["url"]; L.Title = TitleOf(page); bool first = L.Notes.Count == 0; await FindGrid();
        var cards = new Dictionary<string, Card>(); var full = new Dictionary<string, double>();
        foreach (var col in await Kids(L.Grid))
        {
            if ((string)col["type"] != "column") continue; string id = (string)col["id"]; full[id] = 0;
            foreach (var b in await Kids(id)) if ((string)b["type"] == "callout") { var c = await Read(b); cards[c.Id] = c; full[id] += Tall(c.Text); }
        }
        int came = 0, both = 0; bool touched = false;

        foreach (var k in L.Notes.ToList())
        {
            var n = Find(k.Note); cards.TryGetValue(k.Block, out var c);
            if (n == null && !App.Notes.Forgotten.Contains(k.Note)) { L.Notes.Remove(k); continue; }           // the PC lost it, so the card below brings it back
            if (n == null || n.Deleted != null) { if (c != null) { await Drop(c.Id); cards.Remove(c.Id); } L.Notes.Remove(k); continue; }
            string mine = Norm(n.Text); if (c == null) { if (mine.Length > 0 && mine != k.Mine) L.Notes.Remove(k); else k.Gone = true; continue; }
            k.Gone = false; bool i = mine != k.Mine && mine.Length > 0, they = c.Text != k.Theirs && c.Text.Length > 0;
            if (they && c.Text == mine) { k.Mine = mine; k.Theirs = c.Text; i = false; }
            else if (they && i) { App.Notes.FromNotion(c.Text, c.Tint); both++; }                                // edited on both sides: keep both
            else if (they) { n.Text = c.Text.Replace("\n", Environment.NewLine); n.Edited = DateTime.Now; k.Mine = k.Theirs = c.Text; App.Notes.Refresh(n); touched = true; }
            if (c.Tint != k.Tint && Tint(n) == k.Tint) { n.Tint = k.Tint = c.Tint; App.Notes.Refresh(n); touched = true; }
            if (i || Tint(n) != k.Tint || n.Filed != k.Filed) await One(n, () => Push(n, k, i ? c : null));
            if (PicTime(n) != k.Pic) await One(n, () => Picture(n, k));
        }
        foreach (var c in cards.Values.Where(c => c.Text.Length > 0 && L.Notes.All(k => k.Block != c.Id)).ToList())
        {
            var n = Loose().FirstOrDefault(x => Norm(x.Text) == c.Text); if (n == null) { n = App.Notes.FromNotion(c.Text, c.Tint); came++; }
            L.Notes.Add(new Linked { Note = n.Id, Block = c.Id, Mine = c.Text, Theirs = c.Text, Tint = c.Tint, Filed = n.Filed, Pic = PicTime(n) }); Save();
        }
        foreach (var n in Loose())
        {
            var col = full.MinBy(x => x.Value).Key; string t = Norm(n.Text); full[col] += Tall(t) + (n.Picture ? 6 : 0);
            await One(n, async () =>
            {
                var r = await Call(HttpMethod.Patch, $"blocks/{col}/children", new JsonObject { ["children"] = new JsonArray(new JsonObject { ["type"] = "callout", ["callout"] = Body(n, t) }), ["position"] = new JsonObject { ["type"] = "start" } });
                var b = r["results"][0]; var k = new Linked { Note = n.Id, Block = (string)b["id"], Mine = t, Theirs = Plain(b["callout"]["rich_text"]), Tint = Tint(n), Filed = n.Filed }; L.Notes.Add(k); Save();
                if (n.Picture) await Picture(n, k);
            });
        }
        if (touched || came + both > 0) App.Notes.Dirty();
        if (!App.Demo && !first && came + both > 0) App.Corner.Hint("notes", both > 0 ? "Edited twice, kept both" : came == 1 ? "A note from Notion" : $"{came} notes from Notion");
    }
    /// <summary>One note Notion refuses must not hold up the others.</summary>
    static async Task One(NoteData n, Func<Task> f) { try { await f(); } catch (NotionError e) when (e.Code is 400 or 404 or 413) { Log.Write($"Notion refused a note: {e.Message}"); } }

    async Task FindGrid()
    {
        if (L.Grid != null) { try { if ((bool?)(await Call(HttpMethod.Get, "blocks/" + L.Grid))["in_trash"] != true) return; } catch (NotionError e) when (e.Code == 404) { } L.Grid = null; }
        foreach (var b in await Kids(L.Page))                    // a board from before: columns with nothing but callouts and blank lines
        {
            if ((string)b["type"] != "column_list") continue; bool ours = true, any = false;
            foreach (var col in await Kids((string)b["id"])) foreach (var x in await Kids((string)col["id"])) { any |= (string)x["type"] == "callout"; ours &= (string)x["type"] == "callout" || (string)x["type"] == "paragraph" && Plain(x["paragraph"]["rich_text"]).Length == 0; }
            if (ours && any) { L.Grid = (string)b["id"]; return; }
        }
        var cols = new JsonArray(); for (int i = 0; i < Columns; i++) cols.Add(new JsonObject { ["type"] = "column", ["column"] = new JsonObject { ["children"] = new JsonArray(new JsonObject { ["type"] = "paragraph", ["paragraph"] = new JsonObject { ["rich_text"] = new JsonArray() } }) } });
        var r = await Call(HttpMethod.Patch, $"blocks/{L.Page}/children", new JsonObject { ["children"] = new JsonArray(new JsonObject { ["type"] = "column_list", ["column_list"] = new JsonObject { ["children"] = cols } }) });
        L.Grid = (string)r["results"][0]["id"]; L.Notes.Clear(); Save();
    }

    // ───── cards ─────
    static double Tall(string t) => 2 + t.Split('\n').Sum(l => 1 + l.Length / 32);
    static JsonObject Body(NoteData n, string text)
    {
        var parts = new JsonArray(); for (int i = 0; i < text.Length;) { int l = Math.Min(2000, text.Length - i); if (i + l < text.Length && char.IsHighSurrogate(text[i + l - 1])) l--; parts.Add(new JsonObject { ["type"] = "text", ["text"] = new JsonObject { ["content"] = text.Substring(i, l) } }); i += l; }
        return new JsonObject { ["rich_text"] = parts, ["color"] = Colours[Tint(n)] + "_background", ["icon"] = new JsonObject { ["type"] = "emoji", ["emoji"] = n.Filed ? "🗂️" : "📌" } };
    }
    /// <summary>Colour and icon always; the text only if it changed here, so formatting made in Notion survives a new colour.</summary>
    async Task Push(NoteData n, Linked k, Card textOver)
    {
        string t = Norm(n.Text); int tint = Tint(n); bool filed = n.Filed; var body = Body(n, t); if (textOver == null) body.Remove("rich_text");
        var r = await Call(HttpMethod.Patch, "blocks/" + k.Block, new JsonObject { ["callout"] = body });
        if (textOver != null) { foreach (var id in textOver.Kids) await Drop(id); k.Mine = t; k.Theirs = Plain(r["callout"]["rich_text"]); }
        k.Tint = tint; k.Filed = filed; Save();
    }
    async Task Picture(NoteData n, Linked k)
    {
        long time = PicTime(n); k.Pic = time;                    // one try per picture, or a refused one would be sent every round
        if (k.PicBlock != null) { await Drop(k.PicBlock); k.PicBlock = null; } if (time == 0) return;
        var bytes = Store.Unlock(File.ReadAllBytes(NotesService.PicFile(n)));
        var up = (string)(await Call(HttpMethod.Post, "file_uploads", new JsonObject { ["filename"] = "note.png", ["content_type"] = "image/png" }))["id"];
        var part = new ByteArrayContent(bytes); part.Headers.ContentType = new("image/png");
        await Call(HttpMethod.Post, $"file_uploads/{up}/send", null, new MultipartFormDataContent { { part, "file", "note.png" } });
        var r = await Call(HttpMethod.Patch, $"blocks/{k.Block}/children", new JsonObject { ["children"] = new JsonArray(new JsonObject { ["type"] = "image", ["image"] = new JsonObject { ["type"] = "file_upload", ["file_upload"] = new JsonObject { ["id"] = up } } }) });
        k.PicBlock = (string)r["results"][0]["id"]; Save();
    }
    async Task Drop(string id) { try { await Call(HttpMethod.Delete, "blocks/" + id); } catch (NotionError e) when (e.Code is 404 or 400) { } }

    async Task<Card> Read(JsonNode b)
    {
        var c = new Card { Id = (string)b["id"] }; var o = b["callout"]; var lines = new List<string>(); if (Plain(o["rich_text"]) is { Length: > 0 } head) lines.Add(head);
        if ((bool?)b["has_children"] == true) await Lines(c.Id, "", lines, c.Kids);       // Enter inside a callout makes a block of its own
        c.Text = Norm(string.Join("\n", lines)); c.Tint = ((string)o["color"] ?? "").Split('_')[0] switch { "blue" => 1, "green" => 2, "red" or "pink" => 3, "purple" => 4, "brown" or "orange" or "yellow" => 5, _ => 0 };
        return c;
    }
    async Task Lines(string id, string indent, List<string> to, List<string> ids)
    {
        foreach (var b in await Kids(id))
        {
            string type = (string)b["type"]; if (type == null || b[type]?["rich_text"] is not JsonArray rt) continue; ids?.Add((string)b["id"]);
            to.Add(indent + type switch { "to_do" => (bool?)b[type]["checked"] == true ? "☑ " : "☐ ", "bulleted_list_item" or "numbered_list_item" => "• ", _ => "" } + Plain(rt));
            if ((bool?)b["has_children"] == true && indent.Length < 6) await Lines((string)b["id"], indent + "  ", to, null);
        }
    }
    static string Plain(JsonNode rich) => Norm(string.Concat(rich.AsArray().Select(t => (string)t["plain_text"] ?? (string)t["text"]?["content"])));

    // ───── the web ─────
    async Task<List<JsonNode>> Kids(string id)
    {
        var l = new List<JsonNode>(); string next = null;
        do { var r = await Call(HttpMethod.Get, $"blocks/{id}/children?page_size=100" + (next == null ? "" : "&start_cursor=" + Uri.EscapeDataString(next))); l.AddRange(r["results"].AsArray()); next = (bool?)r["has_more"] == true ? (string)r["next_cursor"] : null; } while (next != null);
        return l;
    }
    async Task<JsonNode> Call(HttpMethod how, string path, JsonNode body = null, HttpContent raw = null)
    {
        string json = body?.ToJsonString();
        for (int go = 0; ; go++)
        {
            using var q = new HttpRequestMessage(how, "https://api.notion.com/v1/" + path); q.Headers.TryAddWithoutValidation("Authorization", "Bearer " + L.Token); q.Headers.Add("Notion-Version", Version);
            q.Content = raw ?? (json == null ? null : new StringContent(json, Encoding.UTF8, "application/json"));
            using var r = await _http.SendAsync(q); var text = await r.Content.ReadAsStringAsync(); if (r.IsSuccessStatusCode) return JsonNode.Parse(text);
            int code = (int)r.StatusCode; bool later = code is 429 or 529 || code >= 500 && (how == HttpMethod.Get || how == HttpMethod.Delete);
            if (later && go < 3 && raw == null) { await Task.Delay(TimeSpan.FromSeconds(Math.Clamp(r.Headers.RetryAfter?.Delta?.TotalSeconds ?? 1 << go, 0, 60))); continue; }
            string why = null; try { why = (string)JsonNode.Parse(text)["message"]; } catch { } throw new NotionError(code, why ?? r.ReasonPhrase);
        }
    }
}
