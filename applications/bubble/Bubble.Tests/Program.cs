using Bubble;

var cases = new (string Input, string? Expected)[] {
    ("https://example.com", "https://example.com/"),
    ("http://example.com/a", "http://example.com/a"),
    ("example.com", "https://example.com/"),
    ("example.com/path", "https://example.com/path"),
    ("hello world", "https://duckduckgo.com/?q=hello%20world"),
    ("", null), ("   ", null), ("javascript:alert(1)", null),
    ("file:///C:/test", null), ("data:text/html,test", null),
    ("https://user:password@example.com", null), ("ftp://example.com", null),
    ("C:\\Users\\test", null), ("https://example.com/\nX", null),
    ("foo & bar", "https://duckduckgo.com/?q=foo%20%26%20bar"),
    ("about:blank", null), ("localhost:8080", "https://localhost:8080/")
};
foreach (var (input, expected) in cases)
{
    var actual = NavigationPolicy.Resolve(input);
    if (actual != expected) throw new Exception($"Resolve({input}): expected {expected ?? "null"}, got {actual ?? "null"}");
}
foreach (var input in new[] { "file:///test", "data:text/html,test", "about:blank", "https://a:b@example.com", "javascript:alert(1)" })
    if (NavigationPolicy.IsWebUrl(input)) throw new Exception("Unexpected web URL: " + input);
Console.WriteLine($"{cases.Length + 5} navigation policy assertions passed.");

var valid = new UpdateTarget("0.1.2", "Bubble-0.1.2-win-x64.zip", 3,
    "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", "bubble", "preview", "windows-x64", "portable-zip");
UpdatePolicy.ValidateNew(valid, "0.1.1", null);
UpdatePolicy.ValidateNew(valid, "0.1.1", valid);
void Rejected(Action action)
{
    try { action(); }
    catch (InvalidDataException) { return; }
    throw new Exception("Invalid release was accepted");
}
foreach (var target in new[] {
    valid with { Product = "triangles_v5" }, valid with { Channel = "stable" },
    valid with { Platform = "linux-x64" }, valid with { Package = "nsis" },
    valid with { Name = "../Bubble-0.1.2-win-x64.zip" }, valid with { Version = "0.01.2" },
    valid with { Length = 0 }, valid with { Length = UpdatePolicy.MaxBytes + 1 },
    valid with { Sha256 = "bad" }, valid with { Sha256 = new string('A', 64) } })
    Rejected(() => UpdatePolicy.ValidateNew(target, "0.1.1", null));
Rejected(() => UpdatePolicy.ValidateNew(valid, "0.1.2", null));
Rejected(() => UpdatePolicy.ValidateNew(valid, "0.1.1", valid with { Version = "0.1.3", Name = "Bubble-0.1.3-win-x64.zip" }));
Rejected(() => UpdatePolicy.ValidateNew(valid, "0.1.1", valid with { Sha256 = new string('a', 64) }));
if (!UpdatePolicy.HttpsFeed("https://example.invalid/metadata/") ||
    UpdatePolicy.HttpsFeed("http://example.invalid/metadata/") ||
    UpdatePolicy.HttpsFeed("file:///metadata/") ||
    UpdatePolicy.HttpsFeed("https://user:pass@example.invalid/metadata/") ||
    UpdatePolicy.HttpsFeed("https://example.invalid/metadata/?a=b"))
    throw new Exception("Unexpected feed acceptance");
var tmp = Path.GetTempFileName();
try
{
    File.WriteAllText(tmp, "abc");
    if (!UpdatePolicy.MatchesFile(tmp, valid)) throw new Exception("Verified bytes rejected");
    File.WriteAllText(tmp, "abd");
    if (UpdatePolicy.MatchesFile(tmp, valid)) throw new Exception("Modified bytes accepted");
    File.WriteAllText(tmp, "abcd");
    if (UpdatePolicy.MatchesFile(tmp, valid)) throw new Exception("Wrong length accepted");
}
finally { File.Delete(tmp); }
Console.WriteLine("23 update policy assertions passed.");


if (!BrowserFeatures.AllowPopup(true, "https://example.com/") ||
    !BrowserFeatures.AllowPopup(true, "about:blank") ||
    BrowserFeatures.AllowPopup(false, "https://example.com/") ||
    BrowserFeatures.AllowPopup(true, "javascript:alert(1)") ||
    BrowserFeatures.AllowPopup(true, "file:///test") ||
    BrowserFeatures.AllowPopup(true, "https://user:password@example.com/") ||
    BrowserFeatures.AllowPopup(true, "https://example.com/\n"))
    throw new Exception("Incorrect popup policy.");
if (BrowserFeatures.ConnectionLabel("https://example.com/") != "HTTPS · example.com" ||
    BrowserFeatures.ConnectionLabel("http://example.com/") != "HTTP (not encrypted) · example.com" ||
    BrowserFeatures.ConnectionLabel("about:blank") != "Local new-tab page")
    throw new Exception("Incorrect connection scheme label.");
if (BrowserFeatures.AdjustZoom(100, 1) != 110 || BrowserFeatures.AdjustZoom(100, -1) != 90 ||
    BrowserFeatures.AdjustZoom(250, 1) != 250 || BrowserFeatures.AdjustZoom(50, -1) != 50)
    throw new Exception("Incorrect zoom bounds.");
var favorite = BrowserFeatures.MakeBookmark("Example", "https://example.com/path") ??
    throw new Exception("Valid bookmark rejected.");
foreach (var url in new[] { "about:blank", "file:///etc/passwd", "https://user:pass@example.com/",
    "https://example.com/callback?code=123", "https://example.com/callback?%63ode=123",
    "https://example.com/callback#access_token=123", "https://example.com/callback?state=abc" })
    if (BrowserFeatures.MakeBookmark("test", url) is not null) throw new Exception("Unsafe bookmark accepted.");
var favoriteDir = Path.Combine(Path.GetTempPath(), "bubble-test-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(favoriteDir);
try
{
    var json = Path.Combine(favoriteDir, "bookmarks.json");
    var store = new BookmarkStore(json);
    var stale = new BookmarkStore(json);
    if (!store.Add(favorite) || store.Add(favorite)) throw new Exception("Bookmark deduplication failed.");
    try
    {
        stale.Add(new Bookmark("Other", "https://example.org/"));
        throw new Exception("Stale store overwrote bookmarks.");
    }
    catch (IOException) { }
    var reloaded = new BookmarkStore(json);
    if (reloaded.Entries.Count != 1 || reloaded.Entries[0] != favorite ||
        !reloaded.Remove(favorite.Url) || new BookmarkStore(json).Entries.Count != 0)
        throw new Exception("Bookmark persistence failed.");
    File.WriteAllText(json, "broken");
    var broken = new BookmarkStore(json);
    if (broken.LoadError is null) throw new Exception("Malformed bookmarks accepted.");
    try { broken.Add(favorite); throw new Exception("Malformed bookmarks overwritten."); }
    catch (InvalidDataException) { }
    if (File.ReadAllText(json) != "broken") throw new Exception("Original bookmarks were not preserved.");
}
finally { Directory.Delete(favoriteDir, recursive: true); }
Console.WriteLine("Daily browser feature checks passed (popup policy, connection label, zoom, explicit bookmarks and storage recovery).");

if (BrowserFeatures.NormalizeFindQuery(null) is not null ||
    BrowserFeatures.NormalizeFindQuery("   ") is not null ||
    BrowserFeatures.NormalizeFindQuery("\t\r\n") is not null ||
    BrowserFeatures.NormalizeFindQuery("  a\u0001b  ") != "ab" ||
    BrowserFeatures.NormalizeFindQuery(new string('x', 300))?.Length != BrowserFeatures.MaxFindLength ||
    BrowserFeatures.NormalizeFindQuery("  hello world  ") != "hello world")
    throw new Exception("Incorrect find query normalization.");
if (BrowserFeatures.FindStatus(0, -1) != "No matches" ||
    BrowserFeatures.FindStatus(0, 0) != "No matches" ||
    BrowserFeatures.FindStatus(1, 1) != "1 of 1" ||
    BrowserFeatures.FindStatus(12, 3) != "3 of 12" ||
    BrowserFeatures.FindStatus(12, 0) != "1 of 12" ||
    BrowserFeatures.FindStatus(12, 99) != "12 of 12")
    throw new Exception("Incorrect find status text.");
var closed = new ClosedTabStack();
if (closed.Pop() is not null || closed.Push("javascript:alert(1)") || closed.Push("file:///c:/x") ||
    closed.Push("https://user:pass@example.com/") || closed.Count != 0)
    throw new Exception("Unsafe closed tab accepted.");
if (!closed.Push("https://example.com/a") || !closed.Push("https://example.com/b") || closed.Count != 2 ||
    closed.Pop() != "https://example.com/b" || closed.Pop() != "https://example.com/a" || closed.Pop() is not null)
    throw new Exception("Closed tab stack order failed.");
for (var i = 0; i < ClosedTabStack.Capacity + 3; i++) closed.Push($"https://example.com/{i}");
if (closed.Count != ClosedTabStack.Capacity || closed.Pop() != $"https://example.com/{ClosedTabStack.Capacity + 2}")
    throw new Exception("Closed tab stack bound failed.");
var keepStack = new ClosedTabStack();
keepStack.Push("https://example.com/keep");
if (keepStack.Peek() != "https://example.com/keep" || keepStack.Count != 1 || keepStack.Peek() != "https://example.com/keep")
    throw new Exception("Closed tab peek changed the stack.");
keepStack.Clear();
if (keepStack.Count != 0 || keepStack.Peek() is not null || keepStack.Pop() is not null) throw new Exception("Closed tab stack did not clear.");
Console.WriteLine("Find and reopen checks passed (query normalization, match status, bounded in-memory closed-tab stack).");
