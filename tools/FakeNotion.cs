using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json.Nodes;
namespace Dogear;

/// <summary>A pretend Notion in memory for the self-test, with the rules of the real one that matter here.</summary>
sealed class FakeNotion : HttpMessageHandler
{
    public sealed class B { public string Id = Guid.NewGuid().ToString(), Type; public JsonObject Data; public List<B> Kids = []; public B Up; }
    public readonly B Page = new() { Type = "page" }; public readonly Dictionary<string, B> All = []; public int Calls, Writes, Busy, Sent; public bool Trashed, Offline, Hidden; public string Token = "ntn_test"; public DateTime Edited = new(2026, 12, 25, 12, 0, 0);
    public FakeNotion() => All[Page.Id] = Page;
    public IEnumerable<B> Columns => Page.Kids.Where(b => b.Type == "column_list").SelectMany(l => l.Kids);
    public List<B> Cards => Columns.SelectMany(c => c.Kids).Where(b => b.Type == "callout").ToList();
    public static string Text(B b) => string.Concat(b.Data["rich_text"].AsArray().Select(t => (string)t["plain_text"]));
    public B Card(string has) => Cards.FirstOrDefault(c => Text(c).Contains(has));
    static JsonArray Rich(string s) => [new JsonObject { ["type"] = "text", ["text"] = new JsonObject { ["content"] = s }, ["plain_text"] = s }];
    public B Type(B under, string type, string text, string color = "default") { var b = new B { Type = type, Up = under, Data = new JsonObject { ["rich_text"] = Rich(text), ["color"] = color } }; under.Kids.Add(b); All[b.Id] = b; Touch(); return b; }
    public void Retype(B b, string text) { b.Data["rich_text"] = Rich(text); Touch(); }
    public void Bin(B b) { b.Up.Kids.Remove(b); foreach (var k in b.Kids.ToList()) Bin(k); All.Remove(b.Id); Touch(); }
    void Touch() => Edited = Edited.AddMinutes(1);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage q, CancellationToken stop)
    {
        Calls++; await Task.Delay(1, stop); if (Offline) throw new HttpRequestException("offline");
        if (Busy > 0) { Busy--; var r = Answer(429, new JsonObject { ["message"] = "slow down" }); r.Headers.RetryAfter = new(TimeSpan.Zero); return r; }
        if (q.Headers.GetValues("Authorization").First() != "Bearer " + Token) return Answer(401, new JsonObject { ["message"] = "API token is invalid." });
        if (!q.Headers.Contains("Notion-Version")) return Answer(400, new JsonObject { ["message"] = "no version" });
        var p = q.RequestUri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).Skip(1).ToArray(); if (p[^1] == "send") { Sent += (await q.Content.ReadAsByteArrayAsync(stop)).Length; return Answer(200, new JsonObject { ["id"] = p[1] }); }
        var body = q.Content == null ? null : JsonNode.Parse(await q.Content.ReadAsStringAsync(stop)); if (q.Method != HttpMethod.Get && p[0] != "search") Writes++;
        try { return Answer(200, Do(q, p, body)); } catch (KeyNotFoundException) { return Answer(404, new JsonObject { ["message"] = "Could not find it." }); } catch (InvalidOperationException e) { return Answer(400, new JsonObject { ["message"] = e.Message }); }
    }
    static HttpResponseMessage Answer(int code, JsonNode n) => new((HttpStatusCode)code) { Content = new StringContent(n.ToJsonString(), Encoding.UTF8, "application/json") };
    JsonObject PageJson() => new() { ["id"] = Page.Id, ["object"] = "page", ["in_trash"] = Trashed, ["url"] = "https://app.notion.com/p/" + Page.Id, ["last_edited_time"] = Edited.ToString("s") + "Z", ["properties"] = new JsonObject { ["title"] = new JsonObject { ["type"] = "title", ["title"] = Rich("Sticky notes") } } };
    static JsonObject Json(B b) => new() { ["id"] = b.Id, ["type"] = b.Type, ["in_trash"] = false, ["has_children"] = b.Kids.Count > 0, [b.Type] = b.Data?.DeepClone() ?? new JsonObject() };

    JsonNode Do(HttpRequestMessage q, string[] p, JsonNode body)
    {
        if (p[0] == "search") return new JsonObject { ["results"] = Hidden ? new JsonArray() : new JsonArray(PageJson()) };
        if (p[0] == "file_uploads") return new JsonObject { ["id"] = Guid.NewGuid().ToString() };
        if (p[0] == "pages") return p[1].Replace("-", "") == Page.Id.Replace("-", "") ? PageJson() : throw new KeyNotFoundException();
        var b = All[p[1]]; if (Trashed) throw new KeyNotFoundException();
        if (p.Length == 2)
        {
            if (q.Method == HttpMethod.Get) return Json(b); if (q.Method == HttpMethod.Delete) { var j = Json(b); Bin(b); return j; }
            foreach (var (k, v) in body[b.Type].AsObject()) b.Data[k] = k == "rich_text" ? Checked(v) : v.DeepClone(); Touch(); return Json(b);
        }
        if (q.Method == HttpMethod.Get)
        {   // two per answer, to exercise paging
            int at = q.RequestUri.Query.Split("start_cursor=") is { Length: 2 } c ? int.Parse(c[1]) : 0; bool more = at + 2 < b.Kids.Count;
            return new JsonObject { ["results"] = new JsonArray(b.Kids.Skip(at).Take(2).Select(k => (JsonNode)Json(k)).ToArray()), ["has_more"] = more, ["next_cursor"] = more ? (at + 2).ToString() : null };
        }
        var made = body["children"].AsArray().Select(x => Make(x, b)).ToList(); if ((string)body["position"]?["type"] == "start") b.Kids.InsertRange(0, made); else b.Kids.AddRange(made); Touch();
        return new JsonObject { ["results"] = new JsonArray(made.Select(m => (JsonNode)Json(m)).ToArray()) };
    }
    static JsonArray Checked(JsonNode rich)
    {
        if (rich.AsArray().Count > 100) throw new InvalidOperationException("too many parts"); var a = new JsonArray();
        foreach (var t in rich.AsArray()) { var s = (string)t["text"]["content"]; if (s.Length > 2000) throw new InvalidOperationException("text longer than 2000"); a.Add(Rich(s)[0].DeepClone()); }
        return a;
    }
    B Make(JsonNode x, B up)
    {
        var b = new B { Type = (string)x["type"], Up = up }; b.Data = x[b.Type].DeepClone().AsObject(); var kids = b.Data["children"]?.AsArray(); b.Data.Remove("children"); if (b.Data["rich_text"] is { } r) b.Data["rich_text"] = Checked(r);
        if (b.Type == "column_list" && !(kids?.Count >= 2)) throw new InvalidOperationException("a column list needs two columns"); if (b.Type == "column" && !(kids?.Count >= 1)) throw new InvalidOperationException("a column needs a child");
        if (kids != null) foreach (var k in kids) b.Kids.Add(Make(k, b)); All[b.Id] = b; return b;
    }
}
