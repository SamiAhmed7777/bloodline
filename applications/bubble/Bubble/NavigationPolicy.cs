namespace Bubble;

internal static class NavigationPolicy
{
    public static bool IsWebUrl(string input) =>
        Uri.TryCreate(input, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) &&
        uri.Host.Length > 0 && uri.UserInfo.Length == 0;

    public static string? Resolve(string input)
    {
        var value = input.Trim();
        if (value.Length == 0 || value.Length > 4096 || value.Any(char.IsControl))
            return null;
        if (IsWebUrl(value))
            return new Uri(value).AbsoluteUri;
        // Block explicit schemes and local paths instead of sending them to a search engine.
        if (value.StartsWith('/') || value.Contains('\\') ||
            (Uri.TryCreate(value, UriKind.Absolute, out var explicitUri) &&
             !value.Contains(' ') && explicitUri.Scheme != Uri.UriSchemeHttp &&
             explicitUri.Scheme != Uri.UriSchemeHttps &&
             !value.StartsWith("localhost:", StringComparison.OrdinalIgnoreCase)))
            return null;
        if (value.Contains("://", StringComparison.Ordinal)) return null;
        if (!value.Any(char.IsWhiteSpace) &&
            IsWebUrl("https://" + value))
        {
            var candidate = new Uri("https://" + value);
            if (candidate.Host.Contains('.') || candidate.IsLoopback)
                return candidate.AbsoluteUri;
        }
        return "https://duckduckgo.com/?q=" + Uri.EscapeDataString(value);
    }
}
