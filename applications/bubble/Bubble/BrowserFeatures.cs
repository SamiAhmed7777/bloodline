using System.Text.Json;

namespace Bubble;

internal sealed record Bookmark(string Title, string Url);

internal static class BrowserFeatures
{
    public const string ChatGptUrl = "https://chatgpt.com/";
    public const int MaxBookmarks = 100;
    public const int MaxFindLength = 128;

    public static string? NormalizeFindQuery(string? input)
    {
        if (input is null) return null;
        var value = new string(input.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (value.Length == 0) return null;
        return value.Length > MaxFindLength ? value[..MaxFindLength] : value;
    }

    public static string FindStatus(int matchCount, int activeMatchIndex) =>
        matchCount <= 0 ? "No matches" : $"{Math.Clamp(activeMatchIndex, 1, matchCount)} of {matchCount}";
    public static bool AllowPopup(bool userInitiated, string url) =>
        userInitiated && url.Length <= 4096 && !url.Any(char.IsControl) &&
        (url == "about:blank" || NavigationPolicy.IsWebUrl(url));

    public static string ConnectionLabel(string source)
    {
        if (!NavigationPolicy.IsWebUrl(source)) return "Local new-tab page";
        var uri = new Uri(source);
        // The URL scheme is not a certificate verdict. Chromium validates TLS.
        return (uri.Scheme == Uri.UriSchemeHttps ? "HTTPS · " : "HTTP (not encrypted) · ") + uri.IdnHost;
    }

    public static int AdjustZoom(int percent, int direction) =>
        Math.Clamp(percent + (Math.Sign(direction) * 10), 50, 250);

    public static Bookmark? MakeBookmark(string title, string url)
    {
        if (url.Length > 4096 || !NavigationPolicy.IsWebUrl(url) || url.Any(char.IsControl))
            return null;
        var uri = new Uri(url);
        // Do not save callback URLs with common authentication parameters.
        // The user can bookmark the final destination after login instead.
        foreach (var field in (uri.Query.TrimStart('?') + "&" + uri.Fragment.TrimStart('#')).Split('&'))
        {
            var key = Uri.UnescapeDataString(field.Split('=', 2)[0]);
            if (new[] { "code", "access_token", "id_token", "refresh_token", "token", "state", "session_state", "oauth_token" }
                .Contains(key, StringComparer.OrdinalIgnoreCase)) return null;
        }
        var label = string.Concat(title.Where(c => !char.IsControl(c) && !char.IsSurrogate(c) && char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format)).Trim();
        if (label.Length == 0) label = uri.IdnHost;
        if (label.Length > 100) label = label[..100];
        return new Bookmark(label, uri.AbsoluteUri);
    }
}

// In-memory only: closed pages are never written to disk and the list is gone when Bubble exits.
internal sealed class ClosedTabStack
{
    public const int Capacity = 10;
    private readonly List<string> urls = new();
    public int Count => urls.Count;

    public bool Push(string url)
    {
        if (url.Length > 4096 || url.Any(char.IsControl) || !NavigationPolicy.IsWebUrl(url)) return false;
        urls.Add(new Uri(url).AbsoluteUri);
        if (urls.Count > Capacity) urls.RemoveAt(0);
        return true;
    }

    public string? Pop()
    {
        if (urls.Count == 0) return null;
        var url = urls[^1];
        urls.RemoveAt(urls.Count - 1);
        return url;
    }

    public string? Peek() => urls.Count == 0 ? null : urls[^1];

    public void Clear() => urls.Clear();
}

internal sealed class BookmarkStore
{
    private readonly string file;
    private readonly List<Bookmark> entries = new();
    private bool usable = true;
    private byte[]? originalBytes;
    public IReadOnlyList<Bookmark> Entries => entries.AsReadOnly();
    public string? LoadError { get; private set; }

    public BookmarkStore(string file)
    {
        this.file = file;
        if (!File.Exists(file)) return;
        try
        {
            if (new FileInfo(file).Length > 1024 * 1024) throw new InvalidDataException("Bookmarks file exceeds its size limit.");
            originalBytes = File.ReadAllBytes(file);
            var saved = JsonSerializer.Deserialize<List<Bookmark>>(originalBytes)
                ?? throw new InvalidDataException("Invalid bookmarks file.");
            if (saved.Count > BrowserFeatures.MaxBookmarks) throw new InvalidDataException("Too many bookmarks.");
            foreach (var item in saved)
            {
                if (item is null || item.Title is null || item.Url is null ||
                    BrowserFeatures.MakeBookmark(item.Title, item.Url) is not { } valid ||
                    entries.Any(x => x.Url == valid.Url))
                    throw new InvalidDataException("Invalid or duplicate bookmark.");
                entries.Add(valid);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or ArgumentException)
        {
            usable = false;
            entries.Clear();
            LoadError = "Bookmarks could not be read. The original file was left unchanged.";
        }
    }

    public bool Add(Bookmark bookmark)
    {
        if (!usable) throw new InvalidDataException("The existing bookmarks file needs attention.");
        var normalized = BrowserFeatures.MakeBookmark(bookmark.Title, bookmark.Url)
            ?? throw new InvalidDataException("This address cannot be bookmarked.");
        if (entries.Any(x => x.Url == normalized.Url)) return false;
        if (entries.Count >= BrowserFeatures.MaxBookmarks) throw new InvalidDataException("Bookmark limit reached.");
        Save([..entries, normalized]);
        return true;
    }

    public bool Remove(string url)
    {
        if (!usable) throw new InvalidDataException("The existing bookmarks file needs attention.");
        var next = entries.Where(x => x.Url != url).ToList();
        if (next.Count == entries.Count) return false;
        Save(next);
        return true;
    }

    private void Save(List<Bookmark> next)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        using var lease = new FileStream(file + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        if (File.Exists(file) != (originalBytes is not null) || (originalBytes is not null &&
            (new FileInfo(file).Length > 1024 * 1024 || !File.ReadAllBytes(file).AsSpan().SequenceEqual(originalBytes))))
            throw new IOException("Bookmarks changed in another browser window; restart Bubble before editing.");
        var bytes = JsonSerializer.SerializeToUtf8Bytes(next);
        var temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                4096, FileOptions.WriteThrough))
            {
                stream.Write(bytes);
                stream.Flush(true);
            }
            File.Move(temp, file, true);
            originalBytes = bytes;
            entries.Clear();
            entries.AddRange(next);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
