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
