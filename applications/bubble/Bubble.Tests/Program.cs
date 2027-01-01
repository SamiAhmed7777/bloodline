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
